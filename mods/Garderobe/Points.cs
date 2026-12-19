// Points de la garde-robe : cumulés sur la machine, toutes parties confondues, dans
// BepInEx\config\castlestoryrework.garderobe.points.json (écrit au plus toutes les 30 s, à la sauvegarde d'une
// partie et à la sortie du jeu). Fichier illisible : renommé .bak, on repart de zéro (une ligne au journal).
// Les paliers se débloquent dans l'ordre (1, 2, 3…) en dépensant leur prix (PrixPalier1…6 en F1).
// Plafonds journaliers (blocs, ressources) et blocs déjà comptés : remis à zéro à chaque aube (Sources.Tick).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using CastleStoryRework.Commun;
using UnityEngine;

namespace CastleStoryRework.Garderobe
{
    internal static class Points
    {
        // sources de points (index de Bandeau et des statistiques)
        internal const int Blocs = 0, Ressources = 1, Vague = 2, Jour = 3;
        const float IntervalleEcriture = 30f, DelaiConfirmation = 10f;
        const int MaxBlocsRetenus = 50000;

        internal static int Total;
        static int _paliers;                                   // paliers débloqués : 1.._paliers
        static long _blocs, _ressources, _vagues, _jours;      // points gagnés depuis le début, par source
        static int _blocsJour, _ressourcesJour;                // points du jour de jeu en cours (plafonds)
        static readonly HashSet<long> _blocsComptes = new HashSet<long>();
        static bool _sale, _abordableSignale;
        static bool _ecritureBloquee;                          // fichier présent mais illisible (disque) : ne pas l'écraser
        static float _derniereEcriture = -1000f, _confirmerAvant = -1f;

        // nom fixe, indépendant du GUID du plugin ; l'ancien nom est repris une fois
        const string NomFichier = "castlestoryrework.garderobe.points.json";
        static readonly string AncienNom = Commun.Rapport.AncienPrefixeGuid + "garderobe.points.json";
        static string Chemin { get { return Path.Combine(Plugin.DossierConfig, NomFichier); } }

        // ------------------------------------------------------------------ paliers
        internal static bool PalierDebloque(int palier)
        {
            return palier <= 0 || Plugin.ToutDebloquer.Value || palier <= _paliers;
        }

        internal static int Prix(int palier)
        {
            if (palier < 1 || palier > Catalogue.NombrePaliers) return 0;
            return Math.Max(0, Plugin.PrixPalier[palier - 1].Value);
        }

        /// <summary>Prochain palier à débloquer (1..6), 0 si tout est débloqué.</summary>
        internal static int ProchainPalier
        {
            get { return _paliers < Catalogue.NombrePaliers ? _paliers + 1 : 0; }
        }

        internal static bool ProchainAbordable
        {
            get { int p = ProchainPalier; return p > 0 && Total >= Prix(p); }
        }

        // ------------------------------------------------------------------ gains
        internal static string RaisonFr(int source)
        {
            switch (source)
            {
                case Blocs: return "blocs posés";
                case Ressources: return "ressources récoltées";
                case Vague: return "vague repoussée";
                default: return "jour survécu";
            }
        }

        internal static string RaisonEn(int source)
        {
            switch (source)
            {
                case Blocs: return "blocks placed";
                case Ressources: return "resources gathered";
                case Vague: return "wave repelled";
                default: return "day survived";
            }
        }

        /// <summary>Faux si ce bloc (position arrondie) a déjà rapporté aujourd'hui.</summary>
        internal static bool BlocNouveau(long cle)
        {
            if (_blocsComptes.Count >= MaxBlocsRetenus) _blocsComptes.Clear();
            return _blocsComptes.Add(cle);
        }

        internal static void Gagner(int source, int n)
        {
            if (n <= 0 || !Plugin.Activer.Value) return;
            if (source == Blocs)
            {
                int plafond = Plugin.PlafondBlocs.Value;
                if (plafond > 0) { n = Math.Min(n, plafond - _blocsJour); if (n <= 0) return; }
                _blocsJour += n; _blocs += n;
            }
            else if (source == Ressources)
            {
                int plafond = Plugin.PlafondRessources.Value;
                if (plafond > 0) { n = Math.Min(n, plafond - _ressourcesJour); if (n <= 0) return; }
                _ressourcesJour += n; _ressources += n;
            }
            else if (source == Vague) _vagues += n;
            else _jours += n;

            Total = Total > int.MaxValue - n ? int.MaxValue : Total + n;
            _sale = true;
            Bandeau.Gain(source, n);
            if (Plugin.JournalDetaille.Value)
                Plugin.Log.LogInfo("[Garde-robe] +" + n + " (" + RaisonFr(source) + ") : total " + Total + ".");
            if (!_abordableSignale && ProchainAbordable)
            {
                _abordableSignale = true;
                int p = ProchainPalier;
                Bandeau.Message("Nouvel objet abordable : " + Catalogue.PremierObjet(p, true),
                                "New item affordable: " + Catalogue.PremierObjet(p, false));
                Plugin.Log.LogInfo("[Garde-robe] Palier " + p + " abordable (" + Prix(p) + " points, total " + Total + ").");
            }
        }

        internal static void NouveauJour()
        {
            _blocsJour = 0;
            _ressourcesJour = 0;
            _blocsComptes.Clear();
        }

        // ------------------------------------------------------------------ dépenses
        internal static void Debloquer()
        {
            int p = ProchainPalier;
            if (p == 0)
            {
                Bandeau.Message("Tous les paliers sont débloqués.", "All tiers are unlocked.");
                return;
            }
            int prix = Prix(p);
            if (Total < prix)
            {
                Bandeau.Message("Il manque " + (prix - Total) + " points", (prix - Total) + " more points needed");
                return;
            }
            Total -= prix;
            _paliers = p;
            _abordableSignale = ProchainAbordable;   // déjà abordable : pas de nouvelle annonce
            _sale = true;
            Ecrire();
            Bandeau.Message("Palier " + p + " débloqué !", "Tier " + p + " unlocked!");
            Plugin.Log.LogInfo("[Garde-robe] Palier " + p + " débloqué (" + prix + " points) : reste " + Total + ".");
        }

        // case F1 « RemettreAZero » : se décoche seule ; deux fois en 10 s = remise à zéro
        internal static void DemandeRemiseAZero()
        {
            if (!Plugin.RemettreAZero.Value) return;
            Plugin.RemettreAZero.Value = false;
            float t = Time.realtimeSinceStartup;
            if (t > _confirmerAvant)
            {
                _confirmerAvant = t + DelaiConfirmation;
                Bandeau.Message("Cliquer encore pour confirmer la remise à zéro", "Click again to confirm the reset");
                Plugin.Log.LogInfo("[Garde-robe] Remise à zéro demandée : cocher encore dans les 10 s pour confirmer.");
                return;
            }
            _confirmerAvant = -1f;
            Total = 0; _paliers = 0;
            _blocs = _ressources = _vagues = _jours = 0;
            _abordableSignale = false;
            NouveauJour();
            Bandeau.ViderGains();
            _sale = true;
            Ecrire();
            Bandeau.Message("Points et paliers remis à zéro.", "Points and tiers reset.");
            Plugin.Log.LogInfo("[Garde-robe] Remise à zéro : points et déblocages effacés sur cette machine.");
            Apparence.RetirerVerrouilles();
        }

        // ------------------------------------------------------------------ fichier
        internal static void Tick()
        {
            Bandeau.Tick();
            if (_sale && Time.realtimeSinceStartup - _derniereEcriture >= IntervalleEcriture) Ecrire();
        }

        internal static void EcrireSiChange()
        {
            if (_sale) Ecrire();
        }

        internal static void Ecrire()
        {
            _derniereEcriture = Time.realtimeSinceStartup;
            if (_ecritureBloquee) return;
            string chemin = Chemin;
            try
            {
                var sb = new StringBuilder(200);
                sb.Append("{\n");
                sb.Append("  \"v\": 1,\n");
                sb.Append("  \"total\": ").Append(Total.ToString(CultureInfo.InvariantCulture)).Append(",\n");
                sb.Append("  \"paliers\": ").Append(_paliers.ToString(CultureInfo.InvariantCulture)).Append(",\n");
                sb.Append("  \"blocs\": ").Append(_blocs.ToString(CultureInfo.InvariantCulture)).Append(",\n");
                sb.Append("  \"ressources\": ").Append(_ressources.ToString(CultureInfo.InvariantCulture)).Append(",\n");
                sb.Append("  \"vagues\": ").Append(_vagues.ToString(CultureInfo.InvariantCulture)).Append(",\n");
                sb.Append("  \"jours\": ").Append(_jours.ToString(CultureInfo.InvariantCulture)).Append(",\n");
                sb.Append("  \"date\": \"").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)).Append("\"\n");
                sb.Append("}\n");
                string tmp = chemin + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(chemin)) File.Delete(chemin);
                File.Move(tmp, chemin);
                _sale = false; // seulement une fois le fichier en place : sinon nouvel essai 30 s plus tard
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] points non écrits (" + chemin + ") : " + e.Message); }
        }

        internal static void Charger()
        {
            string chemin = Chemin;
            Total = 0; _paliers = 0; _blocs = _ressources = _vagues = _jours = 0;
            _ecritureBloquee = false;
            string lu = null;
            try
            {
                // reprise de l'ancien nom (ancien préfixe de GUID), puis d'une écriture interrompue entre Delete et Move (.tmp seul)
                string ancien = Path.Combine(Plugin.DossierConfig, AncienNom);
                if (!File.Exists(chemin) && File.Exists(ancien))
                {
                    File.Move(ancien, chemin);
                    Plugin.Log.LogInfo("[Garde-robe] fichier de points repris de " + AncienNom + ".");
                }
                lu = File.Exists(chemin) ? chemin : (File.Exists(chemin + ".tmp") ? chemin + ".tmp" : null);
                if (lu == null) { Journal(); return; }
                string texte = File.ReadAllText(lu, Encoding.UTF8);
                long total, paliers;
                if (!Lire(texte, "total", out total) || !Lire(texte, "paliers", out paliers) || total < 0 || paliers < 0)
                    throw new FormatException("champs « total » / « paliers » absents ou invalides");
                Total = (int)Math.Min(total, int.MaxValue);
                _paliers = (int)Math.Min(paliers, Catalogue.NombrePaliers);
                Lire(texte, "blocs", out _blocs);
                Lire(texte, "ressources", out _ressources);
                Lire(texte, "vagues", out _vagues);
                Lire(texte, "jours", out _jours);
                if (lu != chemin)
                {
                    Plugin.Log.LogInfo("[Garde-robe] points repris de la dernière écriture interrompue (" + Path.GetFileName(lu) + ").");
                    _sale = true; // réécrit sous le bon nom au prochain passage
                }
            }
            catch (FormatException e)
            {
                // contenu abîmé : mis de côté en .bak, on repart de zéro
                Total = 0; _paliers = 0; _blocs = _ressources = _vagues = _jours = 0;
                try
                {
                    string bak = chemin + ".bak";
                    if (File.Exists(bak)) File.Delete(bak);
                    File.Move(lu, bak);
                }
                catch { }
                Plugin.Log.LogWarning("[Garde-robe] fichier de points illisible (" + e.Message + ") : renommé .bak, points repartis de zéro.");
            }
            catch (Exception e)
            {
                // disque, droits, fichier verrouillé : on garde le fichier tel quel et on ne l'écrase pas de la session
                Total = 0; _paliers = 0; _blocs = _ressources = _vagues = _jours = 0;
                _ecritureBloquee = true;
                Plugin.Log.LogWarning("[Garde-robe] fichier de points inaccessible (" + e.Message + ") : gardé tel quel, " +
                                      "aucun point écrit pendant cette session.");
            }
            Journal();
        }

        static void Journal()
        {
            _abordableSignale = ProchainAbordable;
            Plugin.Log.LogInfo("[Garde-robe] Points chargés : " + Total + " (déblocages : " +
                               (_paliers == 0 ? "aucun" : (_paliers == 1 ? "palier 1" : "paliers 1.." + _paliers)) + ").");
        }

        // lecteur minimal : « "cle": 123 »
        static bool Lire(string texte, string cle, out long valeur)
        {
            valeur = 0;
            int i = texte.IndexOf("\"" + cle + "\"", StringComparison.Ordinal);
            if (i < 0) return false;
            i = texte.IndexOf(':', i + cle.Length + 2);
            if (i < 0) return false;
            i++;
            while (i < texte.Length && char.IsWhiteSpace(texte[i])) i++;
            int debut = i;
            if (i < texte.Length && texte[i] == '-') i++;
            while (i < texte.Length && char.IsDigit(texte[i])) i++;
            return i > debut && long.TryParse(texte.Substring(debut, i - debut), NumberStyles.Integer, CultureInfo.InvariantCulture, out valeur);
        }
    }
}

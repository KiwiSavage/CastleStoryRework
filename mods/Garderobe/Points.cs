// Points de la garde-robe : cumulés sur la machine, toutes parties confondues, par type (Invasion, Conquête, Rival),
// dans BepInEx\config\castlestoryrework.garderobe.points-modes.json (format v2, écrit au plus toutes les 30 s, à la
// sauvegarde d'une partie et à la sortie du jeu). Fichier illisible : renommé .bak, on repart de zéro (une ligne au
// journal), sans refaire la reprise.
// Refonte des paliers (20/12/2026, fiche personnalisation-bricktrons.md, « Refonte des paliers ») :
//  - le type d'un gain est celui du mode de la partie (TypeCourant, posé par Sources.LireMode) ; Aucun = pas de gain ;
//  - deux voies de cinq paliers (Catalogue.VoieInvasion, VoieConquete), achetés dans l'ordre au sein d'une voie, payés
//    avec les points du type de la voie (PrixMode1…5 en F1) ; ReserveCommune = un seul compteur (somme des trois types) ;
//  - reprise unique de l'ancien fichier castlestoryrework.garderobe.points.json (v1, 0.1.1) : il n'est jamais modifié
//    ni effacé ; ses points gagnés G sont rendus (Invasion = vagues + moitié du reste, arrondie au-dessus ; Conquête =
//    l'autre moitié), tous les paliers sont à racheter ; drapeau reprise_v1 dans le fichier v2.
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
        // types de points (index de _total et des compteurs)
        internal const int Aucun = 0, Invasion = 1, Conquete = 2, Rival = 3, NombreTypes = 4;
        // sources de points (index de Bandeau et des compteurs)
        internal const int Blocs = 0, Ressources = 1, Vague = 2, Jour = 3, Cristal = 4, Victoire = 5, NombreSources = 6;
        const float IntervalleEcriture = 30f, DelaiConfirmation = 10f;
        const int MaxBlocsRetenus = 50000;

        static readonly int[] _total = new int[NombreTypes];
        static readonly int[] _paliers = new int[Catalogue.NombreVoies + 1];          // par voie : paliers 1.._paliers débloqués
        static readonly long[,] _gains = new long[NombreTypes, NombreSources];       // points gagnés depuis le début
        static readonly bool[] _abordableSignale = new bool[Catalogue.NombreVoies + 1];
        static int _blocsJour, _ressourcesJour;                                      // points du jour de jeu en cours (plafonds)
        static readonly HashSet<long> _blocsComptes = new HashSet<long>();
        static bool _sale, _autresModesRepris;
        static bool _ecritureBloquee;                                                // fichier présent mais illisible (disque) : ne pas l'écraser
        static float _derniereEcriture = -1000f, _confirmerAvant = -1f;
        static string _repriseFr, _repriseEn;                                        // message de reprise, montré au premier écran titre

        /// <summary>Type de points de la partie en cours (Aucun hors partie ou dans un mode sans points).</summary>
        internal static int TypeCourant;

        /// <summary>Augmente à chaque changement de points ou de paliers (signature de la fenêtre et de la roue).</summary>
        internal static int Version;

        // nom fixe, indépendant du GUID du plugin
        const string NomFichier = "castlestoryrework.garderobe.points-modes.json";
        // fichier de la 0.1.1 (et son nom plus ancien) : lus une fois pour la reprise, jamais écrits
        const string NomFichierV1 = "castlestoryrework.garderobe.points.json";
        static readonly string AncienNomV1 = Commun.Rapport.AncienPrefixeGuid + "garderobe.points.json";
        static string Chemin { get { return Path.Combine(Plugin.DossierConfig, NomFichier); } }

        static readonly string[] Prefixes = { "", "invasion_", "conquete_", "rival_" };
        static readonly string[] NomsSources = { "blocs", "ressources", "vagues", "jours", "cristaux", "victoires" };

        // ------------------------------------------------------------------ types et voies
        internal static int VoieDuType(int type)
        {
            if (type == Invasion) return Catalogue.VoieInvasion;
            if (type == Conquete) return Catalogue.VoieConquete;
            return Catalogue.HorsVoie;
        }

        internal static int TypeDeVoie(int voie)
        {
            if (voie == Catalogue.VoieInvasion) return Invasion;
            if (voie == Catalogue.VoieConquete) return Conquete;
            return Rival;
        }

        /// <summary>Voie achetée par « Débloquer » dans la partie en cours (0 : rien à acheter dans ce mode).</summary>
        internal static int VoieCourante { get { return VoieDuType(TypeCourant); } }

        /// <summary>Points disponibles d'un type ; avec ReserveCommune, Invasion et Conquête montrent la somme des trois.</summary>
        internal static int Solde(int type)
        {
            if (type <= Aucun || type >= NombreTypes) return 0;
            if (Plugin.ReserveCommune.Value && type != Rival)
            {
                long s = (long)_total[Invasion] + _total[Conquete] + _total[Rival];
                return s > int.MaxValue ? int.MaxValue : (int)s;
            }
            return _total[type];
        }

        /// <summary>Points propres d'un type (sans la réserve commune).</summary>
        internal static int Propres(int type) { return type > Aucun && type < NombreTypes ? _total[type] : 0; }

        internal static string NomTypeFr(int type)
        {
            switch (type) { case Invasion: return "Invasion"; case Conquete: return "Conquête"; case Rival: return "Rival"; default: return "aucun"; }
        }

        /// <summary>« 2 870 points d'Invasion » / « 2,870 Invasion points ».</summary>
        internal static string TextePoints(int type, int n) { return Langue.Francais ? TextePointsFr(type, n) : TextePointsEn(type, n); }

        internal static string TextePointsFr(int type, int n)
        {
            string de = type == Invasion ? "d'Invasion" : (type == Conquete ? "de Conquête" : "de Rival");
            return Groupe(n, " ") + (n > 1 ? " points " : " point ") + de;
        }

        internal static string TextePointsEn(int type, int n)
        {
            string t = type == Invasion ? "Invasion" : (type == Conquete ? "Conquest" : "Rival");
            return Groupe(n, ",") + " " + t + (n == 1 ? " point" : " points");
        }

        /// <summary>Nombre groupé par milliers (espace en français, virgule en anglais).</summary>
        internal static string Nombre(int n) { return Groupe(n, Langue.T(" ", ",")); }

        static string Groupe(long n, string sep)
        {
            string s = Math.Abs(n).ToString(CultureInfo.InvariantCulture);
            if (s.Length > 3)
            {
                var sb = new StringBuilder(s.Length + 4);
                int tete = s.Length % 3;
                if (tete > 0) sb.Append(s, 0, tete);
                for (int i = tete; i < s.Length; i += 3)
                {
                    if (sb.Length > 0) sb.Append(sep);
                    sb.Append(s, i, 3);
                }
                s = sb.ToString();
            }
            return n < 0 ? "-" + s : s;
        }

        // ------------------------------------------------------------------ paliers
        /// <summary>Palier débloqué dans sa voie ; voie 0 (Jaune, Blanc) : seulement avec ToutDebloquer.</summary>
        internal static bool PalierDebloque(int voie, int palier)
        {
            if (Plugin.ToutDebloquer.Value) return true;
            if (voie < 1 || voie > Catalogue.NombreVoies) return false;
            return palier <= 0 || palier <= _paliers[voie];
        }

        /// <summary>Paliers achetés d'une voie (sans ToutDebloquer).</summary>
        internal static int Achetes(int voie) { return voie >= 1 && voie <= Catalogue.NombreVoies ? _paliers[voie] : 0; }

        internal static bool ChapeauDebloque(int i)
        {
            if (i <= 0) return true;
            if (i >= Catalogue.Chapeaux.Length) return false;
            return PalierDebloque(Catalogue.Chapeaux[i].Voie, Catalogue.Chapeaux[i].Palier);
        }

        internal static bool TeinteDebloquee(int i)
        {
            if (i <= 0) return true;                            // couleur d'origine : toujours libre
            if (i >= Catalogue.NombreTeintes) return false;
            return PalierDebloque(Catalogue.TeinteVoie[i], Catalogue.TeintePalier[i]);
        }

        internal static bool SacDebloque(int i)
        {
            if (i <= 0) return true;
            if (i >= Catalogue.Accessoires.Length) return false;
            return PalierDebloque(Catalogue.Accessoires[i].Voie, Catalogue.Accessoires[i].Palier);
        }

        internal static int Prix(int palier)
        {
            if (palier < 1 || palier > Catalogue.NombrePaliers) return 0;
            return Math.Max(0, Plugin.PrixMode[palier - 1].Value);
        }

        /// <summary>Prochain palier à acheter dans une voie (1..5), 0 si la voie est finie ou n'existe pas.</summary>
        internal static int ProchainPalier(int voie)
        {
            if (voie < 1 || voie > Catalogue.NombreVoies) return 0;
            return _paliers[voie] < Catalogue.NombrePaliers ? _paliers[voie] + 1 : 0;
        }

        internal static bool Abordable(int voie)
        {
            int p = ProchainPalier(voie);
            return p > 0 && Solde(TypeDeVoie(voie)) >= Prix(p);
        }

        // ------------------------------------------------------------------ gains
        internal static string RaisonFr(int source)
        {
            switch (source)
            {
                case Blocs: return "blocs posés";
                case Ressources: return "ressources récoltées";
                case Vague: return "vague repoussée";
                case Cristal: return "cristal capturé";
                case Victoire: return "victoire";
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
                case Cristal: return "crystal captured";
                case Victoire: return "victory";
                default: return "day survived";
            }
        }

        /// <summary>Faux si ce bloc (position arrondie) a déjà rapporté aujourd'hui.</summary>
        internal static bool BlocNouveau(long cle)
        {
            if (_blocsComptes.Count >= MaxBlocsRetenus) _blocsComptes.Clear();
            return _blocsComptes.Add(cle);
        }

        /// <summary>Crédite n points de la source au type de la partie en cours ; detail = numéro de vague (bandeau).</summary>
        internal static void Gagner(int source, int n, int detail = 0)
        {
            int type = TypeCourant;
            if (n <= 0 || !Plugin.Activer.Value || type <= Aucun || type >= NombreTypes) return;
            if (source == Blocs)
            {
                int plafond = Plugin.PlafondBlocs.Value;
                if (plafond > 0) { n = Math.Min(n, plafond - _blocsJour); if (n <= 0) return; }
                _blocsJour += n;
            }
            else if (source == Ressources)
            {
                int plafond = Plugin.PlafondRessources.Value;
                if (plafond > 0) { n = Math.Min(n, plafond - _ressourcesJour); if (n <= 0) return; }
                _ressourcesJour += n;
            }
            if (source < 0 || source >= NombreSources) source = Jour;
            _gains[type, source] += n;
            _total[type] = _total[type] > int.MaxValue - n ? int.MaxValue : _total[type] + n;
            _sale = true;
            Version++;
            // annonce avant le gain : Bandeau.Gain voit l'annonce affichée et met le gain en attente (sinon l'annonce
            // effaçait aussitôt le « +40 points » qui l'avait déclenchée)
            SignalerAbordables();
            Bandeau.Gain(type, source, n, detail);
            if (Plugin.JournalDetaille.Value)
                Plugin.Log.LogInfo("[Garde-robe] +" + n + " " + NomTypeFr(type) + " (" + RaisonFr(source) + ") : " + _total[type] + ".");
        }

        // « Assez de points pour débloquer » : une annonce par palier qui devient abordable, dans les deux voies (avec la
        // réserve commune, des points d'une voie suffisent aussi pour l'autre). Un palier qui redevient trop cher (points
        // dépensés ailleurs) sera annoncé de nouveau. Pas d'annonce au chargement (Journal) ni avec ToutDebloquer.
        // Plusieurs voies abordables au même gain : un seul message qui les cite toutes, voie du mode en cours d'abord
        // (deux messages successifs se remplaçaient dans la même image).
        static void SignalerAbordables()
        {
            string fr = null, en = null;
            int courante = VoieCourante;
            for (int i = 0; i <= Catalogue.NombreVoies; i++)
            {
                int voie = i == 0 ? courante : i;
                if (voie < 1 || voie > Catalogue.NombreVoies || (i > 0 && voie == courante)) continue;
                bool abordable = Abordable(voie);
                if (!abordable) { _abordableSignale[voie] = false; continue; }
                if (_abordableSignale[voie]) continue;
                _abordableSignale[voie] = true;
                if (Plugin.ToutDebloquer.Value) continue;
                int p = ProchainPalier(voie), type = TypeDeVoie(voie);
                string partFr = Catalogue.PremierObjet(voie, p, true) + " (palier " + p + ", voie " + Catalogue.NomVoie(voie, true) + ")";
                string partEn = Catalogue.PremierObjet(voie, p, false) + " (" + Catalogue.NomVoie(voie, false) + " tier " + p + ")";
                fr = fr == null ? partFr : fr + " et " + partFr;
                en = en == null ? partEn : en + " and " + partEn;
                Plugin.Log.LogInfo("[Garde-robe] Palier " + p + " de la voie " + Catalogue.NomVoie(voie, true) + " abordable (" +
                                   Prix(p) + " points, " + Solde(type) + " " + NomTypeFr(type) + ").");
            }
            if (fr != null)
                Bandeau.Message("Assez de points pour débloquer : " + fr + ", ouvrez la garde-robe",
                                "Enough points to unlock: " + en + ", open the wardrobe", Bandeau.DureeAnnonce, true);
        }

        /// <summary>ToutDebloquer décoché : les paliers déjà abordables seront annoncés au gain suivant.</summary>
        internal static void ReglageToutDebloquer()
        {
            if (Plugin.ToutDebloquer.Value) return;
            for (int v = 1; v <= Catalogue.NombreVoies; v++) _abordableSignale[v] = false;
        }

        internal static void NouveauJour()
        {
            _blocsJour = 0;
            _ressourcesJour = 0;
            _blocsComptes.Clear();
        }

        // ------------------------------------------------------------------ dépenses
        /// <summary>Achète le palier suivant d'une voie avec les points de son type (ReserveCommune : puis les autres).</summary>
        internal static void Debloquer(int voie)
        {
            if (voie < 1 || voie > Catalogue.NombreVoies)
            {
                Bandeau.Message("Pas de tenue à débloquer dans ce mode", "No outfit to unlock in this mode");
                return;
            }
            int p = ProchainPalier(voie);
            int type = TypeDeVoie(voie);
            if (p == 0)
            {
                Bandeau.Message("Toutes les tenues " + (type == Invasion ? "d'Invasion" : "de Conquête") + " sont débloquées",
                                "All " + Catalogue.NomVoie(voie, false) + " outfits unlocked");
                return;
            }
            int prix = Prix(p);
            int solde = Solde(type);
            if (solde < prix)
            {
                int manque = prix - solde;
                Bandeau.Message("Il manque " + TextePointsFr(type, manque), TextePointsEn(type, manque) + " more needed");
                return;
            }
            // débit : le type de la voie d'abord ; avec la réserve commune, puis l'autre voie, puis Rival
            int reste = prix;
            reste = Debiter(type, reste);
            if (reste > 0 && Plugin.ReserveCommune.Value)
            {
                reste = Debiter(type == Invasion ? Conquete : Invasion, reste);
                reste = Debiter(Rival, reste);
            }
            _paliers[voie] = p;
            // déjà abordable : pas de nouvelle annonce ; les autres voies (réserve commune entamée) sont réarmées
            for (int v = 1; v <= Catalogue.NombreVoies; v++) if (v == voie || !Abordable(v)) _abordableSignale[v] = Abordable(v);
            _sale = true;
            Version++;
            Ecrire();
            Bandeau.Message("Palier " + p + " débloqué : " + Catalogue.PremierObjet(voie, p, true) + " !",
                            "Tier " + p + " unlocked: " + Catalogue.PremierObjet(voie, p, false) + "!");
            Plugin.Log.LogInfo("[Garde-robe] Palier " + p + " de la voie " + Catalogue.NomVoie(voie, true) + " débloqué (" + prix +
                               " points) : reste " + Solde(type) + " " + NomTypeFr(type) + ".");
            // tenues notées mais cachées (objet reverrouillé) : remises dès que leur palier revient
            Apparence.Reappliquer();
        }

        static int Debiter(int type, int montant)
        {
            int pris = Math.Min(montant, _total[type]);
            _total[type] -= pris;
            return montant - pris;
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
            Vider();
            NouveauJour();
            Bandeau.ViderGains();
            _sale = true;
            Version++;
            Ecrire();
            Bandeau.Message("Points et paliers remis à zéro.", "Points and tiers reset.");
            Plugin.Log.LogInfo("[Garde-robe] Remise à zéro : trois types de points et paliers des deux voies effacés sur cette machine.");
            Apparence.Reappliquer();
        }

        static void Vider()
        {
            for (int i = 0; i < NombreTypes; i++) _total[i] = 0;
            for (int i = 0; i < _paliers.Length; i++) { _paliers[i] = 0; _abordableSignale[i] = false; }
            for (int i = 0; i < NombreTypes; i++) for (int s = 0; s < NombreSources; s++) _gains[i, s] = 0;
        }

        // ------------------------------------------------------------------ fichier
        internal static void Tick()
        {
            Bandeau.Tick();
            if (_sale && Time.realtimeSinceStartup - _derniereEcriture >= IntervalleEcriture) Ecrire();
            // message de reprise : au premier écran titre (menu visible, pas de partie)
            if (_repriseFr != null && BoutonTitre.MenuVisible && !Sources.NiveauPret && Time.realtimeSinceStartup > 3f)
            {
                Bandeau.Message(_repriseFr, _repriseEn, 15f);
                _repriseFr = _repriseEn = null;
            }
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
                CultureInfo ci = CultureInfo.InvariantCulture;
                var sb = new StringBuilder(900);
                sb.Append("{\n");
                sb.Append("  \"v\": 2,\n");
                for (int type = Invasion; type < NombreTypes; type++)
                {
                    string pre = Prefixes[type];
                    sb.Append("  \"").Append(pre).Append("total\": ").Append(_total[type].ToString(ci)).Append(",\n");
                    int voie = VoieDuType(type);
                    if (voie > 0) sb.Append("  \"").Append(pre).Append("paliers\": ").Append(_paliers[voie].ToString(ci)).Append(",\n");
                    for (int s = 0; s < NombreSources; s++)
                        sb.Append("  \"").Append(pre).Append(NomsSources[s]).Append("\": ").Append(_gains[type, s].ToString(ci)).Append(",\n");
                }
                sb.Append("  \"reprise_v1\": 1,\n");
                sb.Append("  \"autres_modes_repris\": ").Append(_autresModesRepris ? "1" : "0").Append(",\n");
                sb.Append("  \"date\": \"").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", ci)).Append("\"\n");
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
            Vider();
            _ecritureBloquee = false;
            _autresModesRepris = false;
            string lu = null;
            try
            {
                // écriture interrompue entre Delete et Move : .tmp seul
                lu = File.Exists(chemin) ? chemin : (File.Exists(chemin + ".tmp") ? chemin + ".tmp" : null);
                if (lu == null)
                {
                    // pas de fichier v2 : première fois avec la refonte, reprise unique de l'ancien fichier
                    Reprendre();
                    _sale = true;
                }
                else
                {
                    string texte = File.ReadAllText(lu, Encoding.UTF8);
                    long v;
                    if (!Lire(texte, "v", out v) || v != 2) throw new FormatException("version absente ou différente de 2");
                    for (int type = Invasion; type < NombreTypes; type++)
                    {
                        string pre = Prefixes[type];
                        long total;
                        if (!Lire(texte, pre + "total", out total) || total < 0)
                            throw new FormatException("champ « " + pre + "total » absent ou invalide");
                        _total[type] = (int)Math.Min(total, int.MaxValue);
                        int voie = VoieDuType(type);
                        long paliers;
                        if (voie > 0 && Lire(texte, pre + "paliers", out paliers))
                            _paliers[voie] = (int)Math.Max(0, Math.Min(paliers, Catalogue.NombrePaliers));
                        for (int s = 0; s < NombreSources; s++)
                        {
                            long g;
                            if (Lire(texte, pre + NomsSources[s], out g) && g > 0) _gains[type, s] = g;
                        }
                    }
                    long repris;
                    _autresModesRepris = Lire(texte, "autres_modes_repris", out repris) && repris == 1;
                    if (lu != chemin)
                    {
                        Plugin.Log.LogInfo("[Garde-robe] points repris de la dernière écriture interrompue (" + Path.GetFileName(lu) + ").");
                        _sale = true; // réécrit sous le bon nom au prochain passage
                    }
                }
            }
            catch (FormatException e)
            {
                // contenu abîmé : mis de côté en .bak, on repart de zéro, sans refaire la reprise de l'ancien fichier
                Vider();
                try
                {
                    string bak = chemin + ".bak";
                    if (File.Exists(bak)) File.Delete(bak);
                    File.Move(lu, bak);
                }
                catch { }
                _sale = true;
                Plugin.Log.LogWarning("[Garde-robe] fichier de points illisible (" + e.Message + ") : renommé .bak, points repartis de zéro.");
            }
            catch (Exception e)
            {
                // disque, droits, fichier verrouillé : on garde le fichier tel quel et on ne l'écrase pas de la session
                Vider();
                _ecritureBloquee = true;
                Plugin.Log.LogWarning("[Garde-robe] fichier de points inaccessible (" + e.Message + ") : gardé tel quel, " +
                                      "aucun point écrit pendant cette session.");
            }
            RepriseAutresModes();
            Version++;
            Journal();
        }

        // PointsBacASable (0.1.1) repris une fois dans PointsAutresModes : vrai devient « Invasion »
        static void RepriseAutresModes()
        {
            if (_autresModesRepris) return;
            _autresModesRepris = true;
            _sale = true;
            if (!Plugin.PointsBacASable.Value) return;
            Plugin.PointsAutresModes.Value = Plugin.AutresModes.Invasion;
            Plugin.PointsBacASable.Value = false; // ne pas refaire la reprise si le fichier v2 est perdu
            Plugin.Log.LogInfo("[Garde-robe] PointsBacASable = vrai repris : PointsAutresModes = Invasion.");
        }

        // reprise de l'ancien fichier v1 (lecture seule) : points gagnés rendus, paliers reverrouillés
        static void Reprendre()
        {
            string dossier = Plugin.DossierConfig;
            string[] candidats =
            {
                Path.Combine(dossier, NomFichierV1), Path.Combine(dossier, NomFichierV1) + ".tmp", Path.Combine(dossier, AncienNomV1),
            };
            string v1 = null;
            for (int i = 0; i < candidats.Length && v1 == null; i++) if (File.Exists(candidats[i])) v1 = candidats[i];
            if (v1 == null)
            {
                Plugin.Log.LogInfo("[Garde-robe] Pas d'ancien fichier de points (0.1.1) : rien à reprendre.");
                return;
            }
            try
            {
                string texte = File.ReadAllText(v1, Encoding.UTF8);
                long blocs, ressources, vagues, jours, total, paliers;
                bool b = Lire(texte, "blocs", out blocs), r = Lire(texte, "ressources", out ressources),
                     va = Lire(texte, "vagues", out vagues), j = Lire(texte, "jours", out jours);
                long g;
                if (b || r || va || j)
                    g = Math.Max(0, blocs) + Math.Max(0, ressources) + Math.Max(0, vagues) + Math.Max(0, jours);
                else
                {
                    // compteurs absents : réserve + prix par défaut de la 0.1.1 des paliers achetés
                    Lire(texte, "total", out total);
                    Lire(texte, "paliers", out paliers);
                    g = Math.Max(0, total);
                    for (int p = 0; p < paliers && p < Plugin.AnciensPrixDefaut.Length; p++) g += Plugin.AnciensPrixDefaut[p];
                    vagues = 0;
                }
                g = Math.Min(g, int.MaxValue);
                vagues = Math.Max(0, Math.Min(vagues, g));
                long reste = g - vagues;
                long invasion = vagues + (reste + 1) / 2, conquete = reste / 2;
                _total[Invasion] = (int)Math.Min(invasion, int.MaxValue);
                _total[Conquete] = (int)Math.Min(conquete, int.MaxValue);
                _total[Rival] = 0;
                string fr = "Garde-robe : les paliers ont changé. Vos " + Groupe(g, " ") + " points gagnés sont rendus : " +
                            Groupe(invasion, " ") + " points d'Invasion et " + Groupe(conquete, " ") + " points de Conquête. " +
                            "Les tenues sont à racheter.";
                string en = "Wardrobe: tiers have changed. Your " + Groupe(g, ",") + " earned points are refunded: " +
                            Groupe(invasion, ",") + " Invasion points and " + Groupe(conquete, ",") + " Conquest points. " +
                            "Outfits must be bought again.";
                Plugin.Log.LogInfo("[Garde-robe] Reprise de " + Path.GetFileName(v1) + " (laissé intact) : " + fr);
                if (g > 0) { _repriseFr = fr; _repriseEn = en; }
            }
            catch (IOException e) { ReprisePlusTard(e); }
            catch (UnauthorizedAccessException e) { ReprisePlusTard(e); }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Garde-robe] ancien fichier de points illisible (" + e.Message + ") : rien repris, il est laissé tel quel.");
            }
        }

        // ancien fichier verrouillé ou sans droits : pas de fichier v2 de la session, la reprise sera refaite au prochain lancement
        static void ReprisePlusTard(Exception e)
        {
            _ecritureBloquee = true;
            Plugin.Log.LogWarning("[Garde-robe] ancien fichier de points inaccessible (" + e.Message + ") : rien repris pour l'instant, " +
                                  "aucun point écrit pendant cette session, reprise refaite au prochain lancement.");
        }

        static void Journal()
        {
            for (int v = 1; v <= Catalogue.NombreVoies; v++) _abordableSignale[v] = Abordable(v);
            Plugin.Log.LogInfo("[Garde-robe] Points chargés : Invasion " + _total[Invasion] + " (paliers achetés : " +
                               _paliers[Catalogue.VoieInvasion] + "/5), Conquête " + _total[Conquete] + " (paliers achetés : " +
                               _paliers[Catalogue.VoieConquete] + "/5), Rival " + _total[Rival] +
                               (Plugin.ReserveCommune.Value ? " ; réserve commune." : "."));
        }

        // lecteur minimal : « "cle": 123 » (la clé est cherchée avec ses guillemets)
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

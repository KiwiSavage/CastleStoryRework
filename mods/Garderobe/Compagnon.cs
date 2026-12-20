// Fichier compagnon csr_garderobe.json : apparences des Bricktrons d'une partie, à côté de la sauvegarde du jeu
// (dossier de la partie, comme csr_agriculture.json). La sauvegarde du jeu n'est jamais modifiée : une partie ouverte sans
// le plugin perd seulement les apparences.
//  - écriture : postfix Asset_Map.Disk_WritePlants (appelé à chaque sauvegarde, manuelle ou automatique) ;
//    fichier supprimé s'il n'y a plus aucune apparence ; les points sont aussi écrits à ce moment-là ;
//  - lecture : postfix Asset_Map.Disk_ReadPlants, puis attribution 3 s après que le niveau est prêt : chaque entrée va
//    au Bricktron de sa faction le plus proche de la position enregistrée (2 blocs au plus), du même métier si possible.
//    Les Bricktrons n'ont pas d'identifiant stable d'une partie à l'autre : la position est le seul repère.
// Format : {"v":1,"victoire":true,"cristaux":[k1,k2,…],"bricktrons":[[x,y,z,metier,chapeau,teinte,sac,-1],…]}
// (position ×10 arrondie). « cristaux » (clés de position des cristaux de Conquête déjà payés ou de départ) et « victoire »
// (victoire déjà payée) viennent de la refonte des paliers (20/12/2026) ; écrits avant « bricktrons », que le lecteur
// parcourt jusqu'à la fin ; une ancienne partie sans ces clés les crée à la prochaine sauvegarde.
// Objets verrouillés (refonte : paliers reverrouillés) : l'apparence est remise telle qu'enregistrée ; Apparence ne pose
// pas un objet verrouillé mais le garde noté, et il réapparaît au rachat de son palier.
// Le 8e champ était le prénom (fonction retirée le 20/12/2026) : toujours écrit à -1 pour garder le format v1, ignoré à la
// lecture. Le prénom n'a jamais été donné au Bricktron du jeu (seulement affiché par la garde-robe) : rien à remettre.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Brix.Assets;
using Brix.Game.AI;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Garderobe
{
    internal static class Compagnon
    {
        const string Fichier = "csr_garderobe.json";
        const float DelaiAttribution = 3f, DistanceMax = 2f;

        struct Entree
        {
            public Vector3 Position;
            public int Metier, Chapeau, Teinte, Sac;
        }

        static readonly List<Entree> _attente = new List<Entree>();
        static bool _enAttente;
        static readonly List<long> _cristaux = new List<long>();

        internal static void Init(Harmony h)
        {
            try
            {
                h.Patch(AccessTools.Method(typeof(Asset_Map), "Disk_WritePlants"),
                    postfix: new HarmonyMethod(typeof(Compagnon).GetMethod("WritePostfix")));
                h.Patch(AccessTools.Method(typeof(Asset_Map), "Disk_ReadPlants"),
                    postfix: new HarmonyMethod(typeof(Compagnon).GetMethod("ReadPostfix")));
                Plugin.Log.LogInfo("Patch OK : Garderobe.Compagnon (Asset_Map.Disk_WritePlants / Disk_ReadPlants : apparences dans " + Fichier + ")");
            }
            catch (Exception e) { Plugin.Log.LogError("Garderobe.Compagnon : patch de sauvegarde échoué (apparences perdues au rechargement) : " + e.Message); }
        }

        public static void WritePostfix(Asset_Map __instance)
        {
            try { Points.EcrireSiChange(); } catch { }
            try
            {
                string chemin = __instance.path + Fichier;
                IList<Tenue> tenues = Apparence.Tenues;
                bool victoire;
                Sources.CristauxPayes(_cristaux, out victoire);
                var sb = new StringBuilder(64 + tenues.Count * 48 + _cristaux.Count * 20);
                CultureInfo ci = CultureInfo.InvariantCulture;
                sb.Append("{\"v\":1,");
                if (victoire) sb.Append("\"victoire\":true,");
                if (_cristaux.Count > 0)
                {
                    sb.Append("\"cristaux\":[");
                    for (int k = 0; k < _cristaux.Count; k++)
                    {
                        if (k > 0) sb.Append(',');
                        sb.Append(_cristaux[k].ToString(ci));
                    }
                    sb.Append("],");
                }
                sb.Append("\"bricktrons\":[");
                int n = 0;
                for (int i = 0; i < tenues.Count; i++)
                {
                    Tenue t = tenues[i];
                    if (t.Vide || !Apparence.EstAMoi(t.Bricktron)) continue; // mort ou recyclé : pas sauvé
                    Vector3 p = t.Bricktron.transform.position;
                    if (n++ > 0) sb.Append(',');
                    sb.Append('[').Append(Mathf.RoundToInt(p.x * 10f).ToString(ci)).Append(',').Append(Mathf.RoundToInt(p.y * 10f).ToString(ci))
                      .Append(',').Append(Mathf.RoundToInt(p.z * 10f).ToString(ci))
                      .Append(',').Append(Apparence.Metier(t.Bricktron).ToString(ci))
                      .Append(',').Append(t.Chapeau.ToString(ci)).Append(',').Append(t.Teinte.ToString(ci))
                      .Append(',').Append(t.Sac.ToString(ci)).Append(",-1]");   // ancien champ « prénom »
                }
                sb.Append("]}");
                if (n == 0 && _cristaux.Count == 0 && !victoire)
                {
                    if (File.Exists(chemin)) File.Delete(chemin);
                    return;
                }
                File.WriteAllText(chemin, sb.ToString());
                Plugin.Log.LogInfo("[Garde-robe] Apparences sauvegardées : " + n + " Bricktron(s)" +
                                   (_cristaux.Count > 0 || victoire ? " ; " + _cristaux.Count + " cristal(aux) payé(s)" + (victoire ? ", victoire payée." : ".") : "."));
            }
            catch (Exception e) { Plugin.Log.LogError("[Garde-robe] sauvegarde des apparences : " + e.Message); }
        }

        public static void ReadPostfix(Asset_Map __instance)
        {
            _attente.Clear();
            _enAttente = false;
            try
            {
                string chemin = __instance.path + Fichier;
                if (!File.Exists(chemin)) { Sources.ValeursLues(null, false); return; }
                string texte = File.ReadAllText(chemin);
                CultureInfo ci = CultureInfo.InvariantCulture;
                // cristaux et victoire de Conquête (avant « bricktrons »)
                var cristaux = new List<long>();
                int dc = texte.IndexOf("\"cristaux\"", StringComparison.Ordinal);
                if (dc >= 0)
                {
                    int a0 = texte.IndexOf('[', dc), b0 = a0 < 0 ? -1 : texte.IndexOf(']', a0);
                    if (a0 >= 0 && b0 > a0)
                    {
                        string[] ks = texte.Substring(a0 + 1, b0 - a0 - 1).Split(',');
                        for (int k = 0; k < ks.Length; k++)
                        {
                            long cle;
                            if (long.TryParse(ks[k].Trim(), NumberStyles.Integer, ci, out cle)) cristaux.Add(cle);
                        }
                    }
                }
                bool victoire = texte.IndexOf("\"victoire\":true", StringComparison.Ordinal) >= 0;
                Sources.ValeursLues(cristaux, victoire);
                int debut = texte.IndexOf("\"bricktrons\"", StringComparison.Ordinal);
                if (debut < 0) return;
                int i = texte.IndexOf('[', debut);
                while (i >= 0)
                {
                    int a = texte.IndexOf('[', i + 1);
                    if (a < 0) break;
                    int b = texte.IndexOf(']', a);
                    if (b < 0) break;
                    string[] v = texte.Substring(a + 1, b - a - 1).Split(',');
                    i = b;
                    if (v.Length < 8) continue;
                    int[] x = new int[8];
                    bool ok = true;
                    for (int k = 0; k < 8 && ok; k++) ok = int.TryParse(v[k].Trim(), NumberStyles.Integer, ci, out x[k]);
                    if (!ok) continue;
                    _attente.Add(new Entree
                    {
                        Position = new Vector3(x[0] / 10f, x[1] / 10f, x[2] / 10f),
                        Metier = x[3],
                        Chapeau = x[4] >= 0 && x[4] < Catalogue.Chapeaux.Length ? x[4] : 0,
                        Teinte = x[5] >= 0 && x[5] < Catalogue.NombreTeintes ? x[5] : 0,
                        Sac = x[6] >= 0 && x[6] < Catalogue.Accessoires.Length ? x[6] : 0,
                    });
                }
                _enAttente = _attente.Count > 0;
                Plugin.Log.LogInfo("[Garde-robe] " + Fichier + " lu : " + _attente.Count + " apparence(s) à remettre.");
            }
            catch (Exception e) { Plugin.Log.LogError("[Garde-robe] lecture des apparences : " + e.Message); }
        }

        internal static void Tick()
        {
            if (!_enAttente || !Sources.NiveauPret || Sources.DepuisNiveau < DelaiAttribution) return;
            _enAttente = false;
            try { Attribuer(); }
            catch (Exception e) { Plugin.Log.LogError("[Garde-robe] attribution des apparences : " + e); }
            _attente.Clear();
        }

        static void Attribuer()
        {
            var libres = new List<Labor>();
            Labor[] tous = UnityEngine.Object.FindObjectsOfType<Labor>();
            for (int i = 0; i < tous.Length; i++)
                if (Apparence.EstAMoi(tous[i]) && Apparence.Trouver(tous[i]) == null) libres.Add(tous[i]);
            int remis = 0, perdus = 0;
            float max2 = DistanceMax * DistanceMax;
            for (int e = 0; e < _attente.Count; e++)
            {
                Entree en = _attente[e];
                int meilleur = -1;
                float d2Meilleur = float.MaxValue;
                bool metierMeilleur = false;
                for (int i = 0; i < libres.Count; i++)
                {
                    float d2 = (libres[i].transform.position - en.Position).sqrMagnitude;
                    if (d2 > max2) continue;
                    bool memeMetier = Apparence.Metier(libres[i]) == en.Metier;
                    if ((memeMetier && !metierMeilleur) || (memeMetier == metierMeilleur && d2 < d2Meilleur))
                    {
                        meilleur = i; d2Meilleur = d2; metierMeilleur = memeMetier;
                    }
                }
                if (meilleur < 0) { perdus++; continue; }
                Labor l = libres[meilleur];
                libres.RemoveAt(meilleur);
                // remise telle qu'enregistrée : un objet reverrouillé reste noté mais n'est pas posé (Apparence)
                Apparence.Remettre(l, en.Chapeau, en.Teinte, en.Sac);
                remis++;
            }
            Plugin.Log.LogInfo("[Garde-robe] Apparences rechargées : " + remis + " (non retrouvés : " + perdus + ").");
        }
    }
}

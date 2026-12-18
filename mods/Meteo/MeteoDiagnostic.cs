// Diagnostic des surfaces et des nuages (fiche docs/design/meteo-suite.md, 3.1 et lot A), en lecture seule.
// Une fois par partie, 8 s après le niveau prêt (morceaux de terrain et blocs affichés), si DiagnosticSurfaces est actif :
// - « [Météo] surfaces : … » : chemin de rendu de la caméra, post-traitement et réflexions en espace écran, puis pour
//   3 matériaux de terrain, 3 de blocs (couche 10) et 2 de nature (couche 17) : shader et propriétés présentes parmi
//   _Color, _Glossiness, _Shininess, _SpecColor, _Metallic, _Threshold ; matériaux FlatWorld créés ; shader des nuages ;
// - « [Météo] surfaces : conclusion cas A/B/C » : règle de décision du lot D (A brillance sur terrain et blocs,
//   B couleur seule, C rien d'utilisable) ;
// - « [Météo] nuages : champs Clouds …, vent appliqué par … » : champs du composant Clouds et propriétés de son matériau.
// Rien n'est écrit dans le jeu. Une seule recherche de renderers (au chargement), aucune allocation ensuite.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    internal static class MeteoDiagnostic
    {
        const int CoucheBlocs = 10, CoucheNature = 17;
        static readonly string[] Proprietes = { "_Color", "_Glossiness", "_Shininess", "_SpecColor", "_Metallic", "_Threshold" };
        static readonly string[] ProprietesNuages = { "_Color", "_TintColor", "_Density", "_Cutoff", "_Threshold", "_Coverage", "_Speed", "_Glossiness" };
        static readonly string[] MotsVent = { "vent", "wind", "vitesse", "speed", "scroll", "offset", "direction", "deplacement" };

        static bool _fait = true;
        static float _quand;

        internal static void Demarrer()
        {
            _fait = !Plugin.DiagnosticSurfaces.Value;
            _quand = Time.realtimeSinceStartup + 8f;
        }

        internal static void Tick()
        {
            if (_fait || Time.realtimeSinceStartup < _quand) return;
            _fait = true;
            try { Ecrire(); }
            catch (Exception e) { Meteo.Erreur("diagnostic des surfaces", e); }
        }

        sealed class Groupe
        {
            internal readonly string Nom;
            internal readonly int Max;
            internal readonly List<Material> Mats = new List<Material>();
            internal int Renderers;
            internal Groupe(string nom, int max) { Nom = nom; Max = max; }
            internal bool Plein { get { return Mats.Count >= Max; } }
            internal void Ajouter(Material m)
            {
                Renderers++;
                if (m == null || Plein || Mats.Contains(m)) return;
                // de préférence des shaders différents : on n'en garde un deuxième identique qu'en dernier recours
                for (int i = 0; i < Mats.Count; i++)
                    if (Mats[i].shader == m.shader && Renderers < 200) return;
                Mats.Add(m);
            }
        }

        static void Ecrire()
        {
            var sb = new StringBuilder(512);
            Camera cam = Camera.main;
            string chemin = cam != null ? cam.actualRenderingPath.ToString() : "pas de caméra";
            bool post = false, ssr = false;
            string effets = "";
            if (cam != null)
            {
                foreach (Behaviour b in cam.GetComponents<Behaviour>())
                {
                    if (b == null || b is Camera) continue;
                    string n = b.GetType().Name;
                    if (n == "AudioListener" || n == "FlareLayer" || n == "GUILayer") continue;
                    effets += (effets.Length > 0 ? ", " : "") + n + (b.enabled ? "" : " (inactif)");
                    if (n.IndexOf("PostProcess", StringComparison.OrdinalIgnoreCase) >= 0 && b.enabled)
                    {
                        post = true;
                        object profil = Lire(b, "profile");
                        object reflets = profil != null ? Lire(profil, "screenSpaceReflection") : null;
                        object actif = reflets != null ? Lire(reflets, "enabled") : null;
                        if (actif is bool && (bool)actif) ssr = true;
                    }
                    if (n.IndexOf("ScreenSpaceReflection", StringComparison.OrdinalIgnoreCase) >= 0 && b.enabled) ssr = true;
                }
            }

            var terrain = new Groupe("terrain", 3);
            var blocs = new Groupe("blocs", 3);
            var nature = new Groupe("nature", 2);
            MeshRenderer[] tous = UnityEngine.Object.FindObjectsOfType<MeshRenderer>();
            for (int i = 0; i < tous.Length; i++)
            {
                MeshRenderer r = tous[i];
                if (r == null) continue;
                int couche = r.gameObject.layer;
                if (couche == CoucheBlocs) blocs.Ajouter(r.sharedMaterial);
                else if (couche == CoucheNature) nature.Ajouter(r.sharedMaterial);
                else if (!terrain.Plein && r.GetComponent<MegaVoxelGeo>() != null) terrain.Ajouter(r.sharedMaterial);
            }

            // matériaux FlatWorld (MatExtender, 56 au plus, créés à la demande)
            int flatCrees = 0;
            string flatShader = "";
            var flat = new Groupe("FlatWorld", 3);
            try
            {
                Type tm = AccessTools.TypeByName("Brix.Engine.FlatWorld.MatExtender");
                FieldInfo f = tm != null ? AccessTools.Field(tm, "FlatWorldMaterials") : null;
                Material[] mats = f != null ? f.GetValue(null) as Material[] : null;
                if (mats != null)
                    for (int i = 0; i < mats.Length; i++)
                        if (mats[i] != null) { flatCrees++; flat.Ajouter(mats[i]); }
                flatShader = mats == null ? "introuvable" : flatCrees + "/" + mats.Length + " créés " + Liste(flat);
            }
            catch (Exception e) { flatShader = "erreur " + e.GetType().Name; }

            // nuages
            Component nuages = null;
            Material matNuages = null;
            Type tc = AccessTools.TypeByName("Brix.Game.Components.Skybox.Clouds");
            if (tc != null)
            {
                nuages = UnityEngine.Object.FindObjectOfType(tc) as Component;
                if (nuages != null)
                {
                    Renderer rn = nuages.GetComponentInChildren<Renderer>(true);
                    if (rn != null) matNuages = rn.sharedMaterial;
                }
            }

            sb.Append("[Météo] surfaces : rendu ").Append(chemin)
              .Append(", post-traitement ").Append(post ? "oui" : "non")
              .Append(", réflexions en espace écran ").Append(ssr ? "oui" : "non")
              .Append(" (caméra : ").Append(effets.Length > 0 ? effets : "aucun effet").Append(")")
              .Append(", terrain ").Append(Liste(terrain))
              .Append(", blocs ").Append(Liste(blocs))
              .Append(", nature ").Append(Liste(nature))
              .Append(", FlatWorld ").Append(flatShader)
              .Append(", nuages ").Append(matNuages != null ? Decrire(matNuages, ProprietesNuages) : (tc == null ? "type Clouds introuvable" : nuages == null ? "absents" : "sans matériau"))
              .Append('.');
            Plugin.Log.LogInfo(sb.ToString());

            Plugin.Log.LogInfo("[Météo] surfaces : conclusion " + Conclusion(terrain.Mats.Count > 0 ? terrain : flat, blocs) + ".");
            Plugin.Log.LogInfo(Nuages(tc, nuages));
        }

        static string Conclusion(Groupe terrain, Groupe blocs)
        {
            bool tB = Brillance(terrain), bB = Brillance(blocs), tC = Couleur(terrain), bC = Couleur(blocs);
            string manque = terrain.Mats.Count == 0 ? " (aucun matériau de terrain trouvé, à confirmer)"
                : blocs.Mats.Count == 0 ? " (aucun bloc posé sur la carte, à confirmer sur une carte avec un château)" : "";
            if (tB && bB) return "cas A (brillance disponible sur le terrain et les blocs : assombrir et faire briller)" + manque;
            if ((tB || tC) && (bB || bC)) return "cas B (couleur sans brillance partout : assombrissement seul" +
                (tB ? ", brillance sur le terrain seulement" : bB ? ", brillance sur les blocs seulement" : "") + ")" + manque;
            if (tB || tC) return "cas B partiel (terrain seulement : " + terrain.Nom + " a _Color, pas les blocs)" + manque;
            if (bB || bC) return "cas B partiel (blocs seulement : le terrain n'a ni _Color ni brillance)" + manque;
            return "cas C (ni _Color ni brillance sur le terrain et les blocs : surfaces mouillées abandonnées, flaques seules)" + manque;
        }

        static bool Brillance(Groupe g)
        {
            for (int i = 0; i < g.Mats.Count; i++)
            {
                Material m = g.Mats[i];
                if (m.HasProperty("_Glossiness") || m.HasProperty("_Shininess")) return true;
            }
            return false;
        }

        static bool Couleur(Groupe g)
        {
            for (int i = 0; i < g.Mats.Count; i++) if (g.Mats[i].HasProperty("_Color")) return true;
            return false;
        }

        static string Liste(Groupe g)
        {
            if (g.Mats.Count == 0) return "aucun";
            string s = "";
            for (int i = 0; i < g.Mats.Count; i++) s += (i > 0 ? " ; " : "") + Decrire(g.Mats[i], Proprietes);
            return s;
        }

        static string Decrire(Material m, string[] proprietes)
        {
            string p = "";
            for (int i = 0; i < proprietes.Length; i++)
                if (m.HasProperty(proprietes[i])) p += (p.Length > 0 ? ", " : "") + proprietes[i];
            return (m.shader != null ? m.shader.name : "sans shader") + " [" + (p.Length > 0 ? p : "aucune") + "]";
        }

        static string Nuages(Type tc, Component nuages)
        {
            if (tc == null) return "[Météo] nuages : type Clouds introuvable, vent appliqué par rien.";
            string champs = "", vent = "";
            const BindingFlags f = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (FieldInfo c in tc.GetFields(f))
            {
                champs += (champs.Length > 0 ? ", " : "") + c.Name + " (" + c.FieldType.Name + ")";
                string n = c.Name.ToLowerInvariant();
                for (int i = 0; i < MotsVent.Length; i++)
                    if (n.Contains(MotsVent[i])) { vent += (vent.Length > 0 ? ", " : "") + c.Name; break; }
            }
            string methodes = "";
            foreach (MethodInfo m in tc.GetMethods(f))
            {
                if (m.IsSpecialName) continue;
                methodes += (methodes.Length > 0 ? ", " : "") + m.Name;
            }
            return "[Météo] nuages : champs Clouds " + (champs.Length > 0 ? champs : "aucun") +
                " ; méthodes " + (methodes.Length > 0 ? methodes : "aucune") +
                " ; vent appliqué par " + (vent.Length > 0 ? vent : "rien") +
                (nuages == null ? " (aucune instance dans la scène)." : ".");
        }

        static object Lire(object o, string nom)
        {
            if (o == null) return null;
            const BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type t = o.GetType();
            FieldInfo c = t.GetField(nom, f);
            if (c != null) return c.GetValue(o);
            PropertyInfo p = t.GetProperty(nom, f);
            return p != null && p.GetIndexParameters().Length == 0 ? p.GetValue(o, null) : null;
        }
    }
}

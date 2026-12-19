// Journal de diagnostic des brouettes (rapport du 18/12 : des ressources posées au sol là où se trouvait une brouette
// qui n'y est plus). Rien ne change dans le jeu : on note
//   - chaque activation / désactivation d'une brouette (nom, identifiant, position, état, contenu, pousseur) ;
//   - chaque objet posé au sol (SoulevableExtender.Deposer) et chaque vidage d'un contenant (Recepteur.DropAll), en
//     disant si une brouette présente ou disparue depuis moins d'une minute était à moins de 3 m ;
//   - où finit un objet refusé par un chantier de brouette (5 s puis 30 s après le refus).
// Les lignes ordinaires sont plafonnées (Brouette.Jrn) ; celles qui touchent une brouette le sont plus largement.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Game.Semantique;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Logistique
{
    internal static class BrouetteTraces
    {
        const float RayonBrouette = 3f, MemoireDisparues = 60f;
        const int MaxDisparues = 16;

        struct Disparue { public Vector3 pos; public float t; public int id; }
        static readonly Disparue[] _disparues = new Disparue[MaxDisparues];
        static int _nDisparues, _iDisparue;

        class Refus { public GameObject o; public string nom; public Vector3 chantier; public float t; public int etape; }
        static readonly List<Refus> _refus = new List<Refus>();

        internal static void Init(Harmony h)
        {
            try
            {
                Type ext = AccessTools.TypeByName("Brix.Game.Components.SoulevableExtender");
                MethodInfo dep = null;
                if (ext != null)
                    foreach (MethodInfo m in ext.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                        if (m.Name == "Deposer" && m.GetParameters().Length == 1 && !m.GetParameters()[0].ParameterType.IsValueType) { dep = m; break; }
                if (dep == null) Plugin.Log.LogWarning("[Brouette] SoulevableExtender.Deposer introuvable : objets posés au sol non journalisés.");
                else
                {
                    h.Patch(dep, postfix: new HarmonyMethod(typeof(BrouetteTraces).GetMethod("DeposerPostfix")));
                    Plugin.Log.LogInfo("Patch OK : brouette, objets posés au sol journalisés (SoulevableExtender.Deposer(" + dep.GetParameters()[0].ParameterType.Name + "))");
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] journal des objets posés au sol : " + e.Message); }
            try
            {
                MethodInfo da = AccessTools.Method(typeof(Recepteur), "DropAll", Type.EmptyTypes);
                h.Patch(da, prefix: new HarmonyMethod(typeof(BrouetteTraces).GetMethod("DropAllPrefix")),
                    postfix: new HarmonyMethod(typeof(BrouetteTraces).GetMethod("DropAllPostfix")));
                Plugin.Log.LogInfo("Patch OK : brouette, contenants vidés au sol journalisés (Recepteur.DropAll)");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] journal des contenants vidés : " + e.Message); }
        }

        static string Pos(Vector3 p) { return "(" + p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0") + ")"; }

        // ---------------------------------------------------------------- vie des brouettes (OnEnable / OnDisable)
        internal static void Vie(BrouetteObjet b, bool active)
        {
            try
            {
                Vector3 p = b.transform.position;
                if (!active)
                {
                    _disparues[_iDisparue] = new Disparue { pos = p, t = Time.realtimeSinceStartup, id = b.GetInstanceID() };
                    _iDisparue = (_iDisparue + 1) % MaxDisparues;
                    if (_nDisparues < MaxDisparues) _nDisparues++;
                }
                if (!Brouette.Jrn("vie", 60)) return;
                Recepteur r = b.GetComponent<Recepteur>();
                int n = r == null ? 0 : r.StoredItems.Count;
                Plugin.Log.LogInfo("[Brouette] brouette " + b.GetInstanceID() + " « " + b.name + " » " + (active ? "activée" : "désactivée") + " à " + Pos(p)
                    + " (état " + b.state + ", " + n + " objet(s)" + (b.owner != null ? ", poussée par " + b.owner.name : "")
                    + (b.hasHomePos ? ", place " + Pos(b.homePos) : "") + ").");
            }
            catch { }
        }

        // brouette présente ou disparue récemment près de p (texte, ou null)
        static string BrouettePres(Vector3 p)
        {
            float r2 = RayonBrouette * RayonBrouette;
            foreach (BrouetteObjet b in Brouette.Barrows)
            {
                if (b == null) continue;
                float d2 = (b.transform.position - p).sqrMagnitude;
                if (d2 < r2) return "brouette " + b.GetInstanceID() + " à " + Mathf.Sqrt(d2).ToString("0.0") + " m (état " + b.state + ")";
            }
            float t = Time.realtimeSinceStartup;
            for (int i = 0; i < _nDisparues; i++)
            {
                Disparue d = _disparues[i];
                if (t - d.t > MemoireDisparues) continue;
                float d2 = (d.pos - p).sqrMagnitude;
                if (d2 < r2) return "brouette " + d.id + " DÉSACTIVÉE il y a " + (t - d.t).ToString("0") + " s à " + Mathf.Sqrt(d2).ToString("0.0") + " m";
            }
            return null;
        }

        // ---------------------------------------------------------------- objets posés au sol
        public static void DeposerPostfix(object __0)
        {
            // relecture : les deux plafonds atteints, rien à préparer (appelé à chaque dépôt)
            if (Brouette.JrnEpuise("sol-brouette", 100) && Brouette.JrnEpuise("sol", 40)) return;
            try
            {
                GameObject go = __0 as GameObject;
                if (go == null) { Component c = __0 as Component; if (c != null) go = c.gameObject; }
                if (go == null) return;
                Vector3 p = go.transform.position;
                string pres = BrouettePres(p);
                if (pres != null) { if (Brouette.Jrn("sol-brouette", 100)) Plugin.Log.LogInfo("[Brouette] objet posé au sol : « " + go.name + " » à " + Pos(p) + " ; " + pres + "."); }
                else if (Brouette.Jrn("sol", 40)) Plugin.Log.LogInfo("[Brouette] objet posé au sol : « " + go.name + " » à " + Pos(p) + " (aucune brouette à moins de 3 m).");
            }
            catch { }
        }

        public static void DropAllPrefix(Recepteur __instance, out int __state)
        {
            __state = 0;
            try { if (__instance != null) __state = __instance.StoredItems.Count; } catch { }
        }

        public static void DropAllPostfix(Recepteur __instance, int __state)
        {
            if (__state <= 0 || __instance == null) return;
            try
            {
                bool brouette = __instance.GetComponent<BrouetteObjet>() != null;
                Vector3 p = __instance.transform.position;
                if (!(brouette ? Brouette.Jrn("vidage-brouette", 60) : Brouette.Jrn("vidage", 20))) return;
                string pres = brouette ? null : BrouettePres(p);
                Plugin.Log.LogInfo("[Brouette] " + (brouette ? "brouette " : "contenant ") + __instance.GetInstanceID() + " « " + __instance.name + " » vidé au sol à " + Pos(p)
                    + " : " + __state + " objet(s), " + __instance.StoredItems.Count + " resté(s) dedans" + (pres != null ? " ; " + pres + "." : "."));
            }
            catch { }
        }

        // ---------------------------------------------------------------- objets refusés par un chantier de brouette
        internal static void SuivreRefus(GameObject o, Vector3 chantier)
        {
            if (o == null || _refus.Count >= 8) return;
            _refus.Add(new Refus { o = o, nom = o.name, chantier = chantier, t = Time.realtimeSinceStartup });
        }

        internal static void Tick()
        {
            if (_refus.Count == 0) return;
            float t = Time.realtimeSinceStartup;
            for (int i = _refus.Count - 1; i >= 0; i--)
            {
                Refus r = _refus[i];
                float delai = r.etape == 0 ? 5f : 30f;
                if (t - r.t < delai) continue;
                try { Plugin.Log.LogInfo("[Brouette] objet refusé par le chantier de brouette à " + Pos(r.chantier) + ", " + delai.ToString("0") + " s après : « " + r.nom + " » " + Ou(r.o) + "."); }
                catch { }
                r.etape++;
                if (r.etape >= 2) _refus.RemoveAt(i);
            }
        }

        static string Ou(GameObject o)
        {
            if (o == null) return "détruit";
            if (!o.activeInHierarchy) return "inactif (rangé dans la réserve ou caché)";
            Vector3 p = o.transform.position;
            Transform par = o.transform.parent;
            Labor l = par == null ? null : par.GetComponentInParent<Labor>();
            if (l != null) return "porté par " + l.name + " à " + Pos(p);
            Recepteur rec = par == null ? null : par.GetComponentInParent<Recepteur>();
            if (rec != null) return "rangé dans « " + rec.name + " » (" + rec.GetInstanceID() + ") à " + Pos(p);
            string pres = BrouettePres(p);
            return "au sol à " + Pos(p) + (pres != null ? " ; " + pres : "");
        }
    }
}

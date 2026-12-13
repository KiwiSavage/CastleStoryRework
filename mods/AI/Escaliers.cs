// Escaliers étroits (ex. blueprint « Stackable storage Spiral stairs » : 20 palettes sur plusieurs étages, un seul
// colimaçon d'une case de large) : les Bricktrons se bloquent mutuellement sur les marches.
//
// 1. Croisement : le jeu ne laisse un Bricktron traverser un allié que si sa profession le permet
//    (LocomotionMovementState.CanPassThroughBlocker → Profession.CanPassThrough) ; sinon il attend, puis abandonne son
//    pas et recalcule (arrêts, à-coups). Ici, après AttenteAvantCroisement secondes bloqué par le MÊME allié, il passe.
// 2. Palettes accessibles : le choix de la palette (KnowledgeUtility.StorageDistance = distance - bonus de remplissage)
//    ne voit qu'une distance à vol d'oiseau ; une palette 6 étages plus haut paraît aussi proche qu'une palette au sol
//    à 6 cases, alors qu'il faut tout un escalier. Chaque bloc de dénivelé compte en plus PenaliteHauteurParBloc.
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Escaliers
    {
        class Wait { public object blocker; public float since; public bool granted; }
        static readonly Dictionary<object, Wait> _waits = new Dictionary<object, Wait>();
        static int _passes;
        static float _nextReport, _nextClean;
        static Func<object, object, bool> _allied;

        internal static void Init(Harmony h)
        {
            Type lms = AccessTools.TypeByName("Brix.Game.Locomotion.LocomotionMovementState");
            h.Patch(AccessTools.Method(lms, "CanPassThroughBlocker"),
                postfix: new HarmonyMethod(typeof(Escaliers).GetMethod("CanPassPostfix")));
            Type ku = AccessTools.TypeByName("Brix.Game.AI.KnowledgeSpace.KnowledgeUtility");
            h.Patch(AccessTools.Method(ku, "StorageDistance"),
                postfix: new HarmonyMethod(typeof(Escaliers).GetMethod("StorageDistancePostfix")));
            try
            {
                Type aff = AccessTools.TypeByName("Brix.Game.Affiliation");
                Type fac = AccessTools.TypeByName("Faction") ?? AccessTools.TypeByName("Brix.Game.Faction");
                MethodInfo isAllied = null;
                if (aff != null)
                    foreach (MethodInfo m in aff.GetMethods(BindingFlags.Static | BindingFlags.Public))
                        if (m.Name == "IsAllied" && m.GetParameters().Length == 2 && fac != null &&
                            m.GetParameters()[0].ParameterType == fac && m.GetParameters()[1].ParameterType == fac) { isAllied = m; break; }
                if (isAllied != null) _allied = (a, b) => (bool)isAllied.Invoke(null, new[] { a, b });
            }
            catch { }
        }

        static object Faction(object component)
        {
            try { return Traverse.Create(component).Property("faction").GetValue(); } catch { return null; }
        }

        public static void CanPassPostfix(object __instance, object __0, ref bool __result)
        {
            if (__result || __0 == null) return;
            float delay = Plugin.CrossingDelay.Value;
            if (delay <= 0f) return;
            try
            {
                if (__0 is UnityEngine.Object && (UnityEngine.Object)__0 == null) return;
                float now = Time.time;
                if (now > _nextClean) { _nextClean = now + 30f; _waits.Clear(); }
                Wait w;
                if (!_waits.TryGetValue(__instance, out w) || w.blocker != __0 || now - w.since > delay + 3f)
                {
                    _waits[__instance] = new Wait { blocker = __0, since = now };
                    return;
                }
                if (now - w.since < delay) return;
                object me = Traverse.Create(__instance).Field("Locomotion").GetValue();
                object other = Traverse.Create(__0).Field("Locomotion").GetValue();
                if (me == null || other == null) return;
                object fa = Faction(me), fb = Faction(other);
                if (fa == null || fb == null) return;
                bool allied = fa == fb || (_allied != null && _allied(fa, fb));
                if (!allied) return;
                __result = true;
                // 0.41.1 : le jeu redemande à chaque pas tant que le croisement dure ; on compte un épisode
                // (une paire Bricktron / allié bloquant), pas chaque appel
                if (!w.granted) { w.granted = true; _passes++; }
                Report();
            }
            catch { }
        }

        public static void StorageDistancePostfix(object __0, object __1, ref float __result)
        {
            float k = Plugin.StorageHeightPenalty.Value;
            if (k <= 0f || __result >= float.MaxValue / 2f) return;
            try
            {
                Component a = __0 as Component, b = __1 as Component;
                if (a == null || b == null) return;
                float dy = Mathf.Abs(b.transform.position.y - a.transform.position.y);
                if (dy > 1.5f) __result += (dy - 1f) * k;
            }
            catch { }
        }

        static void Report()
        {
            float now = Time.time;
            if (now < _nextReport) return;
            _nextReport = now + 120f;
            if (_passes == 0) return;
            Plugin.Log.LogInfo("[Escaliers] 2 dernières minutes : " + _passes + " croisement(s) autorisé(s) entre Bricktrons bloqués l'un par l'autre (épisodes).");
            _passes = 0;
        }
    }
}

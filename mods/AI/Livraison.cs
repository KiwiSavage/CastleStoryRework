// Livraison : un Bricktron qui a déjà des matériaux en main les apporte au chantier au lieu d'aller les ranger.
//
// Défaut du jeu d'origine (BuildGoal.IsMatchFor) : le dernier test vérifie que l'ouvrier a de la place pour
// RAMASSER le matériau voulu (labor.recepteur.HasRoomFor(labor.Find(...))). Mains pleines de planches, la réponse
// est non, donc tous les blocs du chantier sont refusés alors que GetWorkNode sait livrer directement ce qu'il porte
// (« FirstThatFitsIn »). L'ouvrier retombe dans la tâche Inactif, dont la première règle est « si tu portes quelque
// chose, va le ranger » → planches posées sur les palettes.
//
// 1. Postfix sur BuildGoal.IsMatchFor : si le bloc a été refusé, que ce n'est pas une démolition, et que l'ouvrier
//    porte quelque chose qui rentre dans ce bloc, on refait les autres vérifications du jeu et on accepte.
// 2. Prefix sur IdleProject._GetInstruction : un ouvrier inscrit à un chantier « Bâtir » qui a encore du travail
//    garde ses matériaux quelques secondes (au lieu de les ranger tout de suite), le temps que le chantier
//    lui redonne un bloc.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Game.Semantique;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Livraison
    {
        static MethodInfo _canReach, _isCase, _natureBlocker;
        static Type _xyzType;
        static MethodInfo _xyzFromVector3;
        static int _fixes, _holds;
        static float _nextReport;

        internal static void Init()
        {
            _canReach = AccessTools.Method(typeof(BuildGoal), "CanReachWithKnowledge");
            _isCase = AccessTools.Method(typeof(BuildGoal), "IsCaseBlueprint");
            Type nr = AccessTools.TypeByName("Brix.Game.Components.NatureRegistry") ?? AccessTools.TypeByName("NatureRegistry");
            _xyzType = AccessTools.TypeByName("Brix.Engine.XYZ");
            if (_xyzType != null) _xyzFromVector3 = AccessTools.Method(_xyzType, "FromVector3", new[] { typeof(Vector3) });
            if (nr != null && _xyzType != null) _natureBlocker = AccessTools.Method(nr, "HasNatureBlockerAt", new[] { _xyzType });
        }

        static readonly int[] _why = new int[8];
        static readonly string[] _whyNames = { "rien en main", "démolition", "ne rentre pas", "plan non valide",
            "arbre/rocher", "case du plan", "inaccessible", "exception" };

        public static void IsMatchForPostfix(BuildGoal __instance, Labor labor, ref bool __result)
        {
            if (__result || !Plugin.DeliverCarried.Value) return;
            int why = -1;
            try
            {
                if (__instance == null || labor == null || labor.recepteur == null || labor.recepteur.IsEmpty()) { why = 0; return; }
                if (__instance.IsAnti) { why = 1; return; }
                Recepteur target = __instance.recepteur;
                if (target == null || labor.recepteur.FirstThatFitsIn(target) == null) { why = 2; return; }
                Blueprint bp = __instance.Blueprint;
                if (bp == null || !HasFlags(bp.State)) { why = 3; return; }
                if (_natureBlocker != null && _xyzFromVector3 != null)
                {
                    object xyz = _xyzFromVector3.Invoke(null, new object[] { __instance.transform.position });
                    if ((bool)_natureBlocker.Invoke(null, new[] { xyz })) { why = 4; return; }
                }
                if (_isCase != null && (bool)_isCase.Invoke(__instance, new object[] { labor })) { why = 5; return; }
                if (_canReach != null && !(bool)_canReach.Invoke(__instance, new object[] { labor })) { why = 6; return; }
                __result = true;
                _fixes++;
            }
            catch { why = 7; }
            finally
            {
                if (why >= 0) _why[why]++;
                Report();
            }
        }

        // --- Garde des matériaux pendant quelques secondes au lieu de filer les ranger
        static readonly Dictionary<Labor, float> _since = new Dictionary<Labor, float>();
        static readonly Dictionary<Labor, float> _lastSeen = new Dictionary<Labor, float>();
        static object _emptyPackage;
        static MethodInfo _varSet;

        public static bool IdleGetInstructionPrefix(object __instance, Labor labor, object result)
        {
            if (Rateliers.TryGiveJob(labor, result)) return false;   // regroupement des râteliers (prioritaire)
            if (Palettes.TryGiveJob(labor, result)) return false;    // palettes réservées
            // Garde désactivée (0.19.3) : sur toute une partie, elle n'a jamais permis une seule livraison directe
            // (« 0 livraison(s) directe(s) autorisée(s) » : un Bricktron chargé ne peut pas grimper, ses blocs sont
            // « inaccessibles ») ; elle ne faisait qu'immobiliser les Bricktrons chargés pendant 8 s, très souvent.
            float grace = 0f;
            if (grace <= 0f || labor == null || result == null) return true;
            try
            {
                if (labor.recepteur == null || labor.recepteur.IsEmpty()) { _since.Remove(labor); return true; }
                float now = Time.time;
                float last;
                if (!_lastSeen.TryGetValue(labor, out last) || now - last > 3f) _since[labor] = now; // nouvel épisode
                _lastSeen[labor] = now;
                if (now - _since[labor] > grace) return true;     // délai écoulé : le jeu peut ranger
                if (!InActiveBuildCrew(labor)) return true;
                if (!SetEmpty(result)) return true;
                _holds++;
                Report();
                return false;                                     // on attend sans rien faire
            }
            catch { return true; }
        }

        static int _validMask = -1;
        static bool HasFlags(object state)
        {
            Type t = state.GetType();
            if (_validMask < 0)
                _validMask = Convert.ToInt32(Enum.Parse(t, "valid")) | Convert.ToInt32(Enum.Parse(t, "buildable"));
            return (Convert.ToInt32(state) & _validMask) == _validMask;
        }

        static Project[] _projects = new Project[0];
        static float _projectsAt = -100f;
        static bool InActiveBuildCrew(Labor labor)
        {
            if (Time.time - _projectsAt > 1f) { _projects = UnityEngine.Object.FindObjectsOfType<Project>(); _projectsAt = Time.time; }
            foreach (Project p in _projects)
            {
                if (p == null || p.GetType().Name != "BuildProject") continue;
                if (p.GoalCounts() <= 0) continue;
                if (p.Crew().Contains(labor)) return true;
            }
            return false;
        }

        static bool SetEmpty(object var)
        {
            if (_varSet == null)
            {
                Type vt = var.GetType();
                Type pkg = vt.GetGenericArguments().Length == 1 ? vt.GetGenericArguments()[0] : null;
                if (pkg == null) return false;
                FieldInfo f = pkg.GetField("Empty", BindingFlags.Public | BindingFlags.Static);
                PropertyInfo pi = f == null ? pkg.GetProperty("Empty", BindingFlags.Public | BindingFlags.Static) : null;
                _emptyPackage = f != null ? f.GetValue(null) : (pi != null ? pi.GetValue(null, null) : null);
                _varSet = vt.GetMethod("Set", new[] { pkg });
                if (_varSet == null || _emptyPackage == null) { _varSet = null; return false; }
            }
            _varSet.Invoke(var, new[] { _emptyPackage });
            return true;
        }

        static void Report()
        {
            float now = Time.time;
            if (now < _nextReport) return;
            _nextReport = now + 60f;
            if (_fixes > 0 || _holds > 0)
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 1; i < _why.Length; i++) if (_why[i] > 0) sb.Append(_whyNames[i]).Append(' ').Append(_why[i]).Append(", ");
                Plugin.Log.LogInfo("[Livraison] dernière minute : " + _fixes + " livraison(s) directe(s) autorisée(s), " +
                                   _holds + " rangement(s) retenu(s)" + (sb.Length > 0 ? " ; refus : " + sb.ToString().TrimEnd(',', ' ') : "") + ".");
            }
            _fixes = 0; _holds = 0;
            for (int i = 0; i < _why.Length; i++) _why[i] = 0;
        }
    }
}

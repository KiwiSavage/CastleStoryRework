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
// 2. Prefix sur IdleProject._GetInstruction : râteliers et palettes réservées (Rateliers, Palettes).
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Engine;
using Brix.Engine.Nature;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Game.Semantique;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Livraison
    {
        // 0.41.1 : délégués au lieu de MethodInfo.Invoke (plus d'object[] à chaque bloc évalué) ; NatureRegistry est
        // dans Brix.Engine.Nature (l'ancien nom Brix.Game.Components.NatureRegistry n'existait pas)
        internal static Func<BuildGoal, Labor, bool> CanReach, IsCase;
        static int _fixes;
        static float _nextReport;

        internal static void Init()
        {
            CanReach = Delegue(AccessTools.Method(typeof(BuildGoal), "CanReachWithKnowledge"));
            IsCase = Delegue(AccessTools.Method(typeof(BuildGoal), "IsCaseBlueprint"));
        }

        static Func<BuildGoal, Labor, bool> Delegue(MethodInfo m)
        {
            if (m == null) return null;
            try { return (Func<BuildGoal, Labor, bool>)Delegate.CreateDelegate(typeof(Func<BuildGoal, Labor, bool>), m); }
            catch (Exception e) { Plugin.Log.LogWarning("[Livraison] délégué " + m.Name + " impossible : " + e.Message); return null; }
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
                if (NatureRegistry.HasNatureBlockerAt(XYZ.FromVector3(__instance.transform.position))) { why = 4; return; }
                if (IsCase != null && IsCase(__instance, labor)) { why = 5; return; }
                if (CanReach != null && !CanReach(__instance, labor)) { why = 6; return; }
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

        // Prefix sur IdleProject._GetInstruction : regroupement des râteliers puis palettes réservées.
        // (La garde des matériaux de 0.19.x, désactivée depuis 0.19.3, est retirée en 0.41.1 : code mort.)
        public static bool IdleGetInstructionPrefix(object __instance, Labor labor, object result)
        {
            if (Rateliers.TryGiveJob(labor, result)) return false;   // regroupement des râteliers (prioritaire)
            if (Palettes.TryGiveJob(labor, result)) return false;    // palettes réservées
            return true;
        }

        static int _validMask = -1;
        static bool HasFlags(object state)
        {
            Type t = state.GetType();
            if (_validMask < 0)
                _validMask = Convert.ToInt32(Enum.Parse(t, "valid")) | Convert.ToInt32(Enum.Parse(t, "buildable"));
            return (Convert.ToInt32(state) & _validMask) == _validMask;
        }

        static void Report()
        {
            float now = Time.time;
            if (now < _nextReport) return;
            _nextReport = now + 60f;
            if (_fixes > 0)
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 1; i < _why.Length; i++) if (_why[i] > 0) sb.Append(_whyNames[i]).Append(' ').Append(_why[i]).Append(", ");
                Plugin.Log.LogInfo("[Livraison] dernière minute : " + _fixes + " livraison(s) directe(s) autorisée(s)" +
                                   (sb.Length > 0 ? " ; refus : " + sb.ToString().TrimEnd(',', ' ') : "") + ".");
            }
            _fixes = 0;
            for (int i = 0; i < _why.Length; i++) _why[i] = 0;
        }
    }
}

// Soldats : viser en priorité les ennemis qui attaquent les murs, les structures ou les Bricktrons.
//
// - Le jeu passe l'attaquant à chaque dégât : ApplyDamage(valeur, attacker) sur PlacedBlockDamageReceiver (blocs),
//   MultiBlockDamageReceiver / ObjectDamageReceiver (structures, objets), BricktronDamageReceiver (Bricktrons).
//   Postfix : l'attaquant est noté avec l'heure.
// - Choix de la cible (LaborInstinct.FightableEnemy(out validEnemy, out isClose, out priority)) : le jeu parcourt les
//   ennemis à portée du plus proche au plus loin. Postfix : si un ennemi à portée a fait des dégâts depuis moins de
//   MemoireAttaqueSecondes et que le soldat peut le combattre de la même façon (distance / corps à corps), il devient
//   la cible. Une cible de priorité ≥ 4 choisie par le jeu (menace directe) est conservée.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Game.AI;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Soldats
    {
        static readonly Dictionary<GameObject, float> _attackers = new Dictionary<GameObject, float>();
        static MethodInfo _inner;
        static FieldInfo _laborField;
        static int _retargets;
        static float _nextReport, _nextCleanup;

        internal static void Init(Harmony h)
        {
            Type li = AccessTools.TypeByName("LaborInstinct");
            if (li == null) throw new Exception("LaborInstinct introuvable");
            _laborField = AccessTools.Field(li, "labor");
            MethodInfo outer = null;
            foreach (MethodInfo m in li.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (m.Name != "FightableEnemy") continue;
                if (m.GetParameters().Length == 3) outer = m;
                else if (m.GetParameters().Length == 4) _inner = m;
            }
            if (outer == null || _inner == null || _laborField == null) throw new Exception("LaborInstinct.FightableEnemy introuvable");
            h.Patch(outer, postfix: new HarmonyMethod(typeof(Soldats).GetMethod("FightablePostfix")));

            string[] receivers = { "PlacedBlockDamageReceiver", "MultiBlockDamageReceiver", "ObjectDamageReceiver", "BricktronDamageReceiver" };
            int n = 0;
            foreach (string r in receivers)
            {
                Type t = AccessTools.TypeByName("Brix.Game.AI.Damage." + r);
                if (t == null) continue;
                foreach (MethodInfo m in t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (m.Name != "ApplyDamage" || m.IsAbstract) continue;
                    bool hasAttacker = false;
                    foreach (ParameterInfo p in m.GetParameters()) if (p.Name == "attacker" && p.ParameterType == typeof(GameObject)) hasAttacker = true;
                    if (!hasAttacker) continue;
                    h.Patch(m, postfix: new HarmonyMethod(typeof(Soldats).GetMethod("DamagePostfix")));
                    n++;
                }
            }
            Plugin.Log.LogInfo("Patch OK : soldats (cible prioritaire = qui attaque murs / structures / Bricktrons ; " + n + " sources de dégâts suivies)");
        }

        public static void DamagePostfix(GameObject attacker)
        {
            if (attacker == null || Plugin.PrioritizeAttackers.Value <= 0f) return;
            _attackers[attacker] = Time.time;
        }

        public static void FightablePostfix(object __instance, ref GameObject validEnemy, ref int priority)
        {
            float memory = Plugin.PrioritizeAttackers.Value;
            if (memory <= 0f || validEnemy == null || priority >= 4 || _attackers.Count == 0) return;
            float now = Time.time;
            if (now > _nextCleanup) { _nextCleanup = now + 5f; Cleanup(now, memory); if (_attackers.Count == 0) return; }
            float seen;
            if (_attackers.TryGetValue(validEnemy, out seen) && now - seen < memory) return;   // déjà la bonne cible
            try
            {
                Labor labor = _laborField.GetValue(__instance) as Labor;
                if (labor == null) return;
                // façon dont le soldat combat la cible actuelle (distance / corps à corps)
                object[] cur = { validEnemy, null, null, null };
                _inner.Invoke(__instance, cur);
                if (cur[1] == null) return;
                int curMode = Convert.ToInt32(cur[2]);
                foreach (GameObject e in labor.GetClosestEnemies(labor.GetAggroDistance(true)).ToList())
                {
                    if (e == null || e == validEnemy) continue;
                    if (!_attackers.TryGetValue(e, out seen) || now - seen >= memory) continue;
                    object[] args = { e, null, null, null };
                    _inner.Invoke(__instance, args);
                    if (args[1] == null || Convert.ToInt32(args[2]) != curMode) continue;
                    validEnemy = (GameObject)args[1];
                    priority = Convert.ToInt32(args[3]);
                    _retargets++;
                    break;
                }
            }
            catch { }
            Report();
        }

        static void Cleanup(float now, float memory)
        {
            var old = new List<GameObject>();
            foreach (var kv in _attackers) if (kv.Key == null || now - kv.Value >= memory) old.Add(kv.Key);
            foreach (GameObject g in old) _attackers.Remove(g);
        }

        static void Report()
        {
            float now = Time.time;
            if (now < _nextReport) return;
            _nextReport = now + 60f;
            if (_retargets > 0) Plugin.Log.LogInfo("[Soldats] dernière minute : " + _retargets + " changement(s) de cible vers un ennemi qui attaquait.");
            _retargets = 0;
        }
    }
}

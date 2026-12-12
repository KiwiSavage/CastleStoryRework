// Ordre de construction : deux corrections ajoutées à la priorité d'un bloc (BuildGoal.PriorityFor).
//
// 1. Dernier accès : chaque plan de bloc connaît ses positions d'« accès » (VProperty.access), les cases d'où un
//    Bricktron peut le poser. Si poser le bloc X remplit la DERNIÈRE case d'accès encore libre d'un bloc voisin Y
//    pas encore construit, Y deviendrait inaccessible (ou l'ouvrier se murerait). X passe alors loin derrière
//    (PenaliteDernierAcces), pour que Y soit posé d'abord.
// 2. Continuité : un Bricktron préfère continuer près du dernier bloc qu'il a pris, à la même hauteur ou plus bas
//    (BonusContinuite pour un bloc adjacent, décroissant jusqu'à 0 à RayonContinuite cases). L'ordre « de bas en
//    haut » du jeu est conservé : le bonus ne s'applique jamais à un bloc plus haut.
//
// Le calcul du « dernier accès » est mis en cache 1 s par bloc (il interroge le registre des volumes).
using System;
using System.Collections.Generic;
using Brix.Engine;
using Brix.Game.AI;
using Brix.Game.Components.Volumes;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Ordre
    {
        struct Cached { public float time; public int penalty; }
        static readonly Dictionary<int, Cached> _cache = new Dictionary<int, Cached>();
        static readonly Dictionary<Labor, Vector3> _lastGoal = new Dictionary<Labor, Vector3>();
        static int _penalized, _continued, _checked, _noCells, _neighbours;
        static float _nextReport, _nextCleanup;

        // Appelé à la fin de BuildGoal.PriorityFor (après la pénalité « bloc déjà visé »).
        public static void Adjust(BuildGoal goal, Labor labor, ref int priority)
        {
            try
            {
                if (goal == null || labor == null || goal.IsAnti) return;

                int pen = Plugin.LastAccessPenalty.Value;
                if (pen > 0 && WouldBlockNeighbour(goal)) { priority -= pen; _penalized++; }

                int bonus = Plugin.ContinuityBonus.Value;
                float radius = Plugin.ContinuityRadius.Value;
                Vector3 last;
                if (bonus > 0 && radius > 0f && _lastGoal.TryGetValue(labor, out last))
                {
                    Vector3 p = goal.transform.position;
                    if (p.y <= last.y + 0.5f)
                    {
                        float d = Vector3.Distance(p, last);
                        if (d < radius) { priority += (int)(bonus * (1f - d / radius)); _continued++; }
                    }
                }
            }
            catch { }
            Report();
        }

        // Postfix de BuildGoalProvider.ReactToAcceptedGoal : retient le dernier bloc pris par chaque Bricktron.
        public static void AcceptedPostfix(Labor labor, Goal goal)
        {
            try
            {
                if (labor == null || goal == null || !(goal is BuildGoal)) return;
                _lastGoal[labor] = goal.transform.position;
            }
            catch { }
        }

        static bool WouldBlockNeighbour(BuildGoal goal)
        {
            int id = goal.GetInstanceID();
            float now = Time.time;
            Cached c;
            if (_cache.TryGetValue(id, out c) && now - c.time < 1f) return c.penalty != 0;
            bool block = Compute(goal);
            _cache[id] = new Cached { time = now, penalty = block ? 1 : 0 };
            if (now > _nextCleanup) { _nextCleanup = now + 30f; Cleanup(now); }
            return block;
        }

        static readonly List<XYZ> _cells = new List<XYZ>();
        static bool Compute(BuildGoal goal)
        {
            IVolume own = goal.volume;
            if (own == null) return false;
            _cells.Clear();
            foreach (XYZ cell in own.blueprint) _cells.Add(cell);
            if (_cells.Count == 0 || _cells.Count > 8) { _noCells++; return false; } // grosses structures : on ne touche pas
            _checked++;

            _seen.Clear();
            foreach (XYZ cell in _cells)
            {
                // Plans voisins pour lesquels cette case est une position d'accès : d'abord via le registre...
                foreach (IVolume other in VolumeRegistry.VolumesWithPropertyAt(cell, VProperty.access))
                    if (Check(other, own, cell)) return true;
                // ... puis en regardant directement les plans pas encore construits autour (3 x 3 x 3).
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (dx == 0 && dy == 0 && dz == 0) continue;
                    XYZ n = new XYZ(cell.x + dx, cell.y + dy, cell.z + dz);
                    foreach (IVolume other in VolumeRegistry.VolumesWithPropertyAt(n, VProperty.fantome))
                        if (other != null && other.HasPropertyAt(VProperty.access, cell) && Check(other, own, cell)) return true;
                }
            }
            return false;
        }

        static readonly HashSet<IVolume> _seen = new HashSet<IVolume>();
        static bool Check(IVolume other, IVolume own, XYZ cell)
        {
            if (other == null || ReferenceEquals(other, own) || !_seen.Add(other)) return false;
            _neighbours++;
            if (!HasUnbuilt(other)) return false;
            return FreeAccessCount(other, own) == 0;
        }

        static bool HasUnbuilt(IVolume v)
        {
            foreach (XYZ _ in v.blueprint) return true;
            return false;
        }

        // Cases d'accès du plan « v » qui restent libres une fois « filler » posé : ni dans le plan qu'on s'apprête
        // à poser, ni déjà occupées. (Les cases qui sont elles-mêmes des plans comptent comme libres : sinon, dans un
        // mur, presque chaque bloc était jugé « dernier accès » — 84 % lors du test du 29/11.)
        static int FreeAccessCount(IVolume v, IVolume filler)
        {
            int n = 0;
            foreach (XYZ a in v.access)
            {
                if (_cells.Contains(a)) continue;
                if (VolumeRegistry.HasVolumesWithPropertyAt(a, VProperty.occupy)) continue;
                n++;
                if (n > 0) return n;
            }
            return n;
        }

        static void Cleanup(float now)
        {
            var dead = new List<int>();
            foreach (var kv in _cache) if (now - kv.Value.time > 10f) dead.Add(kv.Key);
            foreach (int k in dead) _cache.Remove(k);
            var gone = new List<Labor>();
            foreach (var kv in _lastGoal) if (kv.Key == null) gone.Add(kv.Key);
            foreach (Labor l in gone) _lastGoal.Remove(l);
        }

        static void Report()
        {
            float now = Time.time;
            if (now < _nextReport) return;
            _nextReport = now + 60f;
            if (_penalized > 0 || _continued > 0 || _checked > 0)
                Plugin.Log.LogInfo("[Ordre] dernière minute : " + _penalized + " bloc(s) retardé(s) pour ne pas boucher un accès, " +
                                   _continued + " choix favorisé(s) par la continuité (vérifiés " + _checked + ", sans case " + _noCells +
                                   ", voisins trouvés " + _neighbours + ").");
            _penalized = 0; _continued = 0; _checked = 0; _noCells = 0; _neighbours = 0;
        }
    }
}

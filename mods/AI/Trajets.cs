// Trajets : supprime les zigzags « en escalier ».
//
// Le terrain de déplacement du jeu ne relie chaque case qu'à ses 4 voisines (TerrainPathNode.neighbors : ±x, ±z) et la
// longueur d'un chemin se compte en pas de grille (XYZ.ManhattanMagnitude). Pour aller en diagonale, un Bricktron
// marche donc case par case en escalier (est, nord, est, nord…), et tous ces escaliers ont la même longueur pour le
// jeu : il en prend un au hasard, d'où les zigzags visibles.
//
// Après la conversion du chemin en points de passage (PathUnroll.ConvertVoxelListToPath), on remplace chaque coin
// d'escalier A → B → C (même hauteur, deux pas perpendiculaires) par la diagonale A → C, seulement si :
//   - B et C sont de la marche normale (pas d'escalade, de descente, de forêt, de bloc à casser) ;
//   - l'autre coin D = A + (C - B) est lui aussi une case de marche libre, reliée normalement à A et à C
//     (le Bricktron ne coupe donc jamais l'angle d'un mur) et accepte le Bricktron (test de présence du chemin).
// Le type de passage « diagonale » existe dans le jeu (PathBranch.BranchType.Diagonal, compté comme marche).
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Engine;
using Brix.Game.AI;
using Brix.Game.AI.Pathfinding;
using Brix.Pathfinding;
using Brix.Pathfinding.Test;
using Brix.Utils;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Trajets
    {
        static int _paths, _removed;
        // Coins coupés récemment (case retirée B et autre coin D), pour que le journal des arrêts sache si un blocage
        // a lieu sur une diagonale.
        static readonly Queue<XYZ> _cutOrder = new Queue<XYZ>();
        static readonly HashSet<XYZ> _cut = new HashSet<XYZ>();
        internal static bool NearCut(XYZ p) { return _cut.Contains(p); }
        static void RememberCut(XYZ p)
        {
            if (_cut.Add(p)) _cutOrder.Enqueue(p);
            while (_cutOrder.Count > 3000) _cut.Remove(_cutOrder.Dequeue());
        }
        static float _nextReport;

        public static void ConvertPostfix(PathUnroll __instance, List<WalkNode> outLocations)
        {
            if (outLocations == null || outLocations.Count < 3) return;
            try
            {
                Func<XYZ, bool> presence = __instance.presenceTest;
                int removed = 0;
                int i = 0;
                while (i + 2 < outLocations.Count)
                {
                    WalkNode a = outLocations[i], b = outLocations[i + 1], c = outLocations[i + 2];
                    if (TryCut(a, b, c, presence))
                    {
                        RememberCut(b.Voxel); RememberCut(a.Voxel + (c.Voxel - b.Voxel)); RememberCut(a.Voxel); RememberCut(c.Voxel);
                        outLocations.RemoveAt(i + 1);
                        Vector3 dir = (c.Position - a.Position); dir.y = 0f;
                        if (dir.sqrMagnitude > 0.01f) a.Orientation = Quaternion.LookRotation(dir, Vector3.up);
                        ObjectPool<WalkNode>.Release(b);
                        removed++;
                    }
                    i++;
                }
                if (removed > 0) { _paths++; _removed += removed; }
                Report();
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Trajets] " + e.Message); }
        }

        static bool Normal(WalkNode n) { return n != null && n.PathNode != null && !n.MustFail() && n.IsWalkable() && !n.IsForest(); }

        static bool TryCut(WalkNode a, WalkNode b, WalkNode c, Func<XYZ, bool> presence)
        {
            if (a == null || a.PathNode == null || !Normal(b) || !Normal(c)) return false;
            XYZ pa = a.Voxel, pb = b.Voxel, pc = c.Voxel;
            if (pa.y != pb.y || pb.y != pc.y) return false;
            XYZ d1 = pb - pa, d2 = pc - pb;
            if (Math.Abs(d1.x) + Math.Abs(d1.z) != 1 || Math.Abs(d2.x) + Math.Abs(d2.z) != 1) return false;
            if (d1.x * d2.x + d1.z * d2.z != 0) return false;   // perpendiculaires (sinon c'est une ligne droite)
            XYZ pd = pa + d2;                                     // l'autre coin du carré
            WalkablePathNode nd = PathNodeRegistry.At(pd);
            if (nd == null || nd.IsEmpty || nd.RepresentativePosition.y != pa.y) return false;
            if (PathNodeRegistry.PermissionVers(pa, pd) != PathBranch.BranchType.Full) return false;
            if (PathNodeRegistry.PermissionVers(pd, pc) != PathBranch.BranchType.Full) return false;
            if (presence != null && !presence(pd)) return false;
            return true;
        }

        // ---------- Calcul des chemins : budget des Bricktrons chargés + mesure (chargés / non chargés)
        class Stat { public int n, ok, frames, nodes, maxFrames; }
        // 0 = libre, 1 = chargé. CanClimb vient de Interaction.CanClimb() : faux seulement quand le Bricktron porte une
        // charge autre qu'un sac (sauf profession qui grimpe chargée) ; c'est bien le porteur qui doit contourner.
        static readonly Stat[] _st = { new Stat(), new Stat() };
        static readonly Dictionary<SearchPathRequest, int> _startFrame = new Dictionary<SearchPathRequest, int>();

        internal static void SearchStarted(SearchPathRequest r)
        {
            try
            {
                float k = Plugin.SearchSpeed.Value;
                if (!r.CanClimb && Plugin.LoadedSearchBoost.Value > k) k = Plugin.LoadedSearchBoost.Value;
                if (k > 1f && r.SearchPerUpdate >= 100)   // pas les Corruptrons (budget 20)
                    r.SearchPerUpdate = Mathf.Min(4000, Mathf.RoundToInt(r.SearchPerUpdate * k));
                _startFrame[r] = Time.frameCount;
            }
            catch { }
        }

        public static void ConcludePostfix(SearchPathRequest __instance)
        {
            try
            {
                int start;
                if (!_startFrame.TryGetValue(__instance, out start)) return;
                _startFrame.Remove(__instance);
                Stat s = _st[__instance.CanClimb ? 0 : 1];
                int f = Time.frameCount - start;
                s.n++; s.frames += f; s.nodes += __instance.Searched; if (__instance.Succeeded) s.ok++;
                if (f > s.maxFrames) s.maxFrames = f;
                Report();
            }
            catch { }
        }

        // Amélioration du chemin : le jeu ne fait qu'UNE étape par mise à jour du Bricktron (un niveau de détail, ou un
        // morceau de recherche), puis attend la mise à jour suivante ; avec 5-6 niveaux, le Bricktron reste planté
        // pendant des dizaines d'images. On enchaîne ici plusieurs étapes dans la même mise à jour.
        [ThreadStatic] static bool _inImprove;
        public static void LoopImprovePostfix(SearchPathRequest __instance, int searchBudget, ref bool __result)
        {
            if (__result || _inImprove) return;
            int steps = Plugin.ImproveStepsPerUpdate.Value;
            if (steps <= 1) return;
            try
            {
                if (!BindCalls()) return;
                _inImprove = true;
                // 0.41.1 : délégué direct (avant : MethodInfo.Invoke + object[] + bool emballé à chaque étape)
                for (int i = 1; i < steps && !__result; i++)
                    __result = _improve(__instance, searchBudget);
            }
            catch { }
            finally { _inImprove = false; }
        }

        // Attentes : WorkLoop / ImproveLoop commencent chaque tour par Node.WaitForTicks(1) AVANT de calculer. Or un
        // Bricktron n'est mis à jour qu'environ tous les 15-25 images (mesuré : 50-73 images par chemin même quand le
        // calcul tient en un tour). On remplace par une attente de condition, évaluée tout de suite : le calcul démarre
        // dans la même mise à jour et ne réattend que s'il n'est pas fini.
        static Func<SearchPathRequest, int, bool> _work, _improve;
        static bool BindCalls()
        {
            if (_work != null && _improve != null) return true;
            MethodInfo w = HarmonyLib.AccessTools.Method(typeof(SearchPathRequest), "Work");
            MethodInfo i = HarmonyLib.AccessTools.Method(typeof(SearchPathRequest), "LoopImprovePath");
            if (w == null || i == null) return false;
            _work = (Func<SearchPathRequest, int, bool>)Delegate.CreateDelegate(typeof(Func<SearchPathRequest, int, bool>), w);
            _improve = (Func<SearchPathRequest, int, bool>)Delegate.CreateDelegate(typeof(Func<SearchPathRequest, int, bool>), i);
            return true;
        }

        static bool WorkDone(SearchPathRequest r) { return _work(r, r.SearchPerUpdate); }
        static bool ImproveDone(SearchPathRequest r) { return _improve(r, r.SearchPerUpdate); }
        // 0.41.1 : délégués créés une fois (passer « WorkDone » en argument en créait un nouveau à chaque calcul)
        static readonly Func<SearchPathRequest, bool> _workDone = WorkDone, _improveDone = ImproveDone;

        public static bool WorkLoopPrefix(SearchPathRequest __instance, ref Motus.Behavior.StaticNode __result)
        {
            if (!Plugin.NoPathWait.Value || !BindCalls()) return true;
            __result = Motus.Behavior.Node.WaitForCondition<SearchPathRequest>(_workDone, __instance);
            return false;
        }

        public static bool ImproveLoopPrefix(SearchPathRequest __instance, ref Motus.Behavior.StaticNode __result)
        {
            if (!Plugin.NoPathWait.Value || !BindCalls()) return true;
            __result = Motus.Behavior.Node.WaitForCondition<SearchPathRequest>(_improveDone, __instance);
            return false;
        }

        static string Describe(Stat s)
        {
            if (s.n == 0) return "aucun";
            return s.n + " (réussis " + (100 * s.ok / s.n) + " %, " + (s.frames / s.n) + " images en moyenne, max " + s.maxFrames +
                   ", " + (s.nodes / s.n) + " cases)";
        }

        static void Report()
        {
            float now = Time.realtimeSinceStartup;
            if (now < _nextReport) return;
            _nextReport = now + 120f;
            if (_paths > 0)
                Plugin.Log.LogInfo("[Trajets] 2 dernières minutes : " + _removed + " coin(s) d'escalier remplacé(s) par une diagonale sur " + _paths + " trajet(s).");
            if (_st[0].n + _st[1].n > 0)
                Plugin.Log.LogInfo("[Trajets] calculs de chemin, 2 dernières minutes : libres " + Describe(_st[0]) + " ; chargés " + Describe(_st[1]) + ".");
            _paths = 0; _removed = 0; _st[0] = new Stat(); _st[1] = new Stat();
            if (_startFrame.Count > 500) _startFrame.Clear();
        }
    }
}

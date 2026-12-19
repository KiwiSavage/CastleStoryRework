// Recherche des chantiers et liens de chemin (0.41.1).
// Constat : même une fois les régions de Knowledge réunies par LiensRegions, un Bricktron ne construit pas de l'autre
// côté d'un portail ou en haut d'une colonne d'échelles. Cause : un bâtisseur ne cherche ses blocs à poser qu'avec
// BuildGoalFinder, un parcours en largeur du graphe de chemin depuis sa position (PathSimplifiedSearch + PathLodBuilder),
// qui monte aux parents « pleins » comme celui des régions et ne lit donc presque jamais les liens ajoutés aux nœuds fins.
// Correctif : quand ce parcours visite un nœud qui contient le départ d'un lien (table de LiensRegions : nœud fin et
// parents pleins), on met en file le nœud d'arrivée, comme si le lien était une branche ordinaire. Le parcours continue
// de l'autre côté et y trouve les chantiers ; leur ordre reste celui du parcours, donc le détour par le lien compte
// (les chantiers de l'autre côté passent après ceux qu'on atteint sans lien à distance égale).
// Si une zone de recherche est déjà fixée (le Bricktron vient d'accepter un bloc : ±25 autour de lui, ConstrainBounds),
// on ne franchit pas un lien dont l'arrivée est hors de cette zone, comme le jeu refuse les branches hors zone.
// Coût nul sans lien : le postfix sort sur une table vide.
using System;
using System.Collections.Generic;
using Brix.Engine;
using Brix.Game.AI;
using Brix.Pathfinding;
using Brix.Pathfinding.Test;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class LiensChantiers
    {
        const int MaxLignes = 12;
        const float IntervalleBilan = 300f;
        static int _lignes, _erreurs;
        static int _franchis, _franchisBilan;
        static float _prochainBilan;
        static readonly Vector3 _unite = Vector3.one;

        internal static void Init()
        {
            try
            {
                var h = new Harmony("fr.kiwisavage.castlestoryrework.ai.liens.chantiers");
                var visit = AccessTools.Method(typeof(BuildGoalFinder.Accepter), "Visit", new[] { typeof(PathNode) });
                if (visit == null)
                {
                    Plugin.Log.LogWarning("[Liens] chantiers : BuildGoalFinder.Accepter.Visit introuvable : les bâtisseurs ne chercheront pas de bloc de l'autre côté d'un lien.");
                    return;
                }
                h.Patch(visit, postfix: new HarmonyMethod(typeof(LiensChantiers).GetMethod("VisitPostfix")));
                Plugin.Log.LogInfo("Patch OK : BuildGoalFinder (recherche des chantiers prolongée par les liens de chemin : construire de l'autre côté d'un portail ou en haut d'une échelle)");
            }
            catch (Exception e) { Plugin.Log.LogError("Patch BuildGoalFinder (liens de chemin) : " + e); }
        }

        public static void VisitPostfix(BuildGoalFinder.Accepter __instance, PathNode node)
        {
            Dictionary<PathNode, List<int>> table = LiensRegions._noeuds;
            if (table.Count == 0 || node == null) return;
            List<int> exts;
            if (!table.TryGetValue(node, out exts)) return;
            try
            {
                BuildGoalFinder f = __instance.Finder;
                PathSimplifiedSearch s = f == null ? null : f.FindAllSearch;
                if (s == null) return;
                TestPathfinding tp = TestPathfinding.Instance;
                TestTerrainLod lod = tp == null ? null : tp.terrainLod;
                if (lod == null) return;
                List<XYZ> de = LiensRegions._de, vers = LiensRegions._vers;
                for (int i = 0; i < exts.Count; i++)
                {
                    int ext = exts[i];
                    if ((ext & 1) != 0) continue;           // arrivée d'un lien : rien à franchir depuis ici
                    int p = ext >> 1;
                    if (p >= vers.Count || p >= de.Count) continue;
                    XYZ sortie = vers[p];
                    if (f.SearchBounds.extents != Vector3.zero &&
                        !f.SearchBounds.Intersects(new Bounds(sortie.ToVector3() + _unite / 2f, _unite))) continue;
                    PathNode dest = lod.GetPathNode(sortie);
                    if (dest == null || dest.IsEmpty || !s.Searched.Add(dest)) continue;
                    s.Queue.Enqueue(dest, s.LastWeight + 1);
                    Noter(f, de[p], sortie);
                }
            }
            catch (Exception e)
            {
                if (_erreurs < 10)
                {
                    _erreurs++;
                    Plugin.Log.LogWarning("[Liens] chantiers : " + e.GetType().Name + " : " + e.Message + (_erreurs == 10 ? " (dernière ligne de ce type)" : ""));
                }
            }
        }

        static void Noter(BuildGoalFinder f, XYZ de, XYZ vers)
        {
            _franchis++;
            if (_lignes < MaxLignes)
            {
                _lignes++;
                string qui = f.Character == null ? "?" : f.Character.name;
                string projet = f.ProjecTransform == null || f.ProjecTransform.parent == null ? "?" : f.ProjecTransform.parent.name;
                Plugin.Log.LogInfo("[Liens] chantiers (" + _lignes + "/" + MaxLignes + ") : " + qui + " cherche des blocs à poser de l'autre côté d'un lien "
                    + de + " → " + vers + " (projet " + projet + ")" + (_lignes == MaxLignes ? " ; suite résumée toutes les 5 min." : "."));
                _prochainBilan = Time.realtimeSinceStartup + IntervalleBilan;
                _franchisBilan = _franchis;
                return;
            }
            float t = Time.realtimeSinceStartup;
            if (t >= _prochainBilan)
            {
                Plugin.Log.LogInfo("[Liens] chantiers : " + (_franchis - _franchisBilan) + " recherche(s) de blocs prolongée(s) par un lien en 5 min ("
                    + _franchis + " depuis le début).");
                _franchisBilan = _franchis;
                _prochainBilan = t + IntervalleBilan;
            }
        }
    }
}

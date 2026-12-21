// Liens de chemin « raccourcis » (0.43.2) : retour en jeu du 21/12/2026 (« Il arrive pas mal de fois où les bricktrons
// devraient utiliser le portail et ils préfèrent y aller à pied »).
//
// Deux causes dans le calcul de chemin du jeu (Brix.Pathfinding), qui ne connaît que des cases voisines :
//  1. LONGUEUR : PathBuilder.ComputePathLength(head, tail) = tail.length + distance de Manhattan entre les deux nœuds.
//     Pour un lien entrée A → entrée B de portail, toute la distance A → B est comptée comme si on la marchait : le
//     portail coûte autant que la marche (plus son poids), dans la priorité de la recherche (10 × longueur) comme dans
//     le chemin retenu.
//  2. ESTIMATION : la recherche (SearchPathRequest.AStarQueue.Evaluate) range les nœuds par 45 × distance à vol d'oiseau
//     jusqu'au but + 10 × longueur + 2 × poids. L'estimation compte 4,5 fois plus que le chemin déjà fait : la recherche
//     fonce vers le but et n'explore presque jamais un nœud qui s'en éloigne, même s'il mène à un portail dont l'autre
//     bout est à côté du but. Le portail n'était donc pris que si la marche directe était bouchée ou si l'entrée était
//     sur le trajet.
// Correction, pour les sources de liens qui donnent un coût (SourceLiens.CoutTrajet ≥ 0 : les portails ; pas les échelles,
// dont la longueur du jeu, la hauteur de la colonne, est juste) :
//  1. postfixe de ComputePathLength : une branche qui va d'un bout A à son bout relié B compte CoutTrajet au lieu de la
//     distance A → B. Aux niveaux grossiers (nœuds de 2^lod cases), la branche est reconnue quand le nœud de départ
//     contient A et celui d'arrivée contient B (LowResPosition) ; elle compte alors la marche jusqu'à A, le coût du lien
//     et la marche depuis B (jamais plus que le calcul du jeu) ;
//  2. postfixe de AStarQueue.Evaluate : l'estimation devient min(distance directe, distance jusqu'à une entrée A + coût +
//     distance de son bout B au but). Un nœud qui se rapproche d'un portail utile se rapproche donc « du but ».
// Méthodes très appelées (à chaque branche explorée) : sortie immédiate sans lien raccourci, aucune allocation, tableaux
// remplis une fois par seconde (Tick, depuis LiensCheminComposant) et seulement s'ils changent.
using System;
using System.Collections.Generic;
using Brix.Engine;
using Brix.Game.AI;
using Brix.Pathfinding;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class LiensRaccourcis
    {
        // paires A → B et leur coût (cases de marche)
        static int _n;
        static int[] _ax = new int[0], _ay = new int[0], _az = new int[0];
        static int[] _bx = new int[0], _by = new int[0], _bz = new int[0];
        static int[] _cout = new int[0], _entree = new int[0];
        // entrées distinctes (estimation) et, pour le dernier but vu, le meilleur « coût + distance de B au but »
        static int _ne;
        static int[] _ex = new int[0], _ey = new int[0], _ez = new int[0];
        static float[] _via = new float[0];
        static XYZ _butVia;
        static bool _viaOk;

        // relevé (listes réutilisées)
        static readonly List<XYZ> _de = new List<XYZ>(), _vers = new List<XYZ>();
        static readonly List<int> _couts = new List<int>();
        static float _tickAt;

        // diagnostic : compteurs sur 5 minutes
        static int _longueurs, _estimations;
        static float _bilanAt;

        internal static void Patcher(Harmony h)
        {
            try
            {
                h.Patch(AccessTools.Method(typeof(PathBuilder), "ComputePathLength"),
                    postfix: new HarmonyMethod(typeof(LiensRaccourcis).GetMethod("LongueurPostfix")));
                Plugin.Log.LogInfo("Patch OK : PathBuilder.ComputePathLength (longueur d'un lien de portail)");
            }
            catch (Exception e) { Plugin.Log.LogError("Patch PathBuilder.ComputePathLength : " + e); }
            try
            {
                h.Patch(AccessTools.Method(typeof(SearchPathRequest.AStarQueue), "Evaluate"),
                    postfix: new HarmonyMethod(typeof(LiensRaccourcis).GetMethod("EvaluerPostfix")));
                Plugin.Log.LogInfo("Patch OK : SearchPathRequest.AStarQueue.Evaluate (estimation par les portails)");
            }
            catch (Exception e) { Plugin.Log.LogError("Patch SearchPathRequest.AStarQueue.Evaluate : " + e); }
        }

        /// <summary>Relevé des liens raccourcis (une fois par seconde) et bilan du diagnostic (5 min).</summary>
        internal static void Tick()
        {
            float now = Time.realtimeSinceStartup;
            if (now < _tickAt) return;
            _tickAt = now + 1f;
            try { Relever(); } catch (Exception e) { Plugin.Log.LogWarning("[Liens] raccourcis : " + e.Message); }
            if (now >= _bilanAt)
            {
                if (_bilanAt > 0f && (_longueurs > 0 || _estimations > 0))
                    Plugin.Log.LogInfo("[Liens] raccourcis en 5 min : " + _longueurs + " branche(s) de lien comptée(s) au coût du portail, " +
                        _estimations + " estimation(s) de distance réduite(s) par un portail (" + _n + " lien(s) raccourci(s)).");
                _longueurs = 0; _estimations = 0;
                _bilanAt = now + 300f;
            }
        }

        static void Relever()
        {
            _de.Clear(); _vers.Clear(); _couts.Clear();
            List<SourceLiens> sources = LiensChemin.Sources;
            for (int i = 0; i < sources.Count; i++)
            {
                SourceLiens s = sources[i];
                int c;
                try { c = s.CoutTrajet; } catch { c = -1; }
                if (c < 0 || s.Vide) continue;
                int avant = _de.Count;
                try { s.Paires(_de, _vers); } catch { }
                int m = Math.Min(_de.Count, _vers.Count);
                for (int k = avant; k < m; k++) _couts.Add(c);
            }
            int n = Math.Min(_couts.Count, Math.Min(_de.Count, _vers.Count));
            // inchangé : rien à refaire (cas de presque toutes les secondes)
            if (n == _n)
            {
                bool pareil = true;
                for (int i = 0; i < n && pareil; i++)
                {
                    XYZ a = _de[i], b = _vers[i];
                    pareil = a.x == _ax[i] && a.y == _ay[i] && a.z == _az[i] && b.x == _bx[i] && b.y == _by[i] && b.z == _bz[i] && _couts[i] == _cout[i];
                }
                if (pareil) return;
            }
            if (_ax.Length < n)
            {
                int cap = Math.Max(n, 2 * _ax.Length);
                _ax = new int[cap]; _ay = new int[cap]; _az = new int[cap];
                _bx = new int[cap]; _by = new int[cap]; _bz = new int[cap];
                _cout = new int[cap]; _entree = new int[cap];
                _ex = new int[cap]; _ey = new int[cap]; _ez = new int[cap]; _via = new float[cap];
            }
            int ne = 0;
            for (int i = 0; i < n; i++)
            {
                XYZ a = _de[i], b = _vers[i];
                _ax[i] = a.x; _ay[i] = a.y; _az[i] = a.z;
                _bx[i] = b.x; _by[i] = b.y; _bz[i] = b.z;
                _cout[i] = _couts[i];
                int e = 0;
                while (e < ne && !(_ex[e] == a.x && _ey[e] == a.y && _ez[e] == a.z)) e++;
                if (e == ne) { _ex[e] = a.x; _ey[e] = a.y; _ez[e] = a.z; ne++; }
                _entree[i] = e;
            }
            int ancien = _n;
            _viaOk = false;
            _ne = ne;
            _n = n;
            if (n != ancien)
                Plugin.Log.LogInfo("[Liens] raccourcis de chemin : " + n + " lien(s) comptés à leur coût de passage (portails), " + ne + " entrée(s).");
        }

        /// <summary>Postfixe de PathBuilder.ComputePathLength : un lien raccourci compte son coût, pas la distance entre ses bouts.</summary>
        public static void LongueurPostfix(PathBranch head, PathLink tail, ref int __result)
        {
            if (_n == 0 || tail == null) return;
            PathNode hn = head.Node, tn = tail.head.Node;
            if (hn == null || tn == null) return;
            XYZ hp = hn.RepresentativePosition, tp = tn.RepresentativePosition;
            int d = Math.Abs(hp.x - tp.x) + Math.Abs(hp.y - tp.y) + Math.Abs(hp.z - tp.z);
            if (d <= 2) return;   // cases voisines : marche ordinaire
            int lh = hn.Lod, lt = tn.Lod;
            XYZ hr = lh == 0 ? hp : hn.LowResPosition, tr = lt == 0 ? tp : tn.LowResPosition;
            int best = d;
            for (int i = 0; i < _n; i++)
            {
                int ax = _ax[i], ay = _ay[i], az = _az[i];
                if ((ax >> lt) != tr.x || (ay >> lt) != tr.y || (az >> lt) != tr.z) continue;
                int bx = _bx[i], by = _by[i], bz = _bz[i];
                if ((bx >> lh) != hr.x || (by >> lh) != hr.y || (bz >> lh) != hr.z) continue;
                int c = _cout[i] + Math.Abs(tp.x - ax) + Math.Abs(tp.y - ay) + Math.Abs(tp.z - az)
                    + Math.Abs(hp.x - bx) + Math.Abs(hp.y - by) + Math.Abs(hp.z - bz);
                if (c < best) best = c;
            }
            if (best < d) { __result -= d - best; _longueurs++; }
        }

        /// <summary>Postfixe de SearchPathRequest.AStarQueue.Evaluate : estimation de la distance restante par les portails.</summary>
        public static void EvaluerPostfix(PathAStarQueue __instance, PathLink link, ref int __result)
        {
            if (_ne == 0 || link == null) return;
            PathNode node = link.head.Node;
            if (node == null) return;
            XYZ g = __instance.GoalPosition;
            if (!_viaOk || g.x != _butVia.x || g.y != _butVia.y || g.z != _butVia.z) Via(g);
            XYZ p = node.RepresentativePosition;
            float dx = p.x - g.x, dy = p.y - g.y, dz = p.z - g.z;
            int h = (int)Math.Sqrt(dx * dx + dy * dy + dz * dz);   // même calcul que le jeu (troncature)
            float best = h;
            for (int e = 0; e < _ne; e++)
            {
                float v = _via[e];
                if (v >= best) continue;
                float ex = p.x - _ex[e], ey = p.y - _ey[e], ez = p.z - _ez[e];
                float t = (float)Math.Sqrt(ex * ex + ey * ey + ez * ez) + v;
                if (t < best) best = t;
            }
            int hb = (int)best;
            if (hb < h) { __result -= 45 * (h - hb); _estimations++; }
        }

        // pour chaque entrée A : min sur ses liens de (coût + distance de B au but)
        static void Via(XYZ g)
        {
            for (int e = 0; e < _ne; e++) _via[e] = float.MaxValue;
            for (int i = 0; i < _n; i++)
            {
                float dx = _bx[i] - g.x, dy = _by[i] - g.y, dz = _bz[i] - g.z;
                float v = _cout[i] + (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                int e = _entree[i];
                if (v < _via[e]) _via[e] = v;
            }
            _butVia = g;
            _viaOk = true;
        }
    }
}

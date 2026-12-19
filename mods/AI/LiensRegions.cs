// Régions connexes de Knowledge et liens de chemin (0.41.1).
// Constat (portails du plugin Magique) : un « Se déplacer vers » de l'autre côté d'un portail passe bien par le lien, mais
// les Bricktrons ne vont jamais d'eux-mêmes chercher, livrer ou construire de l'autre côté. Cause : l'IA du jeu ne choisit
// que des objets de la même « région » que le Bricktron (Knowledge.CanReach, ReacheableObjectsFromWithKey, stockage le
// plus proche… lisent tous Knowledge.RegionsOf). Ces régions sont calculées en boucle (KnowledgeUpdater, toutes les
// 200 tics) par KnowledgeDisjointRegionsFinder, un parcours en largeur du graphe de chemin À PLUSIEURS NIVEAUX : dès
// qu'un nœud fin a un parent « plein », le parcours monte au parent (PathLodBuilder.PushOuterPaths) et ne lit plus les
// voisins du nœud fin. Or les liens de LiensChemin sont ajoutés aux voisins des nœuds fins : le parcours ne les voit
// presque jamais, et les deux côtés d'un portail restent deux régions séparées.
// Correctif : pendant le parcours, on note quelle région atteint le nœud (fin, ou un de ses parents pleins) de chaque
// extrémité de lien (SourceLiens.Paires) ; juste avant le résultat (ResultStep), les régions des deux extrémités d'un
// même lien sont réunies (UnionRegion.UnionWith), comme le fait le jeu quand deux régions se touchent.
// 0.41.1 (suite, retour de test « 8 lien(s), 0 réunion(s) ») : 0 réunion sans « bout sans région » veut dire que les
// deux bouts de chaque lien étaient DÉJÀ dans la même région (le parcours du jeu passe par le lien quand les cases
// d'entrée ont des parents non pleins, ce qui est le cas devant une arche) : rien à réunir, la région n'était pas le
// blocage. Le bilan distingue désormais chaque cas (bout sans nœud de chemin, bout jamais atteint, déjà réunis, réunis
// par le plugin), avec une ligne par lien et par cause (limitée), et la région d'un bout est aussi lue dans la table du
// jeu (_nodeRegions, racines posées par AddRootsStep) au cas où le parcours ne l'aurait pas « visité ». Second blocage
// possible, journalisé : les exclusions de Knowledge (Knowledge.SignalOutOfReach, après un chemin échoué de l'IA) qui
// rayent d'un coup tous les objets d'un côté pour ce Bricktron.
// Limites : la distance utilisée pour choisir une cible reste celle du jeu (à vol d'oiseau, sans le détour par le
// portail) ; la recherche des chantiers (BuildGoalFinder) a le même défaut, corrigé à part dans LiensChantiers.cs.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Engine;
using Brix.Game.AI.KnowledgeSpace;
using Brix.Pathfinding;
using Brix.Pathfinding.Test;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class LiensRegions
    {
        // extrémités : 2 par paire (2p = départ, 2p+1 = arrivée) ; régions qui les atteignent (listes réutilisées)
        internal static readonly List<XYZ> _de = new List<XYZ>(), _vers = new List<XYZ>();   // relus par LiensChantiers
        static readonly List<List<object>> _regions = new List<List<object>>();
        // nœud de chemin → extrémités qu'il contient (listes reprises dans une réserve à chaque calcul)
        internal static readonly Dictionary<PathNode, List<int>> _noeuds = new Dictionary<PathNode, List<int>>();   // relu par LiensChantiers
        static readonly Stack<List<int>> _reserve = new Stack<List<int>>();
        static int _paires;

        static FieldInfo _regionCourante, _regionsDesNoeuds;
        static readonly List<bool> _sansNoeud = new List<bool>();   // par extrémité : aucun nœud de chemin praticable
        static MethodInfo _sommet, _reunir;
        static readonly object[] _arg = new object[1];

        // diagnostic (journalisé seulement quand le bilan change)
        static int _derniereFusions = -1, _derniersSansRegion = -1, _dernieresPaires = -1, _derniersDeja = -1, _derniersSansNoeud = -1;
        static int _erreurs, _lignesCause, _lignesExclusion;
        const int MaxLignesCause = 24, MaxLignesExclusion = 12;
        static readonly HashSet<string> _causesNotees = new HashSet<string>();

        internal static void Init()
        {
            var h = new Harmony("fr.kiwisavage.castlestoryrework.ai.liens.regions");
            try
            {
                Type t = typeof(KnowledgeDisjointRegionsFinder);
                _regionCourante = AccessTools.Field(t, "_currentRegion");
                _regionsDesNoeuds = AccessTools.Field(t, "_nodeRegions");
                Type r = _regionCourante == null ? null : _regionCourante.FieldType;
                PropertyInfo top = r == null ? null : r.GetProperty("TopParent");
                _sommet = top == null ? null : top.GetGetMethod();
                _reunir = r == null ? null : r.GetMethod("UnionWith");
                MethodInfo prep = AccessTools.Method(t, "PrepareVolumesStep");
                MethodInfo res = AccessTools.Method(t, "ResultStep");
                MethodInfo visit = AccessTools.Method(typeof(KnowledgeDisjointRegionsFinder.Accepter), "Visit");
                if (_sommet == null || _reunir == null || prep == null || res == null || visit == null)
                {
                    Plugin.Log.LogWarning("[Liens] régions de Knowledge : membres introuvables (" +
                        (_sommet == null ? "TopParent " : "") + (_reunir == null ? "UnionWith " : "") + (prep == null ? "PrepareVolumesStep " : "") +
                        (res == null ? "ResultStep " : "") + (visit == null ? "Accepter.Visit" : "") +
                        ") : l'IA ne choisira pas de tâche de l'autre côté d'un lien (les ordres du joueur passent toujours).");
                    return;
                }
                h.Patch(prep, postfix: new HarmonyMethod(typeof(LiensRegions).GetMethod("PreparerPostfix")));
                h.Patch(visit, postfix: new HarmonyMethod(typeof(LiensRegions).GetMethod("VisitPostfix")));
                h.Patch(res, prefix: new HarmonyMethod(typeof(LiensRegions).GetMethod("ResultatPrefix")));
                Plugin.Log.LogInfo("Patch OK : KnowledgeDisjointRegionsFinder (régions de l'IA réunies par les liens de chemin : tâches de l'autre côté d'un portail ou d'une échelle)" +
                    (_regionsDesNoeuds == null ? " ; table _nodeRegions introuvable, seul le parcours sert" : ""));
            }
            catch (Exception e) { Plugin.Log.LogError("Patch régions de Knowledge (liens de chemin) : " + e); }
            try
            {
                MethodInfo hors = AccessTools.Method(typeof(Knowledge), "SignalOutOfReach");
                if (hors == null) Plugin.Log.LogWarning("[Liens] Knowledge.SignalOutOfReach introuvable : pas de diagnostic des exclusions de l'IA.");
                else
                {
                    h.Patch(hors, prefix: new HarmonyMethod(typeof(LiensRegions).GetMethod("HorsDePorteePrefix")));
                    Plugin.Log.LogInfo("Patch OK : Knowledge.SignalOutOfReach (diagnostic des exclusions de l'IA près des liens de chemin)");
                }
            }
            catch (Exception e) { Plugin.Log.LogError("Patch Knowledge.SignalOutOfReach (diagnostic) : " + e.Message); }
        }

        // Début d'un calcul des régions : relevé des extrémités de liens et de leurs nœuds (fin + parents pleins).
        public static void PreparerPostfix()
        {
            try
            {
                foreach (KeyValuePair<PathNode, List<int>> kv in _noeuds) { kv.Value.Clear(); _reserve.Push(kv.Value); }
                _noeuds.Clear();
                for (int i = 0; i < _regions.Count; i++) _regions[i].Clear();
                _de.Clear(); _vers.Clear();
                _paires = 0;
                List<SourceLiens> sources = LiensChemin.Sources;
                for (int i = 0; i < sources.Count; i++)
                {
                    if (sources[i].Vide) continue;
                    try { sources[i].Paires(_de, _vers); }
                    catch (Exception e) { Erreur("paires de liens", e); }
                }
                int n = Math.Min(_de.Count, _vers.Count);
                if (n == 0) return;
                TestPathfinding tp = TestPathfinding.Instance;
                TestTerrainLod lod = tp == null ? null : tp.terrainLod;
                if (lod == null) return;
                _paires = n;
                while (_regions.Count < 2 * n) _regions.Add(new List<object>(2));
                while (_sansNoeud.Count < 2 * n) _sansNoeud.Add(false);
                for (int p = 0; p < n; p++)
                {
                    Noter(lod, _de[p], 2 * p);
                    Noter(lod, _vers[p], 2 * p + 1);
                }
            }
            catch (Exception e) { Erreur("préparation", e); }
        }

        static void Noter(TestTerrainLod lod, XYZ c, int ext)
        {
            PathNode node = lod.GetPathNode(c);
            _sansNoeud[ext] = node == null || node.IsEmpty;
            for (int garde = 0; garde < 16 && node != null && !node.IsEmpty; garde++)
            {
                if (garde > 0 && !node.IsFull) break;   // le parcours ne passe que par des nœuds fins ou des parents pleins
                List<int> l;
                if (!_noeuds.TryGetValue(node, out l))
                {
                    l = _reserve.Count > 0 ? _reserve.Pop() : new List<int>(2);
                    _noeuds.Add(node, l);
                }
                if (!l.Contains(ext)) l.Add(ext);
                node = node.ParentNode;
            }
        }

        // Chaque nœud parcouru : la région en cours atteint-elle une extrémité de lien ?
        public static void VisitPostfix(KnowledgeDisjointRegionsFinder.Accepter __instance, PathLink link)
        {
            if (_noeuds.Count == 0 || link == null) return;
            List<int> exts;
            if (!_noeuds.TryGetValue(link.head.Node, out exts)) return;
            try
            {
                object r = _regionCourante.GetValue(__instance.Finder);
                if (r == null) return;
                for (int i = 0; i < exts.Count; i++)
                {
                    List<object> l = _regions[exts[i]];
                    if (!l.Contains(r)) l.Add(r);
                }
            }
            catch (Exception ex) { Erreur("parcours", ex); }
        }

        // Juste avant le résultat : réunion des régions des deux bouts de chaque lien. Les régions d'un bout viennent du
        // parcours (VisitPostfix) et de la table du jeu (_nodeRegions : nœuds racines des objets intéressants).
        public static void ResultatPrefix(KnowledgeDisjointRegionsFinder __instance)
        {
            if (_paires == 0)
            {
                if (_dernieresPaires > 0) { _dernieresPaires = 0; _derniereFusions = -1; _derniersSansRegion = -1; _derniersDeja = -1; _derniersSansNoeud = -1; }
                return;
            }
            try
            {
                System.Collections.IDictionary table = _regionsDesNoeuds == null ? null : _regionsDesNoeuds.GetValue(__instance) as System.Collections.IDictionary;
                if (table != null && table.Count > 0)
                    foreach (KeyValuePair<PathNode, List<int>> kv in _noeuds)
                    {
                        object r = table.Contains(kv.Key) ? table[kv.Key] : null;
                        if (r == null) continue;
                        for (int i = 0; i < kv.Value.Count; i++)
                        {
                            List<object> l = _regions[kv.Value[i]];
                            if (!l.Contains(r)) l.Add(r);
                        }
                    }
                int fusions = 0, sansRegion = 0, deja = 0, sansNoeud = 0;
                for (int p = 0; p < _paires; p++)
                {
                    List<object> a = _regions[2 * p], b = _regions[2 * p + 1];
                    if (_sansNoeud[2 * p] || _sansNoeud[2 * p + 1])
                    {
                        sansNoeud++;
                        Cause(p, "un bout n'a aucun nœud de chemin praticable (case " + (_sansNoeud[2 * p] ? _de[p] : _vers[p]) + ")");
                        continue;
                    }
                    if (a.Count == 0 || b.Count == 0)
                    {
                        sansRegion++;
                        Cause(p, "le bout " + (a.Count == 0 ? _de[p] : _vers[p]) + " n'est atteint par aucune région (aucun objet intéressant pour l'IA de ce côté, ou bout isolé)");
                        continue;
                    }
                    bool avant = _sommet.Invoke(a[0], null) == _sommet.Invoke(b[0], null);
                    object premiere = null;
                    int n = Reunir(a, ref premiere) + Reunir(b, ref premiere);
                    fusions += n;
                    if (n == 0 && avant) { deja++; Cause(p, "les deux bouts sont déjà dans la même région de l'IA (le parcours du jeu passe par le lien)"); }
                    else Cause(p, "régions des deux bouts réunies par le plugin (" + n + " réunion(s))");
                }
                if (fusions != _derniereFusions || sansRegion != _derniersSansRegion || _paires != _dernieresPaires || deja != _derniersDeja || sansNoeud != _derniersSansNoeud)
                {
                    _derniereFusions = fusions; _derniersSansRegion = sansRegion; _dernieresPaires = _paires; _derniersDeja = deja; _derniersSansNoeud = sansNoeud;
                    Plugin.Log.LogInfo("[Liens] régions de l'IA : " + _paires + " lien(s) de chemin : " + fusions + " réunion(s) faite(s) par le plugin, " +
                        deja + " lien(s) déjà dans une même région, " + sansRegion + " lien(s) dont un bout n'est atteint par aucune région, " +
                        sansNoeud + " lien(s) dont un bout n'a pas de nœud de chemin" + (table == null ? " (table _nodeRegions non lue)" : "") + ".");
                }
            }
            catch (Exception e) { Erreur("réunion", e); }
            finally
            {
                for (int i = 0; i < _regions.Count; i++) _regions[i].Clear();
            }
        }

        // une ligne par lien et par cause, au plus MaxLignesCause pour la session (n'alloue qu'avant ce plafond)
        static void Cause(int p, string cause)
        {
            if (_lignesCause >= MaxLignesCause) return;
            string cle = _de[p] + ">" + _vers[p] + ":" + cause;
            if (!_causesNotees.Add(cle)) return;
            _lignesCause++;
            Plugin.Log.LogInfo("[Liens] région du lien " + _de[p] + " → " + _vers[p] + " : " + cause +
                (_lignesCause == MaxLignesCause ? " (dernière ligne de ce type)" : "") + ".");
        }

        // Knowledge.SignalOutOfReach(A, B, …) : chemin de l'IA échoué de A vers B ; le jeu exclut alors B et tous les objets
        // reliés à ses accès pour A (KnowledgeExcluder), ce qui peut rayer tout un côté d'un portail. Diagnostic limité,
        // seulement s'il existe des liens de chemin.
        public static void HorsDePorteePrefix(GameObject __0, GameObject __1)
        {
            if (_lignesExclusion >= MaxLignesExclusion || _paires == 0) return;
            try
            {
                if (__0 == null || __1 == null) return;
                _lignesExclusion++;
                XYZ a = XYZ.FromVector3(__0.transform.position + Vector3.up * 0.1f), b = XYZ.FromVector3(__1.transform.position + Vector3.up * 0.1f);
                Plugin.Log.LogInfo("[Liens] exclusion de l'IA (" + _lignesExclusion + "/" + MaxLignesExclusion + ") : chemin échoué de " + __0.name + " (" + a +
                    ") vers « " + __1.name + " » (" + b + ") ; le jeu raye cet objet et ses voisins pour ce Bricktron" + LienProche(a, b) + ".");
            }
            catch { }
        }

        // lien le plus proche du trajet échoué (somme des distances A → un bout et B → l'autre bout, en cases)
        static string LienProche(XYZ a, XYZ b)
        {
            int meilleur = int.MaxValue, choix = -1;
            for (int p = 0; p < _de.Count && p < _vers.Count; p++)
            {
                int d = Ecart(a, _de[p]) + Ecart(b, _vers[p]);
                if (d < meilleur) { meilleur = d; choix = p; }
            }
            if (choix < 0) return "";
            return " ; lien le plus proche " + _de[choix] + " → " + _vers[choix] + " (" + Ecart(a, _de[choix]) + " cases du Bricktron à son entrée, " +
                   Ecart(b, _vers[choix]) + " cases de la sortie à l'objet)";
        }

        static int Ecart(XYZ u, XYZ v) { return Math.Abs(u.x - v.x) + Math.Abs(u.y - v.y) + Math.Abs(u.z - v.z); }

        static int Reunir(List<object> l, ref object premiere)
        {
            int n = 0;
            for (int i = 0; i < l.Count; i++)
            {
                object r = l[i];
                if (premiere == null) { premiere = r; continue; }
                if (_sommet.Invoke(premiere, null) == _sommet.Invoke(r, null)) continue;
                _arg[0] = premiere;
                _reunir.Invoke(r, _arg);
                _arg[0] = null;
                n++;
            }
            return n;
        }

        static void Erreur(string quoi, Exception e)
        {
            if (_erreurs >= 10) return;
            _erreurs++;
            Plugin.Log.LogWarning("[Liens] régions de l'IA (" + quoi + ") : " + e.GetType().Name + " : " + e.Message + (_erreurs == 10 ? " (dernière ligne de ce type)" : ""));
        }
    }
}

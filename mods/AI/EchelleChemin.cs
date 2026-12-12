// Échelle utilisable (v0.23) : dans Castle Story, un Bricktron ne se hisse que sur une marche d'un bloc ; le système
// d'échelle du studio (type de branche « Ladder ») a été retiré. Ici :
//   1. CHEMINS : chaque colonne d'échelles construites (contiguës, même mur) relie la case au pied de la colonne à la case
//      sur le dessus du mur, juste derrière le haut de la colonne. Le lien est ajouté aux voisins du nœud de chemin
//      (TerrainPathNode.Init, postfix) ; quand les colonnes changent, les cases concernées sont marquées « à refaire »
//      (TestPathfinding.DirtyVoxels) : le jeu reconstruit lui-même les niveaux de détail et les régions connues.
//   2. MOUVEMENT : quand un Bricktron se trouve au bout d'un lien et que son prochain point de passage est l'autre bout,
//      le plugin le fait monter (ou descendre) le long de l'échelle à vitesse régulière, face au mur ; pendant ce temps
//      les contrôles « sol sous les pieds » et « chemin bloqué » du jeu sont suspendus pour lui.
using System;
using System.Collections.Generic;
using Brix.Engine;
using Brix.Game.AI;
using Brix.Game.AI.Pathfinding;
using Brix.Game.Components.Volumes;
using Brix.Game.Semantique;
using Brix.Pathfinding;
using Brix.Pathfinding.Test;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public class EchelleChemin : MonoBehaviour
    {
        // ---------------------------------------------------------------- colonnes et liens
        class Link { public XYZ other; public int weight; public Vector3 wallDir; public float climbX, climbZ; }
        static Dictionary<XYZ, Link> _links = new Dictionary<XYZ, Link>();
        static float _nextScan, _nextCrystal, _nextDemo;

        // v0.30.6 : démolition des échelles. Un plan de démolition (« anti-plan ») posé sur une échelle n'était jamais
        // exécuté : les cases d'accès sont dans le vide (échelle en hauteur, cases de l'échelle occupées). Une fois le
        // plan validé (commit), le plugin l'exécute lui-même après 2 s, comme si un ouvrier l'avait terminé
        // (Blueprint.MorphToObject : la structure est retirée, le plan disparaît, matériaux rendus par la démolition
        // remboursée). Hôte seulement.
        static readonly Dictionary<int, float> _antiSeen = new Dictionary<int, float>();
        static void DemolishLadders()
        {
            if (Time.realtimeSinceStartup < _nextDemo) return;
            _nextDemo = Time.realtimeSinceStartup + 1f;
            if (Echelle.Count == 0) return;
            try
            {
                if (!UnityEngine.Networking.NetworkServer.active) return;
                var alive = new HashSet<int>();
                foreach (Brix.Game.Components.Blueprint bp in FindObjectsOfType<Brix.Game.Components.Blueprint>())
                {
                    if (bp == null || !bp.IsAnti) continue;
                    object com = Traverse.Create(bp).Field("commited").GetValue();
                    if (!(com is bool) || !(bool)com) continue;
                    var v = bp.GetComponent<IVolume>();
                    if (v == null) continue;
                    bool ladder = false;
                    foreach (var item in VolumeRegistry.VolumesWithPropertyAt(v.blueprint, VProperty.occupy))
                        if (item != null && item.GameObject != null && item.GameObject.GetComponent<EchelleMarqueur>() != null) { ladder = true; break; }
                    if (!ladder) continue;
                    int id = bp.GetInstanceID();
                    alive.Add(id);
                    float t0;
                    if (!_antiSeen.TryGetValue(id, out t0)) { _antiSeen[id] = Time.realtimeSinceStartup; continue; }
                    if (Time.realtimeSinceStartup - t0 < 2f) continue;
                    _antiSeen.Remove(id);
                    bp.MorphToObject();
                    Plugin.Log.LogInfo("[Échelle] démolition d'une échelle exécutée (plan de démolition validé).");
                }
                var gone = new List<int>();
                foreach (int k in _antiSeen.Keys) if (!alive.Contains(k)) gone.Add(k);
                foreach (int k in gone) _antiSeen.Remove(k);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] démolition : " + e.Message); _nextDemo = Time.realtimeSinceStartup + 30f; }
        }
        // case d'une échelle reliée → (pied, haut) de sa colonne
        static Dictionary<XYZ, KeyValuePair<XYZ, XYZ>> _cols = new Dictionary<XYZ, KeyValuePair<XYZ, XYZ>>();
        static int _columns;

        internal static void Init(Harmony h)
        {
            InitOrders(h);
            h.Patch(AccessTools.Method(typeof(TerrainPathNode), "Init"),
                postfix: new HarmonyMethod(typeof(EchelleChemin).GetMethod("NodeInitPostfix")));
            h.Patch(AccessTools.Method(typeof(Locomotion4), "PathBlockedAt"),
                prefix: new HarmonyMethod(typeof(EchelleChemin).GetMethod("SkipWhileClimbing")));
            // le jeu replace le Bricktron à chaque image selon l'animation (TargetMatcher) : suspendu pendant la montée
            h.Patch(AccessTools.Method(typeof(Locomotion4), "ComputeAnimatorMotion"),
                prefix: new HarmonyMethod(typeof(EchelleChemin).GetMethod("SkipWhileClimbing")));
            h.Patch(AccessTools.Method(typeof(Locomotion4), "CheckSnapToFloor"),
                prefix: new HarmonyMethod(typeof(EchelleChemin).GetMethod("SkipWhileClimbing")));
        }

        // ---------------------------------------------------------------- ordre « emprunter l'échelle »
        // Bricktron(s) sélectionné(s) + clic sur une échelle reliée : le jeu donne soit un ordre « aller vers ce volume »
        // (clic sur l'objet), soit « aller à cette position » (point touché sur l'échelle). Dans les deux cas on remplace la
        // destination par l'autre bout de la colonne : le haut si le Bricktron est en bas, le pied s'il est en haut.
        static System.Reflection.MethodInfo _moveTo;
        static void InitOrders(Harmony h)
        {
            try
            {
                Type dop = AccessTools.TypeByName("Brix.Game.AI.DirectOrderProject") ?? AccessTools.TypeByName("DirectOrderProject");
                if (dop == null) { Plugin.Log.LogWarning("[Échelle] ordres : DirectOrderProject introuvable."); return; }
                _moveTo = AccessTools.Method(dop, "AddMoveToGoal");
                System.Reflection.MethodInfo vol = AccessTools.Method(dop, "AddMoveToVolumeGoal");
                if (_moveTo != null)
                    h.Patch(_moveTo, prefix: new HarmonyMethod(typeof(EchelleChemin).GetMethod("MoveToPrefix")));
                if (vol != null)
                    h.Patch(vol, prefix: new HarmonyMethod(typeof(EchelleChemin).GetMethod("MoveToVolumePrefix")));
                Plugin.Log.LogInfo("[Échelle] ordre « emprunter l'échelle » : " + Sig(_moveTo) + " ; " + Sig(vol));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] ordres : " + e.Message); }
        }
        static string Sig(System.Reflection.MethodInfo m)
        {
            if (m == null) return "absent";
            var sb = new System.Text.StringBuilder(m.Name + "(");
            foreach (var p in m.GetParameters()) sb.Append(p.ParameterType.Name + " ");
            return sb.Append(")").ToString();
        }

        static XYZ? CellOf(object v)
        {
            if (v is Vector3) return XYZ.FromVector3((Vector3)v);
            if (v is XYZ) return (XYZ)v;
            return null;
        }

        // destination de l'autre bout de colonne pour ce Bricktron, si « cell » est une case d'échelle reliée
        static bool LadderDest(Component who, XYZ cell, bool strictlyAboveFoot, out XYZ dest)
        {
            dest = default(XYZ);
            KeyValuePair<XYZ, XYZ> col;
            if (!_cols.TryGetValue(cell, out col)) return false;
            if (strictlyAboveFoot && cell.y <= col.Key.y) return false;   // clic au sol au pied : ordre normal
            float y = who == null ? col.Key.y : who.transform.position.y;
            dest = y < (col.Key.y + col.Value.y) * 0.5f ? col.Value : col.Key;
            return true;
        }

        public static void MoveToPrefix(object[] __args)
        {
            try
            {
                if (_cols.Count == 0 || __args == null || __args.Length < 2) return;
                XYZ? cell = CellOf(__args[1]);
                if (!cell.HasValue) return;
                XYZ dest;
                // le point touché sur l'échelle peut tomber sur la case de l'échelle ou juste devant
                XYZ c0 = cell.Value;
                Component who = __args[0] as Component;
                if (!LadderDest(who, c0, true, out dest))
                {
                    bool found = false;
                    foreach (XYZ off in Around)
                        if (off.y == 0 && LadderDest(who, c0 + off, true, out dest)) { found = true; break; }
                    if (!found) return;
                }
                __args[1] = __args[1] is Vector3 ? (object)dest.ToVector3() : dest;
                Plugin.Log.LogInfo("[Échelle] ordre : " + (who != null ? who.name : "?") + " emprunte l'échelle vers " + dest + ".");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] ordre : " + e.Message); }
        }

        public static bool MoveToVolumePrefix(object[] __args)
        {
            try
            {
                if (_cols.Count == 0 || _moveTo == null || __args == null || __args.Length < 2) return true;
                GameObject target = __args[1] as GameObject;
                if (target == null && __args[1] is Component) target = ((Component)__args[1]).gameObject;
                EchelleMarqueur m = target == null ? null : target.GetComponentInParent<EchelleMarqueur>();
                if (m == null) return true;
                Component who = __args[0] as Component;
                XYZ cell = XYZ.FromVector3(m.transform.position + Vector3.up * 0.1f), dest;
                if (!LadderDest(who, cell, false, out dest) && !LadderDest(who, cell + XYZ.up, false, out dest))
                {
                    Plugin.Log.LogInfo("[Échelle] ordre : cette échelle n'est pas reliée (colonne incomplète), ordre normal.");
                    return true;
                }
                // on remplace par « aller à » l'autre bout (mêmes options : ordre en file si demandé)
                var ps = _moveTo.GetParameters();
                var args = new object[ps.Length];
                args[0] = __args[0];
                args[1] = ps[1].ParameterType == typeof(Vector3) ? (object)dest.ToVector3() : dest;
                for (int i = 2; i < ps.Length; i++)
                {
                    Type pt = ps[i].ParameterType;
                    args[i] = pt.IsValueType ? Activator.CreateInstance(pt) : null;
                }
                // dernier booléen de l'ordre d'origine = mise en file d'attente (Maj)
                if (ps.Length >= 3 && ps[ps.Length - 1].ParameterType == typeof(bool) && __args[__args.Length - 1] is bool)
                    args[ps.Length - 1] = __args[__args.Length - 1];
                _moveTo.Invoke(null, args);
                Plugin.Log.LogInfo("[Échelle] ordre : " + (who != null ? who.name : "?") + " emprunte l'échelle vers " + dest + ".");
                return false;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] ordre (volume) : " + (e.InnerException ?? e).Message); return true; }
        }

        static AccessTools.FieldRef<TerrainPathNode, PathBranch[]> _siblings;
        public static void NodeInitPostfix(TerrainPathNode __instance, TestTerrainLod __0)
        {
            if (_links.Count == 0 && Portail.Links.Count == 0) return;
            try
            {
                XYZ at = __instance.RepresentativePosition;
                Link l;
                if (_links.TryGetValue(at, out l)) AddBranch(__instance, __0, l.other, l.weight);
                List<XYZ> dests;
                if (Portail.Links.TryGetValue(at, out dests))
                    foreach (XYZ d in dests) AddBranch(__instance, __0, d, Portail.Weight);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] lien de chemin : " + e.Message); }
        }

        static void AddBranch(TerrainPathNode node, TestTerrainLod lod, XYZ to, int weight)
        {
            TerrainPathNode other = lod.GetPathNode(to) as TerrainPathNode;
            if (other == null) return;
            if (_siblings == null) _siblings = AccessTools.FieldRefAccess<TerrainPathNode, PathBranch[]>("siblings");
            PathBranch[] cur = _siblings(node) ?? new PathBranch[0];
            foreach (PathBranch b in cur) if (b.Node == other) return;
            var next = new PathBranch[cur.Length + 1];
            Array.Copy(cur, next, cur.Length);
            next[cur.Length] = new PathBranch(other, PathBranch.BranchType.Full, weight);
            _siblings(node) = next;
        }

        // Recalcule les colonnes à partir des échelles construites (EchelleMarqueur), toutes les 2 s.
        static void Scan()
        {
            var ladders = new List<KeyValuePair<XYZ, Vector3>>();   // case du bas de chaque échelle, direction du mur
            var heights = new Dictionary<XYZ, int>();                  // hauteur (2, ou 1 pour une demi-échelle)
            foreach (EchelleMarqueur m in Echelle.Markers)
            {
                if (m == null || !m.isActiveAndEnabled) continue;
                Transform t = m.transform;
                Vector3 wd = t.TransformDirection(Vector3.left);  // le mur est du côté -x de l'objet
                wd = Mathf.Abs(wd.x) >= Mathf.Abs(wd.z) ? new Vector3(Mathf.Sign(wd.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(wd.z));
                XYZ cell = XYZ.FromVector3(t.position + Vector3.up * 0.1f);
                // le mur doit être plein : sinon on essaie les autres directions horizontales
                if (!Voxel.IsFull(cell + V(wd)))
                    foreach (Vector3 d in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                        if (Voxel.IsFull(cell + V(d))) { wd = d; break; }
                ladders.Add(new KeyValuePair<XYZ, Vector3>(cell, wd));
                heights[cell] = m.Half ? 1 : 2;
            }
            // regroupement par colonne : même x, z, mur ; échelles empilées tous les 2 blocs
            var newLinks = new Dictionary<XYZ, Link>();
            var newCols = new Dictionary<XYZ, KeyValuePair<XYZ, XYZ>>();
            var groups = new Dictionary<string, List<int>>();
            foreach (var l in ladders)
            {
                string k = l.Key.x + ";" + l.Key.z + ";" + l.Value;
                List<int> ys; if (!groups.TryGetValue(k, out ys)) { ys = new List<int>(); groups[k] = ys; }
                ys.Add(l.Key.y);
            }
            int cols = 0;
            foreach (var g in groups)
            {
                string[] p = g.Key.Split(';');
                int x = int.Parse(p[0]), z = int.Parse(p[1]);
                Vector3 wd = ladders.Find(l => l.Key.x == x && l.Key.z == z && (l.Key.x + ";" + l.Key.z + ";" + l.Value) == g.Key).Value;
                XYZ w = new XYZ(Mathf.RoundToInt(wd.x), 0, Mathf.RoundToInt(wd.z));
                List<int> ys = g.Value; ys.Sort();
                int start = 0;
                for (int i = 1; i <= ys.Count; i++)
                {
                    int hPrev = H(heights, x, ys[i - 1], z);
                    if (i < ys.Count && ys[i] - ys[i - 1] <= hPrev) continue;
                    XYZ bottom = new XYZ(x, ys[start], z), top = new XYZ(x, ys[i - 1] + hPrev - 1, z);
                    int colFrom = ys[start], colTo = ys[i - 1] + hPrev - 1;
                    start = i;
                    // pied : la case de l'échelle si elle est posée au sol, sinon la case praticable juste en dessous
                    // (échelle accrochée un peu au-dessus du sol) ou juste devant
                    XYZ foot = default(XYZ); bool hasFoot = false;
                    // v0.25.1 : jamais dans une case de l'échelle (occupée) : devant l'échelle, ou sous une échelle suspendue
                    for (int dy = 0; dy >= -4 && !hasFoot; dy--)
                        foreach (XYZ c in dy == 0 ? new[] { bottom - w } : new[] { bottom + XYZ.up * dy, bottom - w + XYZ.up * dy })
                        {
                            if (Usable(c)) { foot = c; hasFoot = true; break; }
                        }
                    if (!hasFoot)
                    {
                        string why = "[Échelle] colonne " + bottom + "→" + top + " (mur " + w + ") : pas de case praticable au pied, pas de lien. " + Describe(bottom, w);
                        if (_logged.Add(why)) Plugin.Log.LogInfo(why);
                        continue;
                    }
                    XYZ topNode = default(XYZ); bool found = false;
                    // v0.25.1 : la case la plus BASSE sur le dessus du mur, posée sur du plein (avant : la première trouvée,
                    // qui pouvait flotter au-dessus du mur quand la colonne dépasse → chute à l'arrivée)
                    for (int dy = -3; dy <= 3 && !found; dy++)
                    {
                        XYZ c = top + w + XYZ.up * dy;
                        if (Voxel.IsFull(c) || !Voxel.IsFull(c - XYZ.up)) continue;
                        if (Usable(c)) { topNode = c; found = true; }
                    }
                    if (!found)
                    {
                        string why = "[Échelle] colonne " + bottom + "→" + top + " (mur " + w + ") : pas de sol au-dessus du mur, pas de lien. Haut du mur (y-1… y+3) : " + Column(top + w);
                        if (_logged.Add(why)) Plugin.Log.LogInfo(why);
                        continue;
                    }
                    string ok = "[Échelle] colonne " + bottom + "→" + top + " (mur " + w + ") : pied " + foot + " relié à " + topNode + ".";
                    if (_logged.Add(ok)) Plugin.Log.LogInfo(ok);
                    int weight = 40 + 10 * (topNode.y - foot.y + 2);
                    bottom = foot;
                    for (int cy = colFrom; cy <= colTo; cy++) newCols[new XYZ(x, cy, z)] = new KeyValuePair<XYZ, XYZ>(foot, topNode);
                    newLinks[bottom] = new Link { other = topNode, weight = weight, wallDir = wd, climbX = x, climbZ = z };
                    newLinks[topNode] = new Link { other = bottom, weight = weight + 60, wallDir = wd, climbX = x, climbZ = z };
                    cols++;
                }
            }
            _cols = newCols;
            if (Same(newLinks, _links)) return;
            var dirty = new HashSet<XYZ>();
            foreach (XYZ k in _links.Keys) dirty.Add(k);
            foreach (XYZ k in newLinks.Keys) dirty.Add(k);
            _links = newLinks;
            _columns = cols;
            try
            {
                TestPathfinding tp = TestPathfinding.Instance;
                if (tp != null) foreach (XYZ d in dirty) tp.DirtyVoxels.Add(d);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] mise à jour des chemins : " + e.Message); }
            Plugin.Log.LogInfo("[Échelle] " + cols + " colonne(s) d'échelles utilisable(s) (" + ladders.Count + " échelle(s) construite(s)).");
        }

        // diagnostic : contenu des cases autour du pied (P = plein, N = nœud de chemin, . = vide)
        static string Describe(XYZ b, XYZ w)
        {
            var sb = new System.Text.StringBuilder("Sous le pied (y, y-1… y-4) : ");
            foreach (XYZ off in new[] { new XYZ(0, 0, 0), new XYZ(-w.x, 0, -w.z), w })
            {
                sb.Append(off == w ? "mur " : off.x == 0 && off.z == 0 ? "échelle " : "devant ");
                for (int dy = 0; dy >= -4; dy--)
                {
                    XYZ c = b + off + XYZ.up * dy;
                    WalkablePathNode n = null; try { n = PathNodeRegistry.At(c); } catch { }
                    sb.Append(Voxel.IsFull(c) ? 'P' : (n != null && !n.IsEmpty) ? 'N' : '.');
                }
                sb.Append("  ");
            }
            return sb.ToString();
        }

        static string Column(XYZ c)
        {
            var sb = new System.Text.StringBuilder();
            for (int dy = -1; dy <= 3; dy++)
            {
                XYZ p = c + XYZ.up * dy;
                WalkablePathNode n = null; try { n = PathNodeRegistry.At(p); } catch { }
                sb.Append(Voxel.IsFull(p) ? 'P' : (n != null && !n.IsEmpty) ? 'N' : '.');
            }
            return sb.ToString();
        }

        // case praticable : nœud de chemin, sol plein dessous, sans obstacle
        static bool Usable(XYZ c)
        {
            WalkablePathNode n = PathNodeRegistry.At(c);
            if (n == null || n.IsEmpty || Voxel.IsFull(c) || !Voxel.IsFull(c - XYZ.up)) return false;
            TerrainPathNode tn = n as TerrainPathNode;
            try { if (tn != null && tn.ObstacleCount > 0) return false; } catch { }
            return true;
        }

        static int H(Dictionary<XYZ, int> h, int x, int y, int z) { int v; return h.TryGetValue(new XYZ(x, y, z), out v) ? v : 2; }

        static XYZ V(Vector3 d) { return new XYZ(Mathf.RoundToInt(d.x), 0, Mathf.RoundToInt(d.z)); }
        static readonly HashSet<string> _logged = new HashSet<string>();

        static bool Same(Dictionary<XYZ, Link> a, Dictionary<XYZ, Link> b)
        {
            if (a.Count != b.Count) return false;
            foreach (var kv in a) { Link o; if (!b.TryGetValue(kv.Key, out o) || !(o.other == kv.Value.other)) return false; }
            return true;
        }

        // ---------------------------------------------------------------- mouvement
        class Climb { public Vector3[] pts; public int seg; public Quaternion face; public float since; public bool snap, up, animOn; public string name; public Vector3 pos; public Animator anim; public int prevState; public bool hadPrev; public object graph; public string clipName; public float holdUntil, endSpeed; public int phase; }
        static readonly Dictionary<Locomotion4, Climb> _climbing = new Dictionary<Locomotion4, Climb>();
        static Locomotion4[] _locos = new Locomotion4[0];
        static float _locosAt = -100f;
        static int _climbs;

        public static bool SkipWhileClimbing(Locomotion4 __instance) { return !_climbing.ContainsKey(__instance); }

        void Update()
        {
            if (Time.realtimeSinceStartup >= _nextCrystal) { _nextCrystal = Time.realtimeSinceStartup + 5f; Cristaux.Enable(); }
            FournaiseMagique.Tick();
            Portail.Tick();
            PaletteCristaux.Tick();
            PaletteBleue.Tick();
            DemolishLadders();
            Brouette.Tick();
            Capacites.Tick();
            if (!Plugin.LadderEnabled.Value) return;
            ReportTick();
            if (Time.realtimeSinceStartup >= _nextScan) { _nextScan = Time.realtimeSinceStartup + 2f; try { Scan(); } catch (Exception e) { Plugin.Log.LogWarning("[Échelle] colonnes : " + e.Message); } }
        }

        void LateUpdate()
        {
            if (_links.Count == 0 && _climbing.Count == 0 && Portail.Links.Count == 0) return;
            if (Time.realtimeSinceStartup - _locosAt > 1f) { _locos = FindObjectsOfType<Locomotion4>(); _locosAt = Time.realtimeSinceStartup; }
            foreach (Locomotion4 l in _locos)
            {
                if (l == null) continue;
                Climb c;
                if (_climbing.TryGetValue(l, out c)) { Step(l, c); continue; }
                if (Portail.Links.Count > 0 && Portail.TryTeleport(l)) continue;
                TryStart(l);
            }
        }

        // objet porté (les objets tenus en main s'appellent « Held… » dans le jeu)
        static string Held(Transform t)
        {
            foreach (Transform x in t.GetComponentsInChildren<Transform>())
                if (x.gameObject.activeInHierarchy && x.name.StartsWith("Held")) return x.name;
            return null;
        }

        static float _nextNearLog;
        static readonly XYZ[] Around = {
            new XYZ(1,0,0), new XYZ(-1,0,0), new XYZ(0,0,1), new XYZ(0,0,-1),
            new XYZ(1,1,0), new XYZ(-1,1,0), new XYZ(0,1,1), new XYZ(0,1,-1),
            new XYZ(1,-1,0), new XYZ(-1,-1,0), new XYZ(0,-1,1), new XYZ(0,-1,-1),
            new XYZ(1,0,1), new XYZ(1,0,-1), new XYZ(-1,0,1), new XYZ(-1,0,-1) };
        static void TryStart(Locomotion4 l)
        {
            try
            {
                Transform t = ((Component)(object)l).transform;
                Vector3 from = t.position;
                XYZ occ = XYZ.FromVector3(from + Vector3.up * 0.1f);
                object nx = Traverse.Create(l).Property("PositionNext").GetValue();
                if (!(nx is XYZ)) return;
                XYZ next = (XYZ)nx;
                Link link;
                XYZ start = occ;
                if (!_links.TryGetValue(occ, out link) || !(next == link.other))
                {
                    // à une case du bout de l'échelle : le jeu essaierait d'aller tout droit vers l'autre bout (impossible),
                    // on part d'ici en passant par le bout de l'échelle
                    link = null;
                    foreach (XYZ off in Around)
                    {
                        Link k;
                        if (_links.TryGetValue(occ + off, out k) && next == k.other) { link = k; start = occ + off; break; }
                    }
                }
                if (link == null)
                {
                    // diagnostic : un Bricktron vise un bout d'échelle depuis une case qui n'est pas l'autre bout
                    Link want;
                    if (_links.TryGetValue(next, out want) && !(occ == want.other) && Time.realtimeSinceStartup >= _nextNearLog
                        && Mathf.Abs(occ.x - want.other.x) + Mathf.Abs(occ.z - want.other.z) <= 2 && Mathf.Abs(occ.y - want.other.y) <= 2)
                    {
                        _nextNearLog = Time.realtimeSinceStartup + 3f;
                        Plugin.Log.LogInfo("[Échelle] " + ((Component)(object)l).name + " en " + occ + " (pos " + from.ToString("F2") + ") vise " + next + " mais n'est pas sur " + want.other + ".");
                    }
                    return;
                }
                // décalage pieds / case : la position du Bricktron n'est pas forcément au centre de la case
                float feet = from.y - occ.y;
                Vector3 entry = start.ToVector3() + Vector3.up * feet;
                Vector3 to = link.other.ToVector3() + Vector3.up * feet;
                // le long de l'échelle : dans la case de l'échelle, devant le mur
                Vector3 rail = new Vector3(link.climbX, 0f, link.climbZ) - link.wallDir * 0.05f;
                bool up = to.y > from.y;
                Vector3[] pts = up
                    // v0.25.1 : en haut, le Bricktron s'arrête sur l'échelle un peu sous le bord (0,45) et se hisse pendant le
                    // clip d'arrivée ; en descente, il passe le bord en se baissant d'autant avant de saisir l'échelle
                    ? new[] { from, entry, new Vector3(rail.x, entry.y, rail.z), new Vector3(rail.x, to.y - 0.45f, rail.z), to }
                    : new[] { from, entry, new Vector3(rail.x, entry.y - 0.45f, rail.z), new Vector3(rail.x, to.y, rail.z), to };
                var c = new Climb { pts = pts, seg = 0, face = Quaternion.LookRotation(link.wallDir, Vector3.up), since = Time.time, pos = from, snap = GetSnap(l), up = up, name = ((Component)(object)l).name };
                SetSnap(l, false);
                SetLadder(l, true);
                _climbing[l] = c;
                _climbs++;
                string held = Held(t);
                Plugin.Log.LogInfo("[Échelle] " + c.name + (up ? " monte" : " descend") + (held != null ? " en portant « " + held + " »" : "") + " : " + from.ToString("F2") + " → " + to.ToString("F2") + ".");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] départ : " + e.Message); }
        }

        static void Step(Locomotion4 l, Climb c)
        {
            Transform t = ((Component)(object)l).transform;
            if (Time.time - c.since > 20f || c.seg >= c.pts.Length - 1) { End(l, c, t); return; }
            Vector3 target = c.pts[c.seg + 1];
            bool vertical = Mathf.Abs(target.y - c.pts[c.seg].y) > 0.5f;
            bool last = c.seg == c.pts.Length - 2;
            if (vertical && !c.animOn) LadderAnim(l, c, true, target);                // saisie de l'échelle
            else if (!vertical && c.animOn && c.phase != 3)
            {
                if (last && c.graph != null) EndClip(c);                               // on se hisse / on pose le pied
                else LadderAnim(l, c, false, Vector3.zero);
            }
            bool holding = Time.time < c.holdUntil;
            if (!holding && c.phase == 1 && c.anim != null) { PlayNamed(c, c.anim, c.up ? "Ladder_Cycle_GoingUp" : "Ladder_Cycle_GoingDown"); c.phase = 2; }
            float speed = vertical ? 1.4f * Mathf.Max(1f, Plugin.LadderClimbSpeed.Value) : (c.phase == 3 && c.endSpeed > 0f ? c.endSpeed : 1.5f);
            // position tenue par le plugin (le jeu peut encore toucher au transform entre deux images)
            Vector3 p = holding ? c.pos : Vector3.MoveTowards(c.pos, target, speed * Time.deltaTime);
            c.pos = p;
            t.position = p;
            if (vertical && c.animOn && _animOk && c.anim != null)
            {
                try { c.anim.SetBool(c.up ? _fromBottom : _fromTop, true); } catch { }
                if ((c.pos - c.pts[c.seg]).sqrMagnitude > 1f) LogAnimState(c);
            }
            if (vertical || c.phase == 3) t.rotation = c.face;
            else { Vector3 d = target - c.pts[c.seg]; d.y = 0; if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d.normalized, Vector3.up); }
            if ((p - target).sqrMagnitude < 0.0004f) c.seg++;
            if (c.seg >= c.pts.Length - 1) End(l, c, t);
        }

        static void End(Locomotion4 l, Climb c, Transform t)
        {
            if (c.animOn) LadderAnim(l, c, false, Vector3.zero);
            bool timeout = c.seg < c.pts.Length - 1;
            t.position = c.pts[c.pts.Length - 1];
            Plugin.Log.LogInfo("[Échelle] " + c.name + (c.up ? " arrivé en haut" : " arrivé en bas") + (timeout ? " (temps dépassé, placé d'office)" : "") + " en " + (Time.time - c.since).ToString("F1") + " s.");
            SetSnap(l, c.snap);
            SetLadder(l, false);
            _climbing.Remove(l);
        }

        static System.Reflection.FieldInfo _snapField;
        static bool GetSnap(Locomotion4 l)
        {
            if (_snapField == null) _snapField = AccessTools.Field(typeof(Locomotion4), "AutoSnapToFloor");
            object v = _snapField == null ? null : _snapField.GetValue(l);
            return !(v is bool) || (bool)v;
        }
        // Animation : le contrôleur d'animation des Bricktrons a gardé l'échelle du studio (paramètres
        // « IsGrabbingLadderFromBottom » / « IsGrabbingLadderFromTop », utilisés par l'ancien état Ladder du jeu).
        // On les active pendant la partie verticale ; s'ils n'existent pas, on le note et le Bricktron garde sa marche.
        static readonly int _fromBottom = Animator.StringToHash("IsGrabbingLadderFromBottom"), _fromTop = Animator.StringToHash("IsGrabbingLadderFromTop");
        static bool _animChecked, _animOk;
        static void LadderAnim(Locomotion4 l, Climb c, bool on, Vector3 dest)
        {
            c.animOn = on;
            try
            {
                if (c.anim == null) c.anim = ((Component)(object)l).GetComponentInChildren<Animator>();
                Animator a = c.anim;
                if (a == null) return;
                if (!_animChecked)
                {
                    _animChecked = true;
                    var ps = new System.Text.StringBuilder();
                    foreach (AnimatorControllerParameter p in a.parameters)
                    {
                        string n = p.name.ToLowerInvariant();
                        if (n.Contains("ladder") || n.Contains("climb") || n.Contains("echelle")) ps.Append(p.name + " ");
                        if (p.nameHash == _fromBottom || p.nameHash == _fromTop) _animOk = true;
                    }
                    var clips = new System.Text.StringBuilder();
                    if (a.runtimeAnimatorController != null)
                        foreach (AnimationClip cl in a.runtimeAnimatorController.animationClips)
                        {
                            string n = cl.name.ToLowerInvariant();
                            if (n.Contains("ladder") || n.Contains("climb") || n.Contains("echelle")) clips.Append(cl.name + " ");
                        }
                    Plugin.Log.LogInfo("[Échelle] animation : paramètres « " + ps + "», clips « " + clips + "» → " + (_animOk ? "animation d'échelle utilisée" : "pas d'animation d'échelle, marche conservée"));
                }
                if (!_animOk) return;
                if (on && !c.hadPrev) { c.prevState = a.GetCurrentAnimatorStateInfo(0).fullPathHash; c.hadPrev = true; }
                if (!on)
                {
                    a.SetBool(_fromBottom, false); a.SetBool(_fromTop, false);
                    StopCycle(c);   // le contrôleur d'animation du jeu reprend la main
                    return;
                }
                a.SetBool(c.up ? _fromBottom : _fromTop, true);
                // saisie de l'échelle (clip « Start »), puis cycle de montée/descente
                float len = PlayNamed(c, a, c.up ? "Ladder_GoingUp_Start" : "Ladder_GoingDown_Start");
                if (len > 0f) { c.holdUntil = Time.time + Mathf.Min(len, 1.2f); c.phase = 1; }
                else { PlayNamed(c, a, c.up ? "Ladder_Cycle_GoingUp" : "Ladder_Cycle_GoingDown"); c.phase = 2; }
                // de préférence par l'échelle d'origine du jeu (Movement.Ladder.UseLadder) : elle règle la destination,
                // envoie l'animation aux autres joueurs et la relâche d'elle-même à 0,5 bloc de l'arrivée
                if (on && UseLadder(l, dest)) return;
                a.SetBool(c.up ? _fromBottom : _fromTop, on);
                if (!on) { a.SetBool(_fromBottom, false); a.SetBool(_fromTop, false); }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] animation : " + e.Message); }
        }

        static System.Reflection.PropertyInfo _movementProp;
        static System.Reflection.FieldInfo _ladderStateField;
        static System.Reflection.MethodInfo _useLadder;
        static bool _useLadderLogged;
        static bool UseLadder(Locomotion4 l, Vector3 dest)
        {
            try
            {
                if (_movementProp == null) _movementProp = AccessTools.Property(typeof(Locomotion4), "Movement");
                object mv = _movementProp == null ? null : _movementProp.GetValue(l, null);
                if (mv == null) return false;
                if (_ladderStateField == null) _ladderStateField = AccessTools.Field(mv.GetType(), "Ladder");
                object ls = _ladderStateField == null ? null : _ladderStateField.GetValue(mv);
                if (ls == null) return false;
                if (_useLadder == null) _useLadder = AccessTools.Method(ls.GetType(), "UseLadder");
                if (_useLadder == null) return false;
                _useLadder.Invoke(ls, new object[] { dest });
                if (!_useLadderLogged) { _useLadderLogged = true; Plugin.Log.LogInfo("[Échelle] animation lancée par l'échelle d'origine du jeu (UseLadder)."); }
                return true;
            }
            catch (Exception e)
            {
                if (!_useLadderLogged) { _useLadderLogged = true; Plugin.Log.LogWarning("[Échelle] UseLadder : " + (e.InnerException ?? e).Message + " — paramètres d'animation réglés directement."); }
                return false;
            }
        }

        // v0.24.2 (journal du 5/12) : les clips du studio existent (Ladder_Cycle_GoingUp/Down) mais le contrôleur
        // d'animation n'a plus d'état qui les joue. On les joue directement sur l'Animator du Bricktron
        // (AnimationPlayableUtilities.PlayClip, Unity 5.6) pendant la partie verticale ; à la fin, le graphe est détruit
        // et le contrôleur du jeu reprend la main (marche, port de charge…).
        static Type _apu;
        static System.Reflection.MethodInfo _playClip;
        static bool _playChecked;
        static readonly Dictionary<string, AnimationClip> _clips = new Dictionary<string, AnimationClip>();

        static AnimationClip Clip(Animator a, string name)
        {
            AnimationClip cl;
            if (_clips.TryGetValue(name, out cl) && cl != null) return cl;
            if (a.runtimeAnimatorController == null) return null;
            foreach (AnimationClip x in a.runtimeAnimatorController.animationClips)
                if (x != null && x.name == name) { _clips[name] = x; return x; }
            return null;
        }

        // joue un clip d'échelle par son nom ; renvoie sa durée (0 si impossible)
        static float PlayNamed(Climb c, Animator a, string name)
        {
            if (c.clipName == name && c.graph != null) return 0f;
            if (!_playChecked)
            {
                _playChecked = true;
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    _apu = asm.GetType("UnityEngine.Experimental.Director.AnimationPlayableUtilities") ?? asm.GetType("UnityEngine.Animations.AnimationPlayableUtilities");
                    if (_apu != null) break;
                }
                if (_apu != null)
                    foreach (var m in _apu.GetMethods())
                        if (m.Name == "PlayClip" && m.GetParameters().Length == 3) { _playClip = m; break; }
                Plugin.Log.LogInfo("[Échelle] lecture directe des clips d'échelle : " + (_playClip != null ? "disponible" : "indisponible"));
            }
            if (_playClip == null) return 0f;
            AnimationClip clip = Clip(a, name);
            if (clip == null && name == "Ladder_GoingUp_End") clip = Clip(a, "Ladder_GoignUp_End");   // nom mal orthographié dans le jeu
            if (clip == null && name.StartsWith("Ladder_Cycle")) clip = Clip(a, "Ladder_Cycle_GoingUp");
            if (clip == null) { if (_missing.Add(name)) Plugin.Log.LogInfo("[Échelle] clip « " + name + " » introuvable."); return 0f; }
            StopCycle(c);
            try
            {
                var args = new object[] { a, clip, null };
                _playClip.Invoke(null, args);
                c.graph = args[2];
                c.clipName = name;
                return clip.length;
            }
            catch (Exception e) { _playClip = null; Plugin.Log.LogWarning("[Échelle] lecture du clip : " + (e.InnerException ?? e).Message); return 0f; }
        }
        static readonly HashSet<string> _missing = new HashSet<string>();

        // dernier pas : on se hisse en haut / on pose le pied en bas, à la vitesse du clip « End »
        static void EndClip(Climb c)
        {
            c.phase = 3;
            float len = c.anim == null ? 0f : PlayNamed(c, c.anim, c.up ? "Ladder_GoingUp_End" : "Ladder_GoingDown_End");
            float dist = (c.pts[c.pts.Length - 1] - c.pos).magnitude;
            c.endSpeed = len > 0.1f ? Mathf.Max(0.3f, dist / len) : 1.5f;
        }

        static void StopCycle(Climb c)
        {
            if (c.graph == null) return;
            try { var d = c.graph.GetType().GetMethod("Destroy", Type.EmptyTypes); if (d != null) d.Invoke(c.graph, null); }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] fin du clip : " + (e.InnerException ?? e).Message); }
            c.graph = null;
            c.clipName = null;
        }

        static float _nextAnimLog;
        static void LogAnimState(Climb c)
        {
            if (c.anim == null || Time.realtimeSinceStartup < _nextAnimLog) return;
            _nextAnimLog = Time.realtimeSinceStartup + 10f;
            try
            {
                var sb = new System.Text.StringBuilder();
                foreach (AnimatorClipInfo ci in c.anim.GetCurrentAnimatorClipInfo(0)) if (ci.clip != null) sb.Append(ci.clip.name + " ");
                Plugin.Log.LogInfo("[Échelle] " + c.name + " sur l'échelle, " + (c.graph != null ? "clip d'échelle joué directement" : "animation jouée : " + sb));
            }
            catch { }
        }

        static System.Reflection.FieldInfo _ladderField;
        static void SetLadder(Locomotion4 l, bool v)
        {
            try { if (_ladderField == null) _ladderField = AccessTools.Field(typeof(Locomotion4), "IsUsingLadder"); if (_ladderField != null && _ladderField.FieldType == typeof(bool)) _ladderField.SetValue(l, v); } catch { }
        }
        static void SetSnap(Locomotion4 l, bool v) { try { if (_snapField != null) _snapField.SetValue(l, v); } catch { } }

        float _nextReport;
        void ReportTick()
        {
            if (Time.realtimeSinceStartup < _nextReport) return;
            _nextReport = Time.realtimeSinceStartup + 120f;
            if (_climbs > 0) Plugin.Log.LogInfo("[Échelle] 2 dernières minutes : " + _climbs + " passage(s) par une échelle (" + _columns + " colonne(s)).");
            _climbs = 0;
        }

        internal static string Report()
        {
            string s = _climbs > 0 ? _climbs + " passage(s) par une échelle" : null;
            _climbs = 0;
            return s;
        }
    }
}

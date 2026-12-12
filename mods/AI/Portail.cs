// Cristaux magiques, étape 3 (v0.30) : portails de téléportation.
//
//  - Structure « Blueprints.CsrPortail » : copie de la statue de chevalier (objet posé au sol), apparence remplacée par
//    une arche (cadre en bois des planches, comme l'échelle) avec un voile de cristal bleu (matière du cristal brut).
//    Coût : cristal purifié ×2 + bloc de pierre ×2 (réglables).
//  - Réseau : tous les portails construits d'une même partie sont reliés entre eux. Devant chaque portail, une case
//    d'entrée (case praticable à côté du portail) ; le calcul de chemin reçoit un lien entrée A → entrée B pour chaque
//    paire (même mécanisme que l'échelle : TerrainPathNode.Init + cases à refaire).
//  - Passage : un Bricktron arrivé sur une entrée et dont le prochain point est l'entrée d'un autre portail est
//    transporté d'un coup, avec l'effet de bris de cristal aux deux bouts.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Engine;
using Brix.External.Factories;
using Brix.External.Factories.Templates;
using Brix.Game.AI;
using Brix.Game.AI.Pathfinding;
using Brix.Pathfinding.Test;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Portail
    {
        public const string Name = "CsrPortail";
        public const int Weight = 30;
        static Factory _createdIn;
        static float _next, _nextScan;
        static int _fails;

        // entrée → entrées des autres portails
        internal static Dictionary<XYZ, List<XYZ>> Links = new Dictionary<XYZ, List<XYZ>>();
        internal static readonly HashSet<PortailMarqueur> Markers = new HashSet<PortailMarqueur>();

        // ---------------------------------------------------------------- structure
        internal static void Tick()
        {
            if (Time.realtimeSinceStartup >= _nextScan) { _nextScan = Time.realtimeSinceStartup + 2f; try { Scan(); } catch (Exception e) { Plugin.Log.LogWarning("[Portail] réseau : " + e.Message); } }
            if (Time.realtimeSinceStartup < _next || _fails >= 5) return;
            _next = Time.realtimeSinceStartup + 1f;
            Factory cur = Echelle.FindFactory("Blueprints");
            if (cur == null || cur == _createdIn) return;
            try { if (Create()) _createdIn = cur; }
            catch (Exception e) { _fails++; Plugin.Log.LogError("[Portail] création impossible : " + e); }
        }

        static bool Create()
        {
            Factory bpFactory = Echelle.FindFactory("Blueprints");
            var srcBpKey = new Factory.AssetKey("Blueprints", "KnightStatue");
            if (bpFactory == null || !Factory.Exist(srcBpKey)) return false;
            foreach (Factory.AssetKey k in bpFactory.AssetKeys) if (k.Name == Name) return true;
            GameObject srcBp = Factory.Peek(srcBpKey);
            Brix.Game.Components.Blueprint sb = srcBp.GetComponent<Brix.Game.Components.Blueprint>();
            if (sb == null) throw new Exception("plan KnightStatue sans composant Blueprint");
            Factory.AssetKey srcResultKey = sb.BlueprintResult;
            Factory resultFactory = Echelle.FindFactory(srcResultKey.Factory);
            if (resultFactory == null || !Factory.Exist(srcResultKey)) return false;

            Factory.AssetKey resultKey = new Factory.AssetKey(srcResultKey.Factory, Name);
            if (!Factory.Exist(resultKey))
            {
                GameObject result = UnityEngine.Object.Instantiate(Factory.Peek(srcResultKey));
                result.name = Name;
                Restyle(result);
                result.AddComponent<PortailMarqueur>();
                Echelle.Retag(result, resultFactory.name);
                resultKey = resultFactory.AddAsset<CloneTemplate>(result);
                Echelle.EnsurePool(resultKey);
                Echelle.FixNetworkId(result, resultKey);
                FactoryRegistrator.RegisterFactory(resultFactory);
                try { Echelle.Dump("structure portail", result); } catch { }
            }
            GameObject bp = UnityEngine.Object.Instantiate(srcBp);
            bp.name = Name;
            bp.GetComponent<Brix.Game.Components.Blueprint>().BlueprintResult = resultKey;
            Restyle(bp);
            SetCost(bp);
            Echelle.Retag(bp, bpFactory.name);
            Factory.AssetKey bpKey = bpFactory.AddAsset<CloneTemplate>(bp);
            Echelle.EnsurePool(bpKey);
            Echelle.FixNetworkId(bp, bpKey);
            FactoryRegistrator.RegisterFactory(bpFactory);
            Plugin.Log.LogInfo("[Portail] structure créée : plan " + bpKey + " → " + resultKey + " (copie de " + srcResultKey + ").");
            return true;
        }

        // coût : cristal purifié + blocs de pierre (Description.Set(adjectif, quantité))
        static void SetCost(GameObject bp)
        {
            try
            {
                var rec = bp.GetComponent<Brix.Game.Semantique.Recepteur>();
                if (rec == null || rec.BaseCapacity == null) return;
                string before = rec.BaseCapacity.GetPrintableDescription();
                Type adj = AccessTools.TypeByName("Brix.Game.AI.Adjectif");
                object pur = AccessTools.Field(adj, "purifiedBlueCrystal").GetValue(null);
                object stone = AccessTools.Field(adj, "stoneBlock").GetValue(null);
                object desc = rec.BaseCapacity;
                AccessTools.Method(desc.GetType(), "Clear").Invoke(desc, null);
                // Description.Set(adj, n) ne modifie qu'un adjectif déjà présent : on l'ajoute d'abord (Set(adj))
                if (!DescSet(desc, pur, Math.Max(1, Plugin.PortalCrystals.Value))) { Plugin.Log.LogWarning("[Portail] coût : méthodes Set introuvables."); return; }
                if (Plugin.PortalStones.Value > 0) DescSet(desc, stone, Plugin.PortalStones.Value);
                Plugin.Log.LogInfo("[Portail] coût : " + before.Replace("\n", ", ") + " → " + rec.BaseCapacity.GetPrintableDescription().Replace("\n", ", "));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Portail] coût : " + (e.InnerException ?? e).Message); }
        }

        // Description : Add(adjectif) ajoute l'adjectif (quantité par défaut), Set(adjectif, n) règle la quantité
        internal static bool DescSet(object desc, object adj, int qty)
        {
            MethodInfo add = null, set = null;
            foreach (MethodInfo m in desc.GetType().GetMethods())
            {
                var ps = m.GetParameters();
                if (ps.Length < 1 || !ps[0].ParameterType.IsAssignableFrom(adj.GetType())) continue;
                if (ps.Length == 1 && (m.Name == "Add" || m.Name == "Set")) add = m;
                else if (ps.Length == 2 && m.Name == "Set" && ps[1].ParameterType.IsPrimitive) set = m;
            }
            if (add == null || set == null)
            {
                var sb = new System.Text.StringBuilder("[Portail] méthodes de Description :");
                foreach (MethodInfo m in desc.GetType().GetMethods())
                    if (m.Name == "Set" || m.Name == "Add") { sb.Append(" " + m.Name + "("); foreach (var p in m.GetParameters()) sb.Append(p.ParameterType.Name + " "); sb.Append(")"); }
                Plugin.Log.LogInfo(sb.ToString());
                return false;
            }
            add.Invoke(desc, new[] { adj });
            set.Invoke(desc, new[] { adj, Convert.ChangeType(qty, set.GetParameters()[1].ParameterType) });
            return true;
        }

        // ---------------------------------------------------------------- apparence : arche + voile de cristal
        static void Restyle(GameObject go)
        {
            MeshFilter target = null;
            foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) { target = mf; break; }
            if (target == null) return;
            Transform root = go.transform, mt = target.transform;
            // cadre : la boîte de sélection de l'objet (ses cases), sinon le maillage d'origine
            Bounds b = target.sharedMesh.bounds;
            Vector3 c = root.InverseTransformPoint(mt.TransformPoint(b.center));
            Vector3 e = Abs(root.InverseTransformVector(mt.TransformVector(b.extents)));
            BoxCollider bc = go.GetComponent<BoxCollider>();
            if (bc != null) { c = bc.center; e = bc.size * 0.5f; }
            float w = Mathf.Max(0.8f, Mathf.Max(e.x, e.z) * 2f) * 0.5f, y0 = c.y - e.y, y1 = c.y + e.y;
            bool alongX = e.x >= e.z;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var unit = new List<Vector3>(); var frame = new List<int>(); var core = new List<int>();
            const float post = 0.14f;
            // deux montants, un linteau
            Box(v, n, unit, frame, P(alongX, c, -w + post, y0, 0), P(alongX, c, -w, y1, 0), post, alongX);
            Box(v, n, unit, frame, P(alongX, c, w - post, y0, 0), P(alongX, c, w, y1, 0), post, alongX);
            Box(v, n, unit, frame, P(alongX, c, -w, y1 - post * 1.4f, 0), P(alongX, c, w, y1, 0), post, alongX);
            // voile : plaque mince entre les montants (deux faces)
            Box(v, n, unit, core, P(alongX, c, -w + post, y0 + 0.05f, 0), P(alongX, c, w - post, y1 - post * 1.4f, 0), 0.03f, alongX);
            for (int i = 0; i < v.Count; i++) { v[i] = mt.InverseTransformPoint(root.TransformPoint(v[i])); n[i] = mt.InverseTransformDirection(root.TransformDirection(n[i])).normalized; }
            var mesh = new Mesh { name = "CsrPortail" };
            mesh.SetVertices(v); mesh.SetNormals(n);
            var uv = new List<Vector2>(v.Count);
            foreach (Vector3 k in unit) uv.Add(Echelle.MapUv(k));
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(frame, 0); mesh.SetTriangles(core, 1);
            mesh.RecalculateBounds();
            Echelle.Tangents(mesh);
            target.sharedMesh = mesh;
            _meshes.Add(mesh); _units[mesh] = unit;
            Renderer r = target.GetComponent<Renderer>();
            if (r != null) r.sharedMaterials = new[] { Echelle.WoodMat ?? r.sharedMaterial, CrystalMat() ?? r.sharedMaterial };
            foreach (Renderer o in go.GetComponentsInChildren<Renderer>(true))
            {
                if (o == r) continue;
                MeshFilter mf = o.GetComponent<MeshFilter>();
                if (mf != null) mf.sharedMesh = new Mesh();
            }
        }

        static readonly List<Mesh> _meshes = new List<Mesh>();
        static readonly Dictionary<Mesh, List<Vector3>> _units = new Dictionary<Mesh, List<Vector3>>();
        // UV recalculés quand la texture des planches est connue (comme l'échelle)
        internal static void RefreshUv()
        {
            foreach (Mesh m in _meshes)
            {
                if (m == null) continue;
                var uv = new List<Vector2>();
                foreach (Vector3 k in _units[m]) uv.Add(Echelle.MapUv(k));
                m.SetUVs(0, uv);
            }
        }

        static Vector3 P(bool alongX, Vector3 c, float a, float y, float d) { return alongX ? new Vector3(c.x + a, y, c.z + d) : new Vector3(c.x + d, y, c.z + a); }
        static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }

        // pavé de p0 à p1 (coins opposés en largeur/hauteur), épaisseur « th » de part et d'autre du plan
        internal static void Box(List<Vector3> v, List<Vector3> n, List<Vector3> unit, List<int> t, Vector3 p0, Vector3 p1, float th, bool alongX)
        {
            Vector3 min = Vector3.Min(p0, p1), max = Vector3.Max(p0, p1);
            if (alongX) { min.z -= th; max.z += th; } else { min.x -= th; max.x += th; }
            Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            float len = max.y - min.y;
            foreach (Vector3 d in dirs)
            {
                Vector3 a = Mathf.Abs(d.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 bdir = Vector3.Cross(d, a);
                Vector3 ctr = (min + max) * 0.5f + Vector3.Scale(d, (max - min) * 0.5f);
                Vector3 ha = Vector3.Scale(a, (max - min) * 0.5f), hb = Vector3.Scale(bdir, (max - min) * 0.5f);
                int i0 = v.Count;
                Vector3[] q = { ctr - ha - hb, ctr + ha - hb, ctr + ha + hb, ctr - ha + hb };
                for (int k = 0; k < 4; k++)
                {
                    v.Add(q[k]); n.Add(d);
                    unit.Add(new Vector3(k == 1 || k == 2 ? 1 : 0, k >= 2 ? 1 : 0, Mathf.Max(0.3f, len)));
                }
                // orientation des faces vers l'extérieur
                if (Vector3.Dot(Vector3.Cross(q[1] - q[0], q[2] - q[0]), d) >= 0) { t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2); t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 3); }
                else { t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 1); t.Add(i0); t.Add(i0 + 3); t.Add(i0 + 2); }
            }
        }

        static Material _crystal;
        internal static Material CrystalMat()
        {
            if (_crystal != null) return _crystal;
            try
            {
                var k = new Factory.AssetKey("RawResources", "RawBlueCrystal");
                if (!Factory.Exist(k)) return null;
                Renderer r = Factory.Peek(k).GetComponentInChildren<Renderer>(true);
                _crystal = r == null ? null : r.sharedMaterial;
            }
            catch { }
            return _crystal;
        }

        // ---------------------------------------------------------------- réseau
        static void Scan()
        {
            var entries = new List<XYZ>();
            foreach (PortailMarqueur m in Markers)
            {
                if (m == null || !m.isActiveAndEnabled) continue;
                XYZ cell = XYZ.FromVector3(m.transform.position + Vector3.up * 0.1f);
                XYZ entry; if (Entry(m.transform, cell, out entry)) entries.Add(entry);
            }
            var links = new Dictionary<XYZ, List<XYZ>>();
            if (entries.Count >= 2)
                foreach (XYZ a in entries)
                {
                    var l = new List<XYZ>();
                    foreach (XYZ b in entries) if (!(a == b)) l.Add(b);
                    links[a] = l;
                }
            if (SameKeys(links, Links)) { Links = links; return; }
            var dirty = new HashSet<XYZ>(Links.Keys);
            foreach (XYZ k in links.Keys) dirty.Add(k);
            Links = links;
            try { TestPathfinding tp = TestPathfinding.Instance; if (tp != null) foreach (XYZ d in dirty) tp.DirtyVoxels.Add(d); } catch { }
            Plugin.Log.LogInfo("[Portail] réseau : " + Markers.Count + " portail(s), " + entries.Count + " entrée(s) praticable(s)" + (entries.Count >= 2 ? ", tous reliés." : " (il en faut 2 pour voyager)."));
        }

        static bool SameKeys(Dictionary<XYZ, List<XYZ>> a, Dictionary<XYZ, List<XYZ>> b)
        {
            if (a.Count != b.Count) return false;
            foreach (XYZ k in a.Keys) if (!b.ContainsKey(k)) return false;
            return true;
        }

        // case d'entrée : à côté du portail (devant d'abord), praticable, sol plein
        static bool Entry(Transform t, XYZ cell, out XYZ entry)
        {
            entry = default(XYZ);
            Vector3[] dirs = { t.forward, -t.forward, t.right, -t.right };
            foreach (Vector3 d0 in dirs)
            {
                Vector3 d = Mathf.Abs(d0.x) >= Mathf.Abs(d0.z) ? new Vector3(Mathf.Sign(d0.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(d0.z));
                for (int dy = 0; dy >= -1; dy--)
                {
                    XYZ c = cell + new XYZ((int)d.x, dy, (int)d.z);
                    WalkablePathNode n = PathNodeRegistry.At(c);
                    if (n == null || n.IsEmpty || Voxel.IsFull(c) || !Voxel.IsFull(c - XYZ.up)) continue;
                    entry = c; return true;
                }
            }
            return false;
        }

        // ---------------------------------------------------------------- passage
        static int _trips;
        static float _nextReport;
        internal static bool TryTeleport(Locomotion4 l)
        {
            try
            {
                Transform t = ((Component)(object)l).transform;
                XYZ occ = XYZ.FromVector3(t.position + Vector3.up * 0.1f);
                List<XYZ> dests;
                if (!Links.TryGetValue(occ, out dests)) return false;
                object nx = Traverse.Create(l).Property("PositionNext").GetValue();
                if (!(nx is XYZ)) return false;
                XYZ next = (XYZ)nx;
                if (!dests.Contains(next)) return false;
                float feet = t.position.y - occ.y;
                Vector3 from = t.position;
                t.position = next.ToVector3() + Vector3.up * feet;
                Effect(from); Effect(t.position);
                _trips++;
                if (Time.realtimeSinceStartup >= _nextReport)
                {
                    _nextReport = Time.realtimeSinceStartup + 60f;
                    Plugin.Log.LogInfo("[Portail] " + ((Component)(object)l).name + " passe de " + occ + " à " + next + " (" + _trips + " passage(s) depuis le début).");
                }
                return true;
            }
            catch { return false; }
        }

        static void Effect(Vector3 at)
        {
            try
            {
                var k = new Factory.AssetKey("EffetsParticules", "BreakBlueCrystal");
                if (!Factory.Exist(k)) return;
                GameObject fx = Factory.Instantiate(k);
                if (fx != null) fx.transform.position = at + Vector3.up * 0.5f;
            }
            catch { }
        }
    }

    public class PortailMarqueur : MonoBehaviour
    {
        float _next;
        void OnEnable() { Portail.Markers.Add(this); }
        void OnDisable() { Portail.Markers.Remove(this); }
        void OnDestroy() { Portail.Markers.Remove(this); }
        void Update()
        {
            if (Time.realtimeSinceStartup < _next) return;
            _next = Time.realtimeSinceStartup + 2f;
            // matières (le bois des planches n'est connu qu'une fois une planche chargée)
            try
            {
                foreach (Renderer r in GetComponentsInChildren<Renderer>())
                {
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null || mf.sharedMesh.name != "CsrPortail") continue;
                    Material wood = Echelle.WoodMat, cr = Portail.CrystalMat();
                    Material[] ms = r.sharedMaterials;
                    if (ms.Length == 2 && wood != null && cr != null && (ms[0] != wood || ms[1] != cr)) r.sharedMaterials = new[] { wood, cr };
                }
            }
            catch { }
        }
    }
}

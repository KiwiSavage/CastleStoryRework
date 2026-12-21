// Cristaux magiques, étape 3 (v0.30) : portails de téléportation.
//
//  - Structure « Blueprints.CsrPortail » : copie de la statue de chevalier (objet posé au sol), apparence remplacée par
//    une arche (cadre en bois des planches, comme l'échelle) avec un voile de cristal bleu (matière du cristal brut).
//    Coût : cristal purifié ×2 + bloc de pierre ×2 (réglables).
//  - Réseau : tous les portails construits d'une même partie sont reliés entre eux. Devant chaque portail, une case
//    d'entrée (case praticable à côté du portail) ; le calcul de chemin reçoit un lien entrée A → entrée B pour chaque
//    paire (même mécanisme que l'échelle : TerrainPathNode.Init + cases à refaire).
//  - Passage : un Bricktron à 3 cases au plus d'une entrée et dont le chemin emprunte le lien vers l'entrée d'un autre
//    portail (0.1.1 : lecture des nœuds du chemin, voir TryTeleport) est transporté d'un coup, avec l'effet de bris de cristal aux deux bouts (0.1.1 : nuée de lucioles et son
//    d'apparition, PortailArche.cs ; arche de pierre à la place de l'arche en bois, réglable).
//  - 0.2.0 : délai de passage (réglage PortailDelaiPassage, 0,6 s) : chez l'hôte, le Bricktron reste immobile devant le
//    voile pendant l'aspiration des lucioles, puis il est téléporté (Attente, maintenue par Source.Poursuivre). Annulé si
//    le Bricktron meurt ou disparaît, si son ordre change, ou si un des deux portails est détruit ou désactivé.
//    Effets vus par tous : chaque invité détecte lui-même le saut d'un Bricktron d'un portail à un autre (DetecterClient),
//    sans message réseau ; l'hôte, lui, joue les effets au moment de la décision (jamais deux fois).
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Engine;
using Brix.External.Factories;
using Brix.External.Factories.Templates;
using Brix.Game.AI;
using Brix.Game.Components.Volumes;
using Brix.Game.AI.Pathfinding;
using Brix.Pathfinding;
using Brix.Pathfinding.Test;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;
using CastleStoryRework.AI;

namespace CastleStoryRework.Magique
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
        // 0.1.1 : entrée → portail (effets de passage au bon voile)
        static Dictionary<XYZ, PortailMarqueur> _portailDe = new Dictionary<XYZ, PortailMarqueur>();

        // ---------------------------------------------------------------- structure
        internal static void Tick()
        {
            if (Time.realtimeSinceStartup >= _nextScan) { _nextScan = Time.realtimeSinceStartup + 2f; try { Scan(); } catch (Exception e) { Plugin.Log.LogWarning("[Portail] réseau : " + e.Message); } }
            try { Bilan(); } catch { }
            if (_attentes.Count > 0 || _vus.Count > 0) { try { PurgerAttentes(); } catch { } }
            if (Time.realtimeSinceStartup < _next || _fails >= 5) return;
            _next = Time.realtimeSinceStartup + 1f;
            Factory cur = Fabrique.FindFactory("Blueprints");
            if (cur == null || cur == _createdIn) return;
            try { if (Create()) _createdIn = cur; }
            catch (Exception e) { _fails++; Plugin.Log.LogError("[Portail] création impossible : " + e); }
        }

        static bool Create()
        {
            Factory bpFactory = Fabrique.FindFactory("Blueprints");
            var srcBpKey = new Factory.AssetKey("Blueprints", "KnightStatue");
            if (bpFactory == null || !Factory.Exist(srcBpKey)) return false;
            foreach (Factory.AssetKey k in bpFactory.AssetKeys) if (k.Name == Name) return true;
            Fabrique.PreparerBois();   // 0.1.0 : bois commun, même sans le plugin Logistique (échelles)
            GameObject srcBp = Factory.Peek(srcBpKey);
            Brix.Game.Components.Blueprint sb = srcBp.GetComponent<Brix.Game.Components.Blueprint>();
            if (sb == null) throw new Exception("plan KnightStatue sans composant Blueprint");
            Factory.AssetKey srcResultKey = sb.BlueprintResult;
            Factory resultFactory = Fabrique.FindFactory(srcResultKey.Factory);
            if (resultFactory == null || !Factory.Exist(srcResultKey)) return false;

            Factory.AssetKey resultKey = new Factory.AssetKey(srcResultKey.Factory, Name);
            if (!Factory.Exist(resultKey))
            {
                GameObject result = UnityEngine.Object.Instantiate(Factory.Peek(srcResultKey));
                result.name = Name;
                // 0.1.1 : arche de pierre (réglage PortailArche, figé à la première lecture) ; sinon arche en bois d'avant
                if (PortailArche.Construite) PortailArche.Construire(result, false);
                else Restyle(result);
                result.AddComponent<PortailMarqueur>();
                ApparenceMagique.Releve("du portail (objet)", result);
                Fabrique.Retag(result, resultFactory.name);
                resultKey = resultFactory.AddAsset<CloneTemplate>(result);
                Fabrique.EnsurePool(resultKey);
                Fabrique.FixNetworkId(result, resultKey);
                FactoryRegistrator.RegisterFactory(resultFactory);
                try { Fabrique.Dump("structure portail", result); } catch { }
            }
            GameObject bp = UnityEngine.Object.Instantiate(srcBp);
            bp.name = Name;
            bp.GetComponent<Brix.Game.Components.Blueprint>().BlueprintResult = resultKey;
            if (PortailArche.Construite) PortailArche.Construire(bp, true);   // même choix que l'objet (plan refait à chaque fabrique)
            else Restyle(bp);
            bp.AddComponent<PortailPlanVerif>();   // 0.1.1 : réparation des anciens plans + suivi de la construction
            ApparenceMagique.Releve("du portail (plan)", bp);
            SetCost(bp);
            Fabrique.Retag(bp, bpFactory.name);
            Factory.AssetKey bpKey = bpFactory.AddAsset<CloneTemplate>(bp);
            Fabrique.EnsurePool(bpKey);
            Fabrique.FixNetworkId(bp, bpKey);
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
                if (!Fabrique.DescSet(desc, pur, Math.Max(1, Plugin.PortalCrystals.Value))) { Plugin.Log.LogWarning("[Portail] coût : méthodes Set introuvables."); return; }
                if (Plugin.PortalStones.Value > 0) Fabrique.DescSet(desc, stone, Plugin.PortalStones.Value);
                Plugin.Log.LogInfo("[Portail] coût : " + before.Replace("\n", ", ") + " → " + rec.BaseCapacity.GetPrintableDescription().Replace("\n", ", "));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Portail] coût : " + (e.InnerException ?? e).Message); }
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
            foreach (Vector3 k in unit) uv.Add(Fabrique.MapUv(k));
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(frame, 0); mesh.SetTriangles(core, 1);
            mesh.RecalculateBounds();
            Fabrique.Tangents(mesh);
            target.sharedMesh = mesh;
            _meshes.Add(mesh); _units[mesh] = unit;
            Renderer r = target.GetComponent<Renderer>();
            if (r != null) r.sharedMaterials = new[] { Fabrique.Bois ?? r.sharedMaterial, CrystalMat() ?? r.sharedMaterial };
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
                foreach (Vector3 k in _units[m]) uv.Add(Fabrique.MapUv(k));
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
            var portailDe = new Dictionary<XYZ, PortailMarqueur>();
            foreach (PortailMarqueur m in Markers)
            {
                if (m == null || !m.isActiveAndEnabled) continue;
                XYZ cell = XYZ.FromVector3(m.transform.position + Vector3.up * 0.1f);
                XYZ entry; if (Entry(m.transform, cell, out entry)) { entries.Add(entry); portailDe[entry] = m; }
            }
            _portailDe = portailDe;
            var links = new Dictionary<XYZ, List<XYZ>>();
            if (entries.Count >= 2)
                foreach (XYZ a in entries)
                {
                    var l = new List<XYZ>();
                    foreach (XYZ b in entries) if (!(a == b)) l.Add(b);
                    links[a] = l;
                }
            int nbMarq = 0; foreach (PortailMarqueur m in Markers) if (m != null && m.isActiveAndEnabled) nbMarq++;
            bool compteChange = nbMarq != _derniersPortails || entries.Count != _dernieresEntrees;
            _derniersPortails = nbMarq; _dernieresEntrees = entries.Count;
            if (SameKeys(links, Links))
            {
                Links = links;
                // 0.1.1 : un ou plusieurs portails sans réseau (avant : rien dans le journal sous 2 entrées)
                if (compteChange && entries.Count < 2)
                    Plugin.Log.LogInfo("[Portail] réseau : " + nbMarq + " portail(s), " + entries.Count + " entrée(s) praticable(s) (il en faut 2 pour voyager" + (nbMarq > entries.Count ? " ; un portail sans case libre et praticable à côté de lui n'a pas d'entrée" : "") + ").");
                VerifierLiens();
                return;
            }
            var dirty = new HashSet<XYZ>(Links.Keys);
            foreach (XYZ k in links.Keys) dirty.Add(k);
            Links = links;
            LiensChemin.MarquerSale(dirty);
            Plugin.Log.LogInfo("[Portail] réseau : " + nbMarq + " portail(s), " + entries.Count + " entrée(s) praticable(s)" + (entries.Count >= 2 ? ", tous reliés." : " (il en faut 2 pour voyager)."));
        }

        static int _derniersPortails = -1, _dernieresEntrees = -1;
        static float _prochaineReparation;
        static int _reparations;

        // 0.1.1 : le jeu recrée les nœuds de chemin autour de toute case modifiée (TestPathfinding.RebuildLod0). Le lien
        // posé depuis un portail lointain garde alors l'ancien nœud, vidé : le portail ne menait plus nulle part après une
        // construction ou un minage près de l'autre portail. Toutes les entrées sont refaites d'un coup : dans une même
        // reconstruction, les nouveaux nœuds se relient entre eux (entrée par entrée, elles se périmeraient l'une l'autre).
        static void VerifierLiens()
        {
            if (Links.Count < 2 || Time.realtimeSinceStartup < _prochaineReparation) return;
            TestPathfinding tp = TestPathfinding.Instance;
            if (tp == null || !tp.Initialized || tp.terrainLod == null) return;
            TestTerrainLod lod = tp.terrainLod;
            string rompu = null;
            foreach (KeyValuePair<XYZ, List<XYZ>> kv in Links)
            {
                PathNode na = lod.GetPathNode(kv.Key);
                if (!(na is TerrainPathNode)) continue;
                foreach (XYZ b in kv.Value)
                {
                    PathNode nb = lod.GetPathNode(b);
                    if (!(nb is TerrainPathNode)) continue;
                    if (!Relie(lod, na, nb)) { rompu = kv.Key + " → " + b; break; }
                }
                if (rompu != null) break;
            }
            if (rompu == null) return;
            _prochaineReparation = Time.realtimeSinceStartup + 10f;
            _reparations++;
            LiensChemin.MarquerSale(new List<XYZ>(Links.Keys));
            if (_reparations <= 5 || _reparations % 50 == 0)
                Plugin.Log.LogInfo("[Portail] lien " + rompu + " périmé (terrain refait près d'un portail) : entrées des " + Links.Count + " portails refaites (" + _reparations + " fois depuis le début).");
        }

        // lien a → b présent au niveau le plus fin et à chaque niveau grossier (trajets longs), tant que a et b sont séparés
        static bool Relie(PathLod lod, PathNode a, PathNode b)
        {
            bool ok = false;
            foreach (PathBranch br in lod.GetSiblings(a)) if (br.Node == b) { ok = true; break; }
            if (!ok) return false;
            PathNode pa = a.ParentNode, pb = b.ParentNode;
            for (int i = 0; i < 12 && pa is PathLodNode && pb is PathLodNode && pa != pb; i++)
            {
                PathBranch[] s = ((PathLodNode)pa).Siblings;
                bool trouve = false;
                if (s != null) foreach (PathBranch br in s) if (br.Node == pb) { trouve = true; break; }
                if (!trouve) return false;
                pa = pa.ParentNode; pb = pb.ParentNode;
            }
            return true;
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
        // 0.1.0 (Magique) : liens et passage par le point d'extension commun du plugin IA (LiensChemin, partagé avec les
        // échelles du plugin Logistique). Ordre 10 : la téléportation est essayée avant le départ d'une montée d'échelle.
        internal sealed class Source : SourceLiens
        {
            public override int Ordre { get { return 10; } }
            public override bool Vide { get { return Links.Count == 0; } }
            public override void Branches(TerrainPathNode noeud, TestTerrainLod lod, XYZ at)
            {
                List<XYZ> dests;
                if (!Links.TryGetValue(at, out dests)) return;
                for (int i = 0; i < dests.Count; i++) LiensChemin.AjouterBranche(noeud, lod, dests[i], Weight);
            }
            public override bool Demarrer(Locomotion4 l) { return TryTeleport(l); }
            // 0.3.4 : longueur d'un passage dans le calcul de chemin (réglage PortailCoutTrajet, point d'extension de l'IA 0.43.2)
            public override int CoutTrajet { get { return Plugin.PortailCoutTrajet == null ? 3 : Plugin.PortailCoutTrajet.Value; } }
            // 0.2.0 : Bricktron en attente devant le voile (hôte) ; détection des sauts chez l'invité
            public override bool Occupe { get { return _attentes.Count > 0 || (Markers.Count >= 2 && EstInvite()); } }
            public override bool Poursuivre(Locomotion4 l)
            {
                if (_attentes.Count == 0)
                {
                    if (EstInvite()) DetecterClient(l);
                    return false;
                }
                return Maintenir(l);
            }
            // 0.2.0 : Bricktron tenu devant le voile : le dégagement des Bricktrons coincés de l'IA (Arrets) le laisse
            // tranquille (point d'extension de l'IA 0.41.2)
            public override bool Pilote(Locomotion4 l) { return _attentes.Count > 0 && _attentes.ContainsKey(l.GetInstanceID()); }
            // 0.1.1 : paires entrée → entrée reliée, pour que l'IA réunisse les régions des deux côtés (LiensRegions du plugin IA)
            public override void Paires(List<XYZ> de, List<XYZ> vers)
            {
                foreach (KeyValuePair<XYZ, List<XYZ>> kv in Links)
                    for (int i = 0; i < kv.Value.Count; i++) { de.Add(kv.Key); vers.Add(kv.Value[i]); }
            }
        }

        static int _trips;

        // 0.1.1 (retour joueur « ils ont du mal à passer tout seul au portail ») : détection du passage refaite.
        // Avant : téléportation seulement si le Bricktron était EXACTEMENT sur la case d'entrée et si Locomotion4.PositionNext
        // était l'entrée d'arrivée. Or PositionNext est le nœud APRÈS celui que le Bricktron vise (DestinationIterator.Peek,
        // CurrentIndex + 1) : dès que le jeu avance son chemin en entrant dans la case d'entrée, le nœud visé devient l'entrée
        // lointaine et PositionNext le nœud d'après, de l'autre côté → test faux, le Bricktron reste planté devant l'arche
        // (journal : 1 passage par le lien sur ~25 ordres, et presque aucun trajet autonome).
        // Maintenant, chez l'hôte, pour tout Bricktron (autonome ou ordonné, allié ou ennemi) à 3 cases au plus d'une entrée :
        //  1. « lien suivi par le jeu » : dans les nœuds de son chemin autour du nœud visé (de CurrentIndex - 2 à + 10), deux
        //     nœuds consécutifs forment un lien entrée A → entrée B ;
        //  2. « proximité + chemin vers l'autre côté » : un de ces nœuds est à 2 cases au plus d'une entrée B reliée à A, alors
        //     que le Bricktron en est loin (chemin grossier qui saute directement de l'autre côté).
        // Il est alors téléporté sur B et son chemin avance après B : le jeu reprend sa marche de l'autre côté. Recharge de
        // 3 s par Bricktron (pas d'aller-retour en boucle). Les échelles (plugin Logistique) ne sont pas concernées : seules
        // les entrées de portail (Links) déclenchent.
        static AccessTools.FieldRef<Locomotion4, DestinationIterator> _iter;
        static AccessTools.FieldRef<DestinationIterator, List<WalkNode>> _noeuds;
        static AccessTools.FieldRef<DestinationIterator, int> _indice;
        static bool _iterKo;
        static readonly Dictionary<int, float> _recharge = new Dictionary<int, float>();
        static readonly List<int> _rechargePurge = new List<int>();
        static float _rechargePurgeAt;
        const float Recharge = 3f;
        const int Fenetre = 10;   // nœuds lus après le nœud visé (le jeu en prépare toujours 10 d'avance)

        // compteurs du bilan (5 min) et des lignes détaillées
        static int _parLienJeu, _parProximite, _autoPassages, _ordrePassages, _lignesLien, _lignesProx;
        static int _bilanAuto, _bilanOrdre, _bilanReplis;
        static float _bilanAt;

        static bool Preparer()
        {
            if (_iter != null) return true;
            if (_iterKo) return false;
            try
            {
                _iter = AccessTools.FieldRefAccess<Locomotion4, DestinationIterator>("PathIterator");
                _noeuds = AccessTools.FieldRefAccess<DestinationIterator, List<WalkNode>>("Nodes");
                _indice = AccessTools.FieldRefAccess<DestinationIterator, int>("CurrentIndex");
                Plugin.Log.LogInfo("[Portail] passage : lecture du chemin des Bricktrons prête (Locomotion4.PathIterator).");
                return true;
            }
            catch (Exception e)
            {
                _iterKo = true; _iter = null;
                Plugin.Log.LogWarning("[Portail] passage : chemin des Bricktrons illisible (" + e.Message + "), téléportation seulement sur la case d'entrée exacte.");
                return false;
            }
        }

        static bool Pres(XYZ a, XYZ b, int horiz, int vert)
        {
            return Mathf.Abs(a.x - b.x) <= horiz && Mathf.Abs(a.z - b.z) <= horiz && Mathf.Abs(a.y - b.y) <= vert;
        }

        internal static bool TryTeleport(Locomotion4 l)
        {
            try
            {
                if (Links.Count < 2) return false;
                if (NetworkClient.active && !NetworkServer.active) return false;   // hôte seulement : la position est synchronisée
                Transform t = ((Component)(object)l).transform;
                if (!t.gameObject.activeInHierarchy) return false;   // 0.2.0 : Bricktron mort ou retiré (pas d'effet ni d'attente)
                XYZ occ = XYZ.FromVector3(t.position + Vector3.up * 0.1f);
                // tri rapide : rien à faire loin de toutes les entrées (cas de presque tous les Bricktrons, à chaque image)
                bool proche = false;
                foreach (KeyValuePair<XYZ, List<XYZ>> kv in Links) if (Pres(occ, kv.Key, 3, 2)) { proche = true; break; }
                if (!proche) return false;
                int id = l.GetInstanceID();
                float now = Time.time;
                float fin;
                if (_recharge.TryGetValue(id, out fin) && now < fin) return false;

                XYZ depuis = default(XYZ), vers = default(XYZ);
                int cause = 0, indiceB = -1;
                DestinationIterator it = null;
                List<WalkNode> noeuds = null;
                if (Preparer())
                {
                    it = _iter(l);
                    noeuds = it == null ? null : _noeuds(it);
                }
                if (noeuds != null && noeuds.Count > 0)
                {
                    int cur = _indice(it);
                    int deb = Mathf.Max(1, cur - 2), finI = Mathf.Min(noeuds.Count - 1, cur + Fenetre);
                    // 1. lien suivi par le jeu : deux nœuds consécutifs A → B
                    for (int i = deb; i <= finI && cause == 0; i++)
                    {
                        WalkNode na = noeuds[i - 1], nb = noeuds[i];
                        if (na == null || nb == null) continue;
                        XYZ a = na.Voxel;
                        List<XYZ> d;
                        if (!Links.TryGetValue(a, out d) || !Pres(occ, a, 3, 2)) continue;
                        XYZ b = nb.Voxel;
                        if (!d.Contains(b)) continue;
                        depuis = a; vers = b; indiceB = i; cause = 1;
                    }
                    // 2. proximité de A + chemin qui continue près d'une entrée B reliée (et loin du Bricktron)
                    if (cause == 0)
                        foreach (KeyValuePair<XYZ, List<XYZ>> kv in Links)
                        {
                            if (!Pres(occ, kv.Key, 3, 2)) continue;
                            List<XYZ> d = kv.Value;
                            for (int i = Mathf.Max(0, cur - 1); i <= finI && cause == 0; i++)
                            {
                                WalkNode n = noeuds[i];
                                if (n == null) continue;
                                XYZ v = n.Voxel;
                                if (Pres(occ, v, 6, 3)) continue;   // nœud proche du Bricktron : chemin à pied ordinaire
                                for (int j = 0; j < d.Count; j++)
                                    if (Pres(v, d[j], 2, 2)) { depuis = kv.Key; vers = d[j]; indiceB = i; cause = 2; break; }
                            }
                            if (cause != 0) break;
                        }
                }
                else
                {
                    // repli (chemin illisible) : ancienne règle, sur la case d'entrée exacte avec le nœud visé ou le suivant
                    List<XYZ> d;
                    if (Links.TryGetValue(occ, out d))
                    {
                        XYZ next = l.PositionNext, ent = l.PositionEntering;
                        if (d.Contains(ent)) { depuis = occ; vers = ent; cause = 1; }
                        else if (d.Contains(next)) { depuis = occ; vers = next; cause = 1; }
                    }
                }
                if (cause == 0) return false;

                // 0.2.0 : délai devant le voile (aspiration des lucioles), puis téléportation par Maintenir/Finir
                float delai = Delai();
                // lien suivi par le jeu : l'attente commence à 1 case de l'entrée (le chemin y mène), pas à 3 cases
                if (delai > 0f && cause == 1 && !Pres(occ, depuis, 1, 1)) return false;
                if (delai > 0f)
                {
                    Commencer(l, t, depuis, vers, it, noeuds, indiceB, cause, occ, null, delai);
                    return true;
                }
                Traverser(t, depuis, vers);
                _recharge[id] = now + Recharge;
                // le chemin reprend après B (sinon le jeu ferait revenir le Bricktron vers le nœud visé, de l'autre côté)
                if (it != null && indiceB >= 0 && noeuds != null)
                {
                    int suivant = indiceB + 1 < noeuds.Count ? indiceB + 1 : indiceB;
                    _indice(it) = suivant;
                }
                Compter(l, depuis, vers, cause, occ);
                return true;
            }
            catch { return false; }
        }

        static void Compter(Locomotion4 l, XYZ depuis, XYZ vers, int cause, XYZ occ)
        {
            Labor lab = ((Component)(object)l).GetComponent<Labor>();
            bool ordre = lab != null && PortailOrdre.OrdreDuJoueur(lab);
            if (ordre) _ordrePassages++; else _autoPassages++;
            if (cause == 1)
            {
                _parLienJeu++;
                if (_lignesLien < 15)
                {
                    _lignesLien++;
                    Plugin.Log.LogInfo("[Portail] passage (lien suivi par le jeu, " + _lignesLien + "/15) : " + ((Component)(object)l).name + " en " + occ +
                        " traverse " + depuis + " → " + vers + (ordre ? " (ordre du joueur)." : " (trajet autonome)."));
                }
            }
            else
            {
                _parProximite++;
                if (_lignesProx < 15)
                {
                    _lignesProx++;
                    Plugin.Log.LogInfo("[Portail] passage (proximité + chemin vers l'autre côté, " + _lignesProx + "/15) : " + ((Component)(object)l).name + " en " + occ +
                        " traverse " + depuis + " → " + vers + (ordre ? " (ordre du joueur)." : " (trajet autonome)."));
                }
            }
            if (!ordre) Autonome(l, depuis, vers);
        }

        // 0.1.1 : bilan toutes les 5 minutes (appelé par Tick) s'il s'est passé quelque chose ; purge des recharges
        static void Bilan()
        {
            float now = Time.realtimeSinceStartup;
            if (now >= _rechargePurgeAt)
            {
                _rechargePurgeAt = now + 60f;
                _rechargePurge.Clear();
                float t = Time.time;
                foreach (KeyValuePair<int, float> kv in _recharge) if (kv.Value < t) _rechargePurge.Add(kv.Key);
                for (int i = 0; i < _rechargePurge.Count; i++) _recharge.Remove(_rechargePurge[i]);
                PortailOrdre.PurgerSources();
            }
            if (now < _bilanAt) return;
            bool premier = _bilanAt <= 0f;
            _bilanAt = now + 300f;
            int replis = PortailOrdre.Replis;
            if (premier) { _bilanAuto = _autoPassages; _bilanOrdre = _ordrePassages; _bilanReplis = replis; return; }
            int a = _autoPassages - _bilanAuto, o = _ordrePassages - _bilanOrdre, r = replis - _bilanReplis;
            if (a == 0 && o == 0 && r == 0) return;
            Plugin.Log.LogInfo("[Portail] bilan 5 min : " + a + " traversée(s) autonome(s), " + o + " traversée(s) d'ordre, " + r +
                " repli(s) des ordres (depuis le début : " + _parLienJeu + " par le lien suivi par le jeu, " + _parProximite +
                " par proximité, " + _trips + " téléportation(s) en tout).");
            _bilanAuto = _autoPassages; _bilanOrdre = _ordrePassages; _bilanReplis = replis;
        }

        // 0.1.1 : diagnostic des passages décidés par l'IA (dernier ordre du Bricktron qui ne vient pas du joueur) :
        // 12 lignes détaillées, puis un bilan toutes les 5 minutes s'il y a eu de nouveaux passages
        static int _autoDiag, _autoTotal, _autoBilan;
        static float _autoBilanAt;
        static void Autonome(Locomotion4 l, XYZ depuis, XYZ vers)
        {
            try
            {
                Labor lab = ((Component)(object)l).GetComponent<Labor>();
                if (lab == null || PortailOrdre.OrdreDuJoueur(lab)) return;
                _autoTotal++;
                if (_autoDiag < 12)
                {
                    _autoDiag++;
                    Project p = lab.Project;
                    Plugin.Log.LogInfo("[Portail] trajet autonome (" + _autoDiag + "/12) : " + lab.name + " passe par le portail " + depuis + " → " + vers +
                        " pour sa tâche (" + (p == null ? "aucun projet" : p.name) + ").");
                }
                float now = Time.realtimeSinceStartup;
                if (now >= _autoBilanAt && _autoTotal != _autoBilan)
                {
                    if (_autoBilanAt > 0f) Plugin.Log.LogInfo("[Portail] trajets autonomes : " + _autoTotal + " passage(s) décidé(s) par l'IA depuis le début (" + (_autoTotal - _autoBilan) + " ces 5 dernières minutes).");
                    _autoBilan = _autoTotal;
                    _autoBilanAt = now + 300f;
                }
            }
            catch { }
        }

        // 0.1.1 : téléportation commune au passage automatique (TryTeleport) et à l'ordre « traverser » (PortailOrdre) :
        // position sur l'entrée d'arrivée (même hauteur des pieds dans la case), effets aux deux bouts, compteur.
        internal static void Traverser(Transform t, XYZ depuis, XYZ vers) { Teleporter(t, depuis, vers, true); }

        // 0.2.0 : effetDepart = faux après un délai (l'aspiration au départ a déjà été jouée par Commencer)
        static void Teleporter(Transform t, XYZ depuis, XYZ vers, bool effetDepart)
        {
            float feet = Mathf.Clamp(t.position.y - depuis.y, -0.1f, 0.9f);
            Vector3 from = t.position;
            t.position = vers.ToVector3() + Vector3.up * feet;
            // 0.1.1 : nuée de lucioles + son d'apparition, sinon bris de cristal comme avant (0.2.0 : les invités jouent
            // les mêmes effets de leur côté, DetecterClient)
            bool fait = false;
            if (Plugin.PortailEffetsPassage.Value)
            {
                PortailMarqueur pa, pb;
                _portailDe.TryGetValue(depuis, out pa); _portailDe.TryGetValue(vers, out pb);
                fait = effetDepart ? PortailArche.Passage(pa, from, pb, t.position) : PortailArche.Arrivee(pb, t.position);
            }
            if (!fait) { if (effetDepart) Effect(from); Effect(t.position); }
            _trips++;
            // relecture : recharge aussi pour la traversée commandée (PortailOrdre), sinon TryTeleport pourrait
            // renvoyer tout de suite le Bricktron à son point de départ après un repli forcé
            Locomotion4 loc = t.GetComponent<Locomotion4>();
            if (loc != null) _recharge[loc.GetInstanceID()] = Time.time + Recharge;
        }

        // ---------------------------------------------------------------- 0.2.0 : délai avant la téléportation (hôte)
        // Le Bricktron reste immobile devant le voile pendant PortailDelaiPassage secondes (aspiration des lucioles jouée
        // au début), puis il est téléporté. La position et l'orientation sont réécrites à chaque image dans le LateUpdate
        // des liens (LiensChemin, après la locomotion du jeu et les dégagements du plugin IA), comme l'échelle (Logistique).
        // Une attente par Bricktron : deux Bricktrons au même portail attendent chacun de leur côté.
        sealed class Attente
        {
            public Locomotion4 Loc;
            public Transform T;
            public string Nom;
            public XYZ Depuis, Vers, Occ;
            public Vector3 Pos;
            public Quaternion Rot;
            public float Fin;
            public PortailMarqueur Pa, Pb;
            public bool AvecPa, AvecPb, Chemin;
            public DestinationIterator It;
            public List<WalkNode> Noeuds;
            public int IndiceB, Cause;          // Cause : 1 lien suivi, 2 proximité, 0 = traversée commandée (PortailOrdre)
            public Action<bool> Suite;          // fin de l'attente : vrai = téléporté, faux = annulé
        }
        static readonly Dictionary<int, Attente> _attentes = new Dictionary<int, Attente>();
        static readonly List<int> _attentesPurge = new List<int>();   // tampon réutilisé
        static int _attentesFaites, _attentesAnnulees, _lignesAttente;

        internal static float Delai()
        {
            float d = Plugin.PortailDelaiPassage == null ? 0f : Plugin.PortailDelaiPassage.Value;
            return d < 0.05f ? 0f : Mathf.Min(d, 2f);
        }

        static bool _invite;
        static int _imageInvite = -1;
        // invité pur (ni hôte ni partie seule) : relu une fois par image
        static bool EstInvite()
        {
            int f = Time.frameCount;
            if (f != _imageInvite) { _imageInvite = f; _invite = NetworkClient.active && !NetworkServer.active; }
            return _invite;
        }

        // Traversée commandée (PortailOrdre) : vrai si le Bricktron est téléporté tout de suite (délai à 0), faux s'il
        // attend devant le voile ; « suite » est alors appelée à la fin (vrai = téléporté, faux = annulé).
        internal static bool Passer(Transform t, XYZ depuis, XYZ vers, Action<bool> suite)
        {
            float delai = Delai();
            Locomotion4 loc = t.GetComponent<Locomotion4>();
            if (delai <= 0f || loc == null) { Teleporter(t, depuis, vers, true); return true; }
            if (_attentes.ContainsKey(loc.GetInstanceID())) return false;
            Commencer(loc, t, depuis, vers, null, null, -1, 0, XYZ.FromVector3(t.position + Vector3.up * 0.1f), suite, delai);
            return false;
        }

        internal static bool EnAttente(Transform t)
        {
            if (_attentes.Count == 0 || t == null) return false;
            Locomotion4 loc = t.GetComponent<Locomotion4>();
            return loc != null && _attentes.ContainsKey(loc.GetInstanceID());
        }

        // nouvel ordre du joueur pendant l'attente (PortailOrdre, Labor.SendOrder)
        internal static void AnnulerAttente(Transform t, string raison)
        {
            if (_attentes.Count == 0 || t == null) return;
            Locomotion4 loc = t.GetComponent<Locomotion4>();
            if (loc == null) return;
            int id = loc.GetInstanceID();
            Attente a;
            if (_attentes.TryGetValue(id, out a)) Annuler(id, a, raison);
        }

        // Harmony (Plugin) : Bricktron tué pendant l'attente
        public static void DiePrefix(Locomotion4 __instance)
        {
            if (_attentes.Count == 0) return;
            try
            {
                int id = __instance.GetInstanceID();
                Attente a;
                if (_attentes.TryGetValue(id, out a)) Annuler(id, a, "Bricktron tué");
            }
            catch { }
        }

        static void Commencer(Locomotion4 l, Transform t, XYZ depuis, XYZ vers, DestinationIterator it, List<WalkNode> noeuds,
                              int indiceB, int cause, XYZ occ, Action<bool> suite, float delai)
        {
            int id = l.GetInstanceID();
            var a = new Attente { Loc = l, T = t, Nom = t.name, Depuis = depuis, Vers = vers, Occ = occ, Pos = t.position, Rot = t.rotation,
                                  Fin = Time.time + delai, It = it, Noeuds = noeuds, IndiceB = indiceB, Cause = cause, Suite = suite };
            _portailDe.TryGetValue(depuis, out a.Pa); _portailDe.TryGetValue(vers, out a.Pb);
            a.AvecPa = a.Pa != null; a.AvecPb = a.Pb != null;
            if (a.AvecPa)
            {
                Vector3 dir = a.Pa.transform.position - t.position; dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f) a.Rot = Quaternion.LookRotation(dir);   // tourné vers le voile
            }
            // ordre suivi (passage automatique) : le chemin doit encore passer par le lien pendant l'attente (Raison)
            a.Chemin = cause > 0 && noeuds != null && noeuds.Count > 0;
            _attentes[id] = a;
            _recharge[id] = a.Fin + Recharge;   // pas de nouveau départ pendant l'attente ni juste après
            t.rotation = a.Rot;
            bool fait = Plugin.PortailEffetsPassage.Value && PortailArche.Depart(a.Pa, t.position, delai);
            if (!fait) Effect(t.position);
            if (_lignesAttente < 10)
            {
                _lignesAttente++;
                Plugin.Log.LogInfo("[Portail] délai (" + _lignesAttente + "/10) : " + a.Nom + " attend " + delai.ToString("0.0#") + " s devant le portail " +
                    depuis + " avant de passer vers " + vers + (cause > 0 ? " (passage automatique)." : " (traversée commandée)."));
            }
        }

        // appelé par Source.Poursuivre pour chaque Bricktron tant qu'une attente existe ; vrai = Bricktron pris en charge
        static bool Maintenir(Locomotion4 l)
        {
            int id = l.GetInstanceID();
            Attente a;
            if (!_attentes.TryGetValue(id, out a)) return false;
            string raison = Raison(a);
            if (raison != null) { Annuler(id, a, raison); return false; }
            if (Time.time < a.Fin)
            {
                a.T.position = a.Pos;
                a.T.rotation = a.Rot;
                return true;
            }
            Finir(id, a);
            return true;
        }

        // raison d'annuler l'attente, ou null
        static string Raison(Attente a)
        {
            if (a.Loc == null || a.T == null) return "Bricktron disparu";
            if (!a.T.gameObject.activeInHierarchy) return "Bricktron retiré";
            if (a.AvecPa && (a.Pa == null || !Markers.Contains(a.Pa))) return "portail de départ détruit ou désactivé";
            if (a.AvecPb && (a.Pb == null || !Markers.Contains(a.Pb))) return "portail d'arrivée détruit ou désactivé";
            List<XYZ> d;
            if (!Links.TryGetValue(a.Depuis, out d) || !d.Contains(a.Vers)) return "lien du portail disparu";
            if (a.Chemin && _iter != null)
            {
                DestinationIterator it = _iter(a.Loc);
                List<WalkNode> n = it == null ? null : _noeuds(it);
                if (n == null || n.Count == 0) return "ordre annulé";
                if (!(ReferenceEquals(it, a.It) && ReferenceEquals(n, a.Noeuds)) && !LienDansFenetre(it, n, a.Vers)) return "ordre changé";
            }
            return null;
        }

        // 0.2.0 : chemin refait pendant l'attente (autre destination, ou même destination recalculée) : il passe encore par le
        // portail si un nœud de la fenêtre lue autour du nœud visé est à 2 cases au plus de l'entrée d'arrivée
        static bool LienDansFenetre(DestinationIterator it, List<WalkNode> n, XYZ vers)
        {
            int cur = _indice(it);
            int deb = Mathf.Max(0, cur - 3), fin = Mathf.Min(n.Count - 1, cur + Fenetre + 5);
            for (int i = deb; i <= fin; i++)
                if (n[i] != null && Pres(n[i].Voxel, vers, 2, 2)) return true;
            return false;
        }

        static void Finir(int id, Attente a)
        {
            _attentes.Remove(id);
            Teleporter(a.T, a.Depuis, a.Vers, false);
            _attentesFaites++;
            // le chemin reprend après B : même liste qu'au départ → indice relevé ; liste refaite (même destination) →
            // B cherché autour du nœud visé
            if (a.Chemin && _iter != null)
            {
                try
                {
                    DestinationIterator it = _iter(a.Loc);
                    List<WalkNode> n = it == null ? null : _noeuds(it);
                    if (n != null && n.Count > 0)
                    {
                        int suivant = -1;
                        if (ReferenceEquals(it, a.It) && ReferenceEquals(n, a.Noeuds) && a.IndiceB >= 0 && a.IndiceB < n.Count) suivant = a.IndiceB + 1;
                        else
                        {
                            int cur = _indice(it);
                            int deb = Mathf.Max(0, cur - 2), fin = Mathf.Min(n.Count - 1, cur + Fenetre + 5);
                            for (int i = deb; i <= fin; i++) if (n[i] != null && n[i].Voxel == a.Vers) { suivant = i + 1; break; }
                        }
                        if (suivant >= 0) _indice(it) = Mathf.Min(suivant, n.Count - 1);
                    }
                }
                catch { }
            }
            if (a.Cause > 0) Compter(a.Loc, a.Depuis, a.Vers, a.Cause, a.Occ);
            if (a.Suite != null) { try { a.Suite(true); } catch (Exception e) { Plugin.Log.LogWarning("[Portail] délai : suite du passage : " + e.Message); } }
        }

        static void Annuler(int id, Attente a, string raison)
        {
            _attentes.Remove(id);
            // recharge courte : nouvel essai possible si le nouveau chemin passe encore par le portail, mais pas à chaque image
            // (aspirations répétées, Bricktron figé tant que sa destination change)
            _recharge[id] = Time.time + 0.5f;
            _attentesAnnulees++;
            if (_attentesAnnulees <= 20 || _attentesAnnulees % 50 == 0)
                Plugin.Log.LogInfo("[Portail] délai : passage de " + a.Nom + " annulé (" + raison + ") devant le portail " + a.Depuis +
                    " (" + _attentesAnnulees + " annulation(s), " + _attentesFaites + " passage(s) après délai depuis le début).");
            if (a.Suite != null) { try { a.Suite(false); } catch (Exception e) { Plugin.Log.LogWarning("[Portail] délai : suite de l'annulation : " + e.Message); } }
        }

        // Tick : attentes de Bricktrons qui ne passent plus dans Poursuivre (détruits, partie rechargée) ; anciens suivis
        // des invités
        static float _vusPurgeAt;
        static void PurgerAttentes()
        {
            float now = Time.time;
            if (_attentes.Count > 0)
            {
                _attentesPurge.Clear();
                foreach (KeyValuePair<int, Attente> kv in _attentes)
                    if (kv.Value.Loc == null || now > kv.Value.Fin + 2f) _attentesPurge.Add(kv.Key);
                for (int i = 0; i < _attentesPurge.Count; i++)
                {
                    Attente a;
                    if (_attentes.TryGetValue(_attentesPurge[i], out a)) Annuler(_attentesPurge[i], a, a.Loc == null ? "Bricktron disparu" : "attente abandonnée");
                }
            }
            if (_vus.Count > 0 && Time.realtimeSinceStartup >= _vusPurgeAt)
            {
                _vusPurgeAt = Time.realtimeSinceStartup + 30f;
                _attentesPurge.Clear();
                foreach (KeyValuePair<int, Vu> kv in _vus) if (now - kv.Value.T > 5f || now < kv.Value.T) _attentesPurge.Add(kv.Key);
                for (int i = 0; i < _attentesPurge.Count; i++) _vus.Remove(_attentesPurge[i]);
            }
        }

        // ---------------------------------------------------------------- 0.2.0 : effets de passage chez les invités
        // Sans message réseau : chaque invité suit les Bricktrons proches d'un portail (5 blocs à l'horizontale, -1,5 à +2,5
        // en hauteur, le plus proche gagne). Un Bricktron vu près du portail A puis près d'un autre portail B, à 3 blocs au
        // moins et à plus de 10 blocs/s (un Bricktron marche à quelques blocs/s ; la position reçue de l'hôte peut être
        // lissée sur quelques images), en 1,5 s au plus, a traversé : lucioles et son aux deux portails (mêmes limites
        // que chez l'hôte). L'aspiration est jouée au moment du saut (l'invité ne voit pas l'attente commencer).
        struct Vu { public PortailMarqueur M; public float T; public Vector3 P; }
        static readonly Dictionary<int, Vu> _vus = new Dictionary<int, Vu>();
        static int _passagesVus;

        static void DetecterClient(Locomotion4 l)
        {
            if (Markers.Count < 2 || !Plugin.PortailEffetsPassage.Value) return;
            Vector3 p = ((Component)(object)l).transform.position;
            PortailMarqueur proche = null;
            float meilleur = 25f;   // 5 blocs au carré
            foreach (PortailMarqueur m in Markers)
            {
                if (m == null) continue;
                Vector3 q = m.transform.position;
                float dy = p.y - q.y;
                if (dy < -1.5f || dy > 2.5f) continue;
                float dx = p.x - q.x, dz = p.z - q.z, d2 = dx * dx + dz * dz;
                if (d2 < meilleur) { meilleur = d2; proche = m; }
            }
            int id = l.GetInstanceID();
            float now = Time.time;
            Vu v;
            bool connu = _vus.TryGetValue(id, out v);
            if (proche == null)
            {
                if (connu && now - v.T > 1.5f) _vus.Remove(id);
                return;
            }
            if (connu && v.M != null && v.M != proche)
            {
                float dt = now - v.T, dist = (p - v.P).magnitude;
                // |Δy| < dist / 2 : un Bricktron qui tombe d'un portail en hauteur près d'un autre n'est pas un passage
                if (dt <= 1.5f && dist >= 3f && dist >= dt * 10f && Mathf.Abs(p.y - v.P.y) < dist * 0.5f)
                {
                    PortailArche.Passage(v.M, v.P, proche, p);
                    _passagesVus++;
                    if (_passagesVus <= 10 || _passagesVus % 100 == 0)
                        Plugin.Log.LogInfo("[Portail] invité : passage vu (" + _passagesVus + ") : " + ((Component)(object)l).name + " saute de " +
                            dist.ToString("0.0") + " blocs en " + dt.ToString("0.00") + " s, effets joués aux deux portails.");
                }
            }
            v.M = proche; v.T = now; v.P = p;
            _vus[id] = v;
        }

        // 0.1.1 : entrée actuelle d'un portail (relevée par Scan toutes les 2 s ; aucune si pas de case libre à côté)
        internal static bool EntreeDe(PortailMarqueur m, out XYZ entree)
        {
            entree = default(XYZ);
            if (m == null) return false;
            foreach (KeyValuePair<XYZ, PortailMarqueur> kv in _portailDe)
                if (kv.Value == m) { entree = kv.Key; return true; }
            return false;
        }

        // 0.1.1 : vrai si la case est une entrée de portail (pour ne pas y garer un Bricktron)
        internal static bool EstEntree(XYZ c) { return _portailDe.ContainsKey(c); }

        // 0.1.1 : autres portails qui ont une entrée (destinations possibles depuis « a »)
        internal static void Destinations(PortailMarqueur a, List<PortailMarqueur> dans)
        {
            dans.Clear();
            foreach (KeyValuePair<XYZ, PortailMarqueur> kv in _portailDe)
                if (kv.Value != null && kv.Value != a && kv.Value.isActiveAndEnabled && !dans.Contains(kv.Value)) dans.Add(kv.Value);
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
        internal float ProchainSon, ProchainNuee;   // 0.1.1 : limites des effets de passage
        void OnEnable() { Portail.Markers.Add(this); }
        void OnDisable() { Portail.Markers.Remove(this); }
        void OnDestroy() { Portail.Markers.Remove(this); }
        void Update()
        {
            if (PortailArche.Construite || Time.realtimeSinceStartup < _next) return;   // arche de pierre : rien à rafraîchir
            _next = Time.realtimeSinceStartup + 2f;
            // matières (le bois des planches n'est connu qu'une fois une planche chargée)
            try
            {
                foreach (Renderer r in GetComponentsInChildren<Renderer>())
                {
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null || mf.sharedMesh.name != "CsrPortail") continue;
                    Material wood = Fabrique.Bois, cr = Portail.CrystalMat();
                    Material[] ms = r.sharedMaterials;
                    if (ms.Length == 2 && wood != null && cr != null && (ms[0] != wood || ms[1] != cr)) r.sharedMaterials = new[] { wood, cr };
                }
            }
            catch { }
        }
    }
    // 0.1.1 : posé sur chaque plan de portail (copié du modèle). À l'activation, répare un ancien masque de la case (0,2,0)
    // (obstacle | occupy sur un plan, voir PortailArche.AjouterCaseHaute) ; sert aussi de filtre aux patchs de suivi.
    public class PortailPlanVerif : MonoBehaviour
    {
        // liste des plans actifs, lue une fois par minute par PortailSuivi.Tick (pas de FindObjectsOfType)
        internal static readonly List<PortailPlanVerif> Actifs = new List<PortailPlanVerif>();
        void OnEnable()
        {
            bool repare = PortailArche.ReparerPlan(gameObject);
            if (!Actifs.Contains(this)) Actifs.Add(this);
            if (repare) StartCoroutine(VerifierRegistre());
        }
        void OnDisable() { Actifs.Remove(this); }

        // Une image après une réparation : le registre des volumes (VolumeRegistry, lu par BuildGoal et les trajets) voit-il
        // encore occupy | obstacle de ce plan sur la case haute ? Si oui (index fait à l'enregistrement, avant la
        // réparation), la réparation est refaite et le volume réenregistré. Une ligne de journal par plan réparé.
        System.Collections.IEnumerator VerifierRegistre()
        {
            yield return null;
            try
            {
                IVolume vol = GetComponent<IVolume>();
                if (vol == null) { Plugin.Log.LogInfo("[Portail] plan « " + name + " » réparé : pas de volume (IVolume) à vérifier dans le registre."); yield break; }
                if (!vol.Registered) { Plugin.Log.LogInfo("[Portail] plan « " + name + " » réparé : volume pas encore enregistré, il le sera avec le masque corrigé."); yield break; }
                XYZ haut = vol.Position + new XYZ(0, 2, 0);
                if (!DansRegistre(vol, haut)) { Plugin.Log.LogInfo("[Portail] plan « " + name + " » : registre des volumes vérifié, case " + haut + " sans occupy ni obstacle de ce plan."); yield break; }
                PortailArche.ReparerPlan(gameObject);
                vol.Unregister();
                vol.Register();
                Plugin.Log.LogInfo("[Portail] plan « " + name + " » : le registre des volumes gardait occupy | obstacle en " + haut + " ; réparation refaite et volume réenregistré" +
                                   (DansRegistre(vol, haut) ? ", mais la case reste occupée dans le registre (À SIGNALER)." : " : case libérée."));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Portail] vérification du registre des volumes : " + (e.InnerException ?? e).Message); }
        }

        static bool DansRegistre(IVolume vol, XYZ pos)
        {
            foreach (IVolume v in VolumeRegistry.VolumesWithPropertyAt(pos, VProperty.occupy)) if (ReferenceEquals(v, vol)) return true;
            foreach (IVolume v in VolumeRegistry.VolumesWithPropertyAt(pos, VProperty.obstacle)) if (ReferenceEquals(v, vol)) return true;
            return false;
        }
    }

    // 0.1.1 (retour en jeu : « les Bricktrons ne terminent pas les portails ») : suivi d'un plan de portail, du premier
    // matériau livré à l'objet construit. Blueprint.OnReceivedNewItem (récepteur modifié ; hôte : plein → MorphToObject)
    // et Blueprint.MorphToObject (Transactor.SpawnUNet du résultat). Filtre : composant PortailPlanVerif, sans chaîne.
    public static class PortailSuivi
    {
        // lignes « matériau reçu » plafonnées pour la partie (chaque livraison en écrit une)
        const int MaxLignesRecu = 50;
        static int _lignesRecu;
        public static void OnReceivedNewItemPostfix(Brix.Game.Components.Blueprint __instance)
        {
            try
            {
                if (_lignesRecu >= MaxLignesRecu || __instance == null || __instance.GetComponent<PortailPlanVerif>() == null) return;
                if (++_lignesRecu == MaxLignesRecu) Plugin.Log.LogInfo("[Portail] suivi des livraisons : " + MaxLignesRecu + " lignes écrites, les suivantes sont tues (le bilan par minute continue).");
                var rec = __instance.GetComponent<Brix.Game.Semantique.Recepteur>();
                if (rec == null) return;
                bool plein = rec.IsFull();
                Plugin.Log.LogInfo("[Portail] plan en " + Case(__instance.transform.position) + " : matériau reçu, contenu « " + Propre(rec.ContentString()) +
                                   " » sur « " + Propre(rec.BaseCapacity != null ? rec.BaseCapacity.GetPrintableDescription() : "?") + " »" +
                                   (plein ? " : COMPLET" + (UnityEngine.Networking.NetworkServer.active ? ", transformation en portail" : " (client : l'hôte transforme)") : "") + ".");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Portail] suivi du plan : " + e.Message); }
        }

        public static void MorphToObjectPostfix(Brix.Game.Components.Blueprint __instance, GameObject __result)
        {
            try
            {
                if (__instance == null || __instance.GetComponent<PortailPlanVerif>() == null) return;
                if (__result != null)
                    Plugin.Log.LogInfo("[Portail] plan en " + Case(__instance.transform.position) + " transformé en objet « " + __result.name + " » (" +
                                       (__result.GetComponent<PortailMarqueur>() != null ? "portail reconnu" : "SANS marqueur de portail") + ").");
                else
                    Plugin.Log.LogWarning("[Portail] plan en " + Case(__instance.transform.position) + " : transformation sans objet (Transactor.SpawnUNet a rendu null).");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Portail] suivi de la transformation : " + e.Message); }
        }

        // Journal du chantier (retour partie 2) : une fois par minute au plus, une ligne par plan de portail posé dont
        // l'état a changé : chantier, objectifs, ouvriers assignés, contenu reçu, ce qui manque encore.
        static float _prochainBilan;
        static readonly Dictionary<int, string> _derniers = new Dictionary<int, string>();
        static readonly List<int> _aPurger = new List<int>();   // tampon réutilisé : identifiants de plans disparus
        // relecture : essais de OnReceivedNewItem par plan complet non transformé (au plus RelancesMax, une par minute)
        static readonly Dictionary<int, int> _relances = new Dictionary<int, int>();
        const int RelancesMax = 6;
        internal static void Tick()
        {
            if (Time.realtimeSinceStartup < _prochainBilan) return;
            _prochainBilan = Time.realtimeSinceStartup + 60f;
            if (PortailPlanVerif.Actifs.Count == 0) { _derniers.Clear(); _relances.Clear(); return; }
            try
            {
                for (int i = PortailPlanVerif.Actifs.Count - 1; i >= 0; i--)
                {
                    PortailPlanVerif v = PortailPlanVerif.Actifs[i];
                    if (v == null) { PortailPlanVerif.Actifs.RemoveAt(i); continue; }
                    var bp = v.GetComponent<Brix.Game.Components.Blueprint>();
                    if (bp == null || !bp.isPlaced) continue;
                    var rec = v.GetComponent<Brix.Game.Semantique.Recepteur>();
                    // Retour partie 3 : un plan chargé déjà complet (coût faussé à 16 cristaux avant le correctif de
                    // Fabrique.DescSet, ou contenu livré avant la sauvegarde) ne reçoit plus rien, donc
                    // Blueprint.OnReceivedNewItem n'est jamais rappelé : l'hôte le relance pour le transformer en portail.
                    if (rec != null && UnityEngine.Networking.NetworkServer.active && !bp.IsAnti && !rec.IsEmpty() && rec.IsFull())
                    {
                        int pid = v.GetInstanceID(), essais;
                        _relances.TryGetValue(pid, out essais);
                        if (essais >= RelancesMax) continue;   // déjà signalé à la dernière relance
                        _relances[pid] = ++essais;
                        Plugin.Log.LogInfo("[Portail] plan en " + Case(v.transform.position) + " : complet (« " + Propre(rec.ContentString()) +
                                           " » sur « " + Propre(rec.BaseCapacity != null ? rec.BaseCapacity.GetPrintableDescription() : "?") + " ») sans avoir été transformé : transformation relancée (essai " +
                                           essais + "/" + RelancesMax + (essais == RelancesMax ? ", dernier essai" : "") + ").");
                        bp.OnReceivedNewItem();
                        continue;
                    }
                    Brix.Game.AI.Project pr = null;
                    try { pr = bp.Project; } catch { }
                    string chantier = pr == null ? "aucun chantier (plan non rattaché)"
                        : "chantier « " + pr.name + " » : " + pr.GoalCounts() + " objectif(s), " + pr.CrewCount() + " ouvrier(s) assigné(s)";
                    string etat = chantier + " ; reçu « " + Propre(rec != null ? rec.ContentString() : "?") + " », capacité restante (manque) « " +
                                  Propre(rec != null && rec.CurrentCapacity != null ? rec.CurrentCapacity.GetPrintableDescription() : "?") + " »";
                    int id = v.GetInstanceID();
                    string avant;
                    if (_derniers.TryGetValue(id, out avant) && avant == etat) continue;
                    _derniers[id] = etat;
                    Plugin.Log.LogInfo("[Portail] plan en " + Case(v.transform.position) + " : " + etat + ".");
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Portail] bilan des chantiers : " + e.Message); }
            // purge : plans transformés, détruits ou désactivés depuis le dernier bilan
            _aPurger.Clear();
            foreach (int id in _derniers.Keys)
            {
                bool actif = false;
                for (int i = 0; i < PortailPlanVerif.Actifs.Count && !actif; i++)
                    if (PortailPlanVerif.Actifs[i] != null && PortailPlanVerif.Actifs[i].GetInstanceID() == id) actif = true;
                if (!actif) _aPurger.Add(id);
            }
            for (int i = 0; i < _aPurger.Count; i++) _derniers.Remove(_aPurger[i]);
            if (_relances.Count > 0)
            {
                _aPurger.Clear();
                foreach (int id in _relances.Keys)
                {
                    bool actif = false;
                    for (int i = 0; i < PortailPlanVerif.Actifs.Count && !actif; i++)
                        if (PortailPlanVerif.Actifs[i] != null && PortailPlanVerif.Actifs[i].GetInstanceID() == id) actif = true;
                    if (!actif) _aPurger.Add(id);
                }
                for (int i = 0; i < _aPurger.Count; i++) _relances.Remove(_aPurger[i]);
            }
        }

        static string Case(Vector3 p) { return "(" + Mathf.FloorToInt(p.x) + ", " + Mathf.FloorToInt(p.y) + ", " + Mathf.FloorToInt(p.z) + ")"; }

        // noms internes lisibles dans le journal
        static string Propre(string s)
        {
            if (string.IsNullOrEmpty(s)) return "vide";
            return s.Replace("\n", ", ").Replace("\r", "").Replace("PurifiedBlueCrystal", "cristal purifié").Replace("StoneBlock", "bloc de pierre").TrimEnd(',', ' ');
        }
    }
}

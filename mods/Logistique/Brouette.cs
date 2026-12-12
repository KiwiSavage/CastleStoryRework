// Brouettes (v0.34, brouettes posables ; v0.37 : multijoueur, retour à l'abri, retrait avec l'abri).
//  - Structure « Abri à brouettes » (Blueprints.CsrAbriBrouettes, menu Structures, groupe du stockage) : copie de la
//    statue de chevalier, apparence : toit sur poteaux et établi. Coût : 4 planches + 2 fer.
//  - Chaque abri fait apparaître 3 brouettes à côté de lui. Une brouette est un vrai objet (copie de la palette :
//    contenant, contenu visible dedans, infobulle au survol), hors du stock de la colonie. Cycle d'usage : voir plus bas
//    (BestPostfix / TickBarrows) : l'ouvrier qui travaille loin du stockage va la chercher, la pousse jusqu'à son
//    travail, la pose, la remplit, la ramène pleine au stockage où il la vide, et repart avec.
//  - Icône dessinée dans le style du jeu (Icones « brouette »).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Brix.External.Factories;
using Brix.External.Factories.Templates;
using Brix.Game.AI;
using Brix.Game.Semantique;
using HarmonyLib;
using Brix.Lifecycle.Pooling;
using UnityEngine;
using UnityEngine.Networking;
using CastleStoryRework.AI;

namespace CastleStoryRework.Logistique
{
    public static class Brouette
    {
        public const string Name = "CsrAbriBrouettes";
        const int PerShed = 3;
        static Factory _createdIn;
        static float _next, _nextAssign;
        static int _fails;
        internal static readonly HashSet<AbriMarqueur> Sheds = new HashSet<AbriMarqueur>();


        // ---------------------------------------------------------------- boucle (appelée chaque image)
        internal static void Tick()
        {
            if (Time.realtimeSinceStartup >= _next && _fails < 5)
            {
                _next = Time.realtimeSinceStartup + 1f;
                Factory cur = Fabrique.FindFactory("Blueprints");
                if (cur != null && cur != _createdIn)
                    try { if (Create() && CreateBarrow() && CreateBarrowBp()) _createdIn = cur; }
                    catch (Exception e) { _fails++; Plugin.Log.LogError("[Brouette] création impossible : " + e); }
            }
            if (_barrowKey == null && Time.realtimeSinceStartup >= _nextAssign)
            {
                _nextAssign = Time.realtimeSinceStartup + 2f;
                try { CreateBarrow(); } catch (Exception e) { _nextAssign += 60f; Plugin.Log.LogError("[Brouette] objet brouette impossible : " + e); }
            }
            // v0.37 : brouettes gérées par l'hôte seul ; les autres joueurs reçoivent leur position (BrouetteNet)
            BrouetteNet.Tick();
            SelectionDiag();
            CleanGraphs();
            try { Deplacer.Tick(); } catch (Exception e) { if (_errs++ < 5) Plugin.Log.LogWarning("[Brouette] déplacement : " + e); }
            if (IsGuest) return;
            try { SpawnMissing(); RemoveOrphans(); TickBarrows(); SampleWalkers(); SpeedLog(); } catch (Exception e) { if (_errs++ < 5) Plugin.Log.LogWarning("[Brouette] suivi : " + e.Message); }
        }

        // ---------------------------------------------------------------- structure
        static bool Create()
        {
            Factory bpFactory = Fabrique.FindFactory("Blueprints");
            var srcBpKey = new Factory.AssetKey("Blueprints", "KnightStatue");
            if (bpFactory == null || !Factory.Exist(srcBpKey)) return false;
            foreach (Factory.AssetKey k in bpFactory.AssetKeys) if (k.Name == Name) return true;
            Fabrique.PreparerBois();   // 0.1.0 : bois commun, même avec les échelles désactivées
            GameObject srcBp = Factory.Peek(srcBpKey);
            var sb = srcBp.GetComponent<Brix.Game.Components.Blueprint>();
            Factory.AssetKey srcResultKey = sb.BlueprintResult;
            Factory resultFactory = Fabrique.FindFactory(srcResultKey.Factory);
            if (resultFactory == null || !Factory.Exist(srcResultKey)) return false;
            Factory.AssetKey resultKey = new Factory.AssetKey(srcResultKey.Factory, Name);
            if (!Factory.Exist(resultKey))
            {
                GameObject result = UnityEngine.Object.Instantiate(Factory.Peek(srcResultKey));
                result.name = Name;
                Restyle(result);   // v0.38.5 : plus d'Occupy (le volume de la statue n'est pas une case seule : 15 cases → 35, zone bloquée)
                result.AddComponent<AbriMarqueur>();
                Fabrique.Retag(result, resultFactory.name);
                resultKey = resultFactory.AddAsset<CloneTemplate>(result);
                Fabrique.EnsurePool(resultKey);
                Fabrique.FixNetworkId(result, resultKey);
                FactoryRegistrator.RegisterFactory(resultFactory);
            }
            GameObject bp = UnityEngine.Object.Instantiate(srcBp);
            bp.name = Name;
            bp.GetComponent<Brix.Game.Components.Blueprint>().BlueprintResult = resultKey;
            Restyle(bp);
            SetCost(bp);
            Fabrique.Retag(bp, bpFactory.name);
            Factory.AssetKey bpKey = bpFactory.AddAsset<CloneTemplate>(bp);
            Fabrique.EnsurePool(bpKey);
            Fabrique.FixNetworkId(bp, bpKey);
            FactoryRegistrator.RegisterFactory(bpFactory);
            Plugin.Log.LogInfo("[Brouette] structure créée : plan " + bpKey + " → " + resultKey + ".");
            return true;
        }

        // v0.37.2 : l'abri occupe aussi la rangée de derrière (mur du fond), sur toute sa largeur (sa case + 3 places) ;
        // mêmes propriétés de volume que sa propre case (statue : case du bas + case du haut)
        internal static string Occupy(GameObject go)
        {
            try
            {
                Type vdcT = AccessTools.TypeByName("Brix.Game.Components.Volumes.VolumeDataComponent");
                Component vdc = vdcT == null ? null : go.GetComponent(vdcT);
                if (vdc == null) return "pas de volume";
                var dict = AccessTools.Property(vdcT, "IndexedVolumetricProperties").GetValue(vdc, null) as IDictionary;
                MethodInfo add = AccessTools.Method(vdcT, "AddVPropertiesAt");
                if (dict == null || add == null) return "volume illisible";
                var own = new List<KeyValuePair<Brix.Engine.XYZ, object>>();
                foreach (DictionaryEntry e in dict) if (e.Key is Brix.Engine.XYZ) own.Add(new KeyValuePair<Brix.Engine.XYZ, object>((Brix.Engine.XYZ)e.Key, e.Value));
                var before = new System.Text.StringBuilder();
                foreach (var kv in own) before.Append(kv.Key.x).Append(',').Append(kv.Key.y).Append(',').Append(kv.Key.z).Append('=').Append(kv.Value).Append(' ');
                int minZ = int.MaxValue; foreach (var kv in own) minZ = Math.Min(minZ, kv.Key.z);
                if (own.Count == 0 || dict.Count > own.Count * 2) return "déjà fait";
                foreach (var kv in own)
                    for (int dx = 0; dx <= PerShed; dx++)
                    {
                        var k = new Brix.Engine.XYZ(kv.Key.x + dx, kv.Key.y, minZ - 1);
                        if (!dict.Contains(k)) add.Invoke(vdc, new object[] { k, kv.Value });
                    }
                string msg = "volume " + before + "→ " + dict.Count + " case(s)";
                Plugin.Log.LogInfo("[Brouette] abri « " + go.name + " » : " + msg + ".");
                return msg;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] volume de l'abri : " + (e.InnerException ?? e).Message); return "erreur"; }
        }

        static void SetCost(GameObject bp)
        {
            try
            {
                var rec = bp.GetComponent<Recepteur>();
                if (rec == null || rec.BaseCapacity == null) return;
                string before = rec.BaseCapacity.GetPrintableDescription();
                Type adj = AccessTools.TypeByName("Brix.Game.AI.Adjectif");
                object desc = rec.BaseCapacity;
                AccessTools.Method(desc.GetType(), "Clear").Invoke(desc, null);
                Fabrique.DescSet(desc, AccessTools.Field(adj, "plankBlock").GetValue(null), 4);
                Fabrique.DescSet(desc, AccessTools.Field(adj, "iron").GetValue(null), 2);
                Plugin.Log.LogInfo("[Brouette] coût : " + before.Replace("\n", ", ") + " → " + rec.BaseCapacity.GetPrintableDescription().Replace("\n", ", "));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] coût : " + (e.InnerException ?? e).Message); }
        }

        // apparence de l'abri : deux brouettes posées côte à côte
        static void Restyle(GameObject go)
        {
            MeshFilter target = null;
            foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) { target = mf; break; }
            if (target == null) return;
            Transform root = go.transform, mt = target.transform;
            Vector3 c = Vector3.zero; float y0 = -0.5f;
            BoxCollider bc = go.GetComponent<BoxCollider>();
            if (bc != null) { c = bc.center; y0 = bc.center.y - bc.size.y * 0.5f; }
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector3>(); var t = new List<int>();
            // v0.37.2 (retour du 6/12 : « les Bricktrons traversent l'abri ») : tout ce qui est solide (mur du fond, poteaux,
            // muret, établi) est dans des cases que l'abri OCCUPE (sa case + la rangée de derrière, voir Occupy) ; le devant
            // des trois places reste libre pour atteindre les brouettes, le toit est au-dessus des têtes (appentis en
            // porte-à-faux tenu par des jambes de force).
            Action<Vector3, Vector3> box = (lo, hi) => AddBox(v, n, u, t, Vector3.zero, Quaternion.identity, lo, hi);
            Action<Vector3, Vector3> beam = (A, B) => AddBox(v, n, u, t, A, Quaternion.LookRotation(B - A), new Vector3(-0.045f, -0.045f, 0f), new Vector3(0.045f, 0.045f, (B - A).magnitude));
            float x0 = c.x - 0.45f, x1 = c.x + BayX(PerShed - 1) + 0.45f, zb = c.z - 1.42f, zf = c.z + 0.95f, zo = c.z + 0.45f;
            const float hb = 2.1f, hf = 1.75f, p = 0.07f;
            // mur du fond en planches verticales (rangée de derrière, occupée)
            for (float x = x0; x < x1 - 0.01f; x += 0.3f) box(new Vector3(x + 0.01f, y0, zb), new Vector3(Mathf.Min(x + 0.29f, x1), y0 + hb, zb + 0.07f));
            // muret de gauche (case de l'abri et rangée de derrière seulement)
            for (int k = 0; k < 4; k++) box(new Vector3(x0, y0 + 0.05f + k * 0.28f, zb), new Vector3(x0 + 0.07f, y0 + 0.3f + k * 0.28f, zo));
            // poteaux contre le mur du fond + jambes de force vers l'avant du toit
            for (int i = -1; i < PerShed; i++)
            {
                float px = i < 0 ? x0 + 0.04f : (i == PerShed - 1 ? x1 - 0.06f : c.x + BayX(i) + 0.5f);
                box(new Vector3(px - p, y0, zb + 0.07f), new Vector3(px + p, y0 + hb, zb + 0.07f + 2 * p));
                beam(new Vector3(px, y0 + 1.25f, zb + 0.14f), new Vector3(px, y0 + hf - 0.1f, zf - 0.1f));
            }
            // poteau avant gauche (case de l'abri)
            box(new Vector3(x0, y0, zo - 2 * p), new Vector3(x0 + 2 * p, y0 + hf, zo));
            // toit en pente du fond vers l'avant, débordant, et sa rive avant
            const int steps = 6;
            for (int k = 0; k < steps; k++)
            {
                float za = zb - 0.15f + (zf + 0.1f - (zb - 0.15f)) * k / steps, zz = zb - 0.15f + (zf + 0.1f - (zb - 0.15f)) * (k + 1) / steps;
                float y = y0 + hb + 0.05f - (hb - hf + 0.05f) * (k + 0.5f) / steps;
                box(new Vector3(x0 - 0.12f, y, za), new Vector3(x1 + 0.12f, y + 0.09f, zz + 0.02f));
            }
            box(new Vector3(x0 - 0.12f, y0 + hf - 0.12f, zf - 0.08f), new Vector3(x1 + 0.12f, y0 + hf, zf + 0.04f));
            // case de l'abri : râtelier mural (outils suggérés) et établi
            box(new Vector3(c.x - 0.4f, y0 + 1.1f, zb + 0.07f), new Vector3(c.x + 0.4f, y0 + 1.18f, zb + 0.15f));
            box(new Vector3(c.x - 0.4f, y0 + 0.6f, zb + 0.07f), new Vector3(c.x + 0.4f, y0 + 0.68f, zb + 0.15f));
            for (int k = 0; k < 3; k++) box(new Vector3(c.x - 0.25f + k * 0.25f - 0.025f, y0 + 0.35f, zb + 0.12f), new Vector3(c.x - 0.25f + k * 0.25f + 0.025f, y0 + 1.4f, zb + 0.17f));
            box(new Vector3(c.x - 0.4f, y0 + 0.75f, zb + 0.2f), new Vector3(c.x + 0.4f, y0 + 0.82f, zb + 0.7f));
            foreach (float px in new[] { -0.33f, 0.33f }) box(new Vector3(c.x + px - 0.04f, y0, zb + 0.4f), new Vector3(c.x + px + 0.04f, y0 + 0.75f, zb + 0.48f));
            // travées : une cale de roue (plate) par place
            for (int i = 0; i < PerShed; i++) box(new Vector3(c.x + BayX(i) - 0.25f, y0, c.z + 0.9f), new Vector3(c.x + BayX(i) + 0.25f, y0 + 0.05f, c.z + 0.98f));
            for (int i = 0; i < v.Count; i++) { v[i] = mt.InverseTransformPoint(root.TransformPoint(v[i])); n[i] = mt.InverseTransformDirection(root.TransformDirection(n[i])).normalized; }
            Mesh m = Build("CsrAbriBrouettes", v, n, u, t);
            target.sharedMesh = m;
            Renderer r = target.GetComponent<Renderer>();
            if (r != null && Fabrique.Bois != null) r.sharedMaterial = Fabrique.Bois;
            foreach (Renderer o in go.GetComponentsInChildren<Renderer>(true))
            {
                if (o == r) continue;
                MeshFilter mf = o.GetComponent<MeshFilter>();
                if (mf != null) mf.sharedMesh = new Mesh();
            }
        }

        static readonly List<KeyValuePair<Mesh, List<Vector3>>> _meshes = new List<KeyValuePair<Mesh, List<Vector3>>>();
        static Mesh Build(string name, List<Vector3> v, List<Vector3> n, List<Vector3> unit, List<int> t)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetNormals(n);
            var uv = new List<Vector2>(); foreach (Vector3 k in unit) uv.Add(Fabrique.MapUv(k));
            m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            Fabrique.Tangents(m);
            _meshes.Add(new KeyValuePair<Mesh, List<Vector3>>(m, unit));
            return m;
        }

        internal static void RefreshUv()
        {
            foreach (var kv in _meshes)
            {
                if (kv.Key == null) continue;
                var uv = new List<Vector2>(); foreach (Vector3 k in kv.Value) uv.Add(Fabrique.MapUv(k));
                kv.Key.SetUVs(0, uv);
            }
        }

        // brouette : caisse évasée, deux brancards, roue à l'avant, deux pieds ; origine au sol, avant vers +z
        internal static void BarrowMesh(List<Vector3> v, List<Vector3> n, List<Vector3> u, List<int> t, Vector3 at, float yaw, float scale = 1f, bool wheel = true)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            Action<Vector3, Vector3> box = (a, b) => AddBox(v, n, u, t, at, q, a * scale, b * scale);
            // roue (épaisse, à l'avant) et son axe ; v0.35 : la roue de la brouette posable est un objet à part qui tourne
            if (wheel) WheelMesh(v, n, u, t, at + q * (WheelPivot * scale), q, scale);
            else box(new Vector3(-0.12f, 0.13f, 0.45f), new Vector3(0.12f, 0.17f, 0.49f));
            // caisse : fond, côtés, avant incliné (approché par des planches)
            box(new Vector3(-0.22f, 0.26f, -0.18f), new Vector3(0.22f, 0.30f, 0.36f));
            box(new Vector3(-0.26f, 0.30f, -0.22f), new Vector3(-0.22f, 0.52f, 0.36f));
            box(new Vector3(0.22f, 0.30f, -0.22f), new Vector3(0.26f, 0.52f, 0.36f));
            box(new Vector3(-0.22f, 0.30f, -0.22f), new Vector3(0.22f, 0.52f, -0.18f));
            box(new Vector3(-0.22f, 0.30f, 0.36f), new Vector3(0.22f, 0.48f, 0.42f));
            // brancards vers l'arrière, pieds
            box(new Vector3(-0.21f, 0.30f, -0.70f), new Vector3(-0.16f, 0.35f, 0.40f));
            box(new Vector3(0.16f, 0.30f, -0.70f), new Vector3(0.21f, 0.35f, 0.40f));
            box(new Vector3(-0.21f, 0.0f, -0.20f), new Vector3(-0.16f, 0.30f, -0.15f));
            box(new Vector3(0.16f, 0.0f, -0.20f), new Vector3(0.21f, 0.30f, -0.15f));
        }

        internal static readonly Vector3 WheelPivot = new Vector3(0f, 0.15f, 0.47f);
        internal const float WheelRadius = 0.13f;
        // roue presque ronde : trois jantes tournées de 30°, moyeu
        internal static void WheelMesh(List<Vector3> v, List<Vector3> n, List<Vector3> u, List<int> t, Vector3 at, Quaternion q, float scale)
        {
            for (int k = 0; k < 3; k++)
                AddBox(v, n, u, t, at, q * Quaternion.Euler(k * 30f, 0f, 0f), new Vector3(-0.04f, -WheelRadius, -0.07f) * scale, new Vector3(0.04f, WheelRadius, 0.07f) * scale);
            AddBox(v, n, u, t, at, q, new Vector3(-0.06f, -0.03f, -0.03f) * scale, new Vector3(0.06f, 0.03f, 0.03f) * scale);
        }

        static void AddBox(List<Vector3> v, List<Vector3> n, List<Vector3> u, List<int> t, Vector3 at, Quaternion q, Vector3 min, Vector3 max)
        {
            Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            Vector3 size = max - min;
            float len = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            foreach (Vector3 d in dirs)
            {
                Vector3 a = Mathf.Abs(d.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 b = Vector3.Cross(d, a);
                Vector3 ctr = (min + max) * 0.5f + Vector3.Scale(d, size * 0.5f);
                Vector3 ha = Vector3.Scale(a, size * 0.5f), hb = Vector3.Scale(b, size * 0.5f);
                Vector3[] qd = { ctr - ha - hb, ctr + ha - hb, ctr + ha + hb, ctr - ha + hb };
                int i0 = v.Count;
                for (int k = 0; k < 4; k++)
                {
                    v.Add(at + q * qd[k]); n.Add(q * d);
                    u.Add(new Vector3(k == 1 || k == 2 ? 1 : 0, k >= 2 ? 1 : 0, Mathf.Max(0.3f, len * 2f)));
                }
                if (Vector3.Dot(Vector3.Cross(qd[1] - qd[0], qd[2] - qd[0]), d) >= 0) { t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2); t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 3); }
                else { t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 1); t.Add(i0); t.Add(i0 + 3); t.Add(i0 + 2); }
            }
        }

        // place n° i de l'abri (décalage vers la droite depuis la case de l'objet)
        internal static float BayX(int i) { return 1.0f * (i + 1); }

        static Mesh _barrow;
        static Mesh BarrowAlone()
        {
            if (_barrow != null) return _barrow;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector3>(); var t = new List<int>();
            BarrowMesh(v, n, u, t, Vector3.zero, 0f, 1.5f);
            _barrow = Build("CsrBrouette", v, n, u, t);
            return _barrow;
        }

        // ================================================================ v0.34 : brouettes POSABLES
        // Chaque brouette est un vrai objet du jeu (copie de la palette : contenant, contenu visible, infobulle au survol),
        // mais hors du stock de la colonie (seul celui qui la pousse y range). Cycle :
        //  1. Un ouvrier qui rapporte une ressource loin de tout stockage (> 12 m) va la ranger dans une brouette libre
        //     (à l'abri ou laissée ailleurs) si elle n'est pas beaucoup plus loin : il la prend.
        //  2. Il la pousse en retournant au travail ; dès qu'il s'arrête pour travailler (ou ramasse la ressource
        //     suivante), il la pose à côté de lui.
        //  3. Ensuite il range ce qu'il récolte dans la brouette posée (trajets courts).
        //  4. Brouette pleine : à son prochain transport il la pousse jusqu'au stockage, la vide à côté (les ouvriers rangent
        //     le tas) et repart avec.
        //  5. Ouvrier parti ailleurs (2 min sans s'en servir) : la brouette reste posée, son contenu est vidé sur place s'il
        //     y en a, et elle redevient libre.
        public const string BarrowName = "CsrBrouette", WheelName = "CsrRoue", BucketName = "CsrCaisse";
        internal static readonly HashSet<BrouetteObjet> Barrows = new HashSet<BrouetteObjet>();
        static Factory.AssetKey _barrowKey;
        static MethodInfo _hasRoom, _dropAll;
        static float _nextSpawn;

        internal static void Init(Harmony h)
        {
            MethodInfo best = null;
            foreach (MethodInfo m in typeof(Labor).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (m.Name == "BestRecepteurToStore" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType != typeof(GameObject)) best = m;
            if (best == null) { Plugin.Log.LogWarning("[Brouette] Labor.BestRecepteurToStore introuvable : brouettes posables désactivées."); return; }
            h.Patch(best, postfix: new HarmonyMethod(typeof(Brouette).GetMethod("BestPostfix")));
            MethodInfo canRun = AccessTools.PropertyGetter(typeof(Locomotion4), "CanRun");
            if (canRun != null) h.Patch(canRun, postfix: new HarmonyMethod(typeof(Brouette).GetMethod("CanRunPostfix")));
            _locoLabor = AccessTools.Field(typeof(Locomotion4), "Labor");
            foreach (MethodInfo m in typeof(Recepteur).GetMethods())
            {
                var ps = m.GetParameters();
                if (m.Name == "HasRoomForSomeOf" && ps.Length == 1 && ps[0].ParameterType == typeof(GameObject)) _hasRoom = m;
                if (m.Name == "DropAll" && ps.Length == 0) _dropAll = m;
            }
            try
            {
                Type menuT = null;
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type[] types;
                    try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types; } catch { continue; }
                    foreach (Type t in types)
                        if (t != null && t.Name == "Menu" && t.GetMethod("TestSel", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) != null) { menuT = t; break; }
                    if (menuT != null) break;
                }
                MethodInfo test = null;
                if (menuT != null) foreach (MethodInfo m in menuT.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                        if (m.Name == "Test" && m.GetParameters().Length == 2) { test = m; break; }
                if (menuT == null) Plugin.Log.LogWarning("[Brouette] classe Menu (TestSel) introuvable.");
                if (test != null) h.Patch(test, postfix: new HarmonyMethod(typeof(Brouette).GetMethod("MenuTestPostfix")));
                Plugin.Log.LogInfo("[Brouette] diagnostic du menu en roue : " + (test != null ? "Menu.Test suivi" : "Menu.Test introuvable"));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] diagnostic du menu : " + e.Message); }
            Plugin.Log.LogInfo("Patch OK : brouettes posables (" + (_hasRoom != null ? "place" : "place ?") + ", " + (_dropAll != null ? "vidage" : "vidage ?") + ")");
        }

        static bool CreateBarrow()
        {
            Type od = AccessTools.TypeByName("Brix.External.Factories.ObjetsDynamiques") ?? AccessTools.TypeByName("ObjetsDynamiques");
            Factory.AssetKey src = null;
            try { src = od == null ? null : AccessTools.Field(od, "Palette").GetValue(null) as Factory.AssetKey; } catch { }
            if (src == null) src = new Factory.AssetKey("ObjetsDynamiques", "Palette");
            if (!Factory.Exist(src)) return false;
            Factory f = Fabrique.FindFactory(src.Factory);
            if (f == null) return false;
            var key = new Factory.AssetKey(src.Factory, BarrowName);
            if (Factory.Exist(key)) { _barrowKey = key; return true; }
            GameObject go = UnityEngine.Object.Instantiate(Factory.Peek(src));
            go.name = BarrowName;
            Fabrique.PreparerBois();
            RestyleBarrow(go);
            go.AddComponent<BrouetteObjet>();
            Fabrique.Retag(go, f.name);
            _barrowKey = f.AddAsset<CloneTemplate>(go);
            Fabrique.EnsurePool(_barrowKey);
            Fabrique.FixNetworkId(go, _barrowKey);
            FactoryRegistrator.RegisterFactory(f);
            Recepteur r = go.GetComponent<Recepteur>();
            Plugin.Log.LogInfo("[Brouette] objet brouette créé : " + _barrowKey + " (copie de " + src + ", capacité " +
                (r == null || r.BaseCapacity == null ? "?" : r.BaseCapacity.GetPrintableDescription().Replace("\n", ", ").Replace("Brix.Game.AI.", "")) + ").");
            return true;
        }

        // ---------------------------------------------------------------- v0.38 : brouette à construire
        // Demande du 6/12 : l'abri se construit avec les blocs du jeu, et l'on y pose des brouettes. La brouette devient une
        // structure du menu (plan « CsrBrouette », copie du plan de la palette : une case, traversable) : 3 planches et 1
        // rondin ; les ouvriers la construisent à l'endroit choisi, qui devient sa place (elle y est ramenée en passant).
        // L'ancien abri tout fait reste pour les parties existantes mais n'est plus dans le menu.
        static bool CreateBarrowBp()
        {
            if (_barrowKey == null) return false;
            Factory bpFactory = Fabrique.FindFactory("Blueprints");
            var srcBpKey = new Factory.AssetKey("Blueprints", "Pallet");
            if (bpFactory == null || !Factory.Exist(srcBpKey)) return false;
            foreach (Factory.AssetKey k in bpFactory.AssetKeys) if (k.Name == BarrowName) return true;
            GameObject bp = UnityEngine.Object.Instantiate(Factory.Peek(srcBpKey));
            bp.name = BarrowName;
            var blueprint = bp.GetComponent<Brix.Game.Components.Blueprint>();
            if (blueprint == null) { UnityEngine.Object.Destroy(bp); return false; }
            blueprint.BlueprintResult = _barrowKey;
            // fantôme du plan : la brouette entière (roue comprise)
            MeshFilter target = null;
            foreach (MeshFilter mf in bp.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) { target = mf; break; }
            if (target != null)
            {
                Transform root = bp.transform, mt = target.transform;
                Vector3 c = Vector3.zero; float y0 = 0f;
                BoxCollider bc = bp.GetComponent<BoxCollider>();
                if (bc != null) { c = bc.center; y0 = bc.center.y - bc.size.y * 0.5f; }
                var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector3>(); var t = new List<int>();
                BarrowMesh(v, n, u, t, new Vector3(c.x, y0, c.z), 0f, 1.5f, true);
                for (int i = 0; i < v.Count; i++) { v[i] = mt.InverseTransformPoint(root.TransformPoint(v[i])); n[i] = mt.InverseTransformDirection(root.TransformDirection(n[i])).normalized; }
                target.sharedMesh = Build(BarrowName + "Plan", v, n, u, t);
                foreach (Renderer o in bp.GetComponentsInChildren<Renderer>(true))
                {
                    MeshFilter mf = o.GetComponent<MeshFilter>();
                    if (mf != null && mf != target && mf.sharedMesh != null) mf.sharedMesh = new Mesh();
                }
            }
            try
            {
                var rec = bp.GetComponent<Recepteur>();
                if (rec != null && rec.BaseCapacity != null)
                {
                    string before = rec.BaseCapacity.GetPrintableDescription();
                    Type adj = AccessTools.TypeByName("Brix.Game.AI.Adjectif");
                    object desc = rec.BaseCapacity;
                    AccessTools.Method(desc.GetType(), "Clear").Invoke(desc, null);
                    Fabrique.DescSet(desc, AccessTools.Field(adj, "plankBlock").GetValue(null), 3);
                    Fabrique.DescSet(desc, AccessTools.Field(adj, "woodBlock").GetValue(null), 1);
                    Plugin.Log.LogInfo("[Brouette] coût de la brouette : " + before.Replace("\n", ", ") + " → " + rec.BaseCapacity.GetPrintableDescription().Replace("\n", ", "));
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] coût de la brouette : " + (e.InnerException ?? e).Message); }
            Fabrique.Retag(bp, bpFactory.name);
            Factory.AssetKey bpKey = bpFactory.AddAsset<CloneTemplate>(bp);
            Fabrique.EnsurePool(bpKey);
            Fabrique.FixNetworkId(bp, bpKey);
            FactoryRegistrator.RegisterFactory(bpFactory);
            Plugin.Log.LogInfo("[Brouette] brouette à construire : plan " + bpKey + " → " + _barrowKey + ".");
            return true;
        }

        internal static void RestyleBarrow(GameObject go)
        {
            MeshFilter target = null;
            foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) { target = mf; break; }
            if (target == null) return;
            Transform root = go.transform, mt = target.transform;
            Vector3 c = Vector3.zero; float y0 = 0f;
            BoxCollider bc = go.GetComponent<BoxCollider>();
            if (bc != null) { c = bc.center; y0 = bc.center.y - bc.size.y * 0.5f; }
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector3>(); var t = new List<int>();
            BarrowMesh(v, n, u, t, new Vector3(c.x, y0, c.z), 0f, 1.5f, false);
            for (int i = 0; i < v.Count; i++) { v[i] = mt.InverseTransformPoint(root.TransformPoint(v[i])); n[i] = mt.InverseTransformDirection(root.TransformDirection(n[i])).normalized; }
            target.sharedMesh = Build(BarrowName, v, n, u, t);
            // roue (objet enfant qui tourne quand on pousse) et caisse (où l'on voit ce que porte celui qui pousse)
            var wv = new List<Vector3>(); var wn = new List<Vector3>(); var wu = new List<Vector3>(); var wt = new List<int>();
            WheelMesh(wv, wn, wu, wt, Vector3.zero, Quaternion.identity, 1.5f);
            var wheel = new GameObject(WheelName);
            wheel.transform.SetParent(root, false);
            wheel.transform.localPosition = new Vector3(c.x, y0, c.z) + WheelPivot * 1.5f;
            wheel.AddComponent<MeshFilter>().sharedMesh = Build(WheelName, wv, wn, wu, wt);
            var wr = wheel.AddComponent<MeshRenderer>();
            if (Fabrique.Bois != null) wr.sharedMaterial = Fabrique.Bois;
            var bucket = new GameObject(BucketName);
            bucket.transform.SetParent(root, false);
            bucket.transform.localPosition = new Vector3(c.x, y0 + 0.46f, c.z + 0.1f);
            try { Recepteur rec = go.GetComponent<Recepteur>(); if (rec != null) Traverse.Create(rec).Property("AcceptMultipleResourceType").SetValue(true); } catch { }
            // v0.38.4 : la boîte de survol couvre toute la brouette (celle de la palette n'est qu'un plateau au ras du sol)
            if (bc != null && bc.size.y < 0.9f) { float bottom = bc.center.y - bc.size.y * 0.5f; bc.size = new Vector3(bc.size.x, 0.9f, bc.size.z); bc.center = new Vector3(bc.center.x, bottom + 0.45f, bc.center.z); }
            // v0.38.3 : menu contextuel propre (Info/Livre/PieMenu_Menus.txt, MENU BrouetteAnywhere)
            SetMenuTag(go);
            Renderer r = target.GetComponent<Renderer>();
            if (r != null && Fabrique.Bois != null) r.sharedMaterial = Fabrique.Bois;
            foreach (Renderer o in go.GetComponentsInChildren<Renderer>(true))
            {
                if (o == r || o == wr) continue;
                MeshFilter mf = o.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null && o.GetComponent<Recepteur>() == null) mf.sharedMesh = new Mesh();
            }
        }

        // brouettes manquantes : 3 par abri, posées à côté de l'abri
        static void SpawnMissing()
        {
            if (_barrowKey == null || Time.realtimeSinceStartup < _nextSpawn) return;
            _nextSpawn = Time.realtimeSinceStartup + 5f;
            Barrows.RemoveWhere(b => b == null);
            int wanted = 0; foreach (AbriMarqueur s in Sheds) if (s != null && s.isActiveAndEnabled) wanted += PerShed;
            if (Barrows.Count >= wanted) return;
            foreach (AbriMarqueur s in Sheds)
            {
                if (s == null || !s.isActiveAndEnabled) continue;
                int near = 0; foreach (BrouetteObjet b in Barrows) if (b.home == s) near++;
                for (int i = near; i < PerShed && Barrows.Count < wanted; i++)
                {
                    Transform st = s.transform;
                    Vector3 at = st.position + st.right * BayX(i);
                    GameObject g = ObjectPoolSingleton.Request_Unsafe(_barrowKey, at, st.rotation, true);
                    if (g == null) return;
                    try { NetworkServer.Spawn(g, _barrowKey.AssetId); } catch { }
                    var bo = g.GetComponent<BrouetteObjet>() ?? g.AddComponent<BrouetteObjet>();
                    bo.home = s;
                    CopyFaction(s.gameObject, g);
                    Place(g, at, st.rotation);
                    Barrows.Add(bo);
                    if (_logs++ < 8) Plugin.Log.LogInfo("[Brouette] brouette posée à côté de l'abri (" + Barrows.Count + "/" + wanted + ").");
                }
            }
        }

        // étiquette de menu « Brouette » sur tous les UISelectable de l'objet (modèle et brouettes en jeu)
        static Type _selT; static FieldInfo _tagF;
        internal static string SetMenuTag(GameObject go)
        {
            try
            {
                if (_selT == null) { _selT = AccessTools.TypeByName("Brix.UI.GameSelector.UISelectable"); _tagF = _selT == null ? null : AccessTools.Field(_selT, "PieMenuTag"); }
                if (_selT == null || _tagF == null) return "UISelectable introuvable";
                var sb = new System.Text.StringBuilder();
                foreach (Component us in go.GetComponentsInChildren(_selT, true))
                {
                    string before = _tagF.GetValue(us) as string;
                    if (before != "Brouette") _tagF.SetValue(us, "Brouette");
                    sb.Append(us.name).Append(" : « ").Append(before).Append(" » ");
                }
                return sb.Length == 0 ? "aucun UISelectable" : sb.ToString();
            }
            catch (Exception e) { return "erreur " + e.Message; }
        }

        // v0.38.12 : chaque test du menu en roue qui concerne la brouette ou la palette (Sel / Hover / If), 60 premiers
        static int _menuLogs;
        public static void MenuTestPostfix(object __0, object __1, bool __result)
        {
            if (_menuLogs >= 60) return;
            string kind = __0 as string, arg = __1 as string;
            if (arg == null || !(arg.Contains("Brouette") || arg.Contains("Palette") || arg.Contains("ActorIsMine") || arg.Contains("Stockpile"))) return;
            _menuLogs++;
            Plugin.Log.LogInfo("[Brouette] menu en roue : " + kind + ": " + arg + " → " + (__result ? "oui" : "non"));
        }

        // v0.38.8 : ce que le menu en roue voit de la brouette, comparé à une palette (Oracle.TrouverTag, composants PieMenuable)
        static int _tagDiag;
        static void TagDiag(GameObject go)
        {
            try
            {
                Type oracle = AccessTools.TypeByName("Brix.Input.Oracle"), pm = AccessTools.TypeByName("Brix.Legacy.PieMenuable");
                MethodInfo find = null;
                if (oracle != null) foreach (MethodInfo m in oracle.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                        if (m.Name == "TrouverTag" && m.GetParameters().Length == 2) { find = m; break; }
                Func<GameObject, string> describe = g =>
                {
                    var sb = new System.Text.StringBuilder();
                    if (pm != null) foreach (Component c in g.GetComponentsInChildren(pm, true))
                        {
                            object tag = null; try { tag = Traverse.Create(c).Field("PieMenuTag").GetValue(); } catch { }
                            sb.Append(c.GetType().Name).Append(tag != null ? "(« " + tag + " »)" : "").Append(' ');
                        }
                    foreach (string t in new[] { "Brouette", "Palette", "Selectionnable" })
                    {
                        object r = null; try { r = find == null ? "?" : find.Invoke(null, new object[] { g, t }); } catch (Exception e) { r = "erreur " + (e.InnerException ?? e).Message; }
                        sb.Append("| ").Append(t).Append(" → ").Append(r == null ? "non" : "oui").Append(' ');
                    }
                    return sb.ToString();
                };
                Plugin.Log.LogInfo("[Brouette] menu en roue, brouette : " + describe(go));
                Type rdT = AccessTools.TypeByName("Brix.Game.Storage.RecepteurDisplay");
                if (rdT != null)
                    foreach (Component d in UnityEngine.Object.FindObjectsOfType(rdT))
                        if (d != null && d.GetComponentInParent<BrouetteObjet>() == null) { Plugin.Log.LogInfo("[Brouette] menu en roue, palette « " + d.name + " » : " + describe(d.gameObject)); break; }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] diagnostic du menu : " + e.Message); }
        }

        // diagnostic : brouette sélectionnée (une fois par brouette)
        static FieldInfo _projectsF, _curSelF, _curHovF; static object _lastSel, _lastHov; static bool _diagInit; static int _selLogs;
        static void SelectionDiag()
        {
            try
            {
                if (!_diagInit)
                {
                    _diagInit = true;
                    Type obs = AccessTools.TypeByName("UIGameObserver");
                    _projectsF = obs == null ? null : AccessTools.Field(obs, "projects");
                    Plugin.Log.LogInfo("[Brouette] diagnostic de sélection : " + (obs == null ? "UIGameObserver introuvable" : _projectsF == null ? "champ projects introuvable" : "prêt"));
                }
                object projects = _projectsF == null ? null : _projectsF.GetValue(null);
                if (projects == null) return;
                if (_curSelF == null) { _curSelF = AccessTools.Field(projects.GetType(), "CurrentSelected"); _curHovF = AccessTools.Field(projects.GetType(), "CurrentHovered"); }
                object cur = _curSelF == null ? null : _curSelF.GetValue(projects);
                object hov = _curHovF == null ? null : _curHovF.GetValue(projects);
                if (_selLogs < 30 && !ReferenceEquals(hov, _lastHov))
                {
                    _lastHov = hov;
                    var hc = hov as Component;
                    if (hc != null && (hc.GetComponent<BrouetteObjet>() != null || hc.GetComponentInParent<BrouetteObjet>() != null)) { _selLogs++; Plugin.Log.LogInfo("[Brouette] survol d'une brouette : " + hc.GetType().Name + " « " + hc.name + " »."); }
                }
                if (ReferenceEquals(cur, _lastSel)) return;
                _lastSel = cur;
                var c = cur as Component;
                if (_selLogs++ < 30) Plugin.Log.LogInfo("[Brouette] sélection : " + (cur == null ? "rien" : cur.GetType().Name + " « " + (c != null ? c.name : cur.ToString()) + " »"));
                if (c == null) return;
                BrouetteObjet b = c.GetComponent<BrouetteObjet>() ?? c.GetComponentInParent<BrouetteObjet>();
                if (b == null) return;
                MethodInfo check = AccessTools.Method(cur.GetType(), "CheckTag", new[] { typeof(string) });
                object okB = check == null ? "?" : check.Invoke(cur, new object[] { "Brouette" });
                object okP = check == null ? "?" : check.Invoke(cur, new object[] { "Palette" });
                Plugin.Log.LogInfo("[Brouette] brouette sélectionnée : étiquette(s) " + SetMenuTag(b.gameObject) + "; CheckTag(Brouette) = " + okB + ", CheckTag(Palette) = " + okP +
                                   ", colonie : " + (HasFaction(b.gameObject) ? "oui" : "NON") + ".");
            }
            catch (Exception e) { if (_errs++ < 5) Plugin.Log.LogWarning("[Brouette] sélection : " + e.Message); }
        }

        // v0.38.3 : la brouette appartient à la colonie (sinon le menu « Condition_ActorIsMine » ne s'ouvre pas)
        static Type _affT;
        internal static bool HasFaction(GameObject go)
        {
            try
            {
                if (_affT == null) _affT = AccessTools.TypeByName("Brix.Game.Components.AffiliationComponent");
                Component a = _affT == null ? null : go.GetComponent(_affT);
                return a != null && Traverse.Create(a).Property("faction").GetValue() != null;
            }
            catch { return true; }
        }
        static void CopyFaction(GameObject from, GameObject to)
        {
            try
            {
                if (_affT == null) _affT = AccessTools.TypeByName("Brix.Game.Components.AffiliationComponent");
                if (_affT == null || from == null || to == null) return;
                Component a = from.GetComponent(_affT), b = to.GetComponent(_affT);
                if (a == null || b == null) return;
                object fac = Traverse.Create(a).Property("faction").GetValue();
                if (fac != null) Traverse.Create(b).Property("faction").SetValue(fac);
            }
            catch (Exception e) { if (_errs++ < 5) Plugin.Log.LogWarning("[Brouette] colonie : " + e.Message); }
        }

        static MethodInfo _fromV3; static Type _bvt; static bool _bvtLooked;
        internal static void Place(GameObject g, Vector3 at, Quaternion rot)
        {
            g.transform.position = at; g.transform.rotation = rot;
            try
            {
                if (!_bvtLooked)
                {
                    _bvtLooked = true;
                    _bvt = AccessTools.TypeByName("Brix.Engine.BaseVoxelTransform") ?? AccessTools.TypeByName("BaseVoxelTransform");
                    Type xyz = AccessTools.TypeByName("Brix.Engine.XYZ");
                    if (xyz != null) _fromV3 = AccessTools.Method(xyz, "FromVector3", new[] { typeof(Vector3) });
                }
                if (_bvt == null || _fromV3 == null) return;
                Component c = g.GetComponent(_bvt);
                if (c != null) Traverse.Create(c).Property("position").SetValue(_fromV3.Invoke(null, new object[] { at }));
            }
            catch { }
        }

        static Recepteur Rec(BrouetteObjet b) { return b == null ? null : b.GetComponent<Recepteur>(); }
        static bool HasRoom(BrouetteObjet b, Labor l)
        {
            Recepteur r = Rec(b);
            if (r == null) return false;
            try { if (_hasRoom != null) return (bool)_hasRoom.Invoke(r, new object[] { l.gameObject }); } catch { }
            return !r.IsFull();
        }
        static bool IsFull(BrouetteObjet b) { Recepteur r = Rec(b); return r == null || r.IsFull(); }
        static int Count(BrouetteObjet b) { Recepteur r = Rec(b); int n = 0; if (r != null) foreach (var d in r.StoredItems) n++; return n; }

        internal static bool IsPushing(Labor l)
        {
            if (l == null || Barrows.Count == 0) return false;
            foreach (BrouetteObjet b in Barrows)
                if (b != null && b.owner == l && (b.state == BrouetteObjet.Etat.Poussee || b.state == BrouetteObjet.Etat.Retour || b.state == BrouetteObjet.Etat.Rapatrie || b.state == BrouetteObjet.Etat.Deplace)) return true;
            return false;
        }

        static BrouetteObjet OwnedBy(Labor l) { foreach (BrouetteObjet b in Barrows) if (b != null && b.owner == l) return b; return null; }

        // ---------------------------------------------------------------- où ranger : la brouette quand c'est utile
        public static void BestPostfix(Labor __instance, ref GameObject __result)
        {
            try
            {
                Labor l = __instance;
                if (l == null || l.Profession == null || !l.Profession.IsWorker() || !Carrying(l)) return;
                BrouetteObjet b = OwnedBy(l);
                float now = Time.realtimeSinceStartup;
                if (__result != null && !_foreignLogged && __result.GetComponent<BrouetteObjet>() != null && __result.GetComponent<BrouetteObjet>().owner != l)
                { _foreignLogged = true; Plugin.Log.LogWarning("[Brouette] le jeu propose une brouette comme stockage général à " + l.name + " (à corriger)."); }
                Vector3 p = l.transform.position;
                if (b != null)
                {
                    // il la ramenait à l'abri en passant mais il a du travail : il la laisse là
                    if (b.state == BrouetteObjet.Etat.Rapatrie) { Park(b); b.owner = null; b.state = BrouetteObjet.Etat.Libre; b.lastUse = now; return; }
                    if (b.state == BrouetteObjet.Etat.Poussee) Park(b);           // il ramasse la ressource suivante : il pose la brouette
                    if (b.state == BrouetteObjet.Etat.Cherche && HasRoom(b, l)) { __result = b.gameObject; return; }
                    if (b.state == BrouetteObjet.Etat.Posee)
                    {
                        if (b.pendingSince > 0f && now - b.pendingSince > 45f) { Free(b, "rangement impossible (chemin ?)"); return; }
                        if (!b.unload && !IsFull(b) && HasRoom(b, l) && Vector3.Distance(p, b.transform.position) < 30f)
                        { b.lastUse = now; if (b.pendingSince <= 0f) b.pendingSince = now; __result = b.gameObject; return; }
                        // v0.36.8 (journal du 6/12 : « ramène sa brouette pleine (2 objets) ») : pas de place pour CETTE ressource
                        // ne veut pas dire pleine ; il ne la ramène que si elle l'est vraiment (ou bien chargée), sinon il range
                        // ailleurs comme d'habitude et la brouette l'attend
                        if (__result != null && (IsFull(b) || Count(b) >= 12 || b.unload))
                        {   // pleine : il la pousse jusqu'au stockage
                            b.state = BrouetteObjet.Etat.Retour; b.target = __result.transform.position; b.lastUse = Time.realtimeSinceStartup;
                            Speed(l, true);
                            if (_logs++ < 30) Plugin.Log.LogInfo("[Brouette] " + l.name + " ramène sa brouette pleine (" + Count(b) + " objets) au stockage.");
                        }
                    }
                    return;
                }
                if (__result == null) return;
                float d = Vector3.Distance(p, __result.transform.position);
                if (d < 12f) return;
                // v0.38.5 (journal du 6/12 : « jamais venu la chercher » à 1–2 m) : la brouette sert à rapporter des
                // récoltes ; un ouvrier qui porte des matériaux de construction (planches, blocs) part bâtir, pas ranger
                if (!CarriesRawOnly(l)) return;
                BrouetteObjet best = null; float bd = d + 8f;
                foreach (BrouetteObjet f in Barrows)
                {
                    if (f == null || f.owner != null || f.state != BrouetteObjet.Etat.Libre || !HasRoom(f, l)) continue;
                    float fd = Vector3.Distance(p, f.transform.position);
                    if (fd < bd) { bd = fd; best = f; }
                }
                if (best == null) return;
                best.fetchDist = 0f;
                best.owner = l; best.state = BrouetteObjet.Etat.Cherche; best.lastUse = now; best.startCount = Count(best);
                __result = best.gameObject;
                if (_logs++ < 30) Plugin.Log.LogInfo("[Brouette] " + l.name + " va chercher une brouette à " + bd.ToString("0") + " m (stockage à " + d.ToString("0") + " m).");
            }
            catch (Exception e) { if (_errs++ < 5) Plugin.Log.LogWarning("[Brouette] choix du rangement : " + e.Message); }
        }
        static int _errs;
        static bool _foreignLogged;
        static int _heldLogs;

        // v0.36.2 (retour du 6/12) : avec une brouette on marche, on ne court pas (le jeu choisit la course quand CanRun)
        static FieldInfo _locoLabor;
        public static void CanRunPostfix(Locomotion4 __instance, ref bool __result)
        {
            if (!__result || _locoLabor == null || Barrows.Count == 0) return;
            try
            {
                Labor l = _locoLabor.GetValue(__instance) as Labor;
                if (l == null) return;
                foreach (BrouetteObjet b in Barrows)
                    if (b != null && b.owner == l && (b.state == BrouetteObjet.Etat.Poussee || b.state == BrouetteObjet.Etat.Retour || b.state == BrouetteObjet.Etat.Rapatrie || b.state == BrouetteObjet.Etat.Deplace)) { __result = false; return; }
            }
            catch { }
        }

        static void Park(BrouetteObjet b)
        {
            Labor l = b.owner;
            ShowHeld(b, false);
            if (l == null) return;
            Transform t = l.transform;
            Vector3 at = t.position + t.right * 0.9f + t.forward * 0.3f;
            at.y = t.position.y;
            Place(b.gameObject, at, Quaternion.LookRotation(-t.right, Vector3.up));
            b.state = BrouetteObjet.Etat.Posee; b.lastUse = Time.realtimeSinceStartup; b.pendingSince = 0f; b.hasFlat = false; b.trail.Clear();
            Rolling(b, false, true);
            Sound(b.gameObject, "Bricktron_Drop");
            PlayAnim(b, l, DumpKeys, "pose");
            Speed(l, false);
            if (_logs++ < 30) Plugin.Log.LogInfo("[Brouette] " + l.name + " pose sa brouette près de son travail.");
        }

        static void Free(BrouetteObjet b, string why)
        {
            if (b.owner != null) Speed(b.owner, false);
            if (b.state == BrouetteObjet.Etat.Poussee || b.state == BrouetteObjet.Etat.Retour || b.state == BrouetteObjet.Etat.Rapatrie || b.state == BrouetteObjet.Etat.Deplace) Park(b);
            ShowHeld(b, false); StopAnim(b); Rolling(b, false, true);
            // v0.38.9 : on ne renverse plus le contenu sur place : un ouvrier viendra la vider au stockage (Unload)
            b.unload = false; b.lastUse = Time.realtimeSinceStartup;
            if (_logs++ < 30) Plugin.Log.LogInfo("[Brouette] brouette de " + (b.owner == null ? "?" : b.owner.name) + " libérée : " + why + ".");
            if (b.moveProject != null || b.state == BrouetteObjet.Etat.VaChercher || b.state == BrouetteObjet.Etat.Deplace) Deplacer.Restore(b);
            b.owner = null; b.state = BrouetteObjet.Etat.Libre;
        }

        // invité d'une partie à plusieurs (l'hôte pilote les brouettes) ; en solo, ni serveur ni client actif ne compte
        internal static bool IsGuest { get { return NetworkClient.active && !NetworkServer.active; } }

        // ---------------------------------------------------------------- v0.37 : retour à l'abri
        // Une brouette libre et vide, laissée loin de son abri depuis plus d'1 min, est ramenée par un ouvrier qui passe à
        // côté (moins de 2,5 m), les mains vides, en marchant vers l'abri : il la pousse et la range à une place libre.
        static void TryReturn(BrouetteObjet b, float now)
        {
            Vector3 bay; Quaternion rot;
            AbriMarqueur s = null;
            if (b.home == null && b.hasHomePos) { bay = b.homePos; rot = b.homeRot; }   // brouette construite : sa place
            else
            {
                s = b.home != null && b.home.isActiveAndEnabled ? b.home : NearestShed(b.transform.position);
                if (s == null) return;
                if (!FreeBay(s, b, out bay, out rot)) return;
            }
            Vector3 bp = b.transform.position;
            if (Vector3.Distance(bp, bay) < 4f) return;
            Vector3 toShed = bay - bp; toShed.y = 0f; toShed.Normalize();
            foreach (Labor w in _workers)
            {
                if (w == null || w.Profession == null || !w.Profession.IsWorker() || OwnedBy(w) != null || Carrying(w)) continue;
                Vector3 wp = w.transform.position, q;
                if (Vector3.Distance(wp, bp) > 2.5f || !_walkPrev.TryGetValue(w, out q)) continue;
                Vector3 v = wp - q; v.y = 0f;
                if (v.sqrMagnitude < 0.0001f || Vector3.Dot(v.normalized, toShed) < 0.6f || CurrentAction(w) != null) continue;
                b.owner = w; if (s != null) b.home = s; b.state = BrouetteObjet.Etat.Rapatrie; b.target = bay; b.targetRot = rot;
                Speed(w, true);
                b.lastUse = now; b.still = 0f; b.lastPos = wp; b.hasPrev = false;
                PlayAnim(b, w, TakeKeys, "prise");
                Sound(b.gameObject, "Bricktron_PickUp_TwoHanded");
                if (_logs++ < 40) Plugin.Log.LogInfo("[Brouette] " + w.name + " ramène en passant une brouette à sa place.");
                return;
            }
        }

        static AbriMarqueur NearestShed(Vector3 p)
        {
            AbriMarqueur best = null; float bd = float.MaxValue;
            foreach (AbriMarqueur s in Sheds)
            {
                if (s == null || !s.isActiveAndEnabled) continue;
                float d = Vector3.Distance(p, s.transform.position);
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }

        static bool FreeBay(AbriMarqueur s, BrouetteObjet self, out Vector3 bay, out Quaternion rot)
        {
            Transform st = s.transform; rot = st.rotation;
            for (int i = 0; i < PerShed; i++)
            {
                bay = st.position + st.right * BayX(i);
                bool taken = false;
                foreach (BrouetteObjet o in Barrows) if (o != null && o != self && Vector3.Distance(o.transform.position, bay) < 0.6f) { taken = true; break; }
                if (!taken) return true;
            }
            bay = Vector3.zero;
            return false;
        }

        // ---------------------------------------------------------------- v0.37 : abri démoli → ses brouettes disparaissent
        // (après avoir déposé leur contenu à côté ; retirées 3 s plus tard, le temps que le dépôt se termine)
        static IObjectPoolSingleton _pool;
        static readonly List<KeyValuePair<Vector3, AbriMarqueur>> _goneSheds = new List<KeyValuePair<Vector3, AbriMarqueur>>();
        static readonly List<KeyValuePair<float, BrouetteObjet>> _toRemove = new List<KeyValuePair<float, BrouetteObjet>>();
        static MethodInfo _release; static bool _releaseInst;

        static void ConnectPool()
        {
            IObjectPoolSingleton pool = ObjectPoolSingleton.Instance;
            if (pool == null || ReferenceEquals(pool, _pool)) return;
            pool.GameObjectBeforeReleasedSignal.Connect(OnBeforeRelease);
            _pool = pool;
        }

        static void OnBeforeRelease(Factory.AssetKey key, GameObject go)
        {
            try
            {
                if (go == null || key == null || key.Name != Name || IsGuest) return;
                _goneSheds.Add(new KeyValuePair<Vector3, AbriMarqueur>(go.transform.position, go.GetComponent<AbriMarqueur>()));
            }
            catch { }
        }

        static void RemoveOrphans()
        {
            ConnectPool();
            float now = Time.realtimeSinceStartup;
            foreach (var gone in _goneSheds)
            {
                int n = 0;
                var list = new List<BrouetteObjet>();
                foreach (BrouetteObjet b in Barrows) if (b != null && (b.home == gone.Value || (b.home == null && Vector3.Distance(b.transform.position, gone.Key) < 6f))) list.Add(b);
                list.Sort((x, y) => (x.state == BrouetteObjet.Etat.Libre ? 0 : 1).CompareTo(y.state == BrouetteObjet.Etat.Libre ? 0 : 1));
                foreach (BrouetteObjet b in list)
                {
                    if (n >= PerShed) break;
                    if (b.owner != null) Free(b, "abri démoli");
                    else if (Count(b) > 0 && _dropAll != null) try { _dropAll.Invoke(Rec(b), null); } catch { }
                    b.state = BrouetteObjet.Etat.Libre; b.lastUse = now; b.home = null;
                    _toRemove.Add(new KeyValuePair<float, BrouetteObjet>(now + 3f, b));
                    n++;
                }
                Plugin.Log.LogInfo("[Brouette] abri démoli : " + n + " brouette(s) retirée(s) (contenu déposé à côté).");
            }
            _goneSheds.Clear();
            for (int i = _toRemove.Count - 1; i >= 0; i--)
            {
                if (now < _toRemove[i].Key) continue;
                BrouetteObjet b = _toRemove[i].Value;
                _toRemove.RemoveAt(i);
                if (b == null) continue;
                Barrows.Remove(b);
                try
                {
                    if (_release == null)
                        foreach (MethodInfo m in typeof(ObjectPoolSingleton).GetMethods(BindingFlags.Static | BindingFlags.Public))
                            if (m.Name == "Release" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(GameObject)) { _release = m; break; }
                    if (_release == null && !_releaseInst)
                    {
                        _releaseInst = true;
                        foreach (MethodInfo m in typeof(ObjectPoolSingleton).GetMethods(BindingFlags.Instance | BindingFlags.Public))
                            if (m.Name == "Release" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(GameObject)) { _release = m; break; }
                    }
                    if (_release != null) _release.Invoke(_release.IsStatic ? null : (object)ObjectPoolSingleton.Instance, new object[] { b.gameObject });
                    else NetworkServer.Destroy(b.gameObject);
                }
                catch (Exception e) { Plugin.Log.LogWarning("[Brouette] retrait : " + (e.InnerException ?? e).Message); }
            }
        }

        // l'ouvrier, libre et à côté, prend un objet de la brouette : le jeu l'envoie alors ranger au stockage, et comme la
        // brouette est marquée « à vider » il la pousse jusque-là (Retour) et la vide à côté
        static MethodInfo _take; static bool _takeLooked;
        static bool TryUnload(BrouetteObjet b, Labor l, string who)
        {
            try
            {
                if (l == null || Carrying(l) || CurrentAction(l) != null) return false;
                if (Vector3.Distance(l.transform.position, b.transform.position) > 3.5f) return false;
                if (_tx == null) _tx = AccessTools.Field(typeof(Labor), "transaction");
                object tx = _tx == null ? null : _tx.GetValue(l);
                if (tx == null) return false;
                if (_take == null && !_takeLooked)
                {
                    _takeLooked = true;
                    var sig = new System.Text.StringBuilder();
                    foreach (MethodInfo m in tx.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                    {
                        if (m.Name != "Take") continue;
                        ParameterInfo[] ps = m.GetParameters();
                        sig.Append(m.IsStatic ? "static " : "").Append("Take(");
                        foreach (ParameterInfo pi in ps) sig.Append(pi.ParameterType.Name).Append(' ');
                        sig.Append(") ");
                        if (!m.IsStatic && ps.Length >= 1 && ps[0].ParameterType == typeof(GameObject) && (ps.Length == 1 || (ps.Length == 2 && ps[1].ParameterType == typeof(bool)))) _take = m;
                        else if (_take == null && m.IsStatic && ps.Length == 2 && ps[1].ParameterType == typeof(GameObject)) _take = m;
                    }
                    Plugin.Log.LogInfo("[Brouette] vidage : " + sig + "→ " + (_take == null ? "aucune utilisable" : "ok"));
                }
                Recepteur r = Rec(b);
                if (_take == null || r == null) return false;
                GameObject item = null;
                foreach (GameObject g in r.StoredGameObjectsSlinq.ToList()) if (g != null) { item = g; break; }
                if (item == null) return false;
                if (_take.IsStatic)
                {
                    Type p0 = _take.GetParameters()[0].ParameterType;
                    object who0 = p0.IsInstanceOfType(tx) ? tx : p0.IsInstanceOfType(l) ? (object)l : p0 == typeof(GameObject) ? (object)l.gameObject : l.GetComponent(p0);
                    _take.Invoke(null, new object[] { who0, item });
                }
                else _take.Invoke(tx, _take.GetParameters().Length == 2 ? new object[] { item, false } : new object[] { item });
                b.unload = true; b.lastUse = Time.realtimeSinceStartup;
                PlayAnim(b, l, TakeKeys, "prise");
                if (_logs++ < 40) Plugin.Log.LogInfo("[Brouette] " + l.name + " (" + who + ") va vider une brouette chargée (" + Count(b) + " objets) au stockage.");
                return true;
            }
            catch (Exception e) { if (_errs++ < 5) Plugin.Log.LogWarning("[Brouette] vidage : " + (e.InnerException ?? e).Message); return false; }
        }

        static FieldInfo _tx; static MethodInfo _storeAll;
        static void StoreInto(BrouetteObjet b, Labor l)
        {
            try
            {
                if (_tx == null) _tx = AccessTools.Field(typeof(Labor), "transaction");
                object tx = _tx == null ? null : _tx.GetValue(l);
                if (tx == null) return;
                if (_storeAll == null) _storeAll = AccessTools.Method(tx.GetType(), "StoreEverything", new[] { typeof(GameObject), typeof(GameObject), typeof(int) });
                if (_storeAll == null) return;
                _storeAll.Invoke(tx, new object[] { l.gameObject, b.gameObject, -1 });
                if (_logs++ < 40) Plugin.Log.LogInfo("[Brouette] " + l.name + " met ce qu'il porte dans la brouette avant de la prendre (" + (Carrying(l) ? "il porte encore quelque chose" : "mains vides") + ").");
            }
            catch (Exception e) { if (_errs++ < 5) Plugin.Log.LogWarning("[Brouette] dépôt dans la brouette : " + (e.InnerException ?? e).Message); }
        }

        static readonly HashSet<string> RawKinds = new HashSet<string> { "Stones", "RawIron", "OrangeCrystal", "BlueCrystal", "PurifiedBlueCrystal", "WoodBlock", "Plant", "Clay", "Stick" };
        static readonly HashSet<string> NotKinds = new HashSet<string> { "Encombrement", "Granulaire", "Libre", "StoredGeneric", "Solide", "Outil" };
        static bool CarriesRawOnly(Labor l)
        {
            try
            {
                Recepteur r = l.GetComponent<Recepteur>();
                if (r == null || r.ContentDescription == null) return false;
                bool any = false;
                foreach (string line in r.ContentDescription.GetPrintableDescription().Split('\n'))
                {
                    string t = line.Trim().TrimEnd(',');
                    if (t.Length == 0) continue;
                    int arrow = t.IndexOf(" -> ", StringComparison.Ordinal);
                    string head = arrow < 0 ? t : t.Substring(0, arrow);
                    string cls = head.Substring(head.LastIndexOf('.') + 1);
                    if (NotKinds.Contains(cls)) continue;
                    if (!RawKinds.Contains(cls)) return false;
                    any = true;
                }
                return any;
            }
            catch { return false; }
        }

        static bool Carrying(Labor l) { Recepteur r = l.GetComponent<Recepteur>(); return r != null && !r.IsEmpty(); }

        // action en cours d'après l'animation jouée (null : il marche, court, tourne ou attend)
        static readonly string[] Moves = { "walk", "run", "idle", "turnonspot", "climbup", "climbdown" };
        // v0.38.11 (retour du 6/12) : pas d'escalier avec une brouette. Le Bricktron monte ou descend (plus de 0,35 de
        // dénivelé depuis le dernier palier) sans animation d'escalade : c'est un escalier ou une rampe. La brouette est
        // posée au dernier palier, au pied ; s'il la ramenait au stockage, il la vide là (les ouvriers montent le tas).
        // Une marche de terrain (animation ClimbUp / ClimbDown) reste permise : le palier repart de la nouvelle hauteur.
        static bool OnStairs(BrouetteObjet b, Labor l)
        {
            Vector3 p = l.transform.position;
            bool climb = false;
            try
            {
                Animator a = l.GetComponentInChildren<Animator>();
                if (a != null) foreach (AnimatorClipInfo ci in a.GetCurrentAnimatorClipInfo(0)) if (ci.clip != null && ci.weight > 0.3f && ci.clip.name.ToLowerInvariant().Contains("climb")) climb = true;
            }
            catch { }
            if (!b.hasFlat) { b.hasFlat = true; b.flatY = p.y; b.flatPos = p; b.flatDir = l.transform.forward; }
            if (climb) { b.climbSeen = true; return false; }
            if (b.climbSeen) { b.climbSeen = false; b.flatY = p.y; b.flatPos = p; return false; }
            float dy = p.y - b.flatY;
            // v0.38.15 (essai en jeu : déclenché sur une simple pente de terrain) : il faut en plus qu'il marche sur une
            // pièce d'escalier ou de rampe posée (objet « …Stair… », « …Ramp… » sous ses pieds)
            bool stairUnder = StairUnder(p);
            if (!stairUnder && Mathf.Abs(dy) >= 0.35f && _slopeLogs++ < 5) Plugin.Log.LogInfo("[Brouette] dénivelé sans escalier sous " + l.name + " (" + dy.ToString("0.00") + ") : sous ses pieds " + UnderNames(p) + ".");
            if (Mathf.Abs(dy) < 0.1f || !stairUnder)
            {
                b.flatPos = p; b.flatY = p.y; b.flatDir = l.transform.forward;
                // chemin parcouru sur le palier (un point tous les 0,3) pour reculer avant l'escalier
                if (b.trail.Count == 0 || (b.trail[b.trail.Count - 1] - p).sqrMagnitude > 0.09f) { b.trail.Add(p); if (b.trail.Count > 30) b.trail.RemoveAt(0); }
                return false;
            }
            if (Mathf.Abs(dy) < 0.15f) return false;
            bool back = b.state == BrouetteObjet.Etat.Retour;
            // v0.38.12 (retour du 6/12 : « la brouette fusionne avec les escaliers ») : posée 2,5 en arrière sur le chemin
            // déjà parcouru, dans l'axe de la marche (roue à ~1,6 du pied de l'escalier)
            Vector3 at = b.flatPos, dir = b.flatDir;
            float walked = 0f;
            for (int i = b.trail.Count - 1; i > 0 && walked < 2.5f; i--)
            {
                Vector3 a = b.trail[i], c = b.trail[i - 1];
                walked += Vector3.Distance(new Vector3(a.x, 0f, a.z), new Vector3(c.x, 0f, c.z));
                at = c; dir = a - c;
            }
            dir.y = 0f; if (dir.sqrMagnitude < 1e-4f) dir = b.flatDir; dir.y = 0f; if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward; dir.Normalize();
            if (walked < 2.5f) at -= dir * (2.5f - walked);   // chemin trop court : on recule tout droit
            at.y = b.flatY;
            Park(b);   // (vide le chemin mémorisé : appelé après le calcul)
            Place(b.gameObject, at, Quaternion.LookRotation(dir, Vector3.up));
            b.trail.Clear();
            if (back && _dropAll != null) { try { _dropAll.Invoke(Rec(b), null); } catch { } b.lastCount = 0; b.unload = false; }
            b.hasFlat = false;
            if (_logs++ < 40) Plugin.Log.LogInfo("[Brouette] " + l.name + " laisse sa brouette au pied de l'escalier" + (back ? " et la vide là" : "") + ".");
            return true;
        }

        static readonly RaycastHit[] _hits = new RaycastHit[8];
        static int _slopeLogs;
        static string UnderNames(Vector3 p)
        {
            var sb = new System.Text.StringBuilder();
            try
            {
                int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.6f, Vector3.down, _hits, 1.6f, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++) sb.Append(_hits[i].transform.name).Append(_hits[i].transform.parent != null ? " < " + _hits[i].transform.parent.name : "").Append("; ");
            }
            catch { }
            return sb.Length == 0 ? "rien" : sb.ToString();
        }
        static bool StairUnder(Vector3 p)
        {
            try
            {
                int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.6f, Vector3.down, _hits, 1.6f, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                    for (Transform t = _hits[i].transform; t != null; t = t.parent)
                    {
                        string nm = t.name;
                        if (nm.IndexOf("Stair", StringComparison.OrdinalIgnoreCase) >= 0 || nm.IndexOf("Ramp", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                    }
            }
            catch { }
            return false;
        }

        static string CurrentAction(Labor l)
        {
            try
            {
                Animator a = l.GetComponentInChildren<Animator>();
                if (a == null) return null;
                foreach (AnimatorClipInfo ci in a.GetCurrentAnimatorClipInfo(0))
                {
                    if (ci.clip == null || ci.weight < 0.5f) continue;
                    string nm = ci.clip.name.ToLowerInvariant();
                    bool move = false;
                    foreach (string m in Moves) if (nm.Contains(m)) { move = true; break; }
                    if (!move && !nm.Contains("harvest_plants")) return ci.clip.name;   // la cueillette sert aussi à nos gestes
                }
            }
            catch { }
            return null;
        }

        static FieldInfo _ladder, _loco;
        static bool OnLadder(Labor l)
        {
            try
            {
                if (_loco == null) { _loco = AccessTools.Field(typeof(Labor), "navigation"); _ladder = AccessTools.Field(typeof(Locomotion4), "IsUsingLadder"); }
                object nav = _loco == null ? null : _loco.GetValue(l);
                object loco = nav == null ? null : Traverse.Create(nav).Field("Locomotion").GetValue();
                return loco != null && _ladder != null && (bool)_ladder.GetValue(loco);
            }
            catch { return false; }
        }

        // ---------------------------------------------------------------- suivi (chaque image)
        const float PushSpeed = 1f;   // v0.36.2 : il marche (CanRunPostfix) au lieu de courir, plus besoin de freiner    // vitesse en poussant (part du pas normal)
        static void TickBarrows()
        {
            float now = Time.realtimeSinceStartup;
            foreach (BrouetteObjet b in Barrows)
            {
                if (b == null) continue;
                if (!b.factionChecked && !IsGuest)
                {
                    b.factionChecked = true;
                    SetMenuTag(b.gameObject);
                    if (_tagDiag++ < 2) TagDiag(b.gameObject);
                    if (!HasFaction(b.gameObject))
                    {
                        AbriMarqueur near = NearestShed(b.transform.position);
                        GameObject src = near != null ? near.gameObject : null;
                        if (src == null) foreach (Labor w in _workers) if (w != null) { src = w.gameObject; break; }
                        if (src != null) { CopyFaction(src, b.gameObject); Plugin.Log.LogInfo("[Brouette] brouette rattachée à la colonie (" + (HasFaction(b.gameObject) ? "ok" : "échec") + ")."); }
                        else b.factionChecked = false;
                    }
                }
                // brouette construite (sans abri) : sa place est là où elle a été construite (ou trouvée au chargement)
                if (!b.hasHomePos && b.home == null && b.state == BrouetteObjet.Etat.Libre)
                { b.hasHomePos = true; b.homePos = b.transform.position; b.homeRot = b.transform.rotation; }
                if (b.state == BrouetteObjet.Etat.Libre)
                {
                    // v0.36.10 (tour de contrôle) : brouette libre restée chargée (partie rechargée, ouvrier parti sans la
                    // vider…) : au bout de 3 min sans usage, son contenu est déposé à côté pour que les ouvriers le rangent ;
                    // sinon ces ressources resteraient hors du stock de la colonie (une brouette n'en fait pas partie)
                    if (now - b.lastUse > 60f && Count(b) == 0) TryReturn(b, now);
                    if (b.state != BrouetteObjet.Etat.Libre) continue;
                    if (Count(b) > 0 && now - b.lastUse > 5f)
                    {
                        // brouette chargée sans personne : un ouvrier libre qui passe à côté la ramène au stockage
                        foreach (Labor w in _workers)
                        {
                            if (w == null || w.Profession == null || !w.Profession.IsWorker() || OwnedBy(w) != null) continue;
                            if (Vector3.Distance(w.transform.position, b.transform.position) > 3f) continue;
                            b.owner = w; b.state = BrouetteObjet.Etat.Posee;
                            if (TryUnload(b, w, "un ouvrier de passage")) break;
                            b.owner = null; b.state = BrouetteObjet.Etat.Libre;
                        }
                        if (b.state != BrouetteObjet.Etat.Libre) continue;
                    }
                    if (now - b.lastUse > 300f)
                    {
                        b.lastUse = now;
                        if (Count(b) > 0 && _dropAll != null)
                        {
                            try { _dropAll.Invoke(Rec(b), null); } catch { }
                            if (_logs++ < 40) Plugin.Log.LogInfo("[Brouette] brouette libre encore chargée : contenu déposé à côté pour être rangé.");
                        }
                    }
                    continue;
                }
                Labor l = b.owner;
                if (l == null || !l.isActiveAndEnabled) { b.owner = null; Free(b, "ouvrier parti"); continue; }
                Recepteur r = Rec(b);
                Transform lt = l.transform;
                int n = Count(b);
                if (n != b.lastCount)
                {
                    // il range dans la brouette : geste de dépôt
                    if (n > b.lastCount && Vector3.Distance(lt.position, b.transform.position) < 3.5f) { PlayAnim(b, l, PutKeys, "dépôt"); Sound(b.gameObject, "Bricktron_Drop"); }
                    b.lastCount = n; b.pendingSince = 0f; b.lastUse = now;
                }
                if (TickAnim(b, l)) continue;   // geste en cours : il reste sur place
                bool pushing = b.state == BrouetteObjet.Etat.Poussee || b.state == BrouetteObjet.Etat.Retour || b.state == BrouetteObjet.Etat.Rapatrie || b.state == BrouetteObjet.Etat.Deplace;
                if (pushing && OnLadder(l)) { Park(b); continue; }   // pas d'échelle avec une brouette : posée au pied
                if (pushing && OnStairs(b, l)) continue;
                // ralenti par la brouette : on retire une part du pas fait depuis l'image précédente
                if (pushing && b.hasPrev)
                {
                    Vector3 d = lt.position - b.prevOwner; d.y = 0f;
                    if (d.sqrMagnitude > 0f && d.sqrMagnitude < 1f)
                    {
                        lt.position -= d * (1f - PushSpeed);
                        _rawDist += d.magnitude; _slowDist += d.magnitude * PushSpeed;
                    }
                    _pushTime += Time.deltaTime;
                }
                b.prevOwner = lt.position; b.hasPrev = pushing;
                Vector3 p = lt.position;
                switch (b.state)
                {
                    case BrouetteObjet.Etat.Cherche:
                        // il s'éloigne de la brouette au lieu d'y venir : il a autre chose à faire, elle est libérée
                        {
                            float dd = Vector3.Distance(p, b.transform.position);
                            if (b.fetchDist <= 0f || dd < b.fetchDist) b.fetchDist = dd;
                            else if (dd > b.fetchDist + 5f) { Free(b, "parti ailleurs"); break; }
                        }
                        // il a rangé dans la brouette (ou il est arrivé à côté, mains vides) : il la prend
                        if (n > b.startCount || (!Carrying(l) && Vector3.Distance(p, b.transform.position) < 2.5f))
                        {
                            // v0.36.3 : ce qu'il porte encore va dans la brouette avant qu'il la prenne
                            if (Carrying(l)) StoreInto(b, l);
                            b.state = BrouetteObjet.Etat.Poussee; b.still = 0f; b.lastPos = p; b.hasPrev = false; Speed(l, true);
                            PlayAnim(b, l, TakeKeys, "prise");
                            Sound(b.gameObject, "Bricktron_PickUp_TwoHanded");
                            if (_logs++ < 30) Plugin.Log.LogInfo("[Brouette] " + l.name + " prend la brouette et retourne au travail.");
                        }
                        else if (now - b.lastUse > 60f) Free(b, "jamais venu la chercher");
                        break;
                    case BrouetteObjet.Etat.Poussee:
                    case BrouetteObjet.Etat.Retour:
                        Push(b, l);
                        ShowHeld(b, true);
                        if (b.state == BrouetteObjet.Etat.Retour && Vector3.Distance(p, b.target) < 4f)
                        {
                            PlayAnim(b, l, DumpKeys, "vidage");
                            if (_dropAll != null) try { _dropAll.Invoke(r, null); } catch (Exception e) { Plugin.Log.LogWarning("[Brouette] vidage : " + e.Message); }
                            b.state = BrouetteObjet.Etat.Poussee; b.lastCount = 0; b.still = 0f; b.unload = false;
                            if (_logs++ < 30) Plugin.Log.LogInfo("[Brouette] " + l.name + " vide sa brouette à côté du stockage et repart avec.");
                        }
                        // v0.35.2 (retour du 6/12 : « il peut faire autre chose avec ») : la brouette ne sert qu'à marcher. Dès qu'il
                        // fait une action (outil, cueillette, établi, forge, combat, saut…) ou qu'il s'arrête, il la lâche.
                        if ((p - b.lastPos).sqrMagnitude < 0.0025f) b.still += Time.deltaTime; else { b.still = 0f; b.lastPos = p; }
                        string act = CurrentAction(l);
                        // il remonte vers le stockage : les courtes pauses (calcul du chemin, file d'attente) ne comptent pas
                        if (act != null || b.still > (b.state == BrouetteObjet.Etat.Retour ? 3f : 0.8f))
                        {
                            if (b.state == BrouetteObjet.Etat.Retour && Vector3.Distance(p, b.target) < 8f && _dropAll != null)
                                try { _dropAll.Invoke(r, null); b.lastCount = 0; } catch { }
                            if (act != null && _logs++ < 30) Plugin.Log.LogInfo("[Brouette] " + l.name + " lâche sa brouette pour agir (" + act + ").");
                            Park(b);
                            break;
                        }
                        if (now - b.lastUse > 120f) Free(b, "plus utilisée");
                        break;
                    case BrouetteObjet.Etat.Posee:
                        // v0.38.9 (retour du 6/12 : « ils les laissent pleines ») : pleine, ou plus de dépôt depuis 20 s :
                        // dès que son ouvrier est libre à côté, il la ramène au stockage pour la vider
                        if (!b.unload && Count(b) > 0 && (IsFull(b) || now - b.lastUse > 20f) && TryUnload(b, l, "son ouvrier")) break;
                        if (now - b.lastUse > 120f) Free(b, "plus utilisée depuis 2 min");
                        break;
                    case BrouetteObjet.Etat.VaChercher:
                    case BrouetteObjet.Etat.Deplace:
                        Deplacer.TickOrder(b, l, p, now);
                        break;
                    case BrouetteObjet.Etat.Rapatrie:
                        Push(b, l);
                        if ((p - b.lastPos).sqrMagnitude < 0.0025f) b.still += Time.deltaTime; else { b.still = 0f; b.lastPos = p; }
                        if (Vector3.Distance(p, b.target) < 3f)
                        {
                            Park(b);
                            Place(b.gameObject, b.target, b.targetRot);
                            b.owner = null; b.state = BrouetteObjet.Etat.Libre; b.lastUse = now;
                            if (_logs++ < 40) Plugin.Log.LogInfo("[Brouette] " + l.name + " range une brouette à sa place en passant.");
                        }
                        else if (CurrentAction(l) != null || b.still > 0.8f || now - b.lastUse > 60f)
                        { Park(b); b.owner = null; b.state = BrouetteObjet.Etat.Libre; b.lastUse = now; }
                        break;
                }
            }
        }

        // ---------------------------------------------------------------- v0.38.19 : déplacer une brouette sur demande
        // Menu en roue de la brouette « Déplacer » (ou Ctrl + clic sur la brouette), puis clic gauche à l'endroit voulu
        // (clic droit ou Échap : annulé). Un ouvrier (de préférence sans travail, les mains vides) va la chercher et la pousse
        // jusque-là ; elle y reste (c'est sa nouvelle place), et l'ouvrier reprend ensuite son travail.
        internal static class Deplacer
        {
            internal const string Cmd = "Event_CsrBrouette_Deplacer";
            static bool _cmdDone, _init; static float _cmdNext;
            static MethodInfo _moveTo, _hire; static PropertyInfo _project; static FieldInfo _objet, _sujets;
            static BrouetteObjet _armed; static float _armedAt; static bool _down; static GameObject _ghost; static string _lastHits = "";

            static Labor _watch; static float _watchAt; static Vector3 _watchDest, _watchStart; static int _watchStep;
            internal static void Tick()
            {
                Init();
                if (_watch != null && _watchStep < 3 && Time.realtimeSinceStartup - _watchAt > (_watchStep == 0 ? 0.1f : _watchStep == 1 ? 1f : 4f))
                {
                    Vector3 w = _watch.transform.position;
                    Plugin.Log.LogInfo("[Brouette] déplacement, suivi de " + _watch.name + " (+" + (Time.realtimeSinceStartup - _watchAt).ToString("0.0") + " s) : à " + Vector3.Distance(w, _watchDest).ToString("0.0") + " m de la nouvelle place, " + Vector3.Distance(w, _watchStart).ToString("0.0") + " m du départ de la brouette.");
                    _watchStep++;
                }
                // 0.40.1 : le bouton « Déplacer » n'existe que dans le Livre modifié ; Ctrl + clic reste disponible
                if (!_cmdDone && Superpositions.Sauter("Brouette : commande Event_CsrBrouette_Deplacer du menu en roue")) _cmdDone = true;
                if (!_cmdDone && Time.realtimeSinceStartup >= _cmdNext) { _cmdNext = Time.realtimeSinceStartup + 1f; RegisterCmd(); }
                Picker();
            }

            static void Init()
            {
                if (_init) return; _init = true;
                Type dop = AccessTools.TypeByName("Brix.Game.AI.DirectOrderProject");
                if (dop != null) foreach (MethodInfo m in dop.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                    if (m.Name == "AddMoveToGoal" && m.GetParameters().Length >= 2 && m.GetParameters()[1].ParameterType == typeof(Vector3)) { _moveTo = m; break; }
                _project = AccessTools.Property(typeof(Labor), "Project");
                Type ins = AccessTools.TypeByName("Brix.Legacy.Instructions");
                _objet = ins == null ? null : AccessTools.Field(ins, "objet");
                _sujets = ins == null ? null : AccessTools.Field(ins, "sujets");
                Plugin.Log.LogInfo("[Brouette] déplacement sur demande : ordre de marche " + (_moveTo != null ? "ok" : "ABSENT") + ", projet " + (_project != null ? "ok" : "ABSENT") + ", cible du menu " + (_objet != null ? "ok" : "ABSENTE") + ".");
            }

            static void RegisterCmd()
            {
                Type ins = AccessTools.TypeByName("Brix.Legacy.Instructions");
                var cmds = ins == null ? null : AccessTools.Field(ins, "commendes")?.GetValue(null) as IDictionary;
                if (cmds == null || !cmds.Contains("Event_Stockpile_Exclude_OrangeCrystal")) return;
                _cmdDone = true;
                cmds[Cmd] = new Action(FromMenu);
                Plugin.Log.LogInfo("[Brouette] commande du menu ajoutée : " + Cmd + ".");
            }

            // bouton « Déplacer » du menu en roue : la brouette visée (ou sélectionnée)
            static void FromMenu()
            {
                try
                {
                    BrouetteObjet b = null;
                    GameObject o = _objet == null ? null : _objet.GetValue(null) as GameObject;
                    if (o != null) b = o.GetComponentInParent<BrouetteObjet>();
                    if (b == null && _sujets != null && _sujets.GetValue(null) is IEnumerable subs)
                        foreach (object x in subs)
                        {
                            GameObject g = x as GameObject ?? (x as Component)?.gameObject;
                            if (g != null) b = g.GetComponentInParent<BrouetteObjet>();
                            if (b != null) break;
                        }
                    Plugin.Log.LogInfo("[Brouette] menu « Déplacer » : cible " + (o == null ? "aucune" : o.name) + " → " + (b == null ? "pas de brouette" : "brouette trouvée") + ".");
                    if (b != null) Arm(b);
                }
                catch (Exception e) { Plugin.Log.LogWarning("[Brouette] menu « Déplacer » : " + e); }
            }

            static void Arm(BrouetteObjet b)
            {
                if (IsGuest) { Plugin.Log.LogInfo("[Brouette] déplacement : seul l'hôte de la partie peut déplacer une brouette."); return; }
                Disarm();
                _armed = b; _armedAt = Time.realtimeSinceStartup; _down = false;
                _ghost = Ghost(b);
                Plugin.Log.LogInfo("[Brouette] déplacement : clic gauche pour choisir la place (clic droit ou Échap pour annuler).");
            }

            static void Disarm()
            {
                if (_ghost != null) UnityEngine.Object.Destroy(_ghost);
                _ghost = null; _armed = null;
            }

            static bool Ground(BrouetteObjet skip, out Vector3 at, out BrouetteObjet onBarrow)
            {
                at = Vector3.zero; onBarrow = null;
                Camera cam = Camera.main;
                if (cam == null) return false;
                RaycastHit[] hits = Physics.RaycastAll(cam.ScreenPointToRay(Input.mousePosition), 1000f, ~0, QueryTriggerInteraction.Ignore);
                Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
                _lastHits = hits.Length + " objet(s) touché(s)";
                foreach (RaycastHit h in hits)
                {
                    if (h.collider == null) continue;
                    BrouetteObjet bb = h.collider.GetComponentInParent<BrouetteObjet>();
                    if (bb != null) { if (onBarrow == null) onBarrow = bb; if (bb == skip) continue; }
                    if (h.collider.GetComponentInParent<Labor>() != null) continue;
                    at = h.point; return true;
                }
                return false;
            }

            static void Picker()
            {
                bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
                if (_armed == null)
                {
                    if (ctrl && Input.GetMouseButtonDown(0) && !IsGuest)
                    {
                        Vector3 at; BrouetteObjet on;
                        Ground(null, out at, out on);
                        if (on != null) Arm(on);
                    }
                    return;
                }
                if (!_armed.isActiveAndEnabled) { Disarm(); return; }
                Vector3 p; BrouetteObjet dummy;
                bool ok = Ground(_armed, out p, out dummy);
                if (_ghost != null) { _ghost.SetActive(ok); if (ok) { _ghost.transform.position = p; _ghost.transform.rotation = Rot(_armed, p); } }
                if (Time.realtimeSinceStartup - _armedAt < 0.25f) return;
                if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape)) { Plugin.Log.LogInfo("[Brouette] déplacement annulé."); Disarm(); return; }
                if (Input.GetMouseButtonDown(0)) _down = true;
                if (_down && Input.GetMouseButtonUp(0))
                {
                    _down = false;
                    if (!ok) { Plugin.Log.LogInfo("[Brouette] déplacement : clic sans sol sous la souris (" + _lastHits + ")."); return; }
                    BrouetteObjet b = _armed; Disarm();
                    Order(b, p, Rot(b, p));
                }
            }

            // la brouette garde son orientation (elle arrive poussée dans le sens de la marche, puis est remise droite)
            static Quaternion Rot(BrouetteObjet b, Vector3 dest) { return b.transform.rotation; }

            static GameObject Ghost(BrouetteObjet b)
            {
                var root = new GameObject("CsrBrouetteFantome");
                Transform bt = b.transform;
                foreach (MeshRenderer mr in b.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (!mr.enabled) continue;
                    MeshFilter mf = mr.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    var c = new GameObject("piece");
                    c.transform.SetParent(root.transform, false);
                    c.transform.localPosition = bt.InverseTransformPoint(mr.transform.position);
                    c.transform.localRotation = Quaternion.Inverse(bt.rotation) * mr.transform.rotation;
                    Vector3 ls = mr.transform.lossyScale, rs = bt.lossyScale;
                    c.transform.localScale = new Vector3(ls.x / Mathf.Max(rs.x, 1e-4f), ls.y / Mathf.Max(rs.y, 1e-4f), ls.z / Mathf.Max(rs.z, 1e-4f));
                    c.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                    var r = c.AddComponent<MeshRenderer>();
                    Material[] ms = mr.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++)
                    {
                        if (ms[i] == null) continue;
                        var m = new Material(ms[i]);
                        foreach (string pn in new[] { "_Color", "_Tint", "_BaseColor" }) if (m.HasProperty(pn)) m.SetColor(pn, new Color(0.45f, 1f, 0.45f, 0.6f));
                        if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(0.1f, 0.45f, 0.1f)); }
                        ms[i] = m;
                    }
                    r.sharedMaterials = ms;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                root.transform.localScale = bt.lossyScale;
                root.SetActive(false);
                return root;
            }

            static void MoveTo(Labor l, Vector3 p)
            {
                if (_moveTo == null || l == null) return;
                ParameterInfo[] ps = _moveTo.GetParameters();
                var args = new object[ps.Length];
                args[0] = ps[0].ParameterType == typeof(GameObject) ? (object)l.gameObject : l;
                args[1] = p;
                for (int i = 2; i < ps.Length; i++) args[i] = ps[i].ParameterType.IsValueType ? Activator.CreateInstance(ps[i].ParameterType) : null;
                _moveTo.Invoke(null, args);
            }

            static bool IsIdleProject(object pr) { return pr != null && pr.GetType().Name.Contains("Idle"); }

            static void Order(BrouetteObjet b, Vector3 dest, Quaternion rot)
            {
                float now = Time.realtimeSinceStartup;
                if (b.owner != null) Free(b, "déplacement demandé");
                Vector3 bp = b.transform.position;
                Labor best = null; float bd = float.MaxValue;
                foreach (Labor w in _workers)
                {
                    if (w == null || !w.isActiveAndEnabled || w.Profession == null || !w.Profession.IsWorker() || OwnedBy(w) != null) continue;
                    object pr = null; try { pr = _project?.GetValue(w, null); } catch { }
                    // sans travail d'abord, puis les mains vides, puis le plus proche
                    float d = Vector3.Distance(w.transform.position, bp) + (IsIdleProject(pr) ? 0f : 60f) + (Carrying(w) ? 120f : 0f);
                    if (d < bd) { bd = d; best = w; }
                }
                b.home = null; b.hasHomePos = true; b.homePos = dest; b.homeRot = rot;   // sa nouvelle place
                b.moveDest = dest; b.moveRot = rot; b.moveFrom = bp;
                if (best == null || _moveTo == null)
                {
                    Plugin.Log.LogInfo("[Brouette] déplacement : aucun ouvrier disponible, la brouette sera ramenée à sa nouvelle place par un ouvrier de passage.");
                    return;
                }
                object proj = null; try { proj = _project?.GetValue(best, null); } catch { }
                b.moveProject = IsIdleProject(proj) ? null : proj;
                b.owner = best; b.state = BrouetteObjet.Etat.VaChercher; b.lastUse = now; b.moveOrderAt = now; b.moveNudge = now; b.still = 0f; b.hasPrev = false;
                MoveTo(best, bp);
                Plugin.Log.LogInfo("[Brouette] déplacement : " + best.name + " va chercher la brouette (" + Vector3.Distance(best.transform.position, bp).ToString("0") + " m) pour l'amener à " + Vector3.Distance(bp, dest).ToString("0") + " m" + (b.moveProject != null ? ", puis reprendra son travail" : "") + ".");
            }

            internal static void TickOrder(BrouetteObjet b, Labor l, Vector3 p, float now)
            {
                if (b.state == BrouetteObjet.Etat.VaChercher)
                {
                    if (Vector3.Distance(p, b.transform.position) < 2.5f)
                    {
                        if (Carrying(l)) StoreInto(b, l);
                        b.state = BrouetteObjet.Etat.Deplace; b.still = 0f; b.lastPos = p; b.hasPrev = false; b.lastUse = now; b.moveNudge = now;
                        Speed(l, true);
                        PlayAnim(b, l, TakeKeys, "prise");
                        Sound(b.gameObject, "Bricktron_PickUp_TwoHanded");
                        MoveTo(l, b.moveDest);
                        if (_logs++ < 60) Plugin.Log.LogInfo("[Brouette] déplacement : " + l.name + " prend la brouette.");
                    }
                    else if (now - b.lastUse > 90f) Free(b, "ouvrier jamais arrivé à la brouette");
                    else if (now - b.moveNudge > 8f) { b.moveNudge = now; MoveTo(l, b.transform.position); }
                    return;
                }
                Push(b, l);
                ShowHeld(b, true);
                if ((p - b.lastPos).sqrMagnitude < 0.0025f) b.still += Time.deltaTime; else { b.still = 0f; b.lastPos = p; }
                Vector3 flat = p - b.moveDest; flat.y = 0f;
                if (flat.magnitude < 2.2f)
                {
                    Rolling(b, false, true); ShowHeld(b, false);
                    Speed(l, false);
                    Place(b.gameObject, b.moveDest, b.moveRot);
                    PlayAnim(b, l, DumpKeys, "pose");
                    Sound(b.gameObject, "Bricktron_Drop");
                    if (_logs++ < 60) Plugin.Log.LogInfo("[Brouette] déplacement : " + l.name + " a posé la brouette à sa nouvelle place (ouvrier à " + Vector3.Distance(p, b.moveDest).ToString("0.0") + " m de la place).");
                    _watch = l; _watchAt = now; _watchDest = b.moveDest; _watchStart = b.moveFrom; _watchStep = 0;
                    Restore(b);
                    b.owner = null; b.state = BrouetteObjet.Etat.Libre; b.lastUse = now; b.trail.Clear(); b.hasFlat = false;
                }
                else if (now - b.lastUse > 120f) Free(b, "déplacement trop long");
                else if (b.still > 2f && now - b.moveNudge > 4f) { b.moveNudge = now; MoveTo(l, b.moveDest); }
            }

            // l'ouvrier reprend le travail qu'il avait avant l'ordre de marche
            internal static void Restore(BrouetteObjet b)
            {
                object pr = b.moveProject; b.moveProject = null;
                Labor l = b.owner;
                if (pr == null || l == null) return;
                try
                {
                    _hire = null;
                    foreach (MethodInfo m in pr.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                        if (m.Name == "Hire" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType.IsAssignableFrom(typeof(Labor))) { _hire = m; break; }
                    if (pr is UnityEngine.Object uo && uo == null) return;
                    _hire?.Invoke(pr, new object[] { l });
                    if (_logs++ < 60) Plugin.Log.LogInfo("[Brouette] déplacement : " + l.name + " reprend son travail (" + pr + ").");
                }
                catch (Exception e) { Plugin.Log.LogWarning("[Brouette] reprise du travail : " + e.Message); }
            }
        }

        const float PushTilt = 12f;    // degrés : poignées relevées
        const float PushReach = 1.9f;  // distance pieds → point de contact de la roue
        static void Push(BrouetteObjet b, Labor l)
        {
            Transform t = l.transform;
            Vector3 before = b.transform.position;
            // v0.38.10 (retour du 6/12 : « la roue ne touche pas le sol ») : l'ancienne inclinaison tournait autour du centre et
            // dans le mauvais sens (roue levée, poignées basses). On bascule maintenant autour du point où la roue touche le
            // sol : roue au sol, devant lui, pieds et poignées relevés à hauteur des mains (portage à deux mains).
            Vector3 fwd = t.forward; fwd.y = 0f; if (fwd.sqrMagnitude < 1e-4f) fwd = b.transform.forward; fwd.Normalize();
            Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(PushTilt, 0f, 0f);
            Transform wl = b.Wheel;
            Vector3 contact = wl != null ? wl.localPosition - new Vector3(0f, WheelRadius * 1.5f, 0f) : new Vector3(0f, 0.03f, 0.705f);
            Vector3 ground = t.position + fwd * PushReach;
            b.transform.rotation = rot;
            b.transform.position = ground - rot * contact;
            // la roue tourne selon la distance parcourue
            Transform w = b.Wheel;
            if (w != null)
            {
                Vector3 d = b.transform.position - before; d.y = 0f;
                float dist = d.magnitude;
                Rolling(b, dist > 0.002f);
                if (dist > 0f && dist < 2f)
                {
                    float sign = Vector3.Dot(d, t.forward) >= 0f ? 1f : -1f;
                    b.wheelAngle += sign * dist / (WheelRadius * 1.5f) * Mathf.Rad2Deg;
                    w.localRotation = Quaternion.Euler(b.wheelAngle, 0f, 0f);
                }
            }
        }

        // ---------------------------------------------------------------- ce qu'il porte : dans la caisse, pas sur le dos
        static void ShowHeld(BrouetteObjet b, bool inBarrow)
        {
            if (!inBarrow || b.owner == null)
            {
                foreach (Renderer h in b.hidden) if (h != null) h.enabled = true;
                b.hidden.Clear();
                foreach (GameObject g in b.copies) if (g != null) UnityEngine.Object.Destroy(g);
                b.copies.Clear(); b.heldSig = "";
                return;
            }
            Recepteur r = b.owner.GetComponent<Recepteur>();
            var held = new List<Renderer>();
            if (r != null)
                foreach (var d in r.StoredItems)
                {
                    Component c = null;
                    try { c = Traverse.Create(d).Property("GameComponent").GetValue() as Component; } catch { }
                    if (c == null) continue;
                    foreach (Renderer x in c.GetComponentsInChildren<Renderer>(true)) if (!(x is ParticleSystemRenderer)) held.Add(x);
                }
            string sig = held.Count.ToString(); foreach (Renderer x in held) sig += "," + x.GetInstanceID();
            if (sig == b.heldSig) { foreach (Renderer x in held) if (x.enabled) x.enabled = false; return; }
            ShowHeld(b, false);
            b.heldSig = sig;
            if (held.Count > 0 && _heldLogs++ < 5) Plugin.Log.LogInfo("[Brouette] " + b.owner.name + " pousse en portant " + held.Count + " objet(s) : montrés dans la caisse.");
            Transform bucket = b.Bucket ?? b.transform;
            int i = 0;
            foreach (Renderer x in held)
            {
                b.hidden.Add(x);
                x.enabled = false;
                MeshFilter mf = x.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var c = new GameObject("CsrChargeBrouette");
                c.transform.SetParent(bucket, false);
                c.transform.localPosition = new Vector3(((i % 2) - 0.5f) * 0.25f, 0.12f * (i / 4), (((i / 2) % 2) - 0.5f) * 0.3f);
                c.transform.localRotation = Quaternion.Euler(0f, i * 37f, 0f);
                c.transform.localScale = x.transform.lossyScale;
                c.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                c.AddComponent<MeshRenderer>().sharedMaterials = x.sharedMaterials;
                b.copies.Add(c);
                i++;
            }
        }

        // ---------------------------------------------------------------- gestes (clips du studio joués directement)
        // v0.35.1 (journal du 6/12) : le jeu n'a aucun clip « poser / prendre » ; on emprunte la cueillette (le Bricktron se
        // penche et tend les bras), qui ressemble le plus au geste de remplir ou d'empoigner une brouette
        static readonly string[] PutKeys = { "bricktron_harvest_plants_picking", "bricktron_workbench" };
        static readonly string[] TakeKeys = { "bricktron_harvest_plants_start", "bricktron_workbench" };
        static readonly string[] DumpKeys = { "bricktron_harvest_plants_end", "bricktron_harvest_plants_picking" };
        static MethodInfo _playClip; static bool _playLooked, _clipsLogged;
        static readonly Dictionary<string, AnimationClip> _chosen = new Dictionary<string, AnimationClip>();

        static AnimationClip FindClip(Animator a, string[] keys, string what)
        {
            AnimationClip found;
            if (_chosen.TryGetValue(what, out found)) return found;
            if (a.runtimeAnimatorController == null) return null;
            AnimationClip[] all = a.runtimeAnimatorController.animationClips;
            if (!_clipsLogged)
            {
                _clipsLogged = true;
                var sb = new System.Text.StringBuilder();
                var seen = new HashSet<string>();
                foreach (AnimationClip x in all) if (x != null && seen.Add(x.name)) sb.Append(x.name).Append(' ');
                Plugin.Log.LogInfo("[Brouette] clips du Bricktron : " + sb);
            }
            foreach (string k in keys)
            {
                foreach (AnimationClip x in all)
                {
                    if (x == null) continue;
                    string nm = x.name.ToLowerInvariant();
                    if (nm == k) { found = x; break; }
                }
                if (found != null) break;
            }
            _chosen[what] = found;
            Plugin.Log.LogInfo("[Brouette] geste « " + what + " » : " + (found == null ? "aucun clip trouvé" : found.name + " (" + found.length.ToString("0.00") + " s)"));
            return found;
        }

        static void PlayAnim(BrouetteObjet b, Labor l, string[] keys, string what)
        {
            try
            {
                if (!_playLooked)
                {
                    _playLooked = true;
                    foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        Type apu = asm.GetType("UnityEngine.Experimental.Director.AnimationPlayableUtilities") ?? asm.GetType("UnityEngine.Animations.AnimationPlayableUtilities");
                        if (apu == null) continue;
                        foreach (var m in apu.GetMethods()) if (m.Name == "PlayClip" && m.GetParameters().Length == 3) { _playClip = m; break; }
                        break;
                    }
                }
                Animator a = l.GetComponentInChildren<Animator>();
                if (_playClip == null || a == null) return;
                AnimationClip clip = FindClip(a, keys, what);
                if (clip == null) return;
                StopAnim(b);
                var args = new object[] { a, clip, null };
                _playClip.Invoke(null, args);
                b.animGraph = args[2];
                b.animUntil = Time.realtimeSinceStartup + Mathf.Clamp(clip.length, 0.4f, 1.6f);
                _graphs.Add(new KeyValuePair<float, object>(b.animUntil + 0.2f, b.animGraph));
                b.animHold = l.transform.position;
            }
            catch (Exception e) { _playClip = null; Plugin.Log.LogWarning("[Brouette] geste : " + (e.InnerException ?? e).Message); }
        }

        static bool TickAnim(BrouetteObjet b, Labor l)
        {
            if (b.animGraph == null) return false;
            if (Time.realtimeSinceStartup >= b.animUntil) { StopAnim(b); return false; }
            l.transform.position = b.animHold;
            b.prevOwner = b.animHold;
            return true;
        }

        // v0.38.21 : un geste lancé juste avant que la brouette soit lâchée (pose à sa place, retour à l'abri…) n'était
        // jamais arrêté (TickAnim ne tourne que tant qu'elle a un ouvrier) : le Bricktron restait figé dans la pose et
        // glissait au lieu de marcher. Tout geste est maintenant détruit à son terme, quoi qu'il arrive à la brouette.
        static readonly List<KeyValuePair<float, object>> _graphs = new List<KeyValuePair<float, object>>();
        static void CleanGraphs()
        {
            if (_graphs.Count == 0) return;
            float now = Time.realtimeSinceStartup;
            for (int i = _graphs.Count - 1; i >= 0; i--)
            {
                if (now < _graphs[i].Key) continue;
                DestroyGraph(_graphs[i].Value);
                _graphs.RemoveAt(i);
            }
        }
        static void DestroyGraph(object g)
        {
            if (g == null) return;
            try
            {
                var valid = g.GetType().GetMethod("IsValid", Type.EmptyTypes);
                if (valid != null && !(bool)valid.Invoke(g, null)) return;
                var d = g.GetType().GetMethod("Destroy", Type.EmptyTypes); if (d != null) d.Invoke(g, null);
            }
            catch { }
        }

        static void StopAnim(BrouetteObjet b)
        {
            if (b.animGraph == null) return;
            object g = b.animGraph;
            DestroyGraph(g);
            _graphs.RemoveAll(kv => ReferenceEquals(kv.Value, g));
            b.animGraph = null;
        }

        static int _logs;

        // ---------------------------------------------------------------- sons (Wwise, événements du jeu)
        // roulement : « Catapult_Move » (roues de bois de la catapulte) tant que la brouette avance, « Catapult_Stop » à
        // l'arrêt ; prise : « Bricktron_PickUp_TwoHanded » ; dépôt et pose : « Bricktron_Drop ».
        static MethodInfo _post; static Type _akObj; static bool _akLooked, _akErr;
        static void Sound(GameObject go, string ev)
        {
            try
            {
                if (!_akLooked)
                {
                    _akLooked = true;
                    Type ak = AccessTools.TypeByName("AkSoundEngine");
                    _akObj = AccessTools.TypeByName("AkGameObj");
                    if (ak != null)
                        foreach (MethodInfo m in ak.GetMethods(BindingFlags.Static | BindingFlags.Public))
                        {
                            var ps = m.GetParameters();
                            if (m.Name == "PostEvent" && ps.Length == 2 && ps[0].ParameterType == typeof(string) && ps[1].ParameterType == typeof(GameObject)) { _post = m; break; }
                        }
                    Plugin.Log.LogInfo("[Brouette] sons : " + (_post != null ? "Wwise disponible" : "Wwise introuvable"));
                }
                if (_post == null || go == null) return;
                if (_akObj != null && go.GetComponent(_akObj) == null) go.AddComponent(_akObj);
                _post.Invoke(null, new object[] { ev, go });
            }
            catch (Exception e) { if (!_akErr) { _akErr = true; Plugin.Log.LogWarning("[Brouette] son « " + ev + " » : " + (e.InnerException ?? e).Message); } }
        }

        internal static void Rolling(BrouetteObjet b, bool on, bool force = false)
        {
            if (on) b.lastRoll = Time.realtimeSinceStartup;
            else if (!force && b.rolling && Time.realtimeSinceStartup - b.lastRoll < 0.3f) return;   // petits arrêts : le son continue
            if (on == b.rolling) return;
            b.rolling = on;
            Sound(b.gameObject, on ? "Catapult_Move" : "Catapult_Stop");
        }

        // vitesse mesurée (journal toutes les 2 min)
        static float _rawDist, _slowDist, _pushTime, _nextSpeedLog, _walkDist, _walkTime, _nextWorkers;
        static Labor[] _workers = new Labor[0];
        static readonly Dictionary<Labor, Vector3> _walkPrev = new Dictionary<Labor, Vector3>();
        // comparaison : pas des ouvriers qui marchent SANS brouette (même mesure, image par image)
        static void SampleWalkers()
        {
            if (Time.realtimeSinceStartup >= _nextWorkers) { _nextWorkers = Time.realtimeSinceStartup + 5f; _workers = UnityEngine.Object.FindObjectsOfType<Labor>(); _walkPrev.Clear(); }
            int n = 0;
            foreach (Labor l in _workers)
            {
                if (l == null || n++ > 30 || OwnedBy(l) != null) continue;
                Vector3 p = l.transform.position, q;
                if (_walkPrev.TryGetValue(l, out q))
                {
                    Vector3 d = p - q; d.y = 0f;
                    float m = d.magnitude;
                    if (m > 0.004f && m < 1f) { _walkDist += m; _walkTime += Time.deltaTime; }
                }
                _walkPrev[l] = p;
            }
        }
        static void SpeedLog()
        {
            if (Time.realtimeSinceStartup < _nextSpeedLog) return;
            _nextSpeedLog = Time.realtimeSinceStartup + 120f;
            if (_pushTime > 1f)
                Plugin.Log.LogInfo(string.Format("[Brouette] vitesse en poussant : {0:0.00} m/s au lieu de {1:0.00} m/s ({2:0} % du pas normal, {3:0} s de poussée en 2 min) ; ouvriers sans brouette en marche : {4:0.00} m/s.",
                    _slowDist / _pushTime, _rawDist / _pushTime, _rawDist > 0f ? 100f * _slowDist / _rawDist : 0f, _pushTime, _walkTime > 0f ? _walkDist / _walkTime : 0f));
            _rawDist = _slowDist = _pushTime = _walkDist = _walkTime = 0f;
        }

        // v0.38.1 (demande du 6/12) : le Bricktron qui pousse tient les poignées à deux mains. Son contrôleur d'animation est
        // remplacé, le temps de pousser, par une copie où marche, course, attente et demi-tours sont ceux du « portage à
        // deux mains » (bras tendus devant lui) ; mêmes états, mêmes paramètres : le jeu le pilote comme d'habitude.
        static readonly Dictionary<RuntimeAnimatorController, AnimatorOverrideController> _pushCtrl = new Dictionary<RuntimeAnimatorController, AnimatorOverrideController>();
        static readonly Dictionary<Animator, RuntimeAnimatorController> _savedCtrl = new Dictionary<Animator, RuntimeAnimatorController>();
        static readonly string[] CarryFamilies = { "Bricktron_Carry_OneHand_", "Bricktron_Carry_Bag_", "Bricktron_Carry_Back_", "Bricktron_" };

        static AnimatorOverrideController PushController(RuntimeAnimatorController orig)
        {
            AnimatorOverrideController aoc;
            if (_pushCtrl.TryGetValue(orig, out aoc)) return aoc;
            aoc = null;
            try
            {
                var byName = new Dictionary<string, AnimationClip>();
                foreach (AnimationClip c in orig.animationClips) if (c != null && !byName.ContainsKey(c.name)) byName[c.name] = c;
                var o = new AnimatorOverrideController();
                o.runtimeAnimatorController = orig;
                o.name = orig.name + " (brouette)";
                int n = 0;
                foreach (AnimationClip c in byName.Values)
                {
                    string target = TwoHanded(c.name);
                    AnimationClip t;
                    if (target != null && target != c.name && byName.TryGetValue(target, out t)) { o[c] = t; n++; }
                }
                if (n > 0) aoc = o;
                Plugin.Log.LogInfo("[Brouette] poussée à deux mains : " + n + " animation(s) remplacée(s) (marche, course, attente, demi-tours).");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] poussée à deux mains : " + e.Message); }
            _pushCtrl[orig] = aoc;
            return aoc;
        }

        // nom de l'animation « deux mains » correspondante (null : on ne touche pas)
        static string TwoHanded(string n)
        {
            if (n.StartsWith("Bricktron_Carry_TwoHanded_")) return null;
            foreach (string fam in CarryFamilies)
            {
                if (!n.StartsWith(fam)) continue;
                string rest = n.Substring(fam.Length);
                if (fam == "Bricktron_" && rest.StartsWith("Carry_")) return null;
                if (rest == "Idle") return "Bricktron_Carry_TwoHanded_Idle";
                if (rest == "Walk_Cycle") return "Bricktron_Carry_TwoHanded_Walk_Cycle";
                if (rest == "RunCycle" || rest == "Run_Cycle") return "Bricktron_Carry_TwoHanded_Run_Cycle";
                if (rest.StartsWith("TurnOnSpot_")) return "Bricktron_Carry_TwoHanded_" + rest;
                return null;
            }
            return null;
        }

        // v0.38.22 : changer de contrôleur d'animation remet ses paramètres à zéro (classe du Bricktron, etc.) : après la
        // brouette, un ouvrier marchait avec les pas d'un chevalier en armure. Paramètres et pose du modèle sont recopiés.
        static void Swap(Animator a, RuntimeAnimatorController c)
        {
            var vals = new List<KeyValuePair<AnimatorControllerParameter, object>>();
            foreach (AnimatorControllerParameter pr in a.parameters)
            {
                switch (pr.type)
                {
                    case AnimatorControllerParameterType.Float: vals.Add(new KeyValuePair<AnimatorControllerParameter, object>(pr, a.GetFloat(pr.nameHash))); break;
                    case AnimatorControllerParameterType.Int: vals.Add(new KeyValuePair<AnimatorControllerParameter, object>(pr, a.GetInteger(pr.nameHash))); break;
                    case AnimatorControllerParameterType.Bool: vals.Add(new KeyValuePair<AnimatorControllerParameter, object>(pr, a.GetBool(pr.nameHash))); break;
                }
            }
            Transform t = a.transform; Vector3 lp = t.localPosition; Quaternion lr = t.localRotation;
            Transform root = a.GetComponentInParent<Labor>() != null ? a.GetComponentInParent<Labor>().transform : null;
            Vector3 rp = root != null ? root.position : Vector3.zero;
            a.runtimeAnimatorController = c;
            foreach (var kv in vals)
            {
                try
                {
                    switch (kv.Key.type)
                    {
                        case AnimatorControllerParameterType.Float: a.SetFloat(kv.Key.nameHash, (float)kv.Value); break;
                        case AnimatorControllerParameterType.Int: a.SetInteger(kv.Key.nameHash, (int)kv.Value); break;
                        case AnimatorControllerParameterType.Bool: a.SetBool(kv.Key.nameHash, (bool)kv.Value); break;
                    }
                }
                catch { }
            }
            t.localPosition = lp; t.localRotation = lr;
            if (root != null && (root.position - rp).sqrMagnitude > 0.01f)
            {
                if (_swapLogs++ < 10) Plugin.Log.LogInfo("[Brouette] animation : le changement de contrôleur a déplacé " + root.name + " de " + Vector3.Distance(root.position, rp).ToString("0.0") + " m (remis en place).");
                root.position = rp;
            }
            if (_swapLogs < 3) { _swapLogs++; Plugin.Log.LogInfo("[Brouette] animation : contrôleur changé sur « " + a.name + " » (" + (root == a.transform ? "racine du Bricktron" : "modèle enfant") + "), " + vals.Count + " paramètre(s) recopié(s), mouvement par l'animation " + (a.applyRootMotion ? "oui" : "non") + "."); }
        }
        static int _swapLogs;

        static void Speed(Labor l, bool pushing)
        {
            try
            {
                Animator a = l.GetComponentInChildren<Animator>();
                if (a == null) return;
                RuntimeAnimatorController saved;
                if (pushing)
                {
                    if (_savedCtrl.ContainsKey(a) || a.runtimeAnimatorController == null) return;
                    AnimatorOverrideController aoc = PushController(a.runtimeAnimatorController);
                    if (aoc == null) return;
                    _savedCtrl[a] = a.runtimeAnimatorController;
                    Swap(a, aoc);
                }
                else if (_savedCtrl.TryGetValue(a, out saved))
                {
                    _savedCtrl.Remove(a);
                    if (a.runtimeAnimatorController is AnimatorOverrideController) Swap(a, saved);
                }
            }
            catch { }
        }
    }

    public class BrouetteObjet : MonoBehaviour
    {
        public enum Etat { Libre, Cherche, Poussee, Posee, Retour, Rapatrie, VaChercher, Deplace }
        [NonSerialized] public Vector3 moveDest; [NonSerialized] public Quaternion moveRot = Quaternion.identity;
        [NonSerialized] public object moveProject; [NonSerialized] public float moveOrderAt, moveNudge; [NonSerialized] public Vector3 moveFrom;
        [NonSerialized] public Etat state;
        [NonSerialized] public Labor owner;
        [NonSerialized] public AbriMarqueur home;
        [NonSerialized] public float lastUse, still, pendingSince;
        [NonSerialized] public int lastCount, startCount;
        [NonSerialized] public Vector3 target, lastPos, prevOwner, animHold;
        [NonSerialized] public Quaternion targetRot = Quaternion.identity, netRot = Quaternion.identity;
        [NonSerialized] public Vector3 netPos, homePos;
        [NonSerialized] public Quaternion homeRot = Quaternion.identity;
        [NonSerialized] public bool hasHomePos, factionChecked;
        [NonSerialized] public float fetchDist;
        [NonSerialized] public bool unload, hasFlat, climbSeen;
        [NonSerialized] public float flatY;
        [NonSerialized] public Vector3 flatPos, flatDir;
        [NonSerialized] public readonly List<Vector3> trail = new List<Vector3>();
        [NonSerialized] public float netWheel, netTime;
        [NonSerialized] public bool hasPrev, rolling;
        [NonSerialized] public float lastRoll;
        [NonSerialized] public float wheelAngle, animUntil;
        [NonSerialized] public object animGraph;
        [NonSerialized] public string heldSig = "";
        [NonSerialized] public readonly List<Renderer> hidden = new List<Renderer>();
        [NonSerialized] public readonly List<GameObject> copies = new List<GameObject>();
        Transform _wheel, _bucket;
        static bool _contentErr;
        public Transform Wheel { get { if (_wheel == null) _wheel = transform.Find(Brouette.WheelName); return _wheel; } }
        public Transform Bucket { get { if (_bucket == null) _bucket = transform.Find(Brouette.BucketName); return _bucket; } }
        float _next;
        void OnEnable()
        {
            Brouette.Barrows.Add(this);
            lastUse = Time.realtimeSinceStartup;
            try { Recepteur r = GetComponent<Recepteur>(); if (r != null) Traverse.Create(r).Property("AcceptMultipleResourceType").SetValue(true); } catch { }
        }
        void OnDisable() { Brouette.Barrows.Remove(this); }
        // ---------------------------------------------------------------- contenu montré dans la caisse
        // v0.35.3 (capture du 6/12 : tas énorme posé sur la brouette) : l'affichage de la palette (RecepteurDisplay, tas
        // prévus pour un plateau d'une case) et les cristaux de PaletteCristaux sont coupés ; on pose à la place, DANS la
        // caisse, une petite copie du modèle de chaque objet stocké (jusqu'à 12, en deux couches).
        const int MaxShown = 12;
        string _contentSig = "";
        readonly List<GameObject> _content = new List<GameObject>();
        float _nextContent;
        static readonly Dictionary<string, KeyValuePair<Mesh, Material[]>> _models = new Dictionary<string, KeyValuePair<Mesh, Material[]>>();

        static bool Model(Factory.AssetKey k, out Mesh mesh, out Material[] mats)
        {
            mesh = null; mats = null;
            if (k == null) return false;
            KeyValuePair<Mesh, Material[]> m;
            if (!_models.TryGetValue(k.ToString(), out m))
            {
                try
                {
                    GameObject p = Factory.Exist(k) ? Factory.Peek(k) : null;
                    MeshFilter mf = null; Renderer r = null;
                    if (p != null)
                        foreach (MeshFilter x in p.GetComponentsInChildren<MeshFilter>(true))
                            if (x.sharedMesh != null && x.GetComponent<Renderer>() != null) { mf = x; r = x.GetComponent<Renderer>(); break; }
                    m = mf == null ? new KeyValuePair<Mesh, Material[]>(null, null) : new KeyValuePair<Mesh, Material[]>(mf.sharedMesh, r.sharedMaterials);
                }
                catch { m = new KeyValuePair<Mesh, Material[]>(null, null); }
                _models[k.ToString()] = m;
            }
            mesh = m.Key; mats = m.Value;
            return mesh != null;
        }

        bool Ours(Renderer r)
        {
            if (r == null) return true;
            MeshFilter mf = r.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null && (mf.sharedMesh.name == Brouette.BarrowName || mf.sharedMesh.name == Brouette.WheelName)) return true;
            for (Transform t = r.transform; t != null && t != transform; t = t.parent) if (t.name == Brouette.BucketName) return true;
            return false;
        }

        void RefreshContent()
        {
            // affichage d'origine de la palette, cristaux et halo : coupés
            foreach (var d in GetComponents<Brix.Game.Storage.RecepteurDisplay>()) if (d.enabled) d.enabled = false;
            Type tpc = Fabrique.TypeEntrePlugins("CastleStoryRework.Magique.PaletteCristaux");   // plugin Magique, null s'il est absent
            if (tpc != null) { var pc = GetComponent(tpc); if (pc != null) Destroy(pc); }
            foreach (Light lg in GetComponentsInChildren<Light>(true)) if (lg.enabled) lg.enabled = false;
            // v0.38.4 (retour du 6/12 : le cercle jaune du survol disparaissait aussitôt) : on ne cache plus « tout ce qui
            // n'est pas à nous » (le cercle de survol / sélection est un enfant de la brouette) mais seulement les tas de
            // l'affichage de palette et les objets stockés
            foreach (GameObject g in Fabrique.ElementsAffichage(gameObject))
                if (g != null) foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true)) if (r.enabled && !Ours(r)) r.enabled = false;
            Recepteur stock = GetComponent<Recepteur>();
            if (stock != null)
                foreach (var d in stock.StoredItems)
                {
                    Component c = null;
                    try { c = Traverse.Create(d).Property("GameComponent").GetValue() as Component; } catch { }
                    if (c != null) foreach (Renderer r in c.GetComponentsInChildren<Renderer>(true)) if (r.enabled && !Ours(r)) r.enabled = false;
                }
            Recepteur rec = GetComponent<Recepteur>();
            if (rec == null) return;
            var keys = new List<Factory.AssetKey>();
            foreach (var d in rec.StoredItems) { if (d != null && !Factory.AssetKey.IsNullOrEmpty(d.AssetKey)) keys.Add(d.AssetKey); if (keys.Count >= MaxShown) break; }
            string sig = keys.Count.ToString(); foreach (var k in keys) sig += "," + k.Name;
            if (sig == _contentSig) return;
            _contentSig = sig;
            foreach (GameObject g in _content) if (g != null) Destroy(g);
            _content.Clear();
            Transform bucket = Bucket;
            if (bucket == null || keys.Count == 0) return;
            keys.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));   // même ressource côte à côte
            var rnd = new System.Random(GetInstanceID());
            for (int i = 0; i < keys.Count; i++)
            {
                Mesh mesh; Material[] mats;
                if (!Model(keys[i], out mesh, out mats)) continue;
                int layer = i / 6, slot = i % 6, gx = slot % 2, gz = slot / 2;
                var g = new GameObject("CsrContenuBrouette");
                g.transform.SetParent(bucket, false);
                // caisse intérieure : x ±0,3, z de -0,37 à 0,44 (repère de la caisse), fond à 0
                g.transform.localPosition = new Vector3((gx - 0.5f) * 0.28f + (layer == 1 ? 0.07f : 0f), 0.09f + layer * 0.13f, -0.24f + gz * 0.26f);
                g.transform.localRotation = Quaternion.Euler((float)rnd.NextDouble() * 20f - 10f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 20f - 10f);
                Vector3 size = mesh.bounds.size;
                float big = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                g.transform.localScale = Vector3.one * (big > 0.0001f ? 0.24f / big : 1f);
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterials = mats;
                // le modèle est centré sur son origine : on recale pour qu'il repose au fond
                g.transform.localPosition -= g.transform.localRotation * Vector3.Scale(mesh.bounds.center, g.transform.localScale);
                _content.Add(g);
            }
        }

        void OnDestroy() { foreach (GameObject g in _content) if (g != null) Destroy(g); }

        void Update()
        {
            BrouetteNet.Follow(this);
            if (Time.realtimeSinceStartup >= _nextContent)
            {
                _nextContent = Time.realtimeSinceStartup + 0.5f;
                try { RefreshContent(); } catch (Exception e) { if (!_contentErr) { _contentErr = true; Plugin.Log.LogWarning("[Brouette] contenu : " + e.Message); } }
            }
            if (Time.realtimeSinceStartup < _next) return;
            _next = Time.realtimeSinceStartup + 2f;
            try
            {
                Material w = Fabrique.Bois;
                if (w == null) return;
                foreach (Renderer r in GetComponentsInChildren<Renderer>())
                {
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null && (mf.sharedMesh.name == Brouette.BarrowName || mf.sharedMesh.name == Brouette.WheelName) && r.sharedMaterial != w) r.sharedMaterial = w;
                }
            }
            catch { }
        }
    }

    public class AbriMarqueur : MonoBehaviour
    {
        float _next;
        static bool _volLogged;
        void OnEnable()
        {
            Brouette.Sheds.Add(this);
            if (_volLogged) return;
            _volLogged = true;
            try
            {
                Type vdcT = AccessTools.TypeByName("Brix.Game.Components.Volumes.VolumeDataComponent");
                Component vdc = vdcT == null ? null : GetComponent(vdcT);
                var dict = vdc == null ? null : AccessTools.Property(vdcT, "IndexedVolumetricProperties").GetValue(vdc, null) as System.Collections.IDictionary;
                Plugin.Log.LogInfo("[Brouette] abri posé : " + (dict == null ? "volume ?" : dict.Count + " case(s) occupée(s)") + " (attendu : 2 + 8 avec le mur du fond).");
            }
            catch { }
        }
        void OnDisable() { Brouette.Sheds.Remove(this); }
        void OnDestroy() { Brouette.Sheds.Remove(this); }
        void Update()
        {
            if (Time.realtimeSinceStartup < _next) return;
            _next = Time.realtimeSinceStartup + 2f;
            try
            {
                Material w = Fabrique.Bois;
                if (w == null) return;
                foreach (Renderer r in GetComponentsInChildren<Renderer>())
                {
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null && mf.sharedMesh.name == Brouette.Name && r.sharedMaterial != w) r.sharedMaterial = w;
                }
            }
            catch { }
        }
    }
}

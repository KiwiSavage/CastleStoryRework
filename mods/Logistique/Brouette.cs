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
using Brix.Engine;
using Brix.External.Factories;
using Brix.External.Factories.Templates;
using Brix.Game.AI;
using Brix.Game.AI.KnowledgeSpace;
using Brix.Game.Components;
using Brix.Game.Semantique;
using Brix.Pathfinding;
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
            _prise = 0;
            _presenceCourante = null;   // relecture 0.1.1 : si SearchPathRequest.Work a levé, le postfix n'a pas été appelé
            if (_refusRetirer) RetirerPatchRefus();
            BrouetteTraces.Tick();
            BrouetteNet.Tick();
            SelectionDiag();
            CleanGraphs();
            try { Deplacer.Tick(); } catch (Exception e) { if (_errs++ < 5) Plugin.Log.LogWarning("[Brouette] déplacement : " + e); }
            try { BrouetteOrdres.Tick(); } catch (Exception e) { if (_errs++ < 5) Plugin.Log.LogWarning("[Brouette] ordres de roue : " + e); }   // invité compris (message)
            if (IsGuest) return;
            try { SpawnMissing(); RemoveOrphans(); TickBarrows(); } catch (Exception e) { if (_errs++ < 5) Plugin.Log.LogWarning("[Brouette] suivi : " + e.Message); }
            // relecture : la mesure des marcheurs (journal seulement) ne doit pas interrompre le suivi des brouettes
            try { SampleWalkers(); SpeedLog(); } catch (Exception e) { if (_errs++ < 5) Plugin.Log.LogWarning("[Brouette] mesure des marcheurs : " + e.Message); }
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
                AccepteMelange(rec);   // 0.1.1 : deux ressources
                Plugin.Log.LogInfo("[Brouette] coût : " + before.Replace("\n", ", ") + " → " + rec.BaseCapacity.GetPrintableDescription().Replace("\n", ", "));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] coût : " + (e.InnerException ?? e).Message); }
        }

        // 0.1.1 (journal du 13/12 : « coût : Object reference not set… » pour l'abri et la brouette) : sur un modèle (plan
        // cloné, jamais activé), le setter Recepteur.AcceptMultipleResourceType recalcule les capacités
        // (RegenerateDescriptionsWithExclusions) et lève une NullReferenceException. On écrit directement le champ
        // sérialisé, que Instantiate recopie dans chaque chantier.
        static FieldInfo _melangeF;
        static void AccepteMelange(Recepteur rec)
        {
            if (_melangeF == null) _melangeF = AccessTools.Field(typeof(Recepteur), "_acceptMultipleResouceType");
            if (_melangeF != null) _melangeF.SetValue(rec, true);
            else Plugin.Log.LogWarning("[Brouette] champ Recepteur._acceptMultipleResouceType introuvable : le chantier n'acceptera qu'une sorte de ressource.");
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
        internal static Mesh Build(string name, List<Vector3> v, List<Vector3> n, List<Vector3> unit, List<int> t)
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

        internal static void AddBox(List<Vector3> v, List<Vector3> n, List<Vector3> u, List<int> t, Vector3 at, Quaternion q, Vector3 min, Vector3 max)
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
            // 0.1.1 : repère le vrai rangement (StoreNode → BestRecepteurToStoreInventory) parmi les simples évaluations
            try
            {
                MethodInfo inv = AccessTools.Method(typeof(Labor), "BestRecepteurToStoreInventory");
                if (inv != null)
                {
                    h.Patch(inv, prefix: new HarmonyMethod(typeof(Brouette).GetMethod("PrisePrefix")), postfix: new HarmonyMethod(typeof(Brouette).GetMethod("PrisePostfix")));
                    _priseSuivie = true;
                    Plugin.Log.LogInfo("Patch OK : brouette, rangement réel distingué de l'évaluation des tâches");
                }
                else Plugin.Log.LogWarning("[Brouette] Labor.BestRecepteurToStoreInventory introuvable : l'évaluation des tâches peut encore changer l'état des brouettes.");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] suivi du rangement réel : " + e.Message); }
            // 0.1.2 : ordres du joueur (un ouvrier envoyé s'équiper n'est plus choisi pour vider une brouette)
            try
            {
                MethodInfo so = AccessTools.Method(typeof(Labor), "SendOrder", new[] { typeof(Brix.Game.AI.Task), typeof(Labor.DecisionSource) });
                if (so == null) Plugin.Log.LogWarning("[Brouette] Labor.SendOrder introuvable : les ordres du joueur ne sont pas reconnus.");
                else
                {
                    h.Patch(so, prefix: new HarmonyMethod(typeof(Brouette).GetMethod("SendOrderPrefix")));
                    Plugin.Log.LogInfo("Patch OK : brouette, ordres du joueur reconnus (Labor.SendOrder)");
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] suivi des ordres du joueur : " + e.Message); }
            // 0.1.1 : fin du chantier de la brouette (journal, plans déjà posés, transformation forcée si besoin)
            try
            {
                h.Patch(AccessTools.Method(typeof(Blueprint), "OnReceivedNewItem"), postfix: new HarmonyMethod(typeof(Brouette).GetMethod("PlanRecuPostfix")));
                h.Patch(AccessTools.Method(typeof(Blueprint), "MorphToObject"), prefix: new HarmonyMethod(typeof(Brouette).GetMethod("MorphPrefix")),
                    postfix: new HarmonyMethod(typeof(Brouette).GetMethod("MorphPostfix")),
                    finalizer: new HarmonyMethod(typeof(Brouette).GetMethod("MorphFinalizer")));
                Plugin.Log.LogInfo("Patch OK : brouette, fin du chantier suivie (Blueprint.OnReceivedNewItem, MorphToObject)");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] suivi du chantier de brouette : " + e.Message); }
            // 0.1.2 : coût réécrit sur chaque chantier de brouette, pose et refus journalisés
            try
            {
                h.Patch(AccessTools.Method(typeof(Blueprint), "OnRequested"), postfix: new HarmonyMethod(typeof(Brouette).GetMethod("PlanDemandePostfix")));
                Plugin.Log.LogInfo("Patch OK : brouette, coût du chantier réécrit sur chaque plan posé (Blueprint.OnRequested)");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] coût des chantiers de brouette : " + e.Message); }
            try
            {
                h.Patch(AccessTools.Method(typeof(Blueprint), "StateChange"), postfix: new HarmonyMethod(typeof(Brouette).GetMethod("PlanEtatPostfix")));
                Plugin.Log.LogInfo("Patch OK : brouette, pose du chantier journalisée (Blueprint.StateChange)");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] journal de pose des chantiers : " + e.Message); }
            try
            {
                MethodInfo hrf = AccessTools.Method(typeof(Recepteur), "HasRoomFor", new[] { typeof(GameObject) });
                h.Patch(hrf, postfix: new HarmonyMethod(typeof(Brouette).GetMethod("PlaceRefuseePostfix")));
                _harmony = h; _hasRoomFor = hrf;
                Plugin.Log.LogInfo("Patch OK : brouette, dépôts refusés sur un chantier journalisés (Recepteur.HasRoomFor)");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] journal des dépôts refusés : " + e.Message); }
            // rapport du 18/12 : vie des brouettes, objets posés au sol, contenants vidés (journal seulement)
            BrouetteTraces.Init(h);
            // 0.1.1 : les pousseurs de brouette ne passent pas par les escaliers et rampes
            try
            {
                Type be = AccessTools.Inner(typeof(SearchPathRequest), "BranchEvaluator");
                MethodInfo cc = be == null ? null : AccessTools.Method(be, "CanCross");
                if (cc == null) Plugin.Log.LogWarning("[Brouette] SearchPathRequest.BranchEvaluator.CanCross introuvable : pas d'évitement des escaliers en amont.");
                else
                {
                    int suivies = 0;
                    foreach (string nm in new[] { "Work", "LoopImprovePath" })
                    {
                        MethodInfo w = AccessTools.Method(typeof(SearchPathRequest), nm);
                        if (w == null) continue;
                        h.Patch(w, prefix: new HarmonyMethod(typeof(Brouette).GetMethod("RequetePrefix")), postfix: new HarmonyMethod(typeof(Brouette).GetMethod("RequetePostfix")));
                        suivies++;
                    }
                    if (suivies == 0) Plugin.Log.LogWarning("[Brouette] SearchPathRequest.Work introuvable : pousseurs non reconnus, la brouette sera seulement posée avant l'escalier.");
                    else
                    {
                        h.Patch(cc, postfix: new HarmonyMethod(typeof(Brouette).GetMethod("CanCrossPostfix")));
                        Plugin.Log.LogInfo("Patch OK : brouette, chemins des pousseurs sans escalier (BranchEvaluator.CanCross, " + suivies + " boucle(s) de recherche suivie(s))");
                    }
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] évitement des escaliers : " + e.Message); }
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
            try
            {
                Type roue = AccessTools.TypeByName("RadialLayoutGroup");
                MethodInfo cible = roue == null ? null : AccessTools.Method(roue, "GetTarget");
                _cibleRoueF = roue == null ? null : AccessTools.Field(roue, "pieMenuTarget");
                if (cible == null || _cibleRoueF == null) Plugin.Log.LogWarning("[Brouette] RadialLayoutGroup.GetTarget / pieMenuTarget introuvable : la roue peut demander de sélectionner la brouette.");
                else
                {
                    h.Patch(cible, postfix: new HarmonyMethod(typeof(Brouette).GetMethod("CibleRouePostfix")));
                    Plugin.Log.LogInfo("Patch OK : RadialLayoutGroup.GetTarget (roue d'une brouette non sélectionnée)");
                }
            }
            catch (Exception e) { Plugin.Log.LogError("[Brouette] patch RadialLayoutGroup.GetTarget échoué : " + e.Message); }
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
            BoucherMaillages(bp);
            try
            {
                var rec = bp.GetComponent<Recepteur>();
                if (rec != null && rec.BaseCapacity != null)
                {
                    string before = rec.BaseCapacity.GetPrintableDescription();
                    // 0.1.1 (retour du 13/12 : « le chantier reçoit ses ressources mais ne produit jamais de brouette ») :
                    // le plan copié (palette) n'accepte qu'UNE sorte de ressource ; dès la première planche, sa capacité
                    // restante est réduite aux planches (Recepteur.AddTo → IntersectWith) et le rondin n'a plus de place.
                    CoutPlanBrouette(rec);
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

        // rapport du 18/12 : « Combine mesh instance 1 is null » (x12 dans output_log) après chaque pose de chantier de
        // brouette et après des dépôts. Le contour de survol (Highlight.CombinedMeshFromChildren) réserve une case par
        // MeshFilter des enfants mais ne remplit que celles dont le sharedMesh existe ; Mesh.CombineMeshes signale alors
        // chaque case vide. Le plan copié de la palette garde des MeshFilter sans maillage : on leur donne un maillage
        // vide partagé (un triangle dégénéré, invisible), sur le modèle et sur chaque chantier posé. Hypothèse tirée de
        // l'IL du jeu, non vérifiée en jeu : si la ligne reste, la cause est ailleurs (rien n'est cassé pour autant).
        static Mesh _maillageVide;
        static Mesh MaillageVide()
        {
            if (_maillageVide == null)
            {
                _maillageVide = new Mesh();
                _maillageVide.name = "CsrMaillageVide";
                _maillageVide.vertices = new Vector3[3];
                _maillageVide.triangles = new[] { 0, 1, 2 };
                _maillageVide.hideFlags = HideFlags.DontUnloadUnusedAsset;
            }
            return _maillageVide;
        }
        static int BoucherMaillages(GameObject go)
        {
            int n = 0;
            if (go == null) return 0;
            foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
                if (mf != null && mf.sharedMesh == null) { mf.sharedMesh = MaillageVide(); n++; }
            if (n > 0 && Jrn("maillages-vides", 3)) Plugin.Log.LogInfo("[Brouette] chantier de brouette : " + n + " MeshFilter sans maillage rempli(s) d'un maillage vide (contour de survol).");
            return n;
        }

        // ---------------------------------------------------------------- 0.1.1 : fin du chantier de la brouette
        // Le jeu transforme le plan en objet quand son Recepteur est plein (Blueprint.OnReceivedNewItem, hôte seulement).
        // Pour un plan de brouette : on journalise ce qu'il contient, on corrige les plans déjà posés (sauvegardes faites
        // avec l'ancien modèle à une seule ressource) et, si les 4 matériaux sont là sans que le plan soit « plein »,
        // on force la transformation.
        const int CoutBrouette = 4;   // 3 planches + 1 rondin (CreateBarrowBp)
        static readonly Dictionary<int, float> _morphes = new Dictionary<int, float>();
        static bool EstPlanBrouette(Blueprint bp) { return bp != null && _barrowKey != null && _barrowKey.Equals(bp.BlueprintResult); }

        public static void PlanRecuPostfix(Blueprint __instance)
        {
            try
            {
                if (!NetworkServer.active || !EstPlanBrouette(__instance) || !__instance.gameObject.activeInHierarchy) return;
                Recepteur rec = __instance.GetComponent<Recepteur>();
                if (rec == null) return;
                if (!rec.AcceptMultipleResourceType)
                {
                    rec.AcceptMultipleResourceType = true;
                    rec.ResetDescriptions();
                    if (Jrn("plan-melange", 10)) Plugin.Log.LogInfo("[Brouette] plan de brouette posé avec l'ancien modèle : il accepte maintenant planches et rondin ensemble.");
                }
                BoucherMaillages(__instance.gameObject);
                int n = rec.StoredItems.Count;
                bool plein = rec.IsFull();
                if (Jrn("plan-recu", 30)) Plugin.Log.LogInfo("[Brouette] chantier de brouette : " + n + "/" + CoutBrouette + " matériau(x) (" + rec.ContentDescription.GetPrintableDescription().Replace("\n", ", ").Replace("Brix.Game.AI.", "") + ")" + (plein ? ", complet" : "") + ".");
                if (plein || n < CoutBrouette) return;
                int id = __instance.GetInstanceID();
                float now = Time.realtimeSinceStartup, t;
                if (_morphes.TryGetValue(id, out t) && now - t < 5f) return;
                if (_morphes.Count > 16) _morphes.Clear();   // entrées oubliées (plan détruit sans transformation)
                _morphes[id] = now;
                Plugin.Log.LogWarning("[Brouette] chantier de brouette avec ses " + n + " matériaux mais pas « plein » pour le jeu (reste " + rec.CurrentCapacity.GetPrintableDescription().Replace("\n", ", ").Replace("Brix.Game.AI.", "") + ") : transformation forcée.");
                __instance.MorphToObject();
            }
            catch (Exception e) { if (Jrn("plan-err", 5)) Plugin.Log.LogWarning("[Brouette] chantier de brouette : " + (e.InnerException ?? e).Message); }
        }

        // 0.1.2 (retour du 13/12 : « la brouette n'est jamais construite », aucune ligne « chantier de brouette ») : le coût
        // (3 planches + 1 rondin) et le mélange de ressources n'étaient écrits que sur le MODÈLE du plan. La capacité est
        // une Description dont le dictionnaire (DicoAdjectif) n'est resérialisé par Unity que s'il n'est pas « préchargé » :
        // copié de la palette, il l'est, et chaque chantier sorti de la réserve (Instantiate) peut retrouver le coût de la
        // palette. On réécrit donc le coût et le mélange sur CHAQUE chantier (Blueprint.OnRequested), on journalise sa pose
        // et les dépôts refusés.
        static Type _adjT; static object _adjPlanche, _adjRondin; static MethodInfo _descClear;
        static void CoutPlanBrouette(Recepteur rec)
        {
            if (_adjT == null)
            {
                _adjT = AccessTools.TypeByName("Brix.Game.AI.Adjectif");
                _adjPlanche = AccessTools.Field(_adjT, "plankBlock").GetValue(null);
                _adjRondin = AccessTools.Field(_adjT, "woodBlock").GetValue(null);
            }
            object desc = rec.BaseCapacity;
            if (_descClear == null) _descClear = AccessTools.Method(desc.GetType(), "Clear");
            _descClear.Invoke(desc, null);
            Fabrique.DescSet(desc, _adjPlanche, 3);
            Fabrique.DescSet(desc, _adjRondin, 1);
            AccepteMelange(rec);
            // dictionnaire non « préchargé » : resérialisé si le modèle est recopié
            // relecture 0.1.2 : propriétés cherchées une seule fois (chaque plan posé passait par la réflexion)
            try
            {
                if (!_dicoCherche)
                {
                    _dicoCherche = true;
                    _dicoProp = AccessTools.Property(desc.GetType(), "DicoAdjectif");
                    if (_dicoProp == null) Plugin.Log.LogWarning("[Brouette] Description.DicoAdjectif introuvable : le coût du chantier de brouette peut revenir à celui de la palette.");
                }
                object d = _dicoProp == null ? null : _dicoProp.GetValue(desc, null);
                if (d == null) return;
                if (!_preCherche)
                {
                    _preCherche = true;
                    _preProp = AccessTools.Property(d.GetType(), "Preloaded");
                    if (_preProp == null) Plugin.Log.LogWarning("[Brouette] DicoAdjectif.Preloaded introuvable : le coût du chantier de brouette peut revenir à celui de la palette.");
                }
                if (_preProp != null && (bool)_preProp.GetValue(d, null)) _preProp.SetValue(d, false, null);
            }
            catch { }
        }
        static PropertyInfo _dicoProp, _preProp; static bool _dicoCherche, _preCherche;

        static readonly HashSet<int> _plansBrouette = new HashSet<int>();   // Recepteur des chantiers de brouette (refus)
        static readonly Dictionary<int, PlacementFlags> _etatsPlans = new Dictionary<int, PlacementFlags>();   // dernier état journalisé
        static readonly List<Blueprint> _plansPoses = new List<Blueprint>();   // chantiers de brouette posés (double création)
        static int _refus;

        public static void PlanDemandePostfix(Blueprint __instance)
        {
            try
            {
                if (!EstPlanBrouette(__instance)) return;
                Recepteur rec = __instance.GetComponent<Recepteur>();
                if (rec == null || rec.BaseCapacity == null) return;
                CoutPlanBrouette(rec);
                rec.ResetDescriptions();
                if (_plansBrouette.Count > 64) _plansBrouette.Clear();
                _plansBrouette.Add(rec.GetInstanceID());
            }
            catch (Exception e) { if (Jrn("plan-cout-err", 5)) Plugin.Log.LogWarning("[Brouette] coût du chantier de brouette : " + (e.InnerException ?? e).Message); }
        }

        static string Desc(Description d) { return d == null ? "?" : d.GetPrintableDescription().Replace("\n", ", ").Replace("Brix.Game.AI.", ""); }

        public static void PlanEtatPostfix(Blueprint __instance)
        {
            try
            {
                if (!EstPlanBrouette(__instance) || (__instance.State & PlacementFlags.placed) == 0) return;
                Recepteur rec = __instance.GetComponent<Recepteur>();
                if (rec == null) return;
                if (!_plansBrouette.Contains(rec.GetInstanceID())) { CoutPlanBrouette(rec); rec.ResetDescriptions(); _plansBrouette.Add(rec.GetInstanceID()); }
                BoucherMaillages(__instance.gameObject);
                Vector3 p = __instance.transform.position;
                // rapport du 18/12 : cinq lignes « chantier posé » au même endroit. StateChange est rappelé à chaque
                // changement d'état du même plan (le reste passe de 3 à 0 sans matériau stocké : c'est un seul chantier) ;
                // la ligne porte maintenant l'identifiant du plan et son état, et n'est écrite que si cet état change. Un
                // second plan de brouette (autre identifiant) à moins d'1 m est signalé : ce serait une vraie double création.
                int id = __instance.GetInstanceID();
                PlacementFlags etat = __instance.State;
                PlacementFlags avant;
                if (_etatsPlans.TryGetValue(id, out avant) && avant == etat) return;
                if (_etatsPlans.Count > 64) _etatsPlans.Clear();
                _etatsPlans[id] = etat;
                string autre = null;
                for (int i = _plansPoses.Count - 1; i >= 0; i--)
                {
                    Blueprint b = _plansPoses[i];
                    if (b == null || !b.gameObject.activeInHierarchy) { _plansPoses.RemoveAt(i); continue; }
                    if (b != __instance && (b.transform.position - p).sqrMagnitude < 1f) autre = b.GetInstanceID().ToString();
                }
                if (!_plansPoses.Contains(__instance)) { if (_plansPoses.Count >= 32) _plansPoses.RemoveAt(0); _plansPoses.Add(__instance); }
                string ligne = "[Brouette] chantier de brouette " + id + " posé à " + Pos(p) + " (état " + etat + ") : coût " + Desc(rec.BaseCapacity) + " ; reste " + Desc(rec.CurrentCapacity) + " ; plusieurs ressources " + (rec.AcceptMultipleResourceType ? "oui" : "NON") + " ; " + rec.StoredItems.Count + " matériau(x) déjà là"
                    + (autre != null ? " ; DOUBLE : le chantier de brouette " + autre + " est déjà au même endroit." : ".");
                if (autre != null) Plugin.Log.LogWarning(ligne);
                else if (Jrn("plan-pose", 30)) Plugin.Log.LogInfo(ligne);
            }
            catch (Exception e) { if (Jrn("plan-pose-err", 5)) Plugin.Log.LogWarning("[Brouette] pose du chantier de brouette : " + (e.InnerException ?? e).Message); }
        }

        // appelé très souvent pour tous les contenants : sortie immédiate sauf refus sur un chantier de brouette
        public static void PlaceRefuseePostfix(Recepteur __instance, GameObject o, bool __result)
        {
            if (__result || _plansBrouette.Count == 0 || _refus >= 5 || __instance == null) return;
            if (!_plansBrouette.Contains(__instance.GetInstanceID())) return;
            try
            {
                _refus++;
                Plugin.Log.LogInfo("[Brouette] chantier de brouette : dépôt refusé (" + _refus + "/5) de « " + (o == null ? "?" : o.name) + " » ; reste " + Desc(__instance.CurrentCapacity) + " ; contenu " + Desc(__instance.ContentDescription) + " ; plusieurs ressources " + (__instance.AcceptMultipleResourceType ? "oui" : "NON") + " (où finit l'objet : ligne dans 5 s et 30 s).");
                BrouetteTraces.SuivreRefus(o, __instance.transform.position);
            }
            catch { }
            if (_refus >= 5) _refusRetirer = true;   // relecture 0.1.2 : patch retiré par Tick (pas depuis le postfix lui-même)
        }

        // relecture 0.1.2 : HasRoomFor est appelé très souvent pour tous les contenants ; après les 5 lignes de journal,
        // le postfix ne sert plus à rien : il est retiré (seulement lui, les autres patchs de cette méthode restent)
        static Harmony _harmony; static MethodInfo _hasRoomFor; static bool _refusRetirer;
        static void RetirerPatchRefus()
        {
            _refusRetirer = false;
            if (_harmony == null || _hasRoomFor == null) return;
            try
            {
                _harmony.Unpatch(_hasRoomFor, typeof(Brouette).GetMethod("PlaceRefuseePostfix"));
                _hasRoomFor = null;
                Plugin.Log.LogInfo("[Brouette] journal des dépôts refusés terminé (5 lignes) : patch de Recepteur.HasRoomFor retiré.");
            }
            catch (Exception e) { _hasRoomFor = null; Plugin.Log.LogWarning("[Brouette] retrait du patch Recepteur.HasRoomFor : " + e.Message); }
        }

        // rapport du 18/12 : « brouette construite à (0, 0, 0) », et des ouvriers qui livrent encore au chantier sans y
        // voir de brouette. MorphToObject détruit le plan (SafeNetworkDestroy, retour à la réserve) avant la fin : sa
        // position n'est plus lisible dans le postfix. Le préfixe la relève ; le postfix journalise le chantier, la brouette
        // créée et son identifiant, et fixe la place de la brouette au chantier (une copie sortie de la réserve peut garder
        // la place d'une vie antérieure, champs non sérialisés).
        public static void MorphPrefix(Blueprint __instance, out Vector3 __state)
        {
            __state = Vector3.zero;
            try { if (__instance != null) __state = __instance.transform.position; } catch { }
        }

        static string Pos(Vector3 p) { return "(" + p.x.ToString("0") + ", " + p.y.ToString("0") + ", " + p.z.ToString("0") + ")"; }

        public static void MorphPostfix(Blueprint __instance, GameObject __result, Vector3 __state)
        {
            try
            {
                if (!EstPlanBrouette(__instance)) return;
                _morphes.Remove(__instance.GetInstanceID());
                if (__result == null) { Plugin.Log.LogWarning("[Brouette] chantier de brouette terminé à " + Pos(__state) + " mais aucun objet créé."); return; }
                Transform t = __result.transform;
                float ecart = Vector3.Distance(t.position, __state);
                BrouetteObjet b = __result.GetComponent<BrouetteObjet>();
                if (b != null) { b.home = null; b.hasHomePos = true; b.homePos = __state; b.homeRot = t.rotation; }
                string ligne = "[Brouette] Brouette " + (b != null ? b.GetInstanceID() : __result.GetInstanceID()) + " construite : chantier à " + Pos(__state)
                    + ", objet créé à " + Pos(t.position) + " (écart " + ecart.ToString("0.0") + " m)"
                    + (b != null ? ", sa place est le chantier." : ", SANS composant de brouette.");
                if (ecart > 2f || b == null) Plugin.Log.LogWarning(ligne); else Plugin.Log.LogInfo(ligne);
            }
            catch (Exception e) { if (Jrn("morph-err", 5)) Plugin.Log.LogWarning("[Brouette] journal de construction : " + e.Message); }
        }

        public static void MorphFinalizer(Blueprint __instance, Exception __exception)
        {
            if (__exception == null) return;
            try { if (EstPlanBrouette(__instance)) Plugin.Log.LogError("[Brouette] échec de la création de la brouette : " + __exception); } catch { }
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
            try { Recepteur rec = go.GetComponent<Recepteur>(); if (rec != null) AccepteMelange(rec); } catch { }   // relecture 0.1.1 : champ direct, comme SetCost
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
                    if (Jrn("apparition", 8)) Plugin.Log.LogInfo("[Brouette] brouette posée à côté de l'abri (" + Barrows.Count + "/" + wanted + ").");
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

        // v0.38.12 : test du menu en roue qui concerne la brouette ou la palette (Sel / Hover / If)
        // 0.1.1 (journal du 13/12 : « Hover: Palette → non » ×47) : seuls les tests réussis sont notés, 30 au plus
        public static void MenuTestPostfix(object __0, object __1, bool __result)
        {
            if (!__result) return;
            string kind = __0 as string, arg = __1 as string;
            if (arg == null || !(arg.Contains("Brouette") || arg.Contains("Palette") || arg.Contains("ActorIsMine") || arg.Contains("Stockpile"))) return;
            if (!Jrn("menu-oui", 30)) return;
            Plugin.Log.LogInfo("[Brouette] menu en roue : " + kind + ": " + arg + " → " + (__result ? "oui" : "non"));
        }

        // 0.2.3 : clic droit sur une partie de la brouette (planche, chargement) : la cible de la roue devient la brouette
        // elle-même, car Condition_TargetIsMine et les ordres de stockage ne lisent la faction et le Recepteur que sur
        // l'objet visé, pas sur ses parents.
        static FieldInfo _cibleRoueF;
        public static void CibleRouePostfix()
        {
            try
            {
                object o = _cibleRoueF.GetValue(null);
                Component c = o as Component;
                GameObject go = c != null ? c.gameObject : o as GameObject;
                if (go == null) return;
                BrouetteObjet b = go.GetComponentInParent<BrouetteObjet>();
                if (b == null) return;
                _cibleRoueF.SetValue(null, b.gameObject);
                if (Jrn("cible-roue", 10)) Plugin.Log.LogInfo("[Brouette] clic droit : cible de la roue « " + go.name + " » → brouette « " + b.name + " ».");
            }
            catch (Exception e) { if (Jrn("cible-roue-err", 1)) Plugin.Log.LogWarning("[Brouette] cible de la roue : " + e.Message); }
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
        // 0.1.2 : colonie d'un objet (null si inconnue) ; propriété cherchée une fois (ordre « Vider », rare)
        static PropertyInfo _facP; static bool _facLooked;
        internal static object FactionDe(GameObject go)
        {
            try
            {
                if (_affT == null) _affT = AccessTools.TypeByName("Brix.Game.Components.AffiliationComponent");
                if (!_facLooked) { _facLooked = true; _facP = _affT == null ? null : AccessTools.Property(_affT, "faction"); }
                if (_facP == null || go == null) return null;
                Component a = go.GetComponent(_affT);
                return a == null ? null : _facP.GetValue(a, null);
            }
            catch { return null; }
        }

        internal static void CopyFaction(GameObject from, GameObject to)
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
                    _bvt = AccessTools.TypeByName("Brix.Game.Components.BaseVoxelTransform");   // 0.1.1 : vrai espace de noms (l'ancien nom faisait avertir HarmonyX et la position voxel n'était jamais mise à jour)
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
            try { return r.HasRoomForSomeOf(l.gameObject); } catch { }   // relecture : méthode publique, appel direct sans tableau d'arguments
            return !r.IsFull();
        }
        // 0.1.2 : place pour une partie de ce que porte l'ouvrier (Recepteur.HasRoomForSomeOf), aussi lu par les wagons
        internal static bool PlacePour(Recepteur r, Labor l)
        {
            if (r == null || l == null) return false;
            try { return r.HasRoomForSomeOf(l.gameObject); } catch { }   // relecture : méthode publique, appel direct sans tableau d'arguments
            return !r.IsFull();
        }
        static bool IsFull(BrouetteObjet b) { Recepteur r = Rec(b); return r == null || r.IsFull(); }
        // 0.1.1 (retour : « les bricktrons ne déchargent jamais les brouettes ») : copie de palette, la brouette n'est
        // presque jamais « pleine » au sens du jeu ; on la vide dès qu'elle atteint le seuil réglé (Brouette.SeuilVidage)
        static bool Plein(BrouetteObjet b) { return Plein(b, Count(b)); }
        // n = Count(b) déjà calculé dans la même image
        static bool Plein(BrouetteObjet b, int n)
        {
            int s = Plugin.SeuilBrouette == null ? 12 : Plugin.SeuilBrouette.Value;
            return (s > 0 && n >= s) || IsFull(b);
        }
        static int Count(BrouetteObjet b) { Recepteur r = Rec(b); return r == null ? 0 : r.StoredItems.Count; }

        internal static bool IsPushing(Labor l)
        {
            if (l == null || Barrows.Count == 0) return false;
            foreach (BrouetteObjet b in Barrows)
                if (b != null && b.owner == l && Pousse(b.state)) return true;
            return false;
        }

        internal static BrouetteObjet OwnedBy(Labor l) { foreach (BrouetteObjet b in Barrows) if (b != null && b.owner == l) return b; return null; }

        // ---------------------------------------------------------------- où ranger : la brouette quand c'est utile
        public static void BestPostfix(Labor __instance, ref GameObject __result)
        {
            try
            {
                Labor l = __instance;
                // 0.2.2 (relecture) : ni brouette proposée ni attribuée à un ouvrier qui tient sa position (Indisponible)
                if (l == null || l.Profession == null || !l.Profession.IsWorker() || !Carrying(l) || Ouvriers.Indisponible(l)) return;
                BrouetteObjet b = OwnedBy(l);
                float now = Time.realtimeSinceStartup;
                // 0.1.1 : le jeu appelle aussi cette méthode pour ÉVALUER des goals (CleanUpGoal, StorableGoal, ateliers…),
                // plusieurs fois par image. Seul le vrai rangement (StoreNode → BestRecepteurToStoreInventory) peut changer
                // l'état de la brouette ; une simple évaluation ne fait que proposer la brouette comme destination.
                bool prise = !_priseSuivie || _prise > 0;
                if (__result != null && !_foreignLogged && __result.GetComponent<BrouetteObjet>() != null && __result.GetComponent<BrouetteObjet>().owner != l)
                { _foreignLogged = true; Plugin.Log.LogWarning("[Brouette] le jeu propose une brouette comme stockage général à " + l.name + " (à corriger)."); }
                Vector3 p = l.transform.position;
                // 0.1.1 : pendant un vidage ou un déchargement, ce qu'il porte va au stockage, jamais dans la brouette
                if (b != null && (b.state == BrouetteObjet.Etat.VaVider || b.state == BrouetteObjet.Etat.Vidage || b.state == BrouetteObjet.Etat.Dechargement))
                {
                    if (__result == b.gameObject && b.storage != null) __result = b.storage;
                    return;
                }
                if (b != null)
                {
                    // il la ramenait à l'abri en passant mais il a du travail : il la laisse là
                    if (b.state == BrouetteObjet.Etat.Rapatrie) { if (prise) { Park(b); _ordreRecu.Remove(l); b.owner = null; b.state = BrouetteObjet.Etat.Libre; b.lastUse = now; } return; }
                    if (b.state == BrouetteObjet.Etat.Poussee) { if (!prise) return; Park(b); }   // il ramasse la ressource suivante : il pose la brouette
                    if (b.state == BrouetteObjet.Etat.Cherche && HasRoom(b, l)) { __result = b.gameObject; return; }
                    if (b.state == BrouetteObjet.Etat.Posee)
                    {
                        if (prise && b.pendingSince > 0f && now - b.pendingSince > 45f) { Free(b, "rangement impossible (chemin ?)"); return; }
                        if (!b.unload && !Plein(b) && HasRoom(b, l) && Vector3.Distance(p, b.transform.position) < 30f)
                        {
                            if (prise) { b.lastUse = now; if (b.pendingSince <= 0f) b.pendingSince = now; }
                            __result = b.gameObject; return;
                        }
                        // 0.1.1 : pleine (seuil atteint) : il range ailleurs comme d'habitude ; le vidage au stockage est
                        // confié à un ouvrier libre par TickBarrows (TenterVidage), plus par ce choix de rangement
                    }
                    return;
                }
                if (!prise || __result == null) return;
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
                if (Jrn("va-chercher", 30)) Plugin.Log.LogInfo("[Brouette] " + l.name + " va chercher une brouette à " + bd.ToString("0") + " m (stockage à " + d.ToString("0") + " m).");
            }
            catch (Exception e) { if (_errs++ < 5) Plugin.Log.LogWarning("[Brouette] choix du rangement : " + e.Message); }
        }
        // 0.1.1 : profondeur d'appel du vrai rangement (remise à zéro à chaque image, au cas où une exception sauterait le postfix)
        static int _prise;
        static bool _priseSuivie;
        public static void PrisePrefix() { _prise++; }
        public static void PrisePostfix() { if (_prise > 0) _prise--; }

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
                    if (b != null && b.owner == l && Pousse(b.state)) { __result = false; return; }
            }
            catch { }
        }

        static void Park(BrouetteObjet b) { Park(b, true); }
        static void Park(BrouetteObjet b, bool echec)
        {
            Labor l = b.owner;
            ShowHeld(b, false);
            b.unload = false;   // 0.1.1 : posée, elle n'est plus « à vider » par l'ancien chemin (plus jamais remis à faux avant)
            if (l == null) return;
            // 0.1.1 : vidage interrompu en chemin (échelle, escalier, action) : l'ouvrier reprend son travail, nouvel essai
            // plus tard. Relecture : compté comme un échec (le stockage est peut-être inaccessible avec une brouette), sauf
            // quand l'ouvrier est simplement libéré (Free : métier changé, ouvrier parti).
            if (b.state == BrouetteObjet.Etat.Vidage || b.state == BrouetteObjet.Etat.VaVider) EchecVidage(b, "interrompu en chemin", echec);
            PoserPres(b, l);
            b.state = BrouetteObjet.Etat.Posee; b.lastUse = Time.realtimeSinceStartup; b.pendingSince = 0f; b.hasFlat = false; b.trail.Clear();
            Rolling(b, false, true);
            Sound(b.gameObject, "Bricktron_Drop");
            PlayAnim(b, l, DumpKeys, "pose");
            Speed(l, false);
            if (Jrn("pose", 30)) Plugin.Log.LogInfo("[Brouette] " + l.name + " pose sa brouette près de son travail.");
        }

        // 0.1.1 (retour du 13/12 : brouette posée sur les marches) : jamais sur une case d'escalier. Si la place à sa
        // droite ou sa propre case est une marche : l'autre côté, sinon le dernier palier (flatPos), sinon le dernier point
        // du chemin mémorisé hors escalier ; en dernier recours, à côté de lui comme avant.
        // Relecture 0.1.1 : chaque place essayée doit aussi être libre (ni mur ni vide : PlaceLibre).
        static void PoserPres(BrouetteObjet b, Labor l)
        {
            Transform t = l.transform;
            Vector3 at = t.position + t.right * 0.9f + t.forward * 0.3f;
            at.y = t.position.y;
            Quaternion rot = Quaternion.LookRotation(-t.right, Vector3.up);
            bool surMarche = StairUnder(t.position);
            if (surMarche || !PlaceLibre(at) || Etroite(Case(at)))
            {
                Vector3 autre = t.position - t.right * 0.9f + t.forward * 0.3f;
                autre.y = t.position.y;
                Vector3 plat = b.flatPos; plat.y = b.flatY;
                string ou = null;
                Vector3 voisine; Quaternion rotV;
                if (!surMarche && PlaceLibre(autre) && !Etroite(Case(autre))) { at = autre; rot = Quaternion.LookRotation(t.right, Vector3.up); ou = "de l'autre côté"; }
                else if (CaseVoisine(b, l, out voisine, out rotV)) { at = voisine; rot = rotV; ou = "sur une case plate voisine, hors de son chemin"; }
                else if (b.hasFlat && PlaceLibre(plat))
                {
                    at = plat;
                    Vector3 dir = b.flatDir; dir.y = 0f; if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
                    rot = Quaternion.LookRotation(dir.normalized, Vector3.up); ou = "au dernier palier";
                }
                else
                {
                    for (int i = b.trail.Count - 1; i >= 0; i--)
                    {
                        if (!PlaceLibre(b.trail[i])) continue;
                        at = b.trail[i];
                        // dans le sens de la marche (du point précédent vers celui-ci), comme au pied de l'escalier
                        Vector3 dir = i > 0 ? b.trail[i] - b.trail[i - 1] : b.flatDir; dir.y = 0f;
                        if (dir.sqrMagnitude < 1e-4f) dir = b.flatDir; dir.y = 0f;
                        if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
                        rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                        ou = "au dernier point plat de son chemin"; break;
                    }
                }
                if (Jrn("pose-escalier", 20)) Plugin.Log.LogInfo("[Brouette] " + l.name + (surMarche ? " est sur une marche" : " n'a pas de place libre à côté de lui") + " : brouette posée " + (ou ?? "à côté de lui (aucun point plat connu)") + ".");
            }
            Place(b.gameObject, at, rot);
        }

        // rapport du 18/12 (« pas de place libre à côté de lui : … aucun point plat connu », fréquent) : avant le palier et
        // le chemin mémorisé, on cherche une case voisine (à 1 puis 2 cases, même hauteur, puis une marche plus bas ou plus
        // haut) qui soit libre (PlaceLibre), pas un passage d'une case de large (Etroite), pas sur son chemin (prochaine
        // case, derniers points mémorisés) ; on garde la plus dégagée (le plus de voisines libres), puis la plus proche.
        // Au plus 24 cases x 3 hauteurs testées, seulement quand la place à côté de lui ne va pas.
        static bool CaseVoisine(BrouetteObjet b, Labor l, out Vector3 at, out Quaternion rot)
        {
            at = Vector3.zero; rot = Quaternion.identity;
            try
            {
                Vector3 p = l.transform.position;
                XYZ c0 = Case(p);
                XYZ suivante = c0; bool aSuivante = false;
                try { Locomotion4 loco = l.GetComponent<Locomotion4>(); if (loco != null) { suivante = loco.PositionNext; aSuivante = true; } } catch { }
                int meilleur = -1; float md = float.MaxValue; XYZ choix = c0;
                for (int r = 1; r <= 2 && meilleur < 0; r++)
                    for (int dy = 0; dy <= 2; dy++)
                    {
                        int y = c0.y + (dy == 0 ? 0 : dy == 1 ? -1 : 1);
                        for (int dx = -r; dx <= r; dx++)
                            for (int dz = -r; dz <= r; dz++)
                            {
                                if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r) continue;   // seulement l'anneau r
                                XYZ c = new XYZ(c0.x + dx, y, c0.z + dz);
                                if (aSuivante && c.x == suivante.x && c.z == suivante.z && Math.Abs(c.y - suivante.y) <= 1) continue;
                                Vector3 centre = new Vector3(c.x + 0.5f, c.y, c.z + 0.5f);
                                if (!PlaceLibre(centre) || Etroite(c) || SurChemin(b, centre)) continue;
                                int libres = VoisinesLibres(c);
                                float d = dx * dx + dz * dz + (dy == 0 ? 0f : 0.5f);
                                if (libres > meilleur || (libres == meilleur && d < md)) { meilleur = libres; md = d; choix = c; }
                            }
                        if (meilleur >= 0) break;   // même hauteur d'abord, puis une marche plus bas, puis plus haut
                    }
                if (meilleur < 0) return false;
                at = new Vector3(choix.x + 0.5f, choix.y, choix.z + 0.5f);
                Vector3 dir = at - p; dir.y = 0f;
                if (dir.sqrMagnitude < 1e-4f) dir = l.transform.forward;
                rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                return true;
            }
            catch { return false; }
        }

        // case marchable au sens de la brouette : vide, sol plein dessous (plus léger que PlaceLibre, pour les voisines)
        static bool Marchable(int x, int y, int z)
        {
            return !Brix.Engine.Voxel.IsFull(new XYZ(x, y, z)) && Brix.Engine.Voxel.IsFull(new XYZ(x, y - 1, z));
        }

        // passage d'une case de large : murs (ou vide) des deux côtés, en x ou en z
        static bool Etroite(XYZ c)
        {
            try
            {
                bool x = !Marchable(c.x - 1, c.y, c.z) && !Marchable(c.x + 1, c.y, c.z);
                bool z = !Marchable(c.x, c.y, c.z - 1) && !Marchable(c.x, c.y, c.z + 1);
                return x || z;
            }
            catch { return false; }
        }

        static int VoisinesLibres(XYZ c)
        {
            int n = 0;
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                    if ((dx != 0 || dz != 0) && Marchable(c.x + dx, c.y, c.z + dz)) n++;
            return n;
        }

        // à moins de 0,8 m d'un des 8 derniers points mémorisés de son chemin
        static bool SurChemin(BrouetteObjet b, Vector3 centre)
        {
            int fin = b.trail.Count, debut = Math.Max(0, fin - 8);
            for (int i = debut; i < fin; i++)
            {
                Vector3 d = b.trail[i] - centre;
                if (Math.Abs(d.y) < 1.2f && d.x * d.x + d.z * d.z < 0.64f) return true;
            }
            return false;
        }

        // relecture 0.1.1 : place où garer une brouette : case libre (pas dans un mur), sol plein dessous (pas dans le
        // vide) et pas une marche. Même découpage en cases que StairUnder (Case).
        static bool PlaceLibre(Vector3 at)
        {
            if (StairUnder(at)) return false;
            try
            {
                XYZ c = Case(at);
                if (Brix.Engine.Voxel.IsFull(c) || !Brix.Engine.Voxel.IsFull(new XYZ(c.x, c.y - 1, c.z))) return false;
                // 0.1.2 (retour du 13/12 : brouette garée dans un stockage) : ni structure ni stockage sur la case
                return !Brix.Game.Components.Volumes.VolumeRegistry.HasVolumesWithPropertyAt(c, Brix.Game.Components.Volumes.VProperty.occupy);
            }
            catch { return false; }
        }

        static bool Pousse(BrouetteObjet.Etat e)
        {
            return e == BrouetteObjet.Etat.Poussee || e == BrouetteObjet.Etat.Retour || e == BrouetteObjet.Etat.Rapatrie || e == BrouetteObjet.Etat.Deplace || e == BrouetteObjet.Etat.Vidage;
        }

        static void Free(BrouetteObjet b, string why)
        {
            if (b.owner != null) { Speed(b.owner, false); if (_ordreRecu.Count > 0) _ordreRecu.Remove(b.owner); }
            if (Pousse(b.state)) Park(b, false);
            else if (b.state == BrouetteObjet.Etat.VaVider) EchecVidage(b, why, false);
            else if (b.state == BrouetteObjet.Etat.Dechargement) ArretDechargement(b, why, false);
            ShowHeld(b, false); StopAnim(b); Rolling(b, false, true);
            // v0.38.9 : on ne renverse plus le contenu sur place : un ouvrier viendra la vider au stockage (Unload)
            b.unload = false; b.lastUse = Time.realtimeSinceStartup;
            if (Jrn("liberee", 30)) Plugin.Log.LogInfo("[Brouette] brouette de " + (b.owner == null ? "?" : b.owner.name) + " libérée : " + why + ".");
            if (b.moveProject != null || b.state == BrouetteObjet.Etat.VaChercher || b.state == BrouetteObjet.Etat.Deplace) Deplacer.Restore(b);
            b.owner = null; b.state = BrouetteObjet.Etat.Libre; b.storage = null;
        }

        // 0.1.1 (retour du 13/12 : « un archer pousse une brouette ») : seul isActiveAndEnabled était vérifié ; un ouvrier
        // changé en archer, chevalier… gardait sa brouette. Elle est posée sur place et libérée (contenu gardé : un ouvrier
        // libre viendra la vider). Appelé chaque image pour chaque brouette tenue : pas d'allocation hors du cas rare.
        // 0.1.2 (journal du 13/12, 18:12 : « Esope n'est plus ouvrier (Builder) ») : le joueur avait envoyé Esope s'équiper en
        // archer ; en chemin il restait « ouvrier » (le métier vient des outils portés) et Dispo lui confiait un vidage, que
        // l'arc reçu interrompait. Désormais : un ordre du joueur en cours exclut l'ouvrier de tout vidage (Dispo) et, reçu
        // pendant un vidage, libère la brouette ; le journal donne le vrai métier (Occupation) et non la classe Profession
        // (toujours « Builder ») ; cette libération n'est plus annoncée comme un « vidage interrompu ».
        // Relecture 0.1.2 : l'ordre libère la brouette dans tous les états où il la tient (Tenue), pas seulement au vidage.
        internal static bool PlusOuvrier(BrouetteObjet b, Labor l)
        {
            bool ordre = false;
            BrouetteObjet ob;
            if (_ordreRecu.Count > 0 && _ordreRecu.TryGetValue(l, out ob))
            {
                _ordreRecu.Remove(l);
                ordre = ob == b && Tenue(b.state);   // relecture 0.1.2 : seulement la brouette qu'il avait au moment de l'ordre
            }
            // 0.2.2 : « Tenir sa position » donné pendant qu'il tient la brouette : elle est posée et libérée, sans ordre de
            // marche ni reprise de son ancien travail (Restore ferait Hire : il quitterait sa position)
            bool tient = !ordre && TientPosition(l, "[Brouette]");
            if (!ordre && !tient && EstOuvrier(l)) return false;
            if (ordre || tient) b.moveProject = null;   // ne pas le renvoyer à son ancien travail par-dessus l'ordre du joueur (Restore)
            if (tient) AnnulerMarche(l, "[Brouette]");   // relecture : il marchait sur notre ordre (VaVider, VaChercher) : il s'arrête
            string metier = Metier(l);
            string nom = l.name;
            bool tenue = Pousse(b.state);
            // relecture 0.1.1 : il portait une charge de la brouette vers le stockage : elle y revient avant qu'il parte
            if (b.state == BrouetteObjet.Etat.Dechargement && b.videPhase == 1 && Carrying(l)) StoreInto(b, l);
            _liberation = true;
            try { Free(b, ordre ? "ordre du joueur" : tient ? "tient sa position" : "devenu " + metier); }   // Free pose la brouette sur place (Park) si elle était poussée
            finally { _liberation = false; }
            ShowHeld(b, false);
            if (Jrn("plus-ouvrier", 20)) Plugin.Log.LogInfo("[Brouette] " + nom + (ordre ? " a reçu un ordre du joueur (" + metier + ")" : tient ? " tient sa position" : " n'est plus ouvrier (" + metier + ")") + " : brouette " + (tenue ? "posée sur place et " : "") + "libérée, elle sera confiée à un autre ouvrier (" + Count(b) + " objet(s) dedans).");
            return true;
        }

        static bool EnVidage(BrouetteObjet.Etat e)
        {
            return e == BrouetteObjet.Etat.VaVider || e == BrouetteObjet.Etat.Vidage || e == BrouetteObjet.Etat.Dechargement;
        }

        // relecture 0.1.2 : états où l'ouvrier est engagé avec sa brouette (poussée, retour, rapatriement, déplacement,
        // vidage) : un ordre du joueur reçu là libère la brouette (avant : vidage seulement, et en Deplace les relances
        // MoveTo écrasaient l'ordre). Cherche et Posee restent gérés par « parti ailleurs » / « plus utilisée ».
        static bool Tenue(BrouetteObjet.Etat e)
        {
            return Pousse(e) || EnVidage(e) || e == BrouetteObjet.Etat.VaChercher;
        }

        // ouvrier au sens du jeu (outils d'ouvrier : Profession.IsWorker) ET métier courant « Builder » (champ simple,
        // passe à Archer… dès que l'arme est prise)
        internal static bool EstOuvrier(Labor l)
        {
            Profession pr = l.Profession;
            if (pr == null || !pr.IsWorker()) return false;
            if (Ouvriers.EstExclu(l)) return false;   // 0.1.2 : ouvrier écarté par un autre plugin (point d'extension de l'IA)
            Occupation oc = l.Occupation;
            return oc == null || oc.CurrentJob == Occupation.Job.Builder;
        }

        // vrai métier, pour le journal seulement (cas rares) : occupation / métier d'après les outils
        static string Metier(Labor l)
        {
            try
            {
                Occupation oc = l.Occupation;
                if (oc == null) return "sans métier";
                return oc.CurrentOccupation + "/" + oc.CurrentJob;
            }
            catch { return "?"; }
        }

        // ---------------------------------------------------------------- 0.1.2 : ordres du joueur
        // Labor.SendOrder(tâche, User) : ordre du joueur (les chantiers envoient Project). Nos propres ordres de marche et
        // de rangement passent aussi par là avec la source User : ils sont donnés sous _ordreInterne et ignorés.
        static bool _ordreInterne, _liberation;
        // 0.2.3 (retour : « vider la brouette sans voir les flèches bleues de déplacement ») : marches du vidage données
        // sans l'icône de déplacement (marche ou course) que la tâche du jeu affiche sur l'ouvrier ; null = pas d'icône,
        // valeur que le jeu remet lui-même à la fin de chaque travail (Labor : HasFinishedWork → CurrentIconKey = null)
        static bool _sansIcone;
        static readonly Dictionary<Labor, Brix.Game.AI.Task> _tachesJoueur = new Dictionary<Labor, Brix.Game.AI.Task>();
        // ouvrier → brouette qu'il tenait quand l'ordre est arrivé (lu par PlusOuvrier, retiré dans Free et FinVidage)
        static readonly Dictionary<Labor, BrouetteObjet> _ordreRecu = new Dictionary<Labor, BrouetteObjet>();

        public static void SendOrderPrefix(Labor __instance, Brix.Game.AI.Task task, Labor.DecisionSource source)
        {
            try
            {
                if (__instance == null || source != Labor.DecisionSource.User) return;
                if (_ordreInterne)
                {
                    // 0.2.2 (relecture) : nos propres ordres (marche, rangement) sont retenus pour pouvoir les annuler si
                    // l'ouvrier passe en « Tenir sa position » en cours de route (AnnulerMarche)
                    if (_marches.Count > 64) _marches.Clear();   // Bricktrons disparus
                    _marches[__instance] = task;
                    if (_sansIcone && task != null) task.IconKey = null;
                    return;
                }
                if (_tachesJoueur.Count > 256) _tachesJoueur.Clear();   // Bricktrons disparus
                _tachesJoueur[__instance] = task;
                BrouetteObjet b = OwnedBy(__instance);
                if (b != null && Tenue(b.state))
                {
                    if (_ordreRecu.Count > 64) _ordreRecu.Clear();
                    _ordreRecu[__instance] = b;
                }
            }
            catch { }
        }

        // un ordre du joueur est en cours (tâche courante ou en attente) ; l'entrée est oubliée quand il est terminé
        internal static bool OrdreJoueur(Labor l)
        {
            if (_tachesJoueur.Count == 0) return false;
            Brix.Game.AI.Task t;
            if (!_tachesJoueur.TryGetValue(l, out t)) return false;
            if (t != null && (ReferenceEquals(l.CurrentTask, t) || ReferenceEquals(l.PendingTask, t))) return true;
            _tachesJoueur.Remove(l);
            return false;
        }

        internal static void OrdreInterne(bool v) { _ordreInterne = v; }

        // 0.2.2 (relecture) : dernier ordre interne (marche de Deplacer.MoveTo, rangement) donné à chaque ouvrier
        static readonly Dictionary<Labor, Brix.Game.AI.Task> _marches = new Dictionary<Labor, Brix.Game.AI.Task>();
        // Annule notre dernier ordre s'il est encore en attente ou en cours, sans ordre du joueur (qui changerait son
        // autonomie) ni AbortWorkSignal (qui annulerait tout son travail) : comme le jeu quand une nouvelle instruction
        // arrive (BaseLabor : CurrentTask.TaskCancelled.Invoke), signal propre à la tâche, pris en compte si elle est
        // interruptible (Task.CanInterrupt).
        internal static void AnnulerMarche(Labor l, string prefixe)
        {
            Brix.Game.AI.Task t;
            if (l == null || _marches.Count == 0 || !_marches.TryGetValue(l, out t)) return;
            _marches.Remove(l);
            if (t == null) return;
            if (ReferenceEquals(l.PendingTask, t)) l.PendingTask = null;
            else if (ReferenceEquals(l.CurrentTask, t) && t.TaskCancelled != null) t.TaskCancelled.Invoke(TaskResult.ProjectCancelledTask);
            else return;
            Plugin.Log.LogInfo(prefixe + " " + l.name + " tient sa position : sa marche est annulée.");
        }

        // 0.2.2 (retour du 20/12/2026 : « en demandant de ne pas bouger à côté d'une brouette, il a foncé dessus ») : un
        // Bricktron en « Tenir sa position » (AutonomyStatus.HoldingPosition) garde le projet d'inactivité, si bien que Dispo
        // le jugeait libre ; nos ordres de marche (Deplacer.MoveTo, source User) passaient ensuite par Labor.SendOrder
        // comme un ordre du joueur. Il n'est plus jamais choisi automatiquement (vidage, déplacement, retour à la place,
        // wagon). Test de l'IA (Ouvriers.TientPosition) ; une ligne de journal par Bricktron. Appelé souvent : sans
        // allocation hors de la ligne de journal (préfixe passé en littéral).
        // Relecture : un ensemble par système ([Brouette], [Rails]) ; l'identifiant est retiré quand il quitte ce mode, pour
        // qu'un nouveau « Tenir sa position » soit de nouveau écrit dans le journal.
        static readonly HashSet<int> _tientJrn = new HashSet<int>(), _tientJrnRails = new HashSet<int>();
        internal static bool TientPosition(Labor l, string prefixe)
        {
            HashSet<int> jrn = prefixe == "[Rails]" ? _tientJrnRails : _tientJrn;
            if (!Ouvriers.TientPosition(l))
            {
                if (jrn.Count > 0 && l != null) jrn.Remove(l.GetInstanceID());
                return false;
            }
            if (jrn.Count > 256) jrn.Clear();   // Bricktrons disparus
            if (jrn.Add(l.GetInstanceID())) Plugin.Log.LogInfo(prefixe + " " + l.name + " tient sa position : ignoré.");
            return true;
        }

        // invité d'une partie à plusieurs (l'hôte pilote les brouettes) ; en solo, ni serveur ni client actif ne compte
        internal static bool IsGuest { get { return NetworkClient.active && !NetworkServer.active; } }

        // ---------------------------------------------------------------- 0.1.2 : ordres de la roue (BrouetteOrdres, hôte)
        // « Laisser ici » : sa place devient l'endroit où elle est. Poussée (ou en route) : posée sur place et son ouvrier
        // libéré (Free : Park/PoserPres) ; posée près d'un ouvrier qui la remplit : il la garde.
        // Relecture 0.1.2 : pendant un vidage (VaVider, Vidage, Dechargement), Free laissait l'objet en main de l'ouvrier,
        // Restore écrasait son ordre et le vidage repartait 20 s plus tard : le vidage se termine d'abord, seul le point de
        // retour change (la brouette y revient ensuite). Ailleurs, Free sous _liberation, comme PlusOuvrier.
        internal static void OrdreLaisser(BrouetteObjet b)
        {
            Transform t = b.transform;
            if (EnVidage(b.state))
            {
                b.home = null; b.hasHomePos = true; b.homePos = t.position; b.homeRot = t.rotation;
                Vector3 q = t.position;
                Plugin.Log.LogInfo("[Brouette] Brouette " + b.GetInstanceID() + " : point de retour changé (" + q.x.ToString("0") + "," + q.y.ToString("0") + "," + q.z.ToString("0") + "), vidage en cours terminé d'abord.");
                return;
            }
            if (b.owner != null && (Tenue(b.state) || b.state == BrouetteObjet.Etat.Cherche))
            {
                _liberation = true;
                try { Free(b, "laissée ici (ordre du joueur)"); }
                finally { _liberation = false; }
            }
            b.home = null; b.hasHomePos = true; b.homePos = t.position; b.homeRot = t.rotation;
            Vector3 p = t.position;
            Plugin.Log.LogInfo("[Brouette] Brouette " + b.GetInstanceID() + " : laissée ici (" + p.x.ToString("0") + "," + p.y.ToString("0") + "," + p.z.ToString("0") + ").");
        }

        // « Vider » : vidage au stockage sans attendre le seuil ni les 20 s (viderForce, lu par TickBarrows). Un ouvrier qui
        // la remplit finit son dépôt (Dispo exige les mains vides) ; son propre ouvrier n'est attendu que 5 s, puis un
        // autre ouvrier libre est cherché. Renvoie le message à afficher : 0 aucun, 1 « vide », 2 « aucun stockage ».
        // Relecture 0.1.2 : l'ouvrier qui sert à tester les stockages est de la colonie de la brouette (ou de son abri).
        internal static int OrdreVider(BrouetteObjet b)
        {
            int n = Count(b);
            if (n == 0) { Plugin.Log.LogInfo("[Brouette] Brouette " + b.GetInstanceID() + " : vidage demandé, mais elle est vide."); return 1; }
            if (EnVidage(b.state)) { Plugin.Log.LogInfo("[Brouette] Brouette " + b.GetInstanceID() + " : vidage demandé, déjà en cours (ignoré)."); return 0; }
            float now = Time.realtimeSinceStartup;
            Labor w = b.owner;
            if (w == null)
            {
                object fac = FactionDe(b.gameObject);
                if (fac == null && b.home != null) fac = FactionDe(b.home.gameObject);
                foreach (Labor x in _workers)
                    if (x != null && x.isActiveAndEnabled && EstOuvrier(x) && (fac == null || Equals(FactionDe(x.gameObject), fac))) { w = x; break; }
            }
            bool place = w == null || Stockage(b, w) != null;
            b.viderForce = true;
            b.videProchain = 0f;
            float att = now - (VidageAttenteOuvrier - 5f);
            if (b.videDemande <= 0f || b.videDemande > att) b.videDemande = att;
            Plugin.Log.LogInfo("[Brouette] Brouette " + b.GetInstanceID() + " : vidage demandé (" + n + " objets" + (place ? "" : ", aucun stockage avec de la place pour l'instant") + ").");
            return place ? 0 : 2;
        }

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
                if (w == null || w.Profession == null || !w.Profession.IsWorker() || OwnedBy(w) != null || Carrying(w) || Ouvriers.EstExclu(w)) continue;
                Vector3 wp = w.transform.position, q;
                if (Vector3.Distance(wp, bp) > 2.5f || !_walkPrev.TryGetValue(w, out q)) continue;
                Vector3 v = wp - q; v.y = 0f;
                if (v.sqrMagnitude < 0.0001f || Vector3.Dot(v.normalized, toShed) < 0.6f || CurrentAction(w) != null) continue;
                if (TientPosition(w, "[Brouette]")) continue;   // 0.2.2 : « Tenir sa position » (testé en dernier : journal)
                b.owner = w; if (s != null) b.home = s; b.state = BrouetteObjet.Etat.Rapatrie; b.target = bay; b.targetRot = rot;
                Speed(w, true);
                b.lastUse = now; b.still = 0f; b.lastPos = wp; b.hasPrev = false;
                PlayAnim(b, w, TakeKeys, "prise");
                Sound(b.gameObject, "Bricktron_PickUp_TwoHanded");
                if (Jrn("rapatrie", 40)) Plugin.Log.LogInfo("[Brouette] " + w.name + " ramène en passant une brouette à sa place.");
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

        // ---------------------------------------------------------------- 0.1.1 : vidage au stockage
        // Retour : « les bricktrons ne déchargent jamais les brouettes ». Avant, l'ouvrier prenait UN objet (Transaction.Take)
        // en espérant que le choix de rangement le fasse ensuite pousser la brouette (état Retour) ; l'évaluation des goals
        // remettait l'état à zéro et la brouette restait pleine. Désormais l'hôte pilote tout : une brouette chargée (seuil
        // atteint, ou 20 s sans dépôt) est confiée à son ouvrier dès qu'il est libre à côté, sinon (après 30 s) à un ouvrier
        // libre proche. Il va la chercher (VaVider), la pousse jusqu'au stockage le plus proche qui a de la place (Vidage ;
        // Knowledge.ClosestStorageWithRoomFor, sinon recherche du plugin), la gare à côté, puis la décharge charge par
        // charge (Dechargement : Transaction.Take puis ordre du jeu « ranger dans »). Pas de stockage avec de la place :
        // délai croissant (SansPlace). Échec (ouvrier jamais arrivé, stockage jamais atteint, brouette posée en chemin,
        // charge jamais rangée) : délai croissant (Echec) ; après 2 échecs vers le même stockage, il est retenu
        // inaccessible 5 min et un autre est choisi ; après 5 échecs de suite, abandon propre (brouette garée, pleine,
        // libérée, nouvel essai dans 5 min). Le contenu n'est jamais déposé au sol par le vidage.
        const float VidageDelaiDepot = 20f, VidageAttenteOuvrier = 30f;
        const int VidageEssaisMax = 5, EchecsParStockage = 2;
        const float DureeInaccessible = 300f;

        // 0.1.2 (fiche brouette-menu) : en mode « Attendre qu'elle soit pleine » (roue), la règle des 20 s est ignorée
        static bool BesoinVidage(BrouetteObjet b, int n, float now)
        {
            return n > 0 && (Plein(b, n) || (!BrouetteOrdres.Attend(b) && now - b.lastUse > VidageDelaiDepot));
        }

        // vraiment libre : ouvrier, mains vides, sans action, sans autre brouette et sans travail (projet d'inactivité).
        // Relecture 0.1.1 : vaut aussi pour le propriétaire, pour ne pas le détourner quand il marche vers un chantier.
        static bool Dispo(Labor w, BrouetteObjet b)
        {
            if (w == null || !w.isActiveAndEnabled || !EstOuvrier(w) || OrdreJoueur(w) || Carrying(w) || CurrentAction(w) != null) return false;
            BrouetteObjet o = OwnedBy(w);
            if (o != null && o != b) return false;
            if (!Deplacer.IsIdleProject(Deplacer.Projet(w))) return false;
            return !TientPosition(w, "[Brouette]");   // 0.2.2 : « Tenir sa position » (projet d'inactivité, mais pas libre ; testé en dernier : journal)
        }

        // ouvrier sans travail (projet d'inactivité), les mains vides, le plus proche
        static Labor OuvrierLibre(BrouetteObjet b, float max)
        {
            Vector3 bp = b.transform.position;
            Labor best = null; float bd = max;
            foreach (Labor w in _workers)
            {
                if (OwnedBy(w) != null || !Dispo(w, b)) continue;
                float d = Vector3.Distance(w.transform.position, bp);
                if (d < bd) { bd = d; best = w; }
            }
            return best;
        }

        // appelée par TickBarrows (hôte) pour une brouette posée (owner = son ouvrier) ou libre (owner = null)
        static bool TenterVidage(BrouetteObjet b, Labor owner, float now)
        {
            if (now < b.videProchain) return false;
            if (b.videDemande <= 0f) b.videDemande = now;
            if (owner != null && Dispo(owner, b) && Vector3.Distance(owner.transform.position, b.transform.position) < 10f && Vider(b, owner, now, "son ouvrier"))
                return true;
            // relecture 0.1.1 : propriétaire indisponible : test au plus toutes les 0,5 s (Dispo coûte cher)
            if (owner != null && now - b.videDemande < VidageAttenteOuvrier) { b.videProchain = now + 0.5f; return false; }
            b.videProchain = now + 5f;   // recherche d'un autre ouvrier : toutes les 5 s au plus
            Labor o = OuvrierLibre(b, owner != null ? 40f : 60f);
            if (o == null || !Vider(b, o, now, owner != null ? "ouvrier libre, le sien est occupé" : "ouvrier libre")) return false;
            if (owner != null && owner != o) Speed(owner, false);
            return true;
        }

        static GameObject Stockage(BrouetteObjet b, Labor w)
        {
            Recepteur r = Rec(b);
            if (r == null) return null;
            // 0.1.1 : le premier objet n'a peut-être plus de place nulle part (pierres) alors que les suivants en ont
            // (planches) : on essaie jusqu'à 4 sortes d'objets différentes
            IGameComponent prec = null;
            int essais = 0;
            foreach (var d in r.StoredItems)
            {
                if (d == null || d.GameComponent == null) continue;
                IGameComponent item = d.GameComponent;
                if (prec != null && prec.GameObject != null && item.GameObject != null && prec.GameObject.name == item.GameObject.name) continue;
                prec = item;
                GameObject g = StockagePour(b, w, item);
                if (g != null) return g;
                if (++essais >= 4) break;
            }
            return null;
        }

        static GameObject StockagePour(BrouetteObjet b, Labor w, IGameComponent item)
        {
            GameObject g = null;
            try
            {
                Knowledge k = Knowledge.Instance;
                IGameComponent gc = k == null ? null : k.ClosestStorageWithRoomFor(w, item, w.faction);
                g = gc == null ? null : gc.GameObject;
            }
            catch (Exception e) { if (Jrn("stockage-err", 3)) Plugin.Log.LogWarning("[Brouette] recherche du stockage : " + e.Message); }
            // rapport du 18/12 : ni brouette ni chantier (plan copié d'une palette, avec un Recepteur) comme cible de vidage
            if (g != null && g.GetComponent<BrouetteObjet>() == null && g.GetComponent<Blueprint>() == null && !EstVoieOuWagon(g) && !Inaccessible(g)) return g;
            return StockageScan(b, w, item.GameObject);   // le jeu propose une brouette (copie de palette) ou rien : on cherche nous-mêmes
        }

        static Recepteur[] _recScan; static float _recScanAt = -100f;
        static GameObject StockageScan(BrouetteObjet b, Labor w, GameObject item)
        {
            float now = Time.realtimeSinceStartup;
            if (_recScan == null || now - _recScanAt > 10f) { _recScan = UnityEngine.Object.FindObjectsOfType<Recepteur>(); _recScanAt = now; }
            Vector3 bp = b.transform.position;
            GameObject best = null; float bd = float.MaxValue;
            foreach (Recepteur r in _recScan)
            {
                try
                {
                    if (r == null || !r.isActiveAndEnabled || r.Fonction != FonctionDeContenant.entrepot || r.GetComponent<BrouetteObjet>() != null || r.GetComponent<Blueprint>() != null || EstVoieOuWagon(r.gameObject)) continue;
                    if (r.faction != w.faction || item == null || Inaccessible(r.gameObject) || !r.HasRoomFor(item)) continue;
                    float d = Vector3.Distance(r.transform.position, bp);
                    if (d < bd) { bd = d; best = r.gameObject; }
                }
                catch { }
            }
            return best;
        }

        // stockages qu'un pousseur n'a pas pu atteindre (escalier, échelle, trop loin) : instance → fin de l'exclusion
        static readonly Dictionary<int, float> _inaccessibles = new Dictionary<int, float>();
        // 0.1.1 (retour du 13/12 : Esope bloqué 150 s dans l'escalier vers le même stockage) : stockage qu'un pousseur n'a
        // pas pu atteindre à cause d'un escalier ou d'une échelle, retenu dès le premier abandon ; il reste permis pour le
        // déchargement à la main (_mainLibre, pendant TickDechargement) : un Bricktron sans brouette monte les marches.
        static readonly Dictionary<int, float> _sansBrouette = new Dictionary<int, float>();
        static bool _mainLibre;
        static bool Inaccessible(GameObject g)
        {
            if (g == null) return false;
            if (Exclu(_inaccessibles, g)) return true;
            return !_mainLibre && Exclu(_sansBrouette, g);
        }
        static bool Exclu(Dictionary<int, float> d, GameObject g)
        {
            if (d.Count == 0) return false;
            float fin;
            int id = g.GetInstanceID();
            if (!d.TryGetValue(id, out fin)) return false;
            if (Time.realtimeSinceStartup < fin) return true;
            d.Remove(id);
            return false;
        }

        // pas de stockage avec de la place : délai croissant (15 s, 30 s, 45 s… jusqu'à 3 min), remis à zéro dès qu'une
        // charge est rangée (retour du 13/12 : « aucun stockage … nouvel essai dans 15 s » en boucle pour 47 et 35 objets)
        static float SansPlace(BrouetteObjet b, float now)
        {
            b.videSansPlace++;
            float d = Mathf.Min(15f * b.videSansPlace, 180f);
            b.videProchain = now + d;
            return d;
        }

        static bool Vider(BrouetteObjet b, Labor w, float now, string who)
        {
            if (!Deplacer.PeutMarcher) return false;
            GameObject sto = Stockage(b, w);
            if (sto == null)
            {
                float d = SansPlace(b, now);
                if (Jrn("vidage-sans-stockage", 10)) Plugin.Log.LogInfo("[Brouette] brouette chargée (" + Count(b) + " objets) : aucun stockage avec de la place pour la vider, nouvel essai dans " + d.ToString("0") + " s (essai " + b.videSansPlace + ").");
                return false;
            }
            object proj = Deplacer.Projet(w);
            b.moveProject = Deplacer.IsIdleProject(proj) ? null : proj;
            b.owner = w; b.storage = sto; b.state = BrouetteObjet.Etat.VaVider; b.videTente = 0;
            b.moveOrderAt = now; b.moveNudge = now; b.still = 0f; b.hasPrev = false; b.lastUse = now;
            Deplacer.MoveTo(w, b.transform.position, true);
            if (Jrn("vidage-ordre", 60)) Plugin.Log.LogInfo("[Brouette] " + w.name + " (" + who + ") va vider une brouette chargée (" + Count(b) + " objets) dans " + sto.name + " (" + Vector3.Distance(b.transform.position, sto.transform.position).ToString("0") + " m)" + (b.moveProject != null ? ", puis reprendra son travail" : "") + ".");
            return true;
        }

        // collider du stockage gardé dans la brouette (relecture 0.1.1 : plus de GetComponentInChildren à chaque image)
        static float DistStockage(BrouetteObjet b, Vector3 p)
        {
            GameObject sto = b.storage;
            if (b.storageColDe != sto) { b.storageColDe = sto; b.storageCol = sto.GetComponentInChildren<Collider>(); }
            Collider c = b.storageCol;
            Vector3 q = c != null ? c.ClosestPointOnBounds(p) : sto.transform.position;
            q.y = p.y;
            return Vector3.Distance(p, q);
        }

        // VaVider : il va à la brouette ; Vidage : il la pousse jusqu'au stockage et la gare à ~1,5 m ; ensuite
        // Dechargement (TickDechargement) : il la décharge charge par charge, avec les gestes du jeu.
        static void TickVidage(BrouetteObjet b, Labor l, Vector3 p, float now)
        {
            if (PlusOuvrier(b, l)) return;
            if (b.storage == null || !b.storage.activeInHierarchy)
            {
                b.storage = Stockage(b, l);
                if (b.storage == null) { float d = SansPlace(b, now); FinVidage(b, l, now); if (Jrn("vidage-sans-stockage", 10)) Plugin.Log.LogInfo("[Brouette] stockage disparu ou plein en chemin : nouvel essai dans " + d.ToString("0") + " s."); return; }
            }
            if (b.state == BrouetteObjet.Etat.VaVider)
            {
                if (Vector3.Distance(p, b.transform.position) < 2.5f)
                {
                    if (Carrying(l)) StoreInto(b, l);
                    b.state = BrouetteObjet.Etat.Vidage; b.still = 0f; b.lastPos = p; b.hasPrev = false; b.moveNudge = now - 2f; b.moveOrderAt = now;   // relecture 0.1.1 : première relance à 2 s, puis toutes les 4 s
                    Speed(l, true);
                    PlayAnim(b, l, TakeKeys, "prise");
                    Sound(b.gameObject, "Bricktron_PickUp_TwoHanded");
                    Deplacer.MoveTo(l, b.storage.transform.position, true);
                }
                else if (now - b.moveOrderAt > 90f) { EchecVidage(b, "ouvrier jamais arrivé à la brouette", true); FinVidage(b, l, now); }
                else if (now - b.moveNudge > 8f) { b.moveNudge = now; Deplacer.MoveTo(l, b.transform.position, true); }
                return;
            }
            Push(b, l);
            ShowHeld(b, true);
            if ((p - b.lastPos).sqrMagnitude < 0.0025f) b.still += Time.deltaTime; else { b.still = 0f; b.lastPos = p; }
            if (DistStockage(b, p) < DistanceGarage)
            {
                // 0.1.2 (retour du 13/12 : « le déchargement ne se voit pas ») : garée à côté de lui (PoserPres : ~0,9 m
                // sur le côté, case libre hors structure et stockage), donc à 3-4 m du stockage : les allers-retours se voient
                PoserPres(b, l);
                CommencerDechargement(b, l, now);
                if (Jrn("vidage-garee", 40)) Plugin.Log.LogInfo("[Brouette] " + l.name + " gare la brouette près de " + b.storage.name + " et la décharge (" + b.videObjets + " objets).");
                return;
            }
            // 0.1.1 (journal du 13/12 : Esope à 0,02 m/s pendant 150 s dans l'escalier) : immobile 4 s malgré le nouvel
            // ordre de marche donné à 2 s, SUR une marche ou devant une marche : la brouette est garée au dernier point plat
            // et il décharge à la main d'ici. Relecture : ailleurs (foule, chemin long à calculer), on ne gare pas : relances
            // et délai de 150 s comme avant (l'échelle est traitée avant, dans TickBarrows).
            if (b.still > 4f && (StairUnder(p) || StairAhead(l, p))) { GarerEtDecharger(b, l, now, "immobile " + b.still.ToString("0") + " s sur ou devant une marche, " + UnderNames(p)); return; }
            if (now - b.moveOrderAt > 150f) { EchecVidage(b, "stockage trop long à atteindre", true); FinVidage(b, l, now); }
            else if (b.still > 2f && now - b.moveNudge > 4f) { b.moveNudge = now; Deplacer.MoveTo(l, b.storage.transform.position, true); }
        }

        // brouette posée (par l'appelant) : passage au déchargement charge par charge
        static void CommencerDechargement(BrouetteObjet b, Labor l, float now)
        {
            Rolling(b, false, true); ShowHeld(b, false); Speed(l, false);
            Sound(b.gameObject, "Bricktron_Drop");
            PlayAnim(b, l, DumpKeys, "pose");
            b.state = BrouetteObjet.Etat.Dechargement; b.videPhase = 0; b.videPhaseAt = now; b.videDebut = now;
            b.videCharges = 0; b.videObjets = Count(b); b.videTente = 0; b.moveNudge = now;
            b.trail.Clear(); b.hasFlat = false;
        }

        // 0.1.1 : vidage arrêté en chemin (escalier, échelle, pousseur immobile). Le stockage est retenu « sans brouette »
        // dès ce premier abandon (DureeInaccessible) ; la brouette est garée hors des marches (at, ou PoserPres si at est
        // nul) ; si le stockage est à moins de 40 m, l'ouvrier la décharge à la main depuis là (TickDechargement : ses
        // charges peuvent monter l'escalier), sinon échec compté et la brouette reste garée, pleine.
        // Relecture : 40 m en distance 3D (DistStockage ne compte que l'horizontale : un stockage en haut d'une tour
        // compte aussi la hauteur à monter).
        const float DechargeMainMax = 40f;
        static float DistStockage3D(BrouetteObjet b, Vector3 p)
        {
            GameObject sto = b.storage;
            if (b.storageColDe != sto) { b.storageColDe = sto; b.storageCol = sto.GetComponentInChildren<Collider>(); }
            Vector3 q = b.storageCol != null ? b.storageCol.ClosestPointOnBounds(p) : sto.transform.position;
            return Vector3.Distance(p, q);
        }
        static void GarerEtDecharger(BrouetteObjet b, Labor l, float now, string why)
        { GarerEtDecharger(b, l, now, why, false, Vector3.zero, Quaternion.identity); }
        static void GarerEtDecharger(BrouetteObjet b, Labor l, float now, string why, bool avecPlace, Vector3 at, Quaternion rot)
        {
            GameObject sto = b.storage;
            if (sto != null)
            {
                _sansBrouette[sto.GetInstanceID()] = now + DureeInaccessible;
                if (Jrn("sans-brouette", 20)) Plugin.Log.LogInfo("[Brouette] " + sto.name + " retenu inaccessible avec une brouette pendant " + DureeInaccessible.ToString("0") + " s (" + why + ") : déchargement à la main seulement.");
            }
            DiagImmobile(b, l, now);   // relecture 0.1.1 : position et blocs sous ses pieds au moment de garer
            if (avecPlace) Place(b.gameObject, at, rot); else PoserPres(b, l);
            float dist = sto == null ? float.MaxValue : DistStockage3D(b, b.transform.position);
            if (dist <= DechargeMainMax)
            {
                CommencerDechargement(b, l, now);
                if (Jrn("vidage-main", 30)) Plugin.Log.LogInfo("[Brouette] " + l.name + " gare la brouette (" + why + ") et la décharge à la main vers " + sto.name + " (" + dist.ToString("0") + " m, " + b.videObjets + " objets).");
                return;
            }
            Rolling(b, false, true); ShowHeld(b, false); Speed(l, false);
            Sound(b.gameObject, "Bricktron_Drop");
            b.state = BrouetteObjet.Etat.Posee;   // FinVidage ne la repose pas une seconde fois
            EchecVidage(b, why + ", stockage à " + (sto == null ? "?" : dist.ToString("0") + " m"), true);
            FinVidage(b, l, now);
        }

        // 0.1.1 (retour du 13/12 : « les bricktrons ne déchargent pas, le contenu disparaît d'un coup ») : déchargement
        // visible. Phase 0 : il revient à la brouette, se penche (geste de prise + son), prend une charge (Transaction.Take,
        // objet par objet, tant que ses mains et le stockage choisi ont de la place) ; phase 1 : il la porte au stockage
        // par l'ordre du jeu (DirectOrderProject.AddGoDropInto, animation d'origine). Il recommence jusqu'à ce que la
        // brouette soit vide. Chaque charge choisit son stockage (le plus proche qui a de la place pour cet objet).
        static readonly List<GameObject> _charge = new List<GameObject>(16);
        // 0.1.2 : une charge = ce que tiennent deux mains (~4 objets, avant : jusqu'à 16 d'un coup) ; 1,5 s au moins par
        // phase (prise à la brouette, dépôt au stockage) ; brouette garée à 3-4 m du stockage
        const int ChargeMax = 4;
        const float DureePhaseMin = 1.5f, DistanceGarage = 3.5f;
        static void TickDechargement(BrouetteObjet b, Labor l, Vector3 p, float now)
        {
            if (PlusOuvrier(b, l)) return;
            int n = Count(b);
            if (b.videPhase == 1)
            {
                if (!Carrying(l) && now - b.videPhaseAt > DureePhaseMin)   // 0.1.2 : 1,5 s au moins par phase (geste visible)
                {
                    b.videCharges++; b.videSansPlace = 0; b.videEchecs = 0; b.videEchecsSto = 0;
                    b.videPhase = 0; b.videPhaseAt = now; b.moveNudge = now; b.videTente = 0;
                    if (n > 0) Deplacer.MoveTo(l, b.transform.position, true);
                    return;
                }
                if (now - b.videPhaseAt > 60f)
                {
                    if (b.videTente < 1) { b.videTente++; b.videPhaseAt = now; DeposerDans(l, b.storage); return; }
                    // il n'arrive pas à ranger : la charge revient dans la brouette, nouvel essai plus tard
                    StoreInto(b, l);
                    ArretDechargement(b, "charge jamais rangée dans " + (b.storage == null ? "?" : b.storage.name), true);
                    FinVidage(b, l, now);
                }
                return;
            }
            if (n == 0)
            {
                if (Jrn("vidage-ok", 60)) Plugin.Log.LogInfo("[Brouette] " + l.name + " a déchargé la brouette : " + b.videObjets + " objet(s) en " + b.videCharges + " voyage(s), " + (now - b.videDebut).ToString("0") + " s.");
                b.videEchecs = 0; b.videSansPlace = 0;
                FinVidage(b, l, now);
                return;
            }
            if (now - b.videPhaseAt > 60f) { ArretDechargement(b, "ouvrier jamais revenu à la brouette", true); FinVidage(b, l, now); return; }
            if (Vector3.Distance(p, b.transform.position) > 2.2f)
            {
                if (now - b.moveNudge > 6f) { b.moveNudge = now; Deplacer.MoveTo(l, b.transform.position, true); }
                return;
            }
            if (Carrying(l)) { StoreInto(b, l); return; }   // il portait autre chose : dans la brouette, puis charge suivante
            if (CurrentAction(l) != null) return;
            if (now - b.videPhaseAt < DureePhaseMin) return;   // 0.1.2 : il s'arrête un instant à la brouette avant de se pencher
            _mainLibre = true;   // à la main : les stockages retenus « sans brouette » (escalier) restent permis
            GameObject sto;
            try { sto = Stockage(b, l); } finally { _mainLibre = false; }
            if (sto == null)
            {
                float d = SansPlace(b, now);
                if (Jrn("vidage-sans-stockage", 10)) Plugin.Log.LogInfo("[Brouette] plus de stockage avec de la place : brouette laissée avec " + n + " objet(s), nouvel essai dans " + d.ToString("0") + " s.");
                FinVidage(b, l, now);
                return;
            }
            b.storage = sto;
            int pris = Charger(b, l, sto);
            if (pris == 0)
            {
                ArretDechargement(b, "aucun objet n'a pu être pris (" + n + " restent)", true);
                FinVidage(b, l, now);
                return;
            }
            PlayAnim(b, l, TakeKeys, "prise");
            Sound(l.gameObject, "Bricktron_PickUp");
            b.videCharge = pris;
            b.videPhase = 1; b.videPhaseAt = now; b.videTente = 0;
            DeposerDans(l, sto);
            if (Jrn("vidage-charge", 40)) Plugin.Log.LogInfo("[Brouette] " + l.name + " prend " + pris + " objet(s) dans la brouette pour " + sto.name + " (" + Count(b) + " restent).");
        }

        static MethodInfo _take;
        static int Charger(BrouetteObjet b, Labor l, GameObject sto)
        {
            Recepteur from = Rec(b), mains = l.GetComponent<Recepteur>(), dest = sto.GetComponent<Recepteur>();
            if (from == null || mains == null) return 0;
            int pris = 0;
            try
            {
                if (_tx == null) _tx = AccessTools.Field(typeof(Labor), "transaction");
                object tx = _tx == null ? null : _tx.GetValue(l);
                if (tx == null) return 0;
                if (_take == null) _take = AccessTools.Method(tx.GetType(), "Take", new[] { typeof(GameObject), typeof(bool) });
                if (_take == null) return 0;
                _charge.Clear();
                // relecture 0.1.1 : tous les objets sont copiés (Take modifie la liste), on s'arrête à ChargeMax objets PRIS (16 jusqu'à 0.1.1) ;
                // avant, seuls les 16 premiers étaient regardés alors que Stockage cherche plus loin (0 objet pris)
                foreach (var d in from.StoredItems) if (d != null && d.GameComponent != null) _charge.Add(d.GameComponent.GameObject);
                for (int i = 0; i < _charge.Count && pris < ChargeMax; i++)
                {
                    GameObject g = _charge[i];
                    if (g == null || !mains.HasRoomFor(g) || (dest != null && !dest.HasRoomFor(g))) continue;
                    _take.Invoke(tx, new object[] { g, pris == 0 });
                    pris++;
                }
                _charge.Clear();
            }
            catch (Exception e) { if (Jrn("charge-err", 5)) Plugin.Log.LogWarning("[Brouette] prise d'une charge dans la brouette : " + (e.InnerException ?? e).Message); }
            return pris;
        }

        static MethodInfo _dropInto; static bool _dropLooked;
        internal static void DeposerDans(Labor l, GameObject sto)
        {
            try
            {
                if (!_dropLooked)
                {
                    _dropLooked = true;
                    Type dop = AccessTools.TypeByName("Brix.Game.AI.DirectOrderProject");
                    _dropInto = dop == null ? null : AccessTools.Method(dop, "AddGoDropInto", new[] { typeof(Labor), typeof(GameObject) });
                    Plugin.Log.LogInfo("[Brouette] déchargement : ordre « ranger dans » " + (_dropInto != null ? "ok" : "ABSENT (le rangement du jeu prendra le relais)") + ".");
                }
                if (_dropInto != null && sto != null) { _ordreInterne = true; try { _dropInto.Invoke(null, new object[] { l, sto }); } finally { _ordreInterne = false; } }
            }
            catch (Exception e) { if (Jrn("depot-err", 5)) Plugin.Log.LogWarning("[Brouette] ordre de rangement : " + (e.InnerException ?? e).Message); }
        }

        // déchargement interrompu (métier changé, ouvrier bloqué) : le contenu reste dans la brouette, nouvel essai plus
        // tard ; compte = vrai pour un échec (ouvrier jamais revenu, charge jamais rangée, rien de prenable)
        static void ArretDechargement(BrouetteObjet b, string why, bool compte)
        {
            float now = Time.realtimeSinceStartup;
            _abandon = false;
            float d = compte ? Echec(b, now) : (_liberation ? 5f : 20f);
            b.videProchain = Mathf.Max(b.videProchain, now + d);
            if (_liberation && !compte) return;   // 0.1.2 : simple libération (PlusOuvrier l'annonce), autre ouvrier dans 5 s
            if (_abandon) { _abandon = false; return; }   // Echec vient d'annoncer l'abandon : pas de ligne « échec 0/5 »
            if (Jrn("vidage-arret", 30)) Plugin.Log.LogInfo("[Brouette] déchargement arrêté (" + why + ") après " + b.videCharges + " voyage(s), " + Count(b) + " objet(s) restent : nouvel essai dans " + d.ToString("0") + " s" + (compte ? " (échec " + b.videEchecs + "/" + VidageEssaisMax + ")" : "") + ".");
        }

        // échec d'un vidage : l'ouvrier reprend son travail, nouvel essai plus tard ; compte = false pour une simple
        // libération (métier changé, ouvrier parti)
        static void EchecVidage(BrouetteObjet b, string why, bool compte)
        {
            float now = Time.realtimeSinceStartup;
            Deplacer.Restore(b);
            _abandon = false;
            float d = compte ? Echec(b, now) : (_liberation ? 5f : 20f);
            b.storage = null; b.videDemande = 0f;
            b.videProchain = Mathf.Max(b.videProchain, now + d);
            if (_liberation && !compte) return;   // 0.1.2 : simple libération, pas un « vidage interrompu »
            if (_abandon) { _abandon = false; return; }   // relecture du journal du 13/12 : doublon trompeur après l'abandon
            if (Jrn("vidage-echec", 30)) Plugin.Log.LogInfo("[Brouette] vidage " + (compte ? "échoué" : "interrompu") + " (" + why + ")" + (compte ? ", échec " + b.videEchecs + "/" + VidageEssaisMax : "") + " : nouvel essai dans " + d.ToString("0") + " s.");
        }

        // Compte un échec (à appeler avant que b.storage soit effacé) et rend le délai avant le prochain essai : 20, 40, 80,
        // 160 s ; deux échecs de suite vers le même stockage le rendent inaccessible 5 min (un autre sera choisi) ; au
        // 5e échec de suite, abandon propre : brouette laissée garée et pleine, nouvel essai dans 5 min. Jamais de dépôt
        // au sol. Remis à zéro dès qu'une charge est rangée.
        static bool _abandon;   // posé par Echec quand il abandonne (il a déjà écrit la ligne du journal)
        static float Echec(BrouetteObjet b, float now)
        {
            b.videEchecs++;
            GameObject sto = b.storage;
            if (sto != null)
            {
                int id = sto.GetInstanceID();
                if (b.videEchecSto == id) b.videEchecsSto++; else { b.videEchecSto = id; b.videEchecsSto = 1; }
                if (b.videEchecsSto >= EchecsParStockage)
                {
                    _inaccessibles[id] = now + DureeInaccessible;
                    b.videEchecsSto = 0;
                    if (Jrn("stockage-inaccessible", 20)) Plugin.Log.LogInfo("[Brouette] " + sto.name + " retenu inaccessible avec une brouette pendant " + DureeInaccessible.ToString("0") + " s (" + EchecsParStockage + " échecs) : un autre stockage sera choisi.");
                }
            }
            if (b.videEchecs >= VidageEssaisMax)
            {
                b.videEchecs = 0; b.videEchecSto = 0; b.videEchecsSto = 0;
                _abandon = true;
                if (Jrn("vidage-abandon", 20)) Plugin.Log.LogWarning("[Brouette] vidage abandonné après " + VidageEssaisMax + " échecs de suite : brouette laissée garée avec " + Count(b) + " objet(s), nouvel essai dans " + DureeInaccessible.ToString("0") + " s.");
                return DureeInaccessible;
            }
            return Mathf.Min(20f * (1 << (b.videEchecs - 1)), 160f);
        }

        static void FinVidage(BrouetteObjet b, Labor l, float now)
        {
            if (b.state == BrouetteObjet.Etat.Vidage) { PoserPres(b, l); Sound(b.gameObject, "Bricktron_Drop"); }
            ShowHeld(b, false); Rolling(b, false, true); Speed(l, false);
            if (l != null && _ordreRecu.Count > 0) _ordreRecu.Remove(l);
            Deplacer.Restore(b);
            b.owner = null; b.state = BrouetteObjet.Etat.Libre; b.storage = null; b.videDemande = 0f; b.videPhase = 0;
            b.lastUse = now; b.lastCount = Count(b); b.unload = false; b.trail.Clear(); b.hasFlat = false;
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
                if (Jrn("depot-avant-prise", 40)) Plugin.Log.LogInfo("[Brouette] " + l.name + " met ce qu'il porte dans la brouette avant de la prendre (" + (Carrying(l) ? "il porte encore quelque chose" : "mains vides") + ").");
            }
            catch (Exception e) { if (_errs++ < 5) Plugin.Log.LogWarning("[Brouette] dépôt dans la brouette : " + (e.InnerException ?? e).Message); }
        }

        static readonly HashSet<string> RawKinds = new HashSet<string> { "Stones", "RawIron", "OrangeCrystal", "BlueCrystal", "PurifiedBlueCrystal", "WoodBlock", "Plant", "Clay", "Stick" };
        static readonly HashSet<string> NotKinds = new HashSet<string> { "Encombrement", "Granulaire", "Libre", "StoredGeneric", "Solide", "Outil" };
        internal static bool CarriesRawOnly(Labor l)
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

        internal static bool Carrying(Labor l) { Recepteur r = l.GetComponent<Recepteur>(); return r != null && !r.IsEmpty(); }

        // action en cours d'après l'animation jouée (null : il marche, court, tourne ou attend)
        static readonly string[] Moves = { "walk", "run", "idle", "turnonspot", "climbup", "climbdown" };
        // v0.38.11 (retour du 6/12) : pas d'escalier avec une brouette. Le Bricktron monte ou descend (plus de 0,35 de
        // dénivelé depuis le dernier palier) sans animation d'escalade : c'est un escalier ou une rampe. La brouette est
        // posée au dernier palier, au pied ; s'il la ramenait au stockage, il la vide là (les ouvriers montent le tas).
        // Une marche de terrain (animation ClimbUp / ClimbDown) reste permise : le palier repart de la nouvelle hauteur.
        static readonly List<AnimatorClipInfo> _clips = new List<AnimatorClipInfo>(4);
        static bool OnStairs(BrouetteObjet b, Labor l)
        {
            Vector3 p = l.transform.position;
            float now = Time.realtimeSinceStartup;
            // 0.1.2 (journal du 13/12 : brouette dans l'escalier après un saut de position) : un déplacement de plus de 3 m
            // d'une image à l'autre est une téléportation (chargement, correction réseau, sortie d'échelle). Pendant 1 s le
            // dénivelé est ignoré et le palier repart de la nouvelle position.
            // (relevé de plus de 0,5 s : il ne poussait pas entre-temps, ce n'est pas un saut)
            if (b.hasStairPrev && now - b.stairPrevAt < 0.5f && (p - b.stairPrev).sqrMagnitude > 9f)
            {
                b.teleportAt = now;
                b.flatY = p.y; b.flatPos = p; b.flatDir = l.transform.forward; b.hasFlat = true; b.trail.Clear();
                if (Jrn("teleport", 10)) Plugin.Log.LogInfo("[Brouette] " + l.name + " a sauté de " + Vector3.Distance(p, b.stairPrev).ToString("0.0") + " m : dénivelé ignoré pendant 1 s.");
            }
            b.stairPrev = p; b.hasStairPrev = true; b.stairPrevAt = now;
            if (now - b.teleportAt < 1f) { b.flatY = p.y; b.flatPos = p; return false; }
            bool climb = false;
            try
            {
                // relecture 0.1.1 : Animator gardé (AnimateurDe) et liste réutilisée : plus d'allocation à chaque image
                Animator a = AnimateurDe(l);
                if (a != null)
                {
                    a.GetCurrentAnimatorClipInfo(0, _clips);
                    for (int i = 0; i < _clips.Count; i++) { AnimatorClipInfo ci = _clips[i]; if (ci.clip != null && ci.weight > 0.3f && ci.clip.name.IndexOf("climb", StringComparison.OrdinalIgnoreCase) >= 0) climb = true; }
                }
            }
            catch { }
            if (!b.hasFlat) { b.hasFlat = true; b.flatY = p.y; b.flatPos = p; b.flatDir = l.transform.forward; }
            // 0.1.2 : cases lues une seule fois (sous ses pieds, devant lui, sous la brouette elle-même)
            bool stairUnder = StairUnder(p);
            bool devant = StairAhead(l, p);
            bool sousBrouette = StairUnder(b.transform.position);
            if (now >= b.stairDiag && (stairUnder || devant || sousBrouette || climb))
            {
                b.stairDiag = now + 10f;
                if (Jrn("escalier-diag", 30)) Plugin.Log.LogInfo("[Brouette] " + l.name + " : sous la brouette " + UnderNames(b.transform.position) + " (escalier " + (sousBrouette ? "oui" : "non")
                    + "), sous lui escalier " + (stairUnder ? "oui" : "non") + ", devant " + (devant ? "oui" : "non") + ", escalade " + (climb ? "oui" : "non") + ".");
            }
            // 0.1.2 (retour du 13/12 : brouette poussée dans les escaliers) : l'animation d'escalade ne dispense plus de
            // rien sur une case d'escalier (le jeu la joue aussi sur les marches) : l'exemption reste pour les échelles
            // et les marches de terrain seulement.
            // contre-relecture 0.1.2 : la brouette sur une marche ne compte (exemptions d'escalade comprises) qu'avec une
            // marche devant lui ou un dénivelé de 0,15 depuis le palier : sinon il longe un escalier sans le prendre
            sousBrouette = sousBrouette && (devant || Mathf.Abs(p.y - b.flatY) >= 0.15f);
            bool surEscalier = stairUnder || devant || sousBrouette;
            if (climb && !surEscalier) { b.climbSeen = true; return false; }
            // relecture 0.1.1 : après une escalade, le palier ne repart pas d'une marche
            if (b.climbSeen && !surEscalier) { b.climbSeen = false; b.flatY = p.y; b.flatPos = p; return false; }
            b.climbSeen = false;
            float dy = p.y - b.flatY;
            // v0.38.15 (essai en jeu : déclenché sur une simple pente de terrain) : il faut en plus qu'il marche sur une
            // pièce d'escalier ou de rampe posée (objet « …Stair… », « …Ramp… » sous ses pieds)
            // 0.1.1 (retour du 13/12 : brouettes poussées dans les escaliers) : le rayon touchait le terrain voxel
            // (« < Lod 0 », « < MegaVoxels »), jamais une pièce « Stair » : on lit maintenant le type de bloc sous ses pieds
            // et sur la case suivante de son chemin ; une marche devant lui suffit pour poser la brouette AVANT d'y monter.
            // 0.1.1 (journal du 13/12 : Esope coincé sur la première marche, 0,02 m/s pendant 150 s) : la case suivante est
            // lue même quand il est déjà sur une marche, et un pousseur immobile sur une case d'escalier pose sa brouette
            // quel que soit le dénivelé (avant, seul un dénivelé de 0,15 depuis le palier comptait sur une marche).
            // 0.1.2 : la brouette elle-même sur une marche compte comme une marche sous ses pieds
            // relecture 0.1.2 : seulement avec un dénivelé (0,15) ou une marche devant lui ; sinon il marche à plat à côté
            // d'un escalier (la brouette frôle une marche) : ni « marche sous ses pieds », ni règle « immobile sur une marche »
            if (sousBrouette) stairUnder = true;
            if (!stairUnder && !devant && Mathf.Abs(dy) >= 0.35f && _slopeLogs++ < 20) Plugin.Log.LogInfo("[Brouette] dénivelé sans escalier sous " + l.name + " (" + dy.ToString("0.00") + ") : blocs " + UnderNames(p) + ".");
            if (!stairUnder && !devant)
            {
                b.flatPos = p; b.flatY = p.y; b.flatDir = l.transform.forward;
                // chemin parcouru sur le palier (un point tous les 0,3) pour reculer avant l'escalier
                if (b.trail.Count == 0 || (b.trail[b.trail.Count - 1] - p).sqrMagnitude > 0.09f) { b.trail.Add(p); if (b.trail.Count > 30) b.trail.RemoveAt(0); }
                return false;
            }
            // sur une marche isolée (seuil, case décorative) qu'il traverse à plat sans s'arrêter : rien à faire, mais le
            // palier n'est pas mis à jour (la brouette ne sera jamais garée sur cette case)
            if (stairUnder && !devant && Mathf.Abs(dy) < 0.15f && b.still < 0.5f) return false;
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
            // relecture 0.1.1 : chemin mémorisé souvent vide (vidé à chaque pose) : le recul tout droit peut finir dans un
            // mur ou dans le vide. Place vérifiée (PlaceLibre), sinon recul de 1,5 puis 0,5 m depuis le palier, sinon
            // PoserPres (autre côté, palier, chemin).
            bool libre = PlaceLibre(at);
            for (float r = 1.5f; !libre && r > 0f; r -= 1f)
            {
                Vector3 q = b.flatPos - dir * r; q.y = b.flatY;
                if (PlaceLibre(q)) { at = q; libre = true; }
            }
            string ou = stairUnder ? (Mathf.Abs(dy) < 0.15f ? "sur la première marche" : "dans l'escalier") : "avant la première marche";
            if (b.state == BrouetteObjet.Etat.Vidage)
            {
                // 0.1.1 : en route vers le stockage : garée au palier, déchargement à la main si le stockage est proche
                GarerEtDecharger(b, l, Time.realtimeSinceStartup, "escalier " + ou, libre, at, Quaternion.LookRotation(dir, Vector3.up));
                b.trail.Clear(); b.hasFlat = false;
                return true;
            }
            Park(b);   // (vide le chemin mémorisé : appelé après le calcul ; pose par PoserPres)
            if (libre) Place(b.gameObject, at, Quaternion.LookRotation(dir, Vector3.up));
            b.trail.Clear();
            if (back) b.videProchain = 0f;   // 0.1.1 : plus de DropAll au pied de l'escalier, déchargement visible ensuite
            b.hasFlat = false;
            if (Jrn("escalier", 40)) Plugin.Log.LogInfo("[Brouette] " + l.name + " laisse sa brouette " + ou + " (" + UnderNames(p) + ").");
            return true;
        }

        static int _slopeLogs;

        // 0.1.1 (journal du 13/12) : pousseur immobile plus de 3 s, ou brouette garée en chemin (GarerEtDecharger) :
        // position, état et blocs sous ses pieds, toutes les 10 s au plus (40 lignes au plus pour la session). Chaînes construites seulement quand la ligne est écrite.
        static void DiagImmobile(BrouetteObjet b, Labor l, float now)
        {
            if (now < b.diagImmobile) return;
            b.diagImmobile = now + 10f;
            if (!Jrn("pousseur-immobile", 40)) return;
            Vector3 p = l.transform.position;
            Plugin.Log.LogInfo("[Brouette] " + l.name + " immobile depuis " + b.still.ToString("0") + " s avec sa brouette (" + b.state + ") en "
                + p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0") + " : " + UnderNames(p) + (b.storage != null ? ", vers " + b.storage.name : "") + ".");
        }

        // ---------------------------------------------------------------- 0.1.1 : escaliers et rampes par type de bloc
        // Voxel.GetBlockInfo(case) donne le bloc posé (ou le terrain) ; un type est un escalier si le nom de sa clé contient
        // « Stair », « Ramp » ou « Escalier ». Résultat gardé par identifiant de bloc : aucune chaîne après la première fois.
        static readonly Dictionary<int, bool> _blocEscalier = new Dictionary<int, bool>();
        static int _blocsVus;
        internal static bool StairCell(XYZ c)
        {
            try
            {
                Brix.Engine.BlockInfo bi = Brix.Engine.Voxel.GetBlockInfo(c);
                if (bi == null || bi.ID <= 0) return false;
                bool r;
                if (_blocEscalier.TryGetValue(bi.ID, out r)) return r;
                string nm = bi.Key == null ? null : bi.Key.Name;
                r = nm != null && (nm.IndexOf("Stair", StringComparison.OrdinalIgnoreCase) >= 0 || nm.IndexOf("Ramp", StringComparison.OrdinalIgnoreCase) >= 0
                    || nm.IndexOf("Escalier", StringComparison.OrdinalIgnoreCase) >= 0);
                _blocEscalier[bi.ID] = r;
                if (r && _blocsVus++ < 12) Plugin.Log.LogInfo("[Brouette] type de bloc escalier reconnu : " + nm + " (id " + bi.ID + ").");
                return r;
            }
            catch { return false; }
        }

        static XYZ Case(Vector3 p) { return new XYZ(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y + 0.3f), Mathf.FloorToInt(p.z)); }
        static bool StairUnder(Vector3 p)
        {
            XYZ c = Case(p);
            return StairCell(c) || StairCell(new XYZ(c.x, c.y - 1, c.z));
        }
        // case suivante de son chemin (Locomotion4.PositionNext), si elle est à moins de 2 m devant lui
        static bool StairAhead(Labor l, Vector3 p)
        {
            try
            {
                Locomotion4 loco = l.GetComponent<Locomotion4>();
                if (loco == null) return false;
                XYZ nx = loco.PositionNext;
                float dx = nx.x + 0.5f - p.x, dz = nx.z + 0.5f - p.z;
                if (dx * dx + dz * dz > 4f) return false;
                return StairCell(nx) || StairCell(new XYZ(nx.x, nx.y - 1, nx.z));
            }
            catch { return false; }
        }
        static string BlocNom(XYZ c)
        {
            try
            {
                Brix.Engine.BlockInfo bi = Brix.Engine.Voxel.GetBlockInfo(c);
                if (bi == null || bi.ID <= 0 || bi.Key == null) return "-";
                return bi.Key.Name + "#" + bi.ID;
            }
            catch { return "?"; }
        }
        static string UnderNames(Vector3 p)
        {
            XYZ c = Case(p);
            return "case " + BlocNom(c) + ", dessous " + BlocNom(new XYZ(c.x, c.y - 1, c.z));
        }

        // Chemins : un pousseur de brouette (qui la tient) ne passe pas par une case d'escalier. Le jeu ne dit pas à
        // BranchEvaluator.CanCross qui cherche un chemin : on note la requête en cours (SearchPathRequest.Work /
        // LoopImprovePath, sa Presence) et on la compare aux Presence des pousseurs, mises à jour à chaque image.
        // Si le pousseur n'est pas reconnu (autre recherche du jeu), rien n'est refusé : OnStairs pose alors la brouette.
        static readonly List<object> _presencesPousseurs = new List<object>(8);
        static object _presenceCourante;
        static int _escaliersEvites;
        static string _escaliersExemple;
        public static void RequetePrefix(SearchPathRequest __instance)
        {
            _presenceCourante = _presencesPousseurs.Count == 0 || __instance == null ? null : __instance.Presence;
        }
        public static void RequetePostfix() { _presenceCourante = null; }

        static void MajPousseurs()
        {
            _presencesPousseurs.Clear();
            foreach (BrouetteObjet b in Barrows)
            {
                if (b == null || b.owner == null || !Pousse(b.state)) continue;
                try
                {
                    Locomotion4 loco = b.owner.GetComponent<Locomotion4>();
                    if (loco == null) continue;
                    if (loco.presence != null) _presencesPousseurs.Add(loco.presence);
                }
                catch { }
            }
        }

        public static void CanCrossPostfix(PathBranch branch, ref bool __result)
        {
            if (!__result || _presenceCourante == null) return;
            try
            {
                bool pousseur = false;
                for (int i = 0; i < _presencesPousseurs.Count; i++) if (ReferenceEquals(_presencesPousseurs[i], _presenceCourante)) { pousseur = true; break; }
                if (!pousseur) return;
                PathNode n = branch.Node;
                // seulement au niveau de détail 0 (une case) : un nœud grossier couvre une région entière, le refuser
                // couperait aussi les chemins sans escalier qui la traversent ; le chemin fin, calculé ensuite au LOD 0,
                // évite les marches (et OnStairs gare la brouette si une marche passe quand même)
                if (n == null || n.Lod != 0) return;
                XYZ c = n.RepresentativePosition;
                if (!StairCell(c) && !StairCell(new XYZ(c.x, c.y - 1, c.z))) return;
                __result = false;
                // 0.1.1 : plus de 5 lignes détaillées puis silence : un compte, résumé toutes les 2 min (SpeedLog)
                _escaliersEvites++;
                if (_escaliersExemple == null) _escaliersExemple = c.ToString();
            }
            catch { }
        }

        // relecture 0.1.1 : appelé souvent (Dispo) : Animator gardé par ouvrier, comparaison sans ToLowerInvariant
        static readonly Dictionary<Labor, Animator> _animateurs = new Dictionary<Labor, Animator>();
        static Animator AnimateurDe(Labor l)
        {
            Animator a;
            if (_animateurs.TryGetValue(l, out a) && a != null) return a;
            if (_animateurs.Count > 512) _animateurs.Clear();   // ouvriers disparus
            a = l.GetComponentInChildren<Animator>();
            if (a != null) _animateurs[l] = a;
            return a;
        }

        internal static string CurrentAction(Labor l)
        {
            try
            {
                Animator a = AnimateurDe(l);
                if (a == null) return null;
                foreach (AnimatorClipInfo ci in a.GetCurrentAnimatorClipInfo(0))
                {
                    if (ci.clip == null || ci.weight < 0.5f) continue;
                    string nm = ci.clip.name;
                    bool move = false;
                    foreach (string m in Moves) if (nm.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0) { move = true; break; }
                    if (!move && nm.IndexOf("harvest_plants", StringComparison.OrdinalIgnoreCase) < 0) return nm;   // la cueillette sert aussi à nos gestes
                }
            }
            catch { }
            return null;
        }

        static FieldInfo _ladder, _loco, _locoNav;
        static Type _locoNavType;
        static bool OnLadder(Labor l)
        {
            try
            {
                if (_loco == null) { _loco = AccessTools.Field(typeof(Labor), "navigation"); _ladder = AccessTools.Field(typeof(Locomotion4), "IsUsingLadder"); }
                object nav = _loco == null ? null : _loco.GetValue(l);
                // relecture 0.1.1 : champ gardé (plus de Traverse.Create à chaque image)
                if (nav != null && nav.GetType() != _locoNavType) { _locoNavType = nav.GetType(); _locoNav = AccessTools.Field(_locoNavType, "Locomotion"); }
                object loco = nav == null || _locoNav == null ? null : _locoNav.GetValue(nav);
                return loco != null && _ladder != null && (bool)_ladder.GetValue(loco);
            }
            catch { return false; }
        }

        // ---------------------------------------------------------------- suivi (chaque image)
        const float PushSpeed = 1f;   // v0.36.2 : il marche (CanRunPostfix) au lieu de courir, plus besoin de freiner    // vitesse en poussant (part du pas normal)
        static void TickBarrows()
        {
            float now = Time.realtimeSinceStartup;
            MajPousseurs();
            foreach (BrouetteObjet b in Barrows)
            {
                try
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
                        // brouette libre et vide, loin de sa place : ramenée par un ouvrier qui passe (TryReturn)
                        int nl = Count(b);
                        if (now - b.lastUse > 60f && nl == 0) TryReturn(b, now);
                        if (b.state != BrouetteObjet.Etat.Libre) continue;
                        // 0.1.1 : brouette chargée sans personne (partie rechargée, ouvrier parti…) : un ouvrier libre proche vient
                        // la vider au stockage (plus de dépôt au sol au bout de 5 min, sauf en dernier recours après 3 échecs)
                        // 0.1.2 : mode « Attendre pleine » : seulement au seuil ; ordre « Vider » (viderForce) : sans attendre
                        if (nl == 0) b.viderForce = false;
                        else if ((b.viderForce || (now - b.lastUse > 5f && (!BrouetteOrdres.Attend(b) || Plein(b, nl)))) && TenterVidage(b, null, now)) { b.viderForce = false; continue; }
                        continue;
                    }
                    Labor l = b.owner;
                    if (l == null || !l.isActiveAndEnabled) { if (l != null) _ordreRecu.Remove(l); b.owner = null; Free(b, "ouvrier parti"); continue; }   // contre-relecture 0.1.2 : pas d'entrée d'ordre qui traîne
                    if (PlusOuvrier(b, l)) continue;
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
                    bool pushing = Pousse(b.state);
                    if (pushing && OnLadder(l))   // pas d'échelle avec une brouette : posée au pied
                    {
                        if (b.state == BrouetteObjet.Etat.Vidage)
                        {
                            // relecture 0.1.1 : garée au pied (dernier palier), pas à la hauteur où il est déjà monté
                            Vector3 plat = b.flatPos; plat.y = b.flatY;
                            Vector3 fd = b.flatDir; fd.y = 0f; if (fd.sqrMagnitude < 1e-4f) fd = Vector3.forward;
                            if (b.hasFlat && PlaceLibre(plat)) GarerEtDecharger(b, l, now, "échelle sur le chemin", true, plat, Quaternion.LookRotation(fd.normalized, Vector3.up));
                            else GarerEtDecharger(b, l, now, "échelle sur le chemin");
                        }
                        else Park(b);
                        continue;
                    }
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
                                if (Jrn("prise", 30)) Plugin.Log.LogInfo("[Brouette] " + l.name + " prend la brouette et retourne au travail.");
                            }
                            else if (now - b.lastUse > 60f) Free(b, "jamais venu la chercher");
                            break;
                        case BrouetteObjet.Etat.Poussee:
                        case BrouetteObjet.Etat.Retour:
                            Push(b, l);
                            ShowHeld(b, true);
                            if (b.state == BrouetteObjet.Etat.Retour && Vector3.Distance(p, b.target) < 4f)
                            {
                                // 0.1.1 (retour du 13/12 : contenu « déposé au sol ») : plus de DropAll ici, le contenu est rangé
                                // par le déchargement visible (TickDechargement), demandé dès que la brouette est posée
                                b.state = BrouetteObjet.Etat.Poussee; b.still = 0f; b.videProchain = 0f;
                            }
                            // v0.35.2 (retour du 6/12 : « il peut faire autre chose avec ») : la brouette ne sert qu'à marcher. Dès qu'il
                            // fait une action (outil, cueillette, établi, forge, combat, saut…) ou qu'il s'arrête, il la lâche.
                            if ((p - b.lastPos).sqrMagnitude < 0.0025f) b.still += Time.deltaTime; else { b.still = 0f; b.lastPos = p; }
                            string act = CurrentAction(l);
                            // il remonte vers le stockage : les courtes pauses (calcul du chemin, file d'attente) ne comptent pas
                            if (act != null || b.still > (b.state == BrouetteObjet.Etat.Retour ? 3f : 0.8f))
                            {
                                if (b.state == BrouetteObjet.Etat.Retour) b.videProchain = 0f;
                                if (act != null && Jrn("lache", 30)) Plugin.Log.LogInfo("[Brouette] " + l.name + " lâche sa brouette pour agir (" + act + ").");
                                Park(b);
                                break;
                            }
                            if (now - b.lastUse > 120f) Free(b, "plus utilisée");
                            break;
                        case BrouetteObjet.Etat.Posee:
                            // v0.38.9 (retour du 6/12 : « ils les laissent pleines ») : pleine, ou plus de dépôt depuis 20 s :
                            // dès que son ouvrier est libre à côté, il la ramène au stockage pour la vider
                            // 0.1.1 : seuil atteint ou 20 s sans dépôt : vidage au stockage (son ouvrier s'il est libre, sinon un autre)
                            // 0.1.2 : ordre « Vider » de la roue (viderForce) : l'ouvrier finit son dépôt (Dispo : mains vides), puis elle part
                            if (n == 0) b.viderForce = false;
                            if ((b.viderForce || BesoinVidage(b, n, now)) && TenterVidage(b, l, now)) { b.viderForce = false; break; }
                            if (b.owner == l && now - b.lastUse > 120f) Free(b, "plus utilisée depuis 2 min");
                            break;
                        case BrouetteObjet.Etat.VaChercher:
                        case BrouetteObjet.Etat.Deplace:
                            Deplacer.TickOrder(b, l, p, now);
                            break;
                        case BrouetteObjet.Etat.VaVider:
                        case BrouetteObjet.Etat.Vidage:
                            TickVidage(b, l, p, now);
                            break;
                        case BrouetteObjet.Etat.Dechargement:
                            TickDechargement(b, l, p, now);
                            break;
                        case BrouetteObjet.Etat.Rapatrie:
                            Push(b, l);
                            if ((p - b.lastPos).sqrMagnitude < 0.0025f) b.still += Time.deltaTime; else { b.still = 0f; b.lastPos = p; }
                            if (Vector3.Distance(p, b.target) < 3f)
                            {
                                Park(b);
                                Place(b.gameObject, b.target, b.targetRot);
                                b.owner = null; b.state = BrouetteObjet.Etat.Libre; b.lastUse = now;
                                if (Jrn("rangee", 40)) Plugin.Log.LogInfo("[Brouette] " + l.name + " range une brouette à sa place en passant.");
                            }
                            else if (CurrentAction(l) != null || b.still > 0.8f || now - b.lastUse > 60f)
                            { Park(b); b.owner = null; b.state = BrouetteObjet.Etat.Libre; b.lastUse = now; }
                            break;
                    }
                    if (b.still > 3f && b.owner != null && Pousse(b.state)) DiagImmobile(b, b.owner, now);   // relecture : 3 s (5 s : trop tard, chaque état réagit avant)
                }
                // relecture 0.1.1 : une erreur sur une brouette ne coupe plus le suivi des autres (journal plafonné)
                catch (Exception e) { if (Jrn("brouette-err", 10)) Plugin.Log.LogWarning("[Brouette] suivi d'une brouette : " + e); }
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

            // 0.1.1 : aussi utilisés par le vidage au stockage (TenterVidage / TickVidage)
            internal static bool PeutMarcher { get { Init(); return _moveTo != null; } }
            internal static object Projet(Labor w) { object pr = null; try { pr = _project == null ? null : _project.GetValue(w, null); } catch { } return pr; }

            internal static void MoveTo(Labor l, Vector3 p, bool sansIcone = false)
            {
                if (_moveTo == null || l == null) return;
                ParameterInfo[] ps = _moveTo.GetParameters();
                var args = new object[ps.Length];
                args[0] = ps[0].ParameterType == typeof(GameObject) ? (object)l.gameObject : l;
                args[1] = p;
                for (int i = 2; i < ps.Length; i++) args[i] = ps[i].ParameterType.IsValueType ? Activator.CreateInstance(ps[i].ParameterType) : null;
                OrdreInterne(true);   // 0.1.2 : pas compté comme un ordre du joueur (SendOrderPrefix)
                _sansIcone = sansIcone;
                try { _moveTo.Invoke(null, args); } finally { OrdreInterne(false); _sansIcone = false; }
            }

            internal static bool IsIdleProject(object pr) { return pr != null && pr.GetType().Name.Contains("Idle"); }

            static void Order(BrouetteObjet b, Vector3 dest, Quaternion rot)
            {
                float now = Time.realtimeSinceStartup;
                if (b.owner != null) Free(b, "déplacement demandé");
                Vector3 bp = b.transform.position;
                Labor best = null; float bd = float.MaxValue;
                foreach (Labor w in _workers)
                {
                    if (w == null || !w.isActiveAndEnabled || w.Profession == null || !w.Profession.IsWorker() || OwnedBy(w) != null || Ouvriers.EstExclu(w)) continue;
                    if (OrdreJoueur(w)) continue;   // relecture 0.1.2 : pas un ouvrier qui exécute un ordre du joueur
                    object pr = null; try { pr = _project?.GetValue(w, null); } catch { }
                    // sans travail d'abord, puis les mains vides, puis le plus proche
                    float d = Vector3.Distance(w.transform.position, bp) + (IsIdleProject(pr) ? 0f : 60f) + (Carrying(w) ? 120f : 0f);
                    if (d >= bd) continue;
                    if (TientPosition(w, "[Brouette]")) continue;   // 0.2.2 : ni un ouvrier qui tient sa position (testé en dernier : journal)
                    bd = d; best = w;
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
                if (PlusOuvrier(b, l)) return;   // 0.1.1 : un ouvrier devenu archer ne finit pas l'ordre de déplacement
                if (b.state == BrouetteObjet.Etat.VaChercher)
                {
                    if (Vector3.Distance(p, b.transform.position) < 2.5f)
                    {
                        if (Carrying(l)) StoreInto(b, l);
                        b.state = BrouetteObjet.Etat.Deplace; b.still = 0f; b.lastPos = p; b.hasPrev = false; b.lastUse = now; b.moveNudge = now;
                        Speed(l, true);
                        PlayAnim(b, l, TakeKeys, "prise");
                        Sound(b.gameObject, "Bricktron_PickUp_TwoHanded");
                        if (!OrdreJoueur(l)) MoveTo(l, b.moveDest);   // relecture 0.1.2 : jamais par-dessus un ordre du joueur
                        if (Jrn("deplacement-prise", 60)) Plugin.Log.LogInfo("[Brouette] déplacement : " + l.name + " prend la brouette.");
                    }
                    else if (now - b.lastUse > 90f) Free(b, "ouvrier jamais arrivé à la brouette");
                    else if (now - b.moveNudge > 8f) { b.moveNudge = now; if (!OrdreJoueur(l)) MoveTo(l, b.transform.position); }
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
                    if (Jrn("deplacement-pose", 60)) Plugin.Log.LogInfo("[Brouette] déplacement : " + l.name + " a posé la brouette à sa nouvelle place (ouvrier à " + Vector3.Distance(p, b.moveDest).ToString("0.0") + " m de la place).");
                    _watch = l; _watchAt = now; _watchDest = b.moveDest; _watchStart = b.moveFrom; _watchStep = 0;
                    Restore(b);
                    if (_ordreRecu.Count > 0) _ordreRecu.Remove(l);
                    b.owner = null; b.state = BrouetteObjet.Etat.Libre; b.lastUse = now; b.trail.Clear(); b.hasFlat = false;
                }
                else if (now - b.lastUse > 120f) Free(b, "déplacement trop long");
                else if (b.still > 2f && now - b.moveNudge > 4f) { b.moveNudge = now; if (!OrdreJoueur(l)) MoveTo(l, b.moveDest); }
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
                    if (Jrn("deplacement-reprise", 60)) Plugin.Log.LogInfo("[Brouette] déplacement : " + l.name + " reprend son travail (" + pr + ").");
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

        // 0.1.1 : plafond par type de message (avant : un seul compteur _logs pour tous, vite épuisé par les messages
        // fréquents, si bien que les lignes utiles au diagnostic — vidage, déplacement — n'apparaissaient plus)
        static readonly Dictionary<string, int> _jrn = new Dictionary<string, int>();
        // plafond déjà atteint ? (sans le consommer : pour sortir avant de préparer la ligne)
        internal static bool JrnEpuise(string cle, int max)
        {
            int n;
            _jrn.TryGetValue(cle, out n);
            return n >= max;
        }

        internal static bool Jrn(string cle, int max)
        {
            int n;
            _jrn.TryGetValue(cle, out n);
            if (n >= max) return false;
            _jrn[cle] = n + 1;
            return true;
        }

        // ---------------------------------------------------------------- sons (Wwise, événements du jeu)
        // roulement : « Catapult_Move » (roues de bois de la catapulte) tant que la brouette avance, « Catapult_Stop » à
        // l'arrêt ; prise : « Bricktron_PickUp_TwoHanded » ; dépôt et pose : « Bricktron_Drop ».
        static MethodInfo _post; static Type _akObj; static bool _akLooked, _akErr;
        internal static void Sound(GameObject go, string ev)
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
        // Rails et wagons : version d'essai seulement (CSR_ESSAI) ; jamais une cible de vidage
        static bool EstVoieOuWagon(GameObject g)
        {
#if CSR_ESSAI
            return g.GetComponent<WagonCsr>() != null || g.GetComponent<RailCsr>() != null;
#else
            return false;
#endif
        }

        internal static Labor[] Travailleurs { get { return _workers; } }   // 0.1.2 : aussi lu par les wagons (Wagons.Pousseur)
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
            if (_escaliersEvites > 0)
                Plugin.Log.LogInfo("[Brouette] chemins des pousseurs : " + _escaliersEvites + " case(s) d'escalier évitée(s) en 2 min (par exemple " + _escaliersExemple + ").");
            _escaliersEvites = 0; _escaliersExemple = null;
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

        internal static void Speed(Labor l, bool pushing)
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
                    // 0.1.2 : seulement si NOTRE contrôleur de pousseur est encore en place ; si le jeu en a mis un autre
                    // entre-temps (arme prise : archer, chevalier…), remettre l'ancien contrôleur d'ouvrier le casserait
                    RuntimeAnimatorController cur = a.runtimeAnimatorController;
                    if (cur is AnimatorOverrideController && saved != null && ReferenceEquals(cur, PushController(saved))) Swap(a, saved);
                    else if (Jrn("anim-autre", 5)) Plugin.Log.LogInfo("[Brouette] animation : « " + a.name + " » a déjà un autre contrôleur (" + (cur == null ? "aucun" : cur.name) + ") : celui de l'ouvrier n'est pas remis.");
                }
            }
            catch { }
        }
    }

    public class BrouetteObjet : MonoBehaviour
    {
        // Dechargement (0.1.1, retour du 13/12) : brouette garée près du stockage, l'ouvrier la décharge charge par charge
        public enum Etat { Libre, Cherche, Poussee, Posee, Retour, Rapatrie, VaChercher, Deplace, VaVider, Vidage, Dechargement }
        // 0.1.1 : vidage au stockage (Brouette.TenterVidage / TickVidage)
        [NonSerialized] public GameObject storage;
        [NonSerialized] public GameObject storageColDe; [NonSerialized] public Collider storageCol;   // cache de DistStockage
        [NonSerialized] public float videDemande, videProchain;
        [NonSerialized] public int videEchecs, videTente, videEchecSto, videEchecsSto;
        // déchargement visible : 0 = l'ouvrier revient à la brouette, 1 = il porte une charge au stockage
        [NonSerialized] public int videPhase, videCharges, videObjets, videSansPlace, videCharge;
        [NonSerialized] public float videPhaseAt, videDebut;
        [NonSerialized] public Vector3 moveDest; [NonSerialized] public Quaternion moveRot = Quaternion.identity;
        [NonSerialized] public object moveProject; [NonSerialized] public float moveOrderAt, moveNudge; [NonSerialized] public Vector3 moveFrom;
        [NonSerialized] public Etat state;
        [NonSerialized] public Labor owner;
        [NonSerialized] public AbriMarqueur home;
        [NonSerialized] public float lastUse, still, pendingSince, diagImmobile;
        [NonSerialized] public int lastCount, startCount;
        [NonSerialized] public Vector3 target, lastPos, prevOwner, animHold;
        [NonSerialized] public Quaternion targetRot = Quaternion.identity, netRot = Quaternion.identity;
        [NonSerialized] public Vector3 netPos, homePos;
        [NonSerialized] public Quaternion homeRot = Quaternion.identity;
        [NonSerialized] public bool hasHomePos, factionChecked;
        // 0.1.2 (fiche brouette-menu) : ordres de la roue, non sauvegardés (BrouetteOrdres)
        [NonSerialized] public bool attendrePleine, modeInit, viderForce;
        [NonSerialized] public float fetchDist;
        [NonSerialized] public bool unload, hasFlat, climbSeen;
        [NonSerialized] public float flatY;
        [NonSerialized] public Vector3 flatPos, flatDir;
        // 0.1.2 : saut de position (téléportation) et dernier relevé de la case sous la brouette (OnStairs)
        [NonSerialized] public Vector3 stairPrev; [NonSerialized] public bool hasStairPrev;
        [NonSerialized] public float teleportAt = -10f, stairDiag, stairPrevAt;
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
            BrouetteTraces.Vie(this, true);   // rapport du 18/12 : journal de diagnostic
            lastUse = Time.realtimeSinceStartup;
            if (!modeInit) { modeInit = true; attendrePleine = Plugin.AttendrePleineDefaut != null && Plugin.AttendrePleineDefaut.Value; }
            try { Recepteur r = GetComponent<Recepteur>(); if (r != null) Traverse.Create(r).Property("AcceptMultipleResourceType").SetValue(true); } catch { }
        }
        // relecture 0.1.2 : objet du pool réutilisé : mode remis au réglage par défaut au prochain OnEnable
        // relecture du 18/12 : place, propriétaire, stockage et état remis à zéro aussi (une brouette ressortie de la réserve
        // gardait l'ancienne place et l'ancien pousseur)
        void OnDisable() { BrouetteTraces.Vie(this, false); Brouette.Barrows.Remove(this); modeInit = false; viderForce = false; hasHomePos = false; home = null; owner = null; storage = null; state = Etat.Libre; }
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

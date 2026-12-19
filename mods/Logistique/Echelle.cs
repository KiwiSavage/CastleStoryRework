// Échelle (étape 1) : nouvelle structure « Blueprints.CsrEchelle » à poser contre un mur.
//
// L'échelle d'origine a été retirée par le studio (SaveUpdater3to4.DeleteLadders) et son modèle n'existe plus.
// On la recrée à l'exécution à partir de la structure « grand tableau » (PaintingTall), qui sait déjà s'accrocher
// à un mur :
//   - clone du modèle de la structure (résultat du plan) → « CsrEchelle » dans la même fabrique ;
//   - clone du plan « Blueprints.PaintingTall » → « Blueprints.CsrEchelle », dont BlueprintResult pointe sur le clone ;
//   - Factory.AddAsset<CloneTemplate> puis FactoryRegistrator.RegisterFactory (identifiant réseau calculé depuis le nom :
//     fonctionne aussi en multijoueur si tous les joueurs ont le plugin) ;
//   - apparence : maillage d'échelle généré (2 montants + barreaux) dans les dimensions du tableau, matériau bois
//     repris de la palette.
// Étape 2 : à côté d'une échelle, un Bricktron peut grimper même chargé (chemins + animation d'escalade).
using System;
using System.Collections.Generic;
using Brix.External.Factories;
using Brix.External.Factories.Templates;
using Brix.Engine;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Game.Components.Volumes;
using Brix.Game.Semantique;
using Brix.Pathfinding;
using HarmonyLib;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Logistique
{
    public static class Echelle
    {
        public const string Name = "CsrEchelle";
        static bool _done;
        static float _nextTry;
        static int _fails;
        static Factory _createdIn;
        internal static Factory.AssetKey BlueprintKey, ResultKey;

        // Appelé chaque image par le plugin tant que l'échelle n'est pas créée (les fabriques se chargent au démarrage).
        internal static void Tick()
        {
            ClimbBoost();
            if (_done || !Plugin.LadderEnabled.Value || Time.realtimeSinceStartup < _nextTry) return;
            _nextTry = Time.realtimeSinceStartup + 1f;
            // La fabrique peut être recréée au chargement d'une partie : on vérifie qu'elle contient toujours l'échelle.
            Factory cur = Fabrique.FindFactory("Blueprints");
            if (cur == null || cur == _createdIn) return;
            try { if (Create(false) && CreateHalfSafe()) { _createdIn = cur; _fails = 0; } }
            catch (Exception e)
            {
                if (++_fails >= 5) _done = true;
                Plugin.Log.LogError("[Échelle] création impossible (essai " + _fails + "/5) : " + e);
            }
        }

        // v0.26 : demi-échelle (1 bloc) pour finir une colonne au ras du mur
        public const string HalfName = "CsrDemiEchelle";
        internal static Factory.AssetKey HalfBlueprintKey, HalfResultKey;
        static bool _halfBuild;
        static bool CreateHalfSafe()
        {
            try { return Create(true); }
            catch (Exception e) { Plugin.Log.LogError("[Échelle] demi-échelle impossible : " + e); return true; }
        }

        static bool Create(bool half)
        {
            string Name = half ? HalfName : Echelle.Name;
            _halfBuild = half;
            // GetFactory lève une exception tant que la fabrique n'est pas chargée : on la cherche dans la liste.
            Factory bpFactory = Fabrique.FindFactory("Blueprints");
            if (bpFactory == null) return false;
            var srcBpKey = new Factory.AssetKey("Blueprints", "PaintingTall");
            if (!Factory.Exist(srcBpKey)) return false;
            foreach (Factory.AssetKey k in bpFactory.AssetKeys) if (k.Name == Name) return true;

            GameObject srcBp = Factory.Peek(srcBpKey);
            Blueprint srcBlueprint = srcBp.GetComponent<Blueprint>();
            if (srcBlueprint == null || Factory.AssetKey.IsNullOrEmpty(srcBlueprint.BlueprintResult)) throw new Exception("plan PaintingTall sans résultat");
            Factory.AssetKey srcResultKey = srcBlueprint.BlueprintResult;
            Factory resultFactory = Fabrique.FindFactory(srcResultKey.Factory);
            if (resultFactory == null || !Factory.Exist(srcResultKey)) return false;
            GameObject srcResult = Factory.Peek(srcResultKey);
            if (srcResult == null) return false;

            Material wood = Fabrique.Bois ?? Fabrique.MateriauBois(srcResult) ?? FindWoodMaterial();   // 0.41.0 : bois commun réutilisé s'il existe

            // 1. la structure (déjà présente si seule la fabrique des plans a été recréée)
            var existing = new Factory.AssetKey(srcResultKey.Factory, Name);
            Factory.AssetKey resultKey;
            if (Factory.Exist(existing)) resultKey = existing;
            else
            {
            GameObject result = UnityEngine.Object.Instantiate(srcResult);
            result.name = Name;
            Restyle(result, wood);
            Simplify(result);
            // v0.25.1 : les cases de l'échelle restent occupées (comme le tableau d'origine) : on ne marche plus dedans,
            // donc plus de chute depuis le haut du mur quand la colonne dépasse ; la montée est pilotée par le plugin
            // et le pied de colonne est pris devant l'échelle.
            if (Plugin.LadderPassable != null && Plugin.LadderPassable.Value) MakePassable(result);
            if (half) Halve(result);
            result.AddComponent<EchelleMarqueur>().Half = half;
            Fabrique.Retag(result, resultFactory.name);
            resultKey = resultFactory.AddAsset<CloneTemplate>(result);
            Fabrique.EnsurePool(resultKey);
            Fabrique.FixNetworkId(result, resultKey);
            FactoryRegistrator.RegisterFactory(resultFactory);
            }

            // 2. le plan
            GameObject bp = UnityEngine.Object.Instantiate(srcBp);
            bp.name = Name;
            Blueprint b = bp.GetComponent<Blueprint>();
            b.BlueprintResult = resultKey;
            Restyle(bp, wood);
            if (half) Halve(bp);
            Simplify(bp);
            SetCost(bp, half ? 1 : 2);
            ExtendAccess(bp);
            Fabrique.Retag(bp, bpFactory.name);
            Factory.AssetKey bpKey = bpFactory.AddAsset<CloneTemplate>(bp);
            Fabrique.EnsurePool(bpKey);
            Fabrique.FixNetworkId(bp, bpKey);
            if (half) { HalfBlueprintKey = bpKey; HalfResultKey = resultKey; } else { BlueprintKey = bpKey; ResultKey = resultKey; }
            FactoryRegistrator.RegisterFactory(bpFactory);

            if (!half) { Fabrique.Dump("plan d'origine", srcBp); Fabrique.Dump("plan échelle", bp); try { Fabrique.Dump("structure d'origine", srcResult); } catch { } }
            else Fabrique.Dump("plan demi-échelle", bp);
            Plugin.Log.LogInfo("[Échelle] structure créée : plan " + bpKey + " → " + resultKey + " (copie de " + srcResultKey + ").");
            return true;
        }

        // Demi-échelle : on retire la case du haut (1, en coordonnées de l'objet) du volume et de la boîte de sélection.
        static void Halve(GameObject go)
        {
            int n = 0;
            try
            {
                long mask = (1L << (int)VProperty.fantome) | (1L << (int)VProperty.occupy) | (1L << (int)VProperty.obstacle) | (1L << (int)VProperty.mainSupportReq) | (1L << (int)VProperty.access);
                var remove = typeof(VolumeDataComponent).GetMethod("RemoveVPropertiesAt");
                foreach (VolumeDataComponent vdc in go.GetComponentsInChildren<VolumeDataComponent>(true))
                {
                    if (remove == null) break;
                    Type maskType = remove.GetParameters()[1].ParameterType;
                    object m = maskType.IsEnum ? Enum.ToObject(maskType, mask) : Convert.ChangeType(mask, maskType);
                    foreach (XYZ c in new[] { new XYZ(0, 1, 0), new XYZ(-1, 1, 0) })
                        try { remove.Invoke(vdc, new object[] { c, m }); n++; } catch { }
                }
                foreach (BoxCollider bc in go.GetComponentsInChildren<BoxCollider>(true))
                {
                    Vector3 sz = bc.size, ct = bc.center;
                    if (sz.y > 1.5f) { bc.size = new Vector3(sz.x, sz.y * 0.5f, sz.z); bc.center = new Vector3(ct.x, ct.y - sz.y * 0.25f, ct.z); }
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] demi-échelle : " + e.Message); }
            Plugin.Log.LogInfo("[Échelle] demi-échelle : case du haut retirée (" + n + ").");
        }

        // Pose facile : un tableau exige que TOUTES les cases de mur derrière lui soient pleines ; l'échelle n'en exige
        // qu'une (ValidatorComponent.MaxMissingSupport = nombre de cases de mur - 1).
        static void Simplify(GameObject go)
        {
            int req = 0;
            try { req = CountProperty(go, VProperty.mainSupportReq); } catch (Exception e) { Plugin.Log.LogWarning("[Échelle] volume illisible : " + e.Message); }
            foreach (ValidatorComponent vc in go.GetComponentsInChildren<ValidatorComponent>(true))
                try { Fabrique.SetField(vc, "MaxMissingSupport", Mathf.Max(Convert.ToInt32(Fabrique.GetField(vc, "MaxMissingSupport") ?? 0), req > 1 ? req - 1 : 0)); }
                catch (Exception e) { Plugin.Log.LogWarning("[Échelle] validateur : " + e.Message); }
        }

        static int CountProperty(GameObject go, VProperty p)
        {
            int n = 0;
            long bit = 1L << (int)p;
            foreach (VolumeDataComponent v in go.GetComponentsInChildren<VolumeDataComponent>(true))
                foreach (object kv in (System.Collections.IEnumerable)v)
                {
                    object val = kv.GetType().GetProperty("Value") != null ? kv.GetType().GetProperty("Value").GetValue(kv, null) : null;
                    if (val != null && (Convert.ToInt64(val) & bit) != 0) n++;
                }
            return n;
        }

        // copie lisible d'une texture (les textures du jeu ne sont pas lisibles directement) : passage par une RenderTexture
        static Texture2D ReadTexture(Texture tex)
        {
            if (tex == null) return null;
            RenderTexture prev = RenderTexture.active, rt = null;
            try
            {
                const int S = 128;
                rt = RenderTexture.GetTemporary(S, S, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
                t.ReadPixels(new Rect(0, 0, S, S), 0, 0);
                t.Apply();
                t.wrapMode = TextureWrapMode.Repeat;
                return t;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] lecture de la texture : " + e.Message); return null; }
            finally { RenderTexture.active = prev; if (rt != null) RenderTexture.ReleaseTemporary(rt); }
        }

        // planche = brun assez clair : rouge > vert > bleu, luminosité moyenne à forte
        static float WoodScore(Color c)
        {
            float lum = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
            float warm = (c.r - c.b);
            if (c.r < c.g || c.g < c.b * 0.9f) warm *= 0.3f;
            return Mathf.Clamp01(lum * 1.5f) + warm;
        }

        static List<Vector3> _unitAcc = new List<Vector3>();
        static readonly Dictionary<Mesh, List<Vector3>> _ladderMeshes = new Dictionary<Mesh, List<Vector3>>();

        // bois des planches repris (Fabrique.BoisRepris) : UV des échelles recalculés
        internal static void RefaireUv()
        {
            foreach (var kv in _ladderMeshes)
            {
                if (kv.Key == null) continue;
                var uv = new List<Vector2>(kv.Value.Count);
                foreach (Vector3 k in kv.Value) uv.Add(Fabrique.MapUv(k));
                kv.Key.SetUVs(0, uv);
                Fabrique.Tangents(kv.Key);
            }
        }

        // Diagnostic (une fois, en partie) : textures de bois chargées et propriétés du shader du jeu, pour pouvoir
        // ensuite reprendre la vraie texture des planches au lieu d'une texture générée.
        static bool _woodDiagDone;
        internal static void WoodDiag()
        {
            if (_woodDiagDone) return;
            _woodDiagDone = true;
            try
            {
                var sb = new System.Text.StringBuilder("[Échelle] textures de bois chargées : ");
                int n = 0;
                foreach (Texture2D t in Resources.FindObjectsOfTypeAll<Texture2D>())
                {
                    string nm = t.name.ToLowerInvariant();
                    if (!(nm.Contains("wood") || nm.Contains("plank") || nm.Contains("bois") || nm.Contains("stockpile") || nm.Contains("atlas"))) continue;
                    sb.Append(t.name + " " + t.width + "x" + t.height + " ; ");
                    if (++n >= 40) break;
                }
                Plugin.Log.LogInfo(sb.ToString());
                string[] props = { "_MainTex", "_Diffuse", "_DiffuseMap", "_Albedo", "_AlbedoTex", "_BaseMap", "_Tex", "_Texture", "_WoodTex", "_WoodTexture",
                    "_Wood", "_MetalTex", "_Metal", "_Atlas", "_AtlasTex", "_ColorTex", "_ColorMap", "_MaskTex", "_Mask", "_BumpMap", "_NormalMap", "_Ramp", "_RampTex", "_Color", "_Tint" };
                var mats = new System.Text.StringBuilder("[Échelle] matériaux du jeu (propriétés reconnues) : ");
                var mpb = new MaterialPropertyBlock();
                int m = 0;
                foreach (Renderer r in UnityEngine.Object.FindObjectsOfType<Renderer>())
                {
                    Material mat = r.sharedMaterial;
                    if (mat == null || mat.shader == null || !mat.shader.name.StartsWith("Castle Story")) continue;
                    if (!(mat.name.Contains("Stockpile") || mat.name.ToLowerInvariant().Contains("wood") || mat.name.ToLowerInvariant().Contains("plank"))) continue;
                    r.GetPropertyBlock(mpb);
                    mats.Append(r.name + "/" + mat.name + " (" + mat.shader.name + ") :");
                    foreach (string pr in props)
                    {
                        if (!mat.HasProperty(pr)) continue;
                        Texture own = null, blk = null;
                        try { own = mat.GetTexture(pr); } catch { }
                        try { blk = mpb.GetTexture(pr); } catch { }
                        mats.Append(" " + pr + (own != null ? "=" + own.name : "") + (blk != null ? "[bloc " + blk.name + "]" : ""));
                    }
                    mats.Append(" ; ");
                    if (++m >= 8) break;
                }
                Plugin.Log.LogInfo(mats.ToString());
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] diagnostic bois : " + e.Message); }
        }

        static Material FindWoodMaterial()
        {
            try
            {
                GameObject pal = Factory.Peek(new Factory.AssetKey("Blueprints", "Pallet"));
                Blueprint pb = pal == null ? null : pal.GetComponent<Blueprint>();
                GameObject res = pb == null ? null : Factory.Peek(pb.BlueprintResult);
                Renderer r = res == null ? null : res.GetComponentInChildren<Renderer>(true);
                if (r != null && r.sharedMaterial != null)
                {
                    // zone de texture « bois » de la palette : on y prend les coordonnées UV pour que l'échelle ait le même bois
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable)
                        Plugin.Log.LogInfo("[Échelle] bois de la palette : maillage illisible, texture entière utilisée.");
                    if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable)
                    {
                        Mesh pm = mf.sharedMesh;
                        Vector3[] pv = pm.vertices; int[] tri = pm.triangles;
                        // v0.23.5 (capture du 5/12 : échelle noire) : la plus grande face tombait sur une zone sombre de la
                        // texture. On lit la texture de la palette et on prend, parmi les grandes faces, celle dont le centre
                        // a la couleur la plus proche d'une planche (brun clair, pas de ferrure).
                        Texture2D sample = ReadTexture(r.sharedMaterial.mainTexture);
                        Vector2[] puv = pm.uv;
                        float maxA = 0f;
                        for (int k = 0; k + 2 < tri.Length; k += 3)
                            maxA = Mathf.Max(maxA, Vector3.Cross(pv[tri[k + 1]] - pv[tri[k]], pv[tri[k + 2]] - pv[tri[k]]).sqrMagnitude);
                        int best = 0; float bestA = -1f; Color bestC = Color.clear;
                        for (int k = 0; k + 2 < tri.Length; k += 3)
                        {
                            float a = Vector3.Cross(pv[tri[k + 1]] - pv[tri[k]], pv[tri[k + 2]] - pv[tri[k]]).sqrMagnitude;
                            if (a < maxA * 0.05f) continue;
                            float score = a / maxA;
                            Color cc = Color.clear;
                            if (sample != null && puv != null && puv.Length > 0)
                            {
                                Vector2 ctr = (puv[tri[k]] + puv[tri[k + 1]] + puv[tri[k + 2]]) / 3f;
                                cc = sample.GetPixelBilinear(ctr.x, ctr.y);
                                score = WoodScore(cc) + 0.1f * a / maxA;
                            }
                            if (score > bestA) { bestA = score; best = k; bestC = cc; }
                        }
                        Plugin.Log.LogInfo("[Échelle] texture de la palette " + (sample == null ? "illisible" : "lue") + ", couleur du bois retenu : " + bestC);
                        if (sample != null) UnityEngine.Object.Destroy(sample);
                        _woodTri = new[] { tri[best], tri[best + 1], tri[best + 2] };
                        Vector2[] uvs = pm.uv; Vector2[] uv2 = pm.uv2; Color32[] cols = pm.colors32;
                        _woodUvs = uvs != null && uvs.Length > 0 ? new[] { uvs[_woodTri[0]], uvs[_woodTri[1]], uvs[_woodTri[2]] } : null;
                        if (_woodUvs != null)
                        {
                            // resserré autour du centre de la face : une seule planche, sans les joints ni les bords
                            Vector2 ctr = (_woodUvs[0] + _woodUvs[1] + _woodUvs[2]) / 3f;
                            for (int q = 0; q < 3; q++) _woodUvs[q] = Vector2.Lerp(ctr, _woodUvs[q], 0.3f);
                        }
                        _woodUv2s = uv2 != null && uv2.Length > 0 ? new[] { uv2[_woodTri[0]], uv2[_woodTri[1]], uv2[_woodTri[2]] } : null;
                        _woodCol = cols != null && cols.Length > 0 ? (Color32?)cols[_woodTri[0]] : null;
                        Plugin.Log.LogInfo("[Échelle] bois de la palette : face " + best / 3 + "/" + tri.Length / 3 + ", uv " +
                            (_woodUvs == null ? "aucun" : _woodUvs[0] + " " + _woodUvs[1] + " " + _woodUvs[2]) + ", uv2 " + (_woodUv2s != null) +
                            ", couleur " + (_woodCol.HasValue ? _woodCol.Value.ToString() : "aucune") + ", matériau « " + r.sharedMaterial.name + " » (" + r.sharedMaterial.shader.name + ")");
                    }
                    return r.sharedMaterial;
                }
            }
            catch { }
            return null;
        }

        // Remplace l'apparence : un seul maillage d'échelle dans les dimensions du premier maillage, les autres masqués.
        // Apparence (v0.21.1, d'après la capture du 5/12) : l'échelle doit couvrir les 2 cases de l'objet, être plaquée
        // contre le mur, et l'image du tableau ne doit plus apparaître. On part de la BOÎTE DE SÉLECTION de l'objet
        // (BoxCollider = ses 2 cases) plutôt que du maillage du tableau (plus petit), on trouve le côté du mur grâce au
        // tableau (collé au mur), et on vide tous les autres maillages (cadre, toile).
        // v0.21.3 (capture et journal du 5/12) : les cases de l'objet font 1 unité ; le tableau (1,5 de haut) est centré
        // dans ses 2 cases et collé au mur, qui est du côté -x de l'objet (mainSupportReq en x-1). L'échelle est construite
        // dans l'espace de l'objet : 2 cases de haut pile (pas de trou quand on les empile), 0,84 de large, montants et
        // barreaux arrondis (octogones, style « low poly » du jeu), bois de la palette.
        static void Restyle(GameObject go, Material wood)
        {
            MeshFilter target = null;
            foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null) { target = mf; break; }
            if (target == null) return;
            Transform root = go.transform, mt = target.transform;
            Bounds pb = target.sharedMesh.bounds;
            Vector3 pc = root.InverseTransformPoint(mt.TransformPoint(pb.center));
            Vector3 pe = Abs(root.InverseTransformVector(mt.TransformVector(pb.extents)));
            float wallX = pc.x - pe.x;                       // dos du tableau = face du mur
            float y0 = pc.y - 1f, y1 = _halfBuild ? pc.y : pc.y + 1f;   // 2 cases (demi-échelle : la case du bas)
            Mesh m = BuildRoundLadder(wallX, y0, y1, pc.z, root, mt);
            target.sharedMesh = m;
            Renderer r = target.GetComponent<Renderer>();
            if (r != null && wood != null)
            {
                var mats = new Material[Math.Max(1, r.sharedMaterials.Length)];
                for (int i = 0; i < mats.Length; i++) mats[i] = wood;
                r.sharedMaterials = mats;
            }
            foreach (Renderer other in go.GetComponentsInChildren<Renderer>(true))
            {
                if (other == r) continue;
                MeshFilter mf = other.GetComponent<MeshFilter>();
                if (mf != null) mf.sharedMesh = Empty();
                SpriteRenderer sr = other as SpriteRenderer;
                if (sr != null) sr.sprite = null;
                other.enabled = false;
            }
            Plugin.Log.LogInfo("[Échelle] « " + go.name + " » : tableau centre " + pc + " taille " + (pe * 2f) + " → échelle de y " + y0.ToString("0.00") +
                               " à " + y1.ToString("0.00") + ", mur en x " + wallX.ToString("0.00") + ", maillage " + m.bounds.size);
        }

        // Prisme octogonal de a à b (rayon rad), dans l'espace de l'objet.
        static void AddRod(List<Vector3> v, List<int> t, List<Vector3> n, Vector3 a, Vector3 b, float rad, int sides = 8, bool caps = true)
        {
            float len = (b - a).magnitude;
            Vector3 axis = (b - a).normalized;
            Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 w = Vector3.Cross(axis, u);
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i + 0.5f) * Mathf.PI * 2f / sides, a1 = (i + 1.5f) * Mathf.PI * 2f / sides;
                Vector3 d0 = (Mathf.Cos(a0) * u + Mathf.Sin(a0) * w) * rad, d1 = (Mathf.Cos(a1) * u + Mathf.Sin(a1) * w) * rad;
                Vector3 nn = ((d0 + d1) * 0.5f).normalized;
                int i0 = v.Count;
                v.Add(a + d0); v.Add(b + d0); v.Add(b + d1); v.Add(a + d1);
                float c0 = (float)i / sides, c1 = (float)(i + 1) / sides;
                _unitAcc.Add(new Vector3(0, c0, len)); _unitAcc.Add(new Vector3(1, c0, len)); _unitAcc.Add(new Vector3(1, c1, len)); _unitAcc.Add(new Vector3(0, c1, len));
                for (int k = 0; k < 4; k++) n.Add(nn);
                t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2); t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 3);
            }
            // bouts (8 triangles en éventail de chaque côté)
            foreach (bool end in (caps ? new[] { false, true } : new bool[0]))
            {
                Vector3 c = end ? b : a, nn = end ? axis : -axis;
                int ic = v.Count; v.Add(c); n.Add(nn); _unitAcc.Add(new Vector3(0.5f, 0.5f, -1f));
                for (int i = 0; i < sides; i++)
                {
                    float ang = (i + 0.5f) * Mathf.PI * 2f / sides;
                    v.Add(c + (Mathf.Cos(ang) * u + Mathf.Sin(ang) * w) * rad); n.Add(nn);
                    _unitAcc.Add(new Vector3(0.5f + 0.4f * Mathf.Cos(ang), 0.5f + 0.4f * Mathf.Sin(ang), -1f));
                }
                for (int i = 0; i < sides; i++) { t.Add(ic); t.Add(ic + 1 + i); t.Add(ic + 1 + (i + 1) % sides); }
            }
        }

        static Mesh BuildRoundLadder(float wallX, float y0, float y1, float zc, Transform root, Transform mt)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var n = new List<Vector3>();
            _unitAcc = new List<Vector3>();
            const float halfW = 0.42f, railR = 0.075f, rungR = 0.045f;
            float x = wallX + 0.13f;                         // décollée du mur
            // v0.24.3 : montants bord à bord (plus de chevauchement de 4 cm qui faisait une bosse sombre au raccord) ;
            // les bouchons de deux échelles empilées se touchent à l'intérieur du montant et ne se voient plus
            AddRod(v, t, n, new Vector3(x, y0, zc - halfW + railR), new Vector3(x, y1, zc - halfW + railR), railR);
            AddRod(v, t, n, new Vector3(x, y0, zc + halfW - railR), new Vector3(x, y1, zc + halfW - railR), railR);
            int rungs = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) * 3f));   // 3 par case
            for (int i = 0; i < rungs; i++)
            {
                float y = y0 + (i + 0.5f) * (y1 - y0) / rungs;
                AddRod(v, t, n, new Vector3(x + 0.01f, y, zc - halfW + railR), new Vector3(x + 0.01f, y, zc + halfW - railR), rungR);
            }
            // faces orientées vers l'extérieur (le sens dépend du repère)
            for (int k = 0; k < t.Count; k += 3)
            {
                Vector3 a = v[t[k]], b = v[t[k + 1]], c = v[t[k + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), n[t[k]]) < 0f) { int tmp = t[k + 1]; t[k + 1] = t[k + 2]; t[k + 2] = tmp; }
            }
            // vers l'espace du maillage
            for (int i = 0; i < v.Count; i++)
            {
                v[i] = mt.InverseTransformPoint(root.TransformPoint(v[i]));
                n[i] = mt.InverseTransformDirection(root.TransformDirection(n[i])).normalized;
            }
            // le passage d'espace peut inverser (échelle négative) : re-vérifier
            for (int k = 0; k < t.Count; k += 3)
            {
                Vector3 a = v[t[k]], b = v[t[k + 1]], c = v[t[k + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), n[t[k]]) < 0f) { int tmp = t[k + 1]; t[k + 1] = t[k + 2]; t[k + 2] = tmp; }
            }
            // attributs du bois de la palette (texture, 2e jeu de coordonnées, couleur) recopiés sur chaque sommet
            var uv = new List<Vector2>(v.Count); var uv2 = new List<Vector2>(v.Count); var col = new List<Color32>(v.Count);
            for (int i = 0; i < v.Count; i++)
            {
                if (Fabrique.BoisGenere) { uv.Add(Fabrique.MapUv(_unitAcc[i])); continue; }
                uv.Add(_woodUvs != null ? _woodUvs[i % 3] : new Vector2(0.5f, 0.5f));
                if (_woodUv2s != null) uv2.Add(_woodUv2s[i % 3]);
                if (_woodCol.HasValue) col.Add(_woodCol.Value);
            }
            var mesh = new Mesh { name = "CsrEchelle" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv);
            if (!Fabrique.BoisGenere && _woodUv2s != null) mesh.SetUVs(1, uv2);
            if (col.Count == v.Count) mesh.SetColors(col);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            if (Fabrique.BoisGenere) { _ladderMeshes[mesh] = _unitAcc; Fabrique.Tangents(mesh); }
            return mesh;
        }

        static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }
        static Mesh _empty;
        static Mesh Empty() { if (_empty == null) _empty = new Mesh { name = "CsrVide" }; return _empty; }

        static int[] _woodTri;
        static Vector2[] _woodUvs, _woodUv2s;
        static Color32? _woodCol;
        // Échelle dans la boîte b : la plus grande dimension horizontale = largeur, y = hauteur, la plus petite = épaisseur.

        // ---------- Icône du menu (64×64, dessinée au lancement) ----------
        static Sprite _icon;
        internal static Sprite Icon()
        {
            if (_icon != null) return _icon;
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.ARGB32, false) { name = "CsrEchelleIcon", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S];
            // coordonnées « y vers le bas » comme un dessin : montants légèrement penchés, 5 barreaux
            float[][] rails = { new[] { 20f, 58f, 28f, 6f }, new[] { 40f, 58f, 48f, 6f } };
            var rungs = new float[5][];
            for (int i = 0; i < 5; i++)
            {
                float t = (i + 0.6f) / 5.4f, y = 58f - t * 52f;
                rungs[i] = new[] { 20f + t * 8f, y, 40f + t * 8f, y };
            }
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float x = i + 0.5f, y = j + 0.5f;
                    float dr = float.MaxValue, du = float.MaxValue;
                    foreach (float[] r in rails) dr = Mathf.Min(dr, Seg(x, y, r));
                    foreach (float[] r in rungs) du = Mathf.Min(du, Seg(x, y, r));
                    float d = Mathf.Min(dr - 3.2f, du - 2.4f);
                    Color32 c = new Color32(0, 0, 0, 0);
                    if (d < 0f)
                    {
                        bool rail = dr - 3.2f <= du - 2.4f;
                        float f = 0.8f + 0.25f * Mathf.Clamp01(-d / 2.5f);
                        c = rail ? new Color32((byte)(176 * f), (byte)(112 * f), (byte)(58 * f), 255)
                                 : new Color32((byte)Mathf.Min(255, 196 * f), (byte)(134 * f), (byte)(74 * f), 255);
                    }
                    else if (d < 1.6f)
                        c = new Color32(52, 30, 14, (byte)(255 * (d > 0.6f ? Mathf.Clamp01(1.6f - d) : 1f)));
                    px[(S - 1 - j) * S + i] = c;   // Unity : ligne 0 en bas
                }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            _icon = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            _icon.name = "CsrEchelleIcon";
            return _icon;
        }

        static float Seg(float px, float py, float[] s)
        {
            float dx = s[2] - s[0], dy = s[3] - s[1];
            float t = Mathf.Clamp01(((px - s[0]) * dx + (py - s[1]) * dy) / (dx * dx + dy * dy));
            float ex = px - (s[0] + t * dx), ey = py - (s[1] + t * dy);
            return Mathf.Sqrt(ex * ex + ey * ey);
        }

        // Une fois construit, le tableau occupe ses 2 cases (« occupy ») : personne ne peut passer ni grimper devant le
        // mur à cet endroit, ni s'y tenir pour construire l'échelle du dessus. L'échelle libère ses cases.
        static void MakePassable(GameObject go)
        {
            int n = 0;
            try
            {
                long occupy = 1L << (int)VProperty.occupy, obstacle = 1L << (int)VProperty.obstacle;
                foreach (VolumeDataComponent vdc in go.GetComponentsInChildren<VolumeDataComponent>(true))
                {
                    var remove = typeof(VolumeDataComponent).GetMethod("RemoveVPropertiesAt");
                    if (remove == null) continue;
                    Type maskType = remove.GetParameters()[1].ParameterType;
                    foreach (XYZ cellPos in new[] { new XYZ(0, 0, 0), new XYZ(0, 1, 0) })
                    {
                        object mask = maskType.IsEnum ? Enum.ToObject(maskType, occupy | obstacle) : Convert.ChangeType(occupy | obstacle, maskType);
                        try { remove.Invoke(vdc, new object[] { cellPos, mask }); n++; } catch { }
                    }
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] cases non libérées : " + e.Message); }
            Plugin.Log.LogInfo("[Échelle] cases de l'échelle construite libérées (passage, escalade) : " + n);
            try { Fabrique.Dump("structure échelle", go); } catch { }
        }

        // Construction en hauteur : un ouvrier doit se tenir dans une case « accès » du plan. Celles du tableau sont juste
        // devant, à côté et jusqu'à 2 cases dessous : pour une échelle posée sur une échelle, elles sont dans le vide.
        // On ajoute des accès plus bas, devant le mur, jusqu'à ProfondeurAcces cases (une colonne d'échelles se construit
        // depuis le sol, l'ouvrier « tend » la suivante), et sur le dessus du mur derrière le haut de l'échelle (depuis le sommet).
        // 0.1.2 (test du 13/12 : 6e échelle d'une colonne posée à 12 cases du sol, jamais construite) : 10 -> 24 cases,
        // soit une colonne d'une douzaine d'échelles.
        internal const int ProfondeurAcces = 24;

        static void ExtendAccess(GameObject go)
        {
            int n = 0;
            try
            {
                var add = typeof(VolumeDataComponent).GetMethod("AddVPropertiesAt");
                if (add == null) return;
                Type maskType = add.GetParameters()[1].ParameterType;
                long access = 1L << (int)VProperty.access;
                object mask = maskType.IsEnum ? Enum.ToObject(maskType, access) : Convert.ChangeType(access, maskType);
                var cells = new List<XYZ>();
                for (int dy = -3; dy >= -ProfondeurAcces; dy--) { cells.Add(new XYZ(0, dy, 0)); cells.Add(new XYZ(1, dy, 0)); }
                for (int dz = -1; dz <= 1; dz++) cells.Add(new XYZ(-1, 2, dz));     // sur le mur, au-dessus du haut de l'échelle
                foreach (VolumeDataComponent vdc in go.GetComponentsInChildren<VolumeDataComponent>(true))
                    foreach (XYZ c in cells) { try { add.Invoke(vdc, new object[] { c, mask }); n++; } catch { } }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] accès non ajoutés : " + e.Message); }
            Plugin.Log.LogInfo("[Échelle] cases d'accès ajoutées au plan (construction en colonne depuis le sol jusqu'à " + ProfondeurAcces + " cases, ou depuis le sommet) : " + n);
        }

        // Coût : 2 planches (le prix de deux blocs « planche simple »), au lieu de celui du grand tableau.
        static void SetCost(GameObject bp, int planks)
        {
            try
            {
                Recepteur mine = bp.GetComponent<Recepteur>();
                Factory.AssetKey plankKey = new Factory.AssetKey("Blueprints", "Wood_SinglePlank");
                if (mine == null || !Factory.Exist(plankKey)) return;
                Recepteur plank = Factory.Peek(plankKey).GetComponent<Recepteur>();
                if (plank == null || plank.BaseCapacity == null) return;
                string before = mine.BaseCapacity == null ? "?" : mine.BaseCapacity.GetPrintableDescription();
                var cost = plank.BaseCapacity; for (int i = 1; i < planks; i++) cost = cost + plank.BaseCapacity;
                mine.BaseCapacity.CopyFrom(cost);
                Plugin.Log.LogInfo("[Échelle] coût : " + before.Replace("\n", ", ") + " → " + mine.BaseCapacity.GetPrintableDescription().Replace("\n", ", "));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] coût non modifié : " + e.Message); }
        }

        // Le long d'une échelle, l'escalade (animation à déplacement intégré) est jouée 2× plus vite.
        static Locomotion4[] _locos = new Locomotion4[0];
        static float _locosAt = -100f;
        /// <summary>Personnages recensés (FindObjectsOfType au plus toutes les 2 s), partagés avec les outils améliorés.</summary>
        internal static Locomotion4[] Personnages(bool forcer)
        {
            float now = Time.realtimeSinceStartup;
            if (forcer || now - _locosAt > 2f) { _locos = UnityEngine.Object.FindObjectsOfType<Locomotion4>(); _locosAt = now; }
            return _locos;
        }
        static readonly HashSet<Animator> _boosted = new HashSet<Animator>();
        /// <summary>Vrai si cet Animator grimpe le long d'une échelle (vitesse écrite par l'échelle : les outils améliorés n'y touchent pas).</summary>
        internal static bool Boost(Animator a) { return a != null && _boosted.Contains(a); }
        static AccessTools.FieldRef<Locomotion4, Animator> _anim;
        // 0.1.1 : IsClimbing appelé par un délégué (avant : Traverse.Create à chaque image pour chaque Bricktron près d'une
        // échelle, soit plusieurs objets alloués par image pendant une construction en colonne).
        delegate bool EstEnEscalade(Locomotion4 l);
        static EstEnEscalade _isClimbing;
        static bool _isClimbingCherche;
        static bool Climbing(Locomotion4 l)
        {
            if (!_isClimbingCherche)
            {
                _isClimbingCherche = true;
                try
                {
                    var m = AccessTools.Method(typeof(Locomotion4), "IsClimbing");
                    if (m != null && m.ReturnType == typeof(bool) && m.GetParameters().Length == 0)
                        _isClimbing = (EstEnEscalade)Delegate.CreateDelegate(typeof(EstEnEscalade), m);
                }
                catch (Exception e) { Plugin.Log.LogWarning("[Échelle] Locomotion4.IsClimbing inutilisable : " + e.Message); }
            }
            if (_isClimbing == null) return false;
            try { return _isClimbing(l); } catch { return false; }
        }

        static readonly List<Animator> _boostesMorts = new List<Animator>();
        static void ClimbBoost()
        {
            float k = Plugin.LadderClimbSpeed.Value;
            if (_near.Count == 0 && _boosted.Count == 0) return;
            try
            {
                if (_anim == null) _anim = AccessTools.FieldRefAccess<Locomotion4, Animator>("animator");
                bool recense = Time.realtimeSinceStartup - _locosAt > 2f;
                if (recense) Personnages(true);
                for (int i = 0; i < _locos.Length; i++)
                {
                    Locomotion4 l = _locos[i];
                    if (l == null) continue;
                    Animator a = _anim(l);
                    if (a == null) continue;
                    bool want = k > 1f && IsNear(((Component)(object)l).transform.position) && Climbing(l);
                    if (want) { if (_boosted.Add(a)) a.speed = k; }
                    else if (_boosted.Count > 0 && _boosted.Remove(a)) a.speed = 1f;
                }
                // animateurs détruits : nettoyés au recensement seulement (sans lambda ni parcours à chaque image)
                if (recense && _boosted.Count > 0)
                {
                    _boostesMorts.Clear();
                    foreach (Animator a in _boosted) if (a == null) _boostesMorts.Add(a);
                    for (int i = 0; i < _boostesMorts.Count; i++) _boosted.Remove(_boostesMorts[i]);
                    _boostesMorts.Clear();
                }
            }
            catch { }
        }

        // ---------- Étape 2 : grimper chargé le long d'une échelle ----------
        // Cases « proches d'une échelle » : cases de l'échelle élargies de 1 (x, z) et de 1 en hauteur.
        static readonly HashSet<XYZ> _near = new HashSet<XYZ>();
        static readonly Dictionary<EchelleMarqueur, List<XYZ>> _cells = new Dictionary<EchelleMarqueur, List<XYZ>>();
        internal static int Count { get { return _cells.Count; } }
        // 0.1.1 : parcours direct des clés (avant : copie dans une nouvelle liste à chaque balayage)
        internal static Dictionary<EchelleMarqueur, List<XYZ>>.KeyCollection Markers { get { return _cells.Keys; } }
        // incrémenté à chaque changement des cases d'une échelle : EchelleChemin ne recalcule les colonnes que s'il change
        internal static int Version;
        static readonly System.Diagnostics.Stopwatch _chrono = new System.Diagnostics.Stopwatch();

        internal static void SetCells(EchelleMarqueur m, List<XYZ> cells)
        {
            _chrono.Reset(); _chrono.Start();
            long mem0 = GC.GetTotalMemory(false);
            if (cells == null) { if (!_cells.Remove(m)) return; } else _cells[m] = cells;
            Version++;
            _near.Clear();
            foreach (List<XYZ> l in _cells.Values)
                foreach (XYZ c in l)
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                            for (int dz = -1; dz <= 1; dz++)
                                _near.Add(new XYZ(c.x + dx, c.y + dy, c.z + dz));
            _chrono.Stop();
            string mesure;
            if (EchelleChemin.Depasse(_chrono, mem0, out mesure))
                Plugin.Log.LogWarning("[Échelle] mesure : SetCells " + mesure + " (" + _cells.Count + " échelle(s), " + _near.Count + " case(s) proches).");
        }

        internal static bool IsNear(XYZ p) { return _near.Count > 0 && _near.Contains(p); }
        internal static bool IsNear(Vector3 w)
        {
            return _near.Count > 0 && _near.Contains(new XYZ(Mathf.FloorToInt(w.x), Mathf.FloorToInt(w.y), Mathf.FloorToInt(w.z)));
        }

        // SearchPathRequest.BranchEvaluator.CanCross : une branche d'escalade refusée (Bricktron chargé : StepDown accepté)
        // est acceptée si elle longe une échelle.
        public static void CanCrossPostfix(SearchPathRequest.BranchEvaluator __instance, PathBranch branch, ref bool __result)
        {
            if (__result || _near.Count == 0) return;
            try
            {
                if (branch.Type != PathBranch.BranchType.Climbing || __instance.AcceptedType != PathBranch.BranchType.StepDown) return;
                PathNode n = branch.Node;
                if (n.Lod != 0) return;
                XYZ p = n.RepresentativePosition;
                if (!_near.Contains(p)) return;
                __result = n.IsFull || __instance.PresenceTest == null || __instance.PresenceTest(p);
            }
            catch { }
        }

        // Locomotion4.CanClimb (vérifié au moment de grimper) : vrai à côté d'une échelle.
        public static void CanClimbPostfix(Locomotion4 __instance, ref bool __result)
        {
            if (__result || _near.Count == 0) return;
            try { if (IsNear(((Component)(object)__instance).transform.position)) __result = true; } catch { }
        }
    }

    // Posé sur le modèle de l'échelle : enregistre les cases qu'elle occupe (recalculées si elle bouge).
    public class EchelleMarqueur : MonoBehaviour
    {
        public bool Half;   // demi-échelle (1 bloc)
        Vector3 _lastPos = new Vector3(float.NaN, 0, 0);
        Quaternion _lastRot;
        float _next;

        void OnEnable() { _lastPos = new Vector3(float.NaN, 0, 0); _next = 0f; }
        void OnDisable() { Echelle.SetCells(this, null); }
        void OnDestroy() { Echelle.SetCells(this, null); }

        static readonly MaterialPropertyBlock _empty = new MaterialPropertyBlock();
        void KeepWood()
        {
            Material w = Fabrique.Bois;
            if (w == null) return;
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || mf.sharedMesh.name != "CsrEchelle") continue;
                if (r.sharedMaterial != w) r.sharedMaterial = w;
                r.SetPropertyBlock(_empty);
            }
        }

        void Update()
        {
            if (Time.realtimeSinceStartup < _next) return;
            _next = Time.realtimeSinceStartup + 1f;
            try { Fabrique.TryPlank(); KeepWood(); } catch { }
            Transform t = transform;
            if (t.position == _lastPos && t.rotation == _lastRot) return;
            _lastPos = t.position; _lastRot = t.rotation;
            Bounds b = new Bounds(t.position, Vector3.zero);
            bool any = false;
            // 0.1.2 (partie du 18/12) : seuls les maillages non vides comptent. Les maillages vidés (« CsrVide », cadre et
            // toile du tableau d'origine) ont une boîte de taille nulle placée à l'origine du monde : englobée, elle faisait
            // une boîte de ~540 × 137 × 622 cases, soit des dizaines de millions de cases ajoutées à la liste (1 à 1,5 Go
            // alloués et ~1 s de calcul à chaque échelle posée ou chargée), avant de n'en garder que 64.
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf != null && (mf.sharedMesh == null || mf.sharedMesh.vertexCount == 0)) continue;
                Bounds rb = r.bounds;
                if (rb.size.sqrMagnitude < 1e-6f || (rb.center - t.position).sqrMagnitude > 64f) continue;
                if (!any) { b = rb; any = true; } else b.Encapsulate(rb);
            }
            var cells = new List<XYZ>(8);
            Vector3 mn = b.min + Vector3.one * 0.05f, mx = b.max - Vector3.one * 0.05f;
            // garde-fou : 64 cases au plus, sans jamais parcourir une boîte démesurée
            for (int x = Mathf.FloorToInt(mn.x); x <= Mathf.FloorToInt(mx.x) && cells.Count < 64; x++)
                for (int y = Mathf.FloorToInt(mn.y); y <= Mathf.FloorToInt(mx.y) && cells.Count < 64; y++)
                    for (int z = Mathf.FloorToInt(mn.z); z <= Mathf.FloorToInt(mx.z) && cells.Count < 64; z++)
                        cells.Add(new XYZ(x, y, z));
            Echelle.SetCells(this, cells);
        }
    }
}

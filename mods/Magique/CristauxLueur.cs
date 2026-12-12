// Lueur bleue des cristaux (v0.32). Les blocs de roche cristalline (terrain) n'ont pas de lueur comme le soufre.
// Autour du point regardé par la caméra, le plugin repère les blocs de cristal bleu à l'air libre (une face non couverte)
// et pose sur chaque face visible un halo bleu (image additive tournée vers la caméra, qui palpite doucement), plus
// quelques lumières bleues sur les plus proches. Les halos disparaissent quand le bloc est miné.
// Exploration par tranches (quelques milliers de cases par image) pour ne pas ralentir le jeu.
using System;
using System.Collections.Generic;
using Brix.Engine;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Magique
{
    public class CristauxLueur : MonoBehaviour
    {
        internal static readonly HashSet<int> CrystalIds = new HashSet<int>();   // identifiants de blocs (BlockInfo.ID)
        const int R = 22, H = 14, PerFrame = 5000, MaxHalos = 500, MaxLights = 6;

        class Halo { public GameObject go; public Vector3 pos; public float phase; public bool seen; }
        readonly Dictionary<long, Halo> _halos = new Dictionary<long, Halo>();
        XYZ _center; int _cursor = -1, _total;
        Material _mat;
        Mesh _quad;
        readonly List<Light> _lights = new List<Light>();
        static readonly XYZ[] Faces = { new XYZ(1, 0, 0), new XYZ(-1, 0, 0), new XYZ(0, 1, 0), new XYZ(0, -1, 0), new XYZ(0, 0, 1), new XYZ(0, 0, -1) };

        // Voxel.GetID n'est pas public : délégué créé une fois par réflexion (rapide)
        static Func<XYZ, int> _getId;
        static int GetId(XYZ p)
        {
            if (_getId == null)
            {
                System.Reflection.MethodInfo m = HarmonyLib.AccessTools.Method(typeof(Voxel), "GetID", new[] { typeof(XYZ) });
                if (m == null) throw new Exception("Voxel.GetID introuvable");
                try
                {
                if (m.ReturnType == typeof(int)) _getId = (Func<XYZ, int>)Delegate.CreateDelegate(typeof(Func<XYZ, int>), m);
                else if (m.ReturnType == typeof(ushort)) { var d = (Func<XYZ, ushort>)Delegate.CreateDelegate(typeof(Func<XYZ, ushort>), m); _getId = x => d(x); }
                else if (m.ReturnType == typeof(byte)) { var d = (Func<XYZ, byte>)Delegate.CreateDelegate(typeof(Func<XYZ, byte>), m); _getId = x => d(x); }
                else if (m.ReturnType == typeof(short)) { var d = (Func<XYZ, short>)Delegate.CreateDelegate(typeof(Func<XYZ, short>), m); _getId = x => d(x); }
                else _getId = x => Convert.ToInt32(m.Invoke(null, new object[] { x }));
                }
                catch { _getId = x => Convert.ToInt32(m.Invoke(null, new object[] { x })); }
            }
            return _getId(p);
        }

        static long Key(XYZ p, int f) { return (((long)(p.x & 0xFFFFF) << 40) | ((long)(p.y & 0xFFFF) << 24) | ((long)(p.z & 0xFFFFF) << 4) | (long)f); }

        // matériau de halo partagé (aussi utilisé par les palettes)
        static Material _shared; static Mesh _sharedQuad;
        internal static bool Shared(out Material mat, out Mesh quad)
        {
            mat = _shared; quad = _sharedQuad;
            if (_shared != null) return true;
            var tmp = new GameObject("CsrLueurInit").AddComponent<CristauxLueur>();
            tmp.enabled = false;
            bool ok = tmp.Ready();
            if (ok) { _shared = tmp._mat; _sharedQuad = tmp._quad; foreach (Light l in tmp._lights) if (l != null) l.transform.SetParent(null); }
            foreach (Light l in tmp._lights) if (l != null) Destroy(l.gameObject);
            Destroy(tmp.gameObject);
            mat = _shared; quad = _sharedQuad;
            return ok;
        }

        bool Ready()
        {
            if (_mat != null) return true;
            Shader sh = Shader.Find("Particles/Additive") ?? Shader.Find("Legacy Shaders/Particles/Additive") ?? Shader.Find("Mobile/Particles/Additive");
            if (sh == null) { enabled = false; Plugin.Log.LogWarning("[Lueur] aucun shader additif disponible, lueur désactivée."); return false; }
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp, name = "CsrLueur" };
            var px = new Color32[S * S];
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float dx = (i + 0.5f) / S * 2f - 1f, dy = (j + 0.5f) / S * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d); a = a * a;
                    // v0.33.2 : couleur prémultipliée (le shader additif ignore la transparence : sans ça, carré bleu plein)
                    byte b = (byte)(255 * a);
                    px[j * S + i] = new Color32(b, b, b, b);
                }
            tex.SetPixels32(px); tex.Apply();
            _mat = new Material(sh) { name = "CsrLueurBleue", mainTexture = tex };
            if (_mat.HasProperty("_TintColor")) _mat.SetColor("_TintColor", new Color(0.25f, 0.55f, 1f, 0.55f));
            else _mat.color = new Color(0.25f, 0.55f, 1f, 0.55f);
            _quad = new Mesh { name = "CsrLueurQuad" };
            _quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) };
            _quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            _quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            _quad.RecalculateBounds();
            for (int i = 0; i < MaxLights; i++)
            {
                var lg = new GameObject("CsrLueurLumiere");
                lg.transform.SetParent(transform, false);
                Light l = lg.AddComponent<Light>();
                l.type = LightType.Point; l.color = new Color(0.35f, 0.6f, 1f); l.range = 4f; l.intensity = 1.3f; l.enabled = false;
                _lights.Add(l);
            }
            return true;
        }

        void Update()
        {
            if (CrystalIds.Count == 0 || !Plugin.CrystalGlow.Value) { if (_halos.Count > 0) Clear(); return; }
            Camera cam = Camera.main;
            if (cam == null || !Ready()) return;
            try
            {
                if (_cursor < 0)
                {
                    // début d'un balayage : centré sur le point du sol regardé
                    Vector3 c = cam.transform.position + cam.transform.forward * 50f;
                    RaycastHit hit;
                    if (Physics.Raycast(cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)), out hit, 600f)) c = hit.point;
                    _center = XYZ.FromVector3(c);
                    _cursor = 0; _total = (2 * R + 1) * (2 * R + 1) * (2 * H + 1);
                    foreach (Halo h in _halos.Values) h.seen = false;
                }
                int end = Mathf.Min(_total, _cursor + PerFrame);
                int w = 2 * R + 1;
                for (; _cursor < end; _cursor++)
                {
                    int i = _cursor % w, k = (_cursor / w) % w, j = _cursor / (w * w);
                    var p = new XYZ(_center.x + i - R, _center.y + j - H, _center.z + k - R);
                    int id;
                    try { id = GetId(p); } catch { continue; }
                    if (!CrystalIds.Contains(id)) continue;
                    for (int f = 0; f < Faces.Length; f++)
                    {
                        XYZ n = p + Faces[f];
                        if (Voxel.IsFull(n)) continue;
                        long key = Key(p, f);
                        Halo h;
                        if (!_halos.TryGetValue(key, out h))
                        {
                            if (_halos.Count >= MaxHalos) continue;
                            h = new Halo { pos = p.ToVector3() + Faces[f].ToVector3() * 0.55f, phase = UnityEngine.Random.value * 6.28f };
                            h.go = new GameObject("CsrLueur");
                            h.go.transform.SetParent(transform, false);
                            h.go.transform.position = h.pos;
                            h.go.AddComponent<MeshFilter>().sharedMesh = _quad;
                            var r = h.go.AddComponent<MeshRenderer>(); r.sharedMaterial = _mat;
                            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                            _halos[key] = h;
                        }
                        h.seen = true;
                    }
                }
                if (_cursor >= _total)
                {
                    // fin du balayage : on retire les halos des blocs minés ou sortis de la zone
                    var gone = new List<long>();
                    foreach (var kv in _halos) if (!kv.Value.seen) gone.Add(kv.Key);
                    foreach (long g in gone) { Destroy(_halos[g].go); _halos.Remove(g); }
                    _cursor = -1;
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Lueur] " + e.Message); _cursor = -1; }
        }

        void LateUpdate()
        {
            if (_halos.Count == 0) { foreach (Light l in _lights) if (l != null) l.enabled = false; return; }
            Camera cam = Camera.main;
            if (cam == null) return;
            Quaternion face = cam.transform.rotation;
            float t = Time.time;
            Vector3 cp = _center.ToVector3();
            // lumières sur les halos les plus proches du centre regardé
            var best = new List<Halo>();
            foreach (Halo h in _halos.Values)
            {
                if (h.go == null) continue;
                h.go.transform.rotation = face;
                float s = 1.25f + 0.2f * Mathf.Sin(t * 1.6f + h.phase);
                h.go.transform.localScale = new Vector3(s, s, s);
                if (best.Count < MaxLights) best.Add(h);
                else
                {
                    int worst = 0; float wd = -1f;
                    for (int i = 0; i < best.Count; i++) { float d = (best[i].pos - cp).sqrMagnitude; if (d > wd) { wd = d; worst = i; } }
                    if ((h.pos - cp).sqrMagnitude < wd) best[worst] = h;
                }
            }
            for (int i = 0; i < _lights.Count; i++)
            {
                Light l = _lights[i];
                if (l == null) continue;
                if (i < best.Count) { l.enabled = true; l.transform.position = best[i].pos; l.intensity = 1.1f + 0.3f * Mathf.Sin(t * 1.6f + best[i].phase); }
                else l.enabled = false;
            }
        }

        void Clear()
        {
            foreach (Halo h in _halos.Values) if (h.go != null) Destroy(h.go);
            _halos.Clear();
            foreach (Light l in _lights) if (l != null) l.enabled = false;
            _cursor = -1;
        }
    }
}

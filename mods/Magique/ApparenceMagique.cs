// 0.1.1 : outils communs de l'apparence magique (autel de la fournaise, arche du portail).
//
//  - Maillages procéduraux (pavés, cylindres, anneaux, prismes effilés, voussoirs) : tout est construit à l'exécution,
//    aucun modèle ni texture n'est livré avec le plugin.
//  - Matières : pierre (matière des blocs de pierre du jeu, repli : texture de pierre générée), cristal (matière du cristal
//    brut), voile (cristal rendu transparent si un shader le permet), particules (matière de l'éclat de cristal du jeu).
//  - Masquage du modèle d'origine (maillages remplacés par un maillage vide : résiste aux SetActive du jeu).
//  - Relevé unique de la hiérarchie et des rendus d'un modèle (journal).
using System;
using System.Collections.Generic;
using System.Text;
using Brix.External.Factories;
using UnityEngine;

namespace CastleStoryRework.Magique
{
    // Petit constructeur de maillage à facettes (normales plates, UV projetés sur chaque face, 1 unité = 1 répétition).
    // ZoneUv : si elle est donnée (matière d'un bloc du jeu dont la texture est un atlas), les UV de chaque face sont
    // ramenés dans cette zone (au plus une répétition par face, réduite si la face est plus grande) : pas de débordement
    // sur les cases voisines de l'atlas.
    internal sealed class Maillage
    {
        readonly List<Vector3> _v = new List<Vector3>();
        readonly List<Vector3> _n = new List<Vector3>();
        readonly List<Vector2> _uv = new List<Vector2>();
        readonly List<int> _t = new List<int>();
        public Matrix4x4 M = Matrix4x4.identity;
        public float EchelleUv = 1f;
        public Rect? ZoneUv;

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 dehors)
        {
            a = M.MultiplyPoint3x4(a); b = M.MultiplyPoint3x4(b); c = M.MultiplyPoint3x4(c);
            dehors = M.MultiplyVector(dehors);
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-10f) return;
            n.Normalize();
            if (Vector3.Dot(n, dehors) < 0f) { Vector3 x = b; b = c; c = x; n = -n; }
            Vector3 t1 = (b - a).normalized, t2 = Vector3.Cross(n, t1);
            int i0 = _v.Count;
            Add(a, n, t1, t2); Add(b, n, t1, t2); Add(c, n, t1, t2);
            DansZone(i0, 3);
            _t.Add(i0); _t.Add(i0 + 1); _t.Add(i0 + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 dehors)
        {
            Vector3 wa = M.MultiplyPoint3x4(a), wb = M.MultiplyPoint3x4(b), wc = M.MultiplyPoint3x4(c), wd = M.MultiplyPoint3x4(d);
            Vector3 wo = M.MultiplyVector(dehors);
            Vector3 n = Vector3.Cross(wb - wa, wc - wa);
            if (n.sqrMagnitude < 1e-10f) n = Vector3.Cross(wc - wa, wd - wa);
            if (n.sqrMagnitude < 1e-10f) return;
            n.Normalize();
            if (Vector3.Dot(n, wo) < 0f) { Vector3 x = wb; wb = wd; wd = x; n = -n; }
            Vector3 t1 = (wb - wa).sqrMagnitude > 1e-10f ? (wb - wa).normalized : (wc - wa).normalized, t2 = Vector3.Cross(n, t1);
            int i0 = _v.Count;
            Add(wa, n, t1, t2); Add(wb, n, t1, t2); Add(wc, n, t1, t2); Add(wd, n, t1, t2);
            DansZone(i0, 4);
            _t.Add(i0); _t.Add(i0 + 1); _t.Add(i0 + 2); _t.Add(i0); _t.Add(i0 + 2); _t.Add(i0 + 3);
        }

        void Add(Vector3 p, Vector3 n, Vector3 t1, Vector3 t2)
        {
            _v.Add(p); _n.Add(n);
            _uv.Add(new Vector2(Vector3.Dot(p, t1) * EchelleUv, Vector3.Dot(p, t2) * EchelleUv));
        }

        // UV de la face [i0, i0 + nb) : origine au coin bas-gauche de la face, au plus une répétition, puis dans ZoneUv
        void DansZone(int i0, int nb)
        {
            if (!ZoneUv.HasValue) return;
            Rect z = ZoneUv.Value;
            float u0 = float.MaxValue, v0 = float.MaxValue, u1 = float.MinValue, v1 = float.MinValue;
            for (int i = i0; i < i0 + nb; i++)
            {
                Vector2 t = _uv[i];
                if (t.x < u0) u0 = t.x; if (t.y < v0) v0 = t.y;
                if (t.x > u1) u1 = t.x; if (t.y > v1) v1 = t.y;
            }
            float k = 1f / Mathf.Max(1f, Mathf.Max(u1 - u0, v1 - v0));
            for (int i = i0; i < i0 + nb; i++)
            {
                Vector2 t = _uv[i];
                _uv[i] = new Vector2(z.x + (t.x - u0) * k * z.width, z.y + (t.y - v0) * k * z.height);
            }
        }

        // hexaèdre quelconque : 0-3 bas, 4-7 haut (même ordre de tour)
        public void Hexa(Vector3[] c)
        {
            Vector3 ctr = Vector3.zero;
            for (int i = 0; i < 8; i++) ctr += c[i];
            ctr /= 8f;
            Face(c[0], c[1], c[2], c[3], ctr); Face(c[4], c[5], c[6], c[7], ctr);
            for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; Face(c[i], c[j], c[j + 4], c[i + 4], ctr); }
        }

        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 ctr) { Quad(a, b, c, d, (a + b + c + d) * 0.25f - ctr); }

        public void Pave(Vector3 min, Vector3 max)
        {
            Hexa(new[]
            {
                new Vector3(min.x, min.y, min.z), new Vector3(max.x, min.y, min.z), new Vector3(max.x, min.y, max.z), new Vector3(min.x, min.y, max.z),
                new Vector3(min.x, max.y, min.z), new Vector3(max.x, max.y, min.z), new Vector3(max.x, max.y, max.z), new Vector3(min.x, max.y, max.z),
            });
        }

        // tronc de cône vertical (r0 en bas, r1 en haut), centré sur (x, z), avec couvercles
        public void Cylindre(Vector3 bas, float r0, float r1, float h, int cotes, bool couvercles)
        {
            for (int i = 0; i < cotes; i++)
            {
                float a0 = i * Mathf.PI * 2f / cotes, a1 = (i + 1) * Mathf.PI * 2f / cotes;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 p0 = bas + d0 * r0, p1 = bas + d1 * r0, p2 = bas + d1 * r1 + Vector3.up * h, p3 = bas + d0 * r1 + Vector3.up * h;
                Quad(p0, p1, p2, p3, d0 + d1);
                if (couvercles)
                {
                    Tri(bas, p0, p1, Vector3.down);
                    if (r1 > 0.001f) Tri(bas + Vector3.up * h, p3, p2, Vector3.up);
                }
            }
        }

        // anneau (tube) vertical : parois extérieure et intérieure, dessus et dessous
        public void Anneau(Vector3 bas, float rExt, float rInt, float h, int cotes)
        {
            Vector3 up = Vector3.up * h;
            for (int i = 0; i < cotes; i++)
            {
                float a0 = i * Mathf.PI * 2f / cotes, a1 = (i + 1) * Mathf.PI * 2f / cotes;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 e0 = bas + d0 * rExt, e1 = bas + d1 * rExt, i0 = bas + d0 * rInt, i1 = bas + d1 * rInt;
                Quad(e0, e1, e1 + up, e0 + up, d0 + d1);
                Quad(i0, i1, i1 + up, i0 + up, -(d0 + d1));
                Quad(i0 + up, i1 + up, e1 + up, e0 + up, Vector3.up);
                Quad(i0, i1, e1, e0, Vector3.down);
            }
        }

        // prisme effilé (cristal) : base de rayon r0, rayon r1 à hCorps, pointe à h
        public void Prisme(Vector3 bas, float r0, float r1, float hCorps, float h, int cotes)
        {
            Vector3 pointe = bas + Vector3.up * h;
            for (int i = 0; i < cotes; i++)
            {
                float a0 = i * Mathf.PI * 2f / cotes, a1 = (i + 1) * Mathf.PI * 2f / cotes;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 p0 = bas + d0 * r0, p1 = bas + d1 * r0, p2 = bas + d1 * r1 + Vector3.up * hCorps, p3 = bas + d0 * r1 + Vector3.up * hCorps;
                Quad(p0, p1, p2, p3, d0 + d1);
                Tri(p3, p2, pointe, d0 + d1 + Vector3.up);
                Tri(bas, p0, p1, Vector3.down);
            }
        }

        public bool Vide { get { return _v.Count == 0; } }

        public Mesh Construire(string nom)
        {
            var m = new Mesh { name = nom };
            m.SetVertices(_v); m.SetNormals(_n); m.SetUVs(0, _uv);
            m.SetTriangles(_t, 0);
            m.RecalculateBounds();
            CastleStoryRework.AI.Fabrique.Tangents(m);
            return m;
        }
    }

    internal static class ApparenceMagique
    {
        internal static readonly Factory.AssetKey CleCristal = new Factory.AssetKey("RawResources", "RawBlueCrystal");
        static Mesh _vide;
        internal static Mesh Vide { get { if (_vide == null) _vide = new Mesh { name = "CsrVide" }; return _vide; } }

        // ---------------------------------------------------------------- objets
        internal static GameObject Enfant(Transform parent, string nom, Mesh mesh, Material mat)
        {
            var g = new GameObject(nom);
            g.transform.SetParent(parent, false);
            if (mesh != null)
            {
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            return g;
        }

        // Repère « en unités du monde » sous la racine : même axes que la racine, échelle compensée
        internal static Transform Repere(GameObject go, string nom, Vector3 positionLocale)
        {
            var g = new GameObject(nom);
            g.transform.SetParent(go.transform, false);
            g.transform.localPosition = positionLocale;
            g.transform.localRotation = Quaternion.identity;
            Vector3 s = go.transform.lossyScale;
            g.transform.localScale = new Vector3(1f / Mathf.Max(0.001f, Mathf.Abs(s.x)), 1f / Mathf.Max(0.001f, Mathf.Abs(s.y)), 1f / Mathf.Max(0.001f, Mathf.Abs(s.z)));
            return g.transform;
        }

        // Boîte de l'objet dans le repère de la racine, en unités du monde : collider, sinon rendus
        internal static bool Boite(GameObject go, out Vector3 centreLocal, out Vector3 tailleMonde, out string source)
        {
            Vector3 s = go.transform.lossyScale;
            Vector3 abs = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            BoxCollider bc = go.GetComponent<BoxCollider>();
            if (bc != null && bc.size.sqrMagnitude > 0.01f)
            {
                centreLocal = bc.center; tailleMonde = Vector3.Scale(bc.size, abs); source = "boîte de sélection";
                return true;
            }
            bool any = false; Bounds b = new Bounds();
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            centreLocal = any ? go.transform.InverseTransformPoint(b.center) : Vector3.zero;
            tailleMonde = any ? b.size : Vector3.one;
            source = any ? "rendus" : "aucune";
            return any;
        }

        // Repère sous un transform quelconque (rendu d'origine) : suit ce rendu là où le jeu l'affiche, échelle compensée
        internal static Transform Repere(Transform parent, string nom, Vector3 positionLocale)
        {
            var g = new GameObject(nom);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = positionLocale;
            g.transform.localRotation = Quaternion.identity;
            Vector3 s = parent.lossyScale;
            g.transform.localScale = new Vector3(1f / Mathf.Max(0.001f, Mathf.Abs(s.x)), 1f / Mathf.Max(0.001f, Mathf.Abs(s.y)), 1f / Mathf.Max(0.001f, Mathf.Abs(s.z)));
            return g.transform;
        }

        // Rendu principal (plus gros maillage) et bornes de son maillage, dans le repère de son transform ; avant masquage
        internal static Renderer RenduPrincipal(GameObject go, out Bounds bornes)
        {
            Renderer best = null; bornes = new Bounds(); float vol = -1f;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || SousCsr(r.transform, go.transform)) continue;
                MeshFilter mf = r.GetComponent<MeshFilter>();
                Mesh m = mf != null ? mf.sharedMesh : (r is SkinnedMeshRenderer ? ((SkinnedMeshRenderer)r).sharedMesh : null);
                if (m == null || m == _vide) continue;
                Vector3 t = m.bounds.size;
                float v = t.x * t.y * t.z + t.sqrMagnitude * 0.001f;
                if (v > vol) { vol = v; best = r; bornes = m.bounds; }
            }
            return best;
        }

        // vrai si t (hors racine) est sous un enfant ajouté par nous (nom « Csr… »)
        internal static bool SousCsr(Transform t, Transform racine)
        {
            for (; t != null && t != racine; t = t.parent)
                if (t.name.StartsWith("Csr", StringComparison.Ordinal)) return true;
            return false;
        }

        // Remasque les rendus d'origine que le jeu aurait rétablis (nos enfants « Csr… » exceptés) ; rend le nombre corrigé
        internal static int Remasquer(GameObject go)
        {
            int n = 0;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (SousCsr(r.transform, go.transform)) continue;
                MeshFilter mf = r.GetComponent<MeshFilter>();
                var smr = r as SkinnedMeshRenderer;
                if (mf != null) { if (mf.sharedMesh != Vide) { mf.sharedMesh = Vide; n++; } }
                else if (smr != null) { if (smr.sharedMesh != Vide) { smr.sharedMesh = Vide; n++; } }
                else if (r.enabled) { r.enabled = false; n++; }
            }
            return n;
        }

        // Masque tous les rendus actuels de l'objet ; rend la première matière trouvée (matière fantôme d'un plan)
        internal static int MasquerOrigine(GameObject go, out Material premiere)
        {
            premiere = null;
            int n = 0;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (premiere == null && !(r is ParticleSystemRenderer))
                    foreach (Material m in r.sharedMaterials) if (m != null) { premiere = m; break; }
                MeshFilter mf = r.GetComponent<MeshFilter>();
                var smr = r as SkinnedMeshRenderer;
                if (mf != null) mf.sharedMesh = Vide;
                else if (smr != null) smr.sharedMesh = Vide;
                else
                {
                    r.enabled = false;
                    ParticleSystem ps = r.GetComponent<ParticleSystem>();
                    if (ps != null) { var em = ps.emission; em.enabled = false; }
                }
                n++;
            }
            return n;
        }

        // Plan : inscrit les rendus construits sous « racine » dans la liste _renderers du StateRenderer du plan. Le jeu
        // n'applique la matière fantôme du placement (StateRenderer.UpdateRenderersMaterial, à chaque changement d'état
        // du plan) qu'aux rendus de cette liste ; elle est sérialisée ([SerializeField]) et remplie dans l'éditeur
        // (Setup est un [ContextMenu]), donc Instantiate la recopie avec des références vers les enfants du clone.
        // Sans cela, nos rendus gardaient la première matière du modèle (« BlueprintPrePass », passe de profondeur
        // invisible seule) : retour en jeu (Magique 0.2.0) « la fabrication de l'autel n'affiche pas le plan avant de le poser ».
        static System.Reflection.FieldInfo _champRendus;
        internal static int AjouterAuPlan(GameObject go, Transform racine)
        {
            if (go == null || racine == null) return -1;
            try
            {
                if (_champRendus == null)
                    _champRendus = typeof(Brix.Game.Components.StateRenderer).GetField("_renderers",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                if (_champRendus == null) { Plugin.Log.LogWarning("[Apparence] StateRenderer._renderers introuvable : plan sans fantôme."); return -1; }
                var sr = go.GetComponentInChildren<Brix.Game.Components.StateRenderer>(true);
                if (sr == null) { Plugin.Log.LogWarning("[Apparence] « " + go.name + " » : aucun StateRenderer, plan sans fantôme."); return -1; }
                var liste = _champRendus.GetValue(sr) as List<MeshRenderer>;
                if (liste == null) { liste = new List<MeshRenderer>(); _champRendus.SetValue(sr, liste); }
                int n = 0;
                foreach (MeshRenderer r in racine.GetComponentsInChildren<MeshRenderer>(true))
                    if (!liste.Contains(r)) { liste.Add(r); n++; }
                return n;
            }
            catch (Exception e) { Plugin.Log.LogError("[Apparence] fantôme du plan « " + go.name + " » : " + e.Message); return -1; }
        }

        // ---------------------------------------------------------------- matières
        internal static Material Cristal { get { return Portail.CrystalMat(); } }

        static Material _pierre; static bool _pierreFaite;
        static Rect? _zonePierre;
        // Zone UV de la texture de la pierre du jeu (case de l'atlas du bloc de pierre), null pour la texture générée
        internal static Rect? ZonePierre { get { return _zonePierre; } }

        // blocs de pierre du jeu essayés dans l'ordre : leur matière est celle des blocs posés (DefaultVoxelDisplayDataGenerator
        // lit Factory.Peek(clé).GetComponent<MeshRenderer>().sharedMaterials)
        static readonly string[] BlocsPierre = { "Stone_Brick", "Stone_DoubleBrick", "Stone_Column_Middle", "Stone_Arch" };

        // Pierre : matière des blocs de pierre du jeu (retour en jeu 0.1.1 : « il faudrait appliquer la même texture que la
        // pierre du jeu sur le portail et la fournaise magique »). Matière partagée du modèle de bloc, jamais modifiée ; les
        // UV du maillage sont ramenés dans la zone que le bloc utilise dans sa texture. Repli : texture de pierre générée
        // (« CsrPierre », Legacy Shaders/Diffuse). Avant : on copiait la première matière du modèle source, et pour la
        // fournaise c'était « Furnace_GlowShadow », la lueur émissive du foyer (pierre orange vif) : la source ne sert plus
        // qu'au journal.
        internal static Material Pierre(GameObject source)
        {
            if (_pierreFaite) return _pierre;
            _pierreFaite = true;
            string essais = "";
            foreach (string nom in BlocsPierre)
            {
                try
                {
                    var cle = new Factory.AssetKey("Blocks", nom);
                    if (!Factory.Exist(cle)) { essais += " " + nom + " absent ;"; continue; }
                    GameObject bloc = Factory.Peek(cle);
                    MeshRenderer r = bloc != null ? bloc.GetComponent<MeshRenderer>() : null;
                    MeshFilter f = bloc != null ? bloc.GetComponent<MeshFilter>() : null;
                    Material m = r != null ? r.sharedMaterial : null;
                    if (m == null || m.shader == null) { essais += " " + nom + " sans matière ;"; continue; }
                    Rect zone = new Rect(0f, 0f, 1f, 1f);
                    string zoneTexte = "texture entière (pas d'UV lisibles sur le bloc)";
                    Mesh mesh = f != null ? f.sharedMesh : null;
                    Vector2[] uv = mesh != null ? mesh.uv : null;
                    if (uv != null && uv.Length > 0)
                    {
                        float u0 = float.MaxValue, v0 = float.MaxValue, u1 = float.MinValue, v1 = float.MinValue;
                        foreach (Vector2 t in uv)
                        {
                            if (t.x < u0) u0 = t.x; if (t.y < v0) v0 = t.y;
                            if (t.x > u1) u1 = t.x; if (t.y > v1) v1 = t.y;
                        }
                        // zone entièrement dans [0, 1] et non vide : case d'atlas ; sinon (UV répétés) texture entière
                        if (u1 - u0 > 0.001f && v1 - v0 > 0.001f && u0 >= -0.001f && v0 >= -0.001f && u1 <= 1.001f && v1 <= 1.001f)
                        {
                            zone = Rect.MinMaxRect(u0, v0, u1, v1);
                            zoneTexte = "zone UV du bloc (" + u0.ToString("0.###") + ", " + v0.ToString("0.###") + ") → (" +
                                        u1.ToString("0.###") + ", " + v1.ToString("0.###") + ")";
                        }
                        else zoneTexte = "texture entière (UV du bloc hors [0, 1] : " + u0.ToString("0.##") + "…" + u1.ToString("0.##") + ")";
                    }
                    _pierre = m;
                    _zonePierre = zone;
                    Texture tex = m.HasProperty("_MainTex") ? m.mainTexture : null;
                    Plugin.Log.LogInfo("[Apparence magique] matière de pierre : trouvée, celle du bloc « Blocks/" + nom + " » : « " + m.name +
                                       " », shader « " + m.shader.name + " », texture « " + (tex != null ? tex.name : "aucune en _MainTex") + " », " +
                                       zoneTexte + (r.sharedMaterials.Length > 1 ? " (" + r.sharedMaterials.Length + " matières sur le bloc, la première est prise)" : "") +
                                       " ; matières du modèle source ignorées : " + MatieresDe(source) + ".");
                    return _pierre;
                }
                catch (Exception e) { essais += " " + nom + " : " + e.Message + " ;"; }
            }
            _pierre = PierreGeneree(source, essais);
            return _pierre;
        }

        // repli : matière diffuse simple avec une texture de pierre générée (UV répétés, pas de zone)
        static Material PierreGeneree(GameObject source, string essais)
        {
            try
            {
                Shader s = null;
                foreach (string sn in new[] { "Legacy Shaders/Diffuse", "Diffuse", "Mobile/Diffuse", "Standard" })
                    if ((s = Shader.Find(sn)) != null) break;
                if (s == null) { Plugin.Log.LogWarning("[Apparence magique] matière de pierre : bloc de pierre du jeu introuvable (" + essais.Trim() + ") et aucun shader diffus trouvé."); return null; }
                Texture2D tex = TexturePierre();
                var p = new Material(s) { name = "CsrPierre" };
                p.mainTexture = tex;
                p.mainTextureScale = Vector2.one; p.mainTextureOffset = Vector2.zero;
                if (p.HasProperty("_Color")) p.color = Color.white;
                if (p.HasProperty("_EmissionColor")) p.SetColor("_EmissionColor", Color.black);
                _zonePierre = null;
                Plugin.Log.LogWarning("[Apparence magique] matière de pierre : repli sur la texture générée « " + p.name + " » (shader « " + s.name +
                                      " », " + tex.width + "×" + tex.height + ") : bloc de pierre du jeu introuvable (" + essais.Trim() +
                                      ") ; matières du modèle source ignorées : " + MatieresDe(source) + ".");
                return p;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Apparence magique] matière de pierre : " + e.Message); return null; }
        }

        // journal : « nom (shader, texture) » des matières d'un modèle
        static string MatieresDe(GameObject source)
        {
            if (source == null) return "aucune";
            var sb = new StringBuilder();
            var vues = new HashSet<Material>();
            foreach (Renderer r in source.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null || !vues.Add(m) || m.name.StartsWith("Csr") || m.name.StartsWith("Blueprint")) continue;
                    if (sb.Length > 0) sb.Append(" ; ");
                    Texture t = m.HasProperty("_MainTex") ? m.mainTexture : null;
                    sb.Append(m.name).Append(" (").Append(m.shader != null ? m.shader.name : "?").Append(", texture ").Append(t != null ? t.name : "aucune").Append(")");
                }
            }
            return sb.Length > 0 ? sb.ToString() : "aucune";
        }

        // pierres taillées gris-beige avec joints, 4 rangées décalées par répétition
        static Texture2D TexturePierre()
        {
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "CsrPierre", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            var rnd = new System.Random(48611);
            Color clair = new Color(0.70f, 0.67f, 0.61f), sombre = new Color(0.52f, 0.50f, 0.47f), joint = new Color(0.33f, 0.31f, 0.29f);
            float[] teinte = new float[16];
            for (int i = 0; i < teinte.Length; i++) teinte[i] = (float)rnd.NextDouble();
            for (int y = 0; y < S; y++)
            {
                int rang = y / 16;
                int decal = (rang % 2) * 16;
                for (int x = 0; x < S; x++)
                {
                    int xx = (x + decal) % S;
                    int bloc = rang * 2 + xx / 32;
                    bool j = (y % 16) < 2 || (xx % 32) < 2;
                    Color c = Color.Lerp(sombre, clair, 0.35f + 0.5f * teinte[bloc % teinte.Length]);
                    c *= 0.92f + 0.16f * (float)rnd.NextDouble();
                    if (j) c = joint;
                    px[y * S + x] = new Color32((byte)Mathf.Clamp(c.r * 255, 0, 255), (byte)Mathf.Clamp(c.g * 255, 0, 255), (byte)Mathf.Clamp(c.b * 255, 0, 255), 255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        static Material _voile; static bool _voileFait;
        // matière propre du voile (« CsrVoile »), null si Voile() a dû rendre la matière partagée du cristal
        internal static Material VoilePropre { get { return _voile; } }
        // Voile : cristal rendu transparent si un shader transparent du jeu est disponible, sinon la matière du cristal
        internal static Material Voile()
        {
            if (_voileFait) return _voile ?? Cristal;
            Material cr = Cristal;
            if (cr == null) return null;
            _voileFait = true;
            try
            {
                Shader s = null;
                foreach (string sn in new[] { "Legacy Shaders/Transparent/Diffuse", "Transparent/Diffuse", "Particles/Additive", "Legacy Shaders/Particles/Additive" })
                    if ((s = Shader.Find(sn)) != null) break;
                if (s != null)
                {
                    _voile = new Material(s) { name = "CsrVoile" };
                    if (cr.HasProperty("_MainTex")) _voile.mainTexture = cr.mainTexture;
                    if (_voile.HasProperty("_Color")) _voile.color = new Color(0.55f, 0.80f, 1f, 0.55f);
                    if (_voile.HasProperty("_TintColor")) _voile.SetColor("_TintColor", new Color(0.30f, 0.55f, 0.9f, 0.5f));
                }
                else
                {
                    _voile = new Material(cr) { name = "CsrVoile" };
                    if (_voile.HasProperty("_Color")) { Color c = _voile.color; c.a = 0.6f; _voile.color = c; }
                }
                Plugin.Log.LogInfo("[Apparence magique] voile : shader « " + _voile.shader.name + " »" + (s == null ? " (copie du cristal, pas de shader transparent trouvé)" : "") + ".");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Apparence magique] voile : " + e.Message); _voile = null; }
            return _voile ?? cr;
        }

        static Material _particules; static bool _particulesFait;
        internal static Material Particules()
        {
            if (_particulesFait) return _particules;
            _particulesFait = true;
            try
            {
                var k = new Factory.AssetKey("EffetsParticules", "BreakBlueCrystal");
                if (Factory.Exist(k))
                    foreach (ParticleSystemRenderer r in Factory.Peek(k).GetComponentsInChildren<ParticleSystemRenderer>(true))
                        if (r.sharedMaterial != null) { _particules = r.sharedMaterial; break; }
                if (_particules == null)
                {
                    Shader s = Shader.Find("Particles/Additive") ?? Shader.Find("Legacy Shaders/Particles/Additive");
                    if (s != null) _particules = new Material(s) { name = "CsrParticules" };
                }
                Plugin.Log.LogInfo("[Apparence magique] matière des particules : " + (_particules == null ? "aucune" : _particules.name) + ".");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Apparence magique] particules : " + e.Message); }
            return _particules;
        }

        // Système de particules « éclat » créé par le code (bleu clair, pas d'émission continue : Emit(n) à la demande)
        internal static ParticleSystem Eclat(Transform parent, string nom, float duree, float vitesse, float taille)
        {
            var g = new GameObject(nom);
            g.SetActive(false);
            g.transform.SetParent(parent, false);
            ParticleSystem ps = g.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false; main.playOnAwake = false; main.duration = 1f;
            main.startLifetime = duree; main.startSpeed = vitesse; main.startSize = taille;
            main.startColor = new Color(0.6f, 0.85f, 1f, 1f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;
            main.gravityModifier = -0.05f;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.1f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(new Color(0.7f, 0.9f, 1f), 0f), new GradientColorKey(new Color(0.3f, 0.6f, 1f), 1f) },
                         new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);
            var pr = g.GetComponent<ParticleSystemRenderer>();
            if (pr != null) { pr.sharedMaterial = Particules(); pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; pr.receiveShadows = false; }
            g.SetActive(true);
            return ps;
        }

        // ---------------------------------------------------------------- cristal du jeu (maillage)
        static Mesh _crMesh; static Quaternion _crRot; static Vector3 _crScale, _crBasCentre; static float _crHaut; static bool _crFait;
        static bool InfosCristal()
        {
            if (_crFait) return _crMesh != null;
            if (!Factory.Exist(CleCristal)) return false;
            _crFait = true;
            GameObject src = Factory.Peek(CleCristal);
            MeshFilter mf = src.GetComponentInChildren<MeshFilter>(true);
            if (mf == null || mf.sharedMesh == null) return false;
            _crMesh = mf.sharedMesh;
            _crRot = Quaternion.Inverse(src.transform.rotation) * mf.transform.rotation;
            _crScale = mf.transform.lossyScale;
            Bounds b = _crMesh.bounds;
            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), max = -min;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = _crRot * Vector3.Scale(_crScale, c);
                min = Vector3.Min(min, p); max = Vector3.Max(max, p);
            }
            _crHaut = Mathf.Max(0.01f, max.y - min.y);
            _crBasCentre = new Vector3((min.x + max.x) * 0.5f, min.y, (min.z + max.z) * 0.5f);
            Plugin.Log.LogInfo("[Apparence magique] cristal du jeu : maillage « " + _crMesh.name + " », hauteur " + _crHaut.ToString("F2") + ".");
            return true;
        }

        internal static float HauteurCristal { get { return InfosCristal() ? _crHaut : 0.4f; } }

        // Cristal du jeu posé par sa base au point « pos » (repère en unités du monde), hauteur « h ». Le pivot rendu
        // est l'objet extérieur ; le maillage est dans un enfant. Repli : prisme hexagonal procédural.
        static Mesh _prismeRepli;
        internal static Transform CristalJeu(Transform parent, string nom, Vector3 pos, float h, Material mat)
        {
            var pivot = new GameObject(nom).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pos;
            if (InfosCristal())
            {
                float k = h / _crHaut;
                var g = Enfant(pivot, "CsrMaillage", _crMesh, mat);
                g.transform.localRotation = _crRot;
                g.transform.localScale = _crScale * k;
                g.transform.localPosition = -_crBasCentre * k;
            }
            else
            {
                if (_prismeRepli == null) { var mb = new Maillage(); mb.Prisme(Vector3.zero, 0.25f, 0.18f, 0.75f, 1f, 6); _prismeRepli = mb.Construire("CsrPrismeCristal"); }
                var g = Enfant(pivot, "CsrMaillage", _prismeRepli, mat);
                g.transform.localScale = new Vector3(h, h, h);
            }
            return pivot;
        }

        // ---------------------------------------------------------------- journal
        static readonly HashSet<string> _releves = new HashSet<string>();
        // etiquette avec son article contracté : « du portail (objet) », « de la fournaise magique (plan) ».
        // Relecture : seulement si [Diagnostic] JournalDetaille est activé (environ 90 lignes au démarrage).
        internal static void Releve(string etiquette, GameObject go, bool forcer = false)
        {
            if (go == null || (!forcer && !Plugin.JournalDetaille.Value) || !_releves.Add(etiquette)) return;
            try
            {
                var sb = new StringBuilder("[Apparence magique] hiérarchie " + etiquette + " (« " + go.name + " ») :");
                Releve(sb, go.transform, "", 0);
                Plugin.Log.LogInfo(sb.ToString());
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Apparence magique] relevé " + etiquette + " : " + e.Message); }
        }

        internal static string V(Vector3 v) { return "(" + v.x.ToString("0.##") + ", " + v.y.ToString("0.##") + ", " + v.z.ToString("0.##") + ")"; }

        static void Releve(StringBuilder sb, Transform t, string chemin, int prof)
        {
            if (prof > 8) return;
            string c = chemin.Length == 0 ? t.name : chemin + "/" + t.name;
            sb.Append("\n    ").Append(c).Append(t.gameObject.activeSelf ? "" : " (inactif)")
              .Append(" pos ").Append(V(t.localPosition)).Append(" éch ").Append(V(t.localScale)).Append(" :");
            foreach (Component k in t.GetComponents<Component>())
            {
                if (k == null) { sb.Append(" ?"); continue; }
                if (k is Transform) continue;
                sb.Append(' ').Append(k.GetType().Name);
                Renderer r = k as Renderer;
                if (r != null)
                {
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    Mesh m = mf != null ? mf.sharedMesh : (r is SkinnedMeshRenderer ? ((SkinnedMeshRenderer)r).sharedMesh : null);
                    sb.Append('[').Append(r.enabled ? "" : "désactivé, ");
                    if (m != null) sb.Append("maillage ").Append(m.name).Append(' ').Append(m.vertexCount).Append(" sommets, ");
                    sb.Append("matières ");
                    foreach (Material mat in r.sharedMaterials) sb.Append(mat == null ? "aucune" : mat.name).Append(';');
                    sb.Append(']');
                }
            }
            for (int i = 0; i < t.childCount; i++) Releve(sb, t.GetChild(i), c, prof + 1);
        }
    }
}

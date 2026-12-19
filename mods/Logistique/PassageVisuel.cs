// 0.1.2 : apparence du pont-levis et de la herse, générée une fois sur le modèle (cubes, bois de la palette).
// Le rendu de la porte lourde est masqué (l'enfant 0 reste en place : Porte.Awake y prend son Animation) ; on ajoute à
// la fin de la racine :
//   - « CsrCadre » : deux poteaux et une poutre dans les cases de la porte (les deux) ;
//   - « CsrTablier » (pont) : planches sur les 4 cases de devant, pivot à la charnière (bas de la porte, face avant) ;
//   - « CsrGrille » (herse) : barreaux et traverses de fer, déplacée vers le haut quand la herse est levée.
// Hypothèse (journalisée) : la case (x, y, z) du volume a son centre au point local (x, y, z), sol à y - 0,5.
using System;
using System.Collections.Generic;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Logistique
{
    internal static class PassageVisuel
    {
        static readonly List<KeyValuePair<Mesh, List<Vector3>>> _maillages = new List<KeyValuePair<Mesh, List<Vector3>>>();
        static Material _fer;

        internal static void Habiller(GameObject go, GeoPassage g, bool pont)
        {
            try
            {
                Material bois = Fabrique.Bois ?? Fabrique.PreparerBois();
                if (_fer == null && bois != null)
                {
                    _fer = new Material(bois) { name = "CsrFer" };
                    if (_fer.HasProperty("_Color")) _fer.color = new Color(0.35f, 0.35f, 0.38f);
                }
                Bounds avant = BornesLocales(go);
                int masques = 0;
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true)) { r.enabled = false; masques++; }
                foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true)) mf.sharedMesh = new Mesh();

                float wa = g.W0 - 0.5f, wb = g.W1 + 0.5f, ya = g.Y0 - 0.5f, yb = g.Y1 + 0.5f, da = g.D0 - 0.5f, db = g.D1 + 0.5f;
                // cadre : poteaux de 0,2 dans les cases extrêmes, poutre de 0,25 en haut
                var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector3>(); var t = new List<int>();
                Boite(v, n, u, t, Vector3.zero, g.P(wa, ya, da), g.P(wa + 0.2f, yb, db));
                Boite(v, n, u, t, Vector3.zero, g.P(wb - 0.2f, ya, da), g.P(wb, yb, db));
                Boite(v, n, u, t, Vector3.zero, g.P(wa, yb - 0.25f, da), g.P(wb, yb, db));
                Enfant(go, "CsrCadre", Vector3.zero, Construire("CsrCadre", v, n, u, t), bois);

                string detail;
                if (pont)
                {
                    // tablier, relatif à la charnière : planches dans le sens de la profondeur, deux traverses dessous
                    Vector3 charniere = g.P(0f, ya, db);
                    v = new List<Vector3>(); n = new List<Vector3>(); u = new List<Vector3>(); t = new List<int>();
                    float L = Passages.LongueurTablier;
                    int planches = Mathf.Max(1, Mathf.RoundToInt((wb - wa) / 0.5f));
                    float pas = (wb - wa) / planches;
                    for (int i = 0; i < planches; i++)
                        Boite(v, n, u, t, Vector3.zero, g.P(wa + i * pas + 0.02f, -0.03f, 0f), g.P(wa + (i + 1) * pas - 0.02f, 0.12f, L));
                    Boite(v, n, u, t, Vector3.zero, g.P(wa, -0.15f, 0.6f), g.P(wb, -0.03f, 0.8f));
                    Boite(v, n, u, t, Vector3.zero, g.P(wa, -0.15f, L - 0.8f), g.P(wb, -0.03f, L - 0.6f));
                    // chaînes (barres fines) du bout du tablier au haut du cadre, visibles surtout tablier abaissé
                    Enfant(go, "CsrTablier", charniere, Construire("CsrTablier", v, n, u, t), bois);
                    detail = "tablier " + planches + " planche(s), charnière " + charniere;
                }
                else
                {
                    // grille au milieu de la profondeur : barreaux verticaux tous les ~0,33, traverses tous les ~0,5
                    float dm = (g.D0 + g.D1) * 0.5f;
                    v = new List<Vector3>(); n = new List<Vector3>(); u = new List<Vector3>(); t = new List<int>();
                    float ga = wa + 0.2f, gb = wb - 0.2f;
                    int barreaux = Mathf.Max(2, Mathf.RoundToInt((gb - ga) / 0.33f));
                    float pas = (gb - ga) / barreaux;
                    for (int i = 0; i <= barreaux; i++)
                    {
                        float w = ga + i * pas;
                        Boite(v, n, u, t, Vector3.zero, g.P(w - 0.04f, ya, dm - 0.04f), g.P(w + 0.04f, yb - 0.25f, dm + 0.04f));
                    }
                    int traverses = Mathf.Max(2, Mathf.RoundToInt((yb - 0.25f - ya) / 0.5f));
                    float pasY = (yb - 0.25f - ya) / traverses;
                    for (int j = 1; j <= traverses; j++)
                    {
                        float y = ya + j * pasY - 0.1f;
                        Boite(v, n, u, t, Vector3.zero, g.P(ga, y - 0.04f, dm - 0.06f), g.P(gb, y + 0.04f, dm + 0.06f));
                    }
                    // pointes en bas des barreaux
                    GameObject gr = Enfant(go, "CsrGrille", Vector3.zero, Construire("CsrGrille", v, n, u, t), _fer ?? bois);
                    gr.transform.localPosition = new Vector3(0f, (g.Y1 - g.Y0 + 1) * 0.9f, 0f);   // levée par défaut
                    detail = "grille " + (barreaux + 1) + " barreau(x), " + traverses + " traverse(s)";
                }
                Plugin.Log.LogInfo("[Passages] apparence " + go.name + " : " + masques + " rendu(s) d'origine masqué(s) (bornes locales " + avant.center + " ± " + avant.extents + ") ; cadre " + wa + ".." + wb + " × " + ya + ".." + yb + " ; " + detail + ".");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Passages] apparence de " + go.name + " : " + e); }
        }

        // bornes des maillages d'origine dans le repère de la racine (renderer.bounds est vide sur un modèle inactif)
        static Bounds BornesLocales(GameObject go)
        {
            bool premier = true;
            Bounds b = new Bounds();
            foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Matrix4x4 m = go.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = m.MultiplyPoint3x4(c);
                    if (premier) { b = new Bounds(p, Vector3.zero); premier = false; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        static GameObject Enfant(GameObject parent, string nom, Vector3 pos, Mesh mesh, Material mat)
        {
            var o = new GameObject(nom);
            o.transform.SetParent(parent.transform, false);
            o.transform.localPosition = pos;
            o.transform.localRotation = Quaternion.identity;
            o.layer = parent.layer;
            o.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = o.AddComponent<MeshRenderer>();
            if (mat != null) r.sharedMaterial = mat;
            return o;
        }

        static Mesh Construire(string nom, List<Vector3> v, List<Vector3> n, List<Vector3> unit, List<int> t)
        {
            var m = new Mesh { name = nom };
            m.SetVertices(v); m.SetNormals(n);
            var uv = new List<Vector2>(unit.Count); foreach (Vector3 k in unit) uv.Add(Fabrique.MapUv(k));
            m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            Fabrique.Tangents(m);
            _maillages.Add(new KeyValuePair<Mesh, List<Vector3>>(m, unit));
            return m;
        }

        // bois des planches repris (Fabrique.BoisRepris) : UV recalculés
        internal static void RefaireUv()
        {
            foreach (var kv in _maillages)
            {
                if (kv.Key == null) continue;
                var uv = new List<Vector2>(kv.Value.Count); foreach (Vector3 k in kv.Value) uv.Add(Fabrique.MapUv(k));
                kv.Key.SetUVs(0, uv);
            }
        }

        // cube entre deux coins quelconques (repris de Brouette.AddBox)
        static void Boite(List<Vector3> v, List<Vector3> n, List<Vector3> u, List<int> t, Vector3 at, Vector3 a, Vector3 b)
        {
            Vector3 min = Vector3.Min(a, b), max = Vector3.Max(a, b);
            Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            Vector3 size = max - min;
            float len = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            foreach (Vector3 d in dirs)
            {
                Vector3 ax = Mathf.Abs(d.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 bx = Vector3.Cross(d, ax);
                Vector3 ctr = (min + max) * 0.5f + Vector3.Scale(d, size * 0.5f);
                Vector3 ha = Vector3.Scale(ax, size * 0.5f), hb = Vector3.Scale(bx, size * 0.5f);
                Vector3[] qd = { ctr - ha - hb, ctr + ha - hb, ctr + ha + hb, ctr - ha + hb };
                int i0 = v.Count;
                for (int k = 0; k < 4; k++)
                {
                    v.Add(at + qd[k]); n.Add(d);
                    u.Add(new Vector3(k == 1 || k == 2 ? 1 : 0, k >= 2 ? 1 : 0, Mathf.Max(0.3f, len * 2f)));
                }
                if (Vector3.Dot(Vector3.Cross(qd[1] - qd[0], qd[2] - qd[0]), d) >= 0) { t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2); t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 3); }
                else { t.Add(i0); t.Add(i0 + 2); t.Add(i0 + 1); t.Add(i0); t.Add(i0 + 3); t.Add(i0 + 2); }
            }
        }
    }
}

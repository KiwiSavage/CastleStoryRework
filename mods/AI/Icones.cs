// Icônes des nouveautés (v0.30.1). Lua : CsrIcon("nom") → image, ou nil (le Lua garde alors l'icône du jeu).
// 0.41.0 : registre commun. Chaque plugin enregistre ses icônes (Icones.Enregistrer) dans son Awake :
//   Logistique : « echelle », « demiechelle », « brouette » ; Magique : « fournaise », « purifie », « portail ».
// Les outils de dessin (lecture d'une icône du jeu, dessin par fonction, liseré) restent ici, publics.
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Icones
    {
        static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Func<Sprite>> _fabriques = new Dictionary<string, Func<Sprite>>();
        // 0.41.1 : un dessin raté n'est retenté qu'après 10 s (le Lua redemande l'icône à chaque affichage : avant,
        // chaque demande relisait l'image du jeu et réécrivait le journal)
        static readonly Dictionary<string, float> _echecs = new Dictionary<string, float>();
        const float DelaiNouvelEssai = 10f;

        /// <summary>Déclare une icône : la fonction est appelée à la première demande (résultat gardé en cache).</summary>
        public static void Enregistrer(string nom, Func<Sprite> fabrique)
        {
            if (string.IsNullOrEmpty(nom) || fabrique == null) return;
            _fabriques[nom] = fabrique;
            _cache.Remove(nom);
            _echecs.Remove(nom);
        }

        /// <summary>Icône « nom », ou null si aucun plugin ne l'a enregistrée (ou si le dessin a échoué).</summary>
        public static Sprite Get(string name)
        {
            if (name == null) return null;
            Sprite s;
            if (_cache.TryGetValue(name, out s) && s != null) return s;
            Func<Sprite> f;
            if (!_fabriques.TryGetValue(name, out f)) return null;
            float now = Time.realtimeSinceStartup, retry;
            if (_echecs.TryGetValue(name, out retry) && now < retry) return null;
            bool premier = !_echecs.ContainsKey(name);
            try { s = f(); }
            catch (Exception e) { if (premier) Plugin.Log.LogWarning("[Icônes] « " + name + " » : " + e.Message); }
            if (s != null) { _cache[name] = s; _echecs.Remove(name); }
            else _echecs[name] = now + DelaiNouvelEssai;
            return s;
        }

        // 0.41.1 : type IconKeys et méthodes Get64 cherchés une seule fois
        static Type _iconKeys;
        static bool _iconKeysCherche;
        static readonly Dictionary<Type, System.Reflection.MethodInfo> _get64 = new Dictionary<Type, System.Reflection.MethodInfo>();
        static Sprite IconeDuJeu(string field)
        {
            if (!_iconKeysCherche)
            {
                _iconKeysCherche = true;
                _iconKeys = AccessTools.TypeByName("Brix.UI.Icons.IconKeys") ?? AccessTools.TypeByName("IconKeys");
            }
            object key = _iconKeys == null ? null : AccessTools.Field(_iconKeys, field)?.GetValue(null);
            if (key == null) return null;
            System.Reflection.MethodInfo m;
            if (!_get64.TryGetValue(key.GetType(), out m)) { m = AccessTools.Method(key.GetType(), "Get64"); _get64[key.GetType()] = m; }
            return m == null ? null : m.Invoke(key, null) as Sprite;
        }

        // icône du jeu (IconKeys.<champ>.Get64) recopiée et teintée : couleur × mul + add ; halo clair si glow
        public static Sprite Tinted(string field, Color mul, Color add, bool glow)
        {
            Sprite src = IconeDuJeu(field);
            if (src == null || src.texture == null) return null;
            Texture2D tex = Read(src);
            if (tex == null) return null;
            Color[] px = tex.GetPixels();
            int w = tex.width, h = tex.height;
            var o = new Color[px.Length];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                o[i] = new Color(Mathf.Clamp01(c.r * mul.r + add.r * c.a), Mathf.Clamp01(c.g * mul.g + add.g * c.a), Mathf.Clamp01(c.b * mul.b + add.b * c.a), c.a);
            }
            if (glow)   // halo blanc-bleu autour de la forme
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        if (px[i].a > 0.4f) continue;
                        float a = 0f;
                        for (int dy = -3; dy <= 3; dy++)
                            for (int dx = -3; dx <= 3; dx++)
                            {
                                int xx = x + dx, yy = y + dy;
                                if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                                float d = Mathf.Sqrt(dx * dx + dy * dy);
                                if (d <= 3.2f) a = Mathf.Max(a, px[yy * w + xx].a * (1f - d / 3.6f));
                            }
                        if (a > 0f) { Color g = new Color(0.75f, 0.92f, 1f, a * 0.8f); o[i] = Color.Lerp(o[i], g, g.a); o[i].a = Mathf.Max(px[i].a, g.a); }
                    }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Csr" + field, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(o); t.Apply(false, true);
            UnityEngine.Object.Destroy(tex);
            var sp = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), src.pixelsPerUnit);
            sp.name = t.name;
            return sp;
        }

        // copie lisible de la zone de l'image d'origine (les textures du jeu ne sont pas lisibles)
        public static Texture2D Read(Sprite s)
        {
            Texture src = s.texture;
            Rect r = s.textureRect;
            RenderTexture prev = RenderTexture.active, rt = null;
            try
            {
                rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                int w = Mathf.Max(1, Mathf.RoundToInt(r.width)), h = Mathf.Max(1, Mathf.RoundToInt(r.height));
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
                t.ReadPixels(new Rect(r.x, r.y, w, h), 0, 0);
                t.Apply();
                return t;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Icônes] lecture : " + e.Message); return null; }
            finally { RenderTexture.active = prev; if (rt != null) RenderTexture.ReleaseTemporary(rt); }
        }

        // ---- icônes du jeu : lecture fiable de la zone de l'image (rendu de la seule zone dans une texture de sa taille)
        public static Color[] ReadIcon(string field, out int w, out int h)
        {
            w = h = 0;
            Sprite src = IconeDuJeu(field);
            if (src == null || src.texture == null) { Plugin.Log.LogInfo("[Icônes] " + field + " : image introuvable."); return null; }
            Texture tex = src.texture; Rect r = src.textureRect;
            w = Mathf.Max(1, Mathf.RoundToInt(r.width)); h = Mathf.Max(1, Mathf.RoundToInt(r.height));
            RenderTexture prev = RenderTexture.active, rt = null;
            try
            {
                rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                RenderTexture.active = rt;
                GL.Clear(true, true, new Color(0, 0, 0, 0));
                // Unity 5.6 : pas de Blit avec échelle/décalage → dessin de la seule zone de l'icône dans la texture
                GL.PushMatrix();
                GL.LoadPixelMatrix(0, w, h, 0);
                Graphics.DrawTexture(new Rect(0, 0, w, h), tex, new Rect(r.x / tex.width, r.y / tex.height, r.width / tex.width, r.height / tex.height), 0, 0, 0, 0);
                GL.PopMatrix();
                RenderTexture.active = rt;
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
                t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
                Color[] px = t.GetPixels();
                UnityEngine.Object.Destroy(t);
                int opaque = 0; foreach (Color c in px) if (c.a > 0.5f) opaque++;
                Plugin.Log.LogInfo("[Icônes] " + field + " lue : " + tex.name + " " + tex.width + "x" + tex.height + ", zone " + r + ", " + (100 * opaque / px.Length) + " % opaque.");
                if (opaque < px.Length / 50) return null;   // image vide : on dessinera
                return px;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Icônes] lecture " + field + " : " + e.Message); return null; }
            finally { RenderTexture.active = prev; if (rt != null) RenderTexture.ReleaseTemporary(rt); }
        }

        // icône du jeu recolorée pixel par pixel ; « apres » (facultatif) retouche l'image entière (ex. éclats)
        public static Sprite FromGame(string field, Func<Color, Color> recolor, Action<Color[], int, int> apres = null)
        {
            int w, h;
            Color[] px = ReadIcon(field, out w, out h);
            if (px == null) return null;
            for (int i = 0; i < px.Length; i++) if (px[i].a > 0f) px[i] = recolor(px[i]);
            if (apres != null) apres(px, w, h);
            return Make("Csr" + field, px, w, h);
        }

        public static Sprite Make(string name, Color[] px, int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px); t.Apply(false, false);
            var sp = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            sp.name = name;
            return sp;
        }

        public static float Lum(Color c) { return 0.3f * c.r + 0.59f * c.g + 0.11f * c.b; }

        // ---- dessin générique : fonction (x, y vers le bas, 0..64) → couleur, puis liseré sombre
        public static Sprite Draw(string name, Func<float, float, Color32> f)
        {
            const int S = 64;
            var px = new Color32[S * S];
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                    px[(S - 1 - j) * S + i] = f(i + 0.5f, j + 0.5f);
            var outl = (Color32[])px.Clone();
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    if (px[j * S + i].a > 0) continue;
                    bool near = false;
                    for (int dj = -2; dj <= 2 && !near; dj++)
                        for (int di = -2; di <= 2 && !near; di++)
                        {
                            int ii = i + di, jj = j + dj;
                            if (ii >= 0 && jj >= 0 && ii < S && jj < S && px[jj * S + ii].a > 200) near = true;
                        }
                    if (near) outl[j * S + i] = new Color32(30, 22, 18, 230);
                }
            var tex = new Texture2D(S, S, TextureFormat.ARGB32, false) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(outl); tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            sp.name = name;
            return sp;
        }

        public static Color32 C(float r, float g, float b, float a = 1f) { return new Color32((byte)Mathf.Clamp(r * 255, 0, 255), (byte)Mathf.Clamp(g * 255, 0, 255), (byte)Mathf.Clamp(b * 255, 0, 255), (byte)Mathf.Clamp(a * 255, 0, 255)); }
    }
}

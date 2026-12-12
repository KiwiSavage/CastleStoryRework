// Icônes des nouveautés (v0.30.1). Lua : CsrIcon("nom") → image, ou nil (le Lua garde alors l'icône du jeu).
//   « echelle »  : dessinée (Echelle.Icon)
//   « fournaise » : icône de la fournaise du jeu, teintée bleu cristal
//   « purifie »  : icône du cristal bleu brut du jeu, éclaircie et lumineuse (cristal purifié)
//   « portail »  : dessinée : arche en bois, voile de cristal bleu
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Icones
    {
        static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

        internal static Sprite Get(string name)
        {
            Sprite s;
            if (_cache.TryGetValue(name, out s) && s != null) return s;
            try
            {
                switch (name)
                {
                    case "echelle": s = Echelle.Icon(); break;
                    // v0.30.4 : dessinées (la copie teintée des icônes du jeu donnait une image vide)
                    // v0.32.1 : d'abord à partir des icônes du jeu (même style peint), sinon dessinées
                    case "fournaise": s = Badge(FromGame("_Furnace", WarmToBlue), 0.42f) ?? Draw("CsrFournaiseIcon", FurnacePx); break;
                    case "purifie": s = FromGame("_Raw_Blue_Crystal", Purify) ?? Draw("CsrPurifieIcon", CrystalPx); break;
                    case "portail": s = Badge(Portal(), 0.38f) ?? Portal(); break;   // v0.33.1 : arche dessinée + petit cristal
                    case "demiechelle": s = HalfLadder(); break;
                    case "brouette": s = Draw("CsrBrouetteIcon", BarrowPx); break;
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Icônes] « " + name + " » : " + e.Message); }
            if (s != null) _cache[name] = s;
            return s;
        }

        // icône du jeu (IconKeys.<champ>.Get64) recopiée et teintée : couleur × mul + add ; halo clair si glow
        static Sprite Tinted(string field, Color mul, Color add, bool glow)
        {
            Type ik = AccessTools.TypeByName("Brix.UI.Icons.IconKeys") ?? AccessTools.TypeByName("IconKeys");
            object key = ik == null ? null : AccessTools.Field(ik, field)?.GetValue(null);
            Sprite src = key == null ? null : AccessTools.Method(key.GetType(), "Get64")?.Invoke(key, null) as Sprite;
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
        static Texture2D Read(Sprite s)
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
        static Color[] ReadIcon(string field, out int w, out int h)
        {
            w = h = 0;
            Type ik = AccessTools.TypeByName("Brix.UI.Icons.IconKeys") ?? AccessTools.TypeByName("IconKeys");
            object key = ik == null ? null : AccessTools.Field(ik, field)?.GetValue(null);
            Sprite src = key == null ? null : AccessTools.Method(key.GetType(), "Get64")?.Invoke(key, null) as Sprite;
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

        static Sprite FromGame(string field, Func<Color, Color> recolor)
        {
            int w, h;
            Color[] px = ReadIcon(field, out w, out h);
            if (px == null) return null;
            for (int i = 0; i < px.Length; i++) if (px[i].a > 0f) px[i] = recolor(px[i]);
            if (recolor == Purify) Sparkles(px, w, h);
            return Make("Csr" + field, px, w, h);
        }

        static Sprite Make(string name, Color[] px, int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px); t.Apply(false, false);
            var sp = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            sp.name = name;
            return sp;
        }

        static float Lum(Color c) { return 0.3f * c.r + 0.59f * c.g + 0.11f * c.b; }

        // feu orangé → feu bleu ; la pierre (couleurs neutres) et le contour sombre ne changent pas
        static Color WarmToBlue(Color c)
        {
            float warm = c.r - c.b;
            if (warm < 0.15f) return c;
            float k = Mathf.Clamp01((warm - 0.15f) / 0.35f);
            Color blue = new Color(c.b * 0.6f + 0.1f, Mathf.Lerp(c.g, c.r, 0.5f) * 0.85f + 0.08f, Mathf.Min(1f, c.r * 1.05f + 0.1f), c.a);
            return Color.Lerp(c, blue, k);
        }

        // cristal purifié : plus clair, bleu glacé ; le contour (pixels sombres) reste sombre
        static Color Purify(Color c)
        {
            float l = Lum(c);
            if (l < 0.18f) return c;
            Color ice = new Color(0.78f, 0.93f, 1f, c.a);
            return Color.Lerp(c, ice, 0.45f * Mathf.Clamp01((l - 0.18f) / 0.4f));
        }

        // petites étoiles blanches (éclat du cristal purifié), dans le style des reflets du jeu
        static void Sparkles(Color[] px, int w, int h)
        {
            Vector3[] stars = { new Vector3(0.70f, 0.78f, 0.09f), new Vector3(0.30f, 0.60f, 0.06f), new Vector3(0.62f, 0.32f, 0.05f) };
            foreach (Vector3 s in stars)
            {
                float cx = s.x * w, cy = s.y * h, len = s.z * w;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float dx = Mathf.Abs(x + 0.5f - cx), dy = Mathf.Abs(y + 0.5f - cy);
                        float star = Mathf.Max(Mathf.Clamp01(1f - dx / len) * Mathf.Clamp01(1f - dy / (len * 0.18f)), Mathf.Clamp01(1f - dy / len) * Mathf.Clamp01(1f - dx / (len * 0.18f)));
                        if (star <= 0f) continue;
                        int i = y * w + x;
                        Color c = px[i];
                        px[i] = new Color(Mathf.Lerp(c.r, 1f, star), Mathf.Lerp(c.g, 1f, star), Mathf.Lerp(c.b, 1f, star), Mathf.Max(c.a, star));
                    }
            }
        }

        // ajoute un petit cristal bleu taillé (dessiné) en haut à droite d'une icône lisible
        static Sprite Badge(Sprite baseIcon, float size)
        {
            if (baseIcon == null) return null;
            Texture2D bt = baseIcon.texture;
            Color[] px;
            try { px = bt.GetPixels(); } catch { return baseIcon; }
            int w = bt.width, h = bt.height;
            int bw = Mathf.RoundToInt(w * size), bh = Mathf.RoundToInt(h * size);
            for (int y = 0; y < bh; y++)
                for (int x = 0; x < bw; x++)
                {
                    // CrystalPx travaille en 64×64, y vers le bas
                    Color32 c = CrystalPx((x + 0.5f) * 64f / bw, 64f - (y + 0.5f) * 64f / bh);
                    if (c.a == 0) continue;
                    int tx = w - bw + x, ty = h - bh + y;
                    int i = ty * w + tx;
                    Color cc = c;
                    px[i] = Color.Lerp(px[i], new Color(cc.r, cc.g, cc.b, 1f), cc.a);
                    px[i].a = Mathf.Max(px[i].a, cc.a);
                }
            return Make(baseIcon.name + "Cristal", px, w, h);
        }

        // demi-échelle : l'échelle dessinée, coupée à mi-hauteur
        static Sprite HalfLadder()
        {
            Sprite full = Echelle.Icon();
            if (full == null) return null;
            Color[] px; try { px = full.texture.GetPixels(); } catch { return full; }
            int w = full.texture.width, h = full.texture.height;
            for (int y = h / 2 + 2; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = new Color(0, 0, 0, 0);
            // on descend la moitié restante au centre
            var o = new Color[px.Length];
            int shift = h / 4;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int sy = y - shift; o[y * w + x] = sy >= 0 ? px[sy * w + x] : new Color(0, 0, 0, 0); }
            return Make("CsrDemiEchelleIcon", o, w, h);
        }

        // portail : arche de pierre (style du jeu : dégradé, contour brun foncé épais) + cristal bleu du jeu au centre
        static Sprite PortalFromGame()
        {
            int cw, ch;
            Color[] crystal = ReadIcon("_Raw_Blue_Crystal", out cw, out ch);
            Sprite arch = Portal();
            if (crystal == null || arch == null) return null;
            Texture2D at = arch.texture;
            int w = at.width, h = at.height;
            Color[] px = at.GetPixels();
            // cristal réduit à 55 %, centré dans l'ouverture
            float sc = 0.55f; int ox = Mathf.RoundToInt(w * 0.5f - cw * sc * 0.5f), oy = Mathf.RoundToInt(h * 0.36f - ch * sc * 0.5f);
            for (int y = 0; y < Mathf.RoundToInt(ch * sc); y++)
                for (int x = 0; x < Mathf.RoundToInt(cw * sc); x++)
                {
                    int sx = Mathf.Min(cw - 1, Mathf.RoundToInt(x / sc)), sy = Mathf.Min(ch - 1, Mathf.RoundToInt(y / sc));
                    Color c = crystal[sy * cw + sx];
                    int tx = ox + x, ty = oy + y;
                    if (tx < 0 || ty < 0 || tx >= w || ty >= h || c.a <= 0f) continue;
                    int i = ty * w + tx;
                    px[i] = Color.Lerp(px[i], new Color(c.r, c.g, c.b, 1f), c.a);
                }
            return Make("CsrPortailIcon", px, w, h);
        }

        // ---- dessin générique : fonction (x, y vers le bas, 0..64) → couleur, puis liseré sombre
        static Sprite Draw(string name, Func<float, float, Color32> f)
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

        static Color32 C(float r, float g, float b, float a = 1f) { return new Color32((byte)Mathf.Clamp(r * 255, 0, 255), (byte)Mathf.Clamp(g * 255, 0, 255), (byte)Mathf.Clamp(b * 255, 0, 255), (byte)Mathf.Clamp(a * 255, 0, 255)); }

        // fournaise de pierre arrondie, bouche éclairée en bleu, cristal au sommet
        static Color32 FurnacePx(float x, float y)
        {
            // cristal au sommet (losange)
            float cx = Mathf.Abs(x - 32f), cy = y - 12f;
            if (cy >= -9f && cy <= 9f && cx <= 6f - Mathf.Abs(cy) * 0.6f) { float l = 0.75f + 0.25f * Mathf.Sign(x - 32f); return C(0.45f * l, 0.8f * l, 1f, 1f); }
            // corps : rectangle arrondi en haut (dôme)
            bool body = y >= 22f && y <= 58f && Mathf.Abs(x - 32f) <= 22f && !(y < 32f && (x - 32f) * (x - 32f) / (22f * 22f) + (y - 32f) * (y - 32f) / (10f * 10f) > 1f);
            if (!body) return new Color32(0, 0, 0, 0);
            // bouche voûtée
            float mx = x - 32f, my = y - 44f;
            bool mouth = y >= 36f && y <= 56f && Mathf.Abs(mx) <= 10f && !(y < 42f && mx * mx / 100f + (y - 42f) * (y - 42f) / 36f > 1f);
            if (mouth) { float g = Mathf.Clamp01(1f - (Mathf.Abs(mx) / 10f) * 0.6f - Mathf.Abs(my) / 20f); return C(0.25f + 0.5f * g, 0.55f + 0.4f * g, 1f, 1f); }
            // pierres : joints sombres
            bool joint = Mathf.Repeat(y - 22f, 9f) < 1.1f || Mathf.Repeat(x + (Mathf.Floor((y - 22f) / 9f) % 2) * 6f, 12f) < 1.1f;
            float shade = 0.55f + 0.12f * Mathf.Sin(x * 0.7f) * Mathf.Cos(y * 0.5f);
            return joint ? C(0.3f, 0.32f, 0.36f) : C(shade, shade + 0.03f, shade + 0.08f);
        }

        // brouette de profil : caisse en bois évasée (planches), roue cerclée de fer à l'avant, brancard et pied
        static Color32 BarrowPx(float x, float y)
        {
            // roue : centre (46, 44), rayon 11, jante sombre, moyeu
            float wx = x - 46f, wy = y - 44f, wr = Mathf.Sqrt(wx * wx + wy * wy);
            if (wr <= 11f)
            {
                if (wr > 8.5f) return C(0.32f, 0.33f, 0.36f);                       // cercle de fer
                if (wr < 2.5f) return C(0.35f, 0.36f, 0.4f);                        // moyeu
                bool spoke = Mathf.Abs(wx) < 1.3f || Mathf.Abs(wy) < 1.3f;
                return spoke ? C(0.62f, 0.42f, 0.2f) : new Color32(0, 0, 0, 0);
            }
            // caisse : trapèze (haut 10..56 en x à y=18, bas 18..48 à y=36)
            if (y >= 18f && y <= 36f)
            {
                float t = (y - 18f) / 18f;
                float l = Mathf.Lerp(8f, 18f, t), r = Mathf.Lerp(56f, 48f, t);
                if (x >= l && x <= r)
                {
                    bool seam = Mathf.Repeat(y - 18f, 6f) < 1f;
                    float f = (0.8f + 0.25f * (1f - t)) * (seam ? 0.72f : 1f);
                    return C(0.8f * f, 0.55f * f, 0.27f * f);
                }
            }
            // brancard (vers l'arrière, en haut à gauche) et pied
            if (x >= 2f && x <= 22f && Mathf.Abs(y - (30f + (22f - x) * 0.25f)) <= 1.8f) return C(0.7f, 0.48f, 0.23f);
            if (x >= 15f && x <= 18f && y >= 36f && y <= 52f) return C(0.66f, 0.45f, 0.22f);
            return new Color32(0, 0, 0, 0);
        }

        // cristal purifié : prisme taillé clair, facettes, halo
        static Color32 CrystalPx(float x, float y)
        {
            float dx = x - 32f;
            // silhouette : pointe en haut (y 6..20), corps (20..48), pointe en bas (48..60)
            float half = y < 20f ? (y - 6f) / 14f * 13f : y <= 48f ? 13f : (60f - y) / 12f * 13f;
            bool inside = y >= 6f && y <= 60f && Mathf.Abs(dx) <= half;
            if (inside)
            {
                // facettes : gauche claire, milieu très clair, droite plus bleue
                float t = dx / Mathf.Max(1f, half);
                Color32 col = t < -0.35f ? C(0.7f, 0.92f, 1f) : t < 0.3f ? C(0.88f, 0.98f, 1f) : C(0.45f, 0.75f, 0.98f);
                if (Mathf.Abs(t + 0.35f) < 0.06f || Mathf.Abs(t - 0.3f) < 0.06f) col = C(0.98f, 1f, 1f);
                if (y > 20f && y < 22f) col = C(0.95f, 1f, 1f);
                return col;
            }
            // halo
            float d = Mathf.Max(0f, Mathf.Abs(dx) - half) + Mathf.Max(0f, 6f - y) + Mathf.Max(0f, y - 60f);
            if (d < 6f && y > 2f && y < 63f) return C(0.6f, 0.85f, 1f, 0.45f * (1f - d / 6f));
            return new Color32(0, 0, 0, 0);
        }

        // arche dessinée : montants et linteau en bois, voile de cristal bleu dégradé
        static Sprite Portal()
        {
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.ARGB32, false) { name = "CsrPortailIcon", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S];
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float x = i + 0.5f, y = j + 0.5f;   // y vers le bas
                    // arche : demi-cercle en haut (centre 32,24, rayon 20) + montants jusqu'en bas
                    float dx = x - 32f, dyTop = y - 24f;
                    bool inArchOuter = (y >= 24f ? Mathf.Abs(dx) <= 21f : dx * dx + dyTop * dyTop <= 21f * 21f) && y <= 60f && y >= 3f;
                    bool inArchInner = (y >= 24f ? Mathf.Abs(dx) <= 14f : dx * dx + dyTop * dyTop <= 14f * 14f) && y <= 60f && y >= 10f;
                    Color32 c = new Color32(0, 0, 0, 0);
                    if (inArchInner)
                    {
                        // voile : bleu profond sur les bords, clair au centre, tourbillon léger (style peint du jeu)
                        float rx = (x - 32f) / 14f, ry = (y - 36f) / 24f;
                        float d = Mathf.Clamp01(Mathf.Sqrt(rx * rx + ry * ry));
                        float ang = Mathf.Atan2(ry, rx) + d * 4f;
                        float sw = 0.5f + 0.5f * Mathf.Sin(ang * 3f);
                        float k = (1f - d) * 0.75f + sw * 0.15f;
                        c = new Color32((byte)(40 + 150 * k), (byte)(90 + 140 * k), (byte)Mathf.Min(255, 170 + 85 * k), 255);
                    }
                    else if (inArchOuter)
                    {
                        // bois : planches (joints), éclairage du haut, ombre en bas
                        float light = Mathf.Clamp01(1.05f - y / 80f);
                        bool seam = Mathf.Repeat(y, 10f) < 1.2f && y > 24f;
                        float f = (0.72f + 0.35f * light) * (seam ? 0.7f : 1f);
                        c = new Color32((byte)Mathf.Min(255, 205 * f), (byte)(140 * f), (byte)(68 * f), 255);
                    }
                    px[(S - 1 - j) * S + i] = c;
                }
            // liseré sombre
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
                            if (ii >= 0 && jj >= 0 && ii < S && jj < S && px[jj * S + ii].a > 0) near = true;
                        }
                    if (near) outl[j * S + i] = new Color32(40, 24, 12, 230);
                }
            tex.SetPixels32(outl);
            tex.Apply(false, false);   // lisible : l'icône composée y ajoute le cristal du jeu
            var sp = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "CsrPortailIcon";
            return sp;
        }
    }
}

// Icônes du plugin Magique (anciennement dans Icones.cs du plugin IA) : fournaise magique, cristal purifié, portail.
using System;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Magique
{
    public static class IconesMagique
    {
        internal static void Enregistrer()
        {
            // v0.30.4 : dessinées (la copie teintée des icônes du jeu donnait une image vide)
            // v0.32.1 : d'abord à partir des icônes du jeu (même style peint), sinon dessinées
            Icones.Enregistrer("fournaise", () => Badge(Icones.FromGame("_Furnace", WarmToBlue), 0.42f) ?? Icones.Draw("CsrFournaiseIcon", FurnacePx));
            Icones.Enregistrer("purifie", () => Icones.FromGame("_Raw_Blue_Crystal", Purify, Sparkles) ?? Icones.Draw("CsrPurifieIcon", CrystalPx));
            Icones.Enregistrer("portail", () => Badge(Portal(), 0.38f) ?? Portal());   // v0.33.1 : arche dessinée + petit cristal
        }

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
            float l = Icones.Lum(c);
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
            return Icones.Make(baseIcon.name + "Cristal", px, w, h);
        }

        // portail : arche de pierre (style du jeu : dégradé, contour brun foncé épais) + cristal bleu du jeu au centre
        static Sprite PortalFromGame()
        {
            int cw, ch;
            Color[] crystal = Icones.ReadIcon("_Raw_Blue_Crystal", out cw, out ch);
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
            return Icones.Make("CsrPortailIcon", px, w, h);
        }

        // fournaise de pierre arrondie, bouche éclairée en bleu, cristal au sommet
        static Color32 FurnacePx(float x, float y)
        {
            // cristal au sommet (losange)
            float cx = Mathf.Abs(x - 32f), cy = y - 12f;
            if (cy >= -9f && cy <= 9f && cx <= 6f - Mathf.Abs(cy) * 0.6f) { float l = 0.75f + 0.25f * Mathf.Sign(x - 32f); return Icones.C(0.45f * l, 0.8f * l, 1f, 1f); }
            // corps : rectangle arrondi en haut (dôme)
            bool body = y >= 22f && y <= 58f && Mathf.Abs(x - 32f) <= 22f && !(y < 32f && (x - 32f) * (x - 32f) / (22f * 22f) + (y - 32f) * (y - 32f) / (10f * 10f) > 1f);
            if (!body) return new Color32(0, 0, 0, 0);
            // bouche voûtée
            float mx = x - 32f, my = y - 44f;
            bool mouth = y >= 36f && y <= 56f && Mathf.Abs(mx) <= 10f && !(y < 42f && mx * mx / 100f + (y - 42f) * (y - 42f) / 36f > 1f);
            if (mouth) { float g = Mathf.Clamp01(1f - (Mathf.Abs(mx) / 10f) * 0.6f - Mathf.Abs(my) / 20f); return Icones.C(0.25f + 0.5f * g, 0.55f + 0.4f * g, 1f, 1f); }
            // pierres : joints sombres
            bool joint = Mathf.Repeat(y - 22f, 9f) < 1.1f || Mathf.Repeat(x + (Mathf.Floor((y - 22f) / 9f) % 2) * 6f, 12f) < 1.1f;
            float shade = 0.55f + 0.12f * Mathf.Sin(x * 0.7f) * Mathf.Cos(y * 0.5f);
            return joint ? Icones.C(0.3f, 0.32f, 0.36f) : Icones.C(shade, shade + 0.03f, shade + 0.08f);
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
                Color32 col = t < -0.35f ? Icones.C(0.7f, 0.92f, 1f) : t < 0.3f ? Icones.C(0.88f, 0.98f, 1f) : Icones.C(0.45f, 0.75f, 0.98f);
                if (Mathf.Abs(t + 0.35f) < 0.06f || Mathf.Abs(t - 0.3f) < 0.06f) col = Icones.C(0.98f, 1f, 1f);
                if (y > 20f && y < 22f) col = Icones.C(0.95f, 1f, 1f);
                return col;
            }
            // halo
            float d = Mathf.Max(0f, Mathf.Abs(dx) - half) + Mathf.Max(0f, 6f - y) + Mathf.Max(0f, y - 60f);
            if (d < 6f && y > 2f && y < 63f) return Icones.C(0.6f, 0.85f, 1f, 0.45f * (1f - d / 6f));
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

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
            // Magique 0.1.1 : l'icône suit l'apparence figée de la session (autel de cristal / arche de pierre) ; ancienne
            // apparence → ancienne icône (fournaise teintée, arche en bois)
            Icones.Enregistrer("fournaise", () => FournaiseAutel.Actif
                ? Journal(Icones.Draw("CsrAutelIcon", AutelPx), "autel de cristal (fournaise magique)")
                : Badge(Icones.FromGame("_Furnace", WarmToBlue), 0.42f) ?? Icones.Draw("CsrFournaiseIcon", FurnacePx));
            Icones.Enregistrer("purifie", () => Icones.FromGame("_Raw_Blue_Crystal", Purify, Sparkles) ?? Icones.Draw("CsrPurifieIcon", CrystalPx));
            // Arcane 0.3.4 : la même, un peu plus petite, pour la recette de la fournaise magique seulement
            Icones.Enregistrer("purifieRecette", PurifieRecette);
            Icones.Enregistrer("portail", () => PortailArche.Construite
                ? Journal(Icones.Draw("CsrArchePierreIcon", ArchePierrePx), "arche de pierre (portail)")
                : Badge(Portal(), 0.38f) ?? Portal());   // v0.33.1 : arche dessinée + petit cristal
            // Magique 0.2.0 : portrait du mage bâtisseur. Retour de KiwiSavage : le dessin « n'est vraiment pas dans la DA du
            // jeu » → on part du portrait d'artificier du jeu (IconKeys._Artificer), chapeau repeint en bleu cristal et
            // prolongé en chapeau pointu ; l'ancien dessin ne sert plus que de repli
            Icones.Enregistrer("mage", () => MageDuJeu() ?? Journal(Icones.Draw("CsrMageIcon", MagePx), "mage bâtisseur (repli)"));
            // Arcane 0.3.2 (issue #34) : une ligne par pièce dans la file de l'atelier : icônes des pièces d'artificier du jeu,
            // repeintes dans le bleu du mage (la cape part du tissu, le jeu n'a pas d'icône de cape)
            // retour du 20/12 (« faire des icônes qui ressemblent aux éléments du mage ») : les icônes du jeu teintées
            // (_Staff, _Fabric, _Artificer_Hat) ne ressemblaient pas aux pièces et débordaient de la case ; dessins 64 × 64
            // aux couleurs des pièces 3D (tissu bleu nuit, liseré bleu cristal, bois, cristal), marge comme le jeu
            Icones.Enregistrer("mageBaguette", () => Journal(Icones.Draw("CsrMageBaguetteIcon", Reduire(BaguettePx)), "baguette du mage"));
            Icones.Enregistrer("mageCape", () => Journal(Icones.Draw("CsrMageCapeIcon", Reduire(CapePx)), "cape du mage"));
            Icones.Enregistrer("mageChapeau", () => Journal(Icones.Draw("CsrMageChapeauIcon", Reduire(ChapeauPx)), "chapeau du mage"));
        }

        // icône du cristal purifié réduite à 85 % : même image, centrée sur un carré transparent plus grand
        const float EchelleRecette = 0.85f;
        static Sprite PurifieRecette()
        {
            int w, h;
            Color[] src = Icones.ReadIcon("_Raw_Blue_Crystal", out w, out h);
            if (src == null)
                return Icones.Draw("CsrPurifieRecetteIcon", (x, y) => CrystalPx(32f + (x - 32f) / EchelleRecette, 32f + (y - 32f) / EchelleRecette));
            for (int i = 0; i < src.Length; i++) if (src[i].a > 0f) src[i] = Purify(src[i]);
            Sparkles(src, w, h);
            int C = Mathf.CeilToInt(Mathf.Max(w, h) / EchelleRecette), dx = (C - w) / 2, dy = (C - h) / 2;
            var carre = new Color[C * C];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    carre[(y + dy) * C + x + dx] = src[y * w + x];
            return Icones.Make("CsrPurifieRecetteIcon", carre, C, C);
        }

        // ---- mage bâtisseur à partir du portrait d'artificier du jeu (bricktron jaune, chapeau rouge, bâton à cristal)
        static Color BleuCristal(float l) { return new Color(0.10f + 0.30f * l, 0.22f + 0.55f * l, 0.38f + 0.62f * l, 1f); }

        // rouge du chapeau (pas le jaune du corps, ni le bois du bâton, ni le contour noir)
        static bool RougeChapeau(Color c) { return c.a > 0f && c.r > 0.12f && c.g < 0.5f * c.r && c.b < 0.9f * c.r; }

        static Sprite MageDuJeu()
        {
            int w, h;
            Color[] src = Icones.ReadIcon("_Artificer", out w, out h);
            if (src == null) { Plugin.Log.LogWarning("[Icônes] mage bâtisseur : portrait d'artificier du jeu illisible, repli sur le dessin."); return null; }
            // boîte du chapeau (rangées du haut ; repère y vers le bas, src est rangé du bas vers le haut)
            int xmin = w, xmax = -1, ymin = h, ymax = -1, limite = h * 2 / 5;
            for (int yt = 0; yt < limite; yt++)
                for (int x = 0; x < w; x++)
                    if (RougeChapeau(src[(h - 1 - yt) * w + x])) { xmin = Mathf.Min(xmin, x); xmax = Mathf.Max(xmax, x); ymin = Mathf.Min(ymin, yt); ymax = Mathf.Max(ymax, yt); }
            if (xmax - xmin < 4 || ymax - ymin < 3)
            {
                Plugin.Log.LogWarning("[Icônes] mage bâtisseur : chapeau rouge introuvable dans le portrait d'artificier (" + w + "x" + h + "), repli sur le dessin.");
                return null;
            }
            // bord du chapeau : première rangée (depuis le haut) presque aussi large que la plus large ; l'emblème doré n'est
            // recoloré qu'au-dessus, et entre les pixels rouges de sa rangée, pour ne pas toucher le visage jaune (M-4)
            int nr = ymax - ymin + 1, larg = 0, bordHaut = ymax;
            int[] rgMin = new int[nr], rgMax = new int[nr];
            for (int r = 0; r < nr; r++)
            {
                rgMin[r] = w; rgMax[r] = -1;
                int yt = ymin + r;
                for (int x = xmin; x <= xmax; x++)
                    if (RougeChapeau(src[(h - 1 - yt) * w + x])) { if (x < rgMin[r]) rgMin[r] = x; rgMax[r] = x; }
                if (rgMax[r] - rgMin[r] + 1 > larg) larg = rgMax[r] - rgMin[r] + 1;
            }
            for (int r = 0; r < nr; r++)
                if (rgMax[r] >= 0 && (rgMax[r] - rgMin[r] + 1) * 5 >= larg * 4) { bordHaut = ymin + r; break; }
            int T = Mathf.Max(8, Mathf.RoundToInt(h * 0.29f)), H = h + T;   // place au-dessus pour la pointe
            var px = new Color[w * H];
            Color noir = new Color(0f, 0f, 0f, 0f); float lNoir = 2f;
            for (int yt = 0; yt < h; yt++)
                for (int x = 0; x < w; x++)
                {
                    Color c = src[(h - 1 - yt) * w + x];
                    if (c.a > 0.9f && Icones.Lum(c) < lNoir) { lNoir = Icones.Lum(c); noir = c; }
                    if (RougeChapeau(c)) { Color b = BleuCristal(c.r); b.a = c.a; c = b; }
                    else if (c.a > 0f && yt >= ymin && yt < bordHaut && x > rgMin[yt - ymin] && x < rgMax[yt - ymin] && c.r > 0.6f && c.g > 0.45f && c.b < 0.4f)
                        c = new Color(0.75f, 0.93f, 1f, c.a);   // emblème doré du chapeau → éclat de cristal
                    px[(H - 1 - (yt + T)) * w + x] = c;
                }
            noir.a = 1f;
            // cône du chapeau pointu : base sur le haut du chapeau, pointe penchée vers la droite, courbe légère
            float baseY = ymin + 1 + T, x0 = xmin + 1f, x1 = xmax - 0.5f, tipX = Mathf.Min(w - 3f, x1 + 0.5f), tipY = 2.5f;
            var cone = new bool[w * H];
            for (int yt = 0; yt < H; yt++)
                for (int x = 0; x < w; x++)
                {
                    float fy = yt + 0.5f, fx = x + 0.5f;
                    if (fy > baseY || fy < tipY) continue;
                    float t = (baseY - fy) / (baseY - tipY);                     // 0 base, 1 pointe
                    float cx = (x0 + x1) * 0.5f * (1f - t) + tipX * t - 2.5f * Mathf.Sin(t * Mathf.PI);
                    float demi = (x1 - x0) * 0.5f * Mathf.Pow(1f - t, 0.9f);
                    if (Mathf.Abs(fx - cx) > demi + 0.3f) continue;
                    float k = (fx - cx) / (demi + 0.01f);                        // -1 gauche (éclairée), +1 droite (ombre)
                    cone[yt * w + x] = true;
                    px[(H - 1 - yt) * w + x] = BleuCristal(0.62f - 0.22f * Mathf.Max(0f, k) + 0.12f * Mathf.Max(0f, -k));
                }
            // contour du jeu : 1 px plein + 1 px adouci autour du cône, sans recouvrir le portrait
            var bord = new bool[w * H];
            for (int yt = 0; yt < H; yt++)
                for (int x = 0; x < w; x++)
                {
                    if (!cone[yt * w + x]) continue;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int xx = x + dx, yy = yt + dy;
                            if (xx < 0 || yy < 0 || xx >= w || yy >= H || cone[yy * w + xx]) continue;
                            int i = (H - 1 - yy) * w + xx;
                            if (px[i].a < 0.5f) { px[i] = noir; bord[yy * w + xx] = true; }
                        }
                }
            for (int yt = 0; yt < H; yt++)
                for (int x = 0; x < w; x++)
                {
                    if (!bord[yt * w + x]) continue;
                    for (int d = 0; d < 4; d++)
                    {
                        int xx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), yy = yt + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        if (xx < 0 || yy < 0 || xx >= w || yy >= H) continue;
                        int i = (H - 1 - yy) * w + xx;
                        if (px[i].a < 0.5f) px[i] = new Color(noir.r, noir.g, noir.b, Mathf.Max(px[i].a, 0.55f));
                    }
                }
            // Arcane 0.3.2 (capture du 20/12 : « le mage dépasse du cadre » dans le menu Fabriquer de l'autel) : l'icône
            // w x H, plus haute que large, était mise à la largeur des autres et débordait en hauteur. On la pose, centrée,
            // sur un carré de côté max(w, H) : même proportions que les icônes du jeu. Retour suivant (« l'icone du mage
            // dépasse toujours ») : le menu étire l'image dans une case carrée, et les icônes du jeu y gardent une marge
            // transparente ; le portrait, lui, touchait les bords. Marge de 1/8 de chaque côté : il occupait 75 % de la case.
            // Arcane 0.3.4 (« trop grosses ») : côté de 1,6 × max(w, H), soit 63 % de la case, comme les cristaux du jeu.
            int C = Mathf.CeilToInt(Mathf.Max(w, H) * 1.6f), dx0 = (C - w) / 2, dy0 = (C - H) / 2;
            var carre = new Color[C * C];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < w; x++)
                    carre[(y + dy0) * C + x + dx0] = px[y * w + x];
            Plugin.Log.LogInfo("[Icônes] mage bâtisseur : portrait d'artificier du jeu repeint (" + w + "x" + h + " → " + w + "x" + H + " sur un carré de " + C + ", chapeau " + xmin + "-" + xmax + ", emblème recoloré au-dessus de la rangée " + bordHaut + ").");
            return Icones.Make("CsrMageIcon", carre, C, C);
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

        static Sprite Journal(Sprite s, string quoi)
        {
            Plugin.Log.LogInfo("[Icônes] menu de construction : icône dessinée « " + quoi + " »" + (s == null ? " ratée." : "."));
            return s;
        }

        // pierre grise du jeu (dégradé vertical, joints sombres)
        static Color32 PierrePx(float x, float y, float haut, float bas, bool joints)
        {
            float t = Mathf.Clamp01((y - haut) / Mathf.Max(1f, bas - haut));
            float v = 0.70f - 0.22f * t + 0.05f * Mathf.Sin(x * 0.9f) * Mathf.Cos(y * 0.7f);
            if (joints && (Mathf.Repeat(y - haut, 8f) < 1.1f || Mathf.Repeat(x + (Mathf.Floor((y - haut) / 8f) % 2f) * 5f, 10f) < 1.1f)) v *= 0.62f;
            return Icones.C(v, v + 0.01f, v + 0.04f);
        }

        // cristal bleu taillé (losange allongé), facette claire à gauche, centre (cx, cy), demi-largeur r, demi-hauteur hh
        static bool CristalBleu(float x, float y, float cx, float cy, float r, float hh, out Color32 c)
        {
            float dx = x - cx, dy = y - cy;
            c = new Color32(0, 0, 0, 0);
            if (Mathf.Abs(dx) / r + Mathf.Abs(dy) / hh > 1f) return false;
            float l = dx < -r * 0.15f ? 1f : dx < r * 0.25f ? 0.85f : 0.62f;
            c = Icones.C(0.35f * l + 0.1f, 0.68f * l + 0.1f, 1f * l, 1f);
            return true;
        }

        // repli du mage bâtisseur (0.2.0) : chapeau pointu bleu nuit (bord, bandeau bleu cristal, pointe penchée), baguette
        // brune en travers avec une étoile blanc-bleu au bout (repère 64 × 64, y vers le bas)
        static Color32 MagePx(float x, float y)
        {
            // étoile au bout de la baguette (haut droite)
            float sx = Mathf.Abs(x - 52f), sy = Mathf.Abs(y - 14f);
            float star = Mathf.Max(Mathf.Clamp01(1f - sx / 8f) * Mathf.Clamp01(1f - sy / 1.8f), Mathf.Clamp01(1f - sy / 8f) * Mathf.Clamp01(1f - sx / 1.8f));
            if (sx * sx + sy * sy < 9f) star = 1f;
            if (star > 0.15f) return Icones.C(Mathf.Lerp(0.55f, 1f, star), Mathf.Lerp(0.8f, 1f, star), 1f);
            // baguette : segment (14, 58) → (50, 16), épaisseur 2,2
            float vx = 36f, vy = -42f, len2 = vx * vx + vy * vy;
            float t = Mathf.Clamp01(((x - 14f) * vx + (y - 58f) * vy) / len2);
            float px = 14f + vx * t - x, py = 58f + vy * t - y;
            bool baguette = px * px + py * py <= 2.2f * 2.2f;
            // chapeau : bord (ellipse) y 44-50, cône de y 8 à 46, pointe penchée vers la gauche
            float bx = (x - 30f) / 24f, by = (y - 47f) / 4.5f;
            bool bord = bx * bx + by * by <= 1f;
            float h = Mathf.Clamp01((46f - y) / 38f);                 // 0 au bas du cône, 1 à la pointe
            float cx = 30f - 8f * h * h;                              // axe penché
            float demi = 15f * (1f - h) + 1.2f;
            bool cone = y >= 8f && y <= 46f && Mathf.Abs(x - cx) <= demi;
            bool bandeau = cone && y >= 38f && y <= 43f;
            if (bandeau) return Icones.C(0.55f, 0.80f, 1f);
            if (cone || bord)
            {
                float ombre = cone ? Mathf.Clamp01((x - cx) / (demi + 0.01f)) * 0.35f : (by > 0f ? 0.25f : 0f);
                return Icones.C(0.13f - ombre * 0.05f, 0.16f - ombre * 0.06f, 0.42f - ombre * 0.2f);
            }
            if (baguette) return Icones.C(0.42f, 0.26f, 0.13f);
            return new Color32(0, 0, 0, 0);
        }

        // ---- pièces du kit de mage (repère 64 × 64, y vers le bas ; contenu dans 6..58, Draw ajoute le contour)
        // Arcane 0.3.4 (retour du 21/12 : icônes du kit « trop grosses ») : dessins réduits autour du centre. Avec le contour,
        // 52 × 0,7 + 4 = 40 px sur 64, soit 63 % de la case, comme les cristaux du jeu (mesurés sur une capture)
        const float EchellePieces = 0.7f;
        static Func<float, float, Color32> Reduire(Func<float, float, Color32> f)
        {
            return (x, y) =>
            {
                float u = 32f + (x - 32f) / EchellePieces, v = 32f + (y - 32f) / EchellePieces;
                return u < 0f || v < 0f || u > 64f || v > 64f ? new Color32(0, 0, 0, 0) : f(u, v);
            };
        }

        static Color32 TissuPx(float ombre) { return Icones.C(0.16f - 0.06f * ombre, 0.20f - 0.08f * ombre, 0.50f - 0.22f * ombre); }
        static Color32 LiserePx(float ombre) { return Icones.C(0.55f - 0.15f * ombre, 0.80f - 0.15f * ombre, 1f - 0.1f * ombre); }

        // baguette : manche de bois en diagonale, bague bleu cristal, cristal taillé au bout, deux éclats
        static Color32 BaguettePx(float x, float y)
        {
            Color32 c;
            // cristal au bout (haut droite), penché comme la baguette : repère tourné de 45°
            float u = ((x - 44f) - (y - 18f)) * 0.7071f, v = ((x - 44f) + (y - 18f)) * 0.7071f;
            if (CristalBleu(u, v, 0f, 0f, 7f, 13f, out c)) return c;
            // éclats
            foreach (var e in new[] { new Vector3(54f, 9f, 3.5f), new Vector3(30f, 12f, 2.5f), new Vector3(55f, 30f, 2.5f) })
            {
                float sx = Mathf.Abs(x - e.x), sy = Mathf.Abs(y - e.y);
                if ((sx < 0.9f && sy < e.z) || (sy < 0.9f && sx < e.z)) return Icones.C(0.85f, 0.95f, 1f);
            }
            // manche : (12, 54) → (38, 26), plus fin vers le haut
            float vx = 26f, vy = -28f, len2 = vx * vx + vy * vy;
            float t = Mathf.Clamp01(((x - 12f) * vx + (y - 54f) * vy) / len2);
            float px = 12f + vx * t - x, py = 54f + vy * t - y, d = Mathf.Sqrt(px * px + py * py);
            float demi = 3.2f - 1.0f * t;
            if (t > 0.86f && t < 0.97f && d <= demi + 0.9f) return LiserePx(px * 0.7071f + py * 0.7071f > 0f ? 0f : 0.6f);   // bague
            if (d <= demi)
            {
                float l = (px * 0.7071f + py * 0.7071f) / demi;      // éclairé côté haut gauche
                return Icones.C(0.46f + 0.10f * l, 0.29f + 0.06f * l, 0.15f + 0.03f * l);
            }
            return new Color32(0, 0, 0, 0);
        }

        // cape : col bleu cristal et agrafe, pan bleu nuit qui s'évase, plis verticaux, doublure sombre au milieu, bas ondulé
        static Color32 CapePx(float x, float y)
        {
            float dx = x - 32f;
            float ax = dx, ay = (y - 14f) * 1.4f;
            if (y >= 12f && ax * ax + ay * ay <= 2.6f * 2.6f) return Icones.C(0.85f, 0.95f, 1f);    // agrafe
            if (y >= 8f && y <= 14f && Mathf.Abs(dx) <= 9f - (y - 8f) * 0.3f)                     // col
                return LiserePx(y > 11.5f ? 0.5f : 0f);
            if (y > 14f && y <= 58f)
            {
                float k = (y - 14f) / 44f;
                float demi = 7f + 20f * Mathf.Sqrt(k);                                           // épaules, puis s'évase
                float bas = 54f + 2.5f * Mathf.Sin(x * 0.55f);                                  // bas ondulé
                if (Mathf.Abs(dx) <= demi && y <= bas)
                {
                    float ouverture = 1.2f + 5.5f * k;                                           // doublure visible au milieu
                    if (Mathf.Abs(dx) <= ouverture) return Icones.C(0.07f, 0.08f, 0.20f);
                    float pli = 0.5f + 0.5f * Mathf.Sin(dx / demi * 9.5f);
                    return TissuPx(0.15f + 0.55f * pli * k + (dx > 0f ? 0.2f : 0f));
                }
            }
            return new Color32(0, 0, 0, 0);
        }

        // chapeau pointu : bord en ellipse, cône bleu nuit penché, bandeau bleu cristal
        static Color32 ChapeauPx(float x, float y)
        {
            float bx = (x - 32f) / 26f, by = (y - 51f) / 5f;
            bool bord = bx * bx + by * by <= 1f;
            float h = Mathf.Clamp01((49f - y) / 42f);                // 0 au bas du cône, 1 à la pointe
            float cx = 32f + 9f * h * h;                              // pointe penchée vers la droite
            float demi = 15f * (1f - h) + 1.3f;
            bool cone = y >= 7f && y <= 49f && Mathf.Abs(x - cx) <= demi;
            if (cone && y >= 40f && y <= 45.5f) return LiserePx(Mathf.Clamp01((x - cx) / demi));
            if (cone) return TissuPx(Mathf.Clamp01((x - cx) / (demi + 0.01f)) * 0.8f);
            if (bord) return TissuPx(by > 0f ? 0.9f : 0.4f);
            return new Color32(0, 0, 0, 0);
        }

        // autel de cristal (fournaise magique, apparence 0.1.0+) : dalle et socle de pierre grise, deux piliers de cristal
        // aux bords, gros cristal bleu qui flotte au-dessus avec un halo
        static Color32 AutelPx(float x, float y)
        {
            Color32 c;
            if (CristalBleu(x, y, 32f, 20f, 9f, 15f, out c)) return c;                        // cristal flottant
            if (CristalBleu(x, y, 13f, 36f, 4f, 9f, out c) || CristalBleu(x, y, 51f, 36f, 4f, 9f, out c)) return c;   // piliers
            float dx = Mathf.Abs(x - 32f);
            if (y >= 52f && y <= 60f && dx <= 28f) return PierrePx(x, y, 52f, 60f, false);     // dalle
            if (y >= 42f && y < 52f && dx <= 22f - (52f - y) * 0.3f) return PierrePx(x, y, 42f, 52f, true);   // socle
            if (y >= 40f && y < 42f && dx <= 21f) return Icones.C(0.78f, 0.79f, 0.83f);     // rebord éclairé
            float d = Mathf.Sqrt((x - 32f) * (x - 32f) + (y - 20f) * (y - 20f) * 0.6f);       // halo
            if (d < 17f && y < 40f) return Icones.C(0.55f, 0.82f, 1f, 0.5f * (1f - d / 17f));
            return new Color32(0, 0, 0, 0);
        }

        // arche de pierre (portail, apparence 0.1.0+) : montants et voûte en pierre grise, cristaux bleus sur la voûte,
        // voile bleu dans l'ouverture, petite marche en bas
        static Color32 ArchePierrePx(float x, float y)
        {
            float dx = x - 32f, dy = y - 22f;
            bool ext = (y >= 22f ? Mathf.Abs(dx) <= 22f : dx * dx + dy * dy <= 22f * 22f) && y >= 0f && y <= 57f;
            bool inte = (y >= 22f ? Mathf.Abs(dx) <= 13f : dx * dx + dy * dy <= 13f * 13f) && y <= 57f;
            Color32 c;
            if (CristalBleu(x, y, 32f, 4f, 4f, 5f, out c)) return c;                                    // cristal de clé
            if (CristalBleu(x, y, 15f, 10f, 3f, 4f, out c) || CristalBleu(x, y, 49f, 10f, 3f, 4f, out c)) return c;
            if (y > 56f && y <= 61f && Mathf.Abs(dx) <= 26f) return PierrePx(x, y, 56f, 61f, false);   // marche
            if (inte)
            {
                float rx = dx / 13f, ry = (y - 34f) / 24f;
                float d = Mathf.Clamp01(Mathf.Sqrt(rx * rx + ry * ry));
                float sw = 0.5f + 0.5f * Mathf.Sin((Mathf.Atan2(ry, rx) + d * 4f) * 3f);
                float k = (1f - d) * 0.75f + sw * 0.15f;
                return Icones.C((40f + 150f * k) / 255f, (90f + 140f * k) / 255f, Mathf.Min(1f, (170f + 85f * k) / 255f));
            }
            if (ext) return PierrePx(x, y, 0f, 57f, true);
            return new Color32(0, 0, 0, 0);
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

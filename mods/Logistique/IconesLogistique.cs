// Icônes du plugin Logistique (anciennement dans Icones.cs du plugin IA) : échelle, demi-échelle, brouette.
using System;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Logistique
{
    public static class IconesLogistique
    {
        internal static void Enregistrer()
        {
            Icones.Enregistrer("echelle", Echelle.Icon);
            Icones.Enregistrer("demiechelle", HalfLadder);
            Icones.Enregistrer("brouette", () => Icones.Draw("CsrBrouetteIcon", BarrowPx));
            // outils améliorés : la sacoche du jeu, gris acier / acier bleui (halo pour la renforcée)
            Icones.Enregistrer("trousseFer", () => Icones.Tinted("_Satchel", new Color(0.55f, 0.6f, 0.68f), new Color(0.12f, 0.12f, 0.14f), false));
            Icones.Enregistrer("trousseRenforcee", () => Icones.Tinted("_Satchel", new Color(0.4f, 0.5f, 0.8f), new Color(0.05f, 0.08f, 0.15f), true));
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
            return Icones.Make("CsrDemiEchelleIcon", o, w, h);
        }

        // brouette de profil : caisse en bois évasée (planches), roue cerclée de fer à l'avant, brancard et pied
        static Color32 BarrowPx(float x, float y)
        {
            // roue : centre (46, 44), rayon 11, jante sombre, moyeu
            float wx = x - 46f, wy = y - 44f, wr = Mathf.Sqrt(wx * wx + wy * wy);
            if (wr <= 11f)
            {
                if (wr > 8.5f) return Icones.C(0.32f, 0.33f, 0.36f);                       // cercle de fer
                if (wr < 2.5f) return Icones.C(0.35f, 0.36f, 0.4f);                        // moyeu
                bool spoke = Mathf.Abs(wx) < 1.3f || Mathf.Abs(wy) < 1.3f;
                return spoke ? Icones.C(0.62f, 0.42f, 0.2f) : new Color32(0, 0, 0, 0);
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
                    return Icones.C(0.8f * f, 0.55f * f, 0.27f * f);
                }
            }
            // brancard (vers l'arrière, en haut à gauche) et pied
            if (x >= 2f && x <= 22f && Mathf.Abs(y - (30f + (22f - x) * 0.25f)) <= 1.8f) return Icones.C(0.7f, 0.48f, 0.23f);
            if (x >= 15f && x <= 18f && y >= 36f && y <= 52f) return Icones.C(0.66f, 0.45f, 0.22f);
            return new Color32(0, 0, 0, 0);
        }
    }
}

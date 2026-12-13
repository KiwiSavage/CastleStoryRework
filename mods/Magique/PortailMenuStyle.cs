// 0.1.1 : habillage du bandeau de messages des portails aux couleurs de l'interface du jeu.
//
// Le choix de la destination se fait désormais dans la vraie roue du jeu (PortailRoue : sous-menu « Traverser le
// portail », un bouton par destination) ; l'ancienne fenêtre IMGUI a été retirée (retour joueur : « ça se voit que
// c'est un menu en plus »). Cette classe ne sert plus qu'au bandeau de messages de PortailOrdre (destination
// inaccessible, conseil de la roue…), dessiné avec les ressources de l'interface du jeu, trouvées une fois à
// l'exécution (aucun fichier livré) :
//  - police : celle des textes uGUI du jeu (Brix.UI.BrixText / UnityEngine.UI.Text), la plus utilisée ;
//  - fond : sprite 9-tranches le plus fréquent des Image du jeu (hors boutons), dessiné en 9 morceaux (le sprite peut
//    être dans un atlas) ; sans sprite, fond noir à 90 % comme l'infobulle du jeu (Tooltip.Show).
// Une ligne de journal dit ce qui a été trouvé ; tout ce qui manque retombe sur un style simple. (Relecture : sons,
// sprite et couleurs de bouton de l'ancienne fenêtre retirés, plus rien ne s'en servait.)
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace CastleStoryRework.Magique
{
    internal static class PortailMenuStyle
    {
        static bool _fait;
        internal static Font Police;
        internal static Sprite Fond;
        internal static Color CouleurFond = new Color(0f, 0f, 0f, 0.9f);   // infobulle du jeu
        static Texture2D _uni;

        // sprites intégrés d'Unity (ressources par défaut de uGUI) : pas la DA du jeu
        static readonly string[] SpritesUnity = { "UISprite", "Background", "InputFieldBackground", "Knob", "Checkmark", "DropdownArrow", "UIMask" };

        static bool SpriteUnity(Sprite s)
        {
            foreach (string n in SpritesUnity) if (s.name == n) return true;
            return false;
        }

        // recherche unique (premier affichage du bandeau, partie chargée : l'interface du jeu existe)
        internal static void Preparer()
        {
            if (_fait) return;
            _fait = true;
            var sb = new StringBuilder("[Portail] bandeau de messages : présentation aux couleurs du jeu (le choix de destination est dans la roue) ; ");
            try
            {
                // police la plus utilisée par les textes uGUI du jeu (hors police intégrée Arial)
                var polices = new Dictionary<Font, int>();
                foreach (Text t in Resources.FindObjectsOfTypeAll<Text>())
                {
                    if (t == null || t.font == null || t.font.name == "Arial") continue;
                    int n; polices.TryGetValue(t.font, out n); polices[t.font] = n + 1;
                }
                int best = 0;
                foreach (var kv in polices) if (kv.Value > best) { best = kv.Value; Police = kv.Key; }
                if (Police != null)
                {
                    sb.Append("police « ").Append(Police.name).Append(" » (").Append(best).Append(" texte(s) du jeu)");
                }
                else sb.Append("police du jeu introuvable (police de l'IMGUI)");

                // sprite 9-tranches le plus fréquent des Image qui ne sont pas le graphisme d'un bouton (Selectable)
                var fonds = new Dictionary<Sprite, int>();
                var teinteFond = new Dictionary<Sprite, Color>();
                foreach (Image im in Resources.FindObjectsOfTypeAll<Image>())
                {
                    if (im == null) continue;
                    Sprite s = im.sprite;
                    if (s == null || s.texture == null || s.border.sqrMagnitude < 1f || SpriteUnity(s)) continue;
                    Selectable sel = im.GetComponent<Selectable>();
                    if (sel != null && sel.targetGraphic == im) continue;
                    int n; fonds.TryGetValue(s, out n); fonds[s] = n + 1;
                    if (n == 0) teinteFond[s] = im.color;
                }
                best = 0;
                foreach (var kv in fonds) if (kv.Value > best) { best = kv.Value; Fond = kv.Key; }
                if (Fond != null)
                {
                    Color c = teinteFond[Fond];
                    CouleurFond = new Color(c.r, c.g, c.b, Mathf.Max(0.85f, c.a));
                    sb.Append(", fond « ").Append(Fond.name).Append(" » (").Append(best).Append(" image(s), bords ").Append(Fond.border).Append(")");
                }
                else sb.Append(", fond noir à 90 % de l'infobulle du jeu (aucun sprite 9-tranches trouvé)");
                sb.Append(".");
                Plugin.Log.LogInfo(sb.ToString());
            }
            catch (Exception e) { Plugin.Log.LogWarning(sb.Append("recherche des ressources échouée (style simple) : ").Append(e.Message).ToString()); }
        }

        static Texture2D Uni
        {
            get
            {
                if (_uni == null)
                {
                    _uni = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "CsrMenuUni", hideFlags = HideFlags.HideAndDontSave };
                    _uni.SetPixel(0, 0, Color.white); _uni.Apply();
                }
                return _uni;
            }
        }

        // cadre : sprite 9-tranches (dans un atlas ou non), sinon aplat de la couleur
        internal static void Cadre(Rect r, Sprite s, Color c)
        {
            Color avant = GUI.color;
            GUI.color = c;
            try
            {
                if (s == null || s.texture == null) { GUI.DrawTexture(r, Uni); return; }
                Texture tex = s.texture;
                Rect tr = s.textureRect;
                float W = tex.width, H = tex.height;
                Vector4 b = s.border;   // gauche, bas, droite, haut (pixels)
                float k = Mathf.Min(1f, Mathf.Min(r.width / Mathf.Max(1f, b.x + b.z), r.height / Mathf.Max(1f, b.y + b.w)));
                float x0 = r.x, x1 = r.x + b.x * k, x2 = r.xMax - b.z * k, x3 = r.xMax;
                float y0 = r.y, y1 = r.y + b.w * k, y2 = r.yMax - b.y * k, y3 = r.yMax;
                float u0 = tr.x / W, u1 = (tr.x + b.x) / W, u2 = (tr.xMax - b.z) / W, u3 = tr.xMax / W;
                float v0 = tr.y / H, v1 = (tr.y + b.y) / H, v2 = (tr.yMax - b.w) / H, v3 = tr.yMax / H;
                // rangée du haut (v2..v3), du milieu (v1..v2), du bas (v0..v1)
                Ligne(tex, y0, y1, v2, v3, x0, x1, x2, x3, u0, u1, u2, u3);
                Ligne(tex, y1, y2, v1, v2, x0, x1, x2, x3, u0, u1, u2, u3);
                Ligne(tex, y2, y3, v0, v1, x0, x1, x2, x3, u0, u1, u2, u3);
            }
            finally { GUI.color = avant; }
        }

        static void Ligne(Texture t, float ya, float yb, float va, float vb, float x0, float x1, float x2, float x3, float u0, float u1, float u2, float u3)
        {
            if (yb - ya < 0.01f) return;
            Morceau(t, x0, x1, ya, yb, u0, u1, va, vb);
            Morceau(t, x1, x2, ya, yb, u1, u2, va, vb);
            Morceau(t, x2, x3, ya, yb, u2, u3, va, vb);
        }

        static void Morceau(Texture t, float xa, float xb, float ya, float yb, float ua, float ub, float va, float vb)
        {
            if (xb - xa < 0.01f) return;
            GUI.DrawTextureWithTexCoords(new Rect(xa, ya, xb - xa, yb - ya), t, new Rect(ua, va, ub - ua, vb - va));
        }
    }
}

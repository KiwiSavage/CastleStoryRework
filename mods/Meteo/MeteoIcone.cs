// Icône de météo en haut à droite de l'écran (demande du 18/12 : « quand la météo altère le comportement des
// Bricktrons, une icône en haut à droite, avec au survol la description du temps »). Fiche : docs/design/meteo.md, § 9.
// - Visible tant qu'un effet de jeu est actif : ralentissement (MeteoEffets.Facteur < 1 ; chez un invité, Facteur est
//   calculé à partir du ralentissement reçu de l'hôte) ou lanternes allumées sous l'orage (MeteoEffets.Lanternes > 0).
//   Brume et brouillard sont purement visuels : ils n'affichent rien. Fondu d'entrée et de sortie de 0,6 s.
// - Image de 36 px dessinée par le code (fond sombre arrondi, nuage et gouttes, nuage et éclair, flocon, bancs de
//   brouillard), une texture par phénomène, créée une seule fois au premier affichage. Aucun fichier ajouté.
// - Info-bulle au survol (GUI.Box et GUI.DrawTexture seuls : aucun bouton, les clics passent au jeu) : phénomène et
//   intensité, effets exacts, durée restante approximative si elle est connue (hôte ; invité seulement pendant le
//   plateau et la descente, quand l'hôte l'a diffusée). Texte refait seulement quand l'état ou la langue change.
// - Placée sous le menu du coin supérieur droit du jeu (bouton d'accueil de 65 × 64, GS_TopMenu.lua) ; décalage réglable.
using System.Text;
using CastleStoryRework.Commun;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    internal static class MeteoIcone
    {
        const int Taille = 36;
        const float Marge = 8f, BarreDroite = 40f, HautParDefaut = 76f, LargeurBulle = 300f;

        static readonly Texture2D[] _textures = new Texture2D[5];
        static float _alpha;
        static bool _actif;
        static Phenomene _phen;             // dernier phénomène affiché (gardé pendant le fondu de sortie)
        static float _prochainEtat;

        // état résumé, comparé à chaque relecture pour ne refaire le texte que s'il change
        static int _cleIntensite = -1, _clePct = -1, _cleMinutes = int.MinValue, _cleLangue = -1;
        static bool _cleLanternes;
        static Phenomene _clePhen = Phenomene.Clair;

        static readonly StringBuilder _sb = new StringBuilder(256);
        static readonly GUIContent _bulle = new GUIContent();
        static float _hauteurBulle = -1f;
        static GUIStyle _styleBulle;

        internal static void Arreter() { _actif = false; _alpha = 0f; _prochainEtat = 0f; }

        // Fermeture du plugin : les textures dessinées par le code ne sont pas libérées par Unity.
        internal static void Detruire()
        {
            for (int i = 0; i < _textures.Length; i++)
            {
                if (_textures[i] != null) Object.Destroy(_textures[i]);
                _textures[i] = null;
            }
        }

        // Depuis Plugin.Update, même hors partie (le fondu de sortie et l'effacement au changement de scène).
        internal static void Tick()
        {
            if (!Plugin.IconeMeteo.Value || !Meteo.EnJeu) { _actif = false; _alpha = 0f; return; }
            float reel = Time.realtimeSinceStartup;
            if (reel >= _prochainEtat)
            {
                _prochainEtat = reel + 0.25f;
                Relire();
            }
            _alpha = Mathf.MoveTowards(_alpha, _actif ? 1f : 0f, Time.unscaledDeltaTime / 0.6f);
        }

        static void Relire()
        {
            float facteur = MeteoEffets.Facteur;
            bool lanternes = MeteoEffets.Lanternes > 0f;
            _actif = facteur < 1f || lanternes;
            if (!_actif) return;
            _phen = Meteo.Actuel;

            int pct = facteur < 1f ? Mathf.Max(1, Mathf.RoundToInt((1f - facteur) * 100f)) : 0;
            float i = Meteo.Intensite;
            int cleI = i < 0.4f ? 0 : i < 0.75f ? 1 : 2;
            int minutes = MinutesRestantes();
            int langue = Langue.Version;
            if (_phen == _clePhen && cleI == _cleIntensite && pct == _clePct && lanternes == _cleLanternes &&
                minutes == _cleMinutes && langue == _cleLangue) return;
            _clePhen = _phen; _cleIntensite = cleI; _clePct = pct; _cleLanternes = lanternes;
            _cleMinutes = minutes; _cleLangue = langue;
            Construire(cleI, pct, lanternes, minutes);
        }

        // -2 : météo forcée (pas de fin), -1 : inconnue, 0 : moins d'une minute, sinon minutes arrondies.
        // Fin de l'effet ≈ fin du plateau + descente (au rythme de la montée, la transition est symétrique).
        static int MinutesRestantes()
        {
            float now = Time.time, v = Mathf.Max(0.001f, Meteo.Vitesse), s;
            switch (Meteo.PhaseActuelle)
            {
                case Phase.Montee:
                    if (Meteo.EstInvite) return -1;          // l'hôte ne diffuse pas encore la durée du plateau
                    if (Meteo.Forcee || Meteo.PlateauDuree > 86000f) return -2;
                    s = (Meteo.Cible - Meteo.Intensite) / v + Meteo.PlateauDuree + Meteo.Cible / v;
                    break;
                case Phase.Plateau:
                    if (!Meteo.EstInvite && Meteo.Forcee) return -2;
                    if (Meteo.FinPhase - now > 86000f) return Meteo.EstInvite ? -1 : -2;
                    s = Mathf.Max(0f, Meteo.FinPhase - now) + Meteo.Intensite / v;
                    break;
                case Phase.Descente:
                    s = Meteo.Intensite / v;
                    break;
                default:
                    return -1;
            }
            return s < 60f ? 0 : Mathf.RoundToInt(s / 60f);
        }

        static void Construire(int cleI, int pct, bool lanternes, int minutes)
        {
            bool fr = Langue.Francais;
            _sb.Length = 0;
            _sb.Append(Nom(_phen, fr)).Append(" (");
            if (fr) _sb.Append(cleI == 0 ? "faible" : cleI == 1 ? "modérée" : "forte");
            else _sb.Append(cleI == 0 ? "light" : cleI == 1 ? "moderate" : "heavy");
            _sb.Append(')');
            if (pct > 0)
            {
                _sb.Append('\n');
                if (fr) _sb.Append("Les Bricktrons avancent ").Append(pct).Append(" % moins vite.");
                else _sb.Append("Bricktrons move ").Append(pct).Append("% slower.");
            }
            if (lanternes)
                _sb.Append('\n').Append(fr ? "Les lanternes alliées s'allument comme la nuit."
                    : "Allied lanterns light up as at night.");
            if (minutes == -2) _sb.Append('\n').Append(fr ? "Météo forcée : pas de fin prévue." : "Weather forced: no planned end.");
            else if (minutes == 0) _sb.Append('\n').Append(fr ? "Fin dans moins d'une minute." : "Ends in less than a minute.");
            else if (minutes > 0)
            {
                _sb.Append('\n');
                if (fr) _sb.Append("Fin dans environ ").Append(minutes).Append(" min.");
                else _sb.Append("Ends in about ").Append(minutes).Append(minutes == 1 ? " minute." : " minutes.");
            }
            _bulle.text = _sb.ToString();
            _hauteurBulle = -1f;
        }

        static string Nom(Phenomene p, bool fr)
        {
            switch (p)
            {
                case Phenomene.Pluie: return fr ? "Pluie" : "Rain";
                case Phenomene.Orage: return fr ? "Orage" : "Thunderstorm";
                case Phenomene.Neige: return fr ? "Neige" : "Snow";
                case Phenomene.Brouillard: return fr ? "Brouillard" : "Fog";
            }
            return fr ? "Ciel clair" : "Clear sky";
        }

        // Appelé depuis Plugin.OnGUI : sortie immédiate sans icône.
        internal static void Dessiner()
        {
            if (_alpha <= 0f || _cleLangue < 0) return;
            Texture2D tex = Texture(_phen);
            // à gauche de la barre d'icônes du bord droit du jeu (environ 36 px en 1080p, mise à l'échelle avec la
            // hauteur de l'écran) : retour en jeu du 18/12, l'icône la recouvrait sur un écran de 1440 px de haut.
            float barre = BarreDroite * Mathf.Max(1f, Screen.height / 1080f);
            float x = Screen.width - barre - Marge - Taille + Plugin.IconeDecalageX.Value;
            float y = HautParDefaut + Plugin.IconeDecalageY.Value;
            var r = new Rect(x, y, Taille, Taille);
            Color c = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, _alpha);
            GUI.DrawTexture(r, tex);

            if (_alpha > 0.5f && r.Contains(Event.current.mousePosition))
            {
                if (_styleBulle == null)
                {
                    _styleBulle = new GUIStyle(GUI.skin.box) { fontSize = 14, wordWrap = true, alignment = TextAnchor.UpperLeft };
                    _styleBulle.padding = new RectOffset(10, 10, 8, 8);
                    _styleBulle.normal.textColor = new Color(1f, 0.92f, 0.7f);
                }
                if (_hauteurBulle < 0f) _hauteurBulle = _styleBulle.CalcHeight(_bulle, LargeurBulle);
                float bx = Mathf.Clamp(r.xMax - LargeurBulle, 4f, Mathf.Max(4f, Screen.width - LargeurBulle - 4f));
                float by = r.yMax + 6f;
                if (by + _hauteurBulle > Screen.height - 4f) by = Mathf.Max(4f, r.y - 6f - _hauteurBulle);
                // dessinée deux fois : la boîte du thème par défaut est très transparente
                var rb = new Rect(bx, by, LargeurBulle, _hauteurBulle);
                GUI.Box(rb, GUIContent.none, _styleBulle);
                GUI.Box(rb, _bulle, _styleBulle);
            }
            GUI.color = c;
        }

        // ------------------------------------------------------------------ dessin des icônes (une fois par phénomène)

        static Texture2D Texture(Phenomene p)
        {
            int k = (int)p;
            if (k < 0 || k >= _textures.Length) k = 0;
            if (_textures[k] == null) _textures[k] = Peindre(p);
            return _textures[k];
        }

        static readonly Color Fond = new Color(0.08f, 0.08f, 0.1f, 0.8f);
        static readonly Color Bord = new Color(1f, 0.85f, 0.3f, 0.9f);          // jaune du bandeau
        static readonly Color Nuage = new Color(0.82f, 0.84f, 0.88f, 1f);
        static readonly Color NuageSombre = new Color(0.55f, 0.57f, 0.63f, 1f);
        static readonly Color Goutte = new Color(0.45f, 0.7f, 1f, 1f);
        static readonly Color Eclair = new Color(1f, 0.88f, 0.25f, 1f);
        static readonly Color Flocon = new Color(0.9f, 0.96f, 1f, 1f);
        static readonly Color Banc = new Color(0.78f, 0.8f, 0.84f, 1f);

        static Texture2D Peindre(Phenomene p)
        {
            var tex = new Texture2D(Taille, Taille, TextureFormat.ARGB32, false);
            tex.name = "CsrMeteoIcone" + p;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.hideFlags = HideFlags.HideAndDontSave;
            var px = new Color[Taille * Taille];
            for (int yy = 0; yy < Taille; yy++)
                for (int xx = 0; xx < Taille; xx++)
                {
                    // repère : origine en haut à gauche, y vers le bas (les lignes de la texture partent du bas)
                    float x = xx + 0.5f, y = Taille - yy - 0.5f;
                    float dFond = Rectangle(x, y, 18f, 18f, 16.5f, 16.5f, 6f);
                    Color c = Couvrir(new Color(0f, 0f, 0f, 0f), Fond, dFond);
                    c = Couvrir(c, Bord, Mathf.Abs(dFond + 0.75f) - 0.75f);
                    if (dFond < 0f) c = Motif(p, x, y, c);
                    px[yy * Taille + xx] = c;
                }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        static Color Motif(Phenomene p, float x, float y, Color c)
        {
            switch (p)
            {
                case Phenomene.Pluie:
                    c = Couvrir(c, Nuage, NuageForme(x, y, 20f));
                    for (int g = 0; g < 3; g++)
                    {
                        float gx = 12f + g * 6f;
                        c = Couvrir(c, Goutte, Segment(x, y, gx + 1.5f, 24f, gx - 0.5f, 30f) - 1.1f);
                    }
                    break;
                case Phenomene.Orage:
                    c = Couvrir(c, NuageSombre, NuageForme(x, y, 19f));
                    float e = Mathf.Min(Segment(x, y, 21f, 17f, 16f, 25f), Segment(x, y, 16f, 25f, 20.5f, 25f));
                    e = Mathf.Min(e, Segment(x, y, 20.5f, 25f, 15.5f, 32f));
                    c = Couvrir(c, Eclair, e - 1.3f);
                    break;
                case Phenomene.Neige:
                {
                    float d = 99f;
                    for (int b = 0; b < 3; b++)
                    {
                        float a = b * Mathf.PI / 3f, ca = Mathf.Cos(a) * 11f, sa = Mathf.Sin(a) * 11f;
                        d = Mathf.Min(d, Segment(x, y, 18f - ca, 18f - sa, 18f + ca, 18f + sa));
                    }
                    for (int b = 0; b < 6; b++)   // petites branches en V au bout de chaque bras
                    {
                        float a = b * Mathf.PI / 3f, ex = 18f + Mathf.Cos(a) * 7f, ey = 18f + Mathf.Sin(a) * 7f;
                        float a1 = a + 0.7f, a2 = a - 0.7f;
                        d = Mathf.Min(d, Segment(x, y, ex, ey, ex + Mathf.Cos(a1) * 3.5f, ey + Mathf.Sin(a1) * 3.5f));
                        d = Mathf.Min(d, Segment(x, y, ex, ey, ex + Mathf.Cos(a2) * 3.5f, ey + Mathf.Sin(a2) * 3.5f));
                    }
                    c = Couvrir(c, Flocon, d - 1.1f);
                    break;
                }
                case Phenomene.Brouillard:
                {
                    float d = Mathf.Min(Segment(x, y, 9f, 12f, 25f, 12f), Segment(x, y, 12f, 18f, 28f, 18f));
                    d = Mathf.Min(d, Segment(x, y, 8f, 24f, 22f, 24f));
                    c = Couvrir(c, Banc, d - 2f);
                    break;
                }
            }
            return c;
        }

        // Nuage : union de trois disques et d'une base arrondie, centré en x = 18, base à la hauteur « bas ».
        static float NuageForme(float x, float y, float bas)
        {
            float d = Rectangle(x, y, 18f, bas - 2.5f, 9f, 3.5f, 3.5f);
            d = Mathf.Min(d, Disque(x, y, 13f, bas - 4f, 4.5f));
            d = Mathf.Min(d, Disque(x, y, 19f, bas - 7f, 6f));
            d = Mathf.Min(d, Disque(x, y, 24.5f, bas - 4f, 4f));
            return d;
        }

        static float Disque(float x, float y, float cx, float cy, float rayon)
        {
            float dx = x - cx, dy = y - cy;
            return Mathf.Sqrt(dx * dx + dy * dy) - rayon;
        }

        // Distance signée à un rectangle arrondi de centre (cx, cy), demi-côtés (hx, hy), rayon des coins r.
        static float Rectangle(float x, float y, float cx, float cy, float hx, float hy, float r)
        {
            float qx = Mathf.Abs(x - cx) - hx + r, qy = Mathf.Abs(y - cy) - hy + r;
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static float Segment(float x, float y, float ax, float ay, float bx, float by)
        {
            float px = x - ax, py = y - ay, dx = bx - ax, dy = by - ay;
            float t = Mathf.Clamp01((px * dx + py * dy) / Mathf.Max(0.0001f, dx * dx + dy * dy));
            float ex = px - dx * t, ey = py - dy * t;
            return Mathf.Sqrt(ex * ex + ey * ey);
        }

        // Pose la couleur c2 sur c1 selon la distance signée d (bord adouci sur un pixel).
        static Color Couvrir(Color c1, Color c2, float d)
        {
            float a = Mathf.Clamp01(0.5f - d) * c2.a;
            if (a <= 0f) return c1;
            float outA = a + c1.a * (1f - a);
            if (outA <= 0f) return c1;
            float k = c1.a * (1f - a);
            return new Color((c2.r * a + c1.r * k) / outA, (c2.g * a + c1.g * k) / outA, (c2.b * a + c1.b * k) / outA, outA);
        }
    }
}

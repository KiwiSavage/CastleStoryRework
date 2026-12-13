// Annonces de 5 s en haut de l'écran, dans le style du bandeau des Bricktrons bloqués (mods/AI/Bloques.cs),
// placées juste en dessous pour ne pas le recouvrir. Anglais si le jeu n'est pas en français.
using System;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    internal static class MeteoBandeau
    {
        static string _texte;
        static GUIContent _contenu;
        static float _largeur = -1f;
        static float _jusqua;
        static GUIStyle _style;

        static bool Francais()
        {
            try
            {
                string l = I2.Loc.LocalizationManager.CurrentLanguage;
                return string.IsNullOrEmpty(l) || l.StartsWith("Fr", StringComparison.OrdinalIgnoreCase);
            }
            catch { return true; }
        }

        static void Afficher(string fr, string en, bool toujours)
        {
            if (!toujours && !Plugin.Annonces.Value) return;
            _texte = Francais() ? fr : en;
            _contenu = new GUIContent(_texte);
            _largeur = -1f;
            _jusqua = Time.realtimeSinceStartup + 5f;
        }

        internal static void Effacer() { _texte = null; }

        internal static void Debut(Phenomene p)
        {
            switch (p)
            {
                case Phenomene.Pluie:
                    if (Plugin.RalentissementPluie.Value > 0)
                        Afficher("Il commence à pleuvoir : les Bricktrons avancent un peu moins vite.",
                            "It's starting to rain: Bricktrons move a little slower.", false);
                    else Afficher("Il commence à pleuvoir.", "It's starting to rain.", false);
                    break;
                case Phenomene.Orage:
                    if (Plugin.RalentissementOrage.Value > 0)
                        Afficher("Un orage éclate : les Bricktrons avancent un peu moins vite.",
                            "A storm breaks: Bricktrons move a little slower.", false);
                    else Afficher("Un orage éclate.", "A storm breaks.", false);
                    break;
                case Phenomene.Neige:
                    if (Plugin.RalentissementNeige.Value > 0)
                        Afficher("Il neige : les Bricktrons avancent moins vite.", "It's snowing: Bricktrons move slower.", false);
                    else Afficher("Il neige.", "It's snowing.", false);
                    break;
                case Phenomene.Brouillard:
                    Afficher("Le brouillard se lève.", "Fog is rolling in.", false);
                    break;
            }
        }

        internal static void Fin() { Afficher("Le ciel se dégage.", "The sky is clearing.", false); }

        internal static void HoteSeulement() { Afficher("Seul l'hôte décide de la météo.", "Only the host controls the weather.", true); }

        // chez l'hôte : un invité ne s'est pas annoncé (plugin absent) ; la météo n'existe que chez ceux qui l'ont
        internal static void JoueurSansPlugin()
        {
            Afficher("Un joueur n'a pas le plugin Météo : il ne voit pas la météo.",
                "A player doesn't have the Weather plugin: they won't see the weather.", false);
        }

        internal static void Forcee(Phenomene p)
        {
            Afficher("Météo forcée : " + NomFr(p) + ".", "Weather forced: " + NomEn(p) + ".", true);
        }

        static string NomFr(Phenomene p)
        {
            switch (p)
            {
                case Phenomene.Pluie: return "pluie";
                case Phenomene.Orage: return "orage";
                case Phenomene.Neige: return "neige";
                case Phenomene.Brouillard: return "brouillard";
            }
            return "ciel clair";
        }

        static string NomEn(Phenomene p)
        {
            switch (p)
            {
                case Phenomene.Pluie: return "rain";
                case Phenomene.Orage: return "storm";
                case Phenomene.Neige: return "snow";
                case Phenomene.Brouillard: return "fog";
            }
            return "clear sky";
        }

        // Appelé depuis Plugin.OnGUI : sortie immédiate sans bandeau
        internal static void Dessiner()
        {
            if (_texte == null) return;
            if (Time.realtimeSinceStartup > _jusqua) { _texte = null; return; }
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold };
                _style.normal.textColor = new Color(1f, 0.85f, 0.3f);
                _style.hover.textColor = _style.normal.textColor;
            }
            if (_largeur < 0f) _largeur = Mathf.Max(260f, _style.CalcSize(_contenu).x + 40f);
            GUI.Box(new Rect((Screen.width - _largeur) / 2f, 48f, _largeur, 34f), _contenu, _style);
        }
    }
}

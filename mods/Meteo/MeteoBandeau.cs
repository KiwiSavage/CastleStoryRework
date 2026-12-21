// Annonces de 5 s en haut de l'écran, dans le style du bandeau des Bricktrons bloqués (mods/AI/Bloques.cs),
// placées juste en dessous pour ne pas le recouvrir. Anglais si le jeu n'est pas en français (Commun/Langue).
using CastleStoryRework.Commun;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    internal static class MeteoBandeau
    {
        // Les deux textes sont gardés et la langue est choisie au dessin (Commun/Langue) : un changement de langue
        // pendant les 5 s d'affichage est suivi, et aucun texte traduit n'est gardé ailleurs.
        static string _fr, _en;
        static GUIContent _contenu;
        static int _versionLangue = -1;
        static float _largeur = -1f;
        static float _jusqua;
        static GUIStyle _style;
        static int _versionEcran = -1;   // échelle de l'écran du style en cache (Commun.Ecran)

        static void Afficher(string fr, string en, bool toujours)
        {
            if (!toujours && !Plugin.Annonces.Value) return;
            _fr = fr; _en = en;
            _versionLangue = -1;
            _jusqua = Time.realtimeSinceStartup + 5f;
        }

        internal static void Effacer() { _fr = _en = null; }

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

        // brume basse : pas de bandeau pour la brume naturelle (décision du 18/12), seulement pour le forçage F1
        internal static void BrumeForcee() { Afficher("Brume forcée.", "Mist forced.", true); }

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
            if (_fr == null) return;
            if (Time.realtimeSinceStartup > _jusqua) { _fr = _en = null; return; }
            int v = Langue.Version;
            if (_versionLangue != v || _contenu == null)
            {
                _versionLangue = v;
                if (_contenu == null) _contenu = new GUIContent();
                _contenu.text = Langue.T(_fr, _en);
                _largeur = -1f;
            }
            if (_style == null || _versionEcran != Ecran.Version)
            {
                // police et taille suivent la hauteur de l'écran (16 px à 1080p) : lisible en 4K comme en 768p
                _versionEcran = Ecran.Version;
                _style = new GUIStyle(GUI.skin.button) { fontSize = Ecran.Police(16), fontStyle = FontStyle.Bold };
                _style.normal.textColor = new Color(1f, 0.85f, 0.3f);
                _style.hover.textColor = _style.normal.textColor;
                _largeur = -1f;
            }
            if (_largeur < 0f) _largeur = Ecran.Largeur(_style, _contenu, 260f);
            GUI.Box(Ecran.Bandeau(Ecran.RangeeMeteo, _largeur, 34f), _contenu, _style);
        }
    }
}

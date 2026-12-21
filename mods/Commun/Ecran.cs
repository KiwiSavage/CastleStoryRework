// Code commun aux plugins Castle Story Rework (inclus dans chaque plugin par mods/Directory.Build.targets).
// Taille et place des bandeaux IMGUI, pour qu'ils restent lisibles à toutes les résolutions et ne se chevauchent pas.
//
// - Echelle = hauteur de l'écran / 1080, bornée entre 0,75 et 2 (même formule que l'habillage de la Garde-robe) :
//   polices et rectangles sont prévus pour 1080p et multipliés par ce facteur (16 px à 1080p, 32 px en 4K).
// - Version change quand l'échelle change (fenêtre redimensionnée, résolution changée) : un style ou une largeur mis
//   en cache se refait alors.
// - Rangées des bandeaux en haut de l'écran (en pixels à 1080p) : chaque plugin a la sienne, pour que deux messages
//   affichés en même temps (pack complet) ne se recouvrent pas.
// Chaque plugin compile sa propre copie de cette classe (internal) : aucun conflit de type entre plugins.
using UnityEngine;

namespace CastleStoryRework.Commun
{
    internal static class Ecran
    {
        /// <summary>Bouton « Bricktrons bloqués » de l'IA.</summary>
        internal const float RangeeBloques = 8f;
        /// <summary>Annonces de la Météo.</summary>
        internal const float RangeeMeteo = 48f;
        /// <summary>Annonces de la Garde-robe.</summary>
        internal const float RangeeGarderobe = 86f;
        /// <summary>Réponses à un ordre du joueur (brouette, portail) : courtes (4 s), rarement deux à la fois : un ordre
        /// de brouette suivi d'un ordre de portail en moins de 4 s superpose les deux réponses.</summary>
        internal const float RangeeOrdres = 126f;

        static int _hauteur = -1, _version;
        static float _echelle = 1f;

        /// <summary>Facteur d'échelle de l'interface : hauteur de l'écran / 1080, entre 0,75 et 2.</summary>
        internal static float Echelle { get { Relire(); return _echelle; } }

        /// <summary>Change à chaque changement d'échelle.</summary>
        internal static int Version { get { Relire(); return _version; } }

        /// <summary>Taille de police mise à l'échelle (taille donnée pour 1080p).</summary>
        internal static int Police(int taille1080) { return Mathf.Max(1, Mathf.RoundToInt(taille1080 * Echelle)); }

        /// <summary>Rectangle centré horizontalement en haut de l'écran ; y et hauteur donnés pour 1080p, largeur en
        /// pixels réels (déjà mise à l'échelle), ramenée à la largeur de l'écran.</summary>
        internal static Rect Bandeau(float y1080, float largeur, float hauteur1080)
        {
            float k = Echelle;
            float l = Mathf.Min(largeur, Screen.width - 8f);
            return new Rect(Mathf.Round((Screen.width - l) / 2f), Mathf.Round(y1080 * k), Mathf.Ceil(l), Mathf.Round(hauteur1080 * k));
        }

        /// <summary>Largeur d'un bandeau qui tient son texte : au moins min1080 (pour 1080p), texte + marge sinon.</summary>
        internal static float Largeur(GUIStyle style, GUIContent contenu, float min1080)
        {
            float k = Echelle;
            return Mathf.Ceil(Mathf.Max(min1080 * k, style.CalcSize(contenu).x + 40f * k));
        }

        static void Relire()
        {
            int h = Screen.height;
            if (h == _hauteur) return;
            _hauteur = h;
            float e = Mathf.Clamp(h / 1080f, 0.75f, 2f);
            if (!Mathf.Approximately(e, _echelle) || _version == 0) { _echelle = e; _version++; }
        }
    }
}

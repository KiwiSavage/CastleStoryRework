// Brouillard de guerre vu par la météo : la brume basse et les traces de pas ne doivent rien révéler de ce que le
// joueur ne voit pas. Le jeu passe chaque image ses cercles de vision au shader du brouillard de guerre
// (FogOfWarRenderer.VisionArray, 128 entrées : xyz = position, w = portée de vue ; entrées inutilisées à zéro,
// tableau entier à zéro si LocalFactionVision.AllVisible, tableau absent sans brouillard de guerre).
// Mode restreint = au moins un cercle de portée > 0 : un point n'est « vu » que s'il est dans l'une de ces sphères.
// Aucune allocation : lecture du tableau du jeu, nombre d'entrées utiles relu au plus 4 fois par seconde.
using System;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    internal static class MeteoVision
    {
        static int _fin;                // indice + 1 de la dernière entrée de portée > 0
        static float _prochaineLecture;
        static bool _erreur;

        /// <summary>Relit le tableau des cercles de vision (au plus 4 fois par seconde).</summary>
        internal static void Lire()
        {
            float reel = Time.realtimeSinceStartup;
            if (reel < _prochaineLecture) return;
            _prochaineLecture = reel + 0.25f;
            _fin = 0;
            if (_erreur) return;
            try
            {
                Vector4[] v = FogOfWarRenderer.VisionArray;
                if (v == null) return;
                for (int n = v.Length - 1; n >= 0; n--)
                    if (v[n].w > 0f) { _fin = n + 1; break; }
            }
            catch (Exception e) { _erreur = true; Meteo.Erreur("cercles de vision", e); }
        }

        /// <summary>Brouillard de guerre actif : seuls les points dans un cercle de vision sont vus.</summary>
        internal static bool Restreint { get { return _fin > 0; } }

        /// <summary>Point vu par le joueur local (toujours vrai sans brouillard de guerre).</summary>
        internal static bool Vu(Vector3 p)
        {
            if (_fin <= 0) return true;
            Vector4[] v = FogOfWarRenderer.VisionArray;
            if (v == null) return true;
            int fin = Mathf.Min(_fin, v.Length);
            for (int n = 0; n < fin; n++)
            {
                float r = v[n].w;
                if (r <= 0f) continue;
                // distance en 3D (plus stricte que dans le plan) : on ne montre jamais plus que le jeu
                float dx = p.x - v[n].x, dy = p.y - v[n].y, dz = p.z - v[n].z;
                if (dx * dx + dy * dy + dz * dz <= r * r) return true;
            }
            return false;
        }

        internal static void Oublier() { _fin = 0; _prochaineLecture = 0f; }
    }
}

// Lien facultatif avec le plugin Météo, par réflexion (aucune référence de projet) : orage en cours ?
// CastleStoryRework.Meteo.Meteo.Actuel (Phenomene : Clair, Pluie, Orage, Neige, Brouillard) et Meteo.EnJeu.
// Sans Météo, ou si ses champs changent de nom : jamais d'orage, sans erreur.
using System;
using System.Reflection;
using CastleStoryRework.AI;

namespace CastleStoryRework.Ennemis
{
    internal static class MeteoLien
    {
        const int Orage = 2;
        static bool _cherche;
        static FieldInfo _actuel, _enJeu;

        internal static bool OrageEnCours()
        {
            try
            {
                if (!_cherche)
                {
                    _cherche = true;
                    Type t = Fabrique.TypeEntrePlugins("CastleStoryRework.Meteo.Meteo");
                    if (t != null)
                    {
                        const BindingFlags f = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                        _actuel = t.GetField("Actuel", f);
                        _enJeu = t.GetField("EnJeu", f);
                    }
                    Plugin.Log.LogInfo("Ennemis : Météo " + (_actuel != null && _enJeu != null ? "trouvé (orage ×BonusOrage sur la part de volants)." : "absent (pas de bonus d'orage)."));
                }
                if (_actuel == null || _enJeu == null || !(bool)_enJeu.GetValue(null)) return false;
                return Convert.ToInt32(_actuel.GetValue(null)) == Orage;
            }
            catch { return false; }
        }
    }
}

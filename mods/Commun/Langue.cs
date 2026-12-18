// Code commun aux plugins Castle Story Rework (inclus dans chaque .csproj par <Compile Include="..\Commun\*.cs" />).
// Langue des textes vus par le joueur : français si le jeu est en français, anglais sinon.
//
// Le jeu choisit sa langue avec I2 Localization (I2.Loc.LocalizationManager, Assembly-CSharp-firstpass). Attention :
// le « nom » de langue d'I2 n'est pas « French » mais le __LANGUAGE_NAME du meta.json de Info/Languages/<langue>,
// un GUID (« a6fd2d3f-… » pour le français, voir aussi la clé « I2 Language » des PlayerPrefs). Le code de langue
// (__LANGUAGE_CODE, « fr-CA » / « en-CA ») est donc lu en premier.
//
// - Lecture par réflexion des champs privés mLanguageCode / mCurrentLanguage : pas de référence de compilation à
//   firstpass (le plugin Diag n'en a pas), et pas d'appel à l'accesseur CurrentLanguage, qui initialiserait I2 de
//   force avant que le jeu ait chargé ses langues.
// - Résultat mis en cache, relu au plus toutes les 0,5 s : un changement de langue dans les options est vu sans
//   relancer le jeu. Langue pas encore chargée : anglais (Connue = false), relu ensuite.
// - Version change à chaque changement détecté : un texte mis en forme (GUIContent, largeur de bandeau) se refait
//   quand elle change. Aucun texte traduit n'est envoyé sur le réseau : seulement des codes, chaque machine
//   affiche dans sa langue.
// Chaque plugin compile sa propre copie de cette classe (internal) : aucun conflit de type entre plugins.
using System;
using System.Reflection;

namespace CastleStoryRework.Commun
{
    internal static class Langue
    {
        const string GuidFrancais = "a6fd2d3f-be77-4ed2-b02d-aa1755bb61e5";   // Info/Languages/French/meta.json
        const int IntervalleMs = 500;

        static bool _champsLus;
        static FieldInfo _code, _nom;
        static int _prochaine;
        static bool _lu, _francais, _connue;
        static int _version;

        /// <summary>Vrai si le jeu est en français. Faux (anglais) sinon, ou tant que la langue n'est pas chargée.</summary>
        internal static bool Francais { get { Relire(); return _francais; } }

        /// <summary>Vrai une fois la langue du jeu chargée.</summary>
        internal static bool Connue { get { Relire(); return _connue; } }

        /// <summary>Change à chaque changement de langue détecté (et au premier chargement des langues).</summary>
        internal static int Version { get { Relire(); return _version; } }

        /// <summary>Texte français ou anglais selon la langue du jeu. Aucune allocation : renvoie l'un des deux.</summary>
        internal static string T(string fr, string en) { return Francais ? fr : en; }

        static void Relire()
        {
            int t = Environment.TickCount;
            if (_lu && unchecked(t - _prochaine) < 0) return;
            _prochaine = unchecked(t + IntervalleMs);
            _lu = true;
            bool fr = false, connue = false;
            try
            {
                if (!_champsLus) TrouverChamps();
                string code = _code == null ? null : _code.GetValue(null) as string;
                string nom = _nom == null ? null : _nom.GetValue(null) as string;
                if (!string.IsNullOrEmpty(code))
                {
                    connue = true;
                    fr = code.StartsWith("fr", StringComparison.OrdinalIgnoreCase);
                }
                else if (!string.IsNullOrEmpty(nom))
                {
                    connue = true;
                    fr = nom == GuidFrancais || nom.StartsWith("Fr", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch { fr = false; connue = false; }
            if (fr != _francais || connue != _connue) { _francais = fr; _connue = connue; _version++; }
        }

        static void TrouverChamps()
        {
            _champsLus = true;
            Type type = Type.GetType("I2.Loc.LocalizationManager, Assembly-CSharp-firstpass", false);
            if (type == null)
            {
                foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
                {
                    try { type = a.GetType("I2.Loc.LocalizationManager", false); } catch { }
                    if (type != null) break;
                }
            }
            if (type == null) return;
            const BindingFlags f = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            _code = type.GetField("mLanguageCode", f);
            _nom = type.GetField("mCurrentLanguage", f);
        }
    }
}

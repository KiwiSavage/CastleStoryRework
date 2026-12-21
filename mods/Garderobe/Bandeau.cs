// Bandeau de la garde-robe : messages de 4 s en haut de l'écran, à l'habillage de la fenêtre (Habillage), placé en
// dessous de lui (y = 86) pour ne pas le recouvrir. Deux sortes de messages :
//  - réponses des boutons de la garde-robe (« Chapeau de pirate : verrouillé, 500 points ») : affichées tout de suite ;
//  - gains de points, coupés par BandeauGains = false : vague, cristal et victoire tout de suite (« +40 points
//    d'Invasion (vague 12) », « Cristal capturé : +40 points de Conquête ») ; blocs, ressources et jours au plus un
//    toutes les 10 s, cumulés entre deux (« +12 points de Conquête : blocs posés ») ; en Rival « (tenues à venir) ».
// Annonce prioritaire (« Assez de points pour débloquer… », 8 s) : un gain qui arrive pendant qu'elle est affichée ne
// la remplace pas, il attend le bandeau groupé suivant.
// Les deux langues sont gardées et le texte est choisi au dessin (Commun/Langue) : un changement de langue est suivi.
// Netteté (20/12/2026) : police et dimensions à l'échelle de l'écran (Habillage.Echelle, comme la fenêtre), rectangle
// arrondi au pixel entier.
using CastleStoryRework.Commun;
using UnityEngine;

namespace CastleStoryRework.Garderobe
{
    internal static class Bandeau
    {
        const float Duree = 4f, IntervalleGains = 10f;
        internal const float DureeAnnonce = 8f;

        static string _fr, _en;
        static GUIContent _contenu;
        static int _versionLangue = -1;
        static float _largeur = -1f, _jusqua, _prochainGain;
        static bool _prioritaire;
        static GUIStyle _style;
        static int _versionStyle = -1;

        // gains en attente du prochain bandeau, par source (Points.Source)
        static readonly int[] _enAttente = new int[Points.NombreSources];
        static int _typeAttente;

        internal static void Message(string fr, string en) { Message(fr, en, Duree); }

        internal static void Message(string fr, string en, float duree) { Message(fr, en, duree, false); }

        internal static void Message(string fr, string en, float duree, bool prioritaire)
        {
            _fr = fr; _en = en;
            _prioritaire = prioritaire;
            _versionLangue = -1;
            _jusqua = Time.realtimeSinceStartup + duree;
        }

        /// <summary>Gain de n points du type, par la source ; detail = numéro de vague (0 : inconnu).</summary>
        internal static void Gain(int type, int source, int n, int detail)
        {
            if (n <= 0 || source < 0 || source >= _enAttente.Length) return;
            bool annonceAffichee = _prioritaire && _fr != null && Time.realtimeSinceStartup < _jusqua;
            if (!annonceAffichee && (source == Points.Vague || source == Points.Cristal || source == Points.Victoire))
            {
                if (!Plugin.BandeauGains.Value) return;
                string fr = Points.TextePointsFr(type, n), en = Points.TextePointsEn(type, n);
                if (source == Points.Cristal) Message("Cristal capturé : +" + fr, "Crystal captured: +" + en);
                else if (source == Points.Victoire) Message("Victoire : +" + fr, "Victory: +" + en);
                else if (detail > 0) Message("+" + fr + " (vague " + detail + ")", "+" + en + " (wave " + detail + ")");
                else Message("+" + fr + " (vague repoussée)", "+" + en + " (wave repelled)");
                return;
            }
            _typeAttente = type;
            _enAttente[source] += n;
        }

        internal static void ViderGains()
        {
            for (int i = 0; i < _enAttente.Length; i++) _enAttente[i] = 0;
        }

        // appelé par Points.Tick (une fois par image, sans allocation sauf au moment d'afficher)
        internal static void Tick()
        {
            float t = Time.realtimeSinceStartup;
            if (t < _prochainGain) return;
            int total = 0, principale = -1, max = 0;
            for (int i = 0; i < _enAttente.Length; i++)
            {
                total += _enAttente[i];
                if (_enAttente[i] > max) { max = _enAttente[i]; principale = i; }
            }
            if (total <= 0) return;
            ViderGains();
            if (!Plugin.BandeauGains.Value) return;
            // un message de bouton encore affiché passe avant : le gain attend le bandeau suivant
            if (_fr != null && t < _jusqua) { _enAttente[principale] += total; _prochainGain = _jusqua; return; }
            _prochainGain = t + IntervalleGains;
            string fr = Points.TextePointsFr(_typeAttente, total), en = Points.TextePointsEn(_typeAttente, total);
            if (_typeAttente == Points.Rival) Message("+" + fr + " (tenues à venir)", "+" + en + " (outfits coming later)");
            else Message("+" + fr + " : " + Points.RaisonFr(principale), "+" + en + ": " + Points.RaisonEn(principale));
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
            Habillage.Preparer();
            if (_style == null || _versionStyle != Habillage.Version)
            {
                // habillage de la fenêtre (bois sombre, liseré doré, police du jeu) ; refait si la police du jeu arrive
                _style = Habillage.StyleBandeau(Mathf.Max(1, Mathf.RoundToInt(16f * Habillage.Echelle)));
                _versionStyle = Habillage.Version;
                _largeur = -1f;
            }
            float k = Habillage.Echelle;
            if (_largeur < 0f) _largeur = Mathf.Ceil(Mathf.Max(260f * k, _style.CalcSize(_contenu).x + 40f * k));
            // même rectangle que les autres bandeaux (largeur ramenée à celle de l'écran)
            GUI.Box(Ecran.Bandeau(Ecran.RangeeGarderobe, _largeur, 34f), _contenu, _style);
        }
    }
}

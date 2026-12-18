// Socle de la suite de la Météo (fiche docs/design/meteo-suite.md, 3.0 et lot A) : humidité et vent communs.
// - Humidité h (0 à 1) : « à quel point le monde est mouillé ». Cible : intensité en pluie et en orage, 0,15 en
//   brouillard, 0 sinon ; montée de 1/90 par seconde au plus, séchage en DureeSechageMinutes (deux fois plus lent de
//   20 h à 6 h). Suit le temps de jeu (figée en pause, accélérée en x2/x4). Remise à 0 à chaque niveau.
// - Vent : direction (degrés) et force de base (0 à 1) selon le temps × ForceVentMax. Direction tirée au chargement,
//   puis ± 20° au plus à chaque nouveau phénomène (jamais plus de 20° d'une ligne « vent » à la suivante) et ± 5° toutes
//   les 2 min, sans s'écarter de plus de 20° de la dernière direction journalisée. Le rendu suit une direction lissée
//   (2° par seconde) : aucun saut visible.
// L'hôte (ou la partie solo) décide ; il diffuse humidité, cible et force dans le bloc « suite » du message 9432, et la
// direction dans le champ ventDegres du bloc brume (un invité sans le bloc « suite » voit donc la brume dans le même sens). Un invité qui
// ne reçoit pas le bloc « suite » calcule humidité et force lui-même à partir de l'état reçu.
// Force envoyée -1 : « Vent » coupé chez l'hôte (pluie verticale, brume avec sa propre direction).
// Aucune allocation par image : quelques calculs, journal au plus toutes les 30 s.
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    internal static class MeteoSocle
    {
        const float MonteeMax = 1f / 90f;          // par seconde de jeu
        const float LissageDirection = 2f;          // degrés par seconde (rendu)
        const float LissageForce = 0.1f;            // par seconde (passage pluie → orage)
        const float DeriveIntervalle = 120f;        // secondes de jeu entre deux dérives de ± 5°

        // état commun (hôte : décidé ; invité : reçu ou calculé)
        internal static float Humidite, HumiditeCible;
        internal static float VentForce;            // force de base, 0 à 1 (0 si le vent est coupé)
        internal static int VentDegres;             // direction décidée (0-359)
        internal static bool VentActif = true;      // « Vent » de l'hôte (invité : d'après le bloc reçu)

        static float _degresLisse;                  // direction suivie par le rendu
        static float _forceLisse;
        static int _degresReference;                // dernière direction journalisée
        static Phenomene _phenomeneVu;
        static float _prochaineDerive;
        static float _prochainJournal;
        static bool _initialise;
        static readonly System.Random _rnd = new System.Random();

        // invité
        static bool _suiteRecue, _suiteJournalisee;
        static float _forceRecue;

        // vecteurs du rendu (blocs par seconde), recalculés 4 fois par seconde au plus
        static Vector3 _direction = Vector3.right;
        static float _prochainVecteur;

        /// <summary>Le vent incline la pluie et pousse la brume (réglage de l'hôte, ou bloc reçu chez un invité).</summary>
        internal static bool VentVisible { get { return Meteo.EnJeu && VentActif; } }

        /// <summary>Direction horizontale du vent (vecteur unité, lissé).</summary>
        internal static Vector3 Direction { get { return _direction; } }

        /// <summary>Force lissée utilisée par le rendu (0 si le vent est coupé).</summary>
        // Rafales comprises (lot B, MeteoRafales : + 0,3 à + 0,6 pendant 2 à 6 s), plafond 1,6.
        internal static float ForceRendu { get { return VentActif ? Mathf.Min(1.6f, _forceLisse + MeteoRafales.Rafale) : 0f; } }

        internal static void Demarrer()
        {
            Humidite = 0f; HumiditeCible = 0f;
            VentActif = Plugin.Vent.Value;
            VentDegres = _rnd.Next(0, 360);
            _degresReference = VentDegres;
            _degresLisse = VentDegres;
            VentForce = ForceBase(Meteo.Actuel, Meteo.Intensite);
            _forceLisse = VentForce;
            _phenomeneVu = Meteo.Actuel;
            _prochaineDerive = Time.time + DeriveIntervalle;
            _prochainJournal = 0f;
            _suiteRecue = false; _suiteJournalisee = false; _forceRecue = 0f;
            _initialise = true;
            CalculerVecteur();
            if (!Meteo.EstInvite)
                Plugin.Log.LogInfo(string.Format("[Météo] vent : {0}°, force {1:0.00}{2} (tiré au chargement).",
                    VentDegres, VentForce, VentActif ? "" : ", réglage Vent coupé"));
        }

        internal static void Arreter()
        {
            Humidite = 0f; HumiditeCible = 0f; VentForce = 0f; _forceLisse = 0f;
            _suiteRecue = false; _suiteJournalisee = false;
            _initialise = false;
        }

        static float ForceBase(Phenomene p, float intensite)
        {
            if (!Plugin.Vent.Value) return 0f;
            float f;
            switch (p)
            {
                case Phenomene.Brouillard: f = 0.05f; break;
                case Phenomene.Neige: f = 0.3f; break;
                case Phenomene.Pluie: f = 0.35f + 0.25f * intensite; break;
                case Phenomene.Orage: f = 0.6f + 0.4f * intensite; break;
                default: f = 0.15f; break;
            }
            return Mathf.Clamp01(f * Plugin.ForceVentMax.Value);
        }

        static float CibleHumidite(Phenomene p, float intensite)
        {
            switch (p)
            {
                case Phenomene.Pluie:
                case Phenomene.Orage: return Mathf.Clamp01(intensite);
                case Phenomene.Brouillard: return 0.15f;
            }
            return 0f;
        }

        // ------------------------------------------------------------------ boucle (depuis Meteo.Tick, en partie)
        internal static void Tick()
        {
            if (!_initialise) return;
            float dt = Time.deltaTime;   // temps de jeu : 0 en pause, accéléré en x2/x4
            bool invite = Meteo.EstInvite;

            if (!invite)
            {
                VentActif = Plugin.Vent.Value;
                HumiditeCible = CibleHumidite(Meteo.Actuel, Meteo.Intensite);
                VentForce = ForceBase(Meteo.Actuel, Meteo.Intensite);
                SuivreDirection();
            }
            else if (!_suiteRecue)
            {
                // hôte sans bloc « suite » : même règle que l'hôte, à partir de l'état reçu et des réglages locaux
                VentActif = Plugin.Vent.Value;
                HumiditeCible = CibleHumidite(Meteo.Actuel, Meteo.Intensite);
                VentForce = ForceBase(Meteo.Actuel, Meteo.Intensite);
            }
            else VentForce = _forceRecue;

            float forcee = Plugin.ForcerHumidite.Value;
            if (!invite && forcee >= 0f) { Humidite = Mathf.Clamp01(forcee); HumiditeCible = Humidite; }
            else if (dt > 0f)
            {
                if (HumiditeCible > Humidite) Humidite = Mathf.MoveTowards(Humidite, HumiditeCible, MonteeMax * dt);
                else
                {
                    float sechage = 1f / (60f * Mathf.Max(1f, Plugin.DureeSechageMinutes.Value));
                    float h = Meteo.Heure;
                    if (h >= 20f || h < 6f) sechage *= 0.5f;
                    Humidite = Mathf.MoveTowards(Humidite, HumiditeCible, sechage * dt);
                }
            }

            if (dt > 0f)
            {
                _degresLisse = Mathf.MoveTowardsAngle(_degresLisse, VentDegres, LissageDirection * dt);
                _forceLisse = Mathf.MoveTowards(_forceLisse, VentForce, LissageForce * dt);
            }
            float reel = Time.realtimeSinceStartup;
            if (reel >= _prochainVecteur) { _prochainVecteur = reel + 0.25f; CalculerVecteur(); }

            if (Plugin.JournalDetaille.Value && reel >= _prochainJournal)
            {
                _prochainJournal = reel + 30f;
                Plugin.Log.LogInfo(string.Format("[Météo] humidité : {0:0.00} (cible {1:0.00}).", Humidite, HumiditeCible));
            }
        }

        static void CalculerVecteur()
        {
            float a = _degresLisse * Mathf.Deg2Rad;
            _direction = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
        }

        // Hôte : rotation à chaque nouveau phénomène et dérive lente, bornées autour de la dernière direction journalisée.
        static void SuivreDirection()
        {
            Phenomene p = Meteo.Actuel;
            if (p != _phenomeneVu)
            {
                _phenomeneVu = p;
                if (p != Phenomene.Clair) VentDegres = Normaliser(_degresReference + _rnd.Next(-20, 21));
                _degresReference = VentDegres;
                _prochaineDerive = Time.time + DeriveIntervalle;
                Plugin.Log.LogInfo(string.Format("[Météo] vent : {0}°, force {1:0.00} ({2}{3}).",
                    VentDegres, ForceBase(p, Meteo.Intensite <= 0f ? Meteo.Cible : Meteo.Intensite), p,
                    VentActif ? "" : ", réglage Vent coupé"));
                MeteoNet.Envoyer();   // la direction a pu tourner après l'envoi du changement de phase
                return;
            }
            if (Time.time >= _prochaineDerive)
            {
                _prochaineDerive = Time.time + DeriveIntervalle;
                int d = VentDegres + _rnd.Next(-5, 6);
                int ecart = Mathf.RoundToInt(Mathf.DeltaAngle(_degresReference, d));
                if (ecart > 20) d = _degresReference + 20;
                else if (ecart < -20) d = _degresReference - 20;
                VentDegres = Normaliser(d);
            }
        }

        static int Normaliser(int d) { d %= 360; return d < 0 ? d + 360 : d; }

        // ------------------------------------------------------------------ réseau
        internal static void RemplirMessage(MeteoNetMsg m)
        {
            m.versionSuite = 1;
            m.humidite = Humidite;
            m.humiditeCible = HumiditeCible;
            m.ventForce = VentActif ? VentForce : -1f;
        }

        /// <summary>Invité : bloc « suite » reçu (présent) et direction du bloc brume.</summary>
        internal static void RecevoirEtat(bool presente, float humidite, float cible, float force, short degres, bool brumePresente)
        {
            if (!_initialise) return;
            if (brumePresente) VentDegres = Normaliser(degres);
            if (!presente) return;
            bool premier = !_suiteRecue;
            _suiteRecue = true;
            VentActif = force >= 0f;
            _forceRecue = Mathf.Clamp01(force);
            HumiditeCible = Mathf.Clamp01(cible);
            if (premier || Mathf.Abs(Humidite - humidite) > 0.1f) Humidite = Mathf.Clamp01(humidite);
            if (premier) { _forceLisse = _forceRecue; _degresLisse = VentDegres; CalculerVecteur(); }
            if (!_suiteJournalisee || Plugin.JournalDetaille.Value)
            {
                _suiteJournalisee = true;
                Plugin.Log.LogInfo(string.Format("[Météo] réseau : suite reçue de l'hôte (humidité {0:0.00}, vent {1}°, force {2:0.00}{3}).",
                    humidite, VentDegres, _forceRecue, VentActif ? "" : ", vent coupé chez l'hôte"));
            }
        }
    }

    /// <summary>
    /// Façade publique stable de la Météo pour les autres mods (lecture par réflexion, aucune dépendance) :
    /// propriétés statiques en lecture seule (Type.GetProperty) et DemanderOrage(float). Sur un invité, les valeurs
    /// sont celles reçues de l'hôte. Version 1 (fiche docs/design/meteo-suite.md, 3.4). Ne jamais renommer.
    /// </summary>
    public static class EtatPublic
    {
        public static int Version { get { return 1; } }
        public static bool EnJeu { get { return Meteo.EnJeu; } }
        /// <summary>Clair = 0, Pluie = 1, Orage = 2, Neige = 3, Brouillard = 4.</summary>
        public static int Phenomene { get { return (int)Meteo.Actuel; } }
        public static float Intensite { get { return Meteo.Intensite; } }
        public static bool Orage { get { return Meteo.EnJeu && Meteo.Actuel == CastleStoryRework.Meteo.Phenomene.Orage; } }
        /// <summary>Orage d'intensité 0,6 ou plus : les éclairs tombent.</summary>
        public static bool OrageFort { get { return Orage && Meteo.Intensite >= 0.6f; } }
        /// <summary>Secondes de jeu avant la fin du plateau ou du ciel clair (86400 au plus, temps forcé compris).
        /// Pendant la montée : reste de la montée + durée du plateau sur l'hôte ; chez un invité, qui ne reçoit pas la
        /// durée du plateau, 0 jusqu'au début du plateau. Pendant la descente : 0.</summary>
        public static float SecondesRestantes
        {
            get
            {
                switch (Meteo.PhaseActuelle)
                {
                    case Phase.Montee:
                        if (Meteo.EstInvite) return 0f;
                        if (Meteo.Forcee) return 86400f;
                        float v = Mathf.Max(0.001f, Meteo.Vitesse);
                        return Mathf.Clamp((Meteo.Cible - Meteo.Intensite) / v + Meteo.PlateauDuree, 0f, 86400f);
                    case Phase.Descente:
                        return 0f;
                    default:
                        return Mathf.Clamp(Meteo.FinPhase - Time.time, 0f, 86400f);
                }
            }
        }
        public static float Humidite { get { return MeteoSocle.Humidite; } }
        public static int VentDegres { get { return MeteoSocle.VentDegres; } }
        public static float VentForce { get { return MeteoSocle.VentActif ? MeteoSocle.VentForce : 0f; } }

        /// <summary>
        /// Demande un orage d'au moins <paramref name="minutes"/> minutes (2 à 15). Acceptée seulement sur l'hôte ou en
        /// solo, si la météo, l'orage et le mode de jeu sont autorisés et si AccepterDemandesOrage est actif. Renvoie
        /// vrai si elle est acceptée ; ne lève jamais d'exception.
        /// </summary>
        public static bool DemanderOrage(float minutes)
        {
            try { return Meteo.DemanderOrage(minutes); }
            catch (System.Exception e) { Meteo.Erreur("demande d'orage", e); return false; }
        }
    }
}

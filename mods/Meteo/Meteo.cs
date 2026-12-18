// Machine à états de la météo : Clair, montée, plateau, descente. Horloge en temps de jeu (Time.time) :
// la météo suit la vitesse x2/x4 et s'arrête en pause. L'hôte (ou la partie solo) décide ; un invité suit MeteoNet.
using System;
using Brix.Engine;
using Brix.Engine.Environment;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    public enum Phenomene : byte { Clair, Pluie, Orage, Neige, Brouillard }
    public enum Phase : byte { Clair, Montee, Plateau, Descente }

    internal static class Meteo
    {
        // État courant (lu par le rendu, le son et les effets)
        internal static Phenomene Actuel = Phenomene.Clair;
        internal static Phase PhaseActuelle = Phase.Clair;
        internal static float Intensite;          // 0 à 1, intensité courante
        internal static float Cible;              // intensité visée par la montée
        internal static float Vitesse;            // variation d'intensité par seconde de jeu (montée ou descente)
        internal static float FinPhase;           // Time.time de fin du plateau ou du ciel clair
        internal static int GraineEclairs;
        internal static bool EnJeu;               // niveau prêt et mode compatible
        internal static bool Nuit, NuitPermanente;
        internal static float Heure = 12f;
        internal static bool JourneeFigee;        // cycle jour/nuit arrêté (réglage de la partie)

        static float _plateauDuree;
        internal static float PlateauDuree { get { return _plateauDuree; } }   // durée du plateau à venir (icône)
        internal static bool Forcee { get { return _force; } }                  // forçage F1 ou touche en cours (icône)

        static bool _force;                       // forçage F1 ou touche en cours
        static Phenomene _forceVal;
        static bool _attente;                     // phénomène forcé à lancer après la descente
        static Phenomene _attenteVal;
        static bool _arretRapide;                 // MeteoActive passé à faux : descente en 3 s
        static Journee _journee;
        static bool _refusEditeur;                // niveau refusé parce que l'éditeur de cartes était ouvert
        static float _prochainSondage;
        static BiomeType _biome;
        static string _mode = "";
        static bool _modeInterdit;
        static readonly System.Random _rnd = new System.Random();
        static int _erreurs;              // depuis le chargement du plugin : les 5 premières sont écrites en entier
        static int _erreursNonDites;      // depuis le dernier bilan d'erreurs (fin d'épisode, arrêt, changement de scène)
        static float _prochainEtat;
        static bool _demandeOrage;                // orage demandé par un autre mod, lancé après la descente en cours
        static float _demandeSecondes;

        static readonly Phenomene[] _ordreTouche = { Phenomene.Clair, Phenomene.Pluie, Phenomene.Orage, Phenomene.Neige, Phenomene.Brouillard };

        internal static void Erreur(string ou, Exception e)
        {
            _erreurs++;
            _erreursNonDites++;
            if (_erreurs <= 5) Plugin.Log.LogWarning("[Météo] erreur (" + ou + ") : " + e);
            if (_erreurs == 5)
                Plugin.Log.LogWarning("[Météo] erreurs : limite de 5 atteinte, les suivantes ne sont plus détaillées " +
                    "(leur nombre est écrit à la fin de l'épisode, à l'arrêt et au changement de scène).");
        }

        /// <summary>Nombre d'erreurs survenues depuis le dernier bilan, s'il y en a (rien sinon).</summary>
        static void BilanErreurs(string quand)
        {
            if (_erreursNonDites == 0) return;
            Plugin.Log.LogWarning(string.Format("[Météo] erreurs : {0} depuis le dernier bilan ({1} en tout), {2}.",
                _erreursNonDites, _erreurs, quand));
            _erreursNonDites = 0;
        }

        internal static bool EstInvite { get { return MeteoNet.EstInvite; } }
        internal static BiomeType Biome { get { return _biome; } }
        // Réglage général et mode de jeu : la brume basse suit les mêmes interdits que la météo.
        internal static bool MeteoPermise { get { return Plugin.MeteoActive.Value && ModeActif(); } }

        // ------------------------------------------------------------------ boucle
        internal static void Tick()
        {
            float reel = Time.realtimeSinceStartup;
            if (reel >= _prochainSondage)
            {
                _prochainSondage = reel + 0.5f;
                SonderNiveau();
                if (EnJeu) LireJournee();
            }
            MeteoNet.Tick();   // aussi hors partie : gestionnaire d'annonce de l'hôte (au plus une vérification par seconde)
            if (!EnJeu) return;

            if (Plugin.ToucheMeteoSuivante.Value.IsDown()) Touche();

            float dt = Time.deltaTime;
            if (EstInvite) AvancerInvite(dt);
            else AvancerHote(Time.time, dt);

            MeteoSocle.Tick();
            MeteoRafales.Tick();
            MeteoCiel.Tick();
            MeteoBrume.Tick();
            MeteoEffets.Tick();
            MeteoRendu.Tick();
            MeteoSurfaces.Tick();
            MeteoFlaques.Tick();
            MeteoSon.Tick();
            MeteoDiagnostic.Tick();

        }

        // Niveau prêt = signal LevelReady reçu (vidé à chaque scène) et cycle jour/nuit présent.
        static void SonderNiveau()
        {
            Journee j = Journee.instance;
            bool pret = j != null && GameSignals.Received(GameSignals.LevelReady);
            // sortie de l'éditeur de cartes sur le même niveau : on redémarre
            if (pret && _refusEditeur && ReferenceEquals(j, _journee) && !Journee.PausedByWorldEditor) _journee = null;
            if (pret && !ReferenceEquals(j, _journee))
            {
                if (_journee != null) Arreter("changement de niveau");
                _journee = j;
                Demarrer();
            }
            else if (!pret && _journee != null)
            {
                Arreter("niveau déchargé");
                _journee = null;
            }
        }

        static void LireJournee()
        {
            try
            {
                Journee j = Journee.instance;
                if (j == null) return;
                Heure = j.Heure;
                bool nuit = j.SunOrbit != null && j.SunOrbit.BiasedElevation < 0.5f;
                Nuit = nuit;
                NuitPermanente = nuit && j.IsPaused;
                JourneeFigee = j.IsPaused;
                if (Journee.PausedByWorldEditor && EnJeu) Arreter("éditeur de cartes");
            }
            catch (Exception e) { Erreur("Journee", e); }
        }

        static void Demarrer()
        {
            string id = "";
            try
            {
                var gm = GameParam.Gamemode;
                if (gm != null) id = (gm.shortCodename + "|" + gm.path).ToLowerInvariant();
            }
            catch (Exception e) { Erreur("mode", e); }
            _mode = id;
            try { _biome = GameParam.GetBiomeType(); } catch { _biome = BiomeType.Green; }

            _modeInterdit = id.Length == 0 || id.Contains("world_editor") || id.Contains("worldeditor") || id.Contains("tutorial")
                || id.Contains("creditisland") || id.Contains("nothing");
            bool editeur = false;
            try { editeur = Journee.PausedByWorldEditor; } catch { }
            _refusEditeur = editeur && !_modeInterdit;
            if (_modeInterdit || editeur)
            {
                Plugin.Log.LogInfo("[Météo] niveau prêt : mode « " + id + " », pas de météo dans ce mode.");
                EnJeu = false;
                return;
            }

            EnJeu = true;
            Reinitialiser();
            float delai = Plugin.DelaiInitialMinutes.Value * 60f;
            FinPhase = Time.time + delai;
            LireJournee();
            Plugin.Log.LogInfo(string.Format("[Météo] niveau prêt : biome {0}, mode {1}, météo {2}, premier tirage dans {3:0} s. " +
                "Ligne de chargement : vitesse {4} ; lanternes {5}.",
                _biome, NomMode(), Plugin.MeteoActive.Value && ModeActif() ? "active" : "inactive", delai,
                Plugin.EtatVitesse, Plugin.EtatLanternes));
            MeteoRendu.DiagnosticNiveau();
            MeteoSocle.Demarrer();
            MeteoDiagnostic.Demarrer();
            MeteoNet.Demarrer();
            MeteoBrume.Demarrer();
            MeteoCiel.Demarrer();
            MeteoRafales.Demarrer();
            MeteoSurfaces.Demarrer();
            MeteoFlaques.Demarrer();
            if (Plugin.ForcerMeteo.Value != ForcageMeteo.Auto && !EstInvite) ForcageChange();
        }

        internal static string NomModeJeu { get { return NomMode(); } }

        static string NomMode()
        {
            int i = _mode.IndexOf('|');
            return i > 0 ? _mode.Substring(0, i) : _mode;
        }

        internal static void Arreter(string raison)
        {
            bool etait = EnJeu;
            EnJeu = false;
            _journee = null;   // le prochain sondage redémarre la météo (sortie de l'éditeur, nouveau niveau)
            Reinitialiser();
            MeteoRafales.Arreter();
            MeteoCiel.Arreter();
            MeteoSocle.Arreter();
            MeteoRendu.Restaurer();
            MeteoSurfaces.Arreter();
            MeteoFlaques.Lacher();
            MeteoBrume.Arreter();
            MeteoTraces.Lacher();
            MeteoSon.Couper();
            MeteoEffets.Arreter();
            MeteoBandeau.Effacer();
            MeteoIcone.Arreter();
            if (etait) Plugin.Log.LogInfo("[Météo] arrêt (" + raison + ") : lumière, brouillard, nuages, fumées, vitesses et couleurs du sol rendus au jeu.");
            BilanErreurs("à l'arrêt");
        }

        // Changement de scène : la lumière et le brouillard de l'ancienne scène n'existent plus. On lâche les pilotes
        // sans rien écrire (sinon les valeurs de l'ancienne scène seraient recopiées dans la nouvelle).
        internal static void ChangementScene(string scene)
        {
            bool etait = EnJeu;
            EnJeu = false;
            _journee = null;
            _refusEditeur = false;
            Reinitialiser();
            MeteoRafales.Lacher();
            MeteoCiel.Lacher();
            MeteoSocle.Arreter();
            MeteoRendu.Lacher();
            MeteoSurfaces.Arreter();
            MeteoFlaques.Lacher();
            MeteoSon.Couper();
            MeteoEffets.Arreter();
            MeteoBandeau.Effacer();
            MeteoIcone.Arreter();
            if (etait || Plugin.JournalDetaille.Value)
                Plugin.Log.LogInfo("[Météo] changement de scène (« " + scene + " ») : météo lâchée sans rien écrire.");
            BilanErreurs("au changement de scène");
        }

        static void Reinitialiser()
        {
            _froideDite = null;
            Actuel = Phenomene.Clair; PhaseActuelle = Phase.Clair;
            Intensite = 0f; Cible = 0f; Vitesse = 0f;
            _force = false; _attente = false; _arretRapide = false;
            _demandeOrage = false;
        }

        static bool ModeActif()
        {
            string m = _mode;
            if (m.Contains("sandbox")) return Plugin.ModeBacASable.Value;
            if (m.Contains("conquest")) return Plugin.ModeConquete.Value;
            if (m.Contains("invasion")) return Plugin.ModeInvasion.Value;
            return Plugin.ModeAutres.Value;
        }

        // ------------------------------------------------------------------ hôte
        static void AvancerHote(float now, float dt)
        {
            bool actif = Plugin.MeteoActive.Value && ModeActif();
            if (actif && _froideDite == null)
            {
                string r = RaisonFroide();   // chaînes constantes : aucune allocation
                if (r != null && Autorise(Phenomene.Neige))
                {
                    _froideDite = r;
                    Plugin.Log.LogInfo("[Météo] carte froide : pluie → neige (raison : " + r + ").");
                }
            }
            if (!actif)
            {
                if (PhaseActuelle != Phase.Clair && !_arretRapide)
                {
                    _arretRapide = true;
                    _force = false; _attente = false;
                    Vitesse = Mathf.Max(Intensite, 0.01f) / 3f;
                    ChangerPhase(Phase.Descente, "météo désactivée, descente en 3 s");
                }
            }
            else _arretRapide = false;

            switch (PhaseActuelle)
            {
                case Phase.Clair:
                    if (actif && !_force && now >= FinPhase) Tirer(now);
                    break;
                case Phase.Montee:
                    Intensite = Mathf.MoveTowards(Intensite, Cible, Vitesse * dt);
                    if (Intensite == Cible)
                    {
                        FinPhase = _force ? float.MaxValue : now + _plateauDuree;
                        ChangerPhase(Phase.Plateau, null);
                    }
                    break;
                case Phase.Plateau:
                    if (_force) break;
                    // brume du matin : se dissipe avant 10 h
                    bool brumeLevee = Actuel == Phenomene.Brouillard && Heure >= 9.6f && Heure < 12f;
                    if (now >= FinPhase || brumeLevee) FinPlateau(now);
                    break;
                case Phase.Descente:
                    Intensite = Mathf.MoveTowards(Intensite, 0f, Vitesse * dt);
                    if (Intensite <= 0f) FinEpisode(now);
                    break;
            }

            if (Time.realtimeSinceStartup >= _prochainEtat) { _prochainEtat = Time.realtimeSinceStartup + 30f; MeteoNet.Envoyer(); }
        }

        static void Tirer(float now)
        {
            Phenomene p = TirerPhenomene();
            if (p == Phenomene.Clair)
            {
                FinPhase = now + IntervalleClair();
                return;
            }
            float cible = Mathf.Lerp(0.6f, 1f, (float)_rnd.NextDouble()) * Plugin.IntensiteMax.Value;
            float plateau = Mathf.Lerp(0.5f, 1.5f, (float)_rnd.NextDouble()) * Plugin.DureeMoyenneMinutes.Value * 60f;
            Phenomene tire = p;
            p = Refroidir(p);
            DebutEpisode(p, cible, Plugin.TransitionSecondes.Value, plateau);
            Plugin.Log.LogInfo(string.Format("[Météo] épisode : {0}{4}, intensité {1:0.00}, plateau {2:0} s (heure du jeu {3:0.0}).",
                p, cible, plateau, Heure, tire != p ? (tire == Phenomene.Orage ? " forte (orage converti, carte froide)" : " (pluie convertie, carte froide)") : ""));
        }

        // ------------------------------------------------------------------ carte froide
        // Précipitations « froides » si le biome est l'hiver, ou si la sonde des traces de pas (MeteoTraces) a vu un sol
        // enneigé dans ce niveau. Décidé chez l'hôte, au tirage seulement : le phénomène choisi est diffusé comme le reste.
        static string _froideDite;   // raison déjà écrite dans le journal pour ce niveau (null = pas encore)

        static string RaisonFroide()
        {
            if (!Plugin.PluieDevientNeigeSurNeige.Value) return null;
            if (_biome == BiomeType.Winter) return "biome";
            if (MeteoTraces.SolEnneigeVu) return "sol enneigé";
            return null;
        }

        // carte froide effective : seulement si la neige est autorisée (sinon pluie et orage restent possibles)
        static bool CarteFroide { get { return RaisonFroide() != null && Autorise(Phenomene.Neige); } }

        /// <summary>Pluie → neige, orage → neige (même intensité) sur carte froide, si la neige est autorisée.</summary>
        static Phenomene Refroidir(Phenomene p)
        {
            if ((p == Phenomene.Pluie || p == Phenomene.Orage) && CarteFroide) return Phenomene.Neige;
            return p;
        }

        static float IntervalleClair()
        {
            return Mathf.Lerp(8f, 20f, (float)_rnd.NextDouble()) * 60f / Mathf.Max(0.25f, Plugin.Frequence.Value);
        }

        static float Poids(Phenomene p)
        {
            float w;
            if (!Plugin.SelonBiome.Value)
                w = p == Phenomene.Pluie ? 35 : p == Phenomene.Orage ? 15 : p == Phenomene.Neige ? 20 : 30;
            else if (_biome == BiomeType.Winter || CarteFroide)   // sol enneigé vu : chances de l'hiver, même en biome vert
                w = p == Phenomene.Pluie ? 5 : p == Phenomene.Orage ? 0 : p == Phenomene.Neige ? 65 : 30;
            else if (_biome == BiomeType.Desert)
                w = p == Phenomene.Pluie ? 15 : p == Phenomene.Orage ? 25 : 0;
            else
                w = p == Phenomene.Pluie ? 45 : p == Phenomene.Orage ? 15 : p == Phenomene.Neige ? 0 : 40;
            if (!Autorise(p)) return 0f;
            float h = Heure;
            if (p == Phenomene.Brouillard)
            {
                if (h >= 4f && h < 9f) w *= 3f;
                else if (h >= 12f && h < 17f) w *= 0.3f;
            }
            else if (p == Phenomene.Orage && (h >= 17.5f || h < 5.6f)) w *= 1.5f;
            return w;
        }

        static bool Autorise(Phenomene p)
        {
            switch (p)
            {
                case Phenomene.Pluie: return Plugin.Pluie.Value;
                case Phenomene.Orage: return Plugin.Orage.Value;
                case Phenomene.Neige: return Plugin.Neige.Value;
                case Phenomene.Brouillard: return Plugin.Brouillard.Value;
            }
            return true;
        }

        static Phenomene TirerPhenomene()
        {
            float wP = Poids(Phenomene.Pluie), wO = Poids(Phenomene.Orage), wN = Poids(Phenomene.Neige), wB = Poids(Phenomene.Brouillard);
            float total = wP + wO + wN + wB;
            if (total <= 0f) return Phenomene.Clair;
            float r = (float)_rnd.NextDouble() * total;
            if ((r -= wP) < 0f) return Phenomene.Pluie;
            if ((r -= wO) < 0f) return Phenomene.Orage;
            if ((r -= wN) < 0f) return Phenomene.Neige;
            return Phenomene.Brouillard;
        }

        static void DebutEpisode(Phenomene p, float cible, float transition, float plateau)
        {
            Actuel = p;
            Cible = Mathf.Clamp01(cible);
            Vitesse = Mathf.Max(0.001f, Mathf.Abs(Cible - Intensite)) / Mathf.Max(0.5f, transition);
            _plateauDuree = plateau;
            GraineEclairs = _rnd.Next();
            ChangerPhase(Phase.Montee, null);
            MeteoBandeau.Debut(p);
        }

        static void FinPlateau(float now)
        {
            // pluie et orage peuvent se suivre sans ciel clair (pas sur carte froide : la pluie en cours descend, et
            // l'épisode suivant sera tiré en neige)
            if (Actuel == Phenomene.Pluie && Autorise(Phenomene.Orage) && !CarteFroide)
            {
                float wP = Poids(Phenomene.Pluie), wO = Poids(Phenomene.Orage);
                if (wO > 0f && _rnd.NextDouble() < 0.5 * wO / (wO + wP))
                {
                    float cible = Mathf.Lerp(0.7f, 1f, (float)_rnd.NextDouble()) * Plugin.IntensiteMax.Value;
                    float plateau = Mathf.Lerp(0.5f, 1f, (float)_rnd.NextDouble()) * Plugin.DureeMoyenneMinutes.Value * 60f;
                    Plugin.Log.LogInfo(string.Format("[Météo] épisode : Orage (après la pluie), intensité {0:0.00}, plateau {1:0} s (heure du jeu {2:0.0}).",
                        cible, plateau, Heure));
                    DebutEpisode(Phenomene.Orage, cible, Plugin.TransitionSecondes.Value * 0.5f, plateau);
                    return;
                }
            }
            if (Actuel == Phenomene.Orage && Autorise(Phenomene.Pluie))
            {
                Actuel = Phenomene.Pluie;   // l'orage se calme en pluie qui s'éloigne
            }
            Vitesse = Mathf.Max(0.01f, Intensite) / Mathf.Max(1f, Plugin.TransitionSecondes.Value);
            ChangerPhase(Phase.Descente, null);
        }

        static void FinEpisode(float now)
        {
            Phenomene ancien = Actuel;
            Intensite = 0f;
            Actuel = Phenomene.Clair;
            if (_demandeOrage && !_force && !_attente && !_arretRapide)
            {
                _demandeOrage = false;
                LancerOrageDemande(_demandeSecondes, "après la descente");
                return;
            }
            _demandeOrage = false;
            if (_attente)
            {
                _attente = false;
                Plugin.Log.LogInfo("[Météo] phase : descente → Clair → " + _attenteVal + " (forçage).");
                DebutEpisode(_attenteVal, Plugin.IntensiteMax.Value, 5f, float.MaxValue);
                return;
            }
            FinPhase = _force || _arretRapide ? float.MaxValue : now + IntervalleClair();
            PhaseActuelle = Phase.Clair;
            if (_force || _arretRapide) Plugin.Log.LogInfo("[Météo] phase : descente → Clair.");
            else Plugin.Log.LogInfo(string.Format("[Météo] phase : descente → Clair (prochain épisode dans {0:0} s).", FinPhase - now));
            if (_arretRapide) FinPhase = now + IntervalleClair();
            if (ancien != Phenomene.Clair) MeteoBandeau.Fin();
            BilanErreurs("à la fin de l'épisode");
            MeteoNet.Envoyer();
        }

        static void ChangerPhase(Phase p, string detail)
        {
            Phase ancienne = PhaseActuelle;
            PhaseActuelle = p;
            Plugin.Log.LogInfo("[Météo] phase : " + Nom(ancienne) + " → " + Nom(p) + " (" + Actuel + ")" + (detail != null ? " : " + detail : "") + ".");
            if (p == Phase.Plateau) MeteoEffets.JournaliserVitesse();
            MeteoNet.Envoyer();
        }

        internal static string Nom(Phase p)
        {
            switch (p)
            {
                case Phase.Montee: return "montée";
                case Phase.Plateau: return "plateau";
                case Phase.Descente: return "descente";
            }
            return "Clair";
        }

        // ------------------------------------------------------------------ forçage
        internal static void ForcageChange()
        {
            if (!EnJeu) return;
            if (EstInvite) { MeteoBandeau.HoteSeulement(); return; }
            ForcageMeteo f = Plugin.ForcerMeteo.Value;
            if (f == ForcageMeteo.Auto)
            {
                if (!_force && !_attente) return;
                RetourAuto(Plugin.TransitionSecondes.Value, "F1");
                return;
            }
            Forcer((Phenomene)((int)f - 1), "F1");
        }

        internal static void ActiveChange()
        {
            if (!EnJeu || EstInvite) return;
            if (Plugin.MeteoActive.Value)
            {
                Plugin.Log.LogInfo("[Météo] réactivée.");
                if (PhaseActuelle == Phase.Clair) FinPhase = Time.time + IntervalleClair();
                if (Plugin.ForcerMeteo.Value != ForcageMeteo.Auto) ForcageChange();
            }
        }

        static void Touche()
        {
            if (EstInvite) { MeteoBandeau.HoteSeulement(); return; }
            if (!Plugin.MeteoActive.Value) return;
            Phenomene courant = _attente ? _attenteVal : _force ? _forceVal : Actuel;
            int i = Array.IndexOf(_ordreTouche, courant);
            Phenomene suivant = _ordreTouche[(i + 1) % _ordreTouche.Length];
            if (suivant == Phenomene.Clair) RetourAuto(5f, "touche");
            else Forcer(suivant, "touche");
        }

        static void RetourAuto(float transition, string source)
        {
            _force = false; _attente = false;
            Plugin.Log.LogInfo("[Météo] forcée : Clair (" + source + "), retour à la météo automatique.");
            MeteoBandeau.Forcee(Phenomene.Clair);
            if (PhaseActuelle != Phase.Clair)
            {
                Vitesse = Mathf.Max(0.01f, Intensite) / Mathf.Max(0.5f, transition);
                ChangerPhase(Phase.Descente, null);
            }
            else FinPhase = Time.time + IntervalleClair();
        }

        static void Forcer(Phenomene p, string source)
        {
            if (!Plugin.MeteoActive.Value) return;
            Plugin.Log.LogInfo("[Météo] forcée : " + p + " (" + source + ").");
            MeteoBandeau.Forcee(p);
            _force = true; _forceVal = p; _attente = false;
            float max = Plugin.IntensiteMax.Value;
            if (p == Phenomene.Clair)
            {
                if (PhaseActuelle != Phase.Clair)
                {
                    Vitesse = Mathf.Max(0.01f, Intensite) / 5f;
                    ChangerPhase(Phase.Descente, null);
                }
                FinPhase = float.MaxValue;
                return;
            }
            bool enCours = PhaseActuelle != Phase.Clair && Intensite > 0f;
            bool pluieOrage = (Actuel == Phenomene.Pluie && p == Phenomene.Orage) || (Actuel == Phenomene.Orage && p == Phenomene.Pluie);
            if (!enCours || Actuel == p || pluieOrage)
            {
                bool nouveau = Actuel != p;
                Actuel = p;
                Cible = max;
                Vitesse = Mathf.Max(0.01f, Mathf.Abs(Cible - Intensite)) / 5f;
                _plateauDuree = float.MaxValue;
                if (nouveau) { GraineEclairs = _rnd.Next(); MeteoBandeau.Debut(p); }
                ChangerPhase(Phase.Montee, null);
                return;
            }
            // autre phénomène en cours : on passe par le ciel clair (descente de 5 s)
            _attente = true; _attenteVal = p;
            Vitesse = Mathf.Max(0.01f, Intensite) / 5f;
            ChangerPhase(Phase.Descente, null);
        }

        // ------------------------------------------------------------------ demande d'orage (EtatPublic)
        // Hôte ou solo seulement. L'orage arrive par la transition normale et dure au moins la durée demandée (2 à 15 min) ;
        // une demande pendant un orage le prolonge ; pendant la neige ou le brouillard, descente de 5 s puis orage.
        static string _dernierRefus;             // raison du dernier refus journalisé (chaînes littérales : comparaison par référence)
        static float _prochainJournalRefus;

        internal static bool DemanderOrage(float minutes)
        {
            float m = Mathf.Clamp(float.IsNaN(minutes) ? 2f : minutes, 2f, 15f);
            string refus = null;
            if (!EnJeu) refus = "pas de partie en cours ou mode sans météo";
            else if (EstInvite) refus = "invité : seul l'hôte décide de la météo";
            else if (!Plugin.MeteoActive.Value) refus = "météo désactivée";
            else if (!ModeActif()) refus = "météo coupée dans ce mode de jeu";
            else if (!Plugin.Orage.Value) refus = "orage désactivé";
            else if (!Plugin.AccepterDemandesOrage.Value) refus = "réglage AccepterDemandesOrage désactivé";
            else if (_force || _attente) refus = "météo forcée (F1 ou touche)";
            if (refus != null)
            {
                // journal seulement quand la raison change, ou au plus une fois par minute (un mod peut redemander souvent)
                float t = Time.realtimeSinceStartup;
                if (!ReferenceEquals(refus, _dernierRefus) || t >= _prochainJournalRefus)
                {
                    _dernierRefus = refus; _prochainJournalRefus = t + 60f;
                    Plugin.Log.LogInfo(string.Format("[Météo] orage demandé par un autre mod : {0:0.#} min, refusé ({1}).", m, refus));
                }
                return false;
            }
            _dernierRefus = null;

            float now = Time.time, duree = m * 60f;
            string comment;
            if (Actuel == Phenomene.Orage && (PhaseActuelle == Phase.Montee || PhaseActuelle == Phase.Plateau))
            {
                if (PhaseActuelle == Phase.Montee) _plateauDuree = Mathf.Max(_plateauDuree, duree);
                else FinPhase = Mathf.Max(FinPhase, now + duree);
                comment = "orage en cours prolongé";
            }
            else if (PhaseActuelle == Phase.Clair || Actuel == Phenomene.Pluie || Actuel == Phenomene.Orage)
            {
                LancerOrageDemande(duree, PhaseActuelle == Phase.Clair ? "ciel clair" : "après la pluie");
                comment = "orage lancé";
            }
            else
            {
                _demandeOrage = true; _demandeSecondes = duree;
                if (PhaseActuelle != Phase.Descente)
                {
                    Vitesse = Mathf.Max(0.01f, Intensite) / 5f;
                    ChangerPhase(Phase.Descente, "orage demandé par un autre mod");
                }
                comment = "orage après la descente de " + Actuel;
            }
            Plugin.Log.LogInfo(string.Format("[Météo] orage demandé par un autre mod : {0:0.#} min, accepté ({1}).", m, comment));
            return true;
        }

        static void LancerOrageDemande(float duree, string contexte)
        {
            float cible = Mathf.Lerp(0.7f, 1f, (float)_rnd.NextDouble()) * Plugin.IntensiteMax.Value;
            float transition = PhaseActuelle == Phase.Clair || Intensite <= 0f ? Plugin.TransitionSecondes.Value : Plugin.TransitionSecondes.Value * 0.5f;
            Plugin.Log.LogInfo(string.Format("[Météo] épisode : Orage (demandé par un autre mod, {0}), intensité {1:0.00}, plateau {2:0} s (heure du jeu {3:0.0}).",
                contexte, cible, duree, Heure));
            DebutEpisode(Phenomene.Orage, cible, transition, duree);
        }

        // ------------------------------------------------------------------ invité
        static void AvancerInvite(float dt)
        {
            // l'invité ne tire rien : il suit le dernier état reçu, en interpolant les transitions
            float cible = PhaseActuelle == Phase.Montee || PhaseActuelle == Phase.Plateau ? Cible : 0f;
            if (!Plugin.MeteoActive.Value) cible = 0f;   // affichage coupé localement
            float v = Plugin.MeteoActive.Value ? Vitesse : 1f / 3f;
            Intensite = Mathf.MoveTowards(Intensite, cible, Mathf.Max(0.001f, v) * dt);
            if (PhaseActuelle == Phase.Montee && Intensite == Cible) PhaseActuelle = Phase.Plateau;
        }

        internal static void RecevoirEtat(Phenomene p, Phase ph, float intensite, float cible, float vitesse, float restant, int graine)
        {
            Phenomene ancien = Actuel;
            bool premier = !MeteoNet.EtatRecu;
            Actuel = p; PhaseActuelle = ph; Cible = cible; Vitesse = vitesse; GraineEclairs = graine;
            FinPhase = Time.time + restant;
            // grand écart (arrivée en cours de partie) : on se recale directement
            if (premier || Mathf.Abs(Intensite - intensite) > 0.25f) Intensite = intensite;
            if (p != ancien && p != Phenomene.Clair && ph == Phase.Montee) MeteoBandeau.Debut(p);
            else if (p == Phenomene.Clair && ancien != Phenomene.Clair) MeteoBandeau.Fin();
        }
    }
}

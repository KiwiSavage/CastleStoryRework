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

        static float _plateauDuree;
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
        static int _erreurs;
        static float _prochainEtat;

        static readonly Phenomene[] _ordreTouche = { Phenomene.Clair, Phenomene.Pluie, Phenomene.Orage, Phenomene.Neige, Phenomene.Brouillard };

        internal static void Erreur(string ou, Exception e)
        {
            if (_erreurs++ < 5) Plugin.Log.LogWarning("[Météo] erreur (" + ou + ") : " + e);
        }

        internal static bool EstInvite { get { return MeteoNet.EstInvite; } }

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

            MeteoEffets.Tick();
            MeteoRendu.Tick();
            MeteoSon.Tick();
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
            MeteoNet.Demarrer();
            if (Plugin.ForcerMeteo.Value != ForcageMeteo.Auto && !EstInvite) ForcageChange();
        }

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
            MeteoRendu.Restaurer();
            MeteoSon.Couper();
            MeteoEffets.Arreter();
            MeteoBandeau.Effacer();
            if (etait) Plugin.Log.LogInfo("[Météo] arrêt (" + raison + ") : lumière, brouillard et vitesses rendus au jeu.");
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
            MeteoRendu.Lacher();
            MeteoSon.Couper();
            MeteoEffets.Arreter();
            MeteoBandeau.Effacer();
            if (etait || Plugin.JournalDetaille.Value)
                Plugin.Log.LogInfo("[Météo] changement de scène (« " + scene + " ») : météo lâchée sans rien écrire.");
        }

        static void Reinitialiser()
        {
            Actuel = Phenomene.Clair; PhaseActuelle = Phase.Clair;
            Intensite = 0f; Cible = 0f; Vitesse = 0f;
            _force = false; _attente = false; _arretRapide = false;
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
            DebutEpisode(p, cible, Plugin.TransitionSecondes.Value, plateau);
            Plugin.Log.LogInfo(string.Format("[Météo] épisode : {0}, intensité {1:0.00}, plateau {2:0} s (heure du jeu {3:0.0}).",
                p, cible, plateau, Heure));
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
            else if (_biome == BiomeType.Winter)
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
            // pluie et orage peuvent se suivre sans ciel clair
            if (Actuel == Phenomene.Pluie && Autorise(Phenomene.Orage))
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

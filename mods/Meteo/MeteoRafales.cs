// Rafales et fumées (lot B de docs/design/meteo-suite.md, 3.3). Purement local : chaque joueur tire ses rafales.
// - Rafales : pendant un orage (intensité > 0,3) ou une pluie forte (> 0,7), un surcroît de force de + 0,3 à + 0,6
//   pendant 2 à 6 s, toutes les 10 à 40 s (temps de jeu). Le surcroît s'ajoute à MeteoSocle.ForceRendu : la pluie se
//   couche davantage, la neige et la brume dérivent plus vite, les nuages défilent plus vite. À chaque rafale : une
//   seule émission de feuilles (biome vert) ou de poussière (désert, hiver) près du point visé, 30 particules au plus
//   (15 en qualité basse), et un souffle généré par MeteoSon. Le paramètre Wwise du jeu n'est pas écrit.
// - Fumées : une WindZone directionnelle « CsrMeteoVent » sous « CsrMeteo », orientée dans le vent commun. Les
//   systèmes de particules du jeu dont le nom contient « Smoke » (64 au plus, recherche toutes les 10 s) ont leur module
//   « forces externes » activé ; état d'origine gardé et remis à l'arrêt, quand le réglage est coupé ou sans vent.
//   On ne touche qu'aux instances actives de la scène, jamais aux modèles du jeu.
// Aucune allocation par image : EmitParams réutilisé, tableaux fixes ; FindObjectsOfType seulement toutes les 10 s.
using System;
using Brix.Engine.Environment;
using Brix.External.Factories;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    internal static class MeteoRafales
    {
        const int FumeesMax = 64;
        const float IntervalleFumees = 10f;

        static readonly System.Random _rnd = new System.Random(System.Environment.TickCount);

        // ------------------------------------------------------------------ rafale en cours
        static float _prochaine = -1f, _debut = -1f, _duree, _ampl;
        static float _rafale;
        static bool _journalRafale;

        /// <summary>Surcroît de force de la rafale en cours (0 hors rafale).</summary>
        internal static float Rafale { get { return _rafale; } }

        // ------------------------------------------------------------------ feuilles, poussière
        static ParticleSystem _feuilles, _poussiere;
        static bool _feuillesEssayees, _poussiereEssayee;
        static ParticleSystem.EmitParams _ep;

        // ------------------------------------------------------------------ vent des fumées
        static WindZone _zone;
        static readonly ParticleSystem[] _fumees = new ParticleSystem[FumeesMax];
        static readonly bool[] _fumeeActiveOrig = new bool[FumeesMax];
        static readonly float[] _fumeeMultOrig = new float[FumeesMax];
        static int _nbFumees;
        static bool _fumeesCouchees;
        static float _prochaineRechercheFumees;
        static bool _journalFumees;
        static float _prochainVent;

        internal static void Demarrer()
        {
            _prochaine = -1f; _debut = -1f; _rafale = 0f;
            _journalRafale = false; _journalFumees = false;
            _prochaineRechercheFumees = 0f; _prochainVent = 0f;
        }

        static bool Conditions()
        {
            // ForceVentMax = 0 (air calme) : pas de rafale non plus.
            if (!Plugin.Rafales.Value || !MeteoSocle.VentVisible || MeteoSocle.VentForce <= 0.01f) return false;
            float i = Meteo.Intensite;
            return (Meteo.Actuel == Phenomene.Orage && i > 0.3f) || (Meteo.Actuel == Phenomene.Pluie && i > 0.7f);
        }

        // Appelé depuis Meteo.Tick (en partie seulement), juste après MeteoSocle.Tick et avant MeteoCiel.Tick : le surcroît
        // est lu par MeteoSocle.ForceRendu, donc par le rendu de cette image (LateUpdate) et par les nuages.
        internal static void Tick()
        {
            AvancerRafale();
            float reel = Time.realtimeSinceStartup;
            if (reel >= _prochainVent)
            {
                _prochainVent = reel + 0.25f;
                PiloterFumees(reel);
            }
        }

        static void AvancerRafale()
        {
            float t = Time.time;
            if (_debut >= 0f)
            {
                float u = (t - _debut) / _duree;
                if (u >= 1f || !Plugin.Rafales.Value || !MeteoSocle.VentVisible) { _debut = -1f; _rafale = 0f; }
                else _rafale = _ampl * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u));
                return;
            }
            _rafale = 0f;
            if (!Conditions()) { _prochaine = -1f; return; }
            if (_prochaine < 0f) { _prochaine = t + Tirer(10f, 40f); return; }
            if (t < _prochaine) return;
            // nouvelle rafale
            _ampl = Tirer(0.3f, 0.6f);
            _duree = Tirer(2f, 6f);
            _debut = t;
            _prochaine = t + _duree + Tirer(10f, 40f);
            float pitch = Mathf.Clamp(MeteoSon.DureeSouffle / _duree, 0.85f, 1.6f);
            bool souffle = MeteoSon.Souffle(pitch, _ampl);
            string particules = Emettre();
            if (!_journalRafale || Plugin.JournalDetaille.Value)
            {
                _journalRafale = true;
                Plugin.Log.LogInfo(string.Format("[Météo] rafale : + {0:0.00} pendant {1:0.0} s, particules {2}, souffle {3}.",
                    _ampl, _duree, particules, souffle ? "joué" : "muet"));
            }
        }

        static float Tirer(float a, float b) { return a + (b - a) * (float)_rnd.NextDouble(); }

        // Une émission par rafale, autour du point visé, poussée dans le sens du vent.
        static string Emettre()
        {
            bool vert = Meteo.Biome == BiomeType.Green;
            ParticleSystem ps = vert ? Feuilles() : Poussiere();
            if (ps == null) return vert ? "absentes (feuilles Leaves introuvables)" : "absentes (poussière Dust introuvable)";
            try
            {
                Vector3 dir = MeteoSocle.Direction;
                Vector3 centre = MeteoRendu.Point - dir * 8f;
                float vitesse = 4f + 6f * _ampl;
                int nb = MeteoRendu.QualiteBasse ? 15 : 30;
                for (int n = 0; n < nb; n++)
                {
                    float ax = Tirer(-10f, 10f), az = Tirer(-10f, 10f);
                    _ep.position = centre + new Vector3(ax, Tirer(0.3f, vert ? 4f : 1.5f), az);
                    _ep.velocity = dir * (vitesse * Tirer(0.7f, 1.3f)) + Vector3.up * Tirer(0.2f, vert ? 1.5f : 0.6f);
                    ps.Emit(_ep, 1);
                }
                return vert ? "feuilles (" + nb + ")" : "poussière (" + nb + ")";
            }
            catch (Exception e) { Meteo.Erreur("particules de rafale", e); return "erreur"; }
        }

        static ParticleSystem Feuilles()
        {
            if (_feuilles == null && !_feuillesEssayees) { _feuillesEssayees = true; _feuilles = Cloner(EffetsParticules.Leaves, "CsrMeteoRafaleFeuilles"); }
            return _feuilles;
        }

        static ParticleSystem Poussiere()
        {
            if (_poussiere == null && !_poussiereEssayee) { _poussiereEssayee = true; _poussiere = Cloner(EffetsParticules.Dust, "CsrMeteoRafalePoussiere"); }
            return _poussiere;
        }

        // Copie du modèle sous un parent inactif (aucun Awake des scripts du jeu), scripts retirés, puis un seul système
        // gardé : en espace monde, sans émission propre, piloté par Emit.
        static ParticleSystem Cloner(Factory.AssetKey cle, string nom)
        {
            GameObject attente = null;
            try
            {
                if (cle == null || !Factory.Exist(cle)) return null;
                GameObject modele = Factory.Peek(cle);
                if (modele == null) return null;
                attente = new GameObject("CsrMeteoAttente");
                attente.SetActive(false);
                attente.transform.SetParent(MeteoRendu.Racine.transform, false);
                GameObject copie = (GameObject)UnityEngine.Object.Instantiate(modele, attente.transform);
                copie.name = nom;
                MonoBehaviour[] scripts = copie.GetComponentsInChildren<MonoBehaviour>(true);
                for (int n = 0; n < scripts.Length; n++) if (scripts[n] != null) UnityEngine.Object.DestroyImmediate(scripts[n]);
                ParticleSystem[] tous = copie.GetComponentsInChildren<ParticleSystem>(true);
                ParticleSystem ps = tous.Length > 0 ? tous[0] : null;
                for (int n = 1; n < tous.Length; n++) if (tous[n] != null && tous[n].gameObject != ps.gameObject) tous[n].gameObject.SetActive(false);
                if (ps == null) { UnityEngine.Object.Destroy(copie); return null; }
                var main = ps.main;
                main.loop = true;      // système toujours en lecture, émission coupée : seules nos émissions comptent
                main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                if (main.maxParticles < 60) main.maxParticles = 60;
                var em = ps.emission;
                em.enabled = false;
                copie.transform.SetParent(MeteoRendu.Racine.transform, false);
                copie.transform.localPosition = Vector3.zero;
                copie.SetActive(true);
                ps.Play();
                return ps;
            }
            catch (Exception e) { Meteo.Erreur("copie " + nom, e); return null; }
            finally { if (attente != null) UnityEngine.Object.Destroy(attente); }
        }

        // ------------------------------------------------------------------ fumées
        static void PiloterFumees(float reel)
        {
            bool actif = Plugin.FumeesDansLeVent.Value && MeteoSocle.VentVisible;
            if (!actif) { RendreFumees(); ReglerZone(0f); return; }

            float force = Meteo.Actuel == Phenomene.Clair ? 0f
                : 3f * MeteoSocle.ForceRendu * Mathf.Clamp01(Meteo.Intensite / 0.3f);
            if (reel >= _prochaineRechercheFumees)
            {
                _prochaineRechercheFumees = reel + IntervalleFumees;
                Compacter();                              // fumées détruites retirées, sans recherche
                if (force > 0.01f) ChercherFumees();      // recherche seulement quand le vent les couche
            }
            if (force <= 0.01f) { RendreFumees(); ReglerZone(0f); return; }
            if (!_fumeesCouchees) CoucherFumees();
            ReglerZone(force);
        }

        static void ReglerZone(float force)
        {
            if (force <= 0.01f)
            {
                if (_zone != null && _zone.windMain != 0f) { _zone.windMain = 0f; _zone.windTurbulence = 0f; _zone.windPulseMagnitude = 0f; }
                return;
            }
            if (_zone == null)
            {
                try
                {
                    var go = new GameObject("CsrMeteoVent");
                    go.transform.SetParent(MeteoRendu.Racine.transform, false);
                    _zone = go.AddComponent<WindZone>();
                    _zone.mode = WindZoneMode.Directional;
                }
                catch (Exception e) { Meteo.Erreur("zone de vent", e); return; }
            }
            Vector3 d = MeteoSocle.Direction;
            if (d.sqrMagnitude > 1e-4f) _zone.transform.rotation = Quaternion.LookRotation(d);
            _zone.windMain = force;
            _zone.windTurbulence = 0.3f * force;
            _zone.windPulseMagnitude = 0.5f;
            _zone.windPulseFrequency = 0.15f;
        }

        // Toutes les 10 s : on garde les fumées encore présentes et on ajoute les nouvelles (64 au plus).
        static void Compacter()
        {
            int garde = 0;
            for (int n = 0; n < _nbFumees; n++)
            {
                if (_fumees[n] == null) continue;
                _fumees[garde] = _fumees[n]; _fumeeActiveOrig[garde] = _fumeeActiveOrig[n]; _fumeeMultOrig[garde] = _fumeeMultOrig[n];
                garde++;
            }
            for (int n = garde; n < _nbFumees; n++) _fumees[n] = null;
            _nbFumees = garde;
        }

        static void ChercherFumees()
        {
            int nouvelles = 0;
            try
            {
                ParticleSystem[] tous = UnityEngine.Object.FindObjectsOfType<ParticleSystem>();
                Transform racine = MeteoRendu.Racine.transform;
                for (int n = 0; n < tous.Length && _nbFumees < FumeesMax; n++)
                {
                    ParticleSystem ps = tous[n];
                    if (ps == null || ps.name.IndexOf("Smoke", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (ps.transform.IsChildOf(racine) || Suivie(ps)) continue;
                    var ef = ps.externalForces;
                    _fumees[_nbFumees] = ps;
                    _fumeeActiveOrig[_nbFumees] = ef.enabled;
                    _fumeeMultOrig[_nbFumees] = ef.multiplier;
                    if (_fumeesCouchees) Coucher(ps);
                    _nbFumees++;
                    nouvelles++;
                }
            }
            catch (Exception e) { Meteo.Erreur("recherche des fumées", e); }
            if (nouvelles > 0 && (!_journalFumees || Plugin.JournalDetaille.Value))
            {
                _journalFumees = true;
                Plugin.Log.LogInfo("[Météo] fumées : " + _nbFumees + " système(s) « Smoke » suivi(s) (" + nouvelles +
                    " nouveau(x)), couchés dans le vent par la zone CsrMeteoVent.");
            }
        }

        static bool Suivie(ParticleSystem ps)
        {
            for (int n = 0; n < _nbFumees; n++) if (ReferenceEquals(_fumees[n], ps)) return true;
            return false;
        }

        static void Coucher(ParticleSystem ps)
        {
            var ef = ps.externalForces;
            ef.enabled = true;
            if (ef.multiplier <= 0f) ef.multiplier = 1f;
        }

        static void CoucherFumees()
        {
            _fumeesCouchees = true;
            for (int n = 0; n < _nbFumees; n++)
            {
                if (_fumees[n] == null) continue;
                try { Coucher(_fumees[n]); } catch (Exception e) { Meteo.Erreur("fumée", e); }
            }
        }

        static void RendreFumees()
        {
            if (!_fumeesCouchees) return;
            _fumeesCouchees = false;
            for (int n = 0; n < _nbFumees; n++)
            {
                ParticleSystem ps = _fumees[n];
                if (ps == null) continue;
                try
                {
                    var ef = ps.externalForces;
                    ef.enabled = _fumeeActiveOrig[n];
                    ef.multiplier = _fumeeMultOrig[n];
                }
                catch (Exception e) { Meteo.Erreur("fumée rendue", e); }
            }
        }

        static void OublierFumees()
        {
            for (int n = 0; n < _nbFumees; n++) _fumees[n] = null;
            _nbFumees = 0;
            _fumeesCouchees = false;
        }

        // ------------------------------------------------------------------ arrêts
        static void Calmer()
        {
            _debut = -1f; _prochaine = -1f; _rafale = 0f;
            if (_feuilles != null) _feuilles.Clear();
            if (_poussiere != null) _poussiere.Clear();
            ReglerZone(0f);
        }

        // Arrêt : fumées rendues au jeu, rafale et particules effacées.
        internal static void Arreter()
        {
            Calmer();
            RendreFumees();
            OublierFumees();
        }

        // Changement de scène : fumées encore présentes rendues, puis oubliées.
        internal static void Lacher()
        {
            Calmer();
            RendreFumees();   // celles qui existent encore (DontDestroyOnLoad) retrouvent leur état ; les autres sont nulles
            OublierFumees();
        }
    }
}

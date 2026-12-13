// Rendu de la météo : particules autour du point visé, assombrissement relatif à la lumière du jeu, brouillard, éclairs.
// Tout ce qui est écrit dans le jeu (intensité des lumières, couleurs ambiantes, brume) l'est par « dernière valeur
// écrite » : si le jeu a changé la valeur depuis notre écriture, sa nouvelle valeur devient la base. Rien n'est donc
// figé : l'aube, le crépuscule et la nuit continuent, en plus terne. À l'arrêt on rend la base, le jeu reprend la main.
// Aucune allocation par image : objets créés une fois, tableaux réutilisés.
using System;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    internal static class MeteoRendu
    {
        // ------------------------------------------------------------------ pilotes « dernière valeur écrite »
        sealed class PiloteReel
        {
            float _base, _ecrit;
            internal bool Actif;
            internal float Base { get { return _base; } }
            internal float Ecrire(float courant, float facteur)
            {
                if (!Actif || Mathf.Abs(courant - _ecrit) > 1e-4f) _base = courant;
                Actif = true;
                _ecrit = _base * facteur;
                return _ecrit;
            }
            internal float Rendre(float courant)
            {
                if (!Actif) return courant;
                Actif = false;
                return Mathf.Abs(courant - _ecrit) > 1e-4f ? courant : _base;
            }
        }

        sealed class PiloteCouleur
        {
            Color _base, _ecrit;
            internal bool Actif;
            static bool Egal(Color a, Color b)
            {
                return Mathf.Abs(a.r - b.r) < 1e-3f && Mathf.Abs(a.g - b.g) < 1e-3f && Mathf.Abs(a.b - b.b) < 1e-3f;
            }
            internal Color Ecrire(Color courant, float k, Color teinte, float melange)
            {
                if (!Actif || !Egal(courant, _ecrit)) _base = courant;
                Actif = true;
                float g = _base.grayscale;
                Color gris = new Color(g * teinte.r, g * teinte.g, g * teinte.b, _base.a);
                Color c = Color.Lerp(_base, gris, melange) * (1f - k);
                c.a = _base.a;
                _ecrit = c;
                return c;
            }
            internal Color Rendre(Color courant)
            {
                if (!Actif) return courant;
                Actif = false;
                return Egal(courant, _ecrit) ? _base : courant;
            }
        }

        static readonly PiloteReel _soleilI = new PiloteReel(), _luneI = new PiloteReel(), _brume = new PiloteReel();
        static readonly PiloteCouleur _ciel = new PiloteCouleur(), _equateur = new PiloteCouleur(), _sol = new PiloteCouleur();

        // ------------------------------------------------------------------ objets du jeu
        static Brix.Legacy.Sunlight _sunlight;
        static Light _soleil, _lune;
        static float _prochaineRecherche;
        static Camera _camera;
        static float _prochaineCamera;

        // brouillard Unity (piste 2) : valeurs d'origine sauvegardées pendant qu'on le pilote
        static bool _fogPilote;
        static bool _fogOrig;
        static FogMode _fogModeOrig;
        static Color _fogCouleurOrig;
        static float _fogDebutOrig, _fogFinOrig, _fogDensiteOrig;

        // ------------------------------------------------------------------ particules
        static GameObject _racine;
        static ParticleSystem _pluie, _neige;
        static Material _matParticules;
        static string _shaderParticules = "aucun";
        static Vector3 _point;
        static float _distCam = 40f;
        static float _prochainRecalage;

        // ------------------------------------------------------------------ éclairs
        static LineRenderer _trait;
        static Light _flash;
        static readonly Vector3[] _pointsTrait = new Vector3[13];
        static System.Random _rndEclairs;
        static int _graineEclairs;
        static float _prochainEclair;
        static float _finTrait = -1f, _debutFlash = -1f;
        static float _debutSeconde;
        static int _eclairsSeconde, _numeroEclair;
        static float _tonnerreA = -1f, _tonnerreDist;
        static Vector3 _tonnerrePos;

        internal static GameObject Racine
        {
            get
            {
                if (_racine == null)
                {
                    _racine = new GameObject("CsrMeteo");
                    UnityEngine.Object.DontDestroyOnLoad(_racine);
                    _racine.hideFlags = HideFlags.DontSave;
                }
                return _racine;
            }
        }

        static float Max(Phenomene p)
        {
            switch (p)
            {
                case Phenomene.Pluie: return 0.25f;
                case Phenomene.Orage: return 0.45f;
                case Phenomene.Neige: return 0.15f;
                case Phenomene.Brouillard: return 0.10f;
            }
            return 0f;
        }

        // ------------------------------------------------------------------ diagnostic au chargement
        internal static void DiagnosticNiveau()
        {
            _sunlight = null; _soleil = null; _lune = null; _camera = null;
            _prochaineRecherche = 0f;
            ChercherLumieres();
            if (_matParticules == null) CreerMateriau();
            int qualite = -1;
            try { qualite = Brix.Engine.Neo.terrainLodQuality; } catch { }
            Plugin.Log.LogInfo(string.Format(
                "[Météo] rendu : Sunlight {0}, soleil {1} ({2:0.00}), lune {3}, brume du jeu {4}, brouillard Unity {5} ({6}), " +
                "shader des particules {7}, qualité du terrain {8}.",
                _sunlight != null ? "trouvé" : "absent",
                _soleil != null ? _soleil.name : "absent", _soleil != null ? _soleil.intensity : 0f,
                _lune != null ? _lune.name : "absente",
                _sunlight != null ? _sunlight.BrumeDistance.ToString("0.0") : "?",
                RenderSettings.fog ? "actif" : "inactif", RenderSettings.fogMode, _shaderParticules, qualite));
        }

        static void ChercherLumieres()
        {
            float reel = Time.realtimeSinceStartup;
            if (reel < _prochaineRecherche) return;
            _prochaineRecherche = reel + 5f;
            try
            {
                if (_sunlight == null) _sunlight = UnityEngine.Object.FindObjectOfType<Brix.Legacy.Sunlight>();
                if (_sunlight != null)
                {
                    if (_soleil == null && _sunlight.Soleil != null) _soleil = _sunlight.Soleil.GetComponentInChildren<Light>(true);
                    if (_lune == null && _sunlight.Lune != null) _lune = _sunlight.Lune.GetComponentInChildren<Light>(true);
                }
                if (_soleil == null) _soleil = RenderSettings.sun;
                if (_lune == _soleil) _lune = null;
            }
            catch (Exception e) { Meteo.Erreur("lumières", e); }
        }

        static Camera CameraCourante()
        {
            float reel = Time.realtimeSinceStartup;
            if (_camera == null || !_camera.isActiveAndEnabled)
            {
                if (reel < _prochaineCamera) return null;
                _prochaineCamera = reel + 1f;
                _camera = Camera.main;
            }
            return _camera;
        }

        // ------------------------------------------------------------------ Tick (Update) : particules et éclairs
        internal static void Tick()
        {
            float reel = Time.realtimeSinceStartup;
            Camera cam = CameraCourante();
            if (cam != null && reel >= _prochainRecalage)
            {
                _prochainRecalage = reel + 0.25f;
                Recaler(cam);
                MettreAJourParticules();
            }
            Eclairs(cam);
        }

        static void Recaler(Camera cam)
        {
            Transform t = cam.transform;
            Ray rayon = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit hit;
            if (Physics.Raycast(rayon, out hit, 600f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                _point = hit.point;
            else
                _point = t.position + t.forward * 40f;
            _distCam = Vector3.Distance(t.position, _point);
        }

        static void MettreAJourParticules()
        {
            float i = Meteo.Intensite;
            Phenomene p = Meteo.Actuel;
            float densite = Plugin.DensiteParticules.Value;
            bool basse = false;
            try { basse = Brix.Engine.Neo.terrainLodQuality < 2; } catch { }
            float plafondQualite = basse ? 0.5f : 1f;
            bool visible = Meteo.EnJeu && i > 0.001f && densite > 0f && _distCam <= 250f && Time.timeScale > 0f;

            Piloter(ref _pluie, "CsrMeteoPluie", true, visible && (p == Phenomene.Pluie || p == Phenomene.Orage),
                1500f * densite * plafondQualite * (p == Phenomene.Orage ? 1f : 0.7f) * i);
            Piloter(ref _neige, "CsrMeteoNeige", false, visible && p == Phenomene.Neige, 800f * densite * plafondQualite * i);
        }

        static void Piloter(ref ParticleSystem ps, string nom, bool pluie, bool actif, float nombre)
        {
            if (!actif)
            {
                if (ps != null && ps.isEmitting) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                return;
            }
            if (ps == null) ps = CreerParticules(nom, pluie);
            if (ps == null) return;

            float zoom = Mathf.Clamp(_distCam / 80f, 1f, 2f);
            Transform t = ps.transform;
            t.position = _point + Vector3.up * 30f;
            var forme = ps.shape;
            forme.box = new Vector3(60f * zoom, 60f * zoom, 1f);

            float vie = pluie ? 1.2f : 12f;
            int max = Mathf.Max(1, Mathf.RoundToInt(nombre));
            var main = ps.main;
            main.maxParticles = max;
            // gouttes et flocons suivent la lumière ambiante (pas de pluie blanche la nuit)
            float lum = Mathf.Clamp(RenderSettings.ambientLight.grayscale * 1.6f, 0.25f, 1f);
            main.startColor = pluie ? new Color(0.70f * lum, 0.76f * lum, 0.85f * lum, 0.55f)
                                    : new Color(0.95f * lum, 0.97f * lum, 1f * lum, 0.9f);
            var emission = ps.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(nombre / vie);
            if (!ps.isEmitting) ps.Play(true);
        }

        static ParticleSystem CreerParticules(string nom, bool pluie)
        {
            try
            {
                if (_matParticules == null) CreerMateriau();
                var go = new GameObject(nom);
                go.transform.SetParent(Racine.transform, false);
                go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // axe z local vers le bas
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = ps.main;
                main.loop = true;
                main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = pluie ? 1.2f : 12f;
                main.startSpeed = pluie ? 25f : 2.5f;
                main.startSize = pluie ? 0.06f : 0.16f;
                main.gravityModifier = 0f;
                main.maxParticles = 10;

                var forme = ps.shape;
                forme.enabled = true;
                forme.shapeType = ParticleSystemShapeType.Box;
                forme.box = new Vector3(60f, 60f, 1f);

                var emission = ps.emission;
                emission.enabled = true;
                emission.rateOverTime = new ParticleSystem.MinMaxCurve(0f);

                if (!pluie)
                {
                    var bruit = ps.noise;
                    bruit.enabled = true;
                    bruit.strength = new ParticleSystem.MinMaxCurve(0.6f);
                    bruit.frequency = 0.3f;
                    bruit.scrollSpeed = new ParticleSystem.MinMaxCurve(0.2f);
                }

                var rendu = go.GetComponent<ParticleSystemRenderer>();
                rendu.sharedMaterial = _matParticules;
                rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rendu.receiveShadows = false;
                if (pluie)
                {
                    rendu.renderMode = ParticleSystemRenderMode.Stretch;
                    rendu.velocityScale = 0.06f;
                    rendu.lengthScale = 2f;
                }
                else rendu.renderMode = ParticleSystemRenderMode.Billboard;
                return ps;
            }
            catch (Exception e) { Meteo.Erreur("particules", e); return null; }
        }

        static void CreerMateriau()
        {
            string[] noms = { "Particles/Alpha Blended", "Legacy Shaders/Particles/Alpha Blended", "Mobile/Particles/Alpha Blended",
                              "Sprites/Default", "Particles/Additive" };
            Shader s = null;
            for (int n = 0; n < noms.Length && s == null; n++)
            {
                s = Shader.Find(noms[n]);
                if (s != null) _shaderParticules = noms[n];
            }
            if (s == null) { Plugin.Log.LogWarning("[Météo] rendu : aucun shader de particules trouvé, pas de pluie ni de neige visible."); return; }

            // petite tache ronde à bords doux
            var tex = new Texture2D(32, 32, TextureFormat.ARGB32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float dx = (x - 15.5f) / 15.5f, dy = (y - 15.5f) / 15.5f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply();
            tex.hideFlags = HideFlags.DontSave;
            _matParticules = new Material(s) { name = "CsrMeteoParticules", mainTexture = tex, hideFlags = HideFlags.DontSave };
        }

        // ------------------------------------------------------------------ éclairs
        static void Eclairs(Camera cam)
        {
            float reel = Time.realtimeSinceStartup;
            if (_trait != null && _trait.enabled && reel >= _finTrait) _trait.enabled = false;
            if (_tonnerreA >= 0f && reel >= _tonnerreA)
            {
                _tonnerreA = -1f;
                MeteoSon.Tonnerre(_tonnerreDist, _tonnerrePos);
            }

            bool orage = Meteo.EnJeu && Meteo.Actuel == Phenomene.Orage && Meteo.Intensite >= 0.6f && cam != null;
            if (!orage || Time.timeScale <= 0f) return;

            if (_rndEclairs == null || _graineEclairs != Meteo.GraineEclairs)
            {
                _graineEclairs = Meteo.GraineEclairs;
                _rndEclairs = new System.Random(_graineEclairs);
                _prochainEclair = Time.time + Lerp(8f, 25f);
            }
            if (Time.time < _prochainEclair) return;
            _prochainEclair = Time.time + Lerp(8f, 25f);

            if (reel - _debutSeconde >= 1f) { _debutSeconde = reel; _eclairsSeconde = 0; }
            if (++_eclairsSeconde > 3) return;   // vitesse x4 : pas plus de 3 éclairs par seconde réelle

            // point de chute : secteur de ±35° devant la caméra, entre 60 et 200 blocs du point visé
            Vector3 avant = cam.transform.forward;
            avant.y = 0f;
            if (avant.sqrMagnitude < 1e-4f) avant = Vector3.forward;
            avant.Normalize();
            float angle = Lerp(-35f, 35f);
            float dist = Lerp(60f, 200f);
            Vector3 chute = _point + Quaternion.Euler(0f, angle, 0f) * avant * dist;
            Dessiner(chute);

            _numeroEclair++;
            if (Plugin.EclairsFlash.Value) _debutFlash = reel;
            float distCam = Vector3.Distance(cam.transform.position, chute);
            _tonnerreDist = distCam;
            _tonnerrePos = chute;
            _tonnerreA = reel + distCam / 340f * 0.3f;
            if (Plugin.JournalDetaille.Value)
                Plugin.Log.LogInfo(string.Format("[Météo] éclair n°{0} à {1:0} blocs, tonnerre dans {2:0.0} s.",
                    _numeroEclair, distCam, distCam / 340f * 0.3f));
        }

        static float Lerp(float a, float b) { return a + (b - a) * (float)_rndEclairs.NextDouble(); }

        static void Dessiner(Vector3 chute)
        {
            try
            {
                if (_trait == null)
                {
                    var go = new GameObject("CsrEclair");
                    go.transform.SetParent(Racine.transform, false);
                    _trait = go.AddComponent<LineRenderer>();
                    _trait.useWorldSpace = true;
                    _trait.startWidth = 1.2f;
                    _trait.endWidth = 0.4f;
                    _trait.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    _trait.receiveShadows = false;
                    Shader s = Shader.Find("Particles/Additive") ?? Shader.Find("Sprites/Default");
                    if (s != null) _trait.sharedMaterial = new Material(s) { name = "CsrEclairMateriau", hideFlags = HideFlags.DontSave };
                    _trait.startColor = new Color(0.85f, 0.9f, 1f, 1f);
                    _trait.endColor = new Color(0.7f, 0.8f, 1f, 0.8f);
                }
                int segments = 8 + _rndEclairs.Next(5);   // 8 à 12 segments
                Vector3 haut = chute + Vector3.up * 150f;
                for (int n = 0; n <= segments; n++)
                {
                    float f = n / (float)segments;
                    Vector3 p = Vector3.Lerp(haut, chute, f);
                    if (n > 0 && n < segments) { p.x += Lerp(-8f, 8f); p.z += Lerp(-8f, 8f); }
                    _pointsTrait[n] = p;
                }
                _trait.positionCount = segments + 1;
                _trait.SetPositions(_pointsTrait);   // les points au-delà de positionCount sont ignorés
                _trait.enabled = true;
                _finTrait = Time.realtimeSinceStartup + 0.25f;

                if (_flash == null)
                {
                    var go = new GameObject("CsrEclairFlash");
                    go.transform.SetParent(Racine.transform, false);
                    _flash = go.AddComponent<Light>();
                    _flash.type = LightType.Directional;
                    _flash.color = new Color(0.85f, 0.9f, 1f);
                    _flash.shadows = LightShadows.None;
                    _flash.intensity = 0f;
                    _flash.enabled = false;
                }
                _flash.transform.rotation = Quaternion.LookRotation((Vector3.down * 2f + (_point - chute).normalized).normalized);
            }
            catch (Exception e) { Meteo.Erreur("éclair", e); }
        }

        // ------------------------------------------------------------------ Appliquer (LateUpdate) : lumière et brouillard
        internal static void Appliquer()
        {
            FlashImage();
            float i = Meteo.EnJeu ? Meteo.Intensite : 0f;
            if (i <= 0.0005f)
            {
                if (_soleilI.Actif || _luneI.Actif || _ciel.Actif || _brume.Actif || _fogPilote) Restaurer();
                return;
            }
            ChercherLumieres();
            Phenomene p = Meteo.Actuel;

            float k = Max(p) * i * Plugin.Assombrissement.Value;
            if (Meteo.Nuit) k = Mathf.Min(k, Meteo.NuitPermanente ? 0.15f : 0.35f);
            Color teinte;
            float melange;
            if (p == Phenomene.Neige) { teinte = new Color(0.85f, 0.92f, 1.1f); melange = 0.35f * i; }
            else if (p == Phenomene.Brouillard) { teinte = new Color(1.05f, 1.05f, 1.05f); melange = 0.45f * i; }
            else { teinte = new Color(0.9f, 0.93f, 1f); melange = 0.5f * i; }

            if (_soleil != null) _soleil.intensity = _soleilI.Ecrire(_soleil.intensity, 1f - k);
            if (_lune != null) _lune.intensity = _luneI.Ecrire(_lune.intensity, 1f - Mathf.Min(k, 0.4f));
            RenderSettings.ambientSkyColor = _ciel.Ecrire(RenderSettings.ambientSkyColor, k, teinte, melange);
            RenderSettings.ambientEquatorColor = _equateur.Ecrire(RenderSettings.ambientEquatorColor, k, teinte, melange);
            RenderSettings.ambientGroundColor = _sol.Ecrire(RenderSettings.ambientGroundColor, k, teinte, melange);

            // brume du jeu (piste 1)
            float brume = p == Phenomene.Brouillard ? Mathf.Lerp(1f, 0.35f, i)
                        : p == Phenomene.Neige ? Mathf.Lerp(1f, 0.7f, i)
                        : Mathf.Lerp(1f, 0.8f, i);
            if (_sunlight != null) _sunlight.BrumeDistance = _brume.Ecrire(_sunlight.BrumeDistance, brume);

            // brouillard Unity (piste 2), seulement pour le brouillard, derrière le point visé
            if (p == Phenomene.Brouillard)
            {
                if (!_fogPilote)
                {
                    _fogPilote = true;
                    _fogOrig = RenderSettings.fog; _fogModeOrig = RenderSettings.fogMode; _fogCouleurOrig = RenderSettings.fogColor;
                    _fogDebutOrig = RenderSettings.fogStartDistance; _fogFinOrig = RenderSettings.fogEndDistance;
                    _fogDensiteOrig = RenderSettings.fogDensity;
                }
                float debut = _distCam + 10f;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogStartDistance = debut;
                RenderSettings.fogEndDistance = debut + Mathf.Lerp(150f, 40f, i);
                float g = Mathf.Clamp(RenderSettings.ambientSkyColor.grayscale * 1.4f + 0.15f, 0.2f, 0.9f);
                RenderSettings.fogColor = new Color(g, g, g * 1.02f, 1f);
            }
            else if (_fogPilote) RendreFog();
        }

        static void FlashImage()
        {
            if (_flash == null) return;
            if (_debutFlash < 0f) { if (_flash.enabled) _flash.enabled = false; return; }
            float t = Time.realtimeSinceStartup - _debutFlash;
            bool allume = t < 0.08f || (t >= 0.14f && t < 0.29f);
            if (t >= 0.29f || !Plugin.EclairsFlash.Value) { _debutFlash = -1f; allume = false; }
            _flash.intensity = allume ? 0.8f : 0f;
            _flash.enabled = allume;
        }

        static void RendreFog()
        {
            _fogPilote = false;
            RenderSettings.fog = _fogOrig; RenderSettings.fogMode = _fogModeOrig; RenderSettings.fogColor = _fogCouleurOrig;
            RenderSettings.fogStartDistance = _fogDebutOrig; RenderSettings.fogEndDistance = _fogFinOrig;
            RenderSettings.fogDensity = _fogDensiteOrig;
        }

        // ------------------------------------------------------------------ arrêt
        // Changement de scène : les lumières et le brouillard pilotés appartenaient à l'ancienne scène. On oublie les
        // pilotes et les objets du jeu sans rien écrire ; les particules et l'éclair (objets à nous) sont coupés.
        internal static void Lacher()
        {
            _soleilI.Actif = _luneI.Actif = _brume.Actif = false;
            _ciel.Actif = _equateur.Actif = _sol.Actif = false;
            _fogPilote = false;
            _sunlight = null; _soleil = null; _lune = null; _camera = null;
            _prochaineRecherche = 0f; _prochaineCamera = 0f;
            if (_pluie != null) _pluie.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_neige != null) _neige.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_trait != null) _trait.enabled = false;
            _debutFlash = -1f;
            _tonnerreA = -1f;
            if (_flash != null) _flash.enabled = false;
        }

        internal static void Restaurer()
        {
            try
            {
                if (_soleil != null) _soleil.intensity = _soleilI.Rendre(_soleil.intensity); else _soleilI.Actif = false;
                if (_lune != null) _lune.intensity = _luneI.Rendre(_lune.intensity); else _luneI.Actif = false;
                RenderSettings.ambientSkyColor = _ciel.Rendre(RenderSettings.ambientSkyColor);
                RenderSettings.ambientEquatorColor = _equateur.Rendre(RenderSettings.ambientEquatorColor);
                RenderSettings.ambientGroundColor = _sol.Rendre(RenderSettings.ambientGroundColor);
                if (_sunlight != null) _sunlight.BrumeDistance = _brume.Rendre(_sunlight.BrumeDistance); else _brume.Actif = false;
                if (_fogPilote) RendreFog();
            }
            catch (Exception e) { Meteo.Erreur("restauration", e); _soleilI.Actif = _luneI.Actif = _brume.Actif = false; }
            if (_pluie != null) _pluie.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_neige != null) _neige.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_trait != null) _trait.enabled = false;
            _debutFlash = -1f;
            _tonnerreA = -1f;
            if (_flash != null) _flash.enabled = false;
        }
    }
}

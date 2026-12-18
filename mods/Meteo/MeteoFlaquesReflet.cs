// Reflet réel des flaques (lot E de docs/design/meteo-suite.md, § 3.2) : les flaques reflètent la scène (ciel, murs, arbres,
// lanternes la nuit) au lieu d'être des taches de couleur (retour du 18/12 : « trop visible et pas assez naturel »).
// Aucun éditeur Unity : pas de shader compilé ni d'AssetBundle, tout passe par du code et les shaders intégrés.
//
// Reflet planaire calculé sur le CPU :
// - une caméra désactivée, rendue à la main (Camera.Render) juste avant la caméra du jeu (Camera.onPreCull), miroir de
//   celle-ci par rapport au plan horizontal des flaques proches (MeteoFlaques choisit la hauteur ; les flaques à une autre
//   hauteur gardent le rendu de repli) ; projection oblique (rien sous le plan), culling inversé (GL.invertCulling) ;
// - RenderTexture sans alpha (RGB565) au quart de l'écran, 512 de large au plus, recréée si l'écran change de taille ;
//   rendu Forward, sans HDR ni anticrénelage, sans post-traitement ni composant de la caméra du jeu, ombres coupées
//   (QualitySettings.shadowDistance = 0 le temps du rendu), une seule lumière par pixel, LOD plus grossiers (lodBias × 0,5) ;
// - couches : celles de la caméra du jeu, moins l'interface et les couches UnitPhysics / UnitsPicking (noms de couche) ; les Bricktrons restent reflétés (voulu), écrites au journal ;
//   pluie, neige, éclaboussures, anneaux, traces de pas et flaques masquées pendant le rendu ;
// - brouillard de guerre (la caméra de reflet n'a pas son effet d'image : sans limite, elle révélerait les zones cachées) :
//   reflet limité à PorteeBrouillard blocs autour de chaque flaque reflétée. farClipPlane ne le permet pas (avec la
//   projection oblique, le plan lointain est lié au plan de coupe : le long de l'eau, plus aucune limite) ; à la place,
//   une sphère « cache » de la couleur du fond, centrée sur la caméra miroir, de rayon D = d + PorteeBrouillard (d : plus
//   petite distance caméra → bord d'une flaque posée, moins 2 blocs), allumée le temps du rendu seulement, dessinée en
//   dernier (file 4000, test de profondeur, sans écriture de profondeur, faces des deux côtés) : tout ce qui est au-delà
//   de D est couvert, ciel compris. Un rayon reflété par une flaque à la distance d' ≥ d ne montre donc rien au-delà de
//   D − d' ≤ PorteeBrouillard blocs après l'eau. MeteoFlaques ne pose que les flaques dont toute cette zone est vue ;
//   les plus lointaines ne montrent que la couleur du fond. Sphère impossible à créer : pas de reflet sous le brouillard ;
// - fond : le ciel du jeu (skybox si la caméra du jeu l'utilise, sinon couleur entre ciel ambiant et brume) ;
// - une image sur deux, une sur trois ou quatre si le rendu dépasse 3 ms (temps processeur) ou si le jeu passe sous
//   30 images/s, et seulement s'il y a des flaques dans le champ ; au-delà de 8 ms en moyenne pendant 10 s, ou jeu sous
//   25 images/s pendant 10 s reflet affiché : repli jusqu'au prochain niveau.
// Maillage : un seul Mesh dynamique (Sprites/Default, à défaut Particles/Alpha Blended), mainTexture = la RenderTexture.
// Chaque flaque : centre + 3 anneaux de 28 sommets (eau à 0,6 du rayon, bord de l'eau, halo sombre à 1,2), rayon bruité
// de façon fixe par flaque (3 harmoniques, 0,86 à 1), étirée et tournée comme la silhouette du repli. Les UV de chaque
// sommet sont sa position à l'écran de la caméra du jeu au moment du rendu du reflet (miroir exactement au plan : les
// deux caméras ont la même image en x et y, la projection oblique ne change que la profondeur ; seul le plan de coupe
// est un peu plus bas), recalculées à chaque rendu, avec une petite ondulation animée (plus forte sous la pluie).
// Jusqu'au premier rendu et quand la caméra passe sous le plan, ces flaques prennent aussi le rendu de repli (Affiche).
// Couleur par sommet (mélange alpha) : eau = F × reflet × teinte bleutée + (1 − F) × 0,7 × sol, avec F (Fresnel) de 0,2
// en vue plongeante à 0,85 en vue rasante, plus faible sous la pluie ; × humidité × OpaciteFlaques. Bord de l'eau :
// assombrissement seul (sol mouillé), halo transparent. La nuit, le reflet montre de lui-même le ciel sombre et les lanternes.
// Repli (rendu par particules de MeteoFlaques) : RefletsReels faux, qualité basse, flaque dont la zone de portée n'est
// pas entièrement vue sous le brouillard de guerre, création impossible, budget dépassé.
// Aucune allocation par image : tableaux réservés une fois, mesh.vertices / uv / colors32 assignés avec ces tableaux.
using System;
using System.Diagnostics;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    internal static class MeteoFlaquesReflet
    {
        // ------------------------------------------------------------------ constantes
        internal const int N = 28;                         // sommets par anneau
        const int ParFlaque = 1 + 3 * N;
        const int Max = MeteoFlaques.MaxFlaques;
        const int Sommets = Max * ParFlaque;
        const float AnneauEau = 0.6f, Halo = 1.2f;
        const float FMin = 0.2f, FMax = 0.85f;              // Fresnel : vue plongeante → vue rasante
        const float SolSousEau = 0.7f;                     // part du sol qui reste visible sous l'eau (hors reflet)
        const float AlphaBord = 0.25f;                     // assombrissement au bord de l'eau (sol mouillé)
        const float DecalagePlan = 0.02f;                  // plan de coupe un peu sous les flaques
        const float BudgetMs = 3f, LimiteMs = 8f, DureeLimite = 10f;
        const float PeriodeBilan = 300f;
        const int LargeurMax = 512;
        /// <summary>Brouillard de guerre : portée du reflet autour d'une flaque, en blocs (au-delà : couleur du fond).</summary>
        internal const float PorteeBrouillard = 20f;
        const float MargeCache = 2f;                       // échantillonnage et ondulation : la sphère est un peu plus proche
        static readonly Color TeinteEau = new Color(0.88f, 0.93f, 1f, 1f);

        // ------------------------------------------------------------------ maillage
        static readonly Vector3[] _v = new Vector3[Sommets];
        static readonly Vector2[] _uv = new Vector2[Sommets];
        static readonly Color32[] _c = new Color32[Sommets];
        static readonly float[] _forme = new float[Max * N];
        static readonly uint[] _formeGraine = new uint[Max];
        static readonly bool[] _formeOk = new bool[Max];
        static readonly float[] _cos = new float[N], _sin = new float[N];
        // flaques posées pour ce passage (rempli par MeteoFlaques.Dessiner, 10 fois par seconde)
        static readonly Vector3[] _pPos = new Vector3[Max];
        static readonly float[] _pRayon = new float[Max], _pLacet = new float[Max], _pEtir = new float[Max];
        static readonly uint[] _pGraine = new uint[Max];
        static int _nb, _nbPose, _nbPrec;
        static float _planY;
        static float _force, _brouille;
        static int[] _tri;

        // ------------------------------------------------------------------ objets
        static Camera _cam;
        static RenderTexture _rt;
        static GameObject _goCam, _goEau;
        static Mesh _mesh;
        static Material _mat;
        static MeshRenderer _rendu;
        static Shader _shader;
        static RenderTextureFormat _format;
        static bool _pret, _abonne, _rendu1;      // _rendu1 : au moins un rendu dans la texture actuelle
        static int _exclu;                        // couches retirées du reflet (UI, UnitPhysics, UnitsPicking)
        static string _couches = "";
        static string _messagePret;
        static readonly Camera.CameraCallback _rappel = PreCull;
        static readonly Renderer[] _caches = new Renderer[8];
        static readonly bool[] _cachesEtaient = new bool[8];
        static bool _sous;                        // caméra du jeu sous le plan des flaques : maillage caché
        static readonly Stopwatch _chrono = new Stopwatch();
        // sphère cache du brouillard de guerre
        static GameObject _goCache;
        static Mesh _meshCache;
        static Material _matCache;
        static MeshRenderer _renduCache;
        static bool _cacheOk;
        static bool _poseRestreint;               // flaques du passage posées sous le brouillard (zones vérifiées)
        static int _etatBrouillard = -1;          // dernier état écrit au journal (-1 : rien écrit depuis la création)
        static readonly string _messageBrouillard = string.Format("[Météo] flaques : brouillard de guerre : reflet limité à {0:0} " +
            "blocs, flaques au bord de la vision en repli.", PorteeBrouillard);
        const string MessageSansBrouillard = "[Météo] flaques : plus de brouillard de guerre : reflet sans limite de portée.";

        // ------------------------------------------------------------------ état, budget, bilan
        static bool _rate;                        // création impossible : repli jusqu'au redémarrage du jeu
        static string _raisonRate;
        static bool _coupe;                       // budget dépassé : repli jusqu'au prochain niveau
        static string _raisonCoupe;
        static string _dernierEtat;
        static int _compteur, _intervalle = 2;
        static float _moyMs, _moyImage = 1f / 60f, _tempsDepasse, _tempsLent;
        const float ImagesMin = 25f;              // sous 25 images/s pendant 10 s reflet affiché : repli
        static float _debutBilan;
        static int _rendusBilan;
        static double _sommeBilan;
        static float _maxBilan;
        static int _passesBilan;
        static long _refletBilan, _repliBilan;    // flaques en reflet et en repli, cumulées sur les passages de MeteoFlaques

        static MeteoFlaquesReflet()
        {
            for (int k = 0; k < N; k++)
            {
                float a = k * (2f * Mathf.PI / N);
                _cos[k] = Mathf.Cos(a); _sin[k] = Mathf.Sin(a);
            }
        }

        /// <summary>Shader du maillage trouvé (sans créer d'objet) : le reflet est possible en principe.</summary>
        internal static bool Possible
        {
            get { return !_rate && Shader() != null; }
        }

        static Shader Shader()
        {
            if (_shader == null)
            {
                _shader = UnityEngine.Shader.Find("Sprites/Default");
                if (_shader == null) _shader = UnityEngine.Shader.Find("Particles/Alpha Blended");
                if (_shader == null && !_rate) { _rate = true; _raisonRate = "création impossible (ni Sprites/Default ni Particles/Alpha Blended)"; }
            }
            return _shader;
        }

        // ------------------------------------------------------------------ choix du mode (Tick, 10 fois par seconde)
        /// <summary>
        /// Vrai si les flaques de la hauteur choisie passent par le reflet réel ; sinon toutes prennent le rendu de repli
        /// (la raison est écrite une fois au journal, à chaque changement d'état).
        /// </summary>
        internal static bool Actif()
        {
            string raison = null;
            if (!Plugin.RefletsReels.Value) raison = "réglage RefletsReels à faux";
            else if (MeteoRendu.QualiteBasse) raison = "qualité basse";
            else if (_rate || Shader() == null) raison = _raisonRate;
            else if (_coupe) raison = _raisonCoupe;
            else if (!_pret && !Creer()) raison = _raisonRate ?? "caméra du jeu pas encore trouvée";
            else if (MeteoVision.Restreint && !_cacheOk)
                raison = "brouillard de guerre et sphère cache impossible à créer : la caméra de reflet révélerait les zones cachées";
            if (raison != null)
            {
                if (_pret) Liberer();
                // texte construit seulement au changement d'état (pas d'allocation 10 fois par seconde)
                if (raison != _dernierEtat)
                {
                    _dernierEtat = raison;
                    if (MeteoFlaques.RepliPossible)
                        Plugin.Log.LogInfo("[Météo] flaques : rendu prêt, repli par particules (" + raison + ").");
                    else
                        Plugin.Log.LogWarning("[Météo] flaques : aucun rendu possible (reflet : " + raison +
                            " ; repli par particules impossible) : pas de flaque visible.");
                }
                return false;
            }
            if (!ReferenceEquals(_dernierEtat, _messagePret))
            {
                _dernierEtat = _messagePret;
                Plugin.Log.LogInfo(_messagePret);
                _etatBrouillard = -1;
            }
            int brouillard = MeteoVision.Restreint ? 1 : 0;
            if (brouillard != _etatBrouillard)
            {
                if (brouillard == 1) Plugin.Log.LogInfo(_messageBrouillard);
                else if (_etatBrouillard == 1) Plugin.Log.LogInfo(MessageSansBrouillard);
                _etatBrouillard = brouillard;
            }
            return true;
        }

        /// <summary>
        /// Le maillage du reflet est affiché (un rendu fait, caméra au-dessus du plan) ; sinon les flaques du plan prennent
        /// aussi le rendu de repli (avant le premier rendu, caméra sous le plan, texture recréée).
        /// </summary>
        internal static bool Affiche
        {
            get { return _pret && _rendu1 && !_sous; }
        }

        // ------------------------------------------------------------------ flaques du passage
        internal static void Commencer()
        {
            _nbPose = 0;
        }

        internal static void Poser(Vector3 pos, float rayon, float lacet, float etir, uint graine)
        {
            if (_nbPose >= Max) return;
            int s = _nbPose++;
            _pPos[s] = pos; _pRayon[s] = rayon; _pLacet[s] = lacet; _pEtir[s] = etir; _pGraine[s] = graine;
        }

        /// <summary>
        /// Fin du passage : sommets des flaques posées, plan, force de l'eau (humidité × OpaciteFlaques) ; repli : nombre de
        /// flaques dessinées par le rendu de repli à ce passage (bilan).
        /// </summary>
        internal static void Terminer(float planY, float force, float brouille, int repli)
        {
            if (!_pret) return;
            _poseRestreint = MeteoVision.Restreint;
            _passesBilan++;
            _refletBilan += Affiche ? _nbPose : 0;
            _repliBilan += repli;
            if (Mathf.Abs(planY - _planY) > 0.01f) _compteur = 1000;   // nouveau plan : rendu à la prochaine image
            _planY = planY;
            _force = force;
            _brouille = brouille;
            _nb = _nbPose;
            Vector3 mini = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), maxi = -mini;
            for (int s = 0; s < _nb; s++)
            {
                if (!_formeOk[s] || _formeGraine[s] != _pGraine[s]) Forme(s, _pGraine[s]);
                Vector3 p = _pPos[s];
                float r = _pRayon[s], e = _pEtir[s];
                float cl = Mathf.Cos(_pLacet[s]), sl = Mathf.Sin(_pLacet[s]);
                int b = s * ParFlaque;
                _v[b] = p;
                for (int k = 0; k < N; k++)
                {
                    float m = _forme[s * N + k];
                    float lx = _cos[k] * e * m, lz = _sin[k] / e * m;
                    float dx = lx * cl - lz * sl, dz = lx * sl + lz * cl;
                    _v[b + 1 + k] = new Vector3(p.x + dx * r * AnneauEau, p.y, p.z + dz * r * AnneauEau);
                    _v[b + 1 + N + k] = new Vector3(p.x + dx * r, p.y, p.z + dz * r);
                    _v[b + 1 + 2 * N + k] = new Vector3(p.x + dx * r * Halo, p.y, p.z + dz * r * Halo);
                }
                float ext = r * Halo * Mathf.Max(e, 1f / e);
                mini = Vector3.Min(mini, new Vector3(p.x - ext, p.y - 0.1f, p.z - ext));
                maxi = Vector3.Max(maxi, new Vector3(p.x + ext, p.y + 0.1f, p.z + ext));
            }
            // emplacements libérés : sommets repliés en un point, transparents
            for (int s = _nb; s < _nbPrec; s++)
            {
                int b = s * ParFlaque;
                for (int j = 0; j < ParFlaque; j++) { _v[b + j] = Vector3.zero; _c[b + j] = new Color32(0, 0, 0, 0); }
                _formeOk[s] = false;
            }
            _nbPrec = _nb;
            _mesh.vertices = _v;
            if (_nb > 0) _mesh.bounds = new Bounds((mini + maxi) * 0.5f, maxi - mini);
            // UV et couleurs avec la matrice du dernier rendu : la texture actuelle reste juste pour les sommets bougés
            if (_rendu1) MettreUvCouleurs();
            _rendu.enabled = _nb > 0 && _rendu1 && !_sous;
        }

        /// <summary>Plus de flaque : maillage caché (caméra et texture gardées jusqu'à l'arrêt).</summary>
        internal static void Vider()
        {
            _nbPose = 0;
            if (!_pret) { _nb = 0; return; }
            Terminer(_planY, 0f, 0f, 0);
        }

        /// <summary>Rayon fixe par flaque : 3 harmoniques de phases tirées, multiplicateur de 0,86 à 1 (le relief mesuré reste respecté).</summary>
        static void Forme(int s, uint graine)
        {
            int gx = (int)(graine & 0xFFFF), gz = (int)(graine >> 16);
            float p1 = MeteoFlaques.Hasard(gx, gz, 0x71u) * 6.2832f, p2 = MeteoFlaques.Hasard(gx, gz, 0x72u) * 6.2832f;
            float p3 = MeteoFlaques.Hasard(gx, gz, 0x73u) * 6.2832f;
            float a1 = 0.5f + 0.5f * MeteoFlaques.Hasard(gx, gz, 0x74u), a2 = 0.3f + 0.4f * MeteoFlaques.Hasard(gx, gz, 0x75u);
            float a3 = 0.15f + 0.2f * MeteoFlaques.Hasard(gx, gz, 0x76u);
            float somme = a1 + a2 + a3;
            for (int k = 0; k < N; k++)
            {
                float t = k * (2f * Mathf.PI / N);
                float sv = (a1 * Mathf.Sin(2f * t + p1) + a2 * Mathf.Sin(3f * t + p2) + a3 * Mathf.Sin(5f * t + p3)) / somme;
                _forme[s * N + k] = 0.86f + 0.14f * (0.5f + 0.5f * sv);
            }
            _formeGraine[s] = graine;
            _formeOk[s] = true;
        }

        // ------------------------------------------------------------------ rendu du reflet (avant la caméra du jeu)
        static Matrix4x4 _vp;                     // projection × vue de la caméra du jeu au dernier rendu du reflet
        static Vector3 _posRendu;                 // position de la caméra du jeu au dernier rendu

        static void PreCull(Camera cam)
        {
            if (!_pret || _nb == 0 || !Meteo.EnJeu) return;
            Camera jeu = MeteoRendu.CameraJeu;
            if (jeu == null || !ReferenceEquals(cam, jeu)) return;
            try
            {
                float di = Mathf.Min(Time.unscaledDeltaTime, 0.5f);
                _moyImage = _moyImage * 0.95f + di * 0.05f;
                // jeu trop lent alors que le reflet est affiché : repli jusqu'au prochain niveau
                if (_rendu.enabled && _moyImage > 1f / ImagesMin)
                {
                    _tempsLent += di;
                    if (_tempsLent >= DureeLimite)
                    {
                        Couper(string.Format("jeu sous {0:0} images/s pendant {1:0} s reflet affiché ({2:0} images/s en moyenne)",
                            ImagesMin, DureeLimite, 1f / _moyImage));
                        return;
                    }
                }
                else _tempsLent = 0f;
                _compteur++;
                if (_compteur < _intervalle && _rendu1) return;
                Transform tc = cam.transform;
                Vector3 pc = tc.position;
                _sous = pc.y <= _planY + 0.05f;
                if (_sous) { _rendu.enabled = false; return; }   // sous le plan : rien à refléter (repli, voir Affiche)
                Matrix4x4 vpJeu = cam.projectionMatrix * cam.worldToCameraMatrix;
                if (!UneVisible(ref vpJeu))
                {
                    // aucune flaque dans le champ : pas de rendu, maillage caché (pas d'image périmée au retour)
                    _rendu.enabled = false;
                    return;
                }
                // brouillard de guerre : flaques posées sans la vérification de leur zone (brouillard venu entre deux passages)
                // ou sphère cache absente : pas de rendu
                if (MeteoVision.Restreint && (!_poseRestreint || !_cacheOk)) { _rendu.enabled = false; return; }
                _compteur = 0;
                if (!PreparerTexture()) return;
                Rendre(cam, tc);
                _vp = vpJeu;
                _rendu1 = true;
                _posRendu = pc;
                MettreUvCouleurs();
                _rendu.enabled = true;
            }
            catch (Exception e)
            {
                Couper("erreur de rendu : " + e.GetType().Name + " : " + e.Message);
            }
        }

        /// <summary>Reflet coupé jusqu'au prochain niveau (rendu de repli dès le passage suivant de MeteoFlaques).</summary>
        static void Couper(string raison)
        {
            if (_coupe) return;
            _coupe = true;
            _raisonCoupe = raison;
            Plugin.Log.LogWarning("[Météo] flaques : reflet coupé jusqu'au prochain niveau (" + raison + ").");
            if (_rendu != null) _rendu.enabled = false;
            _rendu1 = false;
        }

        /// <summary>Au moins une flaque posée dans le champ de la caméra du jeu : centre ou un des 4 points au bord du halo.</summary>
        static bool UneVisible(ref Matrix4x4 m)
        {
            for (int s = 0; s < _nb; s++)
            {
                Vector3 p = _pPos[s];
                float e = _pEtir[s];
                float ext = _pRayon[s] * Halo * Mathf.Max(e, 1f / e);
                if (DansChamp(ref m, p.x, p.y, p.z) || DansChamp(ref m, p.x + ext, p.y, p.z) || DansChamp(ref m, p.x - ext, p.y, p.z)
                    || DansChamp(ref m, p.x, p.y, p.z + ext) || DansChamp(ref m, p.x, p.y, p.z - ext)) return true;
            }
            return false;
        }

        static bool DansChamp(ref Matrix4x4 m, float px, float py, float pz)
        {
            float w = m.m30 * px + m.m31 * py + m.m32 * pz + m.m33;
            if (w <= 0.01f) return false;
            float x = (m.m00 * px + m.m01 * py + m.m02 * pz + m.m03) / w;
            float y = (m.m10 * px + m.m11 * py + m.m12 * pz + m.m13) / w;
            return x > -1.05f && x < 1.05f && y > -1.05f && y < 1.05f;
        }

        static bool PreparerTexture()
        {
            int sw = Mathf.Max(64, Screen.width), sh = Mathf.Max(64, Screen.height);
            int w = Mathf.Clamp(sw / 4, 64, LargeurMax);
            int h = Mathf.Max(32, Mathf.RoundToInt(w * (float)sh / sw));
            if (_rt != null && (_rt.width != w || _rt.height != h || !_rt.IsCreated()))
            {
                _cam.targetTexture = null;
                _mat.mainTexture = null;
                _rt.Release();
                UnityEngine.Object.Destroy(_rt);
                _rt = null;
                _rendu1 = false;
            }
            if (_rt == null)
            {
                _rt = new RenderTexture(w, h, 16, _format);
                _rt.name = "CsrMeteoFlaquesReflet";
                _rt.hideFlags = HideFlags.DontSave;
                _rt.useMipMap = false;
                _rt.antiAliasing = 1;
                _rt.wrapMode = TextureWrapMode.Clamp;
                _rt.filterMode = FilterMode.Bilinear;
                if (!_rt.Create())
                {
                    _coupe = true;
                    _raisonCoupe = "texture de reflet impossible à créer (" + w + " × " + h + ")";
                    return false;
                }
                _cam.targetTexture = _rt;
                _mat.mainTexture = _rt;
            }
            return true;
        }

        static void Rendre(Camera jeu, Transform tc)
        {
            // miroir exactement au plan y = _planY (y' = 2 × plan − y) : même image en x et y que la caméra du jeu pour un
            // point de l'eau, donc UV justes ; seul le plan de coupe est un peu plus bas (DecalagePlan)
            Matrix4x4 refl = Matrix4x4.identity;
            refl.m11 = -1f;
            refl.m13 = 2f * _planY;
            _cam.orthographic = jeu.orthographic;
            _cam.orthographicSize = jeu.orthographicSize;
            _cam.fieldOfView = jeu.fieldOfView;
            _cam.aspect = jeu.aspect;
            _cam.nearClipPlane = jeu.nearClipPlane;
            _cam.farClipPlane = jeu.farClipPlane;
            Vector3 e = tc.eulerAngles;
            _cam.transform.position = refl.MultiplyPoint(tc.position);
            _cam.transform.eulerAngles = new Vector3(-e.x, e.y, e.z);
            _cam.worldToCameraMatrix = jeu.worldToCameraMatrix * refl;
            // plan de coupe dans l'espace de la caméra de reflet : rien de ce qui est sous l'eau
            Matrix4x4 vue = _cam.worldToCameraMatrix;
            Vector3 cpos = vue.MultiplyPoint(new Vector3(0f, _planY - DecalagePlan, 0f));
            Vector3 cn = vue.MultiplyVector(Vector3.up).normalized;
            _cam.projectionMatrix = jeu.CalculateObliqueMatrix(new Vector4(cn.x, cn.y, cn.z, -Vector3.Dot(cpos, cn)));
            _cam.cullingMask = jeu.cullingMask & ~_exclu;
            // fond : la skybox si le jeu s'en sert, sinon la couleur du ciel (ciel ambiant mêlé à la brume)
            if (jeu.clearFlags == CameraClearFlags.Skybox && RenderSettings.skybox != null) _cam.clearFlags = CameraClearFlags.Skybox;
            else
            {
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = FondCiel(jeu);
            }

            bool cache = MeteoVision.Restreint && _cacheOk;
            if (cache) PlacerCache(tc.position, _cam.cullingMask, _cam.clearFlags == CameraClearFlags.Skybox ? FondCiel(jeu) : _cam.backgroundColor);

            // pluie, neige, éclaboussures, anneaux, traces et flaques absentes du reflet ; ombres coupées, une seule lumière
            // par pixel, LOD plus grossiers, le temps du rendu
            _caches[0] = _rendu;
            _caches[1] = MeteoRendu.RenduPluie;
            _caches[2] = MeteoRendu.RenduNeige;
            _caches[3] = MeteoFlaques.RenduRepli;
            _caches[4] = MeteoFlaques.RenduRepliReflets;
            _caches[5] = MeteoGouttes.RenduGerbe;
            _caches[6] = MeteoGouttes.RenduAnneau;
            _caches[7] = MeteoTraces.Rendu;
            for (int i = 0; i < _caches.Length; i++)
            {
                Renderer r = _caches[i];
                _cachesEtaient[i] = r != null && r.enabled;
                if (_cachesEtaient[i]) r.enabled = false;
            }
            float ombres = QualitySettings.shadowDistance, lod = QualitySettings.lodBias;
            int lumieres = QualitySettings.pixelLightCount;
            bool inverse = GL.invertCulling;
            _chrono.Reset();
            _chrono.Start();
            try
            {
                QualitySettings.shadowDistance = 0f;
                QualitySettings.lodBias = lod * 0.5f;
                QualitySettings.pixelLightCount = 1;
                GL.invertCulling = !inverse;
                if (cache) _renduCache.enabled = true;
                _cam.Render();
            }
            finally
            {
                if (_renduCache != null) _renduCache.enabled = false;
                GL.invertCulling = inverse;
                QualitySettings.shadowDistance = ombres;
                QualitySettings.lodBias = lod;
                QualitySettings.pixelLightCount = lumieres;
                for (int i = 0; i < _caches.Length; i++)
                {
                    if (_cachesEtaient[i] && _caches[i] != null) _caches[i].enabled = true;
                    _caches[i] = null;
                }
                _chrono.Stop();
            }
            Budget((float)(_chrono.ElapsedTicks * 1000.0 / Stopwatch.Frequency));
        }

        /// <summary>Couleur du fond sans skybox : celle de la caméra du jeu, sinon ciel ambiant mêlé à la brume.</summary>
        static Color FondCiel(Camera jeu)
        {
            Color fond = jeu.clearFlags == CameraClearFlags.SolidColor ? jeu.backgroundColor
                : Color.Lerp(RenderSettings.ambientSkyColor, RenderSettings.fogColor, RenderSettings.fog ? 0.5f : 0f);
            fond.a = 1f;
            return fond;
        }

        /// <summary>
        /// Brouillard de guerre : sphère cache centrée sur la caméra miroir (même distance aux points de l'eau que la caméra
        /// du jeu), de rayon d + PorteeBrouillard, d = plus petite distance caméra → bord d'une flaque posée, moins 2 blocs ;
        /// sur une couche que la caméra de reflet dessine, de la couleur du fond.
        /// </summary>
        static void PlacerCache(Vector3 camJeu, int masque, Color fond)
        {
            float d = float.MaxValue;
            for (int s = 0; s < _nb; s++)
            {
                float e = _pEtir[s];
                float ext = _pRayon[s] * Halo * Mathf.Max(e, 1f / e);
                float ds = Vector3.Distance(camJeu, _pPos[s]) - ext - MargeCache;
                if (ds < d) d = ds;
            }
            if (d == float.MaxValue || d < 0f) d = 0f;
            float rayon = d + PorteeBrouillard;
            Transform t = _goCache.transform;
            t.position = new Vector3(camJeu.x, 2f * _planY - camJeu.y, camJeu.z);
            t.localScale = new Vector3(2f * rayon, 2f * rayon, 2f * rayon);   // maillage de rayon 0,5
            int couche = 0;
            while (couche < 31 && (masque & (1 << couche)) == 0) couche++;
            if (_goCache.layer != couche) _goCache.layer = couche;
            if (_matCache.HasProperty("_TintColor")) _matCache.SetColor("_TintColor", new Color(fond.r * 0.5f, fond.g * 0.5f, fond.b * 0.5f, 0.5f));
            else _matCache.color = fond;
        }

        /// <summary>
        /// Temps processeur du rendu (Stopwatch : le travail de la carte graphique n'est pas compté, d'où aussi la coupure
        /// sous 25 images/s) : intervalle entre deux rendus, coupure au-delà de 8 ms pendant 10 s, bilan toutes les 5 min.
        /// </summary>
        static void Budget(float ms)
        {
            _moyMs = _rendusBilan == 0 && _moyMs <= 0f ? ms : _moyMs * 0.9f + ms * 0.1f;
            _rendusBilan++;
            _sommeBilan += ms;
            if (ms > _maxBilan) _maxBilan = ms;
            _intervalle = _moyMs > BudgetMs * 1.7f ? 4 : (_moyMs > BudgetMs || _moyImage > 1f / 30f) ? 3 : 2;
            if (_moyMs > LimiteMs)
            {
                _tempsDepasse += Mathf.Max(_moyImage * _intervalle, 0.01f);
                if (_tempsDepasse >= DureeLimite && !_coupe)
                    Couper(string.Format("budget dépassé : {0:0.0} ms de temps processeur par rendu en moyenne pendant {1:0} s",
                        _moyMs, DureeLimite));
            }
            else _tempsDepasse = 0f;
            float reel = Time.realtimeSinceStartup;
            if (_debutBilan <= 0f) _debutBilan = reel;
            if (reel - _debutBilan >= PeriodeBilan) Bilan(reel);
        }

        static void Bilan(float reel)
        {
            if (_rendusBilan > 0)
                Plugin.Log.LogInfo(string.Format("[Météo] flaques : reflet réel, {0} rendu(s) en {1:0} min, {2:0.00} ms de temps processeur " +
                    "en moyenne ({3:0.00} au plus), une image sur {4}, en moyenne {5:0.0} flaque(s) en reflet et {6:0.0} en repli{7}, " +
                    "texture {8} × {9}, jeu à {10:0} images/s.",
                    _rendusBilan, (reel - _debutBilan) / 60f, _sommeBilan / _rendusBilan, _maxBilan, _intervalle,
                    _passesBilan > 0 ? (double)_refletBilan / _passesBilan : 0.0, _passesBilan > 0 ? (double)_repliBilan / _passesBilan : 0.0,
                    MeteoVision.Restreint ? " (brouillard de guerre : portée " + PorteeBrouillard.ToString("0") + " blocs)" : "",
                    _rt != null ? _rt.width : 0, _rt != null ? _rt.height : 0, 1f / Mathf.Max(_moyImage, 0.001f)));
            _debutBilan = reel;
            _rendusBilan = 0;
            _sommeBilan = 0;
            _maxBilan = 0f;
            _passesBilan = 0; _refletBilan = 0; _repliBilan = 0;
        }

        /// <summary>UV (position à l'écran de la caméra de reflet, ondulée) et couleur (Fresnel par sommet) des flaques posées.</summary>
        static void MettreUvCouleurs()
        {
            Matrix4x4 m = _vp;
            Vector3 cam = _posRendu;
            float t = Time.time;
            float amp = 0.0015f + 0.005f * _brouille;          // en fraction de l'écran
            float force = Mathf.Clamp01(_force);
            float attenue = 1f - 0.3f * _brouille;             // surface brouillée sous la pluie
            for (int s = 0; s < _nb; s++)
            {
                int b = s * ParFlaque;
                for (int j = 0; j < ParFlaque; j++)
                {
                    int i = b + j;
                    Vector3 v = _v[i];
                    int anneau = j == 0 ? 0 : (j - 1) / N;      // 0 : centre et eau, 1 : bord de l'eau, 2 : halo
                    float w = m.m30 * v.x + m.m31 * v.y + m.m32 * v.z + m.m33;
                    if (w < 1e-4f) w = 1e-4f;
                    float u = 0.5f + 0.5f * (m.m00 * v.x + m.m01 * v.y + m.m02 * v.z + m.m03) / w;
                    float vv = 0.5f + 0.5f * (m.m10 * v.x + m.m11 * v.y + m.m12 * v.z + m.m13) / w;
                    if (anneau < 2)
                    {
                        u += amp * Mathf.Sin(t * 2.1f + v.x * 2.3f + v.z * 1.7f);
                        vv += amp * Mathf.Sin(t * 1.7f + v.z * 2.9f - v.x * 1.3f);
                    }
                    _uv[i] = new Vector2(u, vv);
                    if (anneau == 2) { _c[i] = new Color32(0, 0, 0, 0); continue; }
                    if (anneau == 1)
                    {
                        _c[i] = new Color32(0, 0, 0, (byte)(255f * Mathf.Clamp01(AlphaBord * force)));
                        continue;
                    }
                    // Fresnel : cos de l'angle entre la verticale et la direction de la caméra
                    float dx = cam.x - v.x, dy = cam.y - v.y, dz = cam.z - v.z;
                    float d = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
                    float cosA = d > 1e-3f ? Mathf.Clamp01(dy / d) : 1f;
                    float g = 1f - cosA;
                    float f = (FMin + (FMax - FMin) * g * g) * attenue;
                    // mélange alpha : sortie = a × couleur × reflet + (1 − a) × sol ; a = 1 − (1 − F) × 0,7, couleur = F / a
                    float a = 1f - (1f - f) * SolSousEau;
                    float col = f / a;
                    _c[i] = new Color32((byte)(255f * Mathf.Clamp01(col * TeinteEau.r)), (byte)(255f * Mathf.Clamp01(col * TeinteEau.g)),
                        (byte)(255f * Mathf.Clamp01(col * TeinteEau.b)), (byte)(255f * Mathf.Clamp01(a * force)));
                }
            }
            _mesh.uv = _uv;
            _mesh.colors32 = _c;
        }

        // ------------------------------------------------------------------ création, libération
        static bool Creer()
        {
            if (_rate) return false;
            try
            {
                Camera jeu = MeteoRendu.CameraJeu;
                if (jeu == null) return false;   // caméra pas encore trouvée : nouvel essai au passage suivant (rendu de repli d'ici là)
                Shader sh = Shader();
                if (sh == null) return false;
                if (SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB565)) _format = RenderTextureFormat.RGB565;
                else if (SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float)) _format = RenderTextureFormat.RGB111110Float;
                else
                {
                    _rate = true;
                    _raisonRate = "création impossible (pas de format de texture sans alpha)";
                    return false;
                }
                Couches(jeu);

                _goCam = new GameObject("CsrMeteoFlaquesCamera");
                _goCam.hideFlags = HideFlags.DontSave;
                UnityEngine.Object.DontDestroyOnLoad(_goCam);
                _cam = _goCam.AddComponent<Camera>();
                _cam.enabled = false;
                _cam.renderingPath = RenderingPath.Forward;
                _cam.allowHDR = false;
                _cam.allowMSAA = false;
                _cam.useOcclusionCulling = false;
                _cam.depthTextureMode = DepthTextureMode.None;
                _cam.clearFlags = CameraClearFlags.SolidColor;

                if (_tri == null)
                {
                    _tri = new int[Max * 5 * N * 3];
                    int t = 0;
                    for (int s = 0; s < Max; s++)
                    {
                        int b = s * ParFlaque, a = b + 1, bo = b + 1 + N, h = b + 1 + 2 * N;
                        for (int k = 0; k < N; k++)
                        {
                            int k2 = (k + 1) % N;
                            _tri[t++] = b; _tri[t++] = a + k2; _tri[t++] = a + k;
                            _tri[t++] = a + k; _tri[t++] = a + k2; _tri[t++] = bo + k2;
                            _tri[t++] = a + k; _tri[t++] = bo + k2; _tri[t++] = bo + k;
                            _tri[t++] = bo + k; _tri[t++] = bo + k2; _tri[t++] = h + k2;
                            _tri[t++] = bo + k; _tri[t++] = h + k2; _tri[t++] = h + k;
                        }
                    }
                }
                for (int i = 0; i < Sommets; i++) { _v[i] = Vector3.zero; _uv[i] = Vector2.zero; _c[i] = new Color32(0, 0, 0, 0); }
                for (int s = 0; s < Max; s++) _formeOk[s] = false;
                _mesh = new Mesh();
                _mesh.name = "CsrMeteoFlaquesEau";
                _mesh.hideFlags = HideFlags.DontSave;
                _mesh.MarkDynamic();
                _mesh.vertices = _v;
                _mesh.uv = _uv;
                _mesh.colors32 = _c;
                _mesh.triangles = _tri;

                _mat = new Material(sh);
                _mat.name = "CsrMeteoFlaquesEau";
                _mat.hideFlags = HideFlags.DontSave;
                _mat.renderQueue = 2990;   // avant les anneaux de pluie et les autres transparents
                if (_mat.HasProperty("_Color")) _mat.SetColor("_Color", Color.white);
                if (_mat.HasProperty("_TintColor")) _mat.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
                if (_mat.HasProperty("_InvFade")) _mat.SetFloat("_InvFade", 3f);

                _goEau = new GameObject("CsrMeteoFlaquesEau");
                _goEau.hideFlags = HideFlags.DontSave;
                UnityEngine.Object.DontDestroyOnLoad(_goEau);
                _goEau.AddComponent<MeshFilter>().sharedMesh = _mesh;
                _rendu = _goEau.AddComponent<MeshRenderer>();
                _rendu.sharedMaterial = _mat;
                _rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _rendu.receiveShadows = false;
                _rendu.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                _rendu.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                _rendu.enabled = false;
                CreerCache(sh);

                Camera.onPreCull += _rappel;
                _abonne = true;
                _pret = true;
                _rendu1 = false;
                _nb = 0; _nbPrec = 0;
                _compteur = 1000;
                _intervalle = 2;
                _moyMs = 0f; _tempsDepasse = 0f; _tempsLent = 0f;
                _debutBilan = Time.realtimeSinceStartup; _rendusBilan = 0; _sommeBilan = 0; _maxBilan = 0f;
                _passesBilan = 0; _refletBilan = 0; _repliBilan = 0;
                int w = Mathf.Clamp(Mathf.Max(64, Screen.width) / 4, 64, LargeurMax);
                int h2 = Mathf.Max(32, Mathf.RoundToInt(w * (float)Mathf.Max(64, Screen.height) / Mathf.Max(64, Screen.width)));
                _messagePret = string.Format("[Météo] flaques : rendu prêt, reflet réel {0} × {1} ({2}, Forward sans ombres ni " +
                    "post-traitement, une image sur 2 à 4 selon le coût ; maillage {3}, {4} sommets au plus ; fond {5}) ; couches " +
                    "reflétées : {6} ; les flaques à une autre hauteur gardent le rendu de repli.", w, h2, _format, sh.name, Sommets,
                    jeu.clearFlags == CameraClearFlags.Skybox && RenderSettings.skybox != null ? "skybox du jeu" : "couleur du ciel",
                    _couches);
                return true;
            }
            catch (Exception e)
            {
                _rate = true;
                _raisonRate = "création impossible : " + e.GetType().Name + " : " + e.Message;
                Plugin.Log.LogWarning("[Météo] flaques : reflet réel impossible (" + _raisonRate + "), rendu de repli.");
                Liberer();
                return false;
            }
        }

        /// <summary>
        /// Sphère cache du brouillard de guerre : maillage copié de la sphère primitive (facettes à l'intérieur du rayon : cache
        /// un peu plus proche, donc plus prudent), couleurs de sommet blanches, même shader que l'eau, file 4000. Échec :
        /// reflet sans brouillard seulement (journal).
        /// </summary>
        static void CreerCache(Shader sh)
        {
            _cacheOk = false;
            GameObject prim = null;
            try
            {
                prim = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Mesh src = prim.GetComponent<MeshFilter>().sharedMesh;
                _meshCache = new Mesh();
                _meshCache.name = "CsrMeteoFlaquesCache";
                _meshCache.hideFlags = HideFlags.DontSave;
                _meshCache.vertices = src.vertices;
                Color32[] blanc = new Color32[src.vertexCount];
                for (int i = 0; i < blanc.Length; i++) blanc[i] = new Color32(255, 255, 255, 255);
                _meshCache.colors32 = blanc;
                _meshCache.triangles = src.triangles;
                _meshCache.RecalculateBounds();
                UnityEngine.Object.DestroyImmediate(prim);   // collider compris, tout de suite
                prim = null;

                _matCache = new Material(sh);
                _matCache.name = "CsrMeteoFlaquesCache";
                _matCache.hideFlags = HideFlags.DontSave;
                _matCache.renderQueue = 4000;   // après le ciel, les opaques et les transparents
                _goCache = new GameObject("CsrMeteoFlaquesCache");
                _goCache.hideFlags = HideFlags.DontSave;
                UnityEngine.Object.DontDestroyOnLoad(_goCache);
                _goCache.AddComponent<MeshFilter>().sharedMesh = _meshCache;
                _renduCache = _goCache.AddComponent<MeshRenderer>();
                _renduCache.sharedMaterial = _matCache;
                _renduCache.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _renduCache.receiveShadows = false;
                _renduCache.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                _renduCache.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                _renduCache.enabled = false;
                _cacheOk = true;
            }
            catch (Exception e)
            {
                if (prim != null) UnityEngine.Object.DestroyImmediate(prim);
                Plugin.Log.LogWarning("[Météo] flaques : sphère cache impossible (" + e.GetType().Name + " : " + e.Message +
                    ") : pas de reflet réel avec le brouillard de guerre.");
                LibererCache();
            }
        }

        static void LibererCache()
        {
            _cacheOk = false;
            try
            {
                if (_goCache != null) UnityEngine.Object.Destroy(_goCache);
                if (_meshCache != null) UnityEngine.Object.Destroy(_meshCache);
                if (_matCache != null) UnityEngine.Object.Destroy(_matCache);
            }
            catch (Exception e) { Meteo.Erreur("sphère cache des flaques", e); }
            _goCache = null; _meshCache = null; _matCache = null; _renduCache = null;
        }

        /// <summary>Couches reflétées : celles de la caméra du jeu, moins l'interface et les personnages (par leur nom).</summary>
        static void Couches(Camera jeu)
        {
            _exclu = 0;
            var noms = new System.Text.StringBuilder();
            var retires = new System.Text.StringBuilder();
            for (int l = 0; l < 32; l++)
            {
                if ((jeu.cullingMask & (1 << l)) == 0) continue;
                string nom = LayerMask.LayerToName(l);
                if (string.IsNullOrEmpty(nom)) nom = "n° " + l;
                string bas = nom.ToLowerInvariant();
                bool retire = bas == "ui" || bas.Contains("interface") || bas.Contains("character") || bas.Contains("bricktron")
                    || bas.Contains("unit") || bas.Contains("personnage");
                var sb = retire ? retires : noms;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(nom).Append(" (").Append(l).Append(')');
                if (retire) _exclu |= 1 << l;
            }
            _couches = (noms.Length > 0 ? noms.ToString() : "aucune") + " ; retirées : " + (retires.Length > 0 ? retires.ToString() : "aucune");
        }

        /// <summary>Caméra, texture, maillage et matériau détruits, abonnement retiré (repli, arrêt, changement de scène).</summary>
        static void Liberer()
        {
            if (_abonne) { try { Camera.onPreCull -= _rappel; } catch { } _abonne = false; }
            _pret = false;
            _rendu1 = false;
            _nb = 0; _nbPrec = 0; _nbPose = 0;
            try
            {
                if (_cam != null) _cam.targetTexture = null;
                if (_rt != null) { _rt.Release(); UnityEngine.Object.Destroy(_rt); }
                if (_goCam != null) UnityEngine.Object.Destroy(_goCam);
                if (_goEau != null) UnityEngine.Object.Destroy(_goEau);
                if (_mesh != null) UnityEngine.Object.Destroy(_mesh);
                if (_mat != null) UnityEngine.Object.Destroy(_mat);
            }
            catch (Exception e) { Meteo.Erreur("reflet des flaques", e); }
            LibererCache();
            _rt = null; _goCam = null; _cam = null; _goEau = null; _mesh = null; _mat = null; _rendu = null;
        }

        /// <summary>Arrêt de la météo, changement de scène ou plugin détruit : tout est libéré, bilan écrit, budget remis à zéro.</summary>
        internal static void Detruire(string raison)
        {
            if (_pret && _rendusBilan > 0) Bilan(Time.realtimeSinceStartup);
            Liberer();
            _coupe = false;
            _raisonCoupe = null;
            _dernierEtat = null;
            _etatBrouillard = -1;
        }
    }
}

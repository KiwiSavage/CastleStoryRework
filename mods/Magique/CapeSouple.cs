// Cape souple du mage bâtisseur (retour de l'utilisateur du 18/12, capture de 19:11 : « la cape mérite un peu de
// souplesse, mouvements calculés en fonction du bricktron, et qu'on ne voie pas le dos à travers »).
//
// Avant : plaque plate et rigide, plus étroite que le dos, posée à 0,27 derrière l'os Spine ; le dos rond du
// Bricktron (surtout le bas) la traversait, d'où le « V » jaune au milieu de la cape.
//
// Maintenant :
//   - maillage propre en grille (Colonnes × Rangees points), double face (chaque triangle doublé, sommets séparés,
//     normales opposées), plus large que le dos et bombé autour d'un profil simplifié du corps (ellipse dont les
//     demi-axes grandissent du cou vers le bassin) ;
//   - la rangée du haut suit le repère de la cape (rattaché à l'os Spine : animations, rotations) ; les autres rangées
//     suivent une simulation de Verlet légère : inertie amortie par l'air (la cape traîne derrière quand il marche ou
//     tourne), gravité, longueur des segments conservée, rappel vers la forme de repos (plus fort si SouplesseCape
//     est bas : 0 = rigide), et aucun point à l'intérieur du profil du corps ni devant l'axe du dos ;
//   - simulation dans LateUpdate (après l'animation), seulement si la cape est portée, visible (renderer.isVisible) et
//     à moins de 60 m de la caméra ; sinon forme de repos. Aucune allocation par image : tableaux réutilisés, maillage
//     propre à chaque cape créé une fois, normales recalculées une image sur deux, bornes fixes.
// Pas de vent de Météo : le plugin Météo est autonome et n'expose rien sans dépendance (point laissé de côté).
using System;
using UnityEngine;

namespace CastleStoryRework.Magique
{
    public class CsrCapeSouple : MonoBehaviour
    {
        internal const int Colonnes = 6, Rangees = 8, Points = Colonnes * Rangees;
        const float Haut = 0.10f, Longueur = 0.65f;          // forme d'origine du pan : de +0,10 à -0,55 (étirée par le repère)
        const float DemiLargeurHaut = 0.26f, DemiLargeurBas = 0.46f;
        const float ProfondeurHaut = 0.20f, ProfondeurBas = 0.40f;   // demi-axe « dos » du profil du corps (axe → dos)
        const float LargeurCorps = 1.25f;                    // demi-axe latéral = profondeur × 1,25 (Bricktron plus large que profond)
        const float Marge = 0.04f;                           // distance minimale au dos
        const float DistanceMax = 60f;

        // forme de repos en coordonnées du repère (axe du dos en z = +CapeDerriere), commune à toutes les capes
        static Vector3[] _repos;
        static int[] _triangles;
        static float _cameraImage = -1f;
        static Camera _camera;
        static bool _journal;

        [NonSerialized] internal bool Portee;                // posée sur un porteur (Poser / Restaurer)
        [NonSerialized] Vector3[] _p, _avant, _reposMonde, _sommets;
        [NonSerialized] Mesh _mesh;
        [NonSerialized] MeshFilter _mf;
        [NonSerialized] Renderer _rendu;
        [NonSerialized] bool _auRepos, _reinit = true;
        [NonSerialized] int _image;

        static float Profondeur(float t) { return Mathf.Lerp(ProfondeurHaut, ProfondeurBas, Mathf.Min(1f, t * 1.6f)) + Marge; }

        static void Preparer()
        {
            if (_repos != null) return;
            float cd = MageBatisseur.CapeDerriere;
            _repos = new Vector3[Points];
            for (int r = 0; r < Rangees; r++)
            {
                float t = r / (float)(Rangees - 1);
                float y = Haut - Longueur * t;
                float dl = Mathf.Lerp(DemiLargeurHaut, DemiLargeurBas, t);
                float rz = Profondeur(t), rx = rz * LargeurCorps;
                for (int c = 0; c < Colonnes; c++)
                {
                    float u = c / (float)(Colonnes - 1) * 2f - 1f;
                    float x = u * dl;
                    float q = x / rx;
                    float z = cd - rz * Mathf.Sqrt(Mathf.Max(0f, 1f - q * q));   // bombé : épouse le profil du dos
                    _repos[r * Colonnes + c] = new Vector3(x, y, z);
                }
            }
            int quads = (Colonnes - 1) * (Rangees - 1);
            _triangles = new int[quads * 12];
            int k = 0;
            for (int r = 0; r < Rangees - 1; r++)
                for (int c = 0; c < Colonnes - 1; c++)
                {
                    int a = r * Colonnes + c, b = a + 1, d = a + Colonnes, e = d + 1;
                    // face extérieure (vers -z, l'arrière du porteur)
                    _triangles[k++] = a; _triangles[k++] = b; _triangles[k++] = d;
                    _triangles[k++] = b; _triangles[k++] = e; _triangles[k++] = d;
                    // face intérieure : sommets doublés (indices + Points), ordre inversé
                    _triangles[k++] = a + Points; _triangles[k++] = d + Points; _triangles[k++] = b + Points;
                    _triangles[k++] = b + Points; _triangles[k++] = d + Points; _triangles[k++] = e + Points;
                }
        }

        // maillage de repos, partagé par le modèle (une cape posée en fait sa propre copie)
        internal static Mesh Construire()
        {
            Preparer();
            var v = new Vector3[Points * 2];
            for (int i = 0; i < Points; i++) { v[i] = _repos[i]; v[i + Points] = _repos[i]; }
            var m = new Mesh { name = "CsrCapePan" };
            m.vertices = v;
            m.triangles = _triangles;
            m.RecalculateNormals();
            m.bounds = new Bounds(new Vector3(0f, -0.3f, 0f), new Vector3(2f, 2.4f, 2f));
            if (!_journal)
            {
                _journal = true;
                Plugin.Log.LogInfo("[Mage] cape souple : grille de " + Colonnes + " × " + Rangees + " = " + Points + " points, " + (Points * 2) +
                                   " sommets (double face : triangles doublés, normales opposées) ; profil du dos " + ProfondeurHaut.ToString("0.00") +
                                   " → " + ProfondeurBas.ToString("0.00") + " (+ " + Marge.ToString("0.00") + "), largeur " + (DemiLargeurHaut * 2f).ToString("0.00") +
                                   " → " + (DemiLargeurBas * 2f).ToString("0.00") + " (relevé unique).");
            }
            return m;
        }

        void OnDestroy() { if (_mesh != null) Destroy(_mesh); }
        void OnEnable() { _reinit = true; }

        bool Initialiser()
        {
            if (_p != null) return _mf != null;
            Preparer();
            _p = new Vector3[Points]; _avant = new Vector3[Points]; _reposMonde = new Vector3[Points]; _sommets = new Vector3[Points * 2];
            _mf = GetComponent<MeshFilter>();
            _rendu = GetComponent<Renderer>();
            if (_mf == null) return false;
            _mesh = Construire();
            _mesh.MarkDynamic();
            _mf.sharedMesh = _mesh;
            return true;
        }

        void LateUpdate()
        {
            if (!Initialiser()) return;
            Transform rep = transform.parent;
            if (rep == null) return;
            float s = Plugin.MageSouplesseCape != null ? Mathf.Clamp01(Plugin.MageSouplesseCape.Value) : 0.6f;
            bool simuler = Portee && s > 0.001f && _rendu != null && _rendu.isVisible && Proche(rep.position);
            if (!simuler)
            {
                if (!_auRepos) { Repos(); _auRepos = true; }
                _reinit = true;
                return;
            }
            _auRepos = false;
            for (int i = 0; i < Points; i++) _reposMonde[i] = rep.TransformPoint(_repos[i]);
            if (_reinit)
            {
                _reinit = false;
                for (int i = 0; i < Points; i++) { _p[i] = _reposMonde[i]; _avant[i] = _reposMonde[i]; }
            }
            // téléportation (portail, chargement) : repartir de la forme de repos
            if ((_p[0] - _reposMonde[0]).sqrMagnitude > 4f)
                for (int i = 0; i < Points; i++) { _p[i] = _reposMonde[i]; _avant[i] = _reposMonde[i]; }

            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            if (dt <= 0f) return;
            float pas = dt * 60f;
            float garde = Mathf.Pow(Mathf.Lerp(0.80f, 0.93f, s), pas);        // amortissement par l'air
            float rappel = Mathf.Min(1f, Mathf.Lerp(0.30f, 0.025f, s) * pas);   // retour vers la forme de repos
            Vector3 gravite = new Vector3(0f, -9.8f * dt * dt, 0f);

            for (int c = 0; c < Colonnes; c++) { _p[c] = _reposMonde[c]; _avant[c] = _reposMonde[c]; }   // rangée du haut fixée
            for (int i = Colonnes; i < Points; i++)
            {
                Vector3 p = _p[i];
                Vector3 v = (p - _avant[i]) * garde;
                _avant[i] = p;
                p += v + gravite;
                float t = (i / Colonnes) / (float)(Rangees - 1);
                _p[i] = Vector3.Lerp(p, _reposMonde[i], rappel * (1f - 0.4f * t));   // le bas est plus libre que le haut
            }
            for (int it = 0; it < 2; it++)
            {
                for (int r = 1; r < Rangees; r++)
                {
                    for (int c = 0; c < Colonnes; c++)
                    {
                        // segment vertical : seul le point du bas bouge (chaîne pendue)
                        int i = r * Colonnes + c, h = i - Colonnes;
                        float l0 = (_reposMonde[i] - _reposMonde[h]).magnitude;
                        Vector3 d = _p[i] - _p[h];
                        float l = d.magnitude;
                        if (l > 1e-5f) _p[i] = _p[h] + d * (l0 / l);
                    }
                    for (int c = 0; c < Colonnes - 1; c++)
                    {
                        // largeur conservée : moitié chacun
                        int a = r * Colonnes + c, b = a + 1;
                        float l0 = (_reposMonde[b] - _reposMonde[a]).magnitude;
                        Vector3 d = _p[b] - _p[a];
                        float l = d.magnitude;
                        if (l > 1e-5f)
                        {
                            Vector3 corr = d * (0.5f * (l - l0) / l);
                            _p[a] += corr; _p[b] -= corr;
                        }
                    }
                }
                for (int i = Colonnes; i < Points; i++) _p[i] = HorsDuCorps(rep, _p[i]);
            }
            Ecrire();
        }

        // profil du corps dans le repère de la cape : jamais à l'intérieur de l'ellipse du dos, jamais devant l'axe
        static Vector3 HorsDuCorps(Transform rep, Vector3 monde)
        {
            Vector3 l = rep.InverseTransformPoint(monde);
            float cd = MageBatisseur.CapeDerriere;
            float t = Mathf.Clamp01((Haut - l.y) / Longueur);
            float rz = Profondeur(t), rx = rz * LargeurCorps;
            float dx = l.x / rx, dz = (l.z - cd) / rz;
            float n2 = dx * dx + dz * dz;
            bool change = false;
            if (n2 < 1f)
            {
                if (n2 < 1e-6f) { dx = 0f; dz = -1f; }
                else { float n = Mathf.Sqrt(n2); dx /= n; dz /= n; }
                l.x = dx * rx; l.z = cd + dz * rz;
                change = true;
            }
            if (l.z > cd) { l.z = cd; change = true; }
            return change ? rep.TransformPoint(l) : monde;
        }

        static bool Proche(Vector3 p)
        {
            float f = Time.frameCount;
            if (f != _cameraImage) { _cameraImage = f; _camera = Camera.main; }
            return _camera == null || (_camera.transform.position - p).sqrMagnitude < DistanceMax * DistanceMax;
        }

        void Repos()
        {
            for (int i = 0; i < Points; i++) { _sommets[i] = _repos[i]; _sommets[i + Points] = _repos[i]; }
            _mesh.vertices = _sommets;
            _mesh.RecalculateNormals();
        }

        void Ecrire()
        {
            Transform t = transform;
            for (int i = 0; i < Points; i++)
            {
                Vector3 v = t.InverseTransformPoint(_p[i]);
                _sommets[i] = v; _sommets[i + Points] = v;
            }
            _mesh.vertices = _sommets;
            if ((++_image & 1) == 0) _mesh.RecalculateNormals();
        }
    }
}

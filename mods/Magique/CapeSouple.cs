// Cape souple du mage bâtisseur (retour de l'utilisateur du 18/12, capture de 19:11 : « la cape mérite un peu de
// souplesse, mouvements calculés en fonction du bricktron, et qu'on ne voie pas le dos à travers »).
//
// Première version (19:11) : grille bombée autour d'un profil du dos ESTIMÉ (ellipse 0,20 → 0,40 derrière l'os
// Spine). Capture de 19:20 (« la cape passe à travers ») : tout le haut de la cape était dans le corps, on ne voyait
// qu'une jupe sombre des hanches aux cuisses. Le dos du Bricktron est bien plus rond que l'estimation.
//
// Maintenant le corps est MESURÉ :
//   - à la pose (MageBatisseur.Poser), les SkinnedMeshRenderer du corps du porteur (liés au squelette) sont cuits
//     une fois (BakeMesh, dans un maillage statique réutilisé), leurs sommets ramenés dans le repère de la cape
//     (origine sur l'axe de l'os Spine, à hauteur du cou, z vers l'avant du porteur) ;
//   - pour chaque rangée de la grille, la tranche de hauteur correspondante donne un profil polaire (rayon maximal
//     par secteur d'angle sur la moitié arrière, de -90° à +90°), plus l'extension arrière et la demi-largeur
//     (journal). Profil gardé en cache par type de corps (noms et tailles des maillages) : mesuré une seule fois ;
//   - forme de repos : la cape tombe de la partie la plus saillante (enveloppe cumulée du haut vers le bas) + 0,05 ;
//     rangée du haut au niveau de l'agrafe, qui épouse la courbe des épaules ; bas au bas des cuisses ;
//   - collision : profil réel de la rangée + 0,05 + marge d'animation (0,03 en haut, 0,10 en bas : le corps
//     s'anime, les jambes bougent sous le bassin), jamais devant l'axe ;
//   - repli si pas de maillage du corps ou mesure incohérente : ellipse large (0,45 au cou, 0,55 au milieu du dos)
//     et ligne de journal.
// Simulation (inchangée) : rangée du haut fixée au repère (rattaché à l'os Spine), Verlet amorti, gravité, longueurs
// conservées, rappel vers la forme de repos (SouplesseCape, 0 = rigide). Seulement si la cape est portée, visible et
// à moins de 60 m ; aucune allocation par image ; normales une image sur deux.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CastleStoryRework.Magique
{
    // profil du corps dans le repère de la cape, partagé par toutes les capes d'un même type de corps
    internal sealed class CsrProfilCape
    {
        internal float YBas;                       // y du bas de la cape (le haut est en 0, au niveau de l'agrafe)
        internal readonly float[] Repos = new float[CsrCapeSouple.Rangees * CsrCapeSouple.Secteurs];
        internal readonly float[] Choc = new float[CsrCapeSouple.Rangees * CsrCapeSouple.Secteurs];
        internal string Resume;                    // rangées mesurées, pour le journal de pose
    }

    public class CsrCapeSouple : MonoBehaviour
    {
        internal const int Colonnes = 7, Rangees = 10, Points = Colonnes * Rangees;
        internal const int Secteurs = 13;                    // de -90° à +90° (0° = droit derrière), pas de 15°
        const float AngleColonnes = 80f;                     // la cape enveloppe le dos jusqu'à 80° de chaque côté
        const float Marge = 0.05f;                           // distance au corps mesuré
        const float AnimHaut = 0.03f, AnimBas = 0.10f;       // marge d'animation ajoutée à la collision
        const float Evasement = 0.03f;                       // le bas s'écarte un peu (tombé du tissu)
        const float DistanceMax = 60f;

        static int[] _triangles;
        static float _cameraImage = -1f;
        static Camera _camera;
        static bool _journal;
        static Mesh _cuisson;                                // maillage de cuisson réutilisé par toutes les mesures
        static readonly List<Vector3> _locaux = new List<Vector3>(4096);
        static readonly Dictionary<string, CsrProfilCape> _profils = new Dictionary<string, CsrProfilCape>();
        static readonly HashSet<string> _journaux = new HashSet<string>();
        static CsrProfilCape _defaut;
        static readonly float[] _brut = new float[Rangees * Secteurs];

        [NonSerialized] internal bool Portee;                // posée sur un porteur (Poser / Restaurer)
        [NonSerialized] CsrProfilCape _profil;
        [NonSerialized] Vector3[] _repos, _p, _avant, _reposMonde, _sommets;
        [NonSerialized] Mesh _mesh;
        [NonSerialized] MeshFilter _mf;
        [NonSerialized] Renderer _rendu;
        [NonSerialized] bool _auRepos, _reinit = true;
        [NonSerialized] int _image;

        // ------------------------------------------------------------------ profil

        static float Anim(float t) { return Mathf.Lerp(AnimHaut, AnimBas, t); }

        // repli : ellipse large (0,45 au cou, 0,55 dès le milieu du dos), un peu plus large que profonde
        static CsrProfilCape Repli(float yBas)
        {
            var pr = new CsrProfilCape { YBas = yBas };
            for (int r = 0; r < Rangees; r++)
            {
                float t = r / (float)(Rangees - 1);
                float rz = Mathf.Lerp(0.45f, 0.55f, Mathf.Min(1f, t * 2f)), rx = rz * 1.15f;
                for (int s = 0; s < Secteurs; s++)
                {
                    float a = (s / (float)(Secteurs - 1) * 180f - 90f) * Mathf.Deg2Rad;
                    float sx = Mathf.Sin(a) / rx, cz = Mathf.Cos(a) / rz;
                    float rad = 1f / Mathf.Sqrt(sx * sx + cz * cz);
                    pr.Choc[r * Secteurs + s] = rad + Anim(t) - AnimHaut;
                    pr.Repos[r * Secteurs + s] = Mathf.Max(rad, pr.Choc[r * Secteurs + s]) + Evasement * t;
                }
            }
            pr.Resume = "repli 0,45 → 0,55, bas à y " + yBas.ToString("0.00");
            return pr;
        }

        static CsrProfilCape Defaut() { return _defaut ?? (_defaut = Repli(-0.95f)); }

        // Mesure à la pose. rep est déjà placé (origine sur l'axe du dos, à hauteur du cou, z = avant du porteur).
        // Rend le résumé pour la ligne de pose ; applique le profil à cette cape.
        // Relecture du 18/12 : la pose d'équipement peut être la pose de liaison (bras écartés, chargement de partie,
        // animation d'équipement). Seule la mesure faite au calage (definitif : Recaler, porteur immobile) est gardée
        // pour la session ; les autres sont provisoires et refaites à la pose suivante.
        internal string Mesurer(Transform porteur, Transform rep, Transform cou, Transform dos, Transform bassin, bool definitif)
        {
            CsrProfilCape pr = null;
            string cle = null, raison = null;
            bool enCache = false;
            try
            {
                SkinnedMeshRenderer[] smrs = porteur.GetComponentsInChildren<SkinnedMeshRenderer>(false);
                var corps = new List<SkinnedMeshRenderer>();
                for (int i = 0; i < smrs.Length; i++)
                {
                    SkinnedMeshRenderer m = smrs[i];
                    if (m == null || !m.enabled || m.sharedMesh == null) continue;
                    if (m.GetComponentInParent<CsrApparenceMage>() != null) continue;
                    if (dos != null && Array.IndexOf(m.bones, dos) < 0) continue;   // pas lié au squelette du porteur
                    corps.Add(m);
                }
                if (corps.Count == 0) raison = "aucun SkinnedMeshRenderer lié au squelette (" + smrs.Length + " trouvé(s))";
                else
                {
                    cle = "";
                    for (int i = 0; i < corps.Count; i++) cle += corps[i].sharedMesh.name + ":" + corps[i].sharedMesh.vertexCount + ";";
                    Vector3 e = porteur.lossyScale;
                    cle += "échelle " + e.x.ToString("0.00") + "/" + e.y.ToString("0.00") + "/" + e.z.ToString("0.00");
                    if (_profils.TryGetValue(cle, out pr)) enCache = true;
                    else
                    {
                        pr = Relever(corps, rep, bassin, out raison);
                        if (pr != null && definitif) _profils[cle] = pr;
                    }
                }
            }
            catch (Exception e) { raison = "exception " + e.GetType().Name + " : " + e.Message; pr = null; }

            if (pr == null)
            {
                float yBas = bassin != null ? rep.InverseTransformPoint(bassin.position).y - 0.30f : -0.95f;
                yBas = Mathf.Clamp(yBas, -1.6f, -0.45f);
                pr = Repli(yBas);
                if (_journaux.Add("repli:" + raison))
                    Plugin.Log.LogWarning("[Mage] cape : corps non mesuré (" + raison + "), profil de repli 0,45 au cou → 0,55 au milieu du dos, bas à y " +
                                          yBas.ToString("0.00") + " (relevé unique par raison).");
            }
            else if (enCache) { }
            else if (definitif)
            {
                if (_journaux.Add("profil:" + cle))
                    Plugin.Log.LogInfo("[Mage] cape : profil mesuré sur « " + cle + " », porteur immobile, gardé pour ce type de corps : " + pr.Resume + " (relevé unique par type de corps).");
            }
            else if (_journaux.Add("provisoire:" + cle))
                Plugin.Log.LogInfo("[Mage] cape : profil provisoire sur « " + cle + " » (pose d'équipement, remplacé au calage) : " + pr.Resume + " (relevé unique).");
            Appliquer(pr);
            if (raison != null) return "profil de repli";
            return enCache || definitif ? "profil mesuré" : "profil provisoire";
        }

        static bool EstBras(string nom)
        {
            if (string.IsNullOrEmpty(nom)) return false;
            string n = nom.ToLowerInvariant();
            return n.Contains("arm") || n.Contains("hand") || n.Contains("finger") || n.Contains("clavicle") ||
                   n.Contains("shoulder") || n.Contains("elbow") || n.Contains("wrist") || n.Contains("thumb");
        }

        static float AngleSecteur(int s) { return s / (float)(Secteurs - 1) * 180f - 90f; }

        static CsrProfilCape Relever(List<SkinnedMeshRenderer> corps, Transform rep, Transform bassin, out string raison)
        {
            raison = null;
            if (_cuisson == null) _cuisson = new Mesh { name = "CsrCapeCuisson" };
            _locaux.Clear();
            Matrix4x4 versRep = rep.worldToLocalMatrix;
            string echelles = "";
            for (int k = 0; k < corps.Count; k++)
            {
                SkinnedMeshRenderer m = corps[k];
                m.BakeMesh(_cuisson);
                Vector3[] v = _cuisson.vertices;
                Transform t = m.transform;
                // BakeMesh rend des sommets relatifs au transform du renderer ; selon la version d'Unity l'échelle y est
                // déjà appliquée ou non : on choisit la matrice qui ramène les sommets près de leurs os (poids > 0,6)
                Matrix4x4 avec = t.localToWorldMatrix, sans = Matrix4x4.TRS(t.position, t.rotation, Vector3.one);
                Matrix4x4 choisie = avec;
                Vector3 ls = t.lossyScale;
                bool unite = Mathf.Abs(ls.x - 1f) < 0.001f && Mathf.Abs(ls.y - 1f) < 0.001f && Mathf.Abs(ls.z - 1f) < 0.001f;
                float ecart = -1f;
                BoneWeight[] poids = null;
                try { poids = m.sharedMesh.boneWeights; } catch (Exception) { }
                Transform[] os = m.bones;
                if (poids != null && poids.Length == v.Length && os != null && os.Length > 0)
                {
                    float dA = 0f, dS = 0f; int n = 0;
                    for (int i = 0; i < v.Length; i += 3)
                    {
                        BoneWeight w = poids[i];
                        if (w.weight0 < 0.6f || w.boneIndex0 < 0 || w.boneIndex0 >= os.Length || os[w.boneIndex0] == null) continue;
                        Vector3 b = os[w.boneIndex0].position;
                        dA += (avec.MultiplyPoint3x4(v[i]) - b).magnitude;
                        dS += (sans.MultiplyPoint3x4(v[i]) - b).magnitude;
                        n++;
                    }
                    if (n > 0)
                    {
                        dA /= n; dS /= n;
                        if (!unite && dS < dA) choisie = sans;
                        ecart = Mathf.Min(dA, dS);
                    }
                }
                else if (!unite) choisie = sans;
                // sommets des bras ignorés (os principal : bras, avant-bras, main, doigts, clavicule, épaule) : en pose
                // de liaison ils gonfleraient les rangées du haut
                bool[] bras = null;
                if (poids != null && poids.Length == v.Length && os != null)
                {
                    bras = new bool[os.Length];
                    for (int b = 0; b < os.Length; b++) bras[b] = os[b] != null && EstBras(os[b].name);
                }
                if (ecart > 1.0f) { raison = "sommets cuits loin de leurs os (écart moyen " + ecart.ToString("0.00") + ")"; return null; }
                echelles += (unite ? "échelle 1" : (choisie == sans ? "sans échelle" : "avec échelle")) +
                            (ecart >= 0f ? ", écart aux os " + ecart.ToString("0.00") : ", poids illisibles") + " ; ";
                Matrix4x4 total = versRep * choisie;
                int ignores = 0;
                for (int i = 0; i < v.Length; i++)
                {
                    if (bras != null)
                    {
                        int b = poids[i].boneIndex0;
                        if (b >= 0 && b < bras.Length && bras[b]) { ignores++; continue; }
                    }
                    _locaux.Add(total.MultiplyPoint3x4(v[i]));
                }
                echelles += bras != null ? ignores + " sommet(s) des bras ignoré(s) ; " : "bras non filtrés (poids illisibles) ; ";
            }
            if (_locaux.Count < 50) { raison = "trop peu de sommets (" + _locaux.Count + ")"; return null; }

            float yMin = float.MaxValue, yMax = float.MinValue;
            for (int i = 0; i < _locaux.Count; i++) { float y = _locaux[i].y; if (y < yMin) yMin = y; if (y > yMax) yMax = y; }
            if (yMin > -0.3f || yMax < -0.05f) { raison = "corps hors du repère (y de " + yMin.ToString("0.00") + " à " + yMax.ToString("0.00") + ")"; return null; }
            // bas de la cape : bas des cuisses, à 55 % du trajet bassin → pieds
            float yBassin = bassin != null ? rep.InverseTransformPoint(bassin.position).y : yMin * 0.45f;
            float yBas = Mathf.Clamp(yBassin - 0.55f * (yBassin - yMin), -1.6f, -0.45f);
            float pasR = -yBas / (Rangees - 1);

            var pr = new CsrProfilCape { YBas = yBas };
            var resume = new System.Text.StringBuilder(echelles);
            resume.Append("bas à y ").Append(yBas.ToString("0.00")).Append(" (bassin ").Append(yBassin.ToString("0.00"))
                  .Append(", pieds ").Append(yMin.ToString("0.00")).Append(") ; rangées y/profondeur/demi-largeur :");
            for (int i = 0; i < _brut.Length; i++) _brut[i] = 0f;
            float sect = 180f / (Secteurs - 1);
            float profMaxBrut = 0f, demiMax = 0f;
            for (int r = 0; r < Rangees; r++)
            {
                float yr = -r * pasR;
                float haut = r == 0 ? 0.04f : pasR * 0.5f, bas = pasR * 0.5f;   // rangée du haut : pas la tête au-dessus de l'agrafe
                float prof = 0f, demi = 0f;
                for (int i = 0; i < _locaux.Count; i++)
                {
                    Vector3 l = _locaux[i];
                    if (l.y > yr + haut || l.y < yr - bas) continue;
                    float a = Mathf.Atan2(l.x, -l.z) * Mathf.Rad2Deg;
                    if (a < -90f - sect * 0.5f || a > 90f + sect * 0.5f) continue;   // moitié avant : ignorée
                    if (-l.z > prof) prof = -l.z;
                    if (Mathf.Abs(l.x) > demi) demi = Mathf.Abs(l.x);
                    int s = Mathf.Clamp(Mathf.RoundToInt((a + 90f) / sect), 0, Secteurs - 1);
                    float rad = Mathf.Sqrt(l.x * l.x + l.z * l.z);
                    if (rad > _brut[r * Secteurs + s]) _brut[r * Secteurs + s] = rad;
                }
                if (prof > profMaxBrut) profMaxBrut = prof;
                if (demi > demiMax) demiMax = demi;
                resume.Append(r == 0 ? " " : " | ").Append(yr.ToString("0.00")).Append('/').Append(prof.ToString("0.00")).Append('/').Append(demi.ToString("0.00"));
            }
            // garde-fou : un corps bien plus large que profond (bras restés dans la mesure) donne une cape en tente
            if (demiMax > 1.5f * profMaxBrut)
            {
                raison = "demi-largeur " + demiMax.ToString("0.00") + " > 1,5 × profondeur " + profMaxBrut.ToString("0.00");
                _locaux.Clear();
                return null;
            }
            // secteurs vides : voisins de la rangée, sinon rangée du dessus
            for (int r = 0; r < Rangees; r++)
                for (int s = 0; s < Secteurs; s++)
                {
                    int i = r * Secteurs + s;
                    if (_brut[i] > 0f) continue;
                    float g = 0f, d = 0f;
                    for (int k = s - 1; k >= 0 && g <= 0f; k--) g = _brut[r * Secteurs + k];
                    for (int k = s + 1; k < Secteurs && d <= 0f; k++) d = _brut[r * Secteurs + k];
                    float v = Mathf.Max(g, d);
                    if (v <= 0f && r > 0) v = _brut[i - Secteurs];
                    _brut[i] = v > 0f ? v : 0.3f;
                }
            // collision : profil réel + marge + animation ; repos : enveloppe cumulée du haut vers le bas (la cape tombe
            // de la partie la plus saillante, ne rentre pas sous les fesses), jamais en deçà de la collision
            float profMax = 0f;
            for (int s = 0; s < Secteurs; s++)
            {
                float cumul = 0f;
                for (int r = 0; r < Rangees; r++)
                {
                    float t = r / (float)(Rangees - 1);
                    int i = r * Secteurs + s;
                    cumul = Mathf.Max(cumul, _brut[i]);
                    pr.Choc[i] = _brut[i] + Marge + Anim(t);
                    pr.Repos[i] = Mathf.Max(cumul + Marge, pr.Choc[i]) + Evasement * t;
                    if (s == Secteurs / 2) profMax = Mathf.Max(profMax, pr.Repos[i]);
                }
            }
            resume.Append(" ; repos au centre ").Append(pr.Repos[Secteurs / 2].ToString("0.00")).Append(" (haut) → ")
                  .Append(profMax.ToString("0.00")).Append(" (max), marges ").Append(Marge.ToString("0.00")).Append(" + animation ")
                  .Append(AnimHaut.ToString("0.00")).Append(" → ").Append(AnimBas.ToString("0.00"));
            pr.Resume = resume.ToString();
            _locaux.Clear();
            return pr;
        }

        // rayon du profil (repos ou collision) à une rangée fractionnaire et un angle (degrés, 0 = derrière)
        static float Rayon(float[] tab, float fr, float angle)
        {
            fr = Mathf.Clamp(fr, 0f, Rangees - 1);
            float fs = Mathf.Clamp((angle + 90f) / 180f * (Secteurs - 1), 0f, Secteurs - 1);
            int r0 = Mathf.Min((int)fr, Rangees - 2), s0 = Mathf.Min((int)fs, Secteurs - 2);
            float tr = fr - r0, ts = fs - s0;
            int i = r0 * Secteurs + s0;
            float a = Mathf.Lerp(tab[i], tab[i + 1], ts), b = Mathf.Lerp(tab[i + Secteurs], tab[i + Secteurs + 1], ts);
            return Mathf.Lerp(a, b, tr);
        }

        void Appliquer(CsrProfilCape pr)
        {
            _profil = pr;
            if (_repos == null) _repos = new Vector3[Points];
            float pasR = -pr.YBas / (Rangees - 1);
            for (int r = 0; r < Rangees; r++)
                for (int c = 0; c < Colonnes; c++)
                {
                    float ang = (c / (float)(Colonnes - 1) * 2f - 1f) * AngleColonnes;
                    float rad = Rayon(pr.Repos, r, ang);
                    float a = ang * Mathf.Deg2Rad;
                    _repos[r * Colonnes + c] = new Vector3(Mathf.Sin(a) * rad, -r * pasR, -Mathf.Cos(a) * rad);
                }
            // agrafe (CsrCol, pavé centré en y 0,10, z 0,005) : au milieu de la rangée du haut, sur le tissu
            Transform rep = transform.parent;
            Transform col = rep != null ? rep.Find("CsrCol") : null;
            if (col != null) col.localPosition = new Vector3(0f, -0.10f, _repos[Colonnes / 2].z - 0.03f);
            _reinit = true; _auRepos = false;
            if (_mesh != null) { Repos(); _auRepos = !Portee; }
        }

        // ------------------------------------------------------------------ maillage

        static void Triangles()
        {
            if (_triangles != null) return;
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

        static Mesh Maillage(Vector3[] repos)
        {
            Triangles();
            var v = new Vector3[Points * 2];
            for (int i = 0; i < Points; i++) { v[i] = repos[i]; v[i + Points] = repos[i]; }
            var m = new Mesh { name = "CsrCapePan" };
            m.vertices = v;
            m.triangles = _triangles;
            m.RecalculateNormals();
            m.bounds = new Bounds(new Vector3(0f, -0.7f, 0f), new Vector3(3f, 3f, 3f));
            return m;
        }

        // maillage du modèle (profil de repli) ; une cape posée en fait sa propre copie, refaite au profil mesuré
        internal static Mesh Construire()
        {
            CsrProfilCape pr = Defaut();
            var repos = new Vector3[Points];
            float pasR = -pr.YBas / (Rangees - 1);
            for (int r = 0; r < Rangees; r++)
                for (int c = 0; c < Colonnes; c++)
                {
                    float ang = (c / (float)(Colonnes - 1) * 2f - 1f) * AngleColonnes, a = ang * Mathf.Deg2Rad;
                    float rad = Rayon(pr.Repos, r, ang);
                    repos[r * Colonnes + c] = new Vector3(Mathf.Sin(a) * rad, -r * pasR, -Mathf.Cos(a) * rad);
                }
            if (!_journal)
            {
                _journal = true;
                Plugin.Log.LogInfo("[Mage] cape souple : grille de " + Colonnes + " × " + Rangees + " = " + Points + " points, " + (Points * 2) +
                                   " sommets (double face) ; profil du corps mesuré à la pose (BakeMesh), " + Secteurs +
                                   " secteurs de -90° à +90°, marge " + Marge.ToString("0.00") + " + animation " + AnimHaut.ToString("0.00") +
                                   " → " + AnimBas.ToString("0.00") + " (relevé unique).");
            }
            return Maillage(repos);
        }

        void OnDestroy() { if (_mesh != null) Destroy(_mesh); }
        void OnEnable() { _reinit = true; }

        bool Initialiser()
        {
            if (_p != null) return _mf != null;
            if (_profil == null) Appliquer(Defaut());
            _p = new Vector3[Points]; _avant = new Vector3[Points]; _reposMonde = new Vector3[Points]; _sommets = new Vector3[Points * 2];
            _mf = GetComponent<MeshFilter>();
            _rendu = GetComponent<Renderer>();
            if (_mf == null) return false;
            _mesh = Maillage(_repos);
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

        // collision avec le profil mesuré (repère de la cape) : jamais à l'intérieur, jamais devant l'axe du dos
        Vector3 HorsDuCorps(Transform rep, Vector3 monde)
        {
            Vector3 l = rep.InverseTransformPoint(monde);
            float fr = l.y / _profil.YBas * (Rangees - 1);
            float angle = Mathf.Atan2(l.x, -l.z) * Mathf.Rad2Deg;
            bool change = false;
            if (l.z > 0f) { l.z = 0f; angle = l.x >= 0f ? 90f : -90f; change = true; }
            float rad = Rayon(_profil.Choc, fr, angle);
            float cur = Mathf.Sqrt(l.x * l.x + l.z * l.z);
            if (cur < rad)
            {
                if (cur < 1e-4f) { l.x = 0f; l.z = -rad; }
                else { float k = rad / cur; l.x *= k; l.z *= k; }
                change = true;
            }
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

// Miniatures de la fenêtre de la garde-robe : chaque chapeau, sac et l'écharpe rendus une fois par session à partir des
// modèles déjà chargés par Catalogue (fichiers du jeu de la machine du joueur, rien dans le dépôt).
//  - Rendu : objets temporaires sous une racine à y = -5000, sur un calque libre (aucun nom dans les réglages de Unity,
//    cherché de 31 à 8) ; Castle Story les nomme tous : calque 31 par défaut, l'isolement vient alors de l'espace
//    (rien d'autre à y = -5000, plans de coupe serrés autour de l'objet) et les lumières de la scène sont éteintes
//    pendant Render(). Caméra désactivée et lumière directionnelle limitées à ce calque, angle trois quarts (lacet 30°,
//    tangage 15°), cadrage sur les bounds ; RenderTexture carrée (ARGB32, profondeur 16) rendue deux fois, sur fond
//    noir puis blanc, pour retrouver la transparence ; copie dans une Texture2D gardée en cache. Tout est créé et
//    détruit dans la même image, avant le rendu des caméras du jeu.
//  - Netteté (20/12/2026) : rendu à trois fois la taille affichée en pixels (au moins 128), puis réduit par moyenne de
//    surface à la taille affichée exacte (Ressources.ReduireTableau) : anticrénelage par sur-échantillonnage, aucune
//    mipmap, image dessinée pixel pour pixel. La taille affichée vient de la fenêtre (Demander) ; si elle change
//    (autre résolution), les miniatures sont refaites à l'ouverture suivante. Silhouettes de repli réduites de même.
//  - Étalé : un objet (deux rendus) par image, seulement fenêtre ouverte ; rien n'est rendu tant qu'elle n'a pas été
//    ouverte. En attendant, ou en cas d'échec (shader absent, exception, rendu vide), silhouette de repli
//    (Ressources : repli_chapeau / repli_tete / repli_sac / repli_echarpe).
//  - Sacs du jeu : leurs modèles viennent des fabriques du jeu, vides à l'écran titre ; ils sont alors laissés en
//    silhouette et rendus à la prochaine ouverture en partie (Catalogue.AccessoireLisible).
//  - MiniaturesRendues = false : silhouettes seulement.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CastleStoryRework.Garderobe
{
    internal static class Miniatures
    {
        const int SurEchantillonnage = 3, RenduMinimum = 128, RenduMaximum = 512;
        static int _affichee = 52, _rendu = 156;   // taille affichée (pixels) et taille du rendu

        internal static int TailleAffichee { get { return _affichee; } }
        internal static int TailleRendu { get { return _rendu; } }
        const int CleAccessoire = 1000;          // clé = index du chapeau, ou 1000 + index de l'accessoire

        static readonly Dictionary<int, Texture2D> _faites = new Dictionary<int, Texture2D>();
        static readonly HashSet<int> _echecs = new HashSet<int>();
        static readonly List<int> _attente = new List<int>();
        static int _calque = -2;                 // -2 = pas encore cherché
        static bool _avertiEchec;
        static Texture2D _lectureBlanc;

        internal static int Cle(bool chapeau, int index) { return chapeau ? index : CleAccessoire + index; }

        /// <summary>Miniature rendue, ou silhouette de repli (ou null si l'image de repli manque aussi).</summary>
        internal static Texture Image(int cle)
        {
            Texture2D t;
            if (Plugin.MiniaturesRendues.Value && _faites.TryGetValue(cle, out t) && t != null) return t;
            return Repli(cle);
        }

        static Texture Repli(int cle)
        {
            if (cle >= CleAccessoire)
            {
                int i = cle - CleAccessoire;
                if (i > 0 && i < Catalogue.Accessoires.Length && Catalogue.Accessoires[i].Cle == "Scarf") return Ressources.Reduite("repli_echarpe_128", _affichee);
                return Ressources.Reduite("repli_sac_128", _affichee);
            }
            // index 5 à 10 : têtes de monstres et casques (vampire … extraterrestre)
            if (cle >= 5 && cle < Catalogue.Chapeaux.Length) return Ressources.Reduite("repli_tete_128", _affichee);
            return Ressources.Reduite("repli_chapeau_128", _affichee);
        }

        /// <summary>À l'ouverture de la fenêtre : taille affichée des vignettes (pixels), et file des miniatures pas
        /// encore faites (toutes, si la taille a changé).</summary>
        internal static void Demander(int affichee)
        {
            affichee = Mathf.Max(8, affichee);
            if (affichee != _affichee)
            {
                _affichee = affichee;
                foreach (var paire in _faites) if (paire.Value != null) UnityEngine.Object.Destroy(paire.Value);
                _faites.Clear();
            }
            _rendu = Mathf.Clamp(_affichee * SurEchantillonnage, RenduMinimum, RenduMaximum);
            if (!Plugin.MiniaturesRendues.Value) return;
            _attente.Clear();
            for (int i = 1; i < Catalogue.Chapeaux.Length; i++) Mettre(Cle(true, i));
            for (int i = 1; i < Catalogue.Accessoires.Length; i++) Mettre(Cle(false, i));
        }

        static void Mettre(int cle)
        {
            Texture2D t;
            if (_echecs.Contains(cle) || (_faites.TryGetValue(cle, out t) && t != null)) return;
            _attente.Add(cle);
        }

        /// <summary>Un objet par image, fenêtre ouverte seulement.</summary>
        internal static void Tick()
        {
            if (_attente.Count == 0) return;
            if (!GarderobeFenetre.Ouverte || !Plugin.MiniaturesRendues.Value) { _attente.Clear(); return; }
            int cle = _attente[_attente.Count - 1];
            _attente.RemoveAt(_attente.Count - 1);
            try { Rendre(cle); }
            catch (Exception e)
            {
                _echecs.Add(cle);
                if (!_avertiEchec)
                {
                    _avertiEchec = true;
                    Plugin.Log.LogWarning("[Garde-robe] miniature non rendue (silhouette à la place) : " + e.Message);
                }
            }
        }

        static void Rendre(int cle)
        {
            if (_calque == -2) _calque = CalqueLibre();

            // modèle : chapeau (maillage + matériau de couleur d'origine) ou arbre de maillages de l'accessoire
            Mesh maillage = null; Material materiau = null; ModeleVisuel modele = null;
            if (cle < CleAccessoire)
            {
                Catalogue.Chapeau c = Catalogue.ChapeauPret(cle);
                if (c == null) { _echecs.Add(cle); return; }   // retiré du catalogue : la fenêtre ne le montre plus
                maillage = c.Maillage;
                materiau = Catalogue.MateriauChapeau(cle, 0);
            }
            else
            {
                int i = cle - CleAccessoire;
                if (!Catalogue.AccessoireLisible(i)) return;  // écran titre : refait à la prochaine ouverture en partie
                Catalogue.Accessoire a = Catalogue.AccessoirePret(i);
                if (a == null || a.Modele == null) { _echecs.Add(cle); return; }
                modele = a.Modele;
            }

            GameObject racine = null, oeil = null, lampe = null;
            RenderTexture rt = null, actif = RenderTexture.active;
            // éclairage de la scène neutralisé pendant le rendu (ambiance, brouillard, soleil), remis dans le finally
            UnityEngine.Rendering.AmbientMode modeAmbiant = RenderSettings.ambientMode;
            Color ambiance = RenderSettings.ambientLight, equateur = RenderSettings.ambientEquatorColor, sol = RenderSettings.ambientGroundColor;
            UnityEngine.Rendering.SphericalHarmonicsL2 sonde = RenderSettings.ambientProbe;   // recalculée par Unity au passage en Flat
            bool brouillard = RenderSettings.fog;
            Light[] lumieres = null;
            bool[] allumees = null;
            try
            {
                racine = new GameObject("CsrGarderobeMiniature");
                racine.layer = _calque;
                racine.transform.position = new Vector3(0f, -5000f, 0f);
                if (maillage != null) Apparence.Objet("CsrGarderobeMiniatureMaillage", racine.transform, Matrix4x4.identity, maillage, materiau);
                else Apparence.AjouterNoeuds(racine.transform, modele);

                // cadrage sur l'ensemble des rendus
                Renderer[] rendus = racine.GetComponentsInChildren<Renderer>();
                if (rendus.Length == 0) throw new Exception("aucun rendu");
                Bounds b = rendus[0].bounds;
                for (int k = 1; k < rendus.Length; k++) b.Encapsulate(rendus[k].bounds);
                float rayon = Mathf.Max(b.extents.magnitude, 0.01f);

                const float champ = 25f;
                Quaternion vue = Quaternion.Euler(15f, 210f, 0f);   // regarde l'objet de face (+Z), lacet 30°, tangage 15°
                float distance = rayon / Mathf.Sin(champ * 0.5f * Mathf.Deg2Rad) * 1.02f;

                oeil = new GameObject("CsrGarderobeMiniatureCamera");
                oeil.transform.position = b.center - vue * Vector3.forward * distance;
                oeil.transform.rotation = vue;
                Camera cam = oeil.AddComponent<Camera>();
                cam.enabled = false;
                cam.cullingMask = 1 << _calque;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.fieldOfView = champ;
                cam.nearClipPlane = Mathf.Max(0.01f, distance - rayon * 1.1f);   // plans serrés : seul l'objet est vu
                cam.farClipPlane = distance + rayon * 1.1f;
                cam.allowHDR = false;
                cam.allowMSAA = false;
                cam.useOcclusionCulling = false;

                lampe = new GameObject("CsrGarderobeMiniatureLumiere");
                lampe.transform.rotation = Quaternion.Euler(35f, 160f, 0f);
                Light l = lampe.AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.1f;
                l.color = new Color(1f, 0.97f, 0.92f);
                l.cullingMask = 1 << _calque;
                l.shadows = LightShadows.None;

                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.62f, 0.62f, 0.62f);
                RenderSettings.fog = false;
                // lumières de la scène (soleil, lanternes, Météo) éteintes le temps des deux Render() : le calque peut être
                // partagé avec le jeu, seule la lumière temporaire éclaire l'objet
                lumieres = UnityEngine.Object.FindObjectsOfType<Light>();
                allumees = new bool[lumieres.Length];
                for (int k = 0; k < lumieres.Length; k++)
                {
                    allumees[k] = lumieres[k].enabled;
                    if (lumieres[k] != l) lumieres[k].enabled = false;
                }

                int taille = _rendu, finale = Mathf.Min(_affichee, taille);
                rt = RenderTexture.GetTemporary(taille, taille, 16, RenderTextureFormat.ARGB32);
                rt.filterMode = FilterMode.Bilinear;
                cam.targetTexture = rt;

                // fond blanc puis fond noir : alpha = 1 - (blanc - noir), couleur = noir / alpha
                cam.backgroundColor = new Color(1f, 1f, 1f, 0f);
                cam.Render();
                RenderTexture.active = rt;
                if (_lectureBlanc != null && _lectureBlanc.width != taille) { UnityEngine.Object.Destroy(_lectureBlanc); _lectureBlanc = null; }
                if (_lectureBlanc == null)
                    _lectureBlanc = new Texture2D(taille, taille, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontUnloadUnusedAsset };
                _lectureBlanc.ReadPixels(new Rect(0f, 0f, taille, taille), 0, 0, false);
                Color32[] blanc = _lectureBlanc.GetPixels32();

                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.Render();
                RenderTexture.active = rt;
                _lectureBlanc.ReadPixels(new Rect(0f, 0f, taille, taille), 0, 0, false);
                Color32[] noir = _lectureBlanc.GetPixels32();

                int visibles = 0;
                for (int p = 0; p < noir.Length; p++)
                {
                    Color32 n = noir[p], w = blanc[p];
                    int ecart = ((w.r - n.r) + (w.g - n.g) + (w.b - n.b)) / 3;
                    int a = Mathf.Clamp(255 - ecart, 0, 255);
                    if (a < 4) { noir[p] = new Color32(0, 0, 0, 0); continue; }
                    visibles++;
                    noir[p] = new Color32((byte)Mathf.Min(255, n.r * 255 / a), (byte)Mathf.Min(255, n.g * 255 / a),
                                          (byte)Mathf.Min(255, n.b * 255 / a), (byte)a);
                }
                if (visibles < 40) throw new Exception("rendu vide");
                // réduction à la taille affichée exacte (moyenne par surface) : anticrénelage, puis dessin pixel pour pixel
                Color32[] reduit = Ressources.ReduireTableau(noir, taille, finale);
                var image = new Texture2D(finale, finale, TextureFormat.RGBA32, false);
                image.SetPixels32(reduit);
                image.Apply(false, false);
                image.filterMode = FilterMode.Bilinear;
                image.name = "CsrGarderobeMiniature" + cle;
                image.wrapMode = TextureWrapMode.Clamp;
                image.hideFlags = HideFlags.DontUnloadUnusedAsset;
                _faites[cle] = image;
            }
            finally
            {
                RenderSettings.ambientMode = modeAmbiant;
                RenderSettings.ambientLight = ambiance;
                RenderSettings.ambientEquatorColor = equateur;
                RenderSettings.ambientGroundColor = sol;
                RenderSettings.ambientProbe = sonde;
                RenderSettings.fog = brouillard;
                if (lumieres != null)
                    for (int k = 0; k < lumieres.Length; k++)
                        if (lumieres[k] != null) lumieres[k].enabled = allumees[k];
                RenderTexture.active = actif;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                if (racine != null) UnityEngine.Object.DestroyImmediate(racine);
                if (oeil != null) UnityEngine.Object.DestroyImmediate(oeil);
                if (lampe != null) UnityEngine.Object.DestroyImmediate(lampe);
            }
        }

        static int CalqueLibre()
        {
            for (int i = 31; i >= 8; i--)
                if (string.IsNullOrEmpty(LayerMask.LayerToName(i)))
                {
                    Plugin.Log.LogInfo("[Garde-robe] miniatures rendues sur le calque libre " + i + ".");
                    return i;
                }
            // tous nommés (cas de Castle Story) : calque 31, isolé par la position et les plans de coupe de la caméra
            Plugin.Log.LogInfo("[Garde-robe] aucun calque libre : miniatures rendues sur le calque 31 (« " + LayerMask.LayerToName(31) +
                               " »), isolées par la position (y = -5000) et les plans de coupe.");
            return 31;
        }
    }
}

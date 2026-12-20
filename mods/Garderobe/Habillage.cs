// Habillage de la fenêtre de la garde-robe, du bouton du menu Échap et du bandeau (IMGUI), dans la palette du jeu :
// bois sombre, liserés dorés, parchemin pour les infobulles. Remplace les styles gris de Unity (GUI.skin).
//  - Police : prise au jeu à l'exécution, en mémoire : celle du bouton du menu titre copié (BoutonTitre), sinon la plus
//    employée par les textes uGUI chargés (Text.font, police dynamique seulement). Repli : police IMGUI par défaut.
//  - Fond des boutons : sprite du bouton du menu titre s'il est une image entière (pas une partie d'atlas), avec ses
//    bordures ; sinon (et pour tout le reste : panneaux, cartes, croix, barre de progression, défilement, infobulle)
//    textures dessinées ici dans le code, une fois, aux couleurs du jeu (aucun fichier du jeu copié).
//  - Ce qui a été trouvé et ce qui est en repli est écrit une fois au journal.
//  - Un GUISkin propre (copie du skin par défaut) est posé pendant le dessin de la fenêtre seulement (barre de
//    défilement), puis le skin d'avant est remis : les autres plugins (ConfigurationManager…) ne sont pas touchés.
// Rien n'est alloué par image : styles et textures faits une fois ; refaits seulement si la police du jeu apparaît après
// coup (premier dessin avant le chargement du menu titre, quelques essais espacés) ou si la hauteur de l'écran change.
// Netteté (20/12/2026, retour : « les éléments sont assez flous ») : plus aucune mise à l'échelle par GUI.matrix. Les
// styles sont faits à la taille réelle de l'écran (Echelle = hauteur / 1080, entre 0,75 et 2) : polices à leur taille en
// pixels, marges multipliées par l'échelle ; les textures dessinées ici le sont au facteur entier le plus proche
// (Facteur : 1, ou 2 en 4K), chaque texel recopié, et posées en 9 tranches (GUIStyle.border) sans être étirées sur leurs
// bords ; pas de mipmaps, Clamp.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CastleStoryRework.Garderobe
{
    internal static class Habillage
    {
        // palette (bois, or, parchemin)
        internal static readonly Color Or = new Color(1f, 0.85f, 0.3f), OrSombre = new Color(0.72f, 0.55f, 0.24f),
            Clair = new Color(0.95f, 0.93f, 0.88f), Encre = new Color(0.20f, 0.13f, 0.06f),
            TexteGris = new Color(0.58f, 0.53f, 0.45f), Survol = new Color(1f, 0.96f, 0.78f);

        static readonly Color Noir = new Color(0.05f, 0.035f, 0.02f, 1f), Transparent = new Color(0f, 0f, 0f, 0f);

        internal static Font Police;
        internal static int Version;          // change quand les styles doivent être refaits (police trouvée, écran changé)

        /// <summary>Échelle de l'interface : hauteur de l'écran / 1080, entre 0,75 et 2 (mise en page de référence en 1080 p).</summary>
        internal static float Echelle { get { return Mathf.Clamp(Screen.height / 1080f, 0.75f, 2f); } }
        /// <summary>Facteur entier des textures dessinées (bords nets) : 1 jusqu'à l'échelle 1,75 (exclue), 2 au-delà.
        /// Arrondi vers le bas (et non au plus proche) : à l'échelle 1,5, des bords ×2 (8 px de chaque côté) ne tiendraient
        /// plus dans le curseur de défilement (15 px de large).</summary>
        internal static int Facteur { get { return Mathf.Max(1, Mathf.FloorToInt(Echelle + 0.25f)); } }
        static float _echelleStyles = 1f;
        static int _facteurTextures;
        static readonly List<Texture2D> _dessinees = new List<Texture2D>();

        /// <summary>Taille n (pixels de référence) à l'échelle des styles en cours, arrondie.</summary>
        internal static int E(int n) { return n <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(n * _echelleStyles)); }
        static RectOffset Marges(int g, int d, int h, int b) { return new RectOffset(E(g), E(d), E(h), E(b)); }
        static RectOffset Bords(int n) { int f = _facteurTextures; return new RectOffset(n * f, n * f, n * f, n * f); }
        static bool _textures, _journalise, _policeCherchee;
        static int _essaisPolice;
        static float _prochainEssai;
        static string _originePolice = "repli (police IMGUI par défaut)", _origineBouton = "repli (texture dessinée)";

        internal static Texture2D Panneau, Carte, BoutonNormal, BoutonSurvol, BoutonAppui, BoutonGris, BoutonOr, BoutonOrSurvol,
            CroixSurvol, BarreFond, BarreRemplie, DefilFond, DefilCurseur, Parchemin, Bandeau;
        static Sprite _spriteJeu, _spriteRefuse;
        static RectOffset _bordJeu;
        static Texture2D _fondJeu, _fondJeuSurvol, _fondJeuAppui;  // copies lisibles du sprite du jeu : normal, éclairci, assombri
        const float AlphaMinimum = 0.15f;                          // en dessous (fond presque transparent) : fond dessiné
        static GUISkin _skin;

        // ------------------------------------------------------------------ police et sprite du jeu
        /// <summary>Appelé par BoutonTitre quand le bouton d'une colonne principale (celle de « Quitter ») est copié : sa
        /// police et son sprite servent. Le sprite n'est lu qu'une fois : les appels suivants ne changent plus rien (les
        /// sous-menus ont d'autres sprites ; sans cela, chaque aller-retour entre colonnes relirait la texture).</summary>
        internal static void DepuisBoutonDuJeu(Text texte, Image image)
        {
            bool change = false;
            if (_spriteJeu != null) image = null;
            if (texte != null && texte.font != null && texte.font.dynamic && Police != texte.font)
            {
                Police = texte.font;
                _originePolice = "jeu (police « " + Police.name + " » du bouton du menu titre)";
                change = true;
            }
            if (image != null && image.sprite != null && ImageEntiere(image.sprite) && _spriteJeu != image.sprite
                && _spriteRefuse != image.sprite)
            {
                float alpha;
                if (CopierFond(image.sprite.texture, out alpha))
                {
                    _spriteJeu = image.sprite;
                    Vector4 b = _spriteJeu.border;
                    _bordJeu = new RectOffset((int)b.x, (int)b.z, (int)b.w, (int)b.y);
                    _origineBouton = "jeu (sprite « " + _spriteJeu.name + " » du bouton du menu titre, survol et appui teintés)";
                    change = true;
                }
                else
                {
                    // une seule tentative par sprite : pas de relecture de la texture à chaque appel
                    _spriteRefuse = image.sprite;
                    _origineBouton = alpha >= 0f
                        ? "repli (texture dessinée : le sprite « " + image.sprite.name + " » est presque transparent, alpha moyen " + alpha.ToString("0.00") + ")"
                        : "repli (texture dessinée : le sprite « " + image.sprite.name + " » n'a pas pu être lu)";
                    change = _spriteJeu == null;
                }
            }
            else if (image != null && image.sprite != null && _spriteJeu == null)
                _origineBouton = "repli (texture dessinée : le sprite « " + image.sprite.name + " » du bouton du jeu est dans un atlas)";
            if (change) { Version++; _journalise = false; }
        }

        // Lit le sprite du jeu une fois (par une RenderTexture : la texture n'est pas lisible en mémoire), mesure son alpha
        // moyen et en tire trois fonds : tel quel, éclairci (survol) et assombri (appui). Faux si illisible ou trop transparent.
        static bool CopierFond(Texture2D source, out float alpha)
        {
            alpha = -1f;
            if (source == null) return false;
            RenderTexture rt = null, avant = RenderTexture.active;
            Texture2D lu = null;
            try
            {
                int w = source.width, h = source.height;
                rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                Graphics.Blit(source, rt);
                RenderTexture.active = rt;
                lu = new Texture2D(w, h, TextureFormat.RGBA32, false);
                lu.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                lu.Apply(false, false);
                Color32[] px = lu.GetPixels32();
                long somme = 0;
                for (int i = 0; i < px.Length; i++) somme += px[i].a;
                alpha = px.Length == 0 ? 0f : somme / (255f * px.Length);
                if (alpha < AlphaMinimum) return false;
                // anciennes copies détruites avant remplacement (aucune fuite si le sprite change)
                if (_fondJeu != null) UnityEngine.Object.Destroy(_fondJeu);
                if (_fondJeuSurvol != null) UnityEngine.Object.Destroy(_fondJeuSurvol);
                if (_fondJeuAppui != null) UnityEngine.Object.Destroy(_fondJeuAppui);
                _fondJeu = Teinte(px, w, h, "CsrGarderobeFondJeu", 1f);
                _fondJeuSurvol = Teinte(px, w, h, "CsrGarderobeFondJeuSurvol", 1.25f);
                _fondJeuAppui = Teinte(px, w, h, "CsrGarderobeFondJeuAppui", 0.75f);
                return true;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Garde-robe] Habillage : sprite du bouton du jeu illisible (fond dessiné) : " + e.Message);
                return false;
            }
            finally
            {
                RenderTexture.active = avant;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                if (lu != null) UnityEngine.Object.Destroy(lu);
            }
        }

        static Texture2D Teinte(Color32[] px, int w, int h, string nom, float k)
        {
            var c = new Color32[px.Length];
            for (int i = 0; i < px.Length; i++)
            {
                Color32 p = px[i];
                c[i] = new Color32((byte)Mathf.Min(255f, p.r * k), (byte)Mathf.Min(255f, p.g * k), (byte)Mathf.Min(255f, p.b * k), p.a);
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = nom };
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            t.hideFlags = HideFlags.HideAndDontSave;
            t.SetPixels32(c);
            t.Apply(false, true);
            return t;
        }

        static bool ImageEntiere(Sprite s)
        {
            try
            {
                if (s.packed || s.texture == null) return false;
                Rect r = s.rect;
                return Mathf.Approximately(r.width, s.texture.width) && Mathf.Approximately(r.height, s.texture.height);
            }
            catch { return false; }
        }

        // police la plus employée par les textes uGUI chargés ; quelques essais espacés si rien n'est encore chargé
        static void ChercherPolice()
        {
            if (Police != null) return;
            if (_policeCherchee && (_essaisPolice >= 6 || Time.realtimeSinceStartup < _prochainEssai)) return;
            _policeCherchee = true;
            _essaisPolice++;
            _prochainEssai = Time.realtimeSinceStartup + 3f;
            try
            {
                var compte = new Dictionary<Font, int>();
                Text[] textes = Resources.FindObjectsOfTypeAll<Text>();
                Font meilleure = null;
                int max = 0;
                for (int i = 0; i < textes.Length; i++)
                {
                    Font f = textes[i].font;
                    if (f == null || !f.dynamic || f.name == "Arial") continue;
                    int n;
                    compte.TryGetValue(f, out n);
                    compte[f] = ++n;
                    if (n > max) { max = n; meilleure = f; }
                }
                if (meilleure != null)
                {
                    Police = meilleure;
                    _originePolice = "jeu (police « " + meilleure.name + " », " + max + " textes de l'interface)";
                    Version++;
                    _journalise = false;
                }
            }
            catch (Exception e)
            {
                _essaisPolice = 99;
                Plugin.Log.LogWarning("[Garde-robe] police du jeu introuvable : " + e.Message);
            }
        }

        /// <summary>Appelé au début de chaque dessin (fenêtre, boutons, bandeau) : sans allocation une fois prêt.</summary>
        internal static void Preparer()
        {
            int f = Facteur;
            if (!_textures || f != _facteurTextures) { Dessiner(f); Version++; }
            float k = Echelle;
            if (k != _echelleStyles) { _echelleStyles = k; Version++; }
            if (Police == null) ChercherPolice();
            if (!_journalise && (Police != null || _essaisPolice >= 6))
            {
                _journalise = true;
                Plugin.Log.LogInfo("[Garde-robe] Habillage : police " + _originePolice + " ; fond des boutons " + _origineBouton +
                                   " ; panneaux, cartes, barre, défilement et infobulle dessinés dans le code.");
            }
        }

        // ------------------------------------------------------------------ textures dessinées
        static void Dessiner(int facteur)
        {
            _textures = true;
            _facteurTextures = facteur;
            for (int i = 0; i < _dessinees.Count; i++) if (_dessinees[i] != null) UnityEngine.Object.Destroy(_dessinees[i]);
            _dessinees.Clear();
            Color bois = new Color(0.17f, 0.115f, 0.07f, 0.97f), boisHaut = new Color(0.22f, 0.15f, 0.09f, 0.97f);
            Panneau = Cadree("Panneau", 48, Noir, new Color(0.80f, 0.62f, 0.27f), 2, new Color(1f, 0.86f, 0.48f), boisHaut, bois, true);
            Carte = Cadree("Carte", 32, new Color(0.22f, 0.22f, 0.22f), new Color(0.55f, 0.55f, 0.55f), 1, Color.white,
                           new Color(0.92f, 0.92f, 0.92f), new Color(0.70f, 0.70f, 0.70f), true);
            BoutonNormal = Cadree("Bouton", 32, Noir, OrSombre, 1, new Color(0.62f, 0.45f, 0.24f),
                                  new Color(0.42f, 0.28f, 0.15f), new Color(0.26f, 0.16f, 0.08f), true);
            BoutonSurvol = Cadree("BoutonSurvol", 32, Noir, new Color(0.96f, 0.78f, 0.36f), 1, new Color(0.80f, 0.60f, 0.32f),
                                  new Color(0.55f, 0.38f, 0.19f), new Color(0.36f, 0.23f, 0.11f), true);
            BoutonAppui = Cadree("BoutonAppui", 32, Noir, OrSombre, 1, new Color(0.15f, 0.09f, 0.04f),
                                 new Color(0.22f, 0.14f, 0.07f), new Color(0.32f, 0.21f, 0.11f), true);
            BoutonGris = Cadree("BoutonGris", 32, new Color(0.10f, 0.09f, 0.08f), new Color(0.36f, 0.33f, 0.28f), 1,
                                new Color(0.30f, 0.27f, 0.24f), new Color(0.24f, 0.21f, 0.19f), new Color(0.17f, 0.15f, 0.13f), true);
            BoutonOr = Cadree("BoutonOr", 32, Noir, new Color(1f, 0.92f, 0.60f), 1, new Color(1f, 0.95f, 0.70f),
                              new Color(0.95f, 0.74f, 0.28f), new Color(0.74f, 0.50f, 0.14f), true);
            BoutonOrSurvol = Cadree("BoutonOrSurvol", 32, Noir, Color.white, 1, Color.white,
                                    new Color(1f, 0.84f, 0.40f), new Color(0.85f, 0.60f, 0.20f), true);
            CroixSurvol = Cadree("CroixSurvol", 32, Noir, new Color(0.95f, 0.55f, 0.35f), 1, new Color(0.85f, 0.40f, 0.30f),
                                 new Color(0.62f, 0.20f, 0.12f), new Color(0.40f, 0.10f, 0.06f), true);
            BarreFond = Cadree("BarreFond", 16, new Color(0.60f, 0.46f, 0.20f), Noir, 1, Noir,
                               new Color(0.10f, 0.07f, 0.04f), new Color(0.05f, 0.035f, 0.02f), false);
            BarreRemplie = Degrade("BarreRemplie", 16, new Color(1f, 0.90f, 0.50f), new Color(0.80f, 0.56f, 0.16f));
            DefilFond = Cadree("DefilFond", 16, Noir, new Color(0.12f, 0.08f, 0.05f), 1, new Color(0.08f, 0.05f, 0.03f),
                               new Color(0.10f, 0.07f, 0.04f), new Color(0.07f, 0.05f, 0.03f), true);
            DefilCurseur = Cadree("DefilCurseur", 16, Noir, OrSombre, 1, new Color(0.70f, 0.52f, 0.28f),
                                  new Color(0.46f, 0.31f, 0.16f), new Color(0.30f, 0.19f, 0.09f), true);
            Parchemin = Cadree("Parchemin", 24, new Color(0.30f, 0.20f, 0.10f), new Color(0.62f, 0.48f, 0.28f), 1,
                               new Color(1f, 0.97f, 0.88f), new Color(0.96f, 0.90f, 0.76f), new Color(0.87f, 0.79f, 0.61f), true);
            Bandeau = Cadree("Bandeau", 32, Noir, new Color(0.80f, 0.62f, 0.27f), 1, new Color(0.55f, 0.40f, 0.22f),
                             new Color(0.24f, 0.16f, 0.09f, 0.94f), new Color(0.14f, 0.09f, 0.05f, 0.94f), true);
        }

        // carré de « taille » px : bord sombre d'un pixel, liseré, reflet clair sous le haut du liseré, fond en dégradé
        // vertical (haut → bas) ; coins arrondis d'un pixel. Fait à taille × Facteur, chaque texel recopié (bords nets).
        static Texture2D Cadree(string nom, int taille, Color bord, Color lisere, int epaisseur, Color reflet, Color haut, Color bas, bool coins)
        {
            int f = _facteurTextures, n = taille * f;
            var px = new Color[n * n];
            for (int yy = 0; yy < n; yy++)
                for (int xx = 0; xx < n; xx++)
                {
                    int x = xx / f, y = yy / f;
                    int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(taille - 1 - x, taille - 1 - y));
                    Color c;
                    bool coin = (x == 0 || x == taille - 1) && (y == 0 || y == taille - 1);
                    if (coins && coin) c = Transparent;
                    else if (d == 0) c = bord;
                    else if (d <= epaisseur) c = lisere;
                    else if (d == epaisseur + 1 && y == taille - 1 - d) c = reflet;   // y = 0 est la ligne du bas
                    else c = Color.Lerp(bas, haut, (float)yy / (n - 1));
                    px[yy * n + xx] = c;
                }
            return Creer(nom, n, n, px);
        }

        static Texture2D Degrade(string nom, int hauteur, Color haut, Color bas)
        {
            int n = hauteur * _facteurTextures;
            var px = new Color[n];
            for (int y = 0; y < n; y++) px[y] = Color.Lerp(bas, haut, (float)y / (n - 1));
            return Creer(nom, 1, n, px);
        }

        static Texture2D Creer(string nom, int l, int h, Color[] px)
        {
            var t = new Texture2D(l, h, TextureFormat.RGBA32, false);
            t.name = "CsrGarderobe_" + nom;
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            t.hideFlags = HideFlags.HideAndDontSave;
            t.anisoLevel = 0;
            t.SetPixels(px);
            t.Apply(false, true);
            _dessinees.Add(t);
            return t;
        }

        // ------------------------------------------------------------------ styles
        /// <summary>Style de texte (sans fond) à la police du jeu.</summary>
        internal static GUIStyle Texte(int taille, FontStyle forme, Color couleur, TextAnchor ancre, bool retour)
        {
            // taille en pixels réels (police dynamique tramée à cette taille) : l'appelant passe une taille déjà à l'échelle
            var s = new GUIStyle(GUIStyle.none) { fontSize = taille, fontStyle = forme, alignment = ancre, wordWrap = retour, clipping = TextClipping.Clip, richText = false };
            s.font = Police;
            s.normal.textColor = s.hover.textColor = s.active.textColor = s.focused.textColor = couleur;
            s.padding = Marges(2, 2, 0, 0);
            return s;
        }

        /// <summary>Bouton de bois à liseré doré, avec ses quatre états ; le sprite du jeu s'il est utilisable.</summary>
        internal static GUIStyle Bouton(int taille)
        {
            var s = Texte(taille, FontStyle.Bold, Or, TextAnchor.MiddleCenter, false);
            if (_spriteJeu != null && _fondJeu != null)
            {
                s.normal.background = s.focused.background = s.onNormal.background = _fondJeu;
                s.hover.background = _fondJeuSurvol;
                s.active.background = _fondJeuAppui;
                s.border = new RectOffset(_bordJeu.left, _bordJeu.right, _bordJeu.top, _bordJeu.bottom);
            }
            else
            {
                s.normal.background = BoutonNormal;
                s.hover.background = BoutonSurvol;
                s.active.background = BoutonAppui;
                s.focused.background = BoutonNormal;
                s.border = Bords(8);
            }
            s.hover.textColor = Survol;
            s.padding = Marges(8, 8, 3, 3);
            return s;
        }

        /// <summary>Même bouton, grisé (GUI.enabled = false) : IMGUI garde l'état normal, d'où un style à part.</summary>
        internal static GUIStyle BoutonInactif(int taille)
        {
            var s = Bouton(taille);
            s.normal.background = s.hover.background = s.active.background = s.focused.background = BoutonGris;
            s.border = Bords(8);
            s.normal.textColor = s.hover.textColor = s.active.textColor = s.focused.textColor = TexteGris;
            return s;
        }

        /// <summary>Bouton doré de confirmation (texte sombre).</summary>
        internal static GUIStyle BoutonConfirmer(int taille)
        {
            var s = Bouton(taille);
            s.normal.background = s.focused.background = BoutonOr;
            s.hover.background = BoutonOrSurvol;
            s.active.background = BoutonOr;
            s.border = Bords(8);
            s.normal.textColor = s.hover.textColor = s.active.textColor = s.focused.textColor = Encre;
            return s;
        }

        internal static GUIStyle Croix(int taille)
        {
            var s = Bouton(taille);
            s.normal.background = s.focused.background = BoutonNormal;
            s.hover.background = CroixSurvol;
            s.active.background = BoutonAppui;
            s.border = Bords(8);
            s.normal.textColor = s.focused.textColor = Clair;
            s.hover.textColor = Color.white;
            s.padding = Marges(0, 0, 0, 2);
            return s;
        }

        internal static GUIStyle Fond(Texture2D t, int bord)
        {
            var s = new GUIStyle(GUIStyle.none);
            s.normal.background = t;
            s.border = Bords(bord);
            return s;
        }

        internal static GUIStyle Infobulle(int taille)
        {
            var s = Texte(taille, FontStyle.Normal, Encre, TextAnchor.MiddleCenter, false);
            s.normal.background = Parchemin;
            s.border = Bords(6);
            s.padding = Marges(8, 8, 4, 4);
            return s;
        }

        internal static GUIStyle StyleBandeau(int taille)
        {
            var s = Texte(taille, FontStyle.Bold, Or, TextAnchor.MiddleCenter, false);
            s.normal.background = s.hover.background = Bandeau;
            s.border = Bords(8);
            s.padding = Marges(12, 12, 4, 4);
            return s;
        }

        /// <summary>Skin de la fenêtre (défilement aux couleurs du jeu), fait une fois ; refait si la police change.</summary>
        internal static GUISkin Skin(GUISkin base_)
        {
            if (_skin != null && _versionSkin == Version) return _skin;
            if (_skin != null) UnityEngine.Object.Destroy(_skin);
            _versionSkin = Version;
            _skin = UnityEngine.Object.Instantiate(base_);
            _skin.name = "CsrGarderobeSkin";
            _skin.hideFlags = HideFlags.HideAndDontSave;
            if (Police != null) _skin.font = Police;
            var fond = new GUIStyle(_skin.verticalScrollbar) { fixedWidth = E(14), border = Bords(4), margin = Marges(4, 0, 0, 0), padding = Marges(2, 2, 2, 2) };
            fond.normal.background = DefilFond;
            _skin.verticalScrollbar = fond;
            // hauteur minimale du curseur (padding vertical, lu par GUI.Slider) : au moins ses deux bords, sinon ses 9 tranches se chevauchent
            int minCurseur = 4 * _facteurTextures + 1;
            var curseur = new GUIStyle(_skin.verticalScrollbarThumb) { fixedWidth = Mathf.Max(E(10), 8 * _facteurTextures + 2), border = Bords(4),
                                                                       padding = new RectOffset(0, 0, minCurseur, minCurseur) };
            curseur.normal.background = curseur.hover.background = curseur.active.background = DefilCurseur;
            _skin.verticalScrollbarThumb = curseur;
            return _skin;
        }

        static int _versionSkin = -1;
    }
}

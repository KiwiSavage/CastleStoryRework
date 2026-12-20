// Fenêtre de la garde-robe (fiche docs/design/personnalisation-bricktrons.md, « Fenêtre de la garde-robe (V2) ») :
// voir le total de points, les six paliers et leur contenu, et débloquer le prochain palier. L'habillage reste dans la
// roue du Bricktron.
//  - Ouverture : bouton Lua de la roue dentée du HUD (GameMenu.lua, section settings, CsrGarderobeOuvrir publiée par
//    Sources), bouton IMGUI sur le vrai menu Échap (prefab C#) tant qu'il est ouvert, bouton du menu de l'écran titre
//    (copie uGUI du bouton « Options », BoutonTitre : l'écran titre est un prefab uGUI, pas du LUI ; bouton IMGUI en
//    bas à gauche seulement en repli).
//  - Habillage (Habillage.cs) : police du jeu, bois sombre et liserés dorés, au lieu des styles gris de Unity.
//  - Modale : voile à 55 %, clics et molette consommés dans OnGUI ; un canevas uGUI transparent tout en haut arrête les
//    clics de l'interface du jeu et du monde ; en partie, le contexte de commandes du jeu passe en « menu »
//    (InputModeController.ChangeInputToMenu, comme son menu principal) et la gestion des modes
//    (InputModeController.Update : Échap, pause, modes de construction) est muette tant que la fenêtre est ouverte, puis
//    jusqu'au relâchement d'Échap.
//  - Pause (PauseFenetre, solo seulement) : la pause du jeu (InputModeController.TogglePause, celle du bouton pause du
//    HUD), retirée à la fermeture si c'est la fenêtre qui l'a mise et qu'elle est toujours là.
//  - Échap ferme la fenêtre seulement ; si le menu du jeu s'ouvre quand même dans la même seconde, il est refermé.
//  - Changement de niveau, retour au titre, lancement d'une partie, Activer = false : fermeture.
// Aucune allocation par image fenêtre ouverte : textes refaits seulement quand le total, le prochain palier, les prix,
// la langue ou l'état de confirmation changent.
using System;
using System.Collections.Generic;
using Brix.Engine;
using Brix.Input;
using CastleStoryRework.Commun;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace CastleStoryRework.Garderobe
{
    internal static class GarderobeFenetre
    {
        internal const int OrigineRoue = 0, OrigineTitre = 1, OrigineMenu = 2;
        const float DelaiConfirmation = 5f, DureeEclat = 0.6f;
        const float LargeurRef = 900f, HauteurRef = 760f, Entete = 96f, Pied = 56f, Marge = 14f;
        const float HauteurCarte = 100f, Ecart = 6f, ColonneDroite = 300f, Vignette = 52f, PasVignette = 58f;

        internal static bool Ouverte;
        static int _niveau;
        static bool _pret, _titre, _vuHorsMenu, _etaitMenu;
        static bool _pauseVoulue, _pauseFaite, _contexteMenu;
        static bool _attendreEchap;
        // surveillance du menu du jeu après un Échap de fermeture : -1 = Échap encore enfoncé, > 0 = dernière image surveillée
        static int _surveillerMenuJusqua;
        static float _surveillerDebut;
        const int ImagesSurveillees = 5;
        static bool _pauseARetirer;   // fenêtre refermée par le menu du jeu (F10) alors qu'elle avait posé la pause
        static int _niveauPause;
        static float _confirmerJusqua = -1f, _eclatDebut = -10f;
        static int _palierConfirme, _eclatPalier;
        static Vector2 _defile;
        static GameObject _bloqueur;
        static bool _avertiBloqueur, _avertiPause;

        // ------------------------------------------------------------------ patch
        internal static void Init(Harmony h)
        {
            try
            {
                var m = AccessTools.Method(typeof(InputModeController), "Update");
                if (m == null) { Plugin.Log.LogWarning("Introuvable : InputModeController.Update (garde-robe)."); return; }
                h.Patch(m, prefix: new HarmonyMethod(typeof(GarderobeFenetre).GetMethod("UpdatePrefix")));
                Plugin.Log.LogInfo("Patch OK : InputModeController.Update (garde-robe : Échap et modes muets fenêtre ouverte)");
            }
            catch (Exception e) { Plugin.Log.LogError("Patch échoué : InputModeController.Update (garde-robe) : " + e.Message); }
        }

        // gestion des modes du jeu muette fenêtre ouverte, puis jusqu'au relâchement d'Échap (le jeu agit sur GetKeyUp)
        public static bool UpdatePrefix()
        {
            if (Ouverte) return false;
            if (!_attendreEchap) return true;
            if (Input.GetKeyUp(KeyCode.Escape)) { _attendreEchap = false; return false; }
            if (Input.GetKey(KeyCode.Escape)) return false;
            _attendreEchap = false;
            return true;
        }

        // ------------------------------------------------------------------ état du jeu
        /// <summary>Écran titre (ou menus d'avant partie) : pas de niveau prêt et aucun chargement de partie lancé.</summary>
        internal static bool EcranTitre
        {
            get
            {
                if (Sources.NiveauPret) return false;
                try { return !GameSignals.Received(GameSignals.LoadingStarted) && !GameSignals.Received(GameSignals.LoadingGame); }
                catch { return false; }
            }
        }

        static bool EnMenu() { try { return InputModeController.IsInMenu(); } catch { return false; } }
        static bool EnPause() { try { return InputModeController.IsPaused(); } catch { return false; } }
        static bool Multijoueur() { try { return Neo.IsMultiplayer; } catch { return true; } }

        // ------------------------------------------------------------------ ouverture / fermeture
        internal static void Basculer(int origine)
        {
            if (Ouverte) Fermer(false);
            else Ouvrir(origine);
        }

        internal static void Ouvrir(int origine)
        {
            if (Ouverte || !Plugin.Activer.Value) return;
            Ouverte = true;
            _niveau = Sources.NumeroNiveau;
            _pret = Sources.NiveauPret;
            _titre = EcranTitre;
            _defile = Vector2.zero;
            _confirmerJusqua = -1f;
            _eclatDebut = -10f;
            _surveillerMenuJusqua = 0;
            _pauseARetirer = false;
            _textesPrets = false;
            Miniatures.Demander();
            Bloqueur(true);
            _etaitMenu = _pret && EnMenu();
            _vuHorsMenu = !_etaitMenu;
            _pauseFaite = false;
            _pauseVoulue = _pret && Plugin.PauseFenetre.Value && !Multijoueur() && !EnPause();
            _contexteMenu = false;
            if (_pret && !_etaitMenu) EntrerContexteMenu();
            Plugin.Log.LogInfo("[Garde-robe] Fenêtre ouverte (" + (origine == OrigineTitre ? "écran titre" : origine == OrigineMenu ? "menu Échap" : "roue dentée") +
                               ", " + Points.Total + " points).");
        }

        internal static void Fermer(bool parEchap)
        {
            if (!Ouverte) return;
            Ouverte = false;
            Bloqueur(false);
            if (_pauseFaite && Sources.NiveauPret)
            {
                if (EnPause()) RetirerPause();
                else if (EnMenu())
                {
                    // menu du jeu ouvert par-dessus (F10) : le mode « pause » est masqué par le mode « menu » ; la pause
                    // de la fenêtre est retirée quand le menu se referme
                    _pauseARetirer = true;
                    _niveauPause = Sources.NumeroNiveau;
                }
            }
            _pauseFaite = _pauseVoulue = false;
            if (_contexteMenu && Sources.NiveauPret && !EnMenu())
            {
                try { if (InputModeController.Instance != null) InputModeController.Instance.ChangeInputToGame(); }
                catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] retour des commandes du jeu : " + e.Message); }
            }
            _contexteMenu = false;
            _confirmerJusqua = -1f;
            if (parEchap)
            {
                _attendreEchap = true;
                // le menu n'était pas ouvert avant cet Échap : s'il s'ouvre juste après, c'est cet Échap qui l'a ouvert
                _surveillerMenuJusqua = _pret && _vuHorsMenu ? -1 : 0;
                _surveillerDebut = Time.realtimeSinceStartup;
            }
        }

        static void RetirerPause()
        {
            if (Multijoueur()) return;
            try { InputModeController.TogglePause(); } catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] fin de pause : " + e.Message); }
        }

        static void EntrerContexteMenu()
        {
            try
            {
                if (InputModeController.Instance == null) return;
                InputModeController.Instance.ChangeInputToMenu();
                _contexteMenu = true;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] commandes du jeu non suspendues : " + e.Message); }
        }

        // canevas uGUI transparent au-dessus de toute l'interface du jeu : ses boutons et le monde ne reçoivent plus de clic
        static void Bloqueur(bool actif)
        {
            try
            {
                if (!actif)
                {
                    if (_bloqueur != null) UnityEngine.Object.Destroy(_bloqueur);
                    _bloqueur = null;
                    return;
                }
                if (_bloqueur != null) return;
                _bloqueur = new GameObject("CsrGarderobeBloqueur");
                Canvas c = _bloqueur.AddComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                c.sortingOrder = 32000;
                _bloqueur.AddComponent<GraphicRaycaster>();
                var fond = new GameObject("CsrGarderobeBloqueurFond");
                fond.transform.SetParent(_bloqueur.transform, false);
                Image img = fond.AddComponent<Image>();
                img.color = new Color(0f, 0f, 0f, 0f);
                img.raycastTarget = true;
                RectTransform r = img.rectTransform;
                r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
                r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
            }
            catch (Exception e)
            {
                if (_avertiBloqueur) return;
                _avertiBloqueur = true;
                Plugin.Log.LogWarning("[Garde-robe] blocage des clics de l'interface du jeu impossible : " + e.Message);
            }
        }

        // ------------------------------------------------------------------ boucle
        internal static void Tick()
        {
            if (!Ouverte)
            {
                // Échap : si le menu du jeu s'est ouvert quand même à cause de cet Échap (pendant qu'il est enfoncé ou dans
                // les quelques images qui suivent son relâchement), on le referme une fois
                if (_surveillerMenuJusqua != 0)
                {
                    if (_surveillerMenuJusqua == -1 && !Input.GetKey(KeyCode.Escape)) _surveillerMenuJusqua = Time.frameCount + ImagesSurveillees;
                    if (!Sources.NiveauPret || Time.realtimeSinceStartup - _surveillerDebut > 10f ||
                        (_surveillerMenuJusqua > 0 && Time.frameCount > _surveillerMenuJusqua)) _surveillerMenuJusqua = 0;
                    else if (EnMenu())
                    {
                        _surveillerMenuJusqua = 0;
                        try { InputModeController.ToggleMainMenu(); } catch { }
                        Plugin.Log.LogInfo("[Garde-robe] Menu du jeu ouvert par l'Échap de fermeture : refermé.");
                    }
                }
                // pause de la fenêtre restée sous le menu du jeu : retirée dès que le mode redevient « pause »
                if (_pauseARetirer)
                {
                    if (!Sources.NiveauPret || Sources.NumeroNiveau != _niveauPause) _pauseARetirer = false;
                    else if (!EnMenu())
                    {
                        _pauseARetirer = false;
                        if (EnPause()) RetirerPause();
                    }
                }
                return;
            }

            if (!Plugin.Activer.Value || Sources.NiveauPret != _pret || Sources.NumeroNiveau != _niveau || EcranTitre != _titre)
            {
                Fermer(false);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape)) { Fermer(true); return; }

            if (_pret)
            {
                bool menu = EnMenu();
                if (menu && _vuHorsMenu)
                {
                    // menu du jeu ouvert par-dessus (F10) : la fenêtre s'efface, pour ne pas mêler sa pause à celle du menu
                    Fermer(false);
                    return;
                }
                if (!menu)
                {
                    // ouverte depuis le menu Échap : le menu vient de se fermer, ses commandes reviennent au jeu
                    if (_etaitMenu || !_contexteMenu) EntrerContexteMenu();
                    _vuHorsMenu = true;
                    if (_pauseVoulue && !_pauseFaite)
                    {
                        _pauseVoulue = false;
                        if (!EnPause() && !Multijoueur())
                        {
                            try
                            {
                                InputModeController.TogglePause();
                                _pauseFaite = EnPause();
                                if (_pauseFaite) EntrerContexteMenu();
                            }
                            catch (Exception e)
                            {
                                if (!_avertiPause) { _avertiPause = true; Plugin.Log.LogWarning("[Garde-robe] pause impossible : " + e.Message); }
                            }
                        }
                    }
                }
                _etaitMenu = menu;
            }
        }

        // ------------------------------------------------------------------ textes (refaits au changement de signature)
        struct Ligne
        {
            public int Etat;                    // 0 débloqué, 1 prochain abordable, 2 prochain trop cher, 3 verrouillé
            public string Titre, Prix, Statut, Legende, Bouton;
            public int[] Cles;                  // miniatures (clé Miniatures), vide pour le palier 1
            public GUIContent[] Infos;          // infobulles (noms complets)
        }

        static readonly Ligne[] _lignes = new Ligne[Catalogue.NombrePaliers];
        static int _signature;
        static bool _textesPrets;
        static string _titreFenetre, _total, _prochain, _pourcent, _essai, _piedTexte, _fermer, _defaultLegende1;
        static float _progression;
        static readonly GUIContent[] _infosTeintes = new GUIContent[12];
        static readonly GUIContent _contenu = new GUIContent();
        static string _bouton, _boutonEnPartie;
        static int _versionBoutons = -1;

        static int Signature()
        {
            unchecked
            {
                int s = Points.Total;
                s = s * 31 + Points.ProchainPalier;
                s = s * 31 + (Plugin.ToutDebloquer.Value ? 1 : 0);
                s = s * 31 + Langue.Version;
                s = s * 31 + (Time.realtimeSinceStartup < _confirmerJusqua ? _palierConfirme : 0);
                s = s * 31 + (Plugin.ConfirmerDeblocage.Value ? 1 : 0);
                for (int p = 1; p <= Catalogue.NombrePaliers; p++) s = s * 31 + Points.Prix(p);
                s = s * 31 + Absents();
                return s;
            }
        }

        static int Absents()
        {
            int n = 0;
            for (int i = 1; i < Catalogue.Chapeaux.Length; i++) if (Catalogue.Chapeaux[i].Absent) n += 1 << (i & 15);
            for (int i = 1; i < Catalogue.Accessoires.Length; i++) if (Catalogue.Accessoires[i].Absent) n += 1 << ((i + 16) & 31);
            return n;
        }

        static string Nombre(int n)
        {
            string s = n.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (s.Length <= 3) return s;
            string sep = Langue.T(" ", ",");
            var sb = new System.Text.StringBuilder(s.Length + 4);
            int tete = s.Length % 3;
            if (tete > 0) sb.Append(s, 0, tete);
            for (int i = tete; i < s.Length; i += 3)
            {
                if (sb.Length > 0) sb.Append(sep);
                sb.Append(s, i, 3);
            }
            return sb.ToString();
        }

        static string Points_(int n) { return Nombre(n) + " points"; }

        static void Refaire()
        {
            bool tout = Plugin.ToutDebloquer.Value;
            int prochain = Points.ProchainPalier;
            bool confirme = Time.realtimeSinceStartup < _confirmerJusqua;

            _titreFenetre = Langue.T("GARDE-ROBE", "WARDROBE");
            _total = Points_(Points.Total);
            if (tout || prochain == 0)
            {
                _prochain = Langue.T("Toute la garde-robe est débloquée", "The whole wardrobe is unlocked");
                _progression = -1f;
                _pourcent = null;
            }
            else
            {
                int prix = Points.Prix(prochain);
                _prochain = Langue.T("Prochain palier : ", "Next tier: ") + prochain + " (" + Points_(prix) + ")";
                _progression = prix <= 0 ? 1f : Mathf.Clamp01((float)Points.Total / prix);
                _pourcent = Mathf.FloorToInt(_progression * 100f) + " %";
            }
            _essai = tout ? Langue.T("(mode essai : tout débloqué)", "(test mode: everything unlocked)") : null;
            _piedTexte = _titre
                ? Langue.T("Habillez vos Bricktrons en partie : clic droit maintenu sur un Bricktron, puis « Garde-robe ».",
                           "Dress your Bricktrons in game: hold right-click on a Bricktron, then \"Wardrobe\".")
                : Langue.T("Les points se gagnent en construisant, en récoltant, en repoussant les vagues et en passant les nuits.",
                           "Earn points by building, gathering, repelling waves and surviving nights.");
            _fermer = Langue.T("Fermer", "Close");

            for (int t = 1; t < 13; t++)
                _infosTeintes[t - 1] = new GUIContent(string.Empty, Catalogue.NomTeinte(t));
            _defaultLegende1 = Langue.T("Douze teintes pour les chapeaux (survolez une pastille pour son nom)",
                                         "Twelve colours for hats (hover a dot to see its name)");

            for (int p = 1; p <= Catalogue.NombrePaliers; p++)
            {
                var l = new Ligne();
                l.Titre = Langue.T("Palier ", "Tier ") + p + " – " + Catalogue.TitrePalier(p);
                int prix = Points.Prix(p);
                l.Prix = prix <= 0 ? Langue.T("Gratuit", "Free") : Points_(prix);
                if (Points.PalierDebloque(p)) { l.Etat = 0; l.Statut = Langue.T("Débloqué", "Unlocked"); }
                else if (p == prochain)
                {
                    l.Etat = Points.Total >= prix ? 1 : 2;
                    l.Statut = l.Etat == 2 ? Langue.T("Il manque " + Nombre(prix - Points.Total) + " points", Nombre(prix - Points.Total) + " more points needed") : null;
                    l.Bouton = confirme && _palierConfirme == p
                        ? Langue.T("Confirmer (-", "Confirm (-") + Nombre(prix) + ")"
                        : Langue.T("Débloquer", "Unlock");
                }
                else { l.Etat = 3; l.Statut = Langue.T("Débloquez d'abord le palier ", "Unlock tier ") + prochain + Langue.T("", " first"); }

                if (p == Catalogue.PalierTeintes)
                {
                    l.Cles = new int[0];
                    l.Infos = new GUIContent[0];
                    l.Legende = _defaultLegende1;
                }
                else
                {
                    var cles = new List<int>();
                    var infos = new List<GUIContent>();
                    var noms = new List<string>();
                    for (int i = 1; i < Catalogue.Chapeaux.Length; i++)
                    {
                        Catalogue.Chapeau c = Catalogue.Chapeaux[i];
                        if (c.Palier != p || c.Absent) continue;
                        cles.Add(Miniatures.Cle(true, i));
                        infos.Add(new GUIContent(string.Empty, Catalogue.NomChapeau(i)));
                        noms.Add(Catalogue.NomChapeau(i));
                    }
                    for (int i = 1; i < Catalogue.Accessoires.Length; i++)
                    {
                        Catalogue.Accessoire a = Catalogue.Accessoires[i];
                        if (a.Palier != p || a.Absent) continue;
                        cles.Add(Miniatures.Cle(false, i));
                        infos.Add(new GUIContent(string.Empty, Catalogue.NomAccessoire(i)));
                        noms.Add(Catalogue.NomAccessoire(i));
                    }
                    l.Cles = cles.ToArray();
                    l.Infos = infos.ToArray();
                    if (cles.Count == 0) l.Legende = Langue.T("(contenu indisponible)", "(content unavailable)");
                    else if (p == 5) l.Legende = Langue.T("Portées à la place du casque", "Worn instead of the helmet");
                    else if (p == 6) l.Legende = Langue.T("L'écharpe, en toutes teintes", "The scarf, in every colour");
                    else l.Legende = string.Join(", ", noms.ToArray());
                }
                _lignes[p - 1] = l;
            }
        }

        // ------------------------------------------------------------------ styles (Habillage : palette et police du jeu)
        static GUIStyle _sTitre, _sTotal, _sTexte, _sPetit, _sTitreLigne, _sBouton, _sBoutonInactif, _sBoutonConfirmer,
            _sFermer, _sCroix, _sInfo, _sBoutonTitre, _sBoutonMenu, _sPanneau, _sCarte, _sBarre;
        static readonly Color Jaune = Habillage.Or, Clair = Habillage.Clair;
        static int _versionStyles = -1;

        static void Styles()
        {
            Habillage.Preparer();
            if (_sTitre != null && _versionStyles == Habillage.Version) return;
            _versionStyles = Habillage.Version;
            _sTitre = Habillage.Texte(26, FontStyle.Bold, Jaune, TextAnchor.MiddleLeft, false);
            _sTotal = Habillage.Texte(28, FontStyle.Bold, Jaune, TextAnchor.MiddleLeft, false);
            _sTexte = Habillage.Texte(16, FontStyle.Normal, Clair, TextAnchor.MiddleLeft, true);
            _sPetit = Habillage.Texte(14, FontStyle.Normal, Clair, TextAnchor.MiddleLeft, true);
            _sTitreLigne = Habillage.Texte(20, FontStyle.Bold, Clair, TextAnchor.MiddleLeft, false);
            _sBouton = Habillage.Bouton(16);
            _sBoutonInactif = Habillage.BoutonInactif(16);
            _sBoutonConfirmer = Habillage.BoutonConfirmer(16);
            _sFermer = Habillage.Bouton(16);
            _sCroix = Habillage.Croix(18);
            _sInfo = Habillage.Infobulle(14);
            _sBoutonTitre = Habillage.Texte(24, FontStyle.Normal, Jaune, TextAnchor.MiddleLeft, false);
            _sBoutonTitre.hover.textColor = Color.white;
            _sBoutonMenu = Habillage.Bouton(20);
            _sPanneau = Habillage.Fond(Habillage.Panneau, 12);
            _sCarte = Habillage.Fond(Habillage.Carte, 8);
            _sBarre = Habillage.Fond(Habillage.BarreFond, 4);
        }

        // ------------------------------------------------------------------ dessin
        static float Echelle { get { return Mathf.Clamp(Screen.height / 1080f, 0.75f, 2f); } }

        /// <summary>Appelé depuis Plugin.OnGUI, avant le bandeau.</summary>
        internal static void Dessiner()
        {
            if (!Ouverte)
            {
                DessinerBoutons();
                return;
            }
            Styles();
            int sig = Signature();
            if (!_textesPrets || sig != _signature)
            {
                // signature posée seulement après un Refaire réussi : une exception le relance à l'appel suivant
                _textesPrets = false;
                Refaire();
                _signature = sig;
                _textesPrets = true;
            }

            Matrix4x4 ancienne = GUI.matrix;
            Color ancienneCouleur = GUI.color, ancienFond = GUI.backgroundColor;
            GUISkin ancienSkin = GUI.skin;
            float k = Echelle;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(k, k, 1f));
            float W = Screen.width / k, H = Screen.height / k;
            try
            {
                GUI.skin = Habillage.Skin(ancienSkin);
                GUI.depth = -1000;
                Event ev = Event.current;
                if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape) { ev.Use(); Fermer(true); return; }

                // voile
                Fond(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.55f));

                float w = Mathf.Min(LargeurRef, W * 0.92f), h = Mathf.Min(HauteurRef, H * 0.92f);
                Rect f = new Rect((W - w) / 2f, (H - h) / 2f, w, h);
                if (Event.current.type == EventType.Repaint) _sPanneau.Draw(f, false, false, false, false);

                DessinerEntete(new Rect(f.x + Marge, f.y + 8f, w - 2f * Marge, Entete - 8f));
                // filet doré sous l'en-tête et au-dessus du pied
                Fond(new Rect(f.x + Marge, f.y + Entete - 5f, w - 2f * Marge, 1f), new Color(0.80f, 0.62f, 0.27f, 0.6f));
                Fond(new Rect(f.x + Marge, f.yMax - Pied + 1f, w - 2f * Marge, 1f), new Color(0.80f, 0.62f, 0.27f, 0.6f));

                // paliers
                Rect zone = new Rect(f.x + Marge, f.y + Entete, w - 2f * Marge, h - Entete - Pied);
                float hauteurTotale = Catalogue.NombrePaliers * HauteurCarte + (Catalogue.NombrePaliers - 1) * Ecart;
                bool defile = hauteurTotale > zone.height;
                float largeurCarte = zone.width - (defile ? 20f : 0f);
                if (defile) _defile = GUI.BeginScrollView(zone, _defile, new Rect(0f, 0f, largeurCarte, hauteurTotale));
                else GUI.BeginGroup(zone);
                for (int p = 1; p <= Catalogue.NombrePaliers; p++)
                    DessinerLigne(p, new Rect(0f, (p - 1) * (HauteurCarte + Ecart), largeurCarte, HauteurCarte));
                if (defile) GUI.EndScrollView();
                else GUI.EndGroup();

                // pied
                Rect pied = new Rect(f.x + Marge, f.yMax - Pied + 6f, w - 2f * Marge, Pied - 12f);
                GUI.Label(new Rect(pied.x, pied.y, pied.width - 170f, pied.height), _piedTexte, _sPetit);
                if (GUI.Button(new Rect(pied.xMax - 150f, pied.y + (pied.height - 36f) / 2f, 150f, 36f), _fermer, _sFermer)) { Fermer(false); return; }

                // infobulle
                string info = GUI.tooltip;
                if (!string.IsNullOrEmpty(info))
                {
                    _contenu.text = info;
                    Vector2 t = _sInfo.CalcSize(_contenu);
                    Vector2 souris = ev.mousePosition;
                    Rect r = new Rect(souris.x + 16f, souris.y + 18f, t.x + 16f, t.y + 8f);
                    if (r.xMax > W) r.x = W - r.width;
                    if (r.yMax > H) r.y = souris.y - r.height - 4f;
                    GUI.color = Color.white;
                    GUI.Box(r, _contenu, _sInfo);
                }

                // rien ne traverse la fenêtre
                if (ev.type == EventType.MouseDown || ev.type == EventType.MouseUp || ev.type == EventType.ScrollWheel || ev.type == EventType.MouseDrag)
                    ev.Use();
            }
            finally
            {
                GUI.skin = ancienSkin;
                GUI.matrix = ancienne;
                GUI.color = ancienneCouleur;
                GUI.backgroundColor = ancienFond;
            }
        }

        static void DessinerEntete(Rect r)
        {
            Texture icone = Ressources.Image("garderobe_32");
            float x = r.x;
            if (icone != null) { GUI.DrawTexture(new Rect(x, r.y + 4f, 32f, 32f), icone); x += 40f; }
            GUI.Label(new Rect(x, r.y, 300f, 40f), _titreFenetre, _sTitre);
            if (_essai != null) GUI.Label(new Rect(x + 210f, r.y + 6f, r.width - x + r.x - 260f, 30f), _essai, _sPetit);
            if (GUI.Button(new Rect(r.xMax - 32f, r.y + 4f, 32f, 32f), "X", _sCroix)) { Fermer(false); return; }

            float y = r.y + 44f;
            x = r.x;
            Texture piece = Ressources.Image("points_24");
            if (piece != null) { GUI.DrawTexture(new Rect(x, y + 6f, 24f, 24f), piece); x += 30f; }
            _contenu.text = _total;
            float lt = _sTotal.CalcSize(_contenu).x;
            GUI.Label(new Rect(x, y, lt + 4f, 36f), _total, _sTotal);
            x += lt + 24f;
            _contenu.text = _prochain;
            float lp = _sTexte.CalcSize(_contenu).x;
            GUI.Label(new Rect(x, y, lp + 4f, 36f), _prochain, _sTexte);
            x += lp + 20f;
            if (_progression >= 0f && x + 230f <= r.xMax)
            {
                Rect barre = new Rect(x, y + 10f, 170f, 16f);
                if (Event.current.type == EventType.Repaint)
                {
                    _sBarre.Draw(barre, false, false, false, false);
                    float plein = (barre.width - 4f) * _progression;
                    if (plein > 0.5f) GUI.DrawTexture(new Rect(barre.x + 2f, barre.y + 2f, plein, barre.height - 4f), Habillage.BarreRemplie);
                }
                GUI.Label(new Rect(barre.xMax + 8f, y, 60f, 36f), _pourcent, _sTexte);
            }
        }

        static void DessinerLigne(int p, Rect r)
        {
            Ligne l = _lignes[p - 1];
            Color fond;
            switch (l.Etat)
            {
                case 0: fond = new Color(0.16f, 0.30f, 0.16f, 0.85f); break;
                case 1: fond = new Color(0.35f, 0.27f, 0.10f, 0.90f); break;
                case 2: fond = new Color(0.25f, 0.20f, 0.12f, 0.85f); break;
                default: fond = new Color(0.16f, 0.16f, 0.18f, 0.85f); break;
            }
            if (p == _eclatPalier)
            {
                float e = 1f - (Time.realtimeSinceStartup - _eclatDebut) / DureeEclat;
                if (e > 0f) fond = Color.Lerp(fond, new Color(0.55f, 0.75f, 0.45f, 0.95f), e);
            }
            if (Event.current.type == EventType.Repaint)
            {
                Color avant = GUI.backgroundColor;
                GUI.backgroundColor = new Color(fond.r * 1.6f, fond.g * 1.6f, fond.b * 1.6f, fond.a);
                _sCarte.Draw(r, false, false, false, false);
                GUI.backgroundColor = avant;
            }
            if (l.Etat == 1) Cadre(r, Jaune);

            // pictogramme et titre
            Texture picto = Ressources.Image(l.Etat == 0 ? "coche_24" : l.Etat == 3 ? "cadenas_24" : "points_24");
            if (picto != null) GUI.DrawTexture(new Rect(r.x + 10f, r.y + 8f, 24f, 24f), picto);
            float gauche = r.x + 42f, droite = r.xMax - ColonneDroite;
            GUI.Label(new Rect(gauche, r.y + 2f, droite - gauche - 8f, 34f), l.Titre, _sTitreLigne);

            // contenu
            bool gris = l.Etat == 3;
            Color teinteVerrou = new Color(0.45f, 0.45f, 0.45f, 0.8f);
            if (p == Catalogue.PalierTeintes)
            {
                Texture disque = Ressources.Disque;
                for (int t = 1; t < 13; t++)
                {
                    Rect d = new Rect(gauche + (t - 1) * 28f, r.y + 40f, 24f, 24f);
                    Color c = Catalogue.CouleurTeinte(t);
                    if (t == 9 || t == 10)
                    {
                        // anneau sombre autour du blanc et du noir
                        GUI.color = gris ? teinteVerrou * new Color(0.05f, 0.05f, 0.05f, 1f) : new Color(0.05f, 0.05f, 0.05f, 1f);
                        GUI.DrawTexture(d, disque);
                        d = new Rect(d.x + 2f, d.y + 2f, d.width - 4f, d.height - 4f);
                    }
                    GUI.color = gris ? new Color(c.r * 0.45f, c.g * 0.45f, c.b * 0.45f, 0.8f) : c;
                    GUI.DrawTexture(d, disque);
                    GUI.color = Color.white;
                    GUI.Label(new Rect(gauche + (t - 1) * 28f, r.y + 40f, 24f, 24f), _infosTeintes[t - 1]);
                }
                GUI.Label(new Rect(gauche, r.y + 68f, droite - gauche - 8f, 26f), l.Legende, _sPetit);
            }
            else
            {
                int place = Mathf.Max(0, Mathf.FloorToInt((droite - gauche - 8f + (PasVignette - Vignette)) / PasVignette));
                int n = Mathf.Min(l.Cles.Length, place);
                for (int i = 0; i < n; i++)
                {
                    Rect v = new Rect(gauche + i * PasVignette, r.y + 40f, Vignette, Vignette);
                    GUI.color = new Color(0f, 0f, 0f, 0.25f);
                    GUI.DrawTexture(v, Ressources.Blanc);
                    Texture img = Miniatures.Image(l.Cles[i]);
                    GUI.color = gris ? teinteVerrou : Color.white;
                    if (img != null) GUI.DrawTexture(v, img, ScaleMode.ScaleToFit);
                    GUI.color = Color.white;
                    GUI.Label(v, l.Infos[i]);
                }
                float xl = gauche + n * PasVignette + 6f;
                float ll = droite - xl - 8f;
                if (ll >= 140f) GUI.Label(new Rect(xl, r.y + 40f, ll, Vignette), l.Legende, _sPetit);
            }
            GUI.color = Color.white;

            // colonne de droite : prix, bouton, état
            Rect c2 = new Rect(droite, r.y, ColonneDroite - 10f, r.height);
            if (l.Etat == 0)
            {
                Texture coche = Ressources.Image("coche_32");
                if (coche != null) GUI.DrawTexture(new Rect(c2.x, r.y + 34f, 32f, 32f), coche);
                GUI.Label(new Rect(c2.x + 40f, r.y + 30f, c2.width - 40f, 40f), l.Statut, _sTitreLigne);
                return;
            }
            Texture piece = Ressources.Image("points_16");
            float xp = c2.x;
            if (piece != null) { GUI.DrawTexture(new Rect(xp, r.y + 12f, 16f, 16f), piece); xp += 22f; }
            GUI.Label(new Rect(xp, r.y + 4f, c2.width - (xp - c2.x), 30f), l.Prix, _sTexte);
            if (l.Etat == 1 || l.Etat == 2)
            {
                bool confirme = Time.realtimeSinceStartup < _confirmerJusqua && _palierConfirme == p;
                bool ancienEtat = GUI.enabled;
                GUI.enabled = l.Etat == 1;
                GUIStyle st = l.Etat != 1 ? _sBoutonInactif : confirme ? _sBoutonConfirmer : _sBouton;
                if (GUI.Button(new Rect(c2.x, r.y + 34f, 170f, 34f), l.Bouton, st)) Cliquer(p, confirme);
                GUI.enabled = ancienEtat;
            }
            if (l.Statut != null) GUI.Label(new Rect(c2.x, r.y + 70f, c2.width, 26f), l.Statut, _sPetit);
        }

        static void Cliquer(int p, bool confirme)
        {
            if (p != Points.ProchainPalier) return;
            if (Plugin.ConfirmerDeblocage.Value && !confirme)
            {
                _palierConfirme = p;
                _confirmerJusqua = Time.realtimeSinceStartup + DelaiConfirmation;
                return;
            }
            _confirmerJusqua = -1f;
            Points.Debloquer();
            if (Points.PalierDebloque(p))
            {
                _eclatPalier = p;
                _eclatDebut = Time.realtimeSinceStartup;
            }
        }

        static void Fond(Rect r, Color c)
        {
            Color avant = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Ressources.Blanc);
            GUI.color = avant;
        }

        static void Cadre(Rect r, Color c)
        {
            Fond(new Rect(r.x, r.y, r.width, 2f), c);
            Fond(new Rect(r.x, r.yMax - 2f, r.width, 2f), c);
            Fond(new Rect(r.x, r.y, 2f, r.height), c);
            Fond(new Rect(r.xMax - 2f, r.y, 2f, r.height), c);
        }

        // ------------------------------------------------------------------ boutons IMGUI (écran titre, menu Échap)
        static void DessinerBoutons()
        {
            if (!Plugin.Activer.Value) return;
            // repli de l'écran titre : seulement quand le menu titre est affiché (pas pendant les logos et l'animation d'entrée)
            bool titre = Plugin.BoutonEcranTitre.Value && BoutonTitre.Repli && BoutonTitre.MenuVisible && EcranTitre;
            bool menu = !titre && Plugin.BoutonEnPartie.Value && Sources.NiveauPret && EnMenu();
            if (!titre && !menu) return;
            Styles();
            int v = Langue.Version;
            if (v != _versionBoutons || _bouton == null)
            {
                _versionBoutons = v;
                _bouton = Langue.T("Garde-robe", "Wardrobe");
                _boutonEnPartie = Langue.T("Garde-robe", "Wardrobe");
            }
            Matrix4x4 ancienne = GUI.matrix;
            float k = Echelle;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(k, k, 1f));
            float W = Screen.width / k, H = Screen.height / k;
            try
            {
                if (titre)
                {
                    // repli seulement : le bouton normal est la copie du bouton « Options » du menu (BoutonTitre).
                    // Hors de la colonne de gauche (qui le recouvrait) : à sa droite, aligné sur son bas ; colonne
                    // inconnue : en bas à droite de l'écran. Même taille que les boutons du jeu (255×59).
                    Rect r;
                    if (BoutonTitre.ColonneDroite >= 0f)
                    {
                        float x = Mathf.Min(BoutonTitre.ColonneDroite / k + 20f, W - 275f);
                        float y = Mathf.Clamp(BoutonTitre.ColonneBas / k - 99f, 20f, H - 79f);
                        r = new Rect(x, y, 255f, 59f);
                    }
                    else r = new Rect(W - 295f, H - 99f, 255f, 59f);
                    Texture icone = Ressources.Image("garderobe_32");
                    if (icone != null) GUI.DrawTexture(new Rect(r.x, r.y + 13f, 32f, 32f), icone);
                    if (GUI.Button(new Rect(r.x + 40f, r.y, r.width - 40f, r.height), _bouton, _sBoutonTitre)) Ouvrir(OrigineTitre);
                }
                else
                {
                    // sous les boutons du menu du jeu : bas de l'écran, centré
                    Rect r = new Rect((W - 260f) / 2f, H - 120f, 260f, 52f);
                    if (GUI.Button(r, _boutonEnPartie, _sBoutonMenu))
                    {
                        // le menu se ferme d'abord (sa propre pause et ses commandes), puis la fenêtre s'ouvre
                        try { InputModeController.ToggleMainMenu(); } catch { }
                        Ouvrir(OrigineMenu);
                    }
                }
            }
            finally { GUI.matrix = ancienne; }
        }

        // ------------------------------------------------------------------ pont Lua (Sources.RegisterClassPostfix)
        internal static bool BoutonsVisibles() { return Plugin.Activer.Value && Plugin.BoutonEnPartie.Value; }
    }
}

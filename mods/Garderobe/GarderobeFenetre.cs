// Fenêtre de la garde-robe (fiche docs/design/personnalisation-bricktrons.md, « Fenêtre de la garde-robe (V2) ») :
// voir les points de chaque type et les cinq paliers de chaque voie, et débloquer le prochain palier. L'habillage reste
// dans la roue du Bricktron.
//  - Refonte des paliers (20/12/2026) : un onglet par type de points sous l'en-tête (Invasion, Conquête ; Rival seulement
//    avec des points de Rival ou le plugin Rival chargé, « Tenues à venir »). Onglet ouvert : celui du mode de la partie,
//    sinon le dernier regardé dans la session, sinon Invasion. Cinq cartes par voie : chapeau, teinte, accessoire du
//    palier ; « Débloquer » achète dans la voie de l'onglet avec les points de son type.
//  - Ouverture : bouton Lua de la roue dentée du HUD (GameMenu.lua, section settings, CsrGarderobeOuvrir publiée par
//    Sources), et bouton « Garde-robe » de la colonne de gauche du menu titre et du menu Échap, juste avant « Quitter »
//    (copie uGUI d'un bouton du menu, BoutonTitre : ces menus sont des prefabs uGUI, pas du LUI). Bouton IMGUI à droite
//    de la colonne seulement en repli (copie impossible ou « Quitter » introuvable), jamais sur un sous-menu.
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
// Aucune allocation par image fenêtre ouverte : textes refaits seulement quand les points (Points.Version), l'onglet,
// les prix, la langue ou l'état de confirmation changent.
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
        const float HauteurCarte = 100f, Ecart = 6f, ColonneDroite = 300f, Vignette = 52f, PasVignette = 58f, Onglets = 36f;
        const string GuidRival = "fr.kiwisavage.castlestoryrework.rival";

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
        static int _palierConfirme, _eclatPalier, _eclatVoie;
        // onglet affiché (type de points) et dernier onglet choisi dans la session (écran titre, modes sans type)
        static int _onglet = Points.Invasion, _dernierOnglet = Points.Invasion;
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

        internal static bool EnMenu() { try { return InputModeController.IsInMenu(); } catch { return false; } }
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
            int type = Points.TypeCourant;
            _onglet = type == Points.Invasion || type == Points.Conquete || (type == Points.Rival && OngletRival()) ? type : _dernierOnglet;
            if (_onglet == Points.Rival && !OngletRival()) _onglet = Points.Invasion;
            Miniatures.Demander(TailleVignette());
            JournalNettete();
            Bloqueur(true);
            _etaitMenu = _pret && EnMenu();
            _vuHorsMenu = !_etaitMenu;
            _pauseFaite = false;
            _pauseVoulue = _pret && Plugin.PauseFenetre.Value && !Multijoueur() && !EnPause();
            _contexteMenu = false;
            if (_pret && !_etaitMenu) EntrerContexteMenu();
            Plugin.Log.LogInfo("[Garde-robe] Fenêtre ouverte (" + (origine == OrigineTitre ? "écran titre" : origine == OrigineMenu ? "menu Échap" : "roue dentée") +
                               ", onglet " + Points.NomTypeFr(_onglet) + " ; Invasion " + Points.Solde(Points.Invasion) +
                               ", Conquête " + Points.Solde(Points.Conquete) + ", Rival " + Points.Solde(Points.Rival) + ").");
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
            public int Chapeau, Teinte, Sac;    // objets du palier (0 : aucun)
            public GUIContent InfoChapeau, InfoTeinte, InfoSac;   // infobulles (nom ; voie et palier si verrouillé)
        }

        static readonly Ligne[] _lignes = new Ligne[Catalogue.NombrePaliers];
        static readonly string[] _titresOnglets = new string[Points.NombreTypes];
        static int _signature;
        static bool _textesPrets;
        static string _titreFenetre, _total, _prochain, _pourcent, _essai, _piedTexte, _fermer, _aVenir, _aVenirDetail;
        static float _progression;
        static readonly GUIContent _contenu = new GUIContent();
        static string _bouton;
        static int _versionBoutons = -1;

        /// <summary>Onglet Rival : seulement avec des points de Rival ou le plugin Rival chargé.</summary>
        static bool OngletRival()
        {
            if (Points.Propres(Points.Rival) > 0) return true;
            try { return BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey(GuidRival); }
            catch { return false; }
        }

        static int Signature()
        {
            unchecked
            {
                int s = Points.Version;
                s = s * 31 + _onglet;
                s = s * 31 + (Plugin.ToutDebloquer.Value ? 1 : 0);
                s = s * 31 + (Plugin.ReserveCommune.Value ? 1 : 0);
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

        static string Manque(int type, int n)
        {
            return Langue.T("Il manque " + Points.TextePointsFr(type, n), Points.TextePointsEn(type, n) + " more needed");
        }

        static GUIContent Info(string nom, bool verrouille, int voie, int palier)
        {
            return new GUIContent(string.Empty, verrouille ? nom + "\n" + Catalogue.Origine(voie, palier) : nom);
        }

        static void Refaire()
        {
            bool tout = Plugin.ToutDebloquer.Value;
            int type = _onglet;
            int voie = Points.VoieDuType(type);
            int prochain = Points.ProchainPalier(voie);
            int solde = Points.Solde(type);
            bool confirme = Time.realtimeSinceStartup < _confirmerJusqua;

            _titreFenetre = Langue.T("GARDE-ROBE", "WARDROBE");
            _titresOnglets[Points.Invasion] = "Invasion · " + Points.Nombre(Points.Solde(Points.Invasion));
            _titresOnglets[Points.Conquete] = Langue.T("Conquête", "Conquest") + " · " + Points.Nombre(Points.Solde(Points.Conquete));
            _titresOnglets[Points.Rival] = "Rival · " + Points.Nombre(Points.Solde(Points.Rival));
            _total = Points.TextePoints(type, solde);
            _aVenir = Langue.T("Tenues à venir", "Outfits coming later");
            _aVenirDetail = Langue.T("Les points de Rival se gagnent dès maintenant ; ils serviront aux tenues de Rival.",
                                     "Rival points are earned now; they will buy the Rival outfits.");
            if (voie == Catalogue.HorsVoie)
            {
                _prochain = _aVenir;
                _progression = -1f;
                _pourcent = null;
            }
            else if (tout || prochain == 0)
            {
                _prochain = type == Points.Invasion ? Langue.T("Toutes les tenues d'Invasion sont débloquées", "All Invasion outfits unlocked")
                                                    : Langue.T("Toutes les tenues de Conquête sont débloquées", "All Conquest outfits unlocked");
                _progression = -1f;
                _pourcent = null;
            }
            else
            {
                int prix = Points.Prix(prochain);
                _prochain = Langue.T("Prochain palier : ", "Next tier: ") + prochain + " (" + Points.TextePoints(type, prix) + ")";
                _progression = prix <= 0 ? 1f : Mathf.Clamp01((float)solde / prix);
                _pourcent = Mathf.FloorToInt(_progression * 100f) + " %";
            }
            _essai = tout ? Langue.T("(mode essai : tout débloqué)", "(test mode: everything unlocked)") : null;
            _piedTexte = _titre
                ? Langue.T("Habillez vos Bricktrons en partie : clic droit maintenu sur un Bricktron, puis « Garde-robe ».",
                           "Dress your Bricktrons in game: hold right-click on a Bricktron, then \"Wardrobe\".")
                : Langue.T("Points : construire, récolter, passer les jours ; vagues en Invasion, cristaux et victoire en Conquête.",
                           "Points: build, gather, survive days; waves in Invasion, crystals and victory in Conquest.");
            _fermer = Langue.T("Fermer", "Close");
            if (voie == Catalogue.HorsVoie) return;

            for (int p = 1; p <= Catalogue.NombrePaliers; p++)
            {
                var l = new Ligne();
                l.Chapeau = Catalogue.ChapeauDuPalier(voie, p);
                l.Teinte = Catalogue.TeinteDuPalier(voie, p);
                l.Sac = Catalogue.SacDuPalier(voie, p);
                l.Titre = Langue.T("Palier ", "Tier ") + p + " – " + Catalogue.TitrePalier(voie, p);
                int prix = Points.Prix(p);
                l.Prix = prix <= 0 ? Langue.T("Gratuit", "Free") : Points.TextePoints(type, prix);
                if (Points.PalierDebloque(voie, p)) { l.Etat = 0; l.Statut = Langue.T("Débloqué", "Unlocked"); }
                else if (p == prochain)
                {
                    l.Etat = solde >= prix ? 1 : 2;
                    l.Statut = l.Etat == 2 ? Manque(type, prix - solde) : null;
                    l.Bouton = confirme && _palierConfirme == p
                        ? Langue.T("Confirmer (-", "Confirm (-") + Points.Nombre(prix) + ")"
                        : Langue.T("Débloquer", "Unlock");
                }
                else { l.Etat = 3; l.Statut = Langue.T("Débloquez d'abord le palier ", "Unlock tier ") + prochain + Langue.T("", " first"); }
                bool verrou = l.Etat != 0;
                l.InfoChapeau = Info(Catalogue.NomChapeau(l.Chapeau), verrou, voie, p);
                l.InfoTeinte = Info(Catalogue.NomTeinte(l.Teinte), verrou, voie, p);
                l.InfoSac = Info(Catalogue.NomAccessoire(l.Sac), verrou, voie, p);
                l.Legende = Catalogue.ContenuPalier(voie, p);
                _lignes[p - 1] = l;
            }
        }

        // ------------------------------------------------------------------ styles (Habillage : palette et police du jeu)
        static GUIStyle _sTitre, _sTotal, _sTexte, _sPetit, _sTitreLigne, _sBouton, _sBoutonInactif, _sBoutonConfirmer,
            _sFermer, _sCroix, _sInfo, _sBoutonTitre, _sPanneau, _sCarte, _sBarre, _sOnglet, _sOngletActif;
        static readonly Color Jaune = Habillage.Or, Clair = Habillage.Clair;
        static int _versionStyles = -1;

        // Netteté (20/12/2026, retour : « les éléments sont assez flous ») : plus de GUI.matrix, qui tramait texte et
        // textures à la taille de référence avant de les étirer. La mise en page reste en unités de référence (écran de
        // 1080 px de haut) ; chaque rectangle passe par P (pixels réels, arrondis à l'entier) et chaque police est créée
        // à sa taille réelle (T). Images à leur taille exacte : Ressources.Icone, Ressources.DisqueDe, Miniatures.
        static float _k = 1f, _kJournal = -1f;

        static int T(int taille) { return Mathf.Max(1, Mathf.RoundToInt(taille * _k)); }
        static Rect P(Rect r) { return P(r.x, r.y, r.width, r.height); }
        static Rect P(float x, float y, float w, float h)
        {
            return new Rect(Mathf.Round(x * _k), Mathf.Round(y * _k),
                            w > 0f ? Mathf.Max(1f, Mathf.Round(w * _k)) : 0f, h > 0f ? Mathf.Max(1f, Mathf.Round(h * _k)) : 0f);
        }

        /// <summary>Côté des vignettes en pixels réels (taille de rendu des miniatures).</summary>
        static int TailleVignette() { return Mathf.Max(1, Mathf.RoundToInt(Vignette * Habillage.Echelle)); }

        static void JournalNettete()
        {
            float k = Habillage.Echelle;
            if (k == _kJournal) return;
            _kJournal = k;
            Plugin.Log.LogInfo("[Garde-robe] Netteté de la fenêtre : écran " + Screen.width + "×" + Screen.height + ", échelle " +
                               k.ToString("0.00") + " (sans GUI.matrix) ; polices " + Mathf.RoundToInt(26 * k) + " / " +
                               Mathf.RoundToInt(16 * k) + " / " + Mathf.RoundToInt(14 * k) + " px (titre, texte, petit), police " +
                               (Habillage.Police != null ? "du jeu « " + Habillage.Police.name + " »" : "IMGUI par défaut") +
                               " ; textures de l'habillage ×" + Habillage.Facteur + " en 9 tranches ; miniatures affichées " +
                               Miniatures.TailleAffichee + " px, rendues " + Miniatures.TailleRendu + " px puis réduites.");
        }

        static void Styles()
        {
            Habillage.Preparer();
            float k = Habillage.Echelle;
            if (k != _k)
            {
                // résolution changée : icônes, disques et miniatures refaits à la nouvelle taille, défilement remis en haut
                _k = k;
                Ressources.ViderTailles();
                _defile = Vector2.zero;
                if (Ouverte && TailleVignette() != Miniatures.TailleAffichee) Miniatures.Demander(TailleVignette());
                if (Ouverte) JournalNettete();
            }
            if (_sTitre != null && _versionStyles == Habillage.Version) return;
            _versionStyles = Habillage.Version;
            _sTitre = Habillage.Texte(T(26), FontStyle.Bold, Jaune, TextAnchor.MiddleLeft, false);
            _sTotal = Habillage.Texte(T(28), FontStyle.Bold, Jaune, TextAnchor.MiddleLeft, false);
            _sTexte = Habillage.Texte(T(16), FontStyle.Normal, Clair, TextAnchor.MiddleLeft, true);
            _sPetit = Habillage.Texte(T(14), FontStyle.Normal, Clair, TextAnchor.MiddleLeft, true);
            _sTitreLigne = Habillage.Texte(T(20), FontStyle.Bold, Clair, TextAnchor.MiddleLeft, false);
            _sBouton = Habillage.Bouton(T(16));
            _sBoutonInactif = Habillage.BoutonInactif(T(16));
            _sBoutonConfirmer = Habillage.BoutonConfirmer(T(16));
            _sFermer = Habillage.Bouton(T(16));
            _sCroix = Habillage.Croix(T(18));
            _sInfo = Habillage.Infobulle(T(14));
            _sBoutonTitre = Habillage.Texte(T(24), FontStyle.Normal, Jaune, TextAnchor.MiddleLeft, false);
            _sBoutonTitre.hover.textColor = Color.white;
            _sPanneau = Habillage.Fond(Habillage.Panneau, 12);
            _sCarte = Habillage.Fond(Habillage.Carte, 8);
            _sBarre = Habillage.Fond(Habillage.BarreFond, 4);
            _sOnglet = Habillage.Texte(T(18), FontStyle.Normal, Clair, TextAnchor.MiddleCenter, false);
            _sOnglet.hover.textColor = Jaune;
            _sOngletActif = Habillage.Texte(T(18), FontStyle.Bold, Jaune, TextAnchor.MiddleCenter, false);
        }

        // ------------------------------------------------------------------ dessin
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

            Color ancienneCouleur = GUI.color, ancienFond = GUI.backgroundColor;
            GUISkin ancienSkin = GUI.skin;
            float W = Screen.width / _k, H = Screen.height / _k;   // écran en unités de référence
            try
            {
                GUI.skin = Habillage.Skin(ancienSkin);
                GUI.depth = -1000;
                Event ev = Event.current;
                if (ev.type == EventType.KeyDown && ev.keyCode == KeyCode.Escape) { ev.Use(); Fermer(true); return; }

                // voile
                Fond(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.55f));

                float w = Mathf.Min(LargeurRef, W * 0.92f), h = Mathf.Min(HauteurRef, H * 0.92f);
                Rect f = new Rect(Mathf.Round((W - w) / 2f), Mathf.Round((H - h) / 2f), Mathf.Round(w), Mathf.Round(h));
                w = f.width; h = f.height;
                if (Event.current.type == EventType.Repaint) _sPanneau.Draw(P(f), false, false, false, false);

                DessinerEntete(new Rect(f.x + Marge, f.y + 8f, w - 2f * Marge, Entete - 8f));
                // filet doré sous l'en-tête et au-dessus du pied
                Fond(new Rect(f.x + Marge, f.y + Entete - 5f, w - 2f * Marge, 1f), new Color(0.80f, 0.62f, 0.27f, 0.6f));
                Fond(new Rect(f.x + Marge, f.yMax - Pied + 1f, w - 2f * Marge, 1f), new Color(0.80f, 0.62f, 0.27f, 0.6f));

                // onglets (un par type de points), puis les cinq paliers de la voie de l'onglet
                DessinerOnglets(new Rect(f.x + Marge, f.y + Entete, w - 2f * Marge, Onglets - 4f));
                Rect zone = new Rect(f.x + Marge, f.y + Entete + Onglets, w - 2f * Marge, h - Entete - Onglets - Pied);
                if (Points.VoieDuType(_onglet) == Catalogue.HorsVoie)
                {
                    GUI.Label(P(zone.x, zone.y + 40f, zone.width, 40f), _aVenir, _sTitreLigne);
                    GUI.Label(P(zone.x, zone.y + 84f, zone.width, 30f), _aVenirDetail, _sTexte);
                }
                else
                {
                    float hauteurTotale = Catalogue.NombrePaliers * HauteurCarte + (Catalogue.NombrePaliers - 1) * Ecart;
                    bool defile = hauteurTotale > zone.height;
                    float largeurCarte = zone.width - (defile ? 20f : 0f);
                    // groupe en pixels ; ses enfants, en unités relatives au groupe, passent aussi par P
                    if (defile) _defile = GUI.BeginScrollView(P(zone), _defile, P(0f, 0f, largeurCarte, hauteurTotale));
                    else GUI.BeginGroup(P(zone));
                    for (int p = 1; p <= Catalogue.NombrePaliers; p++)
                        DessinerLigne(p, new Rect(0f, (p - 1) * (HauteurCarte + Ecart), largeurCarte, HauteurCarte));
                    if (defile) GUI.EndScrollView();
                    else GUI.EndGroup();
                }

                // pied
                Rect pied = new Rect(f.x + Marge, f.yMax - Pied + 6f, w - 2f * Marge, Pied - 12f);
                GUI.Label(P(pied.x, pied.y, pied.width - 170f, pied.height), _piedTexte, _sPetit);
                if (GUI.Button(P(pied.xMax - 150f, pied.y + (pied.height - 36f) / 2f, 150f, 36f), _fermer, _sFermer)) { Fermer(false); return; }

                // infobulle (taille mesurée en pixels, posée en pixels)
                string info = GUI.tooltip;
                if (!string.IsNullOrEmpty(info))
                {
                    _contenu.text = info;
                    Vector2 t = _sInfo.CalcSize(_contenu);
                    Vector2 souris = ev.mousePosition;
                    float ecartX = Mathf.Round(16f * _k), ecartY = Mathf.Round(18f * _k);
                    Rect r = new Rect(Mathf.Round(souris.x + ecartX), Mathf.Round(souris.y + ecartY),
                                      Mathf.Ceil(t.x + 16f * _k), Mathf.Ceil(t.y + 8f * _k));
                    if (r.xMax > Screen.width) r.x = Screen.width - r.width;
                    if (r.yMax > Screen.height) r.y = Mathf.Round(souris.y - r.height - 4f * _k);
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
                GUI.color = ancienneCouleur;
                GUI.backgroundColor = ancienFond;
            }
        }

        // bande des onglets : Invasion, Conquête, et Rival s'il y a lieu ; l'onglet actif est souligné d'or
        static void DessinerOnglets(Rect r)
        {
            bool rival = OngletRival() || _onglet == Points.Rival;
            float x = r.x, lo = 220f;
            for (int type = Points.Invasion; type <= Points.Rival; type++)
            {
                if (type == Points.Rival && !rival) continue;
                Rect b = new Rect(x, r.y, lo, r.height);
                bool actif = type == _onglet;
                if (actif)
                {
                    Fond(b, new Color(0.35f, 0.27f, 0.10f, 0.6f));
                    Fond(new Rect(b.x, b.yMax - 2f, b.width, 2f), Jaune);
                }
                if (GUI.Button(P(b), _titresOnglets[type], actif ? _sOngletActif : _sOnglet) && !actif)
                {
                    _onglet = type;
                    _dernierOnglet = type;
                    _confirmerJusqua = -1f;
                    _defile = Vector2.zero;
                }
                x += lo + 6f;
            }
        }

        // icône « prefixe » dans un carré de « cote » unités, dessinée à sa taille exacte en pixels ; faux si absente
        static bool Icone(string prefixe, float x, float y, float cote)
        {
            Rect r = P(x, y, cote, cote);
            Texture2D t = Ressources.Icone(prefixe, (int)r.width);
            if (t == null) return false;
            if (t.width != (int)r.width)
            {
                // variante plus petite que le carré (aucune plus grande) : taille native, centrée
                float n = Mathf.Min(t.width, r.width);
                r = new Rect(Mathf.Round(r.x + (r.width - n) / 2f), Mathf.Round(r.y + (r.height - n) / 2f), n, n);
            }
            GUI.DrawTexture(r, t);
            return true;
        }

        static void DessinerEntete(Rect r)
        {
            float x = r.x;
            if (Icone("garderobe", x, r.y + 4f, 32f)) x += 40f;
            GUI.Label(P(x, r.y, 300f, 40f), _titreFenetre, _sTitre);
            if (_essai != null) GUI.Label(P(x + 210f, r.y + 6f, r.width - x + r.x - 260f, 30f), _essai, _sPetit);
            if (GUI.Button(P(r.xMax - 32f, r.y + 4f, 32f, 32f), "X", _sCroix)) { Fermer(false); return; }

            float y = r.y + 44f;
            x = r.x;
            if (Icone("points", x, y + 6f, 24f)) x += 30f;
            _contenu.text = _total;
            float lt = Mathf.Ceil(_sTotal.CalcSize(_contenu).x / _k);
            GUI.Label(P(x, y, lt + 4f, 36f), _total, _sTotal);
            x += lt + 24f;
            _contenu.text = _prochain;
            float lp = Mathf.Ceil(_sTexte.CalcSize(_contenu).x / _k);
            GUI.Label(P(x, y, lp + 4f, 36f), _prochain, _sTexte);
            x += lp + 20f;
            if (_progression >= 0f && x + 230f <= r.xMax)
            {
                Rect barre = new Rect(x, y + 10f, 170f, 16f);
                if (Event.current.type == EventType.Repaint)
                {
                    Rect pb = P(barre);
                    _sBarre.Draw(pb, false, false, false, false);
                    float bord = Mathf.Max(1f, Mathf.Round(2f * _k));
                    float plein = Mathf.Round((pb.width - 2f * bord) * _progression);
                    if (plein >= 1f) GUI.DrawTexture(new Rect(pb.x + bord, pb.y + bord, plein, pb.height - 2f * bord), Habillage.BarreRemplie);
                }
                GUI.Label(P(barre.xMax + 8f, y, 60f, 36f), _pourcent, _sTexte);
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
            if (p == _eclatPalier && Points.VoieDuType(_onglet) == _eclatVoie)
            {
                float e = 1f - (Time.realtimeSinceStartup - _eclatDebut) / DureeEclat;
                if (e > 0f) fond = Color.Lerp(fond, new Color(0.55f, 0.75f, 0.45f, 0.95f), e);
            }
            if (Event.current.type == EventType.Repaint)
            {
                Color avant = GUI.backgroundColor;
                GUI.backgroundColor = new Color(fond.r * 1.6f, fond.g * 1.6f, fond.b * 1.6f, fond.a);
                _sCarte.Draw(P(r), false, false, false, false);
                GUI.backgroundColor = avant;
            }
            if (l.Etat == 1) Cadre(r, Jaune);

            // pictogramme et titre
            Icone(l.Etat == 0 ? "coche" : l.Etat == 3 ? "cadenas" : "points", r.x + 10f, r.y + 8f, 24f);
            float gauche = r.x + 42f, droite = r.xMax - ColonneDroite;
            GUI.Label(P(gauche, r.y + 2f, droite - gauche - 8f, 34f), l.Titre, _sTitreLigne);

            // contenu : vignette du chapeau, pastille de la teinte, vignette de l'accessoire, puis leurs noms
            bool gris = l.Etat != 0;
            Color teinteVerrou = new Color(0.45f, 0.45f, 0.45f, 0.8f);
            float x = gauche;
            Vignette_(new Rect(x, r.y + 40f, Vignette, Vignette), l.Chapeau > 0 && !Catalogue.Chapeaux[l.Chapeau].Absent ? Miniatures.Cle(true, l.Chapeau) : -1, gris, teinteVerrou, l.InfoChapeau);
            x += PasVignette;
            if (l.Teinte > 0)
            {
                // pastille et son contour sombre dessinés à leur taille exacte en pixels
                Rect d = P(x + 14f, r.y + 54f, 24f, 24f);
                float b = Mathf.Max(1f, Mathf.Round(2f * _k));
                Rect dc = new Rect(d.x - b, d.y - b, d.width + 2f * b, d.height + 2f * b);
                Color c = Catalogue.CouleurTeinte(l.Teinte);
                GUI.color = new Color(0.05f, 0.05f, 0.05f, 1f);
                GUI.DrawTexture(dc, Ressources.DisqueDe((int)dc.width));
                GUI.color = gris ? new Color(c.r * 0.45f, c.g * 0.45f, c.b * 0.45f, 0.8f) : c;
                GUI.DrawTexture(d, Ressources.DisqueDe((int)d.width));
                GUI.color = Color.white;
                GUI.Label(P(x, r.y + 40f, Vignette, Vignette), l.InfoTeinte);
                x += PasVignette;
            }
            Vignette_(new Rect(x, r.y + 40f, Vignette, Vignette), l.Sac > 0 && !Catalogue.Accessoires[l.Sac].Absent ? Miniatures.Cle(false, l.Sac) : -1, gris, teinteVerrou, l.InfoSac);
            x += PasVignette;
            float xl = x + 6f;
            float ll = droite - xl - 8f;
            if (ll >= 140f) GUI.Label(P(xl, r.y + 40f, ll, Vignette), l.Legende, _sPetit);
            GUI.color = Color.white;

            // colonne de droite : prix, bouton, état
            Rect c2 = new Rect(droite, r.y, ColonneDroite - 10f, r.height);
            if (l.Etat == 0)
            {
                Icone("coche", c2.x, r.y + 34f, 32f);
                GUI.Label(P(c2.x + 40f, r.y + 30f, c2.width - 40f, 40f), l.Statut, _sTitreLigne);
                return;
            }
            float xp = c2.x;
            if (Icone("points", xp, r.y + 12f, 16f)) xp += 22f;
            GUI.Label(P(xp, r.y + 4f, c2.width - (xp - c2.x), 30f), l.Prix, _sTexte);
            if (l.Etat == 1 || l.Etat == 2)
            {
                bool confirme = Time.realtimeSinceStartup < _confirmerJusqua && _palierConfirme == p;
                bool ancienEtat = GUI.enabled;
                GUI.enabled = l.Etat == 1;
                GUIStyle st = l.Etat != 1 ? _sBoutonInactif : confirme ? _sBoutonConfirmer : _sBouton;
                if (GUI.Button(P(c2.x, r.y + 34f, 170f, 34f), l.Bouton, st)) Cliquer(p, confirme);
                GUI.enabled = ancienEtat;
            }
            if (l.Statut != null) GUI.Label(P(c2.x, r.y + 70f, c2.width, 26f), l.Statut, _sPetit);
        }

        // vignette : fond sombre, puis la miniature (déjà à la taille de la vignette en pixels : dessinée pixel pour pixel)
        static void Vignette_(Rect v, int cle, bool gris, Color teinteVerrou, GUIContent info)
        {
            Rect pv = P(v);
            GUI.color = new Color(0f, 0f, 0f, 0.25f);
            GUI.DrawTexture(pv, Ressources.Blanc);
            Texture img = cle < 0 ? null : Miniatures.Image(cle);
            GUI.color = gris ? teinteVerrou : Color.white;
            if (img != null)
            {
                if (img.width == (int)pv.width && img.height == (int)pv.height) GUI.DrawTexture(pv, img);
                else GUI.DrawTexture(pv, img, ScaleMode.ScaleToFit);
            }
            GUI.color = Color.white;
            GUI.Label(pv, info);
        }

        static void Cliquer(int p, bool confirme)
        {
            int voie = Points.VoieDuType(_onglet);
            if (voie == Catalogue.HorsVoie || p != Points.ProchainPalier(voie)) return;
            if (Plugin.ConfirmerDeblocage.Value && !confirme)
            {
                _palierConfirme = p;
                _confirmerJusqua = Time.realtimeSinceStartup + DelaiConfirmation;
                return;
            }
            _confirmerJusqua = -1f;
            Points.Debloquer(voie);
            if (Points.PalierDebloque(voie, p))
            {
                _eclatPalier = p;
                _eclatVoie = voie;
                _eclatDebut = Time.realtimeSinceStartup;
            }
        }

        // aplat de couleur (rectangle en unités de référence, posé en pixels entiers)
        static void Fond(Rect r, Color c)
        {
            Color avant = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(P(r), Ressources.Blanc);
            GUI.color = avant;
        }

        static void Cadre(Rect r, Color c)
        {
            Fond(new Rect(r.x, r.y, r.width, 2f), c);
            Fond(new Rect(r.x, r.yMax - 2f, r.width, 2f), c);
            Fond(new Rect(r.x, r.y, 2f, r.height), c);
            Fond(new Rect(r.xMax - 2f, r.y, 2f, r.height), c);
        }

        // ------------------------------------------------------------------ bouton IMGUI de repli (écran titre, menu Échap)
        // Le bouton normal est la copie d'un bouton du menu, dans la colonne de gauche affichée, avant « Quitter » ou
        // « Retour » (BoutonTitre).
        // Celui-ci n'est dessiné que si cette copie a échoué ou reste introuvable, et seulement menu affiché : un seul
        // bouton visible à la fois.
        static void DessinerBoutons()
        {
            if (!Plugin.Activer.Value || !BoutonTitre.Repli || !BoutonTitre.MenuVisible) return;
            bool titre = Plugin.BoutonEcranTitre.Value && EcranTitre;
            bool menu = !titre && BoutonsVisibles() && Sources.NiveauPret && EnMenu();
            if (!titre && !menu) return;
            Styles();
            int v = Langue.Version;
            if (v != _versionBoutons || _bouton == null)
            {
                _versionBoutons = v;
                _bouton = Langue.T("Garde-robe", "Wardrobe");
            }
            float k = _k;
            float W = Screen.width / k, H = Screen.height / k;
            {
                // hors de la colonne de gauche (qui le recouvrait) : à sa droite, aligné sur son bas ; colonne
                // inconnue : en bas à droite de l'écran. Même taille que les boutons du jeu (255×59).
                Rect r;
                if (BoutonTitre.ColonneDroite >= 0f)
                {
                    float x = Mathf.Min(BoutonTitre.ColonneDroite / k + 20f, W - 275f);
                    float y = Mathf.Clamp(BoutonTitre.ColonneBas / k - 99f, 20f, H - 79f);
                    r = new Rect(x, y, 255f, 59f);
                }
                else r = new Rect(W - 295f, H - 99f, 255f, 59f);
                Icone("garderobe", r.x, r.y + 13f, 32f);
                if (GUI.Button(P(r.x + 40f, r.y, r.width - 40f, r.height), _bouton, _sBoutonTitre))
                {
                    if (titre) Ouvrir(OrigineTitre);
                    else
                    {
                        // le menu se ferme d'abord (sa propre pause et ses commandes), puis la fenêtre s'ouvre
                        try { InputModeController.ToggleMainMenu(); } catch { }
                        Ouvrir(OrigineMenu);
                    }
                }
            }
        }

        // ------------------------------------------------------------------ pont Lua (Sources.RegisterClassPostfix)
        internal static bool BoutonsVisibles() { return Plugin.Activer.Value && Plugin.BoutonEnPartie.Value; }
    }
}

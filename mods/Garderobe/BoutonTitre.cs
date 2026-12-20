// Bouton « Garde-robe » dans la colonne de gauche du vrai menu du jeu : écran titre ET menu Échap en partie, toujours
// au même endroit, juste avant « Quitter » (demande de l'utilisateur du 20/12/2026 : « laisser le bouton toujours au
// même endroit dans la barre de gauche, même en jeu »).
// Pourquoi pas une superposition Lua : ces menus ne sont pas faits en LUI. Les fichiers Info/Lua/LUI/Menus/Title/*
// (TitleMenu.lua, BackgroundMenu.lua) ne sont chargés par personne : un bouton ajouté à TitleMenu.lua ne s'afficherait jamais.
// Structure réelle (prefab dans sharedassets1) : la colonne de gauche est un Container (« Left: Main », aussi
// « Left: Ingame »). Ses boutons ne sont pas dans le prefab : Container.Populate les crée à l'exécution à partir de sa
// liste `items` (Container.Item : localizeTitle « ##mainmenu_play », « ##mainmenu_options », « ##mainmenu_exit » pour le
// titre, « Return », « Save Game », « Quit » pour le menu en partie, filtrés par menuContext), et Container.Apply écrit
// le texte traduit dans Containee.title (majuscules : Item.IsTitleCaps). Aucun LegacySimpleTextLocalizer ne porte la clé
// sur le bouton : c'est pour cela que la première recherche (par localiseur) ne trouvait rien.
// Ce qui est fait, dans chaque contexte (écran titre ; menu Échap en partie) : on cherche l'item « Quitter » affiché
// (« ##mainmenu_exit » ou « Quit »), on copie un voisin du même parent (« Options », sinon « Save Game », « Return »,
// sinon « Quitter » lui-même) et on pose la copie juste avant « Quitter » :
//  - les localiseurs éventuels de la copie sont retirés et son texte devient « Garde-robe » / « Wardrobe » ;
//  - la copie est détachée du Container (Containee.container = null, appels persistants vers un Containee ou vers un
//    objet hors de la copie coupés) : un clic ne déclenche pas « Options » ; son clic ouvre la fenêtre (en partie, après
//    avoir refermé le menu) et joue le son du menu ;
//  - elle suit l'état actif de « Quitter », l'opacité de son modèle, BoutonEcranTitre (titre) et BoutonEnPartie /
//    CsrGarderobeBoutons (en partie) ; toutes les 0,5 s, elle est remise juste avant « Quitter » si le Container a
//    réordonné ses boutons ; refaite si le menu est reconstruit ou si le contexte change.
// Repli : si « Quitter » reste introuvable 15 s dans un menu affiché, ou si la copie échoue, le bouton IMGUI de
// GarderobeFenetre reprend, à droite de la colonne, avec une ligne au journal (et, si rien n'est trouvé, un court relevé
// des boutons à l'écran, une fois par contexte). Il n'est dessiné que quand le menu est affiché (MenuVisible).
// Copie posée dès que « Quitter » est là (Container.OnEnable repeuple la colonne à chaque ouverture du menu) : la liste
// de la colonne connue est relue à chaque image tant que la copie manque, sans allocation ; recherche dans toute la scène
// toutes les 0,5 s seulement sans colonne connue. Colonne connue mais cachée (sous-menu) : ni recherche, ni délai de
// repli, ni bouton de repli.
using System;
using System.Collections.Generic;
using System.Text;
using Brix.Audio;
using Brix.Input;
using Brix.UI.Scripts;
using CastleStoryRework.Commun;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CastleStoryRework.Garderobe
{
    internal static class BoutonTitre
    {
        static readonly string[] Quitter = { "##mainmenu_exit", "Quit" };
        static readonly string[] Modeles = { "##mainmenu_options", "Save Game", "Return" };
        const float DelaiRepli = 15f;
        internal const int Aucun = 0, Titre = 1, EnJeu = 2;

        static GameObject _copie, _modele;
        static Transform _quitter;                    // « Quitter » devant lequel la copie est posée
        static CanvasGroup _groupeCopie, _groupeModele;
        static Text _texte;
        static Text[] _sousTextes, _echos;   // sous-titres du modèle / copies du texte principal (ombre, contour…)
        static bool _majuscules, _copieFaite, _avecDisposition, _avertiRang;
        // par contexte (Aucun, Titre, EnJeu) : copie tombée en exception (plus d'essai), avertissement donné, copie annoncée
        static readonly bool[] _abandon = new bool[3], _avertiEchec = new bool[3], _annonce = new bool[3];
        static int _versionLangue = -1, _ctxCopie, _dernierCtx;
        static float _prochainEssai, _prochainRang, _debutRecherche = -1f;
        static Container _conteneurSon;                                  // conteneur des sons de la copie
        static readonly Container[] _colonnes = new Container[3];       // colonne trouvée, par contexte
        static Containee _ceVu;                       // dernier bouton de menu visible (test sans recherche)
        static bool _diagFait;

        /// <summary>Vrai quand le bouton IMGUI de repli doit être dessiné (copie absente après le délai ou impossible).</summary>
        internal static bool Repli;
        /// <summary>Vrai quand le menu (titre ou Échap) est affiché et utilisable (pas pendant les logos ni l'animation d'entrée).</summary>
        internal static bool MenuVisible;
        /// <summary>Contexte du dernier menu vu : Titre ou EnJeu (pour le clic du bouton de repli).</summary>
        internal static int Contexte;
        /// <summary>Bord droit et bas de la colonne de gauche, en pixels d'écran (x &lt; 0 : inconnue).</summary>
        internal static float ColonneDroite = -1f, ColonneBas = -1f;

        // contexte où le bouton est voulu maintenant : écran titre, ou menu Échap ouvert en partie
        static int ContexteActuel()
        {
            if (!Plugin.Activer.Value) return Aucun;
            if (GarderobeFenetre.EcranTitre) return Plugin.BoutonEcranTitre.Value ? Titre : Aucun;
            if (Sources.NiveauPret && GarderobeFenetre.BoutonsVisibles() && GarderobeFenetre.EnMenu()) return EnJeu;
            return Aucun;
        }

        // la copie d'un contexte a-t-elle encore le droit d'exister (menu Échap fermé : oui, elle est cachée avec lui)
        static bool Autorise(int ctx)
        {
            if (!Plugin.Activer.Value) return false;
            if (ctx == Titre) return Plugin.BoutonEcranTitre.Value && GarderobeFenetre.EcranTitre;
            if (ctx == EnJeu) return Sources.NiveauPret && GarderobeFenetre.BoutonsVisibles();
            return false;
        }

        internal static void Tick()
        {
            int ctx = ContexteActuel();
            if (ctx != Aucun && ctx != _dernierCtx)
            {
                // nouveau contexte : délai de repli et relevé repartent de zéro
                _dernierCtx = ctx;
                Repli = false;
                _diagFait = false;
                _debutRecherche = -1f;
                ColonneDroite = ColonneBas = -1f;
            }
            if (ctx != Aucun) Contexte = ctx;
            else { MenuVisible = false; _debutRecherche = -1f; }

            float t = Time.realtimeSinceStartup;
            if (_copieFaite)
            {
                if (_copie == null || _modele == null || _quitter == null) Oublier();   // menu reconstruit, scène rechargée
                else
                {
                    bool visible = Autorise(_ctxCopie) && _quitter.gameObject.activeSelf;
                    if (_copie.activeSelf != visible) _copie.SetActive(visible);
                    if (visible)
                    {
                        if (_groupeModele != null && _groupeCopie != null)
                        {
                            _groupeCopie.alpha = _groupeModele.alpha;
                            _groupeCopie.interactable = _groupeModele.interactable;
                            _groupeCopie.blocksRaycasts = _groupeModele.blocksRaycasts;
                        }
                        if (_versionLangue != Langue.Version) Textes();
                        if (t >= _prochainRang) { _prochainRang = t + 0.5f; Rang(); }
                        MenuVisible = ctx == _ctxCopie;
                        return;
                    }
                    // copie cachée : rien à faire hors menu ; dans le même contexte, on ne la refait que si un autre
                    // « Quitter » est affiché (Container repeuplé pour un autre menu)
                    if (ctx == Aucun) return;
                    if (ctx == _ctxCopie)
                    {
                        if (t < _prochainEssai) return;
                        _prochainEssai = t + 0.5f;
                        Containee m; Container.Item im; string cm;
                        Containee q = Chercher(ctx, true, out m, out im, out cm);
                        if (q == null || q.transform == _quitter) return;
                    }
                    Oublier();
                }
            }
            if (ctx == Aucun) return;

            // colonne connue mais cachée (sous-menu Jouer, Options, Save… ouvert) : le délai de repli n'avance pas et
            // le bouton de repli ne se dessine pas par-dessus le sous-menu
            Container cache = _colonnes[ctx];
            if (cache != null && !cache.gameObject.activeInHierarchy)
            {
                _debutRecherche = -1f;
                MenuVisible = false;
                return;
            }
            // colonne connue et affichée : regardée à chaque image (sa liste seulement, sans allocation), pour poser la
            // copie dès que Container.OnEnable a repeuplé la colonne ; recherche dans toute la scène toutes les 0,5 s
            // (2 s une fois le repli affiché)
            bool complet = t >= _prochainEssai;
            if (cache == null && !complet) return;
            if (complet) _prochainEssai = t + (Repli ? 2f : 0.5f);
            if (_debutRecherche < 0f) _debutRecherche = t;

            Containee modele;
            Container.Item item;
            string cle;
            Containee quitter = Chercher(ctx, complet, out modele, out item, out cle);
            // sans « Quitter », l'état du menu n'est réévalué qu'aux recherches complètes (AutreMenuVisible peut parcourir la scène)
            if (quitter != null) MenuVisible = Visible(quitter);
            else if (complet) MenuVisible = ctx == EnJeu || AutreMenuVisible();
            if (quitter != null && MenuVisible) Colonne(quitter);
            // copie déjà tentée et tombée en exception dans ce contexte : pas de nouvel Instantiate/Destroy, le bouton
            // IMGUI reste (seulement menu affiché : MenuVisible)
            if (_abandon[ctx]) { Repli = true; return; }

            // copie posée dès que « Quitter » est là, sans attendre la fin de l'animation d'entrée : elle suit l'opacité
            // de son modèle
            if (quitter != null && Copier(quitter, modele, item, cle, ctx))
            {
                if (Repli) Plugin.Log.LogInfo("[Garde-robe] Bouton du menu trouvé après coup : le bouton IMGUI de repli s'efface.");
                Repli = false;
                return;
            }
            if (!Repli && MenuVisible && t - _debutRecherche > DelaiRepli)
            {
                Repli = true;
                Plugin.Log.LogWarning("[Garde-robe] Bouton « Quitter » du " + NomContexte(ctx) + " introuvable après " + DelaiRepli +
                                      " s : bouton IMGUI en repli, à droite de la colonne du menu (recherche poursuivie).");
                if (quitter == null && !_diagFait) { _diagFait = true; Diagnostic(ctx); }
            }
        }

        static string NomContexte(int ctx) { return ctx == EnJeu ? "menu Échap" : "menu titre"; }

        static void Oublier()
        {
            if (_copie != null) UnityEngine.Object.Destroy(_copie);
            _copie = _modele = null;
            _quitter = null;
            _groupeCopie = _groupeModele = null;
            _texte = null;
            _sousTextes = _echos = null;
            _conteneurSon = null;
            _ceVu = null;
            _copieFaite = false;
            _debutRecherche = -1f;
        }

        // la copie reste juste avant « Quitter » si le Container réordonne ses boutons (Populate, retour d'un sous-menu)
        static void Rang()
        {
            if (!_avecDisposition) return;
            Transform c = _copie.transform;
            if (_quitter.parent != c.parent) return;
            int q = _quitter.GetSiblingIndex(), i = c.GetSiblingIndex();
            if (i == q - 1) return;
            c.SetSiblingIndex(i > q ? q : q - 1);
            if (!_avertiRang)
            {
                _avertiRang = true;
                Plugin.Log.LogInfo("[Garde-robe] Bouton « Garde-robe » remis juste avant « Quitter » (boutons du menu réordonnés).");
            }
        }

        // « Quitter » affiché dans la colonne du contexte (colonne en cache d'abord ; recherche complète sans cache),
        // et le modèle à copier : un voisin du même parent, sinon « Quitter » lui-même
        static Containee Chercher(int ctx, bool complet, out Containee modele, out Container.Item item, out string cle)
        {
            modele = null;
            item = null;
            cle = null;
            Container cache = _colonnes[ctx];
            if (cache != null)
            {
                // colonne cachée (sous-menu Jouer / Options affiché) : rien à chercher ailleurs
                if (!cache.gameObject.activeInHierarchy) return null;
                Containee q = DansConteneur(cache, out modele, out item, out cle);
                if (q != null || !complet) return q;
            }
            Container[] cs = UnityEngine.Object.FindObjectsOfType<Container>();
            for (int i = 0; i < cs.Length; i++)
            {
                if (cs[i] == null || cs[i] == cache) continue;
                Containee q = DansConteneur(cs[i], out modele, out item, out cle);
                if (q != null) { _colonnes[ctx] = cs[i]; return q; }
            }
            return null;
        }

        static bool EstQuitter(Container.Item it)
        {
            for (int k = 0; k < Quitter.Length; k++)
                if (it.localizeTitle == Quitter[k] || it.titleText == Quitter[k]) return true;
            return false;
        }

        static bool Affiche(Container.Item it)
        {
            return it != null && it.instance != null && it.instance.gameObject.activeInHierarchy && it.instance.transform.parent != null;
        }

        static Containee DansConteneur(Container c, out Containee modele, out Container.Item item, out string cle)
        {
            modele = null;
            item = null;
            cle = null;
            if (c.items == null) return null;
            Container.Item quitter = null;
            for (int i = 0; i < c.items.Count && quitter == null; i++)
                if (Affiche(c.items[i]) && EstQuitter(c.items[i])) quitter = c.items[i];
            if (quitter == null) return null;
            Transform parent = quitter.instance.transform.parent;
            for (int m = 0; m < Modeles.Length && modele == null; m++)
                for (int i = 0; i < c.items.Count; i++)
                {
                    Container.Item it = c.items[i];
                    if (!Affiche(it) || it.instance.transform.parent != parent || (it.localizeTitle != Modeles[m] && it.titleText != Modeles[m])) continue;
                    modele = it.instance;
                    item = it;
                    cle = Modeles[m];
                    break;
                }
            if (modele == null)
            {
                modele = quitter.instance;
                item = quitter;
                cle = string.IsNullOrEmpty(quitter.localizeTitle) ? quitter.titleText : quitter.localizeTitle;
            }
            return quitter.instance;
        }

        // opacité cumulée des CanvasGroup parents (l'animation d'entrée du menu part de 0)
        static float Opacite(Transform t)
        {
            float a = 1f;
            for (; t != null; t = t.parent)
            {
                CanvasGroup g = t.GetComponent<CanvasGroup>();
                if (g == null) continue;
                a *= g.alpha;
                if (g.ignoreParentGroups) break;
            }
            return a;
        }

        static bool Visible(Containee ce)
        {
            if (ce == null || !ce.gameObject.activeInHierarchy || ce.currentState == Containee.State.Closed) return false;
            if (ce.button != null && !ce.button.IsInteractable()) return false;
            return Opacite(ce.transform) >= 0.9f;
        }

        // colonne introuvable à l'écran titre : scène du menu, et au moins un bouton de menu actif et opaque
        static bool AutreMenuVisible()
        {
            if (SceneManager.GetActiveScene().name != "SceneMenu") return false;
            if (_ceVu != null && Visible(_ceVu)) return true;
            _ceVu = null;
            Containee[] ces = UnityEngine.Object.FindObjectsOfType<Containee>();
            for (int i = 0; i < ces.Length; i++)
                if (ces[i] != null && ces[i].button != null && Visible(ces[i])) { _ceVu = ces[i]; return true; }
            return false;
        }

        // rectangle de la colonne de gauche à l'écran, pour poser le bouton IMGUI à côté
        static readonly Vector3[] _coins = new Vector3[4];
        static void Colonne(Containee ce)
        {
            Container col = _colonnes[Contexte];
            RectTransform r = (col != null ? col.transform : ce.transform.parent) as RectTransform;
            if (r == null) return;
            Canvas canvas = r.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            r.GetWorldCorners(_coins);
            float droite = float.MinValue, bas = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, _coins[i]);
                if (p.x > droite) droite = p.x;
                if (p.y < bas) bas = p.y;
            }
            ColonneDroite = Mathf.Clamp(droite, 0f, Screen.width);
            ColonneBas = Mathf.Clamp(Screen.height - bas, 0f, Screen.height);   // y IMGUI (origine en haut)
        }

        // relevé unique, au plus une trentaine de lignes, quand « Quitter » reste introuvable
        static void Diagnostic(int ctx)
        {
            try
            {
                var sb = new StringBuilder();
                sb.Append("[Garde-robe] Relevé du " + NomContexte(ctx) + " (scène « ").Append(SceneManager.GetActiveScene().name).Append(" ») :");
                Container[] cs = UnityEngine.Object.FindObjectsOfType<Container>();
                int lignes = 0;
                for (int i = 0; i < cs.Length && lignes < 8; i++, lignes++)
                {
                    sb.Append("\n  Container « ").Append(Chemin(cs[i].transform)).Append(" », items :");
                    if (cs[i].items != null)
                        for (int j = 0; j < cs[i].items.Count && j < 8; j++)
                        {
                            Container.Item it = cs[i].items[j];
                            if (it == null) continue;
                            sb.Append(' ').Append(string.IsNullOrEmpty(it.localizeTitle) ? it.titleText : it.localizeTitle)
                              .Append(it.instance == null ? "(-)" : it.instance.gameObject.activeInHierarchy ? "(actif)" : "(inactif)");
                        }
                }
                Selectable[] sel = UnityEngine.Object.FindObjectsOfType<Selectable>();
                int n = 0;
                for (int i = 0; i < sel.Length && n < 20; i++)
                {
                    if (sel[i] == null || !sel[i].gameObject.activeInHierarchy) continue;
                    n++;
                    Text tx = sel[i].GetComponentInChildren<Text>();
                    sb.Append("\n  ").Append(sel[i].GetType().Name).Append(" « ").Append(Chemin(sel[i].transform)).Append(" » texte « ")
                      .Append(tx != null ? tx.text : "").Append(" » [");
                    Component[] comps = sel[i].GetComponents<Component>();
                    for (int k = 0; k < comps.Length && k < 8; k++)
                        if (comps[k] != null) sb.Append(k > 0 ? ", " : "").Append(comps[k].GetType().Name);
                    sb.Append("] opacité ").Append(Opacite(sel[i].transform).ToString("0.00"));
                }
                sb.Append("\n  (").Append(n).Append(" sélectionnables actifs relevés sur ").Append(sel.Length).Append(")");
                Plugin.Log.LogInfo(sb.ToString());
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] Relevé du menu impossible : " + e.Message); }
        }

        // les quatre derniers niveaux de la hiérarchie suffisent à reconnaître un bouton
        static string Chemin(Transform t)
        {
            string s = t.name;
            int k = 0;
            for (Transform p = t.parent; p != null && k < 3; p = p.parent, k++) s = p.name + "/" + s;
            return s;
        }


        static bool Copier(Containee ceQuitter, Containee ceModele, Container.Item item, string cle, int ctx)
        {
            GameObject go = null;
            try
            {
                GameObject modele = ceModele.gameObject;
                Transform parent = modele.transform.parent;
                // copies égarées (menu repeuplé, scène rechargée) : retirées pour ne jamais en voir deux
                for (int i = parent.childCount - 1; i >= 0; i--)
                {
                    Transform c = parent.GetChild(i);
                    if (c.name.StartsWith("CsrGarderobeBouton", StringComparison.Ordinal)) UnityEngine.Object.DestroyImmediate(c.gameObject);
                }
                go = UnityEngine.Object.Instantiate(modele, parent, false);
                go.name = "CsrGarderobeBoutonMenu";
                if (!go.activeSelf) go.SetActive(true);

                // texte principal : celui que le Containee désigne (Container.Apply y écrit le libellé traduit)
                Containee ce = go.GetComponent<Containee>();
                Text principal = ce != null ? ce.title : null;
                if (principal == null) principal = go.GetComponentInChildren<Text>(true);
                if (principal == null) throw new Exception("aucun texte dans le bouton copié");
                // casse : celle de l'item du modèle (Item.IsTitleCaps)
                _majuscules = item != null && item.IsTitleCaps;
                // localiseurs éventuels retirés (sinon un changement de langue réécrirait le libellé)
                LegacyBaseTextLocalizer[] locs = go.GetComponentsInChildren<LegacyBaseTextLocalizer>(true);
                for (int i = 0; i < locs.Length; i++) UnityEngine.Object.DestroyImmediate(locs[i]);
                string textePrincipal = principal.text ?? "";

                // détaché du menu : un clic ne doit pas ouvrir « Options » ni quitter
                Containee[] ces = go.GetComponentsInChildren<Containee>(true);
                _conteneurSon = ceModele.container;
                for (int i = 0; i < ces.Length; i++) ces[i].container = null;
                EventTrigger[] declencheurs = go.GetComponentsInChildren<EventTrigger>(true);
                for (int i = 0; i < declencheurs.Length; i++)
                    if (declencheurs[i].triggers != null)
                        for (int j = 0; j < declencheurs[i].triggers.Count; j++) CouperExterieurs(declencheurs[i].triggers[j].callback, go.transform);

                Button b = ce != null && ce.button != null ? ce.button : go.GetComponent<Button>();
                if (b == null) b = go.GetComponentInChildren<Button>(true);
                if (b == null) throw new Exception("aucun Button dans le bouton copié");
                CouperExterieurs(b.onClick, go.transform);
                b.onClick = new Button.ButtonClickedEvent();
                b.onClick.AddListener(Clic);
                if (go.GetComponent<Survol>() == null) go.AddComponent<Survol>();

                // place : juste avant « Quitter » ; sans disposition automatique, sous le dernier bouton du parent
                Transform quitter = ceQuitter.transform;
                _avecDisposition = parent.GetComponent<LayoutGroup>() != null;
                string place;
                if (quitter.parent == parent)
                {
                    int q = quitter.GetSiblingIndex(), i = go.transform.GetSiblingIndex();
                    go.transform.SetSiblingIndex(i > q ? q : q - 1);
                    place = "avant « " + quitter.name + " »";
                }
                else
                {
                    go.transform.SetSiblingIndex(modele.transform.GetSiblingIndex() + 1);
                    place = "après « " + modele.name + " »";
                    _avecDisposition = false;   // « Quitter » ailleurs : pas de remise en place
                }
                if (parent.GetComponent<LayoutGroup>() == null) place = Placer(go.GetComponent<RectTransform>(), modele.transform, parent);

                _texte = principal;
                // autres textes : même texte que le principal (ombre, contour) → même libellé ; sinon sous-titre
                Text[] tous = go.GetComponentsInChildren<Text>(true);
                var echos = new List<Text>();
                var sous = new List<Text>();
                for (int i = 0; i < tous.Length; i++)
                {
                    if (tous[i] == principal || string.IsNullOrEmpty(tous[i].text)) continue;
                    if (tous[i].text == textePrincipal) echos.Add(tous[i]); else sous.Add(tous[i]);
                }
                _echos = echos.ToArray();
                _sousTextes = sous.ToArray();

                _copie = go;
                _modele = modele;
                _quitter = quitter;
                _ctxCopie = ctx;
                _groupeModele = modele.GetComponent<CanvasGroup>();
                _groupeCopie = go.GetComponent<CanvasGroup>();
                _copieFaite = true;
                _prochainRang = 0f;
                Textes();
                Habillage.DepuisBoutonDuJeu(principal, b.image);
                // annoncé une fois par contexte : la colonne est repeuplée à chaque ouverture du menu
                if (!_annonce[ctx])
                {
                    _annonce[ctx] = true;
                    Plugin.Log.LogInfo("[Garde-robe] Bouton « Garde-robe » ajouté au " + NomContexte(ctx) + " (copie de « " + modele.name + " », " + cle +
                                       " du Container « " + (_conteneurSon != null ? _conteneurSon.name : "?") + " », " + place + ").");
                }
                return true;
            }
            catch (Exception e)
            {
                if (go != null) UnityEngine.Object.Destroy(go);
                _copieFaite = false;
                _abandon[ctx] = true;
                if (!_avertiEchec[ctx])
                {
                    _avertiEchec[ctx] = true;
                    Plugin.Log.LogWarning("[Garde-robe] Copie du bouton du " + NomContexte(ctx) + " impossible : " + e.Message +
                                          " (bouton IMGUI en repli, à droite de la colonne, plus d'essai).");
                }
                Repli = true;
                return false;
            }
        }

        static void Clic()
        {
            Son(MenuSound.Suffix.Select);
            if (_ctxCopie == EnJeu)
            {
                // le menu Échap se ferme d'abord (sa propre pause et ses commandes), puis la fenêtre s'ouvre
                try { InputModeController.ToggleMainMenu(); } catch { }
                GarderobeFenetre.Ouvrir(GarderobeFenetre.OrigineMenu);
            }
            else GarderobeFenetre.Ouvrir(GarderobeFenetre.OrigineTitre);
        }

        // sans disposition automatique : sous le bouton le plus bas du parent, au pas qui sépare les deux derniers boutons
        static string Placer(RectTransform r, Transform modele, Transform parent)
        {
            RectTransform rm = modele as RectTransform;
            if (r == null || rm == null) return "position du modèle";
            float bas = rm.anchoredPosition.y, pas = 0f;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c == r.transform || !c.gameObject.activeSelf || (c.GetComponent<Button>() == null && c.GetComponent<Containee>() == null)) continue;
                RectTransform rc = c as RectTransform;
                if (rc == null) continue;
                float ecart = Mathf.Abs(rc.anchoredPosition.y - rm.anchoredPosition.y);
                if (ecart > 1f && (pas <= 0f || ecart < pas)) pas = ecart;
                if (rc.anchoredPosition.y < bas) bas = rc.anchoredPosition.y;
            }
            if (pas <= 0f) pas = rm.rect.height + 4f;
            r.anchoredPosition = new Vector2(rm.anchoredPosition.x, bas - pas);
            return "sous le dernier bouton (parent sans disposition automatique)";
        }

        static void CouperExterieurs(UnityEventBase ev, Transform racine)
        {
            if (ev == null) return;
            for (int i = 0; i < ev.GetPersistentEventCount(); i++)
            {
                UnityEngine.Object cible = ev.GetPersistentTarget(i);
                Transform t = cible is Component ? ((Component)cible).transform : cible is GameObject ? ((GameObject)cible).transform : null;
                // hors de la copie, ou vers un Containee détaché (Hover/Click appelleraient un Container nul)
                if (t == null || !t.IsChildOf(racine) || cible is Containee) ev.SetPersistentListenerState(i, UnityEventCallState.Off);
            }
        }

        static void Textes()
        {
            _versionLangue = Langue.Version;
            string s = Langue.T("Garde-robe", "Wardrobe");
            if (_majuscules) s = s.ToUpper();
            if (_texte != null) _texte.text = s;
            if (_echos != null)
                for (int i = 0; i < _echos.Length; i++)
                    if (_echos[i] != null) _echos[i].text = s;
            if (_sousTextes != null)
                for (int i = 0; i < _sousTextes.Length; i++)
                    if (_sousTextes[i] != null) _sousTextes[i].text = Langue.T("Points et paliers de la garde-robe", "Wardrobe points and tiers");
        }


        internal static void Son(MenuSound.Suffix s)
        {
            try { if (_conteneurSon != null) SoundEngine.Play(MenuSound.GetSoundLabel(s, _conteneurSon)); } catch { }
        }

        // sons de survol du menu (la copie n'a plus de Container pour les jouer)
        internal class Survol : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            public void OnPointerEnter(PointerEventData e) { Son(MenuSound.Suffix.RolloverOn); }
            public void OnPointerExit(PointerEventData e) { Son(MenuSound.Suffix.RolloverOff); }
        }
    }
}

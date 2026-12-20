// Bouton « Garde-robe » dans le vrai menu de l'écran titre (plan A de la fiche, revu).
// Pourquoi pas une superposition Lua : l'écran titre n'est pas fait en LUI. Les fichiers Info/Lua/LUI/Menus/Title/*
// (TitleMenu.lua, BackgroundMenu.lua) ne sont chargés par personne : un bouton ajouté à TitleMenu.lua ne s'afficherait jamais.
// Structure réelle (scène SceneMenu, prefab dans sharedassets1) : la colonne de gauche est un Container nommé
// « Left: Main ». Ses boutons ne sont pas dans le prefab : Container.Populate les crée à l'exécution à partir de sa liste
// `items` (Container.Item : localizeTitle « ##mainmenu_play », « ##mainmenu_options », « ##mainmenu_exit » pour le titre,
// « Return », « Save Game », « Quit » pour le menu en partie, filtrés par menuContext), et Container.Apply écrit le texte
// traduit dans Containee.title (majuscules : Item.IsTitleCaps). Aucun LegacySimpleTextLocalizer ne porte la clé sur le
// bouton : c'est pour cela que la première recherche (par localiseur) ne trouvait rien.
// Ce qui est fait : à l'écran titre, l'instance de l'item « Options » (repli : « Quitter ») est copiée dans le même parent,
// juste avant « Quitter » (même police, même fond) :
//  - les localiseurs éventuels de la copie sont retirés et son texte devient « Garde-robe » / « Wardrobe » ;
//  - la copie est détachée du Container (Containee.container = null, appels persistants vers un Containee ou vers un
//    objet hors de la copie coupés) : un clic ne déclenche pas « Options » ; son clic ouvre la fenêtre et joue le son du menu ;
//  - elle suit l'état actif et l'opacité de l'original et BoutonEcranTitre ; refaite si le menu est reconstruit.
// Repli : si le bouton reste introuvable 15 s à l'écran titre, ou si la copie échoue, le bouton IMGUI de
// GarderobeFenetre reprend, avec une ligne au journal (et, si rien n'est trouvé, un court relevé des boutons à l'écran).
// Le bouton IMGUI n'est dessiné que quand le menu titre est affiché (MenuVisible : item du Container actif et opaque,
// ou, si la colonne est introuvable, scène SceneMenu avec un bouton de menu opaque et actif), à droite de la colonne.
// Sans allocation par image une fois la copie faite (recherche : toutes les 0,5 s, seulement à l'écran titre).
using System;
using System.Collections.Generic;
using System.Text;
using Brix.Audio;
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
        static readonly string[] Modeles = { "##mainmenu_options", "##mainmenu_exit" };
        const float DelaiRepli = 15f;

        static GameObject _copie, _modele;
        static CanvasGroup _groupeCopie, _groupeModele;
        static Text _texte;
        static Text[] _sousTextes, _echos;   // sous-titres du modèle / copies du texte principal (ombre, contour…)
        static bool _majuscules, _copieFaite, _avertiEchec, _abandon;
        static int _versionLangue = -1;
        static float _prochainEssai, _debutRecherche = -1f;
        static Container _conteneurSon, _colonne;   // conteneur des sons / colonne de gauche du menu titre
        static Containee _ceVu;                       // dernier bouton modèle trouvé (test de visibilité sans recherche)
        static bool _diagFait;

        /// <summary>Vrai quand le bouton IMGUI de l'écran titre doit être dessiné (copie absente après le délai).</summary>
        internal static bool Repli;
        /// <summary>Vrai quand le menu titre est affiché et utilisable (pas pendant les logos ni l'animation d'entrée).</summary>
        internal static bool MenuVisible;
        /// <summary>Bord droit et bas de la colonne de gauche, en pixels d'écran (x &lt; 0 : inconnue).</summary>
        internal static float ColonneDroite = -1f, ColonneBas = -1f;

        internal static void Tick()
        {
            bool titre = Plugin.Activer.Value && GarderobeFenetre.EcranTitre;
            if (_copieFaite)
            {
                if (_copie == null || _modele == null)
                {
                    // scène rechargée ou menu reconstruit : on recommence
                    Oublier();
                }
                else
                {
                    bool visible = titre && Plugin.BoutonEcranTitre.Value && _modele.activeSelf;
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
                    }
                    return;
                }
            }
            if (!titre || !Plugin.BoutonEcranTitre.Value) { _debutRecherche = -1f; MenuVisible = false; return; }

            float t = Time.realtimeSinceStartup;
            if (t < _prochainEssai) return;
            _prochainEssai = t + 0.5f;
            if (_debutRecherche < 0f) _debutRecherche = t;

            Container.Item item;
            string cle;
            Containee ce = Chercher(out item, out cle);
            MenuVisible = ce != null ? Visible(ce) : AutreMenuVisible();
            if (ce != null && MenuVisible) Colonne(ce);
            // copie déjà tentée et tombée en exception : pas de nouvel Instantiate/Destroy, le bouton IMGUI reste
            if (_abandon) { Repli = true; return; }

            if (ce != null && MenuVisible && Copier(ce, item, cle))
            {
                if (Repli) Plugin.Log.LogInfo("[Garde-robe] Bouton du menu titre trouvé après coup : le bouton IMGUI de repli s'efface.");
                Repli = false;
                return;
            }
            if (!Repli && t - _debutRecherche > DelaiRepli)
            {
                Repli = true;
                Plugin.Log.LogWarning("[Garde-robe] Bouton « Options » du menu titre introuvable après " + DelaiRepli +
                                      " s : bouton IMGUI en repli, à droite de la colonne du menu (recherche poursuivie).");
                if (ce == null && !_diagFait) { _diagFait = true; Diagnostic(); }
            }
        }

        static void Oublier()
        {
            if (_copie != null) UnityEngine.Object.Destroy(_copie);
            _copie = _modele = null;
            _groupeCopie = _groupeModele = null;
            _texte = null;
            _sousTextes = _echos = null;
            _conteneurSon = null;
            _ceVu = null;
            _copieFaite = false;
            _debutRecherche = -1f;
        }

        // l'item « Options » (sinon « Quitter ») d'un Container actif, avec son instance affichée
        static Containee Chercher(out Container.Item item, out string cle)
        {
            item = null;
            cle = null;
            if (_colonne != null && _colonne.gameObject.activeInHierarchy)
            {
                Containee ce = DansConteneur(_colonne, out item, out cle);
                if (ce != null) return ce;
            }
            Container[] cs = UnityEngine.Object.FindObjectsOfType<Container>();
            for (int i = 0; i < cs.Length; i++)
            {
                if (cs[i] == null || cs[i] == _colonne) continue;
                Containee ce = DansConteneur(cs[i], out item, out cle);
                if (ce != null) { _colonne = cs[i]; return ce; }
            }
            return null;
        }

        static Containee DansConteneur(Container c, out Container.Item item, out string cle)
        {
            item = null;
            cle = null;
            if (c.items == null) return null;
            for (int m = 0; m < Modeles.Length; m++)
                for (int i = 0; i < c.items.Count; i++)
                {
                    Container.Item it = c.items[i];
                    if (it == null || it.instance == null || (it.localizeTitle != Modeles[m] && it.titleText != Modeles[m])) continue;
                    if (!it.instance.gameObject.activeInHierarchy || it.instance.transform.parent == null) continue;
                    item = it;
                    cle = Modeles[m];
                    return it.instance;
                }
            return null;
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

        // colonne introuvable : scène du menu, et au moins un bouton de menu actif et opaque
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
            RectTransform r = (_colonne != null ? _colonne.transform : ce.transform.parent) as RectTransform;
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

        // relevé unique, au plus une trentaine de lignes, quand le bouton modèle reste introuvable
        static void Diagnostic()
        {
            try
            {
                var sb = new StringBuilder();
                sb.Append("[Garde-robe] Relevé du menu titre (scène « ").Append(SceneManager.GetActiveScene().name).Append(" ») :");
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
            catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] Relevé du menu titre impossible : " + e.Message); }
        }

        // les quatre derniers niveaux de la hiérarchie suffisent à reconnaître un bouton
        static string Chemin(Transform t)
        {
            string s = t.name;
            int k = 0;
            for (Transform p = t.parent; p != null && k < 3; p = p.parent, k++) s = p.name + "/" + s;
            return s;
        }

        static bool Copier(Containee ceModele, Container.Item item, string cle)
        {
            GameObject go = null;
            try
            {
                GameObject modele = ceModele.gameObject;
                Transform parent = modele.transform.parent;
                go = UnityEngine.Object.Instantiate(modele, parent, false);
                go.name = "CsrGarderobeBoutonTitre";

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

                // détaché du menu : un clic ne doit pas ouvrir « Options »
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

                // place : juste avant « Quitter » s'il est dans le même parent, sinon après le modèle ;
                // sans disposition automatique, sous le dernier bouton du parent
                Transform quitter = Instance(_conteneurSon, "##mainmenu_exit");
                string place;
                if (quitter != null && quitter.parent == parent && quitter != modele.transform)
                {
                    go.transform.SetSiblingIndex(quitter.GetSiblingIndex());
                    place = "avant « " + quitter.name + " »";
                }
                else
                {
                    go.transform.SetSiblingIndex(modele.transform.GetSiblingIndex() + 1);
                    place = "après « " + modele.name + " »";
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
                _groupeModele = modele.GetComponent<CanvasGroup>();
                _groupeCopie = go.GetComponent<CanvasGroup>();
                _copieFaite = true;
                Textes();
                Habillage.DepuisBoutonDuJeu(principal, b.image);
                Plugin.Log.LogInfo("[Garde-robe] Bouton « Garde-robe » ajouté au menu titre (copie de « " + modele.name + " », " + cle +
                                   " du Container « " + (_conteneurSon != null ? _conteneurSon.name : "?") + " », " + place + ").");
                return true;
            }
            catch (Exception e)
            {
                if (go != null) UnityEngine.Object.Destroy(go);
                _copieFaite = false;
                _abandon = true;
                if (!_avertiEchec)
                {
                    _avertiEchec = true;
                    Plugin.Log.LogWarning("[Garde-robe] Copie du bouton du menu titre impossible : " + e.Message + " (bouton IMGUI en repli, plus d'essai).");
                }
                Repli = true;
                return false;
            }
        }

        // sans disposition automatique : sous le bouton le plus bas du parent, au pas qui sépare les deux derniers boutons
        static Transform Instance(Container c, string cle)
        {
            if (c == null || c.items == null) return null;
            for (int i = 0; i < c.items.Count; i++)
            {
                Container.Item it = c.items[i];
                if (it != null && it.instance != null && (it.localizeTitle == cle || it.titleText == cle)) return it.instance.transform;
            }
            return null;
        }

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

        static void Clic()
        {
            Son(MenuSound.Suffix.Select);
            GarderobeFenetre.Ouvrir(GarderobeFenetre.OrigineTitre);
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

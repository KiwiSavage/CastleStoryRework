// Bouton « Garde-robe » dans le vrai menu de l'écran titre (plan A de la fiche, revu).
// Pourquoi pas une superposition Lua : l'écran titre n'est pas fait en LUI. C'est un prefab uGUI (scène level1 et
// sharedassets1) : un Container dont chaque bouton (Containee + Button) porte un LegacySimpleTextLocalizer
// (TextValue « ##mainmenu_play », « ##mainmenu_options »…). Les fichiers Info/Lua/LUI/Menus/Title/* (TitleMenu.lua,
// BackgroundMenu.lua) ne sont chargés par personne : un bouton ajouté à TitleMenu.lua ne s'afficherait jamais.
// Ce qui est fait : à l'écran titre, le bouton « Options » du menu (repli : « Quitter ») est copié à côté de lui,
// dans le même parent (même police, même fond, mêmes animations de survol) :
//  - les localiseurs de la copie sont retirés (sinon un changement de langue réécrirait « OPTIONS ») et son texte devient
//    « GARDE-ROBE » / « WARDROBE » (majuscules si le jeu en met) ;
//  - la copie est détachée du Container (Containee.container = null : un clic ne déclenche pas « Options ») ; les appels
//    persistants de ses événements qui visent un objet hors de la copie sont coupés ; son clic ouvre la fenêtre et joue le
//    son du menu ;
//  - elle suit l'état actif de l'original (sous-menus) et BoutonEcranTitre ; refaite si le menu est reconstruit.
// Repli : si le bouton du jeu reste introuvable 15 s à l'écran titre, ou si la copie échoue, le bouton IMGUI de
// GarderobeFenetre (en bas à gauche) reprend, avec une ligne au journal ; la recherche continue toutes les 2 s.
// Sans allocation par image une fois la copie faite (recherche : toutes les 0,5 s, puis 2 s, seulement à l'écran titre).
using System;
using System.Collections.Generic;
using Brix.Audio;
using Brix.UI.Scripts;
using CastleStoryRework.Commun;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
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
        static Container _conteneurSon;

        /// <summary>Vrai quand le bouton IMGUI de l'écran titre doit être dessiné (copie absente après le délai).</summary>
        internal static bool Repli;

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
            if (!titre || !Plugin.BoutonEcranTitre.Value) { _debutRecherche = -1f; return; }
            // copie déjà tentée et tombée en exception : pas de nouvel Instantiate/Destroy, le bouton IMGUI reste
            if (_abandon) return;

            float t = Time.realtimeSinceStartup;
            if (t < _prochainEssai) return;
            _prochainEssai = t + (Repli ? 2f : 0.5f);
            if (_debutRecherche < 0f) _debutRecherche = t;
            if (Copier())
            {
                if (Repli) Plugin.Log.LogInfo("[Garde-robe] Bouton du menu titre trouvé après coup : le bouton IMGUI de repli s'efface.");
                Repli = false;
                return;
            }
            if (!Repli && t - _debutRecherche > DelaiRepli)
            {
                Repli = true;
                Plugin.Log.LogWarning("[Garde-robe] Bouton « Options » du menu titre introuvable après " + DelaiRepli +
                                      " s : bouton IMGUI en repli, en bas à gauche (recherche poursuivie toutes les 2 s).");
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
            _copieFaite = false;
            _debutRecherche = -1f;
        }

        static Button Chercher(out string cle)
        {
            cle = null;
            LegacySimpleTextLocalizer[] locs = UnityEngine.Object.FindObjectsOfType<LegacySimpleTextLocalizer>();
            for (int m = 0; m < Modeles.Length; m++)
                for (int i = 0; i < locs.Length; i++)
                {
                    if (locs[i] == null || locs[i].TextValue != Modeles[m]) continue;
                    Button b = locs[i].GetComponentInParent<Button>();
                    if (b == null || !b.gameObject.activeInHierarchy || b.transform.parent == null) continue;
                    cle = Modeles[m];
                    return b;
                }
            return null;
        }

        static bool Copier()
        {
            GameObject go = null;
            try
            {
                string cle;
                Button modele = Chercher(out cle);
                if (modele == null) return false;
                Transform parent = modele.transform.parent;
                go = UnityEngine.Object.Instantiate(modele.gameObject, parent, false);
                go.name = "CsrGarderobeBoutonTitre";

                // texte principal : celui que le Containee désigne, sinon celui du localiseur du modèle
                Containee ce = go.GetComponent<Containee>();
                Text principal = ce != null ? ce.title : null;
                LegacyBaseTextLocalizer[] locs = go.GetComponentsInChildren<LegacyBaseTextLocalizer>(true);
                _majuscules = false;
                bool casseConnue = false;
                for (int i = 0; i < locs.Length; i++)
                {
                    if (principal == null && locs[i] is LegacySimpleTextLocalizer && ((LegacySimpleTextLocalizer)locs[i]).TextValue == cle) principal = locs[i].Text;
                    // casse : seulement celle du localiseur du texte principal
                    if (principal != null && locs[i].Text == principal) { _majuscules = locs[i].ToUpper; casseConnue = true; }
                    UnityEngine.Object.DestroyImmediate(locs[i]);
                }
                if (principal == null) principal = go.GetComponentInChildren<Text>(true);
                if (principal == null) throw new Exception("aucun texte dans le bouton copié");
                string textePrincipal = principal.text ?? "";
                if (!casseConnue) _majuscules = textePrincipal.Length > 0 && textePrincipal == textePrincipal.ToUpper() && textePrincipal != textePrincipal.ToLower();

                // détaché du menu : un clic ne doit pas ouvrir « Options »
                Containee[] ces = go.GetComponentsInChildren<Containee>(true);
                Containee ceModele = modele.GetComponent<Containee>();
                _conteneurSon = ceModele != null ? ceModele.container : null;
                for (int i = 0; i < ces.Length; i++) ces[i].container = null;
                EventTrigger[] declencheurs = go.GetComponentsInChildren<EventTrigger>(true);
                for (int i = 0; i < declencheurs.Length; i++)
                    if (declencheurs[i].triggers != null)
                        for (int j = 0; j < declencheurs[i].triggers.Count; j++) CouperExterieurs(declencheurs[i].triggers[j].callback, go.transform);

                Button b = go.GetComponent<Button>();
                if (b == null) b = go.GetComponentInChildren<Button>(true);
                b.onClick = new Button.ButtonClickedEvent();
                b.onClick.AddListener(Clic);
                if (go.GetComponent<Survol>() == null) go.AddComponent<Survol>();

                // place : juste après le modèle ; sans disposition automatique, sous le dernier bouton du parent
                go.transform.SetSiblingIndex(modele.transform.GetSiblingIndex() + 1);
                string place = "après « " + modele.name + " »";
                if (parent.GetComponent<LayoutGroup>() == null) place = Placer(go.GetComponent<RectTransform>(), modele, parent);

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
                _modele = modele.gameObject;
                _groupeModele = modele.GetComponent<CanvasGroup>();
                _groupeCopie = go.GetComponent<CanvasGroup>();
                _copieFaite = true;
                Textes();
                Habillage.DepuisBoutonDuJeu(principal, b.image);
                Plugin.Log.LogInfo("[Garde-robe] Bouton « Garde-robe » ajouté au menu titre (copie de « " + modele.name + " », " + cle + ", " + place + ").");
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
        static string Placer(RectTransform r, Button modele, Transform parent)
        {
            RectTransform rm = modele.GetComponent<RectTransform>();
            if (r == null || rm == null) return "position du modèle";
            float bas = rm.anchoredPosition.y, pas = 0f;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c == r.transform || !c.gameObject.activeSelf || c.GetComponent<Button>() == null) continue;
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
                if (t == null || !t.IsChildOf(racine)) ev.SetPersistentListenerState(i, UnityEventCallState.Off);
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

// Bouton « Garde-robe » dans les colonnes de gauche du vrai menu du jeu : écran titre ET menu Échap en partie, colonne
// principale comme sous-menus (demandes de l'utilisateur du 20/12/2026 : « laisser le bouton toujours au même endroit
// dans la barre de gauche, même en jeu », puis le bouton dans tous les sous-menus de la colonne de gauche).
// Pourquoi pas une superposition Lua : ces menus ne sont pas faits en LUI. Les fichiers Info/Lua/LUI/Menus/Title/*
// (TitleMenu.lua, BackgroundMenu.lua) ne sont chargés par personne : un bouton ajouté à TitleMenu.lua ne s'afficherait jamais.
// Structure réelle (prefab dans sharedassets1) : chaque colonne de gauche est un Container nommé « Left: … » (« Left:
// Main », « Left: Play », « Left: Options », « Left: Settings », « Left: Keybindings », « Left: Play: Single Player »,
// « Left: Play: Multiplayer: … » à l'écran titre, « Left: Ingame » en partie). Ses boutons ne sont pas dans le prefab :
// Container.Populate les crée à l'exécution à partir de sa liste `items` (Container.Item : localizeTitle
// « ##mainmenu_play », « ##mainmenu_exit », « ##mainmenu_back », « ##mainmenu_options_back »…, ou titleText « Return »,
// « Save Game », « Quit » pour le menu en partie, filtrés par menuContext), et Container.Apply écrit le texte traduit
// dans Containee.title (majuscules : Item.IsTitleCaps).
// Ce qui est fait : une copie par colonne au plus, et une seule visible à la fois (celle de la colonne affichée) :
//  - place : juste avant « Quitter » (« ##mainmenu_exit », « Quit ») dans les colonnes principales ; sinon juste avant le
//    bouton de retour (« ##mainmenu_back », « ##mainmenu_options_back », « ##gamemenu_return », « Back », « Return »,
//    « Retour », ou un bouton dont le texte affiché est l'un d'eux) ; sinon en dernier, avec une ligne au journal ;
//  - modèle copié : un voisin du même parent (« Options », « Save Game »), sinon un autre bouton de la colonne qui
//    n'est ni « Quitter » ni un retour, et seulement à défaut l'ancre elle-même ou le dernier bouton ;
//  - les localiseurs éventuels de la copie sont retirés et son texte devient « Garde-robe » / « Wardrobe » ; tous les
//    MonoBehaviour qui ne viennent pas de Unity (UnityEngine.*) sont retirés de la copie, sauf Containee (détaché) :
//    aucun script du jeu copié avec le bouton (touche d'annulation, raccourci…) ne peut déclencher la garde-robe ;
//  - police et sprite de l'habillage (Habillage.DepuisBoutonDuJeu) : pris une fois, sur une colonne principale ;
//  - la copie est détachée du Container (Containee.container = null, appels persistants vers un Containee ou vers un
//    objet hors de la copie coupés) : un clic ne déclenche pas le bouton copié ; son clic ouvre la fenêtre (en partie,
//    après avoir refermé le menu) et joue le son du menu ;
//  - elle suit l'opacité de son modèle, BoutonEcranTitre (titre) et BoutonEnPartie / CsrGarderobeBoutons (en partie) ;
//    toutes les 0,5 s, la colonne affichée est relue (sans allocation) : copie remise à sa place si le Container a
//    réordonné ses boutons, refaite si l'ancre a changé (colonne repeuplée).
// Colonnes en cache, par contexte : recherche dans toute la scène (FindObjectsOfType, qui ne voit que les objets actifs)
// seulement quand aucune colonne connue n'est affichée et opaque (colonne fondue ou fermée : un sous-menu pas encore vu
// s'ouvre peut-être), au plus une fois par seconde, 3 s après cinq essais vains, 10 s si des colonnes sont déjà connues
// (panneau sans colonne : Charger, Sauvegarder…) ; les essais repartent de zéro dès qu'une colonne est affichée.
// Chaque image, seule la liste des colonnes connues est parcourue ; l'opacité (remontée des CanvasGroup) est gardée
// 0,2 s. Relevé unique au journal de chaque colonne vue (nom,
// boutons, ancre choisie) pour identifier les menus.
// Repli : si aucune colonne n'est connue après 15 s dans un menu affiché, ou si la copie de la colonne affichée échoue,
// le bouton IMGUI de GarderobeFenetre reprend, à droite de la colonne, avec une ligne au journal. Il n'est dessiné que
// quand le menu est affiché et opaque (MenuVisible) : jamais pendant les transitions entre colonnes.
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
        static readonly string[] Retours = { "##mainmenu_back", "##mainmenu_options_back", "##gamemenu_return", "Back", "Return", "Retour" };
        static readonly string[] Modeles = { "##mainmenu_options", "Save Game" };
        const string PrefixeColonne = "Left:";
        const float DelaiRepli = 15f;
        internal const int Aucun = 0, Titre = 1, EnJeu = 2;
        const int GenreQuitter = 0, GenreRetour = 1, GenreDernier = 2;

        // une colonne de gauche connue et sa copie éventuelle
        sealed class Place
        {
            internal Container Col;
            internal string Nom;                      // nom en cache (Object.name alloue à chaque lecture)
            internal int Ctx;
            internal GameObject Copie, Modele;
            internal Transform Ancre;                 // bouton devant lequel la copie est posée (null : en dernier)
            internal Containee CeAncre, CeModele;
            internal int Genre;
            internal CanvasGroup GroupeCopie, GroupeModele;
            internal Text Texte;
            internal Text[] SousTextes, Echos;        // sous-titres du modèle / copies du texte principal (ombre, contour…)
            internal bool Majuscules, AvecDisposition, Abandon, AvertiEchec, AvertiRang, Annonce;
            internal Container ConteneurSon;
            internal int VersionLangue = -1;
            internal float ProchainRang;
        }

        static readonly List<Place>[] _places = { new List<Place>(), new List<Place>(), new List<Place>() };
        static readonly HashSet<string> _nomsVus = new HashSet<string>();       // relevé unique des Containers rencontrés
        static Place _vue;                            // colonne dont la copie est affichée
        static int _dernierCtx, _essaisVains;
        static float _prochaineRecherche, _debutRecherche = -1f;
        static Containee _ceVu;                       // dernier bouton de menu visible (test sans recherche)
        static bool _diagFait;

        /// <summary>Vrai quand le bouton IMGUI de repli doit être dessiné (colonne introuvable après le délai ou copie impossible).</summary>
        internal static bool Repli;
        /// <summary>Vrai quand le menu (titre ou Échap) est affiché et utilisable (pas pendant les logos, l'animation d'entrée ni les transitions).</summary>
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

        // les copies d'un contexte ont-elles encore le droit d'exister (menu Échap fermé : oui, elles sont cachées avec lui)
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
                // nouveau contexte : délai de repli, relevé et recherches repartent de zéro
                _dernierCtx = ctx;
                Repli = false;
                _diagFait = false;
                _debutRecherche = -1f;
                _essaisVains = 0;
                _prochaineRecherche = 0f;
                ColonneDroite = ColonneBas = -1f;
            }
            if (ctx != Aucun) Contexte = ctx;

            // colonnes détruites (scène rechargée) retirées ; copies d'un contexte qui n'a plus le droit d'exister cachées
            for (int c = Titre; c <= EnJeu; c++)
            {
                List<Place> l = _places[c];
                bool autorise = Autorise(c);
                for (int i = l.Count - 1; i >= 0; i--)
                {
                    Place p = l[i];
                    if (p.Col == null) { Detruire(p); l.RemoveAt(i); continue; }
                    if (!autorise && p.Copie != null && p.Copie.activeSelf) p.Copie.SetActive(false);
                }
            }

            if (ctx == Aucun)
            {
                MenuVisible = false;
                _debutRecherche = -1f;
                _vue = null;
                return;
            }

            float t = Time.realtimeSinceStartup;
            List<Place> places = _places[ctx];
            int score;
            Place choisie = Choisir(places, out score);
            bool recherche = false;

            // aucune colonne connue affichée et opaque (aucune, ou la retenue est fondue ou fermée) : recherche dans la
            // scène, espacée (sous-menu pas encore vu, Save Game…) ; une colonne affichée remet les essais à zéro
            if (score > 0) _essaisVains = 0;
            else if (t >= _prochaineRecherche)
            {
                _prochaineRecherche = t + (_essaisVains < 5 ? 1f : places.Count > 0 ? 10f : 3f);
                recherche = true;
                if (Rechercher(ctx)) { _essaisVains = 0; choisie = Choisir(places, out score); }
                else _essaisVains++;
            }

            // une seule copie visible : celle de la colonne choisie
            for (int i = 0; i < places.Count; i++)
                if (places[i] != choisie && places[i].Copie != null && places[i].Copie.activeSelf) places[i].Copie.SetActive(false);
            _vue = choisie;

            if (choisie == null)
            {
                // colonne connue mais cachée (transition, panneau sans colonne) : ni délai de repli, ni bouton de repli
                if (places.Count > 0) { MenuVisible = false; _debutRecherche = -1f; return; }
                // aucune colonne connue : délai de repli, comme avant
                if (_debutRecherche < 0f) _debutRecherche = t;
                if (recherche) MenuVisible = ctx == EnJeu || AutreMenuVisible();
                if (!Repli && MenuVisible && t - _debutRecherche > DelaiRepli)
                {
                    Repli = true;
                    ColonneDroite = ColonneBas = -1f;
                    Plugin.Log.LogWarning("[Garde-robe] Aucune colonne de gauche du " + NomContexte(ctx) + " trouvée après " + DelaiRepli +
                                          " s : bouton IMGUI en repli (recherche poursuivie).");
                    if (!_diagFait) { _diagFait = true; Diagnostic(ctx); }
                }
                return;
            }
            _debutRecherche = -1f;
            Suivre(choisie, t);
        }

        // colonne affichée : active, avec au moins un bouton affiché ; opaque d'abord ; entre colonnes opaques, le nom le
        // plus long (sous-menu plus profond), puis celle déjà choisie ; entre colonnes fondues (fondu croisé), celle déjà
        // choisie. score : 1 si la colonne retenue est opaque, 0 sinon, -1 si aucune.
        static Place Choisir(List<Place> places, out int score)
        {
            Place mieux = null;
            score = -1;
            for (int i = 0; i < places.Count; i++)
            {
                Place p = places[i];
                if (p.Col == null || !p.Col.gameObject.activeInHierarchy) continue;
                Containee repere = p.CeAncre != null && p.CeAncre.gameObject.activeInHierarchy ? p.CeAncre : PremierAffiche(p.Col);
                if (repere == null) continue;
                int s = Visible(repere) ? 1 : 0;
                bool garder = s == score && (s == 0
                    ? p == _vue
                    : p.Nom.Length > mieux.Nom.Length || (p.Nom.Length == mieux.Nom.Length && p == _vue));
                if (s > score || garder)
                {
                    mieux = p;
                    score = s;
                }
            }
            return mieux;
        }

        static Containee PremierAffiche(Container c)
        {
            if (c.items == null) return null;
            for (int i = 0; i < c.items.Count; i++) if (Affiche(c.items[i])) return c.items[i].instance;
            return null;
        }

        // copie de la colonne affichée : posée, remise en place, ou refaite si l'ancre a changé
        static void Suivre(Place p, float t)
        {
            bool aVerifier = p.Copie == null || t >= p.ProchainRang ||
                             (p.Genre != GenreDernier && (p.Ancre == null || !p.Ancre.gameObject.activeInHierarchy)) || p.Modele == null;
            if (aVerifier)
            {
                p.ProchainRang = t + 0.5f;
                Container.Item ancre, modele, dernier;
                int genre;
                string cle;
                if (!Analyser(p.Col, out ancre, out genre, out modele, out dernier, out cle))
                {
                    // colonne en cours de repeuplement : rien d'affiché pour l'instant
                    if (p.Copie != null && p.Copie.activeSelf) p.Copie.SetActive(false);
                    MenuVisible = false;
                    return;
                }
                Transform nouvelle = ancre != null ? ancre.instance.transform : null;
                bool refaire = p.Copie == null || p.Modele == null || genre != p.Genre || nouvelle != p.Ancre ||
                               (genre == GenreDernier && p.Copie.transform.parent != dernier.instance.transform.parent);
                if (refaire && !p.Abandon)
                {
                    Detruire(p);
                    Copier(p, ancre, genre, modele, dernier, cle);
                }
                else if (p.Copie != null) Rang(p, dernier);
            }

            if (p.Copie == null)
            {
                // copie impossible dans cette colonne : bouton IMGUI, seulement colonne affichée et opaque
                Containee r = p.CeAncre != null ? p.CeAncre : PremierAffiche(p.Col);
                MenuVisible = r != null && Visible(r);
                Repli = p.Abandon;
                if (Repli && MenuVisible) Colonne(p);
                return;
            }
            if (Repli)
            {
                Repli = false;
                Plugin.Log.LogInfo("[Garde-robe] Bouton du menu posé après coup : le bouton IMGUI de repli s'efface.");
            }
            if (!p.Copie.activeSelf) p.Copie.SetActive(true);
            if (p.GroupeModele != null && p.GroupeCopie != null)
            {
                p.GroupeCopie.alpha = p.GroupeModele.alpha;
                p.GroupeCopie.interactable = p.GroupeModele.interactable;
                p.GroupeCopie.blocksRaycasts = p.GroupeModele.blocksRaycasts;
            }
            if (p.VersionLangue != Langue.Version) Textes(p);
            MenuVisible = Visible(p.CeAncre != null ? p.CeAncre : p.CeModele);
        }

        static string NomContexte(int ctx) { return ctx == EnJeu ? "menu Échap" : "menu titre"; }

        static void Detruire(Place p)
        {
            if (p.Copie != null) UnityEngine.Object.Destroy(p.Copie);
            p.Copie = p.Modele = null;
            p.Ancre = null;
            p.CeAncre = p.CeModele = null;
            p.GroupeCopie = p.GroupeModele = null;
            p.Texte = null;
            p.SousTextes = p.Echos = null;
            p.ConteneurSon = null;
            if (_vue == p) _vue = null;
        }

        // nouvelles colonnes de gauche du contexte (seulement les objets actifs : FindObjectsOfType) ; relevé unique des
        // Containers rencontrés, retenus ou non, pour identifier les menus
        static bool Rechercher(int ctx)
        {
            Container[] cs = UnityEngine.Object.FindObjectsOfType<Container>();
            bool ajout = false;
            for (int i = 0; i < cs.Length; i++)
            {
                Container c = cs[i];
                if (c == null || Connue(c)) continue;
                string nom = c.name;
                bool colonne = nom.StartsWith(PrefixeColonne, StringComparison.Ordinal) || AQuitter(c);
                if (_nomsVus.Add(NomContexte(ctx) + "|" + nom) && !colonne)
                    Plugin.Log.LogInfo("[Garde-robe] Container « " + Chemin(c.transform) + " » (" + NomContexte(ctx) +
                                       ") : pas une colonne de gauche, pas de bouton « Garde-robe » ; boutons : " + Boutons(c) + ".");
                if (!colonne) continue;
                var p = new Place { Col = c, Nom = nom, Ctx = ctx };
                _places[ctx].Add(p);
                ajout = true;
            }
            return ajout;
        }

        static bool Connue(Container c)
        {
            for (int k = Titre; k <= EnJeu; k++)
                for (int i = 0; i < _places[k].Count; i++) if (_places[k][i].Col == c) return true;
            return false;
        }

        static bool AQuitter(Container c)
        {
            if (c.items == null) return false;
            for (int i = 0; i < c.items.Count; i++) if (Affiche(c.items[i]) && EstUn(c.items[i], Quitter)) return true;
            return false;
        }

        static bool EstUn(Container.Item it, string[] cles)
        {
            for (int k = 0; k < cles.Length; k++)
                if (it.localizeTitle == cles[k] || it.titleText == cles[k]) return true;
            return false;
        }

        // bouton de retour : par sa clé, sinon par le texte affiché (sans allocation : comparaison sans casse)
        static bool EstRetour(Container.Item it)
        {
            if (EstUn(it, Retours)) return true;
            Text tx = it.instance != null ? it.instance.title : null;
            if (tx == null || string.IsNullOrEmpty(tx.text)) return false;
            for (int k = 3; k < Retours.Length; k++)
                if (string.Equals(tx.text, Retours[k], StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        static bool Affiche(Container.Item it)
        {
            return it != null && it.instance != null && it.instance.gameObject.activeInHierarchy && it.instance.transform.parent != null;
        }

        // ancre de la colonne (« Quitter », sinon retour, sinon aucune : copie en dernier), modèle à copier et dernier
        // bouton affiché ; faux si la colonne n'a aucun bouton affiché
        static bool Analyser(Container c, out Container.Item ancre, out int genre, out Container.Item modele, out Container.Item dernier, out string cle)
        {
            ancre = modele = dernier = null;
            genre = GenreDernier;
            cle = null;
            if (c.items == null) return false;
            Container.Item quitter = null, retour = null;
            for (int i = 0; i < c.items.Count; i++)
            {
                Container.Item it = c.items[i];
                if (!Affiche(it) || it.instance.button == null) continue;
                dernier = it;
                if (quitter == null && EstUn(it, Quitter)) quitter = it;
                else if (retour == null && EstRetour(it)) retour = it;
            }
            if (dernier == null) return false;
            if (quitter != null) { ancre = quitter; genre = GenreQuitter; }
            else if (retour != null) { ancre = retour; genre = GenreRetour; }
            Transform parent = (ancre ?? dernier).instance.transform.parent;
            for (int m = 0; m < Modeles.Length && modele == null; m++)
                for (int i = 0; i < c.items.Count; i++)
                {
                    Container.Item it = c.items[i];
                    if (it == ancre || !Affiche(it) || it.instance.button == null || it.instance.transform.parent != parent || EstEntete(it)) continue;
                    if (it.localizeTitle != Modeles[m] && it.titleText != Modeles[m]) continue;
                    modele = it;
                    cle = Modeles[m];
                    break;
                }
            // sinon un autre bouton de la colonne (ni l'ancre, ni « Quitter », ni un retour) : le dernier trouvé
            if (modele == null)
                for (int i = 0; i < c.items.Count; i++)
                {
                    Container.Item it = c.items[i];
                    if (it == ancre || !Affiche(it) || it.instance.button == null || it.instance.transform.parent != parent || EstEntete(it)) continue;
                    if (EstUn(it, Quitter) || EstRetour(it)) continue;
                    modele = it;
                }
            if (modele == null) modele = ancre ?? dernier;
            if (cle == null) cle = string.IsNullOrEmpty(modele.localizeTitle) ? modele.titleText : modele.localizeTitle;
            return true;
        }

        // titre de la colonne (« Reskin_HeaderLabel », libellé ##mainmenu_options en tête de la colonne Options) : il a un
        // Button mais l'allure d'un titre, jamais un modèle (retour du 20/12 : bouton en grand titre dans Options en jeu)
        static bool EstEntete(Container.Item it)
        {
            return it.instance != null && it.instance.name.IndexOf("Header", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // la copie reste à sa place si le Container réordonne ses boutons (Populate, retour d'un sous-menu)
        static void Rang(Place p, Container.Item dernier)
        {
            if (!p.AvecDisposition) return;
            Transform c = p.Copie.transform;
            int i = c.GetSiblingIndex();
            if (p.Ancre != null)
            {
                if (p.Ancre.parent != c.parent) return;
                int q = p.Ancre.GetSiblingIndex();
                if (i == q - 1) return;
                c.SetSiblingIndex(i > q ? q : q - 1);
            }
            else
            {
                if (dernier == null || dernier.instance.transform.parent != c.parent) return;
                int d = dernier.instance.transform.GetSiblingIndex();
                if (i == d + 1) return;
                c.SetSiblingIndex(i > d ? d + 1 : d);
            }
            if (!p.AvertiRang)
            {
                p.AvertiRang = true;
                Plugin.Log.LogInfo("[Garde-robe] Bouton « Garde-robe » remis à sa place dans « " + p.Nom + " » (boutons du menu réordonnés).");
            }
        }

        // opacité cumulée des CanvasGroup parents (l'animation d'entrée du menu part de 0), gardée 0,2 s par objet
        // (Dictionary vidé sans être réalloué : aucune allocation une fois rempli)
        static readonly Dictionary<Transform, float> _opacites = new Dictionary<Transform, float>();
        static float _opacitesJusqua;
        static float Opacite(Transform t)
        {
            if (t == null) return 0f;
            float maintenant = Time.realtimeSinceStartup;
            if (maintenant >= _opacitesJusqua) { _opacites.Clear(); _opacitesJusqua = maintenant + 0.2f; }
            float a;
            if (_opacites.TryGetValue(t, out a)) return a;
            a = OpaciteBrute(t);
            _opacites[t] = a;
            return a;
        }

        static float OpaciteBrute(Transform t)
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

        // rectangle de la colonne à l'écran, pour poser le bouton IMGUI à côté (seulement quand il est dessiné)
        static readonly Vector3[] _coins = new Vector3[4];
        static void Colonne(Place p)
        {
            RectTransform r = p.Col != null ? p.Col.transform as RectTransform : null;
            if (r == null) return;
            Canvas canvas = r.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            r.GetWorldCorners(_coins);
            float droite = float.MinValue, bas = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                Vector2 v = RectTransformUtility.WorldToScreenPoint(cam, _coins[i]);
                if (v.x > droite) droite = v.x;
                if (v.y < bas) bas = v.y;
            }
            ColonneDroite = Mathf.Clamp(droite, 0f, Screen.width);
            ColonneBas = Mathf.Clamp(Screen.height - bas, 0f, Screen.height);   // y IMGUI (origine en haut)
        }

        // boutons d'un Container pour le relevé : clé ou texte, et état
        static string Boutons(Container c)
        {
            if (c.items == null || c.items.Count == 0) return "(aucun)";
            var sb = new StringBuilder();
            for (int j = 0; j < c.items.Count && j < 12; j++)
            {
                Container.Item it = c.items[j];
                if (it == null) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(string.IsNullOrEmpty(it.localizeTitle) ? it.titleText : it.localizeTitle)
                  .Append(it.instance == null ? " (-)" : it.instance.gameObject.activeInHierarchy ? " (affiché)" : " (caché)");
            }
            if (c.items.Count > 12) sb.Append(", …");
            return sb.ToString();
        }

        // relevé unique, au plus une trentaine de lignes, quand aucune colonne n'est trouvée
        static void Diagnostic(int ctx)
        {
            try
            {
                var sb = new StringBuilder();
                sb.Append("[Garde-robe] Relevé du " + NomContexte(ctx) + " (scène « ").Append(SceneManager.GetActiveScene().name).Append(" ») :");
                Container[] cs = UnityEngine.Object.FindObjectsOfType<Container>();
                for (int i = 0; i < cs.Length && i < 8; i++)
                    sb.Append("\n  Container « ").Append(Chemin(cs[i].transform)).Append(" », items : ").Append(Boutons(cs[i]));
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
                    sb.Append("] opacité ").Append(OpaciteBrute(sel[i].transform).ToString("0.00"));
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

        static void Copier(Place p, Container.Item itAncre, int genre, Container.Item itModele, Container.Item dernier, string cle)
        {
            GameObject go = null;
            try
            {
                Containee ceModele = itModele.instance;
                GameObject modele = ceModele.gameObject;
                Transform parent = modele.transform.parent;
                // copies égarées (colonne repeuplée, scène rechargée) : retirées pour ne jamais en voir deux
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
                p.Majuscules = itModele.IsTitleCaps;
                // localiseurs éventuels retirés (sinon un changement de langue réécrirait le libellé)
                LegacyBaseTextLocalizer[] locs = go.GetComponentsInChildren<LegacyBaseTextLocalizer>(true);
                for (int i = 0; i < locs.Length; i++) UnityEngine.Object.DestroyImmediate(locs[i]);
                string textePrincipal = principal.text ?? "";

                // détaché du menu : un clic ne doit pas déclencher le bouton copié (Options, Retour, Quitter…)
                Containee[] ces = go.GetComponentsInChildren<Containee>(true);
                p.ConteneurSon = ceModele.container;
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
                string composants = Nettoyer(go);
                if (go.GetComponent<Survol>() == null) go.AddComponent<Survol>();
                string icone = RemplacerIcone(go, b.image);

                // place : juste avant l'ancre ; sans ancre, après le dernier bouton ; sans disposition automatique,
                // sous le dernier bouton du parent
                Transform ancre = itAncre != null ? itAncre.instance.transform : null;
                p.AvecDisposition = parent.GetComponent<LayoutGroup>() != null;
                string place;
                int idx = go.transform.GetSiblingIndex();
                if (ancre != null && ancre.parent == parent)
                {
                    int q = ancre.GetSiblingIndex();
                    go.transform.SetSiblingIndex(idx > q ? q : q - 1);
                    place = "avant « " + ancre.name + " »" + (genre == GenreQuitter ? " (Quitter)" : " (retour)");
                }
                else if (ancre == null && dernier.instance.transform.parent == parent)
                {
                    int d = dernier.instance.transform.GetSiblingIndex();
                    go.transform.SetSiblingIndex(idx > d ? d + 1 : d);
                    place = "en dernier, après « " + dernier.instance.name + " » (aucun bouton « Retour » reconnu)";
                }
                else
                {
                    go.transform.SetSiblingIndex(modele.transform.GetSiblingIndex() + 1);
                    place = "après « " + modele.name + " »";
                    p.AvecDisposition = false;   // ancre ailleurs : pas de remise en place
                }
                if (parent.GetComponent<LayoutGroup>() == null) place = Placer(go.GetComponent<RectTransform>(), modele.transform, parent);

                p.Texte = principal;
                // autres textes : même texte que le principal (ombre, contour) → même libellé ; sinon sous-titre
                Text[] tous = go.GetComponentsInChildren<Text>(true);
                var echos = new List<Text>();
                var sous = new List<Text>();
                for (int i = 0; i < tous.Length; i++)
                {
                    if (tous[i] == principal || string.IsNullOrEmpty(tous[i].text)) continue;
                    if (tous[i].text == textePrincipal) echos.Add(tous[i]); else sous.Add(tous[i]);
                }
                p.Echos = echos.ToArray();
                p.SousTextes = sous.ToArray();

                p.Copie = go;
                p.Modele = modele;
                p.CeModele = ceModele;
                p.Ancre = ancre;
                p.CeAncre = itAncre != null ? itAncre.instance : null;
                p.Genre = genre;
                p.GroupeModele = modele.GetComponent<CanvasGroup>();
                p.GroupeCopie = go.GetComponent<CanvasGroup>();
                p.ProchainRang = Time.realtimeSinceStartup + 0.5f;
                Textes(p);
                // police et sprite de l'habillage : ceux d'une colonne principale seulement (les sous-menus ont d'autres
                // sprites ; Habillage ne lit de toute façon le sprite qu'une fois)
                if (genre == GenreQuitter) Habillage.DepuisBoutonDuJeu(principal, b.image);
                // relevé unique par colonne : la colonne est repeuplée à chaque ouverture du menu
                if (!p.Annonce)
                {
                    p.Annonce = true;
                    string ligne = "[Garde-robe] Bouton « Garde-robe » ajouté dans « " + p.Nom + " » (" + NomContexte(p.Ctx) + ", copie de « " +
                                   modele.name + " », " + cle + ", " + place + ") ; boutons de la colonne : " + Boutons(p.Col) +
                                   " ; composants de la copie : " + composants + " ; icône : " + icone + ".";
                    if (genre == GenreDernier) Plugin.Log.LogWarning(ligne); else Plugin.Log.LogInfo(ligne);
                }
            }
            catch (Exception e)
            {
                if (go != null) UnityEngine.Object.Destroy(go);
                Detruire(p);
                p.Abandon = true;
                if (!p.AvertiEchec)
                {
                    p.AvertiEchec = true;
                    Plugin.Log.LogWarning("[Garde-robe] Copie du bouton dans « " + p.Nom + " » (" + NomContexte(p.Ctx) + ") impossible : " + e.Message +
                                          " (bouton IMGUI en repli, à droite de la colonne, plus d'essai dans cette colonne).");
                }
            }
        }

        // Icône du bouton copié (retour du 20/12 : « à la place du rouage, l'icône du mod, le cintre et le pantalon en
        // noir ») : le modèle (Options, Sauvegarder) porte une petite Image à côté du libellé. Toute Image de la copie
        // autre que le fond du bouton (et que les images qui partagent son sprite) reçoit la silhouette noire du cintre.
        // Rend une description courte pour la ligne du journal.
        static string RemplacerIcone(GameObject go, Image fond)
        {
            try
            {
                Sprite noir = Ressources.Silhouette("garderobe_64");
                if (noir == null) return "silhouette absente, icône du modèle gardée";
                Image[] images = go.GetComponentsInChildren<Image>(true);
                var sb = new StringBuilder();
                for (int i = 0; i < images.Length; i++)
                {
                    Image im = images[i];
                    if (im == null || im == fond || im.sprite == null) continue;
                    if (fond != null && im.sprite == fond.sprite) continue;
                    if (sb.Length > 0) sb.Append(", ");
                    sb.Append("« ").Append(im.sprite.name).Append(" » (").Append(im.gameObject.name).Append(')');
                    im.sprite = noir;
                    im.overrideSprite = null;
                    im.type = Image.Type.Simple;
                    im.preserveAspect = true;
                }
                return sb.Length > 0 ? "remplacée : " + sb : "aucune image d'icône dans le modèle";
            }
            catch (Exception e) { return "remplacement impossible (" + e.Message + ")"; }
        }

        // retire de la copie tout MonoBehaviour qui ne vient pas de Unity (UnityEngine.UI, UnityEngine.EventSystems…), sauf
        // Containee (détaché plus haut, il porte le texte et l'état d'affichage) : un script du jeu copié avec le bouton
        // (annulation par Échap, raccourci, son…) ne doit rien déclencher. Rend la liste des composants restants (journal).
        static string Nettoyer(GameObject go)
        {
            var retires = new List<string>();
            MonoBehaviour[] mbs = go.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < mbs.Length; i++)
            {
                MonoBehaviour mb = mbs[i];
                if (mb == null || mb is Containee) continue;
                string ns = mb.GetType().Namespace ?? "";
                if (ns == "UnityEngine" || ns.StartsWith("UnityEngine.", StringComparison.Ordinal)) continue;
                retires.Add(mb.GetType().Name);
                try { UnityEngine.Object.DestroyImmediate(mb); }
                catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] Composant « " + mb.GetType().Name + " » de la copie non retiré : " + e.Message); }
            }
            var sb = new StringBuilder();
            Component[] restes = go.GetComponents<Component>();
            for (int i = 0; i < restes.Length; i++)
                if (restes[i] != null) sb.Append(sb.Length > 0 ? ", " : "").Append(restes[i].GetType().Name);
            sb.Append(" (retirés : ");
            if (retires.Count == 0) sb.Append("aucun");
            for (int i = 0; i < retires.Count; i++) sb.Append(i > 0 ? ", " : "").Append(retires[i]);
            sb.Append(")");
            return sb.ToString();
        }

        static void Clic()
        {
            Son(MenuSound.Suffix.Select);
            int ctx = _vue != null ? _vue.Ctx : Contexte;
            if (ctx == EnJeu)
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

        static void Textes(Place p)
        {
            p.VersionLangue = Langue.Version;
            string s = Langue.T("Garde-robe", "Wardrobe");
            if (p.Majuscules) s = s.ToUpper();
            if (p.Texte != null) p.Texte.text = s;
            if (p.Echos != null)
                for (int i = 0; i < p.Echos.Length; i++)
                    if (p.Echos[i] != null) p.Echos[i].text = s;
            if (p.SousTextes != null)
                for (int i = 0; i < p.SousTextes.Length; i++)
                    if (p.SousTextes[i] != null) p.SousTextes[i].text = Langue.T("Points et paliers de la garde-robe", "Wardrobe points and tiers");
        }

        internal static void Son(MenuSound.Suffix s)
        {
            try
            {
                Container c = _vue != null ? _vue.ConteneurSon : null;
                if (c != null) SoundEngine.Play(MenuSound.GetSoundLabel(s, c));
            }
            catch { }
        }

        // sons de survol du menu (la copie n'a plus de Container pour les jouer)
        internal class Survol : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            public void OnPointerEnter(PointerEventData e) { Son(MenuSound.Suffix.RolloverOn); }
            public void OnPointerExit(PointerEventData e) { Son(MenuSound.Suffix.RolloverOff); }
        }
    }
}

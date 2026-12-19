// CastleStoryRework.Magique — roue du clic droit maintenu sur un portail (0.1.1).
//
// Le portail est une copie de la statue de chevalier : sans ce fichier, Bricktrons sélectionnés + clic droit maintenu
// sur lui ouvrent la roue d'un objet décoratif (Se déplacer vers, Briser…), sans moyen de le traverser.
// Les superpositions du plugin (Superpositions/remplacements.txt) ajoutent :
//  - dans MENU Bricktron (tous métiers, Bricktrons à soi), avant « Else: » : « Else: CsrPortail » → MENU CsrPortail ;
//  - MENU CsrPortail : « Traverser le portail », Briser l'objet, Se tourner vers, Se déplacer vers (aller au portail
//    sans le traverser). « Traverser le portail » est :
//      · un bouton direct (BUTTON CsrPortailTraverser, Event_CsrPortail_Traverser) si le portail ne mène qu'à un autre ;
//      · un sous-menu de la roue du jeu (BUTTON CsrPortailDestinations) s'il en a plusieurs (If: Condition_CsrPortail_
//        Plusieurs) : 8 emplacements fixes BUTTON CsrPortailDest1…8 (Effect Event_CsrPortail_DestK, Hover
//        Event_CsrPortail_SurvolK), chacun montré seulement si la destination n°K existe (If: Condition_CsrPortail_DestK,
//        sinon Hole). Destinations numérotées de la plus proche à la plus lointaine, 8 au plus.
//  - les textes (anglais, français) : le titre des boutons est remplacé à l'ouverture de la roue (postfix sur
//    PieContenu.GetButtonData : « && » devant le texte = texte affiché tel quel par I2Helper.TryGet), par ex.
//    « Portail n°1 - 123 blocs », et l'infobulle donne la direction vue de la caméra et la hauteur.
// Pourquoi la roue du jeu et plus une fenêtre : retour joueur 0.1.1 (« ça se voit que c'est un menu en plus »). Le jeu
// recompile le menu à chaque ouverture de la roue (PieContenu.GenerateButtonData pose Instructions.objet / sujets puis
// Menu.Batir, qui évalue les « If: » par Instructions.Evaluate → Instructions.conditions) : conditions et textes
// suivent donc les portails construits ou détruits.
// Le tag « CsrPortail » n'est vrai QUE pour un objet qui porte un PortailMarqueur (postfix UISelectable.CheckTag, lu par
// Menu.TestHover → Oracle.TrouverTag) ; les autres tags de la statue ne changent pas.
// Les commandes sont exécutées au clic par Instructions.Execute sur la machine qui clique (hôte ou invité) : portail visé
// (Instructions.objet), Bricktrons sélectionnés (Instructions.sujets), puis PortailOrdre.Commander / CommanderVers.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Brix.Engine;
using Brix.Game.AI;
using CastleStoryRework.AI;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Magique
{
    public static class PortailRoue
    {
        public const string Tag = "CsrPortail";
        const string Commande = "Event_CsrPortail_Traverser";
        const string CondPlusieurs = "Condition_CsrPortail_Plusieurs";
        const string PrefixeBouton = "CsrPortailDest";
        internal const int MaxDestinations = 8;   // emplacements CsrPortailDest1…8 du sous-menu

        static readonly string[] CmdDest = new string[MaxDestinations];
        static readonly string[] CmdSurvol = new string[MaxDestinations];
        static readonly string[] CondDest = new string[MaxDestinations];
        static readonly object Vrai = true, Faux = false;   // valeurs des conditions, encadrées une fois pour toutes

        static IDictionary _commandes, _conditions;
        static FieldInfo _objet, _sujets, _boutonNom;
        static float _prochain;
        static bool _echec, _fait, _journalRoue, _journalCommande, _journalTextes;
        static int _journauxMenu;
        static readonly List<Labor> _labors = new List<Labor>();

        // destinations du portail visé, triées par distance (relevées à l'ouverture de la roue, gardées pour le clic)
        static readonly List<PortailMarqueur> _dests = new List<PortailMarqueur>();
        static PortailMarqueur _destsA;
        static int _destsImage = -1;
        static Vector3 _origineTri;
        static readonly Comparison<PortailMarqueur> _parDistance = ParDistance;

        static PortailRoue()
        {
            for (int i = 0; i < MaxDestinations; i++)
            {
                CmdDest[i] = "Event_CsrPortail_Dest" + (i + 1);
                CmdSurvol[i] = "Event_CsrPortail_Survol" + (i + 1);
                CondDest[i] = "Condition_CsrPortail_Dest" + (i + 1);
            }
        }

        internal static void Init(Harmony h)
        {
            try
            {
                MethodInfo m = AccessTools.Method(AccessTools.TypeByName("Brix.UI.GameSelector.UISelectable"), "CheckTag");
                h.Patch(m, postfix: new HarmonyMethod(typeof(PortailRoue).GetMethod("CheckTagPostfix")));
                Plugin.Log.LogInfo("Patch OK : UISelectable.CheckTag (roue du portail, tag « " + Tag + " »)");
            }
            catch (Exception e) { Plugin.Log.LogError("[Portail] roue : patch UISelectable.CheckTag échoué : " + e.Message); }
            try
            {
                Type pie = AccessTools.TypeByName("Brix.Legacy.PieContenu");
                Type bouton = pie == null ? null : pie.GetNestedType("Bouton", BindingFlags.Public | BindingFlags.NonPublic);
                _boutonNom = bouton == null ? null : AccessTools.Field(bouton, "nom");
                if (_boutonNom == null) throw new Exception("PieContenu.Bouton.nom introuvable");
                h.Patch(AccessTools.Method(pie, "GetButtonData"), postfix: new HarmonyMethod(typeof(PortailRoue).GetMethod("GetButtonDataPostfix")));
                Plugin.Log.LogInfo("Patch OK : PieContenu.GetButtonData (textes des destinations du portail dans la roue)");
            }
            catch (Exception e) { Plugin.Log.LogError("[Portail] roue : patch PieContenu.GetButtonData échoué (titres génériques sur les destinations) : " + e.Message); }
        }

        // tag « CsrPortail » : seulement pendant l'évaluation de la roue (rare), d'où l'absence de cache
        public static void CheckTagPostfix(object __instance, string __0, ref bool __result)
        {
            if (__result || __0 != Tag) return;
            Component c = __instance as Component;
            if (c == null || c.GetComponentInParent<PortailMarqueur>() == null) return;
            __result = true;
            // la roue va évaluer les conditions du menu CsrPortail : elles doivent être enregistrées avant
            if (!_echec) Ajouter();
            if (_journalRoue) return;
            _journalRoue = true;
            Plugin.Log.LogInfo("[Portail] roue : menu « " + Tag + " » (Traverser le portail) sur le portail" +
                               (_commandes != null && _commandes.Contains(Commande) && _conditions != null && _conditions.Contains(CondPlusieurs)
                                   ? "" : " ; ATTENTION : boutons du portail pas encore enregistrés"));
        }

        // les dictionnaires des commandes et conditions sont remplis par Instructions.Batire au chargement : enregistrement
        // toutes les 2 s jusqu'à réussite, puis vérification espacée (dictionnaires refaits par le jeu)
        internal static void Tick()
        {
            if (_echec || Time.realtimeSinceStartup < _prochain) return;
            _prochain = Time.realtimeSinceStartup + (_fait ? 10f : 2f);
            if (Superpositions.Sauter("Portail : boutons « Traverser le portail » du menu en roue")) { _echec = true; return; }
            Ajouter();
        }

        static void Ajouter()
        {
            try
            {
                if (_commandes == null)
                {
                    Type ins = AccessTools.TypeByName("Brix.Legacy.Instructions");
                    if (ins == null) { _echec = true; Plugin.Log.LogWarning("[Portail] roue : classe Instructions introuvable, pas de bouton « Traverser »."); return; }
                    FieldInfo f = AccessTools.Field(ins, "commendes");
                    FieldInfo fc = AccessTools.Field(ins, "conditions");
                    _objet = AccessTools.Field(ins, "objet");
                    _sujets = AccessTools.Field(ins, "sujets");
                    _commandes = f == null ? null : f.GetValue(null) as IDictionary;
                    _conditions = fc == null ? null : fc.GetValue(null) as IDictionary;
                    if (_commandes == null || _conditions == null || _objet == null || _sujets == null)
                    {
                        _echec = true;
                        Plugin.Log.LogWarning("[Portail] roue : Instructions.commendes / conditions / objet / sujets introuvable, pas de bouton « Traverser ».");
                        return;
                    }
                }
                // dictionnaire encore vide (Batire pas encore passé) : on attend une commande du jeu
                if (!_commandes.Contains("Action_MoveTo")) return;
                _fait = true;
                if (_commandes.Contains(Commande) && _conditions.Contains(CondPlusieurs)) return;
                _commandes[Commande] = new Action(Traverser);
                _conditions[CondPlusieurs] = new Func<object>(Plusieurs);
                for (int i = 0; i < MaxDestinations; i++)
                {
                    int k = i;   // copie pour la fermeture
                    _commandes[CmdDest[i]] = new Action(() => Choisir(k));
                    _commandes[CmdSurvol[i]] = new Action(() => Survoler(k));
                    _conditions[CondDest[i]] = new Func<object>(() => Existe(k));
                }
                if (!_journalCommande)
                {
                    _journalCommande = true;
                    Plugin.Log.LogInfo("[Portail] roue : boutons enregistrés : « " + Commande + " », " + MaxDestinations + " destinations (" +
                                       CmdDest[0] + "…" + MaxDestinations + ", survol, conditions " + CondPlusieurs + " / " + CondDest[0] + "…" + MaxDestinations +
                                       ") ; " + _commandes.Count + " commandes, " + _conditions.Count + " conditions.");
                }
            }
            catch (Exception e) { _echec = true; Plugin.Log.LogError("[Portail] roue : enregistrement des boutons échoué : " + e); }
        }

        // ---------------------------------------------------------------- portail visé et destinations
        static PortailMarqueur Vise()
        {
            if (_objet == null) return null;
            object o = _objet.GetValue(null);
            GameObject go = o as GameObject;
            if (go == null && o is Component) go = ((Component)o).gameObject;
            return go == null ? null : go.GetComponentInParent<PortailMarqueur>();
        }

        static int ParDistance(PortailMarqueur x, PortailMarqueur y)
        {
            return (x.transform.position - _origineTri).sqrMagnitude.CompareTo((y.transform.position - _origineTri).sqrMagnitude);
        }

        // relevé une fois par image et par portail : la roue évalue 9 conditions puis lit les titres dans la même image
        static void Relever(PortailMarqueur a)
        {
            if (a == _destsA && Time.frameCount == _destsImage) return;
            _destsA = a; _destsImage = Time.frameCount;
            if (a == null) { _dests.Clear(); return; }
            Portail.Destinations(a, _dests);
            _origineTri = a.transform.position;
            _dests.Sort(_parDistance);
            if (_dests.Count > MaxDestinations) _dests.RemoveRange(MaxDestinations, _dests.Count - MaxDestinations);
        }

        static object Plusieurs()
        {
            try { Relever(Vise()); return _dests.Count >= 2 ? Vrai : Faux; }
            catch { return Faux; }
        }

        static object Existe(int i)
        {
            try { Relever(Vise()); return i < _dests.Count ? Vrai : Faux; }
            catch { return Faux; }
        }

        // destination n°i du dernier relevé (celui de l'ouverture de la roue), si le portail visé n'a pas changé
        static PortailMarqueur Destination(PortailMarqueur a, int i)
        {
            if (a == null || a != _destsA) { _destsImage = -1; Relever(a); }
            return i >= 0 && i < _dests.Count ? _dests[i] : null;
        }

        // ---------------------------------------------------------------- textes (PieContenu.GetButtonData)
        public static void GetButtonDataPostfix(object __0, Hashtable __result)
        {
            try
            {
                if (__0 == null || __result == null || _boutonNom == null) return;
                string nom = _boutonNom.GetValue(__0) as string;
                if (nom == null || nom.Length != PrefixeBouton.Length + 1 || !nom.StartsWith(PrefixeBouton, StringComparison.Ordinal)) return;
                int i = nom[nom.Length - 1] - '1';
                if (i < 0 || i >= MaxDestinations || _destsA == null || i >= _dests.Count || _dests[i] == null) return;
                Vector3 d = _dests[i].transform.position - _destsA.transform.position;
                string titre = Titre(i, d);
                __result["titre"] = "&&" + titre;
                __result["tooltip"] = "&&" + Infobulle(d);
                if (i == 0 && _journauxMenu < 10)
                {
                    _journauxMenu++;
                    var sb = new System.Text.StringBuilder();
                    for (int j = 0; j < _dests.Count; j++)
                        sb.Append(j > 0 ? ", " : "").Append("« ").Append(Titre(j, _dests[j].transform.position - _destsA.transform.position)).Append(" »");
                    Plugin.Log.LogInfo("[Portail] roue (" + _journauxMenu + "/10) : sous-menu « Traverser le portail » du portail en " +
                                       XYZ.FromVector3(_destsA.transform.position + Vector3.up * 0.1f) + " : " + _dests.Count + " destination(s) : " + sb + ".");
                }
            }
            catch (Exception e)
            {
                if (_journalTextes) return;
                _journalTextes = true;
                Plugin.Log.LogWarning("[Portail] roue : texte d'une destination : " + e.Message);
            }
        }

        static string Titre(int i, Vector3 d)
        {
            return string.Format(Texte("##gamemenu_csr_portal_dest", "Portail n°{0} - {1} blocs"), i + 1, Mathf.RoundToInt(d.magnitude));
        }

        static string Infobulle(Vector3 d)
        {
            Camera cam = Camera.main;
            Vector3 avant = cam != null ? cam.transform.forward : Vector3.forward;
            avant.y = 0f; if (avant.sqrMagnitude < 0.0001f) avant = Vector3.forward;
            avant.Normalize();
            Vector3 droite = new Vector3(avant.z, 0f, -avant.x);
            Vector3 hz = new Vector3(d.x, 0f, d.z);
            string dir;
            if (hz.sqrMagnitude < 0.25f) dir = Texte("##gamemenu_csr_portal_dir_here", "Juste ici");
            else
            {
                float ang = Vector3.Angle(avant, hz);
                bool gauche = Vector3.Dot(droite, hz) < 0f;
                if (ang <= 30f) dir = Texte("##gamemenu_csr_portal_dir_ahead", "Devant");
                else if (ang < 60f) dir = gauche ? Texte("##gamemenu_csr_portal_dir_ahead_left", "Devant à gauche") : Texte("##gamemenu_csr_portal_dir_ahead_right", "Devant à droite");
                else if (ang <= 120f) dir = gauche ? Texte("##gamemenu_csr_portal_dir_left", "À gauche") : Texte("##gamemenu_csr_portal_dir_right", "À droite");
                else if (ang < 150f) dir = gauche ? Texte("##gamemenu_csr_portal_dir_behind_left", "Derrière à gauche") : Texte("##gamemenu_csr_portal_dir_behind_right", "Derrière à droite");
                else dir = Texte("##gamemenu_csr_portal_dir_behind", "Derrière");
            }
            int h = Mathf.RoundToInt(d.y);
            string haut = h > 4 ? string.Format(Texte("##gamemenu_csr_portal_higher", " - plus haut de {0} blocs"), h)
                        : (h < -4 ? string.Format(Texte("##gamemenu_csr_portal_lower", " - plus bas de {0} blocs"), -h) : "");
            return string.Format(Texte("##gamemenu_csr_portal_dest_text", "{0}{1}. Les Bricktrons sélectionnés entrent dans ce portail et ressortent par celui-là."), dir, haut);
        }

        // texte de la langue du jeu (fichiers language.csv superposés), sinon le texte français
        static string Texte(string cle, string defaut)
        {
            try
            {
                string t = Brix.Utils.I2Helper.TryGet(cle);
                return string.IsNullOrEmpty(t) || t == cle ? defaut : t;
            }
            catch { return defaut; }
        }

        // ---------------------------------------------------------------- commandes
        static void Sujets()
        {
            _labors.Clear();
            IEnumerable sujets = _sujets.GetValue(null) as IEnumerable;
            if (sujets == null) return;
            foreach (object x in sujets)
            {
                GameObject g = x as GameObject;
                if (g == null && x is Component) g = ((Component)x).gameObject;
                Labor l = g == null ? null : g.GetComponent<Labor>();
                if (l != null && !_labors.Contains(l)) _labors.Add(l);
            }
        }

        // bouton direct (une seule destination)
        static void Traverser()
        {
            try
            {
                PortailMarqueur a = Vise();
                Sujets();
                Plugin.Log.LogInfo("[Portail] roue : « Traverser le portail » : " + (a != null ? "portail en " + XYZ.FromVector3(a.transform.position + Vector3.up * 0.1f) : "pas un portail") +
                                   ", " + _labors.Count + " Bricktron(s) sélectionné(s).");
                if (a == null) { PortailOrdre.Message("Visez un portail pour le traverser.", "Aim at a portal to cross it."); return; }
                PortailOrdre.Commander(_labors, a);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Portail] roue : « Traverser le portail » : " + (e.InnerException ?? e).Message); }
            finally { _labors.Clear(); }
        }

        // bouton « Portail n°K » du sous-menu
        static void Choisir(int i)
        {
            try
            {
                PortailMarqueur a = Vise();
                if (a == null) { PortailOrdre.Message("Visez un portail pour le traverser.", "Aim at a portal to cross it."); return; }
                PortailMarqueur b = Destination(a, i);
                Sujets();
                if (b == null)
                {
                    PortailOrdre.Message("Cette destination n'existe plus.", "This destination no longer exists.");
                    Plugin.Log.LogInfo("[Portail] roue : destination n°" + (i + 1) + " disparue entre l'ouverture de la roue et le clic.");
                    return;
                }
                PortailOrdre.CommanderVers(_labors, a, b, i + 1);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Portail] roue : destination n°" + (i + 1) + " : " + (e.InnerException ?? e).Message); }
            finally { _labors.Clear(); }
        }

        // survol d'un bouton de destination : le portail d'arrivée brille (PortailArche lit PortailOrdre.Signale)
        static void Survoler(int i)
        {
            try { PortailOrdre.Signaler(Destination(Vise(), i)); }
            catch { }
        }
    }
}

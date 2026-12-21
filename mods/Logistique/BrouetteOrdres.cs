// 0.1.2 (fiche docs/design/brouette-menu.md) : ordres de la roue de la brouette, en plus de « Déplacer » :
//  - « Attendre qu'elle soit pleine » / « Vider dès que possible » (une seule case, libellé selon le mode, comme la
//    porte) : en mode Attendre, la règle des 20 s sans dépôt est ignorée, la brouette ne part vider qu'au seuil
//    SeuilVidage (Brouette.BesoinVidage, état Libre de TickBarrows) ;
//  - « Laisser ici » : sa place devient l'endroit où elle est (homePos), sans choix ni trajet ;
//  - « Vider » : vidage au stockage tout de suite, sans attendre le seuil (Brouette.OrdreVider).
// Boutons et menu ajoutés par Superpositions (PieMenu_Buttons / PieMenu_Menus / language.csv) ; commandes et conditions
// enregistrées ici dans Brix.Legacy.Instructions (modèle : Brouette.Deplacer, Magique PortailRoue).
// Mode et place non sauvegardés (champs NonSerialized). Ordres réservés à l'hôte (les brouettes sont pilotées par lui) :
// chez l'invité, un message seulement.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Logistique
{
    internal static class BrouetteOrdres
    {
        const string CmdAttendre = "Event_CsrBrouette_Attendre", CmdNormal = "Event_CsrBrouette_Normal",
                     CmdLaisser = "Event_CsrBrouette_Laisser", CmdVider = "Event_CsrBrouette_Vider";
        const string CondOrdres = "Condition_CsrBrouette_Ordres", CondAttendre = "Condition_CsrBrouette_AttendrePleine";
        const string MsgInviteFr = "Seul l'hôte peut donner cet ordre à la brouette.", MsgInviteEn = "Only the host can give this order to the wheelbarrow.";
        static readonly object Vrai = true, Faux = false;

        // réglage OrdresRoue, relu toutes les 2 s au plus (lu chaque image par BesoinVidage : pas d'accès au réglage là)
        internal static bool Actif = true;
        static bool _init, _echec, _fait, _patchOk;
        static float _prochain, _prochainReglage;
        static FieldInfo _fCmds, _fConds, _objet, _sujets;
        static readonly List<BrouetteObjet> _cibles = new List<BrouetteObjet>(4);

        // mode « Attendre pleine » effectif pour cette brouette
        internal static bool Attend(BrouetteObjet b) { return Actif && b != null && b.attendrePleine; }

        // Relecture 0.1.2 : la roue teste le tag « Brouette » (UISelectable.CheckTag) juste avant d'évaluer les conditions du
        // menu : les commandes sont enregistrées là si le Tick ne l'a pas encore fait (modèle : Magique PortailRoue).
        internal static void Init(Harmony h)
        {
            try
            {
                MethodInfo m = AccessTools.Method(AccessTools.TypeByName("Brix.UI.GameSelector.UISelectable"), "CheckTag", new[] { typeof(string) });
                if (m == null) { Plugin.Log.LogWarning("[Brouette] ordres de roue : UISelectable.CheckTag introuvable, enregistrement par le Tick seulement."); return; }
                h.Patch(m, postfix: new HarmonyMethod(typeof(BrouetteOrdres).GetMethod("CheckTagPostfix")));
                Plugin.Log.LogInfo("Patch OK : UISelectable.CheckTag (ordres de la roue de la brouette enregistrés avant l'ouverture)");
            }
            catch (Exception e) { Plugin.Log.LogError("[Brouette] ordres de roue : patch UISelectable.CheckTag échoué : " + e.Message); }
        }

        // appelé à l'ouverture de la roue seulement (rare) ; rien à faire une fois enregistré
        public static void CheckTagPostfix(string __0, bool __result)
        {
            if (_fait || _echec || !__result || __0 != "Brouette") return;
            try
            {
                if (Superpositions.Sauter("Brouette : ordres de la roue (Attendre, Laisser ici, Vider)")) { _echec = true; return; }
                Enregistrer();
            }
            catch { }
        }

        // appelée chaque image par Brouette.Tick (invité compris) ; travail réel toutes les 2 s, puis 10 s une fois enregistré
        internal static void Tick()
        {
            float now = Time.realtimeSinceStartup;
            if (now >= _prochainReglage)
            {
                _prochainReglage = now + 2f;
                Actif = Plugin.OrdresBrouette == null || Plugin.OrdresBrouette.Value;
            }
            if (_echec || now < _prochain) return;
            _prochain = now + (_fait ? 10f : 2f);
            if (Superpositions.Sauter("Brouette : ordres de la roue (Attendre, Laisser ici, Vider)")) { _echec = true; return; }
            Enregistrer();
        }

        // les dictionnaires sont remplis par le jeu au chargement (et peuvent être refaits) : relus à chaque passage
        static void Enregistrer()
        {
            try
            {
                if (!_init)
                {
                    _init = true;
                    Type ins = AccessTools.TypeByName("Brix.Legacy.Instructions");
                    _fCmds = ins == null ? null : AccessTools.Field(ins, "commendes");
                    _fConds = ins == null ? null : AccessTools.Field(ins, "conditions");
                    _objet = ins == null ? null : AccessTools.Field(ins, "objet");
                    _sujets = ins == null ? null : AccessTools.Field(ins, "sujets");
                    if (_fCmds == null || _fConds == null || _objet == null)
                    {
                        _echec = true;
                        Plugin.Log.LogError("Brouette : ordres de roue : Instructions.commendes / conditions / objet introuvable, pas d'ordres dans la roue.");
                        return;
                    }
                }
                IDictionary cmds = _fCmds.GetValue(null) as IDictionary;
                IDictionary conds = _fConds.GetValue(null) as IDictionary;
                // dictionnaire encore vide (pas encore rempli par le jeu) : on attend une commande de la palette
                if (cmds == null || conds == null || !cmds.Contains("Event_Stockpile_Exclude_OrangeCrystal")) return;
                _fait = true;
                if (cmds.Contains(CmdVider) && conds.Contains(CondAttendre)) return;
                cmds[CmdAttendre] = new Action(Attendre);
                cmds[CmdNormal] = new Action(Normal);
                cmds[CmdLaisser] = new Action(Laisser);
                cmds[CmdVider] = new Action(Vider);
                conds[CondOrdres] = new Func<object>(OrdresVisibles);
                conds[CondAttendre] = new Func<object>(AttendrePleine);
                if (!_patchOk)
                {
                    _patchOk = true;
                    Plugin.Log.LogInfo("Patch OK : Brouette ordres de roue (Attendre, Laisser ici, Vider)" + (Actif ? "" : " ; réglage OrdresRoue = false : boutons cachés"));
                }
                else Plugin.Log.LogInfo("[Brouette] ordres de roue : commandes de nouveau enregistrées (dictionnaires refaits par le jeu).");
            }
            catch (Exception e) { _echec = true; Plugin.Log.LogError("Brouette : ordres de roue : enregistrement échoué : " + e); }
        }

        // ---------------------------------------------------------------- conditions (évaluées à l'ouverture de la roue)
        static object OrdresVisibles() { return Actif ? Vrai : Faux; }

        // libellé de la bascule : celui de la première brouette visée
        static object AttendrePleine()
        {
            try { return Cibles() > 0 && _cibles[0].attendrePleine ? Vrai : Faux; }
            catch { return Faux; }
        }

        // brouette visée (Instructions.objet) ; les brouettes sélectionnées (sujets) ne comptent que si l'objet visé n'est
        // pas une brouette, ou s'il fait lui-même partie de la sélection (relecture 0.1.2 : un clic droit sur une brouette
        // non sélectionnée ne doit pas changer les autres) ; sans doublon
        static int Cibles()
        {
            _cibles.Clear();
            GameObject o = _objet == null ? null : Objet(_objet.GetValue(null));
            BrouetteObjet b = o == null ? null : o.GetComponentInParent<BrouetteObjet>();
            if (b != null) _cibles.Add(b);
            IEnumerable subs = _sujets == null ? null : _sujets.GetValue(null) as IEnumerable;
            if (subs == null) return _cibles.Count;
            bool visee = false;
            foreach (object x in subs)
            {
                GameObject g = Objet(x);
                BrouetteObjet s = g == null ? null : g.GetComponentInParent<BrouetteObjet>();
                if (s == null) continue;
                if (s == b) visee = true;
                else if (!_cibles.Contains(s)) _cibles.Add(s);
            }
            // objet visé = brouette hors sélection : elle seule
            if (b != null && !visee && _cibles.Count > 1) { _cibles.Clear(); _cibles.Add(b); }
            return _cibles.Count;
        }

        static GameObject Objet(object x)
        {
            GameObject g = x as GameObject;
            if (g == null && x is Component) g = ((Component)x).gameObject;
            return g;
        }

        // ---------------------------------------------------------------- commandes
        // commun : cibles trouvées, ordre permis (réglage, hôte) ; sinon message
        static bool Pret(string ordre)
        {
            if (!Actif) return false;
            if (Cibles() == 0) { Plugin.Log.LogInfo("[Brouette] ordre « " + ordre + " » : aucune brouette visée."); return false; }
            if (Brouette.IsGuest)
            {
                Plugin.Log.LogInfo("[Brouette] ordre « " + ordre + " » : " + MsgInviteFr);
                BrouetteBandeau.Message(MsgInviteFr, MsgInviteEn);
                return false;
            }
            return true;
        }

        static void Attendre() { Mode(true); }
        static void Normal() { Mode(false); }

        static void Mode(bool attendre)
        {
            try
            {
                if (!Pret(attendre ? "Attendre qu'elle soit pleine" : "Vider dès que possible")) return;
                foreach (BrouetteObjet b in _cibles)
                {
                    if (b == null) continue;
                    b.modeInit = true;
                    b.attendrePleine = attendre;
                    Plugin.Log.LogInfo("[Brouette] Brouette " + b.GetInstanceID() + " : " + (attendre ? "mode Attendre pleine" : "mode normal") + ".");
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] ordre de mode : " + e); }
        }

        static void Laisser()
        {
            try
            {
                if (!Pret("Laisser ici")) return;
                foreach (BrouetteObjet b in _cibles) if (b != null) Brouette.OrdreLaisser(b);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] ordre « Laisser ici » : " + e); }
        }

        static void Vider()
        {
            try
            {
                if (!Pret("Vider")) return;
                int msg = 0;
                foreach (BrouetteObjet b in _cibles)
                {
                    if (b == null) continue;
                    int m = Brouette.OrdreVider(b);
                    if (m != 0 && msg == 0) msg = m;
                }
                if (msg == 1) BrouetteBandeau.Message("La brouette est vide.", "The wheelbarrow is empty.");
                else if (msg == 2) BrouetteBandeau.Message("Aucun stockage n'a de place.", "No storage has room.");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Brouette] ordre « Vider » : " + e); }
        }
    }

    // Message court en haut de l'écran (« La brouette est vide. »…), 4 s, en français ou en anglais selon la langue du
    // jeu (Commun/Langue, choisie au dessin). À y = 88 : sous le bandeau de Météo et celui du portail. OnGUI ne dessine
    // rien sans message.
    public class BrouetteBandeau : MonoBehaviour
    {
        static string _fr, _en;
        static float _jusque;
        static GUIStyle _style;
        static int _versionEcran = -1;   // échelle de l'écran du style en cache (Commun.Ecran)
        static readonly GUIContent _contenu = new GUIContent();
        static string _texteMesure;        // texte dont la largeur est en cache (Langue.T rend une chaîne existante)
        static float _largeur = -1f;

        internal static void Message(string fr, string en) { _fr = fr; _en = en; _jusque = Time.realtimeSinceStartup + 4f; }

        // affiché 8 s (avertissement de l'hôte, rare)
        internal static void Long(string fr, string en) { Message(fr, en); _jusque = Time.realtimeSinceStartup + 8f; }

        void Awake() { useGUILayout = false; }

        void OnGUI()
        {
            if (_fr == null || Time.realtimeSinceStartup >= _jusque) return;
            try
            {
                if (_style == null || _versionEcran != CastleStoryRework.Commun.Ecran.Version)
                {
                    // police et taille suivent la hauteur de l'écran (17 px à 1080p)
                    _versionEcran = CastleStoryRework.Commun.Ecran.Version;
                    _style = new GUIStyle(GUI.skin.box) { fontSize = CastleStoryRework.Commun.Ecran.Police(17), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                    _style.normal.textColor = new Color(1f, 0.85f, 0.3f);
                    _largeur = -1f;
                }
                // rangée des réponses aux ordres : sous les annonces de la Météo et de la Garde-robe, sans les recouvrir
                string texte = CastleStoryRework.Commun.Langue.T(_fr, _en);
                if (_largeur < 0f || !ReferenceEquals(texte, _texteMesure))
                {
                    // mesuré une fois par texte, pas à chaque événement OnGUI
                    _texteMesure = texte;
                    _contenu.text = texte;
                    _largeur = CastleStoryRework.Commun.Ecran.Largeur(_style, _contenu, 640f);
                }
                GUI.Box(CastleStoryRework.Commun.Ecran.Bandeau(CastleStoryRework.Commun.Ecran.RangeeOrdres, _largeur, 36f), _contenu, _style);
            }
            catch (Exception e) { _fr = null; Plugin.Log.LogWarning("[Brouette] bandeau de messages : " + e.Message); }
        }

        void OnDisable() { _fr = null; }
    }
}

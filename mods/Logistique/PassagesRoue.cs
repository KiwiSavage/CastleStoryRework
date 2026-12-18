// 0.1.2 (fiche docs/design/pont-levis-herse.md) : roue du clic droit du pont-levis et de la herse.
// Le modèle cloné de la porte lourde reçoit l'étiquette « CsrPassage » (UISelectable.PieMenuTag) : la roue de la porte
// (Verrouiller / Déverrouiller) ne s'ouvre plus, le menu « CsrPassage » ajouté par Superpositions (PieMenu_Menus) la
// remplace, avec un seul bouton dont le libellé suit l'état (Lever / Abaisser le pont, Lever / Baisser la herse).
// Commandes et conditions enregistrées ici dans Brix.Legacy.Instructions (modèle : BrouetteOrdres).
// L'ordre passe par Porte.locked : chez l'hôte le prefix Passages.VerrouPrefix le transmet à PassageCsr.Ordre ; chez
// l'invité le jeu envoie CmdLockDoor (réseau de la porte), qui repasse par ce prefix chez l'hôte.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Brix.Legacy;
using HarmonyLib;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Logistique
{
    internal static class PassagesRoue
    {
        internal const string Tag = "CsrPassage";
        const string CmdPontLever = "Event_CsrPont_Lever", CmdPontAbaisser = "Event_CsrPont_Abaisser",
                     CmdHerseLever = "Event_CsrHerse_Lever", CmdHerseBaisser = "Event_CsrHerse_Baisser";
        const string CondPont = "Condition_CsrEstPont", CondFerme = "Condition_CsrPassage_Ferme";
        const string Etape = "Pont-levis et herse : roue (lever, abaisser)";
        static readonly object Vrai = true, Faux = false;

        static bool _init, _echec, _fait, _patchOk;
        static float _prochain;
        static FieldInfo _fCmds, _fConds, _objet, _sujets, _tagF;
        static Type _selT;
        static readonly List<PassageCsr> _cibles = new List<PassageCsr>(4);

        internal static void Init(Harmony h)
        {
            try
            {
                MethodInfo m = AccessTools.Method(AccessTools.TypeByName("Brix.UI.GameSelector.UISelectable"), "CheckTag", new[] { typeof(string) });
                if (m == null) { Plugin.Log.LogWarning("[Passages] roue : UISelectable.CheckTag introuvable, enregistrement par le Tick seulement."); return; }
                h.Patch(m, postfix: new HarmonyMethod(typeof(PassagesRoue).GetMethod("CheckTagPostfix")));
                Plugin.Log.LogInfo("Patch OK : UISelectable.CheckTag (roue du pont-levis et de la herse enregistrée avant l'ouverture)");
            }
            catch (Exception e) { Plugin.Log.LogError("[Passages] roue : patch UISelectable.CheckTag échoué : " + e.Message); }
        }

        // appelé à l'ouverture de la roue seulement (rare)
        public static void CheckTagPostfix(string __0, bool __result)
        {
            if (_fait || _echec || !__result || __0 != Tag) return;
            try
            {
                if (Superpositions.Sauter(Etape)) { _echec = true; return; }
                Enregistrer();
            }
            catch { }
        }

        // appelée chaque image par Passages.Tick ; travail réel toutes les 2 s, puis 10 s une fois enregistré
        internal static void Tick()
        {
            float now = Time.realtimeSinceStartup;
            if (_echec || now < _prochain) return;
            _prochain = now + (_fait ? 10f : 2f);
            if (Superpositions.Sauter(Etape)) { _echec = true; return; }
            Enregistrer();
        }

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
                        Plugin.Log.LogError("[Passages] roue : Instructions.commendes / conditions / objet introuvable, pas d'ordres dans la roue.");
                        return;
                    }
                }
                IDictionary cmds = _fCmds.GetValue(null) as IDictionary;
                IDictionary conds = _fConds.GetValue(null) as IDictionary;
                if (cmds == null || conds == null || !cmds.Contains("Event_Stockpile_Exclude_OrangeCrystal")) return;
                _fait = true;
                if (cmds.Contains(CmdHerseBaisser) && conds.Contains(CondFerme)) return;
                cmds[CmdPontLever] = new Action(PontLever);
                cmds[CmdPontAbaisser] = new Action(PontAbaisser);
                cmds[CmdHerseLever] = new Action(HerseLever);
                cmds[CmdHerseBaisser] = new Action(HerseBaisser);
                conds[CondPont] = new Func<object>(EstPont);
                conds[CondFerme] = new Func<object>(Ferme);
                if (!_patchOk)
                {
                    _patchOk = true;
                    Plugin.Log.LogInfo("Patch OK : Pont-levis et herse, ordres de roue (lever, abaisser)");
                }
                else Plugin.Log.LogInfo("[Passages] roue : commandes de nouveau enregistrées (dictionnaires refaits par le jeu).");
            }
            catch (Exception e) { _echec = true; Plugin.Log.LogError("[Passages] roue : enregistrement échoué : " + e); }
        }

        // ---------------------------------------------------------------- étiquette du modèle
        internal static void Etiqueter(GameObject go)
        {
            try
            {
                if (_selT == null) { _selT = AccessTools.TypeByName("Brix.UI.GameSelector.UISelectable"); _tagF = _selT == null ? null : AccessTools.Field(_selT, "PieMenuTag"); }
                if (_selT == null || _tagF == null) { Plugin.Log.LogWarning("[Passages] roue : UISelectable introuvable, la roue de la porte reste."); return; }
                var sb = new System.Text.StringBuilder();
                foreach (Component us in go.GetComponentsInChildren(_selT, true))
                {
                    sb.Append(us.name).Append(" « ").Append(_tagF.GetValue(us) as string).Append(" » ");
                    _tagF.SetValue(us, Tag);
                }
                Plugin.Log.LogInfo("[Passages] " + go.name + " : étiquette de roue " + Tag + " (avant : " + (sb.Length == 0 ? "aucun UISelectable" : sb.ToString()) + ").");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Passages] roue : étiquette : " + e.Message); }
        }

        // ---------------------------------------------------------------- conditions
        static object EstPont()
        {
            try { return Cibles() > 0 && _cibles[0].EstPont ? Vrai : Faux; }
            catch { return Faux; }
        }

        static object Ferme()
        {
            try { return Cibles() > 0 && _cibles[0].VeutFerme ? Vrai : Faux; }
            catch { return Faux; }
        }

        // passage visé (Instructions.objet), plus ceux de la sélection du même genre si le visé en fait partie
        static int Cibles()
        {
            _cibles.Clear();
            GameObject o = _objet == null ? null : Objet(_objet.GetValue(null));
            PassageCsr p = o == null ? null : o.GetComponentInParent<PassageCsr>();
            if (p == null) return 0;
            _cibles.Add(p);
            IEnumerable subs = _sujets == null ? null : _sujets.GetValue(null) as IEnumerable;
            if (subs == null) return 1;
            bool visee = false;
            foreach (object x in subs)
            {
                GameObject g = Objet(x);
                PassageCsr s = g == null ? null : g.GetComponentInParent<PassageCsr>();
                if (s == null) continue;
                if (s == p) visee = true;
                else if (s.EstPont == p.EstPont && !_cibles.Contains(s)) _cibles.Add(s);
            }
            if (!visee && _cibles.Count > 1) { _cibles.Clear(); _cibles.Add(p); }
            return _cibles.Count;
        }

        static GameObject Objet(object x)
        {
            GameObject g = x as GameObject;
            if (g == null && x is Component) g = ((Component)x).gameObject;
            return g;
        }

        // ---------------------------------------------------------------- commandes
        static void PontLever() { Ordre(true, true, "Lever le pont"); }
        static void PontAbaisser() { Ordre(true, false, "Abaisser le pont"); }
        static void HerseLever() { Ordre(false, false, "Lever la herse"); }
        static void HerseBaisser() { Ordre(false, true, "Baisser la herse"); }

        // fermer = pont relevé / herse baissée ; passe par Porte.locked (voir en-tête)
        static void Ordre(bool pont, bool fermer, string nom)
        {
            try
            {
                if (!Passages.Actif)
                {
                    BrouetteBandeau.Message("Pont-levis et herse désactivés (réglage F1).", "Drawbridge and portcullis are disabled (F1 setting).");
                    return;
                }
                if (Cibles() == 0) { Plugin.Log.LogInfo("[Passages] ordre « " + nom + " » : aucun passage visé."); return; }
                int n = 0;
                foreach (PassageCsr p in _cibles)
                {
                    if (p == null || p.EstPont != pont) continue;
                    Porte porte = p.porte != null ? p.porte : p.GetComponent<Porte>();
                    if (porte == null) continue;
                    porte.locked = fermer;
                    n++;
                }
                Plugin.Log.LogInfo("[Passages] ordre « " + nom + " » : " + n + " passage(s).");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Passages] ordre « " + nom + " » : " + e); }
        }
    }
}

// CastleStoryRework.Magique — roue du clic droit maintenu sur la fournaise magique (0.1.1).
//
// Cause : la roue vient du Livre (Info/Livre/PieMenu_Menus.txt, MENU Game) : « Else: Furnace » interroge
// CheckTag("Furnace") sur l'objet sélectionné ou survolé. La fournaise magique est une copie de la fournaise : son
// UISelectable.PieMenuTag et son Furnace.PieMenuTag valent « Furnace », d'où la roue de la fournaise (fer, verre).
//
// Correctif : les superpositions du plugin ajoutent, AVANT chaque « Else: Furnace » de MENU Game, une branche
// « Else: CsrAutelMagique » qui ouvre MENU CsrAutelMagique (cristal purifié + Arrêter). Le tag « CsrAutelMagique »
// n'est vrai QUE pour la fournaise magique (postfix ci-dessous) ; « Furnace » reste vrai pour elle, donc les roues des
// ouvriers, chevaliers et archers qui visent une fournaise (affecter un ouvrier, attaquer) ne changent pas.
// Le tag ne contient pas « Furnace » : UISelectable.CheckTag teste PieMenuTag.Contains(tag).
// Le bouton « Event_Crafting_CsrProduireCristal » est ajouté au dictionnaire Instructions.commendes du jeu
// (lu au moment du clic par Instructions.Execute) et appelle Instructions.ProduceRecipe(recette du cristal purifié),
// comme les boutons fer et verre.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Magique
{
    public static class FournaiseRoue
    {
        public const string Tag = "CsrAutelMagique";
        const string Commande = "Event_Crafting_CsrProduireCristal";

        static readonly Dictionary<int, bool> _magique = new Dictionary<int, bool>();
        static IDictionary _commandes;
        static MethodInfo _produire;
        static float _prochain;
        static bool _journalRoue, _journalCommande, _echec;

        internal static void Init(Harmony h)
        {
            try
            {
                MethodInfo m = AccessTools.Method(AccessTools.TypeByName("Brix.UI.GameSelector.UISelectable"), "CheckTag");
                h.Patch(m, postfix: new HarmonyMethod(typeof(FournaiseRoue).GetMethod("CheckTagPostfix")));
                Plugin.Log.LogInfo("Patch OK : UISelectable.CheckTag (roue de la fournaise magique)");
            }
            catch (Exception e) { Plugin.Log.LogError("[Fournaise magique] roue : patch UISelectable.CheckTag échoué : " + e.Message); }
            try
            {
                // test « Else: X » sur l'objet survolé : prédicat cs => cs.PieMenuTag == tag (méthode anonyme statique).
                // Correctif 0.1.1 : la classe Menu du Livre n'a pas d'espace de noms et n'est pas dans l'assemblage
                // d'UISelectable, Assembly.GetType("Menu") rendait null (« type is null » puis « Null method »).
                // Recherche par nom dans tous les assemblages, comme la brouette de Logistique. Patch facultatif : la roue
                // passe aussi par Oracle.TrouverTag → UISelectable.CheckTag (patché ci-dessus).
                Type menu = TypeMenu();
                MethodInfo m = menu == null ? null : AccessTools.Method(menu, "<TestHover>m__0");
                if (m == null)
                    Plugin.Log.LogInfo("[Fournaise magique] roue : prédicat Menu.TestHover introuvable (" + (menu == null ? "classe Menu absente" : "méthode absente") +
                                       "), la roue passe par UISelectable.CheckTag seul.");
                else
                {
                    h.Patch(m, postfix: new HarmonyMethod(typeof(FournaiseRoue).GetMethod("SurvolPostfix")));
                    Plugin.Log.LogInfo("Patch OK : Menu.TestHover (roue de la fournaise magique, survol)");
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Fournaise magique] roue : patch Menu.TestHover échoué (facultatif, la roue passe par UISelectable.CheckTag) : " + e.Message); }
            try
            {
                Type ins = AccessTools.TypeByName("Brix.Legacy.Instructions");
                h.Patch(AccessTools.Method(ins, "Batire_Crafting"), postfix: new HarmonyMethod(typeof(FournaiseRoue).GetMethod("BatirePostfix")));
                Plugin.Log.LogInfo("Patch OK : Instructions.Batire_Crafting (bouton cristal purifié)");
            }
            catch (Exception e) { Plugin.Log.LogError("[Fournaise magique] roue : patch Instructions.Batire_Crafting échoué : " + e.Message); }
        }

        // classe Menu du Livre (PieMenu) : sans espace de noms, reconnue à sa méthode TestHover
        static Type _menu;
        internal static Type TypeMenu()
        {
            if (_menu != null) return _menu;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types; }
                catch { continue; }
                if (types == null) continue;
                foreach (Type t in types)
                    if (t != null && t.Name == "Menu" &&
                        t.GetMethod("TestHover", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) != null)
                        return _menu = t;
            }
            return null;
        }

        // Repli : le dictionnaire des commandes peut être rempli avant le patch ou vidé par le jeu.
        internal static void Tick()
        {
            if (_echec || Time.realtimeSinceStartup < _prochain) return;
            _prochain = Time.realtimeSinceStartup + 2f;
            Ajouter();
        }

        public static void BatirePostfix() { Ajouter(); }

        public static void CheckTagPostfix(object __instance, string __0, ref bool __result)
        {
            if (__result || __0 != Tag) return;
            Component c = __instance as Component;
            if (c != null && EstMagique(c.gameObject)) { __result = true; JournalRoue(); }
        }

        public static void SurvolPostfix(object __0, string __1, ref bool __result)
        {
            if (__result || __1 != Tag) return;
            Component c = __0 as Component;
            if (c != null && EstMagique(c.gameObject)) { __result = true; JournalRoue(); }
        }

        static bool EstMagique(GameObject go)
        {
            if (go == null) return false;
            int id = go.GetInstanceID();
            bool r;
            if (_magique.TryGetValue(id, out r)) return r;
            if (_magique.Count > 4096) _magique.Clear();
            r = FournaiseMagique.IsMagic(go);
            _magique[id] = r;
            return r;
        }

        static void JournalRoue()
        {
            if (_journalRoue) return;
            _journalRoue = true;
            Plugin.Log.LogInfo("[Fournaise magique] roue : menu « " + Tag + " » (cristal purifié, Arrêter) à la place des recettes fer et verre"
                               + (_commandes != null && _commandes.Contains(Commande) ? "" : " ; ATTENTION : bouton cristal purifié pas encore enregistré"));
        }

        static void Ajouter()
        {
            try
            {
                if (_commandes == null)
                {
                    Type ins = AccessTools.TypeByName("Brix.Legacy.Instructions");
                    if (ins == null) { _echec = true; Plugin.Log.LogWarning("[Fournaise magique] roue : classe Instructions introuvable"); return; }
                    _commandes = AccessTools.Field(ins, "commendes").GetValue(null) as IDictionary;
                    _produire = AccessTools.Method(ins, "ProduceRecipe");
                    if (_commandes == null || _produire == null)
                    { _echec = true; Plugin.Log.LogWarning("[Fournaise magique] roue : Instructions.commendes ou ProduceRecipe introuvable"); return; }
                }
                if (_commandes.Contains(Commande)) return;
                _commandes[Commande] = new Action(Produire);
                if (!_journalCommande)
                {
                    _journalCommande = true;
                    Plugin.Log.LogInfo("[Fournaise magique] roue : bouton « " + Commande + " » enregistré (" + _commandes.Count + " commandes)");
                }
            }
            catch (Exception e) { _echec = true; Plugin.Log.LogError("[Fournaise magique] roue : enregistrement du bouton échoué : " + e); }
        }

        static void Produire()
        {
            object recette = FournaiseMagique.Recette;
            if (recette == null) { Plugin.Log.LogWarning("[Fournaise magique] roue : recette du cristal purifié absente, ordre ignoré"); return; }
            try
            {
                _produire.Invoke(null, new object[] { recette });
                Plugin.Log.LogInfo("[Fournaise magique] roue : ordre « produire du cristal purifié » envoyé");
            }
            catch (Exception e) { Plugin.Log.LogError("[Fournaise magique] roue : ordre échoué : " + (e.InnerException ?? e).Message); }
        }
    }
}

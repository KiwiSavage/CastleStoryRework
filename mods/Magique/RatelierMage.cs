// Râtelier mélangé (retour joueur du 18/12) : « j'ai mélangé les items sur les râteliers avec outils et armes et il est
// impossible d'équiper les outils car il y a le chapeau du mage bâtisseur qui n'est pas récupérable » ; précisions : le
// râtelier contenait un kit de mage de base, un Bricktron sans équipement devait redevenir mage, « le chapeau ne peut
// pas être récupéré en cliquant dessus ».
//
// Cause : les pièces du mage sont des clones du kit d'artificier et en gardent les adjectifs. ToolRack.GetKit prend la
// première arme, le premier accessoire et le premier chapeau du râtelier sans vérifier qu'ils vont ensemble, et
// HasFullKit ne compte que les adjectifs : sur un râtelier mélangé (pièces de mage, kit d'artificier, pièces déplacées
// par le regroupement des râteliers de l'IA), le Bricktron peut recevoir un kit dépareillé, et la pièce restante n'est
// plus proposée ni comme kit ni à la prise (le jeu ne propose à un ouvrier que GoPickUpFrom, qui ne prend pas d'outil).
//
// Correctif, seulement sur un râtelier qui contient au moins une pièce de mage :
// - GetKit : le kit de mage complet (baguette, cape et chapeau marqués) s'il est là ; sinon le kit calculé comme le
//   jeu sur les autres objets (pièces de mage et trousses de Logistique exclues) ;
// - HasFullKit : recalculé de la même façon (kit de mage complet, ou classe complète sans les pièces de mage) ;
// - clic droit d'un ouvrier les mains vides, quand le jeu ne lui propose que de vider le râtelier : il prend une pièce
//   de mage (GoPickUpOne), qu'il peut ensuite poser sur un autre râtelier ;
// - le regroupement des râteliers de l'IA ne touche plus aux râteliers qui contiennent une pièce de mage
//   (Rateliers.ObjetsFixes).
using System;
using System.Collections.Generic;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Game.Semantique;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Magique
{
    public static class RatelierMage
    {
        static List<Ressource> _armes, _accessoires, _chapeaux;
        static List<List<Ressource>> _classes;
        static Dictionary<CategorieOutil, List<Ressource>> _exclusivite;
        static bool _listesLues;
        static readonly GameObject[] _mage = new GameObject[3];
        static readonly List<GameObject> _autres = new List<GameObject>();
        static readonly HashSet<int> _signales = new HashSet<int>();
        static bool _averti;

        internal static void Init(Harmony h)
        {
            Patch(h, "GetKit", "KitPrefix", "KitPostfix", "râtelier mélangé : kit de mage complet ou kit sans pièce de mage");
            Patch(h, "HasFullKit", null, "KitCompletPostfix", "râtelier mélangé : kit complet sans pièce de mage isolée");
            Patch(h, "GetContextualActionFor", null, "PrendrePiecePostfix", "râtelier mélangé : un ouvrier reprend une pièce de mage");
            // relecture : chaque inscription dans son try (une IA compilée sans ces listes ne coupe pas le reste du mage)
            try
            {
                CastleStoryRework.AI.Rateliers.ObjetsFixes.Add(EstPieceDeMage);
                Plugin.Log.LogInfo("Patch OK : mage bâtisseur (râtelier mélangé : pièces de mage laissées en place par le regroupement des râteliers)");
            }
            catch (Exception e) { Plugin.Log.LogError("Mage bâtisseur : Rateliers.ObjetsFixes (IA 0.41.2) : " + e.Message); }
            try
            {
                CastleStoryRework.AI.Rateliers.HorsKit.Add(EstPieceDeMage);
                Plugin.Log.LogInfo("Patch OK : mage bâtisseur (râtelier mélangé : pièces de mage hors du kit ordinaire, trousse de Logistique comprise)");
            }
            catch (Exception e) { Plugin.Log.LogError("Mage bâtisseur : Rateliers.HorsKit (IA 0.41.2) : " + e.Message); }
        }

        static bool EstPieceDeMage(GameObject go) { return go != null && go.GetComponent<CsrMarqueMage>() != null; }

        // après les postfix de Logistique (priorité normale), avant le journal du kit de MageBatisseur (Low)
        static void Patch(Harmony h, string methode, string prefix, string postfix, string libelle)
        {
            try
            {
                var m = AccessTools.Method(typeof(ToolRack), methode);
                if (m == null) throw new Exception("ToolRack." + methode + " introuvable");
                HarmonyMethod pre = prefix != null ? new HarmonyMethod(typeof(RatelierMage).GetMethod(prefix)) : null;
                HarmonyMethod post = postfix != null ? new HarmonyMethod(typeof(RatelierMage).GetMethod(postfix)) : null;
                if (post != null) post.priority = Priority.LowerThanNormal;
                h.Patch(m, prefix: pre, postfix: post);
                Plugin.Log.LogInfo("Patch OK : mage bâtisseur (" + libelle + ")");
            }
            catch (Exception e) { Plugin.Log.LogError("Mage bâtisseur : patch « " + libelle + " » échoué : " + e.Message); }
        }

        static bool LireListes()
        {
            if (_listesLues) return _armes != null;
            _listesLues = true;
            try
            {
                _armes = AccessTools.Field(typeof(ToolRack), "Weapons").GetValue(null) as List<Ressource>;
                _accessoires = AccessTools.Field(typeof(ToolRack), "Props").GetValue(null) as List<Ressource>;
                _chapeaux = AccessTools.Field(typeof(ToolRack), "Hats").GetValue(null) as List<Ressource>;
                _classes = AccessTools.Field(typeof(ToolRack), "AllClasses").GetValue(null) as List<List<Ressource>>;
                _exclusivite = AccessTools.Field(typeof(ToolRack), "Exclusivity").GetValue(null) as Dictionary<CategorieOutil, List<Ressource>>;
            }
            catch { _armes = null; }
            if (_armes == null || _accessoires == null || _chapeaux == null || _classes == null || _exclusivite == null)
            {
                Plugin.Log.LogError("[Mage] râtelier : listes de ToolRack illisibles, un râtelier mélangé garde le calcul du jeu.");
                _armes = null;
                return false;
            }
            return true;
        }

        static int PieceDe(GameObject go)
        {
            if (go == null || go.GetComponent<CsrMarqueMage>() == null) return -1;
            CsrApparenceMage a = go.GetComponent<CsrApparenceMage>();
            int p = a != null ? a.Piece : go.GetComponent<CsrBaguetteMage>() != null ? 0 : -1;
            return p >= 0 && p <= 2 ? p : -1;
        }

        // range le contenu du râtelier : pièces de mage (une par emplacement) et autres objets hors trousses.
        // false si le râtelier ne contient aucune pièce de mage (calcul du jeu gardé).
        static bool Trier(ToolRack r)
        {
            _mage[0] = _mage[1] = _mage[2] = null;
            _autres.Clear();
            if (r == null || r.recepteur == null || CsrMarqueMage.Vivantes.Count == 0) return false;
            bool mage = false;
            var s = r.recepteur.StoredGameObjectsSlinq;
            while (s.current.isSome)
            {
                GameObject g = s.current.value;
                s.Skip();
                if (g == null) continue;
                if (g.GetComponent<CsrMarqueMage>() != null)
                {
                    mage = true;
                    int p = PieceDe(g);
                    if (p >= 0 && _mage[p] == null) _mage[p] = g;
                    continue;
                }
                _autres.Add(g);
            }
            if (!mage) { _autres.Clear(); return false; }
            // trousse de Logistique : jamais dans un kit (recherche par nom de type, seulement sur un râtelier qui a une pièce de mage)
            for (int i = _autres.Count - 1; i >= 0; i--)
                if (_autres[i].GetComponent("CsrMarqueTrousse") != null) _autres.RemoveAt(i);
            return true;
        }

        static bool KitDeMage { get { return _mage[0] != null && _mage[1] != null && _mage[2] != null; } }

        static bool EstDe(List<Ressource> liste, GameObject go)
        {
            for (int i = 0; i < liste.Count; i++) if (Apparence.Is(go, liste[i])) return true;
            return false;
        }

        static CategorieOutil Categorie(GameObject go)
        {
            foreach (KeyValuePair<CategorieOutil, List<Ressource>> kv in _exclusivite)
                if (kv.Key != null && Apparence.Is(go, kv.Key)) return kv.Key;
            return null;
        }

        public static void KitPrefix(List<GameObject> __0, out int __state) { __state = __0 != null ? __0.Count : 0; }

        public static void KitPostfix(ToolRack __instance, List<GameObject> __0, ref bool __result, int __state)
        {
            if (__0 == null || CsrMarqueMage.Vivantes.Count == 0) return;
            try
            {
                if (!Trier(__instance) || !LireListes()) return;
                int depart = __state < 0 || __state > __0.Count ? __0.Count : __state;
                // Logistique a remplacé le kit par la trousse seule (ouvrier sans trousse) : on n'y touche pas
                for (int i = depart; i < __0.Count; i++)
                    if (__0[i] != null && __0[i].GetComponent("CsrMarqueTrousse") != null) return;
                __0.RemoveRange(depart, __0.Count - depart);
                if (KitDeMage)
                {
                    __0.Add(_mage[0]); __0.Add(_mage[1]); __0.Add(_mage[2]);
                    __result = true;
                    return;
                }
                bool arme = false, acc = false, chap = false;
                CategorieOutil cat = null;
                for (int i = 0; i < _autres.Count; i++)
                {
                    GameObject go = _autres[i];
                    bool pris = false;
                    if (!arme && EstDe(_armes, go)) arme = pris = true;
                    else if (!acc && EstDe(_accessoires, go)) acc = pris = true;
                    else if (!chap && EstDe(_chapeaux, go)) chap = pris = true;
                    if (!pris) continue;
                    __0.Add(go);
                    if (cat == null) cat = Categorie(go);
                }
                List<Ressource> kit;
                __result = cat != null && _exclusivite.TryGetValue(cat, out kit) && __0.Count - depart == kit.Count;
                if (_signales.Add(__instance.GetInstanceID()))
                    Plugin.Log.LogInfo("[Mage] râtelier « " + __instance.name + " » mélangé : pièce(s) de mage isolée(s) (" + Pieces() +
                                       ") laissée(s) hors du kit ; kit des autres objets " + (__result ? "complet" : "incomplet") +
                                       ". Un ouvrier les mains vides peut reprendre une pièce de mage par un clic droit.");
            }
            catch (Exception e) { Avertir("kit", e); }
            finally { _autres.Clear(); }
        }

        public static void KitCompletPostfix(ToolRack __instance, ref bool __result)
        {
            if (CsrMarqueMage.Vivantes.Count == 0) return;
            try
            {
                if (!Trier(__instance) || !LireListes()) return;
                if (KitDeMage) { __result = true; return; }
                bool complet = false;
                for (int c = 0; c < _classes.Count && !complet; c++)
                {
                    List<Ressource> cls = _classes[c];
                    bool tout = cls.Count > 0;
                    for (int i = 0; i < cls.Count && tout; i++)
                    {
                        bool trouve = false;
                        for (int j = 0; j < _autres.Count && !trouve; j++) if (Apparence.Is(_autres[j], cls[i])) trouve = true;
                        if (!trouve) tout = false;
                    }
                    if (tout) complet = true;
                }
                __result = complet;
            }
            catch (Exception e) { Avertir("kit complet", e); }
            finally { _autres.Clear(); }
        }

        // le jeu ne propose à un ouvrier sans kit à prendre que de vider le râtelier (GoPickUpFrom), qui ne prend pas
        // d'outil : un ouvrier les mains vides reprend la première pièce de mage, à poser ensuite où le joueur veut
        public static void PrendrePiecePostfix(ToolRack __instance, Labor __0, ref OrderPackage<Labor> __result)
        {
            if (__result == null || !ReferenceEquals(__result.Instruction, Order.Transfer.GoPickUpFrom)) return;   // survol : test le moins cher d'abord
            if (__0 == null || __instance == null || CsrMarqueMage.Vivantes.Count == 0) return;
            try
            {
                if (__0.Profession == null || MageBatisseur.EstPorteur(__0.Profession.toolbag)) return;
                if (__0.recepteur == null || !__0.recepteur.IsEmpty()) return;
                if (__0.faction == null || !__0.faction.IsSame(__instance.gameObject)) return;
                if (!Trier(__instance)) return;
                GameObject piece = _mage[2] ?? _mage[1] ?? _mage[0];
                _autres.Clear();
                if (piece == null) return;
                __result = Order.Package.OfGameObject<Labor>(Order.Transfer.GoPickUpOne, piece, Labor.DecisionSource.User);
            }
            catch (Exception e) { Avertir("reprise d'une pièce", e); }
        }

        static string Pieces()
        {
            var sb = new System.Text.StringBuilder();
            string[] noms = { "baguette", "cape", "chapeau" };
            for (int i = 0; i < 3; i++)
                if (_mage[i] != null) { if (sb.Length > 0) sb.Append(", "); sb.Append(noms[i]); }
            return sb.Length > 0 ? sb.ToString() : "?";
        }

        static void Avertir(string quoi, Exception e)
        {
            if (_averti) return;
            _averti = true;
            Plugin.Log.LogWarning("[Mage] râtelier mélangé (" + quoi + ") : " + e.Message + " (calcul du jeu gardé ; avertissement unique).");
        }
    }
}

// Rangement des armes : remplir un râtelier avant d'en commencer un autre.
//
// 1. Défaut du jeu d'origine : KitCount.Fullness = 1 - (4 - kitsComplets) / 4 est calculé en nombres entiers, donc
//    vaut 0 (aucun kit complet) ou 1 (au moins un). Le bonus de rangement (+15 si le râtelier manque de cet objet,
//    +20 × remplissage) traite alors un râtelier vide (« il lui manque tout ») comme un râtelier à moitié plein :
//    chaque arme part au râtelier le plus proche → éparpillement. Remplacé par (armes + accessoires + chapeaux) / 12.
//    Le même calcul sert à reprendre une arme : le jeu préfère alors le râtelier le moins rempli (1 - remplissage),
//    ce qui vide les râteliers presque vides en premier.
// 2. Kits complets (un soldat qui range tout son équipement) : Knowledge.ClosestToolRackWithSpace prend le râtelier
//    le plus proche, sans bonus. On choisit parmi les mêmes râteliers (accessibles, avec de la place pour le kit)
//    celui qui minimise distance - BonusRatelierRempli × remplissage.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Brix.Game;
using Brix.Game.AI;
using Brix.Game.AI.KnowledgeSpace;
using Brix.Game.Components;
using Brix.Game.Semantique;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Rangement
    {
        static FieldInfo _storageObjects;
        static MethodInfo _fromDescription, _matches, _reachable, _canStore, _bestToolDistance;
        static Type _setType;
        static int _kitChoices, _kitChanged;
        static float _nextReport;

        internal static bool Init()
        {
            _fromDescription = AccessTools.Method(typeof(ToolRack.KitCount), "FromDescription");
            _storageObjects = AccessTools.Field(typeof(Knowledge), "storageObjects");
            _matches = AccessTools.Method(typeof(Knowledge), "Matches");
            _reachable = AccessTools.Method(typeof(Knowledge), "ReacheableObjectsFromWithKey");
            _canStore = AccessTools.Method(typeof(Brix.Game.AI.Nodes.ToolNode), "CanStoreToolOnRack");
            _bestToolDistance = AccessTools.Method(typeof(KnowledgeUtility), "BestToolDistance");
            if (_reachable != null) _setType = _reachable.GetParameters()[2].ParameterType;
            return _fromDescription != null;
        }

        static float FullnessOf(ToolRack.KitCount kit)
        {
            return Mathf.Clamp01((kit.Weapon + kit.Prop + kit.Hat) / 12f);
        }

        // Prefix sur KitCount.Fullness (structure : l'instance arrive par référence, on ne fait que la lire).
        public static bool FullnessPrefix(ref ToolRack.KitCount __instance, ref float __result)
        {
            if (!Plugin.RackFillFix.Value) return true;
            __result = FullnessOf(__instance);
            return false;
        }

        static float RackFullness(GameObject go)
        {
            ToolRack rack = go.GetComponent<ToolRack>();
            if (rack == null || _fromDescription == null) return 0f;
            Recepteur r = rack.recepteur;
            if (r == null) return 0f;
            return FullnessOf(ToolRack.KitCount.FromDescription(r.ContentDescription));
        }

        // Postfix sur Knowledge.ClosestToolRackWithSpace : même liste de râteliers, autre critère.
        public static void ClosestRackPostfix(Knowledge __instance, Labor futureUser, Faction faction, ref IGameComponent __result)
        {
            float bonus = Plugin.RackFillBonus.Value;
            if (__result == null && futureUser != null) { Rateliers.KitHasNoRack(); ExplainNoRack(__instance, futureUser, faction); return; }
            if (bonus <= 0f || __result == null || futureUser == null) return;
            if (_reachable == null || _matches == null || _canStore == null || _bestToolDistance == null || _storageObjects == null) return;
            try
            {
                object set = Activator.CreateInstance(_setType);
                _reachable.Invoke(__instance, new object[] { futureUser, _storageObjects.GetValue(null), set });
                IGameComponent best = __result;
                float bestScore = Score(futureUser, __result, bonus);
                foreach (object o in (IEnumerable)set)
                {
                    IGameComponent gc = o as IGameComponent;
                    if (gc == null || gc.GameObject == null || gc.GameObject.GetComponent<ToolRack>() == null) continue;
                    if (!(bool)_matches.Invoke(__instance, new object[] { gc, faction })) continue;
                    if (!(bool)_canStore.Invoke(null, new object[] { futureUser, gc.GameObject })) continue;
                    float s = Score(futureUser, gc, bonus);
                    if (s < bestScore) { bestScore = s; best = gc; }
                }
                _kitChoices++;
                if (!ReferenceEquals(best, __result)) { _kitChanged++; __result = best; }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Rangement] " + e.Message); }
            Report();
        }

        // Pourquoi aucun râtelier ne convient : une ligne par râtelier (au plus une fois par minute).
        static float _nextExplain;
        static void ExplainNoRack(Knowledge k, Labor labor, Faction faction)
        {
            if (Time.time < _nextExplain || _reachable == null || _setType == null) return;
            _nextExplain = Time.time + 60f;
            try
            {
                object set = Activator.CreateInstance(_setType);
                _reachable.Invoke(k, new object[] { labor, _storageObjects.GetValue(null), set });
                var reach = new HashSet<GameObject>();
                foreach (object o in (IEnumerable)set) { IGameComponent gc = o as IGameComponent; if (gc != null && gc.GameObject != null) reach.Add(gc.GameObject); }
                var sb = new System.Text.StringBuilder();
                int i = 0;
                foreach (ToolRack r in UnityEngine.Object.FindObjectsOfType<ToolRack>())
                {
                    if (r == null) continue;
                    i++;
                    bool accessible = reach.Contains(r.gameObject);
                    bool same = r.faction == labor.faction;
                    bool kit = false, store = false;
                    try { kit = (bool)AccessTools.Method(typeof(ToolRack), "HasRoomForKit").Invoke(r, null); } catch { }
                    try { store = (bool)_canStore.Invoke(null, new object[] { labor, r.gameObject }); } catch { }
                    ToolRack.KitCount c = ToolRack.KitCount.FromDescription(r.recepteur.ContentDescription);
                    sb.AppendFormat("\n   râtelier {0} ({1}/{2}/{3}) : accessible {4}, même camp {5}, place pour un kit {6}, accepte son équipement {7}",
                        i, c.Weapon, c.Prop, c.Hat, accessible ? "oui" : "NON", same ? "oui" : "NON", kit ? "oui" : "NON", store ? "oui" : "NON");
                }
                Plugin.Log.LogInfo("[Râteliers] " + labor.name + " (" + labor.Occupation.CurrentJob + ") ne trouve pas de râtelier (" + RetourTravail.EtatRegions(k, labor) + ") :" + sb);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Râteliers] diagnostic : " + e.Message); }
        }

        static float Score(Labor labor, IGameComponent rack, float bonus)
        {
            float d = (float)_bestToolDistance.Invoke(null, new object[] { labor, rack });
            return d - bonus * RackFullness(rack.GameObject);
        }

        // ---------------------------------------------------------------- Palettes
        // PickupBonuses.Init donne pour le rangement (Weights : Presence, Ratio) : pierre et bûches (10, 30), toutes les
        // autres ressources (planches, fer, blocs de pierre, verre, rouages, tissu, corde…) (10, 0) → aucune préférence
        // pour une palette déjà entamée, d'où l'éparpillement. On remonte Ratio à BonusPaletteRemplie partout.
        public static void PickupBonusesInitPostfix()
        {
            float bonus = Plugin.PalletFillBonus.Value;
            if (bonus <= 0f) return;
            try
            {
                Type pb = AccessTools.TypeByName("Brix.Game.Semantique.PickupBonuses");
                FieldInfo f = pb == null ? null : AccessTools.Field(pb, "storeWeights");
                IDictionary d = f == null ? null : f.GetValue(null) as IDictionary;
                if (d == null) return;
                int changed = 0;
                var keys = new List<object>();
                foreach (object k in d.Keys) keys.Add(k);
                foreach (object k in keys)
                {
                    object w = d[k];
                    FieldInfo ratio = AccessTools.Field(w.GetType(), "Ratio");
                    if (ratio == null) continue;
                    float r = Convert.ToSingle(ratio.GetValue(w));
                    if (r >= bonus) continue;
                    ratio.SetValue(w, bonus);   // w est une copie (structure) : on la remet dans le dictionnaire
                    d[k] = w;
                    changed++;
                }
                Plugin.Log.LogInfo("[Rangement] palettes : bonus de remplissage porté à " + bonus + " pour " + changed + " ressource(s).");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Rangement] palettes : " + e.Message); }
        }

        static void Report()
        {
            float now = Time.time;
            if (now < _nextReport) return;
            _nextReport = now + 60f;
            if (_kitChoices > 0)
                Plugin.Log.LogInfo("[Rangement] dernière minute : " + _kitChoices + " kit(s) rangé(s), dont " + _kitChanged +
                                   " envoyé(s) vers un râtelier plus rempli que le plus proche.");
            _kitChoices = 0; _kitChanged = 0;
        }
    }
}

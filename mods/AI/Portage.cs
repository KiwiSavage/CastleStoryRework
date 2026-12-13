// Portage des blocs de pierre (v0.36.4).
// Le jeu choisit l'objet tenu par le Bricktron (Recepteur.CarryType → Props.GetProp) d'après la ressource « principale »
// du PREMIER objet porté : pierres brutes, fer brut, cristaux… → sac (Accessories.Bag) ; bloc de pierre → HeldBrick.
// Retour du 6/12 : des Bricktrons portaient des blocs de pierre dans un sac. Ici, quand le jeu choisit le sac alors que
// la charge contient un bloc de pierre, on rend le bloc (HeldBrick). Les cas « sac » sont journalisés (premiers objets
// et leur ressource principale) pour comprendre d'où vient le mélange.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.External.Factories;
using Brix.External.Factories.Templates;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Game.Semantique;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Portage
    {
        static Factory.AssetKey _bag, _brick;
        static object _stoneBlock;
        // v0.36.5 (journal du 6/12) : même chose pour les planches, rondins, lingots de fer et de verre (le jeu donnait aussi
        // le sac pour 2 ou 3 planches de construction « Wood_DoublePlank ») : objet tenu selon la ressource et le nombre
        static readonly List<KeyValuePair<object, Factory.AssetKey[]>> _held = new List<KeyValuePair<object, Factory.AssetKey[]>>();
        // 0.41.1 : appel direct de Apparence.PrincipaleOf (plus de MethodInfo.Invoke ni de tableau par objet) et liste réutilisée
        static readonly List<GameObject> _items = new List<GameObject>();
        static int _logs, _fixed;
        static readonly Dictionary<Recepteur, KeyValuePair<float, Factory.AssetKey>> _cache = new Dictionary<Recepteur, KeyValuePair<float, Factory.AssetKey>>();

        internal static void Init(Harmony h)
        {
            Type acc = AccessTools.TypeByName("Brix.External.Factories.Accessories");
            Type adj = AccessTools.TypeByName("Brix.Game.AI.Adjectif");
            _bag = acc == null ? null : AccessTools.Field(acc, "Bag")?.GetValue(null) as Factory.AssetKey;
            _brick = acc == null ? null : AccessTools.Field(acc, "HeldBrick")?.GetValue(null) as Factory.AssetKey;
            _stoneBlock = adj == null ? null : AccessTools.Field(adj, "stoneBlock")?.GetValue(null);
            Func<string, Factory.AssetKey> A = n => acc == null ? null : AccessTools.Field(acc, n)?.GetValue(null) as Factory.AssetKey;
            Func<string, object> J = n => adj == null ? null : AccessTools.Field(adj, n)?.GetValue(null);
            _held.Add(new KeyValuePair<object, Factory.AssetKey[]>(J("stoneBlock"), new[] { A("HeldBrick") }));
            _held.Add(new KeyValuePair<object, Factory.AssetKey[]>(J("woodBlock"), new[] { A("HeldLog") }));
            _held.Add(new KeyValuePair<object, Factory.AssetKey[]>(J("plankBlock"), new[] { A("HeldPlank"), A("HeldPlank2"), A("HeldPlank3") }));
            _held.Add(new KeyValuePair<object, Factory.AssetKey[]>(J("iron"), new[] { A("HeldIron1"), A("HeldIron2"), A("HeldIron3") }));
            _held.Add(new KeyValuePair<object, Factory.AssetKey[]>(J("glass"), new[] { A("HeldGlass1"), A("HeldGlass2"), A("HeldGlass3") }));
            _held.RemoveAll(kv => kv.Key == null || Array.Exists(kv.Value, k => k == null));
            MethodInfo carry = AccessTools.Method(typeof(Recepteur), "CarryType");
            if (_bag == null || _brick == null || _stoneBlock == null || carry == null) { Plugin.Log.LogWarning("[Portage] types introuvables, correctif désactivé."); return; }
            h.Patch(carry, postfix: new HarmonyMethod(typeof(Portage).GetMethod("CarryTypePostfix")));
            Plugin.Log.LogInfo("Patch OK : blocs de pierre portés en main (pas dans un sac)");
        }

        // 0.41.0 : points d'extension pour les autres plugins (Logistique : brouette, Magique : cristal purifié)
        /// <summary>Conditions « rien dans les mains » : si l'une renvoie vrai, le porteur n'affiche aucun objet tenu.</summary>
        public static readonly List<Func<Recepteur, bool>> MainsVides = new List<Func<Recepteur, bool>>();

        /// <summary>Ajoute un objet tenu (1, 2, 3 unités…) pour une ressource principale (adjectif du jeu).</summary>
        public static void AjouterObjetTenu(object adjectif, Factory.AssetKey[] cles)
        {
            if (adjectif == null || cles == null || cles.Length == 0 || Array.Exists(cles, k => k == null)) return;
            _held.Add(new KeyValuePair<object, Factory.AssetKey[]>(adjectif, cles));
            _cache.Clear();
        }

        // texte de la charge, construit seulement quand il est journalisé (les 14 premiers cas)
        static string Charge()
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < _items.Count && sb.Length < 300; i++)
            {
                object p = null;
                try { p = Apparence.PrincipaleOf(_items[i]); } catch { }
                sb.Append(_items[i].name).Append(" (").Append(p).Append(") ");
            }
            return sb.ToString();
        }

        public static void CarryTypePostfix(Recepteur __instance, ref Factory.AssetKey __result)
        {
            // v0.38.2 : celui qui pousse une brouette n'a rien sur lui (plugin Logistique : charge montrée dans la caisse)
            if (__result != null && __instance != null)
                for (int i = 0; i < MainsVides.Count; i++)
                {
                    bool vide = false;
                    try { vide = MainsVides[i](__instance); } catch { }
                    if (vide) { __result = null; return; }
                }
            if (__result == null || !__result.Equals(_bag) || __instance == null) return;
            // appelé à chaque image pour chaque porteur : résultat gardé 0,5 s
            KeyValuePair<float, Factory.AssetKey> c;
            if (_cache.TryGetValue(__instance, out c) && Time.realtimeSinceStartup < c.Key) { if (c.Value != null) __result = c.Value; return; }
            Factory.AssetKey before = __result;
            try
            {
                _items.Clear();
                foreach (var d in __instance.StoredItems)
                {
                    GameObject g = d == null ? null : d.GameObject;
                    if (g != null) _items.Add(g);
                }
                Factory.AssetKey[] best = null; int count = 0;
                for (int i = 0; i < _items.Count; i++)
                {
                    object p = Apparence.PrincipaleOf(_items[i]);
                    if (p == null) continue;
                    for (int j = 0; j < _held.Count; j++)
                    {
                        var kv = _held[j];
                        if (ReferenceEquals(p, kv.Key) || p.Equals(kv.Key) || p.ToString() == kv.Key.ToString())
                        { if (best == null) best = kv.Value; if (best == kv.Value) count++; break; }
                    }
                }
                if (best != null)
                {
                    __result = best[Mathf.Clamp(count, 1, best.Length) - 1];
                    if (_fixed < 8) { _fixed++; Plugin.Log.LogInfo("[Portage] " + __instance.name + " : sac remplacé par " + __result.Name + " (charge : " + Charge() + ")."); }
                }
                else if (_logs < 6) { _logs++; Plugin.Log.LogInfo("[Portage] " + __instance.name + " porte un sac : " + Charge()); }
            }
            catch (Exception e) { if (_logs < 6) { _logs++; Plugin.Log.LogWarning("[Portage] " + e); } }
            _items.Clear();
            if (_cache.Count > 500) _cache.Clear();
            _cache[__instance] = new KeyValuePair<float, Factory.AssetKey>(Time.realtimeSinceStartup + 0.5f, __result.Equals(before) ? null : __result);
        }
    }
}

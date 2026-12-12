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
        static MethodInfo _principaleOf;
        static int _logs, _fixed;
        static readonly Dictionary<Recepteur, KeyValuePair<float, Factory.AssetKey>> _cache = new Dictionary<Recepteur, KeyValuePair<float, Factory.AssetKey>>();

        internal static void Init(Harmony h)
        {
            Type acc = AccessTools.TypeByName("Brix.External.Factories.Accessories");
            Type adj = AccessTools.TypeByName("Brix.Game.AI.Adjectif");
            _bag = acc == null ? null : AccessTools.Field(acc, "Bag")?.GetValue(null) as Factory.AssetKey;
            _brick = acc == null ? null : AccessTools.Field(acc, "HeldBrick")?.GetValue(null) as Factory.AssetKey;
            _stoneBlock = adj == null ? null : AccessTools.Field(adj, "stoneBlock")?.GetValue(null);
            foreach (MethodInfo m in typeof(Apparence).GetMethods(BindingFlags.Static | BindingFlags.Public))
                if (m.Name == "PrincipaleOf" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(GameObject)) { _principaleOf = m; break; }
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

        // v0.38.18 : le cristal purifié est porté en main comme un lingot (copie de HeldIron1/2/3 dont les lingots sont
        // remplacés par le cristal fabriqué dans la fournaise magique), au lieu d'un sac.
        static bool _pureTried; static int _pureFails;
        static void PureHeld()
        {
            try
            {
                Factory.AssetKey prod = FournaiseMagique.ProductKey;
                if (!Factory.Exist(prod)) { if (++_pureFails > 600) _pureTried = true; return; }
                _pureTried = true;
                Type acc = AccessTools.TypeByName("Brix.External.Factories.Accessories");
                object pur = AccessTools.Field(AccessTools.TypeByName("Brix.Game.AI.Adjectif"), "purifiedBlueCrystal")?.GetValue(null);
                if (acc == null || pur == null) return;
                GameObject prodGo = Factory.Peek(prod);
                MeshFilter pmf = prodGo.GetComponentInChildren<MeshFilter>(true);
                MeshRenderer pmr = prodGo.GetComponentInChildren<MeshRenderer>(true);
                if (pmf == null || pmf.sharedMesh == null || pmr == null) { Plugin.Log.LogWarning("[Portage] cristal purifié sans maillage."); return; }
                Mesh crystal = pmf.sharedMesh; Material[] mats = pmr.sharedMaterials;
                var keys = new Factory.AssetKey[3];
                for (int i = 1; i <= 3; i++)
                {
                    var src = AccessTools.Field(acc, "HeldIron" + i)?.GetValue(null) as Factory.AssetKey;
                    if (src == null || !Factory.Exist(src)) return;
                    Factory f = Echelle.FindFactory(src.Factory);
                    if (f == null) return;
                    var k = new Factory.AssetKey(src.Factory, "HeldCsrPurifie" + i);
                    if (!Factory.Exist(k))
                    {
                        GameObject go = UnityEngine.Object.Instantiate(Factory.Peek(src));
                        go.name = k.Name;
                        int n = 0;
                        foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
                        {
                            if (mf.sharedMesh == null) continue;
                            Vector3 o = mf.sharedMesh.bounds.size, c = crystal.bounds.size;
                            float oldMax = Mathf.Max(o.x, Mathf.Max(o.y, o.z)), newMax = Mathf.Max(c.x, Mathf.Max(c.y, c.z));
                            Vector3 centre = mf.sharedMesh.bounds.center, sOld = mf.transform.localScale;
                            float f2 = newMax > 0.0001f ? oldMax / newMax * 0.9f : 1f;
                            Vector3 sNew = sOld * f2;
                            mf.sharedMesh = crystal;
                            mf.transform.localScale = sNew;
                            // le cristal prend la place du lingot (même centre)
                            mf.transform.localPosition += mf.transform.localRotation * (Vector3.Scale(sOld, centre) - Vector3.Scale(sNew, crystal.bounds.center));
                            Renderer r = mf.GetComponent<Renderer>();
                            if (r != null) r.sharedMaterials = mats;
                            n++;
                        }
                        Echelle.Retag(go, f.name);
                        k = f.AddAsset<CloneTemplate>(go);
                        Echelle.EnsurePool(k);
                        if (go.GetComponent<UnityEngine.Networking.NetworkIdentity>() != null) Echelle.FixNetworkId(go, k);
                        FactoryRegistrator.RegisterFactory(f);
                        Plugin.Log.LogInfo("[Portage] objet tenu « " + k.Name + " » : " + n + " lingot(s) remplacé(s) par le cristal purifié.");
                    }
                    keys[i - 1] = k;
                }
                _held.Add(new KeyValuePair<object, Factory.AssetKey[]>(pur, keys));
                _cache.Clear();
            }
            catch (Exception e) { _pureTried = true; Plugin.Log.LogError("[Portage] cristal purifié en main : " + e); }
        }

        public static void CarryTypePostfix(Recepteur __instance, ref Factory.AssetKey __result)
        {
            // v0.38.2 : celui qui pousse une brouette n'a rien sur lui : sa charge est montrée dans la caisse (Brouette.ShowHeld)
            if (__result != null && __instance != null && Brouette.IsPushing(__instance.GetComponent<Labor>())) { __result = null; return; }
            if (__result == null || !__result.Equals(_bag) || __instance == null) return;
            if (!_pureTried) PureHeld();
            // appelé à chaque image pour chaque porteur : résultat gardé 0,5 s
            KeyValuePair<float, Factory.AssetKey> c;
            if (_cache.TryGetValue(__instance, out c) && Time.realtimeSinceStartup < c.Key) { if (c.Value != null) __result = c.Value; return; }
            Factory.AssetKey before = __result;
            try
            {
                var items = new List<GameObject>();
                foreach (GameObject g in __instance.StoredGameObjectsSlinq.ToList()) if (g != null) items.Add(g);
                Factory.AssetKey[] best = null; int count = 0;
                var sb = new System.Text.StringBuilder();
                foreach (GameObject g in items)
                {
                    object p = _principaleOf == null ? null : _principaleOf.Invoke(null, new object[] { g });
                    if (p != null)
                        foreach (var kv in _held)
                            if (ReferenceEquals(p, kv.Key) || p.Equals(kv.Key) || p.ToString() == kv.Key.ToString())
                            { if (best == null) best = kv.Value; if (best == kv.Value) count++; break; }
                    if (sb.Length < 300) sb.Append(g.name).Append(" (").Append(p).Append(") ");
                }
                if (best != null)
                {
                    __result = best[Mathf.Clamp(count, 1, best.Length) - 1];
                    if (_fixed++ < 8) Plugin.Log.LogInfo("[Portage] " + __instance.name + " : sac remplacé par " + __result.Name + " (charge : " + sb + ").");
                }
                else if (_logs++ < 6) Plugin.Log.LogInfo("[Portage] " + __instance.name + " porte un sac : " + sb);
            }
            catch (Exception e) { if (_logs++ < 6) Plugin.Log.LogWarning("[Portage] " + e.Message); }
            if (_cache.Count > 500) _cache.Clear();
            _cache[__instance] = new KeyValuePair<float, Factory.AssetKey>(Time.realtimeSinceStartup + 0.5f, __result.Equals(before) ? null : __result);
        }
    }
}

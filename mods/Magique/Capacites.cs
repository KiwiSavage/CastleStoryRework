// Capacités pour le cristal (v0.32.2). Relevé du 5/12 : un ouvrier peut porter « OrangeCrystal -> 20 »,
// « PurifiedBrimstone -> 3 »… mais rien pour le cristal bleu : le cristal miné restait au sol, jamais porté ni stocké.
// Règle : tout contenant (Bricktron, palette, atelier…) qui accepte le soufre (OrangeCrystal) accepte la même quantité de
// cristal bleu, et celui qui accepte le soufre purifié accepte autant de cristal purifié. Appliqué aux modèles des
// fabriques (une fois) et aux objets déjà en jeu (toutes les 5 s, jusqu'à ce que tout soit à jour).
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.External.Factories;
using Brix.Game.Semantique;
using HarmonyLib;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Magique
{
    public static class Capacites
    {
        static bool _prefabsDone;
        static float _next;
        static readonly HashSet<int> _done = new HashSet<int>();
        static object _blue, _pure;
        static int _fixedTotal;

        static bool Adjs()
        {
            if (_blue != null) return true;
            Type adj = AccessTools.TypeByName("Brix.Game.AI.Adjectif");
            if (adj == null) return false;
            _blue = AccessTools.Field(adj, "blueCrystal")?.GetValue(null);
            _pure = AccessTools.Field(adj, "purifiedBlueCrystal")?.GetValue(null);
            return _blue != null;
        }

        internal static void Tick()
        {
            if (Time.realtimeSinceStartup < _next) return;
            _next = Time.realtimeSinceStartup + 5f;
            try
            {
                if (!Adjs()) return;
                int n = 0;
                if (!_prefabsDone && Fabrique.FindFactory("Blueprints") != null)
                {
                    _prefabsDone = true;
                    foreach (Factory f in Factory.GetFactories())
                    {
                        if (f == null) continue;
                        foreach (Factory.AssetKey k in f.AssetKeys)
                        {
                            GameObject go = null;
                            try { go = Factory.Peek(k); } catch { }
                            if (go == null) continue;
                            foreach (Recepteur r in go.GetComponentsInChildren<Recepteur>(true)) if (Fix(r)) n++;
                        }
                    }
                    Plugin.Log.LogInfo("[Capacités] modèles : " + n + " contenant(s) acceptent maintenant le cristal bleu / purifié.");
                }
                int live = 0;
                foreach (Recepteur r in UnityEngine.Object.FindObjectsOfType<Recepteur>())
                {
                    if (r == null || !_done.Add(r.GetInstanceID())) continue;
                    if (Fix(r)) live++;
                }
                if (live > 0) { _fixedTotal += live; Plugin.Log.LogInfo("[Capacités] en jeu : " + live + " contenant(s) mis à jour (total " + _fixedTotal + ")."); }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Capacités] " + e.Message); _next = Time.realtimeSinceStartup + 60f; }
        }

        static bool Fix(Recepteur r)
        {
            object cap = r.BaseCapacity;
            if (cap == null) return false;
            string d = r.BaseCapacity.GetPrintableDescription();
            int orange = Qty(d, "OrangeCrystal"), brim = Qty(d, "PurifiedBrimstone");
            bool changed = false;
            if (orange > 0 && Qty(d, "BlueCrystal") <= 0 && Fabrique.DescSet(cap, _blue, orange)) changed = true;
            if (brim > 0 && _pure != null && Qty(d, "PurifiedBlueCrystal") <= 0 && Fabrique.DescSet(cap, _pure, brim)) changed = true;
            if (changed)
                foreach (string m in new[] { "RegenerateDescriptionsWithExclusions", "ResetDescriptions" })
                {
                    MethodInfo mi = AccessTools.Method(typeof(Recepteur), m);
                    if (mi != null && mi.GetParameters().Length == 0) { try { mi.Invoke(r, null); } catch { } break; }
                }
            return changed;
        }

        // quantité « Nom -> n » dans une description imprimée (nom exact de la classe d'adjectif)
        static int Qty(string desc, string name)
        {
            foreach (string line in desc.Split('\n'))
            {
                string l = line.Trim().TrimEnd(',');
                string head = l.IndexOf(" -> ") < 0 ? l : l.Substring(0, l.IndexOf(" -> "));
                string cls = head.Substring(head.LastIndexOf('.') + 1);
                if (cls != name) continue;
                if (l.IndexOf(" -> ") < 0) return 1;
                int v; if (int.TryParse(l.Substring(l.IndexOf(" -> ") + 4).Trim(), out v)) return v;
                float fv; if (float.TryParse(l.Substring(l.IndexOf(" -> ") + 4).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out fv)) return Mathf.RoundToInt(fv);
                return 1;
            }
            return 0;
        }
    }
}

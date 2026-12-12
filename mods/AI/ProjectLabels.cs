// Noms de chantiers : expose à Lua Project.CsrSummary(project), qui renvoie le contenu d'un chantier « Bâtir »
// sous forme de liste { {key = AssetKey du plan, name = "Pallet", count = 2}, ... }, triée du plus fréquent au moins
// fréquent. Menu_TaskList.lua s'en sert pour afficher « Bâtir 3 · Palette ×2, Poutre ×10 ».
using System;
using System.Collections.Generic;
using Brix.External.Factories;
using Brix.Game.AI;
using MoonSharp.Interpreter;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class ProjectLabels
    {
        public static void RegisterClassPostfix(Script script)
        {
            try
            {
                script.Globals.Set("CsrSpeedLabel", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) => DynValue.NewString(Vitesse.Label())));
                script.Globals.Set("CsrLadderIcon", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    // 0.41.0 : icône enregistrée par le plugin Logistique (nil sans lui : le Lua garde l'icône du jeu)
                    try { Sprite sp = Icones.Get("echelle"); if (sp == null) return DynValue.Nil; DynValue ud = UserData.Create(sp); return ud.Type == DataType.UserData ? ud : DynValue.Nil; }
                    catch { return DynValue.Nil; }
                }));
                script.Globals.Set("CsrIcon", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try
                    {
                        if (a.Count < 1 || a[0].Type != DataType.String) return DynValue.Nil;
                        Sprite sp = Icones.Get(a[0].String);
                        if (sp == null) return DynValue.Nil;
                        DynValue ud = UserData.Create(sp); return ud.Type == DataType.UserData ? ud : DynValue.Nil;
                    }
                    catch { return DynValue.Nil; }
                }));
                DynValue t = script.Globals.Get("Project");
                if (t.Type != DataType.Table) return;
                t.Table.Set("CsrSummary", DynValue.NewCallback((ScriptExecutionContext ctx, CallbackArguments args) => Summary(ctx, args)));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Noms] enregistrement Lua : " + e.Message); }
        }

        static DynValue Summary(ScriptExecutionContext ctx, CallbackArguments args)
        {
            Script s = ctx.OwnerScript;
            DynValue result = DynValue.NewTable(s);
            try
            {
                if (args.Count < 1) return result;
                Project project = null;
                try { project = args[0].ToObject<Project>(); } catch { }
                if (project == null) return result;
                BuildGoalProvider provider = project.GetComponent<BuildGoalProvider>();
                if (provider == null || provider.TrackedBlueprints == null) return result;

                var counts = new Dictionary<string, int>();
                var keys = new Dictionary<string, Factory.AssetKey>();
                foreach (var bp in provider.TrackedBlueprints)
                {
                    if (bp == null) continue;
                    FactoryImprint fi = bp.GetComponent<FactoryImprint>();
                    if (fi == null) continue;
                    Factory.AssetKey k = fi.AssetKey;
                    if (Factory.AssetKey.IsNullOrEmpty(k)) continue;
                    string n = k.Name;
                    int c; counts.TryGetValue(n, out c); counts[n] = c + 1;
                    keys[n] = k;
                }
                var list = new List<KeyValuePair<string, int>>(counts);
                list.Sort((a, b) => b.Value != a.Value ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key));
                foreach (var kv in list)
                {
                    DynValue e = DynValue.NewTable(s);
                    e.Table.Set("name", DynValue.NewString(kv.Key));
                    e.Table.Set("count", DynValue.NewNumber(kv.Value));
                    try { e.Table.Set("key", DynValue.FromObject(s, keys[kv.Key])); } catch { }
                    result.Table.Append(e);
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Noms] résumé : " + e.Message); }
            return result;
        }
    }
}

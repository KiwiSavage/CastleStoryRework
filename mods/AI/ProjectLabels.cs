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

        // 0.41.1 : tampons réutilisés (Menu_TaskList rappelle ce résumé à chaque changement du nombre de tâches)
        static readonly Dictionary<string, int> _counts = new Dictionary<string, int>();
        static readonly Dictionary<string, Factory.AssetKey> _keys = new Dictionary<string, Factory.AssetKey>();
        static readonly List<KeyValuePair<string, int>> _list = new List<KeyValuePair<string, int>>();
        static readonly Comparison<KeyValuePair<string, int>> _ordre =
            (a, b) => b.Value != a.Value ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key);

        static DynValue Summary(ScriptExecutionContext ctx, CallbackArguments args)
        {
            Script s = ctx.OwnerScript;
            DynValue result = DynValue.NewTable(s);
            try
            {
                if (args.Count < 1) return result;
                Project project = null;
                // 0.41.2 (journal du 13/12 : ScriptRuntimeException ConvertObjectFailed dans ToObject) : l'argument n'est pas
                // toujours un Project (nil, table) ; seule une valeur userdata est lue, par ToObject<object>() sans conversion de type (as Project)
                DynValue a0 = args[0];
                if (a0.Type == DataType.UserData) { object o = null; try { o = a0.ToObject<object>(); } catch { } project = o as Project; }
                if (project == null) return result;
                BuildGoalProvider provider = project.GetComponent<BuildGoalProvider>();
                if (provider == null || provider.TrackedBlueprints == null) return result;

                var counts = _counts; counts.Clear();
                var keys = _keys; keys.Clear();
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
                var list = _list; list.Clear();
                foreach (var kv in counts) list.Add(kv);
                list.Sort(_ordre);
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

        // 0.41.1 (retour partie 2) : Project.GetGoalCount (jeu) lève NullReferenceException quand le chantier passé
        // par Lua n'existe plus côté C# (chantier sélectionné puis supprimé : chantier vide retiré, plan de portail
        // transformé…) ; Data_Project:GetSelectedGoalCount l'appelle sans pcall au survol des boutons d'objectifs.
        // Finaliseur : l'exception devient « 0 objectif », journalisée 5 fois au plus.
        static int _goalNre;
        public static Exception GetGoalCountFinalizer(Exception __exception, CallbackArguments args, ref DynValue __result)
        {
            if (__exception == null) return null;
            if (!(__exception is NullReferenceException) && !(__exception is UnityEngine.MissingReferenceException)) return __exception;   // objet Unity détruit : même traitement
            __result = DynValue.NewNumber(0);
            if (_goalNre < 5)
            {
                _goalNre++;
                string arg = "?";
                try { arg = args.Count < 1 ? "aucun argument" : args[0].Type + " " + args[0].ToPrintString(); } catch { }
                Plugin.Log.LogWarning("[Noms] Project.GetGoalCount sur un chantier disparu (" + arg + ") : 0 renvoyé au lieu de l'erreur"
                    + (_goalNre == 5 ? " (dernier message)." : "."));
            }
            return null;
        }
    }
}

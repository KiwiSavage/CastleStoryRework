// Construction des menus Lua (LuaMenu.LoadMenuTable) : 7 s au moment où la partie devient prête (deux fois).
// Pour chaque construction de plus de 500 ms : nom du menu, temps passé dans le code Lua (propriétés des boutons,
// panneaux…), dans Unity (Object.Instantiate des éléments d'interface) et le reste (C# du jeu).
using System;
using System.Diagnostics;
using System.Reflection;
using HarmonyLib;

namespace CastleStoryRework.Diag
{
    public static class MenuTiming
    {
        static int _depth;
        static string _name;
        internal static int LuaBaseDepth = -1;
        static long _luaTicks, _instTicks;
        static int _luaCalls, _instCalls, _instDepth;
        static bool _detail;

        internal static int Patch(Harmony h, bool detail)
        {
            int n = 0;
            Type lm = AccessTools.TypeByName("Brix.UI.Builder.Menu.LuaMenu");
            if (lm != null)
                foreach (MethodInfo m in lm.GetMethods(BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (m.Name == "LoadMenuTable")
                    {
                        try
                        {
                            h.Patch(m, prefix: new HarmonyMethod(typeof(MenuTiming).GetMethod("Prefix")),
                                finalizer: new HarmonyMethod(typeof(MenuTiming).GetMethod("Finalizer")));
                            n++;
                        }
                        catch { }
                    }
            // 0.14.1 : le détail (Instantiate et fonctions « chaudes ») n'est posé que si le réglage DetailConstructionMenus
            // est activé : ces fonctions (GetComponent, SetActive…) sont appelées partout, à chaque image, et chaque appel
            // passait par un préfixe et un finaliseur même hors de la construction d'un menu
            _detail = detail;
            if (!detail) return n;
            // Candidats pour le « reste » (C# du jeu) : temps cumulé par fonction pendant la construction d'un menu.
            string[] hot = {
                "Brix.UI.Builder.Menu.BuilderUtility|InstantiateTree", "Brix.UI.Builder.Menu.BuilderUtility|AssignTree",
                "Brix.UI.Builder.Menu.BuilderUtility|ParentTree", "Brix.UI.Builder.Menu.BuilderUtility|RefreshTree",
                "Brix.UI.Builder.Menu.BuilderUtility|ResetTree", "Brix.UI.Builder.Menu.BuilderUtility|Parent",
                "Brix.UI.Builder.Menu.BuilderUtility|Assign", "Brix.UI.Builder.Menu.BuilderUtility|AssignIf",
                "Brix.UI.Builder.Menu.BuilderUtility|Refresh", "Brix.UI.Builder.Menu.BuilderUtility|Instantiate",
                "Brix.UI.Builder.Widget.LuaWidget|Lua_Init", "Brix.UI.Builder.Widget.LuaWidget|Lua_SetHandle",
                "Brix.UI.Builder.Widget.LuaWidget|InitHandleTypeNameMap",
                "Brix.External.Factories.Factory|ReparentToDefault", "Brix.External.Factories.Factory|InitializeGO",
                "Brix.External.Factories.Factory|OnGameObjectInstantiated", "Brix.UI.Builder.Panel.BasePanel|Release",
                "Brix.UI.Builder.Panel.BasePanel|Request", "UnityEngine.GameObjectExtender|FullPath", "UnityEngine.Object|Destroy", "UnityEngine.Object|DestroyImmediate",
                "Brix.UI.Builder.Panel.BasePanel|get_BaseInstance",
                "UnityEngine.UI.LayoutRebuilder|ForceRebuildLayoutImmediate", "UnityEngine.UI.LayoutRebuilder|MarkLayoutForRebuild",
                "UnityEngine.Canvas|ForceUpdateCanvases", "UnityEngine.Transform|SetParent", "UnityEngine.GameObject|SetActive",
                "UnityEngine.GameObject|AddComponent", "UnityEngine.UI.Text|set_text", "UnityEngine.UI.Text|get_preferredWidth",
                "UnityEngine.UI.Text|get_preferredHeight", "UnityEngine.UI.LayoutUtility|GetPreferredSize",
                "UnityEngine.UI.Graphic|SetAllDirty", "UnityEngine.Resources|Load", "UnityEngine.Component|GetComponent",
                "UnityEngine.GameObject|GetComponent", "UnityEngine.Component|GetComponentsInChildren" };
            foreach (string hs in hot)
            {
                string[] p = hs.Split('|');
                Type t = AccessTools.TypeByName(p[0]);
                if (t == null) continue;
                foreach (MethodInfo m in t.GetMethods(BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (m.Name != p[1] || m.IsGenericMethodDefinition || m.IsAbstract) continue;
                    try
                    {
                        h.Patch(m, prefix: new HarmonyMethod(typeof(MenuTiming).GetMethod("HotPrefix")),
                            finalizer: new HarmonyMethod(typeof(MenuTiming).GetMethod("HotFinalizer")));
                        n++;
                    }
                    catch { }
                }
            }
            foreach (MethodInfo m in typeof(UnityEngine.Object).GetMethods(BindingFlags.Static | BindingFlags.Public))
                if (m.Name == "Instantiate" && !m.IsGenericMethodDefinition)
                {
                    try
                    {
                        h.Patch(m, prefix: new HarmonyMethod(typeof(MenuTiming).GetMethod("InstPrefix")),
                            finalizer: new HarmonyMethod(typeof(MenuTiming).GetMethod("InstFinalizer")));
                        n++;
                    }
                    catch { }
                }
            return n;
        }

        public static void Prefix(object[] __args, out long __state)
        {
            __state = Stopwatch.GetTimestamp();
            if (_depth++ > 0) return;
            _name = null;
            foreach (object a in __args) if (a is string && !string.IsNullOrEmpty((string)a)) { _name = (string)a; break; }
            if (_name == null)
                foreach (object a in __args)
                    if (a is UnityEngine.Component) { _name = ((UnityEngine.Component)a).gameObject.name; break; }
            _luaTicks = 0; _instTicks = 0; _luaCalls = 0; _instCalls = 0;
            foreach (Hot x in _hot.Values) { x.ticks = 0; x.n = 0; x.depth = 0; }
            LuaBaseDepth = LuaTiming.Depth;
        }

        public static Exception Finalizer(Exception __exception, long __state)
        {
            if (--_depth > 0) return __exception;
            LuaBaseDepth = -1;
            if (__exception != null)
                Plugin.Instance.Logger.LogWarning("[Menu] « " + (_name ?? "?") + " » : exception pendant la construction : " + __exception);
            double ms = Ms(Stopwatch.GetTimestamp() - __state);
            if (ms >= 500)
            {
                double lua = Ms(_luaTicks), inst = Ms(_instTicks);
                if (!_detail)
                    Plugin.Instance.Logger.LogInfo(string.Format(
                        "[Menu] « {0} » construit en {1:0} ms : code Lua {2:0} ms ({3} appels), reste {4:0} ms (détail : réglage DetailConstructionMenus).",
                        _name ?? "?", ms, lua, _luaCalls, ms - lua));
                else
                    Plugin.Instance.Logger.LogInfo(string.Format(
                        "[Menu] « {0} » construit en {1:0} ms : code Lua {2:0} ms ({3} appels), Instantiate Unity {4:0} ms ({5}), reste (C# du jeu) {6:0} ms.",
                        _name ?? "?", ms, lua, _luaCalls, inst, _instCalls, ms - lua - inst) + "  Détail (temps cumulés, imbriqués) :" + HotReport());
            }
            return __exception;
        }

        // appelé par LuaTiming pour chaque appel Lua qui se termine
        internal static void OnLua(int depthBeforeCall, long ticks)
        {
            if (_depth > 0 && depthBeforeCall == LuaBaseDepth && _instDepth == 0) { _luaTicks += ticks; _luaCalls++; }
        }

        public static void InstPrefix(out long __state) { __state = _depth > 0 && _instDepth++ == 0 ? Stopwatch.GetTimestamp() : 0; }

        public static Exception InstFinalizer(Exception __exception, long __state)
        {
            if (_depth > 0)
            {
                if (__state != 0) { _instTicks += Stopwatch.GetTimestamp() - __state; _instCalls++; }
                if (_instDepth > 0) _instDepth--;
            }
            return __exception;
        }

        class Hot { public long ticks; public int n, depth; }
        static readonly System.Collections.Generic.Dictionary<MethodBase, Hot> _hot = new System.Collections.Generic.Dictionary<MethodBase, Hot>();

        public static void HotPrefix(MethodBase __originalMethod, out long __state)
        {
            __state = 0;
            if (_depth == 0) return;
            Hot x;
            if (!_hot.TryGetValue(__originalMethod, out x)) { x = new Hot(); _hot[__originalMethod] = x; }
            if (x.depth++ == 0) __state = Stopwatch.GetTimestamp();   // récursion : seul l'appel externe compte
        }

        public static Exception HotFinalizer(Exception __exception, MethodBase __originalMethod, long __state)
        {
            if (_depth == 0) return __exception;   // hors construction d'un menu : rien n'a été compté dans le préfixe
            Hot x;
            if (_hot.TryGetValue(__originalMethod, out x) && x.depth > 0)
            {
                x.depth--;
                if (__state != 0) { x.ticks += Stopwatch.GetTimestamp() - __state; x.n++; }
            }
            return __exception;
        }

        static string HotReport()
        {
            var l = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<MethodBase, Hot>>(_hot);
            l.Sort((a, b) => b.Value.ticks.CompareTo(a.Value.ticks));
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < Math.Min(10, l.Count); i++)
            {
                if (l[i].Value.n == 0) break;
                sb.Append("\n    ").Append(l[i].Key.DeclaringType.Name).Append('.').Append(l[i].Key.Name)
                  .Append(" : ").Append(Ms(l[i].Value.ticks).ToString("0")).Append(" ms (").Append(l[i].Value.n).Append(" appels)");
            }
            return sb.ToString();
        }

        static double Ms(long t) { return t * 1000.0 / Stopwatch.Frequency; }
    }
}

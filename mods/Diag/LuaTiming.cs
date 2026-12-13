// Chronométrage des appels Lua depuis C# (Script.Call / Closure.Call) : quand un appel de premier niveau dure plus de
// 150 ms, le journal indique le fichier et la ligne de la fonction Lua appelée (point d'entrée du bytecode).
using System;
using System.Collections;
using System.Diagnostics;
using System.Reflection;
using HarmonyLib;

namespace CastleStoryRework.Diag
{
    public static class LuaTiming
    {
        static int _depth;
        internal static int Depth { get { return _depth; } }
        static PropertyInfo _dvFunction, _entry, _owner;
        static FieldInfo _byteCode, _code, _srcRef;
        static PropertyInfo _srcIdx, _fromLine;
        static FieldInfo _sources;
        static PropertyInfo _srcName;

        internal static int Patch(Harmony h)
        {
            int n = 0;
            var pre = new HarmonyMethod(typeof(LuaTiming).GetMethod("Prefix", BindingFlags.Static | BindingFlags.Public));
            var post = new HarmonyMethod(typeof(LuaTiming).GetMethod("Postfix", BindingFlags.Static | BindingFlags.Public));
            // 0.14.1 : __0 (premier argument) au lieu de object[] __args, qui allouait un tableau à chaque appel Lua ;
            // les surcharges sans argument (Closure.Call()) ont leur propre postfix
            var post0 = new HarmonyMethod(typeof(LuaTiming).GetMethod("Postfix0", BindingFlags.Static | BindingFlags.Public));
            var fin = new HarmonyMethod(typeof(LuaTiming).GetMethod("Finalizer", BindingFlags.Static | BindingFlags.Public));
            // Rappels C# appelés depuis Lua : temps cumulé par fonction pendant un appel Lua lent.
            Type cb = AccessTools.TypeByName("MoonSharp.Interpreter.CallbackFunction");
            MethodInfo inv = cb == null ? null : AccessTools.Method(cb, "Invoke");
            if (inv != null)
            {
                try
                {
                    h.Patch(inv, prefix: new HarmonyMethod(typeof(LuaTiming).GetMethod("CbPrefix")),
                        postfix: new HarmonyMethod(typeof(LuaTiming).GetMethod("CbPostfix")),
                        finalizer: new HarmonyMethod(typeof(LuaTiming).GetMethod("CbFinalizer")));
                    n++;
                }
                catch { }
            }
            foreach (string tn in new[] { "MoonSharp.Interpreter.Script", "MoonSharp.Interpreter.Closure" })
            {
                Type t = AccessTools.TypeByName(tn);
                if (t == null) continue;
                foreach (MethodInfo m in t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
                {
                    if (m.Name != "Call" || m.IsGenericMethodDefinition) continue;
                    try { h.Patch(m, prefix: pre, postfix: m.GetParameters().Length > 0 ? post : post0, finalizer: fin); n++; } catch { }
                }
            }
            return n;
        }

        public static void Prefix(out long __state)
        {
            if (_depth == 0) { _cb.Clear(); _nested.Clear(); }
            _depth++; __state = Stopwatch.GetTimestamp();
        }

        // --- rappels C#
        class CbStat { public double ms; public int n; }
        static readonly System.Collections.Generic.Dictionary<string, CbStat> _cb = new System.Collections.Generic.Dictionary<string, CbStat>();
        static int _cbDepth;
        static PropertyInfo _clr, _cbName;

        public static void CbPrefix(out long __state) { _cbDepth++; __state = _depth > 0 && _cbDepth == 1 ? Stopwatch.GetTimestamp() : 0; }

        public static void CbPostfix(long __state, object __instance)
        {
            if (__state == 0) return;
            double ms = (Stopwatch.GetTimestamp() - __state) * 1000.0 / Stopwatch.Frequency;
            if (ms < 0.5) return;
            string name = "?";
            try
            {
                if (_clr == null) { _clr = __instance.GetType().GetProperty("ClrCallback"); _cbName = __instance.GetType().GetProperty("Name"); }
                Delegate d = _clr == null ? null : _clr.GetValue(__instance, null) as Delegate;
                string n1 = _cbName == null ? null : _cbName.GetValue(__instance, null) as string;
                string n2 = d == null || d.Method == null ? null : (d.Method.DeclaringType == null ? "" : d.Method.DeclaringType.Name + ".") + d.Method.Name;
                name = (n1 ?? "") + (n2 != null ? " [" + n2 + "]" : "");
            }
            catch { }
            CbStat st;
            if (!_cb.TryGetValue(name, out st)) { st = new CbStat(); _cb[name] = st; }
            st.ms += ms; st.n++;
        }

        public static Exception CbFinalizer(Exception __exception) { _cbDepth--; return __exception; }

        static string TopCallbacks()
        {
            if (_cb.Count == 0) return "";
            var l = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, CbStat>>(_cb);
            l.Sort((a, b) => b.Value.ms.CompareTo(a.Value.ms));
            var sb = new System.Text.StringBuilder(" | rappels C# les plus lents : ");
            for (int i = 0; i < Math.Min(6, l.Count); i++)
                sb.Append(l[i].Key).Append(' ').Append(l[i].Value.ms.ToString("0")).Append(" ms x").Append(l[i].Value.n).Append(" ; ");
            return sb.ToString();
        }

        // Appels imbriqués (C# → Lua → C# → Lua…) lents : notés aussi, avec leur profondeur, pour descendre dans
        // l'arbre jusqu'à la partie qui coûte (ex. chargement d'un menu de mode de jeu).
        static readonly System.Collections.Generic.List<string> _nested = new System.Collections.Generic.List<string>();

        public static void Postfix0(long __state, object __instance) { Postfix(__state, __instance, null); }

        public static void Postfix(long __state, object __instance, object __0)
        {
            MenuTiming.OnLua(_depth - 1, Stopwatch.GetTimestamp() - __state);
            double ms = (Stopwatch.GetTimestamp() - __state) * 1000.0 / Stopwatch.Frequency;
            if (_depth > 1)
            {
                if (ms >= 100 && _nested.Count < 40)
                {
                    string w = "?";
                    try { w = Describe(__instance, __0); } catch (Exception e) { w = "? (" + e.Message + ")"; }
                    _nested.Add(new string(' ', 2 * (_depth - 1)) + "niveau " + _depth + " : " + w + " " + ms.ToString("0") + " ms");
                }
                return;
            }
            if (ms < 150) { _nested.Clear(); return; }
            string where = "?";
            try { where = Describe(__instance, __0); } catch (Exception e) { where = "? (" + e.Message + ")"; }
            string line = string.Format("Lua {0} {1:0} ms", where, ms);
            Plugin.SlowCallsThisFrame.Add(line);
            Plugin.Instance.Logger.LogInfo("[Lua] " + line + TopCallbacks());
            if (_nested.Count > 0)
            {
                // ordre d'achèvement : les plus profonds d'abord ; on les remet du plus externe au plus interne
                _nested.Reverse();
                Plugin.Instance.Logger.LogInfo("[Lua]   détail (appels Lua imbriqués de plus de 100 ms) :\n    " + string.Join("\n    ", _nested.ToArray()));
                _nested.Clear();
            }
        }

        // Toujours exécuté, même en cas d'exception : le compteur d'imbrication reste juste.
        public static Exception Finalizer(Exception __exception) { _depth--; return __exception; }

        static string Describe(object inst, object a0)
        {
            object closure = null;
            if (inst != null && inst.GetType().Name == "Closure") closure = inst;
            else if (a0 != null)
            {
                if (a0.GetType().Name == "Closure") closure = a0;
                else if (a0.GetType().Name == "DynValue")
                {
                    if (_dvFunction == null) _dvFunction = a0.GetType().GetProperty("Function");
                    closure = _dvFunction == null ? null : _dvFunction.GetValue(a0, null);
                }
            }
            if (closure == null) return "(fonction inconnue)";
            Type ct = closure.GetType();
            if (_entry == null) { _entry = ct.GetProperty("EntryPointByteCodeLocation"); _owner = ct.GetProperty("OwnerScript"); }
            if (_entry == null || _owner == null) return "(closure sans adresse)";
            int entry = (int)_entry.GetValue(closure, null);
            object script = _owner.GetValue(closure, null);
            if (script == null) return "(closure sans script, @" + entry + ")";
            Type st = script.GetType();
            if (_byteCode == null) _byteCode = AccessTools.Field(st, "m_ByteCode");
            object bc = _byteCode == null ? null : _byteCode.GetValue(script);
            if (bc == null) return "(pas de bytecode, @" + entry + ")";
            if (_code == null) _code = AccessTools.Field(bc.GetType(), "Code");
            IList code = _code == null ? null : (IList)_code.GetValue(bc);
            if (code == null || entry < 0 || entry >= code.Count) return "(@" + entry + ")";
            object sref = null;
            for (int i = entry; i < Math.Min(code.Count, entry + 8) && sref == null; i++)   // la 1re instruction peut ne pas avoir de source
            {
                object instr = code[i];
                if (instr == null) continue;
                if (_srcRef == null) _srcRef = AccessTools.Field(instr.GetType(), "SourceCodeRef");
                sref = _srcRef == null ? null : _srcRef.GetValue(instr);
            }
            if (sref == null) return "(bytecode " + entry + ")";
            if (_srcIdx == null) { _srcIdx = sref.GetType().GetProperty("SourceIdx"); _fromLine = sref.GetType().GetProperty("FromLine"); }
            int idx = (int)_srcIdx.GetValue(sref, null), lineNo = (int)_fromLine.GetValue(sref, null);
            if (_sources == null) _sources = AccessTools.Field(st, "m_Sources");
            IList sources = _sources == null ? null : _sources.GetValue(script) as IList;
            object src = sources != null && idx >= 0 && idx < sources.Count ? sources[idx] : null;
            if (src == null) return "(source " + idx + "):" + lineNo;
            if (_srcName == null) _srcName = src.GetType().GetProperty("Name");
            return _srcName.GetValue(src, null) + ":" + lineNo;
        }
    }
}

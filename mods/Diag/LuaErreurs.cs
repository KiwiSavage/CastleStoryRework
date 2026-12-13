// Capture des erreurs Lua (0.14.1) : le jeu attrape les erreurs de ses scripts (LuaLibs.LuaExceptionCatcher, pcall,
// rappels d'interface) sans rien écrire dans LogOutput.log ni dans brix.log. Ici, chaque exception MoonSharp créée
// (InterpreterException et ses dérivées : ScriptRuntimeException, SyntaxErrorException…) est notée une fois par
// message, avec un extrait de la pile C# qui dit d'où vient l'appel ; LuaExceptionCatcher note en plus le message
// décoré (fichier et ligne Lua). Plafond par session pour ne pas noyer le journal (les pcall créent aussi des exceptions).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using HarmonyLib;

namespace CastleStoryRework.Diag
{
    public static class LuaErreurs
    {
        const int Plafond = 60;
        static readonly HashSet<string> _vus = new HashSet<string>();
        static int _notees, _ignorees;
        static bool _dedans;
        static PropertyInfo _decore;

        public static int Patch(Harmony h)
        {
            int n = 0;
            Type ie = AccessTools.TypeByName("MoonSharp.Interpreter.InterpreterException");
            if (ie == null) { Plugin.Instance.Logger.LogWarning("[Lua] InterpreterException introuvable : erreurs Lua non capturées."); return 0; }
            _decore = ie.GetProperty("DecoratedMessage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var post = new HarmonyMethod(typeof(LuaErreurs).GetMethod("CtorPostfix", BindingFlags.Static | BindingFlags.Public));
            foreach (ConstructorInfo c in ie.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                try { h.Patch(c, null, post); n++; }
                catch (Exception e) { Plugin.Instance.Logger.LogWarning("[Lua] échec du patch d'un constructeur : " + e.Message); }
            }
            Type libs = AccessTools.TypeByName("Brix.Lua.LuaLibs");
            MethodInfo catcher = libs == null ? null : AccessTools.Method(libs, "LuaExceptionCatcher");
            if (catcher != null)
            {
                try
                {
                    h.Patch(catcher, new HarmonyMethod(typeof(LuaErreurs).GetMethod("CatcherPrefix", BindingFlags.Static | BindingFlags.Public)));
                    n++;
                }
                catch (Exception e) { Plugin.Instance.Logger.LogWarning("[Lua] échec du patch de LuaExceptionCatcher : " + e.Message); }
            }
            else Plugin.Instance.Logger.LogWarning("[Lua] LuaLibs.LuaExceptionCatcher introuvable.");
            return n;
        }

        // __0 : premier argument du constructeur (message, ou exception CLR enveloppée selon la surcharge)
        public static void CtorPostfix(Exception __instance)
        {
            if (_dedans || Plein()) return;
            _dedans = true;
            try { Noter("exception " + __instance.GetType().Name, __instance.Message, true); }
            catch { }
            finally { _dedans = false; }
        }

        public static void CatcherPrefix(Exception e)
        {
            if (_dedans || e == null || Plein()) return;
            _dedans = true;
            try
            {
                string msg = null;
                if (_decore != null) try { msg = _decore.GetValue(e, null) as string; } catch { }
                if (string.IsNullOrEmpty(msg)) msg = e.Message;
                Noter("attrapée par le jeu (" + e.GetType().Name + ")", msg, false);
                if (e.InnerException != null)
                    Noter("  cause (" + e.InnerException.GetType().Name + ")", e.InnerException.Message + "\n" + e.InnerException.StackTrace, false);
            }
            catch { }
            finally { _dedans = false; }
        }

        // relecture : plafond testé avant de construire la moindre chaîne (le constructeur d'exception est appelé souvent)
        static bool Plein()
        {
            if (_notees < Plafond) return false;
            if (_ignorees == 0 && ++_ignorees == 1) Plugin.Instance.Logger.LogWarning("[Lua] plafond de " + Plafond + " erreurs atteint : les suivantes ne sont plus notées.");
            return true;
        }

        static void Noter(string quoi, string msg, bool pile)
        {
            if (Plein()) return;
            string cle = quoi + "|" + msg;
            if (_vus.Contains(cle)) return;
            _vus.Add(cle);
            _notees++;
            var sb = new StringBuilder();
            sb.Append("[Lua] erreur ").Append(quoi).Append(" : ").Append(msg);
            if (pile)
            {
                // pile C# courte, sans les cadres Harmony/MoonSharp internes : dit quel code du jeu a lancé l'appel Lua
                StackFrame[] f = new StackTrace(2, false).GetFrames();
                int k = 0;
                if (f != null)
                    foreach (StackFrame fr in f)
                    {
                        MethodBase m = fr.GetMethod();
                        if (m == null || m.DeclaringType == null) continue;
                        string t = m.DeclaringType.FullName ?? m.DeclaringType.Name;
                        if (t.StartsWith("MoonSharp.Interpreter.Execution") || t.StartsWith("HarmonyLib") || t.StartsWith("CastleStoryRework.Diag")) continue;
                        sb.Append(k == 0 ? "\n    pile : " : " <- ").Append(t).Append('.').Append(m.Name);
                        if (++k >= 8) break;
                    }
            }
            Plugin.Instance.Logger.LogWarning(sb.ToString());
        }
    }
}

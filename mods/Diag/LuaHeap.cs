// Statistiques et nettoyage expérimental de la réserve de valeurs Lua de Castle Story
// (MoonSharp.Interpreter.HeapAllocatedDynValue : tableau fixe de 10 485 760 DynValue + compteurs de références).
// Constat : les fonctions/tables des scripts détruits (Script._Kill => isAlive=false) ne sont jamais retirées
// de la réserve, car HeapAllocatedDynValue.FreeDeadReferences() n'est appelée nulle part.
// Nettoyage prudent : on remet la case à « nil » SANS la rendre réutilisable (le compteur n'est pas touché),
// pour qu'aucune valeur vivante ne puisse jamais être écrasée.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using MoonSharp.Interpreter;

namespace CastleStoryRework.Diag
{
    public static class LuaHeap
    {
        static FieldInfo _fValues, _fRefCount, _fSize, _fEmpty;
        static Func<Closure, bool> _closureAlive;
        static Func<Table, bool> _tableAlive;
        static bool _ready, _failed;

        static bool Init(Plugin p)
        {
            if (_ready) return true;
            if (_failed) return false;
            try
            {
                Type t = typeof(DynValue).Assembly.GetType("MoonSharp.Interpreter.HeapAllocatedDynValue")
                         ?? typeof(DynValue).Assembly.GetType("HeapAllocatedDynValue");
                const BindingFlags st = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
                _fValues = t.GetField("_heapAllocatedDynValue", st);
                _fRefCount = t.GetField("_refCount", st);
                _fSize = t.GetField("_size", st);
                _fEmpty = t.GetField("_emptySlots", st);
                const BindingFlags inst = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
                _closureAlive = (Func<Closure, bool>)Delegate.CreateDelegate(typeof(Func<Closure, bool>),
                    typeof(Closure).GetProperty("isAlive", inst).GetGetMethod(true));
                _tableAlive = (Func<Table, bool>)Delegate.CreateDelegate(typeof(Func<Table, bool>),
                    typeof(Table).GetProperty("isAlive", inst).GetGetMethod(true));
                _ready = _fValues != null && _fRefCount != null && _fSize != null && _fEmpty != null;
                if (!_ready) throw new Exception("champs introuvables");
                return true;
            }
            catch (Exception e)
            {
                _failed = true;
                p.Logger.LogError("LuaHeap : initialisation impossible : " + e.Message);
                return false;
            }
        }

        // clean=false : statistiques seules. clean=true : vide les cases mortes.
        public static void Run(Plugin p, bool clean)
        {
            if (!Init(p)) return;
            var arr = (DynValue[])_fValues.GetValue(null);
            var rc = (int[])_fRefCount.GetValue(null);
            var empty = (Stack<int>)_fEmpty.GetValue(null);

            long memBefore = clean ? GC.GetTotalMemory(true) : GC.GetTotalMemory(false);
            var sw = Stopwatch.StartNew();
            int size, live = 0, functions = 0, tables = 0, deadFn = 0, deadTb = 0, cleaned = 0, emptyCount;
            lock (empty)
            {
                size = (int)_fSize.GetValue(null);
                emptyCount = empty.Count;
                for (int i = 0; i < size; i++)
                {
                    if (rc[i] <= 0) continue;
                    live++;
                    Closure f = arr[i].Function;
                    Table tb = arr[i].Table;
                    bool dead = false;
                    if (f != null) { functions++; if (!_closureAlive(f)) { deadFn++; dead = true; } }
                    if (tb != null) { tables++; if (!_tableAlive(tb)) { deadTb++; dead = true; } }
                    if (dead && clean)
                    {
                        arr[i] = default(DynValue); // nil ; le compteur reste > 0 => case jamais réutilisée
                        cleaned++;
                    }
                }
            }
            sw.Stop();
            string msg = string.Format(
                "reserve_lua: haut={0} cases_vivantes={1} libres_en_attente={2} fonctions={3} (mortes {4}) tables={5} (mortes {6}) parcours={7} ms",
                size, live, emptyCount, functions, deadFn, tables, deadTb, sw.ElapsedMilliseconds);
            if (clean)
            {
                var gcw = Stopwatch.StartNew();
                long memAfter = GC.GetTotalMemory(true);
                gcw.Stop();
                msg += string.Format(" | NETTOYAGE: cases_videes={0} memoire_vivante {1:0} Mo -> {2:0} Mo (gain {3:0} Mo) gc_complet={4} ms",
                    cleaned, memBefore / 1048576f, memAfter / 1048576f, (memBefore - memAfter) / 1048576f, gcw.ElapsedMilliseconds);
            }
            p.Write(clean ? "LUA_NETTOYAGE" : "LUA_STATS", 0f, 0, msg);
            p.Logger.LogInfo(msg);
        }
    }
}

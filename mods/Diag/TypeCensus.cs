// Comptage des objets en mémoire PAR TYPE (touche F8), façon profileur mémoire simplifié.
// Parcourt tous les objets atteignables depuis les champs statiques des DLL du jeu et depuis les composants
// de la scène, avec une pile explicite (pas de récursion), une limite de temps et une limite d'objets.
// Estimation de taille : objet = 16 o + 8 o par champ ; tableau = longueur x taille d'élément.
// Résultat : les 40 types les plus lourds dans le CSV (ligne TYPES) et dans BepInEx\LogOutput.log.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Diag
{
    public static class TypeCensus
    {
        const int MaxObjects = 20000000;
        const double MaxSeconds = 60.0;
        const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        static readonly string[] GameAssemblies = { "Assembly-CSharp-firstpass", "Assembly-CSharp", "Brix.Core", "brix-common", "MoonSharp.Interpreter" };

        class RefEq : IEqualityComparer<object>
        {
            public new bool Equals(object a, object b) { return ReferenceEquals(a, b); }
            public int GetHashCode(object o) { return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o); }
        }

        class Stat2 { public long Count; public long Bytes; }

        // Cache des champs « lisibles sans risque » par type (évite la réflexion répétée).
        static readonly Dictionary<Type, FieldInfo[]> _fields = new Dictionary<Type, FieldInfo[]>();

        public static void Run(Plugin p)
        {
            var sw = Stopwatch.StartNew();
            var seen = new HashSet<object>(new RefEq());
            var stack = new Stack<KeyValuePair<object, string>>();
            var bigArrays = new List<KeyValuePair<string, long>>();
            var weakOwners = new Dictionary<string, long>();
            var stats = new Dictionary<Type, Stat2>();
            bool truncated = false;

            // Racines : champs statiques des DLL du jeu + composants de la scène
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (Array.IndexOf(GameAssemblies, asm.GetName().Name) < 0) continue;
                Type[] types;
                try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types; }
                foreach (Type t in types)
                {
                    if (t == null || t.ContainsGenericParameters || t.IsValueType) continue;
                    FieldInfo[] fs;
                    try { fs = t.GetFields(Stat); } catch { continue; }
                    foreach (FieldInfo f in fs)
                    {
                        if (f.IsLiteral || !Safe(f)) continue;
                        object v; try { v = f.GetValue(null); } catch { continue; }
                        if (v != null) stack.Push(new KeyValuePair<object, string>(v, t.Name + "." + f.Name + "(static)"));
                    }
                }
            }
            foreach (MonoBehaviour mb in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>())
                if (mb != null) stack.Push(new KeyValuePair<object, string>(mb, "composant"));

            while (stack.Count > 0)
            {
                if (seen.Count >= MaxObjects || sw.Elapsed.TotalSeconds > MaxSeconds) { truncated = true; break; }
                KeyValuePair<object, string> item = stack.Pop();
                object o = item.Key;
                string origin = item.Value;
                if (o == null) continue;
                Type t = o.GetType();
                if (t.IsPrimitive || t.IsEnum || t.IsValueType) continue;
                if (o is Type || o is MemberInfo || o is Delegate || o is Assembly) continue;
                if (!seen.Add(o)) continue;

                long bytes;
                Array arr = o as Array;
                if (arr != null)
                {
                    Type et = t.GetElementType();
                    if (et.IsPrimitive) bytes = 16 + Buffer.ByteLength(arr);
                    else if (et.IsValueType) bytes = 16 + (long)arr.Length * SizeOf(et);
                    else
                    {
                        bytes = 16 + (long)arr.Length * 8;
                        string sub = origin + "[]";
                        if (arr.Rank == 1)
                            foreach (object e in arr) if (e != null) stack.Push(new KeyValuePair<object, string>(e, sub));
                    }
                }
                else
                {
                    string s = o as string;
                    if (s != null) bytes = 20 + s.Length * 2;
                    else
                    {
                        FieldInfo[] fs = FieldsOf(t);
                        bytes = 16 + fs.Length * 8;
                        // Les objets Unity (composants, GameObject) : on suit leurs champs C# mais pas plus.
                        foreach (FieldInfo f in fs)
                        {
                            object v; try { v = f.GetValue(o); } catch { continue; }
                            if (v != null) stack.Push(new KeyValuePair<object, string>(v, Label(t, f)));
                        }
                        // Collections : leur contenu est souvent rangé dans des tableaux de STRUCTURES internes
                        // (non lues, risque de crash Mono) -> on parcourt plutôt leurs éléments par l'énumérateur.
                        PushElements(o, stack, origin);
                    }
                }
                if (arr != null && arr.Length >= 100000) bigArrays.Add(new KeyValuePair<string, long>(Name(t) + " <- " + origin, arr.Length));
                if (o is WeakReference) { long c; weakOwners.TryGetValue(origin, out c); weakOwners[origin] = c + 1; }
                Stat2 st;
                if (!stats.TryGetValue(t, out st)) { st = new Stat2(); stats[t] = st; }
                st.Count++;
                st.Bytes += bytes;
            }

            var list = new List<KeyValuePair<Type, Stat2>>(stats);
            list.Sort((a, b) => b.Value.Bytes.CompareTo(a.Value.Bytes));
            long total = 0; foreach (var kv in list) total += kv.Value.Bytes;
            var sb = new StringBuilder();
            for (int i = 0; i < list.Count && i < 40; i++)
                sb.AppendFormat("{0} x{1} (~{2:0} Mo) | ", Name(list[i].Key), list[i].Value.Count, list[i].Value.Bytes / 1048576f);
            string msg = string.Format("objets={0} types={1} estime~{2:0} Mo memoire_gc={3:0} Mo duree={4:0} s{5} | {6}",
                seen.Count, stats.Count, total / 1048576f, GC.GetTotalMemory(false) / 1048576f, sw.Elapsed.TotalSeconds,
                truncated ? " (INCOMPLET : limite atteinte)" : "", sb.ToString().TrimEnd(' ', '|'));
            p.Write("TYPES", 0f, 0, msg);
            bigArrays.Sort((a, b) => b.Value.CompareTo(a.Value));
            var sb2 = new StringBuilder();
            for (int i = 0; i < bigArrays.Count && i < 25; i++) sb2.AppendFormat("{0} = {1} | ", bigArrays[i].Key, bigArrays[i].Value);
            p.Write("GROS_TABLEAUX", 0f, 0, sb2.ToString().TrimEnd(' ', '|'));
            var wl = new List<KeyValuePair<string, long>>(weakOwners);
            wl.Sort((a, b) => b.Value.CompareTo(a.Value));
            var sb3 = new StringBuilder();
            for (int i = 0; i < wl.Count && i < 15; i++) sb3.AppendFormat("{0} = {1} | ", wl[i].Key, wl[i].Value);
            p.Write("WEAKREFERENCE", 0f, 0, sb3.ToString().TrimEnd(' ', '|'));
            p.Logger.LogInfo("Comptage par type : " + msg.Replace(" | ", "\n  "));
        }

        static void PushElements(object o, Stack<KeyValuePair<object, string>> stack, string origin)
        {
            string oKey = origin + "{cle}", oVal = origin + "{valeur}", oElem = origin + "{elem}";
            try
            {
                var dict = o as IDictionary;
                if (dict != null)
                {
                    foreach (DictionaryEntry de in dict)
                    {
                        if (de.Key != null && !de.Key.GetType().IsValueType) stack.Push(new KeyValuePair<object, string>(de.Key, oKey));
                        if (de.Value != null && !de.Value.GetType().IsValueType) stack.Push(new KeyValuePair<object, string>(de.Value, oVal));
                    }
                    return;
                }
                var en = o as IEnumerable;
                if (en == null || o is string || o is Array) return;
                if (!(o is ICollection) && !(o.GetType().Namespace ?? "").StartsWith("System.Collections")) return;
                PropertyInfo pk = null, pv = null; Type kvType = null;
                foreach (object e in en)
                {
                    if (e == null) continue;
                    Type et = e.GetType();
                    if (!et.IsValueType) { stack.Push(new KeyValuePair<object, string>(e, oElem)); continue; }
                    // KeyValuePair<K,V> (structure) : on lit Key/Value par leurs propriétés
                    if (et.IsGenericType && et.Name.StartsWith("KeyValuePair"))
                    {
                        if (et != kvType) { kvType = et; pk = et.GetProperty("Key"); pv = et.GetProperty("Value"); }
                        object k = pk.GetValue(e, null), v = pv.GetValue(e, null);
                        if (k != null && !k.GetType().IsValueType) stack.Push(new KeyValuePair<object, string>(k, oKey));
                        if (v != null && !v.GetType().IsValueType) stack.Push(new KeyValuePair<object, string>(v, oVal));
                    }
                }
            }
            catch { }
        }

        static readonly Dictionary<FieldInfo, string> _labels = new Dictionary<FieldInfo, string>();
        static string Label(Type owner, FieldInfo f)
        {
            string l;
            if (!_labels.TryGetValue(f, out l)) { l = Name(f.DeclaringType ?? owner) + "." + f.Name; _labels[f] = l; }
            return l;
        }

        static FieldInfo[] FieldsOf(Type t)
        {
            FieldInfo[] r;
            if (_fields.TryGetValue(t, out r)) return r;
            var l = new List<FieldInfo>();
            for (Type c = t; c != null && c != typeof(object) && c != typeof(MonoBehaviour) && c != typeof(Component) && c != typeof(UnityEngine.Object); c = c.BaseType)
            {
                FieldInfo[] fs; try { fs = c.GetFields(Inst); } catch { continue; }
                foreach (FieldInfo f in fs)
                {
                    Type ft = f.FieldType;
                    if (ft.IsPrimitive || ft.IsEnum || ft.IsValueType) continue; // structures : non lues (risque Mono)
                    if (!Safe(f)) continue;
                    l.Add(f);
                }
            }
            r = l.ToArray();
            _fields[t] = r;
            return r;
        }

        static bool Safe(FieldInfo f)
        {
            try
            {
                Type ft = f.FieldType;
                if (ft.IsPointer || ft.IsByRef || ft == typeof(IntPtr) || ft == typeof(UIntPtr)) return false;
                if (ft.ContainsGenericParameters || f.DeclaringType == null || f.DeclaringType.ContainsGenericParameters) return false;
                if (f.IsStatic && (f.IsDefined(typeof(ThreadStaticAttribute), false) || f.DeclaringType.IsValueType)) return false;
                if (ft.IsValueType) return false;
                string n = ft.FullName ?? "";
                if (n.StartsWith("System.Reflection") || n.StartsWith("System.Threading") || n.StartsWith("Mono.")) return false;
                return true;
            }
            catch { return false; }
        }

        static long SizeOf(Type t)
        {
            try { return System.Runtime.InteropServices.Marshal.SizeOf(t); } catch { return 16; }
        }

        static string Name(Type t)
        {
            if (t.IsArray) return Name(t.GetElementType()) + "[]";
            if (!t.IsGenericType) return t.Name;
            var args = t.GetGenericArguments();
            var parts = new string[args.Length];
            for (int i = 0; i < args.Length; i++) parts[i] = Name(args[i]);
            string n = t.Name; int k = n.IndexOf('`');
            return (k > 0 ? n.Substring(0, k) : n) + "<" + string.Join(",", parts) + ">";
        }
    }
}

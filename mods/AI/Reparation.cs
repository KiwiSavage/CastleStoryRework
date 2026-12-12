// Réparation sur toute la carte : une tâche « Réparation » du jeu répare tous les blocs abîmés, où qu'ils soient.
//
// Jeu d'origine : RepairGoalProvider.OnDataChange → SetVolume(Bounds) : la tâche parcourt TOUTES les cases de sa zone
// (cube autour de la balise) pour trouver les briques abîmées ; RepairProject.IsInRange limite aux mêmes bornes.
// Ici : SetVolume reçoit une énumération paresseuse des positions de BlockEngine.BlockTracker.DamagedBlocks (la liste
// des briques abîmées tenue par le jeu), réévaluée à chaque tour de la boucle du jeu ; IsInRange renvoie vrai.
// Coût : proportionnel au nombre de briques abîmées, pas à la taille de la carte.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Brix.Engine;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Reparation
    {
        static PropertyInfo _engineInstance, _tracker, _position;
        static FieldInfo _damaged, _changed;
        static MethodInfo _setVolume, _startUpdate;
        static bool _ready;

        internal static void Init(Harmony h)
        {
            Type rgp = AccessTools.TypeByName("Brix.Game.AI.RepairGoalProvider");
            Type rp = AccessTools.TypeByName("Brix.Game.AI.RepairProject");
            Type be = AccessTools.TypeByName("Brix.Engine.Blocks.BlockEngine");
            Type single = AccessTools.TypeByName("Brix.Components.BrixSingleton`1");
            if (rgp == null || rp == null || be == null || single == null) throw new Exception("types de réparation introuvables");
            _engineInstance = single.MakeGenericType(be).GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
            _tracker = AccessTools.Property(be, "BlockTracker");
            _setVolume = AccessTools.Method(rgp, "SetVolume");
            _startUpdate = AccessTools.Method(rgp, "StartUpdate");
            _changed = AccessTools.Field(rgp, "Changed");
            if (_engineInstance == null || _tracker == null || _setVolume == null || _startUpdate == null)
                throw new Exception("membres de réparation introuvables");
            Type param = _setVolume.GetParameters()[0].ParameterType;
            if (!param.IsAssignableFrom(typeof(DamagedVolume)))
                throw new Exception("SetVolume attend " + param.Name);
            h.Patch(AccessTools.Method(rgp, "OnDataChange"), prefix: new HarmonyMethod(typeof(Reparation).GetMethod("OnDataChangePrefix")));
            h.Patch(AccessTools.Method(rp, "IsInRange"), prefix: new HarmonyMethod(typeof(Reparation).GetMethod("IsInRangePrefix")));
            _ready = true;
        }

        public static bool OnDataChangePrefix(object __instance)
        {
            if (!_ready || !Plugin.RepairWholeMap.Value) return true;
            try
            {
                _setVolume.Invoke(__instance, new object[] { new DamagedVolume() });
                _startUpdate.Invoke(__instance, null);
                object sig = _changed == null ? null : _changed.GetValue(__instance);
                if (sig != null) AccessTools.Method(sig.GetType(), "Invoke", Type.EmptyTypes)?.Invoke(sig, null);
                return false;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Réparation] " + e.Message + " (zone d'origine conservée)");
                return true;
            }
        }

        public static bool IsInRangePrefix(ref bool __result)
        {
            if (!_ready || !Plugin.RepairWholeMap.Value) return true;
            __result = true;
            return false;
        }

        // Volume « toute la carte » dont les cases sont les briques abîmées, relues à chaque parcours
        // (la boucle du jeu appelle GetEnumerator à chaque tour : les nouveaux dégâts sont pris en compte).
        class DamagedVolume : IVoxelVolume
        {
            static readonly VoxelBounds Huge = new VoxelBounds(new XYZ(-100000, -100000, -100000), new XYZ(100000, 100000, 100000));
            public IEnumerable<XYZ> Voxels { get { return Snapshot(); } }
            public IEnumerable<Brix.Engine.Volumes.VoxelSurfaceElement> Surface { get { return new Brix.Engine.Volumes.VoxelSurfaceElement[0]; } }
            public VoxelBounds Bounds { get { return Huge; } }
            public VoxelBounds MinimalBounds { get { return Huge; } }
            public Bounds VectorBounds { get { return new Bounds(Vector3.zero, Vector3.one * 200000f); } }
            public bool Contains(XYZ p) { return true; }
            public IEnumerator<XYZ> GetEnumerator() { return Snapshot().GetEnumerator(); }
            IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
        }

        static List<XYZ> Snapshot()
        {
            var list = new List<XYZ>();
            try
            {
                object engine = _engineInstance.GetValue(null, null);
                object tracker = engine == null ? null : _tracker.GetValue(engine, null);
                if (tracker == null) return list;
                if (_damaged == null) _damaged = AccessTools.Field(tracker.GetType(), "DamagedBlocks");
                IEnumerable blocks = _damaged == null ? null : _damaged.GetValue(tracker) as IEnumerable;
                if (blocks == null) return list;
                foreach (object bd in blocks)
                {
                    if (bd == null) continue;
                    if (_position == null) _position = AccessTools.Property(bd.GetType(), "Position");
                    object pos = _position == null ? null : _position.GetValue(bd, null);
                    if (pos is XYZ) list.Add((XYZ)pos);
                    else if (pos is Vector3) list.Add(XYZ.FromVector3((Vector3)pos));
                }
            }
            catch { }
            return list;
        }
    }
}

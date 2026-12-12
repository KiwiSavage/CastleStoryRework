// Ramassage : ne prendre que ce qu'il manque au bloc.
//
// Jeu d'origine : pour un bloc, BuildGoal.GetWorkNode appelle PickUpNode.FindAndPickUp(ouvrier, récepteur du bloc, 20)
// → l'ouvrier prend jusqu'à 20 objets (tout ce qu'il peut porter) quel que soit le besoin du bloc. Ex. : 2 planches
// manquantes, il en prend 3, puis va ranger la 3e.
// Ici : prefix sur FindAndPickUp(…, Recepteur, int) pour retenir le récepteur visé, puis prefix sur
// NodeFindAndPickUp(ouvrier, quantité, objet trouvé), appelé juste après, qui ramène la quantité à la place
// encore libre du bloc pour ce type d'objet (Recepteur.CurrentCapacity).
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.External.Factories;
using Brix.Game.AI;
using Brix.Game.Semantique;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Ramassage
    {
        static Recepteur _target;
        static Labor _labor;
        static int _limited, _forNeighbours;
        static float _nextReport;

        internal static MethodInfo FindOverload()
        {
            Type t = AccessTools.TypeByName("Brix.Game.AI.Nodes.PickUpNode");
            if (t == null) return null;
            foreach (MethodInfo m in t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
            {
                if (m.Name != "FindAndPickUp") continue;
                ParameterInfo[] p = m.GetParameters();
                if (p.Length == 3 && p[1].ParameterType == typeof(Recepteur) && p[2].ParameterType == typeof(int)) return m;
            }
            return null;
        }

        internal static MethodInfo NodeMethod()
        {
            Type t = AccessTools.TypeByName("Brix.Game.AI.Nodes.PickUpNode");
            return t == null ? null : AccessTools.Method(t, "NodeFindAndPickUp");
        }

        public static void FindPrefix(Labor __0, Recepteur __1) { _labor = __0; _target = __1; }
        public static void FindPostfix() { _target = null; _labor = null; }

        // Place encore libre d'un récepteur pour un type d'objet (-1 si le type n'y figure pas).
        static int NeedOf(Recepteur r, Factory.AssetKey key)
        {
            if (r == null) return -1;
            int need = 0; bool matched = false;
            foreach (Ressource res in r.CurrentCapacity.GetRessources().ToList())
            {
                Factory.AssetKey rk = Description.RepresentativeOf(res);
                if (Factory.AssetKey.IsNullOrEmpty(rk) || rk != key) continue;
                matched = true;
                need += res.quantifiable.valeur;
            }
            return matched ? need : -1;
        }

        // Besoin des blocs voisins du même chantier (même matériau, pas déjà pris par un autre ouvrier),
        // du plus proche au plus loin, limité à BlocsVoisinsEnPlus blocs dans RayonBlocsVoisins cases.
        static readonly List<KeyValuePair<float, int>> _near = new List<KeyValuePair<float, int>>();
        static int NeighbourNeed(Factory.AssetKey key)
        {
            int maxBlocks = Plugin.ExtraNeighbourBlocks.Value;
            float radius = Plugin.ExtraNeighbourRadius.Value;
            if (maxBlocks <= 0 || radius <= 0f || _target == null) return 0;
            BuildGoal own = _target.GetComponent<BuildGoal>() ?? _target.GetComponentInParent<BuildGoal>();
            if (own == null || own.Provider == null || own.Provider.TrackedBlueprints == null) return 0;
            Vector3 c = own.transform.position;
            _near.Clear();
            foreach (var bp in own.Provider.TrackedBlueprints)
            {
                if (bp == null) continue;
                BuildGoal g = bp.GetComponent<BuildGoal>();
                if (g == null || g == own || g.IsAnti) continue;
                float d = Vector3.Distance(c, g.transform.position);
                if (d > radius) continue;
                if (_labor != null && g.HasOtherWorkerAssigned(_labor)) continue;
                int n = NeedOf(g.recepteur, key);
                if (n > 0) _near.Add(new KeyValuePair<float, int>(d, n));
            }
            _near.Sort((a, b) => a.Key.CompareTo(b.Key));
            int extra = 0;
            for (int i = 0; i < _near.Count && i < maxBlocks; i++) extra += _near[i].Value;
            return extra;
        }

        // NodeFindAndPickUp(Labor labor, int count, GameObject found)
        public static void NodePrefix(ref int __1, GameObject __2)
        {
            if (!Plugin.TakeOnlyNeeded.Value || _target == null || __2 == null || __1 <= 1) return;
            try
            {
                FactoryImprint fi = __2.GetComponent<FactoryImprint>();
                if (fi == null) return;
                Factory.AssetKey key = fi.AssetKey;
                int need = NeedOf(_target, key);
                bool matched = need >= 0;
                if (matched && need > 0) { int extra = NeighbourNeed(key); if (extra > 0) { need += extra; _forNeighbours++; } }
                if (!matched || need <= 0 || need >= __1) return;
                _limited++;
                __1 = need;
            }
            catch { }
            Report();
        }

        static void Report()
        {
            float now = Time.time;
            if (now < _nextReport) return;
            _nextReport = now + 60f;
            if (_limited > 0 || _forNeighbours > 0)
                Plugin.Log.LogInfo("[Ramassage] dernière minute : " + _limited + " prise(s) limitée(s) au besoin, dont " + _forNeighbours +
                                   " avec de quoi servir aussi les blocs voisins.");
            _limited = 0; _forNeighbours = 0;
        }
    }
}

// Démolition remboursée : quand le JOUEUR fait démolir une structure (plan de démolition / « anti-blueprint »),
// son contenu stocké tombe au sol et 100 % de ses matériaux de construction sont rendus.
//
// Jeu d'origine : Blueprint.MorphToObject (démolition) libère l'objet (ObjectPoolSingleton.Release) ; à la
// libération, Recepteur.Wipe détruit le contenu stocké ; aucun matériau n'est rendu.
//
// Fonctionnement :
// 1. Marquage des structures visées, avec la même règle que le jeu :
//    - BuildGoal.AntiBlueprintNode : volume « MovableVolume » occupant la case du plan de démolition ;
//    - Blueprint.MorphToObject (si IsAnti) : volumes occupant les cases du plan.
// 2. Juste avant la libération d'une structure marquée (ObjectPoolSingleton.GameObjectBeforeReleasedSignal,
//    le contenu est encore là) : Recepteur.DropAll() + apparition des matériaux du plan d'origine
//    (capacité du Recepteur du plan dont BlueprintResult = la structure).
// Les structures détruites par des ennemis ou des catapultes ne sont PAS concernées. Les blocs/murs non plus.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Engine;
using Brix.External.Factories;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Game.Components.Volumes;
using Brix.Game.Semantique;
using Brix.Lifecycle.Pooling;
using UnityEngine;
using UnityEngine.Networking;

namespace CastleStoryRework.AI
{
    public static class Demolition
    {
        static readonly HashSet<int> _marked = new HashSet<int>();
        static Dictionary<Factory.AssetKey, List<KeyValuePair<Factory.AssetKey, int>>> _costs;
        static IObjectPoolSingleton _connectedTo;

        static void EnsureConnected()
        {
            IObjectPoolSingleton pool = ObjectPoolSingleton.Instance;
            if (pool == null || ReferenceEquals(pool, _connectedTo)) return;
            pool.GameObjectBeforeReleasedSignal.Connect(OnBeforeRelease);
            _connectedTo = pool;
        }

        static void Mark(GameObject go)
        {
            if (go == null) return;
            EnsureConnected();
            _marked.Add(go.GetInstanceID());
        }

        // --- Patchs Harmony (enregistrés par Plugin.Awake) ------------------------------------------

        public static void AntiBlueprintNodePostfix(BuildGoal __instance)
        {
            try
            {
                if (!Plugin.DemolitionRefund.Value || __instance == null) return;
                object voxel = Member(__instance, "voxel");
                object pos = voxel == null ? null : Member(voxel, "position");
                if (!(pos is XYZ)) return;
                foreach (IVolume item in VolumeRegistry.VolumesWithPropertyAt((XYZ)pos, VProperty.occupy))
                    if (item is MovableVolume) Mark(item.GameObject);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Démolition] marquage : " + e.Message); }
        }

        public static void MorphToObjectPrefix(Blueprint __instance)
        {
            try
            {
                if (!Plugin.DemolitionRefund.Value || __instance == null || !__instance.IsAnti) return;
                IVolume v = __instance.GetComponent<IVolume>();
                if (v == null) return;
                foreach (IVolume item in VolumeRegistry.VolumesWithPropertyAt(v.blueprint, VProperty.occupy))
                    if (item != null && item.GameObject != null) Mark(item.GameObject);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Démolition] fin du plan : " + e.Message); }
        }

        // --- Remboursement ----------------------------------------------------------------------------

        static void OnBeforeRelease(Factory.AssetKey key, GameObject go)
        {
            if (go == null || !_marked.Remove(go.GetInstanceID())) return;
            if (!NetworkServer.active) return; // seul l'hôte crée les objets
            try { Refund(key, go); }
            catch (Exception e) { Plugin.Log.LogWarning("[Démolition] remboursement : " + e.Message); }
        }

        static void Refund(Factory.AssetKey key, GameObject go)
        {
            // Liste de ce qu'il faut faire apparaître : contenu stocké + coût de construction.
            // (Recepteur.DropAll ne fait que déplacer les objets ; l'opération se termine plus tard, après la
            //  destruction de la structure, qui efface alors le contenu. On recrée donc des copies neuves.)
            var toSpawn = new List<KeyValuePair<Factory.AssetKey, int>>();
            int contentCount = 0;
            Recepteur r = go.GetComponent<Recepteur>();
            if (r != null && !r.IsEmpty())
            {
                foreach (var d in r.StoredItems)
                {
                    if (d == null || Factory.AssetKey.IsNullOrEmpty(d.AssetKey)) continue;
                    toSpawn.Add(new KeyValuePair<Factory.AssetKey, int>(d.AssetKey, 1));
                    contentCount++;
                }
            }
            List<KeyValuePair<Factory.AssetKey, int>> cost = CostOf(key);
            if (cost != null) toSpawn.AddRange(cost);

            var spawned = new List<GameObject>();
            var counts = new Dictionary<string, int>();
            Vector3 center = go.transform.position;
            foreach (KeyValuePair<Factory.AssetKey, int> c in toSpawn)
            {
                for (int i = 0; i < c.Value; i++)
                {
                    GameObject g = ObjectPoolSingleton.Request_Unsafe(c.Key, center, Quaternion.identity, true);
                    if (g == null) continue;
                    NetworkServer.Spawn(g, c.Key.AssetId);
                    spawned.Add(g);
                    int n; counts.TryGetValue(c.Key.Name, out n); counts[c.Key.Name] = n + 1;
                }
            }
            if (spawned.Count > 0)
            {
                Vector3 drop = VolumeRegistry.ClosestAvailableDropPosition(go.transform, spawned.Count, spawned[0]);
                if (drop != Vector3.zero) center = drop;
                Recepteur.ScatterObjects(spawned, center);
            }
            var summary = new System.Text.StringBuilder();
            foreach (KeyValuePair<string, int> kv in counts) summary.Append(kv.Key).Append(" x").Append(kv.Value).Append(' ');
            Plugin.Log.LogInfo(string.Format("[Démolition] {0} : {1} objet(s) stocké(s), coût {2} ; rendu au sol : {3}",
                key == null ? go.name : key.Name, contentCount, cost == null ? "inconnu" : "connu",
                summary.Length > 0 ? summary.ToString().Trim() : "rien"));
        }

        // Coût d'une structure = capacité (ressources) du plan dont le résultat est cette structure.
        static List<KeyValuePair<Factory.AssetKey, int>> CostOf(Factory.AssetKey result)
        {
            if (result == null) return null;
            if (_costs == null) BuildCostTable();
            List<KeyValuePair<Factory.AssetKey, int>> list;
            return _costs.TryGetValue(result, out list) ? list : null;
        }

        static void BuildCostTable()
        {
            _costs = new Dictionary<Factory.AssetKey, List<KeyValuePair<Factory.AssetKey, int>>>();
            Factory f = Factory.GetFactory("Blueprints");
            if (f == null) { Plugin.Log.LogWarning("[Démolition] fabrique « Blueprints » introuvable."); return; }
            foreach (Factory.AssetKey bk in f.AssetKeys)
            {
                try
                {
                    GameObject prefab = Factory.Peek(bk);
                    if (prefab == null) continue;
                    Blueprint bp = prefab.GetComponent<Blueprint>();
                    Recepteur rec = prefab.GetComponent<Recepteur>();
                    if (bp == null || rec == null || Factory.AssetKey.IsNullOrEmpty(bp.BlueprintResult)) continue;
                    if (_costs.ContainsKey(bp.BlueprintResult)) continue;
                    var list = new List<KeyValuePair<Factory.AssetKey, int>>();
                    foreach (Ressource res in rec.BaseCapacity.GetRessources().ToList())
                    {
                        int q = res.quantifiable.valeur;
                        if (q <= 0) continue;
                        Factory.AssetKey rk = Description.RepresentativeOf(res);
                        if (Factory.AssetKey.IsNullOrEmpty(rk)) continue;
                        list.Add(new KeyValuePair<Factory.AssetKey, int>(rk, q));
                    }
                    _costs[bp.BlueprintResult] = list;
                }
                catch { }
            }
            Plugin.Log.LogInfo("[Démolition] coûts de construction connus pour " + _costs.Count + " types de structures.");
        }

        static object Member(object o, string name)
        {
            const BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            for (Type t = o.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo fi = t.GetField(name, f | BindingFlags.DeclaredOnly);
                if (fi != null) return fi.GetValue(o);
                PropertyInfo pi = t.GetProperty(name, f | BindingFlags.DeclaredOnly);
                if (pi != null && pi.GetIndexParameters().Length == 0) return pi.GetValue(o, null);
            }
            return null;
        }
    }
}

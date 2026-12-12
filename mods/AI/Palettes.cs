// Palettes réservées (« n'accepter que… ») : le réglage du jeu est bien appliqué (Recepteur.MakeExclusive → la palette
// refuse les autres ressources), mais il est purement PASSIF :
//   - ce qui est déjà sur la palette et n'est pas la ressource demandée y reste ; une palette ne contenant qu'un seul type
//     de ressource, elle est alors bloquée (capacité 0) tant qu'on ne la vide pas ;
//   - la ressource demandée n'arrive que si quelqu'un la récolte / la transporte par hasard ; personne ne va la chercher
//     sur les autres palettes.
// Ici, un OUVRIER inactif (même mécanisme que le regroupement des râteliers, appelé depuis IdleProject._GetInstruction) :
//   1. retire d'une palette réservée ce qui n'est pas la ressource demandée (il le range ensuite ailleurs, comme d'habitude) ;
//   2. remplit la palette réservée avec la ressource demandée prise sur une palette NON réservée (la moins remplie d'abord).
// Journal : chaque réservation est notée (« [Palettes] … n'accepte plus que … »).
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.External.Factories;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Game.Semantique;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Palettes
    {
        class Move { public GameObject item; public Recepteur from, to; public Labor worker; public float since; }

        static readonly List<Move> _moves = new List<Move>();
        static float _nextPlan, _nextReport;
        static int _evicted, _filled, _failed;
        static MethodInfo _principaleOf, _varSet;

        // ---------------------------------------------------------------- journal des réservations
        public static void MakeExclusivePostfix(Recepteur __instance)
        {
            try
            {
                if (!IsPallet(__instance)) return;
                Plugin.Log.LogInfo("[Palettes] " + __instance.gameObject.name + " n'accepte plus que : " + Name(Exclusive(__instance)) +
                                   " (contenu : " + __instance.ContentDescription + ", place restante : " + __instance.CurrentCapacity + ").");
            }
            catch { }
        }

        // ---------------------------------------------------------------- outils
        static bool IsPallet(Recepteur r)
        {
            if (r == null) return false;
            try { Factory.AssetKey k = r.AssetKey; return k != null && k.Name == "Palette"; }
            catch { return r.gameObject.name.StartsWith("Palette"); }
        }

        static object Exclusive(Recepteur r)
        {
            try { return Traverse.Create(r).Property("ExclusiveRessource").GetValue(); } catch { return null; }
        }

        static string Name(object adj) { return adj == null ? "rien" : adj.ToString(); }

        static object Principale(GameObject item)
        {
            if (_principaleOf == null)
                foreach (MethodInfo m in typeof(Apparence).GetMethods(BindingFlags.Static | BindingFlags.Public))
                    if (m.Name == "PrincipaleOf" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(GameObject)) { _principaleOf = m; break; }
            return _principaleOf == null ? null : _principaleOf.Invoke(null, new object[] { item });
        }

        static bool Same(object a, object b) { return a != null && b != null && (ReferenceEquals(a, b) || a.Equals(b) || a.ToString() == b.ToString()); }

        static List<GameObject> Items(Recepteur r)
        {
            try { return r.StoredGameObjectsSlinq.ToList(); } catch { return new List<GameObject>(); }
        }

        static bool Planned(GameObject item) { return _moves.Exists(m => m.item == item); }

        // ---------------------------------------------------------------- plan (toutes les 3 s)
        static void Plan()
        {
            _moves.RemoveAll(m => m.item == null || Time.time - m.since > 90f);
            if (_moves.Count >= 6) return;
            var pallets = new List<Recepteur>();
            foreach (Recepteur r in UnityEngine.Object.FindObjectsOfType<Recepteur>())
                if (IsPallet(r)) pallets.Add(r);
            if (pallets.Count == 0) return;

            foreach (Recepteur ex in pallets)
            {
                object want = Exclusive(ex);
                if (want == null) continue;
                // 1. retirer ce qui n'est pas la ressource demandée
                foreach (GameObject item in Items(ex))
                {
                    if (_moves.Count >= 6) return;
                    if (item == null || Planned(item) || Same(Principale(item), want)) continue;
                    GameObject it = item;
                    if (!pallets.Exists(p => p != ex && p.faction == ex.faction && p.HasRoomFor(it))) continue;   // nulle part où le mettre
                    _moves.Add(new Move { item = item, from = ex, to = null, since = Time.time });
                }
                // 2. remplir avec la ressource demandée prise sur les palettes non réservées
                int inFlight = _moves.FindAll(m => m.to == ex).Count;
                var sources = pallets.FindAll(p => p != ex && Exclusive(p) == null && p.faction == ex.faction);
                sources.Sort((a, b) => Items(a).Count.CompareTo(Items(b).Count));
                foreach (Recepteur src in sources)
                    foreach (GameObject item in Items(src))
                    {
                        if (_moves.Count >= 6 || inFlight >= 3) goto next;
                        if (item == null || Planned(item) || !Same(Principale(item), want)) continue;
                        if (!ex.HasRoomFor(item)) goto next;   // pleine, ou encore occupée par autre chose (étape 1 d'abord)
                        _moves.Add(new Move { item = item, from = src, to = ex, since = Time.time });
                        inFlight++;
                    }
                next:;
            }
        }

        // Appelé au début de Livraison.IdleGetInstructionPrefix, après les râteliers. true = une consigne a été donnée.
        internal static bool TryGiveJob(Labor labor, object result)
        {
            if (!Plugin.ReservedPallets.Value || labor == null || result == null) return false;
            float now = Time.time;
            if (now >= _nextPlan) { _nextPlan = now + 3f; try { Plan(); } catch (Exception e) { Plugin.Log.LogWarning("[Palettes] " + e.Message); } }
            if (_moves.Count == 0) return false;
            Report();
            try
            {
                Move mine = _moves.Find(m => m.worker == labor);
                if (mine != null)
                {
                    // l'objet ramassé peut changer d'identité (ressources empilées) : on vérifie ce que l'ouvrier porte
                    bool loaded = labor.recepteur != null && !labor.recepteur.IsEmpty();
                    _moves.Remove(mine);
                    if (!loaded) { _failed++; return false; }
                    if (mine.to == null) { _evicted++; return false; }   // retiré : le jeu le range ailleurs (la palette le refuse)
                    if (labor.recepteur.FirstThatFitsIn(mine.to) == null) { _failed++; return false; }
                    _filled++;
                    return SetPackage(result, Order.Package.OfGameComponent(Order.Transfer.GoStoreInto, (GameComponent)mine.to, Labor.DecisionSource.Project));
                }
                if (labor.recepteur == null || !labor.recepteur.IsEmpty()) return false;
                if (labor.Profession == null || !labor.Profession.IsWorker()) return false;
                Move next = _moves.Find(m => m.worker == null && m.item != null && m.from != null && m.from.faction == labor.faction);
                if (next == null) return false;
                next.worker = labor; next.since = now;
                return SetPackage(result, Order.Package.OfGameObject(Order.Transfer.GoPickUpOne, next.item, Labor.DecisionSource.Project));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Palettes] " + e.Message); return false; }
        }

        static bool SetPackage(object var, object package)
        {
            if (package == null) return false;
            if (_varSet == null)
                foreach (MethodInfo m in var.GetType().GetMethods())
                    if (m.Name == "Set" && m.GetParameters().Length == 1) { _varSet = m; break; }
            if (_varSet == null) return false;
            _varSet.Invoke(var, new[] { package });
            return true;
        }

        static void Report()
        {
            float now = Time.time;
            if (now < _nextReport) return;
            _nextReport = now + 60f;
            if (_evicted + _filled + _failed == 0) return;
            Plugin.Log.LogInfo("[Palettes] dernière minute : " + _filled + " apporté(s) sur une palette réservée, " + _evicted +
                               " retiré(s), " + _failed + " abandon(s), " + _moves.Count + " en attente.");
            _evicted = 0; _filled = 0; _failed = 0;
        }
    }
}

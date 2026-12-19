// Rateliers : quand un soldat ne trouve plus de râtelier avec la place pour TOUT son équipement (arme + accessoire +
// chapeau), un ouvrier inactif regroupe les râteliers pour en libérer un.
//
// - Détection : Knowledge.ClosestToolRackWithSpace renvoie null (postfix dans Rangement) → demande en attente 2 min.
// - Plan (toutes les 3 s) : « donneur » = râtelier le moins rempli (non vide) dont chaque objet peut aller dans un autre
//   râtelier au moins aussi rempli (Recepteur.HasRoomFor, qui applique les règles d'exclusivité du jeu). Une fois
//   vidé, il peut recevoir un kit complet.
// - Exécution : dans IdleProject._GetInstruction (appelé pour les Bricktrons inactifs), un OUVRIER les mains vides reçoit
//   Order.Transfer.GoPickUpOne(objet) ; au tour suivant, les mains pleines, Order.Transfer.GoStoreInto(râtelier cible).
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Game.Semantique;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Rateliers
    {
        class Move { public GameObject item; public ToolRack from, to; public Labor worker; public float since; public bool picked; }

        static float _kitWaitingUntil = -1f;
        static float _nextPlan;
        static readonly List<Move> _moves = new List<Move>();
        static int _done, _failed;
        static float _nextReport;
        static MethodInfo _varSet;

        static int _noRackCalls, _planFailures;
        static float _nextFailLog;
        internal static void KitHasNoRack()
        {
            if (Time.time > _kitWaitingUntil) Plugin.Log.LogInfo("[Râteliers] un soldat ne trouve pas de râtelier avec la place pour tout son équipement.");
            _kitWaitingUntil = Time.time + 120f;
            _noRackCalls++;
        }

        /// <summary>Point d'extension : un râtelier qui contient un de ces objets n'est ni vidé ni rempli par le regroupement
        /// (Magique : pièces du kit de mage, qu'un regroupement séparait sur des râteliers d'artificier).</summary>
        public static readonly List<Func<GameObject, bool>> ObjetsFixes = new List<Func<GameObject, bool>>();

        /// <summary>Point d'extension : objets de râtelier hors du kit ordinaire (arme, accessoire, chapeau d'une même classe).
        /// Les plugins de contenu qui recalculent <c>ToolRack.GetKit</c> / <c>HasFullKit</c> les ignorent tous de la même façon
        /// (Magique : pièces du kit de mage, clones de l'artificier ; Logistique : calcul du kit sans la trousse).</summary>
        public static readonly List<Func<GameObject, bool>> HorsKit = new List<Func<GameObject, bool>>();

        /// <summary>true si un plugin a déclaré cet objet hors du kit ordinaire ; une erreur d'un délégué est ignorée.</summary>
        public static bool EstHorsKit(GameObject go)
        {
            if (go == null) return false;
            for (int i = 0; i < HorsKit.Count; i++)
            {
                try { if (HorsKit[i](go)) return true; }
                catch { }
            }
            return false;
        }

        static bool Fixe(ToolRack r)
        {
            if (ObjetsFixes.Count == 0) return false;
            foreach (GameObject go in r.recepteur.StoredGameObjectsSlinq.ToList())
                for (int i = 0; i < ObjetsFixes.Count; i++)
                    if (ObjetsFixes[i](go)) return true;
            return false;
        }

        static int Count(ToolRack r)
        {
            ToolRack.KitCount k = ToolRack.KitCount.FromDescription(r.recepteur.ContentDescription);
            return k.Weapon + k.Prop + k.Hat;
        }

        static string _lastFail = "";
        static void Plan()
        {
            _moves.RemoveAll(m => m.item == null || Time.time - m.since > 90f);
            if (_moves.Count > 0) return;
            bool urgent = Time.time <= _kitWaitingUntil;
            if (!urgent && !Plugin.RackTidyAlways.Value) return;
            ToolRack[] racks = UnityEngine.Object.FindObjectsOfType<ToolRack>();
            if (racks.Length < 2) return;
            var sorted = new List<ToolRack>();
            var fixes = new HashSet<ToolRack>();
            foreach (ToolRack r in racks)
            {
                if (r == null || r.recepteur == null || r.recepteur.IsEmpty()) continue;
                if (Fixe(r)) { fixes.Add(r); continue; }
                sorted.Add(r);
            }
            sorted.Sort((a, b) => Count(a).CompareTo(Count(b)));
            foreach (ToolRack donor in sorted)
            {
                if (!urgent && Count(donor) > 6) break;    // rangement de fond : seulement les râteliers à moins de moitié pleins
                var plan = new List<Move>();
                bool ok = true;
                var virtualAdds = new Dictionary<ToolRack, int>();
                int donorCount = Count(donor);
                foreach (GameObject item in donor.recepteur.StoredGameObjectsSlinq.ToList())
                {
                    ToolRack best = null; int bestCount = -1;
                    foreach (ToolRack r in racks)
                    {
                        if (r == null || r == donor || r.faction != donor.faction || r.recepteur == null || fixes.Contains(r)) continue;
                        int c = Count(r);
                        int extra; virtualAdds.TryGetValue(r, out extra);
                        if (c < donorCount || c + extra >= 12) continue;           // 12 places (4 armes, 4 accessoires, 4 chapeaux)
                        if (!r.recepteur.HasRoomFor(item)) continue;
                        if (c > bestCount) { bestCount = c; best = r; }
                    }
                    if (best == null) { ok = false; _lastFail = "aucun autre râtelier n'accepte " + item.name; break; }
                    int prev; virtualAdds.TryGetValue(best, out prev);
                    virtualAdds[best] = prev + 1;
                    plan.Add(new Move { item = item, from = donor, to = best, since = Time.time });
                }
                if (ok && plan.Count > 0)
                {
                    _moves.AddRange(plan);
                    Plugin.Log.LogInfo("[Râteliers] regroupement prévu : " + plan.Count + " objet(s) du râtelier le moins rempli (" + donorCount + " objet(s)).");
                    return;
                }
            }
            _planFailures++;
            if (urgent && Time.time >= _nextFailLog)
            {
                _nextFailLog = Time.time + 30f;
                Plugin.Log.LogInfo("[Râteliers] aucun regroupement possible (" + racks.Length + " râtelier(s), " + sorted.Count + " non vide(s)) : " + _lastFail + ".");
            }
        }

        // Appelé au début de Livraison.IdleGetInstructionPrefix. true = une consigne a été donnée.
        internal static bool TryGiveJob(Labor labor, object result)
        {
            if (!Plugin.RackConsolidation.Value || labor == null || result == null) return false;
            float now = Time.time;
            if (now >= _nextPlan) { _nextPlan = now + 3f; try { Plan(); } catch (Exception e) { Plugin.Log.LogWarning("[Râteliers] " + e.Message); } }
            if (_moves.Count == 0) return false;
            Report();
            try
            {
                // Étape 2 : ce Bricktron porte l'objet → le ranger dans le râtelier cible.
                Move mine = _moves.Find(m => m.worker == labor);
                if (mine != null)
                {
                    bool carrying = mine.item != null && labor.recepteur != null && !labor.recepteur.IsEmpty() &&
                                    labor.recepteur.StoredGameObjectsSlinq.ToList().Contains(mine.item);
                    if (carrying && mine.to != null)
                    {
                        _moves.Remove(mine);
                        _done++;
                        Report();
                        return SetPackage(result, Order.Package.OfGameComponent(Order.Transfer.GoStoreInto, (GameComponent)mine.to, Labor.DecisionSource.Project));
                    }
                    // revenu inactif sans l'objet : ramassage raté (objet pris par quelqu'un d'autre, inaccessible…)
                    _moves.Remove(mine); _failed++;
                    return false;
                }
                // Étape 1 : un ouvrier inactif, les mains vides, va chercher le prochain objet.
                if (labor.recepteur == null || !labor.recepteur.IsEmpty()) return false;
                if (labor.Profession == null || !labor.Profession.IsWorker()) return false;
                Move next = _moves.Find(m => m.worker == null && m.item != null && m.from != null && m.from.faction == labor.faction);
                if (next == null) return false;
                next.worker = labor; next.since = now; next.picked = true;
                return SetPackage(result, Order.Package.OfGameObject(Order.Transfer.GoPickUpOne, next.item, Labor.DecisionSource.Project));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Râteliers] " + e.Message); return false; }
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
            Plugin.Log.LogInfo("[Râteliers] dernière minute : " + _done + " objet(s) déplacé(s), " + _failed + " abandon(s), " +
                               _noRackCalls + " recherche(s) de râtelier sans résultat, " + _moves.Count + " déplacement(s) en attente.");
            _done = 0; _failed = 0; _noRackCalls = 0;
        }
    }
}

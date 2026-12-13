// Limite de chantiers (« tâches ») : le jeu en autorise 15 (Project.projectCap = 16, tâche Inactif comprise).
//
// Pourquoi on l'atteignait sans comprendre : avec « NouveauChantierAChaqueFois », chaque clic sur Blocs / Structures /
// Blueprints crée un chantier. Le jeu ne supprime un chantier Bâtir vide (BuildProject.CheckForAutoDelete) que s'il n'a
// AUCUN ouvrier assigné, et seulement au moment où on le désélectionne ou où son dernier ouvrier part ; jamais en
// multijoueur quand la faction a plusieurs joueurs. Un chantier terminé (tous ses plans construits) mais qui garde ses
// ouvriers reste donc dans la liste et occupe une place pour rien.
//
// Correctif :
// 1. ménage : un chantier Bâtir sans aucun plan restant, non sélectionné, sans ouvrier affecté, depuis DelaiSecondes,
//    est supprimé (même commande réseau que le bouton Supprimer du jeu). 0.41.1 : un chantier vide qui garde des
//    ouvriers n'est plus supprimé (ses ouvriers repassaient Inactif et le joueur perdait son affectation, alors qu'il
//    allait peut-être y poser de nouveaux plans) ; seul l'hôte fait le ménage (chaque joueur envoyait sa commande) ;
// 2. la limite passe à LimiteChantiers (réglage).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Brix.Game.AI;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;

namespace CastleStoryRework.AI
{
    public class Chantiers : MonoBehaviour
    {
        static FieldInfo _projects, _all, _cap;
        readonly Dictionary<int, float> _emptySince = new Dictionary<int, float>();
        float _next;
        int _appliedCap = -1;

        internal static void Init()
        {
            Type obs = AccessTools.TypeByName("UIGameObserver");
            _projects = obs == null ? null : AccessTools.Field(obs, "projects");
            _cap = AccessTools.Field(typeof(Project), "projectCap");
        }

        void Update()
        {
            if (Time.realtimeSinceStartup < _next) return;
            _next = Time.realtimeSinceStartup + 2f;
            ApplyCap();
            if (Plugin.EmptyProjectDelay.Value > 0f && NetworkServer.active) Cleanup();
        }

        void ApplyCap()
        {
            int want = Plugin.ProjectCap.Value;
            if (want <= 0 || want == _appliedCap || _cap == null) return;
            try
            {
                _cap.SetValue(null, want + 1);   // +1 : la tâche Inactif compte dans la limite du jeu
                _appliedCap = want;
                Plugin.Log.LogInfo("[Chantiers] limite : " + want + " chantiers (jeu d'origine : 15).");
            }
            catch (Exception e) { _appliedCap = want; Plugin.Log.LogWarning("[Chantiers] limite non modifiable : " + e.Message); }
        }

        void Cleanup()
        {
            IEnumerable all = All();
            if (all == null) return;
            float now = Time.realtimeSinceStartup;
            var seen = new HashSet<int>();
            var toDelete = new List<Project>();
            foreach (object o in all)
            {
                BuildProject p = o as BuildProject;
                if (p == null) continue;
                int id = p.GetInstanceID();
                seen.Add(id);
                if (!IsDeletableNow(p)) { _emptySince.Remove(id); continue; }
                float since;
                if (!_emptySince.TryGetValue(id, out since)) { _emptySince[id] = now; continue; }
                if (now - since >= Plugin.EmptyProjectDelay.Value) toDelete.Add(p);
            }
            var stale = new List<int>();
            foreach (int k in _emptySince.Keys) if (!seen.Contains(k)) stale.Add(k);
            foreach (int k in stale) _emptySince.Remove(k);

            foreach (Project p in toDelete)
            {
                try
                {
                    _emptySince.Remove(p.GetInstanceID());
                    Traverse.Create(p).Method("RequestDelete").GetValue();
                    Plugin.Log.LogInfo("[Chantiers] chantier vide supprimé : " + p.name);
                }
                catch (Exception e) { Plugin.Log.LogWarning("[Chantiers] suppression impossible : " + e.Message); }
            }
        }

        static bool IsDeletableNow(BuildProject p)
        {
            try
            {
                var t = Traverse.Create(p);
                object disabled = t.Field("AutoDeleteDisabled").GetValue();
                if (disabled is bool && (bool)disabled) return false;
                if (p.CrewCount() > 0) return false;   // 0.41.1 : ouvriers affectés = chantier gardé
                object sel = t.Field("selection").GetValue() ?? t.Property("selection").GetValue();
                if (sel is bool && (bool)sel) return false;   // en cours d'utilisation (pose de plans)
                object goals = t.Field("goals").GetValue();
                if (goals == null) return false;
                object tracked = Traverse.Create(goals).Property("TrackedBlueprints").GetValue();
                ICollection c = tracked as ICollection;
                if (c != null) return c.Count == 0;
                object cnt = tracked == null ? null : Traverse.Create(tracked).Property("Count").GetValue();
                return cnt is int && (int)cnt == 0;
            }
            catch { return false; }
        }

        static IEnumerable All()
        {
            object projects = _projects == null ? null : _projects.GetValue(null);
            if (projects == null) return null;
            if (_all == null) _all = AccessTools.Field(projects.GetType(), "all");
            return _all == null ? null : _all.GetValue(projects) as IEnumerable;
        }
    }
}

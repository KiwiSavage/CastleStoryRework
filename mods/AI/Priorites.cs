// Raccourcis de priorité : monter / baisser la priorité du chantier sélectionné au clavier.
// Passe par la même commande réseau que les boutons du jeu (UNetGroupe.CallCmdRaisePriority / CallCmdLowerPriority),
// donc fonctionne aussi en multijoueur. Chantier sélectionné = celui de UIGameObserver.projects.all dont
// « selection » est vrai (comme Project.GetSelected côté Lua).
using System;
using System.Collections;
using System.Reflection;
using Brix.Game.AI;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public class Priorites : MonoBehaviour
    {
        static FieldInfo _projects, _all, _localUser;
        static Type _groupe;
        static MethodInfo _raise, _lower;

        internal static void Init()
        {
            Type obs = AccessTools.TypeByName("UIGameObserver");
            _projects = obs == null ? null : AccessTools.Field(obs, "projects");
            Type user = AccessTools.TypeByName("Brix.Game.User");
            _localUser = user == null ? null : AccessTools.Field(user, "LocalUser");
            _groupe = AccessTools.TypeByName("Brix.Game.Network.UNetGroupe");
            if (_groupe != null)
            {
                _raise = AccessTools.Method(_groupe, "CallCmdRaisePriority");
                _lower = AccessTools.Method(_groupe, "CallCmdLowerPriority");
            }
        }

        void Update()
        {
            bool up = Input.GetKeyDown(Plugin.PriorityUpKey.Value), down = Input.GetKeyDown(Plugin.PriorityDownKey.Value);
            if (!up && !down) return;
            try
            {
                Project p = Selected();
                if (p == null) return;
                object lu = _localUser == null ? null : _localUser.GetValue(null);
                Component g = lu is Component ? ((Component)lu).GetComponent(_groupe) : null;
                MethodInfo m = up ? _raise : _lower;
                if (g == null || m == null) return;
                m.Invoke(g, new object[] { p.gameObject });
                Plugin.Log.LogInfo("[Priorités] " + p.name + (up ? " : priorité +" : " : priorité -"));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Priorités] " + e.Message); }
        }

        static Project Selected()
        {
            object projects = _projects == null ? null : _projects.GetValue(null);
            if (projects == null) return null;
            if (_all == null) _all = AccessTools.Field(projects.GetType(), "all");
            IEnumerable all = _all == null ? null : _all.GetValue(projects) as IEnumerable;
            if (all == null) return null;
            foreach (object o in all)
            {
                Project p = o as Project;
                if (p == null || p is IdleProject) continue;   // la tâche Inactif est toujours « sélectionnée » par défaut
                object sel = Traverse.Create(p).Field("selection").GetValue() ?? Traverse.Create(p).Property("selection").GetValue();
                if (sel is bool && (bool)sel) return p;
            }
            return null;
        }
    }
}

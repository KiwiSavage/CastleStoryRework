// Actions de fin d'image protégées (0.41.1) : Neo.UpdateEndOfFrame, la coroutine du jeu qui exécute les actions
// différées par Neo.Relais(action, nom), n'a aucun try/catch. Une seule exception (ex. ItemCounts.GetExistingResource
// sur un affichage détruit dans la même image) l'arrête pour toute la partie : plus aucune action différée ne s'exécute,
// dont la sélection d'un chantier à sa création (UISelectable.OnStartClient) -> panneaux Structures et Blocs fermés.
// Chaque action est donc enveloppée dans un try/catch ; l'exception est notée une fois par nom d'action.
using System;
using System.Collections.Generic;
using HarmonyLib;

namespace CastleStoryRework.AI
{
    public static class RelaisProtege
    {
        static readonly Dictionary<string, int> _erreurs = new Dictionary<string, int>();

        public static bool Patch(Harmony h)
        {
            Type neo = AccessTools.TypeByName("Brix.Engine.Neo");
            var m = neo == null ? null : AccessTools.Method(neo, "Relais", new[] { typeof(Action), typeof(string) });
            if (m == null) { Plugin.Log.LogWarning("[Relais] Neo.Relais(Action, string) introuvable : actions de fin d'image non protégées."); return false; }
            h.Patch(m, prefix: new HarmonyMethod(typeof(RelaisProtege).GetMethod("RelaisPrefix")));
            return true;
        }

        public static void RelaisPrefix(ref Action __0, string __1)
        {
            Action a = __0;
            if (a == null) return;
            string nom = __1;
            __0 = () =>
            {
                try { a(); }
                catch (Exception e)
                {
                    string cle = nom ?? "?";
                    int n;
                    _erreurs.TryGetValue(cle, out n);
                    _erreurs[cle] = ++n;
                    if (n == 1 || n == 10 || n == 100)
                        Plugin.Log.LogWarning("[Relais] exception dans l'action de fin d'image « " + cle + " » (" + n
                            + " fois), ignorée pour que les suivantes s'exécutent : " + e.GetType().Name + " : " + e.Message
                            + (n == 1 ? "\n" + e.StackTrace : ""));
                }
            };
        }
    }
}

// Priorité aux tâches à outil pour les porteurs de trousse (Logistique 0.2.3, 21/12/2026).
// Le jeu trie les projets proposés à un ouvrier dans Labor.RefreshAvailableProjects par score décroissant
// (PriorityInput · PriorityWeights : priorité du joueur ±4 par cran, taille d'équipe, distance…). Un ouvrier qui porte une
// trousse (palier > 0) y ajoute un bonus aux projets qui demandent un outil accéléré par la trousse : abattage et minage
// (récolte d'arbres ou de roches, carrière, tunnel, terrassement) toujours, construction et réparation si
// AccelererConstruction. Le projet oisif, ajouté après le tri par le jeu, reste en dernier. Hôte seulement de fait :
// les décisions de l'IA ne se prennent que chez l'hôte.
using System;
using System.Collections.Generic;
using Brix.Engine.Nature;
using Brix.Game.AI;
using HarmonyLib;

namespace CastleStoryRework.Logistique
{
    public static class PrioriteOutils
    {
        // tableaux réutilisés : la méthode est appelée à chaque recherche de travail de chaque ouvrier
        static IOperable<Labor>[] _projets = new IOperable<Labor>[32];
        static float[] _scores = new float[32];
        static bool _erreurSignalee;

        internal static void Init(Harmony h)
        {
            try
            {
                var m = AccessTools.Method(typeof(Labor), "RefreshAvailableProjects");
                if (m == null) throw new Exception("Labor.RefreshAvailableProjects introuvable");
                h.Patch(m, postfix: new HarmonyMethod(typeof(PrioriteOutils).GetMethod("RefreshAvailableProjectsPostfix")));
                Plugin.Log.LogInfo("Patch OK : outils améliorés (porteurs de trousse : priorité aux tâches à outil)");
            }
            catch (Exception e) { Plugin.Log.LogError("Outils améliorés : patch de la priorité des porteurs de trousse échoué : " + e.Message); }
        }

        /// <summary>Projet dont le travail se fait avec un outil que la trousse accélère.</summary>
        static bool AOutil(IOperable<Labor> p)
        {
            if (p is MineProject || p is TunnelProject || p is LandscapeProject) return true;
            HarvestProject r = p as HarvestProject;
            if (r != null) return (r.AcceptedTypes & ~NatureType.plant) != NatureType.none;   // plantes : à la main
            if (p is BuildProject || p is RepairProject)
                return Plugin.AccelererConstruction != null && Plugin.AccelererConstruction.Value;
            return false;
        }

        public static void RefreshAvailableProjectsPostfix(Labor __instance, List<IOperable<Labor>> projects)
        {
            try
            {
                float bonus = Plugin.PrioriteTachesOutil != null ? Plugin.PrioriteTachesOutil.Value : 0f;
                if (bonus <= 0f || __instance == null || projects == null || projects.Count < 2) return;
                if (!__instance.Autonomy.TakeOrdersFromAnyOperable) return;     // le jeu n'a pas trié : on ne trie pas
                if (OutilsAmeliores.Palier(__instance.toolbag) <= 0) return;   // pas de trousse, réglage Activer, mage…

                int n = projects.Count;
                if (projects[n - 1] is IdleProject) n--;                        // l'oisif reste en dernier
                if (n < 2) return;
                // aucune tâche à outil : rien à changer, sans refaire le calcul des scores du jeu
                bool outil = false;
                for (int i = 0; i < n && !outil; i++) outil = projects[i] != null && AOutil(projects[i]);
                if (!outil) return;
                if (_projets.Length < n) { _projets = new IOperable<Labor>[n * 2]; _scores = new float[n * 2]; }

                bool utile = false;
                for (int i = 0; i < n; i++)
                {
                    IOperable<Labor> p = projects[i];
                    float s = 0f;
                    if (p != null)
                    {
                        s = p.PriorityInput(__instance) * p.PriorityWeights;
                        if (AOutil(p)) { s += bonus; utile = true; }
                    }
                    // tri par insertion stable, décroissant (même ordre que le jeu à score égal)
                    int j = i;
                    while (j > 0 && _scores[j - 1] < s) { _scores[j] = _scores[j - 1]; _projets[j] = _projets[j - 1]; j--; }
                    _scores[j] = s; _projets[j] = p;
                }
                if (utile)
                    for (int i = 0; i < n; i++) projects[i] = _projets[i];
                Array.Clear(_projets, 0, n);   // pas de référence gardée vers des projets détruits
            }
            catch (Exception e)
            {
                if (!_erreurSignalee) Plugin.Log.LogWarning("[Outils] priorité des porteurs de trousse (signalé une fois) : " + e);
                _erreurSignalee = true;
            }
        }
    }
}

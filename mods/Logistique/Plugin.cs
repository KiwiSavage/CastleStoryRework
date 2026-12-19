// CastleStoryRework.Logistique — échelles et brouette (BepInEx 5 + Harmony). Nécessite le plugin IA (Castle Story Rework),
// qui fournit les outils communs (Fabrique, LiensChemin, Icones, Portage, Superpositions).
// Réglages : BepInEx\config\fr.kiwisavage.castlestoryrework.logistique.cfg (repris une fois de l'ancien fichier de l'IA).
using System;
using BepInEx;
using BepInEx.Configuration;
using Brix.Game.AI;
using HarmonyLib;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Logistique
{
    [BepInPlugin(Guid, "Castle Story Rework - Logistique", Version)]
    [BepInDependency(CastleStoryRework.AI.Plugin.Guid, "0.41.3")] // version minimale : une IA 0.40.x contient encore ce contenu (identifiants Csr en double) ; 0.41.1 : correctifs GetGoalCount et Icones ; 0.41.3 : nouveaux GUID, Migration lit aussi la copie des anciens réglages
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "fr.kiwisavage.castlestoryrework.logistique";
        public const string Version = "0.1.2";

        internal static ConfigEntry<bool> LadderEnabled;
        internal static ConfigEntry<float> LadderClimbSpeed;
        internal static ConfigEntry<bool> LadderPassable;
        internal static ConfigEntry<int> SeuilBrouette;
        internal static BepInEx.Logging.ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            Commun.Rapport.Initialiser(this, Logger, "Logistique", Version);
            LadderEnabled = Config.Bind("Echelle", "Activer", true,
                "Ajoute la structure « Échelle » (menu Structures, à poser contre un mur). À côté d'une échelle, " +
                "un Bricktron peut grimper même en portant des matériaux. Jeu d'origine : pas d'échelle. " +
                "Tous les joueurs d'une partie multijoueur doivent avoir le même réglage.");
            LadderPassable = Config.Bind("Echelle", "CasesTraversables", false,
                "Rend les cases de l'échelle traversables (ancien comportement). Désactivé : on ne marche pas dans l'échelle, " +
                "ce qui évite de tomber du haut du mur quand la colonne dépasse.");
            LadderClimbSpeed = Config.Bind("Echelle", "VitesseEscalade", 2f,
                "Le long d'une échelle, les Bricktrons grimpent ce nombre de fois plus vite (1 = comme un mur).");
            Migration.Reprendre(Config, Logger, "Logistique", LadderEnabled, LadderPassable, LadderClimbSpeed);
            SeuilBrouette = Config.Bind("Brouette", "SeuilVidage", 12,
                "Nombre d'objets à partir duquel une brouette posée est ramenée au stockage le plus proche pour y être vidée " +
                "(elle l'est aussi après 20 s sans nouveau dépôt). Le vidage est confié à son ouvrier dès qu'il est libre, " +
                "sinon à un ouvrier sans travail proche. Jeu d'origine : pas de brouette ; Logistique 0.1.0 : seulement quand " +
                "le jeu la jugeait pleine, ce qui n'arrivait presque jamais. 0 = seulement quand elle est vraiment pleine.");

            // Blocs Lua/Livre/langues (menus de l'échelle et de la brouette, plan de l'abri) : avant le chargement des Lua
            try { Superpositions.Enregistrer(typeof(Plugin).Assembly, "Logistique", 1, Logger); }
            catch (Exception e) { Logger.LogError("Superpositions : enregistrement échoué : " + e.Message); }

            Fabrique.BoisRepris += Echelle.RefaireUv;
            Fabrique.BoisRepris += Brouette.RefreshUv;
            // celui qui pousse une brouette n'a rien dans les mains : sa charge est montrée dans la caisse
            Portage.MainsVides.Add(r => Brouette.IsPushing(r.GetComponent<Labor>()));
            try { IconesLogistique.Enregistrer(); }
            catch (Exception e) { Logger.LogError("Icônes : enregistrement échoué : " + e.Message); }

            var h = new Harmony(Guid);
            try { Brouette.Init(h); } catch (Exception e) { Logger.LogError("Brouette : patch échoué : " + e.Message); }
            if (LadderEnabled.Value)
            {
                try
                {
                    h.Patch(AccessTools.Method(typeof(SearchPathRequest.BranchEvaluator), "CanCross"),
                        postfix: new HarmonyMethod(typeof(Echelle).GetMethod("CanCrossPostfix")));
                    h.Patch(AccessTools.PropertyGetter(typeof(Locomotion4), "CanClimb"),
                        postfix: new HarmonyMethod(typeof(Echelle).GetMethod("CanClimbPostfix")));
                    Logger.LogInfo("Patch OK : échelle (grimper chargé le long d'une échelle)");
                    EchelleChemin.Init(h);
                    gameObject.AddComponent<EchelleChemin>();
                    Logger.LogInfo("Patch OK : échelles utilisables (liens de chemin + montée/descente)");
                }
                catch (Exception e) { Logger.LogError("Échelle : patch échoué : " + e.Message); }
            }
        }

        void Update()
        {
            Echelle.Tick();
            Brouette.Tick();
        }
    }
}

// CastleStoryRework.Agriculture — champs de fibre (BepInEx 5 + Harmony). Nécessite le plugin IA (Castle Story Rework),
// qui fournit les outils communs (Fabrique, Icones, Superpositions).
// Fiche : docs/design/agriculture.md. Réglages : BepInEx\config\fr.kiwisavage.castlestoryrework.agriculture.cfg.
// Le plan « Champ » (CsrChamp) se pose sur l'herbe ou la terre à ciel ouvert ; les bâtisseurs y apportent une fibre,
// la case est semée (plante du jeu, croissance faible), la plante pousse avec le temps (plus vite sous la pluie de
// Météo), puis se récolte avec la zone de récolte du jeu ; la case est ensuite resemée.
// L'hôte décide de tout (pousse, récolte, resemis) ; les invités qui ont le plugin reçoivent l'état (message 9433).
using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using CastleStoryRework.AI;

namespace CastleStoryRework.Agriculture
{
    [BepInPlugin(Guid, "Castle Story Rework - Farming", Version)]
    [BepInDependency(CastleStoryRework.AI.Plugin.Guid, "0.42.0")] // 0.42.0 : nouveau nom de DLL (CastleStoryRework.SmarterBricktrons), référencée par ce plugin ; outils communs (Fabrique.TypeEntrePlugins, Icones.Enregistrer, Superpositions)
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "fr.kiwisavage.castlestoryrework.agriculture";
        public const string Version = "0.1.1";

        internal static ConfigEntry<bool> Actif, Resemer;
        internal static ConfigEntry<int> DureePousse, IntervallePousse, CoutGraine, RecolteChamp, MaxCasesSemees;
        internal static ConfigEntry<float> BonusPluie;
        internal static BepInEx.Logging.ManualLogSource Log;

        // Actif lu au démarrage : changer le réglage en cours de partie ne retire ni n'ajoute rien avant le redémarrage
        internal static bool Demarre;

        void Awake()
        {
            Log = Logger;
            Commun.Rapport.Initialiser(this, Logger, "Farming", Version);
            Actif = Config.Bind("Agriculture", "Actif", true,
                "Ajoute le plan « Champ » (menu Structures, groupe des ateliers) : les bâtisseurs y sèment une fibre, la plante " +
                "pousse puis se récolte avec la zone de récolte, et la case est resemée. Pris en compte au prochain démarrage du " +
                "jeu. Jeu d'origine : false (pas de champ, les plantes ne repoussent jamais). Tous les joueurs d'une partie " +
                "multijoueur doivent avoir le plugin et le même réglage.");
            DureePousse = Config.Bind("Agriculture", "DureePousse", 480,
                new ConfigDescription("Secondes de jeu entre le semis et la plante mûre, par temps clair en biome vert. " +
                "Jeu d'origine : les plantes ne poussent pas. 0 = pas de pousse (les cases restent semées).",
                new AcceptableValueRange<int>(0, 3600)));
            IntervallePousse = Config.Bind("Agriculture", "IntervallePousse", 10,
                new ConfigDescription("Secondes entre deux tics de pousse (toutes les cases d'un coup). Plus petit = stades plus " +
                "réguliers, un peu plus de travail pour l'hôte. Jeu d'origine : les plantes ne poussent pas. 0 = pas de pousse.",
                new AcceptableValueRange<int>(0, 120)));
            CoutGraine = Config.Bind("Agriculture", "CoutGraine", 1,
                new ConfigDescription("Fibres apportées par les bâtisseurs pour semer une case. Pris en compte au prochain " +
                "démarrage du jeu. Jeu d'origine : pas de champ. Minimum 1 : un plan sans coût ne serait jamais « rempli ».",
                new AcceptableValueRange<int>(1, 5)));
            RecolteChamp = Config.Bind("Agriculture", "RecolteChamp", 2,
                new ConfigDescription("Fibres données par une plante de champ mûre à la récolte. Jeu d'origine : 2 par plante " +
                "sauvage (inchangé).", new AcceptableValueRange<int>(1, 6)));
            Resemer = Config.Bind("Agriculture", "Resemer", true,
                "Après la récolte d'une plante mûre, replace un plan « Champ » sur la case (une fibre de plus à apporter). " +
                "false = la case redevient une herbe nue. Jeu d'origine : pas de champ.");
            BonusPluie = Config.Bind("Agriculture", "BonusPluie", 1.5f,
                new ConfigDescription("Multiplicateur de pousse sous la pluie ou l'orage du plugin Météo (la neige l'arrête). " +
                "0 = la météo est ignorée. Sans Météo : sans effet. Jeu d'origine : pas de pousse.",
                new AcceptableValueRange<float>(0f, 4f)));
            MaxCasesSemees = Config.Bind("Agriculture", "MaxCasesSemees", 400,
                new ConfigDescription("Nombre de cases semées au plus sur la carte (protège l'hôte) : au-delà, le plan ne se " +
                "pose plus. Jeu d'origine : pas de champ. 0 = illimité.", new AcceptableValueRange<int>(0, 5000)));

            if (!Actif.Value)
            {
                Logger.LogInfo("Agriculture : désactivé (Actif = false) : jeu d'origine, aucun patch.");
                return;
            }
            Demarre = true;

            // Nom et infobulle du plan dans le menu (Meta_Structure.lua, language.csv) : avant le chargement des Lua
            try { Superpositions.Enregistrer(typeof(Plugin).Assembly, "Agriculture", 3, Logger); }
            catch (Exception e) { Logger.LogError("Superpositions : enregistrement échoué : " + e.Message); }
            try { Champ.EnregistrerIcone(); }
            catch (Exception e) { Logger.LogError("Icône : enregistrement échoué : " + e.Message); }

            var h = new Harmony(Guid);
            try { Champ.Init(h); } catch (Exception e) { Logger.LogError("Champ : patch échoué : " + e); }
            try { Pousse.Init(h); } catch (Exception e) { Logger.LogError("Pousse : patch échoué : " + e); }
        }

        void Update()
        {
            if (!Demarre) return;
            Champ.Tick();
            Pousse.Tick();
            AgricultureNet.Tick();
        }
    }
}

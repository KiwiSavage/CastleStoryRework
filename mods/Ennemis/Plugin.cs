// CastleStoryRework.Ennemis — nouveaux ennemis (BepInEx 5 + Harmony). Nécessite le plugin IA (Castle Story Rework),
// qui fournit les outils communs (Fabrique, Superpositions).
// Fiche : docs/design/ennemis.md. Réglages : BepInEx\config\fr.kiwisavage.castlestoryrework.ennemis.cfg.
// V1 : le Voltron, un Corruptron volant (type Corruptron conservé pour les sauvegardes et le Lua). Il apparaît dans les
// vagues d'Invasion et les attaques de Conquête (superpositions Lua), vole sans recherche de chemin au-dessus du relief,
// pique sur les Bricktrons sans toit, se pose sur les blocs exposés du sommet et les frappe.
// L'hôte décide de tout (vol, ciblage, dégâts) ; les invités voient la position répliquée par le jeu.
using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using CastleStoryRework.AI;

namespace CastleStoryRework.Ennemis
{
    [BepInPlugin(Guid, "Castle Story Rework - Enemies", Version)]
    [BepInDependency(CastleStoryRework.AI.Plugin.Guid, "0.42.0")] // 0.42.0 : nouveau nom de DLL (CastleStoryRework.SmarterBricktrons), référencée par ce plugin ; outils communs (Fabrique.TypeEntrePlugins, Superpositions)
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "fr.kiwisavage.castlestoryrework.ennemis";
        public const string Version = "0.1.1";

        internal static ConfigEntry<bool> Volants;
        internal static ConfigEntry<int> PremiereVague, PartVolants, CoutVolant, RayonCible, MaxVolants, AltitudeVol, PVVolants;
        internal static ConfigEntry<float> VitesseVol, DegatsBlocs, BonusOrage;
        internal static BepInEx.Logging.ManualLogSource Log;

        internal static bool Demarre;

        void Awake()
        {
            Log = Logger;
            Commun.Rapport.Initialiser(this, Logger, "Enemies", Version);
            Volants = Config.Bind("Ennemis", "Volants", true,
                "Ajoute des Voltrons (Corruptrons volants) aux vagues d'Invasion et aux attaques de Conquête. Ils passent " +
                "au-dessus des murs, piquent sur les Bricktrons sans toit et abîment les blocs exposés du sommet. Pris en " +
                "compte à la vague suivante. Jamais en Bac à sable. Jeu d'origine : false (aucun volant). Hôte seulement.");
            PremiereVague = Config.Bind("Ennemis", "PremiereVague", 4,
                new ConfigDescription("Numéro de la première vague (Invasion) ou de la première attaque (Conquête) qui " +
                "contient des volants. Jeu d'origine : aucun volant. 0 = dès la première vague.",
                new AcceptableValueRange<int>(0, 50)));
            PartVolants = Config.Bind("Ennemis", "PartVolants", 25,
                new ConfigDescription("Part maximale du budget d'une vague (pourcentage) dépensée en volants ; le reste " +
                "achète les ennemis habituels. Jeu d'origine : 0. 0 = aucun volant.",
                new AcceptableValueRange<int>(0, 100)));
            CoutVolant = Config.Bind("Ennemis", "CoutVolant", 4,
                new ConfigDescription("Coût d'un volant dans le budget de la vague, le même dans les deux modes, qui n'ont pas le même barème : " +
                "Invasion, Corruptron 5 et Biftron 20 ; Conquête, Corruptron 3 et Biftron 12. Jeu d'origine : aucun volant.", new AcceptableValueRange<int>(1, 20)));
            VitesseVol = Config.Bind("Ennemis", "VitesseVol", 6f,
                new ConfigDescription("Vitesse de vol en mètres (blocs) par seconde ; le piqué va 1,5 fois plus vite. " +
                "Jeu d'origine : aucun volant.", new AcceptableValueRange<float>(2f, 15f)));
            AltitudeVol = Config.Bind("Ennemis", "AltitudeVol", 9,
                new ConfigDescription("Hauteur de croisière en blocs au-dessus du sol ou du bloc le plus haut sous le volant " +
                "et devant lui. Jeu d'origine : aucun volant.", new AcceptableValueRange<int>(4, 20)));
            RayonCible = Config.Bind("Ennemis", "RayonCible", 16,
                new ConfigDescription("Rayon en blocs dans lequel un volant cherche un Bricktron sans toit à attaquer (et, " +
                "autour de la balise du raid, les blocs exposés du sommet, au plus 20). Jeu d'origine : aucun volant.",
                new AcceptableValueRange<int>(4, 40)));
            DegatsBlocs = Config.Bind("Ennemis", "DegatsBlocs", 1f,
                new ConfigDescription("Dégâts d'un coup de volant posé sur un bloc, en multiple de ceux d'un Corruptron. " +
                "Jeu d'origine : aucun volant. 0 = les volants ne visent jamais les blocs.",
                new AcceptableValueRange<float>(0f, 5f)));
            BonusOrage = Config.Bind("Ennemis", "BonusOrage", 1.5f,
                new ConfigDescription("Multiplicateur de la part de volants pendant un orage du plugin Météo. Sans Météo : " +
                "sans effet. Jeu d'origine : aucun volant. 0 = ignorer la météo.",
                new AcceptableValueRange<float>(0f, 3f)));
            MaxVolants = Config.Bind("Ennemis", "MaxVolants", 20,
                new ConfigDescription("Nombre de volants vivants au plus sur la carte (protège l'hôte) : une vague n'en " +
                "ajoute pas au-delà. Jeu d'origine : aucun volant. 0 = illimité.",
                new AcceptableValueRange<int>(0, 100)));
            PVVolants = Config.Bind("Ennemis", "PVVolants", 60,
                new ConfigDescription("Points de vie d'un volant, en pourcentage de ceux d'un Corruptron du même niveau. " +
                "Jeu d'origine : aucun volant.", new AcceptableValueRange<int>(10, 100)));

            Demarre = true;

            // Vagues d'Invasion et attaques de Conquête (invasion.lua, Raid.lua) : avant le chargement des Lua.
            // Chaque appel Lua est gardé : Volants = false rend la vague identique à celle du jeu d'origine.
            try { Superpositions.Enregistrer(typeof(Plugin).Assembly, "Ennemis", 4, Logger); }
            catch (Exception e) { Logger.LogError("Superpositions : enregistrement échoué : " + e.Message); }

            var h = new Harmony(Guid);
            try { Voltrons.Init(h); } catch (Exception e) { Logger.LogError("Ennemis : patch échoué : " + e); }
        }

        void Update()
        {
            if (!Demarre) return;
            Voltrons.Tick();
        }
    }
}

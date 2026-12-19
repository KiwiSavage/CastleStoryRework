// CastleStoryRework.Garderobe — Bricktrons personnalisés, gagnés en jouant (BepInEx 5 + Harmony).
// Nécessite le plugin IA (Castle Story Rework), qui fournit les outils communs (Superpositions).
// Fiche : docs/design/personnalisation-bricktrons.md. Réglages : BepInEx\config\fr.kiwisavage.castlestoryrework.garderobe.cfg.
// V1 :
//  - points cumulés sur la machine (Points.cs, fichier castlestoryrework.garderobe.points.json du dossier config)
//    gagnés en posant des blocs, en récoltant des ressources, en repoussant des vagues et en passant les nuits (Sources.cs) ;
//  - six paliers à débloquer en dépensant ces points (Catalogue.cs) : prénoms et teintes, sacs, chapeaux d'Halloween 2016
//    (modèles du jeu, Info/Lua/Mods/halloween2016), écharpe ;
//  - apparence purement visuelle et locale de chaque Bricktron (Apparence.cs) : rien pour l'IA, les métiers ni la
//    sauvegarde du jeu ; « le métier passe avant » (chapeau masqué sous un casque, sac masqué sous un carquois) ;
//  - bouton « Garde-robe » dans la roue du jeu sur le Bricktron lui-même (GarderobeRoue.cs, superpositions) ;
//  - apparences d'une partie dans un fichier compagnon csr_garderobe.json du dossier de la sauvegarde (Compagnon.cs).
// Multijoueur : chacun voit seulement ses propres apparences (réseau 9441/9442 prévu, pas encore écrit).
using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using CastleStoryRework.AI;

namespace CastleStoryRework.Garderobe
{
    [BepInPlugin(Guid, "Castle Story Rework - Wardrobe", Version)]
    [BepInDependency(CastleStoryRework.AI.Plugin.Guid, "0.42.0")] // 0.42.0 : nouveau nom de DLL (CastleStoryRework.SmarterBricktrons), référencée par ce plugin ; outils communs (Superpositions)
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "fr.kiwisavage.castlestoryrework.garderobe";
        public const string Version = "0.1.1";
        const string Section = "Garde-robe";

        internal static ConfigEntry<bool> Activer, PointsBacASable, BandeauGains, ApparencesAuHasard, JournalDetaille,
            RemettreAZero, ToutDebloquer;
        internal static ConfigEntry<int> PointsParBloc, RessourcesParPoint, PointsParVague, PointsParJour, PlafondBlocs,
            PlafondRessources;
        internal static readonly ConfigEntry<int>[] PrixPalier = new ConfigEntry<int>[Catalogue.NombrePaliers];
        internal static BepInEx.Logging.ManualLogSource Log;
        internal static string DossierConfig;

        internal static bool Demarre;
        static readonly int[] PrixDefaut = { 100, 250, 500, 1000, 2000, 3000 };

        void Awake()
        {
            Log = Logger;
            Commun.Rapport.Initialiser(this, Logger, "Wardrobe", Version);
            DossierConfig = Paths.ConfigPath;

            Activer = Config.Bind(Section, "Activer", true,
                "Bricktrons personnalisés : points gagnés en jouant, bouton « Garde-robe » de la roue (clic droit maintenu sur " +
                "un Bricktron sélectionné seul), chapeaux, teintes, sacs et prénoms. Purement visuel. " +
                "Jeu d'origine : false (rien de tout cela).");
            PointsParBloc = Config.Bind(Section, "PointsParBloc", 1,
                new ConfigDescription("Points pour un bloc terminé par vos Bricktrons (un bloc reposé au même endroit le même " +
                "jour ne compte qu'une fois). Jeu d'origine : 0. 0 = les blocs ne rapportent rien.",
                new AcceptableValueRange<int>(0, 10)));
            RessourcesParPoint = Config.Bind(Section, "RessourcesParPoint", 5,
                new ConfigDescription("Unités de ressources déposées dans vos stocks pour gagner 1 point. Jeu d'origine : 0. " +
                "0 = les ressources ne rapportent rien.", new AcceptableValueRange<int>(0, 100)));
            PointsParVague = Config.Bind(Section, "PointsParVague", 25,
                new ConfigDescription("Points pour une vague de Corruptrons repoussée (mode Invasion, hôte ou solo). " +
                "Jeu d'origine : 0. 0 = désactivé.", new AcceptableValueRange<int>(0, 500)));
            PointsParJour = Config.Bind(Section, "PointsParJour", 10,
                new ConfigDescription("Points à chaque aube atteinte. Jeu d'origine : 0. 0 = désactivé.",
                new AcceptableValueRange<int>(0, 500)));
            PlafondBlocs = Config.Bind(Section, "PlafondBlocs", 300,
                new ConfigDescription("Points de blocs gagnés au plus par jour de jeu (remis à zéro à l'aube). " +
                "Jeu d'origine : pas de points. 0 = sans plafond.", new AcceptableValueRange<int>(0, 5000)));
            PlafondRessources = Config.Bind(Section, "PlafondRessources", 200,
                new ConfigDescription("Points de ressources gagnés au plus par jour de jeu (remis à zéro à l'aube). " +
                "Jeu d'origine : pas de points. 0 = sans plafond.", new AcceptableValueRange<int>(0, 5000)));
            PointsBacASable = Config.Bind(Section, "PointsBacASable", false,
                "Gagner aussi des points en bac à sable (ressources souvent illimitées). Jeu d'origine : pas de points.");
            for (int i = 0; i < PrixPalier.Length; i++)
                PrixPalier[i] = Config.Bind(Section, "PrixPalier" + (i + 1), PrixDefaut[i],
                    new ConfigDescription("Prix du palier " + (i + 1) + " (" + Catalogue.ContenuPalierFr(i) + "). Débloquer un " +
                    "palier retire ce prix du total. Jeu d'origine : rien à débloquer. 0 = gratuit.",
                    new AcceptableValueRange<int>(0, 100000)));
            BandeauGains = Config.Bind(Section, "BandeauGains", true,
                "Petit bandeau en haut de l'écran : « +25 points : vague repoussée », au plus un toutes les 10 s (les gains se " +
                "cumulent). Jeu d'origine : false. false = seulement les messages des boutons de la garde-robe.");
            ApparencesAuHasard = Config.Bind(Section, "ApparencesAuHasard", false,
                "Les nouveaux Bricktrons de votre faction reçoivent un chapeau, une teinte, un sac et un prénom au hasard parmi " +
                "les objets débloqués. Jeu d'origine : false.");
            JournalDetaille = Config.Bind(Section, "JournalDetaille", false,
                "Écrit chaque gain de points au journal BepInEx (« [Garde-robe] +N (source) »). Jeu d'origine : false.");
            RemettreAZero = Config.Bind(Section, "RemettreAZero", false,
                "Case qui se décoche seule : cocher deux fois en 10 s remet à zéro les points ET les paliers débloqués de cette " +
                "machine. Jeu d'origine : sans objet.");
            ToutDebloquer = Config.Bind(Section, "ToutDebloquer", false,
                "Pour les essais : tous les paliers sont considérés comme débloqués tant que la case est cochée, sans toucher " +
                "au total de points ni au fichier. Jeu d'origine : sans objet.");

            RemettreAZero.SettingChanged += (s, e) => Points.DemandeRemiseAZero();
            ToutDebloquer.SettingChanged += (s, e) => Apparence.RetirerVerrouilles();
            Activer.SettingChanged += (s, e) => Apparence.ActivationChangee();

            Demarre = true;
            Points.Charger();

            // bouton « Garde-robe » de la roue, textes, point de vague du mode Invasion : avant le chargement des fichiers du jeu
            try { Superpositions.Enregistrer(typeof(Plugin).Assembly, "Garderobe", 6, Logger); }
            catch (Exception e) { Logger.LogError("Superpositions : enregistrement échoué : " + e.Message); }

            var h = new Harmony(Guid);
            try { Sources.Init(h); } catch (Exception e) { Logger.LogError("Garderobe : patchs des points échoués : " + e); }
            try { GarderobeRoue.Init(h); } catch (Exception e) { Logger.LogError("Garderobe : patchs de la roue échoués : " + e); }
            try { Compagnon.Init(h); } catch (Exception e) { Logger.LogError("Garderobe : patchs de sauvegarde échoués : " + e); }
        }

        void Update()
        {
            if (!Demarre) return;
            Sources.Tick();
            GarderobeRoue.Tick();
            Apparence.Tick();
            Compagnon.Tick();
            Points.Tick();
        }

        void OnGUI()
        {
            if (!Demarre) return;
            Bandeau.Dessiner();
        }

        void OnApplicationQuit()
        {
            if (Demarre) Points.Ecrire();
        }
    }
}

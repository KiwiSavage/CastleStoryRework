// CastleStoryRework.Meteo : pluie, orage, neige et brouillard de passage (BepInEx 5 + Harmony).
// Fiche : docs/design/meteo.md. Plugin autonome : il n'utilise aucun point d'extension de l'IA.
// - Meteo        : machine à états (Clair, montée, plateau, descente), tirage selon biome et heure, forçage.
// - MeteoRendu   : particules autour du point visé, assombrissement relatif à la lumière du jeu, brouillard, éclairs.
// - MeteoGouttes : pluie et neige arrêtées par les toits, éclaboussures au contact et aux pieds des personnages
//                  (fiche docs/design/meteo-effets-pluie.md ; purement local).
// - MeteoSon     : boucle de pluie et tonnerre générés (son Unity), repli sur un son Wwise du jeu pour le tonnerre.
// - MeteoEffets  : ralentissement (vitesses écrites, d'origine remises à la sauvegarde), lanternes sous l'orage.
// - MeteoNet     : l'hôte décide et diffuse la météo (message UNet n° 9432).
// - MeteoBandeau : annonces en haut de l'écran.
// - MeteoBrume   : brume basse en nappes entre les îles, sous elles et au ras du sol (fiche docs/design/meteo-brume.md),
//                  niveau décidé par l'hôte, nappes calculées par chaque joueur autour de sa caméra.
// - MeteoTraces  : empreintes mouillées derrière les personnages qui marchent sous la pluie ou la neige, et empreintes
//                  enfoncées sur un sol enneigé par tous les temps (purement local).
// - MeteoVision  : cercles de vision du brouillard de guerre (rien de ce que le joueur ne voit pas n'est montré).
// - MeteoSocle   : humidité du sol et vent commun (direction, force) décidés par l'hôte (fiche docs/design/meteo-suite.md,
//                  lot A) ; EtatPublic : état en lecture seule et demande d'orage pour les autres mods.
// - MeteoDiagnostic : une ligne par partie sur les shaders du sol, des blocs et des nuages (choix du lot D).
// - MeteoSurfaces : sol et blocs assombris selon l'humidité (lot D, cas B), couleurs d'origine remises à la sauvegarde,
//                  au changement de scène et à l'arrêt (purement local).
// - MeteoFlaques : flaques sur les surfaces planes et gouttes des bords de toit (lot E, purement local) ;
//                  MeteoFlaquesReflet : reflet planaire réel des flaques (seconde caméra, maillage dynamique).
// - MeteoIcone   : icône en haut à droite tant que la météo change le comportement des personnages, info-bulle au survol.
// La météo n'est pas sauvegardée (une partie rechargée repart au soleil) ; les vitesses d'origine sont remises pendant l'écriture.
// Réglages : BepInEx\config\fr.kiwisavage.castlestoryrework.meteo.cfg
using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    public enum ForcageMeteo { Auto, Clair, Pluie, Orage, Neige, Brouillard }

    [BepInPlugin(Guid, "Castle Story Rework - Weather", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "fr.kiwisavage.castlestoryrework.meteo";
        public const string Version = "0.2.2";

        internal static BepInEx.Logging.ManualLogSource Log;

        // Meteo
        internal static ConfigEntry<bool> MeteoActive, ModeBacASable, ModeConquete, ModeInvasion, ModeAutres, SelonBiome,
            AccepterDemandesOrage;
        internal static ConfigEntry<float> Frequence, DureeMoyenneMinutes, DelaiInitialMinutes, TransitionSecondes;
        // Phenomenes
        internal static ConfigEntry<bool> Pluie, Orage, Neige, Brouillard;
        internal static ConfigEntry<float> IntensiteMax;
        // CielEtVent
        internal static ConfigEntry<bool> Vent, Rafales, NuagesSelonMeteo, FumeesDansLeVent;
        internal static ConfigEntry<float> ForceVentMax;
        // SolMouille
        internal static ConfigEntry<float> DureeSechageMinutes, ForceSurfacesMouillees, OpaciteFlaques;
        internal static ConfigEntry<bool> SurfacesMouillees, Flaques, GouttesBordsDeToit, RefletsReels;
        // EffetsDeJeu
        internal static ConfigEntry<int> RalentissementNeige, RalentissementOrage, RalentissementPluie;
        internal static ConfigEntry<bool> LanternesSousOrage;
        // Rendu
        internal static ConfigEntry<float> DensiteParticules, Assombrissement, VolumeSons, Eclaboussures;
        internal static ConfigEntry<bool> EclairsRamifies, EclairsDansLesNuages, PluieDevientNeigeSurNeige;
        internal static ConfigEntry<int> EclairsProches;
        internal static ConfigEntry<bool> EclairsFlash, Annonces, PluieArreteeParToits, EclaboussuresPas, TracesDePas, TracesSurNeige;
        internal static ConfigEntry<float> DureeTraces;
        // Interface
        internal static ConfigEntry<bool> IconeMeteo;
        internal static ConfigEntry<int> IconeDecalageX, IconeDecalageY;
        // Brume
        internal static ConfigEntry<bool> BrumeBasse, BrumeSousLesIles;
        internal static ConfigEntry<float> ChanceBrumeMatin, ChanceBrumeApresPluie, DureeBrumeApresPluieMinutes, HeureFinBrume,
            DensiteBrume, OpaciteBrume;
        // Test
        internal static ConfigEntry<ForcageMeteo> ForcerMeteo;
        internal static ConfigEntry<KeyboardShortcut> ToucheMeteoSuivante;
        internal static ConfigEntry<bool> JournalDetaille, ForcerBrume, DiagnosticSurfaces;
        internal static ConfigEntry<float> ForcerHumidite;

        // Résultat des patchs, repris dans la ligne de chargement
        internal static string EtatVitesse = "non appliqué", EtatLanternes = "non appliqué";

        // Reprend une seule fois VolumeSons réglé dans l'ancienne section [Rendu] (Weather 0.2.1 et avant) : BepInEx garde
        // les entrées non liées dans OrphanedEntries (propriété protégée, lue par réflexion).
        void ReprendreAncienVolume()
        {
            try
            {
                var prop = AccessTools.Property(typeof(ConfigFile), "OrphanedEntries");
                var orphelins = prop?.GetValue(Config, null) as System.Collections.Generic.Dictionary<ConfigDefinition, string>;
                var ancien = new ConfigDefinition("Rendu", "VolumeSons");
                string v;
                if (orphelins == null || !orphelins.TryGetValue(ancien, out v)) return;
                orphelins.Remove(ancien);
                float f;
                // [Son] déjà réglé (retour à 0.2.1 puis de nouveau 0.2.2, qui recrée [Rendu]) : la valeur de [Son] l'emporte.
                if (!Equals(VolumeSons.Value, VolumeSons.DefaultValue))
                    Logger.LogInfo("Ancienne entrée [Rendu] VolumeSons ignorée : [Son] VolumeSons est déjà réglé.");
                else if (float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f))
                {
                    VolumeSons.Value = Mathf.Clamp01(f);
                    Logger.LogInfo("Volume des sons repris de l'ancienne section [Rendu] : " + VolumeSons.Value);
                }
                else Logger.LogWarning("Ancienne valeur [Rendu] VolumeSons illisible (« " + v + " ») : valeur par défaut gardée.");
                Config.Save();
            }
            catch (Exception e) { Logger.LogWarning("Reprise de l'ancien volume impossible : " + e.Message); }
        }

        void Awake()
        {
            Commun.Rapport.Initialiser(this, Logger, "Weather", Version);
            Log = Logger;
            useGUILayout = false;   // bandeau dessiné par GUI.Box seul : pas de passe de mise en page IMGUI

            const string H = " En multijoueur, c'est la valeur de l'hôte qui compte.";
            // Weather 0.2.2 : le volume a sa propre section « Son », liée en premier pour s'afficher en tête du menu F1
            // (l'ordre des sections du menu est celui des Config.Bind) ; l'ancienne valeur de [Rendu] est reprise.
            VolumeSons = Config.Bind("Son", "VolumeSons", 0.7f, new ConfigDescription(
                "Volume de tous les sons de la météo : pluie, tonnerre et rafales de vent. 0 = silence, 1 = le plus fort. " +
                "Appliqué tout de suite, sans relancer la partie. Réglage local.", new AcceptableValueRange<float>(0f, 1f)));
            ReprendreAncienVolume();
            MeteoActive = Config.Bind("Meteo", "MeteoActive", true,
                "Pluie, orage, neige et brouillard passent de temps en temps, avec des transitions progressives. " +
                "Désactivé (jeu d'origine) : ciel du jeu sans aucune météo." + H);
            ModeBacASable = Config.Bind("Meteo", "ModeBacASable", true, "Météo en bac à sable. Jeu d'origine : pas de météo." + H);
            ModeConquete = Config.Bind("Meteo", "ModeConquete", true, "Météo en conquête. Jeu d'origine : pas de météo." + H);
            ModeInvasion = Config.Bind("Meteo", "ModeInvasion", true, "Météo en invasion. Jeu d'origine : pas de météo." + H);
            ModeAutres = Config.Bind("Meteo", "ModeAutres", true,
                "Météo dans les autres modes (Grab the gems…). Jamais dans l'éditeur de cartes, le tutoriel ni l'île des crédits. " +
                "Jeu d'origine : pas de météo." + H);
            Frequence = Config.Bind("Meteo", "Frequence", 1f, new ConfigDescription(
                "Multiplie la fréquence des épisodes : le ciel clair entre deux épisodes dure 8 à 20 min divisées par ce nombre." + H,
                new AcceptableValueRange<float>(0.25f, 3f)));
            DureeMoyenneMinutes = Config.Bind("Meteo", "DureeMoyenneMinutes", 5f, new ConfigDescription(
                "Durée moyenne d'un épisode à pleine intensité, hors transitions (tirée entre la moitié et 1,5 fois)." + H,
                new AcceptableValueRange<float>(1f, 20f)));
            DelaiInitialMinutes = Config.Bind("Meteo", "DelaiInitialMinutes", 5f, new ConfigDescription(
                "Minutes de ciel clair après le chargement d'une partie, avant le premier épisode." + H,
                new AcceptableValueRange<float>(0f, 30f)));
            TransitionSecondes = Config.Bind("Meteo", "TransitionSecondes", 60f, new ConfigDescription(
                "Durée de la montée et de la descente d'un épisode, en secondes de jeu." + H,
                new AcceptableValueRange<float>(10f, 180f)));
            SelonBiome = Config.Bind("Meteo", "SelonBiome", true,
                "Phénomènes selon le biome de la carte : neige seulement en hiver, pas de brouillard dans le désert. " +
                "Désactivé : mêmes chances partout (neige possible sur une carte verte)." + H);
            PluieDevientNeigeSurNeige = Config.Bind("Meteo", "PluieDevientNeigeSurNeige", true,
                "Carte froide (biome hiver, ou sol enneigé vu au point visé par la caméra, même si le biome se dit vert) : " +
                "au tirage, la pluie devient de la neige et l'orage une neige forte (même intensité, pas d'éclairs sur la " +
                "neige) ; chances de l'hiver. Sans effet si la neige est désactivée. Une pluie en cours se termine " +
                "normalement ; l'épisode suivant est tiré en neige. " +
                "Les forçages (F1, touche) et les orages demandés par un autre mod ne sont pas convertis. Jeu d'origine : " +
                "pas de météo. Désactivé : pluie et orage possibles sur la neige." + H);

            AccepterDemandesOrage = Config.Bind("Meteo", "AccepterDemandesOrage", true,
                "Laisse un autre mod (Enemies, nuits d'orage) demander un orage : il arrive par la transition normale et dure " +
                "2 à 15 min. Refusé si la météo est forcée, si l'orage est désactivé ou chez un invité. Jeu d'origine : jamais." + H);

            Pluie = Config.Bind("Phenomenes", "Pluie", true, "Autorise la pluie. Jeu d'origine : jamais." + H);
            Orage = Config.Bind("Phenomenes", "Orage", true, "Autorise l'orage (éclairs, tonnerre). Jeu d'origine : jamais." + H);
            Neige = Config.Bind("Phenomenes", "Neige", true, "Autorise la neige. Jeu d'origine : jamais." + H);
            Brouillard = Config.Bind("Phenomenes", "Brouillard", true,
                "Autorise le brouillard, surtout au lever du jour (4 h à 9 h). Jeu d'origine : jamais." + H);
            IntensiteMax = Config.Bind("Phenomenes", "IntensiteMax", 1f, new ConfigDescription(
                "Intensité maximale des épisodes (tirée entre 60 % et 100 % de cette valeur)." + H,
                new AcceptableValueRange<float>(0.2f, 1f)));

            RalentissementNeige = Config.Bind("EffetsDeJeu", "RalentissementNeige", 15, new ConfigDescription(
                "Sous la neige, tous les personnages marchent et courent moins vite de ce pourcentage (à pleine intensité). " +
                "0 = jeu d'origine." + H, new AcceptableValueRange<int>(0, 50)));
            RalentissementOrage = Config.Bind("EffetsDeJeu", "RalentissementOrage", 10, new ConfigDescription(
                "Sous l'orage, tous les personnages marchent et courent moins vite de ce pourcentage (à pleine intensité). " +
                "0 = jeu d'origine." + H, new AcceptableValueRange<int>(0, 50)));
            RalentissementPluie = Config.Bind("EffetsDeJeu", "RalentissementPluie", 0, new ConfigDescription(
                "Sous la pluie, tous les personnages marchent et courent moins vite de ce pourcentage (à pleine intensité). " +
                "0 = jeu d'origine." + H, new AcceptableValueRange<int>(0, 50)));
            LanternesSousOrage = Config.Bind("EffetsDeJeu", "LanternesSousOrage", true,
                "Pendant un orage fort, les lanternes alliées s'allument comme la nuit ; le jeu reprend sa règle à la fin. " +
                "Jeu d'origine : lanternes allumées la nuit seulement. Réglage local.");

            DensiteParticules = Config.Bind("Rendu", "DensiteParticules", 1f, new ConfigDescription(
                "Nombre de gouttes et de flocons (1 = 1 500 gouttes ou 800 flocons au plus, moitié en qualité basse). " +
                "0 = aucune particule (l'assombrissement et les éclairs restent). Réglage local.",
                new AcceptableValueRange<float>(0f, 2f)));
            Assombrissement = Config.Bind("Rendu", "Assombrissement", 1f, new ConfigDescription(
                "Force de l'assombrissement du ciel et de la lumière par la météo. 0 = lumière du jeu inchangée. Réglage local.",
                new AcceptableValueRange<float>(0f, 1f)));
            PluieArreteeParToits = Config.Bind("Rendu", "PluieArreteeParToits", true,
                "La pluie et la neige s'arrêtent sur le terrain, les toits, les arbres et les rochers : on reste au sec sous un " +
                "toit, sous un pont ou sous une île ; les gouttes qui passent le bord d'une île continuent de tomber dans le vide. " +
                "Les personnages et les plans de construction n'arrêtent pas la pluie. Désactivé : pluie sans collision, " +
                "qui traverse tout (le jeu d'origine n'a pas de pluie). Réglage local.");
            Eclaboussures = Config.Bind("Rendu", "Eclaboussures", 1f, new ConfigDescription(
                "Petites gerbes et anneaux là où la pluie touche (1 = au plus 600 gouttelettes et 300 anneaux, moitié en qualité " +
                "basse ; plus nombreuses et plus hautes sous l'orage ; coupées au-delà de 120 blocs de caméra). 0 = aucune " +
                "éclaboussure (le jeu d'origine n'a pas de pluie). Sans effet si PluieArreteeParToits " +
                "est désactivé. Réglage local.", new AcceptableValueRange<float>(0f, 2f)));
            EclaboussuresPas = Config.Bind("Rendu", "EclaboussuresPas", true,
                "Les personnages qui marchent sous la pluie soulèvent de petites éclaboussures à leurs pieds (de près seulement : " +
                "caméra à moins de 60 blocs, 30 personnages au plus ; rien à l'arrêt ni à couvert). Désactivé : aucune éclaboussure " +
                "aux pieds (le jeu d'origine n'a pas de pluie). Sans effet si Eclaboussures vaut 0. Réglage local.");
            TracesDePas = Config.Bind("Rendu", "TracesDePas", true,
                "Les personnages qui marchent sous la pluie ou la neige laissent des empreintes humides qui s'effacent en " +
                "quelques secondes, avec une petite gerbe d'eau à chaque pas (de près seulement). Désactivé (jeu d'origine) : " +
                "pas d'empreintes. Réglage local.");
            TracesSurNeige = Config.Bind("Rendu", "TracesSurNeige", true,
                "Les personnages qui marchent sur un sol enneigé (bloc de neige) y laissent des empreintes enfoncées, " +
                "bleutées, par tous les temps, même sans neige qui tombe ; elles durent comme les traces dans la neige et " +
                "ne font pas d'éclaboussure (de près seulement). Jeu d'origine : aucune. Désactivé : empreintes seulement " +
                "sous la pluie ou la neige. Sans effet si TracesDePas est désactivé. Réglage local.");
            DureeTraces = Config.Bind("Rendu", "DureeTraces", 6f, new ConfigDescription(
                "Durée de vie d'une empreinte sous la pluie, en secondes (plus courte sous l'orage, trois fois plus longue " +
                "dans la neige). Réglage local.", new AcceptableValueRange<float>(2f, 15f)));
            EclairsFlash = Config.Bind("Rendu", "EclairsFlash", true,
                "Flash lumineux des éclairs. Désactiver si les flashs gênent : l'éclair reste visible, sans flash (écran, " +
                "lumière et nuages). Réglage local.");
            EclairsRamifies = Config.Bind("Rendu", "EclairsRamifies", true,
                "Éclairs avec des branches (1 à 3 par éclair au sol). Désactivé : un trait simple. Jeu d'origine : pas " +
                "d'éclairs. Réglage local.");
            EclairsDansLesNuages = Config.Bind("Rendu", "EclairsDansLesNuages", true,
                "Certains éclairs (environ un sur trois) illuminent seulement les nuages, sans trait au sol, avec un " +
                "tonnerre plus sourd ; invisible si EclairsFlash est coupé (seul le tonnerre reste). Jeu d'origine : pas " +
                "d'éclairs. Réglage local.");
            EclairsProches = Config.Bind("Rendu", "EclairsProches", 15, new ConfigDescription(
                "Part des éclairs (en %) qui tombent près de la caméra (25 à 60 blocs du point visé, jamais à moins de " +
                "20 blocs de la caméra), avec un tonnerre immédiat. Purement visuel : rien n'est touché. 0 = jamais. Jeu " +
                "d'origine : pas d'éclairs. Réglage local.", new AcceptableValueRange<int>(0, 50)));
            Annonces = Config.Bind("Rendu", "Annonces", true,
                "Bandeau de 5 s en haut de l'écran au début et à la fin de chaque épisode. Réglage local.");

            IconeMeteo = Config.Bind("Interface", "IconeMeteo", true,
                "Petite icône en haut à droite de l'écran tant que la météo change le comportement des Bricktrons " +
                "(ralentissement, lanternes) ; au survol, le temps qu'il fait, ses effets exacts et la durée restante. " +
                "Jeu d'origine : aucune. Réglage local.");
            IconeDecalageX = Config.Bind("Interface", "IconeDecalageX", 0, new ConfigDescription(
                "Décalage horizontal de l'icône, en pixels (négatif = vers la gauche). 0 = juste à gauche de la barre d'icônes du bord droit du jeu. Réglage local.",
                new AcceptableValueRange<int>(-2000, 0)));
            IconeDecalageY = Config.Bind("Interface", "IconeDecalageY", 0, new ConfigDescription(
                "Décalage vertical de l'icône, en pixels (positif = vers le bas). 0 = à 76 px du haut, sous le menu du coin " +
                "supérieur droit du jeu. Réglage local.", new AcceptableValueRange<int>(-76, 2000)));

            BrumeBasse = Config.Bind("Brume", "BrumeBasse", true,
                "Nappes de brume qui flottent entre les îles, sous elles et au ras du sol, surtout au lever du jour et après " +
                "la pluie ; elles se dissipent dans la matinée. Purement visuel : la vue des unités ne change pas. " +
                "Désactivé (jeu d'origine) : pas de brume basse." + H);
            ChanceBrumeMatin = Config.Bind("Brume", "ChanceBrumeMatin", 60f, new ConfigDescription(
                "Chance (en %) qu'une matinée de jeu commence dans la brume (× 1,5 s'il a plu la veille, × 0,7 en hiver, " +
                "jamais dans le désert si SelonBiome). 0 = jamais. Jeu d'origine : pas de brume basse." + H,
                new AcceptableValueRange<float>(0f, 100f)));
            ChanceBrumeApresPluie = Config.Bind("Brume", "ChanceBrumeApresPluie", 50f, new ConfigDescription(
                "Chance (en %) qu'une brume légère remonte du sol à la fin d'une pluie ou d'un orage. 0 = jamais. " +
                "Jeu d'origine : pas de brume basse." + H, new AcceptableValueRange<float>(0f, 100f)));
            DureeBrumeApresPluieMinutes = Config.Bind("Brume", "DureeBrumeApresPluieMinutes", 4f, new ConfigDescription(
                "Durée moyenne de la brume d'après la pluie, en minutes de jeu (moitié l'après-midi)." + H,
                new AcceptableValueRange<float>(1f, 15f)));
            HeureFinBrume = Config.Bind("Brume", "HeureFinBrume", 10f, new ConfigDescription(
                "Heure du jeu à laquelle la brume du matin a fini de se dissiper (elle commence à s'amincir à 7 h 30)." + H,
                new AcceptableValueRange<float>(8f, 12f)));
            DensiteBrume = Config.Bind("Brume", "DensiteBrume", 1f, new ConfigDescription(
                "Nombre de nappes (1 = au plus 90 nappes et 50 filets au sol, moitié en qualité basse). 0 = aucune " +
                "(jeu d'origine : pas de brume basse). DensiteParticules = 0 coupe aussi la brume. Réglage local.",
                new AcceptableValueRange<float>(0f, 2f)));
            OpaciteBrume = Config.Bind("Brume", "OpaciteBrume", 1f, new ConfigDescription(
                "Épaisseur des nappes. 0 = invisibles (jeu d'origine : pas de brume basse). Réglage local.",
                new AcceptableValueRange<float>(0f, 2f)));
            BrumeSousLesIles = Config.Bind("Brume", "BrumeSousLesIles", true,
                "Mer de brume sous les îles, visible dans le vide entre elles. Désactivé : seulement les bancs entre les îles " +
                "et les filets au sol. Réglage local.");

            Vent = Config.Bind("CielEtVent", "Vent", true,
                "Un vent commun pousse la pluie, la neige, la brume et les fumées dans la même direction, qui tourne lentement. " +
                "Désactivé : pluie verticale, brume avec sa propre direction, sans vent commun. " +
                "Jeu d'origine : pas de vent visible." + H);
            ForceVentMax = Config.Bind("CielEtVent", "ForceVentMax", 1f, new ConfigDescription(
                "Multiplie la force du vent (0 = air calme, sans rafale ; la force de base reste plafonnée à 1, au-delà de 1 " +
                "le vent atteint plus souvent ce plafond ; les rafales d'orage peuvent la pousser au-delà, jusqu'à 1,6). " +
                "Jeu d'origine : 0." + H, new AcceptableValueRange<float>(0f, 2f)));
            Rafales = Config.Bind("CielEtVent", "Rafales", true,
                "Coups de vent pendant les orages et les fortes pluies : feuilles, poussière et souffle. " +
                "Jeu d'origine : aucun. Réglage local.");
            NuagesSelonMeteo = Config.Bind("CielEtVent", "NuagesSelonMeteo", true,
                "Les nuages foncent sous la pluie et l'orage, et défilent dans le sens du vent. " +
                "Jeu d'origine : mêmes nuages par tous les temps. Réglage local.");
            FumeesDansLeVent = Config.Bind("CielEtVent", "FumeesDansLeVent", true,
                "Les fumées des feux et des cheminées se couchent dans le vent. Jeu d'origine : fumée droite. Réglage local.");

            DureeSechageMinutes = Config.Bind("SolMouille", "DureeSechageMinutes", 3f, new ConfigDescription(
                "Temps, en minutes, pour que le sol sèche complètement après une forte pluie (deux fois plus la nuit, " +
                "de 20 h à 6 h). Règle la durée du sol foncé et des flaques. Jeu d'origine : pas de sol mouillé." + H,
                new AcceptableValueRange<float>(1f, 15f)));
            SurfacesMouillees = Config.Bind("SolMouille", "SurfacesMouillees", true,
                "Le sol et les blocs foncent sous la pluie, puis sèchent (les shaders du jeu n'ont pas de brillance : " +
                "assombrissement seul). Jeu d'origine : jamais. Réglage local.");
            ForceSurfacesMouillees = Config.Bind("SolMouille", "ForceSurfacesMouillees", 1f, new ConfigDescription(
                "Intensité de l'effet de sol mouillé (1 = sol trempé 15 % plus sombre). Jeu d'origine : 0. 0 = désactivé. " +
                "Réglage local.", new AcceptableValueRange<float>(0f, 1.5f)));
            Flaques = Config.Bind("SolMouille", "Flaques", true,
                "Des flaques se forment sur les surfaces planes après une longue pluie, puis sèchent. " +
                "Jeu d'origine : aucune. Réglage local.");
            OpaciteFlaques = Config.Bind("SolMouille", "OpaciteFlaques", 1f, new ConfigDescription(
                "Intensité des flaques : à quel point elles assombrissent le sol, et leur petit reflet de ciel (1 = normal, " +
                "sol mouillé 25 à 40 % plus sombre ; 1,5 = plus marquées). Jeu d'origine : pas de flaques. " +
                "0 = flaques désactivées. Réglage local.", new AcceptableValueRange<float>(0f, 1.5f)));
            RefletsReels = Config.Bind("SolMouille", "RefletsReels", true,
                "Les flaques reflètent vraiment la scène (ciel, murs, arbres, lanternes la nuit) grâce à une seconde caméra " +
                "en basse résolution, rendue une image sur deux (coût attendu : 1 à 3 ms par rendu). Faux = flaques sombres " +
                "avec une petite tache de ciel, plus légères. Le rendu léger reprend aussi tout seul en qualité basse ou si le " +
                "reflet coûte trop cher. Jeu d'origine : pas de flaques. Réglage local.");
            GouttesBordsDeToit = Config.Bind("SolMouille", "GouttesBordsDeToit", true,
                "L'eau goutte des bords de toit pendant et juste après la pluie. Jeu d'origine : aucune. Réglage local.");

            ForcerMeteo = Config.Bind("Test", "ForcerMeteo", ForcageMeteo.Auto,
                "Pour tester : impose un temps (transition de 5 s). Auto = météo normale. Hôte seulement.");
            ToucheMeteoSuivante = Config.Bind("Test", "ToucheMeteoSuivante", new KeyboardShortcut(KeyCode.F7, KeyCode.LeftControl),
                "Passe au phénomène suivant (Clair → Pluie → Orage → Neige → Brouillard → Clair), transition de 5 s. " +
                "Hôte seulement ; chez un invité, affiche « Seul l'hôte décide de la météo. ». Revenir à Clair rend la main " +
                "à la météo automatique.");
            JournalDetaille = Config.Bind("Test", "JournalDetaille", false,
                "Journalise chaque éclair, chaque message réseau et le bilan d'éclaboussures de chaque épisode. Réglage local.");
            ForcerBrume = Config.Bind("Test", "ForcerBrume", false,
                "Pour tester : brume au niveau maximal tout de suite (montée de 5 s), à toute heure. Hôte seulement.");
            // DiagnosticSurfaces : faux depuis la sortie de Météo (vrai pendant le test du lot A).
            DiagnosticSurfaces = Config.Bind("Test", "DiagnosticSurfaces", false,
                "Écrit dans le journal, une fois par partie, les shaders du sol, des blocs et des nuages (aide au " +
                "développement, rien n'est modifié). Jeu d'origine : sans objet. Réglage local.");
            ForcerHumidite = Config.Bind("Test", "ForcerHumidite", -1f, new ConfigDescription(
                "Pour tester : impose le niveau d'humidité du sol, de 0 (sec) à 1 (trempé). -1 = automatique (jeu d'origine : " +
                "pas d'humidité). Hôte seulement.", new AcceptableValueRange<float>(-1f, 1f)));


            ForcerMeteo.SettingChanged += (s, e) => Meteo.ForcageChange();
            MeteoActive.SettingChanged += (s, e) => Meteo.ActiveChange();
            ForcerBrume.SettingChanged += (s, e) => MeteoBrume.ForcageChange();

            var h = new Harmony(Guid);
            // Ralentissement : écriture des vitesses, protégée pendant la sauvegarde et les recalculs du jeu.
            // Sans l'un de ces trois patchs, le ralentissement est coupé (une vitesse réduite pourrait rester).
            var fin = new HarmonyMethod(typeof(MeteoEffets).GetMethod("ProtectionFinalizer"));
            int protections = 0;
            try
            {
                Type ser = AccessTools.TypeByName("Brix.IO.Serialization.GameObjectSerializer");
                h.Patch(AccessTools.Method(ser, "GetJsonGameState"),
                    prefix: new HarmonyMethod(typeof(MeteoEffets).GetMethod("SauvegardePrefix")), finalizer: fin);
                protections++;
                Log.LogInfo("Patch OK : GameObjectSerializer.GetJsonGameState (vitesses et couleurs du sol d'origine pendant la sauvegarde)");
            }
            catch (Exception e) { Log.LogError("Patch GameObjectSerializer.GetJsonGameState : " + e); }
            var recalcul = new HarmonyMethod(typeof(MeteoEffets).GetMethod("RecalculPrefix"));
            try
            {
                h.Patch(AccessTools.Method(typeof(Brix.Game.AI.Occupation), "OnJobChange"), prefix: recalcul, finalizer: fin);
                protections++;
                Log.LogInfo("Patch OK : Occupation.OnJobChange (vitesse du métier calculée sans ralentissement météo)");
            }
            catch (Exception e) { Log.LogError("Patch Occupation.OnJobChange : " + e); }
            try
            {
                h.Patch(AccessTools.PropertySetter(typeof(Brix.Game.AI.Profession), "CharacterLevel"), prefix: recalcul, finalizer: fin);
                protections++;
                Log.LogInfo("Patch OK : Profession.set_CharacterLevel (vitesse de niveau calculée sans ralentissement météo)");
            }
            catch (Exception e) { Log.LogError("Patch Profession.set_CharacterLevel : " + e); }
            if (protections == 3) EtatVitesse = "ok (vitesses écrites, protégées à la sauvegarde)";
            else
            {
                MeteoEffets.GardeFouAbsent = true;
                EtatVitesse = "désactivé (" + (3 - protections) + " patch(s) de protection absent(s))";
                Log.LogWarning("[Météo] ralentissement désactivé : sans protection, une vitesse réduite pourrait rester dans la sauvegarde.");
            }
            try
            {
                h.Patch(AccessTools.Method(typeof(ActivateAtNight), "BrixSlowUpdate"),
                    postfix: new HarmonyMethod(typeof(MeteoEffets).GetMethod("LanternePostfix")));
                EtatLanternes = "ok";
                Log.LogInfo("Patch OK : ActivateAtNight.BrixSlowUpdate (lanternes sous l'orage)");
            }
            catch (Exception e) { EtatLanternes = "ÉCHEC"; Log.LogError("Patch ActivateAtNight : " + e); }
            try
            {
                // postfix passif : ne change ni l'évènement ni le son ; sans lui, les traces suivent la distance parcourue
                h.Patch(AccessTools.Method(typeof(Brix.Game.AI.Behaviors.AnimationEventBoard), "NewEvent"),
                    postfix: new HarmonyMethod(typeof(MeteoTraces).GetMethod("NewEventPostfix")));
                Log.LogInfo("Patch OK : AnimationEventBoard.NewEvent (traces de pas)");
            }
            catch (Exception e) { MeteoTraces.PatchAbsent = true; Log.LogError("Patch AnimationEventBoard.NewEvent : " + e); }
            try
            {
                // changement de scène : on lâche tout sans rien écrire dans la nouvelle scène
                UnityEngine.SceneManagement.SceneManager.activeSceneChanged += ChangementScene;
                Log.LogInfo("Abonnement OK : SceneManager.activeSceneChanged (météo lâchée au changement de scène)");
            }
            catch (Exception e) { Log.LogError("Abonnement SceneManager.activeSceneChanged : " + e); }
        }

        static void ChangementScene(UnityEngine.SceneManagement.Scene ancienne, UnityEngine.SceneManagement.Scene nouvelle)
        {
            try { Meteo.ChangementScene(nouvelle.name); }
            catch (Exception e) { Meteo.Erreur("changement de scène", e); }
        }

        void Update()
        {
            try { Meteo.Tick(); }
            catch (Exception e) { Meteo.Erreur("Tick", e); }
            try { MeteoIcone.Tick(); }
            catch (Exception e) { Meteo.Erreur("icône", e); }
        }

        // Après les Update du jeu (lumière, brume) : on applique la météo par-dessus la valeur de l'heure courante.
        void LateUpdate()
        {
            try { MeteoRendu.Appliquer(); }
            catch (Exception e) { Meteo.Erreur("Rendu", e); }
            try { MeteoCiel.Appliquer(); }
            catch (Exception e) { Meteo.Erreur("ciel", e); }
        }

        void OnGUI()
        {
            MeteoBandeau.Dessiner();
            try { MeteoIcone.Dessiner(); }
            catch (Exception e) { Meteo.Erreur("icône", e); }

        }

        void OnDestroy()
        {
            try { UnityEngine.SceneManagement.SceneManager.activeSceneChanged -= ChangementScene; } catch { }
            try { Meteo.Arreter("plugin détruit"); } catch { }
            try { MeteoIcone.Detruire(); } catch { }
            try { MeteoFlaquesReflet.Detruire("plugin détruit"); } catch { }
        }
    }
}

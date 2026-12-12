// CastleStoryRework.AI — améliorations de l'IA des Bricktrons (BepInEx 5 + Harmony).
// Toutes les valeurs sont réglables dans BepInEx\config\fr.ben.castlestoryrework.ai.cfg (0 = désactivé).
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using Brix.Game.AI;
using Brix.Game.AI.KnowledgeSpace;
using Brix.Pathfinding.Test;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    [BepInPlugin(Guid, "Castle Story Rework - IA", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "fr.ben.castlestoryrework.ai";
        public const string Version = "0.40.1";

        internal static ConfigEntry<float> IdleResetSeconds;
        internal static ConfigEntry<int> CrowdPenalty;
        internal static ConfigEntry<int> DelayOnFinished;
        internal static ConfigEntry<int> DelayOnFail;
        internal static ConfigEntry<float> PriorityStrength;
        internal static ConfigEntry<float> TaskLoyalty;
        internal static ConfigEntry<bool> KnowledgeReactive;
        internal static ConfigEntry<float> KnowledgeMinDelay;
        internal static ConfigEntry<bool> SuperpositionsActives;
        internal static ConfigEntry<int> KnowledgeMaxWaitTicks;
        internal static ConfigEntry<bool> SampleSelector;
        internal static ConfigEntry<int> ImproveMaxSearch;
        internal static ConfigEntry<bool> NewBuildEachTime;
        internal static ConfigEntry<bool> DemolitionRefund;
        internal static ConfigEntry<bool> DeliverCarried;
        internal static ConfigEntry<float> HoldMaterialsSeconds;
        internal static ConfigEntry<int> LastAccessPenalty;
        internal static ConfigEntry<bool> RackFillFix;
        internal static ConfigEntry<int> MaxGameSpeed;
        internal static ConfigEntry<float> StuckDelay;
        internal static ConfigEntry<bool> TakeOnlyNeeded;
        internal static ConfigEntry<bool> RepairWholeMap;
        internal static ConfigEntry<KeyCode> PriorityUpKey;
        internal static ConfigEntry<KeyCode> PriorityDownKey;
        internal static ConfigEntry<int> ExtraNeighbourBlocks;
        internal static ConfigEntry<float> ExtraNeighbourRadius;
        internal static ConfigEntry<KeyCode> StuckKey;
        internal static ConfigEntry<float> RackFillBonus;
        internal static ConfigEntry<float> PalletFillBonus;
        internal static ConfigEntry<bool> RackConsolidation;
        internal static ConfigEntry<bool> RackTidyAlways;
        internal static ConfigEntry<float> PrioritizeAttackers;
        internal static ConfigEntry<int> ContinuityBonus;
        internal static ConfigEntry<float> ContinuityRadius;
        internal static ConfigEntry<bool> LadderEnabled;
        internal static ConfigEntry<float> LadderClimbSpeed;
        internal static ConfigEntry<bool> LadderPassable;
        internal static ConfigEntry<bool> BlueCrystals;
        internal static ConfigEntry<float> BlueCrystalThreshold;
        internal static ConfigEntry<int> BlueCrystalDepth;
        internal static ConfigEntry<bool> CrystalGlow;
        internal static ConfigEntry<int> EnemyCrystalLevel;
        internal static ConfigEntry<int> PurifyCost, PortalCrystals, PortalStones;
        internal static ConfigEntry<int> ProjectCap;
        internal static ConfigEntry<bool> ReservedPallets;
        internal static ConfigEntry<bool> SmoothPaths;
        internal static ConfigEntry<float> LoadedSearchBoost;
        internal static ConfigEntry<float> SearchSpeed;
        internal static ConfigEntry<int> ImproveStepsPerUpdate;
        internal static ConfigEntry<bool> NoPathWait;
        internal static ConfigEntry<bool> StallDiagnostic;
        internal static ConfigEntry<bool> Unstick;
        internal static ConfigEntry<float> CrossingDelay;
        internal static ConfigEntry<float> StorageHeightPenalty;
        internal static ConfigEntry<float> EmptyProjectDelay;
        internal static BepInEx.Logging.ManualLogSource Log;

        Labor[] _labors = new Labor[0];
        float _nextRefresh, _nextCheck, _nextReport;
        readonly Dictionary<int, float> _lastReset = new Dictionary<int, float>();
        int _resetsSinceReport;

        void Awake()
        {
            Log = Logger;
            Commun.Rapport.Initialiser(this, Logger, "IA", Version);
            IdleResetSeconds = Config.Bind("Inactivite", "SecondesAvantNouvelEssai", 6f,
                "Un Bricktron disponible mais inactif depuis ce nombre de secondes oublie ses « cibles inaccessibles » " +
                "et réessaie. (Jeu d'origine : jamais tant qu'il ne réussit pas une tâche.) 0 = désactivé.");
            CrowdPenalty = Config.Bind("Construction", "PenaliteBlocDejaVise", 50,
                "Pénalité de priorité quand un autre Bricktron vise déjà ce bloc (jeu d'origine : 10, ~10 m de distance). " +
                "Plus grand = les Bricktrons se répartissent davantage sur le chantier. 10 = comportement d'origine.");
            DelayOnFinished = Config.Bind("Rythme", "PauseApresTacheTicks", 3,
                "Pause après une tâche terminée, en ticks d'IA (30 par seconde). Jeu d'origine : 10. -1 = ne pas modifier.");
            DelayOnFail = Config.Bind("Rythme", "PauseApresEchecTicks", 15,
                "Pause après une tâche échouée, en ticks (30 par seconde). Jeu d'origine : 30. -1 = ne pas modifier.");

            PriorityStrength = Config.Bind("Priorites", "ForceDesPriorites", 10f,
                "Multiplie l'effet de la priorité manuelle des chantiers (Basse 0 / Moyenne 4 / Haute 8 / Verrouillée -10). " +
                "Jeu d'origine : 1 (Haute = +8, compensé dès 8 ouvriers de plus -> les ouvriers s'étalent). " +
                "10 : un chantier Haute prend ses ouvriers avant les Moyenne, eux-mêmes avant les Basse ; Verrouillée = en pause.");
            TaskLoyalty = Config.Bind("Priorites", "FideliteALaTache", 6f,
                "Bonus d'un Bricktron pour la tâche sur laquelle il travaille déjà, quand il choisit sa prochaine action. " +
                "Jeu d'origine : 1 (2 pour Bâtir), alors que chaque ouvrier présent coûte -1 (lui compris) : à priorité égale, " +
                "il change de tâche après chaque bloc pour équilibrer les équipes (« deux coups de pioche puis il part »). " +
                "6 : il reste, sauf si une autre tâche de même priorité a 5 ouvriers de moins. Ne change rien aux priorités.");
            ApplyPriorityStrength();
            KnowledgeReactive = Config.Bind("Reactivite", "RecalculImmediatApresChangement", true,
                "Recalcule la carte des zones accessibles dès qu'un bloc est posé/détruit ou le terrain creusé, " +
                "au lieu d'attendre la fin du délai fixe (jeu d'origine : 200 ticks = 6,7 s ; patch DLL : 45 ticks = 1,5 s).");
            KnowledgeMinDelay = Config.Bind("Reactivite", "DelaiMinimumSecondes", 0.2f,
                "Délai minimum entre deux recalculs, pour ne pas recalculer en boucle pendant un gros chantier.");
            KnowledgeMaxWaitTicks = Config.Bind("Reactivite", "AttenteMaxTicks", 45,
                "Délai maximum entre deux recalculs de la carte des zones accessibles, en ticks (30 par seconde). " +
                "Jeu d'origine : 200 (6,7 s) ; 45 = 1,5 s (ce que faisait le patch d'octets de la DLL). 0 = jeu d'origine (200).");
            SampleSelector = Config.Bind("Reactivite", "SelecteurParEchantillon", true,
                "Les chantiers choisissent leurs ouvriers avec le sélecteur « SampleSelector » en tenant compte de l'accès " +
                "(ce que faisait le patch d'octets de la DLL). Jeu d'origine : désactivé (sélecteur « First », sans vérifier l'accès).");
            SuperpositionsActives = Config.Bind("Fichiers du jeu (en memoire)", "Actives", true,
                "Applique en mémoire, au chargement, les modifications des scripts Lua, du Livre et des langues " +
                "(liste des tâches, nouveau chantier, vitesse x4, échelle, cristal bleu, budgets de chemins…). " +
                "Les fichiers du jeu sur le disque ne sont pas modifiés. Un fichier déjà patché par Appliquer-Patchs.ps1 est reconnu. " +
                "false = fichiers du jeu d'origine, et rien n'est publié pour eux dans le Lua : ni recette/ressource de la fournaise " +
                "magique (CsrOperableType), ni noms de chantiers (Project.CsrSummary, CsrSpeedLabel, icônes), ni commandes de menu " +
                "(Déplacer la brouette, garder le cristal bleu/purifié), ni copie du plan de l'abri. Échelle, portail, fournaise et " +
                "abri restent créés (pour charger une sauvegarde qui en contient) mais n'apparaissent plus dans les menus. " +
                "Nécessite de relancer le jeu.");
            NewBuildEachTime = Config.Bind("Construction", "NouveauChantierAChaqueFois", true,
                "Les boutons Blocs / Structures / Blueprints créent un NOUVEAU chantier au lieu de revenir au dernier " +
                "chantier Bâtir utilisé (InputModeController : UIGameObserver.projects.LastSelectedBuild). " +
                "Pour agrandir un chantier : le choisir dans la liste des tâches, puis Blocs.");
            DemolitionRefund = Config.Bind("Construction", "DemolitionRemboursee", true,
                "Quand tu fais démolir une structure (plan de démolition), son contenu tombe au sol et 100 % de ses " +
                "matériaux de construction sont rendus. Ne concerne pas les blocs/murs ni les destructions par l'ennemi.");
            DeliverCarried = Config.Bind("Construction", "LivrerCeQuIlPorte", true,
                "Un Bricktron qui a déjà des matériaux en main peut les apporter directement à un bloc du chantier " +
                "(le jeu d'origine refuse le bloc quand il a les mains pleines, et il va ranger ses matériaux).");
            HoldMaterialsSeconds = Config.Bind("Construction", "GarderMateriauxSecondes", 8f,
                "Quand un Bricktron d'un chantier « Bâtir » encore en cours se retrouve sans bloc avec des matériaux en main, " +
                "il les garde ce nombre de secondes avant d'aller les ranger. IGNORÉ depuis 0.19.3 (immobilisait les Bricktrons sans jamais servir).");
            LastAccessPenalty = Config.Bind("Construction", "PenaliteDernierAcces", 300,
                "Un bloc qui boucherait la dernière case libre d'où l'on peut poser un bloc voisin pas encore construit " +
                "passe derrière (1 étage = 10 points). Évite les blocs inaccessibles et les Bricktrons murés. 0 = désactivé.");
            ContinuityBonus = Config.Bind("Construction", "BonusContinuite", 30,
                "Bonus pour continuer près du dernier bloc pris (même hauteur ou plus bas), pour finir une zone avant " +
                "d'aller ailleurs. 0 = désactivé.");
            ContinuityRadius = Config.Bind("Construction", "RayonContinuite", 8f,
                "Distance (en cases) au-delà de laquelle le bonus de continuité tombe à 0.");
            RackFillFix = Config.Bind("Rangement", "CorrigerRemplissageRateliers", true,
                "Corrige le calcul du remplissage d'un râtelier (le jeu ne voyait que « vide » ou « au moins un kit complet »), " +
                "pour que les armes aillent compléter un râtelier entamé au lieu d'être éparpillées.");
            RackFillBonus = Config.Bind("Rangement", "BonusRatelierRempli", 20f,
                "Pour un kit complet rangé par un soldat : un râtelier plein compte comme s'il était plus proche de ce " +
                "nombre de cases (même poids que le jeu pour les armes seules). 0 = râtelier le plus proche, comme à l'origine.");
            MaxGameSpeed = Config.Bind("Vitesse", "VitesseMax", 4,
                "Le bouton « Vitesse x2 » fait défiler x1, x2, x3… jusqu'à cette vitesse. 2 = comportement d'origine. " +
                "Au-delà de 4, la physique et l'IA peuvent devenir saccadées.");
            StuckDelay = Config.Bind("Bloques", "DelaiSecondes", 30f,
                "Un ouvrier est signalé « bloqué » quand, pendant ce temps, tous les blocs de son chantier qu'il essaie sont " +
                "inaccessibles et qu'il n'en prend aucun. Un bandeau s'affiche en haut de l'écran. 0 = désactivé.");
            StuckKey = Config.Bind("Bloques", "TouchePourAllerVoir", KeyCode.F7,
                "Sélectionne le Bricktron bloqué suivant et y amène la caméra (un clic sur le bandeau fait pareil).");
            TakeOnlyNeeded = Config.Bind("Construction", "PrendreSeulementLeNecessaire", true,
                "Pour un bloc, un Bricktron ne prend que ce qu'il manque encore au bloc (le jeu d'origine prend tout ce " +
                "qu'il peut porter, jusqu'à 20, et rapporte ensuite le surplus).");
            ExtraNeighbourBlocks = Config.Bind("Construction", "BlocsVoisinsEnPlus", 3,
                "En plus du bloc visé, le Bricktron prend de quoi servir jusqu'à ce nombre de blocs voisins du même chantier " +
                "qui attendent le même matériau (et que personne d'autre n'a pris). 0 = seulement le bloc visé.");
            ExtraNeighbourRadius = Config.Bind("Construction", "RayonBlocsVoisins", 4f,
                "Distance maximale (en cases) d'un bloc voisin pour qu'on prenne de quoi le servir.");
            PalletFillBonus = Config.Bind("Rangement", "BonusPaletteRemplie", 30f,
                "Une palette déjà entamée attire les ressources du même type : une palette pleine compte comme si elle était " +
                "plus proche de ce nombre de cases. Le jeu ne le faisait que pour la pierre et les bûches (planches, fer, " +
                "verre… à 0). 0 = comportement d'origine.");
            PriorityUpKey = Config.Bind("Raccourcis", "MonterPriorite", KeyCode.KeypadPlus,
                "Monte la priorité du chantier sélectionné (comme le bouton du jeu, marche aussi en multijoueur).");
            PriorityDownKey = Config.Bind("Raccourcis", "BaisserPriorite", KeyCode.KeypadMinus,
                "Baisse la priorité du chantier sélectionné.");
            RepairWholeMap = Config.Bind("Reparation", "SurTouteLaCarte", true,
                "Une tâche « Réparation » répare tous les blocs abîmés de la carte, pas seulement ceux de sa zone. Il suffit d'en " +
                "créer une et d'y affecter quelques Bricktrons. Utilise la liste des briques abîmées du jeu (pas de parcours " +
                "de la carte). false = zone d'origine.");
            RackConsolidation = Config.Bind("Rangement", "RegrouperRateliers", true,
                "Quand un soldat ne trouve plus de râtelier avec la place pour tout son équipement, un ouvrier inactif déplace " +
                "les objets du râtelier le moins rempli vers les autres pour en libérer un.");
            RackTidyAlways = Config.Bind("Rangement", "RangerRateliersEnPermanence", true,
                "Les ouvriers inactifs regroupent aussi, en tâche de fond, les râteliers à moins de moitié pleins dans les plus " +
                "remplis, sans attendre qu'un soldat manque de place.");
            PrioritizeAttackers = Config.Bind("Soldats", "MemoireAttaqueSecondes", 10f,
                "Les soldats visent en priorité, parmi les ennemis à portée, ceux qui ont abîmé un bloc, une structure ou un " +
                "Bricktron depuis moins de ce nombre de secondes (au lieu du plus proche). 0 = choix d'origine.");
            ImproveMaxSearch = Config.Bind("Chemins", "EtapesAmeliorationChemin", 400,
                "Nombre maximum d'étapes pour améliorer un chemin trouvé (jeu d'origine : 100, codé en dur). " +
                "Plus grand = trajets plus directs, un peu plus de calcul. 100 = comportement d'origine.");

            SearchSpeed = Config.Bind("Deplacements", "CalculCheminMultiplicateur", 4f,
                "Mesuré en jeu : un calcul de chemin prenait 50 à 150 images (1 à 2,5 s, jusqu'à 16 s) parce que le jeu n'explore " +
                "que 160 à 400 cases par mise à jour du Bricktron, qui attend sur place pendant ce temps (arrêts, à-coups). " +
                "Multiplie ce nombre de cases par mise à jour pour tous les Bricktrons (pas les Corruptrons). 1 = jeu d'origine.");
            ImproveStepsPerUpdate = Config.Bind("Deplacements", "EtapesAmeliorationParMiseAJour", 8,
                "Étapes d'amélioration du chemin enchaînées dans une même mise à jour (jeu d'origine : 1 étape, puis attente).");
            CrossingDelay = Config.Bind("Deplacements", "AttenteAvantCroisement", 0.7f,
                "Un Bricktron bloqué par un allié (escalier ou couloir d'une case) le traverse après ce nombre de secondes " +
                "au lieu d'attendre puis de recalculer son chemin. 0 = jeu d'origine (seules certaines professions traversent).");
            StorageHeightPenalty = Config.Bind("Rangement", "PenaliteHauteurParBloc", 3f,
                "Pour choisir où ranger, chaque bloc de dénivelé entre le Bricktron et la palette compte comme ce nombre de " +
                "cases de distance en plus : les palettes du bas (ou du même étage) sont remplies avant celles en haut d'un " +
                "escalier. 0 = jeu d'origine (distance à vol d'oiseau).");
            Unstick = Config.Bind("Deplacements", "DegagerBricktronsCoinces", true,
                "Un Bricktron dont le pas suivant tombe sans arrêt sur une case sans sol (le jeu déclare alors son chemin bloqué " +
                "des dizaines de fois par seconde, au même endroit) est replacé sur la case libre la plus proche.");
            StallDiagnostic = Config.Bind("Deplacements", "JournalDesArrets", true,
                "Écrit toutes les 2 minutes dans le journal les arrêts en marche des Bricktrons (chargés ou non, sur un escalier, " +
                "en escalade, bousculade) et les endroits les plus touchés.");
            NoPathWait = Config.Bind("Deplacements", "CalculCheminSansAttente", true,
                "Le calcul du chemin commence dans la même mise à jour du Bricktron au lieu d'attendre la suivante " +
                "(un Bricktron n'est mis à jour que toutes les 15-25 images : c'était l'essentiel du temps d'arrêt). " +
                "Effet au prochain lancement du jeu.");
            LoadedSearchBoost = Config.Bind("Deplacements", "CalculCheminChargeMultiplicateur", 4f,
                "Un Bricktron chargé ne peut pas escalader : son chemin est beaucoup plus long à trouver, et le jeu ne calcule " +
                "qu'un petit nombre de cases par image (160 à 400) ; il attend sur place pendant le calcul, d'où les arrêts et " +
                "les à-coups. Multiplie ce budget par image pour les Bricktrons chargés. 1 = jeu d'origine.");
            // 0.20.3 : nouvelle clé, désactivée par défaut. Le pas en diagonale est refusé à l'exécution :
            // LocomotionMovementState.IsWalkable/IsNavigatable testent PathNodeRegistry.PermissionVers(case occupée,
            // case suivante), qui ne connaît que les 4 voisines → « vide » pour une diagonale → pas bloqué, attente,
            // chemin recalculé (lissé à nouveau) → boucle. Mesuré : 89-100 % des blocages sur une diagonale lissée.
            SmoothPaths = Config.Bind("Deplacements", "LissageDiagonales2", false,
                "EXPÉRIMENTAL, désactivé : les Bricktrons coupent en diagonale au lieu de marcher en escalier. " +
                "Le jeu refuse ces pas en diagonale (blocages et à-coups en boucle) ; ne pas activer pour l'instant.");
            ReservedPallets = Config.Bind("Rangement", "PalettesReservees", true,
                "Quand une palette est réglée sur « n'accepter que » une ressource, des ouvriers inactifs en retirent les autres " +
                "ressources et y apportent la ressource demandée depuis les palettes non réservées (le jeu d'origine attend " +
                "simplement qu'elle arrive).");
            ProjectCap = Config.Bind("Chantiers", "LimiteChantiers", 30,
                "Nombre maximum de chantiers/tâches (jeu d'origine : 15). Tous les joueurs d'une partie doivent avoir la même valeur.");
            EmptyProjectDelay = Config.Bind("Chantiers", "SupprimerVidesApresSecondes", 20f,
                "Un chantier Bâtir qui n'a plus aucun plan à construire (terminé, ou créé sans rien poser) et qui n'est pas " +
                "sélectionné est supprimé après ce délai ; ses ouvriers redeviennent libres. 0 = jamais (jeu d'origine).");
            LadderEnabled = Config.Bind("Echelle", "Activer", true,
                "Ajoute la structure « Échelle » (menu Structures, à poser contre un mur). À côté d'une échelle, " +
                "un Bricktron peut grimper même en portant des matériaux. Tous les joueurs d'une partie multijoueur doivent avoir le même réglage.");

            BlueCrystals = Config.Bind("Cristaux", "CristauxBleus", true,
                "Fait apparaître des filons de cristal bleu en profondeur quand on creuse (prévu par le studio, désactivé dans le jeu). " +
                "Tous les joueurs d'une partie multijoueur doivent avoir le même réglage.");
            PortalCrystals = Config.Bind("Cristaux", "PortailCristauxPurifies", 2, "Cristaux purifiés pour construire un portail.");
            PortalStones = Config.Bind("Cristaux", "PortailBlocsDePierre", 2, "Blocs de pierre pour construire un portail (0 = aucun).");
            PurifyCost = Config.Bind("Cristaux", "CristauxParPurification", 4,
                "Nombre de cristaux bleus pour 1 cristal purifié à la fournaise magique.");
            EnemyCrystalLevel = Config.Bind("Cristaux", "NiveauEnnemiCristal", 2,
                "Les ennemis de ce niveau ou plus (apparence violette) lâchent du cristal bleu au lieu de pierre à leur mort.");
            CrystalGlow = Config.Bind("Cristaux", "Lueur", true,
                "Halo et lumière bleus sur les palettes qui contiennent du cristal bleu ou purifié (comme le soufre).");
            BlueCrystalDepth = Config.Bind("Cristaux", "Profondeur", 20,
                "Les filons de cristal bleu apparaissent dans ce nombre de couches sous la surface rocheuse (jeu : 10). 0 = réglage du jeu.");
            BlueCrystalThreshold = Config.Bind("Cristaux", "Seuil", 0f,
                "Rareté des filons : 0 = valeur du plugin (0,62, filons visibles dans les falaises ; le jeu : 0,715). Plus bas = plus de cristaux, plus haut = moins.");
            LadderPassable = Config.Bind("Echelle", "CasesTraversables", false,
                "Rend les cases de l'échelle traversables (ancien comportement). Désactivé : on ne marche pas dans l'échelle, ce qui évite de tomber du haut du mur quand la colonne dépasse.");
            LadderClimbSpeed = Config.Bind("Echelle", "VitesseEscalade", 2f,
                "Le long d'une échelle, les Bricktrons grimpent ce nombre de fois plus vite (1 = comme un mur).");

            var h = new Harmony(Guid);
            try { Superpositions.Installer(h); }
            catch (Exception e) { Logger.LogError("Superpositions : installation échouée : " + e); }
            try
            {
                h.Patch(AccessTools.Method(typeof(Project), "Initialize"),
                    transpiler: new HarmonyMethod(typeof(Patches).GetMethod("SelectorTranspiler")));
                if (Patches.SelectorsReplaced == 0) Logger.LogWarning("Project.Initialize : aucun sélecteur remplacé (attendu : 1)");
                else Logger.LogInfo("Patch OK : Project.Initialize (" + Patches.SelectorsReplaced + " sélecteur(s) remplacé(s))");
            }
            catch (Exception e) { Logger.LogError("Transpiler Project.Initialize échoué : " + e.Message); }
            Patch(h, AccessTools.Method(typeof(BuildGoal), "PriorityFor", new[] { typeof(Labor), typeof(float).MakeByRefType() }),
                null, "BuildGoalPriorityPostfix");
            foreach (ConstructorInfo c in typeof(Task).GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                Patch(h, c, null, "TaskCtorPostfix");
            Patch(h, AccessTools.Method(typeof(SearchPathRequest), "InitSearch"), null, "InitSearchPostfix");
            try
            {
                h.Patch(AccessTools.Method(typeof(SearchPathRequest), "ConcludeSearch"),
                    postfix: new HarmonyMethod(typeof(Trajets).GetMethod("ConcludePostfix")));
                h.Patch(AccessTools.Method(typeof(SearchPathRequest), "LoopImprovePath"),
                    postfix: new HarmonyMethod(typeof(Trajets).GetMethod("LoopImprovePostfix")));
                h.Patch(AccessTools.Method(typeof(SearchPathRequest), "WorkLoop"),
                    prefix: new HarmonyMethod(typeof(Trajets).GetMethod("WorkLoopPrefix")));
                h.Patch(AccessTools.Method(typeof(SearchPathRequest), "ImproveLoop"),
                    prefix: new HarmonyMethod(typeof(Trajets).GetMethod("ImproveLoopPrefix")));
                Logger.LogInfo("Patch OK : calcul des chemins accéléré (cases par mise à jour, étapes d'amélioration enchaînées)");
            }
            catch (Exception e) { Logger.LogWarning("Mesure des calculs de chemin indisponible : " + e.Message); }
            // 0.40.1 : CsrSpeedLabel, CsrLadderIcon, CsrIcon et Project.CsrSummary ne servent qu'aux blocs Lua modifiés
            if (!Superpositions.Sauter("Noms de chantiers : CsrSpeedLabel, CsrLadderIcon, CsrIcon, Project.CsrSummary"))
            {
                try
                {
                    h.Patch(AccessTools.Method(typeof(Project), "RegisterClass", new[] { typeof(MoonSharp.Interpreter.Script) }),
                        postfix: new HarmonyMethod(typeof(ProjectLabels).GetMethod("RegisterClassPostfix")));
                    Logger.LogInfo("Patch OK : noms de chantiers (Project.CsrSummary pour Lua)");
                }
                catch (Exception e) { Logger.LogError("Noms de chantiers : patch échoué : " + e.Message); }
            }
            try
            {
                h.Patch(AccessTools.Method(typeof(BuildGoalProvider), "ReactToAcceptedGoal"),
                    postfix: new HarmonyMethod(typeof(Ordre).GetMethod("AcceptedPostfix")));
                Logger.LogInfo("Patch OK : ordre de construction (dernier accès, continuité)");
            }
            catch (Exception e) { Logger.LogError("Ordre de construction : patch échoué : " + e.Message); }
            try
            {
                if (!Rangement.Init()) throw new Exception("types du râtelier introuvables");
                h.Patch(AccessTools.Method(typeof(Brix.Game.Semantique.ToolRack.KitCount), "Fullness"),
                    prefix: new HarmonyMethod(typeof(Rangement).GetMethod("FullnessPrefix")));
                h.Patch(AccessTools.Method(typeof(Knowledge), "ClosestToolRackWithSpace"),
                    postfix: new HarmonyMethod(typeof(Rangement).GetMethod("ClosestRackPostfix")));
                Type pbt = AccessTools.TypeByName("Brix.Game.Semantique.PickupBonuses");
                MethodInfo pbInit = pbt == null ? null : AccessTools.Method(pbt, "Init");
                if (pbInit != null)
                {
                    h.Patch(pbInit, postfix: new HarmonyMethod(typeof(Rangement).GetMethod("PickupBonusesInitPostfix")));
                    Rangement.PickupBonusesInitPostfix(); // au cas où Init aurait déjà tourné
                }
                Logger.LogInfo("Patch OK : rangement des armes (remplissage des râteliers, choix du râtelier pour un kit)");
            }
            catch (Exception e) { Logger.LogError("Rangement des armes : patch échoué : " + e.Message); }
            try { Cristaux.Init(h); } catch (Exception e) { Logger.LogError("Cristaux : patch échoué : " + e.Message); }
            // v0.33 : plus de lueur sur le terrain (jeu ralenti) ; la lueur est sur les palettes (PaletteCristaux)
            try { Minage.Init(h); } catch (Exception e) { Logger.LogError("Minage : patch échoué : " + e.Message); }
            try { Portage.Init(h); } catch (Exception e) { Logger.LogError("Portage : patch échoué : " + e.Message); }
            try { Brouette.Init(h); } catch (Exception e) { Logger.LogError("Brouette : patch échoué : " + e.Message); }
            try { FournaiseMagique.Init(h); } catch (Exception e) { Logger.LogError("Fournaise magique : patch échoué : " + e.Message); }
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
            try
            {
                MethodInfo toggle = Vitesse.Init();
                if (toggle == null) throw new Exception("ClockConfig.ToggleClockSpeed introuvable");
                h.Patch(toggle, prefix: new HarmonyMethod(typeof(Vitesse).GetMethod("TogglePrefix")));
                Logger.LogInfo("Patch OK : vitesses de jeu jusqu'à x" + MaxGameSpeed.Value);
            }
            catch (Exception e) { Logger.LogError("Vitesses de jeu : patch échoué : " + e.Message); }
            try
            {
                Bloques.Init();
                gameObject.AddComponent<Bloques>();
                h.Patch(AccessTools.Method(typeof(BuildGoal), "IsMatchFor"),
                    postfix: new HarmonyMethod(typeof(Bloques).GetMethod("IsMatchForPostfix")));
                h.Patch(AccessTools.Method(typeof(BuildGoalProvider), "ReactToAcceptedGoal"),
                    postfix: new HarmonyMethod(typeof(Bloques).GetMethod("AcceptedPostfix")));
                Logger.LogInfo("Patch OK : signalement des Bricktrons bloqués (" + StuckKey.Value + ")");
            }
            catch (Exception e) { Logger.LogError("Bricktrons bloqués : patch échoué : " + e.Message); }
            try
            {
                MethodInfo find = Ramassage.FindOverload(), node = Ramassage.NodeMethod();
                if (find == null || node == null) throw new Exception("PickUpNode.FindAndPickUp introuvable");
                h.Patch(find, prefix: new HarmonyMethod(typeof(Ramassage).GetMethod("FindPrefix")),
                    postfix: new HarmonyMethod(typeof(Ramassage).GetMethod("FindPostfix")));
                h.Patch(node, prefix: new HarmonyMethod(typeof(Ramassage).GetMethod("NodePrefix")));
                Logger.LogInfo("Patch OK : ramassage limité au besoin du bloc");
            }
            catch (Exception e) { Logger.LogError("Ramassage : patch échoué : " + e.Message); }
            Priorites.Init();
            gameObject.AddComponent<Priorites>();
            Chantiers.Init();
            gameObject.AddComponent<Chantiers>();
            try { Escaliers.Init(h); Logger.LogInfo("Patch OK : croisement dans les escaliers, palettes du bas préférées"); }
            catch (Exception e) { Logger.LogError("Escaliers : patch échoué : " + e.Message); }
            try { Arrets.Init(h); gameObject.AddComponent<Arrets>(); Logger.LogInfo("Patch OK : journal des arrêts en marche"); }
            catch (Exception e) { Logger.LogError("Journal des arrêts : " + e.Message); }
            try
            {
                Reparation.Init(h);
                Logger.LogInfo("Patch OK : réparation sur toute la carte");
            }
            catch (Exception e) { Logger.LogError("Réparation : patch échoué : " + e.Message); }
            try
            {
                ReparationReseau.Init(h);
                Logger.LogInfo("Patch OK : points de vie des blocs synchronisés dès le premier changement (multijoueur)");
            }
            catch (Exception e) { Logger.LogError("Réparation réseau : patch échoué : " + e.Message); }
            try { Soldats.Init(h); }
            catch (Exception e) { Logger.LogError("Soldats : patch échoué : " + e.Message); }
            Livraison.Init();
            try
            {
                h.Patch(AccessTools.Method(typeof(BuildGoal), "IsMatchFor"),
                    postfix: new HarmonyMethod(typeof(Livraison).GetMethod("IsMatchForPostfix")));
                h.Patch(AccessTools.Method(typeof(IdleProject), "_GetInstruction"),
                    prefix: new HarmonyMethod(typeof(Livraison).GetMethod("IdleGetInstructionPrefix")));
                Logger.LogInfo("Patch OK : livraison des matériaux portés (BuildGoal.IsMatchFor, IdleProject._GetInstruction)");
            }
            catch (Exception e) { Logger.LogError("Livraison : patch échoué : " + e.Message); }
            try
            {
                h.Patch(AccessTools.Method(typeof(Brix.Game.Semantique.Recepteur), "MakeExclusive"),
                    postfix: new HarmonyMethod(typeof(Palettes).GetMethod("MakeExclusivePostfix")));
                Logger.LogInfo("Patch OK : palettes réservées (journal + remplissage par les ouvriers inactifs)");
            }
            catch (Exception e) { Logger.LogError("Palettes réservées : patch échoué : " + e.Message); }
            if (SmoothPaths.Value)
            {
                try
                {
                    h.Patch(AccessTools.Method(typeof(PathUnroll), "ConvertVoxelListToPath"),
                        postfix: new HarmonyMethod(typeof(Trajets).GetMethod("ConvertPostfix")));
                    Logger.LogInfo("Patch OK : trajets lissés (diagonales au lieu des escaliers)");
                }
                catch (Exception e) { Logger.LogError("Trajets : patch échoué : " + e.Message); }
            }
            if (DemolitionRefund.Value)
            {
                try
                {
                    h.Patch(AccessTools.Method(typeof(BuildGoal), "AntiBlueprintNode"),
                        postfix: new HarmonyMethod(typeof(Demolition).GetMethod("AntiBlueprintNodePostfix")));
                    h.Patch(AccessTools.Method(typeof(Brix.Game.Components.Blueprint), "MorphToObject"),
                        prefix: new HarmonyMethod(typeof(Demolition).GetMethod("MorphToObjectPrefix")));
                    Logger.LogInfo("Patch OK : démolition remboursée (BuildGoal.AntiBlueprintNode, Blueprint.MorphToObject)");
                }
                catch (Exception e) { Logger.LogError("Démolition remboursée : patch échoué : " + e.Message); }
            }
            if (NewBuildEachTime.Value)
            {
                Type imc = AccessTools.TypeByName("Brix.Input.InputModeController");
                // Bug du jeu d'origine : blueprintsPanelButtonPressed n'est jamais remis à zéro (contrairement aux
                // boutons Blocs/Structures) -> on le consomme à chaque utilisation.
                Patch(h, imc == null ? null : AccessTools.Method(imc, "BlueprintModeButtonPressed"), "ConsumeBlueprintsFlagPrefix", null);
                foreach (string m in new[] { "BricksModeButtonPressed", "StructuresModeButtonPressed", "BlueprintModeButtonPressed" })
                {
                    MethodInfo target = imc == null ? null : AccessTools.Method(imc, m);
                    if (target == null) { Logger.LogWarning("Introuvable : InputModeController." + m); continue; }
                    try
                    {
                        int before = Patches.LastBuildReadsReplaced;
                        h.Patch(target, transpiler: new HarmonyMethod(typeof(Patches).GetMethod("LastSelectedBuildTranspiler")));
                        Logger.LogInfo("Patch OK : InputModeController." + m + " (" + (Patches.LastBuildReadsReplaced - before) + " lecture(s) remplacée(s))");
                    }
                    catch (Exception e) { Logger.LogError("Transpiler " + m + " échoué : " + e.Message); }
                }
            }
            if (KnowledgeReactive.Value)
            {
                Patch(h, AccessTools.Method(typeof(TestPathfinding), "Rebuild"), null, "PathfindingRebuildPostfix");
                Patch(h, AccessTools.Method(typeof(KnowledgeUpdater), "ComputeDisjointRegionsNode"), "ComputeRegionsPrefix", null);
                Patch(h, AccessTools.Method(typeof(KnowledgeUpdater), "UpdateRegions"), null, "UpdateRegionsPostfix");
            }
            // Attente de KnowledgeUpdater : réactive si activé, sinon fixe (AttenteMaxTicks) ; remplace le patch d'octets.
            try
            {
                h.Patch(AccessTools.Method(typeof(KnowledgeUpdater), "CreateTree"),
                    transpiler: new HarmonyMethod(typeof(Patches).GetMethod("KnowledgeTreeTranspiler")));
                if (Patches.WaitsReplaced == 0) Logger.LogWarning("KnowledgeUpdater.CreateTree : aucune attente remplacée (attendu : 1)");
                else Logger.LogInfo("Patch OK : KnowledgeUpdater.CreateTree (" + Patches.WaitsReplaced + " attente(s) remplacée(s), "
                               + (KnowledgeReactive.Value ? "réactive" : "fixe") + ")");
            }
            catch (Exception e) { Logger.LogError("Transpiler KnowledgeUpdater échoué : " + e.Message); }
            Logger.LogInfo("IA améliorée active.");
        }

        // Les pondérations par type de projet sont des champs statiques de la structure ProjectPriority
        // (Build, Repair, Tunnel, Quarry, Harvest...). Chaque projet les copie à sa création :
        // on les modifie donc au démarrage, avant le chargement d'une partie.
        void ApplyPriorityStrength()
        {
            float k = PriorityStrength.Value;
            float loyal = TaskLoyalty.Value;
            int n = 0;
            foreach (FieldInfo f in typeof(ProjectPriority).GetFields(BindingFlags.Static | BindingFlags.Public))
            {
                if (f.FieldType != typeof(ProjectPriority) || f.IsInitOnly) continue;
                var w = (ProjectPriority)f.GetValue(null);
                if (w.manualBias == 0f) continue;
                w.manualBias *= k;
                if (loyal > w.isCurrent) w.isCurrent = loyal;
                f.SetValue(null, w);
                n++;
            }
            Logger.LogInfo("Priorités : effet de la priorité manuelle x" + k + ", fidélité à la tâche " + loyal + ", sur " + n + " types de projets.");
        }

        // F9 : relève la capacité de port des Bricktrons (pour étudier le transport).
        void LogCarryCapacity()
        {
            int shown = 0;
            foreach (Labor l in FindObjectsOfType<Labor>())
            {
                if (l == null || shown >= 3) continue;
                try
                {
                    object r = Member(l, "recepteur");
                    if (r == null) continue;
                    Logger.LogInfo(string.Format("[Transport] {0} : capacite={1} | contenu={2} | encombrement(max,contenu)={3}",
                        l.gameObject.name, Describe(Member(r, "BaseCapacity")), Describe(Member(r, "ContentDescription")),
                        Call(r, "GetProportionEncombrement")));
                    shown++;
                }
                catch (Exception e) { Logger.LogWarning("[Transport] " + e.Message); }
            }
            if (shown == 0) Logger.LogInfo("[Transport] aucun Bricktron trouvé (lance une partie).");
        }

        static object Member(object o, string name)
        {
            const BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;
            for (Type t = o.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo fi = t.GetField(name, f);
                if (fi != null) return fi.GetValue(o);
                PropertyInfo pi = t.GetProperty(name, f);
                if (pi != null) return pi.GetValue(o, null);
            }
            return null;
        }

        static object Call(object o, string name)
        {
            try
            {
                MethodInfo m = o.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                return m == null ? null : m.Invoke(o, null);
            }
            catch { return null; }
        }

        static string Describe(object d)
        {
            if (d == null) return "null";
            try
            {
                var sb = new System.Text.StringBuilder();
                var adj = d.GetType().GetProperty("Adjectifs").GetValue(d, null) as System.Collections.IEnumerable;
                if (adj != null)
                    foreach (object a in adj)
                    {
                        object q = a.GetType().GetProperty("quantifiable").GetValue(a, null);
                        object v = q == null ? null : q.GetType().GetProperty("valeur").GetValue(q, null);
                        sb.Append(a.GetType().Name).Append('=').Append(v).Append(' ');
                    }
                return sb.Length > 0 ? sb.ToString().Trim() : "(vide)";
            }
            catch { return d.ToString(); }
        }

        void Patch(Harmony h, MethodBase target, string prefix, string postfix)
        {
            if (target == null) { Logger.LogWarning("Méthode introuvable pour " + postfix); return; }
            try
            {
                h.Patch(target,
                    prefix == null ? null : new HarmonyMethod(typeof(Patches).GetMethod(prefix)),
                    postfix == null ? null : new HarmonyMethod(typeof(Patches).GetMethod(postfix)));
                Logger.LogInfo("Patch OK : " + target.DeclaringType.Name + "." + target.Name);
            }
            catch (Exception e) { Logger.LogError("Patch échoué " + target.Name + " : " + e.Message); }
        }

        void Update()
        {
            Echelle.Tick();
            if (Input.GetKeyDown(KeyCode.F9)) LogCarryCapacity();
            float secs = IdleResetSeconds.Value;
            if (secs <= 0f) return;
            float now = Time.time;
            if (now >= _nextRefresh)
            {
                _nextRefresh = now + 5f;
                try { _labors = FindObjectsOfType<Labor>(); } catch { _labors = new Labor[0]; }
            }
            if (now < _nextCheck) return;
            _nextCheck = now + 1f;

            Knowledge k = Knowledge.Instance;
            if (k == null) return;
            foreach (Labor l in _labors)
            {
                try
                {
                    if (l == null || !l.IsAvailable()) continue;
                    if (l.Activity != Activity.Idle && l.Activity != Activity.Chilling) continue;
                    if (now - l.LastWorkEndTime < secs) continue;
                    int id = l.GetInstanceID();
                    float last;
                    if (_lastReset.TryGetValue(id, out last) && now - last < secs) continue;
                    _lastReset[id] = now;
                    k.ResetExclusionsFor(l.gameObject, 0.01f);
                    _resetsSinceReport++;
                }
                catch { }
            }
            if (now >= _nextReport)
            {
                _nextReport = now + 60f;
                if (_resetsSinceReport > 0)
                    Logger.LogInfo("Inactivité : " + _resetsSinceReport + " Bricktron(s) relancé(s) dans la dernière minute.");
                _resetsSinceReport = 0;
            }
        }
    }

    public static class Patches
    {
        // BuildGoal.PriorityFor d'origine : hauteur*10 - 100 (bloc dessous manquant) - 10 (autre ouvrier) - distance.
        // On remplace le -10 « autre ouvrier » par -PenaliteBlocDejaVise.
        public static void BuildGoalPriorityPostfix(BuildGoal __instance, Labor labor, ref int __result)
        {
            int p = Plugin.CrowdPenalty.Value;
            if (p != 10)
            {
                try
                {
                    if (__instance.HasOtherWorkerAssigned(labor)) __result -= (p - 10);
                }
                catch { }
            }
            Ordre.Adjust(__instance, labor, ref __result);
        }

        // --- Chemins : lève la limite codée en dur ImproveMaxSearch = Min(100, MaxSearched)
        public static void InitSearchPostfix(SearchPathRequest __instance)
        {
            int v = Plugin.ImproveMaxSearch.Value;
            if (v > 100) __instance.ImproveMaxSearch = Math.Min(v, __instance.MaxSearched);
            Trajets.SearchStarted(__instance);
        }

        // --- Réactivité : la carte des zones accessibles se recalcule dès qu'un changement arrive
        public static volatile bool KnowledgeDirty;
        public static float LastRegionsUpdate = -1000f;
        public static int WaitsReplaced;
        static readonly object WaitState = new object();
        static int _maxWaitTicks = 45;

        public static void PathfindingRebuildPostfix(HashSet<Brix.Engine.XYZ> dirtyVoxels)
        {
            if (dirtyVoxels != null && dirtyVoxels.Count > 0) KnowledgeDirty = true;
        }

        public static void ComputeRegionsPrefix() { KnowledgeDirty = false; }

        public static void UpdateRegionsPostfix() { LastRegionsUpdate = Time.time; }

        // Remplace Node.WaitForTicks(N) par une attente qui se termine dès qu'un changement est signalé.
        public static Motus.Behavior.StaticNode MakeReactiveWait(int maxTicks)
        {
            _maxWaitTicks = WaitTicks(maxTicks);
            return Motus.Behavior.Node.WaitForCondition<object>(ShouldWake, WaitState);
        }

        static bool ShouldWake(object _)
        {
            float elapsed = Time.time - LastRegionsUpdate;
            if (elapsed >= _maxWaitTicks / 30f) return true;
            return KnowledgeDirty && elapsed >= Plugin.KnowledgeMinDelay.Value;
        }

        // Durée de l'attente : le réglage AttenteMaxTicks remplace la valeur de la DLL (200 d'origine, 45 si patchée).
        static int WaitTicks(int dll)
        {
            int v = Plugin.KnowledgeMaxWaitTicks.Value;
            return v > 0 ? v : 200;   // 200 = jeu d'origine, même si la DLL a été patchée (45)
        }

        public static Motus.Behavior.StaticNode MakeFixedWait(int ticks)
        {
            return Motus.Behavior.Node.WaitForTicks(WaitTicks(ticks));
        }

        public static IEnumerable<CodeInstruction> KnowledgeTreeTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo wait = AccessTools.Method(typeof(Motus.Behavior.Node), "WaitForTicks", new[] { typeof(int) });
            MethodInfo repl = typeof(Patches).GetMethod(Plugin.KnowledgeReactive.Value ? "MakeReactiveWait" : "MakeFixedWait");
            foreach (CodeInstruction ci in instructions)
            {
                if (ci.Calls(wait)) { ci.operand = repl; WaitsReplaced++; }
                yield return ci;
            }
        }

        // --- Sélecteur des chantiers (remplace le patch d'octets de Project.Initialize) :
        // GetSelectorFromType(First, store, false) -> GetSelectorFromType(SampleSelector, store, true).
        public static int SelectorsReplaced;

        public static GoalSelector ChooseSelector(GoalSelector.Type type, AIErrorsStore store, bool chooseWithAccess)
        {
            // Désactivé : comportement d'origine (First, sans accès), même si la DLL a été patchée par Appliquer-Patchs.ps1.
            bool echantillon = Plugin.SampleSelector.Value;
            return GoalSelector.GetSelectorFromType(echantillon ? GoalSelector.Type.SampleSelector : GoalSelector.Type.First,
                store, echantillon);
        }

        public static IEnumerable<CodeInstruction> SelectorTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo get = AccessTools.Method(typeof(GoalSelector), "GetSelectorFromType");
            MethodInfo repl = typeof(Patches).GetMethod("ChooseSelector");
            foreach (CodeInstruction ci in instructions)
            {
                if (ci.Calls(get)) { ci.operand = repl; SelectorsReplaced++; }
                yield return ci;
            }
        }

        // --- Construction : ne plus revenir au dernier chantier Bâtir ; le jeu en crée alors un nouveau.
        public static int LastBuildReadsReplaced;
        static FieldInfo _blueprintsFlag;

        public static void ConsumeBlueprintsFlagPrefix()
        {
            try
            {
                if (_blueprintsFlag == null)
                    _blueprintsFlag = AccessTools.Field(AccessTools.TypeByName("Brix.Input.InputModeController"), "blueprintsPanelButtonPressed");
                if (_blueprintsFlag != null) _blueprintsFlag.SetValue(null, false);
            }
            catch { }
        }

        public static Project NoLastSelectedBuild(object projects) { return null; }
        public static Project NoLastSelectedBuildStatic() { return null; }

        public static IEnumerable<CodeInstruction> LastSelectedBuildTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo repl = typeof(Patches).GetMethod("NoLastSelectedBuild");
            foreach (CodeInstruction ci in instructions)
            {
                var fi = ci.operand as FieldInfo;
                var mi = ci.operand as MethodInfo;
                bool isField = ci.opcode == System.Reflection.Emit.OpCodes.Ldfld && fi != null && fi.Name == "LastSelectedBuild";
                bool isGetter = (ci.opcode == System.Reflection.Emit.OpCodes.Call || ci.opcode == System.Reflection.Emit.OpCodes.Callvirt)
                                && mi != null && mi.Name == "get_LastSelectedBuild";
                if (ci.opcode == System.Reflection.Emit.OpCodes.Ldsfld && fi != null && fi.Name == "LastSelectedBuild")
                {
                    ci.opcode = System.Reflection.Emit.OpCodes.Call;
                    ci.operand = typeof(Patches).GetMethod("NoLastSelectedBuildStatic");
                    LastBuildReadsReplaced++;
                }
                else if (isField || isGetter)
                {
                    // L'instance (UIGameObserver.projects) est déjà sur la pile : on l'envoie à notre fonction.
                    ci.opcode = System.Reflection.Emit.OpCodes.Call;
                    ci.operand = repl;
                    LastBuildReadsReplaced++;
                }
                yield return ci;
            }
        }

        public static void TaskCtorPostfix(Task __instance)
        {
            if (Plugin.DelayOnFinished.Value >= 0) __instance.DelayOnFinished = Plugin.DelayOnFinished.Value;
            if (Plugin.DelayOnFail.Value >= 0) __instance.DelayOnFail = Plugin.DelayOnFail.Value;
        }
    }
}

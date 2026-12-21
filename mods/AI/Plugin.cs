// CastleStoryRework.AI — améliorations de l'IA des Bricktrons (BepInEx 5 + Harmony).
// Toutes les valeurs sont réglables dans BepInEx\config\fr.kiwisavage.castlestoryrework.ai.cfg (0 = désactivé).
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
    [BepInPlugin(Guid, "Castle Story Rework - Smarter Bricktrons", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "fr.kiwisavage.castlestoryrework.ai";
        public const string Version = "0.43.2";

        internal static ConfigEntry<float> IdleResetSeconds;
        internal static ConfigEntry<int> CrowdPenalty;
        internal static ConfigEntry<int> DelayOnFinished;
        internal static ConfigEntry<int> DelayOnFail;
        internal static ConfigEntry<float> PriorityStrength;
        internal static ConfigEntry<float> TaskLoyalty;
        internal static ConfigEntry<bool> KnowledgeReactive;
        internal static ConfigEntry<float> KnowledgeMinDelay;
        public static ConfigEntry<bool> SuperpositionsActives;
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
        internal static ConfigEntry<float> BackToWorkRetrySeconds;
        internal static ConfigEntry<float> PrioritizeAttackers;
        internal static ConfigEntry<int> ContinuityBonus;
        internal static ConfigEntry<float> ContinuityRadius;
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
        // 0.41.1 : délai propre à chaque Bricktron (doublé à chaque relance sans succès, plafond 120 s) et fin de son
        // dernier travail vue à la dernière relance (s'il a travaillé depuis, le délai repart au réglage)
        readonly Dictionary<int, float> _resetDelay = new Dictionary<int, float>();
        readonly Dictionary<int, float> _resetWorkEnd = new Dictionary<int, float>();
        readonly HashSet<int> _aliveIds = new HashSet<int>();
        readonly List<int> _deadIds = new List<int>();
        int _resetsSinceReport;

        void Awake()
        {
            Log = Logger;
            Commun.Rapport.Initialiser(this, Logger, "Smarter Bricktrons", Version);
            IdleResetSeconds = Config.Bind("Inactivite", "SecondesAvantNouvelEssai", 6f,
                "Un Bricktron disponible mais inactif depuis ce nombre de secondes oublie ses « cibles inaccessibles » " +
                "et réessaie. Sans succès, le délai de ce Bricktron double à chaque essai (6, 12, 24… jusqu'à 120 s) et " +
                "revient à cette valeur dès qu'il reprend une tâche. (Jeu d'origine : jamais tant qu'il ne réussit pas une tâche.) 0 = désactivé.");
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
                "(liste des tâches, nouveau chantier, vitesse x4, budgets de chemins…), pour ce plugin ET pour les plugins " +
                "Logistics et Arcane s'ils sont installés (échelle, brouette, cristal bleu…). " +
                "Les fichiers du jeu sur le disque ne sont pas modifiés. Un fichier déjà patché par Appliquer-Patchs.ps1 est reconnu. " +
                "false = fichiers du jeu d'origine, et rien n'est publié pour eux dans le Lua : ni noms de chantiers " +
                "(Project.CsrSummary, CsrSpeedLabel, icônes), ni, avec Logistics et Arcane, recette de la fournaise magique " +
                "(CsrOperableType), commandes de menu (Déplacer la brouette, garder le cristal bleu/purifié) ou copie du plan de l'abri. " +
                "Les structures de ces plugins restent créées (pour charger une sauvegarde qui en contient) mais n'apparaissent " +
                "plus dans les menus. Nécessite de relancer le jeu.");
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
            BackToWorkRetrySeconds = Config.Bind("Rangement", "RenvoiRetourAuTravailSecondes", 60f,
                "Touche X (« Retour au travail ») juste après le chargement d'une partie : tant que l'IA n'a pas fini son premier " +
                "calcul des régions, aucun râtelier ne paraît accessible et l'ordre de ranger l'équipement échoue (il fallait " +
                "rappuyer). L'ordre d'un soldat que l'IA ne connaît pas encore est renvoyé une fois, dès qu'elle le connaît, " +
                "pendant au plus ce nombre de secondes (hôte). Un autre ordre donné au soldat entre-temps annule le renvoi. " +
                "Jeu d'origine : pas de renvoi. 0 = désactivé.");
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
                "sélectionné et n'a plus d'ouvrier affecté est supprimé après ce délai (par l'hôte seulement en multijoueur). " +
                "Jeu d'origine : seulement au moment où on le désélectionne ou où son dernier ouvrier part. 0 = désactivé.");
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
                // 0.41.1 : survol des objectifs d'un chantier sélectionné puis disparu (NullReferenceException du jeu)
                h.Patch(AccessTools.Method(typeof(Project), "lua_GetGoalCount"),
                    finalizer: new HarmonyMethod(typeof(ProjectLabels).GetMethod("GetGoalCountFinalizer")));
                Logger.LogInfo("Patch OK : Project.GetGoalCount (chantier disparu → 0 objectif au lieu d'une erreur)");
            }
            catch (Exception e) { Logger.LogWarning("Project.GetGoalCount : patch échoué : " + e.Message); }
            try
            {
                // 0.41.1 : le bloc vraiment retenu (fin de GoalSelector), plus chaque bloc évalué (ReactToAcceptedGoal)
                h.Patch(AccessTools.Method(typeof(GoalSelector), "GoalIsRejected"),
                    postfix: new HarmonyMethod(typeof(Ordre).GetMethod("SelectedPostfix")));
                Logger.LogInfo("Patch OK : ordre de construction (dernier accès, continuité sur le bloc retenu)");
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
            try
            {
                // Touche X juste après le chargement : ordre renvoyé quand les régions de l'IA connaissent le soldat
                h.Patch(AccessTools.Method(typeof(Brix.Game.AI.Nodes.ToolNode), "GoStoreTools", new[] { typeof(Labor), typeof(Accessoire) }),
                    prefix: new HarmonyMethod(typeof(RetourTravail).GetMethod("GoStoreToolsPrefix")));
                h.Patch(AccessTools.Method(typeof(Labor), "BestToolRackToStore"),
                    postfix: new HarmonyMethod(typeof(RetourTravail).GetMethod("BestToolRackToStorePostfix")));
                // Tout autre ordre reçu entre-temps annule le renvoi (Labor.SendOrder appelle BaseLabor.SendOrder)
                h.Patch(AccessTools.Method(typeof(BaseLabor), "SendOrder", new[] { typeof(Task), typeof(Labor.DecisionSource) }),
                    prefix: new HarmonyMethod(typeof(RetourTravail).GetMethod("SendOrderPrefix")));
                Logger.LogInfo("Patch OK : retour au travail (X) renvoyé après le premier calcul des régions de l'IA ("
                               + (BackToWorkRetrySeconds.Value > 0f ? BackToWorkRetrySeconds.Value + " s au plus" : "désactivé") + ")");
            }
            catch (Exception e) { Logger.LogError("Retour au travail : patch échoué : " + e.Message); }
            try { Minage.Init(h); } catch (Exception e) { Logger.LogError("Minage : patch échoué : " + e.Message); }
            try { Portage.Init(h); } catch (Exception e) { Logger.LogError("Portage : patch échoué : " + e.Message); }
            // 0.41.0 : échelles et brouette (plugin Logistique), cristal bleu, fournaise magique et portail (plugin Magique)
            // ne sont plus dans ce plugin ; ils s'y branchent par LiensChemin, Icones, Portage.MainsVides, Minage.Bruts,
            // Fabrique et Superpositions.Enregistrer.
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
                // 0.41.1 : passe en dernier, après la livraison directe (Livraison.IsMatchForPostfix), pour voir la
                // réponse finale ; « bloc pris » vient de la fin de la sélection (Ordre.SelectedPostfix)
                h.Patch(AccessTools.Method(typeof(BuildGoal), "IsMatchFor"),
                    postfix: new HarmonyMethod(typeof(Bloques).GetMethod("IsMatchForPostfix")) { priority = Priority.Last });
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
            // Toujours actif, sans réglage : dans le jeu d'origine, une exception dans une action de fin d'image fige toutes
            // les suivantes (panneaux Structures/Blocs qui ne s'ouvrent plus, sélection perdue) ; aucune raison de le couper.
            try { if (RelaisProtege.Patch(h)) Logger.LogInfo("Patch OK : Neo.Relais (actions de fin d'image protégées ; toujours actif, sans réglage : le jeu d'origine se bloque sans lui)"); }
            catch (Exception e) { Logger.LogError("Relais protégés : patch échoué : " + e.Message); }
            // Toujours actif : une file d'atelier sauvegardée avec une recette disparue bloquait l'atelier (exception à
            // chaque rafraîchissement).
            try
            {
                h.Patch(AccessTools.Method(typeof(Brix.Game.Components.CraftingState), "ArrayToRecipe"),
                    prefix: new HarmonyMethod(typeof(Fabrique).GetMethod("ArrayToRecipePrefix")));
                Logger.LogInfo("Patch OK : CraftingState.ArrayToRecipe (recettes inconnues de la file ignorées)");
            } catch (Exception e) { Logger.LogError("File d'atelier : patch échoué : " + e.Message); }
            try
            {
                h.Patch(AccessTools.Method(typeof(Brix.Engine.Architecte), "OnLoadError"),
                    prefix: new HarmonyMethod(typeof(ErreurChargement).GetMethod("OnLoadErrorPrefix")));
                Logger.LogInfo("Patch OK : Architecte.OnLoadError (exception de chargement recopiée dans ce journal)");
            }
            catch (Exception e) { Logger.LogError("Erreur de chargement : patch échoué : " + e.Message); }
            try
            {
                h.Patch(AccessTools.Method(typeof(Brix.Lua.LuaExtenders), "ToDynValue", new[] { typeof(List<Brix.Game.Components.RecipeInfo>), typeof(MoonSharp.Interpreter.Script) }),
                    prefix: new HarmonyMethod(typeof(Fabrique).GetMethod("ToDynValuePrefix")));
                Logger.LogInfo("Patch OK : LuaExtenders.ToDynValue (recettes invalides retirées de l'affichage Lua)");
            }
            catch (Exception e) { Logger.LogError("Recettes Lua : patch échoué : " + e.Message); }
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

        // 0.41.0 : Start() vient après tous les Awake du Chainloader, la liste des plugins est donc complète.
        // Une IA mise à jour seule ne charge plus le contenu déplacé dans Logistique et Magique : on le dit clairement.
        void Start()
        {
            try
            {
                var infos = BepInEx.Bootstrap.Chainloader.PluginInfos;
                if (!infos.ContainsKey(Commun.Rapport.PrefixeGuid + "logistique"))
                    Logger.LogWarning("Plugin Logistique absent ou trop ancien (avant 0.1.2, ancien identifiant : il ne se charge pas) : les échelles et brouettes des sauvegardes ne seront pas chargées. Installez ou mettez à jour CastleStoryRework_Logistics (anciennement CastleStoryRework_Logistique).");
                if (!infos.ContainsKey(Commun.Rapport.PrefixeGuid + "magique"))
                    Logger.LogWarning("Plugin Magique absent ou trop ancien (avant 0.2.1, ancien identifiant : il ne se charge pas) : les cristaux, la fournaise magique et les portails des sauvegardes ne seront pas chargés. Installez ou mettez à jour CastleStoryRework_Arcane (anciennement CastleStoryRework_Magique).");
            }
            catch (Exception e) { Logger.LogWarning("Vérification des plugins Logistique/Magique impossible : " + e.Message); }
        }

        void Update()
        {
            Fabrique.Tick();
            RetourTravail.Tick();
            if (Input.GetKeyDown(KeyCode.F9)) LogCarryCapacity();
            float secs = IdleResetSeconds.Value;
            if (secs <= 0f) return;
            float now = Time.time;
            if (now >= _nextRefresh)
            {
                _nextRefresh = now + 5f;
                try { _labors = FindObjectsOfType<Labor>(); } catch { _labors = new Labor[0]; }
                PurgeResets();
            }
            if (now < _nextCheck) return;
            _nextCheck = now + 1f;

            Knowledge k = Knowledge.Instance;
            if (k == null) return;
            foreach (Labor l in _labors)
            {
                try
                {
                    if (l == null) continue;
                    int id = l.GetInstanceID();
                    // 0.41.1 : au travail (ou un travail terminé depuis la dernière relance) : délai remis au réglage
                    bool idle = l.IsAvailable() && (l.Activity == Activity.Idle || l.Activity == Activity.Chilling);
                    float workEnd = l.LastWorkEndTime, seen;
                    if (!idle || (_resetWorkEnd.TryGetValue(id, out seen) && workEnd > seen)) { _resetDelay.Remove(id); _resetWorkEnd.Remove(id); }
                    if (!idle) continue;
                    if (now - workEnd < secs) continue;
                    float delay, last;
                    if (!_resetDelay.TryGetValue(id, out delay)) delay = secs;
                    if (_lastReset.TryGetValue(id, out last) && now - last < delay) continue;
                    _lastReset[id] = now;
                    _resetWorkEnd[id] = workEnd;
                    _resetDelay[id] = Mathf.Min(delay * 2f, Mathf.Max(secs, 120f));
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

        // 0.41.1 : oublie les Bricktrons disparus (morts, partie quittée) : les dictionnaires ne grossissent plus sans fin
        void PurgeResets()
        {
            _aliveIds.Clear();
            foreach (Labor l in _labors) if (l != null) _aliveIds.Add(l.GetInstanceID());
            _deadIds.Clear();
            foreach (int id in _lastReset.Keys) if (!_aliveIds.Contains(id)) _deadIds.Add(id);
            foreach (int id in _deadIds) { _lastReset.Remove(id); _resetDelay.Remove(id); _resetWorkEnd.Remove(id); }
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

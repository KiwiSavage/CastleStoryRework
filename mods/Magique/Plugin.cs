// CastleStoryRework.Magique — cristal bleu, fournaise magique, portail (BepInEx 5 + Harmony). Nécessite le plugin IA
// (Castle Story Rework), qui fournit les outils communs (Fabrique, LiensChemin, Icones, Portage, Minage, Superpositions).
// Réglages : BepInEx\config\fr.kiwisavage.castlestoryrework.magique.cfg (repris une fois de l'ancien fichier de l'IA).
using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Magique
{
    [BepInPlugin(Guid, "Castle Story Rework - Arcane", Version)]
    [BepInDependency(CastleStoryRework.AI.Plugin.Guid, "0.43.2")] // 0.42.0 : nouveau nom de DLL (CastleStoryRework.SmarterBricktrons), référencée par ce plugin ; version minimale : une IA 0.40.x contient encore ce contenu (identifiants Csr en double) ; 0.41.1 : correctifs GetGoalCount et Icones ; 0.41.2 : SourceLiens.Pilote (Bricktron tenu devant le voile) ; 0.41.3 : nouveaux GUID, Migration lit aussi la copie des anciens réglages ; 0.43.2 : SourceLiens.CoutTrajet (coût des passages de portail dans le calcul de chemin)
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "fr.kiwisavage.castlestoryrework.magique";
        public const string Version = "0.3.5";

        internal static ConfigEntry<bool> BlueCrystals;
        internal static ConfigEntry<float> BlueCrystalThreshold;
        internal static ConfigEntry<int> BlueCrystalDepth;
        internal static ConfigEntry<bool> CrystalGlow;
        internal static ConfigEntry<int> EnemyCrystalLevel;
        internal static ConfigEntry<int> PurifyCost, PortalCrystals, PortalStones;
        // 0.1.1 : section « Apparence magique » (autel de la fournaise, arche du portail)
        internal static ConfigEntry<bool> FournaiseAutel, FournaiseLumiere, PortailArche, PortailEffetsPassage, PortailLumiere;
        internal static ConfigEntry<int> PortailLucioles, FournaiseLucioles;
        // 0.1.1 : section « Portails » (ordre « traverser »)
        internal static ConfigEntry<bool> PortailOrdreTraverser;
        // 0.2.0 : attente devant le voile avant la téléportation (décision 3 de la fiche portail)
        internal static ConfigEntry<float> PortailDelaiPassage;
        internal static ConfigEntry<int> PortailCoutTrajet;
        internal static ConfigEntry<bool> JournalDetaille;
        // 0.2.0 : section « Mage bâtisseur » (docs/design/mage-batisseur.md)
        internal static ConfigEntry<bool> MageActif, MageSpecialise, MageLigneDeVue, MageLumiere, MageSon, MageOrbite;
        internal static ConfigEntry<string> MageSonSort, MageSonPose;
        internal static ConfigEntry<int> MagePortee, MagePorteePose, MageHorsPortee, MageKitCristaux, MageKitPlanches, MageKitTissus, MageLucioles, MageCharges;
        internal static ConfigEntry<float> MageVitesseVol, MageSouplesseCape;
        internal static BepInEx.Logging.ManualLogSource Log;

        float _prochainCristal;

        void Awake()
        {
            Log = Logger;
            Commun.Rapport.Initialiser(this, Logger, "Arcane", Version);
            BlueCrystals = Config.Bind("Cristaux", "CristauxBleus", true,
                "Fait apparaître des filons de cristal bleu en profondeur quand on creuse (prévu par le studio, désactivé dans le jeu). " +
                "Jeu d'origine : aucun filon. Tous les joueurs d'une partie multijoueur doivent avoir le même réglage.");
            PortalCrystals = Config.Bind("Cristaux", "PortailCristauxPurifies", 2, "Cristaux purifiés pour construire un portail.");
            PortalStones = Config.Bind("Cristaux", "PortailBlocsDePierre", 2, "Blocs de pierre pour construire un portail (0 = aucun).");
            PurifyCost = Config.Bind("Cristaux", "CristauxParPurification", 4,
                "Nombre de cristaux bleus pour 1 cristal purifié à la fournaise magique.");
            EnemyCrystalLevel = Config.Bind("Cristaux", "NiveauEnnemiCristal", 2,
                "Les ennemis de ce niveau ou plus (apparence violette) lâchent du cristal bleu au lieu de pierre à leur mort. " +
                "Jeu d'origine : pierre.");
            CrystalGlow = Config.Bind("Cristaux", "Lueur", true,
                "Halo et lumière bleus sur les palettes qui contiennent du cristal bleu ou purifié (comme le soufre).");
            BlueCrystalDepth = Config.Bind("Cristaux", "Profondeur", 20,
                "Les filons de cristal bleu apparaissent dans ce nombre de couches sous la surface rocheuse (jeu : 10). 0 = réglage du jeu.");
            BlueCrystalThreshold = Config.Bind("Cristaux", "Seuil", 0f,
                "Rareté des filons : 0 = valeur du plugin (0,62, filons visibles dans les falaises ; le jeu : 0,715). " +
                "Plus bas = plus de cristaux, plus haut = moins.");
            FournaiseAutel = Config.Bind("Apparence magique", "FournaiseAutel", true,
                "Apparence d'autel à cristal flottant pour la fournaise magique (désactivé : fournaise teintée en bleu, apparence d'avant). " +
                "Le changement prend effet au prochain lancement du jeu (le plan et l'objet sont créés une fois avec la même valeur). Avant 0.1.1 : désactivé.");
            FournaiseLumiere = Config.Bind("Apparence magique", "FournaiseLumiere", true,
                "Lumière bleue du cristal central, qui pulse pendant la fabrication. Avant 0.1.1 : aucune lumière.");
            FournaiseLucioles = Config.Bind("Apparence magique", "FournaiseLucioles", 6,
                new ConfigDescription("Nombre de lucioles qui montent en spirale vers le cristal central pendant la fabrication (0 = aucune). " +
                    "Purement visuelles, avec les étincelles aspirées par le cristal et l'éclair à chaque cristal produit. Avant 0.1.1 : aucune.",
                    new AcceptableValueRange<int>(0, 12)));
            PortailArche = Config.Bind("Apparence magique", "PortailArche", true,
                "Arche de pierre avec cristaux incrustés et voile animé (désactivé : arche en bois d'avant). " +
                "Décide aussi du volume : l'arche de pierre occupe 3 cases de haut (case au-dessus de l'arche bloquée), l'arche en bois 2. " +
                "Multijoueur : même valeur pour tous les joueurs. Le changement prend effet au prochain lancement du jeu. Avant 0.1.1 : désactivé.");
            PortailLucioles = Config.Bind("Apparence magique", "PortailLucioles", 4,
                new ConfigDescription("Nombre de lucioles qui flottent autour de chaque portail (0 = aucune). Purement visuelles. Avant 0.1.1 : 0.",
                    new AcceptableValueRange<int>(0, 12)));
            PortailEffetsPassage = Config.Bind("Apparence magique", "PortailEffetsPassage", true,
                "Lucioles et son d'apparition au départ et à l'arrivée (désactivé : bris de cristal, comme avant 0.1.1). " +
                "Vus par tous les joueurs depuis 0.2.0 (chaque invité détecte lui-même le saut d'un Bricktron d'un portail à l'autre ; " +
                "avant 0.2.0 : sur l'hôte seulement).");
            PortailLumiere = Config.Bind("Apparence magique", "PortailLumiere", true,
                "Lumière bleue du voile. Avant 0.1.1 : aucune lumière.");
            PortailOrdreTraverser = Config.Bind("Portails", "PortailOrdreTraverser", true,
                "Un clic d'ordre (clic simple) sur un portail fait traverser les Bricktrons sélectionnés (la roue du clic droit maintenu a aussi un bouton « Traverser le portail »). " +
                "Avec plusieurs destinations, le clic simple mène à la plus proche ; le choix se fait dans la roue (sous-menu « Traverser le portail », " +
                "un bouton par destination, 8 au plus). Désactivé (jeu d'origine) : ils marchent jusqu'au portail " +
                "sans le traverser ; les passages automatiques par le chemin et le bouton de la roue restent. Clic simple : hôte de la " +
                "partie seulement (en multijoueur, les clics des invités gardent le comportement du jeu ; la roue marche pour tous).");
            PortailDelaiPassage = Config.Bind("Portails", "PortailDelaiPassage", 0.6f,
                new ConfigDescription("Secondes pendant lesquelles un Bricktron reste immobile devant le voile, aspiré par les lucioles, " +
                    "avant d'être téléporté. Ordre annulé, Bricktron tué ou portail détruit pendant ce temps : il n'est pas téléporté. " +
                    "Décidé par l'hôte seulement. Avant 0.2.0 : 0 (passage instantané). 0 = désactivé.",
                    new AcceptableValueRange<float>(0f, 2f)));
            // retour en jeu du 21/12 (« ils préfèrent y aller à pied ») : le calcul de chemin du jeu comptait toute la distance
            // entre les deux portails, et son estimation fonçait vers le but sans voir le portail (LiensRaccourcis du plugin IA)
            PortailCoutTrajet = Config.Bind("Portails", "PortailCoutTrajet", 3,
                new ConfigDescription("Longueur, en cases de marche, comptée pour un passage de portail dans le calcul de chemin des Bricktrons. " +
                    "Plus petit = portail préféré plus souvent à la marche. Le calcul de chemin vise aussi les portails qui rapprochent du but, " +
                    "même s'ils sont dans une autre direction. Pris en compte en une seconde. Décidé par l'hôte (chemins calculés chez lui). " +
                    "Jeu d'origine : sans objet ; avant 0.3.4 : la distance entre les deux portails, comme à pied. -1 = désactivé (calcul d'avant).",
                    new AcceptableValueRange<int>(-1, 50)));
            // relecture 0.1.1 : relevés volumineux du journal (hiérarchie des objets du portail et de la fournaise, environ
            // 90 lignes au démarrage) réservés au diagnostic
            JournalDetaille = Config.Bind("Diagnostic", "JournalDetaille", false,
                "Écrit dans le journal la hiérarchie complète des objets créés (portail, fournaise magique : objet et plan), " +
                "environ 90 lignes au démarrage, utile pour un rapport de bug d'apparence. Jeu d'origine : sans objet. " +
                "Désactivé par défaut.");
            const string M = "Mage bâtisseur";
            MageActif = Config.Bind(M, "Actif", true,
                "Recette du kit de mage bâtisseur à l'atelier de magie et lévitation des matériaux. Désactivé (jeu d'origine) : " +
                "pas de recette, une baguette déjà fabriquée n'a aucun effet. Recette : prochain lancement ; lévitation : immédiate. " +
                "Multijoueur : même valeur pour tous. Jeu d'origine : désactivé (le mage n'existe pas).");
            // retour en jeu du 18/12 (« il se comporte comme les autres ») : portées agrandies, clés renommées pour que les
            // nouvelles valeurs par défaut s'appliquent aussi aux fichiers déjà créés (anciennes clés Portee / PorteePose)
            MagePortee = Config.Bind(M, "PorteeSources", 20,
                new ConfigDescription("Distance maximale (cases) entre le mage et le stockage d'où il fait voler les matériaux. " +
                    "Au-delà, il va les chercher à pied puis revient poser à distance. " +
                    "Jeu d'origine : sans objet (un ouvrier va chercher à pied).", new AcceptableValueRange<int>(4, 32)));
            MagePorteePose = Config.Bind(M, "PorteeDePose", 11,
                new ConfigDescription("Distance maximale (cases) entre le mage et le bloc qu'il pose à distance. Plus loin, il marche " +
                    "vers le bloc seulement jusqu'à cette distance, puis pose par magie. " +
                    "0 = désactivé : il va au pied du bloc comme un ouvrier. Jeu d'origine : 0.", new AcceptableValueRange<int>(0, 16)));
            MageCharges = Config.Bind(M, "ChargesPorteesParMagie", 3,
                new ConfigDescription("Charges portées par magie : objets que le mage fait venir à chaque sort, même si le bloc n'en " +
                    "demande qu'un ; les suivantes servent aux blocs suivants sans repasser au stockage. La capacité d'un Bricktron " +
                    "pour cette ressource reste la limite du jeu (relevé dans le journal). Hôte seulement. 1 = jeu d'origine " +
                    "(seulement ce que demande le bloc).", new AcceptableValueRange<int>(1, 3)));
            MageOrbite = Config.Bind(M, "OrbiteDesCharges", true,
                "Les charges portées (3 au plus) gravitent autour du buste du mage, dans un halo bleu, avec une faible lueur et une " +
                "luciole chacune, au lieu de l'objet tenu du jeu. Sur chaque machine qui a le plugin. Désactivé : affichage du jeu " +
                "(objet tenu). Jeu d'origine : désactivé.");
            MageSouplesseCape = Config.Bind(M, "SouplesseCape", 0.6f,
                new ConfigDescription("Souplesse de la cape du mage : 0 = rigide (forme de repos, sans simulation), 1 = très souple. " +
                    "Elle flotte derrière lui quand il marche ou tourne et retombe au repos ; calcul seulement si elle est visible et à moins de 60 m. " +
                    "Visuel local, sur chaque machine qui a le plugin. Jeu d'origine : sans objet (pas de cape).",
                    new AcceptableValueRange<float>(0f, 1f)));
            MageVitesseVol = Config.Bind(M, "VitesseVol", 6f,
                new ConfigDescription("Vitesse des matériaux en vol (cases par seconde). Jeu d'origine : sans objet.",
                    new AcceptableValueRange<float>(2f, 20f)));
            MageHorsPortee = Config.Bind(M, "HorsPortee", 0,
                new ConfigDescription("Aucun stockage à portée : 0 = il va chercher à pied, 1 = il laisse le chantier aux ouvriers. " +
                    "Jeu d'origine : sans objet (à pied).", new AcceptableValueRange<int>(0, 1)));
            MageSpecialise = Config.Bind(M, "Specialise", true,
                "Le mage ne fait que construire : il refuse aussi le rangement, les détritus, la transformation et la réparation " +
                "(désactivé : il fait ces travaux d'ouvrier). Il travaille aux ateliers (billot, forge, métier à tisser…) avec l'outil de l'atelier en main, puis reprend sa baguette. Dans les deux cas, il refuse toujours le terrassement (creuser, miner, aplanir), " +
                "la récolte (abattre, cueillir), les escaliers (BuildStairsGoal) et les démolitions de plan. " +
                "Jeu d'origine : désactivé (un ouvrier fait tout).");
            MageLigneDeVue = Config.Bind(M, "LigneDeVue", false,
                "Le stockage doit être visible depuis le mage (aucun bloc entre les deux). Jeu d'origine : sans objet. Désactivé par défaut.");
            MageKitCristaux = Config.Bind(M, "KitCristauxPurifies", 2,
                new ConfigDescription("Coût du kit de mage bâtisseur (cristaux purifiés). Les trois coûts font au moins 3 ingrédients (un par pièce : " +
                    "baguette, cape, chapeau) ; s'il en manque, des planches sont ajoutées (journal). Prochain lancement ; multijoueur : même valeur pour tous. " +
                    "Jeu d'origine : sans objet.", new AcceptableValueRange<int>(1, 10)));
            MageKitPlanches = Config.Bind(M, "KitPlanches", 1,
                new ConfigDescription("Coût du kit de mage bâtisseur (planches, 0 = aucune). Les trois coûts font au moins 3 ingrédients (un par pièce : " +
                    "baguette, cape, chapeau) ; s'il en manque, des planches sont ajoutées (journal). Prochain lancement ; multijoueur : même valeur pour tous. " +
                    "Jeu d'origine : sans objet.", new AcceptableValueRange<int>(0, 10)));
            MageKitTissus = Config.Bind(M, "KitTissus", 1,
                new ConfigDescription("Coût du kit de mage bâtisseur (tissus, 0 = aucun). Les trois coûts font au moins 3 ingrédients (un par pièce : " +
                    "baguette, cape, chapeau) ; s'il en manque, des planches sont ajoutées (journal). Prochain lancement ; multijoueur : même valeur pour tous. " +
                    "Jeu d'origine : sans objet.", new AcceptableValueRange<int>(0, 5)));
            MageLucioles = Config.Bind(M, "Lucioles", 3,
                new ConfigDescription("Lucioles qui suivent chaque objet en vol (0 = aucune) ; avec OrbiteDesCharges, une luciole par charge en orbite. " +
                    "Purement visuelles : celles des vols chez l'hôte seulement, celles de l'orbite sur chaque machine qui a le plugin. Jeu d'origine : 0.",
                    new AcceptableValueRange<int>(0, 8)));
            MageLumiere = Config.Bind(M, "Lumiere", true,
                "Lueur bleue au-dessus du mage pendant le sort (chez l'hôte seulement) et faible lueur bleue des charges en orbite " +
                "(sur chaque machine qui a le plugin). Jeu d'origine : aucune.");
            MageSon = Config.Bind(M, "Son", true,
                "Sons du sort : « Son du sort » au lancement (au plus toutes les 3 s par mage) et, s'il est renseigné, « Son de pose » à l'arrivée de chaque objet. Jeu d'origine : sans objet.");
            MageSonSort = Config.Bind(M, "Son du sort", "Alchemist_Attack_Prepare",
                "Évènement sonore du jeu joué au lancement du sort (vide = aucun). Le son d'apparition « Bricktron_Spawn » est réservé au cristal et au portail et n'est pas accepté. Autres essais possibles : Warlock_Shoot_Prepare, Artificier_Shoot. Jeu d'origine : sans objet.");
            MageSonPose = Config.Bind(M, "Son de pose", "",
                "Évènement sonore du jeu joué en plus quand un objet volant arrive au chantier (vide = aucun, par défaut : le jeu joue déjà son propre son de pose). Essai possible : Bricktron_Places_Block. Jeu d'origine : sans objet.");
            Migration.Reprendre(Config, Logger, "Magique", BlueCrystals, PortalCrystals, PortalStones, PurifyCost,
                EnemyCrystalLevel, CrystalGlow, BlueCrystalDepth, BlueCrystalThreshold);
            AnciennesClesMage(M);

            // Blocs Lua/Livre/langues (fournaise, portail, cristal purifié, tri du cristal bleu) : avant le chargement des Lua
            try { Superpositions.Enregistrer(typeof(Plugin).Assembly, "Magique", 2, Logger); }
            catch (Exception e) { Logger.LogError("Superpositions : enregistrement échoué : " + e.Message); }

            Fabrique.BoisRepris += Portail.RefreshUv;
            // le cristal bleu est une ressource brute (carrières, tunnels : tri « garder »)
            if (!Minage.Bruts.Contains("BlueCrystal")) Minage.Bruts.Add("BlueCrystal");
            try { IconesMagique.Enregistrer(); }
            catch (Exception e) { Logger.LogError("Icônes : enregistrement échoué : " + e.Message); }

            var h = new Harmony(Guid);
            try { Cristaux.Init(h); } catch (Exception e) { Logger.LogError("Cristaux : patch échoué : " + e.Message); }
            // v0.33 : plus de lueur sur le terrain (jeu ralenti) ; la lueur est sur les palettes (PaletteCristaux)
            try { FournaiseMagique.Init(h); } catch (Exception e) { Logger.LogError("Fournaise magique : patch échoué : " + e.Message); }
            // 0.2.0 : mage bâtisseur (après la fournaise : sa recette Lua est publiée après celle du cristal purifié)
            try { MageBatisseur.Init(h); } catch (Exception e) { Logger.LogError("Mage bâtisseur : patch échoué : " + e.Message); }
            try { PresentoirMage.Init(h); } catch (Exception e) { Logger.LogError("Mage bâtisseur : patch du présentoir échoué : " + e.Message); }
            try { FournaiseRoue.Init(h); } catch (Exception e) { Logger.LogError("Fournaise magique : patch de la roue échoué : " + e.Message); }
            try { Magique.FournaiseAutel.Init(h); } catch (Exception e) { Logger.LogError("Fournaise magique : patch du feu échoué : " + e.Message); }
            try { Capacites.Init(h); } catch (Exception e) { Logger.LogError("Capacités : patch du registre échoué : " + e.Message); }
            // 0.1.1 : suivi de la construction des portails (journal)
            try
            {
                h.Patch(AccessTools.Method(typeof(Brix.Game.Components.Blueprint), "OnReceivedNewItem"),
                    postfix: new HarmonyMethod(typeof(PortailSuivi).GetMethod("OnReceivedNewItemPostfix")));
                Logger.LogInfo("Patch OK : Blueprint.OnReceivedNewItem (suivi des plans de portail)");
            }
            catch (Exception e) { Logger.LogError("Portail : patch du suivi des plans échoué : " + e.Message); }
            try
            {
                h.Patch(AccessTools.Method(typeof(Brix.Game.Components.Blueprint), "MorphToObject"),
                    postfix: new HarmonyMethod(typeof(PortailSuivi).GetMethod("MorphToObjectPostfix")));
                Logger.LogInfo("Patch OK : Blueprint.MorphToObject (suivi des plans de portail)");
            }
            catch (Exception e) { Logger.LogError("Portail : patch de la transformation des plans échoué : " + e.Message); }
            try { LiensChemin.Enregistrer(new Portail.Source()); }
            catch (Exception e) { Logger.LogError("Portail : liens de chemin échoués : " + e.Message); }
            // 0.2.0 : un Bricktron tué pendant le délai de passage n'est pas téléporté
            try
            {
                h.Patch(AccessTools.Method(typeof(Brix.Game.AI.Locomotion4), "Die"),
                    prefix: new HarmonyMethod(typeof(Portail).GetMethod("DiePrefix")));
                Logger.LogInfo("Patch OK : Locomotion4.Die (délai de passage du portail annulé à la mort)");
            }
            catch (Exception e) { Logger.LogError("Portail : patch de Locomotion4.Die échoué (le délai s'annule quand même si le Bricktron disparaît) : " + e.Message); }
            // 0.1.1 : ordre « traverser » (clic d'ordre sur un portail, roue) et bandeau de messages
            try { PortailRoue.Init(h); } catch (Exception e) { Logger.LogError("Portail : patch de la roue échoué : " + e.Message); }
            try { PortailOrdre.Init(h); gameObject.AddComponent<PortailMenu>(); }
            catch (Exception e) { Logger.LogError("Portail : patch de l'ordre « traverser » échoué : " + e.Message); }
        }

        // Clés renommées dans le cycle 0.2.0 (Portee → PorteeSources, PorteePose → PorteeDePose) pour que les nouvelles
        // valeurs par défaut s'appliquent : les anciennes sont retirées du fichier (orphelines), sans reprendre leur
        // valeur (14 et 6, les anciens défauts, auraient annulé le changement demandé). Une seule fois : ensuite absentes.
        void AnciennesClesMage(string section)
        {
            try
            {
                var prop = AccessTools.Property(typeof(ConfigFile), "OrphanedEntries");
                var orph = prop != null ? prop.GetValue(Config, null) as System.Collections.Generic.Dictionary<ConfigDefinition, string> : null;
                if (orph == null) return;
                string[] cles = { "Portee", "PorteePose" };
                var retirees = new System.Text.StringBuilder();
                for (int i = 0; i < cles.Length; i++)
                {
                    var def = new ConfigDefinition(section, cles[i]);
                    string val;
                    if (!orph.TryGetValue(def, out val)) continue;
                    orph.Remove(def);
                    retirees.Append(retirees.Length > 0 ? ", " : "").Append(cles[i]).Append(" = ").Append(val);
                }
                if (retirees.Length == 0) return;
                Config.Save();
                Logger.LogInfo("[Mage] anciennes clés retirées du fichier de réglages (" + retirees + ") : remplacées par PorteeSources et PorteeDePose.");
            }
            catch (Exception e) { Logger.LogWarning("[Mage] anciennes clés Portee / PorteePose non retirées : " + e.Message); }
        }

        void Update()
        {
            if (Time.realtimeSinceStartup >= _prochainCristal) { _prochainCristal = Time.realtimeSinceStartup + 5f; Cristaux.Enable(); }
            FournaiseMagique.Tick();
            FournaiseRoue.Tick();
            Portail.Tick();
            PortailOrdre.Tick();
            PortailRoue.Tick();
            Magique.PortailArche.Tick();
            PortailSuivi.Tick();
            PaletteCristaux.Tick();
            CristauxSurvol.Tick();
            PaletteBleue.Tick();
            Capacites.Tick();
            PortagePurifie.Tick();
            MageBatisseur.Tick();
            PiecesEgarees.Tick();
        }
    }
}

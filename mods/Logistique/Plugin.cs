// CastleStoryRework.Logistique — échelles et brouette (BepInEx 5 + Harmony). Nécessite le plugin IA (Castle Story Rework),
// qui fournit les outils communs (Fabrique, LiensChemin, Icones, Portage, Superpositions).
// Réglages : BepInEx\config\fr.kiwisavage.castlestoryrework.logistique.cfg (repris une fois de l'ancien fichier de l'IA).
using System;
using System.Reflection;
using MoonSharp.Interpreter;
using BepInEx;
using BepInEx.Configuration;
using Brix.Game.AI;
using HarmonyLib;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Logistique
{
    [BepInPlugin(Guid, "Castle Story Rework - Logistics", Version)]
    [BepInDependency(CastleStoryRework.AI.Plugin.Guid, "0.43.1")] // 0.43.1 : Ouvriers.TientPosition (« Tenir sa position », brouette 0.2.2) ; 0.42.0 : nouveau nom de DLL (CastleStoryRework.SmarterBricktrons), référencée par ce plugin ; version minimale : une IA 0.40.x contient encore ce contenu (identifiants Csr en double) ; 0.41.1 : correctifs GetGoalCount et Icones ; 0.41.2 : SourceLiens.Pilote, Ouvriers.Exclus (rails et wagons) ; 0.41.3 : nouveaux GUID, Migration lit aussi la copie des anciens réglages
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "fr.kiwisavage.castlestoryrework.logistique";
        public const string Version = "0.2.3";

        internal static ConfigEntry<bool> LadderEnabled;
        internal static ConfigEntry<float> LadderClimbSpeed;
        internal static ConfigEntry<bool> LadderPassable;
        internal static ConfigEntry<int> GrimpeursParColonne;
        internal static ConfigEntry<int> SeuilBrouette;
        internal static ConfigEntry<bool> OrdresBrouette, AttendrePleineDefaut;
        internal static ConfigEntry<bool> OutilsActiver, AccelererConstruction;
        internal static ConfigEntry<float> MultiplicateurFer, MultiplicateurRenforce, PrioriteTachesOutil;
#if CSR_ESSAI   // pont-levis, herse, rails et wagons : version d'essai seulement (non testés en jeu, pas publiés)
        internal static ConfigEntry<bool> PassagesActiver;
        internal static ConfigEntry<float> PassagesDuree, PassagesAttente;
        internal static ConfigEntry<int> SoliditeHerse;
        internal static ConfigEntry<bool> RailsActiver;
        internal static ConfigEntry<int> CapaciteWagon, SeuilWagon, DistanceStockage;
        internal static ConfigEntry<float> DelaiDepart, VitessePoussee;
#endif
        internal static BepInEx.Logging.ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            Commun.Rapport.Initialiser(this, Logger, "Logistics", Version);
            LadderEnabled = Config.Bind("Echelle", "Activer", true,
                "Ajoute la structure « Échelle » (menu Structures, à poser contre un mur). À côté d'une échelle, " +
                "un Bricktron peut grimper même en portant des matériaux. Jeu d'origine : pas d'échelle. " +
                "Tous les joueurs d'une partie multijoueur doivent avoir le même réglage.");
            LadderPassable = Config.Bind("Echelle", "CasesTraversables", false,
                "Rend les cases de l'échelle traversables (ancien comportement). Désactivé : on ne marche pas dans l'échelle, " +
                "ce qui évite de tomber du haut du mur quand la colonne dépasse.");
            LadderClimbSpeed = Config.Bind("Echelle", "VitesseEscalade", 2f,
                "Le long d'une échelle, les Bricktrons grimpent ce nombre de fois plus vite (1 = comme un mur).");
            // 0.1.2 (rapport du 18/12 : plusieurs Bricktrons sur la même échelle, blocages en masse aux deux bouts)
            GrimpeursParColonne = Config.Bind("Echelle", "GrimpeursParColonne", 1,
                "Nombre de Bricktrons à la fois sur une même colonne d'échelles (montée et descente confondues) ; les suivants " +
                "attendent leur tour au bout de l'échelle sans être comptés comme bloqués. Jeu d'origine : sans objet (pas d'échelle). " +
                "0 = sans limite (ancien comportement : plusieurs Bricktrons superposés sur l'échelle).");
            Migration.Reprendre(Config, Logger, "Logistique", LadderEnabled, LadderPassable, LadderClimbSpeed);
            SeuilBrouette = Config.Bind("Brouette", "SeuilVidage", 12,
                "Nombre d'objets à partir duquel une brouette posée est ramenée au stockage le plus proche pour y être vidée " +
                "(elle l'est aussi après 20 s sans nouveau dépôt). Le vidage est confié à son ouvrier dès qu'il est libre, " +
                "sinon à un ouvrier sans travail proche. Jeu d'origine : pas de brouette ; Logistique 0.1.0 : seulement quand " +
                "le jeu la jugeait pleine, ce qui n'arrivait presque jamais. 0 = seulement quand elle est vraiment pleine.");
            OrdresBrouette = Config.Bind("Brouette", "OrdresRoue", true,
                "Ajoute à la roue de la brouette (clic droit) trois ordres : « Attendre qu'elle soit pleine » / « Vider dès que " +
                "possible », « Laisser ici » et « Vider ». Ordres réservés à l'hôte d'une partie à plusieurs. Le mode et la place " +
                "ne sont pas sauvegardés. Jeu d'origine : pas de brouette ; Logistique 0.1.1 : seulement « Déplacer ». " +
                "false = boutons cachés et mode « Attendre » ignoré.");
            AttendrePleineDefaut = Config.Bind("Brouette", "AttendrePleineParDefaut", false,
                "Mode des brouettes à la construction et au chargement d'une partie : true = elles ne partent vider que pleines " +
                "(seuil SeuilVidage), sans la règle des 20 s. Se change brouette par brouette dans sa roue. Jeu d'origine : pas " +
                "de brouette ; Logistique 0.1.1 : false (pleine ou 20 s sans dépôt).");
            OutilsActiver = Config.Bind("Outils améliorés", "Activer", true,
                "Deux trousses d'outils à forger (fer, renforcée) et à ranger au râtelier : un ouvrier qui en porte une " +
                "prend des outils teintés et travaille plus vite. false = recettes absentes de la forge et trousses sans effet. " +
                "Pris en compte au prochain chargement d'une partie (au plus tard au redémarrage du jeu). Jeu d'origine : false (pas d'outils améliorés) ; Logistique 0.1.1 : idem. " +
                "Tous les joueurs d'une partie multijoueur doivent avoir le même réglage.");
            MultiplicateurFer = Config.Bind("Outils améliorés", "MultiplicateurFer", 1.5f,
                new ConfigDescription("Vitesse des gestes de travail (abattre, miner, creuser, terrasser) d'un ouvrier portant " +
                "la trousse de fer. 1 = aucun effet. Jeu d'origine : 1 ; Logistique 0.1.1 : pas d'outils améliorés. " +
                "Même valeur pour tous les joueurs.", new AcceptableValueRange<float>(1f, 3f)));
            MultiplicateurRenforce = Config.Bind("Outils améliorés", "MultiplicateurRenforce", 2f,
                new ConfigDescription("Vitesse des gestes de travail d'un ouvrier portant la trousse renforcée. 1 = aucun effet. " +
                "Jeu d'origine : 1 ; Logistique 0.1.1 : pas d'outils améliorés. Même valeur pour tous les joueurs.",
                new AcceptableValueRange<float>(1f, 4f)));
            AccelererConstruction = Config.Bind("Outils améliorés", "AccelererConstruction", true,
                "Accélère aussi les coups de marteau (construction, réparation) et le travail aux engins de siège. " +
                "false = seulement la hache et la pioche. Jeu d'origine : false ; Logistique 0.1.1 : pas d'outils améliorés.");
            PrioriteTachesOutil = Config.Bind("Outils améliorés", "PrioriteTachesOutil", 3f,
                new ConfigDescription("Bonus de priorité qu'un ouvrier portant une trousse donne aux tâches qui demandent un outil " +
                "accéléré par la trousse (abattre, miner, creuser, terrasser ; construire et réparer si AccelererConstruction) " +
                "quand il choisit son travail. Un cran de priorité du joueur (basse, moyenne, haute) vaut 4 : sous 4, les priorités " +
                "du joueur passent avant ; 8 ou plus les dépasse. 0 = désactivé. Jeu d'origine : 0 (pas de trousse) ; " +
                "Logistique 0.2.2 : 0. Hôte seulement.", new AcceptableValueRange<float>(0f, 12f)));
#if CSR_ESSAI
            PassagesActiver = Config.Bind("Pont-levis et herse", "Activer", true,
                "Ajoute deux structures au menu, à côté de la porte lourde : le pont-levis (franchit un fossé, se lève depuis sa " +
                "roue pour couper l'accès) et la herse (grille de fer, baissée = personne ne passe). false = absents du menu au " +
                "prochain chargement, ceux déjà construits restent ouverts. Jeu d'origine : pas de pont-levis ni de herse. " +
                "Tous les joueurs d'une partie multijoueur doivent avoir le plugin et le même réglage.");
            PassagesDuree = Config.Bind("Pont-levis et herse", "DureeManoeuvre", 9f,
                new ConfigDescription("Durée en secondes pour lever ou abaisser le pont-levis (la herse tombe en 1,5 s). Pendant " +
                "l'abaissement, le passage reste fermé. Jeu d'origine : pas de pont-levis.", new AcceptableValueRange<float>(2f, 30f)));
            PassagesAttente = Config.Bind("Pont-levis et herse", "AttenteLibre", 10f,
                new ConfigDescription("Quand on lève le pont, nombre de secondes au plus pendant lesquelles il attend que vos " +
                "Bricktrons quittent le tablier (les ennemis, eux, tombent). La herse attend au plus 5 s. 0 = fermeture immédiate. " +
                "Jeu d'origine : pas de pont-levis ni de herse.", new AcceptableValueRange<float>(0f, 30f)));
            SoliditeHerse = Config.Bind("Pont-levis et herse", "SoliditeHerse", 150,
                new ConfigDescription("Points de vie de la herse en pourcentage de ceux de la porte lourde. Pris en compte au " +
                "prochain démarrage du jeu. Jeu d'origine : pas de herse (porte lourde = 100).", new AcceptableValueRange<int>(50, 300)));
            RailsActiver = Config.Bind("Rails et wagons", "Activer", true,
                "Ajoute trois structures au menu : le rail, le rail en pente et le wagon. Les rails voisins se relient en une " +
                "voie ; le wagon, chargé à un bout par les porteurs qui passent, est poussé par un ouvrier jusqu'à l'autre bout " +
                "et vidé dans le stockage le plus proche. false = absents du menu au prochain chargement, rails et wagons déjà " +
                "construits gardés mais immobiles. Jeu d'origine : pas de rails. Tous les joueurs d'une partie multijoueur " +
                "doivent avoir le plugin et le même réglage.");
            CapaciteWagon = Config.Bind("Rails et wagons", "CapaciteWagon", 24,
                new ConfigDescription("Nombre d'objets au-delà duquel le wagon n'accepte plus rien (il part). Jeu d'origine : " +
                "pas de rails.", new AcceptableValueRange<int>(8, 64)));
            SeuilWagon = Config.Bind("Rails et wagons", "SeuilWagon", 16,
                new ConfigDescription("Nombre d'objets à partir duquel le wagon part vers l'autre bout de la voie. 0 = seulement " +
                "plein ou après le délai. Jeu d'origine : pas de rails.", new AcceptableValueRange<int>(0, 64)));
            DelaiDepart = Config.Bind("Rails et wagons", "DelaiDepart", 30f,
                new ConfigDescription("Secondes sans nouveau dépôt après lesquelles un wagon chargé part quand même. 0 = " +
                "désactivé (seuil ou plein seulement). Jeu d'origine : pas de rails.", new AcceptableValueRange<float>(0f, 300f)));
            VitessePoussee = Config.Bind("Rails et wagons", "VitessePoussee", 1.2f,
                new ConfigDescription("Vitesse du wagon poussé : 1,3 m/s multiplié par cette valeur (le pousseur marche, il ne " +
                "court pas). Jeu d'origine : pas de rails.", new AcceptableValueRange<float>(0.5f, 3f)));
            DistanceStockage = Config.Bind("Rails et wagons", "DistanceStockage", 12,
                new ConfigDescription("Au bout de la voie, le wagon est vidé dans le stockage le plus proche à moins de ce " +
                "nombre de cases ; sans stockage à cette distance, il attend. Jeu d'origine : pas de rails.",
                new AcceptableValueRange<int>(4, 40)));
#endif

            // Blocs Lua/Livre/langues (menus de l'échelle et de la brouette) : avant le chargement des Lua
            try { Superpositions.Enregistrer(typeof(Plugin).Assembly, "Logistique", 1, Logger); }
            catch (Exception e) { Logger.LogError("Superpositions : enregistrement échoué : " + e.Message); }

            Fabrique.BoisRepris += Echelle.RefaireUv;
            Fabrique.BoisRepris += Brouette.RefreshUv;
#if CSR_ESSAI
            Fabrique.BoisRepris += PassageVisuel.RefaireUv;
#endif
            // celui qui pousse une brouette n'a rien dans les mains : sa charge est montrée dans la caisse
            Portage.MainsVides.Add(r => Brouette.IsPushing(r.GetComponent<Labor>()));
            try { IconesLogistique.Enregistrer(); }
            catch (Exception e) { Logger.LogError("Icônes : enregistrement échoué : " + e.Message); }

            var h = new Harmony(Guid);
            try { Brouette.Init(h); } catch (Exception e) { Logger.LogError("Brouette : patch échoué : " + e.Message); }
            BrouetteSurvol.Init(h);   // 0.1.2 : survol des brouettes et wagons (tout le contenu) ; try/catch interne
            try { BrouetteOrdres.Init(h); } catch (Exception e) { Logger.LogError("Brouette : ordres de la roue, initialisation échouée : " + e.Message); }   // 0.1.2 : commandes de la roue enregistrées au plus tard au test du tag « Brouette »
            gameObject.AddComponent<BrouetteBandeau>();   // 0.1.2 : messages des ordres de la roue (BrouetteOrdres)
            try { PrioriteOutils.Init(h); } catch (Exception e) { Logger.LogError("Outils améliorés : priorité des porteurs de trousse : " + e.Message); }
            try { OutilsAmeliores.Init(h); } catch (Exception e) { Logger.LogError("Outils améliorés : initialisation échouée : " + e.Message); }
#if CSR_ESSAI
            // Marqueur lu par outils\Construire-Paquets.ps1, qui refuse de mettre cette DLL dans un paquet.
            Logger.LogWarning("Logistique : version d'essai (pont-levis, herse, rails et wagons compilés, non publiés)");
            try { Passages.Init(h); } catch (Exception e) { Logger.LogError("Pont-levis et herse : initialisation échouée : " + e.Message); }
            try { Rails.Init(h); } catch (Exception e) { Logger.LogError("Rails et wagons : initialisation échouée : " + e.Message); }
#else
            // Version publiée : les entrées du menu ajoutées par les blocs 5 et 6 de Superpositions/remplacements.txt
            // (pont-levis, herse, rails, wagon) n'apparaissent que si la globale Lua ne vaut pas true.
            try
            {
                Type lc = AccessTools.TypeByName("Brix.Lua.LuaCrafting");
                MethodInfo reg = lc == null ? null : AccessTools.Method(lc, "Register");
                if (reg == null) throw new Exception("LuaCrafting.Register introuvable");
                h.Patch(reg, postfix: new HarmonyMethod(typeof(Plugin).GetMethod("SansEssaiLuaPostfix")) { priority = Priority.Low });
                Logger.LogInfo("Patch OK : LuaCrafting.Register (pont-levis, herse, rails et wagons absents du menu)");
            }
            catch (Exception e) { Logger.LogError("Menu sans pont-levis ni rails : patch échoué : " + e.Message); }
#endif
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

#if !CSR_ESSAI
        public static void SansEssaiLuaPostfix(object[] __args)
        {
            try
            {
                Script script = __args != null && __args.Length > 0 ? __args[0] as Script : null;
                if (script == null) return;
                script.Globals.Set("CsrPassagesInactifs", DynValue.True);
                script.Globals.Set("CsrRailsInactifs", DynValue.True);
            }
            catch { }
        }
#endif

        void Update()
        {
            Echelle.Tick();
            Brouette.Tick();
            OutilsAmeliores.Tick();
#if CSR_ESSAI
            Passages.Tick();
            Rails.Tick();
#endif
        }
    }
}

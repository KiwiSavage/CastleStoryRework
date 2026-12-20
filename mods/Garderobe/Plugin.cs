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
// V2 (fenêtre de la garde-robe, GarderobeFenetre.cs) :
//  - total de points, six paliers avec leur contenu (miniatures rendues à l'exécution, Miniatures.cs, ou silhouettes
//    incorporées, Ressources.cs), déblocage du prochain palier (second clic de confirmation) ;
//  - ouverte depuis le menu de l'écran titre (copie du bouton « Options », BoutonTitre), la roue dentée du HUD
//    (GameMenu.lua) ou le menu Échap (bouton IMGUI) ; habillage aux couleurs du jeu (Habillage.cs) ;
//  - pause du jeu en solo tant qu'elle est ouverte (PauseFenetre).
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
        public const string Version = "0.1.2";
        const string Section = "Garde-robe";

        internal static ConfigEntry<bool> Activer, PointsBacASable, BandeauGains, ApparencesAuHasard, JournalDetaille,
            RemettreAZero, RetirerToutesTenues, ToutDebloquer, BoutonEcranTitre, BoutonEnPartie, PauseFenetre, ConfirmerDeblocage, MiniaturesRendues;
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
            RetirerToutesTenues = Config.Bind(Section, "RetirerToutesTenues", false,
                "Case qui se décoche seule : cocher deux fois en 10 s retire chapeau, teinte, sac et prénom de TOUS les " +
                "Bricktrons de votre faction (comme « Tout retirer (tous) » dans la roue du Bricktron). Points et paliers " +
                "débloqués inchangés. En partie seulement : cochée à l'écran titre, elle se décoche sans rien faire. " +
                "Jeu d'origine : sans objet.");
            ToutDebloquer = Config.Bind(Section, "ToutDebloquer", false,
                "Pour les essais : tous les paliers sont considérés comme débloqués tant que la case est cochée, sans toucher " +
                "au total de points ni au fichier. Jeu d'origine : sans objet.");

            BoutonEcranTitre = Config.Bind(Section, "BoutonEcranTitre", true,
                "Bouton « Garde-robe » dans le menu de l'écran titre, sous « Options » (copie du bouton du jeu ; en repli, bouton " +
                "en bas à gauche) : voir ses points et débloquer des paliers sans lancer de partie. Jeu d'origine : sans objet. " +
                "false = pas de bouton à l'écran titre.");
            BoutonEnPartie = Config.Bind(Section, "BoutonEnPartie", true,
                "Bouton « Garde-robe » dans le menu de la roue dentée du HUD et sous le menu Échap, en partie. Jeu d'origine : " +
                "sans objet. false = fenêtre accessible seulement depuis l'écran titre (l'habillage reste dans la roue du Bricktron).");
            PauseFenetre = Config.Bind(Section, "PauseFenetre", true,
                "Met la partie en pause (la pause du jeu) tant que la fenêtre de la garde-robe est ouverte, en solo seulement ; " +
                "jamais en multijoueur. Jeu d'origine : sans objet. false = la partie continue derrière la fenêtre.");
            ConfirmerDeblocage = Config.Bind(Section, "ConfirmerDeblocage", true,
                "Dans la fenêtre de la garde-robe, « Débloquer » demande un second clic dans les 5 s (« Confirmer »). " +
                "Jeu d'origine : sans objet. false = un seul clic débloque.");
            MiniaturesRendues = Config.Bind(Section, "MiniaturesRendues", true,
                "Miniatures des objets de la fenêtre rendues en 3D à partir des modèles du jeu (une par image à l'ouverture, " +
                "gardées en mémoire). Jeu d'origine : sans objet. false = silhouettes dessinées, sans rendu.");

            RemettreAZero.SettingChanged += (s, e) => Points.DemandeRemiseAZero();
            RetirerToutesTenues.SettingChanged += (s, e) => CaseRetirerToutesTenues();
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
            try { GarderobeFenetre.Init(h); } catch (Exception e) { Logger.LogError("Garderobe : patchs de la fenêtre échoués : " + e); }
            try { Ressources.EnregistrerIcone(); } catch (Exception e) { Logger.LogError("Garderobe : icône du bouton non enregistrée : " + e.Message); }
        }

        // case F1 « RetirerToutesTenues » : se décoche seule ; deux fois en 10 s = tenues de tous ses Bricktrons retirées.
        // En partie seulement (sur l'écran titre, aucun Bricktron : on journalise et on ne fait rien).
        static void CaseRetirerToutesTenues()
        {
            if (!RetirerToutesTenues.Value) return;
            RetirerToutesTenues.Value = false;
            try
            {
                if (!Sources.NiveauPret || GarderobeFenetre.EcranTitre)
                {
                    Log.LogInfo("[Garde-robe] « RetirerToutesTenues » cochée hors partie : rien à retirer, case décochée.");
                    return;
                }
                Apparence.DemandeToutRetirerTous(true);
            }
            catch (Exception e) { Log.LogWarning("[Garde-robe] « RetirerToutesTenues » : " + e.Message); }
        }

        // une erreur d'un Tick n'empêche pas les suivants ; chacun n'est journalisé qu'une fois (bit de _erreursTick)
        int _erreursTick;

        void Erreur(int bit, string quoi, Exception e)
        {
            if ((_erreursTick & bit) != 0) return;
            _erreursTick |= bit;
            Logger.LogError("Garderobe : " + quoi + " : " + e);
        }

        void Update()
        {
            if (!Demarre) return;
            // la fenêtre d'abord : Échap la ferme avant que le reste ne réagisse
            try { GarderobeFenetre.Tick(); } catch (Exception e) { Erreur(1, "fenêtre (Tick)", e); }
            try { BoutonTitre.Tick(); } catch (Exception e) { Erreur(256, "bouton du menu titre (Tick)", e); }
            try { Sources.Tick(); } catch (Exception e) { Erreur(2, "points (Tick)", e); }
            try { GarderobeRoue.Tick(); } catch (Exception e) { Erreur(4, "roue (Tick)", e); }
            try { Apparence.Tick(); } catch (Exception e) { Erreur(8, "apparences (Tick)", e); }
            try { Compagnon.Tick(); } catch (Exception e) { Erreur(16, "sauvegarde (Tick)", e); }
            try { Points.Tick(); } catch (Exception e) { Erreur(32, "fichier des points (Tick)", e); }
            try { Miniatures.Tick(); } catch (Exception e) { Erreur(64, "miniatures (Tick)", e); }
        }

        void OnGUI()
        {
            if (!Demarre) return;
            try { GarderobeFenetre.Dessiner(); }
            catch (Exception e)
            {
                // fenêtre refermée (pause et commandes du jeu rendues) plutôt qu'une erreur à chaque image
                Erreur(128, "fenêtre (dessin), fenêtre refermée", e);
                try { GarderobeFenetre.Fermer(false); } catch { }
            }
            Bandeau.Dessiner();
        }

        void OnApplicationQuit()
        {
            if (Demarre) Points.Ecrire();
        }
    }
}

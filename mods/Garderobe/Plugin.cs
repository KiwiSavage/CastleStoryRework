// CastleStoryRework.Garderobe — Bricktrons personnalisés, gagnés en jouant (BepInEx 5 + Harmony).
// Nécessite le plugin IA (Castle Story Rework), qui fournit les outils communs (Superpositions).
// Fiche : docs/design/personnalisation-bricktrons.md. Réglages : BepInEx\config\fr.kiwisavage.castlestoryrework.garderobe.cfg.
// V1 :
//  - points cumulés sur la machine (Points.cs, fichier du dossier config, voir plus bas)
//    gagnés en posant des blocs, en récoltant des ressources, en repoussant des vagues et en passant les nuits (Sources.cs) ;
//  - paliers à débloquer en dépensant ces points (Catalogue.cs) : chapeaux d'Halloween 2016 (modèles du jeu,
//    Info/Lua/Mods/halloween2016), teintes, sacs et écharpe ;
//  - apparence purement visuelle et locale de chaque Bricktron (Apparence.cs) : rien pour l'IA, les métiers ni la
//    sauvegarde du jeu ; « le métier passe avant » (chapeau masqué sous un casque, sac masqué sous un carquois) ;
//  - bouton « Garde-robe » dans la roue du jeu sur le Bricktron lui-même (GarderobeRoue.cs, superpositions) ;
//  - apparences d'une partie dans un fichier compagnon csr_garderobe.json du dossier de la sauvegarde (Compagnon.cs).
// V2 (fenêtre de la garde-robe, GarderobeFenetre.cs) :
//  - points et paliers avec leur contenu (miniatures rendues à l'exécution, Miniatures.cs, ou silhouettes
//    incorporées, Ressources.cs), déblocage du prochain palier (second clic de confirmation) ;
//  - ouverte depuis le menu de l'écran titre (copie du bouton « Options », BoutonTitre), la roue dentée du HUD
//    (GameMenu.lua) ou le menu Échap (bouton IMGUI) ; habillage aux couleurs du jeu (Habillage.cs) ;
//  - pause du jeu en solo tant qu'elle est ouverte (PauseFenetre).
// Refonte des paliers (20/12/2026, fiche « Refonte des paliers ») :
//  - deux voies de cinq paliers (Invasion : monstres ; Conquête : aventuriers), un chapeau, une teinte et un accessoire
//    par palier ; Jaune et Blanc hors voie (future voie Rival, #64) ;
//  - trois types de points (Invasion, Conquête, Rival) selon le mode de la partie ; vague 40 points, première prise
//    d'un cristal 40 et victoire 300 en Conquête (superposition de Gamemodes/conquest/clientside.lua) ;
//  - fichier castlestoryrework.garderobe.points-modes.json (v2) ; l'ancien fichier v1 n'est jamais modifié, ses points
//    gagnés sont rendus une fois (reprise) et tous les paliers sont à racheter ; prix PrixMode1..5.
// Outils et sacs (lot A de docs/design/apparence-outils-sacs.md, OutilsSacs.cs) : socle des futures variantes d'outils et
//  de sacs de la garde-robe (lot D), sans aucun style par défaut ; relevé des matériaux au journal.
// Multijoueur (GarderobeNet.cs) : l'hôte envoie à chaque invité ses blocs, ressources et vagues (9443), après l'annonce de
//  l'invité (9442) ; chacun voit seulement ses propres apparences (réseau 9441 prévu, pas encore écrit).
using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using CastleStoryRework.AI;

namespace CastleStoryRework.Garderobe
{
    [BepInPlugin(Guid, "Castle Story Rework - Wardrobe", Version)]
    [BepInDependency(CastleStoryRework.AI.Plugin.Guid, "0.43.1")] // 0.43.1 : Fabrique.MateriauVariante / DecrireMateriaux (outils et sacs) ; outils communs (Superpositions)
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "fr.kiwisavage.castlestoryrework.garderobe";
        public const string Version = "0.1.3";
        const string Section = "Garde-robe";

        /// <summary>Type de points crédité dans les modes sans type (bac à sable, Grab the Gems, rttt, mode inconnu).</summary>
        public enum AutresModes { Aucun, Invasion, Conquête }

        internal static ConfigEntry<bool> Activer, PointsBacASable, BandeauGains, ApparencesAuHasard, JournalDetaille,
            RemettreAZero, RetirerToutesTenues, ToutDebloquer, BoutonEcranTitre, BoutonEnPartie, PauseFenetre, ConfirmerDeblocage, MiniaturesRendues,
            ReserveCommune;
        internal static ConfigEntry<int> PointsParBloc, RessourcesParPoint, PointsParVague, PointsParJour, PlafondBlocs,
            PlafondRessources, PointsVagueInvasion, PointsCristalConquete, PointsVictoireConquete;
        internal static ConfigEntry<AutresModes> PointsAutresModes;
        internal static readonly ConfigEntry<int>[] PrixMode = new ConfigEntry<int>[Catalogue.NombrePaliers];
        // anciennes clés de la 0.1.1 (six paliers) : gardées dans le fichier, plus lues
        static readonly ConfigEntry<int>[] AnciensPrix = new ConfigEntry<int>[6];
        internal static BepInEx.Logging.ManualLogSource Log;
        internal static string DossierConfig;

        internal static bool Demarre;
        static readonly int[] PrixDefaut = { 800, 2000, 4000, 7000, 12000 };
        internal static readonly int[] AnciensPrixDefaut = { 100, 250, 500, 1000, 2000, 3000 };

        void Awake()
        {
            Log = Logger;
            Commun.Rapport.Initialiser(this, Logger, "Wardrobe", Version);
            DossierConfig = Paths.ConfigPath;

            Activer = Config.Bind(Section, "Activer", true,
                "Bricktrons personnalisés : points gagnés en jouant, bouton « Garde-robe » de la roue (clic droit maintenu sur " +
                "un Bricktron sélectionné seul), chapeaux, teintes et sacs. Purement visuel. " +
                "Jeu d'origine : false (rien de tout cela).");
            PointsParBloc = Config.Bind(Section, "PointsParBloc", 1,
                new ConfigDescription("Points pour un bloc terminé par vos Bricktrons (un bloc reposé au même endroit le même " +
                "jour ne compte qu'une fois). Jeu d'origine : 0. 0 = les blocs ne rapportent rien.",
                new AcceptableValueRange<int>(0, 10)));
            RessourcesParPoint = Config.Bind(Section, "RessourcesParPoint", 5,
                new ConfigDescription("Unités de ressources déposées dans vos stocks pour gagner 1 point. Jeu d'origine : 0. " +
                "0 = les ressources ne rapportent rien.", new AcceptableValueRange<int>(0, 100)));
            PointsParVague = Config.Bind(Section, "PointsParVague", 25,
                new ConfigDescription("Remplacé par PointsVagueInvasion (refonte des paliers) : n'est plus lu.",
                new AcceptableValueRange<int>(0, 500)));
            PointsVagueInvasion = Config.Bind(Section, "PointsVagueInvasion", 40,
                new ConfigDescription("Points d'Invasion pour une vague de Corruptrons repoussée. " +
                "Version 0.1.1 : 25. Jeu d'origine : 0. 0 = désactivé.", new AcceptableValueRange<int>(0, 500)));
            PointsCristalConquete = Config.Bind(Section, "PointsCristalConquete", 40,
                new ConfigDescription("Points de Conquête pour la première prise de chaque cristal par votre faction dans une " +
                "partie (le reprendre après l'avoir perdu ne rapporte rien ; les cristaux de départ ne comptent pas). " +
                "Jeu d'origine : 0. 0 = désactivé.", new AcceptableValueRange<int>(0, 500)));
            PointsVictoireConquete = Config.Bind(Section, "PointsVictoireConquete", 300,
                new ConfigDescription("Points de Conquête pour une victoire en Conquête, une fois par partie, s'il y avait au moins " +
                "un adversaire au début (rien pour une défaite). Jeu d'origine : 0. 0 = désactivé.", new AcceptableValueRange<int>(0, 5000)));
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
                "Remplacé par PointsAutresModes (repris une fois : vrai devient « Invasion ») : n'est plus lu.");
            PointsAutresModes = Config.Bind(Section, "PointsAutresModes", AutresModes.Aucun,
                "Type de points gagné en bac à sable, en Grab the Gems et dans les autres modes sans type (ressources souvent " +
                "illimitées) : Aucun, Invasion ou Conquête. L'éditeur, le tutoriel et l'île des crédits ne rapportent jamais " +
                "rien. Jeu d'origine : pas de points. Aucun = pas de points dans ces modes.");
            ReserveCommune = Config.Bind(Section, "ReserveCommune", false,
                "Un seul compteur pour les deux voies, comme en 0.1.1 : les onglets Invasion et Conquête montrent la somme de " +
                "vos points, et un achat la dépense (d'abord les points de la voie achetée). Les gains restent notés par type. " +
                "Jeu d'origine : sans objet. false = chaque voie se paie avec les points de son mode.");
            for (int i = 0; i < PrixMode.Length; i++)
                PrixMode[i] = Config.Bind(Section, "PrixMode" + (i + 1), PrixDefaut[i],
                    new ConfigDescription("Prix du palier " + (i + 1) + " de chaque voie (Invasion : " +
                    Catalogue.ContenuPalierFr(Catalogue.VoieInvasion, i + 1) + " ; Conquête : " +
                    Catalogue.ContenuPalierFr(Catalogue.VoieConquete, i + 1) + "), payé avec les points du mode de la voie. " +
                    "Version 0.1.1 : " + AnciensPrixDefaut[i] + ". Jeu d'origine : rien à débloquer. 0 = gratuit.",
                    new AcceptableValueRange<int>(0, 100000)));
            for (int i = 0; i < AnciensPrix.Length; i++)
                AnciensPrix[i] = Config.Bind(Section, "PrixPalier" + (i + 1), AnciensPrixDefaut[i],
                    new ConfigDescription("Remplacé par PrixMode1 à PrixMode5 (refonte des paliers) : n'est plus lu.",
                    new AcceptableValueRange<int>(0, 100000)));
            BandeauGains = Config.Bind(Section, "BandeauGains", true,
                "Petit bandeau en haut de l'écran : « +40 points d'Invasion (vague 12) », au plus un toutes les 10 s (les gains se " +
                "cumulent). Jeu d'origine : false. false = seulement les messages des boutons de la garde-robe.");
            ApparencesAuHasard = Config.Bind(Section, "ApparencesAuHasard", false,
                "Les nouveaux Bricktrons de votre faction reçoivent un chapeau, une teinte et un sac au hasard parmi " +
                "les objets débloqués. Jeu d'origine : false.");
            JournalDetaille = Config.Bind(Section, "JournalDetaille", false,
                "Écrit chaque gain de points au journal BepInEx (« [Garde-robe] +N (source) »). Jeu d'origine : false.");
            RemettreAZero = Config.Bind(Section, "RemettreAZero", false,
                "Case qui se décoche seule : cocher deux fois en 10 s remet à zéro les trois types de points ET les paliers " +
                "débloqués des deux voies sur cette machine (sans nouvelle reprise de l'ancien fichier). Jeu d'origine : sans objet.");
            RetirerToutesTenues = Config.Bind(Section, "RetirerToutesTenues", false,
                "Case qui se décoche seule : cocher deux fois en 10 s retire chapeau, teinte et sac de TOUS les " +
                "Bricktrons de votre faction (comme « Tout retirer (tous) » dans la roue du Bricktron). Points et paliers " +
                "débloqués inchangés. En partie seulement : cochée à l'écran titre, elle se décoche sans rien faire. " +
                "Jeu d'origine : sans objet.");
            ToutDebloquer = Config.Bind(Section, "ToutDebloquer", false,
                "Pour les essais : tous les paliers des deux voies, plus les teintes Jaune et Blanc, sont considérés comme " +
                "débloqués tant que la case est cochée, sans toucher aux points ni au fichier. Jeu d'origine : sans objet.");

            BoutonEcranTitre = Config.Bind(Section, "BoutonEcranTitre", true,
                "Bouton « Garde-robe » dans la colonne de gauche du menu de l'écran titre, juste avant « Quitter » (copie d'un " +
                "bouton du jeu ; en repli, bouton à droite de la colonne) : voir ses points et débloquer des paliers sans lancer de partie. Jeu d'origine : sans objet. " +
                "false = pas de bouton à l'écran titre.");
            BoutonEnPartie = Config.Bind(Section, "BoutonEnPartie", true,
                "Bouton « Garde-robe » en partie : dans la colonne de gauche du menu Échap, juste avant « Quitter » (même place " +
                "qu'à l'écran titre), et dans le menu de la roue dentée du HUD. Jeu d'origine : " +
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
            ToutDebloquer.SettingChanged += (s, e) => { Points.ReglageToutDebloquer(); Apparence.Reappliquer(); };
            Activer.SettingChanged += (s, e) => { Apparence.ActivationChangee(); OutilsSacs.ReglageChange(); };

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
            try { GarderobeNet.Tick(); } catch (Exception e) { Erreur(1024, "réseau (Tick)", e); }
            try { GarderobeRoue.Tick(); } catch (Exception e) { Erreur(4, "roue (Tick)", e); }
            try { Apparence.Tick(); } catch (Exception e) { Erreur(8, "apparences (Tick)", e); }
            try { Compagnon.Tick(); } catch (Exception e) { Erreur(16, "sauvegarde (Tick)", e); }
            try { Points.Tick(); } catch (Exception e) { Erreur(32, "fichier des points (Tick)", e); }
            try { Miniatures.Tick(); } catch (Exception e) { Erreur(64, "miniatures (Tick)", e); }
            try { OutilsSacs.Tick(); } catch (Exception e) { Erreur(512, "outils et sacs (Tick)", e); }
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

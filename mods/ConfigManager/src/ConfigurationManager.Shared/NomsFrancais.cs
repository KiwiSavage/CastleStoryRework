// Castle Story Rework : noms français affichés dans le menu de réglages (F1).
// Les clés des fichiers .cfg ne changent pas (les valeurs déjà réglées sont conservées) : seul l'affichage est traduit.
using System.Collections.Generic;

namespace ConfigurationManager
{
    internal static class NomsFrancais
    {
        static readonly Dictionary<string, string> Sections = new Dictionary<string, string>
        {
            { "Inactivite", "Inactivité" }, { "Construction", "Construction" }, { "Rythme", "Rythme de travail" },
            { "Priorites", "Priorités" }, { "Reactivite", "Réactivité" }, { "Rangement", "Rangement" },
            { "Vitesse", "Vitesse du jeu" }, { "Bloques", "Bricktrons bloqués" }, { "Raccourcis", "Raccourcis clavier" },
            { "Reparation", "Réparation" }, { "Soldats", "Soldats" }, { "Chemins", "Recherche de chemin" },
            { "ReserveLua", "Réserve Lua" }, { "GameAnalytics", "Statistiques en ligne (GameAnalytics)" },
            { "ReferencesFaibles", "Références Lua inutiles" }, { "Memoire", "Mémoire" }, { "Sauvegarde", "Sauvegarde" },
            { "Chargement", "Chargement" }, { "Diagnostic", "Diagnostic" },
            { "Meteo", "Météo" }, { "Phenomenes", "Phénomènes" }, { "EffetsDeJeu", "Effets de jeu" },
            { "Rendu", "Rendu" }, { "Test", "Test" },
            { "General", "Général" }, { "Filtering", "Filtres" }, { "Keyboard shortcuts", "Raccourcis clavier" },
        };

        static readonly Dictionary<string, string> Keys = new Dictionary<string, string>
        {
            { "SecondesAvantNouvelEssai", "Secondes avant de relancer un inactif" },
            { "PenaliteBlocDejaVise", "Pénalité si un autre Bricktron vise déjà le bloc" },
            { "PauseApresTacheTicks", "Pause après une tâche (ticks)" },
            { "PauseApresEchecTicks", "Pause après un échec (ticks)" },
            { "ForceDesPriorites", "Force des priorités" },
            { "RecalculImmediatApresChangement", "Recalcul immédiat après un changement" },
            { "DelaiMinimumSecondes", "Délai minimum (secondes)" },
            { "NouveauChantierAChaqueFois", "Nouveau chantier à chaque construction" },
            { "DemolitionRemboursee", "Démolition remboursée" },
            { "LivrerCeQuIlPorte", "Livrer directement ce qu'il porte" },
            { "GarderMateriauxSecondes", "Garder ses matériaux (secondes)" },
            { "PenaliteDernierAcces", "Pénalité « dernier accès »" },
            { "BonusContinuite", "Bonus de continuité" },
            { "RayonContinuite", "Rayon de continuité (cases)" },
            { "CorrigerRemplissageRateliers", "Corriger le remplissage des râteliers" },
            { "BonusRatelierRempli", "Bonus râtelier déjà rempli" },
            { "VitesseMax", "Vitesse maximale" },
            { "DelaiSecondes", "Délai avant signalement (secondes)" },
            { "TouchePourAllerVoir", "Touche pour aller voir" },
            { "PrendreSeulementLeNecessaire", "Ne prendre que le nécessaire" },
            { "BlocsVoisinsEnPlus", "Blocs voisins servis en plus" },
            { "RayonBlocsVoisins", "Rayon des blocs voisins (cases)" },
            { "BonusPaletteRemplie", "Bonus palette déjà remplie" },
            { "MonterPriorite", "Monter la priorité" },
            { "BaisserPriorite", "Baisser la priorité" },
            { "SurTouteLaCarte", "Réparer sur toute la carte" },
            { "RegrouperRateliers", "Regrouper les râteliers" },
            { "RangerRateliersEnPermanence", "Ranger les râteliers en permanence" },
            { "MemoireAttaqueSecondes", "Mémoire des attaquants (secondes)" },
            { "EtapesAmeliorationChemin", "Étapes d'amélioration du chemin" },
            { "Activer", "Activer" },
            { "TailleInitiale", "Taille initiale (cases)" },
            { "MargeAvantAgrandissement", "Marge avant agrandissement (cases)" },
            { "Desactiver", "Désactiver" },
            { "NettoyageToutesLesSecondes", "Nettoyage toutes les (secondes)" },
            { "TasMinimalMo", "Tas minimal au démarrage (Mo)" },
            { "LargeurMiniature", "Largeur de la miniature (pixels)" },
            { "MargeLibreMo", "Marge libre (Mo, -1 = auto)" },
            { "TasMaximalMo", "Tas maximal (Mo, -1 = auto)" },
            { "SauterNettoyageDeDemarrage", "Sauter le nettoyage de démarrage" },
            { "SeuilFreezeMs", "Seuil de gel (ms)" },
            { "SeuilAppelLentMs", "Seuil d'appel lent (ms)" },
            { "TouchePanneau", "Touche du panneau" },
            { "ToucheRecensement", "Touche du recensement" },
            { "MeteoActive", "Météo active" },
            { "ModeBacASable", "En bac à sable" },
            { "ModeConquete", "En conquête" },
            { "ModeInvasion", "En invasion" },
            { "ModeAutres", "Dans les autres modes" },
            { "Frequence", "Fréquence des épisodes" },
            { "DureeMoyenneMinutes", "Durée moyenne d'un épisode (minutes)" },
            { "DelaiInitialMinutes", "Ciel clair après le chargement (minutes)" },
            { "TransitionSecondes", "Durée des transitions (secondes)" },
            { "SelonBiome", "Selon le biome" },
            { "IntensiteMax", "Intensité maximale" },
            { "RalentissementNeige", "Ralentissement sous la neige (%)" },
            { "RalentissementOrage", "Ralentissement sous l'orage (%)" },
            { "RalentissementPluie", "Ralentissement sous la pluie (%)" },
            { "LanternesSousOrage", "Lanternes allumées sous l'orage" },
            { "DensiteParticules", "Densité des gouttes et flocons" },
            { "EclairsFlash", "Flash des éclairs" },
            { "VolumeSons", "Volume des sons" },
            { "Annonces", "Bandeaux d'annonce" },
            { "ForcerMeteo", "Forcer la météo" },
            { "ToucheMeteoSuivante", "Touche « météo suivante »" },
            { "JournalDetaille", "Journal détaillé" },
            // réglages du menu lui-même
            { "Show advanced", "Afficher les réglages avancés" }, { "Show keybinds", "Afficher les raccourcis" },
            { "Show settings", "Afficher les réglages" }, { "Show config manager", "Ouvrir le menu de réglages" },
            { "Hide single sections", "Masquer les sections uniques" }, { "Plugin collapsed default", "Plugins repliés par défaut" },
        };

        internal static string Section(string s) { string f; return s != null && Sections.TryGetValue(s, out f) ? f : s; }
        internal static string Key(string k) { string f; return k != null && Keys.TryGetValue(k, out f) ? f : k; }
    }
}

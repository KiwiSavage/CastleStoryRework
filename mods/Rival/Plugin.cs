// CastleStoryRework.Rival — mode de jeu solo « Rival » : une Conquête contre une faction Bricktron menée par le plugin
// (BepInEx 5 + Harmony). Nécessite le plugin IA (Castle Story Rework), qui fournit les outils communs (Superpositions).
// Fiches : docs/design/rival.md, docs/design/mode-rival-menu.md.
// Réglages : BepInEx\config\fr.kiwisavage.castlestoryrework.rival.cfg.
// Le mode « Rival » (ModeRival, MenuRival) est créé en mémoire, juste après la Conquête dans le menu solo, avec trois
// presets (Facile, Normal, Difficile) qui portent sv_Settings.csrRival et csrRivalDifficulte : rien n'est écrit dans
// le dossier du jeu. La Conquête ordinaire n'a jamais de Rival.
// V1 : une couleur Conquête libre, sans propriétaire et non isAI, reçoit un cristal maison au point de départ le plus
// éloigné, une petite base posée instantanément (RivalBase), des Bricktrons de départ et un budget militaire virtuel
// qui achète des soldats ; une partie reste en garnison, le reste attaque le cristal du joueur à intervalle régulier.
// Le cerveau est écrit en Lua (superpositions de conquest/serverside.lua et Raid.lua) ; ce plugin lui fournit les
// réglages, la pose et la réparation de la base, les relations de faction et le journal. Solo seulement.
using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using CastleStoryRework.AI;

namespace CastleStoryRework.Rival
{
    [BepInPlugin(Guid, "Castle Story Rework - Rival", Version)]
    [BepInDependency(CastleStoryRework.AI.Plugin.Guid, "0.42.0")] // 0.42.0 : nouveau nom de DLL (CastleStoryRework.SmarterBricktrons), référencée par ce plugin ; outils communs (Superpositions)
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "fr.kiwisavage.castlestoryrework.rival";
        public const string Version = "0.1.1";

        internal static ConfigEntry<bool> Actif, Reparation, RepliInatteignable;
        internal static ConfigEntry<int> RevenuRival, IntervalleAttaque, DelaiPremiereAttaque, PartDefense, PlafondRival;
        internal static BepInEx.Logging.ManualLogSource Log;

        internal static bool Demarre;

        void Awake()
        {
            Log = Logger;
            Commun.Rapport.Initialiser(this, Logger, "Rival", Version);
            Actif = Config.Bind("Rival", "Actif", true,
                "Afficher le mode Rival dans la liste des modes de jeu (solo uniquement, jamais en multijoueur) : une " +
                "Conquête contre une autre couleur de Bricktrons, avec son château, ses ouvriers et ses soldats. La " +
                "difficulté (Facile, Normal, Difficile) se choisit dans le menu, comme les presets de la Conquête. " +
                "false : le mode est masqué, comme sans le plugin ; une partie Rival déjà commencée garde son Rival. " +
                "Pris en compte au retour au menu principal. Jeu d'origine : false (pas de mode Rival).");
            RevenuRival = Config.Bind("Rival", "RevenuRival", 6,
                new ConfigDescription("Points de budget militaire gagnés par minute (avant le multiplicateur de difficulté). " +
                "Un chevalier ou un archer coûte 3 points. Jeu d'origine : pas de Rival. 0 = pas de nouveaux soldats.",
                new AcceptableValueRange<int>(0, 60)));
            IntervalleAttaque = Config.Bind("Rival", "IntervalleAttaque", 540,
                new ConfigDescription("Secondes entre deux attaques du Rival en Normal (×4/3 en Facile, ×2/3 en Difficile). " +
                "Jeu d'origine : pas de Rival. 0 = le Rival n'attaque jamais (il se défend seulement).",
                new AcceptableValueRange<int>(0, 3600)));
            DelaiPremiereAttaque = Config.Bind("Rival", "DelaiPremiereAttaque", 900,
                new ConfigDescription("Secondes avant la première attaque, comptées à partir du départ de la partie. " +
                "Jeu d'origine : pas de Rival.", new AcceptableValueRange<int>(60, 3600)));
            PartDefense = Config.Bind("Rival", "PartDefense", 40,
                new ConfigDescription("Pourcentage des soldats qui restent en garnison autour du cristal rival quand une " +
                "attaque part. Jeu d'origine : pas de Rival. 100 = le Rival n'envoie personne.",
                new AcceptableValueRange<int>(0, 100)));
            PlafondRival = Config.Bind("Rival", "PlafondRival", 25,
                new ConfigDescription("Nombre maximal de Bricktrons rivaux vivants (ouvriers et soldats) : le Rival n'en " +
                "recrute ni n'en achète au-delà. Jeu d'origine : pas de Rival.", new AcceptableValueRange<int>(5, 60)));
            Reparation = Config.Bind("Rival", "Reparation", true,
                "Un bloc détruit de la base rivale est reposé 60 s plus tard si aucun ennemi n'est à moins de 20 blocs. " +
                "Jeu d'origine : pas de Rival. false = la base n'est jamais réparée.");
            RepliInatteignable = Config.Bind("Rival", "RepliSiInatteignable", true,
                "Quand aucun chemin à pied ne mène des soldats rivaux à votre colonie (colonie en hauteur, sans pente ni " +
                "escalier praticable), l'attaque part quand même vers le point le plus proche de votre cristal que les " +
                "soldats peuvent atteindre, y reste 3 minutes puis rentre (délai doublé avant l'attaque suivante). " +
                "Jeu d'origine : pas de Rival. false = l'attaque est annulée et retentée plus tard.");

            Demarre = true;

            // Cerveau Lua de la Conquête (conquest/serverside.lua, Raid.lua) : avant le chargement des Lua.
            // Chaque appel Lua est gardé : sans sv_Settings.csrRival (preset Rival), la Conquête reste celle du jeu d'origine.
            try { Superpositions.Enregistrer(typeof(Plugin).Assembly, "Rival", 5, Logger); }
            catch (Exception e) { Logger.LogError("Superpositions : enregistrement échoué : " + e.Message); }

            var h = new Harmony(Guid);
            try { Cerveau.Init(h); } catch (Exception e) { Logger.LogError("Rival : patch échoué : " + e); }
            try { Attaque.Init(h); } catch (Exception e) { Logger.LogError("Rival : patch échoué : " + e); }
            // Mode « Rival » du menu solo (en mémoire) ; chaque patch a son propre try à l'intérieur.
            try { ModeRival.Init(h); } catch (Exception e) { Logger.LogError("Rival : mode de jeu non créé : " + e); }
            try { MenuRival.Init(h); } catch (Exception e) { Logger.LogError("Rival : tuile du menu non créée : " + e); }
            try { NomMode.Init(h); } catch (Exception e) { Logger.LogError("Rival : nom du mode non patché : " + e); }
        }

        void Update()
        {
            if (!Demarre) return;
            // chaque Tick est gardé : une exception ne coupe pas les autres (et la pose en panne s'arrête, voir RivalBase.Panne)
            try { RivalBase.Tick(); } catch (Exception e) { Cerveau.Avertir("base", e); RivalBase.Panne(); }
            try { Attaque.Tick(); } catch (Exception e) { Cerveau.Avertir("attaque", e); }
            try { ModeRival.Tick(UnityEngine.Time.unscaledTime); } catch (Exception e) { Cerveau.Avertir("mode Rival", e); }
        }
    }
}

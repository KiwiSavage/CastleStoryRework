// CastleStoryRework.Magique — cristal bleu, fournaise magique, portail (BepInEx 5 + Harmony). Nécessite le plugin IA
// (Castle Story Rework), qui fournit les outils communs (Fabrique, LiensChemin, Icones, Portage, Minage, Superpositions).
// Réglages : BepInEx\config\fr.ben.castlestoryrework.magique.cfg (repris une fois de l'ancien fichier de l'IA).
using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Magique
{
    [BepInPlugin(Guid, "Castle Story Rework - Magique", Version)]
    [BepInDependency(CastleStoryRework.AI.Plugin.Guid, "0.41.2")] // version minimale : une IA 0.40.x contient encore ce contenu (identifiants Csr en double) ; 0.41.1 : correctifs GetGoalCount et Icones ; 0.41.2 : SourceLiens.Pilote (Bricktron tenu devant le voile)
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "fr.ben.castlestoryrework.magique";
        public const string Version = "0.2.0";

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
        internal static ConfigEntry<bool> JournalDetaille;
        internal static BepInEx.Logging.ManualLogSource Log;

        float _prochainCristal;

        void Awake()
        {
            Log = Logger;
            Commun.Rapport.Initialiser(this, Logger, "Magique", Version);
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
            // relecture 0.1.1 : relevés volumineux du journal (hiérarchie des objets du portail et de la fournaise, environ
            // 90 lignes au démarrage) réservés au diagnostic
            JournalDetaille = Config.Bind("Diagnostic", "JournalDetaille", false,
                "Écrit dans le journal la hiérarchie complète des objets créés (portail, fournaise magique : objet et plan), " +
                "environ 90 lignes au démarrage, utile pour un rapport de bug d'apparence. Jeu d'origine : sans objet. " +
                "Désactivé par défaut.");
            Migration.Reprendre(Config, Logger, "Magique", BlueCrystals, PortalCrystals, PortalStones, PurifyCost,
                EnemyCrystalLevel, CrystalGlow, BlueCrystalDepth, BlueCrystalThreshold);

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
            PaletteBleue.Tick();
            Capacites.Tick();
            PortagePurifie.Tick();
        }
    }
}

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
    [BepInDependency(CastleStoryRework.AI.Plugin.Guid, "0.41.0")] // version minimale : une IA 0.40.x contient encore ce contenu (identifiants Csr en double)
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "fr.ben.castlestoryrework.magique";
        public const string Version = "0.1.0";

        internal static ConfigEntry<bool> BlueCrystals;
        internal static ConfigEntry<float> BlueCrystalThreshold;
        internal static ConfigEntry<int> BlueCrystalDepth;
        internal static ConfigEntry<bool> CrystalGlow;
        internal static ConfigEntry<int> EnemyCrystalLevel;
        internal static ConfigEntry<int> PurifyCost, PortalCrystals, PortalStones;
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
            try { LiensChemin.Enregistrer(new Portail.Source()); }
            catch (Exception e) { Logger.LogError("Portail : liens de chemin échoués : " + e.Message); }
        }

        void Update()
        {
            if (Time.realtimeSinceStartup >= _prochainCristal) { _prochainCristal = Time.realtimeSinceStartup + 5f; Cristaux.Enable(); }
            FournaiseMagique.Tick();
            Portail.Tick();
            PaletteCristaux.Tick();
            PaletteBleue.Tick();
            Capacites.Tick();
            PortagePurifie.Tick();
        }
    }
}

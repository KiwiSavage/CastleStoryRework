using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using Mono.Cecil;

namespace CastleStoryRework.AI.Amorce
{
    /// <summary>
    /// Patcher BepInEx (dossier BepInEx\patchers) : ne modifie aucune DLL, il répare la configuration avant que le
    /// préchargeur ne cherche le point d'entrée du jeu.
    /// 1. Le BepInExPack de Thunderstore (5.4.2305) écrit dans BepInEx.cfg « [Preloader.Entrypoint] Assembly =
    ///    UnityEngine.CoreModule.dll », fichier qui n'existe pas sous Unity 5.6 : aucun plugin ne se charge. Le
    ///    préchargeur initialise les patchers avant de lire ce réglage (AssemblyPatcher.PatchAndLoad) : le corriger
    ///    ici suffit dès le premier lancement.
    /// 2. Un gestionnaire de mods lance « Castle Story.exe » sans passer par Steam : sans steam_appid.txt ni variable
    ///    SteamAppId, Steam ne sait pas quel jeu tourne (Workshop vide). On fournit le numéro du jeu par
    ///    l'environnement du processus, lu par steam_api64.dll quand le jeu l'initialise, plus tard.
    /// </summary>
    public static class Amorce
    {
        const string NumeroSteam = "227860";
        const string EntreeUnity56 = "UnityEngine.dll";
        static readonly ManualLogSource Journal = Logger.CreateLogSource("CSR Amorce");

        // Aucune DLL à modifier : seule Initialize() compte.
        public static IEnumerable<string> TargetDLLs { get { return new string[0]; } }

        public static void Patch(AssemblyDefinition assembly) { }

        public static void Initialize()
        {
            try { ReparerPointEntree(); }
            catch (Exception e) { Journal.LogWarning("Point d'entrée de BepInEx non vérifié : " + e.Message); }
            try { FournirNumeroSteam(); }
            catch (Exception e) { Journal.LogWarning("Numéro Steam non fourni : " + e.Message); }
        }

        static void ReparerPointEntree()
        {
            // ConfigFile.CoreConfig n'est pas publique dans toutes les versions de BepInEx 5 : lecture par réflexion.
            var prop = typeof(ConfigFile).GetProperty("CoreConfig", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var config = prop == null ? null : prop.GetValue(null, null) as ConfigFile;
            if (config == null)
            {
                Journal.LogWarning("Configuration de BepInEx introuvable : point d'entrée non vérifié.");
                return;
            }
            // Bind renvoie l'entrée déjà liée par le préchargeur (même section, même clé, même type).
            var entree = config.Bind("Preloader.Entrypoint", "Assembly", EntreeUnity56,
                "The local filename of the assembly to target.");
            string actuelle = entree.Value ?? "";
            if (actuelle.Length > 0 && File.Exists(Path.Combine(Paths.ManagedPath, actuelle)))
                return;
            if (!File.Exists(Path.Combine(Paths.ManagedPath, EntreeUnity56)))
            {
                Journal.LogWarning("Point d'entrée « " + actuelle + " » introuvable, et " + EntreeUnity56 + " non plus : rien changé.");
                return;
            }
            entree.Value = EntreeUnity56; // enregistré dans BepInEx.cfg (SaveOnConfigSet)
            Journal.LogMessage("Point d'entrée de BepInEx corrigé : « " + actuelle + " » n'existe pas sous Unity 5.6, remplacé par "
                + EntreeUnity56 + " (BepInEx.cfg). Les plugins vont se charger.");
        }

        static void FournirNumeroSteam()
        {
            if (File.Exists(Path.Combine(Paths.GameRootPath, "steam_appid.txt")))
                return;
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SteamAppId")))
                return; // lancé par Steam
            Environment.SetEnvironmentVariable("SteamAppId", NumeroSteam);
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SteamGameId")))
                Environment.SetEnvironmentVariable("SteamGameId", NumeroSteam);
            Journal.LogInfo("Jeu lancé sans Steam ni steam_appid.txt : numéro Steam " + NumeroSteam + " fourni au jeu (Workshop, succès).");
        }
    }
}

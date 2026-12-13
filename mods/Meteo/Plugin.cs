// CastleStoryRework.Meteo : pluie, orage, neige et brouillard de passage (BepInEx 5 + Harmony).
// Fiche : docs/design/meteo.md. Plugin autonome : il n'utilise aucun point d'extension de l'IA.
// - Meteo        : machine à états (Clair, montée, plateau, descente), tirage selon biome et heure, forçage.
// - MeteoRendu   : particules autour du point visé, assombrissement relatif à la lumière du jeu, brouillard, éclairs.
// - MeteoSon     : boucle de pluie et tonnerre générés (son Unity), repli sur un son Wwise du jeu pour le tonnerre.
// - MeteoEffets  : ralentissement (vitesses écrites, d'origine remises à la sauvegarde), lanternes sous l'orage.
// - MeteoNet     : l'hôte décide et diffuse la météo (message UNet n° 9432).
// - MeteoBandeau : annonces en haut de l'écran.
// La météo n'est pas sauvegardée (une partie rechargée repart au soleil) ; les vitesses d'origine sont remises pendant l'écriture.
// Réglages : BepInEx\config\fr.ben.castlestoryrework.meteo.cfg
using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    public enum ForcageMeteo { Auto, Clair, Pluie, Orage, Neige, Brouillard }

    [BepInPlugin(Guid, "Castle Story Rework - Meteo", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "fr.ben.castlestoryrework.meteo";
        public const string Version = "0.1.0";

        internal static BepInEx.Logging.ManualLogSource Log;

        // Meteo
        internal static ConfigEntry<bool> MeteoActive, ModeBacASable, ModeConquete, ModeInvasion, ModeAutres, SelonBiome;
        internal static ConfigEntry<float> Frequence, DureeMoyenneMinutes, DelaiInitialMinutes, TransitionSecondes;
        // Phenomenes
        internal static ConfigEntry<bool> Pluie, Orage, Neige, Brouillard;
        internal static ConfigEntry<float> IntensiteMax;
        // EffetsDeJeu
        internal static ConfigEntry<int> RalentissementNeige, RalentissementOrage, RalentissementPluie;
        internal static ConfigEntry<bool> LanternesSousOrage;
        // Rendu
        internal static ConfigEntry<float> DensiteParticules, Assombrissement, VolumeSons;
        internal static ConfigEntry<bool> EclairsFlash, Annonces;
        // Test
        internal static ConfigEntry<ForcageMeteo> ForcerMeteo;
        internal static ConfigEntry<KeyboardShortcut> ToucheMeteoSuivante;
        internal static ConfigEntry<bool> JournalDetaille;

        // Résultat des patchs, repris dans la ligne de chargement
        internal static string EtatVitesse = "non appliqué", EtatLanternes = "non appliqué";

        void Awake()
        {
            Commun.Rapport.Initialiser(this, Logger, "Meteo", Version);
            Log = Logger;
            useGUILayout = false;   // bandeau dessiné par GUI.Box seul : pas de passe de mise en page IMGUI

            const string H = " En multijoueur, c'est la valeur de l'hôte qui compte.";
            MeteoActive = Config.Bind("Meteo", "MeteoActive", true,
                "Pluie, orage, neige et brouillard passent de temps en temps, avec des transitions progressives. " +
                "Désactivé (jeu d'origine) : ciel du jeu sans aucune météo." + H);
            ModeBacASable = Config.Bind("Meteo", "ModeBacASable", true, "Météo en bac à sable. Jeu d'origine : pas de météo." + H);
            ModeConquete = Config.Bind("Meteo", "ModeConquete", true, "Météo en conquête. Jeu d'origine : pas de météo." + H);
            ModeInvasion = Config.Bind("Meteo", "ModeInvasion", true, "Météo en invasion. Jeu d'origine : pas de météo." + H);
            ModeAutres = Config.Bind("Meteo", "ModeAutres", true,
                "Météo dans les autres modes (Grab the gems…). Jamais dans l'éditeur de cartes, le tutoriel ni l'île des crédits. " +
                "Jeu d'origine : pas de météo." + H);
            Frequence = Config.Bind("Meteo", "Frequence", 1f, new ConfigDescription(
                "Multiplie la fréquence des épisodes : le ciel clair entre deux épisodes dure 8 à 20 min divisées par ce nombre." + H,
                new AcceptableValueRange<float>(0.25f, 3f)));
            DureeMoyenneMinutes = Config.Bind("Meteo", "DureeMoyenneMinutes", 5f, new ConfigDescription(
                "Durée moyenne d'un épisode à pleine intensité, hors transitions (tirée entre la moitié et 1,5 fois)." + H,
                new AcceptableValueRange<float>(1f, 20f)));
            DelaiInitialMinutes = Config.Bind("Meteo", "DelaiInitialMinutes", 5f, new ConfigDescription(
                "Minutes de ciel clair après le chargement d'une partie, avant le premier épisode." + H,
                new AcceptableValueRange<float>(0f, 30f)));
            TransitionSecondes = Config.Bind("Meteo", "TransitionSecondes", 60f, new ConfigDescription(
                "Durée de la montée et de la descente d'un épisode, en secondes de jeu." + H,
                new AcceptableValueRange<float>(10f, 180f)));
            SelonBiome = Config.Bind("Meteo", "SelonBiome", true,
                "Phénomènes selon le biome de la carte : neige seulement en hiver, pas de brouillard dans le désert. " +
                "Désactivé : mêmes chances partout (neige possible sur une carte verte)." + H);

            Pluie = Config.Bind("Phenomenes", "Pluie", true, "Autorise la pluie. Jeu d'origine : jamais." + H);
            Orage = Config.Bind("Phenomenes", "Orage", true, "Autorise l'orage (éclairs, tonnerre). Jeu d'origine : jamais." + H);
            Neige = Config.Bind("Phenomenes", "Neige", true, "Autorise la neige. Jeu d'origine : jamais." + H);
            Brouillard = Config.Bind("Phenomenes", "Brouillard", true,
                "Autorise le brouillard, surtout au lever du jour (4 h à 9 h). Jeu d'origine : jamais." + H);
            IntensiteMax = Config.Bind("Phenomenes", "IntensiteMax", 1f, new ConfigDescription(
                "Intensité maximale des épisodes (tirée entre 60 % et 100 % de cette valeur)." + H,
                new AcceptableValueRange<float>(0.2f, 1f)));

            RalentissementNeige = Config.Bind("EffetsDeJeu", "RalentissementNeige", 15, new ConfigDescription(
                "Sous la neige, tous les personnages marchent et courent moins vite de ce pourcentage (à pleine intensité). " +
                "0 = jeu d'origine." + H, new AcceptableValueRange<int>(0, 50)));
            RalentissementOrage = Config.Bind("EffetsDeJeu", "RalentissementOrage", 10, new ConfigDescription(
                "Sous l'orage, tous les personnages marchent et courent moins vite de ce pourcentage (à pleine intensité). " +
                "0 = jeu d'origine." + H, new AcceptableValueRange<int>(0, 50)));
            RalentissementPluie = Config.Bind("EffetsDeJeu", "RalentissementPluie", 0, new ConfigDescription(
                "Sous la pluie, tous les personnages marchent et courent moins vite de ce pourcentage (à pleine intensité). " +
                "0 = jeu d'origine." + H, new AcceptableValueRange<int>(0, 50)));
            LanternesSousOrage = Config.Bind("EffetsDeJeu", "LanternesSousOrage", true,
                "Pendant un orage fort, les lanternes alliées s'allument comme la nuit ; le jeu reprend sa règle à la fin. " +
                "Jeu d'origine : lanternes allumées la nuit seulement. Réglage local.");

            DensiteParticules = Config.Bind("Rendu", "DensiteParticules", 1f, new ConfigDescription(
                "Nombre de gouttes et de flocons (1 = 1 500 gouttes ou 800 flocons au plus, moitié en qualité basse). " +
                "0 = aucune particule (l'assombrissement et les éclairs restent). Réglage local.",
                new AcceptableValueRange<float>(0f, 2f)));
            Assombrissement = Config.Bind("Rendu", "Assombrissement", 1f, new ConfigDescription(
                "Force de l'assombrissement du ciel et de la lumière par la météo. 0 = lumière du jeu inchangée. Réglage local.",
                new AcceptableValueRange<float>(0f, 1f)));
            EclairsFlash = Config.Bind("Rendu", "EclairsFlash", true,
                "Flash lumineux des éclairs. Désactiver si les flashs gênent : l'éclair reste visible, sans flash. Réglage local.");
            VolumeSons = Config.Bind("Rendu", "VolumeSons", 0.7f, new ConfigDescription(
                "Volume de la pluie et du tonnerre. 0 = silence. Réglage local.", new AcceptableValueRange<float>(0f, 1f)));
            Annonces = Config.Bind("Rendu", "Annonces", true,
                "Bandeau de 5 s en haut de l'écran au début et à la fin de chaque épisode. Réglage local.");

            ForcerMeteo = Config.Bind("Test", "ForcerMeteo", ForcageMeteo.Auto,
                "Pour tester : impose un temps (transition de 5 s). Auto = météo normale. Hôte seulement.");
            ToucheMeteoSuivante = Config.Bind("Test", "ToucheMeteoSuivante", new KeyboardShortcut(KeyCode.F7, KeyCode.LeftControl),
                "Passe au phénomène suivant (Clair → Pluie → Orage → Neige → Brouillard → Clair), transition de 5 s. " +
                "Hôte seulement ; chez un invité, affiche « Seul l'hôte décide de la météo. ». Revenir à Clair rend la main " +
                "à la météo automatique.");
            JournalDetaille = Config.Bind("Test", "JournalDetaille", false,
                "Journalise chaque éclair et chaque message réseau. Réglage local.");

            ForcerMeteo.SettingChanged += (s, e) => Meteo.ForcageChange();
            MeteoActive.SettingChanged += (s, e) => Meteo.ActiveChange();

            var h = new Harmony(Guid);
            // Ralentissement : écriture des vitesses, protégée pendant la sauvegarde et les recalculs du jeu.
            // Sans l'un de ces trois patchs, le ralentissement est coupé (une vitesse réduite pourrait rester).
            var fin = new HarmonyMethod(typeof(MeteoEffets).GetMethod("ProtectionFinalizer"));
            int protections = 0;
            try
            {
                Type ser = AccessTools.TypeByName("Brix.IO.Serialization.GameObjectSerializer");
                h.Patch(AccessTools.Method(ser, "GetJsonGameState"),
                    prefix: new HarmonyMethod(typeof(MeteoEffets).GetMethod("SauvegardePrefix")), finalizer: fin);
                protections++;
                Log.LogInfo("Patch OK : GameObjectSerializer.GetJsonGameState (vitesses d'origine pendant la sauvegarde)");
            }
            catch (Exception e) { Log.LogError("Patch GameObjectSerializer.GetJsonGameState : " + e); }
            var recalcul = new HarmonyMethod(typeof(MeteoEffets).GetMethod("RecalculPrefix"));
            try
            {
                h.Patch(AccessTools.Method(typeof(Brix.Game.AI.Occupation), "OnJobChange"), prefix: recalcul, finalizer: fin);
                protections++;
                Log.LogInfo("Patch OK : Occupation.OnJobChange (vitesse du métier calculée sans ralentissement météo)");
            }
            catch (Exception e) { Log.LogError("Patch Occupation.OnJobChange : " + e); }
            try
            {
                h.Patch(AccessTools.PropertySetter(typeof(Brix.Game.AI.Profession), "CharacterLevel"), prefix: recalcul, finalizer: fin);
                protections++;
                Log.LogInfo("Patch OK : Profession.set_CharacterLevel (vitesse de niveau calculée sans ralentissement météo)");
            }
            catch (Exception e) { Log.LogError("Patch Profession.set_CharacterLevel : " + e); }
            if (protections == 3) EtatVitesse = "ok (vitesses écrites, protégées à la sauvegarde)";
            else
            {
                MeteoEffets.GardeFouAbsent = true;
                EtatVitesse = "désactivé (" + (3 - protections) + " patch(s) de protection absent(s))";
                Log.LogWarning("[Météo] ralentissement désactivé : sans protection, une vitesse réduite pourrait rester dans la sauvegarde.");
            }
            try
            {
                h.Patch(AccessTools.Method(typeof(ActivateAtNight), "BrixSlowUpdate"),
                    postfix: new HarmonyMethod(typeof(MeteoEffets).GetMethod("LanternePostfix")));
                EtatLanternes = "ok";
                Log.LogInfo("Patch OK : ActivateAtNight.BrixSlowUpdate (lanternes sous l'orage)");
            }
            catch (Exception e) { EtatLanternes = "ÉCHEC"; Log.LogError("Patch ActivateAtNight : " + e); }
            try
            {
                // changement de scène : on lâche tout sans rien écrire dans la nouvelle scène
                UnityEngine.SceneManagement.SceneManager.activeSceneChanged += ChangementScene;
                Log.LogInfo("Abonnement OK : SceneManager.activeSceneChanged (météo lâchée au changement de scène)");
            }
            catch (Exception e) { Log.LogError("Abonnement SceneManager.activeSceneChanged : " + e); }
        }

        static void ChangementScene(UnityEngine.SceneManagement.Scene ancienne, UnityEngine.SceneManagement.Scene nouvelle)
        {
            try { Meteo.ChangementScene(nouvelle.name); }
            catch (Exception e) { Meteo.Erreur("changement de scène", e); }
        }

        void Update()
        {
            try { Meteo.Tick(); }
            catch (Exception e) { Meteo.Erreur("Tick", e); }
        }

        // Après les Update du jeu (lumière, brume) : on applique la météo par-dessus la valeur de l'heure courante.
        void LateUpdate()
        {
            try { MeteoRendu.Appliquer(); }
            catch (Exception e) { Meteo.Erreur("Rendu", e); }
        }

        void OnGUI()
        {
            MeteoBandeau.Dessiner();
        }

        void OnDestroy()
        {
            try { UnityEngine.SceneManagement.SceneManager.activeSceneChanged -= ChangementScene; } catch { }
            try { Meteo.Arreter("plugin détruit"); } catch { }
        }
    }
}

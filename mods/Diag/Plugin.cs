// CastleStoryRework.Diag — plugin de diagnostic des freezes pour Castle Story (BepInEx 5).
// - Chronomètre les fonctions suspectes (terrain, IA, maillage...) et note celles qui dépassent un seuil.
// - Détecte les images trop longues (freezes) et note ce qui s'est passé pendant ces images.
// - F10 : affiche/masque un petit panneau (FPS, temps d'image, mémoire, nombre de freezes).
// - F11 : recense la taille des grosses tables du jeu (pathfinding, registres...) -> CSV.
// - F8  : comptage des objets en mémoire par type (voir TypeCensus.cs), jusqu'à 60 s de calcul.
// - EXPÉRIMENTAL, sans touche par défaut (F12 avant 0.14.1) : vide les cases mortes de la réserve Lua (voir LuaHeap.cs).
// Toutes les touches sont réglables, avec combinaison (ex. Shift+F8), dans la section [Touches].
// - Relevé mémoire régulier (ligne MEMOIRE dans le CSV).
// Journal : BepInEx/CastleStoryRework_freezes.csv (+ BepInEx/LogOutput.log).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Diag
{
    [BepInPlugin(Guid, "Castle Story Rework - Diagnostics", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "fr.kiwisavage.castlestoryrework.diag";
        public const string Version = "0.15.0";

        internal static Plugin Instance;
        internal static ConfigEntry<float> FreezeThresholdMs;
        internal static ConfigEntry<float> SlowCallThresholdMs;
        internal static ConfigEntry<KeyboardShortcut> ToggleKey;
        internal static ConfigEntry<KeyboardShortcut> CensusKey, TypeCensusKey, LuaHeapKey;
        internal static ConfigEntry<bool> MenuDetail;
        internal static ConfigEntry<bool> SuiviPanneaux;

        // "Type complet|Méthode" — résolus par nom à l'exécution : rien ne casse si un nom n'existe pas.
        static readonly string[] Suspects =
        {
            "Brix.Game.AI.KnowledgeSpace.KnowledgeUpdater|UpdateRegions",
            "Brix.Engine.FlatWorld.Layers.LayerVoxelEngine|ApplyChanges",
            "Brix.Engine.VoxelEngineImpl|ApplyChanges",
            "Brix.Engine.MegaVoxel|UpdateNatureLists",
            "Brix.Engine.FlatWorld.Display|CreateLocalizedMesh",
            "Brix.Utils.MeshCombineUtility|Combine",
            "MeshCombineMaison|Combine",
            "Brix.Engine.Environment.Configs.NatureLodManager|ApplyChanges",
            "Brix.Game.Components.BlueprintRenderer|RebuildMesh",
            "Brix.UI.Builder.Menu.BaseMapSaverMenu|OnSave",
            // Sauvegarde : étapes d'écriture
            "Brix.Assets.Asset_Map|Disk_WriteThumbnail",
            "Brix.Assets.Asset_Map|Disk_WriteMeta",
            "Brix.Assets.Asset_Map|Disk_WriteVoxelEngineData",
            "Brix.Assets.Asset_Map|Disk_Save",
            "Brix.Assets.Asset_Map|Disk_WriteFactionMeta",
            "Brix.Assets.Asset_Map|Disk_WriteTrees",
            "Brix.Assets.Asset_Map|Disk_WritePlants",
            "Brix.Assets.Asset_Map|Disk_WriteBoulders",
            "Brix.Assets.Asset_Map|Disk_WriteIrons",
            "Brix.Assets.Asset_Map|Disk_WritePyrites",
            "Brix.Assets.Asset_Map|Disk_WriteTerrainDamage",
            "Brix.Assets.Asset_Map|Disk_WritePlacedBlocks",
            "Brix.Assets.Asset_Map|Disk_WriteLuaMarkersCount",
            "Brix.Assets.Asset_Map|Disk_WriteWorldEditorGuide",
            "Brix.Assets.Asset_Map|Disk_WriteNoiseData",
            "Brix.Assets.Asset_Map|Disk_WriteGameObjects",
            "Brix.Assets.Asset_Map|Disk_OverwriteOrWriteAsNew",
            "Brix.Assets.Asset_Map|Disk_WriteAsNew",
            "Brix.Assets.Asset_Map|FillFrom",
            "Brix.IO.Serialization.GameObjectSerializer|GetJsonGameState",
            // Construction des menus Lua (≈ 6-7 s quand la partie devient prête, 1,5-2 s au chargement de l'interface)
            "Brix.UI.Builder.Menu.LuaMenu|LoadMenuTable",
            "Brix.UI.Builder.Menu.LuaMenu|ReadMenuTable",
            "Brix.UI.Builder.Menu.LuaMenu|CopyMenuTable",
            "Brix.UI.Builder.Menu.LuaMenu|AddPanels",
            "Brix.UI.Builder.Menu.LuaMenu|AddMenus",
            "Brix.UI.Builder.Menu.LuaMenu|AddHookConnections",
            "Brix.UI.Builder.Menu.Component.LuaMenuComponent|Load",
            "Brix.UI.Builder.Menu.Component.LuaMenuComponent|AddToTable",
            "Brix.Game.StatsTracker|SaveStats",
            // Chargement : étapes internes de StartStep / StartLua
            "Brix.Lua.LuaLoader|Load_Impl",
            "Brix.Lua.LuaLoader|LoadPure",
            "Brix.Lua.LuaLoader|LoadPureBytecode",
            "Brix.Lua.LuaLoader|LoadUserKeyBindingLuaFile",
            "Brix.Assets.Asset_Gamemode|Disk_LoadGamemode",
            "Brix.Assets.Asset_Mod|Disk_LoadMod",
            "MoonSharp.Interpreter.Script|LoadString",
            "MoonSharp.Interpreter.Script|DoString",
            "Brix.Game.StatsTracker|StartRecording",
            // (LuaMenuComponent|Load déjà dans la liste plus haut : un second patch doublait la mesure, retiré en 0.14.1)
            // Abonnés du signal LevelReady (analyse IL)
            "Brix.Game.Components.Volumes.VolumeRegistryComponent|RevalidateAllRegisteredObjects",
            "Brix.UI.MiniMap|Init",
            "Brix.Input.CameraScript|GenerateSkybox",
            "Brix.Lua.LuaLoader|ConnectLoadToSignal",
            "Brix.Legacy.Vidangeur|LancerLaCollecte",
            "Brix.NewUI.LoadingScreen.LoadingScreenDriver|OnGameReady",
            "ChatBoxDriver|Initialize",
        };

        // Appels lents survenus depuis la dernière image (vidé à chaque image).
        internal static readonly List<string> SlowCallsThisFrame = new List<string>();

        StreamWriter _csv;
        readonly Stopwatch _frameWatch = new Stopwatch();
        int _lastGcCount;
        int _freezeCount;
        float _worstMs;
        bool _showPanel;
        float _fpsSmoothed;

        // 0.14.1 : reprise unique des anciennes touches [Diagnostic] TouchePanneau / ToucheRecensement (KeyCode). BepInEx
        // garde les clés qui ne sont plus liées dans ConfigFile.OrphanedEntries (propriété protégée, lue par réflexion) ;
        // une valeur différente du défaut est reportée dans [Touches] si celle-ci est encore au défaut, puis les anciennes
        // clés sont retirées du fichier (la reprise ne se refait donc pas).
        void ReprendreAnciennesTouches()
        {
            try
            {
                PropertyInfo pi = typeof(ConfigFile).GetProperty("OrphanedEntries", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                var orphelins = pi == null ? null : pi.GetValue(Config, null) as Dictionary<ConfigDefinition, string>;
                if (orphelins == null) { Logger.LogInfo("Touches : reprise des anciens réglages impossible (BepInEx sans OrphanedEntries)."); return; }
                bool retire = ReprendreTouche(orphelins, "TouchePanneau", ToggleKey, KeyCode.F10);
                retire |= ReprendreTouche(orphelins, "ToucheRecensement", CensusKey, KeyCode.F11);
                if (retire) Config.Save();
            }
            catch (Exception e) { Logger.LogWarning("Touches : reprise des anciens réglages : " + e); }
        }

        bool ReprendreTouche(Dictionary<ConfigDefinition, string> orphelins, string cle, ConfigEntry<KeyboardShortcut> cible, KeyCode defaut)
        {
            var def = new ConfigDefinition("Diagnostic", cle);
            string v;
            if (!orphelins.TryGetValue(def, out v)) return false;
            orphelins.Remove(def);
            v = v == null ? "" : v.Trim();
            KeyCode k;
            try { k = (KeyCode)Enum.Parse(typeof(KeyCode), v, true); }
            catch { Logger.LogWarning("Touches : ancienne valeur ignorée [Diagnostic] " + cle + " = « " + v + " »."); return true; }
            if (k != defaut && cible.Value.Equals(cible.DefaultValue))
            {
                cible.Value = k == KeyCode.None ? KeyboardShortcut.Empty : new KeyboardShortcut(k);
                Logger.LogInfo("Touches : ancien réglage repris : [Diagnostic] " + cle + " = " + v + " → [Touches] " + cle + ".");
            }
            return true;
        }

        void Awake()
        {
            Instance = this;
            Commun.Rapport.Initialiser(this, Logger, "Diagnostics", Version);
            FreezeThresholdMs = Config.Bind("Diagnostic", "SeuilFreezeMs", 150f,
                "Une image plus longue que ce seuil (ms) est notée comme freeze.");
            SlowCallThresholdMs = Config.Bind("Diagnostic", "SeuilAppelLentMs", 20f,
                "Un appel à une fonction surveillée plus long que ce seuil (ms) est noté.");
            // 0.14.1 : raccourcis réglables avec combinaison (KeyboardShortcut), dans la nouvelle section [Touches]. Les
            // anciennes clés [Diagnostic] TouchePanneau / ToucheRecensement (KeyCode, jusqu'en 0.14.0) sont reprises une fois
            // par ReprendreAnciennesTouches (F8 et F12 étaient fixes, rien à reprendre). Le rapport de bug reste sur Ctrl+F12
            // (code commun) : un raccourci n'est reconnu que si aucune autre touche de modification n'est enfoncée, donc
            // F12 seule et Ctrl+F12 ne se confondent pas.
            ToggleKey = Config.Bind("Touches", "TouchePanneau", new KeyboardShortcut(KeyCode.F10),
                "Affiche/masque le panneau de diagnostic. Vide = désactivé.");
            CensusKey = Config.Bind("Touches", "ToucheRecensement", new KeyboardShortcut(KeyCode.F11),
                "Recense la taille des grosses tables du jeu (résultat dans le CSV). Vide = désactivé.");
            TypeCensusKey = Config.Bind("Touches", "ToucheComptageTypes", new KeyboardShortcut(KeyCode.F8),
                "Compte les objets en mémoire par type (jusqu'à 60 s de calcul, jeu figé pendant ce temps). Vide = désactivé.");
            LuaHeapKey = Config.Bind("Touches", "ToucheNettoyageLua", KeyboardShortcut.Empty,
                "EXPÉRIMENTAL : vide les cases mortes de la réserve Lua (F12 avant la version 0.14.1). Désactivé par défaut, car " +
                "une pression accidentelle modifie l'état du jeu ; saisir par exemple F12 pour le réactiver. Vide = désactivé.");
            MenuDetail = Config.Bind("Diagnostic", "DetailConstructionMenus", false,
                "Détaille la construction des menus (temps de Instantiate et de ~40 fonctions Unity et du jeu : GetComponent, " +
                "SetActive, SetParent…). Ces fonctions sont appelées partout, à chaque image : les surveiller coûte un peu " +
                "même hors des menus. Désactivé : seule la durée totale de chaque menu de plus de 500 ms est notée. Pris en " +
                "compte au prochain lancement du jeu.");
            // relecture 0.14.1 : le suivi des panneaux Structures/Blocs regarde InputModeController.Update à chaque image ;
            // le blocage qu'il cherchait est corrigé par RelaisProtege (IA), il ne sert donc plus qu'en cas de récidive.
            SuiviPanneaux = Config.Bind("Diagnostic", "SuiviPanneauxConstruction", false,
                "Écrit dans le journal le chemin suivi par les boutons Structures et Blocs (lignes « [Panneaux] », 300 au plus), " +
                "pour comprendre un menu de construction qui refuse de s'ouvrir. Surveille une fonction appelée à chaque image : " +
                "à n'activer que pour enquêter. Jeu d'origine : sans objet. Désactivé par défaut. Pris en compte au prochain " +
                "lancement du jeu.");
            ReprendreAnciennesTouches();

            OpenCsv();
            PatchSuspects();
            _lastGcCount = SafeGcCount();
            _frameWatch.Start();
            Logger.LogInfo("Diagnostic actif. Panneau : " + ToggleKey.Value + ", recensement : " + CensusKey.Value +
                ", types : " + TypeCensusKey.Value + ", nettoyage Lua : " + (LuaHeapKey.Value.MainKey == KeyCode.None ? "désactivé" : LuaHeapKey.Value.ToString()));
        }

        void OpenCsv()
        {
            try
            {
                string path = Path.Combine(Paths.BepInExRootPath, "CastleStoryRework_freezes.csv");
                bool isNew = !File.Exists(path);
                _csv = new StreamWriter(path, true, new UTF8Encoding(true)) { AutoFlush = true };
                if (isNew) _csv.WriteLine("heure;temps_jeu_s;type;duree_ms;gc_pendant;memoire_mo;detail");
                _csv.WriteLine(DateTime.Now.ToString("HH:mm:ss") + ";0;DEMARRAGE;0;0;0;version " + Version);
            }
            catch (Exception e)
            {
                Logger.LogError("Impossible d'ouvrir le CSV : " + e.Message);
            }
        }

        void PatchSuspects()
        {
            var harmony = new Harmony(Guid);
            var prefix = new HarmonyMethod(typeof(Timing).GetMethod("Prefix", BindingFlags.Static | BindingFlags.Public));
            var postfix = new HarmonyMethod(typeof(Timing).GetMethod("Postfix", BindingFlags.Static | BindingFlags.Public));
            int ok = 0;
            foreach (string s in Suspects)
            {
                string[] parts = s.Split('|');
                Type t = AccessTools.TypeByName(parts[0]);
                if (t == null) { Logger.LogWarning("Type introuvable : " + parts[0]); continue; }
                foreach (MethodInfo m in t.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (m.Name != parts[1] || m.IsAbstract || m.ContainsGenericParameters) continue;
                    try
                    {
                        harmony.Patch(m, prefix, postfix);
                        ok++;
                        Logger.LogInfo("Surveillé : " + parts[0] + "." + m.Name);
                    }
                    catch (Exception e)
                    {
                        Logger.LogWarning("Échec du patch " + s + " : " + e.Message);
                    }
                }
            }
            Logger.LogInfo(ok + " fonction(s) surveillée(s).");
            PatchLoading(harmony, prefix, postfix);
            Logger.LogInfo("Lua : " + LuaTiming.Patch(harmony) + " point(s) d'appel chronométré(s).");
            try { Logger.LogInfo("Menus : " + MenuTiming.Patch(harmony, MenuDetail.Value) + " point(s) chronométré(s) (LoadMenuTable" + (MenuDetail.Value ? ", Instantiate et détail)." : ", sans détail).")); }
            catch (Exception e) { Logger.LogWarning("Menus : " + e.Message); }
            try { Logger.LogInfo("Erreurs Lua : " + LuaErreurs.Patch(harmony) + " point(s) de capture."); }
            catch (Exception e) { Logger.LogWarning("Erreurs Lua : " + e.Message); }
            if (SuiviPanneaux.Value)
            {
                try { Logger.LogInfo("Panneaux Structures/Blocs : " + Panneaux.Patch(harmony) + " point(s) de suivi."); }
                catch (Exception e) { Logger.LogWarning("Panneaux : " + e.Message); }
            }
            else Logger.LogInfo("Panneaux Structures/Blocs : suivi désactivé (SuiviPanneauxConstruction).");
        }

        // Chargement : chaque étape de GameLoader est une coroutine ; on chronomètre ses MoveNext,
        // et on recopie dans le journal les jalons du profileur de chargement du jeu (LoadingProfiler.AddEntry).
        void PatchLoading(Harmony harmony, HarmonyMethod prefix, HarmonyMethod postfix)
        {
            int n = 0;
            try
            {
                Type gl = AccessTools.TypeByName("Brix.Engine.GameLoader");
                if (gl != null)
                    foreach (Type nt in gl.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
                    {
                        // 0.14.1 : seulement les coroutines ; les fermetures (<StartLua>c__AnonStorey…) n'ont pas de MoveNext
                        // et AccessTools faisait avertir HarmonyX pour chacune
                        if (!typeof(System.Collections.IEnumerator).IsAssignableFrom(nt)) continue;
                        MethodInfo mn = AccessTools.Method(nt, "MoveNext");
                        if (mn == null || mn.ContainsGenericParameters) continue;
                        try { harmony.Patch(mn, prefix, postfix); n++; } catch { }
                    }
                Type lp = AccessTools.TypeByName("Brix.Utils.LoadingProfiler");
                MethodInfo add = lp == null ? null : AccessTools.Method(lp, "AddEntry");
                if (add != null)
                    harmony.Patch(add, postfix: new HarmonyMethod(typeof(Plugin).GetMethod("LoadingEntryPostfix", BindingFlags.Static | BindingFlags.Public)));
                Type gs = AccessTools.TypeByName("Brix.Engine.GameSignals");
                int sig = 0;
                if (gs != null)
                {
                    foreach (MethodInfo mi in gs.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                    {
                        if (mi.Name != "Invoke" || mi.IsGenericMethodDefinition || mi.GetParameters().Length < 1) continue;
                        try
                        {
                            harmony.Patch(mi, new HarmonyMethod(typeof(Plugin).GetMethod("SignalPrefix", BindingFlags.Static | BindingFlags.Public)),
                                new HarmonyMethod(typeof(Plugin).GetMethod("SignalPostfix", BindingFlags.Static | BindingFlags.Public)));
                            sig++;
                        }
                        catch { }
                    }
                    foreach (FieldInfo f in gs.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                    {
                        try { object v = f.GetValue(null); if (v != null && !_signalNames.ContainsKey(v)) _signalNames[v] = f.Name; } catch { }
                    }
                }
                Logger.LogInfo("Chargement : " + n + " étape(s) de GameLoader chronométrée(s), " + sig + " Invoke de signaux suivis" + (add != null ? ", jalons du jeu suivis." : "."));
            }
            catch (Exception e) { Logger.LogWarning("Chargement : " + e.Message); }
        }

        static readonly Dictionary<object, string> _signalNames = new Dictionary<object, string>();

        public static void SignalPrefix(out long __state) { __state = Stopwatch.GetTimestamp(); }

        // 0.14.1 : __0 au lieu de object[] __args (un tableau alloué à chaque signal émis)
        public static void SignalPostfix(long __state, object __0)
        {
            double ms = (Stopwatch.GetTimestamp() - __state) * 1000.0 / Stopwatch.Frequency;
            if (ms < 100) return;
            string name = "?";
            try
            {
                object s0 = __0;
                if (s0 != null && !_signalNames.TryGetValue(s0, out name))
                {
                    name = s0.GetType().Name;
                    Type gs = AccessTools.TypeByName("Brix.Engine.GameSignals");
                    if (gs != null)
                        foreach (FieldInfo f in gs.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                            if (ReferenceEquals(f.GetValue(null), s0)) { name = f.Name; _signalNames[s0] = name; break; }
                }
            }
            catch { }
            string line = string.Format("signal {0} {1:0} ms", name, ms);
            SlowCallsThisFrame.Add(line);
            Instance.Logger.LogInfo("[Chargement] " + line);
        }

        public static void LoadingEntryPostfix(object[] __args)
        {
            try
            {
                string name = __args != null && __args.Length > 0 ? Convert.ToString(__args[0]) : "?";
                Instance.Logger.LogInfo(string.Format("[Chargement] jalon {0} à {1:0.0} s", name, Time.realtimeSinceStartup));
                Instance.Write("JALON", 0f, 0, name);
            }
            catch { }
        }

        // Rythme : images par seconde, ticks d'IA par seconde (FixedUpdate : c'est là que les Bricktrons « réfléchissent »).
        int _fixedCount, _frameCount;
        float _rhythmStart = -1f;
        void FixedUpdate() { _fixedCount++; }
        void ReportRhythm()
        {
            _frameCount++;
            float now = Time.realtimeSinceStartup;
            if (_rhythmStart < 0f) { _rhythmStart = now; _fixedCount = 0; _frameCount = 0; return; }
            float dt = now - _rhythmStart;
            if (dt < 120f) return;
            Logger.LogInfo(string.Format("[Rythme] 2 dernières minutes : {0:0} images/s, {1:0.0} ticks d'IA/s (fixedDeltaTime {2:0.000} s, vitesse x{3:0.##}) → une décision de Bricktron toutes les {4:0.0} images.",
                _frameCount / dt, _fixedCount / dt, Time.fixedDeltaTime, Time.timeScale, _fixedCount > 0 ? (float)_frameCount / _fixedCount : 0f));
            _rhythmStart = now; _fixedCount = 0; _frameCount = 0;
        }

        void Update()
        {
            ReportRhythm();
            float frameMs = (float)_frameWatch.Elapsed.TotalMilliseconds;
            _frameWatch.Reset();
            _frameWatch.Start();

            if (frameMs > 0f) _fpsSmoothed = Mathf.Lerp(_fpsSmoothed, 1000f / frameMs, 0.1f);

            int gc = SafeGcCount();
            int gcDelta = gc - _lastGcCount;
            _lastGcCount = gc;

            if (frameMs >= FreezeThresholdMs.Value && Time.realtimeSinceStartup > 5f)
            {
                _freezeCount++;
                if (frameMs > _worstMs) _worstMs = frameMs;
                string detail = SlowCallsThisFrame.Count == 0
                    ? "aucune fonction surveillee lente"
                    : string.Join(" + ", SlowCallsThisFrame.ToArray());
                Write("FREEZE", frameMs, gcDelta, detail);
                Logger.LogWarning(string.Format("FREEZE {0:0} ms | GC +{1} | {2}", frameMs, gcDelta, detail));
            }
            else
            {
                foreach (string call in SlowCallsThisFrame) Write("APPEL_LENT", 0f, gcDelta, call);
            }
            SlowCallsThisFrame.Clear();

            if (ToggleKey.Value.IsDown()) _showPanel = !_showPanel;

            // Relevé mémoire toutes les 2 s pendant les 5 premières minutes, puis toutes les 30 s.
            float now = Time.realtimeSinceStartup;
            float period = now < 300f ? 2f : 30f;
            if (now - _lastMemSample >= period)
            {
                _lastMemSample = now;
                Write("MEMOIRE", 0f, 0, "gc_total=" + gc);
            }

            if (CensusKey.Value.IsDown()) { LuaHeap.Run(this, false); Census.Run(this); }
            if (LuaHeapKey.Value.IsDown()) LuaHeap.Run(this, true);
            if (TypeCensusKey.Value.IsDown()) TypeCensus.Run(this);
        }

        float _lastMemSample;
        internal new BepInEx.Logging.ManualLogSource Logger { get { return base.Logger; } }

        internal void Write(string kind, float ms, int gcDelta, string detail)
        {
            if (_csv == null) return;
            try
            {
                _csv.WriteLine(string.Format("{0};{1:0.0};{2};{3:0};{4};{5:0};{6}",
                    DateTime.Now.ToString("HH:mm:ss"), Time.realtimeSinceStartup, kind, ms, gcDelta,
                    GC.GetTotalMemory(false) / (1024f * 1024f), detail.Replace(';', ',')));
            }
            catch { }
        }

        static int SafeGcCount()
        {
            try { return GC.CollectionCount(0); } catch { return 0; }
        }

        void Start() { useGUILayout = false; }   // 0.14.1 : OnGUI sans GUILayout, pas de passe de mise en page à chaque image

        // textes du panneau refaits 2 fois par seconde au plus (string.Format à chaque OnGUI : plusieurs fois par image)
        string _gFps, _gMem, _gFrz, _gKeys, _gLua;
        float _gAt;

        void OnGUI()
        {
            if (!_showPanel) return;
            float now = Time.realtimeSinceStartup;
            if (_gFps == null || now - _gAt >= 0.5f)
            {
                _gAt = now;
                _gFps = string.Format("FPS : {0:0}", _fpsSmoothed);
                _gMem = string.Format("Mémoire gérée : {0:0} Mo", GC.GetTotalMemory(false) / (1024f * 1024f));
                _gFrz = string.Format("Freezes : {0} (pire : {1:0} ms)", _freezeCount, _worstMs);
                _gKeys = CensusKey.Value + " : recensement mémoire, " + TypeCensusKey.Value + " : types";
                _gLua = LuaHeapKey.Value.MainKey == KeyCode.None ? "Nettoyage réserve Lua : sans touche" : LuaHeapKey.Value + " : nettoyage réserve Lua (expérimental)";
            }
            GUI.Box(new Rect(10, 10, 300, 131), "Castle Story Rework - Diagnostics");
            GUI.Label(new Rect(20, 32, 250, 20), _gFps);
            GUI.Label(new Rect(20, 50, 250, 20), _gMem);
            GUI.Label(new Rect(20, 68, 250, 20), _gFrz);
            GUI.Label(new Rect(20, 86, 280, 20), _gKeys);
            GUI.Label(new Rect(20, 104, 280, 20), _gLua);
            GUI.Label(new Rect(20, 122, 280, 20), "Journal : BepInEx\\CastleStoryRework_freezes.csv");
        }

        void OnDestroy()
        {
            try { if (_csv != null) _csv.Close(); } catch { }
        }
    }

    // Recensement : explore les objets du jeu à partir de « racines » (registres statiques, moteurs, composants)
    // et estime la place prise par chaque tableau / collection. Résultat : les 20 plus gros dans le CSV.
    public static class Census
    {
        static readonly string[] StaticRoots =
        {
            "Brix.Engine.Voxel", "Brix.Game.Components.Volumes.VolumeRegistry", "Brix.Engine.Nature.NatureRegistry",
            "Brix.Legacy.TreeRegistry", "Brix.Engine.Blocks.BlockEngine", "Brix.Engine.FlatWorld.Layers.LayerVoxelEngine",
            "Brix.Engine.FlatWorld.FlatWorld", "Brix.Engine.MegaVoxel", "Brix.Pathfinding.Pathfinding",
        };
        static readonly string[] SingletonOf = { "Brix.Engine.Blocks.BlockEngine" }; // BrixSingleton<T>.Instance
        const int MaxDepth = 5;
        const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        class RefEq : IEqualityComparer<object>
        {
            public new bool Equals(object a, object b) { return ReferenceEquals(a, b); }
            public int GetHashCode(object o) { return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o); }
        }
        struct Hit { public string Path; public long Count; public long Bytes; }

        static HashSet<object> _seen;
        static List<Hit> _hits;

        public static void Run(Plugin p)
        {
            Stopwatch sw;
            _seen = new HashSet<object>(new RefEq());
            _hits = new List<Hit>();
            // 1) Mémoire réellement vivante : on force un nettoyage complet et on le chronomètre.
            long before = GC.GetTotalMemory(false);
            var gcw = Stopwatch.StartNew();
            long live = GC.GetTotalMemory(true);
            gcw.Stop();
            p.Write("GC_FORCE", (float)gcw.Elapsed.TotalMilliseconds, 1, string.Format(
                "avant={0:0} Mo apres={1:0} Mo (memoire vivante) duree_gc_complet={2:0} ms",
                before / 1048576f, live / 1048576f, gcw.Elapsed.TotalMilliseconds));
            sw = Stopwatch.StartNew();

            try
            {
                _progress = new StreamWriter(Path.Combine(Paths.BepInExRootPath, "CastleStoryRework_recensement_en_cours.txt"), false) { AutoFlush = true };
            }
            catch { _progress = null; }
            int roots = 0;
            foreach (string tn in StaticRoots)
            {
                Type t = AccessTools.TypeByName(tn);
                if (t == null) continue;
                foreach (FieldInfo f in t.GetFields(Stat)) { Progress(t.FullName + "." + f.Name); Visit(t.Name + "." + f.Name, Get(f, null), 0); roots++; }
            }
            // 2) Tous les champs statiques de toutes les classes du jeu (Lua, UI, réseau, sauvegardes...).
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                string an = asm.GetName().Name;
                if (an != "Assembly-CSharp-firstpass" && an != "Brix.Core" && an != "Assembly-CSharp"
                    && an != "MoonSharp.Interpreter" && an != "brix-common") continue;
                Type[] types;
                try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types; }
                foreach (Type t in types)
                {
                    if (t == null || t.ContainsGenericParameters) continue;
                    FieldInfo[] fs;
                    try { fs = t.GetFields(Stat); } catch { continue; }
                    foreach (FieldInfo f in fs)
                    {
                        if (f.IsLiteral || f.FieldType.IsPrimitive || f.FieldType.IsEnum) continue;
                        Progress(an + ":" + t.FullName + "." + f.Name);
                        Visit(an.Substring(0, Math.Min(4, an.Length)) + ":" + t.Name + "." + f.Name, Get(f, null), 0);
                        roots++;
                    }
                }
            }
            Type single = AccessTools.TypeByName("Brix.Components.BrixSingleton`1");
            foreach (string tn in SingletonOf)
            {
                Type t = AccessTools.TypeByName(tn);
                if (single == null || t == null) continue;
                try
                {
                    Type g = single.MakeGenericType(t);
                    PropertyInfo pi = g.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy);
                    object o = pi != null ? pi.GetValue(null, null) : null;
                    if (o != null) { Visit(t.Name + ".Instance", o, 0); roots++; }
                }
                catch { }
            }
            foreach (MonoBehaviour mb in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>())
            {
                if (mb == null) continue;
                string ns = mb.GetType().Namespace ?? "";
                if (ns.StartsWith("UnityEngine") || ns.StartsWith("BepInEx") || ns.StartsWith("CastleStoryRework")) continue;
                Progress("composant:" + mb.GetType().FullName);
                VisitFields(mb.GetType().Name, mb, 0);
                roots++;
            }
            _hits.Sort((a, b) => b.Bytes.CompareTo(a.Bytes));
            var sb = new StringBuilder();
            long total = 0;
            for (int i = 0; i < _hits.Count; i++)
            {
                total += _hits[i].Bytes;
                if (i < 20) sb.AppendFormat("{0}={1} (~{2:0} Mo) | ", _hits[i].Path, _hits[i].Count, _hits[i].Bytes / 1048576f);
            }
            string text = string.Format("racines={0} objets_vus={1} estime_total~{2:0} Mo en {3} ms | {4}",
                roots, _seen.Count, total / 1048576f, sw.ElapsedMilliseconds, sb.ToString().TrimEnd(' ', '|'));
            try { if (_progress != null) { _progress.WriteLine("TERMINE"); _progress.Close(); } } catch { }
            _progress = null;
            p.Write("RECENSEMENT", 0f, 0, text);
            p.Logger.LogInfo("Recensement : " + text);
            _seen = null; _hits = null;
        }

        static void Visit(string path, object o, int depth)
        {
            if (o == null || depth > MaxDepth) return;
            Type t = o.GetType();
            if (t.IsPrimitive || t.IsEnum || o is string || o is Delegate || o is Type || o is MemberInfo) return;
            if (o is UnityEngine.Object && depth > 0) return; // les composants Unity sont des racines séparées
            if (t.IsValueType) return;
            if (!_seen.Add(o)) return;

            Array arr = o as Array;
            if (arr != null)
            {
                Type et = t.GetElementType();
                long bytes;
                if (et.IsPrimitive) bytes = (long)Buffer.ByteLength(arr);
                else if (et.IsValueType) bytes = (long)arr.Length * SafeSize(et);
                else bytes = (long)arr.Length * 8;
                if (arr.Length >= 1000) _hits.Add(new Hit { Path = path + "[" + et.Name + "]", Count = arr.Length, Bytes = bytes });
                // On descend dans les petits tableaux d'objets (ex. tableau de couches / de chunks)
                if (!et.IsValueType && arr.Length <= 256)
                    for (int i = 0; i < arr.Length; i++) Visit(path + "[" + i + "]", arr.GetValue(i), depth + 1);
                return;
            }
            var col = o as System.Collections.ICollection;
            if (col != null)
            {
                int n = 0;
                try { n = col.Count; } catch { }
                if (n >= 1000) _hits.Add(new Hit { Path = path + "{" + ShortName(t) + "}", Count = n, Bytes = (long)n * 48 });
                // Échantillon : le premier élément (ex. Dictionary<XYZ, Chunk> -> on regarde un Chunk)
                if (n > 0 && depth < MaxDepth)
                {
                    try
                    {
                        var e = col.GetEnumerator();
                        if (e.MoveNext())
                        {
                            object first = e.Current;
                            if (first is System.Collections.DictionaryEntry) first = ((System.Collections.DictionaryEntry)first).Value;
                            else if (first != null && first.GetType().IsGenericType && first.GetType().Name.StartsWith("KeyValuePair"))
                                first = first.GetType().GetProperty("Value").GetValue(first, null);
                            if (first != null && !first.GetType().IsPrimitive && !(first is string))
                            {
                                long before = Sum();
                                Visit(path + "{1er}", first, depth + 1);
                                // extrapolation : si un élément contient de gros tableaux, multiplier par n
                                long per = Sum() - before;
                                if (per > 0 && n > 1)
                                    _hits.Add(new Hit { Path = path + "{x" + n + " elements, extrapole}", Count = n, Bytes = per * (n - 1) });
                            }
                        }
                    }
                    catch { }
                }
                return;
            }
            VisitFields(path, o, depth);
        }

        static void VisitFields(string path, object o, int depth)
        {
            for (Type t = o.GetType(); t != null && t != typeof(object) && t != typeof(MonoBehaviour); t = t.BaseType)
            {
                foreach (FieldInfo f in t.GetFields(Inst | BindingFlags.DeclaredOnly))
                {
                    if (f.FieldType.IsPrimitive || f.FieldType.IsEnum) continue;
                    Visit(path + "." + f.Name, Get(f, o), depth + 1);
                }
            }
        }

        static long Sum() { long s = 0; foreach (Hit h in _hits) s += h.Bytes; return s; }

        static long SafeSize(Type t)
        {
            try { return System.Runtime.InteropServices.Marshal.SizeOf(t); } catch { return 16; }
        }

        static string ShortName(Type t)
        {
            string n = t.Name; int i = n.IndexOf('`'); return i > 0 ? n.Substring(0, i) : n;
        }

        static bool IsSafe(FieldInfo f)
        {
            try
            {
                Type ft = f.FieldType;
                if (ft.IsPointer || ft.IsByRef || ft == typeof(IntPtr) || ft == typeof(UIntPtr)) return false;
                if (ft == typeof(TypedReference) || ft == typeof(ArgIterator) || ft == typeof(RuntimeArgumentHandle)) return false;
                if (ft.ContainsGenericParameters || f.DeclaringType == null || f.DeclaringType.ContainsGenericParameters) return false;
                if (f.IsStatic && f.IsDefined(typeof(ThreadStaticAttribute), false)) return false;
                if (f.IsStatic && f.DeclaringType.IsValueType) return false;
                if (ft.IsValueType && !ft.IsPrimitive) return false; // on ne lit pas les structures (risque de crash Mono)
                string n = ft.FullName ?? "";
                if (n.StartsWith("System.Reflection") || n.StartsWith("System.Threading") || n.StartsWith("Mono.")) return false;
                return true;
            }
            catch { return false; }
        }

        static object Get(FieldInfo f, object target)
        {
            if (!IsSafe(f)) return null;
            try { return f.GetValue(target); } catch { return null; }
        }

        static StreamWriter _progress;
        static void Progress(string root)
        {
            try { if (_progress != null) _progress.WriteLine(root); } catch { }
        }
    }

    public static class Timing
    {
        public static void Prefix(out long __state)
        {
            __state = Stopwatch.GetTimestamp();
        }

        public static void Postfix(long __state, MethodBase __originalMethod)
        {
            double ms = (Stopwatch.GetTimestamp() - __state) * 1000.0 / Stopwatch.Frequency;
            if (ms >= Plugin.SlowCallThresholdMs.Value)
            {
                Type dt = __originalMethod.DeclaringType;
                string owner = dt.DeclaringType != null ? dt.DeclaringType.Name + "/" + dt.Name : dt.Name;
                Plugin.SlowCallsThisFrame.Add(string.Format("{0}.{1} {2:0} ms", owner, __originalMethod.Name, ms));
            }
        }
    }
}

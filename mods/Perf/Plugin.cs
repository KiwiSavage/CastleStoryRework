// CastleStoryRework.Perf — optimisations sans changer le gameplay (BepInEx 5 + Harmony).
// 1. Réserve Lua (MoonSharp.Interpreter.HeapAllocatedDynValue) : le jeu réserve un tableau FIXE de
//    10 485 760 DynValue (struct 16 o ≈ 160 Mo) + 10 485 760 compteurs (40 Mo), parcouru en entier à chaque
//    passage du ramasse-miettes, alors qu'une partie en utilise ~177 000. On le remplace par un tableau plus
//    petit qui s'agrandit automatiquement (x2) bien avant d'être plein.
// 2. GameAnalytics : le serveur de statistiques n'existe plus ; on neutralise les envois.
// 3. Références faibles du Lua : chaque Script garde une WeakReference vers CHAQUE fonction et table Lua créée
//    (Script._childClosures / _childTables, pour pouvoir les détruire dans Script._Kill), sans jamais retirer
//    les mortes : ~1 070 000 WeakReference après une partie, dont la grande majorité mortes. Le ramasse-miettes
//    de Unity 5.6 traite chaque référence faible à chaque passage. On retire régulièrement les mortes
//    (seuls Register*, Deregister* et _Kill utilisent ces listes, sans mémoriser de position).
// 4. Multijoueur : déplacements à vitesse constante chez l'invité (FluiditeInvite.cs), poses en double refusées
//    chez l'hôte pendant un lag (DoublonsPose.cs).
// Réglages : BepInEx\config\fr.kiwisavage.castlestoryrework.perf.cfg
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Perf
{
    [BepInPlugin(Guid, "Castle Story Rework - Performance", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "fr.kiwisavage.castlestoryrework.perf";
        public const string Version = "0.11.0";

        ConfigEntry<bool> _luaHeapEnabled;
        ConfigEntry<int> _luaHeapInitial;
        ConfigEntry<int> _luaHeapMargin;
        ConfigEntry<bool> _disableAnalytics;
        ConfigEntry<float> _weakPruneSeconds;
        ConfigEntry<int> _preGrowMb;
        static ConfigEntry<int> _thumbWidth;
        ConfigEntry<int> _freeMarginMb;
        static ConfigEntry<bool> _skipStartCollect;
        static ConfigEntry<bool> _fluidite;
        static ConfigEntry<float> _doublonsPose;
        static ConfigEntry<bool> _fastFactory;
        static ConfigEntry<bool> _reuseMenu;
        internal static bool FastFactory { get { return _fastFactory != null && _fastFactory.Value; } }
        internal static bool ReuseMenuElements { get { return _reuseMenu != null && _reuseMenu.Value; } }
        ConfigEntry<int> _maxHeapMb;
        internal static BepInEx.Logging.ManualLogSource Log;

        static readonly List<WeakReference> _scripts = new List<WeakReference>();
        static FieldInfo _fChildClosures, _fChildTables;
        float _nextPrune;

        FieldInfo _fValues, _fRefCount, _fSize, _fEmpty;
        float _nextCheck;
        bool _luaReady;

        void Awake()
        {
            Commun.Rapport.Initialiser(this, Logger, "Performance", Version);
            _luaHeapEnabled = Config.Bind("ReserveLua", "Activer", true,
                "Remplace la réserve Lua fixe de 10,5 millions de cases (~200 Mo) par une réserve extensible.");
            _luaHeapInitial = Config.Bind("ReserveLua", "TailleInitiale", 1048576,
                "Nombre de cases au départ (1 048 576 ≈ 20 Mo). Une partie en utilise ~177 000.");
            _luaHeapMargin = Config.Bind("ReserveLua", "MargeAvantAgrandissement", 262144,
                "La réserve double dès qu'il reste moins de cases libres que cette marge (vérifié chaque seconde).");
            _disableAnalytics = Config.Bind("GameAnalytics", "Desactiver", true,
                "Neutralise l'envoi de statistiques vers le serveur GameAnalytics du studio (hors ligne).");

            _weakPruneSeconds = Config.Bind("ReferencesFaibles", "NettoyageToutesLesSecondes", 20f,
                "Retire des listes Script._childClosures / _childTables les références vers des fonctions/tables Lua " +
                "qui n'existent plus. Ne tourne qu'après un passage du ramasse-miettes (avant, aucune référence n'a pu mourir) ; " +
                "durée journalisée si elle dépasse 20 ms. Jeu d'origine : jamais nettoyées. 0 = désactivé.");

            _preGrowMb = Config.Bind("Memoire", "TasMinimalMo2", -1,
                "Fait grandir une fois, au démarrage, le tas mémoire de Mono jusqu'à cette taille (en Mo). Ce tas ne " +
                "rétrécit jamais : avec de la place d'avance, le ramasse-miettes se déclenche beaucoup moins souvent " +
                "pendant le chargement d'une partie (qui gelait ~11 s avec une douzaine de passages). 0 = désactivé. " +
                "-1 = automatique selon la RAM : 24 Go et plus → 3584 ; 12 Go et plus → 2560 ; sinon 2048. Mesuré le 3/12 : avec " +
                "2048, le tas était plein (2024 Mo utilisés) en fin de chargement → 2 passages complets du ramasse-miettes, gel de 9,6 s.");

            _thumbWidth = Config.Bind("Sauvegarde", "LargeurMiniature", 640,
                "Largeur maximale (pixels) de la miniature enregistrée avec chaque sauvegarde. Le jeu enregistrait une " +
                "capture plein écran (~9 Mo de PNG, encodée pendant la sauvegarde). 0 = taille d'origine.");
            _freeMarginMb = Config.Bind("Memoire", "MargeLibreMo", -1,
                "Place libre gardée en permanence dans le tas Mono pendant la partie. Sans marge, le tas est plein après le " +
                "chargement et le ramasse-miettes repasse dès que 15-30 Mo sont alloués (gel ~0,5 s toutes les 20-30 s). " +
                "Mesurée juste après un passage naturel du ramasse-miettes (au plus toutes les 10 s), quand l'occupation du tas est " +
                "exacte : mesurée à un autre moment, les objets morts pas encore ramassés comptaient comme utilisés et la marge " +
                "grandissait pour rien. L'agrandissement se fait par blocs de 32 Mo, en lots de 35 ms au plus toutes les 0,25 s, " +
                "au moins 3 s après le ramasse-miettes et 10 s après le niveau prêt, jamais pendant une sauvegarde ni dans les 5 s " +
                "qui suivent. Jeu d'origine : aucune marge. " +
                "-1 = automatique selon la RAM du PC (32 Go : 1024 ; 16 Go : 768 ; 8 Go : 256). 0 = désactivé.");
            _maxHeapMb = Config.Bind("Memoire", "TasMaximalMo", -1,
                "Taille maximale du tas que la marge libre peut atteindre. -1 = automatique : 40 % de la RAM du PC " +
                "(8 Go → 3,2 Go ; 32 Go → plafonné à 6 Go).");
            _fastFactory = Config.Bind("Chargement", "RangementRapideDesObjetsCrees", true,
                "Chaque objet créé par le jeu (dont les 25 000 éléments des menus au chargement) était rangé deux fois avec un " +
                "calcul de position monde et une vérification de chemin coûteuse. Version rapide quand le dossier par défaut " +
                "est à l'origine (résultat identique).");
            _reuseMenu = Config.Bind("Chargement", "GarderLesElementsDesMenus", true,
                "À chaque ouverture d'un menu, le jeu détruisait puis recréait tous ses éléments déjà créés (mesuré : ~2,8 s " +
                "de destructions par menu au chargement d'une partie, plus la re-création). Les éléments existants sont " +
                "gardés et simplement réinitialisés. Désactiver si un menu s'affiche mal.");
            _skipStartCollect = Config.Bind("Chargement", "SauterNettoyageDeDemarrage", true,
                "Le « Vidangeur » du jeu lance un grand nettoyage (Resources.UnloadUnusedAssets, vidage des réserves d'objets, " +
                "GC.Collect) juste quand la partie devient prête : plusieurs secondes de gel, alors que rien n'est à jeter juste " +
                "après un chargement. Les nettoyages périodiques (toutes les 5-15 min, caméra immobile) sont conservés.");
            _fluidite = Config.Bind("Multijoueur", "DeplacementsFluidesInvite", true,
                "Chez l'invité d'une partie multijoueur, les unités avancent à vitesse constante en passant par chaque position " +
                "reçue de l'hôte (une marche se franchit sans couper à travers le bloc) ; à sa mort, une unité est replacée à la dernière position de l'hôte avant que son cadavre apparaisse, pour qu'il ne naisse pas dans le sol. Jeu d'origine : elles partent vite puis freinent à chaque position reçue (au plus 6 par seconde), donc " +
                "avancent par à-coups. Sans effet chez l'hôte et en solo ; l'hôte n'a pas besoin du mod. Redémarrage nécessaire.");
            _doublonsPose = Config.Bind("Multijoueur", "RefusPosesEnDoubleSecondes", 3f,
                "Chez l'hôte : refuse la pose d'un plan identique, au même endroit et dans la même orientation, qu'un plan posé " +
                "il y a moins de ce nombre de secondes et toujours là (poses de l'hôte lui-même comprises). Pendant un lag, l'invité ne voit pas son bloc apparaître, clique de nouveau, et l'hôte " +
                "reçoit plusieurs ordres de pose identiques à la fois. Jeu d'origine : ils peuvent tous passer et deux plans " +
                "se retrouvent au même endroit. 0 = désactivé. Seul l'hôte a besoin du mod. Redémarrage nécessaire.");
            Log = Logger;
            Logger.LogInfo(string.Format("RAM du PC : {0} Mo → marge libre {1} Mo, tas maximal {2} Mo.",
                SystemInfo.systemMemorySize, MarginMb(), MaxHeapMb()));

            int pre = _preGrowMb.Value;
            if (pre < 0)
            {
                int ram = SystemInfo.systemMemorySize;
                pre = ram >= 24000 ? 3584 : ram >= 12000 ? 2560 : 2048;
            }
            if (pre > 0) PreGrowHeap(pre);
            if (_thumbWidth.Value > 0) InitThumbnail();
            InitSuiviSauvegarde();
            InitVidangeur();
            if (_luaHeapEnabled.Value) InitLuaHeap();
            if (_weakPruneSeconds.Value > 0f) InitWeakPrune();
            if (_disableAnalytics.Value) DisableAnalytics();
            if (_fastFactory.Value || _reuseMenu.Value)
            {
                try { Usine.Init(new HarmonyLib.Harmony(Guid + ".usine")); Logger.LogInfo("Usine : rangement rapide des objets créés (menus)."); }
                catch (Exception e) { Logger.LogWarning("Usine : " + e.Message); }
            }
            if (_fluidite.Value)
            {
                try { FluiditeInvite.Init(new HarmonyLib.Harmony(Guid + ".fluidite")); Logger.LogInfo("Patch OK : UNetTransform.BrixUpdate (déplacements fluides chez l'invité)"); }
                catch (Exception e) { Logger.LogWarning("Déplacements chez l'invité : " + e.Message); }
            }
            if (_doublonsPose.Value > 0f)
            {
                try { DoublonsPose.Init(new HarmonyLib.Harmony(Guid + ".doublons"), _doublonsPose.Value); Logger.LogInfo("Patch OK : UNetBlueprint.CmdSpawnPlacedBlueprint (poses en double refusées chez l'hôte)"); }
                catch (Exception e) { Logger.LogWarning("Poses en double : " + e.Message); }
            }
        }

        // ---------------------------------------------------------------- Tas mémoire Mono
        [System.Runtime.InteropServices.DllImport("mono", EntryPoint = "mono_gc_get_heap_size")]
        static extern long mono_gc_get_heap_size();

        static long HeapSize()
        {
            try { return mono_gc_get_heap_size(); } catch { return -1; }
        }

        void PreGrowHeap(int targetMb)
        {
            try
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                long target = (long)targetMb * 1024 * 1024;
                long before = HeapSize();
                // Gros morceaux : chaque agrandissement du tas crée une « section », et Boehm (Mono 5.6) en a un nombre
                // limité (« Too many heap sections » → plantage). Avec 16 Mo, ~128 sections : crash au chargement.
                const int chunk = 512 * 1024 * 1024;
                // Si la taille du tas est inconnue, on alloue simplement la quantité demandée.
                long toAlloc = before >= 0 ? target - before : target;
                if (toAlloc <= 0)
                {
                    Logger.LogInfo("Tas mémoire : déjà " + (before >> 20) + " Mo, rien à faire.");
                    return;
                }
                var hold = new List<byte[]>();
                long done = 0;
                while (done < toAlloc)
                {
                    int n = (int)Math.Min((long)chunk, toAlloc - done);
                    if (n < 16 * 1024 * 1024) break;
                    hold.Add(new byte[n]);
                    done += n;
                    if (before >= 0 && HeapSize() >= target) break;
                }
                hold.Clear();
                hold = null;
                GC.Collect();
                Logger.LogInfo(string.Format("Tas mémoire : {0} Mo -> {1} Mo en {2} ms (" + done / (1024 * 1024) + " Mo alloués en gros blocs).",
                    before < 0 ? "?" : (before >> 20).ToString(), HeapSize() < 0 ? "?" : (HeapSize() >> 20).ToString(),
                    sw.ElapsedMilliseconds));
            }
            catch (Exception e) { Logger.LogWarning("Tas mémoire : " + e.Message); }
        }

        // ---------------------------------------------------------------- Réserve Lua
        void InitLuaHeap()
        {
            try
            {
                Type t = AccessTools.TypeByName("MoonSharp.Interpreter.HeapAllocatedDynValue")
                         ?? AccessTools.TypeByName("HeapAllocatedDynValue");
                if (t == null) { Logger.LogWarning("Réserve Lua : type introuvable, rien n'est modifié."); return; }
                const BindingFlags st = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
                _fValues = t.GetField("_heapAllocatedDynValue", st);
                _fRefCount = t.GetField("_refCount", st);
                _fSize = t.GetField("_size", st);
                _fEmpty = t.GetField("_emptySlots", st);
                if (_fValues == null || _fRefCount == null || _fSize == null || _fEmpty == null)
                { Logger.LogWarning("Réserve Lua : champs introuvables, rien n'est modifié."); return; }

                int wanted = Math.Max(_luaHeapInitial.Value, 65536);
                object lk = _fEmpty.GetValue(null);
                lock (lk)
                {
                    Array oldValues = (Array)_fValues.GetValue(null);
                    int size = (int)_fSize.GetValue(null);
                    if (oldValues.Length <= wanted) { _luaReady = true; return; }
                    int newLen = wanted;
                    while (newLen < size + _luaHeapMargin.Value) newLen *= 2;
                    Resize(newLen, size);
                    Logger.LogInfo(string.Format("Réserve Lua : {0} -> {1} cases ({2} utilisées).", oldValues.Length, newLen, size));
                }
                _luaReady = true;
                PatchAllocate(t);
            }
            catch (Exception e)
            {
                Logger.LogError("Réserve Lua : échec, réserve d'origine conservée : " + e.Message);
            }
        }

        // v0.8.2 (plantage au chargement du 5/12 : IndexOutOfRange dans HeapAllocatedDynValue.Allocate, 1 048 578 cases
        // utilisées pour 1 048 576) : la vérification « chaque seconde » ne suffit pas quand le jeu crée plus de
        // 262 144 valeurs Lua dans une seule image (chargement des menus). On agrandit maintenant AVANT chaque
        // allocation si la réserve est presque pleine (test d'un entier, négligeable).
        static Plugin _self;
        static int _len, _calls;
        static bool _allocOn;
        void PatchAllocate(Type t)
        {
            try
            {
                _self = this;
                _len = ((Array)_fValues.GetValue(null)).Length;
                // 0.9.1 : Allocate() et aussi Allocate(int[]), qui réserve tout un tableau de cases d'un coup sans passer par
                // Allocate() (Allocate(ref DynValue) appelle Allocate(), déjà couvert)
                MethodInfo alloc = AccessTools.Method(t, "Allocate", Type.EmptyTypes);
                MethodInfo allocArr = AccessTools.Method(t, "Allocate", new[] { typeof(int[]) });
                if (alloc == null) { Logger.LogWarning("Réserve Lua : Allocate introuvable, agrandissement immédiat désactivé."); return; }
                var h = new Harmony(Guid + ".luaheap");
                h.Patch(alloc, prefix: new HarmonyMethod(typeof(Plugin).GetMethod("AllocatePrefix", BindingFlags.Static | BindingFlags.Public)));
                _allocOn = true;
                Logger.LogInfo("Patch OK : réserve Lua, agrandissement immédiat avant saturation (Allocate).");
                if (allocArr == null) Logger.LogWarning("Réserve Lua : Allocate(int[]) introuvable, seul Allocate() est surveillé.");
                else
                    try
                    {
                        h.Patch(allocArr, prefix: new HarmonyMethod(typeof(Plugin).GetMethod("AllocateArrayPrefix", BindingFlags.Static | BindingFlags.Public)));
                        Logger.LogInfo("Patch OK : réserve Lua, agrandissement immédiat avant saturation (Allocate(int[])).");
                    }
                    catch (Exception e) { Logger.LogWarning("Réserve Lua : Allocate(int[]) : " + e); }
            }
            catch (Exception e) { Logger.LogWarning("Réserve Lua : agrandissement immédiat : " + e.Message); }
        }

        public static void AllocatePrefix()
        {
            // contrôle toutes les 4 096 allocations (la marge de 262 144 cases laisse largement le temps)
            if (!_allocOn || ++_calls < 4096) return;
            _calls = 0;
            VerifierReserve(0);
        }

        public static void AllocateArrayPrefix(int[] __0)
        {
            if (!_allocOn || __0 == null) return;
            int n = __0.Length;
            _calls += n;
            if (_calls < 4096 && n < 4096) return;
            _calls = 0;
            VerifierReserve(n);
        }

        // agrandit (x2, autant de fois qu'il faut) si, après « besoin » cases, il resterait moins de la moitié de la marge
        static void VerifierReserve(int besoin)
        {
            try
            {
                Plugin p = _self;
                object lk = p._fEmpty.GetValue(null);
                lock (lk)
                {
                    int len = ((Array)p._fValues.GetValue(null)).Length, size = (int)p._fSize.GetValue(null);
                    _len = len;
                    int voulu = size + besoin + p._luaHeapMargin.Value / 2;
                    if (len >= voulu) return;
                    int newLen = len;
                    while (newLen < voulu) newLen *= 2;
                    p.Resize(newLen, size);
                    Log.LogInfo(string.Format("Réserve Lua agrandie en urgence : {0} -> {1} cases ({2} utilisées, {3} demandées).", len, newLen, size, besoin));
                }
            }
            catch (Exception e)
            {
                _allocOn = false;
                Log.LogError("Réserve Lua : agrandissement immédiat arrêté : " + e);
            }
        }

        // Appelé sous verrou (_emptySlots), comme le fait le jeu pour Allocate/Free.
        void Resize(int newLen, int used)
        {
            Array oldValues = (Array)_fValues.GetValue(null);
            int[] oldRef = (int[])_fRefCount.GetValue(null);
            Array newValues = Array.CreateInstance(oldValues.GetType().GetElementType(), newLen);
            int[] newRef = new int[newLen];
            int n = Math.Min(Math.Min(used, oldValues.Length), newLen);
            Array.Copy(oldValues, newValues, n);
            Array.Copy(oldRef, newRef, n);
            _fValues.SetValue(null, newValues);
            _fRefCount.SetValue(null, newRef);
            _len = newLen;
        }

        // ---------------------------------------------------------------- Références faibles Lua
        void InitWeakPrune()
        {
            try
            {
                Type st = AccessTools.TypeByName("MoonSharp.Interpreter.Script");
                if (st == null) { Logger.LogWarning("Références faibles : type Script introuvable."); return; }
                _fChildClosures = AccessTools.Field(st, "_childClosures");
                _fChildTables = AccessTools.Field(st, "_childTables");
                if (_fChildClosures == null || _fChildTables == null) { Logger.LogWarning("Références faibles : champs introuvables."); return; }
                var h = new Harmony(Guid + ".weak");
                int n = 0;
                foreach (ConstructorInfo c in st.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    h.Patch(c, postfix: new HarmonyMethod(typeof(Plugin).GetMethod("ScriptCtorPostfix", BindingFlags.Static | BindingFlags.Public)));
                    n++;
                }
                Logger.LogInfo("Références faibles : suivi des scripts Lua actif (" + n + " constructeur(s)).");
            }
            catch (Exception e) { Logger.LogError("Références faibles : initialisation impossible : " + e.Message); }
        }

        public static void ScriptCtorPostfix(object __instance)
        {
            lock (_scripts) _scripts.Add(new WeakReference(__instance));
        }

        static readonly Predicate<WeakReference> IsDead = w => w == null || !w.IsAlive;
        static FieldInfo[] _childFields;

        void PruneWeakReferences()
        {
            if (_childFields == null) _childFields = new[] { _fChildClosures, _fChildTables };
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int scripts = 0, before = 0, after = 0;
            lock (_scripts)
            {
                _scripts.RemoveAll(IsDead);
                foreach (WeakReference ws in _scripts)
                {
                    object script = ws.Target;
                    if (script == null) continue;
                    scripts++;
                    foreach (FieldInfo f in _childFields)
                    {
                        var list = f.GetValue(script) as List<WeakReference>;
                        if (list == null) continue;
                        before += list.Count;
                        list.RemoveAll(IsDead);
                        if (list.Capacity > 4096 && list.Capacity > list.Count * 4) list.Capacity = Math.Max(list.Count * 2, 1024);
                        after += list.Count;
                    }
                }
            }
            long ms = sw.ElapsedMilliseconds;
            if (before - after > 0 || ms > 20)
                Logger.LogInfo(string.Format("Références faibles : {0} -> {1} ({2} mortes retirées, {3} scripts) en {4} ms.", before, after, before - after, scripts, ms));
        }

        // ---------------------------------------------------------------- Marge libre du tas
        [System.Runtime.InteropServices.DllImport("mono", EntryPoint = "mono_gc_get_used_size")]
        static extern long mono_gc_get_used_size();
        float _nextMarginCheck = 30f;
        int _marginGrows, _gcMargin = -1, _gcPrune = -1;

        int MarginMb()
        {
            if (_freeMarginMb.Value >= 0) return _freeMarginMb.Value;
            int ram = SystemInfo.systemMemorySize;            // Mo
            if (ram >= 24000) return 1024;
            if (ram >= 12000) return 768;
            if (ram >= 7000) return 256;
            return 0;                                          // moins de 8 Go : on ne touche à rien
        }

        int MaxHeapMb()
        {
            if (_maxHeapMb.Value > 0) return _maxHeapMb.Value;
            return Math.Min(6144, (int)(SystemInfo.systemMemorySize * 0.4f));
        }

        // 0.9.2 (rapport du 18/12, 17:27:30) : « tas 4017 Mo, utilisé 3784 Mo → +790 Mo (808 ms) », juste après une
        // sauvegarde de 1,8 s : l'agrandissement allouait tout d'un coup (blocs de 512 Mo dans la même image), d'où un
        // second gel collé à celui de la sauvegarde. Il est maintenant mesuré juste après le ramasse-miettes (occupation
        // exacte), et suspendu pendant une sauvegarde et les 5 s qui suivent. Les blocs déjà alloués sont gardés jusqu'au
        // dernier (sinon le tas réutiliserait la place libérée au lieu de grandir), puis lâchés ensemble.
        // 0.9.2, suite (rapport du 18/12, démarrage) : « +793 Mo en 7 blocs, 1925 ms, 856 ms au plus par bloc », avec des
        // gels de 973, 569 et 658 ms juste après le niveau prêt : des blocs de 128 Mo coûtaient trop par image. Les blocs
        // font maintenant 32 Mo (plus si la limite de sections du tas l'exige), par lots espacés de 0,25 s : un lot
        // s'arrête dès qu'il a pris 35 ms, ou avant un bloc qui dépasserait ce budget d'après le précédent. Rien ne
        // commence avant 10 s de niveau prêt (ni dans les menus). La fin est la même : on s'arrête quand le tas a grandi de
        // ce qui manquait (ou quand on a alloué 1,5 fois ce qui manquait). Un passage du ramasse-miettes déclenché par un
        // bloc reste possible (Boehm ramasse avant de grandir) : il est compté dans la ligne du journal.
        const int BlocMargeMin = 32 * 1024 * 1024, BlocMargeMax = 128 * 1024 * 1024;
        const int SectionsMargeMax = 64;                         // limite de sections du tas (voir crash du 29/11)
        const long OctetsMargeMax = 4L << 30;                    // 4 Go au plus sur la session
        const float DelaiApresGc = 3f, DelaiApresSauvegarde = 5f, IntervalleLots = 0.25f, DelaiApresNiveau = 10f;
        const double BudgetLotMs = 35.0;
        readonly List<byte[]> _margeTenue = new List<byte[]>();
        long _margeRestante, _margeFaite, _margeHeap, _margeUsed, _margeCibleTas, _margeTotale;
        float _margeProchainBloc, _niveauPretDepuis = -1f;
        double _margeMs, _margeMsMax, _margeLotMax, _margeDernierBloc;
        int _sectionsMarge, _margeBlocs, _margeLots, _margeGc0, _margeSections0;

        // sauvegarde en cours / fin de la dernière (horodatage Stopwatch : GetJsonGameState peut ne pas être sur le fil principal)
        static volatile bool _sauvegardeEnCours;
        static long _finSauvegarde;

        void InitSuiviSauvegarde()
        {
            try
            {
                Type ser = AccessTools.TypeByName("Brix.IO.Serialization.GameObjectSerializer");
                MethodInfo m = ser == null ? null : AccessTools.Method(ser, "GetJsonGameState");
                if (m == null) { Logger.LogWarning("Marge libre : GameObjectSerializer.GetJsonGameState introuvable, sauvegardes non repérées."); return; }
                new Harmony(Guid + ".sauvegarde").Patch(m,
                    prefix: new HarmonyMethod(typeof(Plugin).GetMethod("SauvegardePrefix", BindingFlags.Static | BindingFlags.Public)),
                    finalizer: new HarmonyMethod(typeof(Plugin).GetMethod("SauvegardeFinalizer", BindingFlags.Static | BindingFlags.Public)));
                Logger.LogInfo("Patch OK : GameObjectSerializer.GetJsonGameState (marge libre différée après une sauvegarde)");
            }
            catch (Exception e) { Logger.LogWarning("Marge libre : repérage des sauvegardes : " + e.Message); }
        }

        public static void SauvegardePrefix() { _sauvegardeEnCours = true; }

        public static Exception SauvegardeFinalizer(Exception __exception)
        {
            _finSauvegarde = System.Diagnostics.Stopwatch.GetTimestamp();
            _sauvegardeEnCours = false;
            return __exception;
        }

        static bool PresDUneSauvegarde()
        {
            if (_sauvegardeEnCours) return true;
            long fin = _finSauvegarde;
            if (fin == 0) return false;
            return (System.Diagnostics.Stopwatch.GetTimestamp() - fin) < (long)(DelaiApresSauvegarde * System.Diagnostics.Stopwatch.Frequency);
        }

        // mesure, juste après un passage du ramasse-miettes : décide combien ajouter, sans rien allouer
        void CheckFreeMargin()
        {
            if (_margeRestante > 0) return;                     // agrandissement déjà en cours
            long heap = HeapSize(), used;
            try { used = mono_gc_get_used_size(); } catch { used = GC.GetTotalMemory(false); }
            if (heap <= 0 || used <= 0) return;
            long margin = (long)MarginMb() << 20;
            if (margin <= 0) return;
            long free = heap - used;
            if (free >= margin / 2) return;
            long target = used + margin;
            long max = (long)MaxHeapMb() << 20;
            if (target > max) target = max;
            long toAdd = target - heap;
            if (toAdd < 64L << 20) return;
            if (_marginGrows >= 8 || _sectionsMarge >= SectionsMargeMax || _margeTotale >= OctetsMargeMax) return;
            _margeRestante = toAdd; _margeFaite = 0; _margeHeap = heap; _margeUsed = used; _margeCibleTas = heap + toAdd;
            _margeMs = 0; _margeMsMax = 0; _margeLotMax = 0; _margeDernierBloc = 0; _margeBlocs = 0; _margeLots = 0;
            _margeGc0 = GC.CollectionCount(0); _margeSections0 = _sectionsMarge;
            _margeProchainBloc = Time.realtimeSinceStartup + DelaiApresGc;
        }

        // taille du prochain bloc : 32 Mo, plus si les sections restantes ne suffiraient pas (0 : le tas a atteint la cible)
        int TailleBlocMarge()
        {
            int restantes = SectionsMargeMax - _sectionsMarge;
            if (restantes <= 0) return 0;
            long reste = _margeCibleTas - HeapSize();
            if (reste < 16L * 1024 * 1024) return 0;
            long taille = Math.Max((long)BlocMargeMin, (reste + restantes - 1) / restantes);
            return (int)Math.Min(taille, (long)BlocMargeMax);
        }

        // un lot de blocs au plus par appel (un lot toutes les 0,25 s, 35 ms au plus), jamais près d'une sauvegarde
        void TickMarge()
        {
            float t = Time.realtimeSinceStartup;
            if (t < _margeProchainBloc) return;
            _margeProchainBloc = t + IntervalleLots;
            if (PresDUneSauvegarde()) return;
            // jamais pendant un chargement, ni dans les 10 s qui suivent le niveau prêt (les menus ne comptent pas)
            if (_niveauPretDepuis < 0f || t < _niveauPretDepuis + DelaiApresNiveau) return;
            long freq = System.Diagnostics.Stopwatch.Frequency;
            long debutLot = System.Diagnostics.Stopwatch.GetTimestamp();
            double lot = 0;
            bool fini = false;
            int blocsLot = 0;
            while (true)
            {
                int n = TailleBlocMarge();
                if (n < 16 * 1024 * 1024 || _margeTotale >= OctetsMargeMax) { fini = true; break; }
                // le bloc précédent dit à peu près ce que coûtera celui-ci : on ne dépasse pas le budget du lot
                if (blocsLot > 0 && lot + _margeDernierBloc * n / Math.Max(1.0, (double)BlocMargeMin) > BudgetLotMs) break;
                long tasAvant = HeapSize();
                long ts = System.Diagnostics.Stopwatch.GetTimestamp();
                _margeTenue.Add(new byte[n]);
                double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - ts) * 1000.0 / freq;
                if (HeapSize() > tasAvant) _sectionsMarge++;   // le tas a grandi : une section de plus
                _margeBlocs++;
                blocsLot++;
                _margeFaite += n;
                _margeTotale += n;
                _margeRestante = Math.Max(1L, _margeRestante - n);   // > 0 : remplissage en cours
                _margeMs += ms;
                if (ms > _margeMsMax) _margeMsMax = ms;
                _margeDernierBloc = ms * BlocMargeMin / (double)n;   // ramené à un bloc de 32 Mo
                lot = (System.Diagnostics.Stopwatch.GetTimestamp() - debutLot) * 1000.0 / freq;
                // fin : le tas a grandi de ce qui manquait, ou on a alloué 1,5 fois ce qui manquait (place recyclée)
                if (HeapSize() >= _margeCibleTas || _margeFaite >= (_margeCibleTas - _margeHeap) * 3 / 2) { fini = true; break; }
                if (lot >= BudgetLotMs) break;
            }
            if (blocsLot > 0)
            {
                _margeLots++;
                if (lot > _margeLotMax) _margeLotMax = lot;
            }
            if (!fini) return;
            int blocs = _margeTenue.Count;
            _margeTenue.Clear();
            _margeRestante = 0;
            if (_margeFaite <= 0) return;
            _marginGrows++;
            Logger.LogInfo(string.Format("Marge libre : tas {0} Mo, utilisé {1} Mo → +{2} Mo alloués en {3} bloc(s), {4} lot(s) ({5:0} ms au total, " +
                "{6:0} ms au plus par lot, {7:0} ms au plus par bloc, {8} passage(s) du ramasse-miettes pendant le remplissage, " +
                "{9} section(s) de tas ajoutée(s), {10} sur la session) ; tas maintenant {11} Mo.",
                _margeHeap >> 20, _margeUsed >> 20, _margeFaite >> 20, blocs, _margeLots, _margeMs, _margeLotMax, _margeMsMax,
                GC.CollectionCount(0) - _margeGc0, _sectionsMarge - _margeSections0, _sectionsMarge, HeapSize() >> 20));
        }

        void Update()
        {
            // 0.9.1 : la marge et le nettoyage des références faibles ne travaillent qu'après un passage du ramasse-miettes
            // (compteur de collections changé) : juste après, l'occupation du tas est exacte et les références mortes sont
            // connues ; avant, la marge grandissait d'après des objets morts et le nettoyage parcourait les listes pour rien
            // (si le compteur reste à 0, le Mono du jeu ne le tient pas : on revient au rythme fixe d'avant)
            int gc = GC.CollectionCount(0);
            if (gc == 0) { _gcMargin = -1; _gcPrune = -1; }
            // 0.9.2 : la marge attend 10 s de niveau prêt (signal remis à zéro à chaque changement de scène)
            if (!Brix.Engine.GameSignals.Received(Brix.Engine.GameSignals.LevelReady))
            {
                _niveauPretDepuis = -1f;
                // relecture : retour au menu pendant un remplissage : il est abandonné (le tas déjà agrandi le reste)
                if (_margeRestante > 0)
                {
                    _margeRestante = 0;
                    _margeTenue.Clear();
                    Logger.LogInfo("Marge libre : remplissage abandonné (niveau quitté), " + (_margeFaite >> 20) + " Mo alloués.");
                }
            }
            else if (_niveauPretDepuis < 0f) _niveauPretDepuis = Time.realtimeSinceStartup;
            if (_freeMarginMb.Value != 0 && gc != _gcMargin && Time.realtimeSinceStartup >= _nextMarginCheck)
            {
                _gcMargin = gc;
                _nextMarginCheck = Time.realtimeSinceStartup + 10f;
                try { CheckFreeMargin(); } catch (Exception e) { Logger.LogWarning("Marge libre : " + e); }
            }
            if (_margeRestante > 0)
                try { TickMarge(); }
                catch (Exception e) { _margeRestante = 0; _margeTenue.Clear(); Logger.LogWarning("Marge libre : " + e); }
            if (_fChildClosures != null && gc != _gcPrune && Time.realtimeSinceStartup >= _nextPrune)
            {
                _gcPrune = gc;
                _nextPrune = Time.realtimeSinceStartup + Mathf.Max(5f, _weakPruneSeconds.Value);
                try { PruneWeakReferences(); }
                catch (Exception e) { _fChildClosures = null; Logger.LogError("Références faibles : nettoyage arrêté : " + e); }
            }
            if (!_luaReady || Time.realtimeSinceStartup < _nextCheck) return;
            _nextCheck = Time.realtimeSinceStartup + 1f;
            try
            {
                object lk = _fEmpty.GetValue(null);
                lock (lk)
                {
                    int len = ((Array)_fValues.GetValue(null)).Length;
                    int size = (int)_fSize.GetValue(null);
                    if (len - size < _luaHeapMargin.Value)
                    {
                        int newLen = len * 2;
                        Resize(newLen, size);
                        Logger.LogInfo(string.Format("Réserve Lua agrandie : {0} -> {1} cases ({2} utilisées).", len, newLen, size));
                    }
                }
            }
            catch (Exception e)
            {
                _luaReady = false;
                Logger.LogError("Réserve Lua : surveillance arrêtée : " + e.Message);
            }
        }

        // ---------------------------------------------------------------- GameAnalytics
        static readonly string[] AnalyticsMethods =
        {
            "GA_Queue|AddItem", "GA_Queue|ForceSubmit", "GA_Queue|SubmitQueue",
            "GA_Submit|Submit", "GA_Submit|SubmitQueue", "GA_Submit|SendWWW",
            "ThirdParty.GameAnalytics.GameAnalyticsPusher|PushToServer",
            "ThirdParty.GameAnalytics.GameAnalyticsPusher|PushEvent",
            "ThirdParty.GameAnalytics.GameAnalyticsManager|PushToServer",
            "ThirdParty.GameAnalytics.GameAnalyticsManager|PushPreviousUnpushedStore",
        };

        void DisableAnalytics()
        {
            var h = new Harmony(Guid);
            int ok = 0, skipped = 0;
            foreach (string s in AnalyticsMethods)
            {
                string[] p = s.Split('|');
                Type t = AccessTools.TypeByName(p[0]);
                if (t == null) { skipped++; continue; }
                foreach (MethodInfo m in t.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (m.Name != p[1] || m.IsAbstract || m.ContainsGenericParameters) continue;
                    string prefix = null;
                    if (m.ReturnType == typeof(void)) prefix = "SkipVoid";
                    else if (m.ReturnType == typeof(IEnumerator)) prefix = "SkipEnumerator";
                    else if (m.ReturnType == typeof(bool)) prefix = "SkipBool";
                    if (prefix == null) { skipped++; continue; }
                    try
                    {
                        h.Patch(m, new HarmonyMethod(typeof(Plugin).GetMethod(prefix, BindingFlags.Static | BindingFlags.Public)));
                        ok++;
                    }
                    catch (Exception e) { Logger.LogWarning("GameAnalytics : patch " + s + " échoué : " + e.Message); }
                }
            }
            Logger.LogInfo("GameAnalytics : " + ok + " fonction(s) d'envoi neutralisée(s), " + skipped + " ignorée(s).");
        }

        // ---------------------------------------------------------------- Vidangeur (nettoyages du jeu)
        void InitVidangeur()
        {
            try
            {
                Type v = AccessTools.TypeByName("Brix.Legacy.Vidangeur");
                if (v == null) { Logger.LogWarning("Vidangeur introuvable."); return; }
                var h = new Harmony(Guid + ".vidangeur");
                foreach (MethodInfo m in v.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (m.Name != "LancerLaCollecte") continue;
                    if (m.GetParameters().Length == 0)
                        h.Patch(m, new HarmonyMethod(typeof(Plugin).GetMethod("StartCollectPrefix", BindingFlags.Static | BindingFlags.Public)));
                    else
                        h.Patch(m, new HarmonyMethod(typeof(Plugin).GetMethod("CollectPrefix", BindingFlags.Static | BindingFlags.Public)),
                            new HarmonyMethod(typeof(Plugin).GetMethod("CollectPostfix", BindingFlags.Static | BindingFlags.Public)));
                }
                Logger.LogInfo("Vidangeur : nettoyage de démarrage " + (_skipStartCollect.Value ? "ignoré" : "conservé") + ", nettoyages périodiques chronométrés.");
                // 0.9.1 : chaque chargement de partie (retour au menu puis nouvelle partie) a de nouveau son nettoyage de
                // démarrage sauté : avant, seul le premier chargement de la session en profitait
                try
                {
                    Type gl = AccessTools.TypeByName("Brix.Engine.GameLoader");
                    MethodInfo load = gl == null ? null : AccessTools.Method(gl, "LoadNewGameFromGameParams");
                    if (load == null) Logger.LogWarning("Vidangeur : GameLoader.LoadNewGameFromGameParams introuvable, nettoyage sauté au premier chargement seulement.");
                    else
                    {
                        h.Patch(load, new HarmonyMethod(typeof(Plugin).GetMethod("LoadGamePrefix", BindingFlags.Static | BindingFlags.Public)));
                        Logger.LogInfo("Patch OK : nettoyage de démarrage sauté à chaque chargement de partie");
                    }
                }
                catch (Exception e) { Logger.LogWarning("Vidangeur : chargement de partie : " + e); }
            }
            catch (Exception e) { Logger.LogWarning("Vidangeur : " + e.Message); }
        }

        // Appelé une fois, par le signal LevelReady.
        static bool _startSkipped;
        public static bool StartCollectPrefix()
        {
            // Seulement le premier appel (signal LevelReady) : le bouton « Collecte Mémoire » du jeu passe aussi par ici.
            if (!_skipStartCollect.Value || _startSkipped) return true;
            _startSkipped = true;
            Log.LogInfo("Vidangeur : nettoyage de démarrage ignoré.");
            return false;
        }

        public static void LoadGamePrefix() { _startSkipped = false; }

        public static void CollectPrefix(out long __state) { __state = System.Diagnostics.Stopwatch.GetTimestamp(); }

        public static void CollectPostfix(long __state, object[] __args)
        {
            double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - __state) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            string a = __args == null ? "" : string.Join(", ", Array.ConvertAll(__args, x => Convert.ToString(x)));
            Log.LogInfo(string.Format("Vidangeur : nettoyage (unity, réserves, dotnet, log = {0}) en {1:0} ms (+ déchargement Unity asynchrone).", a, ms));
        }

        // ---------------------------------------------------------------- Miniature de sauvegarde
        void InitThumbnail()
        {
            try
            {
                Type t = AccessTools.TypeByName("Brix.Assets.Asset_Map");
                MethodInfo m = t == null ? null : AccessTools.Method(t, "Disk_WriteThumbnail");
                if (m == null) { Logger.LogWarning("Miniature : Asset_Map.Disk_WriteThumbnail introuvable."); return; }
                new Harmony(Guid + ".thumb").Patch(m, new HarmonyMethod(typeof(Plugin).GetMethod("WriteThumbnailPrefix", BindingFlags.Static | BindingFlags.Public)));
                Logger.LogInfo("Miniature de sauvegarde : réduite à " + _thumbWidth.Value + " px de large.");
            }
            catch (Exception e) { Logger.LogWarning("Miniature : " + e.Message); }
        }

        public static bool WriteThumbnailPrefix(object __instance)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Texture2D dst = null;
            RenderTexture rt = null, prev = null;
            try
            {
                Traverse tr = Traverse.Create(__instance);
                Texture2D src = tr.Field("thumbnail").GetValue<Texture2D>();
                int maxW = _thumbWidth.Value;
                if (src == null || src.width <= maxW) return true;
                int w = maxW, h = Mathf.Max(1, Mathf.RoundToInt(src.height * (maxW / (float)src.width)));
                prev = RenderTexture.active;
                rt = RenderTexture.GetTemporary(w, h, 0);
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                dst = new Texture2D(w, h, TextureFormat.RGB24, false);
                dst.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                dst.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                rt = null;
                string path = tr.Method("GetThumbnailPath").GetValue<string>();
                System.IO.File.WriteAllBytes(path, dst.EncodeToPNG());
                Log.LogInfo(string.Format("Miniature de sauvegarde : {0}x{1} -> {2}x{3} en {4} ms.", src.width, src.height, w, h, sw.ElapsedMilliseconds));
                return false;
            }
            catch (Exception e)
            {
                Log.LogWarning("Miniature : " + e.Message + " (miniature d'origine conservée)");
                return true;
            }
            finally
            {
                // 0.9.1 : en cas d'erreur, la texture de rendu temporaire est aussi rendue et la cible d'origine remise
                if (rt != null)
                {
                    if (RenderTexture.active == rt) RenderTexture.active = prev;
                    RenderTexture.ReleaseTemporary(rt);
                }
                if (dst != null) UnityEngine.Object.Destroy(dst);
            }
        }

        public static bool SkipVoid() { return false; }
        public static bool SkipBool(ref bool __result) { __result = false; return false; }
        public static bool SkipEnumerator(ref IEnumerator __result) { __result = Empty(); return false; }
        static IEnumerator Empty() { yield break; }
    }
}

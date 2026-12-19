# Journal détaillé : Diagnostics

Page générée par `python outils/Generer-Versions.py` à partir de [docs/CHANGELOG.md](../CHANGELOG.md) (toutes les
entrées dont le titre nomme Diagnostics) : ne pas la modifier à la main. Version actuelle : **0.15.0**.
Résumé pour les joueurs : [CHANGELOG de publication](../../mods/Diag/publication/CHANGELOG.md) ; versions et
liens « comparer » : [VERSIONS.md](../../VERSIONS.md#diagnostics).

## Diagnostics 0.15.0 — renommage anglais (anciennement Diag)

Demande de l'utilisateur du 18/12 (« lance le cycle du renommage des mods ») : les mods prennent des noms anglais publics. Rien ne change en jeu ; réglages (GUID BepInEx inchangé) et sauvegardes (clés `Csr…` inchangées) sont gardés.

- **Nom** : paquet `CastleStoryRework_Diagnostics` (ancien `CastleStoryRework_Diag`), DLL `CastleStoryRework.Diagnostics.dll` (`AssemblyName` du csproj) ; dossier, namespace et GUID inchangés. `build.bat` supprime l'ancienne `CastleStoryRework.Diag.dll` de `BepInEx\plugins` après la copie.
- **Ancienne DLL** : l'en-tête du journal (`mods/Commun/Rapport.cs`, tableau `AnciennesDll`) écrit « ATTENTION : ancienne(s) DLL… » si une DLL d'avant le renommage traîne dans `BepInEx\plugins` (BepInEx ne charge que la version la plus haute d'un même GUID, mais l'ancien fichier reste en trop).
- **Publication** : nom affiché, README (titre, bandeau « Renamed » / « Renommé » en tête des deux langues), CHANGELOG de publication, manifest. Tags `diagnostics-v…`.

## IA 0.41.3 / Magique 0.2.1 / Diag 0.14.2 / Météo 0.1.1 — identifiants des plugins sans nom personnel

Demande de l'utilisateur du 19/12 (« Météo devait avoir kiwisavage à la place de Ben, il faut uniformiser ») ; section « Identifiants des plugins sans nom personnel » de `docs/ROADMAP.md`. Le même changement compte dans Logistique 0.1.2 et Perf 0.9.2 (déjà ouvertes dans ce cycle), et dans les nouveaux plugins non publiés (Agriculture, Ennemis, Garderobe, Rival).

- **GUID** : tous les plugins passent au préfixe `fr.kiwisavage.castlestoryrework.<mod>` (Météo l'avait déjà) : `Plugin.Guid`, identifiants Harmony de `LiensChantiers`, `LiensChemin` et `LiensRegions`, messages des `build.bat`, commentaires d'en-tête. Les `[BepInDependency]` des plugins de contenu demandent l'IA 0.41.3 (dépendances Thunderstore `CastleStoryRework_AI-0.41.3`, Pack compris).
- **Reprise des réglages** (`mods/Commun/Rapport.cs`, `ReprendreAncienFichier`, appelée au début de `Rapport.Initialiser`, donc avant tout `Config.Bind`) : si l'ancien fichier `<ancien préfixe><mod>.cfg` existe et pas le nouveau, il est recopié sous le nouveau nom, `Config.Reload()` relit les valeurs et l'ancien fichier est renommé en `.cfg.ancien` (remplace un `.ancien` déjà présent). Journal : `Réglages repris de l'ancien fichier … (gardé sous ….ancien) vers fr.kiwisavage.castlestoryrework.<mod>.cfg.` Le texte entier est copié : les entrées que le plugin ne déclare plus sont gardées par BepInEx. Si les deux fichiers existent, l'ancien est laissé tel quel avec une ligne `Ancien fichier de réglages … ignoré : … existe déjà.`
- **Migration IA → Logistique/Magique** (`Migration.FichierIA`) : lit l'ancien fichier de l'IA, sinon sa copie `.ancien`, sinon le nouveau fichier de l'IA (qui contient l'ancien texte recopié). Le marqueur `[Migration] ReglagesReprisDepuisIA` déjà posé dans l'ancien fichier de Logistique ou de Magique est repris avec lui : pas de seconde migration.
- **Rapport de bug** : `Rapport.EstGuidCsr` reconnaît l'ancien et le nouveau préfixe (réglages modifiés), copie de `BepInEx\config\*.castlestoryrework.*.cfg`. L'ancien préfixe n'existe plus que dans `Rapport.AncienPrefixeGuid`.
- **IA, `Start()`** : la présence de Logistique et Magique est testée sous le nouveau GUID ; l'avertissement dit maintenant « absent ou trop ancien » : une DLL d'avant attend l'ancien identifiant de l'IA, et le Chainloader de BepInEx ne la charge pas (erreur de dépendance manquante dans le journal).
- **Garderobe** : l'ancien nom du fichier de points est construit depuis `Rapport.AncienPrefixeGuid`.
- **Publication** : README des paquets avec les vrais noms `fr.kiwisavage.castlestoryrework.<mod>.cfg` (les descriptions Nexus gardent `*.castlestoryrework.` jusqu'à la prochaine mise en ligne) ; `Construire-Paquets.ps1` ne garde que la première image (le portail) dans la description Nexus de Magique (`$ImagesNexus`, choix de l'utilisateur du 19/12) ; CHANGELOG de publication qui annoncent la reprise automatique.
- À observer en jeu (`docs/tests/protocole-guid.md`) : avec les anciens fichiers de réglages présents, une ligne `Réglages repris de l'ancien fichier …` par plugin au premier lancement, des valeurs modifiées conservées (F1), des fichiers `.ancien` dans `BepInEx\config`, et plus aucune ligne de reprise au second lancement.

## Diag 0.14.1 — touches réglables et mesures plus légères

- Touches dans une section `[Touches]` : panneau F10, recensement F11, comptage par type F8, nettoyage Lua **sans touche par défaut** (c'était F12 seule, trop proche du rapport Ctrl+F12). Les anciennes clés `[Diagnostic] TouchePanneau` / `ToucheRecensement` (seules réglables avant) sont reprises une fois : lues dans les entrées orphelines du `ConfigFile` (`OrphanedEntries`, par réflexion), reportées dans `[Touches]` si elles différaient de F10/F11 et que la nouvelle clé est au défaut, puis retirées du fichier (ligne `Touches : ancien réglage repris`).
- Nouveau réglage `[Diagnostic] DetailConstructionMenus` (false) : la cinquantaine de patchs de mesure des menus (fonctions chaudes, Instantiate) n'est posée que s'il est vrai ; `HotFinalizer` sort tout de suite hors d'un menu.
- Moins d'allocations : `object __0` au lieu de `object[] __args` (signaux, temps Lua), textes du panneau refaits toutes les 0,5 s, `useGUILayout = false`. Doublon `LuaMenuComponent|Load` retiré. Les types imbriqués du chargement qui ne sont pas des énumérateurs sont sautés (avertissement HarmonyX sur `<StartLua>c__AnonStorey10` corrigé).
- Erreurs Lua : le jeu avale les `InterpreterException` de MoonSharp ; `LuaErreurs` les journalise (message, emplacement, pile Lua), de même que celles reçues par `LuaExceptionCatcher`, avec un plafond. Une exception levée par un menu est journalisée par le finaliseur de `MenuTiming`.
- Suivi `[Panneaux]` (300 lignes au plus) : chemin d'ouverture des panneaux Structures / Blocs, du bouton Lua (`lua_structuresPanelButtonPressed`, `lua_bricksPanelButtonPressed`) à `InputModeController.Update` / `StructuresModeButtonPressed` / `BricksModeButtonPressed` / `SetCurrentMode`, `UNetGroupe.CallCmdCreate` / `CmdCreate`, `UISelectable.OnStartClient` (sélection à l'apparition, créateur = joueur local ou non, sélectionnable) et `UIGameSelector.AddToSelection` / `Select` : ligne `Panneaux Structures/Blocs : 11 point(s) de suivi.` C'est lui qui a trouvé le blocage corrigé dans l'IA 0.41.1.
- Après relecture : le suivi `[Panneaux]` regardait `InputModeController.Update` à chaque image et allouait (deux lectures par champ) ; il n'est plus posé que si le nouveau réglage `[Diagnostic] SuiviPanneauxConstruction` est vrai (false par défaut, jeu d'origine : sans objet ; `RelaisProtege` de l'IA a corrigé le blocage), et chaque champ est lu une fois par image. `LuaErreurs` teste son plafond de 60 avant de construire la moindre chaîne. Ligne de journal : `Panneaux Structures/Blocs : suivi désactivé (SuiviPanneauxConstruction).`
- Non modifié : la description de la touche du rapport (`mods/Commun/Rapport.cs`) mentionne encore « Éviter F12 seule (nettoyage Lua du mod Diag) », devenu inutile mais sans danger.
- À observer : F10, F11, F8 fonctionnent ; une touche changée en 0.14.0 est conservée et l'ancienne clé disparaît du .cfg ; F12 seule ne fait rien ; Ctrl+F12 crée le rapport ; lignes `[Menu]` sans détail ; plus d'avertissement HarmonyX sur `AnonStorey`.

## AI 0.40.0 / Perf 0.9.0 / Diag 0.14.0 — suivi : en-tête du journal et rapport de bug

- Code commun `mods/Commun/Rapport.cs`, compilé dans les trois plugins. Au démarrage, chaque plugin écrit une ligne `=== Castle Story Rework - <mod> <version> | jeu v1.8.8 | BepInEx 5.4.x | DLL : … ===` ; avertissement si une DLL `CastleStoryRework.*.dll` est installée en double dans `BepInEx\plugins` (installation à la main + gestionnaire de mods) ou si le jeu n'est pas en v1.8.8.
- Rapport de bug : **Ctrl+F12** (réglage « Rapport de bug / Touche », présent seulement dans le premier mod CSR chargé — l'IA si elle est installée, sinon Diag, sinon Perf ; marqueur dans l'AppDomain) crée `BepInEx\rapports\<date>\` avec `rapport.txt` (versions du jeu, de BepInEx et d'Unity, plugins chargés, DLL CSR, réglages différents des valeurs par défaut, scène, vitesse, système) et des copies de `LogOutput.log`, `LogOutput.log.1`, `CastleStoryRework_freezes.csv`, `output_log.txt` et des `.cfg` CSR, puis ouvre le dossier. Message à l'écran pendant 8 s.
- Diag : le nettoyage de la réserve Lua ne se déclenche plus qu'avec **F12 seule** (Ctrl+F12 = rapport).
- Paquets de publication `mods/<Mod>/publication/` (manifest Thunderstore, README anglais/français, CHANGELOG pour les joueurs, icône 256×256 générée par `outils\Generer-Icones.py`), checklist de sortie `docs/PUBLICATION.md`.
- À tester : Ctrl+F12 en partie (dossier créé et complet, explorateur ouvert), F12 seule toujours active dans Diag, ligne d'en-tête des trois plugins dans `LogOutput.log`.

## Perf 0.7.1 / Diag 0.13.6

- Mesure Perf 0.7.0 : aucun gain (menu principal 8213 ms, dialogues 6530 ms) ; Transform.SetParent toujours ~1,4 s : le coût vient du rangement DANS le menu (ParentToTrs), pas du dossier par défaut. Bug : le contrôle « dossier vérifié » ne gardait qu'un dossier ; deux usines alternaient → 1 800 lignes de journal. Corrigé (un contrôle par dossier).
- Nouvelle piste : BasePanel.Release = 2,8 s par menu (15 366 / 9 627 appels) alors qu'elle ne fait que détruire l'instance précédente → les menus auraient déjà des instances (construits deux fois ?). Diag : Object.Destroy/DestroyImmediate et BasePanel.get_BaseInstance chronométrés.

## Perf 0.7.0 / Diag 0.13.5 — Construction des menus

- Mesure 0.13.4 (menu principal 8,1 s ; dialogues 6,3 s) : BuilderUtility.Instantiate 4,7 s / 3,7 s (dont Object.Instantiate 1,4 s / 0,4 s), Transform.SetParent 1,4 s / 1,3 s (30 732 / 19 254 appels : 2 par élément), RefreshTree 1,7 s / 0,8 s, SetActive 0,9 s / 0,8 s.
- Cause identifiée : Factory.ReparentToDefault, à chaque objet créé, recalcule le chemin complet du dossier par défaut (FullPath) et y range l'objet en conservant sa position monde, juste avant que le menu le range ailleurs.
- Perf : rangement rapide (chemin vérifié une seule fois, SetParent(parent, false) quand le dossier est à l'origine — résultat identique). `[Chargement] RangementRapideDesObjetsCrees`.
- Diag : détail ajouté (ReparentToDefault, InitializeGO, OnGameObjectInstantiated, BasePanel.Request/Release, FullPath).

## Diag 0.13.4 — Où passe le « reste » de la construction des menus

- Mesure 0.13.3 : « LUI/Menus/GameMenu.lua » 7183 ms (Lua 1037 ms / 81 463 appels, Instantiate 607 ms / 15 366, reste C# 5539 ms) ; menu modal de LevelReady 6992 ms (Lua 456 ms, Instantiate 1200 ms / 9627, reste 5336 ms).
- Ajout : temps cumulé, pendant la construction, des opérations candidates (BuilderUtility.*Tree, LuaWidget.Lua_Init/Lua_SetHandle, LayoutRebuilder, SetParent, SetActive, AddComponent, Text, GetComponent…).

## Diag 0.13.3 — Mesure du 3 déc. (19h45) et détail de la construction des menus

- Perf 0.6.1 : tas porté à 3808 Mo au démarrage ; plus de gel « ramasse-miettes » de 9,6 s (GC +0). Mais deux gels de ~7,3 s restent, tous deux dans LuaMenu.LoadMenuTable (7129 ms à GamemodeLoaded, 6866 ms à LevelReady) ; LoadUI : 2 s (ReadMenuTable).
- Diag : pour chaque LoadMenuTable > 500 ms, nom du menu et répartition code Lua / Object.Instantiate / reste.

## Perf 0.6.1 / Diag 0.13.2 — Chargement (mesures du 3 déc.)

- Gel de 9,6 s après « GamemodeLoaded » : tas plein (2024 Mo utilisés sur 2210) → 2 passages complets du ramasse-miettes (avec 1,29 million de références faibles Lua à traiter). Perf : taille initiale du tas automatique selon la RAM (`TasMinimalMo2` : 3584 Mo dès 24 Go, 2560 dès 12 Go, sinon 2048).
- 7,1 s à « LevelReady » : message.lua:208 (_OnServerMessage) → OnReady → LoadAllMenus (Scoreboard 1,1 s côté Lua ; le reste hors Lua, dans la construction C# des menus). 2,2 s au chargement de l'interface : LoadTaskbarMenu → require du menu principal.
- Diag : chronométrage de la construction des menus (LuaMenu.LoadMenuTable/ReadMenuTable/CopyMenuTable/AddPanels/AddMenus/AddHookConnections, LuaMenuComponent.Load/AddToTable).

## Diag 0.13.1 — Mesures du 2 déc. au soir et détail des appels Lua imbriqués

- Rythme de l'IA : 41-50 ticks/s (fixedDeltaTime 0,02 s), 114-288 images/s → une décision toutes les 2 à 7 images : rien à gagner en accélérant le rythme (point 6 abandonné).
- Chargement : 1,5 s dans invasion_ui.lua:350 (LoadTaskbarMenu → GS_Taskbar:LoadMenu, menu principal du jeu) ; 6,1 s dans serverside.lua:57 (LevelReady → messages serveur → clientside OnReady → LoadAllMenus : menus Scoreboard et Modal du mode Invasion) ; un gel de 7,5 s non attribué juste avant.
- Les appels Lua imbriqués de plus de 100 ms sont maintenant détaillés (profondeur, fichier:ligne) pour trouver le menu ou le morceau de menu qui coûte.

## Diag 0.13.0 — Chargement et rythme de l'IA

- Lua lent : la description fichier:ligne ne plantait plus (Script.GetSourceCode inexistant → m_Sources ; première instruction sans source → on regarde les suivantes).
- Pendant un appel Lua de plus de 150 ms : les rappels C# appelés depuis Lua les plus coûteux (temps cumulé, nombre d'appels, méthode C#) — pour trouver ce qui fige le chargement (≈ 7 s dans LevelReady, ≈ 9 s avant).
- [Rythme] toutes les 2 min : images/s, ticks d'IA/s (FixedUpdate, là où les Bricktrons décident), fixedDeltaTime, images par décision.

## 29/11/2026 – Mesures de 13 h 45 (Diag 0.12, IA : diagnostic râteliers)

- Sauvegarde 2,53 s : `GameObjectSerializer.GetJsonGameState` 2,32 s (sérialisation JSON des objets), écriture disque
  négligeable (`Disk_WriteVoxelEngineData` 42 ms).
- Chargement : `LevelReady` 6,1 s dont abonnés C# surveillés négligeables (Revalidate 38 ms, MiniMap 73 ms) ;
  gel de 7,9 s juste avant (LevelSaveReady / GamemodeLoaded). Hypothèse : exécution Lua (interface, mode de jeu).
  Diag 0.12 (`LuaTiming.cs`) chronomètre `Script.Call` / `Closure.Call` (appel le plus externe, finaliseur pour le
  compteur) et indique fichier:ligne de la fonction Lua (point d'entrée du bytecode → SourceRef).
- Râteliers : « un soldat ne trouve pas de râtelier » alors que 4 sur 6 étaient vides. Ajout d'un diagnostic par
  râtelier (accessible, même camp, place pour un kit, accepte l'équipement) dans le journal.
- Partie de 14 h 10 : dans `LevelReady` (6,2 s), un seul appel Lua de 6 050 ms. Le nom n'a pas pu être lu :
  `SourceRef.SourceIdx/FromLine` sont des propriétés dans ce MoonSharp → corrigé.

## 29/11/2026 – Chargement : le « Vidangeur » (Perf 0.6, Diag 0.11, non encore testés)

- Partie de 12 h 45 : signal `LevelReady` = 6,2 s ; gel de 7,1 s juste avant (signal générique non chronométré,
  +650 Mo pendant ce gel) ; marge libre : tas 2,1 → 4,0 Go, OK.
- `tools/sigrefs.py` : liste les méthodes qui utilisent un champ de `GameSignals` et les fonctions qu'elles y branchent.
  Abonnés de LevelReady : notamment `Brix.Legacy.Vidangeur.LancerLaCollecte` (branché par `LateConnectOnce` si
  `collecteOnStart`), `VolumeRegistryComponent.RevalidateAllRegisteredObjects`, `MiniMap.Init`,
  `CameraScript.GenerateSkybox`, `LuaLoader.ConnectLoadToSignal`…
- Vidangeur (IL) : `LancerLaCollecte(unity, réserves, dotnet, log)` → `Resources.UnloadUnusedAssets`,
  `CollectionPool/ObjectPool/ObjectPool2.ClearAll*`, `GC.Collect` (avec `AddMemoryPressure` 2 Go). Périodique dans
  `Update` : entre 300 et 900 s, plus tôt si la caméra est immobile.
- Perf 0.6 : le premier `LancerLaCollecte()` (celui de LevelReady) est ignoré (`Chargement.SauterNettoyageDeDemarrage`) ;
  les suivants (périodiques, bouton « Collecte Mémoire ») sont conservés et chronométrés dans le journal.
- Diag 0.11 surveille les autres abonnés de LevelReady listés ci-dessus.

## 29/11/2026 – Mesures (Diag 0.10)

- Partie de 12 h 19 : patch Réparation appliqué ; « dernier accès » ne se déclenche plus à tort (0 sur ~100-200
  vérifiés/min) ; sauvegarde de 12 h 12 : `OnSave` 1,73 s (2,3-2,8 s avant la miniature réduite).
- Chargement : `StartStep` 7,2 s et un gel de 8,9 s, dont seulement ~0,5 s de chargement Lua. `StartStep` invoque
  les signaux LoadUI, LoadGamemode, LevelFirstReady, LevelSaveReady, GamemodeLoaded, LevelReady (×2),
  SoundEngineReady. Diag 0.10 chronomètre chaque `GameSignals.Invoke` (> 100 ms → journal, avec le nom du signal).

## 29/11/2026 – Bilan de la partie de test (12 h) et correctifs (IA 0.14.1, Diag 0.9)

- Mesures : miniature 185 Ko (au lieu de 9 Mo) mais `BaseMapSaverMenu.OnSave` toujours ~2,3 s → Diag 0.9 chronomètre
  chaque `Asset_Map.Disk_Write*`, `GameObjectSerializer.GetJsonGameState`, `StatsTracker.SaveStats`.
  Chargement : `LoadGameObjects` 1,3 s ; gel de 7,0 s sans fonction surveillée juste avant `LevelReady` ;
  `GameLoader.StartStep` 7,4 s (charge `gameplayTest.lua` + signaux LevelLoaded/LevelReady). Diag 0.9 surveille
  `LuaLoader.Load_Impl/LoadPure/LoadPureBytecode`, `Asset_Gamemode.Disk_LoadGamemode`, `Asset_Mod.Disk_LoadMod`,
  `Script.LoadString/DoString`, `LuaMenuComponent.Load`.
- Mémoire : partie de 11 h 45-11 h 58 stable (2,15 → 2,19 Go en 13 min) : plus de fuite notable depuis le nettoyage
  des références faibles. Recensement F8 : String 75 Mo, Instruction (bytecode Lua) 69+20 Mo, SpawnOrder[] ×19 65 Mo,
  Color32[] 59 Mo, CallStackItem[] 46 Mo.
- Réparation : échec du patch (« SetVolume attend IVoxelVolume ») → classe `DamagedVolume : IVoxelVolume`
  (bornes immenses, `Contains` vrai, cases = briques abîmées relues à chaque parcours).
- Ordre : 150 blocs « dernier accès » sur 178 vérifiés (84 %) : les cases d'accès qui sont elles-mêmes des plans
  ne comptent plus comme bouchées.
- Priorités : le raccourci visait la tâche Inactif (toujours « sélectionnée ») → ignorée.
- Livraison : refus « inaccessible » uniquement (153) : le diagnostic « mains pleines » était faux ; c'est
  l'accessibilité qui bloque. Le délai de 8 s reste utile (jusqu'à 10 rangements retenus par minute).

## 29/11/2026 – Sauvegarde et mesure du chargement (Perf 0.4, Diag 0.8, non encore testés)

- Sauvegarde : la miniature `thumbnail.png` faisait 9 Mo (`Asset_Map.Disk_WriteThumbnail` encode la capture plein
  écran telle quelle). Perf la réduit à `Sauvegarde.LargeurMiniature` (640 px) par le GPU (`Graphics.Blit` +
  `ReadPixels`) avant l'encodage, et journalise le temps. En cas d'erreur, la miniature d'origine est gardée.
- Chargement : les gels restants (7,7 s + 6,5 s) se produisent avec 0-1 passage du GC, c'est donc du calcul.
  Diag chronomètre maintenant chaque étape de `Brix.Engine.GameLoader` (MoveNext des coroutines) et recopie les
  jalons du profileur du jeu (`Brix.Utils.LoadingProfiler.AddEntry` : TerrainLoaded, LevelLoaded, LevelReady…).
- Outils : `tools/strref.py` (méthodes qui utilisent une chaîne), `tools/fields.py` (champs d'un type).

## 28/11/2026 – Plugin IA 0.3, nouveau plugin Perf 0.1, Diag 0.6 (non encore testés en jeu)

IA (`mods/AI`) :
- **Réaction immédiate** : `TestPathfinding.Rebuild` (appelé à chaque bloc posé/détruit, terrain creusé, arbre/rocher
  récolté, échelle/échafaudage) signale un changement ; l'attente fixe `Node.WaitForTicks(45)` de
  `KnowledgeUpdater.CreateTree` est remplacée (transpiler Harmony) par une attente qui se termine dès qu'un
  changement arrive (minimum 0,2 s entre deux recalculs, maximum 1,5 s comme avant). Les déplacements des
  Bricktrons ne déclenchent rien.
- **Chemins** : `SearchPathRequest.InitSearch` plafonnait l'amélioration d'un chemin à 100 étapes (codé en dur) → 400.
- **Transport** : F9 relève la capacité de port réelle (`Recepteur.BaseCapacity`, en « encombrement ») avant toute modification.
Perf (`mods/Perf`) :
- **Réserve Lua** (`MoonSharp.HeapAllocatedDynValue`) : tableaux fixes de 10 485 760 cases (~200 Mo, parcourus à chaque GC)
  remplacés par 1 048 576 cases (~20 Mo) qui doublent automatiquement s'il reste moins de 262 144 cases libres.
  La constante `HEAP_SIZE` n'est utilisée que dans l'initialisation (vérifié dans l'IL).
- **GameAnalytics** : envois neutralisés (ancien SDK `GA_Queue`/`GA_Submit` et système maison `ThirdParty.GameAnalytics`).
Diag (`mods/Diag`) :
- **F8** : comptage des objets en mémoire par type (parcours complet, pile explicite, max 25 s / 6 M objets).

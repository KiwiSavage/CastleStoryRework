# Castle Story – Analyse performances (passe 1, 28/11/2026)

Méthode : lecture des métadonnées .NET (classes, méthodes, taille du code IL) sans décompilation complète,
plus lecture des réglages et scripts Lua. Outil : `notes/tools/dotnet_map.py`, cartes dans `notes/map/*.tsv`.

## Taille du code
| Fichier | Classes | Méthodes |
|---|---|---|
| Assembly-CSharp-firstpass.dll | 5 193 | 42 956 |
| Brix.Core.dll | 1 208 | 8 598 |
| brix-common.dll | 11 | 48 |

Gros blocs de firstpass : RakNet (réseau), Brix.Game.AI (IA des Bricktrons), UI, Steamworks, Brix.Lua (pont Lua).
Le moteur voxel est dans Brix.Core : `Brix.Engine.FlatWorld` (+ `Layers`, `SoftAlgos`) et `Brix.Pathfinding`.

## PRIORITÉ : lenteur de réflexion des Bricktrons (signalé par KiwiSavage)
Le ressenti principal n'est pas l'affichage mais l'IA : les Bricktrons mettent longtemps à choisir et lancer une action.

Chaîne de décision identifiée (Brix.Game.AI, firstpass) :
1. **Choix de la tâche** : `GoalSelector._SelectBestGoal`, `Project.PriorityInput`, `ProjectPriority.WeightsFor`,
   `BuildGoalFinder` / `VoxelGoalsStorage.GetNewGoals`, `*Goal.IsMatchFor` (Build, Dig, Landscape, NatureHarvest, CleanUp…).
2. **Recherche de chemin vers la tâche** : `SearchPathRequest` (InitDirectSearch, InitMaximizeSearch, LoopImprovePath)
   → `Brix.Pathfinding.PathAlgorithms` (A*, Double A*, versions LOD).
3. **Connaissance du monde** : `KnowledgeSpace.Knowledge`, `KnowledgeDisjointRegionsFinder` (zones accessibles ou non).
4. Déplacement : `Locomotion4` (la plus grosse classe d'IA).

**Budgets de recherche exposés en Lua** (`Info/Lua/gameplayTest.lua`) :
| Règle | Original | Test n°1 (×4) |
|---|---|---|
| defaultSearchPathBudget | 100 | 400 |
| freeAgentSearchPathBudget (Bricktron sans tâche) | 100 | 400 |
| buildProjectSearchPathBudget | 40 | 160 |
| knowledgeUpdaterSearchPathBudget | 100 | 400 |
| knowledgeExcluderSearchPathBudget | 40 | 160 |
| corruptronSearchPathBudget (ennemis) | 20 | 20 (inchangé) |

Unité confirmée par le code : nombre d'étapes A* par tick d'IA (voir ci-dessous).
Autres constantes repérées dans le code : `AutoRefreshFrameBudget`, `FullGroupsPerFrame`, `MaxWorkPerFrame`,
`stepsPerFrame`, `DelayOnFail`, `BlockedTimeout` → candidates pour la suite.

À observer pendant le test : délai entre l'ordre et le début de l'action, Bricktrons « idle » alors qu'il y a du travail,
et FPS (un budget plus grand = plus de calcul par image).
### Résultats de la lecture du code (ILSpy, 28/11)
- **Unité du budget confirmée** : `SearchPathRequest.Work(SearchPerUpdate)` fait *N* étapes d'A* par tick, puis attend
  le tick suivant (`Node.WaitForTicks(1)`). Budget 100 = 100 nœuds explorés par tick.
- **L'IA tourne à 30 ticks par seconde** (`Order.Wait` : `time * 30`). Avec le budget d'origine (100), un chemin de
  3 000 nœuds prend donc 1 seconde avant que le Bricktron ne bouge. Avec ×4 : 0,25 s.
- **Amélioration du chemin plafonnée en dur** : `ImproveMaxSearch = Mathf.Min(100, MaxSearched)` (SearchPathRequest.InitSearch)
  → la passe d'affinage ne peut pas dépasser 100 nœuds, quel que soit le budget. Candidat pour un patch.
- **Carte des zones accessibles recalculée toutes les 200 ticks (~6,7 s)** : `KnowledgeUpdater.CreateTree` →
  `WaitForTicks(200)`, puis le recalcul lui-même avance de `KnowledgeUpdaterSearchPathBudget` étapes par tick.
  Conséquence probable : après une construction/un creusage, les Bricktrons « ne savent pas » qu'une zone est devenue
  accessible pendant plusieurs secondes → ils restent inactifs ou choisissent une autre tâche. **Piste n°1 pour un patch.**
- `KnowledgeConnectedAccessFinder` : budget `KnowledgeExcluderSearchPathBudget` par tick (défaut codé : 20).
- Cycle de travail (`BaseLabor`) : 1 tick d'attente entre fin de tâche et tâche suivante (négligeable).
- Restent à lire : `GoalSelector` (choix de la tâche), `ProjectPriority`, `VoxelGoalsStorage`, `Rules`
  (absents des exports : ILSpy plante sur l'export complet de firstpass, à exporter classe par classe).

Retour arrière : copier `notes/backup/gameplayTest.lua.orig` sur `work/Castle Story/Info/Lua/gameplayTest.lua`.

## RÉSULTATS plugin Diagnostic (session du 28/11, ~15 min de jeu)
- 66 freezes au total, dont **62 pendant le chargement de la carte** et 4 en jeu.
- **Presque tous coïncident avec un passage du ramasse-miettes (GC)** ; aucune fonction surveillée n'est en cause.
- Mémoire gérée : 186 Mo au menu → 1,9 Go en fin de chargement → 2,3 Go après 15 min (+~7 Mo/min).
- Chargement : GC de ~400 ms toutes les ~0,5 s, puis deux blocages de 11,8 s et 14,3 s (11 et 14 GC d'affilée).
- En jeu : GC de 0,7 à 0,85 s toutes les quelques minutes (la durée grandit avec la mémoire).
- 1 freeze de 2,8 s = sauvegarde manuelle (`BaseMapSaverMenu.OnSave`).
- `Display.CreateLocalizedMesh` : quelques appels > 20 ms (non bloquant).
- Hypothèse sauvegarde auto : écartée (aucune dans le code).
**Conclusion : la cause n°1 des freezes est le GC Boehm de Unity 5.6 avec un tas de ~2 Go.**
Pistes : (1) tas initial plus grand pour éviter les GC au chargement (test `Lancer_test_GC.bat`),
(2) trouver ce qui occupe 1,7 Go après chargement et les allocations continues en jeu,
(3) accélérer la sauvegarde.

### Suite de l'enquête mémoire (plugin 0.2 → 0.5)
- Pathfinding : ~200 000 nœuds (`TestPathfinding.TerrainNodes`), quelques dizaines de Mo → pas le coupable.
- Mémoire réellement vivante après GC forcé : **1 896 Mo** ; durée d'un GC complet : **~580 ms** (= freezes en jeu).
- Courbe : 270 Mo → 1,2 Go entre 18 et 40 s de chargement (terrain), puis 1,2 → 1,9 Go (pathfinding, zones…).
- En jeu, la mémoire monte d'environ 7 Mo/min puis redescend à chaque GC (2 180 → 1 998 Mo) :
  ce sont des **déchets** (allocations temporaires), **pas une fuite**.
- Réserve Lua `MoonSharp.HeapAllocatedDynValue` : tableau FIXE de 10 485 760 `DynValue` (struct 16 o ≈ 160 Mo)
  parcouru en entier à chaque GC, alors que seules **177 325 cases** ont servi (111 000 vivantes). 0 case « morte ».
  → Pas de fuite Lua, mais 160 Mo inutiles à parcourir. Piste : réduire la taille du tableau (constante HEAP_SIZE).
  `FreeCircularReferences` est boguée (libérerait des valeurs vivantes) : ne jamais l'appeler.
- Le recensement (racines statiques + composants) n'explique que ~300 Mo sur 1,9 Go → il faut un comptage par type.

## (hypothèses initiales) freezes de quelques secondes, fréquents (signalé par KiwiSavage)
Hypothèses à vérifier, dans l'ordre :
1. **Sauvegarde auto** : les sauvegardes sont en JSON (Newtonsoft.Json, fichiers volumineux comme
   TerrainDamage/PlacedBlocks/gameobjects) → sérialisation sur le thread principal. Signe : freeze à intervalle régulier.
2. **Ramasse-miettes Mono** (Unity 5.6, non générationnel) : pause « stop-the-world » qui grandit avec la mémoire
   utilisée. Signe : freezes de plus en plus longs au fil de la partie.
3. **Recalcul des zones accessibles** (`KnowledgeDisjointRegionsFinder`) après une construction ou un creusage.
   Signe : freeze juste après avoir posé ou détruit des blocs.
4. **Remaillage du terrain** (`LayerVoxelEngine.ApplyChanges`) après de grosses modifications de terrain.
Infos utiles à noter pendant le jeu : le moment du freeze (régulier ? après une action ?), sa durée, et si ça empire avec le temps.

## Pistes graphiques, de la plus simple à la plus lourde

### A. Réglages existants (aucun code à toucher)
- **`terrainAcceleration`** (menu Options > Graphismes > Terrain) : 0 = auto-détection, 1 = jamais, 2 = toujours.
  Actuellement 0. → **Test à faire : forcer 2 et comparer les FPS.**
- `terrainThreading` = 1, `overrideTerrainAlgos`, `overrideTerrainLateAlgos`, `overrideTerrainLodMax` : réglages cachés
  (absents des menus). Le moteur a déjà un pool de threads pour le terrain (`FlatWorldThreadPool`, `DefaultThreadCount`).
  Leur effet exact reste à confirmer en décompilant.
- **SSAO (Amplify Occlusion)** : la méthode `CommandBuffer_FillComputeOcclusion` est l'une des plus grosses du jeu.
  En 3440×1440, c'est probablement un des coûts GPU principaux → test SSAO off.
- `LodManagerSettings.json` : distances de LOD par qualité (Low/Medium/High/Extreme). Low, Medium et High sont
  presque identiques (seule la végétation lointaine et les minerais changent) → on peut créer un vrai preset « Low ».

### B. Points chauds probables (à confirmer au profileur)
- **Remaillage du terrain** : `LayerVoxelEngine.ApplyChanges`, `Display.CreateLocalizedMesh`, `MeshCombineUtility.Combine`.
- **Itérateurs `yield`** : `GetVisibleVoxels`, `GetSurfaceVoxels`, `GetNonEmptyVoxels` → allocations mémoire à
  chaque appel ; le vieux ramasse-miettes de Mono (Unity 5.6) provoque des saccades.
- **Nature** : `MegaVoxel.UpdateNatureLists`.
- **Pathfinding** : `PathAlgorithms` (A*, Double A*, versions « Lod ») et `PathLodNode.GetNodesLinkedTogether`
  → coût qui grimpe avec le nombre de Bricktrons.
- **248 scripts avec `Update()`** appelés à chaque image. Plusieurs sont des démos/tests laissés dans le jeu
  (`Rewired.Demos.*`, `TestToolTip`, `TestLoadingScreen`, `TestOrderQueue`) : à vérifier s'ils sont actifs.

### C. Outillage nécessaire pour aller plus loin
1. **ILSpy** (Windows, gratuit) : décompiler Brix.Core.dll / firstpass en lecture, pour comprendre les méthodes ci-dessus.
2. **BepInEx 5** (compatible Unity 5.6 Mono) + **Harmony** : patcher des méthodes sans modifier les DLL originales.
   Installé uniquement dans `work\`.
3. Un mod de mesure (compteur FPS, temps par image, temps passé dans le terrain / pathfinding / Lua).

## Protocole de mesure (référence)
Même sauvegarde, même position de caméra, 60 s : FPS moyen, 1 % low, nombre de Bricktrons.
Configs : actuelle / terrainAcceleration=2 / SSAO off / combinaison.

## Erreurs dans output_log.txt
- 1 × NullReferenceException, 1 × « Steamworks is not initialized » (lancement hors Steam, sans gravité).

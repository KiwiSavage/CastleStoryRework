# Journal détaillé : Performance

Page générée par `python outils/Generer-Versions.py` à partir de [docs/CHANGELOG.md](../CHANGELOG.md) (toutes les
entrées dont le titre nomme Performance) : ne pas la modifier à la main. Version actuelle : **0.11.0**.
Résumé pour les joueurs : [CHANGELOG de publication](../../mods/Perf/publication/CHANGELOG.md) ; versions et
liens « comparer » : [VERSIONS.md](../../VERSIONS.md#performance).

## Performance 0.11.0 — déplacements fluides chez l'invité

Retour de l'utilisateur du 21/12/2026 : « il manque de fluidité de jeu en multijoueur, le jeu saccade beaucoup chez
l'invité ».

- Cause lue dans le code du jeu d'origine (non mesurée en jeu) : `UNetTransform` envoie au plus 6 positions par seconde,
  et l'invité rejoint chacune par `Lerp(position, cible, 9 × deltaTime)` : départ rapide puis freinage, à chaque envoi.
- Nouveau `FluiditeInvite.cs` : préfixe de `UNetTransform.BrixUpdate` (qui ne tourne que chez l'invité). Le taux est
  recalculé à chaque image pour une vitesse constante, sur 1,3 fois l'intervalle moyen entre deux positions reçues. Les
  objets physiques (`UpdateOnlyOnSleep`) gardent le taux du jeu. (Première version : remplacée, voir plus bas.)
- Simulation du calcul (hors du jeu, marche à vitesse 1, 5 envois/s, 60 images/s) : vitesse affichée de 0,33 à 2,10 avec
  le jeu, de 1,00 à 1,02 avec la correction ; retard sur l'hôte de 0,19 à 0,24 s.
- Aucun message réseau, rien ne change chez l'hôte : à installer chez l'invité, même si l'hôte ne l'a pas.
- Réglage `Multijoueur / DeplacementsFluidesInvite` (activé par défaut).
- **Non testé en jeu.** Ne corrige pas d'éventuels gels d'image chez l'invité (aucun journal de l'invité à ce jour).
- Retour de l'utilisateur du 21/12/2026 : « l'invité voit un bricktron passer à travers le sol ». Cause probable (lue dans
  le code, non mesurée) : la première version gardait la ligne droite du jeu vers la dernière position reçue, en
  ralentissant seulement. Arrivée en retard, l'unité n'avait pas encore atteint la position précédente quand la suivante
  arrivait, et coupait en diagonale vers elle, à travers l'arête du bloc quand elle montait ou descendait une marche (le
  jeu d'origine coupe aussi, mais moins, car il rattrape vite). `FluiditeInvite` fait maintenant le déplacement lui-même
  et saute la méthode d'origine : l'unité suit à vitesse constante le chemin des positions reçues (8 points au plus),
  et un pas avec plus de 0,2 m de dénivelé se fait en deux temps (montée : s'élever puis avancer ; descente : avancer
  puis descendre ; un déplacement presque vertical, échelle ou chute, reste droit). La téléportation au-delà de 10 m,
  les objets physiques (`UpdateOnlyOnSleep`) et les objets que le jeu ne déplace pas (`_updateToggle` faux) restent à
  la méthode d'origine. À observer chez l'invité : une unité qui monte, descend ou passe une échelle ne traverse plus
  le sol ; pour comparer, `DeplacementsFluidesInvite = false` remet le déplacement du jeu.
- Relecture : comparaisons sans allocation (Unity 5.6 n'a pas `Vector3.Equals(Vector3)`) ; un objet non vu depuis
  0,5 s (rendu à la réserve du jeu puis resservi avec le même identifiant) repart de sa position, sans aller-retour
  vers celle de l'ancienne unité ; le pas en deux temps est réservé aux vraies marches (dénivelé ≤ 1,1 m, avance
  ≤ 1,5 m) : une chute ou une projection reste en ligne droite ; taux du jeu relu à chaque image.
- Retour de l'utilisateur du 21/12/2026 : « on suppose que le bricktron devait mourir mais son icone est resté au sol et
  à traverser ». Cause probable (lue dans l'IL, non mesurée) : `Locomotion4.RpcDie` s'exécute chez chaque joueur et
  `Corpse.Spawn` crée le cadavre à la position **affichée** de l'unité (copie du transform et de ses os), puis rend ses
  pièces physiques (`ApplyRigidbodyForces`). Chez l'invité, cette position a du retard sur l'hôte (jeu d'origine comme
  ce mod) et peut tomber dans l'arête d'un bloc : des pièces nées dans le sol le traversent, et le cadavre reste
  3 s (`debrisDelay`) avant de disparaître. Nouveau préfixe de `Locomotion4.RpcDie`, chez l'invité seulement (même
  réglage `DeplacementsFluidesInvite`) : l'unité est replacée à `NetworkLastServerPosition` / `Rotation` avant la
  création du cadavre ; rien si `IsCorpse`, si aucune position n'est reçue, ou si l'unité n'a pas de `UNetTransform`
  (une ligne d'information dans le journal, une fois). À observer chez l'invité : `Patch OK : Locomotion4.RpcDie…`,
  et un Bricktron tué qui s'effondre sur le sol au lieu de passer au travers.
- À observer chez l'invité : `Patch OK : UNetTransform.BrixUpdate…` dans le journal, et des Bricktrons qui marchent
  d'un pas régulier ; comparer avec le réglage désactivé.

### Poses en double pendant un lag

Retour de l'utilisateur du 21/12/2026 : « l'invité a beaucoup de lags qui peuvent influencer la pose des blocs. Pose 2
blocs au lieu d'un pendant un lag par exemple ».

- Cause probable, lue dans le code du jeu d'origine (non mesurée en jeu) : l'invité pose un plan par la commande réseau
  `UNetBlueprint.CmdSpawnPlacedBlueprint`. Pendant un lag, rien n'apparaît chez lui et il clique de nouveau ; l'hôte
  reçoit alors plusieurs commandes identiques dans la même image, et ne refuse un plan que si sa place est « obstruée »
  (`ValidatorComponent.Validate`), ce qu'un plan créé dans la même image ne garantit pas : deux plans au même endroit.
- Nouveau `DoublonsPose.cs`, chez l'hôte : préfixe de `CmdSpawnPlacedBlueprint` qui refuse la commande quand un plan du
  même modèle, posé par cette commande il y a moins de 3 s à la même position demandée, est toujours là (actif, pas
  déplacé : un plan annulé ou rendu à la réserve ne bloque rien). Le plan créé est relevé par un postfixe de
  `_PrepareSpawnBlueprint`. Une ligne « Pose en double refusée : … » dans le journal à chaque refus (20 premières, puis
  une sur 50).
- Réglage `Multijoueur / RefusPosesEnDoubleSecondes` (3 ; 0 = désactivé). Seul l'hôte a besoin de cette version.
- Relecture : l'orientation du plan est comparée aussi (deux plans tournés différemment au même endroit restent
  permis), les entrées expirées sont retirées en tête de liste, et les appels Unity ne se font qu'en cas de
  ressemblance. Les poses de l'hôte lui-même passent par le même filtre.
- Non corrigé : un gel d'image de l'invité pendant un clic peut décaler d'une case la fin du clic par rapport à son
  début, et le jeu pose alors une ligne de deux blocs (glisser volontaire et accidentel ne se distinguent pas).
- **Non testé en jeu.** À observer chez l'hôte : `Patch OK : UNetBlueprint.CmdSpawnPlacedBlueprint…` et, quand
  l'invité lagge, des lignes « Pose en double refusée » sans plan en double à l'écran.

## Complete Pack 0.3.5 — Smarter Bricktrons 0.43.2, Wardrobe 0.1.3, Arcane 0.3.4, Logistics 0.2.3, Performance 0.11.0, Weather 0.2.1

- Dépendances `KiwiSavage-CastleStoryRework_SmarterBricktrons-0.43.2`, `KiwiSavage-CastleStoryRework_Wardrobe-0.1.3`, `KiwiSavage-CastleStoryRework_Arcane-0.3.4`,
  `KiwiSavage-CastleStoryRework_Logistics-0.2.3`, `KiwiSavage-CastleStoryRework_Performance-0.11.0` et `KiwiSavage-CastleStoryRework_Weather-0.2.1`, tableau du README, liens de la source du ConfigManager au tag
  `pack-v0.3.5`.

## Performance 0.10.0 — renommage anglais (anciennement Perf)

Demande de l'utilisateur du 18/12 (« lance le cycle du renommage des mods ») : les mods prennent des noms anglais publics. Rien ne change en jeu ; réglages (GUID BepInEx inchangé) et sauvegardes (clés `Csr…` inchangées) sont gardés.

- **Nom** : paquet `CastleStoryRework_Performance` (ancien `CastleStoryRework_Perf`), DLL `CastleStoryRework.Performance.dll` (`AssemblyName` du csproj) ; dossier, namespace et GUID inchangés. `build.bat` supprime l'ancienne `CastleStoryRework.Perf.dll` de `BepInEx\plugins` après la copie.
- **Ancienne DLL** : l'en-tête du journal (`mods/Commun/Rapport.cs`, tableau `AnciennesDll`) écrit « ATTENTION : ancienne(s) DLL… » si une DLL d'avant le renommage traîne dans `BepInEx\plugins` (BepInEx ne charge que la version la plus haute d'un même GUID, mais l'ancien fichier reste en trop).
- **Publication** : nom affiché, README (titre, bandeau « Renamed » / « Renommé » en tête des deux langues), CHANGELOG de publication, manifest. Tags `performance-v…`.

## Perf 0.9.3 — lien vers le Complete Pack dans la description

Demande de l'utilisateur du 19/12 (« ajoute le lien vers le pack dans les descriptions des mods »). Aucun changement de code ni en jeu : la version monte parce que le README de publication change (règle du cycle).

- **README de publication** : une puce « Want every mod at once? » / « Tous les mods d'un coup ? » en tête de l'installation renvoie au Complete Pack (page Thunderstore ; `Construire-Paquets.ps1` la remplace par la page Nexus mods/11 dans la description Nexus, grâce à `CompletePack = 11` ajouté à `$PagesNexus`).

## Perf 0.9.2 — textes selon la langue du jeu (code commun), marge libre agrandie loin des sauvegardes

- **Textes selon la langue du jeu** (`mods/Commun/Langue.cs`, compilé dans les six plugins ; entrée ROADMAP « Textes anglais et français »). Cause trouvée : les bandeaux de Météo et de la brouette testaient `LocalizationManager.CurrentLanguage.StartsWith("Fr")`, mais le jeu nomme ses langues par un GUID (français : `a6fd2d3f-…`, code `fr-CA` ; anglais : code `en-CA`) : un joueur en français voyait donc les textes anglais. `Langue` lit le **code** de langue (`mLanguageCode`, par réflexion, sans forcer l'initialisation d'I2), relu au plus toutes les 500 ms ; anglais tant que la langue n'est pas chargée. `Langue.T(fr, en)` choisit le texte **au dessin** : aucun texte traduit n'est gardé, et rien de traduit ne passe sur le réseau (codes seulement). Les journaux BepInEx restent en français.
- Perf n'affiche aucun texte au joueur (journal seulement) : seule la partie commune change. Rien de nouveau à observer en jeu pour Perf de ce côté (voir la marge libre ci-dessous).
- **Freeze de 0,8 s juste après une sauvegarde** (rapport du 18/12 17:40 : « Marge libre : … +790 Mo (808 ms) » une image après la miniature de sauvegarde, freeze de 1 044 ms avec un passage du ramasse-miettes dans `CastleStoryRework_freezes.csv`, juste après la sauvegarde de 1,8 s). Cause : `CheckFreeMargin` agrandissait le tas d'un seul bloc de toute la marge manquante, dans l'image où la mémoire libre était relevée, c'est-à-dire juste après le ramasse-miettes déclenché par la sauvegarde ; l'allocation de 790 Mo coûtait elle-même un nouveau passage du ramasse-miettes. Maintenant `CheckFreeMargin` ne fait que mesurer et noter la marge à ajouter ; `TickMarge` (appelé par `Update`) l'ajoute par blocs de 128 Mo, un par seconde, au plus tôt 3 s après le ramasse-miettes, et jamais pendant une sauvegarde ni dans les 5 s qui suivent (`GameObjectSerializer.GetJsonGameState` suivi par un préfixe et un finalizer). Mêmes réglages qu'avant (MargeLibreMo, limite de 8 agrandissements), description complétée ; au plus 32 blocs en tout.
  - À observer : « Patch OK : GameObjectSerializer.GetJsonGameState (marge libre différée après une sauvegarde) » au démarrage ; les lignes « Marge libre : tas X Mo, utilisé Y Mo → +Z Mo en N bloc(s) (T ms au total, M ms au plus par bloc) » n'arrivent jamais dans les 5 s qui suivent une sauvegarde ; dans CastleStoryRework_freezes.csv, plus de freeze d'environ 0,8 s collé à la sauvegarde : le passage du ramasse-miettes dû à la marge est éloigné de la sauvegarde (5 s au moins), pas supprimé ; chaque bloc de 128 Mo peut encore coûter un court arrêt.

- **Remplissage de la marge étalé** (rapport du 18/12, démarrage : blocs de 128 Mo à 100–300 ms chacun dans les premières secondes de la partie). `TickMarge` ajoute maintenant des blocs de 32 Mo (plus gros seulement si les sections de tas restantes ne suffiraient pas : 64 sections au plus, 4 Go au plus sur la session) par **lots** toutes les 0,25 s ; un lot s'arrête à 35 ms, ou avant un bloc dont le coût du précédent annonce un dépassement. Rien avant 10 s après `LevelReady` (suivi dans `Update`), toujours rien près d'une sauvegarde. Même résultat final : le remplissage s'arrête quand le tas atteint la taille visée (tas utilisé + marge) ou après 1,5 fois le manque alloué. mono.dll n'exporte pas `GC_expand_hp` (vérifié dans la table d'export) : on ne peut pas agrandir le tas sans allouer.
  - Limite : un bloc peut encore déclencher un passage du ramasse-miettes (Boehm ramasse avant d'agrandir le tas) ; la ligne du journal les compte.
  - À observer : une seule ligne « Marge libre : tas X Mo, utilisé Y Mo → +Z Mo alloués en N bloc(s), L lot(s) (T ms au total, A ms au plus par lot, B ms au plus par bloc, G passage(s) du ramasse-miettes pendant le remplissage, S section(s) de tas ajoutée(s), … sur la session) ; tas maintenant … Mo. », au plus tôt 10 s après le chargement ; « ms au plus par lot » vers 35–50 ; dans CastleStoryRework_freezes.csv, plus de freeze de 100–300 ms pendant ce remplissage, sauf ceux qui tombent sur un passage du ramasse-miettes compté (G).
  - Relecture : retour au menu pendant un remplissage : il est abandonné (`Marge libre : remplissage abandonné (niveau quitté), N Mo alloués.`), les blocs tenus sont lâchés.
- **Identifiant** : GUID `fr.kiwisavage.castlestoryrework.perf`, réglages repris automatiquement de l'ancien fichier (voir « IA 0.41.3 / Magique 0.2.1 / Diag 0.14.2 / Météo 0.1.1 »).

## Perf 0.9.1 — surveillance de la réserve Lua et travail après GC seulement

- `Allocate(int[])` (tableaux Lua) est aussi surveillé (`AllocateArrayPrefix`, sans tableau d'arguments) ; la réserve est doublée jusqu'à couvrir le besoin (`VerifierReserve`). Une erreur est journalisée : avant, un `catch` vide coupait la surveillance sans rien dire.
- Le nettoyage de démarrage est de nouveau sauté à chaque chargement de partie (prefix sur `GameLoader.LoadNewGameFromGameParams`), et plus seulement au premier.
- Le relevé « Marge libre » et le nettoyage des références faibles ne tournent qu'après un GC naturel (`GC.CollectionCount(0)` a changé) et quand le délai est écoulé ; le nettoyage est chronométré et journalisé s'il retire des références ou dépasse 20 ms. Miniature de sauvegarde : `RenderTexture` temporaire toujours libérée et `RenderTexture.active` restaurée, même sur exception.
- À observer : `Patch OK` d'`Allocate(int[])` et de `LoadNewGameFromGameParams` ; nettoyage de démarrage sauté au 2e chargement ; lignes « Marge libre » seulement après un GC ; durées du nettoyage des références faibles.

## AI 0.40.0 / Perf 0.9.0 / Diag 0.14.0 — suivi : en-tête du journal et rapport de bug

- Code commun `mods/Commun/Rapport.cs`, compilé dans les trois plugins. Au démarrage, chaque plugin écrit une ligne `=== Castle Story Rework - <mod> <version> | jeu v1.8.8 | BepInEx 5.4.x | DLL : … ===` ; avertissement si une DLL `CastleStoryRework.*.dll` est installée en double dans `BepInEx\plugins` (installation à la main + gestionnaire de mods) ou si le jeu n'est pas en v1.8.8.
- Rapport de bug : **Ctrl+F12** (réglage « Rapport de bug / Touche », présent seulement dans le premier mod CSR chargé — l'IA si elle est installée, sinon Diag, sinon Perf ; marqueur dans l'AppDomain) crée `BepInEx\rapports\<date>\` avec `rapport.txt` (versions du jeu, de BepInEx et d'Unity, plugins chargés, DLL CSR, réglages différents des valeurs par défaut, scène, vitesse, système) et des copies de `LogOutput.log`, `LogOutput.log.1`, `CastleStoryRework_freezes.csv`, `output_log.txt` et des `.cfg` CSR, puis ouvre le dossier. Message à l'écran pendant 8 s.
- Diag : le nettoyage de la réserve Lua ne se déclenche plus qu'avec **F12 seule** (Ctrl+F12 = rapport).
- Paquets de publication `mods/<Mod>/publication/` (manifest Thunderstore, README anglais/français, CHANGELOG pour les joueurs, icône 256×256 générée par `outils\Generer-Icones.py`), checklist de sortie `docs/PUBLICATION.md`.
- À tester : Ctrl+F12 en partie (dossier créé et complet, explorateur ouvert), F12 seule toujours active dans Diag, ligne d'en-tête des trois plugins dans `LogOutput.log`.

## Perf 0.8.2 — erreur au chargement d'une partie

- Cause (journal du jeu, 5/12) : la réserve Lua (1 048 576 cases au départ) était vérifiée une fois par seconde ; au chargement de l'interface, le jeu a créé plus de 262 144 valeurs Lua dans une seule image → réserve pleine (1 048 578 cases demandées) → IndexOutOfRangeException dans HeapAllocatedDynValue.Allocate → erreur de chargement.
- Correction : contrôle aussi pendant les allocations (toutes les 4 096), agrandissement immédiat (×2) quand il reste moins de la moitié de la marge.

## Perf 0.8.1 — Mesure 0.8.0 et rangement des éléments gardés

- Mesure Perf 0.8.0 : menu principal 7,5 s → 3,2 s, fenêtres de dialogue 7,2 s → 2,2 s ; gels de chargement 7,8 s + 7,6 s → 3,3 s + 2,6 s.
- Reste notable : fenêtres de dialogue, BasePanel.ParentToTrs → SetParent 1,26 s alors que les éléments gardés sont déjà sous le bon parent. Perf 0.8.1 saute ce SetParent quand le parent ne change pas.

## Perf 0.8.0 — Menus : éléments gardés au lieu d'être détruits et recréés

- Mesure Diag 0.13.6 : Object.Destroy = 2783 ms (10 609 appels) pour le menu principal, 2911 ms (7 906) pour les fenêtres de dialogue. Cause : BaseMenu.OpenSelf → BuilderUtility.InstantiateTree avec InstantiateOnlyIfMissing codé à false → chaque élément existant est détruit puis recréé.
- Perf : InstantiateOnlyIfMissing → true (les éléments existants sont gardés, puis rangés/réinitialisés/rafraîchis comme d'habitude). `[Chargement] GarderLesElementsDesMenus`.

## Perf 0.7.1 / Diag 0.13.6

- Mesure Perf 0.7.0 : aucun gain (menu principal 8213 ms, dialogues 6530 ms) ; Transform.SetParent toujours ~1,4 s : le coût vient du rangement DANS le menu (ParentToTrs), pas du dossier par défaut. Bug : le contrôle « dossier vérifié » ne gardait qu'un dossier ; deux usines alternaient → 1 800 lignes de journal. Corrigé (un contrôle par dossier).
- Nouvelle piste : BasePanel.Release = 2,8 s par menu (15 366 / 9 627 appels) alors qu'elle ne fait que détruire l'instance précédente → les menus auraient déjà des instances (construits deux fois ?). Diag : Object.Destroy/DestroyImmediate et BasePanel.get_BaseInstance chronométrés.

## Perf 0.7.0 / Diag 0.13.5 — Construction des menus

- Mesure 0.13.4 (menu principal 8,1 s ; dialogues 6,3 s) : BuilderUtility.Instantiate 4,7 s / 3,7 s (dont Object.Instantiate 1,4 s / 0,4 s), Transform.SetParent 1,4 s / 1,3 s (30 732 / 19 254 appels : 2 par élément), RefreshTree 1,7 s / 0,8 s, SetActive 0,9 s / 0,8 s.
- Cause identifiée : Factory.ReparentToDefault, à chaque objet créé, recalcule le chemin complet du dossier par défaut (FullPath) et y range l'objet en conservant sa position monde, juste avant que le menu le range ailleurs.
- Perf : rangement rapide (chemin vérifié une seule fois, SetParent(parent, false) quand le dossier est à l'origine — résultat identique). `[Chargement] RangementRapideDesObjetsCrees`.
- Diag : détail ajouté (ReparentToDefault, InitializeGO, OnGameObjectInstantiated, BasePanel.Request/Release, FullPath).

## Perf 0.6.1 / Diag 0.13.2 — Chargement (mesures du 3 déc.)

- Gel de 9,6 s après « GamemodeLoaded » : tas plein (2024 Mo utilisés sur 2210) → 2 passages complets du ramasse-miettes (avec 1,29 million de références faibles Lua à traiter). Perf : taille initiale du tas automatique selon la RAM (`TasMinimalMo2` : 3584 Mo dès 24 Go, 2560 dès 12 Go, sinon 2048).
- 7,1 s à « LevelReady » : message.lua:208 (_OnServerMessage) → OnReady → LoadAllMenus (Scoreboard 1,1 s côté Lua ; le reste hors Lua, dans la construction C# des menus). 2,2 s au chargement de l'interface : LoadTaskbarMenu → require du menu principal.
- Diag : chronométrage de la construction des menus (LuaMenu.LoadMenuTable/ReadMenuTable/CopyMenuTable/AddPanels/AddMenus/AddHookConnections, LuaMenuComponent.Load/AddToTable).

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

## 29/11/2026 – Petits gels en jeu : marge libre du tas (Perf 0.5, non encore testé)

- Constat (partie de 12 h 19) : gel de ~0,5 s (1 passage du GC) toutes les 20-30 s. Entre deux passages, la mémoire
  utilisée ne monte que de 15-30 Mo (2142 → 2157 Mo) : le tas (~2,17 Go, agrandi au démarrage) est plein après le
  chargement (~2,14 Go vivants) ; Boehm préfère ramasser plutôt qu'agrandir dès qu'il manque de place.
  Évolution par session : 1 gel / 90 s (10 h 29), / 51 s (11 h 30), / 27 s (12 h 19), à mesure que la partie grossit.
- Perf 0.5 : toutes les 10 s, si la place libre (`mono_gc_get_heap_size` - `mono_gc_get_used_size`) passe sous la
  moitié de `Memoire.MargeLibreMo` (1024), le tas est agrandi jusqu'à utilisé + marge (blocs de 512 Mo, 8 fois au
  plus, plafond `Memoire.TasMaximalMo` 6144).
- Perf 0.5.1 : marge et plafond automatiques selon `SystemInfo.systemMemorySize` (≥ 24 Go : 1024 Mo ; ≥ 12 Go :
  768 ; ≥ 7 Go : 256 ; moins : désactivé ; tas maximal = 40 % de la RAM, plafonné à 6 Go). Pour pouvoir partager
  la version avec un PC de 8 Go.

## 29/11/2026 – Crash au chargement (Perf 0.4.1)

- Crash 11 h 15 (`2026-11-29_111544`) : `mono_gc_out_of_memory` pendant le chargement des menus Lua, alors que
  seuls ~1,16 Go étaient utilisés sur ~2 Go de tas. `mono.dll` contient « Too many heap sections: Increase MAXHINCR or
  MAX_HEAP_SECTS » : Boehm a un nombre fixe de sections de tas. L'agrandissement d'avance du tas (Perf 0.3) se faisait
  par blocs de 16 Mo → ~128 sections, plus celles du jeu → limite atteinte.
- Correctif : blocs de 512 Mo (4 sections pour 2 Go).
- Au passage (Diag 0.8) : `LoadGameObjects` 1,3 s, `StartStep` 1,2 s, construction du terrain ~3,7 s (21,7 → 25,4 s).

## 29/11/2026 – Sauvegarde et mesure du chargement (Perf 0.4, Diag 0.8, non encore testés)

- Sauvegarde : la miniature `thumbnail.png` faisait 9 Mo (`Asset_Map.Disk_WriteThumbnail` encode la capture plein
  écran telle quelle). Perf la réduit à `Sauvegarde.LargeurMiniature` (640 px) par le GPU (`Graphics.Blit` +
  `ReadPixels`) avant l'encodage, et journalise le temps. En cas d'erreur, la miniature d'origine est gardée.
- Chargement : les gels restants (7,7 s + 6,5 s) se produisent avec 0-1 passage du GC, c'est donc du calcul.
  Diag chronomètre maintenant chaque étape de `Brix.Engine.GameLoader` (MoveNext des coroutines) et recopie les
  jalons du profileur du jeu (`Brix.Utils.LoadingProfiler.AddEntry` : TerrainLoaded, LevelLoaded, LevelReady…).
- Outils : `tools/strref.py` (méthodes qui utilisent une chaîne), `tools/fields.py` (champs d'un type).

## 29/11/2026 – Chargement : tas mémoire agrandi d'avance (plugin Perf 0.3, non encore testé)

- Constat (journal du 29/11, 09:53) : au moment « level ready », deux gels de ~11 s, chacun avec 12 passages du
  ramasse-miettes ; puis ~35 gels de 200-350 ms avec 1 passage chacun pendant la première minute.
- Mono 5.6 (Boehm) n'expose aucun réglage (seul `GC_DONT_GC` est lu) et `GC_INITIAL_HEAP_SIZE` est ignoré.
  Le tas ne rétrécit jamais : `Memoire.TasMinimalMo` (2048 par défaut) le fait grandir une fois au démarrage en
  allouant puis relâchant des tableaux de 16 Mo, pour laisser de la marge pendant le chargement.
  Taille mesurée par `mono_gc_get_heap_size` (exportée par mono.dll). Jeu 64 bits (vérifié).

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

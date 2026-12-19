# Journal des modifications de work/

## 28/11/2026 – Test IA n°1 (Lua)
- `Info/Lua/gameplayTest.lua` : budgets de recherche de chemin ×4 (100→400, 40→160 ; corruptrons inchangés).
  Le budget = nombre d'étapes A* par tick d'IA (30 ticks/s), confirmé dans le code.
- Sauvegarde : `notes/backup/gameplayTest.lua.orig` (identique à original/).
- Résultat (KiwiSavage) : « c'est mieux j'ai l'impression ».

## 28/11/2026 – Patch IA n°2 (DLL, 1 octet)
- `Castle Story_Data/Managed/Assembly-CSharp-firstpass.dll`, offset 0xAC180 :
  `KnowledgeUpdater.CreateTree` → `Node.WaitForTicks(200)` devient `WaitForTicks(45)`.
  Carte des zones accessibles recalculée toutes les ~1,5 s au lieu de ~6,7 s.
- Octets : `20 C8 00 00 00` → `20 2D 00 00 00` (ldc.i4 200 → ldc.i4 45). Taille du fichier inchangée.
- Sauvegarde : `notes/backup/Assembly-CSharp-firstpass.dll.orig` (identique à original/).
- Retour arrière : copier la sauvegarde sur la DLL de work/ (jeu fermé).
- Résultat : à remplir après test (réactivité après construction/creusage, FPS).

## 28/11/2026 – Patch IA n°3 : choix de tâche plus intelligent (DLL, 2 octets)
Constat (code décompilé) : `Project.Initialize` crée le sélecteur de tâches avec `GoalSelector.Type.First`
→ le Bricktron prend la PREMIÈRE tâche valide de la liste. La priorité calculée par chaque tâche
(ex. `BuildGoal.PriorityFor` = hauteur ×10, −100 si bloc dessous manquant, −10 si un autre ouvrier la vise,
−distance) était calculée puis ignorée. Seuls Harvest (GoodEnoughInTypeCategory) et Landscape (GoodEnoughFromSample)
utilisaient déjà un vrai sélecteur.
- `Assembly-CSharp-firstpass.dll`, `Project.Initialize`, appel `GoalSelector.GetSelectorFromType(type, errorStore, chooseWithAccess)` :
  - offset 0xCACD2 : `16` → `1A` (ldc.i4.0 → ldc.i4.4) : `First` → `SampleSelector`
    (examine 10 candidats, garde la meilleure priorité ; coût borné, étalé sur plusieurs ticks).
  - offset 0xCACD9 : `16` → `17` (false → true) : `chooseWithAccess` → à priorité égale, la tâche la plus proche gagne.
- Projets de récolte / terrassement : inchangés (ils redéfinissent leur sélecteur).
- Sauvegarde : `notes/backup/Assembly-CSharp-firstpass.dll.orig`.
- À observer : ordre de construction (bas → haut, blocs proches d'abord), moins de Bricktrons sur le même bloc,
  moins d'allers-retours à travers la carte ; délai de décision ; FPS avec beaucoup de Bricktrons.
- Si le délai de décision augmente trop : essayer `LocalMaximum` (19) ou revenir à `First` (16).

## 28/11/2026 – Plugin IA 0.1 (`mods/AI`, BepInEx) — sans modifier les fichiers du jeu
Constats dans le code :
- Inactivité : quand un Bricktron n'atteint pas une cible, `Knowledge.SignalOutOfReach` l'EXCLUT pour lui.
  Les exclusions ne sont effacées (`Knowledge.ResetExclusionsFor`) qu'après une tâche RÉUSSIE (`Task.OnFinally`).
  Si toutes les tâches proches sont exclues, il ne réussit plus rien → inactif indéfiniment.
- `Task.DelayOnFinished = 10` ticks (0,33 s) après chaque tâche ; `Task.DelayOnFail = 30` ticks (1 s) après un échec.
- `BuildGoal.PriorityFor` : « autre ouvrier sur ce bloc » = −10 seulement (≈ 10 m) → agglutinement.
- `Labor.OffsetWaitTime` : étalement volontaire des recherches de travail (8 Bricktrons max par vague, 2 ticks d'écart).
Corrections (réglables dans `BepInEx/config/fr.kiwisavage.castlestoryrework.ai.cfg`) :
- Bricktron disponible et inactif depuis 6 s → ses exclusions sont effacées (il réessaie).
- Pénalité « bloc déjà visé » : 10 → 50.
- Pause après tâche : 10 → 3 ticks ; après échec : 30 → 15 ticks.
Transport : la capacité de port est une `Description` définie dans les données des objets (pas en Lua) → à étudier.

## 28/11/2026 – Liste des tâches : chantiers distinguables (Lua)
- `Info/Lua/LUI/Menus/Game/Menu_TaskList.lua`, `_data.GetProjectName` : le nom affiché était seulement le TYPE
  (« Construction ») pour tous les chantiers. Il devient « Construction 2 - 34 » : type + numéro du chantier
  (par type, dans l'ordre de création) + nombre de tâches restantes (`Project.GetGoalCount`).
- Sauvegarde : `notes/backup/Menu_TaskList.lua.orig` (identique à original/). Fichier gardé en ASCII / CRLF.
- Plugin IA 0.2 : réglage `ForceDesPriorites` (×10 par défaut) : Haute = +80, Moyenne = +40, Verrouillée = -100.

## 28/11/2026 – Steam réactivé dans la copie (blueprints)
- Constat : la copie tournait sans Steamworks (« Steamworks is not initialized » dans le journal), donc sans Workshop
  ni Cloud Steam. Les blueprints sont cherchés dans `Info/Blueprints/` (officiels), `Info/UGC/Blueprints/` (créés),
  `Info/Downloads/Blueprints/` et les abonnements Workshop (via Steam). La copie n'a ni `UGC` ni `Downloads`.
- Ajout de `work/Castle Story/steam_appid.txt` contenant `227860` (identifiant Steam de Castle Story, trouvé dans le jeu).
  Avec ce fichier, `SteamAPI.RestartAppIfNecessary` ne relance pas la version Steam et Steamworks s'initialise
  si le client Steam est ouvert.

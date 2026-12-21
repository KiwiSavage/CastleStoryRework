# Journal des modifications de work/

## Arcane 0.3.5 — le mage bâtisseur travaille aux ateliers, outil en main

Demande de l'utilisateur du 21/12/2026 : « Le mage batisseur peut travailler aux ateliers mais il doit avoir l'outil
associé en main le temps de faire puis reprend sa baguette ».

- Retrait du postfix `CraftingStation.CanWork` (`AtelierPostfix`, Arcane 0.3.4) : le mage reprend le travail aux ateliers
  (billot, forge, métier à tisser…). `AtelierPlacePostfix` (`HasRoomFor`) reste : un ouvrier ordinaire peut toujours
  remplacer un mage opérateur.
- Lu dans le jeu : au début du travail, `AnimationNodes.Work` équipe un outil « magique » (créé pour l'occasion,
  `Toolbag.EquipMagicalTool(Working.RecommendedTools[animation])` : hache pour l'animation de la hache, marteau pour la
  forge et les établis), seulement si la main n'a pas déjà un vrai outil. Sur un mage, `OutilsCaches` le cachait.
- Postfix `CraftingState.RefreshWorking` (`TravailAtelierPostfix`) : crochet de la variable synchronisée « travail en
  cours », appelé chez l'hôte et chez chaque invité ; tient la liste des ateliers au travail.
- La baguette (`Tenir`, chaque image) cherche toutes les 0,25 s si son porteur est l'opérateur d'un atelier au travail
  (`AuTravailAtelier`) : outils du jeu rallumés et visuel de la baguette rangé (`BasculerAtelier`) ; `OutilsCaches` ne
  cache plus rien pendant ce temps. À la fin du travail : outil recaché, baguette reprise. Pièce rangée, lâchée ou
  désactivée, mage désactivé : baguette remontrée (`SortirAtelier`). Journal : `[Mage] … travaille à un atelier` et
  `… a fini à l'atelier` (relevés uniques).
- Description de `Specialise` (et `wiki/sources/reglages-en.json`) : le travail aux ateliers n'est plus refusé.
- **Non testé en jeu.** À observer : un mage au billot tient une hache, à la forge un marteau, sans baguette ; il la
  reprend à la fin ; même chose vue par un invité, y compris un invité arrivé pendant un travail déjà commencé.
- **Relecture** (21/12/2026) :
  - `AtelierPlacePostfix` : un ouvrier ne prend plus l'atelier au mage pendant que celui-ci y travaille
    (`OpereAtelierAuTravail`) ; avant, deux Bricktrons se retrouvaient sur la même recette et la baguette du mage
    revenait en plein travail. Il le remplace toujours entre deux travaux.
  - `Tenir` : hors travail à l'atelier, un visuel de baguette resté caché est rallumé (le `SetActive(true)` de
    `SortirAtelier`, appelé par `OnDisable` → `Restaurer` pendant la désactivation de la hiérarchie, peut être refusé par
    Unity : baguette invisible pour de bon).
  - Début du travail : chaque baguette relit la liste à l'image suivante (`_versionAteliers`), au lieu d'attendre
    jusqu'à 0,25 s pendant lesquelles l'outil de l'atelier restait caché.
  - Postfix `CraftingState.OnDeserialize` (`EtatInitialAtelierPostfix`) : l'état initial reçu par un invité écrit
    « travail en cours » sans appeler le crochet ; un atelier déjà au travail est ajouté à la liste (limite levée).
  - Liste vidée au changement de scène ; ateliers rendus à la réserve (`!isActiveAndEnabled`, `WrapNode` saute alors
    `WorkEnded`) retirés ; nom du porteur construit seulement quand le relevé unique est écrit.
  - À observer en plus : un ouvrier ne coupe pas le travail d'un mage au billot ; la baguette ne disparaît jamais après
    qu'un mage a été désactivé puis réactivé.

## Weather 0.2.2 — volume de la météo en tête du menu F1

Demande de l'utilisateur du 21/12/2026 : « ajoute dans le configManager la possibilité de régler le volume de la météo ».
Le réglage existait (`[Rendu] VolumeSons`), mais perdu au milieu des réglages de rendu.

- `Plugin.cs` : `VolumeSons` passe dans une nouvelle section `[Son]`, liée en premier : c'est la première section de
  Weather dans le menu F1 (curseur 0 à 1, « Volume des sons »). Description : pluie, tonnerre et rafales, appliqué tout
  de suite.
- Reprise unique de l'ancienne valeur : `ReprendreAncienVolume` lit `[Rendu] VolumeSons` dans les entrées orphelines
  de BepInEx (`ConfigFile.OrphanedEntries`, par réflexion), la recopie, la retire puis enregistre le fichier
  (ligne `Volume des sons repris de l'ancienne section [Rendu] : …`).
- Relecture : reprise seulement si `[Son] VolumeSons` est encore à sa valeur par défaut (retour à 0.2.1 puis 0.2.2, qui
  recrée `[Rendu]`), avertissement si l'ancienne valeur est illisible ; README de publication (tableau « Son ») et fiche
  `docs/design/meteo.md` à jour. L'ordre « Son en tête » vaut pour le menu F1 de ConfigurationManager ; le `.cfg` (et
  l'éditeur de r2modman) range les sections par ordre alphabétique. Weather installé seul : la section partagée
  « Rapport de bug », liée avant, s'affiche au-dessus.
- **Non testé en jeu.**

## Complete Pack 0.3.6 — Weather 0.2.2

- Dépendance `KiwiSavage-CastleStoryRework_Weather-0.2.2`, tableau du README, liens de la source du ConfigManager au tag
  `pack-v0.3.6`.

## Smarter Bricktrons 0.43.2 — chantiers Bâtir qui ne s'ouvraient plus, marques de réparation chez l'invité, raccourcis par portail, Bricktrons enterrés

Retour de l'utilisateur du 21/12/2026 : « ni l'invité ni moi, pouvons maintenant priorisé les batir, les batir ne
s'ouvrent plus pour pouvoir le faire ».

- Cause (barre des tâches du jeu, `Menu_TaskList.lua`) : chaque chantier reçoit un panneau d'une réserve de taille fixe
  (`PanelPooler`, 20 par défaut). Les évènements « projet créé / supprimé » (`hk_OnProjectStarted` /
  `hk_OnProjectDeleted`) ne sont écoutés que barre ouverte (`ConnectWhen(..., MenuState.Opened)`) : un chantier
  supprimé pendant qu'elle est fermée garde son panneau, un chantier créé n'en reçoit pas (le journal du 21/12 montre
  9 `PanelPooler:Release() Unexpected nil argument`, désenregistrements de chantiers jamais enregistrés). Le ménage des
  chantiers vides (`[Chantiers] SupprimerVidesApresSecondes`, 55 suppressions dans la partie) se fait toutes les 2 s
  chez l'hôte, à tout moment, et multiplie ces restes ; la barre ne recharge sa réserve (`Reload`) que si le nombre de
  chantiers vivants l'atteint. La réserve pleine de restes, les nouveaux chantiers n'ont plus de panneau :
  `OnSelectProject` ne trouve pas `_projectPanels[dstPanelId]` et ferme la fenêtre au lieu de l'ouvrir, donc plus de
  réglage de priorité, chez l'hôte comme chez l'invité.
- Nouvelle fonction Lua `_m.CsrResync` (blocs 4 à 7 de `Menu_TaskList.lua`) : désenregistre les chantiers disparus,
  enregistre les chantiers existants absents (hors chantier en cours de placement ou de type inconnu), redonne un
  panneau aux chantiers qui n'en ont pas, puis rafraîchit la barre. Appelée à l'ouverture de la barre, avant
  l'enregistrement d'un nouveau chantier, et quand on sélectionne un chantier sans panneau (la fenêtre s'ouvre alors
  normalement).
- Relecture : au-delà de 18 chantiers (réserve de 20 panneaux, dont Inactif et l'opérable ; l'IA en permet 30),
  `PanelPooler._Request` lève une erreur au lieu de refuser (`#pool` vaut un de plus que la réserve) : `CsrResync`
  ne demande plus de panneau réserve pleine et recharge alors la barre (`_m.Reload`, comme `OnProjectStarted`, une
  seule fois, sous `pcall`), ce qui agrandit la réserve. Les chantiers disparus sont aussi repérés par leur absence de
  `GetAll()`, et les panneaux redonnés suivent l'ordre des chantiers.
- **Non testé en jeu** : après une longue partie (beaucoup de chantiers créés puis supprimés), cliquer un chantier Bâtir
  doit toujours ouvrir sa fenêtre et permettre de changer sa priorité, chez l'hôte et chez l'invité.

Retour de l'utilisateur du 21/12/2026 : « l'invité voit toujours des blocs violets alors qu'ils sont réparés ».

- Cause : avec `[Reparation] SurTouteLaCarte`, le volume donné à `RepairGoalProvider.SetVolume` (`DamagedVolume`) ne
  contient que les briques abîmées et son `Contains` répondait toujours vrai. Le jeu ne retire le goal (`RepairGoal`,
  avec son cube `visual`, créé localement sur chaque machine) d'une case que si le parcours la revoit sans dégâts
  (`VoxelGoalProvider.FeedSpawnerSome`) ou si le volume ne la contient plus (`RemoveOutsideBounds`). Une brique
  réparée sortant de la liste, aucun des deux n'arrivait : chez l'hôte le goal est libéré par l'ouvrier qui termine
  le travail, chez l'invité (aucun ouvrier) il restait affiché indéfiniment.
- `DamagedVolume.Contains` ne répond vrai que pour une brique encore abîmée au dernier parcours (ensemble relu à chaque
  `GetEnumerator`, que `PrepareLoop` appelle juste avant `RemoveOutsideBounds`) : le goal d'une brique réparée est
  retiré au rafraîchissement suivant, sur les deux machines.
- `Snapshot` saute en plus une brique restée dans `DamagedBlocks` mais qui n'est plus abîmée (`IVoxel.IsDamaged`).
- Hors réglage (zone d'origine), rien ne change. **Non testé en jeu** (deux joueurs) : un bloc abîmé, réparé par les
  Bricktrons de l'hôte, ne doit plus garder sa marque chez l'invité quelques secondes après. Reste à confirmer que le
  « violet » vu par l'utilisateur est bien ce cube de réparation (et non la texture des dégâts).

Retour de l'utilisateur du 21/12/2026 : « Il arrive pas mal de fois où les bricktrons devraient utiliser le portail et ils
préfèrent y aller à pied ».

- Cause (calcul de chemin du jeu, `Brix.Pathfinding`) : `PathBuilder.ComputePathLength` ajoute à la longueur d'un chemin
  la distance de Manhattan entre les deux nœuds d'une branche ; pour le lien entrée A → entrée B d'un portail, toute la
  distance A → B était comptée comme marchée (147 cases pour les portails du journal du 13/12). Surtout, la recherche
  (`SearchPathRequest.AStarQueue.Evaluate`, aussi pour l'amélioration du chemin) range les nœuds par
  45 × distance au but + 10 × longueur + 2 × poids : l'estimation compte 4,5 fois plus que le chemin fait, la recherche
  fonce vers le but et n'explore presque jamais un nœud qui s'en éloigne. Un portail dont l'entrée n'est pas sur le
  trajet n'était donc pris que si la marche directe était bouchée. La détection du passage (`Portail.TryTeleport`) n'est
  pas en cause : elle ne réagit qu'à un chemin qui contient le lien.
- Point d'extension `SourceLiens.CoutTrajet` (-1 par défaut : calcul du jeu, gardé pour les échelles de Logistics) et
  nouvelle classe `LiensRaccourcis` : postfixe de `ComputePathLength` (une branche A → B, ou entre les nœuds grossiers
  qui contiennent A et B, compte le coût du lien plus la marche jusqu'à A et depuis B, jamais plus que le calcul du jeu)
  et de `AStarQueue.Evaluate` (estimation = min(distance directe, distance jusqu'à une entrée + coût + distance de
  l'autre bout au but)). Sortie immédiate sans portail, aucune allocation ; paires relues une fois par seconde.
- Journal : `Patch OK : PathBuilder.ComputePathLength …`, `Patch OK : SearchPathRequest.AStarQueue.Evaluate …`,
  `[Liens] raccourcis de chemin : N lien(s) …` quand le réseau change, bilan `[Liens] raccourcis en 5 min : …`.
- **Non testé en jeu.** À observer : avec deux portails éloignés, un Bricktron envoyé travailler près du second portail
  depuis le premier (même si le portail est derrière lui) le traverse ; lignes `[Portail] trajet autonome` plus nombreuses ;
  pas de saccade nouvelle pendant les calculs de chemin (F8 de Diagnostics) ; sans portail, rien ne change.

Relecture générale du 21/12/2026 (usage par le plus grand nombre) : nouveau `Commun/Ecran.cs` (échelle = hauteur de
l'écran / 1080, entre 0,75 et 2, et une rangée par plugin pour les bandeaux du haut de l'écran).
- Bouton « Bricktrons bloqués » (`Bloques`) : police et taille à l'échelle de l'écran (16 px à 1080p, 32 px en 4K) et
  largeur au texte (460 px au moins à 1080p) : un nom de touche long ou l'anglais ne débordent plus.

Retour de l'utilisateur du 21/12/2026 : « un autre bricktron sous la map (Kobalt) ».
- Constat (journal du profil Thunderstore du 21/12) : Kobalt et Bulba, projetés par un coup (hiérarchie
  `BricktronFlailingCollider (n)/<nom>`, pendant l'attaque des Corruptrons sur Bulba), retombent dans la terre, en
  493, 124, 642 et 495, 120, 633 (surface vers y 133). La chute à travers le terrain vient de la physique du jeu.
- Le dégagement (`Arrets.Unstick`) ne les sortait pas : `Locomotion4.GetNearestFreePosition` (`FloorPicker`, 5 cases
  autour, ±5 en hauteur, cases hors du sol seulement) rend la position d'origine quand il ne trouve rien ; le Bricktron
  était « replacé » sur place, en boucle (`dégagé 3 fois en moins d'une minute (dernier : A → A)`).
- Correctif : si la case rendue est la même et que le Bricktron est dans un bloc plein (`Voxel.IsOpen` faux à hauteur de
  hanches), il est remonté par sa colonne (48 cases au plus) jusqu'à la première case à nœud de chemin praticable avec
  deux cases d'air, puis placé sur la case libre que le jeu y trouve (ou sur la surface de cette case). La limite de 5 m
  du dégagement ne s'applique pas à cette remontée. Journal : `[Arrêts] <nom> enterré en … : remonté en …` (10 fois au
  plus par partie).
- Relecture : la remontée ne se fait que si le jeu n'a vraiment rien trouvé (position rendue identique), si la case des
  hanches est pleine (`Voxel.IsFull` : une marche d'escalier sous un plafond bas ne compte plus comme « enterré »),
  chez l'hôte seulement, et pas pour un Bricktron porté, en l'air, mort ou encore dans son collider de chute. La case
  d'arrivée ne demande plus trois cases d'air (un rez-de-chaussée de hauteur 2 était sauté) et exclut rochers et
  minerais. Un dégagement qui échoue n'est plus retenté (ni journalisé) toutes les 3 s.
- **Non testé en jeu.**

## Logistics 0.2.3 — roue d'une brouette sans la sélectionner, chute en haut des échelles

Retour de l'utilisateur du 21/12/2026 : « on est obligé de sélectionner la brouette avant de faire clic droit pour avoir
le menu contextuel (roue) ».

- Cause (lue dans le menu et le code du jeu) : dans `PieMenu_Menus.txt`, la branche `Hover` de la brouette testait
  `Condition_ActorIsMine`, qui ne regarde que la sélection ; les autres objets y testent `Condition_TargetIsMine`.
- Superposition : nouveau bloc 13 (`Condition_TargetIsMine` en survol), valable aussi sur une copie déjà patchée ;
  `@DEJA` ajouté au bloc 2. La branche `Sel` (brouette sélectionnée) ne change pas.
- `Brouette.CibleRouePostfix` (`RadialLayoutGroup.GetTarget`) : un clic droit sur une partie de la brouette vise la
  brouette entière, seule à porter la faction et le `Recepteur`.
- Avec des Bricktrons sélectionnés, la roue reste celle des Bricktrons, comme pour les autres objets.
- **Non testé en jeu.**
- À observer : rien de sélectionné, clic droit maintenu sur une brouette, vide puis chargée : la roue s'ouvre, et ses
  ordres s'appliquent à cette brouette. Journal : `[Brouette] clic droit : cible de la roue…`.

Question de l'utilisateur du 21/12/2026 : « est-il possible de vider la brouette sans voir les flèches bleues de
déplacement ? »

- Cause (lue dans le code du jeu) : les marches du vidage passent par `Deplacer.MoveTo`, c'est-à-dire l'ordre « se
  déplacer » du joueur (`DirectOrderProject.AddMoveToGoal`) ; sa tâche porte l'icône `IconKeys.MoveTo`, que le jeu
  affiche sur l'ouvrier (`Task.WrapNode` → `CurrentIconKey`) tant qu'il marche.
- `Deplacer.MoveTo(…, sansIcone: true)` pour les six marches du vidage (vers la brouette, vers le stockage, relances,
  retours entre deux charges) : `SendOrderPrefix` retire l'icône de la tâche (`IconKey = null`, valeur que le jeu remet
  lui-même à la fin d'un travail). La marche ne change pas ; « Déplacer » demandé par le joueur garde ses flèches.
- Hypothèse à confirmer : que ces flèches soient bien cette icône d'ordre. Sinon, remplacer `AddMoveToGoal` par un envoi
  direct de `Order.Move.RunToward` chez l'hôte (retirerait aussi le son d'acquiescement). **Non testé en jeu.**
- À observer : « Vider » sur une brouette chargée : l'ouvrier va à la brouette puis au stockage sans flèches bleues.

Retour de l'utilisateur du 21/12/2026 : « les bricktrons n'arrivent pas à monter à l'échelle, une fois arrivé en haut
l'animation les fait reculer et tomber ».

- Journal de cette partie : « arrivé en haut » puis nouvelle montée depuis le bas, en boucle, sur la même colonne ;
  l'IA dégage un Bricktron en (475.1, 143.1, 623.0), exactement le point visé par l'échelle du jeu, devant le mur.
- Cause (lue dans le code du jeu, concordante avec ce journal) : à l'arrivée, l'état Échelle du jeu et son déplacement
  (`TargetMatcher`) visaient encore ce point. Dès que le mod rendait la main, le jeu y ramenait le Bricktron, dans le vide.
- `EchelleChemin.LacherEchelle` : dès le dernier pas, la destination de l'échelle du jeu devient le point d'arrivée et ses
  deux paramètres d'animation sont baissés, chez les autres joueurs aussi. À l'arrivée, le déplacement en cours est
  annulé (`TargetMatcher.Cancel`) et l'accrochage au sol toujours rétabli. Même chose en descente.
- **Non testé en jeu.**
- À observer : des Bricktrons qui montent, avec et sans charge, restent en haut et continuent leur trajet ; idem en
  descente. Journal : un seul « arrivé en haut » par montée, sans « monte » du même Bricktron aussitôt après.

Retour de l'utilisateur du 21/12/2026 : « l'invité voit tous les bricktrons qui ont utilisé l'échelle en animation de
grimpage alors qu'ils ne grimpent plus du tout ».

- Cause (lue dans le code du jeu) : `UseLadder` lève `IsGrabbingLadderFromBottom` (montée) par le contrôleur du jeu, qui
  l'écrit aussi dans l'état réseau (`UNetAnimator`). L'échelle du jeu ne baisse d'elle-même que l'autre paramètre
  (`FromTop` en montée), et le mod ne baissait le premier que sur l'Animator de l'hôte : chez l'invité, il restait levé.
- `LacherEchelle` baisse désormais toujours les deux paramètres par le contrôleur du jeu (le test `Get()`, qui lit
  l'Animator de l'hôte déjà baissé, est retiré), et `LadderAnim` passe par lui pour lâcher l'échelle.
- L'hôte doit avoir cette version ; rien à faire chez l'invité. **Non testé en jeu.**
- À observer chez l'invité : un Bricktron arrivé en haut ou en bas d'une échelle reprend aussitôt sa marche.

Retour de l'utilisateur du 21/12/2026 : « en attendant de pouvoir utiliser l'échelle occupée, le bricktron continue de
courir ».

- Cause : pendant l'attente de son tour (un grimpeur à la fois par colonne), le mod suspend le déplacement du jeu
  (`ComputeAnimatorMotion`) mais l'Animator gardait son cycle de marche ou de course : il courait sur place.
- `EchelleChemin.Arreter` / `Reprendre` : à l'entrée en file, `IsWalkCycling` et `IsRunCycling` sont baissés par le
  contrôleur du jeu (diffusés aux invités) ; à la sortie (départ, chemin changé, attente purgée), ils sont remis à leur
  valeur d'avant, pour que le jeu reprenne la marche là où il l'avait laissée.
- **Non testé en jeu** ; la pose prise par l'Animator avec les deux cycles baissés (arrêt ou attente sur place) n'a pas
  pu être lue dans le code.
- À observer : plusieurs Bricktrons envoyés à la même échelle ; ceux qui attendent restent immobiles, puis grimpent
  chacun à leur tour, et reprennent leur marche en haut ; idem chez l'invité.

Retour de l'utilisateur du 21/12/2026 : « les bricktrons ne veulent pas tout le temps obéir et utiliser l'échelle pour
monter ».

- Journal de cette partie (versions publiées) : jusqu'à 196 « chemins bloqués » en 2 min au bout de l'échelle, dont 161
  sur la case du haut (474, 144, 623), tous venus de `Locomotion4.CheckSnapToFloor`, sur des Bricktrons hors montée et
  hors attente (chargés 97 %, autre Bricktron à moins d'un mètre 43 %). Le jeu arrête alors le Bricktron et peut lui faire
  abandonner son ordre ou sa tâche.
- Causes probables : le retour en arrière en haut de l'échelle (corrigé plus haut, `TargetMatcher.Cancel`) et l'accrochage
  au sol qui échoue juste après l'arrivée (pieds posés d'office, parfois 0,5 au-dessus du sol : 26 arrivées à 144,01 au
  lieu de 143,51).
- `EchelleChemin.End` : pendant 1,5 s après l'arrivée, `PathBlockedAt` est ignoré pour ce Bricktron (`_arrivee`, lu par
  `Retenu`, purgé chaque seconde) ; s'il est vraiment coincé, le jeu reprend la main ensuite.
- À savoir, sans changement : une échelle qui n'atteint pas le dessus du mur n'a pas de lien (le lien n'apparaît qu'avec
  la dernière échelle) ; avec `GrimpeursParColonne = 1`, les suivants attendent leur tour (jusqu'à 22 attentes en 2 min) ;
  aucun ordre « emprunte l'échelle » (clic sur l'échelle) n'apparaît dans ce journal.
- **Non testé en jeu.**
- À observer : rapport `[Arrêts]` sans (ou avec peu de) blocages sur les cases de l'échelle ; les Bricktrons envoyés en
  haut y arrivent et poursuivent leur ordre.

Demande de l'utilisateur du 21/12/2026 : « les bricktrons qui possèdent une trousse d'outils doivent prendre en priorité
les tâches qui nécessitent un outil ».

- Lu dans le code du jeu : `Labor.RefreshAvailableProjects` trie les projets proposés à l'ouvrier par score décroissant
  (`PriorityInput · PriorityWeights` : priorité du joueur, 4 par cran, taille d'équipe, distance…), puis ajoute le projet
  oisif en dernier ; `TryWorkInProject` les essaie dans cet ordre.
- Nouvelle classe `PrioriteOutils` (postfix de `RefreshAvailableProjects`) : si l'ouvrier porte une trousse
  (`OutilsAmeliores.Palier > 0`, donc réglage `Activer`, mage bâtisseur exclu), les projets à outil reçoivent un bonus
  et la liste est triée de nouveau (tri par insertion stable, tableaux réutilisés, projet oisif laissé en dernier).
- Projets à outil : carrière (`MineProject`), tunnel, terrassement, récolte d'arbres ou de roches (`HarvestProject` dont
  `AcceptedTypes` ne se limite pas aux plantes) ; construction et réparation si `AccelererConstruction`.
- Nouveau réglage `Outils améliorés / PrioriteTachesOutil` (3 par défaut, 0 à 12, 0 = désactivé) : sous 4, les
  priorités du joueur restent devant ; à priorité égale, le porteur de trousse choisit la tâche à outil. Hôte seulement
  (l'IA ne décide que chez l'hôte).
- **Non testé en jeu.**
- À observer : un porteur de trousse au milieu d'un chantier de construction et d'un abattage de même priorité (avec
  `AccelererConstruction = false`) part abattre ; un ouvrier sans trousse garde le choix du jeu.

Relecture générale du 21/12/2026 (usage par le plus grand nombre) : nouveau `Commun/Ecran.cs` (échelle = hauteur de
l'écran / 1080, entre 0,75 et 2, et une rangée par plugin pour les bandeaux du haut de l'écran).
- Bandeau des ordres de la brouette (`BrouetteOrdres`) : à l'échelle de l'écran, largeur au texte, et rangée des
  réponses aux ordres (126 px à 1080p, avant 88) : il recouvrait les annonces de la Garde-robe (86 px).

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

## Wardrobe 0.1.3 — points des invités en multijoueur

Retour de l'utilisateur du 21/12/2026 : « la collecte de points ne fonctionne pas en multijoueur ».

- Cause : les blocs terminés (`Blueprint.MorphToObject`), les dépôts de ressources (`CompoundRecepteur.AddRessource`) et
  les vagues (`_OnRemoveRaid`) ne se voient que chez l'hôte, et n'y étaient crédités qu'à la faction de l'hôte. Un invité
  ne gagnait que les aubes, les cristaux et la victoire de Conquête. Journal de l'hôte de cette partie : 109 points
  comptés normalement (55 blocs, 54 ressources).
- Nouveau `GarderobeNet.cs` : l'invité s'annonce à l'hôte (message n° 9442, vide), l'hôte répond puis lui envoie ses
  événements au plus une fois par seconde (n° 9443 : positions des blocs, unités déposées, vagues). L'invité les crédite
  avec ses propres réglages, son type de points et ses plafonds. Rien n'est envoyé à une connexion non annoncée. Le
  n° 9441 reste réservé aux apparences.
- Ressources d'un invité : le stock commun (`FactionStorage`) ne contient que les palettes du joueur local ; l'hôte lit
  donc `Recepteur.SetResourceAdded` sur les palettes de la faction de l'invité (une fois par objet et par jour).
- Les réglages de l'hôte (`Activer`, barème) ne changent rien aux points des invités. Joueurs d'une même faction : chacun
  est payé. Vagues : tous les joueurs annoncés, sauf les spectateurs.
- Hôte sans Wardrobe 0.1.3 : après 75 s, avertissement dans le journal et bandeau chez l'invité.
- Tous les joueurs doivent avoir la 0.1.3, l'hôte compris. **Non testé en jeu.**
- À observer, à deux : chez l'hôte, `réseau : la connexion n° … a la Garde-robe` puis `faction « … »` ; chez l'invité,
  `réseau : l'hôte envoie les points…`, et ses points montent quand SES Bricktrons terminent un bloc ou déposent une
  ressource, et à chaque vague repoussée ; ceux de l'hôte ne montent pas pour le travail de l'invité (factions séparées).

### Annonce « Assez de points pour débloquer »

Demande de l'utilisateur du 21/12/2026 : « Il faudrait un message pour dire que j'ai obtenu assez de points pour
débloquer une personnalisation de la garde-robe ».

- L'annonce existait (« Nouvel objet abordable », 4 s), mais elle passait inaperçue. Elle ne regardait que la voie du
  mode en cours : avec `ReserveCommune`, l'autre voie n'était jamais annoncée. Un gain de vague, de cristal ou de victoire
  arrivé juste après la remplaçait. Le texte ne disait pas quoi faire.
- `Points.SignalerAbordables` (après chaque gain, hôte ou invité) contrôle les deux voies. Elle annonce une fois chaque
  palier qui devient abordable : « Assez de points pour débloquer : Chapeau… (palier 2, voie Invasion), ouvrez la
  garde-robe ». Un palier redevenu trop cher (réserve commune dépensée dans l'autre voie) est réarmé. Rien au chargement
  des points ni avec `ToutDebloquer`.
- `Bandeau` : annonce prioritaire de 8 s. Les gains qui arrivent pendant qu'elle est affichée attendent le bandeau groupé
  suivant, au lieu de la remplacer.
- **Non testé en jeu.** À observer : la ligne `Palier N de la voie … abordable` au journal, au moment où le bandeau
  s'affiche.

Relecture générale du 21/12/2026 (usage par le plus grand nombre) : nouveau `Commun/Ecran.cs` (échelle = hauteur de
l'écran / 1080, entre 0,75 et 2, et une rangée par plugin pour les bandeaux du haut de l'écran).
- Bandeau des annonces : rangée lue dans `Commun.Ecran` (même place qu'avant, 86 px à 1080p).

## Weather 0.2.1 — orages moins bruyants

Retour de l'utilisateur du 21/12/2026 : « le son de l'orage est trop fort ».

- `MeteoSon` : tonnerre et souffle des rafales d'orage à 50 % de leur volume d'avant ; boucle de pluie de l'orage à 0,6
  au lieu de 0,9, comme la pluie simple. Le réglage `VolumeSons` (0,7) ne change pas et s'applique par-dessus.
- Non concernés : pluie simple, rafales hors orage, et tonnerre de repli (son du jeu, quand l'audio Unity ne joue pas).
- **Non testé en jeu.**

Relecture générale du 21/12/2026 (usage par le plus grand nombre) : nouveau `Commun/Ecran.cs` (échelle = hauteur de
l'écran / 1080, entre 0,75 et 2, et une rangée par plugin pour les bandeaux du haut de l'écran).
- Bandeau des annonces (`MeteoBandeau`) : police et taille à l'échelle de l'écran (16 px à 1080p), à la même place.

## Arcane 0.3.4 — icônes du kit de mage bâtisseur réduites, baguette lâchée qui disparaissait

Retour de l'utilisateur du 21/12/2026 : « les icônes du kit de mage bâtisseur sont trop grosses, il faudra les réduire ».

- Mesuré sur la capture du 20/12 (menu Fabriquer de l'autel) : cristaux du jeu 38 px de haut, portrait du mage 44 px, soit
  75 % d'une case d'environ 60 px. Les pièces de la file occupaient 56/64 de l'image, contour compris.
- `IconesMagique.MageDuJeu` : carré de 1,6 × max(w, H) au lieu de 4/3 ; le portrait occupe 63 % de la case.
- `IconesMagique.Reduire` : baguette, cape et chapeau dessinés à 70 % autour du centre (40/64 avec le contour, 63 %).
- Retour du même jour : « l'icône du cristal purifié dans la fournaise magique doit être réduite un peu ». Nouvelle icône
  `purifieRecette` (`IconesMagique.PurifieRecette`) : la même image à 85 %, utilisée par la seule recette
  `CsrRecipeCristal` (superposition des recettes). La liste des ressources et le survol gardent `purifie`, inchangée.
- **Non testé en jeu.**

Retour de l'utilisateur du 21/12/2026 : « la baguette du mage bâtisseur a disparu lors d'une demande de déséquipement ».

- Journal de cette partie : le mage reçoit une épée (équipement de soldat) ; le jeu lâche alors les pièces du kit
  (`DropUnrelatedTools`, aucune ligne de rangement du mod). Relevé suivant : cape et chapeau au sol vers y = 134, baguette
  à y = 86 ; 20 s plus tard, cape et chapeau sont rangés au râtelier, la baguette n'apparaît plus jamais. Elle a très
  probablement traversé le terrain puis été détruite (déduction, non prouvée).
- `PiecesEgarees.Chutes` (hôte, toutes les 0,5 s) : chaque pièce retient son dernier endroit sûr (porteur, râtelier, ou
  premier relevé au sol) ; une pièce au sol plus de 4 m en dessous **et** plus d'1 m sous le sol à cet endroit (premier
  obstacle fixe trouvé par un rayon vers le bas) est arrêtée (`isKinematic`) et reposée sur ce sol (sans sol : à
  l'endroit sûr), où le relevé habituel la range au râtelier. Relecture : une chute normale (mur démoli, porteur tombé)
  n'est plus reprise, la pièce ne reste plus figée en l'air. Une pièce détruite est désormais signalée dans le journal.
- La baguette déjà perdue se refabrique seule à l'autel. **Non testé en jeu.**
- À observer : équiper un mage d'une arme de soldat ; ses trois pièces finissent au râtelier ; journal `[Mage] pièce …
  passée sous le sol … reposée` si une pièce passe sous le terrain.
- À vérifier en multijoueur : l'invité voit-il la pièce reposée (position des objets physiques envoyée à l'arrêt) ?

Retour de l'utilisateur du 21/12/2026 : « le mage batisseur coupe des trons sans hache ».

- Journal Thunderstore de cette partie : Spencer, mage, tourne autour de « ChoppingBlock (1) » (il en fait voler les
  planches). Le billot est un atelier (`CraftingStation`, recette `Recipe.Planks`) : son travail ne passe par aucun
  `Goal.IsMatchFor` et échappait aux refus du mage (`TreeGoal` et `TransformGoal` sont déjà refusés). Le mage y
  travaillait avec l'animation de la hache, ses outils de travailleur étant cachés (`OutilsCaches`).
- Postfix `CraftingStation.CanWork` (`AtelierPostfix`, priorité basse) : faux pour un mage, quel que soit `Specialise`.
  `DecideWhatToDo` → `HasWorkFor` ne lui proposent plus le travail à l'atelier (billot, forge, métier à tisser…) ;
  apporter les ingrédients et ranger la production restent permis. Description de `Specialise` complétée.
- Relecture : chaque ordre de l'atelier inscrit l'ouvrier comme opérateur (`CraftingStation.Hire`) et `HasRoomFor`
  n'admet que lui ; un mage qui avait apporté les troncs bloquait donc le billot pour tous. Postfix
  `CraftingStation.HasRoomFor` (`AtelierPlacePostfix`) : un ouvrier ordinaire peut remplacer un mage opérateur (son
  `Hire` congédie le mage sans annuler ses ordres en cours).
- **Non testé en jeu.** À observer : un mage près d'un billot chargé de troncs ne s'y met plus ; un ouvrier prend la
  place ; un mage sans chantier qui apporte des troncs au billot ne reste pas assigné au billot, un ouvrier fait ensuite
  les planches.

Retour de l'utilisateur du 21/12/2026 : « Il arrive pas mal de fois où les bricktrons devraient utiliser le portail et ils
préfèrent y aller à pied ».

- Cause : le calcul de chemin du jeu comptait toute la distance entre les deux portails comme une marche, et son estimation
  fonçait vers le but sans voir un portail situé dans une autre direction (détail dans Smarter Bricktrons 0.43.2).
- Nouveau réglage `[Portails] PortailCoutTrajet` (3 cases de marche ; -1 = calcul d'avant) donné au calcul de chemin par
  `Portail.Source.CoutTrajet` ; le poids du lien (30) ne change pas. Demande Smarter Bricktrons 0.43.2
  (`BepInDependency` et manifeste).
- **Non testé en jeu.** À observer : les Bricktrons prennent le portail quand il raccourcit le trajet, y compris pour leurs
  tâches autonomes ; ils ne font pas de détour par un portail pour un trajet court ; `PortailCoutTrajet = -1` redonne
  l'ancien comportement.

Relecture générale du 21/12/2026 (usage par le plus grand nombre) : nouveau `Commun/Ecran.cs` (échelle = hauteur de
l'écran / 1080, entre 0,75 et 2, et une rangée par plugin pour les bandeaux du haut de l'écran).
- Bandeau des messages du portail (`PortailOrdre`) : à l'échelle de l'écran, largeur au texte, et rangée des réponses
  aux ordres (126 px à 1080p) : il était à la même place que les annonces de la Météo (48 px) et les recouvrait.

## Complete Pack 0.3.5 — Smarter Bricktrons 0.43.2, Wardrobe 0.1.3, Arcane 0.3.4, Logistics 0.2.3, Performance 0.11.0, Weather 0.2.1

- Dépendances `KiwiSavage-CastleStoryRework_SmarterBricktrons-0.43.2`, `KiwiSavage-CastleStoryRework_Wardrobe-0.1.3`, `KiwiSavage-CastleStoryRework_Arcane-0.3.4`,
  `KiwiSavage-CastleStoryRework_Logistics-0.2.3`, `KiwiSavage-CastleStoryRework_Performance-0.11.0` et `KiwiSavage-CastleStoryRework_Weather-0.2.1`, tableau du README, liens de la source du ConfigManager au tag
  `pack-v0.3.5`.

## Logistics 0.2.2 — « Tenir sa position » respecté par les brouettes et les wagons, déséquipement d'un porteur de trousse

Retour de l'utilisateur du 20/12/2026 : « en demandant de ne pas bouger à côté d'une brouette, il a foncé dessus ».

- Cause : un Bricktron en « Tenir sa position » (`Toggle_Hold_Position`, `Labor.Autonomy == AutonomyStatus.HoldingPosition`)
  garde le projet d'inactivité (`IdleProject`). `Brouette.Dispo` ne regardait que ce projet (et `OrdreJoueur`, les mains
  vides, l'action en cours) : il le jugeait libre, et `TenterVidage` → `Vider` l'envoyait à la brouette par
  `Deplacer.MoveTo` (`DirectOrderProject.AddMoveToGoal`, source `User`). `Labor.SendOrder` exécute un tel ordre comme un
  ordre du joueur (`Autonomy = Autonomy.OnPlayerOrder`, `LeaveOperation`). Même trou dans `Deplacer.Order` (déplacement
  demandé à la roue), `TryReturn` (retour d'une brouette à sa place) et, en version d'essai, `Wagon.Choisir`.
- `Brouette.TientPosition(l, préfixe)` (test `Ouvriers.TientPosition` de l'IA 0.43.1, d'où la dépendance minimale
  0.43.1 dans `[BepInDependency]` et le manifest) : consulté par `Dispo` (vidage par son ouvrier ou par un ouvrier
  libre), `Deplacer.Order`, `TryReturn` et `Wagon.Choisir`. Une ligne de journal par Bricktron :
  `[Brouette] <nom> tient sa position : ignoré.` (`[Rails]` pour les wagons).
- Ordre donné pendant qu'il tient déjà la brouette (vidage, déplacement, poussée) : `PlusOuvrier` la pose et la libère
  (« tient sa position »), sans relancer d'ordre de marche (`TickVidage`, `TickDechargement`, `TickOrder` s'arrêtent là)
  ni `Restore` (le `Hire` de son ancien travail lui ferait quitter sa position). Wagon : `PousseurValide` le libère.
- Relecture : s'il marchait déjà sur notre ordre (`VaVider`, `VaChercher`, pousseur de wagon), sa marche est annulée.
  `SendOrderPrefix` retient la dernière tâche donnée sous `OrdreInterne` (`_marches`) ; `AnnulerMarche` la retire si
  elle est encore en attente (`PendingTask`) ou, si elle est en cours, déclenche `TaskCancelled` comme le jeu le fait
  pour une nouvelle instruction (`BaseLabor`), sans ordre `User` (qui changerait son autonomie) ni `AbortWorkSignal`
  (qui annulerait tout son travail). Ligne `tient sa position : sa marche est annulée.` Appelé par `PlusOuvrier` et
  `Wagon.Liberer`.
- Relecture : `BestPostfix` ne propose ni n'attribue plus de brouette à un ouvrier qui tient sa position
  (`Ouvriers.Indisponible`) ; le test qui écrit dans le journal vient après les tests de distance et de candidature
  (`TryReturn`, `Deplacer.Order`, `Dispo`, `Wagon.Choisir`) ; journal tenu à part pour `[Brouette]` et `[Rails]`, et
  l'identifiant est oublié quand il quitte ce mode (un nouveau « Tenir sa position » est de nouveau journalisé).
- Inchangé : un ordre que le joueur donne lui-même à ce Bricktron (clic contextuel, râtelier…) suit le jeu d'origine ;
  « Attendre les ordres » n'est pas concerné (seul `HoldingPosition` est testé).
- Revue des autres choix automatiques : les râteliers et palettes de l'IA (`Rateliers`, `Palettes`) passent par
  `IdleProject._GetInstruction`, que le jeu n'interroge que selon `Autonomy.TakeOrdersFromIdleProject`
  (`Labor.RefreshAvailableProjects`), avec la source `Project` ; les postfixes de râtelier d'`OutilsAmeliores`,
  `MageBatisseur` et `RatelierMage` modifient une action contextuelle proposée par le jeu ; Agriculture ne choisit pas
  d'ouvrier. Rien d'autre à corriger.
- À observer en jeu : un ouvrier en « Tenir sa position » à côté d'une brouette chargée ne bouge plus, un autre ouvrier
  libre vient la vider ; la ligne `tient sa position : ignoré` apparaît une fois pour lui ; « Tenir sa position » donné
  à un ouvrier qui pousse ou vide une brouette : elle est posée sur place, il ne repart pas ; donné pendant qu'il marche
  vers le stockage ou vers une brouette à déplacer : il s'arrête (ligne `sa marche est annulée`), la brouette est
  libérée et il reste en « Tenir sa position » ; repassé en autonomie puis remis en « Tenir sa position » : la ligne
  `ignoré` réapparaît.

Retour de l'utilisateur du 20/12/2026 : « ils n'obéissent pas tout de suite (j'ai dû appuyer 3 fois) » pour se
déséquiper (cause et preuve : entrée Arcane 0.3.3).

- `OuvrierTrousseSeule` : le filtre « seule la trousse va au râtelier » (`PlaceTroussePrefix`, `RangementPrefix` →
  `DepotOutilPrefix`) ne vaut plus que pour un ouvrier qui ne porte pas d'autre équipement rangeable
  (`PorteEquipementSoldat`). Avec le correctif d'Arcane, un porteur du kit du mage avec une trousse est compté comme
  ouvrier : le filtre lui aurait fait garder ses pièces du kit, et les deux préfixes de `Recepteur.HasRoomForAllOf`
  (Logistics, trousse seule ; Arcane, pièces du kit) se seraient contredits.
- Journal, au plus une ligne par Bricktron et par ordre (un ordre de groupe ne fait pas de rafale), répétitions tues
  puis comptées : `[Outils] ordre de la roue « ranger au râtelier » pour …` / `ordre de la roue « déséquiper » …` pour
  un ouvrier porteur de trousse (la ligne « a reçu l'ordre » qui suit se tait alors) ; `[Outils] … a reçu l'ordre de
  ranger son équipement sur « … » (trousse palier N, métier X (ouvrier : trousse seule), place pour l'équipement :
  oui/non, pour la trousse : oui/non ; contenu du râtelier : [description lisible])` pour le clic droit et les soldats ;
  rien pour un porteur d'une pièce du kit du mage, dont Arcane écrit la ligne `[Mage]` (marque `CsrMarqueMage` cherchée
  par son nom, sans dépendance à Arcane). Nouveau : `… arrive au râtelier « … » mais le jeu refuse son équipement` pour
  un porteur qui n'est pas ouvrier (refus jusqu'ici muet ; ses notes ont leur propre dictionnaire). Les refus d'un
  ouvrier gardent leurs lignes (`ne peut pas reposer sa trousse`, `n'a pas pu reposer sa trousse`).
- À observer : un ouvrier avec la trousse seule la repose dès le premier ordre (roue ou clic droit), ses outils
  d'ouvrier restent dans son sac ; un ouvrier avec la trousse et le kit du mage range le kit au râtelier, la trousse
  aussi s'il reste de la place. Si un ordre n'aboutit pas, la ligne de refus en donne la raison.
- Second retour du 20/12/2026 : « le reste a l'air bon, à part le bug pour déséquiper tout le monde, qui demande
  toujours d'appuyer plusieurs fois » (un Bricktron seul obéit du premier coup, une sélection entière non).
  Cause (code décompilé, jeu d'origine) : la roue (`Instructions`, « Action_UnequipToolIntoRackContent » →
  `ForSubjectsOnTarget`, la commande étant déjà rejouée pour chaque sujet par `Instructions.Act` : N envois à chacun des
  N sélectionnés) et le clic droit groupé (`UNetContextualCmd.CmdBatchedContextualActionGameObject` → `ContextualAction`
  → `ToolRack.GetContextualActionFor` pour chacun) envoient tous les Bricktrons vers le râtelier visé, et
  `ToolNode.StoreToolsIn` ne teste la place (`HasRoomForEquipmentOf`) qu'à l'arrivée. Un râtelier tient 4 objets
  (`TOOLRACK_CAPACITY`) et devient exclusif à la classe de son premier objet (`RefreshExclusivity`) : le premier arrivé
  le remplit ou le réserve, les suivants échouent sans bruit (`StorageBecameFull`) et gardent leur équipement. Le
  journal de la partie ne contenait aucun essai de groupe : cause établie par lecture du code, pas par une trace.
- Correctif (`OutilsAmeliores`, section « ordre de groupe vers un râtelier plein ») : l'ordre du joueur est noté par
  Bricktron (roue : `CmdUnequipIntoRack` ; clic droit : nouveau préfixe de `ContextualActor.SendOrder`, que le survol
  ne traverse pas), valable 120 s. À l'arrivée (`RenvoiPrefix` sur `StoreToolsIn`), un Bricktron qui trouve le
  râtelier sans place est renvoyé au Tick suivant (pas d'ordre donné pendant la tâche qui échoue) vers le râtelier le
  plus proche de sa faction qui a la place (`Labor.BestToolRackToStore`, test du jeu `CanStoreToolOnRack`), au plus
  4 renvois par ordre. Soldats, archers et porteurs de trousse ; un porteur d'une pièce du kit du mage est laissé à
  Arcane (même correctif).
- Relecture du correctif :
  - `RenvoiPrefix`/`RenvoiPostfix` passent dans la classe imbriquée `OutilsAmeliores.Renvoi` : HarmonyX range
    `__state` par classe patchante, et ceux de `RangementPrefix`/`RangementPostfix` (même méthode `StoreToolsIn`) étaient
    écrasés (trousse non reposée, `_rangeur` pas remis à null, fausse ligne « a reposé sa trousse (palier 5) »). Aucune
    autre paire de patchs d'une même classe sur une même méthode ne déclare `__state` dans les mods de ce cycle.
  - Plusieurs refusés renvoyés vers le même râtelier (`BestToolRackToStore` ne réserve rien) : chaque renvoi promet ses
    places au râtelier choisi (trousse seule d'un ouvrier : 1 ; kit de soldat : 3) jusqu'à son arrivée ; un râtelier
    déjà promis n'est repris que s'il lui reste la place sur 4 après les promesses, sinon le râtelier le plus proche de
    la faction qui accepte l'équipement (`CanStoreToolOnRack`) et a la place.
  - La note d'ordre du joueur est consommée à l'arrivée à un râtelier qui a la place (rangement réussi ou non) et
    effacée par tout autre ordre du clic droit (`ContextualActor.SendOrder`) : une boucle de rangement automatique
    (`ToolNode.GoStoreTools`) n'est renvoyée que si elle tombe dans les 120 s d'un ordre du joueur que le Bricktron n'a
    pas encore mené à un râtelier et qu'aucun autre clic droit n'a remplacé (un ordre de la roue autre que « ranger au
    râtelier » n'efface pas la note).
  - Notes vidées au changement de scène ; un Bricktron n'est mis qu'une fois dans la liste des renvois en attente ;
    ligne de l'ordre protégée contre un métier absent.
- Relecture du même code : un ordre avec valeur (`OrderPackage<Labor, GameObject>`) ne remplit que `InstructionValue`,
  jamais `Instruction` ; les tests `ReferenceEquals(__result.Instruction, …)` de `RangerTroussePostfix` ne
  reconnaissaient aucun ordre. Nouveau test `EstOrdre` : la proposition « prendre le kit complet »
  (`GoEquipRackContent`) n'est plus notée comme un refus ; `GoStoreInto` reste remplacé par `GoStoreInRack`, comme
  c'était le cas de fait.
- Journal, une ligne par Bricktron (répétitions de la roue tues 1 s) : `[Outils] ordre du joueur (roue « ranger au
  râtelier » | clic droit) reçu par <nom> : ranger son équipement sur « … » (métier X, place à l'ordre : oui/non)` pour
  un soldat sans trousse (les porteurs de trousse gardent leurs lignes) ; `[Outils] <nom> a rangé son équipement dans
  « … » (ordre du joueur)` ; `[Outils] ordre de groupe : « … » n'a plus la place pour <nom> (<état>) ; renvoyé vers « … »
  (renvoi n/4, k place(s) promise(s))` ; `[Outils] ordre de groupe refusé pour <nom> : « … » n'a plus la place (<état>)
  et aucun autre râtelier de la faction n'a la place (renvois en route compris) ; il garde son équipement`.
- À observer : sélectionner 4 à 6 Bricktrons équipés (soldats, porteurs de trousse) et les envoyer d'un seul ordre vers
  un même râtelier, avec d'autres râteliers vides à proximité : un seul ordre doit suffire, ceux qui trouvent le premier
  râtelier plein repartent vers un autre (ligne `renvoyé vers`), et pas tous vers le même : un râtelier ne reçoit
  pas plus de renvois que ses 4 places (un kit de soldat compte 3, une trousse 1). C'est vrai à l'intérieur de chaque
  plugin : les promesses de Logistics et celles d'Arcane (kits du mage) ne sont pas partagées, un râtelier visé par les
  deux à la fois peut donc recevoir un renvoi de trop (refusé à l'arrivée, puis renvoyé à nouveau). Un ouvrier porteur de trousse envoyé seul
  repose bien sa trousse (ligne « a reposé sa trousse (palier 1 ou 2) », jamais « palier 5 » ou « palier 6 »).
- Troisième retour du 21/12/2026 : le correctif ne marche pas. Dans le journal, seul un mage a reçu l'ordre
  (`[Mage] déséquiper : … a reçu l'ordre`), un autre mage rien, aucune ligne de roue, d'ordre du joueur ni de renvoi.
  Le joueur ne passe ni par la roue ni par le clic droit : il appuie sur **X**, « Retour au travail »
  (`userconfigs.lua`, `command_BackToWork` → `GameMenu.lua`, `UIGame.BackToWork()`), un trajet que le correctif ne
  touchait pas. Trajet relevé dans l'IL (jeu d'origine) :
  - client, `UIGameObserver.lua_BackToWork` : parcourt `UIGameObserver.bricktrons.CheckCreation()`, c'est-à-dire
    **tous** les Bricktrons du joueur (pas la sélection), et n'appelle `DirectOrderProject.AddBackToworkGoal`
    (`AssignToIdle`, puis `CallCmdAddBackToWorkGoal`) que si `labor.Profession.OccupationType != Builder` (IL_0032,
    `brfalse`) ;
  - hôte, `UNetProjectCmd.CmdAddBackToWorkGoal` : `Order.AboutTools.StoreWeapons` (« GoStoreWeapons ») →
    `ToolNode.GoStoreTools(labor, accessoire)`, qui rend `Node.Empty` si le métier est Builder (lambda `m__11`), sinon
    boucle sur `Labor.BestToolRackToStore` puis `GoStoreToolsInRack` (un échec à un râtelier plein relance la recherche).
  - Cause probable : un Bricktron dont le métier est Builder est exclu deux fois. C'est le cas du mage bâtisseur (Arcane
    rend Builder le métier d'un porteur du kit) et de l'ouvrier porteur de trousse : X ne les déséquipe jamais. À
    confirmer par le diagnostic ci-dessous.
- Diagnostic temporaire (`OutilsGroupe.cs`, classe `OutilsAmeliores.Groupe`, à retirer après correctif), lignes
  `[Outils] groupe :`, une par appui ou par ordre de groupe (jamais de rafale), noms limités à 24 par ligne :
  - `touche X (Retour au travail) : N Bricktron(s) du joueur parcourus … Ordre « GoStoreWeapons » envoyé à K : <nom
    (métier, équipement)> ; … Exclus par le jeu car métier Builder alors qu'ils portent un équipement : M : … Ouvriers
    sans rien à ranger, exclus aussi : V.` (client, préfixe de `lua_BackToWork`) ;
  - `touche X, côté hôte : K ordre(s) « GoStoreWeapons » reçu(s) : <nom> : part vers « … » | rien : métier Builder à
    l'exécution, GoStoreTools rend Node.Empty | aucun râtelier de la faction n'a la place | GoStoreTools pas appelé`
    (préfixes de `CmdAddBackToWorkGoal` et `GoStoreTools`, ligne écrite 2 s après le premier ordre) ;
  - `clic droit groupé : N sujet(s) sur « … » : <nom> : <instruction> → « cible » | aucune action (null) | aucun acteur
    (métier X : Resolve lèvera NullReferenceException) | exclu (affiliation)`, avec `(INTERROMPU …)` si la boucle du
    jeu s'arrête sur une exception (`ContextualAction` ne crée pas d'acteur pour Magitron, Unassigned, Crawler) ;
  - `roue « ranger au râtelier » : N ordre(s) vers « … » : …` (ordres de `CmdUnequipIntoRack` regroupés sur 1 s) ;
  - `GoStoreToolsInRack : <nom (métier, équipement)> → « … » (place : oui/non)` pour tout ordre exécuté, sans filtre
    (ouvriers sans trousse et mages compris), au plus une ligne toutes les 3 s par Bricktron.
- À observer : appuyer sur X avec des soldats, des mages bâtisseurs équipés et des ouvriers porteurs de trousse ; la
  ligne `touche X` doit lister les mages et porteurs de trousse parmi les exclus (métier Builder) ; la ligne côté hôte
  dit ce que chaque soldat fait de l'ordre. Faire aussi un clic droit groupé sur un râtelier pour comparer.
- Clôture du 21/12/2026 : la touche X est corrigée par Smarter Bricktrons 0.43.1 (`RetourTravail.cs`) et validée en
  jeu le 21/12/2026 (journal « 5 ordre(s) renvoyé(s) après le calcul des régions de l'IA », un seul appui suffit). Le
  bogue venait du premier calcul des régions de l'IA après le chargement, pas de l'exclusion des métiers Builder
  soupçonnée plus haut (celle-ci est le comportement voulu du jeu : X ne concerne que les soldats).
- Diagnostic temporaire retiré : `OutilsGroupe.cs` supprimé, ses trois appels dans `OutilsAmeliores` aussi (classe
  redevenue non `partial`) ; plus aucune ligne `[Outils] groupe :`. Défaut du jeu d'origine qu'il a montré, **non
  corrigé** dans ce cycle : au clic droit groupé, `ContextualAction` ne crée pas d'acteur pour un Magitron, un
  Bricktron sans métier (Unassigned) ou un Crawler de la sélection ; `Resolve` lève alors NullReferenceException, qui
  interrompt la boucle de `UNetContextualCmd.CmdBatchedContextualActionGameObject` : les sujets suivants ne reçoivent
  pas l'ordre.
- Relecture du renvoi au râtelier plein, mineurs corrigés :
  - promesse orpheline : un Bricktron mort (`Locomotion4.IsDead`) ou détruit en route gardait ses places promises
    jusqu'à 120 s ; elles ne comptent plus (`Perdu`, test dans `PlacesPromises`), et sa note est retirée au renvoi
    suivant (`OublierPerdus`, liste réutilisée, pas d'allocation) ;
  - la raison du refus (`EtatTrousse`) est calculée avant les trois `Add` : une exception ne désaligne plus les listes
    du rapport ;
  - un ouvrier porteur de trousse refusé à un râtelier plein et renvoyé n'écrit plus « ordre annulé, il garde sa
    trousse » (ligne fausse, puisqu'il repart) : la ligne du renvoi (« renvoyé vers » ou « refusé ») dit la suite.
- À observer : clic droit groupé ou roue vers un râtelier plein avec un ouvrier porteur de trousse : une ligne
  « renvoyé vers », pas de « il garde sa trousse » juste avant ; aucune ligne `[Outils] groupe :`.

## Smarter Bricktrons 0.43.1 — point d'extension `Ouvriers.TientPosition`, matériaux variantes (Fabrique), touche X juste après le chargement

- `Ouvriers.TientPosition(Labor)` : vrai pour un Bricktron en « Tenir sa position » (`AutonomyStatus` est une classe à
  instances statiques, pas une énumération : comparaison par référence avec `AutonomyStatus.HoldingPosition`, comme le
  jeu). `Ouvriers.Indisponible(Labor)` = `TientPosition || EstExclu`, à consulter avant de choisir un ouvrier pour un
  travail automatique d'un plugin. Gardé à part d'`EstExclu` : un ouvrier qui tient sa position reste ouvrier
  (`EstExclu` sert aussi aux outils améliorés de Logistics et au rangement dans la brouette, qui n'ont pas à changer).
- `TientPosition` ne change pas le comportement de l'IA seule ; utilisé par Logistics 0.2.2.
- **Touche X (« Retour au travail ») à presser plusieurs fois après le chargement** (retour en jeu : les soldats ne
  rangeaient leur équipement qu'au deuxième ou troisième appui). Cause, dans le jeu d'origine : X envoie
  `UNetProjectCmd.CmdAddBackToWorkGoal` → `Order.AboutTools.StoreWeapons` (origine `DecisionSource.User`), dont le nœud
  `ToolNode.GoStoreTools` appelle `Labor.BestToolRackToStore` ; si le râtelier est null, `Node.FailWork<CouldNotFindStorageForInventory>`
  est rattrapé par `Catch<CouldNotFindStorageForInventory>(Node.Fail)` : l'ordre échoue, sans nouvel essai (IL lu).
  Le choix passe par `Knowledge.ReacheableObjectsFromWithKey`, qui ne voit que les objets de `KnowledgeUpdater.RegionsOf` ;
  ce dictionnaire reste vide tant que `KnowledgeDisjointRegionsFinder` n'a pas terminé son premier passage incrémental
  après le chargement (budget `KnowledgeUpdaterSearchPathBudget` par image, des dizaines de secondes). Journal du test :
  premiers appuis avec les six râteliers « accessible NON » pendant que le calcul tournait encore (« régions de l'IA :
  274 étape(s) »), puis appui réussi juste après la première ligne « [Liens] régions de l'IA ». Aucun code des plugins
  ne vide `RegionsOf` (l'attente réactive ne fait que raccourcir l'intervalle entre deux passages).
  Correctif (`RetourTravail.cs`, hôte) : préfixe sur `ToolNode.GoStoreTools` (ordre armé 30 s, ouvriers Builder exclus
  comme dans le jeu : X ne concerne que les soldats) et postfix sur `Labor.BestToolRackToStore` ; un échec pour un
  soldat que `Knowledge.KnowsAbout` ne connaît pas encore (aucune région) est mis de côté, et l'ordre est renvoyé une
  seule fois, même origine, dès que Knowledge le connaît (vérifié à chaque image, liste vide = rien à faire). Après
  relecture : préfixe sur `BaseLabor.SendOrder` (appelé par `Labor.SendOrder`) qui retire le suivi si le soldat reçoit
  un ordre d'une autre instruction que `Order.AboutTools.StoreWeapons` (comparaison par référence avec
  `OrderPackage<Labor>.Instruction` de `Task.InitialPackage`), pour que le renvoi n'écrase jamais un ordre plus récent
  du joueur (attaque, patrouille, déplacement…) ; un ordre renvoyé qui échoue encore n'est pas remis de côté (pas de
  boucle), mais un nouvel appui du joueur sur X réarme le suivi et efface un échec déjà mis de côté ; un râtelier
  trouvé retire aussitôt le suivi. Réglage
  `Rangement.RenvoiRetourAuTravailSecondes` (60 ; 0 = jeu d'origine) : abandon passé ce délai. Un vrai manque de place
  (soldat connu) n'est pas renvoyé. Journal, au plus une ligne toutes les 2 s : « [Râteliers] retour au travail : N
  ordre(s) sans râtelier car les régions de l'IA ne connaissent pas encore le soldat… », puis « … N ordre(s) renvoyé(s)
  après le calcul des régions de l'IA (attente X s au plus) », « … abandonné(s) » ou « … N renvoi(s) annulé(s) : le
  soldat a reçu un autre ordre entre-temps ». Le diagnostic « ne trouve pas de
  râtelier » donne maintenant l'état des régions (nombre d'objets rangés, Bricktron connu oui/NON), pour séparer ce cas
  d'une exclusion (`knowledgeExcluder`). À observer en jeu : X pressé une seule fois dès le chargement suffit, les
  soldats partent au râtelier quelques secondes plus tard. **Validé en jeu le 21/12/2026 (un seul appui sur X
  suffit)** : journal « 5 ordre(s) renvoyé(s) après le calcul des régions de l'IA ».
- `Fabrique.MateriauVariante(source, teinte, lueur)` (lot A de `docs/design/apparence-outils-sacs.md`, #65) : copie
  teintée d'un matériau, faite une fois et gardée en cache (clé : matériau source + teinte et lueur arrondies au
  centième). Teinte par la première couleur présente (`_Color`, `_BaseColor`, `_Tint`, `_DiffuseColor`) ; sinon copie
  de la première texture remplie (`_MainTex`, puis les noms des nœuds Shader Forge `_Diffuse`, `_Albedo`,
  `_MainTexture`, `_Texture`) multipliée par la teinte sur la carte
  graphique (copie exacte par `Graphics.Blit`, puis multiplication de la seule couleur par `Hidden/Internal-Colored`
  en mélange `DstColor`/`Zero`, alpha de la copie conservé ; `Sprites/Default` et `UI/Default`, essayés à la relecture,
  prémultipliaient la couleur par l'alpha ; ligne d'avertissement si le shader manque, et `CheminTeinte` dit alors
  « pas de teinte possible » ; pixel central de la source et de la copie journalisé ; sous Direct3D 9 une teinte qui
  éclaircit, comme celle du sac, reste sans effet sur ce seul chemin ; matériau sans teinte possible : la source sert
  telle quelle, sans copie ; `ReadPixels` et `Apply(true, true)`, qui libère la copie côté processeur : aucun tableau de pixels
  managé ; 2048 px au plus, durée journalisée, un seul essai par texture). Shaders listés dans
  `Fabrique.ShadersCopieTexture` (vide par défaut) envoyés vers la copie de texture même s'ils ont `_Color` ;
  `Fabrique.CheminTeinte(Material)` dit le chemin pris. Lueur
  par `_EmissionColor` (mot-clé `_EMISSION`) ou, à défaut, `_FalloffColor` (liseré, jamais utilisé pour la teinte). Une ligne par matériau source dit la voie
  prise (« teinte par _Color », « par copie de la texture », « aucune teinte possible ») ; en cas d'erreur, le matériau
  d'origine est rendu. Unity 5.6 ne sait pas énumérer les propriétés d'un shader : une liste de propriétés connues est
  testée par `HasProperty`.
- `Fabrique.DecrireMateriaux(GameObject)` : description d'une ligne de chaque rendu d'un modèle (maillage, matériaux,
  shader, propriétés de couleur présentes et leur valeur, chaque propriété de texture présente avec le nom, la taille
  et la lisibilité de sa texture, autres propriétés connues, « aucune propriété connue » sinon, mots-clés) et verdict
  sur la teinte possible. Premier essai en jeu : les outils, le sac et la corde du jeu utilisent tous
  « Shader Forge/FalloffBumpDiffuse », dont le relevé ne voyait que `_FalloffColor` (aucune `_MainTex`) ; les
  propriétés de ce shader, lues dans les données du jeu, sont `_Diffuse` (texture), `_Normals` et `_FalloffColor` :
  `_Diffuse` est maintenant cherchée. Utilisés par Wardrobe 0.1.2 (socle des variantes d'outils et de sacs) ; rien ne
  change pour l'IA seule.

## Wardrobe 0.1.2 — fenêtre de la garde-robe, bouton « Il manque N points », chapeaux d'Halloween en casque, « Tout retirer (tous) », paliers par mode, socle des variantes d'outils et de sacs

Décisions de l'utilisateur du 20/12 sur les questions de #43 : « bouton grisé » et « en casque ».

- `GarderobeRoue` : le bouton « Débloquer » était déjà grisé par sa condition (`Condition_CsrGarderobe_Abordable`, clé
  `accept` de `PieContenu.GetButtonData`) ; son titre disait encore « Débloquer le palier N (prix) ». Il affiche
  maintenant « Il manque N points » (texte prévu par la fiche), l'infobulle gardant le palier, son prix et son contenu.
- `Apparence.CacherTete` : sous la citrouille, l'œil géant et la tête d'extraterrestre (`Chapeau.Replie`), le maillage de
  la prise de tête passe en `ShadowCastingMode.ShadowsOnly` (ombre gardée, maillage invisible). Le brouillard de guerre
  (`GripSocket.AdjustFactionVision`) ne touche qu'à `Renderer.enabled` : pas de conflit. Le réglage d'origine est remis
  quand le chapeau change, est caché (casque de métier, brouillard), quand la garde-robe est coupée et avant que la
  réserve d'objets reprenne le Bricktron (`Supprimer`). Jamais appliqué au `SkinnedMeshRenderer` du corps entier.
- Points à observer : la tête ne dépasse plus des trois chapeaux, et réapparaît dès qu'on change de chapeau ou que le
  Bricktron devient chevalier ; le titre du bouton « Débloquer » suit le total de points.

- `BoutonTitre` (retours du 20/12 : « à la place du rouage, l'icône du mod, le cintre et le pantalon en noir » ; capture du
  menu Options en partie, où le bouton s'affichait en grand titre) :
  - `RemplacerIcone` : toute `Image` de la copie autre que le fond du bouton reçoit `Ressources.Silhouette("garderobe_64")`
    (couleurs au noir, transparence gardée, faite une fois) ; la ligne « Bouton « Garde-robe » ajouté » nomme l'image remplacée ;
  - `EstEntete` : le titre de colonne (`Reskin_HeaderLabel`, libellé `##mainmenu_options` en tête de « Left: Options ») a
    un `Button`, il était pris pour modèle ; il est maintenant exclu, le modèle est un vrai bouton (Réglages, Contrôles).
- À observer : icône noire dans chaque colonne (titre, Jouer, menu Échap, Options), bouton d'Options en jeu de la même
  allure que « Réglages » (son sous-titre et sa flèche, s'il en a, seront ceux du modèle).

### Fenêtre de la garde-robe (fiche V2, `docs/design/personnalisation-bricktrons.md`, critères 20 à 38)

Décisions de l'utilisateur : trois boutons d'ouverture (QV2-1), pause en solo (QV2-2), second clic de confirmation
(QV2-3), sacs de bonbons au palier 4 (QV2-4).

- `GarderobeFenetre` (nouveau) : fenêtre IMGUI centrée (900 × 760 au plus, échelle hauteur/1080 bornée à 0,75–2) :
  total de points, prochain palier et barre de progression, six cartes (débloqué / prochain abordable / prochain trop
  cher / verrouillé), miniatures avec infobulle, pastilles des 12 teintes et trois prénoms d'exemple au palier 1,
  bouton « Débloquer » puis « Confirmer (-prix) » pendant 5 s (`ConfirmerDeblocage`), « Il manque N points »,
  « Débloquez d'abord le palier N ». Le déblocage passe par `Points.Debloquer` (même message au bandeau et même ligne
  de journal que la roue). Textes refaits seulement quand le total, les prix, la langue ou la confirmation changent :
  pas d'allocation par image.
- Ouverture : (1) bouton « Garde-robe » dans le menu de la roue dentée du HUD, après « Muet » (`GameMenu.lua`,
  superposition, fonctions `CsrGarderobeOuvrir` / `CsrGarderobeBoutons` publiées par `Sources`) ; (2) bouton IMGUI en
  bas au centre du menu Échap du jeu (prefab C#, pas de Lua) : il ferme le menu (`InputModeController.ToggleMainMenu`)
  puis ouvre la fenêtre ; (3) bouton IMGUI en bas à gauche de l'écran titre : `TitleMenu.lua` n'est jamais chargé
  (`BackgroundMenu.lua` appelle `dofile("TestTitleMenu.lua")`, fichier absent), d'où l'IMGUI. Écran titre = pas de
  niveau prêt et ni `GameSignals.LoadingStarted` ni `LoadingGame` reçus (ces signaux sont remis à zéro au changement de
  scène). Réglages `BoutonEcranTitre` et `BoutonEnPartie`.
- Modale : voile noir à 55 %, clics et molette consommés ; canevas uGUI transparent (ordre 32000) au-dessus de
  l'interface du jeu pour arrêter ses clics et ceux du monde ; en partie, contexte de commandes « menu »
  (`InputModeController.ChangeInputToMenu`, comme le menu du jeu) ; préfixe Harmony sur `InputModeController.Update`
  (Échap, pause, modes) muet tant que la fenêtre est ouverte et jusqu'au relâchement d'Échap. Échap ferme la fenêtre
  seulement ; si le menu du jeu s'ouvre quand même à cause de cet Échap, il est refermé une fois. Fermeture automatique au
  changement de niveau, au retour au titre, au lancement d'une partie, si `Activer` passe à false ou si le menu du jeu
  s'ouvre par-dessus (F10).
- Pause (`PauseFenetre`, vrai par défaut) : la pause du jeu (`InputModeController.TogglePause`, celle du bouton du HUD),
  en solo seulement (jamais en multijoueur, que la fonction du jeu refuse aussi), retirée à la fermeture si c'est la
  fenêtre qui l'a mise et que le jeu est toujours en pause.
- `Miniatures` (nouveau) : miniatures 128 × 128 rendues à l'exécution (une par image, fenêtre ouverte) à partir des
  modèles et matériaux de la garde-robe, sur un calque libre, caméra et lumière temporaires loin sous la carte, fond
  transparent (double rendu blanc/noir), gardées en mémoire ; échec ou `MiniaturesRendues = false` : silhouettes
  incorporées (`repli_chapeau`, `repli_tete`, `repli_sac`, `repli_echarpe`). `Ressources` (nouveau) lit les PNG
  incorporés (`CsrGarderobe/<nom>.png`) et enregistre l'icône `CsrGarderobe` auprès de l'IA (`Icones.Enregistrer`).
- `Catalogue` : la fenêtre peut s'ouvrir à l'écran titre, fabriques du jeu vides. Le décalage du casque n'est plus
  mémorisé tant que `Accessories.Helmet` n'est pas lisible (`Chapeau.Locale` calculé à la demande depuis
  `PriseInverse`), et `AccessoireLisible` empêche de marquer « absents » les sacs du jeu lus trop tôt.
- Palier 4 : cinq sacs de bonbons d'Halloween (QV2-4), portés en main gauche.
- À observer : les trois boutons ouvrent la fenêtre ; aucun clic ne traverse vers le monde ou l'interface du jeu ; la
  pause solo est posée puis retirée ; Échap ferme la fenêtre sans ouvrir le menu du jeu ; les miniatures sont
  reconnaissables (orientation, lumière) ; journal : `Patch OK : InputModeController.Update (garde-robe …)`,
  `[Garde-robe] Fenêtre ouverte (…)`, aucun avertissement `[Garde-robe] miniature …` ni `image … introuvable`.

Suites de la relecture :
- `Plugin.Update` : `GarderobeFenetre.Tick` d'abord, puis chaque `Tick` dans son propre `try`, erreur journalisée une
  seule fois par fonction ; `Plugin.OnGUI` : une exception de la fenêtre la ferme (`Fermer(false)`, pause et contexte
  de commandes rendus) au lieu de se répéter à chaque image. Les textes de la fenêtre ne sont marqués prêts qu'après
  un `Refaire` réussi.
- `Catalogue` : à l'écran titre (`Sources.NiveauPret` faux), le matériau de secours d'un chapeau (shader introuvable,
  casque illisible) et un sac de bonbons incomplet ne sont plus mis en cache : la partie relit les vrais assets.
  `PremierObjet` parcourt les chapeaux avant les accessoires (le bandeau du palier 4 annonce la coiffe de vampire).
  `ContenuPalierEn`, inutilisé, est retiré.
- Échap de fermeture : le menu du jeu n'est surveillé que s'il n'était pas ouvert avant cet Échap, pendant que la
  touche est enfoncée puis 5 images après son relâchement (au plus 10 s). Fermeture par le menu F10 alors que la
  fenêtre avait mis la pause : la pause est retirée à la première image où le menu se referme (solo, même niveau).
- `Miniatures` : rendu sous une lumière ambiante grise uniforme, sans brouillard, les lumières de la scène (soleil)
  retirées du calque des miniatures ; tout est remis dans le `finally`.
- Fiche : pas d'infobulle sur le bouton de la roue dentée (`TooltipPath` renvoie aux tables d'infobulles du jeu),
  « un nouveau clic la ferme » retiré du critère 21, réglages des boutons « sans objet » pour le jeu d'origine.
- À observer en plus : miniatures à l'éclairage identique de jour, de nuit et dans le brouillard ; F10 pendant la
  fenêtre en pause puis fermeture du menu : la partie reprend ; chapeaux corrects en partie après une ouverture de la
  fenêtre à l'écran titre.

Suites du premier test en jeu (journal du 20/12, 19:42) :
- `Miniatures` : « aucun calque libre : miniatures remplacées par des silhouettes ». Castle Story nomme les calques 8
  à 31 : `CalqueLibre` se rabat sur le calque 31 (nom journalisé). L'isolement vient de l'espace : racine à
  y = -5000, plans de coupe de la caméra serrés à 1,1 rayon autour de l'objet, et toutes les lumières de la scène
  éteintes (`Light.enabled`) pendant les deux `Render()`, remises dans le `finally` ; seule la lumière temporaire
  éclaire.
- `Catalogue` : « accessoire « Sac à dos » retiré du catalogue : aucun maillage dans Accessories.Backpack » (le
  modèle n'a ni `MeshFilter` ni `SkinnedMeshRenderer`, enfants compris). Essai de `Visuals.Backpack`, puis de
  `Accessories.HeldBackpack` ; si rien n'a de maillage, le sac reste retiré proprement (fenêtre, tirage) et l'arbre
  du modèle (noms et composants) est écrit au journal pour trouver le maillage.
- À observer : ligne `[Garde-robe] aucun calque libre : miniatures rendues sur le calque 31 (…)`, miniatures rendues
  (plus de silhouettes) sans éléments du décor ; au déblocage du palier 2 : `« Sac à dos » : maillage pris dans …`
  ou, à défaut, `contenu de Accessories.Backpack : …` à transmettre.

Icônes de la roue (retour : « les icônes de la roue n'étaient pas toutes bonnes ») :
- Cause : les `Icon :` des huit boutons dans `PieMenu_Buttons.txt` étaient des icônes du jeu prises sans rapport
  avec le sens du bouton (`_Bricktron_TurnAround` pour « Chapeau précédent », `_Bricktron_Jump` pour « Prénom »,
  `_Fabric` deux fois…).
- `PieContenu.GetButtonData` rend une table neuve à chaque appel, avec `sprite` (Sprite) et `icone` / `iconeGris`
  (Texture) tirés du champ `Icon`. Le postfix de `GarderobeRoue` y pose désormais les dessins du plugin (seules les
  clés déjà remplies par le jeu changent ; `iconeGris` reçoit une copie grisée) : chapeau et flèche gauche / droite,
  pinceau et gouttes, sac noué, étiquette, trois chapeaux, chapeau barré, cadenas ouvert, et l'icône de la garde-robe
  pour le sous-menu. Dessins originaux de `outils/Generer-Icones-Garderobe.py` (`Ressources/roue_*_64.png`),
  sprites et copies grisées gardés en cache (`Ressources.SpriteDe`, `Ressources.Grise`).
- Repli (image absente) : nouvelles icônes du jeu, sans doublon : `_Fabric` (sous-menu), `Radius_Decrease` /
  `Radius_Increase` (chapeau précédent / suivant), `UI_PlantBrush` (teinte), `_Take_Here` (sac), `_Bricktron`
  (prénom), `_Recall_Workers` (appliquer à tous), `UI_Trash` (tout retirer), `Unlock` (débloquer).
- À observer : dans la roue, les neuf icônes dessinées à la place de celles du jeu, nettes et à la bonne taille ;
  « Débloquer » grisé quand les points manquent, avec l'icône grise ; une seule ligne
  `[Garde-robe] roue : icônes du plugin posées sur les boutons de la garde-robe.` et aucun avertissement
  `icône d'un bouton`.

Finition de la fenêtre (retour : « le menu de garde robe dans le menu principal manque de finition ») :
- Cause du bouton IMGUI de l'écran titre (plan B) : l'écran titre n'est pas une interface LUI mais un prefab uGUI de la
  scène (`Container` / `Containee`, clic → `ContainerGenericPopulator.OnItemClick` selon `LegacyBaseMenu.Operation`,
  libellés par `LegacySimpleTextLocalizer`, clés `##mainmenu_…`) ; `LUI/Menus/Title/*.lua` n'est jamais chargé.
- `BoutonTitre` (nouveau) : copie à l'exécution du bouton « Options » du menu titre (repli : « Quitter »), nommée
  `CsrGarderobeBoutonTitre`, placée juste dessous (même parent, index suivant ; sans `LayoutGroup`, sous le bouton le
  plus bas avec le même écart). La copie perd les localiseurs du jeu, son lien au `Container` (`Containee.container =
  null`) et les appels persistants de ses `EventTrigger` : son clic ne déclenche que l'ouverture de la fenêtre (son
  « Select » du menu) et le survol joue les sons du menu. Elle suit l'état actif de l'original (sous-menus),
  `Activer` et `BoutonEcranTitre`, et la langue ; refaite si le menu est reconstruit. Introuvable après 15 s ou copie en
  échec : avertissement unique et retour au bouton IMGUI en bas à gauche (repli journalisé, levé si le bouton apparaît
  plus tard). Ligne `[Garde-robe] Bouton « Garde-robe » ajouté au menu titre (copie de …)`.
- `Habillage` (nouveau) : apparence commune de la fenêtre et du bandeau, dans les tons du jeu (bois sombre, liseré
  or, parchemin). Police : celle des textes uGUI du jeu (police dynamique la plus fréquente, hors Arial ; à défaut la
  police par défaut d'IMGUI) ; fond des boutons : le sprite du bouton du menu titre copié s'il n'est pas dans un atlas,
  sinon dessiné. Panneau, cartes, boutons (normal, survol, appui, grisé, confirmer), croix de fermeture, barre de
  progression, barre de défilement, infobulle et bandeau sont dessinés dans le code (textures 9 tranches créées une
  fois). Pendant le dessin, la fenêtre pose un `GUISkin` copié du skin courant (défilement et police), remis ensuite.
  Ligne unique au journal : `[Garde-robe] Habillage : police … ; fond des boutons … ; …` (ce qui vient du jeu et ce
  qui est dessiné).
- `Plugin.BoutonEcranTitre` : description mise à jour (copie du bouton sous « Options », repli en bas à gauche).
- À observer : à l'écran titre, un bouton « Garde-robe » identique aux autres sous « Options » (police, fond, survol,
  sons, majuscules comme les autres), qui ouvre la fenêtre ; il disparaît dans les sous-menus du titre et revient au
  retour ; fenêtre et bandeau dans le nouveau style, lisibles en 1080p et en 4K ; aucun avertissement
  `[Garde-robe] … repli` au journal.

« Tout retirer (tous) » (demande : retirer d'un coup les tenues de tous les Bricktrons de sa faction) :
- `Apparence.ToutRetirerTous` : recense les Bricktrons de sa faction, `Supprimer` la tenue de chacun (chapeau, teinte,
  sac, prénom) ; points et paliers débloqués inchangés. Bandeau « Tenues retirées : N Bricktrons » et une ligne de
  journal toujours écrite (`[Garde-robe] « Tout retirer (tous) » (roue | case F1) : tenues retirées de N Bricktron(s)
  …`). Destructif : `DemandeToutRetirerTous` arme d'abord une confirmation, un délai par origine (roue 8 s, case 10 s).
- Roue : neuvième bouton `CsrGarderobeRetirerTous` dans le sous-menu « Garde-robe » des menus ArcherSelf, BuilderSelf
  et KnightSelf (`PieMenu_Menus.txt`, `PieMenu_Buttons.txt`, commande `Event_CsrGarderobe_RetirerTous`, action 8 de
  `GarderobeRoue.Executer`). Premier clic : bandeau « Cliquez encore pour tout retirer » et titre du bouton
  « Confirmer : tout retirer (tous) » ; second clic dans les 8 s : tout est retiré. Icône originale
  `roue_retirer_tous_64` (trois chapeaux au-dessus d'une croix rouge) ; repli du jeu `UI_X`. Clés
  `##gamemenu_csr_wardrobe_remove_all(_text)` dans les deux `language.csv`.
- Réglage F1 `RetirerToutesTenues` : case qui se décoche seule, comme `RemettreAZero` ; cochée deux fois en 10 s, elle
  retire tout. À l'écran titre, elle se décoche sans rien faire (ligne de journal).
- À observer : premier clic = message de confirmation sans effet ; second clic = toutes les tenues de ses Bricktrons
  disparaissent (pas celles des autres factions), points et paliers inchangés dans la fenêtre ; troisième clic plus de
  8 s après = de nouveau une demande de confirmation ; même chose avec la case F1 (deux coches en 10 s).

Chapeau caché par un casque de métier (demande : le signaler) :
- `Apparence.ChapeauMasque` / `SacMasque` : le test de masquage de `Visibilite` (prise de tête, ou prise de
  l'accessoire, occupée par un vrai objet) mis en commun. Juste après `Construire`, `ChapeauSuivant` et
  `TeinteSuivante` ajoutent au bandeau « (caché tant qu'il porte son casque) » / « (hidden while wearing a helmet) »,
  `SacSuivant` « (caché tant que sa place est prise) » / « (hidden while its slot is used) » ; « Appliquer à tous »
  compte les chapeaux et sacs cachés parmi les Bricktrons habillés (« chapeau caché chez N … »).
- À observer : sur un chevalier casqué, « Chapeau suivant » affiche le nom suivi de « (caché tant qu'il porte son
  casque) » ; sur un bâtisseur, le nom seul ; sur un archer, un sac porté au même emplacement que le carquois affiche
  « (caché tant que sa place est prise) ».

Suites de la seconde relecture :
- `Habillage` : le fond repris du bouton du jeu garde trois états (normal ; survol éclairci ×1,25 ; appui assombri
  ×0,75), lus une fois par sprite (copie par `RenderTexture`) ; un sprite presque transparent (alpha moyen < 0,15) ou
  illisible fait repasser au fond dessiné, avec la raison au journal.
- `BoutonTitre` : la casse (majuscules) ne vient que du texte principal (voir plus bas : `Item.IsTitleCaps`) ; un autre `Text` du modèle qui
  portait le même texte (ombre, contour) reçoit « Garde-robe », les autres seulement le sous-titre ; une copie tombée
  en exception n'est plus retentée (plus d'Instantiate/Destroy toutes les 2 s, bouton IMGUI de repli).
- `Apparence.Vider` : les confirmations « Tout retirer (tous) » en attente sont oubliées au changement de partie.

Bouton de l'écran titre (retour du test de 20:17 : « Le bouton n'est pas accessible (la barre de gauche passe
par-dessus) dans le menu principal et il s'affiche pendant les animations de lancement du jeu » ; journal : « Bouton
« Options » du menu titre introuvable après 15 s ») :
- Cause : les boutons de la colonne de gauche (`Container` « Left: Main ») ne sont pas dans la scène : `Container.Populate`
  les crée au lancement depuis sa liste `items` (`##mainmenu_play`, `##mainmenu_options`, `##mainmenu_exit`) et
  `Container.Apply` écrit le texte traduit dans `Containee.title` ; aucun localiseur ne porte la clé sur le bouton,
  d'où l'échec de la recherche par localiseur. Le repli IMGUI s'affichait après un simple délai, pendant les
  animations, en bas à gauche, sous la colonne.
- `BoutonTitre` cherche maintenant dans `Container.items` l'élément `##mainmenu_options` (sinon `##mainmenu_exit`), copie
  son `Containee` dans le même parent, juste avant « Quitter », coupe les appels du conteneur (`Containee.container` vidé,
  appels persistants vers un `Containee` retirés) ; la casse vient de `Item.IsTitleCaps`.
- Le repli IMGUI n'apparaît que si le menu titre est vraiment affiché et utilisable (`Containee` actif, état différent
  de `Closed`, bouton interactif, opacité des `CanvasGroup` parents ≥ 0,9), et se place à droite de la colonne du menu
  (coins de son `RectTransform`), à défaut en bas à droite.
- Diagnostic unique au journal si rien n'est trouvé après 15 s : scène, `Container` (chemins, clés de leurs éléments),
  20 `Selectable` actifs au plus (chemin, texte, composants, opacité).
- À observer : « Garde-robe » entre « Options » et « Quitter » dans la colonne de gauche, même allure et même son que
  ses voisins, absent pendant les animations de lancement ; journal « Bouton « Garde-robe » ajouté au menu titre
  (copie de … du Container « Left: Main » …) ». Sinon le bouton de repli à droite de la colonne, une fois le menu affiché, et le bloc de diagnostic.

Prénoms retirés (demande de l'utilisateur : « enlève la possibilité de prénom, de toute façon ça ne fonctionne pas ») :
- Le prénom n'était qu'affiché par la garde-robe (titre de la roue, bandeau), jamais donné au Bricktron du jeu.
- Retirés : le bouton `CsrGarderobePrenom` des trois menus et sa déclaration (superpositions), ses deux textes dans
  les deux `language.csv`, la commande `Event_CsrGarderobe_Prenom` (n° 4 laissé libre, numéros suivants inchangés),
  l'icône `roue_prenom_64.png`, `Apparence.PrenomSuivant`, `Catalogue.Prenoms` (lecture de `Info/Name.csv`) et
  `PalierPrenoms`, les prénoms d'exemple de la fenêtre ; « Tout retirer » ne parle plus de prénom.
- Palier 1 : il garde les teintes de chapeau, renommé « Teintes » / "Colours", **prix inchangé** (100 points).
- Sauvegardes : le 8e champ de `csr_garderobe.json` (ancien index de prénom) est toujours écrit à -1 et ignoré à la
  lecture : une tenue sauvée avec un prénom se recharge sans erreur ; points déjà dépensés inchangés.
- À observer : la roue de la garde-robe a 8 boutons ; une partie sauvée avec la 0.1.1 ou une version précédente de la
  0.1.2 recharge chapeaux, teintes et sacs (« Apparences rechargées : N »).

Bouton toujours au même endroit, même en jeu (demande de l'utilisateur : « Est-ce que tu peux laisser le bouton
toujours au même endroit dans la barre de gauche ? même en jeu ? ») :
- Cause : en partie, le menu Échap n'avait qu'un bouton IMGUI en bas au centre, hors de la colonne ; à l'écran titre, la
  copie était posée une seule fois, sans être remise en place si le `Container` réordonnait ses boutons.
- Le bouton « Garde-robe » est maintenant une copie d'un bouton du menu dans les deux cas, toujours **juste avant
  « Quitter »** : écran titre (« ##mainmenu_exit », colonne « Left: Main ») et menu Échap en partie (« Quit »). Le modèle
  copié est un voisin du même parent (« Options », sinon « Save Game », « Return », sinon « Quitter » lui-même).
- En partie, le clic referme le menu Échap puis ouvre la fenêtre (comme l'ancien bouton) ; la copie suit
  `BoutonEnPartie` (et donc `CsrGarderobeBoutons`).
- Place tenue : toutes les 0,5 s, la copie est remise juste avant « Quitter » si l'ordre a changé (retour de Jouer /
  Options, `Container.Populate`) ; refaite si « Quitter » est détruit ou si un autre « Quitter » s'affiche ; toute copie
  égarée (`CsrGarderobeBouton*`) est retirée avant d'en poser une, pour n'en voir jamais deux. La colonne trouvée est
  gardée par contexte : pas de recherche dans toute la scène pendant un sous-menu.
- Retiré : le bouton IMGUI en bas au centre du menu Échap. Le seul bouton IMGUI restant est le repli (copie impossible ou
  « Quitter » introuvable 15 s), à droite de la colonne, à l'écran titre comme en partie. Le bouton de la roue dentée du
  HUD (superposition de `GameMenu.lua`) reste : c'est un autre menu, pas un doublon.
- Suites de la relecture du bouton : la copie est posée dès que le menu s'affiche (plus d'attente de 0,5 s à la
  première image) ; la ligne « ajouté » n'est écrite qu'une fois par contexte (écran titre, menu Échap) ; pendant un
  sous-menu (Jouer, Options, Charger, Sauvegarder…), la colonne est cachée : ni recherche, ni délai de repli, ni bouton
  IMGUI dessiné par-dessus ; en-tête de `GarderobeFenetre` mis à jour (plus de bouton en bas au centre).
- À observer : « Garde-robe » entre « Options » et « Quitter » à l'écran titre, et juste avant « Quit » dans le menu
  Échap, visible **en même temps** que le reste du menu (pas d'apparition décalée) ; même place après un aller-retour
  dans Jouer ou Options et après plusieurs ouvertures du menu Échap ; un seul bouton ; en partie, le clic ferme le menu
  et ouvre la fenêtre (« Fenêtre ouverte (menu Échap, … ») ; aucun bouton IMGUI par-dessus les sous-menus (Options,
  Charger…) ; au journal, « Bouton « Garde-robe » ajouté au menu titre / au menu Échap (copie de … avant « … ») » **une
  seule fois par contexte** ; la ligne « remis juste avant « Quitter » » est possible si le menu réordonne ses boutons,
  mais pas attendue ; aucun avertissement « introuvable après 15 s ».

Bouton dans tous les sous-menus de la colonne de gauche (retour de l'utilisateur sur la DLL du commit 2f8a44c : après
« Jouer », le bouton disparaît et ne revient qu'avec « Retour » ; il le veut aussi dans Jouer, Options et les autres
sous-menus, avant « Retour ») :
- Cause : la copie n'existait que dans la colonne principale (« Left: Main », « Left: Ingame ») ; chaque sous-menu est
  une autre colonne « Left: … » (Play, Options, Settings, Keybindings, Play: Single Player, Play: Multiplayer…), que
  l'ancien code cachait sans y poser de bouton.
- `BoutonTitre` réécrit : une copie **par colonne** (« Left: … » ou colonne qui contient « Quitter »), gardée en cache
  par contexte (écran titre, menu Échap) ; une seule visible, celle de la colonne affichée (opaque d'abord, puis la plus
  profonde, nom le plus long), toutes les autres cachées. Place : juste avant « Quitter » dans les colonnes principales,
  juste avant « Retour » (`##mainmenu_back`, `##mainmenu_options_back`, `##gamemenu_return`, ou titre Back / Return /
  Retour) dans les sous-menus ; sans bouton de retour reconnu, en dernier, avec un avertissement unique.
- Pas de recherche dans toute la scène à chaque image : tant qu'une colonne connue est affichée, rien n'est cherché ;
  un sous-menu jamais vu est trouvé par un nouveau relevé limité à une fois par seconde (toutes les 3 s après cinq
  relevés vains). Pendant une transition (aucune colonne affichée alors que des colonnes sont connues), ni repli IMGUI
  ni délai : le repli ne vient que si aucune colonne n'a jamais été trouvée en 15 s, ou si la copie échoue dans la
  colonne affichée (abandon pour cette colonne seulement).
- Clic depuis n'importe quelle colonne : la fenêtre s'ouvre ; en partie, le menu Échap est refermé d'abord
  (`ToggleMainMenu`, comme avant).
- Journal (une ligne par colonne, une seule fois) : « Bouton « Garde-robe » ajouté dans « Left: … » (contexte, copie de
  …, clé, place) ; boutons de la colonne : … » ; avertissement « … en dernier, après « X » (aucun bouton « Retour »
  reconnu) » ; pour tout autre `Container` rencontré, une ligne « … pas une colonne de gauche » avec son chemin et ses
  boutons, pour identifier les menus non couverts (Sauvegarder, Charger…).
- À observer : « Garde-robe » dans Jouer, Options (et ses onglets Réglages, Touches), Solo, Multijoueur, et dans les
  Options du menu Échap, toujours juste avant « Retour » ; dans les colonnes principales, toujours avant « Quitter » ;
  un seul bouton à l'écran ; aucun bouton IMGUI pendant les transitions ; au premier passage dans un sous-menu, le
  bouton peut arriver avec jusqu'à une seconde de retard (relevé limité), puis tout de suite les fois suivantes ; le
  clic depuis un sous-menu ouvre la fenêtre (en partie, le menu Échap se ferme) ; au journal, la liste des colonnes
  et des boutons, et les éventuels avertissements « en dernier ».

Netteté de la fenêtre (retour de l'utilisateur : « L'affichage des gardes robes manque de netteté, les éléments sont
assez flous ») :
- Cause : la fenêtre était dessinée à la taille 1080p puis agrandie ou réduite par `GUI.matrix` ; texte, textures de
  l'habillage et icônes étaient donc rééchantillonnés (flou à toute résolution autre que 1080p). Les miniatures 3D
  étaient rendues à 128 px puis affichées à 52 px sans mipmaps (réduction par simple échantillonnage), le disque de
  teinte de 64 px réduit de même, et les pictogrammes étirés à la taille demandée.
- Plus de `GUI.matrix` : la mise en page reste en unités de référence (1080p), mais chaque rectangle est converti en
  pixels réels et arrondi (`Mathf.Round`), et chaque police reçoit sa taille réelle en pixels (police dynamique du jeu,
  sans étirement). Info-bulle, barre de progression, barre de défilement et bandeau suivent la même règle.
- Habillage : les textures dessinées par le code (cadres, dégradés) sont refaites à un facteur entier
  (`max(1, arrondi(échelle))`) et posées en 9 tranches (`GUIStyle.border` multiplié d'autant) ; `wrapMode = Clamp`,
  sans mipmaps ni filtrage anisotrope. La bordure du sprite du jeu reste à 1:1.
- Pictogrammes : chaque icône est prise à sa taille exacte en pixels (variantes 16, 24, 32, 64, 128) ou réduite une
  seule fois par moyenne de surface (alpha prémultiplié) depuis la variante supérieure, puis mise en cache ; nouvelles
  variantes 64 px de la coche, du cadenas et des points (`outils/Generer-Icones-Garderobe.py`). Le disque de teinte est
  dessiné à sa taille finale.
- Miniatures 3D : rendu suréchantillonné ×3 (128 à 512 px) puis réduit par moyenne de surface exactement à la taille
  affichée, dessinées pixel pour pixel ; refaites si la taille affichée change.
- Journal (une ligne par échelle) : « [Garde-robe] Netteté de la fenêtre : écran W×H, échelle k (sans GUI.matrix) ;
  polices … px ; textures de l'habillage ×F en 9 tranches ; miniatures affichées N px, rendues M px puis réduites. »
- À observer : texte, icônes et cadres nets en 1080p, 1440p et 4K (et sur un petit écran, échelle 0,75) ; allure
  bois et or inchangée ; miniatures nettes et sans crénelage ; disque de teinte bien rond ; info-bulle et barre de
  défilement à leur place ; éventuel décalage d'un pixel entre deux zones voisines (arrondis séparés).

Suites de la relecture (bouton des sous-menus et netteté) :
- Sprite de l'habillage : `Habillage.DepuisBoutonDuJeu` n'est plus appelé que pour une colonne principale (celle de
  « Quitter »), et le sprite n'est lu qu'une fois ; les trois anciennes copies sont détruites avant remplacement. Avant,
  chaque aller-retour entre la colonne principale et un sous-menu (autre sprite) relisait la texture (ReadPixels),
  faisait alterner le fond des boutons de la fenêtre et laissait trois textures en mémoire.
- Recherche : elle se lance aussi quand la colonne retenue est fondue ou fermée (« Left: Main » encore active pendant
  l'ouverture de « Left: Play » : avant, le sous-menu n'était jamais découvert) ; les essais repartent de zéro dès
  qu'une colonne est affichée, et l'intervalle passe à 10 s après cinq essais vains si des colonnes sont déjà connues
  (panneau sans colonne). Pendant un fondu croisé, la colonne déjà retenue est gardée.
- Modèle copié : jamais « Retour » ni « Quitter » s'il existe un autre bouton dans la colonne (« Return » retiré des
  modèles préférés). Sur la copie, tout MonoBehaviour qui ne vient pas de Unity est retiré (sauf `Containee`, détaché),
  pour qu'aucun script du jeu (annulation par Échap, raccourci) ne déclenche la garde-robe ; la ligne « Bouton … ajouté »
  donne la liste des composants de la copie et des scripts retirés.
- Opacité des colonnes (remontée des `CanvasGroup`) gardée 0,2 s par objet, sans allocation.
- Facteur des textures arrondi vers le bas (`FloorToInt(échelle + 0,25)` : ×2 à partir de l'échelle 1,75) et curseur
  de défilement d'au moins ses deux bords (padding vertical), pour que ses 9 tranches ne se chevauchent jamais.
- Changement de résolution : icônes réduites, silhouettes et disques refaits à la nouvelle taille (`Ressources.ViderTailles`),
  défilement remis en haut, miniatures redemandées si leur taille change fenêtre ouverte, nouvelle ligne « Netteté ».
  `Ressources.Disque` (64 px, plus utilisé) est retiré.
- Clic depuis un sous-menu du menu Échap : `InputModeController.ToggleMainMenu` n'émet que le signal
  `GameSignals.OnMenuToggleRequest`, dont le récepteur n'est pas dans le code décompilé : impossible de vérifier dans le
  code qu'il ferme proprement le menu depuis « Left: Options ».
- À observer : naviguer plusieurs fois entre la colonne principale et les sous-menus (titre et Échap) : fond des boutons
  de la fenêtre stable, pas de ligne « Habillage » répétée au journal ; « Garde-robe » apparaît dans « Left: Play »
  au plus une seconde après son ouverture ; Échap dans un sous-menu revient en arrière sans ouvrir la garde-robe ;
  clic sur « Garde-robe » depuis Options du menu Échap : le menu se ferme entièrement et la fenêtre s'ouvre (sinon,
  noter ce qui reste affiché) ; changer de résolution fenêtre ouverte, puis la rouvrir : tout reste net.

Refonte des paliers (points par mode) (fiche, section « Refonte des paliers », critères 58 à 83 ; décisions de
l'utilisateur du 20/12 : un accessoire par palier, monstres pour l'Invasion et aventuriers pour la Conquête, tout
rendre et tout reverrouiller, tenues cachées et non effacées, prix 800 / 2 000 / 4 000 / 7 000 / 12 000) :
- Cause : un seul compteur pour toutes les parties et six paliers mêlant chapeaux, teintes et sacs ; rien ne reliait
  ce qu'on débloque au mode où on l'a gagné, et le bac à sable remplissait le compteur aussi vite qu'une Invasion.
- `Catalogue` : deux voies de cinq paliers (`Voies[voie, palier] = { chapeau, teinte, accessoire }`) ; Invasion :
  vampire, Frankenstein, loup-garou, œil géant, citrouille avec les cinq sacs de bonbons ; Conquête : cowboy, clown,
  pirate, sorcière, extraterrestre avec bourse, sac, besace, sac à dos, écharpe ; Jaune et Blanc hors voie (Rival, #64).
  `ContenuPalier` (langue du jeu), `Origine(voie, palier)` pour les infobulles.
- `Points` : trois types (Invasion, Conquête, Rival), type du gain = mode de la partie (`Sources.LireMode`, Rival
  reconnu par `CsrGarderobeRival`) ; nouveau fichier `castlestoryrework.garderobe.points-modes.json` (v2, préfixes
  `invasion_` / `conquete_` / `rival_`). Reprise unique de l'ancien `…garderobe.points.json`, jamais modifié : points
  gagnés rendus (Invasion = vagues + moitié du reste, arrondie au-dessus ; Conquête = l'autre moitié), paliers
  reverrouillés, drapeau `reprise_v1`, message montré au premier écran titre. `PointsBacASable` repris une fois dans
  `PointsAutresModes` (vrai → Invasion).
- Gains de mode : vague repoussée 40 (`PointsVagueInvasion`, numéro de vague passé par la superposition d'Invasion) ;
  première prise d'un cristal par sa faction 40 (`PointsCristalConquete`, cristaux de départ exclus, reprise d'un
  cristal perdu sans effet) ; victoire en Conquête 300 (`PointsVictoireConquete`, une fois par partie, prise ou
  explosion). Quatre blocs dans `Gamemodes/conquest/clientside.lua` ; cristaux payés et victoire gardés dans
  `csr_garderobe.json` (champs `cristaux`, `victoire`) pour ne pas payer deux fois après un rechargement.
- Réglages : `PointsAutresModes` (Aucun / Invasion / Conquête) remplace `PointsBacASable` ; `ReserveCommune` (un seul
  compteur, dépensé d'abord dans la voie achetée) ; `PrixMode1` à `PrixMode5` remplacent `PrixPalier1` à `PrixPalier6`
  et `PointsVagueInvasion` remplace `PointsParVague` (anciennes clés gardées, plus lues) ; `ToutDebloquer` rouvre aussi
  Jaune et Blanc et rebâtit les tenues portées.
- `Apparence` : tenue « cachée, pas effacée » : chapeau, teinte et sac enregistrés gardés, seuls les objets débloqués
  sont construits (`ChapeauEffectif`, `TeinteEffective`, `SacEffectif`) ; `Reappliquer()` rebâtit tout après un
  achat, une remise à zéro ou `ToutDebloquer` (ligne de journal avec le nombre de tenues dont un objet est caché).
  `Suivant` ne parcourt que « rien » et les objets débloqués (« Aucun chapeau débloqué », etc.) ; apparences au hasard
  tirées parmi les objets débloqués.
- Fenêtre : onglets Invasion / Conquête (Rival seulement avec des points de Rival ou le plugin Rival : « Tenues à
  venir »), onglet du mode de la partie à l'ouverture, sinon le dernier regardé ; cinq cartes par voie (chapeau,
  pastille de teinte, accessoire ; objets verrouillés avec infobulle « débloqué au palier N de la voie X ») ;
  « Débloquer » achète dans la voie de l'onglet. Roue : « Débloquer » utilise la voie du mode de la partie (grisé
  hors voie : « Pas de tenue à débloquer dans ce mode », en Rival « Les tenues de Rival sont à venir », voie finie :
  « Toutes les tenues d'… sont débloquées ») ; les infobulles des boutons « suivant » signalent un objet caché.
- Pas encore : les colonnes d'aperçu du critère 76 et le bouton « Essai » appartiennent à l'aperçu 3D (0.1.3) ;
  l'infobulle d'origine est posée sur les miniatures des cartes verrouillées.
- À observer : au premier lancement, message de reprise à l'écran titre et ligne `[Garde-robe] Reprise de castlestoryrework.garderobe.points.json (laissé intact) : …` avec les
  points rendus par type, tous les paliers verrouillés ; un Bricktron qui portait un objet racheté depuis le retrouve
  sans rien faire ; en Invasion, +40 points d'Invasion par vague (bandeau « vague N ») ; en Conquête, +40 à la
  première prise de chaque cristal (pas aux cristaux de départ ni à une reprise) et +300 à la victoire, pas de nouveau
  gain après un rechargement ; en bac à sable, aucun point par défaut ; la fenêtre s'ouvre sur l'onglet du mode ; la
  roue ne propose que les objets débloqués ; `RemettreAZero` remet les trois types à 0 sans nouvelle reprise ; jeu en
  anglais : onglets, cartes, bandeaux et message de reprise en anglais.
### Suites de la relecture de la refonte
- **Partie Rival rechargée comptée en Conquête** : cause, Rival enregistre ses parties sous le mode `conquest` et
  `CsrGarderobeRival()` n'était appelé que dans `OnNewLevelReady`, qui ne passe pas au chargement. La superposition de
  `Gamemodes/conquest/clientside.lua` est déplacée dans `OnLevelReady` (nouvelle partie et chargement, garde
  `sv_Settings.csrRival`, `@DEJA CsrGarderobeEnnemis`) ; `LireMode` écrit « niveau prêt (mode « … »[, partie Rival
  signalée par sv_Settings.csrRival]) ».
- **Cristaux de départ oubliés au rechargement** : la même superposition note, au niveau prêt, les cristaux déjà à la
  faction du joueur sans rien payer (`CsrGarderobeCristal(x, y, z, true)` sur `fy_Crystal:GetAll()` filtré par
  `alliedFaction`). `Sources.Cristal` n'ajoute un cristal à la liste que s'il est de départ, ou s'il est payé (points
  actifs, partie de Conquête) : une prise pendant les 20 premières secondes n'est plus notée sans être payée.
- **Victoire sans adversaire** (décision du 20/12/2026) : la superposition compte les foyers adverses du début selon le
  critère de victoire du jeu (`isFireflyHome` ou faction IA, `IsEnemyTo`) et les passe à la nouvelle fonction Lua
  `CsrGarderobeEnnemis(n)` ; la victoire n'est payée que si ce nombre est au moins 1 (ligne « victoire en Conquête
  non payée : aucun adversaire au début de la partie » sinon). Ligne au niveau prêt : « [Garde-robe] Conquête, niveau
  prêt : N cristal(aux) à soi ou déjà payé(s), M foyer(s) adverse(s) ». Réglage `PointsVictoireConquete` décrit en
  conséquence.
- `Points.RepriseAutresModes` remet `PointsBacASable` à faux après l'avoir repris (pas de seconde reprise si le
  fichier v2 est perdu). `Points.Reprendre` : sur `IOException` ou `UnauthorizedAccessException` (ancien fichier
  verrouillé, droits), aucun fichier v2 n'est écrit de la session et la reprise est refaite au prochain lancement
  (avertissement « ancien fichier de points inaccessible »). Textes et commentaires sur l'ancien système : « 0.1.1 »
  au lieu de « 0.1.2 » (`Points.cs`, descriptions F1 de `Plugin.cs`).
- Victoire déjà payée avant la sauvegarde : l'hôte (et le solo) la retrouve dans `csr_garderobe.json` (`victoire`,
  repris par `Compagnon.ReadPostfix` puis `Sources.Synchroniser`) et ne la paie pas deux fois.
- **Limite connue** : un invité ne lit pas le fichier compagnon de l'hôte ; d'un chargement à l'autre, il ne garde ni
  les cristaux ni la victoire déjà payés, et peut donc être payé de nouveau pour un cristal repris ou une victoire.
  Acceptée, sans message réseau (fiche, « Limites connues (refonte) »).
- À observer : partie Rival rechargée, ligne « niveau prêt (mode « conquest », partie Rival signalée par
  sv_Settings.csrRival) » et gains en points de Rival ; Conquête rechargée, ligne « Conquête, niveau prêt : N
  cristal(aux)…, M foyer(s) adverse(s) », aucun gain pour les cristaux déjà à soi ; victoire sur une carte sans
  adversaire non payée ; victoire payée puis partie rechargée et regagnée : pas de second paiement (hôte ou solo) ;
  `PointsBacASable` à faux dans le fichier de réglages après la reprise.

### Socle des variantes d'outils et de sacs (lot A de `docs/design/apparence-outils-sacs.md`, #65, critères 84 et 111)

Décisions de l'utilisateur : seulement la faction du joueur local ; armes et objets de métier exclus ; rien par image,
rien dans la sauvegarde, rien sur le réseau. Après le premier essai en jeu (outils et sac non teintés, corde au milieu
du dos), l'utilisateur a précisé : **aucun style par défaut** ; les nouvelles apparences des outils et des sacs
alimenteront la garde-robe, débloquées avec des points (lot D, § 3.7 de la fiche). Rien ne change donc à l'écran.

- `OutilsSacs` (nouveau) : socle des variantes. Une `VarianteOutils` (nom, teinte des outils, teinte du sac, corde)
  s'attribue par Bricktron (`OutilsSacs.Attribuer`) ; aucune n'est attribuée pour l'instant. Sans variante, un
  Bricktron garde ses outils et son sac du jeu d'origine, sans teinte ni corde. La passe toutes les 0,5 s ne fait que
  le relevé tant qu'aucune variante n'est attribuée et que rien n'est habillé.
- Le réglage `StyleOutilsSacs` du premier jet est retiré, ainsi que `ShadersCopieTexture` (réglage d'essai sans effet
  sans variante ; `Fabrique.ShadersCopieTexture` reste dans l'IA).
- Objets reconnus par `FactoryImprint.AssetKey` (`Accessories.Axe/Pick/Hammer/Bag`) : armes, `Held*`, objets de métier
  et clones de Logistics (`CsrHacheFer`…) ne sont jamais touchés. Passe sur les prises (`Toolbag.ToolAt`) des
  Bricktrons de sa faction (`Apparence.Miens`), sans allocation une fois les objets connus ; pas de patch du
  `Toolbag` (non décompilé), donc valable aussi chez un invité. Seulement si la garde-robe est active (`Activer`) et
  proposée (`Sources.ModeAutorise`).
- Matériaux : `sharedMaterials` de l'instance remplacés par les variantes partagées de `Fabrique.MateriauVariante`
  (jamais `renderer.material`) ; ceux d'origine sont gardés et remis quand l'objet quitte la main du Bricktron, que
  celui-ci change de faction ou de variante, que l'objet repart dans la réserve du jeu
  (`GameObjectBeforeReleasedSignal`), au changement de niveau et quand la garde-robe est coupée. Le suivi est posé en
  même temps que les matériaux teintés, chaque objet de la passe a son `try` (erreur journalisée une fois par sorte).
- Corde (variante qui la demande seulement) : `CsrHabillageCorde`, copie réduite du maillage de
  `Accessories.HeldRope`. Pose à revoir avant le lot D : au premier essai elle était au milieu du dos (axe « haut » du
  maillage du sac probablement z et non y).
- Relevé au journal (critère 84) : `[Garde-robe] relevé des matériaux Accessories.<X> : …` pour `Axe`, `Pick`,
  `Hammer`, `Bag`, `HeldRope` et les six clones des outils améliorés de Logistics s'ils existent (les clones absents
  sont abandonnés 30 s après le premier niveau).
- À observer : aucune différence visible avec le jeu d'origine (outils, sac, pas de corde) ; les lignes de relevé
  doivent maintenant citer `_Diffuse=« … » L×H` pour les matériaux « Shader Forge/FalloffBumpDiffuse » et le verdict
  « teinte par copie de la texture _Diffuse … » ; plus aucune ligne « premier objet … habillé ».
- Limite connue (pour le lot D) : la passe a lieu toutes les 0,5 s ; un objet qui change de main garde l'apparence
  précédente pendant 0,5 s au plus.

## Complete Pack 0.3.4 — Arcane 0.3.3, Logistics 0.2.2, Smarter Bricktrons 0.43.1, Wardrobe 0.1.2

- **Wardrobe entre dans le pack** dès sa première mise en ligne (décision de l'utilisateur du 20/12/2026) : `publie: true` pour
  Garderobe dans `composition.json`, dépendance `KiwiSavage-CastleStoryRework_Wardrobe-0.1.2`, ligne Wardrobe du tableau
  du README, description du manifest, « à venir » sans la garde-robe. Le pack ne peut être publié qu'une fois Wardrobe en
  ligne sur Thunderstore (le job `pack` de `publier.yml` attend toutes ses dépendances).
- Dépendance `KiwiSavage-CastleStoryRework_Arcane-0.3.3`, tableau du README, liens de la source du ConfigManager au tag `pack-v0.3.4`.
- Dépendances `KiwiSavage-CastleStoryRework_SmarterBricktrons-0.43.1` et `KiwiSavage-CastleStoryRework_Logistics-0.2.2`
  (« Tenir sa position » respecté par les brouettes), et versions correspondantes dans le tableau du README.

## Arcane 0.3.3 — nom « Mage bâtisseur » affiché, mage exclu des trousses et des brouettes, déséquipement d'un porteur de trousse

Décisions de l'utilisateur du 20/12 sur les questions de #39 : « Nom affiché » et « Oui, l'exclure » (trousses).

- `MageNom` (nouveau) : le jeu n'affiche aucun texte de métier pour une unité (aucune clé de traduction de métier dans
  ses DLL ; `TaskbarProjectCrewPanel.lua` et la boussole ne montrent que des portraits). Le seul texte est l'étiquette au-dessus
  de la tête (`BricktronOverheadDisplayDriver` → `NameTag`), visible au survol, à la sélection ou avec la touche des
  étiquettes : 1re ligne, le nom du Bricktron ; 2e ligne (`SetContext`), le nom du joueur pour les unités des autres,
  vide pour les nôtres (`NoContext`). Pour un mage du joueur, la 2e ligne dit « Mage bâtisseur » (« Builder mage » si le
  jeu est en anglais, `Commun.Langue.T`). Écrite par un postfixe sur `InitValues` et `OnNameChanged` (le jeu y réécrit
  l'étiquette) et par `MageBatisseur.Lire` quand le Bricktron prend ou range la baguette (ligne effacée par
  `NoContext`), y compris quand un outil de tireur s'ajoute à la baguette (le Bricktron redevient archer…) ; changer
  *Actif* par F1 repasse sur toutes les étiquettes (`SettingChanged`). Champs trouvés par réflexion (champ de type `OverheadDisplay` du driver, `NameTag`, accesseur `Get` s'il
  existe). Les mages des autres joueurs gardent le nom de leur joueur. Journal : `Patch OK : mage bâtisseur (nom
  « Mage bâtisseur » sous le nom du Bricktron, étiquette …)` ; au plus 3 lignes `[Mage] nom affiché : …` en cas d'erreur.
- `MageBatisseur.Init` : le mage est inscrit dans `Ouvriers.Exclus` (point d'extension de l'IA, 0.41.2) : Logistique ne
  lui donne plus de trousse d'outils améliorés (`OutilsAmeliores`) ni de brouette à pousser ou vider, quel que soit
  `Specialise`. Il n'y avait jusqu'ici que les pousseurs de wagons dans cette liste.
- À observer : survoler ou sélectionner un mage montre « Mage bâtisseur » sous son nom ; ranger sa baguette au râtelier
  efface la ligne ; un ouvrier ordinaire n'a pas de 2e ligne ; une partie rechargée avec un mage montre la ligne ; avec
  Logistics, une trousse commandée à la forge va à un ouvrier, jamais au mage, et le mage ne pousse pas de brouette.

Retour de l'utilisateur du 20/12/2026 (partie Invasion) : « il y a un souci avec l'ordre de se déséquiper, ils
n'obéissent pas tout de suite (j'ai dû appuyer 3 fois) ».

- Cause probable (hypothèse : le mauvais classement est certain, la raison des deux refus ne l'est pas) : le Bricktron (Pebble) portait le kit du mage ET la trousse de Logistics (`CsrTrousseFer` au cou). La trousse
  est un clone de la sacoche d'artificier (catégorie `geomancerTool`) ; `MageBatisseur.Examiner` la prenait pour un outil
  de tireur, donc `EstPorteur` répondait faux : le métier n'était pas ramené à ouvrier (il restait artificier) et aucun
  correctif du déséquipement ne s'appliquait (clic droit `RatelierContextuelPostfix`, place `ToutLeSacPrefix`), ni
  aucun journal. Preuve dans le journal : seule la 3e tentative laisse des lignes (pièces rendues, « a rangé sa
  baguette »), et Logistics y écrit « a reposé sa trousse … avec le reste de son équipement », sa branche des métiers
  autres qu'ouvrier, depuis le même `ToolNode.StoreToolsIn` où `RangerKitPrefix` (réservé aux porteurs) n'a rien écrit.
  Les deux premiers ordres se sont vraisemblablement perdus dans le chemin du jeu d'origine
  (`ToolRack.GetContextualActionFor` / `ToolNode.StoreToolsIn` → `HasRoomForEquipmentOf`), qui répond faux sans rien
  écrire ; la raison de ces deux refus (état du râtelier à ce moment) n'est pas dans ce journal et reste à confirmer
  avec les nouvelles lignes.
- Correctif : `Examiner` ignore les outils esthétiques (`Tool.Aesthetic`, comme le jeu pour le métier :
  `Toolbag.Tools(…, includeAesthetic = false)`) : un porteur du kit avec une trousse reste « porteur du kit ». Aucun
  autre plugin ne replaçait ou ne refusait l'ordre : les préfixes `Labor.SendOrder` de la brouette et des portails
  ne font que noter l'ordre.
- Journal du déséquipement, une ligne par ordre pour tout Bricktron qui porte une pièce du kit (porteur ou non), les
  répétitions de la boucle du jeu tues puis comptées : `[Mage] déséquiper : ordre de la roue « ranger au râtelier »
  pour …` (`UNetContextualCmd.CmdUnequipIntoRack`) ou `ordre de la roue « déséquiper »` (`CmdUnequipAllTools`, tout
  lâché au sol) ; `… a reçu l'ordre de ranger son kit sur « … »` (`ToolNode.GoStoreToolsInRack` ; tue après une ligne
  de roue, pour une seule ligne par Bricktron et par ordre : elle signale donc le clic droit) ; `… arrive au râtelier mais le jeu refuse : <raison>` ; `… a rangé son kit`
  ou `… n'a pas tout rangé`. Chaque ligne donne le métier et, s'il y en a un, l'outil de tireur qui garde le métier du
  jeu, plus la place au râtelier (détail pièce par pièce en cas de refus).
- À observer : un ouvrier avec une trousse qui prend un kit de mage, puis reçoit l'ordre de ranger au râtelier (roue,
  puis clic droit) : le premier ordre doit réussir (le kit au râtelier, la trousse aussi s'il reste de la place) ; sinon
  la ligne de refus `[Mage] déséquiper : … le jeu refuse : …` en donne la raison. Une seule ligne `[Mage] déséquiper`
  par Bricktron et par ordre (Logistics n'en ajoute pas pour un porteur du kit).
- Second retour du 20/12/2026 : « le reste a l'air bon, à part le bug pour déséquiper tout le monde, qui demande
  toujours d'appuyer plusieurs fois ».
  Cause (code décompilé, jeu d'origine) : la roue (`Instructions`, « Action_UnequipToolIntoRackContent » →
  `ForSubjectsOnTarget`, la commande étant déjà rejouée pour chaque sujet par `Instructions.Act` : N envois à chacun des
  N sélectionnés) et le clic droit groupé (`UNetContextualCmd.CmdBatchedContextualActionGameObject` → `ContextualAction`
  → `ToolRack.GetContextualActionFor` pour chacun) envoient tous les Bricktrons vers le râtelier visé, et
  `ToolNode.StoreToolsIn` ne teste la place (`HasRoomForEquipmentOf`) qu'à l'arrivée. Un râtelier tient 4 objets
  (`TOOLRACK_CAPACITY`) et devient exclusif à la classe de son premier objet (`RefreshExclusivity`) : le premier arrivé
  (un kit de mage compte 3 pièces) le remplit ou le réserve, les suivants échouent sans bruit (`StorageBecameFull`) et gardent leur équipement. Le
  journal de la partie ne contenait aucun essai de groupe : cause établie par lecture du code, pas par une trace.
- Correctif (`MageBatisseur`, section « ordre de groupe vers un râtelier plein », même principe que Logistics 0.2.2) :
  ordre du joueur noté pour un porteur du kit (roue `CmdUnequipIntoRack`, clic droit `ContextualActor.SendOrder`),
  valable 120 s ; à l'arrivée sans place (`RenvoiPrefix` sur `StoreToolsIn`), renvoi au Tick suivant vers le râtelier
  le plus proche de sa faction qui a la place (`Labor.BestToolRackToStore`), au plus 4 fois par ordre. Logistics traite
  les autres Bricktrons, sans double renvoi (partage par `CsrMarqueMage`).
- Relecture du correctif (mêmes corrections que Logistics 0.2.2) : `RenvoiPrefix`/`RenvoiPostfix` passent dans la
  classe imbriquée `MageBatisseur.Renvoi` (HarmonyX range `__state` par classe patchante : l'`int` du renvoi était écrit
  dans le `bool` de `RangerKitPrefix`, même méthode `StoreToolsIn`) ; chaque renvoi promet 3 places (baguette, cape,
  chapeau) au râtelier choisi jusqu'à son arrivée, et un râtelier déjà promis n'est repris que s'il lui reste la place
  sur 4, sinon le plus proche de la faction qui l'a (`CanStoreToolOnRack`) ; la note d'ordre du joueur est consommée à
  l'arrivée à un râtelier qui a la place et effacée par tout autre ordre du clic droit (une boucle de rangement
  automatique n'est renvoyée que dans les 120 s d'un ordre du joueur pas encore mené à un râtelier) ; un Bricktron
  n'est mis qu'une fois dans la liste des renvois en attente.
- Relecture : `RatelierContextuelPostfix` comparait `__result.Instruction`, jamais rempli pour un ordre avec valeur
  (`OrderPackage<Labor, GameObject>` ne remplit que `InstructionValue`) ; nouveau test `EstOrdre`, la proposition
  « prendre le kit complet » n'est plus notée comme un refus. Même test resté tel quel dans `RatelierMage`
  (`GoPickUpFrom`, chapeau du mage) : signalé, non corrigé dans ce cycle.
- Journal : `[Mage] déséquiper (ordre de groupe) : « … » n'a plus la place pour <nom> (<raison>) ; renvoyé vers « … »
  (renvoi n/4, 3 places promises)` ou `[Mage] déséquiper (ordre de groupe) refusé pour <nom> : … aucun autre râtelier
  de la faction n'a la place (renvois en route compris) ; il garde son kit`, en plus des lignes de l'ordre reçu, du refus à l'arrivée et du kit rangé.
- À observer : 2 ou 3 mages bâtisseurs envoyés d'un seul ordre (roue puis clic droit) vers un même râtelier, avec
  d'autres râteliers vides : chacun range son kit du premier coup, dans un râtelier différent (deux refusés au même
  instant ne repartent pas vers le même râtelier) ; un mage seul envoyé ranger son kit le range sans ligne d'erreur.
- Clôture du 21/12/2026 : la touche X (« Retour au travail ») ne concerne pas les mages, métier Builder (comportement
  du jeu) ; le bogue des appuis répétés sur X est corrigé par Smarter Bricktrons 0.43.1, validé en jeu le 21/12/2026.
- Relecture du renvoi, mineurs corrigés (mêmes corrections que Logistics 0.2.2) : la promesse de places d'un mage mort
  (`Locomotion4.IsDead`) ou détruit en route ne compte plus et sa note est retirée au renvoi suivant ; la raison du
  refus est calculée avant les trois `Add` (listes du rapport jamais désalignées). Les promesses d'Arcane et de
  Logistics ne sont pas partagées : « pas plus de renvois que de places » est vrai à l'intérieur de chaque plugin.

## Arcane 0.3.2 — portrait du mage bâtisseur recadré, kit du mage pièce par pièce

Capture de l'utilisateur du 20/12 (menu Fabriquer de l'autel) : « en effet le mage dépasse du cadre » (point ouvert de #39). Le portrait est celui de l'artificier du jeu, rehaussé de 29 % pour la pointe du chapeau (w × 1,29 h) : le menu le mettait à la largeur des autres icônes, et il débordait en hauteur.

- `IconesMagique.MageDuJeu` : l'image repeinte est posée, centrée, sur un carré de côté max(w, H) avant `Icones.Make` ; la ligne du journal indique la taille du carré. Le dessin de repli (64 × 64) était déjà carré.
- Retour suivant (« j'ai relancé depuis work et l'icone du mage dépasse toujours », journal : carré de 72 bien construit) : le menu Fabriquer étire l'image dans une case carrée (`FrontImage_Width/Height = IconSize`), et les icônes du jeu y gardent une marge transparente. Le carré a désormais un côté de 4/3 × max(w, H) : le portrait occupe 75 % de la case.

### Kit du mage fabriqué pièce par pièce (#34)

Demande de l'utilisateur du 20/12 : « lorsqu'on clique sur la fabrication du mage il faudrai que ce soit pièce par pièce » (retour du 18/12 : une baguette perdue obligeait à refaire cape et chapeau). Le clic sur le kit dans le menu de l'autel met toujours les trois pièces dans la file, mais chacune y a désormais sa propre ligne, avec son nom, son icône, son coût, et se retire seule (bouton de retrait du jeu, sans patch).

- `MageBatisseur` : trois recettes Lua par pièce, `Recipe.CsrBaguetteMage` (104), `CsrCapeMage` (105), `CsrChapeauMage` (106), publiées dans l'énumération avant le kit (101) et en globales `CsrRecipe…Mage`. `MapLua` fait pointer le sens inverse `_recipeInfoToLuaRecipe` de chaque `RecipeInfo` (identifiants 248 à 250 inchangés, sauvegardes intactes) vers sa pièce, et non plus vers le kit ; le kit garde ses trois recettes dans `_luaRecipeToRecipeInfo` et `_kits`.
- Le regroupement des trois lignes en une seule (`Grouper`, `AffichageCourant`, `_projetLocal`, `RetraitPrefix` sur `<lua_RemoveFromQueue>`) est retiré : `FileLuaPostfix` ne sert plus qu'au suivi de l'autel (`SuivreSiKit`). `RetraitHorsBornesPrefix` reste.
- Superpositions (`Meta_Recipe.lua`, bloc `@DEJA CsrRecipeBaguetteMage`) : trois entrées `_t:Add` (noms `##recipe_csr_magewand/magecape/magehat` et infobulles, en anglais et en français ; l'infobulle de coût `Recipe_MANY` les reprend d'elle-même).
- `IconesMagique` : icônes `mageBaguette`, `mageCape`, `mageChapeau`, icônes du jeu en repli. Premier essai : bâton, tissu et chapeau d'artificier du jeu teintés en bleu ; retour du 20/12 (capture de la file : trois taches bleues qui débordaient de leur case ; « essaie de faire des icônes qui ressemblent aux éléments du mage ») : dessins 64 × 64 (`Icones.Draw`, contour du jeu) aux couleurs des pièces 3D, contenus dans 6..58 comme les icônes du jeu : baguette de bois en diagonale avec bague et cristal taillé, cape bleu nuit à col bleu cristal, agrafe et plis, chapeau pointu penché à bandeau bleu cristal (`BaguettePx`, `CapePx`, `ChapeauPx`). Une ligne « icône dessinée » par pièce au journal.

## Complete Pack 0.3.3 — Logistics 0.2.1, Arcane 0.3.2

- Dépendances `KiwiSavage-CastleStoryRework_Logistics-0.2.1` et `KiwiSavage-CastleStoryRework_Arcane-0.3.2`, tableau du README, liens de la source du ConfigManager au tag `pack-v0.3.3`.

## Logistics 0.2.1 — retrait du plan de l'abri à brouettes

Décision de l'utilisateur du 20/12 : « On va supprimer l'abri des brouette, ca ne sert à rien ». Depuis la 0.38 de l'IA, une brouette se construit seule depuis le menu Structures (plan `CsrBrouette`) : le plan d'abri, fait de blocs du jeu avec trois brouettes, n'apportait rien.

- `Superpositions/fichiers/Info/Blueprints/AbriBrouettes/` (graph.json, meta.json, thumbnail.png) retiré : la DLL n'installe plus de plan dans `Info\Blueprints`. Logistics n'écrit plus rien dans le dossier du jeu. Un plan déjà copié chez un joueur reste un plan ordinaire, qu'il peut supprimer.
- Manifest : dépendance à Smarter Bricktrons 0.43.0 (version publiée en ligne), demandée par `Verifier-Depot.py` pour un mod republié.
- L'ancienne structure `CsrAbriBrouettes` (hors du menu depuis la 0.38) reste dans le code, pour les anciennes sauvegardes qui en contiennent.
- README de publication, manifest, wiki (Mod-Logistique, FAQ, Home et pages françaises), README du dépôt (section Transparence), `CLAUDE.md`, protocole du mage bâtisseur : plus de mention de l'abri. L'issue #36 (nom anglais du plan) est sans objet.

## Complete Pack 0.3.2 — retrait de la dépendance au ConfigurationManager

Retour de l'utilisateur du 19/12 : « Des erreurs thunderstore remonte car il manque le package configmanager » ; le gestionnaire de mods affiche « KiwiSavage-CastleStoryRework_ConfigurationManager-19.1.0 could not be found » et n'installe pas le pack. Cause : le paquet a été **rejeté** par la modération Thunderstore (« Package rejected — Invalid submission », `review_status: rejected` dans la communauté castle-story). L'API par version répond 200 malgré tout, si bien que le job `pack` de `publier.yml` l'a cru en ligne et a publié les packs 0.3.0 et 0.3.1.

- Manifest : dépendance `KiwiSavage-CastleStoryRework_ConfigurationManager-19.1.0` retirée, description sans le menu F1. README : retour à la formule du pack 0.2.0 (« ConfigurationManager (all-in-one zip only) », « Le menu F1 ne fait pas partie du pack Thunderstore »), liens de la source du ConfigManager au tag `pack-v0.3.2`. Le zip tout-en-un garde le menu F1.
- `composition.json` : `configmanager.dependance_pack: false` ; `Verifier-Depot.py` et `Construire-Paquets.ps1` n'attendent la dépendance que si cette valeur est vraie.
- `publier.yml`, job `pack` : refuse une dépendance dont le `review_status` vaut `rejected` dans la communauté castle-story (le brouillon reste un brouillon).
- Wiki (Complete-Pack, Installing, FAQ et pages françaises), `docs/PUBLICATION.md`, `docs/QUESTIONS.md`, `CLAUDE.md` : menu F1 dans le seul zip tout-en-un, ou BepInEx.ConfigurationManager installé à la main.

## Arcane 0.3.1 — retrait du diagnostic des adjectifs des palettes

Journal du test du 19/12 (profil Thunderstore) : `AdjectiveInfo OrangeCrystal/BlueCrystal/PurifiedBlueCrystal could not be found` au démarrage. Cause : la ligne de diagnostic `[Palettes] adjectifs` de `PaletteBleue.Init` appelait `AdjectiveKey.GetInfo()` avant que le jeu ait rempli ses informations d'adjectifs. Demande : « retire le diagnostic des palettes d'Arcane ».

- `mods/Magique/PaletteBleue.cs` : bloc du diagnostic retiré (il ne servait qu'au journal). `RegisterMenu` garde son appel à `GetInfo`, fait plus tard, une fois les commandes du jeu remplies.
- Manifest : dépendance `KiwiSavage-CastleStoryRework_SmarterBricktrons-0.43.0` (version en ligne ; `Construire-Paquets.ps1` refusait la 0.42.0).
- **Validé en jeu le 19/12** (profil Thunderstore, DLL 0.3.1 copiée à la main) : plus aucune ligne `AdjectiveInfo … could not be found` ; menu des palettes intact (« Exclude_BlueCrystal présente, Exclude_PurifiedBlueCrystal présente »), cristal en caisse ajouté à 33 palettes.

## Complete Pack 0.3.1 — Arcane 0.3.1

- Dépendance `KiwiSavage-CastleStoryRework_Arcane-0.3.1`, tableau du README, liens de la source du ConfigManager au tag `pack-v0.3.1`.

## Smarter Bricktrons 0.43.0 — réparation de BepInEx installé par Thunderstore

Retour de l'utilisateur du 19/12 : installés par Thunderstore Mod Manager, les mods « ne se voient pas en jeu ». Cause : BepInExPack 5.4.2305 écrit `[Preloader.Entrypoint] Assembly = UnityEngine.CoreModule.dll` dans `BepInEx.cfg`, fichier absent sous Unity 5.6 : le chargeur ne trouve pas son point d'entrée et aucun plugin ne démarre. Second obstacle : lancé directement (doorstop, hors de Steam), le jeu se ferme sans `steam_appid.txt`. Demande : « oui lance les deux corrections ».

- **Patcher BepInEx** `CastleStoryRework.SmarterBricktrons.Patcher.dll` (projet `mods/AI/Amorce/`, net35, compilé avec le plugin par `ProjectReference`, même `bin\Release\`). Classe `Amorce` sans DLL cible ; tout se fait dans `Initialize()`, appelé avant l'évaluation du point d'entrée par `AssemblyPatcher.PatchAndLoad` (ordre vérifié dans l'IL) : la correction agit donc dès le premier lancement.
  - `ReparerPointEntree` : lit `ConfigFile.CoreConfig` par réflexion ; si l'assemblage du point d'entrée n'existe pas dans `Managed` et que `UnityEngine.dll` existe, écrit `UnityEngine.dll` (enregistré dans `BepInEx.cfg`) et le dit dans le journal (« CSR Amorce »).
  - `FournirNumeroSteam` : sans `steam_appid.txt` dans le dossier du jeu, met `SteamAppId` / `SteamGameId` = 227860 dans l'environnement du processus s'ils sont vides.
- **Livraison** : `patchers/` du zip Thunderstore (le gestionnaire le copie dans `BepInEx\patchers\<paquet>\`), `BepInEx\patchers\CastleStoryRework.SmarterBricktrons\` du zip manuel et du tout-en-un ; `build.bat` le copie dans `work`. `Construire-Paquets.ps1` vérifie que la DLL est plus récente que `mods/AI/Amorce/`.
- **Validé en jeu le 19/12** : profil Thunderstore remis à neuf (`BepInEx.cfg` d'origine pointant sur `UnityEngine.CoreModule.dll`, plus de `steam_appid.txt` dans le dossier Steam), zips 0.43.0 / 19.1.0 / 0.3.0 installés. Journal : « Point d'entrée de BepInEx corrigé … Les plugins vont se charger. » puis « Jeu lancé sans Steam ni steam_appid.txt : numéro Steam 227860 fourni au jeu », les six plugins chargés. Retour de l'utilisateur : « F1 marche, et j'ai bien tous les blueprints » (avant la réparation, il ne voyait que l'abri des brouettes).

## Configuration Manager 19.1.0 — paquet Thunderstore du menu F1

Retour de l'utilisateur du 19/12 : « F1 ne fonctionne pas » avec le Complete Pack installé par Thunderstore : le menu n'était que dans le zip tout-en-un. Il devient un paquet à part, `CastleStoryRework_ConfigurationManager`, à la version de la copie amont (19.1.0, commit `8a7f282`, noms français intégrés à la DLL), sans page Nexus (variable `NEXUS_FILE_ID_CONFIGMANAGER` vide).

- `mods/ConfigManager/publication/` : manifest, README anglais puis français (LGPL-3.0, lien vers la source exacte au tag `configmanager-v19.1.0`, crédits aux auteurs de BepInEx.ConfigurationManager), CHANGELOG, icône (`Generer-Icones.py`).
- Outils : `versions_mods.py` (`CM`, version lue dans le manifest comme pour le pack), `Verifier-Depot.py` (contrôle du paquet, dépendance du pack, version au `--base`), `Generer-Versions.py`, `Taguer-Versions.py`, `Construire-Paquets.ps1 -Mod ConfigManager` (zips Thunderstore et manuel, liste blanche, FileVersion de la DLL = version du manifest), `publier.yml` (tag `configmanager-v…`).

## Complete Pack 0.3.0 — menu F1 et Smarter Bricktrons 0.43.0

- Dépendances : Smarter Bricktrons 0.43.0 et `KiwiSavage-CastleStoryRework_ConfigurationManager-19.1.0` (`composition.json` : `configmanager.thunderstore`). README : le menu F1 s'installe aussi par les gestionnaires de mods ; liens de la source du ConfigManager au tag `pack-v0.3.0`. Le tout-en-un contient le patcher de Smarter Bricktrons.

## Smarter Bricktrons 0.42.0 — renommage anglais (anciennement IA)

Demande de l'utilisateur du 18/12 (« lance le cycle du renommage des mods ») : les mods prennent des noms anglais publics. Rien ne change en jeu ; réglages (GUID BepInEx inchangé) et sauvegardes (clés `Csr…` inchangées) sont gardés.

- **Nom** : paquet `CastleStoryRework_SmarterBricktrons` (ancien `CastleStoryRework_AI`), DLL `CastleStoryRework.SmarterBricktrons.dll` (`AssemblyName` du csproj) ; dossier, namespace et GUID inchangés. `build.bat` supprime l'ancienne `CastleStoryRework.AI.dll` de `BepInEx\plugins` après la copie.
- **Ancienne DLL** : l'en-tête du journal (`mods/Commun/Rapport.cs`, tableau `AnciennesDll`) écrit « ATTENTION : ancienne(s) DLL… » si une DLL d'avant le renommage traîne dans `BepInEx\plugins` (BepInEx ne charge que la version la plus haute d'un même GUID, mais l'ancien fichier reste en trop).
- **Publication** : nom affiché, README (titre, bandeau « Renamed » / « Renommé » en tête des deux langues), CHANGELOG de publication, manifest. Tags `smarter-v<version>` (les anciens `ia-v…` restent valables pour les versions antérieures, `outils/versions_mods.py` : `ANCIEN_PREFIXE_TAG`, `RENOMMAGE`). Les messages de démarrage qui parlent de Logistique et Magique donnent leurs nouveaux noms.

## Logistics 0.2.0 — renommage anglais (anciennement Logistique)

Demande de l'utilisateur du 18/12 (« lance le cycle du renommage des mods ») : les mods prennent des noms anglais publics. Rien ne change en jeu ; réglages (GUID BepInEx inchangé) et sauvegardes (clés `Csr…` inchangées) sont gardés.

- **Nom** : paquet `CastleStoryRework_Logistics` (ancien `CastleStoryRework_Logistique`), DLL `CastleStoryRework.Logistics.dll` (`AssemblyName` du csproj) ; dossier, namespace et GUID inchangés. `build.bat` supprime l'ancienne `CastleStoryRework.Logistique.dll` de `BepInEx\plugins` après la copie.
- **Ancienne DLL** : l'en-tête du journal (`mods/Commun/Rapport.cs`, tableau `AnciennesDll`) écrit « ATTENTION : ancienne(s) DLL… » si une DLL d'avant le renommage traîne dans `BepInEx\plugins` (BepInEx ne charge que la version la plus haute d'un même GUID, mais l'ancien fichier reste en trop).
- **Publication** : nom affiché, README (titre, bandeau « Renamed » / « Renommé » en tête des deux langues), CHANGELOG de publication, manifest. Dépend de Smarter Bricktrons 0.42.0 (`BepInDependency`, référence à `CastleStoryRework.SmarterBricktrons.dll`). Tags `logistics-v…`.

## Arcane 0.3.0 — renommage anglais (anciennement Magique)

Demande de l'utilisateur du 18/12 (« lance le cycle du renommage des mods ») : les mods prennent des noms anglais publics. Rien ne change en jeu ; réglages (GUID BepInEx inchangé) et sauvegardes (clés `Csr…` inchangées) sont gardés.

- **Nom** : paquet `CastleStoryRework_Arcane` (ancien `CastleStoryRework_Magique`), DLL `CastleStoryRework.Arcane.dll` (`AssemblyName` du csproj) ; dossier, namespace et GUID inchangés. `build.bat` supprime l'ancienne `CastleStoryRework.Magique.dll` de `BepInEx\plugins` après la copie.
- **Ancienne DLL** : l'en-tête du journal (`mods/Commun/Rapport.cs`, tableau `AnciennesDll`) écrit « ATTENTION : ancienne(s) DLL… » si une DLL d'avant le renommage traîne dans `BepInEx\plugins` (BepInEx ne charge que la version la plus haute d'un même GUID, mais l'ancien fichier reste en trop).
- **Publication** : nom affiché, README (titre, bandeau « Renamed » / « Renommé » en tête des deux langues), CHANGELOG de publication, manifest. Dépend de Smarter Bricktrons 0.42.0. Tags `arcane-v…`.

## Weather 0.2.0 — renommage anglais (anciennement Météo)

Demande de l'utilisateur du 18/12 (« lance le cycle du renommage des mods ») : les mods prennent des noms anglais publics. Rien ne change en jeu ; réglages (GUID BepInEx inchangé) et sauvegardes (clés `Csr…` inchangées) sont gardés.

- **Nom** : paquet `CastleStoryRework_Weather` (ancien `CastleStoryRework_Meteo`), DLL `CastleStoryRework.Weather.dll` (`AssemblyName` du csproj) ; dossier, namespace et GUID inchangés. `build.bat` supprime l'ancienne `CastleStoryRework.Meteo.dll` de `BepInEx\plugins` après la copie.
- **Ancienne DLL** : l'en-tête du journal (`mods/Commun/Rapport.cs`, tableau `AnciennesDll`) écrit « ATTENTION : ancienne(s) DLL… » si une DLL d'avant le renommage traîne dans `BepInEx\plugins` (BepInEx ne charge que la version la plus haute d'un même GUID, mais l'ancien fichier reste en trop).
- **Publication** : nom affiché, README (titre, bandeau « Renamed » / « Renommé » en tête des deux langues), CHANGELOG de publication, manifest. Tags `weather-v…`. Les sections des réglages (« Meteo ») gardent leur nom.

## Performance 0.10.0 — renommage anglais (anciennement Perf)

Demande de l'utilisateur du 18/12 (« lance le cycle du renommage des mods ») : les mods prennent des noms anglais publics. Rien ne change en jeu ; réglages (GUID BepInEx inchangé) et sauvegardes (clés `Csr…` inchangées) sont gardés.

- **Nom** : paquet `CastleStoryRework_Performance` (ancien `CastleStoryRework_Perf`), DLL `CastleStoryRework.Performance.dll` (`AssemblyName` du csproj) ; dossier, namespace et GUID inchangés. `build.bat` supprime l'ancienne `CastleStoryRework.Perf.dll` de `BepInEx\plugins` après la copie.
- **Ancienne DLL** : l'en-tête du journal (`mods/Commun/Rapport.cs`, tableau `AnciennesDll`) écrit « ATTENTION : ancienne(s) DLL… » si une DLL d'avant le renommage traîne dans `BepInEx\plugins` (BepInEx ne charge que la version la plus haute d'un même GUID, mais l'ancien fichier reste en trop).
- **Publication** : nom affiché, README (titre, bandeau « Renamed » / « Renommé » en tête des deux langues), CHANGELOG de publication, manifest. Tags `performance-v…`.

## Diagnostics 0.15.0 — renommage anglais (anciennement Diag)

Demande de l'utilisateur du 18/12 (« lance le cycle du renommage des mods ») : les mods prennent des noms anglais publics. Rien ne change en jeu ; réglages (GUID BepInEx inchangé) et sauvegardes (clés `Csr…` inchangées) sont gardés.

- **Nom** : paquet `CastleStoryRework_Diagnostics` (ancien `CastleStoryRework_Diag`), DLL `CastleStoryRework.Diagnostics.dll` (`AssemblyName` du csproj) ; dossier, namespace et GUID inchangés. `build.bat` supprime l'ancienne `CastleStoryRework.Diag.dll` de `BepInEx\plugins` après la copie.
- **Ancienne DLL** : l'en-tête du journal (`mods/Commun/Rapport.cs`, tableau `AnciennesDll`) écrit « ATTENTION : ancienne(s) DLL… » si une DLL d'avant le renommage traîne dans `BepInEx\plugins` (BepInEx ne charge que la version la plus haute d'un même GUID, mais l'ancien fichier reste en trop).
- **Publication** : nom affiché, README (titre, bandeau « Renamed » / « Renommé » en tête des deux langues), CHANGELOG de publication, manifest. Tags `diagnostics-v…`.

## Farming 0.1.1 — renommage anglais (anciennement Agriculture, non publié)

Demande de l'utilisateur du 18/12 (« lance le cycle du renommage des mods ») : les mods prennent des noms anglais publics. Rien ne change en jeu ; réglages (GUID BepInEx inchangé) et sauvegardes (clés `Csr…` inchangées) sont gardés.

- **Nom** : paquet `CastleStoryRework_Farming` (ancien `CastleStoryRework_Agriculture`), DLL `CastleStoryRework.Farming.dll` (`AssemblyName` du csproj) ; dossier, namespace et GUID inchangés. `build.bat` supprime l'ancienne `CastleStoryRework.Agriculture.dll` de `BepInEx\plugins` après la copie.
- **Ancienne DLL** : l'en-tête du journal (`mods/Commun/Rapport.cs`, tableau `AnciennesDll`) écrit « ATTENTION : ancienne(s) DLL… » si une DLL d'avant le renommage traîne dans `BepInEx\plugins` (BepInEx ne charge que la version la plus haute d'un même GUID, mais l'ancien fichier reste en trop).
- **Publication** : nom affiché, README (titre, bandeau « Renamed » / « Renommé » en tête des deux langues), CHANGELOG de publication, manifest. Dépend de Smarter Bricktrons 0.42.0.

## Enemies 0.1.1 — renommage anglais (anciennement Ennemis, non publié)

Demande de l'utilisateur du 18/12 (« lance le cycle du renommage des mods ») : les mods prennent des noms anglais publics. Rien ne change en jeu ; réglages (GUID BepInEx inchangé) et sauvegardes (clés `Csr…` inchangées) sont gardés.

- **Nom** : paquet `CastleStoryRework_Enemies` (ancien `CastleStoryRework_Ennemis`), DLL `CastleStoryRework.Enemies.dll` (`AssemblyName` du csproj) ; dossier, namespace et GUID inchangés. `build.bat` supprime l'ancienne `CastleStoryRework.Ennemis.dll` de `BepInEx\plugins` après la copie.
- **Ancienne DLL** : l'en-tête du journal (`mods/Commun/Rapport.cs`, tableau `AnciennesDll`) écrit « ATTENTION : ancienne(s) DLL… » si une DLL d'avant le renommage traîne dans `BepInEx\plugins` (BepInEx ne charge que la version la plus haute d'un même GUID, mais l'ancien fichier reste en trop).
- **Publication** : nom affiché, README (titre, bandeau « Renamed » / « Renommé » en tête des deux langues), CHANGELOG de publication, manifest. Dépend de Smarter Bricktrons 0.42.0.

## Rival 0.1.1 — dépendance à Smarter Bricktrons (non publié)

Cycle du renommage (demande de l'utilisateur du 18/12) : Rival garde son nom (paquet `CastleStoryRework_Rival`, DLL `CastleStoryRework.Rival.dll`).

- **Dépendance** : Smarter Bricktrons 0.42.0 (`BepInDependency`, référence à `CastleStoryRework.SmarterBricktrons.dll`), manifest et CHANGELOG de publication.

## Wardrobe 0.1.1 — renommage anglais (anciennement Garderobe, non publié)

Demande de l'utilisateur du 18/12 (« lance le cycle du renommage des mods ») : les mods prennent des noms anglais publics. Rien ne change en jeu ; réglages (GUID BepInEx inchangé) et sauvegardes (clés `Csr…` inchangées) sont gardés.

- **Nom** : paquet `CastleStoryRework_Wardrobe` (ancien `CastleStoryRework_Garderobe`), DLL `CastleStoryRework.Wardrobe.dll` (`AssemblyName` du csproj) ; dossier, namespace et GUID inchangés. `build.bat` supprime l'ancienne `CastleStoryRework.Garderobe.dll` de `BepInEx\plugins` après la copie.
- **Ancienne DLL** : l'en-tête du journal (`mods/Commun/Rapport.cs`, tableau `AnciennesDll`) écrit « ATTENTION : ancienne(s) DLL… » si une DLL d'avant le renommage traîne dans `BepInEx\plugins` (BepInEx ne charge que la version la plus haute d'un même GUID, mais l'ancien fichier reste en trop).
- **Publication** : nom affiché, README (titre, bandeau « Renamed » / « Renommé » en tête des deux langues), CHANGELOG de publication, manifest. Dépend de Smarter Bricktrons 0.42.0.

## Complete Pack 0.2.0 — mods sous leurs noms anglais

- Dépendances : Smarter Bricktrons 0.42.0, Logistics 0.2.0, Arcane 0.3.0, Weather 0.2.0, Performance 0.10.0 (`composition.json`, manifest). Tableau du README, liens `pack-v0.2.0` et entrée 0.2.0 du CHANGELOG de publication.
- Outillage : `outils/Construire-Paquets.ps1` (table `$Ident`, `$PagesNexus` par nom de paquet), `.github/workflows/publier.yml` (nouveaux préfixes de tag, anciens gardés), `outils/versions_mods.py` (noms anglais affichés, `paquet()`, `nom_dll()`, `tag()`), `outils/Verifier-Depot.py`, `outils/Generer-Versions.py` (alias anglais des titres), `outils/Generer-Wiki.py`. README du dépôt, wiki (titres et noms, noms des pages inchangés pour garder les liens), `docs/PUBLICATION.md`, protocole de publication.

## Pack 0.1.2 — mods dont la description renvoie au pack

- Dépendances : IA 0.41.4, Logistique 0.1.4, Magique 0.2.3, Météo 0.1.3, Perf 0.9.3 (voir leurs entrées ci-dessous). Tableau du README et liens `pack-v0.1.2` mis à jour.

## AI 0.41.4 — lien vers le Complete Pack dans la description

Demande de l'utilisateur du 19/12 (« ajoute le lien vers le pack dans les descriptions des mods »). Aucun changement de code ni en jeu : la version monte parce que le README de publication change (règle du cycle).

- **README de publication** : une puce « Want every mod at once? » / « Tous les mods d'un coup ? » en tête de l'installation renvoie au Complete Pack (page Thunderstore ; `Construire-Paquets.ps1` la remplace par la page Nexus mods/11 dans la description Nexus, grâce à `CompletePack = 11` ajouté à `$PagesNexus`).

## Logistique 0.1.4 — lien vers le Complete Pack dans la description

Demande de l'utilisateur du 19/12 (« ajoute le lien vers le pack dans les descriptions des mods »). Aucun changement de code ni en jeu : la version monte parce que le README de publication change (règle du cycle).

- **README de publication** : une puce « Want every mod at once? » / « Tous les mods d'un coup ? » en tête de l'installation renvoie au Complete Pack (page Thunderstore ; `Construire-Paquets.ps1` la remplace par la page Nexus mods/11 dans la description Nexus, grâce à `CompletePack = 11` ajouté à `$PagesNexus`).

## Magique 0.2.3 — lien vers le Complete Pack dans la description

Demande de l'utilisateur du 19/12 (« ajoute le lien vers le pack dans les descriptions des mods »). Aucun changement de code ni en jeu : la version monte parce que le README de publication change (règle du cycle).

- **README de publication** : une puce « Want every mod at once? » / « Tous les mods d'un coup ? » en tête de l'installation renvoie au Complete Pack (page Thunderstore ; `Construire-Paquets.ps1` la remplace par la page Nexus mods/11 dans la description Nexus, grâce à `CompletePack = 11` ajouté à `$PagesNexus`).

## Météo 0.1.3 — lien vers le Complete Pack dans la description

Demande de l'utilisateur du 19/12 (« ajoute le lien vers le pack dans les descriptions des mods »). Aucun changement de code ni en jeu : la version monte parce que le README de publication change (règle du cycle).

- **README de publication** : une puce « Want every mod at once? » / « Tous les mods d'un coup ? » en tête de l'installation renvoie au Complete Pack (page Thunderstore ; `Construire-Paquets.ps1` la remplace par la page Nexus mods/11 dans la description Nexus, grâce à `CompletePack = 11` ajouté à `$PagesNexus`).

## Perf 0.9.3 — lien vers le Complete Pack dans la description

Demande de l'utilisateur du 19/12 (« ajoute le lien vers le pack dans les descriptions des mods »). Aucun changement de code ni en jeu : la version monte parce que le README de publication change (règle du cycle).

- **README de publication** : une puce « Want every mod at once? » / « Tous les mods d'un coup ? » en tête de l'installation renvoie au Complete Pack (page Thunderstore ; `Construire-Paquets.ps1` la remplace par la page Nexus mods/11 dans la description Nexus, grâce à `CompletePack = 11` ajouté à `$PagesNexus`).

## Pack 0.1.1 — description sans la Collection Nexus

- **Description du pack** (`mods/Pack/publication/README.md`, aussi page Thunderstore et Nexus) : la ligne « Nexus Collection »
  est retirée. Il n'y a pas de collection : sur Nexus, une collection se crée depuis Vortex, qui n'a pas d'extension Castle Story.
  La page Nexus (mods/11) est déjà corrigée ; la page Thunderstore le sera à la publication de cette version. Mêmes mods que la 0.1.0.
- **README du dépôt** : le Complete Pack est mis en avant (encadré sous l'accroche, première ligne du tableau des mods, badge de version).

## Magique 0.2.2 — lien vers l'IA selon la plateforme

Demande de l'utilisateur du 19/12 (« l'utilisateur Thunderstore reste sur Thunderstore et idem pour Nexus », puis « tu peux corriger Magique tout de suite ? »). Aucun changement de code ni en jeu : la version monte parce que le README de publication change (règle du cycle).

- **README de publication** : le lien vers l'IA de l'avertissement « REQUIRES / NÉCESSITE » mène à la page Thunderstore de l'IA ; `Construire-Paquets.ps1` le remplace par la page Nexus (mods/5) dans la description Nexus (voir « Pack 0.1.0 »).
- Le Complete Pack dépend maintenant de `KiwiSavage-CastleStoryRework_Magique-0.2.2`.

## Météo 0.1.2 — réglages présentés en tableaux dans la description

- **Description du mod** (`mods/Meteo/publication/README.md`, aussi page Thunderstore et Nexus) : les longs paragraphes
  « Settings » / « Réglages » sont remplacés par un tableau par section du fichier de réglages (Meteo, Phenomenes,
  EffetsDeJeu, Rendu, Interface, Brume, CielEtVent, SolMouille), avec colonnes réglage, défaut, plage et effet, en
  anglais puis en français ; la section Test est résumée en une phrase. Valeurs reprises des `Config.Bind` de
  `Plugin.cs`. Demande de l'utilisateur : « la description du mode météo doit être plus clair au niveau des
  paramètres, il faut que ce soit sous forme de tableau plutot ». Aucun changement de code.
- **Captures de la neige et du brouillard** (`docs/captures/weather-neige.jpg`, `weather-brouillard.jpg`, captures de
  l'utilisateur du 19/12/2026) recadrées sans l'interface du jeu, pour la **galerie d'images** du mod seulement (pas dans
  la description, à la demande de l'utilisateur). `outils/Convertir-Capture.py` reçoit l'option `--recadrage`.
- **Nouvelle image en tête de la description** (`docs/captures/weather-pluie-cristal.jpg`, capture de l'utilisateur du
  19/12/2026, recadrée sans l'interface) : des Bricktrons autour de leur cristal sous la pluie, reflétés dans une flaque.
  Elle remplace `weather-flaques-reflet.jpg` dans le README (« elle est plus jolie ») ; l'ancienne image reste dans le
  dépôt, car la description publiée de la 0.1.1 pointe encore vers elle.

## Logistique 0.1.3 — brouette réservée aux ouvriers, ordres de roue de la brouette, chantier de brouette, déchargement visible, escaliers, échelles hautes, pont-levis et herse, rails et wagons (version d'essai seulement)

Nécessite IA 0.41.2 (`SourceLiens.Pilote`) : dépendance relevée dans `Plugin.cs` et le manifeste.

- **Pont-levis, herse, rails et wagons hors de la version publiée** (demande de l'utilisateur du 19/12/2026 : « ca n'a pas été testé »). Interrupteur de compilation `Essai` dans `CastleStoryRework.Logistique.csproj` : par défaut (paquets, `Construire-Paquets.ps1`), `Passages.cs`, `PassageCsr.cs`, `PassageVisuel.cs`, `PassagesRoue.cs`, `Rails.cs` et `Wagon.cs` ne sont pas compilés, leurs réglages F1 n'existent pas, et un postfixe sur `LuaCrafting.Register` pose `CsrPassagesInactifs` et `CsrRailsInactifs` à vrai pour retirer leurs entrées du menu de construction (« Patch OK : LuaCrafting.Register (pont-levis, herse, rails et wagons absents du menu) »). `build.bat` compile la **version d'essai** (`-p:Essai=true`, constante `CSR_ESSAI`) pour les tests dans `work` ; son journal le dit (« Logistique : version d'essai … »). Les références depuis la brouette (`EstVoieOuWagon`, survol, messages réseau des wagons) sont sous `#if CSR_ESSAI`. `Construire-Paquets.ps1` refuse une DLL qui contient ce marqueur, pour Logistique comme pour le pack tout-en-un. README, CHANGELOG de publication, description Thunderstore et ligne du pack n'en parlent plus.

- **Trousse et pièces du mage sur un même râtelier** (relecture du râtelier mélangé, Magique 0.2.0). `HorsTrousse` ignore maintenant les objets déclarés hors du kit ordinaire (`Rateliers.HorsKit`, IA 0.41.2) : des pièces du mage ne complètent plus un kit d'artificier dans le calcul « trousse seule » (`KitSansTrousse`, `KitCompletPostfix`).
- **Un archer poussait encore une brouette** (test du 13/12). Cause : un ordre du joueur (déplacer, attaquer…) passait par-dessus le pilotage de la brouette, et un Bricktron qui n'était plus ouvrier pouvait encore être choisi. Préfixe sur `Labor.SendOrder` (« Patch OK : brouette, ordres du joueur reconnus (Labor.SendOrder) ») : un ordre du joueur libère la brouette (posée sur place, « X a reçu un ordre du joueur : brouette posée… »), nos ordres internes (dépôt, déplacement) sont marqués pour ne pas se déclencher eux-mêmes. Le choix d'un pousseur (`Dispo`) exclut les non-ouvriers, les Bricktrons sous ordre du joueur, ceux qui portent quelque chose et ceux qui travaillent. Une libération n'est pas comptée comme un échec de vidage. À la fin de la poussée, le contrôleur d'animation de l'ouvrier n'est remis que si le contrôleur actuel est bien celui de la poussée (sinon « a déjà un autre contrôleur »).
- **Le chantier de brouette n'était jamais construit.** Cause probable (à confirmer) : le dictionnaire d'adjectifs du plan, préchargé et partagé par les instances du jeu, gardait le coût de la palette copiée ; le correctif de 0.1.1 sur le récepteur ne suffisait pas. Le coût (3 planches + 1 rondin, plusieurs types acceptés, dictionnaire non préchargé) est réécrit sur **chaque** plan posé (postfixe `Blueprint.OnRequested`, puis `ResetDescriptions`). Journal : « chantier de brouette posé à … coût … reste … plusieurs ressources … » (postfixe `Blueprint.StateChange`) et « dépôt refusé (n/5) » quand le chantier refuse un matériau (postfixe `Recepteur.HasRoomFor`).
- **Déchargement visible.** Charges limitées à 4 objets par voyage (16 avant), durée minimale de 1,5 s par phase (garage, prise, dépôt), brouette garée à 3,5 m au plus du stockage ; une place de garage occupée par un objet (`VolumeRegistry`, propriété « occupe ») est refusée.
- **Brouette dans les escaliers (suite).** `OnStairs` repère un saut de position (plus de 3 m en moins de 0,5 s, téléportation) : palier remis à zéro et dénivelé ignoré 1 s (« X a sauté de d m : dénivelé ignoré pendant 1 s. »). La case **sous la brouette** compte aussi comme escalier ; l'exemption « escalade de terrain » ne vaut plus sur une marche. Diagnostic toutes les 10 s au plus (30 lignes) : « [Brouette] X : sous la brouette … (escalier oui/non), sous lui …, devant …, escalade … ». Les lignes « dénivelé sans escalier » vont jusqu'à 20 (5 avant).
- **Échelles : Bricktrons coincés en haut d'une colonne.** Colonne 528,140→149,602 (pied 528,138,602, mur « PPPPP ») : la 6e échelle, posée à y150, n'avait de cases d'accès que jusqu'à y140, à 2 cases au-dessus du sol : aucun ouvrier ne pouvait l'atteindre, et un lien partiel vers le haut est impossible (pas de nœud de chemin dans le vide). Les cases d'accès ajoutées au plan descendent maintenant à 24 cases (10 avant), soit une colonne d'une douzaine d'échelles (`Echelle.ProfondeurAcces` ; « cases d'accès ajoutées au plan (construction en colonne depuis le sol jusqu'à 24 cases, ou depuis le sommet) : n »). La ligne « pas de sol au-dessus du mur » donne la hauteur de la prochaine échelle et dit si elle est hors de portée. L'échelle déclare au plugin IA les Bricktrons qu'elle fait grimper (`Pilote`) : ils ne sont jamais « dégagés » pendant la montée. **Validé en jeu** par l'utilisateur le 19/12/2026 (« les correctifs des échelles hautes sont validés »).
- **Mémoire de 3,7 à 7 Go.** Aucune fuite trouvée dans le code des échelles (le balayage n'alloue qu'en cas de changement). Le journal montre « mémoire -4903 Mo, 1 passage(s) du ramasse-miettes » 3 s après une mise à jour des chemins : environ 5 Go de déchets libérés d'un coup. Hypothèse : le tas agrandi à l'avance par Perf (3,8 Go, maximum 6 Go) se remplit de déchets jusqu'au passage suivant du ramasse-miettes. Pour le vérifier, les 20 premières mises à jour des chemins sont toujours journalisées avec la taille du tas et le nombre total de passages (« … (tas N Mo, k passage(s) depuis le lancement) »).
- **Relecture.** (1) Un ordre du joueur ne libérait la brouette que pendant un vidage : il la libère maintenant dans tous les états où l'ouvrier la tient (poussée, retour, rapatriement, déplacement demandé, vidage) : brouette posée sur place, « X a reçu un ordre du joueur (…) : brouette posée sur place et libérée ». L'ouvrier n'est plus renvoyé à son ancien travail par-dessus l'ordre ; pendant un déplacement demandé, les relances de marche vers la nouvelle place ne remplacent plus un ordre du joueur, et un ouvrier sous ordre du joueur n'est plus choisi pour ce déplacement. L'ordre est mémorisé avec la brouette tenue à ce moment (une autre brouette n'est pas libérée), entrée oubliée à la libération ou à la fin du vidage. (2) La case sous la brouette ne compte comme marche que s'il y a aussi un dénivelé (0,15 au moins) ou une marche devant l'ouvrier : un ouvrier qui longe un escalier à plat ne pose plus sa brouette parce qu'il s'arrête un instant. (3) Le postfixe `Recepteur.HasRoomFor` (appelé pour tous les contenants) est retiré après ses 5 lignes de journal : « journal des dépôts refusés terminé (5 lignes) : patch de Recepteur.HasRoomFor retiré. ». (4) Les propriétés `DicoAdjectif` / `Preloaded` sont cherchées une seule fois ; absentes, un avertissement unique « … introuvable : le coût du chantier de brouette peut revenir à celui de la palette ».
- **Ordres de roue sur la brouette** (fiche `docs/design/brouette-menu.md`). Avant, le joueur ne pouvait que déplacer la brouette : elle se vidait seule au bout de quelques secondes, même à moitié vide, et revenait toujours vers son abri. La roue de la brouette gagne trois cases, après « Déplacer » : **Attendre qu'elle soit pleine** / **Vider dès que possible** (bascule : la brouette ne part vider que pleine ; les autres raisons de partir restent), **Laisser ici** (pose la brouette sur place, libère l'ouvrier, et cette place devient son point de retour ; pendant un vidage, le vidage se termine d'abord et seul le point de retour change, « point de retour changé, vidage en cours terminé d'abord ») et **Vider** (vidage vers le stockage le plus proche ; le vidage est lancé même si la brouette n'est pas pleine, et n'attend son propre ouvrier que 5 s avant d'en prendre un autre). Commandes `Event_CsrBrouette_*` et conditions `Condition_CsrBrouette_Ordres` / `_AttendrePleine` enregistrées dans la table des instructions de la roue (`BrouetteOrdres`), boutons et textes EN/FR ajoutés par les superpositions (`PieMenu_Buttons`, `PieMenu_Menus`, `language.csv`). Hôte seulement : un invité voit « Seul l'hôte peut donner cet ordre à la brouette. » (messages du bandeau en français ou en anglais selon la langue du jeu, à y = 88 sous Météo et le portail). Le mode n'est pas sauvegardé : chaque brouette repart au mode par défaut au chargement. Réglages F1 (section Brouette) : `OrdresRoue` (vrai ; faux masque les trois cases) et `AttendrePleineParDefaut` (faux). Non fait : l'état du mode dans l'infobulle de la brouette (mécanisme d'infobulle non trouvé).
- **Relecture des ordres de roue.** (1) « Laisser ici » pendant un vidage appelait `Free` sans la précaution de `PlusOuvrier` : l'ouvrier gardait l'objet en main, son ordre était écrasé par `Restore` et le vidage repartait 20 s plus tard. Pendant un vidage, seul le point de retour change ; ailleurs, `Free` est appelé sous `_liberation`. (2) Les commandes sont aussi enregistrées au premier test du tag « Brouette » (postfixe `UISelectable.CheckTag`, « Patch OK : UISelectable.CheckTag (ordres de la roue de la brouette …) ») : la roue ne s'ouvre plus avant elles. (3) « Vider » teste les stockages avec un ouvrier de la colonie de la brouette (ou de son abri). (4) Un clic droit sur une brouette hors sélection ne donne l'ordre qu'à elle, pas aux brouettes sélectionnées. (5) Mode et vidage demandé remis à zéro dans `OnDisable` (objets réutilisés).
- **Multijoueur : poignée de main des brouettes** (message 9438, modèle `MeteoNet`). Avant, l'hôte envoyait les positions (9431) à tous, y compris à un invité sans le plugin (« Unknown message ID » chez lui, et la suite du paquet perdue). Un invité qui a Logistique s'annonce, dans un paquet à part, à 2 et 12 s puis toutes les 20 s pendant 5 min, jusqu'à l'accusé de l'hôte ; l'hôte enregistre le gestionnaire dès que le serveur est actif (revérifié chaque seconde), n'envoie qu'aux connexions annoncées (`conn.Send`, un message réutilisé au lieu d'un par brouette), renvoie toutes les positions à un invité qui s'annonce, et signale après 60 s une connexion muette (journal et bandeau « Un joueur n'a pas le plugin Logistique : il ne voit pas les brouettes bouger. »). Tous les joueurs doivent toujours avoir le plugin (objet réseau de la brouette inconnu sans lui). Contre-relecture : délai de 60 s compté depuis `isReady`, client local de l'hôte jamais compté comme invité, clients des parties quittées oubliés, annonces relancées si le même client se reconnecte, positions déjà envoyées oubliées à l'arrêt du serveur.
- **Outils améliorés** (fiche `docs/design/outils-ameliores.md`, nouveau fichier `OutilsAmeliores.cs`). Avant, la forge ne servait qu'aux armures et aux engrenages, et un ouvrier travaillait toujours au même rythme. Deux recettes de forge (n° Lua 102 et 103, libres) : **trousse d'outils de fer** (2 fer, 2 blocs de planches, travail 6) et **trousse d'outils renforcés** (4 fer, 1 engrenage, 2 blocs de planches, travail 10). Une trousse est un clone de la sacoche d'artificier (`CsrTrousseFer`, `CsrTrousseRenforcee`) rendu « esthétique » (`Tool.Aesthetic`) : elle ne change pas le métier (`Occupation` lit `ToolStatistics`, qui l'ignore), `DropUnrelatedTools` ne la lâche pas et elle n'occupe pas l'inventaire (`CanChopTrees` reste possible). Un ouvrier qui en porte une prend des outils clonés et teintés (gris acier / acier bleui : `CsrHacheFer`, `CsrPiocheFer`, `CsrMarteauFer`, `CsrHacheRenforcee`, `CsrPiocheRenforcee`, `CsrMarteauRenforce`). Les outils du travail viennent de `WorkNodeGenerator.Work` (`EquipMagicalTool(clé)`) et de `ToolNode.GoEquipBestToolOfType` (`SelectBestTool` → `HasTool` → `SpawnEquip`) : préfixes sur `EquipMagicalTool` et `SpawnEquip` (variante du palier), postfixe sur `HasTool(clé)` (vrai seulement pour la variante du palier : l'outil change au geste suivant quand on prend ou rend une trousse), préfixe sur `UnequipTool(clé)` (range la variante portée), postfixe sur `SelectBestTool` (un clone redevient l'outil d'origine). Palier lu dans les 8 emplacements du sac, gardé 2 s et relu à chaque `CompileToolStatistics`. **Cadence** : toutes les 0,25 s, la vitesse de l'`Animator` d'un porteur passe à k (`MultiplicateurFer` 1,5, `MultiplicateurRenforce` 2) quand son état `WorkState` est hache ou pioche, et marteau ou engin de siège si `AccelererConstruction` ; retour à 1 dès qu'il en sort (une échelle qui fait grimper l'ouvrier garde la main, `Echelle.Boost`). Les coups étant des événements d'animation, le délai anti-doublon (`AnimationEvent.SleepDelay`, postfixe `AnimationEventBoard.NewEvent`) est divisé par k. **Râtelier** : le jeu ne donne un kit complet qu'aux soldats ; un ouvrier sans trousse cliqué sur un râtelier qui en contient une reçoit l'ordre `GoEquipRackContent` (postfixe `ToolRack.GetContextualActionFor`), `CanEquipRackContent` l'accepte et `GetKit` ne lui donne que la meilleure trousse pendant `EquipRackContent`. Recettes publiées dans le Lua au chargement (`LuaCrafting.Register`, `Recipe.CsrTrousseFer`, globales `CsrRecipeTrousseFer` / `CsrRecipeTrousseRenforcee`, infobulle `CsrTexteTrousse` avec le multiplicateur du réglage), forge et noms ajoutés par les superpositions (`Meta_Operable`, `Meta_Recipe`, `language.csv` EN/FR), icônes de sacoche teintées. Clones revérifiés toutes les 5 s (fabrique recréée au chargement). Ouvriers exclus (`Ouvriers.EstExclu`) : outils d'origine. Réglages F1, section « Outils améliorés » : `Activer` (vrai), `MultiplicateurFer` (1,5 ; 1 à 3), `MultiplicateurRenforce` (2 ; 1 à 4), `AccelererConstruction` (vrai). Écarts à la fiche notés dans sa section « Écarts à la conception ».
- À observer (outils) : « Patch OK : outils améliorés (…) » (12 lignes), « [Outils] clones créés : 2 trousses, 6 outils (trousses depuis …) ; recettes C# n° 245 et 240. », « [Outils] recettes 102 et 103 ajoutées à la forge. » ; les deux trousses dans la forge avec leur icône et le bon multiplicateur dans l'infobulle ; un ouvrier cliqué sur le râtelier prend la trousse, son outil change de couleur au geste suivant et il abat / mine visiblement plus vite ; « [Outils] coups accélérés : N (palier 1), M (palier 2) » ; pas de soldat qui prend une trousse ; sauvegarde puis chargement avec une trousse portée.
- À observer : un ouvrier qui pousse une brouette (au travail, en retour ou en déplacement demandé) et reçoit un ordre du joueur (ou devient archer) la pose sur place et obéit sans revenir à la brouette ; un ouvrier qui longe un escalier à plat garde sa brouette ; plus aucun archer avec une brouette ; un chantier de brouette posé donne la ligne « chantier de brouette posé » puis « brouette construite » ; « prend n objet(s) » avec n ≤ 4 et des allers-retours visibles ; aucune brouette dans un escalier (lignes « sous la brouette », « a sauté de ») ; une colonne d'au moins 6 échelles se construit jusqu'en haut ; aucune ligne « [Arrêts] … dégagé » pour un Bricktron qui grimpe ; lignes « [Échelle] mesure : 3 s après la mise à jour des chemins … (tas N Mo …) » : le tas doit retomber après un passage du ramasse-miettes. Ordres de roue : « Attendre qu'elle soit pleine » garde une brouette à 3 blocs posée plus de 60 s ; « Laisser ici » pendant un vidage laisse finir le déchargement, puis la brouette revient à la place choisie ; « Vider » sur une brouette vide affiche « La brouette est vide. ». En multijoueur : chez l'invité « [Brouette] réseau : annonce à l'hôte » puis « l'hôte a Logistique (accusé reçu …) » ; chez l'hôte « la connexion n° N a Logistique » et les brouettes bougent chez l'invité.
- **Relecture des outils améliorés.** (1) Bloquant : une trousse pouvait compléter un kit de soldat au râtelier (le jeu compte tout accessoire). `ToolRack.GetKit` et `HasFullKit` reçoivent un postfixe qui retire les trousses des kits de soldat ; la recherche automatique d'outil (`Knowledge._ClosestToolFrom_Test`) ne propose plus une trousse à un soldat. (2) Recettes C# de la forge à numéro fixe 245 (fer) et 240 (renforcée), calculé par `Fabrique.IdRecetteStable`, au lieu d'un numéro attribué à la volée (les numéros Lua restent 102 et 103) (aide `Fabrique.RecetteStable` de l'IA 0.41.2). (3) Un coup n'est compté dans le relevé qu'une fois l'accélération réellement appliquée. (4) `ReviveTime` lu et écrit par méthode dynamique (plus de réflexion à chaque coup). (5) Liste des personnages partagée avec l'échelle (`Echelle.Personnages`). (6) Infobulle des trousses neutre : « abat, creuse, mine et terrasse k fois plus vite » (plus de « réparer », qui dépend du réglage `AccelererConstruction`). (7) Description Thunderstore en anglais, moins de 250 caractères, qui cite les outils améliorés. (8) Réglage `Activer` : « pris en compte au prochain chargement d'une partie (au plus tard au redémarrage du jeu) ».
- À observer (relecture) : un chevalier ou un archer ne prend jamais de trousse au râtelier et son kit reste complet sans elle ; « [Outils] clones créés : 2 trousses, 6 outils (trousses depuis …) ; recettes C# n° 245 et 240. » à chaque partie, mêmes numéros d'une partie à l'autre.
- **Textes selon la langue du jeu** (`Commun/Langue`, voir Perf 0.9.2) : bandeau de la brouette (même erreur de détection que Météo, corrigée) ; noms du menu de construction « Échelle », « Demi-échelle », « Brouette » passés par `language.csv` (nouvelles clés `##gamemenu_constructionwheel_csr_echelle` / `_demiechelle` / `_brouette`, en anglais Ladder / Half Ladder / Wheelbarrow) : blocs 3 et 4 de `Meta_Structure.lua` (aussi sur les copies déjà patchées), `@DEJA` ajoutés aux blocs 1 et 2, bloc 4 des deux `language.csv`. Reste en français : le nom de l'abri à brouettes (`__CUSTOMNAME` du plan `AbriBrouettes/meta.json`, sans clé de traduction). À observer : noms anglais dans le menu de construction d'un jeu en anglais, accents en français.
- **Pont-levis et herse** (fiche `docs/design/pont-levis-herse.md`, demande du 13/12 ; nouveaux fichiers `Passages.cs`, `PassageCsr.cs`, `PassageVisuel.cs`, `PassagesRoue.cs`). Avant, le seul moyen de fermer une entrée était la porte verrouillée, qui laisse passer ses propres Bricktrons, et rien ne franchissait un fossé de façon mobile. Deux structures copiées de la porte lourde (`Blueprints.HeavyDoor`, composant `Brix.Legacy.Porte`) : **`CsrPontLevis`** et **`CsrHerse`**, dans le menu de construction à côté de la porte lourde (bloc 5 de `Meta_Structure.lua`, noms `##gamemenu_constructionwheel_csr_pontlevis` / `_csr_herse` en EN/FR). Le prefab `DrawBridge` du jeu n'est pas utilisé (sa présence est seulement notée au journal). Apparence générée en cubes (`PassageVisuel`) : rendu d'origine masqué, cadre en bois, tablier de planches (pont) pivotant sur sa charnière, grille de fer (herse) qui monte et descend ; bois commun de l'IA (`Fabrique.Bois`, UV refaits avec `BoisRepris`). Chemin : le pont ajoute 4 cases de tablier devant la porte (largeur de la porte, au niveau de son bas, `walkable` + `occupe`, sans besoin d'appui) ; relevé, ces cases sont retirées des cases praticables du recherche-chemin (`TestPathfinding.WalkableVolumeVoxels` + `DirtyVoxels`) et la porte est fermée et verrouillée ; abaissé, elles sont remises. La herse est une porte fermée et verrouillée : la porte est mise en mode manuel (`_manuelMode`), où le jeu ne laisse passer personne quand elle est fermée, et ses ouvertures automatiques sont coupées (préfixes `Porte.OnDoorUseRequest` et `Porte.AutomateDoor`). Ordres : roue propre (étiquette `CsrPassage` au lieu de la roue de la porte, menu `CsrPassage`, boutons Lever / Abaisser le pont, Lever / Baisser la herse dont le libellé suit l'état ; commandes `Event_CsrPont_*` / `Event_CsrHerse_*`, conditions `Condition_CsrEstPont` / `Condition_CsrPassage_Ferme`). L'ordre passe par `Porte.locked` : préfixe du setter chez l'hôte (`PassageCsr.Ordre`) ; chez un invité, le jeu envoie `CmdLockDoor`, l'état revient par les variables synchronisées de la porte : **le message réseau 9437 réservé n'est pas utilisé**. Relever le pont attend au plus `AttenteLibre` s que les Bricktrons alliés quittent le tablier (les ennemis ne la retardent pas) ; l'abaisser prend `DureeManoeuvre` s, passage fermé jusqu'à la fin ; la herse tombe en 1,5 s après au plus 5 s d'attente. Coût : pont 12 planches + 4 fer, herse 4 planches + 8 fer (réécrit sur chaque plan posé, postfixe `Blueprint.OnRequested`) ; herse 150 % des points de vie de la porte lourde. Les Bricktrons sélectionnés réagissent au passage comme à une porte (menus `Knight`, `Builder`, archers). Réglages F1, section « Pont-levis et herse » : `Activer` (vrai ; faux = absents du menu au prochain chargement par la globale Lua `CsrPassagesInactifs`, ceux déjà construits restent ouverts), `DureeManoeuvre` (9 s, 2 à 30), `AttenteLibre` (10 s, 0 à 30), `SoliditeHerse` (150 %, 50 à 300). Choix faits sur les questions ouvertes de la fiche : `docs/QUESTIONS.md` (14/12). **Non fait** : la chute des ennemis restés sur le tablier n'est pas codée (relecture du 14/12 : seules les cases praticables sont retirées ; promesse retirée des infobulles et du README, à voir en jeu) ; l'état n'est pas sauvegardé (au chargement, pont abaissé et herse levée) ; pas de son propre ; taille fixe.
- À observer (pont-levis et herse) : « Patch OK : Pont-levis et herse (plans, roue, chemin) », « Patch OK : UISelectable.CheckTag (roue du pont-levis et de la herse …) », « [Passages] DrawBridge prefab : … », « [Passages] CsrPontLevis : porte d'origine profondeur …, largeur …, hauteur … », « [Passages] apparence … », « [Passages] pont-levis (structure) : n case(s) de tablier ajoutée(s) », « [Passages] structure créée : plan … » (deux fois), puis en jeu « Patch OK : Pont-levis et herse, ordres de roue », « [Passages] Pont-levis N : prêt (hôte, abaissé, k case(s) de tablier) » sans avertissement « case(s) de tablier trouvée(s) … attendue(s) », « … : relevé (k cases) », « … : abaissé (k cases) », « Herse N : baissée » / « levée ». À vérifier à l'œil : l'orientation du tablier (devant la porte, du côté choisi au placement) et de la grille, qu'un Bricktron ne passe plus pont relevé ou herse baissée, ce que devient un ennemi resté sur le tablier (chute non codée), que le coût affiché est le bon, que la roue de la porte ne s'ouvre plus sur ces structures ; en multijoueur, l'ordre d'un invité est suivi et l'animation se voit chez les deux.
- **Rails et wagons (V1)** (fiche `docs/design/rails-wagons.md` ; nouveaux fichiers `Rails.cs`, `Wagon.cs`). Avant, tout le transport passait par les bras des Bricktrons ou la brouette, sans voie fixe entre une mine et un stockage lointain. Trois plans dans le menu de construction (groupe de la brouette) : **Rail** (1 planche + 1 fer), **Rail en pente** (même coût, relie deux niveaux d'une case) et **Wagon** (6 planches + 2 fer, 24 objets). Ce sont des copies de la palette (`CsrRail`, `CsrRailPente`, `CsrWagon`, objets et plans), créées à chaque partie même réglage coupé pour que les sauvegardes se chargent ; seules les entrées du menu dépendent de `Activer` (globale Lua `CsrRailsInactifs`). Les rails sont des palettes fermées au stockage (postfixe `Recepteur.HasRoomFor`) avec un maillage généré (droit, courbe à 90°, pente) ; les rails voisins forment des **voies** : une chaîne d'au moins 2 rails avec exactement 2 bouts (le sens de la pente est trouvé seul). Le **chargement** se fait au bout le plus éloigné d'un stockage (revu toutes les 10 s) : le wagon y est ouvert au rangement et les porteurs qui passent (mineurs, bûcherons) y déposent leur charge s'il est nettement plus proche que le stockage (postfixe `BestRecepteurToStore`, priorité basse). Départ au seuil (`SeuilWagon`, 16) ou après `DelaiDepart` (30 s) sans nouveau chargement : un ouvrier libre (même faction, pas d'ordre du joueur, mains vides, de préférence oisif) vient le **pousser** le long de la voie ; à l'autre bout, les ouvriers le vident dans le stockage le plus proche à `DistanceStockage` cases (12) par charges de 4, puis il revient. Roue du wagon (étiquette `CsrWagon`, `WagonOrdres`) : « Partir maintenant », « Attendre qu'il soit plein » / « Partir dès que possible », « Vider » (hôte seulement). Un rail détruit ou une voie modifiée arrête le wagon et libère l'ouvrier. Multijoueur : wagons pilotés par l'hôte ; positions envoyées aux invités annoncés par le message des brouettes (n° 9431, nouveau type d'objet), aucun nouveau numéro réseau ; ordres de roue **hôte seulement**. Réglages F1, section « Rails et wagons » : `Activer`, `CapaciteWagon`, `SeuilWagon`, `DelaiDepart`, `VitessePoussee`, `DistanceStockage`. `Brouette.cs` : quelques méthodes passées `internal` (réutilisées par les wagons), wagons et rails exclus du stockage des brouettes. Non testé en jeu ; écarts à la fiche notés à la fin de `docs/QUESTIONS.md` (wagon hors rail inerte avec un message au lieu d'un fantôme rouge, capacité approchée, voie avec croisement ou boucle inutilisable).
- À observer (rails et wagons) : « Patch OK : Rails et wagons (plans, voies, poussée) » (sinon « Patch partiel (n/7) »), « Patch OK : Rails et wagons, ordres de roue (partir, attendre plein, vider) », « [Rails] plan CsrRail … », « [Rails] Voie n : k rails, terminus (x,y,z) – (x,y,z) (chargement au premier, déchargement au second). », « [Rails] Wagon n : départ (k objets) », « arrivé », « déchargé », « retour », « arrêt : rail manquant (x,y,z) » ; aucune exception « [Rails] » ; le wagon glisse sans saccade chez un invité ; un wagon posé à côté d'une voie affiche « Le wagon doit être posé sur un rail. » ; avec `Activer` faux, les trois plans disparaissent du menu et un wagon déjà posé ne bouge plus ; une partie sauvegardée avec des wagons chargés se recharge avec leur contenu.
- **Relecture (rails et wagons).** (1) Les objets `CsrRail`, `CsrRailPente`, `CsrWagon` sont recréés à chaque chargement (la fabrique peut avoir été refaite ; `Objet` repart si la clé existe). (2) Pousseur détruit en route : l'entrée de `_pousseurs` est retirée avant tout autre test (comparaison `ReferenceEquals`), `Choisir` et `Decharge` libèrent le wagon dont le pousseur a disparu, et les clés mortes sont purgées toutes les 10 s : plus de fuite ni de réflexion permanente dans le postfixe `CanRun`. (3) `OnEnable` remet tout l'état du wagon à zéro (attente du plein, départ, vidage, compteur, avertissement hors rail, position sur la voie, échéances, pousseur) : un wagon réutilisé par le pool repart propre. (4) Nouveau postfixe `Recepteur.Carries(Ressource)` : les Bricktrons ne puisent plus dans un wagon en chargement ou en route (`Knowledge.ClosestObjectToPickup`, et aussi les appels Lua de `Carries`) ; seul l'état de déchargement l'autorise, le vidage par charges de 4 passant par `Transactor.Take` n'est pas touché. Le total des patchs passe à 7. (5) `PlanRecuPostfix` ne force plus la transformation d'un plan relâché (`Released`) ou de destruction. (6) `HasRoomForSomeOf` appelé directement (méthode publique, plus de tableau d'arguments à chaque test). (7) Positions de wagons envoyées aux invités (`_sentW`) oubliées quand un wagon est désactivé. (8) Mesure des marcheurs de la brouette dans son propre `try`. (9) Journal de la roue : « Partir dès que possible », comme le menu. (10) Commentaire de dépendance : IA 0.41.2 pour `SourceLiens.Pilote` et `Ouvriers.Exclus`.

- **Forge : `KeyNotFoundException` dans `RecipeDisplay.DisplayOf`** (partie du 16/12, à chaque changement de file ou d'inventaire de la forge). `DisplayOf` lit le dictionnaire statique `RecipeDisplay.displays` (clé d'objet → affichage sur l'établi) sans `TryGetValue`, et les trousses `CsrTrousseFer` / `CsrTrousseRenforcee` n'y sont pas. Préfixe `OutilsAmeliores.DisplayOfPrefix` : pour une clé absente, il prête l'affichage du modèle cloné (la sacoche pour les trousses), sinon renvoie `null`, que `DisplayObject` accepte (rien sur l'établi). Une ligne par clé : `[Outils] affichage de forge pour Accessories.CsrTrousseFer : celui du modèle …`. Journal : `Patch OK : outils améliorés (affichage de la forge pour les trousses)`. À observer : mettre une trousse en file à la forge, plus aucune `KeyNotFoundException` dans `output_log.txt`, la sacoche s'affiche sur l'établi pendant la fabrication.
- **La trousse d'outils ne se fabriquait pas** (retour du 18/12 : « la trousse d'outils n'a pas l'air de se fabriquer » ; journal : recettes 245/240 enregistrées, reliées et publiées à la forge, `DisplayOf` appelé pour `CsrTrousseRenforcee`, donc une trousse renforcée mise en file, puis plus rien et aucune erreur). Cause : la forge d'origine ne connaît que le fer (KnightKit, Cog). Sa capacité (`Recepteur.BaseCapacity`) ne prévoit ni planches ni engrenage, n'accepte peut-être qu'une sorte de ressource à la fois, et le plafond des ingrédients à aller chercher est figé à la création de la station (`CraftingInventory._resourceCap`, plus grande quantité de ressource de la capacité, appliqué par `CapAt`). Or le jeu ne fait travailler un ouvrier que si tous les ingrédients sont dans la station et que le produit y a sa place ou est posé à côté (`CraftingStation.NeedsWork` → `Recipe.HasIngredientsIn`, puis `DropOnCompletion` ou `Recepteur.HasRoomFor(Creates)`) : les planches, l'engrenage et le 3e/4e lingot ne pouvaient pas être livrés, la recette restait en file sans opérateur (même cause que la fournaise magique de Magique, v0.36.9). Correctif (`OutilsAmeliores`, postfixe `CraftingStation.Initialize` limité aux forges, puis revérification toutes les 5 s) : chaque forge accepte fer 4, engrenage 1, planches 2 (`Fabrique.DescSet`) et plusieurs ressources à la fois (`AcceptMultipleResourceType`), son plafond d'ingrédients est relevé (`_resourceCap`, puis `RefreshAmounts`) ; les deux recettes de trousse passent en `DropOnCompletion` : la trousse finie est posée à côté de la forge, et `NeedsWork` ne demande pas sa place. Aucun adjectif de produit n'est ajouté à la forge (relecture : elle aurait accepté de vraies sacoches, et le test de place ne portait que sur l'épée). Avec `Activer` faux, rien n'est touché : chaque forge reprend sa capacité, son option « plusieurs ressources » et son plafond d'origine (copie prise avant la première modification), et les recettes leur `DropOnCompletion` d'origine. Effet de bord connu : un ouvrier qui porte des planches, cliqué sur une forge, peut les y déposer ; la forge (`AutoStore`) les fait ressortir. Journal (plafonné à 40 lignes, puis « lignes suivantes tues ») : début de fabrication (`Forge.OnWorkStarted`, une fois par recette, avec l'ouvrier), fin (préfixe `CraftingLabor.FinishRecipe` : rangée dans la forge ou posée à côté, relancée si la recette est en boucle), et, chez l'hôte, une ligne si une trousse en file ne progresse plus depuis 60 s, avec la raison (ingrédients manquants dans la forge, place du produit, ce qui reste à chercher, opérateur, capacité ; une raison inchangée n'est pas répétée).
  - À observer : « Patch OK : outils améliorés (forge : place des ingrédients et des trousses) », « (journal : début de fabrication d'une trousse) », « (journal : fin de fabrication d'une trousse) » ; au chargement, une ligne « [Outils] forge « … » : accepte maintenant les ingrédients des trousses (…). Capacité avant […], après […]. » (avec « la trousse sera posée à côté de la forge ») ; une trousse en file : un ouvrier apporte fer, planches (et engrenage), frappe à la forge, puis « début de fabrication » et « fin de fabrication …, posée à côté de la forge » ; la trousse apparaît au sol à côté de la forge, puis un ouvrier la porte au râtelier. Une vraie sacoche portée, cliquée sur la forge, n'y est pas déposée. Avec `Activer = false` (redémarrage ou F1) : « [Outils] forge « … » remise comme à l'origine (Activer = false) : accepte […] » et la forge ne prend plus que du fer. Si rien ne se passe : la ligne « ne peut pas démarrer depuis … s (…) » dit ce qui manque. Les chevaliers (KnightKit) et engrenages se fabriquent toujours.
- **Trousse fabriquée mais invisible et jamais rangée au râtelier** (retour du 18/12 : « le kit est fabriqué mais n'est pas visible et pas entreposé dans les rateliers », « aucun kit ne sort de la forge » ; journal : « fin de fabrication d'une trousse d'outils de fer (recette n° 245), posée à côté de la forge »). Le correctif précédent posait la trousse au sol (`DropOnCompletion` → `Recipe.DropAll` → `Recepteur.ScatterObjects`) : une sacoche hors de tout porteur ou râtelier n'a pas de rendu, et aucun ouvrier ne ramasse un accessoire au sol ; la trousse était perdue. La trousse reste maintenant dans la forge (`DropOnCompletion` d'origine, faux), comme les pièces du kit de chevalier et du kit de mage, et les ouvriers la portent au râtelier. `NeedsWork` demande alors sa place (`Recepteur.HasRoomFor(Creates)`) : si la capacité de la forge ne la prévoit pas (`HasBaseRoomFor`), ses adjectifs hors ressources y sont ajoutés en quantité 1 (`PlaceTrousses`, une ligne « [Outils] forge : la trousse […] n'avait pas sa place dans la forge … » le cas échéant). La forge est ajustée une fois les trousses clonées (au plus tard 5 s après sa création). Une trousse déjà posée au sol dans une partie en cours reste perdue.
  - À observer : voir l'entrée suivante.
- **Trousse coincée dans la forge, trousse suivante bloquée** (retour du 18/12 : « j'ai lancé la fabrication d'un kit avancé » ; journal : « la trousse d'outils renforcés (recette n° 240) ne peut pas démarrer depuis 60 s (recette commencée, plus de progrès ; ingrédients complets ; pas de place pour le produit ; … accepte [Outil -> 0, …]) »). Aucun ouvrier ne sort la trousse finie de la forge (contrairement aux pièces du kit de chevalier) : elle reste invisible dans la forge, occupe sa seule place d'outil, et `NeedsWork` refuse la trousse suivante faute de place. Correctif (`OutilsAmeliores.SortirTrousses`, chez l'hôte, toutes les 5 s avec la revérification des forges) : une trousse présente dans une forge est rangée directement dans le râtelier (`ToolRack`) de la même colonie (`Brouette.FactionDe`) le plus proche dont le `Recepteur` a de la place (`HasRoomFor`), par `Recepteur.AddObject` (changement de parent, synchronisé par le `GenericParentTracker` du jeu). Une seule trousse par passage (la suivante 5 s plus tard), dans un râtelier de la même colonie seulement (forge sans colonie lue : râteliers sans colonie). Sans râtelier libre, elle reste dans la forge et une ligne le dit (nouvel essai toutes les 30 s). Une trousse déjà coincée dans une forge d'une partie sauvegardée en sort au chargement. La ligne de blocage donne aussi le contenu de la forge (« contient […] »).
  - À observer : « [Outils] forge « … » : Accessories.CsrTrousse… rangée dans le râtelier « … » (N m) » au chargement (trousse déjà coincée) puis après chaque fabrication ; la trousse renforcée en file démarre ensuite ; la trousse est visible dans le râtelier et un ouvrier cliqué dessus la prend. Sinon : « … reste dans la forge, aucun râtelier dans la colonie / aucun des N râteliers n'a de place ». Les kits de chevalier et les engrenages se fabriquent toujours.
- **Porteur de trousse : pose du sac sans sac visible** (retour du 18/12 : « la trousse était bien au ratelier et le bricktron a miner plus vite, par contre il avait la main sur l'épaule comme s'il tenait le sac rempli de ressource mais le sac n'était pas visible »). Cause (code décompilé de `Toolbag`) : `Interaction.UpdateCarrying` règle la pose (`CarryMode`, `TakeType.Bag`) puis demande `Toolbag.EquipMagicalTool(Accessories.Bag)`, qui n'équipe rien si l'emplacement du sac porte un « vrai » outil (`HasRealToolAt`). La trousse, copie non magique de la sacoche (`Accessories.Sachel`), occupe cet emplacement : le sac est refusé, la pose reste. Correctif (`OutilsAmeliores.PlacerTrousse`, à la création des clones) : si l'emplacement de la trousse est celui du sac de portage ou d'un objet tenu (`Accessories.Bag`, `Accessories.Held*`), le `Grip.PropSlot` du modèle cloné passe au premier emplacement libre parmi Front, Neck, LeftFoot. Réglé sur le modèle : identique chez tous les joueurs et pour les trousses des sauvegardes.
  - À observer : « [Outils] CsrTrousseFer : emplacement X → Front, pour laisser la place au sac de portage (Bag …) » (ou « emplacement X gardé » : la cause serait alors ailleurs) ; un porteur de trousse qui mine montre le sac de minerai sur le dos et la trousse ailleurs sur le corps (dire où et si c'est vilain) ; le minage reste accéléré.
- **Reposer sa trousse au râtelier** (retour du 18/12 : « le bricktron avec la sacoche dans le dos ne peut pas se déséquiper »). Le jeu ne propose « ranger au râtelier » (`GoStoreInRack`) qu'aux soldats : `ToolRack.GetContextualActionFor` donne à un ouvrier « vider le râtelier » ou « s'équiper du kit ». Nouveau postfixe `RangerTroussePostfix` : un ouvrier qui porte une trousse, cliqué sur un râtelier de sa faction qui a de la place pour elle, reçoit l'ordre `GoStoreInRack` (sauf s'il porte des ressources : il les range d'abord, comme dans le jeu). Le rangement est celui du jeu (`ToolNode.StoreToolsIn`) avec deux préfixes : `PlaceTroussePrefix` (`Recepteur.HasRoomForAllOf` d'un râtelier ne compte que les trousses du sac : la hache et la pioche, outils « magiques », le feraient échouer) et `DepotOutilPrefix` (pendant ce rangement, `ToolRack.StoreFromToolBag` ne prend que la trousse). `CompileToolStatistics` vide le cache du palier : outils d'origine au geste suivant.
  - À observer : « [Outils] X a reposé sa trousse (palier n) dans le râtelier « … » : outils d'origine au prochain geste. » ; ou « X ne peut pas reposer sa trousse sur « … » : pas de place pour la trousse / râtelier d'une autre faction. » (une ligne par ouvrier, râtelier et raison) ; l'ouvrier garde sa hache et sa pioche.
- **Archer porteur de trousse qui ne peut plus se déséquiper** (retour du 18/12 : « j'ai un bug avec un porteur de kit, qui a équipé un archer mais ne peut plus se déséquiper » ; journal : 836 fois « [Outils] Micro n'a pas pu reposer sa trousse dans « Toolrack (2) » (rangement accepté, palier après : 1). »). Cause (code décompilé de `Toolbag`) : `Toolbag.Tools(ref liste)` omet par défaut les outils esthétiques, donc la trousse (`Tool.Aesthetic`). Le filtre « trousse seule » de l'entrée précédente s'appliquait à tout porteur : pour l'archer, `HasRoomForAllOf` et `StoreFromToolBag` ne voyaient que l'arc, le carquois et le chapeau, `DepotOutilPrefix` les refusait tous, la trousse n'était jamais rangée (le jeu ne la voit pas), `StoreToolsIn` répondait vrai et `GoStoreTools` (qui boucle tant que le Bricktron n'est pas redevenu ouvrier) recommençait sans fin. Le rangement d'un ouvrier n'a d'ailleurs jamais abouti (aucune ligne « a reposé » au journal). Correctifs (`OutilsAmeliores.cs`) : (1) filtre « trousse seule » réservé aux ouvriers (`EstOuvrier`, `PlaceTroussePrefix` teste la place de la trousse elle-même) ; les autres métiers rangent leur équipement comme dans le jeu, puis `RangementPostfix` range aussi la trousse, explicitement (`StoreFromToolBag(trousse)`, après le jeu à cause de l'exclusivité du râtelier), s'il reste de la place, sinon elle reste dans le sac, sans bloquer (une ligne par Bricktron et râtelier). (2) À la source : un porteur de trousse qui prend un kit de soldat (`PriseRatelierPostfix` sur `EquipRackContent`, hôte seulement) repose sa trousse dans le même râtelier s'il a la place, sinon dans le râtelier libre le plus proche de sa colonie à moins de 15 m (`RatelierLibre`, la trousse change de conteneur sans transport), sinon la garde dans son sac ; jamais au sol (une trousse au sol est invisible et perdue). (3) Garde-fou : un ouvrier dont la trousse n'est pas rangée fait échouer l'ordre (`StoreToolsIn` → faux, l'ordre du jeu s'arrête sur `StorageBecameFull`) au lieu de boucler ; journal : un avertissement au premier échec, puis un bilan par minute au plus (`NoterEchec`). Limite connue : si une pièce d'un kit demande l'emplacement du cou occupé par une trousse gardée dans le sac, le jeu ne l'équipe pas (sans perte).
  - À observer : plus de répétition de « n'a pas pu reposer sa trousse » ; un porteur de trousse qui prend un kit d'archer : « [Outils] X a pris un kit de soldat au râtelier « … » : trousse reposée dans « … » » ; un soldat ou archer qui se déséquipe redevient ouvrier ; s'il porte encore une trousse : « … a reposé sa trousse … avec le reste de son équipement » ou « … sa trousse reste dans son sac » ; un ouvrier qui repose sa trousse : « a reposé sa trousse (palier n) », ou un seul avertissement « ordre annulé, il garde sa trousse » puis au plus un bilan par minute. Sauvegarde bloquée (Micro, archer avec trousse) : jeu fermé, installer la nouvelle DLL, charger ; Micro range son kit au râtelier (clic droit sur un râtelier vide de préférence), sa trousse aussi s'il reste de la place ; sinon, redevenu ouvrier, clic droit sur un râtelier vide pour la reposer.
- **Chantier de brouette : journal de construction** (rapports du 18/12 17:40 et 17:51 : « brouette construite à (0, 0, 0) », et des ouvriers qui livrent encore au chantier sans y voir de brouette). Constat dans les journaux : les trois chantiers reçoivent bien leur rondin (« 1/4 matériau(x) »), puis une brouette est construite pour chacun ; les dépôts suivants n'ont pas de ligne parce qu'un ouvrier dépose ses 3 planches dans la même image (un seul `OnReceivedNewItem`, le chantier est plein et transformé aussitôt). La position (0, 0, 0) venait du plan déjà détruit (`MorphToObject` le rend à la réserve avant la fin). Un préfixe de `Blueprint.MorphToObject` relève maintenant la position du chantier ; le postfix écrit « [Brouette] Brouette n construite : chantier à (x, y, z), objet créé à (x, y, z) (écart d m), sa place est le chantier. » (avertissement si l'écart dépasse 2 m) et fixe la place de la brouette au chantier (une copie sortie de la réserve pouvait garder la place d'une vie antérieure). Si des ouvriers livrent encore à l'emplacement après cette ligne, la cause est ailleurs (ouvriers partis vers le chantier avant sa fin) : la nouvelle ligne dira où la brouette est réellement créée.
- **Vidage : jamais vers un chantier.** `StockagePour` (réponse de `Knowledge.ClosestStorageWithRoomFor`) et `StockageScan` écartent maintenant les objets qui ont un `Blueprint` (un chantier de brouette est une copie du plan de palette, avec un Recepteur), en plus des brouettes, wagons et rails.
- **« Combine mesh instance 1 is null » (x12 dans output_log)** après chaque pose de chantier de brouette et après des dépôts. Cause probable, lue dans l'IL de `Highlight.CombinedMeshFromChildren` : le contour de survol réserve une case par MeshFilter des enfants mais ne remplit que celles qui ont un maillage, puis `Mesh.CombineMeshes` signale chaque case vide. Le plan copié de la palette garde des MeshFilter sans maillage : `BoucherMaillages` leur donne un maillage vide partagé (`CsrMaillageVide`, un triangle dégénéré invisible) sur le modèle du plan, à la pose du chantier et à chaque dépôt. Hypothèse non vérifiée en jeu : si la ligne reste, la cause est ailleurs, rien n'est cassé pour autant.
  - À observer : « [Brouette] Brouette n construite : chantier à … objet créé à … » avec les mêmes coordonnées que « chantier de brouette posé à … » ; la brouette apparaît à l'emplacement du chantier ; aucun vidage vers un chantier ; dans output_log.txt, plus de « Combine mesh instance 1 is null » après la pose d'un chantier de brouette (une ligne « [Brouette] chantier de brouette : n MeshFilter sans maillage rempli(s)… » au plus trois fois dans LogOutput.log).
- **Survol d'une brouette (ou d'un wagon) : une seule ressource affichée sur plusieurs** (retour en jeu du 18/12). Le survol n'est pas en Lua : `RecepteurOverheadDisplayDriver.OnInventoryChanged` reçoit de `InventoryTracker` les seules variations par sorte et les passe à `OverheadDisplay.ItemCounts.SetOrAddResource`, qui masque le panneau dès qu'une ligne passe à 0, ajoute les lignes en différé et peut laisser un séparateur orphelin. Cause exacte non prouvée : ce chemin n'a servi qu'à des palettes d'une seule sorte. Nouveau fichier `BrouetteSurvol.cs` : préfixe sur `OnInventoryChanged` limité aux objets qui portent `BrouetteObjet` ou `WagonCsr` (palettes et stockages ordinaires inchangés) ; à chaque changement il recompte tout le contenu (`StoredItems` groupés par `AssetKey`, nom et icône du premier adjectif affiché), retire les lignes disparues, pose une ligne par sorte avec sa quantité puis appelle `ShowOrHide`. Le chemin du jeu reprend en cas d'erreur (avertissement unique).
  - À observer : « Patch OK : RecepteurOverheadDisplayDriver.OnInventoryChanged (survol des brouettes et wagons…) » ; une brouette ou un wagon chargé de plusieurs sortes montre une ligne par sorte avec la bonne quantité, qui suit les chargements et vidages ; une ligne « [Brouette] survol : contenu mélangé affiché en entier (n lignes : …) » une fois ; le survol des palettes ne change pas.
- **Brouette rendue au réservoir d'objets** (relecture du 18/12) : `BrouetteObjet.OnDisable` remet aussi à zéro sa place (`hasHomePos`, `home`), son propriétaire, son stockage et son état (`Libre`) : une brouette réutilisée ne repart plus vers l'ancienne place d'une autre.
- **Échelles : blocages en masse aux deux bouts de la première échelle** (rapport du 18/12 17:51, colonne 562,138,644→562,139,644, pied 562,137,644 relié à 562,139,643 ; 24 passages seulement, de 3,6 à 4,6 s). Trois causes : (1) blocages fantômes comptés par l'IA pendant les montées (voir IA 0.41.2) ; (2) arrivée mal posée : le décalage pieds / case du départ était recopié à l'arrivée (« Greg descend … → (562,136.44,644) », 0,23 sous le sol ; « Riker → 137.39 », 0,7 au-dessus), le jeu déclarait alors le chemin bloqué (`CheckSnapToFloor`) ; (3) départ manqué : le jeu lisse le chemin et vise le bout lointain depuis la case d'avant ou une case au-dessus du haut (562,140/141,642), que `TryStart` ne reconnaissait qu'en partie. Maintenant (`EchelleChemin`) : `Candidat` reconnaît le départ depuis le bout ou une case voisine (|dx|, |dz| ≤ 1, dy de -1 à +2), sauf à côté du bout visé où le Bricktron arrive en marchant ; le premier segment se fait en marchant ; hauteur des pieds au-dessus du sol du départ reportée sur le sol réel de chaque bout (`Sol`, nœud de chemin `GetSurfaceHeight`, repli à 0,33 sous le centre de la case) ; nouveau préfixe `SkipBlocked` sur `PathBlockedAt` (montée, attente, départ imminent) et `SourceEchelle.Pilote` couvre les trois cas, pour que l'IA ne les compte ni ne les dégage.
- **Un grimpeur à la fois par colonne** (nouveau réglage `[Echelle] GrimpeursParColonne`, défaut 1, 0 = sans limite). Avant, plusieurs Bricktrons montaient superposés. Les suivants attendent sur place au bout de l'échelle (mouvement de l'animation suspendu, position tenue), partent dans l'ordre d'arrivée dès que la colonne se libère, ou après 30 s quoi qu'il arrive (ligne « attend depuis plus de 30 s… il part quand même ») ; l'attente cesse si le jeu change de chemin. Le bilan de 2 min compte les attentes. Clés des Bricktrons disparus purgées chaque seconde.
- **Case d'arrivée devenue impraticable** : après chaque arrivée, `Refus(case)` ; si elle n'est plus praticable, nouveau balayage des colonnes tout de suite (au lieu de 2 à 10 s) et avertissement « X est arrivé sur … qui n'est plus praticable (…) : nouveau balayage des colonnes. » (une fois par 10 s).
- **Diagnostic trompeur** « vise … mais n'est pas sur … » : il n'est plus écrit quand le Bricktron est à côté du bout visé (il y arrive en marchant), ni quand il peut partir d'une case voisine.
- **Tas +1,2 Go quand l'échelle est reliée** (FREEZE de 1889 ms, un passage du ramasse-miettes, juste avant « 1 colonne(s) reliée(s) »). Aucune cause évidente dans le code des échelles : le balayage n'alloue qu'au changement de liens, et le pic semble précéder le balayage. Mesures fines ajoutées (nouveau fichier `EchelleMemoire.cs`) : tas relevé à chaque image dans un tableau tournant (512 images, sans allocation) ; ligne « [Échelle] mesure mémoire (échelle n° V) : tas avant le balayage …, colonnes et liens +a Mo, marquage des cases +b Mo, après … » à chaque changement d'échelle (40 au plus) ; patchs de mesure sur `TestPathfinding.RefreshLod` (mise à jour des chemins par le jeu) et les étapes de `KnowledgeDisjointRegionsFinder` (régions de l'IA) ; à chaque changement d'échelle ou de liens, fenêtre de 20 s (60 s au plus) qui journalise les 3 s précédentes, puis le plus gros saut d'une image à l'autre avec les étapes de cette image, les passages du ramasse-miettes et le coût de chaque étape ; avertissement immédiat si une étape seule alloue 64 Mo ou plus.
  - À observer : « Patch OK : TestPathfinding.RefreshLod (mesure mémoire…) » et quatre « Patch OK : KnowledgeDisjointRegionsFinder.… » ; plus de rafale de « chemin bloqué » aux bouts ; un seul Bricktron à la fois sur l'échelle, les autres immobiles au pied ou en haut puis montant l'un après l'autre ; arrivées posées au niveau du sol (lignes « arrivé en haut / en bas » sans Bricktron qui s'enfonce ou flotte) ; départs depuis la case voisine du pied ou du haut ; lignes « mesure mémoire » autour de la pose d'une échelle, à rapporter si le tas saute encore d'1 Go.
- **Mesure des constructions terminées** (partie du 18/12 : la colonne de 10 échelles se monte et se descend sans problème, mais chaque échelle terminée donne un freeze de 1,5 à 2 s et un tas qui passe de 4,4 à 11 Go sans redescendre, alors que toutes les étapes mesurées restent à +0 Mo ; le plus gros saut, +1536 Mo, tombe dans l'image du « changement d'échelle »). Patch de mesure sur `Blueprint.MorphToObject` (le plan qui devient objet) : ligne « [Échelle] mesure mémoire : construction terminée « nom » : +x Mo en y ms » (30 au plus, puis seulement au-delà de 64 Mo ou 200 ms, en avertissement) ; l'étape « construction terminée » apparaît aussi dans les étapes de l'image du plus gros saut.
  - À observer : « Patch OK : Blueprint.MorphToObject (mesure mémoire…) » ; pour chaque échelle terminée, comparer avec une autre construction (escalier, palette) : si seules les échelles donnent un gros +Mo, la cause est dans l'objet échelle ; si toutes, elle est dans le jeu.
- **Correction : 1 à 1,5 Go alloués et freeze de 1,5 à 2 s à chaque échelle posée ou chargée** (mesure du 18/12 : `MorphToObject` à +0 Mo pour toutes les constructions, escaliers, poutres, planches, merlons et échelles, mais un freeze de 1,2 à 2,2 s et +150 à +1500 Mo suivent chaque échelle terminée, et seulement elles ; tas de 12 Go et freeze de 10 s au chargement d'une partie avec 10 échelles). Cause : `EchelleMarqueur.Update` calculait les cases de l'échelle en englobant les boîtes de **tous** ses maillages, y compris ceux vidés par `Restyle` (cadre et toile du tableau d'origine, maillage « CsrVide »), dont la boîte de taille nulle est placée à l'origine du monde. La boîte englobante allait alors de (0, 0, 0) jusqu'à l'échelle : des dizaines de millions de cases ajoutées à une liste avant de n'en garder que 64 (et ces 64 cases étaient fausses : les cases « proches d'une échelle », utilisées pour laisser grimper un Bricktron chargé, ne longeaient pas l'échelle). Désormais : maillages vides et boîtes nulles ou à plus de 8 m de l'échelle ignorés, et parcours arrêté à 64 cases. Les colonnes et les liens de chemin, calculés à partir de la position des échelles, ne changent pas.
  - À observer : plus de freeze de plus d'1 s ni de saut du tas quand une échelle se termine ou au chargement ; lignes « [Échelle] mesure mémoire » à +0 Mo autour de chaque échelle.

- **Brouette : diagnostics du 18/12 (soir)** (nouveau fichier `BrouetteTraces.cs`). Une ligne quand une brouette est activée ou désactivée (`OnEnable`/`OnDisable`, avec sa position et son état) ; une ligne pour chaque objet posé au sol (postfix de `SoulevableExtender.Deposer`), qui dit si une brouette, présente ou désactivée depuis moins de 60 s, est à moins de 3 m ; une ligne quand un contenant est vidé au sol (`Recepteur.DropAll`) ; un objet refusé par le chantier de brouette est suivi : 5 s et 30 s plus tard, une ligne dit où il a fini (détruit, inactif, porté par…, rangé dans…, au sol). Lignes plafonnées comme les autres (`Jrn`).
- **« Chantier de brouette posé » répété** : la ligne porte maintenant l'identifiant du plan et son état, et ne paraît qu'au changement d'état de ce plan (`Blueprint.StateChange` est appelé plusieurs fois par plan). Le journal du 18/12 (reste 3 → 0 avec 0 stocké) montre un seul plan, pas une double création ; s'il y en avait deux au même endroit (moins de 1 m), un avertissement `DOUBLE` le dirait. « Construite à (0, 0, 0) » : déjà corrigé dans ce cycle (position lue dans le préfixe de `Morph`).
- **Brouette posée en travers du passage** : les places essayées autour de l'ouvrier écartent les cases étroites (mur des deux côtés en x ou en z) ; nouveau repli « sur une case plate voisine, hors de son chemin » (case marchable, voisines libres, hors des 8 derniers points de sa trace), essayé avant le dernier palier et la trace.
- **Échelles, contrôle de `GrimpeursParColonne`** : le rapport `[Échelle]` de 2 min ajoute « au plus M grimpeur(s) à la fois sur une colonne (réglage GrimpeursParColonne = X) » au nombre d'attentes déjà donné.
- À observer : « brouette N … activée/désactivée » à chaque pose et ramassage (pas de désactivation inexpliquée) ; « objet posé au sol » et, pour un objet refusé, les deux lignes de suivi ; une seule ligne « chantier de brouette N posé » par état, jamais de `DOUBLE` ; des brouettes posées « sur une case plate voisine » plutôt que dans un couloir d'une case ; dans le rapport des échelles, « au plus 1 grimpeur(s) à la fois » avec le réglage par défaut.
- Relecture : `DeposerPostfix` sort tout de suite quand ses deux plafonds de lignes sont atteints (rien de préparé à chaque dépôt) ; la ligne « monte/descend » des échelles est plafonnée à 30 par période de rapport (2 min).
- **Identifiant** : GUID `fr.kiwisavage.castlestoryrework.logistique`, réglages repris automatiquement de l'ancien fichier (voir « IA 0.41.3 / Magique 0.2.1 / Diag 0.14.2 / Météo 0.1.1 »).
- **Description Thunderstore** (`publication/manifest.json`, 175 caractères sur 250) : « faster chopping and mining » ; rails, wagons, pont-levis et herse retirés avec leur exclusion de la version publiée (19/12).
- **README de publication** : le lien vers l'IA de l'avertissement « REQUIRES / NÉCESSITE » mène à la page Thunderstore de l'IA ; la description Nexus le remplace par la page Nexus (mods/5) à la construction (voir « Pack 0.1.0 »).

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

## Pack 0.1.0 — mod pack complet : outillage (non publié)

Demande de l'utilisateur du 18/12 (« un mod pack complet qui contiendra tout ») et décisions du même jour : pas de Diag, ConfigManager inclus, BepInEx dans le zip tout-en-un, nom « Castle Story Rework – Complete Pack », version propre (tag `pack-v<version>`).

- **`mods/Pack/`** (pas un plugin) : `composition.json`, point unique qui liste les mods du pack (`publie`), leur nom de paquet et leur DLL, Diag exclu, ConfigManager ; `publication/` (manifest Thunderstore sans DLL qui dépend de BepInExPack et des paquets IA 0.41.2, Logistique 0.1.2, Magique 0.2.0, Perf 0.9.2 ; README anglais puis français, qui demande de supprimer d'abord les DLL des mods installés séparément ; CHANGELOG ; icône générée par `Generer-Icones.py Pack`) ; `licences/` (BepInEx 5.4.23.6 et Doorstop 4.6.0 avec des liens figés sur ces versions, HarmonyX, MonoMod, Mono.Cecil, ConfigurationManager LGPL-3.0 et GPL-3.0 qu'elle complète ; notice `LISEZMOI-licences.txt` qui sépare les composants non modifiés de ConfigurationManager, modifié en décembre 2026, avec le lien vers sa source exacte `tree/pack-v<version>/mods/ConfigManager`, complété à la construction).
- 19/12, « on peut commencer à développer le modpack avec les mods déjà en ligne ? » : **Météo** entre dans le pack (`publie`, dépendance `KiwiSavage-CastleStoryRework_Meteo-0.1.2`, ligne des deux tableaux du README, retirée de « à venir »), et les dépendances suivent les versions du cycle : IA 0.41.3, Logistique 0.1.3, Magique 0.2.2, Météo 0.1.2, Perf 0.9.2. Le pack ne pourra donc sortir qu'après la publication de Logistique 0.1.3, de Magique 0.2.2 et de Météo 0.1.2. Zip tout-en-un (47 fichiers, 3,3 Mio) extrait pour test dans une copie propre du jeu, `work/pack-test/Castle Story` : les 5 mods et ConfigurationManager se chargent (168 `Patch OK`, autant que dans `work/`), aucune erreur, aucune trace de Diag.
- **Bannière** `docs/captures/pack-banniere.jpg` (1600x900) en tête du README du pack : mosaïque de quatre captures (pluie autour du cristal, portail, brouettes, autel) et bandeau titre, générée par `outils/Generer-Banniere-Pack.py`.
- **Miniature** (`publication/icon.png`, 256x256) : à la place du château doré, demande du 19/12 (« la miniature du pack doit reprendre les icônes des autres mods »), `Generer-Icones.py Pack` assemble en tuiles arrondies les icônes, sans leur bandeau, des mods `publie` de `composition.json` (aujourd'hui IA, Logistique, Magique en haut, Perf et Météo en bas), au-dessus du bandeau « PACK ». Un mod publié plus tard y entre à la prochaine génération (3 tuiles par ligne au plus).
- **README du pack** : nom anglais de chaque mod en tête de sa description (Smarter Bricktrons, Logistics, Arcane, Weather, Performance), ralentissement par la neige et l'orage signalé pour Météo, « rails et wagons » comme dans Logistique ; première colonne avec l'icône de chaque mod (demande du 19/12). Une image Markdown ne se redimensionne pas : `Generer-Icones.py` écrit aussi chaque icône en 64x64 dans `docs/img/icones/<Mod>-64.png`, liée depuis main (même syntaxe sur GitHub et Thunderstore, `[img]` sur Nexus). L'icône et le nom de chaque mod mènent à sa page sur la plateforme du lecteur (demande du 19/12 : « l'utilisateur Thunderstore reste sur Thunderstore et idem pour Nexus ») : le README lie la page Thunderstore (README du paquet Thunderstore et de GitHub), et `Construire-Paquets.ps1` remplace dans la description Nexus chaque lien `thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_<Mod>/` par la page Nexus du mod (table `$PagesNexus` : AI 5, Logistique 6, Magique 7, Perf 8, Diag 9, Météo 10 ; mod inconnu : lien gardé, avertissement). Même règle pour le lien vers l'IA de l'avertissement « REQUIRES » des README de Logistique, Agriculture, Ennemis, Garde-robe et Rival ; Magique passe pour cela en 0.2.2 (voir cette entrée), et `Verifier-Depot.py` avertit dès qu'un README de publication lie une page Nexus de mod. `Construire-Paquets.ps1` convertit l'image cliquable `[![…](image)](lien)` en `[url=…][img]…[/img][/url]`.
- Les mods non publiés (Agriculture, Ennemis, Rival, Garde-robe) sont annoncés « à venir » mais restent hors des dépendances et du zip : Thunderstore refuse une dépendance vers un paquet inexistant.
- **`Construire-Paquets.ps1 -Mod Pack`** : `CastleStoryRework_CompletePack-<v>-thunderstore.zip` (manifest, README, CHANGELOG, icône) et `-tout-en-un.zip` (`winhttp.dll`, `doorstop_config.ini`, `BepInEx/core` pris dans `work/Castle Story`, DLL des mods publiés, ConfigurationManager et sa traduction française, licences). Contrôle final : liste blanche des chemins (traductions sans `..` ni `\`), aucun chemin ni aucun contenu (empreinte SHA-256) présent dans `original/Castle Story` (son absence est une erreur, sauf `-SansOriginal`), jamais Diag ; les zips sont écrits sous un nom temporaire et ne prennent leur nom, donc leur place dans `SHA256SUMS.txt`, qu'après ce contrôle (supprimés sinon). `doorstop_config.ini` vérifié (`enabled = true`, `target_assembly` vers `BepInEx.Preloader.dll`, débogueur coupé). DLL plus ancienne que ses sources refusée avec `-SansCompiler` ; avec `-Mod AI,Pack`, un mod de la composition en erreur bloque le pack. La boucle des mods compile maintenant par la même fonction `Compiler-Projet` que le pack.
- **Publication automatique** (`.github/workflows/publier.yml`, demande du 19/12) : une release au tag `pack-v<version>` publie le paquet `CastleStoryRework_CompletePack` sur Thunderstore et envoie le zip `-tout-en-un.zip` sur Nexus (à la place du zip `-manuel.zip` des mods), avec le nom « Castle Story Rework Complete Pack <version> » ; variable Nexus `NEXUS_FILE_ID_PACK` (job sauté tant qu'elle est vide, soit jusqu'à la première mise en ligne manuelle). Contrôles de la release inchangés (version et nom du manifest, SHA256SUMS).
- **`Verifier-Depot.py`** : section « Complete Pack » (dépendances = BepInExPack + paquets publiés à leur `Plugin.Version`, première entrée du CHANGELOG = version, tableau du README, icône, tout mod listé ou exclu) , lien vers la source de ConfigManager au tag `pack-v<version>` dans le README) ; contre `--base`, version du pack qui baisse, dossier modifié sans nouvelle version, ou nouvelle version sans entrée « ## Pack <v> » dans `docs/CHANGELOG.md`. **`Taguer-Versions.py`, `Generer-Versions.py`, `versions_mods.py`** : préfixe `pack-`, version lue dans le manifest, ligne « Complete Pack » de `VERSIONS.md`.
- **Description Nexus : gras sur deux lignes** (19/12, mise en ligne des descriptions de Logistique 0.1.3, Magique 0.2.2 et Météo 0.1.2). `Markdown-Vers-BBCode` de `Construire-Paquets.ps1` ne reconnaissait un gras `**…**` que sur une seule ligne : « **Vider dès que » / « possible** » (README de Logistique) donnait « **Vider dès que possible[b] … [/b]Laisser ici** ». Un `**` resté seul ouvre maintenant `[b]` et le premier `**` de la ligne suivante le ferme. Seule la description Nexus de Logistique change ; aucun `**` ne reste dans les descriptions de `dist/`.
- À observer : extraire le zip tout-en-un dans une copie propre du jeu (sans BepInEx) ; le jeu démarre, le journal BepInEx montre les lignes `Patch OK` de l'IA, Logistique, Magique et Perf, F1 ouvre le menu en français, aucune trace de Diag.

## Garderobe 0.1.0 — nouveau plugin : une garde-robe pour les Bricktrons, gagnée en jouant

Nouveau plugin `fr.kiwisavage.castlestoryrework.garderobe` (`mods/Garderobe`, nom affiché « Wardrobe »), qui dépend de l'IA 0.41.2 (fiche `docs/design/personnalisation-bricktrons.md`, décisions de `docs/QUESTIONS.md` : plugin à part, points cumulés sur la machine, purement visuel, fichier compagnon à côté de la sauvegarde, assets du jeu seulement).

- **Points** (`Points.cs`, `Sources.cs`) : total gardé dans `BepInEx/config/castlestoryrework.garderobe.points.json` (écrit régulièrement après un gain, à chaque sauvegarde de partie, à un déblocage et à la fermeture du jeu ; renommé `.bak` s'il est illisible). Sources : bloc terminé par vos Bricktrons (postfix `Blueprint.MorphToObject`, un même emplacement ne compte qu'une fois par jour, plafond `PlafondBlocs`), ressources déposées dans vos stocks (postfix `CompoundRecepteur.AddRessource`, stock de la faction lu par réflexion car `FactionStorage.storage` est privé, 1 point pour `RessourcesParPoint` unités, plafond `PlafondRessources`), chaque aube (`Journee.IsDayTime`, s'il reste un Bricktron à soi), chaque vague repoussée en Invasion (superposition de `invasion.lua` après `Registry.waveSurvived + 1`, fonction `CsrGarderobeVague` publiée par `Project.RegisterClass`). Rien en bac à sable (`PointsBacASable`) ni dans l'éditeur de monde.
- **Paliers** (`Catalogue.cs`) : 6 paliers débloqués dans l'ordre en dépensant les points (`PrixPalier1..6` : 100, 250, 500, 1000, 2000, 3000) : prénoms et teintes ; sac à dos, bourse, besace, sac ; chapeaux de cowboy, de pirate, de sorcière, perruque de clown ; vampire, Frankenstein, loup-garou ; citrouille, œil géant, tête d'extraterrestre ; écharpe. Chapeaux : modèles d'Halloween 2016 livrés avec le jeu (`Info/Lua/Mods/halloween2016`), chargés par l'`ObjImporter` du jeu à la première utilisation, avec le shader et la matrice de prise de ce script ; un modèle absent retire le chapeau du catalogue. Teintes : copie teintée de la texture diffuse. Sacs et écharpe : maillages et matériaux des accessoires du jeu, sans composant `Tool` ni `NetworkIdentity`. Prénoms : `Info/Name.csv`.
- **Roue** (`GarderobeRoue.cs`, superpositions ordre 6 de `PieMenu_Menus.txt`, `PieMenu_Buttons.txt`, `English/French language.csv`) : le trou des menus `ArcherSelf`, `BuilderSelf` et `KnightSelf` (clic droit maintenu sur son propre Bricktron sélectionné seul) devient un sous-menu « Garde-robe » de 8 boutons : chapeau précédent / suivant, teinte, sac, prénom, appliquer à tous (Bricktrons du même métier qui n'ont encore rien), tout retirer, débloquer le palier suivant (visible seulement si abordable). Titres et bulles réécrits à l'affichage (postfix `PieContenu.GetButtonData`, textes `Langue.T`). Une condition distincte par menu pour que chaque `@DEJA` soit unique.
- **Apparence** (`Apparence.cs`) : objets `CsrGarderobeChapeau` / `CsrGarderobeSac` placés sous la prise du Bricktron, sans collision ni réseau ; chapeau caché tant qu'un outil occupe la tête (casque, chapeau de métier), sac caché tant que sa place est prise, tout caché avec le corps. Recensement des Bricktrons toutes les 5 s, visibilité toutes les 0,5 s, sans allocation par image.
- **Sauvegardes** (`Compagnon.cs`) : postfix `Asset_Map.Disk_WritePlants` / `Disk_ReadPlants`, fichier `csr_garderobe.json` dans le dossier de la sauvegarde (position, métier, chapeau, teinte, sac, prénom) ; la sauvegarde du jeu n'est pas modifiée. Au chargement, chaque apparence revient au Bricktron libre le plus proche (2 blocs au plus, même métier de préférence) ; un objet reverrouillé entre-temps est retiré.
- **Bandeau** (`Bandeau.cs`) : « +N points : … » en haut de l'écran, au plus un toutes les 10 s (`BandeauGains`).
- **Réglages** (F1, section `Garde-robe`) : `Activer`, `PointsParBloc`, `RessourcesParPoint`, `PointsParVague`, `PointsParJour`, `PlafondBlocs`, `PlafondRessources`, `PointsBacASable`, `PrixPalier1..6`, `BandeauGains`, `ApparencesAuHasard`, `JournalDetaille`, `RemettreAZero` (deux fois en 10 s), `ToutDebloquer` (essais, sans toucher au fichier).
- **Multijoueur** : V1 locale, aucun message réseau (9441 / 9442 proposés dans `docs/QUESTIONS.md`, pas encore réservés dans `CLAUDE.md`). Les apparences ne se voient que chez soi ; les points de blocs ne sont comptés que chez l'hôte.
- **Journal** : `Patch OK : Garderobe.Sources (…)` ×4 (dont `Blueprint.OnReceivedNewItem`), `Patch OK : PieContenu.GetButtonData (…)`, `Patch OK : Garderobe.Compagnon (…)`, `[Garde-robe] Points chargés : N`, `[Garde-robe] roue : 8 boutons et 4 conditions enregistrés`, `[Garde-robe] chapeau chargé : …`, `[Garde-robe] Palier N débloqué`, `[Garde-robe] Apparences sauvegardées : N`, `[Garde-robe] Apparences rechargées : N (non retrouvés : M).`
- Outils et dépôt : Garderobe est ajouté à `versions_mods.py`, `Verifier-Depot.py`, `Generer-Versions.py`, `Generer-Icones.py` (fonction `garderobe()`), `Construire-Paquets.ps1`, `Generer-Superpositions.py`, aux workflows `publier.yml` (tag `garderobe-v…`) et `etiquettes.yml`, aux modèles de ticket et aux deux README.
- **À observer en jeu** : la ligne `roue : 8 boutons` ; le sous-menu « Garde-robe » au clic droit maintenu sur un ouvrier, un archer et un chevalier sélectionnés seuls ; la position des chapeaux sur la tête (surtout citrouille, œil, extraterrestre, dont la tête n'est pas repliée) ; le chapeau qui disparaît sous un casque ; les gains (bloc, dépôt, aube, vague) dans le bandeau ; le total gardé après redémarrage du jeu ; la ligne `Apparences rechargées` après chargement d'une sauvegarde.
- **Relecture (même version).** Corrections avant le premier test : les Bricktrons sont recyclés par `ObjectPoolSingleton` ; une tenue restait donc sur un Bricktron mort puis réutilisé. Le plugin s'abonne à `GameObjectBeforeReleasedSignal` (comme `Demolition` de l'IA) et traite un Bricktron libéré ou inactif comme mort (tenue retirée, oublié) ; la sauvegarde des apparences (`Compagnon`) et la roue font le même test. Fichier de points : nom fixe `castlestoryrework.garderobe.points.json` indépendant du GUID (l'ancien nom est repris une fois), lecture du `.tmp` si le fichier principal manque, `.bak` seulement sur une erreur de format, une erreur d'accès garde le fichier et coupe l'écriture pour la session, le fichier n'est marqué propre qu'après une écriture réussie. Points de ressources comptés seulement chez l'hôte ou en solo. Blocs : seule une vraie construction compte (nouveau patch `Blueprint.OnReceivedNewItem` ; la pose instantanée du bac à sable ne rapporte rien). Points de vague versés 2 s après la fin de la vague et seulement si le niveau n'a pas changé (le déchargement de la carte ne paie plus). Mode de jeu lu par `shortCodename` (sinon le nom du dossier). Le `Tick` s'arrête quand `Activer` est faux, après avoir caché les tenues. « Appliquer à tous » vise les Bricktrons du même métier, texte de la roue aligné. **À observer** : un Bricktron mort perd son chapeau et un nouveau Bricktron n'en hérite pas ; aucun point en posant des plans en bac à sable instantané ; ligne `Patch OK : Garderobe.Sources (Blueprint.OnReceivedNewItem …)` ; le nouveau fichier de points créé dans `BepInEx\config` ; les points de vague 2 s après la victoire.

## Rival 0.1.0 — nouveau plugin : une faction rivale en Conquête solo

Nouveau plugin `fr.kiwisavage.castlestoryrework.rival` (`mods/Rival`), qui dépend de l'IA 0.41.2 (fiche `docs/design/rival.md`, décisions de `docs/QUESTIONS.md` : faction ordinaire et non `isAI` pour garder la victoire et la défaite du jeu, budget militaire virtuel, base préfabriquée, solo seulement, pas de prise des cristaux neutres, moitié moins de cristaux corrompus). Dans le jeu d'origine, la Conquête solo n'oppose le joueur qu'aux Corrompus, qui n'ont ni base ni économie.

- **Création du Rival** (superpositions, ordre 5, `conquest/serverside.lua`) : au lancement d'une partie du mode **Rival** (menu solo, voir « Mode Rival au menu » plus bas ; la Conquête ordinaire n'a pas de Rival), la première couleur libre (rouge, vert, orange, bleu) devient le Rival, `CsrRivalDemarrer` lui pose ses relations (ennemi du joueur et des Corrompus) **avant** la répartition des cristaux, que le jeu fait donc loin du joueur. Son cristal est créé comme celui d'un joueur (destructible). Une fois le Rival placé, seule la moitié des points corrompus (`math.ceil`) garde un cristal corrompu (`CsrRivalRepartition`, après `DetermineCrystals`) ; un Rival sans point de départ laisse tous les corrompus. Une carte à un seul point de départ, ou sans place libre, donne une partie sans Rival et un message à l'écran.
- **Départ** : 4 ouvriers, 2 chevaliers, 2 archers (`Spawner.Around`) ; les soldats sont en garnison autour du cristal. S'il ne reste aucun cristal corrompu, les missions de raid du jeu sont coupées.
- **Base** (`RivalBase.cs`, hôte) : générée autour du cristal : enceinte de rayon 8 et de hauteur 3 avec créneaux, porte de 3 blocs tournée vers le cristal du joueur, deux tours 3×3 de 5 blocs, caserne 5×5 couverte, deux palettes. Fondations jusqu'à 12 blocs, colonnes au-dessus du vide sautées. 20 blocs par image, par plan `Stone_Brick` validé puis transformé en objet ; un bloc obstrué est retenté toutes les 3 s, 5 fois au plus. Journal : `Rival : faction Rouge (uid 4), base posée (N blocs) en (x, y, z).` Contrôle 10 s plus tard : sous 50 % des blocs posés, la réparation est coupée.
- **Réparation** (`Reparation`) : toutes les 5 s, un bloc absent depuis 60 s est reposé si aucun Bricktron ennemi n'est à 20 blocs, 10 au plus par passe.
- **Cerveau** (Lua, après `Raid.ProcessSpawnStack()`) : budget `RevenuRival` × difficulté par minute, plafonné ; un ouvrier remplacé toutes les 60 s jusqu'à 6 ; 2 achats au plus par pas (3 points, 60 % chevaliers / 40 % archers) sous `PlafondRival`. Attaque : alerte à l'écran 30 s avant, puis ordre « attaquer en se déplaçant » (`Attaque.cs`) vers le cristal maison du joueur pour les soldats présents à moins de 30 blocs du cristal rival, moins `PartDefense` d'entre eux (arrondi au-dessus) gardés en garnison ; au bilan de l'attaque, les survivants rentrent (voir « Partie du 18/12 »). Bilan dans le journal toutes les 5 min.
- **Difficulté** (preset du mode Rival choisi au menu, `sv_Settings.csrRivalDifficulte`) : Facile ×0,6 et attaques ×4/3, Normal, Difficile ×1,5, attaques ×2/3 et `hasGlobalFogVision`.
- **`Raid.lua`** : le cristal rival compte comme celui d'un joueur pour les attaques corrompues, et ne reçoit pas les défenseurs corrompus (`SpawnDefenders`).
- **Fin** : quand le cristal maison du Rival est détruit, le jeu l'élimine comme un joueur ; le plugin note `Rival : cristal maison détruit, le Rival est vaincu.` et arrête la base.
- **Sauvegarde** : état du Rival (faction, budget, minuteries, blocs de la base) sauvé avec les données de la partie (`CsrRivalSauver` / `CsrRivalCharger`) ; la garnison est gardée sur le cristal maison (`foyer.CsrGarnison`) pour être retrouvée au chargement ; si elle est perdue, les soldats y retournent. Sans le plugin, la faction reste inerte.
- **Journal** : `Patch OK : Rival.Cerveau (Project.RegisterClass : …)`, `Rival : départ, 4 ouvriers, 2 chevaliers, 2 archers ; première attaque dans 15 min.`, `Rival : attaque n° N dans 30 s.`, `Rival : budget B, attaque n° N lancée (X chevaliers, Y archers).`, toutes les 5 min `Rival : budget B, … ; prochaine attaque dans …`.
- **Réglages** (F1, section `Rival`) : `Actif` (affichage du mode Rival au menu), `RevenuRival`, `IntervalleAttaque` (0 = jamais), `DelaiPremiereAttaque`, `PartDefense`, `PlafondRival`, `Reparation`.
- **Multijoueur** : aucun Rival en multijoueur, pas de message réseau (le n° 9435 reste réservé).
- **Limites de la V1** (ROADMAP) : ouvriers sans tâche (budget virtuel, base posée d'un coup), archers non postés sur les tours, pas de vraie porte, pas de hallebardiers ni d'artificiers. Choix du codage en fin de `docs/QUESTIONS.md`.
- Outils et dépôt : Rival est ajouté à `versions_mods.py`, `Verifier-Depot.py`, `Generer-Versions.py`, `Generer-Icones.py` (fonction `rival()`), `Construire-Paquets.ps1`, `Generer-Superpositions.py` (`HORS_WORK`), aux workflows `publier.yml` (tag `rival-v…`, `NEXUS_FILE_ID_RIVAL`) et `etiquettes.yml` (« mod: Rival »), aux modèles de ticket, aux README et `publication/`.
- **À observer en jeu** : la base apparaît autour d'un cristal adverse éloigné, la ligne `base posée` donne un nombre de blocs proche du total ; les soldats achetés apparaissent ; l'alerte puis l'attaque arrivent à 15 min ; les Bricktrons rivaux marchent bien jusqu'au cristal du joueur ; détruire le cristal rival donne la victoire si les Corrompus sont aussi vaincus (ou selon la règle du jeu) ; sauvegarde puis rechargement.

**Relecture (même version).** Bloquant : les `@DEJA` des blocs 4, 5, 7 et 8 de `serverside.lua` (`CsrRivalApresDepart()`, `CsrRivalCharger()`, `CsrRivalCerveau()`, `CsrRivalSauver()`) figuraient déjà dans les définitions ajoutées par le bloc 1 ; comme le moteur cherche le `@DEJA` dans le texte déjà modifié, ces blocs étaient toujours sautés : ni départ, ni cerveau, ni sauvegarde. Ils portent maintenant une chaîne propre à la ligne d'appel (`then CsrRivalCerveau() end -- [CastleStoryRework]`…) ; rejoués sur l'original, les 9 blocs de `serverside.lua` et les 2 de `Raid.lua` s'appliquent, et un second passage ne change rien. `outils/Generer-Superpositions.py` refuse désormais un `@DEJA` trouvé seulement dans le texte ajouté par un bloc précédent du même plugin alors que l'ancre du bloc est encore là (le « bloc 1 bis » de l'IA, dont l'ancre a disparu, reste permis). Autres corrections :
- cristaux corrompus : plus divisés d'avance ; la moitié n'est retirée qu'une fois le Rival placé (bloc « 2 bis » après `DetermineCrystals`, journal `Rival : N cristal(aux) corrompu(s) gardé(s) sur M`), si bien qu'un Rival sans place (`sans_cristal`) ne coûte plus de corrompus ;
- départ : la note donne les unités réellement créées ; le pas du cerveau repart de zéro à chaque démarrage (`_dernierPas`) ;
- chargement : le cerveau est relancé (`lance`) même si la sauvegarde précède la fermeture de l'intro (`StartTimers`), la vision globale de Difficile est remise, la garnison est retrouvée sur le cristal (`Rival : état rechargé (…, garnison retrouvée|recréée)`) ;
- base : l'état du contrôle de santé est sauvé (4e champ de l'état, absent = pas fait) et n'est pas refait au chargement ; ennemis proches par `Affiliation.GetRelation` (les deux sens) ; un bloc à réparer dont la place est prise, ou obstrué 12 fois, est abandonné (`Rival : bloc de base abandonné…`) et ne relance plus la recherche d'ennemis toutes les 5 s.
- journal `Rival : vision globale activée.` quand `hasGlobalFogVision` est posé (départ en Difficile et rechargement) ;
- garde-fou `Actif` = faux : l'état Rival lu au chargement est gardé brut (`CsrRivalBrut`) et réécrit tel quel à la sauvegarde suivante (journal `Rival : inactif, état conservé…`), pour qu'une partie rechargée avec le Rival coupé ne le perde pas.
- À tester en plus : la ligne `garnison retrouvée` au chargement (un champ Lua posé sur le cristal survit-il à la sauvegarde, comme `AssignedRaid` du jeu ?) ; le nombre de cristaux corrompus sur la carte, comparé à la ligne `gardé(s) sur` du journal.

**Partie du 16/12 (bilan `docs/tests/bilan-partie-2026-12-16.md`).**
- **« base vérifiée, 0/360 blocs lus à leur place »** : `RivalBase.Poser` demandait le plan à `p.ToVector3()`, or la case d'un objet voxel vaut `Round(transform + CenterOffset)` (`BaseVoxelTransform.position`) et le jeu retire ce décalage avant de poser (`BlockEngine.SpawnPlacedBlockGO`). Les blocs tombaient donc à côté de la case calculée (d'où 0/360, une réparation coupée et des murs mal placés, qui pouvaient fermer la porte : chemins bloqués relevés autour de la base, x 510-515, y 132). Le plan est maintenant demandé à `p - CenterOffset` du modèle (décalage lu une fois par plan) ; si la case du plan diffère encore de la case visée, le plan est relâché puis redemandé avec le décalage corrigé (mémorisé pour ce plan), car rien ne garantit que le volume testé par `Validate()` suive un simple déplacement du transform ; s'il reste un écart, la pose est abandonnée (case comptée obstruée).
- Diagnostic des 3 premiers blocs : `Rival : pose n° 1 : case visée (x, y, z), décalage du plan (…), case du plan (…), bloc créé en (…)`, puis au contrôle de santé `Rival : contrôle n° 1 : case visée … IsBlock=…, case du bloc créé … IsBlock=…, voisins bloc n/6`.
- Nom de la faction : `Cerveau.NomCouleur` lisait `Faction.Name` (nom de l'objet Unity, « Faction ») ; il lit maintenant `lua_FactionName` (« Red »…, celui de `Faction.FindByName`).
- Attaques : les lignes « attaque n° N lancée » viennent après `Project.AssignLabor` sur un `RaidProject` dont la balise est le cristal du joueur ; elles partent donc côté Lua. Le journal ne dit pas si elles arrivent (population stable de 11 chevaliers et 8 archers après trois attaques) : à confirmer en jeu, la base mal posée a pu enfermer les soldats.
- Une sauvegarde de la partie du 16/12 garde l'état « réparation coupée » : la base n'y sera pas reposée. Tester sur une **nouvelle** Conquête solo.
- À observer : `Rival : faction Rouge|Vert|Bleu|Orange (uid …)`, `base vérifiée, N/N blocs en place` avec N proche du total, les trois lignes `pose n°` avec une case du bloc créé égale à la case visée (sans « (plan redemandé) » si possible ; une ligne `Rival : plan … redemandé (case … au lieu de …), nouveau décalage …, case obtenue …` signale le repli), une enceinte fermée avec une porte de 3 blocs ouverte, et des soldats rivaux qui sortent pendant une attaque.

**Mode « Rival » au menu (même version, fiche `docs/design/mode-rival-menu.md`).** Avant, le Rival se greffait sur toute Conquête solo dès que `Actif` était vrai, sans choix dans le menu et avec la difficulté en F1. Il devient un mode de jeu à part, **solo uniquement**, créé en mémoire : rien n'est écrit dans le dossier du jeu.
- Vérifié dans l'IL (`Assembly-CSharp-firstpass`) : le menu des modes (`LegacyPlayGamemodeMenu`) n'est ouvert que par les menus solo (`SpNewGameStarterMenu`, `SpNewGameLibraryMenu`) et a trois tuiles en dur (opérations 62, 63, 64 dans `.cctor` : `IncludedOperations`, `GetOperationGamemode`, et `GetGamemodeTexture`, qui rend l'image selon l'index de la tuile). Les modes et presets viennent des caches `AssetDispensary.gamemodes` / `.presets`, filtrés par contexte (solo, multijoueur).
- **Mode** (`ModeRival.cs`) : `AssetRival`, sous-classe de `Asset_Gamemode`, codename `rival`, `##mode_rival` / `##mode_rival_info`, contexte **solo seulement**, et le même dossier que la Conquête (mêmes Lua, validateur de carte, factions, images de victoire et de défaite). Trois presets `PresetRival` (Facile, Normal par défaut, Difficile), copies en mémoire de `Easy.json`, `Normal.json` et `Hard.json` de la Conquête, plus `csrRival = true` et `csrRivalDifficulte`. Écritures sur disque neutralisées (`Disk_WriteMeta`, `Disk_Overwrite`, `Disk_WriteAsNew`). Ajout par postfix de `AssetHandler<Asset_Gamemode>.RefreshCache` (juste après la Conquête) et de `PresetHandler.RefreshCache`. Ce dernier retire aussi les doublons de presets : le jeu lit les presets de chaque mode dans son dossier, donc deux fois ceux de la Conquête. Filet d'une seconde dans `Update` (sans allocation) et application immédiate au changement d'`Actif`.
- **Tuile** (`MenuRival.cs`) : opération 19440 (espace distinct des messages UNet ; l'énumération `LegacyBaseMenu.Operation` va de 0 à 115), ajoutée à `IncludedOperations` après la Conquête ; la tuile est une copie de la tuile Conquête (même prefab et mêmes actions), placée juste après elle et mise à l'état « fermé » des tuiles non sélectionnées (`currentState = Closed`, animation `StateNameMap[Closed]`, comme le fait `Container.ExecActivationAction` pour les autres tuiles du groupe). Le titre et la description sont remplis par `RefreshSelection` comme pour les autres tuiles, l'image par un postfix de `GetGamemodeTexture`. `Actif` = faux : tuile détruite, opération retirée, sélection remise à la Conquête.
- **Vignette** : `intro.png` de la Conquête (lu, jamais modifié) et son reflet assombri et rougi, séparés par une diagonale claire : deux châteaux face à face, sans emblème pour l'instant. Composée une fois, dans le tableau de `GetPixels32` (tampon d'une ligne pour le reflet), texture finale sans mipmaps. Si l'image manque, c'est celle de la Conquête qui s'affiche, et le journal le signale.
- **Sauvegarde** : le mode enregistré reste `conquest`, avec le preset Conquête d'origine (préfixe et finaliseur de `Asset_Map.Disk_WriteMeta(MapType)`, qui renomment le mode et le preset le temps de l'écriture). Une partie Rival se recharge donc aussi sans le plugin. Le Rival est porté par `sv_Settings.csrRival` (sauvé par `serverside.lua`) et `csr_rival`.
- **Lua** : `CsrRivalChoisir` ne crée un Rival que si `sv_Settings.csrRival` vaut vrai : la Conquête ordinaire n'a plus de Rival. En multijoueur, il s'arrête avant toute création, et `CsrRivalCharger` garde l'état brut sans relancer le Rival. Dans les deux cas, le journal écrit `Rival : partie multijoueur, le Rival ne fait rien (mode solo uniquement).` une seule fois par partie (booléen remis à faux à chaque nouveau script Lua de partie). La difficulté vient de `sv_Settings.csrRivalDifficulte` (`CsrRivalReglages(difficulte)`) et elle est gardée dans l'état sauvé (`difficulte`). Une sauvegarde plus ancienne sans ce champ prend `Normal`.
- **Réglages** : `Difficulte` est supprimé (l'ancienne valeur du fichier `.cfg` est ignorée). `Actif` ne règle plus que l'affichage du mode au menu (solo uniquement) ; une partie Rival commencée garde son Rival.
- **Textes** (`language.csv` EN et FR par superposition) : `##mode_rival` (« Rival »), `##mode_rival_info` (« Single player only. … » / « Solo uniquement. … »), et le nom et la description des trois presets.
- **Journal attendu** : `Patch OK : Rival.ModeRival (AssetHandler<Asset_Gamemode>.RefreshCache …)`, `Patch OK : Rival.ModeRival (PresetHandler.RefreshCache …)`, `Patch OK : Rival.ModeRival (Asset_Map.Disk_WriteMeta …)`, `Patch OK : Rival.MenuRival (…GetOperationGamemode…)`, `(…GetGamemodeTexture…)`, `(…RefreshSelection…)`, puis `Rival : mode Rival ajouté (3 presets), après Conquête, solo uniquement.` ou `Rival : mode Rival masqué (Actif = faux).`, et `Rival : vignette du mode composée (1024x1024).` au premier affichage.
- **À observer en jeu** :
  - la tuile Rival juste après Conquête, avec son image, son titre et sa description, à la même taille que les autres tuiles (le menu était prévu pour trois tuiles) ;
  - les presets Facile, Normal et Difficile du Rival, et ceux de la Conquête sans doublon ;
  - une Conquête sans Rival, et une partie Rival avec son Rival ;
  - la sauvegarde listée comme Conquête, qui se recharge avec son Rival ;
  - `Actif` = faux puis retour au menu : la tuile disparaît ;
  - aucun mode Rival dans un salon multijoueur ;
  - la tuile Rival non surlignée à l'ouverture du menu (seule la Conquête l'est), puis surlignée seule quand on la choisit ;
  - « Charger une partie », la bibliothèque de cartes et le menu des plans s'affichent normalement : le postfix de `AssetHandler<T>.RefreshCache` est partagé par toutes les instanciations du générique (il ne fait rien hors du cache des modes).

**Partie du 18/12 : attaques, base et nom du mode (même version).** Retour joueur : « j'ai l'impression qu'il attaque jamais », « il est écrit conquête une fois la partie lancée ».
- **Attaques, cause** : les chevaliers et archers Bricktrons ne peuvent être ni « agent libre » ni attachés à un projet (statut d'autonomie refusé, repli sur « instinct seulement ») ; dans ce mode, un Bricktron ne demande jamais d'instructions à un projet. Le `RaidProject` créé par le cerveau n'était donc jamais consulté et les soldats restaient chez eux (le raid du jeu ne marche que pour les Corruptrons). Le journal du 16/12 n'avait d'ailleurs aucune arrivée après trois attaques.
- **Attaques, correction** (`Attaque.cs`, nouveaux `CsrRivalAssaut` / `CsrRivalEnvoyer` à la place du `RaidProject` dans `serverside.lua`) : chaque soldat reçoit l'ordre « attaquer en se déplaçant » du joueur (`labor.AssignToIdle()`, puis `Order.Combat.MoveAttack.Send(labor, SpaceLocation, DecisionSource.User)`) vers le cristal maison du joueur ; il combat tout ennemi croisé. Suivi toutes les 2 s, sans allocation : un soldat sans ordre est relancé ; un soldat qui ne se rapproche plus pendant 30 s, ou dont le calcul de chemin échoue 3 fois (postfix de `Task.OnPathFailed`, privée : pour un ordre `DecisionSource.User`, le jeu n'appelle pas `Labor.HandlePathFail`), part vers un relais posé 40 blocs plus loin vers la cible, sur une case marchable (`PathNodeRegistry`) ; si le relais échoue aussi, il est déclaré « sans chemin » et rentre à son cristal (avertissement une fois par attaque, choix consigné dans `docs/QUESTIONS.md`). Seuls les soldats à moins de 30 blocs du cristal rival sont choisis, dont `PartDefense` (arrondi au-dessus) restent. Un soldat mort, recyclé par le pool d'objets (`IsNullOrReleased`) ou passé à une autre faction (faction mémorisée au lancement) ne reçoit plus d'ordre. Au bilan (plus aucun soldat engagé, attaque remplacée ou 15 min de suivi), les survivants rentrent au cristal rival et l'attaque est effacée de l'état sauvé (`e.assaut`, via `CsrRivalAttaqueEnCours`) : elle n'est plus relancée au chargement. Au chargement d'une attaque en cours, la reprise attend `LevelReady` (`Rival : attaque n° N en cours à la sauvegarde, reprise quand le niveau sera prêt.` puis `… reprise après chargement, K soldat(s) renvoyé(s).`) ; les soldats à plus de 30 blocs de leur cristal repartent. Chaque `Tick` du plugin (base, attaque, mode) est gardé par un `try` ; une erreur pendant la pose de la base l'arrête (`Rival : erreur pendant la pose de la base, pose arrêtée …`) au lieu de la retenter à chaque image. Au début de chaque partie (`CsrRivalChoisir`, `CsrRivalCharger`), la faction rivale, la difficulté et le suivi d'attaque sont remis à zéro.
- **Base, cause** : `base vérifiée, 0/354` : la base était posée au chargement du niveau, avant que le terrain et la physique soient prêts. **Correction** (`RivalBase.cs`) : la pose attend le signal `LevelReady` puis 2 s ; si le contrôle de santé trouve la base absente (cases vides), elle est reposée une fois.
- **Nom du mode, cause** : une partie Rival est sauvée comme Conquête (voulu, pour se recharger sans le plugin), donc une partie rechargée a pour mode la Conquête ; et le panneau des factions écrit en dur `##mode_conquest` sur la ligne neutre (`ConquestFactionPlayersPanel.lua`). **Correction**, affichage seulement (mode lancé et `Disk_WriteMeta` inchangés) : `NomMode.cs`, postfix de `UIGameObserver.lua_GetModeName` (titre de l'intro, sous-titre de victoire et de défaite) qui rend `##mode_rival` quand le Rival est actif (mode `AssetRival`, preset `PresetRival` ou faction rivale démarrée), et de `lua_GetPresetName` qui rend le preset Rival de la difficulté ; superposition du panneau des factions (`UIGame.GetModeName() == "##mode_rival"`). **Limites** (`docs/QUESTIONS.md`) : la liste « Charger une partie » et la liste des sauvegardes en jeu montrent encore « Conquête » pour une partie Rival, et le regroupement « Similaire » du menu de sauvegarde ne range pas ensemble les parties Rival.
- **Journal attendu** : `Patch OK : Rival.Attaque (Task.OnPathFailed …)`, `Patch OK : Rival.NomMode (UIGameObserver.lua_GetModeName …)`, `Patch OK : Rival.NomMode (UIGameObserver.lua_GetPresetName …)` ; `Rival : base en attente du niveau prêt …`, `Rival : niveau prêt, pose de la base (N blocs prévus).`, `base vérifiée, N/N blocs en place` (ou `base absente, nouvelle pose de N blocs`) ; à chaque attaque `Rival : attaque n° N, cible (x, y, z) à D blocs du cristal rival (dénivelé H).`, puis toutes les 30 s `Rival : attaque n° N, t+Xs : engagés E, distance moyenne D blocs, sans chemin S, arrivés A, morts M, en route vers un relais R (relais posés, échecs de chemin, relances)`, une fois `Rival : attaque n° N, arrivée : premier soldat à D blocs de la cible, T s après le départ.`, éventuellement `aucun chemin trouvé jusqu'au joueur pour …`, et un bilan quand plus aucun soldat n'est engagé (`… N renvoyé(s) au cristal rival.`).
- **À observer en jeu** : sur une **nouvelle** partie Rival, la base complète autour du cristal rival ; à la première attaque (15 min), les soldats rivaux sortent et marchent jusqu'au cristal du joueur, la distance moyenne baisse d'une ligne de 30 s à l'autre et la ligne `arrivée` paraît ; « Rival » (et la difficulté Rival) dans le titre de l'intro, le sous-titre de victoire ou de défaite et le panneau des factions, aussi après rechargement d'une sauvegarde Rival ; une Conquête ordinaire affiche toujours « Conquête ».

**Rapport du 18/12 (soir) : les attaques n'arrivent jamais (même version).** Journal : soldats rivaux partis de y = 55, colonie du joueur vers y = 137, bouchon permanent à (480, 55, 357), aucune ligne `arrivée`.
- **Cause** : la colonie du joueur, perchée 80 blocs plus haut, n'est reliée au pied de la base rivale par aucun chemin ; le jeu n'en dit rien (ordre `DecisionSource.User`) et tous les soldats s'entassaient au même relais, attaque après attaque.
- **Vérification du chemin avant l'assaut** (`Attaque.Assaut`, qui rend maintenant 0 ou un délai de nouvel essai) : la région de connaissance (`Knowledge.Instance.knowledgeUpdater.RegionsOf`) du pied d'un soldat est comparée à celles des cases marchables autour du cristal visé : `Atteignable` (attaque lancée), `Ralliement` (un point de ralliement atteignable sur la route), `Inaccessible` (attaque annulée) ou `Inconnu` (attaque lancée, comme avant). Une attaque annulée est rendue au compteur (`e.attaques - 1`) et retentée après 60, 120, 240, 480 puis 900 s (`e.attente`, superposition `CsrRivalAttaque`) ; une attaque sans aucune arrivée compte aussi comme un échec ; après un échec, un seul soldat part en éclaireur, au lieu de toute l'armée.
- Un soldat qui a déjà essayé un relais et cumule 3 échecs de chemin est déclaré « sans chemin » ; les soldats qui rentrent visent un point libre à 4–6 blocs du cristal rival (anneau), pas tous la même case. `CsrRivalEnvoyer` rend faux hors attaque : chevaliers et archers ne sont comptés que s'ils ont vraiment reçu l'ordre.
- **À observer** : à chaque attaque, une ligne `vérification du chemin` ; sur une carte où la colonie est inaccessible, `attaque n° N annulée, aucune cible atteignable … ; nouvel essai dans D s`, une attaque annoncée trop tôt `repoussée de D s`, puis, au premier essai suivant, « un seul soldat part en éclaireur » ; plus de bouchon de dizaines de soldats au même endroit (480, 55, 357 dans la partie du 18/12) ; sur une carte reliée, la ligne `arrivée` comme avant.
- **Relecture** : (1) la suite d'échecs revient à zéro au bilan quand aucun soldat n'a été « sans chemin » (`… aucun soldat sans chemin, la prochaine attaque repart au complet.`) : un éclaireur tué en route ne réduit plus toutes les attaques suivantes à un seul soldat. (2) Une attaque reportée ne relance plus l'alerte « attaque imminente » (`e.alerte` laissé vrai pendant le report). (3) Une arrivée près d'un point de ralliement (verdict `Ralliement`) ne compte plus comme un chemin jusqu'au joueur. (4) Le bilan d'une attaque remplacée est fait avant de choisir la composition de la suivante (éclaireur ou armée).

**Retour du 18/12 : « le rival ne peut pas sortir de son château pour m'attaquer » (même version).** Capture et journaux du 18/12 : base rivale en (479, 55, 360), porte vers +Z, cristal du joueur en (554, 137, 629), à 291 blocs et 82 blocs plus haut.
- **Cause** : la base n'est pas fermée (les soldats ont atteint (498, 55, 390), hors de l'enceinte, et la porte n'est jamais dans la liste des blocs réparés) ; c'est le joueur qui est inatteignable à pied. Les Bricktrons du joueur descendent jusqu'à la base rivale (portail à y = 70, sauts), mais aucune pente ni escalier ne remonte. La vérification par régions de la version précédente ne pouvait pas le voir : les régions du jeu (`KnowledgeDisjointRegionsFinder`) réunissent deux zones par union-find **sans tenir compte du sens**, si bien qu'une descente à sens unique (branche `StepDown`) du plateau du joueur vers celui du Rival met les deux dans la même région, et la vérification disait « atteignable ». Les patchs de chemin des autres plugins (échelles, brouette : postfix de `BranchEvaluator.CanCross`) ne refusent rien hors de leurs cas : écartés. Les journaux des attaques n° 10 et 11 venaient d'une DLL plus ancienne (pas de ligne `vérification du chemin`).
- **Analyse à pied avant l'attaque** (nouveau `Chemins.cs`, `RechercheOrientee`) : A* pondéré sur le graphe de chemin du jeu (`PathNodeRegistry.TerrainLod`, niveau de détail 0), qui suit les branches **dans leur sens** avec le même test de passage que les soldats (`SearchPathRequest.BranchEvaluator.CanCross`, escalade selon `Interaction.CanClimb()` d'un soldat rival ; les échelles de Logistique et les liens de chemin comme les portails y sont donc compris). Départ : une case marchable près du cristal rival ; but : à 10 blocs du cristal du joueur. Découpée en tranches de 1 500 cases par image, 120 000 cases et 60 s au plus, sans allocation par image (table et tas gardés d'une recherche à l'autre) ; pendant l'analyse, `CsrRivalAssaut` rend 5 s au Lua, qui rappelle avec le même numéro.
  - **chemin trouvé** : l'attaque part au complet (plus d'éclaireur) et les soldats suivent des **étapes** posées toutes les 20 cases le long du chemin : le calcul de chemin du jeu n'a plus à trouver 300 blocs d'un coup ; le progrès se mesure en longueur restante, les relais visent l'étape courante ; un soldat passe à l'étape suivante dès qu'il est à moins de 10 blocs de la sienne (sans s'y arrêter), et l'étape reprise après un relais ou un chargement est la plus avancée parmi celles à moins de 20 blocs et 4 blocs de hauteur (pas de saut d'un lacet à l'autre sur une rampe) ;
  - **aucun chemin** : la cause est écrite, « base fermée » si les soldats ne s'éloignent pas à plus de 11 blocs du cristal (mesuré par cette analyse seule, pas par le contrôle de la base qui peut dater), sinon « joueur inatteignable à pied » avec le dénivelé et le point atteint le plus proche ; puis, dans l'ordre : un Bricktron du joueur atteignable à pied devient le point de ralliement ; sinon, avec le nouveau réglage **`RepliSiInatteignable`** (vrai par défaut), les soldats vont au point atteignable le plus proche du cristal du joueur, y restent 3 min et rentrent (délai doublé avant l'attaque suivante) ; sinon l'attaque est annulée et retentée (60, 120, 240, 480 puis 900 s) ;
  - **analyse interrompue** (plafond, durée, pas de case de départ) : vérification par régions, comme avant.
  - **Portes** : comme le test du jeu (`CanCrossAt`), une case où `SearchPathRequest.HasBlockerAt` voit un obstacle pour un Bricktron rival de référence (un soldat près du cristal, sinon le Bricktron rival le plus proche) est refusée : les portes fermées du joueur arrêtent l'analyse, celles du Rival non. Sans Bricktron rival, pas de test d'obstacle.
  - Après une grosse recherche (plus de 20 000 cases), la table et le tas sont rendus à leur taille de départ une fois le résultat lu.
  - Après un chargement, l'attaque reprise renvoie d'abord les soldats, puis l'analyse leur donne les étapes (cible : case marchable près du cristal du joueur), ou les rappelle si le joueur est inatteignable (compté comme un échec, délai avant l'attaque suivante).
- **Sortie de la base** (`RivalBase.cs`) : 10 s après la pose (et au chargement, 10 s après le niveau prêt), une recherche en largeur depuis le cristal, dans une boîte de 13 blocs autour de lui, cherche une case hors de l'enceinte ; une ligne de journal dit si la base a une sortie à pied et par où elle passe le mur. Avant chaque passe de réparation, la même recherche est refaite en comptant pleins les blocs à reposer : si la base resterait ouverte, tout est réparé ; sinon, les blocs posés sur le chemin de sortie actuel sont laissés ouverts (abandonnés). Ce contrôle n'est refait que si l'ensemble des blocs à reposer change, ou toutes les 60 s (pas de recherche toutes les 5 s pendant un siège) ; une recherche arrêtée au plafond de 6 000 cases vaut « non contrôlée », jamais « fermée ». Le centre de la base (cristal) est sauvé en 5e champ de l'état ; une sauvegarde plus ancienne prend le milieu des blocs posés.
- **Journal attendu** : au chargement `Rival : base, sortie praticable à pied : passage du mur en (x, y, z), N cases …` (ou l'avertissement `Rival : base fermée : aucune sortie praticable à pied depuis le cristal …`, ou `sortie de la base non contrôlée …`) ; à chaque attaque `Rival : attaque n° N, analyse du chemin à pied depuis le cristal rival jusqu'au joueur (x, y, z) (D blocs, dénivelé H)…`, puis `vérification du chemin à pied : chemin trouvé, N cases, E étape(s) (V cases parcourues).`, ou `… : joueur inatteignable à pied : … ; repli : les soldats vont au point atteignable le plus proche …`, ou `attaque n° N annulée, ne peut pas sortir : base fermée : …` / `… joueur inatteignable à pied …`, ou `analyse à pied interrompue après N cases parcourues ; …` suivi de la vérification par régions ; à la fin d'un repli `attaque n° N repli tenu 180 s (joueur inatteignable à pied), soldats rappelés …` ; en réparation, `Rival : bloc de base (x, y, z) laissé ouvert : le reposer fermerait la dernière sortie à pied de la base …`.
- **À observer en jeu** (sur la partie du 18/12 rechargée) : la ligne `base, sortie praticable à pied` au chargement ; à l'attaque suivante, la ligne d'analyse puis `joueur inatteignable à pied` avec un dénivelé d'environ 82, et les soldats qui sortent jusqu'au point de repli (ou jusqu'à un de vos Bricktrons descendu), y restent 3 min puis rentrent ; plus de soldats bloqués dans l'enceinte. Sur une carte où votre colonie est reliée par une pente : `chemin trouvé`, et les soldats qui avancent d'étape en étape jusqu'à la ligne `arrivée`. Le temps d'analyse (écart entre la ligne d'analyse et la ligne de vérification) doit rester de quelques secondes, sans saccade.

## Ennemis 0.1.0 — nouveau plugin : le Voltron, Corruptron volant des vagues

Nouveau plugin `fr.kiwisavage.castlestoryrework.ennemis` (`mods/Ennemis`, nom affiché « Enemies »), qui dépend de l'IA 0.41.2 (fiche `docs/design/ennemis.md`, décisions de `docs/QUESTIONS.md` : nom Voltron, Invasion et attaques de Conquête seulement, blocs exposés du sommet à la force d'un Corruptron, toits protecteurs, pas de Crawler en V1). Dans le jeu d'origine, tous les ennemis marchent et cherchent un chemin : un mur fermé suffit à tenir une vague, et un Bricktron dehors ne craint rien tant que les murs tiennent.

- **Apparition** (superpositions, ordre 4) :
  - `invasion.lua` : après le calcul de `budgetForWave`, `CsrEnnemisVolants(vague, budget)` donne le nombre de volants, et leur coût (`CoutVolant`, 4) est retiré du budget avant les presets du jeu. La vague compte donc moins de Corruptrons à pied, pour le même budget. Les volants sont créés comme les Corruptrons de la vague (même niveau, même raid, même balise), puis `CsrVoltron(unité, cristal)` les marque.
  - `conquest/Raid.lua` : même partage de l'aggro d'une attaque contre un cristal du joueur. Un compteur `Registry.CsrAttaques`, sauvegardé avec la partie, tient lieu de numéro de vague pour `PremiereVague`. Le bac à sable n'a pas de vague et n'est pas touché.
  - Nombre = budget × `PartVolants` % / `CoutVolant`, arrondi par défaut et plafonné par `MaxVolants` (volants vivants compris). Avec Météo, pendant un orage, la part est ×`BonusOrage` (1,5), sans dépasser 100 %. L'orage est lu par réflexion (`CastleStoryRework.Meteo.Meteo.Actuel`), sans dépendance.
- **Vol** (`Volant.cs`, hôte) : un préfixe sur `Locomotion4.BrixUpdate` saute la locomotion des seuls volants : ni chemin, ni animation de marche, ni collage au sol. La `Labor` du Corruptron est désactivée, et la position passe par `Locomotion4.SetPosition(forcé)`. Le volant vole en ligne droite, à `AltitudeVol` (9) blocs au-dessus du voxel le plus haut sous lui et 4 blocs devant, lus toutes les 0,25 s ; un mur compte comme du sol. Il monte sur place si un voxel lui barre la route, et ne traverse jamais le terrain.
- **Cibles** (`Cibles.cs`), revues chaque seconde :
  1. un Bricktron à découvert dans `RayonCible` (16), les isolés d'abord (aucun autre à 4 blocs). Un Bricktron avec un voxel non vide à 7 blocs au plus au-dessus des pieds n'est jamais visé, et un piqué est annulé si sa cible s'abrite ;
  2. sinon, un bloc exposé du sommet (premier voxel d'une colonne vue du ciel, posé par un joueur, pas invincible) autour de la balise du raid. Le balayage est étalé (48 colonnes par image, rayon ≤ 20, relancé toutes les 4 s), et un bloc visé est réservé pour que les volants se répartissent ;
  3. sinon, le cristal visé ;
  4. sans aucune cible, le volant tourne autour de la balise.
- **Attaques** :
  - piqué à 3 blocs de la cible, un coup de griffe (`MeleeDamage` du Corruptron, `DamageReaction.Twitch`), puis remontée pendant 3 s ;
  - sur un bloc, le volant se pose et frappe toutes les 1,5 s avec `BlockBreaking` × `DegatsBlocs`, en dégâts de siège comme un Corruptron qui creuse. Il repart dès qu'il perd des PV ou qu'un Bricktron à découvert passe à portée.
- **Vulnérabilité** : PV max à `PVVolants` % (60) d'un Corruptron. Un préfixe sur `BricktronDamageReceiver.ApplyReactionServer` supprime le recul et l'étourdissement d'un volant ; les dégâts restent ceux du jeu. Un préfixe sur `_Kill` rend l'unité au jeu juste avant la mort (Labor réactivée, locomotion normale) : la chute et la disparition sont celles d'un Corruptron.
- **Sauvegarde** : marqueur dans `LuaDriver.UserTable`, sauvé avec l'unité (`CsrVolant`, `CsrVolantBalise`, `CsrVolantPV`). Un postfix sur `Labor.Start` (hôte) relit le marqueur pendant 15 s après le chargement, et le volant reprend son vol (`Ennemis : N volant(s) rechargé(s).`). Sans le plugin, ces clés sont ignorées et l'unité est un Corruptron à pied.
- **Alerte** : à la première vague avec des volants de la session, « Des créatures volantes approchent ! Abritez vos Bricktrons sous des toits. » (anglais selon la langue du jeu), par `GameSignals.OnAutoFadeDialog`.
- **Journal** : `Patch OK : Ennemis.RaidPresets / Vol / Reaction / Mort / Reprise` ; `Ennemis : vague 6, 3 volant(s) sur 12 unités (orage ×1,5)` ; toutes les 60 s s'il y a eu des coups, `Ennemis : N volant(s) en vol, M coup(s) de griffe en 60 s.`
- **Réglages** (F1, section `Ennemis`) : `Volants`, `PremiereVague`, `PartVolants`, `CoutVolant`, `VitesseVol`, `AltitudeVol`, `RayonCible`, `DegatsBlocs`, `BonusOrage`, `MaxVolants`, `PVVolants`. Avec `Volants` = faux, `CsrEnnemisVolants` rend 0 et les vagues sont celles du jeu.
- **Multijoueur** : tout tourne sur l'hôte, sans message réseau en V1 (le n° 9434 reste réservé). Les invités voient la position répliquée par le transform réseau du Corruptron.
- Outils et dépôt : Ennemis est ajouté à `versions_mods.py`, `Verifier-Depot.py`, `Generer-Versions.py`, `Generer-Icones.py` (fonction `ennemis()`), `Construire-Paquets.ps1` et `Generer-Superpositions.py`. Ce dernier a une nouvelle liste `HORS_WORK` (Agriculture, Ennemis) et compare à l'original les fichiers que seuls ces mods touchent. Ennemis figure aussi dans les workflows `publier.yml` (tag `ennemis-v…`, `NEXUS_FILE_ID_ENNEMIS`) et `etiquettes.yml` (« mod: Ennemis »), dans les modèles de ticket, les README et `publication/`.
- **Relecture** (code-reviewer) :
  - la Labor d'une unité neuve n'est plus coupée à l'enregistrement, avant son `Start`. `Volant.Tick` la coupe à partir de la 2e image, ou `Labor.Start` si elle démarre après ;
  - la Labor est toujours rendue quand un volant quitte le registre (objet désactivé ou recyclé, passage en invité), pour qu'un Corruptron recyclé par la réserve ne reste pas sans IA ;
  - le marqueur de sauvegarde n'est écrit que si l'unité est vraiment devenue un volant ;
  - les PV max réduits sont réimposés chaque seconde, au cas où `set_CharacterLevel` les recalcule après une reprise ;
  - en Conquête, le volant reçoit `OriginalSpawnCrystal` comme les Corruptrons de `Raid.SpawnAt` ;
  - un avertissement unique est écrit si `CsrVoltron` reçoit une unité illisible ;
  - garde sur le cristal en croisière ;
  - la description de `CoutVolant` cite les deux barèmes (Invasion : Corruptron 5, Biftron 20 ; Conquête : 3 et 12).
- **À observer en jeu** : vague 4 d'Invasion, des volants au-dessus des murs ; un Bricktron dehors attaqué en piqué, un Bricktron sous un toit ignoré ; archers qui les abattent ; volants posés sur le sommet du château ; sauvegarde puis rechargement en pleine vague ; vue d'un invité. Il faut surveiller la fluidité chez l'invité, l'animation figée en vol et la réaction des archers à une unité dont la Labor est coupée.
- Limites de la V1 :
  - aucune apparence propre : c'est un Corruptron qui vole, figé dans sa dernière pose, sans corps de Minitron ni particules ;
  - le nom « Voltron » n'est pas affiché ;
  - pas de contrôle de l'eau pour se poser ;
  - l'alerte ne s'affiche que chez l'hôte.

## Agriculture 0.1.0 — nouveau plugin : champs de fibre (semis, pousse, récolte, resemis)

Nouveau plugin `fr.kiwisavage.castlestoryrework.agriculture` (`mods/Agriculture`), qui dépend de l'IA 0.41.2 (fiche `docs/design/agriculture.md`, décisions de `docs/QUESTIONS.md` : graine = 1 fibre, récolte par la zone de récolte existante, pas de repousse sauvage, pas de faim, herbe ou terre suffisent). Dans le jeu d'origine, une plante ne pousse jamais : `PlantRegistry` garde une croissance fixe, et une plante récoltée ne revient pas, si bien que la fibre finit par manquer.

- **Plan « Champ »** (`Champ.cs`, `Blueprints.CsrChamp`) : copie du plan de bloc de haie (`Hedge_Block`, à défaut `Stone_Brick`) créée à l'exécution comme l'échelle de Logistique (`Factory.AddAsset<CloneTemplate>`, identifiant réseau tiré du nom). Il coûte `CoutGraine` fibres (1 par défaut). Un composant `ChampMarqueur` le distingue. Il est rangé dans le menu des structures, groupe des ateliers, après le métier à tisser (`Meta_Structure.lua` et les deux `language.csv` en superposition, ordre 3 après Magique, icône `CsrIcon("champ")` = plante teintée en vert).
- **Pose** : un postfix sur `ValidatorComponent.Validate` et `GetCurrentState`, et un préfixe sur `UpdateBlueprintState`, qui écrit `_validateCache`, rendent le plan « Obstrué » (rouge) si la case sous le plan n'est pas de l'herbe (ID 2) ou de la terre (ID 6, 7, 9, ou nom en Grass ou Dirt). Même résultat si la case n'est pas le sommet de sa colonne, s'il y a un bloc dans les 12 cases au-dessus, une plante (même sauvage), un arbre ou un rocher, si elle est déjà semée, ou si `MaxCasesSemees` est atteint (cases semées + plans Champ posés en attente). Le contrôle est fait une seule fois par image, par plan et par case.
- **Semis** : un préfixe sur `Blueprint.OnReceivedNewItem` (hôte, plan plein) remplace la transformation en bloc. L'hôte crée une plante du jeu (`PlantRegistry.Add(sol, -1, 0.05)`, type tiré de la case, donc le même chez tous, avec le tirage `UnityEngine.Random` sauvegardé puis rendu), puis le plan est détruit. Aucun bloc n'est jamais posé.
- **Pousse** (`Pousse.cs`, hôte) : toutes les `IntervallePousse` s (10) de jeu, les cases semées, et elles seules, gagnent `intervalle / DureePousse` (480 s) × multiplicateur. Le désert et l'hiver valent ×0,5. La pluie et l'orage du plugin Météo valent ×`BonusPluie` (1,5), la neige ×0 ; ces valeurs sont lues par réflexion, sans dépendance. `GameSignals.PlantChanged` n'est envoyé que si le stade visible change ou si la plante devient mûre. Le coût est linéaire : 400 cases au plus par défaut, sans allocation par image.
- **Récolte** : un préfixe sur `NatureHarvestGoal.IsMatchFor` refuse une plante semée tant qu'elle n'est pas mûre. Un préfixe sur `PlantRegistry.Break` (hôte) donne `RecolteChamp` fibres (2) pour une plante semée mûre et rien pour une plante pas encore mûre ; puis, si `Resemer` est actif, il replace un plan Champ sur la case, au plus 10 par image. Une plante semée cassée avant maturité ne rend rien, mais sa case est elle aussi resemée. Le plan rejoint son projet d'origine ; si ce projet a disparu ou a été recyclé (netId changé), il va dans un projet de construction de repli de sa faction, comme `UNetBlueprint`. Les plantes sauvages ne changent pas.
- **Sauvegarde** : un postfix sur `Asset_Map.Disk_WritePlants` écrit `csr_agriculture.json` à côté de `plants.json` (case, position et rotation du plan). Il est relu par un postfix sur `Disk_ReadPlants`. La croissance est déjà sauvée par le jeu. Une case dont la plante a disparu (bloc creusé, recouvert) est oubliée après 10 s. Sans le plugin, le fichier est ignoré et les plantes restent figées.
- **Multijoueur** (`AgricultureNet.cs`, état n° 9433, annonce n° 9440, nouveau numéro) : copie de la poignée de main de Météo. L'invité qui a le plugin s'annonce, l'hôte lui envoie la liste complète puis, au fil de la partie, les semis, les changements de stade, les maturités et les retraits, par lots de 50 cases au plus. Un invité sans le plugin ne reçoit rien et voit les plantes figées.
- `Actif = false` : une ligne de journal, puis aucun patch, aucune superposition, aucun plan : c'est le jeu d'origine.
- Outils et dépôt : Agriculture est ajouté à `versions_mods.py`, `Verifier-Depot.py`, `Generer-Versions.py`, `Generer-Icones.py` (fonction `agriculture()`), `Construire-Paquets.ps1` et `Generer-Superpositions.py` (toutes les combinaisons, et application sur la copie `work/`, qui ne l'a pas). Il figure aussi dans les workflows `publier.yml` (tag `agriculture-v…`, `NEXUS_FILE_ID_AGRICULTURE`) et `etiquettes.yml` (« mod: Agriculture »), dans les modèles de ticket et dans `publication/`.
- **Relecture** (code-reviewer) :
  - une tâche de récolte (`NatureHarvestGoal`) garde la donnée de la plante qu'elle visait. Une plante sauvage déjà visée (croissance 1) et remplacée par un semis était donc récoltée tout de suite. `IsMatchFor` et `Break` relisent maintenant la plante actuelle de la case, et une case qui porte déjà une plante est refusée ;
  - la construction instantanée (bac à sable, éditeur : `UNetBlueprint._FinishSpawnBlueprint` → `Blueprint.MorphToObject`) posait un bloc de haie. Un préfixe sur `MorphToObject` sème la case, détruit le plan et ne rend aucun objet. Les plans de démolition (`IsAnti`) restent au jeu et à `Demolition.MorphToObjectPrefix` de l'IA ;
  - le cache de validation d'un plan passait à l'objet recyclé par la réserve, si bien que des cases valides étaient refusées. Le cache garde maintenant la case contrôlée et il est remis à zéro dans `OnEnable`/`OnDisable` ;
  - le resemis appelait `BuildGoalProvider.AddObject` par réflexion, mais c'est une méthode d'extension (`Brix.Game.Network`), si bien que la réflexion ne la trouvait pas. Elle est maintenant appelée directement, dans un `try` par case ;
  - le patch `OnReceivedNewItem` est posé en premier ; s'il échoue, aucun plan Champ n'est créé ;
  - le plafond compte les plans en attente ;
  - la faction est sauvée par case (champ facultatif, l'ancien format reste lisible) ;
  - il y a un projet de repli par faction ;
  - l'échec d'accès à `_validateCache` donne un avertissement unique ;
  - le README ne promet plus rien aux joueurs sans le plugin.
- Limites de la V1 :
  - les messages « Pose refusée » et « Plafond atteint » de la fiche ne sont pas affichés : seul le rouge du plan les signale ;
  - après un rechargement, un resemis garde sa faction (nom gardé dans `csr_agriculture.json`), mais il est attribué à l'utilisateur local de l'hôte ;
  - une plante semée cassée avant maturité ne rend rien (la case est resemée) ;
  - la fiche prévoit `CoutGraine` de 0 à 5 ; la plage est ici de 1 à 5, car un plan sans coût ne serait jamais « plein ».
- À observer en jeu :
  - les lignes `Patch OK : Agriculture.…` (OnReceivedNewItem en premier, MorphToObject, Validate, UpdateBlueprintState, PlantRegistry.Break, NatureHarvestGoal.IsMatchFor, Asset_Map) ;
  - `Agriculture : plan CsrChamp enregistré (…)` et `Agriculture : coût du plan : … → …` ;
  - `Agriculture : N cases semées, M mûres (tic, …)` au plus une fois par minute ;
  - `Agriculture : N cases semées sauvegardées` et `… rechargées` ;
  - côté invité, `Agriculture réseau : champs reçus de l'hôte`.
  - Points à vérifier en priorité :
    - les bâtisseurs remplissent-ils le plan (chemin des plans de bloc) ;
    - une zone de récolte déjà tracée prend-elle les plantes qui mûrissent ensuite ;
    - le plan est-il visible sans déblocage ;
    - en bac à sable avec construction instantanée, un plan Champ donne une jeune pousse et pas de bloc de haie ;
    - une case portant une plante sauvage est rouge ;
    - une plante semée cassée avant maturité (creusée ou piétinée) laisse la ligne `plante semée cassée avant maturité … case remise au resemis` et un nouveau plan ;
    - après un rechargement, le resemis appartient à la bonne faction (`nouveau projet de construction pour les resemis (faction …)`).

## Logistique 0.1.2 — nouvel identifiant du plugin

Sortie minimale, décidée par l'utilisateur le 19/12/2026 : la 0.1.1 publiée, avec seulement le nouvel identifiant. Les rails et wagons, le pont-levis et la herse, les outils améliorés et les ordres de roue de la brouette, pas encore testés en jeu, restent sur `development` pour la version suivante.

- **Identifiant** : GUID `fr.kiwisavage.castlestoryrework.logistique`, réglages repris automatiquement de l'ancien fichier (voir « IA 0.41.3 / Magique 0.2.1 / Diag 0.14.2 / Météo 0.1.1 »). `[BepInDependency]` et dépendance Thunderstore : IA 0.41.3.
- **Publication** : les deux captures (échelles, brouettes) dans la description du paquet.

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

## Magique 0.2.0 — mage bâtisseur, délai de passage du portail, effets vus par tous, cristaux terminés sur l'autel

- **Baguette du mage perdue** (retour du 18/12 : « la baguette a été perdu je crois »). Journal de la partie précédente : « Fefwaf a rangé sa baguette : ouvrier », puis 7 objets déplacés et 3 abandons par le regroupement des râteliers de l'IA, et plus aucune trace de la baguette. Un regroupement abandonné ou un rangement raté laisse l'objet en main ou au sol, et le jeu ne ramasse jamais un accessoire au sol. Nouveau fichier `PiecesEgarees.cs` (hôte seulement, toutes les 10 s) : chaque pièce du kit (modèles de fabrique exclus, `netId` 0) est classée (portée par X, sur le râtelier « R », tenue par X, rangée dans « S », au sol à (x, y, z)) et chaque changement d'état est journalisé (« [Mage] pièce « CsrBaguette (0) » : … », 200 lignes au plus) ; la dernière colonie connue est retenue. Une pièce au sol à deux relevés de suite (20 s) est rangée dans le râtelier le plus proche de cette colonie qui a de la place (« … égarée au sol à … : rangée dans le râtelier « … » (n m). »), comme la trousse de Logistique sortie de la forge. Les pièces du mage ne sont de toute façon plus regroupées (`Rateliers.ObjetsFixes`, ci-dessous).
- **Râtelier mélangé : chapeau du mage impossible à reprendre** (retour du 18/12 : « j'ai mélangé les items sur les rateliers avec outils et armes et il est impossible d'équiper les outils car il y a le chapeau du mage batisseur qui n'est pas récupérable » ; Bricktron sans équipement à rééquiper en mage, chapeau impossible à reprendre par un clic). Cause lue dans le journal : le regroupement des râteliers de l'IA (`Rateliers.Plan`) a séparé la baguette, la cape et le chapeau et les a mêlés à des outils d'artificier (les pièces du mage sont des clones de l'artificier, même classe d'exclusivité). Ensuite `ToolRack.GetKit` prenait le premier chapeau venu (le pointu) avec un bâton d'artificier, `HasFullKit` comptait des adjectifs qui ne correspondaient plus, et un chapeau isolé n'était proposé qu'en `GoPickUpFrom`, qui ne prend pas d'outil. Nouveau fichier `RatelierMage.cs` : postfixes sur `GetKit` / `HasFullKit` (priorité `LowerThanNormal`, après la trousse de Logistique) : un kit de mage complet sur le râtelier est donné entier (baguette, cape, chapeau) ; sinon les pièces de mage sont laissées hors du kit, calculé sur les autres objets avec les règles du jeu ; ligne unique par râtelier « [Mage] râtelier « X » mélangé : pièce(s) de mage isolée(s) (…) laissée(s) hors du kit… ». Postfix sur `GetContextualActionFor` : un clic droit d'un ouvrier les mains vides (même faction, sans le kit) sur un râtelier qui garde une pièce de mage isolée la reprend (`GoPickUpOne`, chapeau d'abord). Les râteliers qui contiennent une pièce de mage sont enfin exclus du regroupement de l'IA (`Rateliers.ObjetsFixes`, IA 0.41.2). Relecture : les pièces de mage sont aussi déclarées hors du kit ordinaire (`Rateliers.HorsKit`) pour que la trousse de Logistique ne les compte plus (le cas « trousse seule » était cassé quand des pièces de mage complétaient un kit d'artificier) ; chaque inscription et `RatelierMage.Init` ont leur `try` ; la trousse n'est cherchée que sur un râtelier qui porte une pièce de mage. Limites : sur un râtelier qui a deux kits complets, le kit de mage passe toujours en premier ; hors pièces de mage, `GetKit` et `HasFullKit` gardent les règles du jeu d'origine. À observer : un ouvrier sans équipement redevient mage par un clic droit sur un râtelier mélangé ; un chapeau isolé se reprend ; le journal ne montre plus de pièce de mage « présentée » d'un râtelier à l'autre.
- **Apparence du mage portée (capture du 18/12 : bande sombre au visage, ni chapeau pointu ni cape, long bâton pointe en bas, hache visible)**. Causes lues dans le relevé du journal : nos repères gardaient les axes de la pièce d'origine posée par le jeu sur l'os, et le « haut » de l'os de la tête n'est pas le Y du monde : le cône du chapeau partait de côté et seul son bord (doublure sombre) se voyait, en travers du visage ; la cape héritait de l'échelle (-1, 1, 1) et de la place de la sacoche sur la hanche (faces retournées, invisible) ; la baguette gardait les maillages du bâton d'origine (long, tenu pointe en bas) et son cristal était posé sur la sphère d'aura (plus gros maillage) ; rien ne cachait l'outil du jeu (hache) d'un porteur de baguette.
  - Ce qui change : postfixes `Toolbag.OnEquipTool` / `OnUnequipTool` (« Patch OK : … pièces du kit posées sur le corps, outils du jeu cachés » et « … outils du jeu rallumés au rangement »). À l'équipement, l'échelle de la pièce est remise en positif et nos repères sont placés en coordonnées du monde d'après le corps du porteur (boîte de ses `SkinnedMeshRenderer`) : chapeau à l'aplomb de l'os de la tête, juste sous le haut du corps ; cape au cou, juste derrière la surface arrière du corps ; tous deux orientés vers l'avant du porteur, haut = Y du monde, puis ils suivent l'os. Échelle du monde ramenée à 1, signe compris (parent en miroir). La baguette est maintenant faite en code (manche brun de 0,42, bague, cristal du jeu au bout) sous `CsrBaguetteVisuel`, le bâton d'origine est masqué comme les deux autres pièces ; `CsrApparenceMage.LateUpdate` la replace chaque image (après l'animation, sans allocation) à la main, pointe vers l'avant et le haut. Sur un porteur de baguette (si `Actif`), les rendus des outils du jeu en main droite, main gauche et dans le dos (sauf sacs) sont coupés, puis rallumés quand l'outil n'est plus porté, que la baguette est rangée ou que la pièce est désactivée (`LocalFactionVision.UpdateVisibility` reprend ensuite la main) ; seuls les rendus allumés au moment de la coupure sont retenus (un détail éteint exprès ou un mage ennemi sous le brouillard reste éteint), et rien n'est caché sur un tireur ni si `Actif` est faux. La pose locale de départ de la baguette, du chapeau et de la cape (position, rotation, échelle, et échelle de la pièce) est notée avant la première pose et remise au rangement, à la mort, au retour à la réserve (`OnDisable`). Chapeau et cape : si le corps n'est pas mesurable à l'équipement, ou pour sortir de la posture du râtelier, nouvel essai pendant les 10 s qui suivent (toutes les 0,5 s, porteur immobile de préférence, posture du moment au dernier essai) ; le décalage local par rapport à l'os est ensuite gardé. Aucun tableau alloué à l'équipement. Seules les pièces `Csr…` et les rendus des outils du porteur sont touchés.
  - À observer : chapeau pointu sur le sommet de la tête, plus de bande au visage ; cape dans le dos, du cou vers le bas ; baguette courte tenue pointe vers l'avant et le haut, cristal au bout ; hache (ou autre outil) invisible tant que la baguette est portée, de nouveau visible quand elle est rangée. Journal, une fois par pièce : « [Mage] « CsrXxx » posée sur le corps (relevé unique) : … repère … haut … ; rendus visibles n (…), masqués m. » (le « haut » du chapeau doit être proche de (0, 1, 0)), et « [Mage] outil du jeu caché sur un mage (relevé unique par outil) : « … » ». puis « [Mage] « CsrXxx » recalée sur le corps porteur immobile, après n essai(s) … (relevé unique) ».
  - **Test en jeu du 18/12 (capture de 18:32, journal l. 482-535)** : chapeau bon ; trois défauts corrigés. (1) **Cape détachée**, rectangle sombre flottant loin derrière : la boîte des rendus animés du porteur mesurait 1,25 × 1,77 au sol (outils, animations), d'où « 0.60 derrière » (borne haute). La cape est maintenant posée à 0,27 derrière l'os `Bricktron Spine`, le long de -avant du porteur, haut juste au-dessus de `Bricktron Neck`, pan étiré en hauteur jusqu'à 0,12 sous `Bricktron Pelvis` (longueur bornée 0,35 à 1) ; la boîte du corps ne sert plus qu'au chapeau, et le recalage refait la même pose (rien ne s'accumule). (2) **Baguette illisible** (petit objet bleu au bras) : manche de 0,42 et 0,02 de rayon, avec le bâton d'origine encore visible (Staff, Metal, Crystal). Baguette portée à 0,65 de long, rayon 0,035 → 0,024, tenue au quart de sa longueur (le bas dépasse sous le poing), bague plus large, cristal de 0,16. (3) **Rendus d'origine réaffichés par le jeu** (« rétablie : 5 / 6 / 2 rendu(s) ») : le sous-objet `Visual` des pièces est un `CloneTemplate` que le jeu remplit après notre masquage, et `Remasquer` ne passait qu'à chaque contrôle (0,5 puis 3 s). `CsrApparenceMage` tient maintenant la liste des rendus d'origine (hors enfants « Csr… »), refaite à chaque contrôle sans allocation (liste partagée) ou dès qu'un rendu a disparu, et à **chaque image** les éteint (`enabled = false`) et leur donne le maillage vide. Ils ne sont pas détruits, parce que le jeu peut garder des références (vision de faction, listes de rendus). `Maintenir` est retiré.
  - À observer (test du 18/12) : cape collée au dos, du cou aux fesses, qui suit le Bricktron ; baguette nettement visible dans la main gauche, pointe vers l'avant et le haut, cristal au bout ; plus aucun bâton, sacoche, boucle, casquette ni talisman d'origine, même un instant. Journal : « CsrCape posée : haut au cou, 0.27 derrière l'os Bricktron Spine (le long de -avant), longueur … » et, une fois par pièce, « [Mage] « CsrXxx » : n rendu(s) d'origine neutralisé(s) à chaque image (…) ; le jeu en avait rallumé m jusqu'ici ». Plus de ligne « apparence … rétablie ». Si le chapeau flotte au-dessus ou s'enfonce, la ligne donne la hauteur du corps et du repère pour corriger le décalage (0,06).
- **Palette mélangée cristal bleu / cristal purifié : infobulle fausse au survol** (retour du 18/12 : « je ne vois toujours pas la bonne infobulle au survol d'une palette qui contient cristal bleu et bleu raffiné »). Le journal de la partie n'avait aucune ligne « premier remplacement » : le remplacement d'icône par le nom affiché (voir le point suivant) n'a jamais pris, et le jeu ne transmet au panneau que des écarts de contenu groupés par nom de ressource. **Changement** (`CristauxSurvol.cs`) : le préfixe sur `OnInventoryChanged` réaffiche en entier, depuis le contenu réel du récepteur (`StoredItems`), tout contenant qui contient du cristal (hors brouettes et wagons, repris par Logistique) : une ligne par sorte d'objet, le cristal purifié reconnu par `Description.Value(Adjectif.purifiedBlueCrystal)` et le cristal bleu par ses fiches (`BlueCrystal`, `BlueCrystalChunck`), chacun avec son nom, sa quantité et son icône (`_Raw_Blue_Crystal`, icône du plugin pour le purifié). À la première reprise d'un panneau, les lignes posées par le jeu sont effacées (`ItemCounts.ClearAllResources`) ; ensuite, retraits puis ajouts, comme pour les brouettes. Un panneau repris le reste même quand les cristaux en sortent. Les autres contenants gardent le chemin du jeu.
  - **Suite, même jour** (« je ne vois toujours pas l'infobulle » ; journal : ni « premier remplacement » ni « réaffiché »). **Vraie cause** : le jeu ne compte pour l'affichage d'un contenant que les ressources dont la fiche est `AdjectiveInfo.UIRelevant` (filtre de `Description.GetUIRelevant`, lu par `InventoryTracker.CountInventory`), et ce drapeau n'est pas coché pour `BlueCrystal` ni `PurifiedBlueCrystal` : leurs changements n'arrivaient jamais au panneau, d'où le survol vide. Les deux fiches sont maintenant marquées à la préparation (faite aussi sans survol, par `CristauxSurvol.Tick`), puis tous les stockages déjà posés sont recomptés une fois (`InventoryTracker.Refresh(false)`). Lignes : « [Cristaux] survol : fiches marquées « à montrer » (UIRelevant) : BlueCrystal, PurifiedBlueCrystal. » et « [Cristaux] survol : N stockage(s) recompté(s) pour afficher leurs cristaux. »
  - **Validé en jeu le 18/12** (« ça marche ») : « fiches marquées « à montrer » (UIRelevant) : BlueCrystal, PurifiedBlueCrystal », puis « contenant à cristaux réaffiché depuis son contenu : Blue Crystal ×80 (Raw Blue Crystal) ». Le recomptage a trouvé 0 stockage : la préparation se fait au menu, avant le chargement de la partie, si bien que les palettes sont comptées d'emblée avec les fiches marquées. Pas de nouveau freeze : les plus longs restent ceux du chargement (LoadGameObjects, menus Lua).
  - À observer : « Patch OK : RecepteurOverheadDisplayDriver.OnInventoryChanged (survol des contenants à cristaux : une ligne par sorte, icônes du cristal bleu et purifié) » ; une seule ligne « [Cristaux] survol : contenant à cristaux réaffiché depuis son contenu : Blue Crystal ×a (…), Purified Blue Crystal ×b (…) ; le jeu transmettait « … » » (elle dit aussi ce que le jeu envoyait) ; au survol d'une palette qui contient les deux cristaux, deux lignes, chacune avec son icône et sa quantité.
- **Palette de cristaux bleus sans icône au survol** (retour en jeu du 18/12). Le survol (`RecepteurOverheadDisplayDriver.OnInventoryChanged`, nourri par `InventoryTracker`) lit `AdjectiveInfo.icon`, soit `_icon.Get32` : un accesseur d'une ligne que le JIT de Mono peut recopier dans l'appelant, si bien que le postfix de `Cristaux` sur cet accesseur n'y passe pas, et la clé d'icône laissée par le studio pour le cristal bleu donne l'icône « Missing » (transparente). Cause probable, non vérifiée en jeu. Nouveau fichier `CristauxSurvol.cs` : au premier survol après le chargement des fiches, la clé `_icon` / `_storedIcon` de `BlueCrystal`, `RawBlueCrystal` et `BlueCrystalChunck` est réécrite vers `_Raw_Blue_Crystal` / `_Stockpiled_Raw_Blue_Crystal` (tous les lecteurs la voient, inlinés ou non) ; un préfixe sur `OnInventoryChanged` remplace aussi l'icône reçue d'après le nom affiché (cristal bleu, et cristal purifié, qui n'a pas de clé dans la base d'icônes). Table faite une fois, aucune allocation ensuite.
  - À observer : « Patch OK : RecepteurOverheadDisplayDriver.OnInventoryChanged (icône du cristal bleu au survol des palettes) » ; au premier survol, une ligne « [Cristaux] survol : icône de « RawBlueCrystal » (…) : <ancienne clé> → _Raw_Blue_Crystal » par fiche trouvée ; l'icône du cristal apparaît au survol de la palette de cristaux bleus, et aussi dans une brouette qui en contient (Logistique).
- **Kit de mage jamais fabriqué, suite (partie du 14/12)** : le journal n'avait aucune ligne « [Capacités] autel … accepte maintenant le cristal purifié ». `Capacites.EstAutel` cherchait une fabrique nommée « fy_Altar », qui est le nom de la variable Lua et non celui de la fabrique : l'autel n'acceptait toujours pas le cristal purifié, et personne ne le livrait. L'autel est maintenant reconnu aussi par « Altar » dans la fabrique ou le nom du modèle. Le suivi de l'atelier (`DiagKit`/`SuiviKit`) ne démarrait qu'avec `AjoutPrefix`, qui n'avait pas reconnu la commande : il démarre aussi dès qu'une pièce du kit apparaît dans la file affichée (« [Mage] kit : pièce du kit vue dans la file de … (modèle …) »), et une commande non lue est notée une fois avec son type.
- **Kit de mage bloqué après la baguette (partie du 14/12, « seulement le bâton qui reste dedans »)** : le journal montrait la cape démarrée, son tissu livré, mais aucun opérateur, et la baguette toujours dans l'autel (`Outil -> 1`, seule place d'outil de l'autel). Le jeu ne voit comme produit à emporter (`CraftingInventory.ItemToPickup`) que celui de la recette **en cours** : dès que la cape démarre, la baguette n'est plus ni produit ni ingrédient, personne ne la sort, et `CraftingStation.NeedsWork` refuse la cape faute de place pour elle. Postfixes de `CraftingInventory.ItemToPickup` et `CraftingStation.ProductionIs` : une pièce du kit finie (`CsrMarqueMage`) posée dans un atelier est donnée à emporter comme un produit (ligne « [Mage] kit : … donnée à emporter », une fois par session). Recherche bon marché : liste des pièces vivantes tenue par `CsrMarqueMage`, contenu de l'atelier parcouru seulement s'il existe une pièce hors des mains d'un Bricktron.
- **Retour de KiwiSavage (captures du 14/12) : « le mage bâtisseur manque cruellement de finition »**. Une fois portées, les pièces montraient le bâton du géomancien d'origine (bois non teinté, embout rouge), la sacoche et la casquette rouge de l'artificier ; le cristal flottait à côté du bâton et une forme sombre apparaissait près des pieds. Nos ajouts étaient placés au centre de la boîte de sélection de la racine, qui ne correspond pas à l'endroit où la pièce est dessinée une fois portée. Correctifs : (1) le cristal de la baguette, le chapeau pointu et la cape sont maintenant accrochés au **rendu principal** de la pièce d'origine (plus gros maillage), au bout ou au centre de son maillage : ils suivent la pièce là où le jeu l'affiche ; repli sur l'ancienne boîte si aucun maillage n'est trouvé. (2) Nouveau composant `CsrApparenceMage` sur chaque pièce : à l'activation, toutes les 0,5 s pendant 10 s puis toutes les 3 s, il remasque les maillages d'origine de la cape et du chapeau, et remet le bois teinté de la baguette, si quelque chose les a rétablis (nos enfants « Csr… » exceptés). Ligne « [Mage] apparence de « … » rétablie : n rendu(s) d'origine réaffiché(s) par le jeu » une fois par pièce. (3) Relevé unique, même sans `JournalDetaille`, à la première pièce portée de chaque sorte : « [Mage] « CsrBaguette » portée (relevé unique) : actif …, position monde …, accrochée à … » suivi de sa hiérarchie (rendus, maillages, matières, positions locales), pour finir la mise au point d'après une vraie partie. À observer : baguette bleutée avec le cristal au bout, dans la main ; chapeau pointu bleu sur la tête ; cape dans le dos ; plus de casquette rouge, de sacoche ni de forme sombre aux pieds.

- **Mage bâtisseur** (nouveau, fiches `mage-batisseur.md` et `personnages/mage-batisseur.md`, décisions utilisateur du 13/12/2026). Nouveau fichier `MageBatisseur.cs`, section F1 `Mage bâtisseur` (16 réglages, dont `SouplesseCape`, `Actif`, `PorteeSources` 20 (ex-`Portee` 14), `PorteeDePose` 11 (ex-`PorteePose` 6), `ChargesPorteesParMagie` 3, `OrbiteDesCharges`, `VitesseVol` 6, `HorsPortee`, `Specialise`, `LigneDeVue`, coût du kit, `Lucioles`, `Lumiere`, `Son`).
  - **Kit** : baguette, cape et chapeau pointu clonés à l'exécution depuis le bâton, la sacoche et le chapeau de l'artificier (`CsrBaguette`, `CsrCape`, `CsrChapeau`, marqués `CsrMarqueMage` ; la baguette porte aussi `CsrBaguetteMage`). Apparence : bâton teinté avec un cristal au bout, cape trapézoïdale bleu nuit, chapeau conique avec bord et bande bleu clair. Trois `RecipeInfo` (une par pièce, comme le kit d'artificier) reliées au numéro Lua 101 dans les tables de `LuaCrafting` (`_luaRecipeToRecipeInfo`, sens inverse, `_kits`) ; coût par défaut 2 cristaux purifiés + 1 planche + 1 tissu, réparti sur les pièces ; au moins 3 ingrédients au total (un par pièce), les manquants sont pris en planches avec un avertissement « [Mage] kit : coût réglé à … ». Si la fabrique perd les clones (recréée au chargement d'une partie), `Tick` les refait (contrôle toutes les 5 s, ligne « [Mage] kit : fabrique recréée … »). Recette à l'atelier de magie `fy_Altar` (superpositions : liste des recettes de l'atelier, `Meta_Recipe`, touche de raccourci, textes `##recipe_csr_magekit`). Le global Lua `CsrRecipeKitMage` n'est publié que si `Actif` et les superpositions sont actifs ; les objets C# sont toujours créés pour qu'une sauvegarde qui les contient se recharge. Les postfixes `Toolbag.SelectBestTool` rendent le modèle d'origine si le jeu choisit un clone : le kit d'artificier reste inchangé.
  - **Statut** : déduit de l'équipement, rien n'est sauvegardé. Les clones gardent la catégorie d'outil de l'artificier ; des postfixes sur `Occupation.GetOccupationTypeFromToolbag` / `GetJobFromToolbag` / `GetAnimationArchetypeFromToolbag` ramènent le porteur d'une pièce du kit au métier d'ouvrier (même avec `Actif = false`), sauf s'il tient aussi un outil de tireur d'origine (catégories arc, fronde, arbalète, alchimiste, artificier, lues par `Apparence.CategorieOutilIs` sur les outils non marqués) : un arbalétrier coiffé du chapeau de mage reste arbalétrier, et n'est pas mage. État relu au plus toutes les 2 s, et tout de suite après `Toolbag.CompileToolStatistics`, `OnEquipTool` et `OnUnequipTool`. Icône de sélection : postfixe `Builder.get_Icon32` (`Icones.Get("mage")`, faite dans `IconesMagique` à partir du portrait d'artificier du jeu, voir plus bas) ; pas d'autre texte de métier.
  - **Travail** (hôte seulement) : préfixe de `BuildGoal.GetWorkNode` pour un mage. La décision est prise quand le nœud s'exécute : objet trouvé par `Labor.Find`, dans un stockage à `Portee` cases au plus, ni au sol, ni dans un autre chantier, ni tenu par un Bricktron, ni réservé, ni dans un stockage qui bouge (brouette poussée), et visible si `LigneDeVue`. Le mage prend la charge à distance (`PickUpNode.TakeSome`, limitée à ce qui manque au bloc et à 20), attend la durée du vol (0,6 s de geste + distance / `VitesseVol` + 0,2 s par objet affiché), puis pose dans le plan sans bouger s'il est à `PorteePose` cases au plus (`StoreNode.StoreIn`), sinon il va au pied du bloc comme un ouvrier (`StoreNode.GoStoreIn`). Sinon, avec `HorsPortee = 0`, il fait le travail du jeu (à pied) ; avec `HorsPortee = 1`, il laisse le chantier : le refus est appliqué dès `BuildGoal.IsMatchFor` (résultat retenu 3 s par chantier et par mage), pour que le chantier ne soit pas accepté puis abandonné en boucle. La prise est aussi bornée au nombre d'objets du même modèle non réservés du stockage (le test « réservé » ne voyait que le premier objet ; `TakeSome` choisit encore lesquels, limite notée dans le code). Avec `Specialise`, il refuse le nettoyage, les détritus, la transformation et la réparation. Il refuse toujours de creuser, d'aplanir, d'abattre, de récolter, les escaliers et les plans de démolition.
  - **Visuels** : sur l'hôte, objets en arc (24 vols au plus, 3 par sort), lucioles autour de chaque objet, éclat bleu à l'arrivée, lumière bleue au-dessus du mage pendant le sort, son du sort si `Son` (activé par défaut ; au plus toutes les 3 s) : `Son du sort` = `Alchemist_Attack_Prepare` par défaut, `Son de pose` facultatif (vide par défaut, le jeu joue déjà sa pose). Le son d'apparition `Bricktron_Spawn` est réservé au cristal et au portail (demande de l'utilisateur) et refusé dans ces réglages. Sur toutes les machines, le premier objet porté flotte au-dessus du mage (point d'extension `Portage.MainsVides` de l'IA : pas d'objet dans les mains). Mage détruit : sa charge flottante disparaît ; partie quittée (plus hôte) ou changement de scène (`SceneManager.sceneLoaded`, « Patch OK : mage bâtisseur (visuels éteints au changement de scène) ») : vols, charges et lumières éteints, caches vidés.
  - Journal : « Patch OK : mage bâtisseur (…) » (un par patch), « [Mage] kit : … », « [Mage] <nom> s'équipe de la baguette : mage bâtisseur. », « [Mage] <nom> fait voler n × … », « … : va chercher à pied. », « [Mage] bilan : … » toutes les 5 min (objets posés par lévitation, comptés à la pose réelle ; amenés par lévitation puis posés à pied ; à pied ; chantiers laissés ; sorts interrompus).
  - Relecture : patch `Toolbag.HasWepon` retiré (la méthode n'a aucun appelant dans le jeu ; l'ordre « prendre une arme » passe par le râtelier et `SelectBestTool`) ; recensement des mages (`FindObjectsOfType<Labor>`) toutes les 2 s seulement après avoir vu une baguette, sinon toutes les 10 s ; lumières des mages disparus purgées ; `Tick` protégé (une seule erreur journalisée) ; garde `IsNullOrReleased` au début du sort ; description F1 de `Specialise` complétée.
  - Retouches demandées par le game-tester (protocole `docs/tests/protocole-mage-batisseur.md`) : (1) `HorsPortee = 1` : le refus au choix du travail ne laissait aucune trace ; il écrit maintenant « [Mage] X : aucune source à portée pour Y (raison) : chantier refusé au choix du travail. » une fois par couple chantier/mage (au-delà de 12 lignes, une toutes les 30 s avec le nombre de refus), et chaque chantier laissé n'est compté qu'une fois dans le bilan (refus au choix et échec à l'exécution confondus). (2) et (5) Ordre du joueur ou plan annulé pendant un vol : le nœud de dépose ne s'exécutait jamais, l'entrée du sort restait en mémoire et les objets finissaient leur vol ; un relevé de l'hôte (toutes les 0,2 s, seulement pendant un sort) voit la tâche du jeu du mage changer ou le chantier libéré, éteint les objets en vol de ce mage dans un petit éclat là où ils sont, éteint sa lueur, retire l'entrée et compte un sort interrompu (« [Mage] sort interrompu (ordre du joueur ou travail changé | chantier annulé) : charge gardée par X. ») ; l'inventaire n'est pas touché. (3) Bilan : le compteur « à pied » compte des trajets, libellé corrigé en « trajet(s) à pied ». (4) `Son de pose` : joué seulement quand les objets arrivent au chantier, plus quand ils rejoignent le mage (cas amené puis posé à pied). Sons par défaut inchangés.
  - À observer : le kit apparaît à l'atelier de magie avec le bon coût ; un Bricktron qui l'enfile au râtelier reste ouvrier (pas d'archer), porte cape, chapeau et baguette, et son portrait montre l'icône du mage ; sur un chantier à moins de 6 cases, il pose les blocs sans marcher, les matériaux volent depuis la palette ; stockage à plus de 14 cases : il marche ; il ne creuse ni n'abat ; une partie sauvegardée avec un mage se recharge ; le kit d'artificier reste un kit d'artificier ; un arbalétrier ou un artificier qui porte une pièce du mage garde son métier ; avec `HorsPortee = 1` et aucun stockage à portée, le mage ne prend pas le chantier (pas d'aller-retour) et une ligne « chantier refusé au choix du travail » le dit ; un ordre de déplacement ou un plan annulé pendant un vol éteint les objets volants sur place (ligne « sort interrompu ») ; après un retour au menu et le chargement d'une autre partie, le kit reste fabricable et aucune charge ne flotte dans le vide.
  - **Retour de KiwiSavage : « j'ai demandé la fabrication du mage batisseur ca en a lancé x3 »**. Cause : le jeu met tout kit en file pièce par pièce. `CraftingStation.lua_AddToQueue` appelle `LuaCrafting.ToRecipeInfo(recette)` puis `CallCmdcraftingQueueRecipe(atelier, id, 1)` pour chaque `RecipeInfo` ; le kit d'artificier fait de même (3 entrées). Mais la table inverse du jeu (`_recipeInfoToLuaRecipe`, faite par `MapRecipes`) renvoie ses pièces vers leur propre recette Lua (bâton 12, sacoche 13, chapeau 14), et `lua_GetQueue` affiche chaque entrée par `ToLuaRecipe` : le joueur voit trois pièces différentes. Les nôtres n'ont que le numéro 101 : la file montrait trois fois « Kit de mage ». Rien n'était payé trois fois (chaque pièce porte sa part du coût : 2 cristaux, 1 planche, 1 tissu au total). Correctif : postfixe sur la fonction Lua `GetQueue` (lambda `<lua_GetQueue>` de `CraftingStation`) qui regroupe les pièces consécutives d'un même kit (une de chaque au plus, dans n'importe quel ordre : la boucle de l'atelier les fait tourner) en une ligne ; rien n'est alloué si la file n'a pas de kit à regrouper. Préfixe sur `RemoveFromQueue` : l'indice affiché est ramené à l'entrée réelle et retirer la ligne d'un kit envoie une commande `CmdcraftingRemoveAt` par pièce (les autres lignes après un kit sont aussi recalées). Journal, au plus une ligne toutes les 10 s (les lignes tues sont comptées) : « [Mage] kit : commande d'un kit de mage → 3 pièces mises en file (baguette, cape, chapeau), coût total … payé une fois ; affichée comme 1 commande. », « [Mage] kit : commande retirée de la file (ligne n → 3 pièces …) », « Patch OK : mage bâtisseur (file de l'atelier : …) » (trois patchs). Limite : le panneau d'ingrédients de la commande en cours montre le coût du kit entier, même s'il ne reste qu'une pièce.
  - **Retour de KiwiSavage : « l'icone n'est vraiment pas dans la DA du jeu »**. Le portrait était dessiné à la main (chapeau et baguette sur fond vide). Il est maintenant fait à l'exécution à partir du portrait d'artificier du jeu (`IconKeys._Artificer`, lu par `Icones.ReadIcon`, même source que le portrait de métier de `Builder`) : le chapeau rouge est repeint en bleu cristal, prolongé vers le haut en chapeau pointu (dégradé, contour noir du jeu de 1 px plus 1 px adouci), l'emblème doré du chapeau devient un éclat de cristal ; le bricktron jaune et son bâton à cristal sont gardés. L'image est plus haute que l'original (place pour la pointe). Repli sur l'ancien dessin si le portrait est illisible ou si le chapeau rouge n'est pas trouvé (« [Icônes] mage bâtisseur : … repli sur le dessin. »). La recette du kit à l'atelier (`Meta_Recipe`, `CsrIcon("mage")`) montre la même icône. Les pièces gardent dans le râtelier les icônes des pièces d'artificier.
  - À observer (retouches) : commander un kit à l'atelier de magie ajoute **une** ligne « Kit de mage » dans la file (et la ligne « [Mage] kit : commande … ») ; deux commandes font deux lignes ; retirer la ligne retire le kit entier, sans rendre plus que payé ; en boucle, la file reste à une ligne par kit ; les cristaux, la planche et le tissu ne sont débités qu'une fois par kit ; le portrait du mage (sélection, panneau d'équipe) et l'icône de la recette montrent un bricktron du jeu en chapeau pointu bleu (ligne « [Icônes] mage bâtisseur : portrait d'artificier du jeu repeint … »).
- **Délai de passage** (décision utilisateur, fiche `portail-magique.md`). Avant, le Bricktron était téléporté dès la décision, sans temps pour l'aspiration des lucioles. Chez l'hôte, `Portail.TryTeleport` (passage automatique) et la traversée commandée (`PortailOrdre`, via le nouveau `Portail.Passer`) ouvrent maintenant une **attente** : le Bricktron reste immobile devant le voile, tourné vers lui, pendant `[Portails] PortailDelaiPassage` secondes (0,6 par défaut, 0 à 2 ; avant 0.2.0 : 0 ; 0 = désactivé), l'aspiration est jouée au début (durée = délai), puis il est téléporté et le jaillissement est joué à l'arrivée. La position est réécrite à chaque image par `Source.Poursuivre` (LateUpdate de `LiensChemin` du plugin IA, après la locomotion du jeu et les dégagements de l'IA ; même principe que l'échelle) ; `Source.Occupe` garde la boucle active. Une attente par Bricktron (deux Bricktrons au même portail attendent chacun). **Annulations** (pas de téléportation, ligne « [Portail] délai : passage de X annulé (raison) ») : Bricktron tué (préfixe sur `Locomotion4.Die`, « Patch OK : Locomotion4.Die … »), disparu ou retiré (partie rechargée : purge dans `Portail.Tick`), portail de départ ou d'arrivée détruit ou désactivé, lien disparu, ordre annulé ou changé (chemin refait qui ne passe plus à 2 cases de l'entrée d'arrivée dans la fenêtre lue autour du nœud visé), nouvel ordre du joueur pendant une traversée commandée. À l'annulation, la recharge de 3 s devient une recharge de 0,5 s : nouvel essai possible si le nouveau chemin passe encore par le portail, mais pas à chaque image. Relecture : sans elle, une attente pouvait être annulée puis relancée à chaque image (aspirations répétées, Bricktron figé tant que sa destination changeait, effet rejoué juste après la mort). `TryTeleport` ignore aussi un Bricktron inactif (mort ou retiré). Pour un lien suivi par le jeu, l'attente commence à 1 case de l'entrée et non plus à 3 (le chemin y mène). Le Bricktron tenu est signalé à l'IA par `SourceLiens.Pilote` (IA 0.41.2, dépendance minimale relevée à 0.41.2) : le dégagement des Bricktrons coincés le laisse tranquille. Relecture : un vrai ordre du joueur donné dans les 3 s suivant un ordre interne du plugin était absorbé par le compteur `attendus` sans annuler l'attente ; `SendOrderPrefix` annule maintenant l'attente avant ce test. Sauvegarde pendant l'attente : le Bricktron est enregistré devant le voile, sans téléportation au chargement. Seul l'hôte décide. **Validé en jeu par l'utilisateur le 19/12.**
- **Effets de passage vus par tous** (avant : hôte seulement, faute de message réseau). Chaque invité suit lui-même les Bricktrons proches d'un portail (`Portail.DetecterClient`, dans `Source.Poursuivre`, seulement chez un invité pur et avec au moins deux portails) : vu près du portail A puis près d'un autre portail B, à 3 blocs au moins, à plus de 10 blocs/s, en 1,5 s au plus et avec un écart de hauteur inférieur à la moitié de la distance (un Bricktron qui tombe d'un portail en hauteur n'est pas un passage) → lucioles et son aux deux portails, avec les mêmes limites que chez l'hôte (1 son / 0,5 s et 1 nuée / 0,3 s par portail, 16 nuées). L'hôte ne détecte rien : il joue ses effets au moment de sa décision, jamais deux fois. Limite : chez l'invité, l'aspiration est jouée au moment du saut (il ne voit pas l'attente commencer). Journal : « [Portail] invité : passage vu (n) … ». **Validé en jeu par l'utilisateur le 19/12.**
- **Cristaux purifiés terminés sur l'autel** (décision utilisateur, fiche `fournaise-magique-autel.md`). Seule la SyncVar `FurnaceRecipeDisplay.ingots` est répliquée. Postfixe sur `Furnace.RefreshIngots` (« Patch OK : fournaise magique, Furnace.RefreshIngots … »), pour l'autel seulement : si le contenu compte n cristaux purifiés (adjectif `PurifiedBlueCrystal`, méthode `Value` trouvée une fois par réflexion et journalisée), l'affichage reçoit (−n, n, commandes) : l'affichage d'origine n'y montre aucun lingot, et l'animation de l'autel (`FournaiseAutelAnim`) pose les cristaux terminés dans les emplacements libres de la cuvette (matière purifiée, échelle 1,3), chez tous les joueurs ; chez un invité, l'éclat du cristal central et l'éclair suivent la hausse de ce nombre (sauf au premier relevé : pas d'éclat parasite en rejoignant ou en chargeant une partie où l'autel contient déjà des cristaux terminés). La fournaise normale ne change pas. **Validé en jeu par l'utilisateur le 19/12.**
- **Correctif (partie de test du 13/12, export de 21:32)** : le patch `RefreshIngots` échouait au démarrage (« champs furnaceIngots / recepteur introuvables ») : `recepteur` est déclaré dans `CraftingStation`, la classe de base de `Furnace`, et n'était pas trouvé par `AccessTools.Field`. Il est maintenant cherché comme champ puis comme propriété en remontant la hiérarchie (ligne « [Fournaise magique] recepteur trouvé : champ|propriété de … »), avec repli sur le composant `Recepteur` de la fournaise.
- **Lucioles sans traînée** : le modèle `Environment.Firefly` gardait un `TrailRenderer` ; il est retiré au nettoyage (désactivé s'il reste), et les traînées des systèmes de particules (`ParticleSystem.trails`) sont coupées. Journal du modèle : « … TrailRenderer (désactivé), n traînée(s) de particules coupée(s) ».
- **Avertissement HarmonyX « Could not find type named Brix.Input.ContextualOrders.UNetContextualCmd »** : le type est dans `Brix.Game.Network` ; `PortailOrdre` le cherche maintenant dans l'assemblage de `ContextualActor` (`ChercherType`, sans `AccessTools.TypeByName`).
- **`Capacites`** : plus de `FindObjectsOfType<Recepteur>` toutes les 5 s. Registre alimenté par un postfixe sur `Recepteur.Start` (« Patch OK : Recepteur.Start … ») ; un balayage complet ne reste qu'une fois par minute en filet (ou toutes les 5 s si le patch échoue).
- À observer : un Bricktron qui passe un portail s'arrête environ 0,6 s devant le voile pendant l'aspiration, puis apparaît de l'autre côté (lignes « [Portail] délai (n/10) … ») ; ordre annulé, Bricktron tué ou portail démoli pendant l'attente : pas de téléportation, ligne « annulé (…) » ; deux Bricktrons ensemble passent tous les deux ; en multijoueur, l'invité voit lucioles et son à chaque passage (« invité : passage vu »), l'hôte une seule fois ; cristaux purifiés terminés visibles sur l'autel chez l'hôte et l'invité, absents de la fournaise normale ; lucioles sans traînée ; plus d'avertissement HarmonyX sur `UNetContextualCmd` ; `PortailDelaiPassage = 0` redonne le passage instantané.
- **Corrections de relecture (file de l'atelier, autel, icône)** : le retrait d'une ligne de la file ne traduit plus l'indice affiché que si `FileLuaPostfix` a réellement regroupé l'affichage de cette file (station, longueur et suite des recettes retenues au dernier affichage) ; sinon la fonction Lua d'origine agit seule. Les pièces d'un kit sont retirées par indices décroissants (chaque `CmdcraftingRemoveAt` vise une entrée encore en place), et un préfixe hôte sur `CraftingLabor.RemoveRecipeAt` ignore un indice hors bornes (ligne « [Mage] file de l'atelier : retrait de l'entrée n ignoré ») au lieu d'une `ArgumentOutOfRangeException`. Station libérée (`IsNullOrReleased`, même test que la fonction Lua d'origine) : rien n'est touché. L'autel lit `recepteur`, propriété publique de `GameComponent`, sans réflexion (repli sur le composant `Recepteur`). Icône du mage : l'emblème doré n'est recoloré qu'au-dessus du bord du chapeau, entre les pixels rouges de sa rangée, pour ne plus toucher le visage. À observer : « Patch OK : mage bâtisseur (file de l'atelier : retrait hors bornes ignoré) » ; retirer un kit de la file enlève ses trois pièces et rien d'autre, même juste après en avoir ajouté un ; visage jaune intact sur le portrait du mage.
- **Retour en jeu du 13/12 : « le mage n'est jamais fabriqué, la fabrication de l'autel n'affiche [pas] le plan avant de le poser », puis « la commande reste dans la file sans avancer, j'ai juste vu le bâton rester dans l'atelier ».** Le journal de cette partie (ancienne DLL, sans regroupement de file) s'arrêtait à « recette n° 101 publiée » : aucune ligne sur la suite.
  - **Mage, ce qui est établi** : la baguette (première pièce, 1 cristal purifié + 1 planche) est fabriquée ; elle reste dans l'atelier, puis la cape (1 tissu) et le chapeau (1 cristal purifié) ne sont jamais faits. Le rangement d'un produit et la recette suivante sont indépendants dans le jeu (`CraftingStation.DecideWhatToDo` : ranger, sinon livrer, sinon travailler ; `CraftingLabor.ProcessQueue` prend la recette suivante dès que la précédente est finie) : un bâton resté dans l'atelier ne bloque donc pas la file à lui seul. Pistes encore ouvertes, que les nouvelles lignes trancheront : ingrédient de la pièce suivante introuvable (tissu en stock ?), aucun rangement qui accepte la baguette (les râteliers prennent l'exclusivité de la première classe rangée), rangement automatique coupé à l'atelier.
  - Précaution : l'autel (`fy_Altar`) n'a dans le jeu aucune recette au cristal purifié ; `Capacites` lui ajoute maintenant 10 cristaux purifiés de capacité (« [Capacités] autel « X » : accepte maintenant le cristal purifié (10) pour le kit de mage. »). La baguette ayant été faite, ce n'était pas la cause du blocage.
  - **Journal de la chaîne du kit** : « [Mage] kit : commande… » (déjà là) ; « … démarré(e) à « X » (recette n° 1101x, à livrer […]) » à chaque recette du kit prise par l'atelier ; « … fabriqué(e) à « X » » (postfixe de `CraftingStation.Finish`) ; « … posée dans « X », rangement auto oui/non (rangement possible : « Y » / AUCUN rangement n'accepte la pièce) » ; « … retirée de « X » après N s » ; toutes les 20 s, si l'état change : « autel « X » : N pièce(s) du kit en file, en cours, opérateur, à livrer […], contenu […], accepte […], rangement auto, pièce dans l'autel depuis N s » ; « kit de mage complet sur le râtelier « Y » » (postfixe de `ToolRack.GetKit`) ; « … s'équipe de la baguette : mage bâtisseur » (déjà là). Suivi toutes les 2 s, seulement tant qu'une commande de kit est en cours.
  - **Identifiants fixes** : pièces 11010 (baguette), 11011 (cape), 11012 (chapeau), fournaise 11000. Les recettes sont reliées à la recette Lua 101 par leur objet (`RecipeInfo`), pas par leur numéro : le changement de numéro ne casse pas la chaîne (le journal donne les numéros à chaque étape).
  - **Plan de l'autel sans fantôme** : le jeu n'applique la matière fantôme du placement qu'aux rendus inscrits dans `StateRenderer._renderers` (liste sérialisée, remplie dans l'éditeur ; `UpdateRenderersMaterial`). Les rendus d'origine étaient vidés et nos pièces de l'autel, absentes de la liste, gardaient la première matière du modèle, « BlueprintPrePass » (passe de profondeur, invisible seule). `ApparenceMagique.AjouterAuPlan` inscrit maintenant les rendus `CsrAutel…` (et `CsrArche…` du portail, même construction) dans cette liste ; Instantiate la recopie dans chaque plan posé. Ligne : « autel construit sur « … » (plan, …, N rendu(s) ajouté(s) au fantôme du plan) ».
  - À observer : la silhouette bleutée de l'autel suit le curseur pendant le placement, rouge si l'endroit est interdit ; idem pour le portail en arche. Pour le mage, envoyer le journal complet avec les lignes « [Mage] kit » si la file bloque encore.
- **Textes selon la langue du jeu** (`Commun/Langue`, voir Perf 0.9.2) : messages du portail (bandeau, 11 textes) en français ou en anglais ; « Garder le cristal bleu », nom et description de la fournaise magique, noms « Portail » / « Fournaise magique » du menu de construction, infobulles du portail et de la fournaise (titre, texte, « Coût », coût de secours, recette) passés par `language.csv` (bloc 7 des deux fichiers, clés `##gamemenu_csr_keepbluecrystal`, `##gamemenu_constructionwheel_csr_portail` / `_fournaisemagique`, `##operable_csr_magicfurnace[_info]`, `##tooltip_csr_…`). Nouveaux blocs `GameMenu.lua` 5, `Meta_Operable.lua` 3, `Meta_Structure.lua` 5 et 6, qui traduisent aussi les copies déjà patchées ; `@DEJA` ajoutés aux blocs qui n'en avaient pas. `Panel_CsrCout.lua` traduit un `fallback` commençant par `##`. À observer : en anglais, « Keep Blue Crystal » sur la carrière et le tunnel, « Portal » / « Magic Furnace » dans le menu de construction et leurs infobulles en anglais ; en français, textes inchangés (accents compris).

- **« [Mage] kit : commande d'atelier non lue (System.MonoType : Brix.Lua.LuaCrafting+LuaRecipe) »** (partie du 16/12). La recette arrive dans `lua_AddToQueue` comme `UserDataStruct<LuaRecipe>` (énumération) : `DynValue.ToObject<object>()` rend le `Type` du descripteur, pas la valeur, et la commande du kit n'était jamais reconnue (pas de suivi de l'autel). `MageBatisseur.LireValeur` lit maintenant la valeur par `IUserData.Get<T>()` avec `T = UnderlyingType` (méthode générique fermée une fois par type). À observer : `[Mage] kit : commande d'un kit de mage → 3 pièces mises en file …` au moment de la commande.
- **Diagnostic `[Portail]` trop bavard** : les lignes « clic d'ordre », « ordre de la roue » et « ordre du joueur » sortaient pour des ordres sans portail (archers, roue de la brouette « AddMoveToGoal hôte »). Elles ne sortent plus que pour un clic ou un ordre visant un portail, ou pour un Bricktron en voyage.
- **Kit du mage bâtisseur jamais détecté, suite** (rapport du 18/12 17:40, ligne « commande d'atelier non lue (System.MonoType : Brix.Lua.LuaCrafting+LuaRecipe) » encore là). Cause trouvée dans l'IL du jeu : `CraftingStation.lua_AddToQueue` lit sa recette par `CallbackArgumentExtensions.AsEnum<LuaRecipe>(0)`, c'est-à-dire `AsUserData<LuaEnumProxy<LuaRecipe>>(0).value` : l'argument est un `UserDataStruct<LuaEnumProxy<LuaRecipe>>` (structure qui enveloppe l'énumération), pas l'énumération elle-même. La correction précédente ne lisait que les userdata dont le type sous-jacent est une énumération ou un nombre ; ici `ToObject<object>()` rend toujours le `Type` du descripteur. `MageBatisseur.AjoutPrefix` parcourt maintenant les quatre premiers arguments : un nombre est pris tel quel ; un userdata qui a une valeur est lu par `IUserData.Get<T>()` (énumération, nombre, ou `LuaEnumProxy<T>` dont on lit le champ `value`, réflexion mise en cache) ; un résultat nul ou de type `Type` est ignoré. Diagnostic unique « [Mage] kit : diagnostic de la commande d'atelier : n argument(s)… ; n° i : type (classe, valeur oui/non, type sous-jacent, descripteur, ToObject) », écrit une fois quand la commande n'est pas lue ou à la première commande d'un kit. Relecture du 18/12 : la boucle couvre bien les quatre arguments (elle s'arrêtait à trois), et `IUserData.Get<T>()` est trouvée en parcourant `GetMethods()` (nom `Get`, générique, sans paramètre) au lieu d'une recherche par nom qui pouvait tomber sur une surcharge.
  - À observer : en commandant un kit de mage à l'atelier de magie, une ligne « [Mage] kit : diagnostic de la commande d'atelier : … » puis « commande d'un kit de mage » ; plus de « commande d'atelier non lue ». Si elle revient, envoyer le journal : la ligne de diagnostic dit ce que contient l'argument.
  - **Retour de l'utilisateur (18/12) : « il devrait poser à distance beaucoup plus souvent, porter 3 ressources par magie, et la ressource au-dessus de sa tête devrait faire plus magique »**. Causes de la pose normale lues dans `MageBatisseur.Travail` : (a) portée de pose de 6 cases, trop courte : la plupart des chantiers passaient par la marche ; (b) déjà chargé mais hors de portée, le mage marchait jusqu'au pied du bloc (`StoreNode.GoStoreIn`) et posait à la main ; (c) source refusée (au sol, réservée, trop loin…) : tout le travail était rendu au jeu, pose à la main comprise. Changements : `PorteeDePose` (ex-`PorteePose`) passe à **11** cases (0 à 16) ; chargé hors de portée, le mage **marche seulement jusqu'à portée** (`GoStoreIn` arrêté par `FailWhen(…).Condition(APortee)` dès que la distance ≤ portée − 0,5, signal privé `ObjectHasBeenMovedFromRecepteur` rattrapé par `Node.Catcher`), puis pose à distance ; après un **ramassage à pied** (source refusée), le travail est relancé et la pose se fait à distance si le bloc est à portée. `PorteeSources` (ex-`Portee`) reste à 20 cases. Les clés sont renommées pour que les nouvelles valeurs par défaut s'appliquent aux fichiers de réglages déjà créés (0.2.0 n'est pas publiée).
  - **Charges portées par magie** : nouveau réglage `ChargesPorteesParMagie` (3 par défaut, 1 à 3, 1 = jeu d'origine, hôte seulement). Le mage prend jusqu'à 3 objets d'un coup (`PickUpNode.TakeSome`, borné par la place libre de son inventaire) ; ce que le bloc demande vole jusqu'au bloc, le reste vole jusqu'à sa main et sert aux blocs suivants (cas « déjà chargé » de `Travail`). Pas de perte ni de duplication : seuls `TakeSome` et `StoreIn` déplacent des objets (transferts du jeu), les vols ne sont que des visuels ; ce qui reste porté est dans l'inventaire et sauvegardé par le jeu. Si le jeu limite la charge d'une ressource (pierre taillée, rondin probablement à 1), une ligne unique par ressource « [Mage] « … » : le jeu limite la charge à n … » le dit ; la capacité n'est pas modifiée.
  - **Charges en orbite** (réglage `OrbiteDesCharges`, activé par défaut) : jusqu'à 3 objets portés tournent autour du torse du mage (rayon 0,6, hauteur 1,1, ondulation), chacun dans un halo bleu qui pulse, avec une luciole et une faible lumière bleue (si `Lumiere`). L'objet tenu du jeu est caché (`Portage.MainsVides`) ; désactivé, l'objet tenu du jeu revient. Mise à jour du contenu toutes les 0,25 s, positions à chaque image sans allocation (objets réutilisés, maillage de sphère mis en cache). Vue sur toutes les machines qui ont le plugin (l'inventaire est répliqué) ; un invité sans le plugin voit l'objet tenu du jeu.
  - **Vol depuis la main** : la pose à distance part de la main du mage (et non plus de la tête), en arc, avec un halo bleu et une traînée de lucioles, et un éclat bleu plus fort à l'impact sur le bloc (hôte seulement, comme les autres effets de vol).
  - **Journal** : toutes les 60 s sur l'hôte, si un mage a travaillé, « [Mage] dernière minute : X pose(s) à distance, Y pose(s) au pied du bloc, Z approche(s) jusqu'à portée, W ramassage(s) à pied ; refus principal : « … » (k fois). » Le bilan de 5 min compte aussi les approches et les poses au pied du bloc. Section F1 : 16 réglages (avec `SouplesseCape`).
  - À observer : un mage pose à distance jusqu'à 11 cases ; plus loin, il marche quelques pas puis s'arrête et lance ; après un ramassage à pied, il pose aussi à distance ; il emporte 3 objets, en pose un et garde les autres en orbite pour les blocs suivants ; orbite, halos, lucioles et lueur bleue autour du torse, l'objet n'est plus tenu au-dessus de la tête ; le vol part de la main et finit par un éclat bleu ; avec `OrbiteDesCharges = false`, l'objet tenu du jeu revient ; la ligne « dernière minute » donne surtout des poses à distance ; aucun objet perdu ni dupliqué (interrompre le mage, sauvegarder et recharger avec des charges en orbite) ; pas de baisse d'images avec plusieurs mages.
  - **Relecture finale (points mineurs)** : (1) cape : si le porteur est détruit et que la pièce survit, le repère rattaché à l'os Spine disparaît avec lui ; `Restaurer` et `Poser` le voient (pose à renoter) et la cape est refaite sur la pièce à la ré-équipe (ligne unique « repère de la cape perdu avec l'os d'un ancien porteur, refait »), au lieu d'une cape invisible ; `Restaurer` détache toujours le repère de l'os quand le jeu le permet. (2) Porteur désactivé puis réactivé : `OnDisable` oubliait le porteur et rien ne reposait les pièces ; à la réactivation, une pièce encore équipée (emplacements du `Toolbag`) est reposée à la première image. (3) Descriptions F1 de `Lucioles` et `Lumiere` : ce qui est chez l'hôte seulement (vols, lueur du sort) et ce qui s'affiche sur chaque machine qui a le plugin (orbite). (4) `Lucioles` mis à 0 : les lucioles de l'orbite déjà affichées s'éteignent dans le quart de seconde. (5) `ProduitAEmporterPostfix` : plus de `ToList()` à chaque appel, parcours direct du stockage de l'autel. (6) Anciennes clés `Portee` et `PorteePose` retirées une fois du fichier de réglages (orphelines, valeur non reprise pour que les nouveaux défauts s'appliquent ; ligne « [Mage] anciennes clés retirées … »). (7) `CristauxSurvol` : tant que les fiches ne sont pas chargées, nouvel essai au plus toutes les 5 s ou au chargement d'un niveau, au lieu de chaque survol. À observer : la ligne « anciennes clés retirées » au premier lancement, puis plus jamais ; un mage tué ou retiré pendant qu'il porte la cape, puis la cape ré-équipée par un autre : cape visible.
  - **Retour de l'utilisateur (18/12, capture de 19:11) : « la cape mérite un coup avec un peu de souplesse (mouvements calculés de la cape en fonction du bricktron) et qu'on ne voit pas le dos à travers »**. Cause du « V » jaune vu de dos : la cape était une plaque plate et rigide, plus étroite que le dos, posée à 0,27 derrière l'os Spine ; le dos rond du Bricktron (surtout le bas) la traversait. Nouveau `CapeSouple.cs` (`CsrCapeSouple` sur `CsrPan`) : grille de 6 × 8 points, double face (triangles doublés, sommets séparés, normales opposées ; pas de shader sans culling cherché), même matière bleu nuit, bombée autour d'un profil simplifié du dos (ellipse : profondeur 0,20 au cou → 0,40 en bas + 0,04 de marge, 1,25 fois plus large que profonde), largeur 0,52 → 0,92 ; la barre claire du col devient une petite agrafe. La rangée du haut suit le repère rattaché à l'os Spine (animations, rotations) ; les autres rangées suivent une simulation de Verlet (inertie amortie par l'air : la cape traîne quand il marche, court ou tourne ; gravité ; longueur des segments et largeur conservées ; rappel vers la forme de repos), puis sont repoussées hors du profil du dos et jamais devant l'axe. Coût : `LateUpdate`, seulement si la cape est portée, visible (`renderer.isVisible`) et à moins de 60 m de la caméra, sinon forme de repos ; aucun tableau alloué par image, maillage propre créé une fois par cape, normales recalculées une image sur deux, bornes fixes. Nouveau réglage F1 `SouplesseCape` (0 = rigide, 1, défaut 0,6), visuel local à chaque machine qui a le plugin. Pas de vent de Météo (aucune dépendance entre plugins). Journal : ligne unique « [Mage] cape souple : grille de 6 × 8 = 48 points, 96 sommets (double face…) » ; le relevé de pose de la cape finit par « souple ». À observer : de dos, aucun jaune à travers la cape, sous aucun angle ; la cape flotte derrière lui en marche, balance quand il tourne, retombe droite à l'arrêt, ne rentre pas dans le corps ; `SouplesseCape = 0` : cape rigide ; pas de baisse d'images avec plusieurs mages. Les valeurs du profil du dos sont des estimations à ajuster selon la capture suivante.
  - **Retour de l'utilisateur (18/12, capture de 19:20) : « la cape passe à travers »** : le haut de la cape était caché dans le corps, seule une jupe sombre dépassait des hanches aux cuisses. Cause : le profil du dos (ellipse 0,20 → 0,40) était une estimation bien plus mince que le vrai corps, et la rangée du haut partait sous les épaules. Le profil est maintenant **mesuré** à la pose : `BakeMesh` du `SkinnedMeshRenderer` du corps (ceux qui utilisent l'os Spine, pièces du mage exclues), sommets ramenés dans le repère de la cape, puis pour chacune des 10 rangées le rayon maximal du demi-corps arrière sur 13 secteurs (−90° à +90°). La collision suit ce profil + 0,05 de marge + une marge d'animation de 0,03 (haut) à 0,10 (bas) ; la forme de repos ne rentre jamais vers le corps en descendant et s'évase de 0,03. Les sommets des bras (os principal : bras, avant-bras, main, doigts, clavicule, épaule) sont ignorés, car la pose d'équipement peut être la pose de liaison bras écartés. Relevé gardé pour la session par type de corps (nom du maillage, nombre de sommets, échelle arrondie du porteur) seulement s'il est fait au calage, porteur immobile ; celui de l'équipement est provisoire et remplacé. Repli si la mesure échoue (moins de 50 sommets, échelle incohérente, corps hors des bornes attendues, demi-largeur maximale supérieure à 1,5 fois la profondeur maximale) : ellipse 0,45 au cou → 0,55 au milieu du dos, avec un avertissement. La cape part maintenant du cou (os Neck + 0,02, sur l'axe de l'os Spine), grille de 7 × 10 points, et descend jusqu'au bas des cuisses (entre le bassin et les pieds) ; l'agrafe suit la profondeur mesurée au centre. Journal : « [Mage] cape : profil mesuré sur « … » : … » (une fois par type de corps, avec la profondeur et la demi-largeur de chaque rangée) (« porteur immobile, gardé pour ce type de corps »), précédé d'une ligne « profil provisoire … (pose d'équipement, remplacé au calage) », ou « [Mage] cape : corps non mesuré (raison), profil de repli … » ; chaque relevé indique combien de sommets des bras sont ignorés ; le relevé de pose finit par « souple, profil provisoire », « souple, profil mesuré » ou « souple, profil de repli ». À observer : la cape visible du cou au bas des cuisses, aucun morceau dans le corps, de dos comme de profil, en marche et en course. **Cape validée en jeu par l'utilisateur le 19/12** (souplesse et tenue sur le corps).
  - **Retour de l'utilisateur (18/12, 19:20) : « il ne peut se déséquiper le mage bâtisseur, je lui donne l'ordre sur un râtelier sans effet »** (aucune ligne au journal). Cause : `ToolRack.GetContextualActionFor` ne propose « ranger l'équipement » (`GoStoreInRack`) qu'à un Bricktron dont le métier n'est pas ouvrier ; or le porteur du kit est rapporté comme ouvrier (`OccupationPostfix`, pour qu'il construise) : le clic droit devenait « prendre dans le râtelier » (`GoPickUpFrom`) et ne faisait rien. Correction : postfix de `GetContextualActionFor` qui donne `GoStoreInRack` au porteur du kit quand le râtelier a la place pour tout son équipement, comme l'artificier d'origine (une charge portée rangeable dans le râtelier reste prioritaire, comme dans le jeu). Le bouton « Déséquiper » de la roue envoyait déjà ce même ordre. Journal : « [Mage] déséquiper : X a reçu l'ordre de ranger son kit sur « … » », « « … » rendue au râtelier « … » » pour chaque pièce, « X a rangé son kit ; métier : Builder (ouvrier) », et la raison d'un refus (« le râtelier n'a pas de place pour toutes les pièces portées (…) », « râtelier plein ou réservé à un autre kit », « pas de place pour « … » »), une ligne par couple Bricktron/râtelier et par raison (rien si le jeu propose de s'équiper du kit du râtelier ; aucune chaîne construite au survol quand il n'y a rien à écrire). Postfix en priorité basse, après celui de Logistique (`OutilsAmeliores.ActionRatelierPostfix`). À observer : clic droit puis roue sur un râtelier vide : le mage y va, les trois pièces s'y retrouvent, il redevient ouvrier sans baguette, cape ni chapeau, et ses outils du jeu réapparaissent.
  - **Retour de l'utilisateur (18/12, 20:05) : « le mage bâtisseur ne veut pas se déséquiper, aucune action n'est faite après l'ordre donné »**. Journal : « Pep ne peut pas ranger son kit sur « Toolrack (3) » : le râtelier n'a pas de place pour toutes les pièces portées ». Cause probable : `Recepteur.HasRoomForAllOf(Toolbag)` (appelé par `ToolRack.HasRoomForEquipmentOf`) exige que tout le sac tienne sur le râtelier. Or le porteur du kit, compté comme ouvrier, garde aussi son outil d'ouvrier (hache, « outil du jeu caché sur un mage : « Axe (0) » »), qu'aucun râtelier n'accepte. Correction : préfixe `Recepteur.HasRoomForAllOf`. Pour le sac d'un porteur et le récepteur d'un râtelier, seules les pièces du kit (`CsrMarqueMage`) doivent tenir ; l'outil d'ouvrier reste dans le sac (`ToolRack.StoreFromToolBag` passe un outil refusé sans erreur). Le refus détaille maintenant chaque pièce du sac (« CsrCape (0) : accepté, Axe (0) (hors kit) : refusé… »), le contenu et la place du râtelier. À observer : « Patch OK : mage bâtisseur (déséquiper : seules les pièces du kit comptent pour le râtelier) » ; clic droit sur un râtelier vide : « a reçu l'ordre de ranger son kit », trois lignes « rendue au râtelier », puis « a rangé son kit ; métier : Builder (ouvrier) », et le Bricktron garde sa hache. Si le refus revient, la ligne dit quelle pièce le râtelier refuse.
  - **Retour de l'utilisateur (18/12, 20:40) : « le mage s'est bien déséquipé, par contre, visuellement c'est l'équipement d'un mage de base qui s'affiche sur le râtelier »**. Déséquipement validé en jeu. Cause de l'affichage : le râtelier ne montre pas les objets rangés (`Recepteur.OnObjectTracked` les désactive) ; son `RecepteurTracksDisplay` allume, piste par piste (`DisplayTrack`, adjectifs du contenu), ses propres modèles du bâton, de la sacoche et du chapeau d'artificier, et nos clones ont ces adjectifs. Correction (`PresentoirMage.cs`, postfix de `RecepteurTracksDisplay.Update`, purement visuel et local) : sur chaque piste allumée par des pièces du kit, les derniers modèles allumés ont leurs rendus éteints et reçoivent une copie du visuel de la pièce (baguette, cape, chapeau pointu), posée par rapport au rendu du même nom comme sur le gabarit de la pièce (repli : centre du plus grand rendu). Pièce retirée : copie détruite, rendus rallumés. Relecture : nombre de modèles remplacés calculé comme le jeu (somme des valeurs des adjectifs de la piste par pièce) ; pièces du kit en jeu relevées une fois par image, gabarits de la fabrique exclus, recherche directe dans le contenu du râtelier ; seuls les râteliers qui portent une copie sont revus quand aucun kit n'est rangé ; en cas d'incident, toutes les copies sont retirées et les modèles du jeu rallumés. **Validé en jeu (18/12) : « le kit s'affiche bien sur le râtelier, je valide ».** À observer : « Patch OK : mage bâtisseur (râtelier : le kit de mage rangé est présenté tel quel) » ; une fois le kit rangé, le râtelier montre la baguette, la cape bleue et le chapeau pointu, et le journal note une ligne par pièce et par râtelier (« baguette du mage présentée à la place de … ; posée comme sur le modèle, par rapport à « Staff » »). Si une pièce flotte ou est mal tournée, cette ligne dit quelle ancre a servi.

## IA 0.41.2 — étiquettes de projet sans erreur, dégagements espacés, relevés complets

- **Point d'extension `Rateliers.HorsKit` / `EstHorsKit(GameObject)`** : liste de `Func<GameObject,bool>` où un plugin de contenu déclare les objets de râtelier qui ne font pas partie du kit ordinaire, pour que les autres plugins les ignorent dans leur propre calcul de kit (un délégué en erreur est ignoré). Magique 0.2.0 y inscrit les pièces du mage, Logistique 0.1.3 le lit (relecture du râtelier mélangé).
- **Point d'extension `Rateliers.ObjetsFixes`** : liste de `Func<GameObject,bool>` où un plugin de contenu déclare les objets de râtelier que le regroupement (`Rateliers.Plan`) ne doit pas déplacer ; un râtelier qui en contient un n'est ni donneur ni cible. Magique 0.2.0 y inscrit les pièces du mage bâtisseur (râtelier mélangé, retour du 18/12).
- **`Project.CsrSummary` : `ScriptRuntimeException ConvertObjectFailed`** (journal du 13/12, pile dans `ProjectLabels.Summary`). `args[0].ToObject<Project>()` levait une exception (rattrapée, mais coûteuse et visible dans le journal) quand le Lua passait autre chose qu'un projet (nil, table). Seule une valeur userdata est lue maintenant, par `ToObject<object>()` puis `as Project` : aucune conversion forcée.
- **Dégagements en boucle (`Arrets`, `CheckSnapToFloor`)**. Un Bricktron dégagé pouvait l'être de nouveau dès les 20 échecs suivants (3 s). Maintenant : 10 s au moins entre deux dégagements du même Bricktron, et jamais pendant qu'un plugin de contenu le pilote (nouveau point d'extension `SourceLiens.Pilote(Locomotion4)`, `LiensChemin.Pilote` ; l'échelle de Logistique 0.1.3 le fournit). Trois dégagements en moins d'une minute : avertissement « [Arrêts] X dégagé 3 fois en moins d'une minute (dernier : … → …) : il retourne se coincer au même endroit… » (10 au plus). Le journal du 13/12 ne montrait pas de vraie boucle (1 ou 2 dégagements en 2 min autour de 549,140,614) : ce garde-fou est préventif.
- **« [Arrêts] relevé impossible »** : le message disait seulement « Exception has been thrown by the target of an invocation ». Le relevé appelle maintenant `Voxel.GetBlockInfo` directement, case par case : une case illisible est notée « ? » et le reste du relevé est gardé (« [Arrêts] relevé partiel (cases « ? ») : Type : message » avec la vraie cause) ; les autres erreurs de dégagement donnent aussi l'exception interne.
- Relecture : la table des dégagements (`Arrets._snaps`, une entrée par Bricktron) est vidée au-delà de 256 entrées (Bricktrons morts, parties rechargées).
- **Lignes `[Rythme]` répétées** (fin du journal, jeu en pause) : elles viennent du plugin Diag (« Castle Story Rework - Diagnostic »), pas de l'IA. Rien de changé ici.
- **Point d'extension `Ouvriers.Exclus`** (nouveau fichier `Ouvriers.cs`) : liste de `Func<Labor,bool>` où un plugin de contenu déclare les Bricktrons à tenir à l'écart des tâches d'ouvrier automatiques (critère 10 du mage bâtisseur : brouette, ateliers, répartition) ; `Ouvriers.EstExclu(labor)` les interroge, une erreur d'un délégué est ignorée. Logistique 0.1.3 s'en sert pour le choix d'un pousseur de brouette et pour les outils améliorés ; Magique ne s'y est pas encore inscrit (à faire avec le mage).
- À observer : plus de `ConvertObjectFailed` ni de pile `ProjectLabels` ; étiquettes de projet toujours affichées ; « dégagé 3 fois » rare ou absent ; aucun Bricktron dégagé pendant qu'il grimpe à une échelle ; « relevé partiel » avec un vrai nom d'exception au lieu de « relevé impossible ».
- **Identifiants de recette stables** (pour les plugins de contenu, relecture des outils améliorés) : `Fabrique.IdRecetteStable(numLua, pièce)` = 10000 + numLua × 10 + pièce, et `Fabrique.RecetteStable(RecipeMaker, id, libellé)` qui enregistre la recette sous ce numéro (champ `RecipeInfo.id` en lecture seule écrit par réflexion ; le numéro consommé par `Make` est rendu à `nextId` quand personne n'en a pris d'autre). Avant, le numéro dépendait de l'ordre de création des recettes (33, 34, 35… dans le journal du 13/12) et changeait selon les plugins installés : une file sauvegardée ou un invité pouvait désigner une autre recette. Une recette déjà créée sous le même numéro est réutilisée (cache).
- **Atelier bloqué après le chargement d'une sauvegarde** (plantage signalé par l'utilisateur le 13/12, `output_log.txt` : `KeyNotFoundException` dans `CookBook.GetById` ← `CraftingState.ArrayToRecipe` ← `CraftingStation.RefeshInventory`). La file d'un atelier sauvegardée avant les identifiants stables (ou avec un plugin de contenu retiré) contenait un numéro de recette qui n'existe plus : exception à chaque rafraîchissement, l'atelier ne fabriquait plus rien. `ArrayToRecipe` est remplacé par la même boucle qui saute les numéros inconnus (« [Fabrique] file d'atelier : recette n° N inconnue (sauvegarde ancienne ou plugin retiré), ignorée. », une fois par numéro) ; toujours actif, sans réglage. À observer : plus de `KeyNotFoundException` au chargement, l'atelier reprend sa file.
- **Erreur de chargement recopiée dans le journal** (retour de l'utilisateur du 13/12 : fenêtre « Erreur » pendant le chargement de la partie, puis plantage natif de `mono.dll` au retour au menu, pendant la destruction des objets, après une `NullReferenceException` du jeu dans `WardLink.DisconnectChildrens`). Le jeu n'écrit l'exception de `Architecte.OnLoadError` dans aucun fichier lisible : un préfixe la recopie en entier, avec ses causes, dans `LogOutput.log` (« [Chargement] la partie n'a pas pu être chargée… »). Diagnostic seulement, comportement du jeu inchangé.
- **Partie qui ne se chargeait plus (« Erreur » à 87 %, « Entrée dans le monde… »)** : le diagnostic ci-dessus a donné une `NullReferenceException` dans `LuaExtenders.ToDynValue(List<RecipeInfo>, Script)`, appelée par `Crafting.GetRecipeInfo` (`Data_Recipe.lua:11`). Le jeu y lit sur chaque recette `Ingredients()`, `heat` et `Apparence.PrincipaleOf(Factory.Peek(Creates)).GetKey()` sans contrôle : une recette d'un plugin de contenu (fournaise magique 100, kit de mage 101, trousses 102/103) dont le produit est absent de sa fabrique ou sans ressource principale suffit à faire échouer tout le chargement. Préfixe `Fabrique.ToDynValuePrefix` : ces recettes sont retirées de la liste transmise au Lua (copie, la liste du jeu reste intacte), avec une ligne « [Fabrique] recette … retirée de l'affichage Lua : … » par recette, une fois. La partie se charge ; la ligne du journal désigne la recette à corriger dans son plugin. Une annulation volontaire du chargement (« UserCancel ») est maintenant notée en information, et l'exception n'est plus recopiée deux fois.
- **Kit de mage affiché en casque, bouclier et arc** (retour de l'utilisateur) : la file d'un atelier est sauvegardée par `CraftingState.ToLong` sur un seul `long`, un octet par recette (`FromLong` relit `(v >> 8i) & 255`). Les numéros fixes des recettes des plugins (10000 + n° × 10 + pièce, ex. 11010 = 0x2B02) débordaient : relus comme la recette 2 du jeu suivie de « 43 », d'où le casque, le bouclier, l'arc et les « recettes 32/35 inconnues ». `Fabrique.IdRecetteStable` donne maintenant `255 − (n° − 100) × 5 − pièce` (fournaise 255, kit de mage 250-254, trousses 245 et 240), loin des quelque 32 recettes du jeu, et `RecetteStable` refuse tout numéro hors de 1-255. Les files déjà sauvegardées avec les anciens numéros sont nettoyées au chargement (`ArrayToRecipePrefix`).
- **Trousses sans ressource principale** : les clones `CsrTrousseFer` / `CsrTrousseRenforcee` avaient une `Apparence` sans principale, ce qui retirait leurs recettes de l'affichage. Nouveau `Fabrique.AssurerApparence(clone, modèle)`, appelé par `OutilsAmeliores.Cloner` : il relance `Apparence.Initialize`, puis recopie au besoin la principale du modèle, avec une ligne dans le journal.
- **Textes selon la langue du jeu** (`Commun/Langue`, voir Perf 0.9.2) : bandeau des Bricktrons bloqués (« 2 stuck Bricktrons — F7 or click to go see » en anglais, texte refait seulement si le nombre ou la langue change) ; bouton de vitesse : `CsrSpeedLabel` renvoie le texte entier (« Vitesse x2 » / « Speed x2 », gardé tant que le multiplicateur et la langue ne changent pas). `GameMenu.lua` : bloc 1 (`@DEJA CsrSpeedLabel`) et bloc 1 bis pour les copies déjà patchées où « Vitesse » était écrit en dur. À observer : bouton « Speed x2 » et bandeau en anglais dans un jeu en anglais, inchangés en français.
- **Chemins bloqués fantômes et origines « non relevées » (`Arrets`)** (rapport du 18/12 17:51 : 1812 puis 402 « chemin bloqué » en 2 min aux deux bouts de la première échelle, endroits 562,138,643 x781, 562,136,644 x301, 562,136,643 x222 ; origines : 1030 « non relevée », 621 `CheckSnapToFloor`). Causes : (1) avec HarmonyX, le postfixe `PathBlockedPostfix` tourne même quand le préfixe de Logistique saute `PathBlockedAt` pendant une montée : chaque image d'une montée comptait un blocage ; (2) la case était prise par `Mathf.FloorToInt` (pieds à y 138,67 sur le haut de l'échelle notés 138, sur le pied 136 : les endroits « 562,138,643 » et « 562,136,644 » sont en fait les deux bouts) ; (3) la pile n'était relevée que 5 fois par seconde, d'où les origines manquantes. Maintenant : un Bricktron piloté par un plugin de contenu (`LiensChemin.Pilote`) n'est ni compté bloqué ni compté arrêté, et le rapport le dit (« N « chemin bloqué » ignoré(s) : Bricktron sur une échelle, en attente de son tour ou au départ ») ; case arrondie comme `XYZ.FromVector3` ; pile relevée au moins une fois par endroit (64 endroits au plus par rapport, en plus du budget de 5 par seconde) et reprise pour les blocages suivants au même endroit (« dont N attribué(s) »). `LiensChemin.Pilote` interroge maintenant toute source qui a des liens (avant : seulement pendant une montée), pour couvrir l'attente au pied et le départ. `Bloques` vérifié : il ne touche pas aux déplacements, rien à changer.
- À observer (échelles) : le rapport `[Arrêts]` de 2 min ne montre plus de rafale de « chemin bloqué » aux bouts d'une échelle ; une ligne « … ignoré(s) : Bricktron sur une échelle… » apparaît à la place ; beaucoup moins d'origines « (origine non relevée) » ; les endroits cités correspondent aux cases réelles (pied 562,137,644 et haut 562,139,643 dans la partie du 18/12).

- **Brouette près des endroits bloqués** (rapport du 18/12) : dans le rapport `[Arrêts]` de 2 min, chacun des 3 endroits les plus touchés porte `[brouette à D m]` quand une brouette du plugin Logistique est à 1 m ou moins. Le composant est cherché par son nom (`AccessTools.TypeByName("CastleStoryRework.Logistique.BrouetteObjet")`, une fois) : l'IA ne référence toujours pas Logistique ; `FindObjectsOfType` une seule fois par rapport.
  - À observer : `[brouette à 0,6 m]` derrière un endroit des `[Arrêts]` quand une brouette posée gêne le passage ; rien sans Logistique.

## Météo 0.1.0 — nouveau plugin de météo (pluie, orage, neige, brouillard)

Nouveau plugin autonome `fr.kiwisavage.castlestoryrework.meteo` (`mods/Meteo`), sans dépendance à l'IA (fiche `docs/design/meteo.md`). Le jeu d'origine n'a aucune météo : ciel toujours dégagé, seul le cycle jour/nuit (`Journee`, `Brix.Legacy.Sunlight`) change la lumière.

- **Sortie** (décision de l'utilisateur du 19/12 : « je pense que le mod weather peut sortir ») : GUID passé à `fr.kiwisavage.castlestoryrework.meteo` (premier mod publié sous le nouveau préfixe, jamais publié avant : aucune reprise de réglages nécessaire, le fichier de test local a été renommé à la main) ; `[Test] DiagnosticSurfaces` faux par défaut.

- **Épisodes** (`Meteo.cs`) : tirage d'un épisode toutes les 15 à 25 min de jeu (`[Meteo] Frequence`, premier après `DelaiInitialMinutes` = 5), d'environ 5 min (`DureeMoyenneMinutes`), avec une montée et une descente de `TransitionSecondes` (60). Pluie, orage, neige (cartes d'hiver seulement si `SelonBiome`, d'après `GameParam.GetBiomeType()`), brouillard du matin (de 4 h à 9 h). Bac à sable, conquête et invasion ont la même météo (un réglage par mode) ; rien dans l'éditeur de carte (`Journee.PausedByWorldEditor`) ni en pause ; la météo repart au retour de l'éditeur. Au changement de scène (`SceneManager.activeSceneChanged`), tout est lâché sans rien écrire. Une partie rechargée repart d'un ciel dégagé. Ctrl+F7 passe à la météo suivante, `[Test] ForcerMeteo` force une météo (F1).
- **Rendu** (`MeteoRendu.cs`, LateUpdate) : particules `CsrMeteoPluie` / `CsrMeteoNeige` autour du point visé par la caméra (au plus 1500 / 800 gouttes ou flocons × `DensiteParticules`, moitié en qualité de terrain basse), assombrissement du soleil et teinte de la lumière ambiante (plafonné la nuit), distance de brume du jeu réduite, brouillard Unity linéaire pour le brouillard seulement. Chaque valeur écrite est suivie : si le jeu l'a changée depuis, sa valeur devient la nouvelle base (pas de conflit avec le cycle jour/nuit) ; tout est rendu à la fin de l'épisode. Orage : éclairs (`CsrEclair`, flash `CsrEclairFlash`, au plus 3 par seconde réelle), tonnerre retardé selon la distance.
- **Sons** (`MeteoSon.cs`) : pluie en boucle et tonnerre générés à l'exécution (aucun fichier ajouté). Le jeu passe par Wwise : si la sortie Unity reste muette, le tonnerre retombe sur un son du jeu (`SoundEngine.Play("Explosion")`). L'`AudioListener` ajouté faute d'écouteur est détruit quand la pluie cesse, à l'arrêt, au changement de scène ou si un autre écouteur apparaît.
- **Son de pluie refait** (retour de KiwiSavage en partie : « le son de la pluie est horrible c'est trop constant »). L'ancienne boucle faisait 3 s de bruit blanc filtré à volume fixe, avec des clics d'un seul échantillon : un souffle continu dont la répétition s'entendait. Nouvelle boucle stéréo de 16 s : fond de bruit rose adouci qui suit des rafales lentes (sinus dont la période divise la boucle, raccord sans saut), gouttes une à une (« tic » de bruit filtré de 4 à 14 ms, 40 à 145 par seconde selon la rafale, presque toutes faibles), une goutte sur dix qui sonne dans une flaque (petite note qui monte), canaux gauche et droit différents, niveau ramené à un RMS fixe et grosses gouttes écrêtées en douceur. En jeu, volume (±25 %) et hauteur (0,96 à 1,04) varient lentement (bruit de Perlin).
- **Effets de jeu** (`MeteoEffets.cs`) : vitesse de marche et de course des personnages qui marchent (`Locomotion4` : Bricktrons, Corruptrons…) -15 % sous la neige, -10 % sous l'orage, 0 sous la pluie (réglables à 0). Cause trouvée à la relecture : les accesseurs `WalkSpeedMperS` / `RunSpeedMperS` ne sont pas lus par la locomotion, qui lit directement `Movement.Walking.WalkSpeedMperS` / `Movement.Running.RunSpeedMperS` ; un suffixe sur les accesseurs ne ralentissait donc rien. Méthode de la fiche (§6) : la vitesse ralentie est écrite dans ces champs (propres à chaque personnage) une fois par seconde réelle, la vitesse d'origine de chaque personnage est gardée ; si le jeu a écrit une autre valeur entre-temps, elle devient la nouvelle base. Les vitesses d'origine sont remises pendant `GameObjectSerializer.GetJsonGameState` (seul appelant : `Asset_Map.Disk_Save`, la sauvegarde garde donc des vitesses normales), pendant `Occupation.OnJobChange` et `Profession.set_CharacterLevel` (vitesse du métier ou du niveau calculée sans ralentissement, puis ralentie de nouveau), à la fin d'un épisode, à l'arrêt et au changement de scène. Si l'un de ces trois patchs manque, le ralentissement est désactivé. Les lanternes (`ActivateAtNight`) s'allument pendant l'orage.
- **Annonces** (`MeteoBandeau.cs`) : bandeau de 5 s au début et à la fin d'un épisode (français ou anglais selon la langue du jeu), désactivable (`[Rendu] Annonces`) ; les bandeaux de météo forcée et « hôte seulement » restent affichés.
- **Multijoueur** (`MeteoNet.cs`, état n° 9432, annonce n° 9436) : l'hôte décide de la météo. Un invité qui a Météo s'annonce à l'hôte 2 et 12 s après le chargement, puis toutes les 20 s pendant 5 min, jusqu'à recevoir l'état ; l'hôte n'envoie l'état (`conn.Send`) qu'aux connexions annoncées. Le gestionnaire d'annonce est enregistré dès que le serveur est actif, même avant que le niveau soit prêt, et réenregistré si le serveur est recréé (`NetworkServer.Shutdown` à chaque partie). Un invité sans le plugin ne reçoit rien et ne voit aucune météo ; 60 s après que sa connexion est prête sans annonce, l'hôte l'écrit dans le journal et affiche le bandeau « un joueur n'a pas le plugin Météo » (« a finalement Météo » si l'annonce arrive plus tard). Les connexions suivies sont oubliées à la déconnexion (UNet réutilise les numéros). Un invité qui a Météo chez un hôte qui ne l'a pas fait écrire des « Unknown message ID » au journal de l'hôte (une par annonce, une vingtaine en 5 min au plus) ; comme `NetworkConnection.HandleReader` jette le reste d'un paquet après un identifiant inconnu, chaque annonce part seule dans son paquet (`FlushChannels` avant et après) pour ne pas emporter un ordre du joueur.
- Outils et dépôt : Météo ajouté à `Construire-Paquets.ps1`, `Verifier-Depot.py`, `versions_mods.py`, `Generer-Versions.py`, `Generer-Icones.py` (fonction `meteo()`, et un ou plusieurs mods en argument), aux workflows `publier.yml` (tag `meteo-v*`, variable `NEXUS_FILE_ID_METEO`) et `etiquettes.yml`, aux modèles de ticket, aux README et à `PUBLICATION.md` ; noms français des réglages dans `NomsFrancais.cs` (ConfigManager).
- **Pluie arrêtée par les toits, éclaboussures** (`MeteoGouttes.cs`, fiche `docs/design/meteo-effets-pluie.md`, effets 1 et 4 du classement ; demande de l'utilisateur : « tu penses pouvoir ajouter des effets visuels sur les objets sous pluie ? », validée par « ok vas-y pour les éclaboussures »). Cause : les gouttes de 0.1.0 naissaient 30 blocs au-dessus du point visé et mouraient au bout de 1,2 s, sans collision : elles traversaient toits, tours et îles. Le terrain (`MegaVoxelGeo`, `MeshCollider` des morceaux de détail 0), les blocs (couche 10, `MaterialCombineDispatcher`) et la nature (couche 17) ont des colliders statiques : `CsrMeteoPluie` et `CsrMeteoNeige` reçoivent le module de collision d'Unity (monde, qualité Medium, sans colliders dynamiques : personnages et plans ne bloquent pas la pluie ; rebond 0, la goutte meurt au contact ; 256 formes ; aucun rappel C#). Masque : 10 + 17 + couche du terrain, lue sur un `MegaVoxelGeo` à collider (objet visé, sinon recherche toutes les 5 s tant qu'elle n'est pas connue), repli en attendant sur la couche du premier objet visé ; couches 2 et 5 exclues. Vie portée à 2,4 s (neige 20 s) pour les gouttes qui passent le bord d'une île, émission inchangée (même densité au-dessus du sol), `maxParticles` × 2 (neige × 1,7). Sous-émetteurs à la collision, enfants de la pluie : `CsrMeteoGerbe` (0 à 2 gouttelettes, 0 à 3 et 1,3 × plus grandes et rapides sous l'orage, cône de 35° vers le haut, gravité 1, 0,2-0,3 s) et `CsrMeteoAnneau` (0 à 1 anneau horizontal qui s'élargit de 0,1 à 0,5 et s'efface en 0,3 s, texture générée ; coupé avec le shader `Particles/Additive`). Plafonds 600 gerbes et 300 anneaux × `Eclaboussures`, moitié en qualité de terrain basse ; éclaboussures coupées au-delà de 120 blocs de caméra ; couleur des gerbes = celle des gouttes (sombre la nuit). Pas de neige qui éclabousse. **Pas des personnages** : toutes les 0,5 s réelles, pendant la pluie ou l'orage (intensité > 0,3, caméra à moins de 60 blocs), les 30 `Locomotion4` les plus proches du point visé (moins de 40 blocs, balayage une fois par seconde) qui ont bougé de plus de 0,4 bloc et ne sont pas à couvert (rayon de 25 blocs vers le haut sur le masque de la pluie, gardé 2 s) émettent 1 à 2 gouttelettes (2 à 3 sous l'orage) dans la gerbe, avec un élan vers l'arrière ; rien n'est lu ni écrit dans les personnages, marche aussi chez un invité. Purement local : rien sur le réseau, rien de sauvegardé, aucun asset, tableaux fixes (aucune allocation par image). Réglages `[Rendu] PluieArreteeParToits` (vrai), `Eclaboussures` (1, 0 à 2), `EclaboussuresPas` (vrai), pris en compte en 0,25 s. Si la création des modules échoue : une ligne `effets pluie : collision indisponible (…), pluie sans collision (traverse les toits).`, puis plus rien. Brouillard de guerre : rien de particulier ; la ligne de chargement donne le mode de jeu, à vérifier en conquête (les gerbes pourraient dessiner un château caché). Non fait dans ce cycle : surfaces mouillées (ni diagnostic ni écriture dans les matières), gouttes aux bords des toits, flaques. Noms français des trois réglages dans `NomsFrancais.cs` (ConfigManager) à ajouter.
- **Brume basse** (`MeteoBrume.cs`, `MeteoVision.cs`, fiche `docs/design/meteo-brume.md`, recommandations de `docs/QUESTIONS.md` acceptées le 18/12). Le brouillard 0.1.0 assombrit tout l'écran ; il manquait une brume qui reste au sol. Nappes de particules plates (`CsrMeteoBrumeNappes`) posées par une grille de 9 × 9 cases autour du point visé (rayons vers le bas sur le masque de la pluie, 16 rayons par passe, 4 fois par seconde) : dans les creux et au ras du sol, et une « mer » de brume sous les îles (`BrumeSousLesIles`) ; filets plus fins (`CsrMeteoBrumeFilets`) qui glissent dans le sens du vent. Texture : celle des nuages du jeu si elle se trouve (essayée en premier), sinon une texture douce générée ; coupée avec le shader `Particles/Additive`. Quand : le matin (chance `ChanceBrumeMatin`, 60 % ; une partie chargée à l'aube peut commencer dans la brume, sans délai initial) et après une pluie ou un orage (`ChanceBrumeApresPluie`, 50 % ; `DureeBrumeApresPluieMinutes`, 4) ; dissipée vers `HeureFinBrume` (10 h). Fréquences des épisodes inchangées, brouillard global inchangé ; désert : pas de brume du matin, chance après la pluie × 0,5. Pas de bandeau, sauf brume forcée (`[Test] ForcerBrume` : « Brume forcée. » / « Mist forced. »). `DensiteBrume` et `OpaciteBrume` (0 à 2), `BrumeBasse` (vrai) ; à 0 ou faux, rien n'est créé (et la brume en cours est coupée aussitôt). **Brouillard de guerre** (`MeteoVision`, lecture de `FogOfWarRenderer.VisionArray` 4 fois par seconde) : en mode restreint, la mer est uniforme, les filets ne naissent qu'à moins de 60 blocs du point visé et dans les cercles de vision, aucun banc dans le noir : la forme de la brume ne dessine rien de caché. Multijoueur : l'hôte tire la brume et l'envoie dans l'état n° 9432 (niveau, cible, vitesse, vent ; lu avec tolérance, un hôte plus ancien = pas de brume basse), renvoyé si le niveau change de plus de 0,05 (3 s au moins entre deux envois). Budgets : plafonds de la fiche, moitié en qualité de terrain basse, tableaux fixes.
- **Traces de pas mouillées** (`MeteoTraces.cs`, fiche `docs/design/meteo-effets-pluie.md`, « Traces de pas mouillées », critères 18 à 28). Actives par défaut (`[Rendu] TracesDePas`), elles remplacent l'éclaboussure périodique des pas (gardée seulement si les traces sont coupées). Pas : postfixe sur `AnimationEventBoard.NewEvent` (évènement dont le nom contient « Footstep ») ; si aucun évènement n'arrive en 10 s de marche, repli sur la distance parcourue (un pas tous les 0,7 bloc, 0,9 en courant, pied gauche et droit décalés de 0,12). Empreinte plate (`CsrMeteoEmpreintes`, semelle 16 × 24 générée, orientée sur la normale du sol par un rayon, au plus 60 rayons par seconde) qui s'efface en `DureeTraces` (6 s, 2 à 15 ; × 0,7 sous l'orage). Un personnage qui sort de la pluie à l'abri laisse encore 3 pas de plus en plus pâles. Neige : traces × 3 plus longues, plus claires, sans éclaboussure. Pas de sol humide après la pluie. Corruptrons compris, brouettes non ; seuls les personnages visibles (`Renderer.isVisible` et vision du joueur) laissent des traces : rien sous le brouillard de guerre. Plafond 200 empreintes (100 en qualité basse), rien créé si le réglage est coupé ; local, rien sur le réseau.
- **Corrections du test (personnages portés, erreurs)** : un personnage qui ne marche pas lui-même ne laisse ni trace ni éclaboussure de pas (`MeteoGouttes.Porte`) : `Locomotion4.IsGrabbed` (état « Grabbed » de `Brix.Game.Locomotion.Grabbing`, qui parente le personnage à la main qui le porte), `IsAirborne` (lancé, en chute), `IsDead`, ou transform dont le parent n'est plus `ParentAtCreation` (posé par `Locomotion4.InitFlailingCollider` chez l'hôte et l'invité : collider de chute, ou tout véhicule d'un autre plugin qui parente le personnage, sans référence à Logistique). Sur la piste « distance », le compteur de pas repart à 0 pendant le portage (pas de rafale d'empreintes à la dépose) et le temps porté ne compte pas pour le diagnostic de 10 s. Journal des erreurs : après la 5e ligne `[Météo] erreur (…)`, une ligne « erreurs : limite de 5 atteinte… » ; ensuite, « [Météo] erreurs : n depuis le dernier bilan (m en tout), à la fin de l'épisode | à l'arrêt | au changement de scène. » (rien s'il n'y en a pas eu). À observer : aucune empreinte sous un Bricktron saisi ou lancé, ni le long du trajet d'un personnage porté.
- **Empreintes sur le sol enneigé, par tous les temps** (retour en jeu : « je suis sur une map avec de la neige et je ne vois pas les traces » ; fiche, « Sol enneigé » et critère 29). Cause : le journal disait « niveau prêt : biome Green, mode rival, météo active », aucun épisode lancé ; la carte a un sol de `Snow_Block` mais `GameParam.GetBiomeType()` renvoie `Green`, et les traces n'étaient posées que pendant la pluie ou la neige qui tombe. Maintenant (`[Rendu] TracesSurNeige`, vrai par défaut, jeu d'origine : aucune), un personnage qui marche sur un bloc de neige (surface `VoxelSurface.Snow` ou nom de clé contenant « Snow » ; case support `XYZ.Round(x, y - 0,5, z)` selon la convention du jeu, blocs centrés sur des entiers, ou couche de neige partielle juste au-dessus ; jamais le bloc sous le support, donc rien sur un plancher posé sur la neige) laisse des empreintes enfoncées, gris bleuté plus sombre (alpha 0,5), un peu plus grandes, de durée « neige » (`DureeTraces` × 3), sans gerbe ni « pieds mouillés », même par temps clair ou sous la pluie. Coût : hors précipitations, le bloc sous le point visé par la caméra est sondé une fois par seconde ; tant qu'une neige au sol a été vue depuis moins de 30 s, les personnages proches sont suivis et le bloc sous les pieds de chaque marcheur visible est relu au plus toutes les 0,5 s (chaque appel à `Voxel.GetBlockInfo`, sonde comprise, compte dans un budget de 30 lectures par seconde ; nature du bloc gardée par identifiant et oubliée à chaque niveau ; erreurs passées par `Meteo.Erreur`, lecture du sol coupée jusqu'au niveau suivant après 5) ; sans neige vue, aucun balayage. Plafonds inchangés (200 empreintes, 60 rayons par seconde), brouillard de guerre et personnages portés comme avant. Le diagnostic de la piste animation se fait aussi sur la neige, hors pluie. Biome : tirage de la météo inchangé ; pas de mesure de la part de neige à la ligne « niveau prêt » (le jeu n'expose pas d'étendue de carte simple à échantillonner). À observer : « effets pluie : …, traces de pas oui (plafond 200, piste animation, à confirmer aux premiers pas, sol enneigé oui) » au chargement, « [Météo] traces de pas : sol enneigé détecté (bloc Snow_Block, id …, surface …) ; personnage|sonde caméra : pieds y = …, bloc y = … (support) » à la première neige vue (écart pieds/bloc d'environ 0,5 attendu), puis la ligne de piste après 10 s de marche ; en jeu, empreintes bleutées sur la neige sans météo, aucune sur l'herbe.
- Réglages ajoutés (section `[Brume]` et `[Rendu]`, noms français dans `NomsFrancais.cs`) : `BrumeBasse`, `ChanceBrumeMatin`, `ChanceBrumeApresPluie`, `DureeBrumeApresPluieMinutes`, `HeureFinBrume`, `DensiteBrume`, `OpaciteBrume`, `BrumeSousLesIles`, `TracesDePas`, `TracesSurNeige`, `DureeTraces`, et `[Test] ForcerBrume`.
- À observer (brume et traces) : « Patch OK : AnimationEventBoard.NewEvent (traces de pas) » ; « [Météo] brume basse : texture « … » (…), shader …, plafond … » au chargement (texture des nuages ou générée) ; « brume : matin (heure du jeu …) … → brume » ou « → pas de brume », « brume : après pluie, niveau visé … », « brume : … → dissipation », « brume : bilan, nappes max …, filets max … » ; chez l'invité « réseau : brume reçue de l'hôte » ; « [Météo] traces de pas : évènements de pas reçus …/s (piste animation) » ou « aucun évènement de pas en 10 s, repli sur la distance parcourue » à la première pluie ; « empreintes max …, rayons max …/s » en fin d'averse. En jeu : brume dans les creux et sous les îles au matin, qui se dissipe avant 10 h ; en conquête, aucune forme de brume ni aucune trace dans le noir ; empreintes dans le bon sens, posées sur le sol (pas dans le vide), qui s'effacent ; neige : traces plus longues et claires ; pas d'image saccadée.
- **Icône de la météo à gauche de la barre d'icônes du bord droit** (`MeteoIcone.cs`, retour en jeu du 18/12 : « l'icône neige passe par-dessus la barre latérale droite »). Cause : l'icône était posée à 12 px du bord de l'écran, sur la barre d'icônes du jeu (accueil, réglages), qui fait environ 36 px en 1080p et grandit avec la hauteur de l'écran (environ 48 px en 1440 px de haut). Elle est maintenant à 8 px à gauche d'une barre comptée à 40 px × (hauteur de l'écran / 1080, au moins 1). `IconeDecalageX` reste un décalage en plus. À observer : icône entièrement à gauche de la barre, sans la toucher, en 1080p comme en 1440p.
- Limites de la V1 : la pluie traversait les toits (corrigé ci-dessus, `PluieArreteeParToits`) ; couleur des nuages et vent non traités (la lune est assombrie comme le soleil) ; `Journee` et `Sunlight` n'ont pas été décompilés (seules leurs signatures ont été lues : le sens de `BrumeDistance` est à confirmer en jeu) ; brouillard Unity peut-être ignoré par les shaders du jeu.
- À observer : lignes `Patch OK : …` (`GameObjectSerializer.GetJsonGameState`, `Occupation.OnJobChange`, `Profession.set_CharacterLevel`, lanternes `ActivateAtNight.BrixSlowUpdate`) et « Abonnement OK : SceneManager.activeSceneChanged », « [Météo] niveau prêt … », « [Météo] rendu : Sunlight …, soleil …, lune …, brume du jeu … », « phase : … → … », « épisode : … », « vitesse : facteur visé … ; n personnage(s) ralenti(s) » (n > 0 sous la neige ou l'orage, sans « DÉSACTIVÉ »), « sauvegarde : n vitesse(s) d'origine remise(s) pendant l'écriture » à chaque sauvegarde pendant un épisode (les Bricktrons doivent avoir leur vitesse normale après rechargement), « réseau : annonce n° i à l'hôte » / « la connexion n° X a Météo » / « ne s'est pas annoncée en 60 s » / « a finalement Météo », « changement de scène », « son : notre écouteur audio retiré », « son : unity ok » ou « son : wwise seulement », « éclair n° … » (avec `JournalDetaille`), « arrêt (…) », « [Météo] effets pluie : arrêt par les toits oui, collision Medium (couches 10, 17 + terrain à lire), éclaboussures x1,0 (600 + 300, anneaux oui), pas oui ; mode « … » » au chargement, « [Météo] couche du terrain : n « nom » (objet « … », …), masque de la pluie : … » à la première averse (ou « pas encore lue, repli sur la couche … »), « [Météo] éclaboussures : gouttes vivantes max …, gerbes max … (≤ 600), anneaux max … (≤ 300), personnages suivis max … » à la fin de chaque pluie avec `JournalDetaille` ; aucune goutte sous un toit, gerbes sur le toit et l'herbe, éclaboussures aux pieds des Bricktrons qui marchent de près ; à la fin d'un épisode, lumière et brume identiques à avant ; aucune météo dans l'éditeur, et la météo reprend après en être sorti ; partie rechargée au ciel dégagé.
- **Corrections de relecture (recherches allégées)** : la recherche du terrain par `FindObjectsOfType<MegaVoxelGeo>` s'arrête après 6 essais infructueux (une ligne « recherche arrêtée » dans le journal) ; le repli reste sûr, car la couche 17 que `MegaVoxel.CreateGameObject` donne au terrain est déjà dans le masque de la pluie. Les personnages sont relus une fois par seconde au plus pour le ralentissement et les éclaboussures des pas ensemble (`MeteoEffets.Personnages`), au lieu de deux `FindObjectsOfType<Locomotion4>` par seconde. À observer : pluie toujours arrêtée par le relief et éclaboussures des pas inchangées.
- **Langue des annonces** : le bandeau garde le texte français et le texte anglais et choisit au dessin (`Commun/Langue`, voir Perf 0.9.2) ; l'ancien test sur le nom de la langue (un GUID) affichait l'anglais aux joueurs en français. À observer : annonces en français dans un jeu en français, en anglais après passage du jeu en anglais (Options), y compris pendant qu'une annonce est affichée.
- **Socle humidité et vent (lot A de `docs/design/meteo-suite.md`, recommandations de `docs/QUESTIONS.md` du 18/12 appliquées : Q4 le vent commun remplace la direction de la brume quand `Vent` est actif, Q7 `AccepterDemandesOrage` actif par défaut, hôte seulement)**. Avant, la pluie et la neige tombaient droit, la brume tirait sa propre direction et rien ne gardait la trace d'une pluie passée : les lots suivants (sol mouillé, nuages, fumées) n'avaient aucune base commune. Nouveau fichier `MeteoSocle.cs` : **humidité** du sol (0 à 1) qui monte vers l'intensité de la pluie ou de l'orage (0,15 sous le brouillard) en 90 s au plus et sèche en `DureeSechageMinutes` (3 min, deux fois plus de 20 h à 6 h) ; **vent** commun, direction tirée au chargement puis ± 20° à chaque nouveau phénomène et ± 5° toutes les 2 min (jamais plus de 20° d'écart avec la dernière direction journalisée), force selon le phénomène (Clair 0,15, Brouillard 0,05, Neige 0,3, Pluie 0,35 + 0,25 × intensité, Orage 0,6 + 0,4 × intensité) × `ForceVentMax`, plafonnée à 1 ; direction et force lissées. La pluie penche (jusqu'à 6 blocs/s de dérive) et la neige dérive (0,5 à 2 blocs/s) par le module de vitesse des particules, l'émetteur remonté au vent pour que la zone couverte reste autour du point visé ; la brume suit la même direction (`MeteoBrume`, dérive × 0,7 à 1,3 selon la force). **Réseau** : bloc « suite » de 13 octets ajouté à la fin du message 9432 (version, humidité, cible, force ; force -1 = vent coupé chez l'hôte), lu seulement s'il est présent : un invité plus ancien ignore la fin, un invité récent face à un hôte ancien calcule tout seul. **Autres mods** : `CastleStoryRework.Meteo.EtatPublic` (version 1 ; `EnJeu`, `Phenomene` dans l'ordre de l'énumération `Clair, Pluie, Orage, Neige, Brouillard` que lit Ennemis, `Intensite`, `Orage`, `OrageFort`, `SecondesRestantes`, `Humidite`, `VentDegres`, `VentForce`) et `EtatPublic.DemanderOrage(minutes)` (2 à 15 min ; prolonge un orage en cours, sinon orage par la transition normale, après 5 s de descente d'une neige ou d'un brouillard ; refusé chez un invité, météo forcée, orage désactivé ou `AccepterDemandesOrage` coupé, avec une ligne « [Météo] orage demandé par un autre mod : … refusé (raison) ») ; le contrat lu par Ennemis (`Meteo.Actuel`, `Meteo.EnJeu`, énumération) est inchangé. **Diagnostic** (`MeteoDiagnostic.cs`, lecture seule, une fois par partie 8 s après le chargement) pour choisir entre les cas A, B et C du lot D : chemin de rendu, post-traitement et réflexions de la caméra, shaders et propriétés (`_Color`, `_Glossiness`, `_Shininess`, `_SpecColor`, `_Metallic`, `_Threshold`) de 3 matériaux de terrain (`MegaVoxelGeo`), 3 de blocs (couche 10), 2 de nature (couche 17), matériaux FlatWorld (peut-être l'interface et non le terrain : à confirmer par la ligne), nuages ; champs et méthodes du composant `Clouds`. Réglages ajoutés (noms français dans `NomsFrancais.cs`, sections « Ciel et vent » et « Sol mouillé ») : `[Meteo] AccepterDemandesOrage` (vrai), `[CielEtVent] Vent` (vrai), `ForceVentMax` (1, 0 à 2), `[SolMouille] DureeSechageMinutes` (3, 1 à 15), `[Test] DiagnosticSurfaces` (vrai, local), `ForcerHumidite` (-1 = automatique).
- À observer (lot A) : au chargement « [Météo] vent : X°, force 0,00 (tiré au chargement). », puis 8 s plus tard « [Météo] surfaces : rendu …, post-traitement …, terrain … » suivie de « [Météo] surfaces : conclusion cas A/B/C (…) » et « [Météo] nuages : champs Clouds … » ; pluie visiblement en biais, plus penchée sous l'orage ; `Vent` coupé : pluie verticale ; brume qui dérive dans le sens de la pluie ; lignes « [Météo] vent : … (Pluie) » à moins de 20° l'une de l'autre ; avec `JournalDetaille`, « [Météo] humidité : … » toutes les 30 s, qui revient à 0 environ 3 min après une forte pluie (6 min la nuit) ; chez un invité « [Météo] réseau : suite reçue de l'hôte (…) » et la même inclinaison ; Ennemis toujours « (orage ×1,5) » sous l'orage.
- **Icône de météo** (demande de l'utilisateur : « quand la météo altère le comportement des Bricktrons il faudrait avoir une icône en haut à droite de l'écran pour qu'au survol on puisse avoir la description du temps de la météo » ; fiche `docs/design/meteo.md`, § 7 bis, critères I1 à I6). Avant, seul le bandeau de 5 s au début de l'épisode disait que les Bricktrons ralentissaient ; ensuite rien ne le rappelait. Nouveau fichier `MeteoIcone.cs` : icône de 36 px dessinée par le code (fond sombre arrondi au bord jaune ; nuage et gouttes, nuage et éclair, flocon, bancs de brouillard ; une texture `CsrMeteoIcone…` par phénomène, créée une fois), affichée en fondu tant que `MeteoEffets.Facteur < 1` (ralentissement, aussi chez un invité à partir du ralentissement de l'hôte) ou que les lanternes sont allumées sous l'orage ; brume et brouillard, purement visuels, n'en affichent pas. Au survol, info-bulle dans la langue du jeu (`Commun/Langue`) : phénomène et intensité (faible, modérée, forte), « Les Bricktrons avancent X % moins vite. », lanternes, « Fin dans environ N min. » (fin du plateau + descente ; chez un invité seulement pendant le plateau et la descente, faute de durée de plateau dans le message ; « pas de fin prévue » si la météo est forcée). Rien que `GUI.DrawTexture` et `GUI.Box` : aucun bouton, les clics passent au jeu. État relu 4 fois par seconde, texte refait seulement quand il change. Position : 12 px du bord droit, 76 px du haut, sous le menu du coin supérieur droit du jeu (`GS_TopMenu.lua`, placé par un prefab : à confirmer en jeu, question dans `docs/QUESTIONS.md`). Réglages (section `[Interface]`, noms français) : `IconeMeteo` (vrai ; jeu d'origine : aucune), `IconeDecalageX`, `IconeDecalageY` (pixels). Accesseurs `Meteo.PlateauDuree` et `Meteo.Forcee` ajoutés pour la durée restante.
- À observer (icône) : sous la neige ou l'orage, l'icône apparaît en haut à droite sans couvrir le menu du jeu, l'info-bulle donne le bon pourcentage (15 % neige, 10 % orage à pleine intensité) et une durée qui décroît ; un clic dessus agit sur le jeu ; elle s'efface en fondu à la fin de l'épisode ; pas d'icône sous une pluie sans ralentissement ni sous le brouillard ; aucune ligne « [Météo] … icône ».
- **Ciel et vent (lot B de `docs/design/meteo-suite.md`, critères 10 à 14 ; recommandation Q5 de `docs/QUESTIONS.md` appliquée : fumées couchées dans le vent).** Trois réglages locaux, section `CielEtVent`, vrais par défaut. `NuagesSelonMeteo` (`MeteoCiel.cs`) : le composant `Brix.Game.Components.Skybox.Clouds` (lu au désassemblage, il n'est pas décompilé) partage un matériau dont `Brix.Legacy.CloudsColor.Update` réécrit à chaque image `_Color` et `_BottomColor` selon l'heure ; en LateUpdate, « dernière valeur écrite » sur ces deux couleurs : Pluie − 30 % × intensité, Orage − 55 %, Neige − 15 % (gris clair), Brouillard − 10 %, avec un ternissement vers le gris ; une multiplication seulement, donc jamais plus clair que la couleur de nuit du jeu ; base rendue dès que la météo cesse, réglage coupé, à l'arrêt et au changement de scène (le matériau survit à la scène). Aucune propriété de densité n'est écrite : sa présence est seulement notée (couleur seule). Défilement : `Clouds._wind` (vitesse lue par `BrixSlowUpdate`, appliquée par `AppliquerVent`) réécrit 4 fois par seconde dans la direction commune (les nuages ne suivent plus la direction fixe du jeu), vitesse d'origine × (1 + 2 × force) ; vent d'origine (direction et vitesse) remis dès que la force est quasi nulle (`ForceVentMax = 0` : nuages du jeu d'origine), réglage coupé ou à l'arrêt. Repli : composant absent après 3 recherches (0, 10, 20 s), une seule ligne et rien d'appliqué. `Rafales` (`MeteoRafales.cs`) : orage d'intensité > 0,3 ou pluie > 0,7, jamais si `ForceVentMax = 0` ; + 0,3 à + 0,6 de force pendant 2 à 6 s (enveloppe en sinus), toutes les 10 à 40 s de jeu, tirées localement ; le surcroît entre dans `MeteoSocle.ForceRendu` (plafond 1,6 : pluie plus couchée, neige, brume et nuages plus rapides). À chaque rafale, une émission de 30 particules (15 en qualité basse) près du point visé : feuilles `Leaves` en biome vert, poussière `Dust` ailleurs (copie sous un parent inactif, scripts du jeu retirés, émission propre coupée) ; souffle généré par `MeteoSon` (passe-bande de bruit, 4,5 s, sa propre source ; rien si l'audio Unity est muet). Paramètre Wwise du jeu non écrit. `FumeesDansLeVent` : une `WindZone` directionnelle `CsrMeteoVent` sous `CsrMeteo`, force 3 × force du vent × min(1, intensité / 0,3), nulle par temps clair ; systèmes de particules actifs de la scène dont le nom contient « Smoke » (64 au plus ; toutes les 10 s, fumées détruites retirées sans recherche, et recherche dans la scène seulement quand le vent souffle), module « forces externes » activé, état d'origine (activé, multiplicateur) remis par temps clair, réglage coupé, sans vent et à l'arrêt ; jamais les modèles. Texte F1 de `Vent` : « … la brume et les fumées … ».
- À observer (lot B) : au chargement, une seule ligne « [Météo] ciel : nuages trouvés (… shader …, CloudsColor oui, 2 couleur(s) pilotée(s), vent d'origine (…), densité … → couleur seule). » ou « [Météo] ciel : nuages du jeu introuvables … » ; sous la pluie les nuages foncent, plus encore sous l'orage, puis retrouvent leur couleur ; la nuit, jamais plus clairs que le ciel ; `NuagesSelonMeteo` coupé dans F1 : nuages du jeu d'origine. Pendant un orage (Ctrl+F7 ou `ForcerMeteo`) : « [Météo] rafale : + 0,xx pendant x s, particules feuilles (30)|poussière (30), souffle joué » ; pluie plus couchée par moments, feuilles ou poussière, souffle. Près d'un feu ou d'une cheminée sous la pluie : « [Météo] fumées : n système(s) « Smoke » suivi(s) … » et fumée couchée ; droite par temps clair ou avec `FumeesDansLeVent` coupé. Images par seconde : pas de baisse par rapport au lot A.
- **Orage (lot C de `docs/design/meteo-suite.md`, critères 15 à 19 ; recommandation Q6 de `docs/QUESTIONS.md` appliquée : 15 % d'impacts proches).** Trois réglages locaux, section `Rendu` (`MeteoRendu.cs`). Toujours orage d'intensité ≥ 0,6, 3 éclairs au plus par seconde réelle. Deux tirages par éclair, toujours faits puis comparés aux réglages : impact proche avec la probabilité `EclairsProches` (15 %, 0 à 50), sinon un sur trois reste dans les nuages (`EclairsDansLesNuages`) ; zigzags et branches tirés par un second générateur (graine dérivée) : chez tous les joueurs, même moment, même angle et même distance ; le type dépend des réglages locaux et le point de chute de la caméra. `EclairsRamifies` : 1 à 3 branches parties des segments du tiers supérieur, 20 à 50 % de la longueur du trait, largeur moitié (0,6 → 0,2), 3 à 5 segments en zigzag, réserve de 8 `LineRenderer` « CsrEclairBranche » réutilisés en tourniquet, masqués après 0,25 s. Éclair dans les nuages : ni trait ni lumière directionnelle ; couleur des nuages × 2,5 pendant 0,1 s puis 0,15 s, écrite par les pilotes de `MeteoCiel` (même si `NuagesSelonMeteo` est coupé) ; tonnerre venu de 150 blocs plus haut, hauteur × 0,7 et volume × 0,55 (sourd). Impact proche : 25 à 60 blocs du point visé, repoussé horizontalement pour rester à 20 blocs au moins de la caméra (distance réelle) ; flash 1,0 au lieu de 0,8 ; tonnerre sans délai, hauteur × 1,15 et volume × 1,4 plafonné à 1 (claquement). Tonnerre joué par 3 sources à tour de rôle : la hauteur d'un nouveau coup ne change plus celui qui résonne encore. Pas de gerbe d'étincelles : aucun effet de `EffetsParticules` n'a été vérifié purement visuel, et rien n'est jamais touché (pas d'`ExplosionGameplay`, aucune lecture ni écriture de blocs). `EclairsFlash` coupé : plus aucun flash (écran, lumière, nuages), traits et branches restent ; un éclair dans les nuages n'est alors plus que son tonnerre (dit dans le texte F1). `MeteoSon.Tonnerre` prend une hauteur et un volume ; le repli Wwise (« Explosion ») ne les distingue pas. Façade `EtatPublic` pour Ennemis : déjà conforme à la fiche depuis le lot A (`OrageFort` ≥ 0,6, `DemanderOrage` 2 à 15 min, prolonge un orage en cours, hôte seulement, `AccepterDemandesOrage`) ; rien à ajouter.
- **Carte froide (constat de l'utilisateur : il pleuvait sur des terrains enneigés).** Cause : `Poids()` donnait 5 à la pluie en biome hiver, et une carte enneigée annoncée en biome vert avait une neige à 0, donc seulement de la pluie. Nouveau réglage d'hôte `PluieDevientNeigeSurNeige` (section `Meteo`, vrai) : carte froide si le biome est l'hiver ou si un sol enneigé a été vu dans le niveau (`MeteoTraces.SolEnneigeVu`, remis au changement de scène), et seulement si la neige est autorisée (sinon rien ne change, pas de ligne de journal) ; sonde dédiée chez l'hôte (`MeteoTraces.SonderNeige`) : une lecture par seconde du sol au point visé tant que la caméra est à moins de 60 blocs, indépendante de `TracesDePas`, `TracesSurNeige`, `DensiteParticules` et du shader, arrêtée dès la première neige vue (les traces de pas peuvent aussi la signaler) ; poids de l'hiver même en biome vert ; au tirage, pluie → neige et orage → neige de même intensité (pas d'éclairs sur la neige), ; une pluie en cours descend normalement, sans s'enchaîner en orage, et l'épisode suivant est tiré froid. Choix fait chez l'hôte et diffusé par le 9432 comme le reste. Forçages (F1, Ctrl+F7) et orages demandés par un autre mod non convertis. Texte F1 : « Une pluie en cours se termine normalement ; l'épisode suivant est tiré en neige. »
- À observer (lot C et carte froide) : orage forcé (Ctrl+F7 ou `ForcerMeteo = Orage`, `JournalDetaille` pour les lignes « [Météo] éclair n°… (au sol | dans les nuages | proche) … ») : branches visibles sur les éclairs au sol, trait simple avec `EclairsRamifies` coupé ; environ un éclair sur trois éclaire seulement les nuages, avec un tonnerre sourd ; environ un sur sept tombe près, avec un claquement immédiat, jamais à moins de 20 blocs ; `EclairsFlash` coupé : aucun flash, ni écran, ni lumière, ni nuages. Aucun bloc, Bricktron ni ennemi touché. Carte d'hiver ou carte enneigée : « [Météo] carte froide : pluie → neige (raison : biome | sol enneigé) », puis plus de pluie ni d'orage en `Auto` (épisodes « Neige (pluie convertie, carte froide) » ou « Neige forte (orage converti, carte froide) »).
- **Surfaces mouillées (lot D de `docs/design/meteo-suite.md`, § 3.1, critères 20 à 25 ; recommandations Q2 et Q3 de `docs/QUESTIONS.md` appliquées : assombrissement seul faute de brillance, arbres et rochers exclus).** Cause du choix : le diagnostic du lot A conclut au cas B (journal du 18/12 : « conclusion cas B (couleur sans brillance partout : assombrissement seul) ») ; le shader du terrain et des blocs (« Castle Story/Terrain/Terrain 2 MultiTrans ») a `_Color` mais aucune propriété de brillance. Nouveau fichier `MeteoSurfaces.cs` : liste **fermée** des matériaux suivis, les copies « (Lod n) » que le jeu crée lui-même au chargement (`LodSorter.CreateProfileMaterial`) sur les enfants « Lod n » de `TestWorldConfig3.renderTarget` (classe interne lue par réflexion), recopiées par le jeu sur chaque morceau du monde ; repli sur les matériaux « (Lod » des `MegaVoxelGeo` si ce composant est introuvable ; 16 au plus. Jamais `Biome.BiomeMat` (ressource qui survit au niveau), jamais la nature (couche 17), jamais les plans des constructions. `_Color` × (1 − 0,15 × humidité × `ForceSurfacesMouillees`), écrit au plus 2 fois par seconde et seulement si l'humidité a bougé de 0,02 ; couleur d'origine retenue au premier passage, et si quelqu'un d'autre a écrit entre-temps sa valeur devient l'origine. Remise exacte (seulement là où notre valeur est encore en place) : sol sec, réglage coupé ou force 0, arrêt de la météo, changement de scène, plugin détruit, et **pendant la sauvegarde** (`MeteoEffets.SauvegardePrefix` / finaliseur de `GetJsonGameState`, pas de nouveau patch ; le sol refonce une demi-seconde après). Purement local : l'humidité vient déjà de l'hôte (message 9432 inchangé). Réglages locaux, section `SolMouille` : `SurfacesMouillees` (vrai), `ForceSurfacesMouillees` (1, 0 à 1,5).
- **Flaques et gouttes des bords de toit (lot E, § 3.2, critères 26 à 30 ; recommandation Q8 appliquée : calculées par chaque joueur, rien sur le réseau).** Nouveau fichier `MeteoFlaques.cs`. **Grille de rayons** : cases de 2 × 2 blocs ancrées dans le monde (tableau torique 64 × 64), relevées par des rayons verticaux (masque des toits de `MeteoGouttes`, triggers ignorés) dans un rayon de 40 blocs autour du point visé, 24 rayons par dixième de seconde au plus, seulement quand il pleut, que le sol est trempé ou que des bords gouttent, et jamais caméra à plus de 120 blocs ; chaque case retient la surface la plus haute (celle qui reçoit la pluie), son type (vide, plate = normale ≥ 0,9 sur la couche des blocs et du terrain, autre) et les impacts cumulés (temps × intensité ; décroissance de 0,5/s hors pluie). Une surface qui change (bloc posé, trou) efface la flaque de la case. **Flaques** : case plate dont les 4 voisines sont connues, sans vide ni marche vers le bas de plus de 0,3 (jamais au-dessus du vide), humidité ≥ 0,7 depuis 2 min, impacts au-dessus d'un seuil tiré par case (× 0,6 dans un creux), à moins de 80 blocs de la caméra et visible (brouillard de guerre) ; disque sombre bleuté au bord irrégulier posé à plat à 0,02 au-dessus de la surface (particules alignées sur le monde, comme les traces de pas ; rien si le shader des particules est additif), rayon 0,6 à 1,5 selon l'humidité (± 20 % par case, 0,1 bloc/s), opacité 0,35 × humidité, rétrécit sous 0,5, disparaît sous 0,25 ; contrôle toutes les 2 s par un rayon (surface disparue, déplacée ou couverte : retirée), retirée au-delà de 120 blocs ; 40 au plus (20 en qualité basse). Sous la pluie, des anneaux d'éclaboussure tombent dans les flaques (système d'anneaux existant, `MeteoGouttes.AnneauFlaque`, coupé avec `Eclaboussures = 0`). **Bords de toit** : case de la couche des blocs au moins 2 blocs plus haute qu'une voisine de la même couche, à moins de 60 blocs de la caméra ; une fois par seconde, les 24 bords les plus proches du point visé (12 en qualité basse), le bord exact cherché par 4 rayons une seule fois par bord (rien si le dessous est vide ou la chute inférieure à 1 bloc). Une goutte lente toutes les 0,3 à 1 s par bord (vitesse nulle, gravité normale, rendu étiré, couleur de la pluie), qui éclabousse en touchant le sol (sous-émetteur à la mort, durée de vie = temps de chute) ; après la pluie, intervalles allongés jusqu'à × 6 puis arrêt en 60 s × humidité ; jamais sous la neige ; 150 gouttes vivantes au plus. Aucune allocation par image (tableaux fixes, `EmitParams` et tableau de particules réutilisés). Réglages locaux, section `SolMouille` : `Flaques` (vrai), `GouttesBordsDeToit` (vrai). Texte F1 de `DureeSechageMinutes` : « Règle la durée du sol foncé et des flaques. » Noms français des quatre réglages dans `NomsFrancais.cs`. Toujours 5 lignes `Patch OK` (le texte de celle de `GetJsonGameState` cite aussi les couleurs du sol).
- À observer (lots D et E) : 0,5 s après le début d'une pluie, « [Météo] surfaces mouillées : n matériaux suivis, cas B (assombrissement seul, pas de brillance sur ces shaders). » (n de 1 à 16 ; 0 ou absente = rien d'assombri) ; sol et blocs nettement plus foncés sous une pluie forte (capture avant/après), arbres et rochers inchangés ; `SurfacesMouillees` coupé ou `ForceSurfacesMouillees = 0` en pleine pluie : « [Météo] surfaces : valeurs d'origine remises (n). » et aspect d'origine tout de suite ; pendant une sauvegarde sous la pluie : « … remises (n) pendant la sauvegarde. ». Après 2 min de pluie forte (`ForcerHumidite = 1` pour aller vite) : « [Météo] flaques : première flaque (humidité x, sol trempé depuis y min) ; plafond 40. », flaques sur les sols plats dégagés, jamais au bord d'un vide ni sur un toit pentu, anneaux dans les flaques sous la pluie ; un bloc posé sur une flaque la fait disparaître en 2 s ; au séchage « [Météo] flaques : toutes parties (sol sec) ; N au plus en même temps, M retirée(s) … ». Près d'un bâtiment à toit plat sous la pluie : « [Météo] gouttes des bords de toit : N bord(s) actif(s) (plafond 24, gouttes vivantes 150 au plus). », grosses gouttes qui tombent du bord et éclaboussent au sol, de plus en plus espacées après la pluie puis « … : arrêt ; … rayons R/s au plus. » (R attendu ≤ 380 : 240 rayons de grille, 40 vérifications de flaques et 96 rayons pour 24 bords nouveaux au pire dans la même seconde ; autour de 240 en temps normal). Images par seconde : pas de baisse par rapport au lot C. Aucun `[Météo] erreur (flaques et bords de toit` ni `(surfaces mouillées`.
- **Relecture des lots D et E (corrections).** *Météo coupée* (I1) : `MeteoActive = false` ne remettait pas le sol d'origine tant que l'humidité reçue restait haute (elle descend lentement, et chez l'invité elle vient de l'hôte) ; `MeteoSurfaces.FacteurVise` vaut maintenant 1 météo coupée, et `MeteoFlaques` efface flaques (`toutes parties (réglage)`) et gouttes de bord tout de suite, chez l'hôte comme chez l'invité. *Neige* (M4) : aucune flaque ne naît sous la neige et celles qui restent sèchent à 0,5 bloc/s (`toutes parties (neige)`), au lieu de rester jusqu'à ce que l'humidité baisse. *Échec de création* (M5) : un échec ne coupait plus que tout le `Tick`, flaques déjà posées figées à l'écran ; désormais seule la fonction qui a échoué est coupée (`_flaquesRatees` / `_gouttesRatees`) et ses restes sont effacés au passage suivant. *Surfaces* : un matériau trouvé pendant la pluie est assombri au passage suivant sans attendre une variation d'humidité (M1) ; la liste principale ne retient que les matériaux « (Lod n) », comme le repli (M2) ; `Demarrer` rend les couleurs avant d'oublier la liste (M3) ; identifiant `_Color` calculé une fois (`Shader.PropertyToID`, M10). Fiche § 3.2 corrigée : les anneaux des flaques sont des anneaux **en plus**, pas la moitié des anneaux existants (M6). Protocole : E2 précise `ForcerHumidite = -1`, E9 signale qu'une falaise en escalier peut goutter comme un toit, E10 donne R ≤ 380, nouvelle étape E15 (météo coupée sous la pluie). À observer : `MeteoActive = false` sous la pluie → « [Météo] surfaces : valeurs d'origine remises (n). » et « [Météo] flaques : toutes parties (réglage) … » en moins d'une seconde ; passage à la neige avec des flaques → « … toutes parties (neige) … » en quelques secondes.
- **Flaques refaites (lot E, § 3.2, critère 26 étendu ; retour de l'utilisateur après un essai en jeu, capture du 18/12 : « tu peux faire mieux que ça pour les flaques ? »).** Cause : les flaques de la première version étaient des disques plats gris-bleu, opaques et mats (une couleur fixe, sans transparence ni reflet), qui ressemblaient à du béton ou à une ombre ; posés à 0,02 au-dessus de la surface avec une tolérance de 0,3 bloc sur les voisines, ils étaient coupés à angle droit par le relief proche (rangs surélevés des champs, arêtes de blocs), et plusieurs disques voisins se fondaient en une bande grise rectangulaire ; la texture de 32 × 32 donnait un bord flou et trop régulier. **Place** : une flaque naît seulement si les 4 voisines sont à ± 0,05 bloc de la surface (au lieu d'une marche de 0,3), à 3,2 blocs au moins d'une autre flaque ; avant de la créer, 12 directions sont sondées tous les 0,5 bloc jusqu'à 2,5 blocs par des rayons verticaux (même hauteur à ± 0,05, normale ≥ 0,9, couche des blocs et du terrain, aucune plante du registre du jeu `PlantRegistry` sur le voxel) ; le rayon de la flaque, halo compris, ne dépasse jamais la distance au premier obstacle, et une place de moins de 0,6 bloc est refusée (impacts de la case remis à zéro). Une mesure toutes les 0,3 s de temps réel au plus (61 rayons ; indépendante de la vitesse du jeu). Les champs ne se reconnaissent pas par leur objet (le rayon touche le maillage commun du terrain) : ce sont les plantes et le relief des rangs qui les excluent. Flaque relevée à 0,04 au-dessus de la surface. **Rendu** : atlas de 256 × 256 généré au chargement, 4 silhouettes organiques (trois disques fondus par une union douce, déformés par trois octaves de bruit de Perlin), tirée au hasard par flaque et étirée de 0,8 à 1,25 ; eau transparente au centre et plus dense vers le bord, entourée d'un halo sombre de sol trempé qui s'estompe ; couleur = eau sombre mêlée pour 55 % à la couleur du ciel (`RenderSettings.ambientSkyColor`, déjà assombrie par la météo), plus sombre sous l'orage ; opacité 0,55 × humidité (0,35 avant). Deuxième couche additive (`Particles/Additive`, file de rendu juste après l'eau) : liseré clair du côté opposé à la caméra et tache de ciel (couche réduite selon l'étirement pour que le liseré reste dans l'eau), qui ondulent lentement (plus vite sous la pluie), affaiblis la nuit (carré de la lumière) et sous une forte pluie ; absente sans shader additif (l'eau reste). Toujours aucune allocation par image, plafonds 40/20, anneaux de pluie, neige, `MeteoActive` et brouillard de guerre inchangés ; rien sur le réseau. Nouveau réglage local `[SolMouille] OpaciteFlaques` (1, de 0 à 1,5 ; 0 = flaques désactivées, plus aucun calcul), nom français « Opacité des flaques » dans `NomsFrancais.cs`. À observer : une fois par lancement du jeu (petit à-coup unique possible à la génération de l'atlas), « [Météo] flaques : rendu prêt (atlas de 4 silhouettes 256 × 256, reflets additifs). » ; de près, des flaques qui ressemblent à de l'eau (ciel visible, liseré clair au fond, bord sombre de terre mouillée), de formes différentes, sans bord droit ni bande grise, jamais à cheval sur un rang de champ ni contre une marche ; la nuit, reflet presque éteint ; `OpaciteFlaques` à 0,5 et 1,5 change la force tout de suite. Points incertains : le choix de la silhouette passe par la durée de vie restante de la particule et l'animation de feuille de texture (si toutes les flaques ont la même forme, c'est lui) ; si le liseré clair apparaît du côté de la caméra, l'axe du quad est inversé ; le relief n'est mesuré qu'à la création (un bloc posé plus tard à côté n'est vu que s'il couvre le centre). Protocole : E6 (ligne « rendu prêt »), nouvelle étape E6b (aspect de près, champ, jour et nuit, opacité), E10 : R ≤ 650. Après relecture : particules vidées même quand la dernière flaque disparaît le tick où l'on coupe `Flaques`.
- **Flaques discrètes (lot E, § 3.2, critère 26 ; retour de l'utilisateur, capture du 18/12 à 22 h 58, de nuit, sous la pluie, sur de l'herbe sombre : « c'est trop visible et pas assez naturel »).** Cause : la capture montrait une trentaine de taches **gris clair**, plus claires que le sol, toutes de la même taille, une par case de grille à 3 blocs l'une de l'autre, avec un bord net et opaque et un intérieur marbré. Trois raisons : l'eau était peinte en mélange alpha avec une couleur tirée du ciel (un gris-bleu forcément plus clair qu'une herbe de nuit) à 0,55 × humidité, plus opaque au bord ; le reflet additif ajoutait un liseré clair ; toute case plate assez arrosée recevait une flaque, toutes de taille × 0,8 à × 1,2, et le bruit du bord marbrait aussi l'intérieur (l'opacité suivait le champ bruité). **Couleur** : l'eau est maintenant rendue par le shader multiplicatif intégré à Unity (`Particles/Multiply`, sinon `Legacy Shaders/Particles/Multiply` ou `Mobile/Particles/Multiply`, cherché une fois) : le sol sous la flaque est multiplié par 0,75 (humidité 0,5) à 0,6 (humidité 1), écart au sol sec × `OpaciteFlaques`, très légèrement bleuté, × 0,95 sous l'orage : la flaque **assombrit** toujours, jamais ne l'éclaircit, et se voit à peine de nuit. Sans shader multiplicatif : mélange alpha d'un bleu-noir (0,04 ; 0,05 ; 0,07) d'opacité 0,21 à 0,3 (× `OpaciteFlaques`). **Silhouette** : atlas refait, sans halo ni liseré : alpha de 0 à 1 sur une large bande autour du bord de l'eau (rien au-delà de 1,2 × le rayon, place mesurée bornée d'autant), bruit de bord gardé mais réduit au 1/7 à l'intérieur (plus de marbrure), centre un peu plus sombre (0,85) calculé sans bruit. **Reflet** : seule une petite tache de ciel douce subsiste (plus de liseré), couleur du ciel du jeu à peine éclaircie, force 0,12 × humidité × `OpaciteFlaques` × lumière³ (0,4 × lumière² avant) : nulle la nuit (sous le seuil d'affichage), affaiblie de moitié sous une pluie forte. **Répartition** : une case ne peut porter de flaque que selon un hasard fixe par case : 30 % à découvert, 45 % contre un bord plus haut, 60 % dans un creux (2 voisines plus hautes ou plus) ; écart minimal tiré par flaque de 3 à 6 blocs (moyenne des deux écarts entre deux flaques) ; taille × 0,4 à × 1,3 tirée au carré (les petites plus fréquentes) ; centre décalé de ± 0,6 bloc dans sa case (± 0,3 avant) pour casser le quadrillage. Le plafond de 40 (20) reste un maximum. Inchangés : budget de rayons (une mesure de place toutes les 0,3 s de temps réel), `ToutSecher` sur les particules restantes, `OpaciteFlaques = 0` qui coupe tout, neige, `MeteoActive`, invité, brouillard de guerre, aucune allocation par image. Texte F1 de `OpaciteFlaques` : « Intensité des flaques : à quel point elles assombrissent le sol… », nom français « Intensité des flaques » dans `NomsFrancais.cs`. À observer : la ligne « [Météo] flaques : rendu prêt (atlas de 4 silhouettes 256 × 256, eau multiplicative (Particles/Multiply), reflets additifs). » (si elle dit « en mélange alpha sombre », le shader multiplicatif n'est pas dans le jeu) ; de nuit sur l'herbe, quelques flaques à peine visibles, plus sombres que le sol, jamais grises ; de jour, des taches de sol mouillé plus sombres avec un petit reflet de ciel ; flaques clairsemées, de tailles très différentes, sans quadrillage, plutôt dans les creux et contre les murs. Points incertains : `Particles/Multiply` n'est utilisable que s'il a été inclus dans la compilation du jeu (sinon repli alpha, plus visible) ; avec les particules douces activées dans la qualité graphique, l'eau à 0,04 du sol pourrait s'effacer (`_InvFade` mis à 3, le plus net) ; au repli alpha, le bleu-noir pourrait encore se voir de nuit (baisser `OpaciteFlaques`).
- **Flaques qui reflètent vraiment la scène (lot E, § 3.2, critère 26 ; demande de l'utilisateur : des flaques réalistes, qui reflètent le ciel, les murs, les arbres et les lanternes, plus des taches de couleur).** Cause : sans éditeur Unity ni shader compilé, l'ancien « reflet » n'était qu'une tache de ciel additive posée sur une eau sombre ; et le journal du 18/12 montre que `Particles/Multiply` n'existe pas dans le jeu (l'eau multiplicative n'a jamais servi). Nouveau fichier `MeteoFlaquesReflet.cs`, reflet planaire calculé sur le CPU avec les shaders intégrés :
  - **Caméra de reflet** `CsrMeteoFlaquesCamera`, désactivée, rendue à la main (`Camera.Render`) dans `Camera.onPreCull` de la caméra du jeu : miroir de la caméra du jeu par rapport au plan horizontal des flaques, projection oblique (`CalculateObliqueMatrix`, rien de ce qui est sous l'eau), `GL.invertCulling` pendant le rendu. Plan = hauteur de la flaque visible la plus proche du point visé, gardé tant qu'une de ses flaques reste à moins de 1,5 × cette distance + 4 blocs ; les flaques à une autre hauteur (plus de 0,1 d'écart) gardent le rendu de repli.
  - Texture `CsrMeteoFlaquesReflet` RGB565 (sans alpha), au quart de l'écran, 512 de large au plus, recréée si l'écran change de taille ; rendu Forward sans HDR, anticrénelage, post-traitement ni composant de la caméra du jeu ; ombres coupées (`QualitySettings.shadowDistance = 0`), une seule lumière par pixel (`pixelLightCount = 1`) et LOD plus grossiers (`lodBias` × 0,5) le temps du rendu, puis remis (comme `GL.invertCulling`, remis à sa valeur précédente). Couches : celles de la caméra du jeu moins l'interface (UI) et les couches de physique et de sélection des unités (UnitPhysics, UnitsPicking), reconnues à leur nom, liste écrite au journal ; les Bricktrons restent visibles dans le reflet (voulu : « garde le reflet des Bricktrons, c'est bien ») ; pluie, neige, éclaboussures et anneaux (`MeteoGouttes`), traces de pas (`MeteoTraces`) et flaques masquées pendant le rendu (rendus gardés en cache, pas de `GetComponent` à chaque rendu). Fond : la skybox si la caméra du jeu s'en sert, sinon la couleur du ciel (ciel ambiant mêlé à la brume).
  - **Cadence et budget** : une image sur deux, une sur trois si le rendu dépasse 3 ms ou si le jeu passe sous 30 images/s, une sur quatre au-delà de 5 ms ; rien quand aucune flaque n'est dans le champ (centre ou bord du halo ; maillage alors caché, pas d'image périmée) ou que la caméra est sous le plan. Le chronomètre ne mesure que le temps processeur : au-delà de 8 ms par rendu en moyenne pendant 10 s, ou si le jeu reste sous 25 images/s pendant 10 s reflet affiché, reflet coupé jusqu'au prochain niveau (rendu de repli). Bilan toutes les 5 min de temps réel.
  - **Maillage** `CsrMeteoFlaquesEau` : un seul `Mesh` dynamique (`MarkDynamic`, `Sprites/Default`, à défaut `Particles/Alpha Blended`, file 2990 : les anneaux de pluie passent dessus), `mainTexture` = la texture de reflet. Chaque flaque : centre + 3 anneaux de 28 sommets (eau à 0,6 du rayon, bord de l'eau, halo à 1,2), rayon bruité de façon fixe par flaque (3 harmoniques, × 0,86 à 1, tirées de sa case), étirée et tournée comme la silhouette du repli. UV = position à l'écran de la caméra du jeu au moment du rendu du reflet (miroir exactement au plan, seul le plan de coupe est 0,02 plus bas : UV justes quelle que soit la hauteur de la flaque ; recalculées à chaque rendu), avec une petite ondulation animée, plus forte sous la pluie. Couleur par sommet : Fresnel de 0,2 (vue plongeante) à 0,85 (vue rasante), × 0,7 sous une pluie forte ; l'eau garde 70 % de la teinte du sol hors reflet, teinte bleutée, × `OpaciteFlaques` × (0,65 à 1 selon l'humidité). Bord de l'eau : assombrissement seul (sol mouillé), halo transparent. La nuit, le reflet montre de lui-même le ciel sombre et les lanternes.
  - **Repli** (rendu par particules, simplifié : chemin multiplicatif retiré, créé seulement s'il sert) quand `[SolMouille] RefletsReels` est faux, en qualité basse, si la création échoue (shader, format de texture, exception) ou si le budget est dépassé ; et pour les flaques du plan tant que le reflet n'est pas affiché (avant le premier rendu, caméra sous le plan). Sans repli possible, le journal dit « aucun rendu possible ».
  - **Brouillard de guerre** (retour de la partie de test en mode invasion : le brouillard y est toujours présent, le reflet réel n'avait donc jamais tourné, journal « rendu prêt, repli par particules (brouillard de guerre : la caméra de reflet révélerait les zones cachées) »). La caméra de reflet n'a pas l'effet d'image du brouillard (`CameraCustomImageEffect` de `Camera.main`) : sans limite, elle révélerait les zones cachées. Le reflet n'est plus coupé mais **limité à 20 blocs** (`PorteeBrouillard`) autour de chaque flaque reflétée. `farClipPlane` ne convient pas : avec la projection oblique, le plan lointain est lié au plan de coupe et le long de l'eau il n'y a plus de limite. À la place, une **sphère cache** `CsrMeteoFlaquesCache` (maillage copié de la sphère primitive, facettes à l'intérieur du rayon donc plus prudente, même shader que l'eau, file 4000, test de profondeur sans écriture, couleur du fond) centrée sur la caméra miroir, de rayon d + 20 (d : plus petite distance caméra → bord d'une flaque posée, moins 2 blocs), allumée le temps du rendu seulement sur une couche de la caméra de reflet : un rayon reflété par une flaque à la distance d' ≥ d s'arrête à 20 blocs après l'eau au plus. Une flaque n'est posée dans le reflet que si **toute sa zone est vue** : `MeteoVision.Vu` sur le centre, 8 points à mi-portée et 8 points sur le cercle de rayon 20 + bord de la flaque (taille maximale, halo compris) + 2 blocs ; résultat gardé par flaque (`_fVuReflet`, échangé au retrait, faux à la création et au retour du brouillard), revu pour 8 flaques par passage (toutes en 0,5 s au plus avec 40 flaques), sans allocation ; les autres prennent le rendu de repli, et le plan des flaques n'est choisi que parmi les flaques admises. Pas de rendu si les flaques du passage ont été posées avant l'arrivée du brouillard ou si la sphère n'a pas pu être créée (alors repli avec le brouillard, raison au journal). Sans brouillard de guerre : rien ne change. Journal : « [Météo] flaques : brouillard de guerre : reflet limité à 20 blocs, flaques au bord de la vision en repli. » (et « plus de brouillard de guerre : reflet sans limite de portée. » s'il disparaît) ; le bilan des 5 min donne « en moyenne a flaque(s) en reflet et b en repli (brouillard de guerre : portée 20 blocs) ». Risque accepté : une flaque vue il y a moins de 0,5 s peut rester dans le reflet ; la portée de vision des Bricktrons n'est pas connue (si a reste à 0 au centre de la base, réduire `PorteeBrouillard`).
  - Mémoire : aucune allocation par image (tableaux réservés une fois pour 40 flaques, 3400 sommets) ; caméra, texture, maillage et matériau détruits à l'arrêt de la météo, au changement de scène, au repli et à la destruction du plugin. Placement, répartition et budget de rayons des flaques, `ToutSecher`, neige, `MeteoActive`, invité et brouillard de guerre (flaques hors de vue cachées) inchangés.
  - Nouveau réglage local `[SolMouille] RefletsReels` (vrai ; « Reflets réels des flaques » dans F1).
  - À observer : à la première flaque, une ligne « [Météo] flaques : rendu prêt, reflet réel L × H (RGB565, …) ; couches reflétées : … ; retirées : … » (ou « rendu prêt, repli par particules (raison) ») ; la liste des couches doit contenir le terrain, les blocs et la nature, et ne pas contenir l'interface. En jeu : le ciel et un mur proche apparaissent à l'envers dans une flaque, nets de près en vue rasante, presque invisibles en vue plongeante ; la nuit, une lanterne proche s'y reflète. Toutes les 5 min, « [Météo] flaques : reflet réel, n rendu(s) en 5 min, x ms de temps processeur en moyenne (y au plus), une image sur k … » : x sous 3 ms attendu. Comparer les images/s avec `RefletsReels` vrai puis faux. Points incertains : orientation de l'image (reflet à l'envers ou décalé), shaders du jeu en Forward (blocs ou terrain noirs ou absents dans le reflet), fond du ciel (skybox ou couleur unie).

## Logistique 0.1.1 — brouettes vidées au stockage, échelles en hauteur, moins de mémoire

- Retour joueur : « les bricktrons ne déchargent jamais les brouettes ». Cause : la brouette, copie de palette, n'est presque jamais « pleine » au sens du jeu ; l'ouvrier prenait un seul objet (`Transaction.Take`) en espérant que le choix de rangement le fasse pousser la brouette (état Retour), mais `BestRecepteurToStoreInventory` est aussi appelée pour **évaluer** des goals (CleanUpGoal, StorableGoal, ateliers…), plusieurs fois par image, et chaque évaluation remettait l'état à zéro.
- Seul le vrai rangement (`StoreNode` → `BestRecepteurToStoreInventory`, repéré par une profondeur d'appel remise à zéro à chaque image) change maintenant l'état de la brouette ; une évaluation ne fait que la proposer comme destination.
- Vidage piloté par l'hôte (`TenterVidage` / `TickVidage`) : une brouette posée qui atteint le seuil (nouveau réglage `[Brouette] SeuilVidage`, 12 par défaut ; 0 = seulement quand le jeu la juge pleine) ou reste 20 s sans dépôt est confiée à son ouvrier dès qu'il est libre à côté, sinon (après 30 s) à un ouvrier sans travail, mains vides, le plus proche. Il va la chercher, la pousse jusqu'au stockage le plus proche qui a de la place (`Knowledge.ClosestStorageWithRoomFor`, sinon recherche du plugin), la gare à côté et la décharge charge par charge (voir « Retours du 13/12 »). Le vidage ne dépose jamais le contenu au sol. Le propriétaire de la brouette n'est choisi que s'il est vraiment libre (projet inactif), comme un autre ouvrier : il n'est plus détourné de son travail. Vidage interrompu (échelle, escalier, action) : l'ouvrier reprend son travail, nouvel essai plus tard. Une brouette chargée sans personne (partie rechargée) est vidée par un ouvrier libre proche, au lieu d'un dépôt au sol au bout de 5 min.
- Suivi des brouettes plus léger : collider du stockage visé gardé en cache dans la brouette, contenu compté une fois par brouette et par passage ; une exception sur une brouette est journalisée (au plus 10 fois) sans arrêter le suivi des autres.
- Journal : un plafond par type de message (avant, un seul compteur, vite épuisé, masquait les lignes de vidage et de déplacement). Le patch de `BaseVoxelTransform` vise le bon type (avertissement HarmonyX corrigé).
- À observer : brouette remplie à 12 objets, lignes de vidage dans `LogOutput.log`, ouvrier qui la pousse au stockage puis la vide ; brouette rechargée pleine avec une sauvegarde ; plus d'avertissement HarmonyX sur `BaseVoxelTransform`.
- **Échelles et choix de tâches de l'IA** : `SourceEchelle.Paires` donne les paires pied → haut des colonnes au plugin IA (`LiensRegions`), qui réunit les régions des deux bouts : l'IA peut choisir une tâche en haut d'une colonne d'échelles. À observer : ligne `[Liens] régions de l'IA : …` (compte aussi les liens d'échelle).
### Retours du 13/12

- **Un archer poussait une brouette.** Cause : le propriétaire n'était jamais revu après un changement de métier. `PlusOuvrier` (appelé dans le suivi des brouettes, l'ordre « déplacer », le vidage et le déchargement) pose la brouette sur place et la libère dès que son pousseur n'est plus ouvrier. Journal : « [Brouette] X n'est plus ouvrier (…) : brouette posée sur place et libérée (n objet(s) dedans). »
- **Le chantier de brouette reçoit ses matériaux mais ne donne jamais de brouette.** Cause probable (hypothèse, à confirmer par le journal) : le récepteur du plan acceptait un seul type de ressource à la fois (`Recepteur.AcceptMultipleResourceType` faux) ; après la première planche, sa capacité se réduisait aux planches, le rondin n'était jamais compté et `IsFull()` restait faux, donc `Blueprint.OnReceivedNewItem` ne lançait jamais `MorphToObject`. Le plan (et l'abri) acceptent maintenant plusieurs types ; un plan posé avec l'ancien modèle est corrigé à la réception. Postfix sur `OnReceivedNewItem` (hôte) : « chantier de brouette : n/4 matériau(x) » ; si les 4 matériaux sont là sans que le jeu le juge plein, transformation forcée (avertissement « …transformation forcée. », garde de 5 s). `MorphToObject` est suivi : « brouette construite à (x, y, z). », ou une erreur s'il échoue.
- **Le déchargement ne se voyait pas** (le contenu passait d'un coup dans le stockage). L'ouvrier pousse la brouette jusqu'au stockage, la **gare à côté** (son, geste de dépôt ; nouvel état `Dechargement`), puis fait des allers-retours : il prend une charge dans la brouette (jusqu'à 16 objets, dans la limite de ses mains et de la place du stockage ; geste et son de ramassage) et la range dans le stockage par l'ordre du jeu « ranger dans » (`DirectOrderProject.AddGoDropInto`). Jusqu'à 4 types d'objets différents sont essayés pour trouver un stockage. Sans stockage, nouvel essai après un délai croissant (15 s, 30 s… jusqu'à 3 min) au lieu d'un échec compté. Journal : « gare la brouette près de X et la décharge (n objets) », « prend n objet(s)… (k restent) », « a déchargé la brouette : n objet(s) en k voyage(s), t s. ». Le choix de rangement n'envoie plus un ouvrier ranger dans la brouette qu'il est en train de vider.
- **Brouettes poussées dans les escaliers.** La détection d'escalier lit maintenant le type de bloc (`Voxel.GetBlockInfo`, noms contenant Stair, Ramp ou Escalier ; « type de bloc escalier reconnu : … » à la première rencontre) sous le pousseur et sur sa case suivante, au lieu d'un rayon. Le pousseur gare la brouette **avant la première marche** (et non plus au milieu de l'escalier) sans vider son contenu par terre. Les chemins des pousseurs évitent les cases d'escalier (postfix sur `SearchPathRequest.BranchEvaluator.CanCross`, appliqué seulement aux recherches d'un Bricktron qui pousse une brouette : « chemin d'un pousseur : case d'escalier X évitée. »). Si la destination n'est accessible que par un escalier, la brouette est posée quand il s'arrête et il continue sans elle. Les recherches de « re-chemin » (`DestinationRepathSearch`) ne sont pas couvertes.
- **Échelles en hauteur : Bricktrons bloqués** (colonne x=528 z=602, échelles y140–149, journal « pas de sol au-dessus du mur » puis « pas de case praticable au pied »). Une colonne sans dessus de mur derrière son sommet (mur pas encore monté, ou plus bas que la colonne) n'avait aucun lien. Maintenant, **lien partiel** entre le pied le plus bas trouvé et le dessus de mur le plus haut trouvé derrière un des segments (« colonne … reliée EN PARTIE, pied … → … »). Les lignes de refus disent pourquoi une case n'est pas praticable (case pleine, pas de sol plein dessous, pas de nœud de chemin, nœud vide, obstacle). Chaque colonne est journalisée quand son état change (et plus seulement la première fois), et le bilan « n colonne(s) reliée(s), dont p en partie, s sans lien (k échelle(s) construite(s)) » à chaque changement du nombre d'échelles ou de colonnes. La relance des inactifs de l'IA ne touche pas un Bricktron qui grimpe (seulement les inactifs disponibles).
- **Freezes : le tas grossit d'environ 1 Go par segment d'échelle.** Le balayage des colonnes allouait à chaque passage (toutes les 2 s) : chaînes « x;z;mur » découpées et relues, lambda, tableaux, dictionnaires neufs, textes de diagnostic reconstruits même quand ils étaient déjà journalisés. Il ne crée plus rien en régime établi : clés numériques, collections réutilisées, textes construits seulement quand un état change, et il ne tourne plus que si une échelle a changé (`Echelle.Version`) ou si une colonne est incomplète, sinon toutes les 10 s. Aussi allégés : `Echelle.Markers` (plus de copie en liste), escalade accélérée (`IsClimbing` par délégué au lieu de `Traverse` à chaque image, nettoyage sans lambda), démolition des échelles (collections réutilisées, champ `commited` lu directement), départ de montée (`PositionNext` lu directement). Rien ne prouve que ces allocations expliquent à elles seules 1 Go : des **mesures** sont journalisées au-delà de 20 ms ou 4 Mo pour le balayage des colonnes, `Echelle.SetCells` et le marquage des cases à refaire (« [Échelle] mesure : … »), plus la mémoire 3 s après chaque mise à jour des chemins par le jeu (au-delà de 16 Mo ou si le ramasse-miettes est passé) et un avertissement si les liens changent 4 fois en moins d'une minute (colonnes instables : le jeu reconstruirait les chemins sans arrêt).
- **Relecture (échecs de vidage).** Avant, aucun échec n'était compté (le dépôt au sol de dernier recours était du code mort) et un stockage inatteignable (en haut d'un escalier) relançait le même trajet toutes les 20 s, sans fin. Sont maintenant comptés : ouvrier jamais arrivé à la brouette (90 s), stockage jamais atteint (150 s), brouette posée en chemin pendant le vidage (escalier, échelle, blocage), charge jamais rangée, ouvrier jamais revenu, aucun objet prenable. Délai croissant 20, 40, 80, 160 s ; deux échecs de suite vers le même stockage le retiennent **inaccessible 5 min** (« X retenu inaccessible avec une brouette pendant 300 s (2 échecs) : un autre stockage sera choisi. ») ; au 5e échec de suite, **abandon propre** : brouette laissée garée et pleine, ouvrier libéré, nouvel essai dans 5 min (avertissement « vidage abandonné après 5 échecs de suite… »). Une simple libération (métier changé, ouvrier parti) ne compte pas. Les lignes « vidage échoué (…), échec n/5 : nouvel essai dans d s. » et « déchargement arrêté (…) … (échec n/5) » donnent le compte.
- **Relecture (divers).** La prise d'une charge parcourt tous les objets de la brouette et s'arrête à 16 objets pris (avant, seuls les 16 premiers étaient regardés : 0 objet pris et relance). Le propriétaire indisponible n'est plus testé à chaque image pendant 30 s (toutes les 0,5 s ; Animator gardé par ouvrier, plus de `ToLowerInvariant`). Un ouvrier qui porte une charge de la brouette et change de métier la remet dans la brouette. La présence du pousseur en cours de recherche de chemin est remise à zéro à chaque image (une exception dans `Work` la laissait fixée). Le refus des cases d'escalier reste limité au niveau de détail 0 (un nœud grossier couvre une région entière). La garde des transformations forcées est purgée. Les liens d'échelle sont comparés aussi sur le point d'escalade (`climbX`/`climbZ`). Les avertissements « [Échelle] mesure » sont limités à un par minute (le suivant dit combien ont été tus). Champs morts `videVerif`/`videAvant` retirés.
- À observer (13/12) : un ouvrier qui pousse une brouette puis devient archer la pose et la lâche ; un chantier de brouette avec ses 4 matériaux donne une brouette (lignes « chantier de brouette » puis « brouette construite ») ; le déchargement se voit (brouette garée, allers-retours) ; aucune brouette dans un escalier, garée avant la première marche ; la colonne x=528 z=602 donne un lien (complet ou « EN PARTIE ») et les Bricktrons montent ; lignes « [Échelle] mesure » pendant la construction d'une colonne (et leur absence), avec la mémoire dans le rapport Diag ; stockage en haut d'un escalier : « retenu inaccessible », puis un autre stockage ou l'abandon propre, sans boucle sans fin ni contenu au sol.

### Partie du 13/12, analyse du journal (deuxième passe)

- **Esope coincé 150 s dans l'escalier avec sa brouette** (« 0,02 m/s (100 s de poussée) », puis « stockage trop long à atteindre »), même chose pour Zenya et Francisco dans l'escalier en colimaçon (552-553, 137-147, 593). Causes : dans `OnStairs`, la case suivante n'était lue que **hors** d'une marche, et sur une marche seul un dénivelé de 0,15 depuis le palier déclenchait la pose : un pousseur arrêté sur la première marche n'était jamais garé ; `TickVidage` n'avait aucun arrêt sur immobilité (seulement le délai de 150 s). Le refus de `CanCross` ne porte que sur le niveau de détail 0 : un chemin grossier (nœuds `IsFull` de LOD supérieur, acceptés sans test de présence par le jeu) peut passer par l'escalier, et quand le chemin fin refuse les marches le pousseur reste sur place. Refuser aussi les nœuds grossiers couperait toute une région (2^n cases) et les chemins sans escalier qui la traversent : non fait, c'est l'arrêt sur immobilité qui rattrape ce cas.
- `OnStairs` : la case suivante est lue même sur une marche ; un pousseur sur une case d'escalier pose sa brouette s'il monte ou descend (0,15), si la case suivante est une marche, ou s'il est immobile depuis 0,5 s, quel que soit le dénivelé ; le palier et le chemin mémorisé ne sont plus mis à jour sur une marche. Journal : « laisse sa brouette sur la première marche / dans l'escalier / avant la première marche (case …, dessous …) ».
- Vidage : pousseur immobile 4 s **sur ou devant une marche** (un premier nouvel ordre de marche est donné à 2 s, puis toutes les 4 s), escalier ou échelle sur le chemin → `GarerEtDecharger` : le stockage est retenu « sans brouette » **dès ce premier abandon** (5 min, liste à part `_sansBrouette`), la brouette est garée au dernier palier (au pied de l'échelle, pas à la hauteur où il est monté), et si le stockage est à moins de 40 m (distance 3D, hauteur comprise) l'ouvrier la **décharge à la main** depuis là (charges portées par l'ordre du jeu, qui peut monter l'escalier : le déchargement à la main ignore cette liste) ; plus loin, échec compté et brouette laissée garée, pleine. Immobile ailleurs (foule, long calcul de chemin) : pas de garage, relances puis délai de 150 s comme avant (sinon le stockage serait banni 5 min pour toute la colonie à tort). Journal : « X retenu inaccessible avec une brouette pendant 300 s (…) : déchargement à la main seulement », « gare la brouette (…) et la décharge à la main vers X (d m, n objets) ».
- `PoserPres` (fin de vidage, pose en chemin, arrivée au stockage) : jamais sur une case d'escalier, ni dans un mur, ni au-dessus du vide (`PlaceLibre` : case non pleine, sol plein dessous, pas de marche) ; autre côté, sinon dernier palier, sinon dernier point plat du chemin, tourné dans le sens de la marche (« est sur une marche / n'a pas de place libre à côté de lui : brouette posée … »). Garage au pied d'un escalier : le chemin mémorisé est souvent vide (vidé à chaque pose), le recul tout droit de 2,5 m est donc vérifié de même, sinon 1,5 puis 0,5 m, sinon `PoserPres`. Après une escalade de terrain, le palier n'est repris que hors d'une marche.
- Diagnostic : pousseur immobile plus de 3 s, ou brouette garée en chemin → position, état, blocs sous ses pieds et stockage visé, toutes les 10 s au plus (« immobile depuis n s avec sa brouette (…) en x, y, z : case …, dessous … », 40 lignes au plus pour la session). Détection de l'escalade et de l'échelle sans allocation à chaque image (Animator gardé, liste de clips réutilisée, champ `Locomotion` gardé). Les cases d'escalier évitées ne sont plus détaillées 5 fois puis tues : un résumé toutes les 2 min (« chemins des pousseurs : n case(s) d'escalier évitée(s) en 2 min (par exemple …) »).
- **Erreur au chargement sur le coût de l'abri et de la brouette** (« [Brouette] coût : Object reference not set… », « coût de la brouette : … »). Cause : la ligne 0.1.1 `rec.AcceptMultipleResourceType = true` sur un **modèle** (plan cloné, jamais activé) : le setter écrit le champ puis recalcule les capacités (`RegenerateDescriptionsWithExclusions`), qui lève une NullReferenceException. Le coût était sans doute déjà en place (champ écrit avant l'exception) ; manquaient la ligne de journal du coût et un chargement sans erreur. Le champ sérialisé `_acceptMultipleResouceType` (sic) est maintenant écrit directement (`AccepteMelange`, aussi dans `RestyleBarrow`), recopié par `Instantiate` dans chaque chantier.
- **Échelles : colonne 545,139,599 reliée puis déliée 72 fois.** Cause : `TerrainPathNode.ObstacleCount` compte aussi les Bricktrons de passage ; celui qui arrivait en haut coupait le lien. Le test du nœud est remplacé : les présences ne comptent plus ; un volume « obstacle » de `VolumeRegistry` compte s'il n'est pas traversable (même règle que `BuildGoalFinder.PresenceTest` : une porte ouverte derrière le haut de l'échelle ne coupe pas le lien) ; **règle ajoutée** : rochers et minerais de `NatureRegistry` refusent la case. **Colonne 528,140,602 → 528,149,602 jamais reliée** : le pied est trouvé (528,138,602 ; le premier refus « pas de sol plein dessous » était passager), mais le mur derrière le haut de l'échelle est plein de y-1 à y+3 (« PPPPP ») : il dépasse l'échelle d'au moins 3 blocs, il n'y a pas de dessus où sortir. Pas de changement de règle (une sortie sur le côté demanderait un autre mouvement d'escalade) ; la ligne du journal le dit au joueur : « allonger l'échelle jusqu'au sommet du mur… ».
- Journal : « menu en roue : … → non » (×47) n'est plus écrit, seuls les tests réussis (30 au plus) ; après « vidage abandonné après 5 échecs », plus de ligne trompeuse « vidage échoué (…), échec 0/5 : nouvel essai dans 300 s ».
- À observer : un pousseur qui arrive à un escalier gare sa brouette au pied, jamais sur une marche, et ne reste plus immobile des minutes (lignes « immobile depuis … » au plus quelques-unes) ; vidage vers un stockage en haut d'un escalier : « retenu inaccessible … déchargement à la main seulement » puis allers-retours à la main ; lignes « [Brouette] coût : … → … » et « coût de la brouette : … → … » sans avertissement, abri à 4 planches + 2 fer et brouette à 3 planches + 1 rondin dans le menu de construction ; colonne 545,139,599 qui ne change plus d'état quand un Bricktron y passe ; plus de « Hover: Palette → non ».

## Magique 0.1.1 — ateliers validés, autel de cristal et portail en arche

- Retour joueur : « des structures ne se valident pas à la fin de la construction (atelier de magie et atelier pour les bombes) ». Cause : pour un plan (`Blueprint`) ou un chantier (`BuildGoal`), la capacité du récepteur **est** le coût de construction, et `Blueprint.OnReceivedNewItem` ne transforme le plan que si `IsFull()` (toutes les quantités à 0). `Capacites` ajoutait « BlueCrystal → n » à tout contenant qui accepte le soufre, plans compris : un atelier qui coûte du soufre attendait n cristaux bleus pour toujours.
- Les plans et chantiers sont exclus de l'ajout. Les plans déjà touchés sont réparés en jeu, 10 s après leur première vue : le cristal bleu / purifié est retiré du coût s'il n'est pas dans le modèle de la fabrique ; sur l'hôte, les cristaux bleus ou purifiés **déjà livrés** hors coût sont sortis du contenu et posés au sol près du plan (`ClasseMoi.Move`, puis `Recepteur.ResetDescriptions`), sinon le plan ne pouvait jamais être « plein » ; un plan complet est ensuite revérifié (`OnReceivedNewItem`) pour qu'il se transforme enfin. Le plan n'est marqué réparé que si la réparation a abouti : sinon nouvel essai toutes les 10 s (6 au plus, puis un avertissement ; un client attend l'hôte). Si le plan n'est pas encore plein, le journal donne ce qui reste à livrer. Les plans de démolition sont ignorés.
- `Cristaux` : le patch de `BlockInfoGenerator` vise le type du bon espace de noms (avertissement HarmonyX corrigé).
- À observer : ligne `[Capacités] plan réparé : …` sur une sauvegarde avec un atelier bloqué (cristaux posés au sol à côté, « reste à livrer » si incomplet), puis l'atelier qui devient un bâtiment ; un nouvel atelier de magie ou des bombes se valide normalement ; les palettes et stockages acceptent toujours le cristal bleu.

### Fournaise magique : autel de cristal (fiche docs/design/fournaise-magique-autel.md)
- Retour joueur : « on voit les lingots en cours de fabrication alors que ce sont des cristaux, et la structure n'a rien de magique ». **Cause** : la fournaise magique n'était qu'une fournaise teintée en bleu, avec feu et ronflement de fournaise.
- **Changement** : l'objet et le plan sont redessinés à l'exécution en autel (socle et anneau de pierre, 4 piliers inclinés, cristal central en rotation, bassin). Le feu et sa boucle sonore sont coupés par deux préfixes sur `FurnaceEffects.StartBurning/StopBurning`, limités aux objets porteurs de `FournaiseAutelAnim` : la fournaise normale ne change pas. Chaque article de la file apparaît comme un cristal dans le bassin (6 au plus, faction alliée seulement). Le cristal en cours grandit et prend la teinte du produit selon `burnUntil` ; un éclat marque la fin d'un article ; une lumière bleue pulse pendant la fabrication. Nouveaux réglages F1 « Apparence magique » : `FournaiseAutel`, `FournaiseLumiere` (avant 0.1.1 : fournaise teintée, sans lumière).
- **Après relecture** : le réglage `FournaiseAutel` est figé à la première lecture (au démarrage) et sert à l'objet comme à chaque plan refait : avant, le plan relisait le réglage et pouvait différer de l'objet (prend effet au prochain lancement du jeu). Un `try` et une ligne `Patch OK` par préfixe ; le feu n'est coupé que si les deux sont posés. L'éclat ne part plus que pour un cristal produit (baisse de la file à la fin `burnUntil` d'un cycle) : plus d'éclat sur une commande annulée ni quand la fournaise cesse d'être alliée ; sur un client (pas de `burnUntil`), plus d'éclat.
- **À observer** : `[Fournaise magique] apparence figée pour cette session : …`, `Patch OK : fournaise magique, StartBurning …` et `… StopBurning …`, `[Fournaise magique] autel construit sur …`. Plus de son de feu sur la fournaise magique ; les cristaux du bassin suivent la file, avec un éclat à chaque cristal produit et aucun quand on annule une commande.

- Retour joueur : « quand elle produit il y a juste une lueur bleutée, il faudrait ajouter un peu plus de magie avec des lucioles ». **Changement** (`FournaiseAutelAnim`) : pendant la fabrication, des lucioles (copies nettoyées de `PortailArche.NouvelleLuciole`, sans comportement) montent en spirale du fond de la cuvette vers le cristal central, et leur traînée est relancée à chaque tour ; un flux d'étincelles (`ApparenceMagique.Eclat` « CsrFlux », 10 à 30 par seconde selon l'avancement) est aspiré des cristaux bruts et de la cuvette vers le cristal ; le cristal tourne plus vite (30 à 90 °/s) et la lumière pulse plus fort ; à chaque cristal produit, gerbe de 24 étincelles et éclair de lumière. Rien hors fabrication, rien hors champ. Nouveau réglage `Apparence magique / FournaiseLucioles` (6, de 0 à 12 ; 0 = sans lucioles ; avant 0.1.1 : aucune).

### Portail : arche de pierre, voile et lucioles (fiche docs/design/portail-magique.md)
- Retour joueur : « il faudrait une structure plus impressionnante et magique », avec les lucioles et le bruit d'apparition d'un Bricktron pour la téléportation. **Cause** : le portail était un bloc teinté, sans effet lisible au passage.
- **Changement** : arche de pierre de 3 cases de haut (socles, montants, 9 voussoirs) avec 5 cristaux encastrés, voile translucide qui défile, cristal fantôme, lumière et lucioles d'ambiance (`PortailLucioles`, 0 à 12). Le volume reçoit la case (0,2,0) (occupe la case, fait obstacle) et le BoxCollider passe à 3 cases de haut. Au passage d'un Bricktron : nuée de lucioles aspirée au départ, gerbe à l'arrivée, son `Bricktron_Spawn`. Les nuées sont mises en réserve (16 × 12) avec un délai de 0,3 s par portail (0,5 s pour le son). Effets sur l'hôte seulement. Les lucioles reprennent `Environment.BricktronFirefly` dépouillé de tout composant autre que rendu, particules et lumière (pour éviter toute apparition de Bricktron), avec un repli en ParticleSystem créé en code. Réglages : `PortailArche`, `PortailEffetsPassage`, `PortailLumiere`, `PortailLucioles` (avant 0.1.1 : bloc teinté, effet BreakBlueCrystal).
- **Après relecture** : `PortailArche` est figé à la création de l'objet et réutilisé pour chaque plan refait (plan et objet avaient pu différer, case (0,2,0) sur le plan seulement) ; il décide aussi du volume, donc même valeur pour tous les joueurs en multijoueur (dit dans F1 et le README). La case (0,2,0) reçoit un masque explicite `occupy | obstacle` (+ `fantome` si le volume en porte, c'est-à-dire sur le plan) au lieu d'une copie de la case (0,1,0). Lucioles : particules gardées forcées en lecture automatique et en boucle, repli si rien de visible (aucun ParticleSystem qui émet ni MeshRenderer), traînées et particules effacées au recyclage (plus de trait entre l'ancienne et la nouvelle position). Le voile ne défile que sur sa propre matière `CsrVoile`, jamais sur la matière partagée du cristal.
- **À observer** : `[Portail] apparence figée pour cette session : …`, `[Portail] case (0,2,0) de « … » : masque de (0,1,0) = …, masque ajouté = …`, `[Portail] arche de pierre construite … case (0,2,0) : ajoutée`, `[Portail] lucioles : modèle … retirés : … ; gardés : N ParticleSystem (…), M MeshRenderer visible(s), T TrailRenderer` (ou `… : repli`). Les lucioles d'ambiance et des nuées doivent être visibles, sans traînée parasite ; aucun Bricktron ne doit apparaître après de nombreux passages ; rien ne doit se construire dans la case au-dessus d'un portail ; le cristal des palettes et des filons ne doit pas « couler ».

### Journal : lignes trompeuses ou vides corrigées
- `Exclude` était écrit dans le journal avant la création de l'objet visé ; le produit purifié était décrit (`DescribeProduct`) avant d'exister ; la recherche de la surcharge `RepresentativeOf` s'arrêtait sur le type de base (on passe à `IsInstanceOfType`) ; l'identifiant de recette est maintenant écrit en `.Info` ; l'avertissement de `TypeByName` sur `IDigGoalResourceSetting` est supprimé (`typeof`).
- **À observer** : plus d'avertissement ni de ligne vide de ces origines dans LogOutput.log.

### Retours de la deuxième partie : portails inachevés, pierre orange, icônes, recette illisible
- Retour joueur : « les Bricktrons ne terminent pas les portails ». **Cause** : la case (0,2,0) ajoutée au plan recevait `obstacle | occupy | fantome` (38), une case pleine dans un plan qui n'a que des cases fantômes (`BuildGoal` lit `volume.GetCases(VProperty.fantome)`). **Changement** : le plan reçoit `fantome` seul, l'objet `occupy | obstacle` ; un plan déjà posé avec l'ancien masque (sauvegarde, modèle d'une version précédente) est réparé à son activation par le composant `PortailPlanVerif` (bits `occupy | obstacle` retirés par `VolumeDataComponent.RemoveVPropertiesAt`). Suivi de la construction : postfix sur `Blueprint.OnReceivedNewItem` et `Blueprint.MorphToObject`, filtrés par `PortailPlanVerif` ; bilan des chantiers de portail une fois par minute au plus (`PortailSuivi.Tick`, liste des plans actifs sans `FindObjectsOfType`), une ligne par plan dont l'état a changé : chantier, objectifs, ouvriers, contenu reçu, reste à livrer.
- Retour joueur : « le socle et l'anneau de l'autel sont orange vif avec un motif rayonnant ». **Cause** : la pierre copiait la première matière texturée du modèle, pour la fournaise « Furnace_GlowShadow » (émissive, lueur du foyer). **Changement** : matière `CsrPierre` (remplacé plus bas par la pierre du jeu) propre (Legacy Shaders/Diffuse, texture de pierre générée, non émissive) ; les matières du modèle ne servent plus qu'au journal.
- Retour joueur : « les icônes de la fournaise magique et du portail dans le menu de construction montrent encore la fournaise et la statue de chevalier ». **Changement** : icônes dessinées par code qui suivent l'apparence figée de la session : autel de pierre grise au cristal bleu flottant (`FournaiseAutel` vrai), arche de pierre grise au voile bleu et cristaux sur la voûte (`PortailArche` vrai) ; ancienne apparence → anciennes icônes (fournaise teintée, arche en bois). Pas de rendu 3D du modèle (jugé trop risqué en Unity 5.6 sans caméra dédiée).
- Retour joueur : « on ne comprend pas la recette ni le coût », et il n'existait que 4 cristaux purifiés dans la partie. **Cause** : le jeu n'affiche aucun coût de construction, et le menu de construction n'a pas d'infobulle. **Changement** : infobulle au survol des boutons « Portail » et « Fournaise magique » du menu de construction : description, coût lu sur le plan (`CsrCoutPlan("CsrPortail")` en C#, capacité du récepteur du modèle de plan, affichée par `Panel_CsrCout.lua` avec le panneau Recipe du jeu, texte de repli sinon) et, pour la fournaise, la recette du cristal purifié. Superpositions : `GameMenu` bloc 3 (`h.CsrTooltip`), `SidebarFloatingMenu` (survol des boutons), `Meta_Structure` blocs 3 et 4, articles `Structure_CsrPortail` / `Structure_CsrFournaiseMagique` / `Panel_CsrCout`. Retirée un temps parce qu'on la croyait responsable du blocage des panneaux Structures / Blocs (« je ne peux plus ouvrir les panneaux de constructions et structures et blocs ») : son retrait n'a rien changé, la vraie cause (coroutine de fin d'image du jeu arrêtée par une exception au chargement) est corrigée dans l'IA 0.41.1 (« actions de fin d'image protégées »), et l'infobulle est remise. Ligne de journal : `[Fournaise magique] infobulle : coût de Blueprints.CsrPortail = PurifiedBlueCrystal ×2, StoneBlock ×2`.
- Lucioles : la clé `Environment.BricktronFirefly` est cherchée parmi plusieurs noms (`Firefly`, `MinitronFirefly`…), puis parmi les clés de la fabrique contenant « fire » ; le repli en ParticleSystem est gardé, et le journal dit ce qui a été trouvé.
- Demande de l'utilisateur : « vérifier si les portails de téléportation fonctionnent, comment ça se passe si j'en mets 3 ». **Fonctionnement** : toutes les entrées sont reliées entre elles (3 portails = 6 liens, A↔B, A↔C, B↔C, coût de 30 chacun, soit 3 pas de 10) ; le calcul de chemin choisit le portail de départ et d'arrivée qui raccourcit le trajet, sans enchaîner deux portails. **Cause d'une panne trouvée en relisant** : le jeu recrée les nœuds de chemin autour de toute case modifiée (`TestPathfinding.RebuildLod0` fait `new TerrainPathNode`). Le lien posé depuis un portail lointain gardait l'ancien nœud, vidé : après une construction, un minage ou un bloc posé à côté d'un portail, les autres portails ne menaient plus vers lui. **Changement** : toutes les 2 s, `Portail.VerifierLiens` contrôle chaque lien au niveau le plus fin et aux niveaux grossiers (`ParentNode` / `PathLodNode.Siblings`, utilisés pour les longs trajets). S'il en trouve un périmé, il refait les entrées de tous les portails d'un coup (une seule reconstruction où les nouveaux nœuds se relient entre eux ; entrée par entrée, elles se périmeraient l'une l'autre sans fin), au plus une fois toutes les 10 s. Le réseau est aussi journalisé quand il compte moins de 2 entrées (avant : rien), avec la raison d'un portail sans entrée. `PositionNext` est lu directement (avant : `Traverse`). Lignes : `[Portail] réseau : N portail(s), M entrée(s) praticable(s) …`, `[Portail] lien (x,y,z) → (x,y,z) périmé (terrain refait près d'un portail) : entrées des N portails refaites (k fois depuis le début).`, `[Portail] <Bricktron> passe de … à … (n passage(s) depuis le début).`
- Portail jamais terminé (retour partie 3, cause dans `Fabrique.DescSet` de l'IA 0.41.1 : coût faussé à 16 cristaux purifiés). Un plan chargé déjà complet ne reçoit plus rien, et `Blueprint.OnReceivedNewItem` n'était jamais rappelé. Le bilan par minute des plans de portail le relance sur l'hôte (`IsFull` et non vide, hors plans de démolition) : `[Portail] plan en (x,y,z) : complet (« … » sur « … ») sans avoir été transformé : transformation relancée.`
- **Nouvelles lignes de journal** : `Patch OK : Blueprint.OnReceivedNewItem (suivi des plans de portail)` et `… MorphToObject …` ; `[Portail] plan « … » réparé : case (0,2,0) … → … (ancien masque d'une version précédente)` ; `[Portail] plan en (x,y,z) : matériau reçu, contenu « … »`, `… transformé en objet « … »`, `[Portail] plan en (x,y,z) : <état>.` (une fois par minute au plus) ; `[Apparence magique] matière de pierre : « CsrPierre » (remplacé plus bas par la pierre du jeu) …` ; `[Icônes] menu de construction : icône dessinée « autel de cristal (fournaise magique) »` / `« arche de pierre (portail) »`.
- **Après relecture** : version minimale de l'IA alignée sur 0.41.1 partout (`BepInDependency` de Magique et de Logistique, README de publication, comme les manifests) ; lignes « matériau reçu » plafonnées à 50 pour la partie ; le bilan par minute oublie les plans disparus ; `AjouterCaseHaute` décide plan / objet selon l'appelant (plus d'après les cases du volume, case haute comprise), avec un avertissement si les cases d'origine (y < 2) disent l'inverse ; une image après une réparation d'ancien plan, le registre des volumes (`VolumeRegistry`) est relu sur la case haute : s'il garde `occupy | obstacle` de ce plan, la réparation est refaite et le volume réenregistré (`Unregister` / `Register`). Lignes : `[Portail] plan « … » : registre des volumes vérifié, case … sans occupy ni obstacle de ce plan.` ou `… réparation refaite et volume réenregistré : case libérée.`
- **À observer** : un portail posé se termine (ligne « transformé en objet ») ; le socle de l'autel est gris ; les deux icônes du menu montrent l'autel et l'arche de pierre; les panneaux Constructions, Structures et Blocs s'ouvrent ; aucun bouton en double dans le menu ; lucioles visibles.

### Fournaise magique : roue du clic droit maintenu
- Retour joueur : la roue de la fournaise magique proposait le fer et le verre. **Cause** : la fournaise magique est une copie de `Furnace`, avec le même `PieMenuTag` « Furnace » ; la roue lisait donc `MENU Furnace` (lingots de fer, verre).
- **Changement** (`FournaiseRoue.cs`) : la fournaise magique reçoit l'étiquette `CsrAutelMagique` (postfix sur `UISelectable.CheckTag` et sur le survol `Menu.<TestHover>m__0`) ; nouveau `MENU CsrAutelMagique` dans les superpositions (bouton `Crafting_CsrProduireCristal` « Cristal purifié », Arrêter), branches `Else: CsrAutelMagique` dans `PieMenu` et textes EN/FR dans `language.csv` ; la commande `Event_Crafting_CsrProduireCristal` est ajoutée à `Instructions` (postfix sur `Batire_Crafting`) et appelle `Instructions.ProduceRecipe` avec la recette du cristal purifié. La fournaise normale garde sa roue.
- **À observer** : `Patch OK : UISelectable.CheckTag (roue de la fournaise magique)`, `… Menu.TestHover …`, `… Instructions.Batire_Crafting …`, `[Fournaise magique] roue : bouton « Event_Crafting_CsrProduireCristal » enregistré`, puis au clic `[Fournaise magique] roue : ordre « produire du cristal purifié » envoyé` ; la roue de la fournaise magique ne montre plus le fer ni le verre, et le bouton lance bien la purification (y compris chez un invité : à vérifier, l'hôte doit accepter la recette).

### Portail : ordre « traverser » (fiche docs/design/portail-ordre.md)
- Demande joueur : pouvoir envoyer des Bricktrons de l'autre côté d'un portail d'un simple ordre. **Avant** : un ordre « aller » sur un portail les faisait s'arrêter à côté ; seul le calcul de chemin empruntait les portails, quand il y trouvait un raccourci.
- **Diagnostic (IL de firstpass)** : `DirectOrderProject.AddMoveToGoal`, `AddMoveToVolumeGoal` et `AddSmartTransferGoal` tournent sur la machine qui clique (son « aller », `AssignToIdle`) puis envoient `UNetProjectCmd.CallCmdAdd…`. Chez l'hôte, on ne voit donc que ses propres ordres ; ceux d'un invité arrivent par la commande réseau. D'où **hôte seulement** : chez un invité, l'ordre du jeu est gardé (une ligne de journal le dit).
- **Changement** (`PortailOrdre.cs`) : préfixes sur ces trois méthodes ; la cible est le portail (objet, ou case de l'arche jusqu'à 2 cases au-dessus de la base). Les ordres de l'image (un par Bricktron sélectionné) sont regroupés et décidés à l'image suivante : une seule autre destination → départ direct (réglage `PortailMenuToujours`, faux par défaut) ; sinon petit menu IMGUI près du curseur : destinations triées par distance (9 au plus), « n — à d blocs, direction vue de la caméra, plus haut / plus bas de h », « Aller au portail sans le traverser », « Annuler (Échap) » ; touches 1-9, Échap, clic droit ou clic hors du menu pour fermer ; le portail survolé brille et son cristal tourne vite (arche de pierre seulement). Pendant le menu, les cartes souris et clavier Rewired actives sont coupées et rendues exactement, une fois les touches relâchées (3 s au plus, tout de suite si le composant disparaît). Les Bricktrons marchent vers l'entrée du portail par l'ordre « aller » du jeu, sont suivis toutes les 0,2 s, traversent comme au passage automatique (`Portail.Traverser`, mêmes effets) puis reçoivent un petit ordre de dégagement vers une case libre autour de l'entrée d'arrivée (pour ne pas boucher le portail). Tout autre ordre du joueur annule le voyage ; abandon (avec message) si immobile 10 s ou après 180 s ; portail d'arrivée détruit → « Le portail choisi n'existe plus. ». Messages : « Ce portail n'a pas de case libre devant lui. », « Ce portail n'est relié à aucun autre. ». Nouvelle section F1 « Portails » : `PortailOrdreTraverser` (vrai ; faux = jeu d'origine) et `PortailMenuToujours` (faux).
- **Écarts à la fiche** : Maj + clic (mise en file) n'est pas géré : la traversée remplace l'ordre en cours (une ligne de journal le dit) ; le clavier est coupé aussi pendant le menu (Échap ouvrirait le menu pause et 1-9 les groupes), donc pas de caméra au clavier pendant le choix ; pas de traversée pour un invité, même avec une seule destination (critère 17 partiel) ; mise en valeur limitée à l'arche de pierre ; noms de portails non gérés (décision : numéro et distance).
- **À observer** : `[Portail] ordre « traverser » : AddMoveToGoal(…) ; AddMoveToVolumeGoal(…) ; AddSmartTransferGoal(…) ; Labor.SendOrder ok ; blocage souris Rewired ok.` puis `Patch OK : ordre « traverser » des portails …` ; au clic `[Portail] ordre (diagnostic) : <méthode> appelée hôte pour …` (dit quelle méthode le jeu utilise pour un clic sur un portail) ; `… une seule destination … vont traverser` ou `… menu ouvert, k destination(s)` ; `… destination n°i … choisie` ; `[Portail] ordre : X arrive au portail … et traverse vers …` ; **À SIGNALER** : `… replacé par la locomotion après la traversée`, `blocage souris Rewired ABSENT`. En jeu : aucun clic ni touche ne passe au jeu sous le menu, la souris et le clavier refonctionnent toujours après fermeture, les Bricktrons ne restent pas sur la case d'arrivée.

### Retours de la troisième partie : ordre de portail sans effet, roue « Traverser », trajets autonomes
- Journal : `Patch Menu.TestHover : Null method`. **Cause** : `UISelectable.Assembly.GetType("Menu")` rend null (la classe `Menu` du Livre n'est pas dans cette assemblée). **Correctif** (`FournaiseRoue.TypeMenu`) : recherche de `Menu` (avec `TestHover`) dans toutes les assemblées, comme la brouette ; patch facultatif (sans lui, la roue passe par `UISelectable.CheckTag` seul, ligne d'information).
- Retour joueur : « je ne vois pas l'ordre pour utiliser un portail même en clic droit, et quand je clique sur le portail avec un bricktron il s'arrête devant » ; « Se déplacer vers » près de l'autre portail fonctionne (le calcul de chemin passe par le lien). **Cause** : le clic simple ne passe pas par `DirectOrderProject.AddMoveTo*` (qui ne sert qu'aux boutons de la roue) mais par `UNetContextualCmd.CallCmdBatchedContextualAction…` → chez l'hôte `ContextualAction` → `ContextualActor.Prepare` (`BuilderActor.ToGameComponent` choisit `Move.MoveToVolume` : arrêt devant le volume) → `ContextualActor.SendOrder`. Les préfixes de 0.1.1 ne voyaient donc jamais ce clic, et ne journalisaient que pour une cible portail.
- **Changement** (`PortailOrdre.cs`) : postfix sur `ContextualActor.Prepare` (retient l'acteur et le portail visé), préfixe sur `ContextualActor.SendOrder` (le clic d'un portail par l'hôte est intercepté), préfixe sur les `CallCmdBatchedContextualAction*` (reconnaît les clics de cette machine ; ceux d'un invité gardent l'ordre du jeu, une ligne le dit). Les préfixes `DirectOrderProject` ne font plus que noter (diagnostic) : « Se déplacer vers » sur un portail garde l'ordre du jeu. Le départ (`Partir`) envoie chaque Bricktron par l'ordre « aller » du jeu vers une case libre autour de l'**entrée du portail d'arrivée** : le calcul de chemin passe lui-même par le lien (fonctionne aussi chez un invité) ; repli hôte seulement (marche vers l'entrée puis téléportation) s'il n'y a aucune case libre.
- **Roue du clic droit maintenu** (`PortailRoue.cs`, nouvelles superpositions) : le portail reçoit l'étiquette `CsrPortail` (postfix sur `UISelectable.CheckTag`) ; `MENU CsrPortail` (Traverser le portail, Casser, Se tourner vers, Se déplacer vers), branche `Else: CsrPortail` dans `MENU Bricktron`, bouton `CsrPortailTraverser` (`Event_CsrPortail_Traverser`, icône de « Se déplacer vers »), textes EN/FR. La commande est ajoutée à `Instructions` (quand `Action_MoveTo` y figure) : une destination → départ direct, plusieurs → menu IMGUI ; messages « Sélectionnez des Bricktrons pour traverser le portail. » et « Ce portail n'est relié à aucun autre (il en faut 2). ».
- Retour joueur : les Bricktrons n'empruntent jamais un portail d'eux-mêmes pendant leurs tâches. **Cause** (code décompilé) : l'IA du jeu ne choisit que des objets de la même région que le Bricktron (`Knowledge.RegionsOf`), régions calculées par un parcours du graphe de chemin à plusieurs niveaux qui ne voit presque jamais les liens ajoutés aux nœuds fins (voir AI 0.41.1, `LiensRegions`). **Changement** : `Portail.Source.Paires` donne les paires entrée → entrée reliée au plugin IA, qui réunit les régions des deux côtés. Diagnostic : `[Portail] trajet autonome (i/12) : X passe par le portail A → B pour sa tâche (projet)` (dernier ordre du Bricktron qui ne vient pas du joueur), puis `[Portail] trajets autonomes : n passage(s) décidé(s) par l'IA…` toutes les 5 min s'il y en a de nouveaux.
- **À observer** : `Patch OK : Menu.TestHover (…)` (ou la ligne d'information) ; `Patch OK : ContextualActor.Prepare / SendOrder (…)`, `Patch OK : UNetContextualCmd.CallCmdBatchedContextualAction… (n méthode(s)…)` ; au clic sur un portail `[Portail] clic d'ordre (diagnostic i/12) : … = PORTAIL en (x,y,z), clic de cette machine` puis `[Portail] ordre : N Bricktron(s) envoyé(s) près de l'entrée (x,y,z) (chemin par le portail)` ; roue : `[Portail] roue : bouton « Event_CsrPortail_Traverser » enregistré`, puis `[Portail] roue : « Traverser le portail » : …` ; tâches : `[Liens] régions de l'IA : n lien(s) de chemin, k réunion(s)…` puis des lignes `[Portail] trajet autonome`. Construction : `[Liens] chantiers (i/12) : X cherche des blocs à poser de l'autre côté d'un lien A → B (projet …)` (AI 0.41.1, `LiensChantiers`). **Limite** : pour les ressources, les stockages et les autres cibles, la distance reste à vol d'oiseau (pas de coût du détour par le portail) ; seuls les chantiers suivent l'ordre du parcours, détour compris.

### Retours de la quatrième partie : portail sans traversée, pierre du jeu
- Retour joueur : « le portail fonctionne pas bien, ils ne traversent pas seuls et même en sélectionnant un numéro de portail ça ne fonctionne pas » ; « Se déplacer vers » près de l'autre portail fonctionne. **Constat** (journal et code décompilé) : l'ordre envoyé par le plugin est le même que celui d'un clic sur le terrain (`DirectOrderProject.AddMoveToGoal` → `Order.Move.RunToward`) ; le joueur n'a jamais cliqué « Traverser le portail » mais « Se déplacer vers » de la roue (`AddMoveToVolumeGoal`, non intercepté : le Bricktron s'arrêtait devant l'arche) et le clic simple. Ce qui manquait : un suivi des Bricktrons envoyés et une traversée garantie quand le chemin par le lien n'est pas suivi.
- **Changement** (`PortailOrdre.cs`) : « Se déplacer vers » de la roue sur un portail est intercepté comme le clic simple (réglage `PortailOrdreTraverser`, sinon l'ordre du jeu est gardé et une ligne le dit). Sur l'hôte, chaque Bricktron envoyé est suivi : il marche vers une case libre près de l'entrée de l'autre portail (chemin par le lien) ; s'il arrive près de cette entrée, la traversée est comptée ; s'il reste immobile 4 s hors de l'entrée, ou 90 s sans traverser, **repli** : marche vers l'entrée de départ puis téléportation par `Portail.Traverser` ; posé sur l'entrée sans téléportation par le lien, la traversée est commandée. Les ordres du plugin n'annulent plus le suivi (`SendOrder` n'annule que les ordres du joueur). Un invité garde la marche simple (hôte seulement).
- **À observer** : `[Portail] « Se déplacer vers » de la roue … (traversée)` ; `[Portail] ordre : N Bricktron(s) envoyé(s) près de l'entrée … (chemin par le portail, suivis : repli automatique si pas de traversée)` ; pour les 12 premiers Bricktrons, `[Portail] suivi 1 s / 3 s / 6 s : … à d de l'entrée A, à d de l'entrée B, en marche / immobile depuis n s, case suivante …, projet …` ; puis `… a traversé par le chemin du portail (…)`, ou `… chemin par le lien non suivi (immobile 4 s), repli : marche vers l'entrée … puis téléportation (repli n° N)`, ou `… est sur l'entrée … sans téléportation par le lien : traversée commandée`. Le Bricktron doit finir de l'autre côté dans tous les cas.
- Retour joueur : « il faudrait appliquer la même texture que la pierre du jeu sur le portail et la fournaise magique ». **Changement** (`ApparenceMagique.Pierre`) : la pierre de l'arche et de l'autel prend la matière des blocs de pierre du jeu, lue à l'exécution comme le fait le jeu pour les blocs posés (`Factory.Peek(Blocks/Stone_Brick).GetComponent<MeshRenderer>().sharedMaterial`, puis `Stone_DoubleBrick`, `Stone_Column_Middle`, `Stone_Arch`) ; matière partagée, jamais modifiée, aucun fichier ajouté au dépôt. Les UV de chaque face du maillage sont ramenés dans la zone UV qu'utilise le bloc (`Maillage.ZoneUv`, une répétition au plus par face) pour ne pas déborder sur une autre case si la texture est un atlas. Repli, si aucun bloc n'est trouvé : l'ancienne texture générée `CsrPierre`. Cristaux, voile, lumière et plan fantôme inchangés.
- **À observer** : `[Apparence magique] matière de pierre : trouvée, celle du bloc « Blocks/Stone_Brick » : « … », shader « … », texture « … », zone UV du bloc (…) → (…)` (ou `texture entière`), sinon l'avertissement `… repli sur la texture générée « CsrPierre » … bloc de pierre du jeu introuvable (…)`. En jeu : l'arche et l'autel ressemblent aux blocs de pierre posés (même grain, même teinte, pas de couleurs d'une autre case, pas de bandes étirées) ; le plan fantôme reste bleu translucide.
- Retour joueur : « il faudrait aussi intégrer le menu des portails dans la DA du jeu ». **Choix** de cette partie : garder une fenêtre IMGUI (la roue du jeu semblait trop rigide), dessinée avec les ressources de l'interface du jeu ; elle a été remplacée dès la partie suivante par un sous-menu de la vraie roue (voir plus bas). **Ce qui en reste** (`PortailMenuStyle.cs`) : le bandeau de messages de `PortailOrdre` prend la police la plus utilisée par les textes uGUI du jeu (`UnityEngine.UI.Text`, hors Arial) et, comme fond, le sprite 9-tranches le plus fréquent des `Image` du jeu qui ne sont pas le graphisme d'un `Selectable`, dessiné en 9 morceaux (marche aussi dans un atlas ; sprites intégrés d'Unity exclus). Sans sprite trouvé, le fond est noir à 90 %, comme l'infobulle du jeu (`Tooltip.Show`). Le code de l'ancienne fenêtre (sons, sprite et couleurs de bouton, survol) a été retiré à la relecture. Aucun fichier ajouté.
- **À observer** : au premier bandeau affiché, la ligne `[Portail] bandeau de messages : présentation aux couleurs du jeu (le choix de destination est dans la roue) ; police « … » (n texte(s) du jeu), fond « … » (n image(s), bords …).` Les éléments manquants y sont nommés (police de l'IMGUI, fond noir de l'infobulle). En jeu : le bandeau a la police et le cadre des panneaux du jeu, texte lisible, sans sprite étiré ni déformé.

### Retours de la cinquième partie : traversée autonome des portails, choix de destination dans la roue
- Retour joueur : « ils ont du mal à passer tout seul au portail quand meme ». **Cause** (`Portail.TryTeleport`) : la traversée n'était déclenchée que si le Bricktron occupait la case d'entrée **et** si `Locomotion4.PositionNext` était une entrée reliée. Or `PositionNext` est le nœud qui suit le nœud visé : au moment où le Bricktron atteint l'entrée, il désigne déjà la case située après la sortie (ou rien), si bien que le test échouait le plus souvent ; le Bricktron restait devant l'arche ou faisait demi-tour. Les régions de l'IA ne sont pas en cause.
- **Changement** (`Portail.cs`) : le déclenchement lit les nœuds du chemin suivi (`PathIterator` : nœuds et indice courant) et part dans deux cas : « lien suivi par le jeu » (le nœud courant ou un nœud proche du chemin est l'entrée et le suivant une sortie reliée) et « proximité + chemin vers l'autre côté » (Bricktron à moins d'une case de l'entrée, et une sortie reliée plus loin sur son chemin). Délai de 3 s par Bricktron après une traversée (pas d'aller-retour). Le suivi des ordres de `PortailOrdre` passe par ce même déclenchement ; son repli (téléportation forcée si le Bricktron reste devant l'entrée) ne sert plus qu'en dernier recours. Les échelles de Logistique (mêmes liens, sans téléportation) ne passent pas par ce code.
- Retour joueur : « le menu des portails n'est toujours pas dans la DA du jeu, ça se voit que c'est un menu en plus, je parlais du menu circulaire ». **Changement** (`PortailRoue.cs`, superpositions) : la fenêtre IMGUI est supprimée (ainsi que le blocage du clavier et de la souris par Rewired et le réglage `PortailMenuToujours`). Dans la roue du clic droit maintenu sur un portail, « Traverser le portail » reste un bouton direct si le portail ne mène qu'à un autre ; avec plusieurs destinations, c'est un sous-menu de la vraie roue du jeu : 8 emplacements fixes `CsrPortailDest1…8` (`Event_CsrPortail_DestK`, survol `Event_CsrPortail_SurvolK`), chacun caché (`Hole`) si la destination n'existe pas (`If: Condition_CsrPortail_DestK`). Le titre « Portail n°1 - 123 blocs » et l'infobulle (direction vue de la caméra, hauteur) sont écrits à l'ouverture de la roue par un postfix sur `PieContenu.GetButtonData` (texte préfixé `&&`, affiché tel quel par `I2Helper.TryGet`). Destinations numérotées de la plus proche à la plus lointaine. Le survol fait briller le portail d'arrivée, le clic envoie les Bricktrons sélectionnés (même départ et même suivi que le clic simple). Casser, Se tourner vers et Se déplacer vers restent dans la roue.
- Clic simple sur un portail à plusieurs destinations : départ vers la **plus proche** (la roue ne peut pas s'ouvrir sur un clic simple) ; un bandeau le dit une fois par partie (« Clic droit maintenu sur le portail pour choisir »). `PortailMenuStyle` ne sert plus qu'à ce bandeau de messages.
- **Limites** : 8 destinations au plus dans la roue (les suivantes ne sont pas proposées). Multijoueur : les boutons s'exécutent sur la machine qui clique ; chez un invité, seul l'ordre de marche part (téléportation et suivi par l'hôte, qui doit avoir le plugin) ; l'interception du clic simple reste hôte seulement.
- **À observer** : `Patch OK : PieContenu.GetButtonData (textes des destinations du portail dans la roue)` ; `[Portail] roue : boutons enregistrés : « Event_CsrPortail_Traverser », 8 destinations (…)` ; à l'ouverture du sous-menu, `[Portail] roue (n/10) : sous-menu « Traverser le portail » du portail en (x,y,z) : N destination(s) : « Portail n°1 - … blocs », …` ; au clic `[Portail] ordre : destination n°K (x, y, z, N blocs) choisie dans la roue pour n Bricktron(s) …` ; pour la traversée, `[Portail] passage (lien suivi par le jeu, k/15) : …` ou `[Portail] passage (proximité + chemin vers l'autre côté, k/15) : …`, et toutes les 5 min `[Portail] bilan 5 min : a traversée(s) autonome(s), o traversée(s) d'ordre, r repli(s) des ordres (…)`. En jeu : avec 3 portails, la roue montre « Traverser le portail » → 2 boutons « Portail n°1/2 - N blocs » aux couleurs du jeu, aucun bouton vide ; avec 2 portails, bouton direct ; les Bricktrons occupés à une tâche de l'autre côté passent l'arche sans s'arrêter devant ; les échelles marchent comme avant.

### Après relecture (portails validés en jeu le 13/12/2026, comportement inchangé sauf la recharge)
- `Portail.Traverser` pose aussi la recharge de 3 s du Bricktron traversé (comme `TryTeleport`) : après un repli forcé de `PortailOrdre`, `TryTeleport` ne peut plus le renvoyer aussitôt à son point de départ.
- `PortailSuivi.Tick` : un plan de portail complet non transformé reçoit au plus **6** relances de `Blueprint.OnReceivedNewItem` (une par minute) ; la ligne dit `(essai i/6)`, puis `dernier essai`.
- `PortailOrdre` : le type `UNetContextualCmd` est cherché d'abord par son nom court (le nom long ne résolvait pas : avertissement HarmonyX à chaque lancement) ; la table des sources d'ordre (`_sourceJoueur`) est purgée des Bricktrons détruits chaque minute, avec les recharges.
- `PortailMenuStyle` : code mort de l'ancienne fenêtre retiré (sons, sprite et couleurs de bouton, survol, couleur de texte) ; restent la police, le fond et le cadre du bandeau. Ligne de journal corrigée.
- Journal moins bavard : nouveau réglage `[Diagnostic] JournalDetaille` (false, jeu d'origine : sans objet) ; la hiérarchie des objets du portail et de la fournaise (`ApparenceMagique.Releve`, environ 90 lignes au démarrage) n'est écrite que s'il est vrai, et la coquille « hiérarchie de le portail » devient « hiérarchie du portail ». `CsrCoutPlan` ne journalise le coût qu'une fois par plan.
- **À observer** : plus d'avertissement HarmonyX sur `UNetContextualCmd` au lancement ; pas de lignes `[Apparence magique] hiérarchie …` avec le réglage par défaut ; une seule ligne `[Fournaise magique] infobulle : coût de Blueprints.CsrPortail = …` par plan ; un Bricktron replié qui traverse ne repart pas en sens inverse ; les portails se comportent comme lors de la validation.

## AI 0.41.1 — Bricktrons inactifs, choix de tâches et allocations

- Retours joueur : « Bricktrons inactifs, mauvais choix de tâches, freezes / lenteurs ».
- Relance des inactifs : délai propre à chaque Bricktron, doublé à chaque relance sans succès (plafond 120 s) et remis au réglage dès qu'il a travaillé ; les Bricktrons disparus sont oubliés (les dictionnaires ne grossissent plus sans fin).
- Ordre de construction : le « dernier bloc pris » était retenu par `BuildGoalProvider.ReactToAcceptedGoal`, appelé pour **chaque** bloc évalué ; la continuité suivait le dernier bloc examiné. Il est maintenant retenu à la fin de la sélection (`GoalSelector.GoalIsRejected` rend false). `Bloques` passe en priorité Last, après la livraison directe, pour voir la réponse finale.
- Chantiers : un chantier vide qui garde des ouvriers n'est plus supprimé (ils repassaient Inactif et le joueur perdait son affectation) ; seul l'hôte fait le ménage (chaque joueur envoyait sa commande).
- Allocations retirées des chemins fréquents : délégués au lieu de `MethodInfo.Invoke` (`Livraison`, `Trajets`), `NatureRegistry` pris dans `Brix.Engine.Nature` (l'ancien nom n'existait pas : avertissement HarmonyX), réflexion préparée une fois et compteurs autour de `CheckSnapToFloor` et de `PopOutOfGround` (qu'il appelle, et qui appelle aussi `PathBlockedAt`) au lieu d'une `StackTrace` à chaque chemin bloqué (`Arrets` : le diagnostic nomme `CheckSnapToFloor > PopOutOfGround` quand c'est lui ; dégagement inchangé), tampons réutilisés (`ProjectLabels`), icône ratée retentée après 10 s seulement (`Icones`), `Portage` sans `ToList()` ni texte construit quand il n'est pas journalisé. Code mort de la garde des matériaux (0.19.x) retiré.
- `LiensChemin` : une exception d'une source de liens n'est journalisée qu'une fois, avec sa trace ; le nombre de répétitions est donné toutes les 5 min. `Escaliers` : le rapport compte des épisodes (une paire Bricktron / allié bloquant) et non plus chaque image d'attente.
- `Minage` (journal du 13/12 : « Francisco ne va pas miner : il porte PurifiedBlueCrystal » ×8 de suite, puis plus rien pour les autres) : une ligne par Bricktron et par minute, 60 au plus pour la session (compteur non remis à zéro au chargement d'une partie).
- Retour joueur (partie 2) : erreurs `NullReferenceException` en série dans `Project.GetGoalCount` au survol des boutons d'objectifs. **Cause** : `Data_Project:GetSelectedGoalCount` appelle sans `pcall` `Project.GetGoalCount` sur un chantier sélectionné qui n'existe plus côté C# (chantier vide retiré, plan de portail transformé). **Changement** : finaliseur HarmonyX sur `Project.lua_GetGoalCount` (`Patch OK : Project.GetGoalCount (chantier disparu → 0 objectif au lieu d'une erreur)`) : l'exception devient « 0 objectif », aussi pour `UnityEngine.MissingReferenceException` (objet Unity détruit), journalisée 5 fois au plus (`[Noms] Project.GetGoalCount sur un chantier disparu (…) : 0 renvoyé au lieu de l'erreur`).
- Retour joueur (partie en invasion) : « je ne peux plus ouvrir les panneaux de constructions et structures et blocs », « bloqué dès le chargement », « j'ai un bâtir qui s'est créé mais le panneau est resté fermé ». **Cause** (suivi `[Panneaux]` du Diag) : le clic crée bien le chantier « Bâtir » (`UNetGroupe.CmdCreate`), et `UISelectable.OnStartClient` demande sa sélection par `Neo.Relais(() => UIGameSelector.AddToSelection(…))`, qui n'est jamais exécutée. `Brix.Engine.Neo.Relais(Action, string)` range l'action dans une file vidée par la coroutine `UpdateEndOfFrame`, **sans try/catch** : une seule exception arrête la coroutine pour toute la partie, et toutes les actions de fin d'image suivantes sont perdues (sélections, ouvertures de panneaux…). Au chargement, une `NullReferenceException` dans `ItemCounts.GetExistingResource` (relais de `ItemCounts.SetOrAddResource` qui lit `transform` sur un affichage déjà détruit) l'arrêtait (`output_log.txt`). **Changement** (`RelaisProtege`, toujours actif) : préfixe sur `Neo.Relais(Action, string)` qui enveloppe l'action dans un try/catch ; l'exception est journalisée (`[Relais] exception dans l'action de fin d'image « … »`, pile complète la 1re fois, puis à la 10e et à la 100e pour un même nom) et la coroutine continue. Ligne `Patch OK : Neo.Relais (actions de fin d'image protégées)`. La surcharge `Relais(Action, float, string)` passe par `Update()`, déjà protégé : non modifiée. La source de l'exception `ItemCounts` reste à identifier grâce à cette ligne.
- Retour joueur (partie 3) : « j'ai mis la priorité au max pour qu'ils finissent un portail et ils ne le font pas ». Le journal montrait un plan de portail qui demandait « cristal purifié -> 16 » (modèle : 2) et attendait encore 10 cristaux purifiés, absents de la partie. **Cause** : `Fabrique.DescSet` appelait `Description.Add(adjectif)`, qui range l'objet tel quel, sans copie (IL de `Description::Add`). Avec un adjectif statique du jeu (`Adjectif.purifiedBlueCrystal`, `plankBlock`, `iron`, `woodBlock`…), `Set(adjectif, n)` réglait la quantité de l'objet **partagé** par toutes les descriptions qui l'avaient reçu : coût du portail (2), place du produit de la fournaise (8), contenants de `Capacites`, coûts de la brouette et de son abri. Le dernier réglage s'imposait à tous, et les `Add` sur l'adjectif déjà présent doublaient la valeur. **Correctif** : `DescSet` insère une copie (`Adjectif.Clone`). Ligne d'avertissement unique `[Fabrique] Adjectif.Clone indisponible pour … : l'adjectif partagé est ajouté tel quel.` si la copie échoue.
- Retour joueur (portails) : les Bricktrons ne passent jamais d'eux-mêmes par un portail ou une échelle pendant leurs tâches, alors qu'un « Se déplacer vers » y passe. **Cause** : l'IA ne choisit que des objets de la région du Bricktron (`Knowledge.RegionsOf`, lu par `CanReach`, `ReacheableObjectsFromWithKey`, `ClosestStorageWithRoomFor`…). Ces régions sont recalculées en boucle par `KnowledgeDisjointRegionsFinder`, un parcours du graphe de chemin à plusieurs niveaux : dès qu'un nœud fin a un parent « plein », il monte au parent (`PathLodBuilder.PushOuterPaths`) sans lire les voisins du nœud fin, où `LiensChemin` ajoute ses liens. **Changement** (`LiensRegions.cs`, nouvelle méthode virtuelle `SourceLiens.Paires`) : postfix sur `PrepareVolumesStep` (relevé des nœuds des extrémités de liens, fin et parents pleins), sur `Accepter.Visit` (région qui atteint chaque extrémité) et préfixe sur `ResultStep` (réunion des régions des deux bouts par `UnionRegion.UnionWith`). Sans source de liens, rien n'est fait. Journal : `Patch OK : KnowledgeDisjointRegionsFinder (…)`, puis à chaque changement `[Liens] régions de l'IA : n lien(s) de chemin, k réunion(s) de régions[, m lien(s) dont un bout n'a aucune région connue].` Limite : distance à vol d'oiseau inchangée pour le choix des ressources et stockages.
- **Construire de l'autre côté d'un lien** (`LiensChantiers.cs`) : un bâtisseur cherche ses blocs avec `BuildGoalFinder`, parcours en largeur depuis sa position qui monte aux parents pleins comme celui des régions, et ne franchissait donc pas les liens. **Changement** : postfix sur `BuildGoalFinder.Accepter.Visit` ; quand le nœud visité contient le départ d'un lien (table de `LiensRegions`, refaite à chaque calcul des régions), le nœud d'arrivée est mis en file (`Searched.Add` + `Queue.Enqueue`), et le parcours continue de l'autre côté. Les chantiers trouvés gardent l'ordre du parcours : le détour par le lien compte pour eux. Si une zone de recherche est déjà fixée (±25 autour d'un bloc accepté, `ConstrainBounds`), un lien dont l'arrivée est hors zone n'est pas franchi. Table vide = sortie immédiate. Journal : `Patch OK : BuildGoalFinder (…)`, puis au plus 12 lignes `[Liens] chantiers (i/12) : X cherche des blocs à poser de l'autre côté d'un lien A → B (projet …)` et un bilan toutes les 5 min. À observer : un projet de construction posé uniquement de l'autre côté d'un portail ou en haut d'une échelle doit être construit sans ordre du joueur.
- **Régions et liens : diagnostic** (`LiensRegions.cs`, retour « 8 liens, 0 réunion ») : 0 réunion ne voulait pas dire un échec, mais que les deux bouts de chaque lien étaient **déjà dans la même région** (le parcours du jeu traverse le lien par les nœuds fins près de l'arche) : la région n'est alors pas ce qui empêche les Bricktrons de passer. Le résumé distingue maintenant les causes (`[Liens] régions de l'IA : N lien(s) de chemin : F réunion(s) faite(s) par le plugin, D lien(s) déjà dans une même région, S … aucune région, K … pas de nœud de chemin`), lit aussi la table `_nodeRegions` du parcours pour les bouts qui n'avaient pas de région, et donne une ligne par lien et par cause (`[Liens] région du lien X → Y : …`, 24 au plus par session). Nouveau patch `Knowledge.SignalOutOfReach` (diagnostic seul) : quand un chemin échoue, le jeu raye l'objet visé et ses voisins pour ce Bricktron (`KnowledgeExcluder`) ; si des liens existent, une ligne `[Liens] exclusion de l'IA (n/12) : chemin échoué de A vers « B » … ; lien le plus proche …` le dit (12 au plus).
- Logistique et Magique dépendent de `KiwiSavage-CastleStoryRework_AI-0.41.1` dans leur manifest (minimum `BepInDependency` : 0.41.1, comme le manifest).
- Après relecture : `RelaisProtege` reste toujours actif, sans réglage (le jeu d'origine se bloque sans lui) ; la ligne `Patch OK : Neo.Relais …` le dit. `LiensChemin.Erreur` ouvre sa fenêtre de 5 min à la première erreur (elle partait de 0 : la première erreur survenue après 5 min de jeu vidait aussitôt le compteur).
- À observer : Bricktrons inactifs relancés de moins en moins souvent s'ils échouent, puis au travail ; `Patch OK : ordre de construction (dernier accès, continuité sur le bloc retenu)` et rapport `[Ordre]` ; chantier vidé de ses plans qui garde ses ouvriers ; dégagement des Bricktrons coincés ; plus d'avertissement HarmonyX (`GoalIsRejected`, `CheckSnapToFloor`, `NatureRegistry`) ; journal de portage toujours présent ; moins de gels pendant une grosse construction.

## Perf 0.9.1 — surveillance de la réserve Lua et travail après GC seulement

- `Allocate(int[])` (tableaux Lua) est aussi surveillé (`AllocateArrayPrefix`, sans tableau d'arguments) ; la réserve est doublée jusqu'à couvrir le besoin (`VerifierReserve`). Une erreur est journalisée : avant, un `catch` vide coupait la surveillance sans rien dire.
- Le nettoyage de démarrage est de nouveau sauté à chaque chargement de partie (prefix sur `GameLoader.LoadNewGameFromGameParams`), et plus seulement au premier.
- Le relevé « Marge libre » et le nettoyage des références faibles ne tournent qu'après un GC naturel (`GC.CollectionCount(0)` a changé) et quand le délai est écoulé ; le nettoyage est chronométré et journalisé s'il retire des références ou dépasse 20 ms. Miniature de sauvegarde : `RenderTexture` temporaire toujours libérée et `RenderTexture.active` restaurée, même sur exception.
- À observer : `Patch OK` d'`Allocate(int[])` et de `LoadNewGameFromGameParams` ; nettoyage de démarrage sauté au 2e chargement ; lignes « Marge libre » seulement après un GC ; durées du nettoyage des références faibles.

## Diag 0.14.1 — touches réglables et mesures plus légères

- Touches dans une section `[Touches]` : panneau F10, recensement F11, comptage par type F8, nettoyage Lua **sans touche par défaut** (c'était F12 seule, trop proche du rapport Ctrl+F12). Les anciennes clés `[Diagnostic] TouchePanneau` / `ToucheRecensement` (seules réglables avant) sont reprises une fois : lues dans les entrées orphelines du `ConfigFile` (`OrphanedEntries`, par réflexion), reportées dans `[Touches]` si elles différaient de F10/F11 et que la nouvelle clé est au défaut, puis retirées du fichier (ligne `Touches : ancien réglage repris`).
- Nouveau réglage `[Diagnostic] DetailConstructionMenus` (false) : la cinquantaine de patchs de mesure des menus (fonctions chaudes, Instantiate) n'est posée que s'il est vrai ; `HotFinalizer` sort tout de suite hors d'un menu.
- Moins d'allocations : `object __0` au lieu de `object[] __args` (signaux, temps Lua), textes du panneau refaits toutes les 0,5 s, `useGUILayout = false`. Doublon `LuaMenuComponent|Load` retiré. Les types imbriqués du chargement qui ne sont pas des énumérateurs sont sautés (avertissement HarmonyX sur `<StartLua>c__AnonStorey10` corrigé).
- Erreurs Lua : le jeu avale les `InterpreterException` de MoonSharp ; `LuaErreurs` les journalise (message, emplacement, pile Lua), de même que celles reçues par `LuaExceptionCatcher`, avec un plafond. Une exception levée par un menu est journalisée par le finaliseur de `MenuTiming`.
- Suivi `[Panneaux]` (300 lignes au plus) : chemin d'ouverture des panneaux Structures / Blocs, du bouton Lua (`lua_structuresPanelButtonPressed`, `lua_bricksPanelButtonPressed`) à `InputModeController.Update` / `StructuresModeButtonPressed` / `BricksModeButtonPressed` / `SetCurrentMode`, `UNetGroupe.CallCmdCreate` / `CmdCreate`, `UISelectable.OnStartClient` (sélection à l'apparition, créateur = joueur local ou non, sélectionnable) et `UIGameSelector.AddToSelection` / `Select` : ligne `Panneaux Structures/Blocs : 11 point(s) de suivi.` C'est lui qui a trouvé le blocage corrigé dans l'IA 0.41.1.
- Après relecture : le suivi `[Panneaux]` regardait `InputModeController.Update` à chaque image et allouait (deux lectures par champ) ; il n'est plus posé que si le nouveau réglage `[Diagnostic] SuiviPanneauxConstruction` est vrai (false par défaut, jeu d'origine : sans objet ; `RelaisProtege` de l'IA a corrigé le blocage), et chaque champ est lu une fois par image. `LuaErreurs` teste son plafond de 60 avant de construire la moindre chaîne. Ligne de journal : `Panneaux Structures/Blocs : suivi désactivé (SuiviPanneauxConstruction).`
- Non modifié : la description de la touche du rapport (`mods/Commun/Rapport.cs`) mentionne encore « Éviter F12 seule (nettoyage Lua du mod Diag) », devenu inutile mais sans danger.
- À observer : F10, F11, F8 fonctionnent ; une touche changée en 0.14.0 est conservée et l'ancienne clé disparaît du .cfg ; F12 seule ne fait rien ; Ctrl+F12 crée le rapport ; lignes `[Menu]` sans détail ; plus d'avertissement HarmonyX sur `AnonStorey`.

## AI 0.41.0 / Logistique 0.1.0 / Magique 0.1.0 — l'IA découpée en trois plugins

- Demande de l'utilisateur : séparer le contenu ajouté de l'IA. **IA** (`fr.kiwisavage.castlestoryrework.ai`) garde l'IA des Bricktrons, les outils communs et le moteur des fichiers du jeu en mémoire ; seule, elle laisse le contenu du jeu d'origine (ni échelle, ni brouette, ni cristal bleu). **Logistique** (`fr.kiwisavage.castlestoryrework.logistique`) : échelles, demi-échelles, brouette et son abri. **Magique** (`fr.kiwisavage.castlestoryrework.magique`) : cristal bleu (filons, ennemis violets, tri des carrières et tunnels, bouton des palettes, icônes), fournaise magique, cristal purifié, portails, palettes lumineuses, capacités. Les deux nouveaux dépendent de l'IA (`BepInDependency`, dépendance Thunderstore `KiwiSavage-CastleStoryRework_AI-0.41.0`) ; l'IA ne les référence pas. Aucun code en double, identifiants `Csr…` et réseau inchangés (les sauvegardes et parties en réseau restent compatibles si les trois plugins sont installés).
- Points d'extension ajoutés dans l'IA : `LiensChemin` (sources de liens de chemin `SourceLiens` : échelles, ordre 20 ; portails, ordre 10), `Icones.Enregistrer/Get`, `Portage.MainsVides` / `AjouterObjetTenu`, `Minage.Bruts`, `Fabrique` (outils de clonage, `BoisRepris`, `PreparerBois`, `Tick`), `Superpositions.Enregistrer(assemblage, mod, ordre)` et `Superpositions.Sauter`, `Migration.Reprendre`.
- Fichiers du jeu en mémoire : un `remplacements.txt` par plugin (IA 14 blocs, Logistique 8, Magique 18), appliqués dans l'ordre IA → Logistique → Magique, tout ou rien par plugin et par fichier (journal `Patch Lua OK [mod] …` / `Patch Lua ÉCHEC [mod] …`). Nouvelles directives `@DEJA <texte>` (bloc sauté si le texte est déjà là : copie du jeu patchée à l'ancienne) et `@TOUS` (remplace toutes les occurrences). Le plan AbriBrouettes et les deux infobulles « garder le cristal bleu » suivent leur plugin. Le réglage IA « Fichiers du jeu (en memoire) / Actives » vaut pour les trois. `outils\Generer-Superpositions.py` ne génère plus : il vérifie les quatre combinaisons (IA, IA+Logistique, IA+Magique, les trois), la stabilité, et compare le résultat des trois avec `work/` (identique ; les deux `language.csv` ont les mêmes lignes dans un autre ordre).
- Réglages : les sections [Echelle] (Activer, CasesTraversables, VitesseEscalade) et [Cristaux] (CristauxBleus, PortailCristauxPurifies, PortailBlocsDePierre, CristauxParPurification, NiveauEnnemiCristal, Lueur, Profondeur, Seuil) quittent l'IA. Au premier lancement de Logistique / Magique, les valeurs différentes du défaut sont reprises une fois de `fr.kiwisavage.castlestoryrework.ai.cfg` (lignes `Migration : réglage repris de l'IA : [S] K = v`, marqueur `[Migration] ReglagesReprisDepuisIA`).
- Changements de comportement voulus : `Brouette.Tick` et les ticks magiques ne dépendent plus de [Echelle] Activer (ils tournaient avant dans `EchelleChemin.Update`) ; le cristal purifié tenu en main est vérifié toutes les secondes (`PortagePurifie.Tick`) au lieu d'à chaque portage.
- Publication : paquets `CastleStoryRework_Logistique` et `CastleStoryRework_Magique` (manifest, README, CHANGELOG, icônes), `Construire-Paquets.ps1 -Mod Logistique,Magique` (compile l'IA d'abord, vérifie la dépendance à la version de l'IA), tags `logistique-v…` / `magique-v…` dans le workflow, modèles de tickets. Icône de l'IA : un engrenage (l'échelle passe à Logistique).
- Correctifs de relecture (même version) :
  - `Logistique` et `Magique` exigent l'IA **0.41.0 minimum** (`BepInDependency(…, "0.41.0")`) : une IA 0.40.x contient encore ce contenu, d'où des identifiants `Csr` en double.
  - Les recherches de composants entre plugins (brouette ↔ palette de cristaux) passent par `Fabrique.TypeEntrePlugins(nomComplet)` (type résolu une fois par `AccessTools.TypeByName`, mis en cache, null si le plugin manque) et `GetComponent(Type)` ; `Fabrique.AParentAvecComposant` prend un `Type`.
  - IA mise à jour seule : au `Start()` (Chainloader terminé), avertissement si `fr.kiwisavage.castlestoryrework.logistique` ou `.magique` manque (« les échelles et brouettes / les cristaux, la fournaise magique et les portails des sauvegardes ne seront pas chargés »). Même phrase dans le README et le CHANGELOG de publication de l'IA, avec la note sur les anciennes sections `[Echelle]` et `[Cristaux]` restées sans effet dans `….ai.cfg`.
  - `Superpositions.Enregistrer(asm, mod, ordre, journal)` : les lignes `Patch Lua OK/ÉCHEC [mod]`, `fichier ajouté en mémoire` et `plan installé` sont écrites dans la source de journal du plugin concerné.
  - Échelle : le matériau bois commun `Fabrique.Bois` est réutilisé à chaque reconstruction au lieu d'en recréer un.
  - `PortagePurifie` : le plafond de 600 essais ne compte que les essais où la fabrique `RawResources` existe (plus d'abandon pendant le menu).
  - Magique, `PieMenu_Menus.txt` bloc 1 (`@TOUS`, « Hole » retiré) : `@DEJA Button: ExclusionBlueCrystal` (texte absent de l'original, ajouté par le bloc 2 du même plugin) ; résultat identique, vérifié par `Generer-Superpositions.py`.
  - À observer en plus : avec l'IA seule, deux lignes `[Warning:Castle Story Rework - IA] Plugin Logistique absent…` / `Plugin Magique absent…` ; avec les trois, aucune ; les lignes `Patch Lua … [Logistique]` portent la source `Castle Story Rework - Logistique` (idem Magique).
- À tester : IA seule (aucun menu d'échelle, de brouette ni de cristal, aucune erreur `Patch Lua ÉCHEC`) ; IA + Logistique ; IA + Magique ; les trois ; la sauvegarde de test avec brouette, échelles, fournaise et cristal purifié (chargement, montée aux échelles, brouette poussée et vidée, fournaise, portail) ; lignes `Migration` au premier lancement seulement.

## AI 0.40.1 — « Fichiers du jeu (en memoire) / Actives = false » ne publie plus rien pour les Lua modifiés

- Test E1-visuel du 2026-12-12, avec Actives = false : plantage (`mono_gc_out_of_memory` dans une coroutine de menu Lua, juste après `sandbox/ui.lua:67`, probablement pendant la construction du `GameMenu.lua` d'origine). Le lien n'est pas prouvé, mais le C# publiait encore dans le Lua des éléments qui n'ont de sens qu'avec les blocs modifiés.
- Avec Actives = false, sont maintenant sautés (une ligne `[…] non publié(e) : Fichiers du jeu (en memoire) / Actives = false` par élément) : la recette n° 100 et la ressource n° 100 de la fournaise magique dans le Lua (patch de `LuaCrafting.Register` non posé : ni `Recipe/Resource.CsrCristalPurifie`, ni `CsrRecipeCristal`, `CsrResourceCristal`, `CsrOperableType`). Le mappage C# de `MapLua` (tables `_luaRecipeToRecipeInfo`, `_recipeInfoToLuaRecipe`, `_luaResourceToResource`, `_adjectiveToLuaResource`) reste fait comme en 0.40.0 : `LuaCrafting.ToLuaResource` / `ToLuaRecipe` lisent par indexeur, et une sauvegarde avec du cristal purifié en stock ou la recette 100 en file lèverait sinon `KeyNotFoundException` à chaque `GetContent` ; le patch de `Project.RegisterClass` (`CsrSpeedLabel`, `CsrLadderIcon`, `CsrIcon`, `Project.CsrSummary`) ; la commande `Event_CsrBrouette_Deplacer` ; les commandes `Event_Stockpile_Exclude_BlueCrystal` / `_PurifiedBlueCrystal`. La copie du plan de l'abri était déjà sautée.
- Gardés : les structures et objets créés à l'exécution (échelle et demi-échelle, portail, fournaise magique, abri et brouette, objet « cristal purifié », son représentant, la recette C# et son mappage C#). Ils ne sont dans aucun menu sans `Meta_Structure` modifié, mais une sauvegarde qui en contient doit se charger : `GameObjectSerializer.CreateGameObjects` désérialise tous les objets d'un bloc, une clé de fabrique inconnue ferait perdre toute la sauvegarde. Ctrl + clic sur une brouette (déplacement) reste disponible. Avec Actives = true, rien ne change.
- Description du réglage mise à jour (redémarrage nécessaire).
- À tester : avec Actives = false, les lignes « non publié(e) » dans `LogOutput.log` (4), plus de ligne `Patch OK : noms de chantiers` ni `Patch OK : fournaise magique` ; le menu principal et une partie se chargent sans plantage ; avec Actives = true, tout comme en 0.40.0 (fournaise magique, liste des tâches, vitesse, menus des palettes et de la brouette).

## AI 0.40.0 / Perf 0.9.0 / Diag 0.14.0 — suivi : en-tête du journal et rapport de bug

- Code commun `mods/Commun/Rapport.cs`, compilé dans les trois plugins. Au démarrage, chaque plugin écrit une ligne `=== Castle Story Rework - <mod> <version> | jeu v1.8.8 | BepInEx 5.4.x | DLL : … ===` ; avertissement si une DLL `CastleStoryRework.*.dll` est installée en double dans `BepInEx\plugins` (installation à la main + gestionnaire de mods) ou si le jeu n'est pas en v1.8.8.
- Rapport de bug : **Ctrl+F12** (réglage « Rapport de bug / Touche », présent seulement dans le premier mod CSR chargé — l'IA si elle est installée, sinon Diag, sinon Perf ; marqueur dans l'AppDomain) crée `BepInEx\rapports\<date>\` avec `rapport.txt` (versions du jeu, de BepInEx et d'Unity, plugins chargés, DLL CSR, réglages différents des valeurs par défaut, scène, vitesse, système) et des copies de `LogOutput.log`, `LogOutput.log.1`, `CastleStoryRework_freezes.csv`, `output_log.txt` et des `.cfg` CSR, puis ouvre le dossier. Message à l'écran pendant 8 s.
- Diag : le nettoyage de la réserve Lua ne se déclenche plus qu'avec **F12 seule** (Ctrl+F12 = rapport).
- Paquets de publication `mods/<Mod>/publication/` (manifest Thunderstore, README anglais/français, CHANGELOG pour les joueurs, icône 256×256 générée par `outils\Generer-Icones.py`), checklist de sortie `docs/PUBLICATION.md`.
- À tester : Ctrl+F12 en partie (dossier créé et complet, explorateur ouvert), F12 seule toujours active dans Diag, ligne d'en-tête des trois plugins dans `LogOutput.log`.

## AI 0.39.0 — fichiers du jeu modifiés en mémoire (préparation de la publication)

- Le mod n'a plus besoin de `patches\Appliquer-Patchs.ps1` ni des scripts `patches\*.py` : les modifications des Lua, du Livre et des langues (38 blocs dans 12 fichiers : budgets de chemins ×4, liste des tâches, nouveau chantier, vitesse, échelle, cristal bleu, fournaise, brouette…) sont appliquées **en mémoire** au chargement (`Superpositions.cs`). Les fichiers du disque ne sont pas touchés : c'est la condition pour être installé par un gestionnaire de mods (Thunderstore, r2modman, Gale).
- Les blocs sont incorporés à la DLL (ressource `Superpositions/remplacements.txt`), générés par `outils\Generer-Superpositions.py` à partir de la différence `original/` → `work/`. Application tout ou rien par fichier ; une copie déjà patchée sur le disque est reconnue (« déjà appliqué »). Journal : `Patch Lua OK : <fichier> (n/m bloc(s))` ou `Patch Lua ÉCHEC : …`.
- Accroches : `BrixScriptLoader.LoadFile` (tous les Lua), `Livre.Lire` (transpiler sur `File.ReadAllText`), `Asset_Language.Disk_ReadCSV`, `UIGameObserver.lua_GetFilenamesAtPath` (les deux infobulles « garder le cristal bleu » sont ajoutées en mémoire). Le plan AbriBrouettes est copié une seule fois dans `Info\Blueprints` si son dossier est absent (seul fichier écrit dans le jeu : le jeu liste les plans sur le disque ; il reste si on désinstalle le mod).
- Les 3 octets modifiés dans `Assembly-CSharp-firstpass.dll` sont remplacés par des transpilers Harmony : attente de `KnowledgeUpdater.CreateTree` (réglage Reactivite / AttenteMaxTicks = 45, jeu d'origine 200, appliqué aussi quand le recalcul réactif est désactivé) et sélecteur de `Project.Initialize` (Reactivite / SelecteurParEchantillon = activé : SampleSelector avec accès). Fonctionne avec une DLL d'origine ou déjà patchée ; réglages à 0 / désactivé = comportement d'origine dans les deux cas. Avertissement dans le journal si un transpiler ne trouve rien à remplacer.
- Nouveau réglage « Fichiers du jeu (en memoire) / Actives » (activé) pour tout couper.
- À tester : sur une copie **non patchée** du jeu, la liste des tâches, le bouton vitesse ×4, l'échelle dans le menu, le bouton cristal bleu et ses infobulles, l'abri à brouettes, les textes français.

## AI 0.38.22 — après la brouette, pas de chevalier ni de retour en arrière

- Vu en jeu : après avoir posé la brouette, l'ouvrier repartait avec un bruit de Bricktron en armure, et depuis l'endroit où la brouette était au départ. Le changement de contrôleur d'animation (poussée à deux mains, puis retour au contrôleur du jeu) remet tous ses paramètres à zéro (dont la classe du Bricktron : pas de chevalier) : paramètres, pose du modèle et position sont maintenant recopiés à chaque changement, et un déplacement causé par le changement est journalisé et annulé.
- Suivi : position de l'ouvrier 0,1 s, 1 s et 4 s après la pose (distance à la nouvelle place et au départ de la brouette).
- Journal 0.38.21 : vidage des brouettes actif (« Mombo va vider une brouette chargée »).

## AI 0.38.21 — plus de Bricktron qui glisse figé

- Vu en jeu : le Bricktron qui venait de déplacer une brouette se déplaçait sans bouger les jambes. Le geste « pose » (clip joué par-dessus l'animateur) n'était arrêté que tant que la brouette avait un ouvrier ; lâchée juste après (pose à sa nouvelle place, et déjà avant : rangement à l'abri en passant), le geste restait actif et figeait le Bricktron. Tous les gestes sont maintenant détruits à leur terme, indépendamment de la brouette.
- Vidage : la méthode du jeu est Take(GameObject, bool) ; elle est maintenant reconnue (0.38.20 cherchait Take(GameObject) seule).
- Journal 0.38.20 : bouton « Déplacer » du menu en roue, clic de placement et déplacement par un ouvrier fonctionnent (Queequeg a pris et posé la brouette à 18 m).

## AI 0.38.20 — déplacement par clic, brouettes vidées

- Journal 0.38.19 : le clic gauche ne posait pas la brouette (la souris était vue « sur l'interface » : test retiré ; un clic sans sol est maintenant journalisé). Le bouton « Déplacer » du menu en roue n'avait pas de commande : l'enregistrement s'arrêtait au bout de 600 images, avant la fin du chargement ; il est retenté chaque seconde jusqu'à réussir.
- Cause des brouettes laissées pleines : Transaction.Take(GameObject) introuvable (avertissement répété dans le journal), le vidage ne partait jamais. La méthode est cherchée parmi toutes les surcharges (statique ou non), une seule fois, signatures journalisées.

## AI 0.38.19 — déplacer une brouette sur demande

- Demande du 6/12 : pouvoir demander de déplacer une brouette. Menu en roue de la brouette → « Déplacer » (en haut), ou Ctrl + clic gauche sur la brouette ; une brouette fantôme verte suit la souris, clic gauche pour choisir la place, clic droit ou Échap pour annuler.
- Un ouvrier (de préférence sans travail et les mains vides, sinon le plus proche) reçoit un ordre de marche du jeu jusqu'à la brouette, la prend, la pousse jusqu'à la place choisie et l'y pose ; c'est sa nouvelle place (le retour automatique l'y ramène). Il reprend ensuite le travail qu'il avait.
- Patch patches/brouette_deplacer.py : bouton BrouetteDeplacer (icône « aller à »), textes français et anglais.
- Hôte seulement en multijoueur.

## AI 0.38.18 — cristal purifié porté en main

- Demande du 6/12 : le cristal purifié est porté en main comme un lingot, mais en forme de cristal. Trois objets tenus HeldCsrPurifie1/2/3 sont copiés de HeldIron1/2/3 (1, 2 ou 3 lingots) ; chaque lingot y est remplacé par le cristal de la fournaise magique (même place, même taille). Le sac n'est plus utilisé pour cette ressource.

## AI 0.38.17 — le cristal purifié sort de la fournaise

- Cause trouvée : un ouvrier ne vide une station que des objets dont le modèle est le « représentant » de leur ressource (Description.RepresentativeOf). Le jeu associe le cristal purifié à BuildResources.PurifiedBrimstone, pas à l'objet que fabrique la fournaise magique : les cristaux finis n'étaient jamais à ramasser, donc jamais sur les palettes. Le représentant pointe maintenant sur RawResources.CsrCristalPurifie (0.38.16 cherchait le type Description sous le mauvais nom ; corrigé en 0.38.17).
- Essai en jeu 0.38.15 : suivi du menu en roue actif, détection d'escalier par l'objet sous les pieds (plus de faux escalier sur pente ou blocs en vrac), prise / pose de brouette avec gestes, poussée à deux mains (32 animations), vitesse en poussant 3,2 m/s contre 3,4 m/s à pied.

## AI 0.38.15 — escaliers détectés par l'objet sous les pieds

- Essai en jeu : « Pog laisse sa brouette au pied de l'escalier » juste après l'avoir prise, au milieu de blocs d'escalier en vrac posés au sol (la pente du terrain lissé suffisait aussi). Il faut maintenant marcher sur une pièce posée dont le nom contient « Stair » ou « Ramp » (rayon vers le bas sous ses pieds), avec 0,15 de dénivelé depuis le dernier palier. Journal des dénivelés sans escalier (objets sous les pieds) pour régler.
- Vu en jeu : la caisse de cristal bleu est remplie (cristaux visibles en haut), le survol d'une brouette affiche son contenu, son cercle de sélection reste.
- Suivi du menu en roue : la classe Menu est cherchée parmi tous les types chargés (méthodes statiques comprises).

## AI 0.38.14 — essais en jeu (6/12, après-midi)

- Vu en jeu (0.38.13) : la caisse bleue s'affiche bien sur les étagères de palettes (« cristaux posés dans la caisse Crate_CsrBleu ») mais les cristaux étaient au fond, à peine visibles : tas placé en haut de la caisse, cristaux plus gros.
- Fournaise magique, vu en jeu : « Requis : soufre 0/3, cristal bleu 36/4, Terminé 2 », « x 0/1 » ouvrier : la fabrication attend un ouvrier affecté et 3 soufres par fournée (chaleur), comme la fournaise du jeu ; les 2 cristaux purifiés finis restent dans la fournaise jusqu'à ce qu'un ouvrier les emporte.
- Suivi du menu en roue : la classe Menu est cherchée dans tous les assemblages (introuvable via celui de Labor).

## AI 0.38.13 — cristaux sur palette : équipement et diagnostic

- Retour du 6/12 : toujours pas de caisse autour du cristal bleu. Journal : la caisse est ajoutée aux palettes (27 + nouvelles), mais PaletteCristaux n'a jamais rien montré (aucune ligne « cristal stocké », « cristaux posés »). Il n'était posé que si l'affichage (RecepteurDisplay) et le contenant (Recepteur) sont sur le même objet ; il l'est maintenant sur le contenant, même parent de l'affichage ; la caisse et la bâche sont cherchées dans les enfants. Journal : nombre d'affichages équipés, contenu et capacité d'une palette à cristal, erreurs (n'étaient pas affichées).
- Fournaise magique : 2 cristaux purifiés fabriqués (restés dans la fournaise), file de 7, aucun opérateur affecté à ce moment.

## AI 0.38.12 — brouette laissée avant l'escalier, suivi du menu en roue

- Retour du 6/12 : la brouette laissée « au pied de l'escalier » rentrait dans les marches. Elle est maintenant posée 2,5 en arrière sur le chemin déjà parcouru (points mémorisés tous les 0,3 sur le palier), dans l'axe de la marche.
- Menu de la brouette : le journal 0.38.11 montre que le jeu reconnaît bien la brouette (« Brouette » → oui, sélectionnable). On suit maintenant chaque test du menu en roue (Menu.Test : Sel / Hover / If) qui concerne la brouette, la palette, « ActorIsMine » ou les commandes de stock, pour voir quelle condition échoue.

## AI 0.38.11 — pas d'escalier avec une brouette

- Retour du 6/12 : un Bricktron qui pousse et commence à monter ou descendre (plus de 0,35 de dénivelé depuis le dernier palier, hors animation d'escalade) laisse la brouette au dernier palier, au pied de l'escalier ou de la rampe ; s'il la ramenait au stockage, il la vide là et les ouvriers montent le tas. Une marche de terrain (ClimbUp / ClimbDown) reste permise. Les échelles l'étaient déjà (0.35).

## AI 0.38.10 — roue au sol en poussant

- Retour du 6/12 : la roue ne touchait pas le sol pendant la poussée : l'inclinaison (-10°) se faisait autour du centre de la brouette et dans le mauvais sens (roue levée, poignées basses). La brouette bascule maintenant de +12° autour du point de contact de sa roue, posé au sol à 1,9 devant les pieds du Bricktron : roue au sol, pieds relevés, bouts des poignées vers 0,8 de haut à portée de ses mains.

## AI 0.38.9 — les brouettes sont vidées

- Retour du 6/12 : les Bricktrons laissaient les brouettes pleines. Une brouette chargée qui est pleine, ou qui ne reçoit plus rien depuis 20 s, est ramenée au stockage dès que son ouvrier est libre à côté (moins de 3,5 m) ; sinon par n'importe quel ouvrier libre qui passe à côté (moins de 3 m). Mécanisme : l'ouvrier prend un objet de la brouette (Transaction.Take) ; le jeu l'envoie le ranger, et la brouette marquée « à vider » est poussée jusqu'au stockage et vidée à côté (Recepteur.DropAll), les ouvriers rangent le tas.
- Une brouette libérée (2 min sans usage, ouvrier parti) n'est plus renversée sur place : elle attend qu'on la vide ; elle n'est renversée sur place qu'après 5 min sans personne.

## AI 0.38.8 — diagnostic du menu en roue

- Journal 0.38.7 : la sélection d'objets ne passe pas par projects.CurrentSelected (seuls les chantiers). Le menu en roue teste les objets sélectionnés par Oracle.TrouverTag (composants PieMenuable). Au chargement, journal pour 2 brouettes et une palette : composants PieMenuable (et leur étiquette), réponses de TrouverTag pour « Brouette », « Palette », « Selectionnable ».

## AI 0.38.7 — diagnostic de sélection élargi

- Journal 0.38.6 : aucune ligne « brouette sélectionnée ». On journalise maintenant toute sélection (UIGameObserver.projects.CurrentSelected, 30 premières) et le survol d'une brouette, pour voir si la brouette est sélectionnable.

## AI 0.38.6 — menu de la brouette : étiquette partout + diagnostic

- Retour du 6/12 : le menu contextuel ne s'ouvre pas sur la brouette. L'étiquette « Brouette » est posée sur tous les UISelectable de l'objet (modèle et brouettes déjà en jeu, pas seulement la racine du modèle). Journal à la sélection d'une brouette : étiquettes trouvées (avant changement), CheckTag(« Brouette ») / CheckTag(« Palette »), rattachement à la colonie.

## AI 0.38.5 — brouettes : qui va les chercher

- Journal du 6/12 : « jamais venu la chercher » pour des brouettes à 1–2 m (Moshi, Pog) : ils portaient des matériaux de construction (planches, blocs) et partaient bâtir. Un ouvrier ne va chercher une brouette que s'il ne porte que des récoltes (pierres, fer brut, soufre, cristal, rondins, plantes, argile, bâtons) ; et s'il s'éloigne de plus de 5 m de la brouette qu'il devait chercher, elle est libérée tout de suite.
- Ancien abri tout fait : retrait de l'agrandissement du volume (0.37.2) : la statue d'origine occupe déjà 15 cases (et non 1), recopiées en 35 avec leurs drapeaux, ce qui bloquait les abords. Il redevient tel qu'avant ; l'abri se fait maintenant en blocs (0.38.0).

## AI 0.38.4 — survol de la brouette

- Retour du 6/12 : le cercle jaune du survol disparaissait aussitôt : l'affichage du contenu cachait toutes les pièces de la brouette qui n'étaient pas les siennes, y compris le cercle de survol / sélection. On ne cache plus que les tas de l'affichage de palette (PaletteBleue.DisplayTargets) et les objets stockés.
- La boîte de survol de la brouette fait 0,9 de haut (celle de la palette n'était qu'un plateau au ras du sol).

## AI 0.38.3 — menu contextuel de la brouette

- Demande du 6/12 : clic droit maintenu sur une brouette sélectionnée → menu « Brouette » : n'accepter rien (laisser vide), tout accepter, n'accepter que … (même liste que les palettes, cristal bleu et purifié compris ; pas de conversion des pierres). La brouette a sa propre étiquette de menu (UISelectable.PieMenuTag = « Brouette ») et son menu MENU BrouetteAnywhere (patches/brouette_menu.py, Info/Livre/PieMenu_Menus.txt). Le choix est respecté : un ouvrier ne range dans une brouette que ce qu'elle accepte, et ne va pas chercher une brouette qui n'accepte rien.
- Les brouettes créées par un abri n'étaient rattachées à aucune colonie (mauvais composant) : elles le sont maintenant (AffiliationComponent.faction), nécessaire pour ouvrir le menu.

## AI 0.38.2 — rien sur le dos en poussant

- Retour du 6/12 : le Bricktron qui poussait pouvait garder son chargement (sac) sur le dos. Pendant la poussée, l'objet tenu (Recepteur.CarryType) est vide : ni sac ni bloc sur lui, il pousse à deux mains, sa charge est montrée dans la caisse. Au départ, ce qu'il porte est rangé dans la brouette (0.36.3) ; en la ramenant pleine, l'objet qui l'envoie au stockage reste compté comme porté (sinon il n'irait pas) mais n'est plus visible sur lui.

## AI 0.38.1 — pousser la brouette à deux mains

- Demande du 6/12 : pendant qu'il pousse (aller, retour au stockage, retour à sa place), le contrôleur d'animation du Bricktron est remplacé par une copie (AnimatorOverrideController) où marche, course, attente et demi-tours (y compris les versions « une main », « sac », « dos ») deviennent celles du portage à deux mains, bras tendus devant lui ; rendu à la pose de la brouette. Les poignées sont un peu plus levées (inclinaison 10°). Journal « poussée à deux mains : n animation(s) remplacée(s) ».

## AI 0.38.0 — abri à brouettes en blocs, brouette à construire

- Demande du 6/12 (option 2, « le modèle doit toujours être le même ») : l'abri n'est plus une structure toute faite mais un plan de construction du jeu, Info/Blueprints/AbriBrouettes (patches/abri_blueprint.py) : 3 stalles de 2×2 cases (taille d'une palette) séparées par des rangées de poteaux de bois (3 de haut), toit de planches posé sur les poteaux, et une brouette dans chaque stalle. Les ouvriers le construisent bloc par bloc avec les matériaux de base ; les poteaux sont de vrais blocs (on ne traverse plus). À charger depuis « Charger un plan ».
- Nouvelle structure « Brouette » (Blueprints.CsrBrouette, copie du plan de la palette : 2×2, traversable) : 3 planches + 1 rondin ; elle remplace l'abri tout fait dans le menu Structures (patches/brouette2_lua.py). Sa place est l'endroit où elle a été construite : une brouette libre y est ramenée par un ouvrier qui passe. L'ancien abri reste fonctionnel dans les parties existantes.
- Exporter-MAJ inclut Info\Blueprints (et ignore les dossiers absents).

## AI 0.37.3 — pas de minage les mains prises

- Retour du 6/12 : en lançant un tunnel, des Bricktrons qui portaient déjà quelque chose allaient miner et ne ramassaient jamais ce qu'ils minaient. Le jeu (DigGoal.IsMatchFor) n'écarte que les mains pleines (deux mains) ou un sac de 20 ; il ne compte pas le cristal bleu, ni rien d'autre que le minerai brut. Postfix (Minage.cs) : un Bricktron ne prend un chantier de minage que les mains vides, ou avec un sac de minerai brut (pierres, fer brut, soufre, cristal bleu) qui a encore de la place ; sinon il range d'abord. Journal « [Minage] … ne va pas miner : il porte … » (8 premiers cas, avec le contenu).

## AI 0.37.2 — l'abri ne se traverse plus

- Retour du 6/12 : les Bricktrons traversaient l'abri (copie de la statue : une seule case occupée, alors que l'appentis s'étendait sur 4 cases × 3 rangées).
- L'abri occupe maintenant aussi la rangée de derrière sur toute sa largeur (VolumeDataComponent.AddVPropertiesAt, mêmes propriétés que sa case, sur le plan et sur l'objet) ; tout ce qui est solide y est placé : mur du fond, poteaux, muret gauche, râtelier et établi. Le devant des 3 places reste libre (accès aux brouettes) ; le toit, en porte-à-faux sur des jambes de force, passe au-dessus des têtes ; plus de poteaux ni de muret dans les places.
- Journal : « abri … : volume … → n case(s) » à la création, « abri posé : n case(s) occupée(s) » en jeu. Les abris déjà construits prennent le nouveau volume au prochain chargement.

## AI 0.37.1 — caisse de cristal allumée par le plugin, plus de carré bleu

- Capture du 6/12 (0.36.10) : cristaux toujours à plat sur un carré bleu. Journal : la caisse bleue était bien ajoutée aux 106 palettes, mais les conditions du jeu ne l'allumaient jamais (aucun « cristaux posés dans la caisse »). Les copies de la caisse ne sont plus confiées au jeu : PaletteCristaux allume la caisse (cristal bleu, ou purifié s'il domine) dès qu'il y a du cristal, l'éteint à vide, y pose les cristaux et masque la bâche « par défaut » de la palette (RecepteurDisplay.defaultDummy).
- Le quad du halo (carré bleu plein : le shader additif du jeu ignore la transparence) est supprimé, y compris sur les palettes déjà équipées ; seule la lumière bleue reste.

## AI 0.37.0 — brouettes : multijoueur, retour à l'abri, retrait avec l'abri

- Multijoueur : la position des brouettes qui bougent est envoyée par l'hôte 6 fois par seconde (message réseau du plugin n° 9431, BrouetteNet.cs) ; chez l'invité la brouette glisse vers cette position, sa roue tourne et le bruit de roue est joué. Les brouettes ne sont plus créées ni pilotées chez l'invité (hôte seul).
- Retour à l'abri : une brouette libre et vide, laissée à plus de 4 m d'une place libre de son abri depuis 1 min, est poussée jusqu'à l'abri par un ouvrier qui passe à côté (moins de 2,5 m), les mains vides, en marchant vers l'abri ; s'il s'arrête, agit ou ramasse quelque chose, il la laisse là.
- Abri démoli : ses brouettes déposent leur contenu à côté puis sont retirées 3 s plus tard (journal « abri démoli : n brouette(s) retirée(s) »).

## AI 0.36.10 — tour de contrôle des ajouts

- Relecture de tous les ajouts (échelles, cristaux, fournaise magique, portails, capacités, palettes, brouettes, portage) contre le journal du 6/12 : tous les patchs s'appliquent (« Patch OK »), portails utilisés (4 passages), échelles et demi-échelles créées, capacités appliquées (10 modèles).
- Corrigé : une brouette libre restée chargée (partie rechargée, ouvrier parti) gardait ses ressources hors du stock de la colonie ; après 3 min sans usage, son contenu est déposé à côté pour être rangé.
- Limites connues : multijoueur (la brouette poussée n'est déplacée que chez l'hôte) ; une brouette laissée loin ne revient pas seule à l'abri ; démolir un abri ne retire pas ses brouettes ; butin des ennemis violets pas encore observé en jeu.

## AI 0.36.9 — la fournaise magique fabrique enfin

- Retour du 6/12 (« pas de cristal raffiné ») : la recette restait en file avec 10 cristaux bleus et aucun opérateur. Cause : la fournaise magique (copie de la fournaise) n'avait pas de place pour le cristal purifié ; le jeu ne fait travailler un Bricktron que si le produit a sa place (CraftingStation.NeedsWork → Recepteur.HasRoomFor(recette.Creates)). La fournaise magique accepte maintenant 8 cristaux purifiés (modèle + fournaises déjà construites).

## AI 0.36.8 — brouette ramenée seulement si elle est chargée

- Journal du 6/12 : « Bluche ramène sa brouette pleine (2 objets) » : la brouette n'avait pas de place pour la ressource qu'il portait (autre sorte), pas « pleine ». Elle n'est ramenée au stockage que si elle est pleine ou contient au moins 12 objets ; sinon il range ailleurs et elle reste posée.
- Vitesse mesurée (0.36.5) : 2,8 m/s en poussant contre 5,1 m/s pour les ouvriers sans brouette (il marche au lieu de courir).

## AI 0.36.7 — caisse en bois d'origine

- Images de contrôle (BepInEx/csr_debug) : la texture de la caisse du soufre n'est que du bois ; la recoloration de 0.36.1 teintait en bleu les arêtes claires des planches. Retirée : la caisse garde son bois, les cristaux bleus sont posés dedans (0.36.6).
- Menu des palettes : les commandes « n'accepter que cristal bleu / purifié » existent bien au moment où le menu s'en sert (créées par le jeu après le premier contrôle).

## AI 0.36.6 — cristaux dans la caisse

- Retour du 6/12 : la caisse du soufre est vide dans le modèle (matière « Crate » seule) ; ce sont les objets stockés qui la remplissent, et ceux du cristal bleu ne sont pas montrés par le jeu. Donc : la caisse bleue s'affiche tout de suite (RecepteurDisplay.UpdateElements après l'ajout, sans attendre un changement de contenu) et PaletteCristaux pose ses cristaux DANS cette caisse (grille 4×4 à la taille de la caisse, cristaux réduits), halo au même endroit. Sans caisse (palette pas encore traitée), affichage d'avant.

## AI 0.36.5 — menu des palettes (commandes), portage des planches, caisse (diagnostic)

- Journal du 6/12 :
  - les commandes « n'accepter que cristal bleu / purifié » n'existaient pas (le jeu ne les crée que pour les ressources de type 3) : elles sont ajoutées dans Instructions.commendes avec la même fermeture que le jeu ;
  - le sac remplaçait aussi 2–3 planches de construction (Wood_DoublePlank) et les blocs d'escalier en pierre : l'objet tenu est rendu selon la ressource et le nombre (bloc, rondin, 1–3 planches, 1–3 lingots de fer ou de verre) ; résultat gardé 0,5 s par porteur ;
  - caisse du cristal : aucune texture trouvée sous « _MainTex » / « _EmissionMap » ; on cherche maintenant sous une vingtaine de noms et le journal donne le shader et les textures de la matière « Crate ».

## AI 0.36.4 — blocs de pierre portés en main

- Retour du 6/12 : des Bricktrons portaient des blocs de pierre dans un sac. Le jeu choisit l'objet tenu d'après la ressource principale du premier objet porté (pierres, fer brut, cristaux → sac ; bloc de pierre → bloc tenu). Postfix sur Recepteur.CarryType : si le jeu choisit le sac alors que la charge contient un bloc de pierre, le bloc est rendu (Accessories.HeldBrick). Journal « [Portage] » : cas corrigés et premiers cas de sac (objets portés et leur ressource principale).

## AI 0.36.3 — vider ses mains dans la brouette avant de la prendre

- Retour du 6/12 : au moment de prendre la brouette, ce que le Bricktron porte encore est rangé dedans (Transaction.StoreEverything, comme un rangement normal). En la ramenant pleine au stockage, l'objet qui a déclenché le retour reste « porté » pour le jeu (sinon il n'irait pas au stockage) mais il est montré dans la caisse, pas sur le dos (journal « pousse en portant … montrés dans la caisse »).

## AI 0.36.2 — avec une brouette, on marche

- Retour du 6/12 : le Bricktron qui pousse marche au lieu de courir (Locomotion4.CanRun → faux tant qu'il pousse : animation de marche et pas de marche du jeu). Le freinage artificiel à 80 % est retiré.

## AI 0.36.1 — caisse de cristal (texture), retour au stockage, mesure de vitesse

- Journal du 6/12 : l'affichage du soufre est une seule matière « Crate » (cristaux peints dans la texture) → rien n'était recoloré. Copie de la texture où seuls les orangés vifs et lumineux passent au bleu (bleu clair pour le purifié) ; images avant/après dans BepInEx/csr_debug pour vérification.
- Le modèle de palette n'est plus marqué quand il n'a rien reçu (sinon les nouvelles palettes restaient sans caisse bleue).
- Menu des palettes : journal de présence des commandes Exclude_BlueCrystal / Exclude_PurifiedBlueCrystal.
- Brouette : monter / descendre une marche (ClimbUp / ClimbDown) n'est plus une « action » ; en la ramenant au stockage, il ne la lâche qu'après 3 s d'arrêt (avant : 0,8 s, d'où les allers-retours « ramène / pose » sans jamais vider).
- Vitesse : la mesure de 0.36.0 confirme 80 % du pas ; le journal compare maintenant aussi au pas des ouvriers sans brouette.

## AI 0.36.0 — cristal en caisse, menu des palettes, sons et vitesse des brouettes

- Demandes du 6/12.
- Palettes : le cristal bleu (et le purifié) est rangé dans la même caisse que le soufre. Les éléments d'affichage du soufre de la palette (RecepteurDisplay) sont dupliqués pour le cristal bleu / purifié : même caisse, mêmes seuils ; cristaux avec la matière du cristal bleu du jeu (plus claire pour le purifié), lumières et particules passées en bleu. Modèle de palette + palettes déjà posées. Les cristaux à plat de PaletteCristaux sont retirés (le halo reste). Journal « [Palettes] affichage du soufre … » (matières recolorées marquées *).
- Menu des palettes (clic droit maintenu → n'accepter que) : « Cristal bleu » et « Cristal purifié » ajoutés entre le soufre et la plante (patches/palette_menu.py : Info/Livre/PieMenu_Buttons.txt, PieMenu_Menus.txt, langues). Journal « [Palettes] adjectifs : … type … » (le jeu crée la commande pour les adjectifs de type 3).
- Brouettes : bruit de roue (événement Wwise « Catapult_Move » / « Catapult_Stop ») tant qu'elle avance ; sons de prise (Bricktron_PickUp_TwoHanded) et de dépôt / pose (Bricktron_Drop) ; geste aussi quand il pose la brouette.
- Vitesse : journal toutes les 2 min « vitesse en poussant : x m/s au lieu de y m/s (80 %) ».

## AI 0.35.3 — contenu des brouettes dans la caisse

- Capture du 6/12 : un tas énorme posé par-dessus la brouette (affichage de palette prévu pour un plateau d'une case + cristaux et halo de PaletteCristaux). Sur une brouette, ces affichages sont coupés ; chaque objet stocké est montré par une petite copie de son modèle, posée au fond de la caisse (jusqu'à 12, deux couches, mêmes ressources côte à côte).

## AI 0.35.2 — la brouette ne sert qu'à marcher

- Retour du 6/12 : le Bricktron qui pousse pouvait faire d'autres actions avec la brouette. Il la lâche maintenant dès qu'il joue une animation qui n'est pas marche / course / attente / demi-tour (outil, établi, forge, combat, saut…) ou qu'il s'arrête 0,8 s. S'il la lâche en la ramenant, à moins de 8 m du stockage, il la vide d'abord.

## AI 0.35.1 — gestes de la brouette

- Journal du 6/12 : le jeu n'a aucun clip « poser / prendre » (le geste « prise » avait choisi le coup de pioche, « dépôt » rien). On utilise la cueillette : Harvest_Plants_Picking (dépôt), Harvest_Plants_Start (prise de la brouette), Harvest_Plants_End (vidage), recherche par nom exact.

## AI 0.35.0 — brouettes : abri lisible, charge dans la caisse, roue, lenteur, gestes

- Retour du 6/12.
- Abri : vrai appentis à trois places (mur du fond en planches, murets, poteaux, toit en pente) ; la case de l'objet porte un râtelier mural et un établi ; les 3 brouettes se rangent sous le toit, à sa droite, chacune devant une cale.
- Ce que porte le Bricktron qui pousse est montré dans la caisse (plus de ressource sur le dos en poussant).
- La brouette accepte plusieurs ressources à la fois (avant : une seule sorte, d'où « que de la pierre »).
- Roue séparée qui tourne selon la distance parcourue.
- Le Bricktron qui pousse avance à 80 % de son pas ; pas d'échelle avec une brouette (posée au pied).
- Gestes : dépôt dans la brouette, prise de la brouette, vidage au stockage (clips du studio choisis par nom, journal « [Brouette] clips du Bricktron » et « geste … »).

## AI 0.34.0 — brouettes posables

- Demande du 5/12 : la brouette doit être posée près du travail, remplie, et son contenu visible (au survol aussi).
- Une brouette est maintenant un vrai objet du jeu (copie de la palette : contenant, contenu visible, infobulle), hors du stock de la colonie. Chaque abri en fait apparaître 3 à côté de lui ; l'abri n'a plus que son toit, ses poteaux et un établi.
- Cycle : un ouvrier qui rapporte une ressource à plus de 12 m de tout stockage va la ranger dans une brouette libre proche → il la pousse en retournant travailler → il la pose dès qu'il s'arrête pour travailler (ou ramasse la ressource suivante) → il range sa récolte dedans → pleine, il la pousse au stockage, la vide à côté (les ouvriers rangent le tas) et repart avec. Sans usage pendant 2 min, elle est vidée sur place et redevient libre.
- Fin du « ×3 de capacité » de la v0.33 (remplacé par ce cycle).
- Fournaise magique : journal de l'état des fournaises (recette, file, opérateur, contenu) toutes les 20 s.

## AI 0.33.3 — halo des palettes

- Capture du 5/12 : un carré bleu plein sous les cristaux d'une palette. C'était le halo : le shader additif du jeu ignore la transparence de l'image. L'image du halo est maintenant prémultipliée (fondu réel) ; halo plus petit, un peu plus haut.

## AI 0.33.2 — brouettes à la bonne taille, vrai abri

- Capture du 5/12 : brouettes minuscules. Brouette de l'abri ×1,6 et brouette poussée ×1,5 (à l'échelle d'un Bricktron), posée plus loin devant lui, charge plus haut.
- L'abri est maintenant un abri : quatre poteaux et un toit à un pan au-dessus de la brouette (deux brouettes si l'objet est assez large). Les brouettes restent rangées à l'abri, pas dans les râteliers.

## AI 0.33.1 — icônes vérifiées en jeu

- Vérifié en jeu (5/12) : cristal bleu stocké sur palette (tas de cristaux bleus) et compté dans la liste sous la minimap (icône de cristal, 18) ; filons visibles dans les falaises ; coût du portail (2 purifiés + 2 pierre), de l'abri à brouettes (4 planches + 2 fer) et description du cristal purifié corrects ; icônes brouette et échelle correctes.
- Fournaise magique : son icône (fournaise du jeu dont le feu orangé devient bleu) se distinguait mal → petit cristal bleu taillé en haut à droite.
- Portail : l'icône composée avec le cristal du jeu débordait de sa case → arche dessinée + petit cristal taillé.
- Demi-échelle : icône propre (échelle coupée à mi-hauteur). Patch Lua : patches/icon2_lua.py.

## AI 0.33.0 — brouettes, butin des ennemis violets, lueur sur les palettes

- Brouettes : nouvelle structure « Abri à brouettes » (menu Structures, à côté du râtelier ; 4 planches + 2 fer ; deux brouettes en bois des planches). Chaque abri fournit 3 brouettes. Un ouvrier qui transporte des ressources prend une brouette libre : capacité ×3 pour les ressources lourdes (quantités 1 à 5 : blocs, planches, fer, cristal…), la charge est posée dans la caisse de la brouette qu'il pousse devant lui (objets en main masqués), il va un peu moins vite (animation à 85 %). Après 10 s les mains vides, la brouette retourne à l'abri. Icône dessinée (brouette de profil). Patch Lua : patches/brouette_lua.py.
- Ennemis violets (niveau ≥ 2, réglage Cristaux / NiveauEnnemiCristal) : ils lâchent du cristal bleu au lieu de pierre à leur mort (LetterDropOnDestroy.DropStuff). Journal : niveau des premiers ennemis vaincus.
- Lueur : retirée du terrain (elle ralentissait le jeu). Les palettes qui contiennent du cristal bleu ou purifié ont un halo bleu qui palpite et une lumière bleue, comme le soufre.

## AI 0.32.2 — le cristal se transporte et se stocke

- Cause trouvée (relevé du 5/12) : la capacité de transport d'un ouvrier liste « OrangeCrystal -> 20 », « PurifiedBrimstone -> 3 »… mais pas le cristal bleu : le cristal miné n'était jamais porté ni stocké. Désormais, tout contenant (Bricktrons, palettes, ateliers…) qui accepte le soufre accepte autant de cristal bleu, et celui qui accepte le soufre purifié accepte autant de cristal purifié (modèles des fabriques + objets déjà en jeu).
- Description du jeu : Add(adjectif) puis Set(adjectif, quantité) (relevé : « Add(Adjectif) Add(Description) Set(Quantifiable, Int32) »). Corrige aussi le coût du portail et la description du cristal purifié, qui restaient vides.
- Icônes : lecture des icônes du jeu vérifiée (fournaise 56 % opaque, cristal 58 %).

## AI 0.32.1 — icônes dans le style du jeu

- Cristal purifié : icône du cristal bleu brut du jeu, éclaircie en bleu glacé (le contour peint reste), avec trois éclats blancs.
- Fournaise magique : icône de la fournaise du jeu, dont le feu orangé devient bleu (pierre et contour inchangés).
- Portail : arche en bois peinte (planches, lumière du haut, ombre du bas, contour brun foncé) avec un voile bleu tourbillonnant, et le cristal bleu du jeu au centre.
- Lecture des icônes du jeu refaite (rendu de la seule zone de l'icône) ; journal : taille et part opaque de chaque icône lue. Si une icône ne peut pas être lue, l'icône dessinée est utilisée.

## AI 0.32.0 — lueur bleue des cristaux, ressource du bloc de cristal

- Lueur : les blocs de cristal bleu à l'air libre, autour de la zone regardée, reçoivent un halo bleu qui palpite (comme la lueur du soufre, en bleu) et les plus proches une lumière bleue. Exploration par tranches (pas de ralentissement), halos retirés quand le bloc est miné. Réglage : Cristaux / Lueur.
- Bloc de cristal (journal 0.30.8 : « Crystal_BlueBlock donnait RawStone, ressource Stones ») : la ressource du bloc (lue pour le tri et le stockage) est maintenant celle du cristal bleu, reprise du bloc « croûte de cristal » du jeu qui est correct.
- Journal : premier cristal stocké sur une palette.

## AI 0.31.0 — filons de cristal visibles

- Filons de cristal bleu plus fréquents et plus proches de la surface : seuil 0,62 (jeu : 0,715) et 20 couches sous la surface rocheuse (jeu : 10). Ils affleurent dans les falaises et flancs rocheux et se repèrent de loin. Réglages : Cristaux / Seuil (0 = valeur du plugin), Cristaux / Profondeur (0 = valeur du jeu).
- La couche profonde étant calculée à la demande, le changement s'applique aussi aux cartes existantes au prochain chargement (sauf blocs déjà creusés). En multijoueur, tous les joueurs doivent avoir les mêmes réglages.

## AI 0.30.8 — file de fabrication de la fournaise magique

- Fournaise magique impossible à sélectionner une fois la fabrication lancée : la recette était connue dans le sens « numéro → recette » mais pas « recette → numéro » (KeyNotFoundException dans LuaCrafting.ToLuaRecipe, appelée par la file de fabrication). Les deux sens sont maintenant publiés.

## AI 0.30.7 — le cristal miné donne du cristal

- Cristal bleu miné jamais stocké et icône de pierre/fer au-dessus de la tête : la roche cristalline (voxel 38) donnait la ressource d'une autre roche (données du studio). Au chargement, le plugin corrige la fiche du bloc (BlockInfo.ResourceKey → RawResources.RawBlueCrystal, et sa ressource → cristal bleu). Journal : « [Cristaux] blocs de cristal : … donnait … → cristal bleu brut ».

## AI 0.30.6 — démolition des échelles

- Un plan de démolition posé sur une échelle n'était jamais exécuté : ses cases d'accès sont dans le vide (échelle en hauteur, cases de l'échelle occupées depuis 0.25.1). Une fois le plan validé, le plugin l'exécute lui-même après 2 s (Blueprint.MorphToObject, comme à la fin du travail d'un ouvrier) : l'échelle disparaît et ses planches sont rendues (démolition remboursée). Hôte seulement.

## AI 0.30.5 — menu de la fournaise magique

- Menu de fabrication cassé (« attempt to index a nil value », Data_Operable.lua) : la fournaise magique était annoncée au Lua comme atelier « CsrMagicFurnace » alors que sa recette n'avait pas pu être publiée, donc sans fiche d'atelier. Elle n'est annoncée que si la recette l'est ; côté Lua, un type d'atelier sans fiche retombe sur celui du jeu (la fournaise).

## AI 0.30.4 — fournaise magique reconnaissable, cristaux sur palette

- Icônes de la fournaise magique et du cristal purifié : dessinées par le plugin (fournaise de pierre à la bouche bleue surmontée d'un cristal ; cristal taillé clair avec halo). La copie teintée des icônes du jeu donnait une image vide.
- Fournaise magique : grappes de cristaux bleus sur le dessus et aux angles (plan et structure), en plus de la teinte : elle ne se confond plus avec la fournaise.
- Palettes : le jeu n'a pas d'affichage pour le cristal bleu sur une palette (elle paraissait vide). Chaque palette pose maintenant sur son plateau autant de cristaux que d'unités stockées (jusqu'à 16), modèle et matière du cristal brut ; plus clairs pour le cristal purifié.
- Portail : si le coût ne peut pas être changé, le journal liste les méthodes disponibles (diagnostic).
- Recettes : les valeurs Lua ajoutées sont créées avec le même descripteur d'énumération que celles du jeu (avant : « énumération non enregistrée », la recette n'apparaissait pas).
- Cristal purifié : sa description garde les propriétés du cristal (encombrement, stockage…) ; seul le cristal bleu est remplacé.

## AI 0.30.3 — coût du portail

- Le portail ne coûtait rien (journal : « StoneBlock -> 2 → » vide) : Description.Set(adjectif, quantité) ne modifie qu'un adjectif déjà présent. On l'ajoute d'abord (Set(adjectif)), puis on règle la quantité. Même correction pour la description du cristal purifié.

## AI 0.30.2 — correctif chargement (fournaise magique)

- Erreur de chargement de partie : « bad argument #1 to 'GetRecipeInfo' (userdata expected, got number) » (Data_Recipe.lua) : la recette ajoutée était publiée en nombre, le jeu attend une valeur d'énumération C#. Elle est maintenant de même type que les recettes du jeu (et rien n'est publié si ce n'est pas possible).
- Cristal purifié : l'objet prévu par le studio (BuildResources.PurifiedBrimstone) n'existe pas. Nouvel objet RawResources.CsrCristalPurifie : copie du cristal brut, plus clair et lumineux, un peu plus petit, décrit comme « cristal purifié ». Produit par la recette.

## AI 0.30.1 — icônes des nouveautés

- Nouvelle fonction Lua CsrIcon(nom) (le Lua garde l'icône du jeu si le plugin manque) :
  - « fournaise » : icône de la fournaise teintée bleu cristal (menu Structures, atelier) ;
  - « purifie » : icône du cristal bleu éclaircie, avec halo (cristal purifié : ressource, palette, recette, au-dessus de la tête) ;
  - « portail » : arche dessinée (bois + voile de cristal) ;
  - « echelle » : icône dessinée de l'échelle (déjà utilisée par l'échelle et la demi-échelle).
- Bilan : échelle, demi-échelle, fournaise magique, portail, cristal bleu (icônes du jeu), cristal purifié et bouton de tri ont tous une icône (patches/icon_lua.py).

## AI 0.30.0 — portails de téléportation

- Nouvelle structure « Portail » (menu Structures, groupe des protections magiques) : arche en bois des planches avec un voile de cristal bleu, posée au sol (copie de la statue de chevalier). Coût : cristal purifié ×2 + bloc de pierre ×2 (réglages Cristaux / PortailCristauxPurifies, PortailBlocsDePierre).
- Réseau : tous les portails construits sont reliés entre eux. Chaque portail a une case d'entrée praticable à côté de lui ; le calcul de chemin passe par les portails quand c'est plus court (poids 30).
- Passage : un Bricktron arrivé sur l'entrée d'un portail, dont le prochain point est l'entrée d'un autre, est transporté d'un coup, avec l'effet de bris de cristal aux deux bouts.
- Patch Lua : entrée « CsrPortail » de Meta_Structure.lua (patches/portal_lua.py).
- Journal : réseau (portails, entrées), passages (1 ligne par minute au plus), coût.

## AI 0.29.0 — fournaise magique (première version)

- Nouvelle structure « Fournaise magique » (menu Structures, à côté de la fournaise) : copie de la fournaise, matières teintées bleu cristal. Elle se chauffe au soufre comme la fournaise.
- Recette « Cristal purifié » (créée avec le système de recettes du jeu) : cristal bleu ×4 (réglage Cristaux / CristauxParPurification) + chaleur → 1 cristal purifié (adjectif PurifiedBlueCrystal prévu par le studio).
- La fournaise magique n'offre que cette recette ; la fournaise normale garde fer et verre (Lua : CsrOperableType, entrée « CsrMagicFurnace » de Meta_Operable).
- Lua : recette n° 100 et ressource n° 100 publiées (globales CsrRecipeCristal / CsrResourceCristal, aucune erreur si le plugin manque). Fichiers : Meta_Operable, Meta_Recipe, Meta_Resource, Meta_Structure, Data_Operable (patches/furnace_lua.py).
- Journal : recette créée, publication Lua, objet produit.

## AI 0.28.2 — icône du cristal bleu porté

- Au-dessus de la tête d'un Bricktron qui porte du cristal bleu, le jeu affichait l'icône de la pierre ou du fer : la fiche AdjectiveInfo du cristal bleu (données du studio, jamais finie) pointe vers une autre icône. Le plugin renvoie l'icône de cristal bleu brut (et celle de cristal sur palette pour l'icône « stockée »), pour BlueCrystal / RawBlueCrystal / BlueCrystalChunck.
- Journal : icône remplacée (ancienne → nouvelle), une fois par ressource.
- Modèles 3D vérifiés (journal 0.28.1) : le cristal brut au sol a son modèle (même forme que le cristal orange, matière bleue « GarnotteCrystalBleu ») ; morceau de cristal et cristal porté aussi.

## AI 0.28.1 — textes du cristal bleu

- Infobulles : « Garder le cristal bleu » (carrières et tunnels, fichiers Task_Quarry/Tunnel_KeepBlueCrystal.lua) ; description du cristal bleu (le jeu affichait la blague du studio « Y revient-tu ou y revient-tu pas?? ») ; textes du futur cristal purifié. Français, anglais et master.csv (notes/crystal_text.py).
- Liste des ressources : le cristal bleu y est déjà prévu (ressource n° 7, icône du jeu) ; il apparaît dès qu'il y en a en stock.
- Journal : modèles 3D du cristal présents dans le jeu (au sol, porté, sur palette).
- Exporter-MAJ : inclut maintenant les fichiers de langue modifiés (Info\Languages).

## AI 0.28.0 — tri du cristal bleu

- Carrières et tunnels : nouveau bouton « Garder le cristal bleu » (icône de cristal bleu brut), à côté de pierre / fer / cristal orange. Activé par défaut (chantiers existants compris) ; décoché, les blocs de cristal bleu sont détruits au lieu d'être ramassés.
- Technique : DigGoal.MustOverkill (postfix) pour les ressources RawBlueCrystal / BlueCrystalChunck ; drapeau 8 inversé (8 = ne pas garder) pour ne rien changer aux chantiers existants. Patch Lua 3f (GameMenu.lua).

## AI 0.27.1 — correctif écran blanc

- Écran blanc au chargement : la demi-échelle recevait la même clé de fabrique que l'échelle (« CsrEchelle ») → deux réserves d'objets sous la même clé (ObjectPoolSingleton.GeneratePools). Chaque objet reçoit maintenant sa propre clé.
- Cristaux : activation seulement une fois la configuration du terrain prête (plus d'avertissement en boucle) ; message d'erreur détaillé une seule fois.

## AI 0.27.0 — cristaux magiques, étape 1 : les filons

- Réactive les filons de cristal bleu prévus par le studio (voxel 38 « RocheCristal », bruit Noise.BlueCrystalNoise, réglage de mode « blueCrystalDeeplayer » qu'aucun mode n'activait). Ils apparaissent dans la couche profonde quand on creuse, y compris sur une carte existante (zones pas encore creusées).
- Réglages : Cristaux / CristauxBleus (activé), Cristaux / Seuil (0 = rareté du jeu ; plus bas = plus de cristaux).
- Journal : « [Cristaux] filons de cristal bleu activés (seuil, profondeur) ».

## AI 0.26.0 — demi-échelle

- Nouvelle structure « Demi-echelle » (menu Structures, à côté de l'échelle) : 1 bloc de haut, 1 planche, même bois et mêmes montants que l'échelle. Elle se pose sur ou sous une échelle et termine une colonne pile au ras du mur.
- Colonnes : la hauteur de chaque pièce (2 ou 1) est prise en compte pour relier le pied et le haut.
- Pose : une demi-échelle doit avoir son unique case de mur pleine (pas de pose dans le vide).
- Patch Lua 3d : entrée « CsrDemiEchelle » dans Meta_Structure.lua.

## AI 0.25.1 — chutes en haut des échelles

- Les cases de l'échelle restent occupées (comme le tableau d'origine) : les Bricktrons qui marchent sur le dessus du mur ne mettent plus le pied dans le haut d'une colonne qui dépasse du mur, d'où ils tombaient. La montée et la descente restent pilotées par le plugin. Ancien comportement : réglage Echelle / CasesTraversables.
- Haut de colonne : la case d'arrivée est maintenant la plus basse posée sur le dessus du mur (avant : la première trouvée, qui pouvait flotter au-dessus du mur quand la colonne dépasse). Pied : devant l'échelle ou sous une échelle suspendue, jamais dans l'échelle.
- Animation : arrêt sur l'échelle un peu sous le bord, puis le Bricktron se hisse pendant le clip d'arrivée (et passe le bord en se baissant en descente).

## AI 0.25.0 — échelle : finitions

- Raccords : les montants s'arrêtent pile au bord de chaque échelle (plus de chevauchement de 4 cm) ; une colonne d'échelles empilées paraît d'un seul tenant.
- Transitions : saisie de l'échelle (clips « Ladder_GoingUp_Start » / « Ladder_GoingDown_Start », le Bricktron s'arrête le temps de l'attraper), cycle de montée/descente, puis arrivée (« Ladder_GoignUp_End » / « Ladder_GoingDown_End », dernier pas à la vitesse du clip).
- Ordre direct : Bricktron(s) sélectionné(s) + clic sur une échelle reliée → ils empruntent l'échelle jusqu'à l'autre bout de la colonne (en haut s'ils sont en bas, au pied s'ils sont en haut). Fonctionne pour un clic sur l'objet (« aller vers ») et pour un point touché sur l'échelle ; un clic au sol au pied de l'échelle reste un ordre normal. Maj (file d'ordres) est conservé.
- Journal : objet porté pendant la montée, ordres « emprunte l'échelle ».

## AI 0.24.2

- Animation d'échelle : le contrôleur d'animation n'a plus d'état « Ladder_Cycle » (journal : introuvable), seuls les clips existent. Le plugin les joue directement sur le Bricktron (lecture de clip Unity) pendant la partie verticale : Ladder_Cycle_GoingUp en montée, Ladder_Cycle_GoingDown en descente ; à la fin, le contrôleur du jeu reprend la main.

## Perf 0.8.2 — erreur au chargement d'une partie

- Cause (journal du jeu, 5/12) : la réserve Lua (1 048 576 cases au départ) était vérifiée une fois par seconde ; au chargement de l'interface, le jeu a créé plus de 262 144 valeurs Lua dans une seule image → réserve pleine (1 048 578 cases demandées) → IndexOutOfRangeException dans HeapAllocatedDynValue.Allocate → erreur de chargement.
- Correction : contrôle aussi pendant les allocations (toutes les 4 096), agrandissement immédiat (×2) quand il reste moins de la moitié de la marge.

## AI 0.24.1

- Animation d'échelle : les clips du studio existent (Ladder_Cycle_GoingUp/GoingDown, débuts et fins), mais le contrôleur restait sur la course, faute de transition depuis la marche. Le plugin entre maintenant directement dans l'état « Ladder_Cycle_GoingUp » ou « GoingDown » pendant la partie verticale, puis ramène le Bricktron à son animation d'avant (marche, port de charge).
- Journal : état d'animation trouvé (calque et nom).

## AI 0.24.0 — animation d'échelle

- Le contrôleur d'animation des Bricktrons a gardé l'échelle du studio (paramètres « IsGrabbingLadderFromBottom/Top », état Ladder, mouvement Movement.Ladder). Pendant la partie verticale de la montée ou de la descente, le plugin déclenche cette échelle d'origine (UseLadder, destination = haut ou bas de l'échelle) ; à défaut, il règle directement les paramètres d'animation. Le déplacement reste tenu par le plugin.
- Journal : paramètres et clips d'échelle trouvés, méthode utilisée, animation réellement jouée pendant la montée.

## AI 0.23.8

- Échelle : elle reprend maintenant le vrai matériau des planches du jeu (« Plank », shader Castle Story, texture Planks_Diffuse avec relief et reflets) et la zone de texture d'une planche : même teinte et mêmes finitions que les planches portées et posées. Le bois généré ne sert plus qu'en attendant que ce matériau soit chargé.
- Journal : « bois des planches repris » avec la zone de texture utilisée.

## AI 0.23.7

- Échelle : bois généré plus proche des planches du jeu (brun doré plus soutenu, veines sombres marquées).
- Journal : diagnostic des textures de bois chargées et des propriétés du shader « Castle Story » sur les palettes et objets en bois, pour reprendre ensuite la vraie texture des planches.

## AI 0.23.6

- Échelle toujours noire : le matériau de la palette n'a pas de texture propre (le jeu la lui donne autrement), le plugin ne pouvait donc ni la lire ni la reproduire. L'échelle a maintenant son propre matériau : copie d'un matériau texturé du tableau d'origine (même éclairage), avec une texture de bois générée couleur des planches (brun doré, veines dans la longueur). Le matériau est réappliqué chaque seconde sur les échelles construites.
- Journal : matériaux trouvés sur le tableau et base retenue.

## AI 0.23.5

- Échelle noire : le bois était pris sur la plus grande face de la palette, qui tombait sur une zone sombre de la texture. Le plugin lit maintenant la texture de la palette et choisit la face dont la couleur ressemble le plus à une planche (brun clair), resserrée sur une seule planche. Il ne force plus de couleur de sommet.
- Journal : couleur du bois retenue.

## AI 0.23.4

- Échelle : un Bricktron qui arrive à une case du bout de l'échelle (au pied ou sur le dessus du mur) s'y engage tout de suite, au lieu d'essayer d'aller en ligne droite vers l'autre bout et de tourner autour jusqu'à tomber pile sur la bonne case.

## AI 0.23.3

- Échelle : la montée n'avançait pas (le jeu replaçait le Bricktron à chaque image selon son animation, puis le plugin le posait d'office au bout de 20 s). Le plugin tient maintenant lui-même la position et suspend le déplacement par animation du jeu pendant la montée ou la descente.

## AI 0.23.2

- Échelle : la hauteur des pieds du Bricktron est conservée en haut comme en bas (plus de décalage d'une demi-case à l'arrivée) ; il s'oriente dans le sens de la marche pour rejoindre l'échelle, puis face au mur pendant la montée ou la descente.
- Journal : chaque montée/descente (départ, arrivée, durée) et, quand un Bricktron vise l'échelle depuis la mauvaise case, sa position exacte.

## AI 0.23.1

- Échelle accrochée au-dessus du sol : le pied de la colonne est cherché jusqu'à 4 cases plus bas (sous l'échelle ou juste devant). Le haut aussi, avec plus de tolérance.
- Journal : quand une colonne n'est pas reliée, le contenu des cases autour du pied ou du haut du mur est affiché.

## AI 0.23.1

- Échelle accrochée au-dessus du sol : le pied de la colonne est cherché jusqu'à 4 cases plus bas (sous l'échelle ou juste devant). Le haut aussi, avec plus de tolérance.
- Journal : quand une colonne n'est pas reliée, le contenu des cases autour du pied ou du haut du mur est affiché.

## AI 0.23.0 — échelles utilisables

- Une colonne d'échelles construites contre un mur relie désormais le pied de la colonne au dessus du mur : le calcul de chemin peut l'emprunter (dans les deux sens).
- Les Bricktrons montent et descendent l'échelle face au mur (déplacement piloté par le plugin, contrôles de sol suspendus pendant la montée).
- Journal : « [Échelle] colonne … reliée à … » ou la raison du refus (pas de sol au pied / au-dessus du mur), et un bilan des passages toutes les 2 minutes.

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

## 28/11/2026 – Nouveau chantier à chaque construction (Lua)
- Constat : `BlueprintPlacementPicker.PlaceBlueprint` envoie chaque plan au chantier actuellement sélectionné
  (`UIGameObserver.projects.CurrentSelected`). Dans `GameMenu.lua`, les boutons « Blocs » et « Structures » font :
  « si un chantier Bâtir est sélectionné → on continue dedans ». Or un chantier qui vient d'être créé reste
  sélectionné : toutes les constructions suivantes s'y ajoutaient.
- Correction (`Info/Lua/LUI/Menus/GameMenu.lua`, fichier Latin-1/CRLF conservé) : on retient le chantier sélectionné
  automatiquement après sa création ; « Blocs »/« Structures » créent alors un nouveau chantier. Pour agrandir un
  chantier existant : le choisir dans la liste des tâches, puis « Blocs ».
- Sauvegarde : `notes/backup/GameMenu.lua.orig`. Ajouté à `patches/Appliquer-Patchs.ps1` (vérifié identique à l'octet).
- Diag 0.7 : F8 indique aussi l'origine des gros tableaux et des `WeakReference` (plafond 20 M objets / 60 s).

## 28/11/2026 – Chantiers (suite) : vraie cause côté C# ; nettoyage des références faibles Lua
- Constat : `InputModeController.BricksModeButtonPressed` / `StructuresModeButtonPressed` / `BlueprintModeButtonPressed`
  reviennent au **dernier chantier Bâtir utilisé** (`UIGameObserver.projects.LastSelectedBuild`) et n'en créent un
  nouveau (`UNetGroupe.CallCmdCreate`) que s'il n'en existe aucun. La correction Lua seule ne suffisait donc pas.
- Plugin IA 0.4 : transpiler sur ces 3 méthodes, la lecture de `LastSelectedBuild` renvoie « aucun » → le jeu crée
  un nouveau chantier (réglage `NouveauChantierAChaqueFois`).
- `GameMenu.lua` : le bouton de la bibliothèque de blueprints suit la même règle (nouveau chantier, puis ouverture
  automatique de la bibliothèque) sauf si le chantier a été choisi dans la liste des tâches. Script de patchs mis à jour
  (vérifié identique à l'octet).
- Comptage F8 (7,2 M objets, complet) : **1 070 221 `WeakReference`**, détenues par `Script._childClosures` (887 244)
  et `Script._childTables` (182 977) — MoonSharp modifié par le studio : une référence faible vers chaque fonction/table
  Lua jamais créée, jamais retirée. Autres gros postes : bytecode Lua (`Instruction` x1,8 M), `String` x605 000.
- Plugin Perf 0.2 : retire toutes les 20 s les références faibles mortes de ces listes (seuls RegisterClosure/
  RegisterTable/DeregisterTable/_Kill y accèdent, sans mémoriser de position — vérifié dans l'IL).

## 28/11/2026 – Correctif : menu de construction qui se rouvrait sans arrêt
- Cause : bug d'origine dans `InputModeController` — à chaque image, les drapeaux `bricksPanelButtonPressed` et
  `structuresPanelButtonPressed` sont remis à zéro, mais pas `blueprintsPanelButtonPressed`. Le Lua d'origine n'appelait
  jamais `BlueprintsPanelButtonPressed` ; notre bibliothèque de blueprints l'appelait → drapeau bloqué, le jeu
  « réappuyait » sur Blueprints à chaque retour en mode commande (menu rouvert, chantier resélectionné).
- `GameMenu.lua` : la bibliothèque crée son chantier via `BricksPanelButtonPressed` (bien remis à zéro).
- Plugin IA 0.4.1 : `blueprintsPanelButtonPressed` est remis à zéro dès qu'il est utilisé (préfixe sur
  `BlueprintModeButtonPressed`).

## 28/11/2026 – Bibliothèque de blueprints : règle simplifiée
- L'ouverture automatique de la bibliothèque après création du chantier ne fonctionnait pas (le jeu repasse en mode
  Blocs à la fin de la création et referme la bibliothèque). Retirée.
- Nouvelle règle (`GameMenu.lua`, `CsrContinueSelectedBuild`) : un chantier sélectionné automatiquement mais encore
  VIDE (aucune tâche) est réutilisé ; s'il contient déjà des plans, Blocs/Structures/Blueprints créent un nouveau
  chantier. Un chantier choisi dans la liste des tâches reste toujours modifiable.
- Nouveau blueprint dans son propre chantier : 1er clic sur Blueprints = nouveau chantier, 2e clic = bibliothèque.

## 28/11/2026 – Démolition remboursée (plugin IA 0.5, non encore testé)
- Constat : la démolition d'une structure se termine par `Blueprint.MorphToObject` (plan « anti ») qui libère l'objet
  (`ObjectPoolSingleton.Release`) ; à la libération, `Recepteur.Wipe` détruit le contenu stocké ; aucun matériau rendu.
  Le jeu possède `SpillContentOnDeath` (contenu renversé à la mort) mais seulement sur certains objets.
- `mods/AI/Demolition.cs` : les structures visées par un plan de démolition du joueur sont marquées (même règle que
  `BuildGoal.AntiBlueprintNode` / `Blueprint.MorphToObject`). Juste avant leur libération
  (`ObjectPoolSingleton.GameObjectBeforeReleasedSignal`) : `Recepteur.DropAll()` (contenu au sol) + 100 % des
  matériaux du plan d'origine (capacité du `Recepteur` du plan dont `BlueprintResult` = la structure), posés avec
  `Recepteur.ScatterObjects`. Côté hôte uniquement. Blocs/murs et destructions ennemies non concernés.
- Réglage : `Construction.DemolitionRemboursee`.

## 28/11/2026 – Livraison des matériaux portés (plugin IA 0.5.1, non encore testé)
- Constat : `BuildGoal.IsMatchFor` refuse un bloc quand l'ouvrier n'a pas la place de *ramasser* le matériau
  (`labor.recepteur.HasRoomFor(labor.Find(...))`), même s'il porte déjà ce qu'il faut. Mains pleines, tous les blocs
  sont refusés → tâche Inactif → `IdleProject.DecideWhatToDo` : « porte quelque chose → va ranger ». D'où les planches
  posées sur les palettes au milieu d'un chantier prioritaire.
- `mods/AI/Livraison.cs` : postfix sur `IsMatchFor` (accepte le bloc si ce qu'il porte y rentre et que les autres
  vérifications du jeu passent) + prefix sur `IdleProject._GetInstruction` (un membre d'un chantier Bâtir encore en
  cours garde ses matériaux 8 s avant de les ranger).
- Réglages : `Construction.LivrerCeQuIlPorte`, `Construction.GarderMateriauxSecondes`. Journal : lignes `[Livraison]`.
- Correctif de compilation de `Demolition.cs` (Slinq → `.ToList()`).
- Démolition, correctif : `Recepteur.DropAll` ne fait que déplacer les objets, la fin de l'opération arrive après la
  libération de la structure, qui efface le contenu (test : palette avec 2 rondins → seule la planche rendue). Le contenu
  est désormais relevé avant la destruction et recréé au sol, comme les matériaux.

## 29/11/2026 – Noms de chantiers (plugin IA 0.6, non encore testé)
- `mods/AI/ProjectLabels.cs` : ajoute `Project.CsrSummary(project)` côté Lua (postfix sur `Project.RegisterClass`) :
  liste des plans d'un chantier (`BuildGoalProvider.TrackedBlueprints`, regroupés par type, du plus fréquent au moins).
- `Menu_TaskList.lua` : le titre devient « Bâtir 3 - Palette x2, Poutre x10 » (2 types max, « +N » au-delà ; noms
  traduits via `Meta.Structure`/`Meta.WoodBlock`/`Meta.StoneBlock`). Recalculé seulement quand le nombre de tâches change.
- `patches/Appliquer-Patchs.ps1` mis à jour (sortie vérifiée identique à la copie de travail).

## 29/11/2026 – Chargement : tas mémoire agrandi d'avance (plugin Perf 0.3, non encore testé)
- Constat (journal du 29/11, 09:53) : au moment « level ready », deux gels de ~11 s, chacun avec 12 passages du
  ramasse-miettes ; puis ~35 gels de 200-350 ms avec 1 passage chacun pendant la première minute.
- Mono 5.6 (Boehm) n'expose aucun réglage (seul `GC_DONT_GC` est lu) et `GC_INITIAL_HEAP_SIZE` est ignoré.
  Le tas ne rétrécit jamais : `Memoire.TasMinimalMo` (2048 par défaut) le fait grandir une fois au démarrage en
  allouant puis relâchant des tableaux de 16 Mo, pour laisser de la marge pendant le chargement.
  Taille mesurée par `mono_gc_get_heap_size` (exportée par mono.dll). Jeu 64 bits (vérifié).

## 29/11/2026 – Ordre de construction (plugin IA 0.7, non encore testé)
- Problèmes signalés : blocs devenus inaccessibles, Bricktrons qui se murent, construction « un peu partout ».
- `mods/AI/Ordre.cs`, ajouté à la fin de `BuildGoal.PriorityFor` :
  - Dernier accès : pour chaque case du bloc, `VolumeRegistry.VolumesWithPropertyAt(case, VProperty.access)` donne
    les plans voisins qui s'en servent comme position de pose. Si l'un d'eux n'a plus aucune autre case d'accès libre
    (ni occupée, ni plan), le bloc reçoit `-PenaliteDernierAcces` (300 ; 1 étage = 10). Cache 1 s par bloc ; les
    structures de plus de 8 cases sont ignorées.
  - Continuité : bonus jusqu'à `BonusContinuite` (30) pour un bloc proche du dernier pris par l'ouvrier
    (`BuildGoalProvider.ReactToAcceptedGoal`), seulement à hauteur égale ou plus bas ; nul à `RayonContinuite` (8).
- Journal : lignes `[Ordre]` chaque minute.
- Noms de chantiers, retour du test : trop de texte dans la case. Le titre redevient « Bâtir 3 - 12 » ; la liste
  complète (10 types max) s'affiche dans un panneau au-dessus de la case quand la souris la survole (l'infobulle
  « Sélectionner » du jeu est alors masquée pour ne pas se superposer). Script de patch réécrit en 3 remplacements.

## 29/11/2026 – Rangement des armes (plugin IA 0.8, non encore testé)
- Constat (IL de `ToolRack`, `ToolRack.KitCount`, `PickupBonuses`) : le rangement d'une arme utilise
  distance - bonus, avec bonus = 15 si le râtelier manque de cet objet + 20 × `KitCount.Fullness`. Or
  `Fullness = 1 - (4 - kitsComplets) / 4` est calculé en entiers → 0 ou 1. Un râtelier vide (« il lui manque tout »)
  vaut donc un râtelier entamé : chaque arme part au plus proche → éparpillement. La reprise utilise 1 - Fullness.
  Les kits complets (`Knowledge.ClosestToolRackWithSpace`) prennent le râtelier le plus proche, sans bonus.
- `mods/AI/Rangement.cs` : `Fullness` = (armes + accessoires + chapeaux) / 12 ; pour un kit, choix parmi les mêmes
  râteliers (accessibles, avec de la place) en minimisant distance - `BonusRatelierRempli` (20) × remplissage.
- Réglages : `Rangement.CorrigerRemplissageRateliers`, `Rangement.BonusRatelierRempli`. Journal : `[Rangement]`.
- Outil : `tools/ildasm.py`, mini-désassembleur IL (lit le code du jeu sans ILSpy, donc sans prendre l'écran).

## 29/11/2026 – Correctifs « dernier accès » et « livraison directe » (plugin IA 0.8.1, non encore testé)
- Journal de 10 h 37 : 0 bloc retardé, 0 livraison directe. Cause probable : le jeu lit le récepteur, le plan et le
  volume d'un bloc par les propriétés `GameComponent.recepteur` / `.Blueprint` / `.volume` (vu dans l'IL de
  `BuildGoal.IsMatchFor` et `AdjacentLower`), alors que j'utilisais `GetComponent<…>()` sur le même objet.
- Ordre : en plus du registre (`VProperty.access`), recherche directe des plans voisins (3×3×3) dont l'accès contient
  la case. Journal enrichi : blocs vérifiés, sans case, voisins trouvés.
- Livraison : le journal compte les raisons de refus (ne rentre pas, plan non valide, inaccessible…).

## 29/11/2026 – Sauvegarde et mesure du chargement (Perf 0.4, Diag 0.8, non encore testés)
- Sauvegarde : la miniature `thumbnail.png` faisait 9 Mo (`Asset_Map.Disk_WriteThumbnail` encode la capture plein
  écran telle quelle). Perf la réduit à `Sauvegarde.LargeurMiniature` (640 px) par le GPU (`Graphics.Blit` +
  `ReadPixels`) avant l'encodage, et journalise le temps. En cas d'erreur, la miniature d'origine est gardée.
- Chargement : les gels restants (7,7 s + 6,5 s) se produisent avec 0-1 passage du GC, c'est donc du calcul.
  Diag chronomètre maintenant chaque étape de `Brix.Engine.GameLoader` (MoveNext des coroutines) et recopie les
  jalons du profileur du jeu (`Brix.Utils.LoadingProfiler.AddEntry` : TerrainLoaded, LevelLoaded, LevelReady…).
- Outils : `tools/strref.py` (méthodes qui utilisent une chaîne), `tools/fields.py` (champs d'un type).

## 29/11/2026 – Vitesses de jeu (plugin IA 0.9, non encore testé)
- IL de `ClockConfig` : `ClockSpeedMap` associe chaque vitesse à une échelle de temps (normal 1, double 2, …) ;
  `MenuCalls.ToggleSpeedX2` → `ClockConfig.ToggleClockSpeed(2)` bascule normal/double (forcé à normal en multijoueur).
- `mods/AI/Vitesse.cs` : prefix sur `ToggleClockSpeed` ; chaque clic remplace la valeur de « double » par x2, x3,
  x4 (`Vitesse.VitesseMax`), puis revient à x1 par le chemin d'origine. Pause/reprise et règle multijoueur conservées.
- `GameMenu.lua` : le bouton affiche « Vitesse x3 » (fonction Lua `CsrSpeedLabel`, ajoutée par le plugin) ;
  section 3c du script de patch.

## 29/11/2026 – Bricktrons bloqués (plugin IA 0.10, non encore testé)
- Le menu « Alertes » du jeu est vide (jamais terminé). `mods/AI/Bloques.cs` : bandeau IMGUI en haut de l'écran
  « N Bricktrons bloqués — F7 ou clic pour aller voir ».
- Détection : postfix sur `BuildGoal.IsMatchFor` (un refus vérifié par seconde et par ouvrier via
  `CanReachWithKnowledge`) et sur `BuildGoalProvider.ReactToAcceptedGoal`. Bloqué = depuis `DelaiSecondes` (30) :
  ≥ 3 refus « inaccessible », aucun bloc accessible, aucun bloc pris, et toujours en recherche.
- Aller voir : `UIGameSelector.Select(bricktron)` puis `CameraScript.FocusOnTarget()` (centre sur la sélection).

## 29/11/2026 – Crash au chargement (Perf 0.4.1)
- Crash 11 h 15 (`2026-11-29_111544`) : `mono_gc_out_of_memory` pendant le chargement des menus Lua, alors que
  seuls ~1,16 Go étaient utilisés sur ~2 Go de tas. `mono.dll` contient « Too many heap sections: Increase MAXHINCR or
  MAX_HEAP_SECTS » : Boehm a un nombre fixe de sections de tas. L'agrandissement d'avance du tas (Perf 0.3) se faisait
  par blocs de 16 Mo → ~128 sections, plus celles du jeu → limite atteinte.
- Correctif : blocs de 512 Mo (4 sections pour 2 Go).
- Au passage (Diag 0.8) : `LoadGameObjects` 1,3 s, `StartStep` 1,2 s, construction du terrain ~3,7 s (21,7 → 25,4 s).

## 29/11/2026 – Ramassage limité au besoin (plugin IA 0.11, non encore testé)
- IL : `BuildGoal.GetWorkNode` → `PickUpNode.FindAndPickUp(ouvrier, récepteur du bloc, 20)` → `NodeFindAndPickUp` →
  `TakeSome` → `Transaction.StoreEverything(objet, ouvrier, 20)` : l'ouvrier prend tout ce qu'il peut porter (≤ 20),
  sans regarder le besoin du bloc ; le surplus repart au rangement.
- `mods/AI/Ramassage.cs` : prefix sur `FindAndPickUp(Labor, Recepteur, int)` (retient le bloc) et sur
  `NodeFindAndPickUp(Labor, int, GameObject)` (quantité ramenée à la place libre du bloc pour ce type d'objet, lue
  dans `Recepteur.CurrentCapacity`). Réglage `Construction.PrendreSeulementLeNecessaire`. Journal `[Ramassage]`.
- Ramassage (IA 0.11.1) : en plus du bloc visé, la quantité couvre jusqu'à `BlocsVoisinsEnPlus` (3) blocs voisins du
  même chantier (`BuildGoal.Provider.TrackedBlueprints`), à moins de `RayonBlocsVoisins` (4) cases, qui attendent le
  même matériau et ne sont pas déjà pris par un autre ouvrier ; du plus proche au plus loin. Toujours plafonné par
  la quantité d'origine (ce qu'il peut porter).

## 29/11/2026 – Palettes et raccourcis de priorité (plugin IA 0.13, non encore testé)
- Palettes : `PickupBonuses.Init` donne aux poids de rangement (Presence, Ratio) : pierre et bûches (10, 30), toutes les
  autres ressources (10, 0) → aucune préférence pour une palette entamée (planches, fer, blocs, verre, rouages…).
  Postfix : `Ratio` porté à `Rangement.BonusPaletteRemplie` (30) pour tout. La reprise préférait déjà la palette
  la moins remplie (1 - ratio).
- Priorités : `Priorites.cs`, touches `Raccourcis.MonterPriorite` / `BaisserPriorite` (pavé numérique + / -) sur le
  chantier sélectionné, via `UNetGroupe.CallCmdRaisePriority` / `CallCmdLowerPriority` (comme les boutons du jeu).

## 29/11/2026 – Menu de réglages en jeu
- `mods/ConfigManager` : copie de la source de BepInEx.ConfigurationManager (LGPL-3.0, commit indiqué dans
  `src/VERSION_SOURCE.txt`, compatible BepInEx 5 / Unity 5.6) + `build.bat` qui la compile (dépendances NuGet
  téléchargées au premier build) et l'installe dans `work\Castle Story\BepInEx\plugins\ConfigurationManager`.
  En jeu : F1 → tous les réglages des plugins Castle Story Rework, avec leurs descriptions.

## 29/11/2026 – Réparation sur toute la carte (plugin IA 0.14, non encore testé)
- IL : `RepairGoalProvider.OnDataChange` → `SetVolume(Bounds)` : la tâche Réparation parcourt toutes les cases du cube
  autour de sa balise ; `RepairProject.IsInRange` = ces bornes. Le jeu tient pourtant la liste des briques abîmées
  (`BlockEngine.BlockTracker.DamagedBlocks`).
- `mods/AI/Reparation.cs` : `SetVolume` reçoit une énumération paresseuse des positions de `DamagedBlocks` (relue à
  chaque tour de la boucle) ; `IsInRange` vrai. Une seule tâche Réparation couvre la carte, coût ∝ nombre de dégâts.
  Réglage `Reparation.SurTouteLaCarte`.

## 29/11/2026 – Installateur en un clic
- `Installer.bat` / `Installer.ps1` : trouve Castle Story dans Steam (registre + bibliothèques), copie le jeu dans
  `..\CastleStoryRework-jeu` (refuse toute destination dans steamapps), installe BepInEx (copie depuis
  `work\Castle Story` ou zip `-BepInExZip`), compile IA / Perf / Diag (`-p:GameDir=` pointant sur la copie) et
  ConfigurationManager, puis lance `patches\Appliquer-Patchs.ps1`. Options `-Dest`, `-Source`, `-SansDiag`, `-Force`.
- Archers : flèches illimitées dans Castle Story (seules les catapultes ont des munitions et vont déjà les chercher).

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

## 29/11/2026 – Mesures (Diag 0.10)
- Partie de 12 h 19 : patch Réparation appliqué ; « dernier accès » ne se déclenche plus à tort (0 sur ~100-200
  vérifiés/min) ; sauvegarde de 12 h 12 : `OnSave` 1,73 s (2,3-2,8 s avant la miniature réduite).
- Chargement : `StartStep` 7,2 s et un gel de 8,9 s, dont seulement ~0,5 s de chargement Lua. `StartStep` invoque
  les signaux LoadUI, LoadGamemode, LevelFirstReady, LevelSaveReady, GamemodeLoaded, LevelReady (×2),
  SoundEngineReady. Diag 0.10 chronomètre chaque `GameSignals.Invoke` (> 100 ms → journal, avec le nom du signal).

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

## 29/11/2026 – Regroupement des râteliers (plugin IA 0.15, non encore testé)
- Demande : quand un soldat ne peut plus ranger son équipement alors que les râteliers pourraient être réorganisés,
  un Bricktron doit les regrouper tout seul.
- `mods/AI/Rateliers.cs` : `Knowledge.ClosestToolRackWithSpace` renvoie null → demande en attente 2 min. Toutes les 3 s,
  plan : râtelier « donneur » le moins rempli dont chaque objet trouve place (`Recepteur.HasRoomFor`, exclusivités du
  jeu comprises) dans un râtelier au moins aussi rempli. Exécution par un ouvrier inactif les mains vides, via
  `IdleProject._GetInstruction` : `Order.Transfer.GoPickUpOne(objet)`, puis `Order.Transfer.GoStoreInto(cible)`.
  Réglage `Rangement.RegrouperRateliers`. Journal `[Râteliers]`.

## 29/11/2026 – Soldats : cibler les attaquants (plugin IA 0.16, non encore testé)
- IL : `LaborInstinct.FightableEnemy(out validEnemy, out isClose, out priority)` parcourt
  `Labor.GetClosestEnemies(aggro)` du plus proche au plus loin ; arrêt sur une cible de priorité ≥ 4, sinon garde la
  dernière combattable. Les dégâts passent par `ApplyDamage(valeur, attacker)` (blocs, structures, objets, Bricktrons).
- `mods/AI/Soldats.cs` : postfix sur ces `ApplyDamage` → attaquant noté ; postfix sur `FightableEnemy` → si un ennemi à
  portée a fait des dégâts depuis moins de `Soldats.MemoireAttaqueSecondes` (10) et se combat de la même façon,
  il devient la cible. Les cibles de priorité ≥ 4 du jeu sont conservées. Journal `[Soldats]`.

## 29/11/2026 – Menu de réglages en français
- `mods/ConfigManager` (fork local) : textes de l'interface traduits (boutons, filtres, astuces, raccourcis, Activé /
  Désactivé, Défaut…) ; `NomsFrancais.cs` donne un nom d'affichage français à chaque section et réglage des plugins
  IA / Perf / Diag et du menu lui-même. Les clés des fichiers .cfg ne changent pas (valeurs conservées).
- IA 0.16.1 (râteliers) : partie de 13 h 25 : 16 kits rangés normalement, aucune recherche sans résultat → le
  regroupement (lié à ce seul cas) ne se déclenchait jamais. Ajout du rangement de fond
  (`Rangement.RangerRateliersEnPermanence`, râteliers à moins de 6 objets sur 12 regroupés dans les plus remplis
  par les ouvriers inactifs) ; correction du plan (une cible pouvait recevoir un seul objet) ; journal des échecs.
- Vidangeur : le nettoyage périodique a tourné avec (unity=False, réserves=True, dotnet=False) en 1 ms : ce n'est pas
  lui qui faisait les 6 s de LevelReady. Mesure des autres abonnés à refaire en chargeant une sauvegarde.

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

## AI 0.17.0 — Échelle (prototype)
- Nouvelle structure « Echelle » (menu Structures, groupe des décorations murales), créée à l'exécution à partir du grand tableau : modèle généré (montants + barreaux), coût du grand tableau pour l'instant.
- À côté d'une échelle, un Bricktron chargé peut grimper (chemins : `SearchPathRequest.BranchEvaluator.CanCross` ; escalade : `Locomotion4.CanClimb`).
- Patch Lua 3d : entrée `Blueprints.CsrEchelle` dans `Meta_Structure.lua`.
- Réglage `[Echelle] Activer`.

## AI 0.17.1 — Échelle plus simple à poser, 20 blueprints
- Échelle : une seule case de mur pleine suffit pour la poser (le tableau exigeait tout le mur derrière lui) ; journal détaillé du modèle (composants, cases du volume, coût) pour les réglages suivants.
- Écran blanc au démarrage corrigé (clé héritée du tableau), icône dessinée par le plugin.
- Patch Lua 3e : 20 blueprints sauvegardés au lieu de 16.

## AI 0.17.2 — Limite de tâches
- Cause : chaque clic Blocs/Structures/Blueprints crée un chantier, et le jeu ne supprime un chantier vide que s'il n'a plus d'ouvriers (jamais en multijoueur à plusieurs dans une faction) : les chantiers terminés s'accumulaient jusqu'à la limite de 15.
- Ménage automatique : chantier Bâtir sans plan restant et non sélectionné → supprimé après 20 s (`[Chantiers] SupprimerVidesApresSecondes`).
- Limite portée à 30 (`[Chantiers] LimiteChantiers`).

## AI 0.18.0 — Palettes réservées
- Vérification : la commande « n'accepter que » (UNetProjectCmd.CmdStockpileAcceptOnly → Recepteur.MakeExclusive) est bien appliquée et sauvegardée, et les mods ne la contournent pas (rangement via HasRoomFor). Mais elle est passive : ce qui est déjà sur la palette y reste (palette bloquée), et personne ne va chercher la ressource demandée.
- Nouveau : des ouvriers inactifs retirent les autres ressources d'une palette réservée et y apportent la ressource demandée depuis les palettes non réservées (`[Rangement] PalettesReservees`).
- Journal : « [Palettes] Palette (n) n'accepte plus que : … ».

## AI 0.19.0 — Trajets sans zigzags
- Cause : le terrain de marche ne relie chaque case qu'à ses 4 voisines et la longueur se compte en pas de grille : une diagonale devient un escalier et tous les escaliers « coûtent » pareil → zigzags.
- Correctif : après la conversion du chemin (`PathUnroll.ConvertVoxelListToPath`), chaque coin d'escalier sur terrain plat devient une diagonale, si l'autre coin est une case de marche libre reliée normalement (jamais à travers l'angle d'un mur). Réglage `[Deplacements] LissageDiagonales`.

## AI 0.19.1 — Réparation visible chez l'autre joueur
- Bug du jeu d'origine : `PlacedBlockDamageReceiver.currentHpChanged` (rappel de la SyncVar des points de vie d'un bloc) n'applique l'aspect que si `_ready`, drapeau mis à vrai par le premier changement → le premier changement est avalé. Chez le client, un bloc abîmé avant son arrivée et réparé d'un coup restait fissuré.
- Correctif : `_ready` mis à vrai avant le rappel dès que le bloc est connu. À installer sur les deux PC.

## AI 0.19.2 — Fidélité à la tâche
- Cause : à chaque fin d'action (un bloc creusé, posé…), le Bricktron re-note les tâches. Chaque ouvrier présent coûte -1 (lui compris) et le bonus « tâche actuelle » ne vaut que +1 (+2 pour Bâtir) : à priorité égale il part dès qu'une autre tâche a un ouvrier de moins.
- Correctif : bonus « tâche actuelle » porté à 6 pour toutes les tâches du joueur (`[Priorites] FideliteALaTache`). Les priorités restent respectées.

## AI 0.19.3 — Bricktrons immobiles
- Cause principale (journal de la partie) : la « garde des matériaux » (8 s) immobilisait les Bricktrons chargés des dizaines de fois par minute sans jamais déboucher sur une livraison (« 0 livraison directe autorisée », blocs inaccessibles chargé). Supprimée (`GarderMateriauxSecondes` ignoré).
- Palettes réservées : l'objet ramassé change d'identité quand les ressources s'empilent → le transport était abandonné (0 apporté, 7 abandons). On vérifie maintenant ce que l'ouvrier porte.

## AI 0.19.4 — Bricktrons chargés : arrêts et à-coups
- Cause probable : un Bricktron chargé ne peut pas escalader (Interaction.CanClimb) ; son chemin, qui doit contourner par des pentes/escaliers, explore beaucoup plus de cases. Le jeu n'en calcule que 160 à 400 par image (AutonomyStatus.PathfindingBudget → SearchPathRequest.SearchPerUpdate) et le Bricktron attend sur place pendant le calcul.
- Correctif : budget par image ×4 pour les Bricktrons chargés (`[Deplacements] CalculCheminChargeMultiplicateur`).
- Mesure : toutes les 2 minutes, le journal compare les calculs de chemin libres/chargés (réussite, durée en images, cases explorées).

## AI 0.19.5 — Calcul des chemins accéléré (mesuré)
- Mesure 0.19.4 sur une partie : 150-330 calculs de chemin par 2 min, durée moyenne 51 à 149 images (max 1009 ≈ 16 s) pour seulement 150-425 cases explorées ; aucun calcul « chargé » (les ouvriers peuvent escalader chargés : hypothèse 0.19.4 fausse). Le Bricktron attend sur place pendant le calcul → arrêts, à-coups, pour tous.
- Causes : budget de 160-400 cases par mise à jour du Bricktron, et l'amélioration du chemin ne fait qu'une étape (un niveau de détail) par mise à jour.
- Correctif : budget ×4 pour tous les Bricktrons (`CalculCheminMultiplicateur`), jusqu'à 8 étapes d'amélioration enchaînées par mise à jour (`EtapesAmeliorationParMiseAJour`).

## AI 0.19.6 — Calcul des chemins sans attente
- Mesure 0.19.5 : 50-73 images par calcul en moyenne malgré un budget suffisant pour tout calculer en un tour → le temps vient des attentes : WorkLoop/ImproveLoop commencent chaque tour par Node.WaitForTicks(1), et un Bricktron n'est mis à jour qu'environ toutes les 15-25 images.
- Correctif : WorkLoop/ImproveLoop remplacés par Node.WaitForCondition (calcul dans la même mise à jour, nouvelle attente seulement si pas fini). Réglage `[Deplacements] CalculCheminSansAttente`.

## AI 0.19.7 — Journal des arrêts en marche
- Diagnostic « ils buggent devant les escaliers avec leur ressource » : toutes les 2 min, arrêts en marche (≥ 2 s sans bouger en suivant un chemin) et chemins bloqués (Locomotion4.PathBlockedAt), avec part chargés / sur marche ou pente / en escalade / autre Bricktron à moins d'1 m, et les 3 cases les plus touchées. Réglage `[Deplacements] JournalDesArrets`.

## AI 0.20.0 — Escaliers étroits et stockage en hauteur
- Croisement : un Bricktron bloqué par le même allié depuis 0,7 s le traverse (LocomotionMovementState.CanPassThroughBlocker, réservé d'origine à certaines professions) au lieu d'attendre puis de recalculer. `[Deplacements] AttenteAvantCroisement`.
- Palettes du bas d'abord : KnowledgeUtility.StorageDistance + 3 par bloc de dénivelé (`[Rangement] PenaliteHauteurParBloc`) ; ex. blueprint « Stackable storage Spiral stairs » (20 palettes, un colimaçon d'une case).

## AI 0.20.1 — Diagnostic des blocages
- Mesure 0.20.0 : 40 puis 100 « chemins bloqués » / 2 min, 80-83 % chargés, presque tous sur la même case (521,165,487 : 21 puis 32+13 fois) ; autre Bricktron à moins d'1 m seulement 5-36 % → ce n'est pas surtout un embouteillage. Calcul des chemins : 22-35 images en moyenne (contre 50-150 avant).
- Le journal donne maintenant l'origine de chaque blocage (méthode du jeu qui l'a déclenché, dénivelé du pas suivant) et le relevé des blocs autour de la case la plus touchée.
- Escaliers : recherche d'Affiliation.IsAllied corrigée (correspondance ambiguë).

## AI 0.20.2 — Bricktrons coincés (SnapToFloor)
- Mesure 0.20.1 : jusqu'à 1947 « chemins bloqués » / 2 min, dont ~1800 venant de Locomotion4.CheckSnapToFloor (le pas suivant tombe sur une case sans sol praticable : le jeu déclare le chemin bloqué à chaque image), groupés sur 1-3 cases à l'intérieur d'une construction en cours (85 % avec d'autres Bricktrons à moins d'1 m). Calcul des chemins : 5 à 35 images en moyenne.
- Dégagement : 20 échecs SnapToFloor en moins de 3 s → replacé sur la case libre la plus proche (Locomotion4.GetNearestFreePosition). `[Deplacements] DegagerBricktronsCoinces`.
- Journal : part des blocages sur une diagonale lissée (pour vérifier que le lissage n'y est pour rien).

## AI 0.20.3 — Lissage en diagonale désactivé (cause des à-coups)
- Mesure 0.20.2 : 150-590 blocages / 2 min, 89-100 % sur une case d'une diagonale lissée ; origine principale LocomotionWalkableCycleState.Move (pas refusé puis délai dépassé).
- Cause : LocomotionMovementState.IsWalkable/IsNavigatable vérifient PathNodeRegistry.PermissionVers(case occupée, case suivante), qui ne connaît que les 4 voisines → une diagonale est « vide » → le pas est refusé, le Bricktron attend, le jeu recalcule le chemin… lissé de nouveau → boucle.
- Lissage désactivé par défaut (nouvelle clé `LissageDiagonales2`, l'ancienne est ignorée). Dégagement : 9 + 1 + 8 Bricktrons replacés pendant la partie. Croisements : 100-160 / 2 min depuis la correction d'IsAllied.

## Diag 0.13.0 — Chargement et rythme de l'IA
- Lua lent : la description fichier:ligne ne plantait plus (Script.GetSourceCode inexistant → m_Sources ; première instruction sans source → on regarde les suivantes).
- Pendant un appel Lua de plus de 150 ms : les rappels C# appelés depuis Lua les plus coûteux (temps cumulé, nombre d'appels, méthode C#) — pour trouver ce qui fige le chargement (≈ 7 s dans LevelReady, ≈ 9 s avant).
- [Rythme] toutes les 2 min : images/s, ticks d'IA/s (FixedUpdate, là où les Bricktrons décident), fixedDeltaTime, images par décision.

## Diag 0.13.1 — Mesures du 2 déc. au soir et détail des appels Lua imbriqués
- Rythme de l'IA : 41-50 ticks/s (fixedDeltaTime 0,02 s), 114-288 images/s → une décision toutes les 2 à 7 images : rien à gagner en accélérant le rythme (point 6 abandonné).
- Chargement : 1,5 s dans invasion_ui.lua:350 (LoadTaskbarMenu → GS_Taskbar:LoadMenu, menu principal du jeu) ; 6,1 s dans serverside.lua:57 (LevelReady → messages serveur → clientside OnReady → LoadAllMenus : menus Scoreboard et Modal du mode Invasion) ; un gel de 7,5 s non attribué juste avant.
- Les appels Lua imbriqués de plus de 100 ms sont maintenant détaillés (profondeur, fichier:ligne) pour trouver le menu ou le morceau de menu qui coûte.

## Perf 0.6.1 / Diag 0.13.2 — Chargement (mesures du 3 déc.)
- Gel de 9,6 s après « GamemodeLoaded » : tas plein (2024 Mo utilisés sur 2210) → 2 passages complets du ramasse-miettes (avec 1,29 million de références faibles Lua à traiter). Perf : taille initiale du tas automatique selon la RAM (`TasMinimalMo2` : 3584 Mo dès 24 Go, 2560 dès 12 Go, sinon 2048).
- 7,1 s à « LevelReady » : message.lua:208 (_OnServerMessage) → OnReady → LoadAllMenus (Scoreboard 1,1 s côté Lua ; le reste hors Lua, dans la construction C# des menus). 2,2 s au chargement de l'interface : LoadTaskbarMenu → require du menu principal.
- Diag : chronométrage de la construction des menus (LuaMenu.LoadMenuTable/ReadMenuTable/CopyMenuTable/AddPanels/AddMenus/AddHookConnections, LuaMenuComponent.Load/AddToTable).

## Diag 0.13.3 — Mesure du 3 déc. (19h45) et détail de la construction des menus
- Perf 0.6.1 : tas porté à 3808 Mo au démarrage ; plus de gel « ramasse-miettes » de 9,6 s (GC +0). Mais deux gels de ~7,3 s restent, tous deux dans LuaMenu.LoadMenuTable (7129 ms à GamemodeLoaded, 6866 ms à LevelReady) ; LoadUI : 2 s (ReadMenuTable).
- Diag : pour chaque LoadMenuTable > 500 ms, nom du menu et répartition code Lua / Object.Instantiate / reste.

## Diag 0.13.4 — Où passe le « reste » de la construction des menus
- Mesure 0.13.3 : « LUI/Menus/GameMenu.lua » 7183 ms (Lua 1037 ms / 81 463 appels, Instantiate 607 ms / 15 366, reste C# 5539 ms) ; menu modal de LevelReady 6992 ms (Lua 456 ms, Instantiate 1200 ms / 9627, reste 5336 ms).
- Ajout : temps cumulé, pendant la construction, des opérations candidates (BuilderUtility.*Tree, LuaWidget.Lua_Init/Lua_SetHandle, LayoutRebuilder, SetParent, SetActive, AddComponent, Text, GetComponent…).

## Perf 0.7.0 / Diag 0.13.5 — Construction des menus
- Mesure 0.13.4 (menu principal 8,1 s ; dialogues 6,3 s) : BuilderUtility.Instantiate 4,7 s / 3,7 s (dont Object.Instantiate 1,4 s / 0,4 s), Transform.SetParent 1,4 s / 1,3 s (30 732 / 19 254 appels : 2 par élément), RefreshTree 1,7 s / 0,8 s, SetActive 0,9 s / 0,8 s.
- Cause identifiée : Factory.ReparentToDefault, à chaque objet créé, recalcule le chemin complet du dossier par défaut (FullPath) et y range l'objet en conservant sa position monde, juste avant que le menu le range ailleurs.
- Perf : rangement rapide (chemin vérifié une seule fois, SetParent(parent, false) quand le dossier est à l'origine — résultat identique). `[Chargement] RangementRapideDesObjetsCrees`.
- Diag : détail ajouté (ReparentToDefault, InitializeGO, OnGameObjectInstantiated, BasePanel.Request/Release, FullPath).

## Perf 0.7.1 / Diag 0.13.6
- Mesure Perf 0.7.0 : aucun gain (menu principal 8213 ms, dialogues 6530 ms) ; Transform.SetParent toujours ~1,4 s : le coût vient du rangement DANS le menu (ParentToTrs), pas du dossier par défaut. Bug : le contrôle « dossier vérifié » ne gardait qu'un dossier ; deux usines alternaient → 1 800 lignes de journal. Corrigé (un contrôle par dossier).
- Nouvelle piste : BasePanel.Release = 2,8 s par menu (15 366 / 9 627 appels) alors qu'elle ne fait que détruire l'instance précédente → les menus auraient déjà des instances (construits deux fois ?). Diag : Object.Destroy/DestroyImmediate et BasePanel.get_BaseInstance chronométrés.

## Perf 0.8.0 — Menus : éléments gardés au lieu d'être détruits et recréés
- Mesure Diag 0.13.6 : Object.Destroy = 2783 ms (10 609 appels) pour le menu principal, 2911 ms (7 906) pour les fenêtres de dialogue. Cause : BaseMenu.OpenSelf → BuilderUtility.InstantiateTree avec InstantiateOnlyIfMissing codé à false → chaque élément existant est détruit puis recréé.
- Perf : InstantiateOnlyIfMissing → true (les éléments existants sont gardés, puis rangés/réinitialisés/rafraîchis comme d'habitude). `[Chargement] GarderLesElementsDesMenus`.

## Perf 0.8.1 — Mesure 0.8.0 et rangement des éléments gardés
- Mesure Perf 0.8.0 : menu principal 7,5 s → 3,2 s, fenêtres de dialogue 7,2 s → 2,2 s ; gels de chargement 7,8 s + 7,6 s → 3,3 s + 2,6 s.
- Reste notable : fenêtres de dialogue, BasePanel.ParentToTrs → SetParent 1,26 s alors que les éléments gardés sont déjà sous le bon parent. Perf 0.8.1 saute ce SetParent quand le parent ne change pas.

## AI 0.21.0 — Échelle : aspect et usage
- Données du journal : le plan « grand tableau » fait 1×2 cases (fantome en 0 et +1), s'appuie sur 2 cases de mur derrière lui (mainSupportReq en x-1), avec WallFitterV2 (s'oriente tout seul contre le mur). On garde cette base : pose contre n'importe quel mur, une seule case de mur suffit (0.17.1), empilable.
- Aspect : montants carrés trapus, 3 barreaux par bloc, proportions calculées sur la taille de l'objet, texture du bois de la palette (mêmes coordonnées de texture) → même bois que le reste du jeu.
- Coût : 2 « planche simple » (au lieu du coût du grand tableau), journalisé.
- Usage : les Bricktrons grimpent 2× plus vite le long d'une échelle (`[Echelle] VitesseEscalade`). Constat : toutes les professions peuvent déjà grimper chargées (Profession.CanClimbWithLoad = vrai), l'ancien avantage « grimper chargé » n'apportait rien.

## AI 0.21.1 — Échelle : corrections d'après la capture
- Capture du 5/12 : échelle trop petite (≈ 1 case au lieu de 2), montants noirs, et l'image du tableau visible entre les montants.
- Le maillage est maintenant construit sur la boîte de sélection de l'objet (ses 2 cases) au lieu du maillage du tableau, plaqué contre le mur (côté trouvé grâce au décalage du tableau), largeur 80 % d'une case.
- Tous les autres maillages (cadre, toile) sont vidés, pas seulement masqués.
- Faces : sens et normales recalculés après le changement de repère (plus de double face qui assombrissait le bois).

## AI 0.21.2 — Échelle : diagnostic de pose en hauteur et bois
- Capture : forme correcte, mais échelle construite noire, plans empilés avec des trous, et les échelles du haut jamais construites. Journal : coût bien passé de « 1 planche + 1 tissu » à 2 planches.
- Cause probable des échelles du haut : un ouvrier doit se tenir dans une des cases « accès » du tableau (devant, côtés, dessous) ; sur une falaise elles sont dans le vide, et dessous il y a l'échelle précédente.
- Diagnostic ajouté : cases de la structure construite (passage possible ou non), taille de la boîte et du maillage, zone de texture de la palette. Couleurs de sommet blanches (shaders du jeu), bois pris sur le premier triangle de la palette.

## AI 0.22.0 — Échelle : grosse, arrondie, en bois, empilable et passable
- Journal 0.21.2 : la structure construite du tableau OCCUPE ses 2 cases (« occupy ») → personne ne peut passer, grimper ou se tenir devant l'échelle pour construire celle du dessus ; boîte de sélection 1,5 de haut (le tableau) alors que l'objet fait 2 cases ; zone de texture de la palette prise sur un triangle de ferrure (noir).
- Cases de l'échelle construite libérées (occupy/obstacle retirés).
- Nouveau modèle construit dans l'espace de l'objet : pile 2 cases de haut (plus de trou entre échelles empilées), 0,84 de large, montants et barreaux octogonaux (arrondis, low poly), décollée du mur de 0,13.
- Bois : attributs (texture, 2e coordonnées, couleur) de la PLUS GRANDE face de la palette (une planche), journalisés.

## AI 0.22.1 — Échelles en colonne
- Journal 0.22.0 : cases de l'échelle construite bien libérées (plus d'« occupy »), mais les plans du dessus restent sans ouvrier : leurs cases d'accès (devant, côtés, 2 dessous) sont dans le vide.
- Accès ajoutés au plan : devant le mur jusqu'à 10 cases plus bas (colonne de 5 échelles construite depuis le sol) et sur le dessus du mur derrière le haut de l'échelle (depuis le sommet).

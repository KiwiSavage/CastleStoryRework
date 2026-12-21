# Journal détaillé : Smarter Bricktrons

Page générée par `python outils/Generer-Versions.py` à partir de [docs/CHANGELOG.md](../CHANGELOG.md) (toutes les
entrées dont le titre nomme Smarter Bricktrons) : ne pas la modifier à la main. Version actuelle : **0.43.2**.
Résumé pour les joueurs : [CHANGELOG de publication](../../mods/AI/publication/CHANGELOG.md) ; versions et
liens « comparer » : [VERSIONS.md](../../VERSIONS.md#smarter-bricktrons).

Avant la 0.41.0, l'IA contenait aussi la brouette, les échelles, le cristal bleu et les portails, repris depuis par Logistique et Magique.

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

## Complete Pack 0.3.5 — Smarter Bricktrons 0.43.2, Wardrobe 0.1.3, Arcane 0.3.4, Logistics 0.2.3, Performance 0.11.0, Weather 0.2.1

- Dépendances `KiwiSavage-CastleStoryRework_SmarterBricktrons-0.43.2`, `KiwiSavage-CastleStoryRework_Wardrobe-0.1.3`, `KiwiSavage-CastleStoryRework_Arcane-0.3.4`,
  `KiwiSavage-CastleStoryRework_Logistics-0.2.3`, `KiwiSavage-CastleStoryRework_Performance-0.11.0` et `KiwiSavage-CastleStoryRework_Weather-0.2.1`, tableau du README, liens de la source du ConfigManager au tag
  `pack-v0.3.5`.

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

## Complete Pack 0.3.4 — Arcane 0.3.3, Logistics 0.2.2, Smarter Bricktrons 0.43.1, Wardrobe 0.1.2

- **Wardrobe entre dans le pack** dès sa première mise en ligne (décision de l'utilisateur du 20/12/2026) : `publie: true` pour
  Garderobe dans `composition.json`, dépendance `KiwiSavage-CastleStoryRework_Wardrobe-0.1.2`, ligne Wardrobe du tableau
  du README, description du manifest, « à venir » sans la garde-robe. Le pack ne peut être publié qu'une fois Wardrobe en
  ligne sur Thunderstore (le job `pack` de `publier.yml` attend toutes ses dépendances).
- Dépendance `KiwiSavage-CastleStoryRework_Arcane-0.3.3`, tableau du README, liens de la source du ConfigManager au tag `pack-v0.3.4`.
- Dépendances `KiwiSavage-CastleStoryRework_SmarterBricktrons-0.43.1` et `KiwiSavage-CastleStoryRework_Logistics-0.2.2`
  (« Tenir sa position » respecté par les brouettes), et versions correspondantes dans le tableau du README.

## Smarter Bricktrons 0.43.0 — réparation de BepInEx installé par Thunderstore

Retour de l'utilisateur du 19/12 : installés par Thunderstore Mod Manager, les mods « ne se voient pas en jeu ». Cause : BepInExPack 5.4.2305 écrit `[Preloader.Entrypoint] Assembly = UnityEngine.CoreModule.dll` dans `BepInEx.cfg`, fichier absent sous Unity 5.6 : le chargeur ne trouve pas son point d'entrée et aucun plugin ne démarre. Second obstacle : lancé directement (doorstop, hors de Steam), le jeu se ferme sans `steam_appid.txt`. Demande : « oui lance les deux corrections ».

- **Patcher BepInEx** `CastleStoryRework.SmarterBricktrons.Patcher.dll` (projet `mods/AI/Amorce/`, net35, compilé avec le plugin par `ProjectReference`, même `bin\Release\`). Classe `Amorce` sans DLL cible ; tout se fait dans `Initialize()`, appelé avant l'évaluation du point d'entrée par `AssemblyPatcher.PatchAndLoad` (ordre vérifié dans l'IL) : la correction agit donc dès le premier lancement.
  - `ReparerPointEntree` : lit `ConfigFile.CoreConfig` par réflexion ; si l'assemblage du point d'entrée n'existe pas dans `Managed` et que `UnityEngine.dll` existe, écrit `UnityEngine.dll` (enregistré dans `BepInEx.cfg`) et le dit dans le journal (« CSR Amorce »).
  - `FournirNumeroSteam` : sans `steam_appid.txt` dans le dossier du jeu, met `SteamAppId` / `SteamGameId` = 227860 dans l'environnement du processus s'ils sont vides.
- **Livraison** : `patchers/` du zip Thunderstore (le gestionnaire le copie dans `BepInEx\patchers\<paquet>\`), `BepInEx\patchers\CastleStoryRework.SmarterBricktrons\` du zip manuel et du tout-en-un ; `build.bat` le copie dans `work`. `Construire-Paquets.ps1` vérifie que la DLL est plus récente que `mods/AI/Amorce/`.
- **Validé en jeu le 19/12** : profil Thunderstore remis à neuf (`BepInEx.cfg` d'origine pointant sur `UnityEngine.CoreModule.dll`, plus de `steam_appid.txt` dans le dossier Steam), zips 0.43.0 / 19.1.0 / 0.3.0 installés. Journal : « Point d'entrée de BepInEx corrigé … Les plugins vont se charger. » puis « Jeu lancé sans Steam ni steam_appid.txt : numéro Steam 227860 fourni au jeu », les six plugins chargés. Retour de l'utilisateur : « F1 marche, et j'ai bien tous les blueprints » (avant la réparation, il ne voyait que l'abri des brouettes).

## Complete Pack 0.3.0 — menu F1 et Smarter Bricktrons 0.43.0

- Dépendances : Smarter Bricktrons 0.43.0 et `KiwiSavage-CastleStoryRework_ConfigurationManager-19.1.0` (`composition.json` : `configmanager.thunderstore`). README : le menu F1 s'installe aussi par les gestionnaires de mods ; liens de la source du ConfigManager au tag `pack-v0.3.0`. Le tout-en-un contient le patcher de Smarter Bricktrons.

## Smarter Bricktrons 0.42.0 — renommage anglais (anciennement IA)

Demande de l'utilisateur du 18/12 (« lance le cycle du renommage des mods ») : les mods prennent des noms anglais publics. Rien ne change en jeu ; réglages (GUID BepInEx inchangé) et sauvegardes (clés `Csr…` inchangées) sont gardés.

- **Nom** : paquet `CastleStoryRework_SmarterBricktrons` (ancien `CastleStoryRework_AI`), DLL `CastleStoryRework.SmarterBricktrons.dll` (`AssemblyName` du csproj) ; dossier, namespace et GUID inchangés. `build.bat` supprime l'ancienne `CastleStoryRework.AI.dll` de `BepInEx\plugins` après la copie.
- **Ancienne DLL** : l'en-tête du journal (`mods/Commun/Rapport.cs`, tableau `AnciennesDll`) écrit « ATTENTION : ancienne(s) DLL… » si une DLL d'avant le renommage traîne dans `BepInEx\plugins` (BepInEx ne charge que la version la plus haute d'un même GUID, mais l'ancien fichier reste en trop).
- **Publication** : nom affiché, README (titre, bandeau « Renamed » / « Renommé » en tête des deux langues), CHANGELOG de publication, manifest. Tags `smarter-v<version>` (les anciens `ia-v…` restent valables pour les versions antérieures, `outils/versions_mods.py` : `ANCIEN_PREFIXE_TAG`, `RENOMMAGE`). Les messages de démarrage qui parlent de Logistique et Magique donnent leurs nouveaux noms.

## AI 0.41.4 — lien vers le Complete Pack dans la description

Demande de l'utilisateur du 19/12 (« ajoute le lien vers le pack dans les descriptions des mods »). Aucun changement de code ni en jeu : la version monte parce que le README de publication change (règle du cycle).

- **README de publication** : une puce « Want every mod at once? » / « Tous les mods d'un coup ? » en tête de l'installation renvoie au Complete Pack (page Thunderstore ; `Construire-Paquets.ps1` la remplace par la page Nexus mods/11 dans la description Nexus, grâce à `CompletePack = 11` ajouté à `$PagesNexus`).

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

## AI 0.22.1 — Échelles en colonne

- Journal 0.22.0 : cases de l'échelle construite bien libérées (plus d'« occupy »), mais les plans du dessus restent sans ouvrier : leurs cases d'accès (devant, côtés, 2 dessous) sont dans le vide.
- Accès ajoutés au plan : devant le mur jusqu'à 10 cases plus bas (colonne de 5 échelles construite depuis le sol) et sur le dessus du mur derrière le haut de l'échelle (depuis le sommet).

## AI 0.22.0 — Échelle : grosse, arrondie, en bois, empilable et passable

- Journal 0.21.2 : la structure construite du tableau OCCUPE ses 2 cases (« occupy ») → personne ne peut passer, grimper ou se tenir devant l'échelle pour construire celle du dessus ; boîte de sélection 1,5 de haut (le tableau) alors que l'objet fait 2 cases ; zone de texture de la palette prise sur un triangle de ferrure (noir).
- Cases de l'échelle construite libérées (occupy/obstacle retirés).
- Nouveau modèle construit dans l'espace de l'objet : pile 2 cases de haut (plus de trou entre échelles empilées), 0,84 de large, montants et barreaux octogonaux (arrondis, low poly), décollée du mur de 0,13.
- Bois : attributs (texture, 2e coordonnées, couleur) de la PLUS GRANDE face de la palette (une planche), journalisés.

## AI 0.21.2 — Échelle : diagnostic de pose en hauteur et bois

- Capture : forme correcte, mais échelle construite noire, plans empilés avec des trous, et les échelles du haut jamais construites. Journal : coût bien passé de « 1 planche + 1 tissu » à 2 planches.
- Cause probable des échelles du haut : un ouvrier doit se tenir dans une des cases « accès » du tableau (devant, côtés, dessous) ; sur une falaise elles sont dans le vide, et dessous il y a l'échelle précédente.
- Diagnostic ajouté : cases de la structure construite (passage possible ou non), taille de la boîte et du maillage, zone de texture de la palette. Couleurs de sommet blanches (shaders du jeu), bois pris sur le premier triangle de la palette.

## AI 0.21.1 — Échelle : corrections d'après la capture

- Capture du 5/12 : échelle trop petite (≈ 1 case au lieu de 2), montants noirs, et l'image du tableau visible entre les montants.
- Le maillage est maintenant construit sur la boîte de sélection de l'objet (ses 2 cases) au lieu du maillage du tableau, plaqué contre le mur (côté trouvé grâce au décalage du tableau), largeur 80 % d'une case.
- Tous les autres maillages (cadre, toile) sont vidés, pas seulement masqués.
- Faces : sens et normales recalculés après le changement de repère (plus de double face qui assombrissait le bois).

## AI 0.21.0 — Échelle : aspect et usage

- Données du journal : le plan « grand tableau » fait 1×2 cases (fantome en 0 et +1), s'appuie sur 2 cases de mur derrière lui (mainSupportReq en x-1), avec WallFitterV2 (s'oriente tout seul contre le mur). On garde cette base : pose contre n'importe quel mur, une seule case de mur suffit (0.17.1), empilable.
- Aspect : montants carrés trapus, 3 barreaux par bloc, proportions calculées sur la taille de l'objet, texture du bois de la palette (mêmes coordonnées de texture) → même bois que le reste du jeu.
- Coût : 2 « planche simple » (au lieu du coût du grand tableau), journalisé.
- Usage : les Bricktrons grimpent 2× plus vite le long d'une échelle (`[Echelle] VitesseEscalade`). Constat : toutes les professions peuvent déjà grimper chargées (Profession.CanClimbWithLoad = vrai), l'ancien avantage « grimper chargé » n'apportait rien.

## AI 0.20.3 — Lissage en diagonale désactivé (cause des à-coups)

- Mesure 0.20.2 : 150-590 blocages / 2 min, 89-100 % sur une case d'une diagonale lissée ; origine principale LocomotionWalkableCycleState.Move (pas refusé puis délai dépassé).
- Cause : LocomotionMovementState.IsWalkable/IsNavigatable vérifient PathNodeRegistry.PermissionVers(case occupée, case suivante), qui ne connaît que les 4 voisines → une diagonale est « vide » → le pas est refusé, le Bricktron attend, le jeu recalcule le chemin… lissé de nouveau → boucle.
- Lissage désactivé par défaut (nouvelle clé `LissageDiagonales2`, l'ancienne est ignorée). Dégagement : 9 + 1 + 8 Bricktrons replacés pendant la partie. Croisements : 100-160 / 2 min depuis la correction d'IsAllied.

## AI 0.20.2 — Bricktrons coincés (SnapToFloor)

- Mesure 0.20.1 : jusqu'à 1947 « chemins bloqués » / 2 min, dont ~1800 venant de Locomotion4.CheckSnapToFloor (le pas suivant tombe sur une case sans sol praticable : le jeu déclare le chemin bloqué à chaque image), groupés sur 1-3 cases à l'intérieur d'une construction en cours (85 % avec d'autres Bricktrons à moins d'1 m). Calcul des chemins : 5 à 35 images en moyenne.
- Dégagement : 20 échecs SnapToFloor en moins de 3 s → replacé sur la case libre la plus proche (Locomotion4.GetNearestFreePosition). `[Deplacements] DegagerBricktronsCoinces`.
- Journal : part des blocages sur une diagonale lissée (pour vérifier que le lissage n'y est pour rien).

## AI 0.20.1 — Diagnostic des blocages

- Mesure 0.20.0 : 40 puis 100 « chemins bloqués » / 2 min, 80-83 % chargés, presque tous sur la même case (521,165,487 : 21 puis 32+13 fois) ; autre Bricktron à moins d'1 m seulement 5-36 % → ce n'est pas surtout un embouteillage. Calcul des chemins : 22-35 images en moyenne (contre 50-150 avant).
- Le journal donne maintenant l'origine de chaque blocage (méthode du jeu qui l'a déclenché, dénivelé du pas suivant) et le relevé des blocs autour de la case la plus touchée.
- Escaliers : recherche d'Affiliation.IsAllied corrigée (correspondance ambiguë).

## AI 0.20.0 — Escaliers étroits et stockage en hauteur

- Croisement : un Bricktron bloqué par le même allié depuis 0,7 s le traverse (LocomotionMovementState.CanPassThroughBlocker, réservé d'origine à certaines professions) au lieu d'attendre puis de recalculer. `[Deplacements] AttenteAvantCroisement`.
- Palettes du bas d'abord : KnowledgeUtility.StorageDistance + 3 par bloc de dénivelé (`[Rangement] PenaliteHauteurParBloc`) ; ex. blueprint « Stackable storage Spiral stairs » (20 palettes, un colimaçon d'une case).

## AI 0.19.7 — Journal des arrêts en marche

- Diagnostic « ils buggent devant les escaliers avec leur ressource » : toutes les 2 min, arrêts en marche (≥ 2 s sans bouger en suivant un chemin) et chemins bloqués (Locomotion4.PathBlockedAt), avec part chargés / sur marche ou pente / en escalade / autre Bricktron à moins d'1 m, et les 3 cases les plus touchées. Réglage `[Deplacements] JournalDesArrets`.

## AI 0.19.6 — Calcul des chemins sans attente

- Mesure 0.19.5 : 50-73 images par calcul en moyenne malgré un budget suffisant pour tout calculer en un tour → le temps vient des attentes : WorkLoop/ImproveLoop commencent chaque tour par Node.WaitForTicks(1), et un Bricktron n'est mis à jour qu'environ toutes les 15-25 images.
- Correctif : WorkLoop/ImproveLoop remplacés par Node.WaitForCondition (calcul dans la même mise à jour, nouvelle attente seulement si pas fini). Réglage `[Deplacements] CalculCheminSansAttente`.

## AI 0.19.5 — Calcul des chemins accéléré (mesuré)

- Mesure 0.19.4 sur une partie : 150-330 calculs de chemin par 2 min, durée moyenne 51 à 149 images (max 1009 ≈ 16 s) pour seulement 150-425 cases explorées ; aucun calcul « chargé » (les ouvriers peuvent escalader chargés : hypothèse 0.19.4 fausse). Le Bricktron attend sur place pendant le calcul → arrêts, à-coups, pour tous.
- Causes : budget de 160-400 cases par mise à jour du Bricktron, et l'amélioration du chemin ne fait qu'une étape (un niveau de détail) par mise à jour.
- Correctif : budget ×4 pour tous les Bricktrons (`CalculCheminMultiplicateur`), jusqu'à 8 étapes d'amélioration enchaînées par mise à jour (`EtapesAmeliorationParMiseAJour`).

## AI 0.19.4 — Bricktrons chargés : arrêts et à-coups

- Cause probable : un Bricktron chargé ne peut pas escalader (Interaction.CanClimb) ; son chemin, qui doit contourner par des pentes/escaliers, explore beaucoup plus de cases. Le jeu n'en calcule que 160 à 400 par image (AutonomyStatus.PathfindingBudget → SearchPathRequest.SearchPerUpdate) et le Bricktron attend sur place pendant le calcul.
- Correctif : budget par image ×4 pour les Bricktrons chargés (`[Deplacements] CalculCheminChargeMultiplicateur`).
- Mesure : toutes les 2 minutes, le journal compare les calculs de chemin libres/chargés (réussite, durée en images, cases explorées).

## AI 0.19.3 — Bricktrons immobiles

- Cause principale (journal de la partie) : la « garde des matériaux » (8 s) immobilisait les Bricktrons chargés des dizaines de fois par minute sans jamais déboucher sur une livraison (« 0 livraison directe autorisée », blocs inaccessibles chargé). Supprimée (`GarderMateriauxSecondes` ignoré).
- Palettes réservées : l'objet ramassé change d'identité quand les ressources s'empilent → le transport était abandonné (0 apporté, 7 abandons). On vérifie maintenant ce que l'ouvrier porte.

## AI 0.19.2 — Fidélité à la tâche

- Cause : à chaque fin d'action (un bloc creusé, posé…), le Bricktron re-note les tâches. Chaque ouvrier présent coûte -1 (lui compris) et le bonus « tâche actuelle » ne vaut que +1 (+2 pour Bâtir) : à priorité égale il part dès qu'une autre tâche a un ouvrier de moins.
- Correctif : bonus « tâche actuelle » porté à 6 pour toutes les tâches du joueur (`[Priorites] FideliteALaTache`). Les priorités restent respectées.

## AI 0.19.1 — Réparation visible chez l'autre joueur

- Bug du jeu d'origine : `PlacedBlockDamageReceiver.currentHpChanged` (rappel de la SyncVar des points de vie d'un bloc) n'applique l'aspect que si `_ready`, drapeau mis à vrai par le premier changement → le premier changement est avalé. Chez le client, un bloc abîmé avant son arrivée et réparé d'un coup restait fissuré.
- Correctif : `_ready` mis à vrai avant le rappel dès que le bloc est connu. À installer sur les deux PC.

## AI 0.19.0 — Trajets sans zigzags

- Cause : le terrain de marche ne relie chaque case qu'à ses 4 voisines et la longueur se compte en pas de grille : une diagonale devient un escalier et tous les escaliers « coûtent » pareil → zigzags.
- Correctif : après la conversion du chemin (`PathUnroll.ConvertVoxelListToPath`), chaque coin d'escalier sur terrain plat devient une diagonale, si l'autre coin est une case de marche libre reliée normalement (jamais à travers l'angle d'un mur). Réglage `[Deplacements] LissageDiagonales`.

## AI 0.18.0 — Palettes réservées

- Vérification : la commande « n'accepter que » (UNetProjectCmd.CmdStockpileAcceptOnly → Recepteur.MakeExclusive) est bien appliquée et sauvegardée, et les mods ne la contournent pas (rangement via HasRoomFor). Mais elle est passive : ce qui est déjà sur la palette y reste (palette bloquée), et personne ne va chercher la ressource demandée.
- Nouveau : des ouvriers inactifs retirent les autres ressources d'une palette réservée et y apportent la ressource demandée depuis les palettes non réservées (`[Rangement] PalettesReservees`).
- Journal : « [Palettes] Palette (n) n'accepte plus que : … ».

## AI 0.17.2 — Limite de tâches

- Cause : chaque clic Blocs/Structures/Blueprints crée un chantier, et le jeu ne supprime un chantier vide que s'il n'a plus d'ouvriers (jamais en multijoueur à plusieurs dans une faction) : les chantiers terminés s'accumulaient jusqu'à la limite de 15.
- Ménage automatique : chantier Bâtir sans plan restant et non sélectionné → supprimé après 20 s (`[Chantiers] SupprimerVidesApresSecondes`).
- Limite portée à 30 (`[Chantiers] LimiteChantiers`).

## AI 0.17.1 — Échelle plus simple à poser, 20 blueprints

- Échelle : une seule case de mur pleine suffit pour la poser (le tableau exigeait tout le mur derrière lui) ; journal détaillé du modèle (composants, cases du volume, coût) pour les réglages suivants.
- Écran blanc au démarrage corrigé (clé héritée du tableau), icône dessinée par le plugin.
- Patch Lua 3e : 20 blueprints sauvegardés au lieu de 16.

## AI 0.17.0 — Échelle (prototype)

- Nouvelle structure « Echelle » (menu Structures, groupe des décorations murales), créée à l'exécution à partir du grand tableau : modèle généré (montants + barreaux), coût du grand tableau pour l'instant.
- À côté d'une échelle, un Bricktron chargé peut grimper (chemins : `SearchPathRequest.BranchEvaluator.CanCross` ; escalade : `Locomotion4.CanClimb`).
- Patch Lua 3d : entrée `Blueprints.CsrEchelle` dans `Meta_Structure.lua`.
- Réglage `[Echelle] Activer`.

## 29/11/2026 – Soldats : cibler les attaquants (plugin IA 0.16, non encore testé)

- IL : `LaborInstinct.FightableEnemy(out validEnemy, out isClose, out priority)` parcourt
  `Labor.GetClosestEnemies(aggro)` du plus proche au plus loin ; arrêt sur une cible de priorité ≥ 4, sinon garde la
  dernière combattable. Les dégâts passent par `ApplyDamage(valeur, attacker)` (blocs, structures, objets, Bricktrons).
- `mods/AI/Soldats.cs` : postfix sur ces `ApplyDamage` → attaquant noté ; postfix sur `FightableEnemy` → si un ennemi à
  portée a fait des dégâts depuis moins de `Soldats.MemoireAttaqueSecondes` (10) et se combat de la même façon,
  il devient la cible. Les cibles de priorité ≥ 4 du jeu sont conservées. Journal `[Soldats]`.

## 29/11/2026 – Regroupement des râteliers (plugin IA 0.15, non encore testé)

- Demande : quand un soldat ne peut plus ranger son équipement alors que les râteliers pourraient être réorganisés,
  un Bricktron doit les regrouper tout seul.
- `mods/AI/Rateliers.cs` : `Knowledge.ClosestToolRackWithSpace` renvoie null → demande en attente 2 min. Toutes les 3 s,
  plan : râtelier « donneur » le moins rempli dont chaque objet trouve place (`Recepteur.HasRoomFor`, exclusivités du
  jeu comprises) dans un râtelier au moins aussi rempli. Exécution par un ouvrier inactif les mains vides, via
  `IdleProject._GetInstruction` : `Order.Transfer.GoPickUpOne(objet)`, puis `Order.Transfer.GoStoreInto(cible)`.
  Réglage `Rangement.RegrouperRateliers`. Journal `[Râteliers]`.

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

## 29/11/2026 – Réparation sur toute la carte (plugin IA 0.14, non encore testé)

- IL : `RepairGoalProvider.OnDataChange` → `SetVolume(Bounds)` : la tâche Réparation parcourt toutes les cases du cube
  autour de sa balise ; `RepairProject.IsInRange` = ces bornes. Le jeu tient pourtant la liste des briques abîmées
  (`BlockEngine.BlockTracker.DamagedBlocks`).
- `mods/AI/Reparation.cs` : `SetVolume` reçoit une énumération paresseuse des positions de `DamagedBlocks` (relue à
  chaque tour de la boucle) ; `IsInRange` vrai. Une seule tâche Réparation couvre la carte, coût ∝ nombre de dégâts.
  Réglage `Reparation.SurTouteLaCarte`.

## 29/11/2026 – Palettes et raccourcis de priorité (plugin IA 0.13, non encore testé)

- Palettes : `PickupBonuses.Init` donne aux poids de rangement (Presence, Ratio) : pierre et bûches (10, 30), toutes les
  autres ressources (10, 0) → aucune préférence pour une palette entamée (planches, fer, blocs, verre, rouages…).
  Postfix : `Ratio` porté à `Rangement.BonusPaletteRemplie` (30) pour tout. La reprise préférait déjà la palette
  la moins remplie (1 - ratio).
- Priorités : `Priorites.cs`, touches `Raccourcis.MonterPriorite` / `BaisserPriorite` (pavé numérique + / -) sur le
  chantier sélectionné, via `UNetGroupe.CallCmdRaisePriority` / `CallCmdLowerPriority` (comme les boutons du jeu).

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

## 29/11/2026 – Bricktrons bloqués (plugin IA 0.10, non encore testé)

- Le menu « Alertes » du jeu est vide (jamais terminé). `mods/AI/Bloques.cs` : bandeau IMGUI en haut de l'écran
  « N Bricktrons bloqués — F7 ou clic pour aller voir ».
- Détection : postfix sur `BuildGoal.IsMatchFor` (un refus vérifié par seconde et par ouvrier via
  `CanReachWithKnowledge`) et sur `BuildGoalProvider.ReactToAcceptedGoal`. Bloqué = depuis `DelaiSecondes` (30) :
  ≥ 3 refus « inaccessible », aucun bloc accessible, aucun bloc pris, et toujours en recherche.
- Aller voir : `UIGameSelector.Select(bricktron)` puis `CameraScript.FocusOnTarget()` (centre sur la sélection).

## 29/11/2026 – Vitesses de jeu (plugin IA 0.9, non encore testé)

- IL de `ClockConfig` : `ClockSpeedMap` associe chaque vitesse à une échelle de temps (normal 1, double 2, …) ;
  `MenuCalls.ToggleSpeedX2` → `ClockConfig.ToggleClockSpeed(2)` bascule normal/double (forcé à normal en multijoueur).
- `mods/AI/Vitesse.cs` : prefix sur `ToggleClockSpeed` ; chaque clic remplace la valeur de « double » par x2, x3,
  x4 (`Vitesse.VitesseMax`), puis revient à x1 par le chemin d'origine. Pause/reprise et règle multijoueur conservées.
- `GameMenu.lua` : le bouton affiche « Vitesse x3 » (fonction Lua `CsrSpeedLabel`, ajoutée par le plugin) ;
  section 3c du script de patch.

## 29/11/2026 – Correctifs « dernier accès » et « livraison directe » (plugin IA 0.8.1, non encore testé)

- Journal de 10 h 37 : 0 bloc retardé, 0 livraison directe. Cause probable : le jeu lit le récepteur, le plan et le
  volume d'un bloc par les propriétés `GameComponent.recepteur` / `.Blueprint` / `.volume` (vu dans l'IL de
  `BuildGoal.IsMatchFor` et `AdjacentLower`), alors que j'utilisais `GetComponent<…>()` sur le même objet.
- Ordre : en plus du registre (`VProperty.access`), recherche directe des plans voisins (3×3×3) dont l'accès contient
  la case. Journal enrichi : blocs vérifiés, sans case, voisins trouvés.
- Livraison : le journal compte les raisons de refus (ne rentre pas, plan non valide, inaccessible…).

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

## 29/11/2026 – Noms de chantiers (plugin IA 0.6, non encore testé)

- `mods/AI/ProjectLabels.cs` : ajoute `Project.CsrSummary(project)` côté Lua (postfix sur `Project.RegisterClass`) :
  liste des plans d'un chantier (`BuildGoalProvider.TrackedBlueprints`, regroupés par type, du plus fréquent au moins).
- `Menu_TaskList.lua` : le titre devient « Bâtir 3 - Palette x2, Poutre x10 » (2 types max, « +N » au-delà ; noms
  traduits via `Meta.Structure`/`Meta.WoodBlock`/`Meta.StoneBlock`). Recalculé seulement quand le nombre de tâches change.
- `patches/Appliquer-Patchs.ps1` mis à jour (sortie vérifiée identique à la copie de travail).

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

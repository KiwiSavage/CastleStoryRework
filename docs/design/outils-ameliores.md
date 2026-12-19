# Outils améliorés (Logistique)

Entrée de feuille de route : « Logistique : outils améliorés » (`docs/ROADMAP.md:105-118`).
Plugin : **Logistique** (`fr.kiwisavage.castlestoryrework.logistique`), qui dépend de l'IA. Statut : proposition, à valider par
l'utilisateur (voir « Questions ouvertes »).

## 1. Problème / objectif joueur

En milieu de partie, le joueur a de la forge et des lingots de fer, mais ses ouvriers abattent, creusent et terrassent
au même rythme que le premier jour. Les seules façons d'aller plus vite sont d'ajouter des Bricktrons (plus de cristaux,
plus de nourriture) ou d'attendre. Rien ne permet de **transformer les ressources en efficacité**.

Objectif :
- **Avant** : « mes bûcherons et terrassiers sont lents, je ne peux rien y faire à part en recruter d'autres. »
- **Après** : « j'ai forgé deux trousses d'outils de fer, mes deux meilleurs ouvriers coupent et creusent une fois et
  demie plus vite, et je le vois à leurs outils gris acier. »

Le joueur garde le contrôle indirect : il fabrique un objet, le range au râtelier, choisit qui l'équipe (comme les kits
de soldat). Il n'y a pas de bouton « améliorer ».

## 2. Comportement d'origine (sources)

### 2.1 Les ouvriers n'ont pas d'outil à eux : ils les créent à la volée

- `Builder.CanCreateTool()` renvoie `toolbag.IsMagical && CanSwitchTools()` (`notes/decompiled/firstpass/Builder.cs:196-199`).
  Le sac d'outils de l'ouvrier est « magique » : il fait apparaître l'outil voulu.
- Aptitudes : `CanChopTrees` (WoodCutting > 0, ou création possible, et inventaire vide), `CanBreakVoxels` (BlockBreaking),
  `CanHarvestMinerals` (MineralHarvesting) (`Builder.cs:201-214`).
- Création : `Labor.SpawnTool(accessoire)` → `Toolbag.SpawnTool` → `DropUnrelatedTools` → `EquipTool`
  (`notes/decompiled/types/Labor.cs:520-530`).
- Outil voulu par la tâche (`Goal.PreferedTool`) : creuser (`DigGoal`) et transformer (`TransformGoal`) = `blockBreaking` ;
  abattre (`TreeGoal`) = `woodCutting` ; récolte de nature (`NatureHarvestGoal`) = `NData.ToolToHarvest`, par défaut
  `mineralHarvesting` (`NatureData.cs:39`). `WorkNode.CutTree` appelle `ToolNode.GoEquipBestToolOfType(woodCutting)`
  (`Nodes/WorkNode.cs:25`).
- `Toolbag.SelectBestTool` (215 octets d'IL, non décompilé) choisit un gabarit de la fabrique. La relecture du mage a
  montré qu'il peut tomber sur un **clone** (écart n° 3 de `docs/design/mage-batisseur.md`, correctif par postfixe dans
  `mods/Magique/MageBatisseur.cs`).
- Les outils magiques sont détruits quand on les lâche (`Tool.Magical`, `OnDrop`, `notes/decompiled/firstpass/Tool.cs:93-105`).

### 2.2 L'« efficacité » d'un outil n'accélère rien

- `Tool.EfficiencyOf` lit l'adjectif `Accessoire` de la description de l'outil, -99999 s'il manque
  (`notes/decompiled/firstpass/Tool.cs:137-149`).
- Seul appelant : `KnowledgeUtility.BestToolDistance` = distance − efficacité
  (`notes/decompiled/firstpass-full/Brix.Game.AI.KnowledgeSpace/KnowledgeUtility.cs:113-120`), utilisé par
  `Knowledge.ClosestToolFrom` / `ClosestToolRackWithSpace` (`Knowledge.cs:74-96`) pour **choisir où aller chercher** un
  outil. Aucun effet sur la vitesse de travail. Il ne suffit donc pas de cloner un outil avec un nombre plus grand.

### 2.3 Où le jeu fixe la vitesse de chaque travail

| Travail | Valeur appliquée par coup | Source | Dépend de l'outil ? |
|---|---|---|---|
| Abattre un arbre | `Profession.WoodCutting` | `TreeGoal.cs:50` | Peut-être (voir 2.4) |
| Démolir un bloc construit | `Profession.BlockBreaking` | `DigGoal.cs:175-184` | Peut-être |
| Creuser le terrain (ordre « creuser ») | `Profession.TerrainDamage` | `DigGoal.cs:175-184` | Peut-être |
| Terrassement (aplanir) | **60 fixes** | `LandscapeGoal.cs:225-233` | Non |
| Miner un filon / casser un rocher | 1, ou PV max / ressources + `NatureRegistry.HarvestAt` | `NatureHarvestGoal.cs:146-155` | Non |
| Réparer | `Profession.VoxelRepair` (accesseur de 3 octets, sans doute constant) | `RepairGoal.cs:24` | Non |
| Construire un bloc | aucun coup : `FindAndPickUp` puis `GoStoreIn` | `BuildGoal.cs:106-126` | Non (marche + dépôt) |
| Atelier (forge, établi…) | `Recipe.WorkOn()` : `work--` par coup | `notes/decompiled/types/Recipe.cs:129-132` | Non |

- Animation de travail : `Working.WorkStates.Axe` (abattage), `Pick` (creuser, terrasser, miner, réparer), `Hammer` par
  défaut (`WorkNodeGenerator.cs:45`), `Forge` / `Lab` aux ateliers (`Forge.cs:57`, `Lab.cs:52`).
- Cadence : le travail passe par `AnimationNodes.Loop(WorkAction, work, …)` (`WorkNodeGenerator.cs:188-195`) et la carte
  IL contient `AnimationNodes.WaitForHit`. **Hypothèse** : chaque coup est déclenché par un événement de l'animation,
  donc le rythme dépend de la vitesse de l'Animator. À vérifier par le développeur.

### 2.4 Statistiques de Profession

`Profession.GetStatistic` (37 octets), `get_WoodCutting`, `get_BlockBreaking`, `get_MineralHarvesting`… (12 octets
chacun), `get_TerrainDamage` (21) (`notes/map/Assembly-CSharp-firstpass.tsv:17998-18016`). **Hypothèse** : ces accesseurs
lisent les statistiques compilées depuis les outils portés (`Toolbag.CompileToolStatistics`, 320 octets). Les valeurs
viendraient des préfabriqués d'outils, absents des Lua (aucune occurrence dans `work/Castle Story/Info/Lua`). Classes non
décompilées : à confirmer avec `notes/tools/il_find.py`.

### 2.5 Métiers, râtelier, ateliers

- `Occupation.OccupationsPerTools` associe certaines catégories d'outils à un métier : knight, kikiri, lancer, halbard
  → Chevalier ; archer, slinger, crossbow, alchemist, geomancer → Archer
  (`notes/decompiled/firstpass-full/Brix.Game.AI/Occupation.cs:53-91`, `JobPerTools` l.93-119, `Get*FromToolbag`
  l.254-270). Un clone qui garde une de ces catégories **change le Bricktron de métier** (leçon du mage).
- Le râtelier range arme + accessoire + chapeau, par kits de 4 (`mods/AI/Rangement.cs:3-11`, `:46-65`).
- Forge (`fy_Anvil`) : 2 recettes seulement, KnightKit et Cog (`work/Castle Story/Info/Lua/LUI/Meta/Meta_Operable.lua:26-31`).
  Magique rend utilisable un 6e emplacement sans raccourci (`mods/Magique/Superpositions/remplacements.txt:71-75`).
- Numéros de recettes Lua déjà pris : **100** (cristal, `mods/Magique/FournaiseMagique.cs:29`) et **101** (kit du mage,
  `mods/Magique/MageBatisseur.cs:45`). 102 et 103 n'apparaissent dans aucun `mods/**/*.cs`.

### 2.6 Ce que le projet a déjà fait d'approchant

- Mage bâtisseur (`docs/design/mage-batisseur.md`, `mods/Magique/MageBatisseur.cs`) : clone d'un kit (`Cloner`
  l.215-237), recette (`Recette` l.204-213, `RegisterPostfix` l.322-339, `MapLua` l.342-369), revérification des clones
  toutes les 5 s (`VerifierKit` l.175-188, appelé l.1219), postfixes de métier et de `SelectBestTool`. C'est le modèle
  technique à suivre.

## 3. Comportement visé

### 3.1 Principe : une « trousse d'outils » par palier

Une **trousse** est un objet fabriqué à la forge et rangé au râtelier comme **accessoire**. Un ouvrier qui la porte
(on le clique sur le râtelier, comme pour un kit) crée désormais des **outils améliorés** au lieu des outils ordinaires,
et ses gestes de travail sont plus rapides.

Pourquoi une trousse plutôt que trois outils séparés :
- les ouvriers créent leurs outils à la volée et lâchent ceux qui ne servent pas (`DropUnrelatedTools`) : une hache
  réelle fabriquée à la forge serait lâchée par terre dès qu'il faut creuser ;
- une seule recette par palier au lieu de six, donc un menu de forge lisible ;
- le geste du joueur est déjà connu (râtelier, kit).

### 3.2 Paliers

| Palier | Nom FR | Effet | Recette (proposition) | N° Lua |
|---|---|---|---|---|
| 1 | Trousse d'outils de fer | ×1,5 | 2 lingots de fer + 2 planches, travail 6 | 102 |
| 2 | Trousse d'outils renforcés | ×2 | 4 lingots de fer + 1 rouage + 2 planches, travail 10 | 103 |

- Les deux recettes sont à la **forge** (`fy_Anvil`), qui passe de 2 à 4 recettes (sous la limite de 5 raccourcis).
- Le palier 2 ne demande pas le palier 1 (pas de chaîne d'amélioration : simple et lisible).
- Si les numéros 102/103 sont pris au moment du développement, prendre les suivants libres et corriger cette fiche.

### 3.3 Ce qui est accéléré, exactement

Levier principal : **la cadence du geste de travail**. Tant qu'un ouvrier porte une trousse, la vitesse de son Animator
est multipliée par k pendant les états de travail `Axe`, `Pick` et `Hammer`, et remise à la valeur d'origine dès
qu'il en sort. Si les coups suivent l'animation (hypothèse 2.3), cela accélère d'un coup :

| Travail | Accéléré ? |
|---|---|
| Abattre | Oui ×k |
| Démolir un bloc, creuser | Oui ×k |
| Terrassement | Oui ×k |
| Miner filons et rochers | Oui ×k |
| Réparer | Oui ×k |
| Construire (poser un bloc) | **Très peu** : seul le geste de pose, le temps est surtout de la marche |
| Ateliers (forge, établi, laboratoire) | **Non** (états `Forge` / `Lab` exclus : la trousse sert dehors) |
| Marche, course, escalade | **Non** (pas de conflit avec Météo, qui écrit `Movement.Walking/Running`) |

Levier de repli, si les coups ne suivent pas l'animation (à décider par le développeur après vérification, et à noter
dans les « Écarts ») : multiplier par k la valeur appliquée par coup (WoodCutting, BlockBreaking, TerrainDamage, les 60
du terrassement, les dégâts de minage). L'effet est le même pour le joueur, les gestes restent à la vitesse normale.
Le repli ne doit **jamais** toucher un Bricktron sans trousse.

Cas limites :
- Un ouvrier sans trousse : aucun changement, jamais d'outil amélioré (filtre sur `SelectBestTool`, voir 3.5).
- Une animation de travail interrompue (fuite, ordre) : la vitesse de l'Animator est remise à l'origine.
- Un soldat (chevalier, archer…) ne peut pas porter de trousse : l'accessoire n'est pris que par un ouvrier
  (`CanEquipRackContent` côté jeu ; si un soldat la prend quand même, elle n'a pas d'effet sur le combat).
- Un ouvrier qui porte un objet (planche, pierre) n'a pas d'outil en main : pas d'effet pendant le transport.

### 3.4 Apparence et icône

- **Trousse** : clone d'un accessoire existant du râtelier (proposition : la sacoche / `Sachel` ; sinon un autre
  accessoire neutre), teinté gris acier (palier 1) ou acier bleui avec reflet doré (palier 2). Teinte par
  `new Material(src)` + `_Color`, comme le mage.
- **Outils améliorés** : clones teintés des outils de l'ouvrier (hache, pioche, marteau), mêmes modèles et animations :
  `CsrHacheFer`, `CsrPiocheFer`, `CsrMarteauFer` (palier 1, gris acier), `CsrHacheRenforcee`, `CsrPiocheRenforcee`,
  `CsrMarteauRenforce` (palier 2). Ils sont magiques comme les outils d'origine (détruits quand lâchés).
- **Icône** de la trousse dans le menu de la forge et au râtelier : icône d'origine de l'accessoire cloné, teintée, via
  `Icones.Enregistrer` (l'IA) ; pas de nouvel art.

### 3.5 Règles techniques à respecter (leçons du mage)

1. **Catégorie** : la trousse et les outils clonés ne doivent pas porter une catégorie listée dans
   `OccupationsPerTools`. Si la catégorie gardée est nécessaire au râtelier, corriger le métier par postfixe sur
   `Occupation.Get*FromToolbag`, de préférence via un point d'extension commun de l'IA (partagé avec Magique) plutôt
   qu'un deuxième jeu de postfixes concurrents.
2. **`SelectBestTool`** : postfixe qui remplace l'outil choisi par son clone amélioré **seulement** si l'ouvrier porte la
   trousse du palier correspondant, et qui remplace tout clone amélioré par son modèle sinon. Il doit cohabiter avec le
   postfixe du mage (même méthode) : ordre Harmony explicite, chaque postfixe ne touche que ses propres clones.
3. **Fabrique recréée** : revérifier toutes les 5 s (dans `Logistique.Plugin.Update`) que les 8 clones (2 trousses,
   6 outils) existent toujours, et les refaire sinon, comme `VerifierKit`.
4. **Pas de patch sur `HasWepon`** (aucun appelant) ni sur `Labor.SpawnTool` seul (sans appelant connu, écart du mage) :
   passer par `Toolbag`.
5. **Toujours créer les objets C#** (clones, recettes) même avec le réglage coupé, pour que les sauvegardes qui en
   contiennent se chargent ; seul l'effet (cadence, choix des clones) et la recette au menu sont coupés.

### 3.6 Usure

Pas d'usure (proposition) : la trousse est un investissement définitif, comme les kits de soldat et le kit du mage.
Elle reste au râtelier si l'ouvrier meurt ou la lâche (c'est un objet réel, non magique), exactement comme un kit.

### 3.7 Interactions avec l'IA du projet

- **Répartition des tâches** : inchangée. Un ouvrier avec trousse n'est pas préféré pour une tâche (proposition ;
  voir question 8). Le joueur affecte ses ouvriers équipés comme il veut.
- **`Ramassage`** (`mods/AI/Ramassage.cs`) : concerne la construction, donc sans lien ; la trousse ne doit pas compter
  comme un objet porté ni empêcher `CanChopTrees` (« inventaire vide ») : elle est dans l'emplacement accessoire, pas
  dans les mains. **À vérifier** : si l'emplacement accessoire compte dans l'inventaire, `CanChopTrees` deviendrait faux
  et l'ouvrier n'abattrait plus. Ce serait bloquant.
- **`Bloques`** (`mods/AI/Bloques.cs`) : sans lien (accessibilité des blocs).
- **`Rangement`** (`mods/AI/Rangement.cs`) : la trousse compte comme un accessoire dans le remplissage du râtelier
  (armes + accessoires + chapeaux) / 12 ; c'est voulu.
- **Mage bâtisseur** : la baguette occupe la main et la catégorie du mage ; la trousse est un accessoire. Les deux sont
  indépendants : la trousse ne fait pas d'un ouvrier un mage, le kit du mage ne donne pas d'outils améliorés. Un mage ne
  frappe pas avec un outil : la trousse ne lui sert à rien et elle ne doit pas lui être proposée en priorité.

## 4. Réglages (F1, plugin Logistique, section « Outils améliorés »)

| Clé | Type | Défaut | Jeu d'origine | Plage | Description |
|---|---|---|---|---|---|
| `Activer` | bool | true | false | — | Ajoute les deux trousses à la forge et leur effet. false : recettes cachées, trousses existantes sans effet (gardées dans la sauvegarde). Même valeur pour tous les joueurs. |
| `MultiplicateurFer` | float | 1.5 | 1 | 1 – 3 | Vitesse de travail avec la trousse de fer. 1 = aucun effet. |
| `MultiplicateurRenforce` | float | 2 | 1 | 1 – 4 | Vitesse de travail avec la trousse renforcée. |
| `AccelererConstruction` | bool | true | false | — | Applique aussi le multiplicateur au geste de pose d'un bloc (gain faible). |

Coûts : fixés dans le code pour la première version (pas de réglage, la recette est partagée entre joueurs). Le réglage
est relu en jeu sans redémarrer pour les multiplicateurs ; `Activer` prend effet au prochain chargement de partie
(recettes enregistrées au chargement Lua).

Ajout à la description des valeurs « Logistique 0.x : pas d'outils améliorés » selon l'usage du projet.

## 5. Textes visibles

| Clé / emplacement | FR | EN |
|---|---|---|
| Recette 102 (menu forge) | Trousse d'outils de fer | Iron toolkit |
| Infobulle 102 | Un ouvrier qui la porte travaille 1,5 fois plus vite : abattre, creuser, miner, terrasser, réparer. À ranger au râtelier. | A worker carrying it works 1.5 times faster: chopping, digging, mining, landscaping, repairing. Store it in a weapon rack. |
| Recette 103 | Trousse d'outils renforcés | Reinforced toolkit |
| Infobulle 103 | Un ouvrier qui la porte travaille 2 fois plus vite : abattre, creuser, miner, terrasser, réparer. À ranger au râtelier. | A worker carrying it works twice as fast: chopping, digging, mining, landscaping, repairing. Store it in a weapon rack. |

Le multiplicateur affiché dans l'infobulle reprend la valeur du réglage (arrondie à 0,1). Textes ajoutés par les
superpositions de Logistique (fichiers de langue, Latin-1, CRLF).

## 6. Multijoueur, sauvegardes, performances

**Multijoueur**
- Identifiants des clones et des recettes dérivés des noms `Csr…` : tous les joueurs doivent avoir Logistique avec le
  même réglage `Activer` (comme l'échelle).
- La logique (choix de l'outil, fabrication, dégâts si levier de repli) tourne **chez l'hôte**. La cadence de
  l'animation est appliquée localement chez chaque joueur à partir de l'accessoire porté, qui est déjà répliqué par le
  jeu : **pas de nouveau message réseau** (numéros 9431-9439 inchangés).
- Un invité dont le multiplicateur diffère verra des gestes à une autre vitesse, mais le travail réel suit l'hôte.

**Sauvegardes**
- Les trousses sont des objets réels dans les râteliers ou sur les ouvriers : elles sont sauvegardées par le jeu.
- Les outils améliorés sont magiques et recréés à la volée : en pratique non sauvegardés ou recréés au chargement.
- Avec `Activer` = false : la partie se charge, les trousses restent, sans effet.
- Sans Logistique : une sauvegarde contenant une trousse fait référence à un gabarit `Csr` inconnu. Comportement à
  tester ; recommandation : documenter « non pris en charge » dans le README, comme pour l'échelle et la brouette.

**Performances**
- Un test par ouvrier au changement d'état d'animation (pas à chaque image) ; revérification des clones toutes les 5 s.
- Pas de recherche dans la scène à chaque image.

## 7. Risques

1. **Inventaire** : si l'accessoire compte dans l'inventaire, `CanChopTrees` (inventaire vide) devient faux. Bloquant :
   à vérifier en premier.
2. **`DropUnrelatedTools`** : la création d'un outil pourrait faire lâcher la trousse. Bloquant : l'exclure.
3. **Emplacement accessoire occupé** : l'ouvrier a peut-être déjà un accessoire (sac). À vérifier ; sinon la trousse
   remplace ce sac et le sac d'origine doit être rendu à l'identique en la retirant.
4. **Cadence sans effet** : si les coups ne suivent pas l'animation, passer au levier de repli.
5. **Postfixes concurrents** avec Magique sur `SelectBestTool` et `Occupation.Get*FromToolbag`.
6. **Construction peu accélérée** : risque de déception, d'où l'honnêteté des infobulles (la construction n'y figure pas).

## 8. Lignes de journal attendues (`BepInEx\LogOutput.log`)

- `Patch OK : outils améliorés (cadence de travail)` (ou `(dégâts par coup)` si levier de repli)
- `Patch OK : outils améliorés (choix des outils, SelectBestTool)`
- `[Outils] clones créés : 2 trousses, 6 outils`
- `[Outils] recettes 102 et 103 ajoutées à la forge`
- au plus une fois par minute : `[Outils] coups accélérés : N (palier 1), M (palier 2)`
- en cas de fabrique recréée : `[Outils] clones refaits : K`

## 9. Critères d'acceptation

1. Avec `Activer` = true, le menu de la forge affiche « Trousse d'outils de fer » et « Trousse d'outils renforcés »
   avec leur icône, en plus de KnightKit et Cog ; le journal contient les lignes `Patch OK` du § 8.
2. Les deux trousses se fabriquent avec les coûts annoncés et sont rangées dans un râtelier par les ouvriers.
3. Un ouvrier cliqué sur le râtelier prend la trousse ; il **reste ouvrier** (icône, roue d'ordres et métier inchangés).
4. Avec la trousse de fer, cet ouvrier tient une hache, une pioche et un marteau gris acier ; avec la renforcée, la
   teinte du palier 2. Les autres ouvriers gardent les outils d'origine.
5. Sur deux arbres identiques, l'ouvrier avec trousse de fer abat environ 1,5 fois plus vite qu'un ouvrier sans trousse
   (chronomètre : écart attendu 1,3 à 1,7) ; avec la renforcée, environ 2 fois (1,7 à 2,3).
6. Même mesure pour creuser 10 blocs de terre, démolir 5 blocs de pierre, terrasser une zone, miner un filon de fer.
7. Avec la trousse, l'ouvrier abat toujours des arbres (aucune perte d'aptitude, risque 1) et ne lâche pas sa trousse en
   changeant d'outil (risque 2).
8. Le travail à la forge et la marche ne sont pas plus rapides avec une trousse.
9. Mettre `MultiplicateurFer` à 1 en cours de partie : l'ouvrier revient à la vitesse normale sans redémarrer.
10. Avec `Activer` = false : les recettes ne sont plus à la forge, une sauvegarde contenant des trousses se charge sans
    erreur, les trousses sont au râtelier et n'ont aucun effet.
11. Un ouvrier qui porte la trousse et qui meurt laisse la trousse au sol ; elle peut être reprise.
12. Avec Magique : le kit du mage fonctionne toujours, un mage ne devient pas porteur d'outils améliorés, un ouvrier avec
    trousse ne devient pas mage. Aucune ligne d'erreur `[Outils]` ni `[Mage]`.
13. Sauvegarder puis recharger 3 fois : la forge propose toujours les deux recettes, les outils améliorés réapparaissent
    (ligne `[Outils] clones refaits` possible, jamais d'erreur).
14. Multijoueur (hôte + invité, mêmes plugins) : l'invité voit les outils teintés et des gestes accélérés sur l'ouvrier
    de l'hôte ; le travail avance au même rythme des deux côtés.
15. Aucun ralentissement mesurable (Diag, F8) avec 20 ouvriers dont 10 équipés.

## 10. Questions ouvertes (avec recommandation)

1. **Trousse ou outils séparés ?** Recommandation : trousse (une recette par palier, pas d'outil lâché au sol).
2. **Atelier** : forge (`fy_Anvil`), qui n'a que 2 recettes. Recommandation : oui.
3. **Paliers et multiplicateurs** : 2 paliers, ×1,5 et ×2. Recommandation : oui ; ×3 serait trop fort pour le rythme
   du jeu (un terrassement de début de partie deviendrait trivial).
4. **Coûts** : 2 fer + 2 planches ; 4 fer + 1 rouage + 2 planches. Recommandation : ces valeurs pour le premier test,
   ajustées selon le ressenti.
5. **Usure** : aucune. Recommandation : aucune (cohérent avec les kits et le mage).
6. **Construction peu accélérée** : acceptable ? Recommandation : oui, et le dire (l'infobulle ne promet pas la
   construction) ; accélérer la marche des bâtisseurs serait une autre fonctionnalité.
7. **Palier 2 au cristal purifié si Magique est présent ?** Recommandation : non pour la première version (pas de
   recette qui change selon les plugins installés : plus simple en multijoueur).
8. **Ouvriers équipés préférés pour abattre et creuser ?** Recommandation : non (contrôle laissé au joueur).
9. **Levier** : cadence de l'animation ou dégâts par coup ? Recommandation : cadence (visible, couvre tout), dégâts en
   repli seulement si la vérification technique l'impose.
10. **Sans Logistique** : sauvegarde avec trousses non prise en charge ? Recommandation : oui, documenté dans le README.

## Écarts à la conception

Notés par le développeur à l'implémentation (Logistique 0.1.2, `mods/Logistique/OutilsAmeliores.cs`). Les questions
ouvertes du § 10 suivent toutes la recommandation de la fiche.

1. **Choix des outils** : le jeu ne passe pas seulement par `Toolbag.SelectBestTool`. Les outils du travail viennent de
   `WorkNodeGenerator.Work` (`EquipMagicalTool(RecommendedTools[état])`) et de `ToolNode.GoEquipBestToolOfType`
   (`SelectBestTool` → `HasTool` → `SpawnEquip`). La variante du palier est donc imposée sur `EquipMagicalTool`,
   `SpawnEquip`, `HasTool(clé)` (vrai seulement pour la bonne variante : l'outil change au geste suivant) et
   `UnequipTool(clé)` ; `SelectBestTool` ne fait que ramener un clone à l'outil d'origine.
2. **Pas de point d'extension commun dans l'IA** : `Occupation.Get*FromToolbag` n'est pas patché (la trousse est un
   outil « esthétique », ignoré par `CompileToolStatistics` : le métier ne change pas). Le seul patch commun avec Magique est
   un postfixe de `SelectBestTool` qui ne touche que les clones de chaque plugin. Magique n'est pas migré.
3. **Trousse = clone de la sacoche d'artificier** : elle garde la catégorie d'accessoire de la sacoche. Risques : qu'elle
   complète un kit d'artificier au râtelier ou qu'un soldat la prenne. À vérifier en jeu.
4. **Râtelier** : le jeu ne donne que des kits complets (`HasFullKit`). Postfixes sur `ToolRack.GetContextualActionFor`,
   `ToolNode.CanEquipRackContent` et `ToolRack.GetKit` : un ouvrier sans trousse, cliqué sur un râtelier qui en contient une,
   prend la meilleure. Conséquence : sur un tel râtelier, cet ouvrier n'a plus l'ordre « vider le râtelier »
   (`GoPickUpFrom`). Le jeu réserve « ranger au râtelier » (`GoStoreInRack`) aux soldats ; depuis le retour du 18/12
   (« le bricktron avec la sacoche dans le dos ne peut pas se déséquiper »), un ouvrier porteur de trousse cliqué sur un
   râtelier de sa faction qui a de la place la repose (postfixe `RangerTroussePostfix`). Pour ce rangement, seule la
   trousse compte pour la place (`Recepteur.HasRoomForAllOf`) et seule elle passe au râtelier (`StoreFromToolBag`) : la
   hache et la pioche restent dans le sac. S'il porte des ressources, il les range d'abord (ordre du jeu).
   **Porteur de trousse qui change de métier** (retour du 18/12 : un archer porteur de trousse ne pouvait plus se
   déséquiper, l'ordre « ranger l'équipement » se répétait sans fin). `Toolbag.Tools()` omet les outils esthétiques, donc
   la trousse : le jeu ne la voit ni pour la place, ni au rangement, ni dans `DropUnrelatedTools`. Règles depuis :
   - le rangement « trousse seule » ne vaut que pour un **ouvrier** (`Occupation` = Builder) ; s'il échoue, l'ordre
     échoue proprement (pas de boucle) et il garde sa trousse ;
   - un **soldat, archer ou autre métier** range son équipement comme dans le jeu ; la trousse est rangée en plus,
     explicitement, si le râtelier a encore de la place, sinon elle reste dans son sac sans rien bloquer ;
   - un porteur de trousse qui **prend un kit de soldat** au râtelier repose sa trousse dans ce râtelier s'il a la place,
     sinon dans le râtelier libre le plus proche de sa colonie à moins de 15 m (dépôt sans transport), sinon la garde dans son sac (chez l'hôte) ; jamais au
     sol, où une trousse est invisible et perdue ;
   - limite : si une pièce du kit demande l'emplacement occupé par la trousse gardée (cou), le jeu ne l'équipe pas
     (sans perte, la pièce reste au râtelier).
   Journal : « a pris un kit de soldat au râtelier « … » : trousse reposée dans « … » » (ou « … et garde sa trousse »),
   « a reposé sa trousse … avec le reste de son équipement », « … reste dans son sac, le râtelier n'a pas de place pour
   elle », et pour un ouvrier « ordre annulé, il garde sa trousse (essais suivants résumés une fois par minute) » puis au
   plus un bilan par minute.
5. **Cadence** : vitesse de l'`Animator` relue toutes les 0,25 s d'après le paramètre `WorkState` (hache 4, pioche 5 ;
   marteau 3 et engin de siège 2 seulement si `AccelererConstruction`). Les coups étant des événements d'animation, le délai
   anti-doublon `AnimationEvent.SleepDelay` est divisé par k (postfixe `AnimationEventBoard.NewEvent`). Pas de repli
   « dégâts par coup ». `WorkState` peut rester posé pendant une courte marche : l'ouvrier marcherait alors plus vite
   jusqu'à 0,25 s. L'échelle (Logistique) garde la priorité sur la vitesse de l'animation pendant l'escalade.
6. **Exclusions** : `Ouvriers.Exclus` (IA 0.41.2) est consulté, mais le mage bâtisseur (Magique) ne s'y est pas encore inscrit.
7. **Textes** : `language.csv` est en UTF-8 (pas en Latin-1 comme les Lua) ; le multiplicateur de l'infobulle est celui
   du réglage local, arrondi au dixième (`CsrTexteTrousse`).
8. **Multijoueur** : la cadence est appliquée par chaque machine à partir de ses réglages et de l'équipement répliqué ; si le
   sac n'est pas répliqué chez l'invité, il voit les gestes à vitesse normale (critère 14 à vérifier).
9. **Kits de soldat (suite du point 3, relecture)** : plutôt que retirer à la trousse sa catégorie d'accessoire, la solution
   retenue garde le clone tel quel et ajoute des postfixes sur `ToolRack.GetKit` et `ToolRack.HasFullKit` qui retirent les
   trousses des kits de soldat ; `Knowledge._ClosestToolFrom_Test` ne propose plus une trousse à un soldat. Une trousse ne
   complète donc jamais un kit de chevalier, d'archer ou d'artificier.
10. **Numéros de recette fixes** : 245 (fer) et 240 (renforcée), calculés par `Fabrique.IdRecetteStable` de l'IA
   (255 - (n° Lua - 100) × 5 - pièce, pour tenir dans un octet de la file d'atelier ; n° Lua 102 et 103), au lieu du numéro suivant libre, qui changeait selon les plugins installés.
11. **Infobulle** : « abat, creuse, mine et terrasse k fois plus vite » ; la réparation n'est plus citée, car elle dépend
   du réglage `AccelererConstruction`.
12. **Capacité de la forge élargie** : la forge d'origine ne prend que du fer. Pour que les ingrédients des trousses
   puissent y être livrés, chaque forge accepte fer 4, engrenage 1, planches 2 et plusieurs ressources à la fois, et son
   plafond d'ingrédients à aller chercher est relevé (`CraftingInventory._resourceCap`). Avec `Activer` faux, la capacité,
   l'option « plusieurs ressources » et le plafond d'origine de chaque forge sont remis.
13. **Trousse posée à côté de la forge** : les deux recettes de trousse sont en `DropOnCompletion`. La trousse finie
   tombe à côté de la forge au lieu d'y être rangée, et le jeu ne demande pas de place pour elle dans la forge. Ajouter
   la trousse à la capacité de la forge lui aurait fait accepter de vraies sacoches d'artificier. Avec `Activer` faux,
   les recettes reprennent leur valeur d'origine.
14. **Planches déposées à la forge** : un ouvrier qui porte des planches et qu'on clique sur une forge peut y déposer ses
   planches, puisque la forge les accepte maintenant. La forge étant en rangement automatique (`AutoStore`), un ouvrier
   les ressort ensuite vers un stockage.

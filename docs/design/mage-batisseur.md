# Mage bâtisseur : construire en faisant léviter les ressources

Plugin : **Magique** (`fr.kiwisavage.castlestoryrework.magique`). Apparence (baguette, cape, sans sacoche) : fiche
`docs/design/personnages/mage-batisseur.md` (character-designer), non détaillée ici.
Clés nouvelles proposées : `Accessories.CsrBaguette`, `Accessories.HeldCsrBaguette`, `Accessories.CsrCape`,
`Accessories.HeldCsrCape`, recette Lua n° **101** `Recipe.CsrKitMage`.

## Problème / objectif joueur
Idée de l'utilisateur (ROADMAP, 13/12/2026) : « utiliser les cristaux bleus raffinés (purifiés), cette nouvelle ressource
va permettre de créer une nouvelle unité de construction qui pourra faire voler les ressources pour les construire (avec
une portée limitée bien sûr) ».

Aujourd'hui le cristal purifié ne sert qu'au portail. Et sur un grand chantier (rempart, tour), l'essentiel du temps des
ouvriers part en allers-retours entre la palette et le bloc : le joueur regarde une file de Bricktrons marcher, il attend.
Objectif :
- donner au cristal purifié un **débouché qui accélère la construction** sans court-circuiter le jeu (il faut toujours
  récolter, stocker, et placer ses palettes près du chantier) ;
- un spectacle lisible : on **voit** les briques s'envoler de la palette et se poser dans le plan, avec la signature
  visuelle de la magie du mod (lueur bleue, lucioles) ;
- le contrôle reste indirect : le joueur crée le mage, place ses stockages ; le mage choisit seul ses chantiers comme un
  ouvrier.

Ressenti visé : avant, « mes ouvriers passent leur vie à marcher » ; après, « je pose une palette au pied du mur et mon
mage le monte en restant planté là, baguette levée ».

## Comportement d'origine (sources)
**Métiers.** Il n'existe qu'une classe de Bricktron du joueur (`Builder`) ; le métier se déduit des **outils portés** :
- `Occupation.OccupationsPerTools` et `JobPerTools` associent une catégorie d'outil (`Adjectif.knightTool`,
  `archerTool`, `geomancerTool`…) à un type (`Knight`, `Archer`) et à un métier (`Knight`, `Artificer`…) ; sans outil
  reconnu, le Bricktron reste `Builder` (`notes/decompiled/firstpass-full/Brix.Game.AI/Occupation.cs:53-119`, `:254-264`).
  Les deux énumérations sont fermées (`Occupation.cs:19-41`) : pas de nouveau métier sans casser sauvegardes et Lua.
- `Builder.IsWorker()` = type `Builder` (`Builder.cs:136-139`) : seul un ouvrier prend chantiers, rangement, ateliers.
  Le changement de métier passe par `Labor.OnOccupationChange` (`Labor.cs:461-474`).
- Icône et sons dépendent du métier (`Builder.cs:19-65`).
- Un ouvrier crée ses outils de travail à la volée (hache, pioche) et **lâche les outils sans rapport**
  (`Labor.SpawnTool` → `DropUnrelatedTools`, `Labor.cs:520-530`) ; creuser/abattre/miner exige une main libre
  (`Builder.cs:196-214`).

**Équipements.** Les kits se fabriquent dans un atelier (`Meta_Operable.lua:20-49` : établi, forge, laboratoire ; l'autel
de magie du jeu `fy_Altar` fait le kit d'artificier, `Meta_Operable.lua:44-49`), sont rangés au **râtelier**
(`Blueprints.Toolrack`, `Meta_Structure.lua:4`) puis pris par un Bricktron (`Order.GoEquipRackContent`,
`ToolNode.GoEquipRackContent`, `Order.cs:25`). Un râtelier compte arme + accessoire + chapeau, 4 kits
(`mods/AI/Rangement.cs:3-11`). Le bâton de l'artificier existe (`Accessories.Staff` / `HeldStaff`,
`Accessories.cs:99-101`).

**Construction.** `BuildGoal.GetWorkNode` : si l'ouvrier porte déjà ce qu'il faut, `GoStoreIn` ; sinon
`FindAndPickUp(recepteur du chantier)` puis `GoStoreIn` (`BuildGoal.cs:106-126`), donc **un aller à la source puis un
retour au chantier** par charge. La source est `Knowledge.ClosestObjectToPickup` (`Labor.cs:742-746`). `IsMatchFor`
exige un chantier valide, atteignable (`CanReachWithKnowledge`) et une ressource trouvable (`BuildGoal.cs:233-287`) ;
priorité : bas d'abord, puis distance, −10 si un autre ouvrier y est déjà (`BuildGoal.cs:205-211`). Démolir (plan
« anti ») exige `CanBreakVoxels` (`BuildGoal.cs:270-277`). Le plan se transforme quand son récepteur est plein
(`Blueprint.OnReceivedNewItem`, cf. `mods/Magique/Capacites.cs:7-11`).

**Ce que le mod fournit déjà.** Cristal purifié `RawResources.CsrCristalPurifie`, recette Lua n° 100
(`mods/Magique/FournaiseMagique.cs:29-30`), objet tenu cloné depuis `HeldIron1-3` (`mods/Magique/PortagePurifie.cs:43-80`,
modèle de clonage d'accessoire) ; « mains vides » réglable par d'autres plugins (`mods/AI/Portage.cs:54-55`,
`CarryTypePostfix` :78-87) ; lucioles dépouillées de tout comportement et son `Bricktron_Spawn` (fiche
`docs/design/portail-magique.md`, section « Lucioles : visuel seulement ») ; brouette garée = récepteur de type palette
(`docs/CHANGELOG.md:7`).

## Comportement visé

### 1. Obtenir un mage : le kit de mage bâtisseur
- **Recette** « Kit de mage bâtisseur » ajoutée à l'**atelier de magie du jeu** (`fy_Altar`, à côté du kit d'artificier),
  créée à l'exécution comme la recette du cristal purifié (RecipeMaker, numéro Lua 101, entrée dans `Meta_Recipe` et dans
  la liste `Recipes` de `fy_Altar` par Superpositions).
- **Coût par défaut** : 2 cristaux purifiés + 1 planche + 1 tissu (soit 8 cristaux bleus au réglage
  `CristauxParPurification = 4`). Le tissu sert à la cape et donne une étape logique (métier à tisser).
- **Contenu du kit** (un seul ordre de fabrication, plusieurs objets, comme les autres kits) :
  - **arme** : `CsrBaguette`, clone de `Accessories.Staff` (maillage et échelle revus par le character-designer) ;
  - **accessoire** : `CsrCape`, à la place de la sacoche de l'artificier ;
  - **chapeau** : seulement si la fiche personnage en prévoit un (sinon kit de 2 objets ; voir questions).
- Le kit est porté au **râtelier** par les ouvriers comme tout kit. Le joueur sélectionne un ouvrier et le **clique sur
  le râtelier** : l'ouvrier s'équipe (geste du jeu). Ranger le kit au râtelier le rend ouvrier.
- **Catégorie d'outil de la baguette** : surtout **pas** `geomancerTool` (sinon le Bricktron devient artificier, type
  `Archer`, et n'est plus ouvrier, `Occupation.cs:76-82`). La baguette garde une catégorie que les dictionnaires
  `OccupationsPerTools`/`JobPerTools` ignorent : le Bricktron reste **type Builder, métier Builder, ouvrier**. Il est
  reconnu comme mage par la clé de sa baguette dans sa boîte à outils.
- La baguette n'est pas une arme de combat (pas de dégâts ajoutés, `IsWepon` faux) : l'ordre « prendre une arme et se
  regrouper » (`Order.cs:21`) ne la choisit pas.

### 2. Ce que fait le mage
- **Mage = ouvrier spécialisé** (`Specialise = true`) : il ne prend que les **chantiers de construction** (`BuildGoal` non
  « anti ») et ce qu'il faut pour ranger ce qu'il porte. Il refuse démolition, creusage, abattage, minage, récolte,
  rangement général, poussée et vidage de brouette. Avec `Specialise = false`, il fait tout ce que fait un ouvrier, mais
  seuls les chantiers profitent de la lévitation ; creuser/abattre/miner restent interdits (ils lui feraient lâcher sa
  baguette, `Labor.cs:525`).
- **Ateliers** (billot, forge, métier à tisser…), quel que soit `Specialise` (0.3.5, demande du 21/12/2026) : le mage y
  travaille comme un ouvrier, **avec l'outil du jeu en main** le temps du travail (hache au billot, marteau à la forge et
  aux établis : celui que le jeu équipe au début du travail), baguette rangée ; à la fin du travail, l'outil est recaché
  et il reprend sa baguette. Il y apporte aussi les ingrédients et en range la production. Un ouvrier ordinaire peut le
  remplacer comme opérateur, mais seulement entre deux travaux, jamais pendant. L'état est suivi chez l'hôte et chez
  chaque invité, y compris un invité arrivé pendant un travail.
  Limites restantes : la bascule est relue au plus toutes les 0,25 s (ou à l'image qui suit un début de travail), donc
  la baguette peut réapparaître jusqu'à 0,25 s après la fin ; un atelier détruit en plein travail rend la baguette à la
  relecture suivante. (0.3.4 refusait tout travail aux ateliers : le mage coupait les troncs « sans hache ».)
- Les **ordres directs** du joueur (prendre ici, ranger là, aller à) restent ceux d'un ouvrier : marche normale.
- Face au danger : comme un ouvrier (la baguette ne donne aucune attaque).
- Sa vitesse de course, sa capacité de port et ses priorités de chantier sont celles d'un ouvrier (règles de
  `BuildGoal.PriorityFor` et de l'IA du mod inchangées : bas d'abord, distance, ordre de construction).

### 3. Le sort de lévitation (un chantier, une charge)
Un mage qui a choisi un chantier :
1. **Se place** : s'il est à au plus `PorteeDePose` cases (distance 3D entre le mage et le centre du bloc du plan, défaut
   11 depuis le retour en jeu du 18/12, 6 auparavant) d'un chantier, il ne bouge pas ; sinon il marche vers le chantier
   comme un ouvrier et s'arrête dès qu'il entre dans `PorteeDePose - 0,5`, puis pose à distance. Même chose s'il a dû
   aller chercher la ressource à pied : il revient vers le bloc jusqu'à portée seulement. Le chantier doit rester **atteignable selon le jeu** (`IsMatchFor`, `BuildGoal.cs:262-269`) : le mage
   ne construit pas ce que personne ne peut atteindre.
2. **Choisit une source** : parmi les objets que le jeu propose de ramasser (`ClosestObjectToPickup`), la plus proche
   **du mage** qui contient la ressource voulue et se trouve à au plus `PorteeSources` cases de lui (défaut 20, 14 auparavant). Sources
   admises : stockages, palettes, objets au sol, sortie d'atelier, **brouette garée** (pas une brouette poussée ni en
   cours de vidage). Les chantiers, et les objets réservés par un autre Bricktron, sont exclus.
   Avec `LigneDeVue = true`, la source doit en plus être visible (aucun bloc plein sur le segment baguette → source).
3. **Lance le sort** (geste de baguette, 0,6 s) : la charge (le besoin du chantier, porté à au moins
   `ChargesPorteesParMagie` objets, défaut 3, dans la limite de capacité du jeu pour cette ressource) **quitte la source** et passe dans l'inventaire du mage. Elle s'affiche comme 1 à 3 objets volants
   (maillage de l'objet tenu correspondant, ex. `HeldBrick`, `HeldPlank2`, `HeldCsrPurifie1`), espacés de 0,2 s.
4. **Vol** : trajectoire en arc (montée jusqu'à 1,5 case au-dessus du plus haut des deux points, puis descente) à
   `VitesseVol` cases/s (défaut 6). L'objet tourne lentement et laisse une traînée de lucioles. Le vol traverse les blocs
   (c'est de la magie ; pas de calcul d'obstacle).
5. **Arrivée** : à l'atterrissage du dernier objet, la charge est **déposée dans le chantier** depuis la position du
   mage (même effet que `GoStoreIn` : réservation, son de pose, transformation du plan quand il est plein). Petit éclat
   bleu sur le bloc.
6. Le mage enchaîne : chantier suivant à portée (aucun pas si à moins de `PorteeDePose`), sinon il marche jusqu'à
   portée ; les charges en trop (orbite) servent aux blocs suivants sans repasser au stockage.

Un seul sort à la fois par mage. Pas de recharge : la cadence vient du geste et du vol (≈ 0,6 s + distance / 6 + 0,4 s
de pose).

**Règle de sûreté** : l'objet est **toujours** dans un récepteur du jeu (source, inventaire du mage, chantier). Le vol
n'est qu'un visuel. Donc rien n'est perdu ni dupliqué si le sort est interrompu, en réseau ou dans une sauvegarde.

### 4. Cas limites
| Cas | Résultat |
|---|---|
| Aucune source à portée | `HorsPortee = 0` (défaut) : il va chercher à pied comme un ouvrier (voir le visuel plus bas). `HorsPortee = 1` : il renonce au chantier (erreur « je ne trouve pas ce qu'il me faut », comme le jeu) et le laisse aux ouvriers. |
| Source vidée par un autre entre le choix et le sort | Nouveau choix immédiat ; après 2 échecs, il suit `HorsPortee`. |
| Chantier annulé, terminé par un autre ou devenu invalide pendant le vol | Les objets reviennent en vol vers le mage et restent dans son inventaire : il les pose dans un autre chantier à portée ou les renvoie en lévitation vers un stockage à portée (sinon il range à pied). |
| Mage interrompu (ordre du joueur, danger, mort) pendant le vol | Les objets disparaissent dans un petit éclat près du mage ; la charge est dans son inventaire, le jeu la traite comme d'habitude (il la porte, ou la lâche s'il meurt). |
| Charge plus grande que le besoin | Il prélève au moins `ChargesPorteesParMagie` objets (défaut 3) : le surplus reste en orbite pour les blocs suivants ; s'il en reste à la fin, le jeu le traite comme le reste d'un ouvrier. `ChargesPorteesParMagie = 1` : seulement le besoin. |
| Plusieurs mages et ouvriers sur le même mur | Règles du jeu : −10 de priorité si un autre travaille déjà sur ce bloc, réservations des objets ; deux mages ne visent jamais le même objet. |
| Brouette garée à portée | Source valide : la combinaison brouette + mage est voulue (la brouette rapproche les matériaux, le mage les pose). |
| Plan « anti » (démolition) | Jamais pris par le mage. |
| Mage hors chantier qui porte des objets | Il les renvoie en lévitation vers le stockage le plus proche à portée, sinon il range à pied. |
| Baguette rangée ou lâchée | Il redevient un ouvrier normal sur-le-champ (sort en cours : comme « mage interrompu »). |

### 5. Visuels et sons
- **Objets portés** : le mage ne tient jamais rien en main (`Portage.MainsVides` pour un mage) ; jusqu'à 3 charges
  gravitent autour de son buste dans un halo bleu, avec une luciole chacune et une faible lueur (détail dans
  `personnages/mage-batisseur.md`, « Charges en orbite »). Ce visuel sert aussi quand il va chercher à pied hors
  portée, et c'est ce que voient les clients (voir Multijoueur). `OrbiteDesCharges = false` : objet tenu du jeu.
- **Pendant le sort** : pointe de baguette lumineuse (petit ParticleSystem bleu clair et, si `Lumiere`, une `Light`
  bleue (0,45 ; 0,7 ; 1), portée 3, sans ombre, seulement pendant le sort), geste de baguette (animation existante
  choisie par le character-designer, à défaut celle du dépôt d'objet).
- **Objet en vol** : teinte d'émission bleue légère, `Lucioles` lucioles visuelles par objet (défaut 3, gabarit
  dépouillé du portail : **jamais** de `Firefly` ni de `NetworkIdentity`, sous peine d'apparition de Bricktrons) qui
  suivent l'objet en traînée et s'éteignent 0,5 s après l'arrivée.
- **Départ** : petit éclat de lucioles sur la source. **Arrivée** : éclat bleu sur le bloc (comme l'éclat de la fournaise
  magique).
- **Son** : le jeu joue déjà ses sons de prise et de pose. `Son = true` ajoute `Bricktron_Spawn` au départ du sort, au plus
  une fois toutes les 3 s par mage (défaut : désactivé, trop répétitif pour un mur de 200 blocs).

## Réglages (F1, plugin Magique, section `Mage bâtisseur`)
Le mage n'existe pas dans le jeu d'origine : la valeur « jeu d'origine » est `Actif = false` (pas de recette, une
baguette déjà présente n'a aucun effet et son porteur est un ouvrier ordinaire).

| Clé | Défaut | Valeur d'origine | Plage | Prise en compte |
|---|---|---|---|---|
| `Actif` | `true` | `false` | bool | recette : prochain lancement ; lévitation : immédiate |
| `PorteeSources` (ex-`Portee`) | `20` | — | 4-32 cases | immédiate |
| `PorteeDePose` (ex-`PorteePose`) | `11` | `0` (doit être à une case d'accès, comme un ouvrier) | 0-16 | immédiate |
| `ChargesPorteesParMagie` | `3` | `1` | 1-3 (capacité du jeu en plus) | prochain sort |
| `OrbiteDesCharges` | `true` | `false` (objet tenu du jeu) | bool | 0,25 s |
| `VitesseVol` | `6` | — | 2-20 cases/s | immédiate |
| `HorsPortee` | `0` (va chercher à pied) | — | 0 = à pied, 1 = laisse le chantier | immédiate |
| `Specialise` | `true` | `false` (fait tout le travail d'un ouvrier) | bool | immédiate |
| `LigneDeVue` | `false` | — | bool | immédiate |
| `KitCristauxPurifies` | `2` | — | 1-10 | prochain lancement |
| `KitPlanches` | `1` | — | 0-10 | prochain lancement |
| `KitTissus` | `1` | — | 0-5 | prochain lancement |
| `Lucioles` | `3` | `0` | 0-8 par objet | immédiate |
| `Lumiere` | `true` | `false` | bool | immédiate |
| `Son` | `false` | — | bool | immédiate |

Hors F1 (constantes) : geste 0,6 s, arc +1,5 case, 3 objets volants affichés au plus par sort.

## Textes visibles
En jeu (Lua, français seulement comme les autres textes du mod, cf. `Meta_Operable.lua:55-56`) :
- Recette : **« Kit de mage bâtisseur »** — info : « Baguette et cape. Le Bricktron qui s'en équipe au râtelier fait
  voler les matériaux jusqu'aux chantiers proches. »
- Objets (infobulle du râtelier) : « Baguette de bâtisseur », « Cape de mage ».
- Icône du mage (portrait de sélection) : icône `CsrIcon("mage")` enregistrée par `Icones.Enregistrer` (repli : icône de
  l'artificier).
- EN (README de publication) : « Builder mage kit », « Builder's wand », « Mage cape ».

Descriptions F1 (FR) :
- `Actif` : « Recette du kit de mage bâtisseur à l'atelier de magie et lévitation des matériaux. Désactivé (jeu
  d'origine) : pas de recette, une baguette déjà fabriquée n'a aucun effet. Multijoueur : même valeur pour tous. »
- `Portee` : « Distance maximale (cases) entre le mage et le stockage d'où il fait voler les matériaux. »
- `PorteePose` : « Distance maximale (cases) entre le mage et le bloc qu'il construit sans se déplacer. 0 : il va au pied
  du bloc comme un ouvrier. »
- `VitesseVol` : « Vitesse des matériaux en vol (cases par seconde). »
- `HorsPortee` : « Aucun stockage à portée : 0 = il va chercher à pied, 1 = il laisse le chantier aux ouvriers. »
- `Specialise` : « Le mage ne fait que construire (désactivé : il fait aussi le travail d'un ouvrier, sauf creuser,
  abattre et miner). »
- `LigneDeVue` : « Le stockage doit être visible depuis le mage (aucun bloc entre les deux). »
- `KitCristauxPurifies` / `KitPlanches` / `KitTissus` : « Coût du kit de mage bâtisseur. Prochain lancement ;
  multijoueur : même valeur pour tous. »
- `Lucioles` : « Lucioles qui suivent chaque objet en vol (0 = aucune). Purement visuelles. »
- `Lumiere` : « Lueur bleue au bout de la baguette pendant le sort. »
- `Son` : « Sons du sort » (activé par défaut), avec `Son du sort` (`Alchemist_Attack_Prepare` par défaut) et `Son de pose` (vide par défaut). **Décision de l'utilisateur (13/12)** : le son d'apparition `Bricktron_Spawn` est réservé au cristal et au portail, jamais pour le mage.

## Multijoueur, sauvegardes, performances
**Multijoueur**
- Contenu identique requis chez tous (clés `Csr*` des accessoires, recette n° 101) : déjà la règle de Magique. Les coûts
  du kit et `Actif` doivent être identiques (sinon recette affichée différente de celle de l'hôte).
- **Décisions et transferts sur l'hôte** (IA, réservations, prise et dépose) : un client ne fait rien tourner. Les
  réglages de comportement (`Portee`, `PorteePose`, `VitesseVol`, `HorsPortee`, `Specialise`, `LigneDeVue`) sont ceux de
  l'hôte.
- **Visuels** : l'équipement et l'inventaire du mage sont déjà répliqués par le jeu. Chaque machine affiche donc la
  baguette, la cape et les objets qui **flottent au-dessus de la baguette** pendant le port. **L'arc de vol complet, ses
  lucioles, l'éclat d'arrivée et la lumière sont réservés à l'hôte** en v1 (aucun message réseau ajouté ; le dire dans
  le changelog). Un client voit la palette se vider, l'objet flotter près du mage puis le bloc apparaître.
- Le son optionnel suit les visuels (hôte).

**Sauvegardes**
- Kit au râtelier ou sur le Bricktron : sauvegardé par le jeu sous ses clés `Accessories.CsrBaguette` / `CsrCape`.
  Aucun champ nouveau : le statut de mage se déduit de la baguette au chargement.
- Vol en cours : jamais sauvegardé ; la charge est dans l'inventaire du mage et sera posée après chargement.
- Recette n° 101 et accessoires créés même si les blocs Lua sont coupés (`Superpositions Actives = false`), comme la
  recette n° 100 (`FournaiseMagique.cs:41-43`), pour qu'une sauvegarde qui en contient se charge.
- **Plugin retiré** : comme pour le reste de Magique, non pris en charge. Attendu (à vérifier au test) : la baguette et la
  cape inconnues sont ignorées et le Bricktron se charge en ouvrier ordinaire ; si le chargement échoue, le README le dit.
- `Actif = false` dans une partie avec des mages : baguettes conservées, porteurs = ouvriers ordinaires (ils marchent).

**Performances**
- Choix de source : une recherche par sort (pas par image), filtrée par distance ; `LigneDeVue` = un tracé de voxels par
  candidat retenu (au plus 4).
- Objets volants et lucioles en réserve (24 vols simultanés au plus, puis vols sans lucioles) ; une seule `Light` par
  mage, allumée seulement pendant le sort.
- Pas d'`Update` par Bricktron : un seul `Tick` du plugin pour tous les mages et vols.

**Dépendances pour le développeur**
- Point d'extension à ajouter dans l'IA (le plugin Logistique ne connaît pas Magique) : une liste de prédicats
  « ouvrier à ne pas réquisitionner » (ex. `Ouvriers.Exclus`) consultée par Logistique quand elle choisit un ouvrier
  libre pour pousser ou vider une brouette, et par la relance des inactifs de l'IA.
- À vérifier tôt : que le râtelier accepte la baguette comme arme et la cape comme accessoire sans catégorie de métier
  (`ToolRack.KitCount`, `Rangement.cs:46-65`), et que le dépôt dans un chantier depuis une case non adjacente passe la
  vérification d'accès (`Labor.CanInteract`, `Labor.cs:818-829`). Repli si le râtelier refuse : kit d'un seul objet rangé
  en stockage et ordre « s'équiper » depuis ce stockage.

## Lignes de journal attendues
- `Patch OK : mage bâtisseur (…)` : une ligne par patch Harmony.
- `[Mage] kit : baguette clonée depuis Accessories.Staff, cape … ; recette n° 101 publiée (coût : 2 cristal purifié, 1 planche, 1 tissu).`
- `[Mage] <nom> s'équipe de la baguette : mage bâtisseur.` / `[Mage] <nom> a rangé sa baguette : ouvrier.`
- `[Mage] <nom> fait voler 3 × <ressource> de <source> (9,4 cases) vers <chantier> (x, y, z).` (limitée, avec compteur des
  lignes tues)
- `[Mage] <nom> : aucune source à moins de 14 cases pour <chantier> : va chercher à pied.` (ou `… : laisse le chantier.`)
- `[Mage] sort interrompu (<raison>) : charge gardée par <nom>.`
- Bilan toutes les 5 min s'il y a des mages : `[Mage] bilan : n mage(s), k objet(s) posé(s) par lévitation, p à pied.`

## Critères d'acceptation
1. Le journal contient `Patch OK : mage bâtisseur` et la ligne `[Mage] kit : … recette n° 101 publiée`, sans `Exception`
   liée à `[Mage]`.
2. L'atelier de magie propose « Kit de mage bâtisseur » (icône, nom, info) à côté du kit d'artificier ; la fabrication
   consomme 2 cristaux purifiés, 1 planche, 1 tissu.
3. Le kit fabriqué est porté au râtelier ; le râtelier affiche la baguette (et la cape).
4. Un ouvrier cliqué sur le râtelier prend le kit : il porte baguette et cape, son portrait montre l'icône du mage ; le
   journal écrit `s'équipe de la baguette`. Il reste compté parmi les ouvriers (pas parmi les artificiers).
5. Palette de briques à 8 cases d'un mur en plan : le mage va près du mur puis, sans retourner à la palette, fait voler
   les briques une à une ; chaque brique quitte la palette (le compte baisse), vole en arc avec une traînée de lucioles
   et le bloc du plan se construit à l'arrivée.
6. Sur un mur de plusieurs blocs, le mage ne se déplace pas tant que les blocs restent à 6 cases ou moins de lui.
7. Chronométrage, même mur de 20 blocs, palette à 10 cases : un mage seul finit en moins de la moitié du temps d'un
   ouvrier seul.
8. Palette à plus de 14 cases : le mage va chercher à pied, la charge flotte au-dessus de sa baguette (rien dans ses
   mains), et le journal écrit `va chercher à pied`. Avec `HorsPortee = 1`, il laisse ce chantier et un ouvrier le prend.
9. Une brouette garée pleine près du chantier sert de source ; une brouette en mouvement jamais.
10. Avec `Specialise = true`, un mage sans chantier n'abat pas, ne creuse pas, ne range pas, ne travaille pas à un atelier et
    n'est jamais choisi pour pousser ou vider une brouette ; il attend.
11. Annuler le plan pendant un vol : les objets reviennent vers le mage, aucune brique n'est perdue ni dupliquée (compte
    palette + mage + chantiers identique avant et après).
12. Tuer ou détourner le mage (ordre du joueur) pendant un vol : la charge reste dans son inventaire ou tombe au sol à sa
    mort ; rien ne disparaît.
13. Ranger le kit au râtelier : le Bricktron redevient ouvrier normal (marche, porte en main, peut creuser).
14. Aucun Bricktron n'apparaît au cristal après de nombreux sorts (compter les unités avant et après 50 blocs posés).
15. Sauvegarder pendant un vol puis recharger : le mage a la charge et la pose ; le kit est toujours sur lui ; le
    râtelier garde les kits rangés.
16. `Actif = false` : plus de lévitation immédiatement (le porteur marche comme un ouvrier) ; au lancement suivant, la
    recette n'est plus proposée et la sauvegarde se charge.
17. `PorteePose = 0` : le mage va à côté de chaque bloc avant de le poser (mais garde la source à distance).
    `Lucioles = 0` : vols sans lucioles ; `Lumiere = false` : pas de lueur ; `Son = true` : son d'apparition au plus une
    fois toutes les 3 s par mage.
18. Multijoueur (hôte + client avec Magique) : le client voit le mage équipé, les objets qui flottent près de la baguette,
    la palette qui se vide et les blocs qui se construisent ; l'arc de vol n'est visible que chez l'hôte (attendu en v1).
19. Bilan `[Mage] bilan :` cohérent avec ce qui a été observé (objets posés par lévitation et à pied).

## Questions ouvertes
1. **Où fabriquer le kit** : atelier de magie du jeu (proposé, cohérent avec le kit d'artificier) ou fournaise magique
   (mais elle consomme du soufre et ne fait que des cristaux) ?
2. **Spécialiste ou ouvrier polyvalent** par défaut ? Proposé : spécialiste (une vraie « unité de construction »,
   rôle clair). Revers : un mage sans chantier attend.
3. **Construire hors d'atteinte** (en haut d'un mur sans échelle ni escalier) ? Proposé : non, le chantier doit être
   atteignable comme pour un ouvrier ; sinon le mage remplacerait les échafaudages (option possible plus tard).
4. **Coût à l'usage** : aucun (proposé ; le coût est le kit). Autre piste : la baguette s'use et se brise après N
   objets posés (éclat bleu, il redevient ouvrier), à refaire avec du cristal purifié.
5. **Hors portée** : aller chercher à pied (proposé) ou laisser le chantier aux ouvriers ?
6. **Portée** 14 et pose à 6 cases te conviennent-elles ? **Vitesse** 6 cases/s (un vol de 14 cases ≈ 2,3 s) ?
7. **Son** : `Bricktron_Spawn` comme au portail, mais il serait très fréquent ici. Proposé : désactivé par défaut.
8. **Arc de vol réservé à l'hôte** en v1 (le client voit l'objet flotter près du mage) : acceptable ?
9. **Nom affiché** « Mage bâtisseur » dans le panneau de l'unité (patch Lua de l'interface) ou seulement l'icône en v1 ?
   *Décidé le 20/12/2026 : le nom est affiché.* Le jeu n'a pas de texte de métier ; le seul texte d'une unité est
   l'étiquette au-dessus de sa tête. Arcane 0.3.3 écrit « Mage bâtisseur » sur sa 2e ligne, sous le nom du Bricktron,
   pour les mages du joueur (`MageNom`). Les mages des autres joueurs gardent le nom de leur joueur sur cette ligne.
10. **Chapeau** dans le kit (3 objets comme les autres kits) ou baguette + cape seulement ? À trancher avec la fiche
    personnage.

## Décisions de l'utilisateur (13/12/2026)
- Fabrication du kit (baguette + cape) à l'**atelier de magie** du jeu, coût 2 cristaux purifiés + 1 planche + 1 tissu, équipement au râtelier.
- **Spécialiste de la construction** (`Specialise = true`).
- **Aucun coût à l'usage** : la baguette ne s'use pas.
- Apparence : **chapeau pointu** en plus de la cape et de la baguette, **aucune sacoche** (ni sac de portage).
- Autres questions ouvertes : valeurs proposées par défaut, à revoir après le premier test.

## Écarts à la conception (développeur)
Implémentation : `mods/Magique/MageBatisseur.cs` (Magique 0.2.0). Ce qui diffère de la fiche, et pourquoi :
1. **Kit en trois pièces** (baguette, cape, chapeau) clonées depuis le bâton, la sacoche et le chapeau de l'artificier,
   trois recettes C# sous le seul numéro Lua 101 (comme le kit d'artificier). Le coût total est celui de la fiche,
   réparti sur les pièces (baguette : 1 cristal + les planches ; chapeau : le reste des cristaux ; cape : les tissus).
   Le 6e emplacement de recette de l'atelier n'a pas de touche de raccourci propre. Le total est porté à 3 ingrédients
   au moins (un par pièce : sinon une recette serait vide) ; le manque est pris en planches, avec un avertissement.
2. **Catégorie d'outil gardée** : les clones restent des outils d'artificier (`geomancerTool`) pour que le râtelier les
   accepte ; le métier d'ouvrier est rétabli par des postfixes sur `Occupation` (type, emploi, animations). Pas de
   clone « tenu en main » séparé. Exception : si un autre outil, non marqué mage, est d'une catégorie de tireur (arc,
   fronde, arbalète, alchimiste, artificier), le Bricktron garde son métier d'origine et n'est pas mage.
3. **Préfixe `Labor.SpawnTool` abandonné** : la méthode n'a aucun appelant (C# ni Lua). Le kit d'artificier est protégé
   par un postfixe sur `Toolbag.SelectBestTool` (un clone choisi par le jeu est remplacé par son modèle).
4. **Icône seulement** (décision utilisateur) : postfixe `Builder.get_Icon32`. Les noms de l'infobulle du râtelier
   restent ceux des pièces d'artificier (aucun texte d'objet personnalisé).
5. **Mage loin du bloc** (au-delà de `PorteePose`) : les objets volent jusqu'à lui, puis il va au pied du bloc comme
   un ouvrier (`StoreNode.GoStoreIn`), au lieu de se placer à `PorteePose` cases. L'accessibilité reste celle du jeu.
6. **Attente fixe** au lieu d'un rappel en fin de vol : la tâche attend geste + vol + décalage
   (`600 + distance / VitesseVol × 1000 + 200 × (objets affichés − 1)` ms), puis pose.
7. **Annulation ou ordre du joueur pendant un vol** : la charge est déjà dans l'inventaire du mage dès le départ du
   sort (prise à distance immédiate) ; les objets volants s'éteignent dans un petit éclat là où ils sont au lieu de
   revenir vers lui. L'interruption est vue par un relevé de l'hôte toutes les 0,2 s pendant un sort (tâche du jeu du
   mage changée, ou chantier libéré), journalisée et comptée dans « sorts interrompus » ; l'inventaire n'est pas touché. Rien n'est perdu ni dupliqué (critère 11 :
   comptes à vérifier, l'image du retour n'existe pas).
8. **Quantité** limitée à ce qui manque au bloc (`Recepteur.CanFitUpTo`) et à 20.
9. **Sources exclues** (le mage fait alors le travail du jeu, à pied) : objet au sol, objet dans un autre chantier,
   tenu par un Bricktron, réservé, stockage qui bouge (brouette poussée, détectée par sa vitesse ou un déplacement
   depuis le dernier regard : heuristique). Ligne de vue (`LigneDeVue`) : `Physics.Linecast` entre le mage et le stockage.
10. **Spécialisation** : avec `Specialise = true`, refus de `CleanUpGoal`, `LitterGoal`, `TransformGoal`, `RepairGoal` ;
    toujours refus de `DigGoal`, `LandscapeGoal`, `TreeGoal`, `NatureHarvestGoal`, `BuildStairsGoal` et des plans de
    démolition. Avec `Specialise = false`, il répare. **Non couvert** : opérer un atelier. Depuis Arcane 0.3.3
    (décision du 20/12/2026), le mage est inscrit dans `Ouvriers.Exclus` de l'IA : Logistique ne lui donne ni brouette
    ni trousse d'outils améliorés, quel que soit `Specialise`.
11. **Lumière** : lueur bleue au-dessus du mage pendant le sort (pas fixée au bout de la baguette, dont la position
    dépend du modèle).
12. **Arme** (§ 1, « `IsWepon` faux ») : rien n'est patché. `Toolbag.HasWepon` n'a aucun appelant dans le jeu
    (patch retiré à la relecture) ; l'ordre « prendre une arme et se regrouper » passe par le râtelier
    (`GoEquipBestToolFromRack`, `SelectBestTool`), où un clone choisi est remplacé par la pièce d'artificier d'origine.
13. **`HorsPortee = 1`** : le refus est fait au choix du travail (`BuildGoal.IsMatchFor`, résultat retenu 3 s par
    chantier et par mage), pas seulement à l'exécution, pour éviter une reprise en boucle du même chantier. Une ligne
    `chantier refusé au choix du travail` par couple chantier/mage (au-delà de 12, une toutes les 30 s) ; chaque
    chantier laissé est compté une fois dans le bilan.
14. **Charge qui flotte** : le premier objet porté seulement, copie visuelle au-dessus du mage, vue par tous ; l'IA ne
    montre rien dans ses mains (`Portage.MainsVides`).
15. **Son de pose** : joué seulement quand les objets arrivent au chantier, pas quand ils rejoignent le mage (cas
    « amené puis posé à pied », où le jeu joue son propre son à la pose).
16. **Bilan** : le compteur « à pied » compte des **trajets** (un par travail fait à pied), pas des objets : libellé
    `trajet(s) à pied`. Journal réel du bilan : `[Mage] bilan : n mage(s), k objet(s) posé(s) par lévitation,
    a amené(s) par lévitation puis posé(s) à pied, p trajet(s) à pied, l chantier(s) laissé(s), i sort(s) interrompu(s).`
17. **File de l'atelier** (retour de KiwiSavage : « j'ai demandé la fabrication du mage batisseur ca en a lancé x3 ») :
    le jeu met tout kit en file pièce par pièce (`CraftingStation.lua_AddToQueue` : une commande
    `CmdcraftingQueueRecipe` par `RecipeInfo`), kit d'artificier compris ; il les affiche sous leur nom de pièce
    (bâton, sacoche, chapeau). Depuis Arcane 0.3.2 (#34, « il faudrait que ce soit pièce par pièce »), nos pièces font
    de même : chacune a son numéro Lua (baguette 104, cape 105, chapeau 106 ; le kit garde 101 pour le bouton du menu)
    et sa ligne dans la file, avec son nom, son icône dessinée et son coût. Une pièce se retire seule par le bouton de
    retrait du jeu (pour ne refaire qu'une baguette perdue). Les identifiants C# des pièces (248 à 250, sauvegardes)
    sont inchangés. Limite du jeu : la file n'affiche que 8 lignes, donc 2 kits et demi.
    *(Avant 0.3.2 : les trois pièces étaient regroupées en une ligne « Kit de mage », retirées ensemble.)*
18. **Icône** (retour de KiwiSavage : « l'icone n'est vraiment pas dans la DA du jeu ») : plus de dessin à la main ; le
    portrait d'artificier du jeu (`IconKeys._Artificer`, lu à l'exécution) a son chapeau rouge repeint en bleu cristal,
    prolongé en chapeau pointu avec le contour noir du jeu, et l'emblème du chapeau devient un éclat de cristal. Repli
    sur l'ancien dessin, avec une ligne de journal, si le portrait est illisible. La recette du kit à l'atelier montre la
    même icône (`CsrIcon("mage")`).

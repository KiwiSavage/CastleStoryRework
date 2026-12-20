# Personnalisation des Bricktrons gagnée en jouant (« Garde-robe »)

Fiche de game design. Demande de l'utilisateur du 13/12/2026 : « un système de personnalisation des bricktrons au fur
et à mesure qu'on gagne des points en jouant » (`docs/ROADMAP.md:128-139`). Point de départ : recommandations de
`docs/DECISIONS.md:229-244`.

## Problème / objectif joueur

Aujourd'hui, tous les Bricktrons d'un joueur se ressemblent : seul l'équipement de métier (casque du chevalier,
casquette de l'archer, chapeau d'artificier…) les distingue, et rien ne récompense le joueur sur la durée. Après des
heures de construction, son château a une histoire, ses Bricktrons n'en ont pas.

- **Avant** : des ouvriers interchangeables ; aucune trace de ce qu'on a accompli d'une partie à l'autre.
- **Après** : le joueur gagne des points en jouant normalement (construire, récolter, repousser les Corruptrons,
  survivre aux nuits). Ils débloquent des chapeaux, sacs, couleurs et prénoms qu'il donne à **ses** Bricktrons : « le
  pirate qui pose les remparts », « Bilbo au sac de bonbons ». Il les reconnaît d'un coup d'œil et s'y attache.
- **Contraintes de l'esprit du jeu** : la lisibilité des métiers reste intacte (un bâtisseur ne doit jamais ressembler
  à un chevalier) ; aucune personnalisation n'est imposée ; aucune ne change le jeu par défaut (purement esthétique) ;
  pas de nouvel art 3D (uniquement des modèles et textures déjà livrés avec le jeu).

## Comportement d'origine (avec sources)

### Équipement porté par un Bricktron
- L'équipement est un composant `Tool` porté dans un emplacement `Slot` : LeftHand, RightHand, Head, Back, LeftFoot,
  RightFoot, Neck, Front (`notes/decompiled/firstpass-full/Slot.cs:1-12`). Archétype « chapeau » = `Hat = 0x20`
  (`notes/decompiled/firstpass/Tool.cs:28-38`).
- `Tool.Aesthetic` (SyncVar + JsonProperty, `Tool.cs:43-56`) : un outil esthétique est compatible avec tout
  (`Tool.cs:161-168`) et n'entre pas dans les statistiques de métier. Mais c'est un vrai objet, **enregistré dans la
  sauvegarde** et répliqué par le réseau.
- Le placement à l'écran passe par `Grip` (matrice de prise, membre replié, `notes/decompiled/firstpass/Grip.cs:11-61`)
  et `GripSocket` ; `GripSocket.AdjustFactionVision` allume ou éteint les MeshRenderer placés sous la prise selon le
  brouillard de guerre (`notes/decompiled/firstpass/GripSocket.cs:6-46`).
- Le métier se déduit de l'équipement (`Toolbag.CompileToolStatistics`, `Occupation.Get*FromToolbag` ; Toolbag n'est pas
  décompilé, voir `notes/map/` tsv:19593-19632, à vérifier par le développeur). Équipement de métier :
  `Builder.EquipGear` (archer : Bow, Quiver, Cap ; chevalier : Sword, Helmet, Shield,
  `notes/decompiled/firstpass-full/Brix.Game.AI/Builder.cs:104-119`). Le mage de Magique s'appuie sur le même principe
  (`mods/Magique/MageBatisseur.cs:1-17, 78-85`).

### Personnalisations qui existent vraiment dans les fichiers du jeu
| Élément | Où | Remarque |
|---|---|---|
| Chapeaux de métier : Cap (archer), Helmet (chevalier), Kepi (arbalétrier), KettleHat (hallebardier), Bonnet (alchimiste), ArtificerHat | `Accessories.cs:5-141` (Bonnet 5, Cap 11, Helmet 15, Kepi 95, ArtificerHat 107, KettleHat 135), `Visuals.cs:5-41` ; correspondance métier dans `Info/Lua/Mods/halloween2017/clientside.lua` (commentaires) et `Info/Lua/LUI/Meta/Meta_Recipe.lua:22,34,38,41` | **Réservés aux métiers** : les donner à d'autres brouillerait la lecture |
| Dos / ceinture : Backpack (79), Pouch (87), Sachel (103), Quiver (21), Bag (41) | `notes/decompiled/firstpass-full/Brix.External.Factories/Accessories.cs`, `Visuals.cs` | Quiver = archer : exclu |
| Écharpe (Scarf, 43) aux couleurs de faction | `Builder.cs:69-81` (`TryEquipScarf` : multijoueur ou `GeneralRules.ScarfsInSinglePlayer`), `Builder.cs:216-255` (`SetScarfColor` : Orange (1 ; 0,78 ; 0,31), Red (0,855 ; 0 ; 0,216), Blue (0 ; 0,53 ; 1), Green (0 ; 0,8 ; 0,2)), `ScarfFactionColoring.UpdateColor` (tsv:22102-22108) | En multijoueur, c'est la couleur d'équipe : ne pas y toucher |
| **10 chapeaux d'Halloween 2016** : AlienHead, Cowboy, Clown, Pirate, Vampire, Werewolf (Wolf.obj), Frankenstein, Eye, JackO, WitchHat (OBJ + textures jpg) | `work/Castle Story/Info/Lua/Mods/halloween2016/` ; création `clientside.lua.off:5-189` (`Factory.CreateItemFrom(fy_Helmet, …)`, `Mesh.LoadOBJ`, `SetGripMatrix` avec les valeurs exactes, ex. Cowboy l.34, WitchHat l.189) ; distribués au hasard aux Corruptrons par `serverside.lua.off:60-77` | Mod livré **désactivé** (`.off`) ; modèles présents dans toute installation du jeu |
| **5 sacs de bonbons** (CandyBag.obj ; textures Bats, Cat, Eyes, Web, WitchPot) | `halloween2016/clientside.lua.off:203-253` (`CreateItemFrom(fy_EmptyProp, …)`) | Idem |
| Chapeaux d'Halloween 2017 posés **à la place** des chapeaux de métier | `halloween2017/clientside.lua` (`Mesh.SetOnAssetKey` sur Visuals Kepi, Bonnet, KettleHat, ArtificerHat, Helmet, Cap ; partie commentée) | Montre que le jeu sait poser un OBJ sur une prise de tête |
| Prénoms : listes `Info/names.json` (groupes LOTR, Tintin, DevTeam…, score et chance) et `Info/Name.csv` (Randy, Bobo, Marchal, Lulu, Bilbo…), `Info/Lua/WIP/_Name.lua` | Aucun lecteur trouvé dans le C# décompilé ni dans le Lua : **le jeu n'affiche aucun prénom** | Seul `Firefly.laborName` (SyncVar, tsv:21115, 21158-21187) est utilisé, pour les noms des contributeurs (`Gamemodes/creditisland/serverside.lua:53-65`) |
| Couleur de faction | `Brix.Game.Faction` NetworkFactionColor (tsv:24960-24961) | Couleur d'équipe, intouchable |

Outils de chargement présents dans le jeu : `Brix.Lua.LuaMesh.LoadOBJ` (tsv:31435), `Brix.Utils.ObjImporter.ImportFile`
(tsv:40412).

### Interface : retour de l'utilisateur
Le portail de Magique avait d'abord un menu IMGUI ; l'utilisateur l'a refusé (« ça se voit que c'est un menu en plus »)
et il a été remplacé par la roue du jeu (`docs/design/portail-ordre.md:6-11`, `mods/Magique/PortailRoue.cs`). La roue
est décrite dans `Info/Livre/PieMenu_Menus.txt` : MENU Bricktron (l.612-634), clic sur soi-même `Condition_IsSelf`
(l.731-735, 832-836, 854-858) qui ouvre `BuilderSelf` (l.1133-1145), `KnightSelf` (l.1312-1324), `ArcherSelf`
(l.1048-1060) ; ces menus ont des **cases vides** (`Hole`).

### Ce que le projet a déjà
- Clonage d'accessoires esthétiques et teinte de matériaux : `mods/Logistique/OutilsAmeliores.cs:223-280` (`Cloner`,
  `Teinter`) ; mais ces clones sont des objets sauvegardés (`docs/design/outils-ameliores.md:223-238` : sauvegarde « non
  prise en charge » sans le mod). **À ne pas reproduire ici.**
- Points d'extension de l'IA : `Icones`, `Superpositions` (roue), `Langue.T(fr, en)` (`mods/Commun/Langue.cs:44`).
- Numéros réseau pris : 9431 à 9439 (`CLAUDE.md`).

## Comportement visé

### 1. Plugin d'accueil
Nouveau plugin de contenu **« Bricktrons personnalisés »** (dossier proposé `mods/Garderobe`, GUID sur le modèle des
autres : `….castlestoryrework.garderobe`). Il dépend de l'IA pour `Superpositions` (bouton de roue) et `Icones` :
c'est un peu plus que « les icônes seulement » de `docs/DECISIONS.md`, voir Q1. L'IA ne le référence pas. Sans lui :
aucune trace (ni bouton, ni fichier, ni objet).

### 2. Les points
- **Cumulés sur la machine**, toutes parties confondues, dans un fichier à part :
  `BepInEx/config/castlestoryrework.garderobe.points.json` (nom fixe, indépendant du GUID) (total, compteurs par source, objets débloqués, date).
  Jamais dans la sauvegarde du jeu.
- **Sources** (barème réglable en F1, valeurs par défaut) :
  | Source | Événement compté | Points |
  |---|---|---|
  | Blocs | un bloc **terminé** par un Bricktron de sa faction (fin de pose d'un projet de construction) | 1 par bloc |
  | Ressources | unités récoltées **déposées** dans un stock de sa faction (bois, pierre, fer, cristal…) | 1 pour 5 unités |
  | Vagues | vague de Corruptrons repoussée (fin de vague en mode invasion / conquête, ou plus aucun Corruptron hostile à moins de 60 blocs du cristal 30 s après une attaque) | 25 par vague |
  | Jours | chaque aube atteinte avec au moins un Bricktron vivant | 10 par jour |
- **Garde-fous contre l'abus** :
  - plafond par jour de jeu et par source (défaut : 300 points pour les blocs, 200 pour les ressources) ;
  - un bloc démoli puis reposé au même endroit dans la même journée ne rapporte qu'une fois ;
  - rien n'est compté en pause, pendant un chargement, ni pour les actions d'une autre faction (alliés compris) ;
  - réglage « Points en bac à sable / ressources illimitées » (défaut : non, voir Q3).
- **Affichage** : total visible dans l'infobulle du bouton « Garde-robe » ; petit bandeau discret (style du bandeau de
  la Météo) « +25 points : vague repoussée » et « Nouvel objet abordable : Chapeau de pirate », 4 s, au plus un toutes
  les 10 s (les gains se cumulent dans le bandeau suivant).
- **Remise à zéro** : bouton F1 (case qui se décoche seule) ; demande une seconde activation dans les 10 s
  (« Cliquer encore pour confirmer ») ; remet points **et** déblocages à zéro, écrit une ligne au journal.

### 3. Catalogue et prix (défaut)
Tous les objets débloqués restent acquis pour toujours (sur la machine). Prix réglables par palier en F1.
| Palier | Prix | Objets |
|---|---|---|
| 1 | 100 | Prénoms (tirés de `names.json` / `Name.csv`), couleur du chapeau (8 teintes de la palette des écharpes + blanc, noir, brun, violet) |
| 2 | 250 | Sacs : Backpack, Pouch, Sachel, Bag |
| 3 | 500 | Chapeaux : Cowboy, Pirate, Sorcière, Clown |
| 4 | 1 000 | Chapeaux : Vampire, Frankenstein, Loup-garou ; 5 sacs de bonbons |
| 5 | 2 000 | Chapeaux : Citrouille (JackO), Œil, Tête d'extraterrestre |
| 6 | 3 000 | Écharpe colorée en solo (si l'écharpe est affichée) |

Un palier se débloque d'un coup (tous ses objets) : moins de clics, des étapes claires. Les chapeaux de métier, le
carquois et la cape / baguette du mage sont **exclus** du catalogue (lisibilité).

### 4. L'apparence d'un Bricktron
- Chaque Bricktron de **sa** faction peut recevoir : un chapeau, une teinte de chapeau, un sac, un prénom.
- **Ce n'est pas un outil** : objet purement visuel et local (MeshFilter + MeshRenderer, sans `Tool`, sans
  `NetworkIdentity`), rattaché à la prise de tête (ou de dos) du Bricktron, placé avec la matrice de prise d'origine
  (`halloween2016/clientside.lua.off`). Conséquences : le métier, l'IA, les ordres, les râteliers et la sauvegarde du
  jeu ne voient rien. Rattaché sous le `GripSocket`, il suit le brouillard de guerre comme l'équipement d'origine.
- **Le métier passe avant** : si l'emplacement Head porte un vrai outil (casque, casquette, képi, chapeau d'artificier,
  chapeau de mage…), le chapeau cosmétique est **masqué** et réapparaît dès que l'outil est rendu. Idem pour le sac
  si le dos porte un vrai objet (carquois, bouclier dans le dos, cape du mage) ou si le Bricktron porte une charge sur
  le dos (brouette, sac de ressources).
- **Le prénom** : affiché dans l'infobulle de survol du Bricktron et en titre de la roue quand on le sélectionne seul
  (« Bilbo, bâtisseur »). Jamais au-dessus des têtes (pas de surcharge visuelle).
- **Mort** : l'apparence disparaît avec le Bricktron ; les objets débloqués restent dans la garde-robe.
- **Corruptrons, Biftrons, Bricktrons d'une autre faction** : jamais personnalisables.
- **Choix pour toute la faction** (option) : bouton « Appliquer à tous » qui copie l'apparence du Bricktron sélectionné
  sur tous ceux qui n'en ont pas ; « Au hasard » attribue des objets débloqués au hasard aux nouveaux Bricktrons
  (réglage F1, défaut : non).

### 5. Interface : la roue du jeu
- **Entrée** : sélectionner un seul Bricktron, maintenir le clic droit **sur lui-même** : un bouton « Garde-robe » occupe
  une case vide (`Hole`) de `BuilderSelf`, `KnightSelf`, `ArcherSelf` (et du menu équivalent de l'artificier s'il en
  a un : à vérifier). Ajout par `Superpositions/remplacements.txt`, comme `PortailRoue`.
- **Sous-menu « Garde-robe »** (8 boutons fixes) :
  1. Chapeau précédent  2. Chapeau suivant  3. Teinte suivante  4. Sac suivant
  5. Prénom suivant  6. Tout retirer  7. Appliquer à tous  8. Débloquer le palier suivant
- Les boutons « suivant » parcourent **tous** les objets, verrouillés compris : un objet verrouillé est montré grisé
  dans l'infobulle avec son prix (« Chapeau de pirate : verrouillé, 500 points »), il n'est pas posé.
- **Infobulle commune** : nom de l'objet courant, total de points, prochain palier et son prix.
- « Débloquer le palier suivant » : actif seulement si le total suffit ; sinon grisé avec « Il manque 120 points ».
- Pas de touche dédiée par défaut (voir Q4) ; pas de fenêtre IMGUI hormis le bandeau et la fenêtre de la garde-robe (V2, demandée par l'utilisateur le
  20/12/2026).

### 6. Bonus de jeu (désactivés par défaut)
- Réglage « Petits bonus » (défaut : non ; jeu d'origine : non). **Toujours coupé en multijoueur**, quelle que soit sa
  valeur.
- Si activé : un Bricktron qui porte un chapeau cosmétique **affiché** marche 5 % plus vite (réglable 0-10 %). Rien
  d'autre (pas de bonus de combat). Écrit par la même méthode que la Météo (`Movement.Walking`, valeurs d'origine
  remises pendant `GetJsonGameState`) : à coordonner avec `MeteoEffets` pour que les deux se multiplient au lieu de
  s'écraser (voir Q5).

### Cas limites
- Bricktron sélectionné avec d'autres : pas de bouton (la roue `MixedBricktrons` n'est pas modifiée).
- Changement de métier en cours de partie : l'apparence reste ; seule la règle « le métier passe avant » s'applique.
- Fichier de points absent ou illisible : repart à zéro, le fichier abîmé est renommé `.bak`, une ligne au journal.
- Modèle OBJ introuvable (installation modifiée) : l'objet disparaît du catalogue, une ligne au journal, aucun plantage.
- Partie chargée sans le plugin : aucune différence avec le jeu d'origine. Plugin retiré puis remis : les
  apparences de la partie reviennent (fichier compagnon, voir plus bas).

## Réglages

Section F1 : **« Bricktrons personnalisés »** (fichier `fr.….castlestoryrework.garderobe.cfg`).

| Clé | Défaut | Jeu d'origine | Plage | Description |
|---|---|---|---|---|
| `Activer` | oui | non | oui/non | Tout le système (points, bouton, apparences) |
| `Points par bloc` | 1 | 0 | 0-10 | 0 = la source ne rapporte rien |
| `Unités de ressources par point` | 5 | 0 | 0-100 | 0 = ne rapporte rien |
| `Points par vague repoussée` | 25 | 0 | 0-500 | |
| `Points par jour survécu` | 10 | 0 | 0-500 | |
| `Plafond journalier blocs` | 300 | — | 0-5000 | 0 = sans plafond |
| `Plafond journalier ressources` | 200 | — | 0-5000 | 0 = sans plafond |
| `Points en bac à sable` | non | — | oui/non | |
| `Prix palier 1` … `Prix palier 6` | 100, 250, 500, 1000, 2000, 3000 | — | 0-100000 | 0 = gratuit |
| `Bandeau des gains` | oui | non | oui/non | |
| `Apparences au hasard` | non | non | oui/non | Nouveaux Bricktrons habillés au hasard parmi les objets débloqués |
| `Voir les apparences des autres joueurs` | oui | non | oui/non | Multijoueur, purement local |
| `Petits bonus` | non | non | oui/non | Toujours coupé en multijoueur |
| `Bonus de marche (%)` | 5 | 0 | 0-10 | Si `Petits bonus` |
| `Remettre à zéro` | non | — | case (se décoche seule) | Points et déblocages, avec confirmation |
| `Tout débloquer (test)` | non | — | case | Pour les essais ; ne touche pas au total de points |

## Textes visibles (FR / EN, par `Langue.T`)

| Usage | Français | Anglais |
|---|---|---|
| Bouton de roue | Garde-robe | Wardrobe |
| Infobulle du bouton | Habiller ce Bricktron. Points : {0}. Prochain palier : {1} points. | Dress this Bricktron. Points: {0}. Next tier: {1} points. |
| Sous-menu 1-8 | Chapeau précédent / Chapeau suivant / Teinte suivante / Sac suivant / Prénom suivant / Tout retirer / Appliquer à tous / Débloquer le palier suivant | Previous hat / Next hat / Next tint / Next bag / Next name / Remove all / Apply to all / Unlock next tier |
| Objet verrouillé | {0} : verrouillé, {1} points | {0}: locked, {1} points |
| Palier inaccessible | Il manque {0} points | {0} more points needed |
| Bandeau gain | +{0} points : {1} | +{0} points: {1} |
| Raisons | blocs posés / ressources récoltées / vague repoussée / jour survécu | blocks placed / resources gathered / wave repelled / day survived |
| Bandeau déblocage | Nouvel objet abordable : {0} | New item affordable: {0} |
| Palier débloqué | Palier {0} débloqué ! | Tier {0} unlocked! |
| Confirmation RAZ | Cliquer encore pour confirmer la remise à zéro | Click again to confirm the reset |
| Chapeaux | Cowboy, Pirate, Sorcière, Clown, Vampire, Frankenstein, Loup-garou, Citrouille, Œil, Tête d'extraterrestre | Cowboy, Pirate, Witch, Clown, Vampire, Frankenstein, Werewolf, Pumpkin, Eye, Alien head |
| Sacs | Sac à dos, Bourse, Besace, Sac, Sac de bonbons (chauve-souris, chat, yeux, toile, chaudron) | Backpack, Pouch, Satchel, Bag, Candy bag (bats, cat, eyes, web, cauldron) |
| Infobulle prénom | {0}, {1} (prénom, métier) | {0}, {1} |

Les prénoms ne se traduisent pas. Descriptions F1 en français (convention du projet).

## Multijoueur, sauvegardes, performances

### Multijoueur
- Chaque joueur dépense **ses** points sur **ses** Bricktrons. L'apparence est envoyée sous forme de **codes** (n° de
  Bricktron réseau, code chapeau, code teinte, code sac, index de prénom) : jamais de texte traduit.
- **Numéro UNet 9441 à réserver** pour les apparences (à ajouter à la liste de `CLAUDE.md`), plus **9442** pour l'annonce
  « j'ai le plugin » (9440 est pris par l'annonce d'Agriculture)
  (même schéma que la Météo 9432/9436 et la brouette 9438/9439). Envoi uniquement aux connexions annoncées ; l'hôte
  relaie aux autres invités annoncés. Un joueur sans le plugin ne reçoit rien et voit des Bricktrons normaux.
- Un invité ne peut changer que l'apparence des Bricktrons de sa faction : l'hôte refuse (et journalise) le reste.
- Points : comptés localement, uniquement pour les actions de sa faction. Les bonus sont **toujours coupés** en
  multijoueur, ce qui évite tout déséquilibre entre machines aux réglages différents.
- Le prénom n'est pas écrit dans `Firefly.laborName` (synchronisé et utilisé par le jeu) : il reste local au plugin.

### Sauvegardes
- La sauvegarde du jeu n'est **pas** modifiée : aucun objet Csr, aucun champ ajouté. Elle se charge à l'identique sans
  le plugin.
- Apparences d'une partie : **fichier compagnon** à côté de la sauvegarde (`<nom de la sauvegarde>.garderobe.json`,
  dossier des sauvegardes du jeu : chemin exact à vérifier), écrit juste après la sauvegarde du jeu. Bricktrons
  retrouvés au chargement par position arrondie au bloc + métier, puis le plus proche à moins de 2 blocs ;
  sans correspondance : Bricktron sans apparence (ligne au journal avec le nombre de non retrouvés). Alternative à
  étudier par le développeur : `SetSaveData("csr_garderobe", …)` si cette table est ignorée sans le mod (Q2).
- Points et déblocages : fichier machine (section 2), indépendant des sauvegardes.

### Performances
- Modèles OBJ et textures chargés **une fois** à la première utilisation, matériaux partagés (un par couple
  objet/teinte, comme `Teinter`).
- Pas de recherche par image : apparence créée au chargement ou au changement, visibilité « métier passe avant »
  vérifiée sur `OnEquipTool` / `OnUnequipTool` (ou au plus 2 fois par seconde par Bricktron personnalisé).
- Compteurs de points en mémoire, fichier écrit au plus toutes les 30 s et à la sauvegarde / sortie.

## Critères d'acceptation

1. Avec le plugin installé, `LogOutput.log` contient une ligne `Patch OK : …` par patch du plugin et une ligne
   `[Garde-robe] Points chargés : N (déblocages : paliers 1..k)`.
2. Sans le plugin, aucun bouton, aucun fichier `*.garderobe*`, aucune différence de jeu.
3. Poser 10 blocs en solo : le total augmente de 10 (infobulle du bouton) et le bandeau affiche « +… points : blocs
   posés » au plus une fois toutes les 10 s.
4. Démolir puis reposer le même bloc le même jour ne rapporte qu'une fois ; au-delà du plafond journalier, les blocs
   ne rapportent plus rien jusqu'à l'aube suivante.
5. Déposer 5 unités de bois dans un stock rapporte 1 point ; repousser une vague rapporte 25 ; atteindre l'aube en
   rapporte 10 (lignes `[Garde-robe] +N (source)` au journal en mode détaillé).
6. Quitter le jeu puis le relancer : le total et les paliers débloqués sont conservés, y compris dans une autre partie.
7. Sélectionner un seul bâtisseur, clic droit maintenu sur lui : le bouton « Garde-robe » apparaît dans une case vide ;
   il apparaît aussi pour un chevalier et un archer, jamais pour un Bricktron adverse ni avec une sélection multiple.
8. Dans le sous-menu, « Chapeau suivant » sur un objet verrouillé affiche son prix et ne pose rien ; « Débloquer le
   palier suivant » est grisé avec « Il manque N points » tant que le total est insuffisant, puis débloque tout le
   palier et retire son prix du total.
9. Un chapeau de cowboy posé sur un bâtisseur apparaît bien placé sur la tête (pas flottant, pas enfoncé) ; il
   disparaît quand le Bricktron devient chevalier (casque) et revient quand il redevient bâtisseur.
   La citrouille, l'œil et la tête d'extraterrestre se portent en casque : la tête du Bricktron est cachée dessous
   et réapparaît quand on change de chapeau (décidé le 20/12/2026, #43 ; Wardrobe 0.1.2).
10. Un Bricktron personnalisé travaille, se déplace et choisit ses outils exactement comme avant (aucun changement de
    métier, le râtelier ne lui retire rien, aucune ligne d'erreur).
11. Le chapeau cosmétique d'un Bricktron caché par le brouillard de guerre n'est pas visible.
12. Sauvegarder, recharger : chapeaux, teintes, sacs et prénoms reviennent sur les mêmes Bricktrons ; la ligne
    `[Garde-robe] Apparences rechargées : N (non retrouvés : M)` donne M = 0 dans un cas simple.
13. La même sauvegarde se charge sans le plugin, sans message « non pris en charge » ni objet manquant.
14. Le jeu en anglais affiche « Wardrobe » et les textes anglais ; repassé en français, « Garde-robe », sans relancer.
15. Multijoueur, deux joueurs avec le plugin : chacun voit les apparences des Bricktrons de l'autre (si
    `Voir les apparences des autres joueurs` est actif) ; un joueur sans le plugin rejoint et joue sans erreur.
16. En multijoueur, `Petits bonus` activé n'a aucun effet (ligne `[Garde-robe] Bonus coupés : multijoueur`).
17. En solo avec `Petits bonus` : un Bricktron avec chapeau affiché marche 5 % plus vite ; la sauvegarde contient les
    vitesses d'origine.
18. `Remettre à zéro` cliqué une fois affiche la demande de confirmation ; cliqué deux fois en 10 s, remet points et
    déblocages à zéro (ligne au journal) ; les apparences déjà posées sur des objets reverrouillés sont retirées.
19. Pas de baisse d'images perceptible avec 50 Bricktrons personnalisés (comparaison avec le plugin désactivé, outil
    Diag si besoin).

## Fenêtre de la garde-robe (V2)

Demande de l'utilisateur (20/12/2026) : une fenêtre qui montre toute la garde-robe, le prix des paliers et les points,
ouverte depuis l'écran titre et depuis le jeu. L'habillage d'un Bricktron reste dans la roue (§5) : la fenêtre sert à
**voir, viser et débloquer**, pas à habiller.

### Problème joueur
En V1, le joueur ne connaît le contenu d'un palier qu'en cliquant « Chapeau suivant » sur un objet verrouillé, ou en
lisant F1 (`PrixPalier1..6`, `Plugin.cs:72-76`). Il ne sait pas ce qu'il vise ni à quelle distance il est. Avant : « je
gagne des points, mais pour quoi ? ». Après : un coup d'œil donne le total, le prochain palier, ce qu'il contient et
combien il manque ; le déblocage se fait là, y compris entre deux parties.

### Comportement d'origine (rappel et sources)
- Points et paliers globaux à la machine : `mods/Garderobe/Points.cs` (`Total`, `PalierDebloque`, `Prix`,
  `ProchainPalier`, `Debloquer()` sans confirmation, messages du bandeau, fichier `castlestoryrework.garderobe.points.json`).
- Catalogue : `mods/Garderobe/Catalogue.cs` (`NombrePaliers = 6` ; `ContenuPalierFr(i)` sans version anglaise).
- Seule fenêtre IMGUI du plugin : le bandeau, `mods/Garderobe/Bandeau.cs:64-84` (style `GUI.skin.button`, police 16
  gras, texte (1, 0.85, 0.3), y = 86). `Plugin.OnGUI` n'appelle que lui (`Plugin.cs:119-123`).
- Écran titre : `Info/Lua/LUI/Menus/Title/TitleMenu.lua`, colonne de boutons `LabeledButtonPanel` 255×59, police 24,
  `||CastleYellow` ; Wiki l.141-158 (`OnAction` = `print("Missing function: OpenWiki")`), Quitter l.160-177.
- Jeu : `Info/Lua/LUI/Menus/GameMenu.lua` est le HUD, **pas** le menu Échap. Le bouton « home » (l.793-809) appelle
  `MenuCalls.ToggleMainMenu()` → `GameSignals.OnMenuToggleRequest` (`notes/decompiled/types/InputModeController.cs:236-239`) :
  le menu principal en partie (« Retour à la partie », « Sauvegarder », « Quitter », `language.csv` FR l.783-811,
  textes absents de tout Lua) est un prefab Unity piloté en C#. La roue dentée de droite ouvre la section *settings*
  de GameMenu.lua (l.3314-3517 : pause, sauvegarde rapide, capture, son l.3372-3385, rayons X…), faite de
  `ButtonHandle` Lua.
- Pont C# → Lua : postfix de `Project.RegisterClass(Script)` qui pose des globales (`mods/AI/ProjectLabels.cs` :
  `CsrSpeedLabel`, `CsrIcon` ; `mods/Garderobe/Sources.cs:172-187` : `CsrGarderobeVague`).
- Retour utilisateur sur l'IMGUI : refusé pour le portail (« ça se voit que c'est un menu en plus »,
  `docs/design/portail-ordre.md:6-11`). Ici la fenêtre est **demandée** ; on la soigne pour qu'elle reprenne les codes
  visuels du jeu (jaune château, fonds sombres, police du skin) plutôt que le gris IMGUI brut.

### Comportement visé

#### Parcours
1. **Ouverture**
   - Écran titre : bouton « Garde-robe » dans la colonne, entre « Wiki » et « Quitter », même taille et même style.
   - En partie : bouton à icône « Garde-robe » dans la section *settings* (roue dentée), après le bouton son, visible
     en solo, en multijoueur et en éditeur. **Et** bouton IMGUI posé sur le vrai menu Échap tant qu'il est ouvert
     (décision QV2-1 : les deux).
   - Si `Activer = false` : aucun bouton, aucune fenêtre (garde Lua `~= nil` + fonction C# qui ne fait rien).
2. **Pendant l'ouverture**
   - Fenêtre modale centrée ; un voile noir à 55 % couvre l'écran derrière elle.
   - Les clics et la molette sur le voile ou la fenêtre **n'atteignent pas le monde** (ni sélection, ni caméra, ni
     pose de bloc). Les touches de caméra restent bloquées tant que la fenêtre a le focus.
   - Solo : le jeu **est mis en pause** par défaut (réglage `PauseFenetre`, décision QV2-2). Multijoueur : jamais
     de pause, quel que soit le réglage (seul l'hôte pourrait la décider, et ce serait imposer une pause aux autres).
   - Les gains de points continuent ; le total affiché se met à jour en direct.
3. **Fermeture** : Échap, bouton « Fermer » en bas, croix en haut à droite, ou un nouveau clic sur le bouton qui l'a
   ouverte. Échap ferme la fenêtre **seulement** (il ne désélectionne pas, n'ouvre pas le menu du jeu) : on
   consomme l'événement dans `OnGUI`, et un préfixe sur la gestion d'Échap du mode courant
   (`InputModeController`, l.455-459) l'ignore pendant l'image de fermeture.
4. **Changement de scène** (lancement d'une partie, retour au titre, chargement) : la fenêtre se ferme toute seule.

#### Mise en page (référence 1920×1080, échelle 1)
Fenêtre 900 × 760, centrée.

```
+--------------------------------------------------------------------------+
| [icône] GARDE-ROBE                                                   [X] |
|  1 240 points  ·  Prochain palier : 3 (500)  ·  [####------] 62 %        |
+--------------------------------------------------------------------------+
| [v] Palier 1 - Prénoms et teintes                     Débloqué           |
|     (pastilles x12)   Exemples : Bob, Brixa, Grumble...                  |
+--------------------------------------------------------------------------+
| [v] Palier 2 - Sacs                                   Débloqué           |
|     [mini][mini][mini][mini]  Sac à dos, Bourse, Besace, Sac             |
+--------------------------------------------------------------------------+
| [o] Palier 3 - Chapeaux                      500  [ Débloquer ]          |
|     [mini][mini][mini][mini]  Cowboy, pirate, sorcière, clown            |
+--------------------------------------------------------------------------+
| [#] Palier 4 - Têtes de monstres            1 000  Débloquez d'abord le 3 |
|     [mini grisée x3]                                                     |
+--------------------------------------------------------------------------+
| ... paliers 5 et 6 ...                                                   |
+--------------------------------------------------------------------------+
| Les points se gagnent en construisant, récoltant,                        |
| repoussant les vagues et passant les nuits.               [ Fermer ]     |
+--------------------------------------------------------------------------+
```

- **En-tête** : titre ; total en grand (police 28, jaune château) ; prochain palier et son prix ; barre de progression
  `Total / Prix(prochain)` plafonnée à 100 %. Tout débloqué : « Toute la garde-robe est débloquée » à la place.
- **Six lignes** (cartes pleine largeur, 100 px de haut) plutôt qu'une grille : l'ordre des paliers se lit de haut en
  bas, comme une progression ; six lignes tiennent sans défilement à 1080 ; en dessous de 720 px de haut utiles, une
  barre de défilement apparaît (`GUI.BeginScrollView`).
- **Trois états** par ligne (couleur, pictogramme et texte, jamais la couleur seule) :
  | État | Pictogramme | Fond | Droite de la ligne | Miniatures |
  |---|---|---|---|---|
  | Débloqué | coche | vert sombre (0.16, 0.30, 0.16, 0.85) | « Débloqué » | en couleur |
  | Prochain, assez de points | points | brun doré (0.35, 0.27, 0.10, 0.90), liseré jaune | prix + bouton « Débloquer » | en couleur |
  | Prochain, pas assez | points | brun (0.25, 0.20, 0.12, 0.85) | prix + « Il manque N points » (bouton grisé) | en couleur |
  | Verrouillé (au-delà du prochain) | cadenas | gris ardoise (0.16, 0.16, 0.18, 0.85) | prix + « Débloquez d'abord le palier N » | désaturées à 40 % |
- Le déblocage reste **dans l'ordre** (`Points.Debloquer()` inchangé) : seul le prochain palier a un bouton actif.
  Les paliers verrouillés montrent tout de même leur contenu : c'est ce qui donne envie.
- `ToutDebloquer` coché : toutes les lignes en « Débloqué », plus une mention discrète « (mode essai : tout débloqué) »
  sous l'en-tête.
- **Prix 0** (réglage) : afficher « Gratuit » au lieu du prix ; le bouton reste nécessaire (le déblocage reste un geste).

#### Débloquer : confirmation par second clic
1er clic sur « Débloquer » : le bouton devient « Confirmer (-500) » pendant 5 s, sur fond jaune. 2e clic dans ce délai :
`Points.Debloquer()`. Sinon le bouton revient. Pas de boîte de dialogue en plus (une fenêtre dans la fenêtre serait
lourde) ; même logique que `RemettreAZero` (deux fois en 10 s). Après déblocage : la ligne passe en « Débloqué » avec un
bref éclat (fond qui s'éclaircit puis revient en 0,6 s), le bandeau existant affiche « Palier N débloqué ! », et le
palier suivant devient « prochain ». Réglage `ConfirmerDeblocage` pour retirer le second clic.

#### Contenu de chaque ligne
| Palier | Titre FR / EN | Illustration | Légende |
|---|---|---|---|
| 1 | Prénoms et teintes / Names and colours | 12 pastilles rondes (`Catalogue` teintes 1-12, sans « Couleur d'origine ») | « Exemples : » + 3 prénoms tirés de `Prenoms` (choisis une fois à l'ouverture, hors « Bob ») |
| 2 | Sacs / Bags | 4 miniatures (sac à dos, bourse, besace, sac) | noms courts |
| 3 | Chapeaux / Hats | 4 miniatures (cowboy, pirate, sorcière, perruque de clown) | noms courts |
| 4 | Têtes de monstres / Monster heads | 3 miniatures (vampire, Frankenstein, loup-garou) | noms courts |
| 5 | Grosses têtes / Big heads | 3 miniatures (citrouille, œil géant, extraterrestre) | « Portées à la place du casque » |
| 6 | Écharpe / Scarf | 1 miniature | « L'écharpe, en toutes teintes » |

- Survol d'une miniature ou d'une pastille : infobulle avec le nom complet (`Catalogue`, FR/EN).
- Objet `Absent` (modèle introuvable) : retiré de la ligne, comme du catalogue ; une ligne vide affiche « (contenu
  indisponible) » et reste débloquable (le prix garde son sens pour la progression).
- Le contenu est **lu dans `Catalogue`**, pas écrit en dur : si les sacs de bonbons prévus au palier 4 sont ajoutés,
  ils apparaissent seuls (voir QV2-4).
- Il faut un `ContenuPalierEn(i)` (ou une table FR/EN unique) : `ContenuPalierFr` n'existe qu'en français.

#### Échelle et lisibilité
- Échelle `k = clamp(Screen.height / 1080, 0.75, 2)`, appliquée par `GUI.matrix` (une seule mise en page de
  référence ; police et textures suivent). Fenêtre bornée à 92 % de l'écran ; au-delà, défilement vertical.
- Polices (à l'échelle 1) : titre 26 gras, total 28 gras, titres de palier 20 gras, textes 16, infobulles 14.
  Minimum effectif 12 px (à 0,75).
- Contraste : texte clair (0.95) ou jaune château (1, 0.85, 0.3) sur fonds sombres opaques à 85 % au moins.
- Styles construits une fois (comme `Bandeau._style`), textes recalculés seulement quand `Langue.Version` change.

### Illustrations : choix

**Retenu : (a) miniatures rendues à l'exécution, avec (b) en repli et pour l'interface.**

(a) Rendu des maillages déjà chargés, une fois, à la première ouverture :
- sources : `Catalogue.ChapeauPret(i)` (OBJ et textures lus dans `Info/Lua/Mods/halloween2016/` de l'installation) et
  `AccessoirePret` (maillages de `Factory.Peek(Accessories.X)`) ; matériaux de `MateriauChapeau(i, teinte d'origine)` ;
- caméra désactivée créée par le plugin, placée loin de la carte (par exemple y = -5000), calque dédié (un calque libre,
  culling mask limité à lui), fond transparent, une lumière directionnelle propre au rendu, angle trois quarts
  (lacet 30°, tangage 15°), cadrage sur les `bounds` du maillage ;
- `RenderTexture` 128×128 (ARGB32, profondeur 16), `cam.Render()`, copie dans une `Texture2D` gardée en cache, puis
  libération de la RenderTexture, de la caméra et des objets temporaires ; au plus 16 rendus, environ 1 Mo de textures ;
- étalé sur plusieurs images (2 rendus par image) pour ne pas figer l'ouverture ; en attendant, pictogramme (b) ;
- miniatures grisées pour les paliers verrouillés : même texture, `GUI.color` à (0.45, 0.45, 0.45, 0.8).

Pourquoi (a) : fidélité (le joueur voit exactement le chapeau qu'il aura), **rien du jeu dans le dépôt** (les images
sont faites sur la machine du joueur, à partir de ses fichiers, comme `ChapeauPret` le fait déjà), suivi automatique
du catalogue. (b) seul obligerait à redessiner chaque chapeau en silhouette, moins parlant et à refaire à chaque ajout.

(b) Pictogrammes originaux, Pillow, incorporés à la DLL (script dans `outils/`, sur le modèle de
`outils/Generer-Icones.py`) :
- repli d'une miniature qui échoue (shader absent, exception, rendu vide) : silhouette générique par catégorie
  (chapeau, tête, sac, écharpe) ;
- pictogrammes d'état et icône du bouton (ci-dessous).

Teintes : pastilles rondes de 28 px (anneau sombre de 2 px pour le blanc et le noir), couleur exacte de `Catalogue`.
Prénoms : texte, pas d'image.

### Icônes (dessin original, Pillow)
Palette : jaune château (255, 217, 77), brun cuir (115, 72, 31), brun sombre (60, 38, 18), crème (245, 232, 200),
vert coche (90, 190, 90), gris ardoise (120, 124, 132), contour (25, 20, 15). Fond transparent, contour de 2 px à
64 px, formes pleines et lisibles en petit.

| Icône | Dessin | Tailles | Usage |
|---|---|---|---|
| Garde-robe | cintre jaune château sur lequel pend une petite écharpe brune | 64 (bouton du jeu, `IconSize = 32` affiché), 32, 24 (titre de la fenêtre) | bouton en partie, titre de la fenêtre |
| Coche | coche verte épaisse dans un rond crème | 32, 24 | état Débloqué |
| Cadenas | cadenas gris ardoise, anse ronde | 32, 24 | état Verrouillé |
| Points | pièce jaune frappée d'une brique (rectangle à deux tenons) | 32, 24, 16 | en-tête, prix, état Prochain |
| Silhouettes de repli | chapeau, tête ronde, sac, écharpe, en crème sur fond transparent | 128 | repli des miniatures |

À l'écran titre, le bouton est un `LabeledButtonPanel` texte seul, comme ses voisins (pas d'icône : aucun bouton de la
colonne n'en a). En partie, l'icône est enregistrée par `Icones.Enregistrer("CsrGarderobe", sprite)` et lue en Lua par
`CsrIcon("CsrGarderobe")`, avec repli sur une icône du jeu (`IconKeys.UI_Settings`) si la globale ou le sprite manque.

### Piste technique (pour le développeur, sans code)
1. **Fenêtre** : nouvelle classe `GarderobeFenetre` (Ouvrir, Fermer, Basculer, Dessiner, Tick), dessinée depuis
   `Plugin.OnGUI` **avant** `Bandeau.Dessiner` (le bandeau « Palier N débloqué ! » passe au-dessus). Le plugin vit
   dès l'écran titre (`Awake`), donc `OnGUI` y tourne déjà : vérifier que le bandeau s'y affiche aussi.
   Blocage des clics : `GUI.ModalWindow` ou boîte plein écran + `Event.current.Use()` ; et pour le monde (le jeu lit
   `Input` directement), un préfixe qui fait taire la gestion de la souris et du clavier du mode courant tant que la
   fenêtre est ouverte (même mécanisme que le bloc d'Échap). À vérifier : quelle méthode d'`InputModeController` lit
   les clics (carte `notes/map/types.tsv`).
2. **Appel depuis Lua** : dans `Sources.RegisterClassPostfix` (`Sources.cs:172-187`), poser
   `CsrGarderobeOuvrir` (callback sans argument qui appelle `GarderobeFenetre.Basculer()`), et `CsrGarderobeLibelle`
   (renvoie « Garde-robe » ou « Wardrobe » selon `Langue`).
3. **Écran titre** : bloc `@FICHIER Info/Lua/LUI/Menus/Title/TitleMenu.lua` dans `mods/Garderobe/Superpositions/remplacements.txt`,
   ancre sur la ligne `----button "Exit"` ; insertion d'un `LabeledButtonPanel` copié du bouton Wiki, libellé
   `CsrGarderobeLibelle()` (repli `"Wardrobe"`), `OnAction = || if CsrGarderobeOuvrir ~= nil then CsrGarderobeOuvrir() end`,
   commentaire `-- [CastleStoryRework]`, Lua ASCII. **À vérifier d'abord** :
   - que TitleMenu.lua est bien le fichier chargé (`BackgroundMenu.lua:456-472` fait `dofile("TestTitleMenu.lua")`,
     fichier introuvable dans l'installation : chemin résolu autrement, ou fichier mort ?) ;
   - que le Script LUI de l'écran titre passe par `Project.RegisterClass` (sinon, poser la globale par le point
     d'enregistrement du Script LUI, par exemple `MenuCalls.RegisterClass`, `Brix.NewUI.CornerMenus`, `types.tsv:37619`).
   **Plan B** si l'un des deux échoue : bouton IMGUI dessiné par le plugin sous la colonne de l'écran titre, même
   taille (255×59 à l'échelle), fond transparent et texte jaune château police 24, pour se fondre dans la colonne.
4. **En partie** : bloc `@FICHIER Info/Lua/LUI/Menus/GameMenu.lua` dans la section *settings*, ancre sur le bloc
   « ---mute » (l.3372-3385), **non touché par l'IA ni par Magique** (leurs blocs portent sur `CsrSpeedLabel`,
   `maxCompound`, chantiers, cristal bleu, `CsrTooltip`, recettes) ; contrôler avec
   `python outils\Generer-Superpositions.py` (quatre combinaisons). Nouveau `ButtonHandle` (icône `CsrIcon`, libellé,
   `hasFgLabel`, `OnAction` gardé `~= nil`) ajouté par `_m.mg.settings:AddChild(h)` comme ses voisins.
5. **Vrai menu Échap (prefab)** : décidé (QV2-1), bouton IMGUI dessiné tant que ce menu est ouvert
   (suivre `GameSignals.OnMenuToggleRequest` ou l'état actif du prefab), placé sous ses boutons. À traiter après les
   deux boutons Lua.
6. **Pause solo** (`PauseFenetre = true`) : utiliser la même pause que le bouton du jeu (section settings), pas
   `Time.timeScale` directement, pour que l'interface du jeu reste cohérente ; ne rien faire si multijoueur.
7. **Textes** : `Commun.Langue.T(fr, en)` partout, rien dans `language.csv` sauf si le bouton Lua préfère une clé
   `##gamemenu_csr_wardrobe_window` (déjà le schéma des clés `##gamemenu_csr_wardrobe*`).

### Réglages (section `Garde-robe`)
| Clé | Défaut | Jeu d'origine | Plage | Description |
|---|---|---|---|---|
| `BoutonEcranTitre` | true | false | bool | Bouton « Garde-robe » sur l'écran titre. |
| `BoutonEnPartie` | true | false | bool | Bouton « Garde-robe » dans le menu de la roue dentée en partie. |
| `PauseFenetre` | true | sans objet | bool | Met la partie en pause pendant que la fenêtre est ouverte (solo seulement ; jamais en multijoueur). |
| `ConfirmerDeblocage` | true | sans objet | bool | Débloquer demande un second clic dans les 5 s. |
| `MiniaturesRendues` | true | sans objet | bool | Miniatures rendues à partir des modèles du jeu ; false = silhouettes simples (dépannage, cartes graphiques capricieuses). |

`Activer = false` retire tout (boutons et fenêtre). Les boutons suivent leur réglage sans redémarrer pour le bouton
en partie (garde Lua sur une globale `CsrGarderobeBoutons()`), au prochain retour au titre pour l'écran titre.

### Textes visibles (FR / EN)
| Où | FR | EN |
|---|---|---|
| Bouton écran titre, bouton en partie, titre | Garde-robe | Wardrobe |
| Infobulle du bouton en partie | Garde-robe : points et paliers à débloquer | Wardrobe: points and tiers to unlock |
| En-tête, total | {N} points | {N} points |
| En-tête, prochain | Prochain palier : {p} ({prix} points) | Next tier: {p} ({prix} points) |
| En-tête, tout débloqué | Toute la garde-robe est débloquée | The whole wardrobe is unlocked |
| Mode essai | (mode essai : tout débloqué) | (test mode: everything unlocked) |
| Titre de ligne | Palier {p} – {titre} | Tier {p} – {titre} |
| Titres | Prénoms et teintes / Sacs / Chapeaux / Têtes de monstres / Grosses têtes / Écharpe | Names and colours / Bags / Hats / Monster heads / Big heads / Scarf |
| État | Débloqué | Unlocked |
| Prix | {prix} points / Gratuit | {prix} points / Free |
| Bouton | Débloquer | Unlock |
| Confirmation | Confirmer (-{prix}) | Confirm (-{prix}) |
| Manque | Il manque {N} points | {N} more points needed |
| Verrouillé | Débloquez d'abord le palier {p} | Unlock tier {p} first |
| Palier 1 | Exemples : {a}, {b}, {c} | Examples: {a}, {b}, {c} |
| Palier 5 | Portées à la place du casque | Worn instead of the helmet |
| Palier 6 | L'écharpe, en toutes teintes | The scarf, in every colour |
| Contenu absent | (contenu indisponible) | (content unavailable) |
| Pied | Les points se gagnent en construisant, en récoltant, en repoussant les vagues et en passant les nuits. | Earn points by building, gathering, repelling waves and surviving nights. |
| Pied, écran titre | Habillez vos Bricktrons en partie : clic droit maintenu sur un Bricktron, puis « Garde-robe ». | Dress your Bricktrons in game: hold right-click on a Bricktron, then "Wardrobe". |
| Bouton | Fermer | Close |
| Bandeau (existant, `Points.cs`) | Palier {p} débloqué ! / Il manque {N} points / Tous les paliers sont débloqués. | Tier {p} unlocked! / {N} more points needed / All tiers are unlocked. |

### Multijoueur, sauvegardes, performances
- **Multijoueur** : fenêtre purement locale (points de la machine) ; aucun message réseau, rien à demander à l'hôte.
  Seule différence : jamais de pause. Le bouton Lua est dans le HUD de chacun ; un joueur sans le plugin ne voit rien.
- **Sauvegardes** : aucune donnée nouvelle. Le déblocage écrit `castlestoryrework.garderobe.points.json` comme
  aujourd'hui. Rien dans la sauvegarde de partie ni dans `csr_garderobe.json`.
- **Performances** : fenêtre fermée = une comparaison par image dans `OnGUI`. Miniatures rendues une fois par session
  (16 au plus, 2 par image), environ 1 Mo ; rien n'est rendu tant que la fenêtre n'a jamais été ouverte. Pas
  d'allocation par image fenêtre ouverte (textes mis en cache, recalculés au changement de total ou de langue).

### Critères d'acceptation (suite)
20. Écran titre : un bouton « Garde-robe » (« Wardrobe » en anglais) apparaît entre « Wiki » et « Quitter », même
    taille et même style ; un clic ouvre la fenêtre.
21. En partie (solo, multijoueur, éditeur) : la roue dentée de droite montre un bouton à icône de cintre « Garde-robe » ;
    un clic ouvre la fenêtre ; un nouveau clic la ferme.
22. La fenêtre montre le total de points égal à celui du fichier `castlestoryrework.garderobe.points.json`, le prochain
    palier, son prix et une barre de progression cohérente.
23. Les six paliers sont listés dans l'ordre, chacun dans l'un des trois états (Débloqué avec coche ; Prochain avec
    prix et bouton ; Verrouillé avec cadenas et « Débloquez d'abord le palier N »), le contenu des verrouillés visible
    en grisé.
24. Le palier 1 montre 12 pastilles aux couleurs des teintes et 3 prénoms d'exemple ; les paliers 2 à 6 montrent une
    miniature reconnaissable par objet (le chapeau de pirate ressemble à celui posé sur un Bricktron) ; le survol
    donne le nom.
25. Avec moins de points que le prix du prochain palier : bouton grisé et « Il manque N points », N exact.
26. Avec assez de points : un clic sur « Débloquer » affiche « Confirmer (-prix) » ; sans second clic en 5 s, retour à
    « Débloquer » et aucun point retiré ; avec second clic : total diminué du prix, ligne en « Débloqué », bandeau
    « Palier N débloqué ! », palier suivant devenu prochain, ligne `[Garde-robe] Palier N débloqué` au journal.
27. Un palier débloqué à l'écran titre est disponible dans la roue dès la partie suivante (« Chapeau suivant » propose
    ses objets).
28. Échap ferme la fenêtre sans ouvrir le menu du jeu ni désélectionner les Bricktrons ; la croix et « Fermer » la
    ferment aussi ; lancer ou quitter une partie la ferme.
29. Fenêtre ouverte en partie : cliquer sur le monde derrière elle ne sélectionne rien, ne pose rien, la molette ne
    zoome pas.
30. Solo, `PauseFenetre = true` (défaut) : le jeu est en pause tant que la fenêtre est ouverte et reprend à la fermeture ; en
    multijoueur, jamais de pause ; `PauseFenetre = false` : le jeu continue derrière la fenêtre et le total suit les
    gains en direct.
38. En partie, le menu ouvert par Échap montre un bouton « Garde-robe » sous ses boutons ; un clic ouvre la fenêtre
    sans que le jeu reprenne sous la fenêtre.
31. En 1280×720, 1920×1080 et 2560×1440 : la fenêtre tient à l'écran, textes lisibles, proportions identiques ; en
    dessous de 720 px de haut, une barre de défilement permet d'atteindre le palier 6.
32. Changer la langue du jeu change tous les textes de la fenêtre et des deux boutons (au plus tard à la réouverture).
33. `ToutDebloquer` coché : tous les paliers « Débloqué » et la mention « mode essai » ; décoché : retour à l'état réel.
34. `BoutonEcranTitre = false` / `BoutonEnPartie = false` retirent le bouton correspondant ; `Activer = false` retire
    les deux et la fenêtre.
35. `MiniaturesRendues = false` (ou modèle absent) : silhouettes simples à la place des miniatures, aucune erreur au
    journal.
36. Première ouverture sans saccade perceptible ; aucune baisse d'images fenêtre fermée (comparaison plugin désactivé).
37. Journal : une ligne `Patch OK` ou `Superpositions` pour chaque bouton ajouté (TitleMenu.lua, GameMenu.lua), et aucun
    conflit avec les blocs de l'IA et de Magique dans GameMenu.lua.

### Décisions et questions ouvertes (V2)
Décisions de l'utilisateur du 20/12/2026 : QV2-1 = les deux (roue dentée **et** menu Échap) ; QV2-2 = pause en solo
par défaut, réglable ; QV2-3 = second clic, réglable ; QV2-4 = ajouter les sacs de bonbons si les modèles existent,
sinon corriger §3.

- **QV2-1. Bouton dans le vrai menu Échap ?** Le menu ouvert par Échap/F10 est un prefab C#, pas du Lua ; y ajouter un
  bouton demande un bouton IMGUI posé dessus. *Recommandation* : V2 avec la roue dentée (Lua, natif, sûr) ; menu Échap
  en V2.1 si l'utilisateur ne trouve pas le bouton.
- **QV2-2. Pause en solo ?** *Recommandation* : non par défaut (la fenêtre est courte, et le jeu ne met pas en pause
  pour ses propres menus du HUD), réglage `PauseFenetre` pour qui le veut.
- **QV2-3. Confirmation du déblocage ?** *Recommandation* : oui, par second clic (dépense irréversible de plusieurs
  parties de points), réglage pour la retirer.
- **QV2-4. Sacs de bonbons du palier 4** (prévus §3, absents de `Catalogue.cs`) : les ajouter avant la fenêtre, ou
  retirer de la fiche ? *Recommandation* : les ajouter si les modèles existent dans `halloween2016` ; sinon corriger §3.
  La fenêtre affiche ce que contient `Catalogue` dans tous les cas.
- **QV2-5. Titres des paliers 4 et 5** (« Têtes de monstres », « Grosses têtes ») : à valider par l'utilisateur ou le
  character-designer. *Recommandation* : les garder, courts et descriptifs.
- **QV2-6. Habiller depuis la fenêtre ?** Hors V2 (décision de l'utilisateur : l'habillage reste dans la roue).
  *Recommandation* : ne pas l'ajouter ; le pied de fenêtre de l'écran titre rappelle où habiller.

## Questions ouvertes

1. **Dépendance à l'IA** : `docs/DECISIONS.md` recommandait de ne dépendre de l'IA que pour les icônes ; le bouton de
   roue passe aussi par ses `Superpositions`. On garde cette dépendance (recommandé) ou on ajoute le bouton autrement ?
2. **Apparences d'une partie** : fichier compagnon à côté de la sauvegarde (recommandé) ou table `SetSaveData` du jeu
   si elle s'avère inoffensive sans le mod ? Et faut-il plutôt des apparences **par faction** (plus simple, rien à
   retrouver au chargement) avec une exception par Bricktron ?
3. **Bac à sable / ressources illimitées** : faut-il y gagner des points (défaut proposé : non) ?
4. **Touche dédiée** : un petit journal des points (F6 est libre) serait-il utile, ou l'infobulle suffit-elle ?
5. **Bonus** : un seul bonus de marche suffit-il ? Avec la Météo, les deux effets doivent-ils se cumuler ?
6. **Chapeaux de métier** : confirmer qu'ils restent exclus (lisibilité), même teintés.
7. **Prénoms** : liste du jeu seule (`names.json` contient des noms d'équipe et de références), ou prénoms tapés au
   clavier (demande une petite saisie, donc une fenêtre en plus) ?
8. **character-designer** : valider les teintes et les associations chapeau / sac par métier, et l'ordre des paliers.

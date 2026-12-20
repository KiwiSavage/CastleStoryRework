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
- Pas de touche dédiée par défaut (voir Q4) ; pas de fenêtre IMGUI hormis le bandeau.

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

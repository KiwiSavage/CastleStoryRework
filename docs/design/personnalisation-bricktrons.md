# Personnalisation des Bricktrons gagnée en jouant (« Garde-robe »)

Fiche de game design. Demande de l'utilisateur du 13/12/2026 : « un système de personnalisation des bricktrons au fur
et à mesure qu'on gagne des points en jouant » (`docs/ROADMAP.md:128-139`). Point de départ : recommandations de
`docs/DECISIONS.md:229-244`.

> **Prénoms retirés le 20/12/2026** (demande de l'utilisateur : « enlève la possibilité de prénom, de toute façon ça ne
> fonctionne pas »). Plus de bouton « Prénom » dans la roue, plus de prénoms d'exemple ni de légende {prénom} dans la
> fenêtre ; le palier 1 ne contient plus que les teintes de chapeau, **prix inchangé** (100 points). Les mentions des
> prénoms plus bas sont gardées pour l'historique et ne décrivent plus le mod ; dans les textes de la fenêtre et de
> l'aperçu, {prénom} se lit « le Bricktron » / {métier}. Fichier compagnon : le 8e champ (ancien index de prénom) est
> toujours écrit à -1 et ignoré à la lecture.

> **Paliers refondus (proposition du 20/12/2026)** : un chapeau et sa teinte par palier, points d'Invasion et points
> de Conquête séparés, prix relevés. Voir « Refonte des paliers (points par mode) » plus bas ; elle remplace le
> tableau du §3, la règle « les boutons suivant parcourent tous les objets » du §5 et le contenu des six lignes de la
> fenêtre V2.

> **Boutons d'entrée (20/12/2026, demande : « laisser le bouton toujours au même endroit dans la barre de gauche, même
> en jeu »)**. Écran titre **et** menu Échap : un seul bouton « Garde-robe », copie d'un bouton du menu
> (`mods/Garderobe/BoutonTitre.cs`), dans la colonne de gauche, **juste avant « Quitter »** (« ##mainmenu_exit » au
> titre, « Quit » en partie), remis à cette place si le menu réordonne ses boutons. En partie, son clic referme le
> menu Échap puis ouvre la fenêtre ; il suit `BoutonEnPartie`. Le bouton IMGUI en bas du menu Échap est retiré ; le
> seul bouton IMGUI restant est le repli (copie impossible, ou « Quitter » introuvable 15 s), à droite de la colonne.
> **Complément (20/12/2026, demande : « le bouton dans tous les sous-menus »)** : une copie par colonne « Left: … »
> (Jouer, Options, Réglages, Touches, Solo, Multijoueur…, et Options du menu Échap), juste avant « Retour » dans un
> sous-menu, avant « Quitter » dans une colonne principale, en dernier (avec un avertissement) sans bouton de retour
> reconnu ; une seule copie visible à la fois ; pas de repli IMGUI pendant les transitions.
> Le bouton de la roue dentée du HUD (Lua) reste. Les §§ « Ouverture » et « Vrai menu Échap » plus bas sont dépassés.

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
| 1 | 100 | ~~Prénoms (tirés de `names.json` / `Name.csv`)~~ (retirés le 20/12/2026), couleur du chapeau (8 teintes de la palette des écharpes + blanc, noir, brun, violet) |
| 2 | 250 | Sacs : Backpack, Pouch, Sachel, Bag (Backpack : `Accessories.Backpack` sans maillage en 1.8.8, essai de `Visuals.Backpack` puis `Accessories.HeldBackpack`, sinon retiré du palier sans erreur) |
| 3 | 500 | Chapeaux : Cowboy, Pirate, Sorcière, Clown |
| 4 | 1 000 | Chapeaux : Vampire, Frankenstein, Loup-garou ; 5 sacs de bonbons |
| 5 | 2 000 | Chapeaux : Citrouille (JackO), Œil, Tête d'extraterrestre |
| 6 | 3 000 | Écharpe colorée en solo (si l'écharpe est affichée) |

Un palier se débloque d'un coup (tous ses objets) : moins de clics, des étapes claires. Les chapeaux de métier, le
carquois et la cape / baguette du mage sont **exclus** du catalogue (lisibilité).

### 4. L'apparence d'un Bricktron
- Chaque Bricktron de **sa** faction peut recevoir : un chapeau, une teinte de chapeau, un sac (le prénom, retiré le 20/12/2026).
- **Ce n'est pas un outil** : objet purement visuel et local (MeshFilter + MeshRenderer, sans `Tool`, sans
  `NetworkIdentity`), rattaché à la prise de tête (ou de dos) du Bricktron, placé avec la matrice de prise d'origine
  (`halloween2016/clientside.lua.off`). Conséquences : le métier, l'IA, les ordres, les râteliers et la sauvegarde du
  jeu ne voient rien. Rattaché sous le `GripSocket`, il suit le brouillard de guerre comme l'équipement d'origine.
- **Le métier passe avant** : si l'emplacement Head porte un vrai outil (casque, casquette, képi, chapeau d'artificier,
  chapeau de mage…), le chapeau cosmétique est **masqué** et réapparaît dès que l'outil est rendu. Idem pour le sac
  si le dos porte un vrai objet (carquois, bouclier dans le dos, cape du mage) ou si le Bricktron porte une charge sur
  le dos (brouette, sac de ressources).
- **Le prénom** (retiré le 20/12/2026) : affiché dans l'infobulle de survol du Bricktron et en titre de la roue quand on le sélectionne seul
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
3. **Fermeture** : Échap, bouton « Fermer » en bas ou croix en haut à droite (le canevas qui arrête les
   clics vers le jeu arrête aussi ceux vers la roue dentée). Échap ferme la fenêtre **seulement** (il ne désélectionne pas, n'ouvre pas le menu du jeu) : on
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
| Boutons de la roue | chapeau et flèche jaune gauche / droite, pinceau et trois gouttes, sac noué, étiquette, trois chapeaux, chapeau barré de rouge, cadenas jaune ouvert | 64 | sous-menu « Garde-robe » de la roue du Bricktron (le sous-menu lui-même : icône Garde-robe) |

À l'écran titre, le bouton est un `LabeledButtonPanel` texte seul, comme ses voisins (pas d'icône : aucun bouton de la
colonne n'en a). En partie, l'icône est enregistrée par `Icones.Enregistrer("CsrGarderobe", sprite)` et lue en Lua par
`CsrIcon("CsrGarderobe")`, avec repli sur une icône du jeu (`IconKeys.UI_Settings`) si la globale ou le sprite manque.

Dans la roue du Bricktron, les icônes des boutons `CsrGarderobe*` sont posées par le postfix de
`PieContenu.GetButtonData` (clés `sprite` / `icone`, copie grisée dans `iconeGris`). Les `Icon :` de
`PieMenu_Buttons.txt` ne sont que le repli, sans doublon : `_Fabric`, `Radius_Decrease`, `Radius_Increase`,
`UI_PlantBrush`, `_Take_Here`, `_Bricktron`, `_Recall_Workers`, `UI_Trash`, `Unlock`.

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
| `BoutonEcranTitre` | true | sans objet | bool | Bouton « Garde-robe » sur l'écran titre. |
| `BoutonEnPartie` | true | sans objet | bool | Bouton « Garde-robe » dans le menu de la roue dentée en partie. |
| `PauseFenetre` | true | sans objet | bool | Met la partie en pause pendant que la fenêtre est ouverte (solo seulement ; jamais en multijoueur). |
| `ConfirmerDeblocage` | true | sans objet | bool | Débloquer demande un second clic dans les 5 s. |
| `MiniaturesRendues` | true | sans objet | bool | Miniatures rendues à partir des modèles du jeu ; false = silhouettes simples (dépannage, cartes graphiques capricieuses). |

`Activer = false` retire tout (boutons et fenêtre). Les boutons suivent leur réglage sans redémarrer pour le bouton
en partie (garde Lua sur une globale `CsrGarderobeBoutons()`), au prochain retour au titre pour l'écran titre.
Pas d'infobulle sur le bouton de la roue dentée : `TooltipPath` d'un ButtonHandle désigne une entrée des tables
d'infobulles du jeu (`Menu_Tooltip.lua`), qu'il faudrait étendre ; le libellé « Garde-robe » suffit.

### Textes visibles (FR / EN)
| Où | FR | EN |
|---|---|---|
| Bouton écran titre, bouton en partie, titre | Garde-robe | Wardrobe |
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
    un clic ouvre la fenêtre (la croix, « Fermer » et Échap la ferment).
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
  **Révisée le 20/12/2026 (Q3D-2)** : en 0.1.3, le bouton « Appliquer » de l'aperçu 3D habille le Bricktron visé
  depuis la fenêtre ; la roue reste l'autre moyen d'habiller.

## Aperçu 3D d'un Bricktron (0.1.3)

Demande de l'utilisateur (20/12/2026, placée en Wardrobe 0.1.3) : « Dans le menu principal, est-ce possible d'afficher
les personnalisations directement en 3D et de pouvoir les parcourir sur un Bricktron en 3D également ? »

### Problème joueur
La fenêtre V2 montre chaque objet seul, en miniature de 52 px, sans Bricktron dessous. Le joueur ne voit ni la taille
du chapeau sur la tête, ni l'effet d'une teinte, ni l'accord chapeau + sac. Il doit lancer une partie, sélectionner un
Bricktron et faire défiler la roue objet par objet. Avant : « à quoi ressemblera mon pirate en vrai ? ». Après : il
clique un chapeau, une teinte, un sac, et le voit aussitôt porté par un Bricktron qu'il fait tourner, y compris pour
les objets qu'il n'a pas encore. Ce qu'il vise lui donne envie de jouer pour l'obtenir.

### Point de départ (sources)
- Fenêtre V2 : `mods/Garderobe/GarderobeFenetre.cs:33-34` (900 × 760, cartes de 100 px, colonne de droite 300,
  vignettes 52 px), `:517-541` (voile, bornes à 92 % de l'écran, défilement), échelle `k` de la section V2
  (« Échelle et lisibilité »).
- Rendu hors écran déjà maîtrisé : `mods/Garderobe/Miniatures.cs:1-15` (racine à y = -5000, calque libre, caméra
  désactivée, lumières de la scène éteintes pendant `Render()`, RenderTexture ARGB32), `:113-135`.
- **Limite connue à l'écran titre** : les fabriques du jeu sont vides, donc les sacs du jeu restent en silhouette
  jusqu'à la première partie (`Miniatures.cs:13-14`, `Catalogue.AccessoireLisible`). Les chapeaux d'Halloween, lus
  dans les fichiers OBJ, sont prêts dès le titre.
- **Étude technique (20/12/2026, verdict)** : le Bricktron (gabarit `Test.Bricktron`), ses maillages, ses shaders
  (Shader Forge) et ses clips ne sont chargés qu'avec une partie, par les scènes de fabriques (`CharactersFactory`).
  Le fond de l'écran titre ne contient aucun Bricktron 3D. **L'aperçu est donc impossible au premier écran titre de
  la session** ; il l'est en partie, puis à l'écran titre pour le reste de la session, à partir d'une copie gardée
  par le plugin. Charger la scène des fabriques à l'écran titre est possible mais risqué : écarté (voir Q3D-6).
- Couleur d'équipe : elle n'existe que sur l'écharpe (`Builder.cs:216-255`), pas sur le corps.
- Pose : les clips de repos (`Idle`) existent par métier et s'échantillonnent sans `Animator`.
- Placement d'un objet sur un Bricktron : `mods/Garderobe/Apparence.cs:3` (matrice de la prise × prise⁻¹),
  `:335-386` (`Construire`), `:464-472` (« le métier passe avant » : chapeau masqué si `Slot.Head` porte un outil),
  `:488-519` (`CacherTete` pour les grosses têtes, #43). L'aperçu réutilise ces règles, sans les dupliquer.
- Équipement de métier du jeu : archer = arc, carquois, casquette ; chevalier = épée, casque, bouclier ; bâtisseur =
  rien (`notes/decompiled/firstpass-full/Brix.Game.AI/Builder.cs:104-119`).
- Habillage en partie : par la roue (§5), `Apparence.Remettre(l, chapeau, teinte, sac, prénom)` (`Apparence.cs:570`),
  purement local aujourd'hui : le réseau 9441/9442 n'est que « prévu, pas encore écrit » (`mods/Garderobe/Plugin.cs:18`),
  donc en multijoueur chacun ne voit que ses propres apparences.

### Comportement visé

#### Le modèle d'aperçu
- Un **mannequin** : copie purement visuelle, faite **en partie** à partir du gabarit inactif `Test.Bricktron`. On ne
  garde que les os, les `SkinnedMeshRenderer`, les points d'attache de la tête et du dos (recopiés dans des
  `Transform` vides) et quelques clips de repos. Aucun `Animator`, `Labor`, IA, `NetworkIdentity`, collision ni
  `Toolbag` ; **jamais `Factory.Instantiate`**. Il n'est enregistré ni dans une fabrique, ni dans une faction, ni dans
  la sauvegarde, et n'est jamais envoyé sur le réseau. Le jeu ne peut pas le voir.
- Le plugin garde **ses propres copies** du maillage, des matériaux (et de leurs shaders) et des clips, hors scène :
  le mannequin survit au retour à l'écran titre et reste disponible **jusqu'à la fermeture du jeu**. Il est fabriqué
  une fois par session, au premier chargement d'une partie (ou à la première ouverture de la fenêtre en partie :
  au choix du développeur, le moins coûteux pour le chargement).
- Les accessoires de métier (casque, casquette, épée, bouclier, arc, carquois) et les sacs du jeu sont copiés de la
  même façon au même moment, pour être disponibles ensuite à l'écran titre.
- Posé loin de la carte, comme les miniatures (y = -5000, décalé en x pour ne pas croiser une miniature en cours),
  sur le même calque libre, rendu par une caméra désactivée du plugin, avec sa propre lumière (trois quarts avant,
  légère lumière de contour pour détacher le chapeau du fond).
- Pose : le clip `Idle` du métier affiché, échantillonné par `SampleAnimation` (le Bricktron respire, bouge un peu),
  en boucle. À défaut de clip lisible : pose de liaison du squelette (repli accepté, une ligne au journal).
- Fond : dégradé sombre du thème de la fenêtre (brun sombre vers noir), avec un disque de sol discret sous les pieds
  pour ancrer le personnage. Rien du décor du jeu.
- Couleurs du corps : celles du modèle (le corps n'a pas de couleur d'équipe). L'écharpe (palier 6), seule pièce à
  couleur d'équipe dans le jeu, est **imitée** : copie de son maillage, teinte posée par le plugin (teinte essayée, ou
  couleur de la faction du joueur en partie, orange par défaut à l'écran titre, palette de `Builder.cs:216-255`).

#### Disponibilité selon le moment de la session
| Moment | Aperçu |
|---|---|
| Premier écran titre de la session (aucune partie lancée) | **Pas d'aperçu** : mise en page V2 inchangée (miniatures, silhouettes des sacs), et en pied « Lancez une partie une fois pour voir l'aperçu 3D. » |
| En partie (solo, multijoueur, éditeur) | Aperçu 3D complet. |
| Écran titre après une première partie | Aperçu 3D complet, à partir des copies gardées (sacs, équipement de métier et écharpe compris). |
| Copie ratée (erreur pendant la fabrication du mannequin) | Mise en page V2 pour le reste de la session (voir « Repli »). |

#### Parcours : essayer
- **Clic sur une miniature** (chapeau, sac, écharpe) ou **une pastille** (teinte) d'une carte : l'aperçu la porte
  aussitôt (dans l'image suivante). La miniature ou la pastille essayée reçoit un liseré jaune château de 2 px.
- Un seul objet par emplacement : un nouveau chapeau remplace l'ancien, un nouveau sac remplace l'ancien.
  **Second clic** sur l'objet déjà essayé : il est retiré.
- **Teinte** : s'applique au chapeau essayé. Sans chapeau, la teinte est retenue et s'applique au prochain chapeau ;
  la légende dit « Teinte : rouge (choisissez un chapeau) ». « Couleur d'origine » n'a pas de pastille : un second clic
  sur la teinte essayée revient à la couleur d'origine.
- **Prénoms** (palier 1) : un clic sur un prénom d'exemple l'affiche en légende sous l'aperçu (« Bilbo, bâtisseur »),
  comme l'infobulle en partie. Jamais au-dessus de la tête du mannequin (§4).
- Grosses têtes (palier 5) : la tête du mannequin est cachée dessous, comme en partie (#43).
- **Objets verrouillés : essayables.** C'est un **essai**, qui ne débloque rien et ne coûte rien :
  - bandeau en haut de l'aperçu, fond gris ardoise, cadenas : « Essai – verrouillé (palier 3, 500 points) » ;
  - légende de l'objet en gris ;
  - le bouton « Appliquer » (plus bas) est grisé avec « Débloquez d'abord le palier 3 ».
  Plusieurs objets essayés de paliers différents : le bandeau cite le palier le plus haut.
  Avec `ToutDebloquer` coché, pas de bandeau d'essai.
- Bouton **« Tout retirer »** sous l'aperçu : retire chapeau, teinte, sac, écharpe et prénom essayés.
- L'essai repart de zéro à chaque ouverture de la fenêtre (rien n'est retenu ni écrit), sauf ouverture sur un
  Bricktron visé (voir « Lien avec la partie »).
- Survol d'une miniature : l'infobulle V2 (nom complet) gagne une seconde ligne « Clic : essayer sur l'aperçu »
  (seulement si l'aperçu est affiché).

#### Métier affiché
- Sélecteur sous l'aperçu : « ◀ Bâtisseur ▶ », avec Bâtisseur, Chevalier, Archer (les métiers équipés par
  `Builder.EquipGear`). Le mage de Magique n'est pas proposé : la garde-robe ne dépend pas de Magique.
- Le mannequin porte l'équipement visuel du métier (copie des maillages des accessoires du jeu, pas de vrais outils) :
  casque, épée, bouclier ; ou casquette, arc, carquois.
- **Le casque de métier passe avant le chapeau**, comme en partie : avec un chapeau essayé sur un chevalier ou un
  archer, le chapeau est masqué et la légende dit « Le casque du chevalier passe avant le chapeau » (« La casquette de
  l'archer… » pour l'archer). Le carquois masque de même le sac (« Le carquois passe avant le sac »). On ne triche
  pas : l'aperçu montre ce que le joueur verra vraiment.
- Défaut : Bâtisseur (le seul métier qui montre le chapeau).

#### Commandes de la vue
- **Rotation** : glisser avec le clic gauche dans l'aperçu. Horizontal = lacet, sans limite (0,4° par pixel à
  l'échelle 1). Vertical = tangage, borné de -10° (légère contre-plongée) à +35° (vue de dessus, pour voir le haut du
  chapeau). Le curseur ne sort pas de la fenêtre pendant le glisser ; relâcher hors de l'aperçu termine le glisser.
- **Zoom** : molette au-dessus de l'aperçu seulement (ailleurs dans la fenêtre, la molette fait défiler les cartes s'il
  y a défilement). Bornes : de « en pied » (le Bricktron entier avec une marge de 10 %) à « gros plan sur la tête »
  (la tête et le chapeau remplissent les deux tiers de la hauteur). Le point visé glisse du centre du corps vers la tête
  en même temps que le zoom : en gros plan, on voit le chapeau, pas le ventre. 8 crans de molette d'un bout à l'autre,
  transition adoucie (0,15 s).
- **Remise à zéro** : bouton « Recentrer » (ou double-clic dans l'aperçu) : trois quarts avant (lacet 30°, tangage
  10°), en pied.
- **Rotation lente au repos** : 12° par seconde, reprise 3 s après la dernière interaction (glisser ou molette) ;
  arrêtée dès qu'on clique dans l'aperçu. Réglage `RotationApercu` (défaut : oui). La remise à zéro remet aussi
  le compte à rebours.
- Aucune touche du clavier : la fenêtre garde ses règles V2 (Échap ferme, les touches de caméra du jeu restent
  bloquées).

#### Lien avec la partie
- **L'aperçu ne change aucun Bricktron de la partie.** Essayer, tourner, changer de métier : rien n'est envoyé à
  `Apparence`, rien sur le réseau, rien dans les fichiers.
- **Ouverture avec un Bricktron visé** : en partie, si exactement **un** Bricktron **de sa faction** est sélectionné
  à l'ouverture, l'aperçu démarre sur sa tenue et son métier (« Aperçu de Bilbo, bâtisseur »). Sinon, mannequin nu en
  bâtisseur. La sélection ne peut pas changer pendant que la fenêtre est ouverte (clics bloqués, V2).
- **Action « Appliquer à Bilbo »** (décidée, Q3D-2 ; révise QV2-6) : visible seulement en partie avec un Bricktron
  visé. Elle pose la tenue essayée par le même chemin que la roue (`Apparence.Remettre`) : même résultat que si le
  joueur l'avait composée bouton par bouton, **y compris en multijoueur**, où elle se comporte comme la roue
  aujourd'hui (apparence locale, l'autre joueur ne la voit pas tant que le réseau 9441/9442 n'est pas écrit).
  - Grisée avec « Débloquez d'abord le palier N » si un objet essayé est verrouillé (aucune pose partielle).
  - Le métier choisi dans le sélecteur ne change pas le métier du Bricktron (c'est un aperçu) ; seule la tenue est posée.
  - Confirmation : la légende affiche « Tenue appliquée à Bilbo » 3 s ; le bandeau n'est pas utilisé.
  - Bricktron mort ou passé à une autre faction pendant que la fenêtre est ouverte (multijoueur, pas de pause) : le
    bouton disparaît, la légende dit « Bilbo n'est plus disponible ».
  - Hors partie (écran titre) : jamais de bouton.

#### Mise en page révisée (référence 1920×1080, échelle 1)
Fenêtre **1240 × 760** : les cartes V2 gardent leur largeur à gauche, l'aperçu occupe une colonne de 330 à droite.

```
+-----------------------------------------------------------------------------------------------+
| [icône] GARDE-ROBE                                                                        [X] |
|  1 240 points  ·  Prochain palier : 3 (500)  ·  [####------] 62 %                             |
+----------------------------------------------------------------+------------------------------+
| [v] Palier 1 - Prénoms et teintes            Débloqué          | Essai - verrouillé (pal. 3)  |
|     (pastilles x12)  Exemples : Bob, Brixa, Grumble...         | +--------------------------+ |
+----------------------------------------------------------------+ |                          | |
| [v] Palier 2 - Sacs                          Débloqué          | |        mannequin         | |
|     [mini][mini][mini][mini]                                   | |         300x400          | |
+----------------------------------------------------------------+ |                          | |
| [o] Palier 3 - Chapeaux             500  [ Débloquer ]         | +--------------------------+ |
|     [MINI][mini][mini][mini]   (MINI = essayée, liseré jaune)  | Bilbo, bâtisseur             |
+----------------------------------------------------------------+ Pirate, teinte rouge        |
| ... paliers 4 à 6 ...                                          |  [<]  Bâtisseur  [>]         |
|                                                                | [Recentrer] [Tout retirer]   |
|                                                                | [x] Rotation lente           |
|                                                                | [ Appliquer à Bilbo ]        |
+----------------------------------------------------------------+------------------------------+
| Les points se gagnent en construisant, ...                                     [ Fermer ]     |
+-----------------------------------------------------------------------------------------------+
```

- Colonne d'aperçu : bandeau d'essai (28 px, seulement s'il y a un essai verrouillé), vue 300 × 400 avec liseré
  brun sombre, légende sur deux lignes (prénom et métier ; objets portés ou message de règle), sélecteur de métier,
  boutons « Recentrer » et « Tout retirer », case « Rotation lente » (raccourci du réglage `RotationApercu`), bouton
  « Appliquer » le cas échéant. Polices de la V2 (textes 16, infobulles 14).
- **Résolutions** (échelle V2 `k = clamp(hauteur / 1080, 0,75, 2)`, fenêtre bornée à 92 % de l'écran) :
  | Écran | k | Fenêtre | Vue 3D (pixels réels) |
  |---|---|---|---|
  | 1280×720 | 0,75 | 930 × 570 | 225 × 300 |
  | 1366×768, 1600×900 | 0,75 / 0,83 | 930 × 570 / 1033 × 633 | 225 × 300 / 250 × 333 |
  | 1920×1080 | 1 | 1240 × 760 | 300 × 400 |
  | 2560×1440 | 1,33 | 1653 × 1013 | 400 × 533 |
  | 3840×2160 (4K) | 2 | 2480 × 1520 | 600 × 800 |
  En dessous de 720 px utiles en hauteur, seule la colonne des cartes défile ; l'aperçu reste fixe.
- **Écran trop étroit** (largeur à l'échelle > 92 % de l'écran, par exemple 1024×768 avec `k` plus grand qu'attendu,
  ou fenêtre du jeu redimensionnée) : colonne compacte de 240 (vue 220 × 300, boutons sur deux lignes) ; si cela ne
  suffit pas, l'aperçu est retiré et la mise en page V2 (900 de large) revient, avec en pied « Fenêtre trop étroite
  pour l'aperçu 3D ».
- **Sans aperçu** (réglage coupé, premier écran titre de la session, erreur) : mise en page V2 exacte, 900 × 760,
  miniatures et infobulles V2 ; les miniatures ne réagissent pas au clic.

#### Repli
- **Premier écran titre de la session** (cas attendu, pas une erreur) : mise en page V2, pied « Lancez une partie une
  fois pour voir l'aperçu 3D. », une seule ligne au journal par session, niveau Info :
  `[Garde-robe] Aperçu 3D pas encore disponible : modèle du Bricktron chargé à la première partie`.
- **Fabrication du mannequin ratée** (gabarit `Test.Bricktron` introuvable, maillage ou shader absent, exception) :
  mise en page V2, une ligne `[Garde-robe] Aperçu 3D coupé : <message>` (Avertissement). L'aperçu reste coupé jusqu'à
  la fin de la session (pas de nouvel essai à chaque image, à chaque ouverture ni à chaque partie) ; la fenêtre V2
  fonctionne normalement. En cas de succès : `[Garde-robe] Mannequin d'aperçu prêt (os : N, clips : M)`.
- **Clip de repos illisible** : pose de liaison du squelette, ligne `[Garde-robe] Aperçu 3D : pas de clip de repos
  pour <métier>, pose fixe`, une fois par métier.
- Un objet qui ne se pose pas sur le mannequin (prise de tête absente, maillage vide) : l'essai est ignoré, la légende
  dit « Aperçu indisponible pour cet objet », une ligne au journal par objet.

### Réglages (section `Garde-robe`)
| Clé | Défaut | Jeu d'origine | Plage | Description |
|---|---|---|---|---|
| `ApercuBricktron` | true | sans objet | bool | Aperçu 3D d'un Bricktron dans la fenêtre de la garde-robe ; false = fenêtre V2 avec miniatures seules. |
| `QualiteApercu` | Normale | sans objet | Basse / Normale / Haute | Basse : demi-résolution, sans anticrénelage, 15 images/s ; Normale : pleine résolution, anticrénelage ×2, 30 images/s ; Haute : pleine résolution, anticrénelage ×4, 30 images/s. |
| `RotationApercu` | true | sans objet | bool | Le Bricktron tourne lentement sur lui-même quand on ne le touche pas. |
| `BoutonAppliquer` | true | sans objet | bool | Bouton « Appliquer au Bricktron » dans l'aperçu, en partie, si un seul Bricktron est sélectionné (décision Q3D-2). |

Pris en compte sans redémarrer (à la prochaine ouverture pour `ApercuBricktron` et `QualiteApercu`). `Activer = false`
retire tout, aperçu compris. `MiniaturesRendues` reste indépendant (miniatures des cartes).

### Textes visibles (FR / EN)
| Où | FR | EN |
|---|---|---|
| Bandeau d'essai | Essai – verrouillé (palier {p}, {prix} points) | Preview – locked (tier {p}, {prix} points) |
| Infobulle, 2e ligne | Clic : essayer sur l'aperçu | Click: try it on the preview |
| Légende, titre | {prénom}, {métier} / Aperçu de {prénom}, {métier} | {prénom}, {métier} / Preview of {prénom}, {métier} |
| Légende, objets | {chapeau}, teinte {teinte} · {sac} | {chapeau}, {teinte} tint · {sac} |
| Légende, teinte seule | Teinte : {teinte} (choisissez un chapeau) | Tint: {teinte} (pick a hat) |
| Règle de métier | Le casque du chevalier passe avant le chapeau / La casquette de l'archer passe avant le chapeau / Le carquois passe avant le sac | The knight's helmet replaces the hat / The archer's cap replaces the hat / The quiver replaces the bag |
| Métiers | Bâtisseur / Chevalier / Archer | Builder / Knight / Archer |
| Boutons | Recentrer / Tout retirer / Rotation lente | Reset view / Remove all / Slow spin |
| Appliquer | Appliquer à {prénom} (sans prénom : Appliquer au Bricktron) | Apply to {prénom} (no name: Apply to Bricktron) |
| Appliquer grisé | Débloquez d'abord le palier {p} | Unlock tier {p} first |
| Appliqué | Tenue appliquée à {prénom} | Outfit applied to {prénom} |
| Bricktron perdu | {prénom} n'est plus disponible | {prénom} is no longer available |
| Objet non posé | Aperçu indisponible pour cet objet | Preview unavailable for this item |
| Pied, premier écran titre | Lancez une partie une fois pour voir l'aperçu 3D. | Start a game once to see the 3D preview. |
| Pied, trop étroit | Fenêtre trop étroite pour l'aperçu 3D | Window too narrow for the 3D preview |

Noms d'objets et de teintes : ceux de `Catalogue` (FR/EN), déjà utilisés par la roue et la V2.

### Multijoueur, sauvegardes, performances
- **Multijoueur** : l'aperçu est local. Aucun nouveau message réseau. « Appliquer » suit exactement la roue : **à ce
  jour**, les apparences ne circulent pas (réseau 9441/9442 seulement prévu, `mods/Garderobe/Plugin.cs:18`), chacun
  voit ses propres apparences. Quand ce réseau sera écrit, « Appliquer » en profitera sans changement, puisqu'il
  passe par `Apparence.Remettre`. Jamais de pause en multijoueur (V2) : le Bricktron visé peut mourir pendant
  l'essai (cas traité plus haut).
- **Sauvegardes** : rien. Le mannequin n'est ni un objet du jeu ni un objet Csr ; l'essai n'est écrit nulle part.
  Seul « Appliquer » modifie l'apparence d'un Bricktron, enregistrée comme aujourd'hui (fichier compagnon).
- **Performances** :
  - **Gardé pour la session** : les copies de référence (maillages, matériaux, clips, accessoires), fabriquées une
    fois, désactivées, hors scène (non détruites au changement de scène), sans aucun rendu. Ordre de grandeur : un
    Bricktron et une dizaine d'accessoires, quelques Mo au plus (à mesurer). Coût de fabrication : une fois, pendant
    le premier chargement de partie ou la première ouverture en partie, sans saccade perceptible.
  - **Créé à l'ouverture, détruit à la fermeture** (et au changement de scène) : l'instance affichée du mannequin,
    la caméra, la lumière et la RenderTexture (`Release` + destruction).
  - RenderTexture à la taille réelle de la vue (tableau des résolutions), × 0,5 en qualité Basse, profondeur 16,
    ARGB32 : environ 0,5 Mo en 1080p Normale, au plus environ 8 Mo en 4K Haute. Recréée seulement si la taille change
    (changement de résolution, fenêtre du jeu redimensionnée).
  - Rendu **seulement quand quelque chose bouge** : glisser, zoom, rotation lente, animation de repos, essai ; au plus
    30 images/s (15 en Basse). Pose figée sans rotation : aucun rendu après la première image.
  - Lumières de la scène neutralisées pendant chaque `Render()` comme pour les miniatures : à mesurer à 30 images/s
    en multijoueur (le jeu tourne derrière) ; si cela coûte, ne neutraliser que l'ambiance et compter sur l'isolement
    à y = -5000.
  - Les miniatures (`Miniatures.Tick`, un objet par image) et l'aperçu ne rendent pas dans la même image.

### Critères d'acceptation (suite)
39. `ApercuBricktron = true`, en partie : la fenêtre s'ouvre en 1240 × 760 (à 1080p) avec, à droite, un Bricktron en
    3D qui respire (clip de repos, pas les bras en croix), bien éclairé, sans décor du jeu derrière ; le journal
    contient une fois `[Garde-robe] Mannequin d'aperçu prêt` et aucune erreur.
40. Premier écran titre après le lancement du jeu : fenêtre V2 (900 × 760) avec « Lancez une partie une fois pour voir
    l'aperçu 3D. » en pied ; une seule ligne `[Garde-robe] Aperçu 3D pas encore disponible` au journal, même après
    plusieurs ouvertures. Après une partie, retour au titre : l'aperçu 3D complet s'affiche, sacs, écharpe et
    équipement de métier compris.
41. Un clic sur la miniature du chapeau de pirate : le mannequin le porte dans l'image suivante, bien placé (même
    position que sur un Bricktron en partie), et la miniature a un liseré jaune ; un second clic le retire.
42. Un clic sur une pastille de teinte colore le chapeau essayé ; sans chapeau, la légende demande d'en choisir un et
    le chapeau suivant prend la teinte.
43. Un clic sur un sac le pose dans le dos ; un autre sac le remplace ; une grosse tête (citrouille) cache la tête du
    mannequin, qui revient quand on change de chapeau.
44. Un objet d'un palier verrouillé s'essaie : bandeau « Essai – verrouillé (palier N, prix points) » ; le total de
    points et les paliers débloqués sont inchangés après fermeture (fichier `castlestoryrework.garderobe.points.json`
    identique) ; avec `ToutDebloquer`, pas de bandeau.
45. Glisser horizontalement fait tourner le Bricktron sans limite ; verticalement, l'inclinaison s'arrête aux deux
    bornes ; la molette au-dessus de l'aperçu zoome du plein pied au gros plan sur la tête, sans traverser le modèle ;
    au-dessus des cartes, elle ne zoome pas.
46. « Recentrer » (et le double-clic) remet la vue de trois quarts, en pied. `RotationApercu = true` : le Bricktron
    tourne lentement 3 s après la dernière action et s'arrête au clic ; `false` (ou case décochée) : il reste immobile.
47. Sélecteur sur Chevalier : casque, épée et bouclier apparaissent ; un chapeau essayé est masqué et la légende dit
    « Le casque du chevalier passe avant le chapeau » ; retour en Bâtisseur : le chapeau réapparaît. Archer : casquette
    et carquois, le sac essayé est masqué avec sa légende.
48. En partie, un seul Bricktron de sa faction sélectionné : l'aperçu démarre sur sa tenue et son métier ; essayer ou
    tourner ne change rien sur le Bricktron dans le monde (vérifié après fermeture).
49. « Appliquer à {prénom} » pose sur lui la tenue essayée, identique à celle de l'aperçu ; grisé avec « Débloquez
    d'abord le palier N » si un objet essayé est verrouillé ; absent à l'écran titre, sans sélection, avec plusieurs
    Bricktrons sélectionnés ou si `BoutonAppliquer = false`. En multijoueur, même résultat que la roue : le joueur
    voit la nouvelle tenue chez lui, sans erreur ; l'autre joueur ne la voit pas (réseau 9441/9442 pas encore écrit).
50. En 1280×720, 1920×1080, 2560×1440 et 3840×2160 : fenêtre entière à l'écran, aperçu net (pas d'image étirée ni
    floue en Normale), proportions identiques ; fenêtre du jeu rétrécie : colonne compacte, puis mise en page V2 avec
    « Fenêtre trop étroite pour l'aperçu 3D ».
51. `ApercuBricktron = false` : fenêtre V2 exacte (900 × 760), miniatures non cliquables, aucun objet
    `CsrGarderobe…Apercu` dans la scène.
52. Fenêtre fermée : aucun objet d'aperçu dans la scène et aucune image de plus rendue (comparaison avec la V2, outil
    Diag si besoin) ; ouvrir et fermer 20 fois de suite ne fait pas grimper la mémoire (RenderTexture libérée).
53. Fenêtre ouverte en multijoueur (le jeu tourne derrière) : pas de baisse d'images perceptible en `QualiteApercu`
    Normale ; Basse divise visiblement le coût.
54. Erreur simulée (par exemple shader introuvable) : une seule ligne `[Garde-robe] Aperçu 3D coupé : …`, fenêtre V2
    utilisable, aucune autre erreur aux ouvertures suivantes.
55. Jeu en anglais : tous les textes de l'aperçu en anglais (bandeau, légendes, métiers, boutons) ; retour au français
    au plus tard à la réouverture.
56. **Le mannequin n'existe pas pour le jeu** : pendant et après l'usage de l'aperçu, aucun Bricktron en plus dans la
    carte (ni visible, ni dans le compte de population, ni sélectionnable, ni attaqué), aucun objet du mannequin dans
    la sauvegarde (une sauvegarde faite fenêtre ouverte se charge sans le plugin, à l'identique, sans Bricktron en
    plus), et rien sur le réseau (l'autre joueur ne voit aucun personnage de plus et son journal ne montre aucun
    message ni objet inconnu ; l'aperçu n'envoie rien, « Appliquer » non plus tant que le réseau 9441/9442 n'est pas
    écrit).
57. Essai de l'écharpe (palier 6) : elle a la teinte essayée ; sans teinte, la couleur de la faction du joueur en
    partie, orange à l'écran titre.

### Décisions (0.1.3)
Réglé par l'étude technique du 20/12/2026 : modèle absent au premier écran titre, mannequin copié en partie et gardé
pour la session, pose par les clips `Idle` (repli : pose de liaison), écharpe imitée.

Décisions de l'utilisateur du 20/12/2026 (toutes les recommandations suivies, questions closes) :
- **Q3D-1. Essayer les objets verrouillés** : **oui**, avec le bandeau « Essai – verrouillé » ; rien n'est débloqué.
- **Q3D-2. Bouton « Appliquer au Bricktron » en partie** : **oui** (réglage `BoutonAppliquer`, vrai par défaut). Il
  **révise QV2-6** pour cette action : on peut désormais habiller le Bricktron visé depuis la fenêtre ; la roue reste.
  En multijoueur, même comportement que la roue aujourd'hui (apparences locales, réseau 9441/9442 seulement prévu,
  `mods/Garderobe/Plugin.cs:18`).
- **Q3D-3. Sélecteur de métier** : **oui**, bâtisseur, chevalier, archer.
- **Q3D-4. Rotation lente au repos par défaut** : **oui**, 12°/s, arrêtée d'un clic.
- **Q3D-5. Fenêtre élargie à 1240 de large** : **oui**, avec retour à la V2 sur un écran trop étroit.
- **Q3D-6. Charger la scène des fabriques à l'écran titre** : **non**, pas de chargement forcé ; le pied de fenêtre
  explique qu'il suffit d'une partie.

Aucune question ouverte pour la 0.1.3.

## Refonte des paliers (points par mode)

Demande de l'utilisateur du 20/12/2026 : « Il faut aussi revoir les paliers, un chapeau par palier et une couleur qui va
avec, augmente aussi le nombre de points pour les gagner, il faudrait des points différents genre : d'invasion et
conquête pour débloquer des tenues associées à chaque mode. Plus tard, ajouter des tenues au mode rival ».
Le mode Rival lui-même (issue #64) n'est pas traité ici : le système accepte seulement un troisième type de points.

### Problème joueur
- **Paliers en vrac** : un palier donne aujourd'hui « toutes les teintes » (P1), « quatre sacs » (P2) ou « quatre
  chapeaux » (P3). Le joueur ne sait pas ce qu'il achète, et une fois P1 payé les douze couleurs n'ont plus de valeur.
- **Trop rapide** : avec les prix de la 0.1.2, l'utilisateur a acheté cinq paliers sur six en neuf jours de jeu et
  garde 1 565 points (relevé ci-dessous) : il n'y a presque plus rien à viser.
- **Aucun lien avec le mode** : construire en Invasion ou en Conquête rapporte la même chose et débloque les mêmes
  tenues ; rien ne raconte « j'ai survécu aux vagues » ou « j'ai pris des cristaux ».

Ressenti visé : chaque palier est une tenue reconnaissable (un chapeau, sa couleur, un accessoire) qu'on voit sur ses
Bricktrons comme un trophée du mode où on l'a gagnée ; le prochain palier est un objectif de quelques parties, pas de
quelques minutes.

### Comportement d'origine (sources)
- **Catalogue** : `mods/Garderobe/Catalogue.cs`, `NombrePaliers = 6` ; dix chapeaux (index 1 à 10 : cowboy, pirate,
  sorcière, perruque de clown en P3 ; vampire, Frankenstein, loup-garou en P4 ; citrouille, œil géant, extraterrestre
  en P5, ces trois derniers en « casque » qui cachent la tête, #43) ; douze teintes (index 1 à 12 : rouge, orange,
  jaune, vert, cyan, bleu, rose, gris, blanc, noir, brun, violet), toutes en P1 (`PalierTeintes = 1`) ; accessoires
  index 1 à 4 (sac à dos, bourse, besace, sac) en P2, 5 (écharpe) en P6, 6 à 10 (sacs de bonbons chauves-souris, chat,
  yeux, toile d'araignée, chaudron) en P4. Les index sont ceux du fichier compagnon : ils ne changent pas.
- **Points** : `mods/Garderobe/Points.cs` ; une seule réserve `Total`, un compteur `_paliers` (paliers achetés dans
  l'ordre, `Debloquer()`), quatre compteurs par source (`_blocs`, `_ressources`, `_vagues`, `_jours`) ; fichier
  `BepInEx/config/castlestoryrework.garderobe.points.json`, format v1
  `{"v":1,"total","paliers","blocs","ressources","vagues","jours","date"}` ; un fichier illisible part en `.bak` et la
  réserve repart de zéro.
- **Sources** : `mods/Garderobe/Sources.cs` : blocs posés (`Blueprint.MorphToObject`, hôte ou solo), ressources
  déposées (`CompoundRecepteur.AddRessource`, hôte), vague repoussée (fonction Lua `CsrGarderobeVague()` appelée dans
  `_OnRemoveRaid` de `Gamemodes/invasion/invasion.lua:50-56`, superposition de
  `mods/Garderobe/Superpositions/remplacements.txt`), jour passé (aube, au moins un Bricktron). Mode lu par
  `Sources.LireMode` (`GameParam.Gamemode.shortCodename`) : rien dans l'éditeur, le tutoriel, l'île des crédits ;
  rien en bac à sable sauf `PointsBacASable`.
- **Prix** : `mods/Garderobe/Plugin.cs`, `PrixPalier1..6` = 100, 250, 500, 1 000, 2 000, 3 000 (6 850 au total).
- **Roue** : `Apparence.ChapeauSuivant/TeinteSuivante/SacSuivant` (`mods/Garderobe/Apparence.cs:145-232`) parcourent
  tous les objets, verrouillés compris (message « verrouillé, N points ») ; « Débloquer » achète le palier suivant
  (`GarderobeRoue.cs:229-246`). Au chargement, `Compagnon.cs:164-166` retire d'une apparence les objets non débloqués.
- **Conquête** : pas de vagues (les raids de `Gamemodes/conquest/serverside.lua` partent sur minuterie et ne sont pas
  supprimés, `AutoDeleteDisabled = true`) ; la prise d'un cristal passe par `OnCrystalFactionChanged(self, old, new)`
  (`Gamemodes/conquest/clientside.lua:81-135`, son de capture quand `new == clientFaction`) et la victoire par
  `Hooks.Invoke(hk_OnVictory, {})` (`clientside.lua:131` et `:180`), côté client.
- **Rival** : mode du plugin Rival, nom de code `rival`, mêmes fichiers que la conquête (`mods/Rival/ModeRival.cs:4`) :
  `LireMode` le distingue de la conquête par son nom de code.
- **Gains réels** (fichier de l'utilisateur, 20/12/2026 21:11) : réserve 1 565, cinq paliers achetés (3 850 dépensés),
  blocs 2 500, ressources 2 500, vagues 325 (13 vagues à 25), jours 90 (9 jours à 10). Soit 5 415 points gagnés en
  9 jours de jeu : **environ 600 points par jour**, dont 92 % par les blocs et les ressources (les deux plafonds
  journaliers, 300 et 200, sont atteints), 6 % par les vagues (≈ 1,4 vague par jour) et 2 % par les jours.
  La victoire en Invasion arrive à la vague 61 (`Gamemodes/invasion/config.lua`, `victoryWaveNumber`).

### Comportement visé

#### 1. Paliers : un chapeau, sa couleur, un accessoire
Deux **voies** de cinq paliers, une par mode. Un palier débloque **ensemble** un chapeau, la teinte qui lui va et un
accessoire. Ordre : du plus simple au plus spectaculaire, les trois « casques » (#43) en fin de voie.

| Palier | Invasion (thème : monstres de la nuit) | Conquête (thème : aventuriers) |
|---|---|---|
| 1 | Coiffe de vampire + **Rouge** + sac de bonbons chauves-souris | Chapeau de cowboy + **Brun** + bourse |
| 2 | Tête de Frankenstein + **Vert** + sac de bonbons chat | Perruque de clown + **Rose** + sac |
| 3 | Tête de loup-garou + **Gris** + sac de bonbons toile d'araignée | Chapeau de pirate + **Noir** + besace |
| 4 | Œil géant (casque) + **Bleu** + sac de bonbons yeux | Chapeau de sorcière + **Violet** + sac à dos |
| 5 | Citrouille (casque) + **Orange** + sac de bonbons chaudron | Tête d'extraterrestre (casque) + **Cyan** + écharpe |

Règles :
- **Dix chapeaux, dix teintes, dix accessoires** : tout le catalogue est réparti, sans nouvel objet. **Jaune** et
  **Blanc** restent hors voie, réservés à la future voie Rival (#64) ; d'ici là, `ToutDebloquer` seul les rend
  portables.
- **Couleur d'origine** : toujours libre (index 0), comme aujourd'hui ; ôter son chapeau ou son sac aussi.
- **Une teinte débloquée vaut pour tous les chapeaux débloqués** : le rouge du vampire se porte aussi avec le chapeau
  de cowboy. Le palier dit « ce qui va ensemble », pas « ce qui est permis ensemble ».
- **Objets gagnés portables partout** : une tenue gagnée en Conquête se porte en Invasion, en bac à sable, sur la carte
  d'un ami. Seul le **gain** dépend du mode.
- **Casques** : la règle #43 (tête cachée, chapeau du jeu masqué) ne change pas.
- **Sac à dos** (C4) : sans maillage en 1.8.8, il passe par le repli `Visuals/Held` déjà en place ; si ce repli manque
  sur un métier, le palier reste valable (chapeau et teinte) et la carte ne montre pas de vignette de sac.
- **Écharpe** (C5) : prend la teinte portée, sinon la couleur de faction (règle de la 0.1.3, critère 57).
- **Achat dans l'ordre** au sein d'une voie (comme `Debloquer()` aujourd'hui) ; les deux voies sont indépendantes.
- **Essai des objets verrouillés** dans l'aperçu 3D (Q3D-1) : inchangé ; le bandeau précise la voie, par exemple
  « Essai – verrouillé (Conquête, palier 3) ».
- **Apparences au hasard** (`ApparencesAuHasard`) : tirées parmi les objets débloqués des deux voies.

#### 2. Points par mode
Trois types de points : **Invasion**, **Conquête**, **Rival** (réservé). Le type d'un gain est celui du **mode de la
partie en cours**, lu par `LireMode` : `invasion` → Invasion, `conquest` → Conquête, `rival` → Rival.

| Source | Invasion | Conquête | Rival (#64) |
|---|---|---|---|
| Bloc posé (1 par bloc, plafond 300 par jour) | oui | oui | oui |
| Ressources déposées (1 pour 5, plafond 200 par jour) | oui | oui | oui |
| Jour passé (10) | oui | oui | oui |
| Vague repoussée | **40** (était 25) | – | – |
| Cristal capturé (nouveau) | – | **40**, première prise de chaque cristal dans la partie | – |
| Victoire (nouveau) | – | **300** | – |

- **Plafonds journaliers** : inchangés, communs à la journée de jeu (une seule partie à la fois).
- **Cristal capturé** : nouvelle fonction Lua `CsrGarderobeCristal()` appelée par une superposition de
  `Gamemodes/conquest/clientside.lua`, dans `OnCrystalFactionChanged`, seulement quand `new == clientFaction`. Une
  reprise du même cristal après l'avoir perdu ne paie pas : la liste des cristaux déjà payés est gardée dans le fichier
  compagnon de la partie (`csr_garderobe.json`, clé `cristaux`). Rien pendant les 20 premières secondes de la partie
  (règle commune, évite de payer les cristaux de départ).
  Au niveau prêt (`OnLevelReady`, nouvelle partie **ou partie rechargée**), les cristaux déjà à la faction du joueur
  sont notés comme payés sans rien rapporter (`CsrGarderobeCristal(x, y, z, true)`), et un cristal n'est ajouté à la
  liste que s'il est de départ ou s'il est payé (points actifs, partie de Conquête).
- **Victoire en Conquête** : fonction Lua `CsrGarderobeVictoire()` appelée par la même superposition juste avant les
  deux `Hooks.Invoke(hk_OnVictory, {})` ; une fois par partie (drapeau dans le fichier compagnon). Pas de points pour
  une défaite. **Pas de points non plus s'il n'y avait aucune faction adverse au début de la partie** : au niveau prêt,
  la superposition compte les foyers adverses selon le critère de victoire du jeu (`isFireflyHome` ou faction IA,
  `IsEnemyTo`) et les transmet par `CsrGarderobeEnnemis(n)` (décision du 20/12/2026, après relecture).
- **Partie Rival rechargée** : Rival enregistre ses parties sous le mode `conquest` ; la détection
  (`sv_Settings.csrRival` → `CsrGarderobeRival()`) est donc faite dans `OnLevelReady`, qui passe aussi au chargement,
  et non dans `OnNewLevelReady`.
- **Rival** : les points de Rival sont gagnés et gardés dès maintenant (le mode existe), mais il n'y a pas de tenue à
  acheter avant #64 ; le bandeau l'annonce (voir Textes). Les sources de Rival propres (cristaux, victoire) seront
  décidées avec #64.
- **Modes sans type** (bac à sable, Grab the Gems, `rttt`, tout mode inconnu) : **aucun point** par défaut. Le réglage
  `PointsAutresModes` (Aucun / Invasion / Conquête) remplace `PointsBacASable` et choisit le type crédité. Éditeur,
  tutoriel, île des crédits : jamais de points (inchangé).
- **Réserve commune** (réglage `ReserveCommune`, faux par défaut) : vrai = un seul compteur comme en 0.1.2, affiché dans
  les deux onglets et dépensé par les deux voies ; les sources restent celles du tableau.

#### 3. Prix et rythme
Prix communs aux deux voies (réglages `PrixMode1` à `PrixMode5`) :

| Palier | Prix | Cumul | Rythme visé (≈ 600 points par jour de jeu) |
|---|---|---|---|
| 1 | 800 | 800 | un peu plus d'un jour : la première tenue dès la première partie |
| 2 | 2 000 | 2 800 | ≈ 5 jours |
| 3 | 4 000 | 6 800 | ≈ 11 jours |
| 4 | 7 000 | 13 800 | ≈ 23 jours |
| 5 | 12 000 | 25 800 | ≈ 43 jours |

- Une voie complète vaut 25 800 points, **3,8 fois** les 6 850 de la 0.1.2 pour **moitié moins d'objets par voie** :
  environ **7,5 fois plus long par objet**.
- En Invasion, 43 jours font ≈ 60 vagues au rythme relevé (1,4 vague par jour), soit à peu près **une partie menée
  jusqu'à la victoire (vague 61)** pour la voie entière ; le palier 1 tombe vers la deuxième vague.
- En Conquête, le même total vient surtout de la construction ; les cristaux et la victoire (≈ 300 + 40 par cristal)
  donnent l'équivalent d'un jour de plus par partie gagnée : finir des parties rapporte, sans que ce soit la seule voie.
- Les valeurs sont à revoir après les premières parties de l'utilisateur ; les plages F1 permettent de régler sans
  nouvelle version.

#### 4. Fenêtre de la garde-robe
- **Onglets** sous l'en-tête : « Invasion · 2 870 » et « Conquête · 2 545 » (points de chaque type), bande de 36 px.
  L'onglet **Rival** n'apparaît que si le joueur a des points de Rival ou si le plugin Rival est chargé ; il montre
  alors « Tenues à venir » à la place des cartes.
- **Cinq cartes** de 100 px au lieu de six : 524 px au lieu de 630, ce qui libère la place des onglets dans les
  760 px de la V2 ; la mise en page de la 0.1.2 (en-tête 96, pied 56, colonne de droite) et la colonne d'aperçu 3D
  (1 240 de large) ne bougent pas.
- **Carte** : titre « Palier 2 – Tête de Frankenstein » ; vignettes du chapeau, de la teinte (pastille) et de
  l'accessoire ; prix « 2 000 points d'Invasion » ; trois états (acheté, abordable, trop cher) et confirmation au
  second clic comme en V2.
- **En-tête** : points de l'onglet actif et prochain palier de cette voie.
- **Onglet ouvert par défaut** : celui du mode de la partie en cours ; à l'écran titre ou dans un mode sans type, le
  dernier onglet regardé dans la session, sinon Invasion.
- **Réserve commune** : les deux onglets montrent le même nombre.
- Les colonnes d'objets (Chapeaux, Teintes, Accessoires) de la colonne de droite grisent les objets verrouillés et
  disent dans l'infobulle quelle voie et quel palier les donnent.

#### 5. Roue du jeu
- **Chapeau suivant / Teinte suivante / Sac suivant** ne parcourent plus que les objets **débloqués** (plus de message
  « verrouillé » en jeu) ; l'état « rien » (couleur d'origine, sans chapeau, sans sac) fait partie du cycle. Rien de
  débloqué dans une catégorie : message « Aucun chapeau débloqué » (ou teinte, sac) et rien ne change. **Révise le §5**
  et le critère 8.
- **Débloquer** achète le palier suivant de la voie du **mode de la partie en cours**, avec les points de ce type. Mode
  sans type (selon `PointsAutresModes`) ou voie Rival sans tenue : bouton grisé, infobulle « Pas de tenue à débloquer
  dans ce mode ». Voie finie : grisé, « Toutes les tenues d'Invasion sont débloquées ».
- **Infobulle** de la roue : points du type de la partie et prix du prochain palier de cette voie.

#### 6. Reprise des points de la 0.1.2 (conversion)
Une seule fois, au premier lancement de la nouvelle version :
1. **Tout est rendu** : les points gagnés depuis le début, G = blocs + ressources + vagues + jours (compteurs du
   fichier v1), et non la seule réserve. Si les compteurs manquent : réserve + prix par défaut de la 0.1.2 des paliers
   achetés.
2. **Répartition** : les points de vagues vont à l'Invasion (seule source propre à un mode) ; le reste est partagé
   moitié-moitié : **Invasion = vagues + (G − vagues) / 2**, **Conquête = (G − vagues) / 2** (arrondi : l'unité en
   trop va à l'Invasion). Rival : 0.
3. **Tous les paliers sont reverrouillés** : le joueur rachète ce qu'il veut avec les nouveaux prix.
4. **Message unique** au premier écran titre (et dans le journal) avec les chiffres.

Pour l'utilisateur : G = 5 415, vagues 325 → **Invasion 2 870, Conquête 2 545**. Il peut racheter tout de suite I1 et I2
(2 800, il reste 70) et C1 (800, il reste 1 745).

### Réglages (section `Garde-robe`)
De **nouvelles clés** sont nécessaires : BepInEx garde la valeur déjà enregistrée d'une clé existante, donc
reprendre `PrixPalier1` avec un nouveau défaut laisserait 100 chez l'utilisateur. Les anciennes clés `PrixPalier1..6`,
`PointsParVague` et `PointsBacASable` ne sont plus lues (leur description dit « remplacé par … »).

| Clé | Défaut | 0.1.2 (« ancien comportement ») | Plage | Effet |
|---|---|---|---|---|
| `PrixMode1` … `PrixMode5` | 800, 2 000, 4 000, 7 000, 12 000 | 100, 250, 500, 1 000, 2 000 | 0 – 100 000 (0 = gratuit) | prix du palier N de chaque voie |
| `PointsVagueInvasion` | 40 | 25 | 0 – 500 (0 = coupé) | points par vague repoussée |
| `PointsCristalConquete` | 40 | 0 (n'existait pas) | 0 – 500 (0 = coupé) | première prise de chaque cristal |
| `PointsVictoireConquete` | 300 | 0 (n'existait pas) | 0 – 5 000 (0 = coupé) | victoire en Conquête |
| `PointsAutresModes` | Aucun | Aucun (`PointsBacASable = faux`) | Aucun / Invasion / Conquête | type crédité en bac à sable et modes sans type |
| `ReserveCommune` | faux | vrai | booléen | un seul compteur pour les deux voies |

`PointsAutresModes` reprend une fois `PointsBacASable` : vrai devient « Invasion », faux « Aucun ».
`PointsParBloc`, `RessourcesParPoint`, `PointsParJour`, `PlafondBlocs`, `PlafondRessources` : inchangés.
`ToutDebloquer` débloque tous les paliers des deux voies, plus Jaune et Blanc ; `RemettreAZero` remet à zéro les trois
types et les paliers des deux voies.
Les paliers et leur contenu ne sont pas des réglages (catalogue dans le code) : la valeur « 0.1.2 » ne rétablit pas les
six anciens paliers, seulement leurs prix et la réserve unique.

### Textes visibles (FR / EN)
| Contexte | Français | English |
|---|---|---|
| Onglets | Invasion · {n} / Conquête · {n} / Rival · {n} | Invasion · {n} / Conquest · {n} / Rival · {n} |
| Points (en-tête, infobulle) | {n} points d'Invasion / de Conquête / de Rival | {n} Invasion / Conquest / Rival points |
| Titre de carte | Palier {n} – {chapeau} | Tier {n} – {hat} |
| Prix de carte | {n} points d'Invasion | {n} Invasion points |
| Bandeau vague | +{n} points d'Invasion (vague {v}) | +{n} Invasion points (wave {v}) |
| Bandeau cristal | Cristal capturé : +{n} points de Conquête | Crystal captured: +{n} Conquest points |
| Bandeau victoire | Victoire : +{n} points de Conquête | Victory: +{n} Conquest points |
| Bandeau Rival | +{n} points de Rival (tenues à venir) | +{n} Rival points (outfits coming later) |
| Onglet Rival vide | Tenues à venir | Outfits coming later |
| Roue, rien à acheter | Pas de tenue à débloquer dans ce mode | No outfit to unlock in this mode |
| Roue, voie finie | Toutes les tenues d'Invasion sont débloquées | All Invasion outfits unlocked |
| Roue, catégorie vide | Aucun chapeau débloqué / Aucune teinte débloquée / Aucun sac débloqué | No hat unlocked / No colour unlocked / No bag unlocked |
| Infobulle d'objet verrouillé | Débloqué au palier {n} de la voie Conquête | Unlocked at Conquest tier {n} |
| Essai (aperçu 3D) | Essai – verrouillé (Conquête, palier {n}) | Preview – locked (Conquest, tier {n}) |
| Message de reprise | Garde-robe : les paliers ont changé. Vos {g} points gagnés sont rendus : {i} points d'Invasion et {c} points de Conquête. Les tenues sont à racheter. | Wardrobe: tiers have changed. Your {g} earned points are refunded: {i} Invasion points and {c} Conquest points. Outfits must be bought again. |

### Multijoueur, sauvegardes, performances
- **Multijoueur** : les points restent locaux à chaque joueur (fichier sur sa machine). Blocs, ressources
  et vagues ne se voient que chez l'hôte, qui les envoie à chaque invité depuis la 0.1.3 (`GarderobeNet.cs`) ; les cristaux et la victoire de Conquête sont vus **par chaque client**
  (`clientside.lua`) : un invité gagne donc enfin des points de Conquête propres. Les cristaux comptent pour la faction
  du joueur (`new == clientFaction`) : en équipe, chaque coéquipier est payé pour une prise de sa faction. Messages
  réseau : 9442 (annonce de l'invité), 9443 (gains) ; 9441 reste prévu pour les apparences.
- **Fichier des points** : nouveau fichier `castlestoryrework.garderobe.points-modes.json` (format v2), à clés plates
  préfixées (`invasion_total`, `invasion_paliers`, `invasion_blocs`, … `conquete_…`, `rival_…`, `reprise_v1`, `date`)
  car le lecteur minimal de `Points.cs` cherche la première occurrence d'une clé et ne gère pas les objets imbriqués.
  L'ancien fichier v1 **n'est ni modifié ni effacé** : revenir à la 0.1.2 retrouve ses points d'avant, et la reprise
  ne se refait pas tant que le fichier v2 existe (drapeau `reprise_v1`). Un v2 illisible : `.bak` et zéro, comme
  aujourd'hui, sans relancer la reprise.
- **Apparences déjà enregistrées** (fichier compagnon) : les index d'objets ne changent pas. Un objet devenu verrouillé
  n'est **pas posé** mais **reste noté** dans l'apparence ; il réapparaît dès que son palier est racheté. Il n'est
  effacé que si le joueur change ce Bricktron (roue, fenêtre) ou par `RetirerToutesTenues`. Cela **révise**
  `Compagnon.cs:164-166` (retrait au chargement) ; sans ce changement, la reprise effacerait toutes les tenues des
  parties de l'utilisateur.
- **Fichier compagnon** : clés en plus `cristaux` (liste des cristaux déjà payés) et `victoire` (booléen) ; une partie
  chargée sans le plugin les ignore, une ancienne partie sans ces clés les crée.
- **Performances** : deux appels Lua de plus, seulement à une prise de cristal ou une victoire ; onglets dessinés comme
  le reste de la fenêtre IMGUI. Rien par image.

### Critères d'acceptation (suite)
58. **Reprise** : avec le fichier v1 de l'utilisateur (vagues 325, gains 5 415), premier lancement → message
    « 2 870 points d'Invasion et 2 545 points de Conquête », onglets à 2 870 et 2 545, aucun palier acheté ; le
    fichier `…points-modes.json` est créé, le fichier v1 est intact (même contenu, même date).
59. Deuxième lancement : pas de message, pas de nouvelle reprise, points inchangés.
60. Retour à la 0.1.2 (ancienne DLL) : ses points d'avant (1 565, cinq paliers) sont là ; nouveau retour à la refonte :
    les points v2 sont ceux laissés, pas de seconde reprise.
61. **Paliers** : chaque carte montre exactement un chapeau, une teinte et un accessoire du tableau du §1 ; acheter I1
    débloque la coiffe de vampire, le rouge et le sac de bonbons chauves-souris, rien d'autre.
62. Le rouge débloqué en Invasion se porte avec le chapeau de cowboy débloqué en Conquête.
63. Jaune et Blanc ne sont dans aucune carte ; ils ne sont portables qu'avec `ToutDebloquer`.
64. On ne peut pas acheter I3 avant I2 ; acheter C1 ne change rien à la voie Invasion.
65. **Gains en Invasion** : poser des blocs, déposer des ressources, passer un jour, repousser une vague créditent
    l'onglet Invasion seul ; bandeau « +40 points d'Invasion (vague N) ».
66. **Gains en Conquête** : blocs, ressources et jours créditent l'onglet Conquête seul ; la première prise d'un cristal
    par sa faction donne « Cristal capturé : +40 points de Conquête » ; le perdre puis le reprendre ne donne rien.
67. Sauvegarder après une prise, recharger, reprendre le même cristal (après l'avoir perdu) : rien. Les cristaux de
    départ de la faction ne paient pas.
68. Victoire en Conquête : « Victoire : +300 points de Conquête », une seule fois ; défaite : rien.
69. Partie Rival : les gains vont aux points de Rival (bandeau « tenues à venir ») ; l'onglet Rival apparaît avec
    « Tenues à venir » ; Invasion et Conquête ne bougent pas.
70. Bac à sable et Grab the Gems avec `PointsAutresModes = Aucun` : aucun gain, aucun bandeau ; avec « Conquête » :
    gains dans l'onglet Conquête.
71. **Prix** : cartes à 800, 2 000, 4 000, 7 000, 12 000 points ; changer `PrixMode3` en F1 met à jour la carte à la
    réouverture de la fenêtre. Les anciennes valeurs `PrixPalier…` du fichier de réglages n'ont plus d'effet.
72. `PointsVagueInvasion`, `PointsCristalConquete`, `PointsVictoireConquete` à 0 : la source correspondante ne donne
    plus rien ; les autres sources restent.
73. `ReserveCommune = vrai` : les deux onglets montrent le même nombre ; acheter dans une voie le baisse dans les deux.
74. **Fenêtre** : onglets visibles sous l'en-tête, cinq cartes entières sans barre de défilement à 900 × 760, et avec la
    colonne d'aperçu 3D à 1 240 × 760 ; rien ne chevauche le pied ni l'en-tête.
75. Fenêtre ouverte en Conquête : onglet Conquête actif ; à l'écran titre : dernier onglet regardé, Invasion au premier
    affichage.
76. Infobulle d'un objet verrouillé dans les colonnes de droite : « Débloqué au palier N de la voie … » exact.
77. **Roue** : les trois boutons « suivant » ne proposent que des objets débloqués, plus l'état « rien » ; plus aucun
    message « verrouillé » en jeu. Aucun chapeau débloqué : « Aucun chapeau débloqué », rien ne change.
78. « Débloquer » en Invasion achète le palier suivant d'Invasion avec les points d'Invasion, même si la Conquête a plus
    de points ; en bac à sable (Aucun) ou en Rival : grisé, « Pas de tenue à débloquer dans ce mode » ; voie finie :
    « Toutes les tenues d'Invasion sont débloquées ».
79. **Tenues gardées** : un Bricktron qui portait la citrouille avant la reprise apparaît sans elle (tête normale) ;
    racheter I5 la lui remet sans rien faire ; le changer à la roue avant le rachat l'oublie pour de bon.
80. `ToutDebloquer` : tous les paliers des deux voies et Jaune, Blanc portables ; `RemettreAZero` : trois types à 0,
    tous les paliers reverrouillés, sans nouvelle reprise du fichier v1.
81. Multijoueur, invité en Conquête : les prises de sa faction et la victoire lui donnent ses points de Conquête ; aucun
    message réseau nouveau dans les journaux, aucune erreur chez un joueur sans le plugin.
82. Jeu en anglais : onglets, cartes, bandeaux, infobulles de la roue et message de reprise en anglais.
83. Apparences au hasard : aucun objet verrouillé tiré, Jaune et Blanc compris.

### Limites connues (refonte)
- **Invité** : il ne lit pas le fichier compagnon de l'hôte ; d'un chargement à l'autre, il ne garde donc ni la liste
  des cristaux déjà payés ni la victoire déjà payée. Après un rechargement, un cristal repris (perdu puis repris) ou
  une victoire déjà payée avant la sauvegarde peut lui rapporter de nouveau. Limite acceptée, sans message réseau.
  L'hôte (et le solo) garde les deux dans `csr_garderobe.json`.

### Décisions (refonte)
Décisions de l'utilisateur du 20/12/2026, mises en œuvre dans Wardrobe 0.1.2 :
1. **Accessoire dans chaque palier** : oui, un accessoire par palier ; le palier forme une tenue complète (chapeau,
   teinte, accessoire).
2. **Répartition des chapeaux** : monstres (vampire, Frankenstein, loup-garou, œil, citrouille) pour l'Invasion,
   aventuriers (cowboy, clown, pirate, sorcière, extraterrestre) pour la Conquête ; Jaune et Blanc réservés à Rival
   (issue #64), portables seulement avec `ToutDebloquer` d'ici là.
3. **Reprise des points** : tout point gagné est rendu (Invasion = vagues + moitié du reste, arrondie au-dessus ;
   Conquête = l'autre moitié) et tous les paliers sont reverrouillés ; l'ancien fichier n'est ni modifié ni effacé. Les tenues déjà portées sont
   **cachées, pas effacées** : l'objet enregistré revient tout seul au rachat de son palier.
4. **Prix** : 800 / 2 000 / 4 000 / 7 000 / 12 000, avec de nouvelles clés F1 (`PrixMode1` à `PrixMode5` ; les anciennes
   `PrixPalier1` à `PrixPalier6` ne sont plus lues), à ajuster après les premières parties sans nouvelle version.
5. **Victoire sans adversaire** (décision du 20/12/2026, après relecture) : la victoire en Conquête ne paie que s'il
   y avait au moins une faction adverse au début de la partie.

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

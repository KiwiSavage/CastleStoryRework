# Protocole de test : mode « Rival » au menu (Rival 0.1.0)

Ce protocole vérifie le mode **Rival** ajouté à la liste des modes solo. Références :
- la fiche `docs/design/mode-rival-menu.md`, critères d'acceptation 1 à 19 (notés **C1** à **C19**) ;
- l'entrée « Rival 0.1.0 » de `docs/CHANGELOG.md`, paragraphe « Mode Rival au menu » et ses points « À observer » ;
- six points ajoutés par le chef de projet, notés **P1** à **P6** :
  - P1 : surlignage des tuiles et animations ;
  - P2 : les autres listes d'assets (sauvegardes, cartes, plans) ;
  - P3 : l'aspect de la vignette ;
  - P4 : la ligne « multijoueur », écrite une seule fois ;
  - P5 : `Actif` = faux ou plugin retiré ;
  - P6 : la Conquête sans Rival.

Code concerné :
- `mods/Rival/ModeRival.cs` : mode, presets et sauvegarde ;
- `mods/Rival/MenuRival.cs` : tuile et vignette ;
- `mods/Rival/Cerveau.cs` : journal et fonctions Lua ;
- `mods/Rival/Plugin.cs` : réglages ;
- `mods/Rival/Superpositions/remplacements.txt` : Lua de la Conquête et `language.csv`.

Le comportement du Rival en partie (base, attaques, réparation) a son propre protocole, `docs/tests/protocole-rival.md`.
Ce protocole-ci n'en reprend que le strict nécessaire (C11).

## État avant la partie (vérifié le 2026-12-18)

- `dotnet build mods\Rival\CastleStoryRework.Rival.csproj -c Release -nologo` : **réussi, 0 avertissement, 0 erreur**.
- `work\Castle Story\BepInEx\plugins\CastleStoryRework.Rival.dll` (18/12 15:06:50) est plus récente que
  `bin\Release\` (15:06:31), et de même taille (76 800 octets). **Rien à copier.**
- `work\Castle Story\Info\Lua\Gamemodes\` est identique à `original\` : 173 fichiers, **aucun dossier `rival`**. C'est
  l'état de départ pour C2.
- Le fichier `BepInEx\config\fr.kiwisavage.castlestoryrework.rival.cfg` contient encore la ligne `Difficulte = Normal` de
  l'ancienne version. C'est **normal** : le réglage est supprimé et la valeur est ignorée. F1 ne doit plus le montrer.
- BepInEx **écrase** `LogOutput.log` à chaque lancement du jeu, et ses lignes ne sont pas horodatées.
  - Avant chaque relancement du jeu, **copier** `BepInEx\LogOutput.log` vers `BepInEx\csr_debug\` sous les noms
    `rival-menu-1.log`, `rival-menu-2.log`, etc.
  - **Noter l'heure du PC** à chaque étape et à chaque problème.
- Cartes utiles :
  - **ViperPass** : petite, 2 points de départ, acceptée par la Conquête ;
  - **Tortuga** : 1 seul point de départ, refusée par la Conquête.
- Il faut prévoir des captures d'écran (Impr. écran ou F12 de Steam), et environ **1 h 30**. Les blocs A, B, C et E sont
  prioritaires. Le bloc G (multijoueur) demande un second PC pour C18 ; sans second PC, seule une partie de G est faisable.

### Lignes du journal attendues au lancement du jeu
À chercher dans `LogOutput.log`, du texte `Castle Story Rework - Rival` jusqu'au menu principal :
```
=== Castle Story Rework - Rival 0.1.0 | jeu v1.8.8 | …
Superpositions [Rival] : … bloc(s) dans … fichier(s) …
Patch OK : Rival.Cerveau (Project.RegisterClass : CsrRivalReglages, …)
Patch OK : Rival.ModeRival (AssetHandler<Asset_Gamemode>.RefreshCache : mode Rival)
Patch OK : Rival.ModeRival (PresetHandler.RefreshCache : presets Facile, Normal, Difficile)
Patch OK : Rival.ModeRival (Asset_Map.Disk_WriteMeta : sauvegarde en mode conquest)
Patch OK : Rival.MenuRival (LegacyPlayGamemodeMenu.GetOperationGamemode : opération Rival)
Patch OK : Rival.MenuRival (LegacyPlayGamemodeMenu.GetGamemodeTexture : vignette Rival)
Patch OK : Rival.MenuRival (LegacyPlayGamemodeMenu.RefreshSelection : tuile Rival après Conquête)
Rival : mode Rival ajouté (3 presets), après Conquête, solo uniquement.
```
Au premier affichage du menu des modes :
```
Rival : vignette du mode composée (1024x1024).
```
Chacune de ces lignes manquante est un échec, à signaler. De même, ces lignes ne doivent **jamais** apparaître :
- `Rival.ModeRival (…) :` ou `Rival.MenuRival (…) :` suivi d'une erreur : un patch a échoué ;
- `Rival : mode de jeu non créé`, `Rival : tuile du menu non créée` ou `création du mode Rival échouée` ;
- `Rival : mode non ajouté`, `presets non ajoutés`, `tuile du menu :`, `vignette :`, `sauvegarde (mode) :` ;
- `preset Conquête absent`, `aucun preset Conquête trouvé` ;
- `image de la Conquête absente`, `illisible` ou `vignette non composée` (sauf à l'étape F2, où c'est voulu).

## Préparation

1. Le jeu est fermé. Vérifier que `work\Castle Story\BepInEx\plugins\CastleStoryRework.Rival.dll` est là.
2. Lancer `work\Castle Story`. Noter l'heure.
3. Au menu principal, ouvrir **F1**, section **Rival**.
   - **À voir** : 7 réglages, dans cet ordre : `Actif` (coché), `RevenuRival`, `IntervalleAttaque`,
     `DelaiPremiereAttaque`, `PartDefense`, `PlafondRival` et `Reparation`. **Pas de `Difficulte`.**
   - Pour que le bloc D aille vite, mettre `DelaiPremiereAttaque = 60` et `IntervalleAttaque = 180`. Laisser les
     autres valeurs par défaut.
   - **Échec** : un réglage `Difficulte` encore visible, ou la section Rival absente.
   - Critères liés : C4 (réglages) et le tableau « Réglages » de la fiche.

## Étapes

### A. Le menu des modes (15 min)

**A1. Ouvrir le menu des modes solo.** Menu principal → **Jouer** → **Nouvelle partie** (solo) → menu de choix du mode.
- **À voir** : quatre tuiles, **Conquête, Rival, Invasion, Bac à sable**, dans cet ordre. Rival est juste après
  Conquête.
- **À voir** : à l'ouverture, **seule la Conquête est surlignée** (dépliée ou mise en avant, comme d'habitude). Rival a
  l'aspect « fermé » des tuiles Invasion et Bac à sable.
- **Échec** :
  - Rival absent, en fin de liste, ou en double ;
  - deux tuiles surlignées en même temps ;
  - une tuile qui reste à moitié animée (taille ou position figée entre deux états) ;
  - une tuile hors cadre, ou qui en chevauche une autre.
- Capture : le menu entier.
- Critères liés : **C1**, **P1**.

**A2. Comparer Rival et Conquête côte à côte.** Cliquer sur **Rival**, puis sur **Conquête**, puis à nouveau sur
**Rival**.
- **À voir** :
  - quand on clique sur Rival, **elle seule** est surlignée et la Conquête se replie ;
  - à chaque changement, l'animation va jusqu'au bout. Aucune tuile ne reste bloquée en cours d'animation ;
  - la tuile Rival a la **même taille** que les autres tuiles et ses zones au même endroit : image, titre, description.
- **Échec** :
  - deux tuiles surlignées en même temps ;
  - la Conquête qui reste dépliée après le clic sur Rival ;
  - une tuile figée en cours d'animation ;
  - un clic sur Rival qui ouvre en fait la Conquête (le titre ou les presets de la Conquête s'affichent) ;
  - une zone vide ou plus petite que chez les autres tuiles.
- Captures : Rival choisie, puis Conquête choisie.
- Critères liés : **C5**, **P1**.

**A3. Titre et description (langue française).**
- **À voir** :
  - le titre **« Rival »** ;
  - une description **entière**, qui commence par **« Solo uniquement. Un autre château s'élève sur l'île. »** et finit
    par **« Serez-vous le dernier château debout ? »**.
- **Échec** :
  - `##mode_rival` ou `##mode_rival_info` affiché tel quel ;
  - un texte vide, coupé, ou en anglais alors que le jeu est en français ;
  - « Rival (Non supporté) » avant d'avoir choisi une carte.
- Critères liés : **C6**, **C7**, **C19** (début « Solo uniquement »).

**A4. La vignette.** Regarder l'image de la tuile Rival.
- **À voir** :
  - à gauche, la scène de la Conquête (château et Bricktrons) ;
  - à droite, **son reflet en miroir**, plus sombre et **plus rouge** ;
  - entre les deux, une **fine diagonale claire**, légèrement inclinée ;
  - le même camaïeu orange que les autres modes, et une image nette.
- **Échec** :
  - un carré blanc, gris, noir ou rose ;
  - l'image exacte de la Conquête (repli) ;
  - l'image d'un autre mode ;
  - une image floue ou pixelisée par rapport aux autres.
- **Journal** : `Rival : vignette du mode composée (1024x1024).`, **une seule fois** par lancement du jeu.
- Capture en gros plan.
- Critères liés : **C8**, **P3**.

**A5. Changer de langue (facultatif, 5 min).** Options → Langue → **English**, puis revenir au menu des modes.
- **À voir** : le titre « Rival » et une description qui commence par « Single player only. Another castle rises on the
  island. »
- **Échec** : une clé `##…`, ou le texte français.
- Remettre le français ensuite.
- Critères liés : **C6**, **C7**, **C19**.

### B. Cartes et presets (10 min)

**B1. Presets du Rival.** Choisir **Rival**, puis ouvrir la liste des cartes ou de lancement, avec **ViperPass**.
- **À voir** :
  - la liste déroulante des presets montre **Facile, Normal, Difficile**, dans cet ordre ;
  - **Normal** est présélectionné ;
  - chacun a sa description :
    - Facile : « Un rival lent, qui attaque rarement. » ;
    - Normal : « Un rival à votre mesure. » ;
    - Difficile : « Un rival riche et vigilant, qui attaque souvent. ».
- **Échec** :
  - une liste vide ;
  - des presets de la Conquête dans la liste du Rival (Mode Obscurité, COOP…) ;
  - une clé `##mode_rival_preset_…` ;
  - Facile présélectionné.
- Capture de la liste ouverte.
- Critère lié : **C9**.

**B2. Presets de la Conquête.** Revenir en arrière, choisir **Conquête**, même carte.
- **À voir** : **exactement** Facile, Normal, Difficile et Normal Mode Obscurité, une fois chacun, avec Normal
  présélectionné.
- **Échec** : un preset en double, ou un preset Rival dans la liste de la Conquête.
- Capture.
- Critère lié : **C9**.

**B3. Carte à un seul point de départ.** Choisir la carte **Tortuga**, d'abord en Conquête, puis en Rival.
- **À voir** : « Conquête (Non supporté) » **et** « Rival (Non supporté) », ou les deux refusées de la même façon.
- **Échec** : Rival accepté sur Tortuga alors que la Conquête est refusée, ou l'inverse.
- Critère lié : **C10**.

**B4. Les autres listes du jeu.** Retour au menu principal. Ouvrir successivement :
1. **Charger une partie** : la liste des sauvegardes ;
2. la **bibliothèque de cartes** (Jouer → choix de carte, ou l'éditeur de cartes) ;
3. le **menu des plans** (Blueprints), en jeu ou depuis l'éditeur.
- **À voir** : chaque liste s'affiche normalement, avec **le même nombre d'éléments qu'avant le plugin** : toutes les
  sauvegardes, toutes les cartes, tous les plans. Aucune liste vide, aucun élément en double.
- **Échec** : une liste vide, figée ou incomplète, ou une erreur dans le journal au moment de l'ouverture (rechercher
  `Exception`, `NullReference` et `InvalidCast` près de `RefreshCache`).
- Si possible, noter le nombre de sauvegardes et de cartes, puis comparer avec une partie sans le plugin (étape E4).
- Critère lié : **P2**. Le postfix de `AssetHandler<T>.RefreshCache` est partagé par tous les caches du jeu ; il ne
  doit rien faire hors de celui des modes.

### C. Conquête ordinaire, sans Rival (10 min)

**C1. Lancer une Conquête Normal sur ViperPass**, avec `Actif` coché. Jouer **3 minutes** après la fermeture de l'écran
d'intro.
- **À voir** :
  - une Conquête d'origine : ta faction et les Corruptrons. **Aucune** couleur de Bricktrons en plus, aucun château
    adverse posé ;
  - aucun message du Rival à l'écran.
- **Journal** : **aucune** ligne `Rival : faction`, `Rival : départ`, `base posée`, `cristal(aux) corrompu(s) gardé(s)`
  ou `aucun cristal corrompu`. Seules les lignes `Patch Lua OK [Rival]` sont permises : elles chargent le code, qui reste
  inactif.
- **Échec** : une seule de ces lignes, ou une seconde faction de Bricktrons.
- Revenir au menu principal **sans sauvegarder**.
- Critères liés : **C12**, **P6**.

### D. Partie Rival (25 min)

**D1. Lancer Rival, preset Normal, sur ViperPass.**
- **À voir** :
  - pendant le chargement et l'intro, l'image et les textes de la Conquête : normal, le Rival partage son dossier ;
  - en partie, une seconde couleur de Bricktrons, avec un château rival autour d'un cristal éloigné.
- **Journal**, dans cet ordre approximatif :
  ```
  Patch Lua OK [Rival] : Info/Lua/Gamemodes/conquest/serverside.lua (9/9 bloc(s))
  Patch Lua OK [Rival] : Info/Lua/Gamemodes/conquest/Raid.lua (2/2 bloc(s))
  Rival : faction Rouge|Vert|Bleu|Orange (uid …), ennemie de N faction(s).
  Rival : N cristal(aux) corrompu(s) gardé(s) sur M …   (ou « aucun cristal corrompu sur la carte … »)
  Rival : départ, 4 ouvriers, 2 chevaliers, 2 archers ; première attaque dans 1 min 00 s.
  Rival : faction … base posée (N blocs) en (x, y, z).
  ```
- **Échec** :
  - aucune faction rivale ;
  - `la carte n'a qu'un point de départ` ou `aucune couleur libre` sur ViperPass ;
  - `Rival : vision globale activée.` en Normal (cette ligne est réservée au Difficile) ;
  - la ligne « partie multijoueur » en solo.
- Critère lié : **C11**.

**D2. Attendre la première attaque** : alerte environ 30 s après la fermeture de l'intro, attaque vers 1 min (réglages de la préparation).
- **À voir** : l'alerte à l'écran, puis des soldats rivaux qui marchent vers ton cristal.
- **Journal** : `Rival : attaque n° 1 dans 30 s.`, puis `Rival : budget …, attaque n° 1 lancée (X chevaliers, Y archers).`
- Critère lié : **C11**.

**D3. Sauvegarder** (menu Échap → Sauvegarder, nom **`rival-menu-A`**), puis revenir au menu principal → **Charger
une partie**.
- **À voir** : la sauvegarde `rival-menu-A` est listée comme **« Conquête »**. C'est voulu (décision Q1).
- **Échec** : « Rival » ou un mode vide dans la liste, ou une erreur à l'écriture (`Rival : sauvegarde (mode) :` dans le
  journal).
- Critère lié : **C14** (préparation de la suite).

**D4. Recharger `rival-menu-A`.**
- **À voir** : le château rival et ses soldats sont là, et les attaques reprennent.
- **Journal** : `Rival : état rechargé (budget …, attaque n° …, … garnison retrouvée|recréée)`.
- **Échec** :
  - une partie sans Rival actif (aucune ligne `état rechargé`) ;
  - `Rival : inactif, état conservé` alors que le plugin est chargé ;
  - un écran bloqué.
- Critère lié : **C14**.

**D5. Écrans de fin (facultatif, si le temps le permet).** Laisser le Rival détruire ton cristal, ou détruire le sien.
- **À voir** : l'écran de défaite ou de victoire montre une **image**, celle de la Conquête.
- **Échec** : un écran sans image, un carré blanc ou rose.
- Critère lié : **C13**.

**D6. Facile contre Difficile (facultatif).** Lancer une partie Rival **Facile**, puis une partie **Difficile**, sur
ViperPass, 2 minutes chacune.
- **Journal** :
  - en Difficile : `Rival : vision globale activée.` ;
  - lignes `prochaine attaque dans …` : avec `IntervalleAttaque = 180`, l'intervalle vaut 240 s en Facile et 120 s en
    Difficile.
- Critère lié : **C11**.

### E. Réglage à la valeur d'origine : `Actif` = faux (10 min)

**E1. Masquer le mode.** Au menu principal : F1 → Rival → décocher **`Actif`**, fermer F1, rouvrir **Jouer → Nouvelle
partie**.
- **À voir** : trois tuiles seulement, **Conquête, Invasion, Bac à sable**, avec la Conquête surlignée. Aucun trou à la
  place de Rival.
- **Journal** : `Rival : mode Rival masqué (Actif = faux).`
- **Échec** : la tuile Rival encore là, une tuile vide, ou aucune tuile surlignée.
- Critères liés : **C3**, **C4**, **P5**.

**E2. Presets de la Conquête, Rival masqué.** Choisir Conquête sur ViperPass.
- **À voir** : les quatre presets d'origine, sans doublon.
- Critère lié : **C9**.

**E3. Recharger `rival-menu-A`, `Actif` toujours faux.**
- **À voir** : la partie se charge, et **le Rival continue** (attaques, réparations). `Actif` ne règle que le menu.
- **Journal** : `Rival : état rechargé (…)`.
- **Échec** : une partie qui refuse de se charger, ou un Rival figé.
- Critères liés : **C14**, **P5**.

**E4. Remettre `Actif` à vrai.** Revenir au menu principal, F1 → cocher `Actif`, puis rouvrir le menu des modes.
- **À voir** : la tuile Rival revient juste après Conquête, avec sa vignette, et seule la Conquête est surlignée.
- **Journal** : `Rival : mode Rival ajouté (3 presets), après Conquête, solo uniquement.`, une seconde fois.
- **Échec** : la tuile absente, en double, ou surlignée en même temps que la Conquête.
- Critères liés : **C3**, **P1**.

### F. Plugin retiré (15 min)

**F1. Retirer la DLL.** Quitter le jeu. Copier `LogOutput.log` vers `csr_debug\rival-menu-1.log`. **Déplacer** `BepInEx\plugins\CastleStoryRework.Rival.dll`
vers `BepInEx\csr_debug\` (ne pas la supprimer), puis relancer le jeu.
- **À voir** :
  - le menu des modes a **trois tuiles** (Conquête, Invasion, Bac à sable), sans tuile Rival ;
  - le dossier `work\Castle Story\Info\Lua\Gamemodes\` ne contient **aucun** dossier `rival`.
- **Journal** : aucune ligne `Castle Story Rework - Rival`.
- Critères liés : **C2**, **P5**.

**F2. Recharger `rival-menu-A` sans le plugin.**
- **À voir** :
  - la partie se charge comme une **Conquête**, sans erreur ni écran bloqué ;
  - le château rival est là mais **ne fait plus rien** : pas d'attaque, pas de réparation ;
  - les Corruptrons attaquent normalement.
- **Échec** : un chargement impossible, une fenêtre d'erreur, ou une partie figée.
- **Ne pas sauvegarder** cette partie (pour garder `rival-menu-A` intacte). Si elle est sauvegardée, utiliser un autre
  nom.
- Critère lié : **C15**, et **P5** (« les sauvegardes Rival existantes restent chargeables »).

**F3. Remettre la DLL.** Quitter, copier `LogOutput.log` vers `csr_debug\rival-menu-2.log`, remettre la DLL dans
`plugins\`, relancer le jeu, puis recharger `rival-menu-A`.
- **À voir** : le Rival reprend (attaques, réparation).
- **Journal** : `Rival : état rechargé (…)`.
- Critère lié : **C16**.

**F4. Ancienne sauvegarde Rival 0.1.0.** Si une sauvegarde de la partie du 16/12 existe, la charger.
- **À voir** : le Rival est repris.
- **Journal** : `Rival : état rechargé`.
- Cette sauvegarde garde « réparation coupée » (voir `protocole-rival.md`) : une base non reposée **n'est pas** un échec
  ici.
- Critère lié : **C17**.

**F5. Vignette de repli (facultatif).** Quitter le jeu. Renommer `Info\Lua\Gamemodes\conquest\intro.png` en
`intro.png.test`, relancer le jeu, ouvrir le menu des modes.
- **À voir** : la tuile Rival montre l'image **de la Conquête**, sans vide.
- **Journal** : `Rival : image de la Conquête absente (…), vignette de la Conquête utilisée.`
- **Remettre le nom `intro.png` aussitôt après**, jeu fermé.
- Critère lié : **C8**.

### G. Multijoueur (15 min ; C18 demande un second PC)

**G1. Créer un salon.** Menu principal → **Multijoueur** → **Créer une partie** (hôte), plugin installé et `Actif`
coché.
- **À voir** :
  - la liste des modes du salon **ne contient pas** Rival ;
  - les presets de la Conquête en multijoueur (COOP…, Versus, PVE) n'ont aucun preset Rival.
- **Échec** : Rival ou un preset Rival dans le salon.
- Critères liés : **C18**, **C19**.

**G2. Charger `rival-menu-A` dans un salon multijoueur**, si le jeu permet de charger une sauvegarde en tant qu'hôte.
- **À voir** : la partie se charge comme une Conquête. Le château rival est inerte : pas d'attaque, pas de recrutement.
- **Journal** : **une seule** ligne `Rival : partie multijoueur, le Rival ne fait rien (mode solo uniquement).` pour
  cette partie. Compter avec Grep. La ligne doit revenir une fois, et une fois seulement, si on recharge la même
  sauvegarde dans un nouveau salon.
- **Échec** :
  - la ligne absente, ou répétée plusieurs fois dans la même partie ;
  - un Rival qui attaque en multijoueur ;
  - `Rival : départ` ou `base posée` en multijoueur.
- **Ne pas sauvegarder.**
- Critères liés : **C19**, **P4**.

**G3. Invité sans le plugin (second PC).** L'hôte, avec le plugin, lance une **Conquête** multijoueur. Un invité
**sans** le plugin Rival la rejoint.
- **À voir** : une Conquête d'origine chez les deux joueurs, sans erreur de connexion ni désynchronisation.
- **Journal** de l'hôte : aucune ligne `Rival : faction` ni `Rival : départ`.
- Sans second PC : marquer **Non vérifiable**.
- Critère lié : **C18**.

## À me rapporter

- Les copies `csr_debug\rival-menu-1.log`, `rival-menu-2.log`, … et le `LogOutput.log` de la dernière session.
- `BepInEx\CastleStoryRework_freezes.csv`, si un freeze est survenu dans le menu.
- Les captures :
  - A1 et A2 : menu des modes, Rival et Conquête sélectionnées ;
  - A4 : la vignette en gros plan ;
  - B1 et B2 : les listes de presets ;
  - E1 : le menu sans Rival ;
  - D3 : la liste des sauvegardes.
- Pour chaque étape : **OK**, **Échec** ou **Pas fait**, avec l'heure et une phrase sur ce qui s'est passé.
- Les impressions :
  - la tuile Rival se fond-elle dans le menu ?
  - la vignette est-elle lisible et cohérente avec les autres ?
  - la place est-elle suffisante pour quatre tuiles ?
  - la description est-elle claire ?

## Grille de correspondance

| Critère | Étapes |
|---|---|
| C1 Rival juste après Conquête | A1 |
| C2 Plugin retiré : rien au menu ni sur le disque | F1 (et l'état initial vérifié le 18/12) |
| C3 `Actif` faux puis vrai | E1, E4 |
| C4 Lignes `Patch OK` et « ajouté (3 presets) » / « masqué » | Lancement, E1, E4 |
| C5 Présentation identique | A2 |
| C6 Titre | A3, A5 |
| C7 Description | A3, A5 |
| C8 Vignette et repli | A4, F5 |
| C9 Presets sans doublon | B1, B2, E2 |
| C10 Cartes et « (Non supporté) » | B3 |
| C11 Partie Rival et difficultés | D1, D2, D6 |
| C12 Conquête sans Rival | C1 |
| C13 Écrans de victoire et de défaite | D5 |
| C14 Sauvegarde et rechargement avec le plugin | D3, D4, E3 |
| C15 Rechargement sans le plugin | F2 |
| C16 Réinstallation | F3 |
| C17 Ancienne sauvegarde 0.1.0 | F4 |
| C18 Multijoueur | G1, G3 |
| C19 Solo uniquement | A3, G1, G2 |
| P1 Surlignage et animations | A1, A2, E4 |
| P2 Sauvegardes, cartes et plans | B4 |
| P3 Vignette rougie et diagonale, ligne de journal | A4 |
| P4 Ligne « multijoueur » une seule fois | G2 |
| P5 `Actif` faux, plugin retiré, sauvegardes chargeables | E1, E3, F1, F2 |
| P6 Conquête sans Rival | C1 |

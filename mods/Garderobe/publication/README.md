# Castle Story Rework — Wardrobe

*English below · [Français plus bas](#français)*

**⚠ REQUIRES the [CastleStoryRework_SmarterBricktrons](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/) plugin: install it first, without it this mod does not load.**

Personalize your Bricktrons in **Castle Story v1.8.8** with items **earned by playing**. Everything comes from the
game's own files (the Halloween 2016 hats shipped with the game, the game's bags and scarf); the game
files on disk are not modified. **Cosmetic only**: no item changes a Bricktron's skills. Part of Castle Story Rework:
**requires the *CastleStoryRework_SmarterBricktrons* plugin** (0.43.1 or later).

![A Bricktron wearing the cowboy hat / Un Bricktron coiffé du chapeau de cowboy](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/wardrobe-chapeau-cowboy.jpg)

## Earning points
Points are kept on your machine and shared by all your games. Each game mode has its own points:
- **Invasion points**: each Corruptron wave repelled gives 40.
- **Conquest points**: the first capture of each crystal in a game gives 40 (starting crystals and crystals taken back
  do not count); a victory gives 300, once per game, if there was at least one opponent at the start.
- In both modes, also: each block finished by your Bricktrons (1 point, up to 300 per in-game day), resources dropped
  in your stockpiles (1 point per 5 units, up to 200 per day) and each dawn reached (10), counted for the mode of the
  game.
- Sandbox, Grab the Gems and the other modes give nothing by default (setting `PointsAutresModes`); the map editor,
  the tutorial and the credits island never do.
- A small banner at the top of the screen shows your gains (at most one every 10 s; gains add up).

## Tiers
**Two paths of five tiers**, each paid with the points of its mode: 800, 2,000, 4,000, 7,000 and 12,000 by default.
Each tier is a full outfit, a hat, a colour and an accessory:

| Tier | Invasion (monsters) | Conquest (adventurers) |
|---|---|---|
| 1 | Vampire hair, red, bat candy bag | Cowboy hat, brown, pouch |
| 2 | Frankenstein head, green, cat candy bag | Clown wig, pink, bag |
| 3 | Werewolf head, grey, spiderweb candy bag | Pirate hat, black, satchel |
| 4 | Giant eye, blue, eyes candy bag | Witch hat, purple, backpack |
| 5 | Pumpkin, orange, cauldron candy bag | Alien head, cyan, scarf |

Rival points are already counted in Rival games; their outfits will come later.

## The Wardrobe window
- One tab per mode (Invasion, Conquest; a Rival tab only if you have Rival points or the Rival plugin), with its points,
  its five tiers, a picture of each item, and the **Unlock** button of the next tier (click again within 5 s to
  confirm).
- Open it with the **"Wardrobe" button** of the left column, on the **title screen** and in the **Escape menu** (just
  before "Quit", or just before "Back" in a submenu), or from the **gear menu** of the HUD. Escape or "Close" closes it.
- The game pauses while it is open (single player only).

## Dressing a Bricktron (action wheel)
- Select **one** of your Bricktrons and hold right-click on it: the wheel has a **"Wardrobe"** button.
- Previous / next hat, tint, bag (unlocked items only), "apply to all", "remove all", "remove all (everyone)" (all your
  Bricktrons, click again within 8 s to confirm; points and tiers are kept), and "unlock the next tier" of the path of
  the current game's mode (greyed out, with "N more points needed", while points are missing).
- A hat is hidden while the Bricktron wears a helmet or a profession hat, a bag while its slot is used (a quiver, for
  instance); the banner says so when you choose it.
- Appearances are saved next to each save, in `csr_garderobe.json`; the game save itself is not changed.

## Upgrading from an earlier 0.1.x
Your points are given back once, sorted by mode, and every tier must be bought again. Outfits already worn are hidden,
not erased: they come back as soon as their tier is bought back.

## Limits of this first version
- The wheel closes after each click: reopen it to keep changing.
- On reload, appearances are given back to your Bricktrons by position: a Bricktron that moved a lot since the save
  may lose its look.

## Installation
- **Want every mod at once?** The [Complete Pack](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/) installs all the published Castle Story Rework mods, with BepInEx, in one go.
- **Mod manager** (r2modman, Gale, Thunderstore Mod Manager): install *CastleStoryRework_Wardrobe*; the Smarter Bricktrons plugin and BepInEx are installed with it.
- **Manual**: install [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) and the
  *CastleStoryRework_SmarterBricktrons* plugin (0.43.1 or later) first, then extract the zip in the game folder (the
  DLL goes to `BepInEx\plugins\`).
- Without the Smarter Bricktrons plugin, BepInEx does not load this plugin and says so in `BepInEx\LogOutput.log`.

## Settings
`BepInEx\config\fr.kiwisavage.castlestoryrework.garderobe.cfg` (text file, edit it with the game closed), or **F1** in game
with [BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager). Setting names are in
French, all in the section `[Garde-robe]`; every setting is described on the
[wiki](https://github.com/KiwiSavage/CastleStoryRework/wiki/Settings-Garderobe).

| Setting | Default | Effect |
|---|---|---|
| `Activer` | on | Turns the whole mod on or off. |
| `PointsVagueInvasion` / `PointsCristalConquete` / `PointsVictoireConquete` | 40 / 40 / 300 | Points per wave, per crystal, per victory. |
| `PointsParBloc` / `RessourcesParPoint` / `PointsParJour` | 1 / 5 / 10 | Points per block, units of resources per point, points per dawn. |
| `PlafondBlocs` / `PlafondRessources` | 300 / 200 | Daily caps of block and resource points (0 = no cap). |
| `PointsAutresModes` | Aucun | Points earned in sandbox and other modes: `Aucun` (none), `Invasion` or `Conquête`. |
| `ReserveCommune` | off | One counter for both paths. |
| `PrixMode1` … `PrixMode5` | 800 … 12,000 | Price of each tier. |
| `BandeauGains` | on | Banner of gains. |
| `ApparencesAuHasard` | off | Random look (among unlocked items) for new Bricktrons. |
| `BoutonEcranTitre` / `BoutonEnPartie` | on | "Wardrobe" button on the title screen / in game (Escape and gear menus). |
| `PauseFenetre` / `ConfirmerDeblocage` / `MiniaturesRendues` | on | Pause while the window is open, second click to unlock, 3D pictures of the items (off = simple silhouettes). |
| `RemettreAZero` | | Tick twice within 10 s: resets points and tiers on this machine. |
| `RetirerToutesTenues` | | Tick twice within 10 s, in game: removes the outfits of all your Bricktrons. |
| `ToutDebloquer` | off | For testing: everything counts as unlocked while ticked; points are not touched. |
| `JournalDetaille` | off | Writes each gain to the BepInEx log. |

Points and unlocked tiers are in `BepInEx\config\castlestoryrework.garderobe.points-modes.json` (the old
`…garderobe.points.json` is left untouched).

## Compatibility
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_SmarterBricktrons* 0.43.1 or later. Works with the
  other Castle Story Rework plugins.
- **Multiplayer**: appearances are only visible on your own screen (other players see the usual Bricktrons, with or
  without the mod). Each player who has the mod earns their own points. The host must have version 0.1.3 or later too: without
  it, players who join only earn points for dawns, crystals and Conquest victories. The window never pauses a multiplayer game.
- **Saves**: without this plugin, a save loads as usual and Bricktrons have their original look; `csr_garderobe.json`
  is simply ignored.

## Reporting a bug
In game, press **Ctrl+F12** right after the problem, compress the folder that opens (`BepInEx\rapports\<date>`) and open
an issue: https://github.com/KiwiSavage/CastleStoryRework/issues

## License
MIT for the plugin code. Castle Story, its files and assets belong to their owners (Sauropod Studio);
this package contains none of them.

---

## Français

**⚠ NÉCESSITE le plugin [CastleStoryRework_SmarterBricktrons](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/) : installez-le d'abord, sans lui ce mod ne se charge pas.**

Personnalisez vos Bricktrons dans **Castle Story v1.8.8** avec des objets **gagnés en jouant**. Tout vient des fichiers
du jeu (chapeaux d'Halloween 2016 livrés avec le jeu, sacs et écharpe du jeu) ; les fichiers du jeu
sur le disque ne sont pas modifiés. **Purement visuel** : aucun objet ne change les capacités d'un Bricktron. Fait partie
de Castle Story Rework : **nécessite le plugin *CastleStoryRework_SmarterBricktrons*** (0.43.1 ou plus récent).

### Gagner des points
Les points sont gardés sur votre machine et communs à toutes vos parties. Chaque mode de jeu a les siens :
- **Points d'Invasion** : chaque vague de Corruptrons repoussée rapporte 40.
- **Points de Conquête** : la première prise de chaque cristal dans une partie rapporte 40 (les cristaux de départ et
  les cristaux repris ne comptent pas) ; une victoire rapporte 300, une fois par partie, s'il y avait au moins un
  adversaire au début.
- Dans les deux modes, en plus : chaque bloc terminé par vos Bricktrons (1 point, 300 au plus par jour de jeu), les
  ressources déposées dans vos stocks (1 point pour 5 unités, 200 au plus par jour) et chaque aube atteinte (10),
  comptés pour le mode de la partie.
- Le bac à sable, Grab the Gems et les autres modes ne rapportent rien par défaut (réglage `PointsAutresModes`) ;
  l'éditeur de cartes, le tutoriel et l'île des crédits jamais.
- Un petit bandeau en haut de l'écran montre vos gains (au plus un toutes les 10 s ; les gains se cumulent).

### Paliers
**Deux voies de cinq paliers**, chacune payée avec les points de son mode : 800, 2 000, 4 000, 7 000 et 12 000 par
défaut. Chaque palier est une tenue complète, un chapeau, une teinte et un accessoire :

| Palier | Invasion (monstres) | Conquête (aventuriers) |
|---|---|---|
| 1 | Coiffe de vampire, rouge, sac de bonbons chauves-souris | Chapeau de cowboy, brun, bourse |
| 2 | Tête de Frankenstein, vert, sac de bonbons chat | Perruque de clown, rose, sac |
| 3 | Tête de loup-garou, gris, sac de bonbons toile d'araignée | Chapeau de pirate, noir, besace |
| 4 | Œil géant, bleu, sac de bonbons yeux | Chapeau de sorcière, violet, sac à dos |
| 5 | Citrouille, orange, sac de bonbons chaudron | Tête d'extraterrestre, cyan, écharpe |

Les points de Rival sont déjà comptés dans les parties Rival ; leurs tenues viendront plus tard.

### La fenêtre de la garde-robe
- Un onglet par mode (Invasion, Conquête ; un onglet Rival seulement si vous avez des points de Rival ou le plugin
  Rival), avec ses points, ses cinq paliers, une image de chaque objet et le bouton **Débloquer** du palier suivant
  (cliquer encore dans les 5 s pour confirmer).
- Elle s'ouvre avec le **bouton « Garde-robe »** de la colonne de gauche, à l'**écran titre** et dans le **menu
  Échap** (juste avant « Quitter », ou juste avant « Retour » dans un sous-menu), ou depuis le **menu de la roue
  dentée** du HUD. Échap ou « Fermer » la ferme.
- La partie est en pause tant qu'elle est ouverte (en solo seulement).

### Habiller un Bricktron (roue d'actions)
- Sélectionnez **un seul** de vos Bricktrons et maintenez le clic droit sur lui : la roue a un bouton **« Garde-robe »**.
- Chapeau précédent / suivant, teinte, sac (objets débloqués seulement), « à tous », « tout retirer », « tout retirer
  (tous) » (tous vos Bricktrons, cliquer encore dans les 8 s pour confirmer ; points et paliers gardés), et « débloquer
  le palier suivant » de la voie du mode de la partie (grisé, avec « Il manque N points », tant que les points manquent).
- Un chapeau est caché quand le Bricktron porte un casque ou un chapeau de métier, un sac quand sa place est prise (par
  un carquois, par exemple) ; le bandeau le signale quand vous le choisissez.
- Les apparences sont sauvées à côté de chaque sauvegarde, dans `csr_garderobe.json` ; la sauvegarde du jeu n'est pas
  modifiée.

### Mise à jour depuis une 0.1.x
Vos points sont rendus une fois, rangés par mode, et tous les paliers sont à racheter. Les tenues déjà portées sont
cachées, pas effacées : elles reviennent dès le rachat de leur palier.

### Limites de cette première version
- La roue se ferme après chaque clic : la rouvrir pour continuer.
- Au rechargement, les apparences sont rendues à vos Bricktrons selon leur position : un Bricktron qui a beaucoup bougé
  depuis la sauvegarde peut perdre la sienne.

### Installation
- **Tous les mods d'un coup ?** Le [Complete Pack](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/) installe en une fois tous les mods Castle Story Rework publiés, avec BepInEx.
- **Gestionnaire de mods** (r2modman, Gale, Thunderstore Mod Manager) : installer *CastleStoryRework_Wardrobe* ; le plugin Smarter Bricktrons et BepInEx s'installent avec.
- **À la main** : installer d'abord [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) et le plugin
  *CastleStoryRework_SmarterBricktrons* (0.43.1 ou plus récent), puis extraire le zip dans le dossier du jeu (la DLL va
  dans `BepInEx\plugins\`).
- Sans le plugin Smarter Bricktrons, BepInEx ne charge pas ce plugin et l'écrit dans `BepInEx\LogOutput.log`.

### Réglages
`BepInEx\config\fr.kiwisavage.castlestoryrework.garderobe.cfg` (fichier texte, à modifier jeu fermé), ou **F1** en jeu avec
[BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager). Tous les réglages sont dans la
section `[Garde-robe]` ; chacun est décrit sur le
[wiki](https://github.com/KiwiSavage/CastleStoryRework/wiki/FR-Reglages-Garderobe).

| Réglage | Défaut | Effet |
|---|---|---|
| `Activer` | oui | Active ou coupe tout le mod. |
| `PointsVagueInvasion` / `PointsCristalConquete` / `PointsVictoireConquete` | 40 / 40 / 300 | Points par vague, par cristal, par victoire. |
| `PointsParBloc` / `RessourcesParPoint` / `PointsParJour` | 1 / 5 / 10 | Points par bloc, unités de ressources pour un point, points par aube. |
| `PlafondBlocs` / `PlafondRessources` | 300 / 200 | Plafonds par jour des points de blocs et de ressources (0 = sans plafond). |
| `PointsAutresModes` | Aucun | Points gagnés en bac à sable et dans les autres modes : `Aucun`, `Invasion` ou `Conquête`. |
| `ReserveCommune` | non | Un seul compteur pour les deux voies. |
| `PrixMode1` … `PrixMode5` | 800 … 12 000 | Prix de chaque palier. |
| `BandeauGains` | oui | Bandeau des gains. |
| `ApparencesAuHasard` | non | Apparence au hasard (parmi les objets débloqués) pour les nouveaux Bricktrons. |
| `BoutonEcranTitre` / `BoutonEnPartie` | oui | Bouton « Garde-robe » à l'écran titre / en partie (menu Échap et roue dentée). |
| `PauseFenetre` / `ConfirmerDeblocage` / `MiniaturesRendues` | oui | Pause tant que la fenêtre est ouverte, second clic pour débloquer, images 3D des objets (non = simples silhouettes). |
| `RemettreAZero` | | Cocher deux fois en 10 s : remet à zéro points et paliers sur cette machine. |
| `RetirerToutesTenues` | | Cocher deux fois en 10 s, en partie : retire les tenues de tous vos Bricktrons. |
| `ToutDebloquer` | non | Pour les essais : tout est considéré comme débloqué tant que la case est cochée ; les points ne bougent pas. |
| `JournalDetaille` | non | Écrit chaque gain au journal BepInEx. |

Les points et les paliers débloqués sont dans `BepInEx\config\castlestoryrework.garderobe.points-modes.json` (l'ancien
`…garderobe.points.json` n'est pas modifié).

### Compatibilité
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_SmarterBricktrons* 0.43.1 ou plus récent. Fonctionne
  avec les autres plugins Castle Story Rework.
- **Multijoueur** : les apparences ne se voient que sur votre écran (les autres joueurs voient les Bricktrons habituels,
  avec ou sans le mod). Chaque joueur qui a le mod gagne ses propres points. L'hôte doit aussi avoir la version
  0.1.3 ou plus récente : sans elle, les invités ne gagnent que les aubes, les cristaux et les victoires en Conquête. La
  fenêtre ne met jamais une partie multijoueur en pause.
- **Sauvegardes** : sans ce plugin, une sauvegarde se charge normalement et les Bricktrons ont leur apparence d'origine ;
  `csr_garderobe.json` est simplement ignoré.

### Signaler un bug
En jeu, appuyer sur **Ctrl+F12** juste après le problème, compresser le dossier qui s'ouvre (`BepInEx\rapports\<date>`)
et ouvrir un ticket : https://github.com/KiwiSavage/CastleStoryRework/issues

### Licence
MIT pour le code du plugin. Castle Story, ses fichiers et ses assets appartiennent à leurs ayants droit
(Sauropod Studio) ; ce paquet n'en contient aucun.

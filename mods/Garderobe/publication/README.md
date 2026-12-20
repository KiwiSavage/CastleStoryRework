# Castle Story Rework — Wardrobe

*English below · [Français plus bas](#français)*

**⚠ REQUIRES the [CastleStoryRework_SmarterBricktrons](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/) plugin: install it first, without it this mod does not load.**

Personalize your Bricktrons in **Castle Story v1.8.8** with items **earned by playing**. Everything comes from the
game's own files (the Halloween 2016 hats shipped with the game, the game's bags and scarf); the game
files on disk are not modified. **Cosmetic only**: no item changes a Bricktron's skills. Part of Castle Story Rework:
**requires the *CastleStoryRework_SmarterBricktrons* plugin** (0.42.0 or later).

## Features
- **Points by game mode**, kept on your machine and shared by all your games: **Invasion points** (each Corruptron
  wave repelled: 40) and **Conquest points** (first capture of each crystal: 40; victory against at least one opponent: 300), plus blocks finished
  by your Bricktrons, resources dropped in your stockpiles (capped per in-game day) and each dawn, counted for the mode
  of the game. Sandbox and the other modes give nothing by default (`PointsAutresModes`). Rival points: outfits to come.
- **Two paths of five tiers**, each paid with the points of its mode (800, 2,000, 4,000, 7,000, 12,000 by default).
  Each tier is a full outfit, a hat, a colour and an accessory:
  - Invasion (monsters): vampire hair, red, bat candy bag; Frankenstein head, green, cat candy bag; werewolf head,
    grey, spiderweb candy bag; giant eye, blue, eyes candy bag; pumpkin, orange, cauldron candy bag.
  - Conquest (adventurers): cowboy hat, brown, pouch; clown wig, pink, bag; pirate hat, black, satchel; witch hat,
    purple, backpack; alien head, cyan, scarf.
- **Upgrading from an earlier 0.1.x**: your points are given back once, sorted by mode, and every tier must be bought
  again. Outfits already worn are hidden, not erased: they come back as soon as their tier is bought back.
- **Wardrobe window**: one tab per mode (Invasion, Conquest; Rival when you have Rival points or the Rival plugin),
  its points and its five tiers with a picture of each item, and the "Unlock" button of the next tier
  (click again within 5 s to confirm). Open it from the **title screen** or the **Escape menu** ("Wardrobe" button of the left column, just before "Quit", or just before "Back" in a submenu),
  or from the **gear menu** of the HUD. The game pauses while it is open (single player only). Escape or "Close"
  closes it.
- **"Wardrobe" button** in the action wheel: select **one** of your Bricktrons, hold right-click on it. Previous/next
  hat, tint, bag (unlocked items only), "apply to all", "remove all", "remove all (everyone)" (all your Bricktrons, click again within
  8 s to confirm; points and tiers are kept), and "unlock the next tier" of the current game's mode.
- A hat is hidden while the Bricktron wears a helmet or a profession hat, a bag while its slot is used; the banner says
  so when you choose it.
- Appearances are saved next to each save, in `csr_garderobe.json`; the game save itself is not changed.
- Small banner at the top of the screen for gains (at most one every 10 s).
- Settings (section `[Garde-robe]`): `Activer`, `PointsParBloc`, `RessourcesParPoint`, `PointsVagueInvasion`,
  `PointsCristalConquete`, `PointsVictoireConquete`, `PointsParJour`, `PlafondBlocs`, `PlafondRessources`,
  `PointsAutresModes`, `ReserveCommune` (one counter for both paths), `PrixMode1`…`PrixMode5`,
  `BandeauGains`, `ApparencesAuHasard` (random look for new Bricktrons), `JournalDetaille`, `RemettreAZero` (tick twice
  within 10 s), `RetirerToutesTenues` (removes every outfit of your Bricktrons: tick twice within 10 s, in game only),
  `ToutDebloquer` (for testing), `BoutonEcranTitre`, `BoutonEnPartie` (window buttons), `PauseFenetre`,
  `ConfirmerDeblocage`, `MiniaturesRendues` (3D pictures or simple silhouettes).

## Limits of this first version
- **Multiplayer**: appearances are only visible on your own screen; block points are counted by the host only.
- The wheel closes after each click: reopen it to keep changing.
- On reload, appearances are given back to your Bricktrons by position: a Bricktron that moved a lot since the save
  may lose its look.

## Installation
- **Mod manager** (r2modman, Gale, Thunderstore Mod Manager): install *CastleStoryRework_Wardrobe*; the Smarter Bricktrons plugin and BepInEx are installed with it.
- **Manual**: install BepInEx 5.4.x x64 and the *CastleStoryRework_SmarterBricktrons* plugin (0.42.0 or later) first, then extract
  the zip in the game folder (the DLL goes to `BepInEx\plugins\`).
- Without the Smarter Bricktrons plugin, BepInEx does not load this plugin and says so in `BepInEx\LogOutput.log`.

## Settings
`BepInEx\config\fr.kiwisavage.castlestoryrework.garderobe.cfg` (text file, edit it with the game closed), or **F1** in game
with BepInEx.ConfigurationManager. Setting names and descriptions are in French. Points and unlocked tiers are in
`BepInEx\config\castlestoryrework.garderobe.points-modes.json` (the old `…garderobe.points.json` is left untouched).

## Compatibility
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_SmarterBricktrons* 0.42.0 or later. Works with the
  other Castle Story Rework plugins.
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
de Castle Story Rework : **nécessite le plugin *CastleStoryRework_SmarterBricktrons*** (0.42.0 ou plus récent).

### Fonctions
- Des **points par mode**, gardés sur votre machine et communs à toutes vos parties : **points d'Invasion** (chaque
  vague de Corruptrons repoussée : 40) et **points de Conquête** (première prise de chaque cristal : 40 ; victoire face à au moins un
  adversaire : 300), plus les blocs terminés par vos Bricktrons, les ressources déposées dans vos stocks (avec un plafond par jour
  de jeu) et chaque aube, comptés pour le mode de la partie. Le bac à sable et les autres modes ne rapportent rien par
  défaut (`PointsAutresModes`). Points de Rival : tenues à venir.
- **Deux voies de cinq paliers**, chacune payée avec les points de son mode (800, 2 000, 4 000, 7 000, 12 000 par
  défaut). Chaque palier est une tenue complète, un chapeau, une teinte et un accessoire :
  - Invasion (monstres) : coiffe de vampire, rouge, sac de bonbons chauves-souris ; tête de Frankenstein, vert, sac de
    bonbons chat ; tête de loup-garou, gris, sac de bonbons toile d'araignée ; œil géant, bleu, sac de bonbons yeux ;
    citrouille, orange, sac de bonbons chaudron.
  - Conquête (aventuriers) : chapeau de cowboy, brun, bourse ; perruque de clown, rose, sac ; chapeau de pirate, noir,
    besace ; chapeau de sorcière, violet, sac à dos ; tête d'extraterrestre, cyan, écharpe.
- **Mise à jour depuis une 0.1.x** : vos points sont rendus une fois, rangés par mode, et tous les paliers sont à
  racheter. Les tenues déjà portées sont cachées, pas effacées : elles reviennent dès le rachat de leur palier.
- **Fenêtre de la garde-robe** : un onglet par mode (Invasion, Conquête ; Rival si vous avez des points de Rival ou le
  plugin Rival), ses points et ses cinq paliers avec une image de chaque objet, et le bouton « Débloquer »
  du palier suivant (cliquer encore dans les 5 s pour confirmer). Elle s'ouvre depuis l'**écran titre** ou le **menu
  Échap** (bouton « Garde-robe » de la colonne de gauche, juste avant « Quitter », ou juste avant « Retour » dans un sous-menu), ou depuis le **menu de la roue
  dentée** du HUD. La partie est en pause tant qu'elle est ouverte (en solo seulement). Échap ou « Fermer » la ferme.
- **Bouton « Garde-robe »** dans la roue : sélectionnez **un seul** de vos Bricktrons et maintenez le clic droit sur lui.
  Chapeau précédent / suivant, teinte, sac (objets débloqués seulement), « à tous », « tout retirer », « tout retirer (tous) » (tous vos
  Bricktrons, cliquer encore dans les 8 s pour confirmer ; points et paliers gardés), et « débloquer le palier
  suivant » de la voie du mode de la partie.
- Un chapeau est caché quand le Bricktron porte un casque ou un chapeau de métier, un sac quand sa place est prise ; le
  bandeau le signale quand vous le choisissez.
- Les apparences sont sauvées à côté de chaque sauvegarde, dans `csr_garderobe.json` ; la sauvegarde du jeu n'est pas
  modifiée.
- Petit bandeau en haut de l'écran pour les gains (au plus un toutes les 10 s).
- Réglages (section `[Garde-robe]`) : `Activer`, `PointsParBloc`, `RessourcesParPoint`, `PointsVagueInvasion`,
  `PointsCristalConquete`, `PointsVictoireConquete`, `PointsParJour`, `PlafondBlocs`, `PlafondRessources`,
  `PointsAutresModes`, `ReserveCommune` (un seul compteur pour les deux voies), `PrixMode1`…`PrixMode5`,
  `BandeauGains`, `ApparencesAuHasard` (apparence au hasard pour les nouveaux Bricktrons), `JournalDetaille`,
  `RemettreAZero` (cocher deux fois en 10 s), `RetirerToutesTenues` (retire toutes les tenues de vos Bricktrons :
  cocher deux fois en 10 s, en partie seulement), `ToutDebloquer` (pour les essais), `BoutonEcranTitre`, `BoutonEnPartie`
  (boutons de la fenêtre), `PauseFenetre`, `ConfirmerDeblocage`, `MiniaturesRendues` (images 3D ou simples silhouettes).

### Limites de cette première version
- **Multijoueur** : les apparences ne se voient que sur votre écran ; les points de blocs ne sont comptés que par l'hôte.
- La roue se ferme après chaque clic : la rouvrir pour continuer.
- Au rechargement, les apparences sont rendues à vos Bricktrons selon leur position : un Bricktron qui a beaucoup bougé
  depuis la sauvegarde peut perdre la sienne.

### Installation
- **Gestionnaire de mods** (r2modman, Gale, Thunderstore Mod Manager) : installer *CastleStoryRework_Wardrobe* ; le plugin Smarter Bricktrons et BepInEx s'installent avec.
- **À la main** : installer d'abord BepInEx 5.4.x x64 et le plugin *CastleStoryRework_SmarterBricktrons* (0.42.0 ou plus récent),
  puis extraire le zip dans le dossier du jeu (la DLL va dans `BepInEx\plugins\`).
- Sans le plugin Smarter Bricktrons, BepInEx ne charge pas ce plugin et l'écrit dans `BepInEx\LogOutput.log`.

### Réglages
`BepInEx\config\fr.kiwisavage.castlestoryrework.garderobe.cfg` (fichier texte, à modifier jeu fermé), ou **F1** en jeu avec
BepInEx.ConfigurationManager. Les points et les paliers débloqués sont dans
`BepInEx\config\castlestoryrework.garderobe.points-modes.json` (l'ancien `…garderobe.points.json` n'est pas modifié).

### Compatibilité
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_SmarterBricktrons* 0.42.0 ou plus récent. Fonctionne
  avec les autres plugins Castle Story Rework.
- **Sauvegardes** : sans ce plugin, une sauvegarde se charge normalement et les Bricktrons ont leur apparence d'origine ;
  `csr_garderobe.json` est simplement ignoré.

### Signaler un bug
En jeu, appuyer sur **Ctrl+F12** juste après le problème, compresser le dossier qui s'ouvre (`BepInEx\rapports\<date>`)
et ouvrir un ticket : https://github.com/KiwiSavage/CastleStoryRework/issues

### Licence
MIT pour le code du plugin. Castle Story, ses fichiers et ses assets appartiennent à leurs ayants droit
(Sauropod Studio) ; ce paquet n'en contient aucun.

# Castle Story Rework — Wardrobe

*English below · [Français plus bas](#français)*

**⚠ REQUIRES the [CastleStoryRework_SmarterBricktrons](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/) plugin: install it first, without it this mod does not load.**

Personalize your Bricktrons in **Castle Story v1.8.8** with items **earned by playing**. Everything comes from the
game's own files (the Halloween 2016 hats shipped with the game, the game's bags and scarf, its name list); the game
files on disk are not modified. **Cosmetic only**: no item changes a Bricktron's skills. Part of Castle Story Rework:
**requires the *CastleStoryRework_SmarterBricktrons* plugin** (0.42.0 or later).

## Features
- **Points**, kept on your machine and shared by all your games: blocks finished by your Bricktrons, resources
  dropped in your stockpiles (capped per in-game day), each dawn, each Corruptron wave repelled (Invasion). No points
  in sandbox by default.
- **Six tiers** to unlock with these points (100, 250, 500, 1000, 2000, 3000 by default): names and hat tints; bags;
  cowboy, pirate, witch hats and clown wig; vampire, Frankenstein, werewolf and Halloween candy bags; pumpkin, giant
  eye, alien head; scarf.
- **Wardrobe window**: your points, the six tiers with a picture of each item, and the "Unlock" button of the next tier
  (click again within 5 s to confirm). Open it from the **title screen** ("Wardrobe" button under "Options"), the **gear menu** of the HUD or
  the **Escape menu** (button at the bottom). The game pauses while it is open (single player only). Escape or "Close"
  closes it.
- **"Wardrobe" button** in the action wheel: select **one** of your Bricktrons, hold right-click on it. Previous/next
  hat, tint, bag, name, "apply to all", "remove all", "remove all (everyone)" (all your Bricktrons, click again within
  8 s to confirm; points and tiers are kept), and "unlock the next tier" when you can afford it.
- A hat is hidden while the Bricktron wears a helmet or a profession hat, a bag while its slot is used; the banner says
  so when you choose it.
- Appearances are saved next to each save, in `csr_garderobe.json`; the game save itself is not changed.
- Small banner at the top of the screen for gains (at most one every 10 s).
- Settings (section `[Garde-robe]`): `Activer`, `PointsParBloc`, `RessourcesParPoint`, `PointsParVague`,
  `PointsParJour`, `PlafondBlocs`, `PlafondRessources`, `PointsBacASable`, `PrixPalier1`…`PrixPalier6`,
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
`BepInEx\config\castlestoryrework.garderobe.points.json`.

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
du jeu (chapeaux d'Halloween 2016 livrés avec le jeu, sacs et écharpe du jeu, sa liste de prénoms) ; les fichiers du jeu
sur le disque ne sont pas modifiés. **Purement visuel** : aucun objet ne change les capacités d'un Bricktron. Fait partie
de Castle Story Rework : **nécessite le plugin *CastleStoryRework_SmarterBricktrons*** (0.42.0 ou plus récent).

### Fonctions
- Des **points**, gardés sur votre machine et communs à toutes vos parties : blocs terminés par vos Bricktrons,
  ressources déposées dans vos stocks (avec un plafond par jour de jeu), chaque aube, chaque vague de Corruptrons
  repoussée (Invasion). Pas de points en bac à sable par défaut.
- **Six paliers** à débloquer avec ces points (100, 250, 500, 1000, 2000, 3000 par défaut) : prénoms et teintes de
  chapeau ; sacs ; chapeaux de cowboy, de pirate, de sorcière et perruque de clown ; vampire, Frankenstein, loup-garou ;
  citrouille, œil géant, tête d'extraterrestre ; écharpe. Les sacs de bonbons d'Halloween sont au palier 4.
- **Fenêtre de la garde-robe** : vos points, les six paliers avec une image de chaque objet, et le bouton « Débloquer »
  du palier suivant (cliquer encore dans les 5 s pour confirmer). Elle s'ouvre depuis l'**écran titre** (bouton
  « Garde-robe » sous « Options »), le **menu de la roue dentée** du HUD ou le **menu Échap** (bouton en bas). La partie est en pause tant
  qu'elle est ouverte (en solo seulement). Échap ou « Fermer » la ferme.
- **Bouton « Garde-robe »** dans la roue : sélectionnez **un seul** de vos Bricktrons et maintenez le clic droit sur lui.
  Chapeau précédent / suivant, teinte, sac, prénom, « à tous », « tout retirer », « tout retirer (tous) » (tous vos
  Bricktrons, cliquer encore dans les 8 s pour confirmer ; points et paliers gardés), et « débloquer le palier
  suivant » quand vous avez assez de points.
- Un chapeau est caché quand le Bricktron porte un casque ou un chapeau de métier, un sac quand sa place est prise ; le
  bandeau le signale quand vous le choisissez.
- Les apparences sont sauvées à côté de chaque sauvegarde, dans `csr_garderobe.json` ; la sauvegarde du jeu n'est pas
  modifiée.
- Petit bandeau en haut de l'écran pour les gains (au plus un toutes les 10 s).
- Réglages (section `[Garde-robe]`) : `Activer`, `PointsParBloc`, `RessourcesParPoint`, `PointsParVague`,
  `PointsParJour`, `PlafondBlocs`, `PlafondRessources`, `PointsBacASable`, `PrixPalier1`…`PrixPalier6`,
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
`BepInEx\config\castlestoryrework.garderobe.points.json`.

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

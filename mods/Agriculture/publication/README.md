# Castle Story Rework — Farming

*English below · [Français plus bas](#français)*

**⚠ REQUIRES the [CastleStoryRework_SmarterBricktrons](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/) plugin: install it first, without it this mod does not load.**

Renewable fibre for **Castle Story v1.8.8**: fields your builders sow, that grow and are harvested again and again. The
field is created at runtime from the game's own assets, without modifying the game files. Part of Castle Story Rework:
**requires the *CastleStoryRework_SmarterBricktrons* plugin** (0.42.0 or later).

## Features
- **Field** (Structures menu, next to the loom): draw it like blocks, on **grass or dirt under the open sky** (no plant,
  tree or rock on the plot, no block above it; red otherwise: harvest wild plants first). Builders bring **one fibre** per plot: the plot is sown with a small plant,
  no block is placed.
- The plant **grows** through the game's plant sizes and is ripe in about **8 minutes** (half as fast on desert and
  winter maps). With the **Weather** plugin, rain and storms make it grow faster (×1.5) and snow stops it.
- **Harvest** with the game's harvest zone (plants): only ripe plants of a field are taken, **2 fibres** each. The plot
  is then sown again (a new Field plan, one more fibre to bring), even if the plant was broken before it was ripe
  (no fibre then).
- Wild plants are unchanged: they never grow back.
- Settings (section `[Agriculture]`): `Actif`, `DureePousse` (seconds to ripeness), `IntervallePousse`, `CoutGraine`
  (fibres per plot), `RecolteChamp` (fibres per ripe plant), `Resemer`, `BonusPluie` (rain multiplier, 0 = ignore the
  weather), `MaxCasesSemees` (most sown plots on the map, 0 = unlimited).

## Installation
- **Mod manager** (r2modman, Gale, Thunderstore Mod Manager): install *CastleStoryRework_Farming*; the Smarter Bricktrons plugin and BepInEx are installed with it.
- **Manual**: install BepInEx 5.4.x x64 and the *CastleStoryRework_SmarterBricktrons* plugin (0.42.0 or later) first, then extract
  the zip in the game folder (the DLL goes to `BepInEx\plugins\`).
- Without the Smarter Bricktrons plugin, BepInEx does not load this plugin and says so in `BepInEx\LogOutput.log`.

## Settings
`BepInEx\config\fr.kiwisavage.castlestoryrework.agriculture.cfg` (text file, edit it with the game closed), or **F1** in game
with BepInEx.ConfigurationManager. Setting names and descriptions are in French. `Actif` and `CoutGraine` apply at the
next game start.

## Compatibility
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_SmarterBricktrons* 0.42.0 or later. *Weather* is optional.
- **Multiplayer**: every player must have the same plugins and versions. The host decides growth, harvest and sowing.
- **Saves**: sown plots are kept in `csr_agriculture.json` next to the map save. Without this plugin, the plants stay as
  ordinary (frozen) plants; remove the Field plans that are not sown yet before uninstalling. Back up
  `Castle Story\Info\Saves` before uninstalling.

## Reporting a bug
In game, press **Ctrl+F12** right after the problem, compress the folder that opens (`BepInEx\rapports\<date>`) and open
an issue: https://github.com/KiwiSavage/CastleStoryRework/issues

## License
MIT for the plugin code. Castle Story, its files and assets belong to their owners (Sauropod Studio);
this package contains none of them.

---

## Français

**⚠ NÉCESSITE le plugin [CastleStoryRework_SmarterBricktrons](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/) : installez-le d'abord, sans lui ce mod ne se charge pas.**

De la fibre renouvelable pour **Castle Story v1.8.8** : des champs que vos bâtisseurs sèment, qui poussent et se
récoltent encore et encore. Le champ est créé au lancement à partir des assets du jeu, sans modifier les fichiers du jeu.
Fait partie de Castle Story Rework : **nécessite le plugin *CastleStoryRework_SmarterBricktrons*** (0.42.0 ou plus récent).

### Fonctions
- **Champ** (menu Structures, à côté du métier à tisser) : se trace comme des blocs, sur **de l'herbe ou de la terre à
  ciel ouvert** (ni plante, ni arbre, ni rocher sur la case, ni bloc au-dessus ;
  rouge sinon : récoltez d'abord les plantes sauvages). Les bâtisseurs apportent **une fibre** par case :
  la case est semée d'une petite plante, aucun bloc n'est posé.
- La plante **pousse** en passant par les tailles de plante du jeu et est mûre en **8 minutes** environ (deux fois moins
  vite sur les cartes de désert et d'hiver). Avec le plugin **Weather**, la pluie et l'orage la font pousser plus vite
  (×1,5) et la neige l'arrête.
- **Récolte** avec la zone de récolte du jeu (plantes) : seules les plantes mûres d'un champ sont prises, **2 fibres**
  chacune. La case est ensuite resemée (un nouveau plan Champ, une fibre de plus à apporter), même si la plante a été cassée
  avant maturité (sans fibre dans ce cas).
- Les plantes sauvages ne changent pas : elles ne repoussent jamais.
- Réglages (section `[Agriculture]`) : `Actif`, `DureePousse` (secondes jusqu'à maturité), `IntervallePousse`,
  `CoutGraine` (fibres par case), `RecolteChamp` (fibres par plante mûre), `Resemer`, `BonusPluie` (multiplicateur sous
  la pluie, 0 = ignorer la météo), `MaxCasesSemees` (cases semées au plus sur la carte, 0 = illimité).

### Installation
- **Gestionnaire de mods** (r2modman, Gale, Thunderstore Mod Manager) : installer *CastleStoryRework_Farming* ; le plugin Smarter Bricktrons et BepInEx s'installent avec.
- **À la main** : installer d'abord BepInEx 5.4.x x64 et le plugin *CastleStoryRework_SmarterBricktrons* (0.42.0 ou plus récent),
  puis extraire le zip dans le dossier du jeu (la DLL va dans `BepInEx\plugins\`).
- Sans le plugin Smarter Bricktrons, BepInEx ne charge pas ce plugin et l'écrit dans `BepInEx\LogOutput.log`.

### Réglages
`BepInEx\config\fr.kiwisavage.castlestoryrework.agriculture.cfg` (fichier texte, à modifier jeu fermé), ou **F1** en jeu avec
BepInEx.ConfigurationManager. `Actif` et `CoutGraine` s'appliquent au prochain démarrage du jeu.

### Compatibilité
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_SmarterBricktrons* 0.42.0 ou plus récent. *Weather* est facultatif.
- **Multijoueur** : tous les joueurs doivent avoir les mêmes plugins dans les mêmes versions. L'hôte décide de la pousse,
  de la récolte et du semis.
- **Sauvegardes** : les cases semées sont gardées dans `csr_agriculture.json`, à côté de la sauvegarde de la carte. Sans
  ce plugin, les plantes restent des plantes ordinaires (figées) ; supprimez les plans Champ pas encore semés avant de
  désinstaller. Sauvegardez `Castle Story\Info\Saves` avant de désinstaller.

### Signaler un bug
En jeu, appuyer sur **Ctrl+F12** juste après le problème, compresser le dossier qui s'ouvre (`BepInEx\rapports\<date>`)
et ouvrir un ticket : https://github.com/KiwiSavage/CastleStoryRework/issues

### Licence
MIT pour le code du plugin. Castle Story, ses fichiers et ses assets appartiennent à leurs ayants droit
(Sauropod Studio) ; ce paquet n'en contient aucun.

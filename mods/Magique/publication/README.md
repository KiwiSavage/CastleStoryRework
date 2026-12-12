# Castle Story Rework — Magique

*English below · [Français plus bas](#français)*

Blue magic crystals for **Castle Story v1.8.8**, created at runtime from the game's own assets, without modifying the
game files. Part of Castle Story Rework: **requires the *CastleStoryRework_AI* plugin** (0.41.0 or later).
Until AI 0.40.1, this content was inside the AI plugin. Without this plugin, the game has no blue crystal at all.

## Features
- **Blue crystal veins** deep underground (planned by the studio, disabled in the game), also dropped by the stronger
  (purple) enemies.
- Quarries and tunnels can **keep or leave** the blue crystal; a blue-crystal button in the storage filters.
- The **magic furnace** purifies blue crystals (4 for 1 purified crystal by default).
- **Teleport portals**, built with purified crystals and stone blocks.
- **Glowing pallets** that hold blue or purified crystals.

## Installation
- **Mod manager** (r2modman, Gale, Thunderstore Mod Manager): install *CastleStoryRework_Magique*; the AI plugin and BepInEx are installed with it.
- **Manual**: install BepInEx 5.4.x x64 and the *CastleStoryRework_AI* plugin (0.41.0 or later) first, then extract
  the zip in the game folder (the DLL goes to `BepInEx\plugins\`).
- Without the AI plugin, BepInEx does not load this plugin and says so in `BepInEx\LogOutput.log`.

## Settings
`BepInEx\config\fr.ben.castlestoryrework.magique.cfg` (text file, edit it with the game closed), or **F1** in game with
BepInEx.ConfigurationManager. On first launch, the settings you had changed in the AI plugin's file
(`fr.ben.castlestoryrework.ai.cfg`, before 0.41.0) are copied once; the log lists them (`Migration : …`).
Setting names and descriptions are in French. The AI plugin setting *Fichiers du jeu (en memoire) / Actives* also
applies to this plugin.

## Compatibility
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_AI* 0.41.0 or later.
- **Multiplayer**: every player must have the same plugins and versions.
- **Saves**: a save that contains blue or purified crystals, a magic furnace or portals needs this plugin. Back up `Castle Story\Info\Saves` before uninstalling.

## Reporting a bug
In game, press **Ctrl+F12** right after the problem, compress the folder that opens (`BepInEx\rapports\<date>`) and open
an issue: https://github.com/KiwiSavage/CastleStoryRework/issues

## License
MIT for the plugin code. Castle Story, its files and assets belong to their owners (Sauropod Studio);
this package contains none of them.

---

## Français

Cristaux magiques bleus pour **Castle Story v1.8.8**, créés au lancement à partir des assets du jeu, sans modifier les
fichiers du jeu. Fait partie de Castle Story Rework : **nécessite le plugin *CastleStoryRework_AI*** (0.41.0 ou plus
récent). Jusqu'à l'IA 0.40.1, ce contenu était dans le plugin IA. Sans ce plugin, le jeu n'a aucun cristal bleu.

### Fonctions
- **Filons de cristal bleu** en profondeur (prévus par le studio, désactivés dans le jeu), lâchés aussi par les ennemis
  les plus forts (violets).
- Les carrières et tunnels peuvent **garder ou laisser** le cristal bleu ; bouton du cristal bleu dans les filtres du stockage.
- La **fournaise magique** purifie les cristaux bleus (4 pour 1 cristal purifié par défaut).
- **Portails de téléportation**, construits avec des cristaux purifiés et des blocs de pierre.
- **Palettes lumineuses** quand elles contiennent du cristal bleu ou purifié.

### Installation
- **Gestionnaire de mods** (r2modman, Gale, Thunderstore Mod Manager) : installer *CastleStoryRework_Magique* ; le plugin IA et BepInEx s'installent avec.
- **À la main** : installer d'abord BepInEx 5.4.x x64 et le plugin *CastleStoryRework_AI* (0.41.0 ou plus récent),
  puis extraire le zip dans le dossier du jeu (la DLL va dans `BepInEx\plugins\`).
- Sans le plugin IA, BepInEx ne charge pas ce plugin et l'écrit dans `BepInEx\LogOutput.log`.

### Réglages
`BepInEx\config\fr.ben.castlestoryrework.magique.cfg` (fichier texte, à modifier jeu fermé), ou **F1** en jeu avec
BepInEx.ConfigurationManager. Au premier lancement, les réglages que vous aviez modifiés dans le fichier de l'IA
(`fr.ben.castlestoryrework.ai.cfg`, avant 0.41.0) sont repris une fois ; le journal les liste (`Migration : …`).
Le réglage de l'IA *Fichiers du jeu (en memoire) / Actives* s'applique aussi à ce plugin.

### Compatibilité
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_AI* 0.41.0 ou plus récent.
- **Multijoueur** : tous les joueurs doivent avoir les mêmes plugins dans les mêmes versions.
- **Sauvegardes** : une partie qui contient du cristal bleu ou purifié, une fournaise magique ou des portails a besoin de ce plugin. Sauvegardez `Castle Story\Info\Saves` avant de désinstaller.

### Signaler un bug
En jeu, appuyer sur **Ctrl+F12** juste après le problème, compresser le dossier qui s'ouvre (`BepInEx\rapports\<date>`)
et ouvrir un ticket : https://github.com/KiwiSavage/CastleStoryRework/issues

### Licence
MIT pour le code du plugin. Castle Story, ses fichiers et ses assets appartiennent à leurs ayants droit
(Sauropod Studio) ; ce paquet n'en contient aucun.

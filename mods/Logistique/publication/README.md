# Castle Story Rework — Logistique

*English below · [Français plus bas](#français)*

**⚠ REQUIRES the [CastleStoryRework_AI](https://www.nexusmods.com/castlestory/mods/5) plugin: install it first, without it this mod does not load.**

Ladders and wheelbarrows for **Castle Story v1.8.8**, created at runtime from the game's own assets, without
modifying the game files. Part of Castle Story Rework: **requires the *CastleStoryRework_AI* plugin** (0.41.3 or later).
Until AI 0.40.1, this content was inside the AI plugin.

![Stacked ladders up a quarry wall / Échelles empilées contre la paroi d'une carrière](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/logistics-echelle.jpg)

![Two wheelbarrows parked by the tool racks / Deux brouettes garées près des râteliers](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/logistics-brouettes.jpg)

## Features
- **Ladders** and half-ladders (Structures menu, against a wall): Bricktrons climb them, even while carrying materials,
  faster than a wall; ladders stack and are used by path finding.
- **Wheelbarrows** with their shed (*AbriBrouettes* blueprint): a Bricktron pushing one carries more, slower, parks it next
  to the storage and unloads it load by load. Wheelbarrows are never pushed up stairs. **Ctrl + left click** on a wheelbarrow to have it moved (host only).

## Installation
- **Mod manager** (r2modman, Gale, Thunderstore Mod Manager): install *CastleStoryRework_Logistique*; the AI plugin and BepInEx are installed with it.
- **Manual**: install BepInEx 5.4.x x64 and the *CastleStoryRework_AI* plugin (0.41.3 or later) first, then extract
  the zip in the game folder (the DLL goes to `BepInEx\plugins\`).
- Without the AI plugin, BepInEx does not load this plugin and says so in `BepInEx\LogOutput.log`.

## Settings
`BepInEx\config\fr.kiwisavage.castlestoryrework.logistique.cfg` (text file, edit it with the game closed), or **F1** in game with
BepInEx.ConfigurationManager. On first launch, the settings you had changed in the AI plugin's file
(before 0.41.0) are copied once; the log lists them (`Migration : …`).
Setting names and descriptions are in French. The AI plugin setting *Fichiers du jeu (en memoire) / Actives* also
applies to this plugin.

## Compatibility
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_AI* 0.41.3 or later.
- **Multiplayer**: every player must have the same plugins and versions. Moving a wheelbarrow (Ctrl + left click) is host only.
- **Saves**: a save that contains ladders or wheelbarrows needs this plugin. Back up `Castle Story\Info\Saves` before uninstalling.

## Reporting a bug
In game, press **Ctrl+F12** right after the problem, compress the folder that opens (`BepInEx\rapports\<date>`) and open
an issue: https://github.com/KiwiSavage/CastleStoryRework/issues

## License
MIT for the plugin code. Castle Story, its files and assets belong to their owners (Sauropod Studio);
this package contains none of them.

---

## Français

**⚠ NÉCESSITE le plugin [CastleStoryRework_AI](https://www.nexusmods.com/castlestory/mods/5) : installez-le d'abord, sans lui ce mod ne se charge pas.**

Échelles et brouettes pour **Castle Story v1.8.8**, créées au lancement à partir des assets du jeu, sans modifier les
fichiers du jeu. Fait partie de Castle Story Rework : **nécessite le plugin *CastleStoryRework_AI*** (0.41.3 ou plus
récent). Jusqu'à l'IA 0.40.1, ce contenu était dans le plugin IA.

### Fonctions
- **Échelles** et demi-échelles (menu Structures, contre un mur) : les Bricktrons y grimpent, même chargés, plus vite
  que sur un mur ; on peut les empiler et le calcul des chemins les utilise.
- **Brouettes** et leur abri (plan *AbriBrouettes*) : un Bricktron qui pousse une brouette porte plus, plus lentement,
  la gare près du stockage et la vide charge par charge. Les brouettes ne montent jamais les escaliers. **Ctrl + clic gauche** sur une brouette pour la faire déplacer (hôte seulement).

### Installation
- **Gestionnaire de mods** (r2modman, Gale, Thunderstore Mod Manager) : installer *CastleStoryRework_Logistique* ; le plugin IA et BepInEx s'installent avec.
- **À la main** : installer d'abord BepInEx 5.4.x x64 et le plugin *CastleStoryRework_AI* (0.41.3 ou plus récent),
  puis extraire le zip dans le dossier du jeu (la DLL va dans `BepInEx\plugins\`).
- Sans le plugin IA, BepInEx ne charge pas ce plugin et l'écrit dans `BepInEx\LogOutput.log`.

### Réglages
`BepInEx\config\fr.kiwisavage.castlestoryrework.logistique.cfg` (fichier texte, à modifier jeu fermé), ou **F1** en jeu avec
BepInEx.ConfigurationManager. Au premier lancement, les réglages que vous aviez modifiés dans le fichier de l'IA
(avant 0.41.0) sont repris une fois ; le journal les liste (`Migration : …`).
Le réglage de l'IA *Fichiers du jeu (en memoire) / Actives* s'applique aussi à ce plugin.

### Compatibilité
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_AI* 0.41.3 ou plus récent.
- **Multijoueur** : tous les joueurs doivent avoir les mêmes plugins dans les mêmes versions. Le déplacement d'une brouette (Ctrl + clic gauche) ne se fait que chez l'hôte.
- **Sauvegardes** : une partie qui contient des échelles ou des brouettes a besoin de ce plugin. Sauvegardez `Castle Story\Info\Saves` avant de désinstaller.

### Signaler un bug
En jeu, appuyer sur **Ctrl+F12** juste après le problème, compresser le dossier qui s'ouvre (`BepInEx\rapports\<date>`)
et ouvrir un ticket : https://github.com/KiwiSavage/CastleStoryRework/issues

### Licence
MIT pour le code du plugin. Castle Story, ses fichiers et ses assets appartiennent à leurs ayants droit
(Sauropod Studio) ; ce paquet n'en contient aucun.

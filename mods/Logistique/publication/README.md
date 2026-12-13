# Castle Story Rework — Logistique

*English below · [Français plus bas](#français)*

**⚠ REQUIRES the [CastleStoryRework_AI](https://www.nexusmods.com/castlestory/mods/5) plugin: install it first, without it this mod does not load.**

Ladders and wheelbarrows for **Castle Story v1.8.8**, created at runtime from the game's own assets, without
modifying the game files. Part of Castle Story Rework: **requires the *CastleStoryRework_AI* plugin** (0.41.2 or later).
Until AI 0.40.1, this content was inside the AI plugin.

## Features
- **Ladders** and half-ladders (Structures menu, against a wall): Bricktrons climb them, even while carrying materials,
  faster than a wall; ladders stack and are used by path finding.
- **Wheelbarrows** with their shed (*AbriBrouettes* blueprint): a Bricktron pushing one carries more, slower, parks it next
  to the storage and unloads it load by load. Wheelbarrows are never pushed up stairs. **Ctrl + left click** on a wheelbarrow to have it moved (host only).
  The wheelbarrow's wheel menu adds three orders (host only): **Wait until full** / **Empty when idle** (it only leaves to
  unload when full; not saved), **Leave here** (parks it on the spot, which becomes its return point) and **Empty**.
  Settings `[Brouette] OrdresRoue` (shows these orders) and `AttendrePleineParDefaut` (mode of new wheelbarrows).

## Installation
- **Mod manager** (r2modman, Gale, Thunderstore Mod Manager): install *CastleStoryRework_Logistique*; the AI plugin and BepInEx are installed with it.
- **Manual**: install BepInEx 5.4.x x64 and the *CastleStoryRework_AI* plugin (0.41.2 or later) first, then extract
  the zip in the game folder (the DLL goes to `BepInEx\plugins\`).
- Without the AI plugin, BepInEx does not load this plugin and says so in `BepInEx\LogOutput.log`.

## Settings
`BepInEx\config\fr.ben.castlestoryrework.logistique.cfg` (text file, edit it with the game closed), or **F1** in game with
BepInEx.ConfigurationManager. On first launch, the settings you had changed in the AI plugin's file
(`fr.ben.castlestoryrework.ai.cfg`, before 0.41.0) are copied once; the log lists them (`Migration : …`).
Setting names and descriptions are in French. The AI plugin setting *Fichiers du jeu (en memoire) / Actives* also
applies to this plugin.

## Compatibility
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_AI* 0.41.2 or later.
- **Multiplayer**: every player must have the same plugins and versions. Moving a wheelbarrow (Ctrl + left click) and its wheel orders are host only.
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
fichiers du jeu. Fait partie de Castle Story Rework : **nécessite le plugin *CastleStoryRework_AI*** (0.41.2 ou plus
récent). Jusqu'à l'IA 0.40.1, ce contenu était dans le plugin IA.

### Fonctions
- **Échelles** et demi-échelles (menu Structures, contre un mur) : les Bricktrons y grimpent, même chargés, plus vite
  que sur un mur ; on peut les empiler et le calcul des chemins les utilise.
- **Brouettes** et leur abri (plan *AbriBrouettes*) : un Bricktron qui pousse une brouette porte plus, plus lentement,
  la gare près du stockage et la vide charge par charge. Les brouettes ne montent jamais les escaliers. **Ctrl + clic gauche** sur une brouette pour la faire déplacer (hôte seulement).
  La roue de la brouette ajoute trois ordres (hôte seulement) : **Attendre qu'elle soit pleine** / **Vider dès que
  possible** (elle ne part vider que pleine ; non sauvegardé), **Laisser ici** (la pose sur place, qui devient son point
  de retour) et **Vider**. Réglages `[Brouette] OrdresRoue` (affiche ces ordres) et `AttendrePleineParDefaut` (mode des brouettes).

### Installation
- **Gestionnaire de mods** (r2modman, Gale, Thunderstore Mod Manager) : installer *CastleStoryRework_Logistique* ; le plugin IA et BepInEx s'installent avec.
- **À la main** : installer d'abord BepInEx 5.4.x x64 et le plugin *CastleStoryRework_AI* (0.41.2 ou plus récent),
  puis extraire le zip dans le dossier du jeu (la DLL va dans `BepInEx\plugins\`).
- Sans le plugin IA, BepInEx ne charge pas ce plugin et l'écrit dans `BepInEx\LogOutput.log`.

### Réglages
`BepInEx\config\fr.ben.castlestoryrework.logistique.cfg` (fichier texte, à modifier jeu fermé), ou **F1** en jeu avec
BepInEx.ConfigurationManager. Au premier lancement, les réglages que vous aviez modifiés dans le fichier de l'IA
(`fr.ben.castlestoryrework.ai.cfg`, avant 0.41.0) sont repris une fois ; le journal les liste (`Migration : …`).
Le réglage de l'IA *Fichiers du jeu (en memoire) / Actives* s'applique aussi à ce plugin.

### Compatibilité
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_AI* 0.41.2 ou plus récent.
- **Multijoueur** : tous les joueurs doivent avoir les mêmes plugins dans les mêmes versions. Le déplacement d'une brouette (Ctrl + clic gauche) et ses ordres de roue ne se font que chez l'hôte.
- **Sauvegardes** : une partie qui contient des échelles ou des brouettes a besoin de ce plugin. Sauvegardez `Castle Story\Info\Saves` avant de désinstaller.

### Signaler un bug
En jeu, appuyer sur **Ctrl+F12** juste après le problème, compresser le dossier qui s'ouvre (`BepInEx\rapports\<date>`)
et ouvrir un ticket : https://github.com/KiwiSavage/CastleStoryRework/issues

### Licence
MIT pour le code du plugin. Castle Story, ses fichiers et ses assets appartiennent à leurs ayants droit
(Sauropod Studio) ; ce paquet n'en contient aucun.

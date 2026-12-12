# Castle Story Rework — AI

*English below · [Français plus bas](#français)*

Unofficial rework of **Castle Story v1.8.8** (Sauropod Studio, abandoned since 2019).
This BepInEx plugin fixes the Bricktrons' AI and adds new buildings and items, **without modifying the game files**:
every change is applied in memory when the game starts.

## Features

**Smarter Bricktrons**
- Idle Bricktrons that failed to reach a target try again after a few seconds instead of standing still forever.
- Tasks are picked by score (distance, access, priority) instead of "first in the list"; workers spread over the
  construction sites; builders keep working near the block they just placed.
- High / Medium / Low priorities really matter (×10). Keypad **+** / **−** change the priority of the selected task.
- The map of reachable areas is refreshed after every change instead of every ~6.7 s.
- Stuck Bricktrons are detected: **F7** moves the camera to the next one. (**F9** writes carrying capacities to the log, for diagnostics.)
- Faster path finding, fewer zigzags and stops, stuck units pushed back onto the floor.
- Demolition refunds the blocks; Bricktrons deliver what they already carry and only pick up what is needed.
- Weapon racks are filled and grouped; soldiers target their attackers; repairs over the whole map.
- New construction site for every build order, readable names in the task list, game speeds up to ×4.

**New content** (created at runtime from the game's own assets)
- **Ladders** and half-ladders, climbable and stackable.
- **Wheelbarrows** with their shed: carry more, slower, emptied into storage. Ctrl + left click on one to have it moved (host only).
- **Blue magic crystals**: crystal veins underground, the **magic furnace** purifies them.
- **Teleport portals** built with purified crystals and stone blocks.
- Glowing pallets, 20 saved blueprints instead of 16, blue-crystal button in the build menu.

## Installation
- **Mod manager** (r2modman, Gale, Thunderstore Mod Manager): install *CastleStoryRework_AI*, BepInEx is installed with it.
- **Manual**: install [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) next to `Castle Story.exe`,
  run the game once, then extract the zip in the game folder (the DLL goes to `BepInEx\plugins\`). Remove any older `CastleStoryRework.*.dll` copied directly into `BepInEx\plugins\`.
- `steam_appid.txt` is not needed in the Steam game folder: start the game from Steam (or from your mod manager).
  Only for a copy of the game **outside** the Steam folder: create `steam_appid.txt` containing `227860` next to
  `Castle Story.exe`, otherwise the game starts without Steam (no Workshop, no multiplayer).

## Settings
All settings are in `BepInEx\config\fr.ben.castlestoryrework.ai.cfg` (text file, edit it with the game closed).
With [BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager) installed, press **F1**
in game. Each setting describes the original game value; 0 or −1 usually means "disabled / original behaviour".
Setting names and descriptions are in French.

## Compatibility
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**. The plugin warns in the log if the version differs.
- **Multiplayer**: every player must have the same version of the mod. Some features only run on the host.
- **Saves**: saves that contain ladders, wheelbarrows, crystals, the magic furnace or portals need the mod.
  Back up your saves (`Castle Story\Info\Saves`) before uninstalling. The plugin also copies its blueprint into
  `Info\Blueprints\` on first launch; this folder stays if you uninstall.
- **Known conflicts**: other mods that change the same game Lua files (task list, build menu, speed buttons) — the
  log says `Patch Lua ÉCHEC` for each file it could not change. Do not keep an older copy of the game patched with
  `Appliquer-Patchs.ps1` *and* a different version of this mod.

## Reporting a bug
1. In game, right after the problem, press **Ctrl+F12** (left or right Ctrl): a folder `BepInEx\rapports\<date>` opens with the logs and settings.
2. Compress it (right click > Compress) and open an issue: https://github.com/KiwiSavage/CastleStoryRework/issues
   (one place for all platforms). Describe what you did, what you expected and what happened.

## License
MIT for the plugin code. Castle Story, its files and assets belong to their owners (Sauropod Studio);
this package contains none of them.

---

## Français

Reprise non officielle de **Castle Story v1.8.8** (Sauropod Studio, abandonné depuis 2019).
Ce plugin BepInEx corrige l'IA des Bricktrons et ajoute des constructions et des objets, **sans modifier les fichiers du jeu** :
toutes les modifications sont appliquées en mémoire au lancement.

### Fonctions

**Des Bricktrons plus malins**
- Un Bricktron inactif qui n'a pas pu atteindre sa cible réessaie au bout de quelques secondes au lieu de rester planté.
- Les tâches sont choisies selon un score (distance, accès, priorité) et non plus « la première de la liste » ; les
  ouvriers se répartissent sur les chantiers et continuent près du bloc qu'ils viennent de poser.
- Les priorités Haute / Moyenne / Basse comptent vraiment (×10). **+** et **−** du pavé numérique changent la priorité
  de la tâche sélectionnée.
- La carte des zones accessibles est recalculée après chaque changement, au lieu de toutes les ~6,7 s.
- Les Bricktrons bloqués sont repérés : **F7** déplace la caméra vers le suivant. (**F9** écrit les capacités de port dans le journal, pour le diagnostic.)
- Calcul des chemins plus rapide, moins de zigzags et d'arrêts, Bricktrons coincés remis au sol.
- Démolition remboursée ; les Bricktrons livrent ce qu'ils portent et ne ramassent que le nécessaire.
- Râteliers remplis et regroupés ; soldats qui ciblent leurs attaquants ; réparation sur toute la carte.
- Un nouveau chantier à chaque construction, noms lisibles dans la liste des tâches, vitesses jusqu'à ×4.

**Nouveau contenu** (créé au lancement à partir des assets du jeu)
- **Échelles** et demi-échelles, qu'on peut grimper et empiler.
- **Brouettes** et leur abri : on porte plus, plus lentement, et on vide dans le stockage. Ctrl + clic gauche sur une brouette pour la faire déplacer (hôte seulement).
- **Cristaux magiques bleus** : filons sous terre, purifiés par la **fournaise magique**.
- **Portails de téléportation**, construits avec des cristaux purifiés et des blocs de pierre.
- Palettes lumineuses, 20 plans sauvegardés au lieu de 16, bouton du cristal bleu dans le menu de construction.

### Installation
- **Gestionnaire de mods** (r2modman, Gale, Thunderstore Mod Manager) : installer *CastleStoryRework_AI*, BepInEx s'installe avec.
- **À la main** : installer [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) à côté de
  `Castle Story.exe`, lancer le jeu une fois, puis extraire le zip dans le dossier du jeu (la DLL va dans `BepInEx\plugins\`). Supprimer une ancienne `CastleStoryRework.*.dll` copiée directement dans `BepInEx\plugins\`.
- `steam_appid.txt` n'est pas nécessaire dans le dossier Steam du jeu : lancer le jeu depuis Steam (ou depuis le
  gestionnaire de mods). Seulement pour une copie du jeu **hors** du dossier Steam : créer `steam_appid.txt` contenant
  `227860` à côté de `Castle Story.exe`, sinon le jeu démarre sans Steam (ni Workshop, ni multijoueur).

### Réglages
Tous les réglages sont dans `BepInEx\config\fr.ben.castlestoryrework.ai.cfg` (fichier texte, à modifier jeu fermé).
Avec [BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager) installé : **F1** en jeu.
Chaque réglage indique la valeur du jeu d'origine ; 0 ou −1 veut en général dire « désactivé / comportement d'origine ».

### Compatibilité
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**. Le plugin prévient dans le journal si la version diffère.
- **Multijoueur** : tous les joueurs doivent avoir la même version du mod. Certaines fonctions ne tournent que chez l'hôte.
- **Sauvegardes** : une partie qui contient des échelles, brouettes, cristaux, une fournaise magique ou des portails a
  besoin du mod. Sauvegardez `Castle Story\Info\Saves` avant de désinstaller. Le plugin copie aussi son plan dans
  `Info\Blueprints\` au premier lancement ; ce dossier reste après une désinstallation.
- **Conflits connus** : les autres mods qui modifient les mêmes fichiers Lua du jeu (liste des tâches, menu de
  construction, boutons de vitesse) — le journal affiche `Patch Lua ÉCHEC` pour chaque fichier non modifié. Ne pas
  mélanger une copie du jeu patchée avec `Appliquer-Patchs.ps1` et une autre version de ce mod.

### Signaler un bug
1. En jeu, juste après le problème, appuyer sur **Ctrl+F12** (Ctrl gauche ou droit) : un dossier `BepInEx\rapports\<date>` s'ouvre, avec les
   journaux et les réglages.
2. Le compresser (clic droit > Compresser) et ouvrir un ticket : https://github.com/KiwiSavage/CastleStoryRework/issues
   (un seul endroit pour toutes les plateformes). Dire ce que vous avez fait, ce que vous attendiez et ce qui s'est passé.

### Licence
MIT pour le code du plugin. Castle Story, ses fichiers et ses assets appartiennent à leurs ayants droit
(Sauropod Studio) ; ce paquet n'en contient aucun.

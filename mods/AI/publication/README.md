# Castle Story Rework — Smarter Bricktrons

*English below · [Français plus bas](#français)*

> **Renamed in 0.42.0:** formerly *CastleStoryRework_AI*. Settings and saves are kept. Mod manager: uninstall the old *CastleStoryRework_AI* package and install *CastleStoryRework_SmarterBricktrons*.
> Manual install: delete the old `CastleStoryRework.AI.dll`.

Unofficial rework of **Castle Story v1.8.8** (Sauropod Studio, abandoned since 2019).
This BepInEx plugin fixes the Bricktrons' AI, **without modifying the game files**: every change is applied in memory
when the game starts. It is also the base of the two content plugins:
- *CastleStoryRework_Logistics*: ladders and wheelbarrows;
- *CastleStoryRework_Arcane*: blue magic crystals, magic furnace, teleport portals.

On its own, this plugin adds no new building or item: the game content stays the original one.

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

- 20 saved blueprints instead of 16.

Ladders, wheelbarrows, crystals, the magic furnace and portals moved to the Logistics and Arcane plugins in 0.41.0.
Their settings are copied once from this plugin's old settings file when they are first started.

## Installation
- **Want every mod at once?** The [Complete Pack](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/) installs all the published Castle Story Rework mods, with BepInEx, in one go.
- **Mod manager** (r2modman, Gale, Thunderstore Mod Manager): install *CastleStoryRework_SmarterBricktrons*, BepInEx is installed with it. A small BepInEx patcher shipped with the mod repairs by itself the BepInEx setting that kept the mods from loading with these managers.
- **Manual**: install [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) next to `Castle Story.exe`,
  run the game once, then extract the zip in the game folder (the DLLs go to `BepInEx\plugins\` and `BepInEx\patchers\`). Remove any older `CastleStoryRework.*.dll` copied directly into `BepInEx\plugins\`.
- `steam_appid.txt` is not needed in the Steam game folder: start the game from Steam (or from your mod manager).
  Only for a copy of the game **outside** the Steam folder: create `steam_appid.txt` containing `227860` next to
  `Castle Story.exe`, otherwise the game starts without Steam (no Workshop, no multiplayer).

## Settings
All settings are in `BepInEx\config\fr.kiwisavage.castlestoryrework.ai.cfg` (text file, edit it with the game closed).
With the menu *CastleStoryRework_ConfigurationManager* (or [BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager)) installed, press **F1**
in game. Each setting describes the original game value; 0 or −1 usually means "disabled / original behaviour".
Setting names and descriptions are in French.
Since 0.41.0 the ladder, wheelbarrow and crystal settings are in `fr.kiwisavage.castlestoryrework.logistique.cfg` and
`fr.kiwisavage.castlestoryrework.magique.cfg` (copied automatically the first time those plugins start). The old `[Echelle]`
and `[Cristaux]` sections stay in `fr.kiwisavage.castlestoryrework.ai.cfg` but no longer do anything.

## Compatibility
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**. The plugin warns in the log if the version differs.
- **Multiplayer**: every player must have the same version of the mod. Some features only run on the host.
- **Saves**: saves that contain ladders, wheelbarrows, crystals, the magic furnace or portals need the Logistics
  or Arcane plugin (since 0.41.0). Back up your saves (`Castle Story\Info\Saves`) before uninstalling.
  If this plugin is updated alone, the log warns: without Logistics, the ladders and wheelbarrows of your saves
  will not be loaded; without Arcane, the crystals, magic furnace and portals will not be loaded. Install them too.
- **Known conflicts**: other mods that change the same game Lua files (task list, build menu, speed buttons) — the
  log says `Patch Lua ÉCHEC` for each file it could not change. Do not keep an older copy of the game patched with
  `Appliquer-Patchs.ps1` *and* a different version of this mod.

## Reporting a bug
1. In game, right after the problem, press **Ctrl+F12** (left or right Ctrl): a folder `BepInEx\rapports\<date>` opens with the logs and settings.
2. Compress it (right click > Compress) and open an issue: https://github.com/KiwiSavage/CastleStoryRework/issues
   (one place for all platforms). Describe what you did, what you expected and what happened.
3. For freezes or slowdowns, you may be asked to install the troubleshooting tool *CastleStoryRework_Diagnostics* for one
   game, then to send a new report. You do not need it otherwise.

## License
MIT for the plugin code. Castle Story, its files and assets belong to their owners (Sauropod Studio);
this package contains none of them.

---

## Français

> **Renommé en 0.42.0 :** anciennement *CastleStoryRework_AI*. Réglages et sauvegardes sont gardés. Gestionnaire de mods : désinstallez l'ancien
> paquet *CastleStoryRework_AI* et installez *CastleStoryRework_SmarterBricktrons*. Installation à la main : supprimez l'ancienne `CastleStoryRework.AI.dll`.

Reprise non officielle de **Castle Story v1.8.8** (Sauropod Studio, abandonné depuis 2019).
Ce plugin BepInEx corrige l'IA des Bricktrons, **sans modifier les fichiers du jeu** : toutes les modifications sont
appliquées en mémoire au lancement. C'est aussi la base des deux plugins de contenu :
- *CastleStoryRework_Logistics* : échelles et brouettes ;
- *CastleStoryRework_Arcane* : cristaux magiques bleus, fournaise magique, portails de téléportation.

Seul, ce plugin n'ajoute ni construction ni objet : le contenu du jeu reste celui d'origine.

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

- 20 plans sauvegardés au lieu de 16.

Les échelles, brouettes, cristaux, la fournaise magique et les portails sont passés dans les plugins Logistics et
Arcane en 0.41.0. Leurs réglages sont repris une fois de l'ancien fichier de réglages de ce plugin à leur premier lancement.

### Installation
- **Tous les mods d'un coup ?** Le [Complete Pack](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/) installe en une fois tous les mods Castle Story Rework publiés, avec BepInEx.
- **Gestionnaire de mods** (r2modman, Gale, Thunderstore Mod Manager) : installer *CastleStoryRework_SmarterBricktrons*, BepInEx s'installe avec. Un petit patcher BepInEx livré avec le mod corrige tout seul le réglage de BepInEx qui empêchait les mods de se charger avec ces gestionnaires.
- **À la main** : installer [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) à côté de
  `Castle Story.exe`, lancer le jeu une fois, puis extraire le zip dans le dossier du jeu (les DLL vont dans `BepInEx\plugins\` et `BepInEx\patchers\`). Supprimer une ancienne `CastleStoryRework.*.dll` copiée directement dans `BepInEx\plugins\`.
- `steam_appid.txt` n'est pas nécessaire dans le dossier Steam du jeu : lancer le jeu depuis Steam (ou depuis le
  gestionnaire de mods). Seulement pour une copie du jeu **hors** du dossier Steam : créer `steam_appid.txt` contenant
  `227860` à côté de `Castle Story.exe`, sinon le jeu démarre sans Steam (ni Workshop, ni multijoueur).

### Réglages
Tous les réglages sont dans `BepInEx\config\fr.kiwisavage.castlestoryrework.ai.cfg` (fichier texte, à modifier jeu fermé).
Avec le menu *CastleStoryRework_ConfigurationManager* (ou [BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager)) installé : **F1** en jeu.
Chaque réglage indique la valeur du jeu d'origine ; 0 ou −1 veut en général dire « désactivé / comportement d'origine ».
Depuis 0.41.0, les réglages des échelles, brouettes et cristaux sont dans `fr.kiwisavage.castlestoryrework.logistique.cfg` et
`fr.kiwisavage.castlestoryrework.magique.cfg` (repris automatiquement au premier lancement de ces plugins). Les anciennes
sections `[Echelle]` et `[Cristaux]` restent dans `fr.kiwisavage.castlestoryrework.ai.cfg` mais n'ont plus d'effet.

### Compatibilité
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**. Le plugin prévient dans le journal si la version diffère.
- **Multijoueur** : tous les joueurs doivent avoir la même version du mod. Certaines fonctions ne tournent que chez l'hôte.
- **Sauvegardes** : une partie qui contient des échelles, brouettes, cristaux, une fournaise magique ou des portails a
  besoin du plugin Logistics ou Arcane (depuis 0.41.0). Sauvegardez `Castle Story\Info\Saves` avant de désinstaller.
  Si ce plugin est mis à jour seul, le journal prévient : sans Logistics, les échelles et brouettes de vos sauvegardes
  ne seront pas chargées ; sans Arcane, les cristaux, la fournaise magique et les portails ne seront pas chargés.
  Installez-les aussi.
- **Conflits connus** : les autres mods qui modifient les mêmes fichiers Lua du jeu (liste des tâches, menu de
  construction, boutons de vitesse) — le journal affiche `Patch Lua ÉCHEC` pour chaque fichier non modifié. Ne pas
  mélanger une copie du jeu patchée avec `Appliquer-Patchs.ps1` et une autre version de ce mod.

### Signaler un bug
1. En jeu, juste après le problème, appuyer sur **Ctrl+F12** (Ctrl gauche ou droit) : un dossier `BepInEx\rapports\<date>` s'ouvre, avec les
   journaux et les réglages.
2. Le compresser (clic droit > Compresser) et ouvrir un ticket : https://github.com/KiwiSavage/CastleStoryRework/issues
   (un seul endroit pour toutes les plateformes). Dire ce que vous avez fait, ce que vous attendiez et ce qui s'est passé.
3. Pour un gel ou une lenteur, on pourra vous demander d'installer l'outil de dépannage *CastleStoryRework_Diagnostics* le
   temps d'une partie, puis d'envoyer un nouveau rapport. Inutile sinon.

### Licence
MIT pour le code du plugin. Castle Story, ses fichiers et ses assets appartiennent à leurs ayants droit
(Sauropod Studio) ; ce paquet n'en contient aucun.

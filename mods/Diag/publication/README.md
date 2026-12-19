# Castle Story Rework — Diagnostics

*English below · [Français plus bas](#français)*

> **Renamed in 0.15.0:** formerly *CastleStoryRework_Diag*. Settings and saves are kept. Mod manager: uninstall the old *CastleStoryRework_Diag* package and install *CastleStoryRework_Diagnostics*.
> Manual install: delete the old `CastleStoryRework.Diag.dll`.

Diagnostic plugin for **Castle Story v1.8.8** (BepInEx 5). It does not change the game (except the optional experimental Lua cleanup): it measures it.
Install it **only to help track down a freeze or a bug**, then remove it: the measurements cost a little performance.

## Features
- Detects long frames (freezes) and writes what happened during them to `BepInEx\CastleStoryRework_freezes.csv`.
- Times suspect game functions (terrain, AI, meshes), Lua calls, menu building and loading steps.
- Memory reading every 2 s during the first 5 minutes, then every 30 s.
- **F10**: on-screen panel (FPS, frame time, memory, freezes). **F11**: size of the game's big tables (to the CSV).
- **F8**: object count by type (can take up to 60 s). Experimental Lua heap cleanup: no key by default.
- All keys can be changed in the `[Touches]` section of the settings. Detailed menu timing is off by default
  (`DetailConstructionMenus`), as is the trace of the Structures/Blocks build menus (`SuiviPanneauxConstruction`).

## Installation
- **Mod manager**: install *CastleStoryRework_Diagnostics*.
- **Manual**: install [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases), run the game once, then
  extract the zip in the game folder. Remove any older `CastleStoryRework.*.dll` copied directly into `BepInEx\plugins\`.

## Settings
`BepInEx\config\fr.kiwisavage.castlestoryrework.diag.cfg` (freeze threshold, slow-call threshold, keys), or **F1** with
[BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager).

## Compatibility
**Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**. Nothing changes in the network or in saves.

## Reporting a bug
Play until the problem happens, then press **Ctrl+F12** (left or right Ctrl): a folder `BepInEx\rapports\<date>` opens with the logs, the
freeze CSV and the settings. Compress it and attach it to an issue: https://github.com/KiwiSavage/CastleStoryRework/issues

## License
MIT. Castle Story and its files belong to their owners (Sauropod Studio); this package contains none of them.

---

## Français

> **Renommé en 0.15.0 :** anciennement *CastleStoryRework_Diag*. Réglages et sauvegardes sont gardés. Gestionnaire de mods : désinstallez l'ancien
> paquet *CastleStoryRework_Diag* et installez *CastleStoryRework_Diagnostics*. Installation à la main : supprimez l'ancienne `CastleStoryRework.Diag.dll`.

Plugin de diagnostic pour **Castle Story v1.8.8** (BepInEx 5). Il ne change pas le jeu (sauf le nettoyage Lua expérimental, facultatif) : il le mesure.
À installer **seulement pour aider à trouver un gel ou un bug**, puis à retirer : les mesures coûtent un peu de performances.

### Fonctions
- Repère les images trop longues (gels) et note ce qui s'est passé dans `BepInEx\CastleStoryRework_freezes.csv`.
- Chronomètre les fonctions suspectes du jeu (terrain, IA, maillages), les appels Lua, la construction des menus et
  les étapes du chargement.
- Relevé mémoire toutes les 2 s pendant les 5 premières minutes, puis toutes les 30 s.
- **F10** : panneau à l'écran (images/s, temps d'image, mémoire, gels). **F11** : taille des grosses tables du jeu (dans le CSV).
- **F8** : comptage des objets par type (jusqu'à 60 s de calcul). Nettoyage expérimental de la réserve Lua : aucune touche par défaut.
- Toutes les touches se règlent dans la section `[Touches]` des réglages. Le chronométrage détaillé des menus est
  coupé par défaut (`DetailConstructionMenus`), comme le suivi des menus de construction Structures/Blocs
  (`SuiviPanneauxConstruction`).

### Installation
- **Gestionnaire de mods** : installer *CastleStoryRework_Diagnostics*.
- **À la main** : installer [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases), lancer le jeu une
  fois, puis extraire le zip dans le dossier du jeu. Supprimer une ancienne `CastleStoryRework.*.dll` copiée directement dans `BepInEx\plugins\`.

### Réglages
`BepInEx\config\fr.kiwisavage.castlestoryrework.diag.cfg` (seuil de gel, seuil d'appel lent, touches), ou **F1** avec
[BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager).

### Compatibilité
**Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**. Rien ne change sur le réseau ni dans les sauvegardes.

### Signaler un bug
Jouer jusqu'au problème, puis **Ctrl+F12** (Ctrl gauche ou droit) : un dossier `BepInEx\rapports\<date>` s'ouvre avec les journaux, le CSV
des gels et les réglages. Le compresser et le joindre à un ticket : https://github.com/KiwiSavage/CastleStoryRework/issues

### Licence
MIT. Castle Story et ses fichiers appartiennent à leurs ayants droit (Sauropod Studio) ; ce paquet n'en contient aucun.

# Castle Story Rework — Performance

*English below · [Français plus bas](#français)*

> **Renamed in 0.10.0:** formerly *CastleStoryRework_Perf*. Settings and saves are kept. Mod manager: uninstall the old *CastleStoryRework_Perf* package and install *CastleStoryRework_Performance*.
> Manual install: delete the old `CastleStoryRework.Perf.dll`.

Performance plugin for **Castle Story v1.8.8** (BepInEx 5). It changes **nothing in the gameplay** and can be used
alone or with the other Castle Story Rework mods.

## Features
- **Growable Lua heap**: the game reserves a fixed array of 10.5 million Lua values (~200 MB) that the garbage
  collector scans on every pass. It is replaced by a small array that grows automatically long before it is full.
- **Dead Lua references cleanup**: every Lua function and table keeps a weak reference that is never removed
  (over a million after a long game); dead ones are removed regularly.
- **Memory**: the managed heap is sized from your RAM at startup, to avoid long garbage-collector freezes while loading.
- **Faster loading and menus**: menu elements are kept instead of being destroyed and recreated, created objects are
  stored faster, a useless cleanup at startup is skipped.
- **GameAnalytics disabled**: the statistics server no longer exists.
- **Smoother multiplayer for guests**: for players who join a game, units move at a steady speed instead of in small
  jerks between two positions received from the host, and the body of a unit that dies no longer falls through the
  ground. Only the joining player needs the mod for this.
- **Save thumbnail**: smaller screenshot when saving (640 px wide by default).

## Installation
- **Want every mod at once?** The [Complete Pack](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/) installs all the published Castle Story Rework mods, with BepInEx, in one go.
- **Mod manager** (r2modman, Gale, Thunderstore Mod Manager): install *CastleStoryRework_Performance*.
- **Manual**: install [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) next to `Castle Story.exe`,
  run the game once, then extract the zip in the game folder. Remove any older `CastleStoryRework.*.dll` copied directly into `BepInEx\plugins\`.

## Settings
`BepInEx\config\fr.kiwisavage.castlestoryrework.perf.cfg`, or **F1** in game with
[BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager). Every feature can be turned
off. Setting names are in French; −1 means "automatic".

## Compatibility
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**.
- **Multiplayer**: no network change; players do not need the same mods.
- **Saves**: nothing is stored in saves; uninstalling is safe.

## Reporting a bug
Press **Ctrl+F12** in game (left or right Ctrl): a folder `BepInEx\rapports\<date>` opens. Compress it and attach it to an issue:
https://github.com/KiwiSavage/CastleStoryRework/issues. For freezes, also install *CastleStoryRework_Diagnostics*.

## License
MIT. Castle Story and its files belong to their owners (Sauropod Studio); this package contains none of them.

---

## Français

> **Renommé en 0.10.0 :** anciennement *CastleStoryRework_Perf*. Réglages et sauvegardes sont gardés. Gestionnaire de mods : désinstallez l'ancien
> paquet *CastleStoryRework_Perf* et installez *CastleStoryRework_Performance*. Installation à la main : supprimez l'ancienne `CastleStoryRework.Perf.dll`.

Plugin de performances pour **Castle Story v1.8.8** (BepInEx 5). Il ne change **rien au gameplay** et s'utilise seul
ou avec les autres mods Castle Story Rework.

### Fonctions
- **Réserve Lua extensible** : le jeu réserve un tableau fixe de 10,5 millions de valeurs Lua (~200 Mo), que le
  ramasse-miettes parcourt à chaque passage. Il est remplacé par un petit tableau qui s'agrandit tout seul bien avant d'être plein.
- **Nettoyage des références Lua mortes** : chaque fonction et table Lua garde une référence faible jamais retirée
  (plus d'un million après une longue partie) ; les mortes sont retirées régulièrement.
- **Mémoire** : le tas est dimensionné selon la RAM au démarrage, pour éviter les longs gels du ramasse-miettes au chargement.
- **Chargement et menus plus rapides** : les éléments des menus sont gardés au lieu d'être détruits puis recréés, les
  objets créés sont rangés plus vite, un nettoyage inutile au démarrage est sauté.
- **GameAnalytics coupé** : le serveur de statistiques n'existe plus.
- **Multijoueur plus fluide chez l'invité** : chez les joueurs qui rejoignent une partie, les unités avancent à vitesse
  constante au lieu d'avancer par à-coups entre deux positions reçues de l'hôte, et le corps d'une unité tuée ne passe
  plus à travers le sol. Seul l'invité a besoin du mod pour cela.
- **Miniature de sauvegarde** : capture plus petite à l'enregistrement (640 px de large par défaut).

### Installation
- **Tous les mods d'un coup ?** Le [Complete Pack](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/) installe en une fois tous les mods Castle Story Rework publiés, avec BepInEx.
- **Gestionnaire de mods** (r2modman, Gale, Thunderstore Mod Manager) : installer *CastleStoryRework_Performance*.
- **À la main** : installer [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) à côté de
  `Castle Story.exe`, lancer le jeu une fois, puis extraire le zip dans le dossier du jeu. Supprimer une ancienne `CastleStoryRework.*.dll` copiée directement dans `BepInEx\plugins\`.

### Réglages
`BepInEx\config\fr.kiwisavage.castlestoryrework.perf.cfg`, ou **F1** en jeu avec
[BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager). Chaque fonction peut être
désactivée ; −1 veut dire « automatique ».

### Compatibilité
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**.
- **Multijoueur** : rien ne change sur le réseau ; les joueurs n'ont pas besoin des mêmes mods.
- **Sauvegardes** : rien n'est enregistré dans les parties ; on peut désinstaller sans risque.

### Signaler un bug
**Ctrl+F12** en jeu (Ctrl gauche ou droit) : un dossier `BepInEx\rapports\<date>` s'ouvre. Le compresser et le joindre à un ticket :
https://github.com/KiwiSavage/CastleStoryRework/issues. Pour les gels, installer aussi *CastleStoryRework_Diagnostics*.

### Licence
MIT. Castle Story et ses fichiers appartiennent à leurs ayants droit (Sauropod Studio) ; ce paquet n'en contient aucun.

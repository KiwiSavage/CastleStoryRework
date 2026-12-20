[[English|Complete-Pack]] · **Français**

# Complete Pack

![Castle Story Rework – Complete Pack](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/pack-banniere.jpg)

Tous les mods Castle Story Rework publiés en une seule installation. Les mods restent publiés séparément : le pack les
regroupe, il ne les modifie pas.

Téléchargements : [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/) ·
[Nexus Mods](https://www.nexusmods.com/castlestory/mods/11) ·
[Releases](https://github.com/KiwiSavage/CastleStoryRework/releases)

## Contenu
- [[Smarter Bricktrons|FR-Mod-IA]] — des Bricktrons plus malins (requis par les mods de contenu) ;
- [[Logistics|FR-Mod-Logistique]] — échelles, brouettes, trousses d'outils améliorées ;
- [[Arcane|FR-Mod-Magique]] — cristaux bleus, fournaise magique, portails, mage bâtisseur ;
- [[Weather|FR-Mod-Meteo]] — pluie, orage, neige, brouillard ;
- [[Performance|FR-Mod-Perf]] — moins de gels, chargements plus rapides ;
- [[Wardrobe|FR-Mod-Garderobe]] — chapeaux, teintes et sacs pour vos Bricktrons, gagnés en jouant (purement visuel) ;
- ConfigurationManager, le menu des réglages **F1** avec les noms en français — dans le zip tout-en-un seulement. Avec un gestionnaire de mods, installez vous-même BepInEx.ConfigurationManager si vous le voulez.

[[Diagnostics|FR-Mod-Diag]] est laissé de côté exprès : ne l'installer que si un rapport de bug le demande. Les mods encore en
test rejoindront le pack à leur publication (voir la [[Feuille de route|FR-Feuille-de-route]]).

## Installation
- **Gestionnaire de mods** (r2modman, Gale, Thunderstore Mod Manager) : installer *CastleStoryRework_CompletePack* ;
  chaque mod et BepInEx viennent avec. Le menu F1 ne fait pas partie du pack Thunderstore.
- **Zip tout-en-un** (Nexus Mods, GitHub Releases) : l'extraire à côté de `Castle Story.exe`. Il contient BepInEx 5,
  les mods et le menu F1. Si BepInEx est déjà installé, laisser le zip le remplacer, ou ne pas extraire
  `BepInEx\core`, `winhttp.dll` et `doorstop_config.ini`.
- Certains mods déjà installés séparément ? **Supprimer d'abord leurs anciennes DLL** (`CastleStoryRework.*.dll` dans
  `BepInEx\plugins` et ses sous-dossiers), pour qu'aucun mod ne soit chargé deux fois. Vos réglages
  (`BepInEx\config`) sont gardés.

Plus de détails : [[Installer|Installer]].

## Multijoueur
Tous les joueurs ont besoin des mêmes mods aux mêmes versions. Certaines fonctions ne marchent que chez l'hôte : voir la
page de chaque mod.

## Licences
BepInEx, Unity Doorstop (LGPL-2.1), HarmonyX, MonoMod et Mono.Cecil (MIT) sont inclus sans modification.
ConfigurationManager (LGPL-3.0) est une copie **modifiée** (noms des réglages en français) ; sa source est dans
`mods/ConfigManager` du dépôt. Les textes des licences sont dans `BepInEx\licences` du zip tout-en-un. Les mods
sont sous licence MIT. Castle Story appartient à Sauropod Studio ; le pack ne contient aucun fichier du jeu.

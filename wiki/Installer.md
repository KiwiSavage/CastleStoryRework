[[English|Installing]] · **Français**

# Installer les mods

Prérequis : **Castle Story v1.8.8** (Steam), sous Windows. Chaque mod a besoin de **BepInEx 5.4.x** (x64), que les
gestionnaires de mods et le zip tout-en-un installent pour vous.

## Le plus simple : un gestionnaire de mods
1. Installer [r2modman](https://thunderstore.io/c/castle-story/p/ebkr/r2modman/) ou
   [Gale](https://thunderstore.io/c/castle-story/p/Kesomannen/GaleModManager/) et choisir la communauté *Castle Story*.
2. Installer **CastleStoryRework_CompletePack** pour tout avoir, ou les mods voulus un par un :
   *CastleStoryRework_SmarterBricktrons*, *_Logistics*, *_Arcane*, *_Weather*, *_Performance* (et *_Diagnostics* seulement si on vous le demande).
   BepInEx, et Smarter Bricktrons pour Logistics et Arcane, s'installent avec.
3. Lancer le jeu depuis le gestionnaire de mods.

Le menu des réglages F1 ne s'installe pas par les gestionnaires de mods : ajoutez vous-même BepInEx.ConfigurationManager
si vous le voulez (le zip tout-en-un ci-dessous le contient, avec les noms des réglages en français). Smarter Bricktrons corrige tout seul le réglage
de BepInEx qui empêchait les mods de se charger avec Thunderstore Mod Manager et r2modman (depuis 0.43.0) : rien à
corriger à la main.

## Zip tout-en-un (Nexus Mods, GitHub Releases)
Le zip du [[Complete Pack|FR-Complete-Pack]] contient BepInEx 5, les mods et le menu F1 avec les noms des réglages en
français. L'extraire dans le dossier du jeu, à côté de `Castle Story.exe`. Rien d'autre à installer.

## À la main, mod par mod
1. Installer [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) dans le dossier du jeu et lancer le jeu
   une fois.
2. Extraire le zip du mod dans le dossier du jeu (sa DLL va dans `BepInEx\plugins\`).
3. Pour Logistics ou Arcane, installer aussi Smarter Bricktrons (la version demandée sur leur page, ou plus récente), sinon BepInEx
   refuse de les charger et l'écrit dans `BepInEx\LogOutput.log`.

Des mods déjà installés séparément et vous passez au pack ? **Supprimer d'abord leurs anciennes DLL**
(`CastleStoryRework.*.dll` dans `BepInEx\plugins` et ses sous-dossiers), pour qu'aucun mod ne soit chargé deux fois.
Vos réglages (`BepInEx\config`) sont gardés.

## Une copie du jeu hors du dossier Steam
Pour tester sans toucher à l'installation Steam, copier le jeu ailleurs et ajouter un fichier `steam_appid.txt`
contenant `227860` à côté de `Castle Story.exe`. Sans lui, le jeu démarre sans Steam (ni Workshop, ni multijoueur).
Inutile dans le dossier Steam lui-même.

## Désinstaller
Retirer la DLL du mod (ou le désinstaller depuis le gestionnaire). Sauvegarder d'abord vos parties
(`Castle Story\Info\Saves`) : une partie qui contient des échelles, brouettes, cristaux, portails… a besoin du mod qui
les a créés. Voir la [[FAQ|FR-FAQ]].

## Vérifier que ça marche
Ouvrir `BepInEx\LogOutput.log` après le lancement : chaque mod écrit une ligne d'en-tête avec sa version, puis une
ligne `Patch OK : …` par modification appliquée. Une ligne `ÉCHEC` dit quelle modification n'a pas pu être appliquée.

[[English|Developers]] · **Français**

# Développeurs

Castle Story Rework est un ensemble de plugins **BepInEx 5** en C# (`net35`, profil Unity 5.6 / Mono) qui modifient le
jeu avec [HarmonyX](https://github.com/BepInEx/HarmonyX). Code, commentaires, journaux et messages de commit sont en
**français**.

Voir aussi : [[Architecture|FR-Architecture]] · [[Ajouter du contenu|FR-Ajouter-du-contenu]]

## Prérequis
- SDK .NET 8.
- Une copie de Castle Story v1.8.8 **hors du dossier Steam** (les scripts refusent `steamapps\common`), avec BepInEx.
  Copiez le dossier du jeu à la main et dézippez [BepInEx 5 x64](https://github.com/BepInEx/BepInEx/releases) à côté
  de `Castle Story.exe`. Cette copie fournit les DLL du jeu pour compiler et sert à essayer les mods non publiés ; les
  mods publiés se testent depuis Thunderstore.

## Compilation
```powershell
mods\AI\build.bat                 # compile un plugin et l'installe dans work\Castle Story
mods\Logistique\build.bat         # les mods de contenu compilent Smarter Bricktrons (mods\AI) d'abord
dotnet build CastleStoryRework.sln -c Release -nologo       # tous les plugins
dotnet build mods\AI\CastleStoryRework.AI.csproj -c Release -nologo
dotnet build mods\AI\CastleStoryRework.AI.csproj -c Release -p:GameDir="D:\Jeux\Castle Story\"
```
Les plugins référencent les DLL du jeu et de BepInEx depuis `$(GameDir)`. Le jeu doit être fermé pour remplacer une
DLL. Chaque `build.bat` appelle `outils\Compiler-Mod.ps1 -Mod <dossier> -Installer` ; les réglages et références
communs à tous les plugins sont dans `mods\Directory.Build.props` et `mods\Directory.Build.targets`.

## Vérifications
Pas de tests automatisés du jeu : chaque changement est validé **en jeu**. Seule vérification automatique, sans le jeu :
`python outils\Verifier-Depot.py` (aucun fichier du jeu suivi, versions cohérentes entre `Plugin.cs`, manifest et
journaux des modifications, superpositions, pages du wiki, syntaxe). La CI la lance à chaque push.

En jeu, `BepInEx\LogOutput.log` contient une ligne `Patch OK : …` par patch Harmony appliqué.

## Règles du dépôt
- **Aucun fichier du jeu ni code décompilé** dans le dépôt : ils appartiennent à Sauropod Studio. Seuls de courts
  extraits de scripts, servant d'ancres aux modifications en mémoire, sont gardés.
- On travaille sur la branche `development`. `main` ne reçoit que des versions **validées en jeu**, par pull request.
- Une version par cycle : la première modification d'un mod depuis `main` monte sa version et ouvre une entrée en haut
  de [docs/CHANGELOG.md](https://github.com/KiwiSavage/CastleStoryRework/blob/main/docs/CHANGELOG.md) et du `publication/CHANGELOG.md` du mod.
- La fusion dans `main` pose le tag de chaque nouvelle version (`ia-v…`, `logistique-v…`, …) ; une release GitHub
  avec les paquets les publie sur Thunderstore et Nexus Mods ([docs/PUBLICATION.md](https://github.com/KiwiSavage/CastleStoryRework/blob/main/docs/PUBLICATION.md)).

## Ce wiki
Les pages vivent dans le dossier `wiki/` du dépôt et sont recopiées dans le wiki quand `main` change. Les pages de
réglages sont générées par `python outils\Generer-Wiki.py` à partir des appels `Config.Bind` de chaque
`Plugin.cs` ; leurs descriptions anglaises sont dans `wiki/sources/reglages-en.json`. Ne modifiez pas le wiki dans
le navigateur : les changements seraient écrasés.

## Pour aller plus loin
[CLAUDE.md](https://github.com/KiwiSavage/CastleStoryRework/blob/main/.claude/CLAUDE.md) décrit l'architecture en détail.

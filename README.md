# Castle Story Rework

Reprise non officielle de **Castle Story** (Sauropod Studio, 2017), jeu abandonné depuis 2019 :
amélioration des performances et de l'IA des Bricktrons, puis ajout progressif de contenu.

> ⚠️ Ce dépôt ne contient **aucun fichier du jeu** (exécutables, DLL, assets, scripts Lua, musiques)
> ni de code décompilé : ils appartiennent à leurs ayants droit. Il contient uniquement nos plugins,
> nos outils, nos notes et un script qui applique nos modifications sur **ta propre copie** du jeu.
> Il faut posséder Castle Story sur Steam.

## Contenu

| Dossier | Rôle |
|---|---|
| `mods/AI` | Plugin BepInEx : IA des Bricktrons (relance des inactifs, répartition sur les chantiers, rythme, priorités ×10) |
| `mods/Perf` | Plugin BepInEx de performances sans changer le gameplay : réserve Lua extensible (~180 Mo de moins à parcourir par le GC), nettoyage des références Lua mortes, mémoire du tas, chargement plus rapide, GameAnalytics coupé, miniature de sauvegarde |
| `mods/ConfigManager` | BepInEx.ConfigurationManager (LGPL) : menu de réglages en jeu (F1) |
| `mods/Diag` | Plugin BepInEx de diagnostic : détection des freezes, mémoire, recensement (F10 panneau, F11 recensement, F8 comptage par type, F12 seule réserve Lua). Ctrl+F12 dans tous les mods : rapport de bug (`BepInEx\rapports`) |
| `patches/Appliquer-Patchs.ps1` | Applique les modifications directes (3 octets dans la DLL, Lua, `steam_appid.txt`) sur une copie v1.8.8 |
| `patches/*.py` | Patchs Lua / blueprints complémentaires, non lancés par `Appliquer-Patchs.ps1` : `python patches\xxx.py "<dossier Castle Story>"` |
| `notes/tools` | Scripts Python d'analyse des DLL .NET (carte des méthodes, recherche d'octets IL, recherche d'appels) |
| `notes` | Analyse des performances (`analyse-perf.md`), inventaire du jeu (`inventaire.md`), journal des premiers patchs (`CHANGELOG.md`) |
| `docs` | Journal des modifications (`CHANGELOG.md`) |

## Installation (Windows)

**En un clic** : SDK .NET 8 installé (`winget install Microsoft.DotNet.SDK.8`), Steam ouvert, puis double-clic sur
`Installer.bat`. Le script trouve Castle Story dans Steam, le copie dans `..\CastleStoryRework-jeu` (jamais de
modification du dossier Steam), installe BepInEx (repris de `work\Castle Story` ou d'un zip passé avec `-BepInExZip`),
compile et installe les plugins et le menu de réglages, puis applique les patchs. Options : voir `Installer.ps1`.

**À la main** :
1. Copier le dossier du jeu Steam (`steamapps\common\Castle Story`) ailleurs, par ex. `E:\CastleStory-rework\work\Castle Story`.
2. `powershell -ExecutionPolicy Bypass -File patches\Appliquer-Patchs.ps1 -GameDir "E:\CastleStory-rework\work\Castle Story"`
3. Installer **BepInEx 5.4.x x64** à côté de `Castle Story.exe`, lancer le jeu une fois, quitter.
4. Lancer `mods\AI\build.bat`, `mods\Perf\build.bat`, `mods\Diag\build.bat`, `mods\ConfigManager\build.bat`.
5. Steam ouvert, lancer `Castle Story.exe`. En jeu : **F1** = réglages de tous les plugins.

## Ce qui a été trouvé et corrigé

Voir `docs/CHANGELOG.md` et `notes/analyse-perf.md`. En résumé :
- les projets choisissaient la **première** tâche de la liste au lieu de la meilleure ;
- la carte des zones accessibles n'était recalculée que toutes les ~6,7 s ;
- un Bricktron qui échouait à atteindre ses cibles pouvait rester **inactif indéfiniment** ;
- les priorités Haute/Moyenne/Basse ne pesaient presque rien ;
- les freezes viennent du ramasse-miettes de Unity 5.6 avec ~1,9 Go de données vivantes (enquête en cours) ;
- le multijoueur par Internet dépend de `facilitator.castlestory.net`, serveur du studio (probablement hors ligne).

## Licence

Le code de ce dépôt (plugins, scripts, outils) est sous licence **MIT** (voir `LICENSE`).
Cette licence ne s'applique pas à Castle Story : le jeu, ses fichiers et ses assets restent la propriété
de leurs ayants droit (Sauropod Studio).

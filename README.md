# Castle Story Rework

**Des mods pour redonner vie à Castle Story** : des Bricktrons plus malins, un jeu plus fluide, du nouveau contenu.

*English: unofficial fan-made mods for **Castle Story v1.8.8** (Sauropod Studio, abandoned since 2019): smarter
Bricktrons, better performance, new content (ladders, wheelbarrows, magic crystals, portals). Each mod has an English
README: [AI](mods/AI/publication/README.md) · [Perf](mods/Perf/publication/README.md) · [Diag](mods/Diag/publication/README.md).
Bug reports in English are welcome.*

---

## C'est quoi ?

Castle Story est un jeu de construction de châteaux en voxels sorti en 2017, puis abandonné par son studio. Il souffre
de défauts jamais corrigés : des Bricktrons qui restent plantés sans rien faire, des priorités qui ne servent presque
à rien, des freezes réguliers sur les grandes cartes.

Ce projet les corrige avec des **plugins [BepInEx](https://github.com/BepInEx/BepInEx)**, qui modifient le jeu en
mémoire au lancement : **aucun fichier du jeu n'est touché**, et on désinstalle en retirant une DLL. Il faut posséder
Castle Story sur Steam ; ce dépôt ne contient aucun fichier du jeu.

## Les mods

| | Mod | Pour qui | En bref |
|---|---|---|---|
| <img src="mods/AI/publication/icon.png" width="64"> | **[IA](mods/AI/publication/README.md)** | Tous les joueurs | Bricktrons qui se remettent au travail, choix des tâches selon la distance et l'accès, priorités ×10, Bricktrons bloqués détectés (F7), vitesses jusqu'à ×4. Nouveau contenu : **échelles**, **brouettes**, **cristaux bleus** et fournaise magique, **portails de téléportation**. |
| <img src="mods/Perf/publication/icon.png" width="64"> | **[Perf](mods/Perf/publication/README.md)** | Tous les joueurs | Moins de freezes et un chargement plus rapide, sans rien changer au gameplay : mémoire Lua mieux gérée, statistiques GameAnalytics coupées. |
| <img src="mods/Diag/publication/icon.png" width="64"> | **[Diag](mods/Diag/publication/README.md)** | Pour aider à chasser un bug | Mesure les freezes et la mémoire (F10, F11, F8). À installer seulement le temps d'une enquête. |

Les mods s'installent séparément : on peut prendre Perf seul, ou IA + Perf. Chacun a sa page avec ses fonctions, ses
réglages (F1 en jeu) et sa compatibilité (multijoueur, sauvegardes).

## Installer

> **État : en préparation de la première version publique.** Les paquets ne sont pas encore en ligne.

Quand ils le seront :
- **Avec un gestionnaire de mods** (le plus simple) : [r2modman](https://thunderstore.io/c/castle-story/p/ebkr/r2modman/)
  ou [Gale](https://thunderstore.io/c/castle-story/p/Kesomannen/GaleModManager/), communauté *Castle Story* sur
  Thunderstore, puis installer *CastleStoryRework_AI*, *_Perf* ou *_Diag*. BepInEx est installé avec.
- **À la main** : installer [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) dans le dossier du jeu,
  lancer le jeu une fois, puis extraire le zip du mod (page [Releases](../../releases) ou Nexus Mods) dans le dossier
  du jeu.

Jeu requis : **Castle Story v1.8.8** (Steam), Windows.

## Un bug, une idée ?

1. En jeu, juste après le problème, appuyer sur **Ctrl+F12** : un dossier `BepInEx\rapports\<date>` s'ouvre, avec
   les journaux et les réglages.
2. Le compresser en zip et le joindre à un [ticket](../../issues/new/choose) (français ou anglais).

Toutes les plateformes (Thunderstore, Nexus Mods) renvoient ici : c'est le seul endroit à suivre.

## Ce qui a été trouvé dans le jeu

En lisant le code du jeu, on a trouvé entre autres :
- les chantiers prenaient la **première** tâche de la liste au lieu de la plus proche ou de la plus accessible ;
- un Bricktron qui échouait à atteindre sa cible pouvait rester **inactif indéfiniment** ;
- la carte des zones accessibles n'était recalculée que toutes les ~6,7 s ;
- les priorités Haute / Moyenne / Basse ne pesaient presque rien ;
- les freezes viennent du ramasse-miettes de Unity 5.6, qui parcourt près de 2 Go de données à chaque passage.

Le détail, version par version : [docs/CHANGELOG.md](docs/CHANGELOG.md) (journal technique) et
[notes/analyse-perf.md](notes/analyse-perf.md).

---

## Pour les développeurs

Plugins C# (`net35`, profil Unity 5.6) avec [HarmonyX](https://github.com/BepInEx/HarmonyX). Prérequis : SDK .NET 8 et
une copie de Castle Story **hors du dossier Steam** (les scripts refusent `steamapps\common`), avec BepInEx installé.

```powershell
Installer.bat                                   # copie le jeu depuis Steam, installe BepInEx, compile tout
mods\AI\build.bat                               # compile un plugin et l'installe dans work\Castle Story
dotnet build mods\AI\CastleStoryRework.AI.csproj -c Release -p:GameDir="D:\Jeux\Castle Story\"
outils\Construire-Paquets.ps1                   # paquets Thunderstore / Nexus / GitHub dans dist\
```

| Dossier | Contenu |
|---|---|
| `mods/AI`, `mods/Perf`, `mods/Diag` | Les plugins ; `publication/` contient le manifest, le README, le changelog joueur et l'icône de chaque paquet. |
| `mods/Commun` | Code compilé dans les trois plugins : ligne de versions dans le journal, rapport Ctrl+F12. |
| `mods/ConfigManager` | Copie de BepInEx.ConfigurationManager (LGPL) avec les noms de réglages en français : menu F1. |
| `patches/` | Ancienne méthode (modification des fichiers du jeu sur disque), remplacée par les superpositions en mémoire de l'IA ; gardée pour les copies déjà patchées. |
| `outils/`, `notes/tools/` | Génération des icônes et des superpositions, construction des paquets, analyse des DLL .NET. |
| `docs/` | Journal technique, [publication](docs/PUBLICATION.md), fiches de design. |

Le code, les commentaires et les journaux sont en français. Les tests se font en jeu : il n'y a pas de tests
automatisés. [CLAUDE.md](CLAUDE.md) décrit l'architecture en détail.

## Licence et mentions

Le code de ce dépôt est sous licence **MIT** ([LICENSE](LICENSE)), sauf `mods/ConfigManager` (LGPL, d'après
BepInEx.ConfigurationManager). Projet non officiel, sans lien avec Sauropod Studio : Castle Story, ses fichiers et ses
assets restent la propriété de leurs ayants droit. Ce dépôt n'en contient aucun, ni code décompilé du jeu.

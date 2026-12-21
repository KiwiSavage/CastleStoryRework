# Castle Story Rework

[English](README.md) · **Français**

<!-- versions:debut -->
[![Smarter Bricktrons 0.43.2](https://img.shields.io/badge/Smarter%20Bricktrons-0.43.2-2f6fb3)](VERSIONS.md#smarter-bricktrons) [![Logistics 0.2.3](https://img.shields.io/badge/Logistics-0.2.3-a0703c)](VERSIONS.md#logistics) [![Arcane 0.3.4](https://img.shields.io/badge/Arcane-0.3.4-7b3fb3)](VERSIONS.md#arcane) [![Performance 0.11.0](https://img.shields.io/badge/Performance-0.11.0-2e8b57)](VERSIONS.md#performance) [![Diagnostics 0.15.0](https://img.shields.io/badge/Diagnostics-0.15.0-6c757d)](VERSIONS.md#diagnostics) [![Weather 0.2.2](https://img.shields.io/badge/Weather-0.2.2-4a90b8)](VERSIONS.md#weather) [![Wardrobe 0.1.3](https://img.shields.io/badge/Wardrobe-0.1.3-b5527f)](VERSIONS.md#wardrobe) [![Complete Pack 0.3.6](https://img.shields.io/badge/Complete%20Pack-0.3.6-b8860b)](VERSIONS.md#complete-pack) [![Configuration Manager 19.1.0](https://img.shields.io/badge/Configuration%20Manager-19.1.0-34495e)](VERSIONS.md#configuration-manager)
<!-- versions:fin -->
[![Checks](https://github.com/KiwiSavage/CastleStoryRework/actions/workflows/verifications.yml/badge.svg?branch=development)](https://github.com/KiwiSavage/CastleStoryRework/actions/workflows/verifications.yml) [![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

**Des mods pour redonner vie à Castle Story** : des Bricktrons plus malins, un jeu plus fluide, du nouveau contenu.

> [!TIP]
> **Tout d'un coup ?** Le **Complete Pack** installe tous les mods publiés (Smarter Bricktrons, Logistics, Arcane, Weather, Performance, Wardrobe)
> avec BepInEx et le menu de réglages F1, en un seul téléchargement : [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/) ·
> [Nexus Mods](https://www.nexusmods.com/castlestory/mods/11) · [Releases](../../releases).

> **Le jeu :** [Castle Story sur Steam](https://store.steampowered.com/app/227860/Castle_Story/) ·
> développé et édité par [Sauropod Studio](https://store.steampowered.com/developer/sauropodstudio) (Montréal) ·
> [Wikipedia](https://en.wikipedia.org/wiki/Castle_Story).
> Projet de fans **non officiel**, sans lien avec le studio et non approuvé par lui.

| | |
|:---:|:---:|
| ![Neige (Weather)](docs/captures/weather-neige.jpg) | ![Brouettes (Logistics)](docs/captures/logistics-brouettes.jpg) |
| *Weather : la neige* | *Logistics : les brouettes* |
| ![Flaques qui reflètent le ciel (Weather)](docs/captures/weather-flaques-reflet.jpg) | ![Cristal bleu (Arcane)](docs/captures/arcane-cristal-bleu.jpg) |
| *Weather : les flaques après la pluie* | *Arcane : le cristal bleu* |

---

## C'est quoi ?

[Castle Story](https://store.steampowered.com/app/227860/Castle_Story/) est un jeu de construction de châteaux en
voxels du studio montréalais [Sauropod Studio](https://store.steampowered.com/developer/sauropodstudio), financé sur
Kickstarter en 2012 et sorti le 17 août 2017. Le studio a cessé son activité en 2019 et le jeu n'est plus mis à jour. Il souffre
de défauts jamais corrigés : des Bricktrons qui restent plantés sans rien faire, des priorités qui ne servent presque
à rien, des freezes réguliers sur les grandes cartes.

Ce projet les corrige avec des **plugins [BepInEx](https://github.com/BepInEx/BepInEx)**, qui modifient le jeu en
mémoire au lancement : **aucun fichier d'origine du jeu n'est modifié**, et on désinstalle en retirant une DLL (détail
dans [Transparence](#transparence)). Il faut posséder Castle Story sur Steam ; ce dépôt ne contient aucun fichier du jeu.

## Les mods

| | Mod | Pour qui | En bref | ★ Thunderstore |
|---|---|---|---|---|
| <img src="mods/Pack/publication/icon.png" width="64"> | **[Complete Pack](mods/Pack/publication/README.md)** | Tous les joueurs | **Tout ce qui suit en une seule installation** (sauf Diagnostics) : Smarter Bricktrons, Logistics, Arcane, Weather, Performance et Wardrobe, avec BepInEx et le menu F1. Le plus simple pour commencer : [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/), [Nexus Mods](https://www.nexusmods.com/castlestory/mods/11). | [![Thunderstore likes](https://img.shields.io/thunderstore/likes/KiwiSavage/CastleStoryRework_CompletePack?label=%E2%98%85&color=e0a800)](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/) |
| <img src="mods/AI/publication/icon.png" width="64"> | **[Smarter Bricktrons](mods/AI/publication/README.md)** | Tous les joueurs | Bricktrons qui se remettent au travail, choix des tâches selon la distance et l'accès, priorités ×10, Bricktrons bloqués détectés (F7), vitesses jusqu'à ×4. Base des deux mods de contenu ci-dessous. | [![Thunderstore likes](https://img.shields.io/thunderstore/likes/KiwiSavage/CastleStoryRework_SmarterBricktrons?label=%E2%98%85&color=e0a800)](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/) |
| <img src="mods/Logistique/publication/icon.png" width="64"> | **[Logistics](mods/Logistique/publication/README.md)** | Tous les joueurs (nécessite Smarter Bricktrons) | Nouveau contenu : **échelles** et demi-échelles qu'on grimpe chargé, **brouettes** et leur abri. | [![Thunderstore likes](https://img.shields.io/thunderstore/likes/KiwiSavage/CastleStoryRework_Logistics?label=%E2%98%85&color=e0a800)](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Logistics/) |
| <img src="mods/Magique/publication/icon.png" width="64"> | **[Arcane](mods/Magique/publication/README.md)** | Tous les joueurs (nécessite Smarter Bricktrons) | Nouveau contenu : **cristaux bleus**, **fournaise magique**, **portails de téléportation**, palettes lumineuses. | [![Thunderstore likes](https://img.shields.io/thunderstore/likes/KiwiSavage/CastleStoryRework_Arcane?label=%E2%98%85&color=e0a800)](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Arcane/) |
| <img src="mods/Meteo/publication/icon.png" width="64"> | **[Weather](mods/Meteo/publication/README.md)** | Tous les joueurs | **Pluie**, **orages** avec éclairs, **neige** sur les cartes d'hiver, **brouillard** et brume basse, traces de pas mouillées et **flaques qui reflètent la scène**, posés sur le cycle jour/nuit. La neige et l'orage ralentissent un peu les personnages. Autonome, ne nécessite pas Smarter Bricktrons. | [![Thunderstore likes](https://img.shields.io/thunderstore/likes/KiwiSavage/CastleStoryRework_Weather?label=%E2%98%85&color=e0a800)](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Weather/) |
| <img src="mods/Garderobe/publication/icon.png" width="64"> | **[Wardrobe](mods/Garderobe/publication/README.md)** | Tous les joueurs (nécessite Smarter Bricktrons) | **Habillez vos Bricktrons** avec des objets gagnés en jouant : les points d'Invasion et de Conquête débloquent deux voies de cinq tenues (chapeaux d'Halloween du jeu, teintes, sacs et sacs de bonbons), depuis une fenêtre « Garde-robe » et la roue du Bricktron. Purement visuel. | [![Thunderstore likes](https://img.shields.io/thunderstore/likes/KiwiSavage/CastleStoryRework_Wardrobe?label=%E2%98%85&color=e0a800)](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Wardrobe/) |
| ![Bientôt](https://img.shields.io/badge/-Bient%C3%B4t-e0a800) | **Logistics : ordres de la brouette** | Tous les joueurs (nécessite Smarter Bricktrons) | Prévu : une roue du clic droit pour la brouette avec trois ordres : **attendre qu'elle soit pleine pour vider**, **laisser ici** et **vider maintenant**. Pas encore disponible. | |
| <img src="mods/Perf/publication/icon.png" width="64"> | **[Performance](mods/Perf/publication/README.md)** | Tous les joueurs | Moins de freezes et un chargement plus rapide, sans rien changer au gameplay : mémoire Lua mieux gérée, statistiques GameAnalytics coupées. | [![Thunderstore likes](https://img.shields.io/thunderstore/likes/KiwiSavage/CastleStoryRework_Performance?label=%E2%98%85&color=e0a800)](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Performance/) |
| <img src="mods/Diag/publication/icon.png" width="64"> | **[Diagnostics](mods/Diag/publication/README.md)** | Outil de dépannage | Mesure les freezes et la mémoire (F10, F11, F8). **À n'installer que si on vous le demande dans un rapport de bug**, puis à retirer. | [![Thunderstore likes](https://img.shields.io/thunderstore/likes/KiwiSavage/CastleStoryRework_Diagnostics?label=%E2%98%85&color=e0a800)](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Diagnostics/) |

Les mods s'installent séparément : on peut prendre Performance seul, Smarter Bricktrons + Performance, ou Smarter Bricktrons + Logistics + Arcane + Performance, ou tous
d'un coup avec le Complete Pack.
Logistics, Arcane et Wardrobe ont besoin de Smarter Bricktrons ; Smarter Bricktrons seul ne change pas le contenu du jeu. Chacun a sa page avec ses fonctions, ses
réglages (F1 en jeu) et sa compatibilité (multijoueur, sauvegardes).

> **Renommés en décembre 2026 :** IA → Smarter Bricktrons, Logistique → Logistics, Magique → Arcane, Météo → Weather,
> Perf → Performance, Diag → Diagnostics. Réglages et sauvegardes sont gardés ; en mise à jour à la main, supprimer
> l'ancienne `CastleStoryRework.<ancien nom>.dll` (le journal prévient s'il en reste une).

## Installer

> **Disponibles** sur [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/), [Nexus Mods](https://www.nexusmods.com/castlestory/mods/5) et la page [Releases](../../releases) :
> Smarter Bricktrons ([Nexus](https://www.nexusmods.com/castlestory/mods/5)), Logistics ([Nexus](https://www.nexusmods.com/castlestory/mods/6)), Arcane ([Nexus](https://www.nexusmods.com/castlestory/mods/7)),
> Performance ([Nexus](https://www.nexusmods.com/castlestory/mods/8)), Diagnostics ([Nexus](https://www.nexusmods.com/castlestory/mods/9)), Weather ([Nexus](https://www.nexusmods.com/castlestory/mods/10)), Wardrobe ([Nexus](https://www.nexusmods.com/castlestory/mods/12)). *Farming*, *Enemies* et *Rival* sont en cours de développement : aucun n'est encore en ligne.
> **Complete Pack** (tous les mods publiés sauf Diagnostics, BepInEx et le menu F1 compris, en un seul téléchargement) : [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/), [Nexus Mods](https://www.nexusmods.com/castlestory/mods/11).

- **Avec un gestionnaire de mods** (le plus simple) : [r2modman](https://thunderstore.io/c/castle-story/p/ebkr/r2modman/)
  ou [Gale](https://thunderstore.io/c/castle-story/p/Kesomannen/GaleModManager/), communauté *Castle Story* sur
  Thunderstore, puis installer *CastleStoryRework_SmarterBricktrons*, *_Logistics*, *_Arcane*, *_Weather*, *_Performance* ou *_Diagnostics*, ou tout d'un coup avec *CastleStoryRework_CompletePack*. BepInEx (et Smarter Bricktrons pour
  Logistics et Arcane) est installé avec.
- **À la main** : installer [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) dans le dossier du jeu,
  lancer le jeu une fois, puis extraire le zip du mod (page [Releases](../../releases) ou Nexus Mods) dans le dossier
  du jeu. Pour Logistics ou Arcane, extraire aussi le zip de Smarter Bricktrons (même version ou plus récente), sinon BepInEx refuse
  de les charger.
- **Copie du jeu hors du dossier Steam** (pour tester sans toucher à l'installation Steam) : ajouter à côté de
  `Castle Story.exe` un fichier `steam_appid.txt` contenant `227860`. Sans lui, le jeu démarre mais sans Steam (ni
  Workshop, ni multijoueur).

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

Le détail, version par version, un journal par mod : [IA](docs/changelog/ai.md), [Logistique](docs/changelog/logistique.md), [Magique](docs/changelog/magique.md), [Météo](docs/changelog/meteo.md), [Agriculture](docs/changelog/agriculture.md), [Ennemis](docs/changelog/ennemis.md), [Rival](docs/changelog/rival.md), [Garderobe](docs/changelog/garderobe.md), [Perf](docs/changelog/perf.md), [Diag](docs/changelog/diag.md)
(tous les mods ensemble : [docs/CHANGELOG.md](docs/CHANGELOG.md)), et [notes/analyse-perf.md](notes/analyse-perf.md).

---

## Transparence

**Ce que les mods changent.** Tout se fait en mémoire, pendant que le jeu tourne : code du jeu (patchs Harmony),
scripts Lua, textes et tableaux sont modifiés au chargement, sans réécrire les fichiers d'origine. Retirer la DLL rend
le jeu d'origine. Une exception, écrite dans le dossier du jeu :
Performance enregistre lui-même la **miniature des sauvegardes**, en plus petit, à la place du jeu.

Tout le reste (journaux, réglages, rapports de bug, mesures de Diagnostics) est écrit dans le dossier `BepInEx`.

**Données.** Aucun mod n'envoie quoi que ce soit sur Internet : le code ne contient aucun accès réseau. Le rapport
Ctrl+F12 reste sur votre disque, et c'est vous qui choisissez de le joindre à un ticket. Performance coupe même les envois
de statistiques GameAnalytics que faisait le jeu, vers un serveur qui n'existe plus.

**Méthode.** Les corrections viennent de la lecture du code du jeu décompilé, sur la machine du développeur. Ce code
décompilé, comme les fichiers du jeu, n'est **jamais publié** : il appartient à Sauropod Studio. Le dépôt garde seulement
de courts extraits de scripts, qui servent de repères pour les modifications en mémoire
(`mods/*/Superpositions/remplacements.txt`).

**Développement assisté par IA.** Le code est écrit avec l'aide de Claude (Anthropic), sous la direction d'un joueur
qui teste chaque version en jeu. Les commits concernés portent la mention `Co-Authored-By: Claude`, et les rôles
utilisés sont décrits dans [`.claude/agents/`](.claude/agents/).

**Où trouver quoi.**

| Je veux… | Où |
|---|---|
| Lire le guide des joueurs, tous les réglages, la FAQ | Le [wiki](https://github.com/KiwiSavage/CastleStoryRework/wiki/Accueil) (français et anglais) |
| Savoir ce qui change d'une version à l'autre | `CHANGELOG.md` de chaque mod (joueurs), [VERSIONS.md](VERSIONS.md) et le journal détaillé de chaque mod dans [docs/changelog/](docs/changelog/) (technique) |
| Voir comment les paquets sont construits et publiés | [docs/PUBLICATION.md](docs/PUBLICATION.md), [outils/Construire-Paquets.ps1](outils/Construire-Paquets.ps1), [.github/workflows/](.github/workflows/) |
| Vérifier un téléchargement | `SHA256SUMS.txt`, joint à chaque release |
| Signaler un bug ou suivre sa correction | [Tickets](../../issues) |

---

## Pour les développeurs

Plugins C# (`net35`, profil Unity 5.6) avec [HarmonyX](https://github.com/BepInEx/HarmonyX). Prérequis : SDK .NET 8 et
une copie de Castle Story **hors du dossier Steam** (les scripts refusent `steamapps\common`), avec BepInEx 5 x64 installé :
elle fournit les DLL du jeu pour compiler et sert à essayer les mods non publiés. Les mods publiés se testent depuis Thunderstore.

```powershell
mods\AI\build.bat                               # compile un plugin et l'installe dans work\Castle Story
mods\Logistique\build.bat                       # les mods de contenu compilent l'IA d'abord (outils\Compiler-Mod.ps1)
dotnet build CastleStoryRework.sln -c Release   # tous les plugins (s'ouvre aussi dans Visual Studio / Rider)
dotnet build mods\AI\CastleStoryRework.AI.csproj -c Release -p:GameDir="D:\Jeux\Castle Story\"
outils\Construire-Paquets.ps1                   # paquets Thunderstore / Nexus / GitHub dans dist\
```

| Dossier | Contenu |
|---|---|
| `mods/AI`, `mods/Logistique`, `mods/Magique`, `mods/Meteo`, `mods/Agriculture`, `mods/Ennemis`, `mods/Rival`, `mods/Garderobe`, `mods/Perf`, `mods/Diag` | Les plugins (Logistique, Magique, Agriculture, Ennemis, Rival et Garderobe dépendent de l'IA) ; `publication/` contient le manifest, le README, le changelog joueur et l'icône de chaque paquet. |
| `mods/Directory.Build.props`, `.targets` | Réglages de compilation et références communs à tous les plugins. |
| `mods/Commun` | Code compilé dans chaque plugin : ligne de versions dans le journal, rapport Ctrl+F12. |
| `mods/ConfigManager` | Copie de BepInEx.ConfigurationManager (LGPL) avec les noms de réglages en français : menu F1. |
| `outils/`, `notes/tools/` | Génération des icônes et des superpositions, construction des paquets, analyse des DLL .NET. |
| `docs/` | Journal technique, [publication](docs/PUBLICATION.md), fiches de design. |

Le code, les commentaires et les journaux sont en français. Les tests se font en jeu : il n'y a pas de tests
automatisés. [CLAUDE.md](.claude/CLAUDE.md) décrit l'architecture en détail. Le travail se fait sur la branche `development` ;
`main` ne reçoit, par pull request, que des versions validées en jeu.

**Contribuer :** lire d'abord [CONTRIBUTING](.github/CONTRIBUTING.md). Le travail prévu est suivi dans les
[tickets](../../issues), les [milestones](../../milestones) et le [tableau du projet](https://github.com/users/KiwiSavage/projects/1).
Questions et aide : [Discussions](../../discussions/categories/q-a).

## Licence et mentions

Le code de ce dépôt est sous licence **MIT** ([LICENSE](LICENSE)), sauf `mods/ConfigManager` (LGPL, d'après
BepInEx.ConfigurationManager). Projet non officiel, sans lien avec [Sauropod Studio](https://store.steampowered.com/developer/sauropodstudio)
et non approuvé par lui : [Castle Story](https://store.steampowered.com/app/227860/Castle_Story/), ses fichiers et ses
assets restent la propriété de leurs ayants droit. Ce dépôt n'en contient aucun, ni code décompilé du jeu, en dehors des
courts extraits de repérage cités plus haut. Pour soutenir le jeu, achetez-le sur Steam.

# Castle Story Rework

[English](README.md) · **Français**

<!-- versions:debut -->
[![IA 0.41.3](https://img.shields.io/badge/IA-0.41.3-2f6fb3)](VERSIONS.md#ia) [![Logistique 0.1.3](https://img.shields.io/badge/Logistique-0.1.3-a0703c)](VERSIONS.md#logistique) [![Magique 0.2.2](https://img.shields.io/badge/Magique-0.2.2-7b3fb3)](VERSIONS.md#magique) [![Perf 0.9.2](https://img.shields.io/badge/Perf-0.9.2-2e8b57)](VERSIONS.md#perf) [![Diag 0.14.2](https://img.shields.io/badge/Diag-0.14.2-6c757d)](VERSIONS.md#diag) [![Météo 0.1.2](https://img.shields.io/badge/M%C3%A9t%C3%A9o-0.1.2-4a90b8)](VERSIONS.md#météo) [![Agriculture 0.1.0](https://img.shields.io/badge/Agriculture-0.1.0-6b8e23)](VERSIONS.md#agriculture) [![Ennemis 0.1.0](https://img.shields.io/badge/Ennemis-0.1.0-8b2e2e)](VERSIONS.md#ennemis) [![Rival 0.1.0](https://img.shields.io/badge/Rival-0.1.0-c0392b)](VERSIONS.md#rival) [![Garderobe 0.1.0](https://img.shields.io/badge/Garderobe-0.1.0-b5527f)](VERSIONS.md#garderobe)
<!-- versions:fin -->

**Des mods pour redonner vie à Castle Story** : des Bricktrons plus malins, un jeu plus fluide, du nouveau contenu.

> **Le jeu :** [Castle Story sur Steam](https://store.steampowered.com/app/227860/Castle_Story/) ·
> développé et édité par [Sauropod Studio](https://store.steampowered.com/developer/sauropodstudio) (Montréal) ·
> [Wikipedia](https://en.wikipedia.org/wiki/Castle_Story).
> Projet de fans **non officiel**, sans lien avec le studio et non approuvé par lui.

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

| | Mod | Pour qui | En bref |
|---|---|---|---|
| <img src="mods/AI/publication/icon.png" width="64"> | **[IA](mods/AI/publication/README.md)** | Tous les joueurs | Bricktrons qui se remettent au travail, choix des tâches selon la distance et l'accès, priorités ×10, Bricktrons bloqués détectés (F7), vitesses jusqu'à ×4. Base des deux mods de contenu ci-dessous. |
| <img src="mods/Logistique/publication/icon.png" width="64"> | **[Logistique](mods/Logistique/publication/README.md)** | Tous les joueurs (nécessite IA) | Nouveau contenu : **échelles** et demi-échelles qu'on grimpe chargé, **brouettes** et leur abri. |
| <img src="mods/Magique/publication/icon.png" width="64"> | **[Magique](mods/Magique/publication/README.md)** | Tous les joueurs (nécessite IA) | Nouveau contenu : **cristaux bleus**, **fournaise magique**, **portails de téléportation**, palettes lumineuses. |
| <img src="mods/Meteo/publication/icon.png" width="64"> | **[Météo](mods/Meteo/publication/README.md)** | Tous les joueurs | **Pluie**, **orages** avec éclairs, **neige** sur les cartes d'hiver, **brouillard** et brume basse, traces de pas mouillées et **flaques qui reflètent la scène**, posés sur le cycle jour/nuit. La neige et l'orage ralentissent un peu les personnages. Autonome, ne nécessite pas IA. |
| ![Bientôt](https://img.shields.io/badge/-Bient%C3%B4t-e0a800) | **Logistique : ordres de la brouette** | Tous les joueurs (nécessite IA) | Prévu : une roue du clic droit pour la brouette avec trois ordres : **attendre qu'elle soit pleine pour vider**, **laisser ici** et **vider maintenant**. Pas encore disponible. |
| <img src="mods/Agriculture/publication/icon.png" width="64"> | **[Agriculture](mods/Agriculture/publication/README.md)** | Tous les joueurs (nécessite IA) | Des **champs** sur l'herbe ou la terre : les Bricktrons sèment de la fibre, les plantes poussent par étapes (plus vite sous la pluie, figées sous la neige), sont récoltées mûres puis ressemées. |
| <img src="mods/Ennemis/publication/icon.png" width="64"> | **[Ennemis](mods/Ennemis/publication/README.md)** | Tous les joueurs (nécessite IA) | Des **ennemis volants** dans les vagues d'Invasion et les attaques de Conquête : ils survolent les murs, piquent sur les Bricktrons à découvert et abîment les blocs exposés du sommet. Les toits protègent. |
| <img src="mods/Rival/publication/icon.png" width="64"> | **[Rival](mods/Rival/publication/README.md)** | Solo (nécessite IA) | Une **faction rivale** en Conquête solo : une autre couleur de Bricktrons, avec son château de pierre, ses ouvriers, chevaliers et archers, qui lève une armée et attaque votre cristal toutes les quelques minutes. |
| <img src="mods/Garderobe/publication/icon.png" width="64"> | **[Garderobe](mods/Garderobe/publication/README.md)** | Solo et multijoueur, apparence locale (nécessite IA) | Une **garde-robe** pour vos Bricktrons : des points gagnés en construisant, en récoltant, en passant les jours et en repoussant les vagues débloquent chapeaux, teintes, sacs et prénoms (assets du jeu), choisis depuis la roue. Purement visuel. |
| <img src="mods/Perf/publication/icon.png" width="64"> | **[Perf](mods/Perf/publication/README.md)** | Tous les joueurs | Moins de freezes et un chargement plus rapide, sans rien changer au gameplay : mémoire Lua mieux gérée, statistiques GameAnalytics coupées. |
| <img src="mods/Diag/publication/icon.png" width="64"> | **[Diag](mods/Diag/publication/README.md)** | Outil de dépannage | Mesure les freezes et la mémoire (F10, F11, F8). **À n'installer que si on vous le demande dans un rapport de bug**, puis à retirer. |

Les mods s'installent séparément : on peut prendre Perf seul, IA + Perf, ou IA + Logistique + Magique + Perf.
Logistique et Magique ont besoin d'IA ; IA seule ne change pas le contenu du jeu. Chacun a sa page avec ses fonctions, ses
réglages (F1 en jeu) et sa compatibilité (multijoueur, sauvegardes).

## Installer

> **Disponibles** sur [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_AI/), [Nexus Mods](https://www.nexusmods.com/castlestory/mods/5) et la page [Releases](../../releases) :
> IA ([Nexus](https://www.nexusmods.com/castlestory/mods/5)), Logistique ([Nexus](https://www.nexusmods.com/castlestory/mods/6)), Magique ([Nexus](https://www.nexusmods.com/castlestory/mods/7)),
> Perf ([Nexus](https://www.nexusmods.com/castlestory/mods/8)), Diag ([Nexus](https://www.nexusmods.com/castlestory/mods/9)), Météo ([Nexus](https://www.nexusmods.com/castlestory/mods/10)). *Agriculture*, *Ennemis*, *Rival* et *Garderobe* sont en cours de développement, pas encore en ligne.

- **Avec un gestionnaire de mods** (le plus simple) : [r2modman](https://thunderstore.io/c/castle-story/p/ebkr/r2modman/)
  ou [Gale](https://thunderstore.io/c/castle-story/p/Kesomannen/GaleModManager/), communauté *Castle Story* sur
  Thunderstore, puis installer *CastleStoryRework_AI*, *_Logistique*, *_Magique*, *_Meteo*, *_Agriculture*, *_Ennemis*, *_Rival*, *_Garderobe*, *_Perf* ou *_Diag*. BepInEx (et l'IA pour
  Logistique, Magique, Agriculture, Ennemis, Rival et Garderobe) est installé avec.
- **À la main** : installer [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) dans le dossier du jeu,
  lancer le jeu une fois, puis extraire le zip du mod (page [Releases](../../releases) ou Nexus Mods) dans le dossier
  du jeu. Pour Logistique ou Magique, extraire aussi le zip de l'IA (même version ou plus récente), sinon BepInEx refuse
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
le jeu d'origine. Deux exceptions, écrites dans le dossier du jeu :
- Logistique ajoute **un plan de construction** (*AbriBrouettes*) dans `Info\Blueprints`, une seule fois. Le jeu ne lit les
  plans que sur le disque. C'est un plan ordinaire : il reste si on désinstalle le mod, et on peut le supprimer ;
- Perf enregistre lui-même la **miniature des sauvegardes**, en plus petit, à la place du jeu.

Tout le reste (journaux, réglages, rapports de bug, mesures de Diag) est écrit dans le dossier `BepInEx`.

**Données.** Aucun mod n'envoie quoi que ce soit sur Internet : le code ne contient aucun accès réseau. Le rapport
Ctrl+F12 reste sur votre disque, et c'est vous qui choisissez de le joindre à un ticket. Perf coupe même les envois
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
| Savoir ce qui change d'une version à l'autre | `CHANGELOG.md` de chaque mod (joueurs), [VERSIONS.md](VERSIONS.md) et le journal détaillé de chaque mod dans [docs/changelog/](docs/changelog/) (technique) |
| Voir comment les paquets sont construits et publiés | [docs/PUBLICATION.md](docs/PUBLICATION.md), [outils/Construire-Paquets.ps1](outils/Construire-Paquets.ps1), [.github/workflows/](.github/workflows/) |
| Vérifier un téléchargement | `SHA256SUMS.txt`, joint à chaque release |
| Signaler un bug ou suivre sa correction | [Tickets](../../issues) |

---

## Pour les développeurs

Plugins C# (`net35`, profil Unity 5.6) avec [HarmonyX](https://github.com/BepInEx/HarmonyX). Prérequis : SDK .NET 8 et
une copie de Castle Story **hors du dossier Steam** (les scripts refusent `steamapps\common`), avec BepInEx installé.

```powershell
Installer.bat                                   # copie le jeu depuis Steam, installe BepInEx, compile tout
mods\AI\build.bat                               # compile un plugin et l'installe dans work\Castle Story
mods\Logistique\build.bat                       # (Logistique et Magique : compiler l'IA d'abord)
dotnet build mods\AI\CastleStoryRework.AI.csproj -c Release -p:GameDir="D:\Jeux\Castle Story\"
outils\Construire-Paquets.ps1                   # paquets Thunderstore / Nexus / GitHub dans dist\
```

| Dossier | Contenu |
|---|---|
| `mods/AI`, `mods/Logistique`, `mods/Magique`, `mods/Meteo`, `mods/Agriculture`, `mods/Ennemis`, `mods/Rival`, `mods/Garderobe`, `mods/Perf`, `mods/Diag` | Les plugins (Logistique, Magique, Agriculture, Ennemis, Rival et Garderobe dépendent de l'IA) ; `publication/` contient le manifest, le README, le changelog joueur et l'icône de chaque paquet. |
| `mods/Commun` | Code compilé dans chaque plugin : ligne de versions dans le journal, rapport Ctrl+F12. |
| `mods/ConfigManager` | Copie de BepInEx.ConfigurationManager (LGPL) avec les noms de réglages en français : menu F1. |
| `patches/` | Ancienne méthode (modification des fichiers du jeu sur disque), remplacée par les superpositions en mémoire de l'IA ; gardée pour les copies déjà patchées. |
| `outils/`, `notes/tools/` | Génération des icônes et des superpositions, construction des paquets, analyse des DLL .NET. |
| `docs/` | Journal technique, [publication](docs/PUBLICATION.md), fiches de design. |

Le code, les commentaires et les journaux sont en français. Les tests se font en jeu : il n'y a pas de tests
automatisés. [CLAUDE.md](CLAUDE.md) décrit l'architecture en détail. Le travail se fait sur la branche `development` ;
`main` ne reçoit, par pull request, que des versions validées en jeu.

## Licence et mentions

Le code de ce dépôt est sous licence **MIT** ([LICENSE](LICENSE)), sauf `mods/ConfigManager` (LGPL, d'après
BepInEx.ConfigurationManager). Projet non officiel, sans lien avec [Sauropod Studio](https://store.steampowered.com/developer/sauropodstudio)
et non approuvé par lui : [Castle Story](https://store.steampowered.com/app/227860/Castle_Story/), ses fichiers et ses
assets restent la propriété de leurs ayants droit. Ce dépôt n'en contient aucun, ni code décompilé du jeu, en dehors des
courts extraits de repérage cités plus haut. Pour soutenir le jeu, achetez-le sur Steam.

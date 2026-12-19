# Versions des mods

Page générée par `python outils/Generer-Versions.py` à partir des `Plugin.cs` et des `CHANGELOG.md` de
publication : ne pas la modifier à la main.

La branche `main` ne reçoit que des versions validées en jeu, par une pull request depuis `development`. À la
fusion, chaque nouvelle version y reçoit un tag `<mod>-v<version>` : les liens « comparer » montrent tout ce qui a
changé dans le dépôt entre deux versions d'un mod.

| Mod | Version | Nécessite | Journaux | Présentation |
|---|---|---|---|---|
| [IA](#ia) | [0.41.4](https://github.com/KiwiSavage/CastleStoryRework/tree/ia-v0.41.4) | — | [joueurs](mods/AI/publication/CHANGELOG.md) · [détaillé](docs/changelog/ai.md) | [README](mods/AI/publication/README.md) |
| [Logistique](#logistique) | [0.1.4](https://github.com/KiwiSavage/CastleStoryRework/tree/logistique-v0.1.4) | IA 0.41.4 ou plus récente | [joueurs](mods/Logistique/publication/CHANGELOG.md) · [détaillé](docs/changelog/logistique.md) | [README](mods/Logistique/publication/README.md) |
| [Magique](#magique) | [0.2.3](https://github.com/KiwiSavage/CastleStoryRework/tree/magique-v0.2.3) | IA 0.41.4 ou plus récente | [joueurs](mods/Magique/publication/CHANGELOG.md) · [détaillé](docs/changelog/magique.md) | [README](mods/Magique/publication/README.md) |
| [Perf](#perf) | [0.9.3](https://github.com/KiwiSavage/CastleStoryRework/tree/perf-v0.9.3) | — | [joueurs](mods/Perf/publication/CHANGELOG.md) · [détaillé](docs/changelog/perf.md) | [README](mods/Perf/publication/README.md) |
| [Diag](#diag) | [0.14.2](https://github.com/KiwiSavage/CastleStoryRework/tree/diag-v0.14.2) | — | [joueurs](mods/Diag/publication/CHANGELOG.md) · [détaillé](docs/changelog/diag.md) | [README](mods/Diag/publication/README.md) |
| [Météo](#météo) | [0.1.3](https://github.com/KiwiSavage/CastleStoryRework/tree/meteo-v0.1.3) | — | [joueurs](mods/Meteo/publication/CHANGELOG.md) · [détaillé](docs/changelog/meteo.md) | [README](mods/Meteo/publication/README.md) |
| [Agriculture](#agriculture) | [0.1.0](https://github.com/KiwiSavage/CastleStoryRework/tree/agriculture-v0.1.0) | IA 0.41.4 ou plus récente | [joueurs](mods/Agriculture/publication/CHANGELOG.md) · [détaillé](docs/changelog/agriculture.md) | [README](mods/Agriculture/publication/README.md) |
| [Ennemis](#ennemis) | [0.1.0](https://github.com/KiwiSavage/CastleStoryRework/tree/ennemis-v0.1.0) | IA 0.41.4 ou plus récente | [joueurs](mods/Ennemis/publication/CHANGELOG.md) · [détaillé](docs/changelog/ennemis.md) | [README](mods/Ennemis/publication/README.md) |
| [Rival](#rival) | [0.1.0](https://github.com/KiwiSavage/CastleStoryRework/tree/rival-v0.1.0) | IA 0.41.4 ou plus récente | [joueurs](mods/Rival/publication/CHANGELOG.md) · [détaillé](docs/changelog/rival.md) | [README](mods/Rival/publication/README.md) |
| [Garderobe](#garderobe) | [0.1.0](https://github.com/KiwiSavage/CastleStoryRework/tree/garderobe-v0.1.0) | IA 0.41.4 ou plus récente | [joueurs](mods/Garderobe/publication/CHANGELOG.md) · [détaillé](docs/changelog/garderobe.md) | [README](mods/Garderobe/publication/README.md) |
| [Complete Pack](#complete-pack) | [0.1.2](https://github.com/KiwiSavage/CastleStoryRework/tree/pack-v0.1.2) | mods publiés ([composition](mods/Pack/composition.json)) | [joueurs](mods/Pack/publication/CHANGELOG.md) | [README](mods/Pack/publication/README.md) |

## IA

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.41.4 | lien vers le Complete Pack dans la description | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/ia-v0.41.4) · [comparer avec 0.41.3](https://github.com/KiwiSavage/CastleStoryRework/compare/ia-v0.41.3...ia-v0.41.4) |
| 0.41.3 | Changed / Modifié | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/ia-v0.41.3) · [comparer avec 0.41.2](https://github.com/KiwiSavage/CastleStoryRework/compare/ia-v0.41.2...ia-v0.41.3) |
| 0.41.2 | Added / Ajouté, Fixed / Corrigé, Changed / Modifié | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/ia-v0.41.2) · [comparer avec 0.41.1](https://github.com/KiwiSavage/CastleStoryRework/compare/ia-v0.41.1...ia-v0.41.2) |
| 0.41.1 | Bricktrons inactifs, choix de tâches et allocations | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/ia-v0.41.1) · [comparer avec 0.41.0](https://github.com/KiwiSavage/CastleStoryRework/compare/ia-v0.41.0...ia-v0.41.1) |
| 0.41.0 | l'IA découpée en trois plugins | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/ia-v0.41.0) · [comparer avec 0.40.1](https://github.com/KiwiSavage/CastleStoryRework/compare/ia-v0.40.1...ia-v0.41.0) |
| 0.40.1 | « Fichiers du jeu (en memoire) / Actives = false » ne publie plus rien pour les Lua modifiés | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/ia-v0.40.1) · [comparer avec 0.40.0](https://github.com/KiwiSavage/CastleStoryRework/compare/ia-v0.40.0...ia-v0.40.1) |
| 0.40.0 | suivi : en-tête du journal et rapport de bug | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/ia-v0.40.0) |

## Logistique

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.1.4 | lien vers le Complete Pack dans la description | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/logistique-v0.1.4) · [comparer avec 0.1.3](https://github.com/KiwiSavage/CastleStoryRework/compare/logistique-v0.1.3...logistique-v0.1.4) |
| 0.1.3 | brouette réservée aux ouvriers, ordres de roue de la brouette, chantier de brouette, déchargement visible, escaliers, échelles hautes, pont-levis et herse, rails et wagons (version d'essai seulement) | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/logistique-v0.1.3) · [comparer avec 0.1.2](https://github.com/KiwiSavage/CastleStoryRework/compare/logistique-v0.1.2...logistique-v0.1.3) |
| 0.1.2 | nouvel identifiant du plugin | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/logistique-v0.1.2) · [comparer avec 0.1.1](https://github.com/KiwiSavage/CastleStoryRework/compare/logistique-v0.1.1...logistique-v0.1.2) |
| 0.1.1 | brouettes vidées au stockage, échelles en hauteur, moins de mémoire | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/logistique-v0.1.1) · [comparer avec 0.1.0](https://github.com/KiwiSavage/CastleStoryRework/compare/logistique-v0.1.0...logistique-v0.1.1) |
| 0.1.0 | l'IA découpée en trois plugins | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/logistique-v0.1.0) |

## Magique

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.2.3 | lien vers le Complete Pack dans la description | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/magique-v0.2.3) · [comparer avec 0.2.2](https://github.com/KiwiSavage/CastleStoryRework/compare/magique-v0.2.2...magique-v0.2.3) |
| 0.2.2 | lien vers l'IA selon la plateforme | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/magique-v0.2.2) · [comparer avec 0.2.1](https://github.com/KiwiSavage/CastleStoryRework/compare/magique-v0.2.1...magique-v0.2.2) |
| 0.2.1 | identifiants des plugins sans nom personnel | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/magique-v0.2.1) · [comparer avec 0.2.0](https://github.com/KiwiSavage/CastleStoryRework/compare/magique-v0.2.0...magique-v0.2.1) |
| 0.2.0 | mage bâtisseur, délai de passage du portail, effets vus par tous, cristaux terminés sur l'autel | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/magique-v0.2.0) · [comparer avec 0.1.1](https://github.com/KiwiSavage/CastleStoryRework/compare/magique-v0.1.1...magique-v0.2.0) |
| 0.1.1 | ateliers validés, autel de cristal et portail en arche | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/magique-v0.1.1) · [comparer avec 0.1.0](https://github.com/KiwiSavage/CastleStoryRework/compare/magique-v0.1.0...magique-v0.1.1) |
| 0.1.0 | l'IA découpée en trois plugins | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/magique-v0.1.0) |

## Perf

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.9.3 | lien vers le Complete Pack dans la description | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/perf-v0.9.3) · [comparer avec 0.9.2](https://github.com/KiwiSavage/CastleStoryRework/compare/perf-v0.9.2...perf-v0.9.3) |
| 0.9.2 | textes selon la langue du jeu (code commun), marge libre agrandie loin des sauvegardes | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/perf-v0.9.2) · [comparer avec 0.9.1](https://github.com/KiwiSavage/CastleStoryRework/compare/perf-v0.9.1...perf-v0.9.2) |
| 0.9.1 | surveillance de la réserve Lua et travail après GC seulement | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/perf-v0.9.1) · [comparer avec 0.9.0](https://github.com/KiwiSavage/CastleStoryRework/compare/perf-v0.9.0...perf-v0.9.1) |
| 0.9.0 | suivi : en-tête du journal et rapport de bug | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/perf-v0.9.0) |

## Diag

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.14.2 | identifiants des plugins sans nom personnel | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/diag-v0.14.2) · [comparer avec 0.14.1](https://github.com/KiwiSavage/CastleStoryRework/compare/diag-v0.14.1...diag-v0.14.2) |
| 0.14.1 | touches réglables et mesures plus légères | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/diag-v0.14.1) · [comparer avec 0.14.0](https://github.com/KiwiSavage/CastleStoryRework/compare/diag-v0.14.0...diag-v0.14.1) |
| 0.14.0 | suivi : en-tête du journal et rapport de bug | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/diag-v0.14.0) |

## Météo

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.1.3 | Changed / Modifié | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/meteo-v0.1.3) · [comparer avec 0.1.2](https://github.com/KiwiSavage/CastleStoryRework/compare/meteo-v0.1.2...meteo-v0.1.3) |
| 0.1.2 | Changed / Modifié | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/meteo-v0.1.2) · [comparer avec 0.1.1](https://github.com/KiwiSavage/CastleStoryRework/compare/meteo-v0.1.1...meteo-v0.1.2) |
| 0.1.1 | Changed / Modifié | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/meteo-v0.1.1) · [comparer avec 0.1.0](https://github.com/KiwiSavage/CastleStoryRework/compare/meteo-v0.1.0...meteo-v0.1.1) |
| 0.1.0 | Added / Ajouté, Fixed / Corrigé | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/meteo-v0.1.0) |

## Agriculture

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.1.0 | nouveau plugin : champs de fibre (semis, pousse, récolte, resemis) | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/agriculture-v0.1.0) |

## Ennemis

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.1.0 | nouveau plugin : le Voltron, Corruptron volant des vagues | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/ennemis-v0.1.0) |

## Rival

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.1.0 | nouveau plugin : une faction rivale en Conquête solo | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/rival-v0.1.0) |

## Garderobe

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.1.0 | nouveau plugin : une garde-robe pour les Bricktrons, gagnée en jouant | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/garderobe-v0.1.0) |

## Complete Pack

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.1.2 | mods dont la description renvoie au pack | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/pack-v0.1.2) · [comparer avec 0.1.1](https://github.com/KiwiSavage/CastleStoryRework/compare/pack-v0.1.1...pack-v0.1.2) |
| 0.1.1 | description sans la Collection Nexus | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/pack-v0.1.1) · [comparer avec 0.1.0](https://github.com/KiwiSavage/CastleStoryRework/compare/pack-v0.1.0...pack-v0.1.1) |
| 0.1.0 | mod pack complet : outillage (non publié) | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/pack-v0.1.0) |

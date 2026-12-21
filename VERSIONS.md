# Versions des mods

Page générée par `python outils/Generer-Versions.py` à partir des `Plugin.cs` et des `CHANGELOG.md` de
publication : ne pas la modifier à la main.

La branche `main` ne reçoit que des versions validées en jeu, par une pull request depuis `development`. À la
fusion, chaque nouvelle version y reçoit un tag `<mod>-v<version>` : les liens « comparer » montrent tout ce qui a
changé dans le dépôt entre deux versions d'un mod.

| Mod | Version | Nécessite | Journaux | Présentation |
|---|---|---|---|---|
| [Smarter Bricktrons](#smarter-bricktrons) | [0.43.2](https://github.com/KiwiSavage/CastleStoryRework/tree/smarter-v0.43.2) | — | [joueurs](mods/AI/publication/CHANGELOG.md) · [détaillé](docs/changelog/ai.md) | [README](mods/AI/publication/README.md) |
| [Logistics](#logistics) | [0.2.3](https://github.com/KiwiSavage/CastleStoryRework/tree/logistics-v0.2.3) | Smarter Bricktrons 0.43.2 ou plus récente | [joueurs](mods/Logistique/publication/CHANGELOG.md) · [détaillé](docs/changelog/logistique.md) | [README](mods/Logistique/publication/README.md) |
| [Arcane](#arcane) | [0.3.5](https://github.com/KiwiSavage/CastleStoryRework/tree/arcane-v0.3.5) | Smarter Bricktrons 0.43.2 ou plus récente | [joueurs](mods/Magique/publication/CHANGELOG.md) · [détaillé](docs/changelog/magique.md) | [README](mods/Magique/publication/README.md) |
| [Performance](#performance) | [0.11.0](https://github.com/KiwiSavage/CastleStoryRework/tree/performance-v0.11.0) | — | [joueurs](mods/Perf/publication/CHANGELOG.md) · [détaillé](docs/changelog/perf.md) | [README](mods/Perf/publication/README.md) |
| [Diagnostics](#diagnostics) | [0.15.0](https://github.com/KiwiSavage/CastleStoryRework/tree/diagnostics-v0.15.0) | — | [joueurs](mods/Diag/publication/CHANGELOG.md) · [détaillé](docs/changelog/diag.md) | [README](mods/Diag/publication/README.md) |
| [Weather](#weather) | [0.2.2](https://github.com/KiwiSavage/CastleStoryRework/tree/weather-v0.2.2) | — | [joueurs](mods/Meteo/publication/CHANGELOG.md) · [détaillé](docs/changelog/meteo.md) | [README](mods/Meteo/publication/README.md) |
| [Farming](#farming) | [0.1.1](https://github.com/KiwiSavage/CastleStoryRework/tree/farming-v0.1.1) | Smarter Bricktrons 0.43.2 ou plus récente | [joueurs](mods/Agriculture/publication/CHANGELOG.md) · [détaillé](docs/changelog/agriculture.md) | [README](mods/Agriculture/publication/README.md) |
| [Enemies](#enemies) | [0.1.1](https://github.com/KiwiSavage/CastleStoryRework/tree/enemies-v0.1.1) | Smarter Bricktrons 0.43.2 ou plus récente | [joueurs](mods/Ennemis/publication/CHANGELOG.md) · [détaillé](docs/changelog/ennemis.md) | [README](mods/Ennemis/publication/README.md) |
| [Rival](#rival) | [0.1.1](https://github.com/KiwiSavage/CastleStoryRework/tree/rival-v0.1.1) | Smarter Bricktrons 0.43.2 ou plus récente | [joueurs](mods/Rival/publication/CHANGELOG.md) · [détaillé](docs/changelog/rival.md) | [README](mods/Rival/publication/README.md) |
| [Wardrobe](#wardrobe) | [0.1.3](https://github.com/KiwiSavage/CastleStoryRework/tree/wardrobe-v0.1.3) | Smarter Bricktrons 0.43.2 ou plus récente | [joueurs](mods/Garderobe/publication/CHANGELOG.md) · [détaillé](docs/changelog/garderobe.md) | [README](mods/Garderobe/publication/README.md) |
| [Complete Pack](#complete-pack) | [0.3.6](https://github.com/KiwiSavage/CastleStoryRework/tree/pack-v0.3.6) | mods publiés ([composition](mods/Pack/composition.json)) | [joueurs](mods/Pack/publication/CHANGELOG.md) | [README](mods/Pack/publication/README.md) |
| [Configuration Manager](#configuration-manager) | [19.1.0](https://github.com/KiwiSavage/CastleStoryRework/tree/configmanager-v19.1.0) | — | [joueurs](mods/ConfigManager/publication/CHANGELOG.md) | [README](mods/ConfigManager/publication/README.md) |

## Smarter Bricktrons

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.43.2 | chantiers Bâtir qui ne s'ouvraient plus, marques de réparation chez l'invité, raccourcis par portail, Bricktrons enterrés | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/smarter-v0.43.2) · [comparer avec 0.43.1](https://github.com/KiwiSavage/CastleStoryRework/compare/smarter-v0.43.1...smarter-v0.43.2) |
| 0.43.1 | point d'extension `Ouvriers.TientPosition`, matériaux variantes (Fabrique), touche X juste après le chargement | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/smarter-v0.43.1) · [comparer avec 0.43.0](https://github.com/KiwiSavage/CastleStoryRework/compare/smarter-v0.43.0...smarter-v0.43.1) |
| 0.43.0 | réparation de BepInEx installé par Thunderstore | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/smarter-v0.43.0) · [comparer avec 0.42.0](https://github.com/KiwiSavage/CastleStoryRework/compare/smarter-v0.42.0...smarter-v0.43.0) |
| 0.42.0 | renommage anglais (anciennement IA) | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/smarter-v0.42.0) · [comparer avec 0.41.4](https://github.com/KiwiSavage/CastleStoryRework/compare/ia-v0.41.4...smarter-v0.42.0) |
| 0.41.4 | lien vers le Complete Pack dans la description | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/ia-v0.41.4) · [comparer avec 0.41.3](https://github.com/KiwiSavage/CastleStoryRework/compare/ia-v0.41.3...ia-v0.41.4) |
| 0.41.3 | identifiants des plugins sans nom personnel | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/ia-v0.41.3) · [comparer avec 0.41.2](https://github.com/KiwiSavage/CastleStoryRework/compare/ia-v0.41.2...ia-v0.41.3) |
| 0.41.2 | étiquettes de projet sans erreur, dégagements espacés, relevés complets | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/ia-v0.41.2) · [comparer avec 0.41.1](https://github.com/KiwiSavage/CastleStoryRework/compare/ia-v0.41.1...ia-v0.41.2) |
| 0.41.1 | Bricktrons inactifs, choix de tâches et allocations | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/ia-v0.41.1) · [comparer avec 0.41.0](https://github.com/KiwiSavage/CastleStoryRework/compare/ia-v0.41.0...ia-v0.41.1) |
| 0.41.0 | l'IA découpée en trois plugins | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/ia-v0.41.0) · [comparer avec 0.40.1](https://github.com/KiwiSavage/CastleStoryRework/compare/ia-v0.40.1...ia-v0.41.0) |
| 0.40.1 | « Fichiers du jeu (en memoire) / Actives = false » ne publie plus rien pour les Lua modifiés | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/ia-v0.40.1) · [comparer avec 0.40.0](https://github.com/KiwiSavage/CastleStoryRework/compare/ia-v0.40.0...ia-v0.40.1) |
| 0.40.0 | suivi : en-tête du journal et rapport de bug | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/ia-v0.40.0) |

## Logistics

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.2.3 | roue d'une brouette sans la sélectionner, chute en haut des échelles | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/logistics-v0.2.3) · [comparer avec 0.2.2](https://github.com/KiwiSavage/CastleStoryRework/compare/logistics-v0.2.2...logistics-v0.2.3) |
| 0.2.2 | « Tenir sa position » respecté par les brouettes et les wagons, déséquipement d'un porteur de trousse | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/logistics-v0.2.2) · [comparer avec 0.2.1](https://github.com/KiwiSavage/CastleStoryRework/compare/logistics-v0.2.1...logistics-v0.2.2) |
| 0.2.1 | retrait du plan de l'abri à brouettes | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/logistics-v0.2.1) · [comparer avec 0.2.0](https://github.com/KiwiSavage/CastleStoryRework/compare/logistics-v0.2.0...logistics-v0.2.1) |
| 0.2.0 | renommage anglais (anciennement Logistique) | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/logistics-v0.2.0) · [comparer avec 0.1.4](https://github.com/KiwiSavage/CastleStoryRework/compare/logistique-v0.1.4...logistics-v0.2.0) |
| 0.1.4 | lien vers le Complete Pack dans la description | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/logistique-v0.1.4) · [comparer avec 0.1.3](https://github.com/KiwiSavage/CastleStoryRework/compare/logistique-v0.1.3...logistique-v0.1.4) |
| 0.1.3 | brouette réservée aux ouvriers, ordres de roue de la brouette, chantier de brouette, déchargement visible, escaliers, échelles hautes, pont-levis et herse, rails et wagons (version d'essai seulement) | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/logistique-v0.1.3) · [comparer avec 0.1.2](https://github.com/KiwiSavage/CastleStoryRework/compare/logistique-v0.1.2...logistique-v0.1.3) |
| 0.1.2 | nouvel identifiant du plugin | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/logistique-v0.1.2) · [comparer avec 0.1.1](https://github.com/KiwiSavage/CastleStoryRework/compare/logistique-v0.1.1...logistique-v0.1.2) |
| 0.1.1 | brouettes vidées au stockage, échelles en hauteur, moins de mémoire | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/logistique-v0.1.1) · [comparer avec 0.1.0](https://github.com/KiwiSavage/CastleStoryRework/compare/logistique-v0.1.0...logistique-v0.1.1) |
| 0.1.0 | l'IA découpée en trois plugins | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/logistique-v0.1.0) |

## Arcane

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.3.5 | le mage bâtisseur travaille aux ateliers, outil en main | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/arcane-v0.3.5) · [comparer avec 0.3.4](https://github.com/KiwiSavage/CastleStoryRework/compare/arcane-v0.3.4...arcane-v0.3.5) |
| 0.3.4 | icônes du kit de mage bâtisseur réduites, baguette lâchée qui disparaissait | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/arcane-v0.3.4) · [comparer avec 0.3.3](https://github.com/KiwiSavage/CastleStoryRework/compare/arcane-v0.3.3...arcane-v0.3.4) |
| 0.3.3 | nom « Mage bâtisseur » affiché, mage exclu des trousses et des brouettes, déséquipement d'un porteur de trousse | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/arcane-v0.3.3) · [comparer avec 0.3.2](https://github.com/KiwiSavage/CastleStoryRework/compare/arcane-v0.3.2...arcane-v0.3.3) |
| 0.3.2 | portrait du mage bâtisseur recadré, kit du mage pièce par pièce | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/arcane-v0.3.2) · [comparer avec 0.3.1](https://github.com/KiwiSavage/CastleStoryRework/compare/arcane-v0.3.1...arcane-v0.3.2) |
| 0.3.1 | retrait du diagnostic des adjectifs des palettes | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/arcane-v0.3.1) · [comparer avec 0.3.0](https://github.com/KiwiSavage/CastleStoryRework/compare/arcane-v0.3.0...arcane-v0.3.1) |
| 0.3.0 | renommage anglais (anciennement Magique) | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/arcane-v0.3.0) · [comparer avec 0.2.3](https://github.com/KiwiSavage/CastleStoryRework/compare/magique-v0.2.3...arcane-v0.3.0) |
| 0.2.3 | lien vers le Complete Pack dans la description | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/magique-v0.2.3) · [comparer avec 0.2.2](https://github.com/KiwiSavage/CastleStoryRework/compare/magique-v0.2.2...magique-v0.2.3) |
| 0.2.2 | lien vers l'IA selon la plateforme | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/magique-v0.2.2) · [comparer avec 0.2.1](https://github.com/KiwiSavage/CastleStoryRework/compare/magique-v0.2.1...magique-v0.2.2) |
| 0.2.1 | identifiants des plugins sans nom personnel | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/magique-v0.2.1) · [comparer avec 0.2.0](https://github.com/KiwiSavage/CastleStoryRework/compare/magique-v0.2.0...magique-v0.2.1) |
| 0.2.0 | mage bâtisseur, délai de passage du portail, effets vus par tous, cristaux terminés sur l'autel | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/magique-v0.2.0) · [comparer avec 0.1.1](https://github.com/KiwiSavage/CastleStoryRework/compare/magique-v0.1.1...magique-v0.2.0) |
| 0.1.1 | ateliers validés, autel de cristal et portail en arche | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/magique-v0.1.1) · [comparer avec 0.1.0](https://github.com/KiwiSavage/CastleStoryRework/compare/magique-v0.1.0...magique-v0.1.1) |
| 0.1.0 | l'IA découpée en trois plugins | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/magique-v0.1.0) |

## Performance

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.11.0 | déplacements fluides chez l'invité | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/performance-v0.11.0) · [comparer avec 0.10.0](https://github.com/KiwiSavage/CastleStoryRework/compare/performance-v0.10.0...performance-v0.11.0) |
| 0.10.0 | renommage anglais (anciennement Perf) | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/performance-v0.10.0) · [comparer avec 0.9.3](https://github.com/KiwiSavage/CastleStoryRework/compare/perf-v0.9.3...performance-v0.10.0) |
| 0.9.3 | lien vers le Complete Pack dans la description | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/perf-v0.9.3) · [comparer avec 0.9.2](https://github.com/KiwiSavage/CastleStoryRework/compare/perf-v0.9.2...perf-v0.9.3) |
| 0.9.2 | textes selon la langue du jeu (code commun), marge libre agrandie loin des sauvegardes | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/perf-v0.9.2) · [comparer avec 0.9.1](https://github.com/KiwiSavage/CastleStoryRework/compare/perf-v0.9.1...perf-v0.9.2) |
| 0.9.1 | surveillance de la réserve Lua et travail après GC seulement | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/perf-v0.9.1) · [comparer avec 0.9.0](https://github.com/KiwiSavage/CastleStoryRework/compare/perf-v0.9.0...perf-v0.9.1) |
| 0.9.0 | suivi : en-tête du journal et rapport de bug | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/perf-v0.9.0) |

## Diagnostics

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.15.0 | renommage anglais (anciennement Diag) | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/diagnostics-v0.15.0) · [comparer avec 0.14.2](https://github.com/KiwiSavage/CastleStoryRework/compare/diag-v0.14.2...diagnostics-v0.15.0) |
| 0.14.2 | identifiants des plugins sans nom personnel | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/diag-v0.14.2) · [comparer avec 0.14.1](https://github.com/KiwiSavage/CastleStoryRework/compare/diag-v0.14.1...diag-v0.14.2) |
| 0.14.1 | touches réglables et mesures plus légères | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/diag-v0.14.1) · [comparer avec 0.14.0](https://github.com/KiwiSavage/CastleStoryRework/compare/diag-v0.14.0...diag-v0.14.1) |
| 0.14.0 | suivi : en-tête du journal et rapport de bug | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/diag-v0.14.0) |

## Weather

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.2.2 | volume de la météo en tête du menu F1 | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/weather-v0.2.2) · [comparer avec 0.2.1](https://github.com/KiwiSavage/CastleStoryRework/compare/weather-v0.2.1...weather-v0.2.2) |
| 0.2.1 | orages moins bruyants | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/weather-v0.2.1) · [comparer avec 0.2.0](https://github.com/KiwiSavage/CastleStoryRework/compare/weather-v0.2.0...weather-v0.2.1) |
| 0.2.0 | renommage anglais (anciennement Météo) | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/weather-v0.2.0) · [comparer avec 0.1.3](https://github.com/KiwiSavage/CastleStoryRework/compare/meteo-v0.1.3...weather-v0.2.0) |
| 0.1.3 | lien vers le Complete Pack dans la description | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/meteo-v0.1.3) · [comparer avec 0.1.2](https://github.com/KiwiSavage/CastleStoryRework/compare/meteo-v0.1.2...meteo-v0.1.3) |
| 0.1.2 | réglages présentés en tableaux dans la description | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/meteo-v0.1.2) · [comparer avec 0.1.1](https://github.com/KiwiSavage/CastleStoryRework/compare/meteo-v0.1.1...meteo-v0.1.2) |
| 0.1.1 | identifiants des plugins sans nom personnel | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/meteo-v0.1.1) · [comparer avec 0.1.0](https://github.com/KiwiSavage/CastleStoryRework/compare/meteo-v0.1.0...meteo-v0.1.1) |
| 0.1.0 | nouveau plugin de météo (pluie, orage, neige, brouillard) | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/meteo-v0.1.0) |

## Farming

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.1.1 | renommage anglais (anciennement Agriculture, non publié) | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/farming-v0.1.1) · [comparer avec 0.1.0](https://github.com/KiwiSavage/CastleStoryRework/compare/farming-v0.1.0...farming-v0.1.1) |
| 0.1.0 | nouveau plugin : champs de fibre (semis, pousse, récolte, resemis) | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/farming-v0.1.0) |

## Enemies

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.1.1 | renommage anglais (anciennement Ennemis, non publié) | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/enemies-v0.1.1) · [comparer avec 0.1.0](https://github.com/KiwiSavage/CastleStoryRework/compare/enemies-v0.1.0...enemies-v0.1.1) |
| 0.1.0 | nouveau plugin : le Voltron, Corruptron volant des vagues | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/enemies-v0.1.0) |

## Rival

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.1.1 | dépendance à Smarter Bricktrons (non publié) | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/rival-v0.1.1) · [comparer avec 0.1.0](https://github.com/KiwiSavage/CastleStoryRework/compare/rival-v0.1.0...rival-v0.1.1) |
| 0.1.0 | nouveau plugin : une faction rivale en Conquête solo | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/rival-v0.1.0) |

## Wardrobe

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.1.3 | points des invités en multijoueur | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/wardrobe-v0.1.3) · [comparer avec 0.1.2](https://github.com/KiwiSavage/CastleStoryRework/compare/wardrobe-v0.1.2...wardrobe-v0.1.3) |
| 0.1.2 | fenêtre de la garde-robe, bouton « Il manque N points », chapeaux d'Halloween en casque, « Tout retirer (tous) », paliers par mode, socle des variantes d'outils et de sacs | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/wardrobe-v0.1.2) · [comparer avec 0.1.1](https://github.com/KiwiSavage/CastleStoryRework/compare/wardrobe-v0.1.1...wardrobe-v0.1.2) |
| 0.1.1 | renommage anglais (anciennement Garderobe, non publié) | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/wardrobe-v0.1.1) · [comparer avec 0.1.0](https://github.com/KiwiSavage/CastleStoryRework/compare/wardrobe-v0.1.0...wardrobe-v0.1.1) |
| 0.1.0 | nouveau plugin : une garde-robe pour les Bricktrons, gagnée en jouant | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/wardrobe-v0.1.0) |

## Complete Pack

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 0.3.6 | Changed / Modifié | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/pack-v0.3.6) · [comparer avec 0.3.5](https://github.com/KiwiSavage/CastleStoryRework/compare/pack-v0.3.5...pack-v0.3.6) |
| 0.3.5 | Fixed / Corrigé, Changed / Modifié | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/pack-v0.3.5) · [comparer avec 0.3.4](https://github.com/KiwiSavage/CastleStoryRework/compare/pack-v0.3.4...pack-v0.3.5) |
| 0.3.4 | Added / Ajouté, Changed / Modifié | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/pack-v0.3.4) · [comparer avec 0.3.3](https://github.com/KiwiSavage/CastleStoryRework/compare/pack-v0.3.3...pack-v0.3.4) |
| 0.3.3 | Changed / Modifié | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/pack-v0.3.3) · [comparer avec 0.3.2](https://github.com/KiwiSavage/CastleStoryRework/compare/pack-v0.3.2...pack-v0.3.3) |
| 0.3.2 | Fixed / Corrigé | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/pack-v0.3.2) · [comparer avec 0.3.1](https://github.com/KiwiSavage/CastleStoryRework/compare/pack-v0.3.1...pack-v0.3.2) |
| 0.3.1 | Changed / Modifié | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/pack-v0.3.1) · [comparer avec 0.3.0](https://github.com/KiwiSavage/CastleStoryRework/compare/pack-v0.3.0...pack-v0.3.1) |
| 0.3.0 | Added / Ajouté, Fixed / Corrigé | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/pack-v0.3.0) · [comparer avec 0.2.0](https://github.com/KiwiSavage/CastleStoryRework/compare/pack-v0.2.0...pack-v0.3.0) |
| 0.2.0 | Changed / Modifié | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/pack-v0.2.0) · [comparer avec 0.1.2](https://github.com/KiwiSavage/CastleStoryRework/compare/pack-v0.1.2...pack-v0.2.0) |
| 0.1.2 | Changed / Modifié | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/pack-v0.1.2) · [comparer avec 0.1.1](https://github.com/KiwiSavage/CastleStoryRework/compare/pack-v0.1.1...pack-v0.1.2) |
| 0.1.1 | Changed / Modifié | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/pack-v0.1.1) · [comparer avec 0.1.0](https://github.com/KiwiSavage/CastleStoryRework/compare/pack-v0.1.0...pack-v0.1.1) |
| 0.1.0 | Added / Ajouté | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/pack-v0.1.0) |

## Configuration Manager

| Version | Contenu | Dans le dépôt |
|---|---|---|
| 19.1.0 | Added / Ajouté | [tag](https://github.com/KiwiSavage/CastleStoryRework/tree/configmanager-v19.1.0) |

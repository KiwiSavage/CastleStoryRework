[[English|Mod-Meteo]] · **Français**

# Weather — pluie, orage, neige, brouillard

*Anciennement **Météo** (`CastleStoryRework.Meteo.dll`, paquet `CastleStoryRework_Meteo`), renommé le 19 décembre 2026. Réglages et parties sont conservés.*

Un mod de météo. Il marche **seul** (aucun autre mod nécessaire) ou avec les autres mods Castle Story Rework.

Téléchargements : [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Weather/) ·
[Nexus Mods](https://www.nexusmods.com/castlestory/mods/10) ·
[Releases](https://github.com/KiwiSavage/CastleStoryRework/releases) — [[Tous les réglages|FR-Reglages-Meteo]]

![Des Bricktrons autour de leur cristal sous la pluie, reflétés dans une flaque](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/weather-pluie-cristal.jpg)

## Le temps qu'il fait
- **Pluie** : autour de la zone regardée, lumière plus sombre, bruit de pluie. Elle s'arrête sur les toits, le terrain,
  les arbres et les rochers (au sec sous un toit ou une île flottante), avec de petites éclaboussures.
- **Orage** : forte pluie, éclairs ramifiés avec un bref flash, tonnerre retardé selon la distance, éclairs dans les
  nuages. Purement visuel : rien n'est jamais touché. Les lanternes alliées s'allument pendant un orage fort.
- **Neige** sur les cartes d'hiver et enneigées, où la pluie et l'orage deviennent de la neige.
- **Brouillard** à l'aube, et **brume basse** dans les creux et sous les îles certains matins et après la pluie. Elle
  ne révèle jamais ce que cache le brouillard de guerre.

![Neige](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/weather-neige.jpg)

## Autour du temps
- **Sol mouillé** : sol et blocs foncent sous la pluie et sèchent en quelques minutes ; après une longue pluie, des
  flaques reflètent le ciel, les murs et les lanternes, et l'eau goutte des bords de toit.
- **Traces de pas** sous la pluie et sur le sol enneigé.
- **Vent** qui incline la pluie et la neige et courbe la fumée des feux ; **rafales** pendant l'orage ; nuages qui
  suivent la météo.
- **Bandeau** au début et à la fin d'un épisode, et petite **icône météo** tant que le temps ralentit les Bricktrons ou
  allume les lanternes (la survoler pour le détail).

![Reflets dans les flaques](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/weather-flaques-reflet.jpg)

## Rythme et effets sur le jeu
- 5 minutes de ciel clair après le chargement, puis environ un épisode toutes les 15 à 25 minutes de jeu, d'environ
  5 minutes. La météo suit la vitesse du jeu et s'arrête en pause. Jamais dans l'éditeur de cartes, le tutoriel ou les
  menus.
- La neige ralentit les personnages à pied de 15 % et l'orage de 10 % ; la pluie ne change rien. Chaque valeur peut
  être mise à 0.

## Touches
| Touche | Action |
|---|---|
| Ctrl+F7 | Météo suivante : Clair → Pluie → Orage → Neige → Brouillard → retour à l'automatique (hôte seulement) |

## Photosensibilité
Désactivez **EclairsFlash** (section *Rendu*) pour supprimer le flash des éclairs ; l'éclair lui-même reste.
*Assombrissement* règle l'assombrissement de la lumière.

## Compatibilité
- **Multijoueur** : chaque joueur doit avoir le mod pour voir la météo. L'hôte décide du temps et du ralentissement ;
  chacun garde ses propres réglages d'affichage. Un joueur sans le mod ne voit aucune météo, et l'hôte en est prévenu
  par un bandeau.
- **Sauvegardes** : la météo n'est pas sauvegardée et les vitesses sont enregistrées à leur valeur normale :
  désinstaller est sans risque.

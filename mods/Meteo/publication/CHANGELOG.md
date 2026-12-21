# Changelog — Castle Story Rework – Weather

Player-facing summary. Full technical log: `docs/CHANGELOG.md` in the GitHub repository.
Résumé pour les joueurs. Journal technique complet : `docs/CHANGELOG.md` dans le dépôt GitHub.

## 0.2.2
### Changed / Modifié
- The weather volume is now the first setting of Weather in the F1 menu (new *Son* section), and applies at once.
  Your previous value is kept.
  Le volume de la météo est désormais le premier réglage de Weather dans le menu F1 (nouvelle section *Son*), appliqué
  tout de suite. La valeur déjà réglée est conservée.

## 0.2.1
### Changed / Modifié
- Quieter storms: thunder and gusts are half as loud, and storm rain is no louder than ordinary rain. The volume can
  still be set with `VolumeSons`.
  Orages moins bruyants : tonnerre et rafales deux fois moins forts, et pluie d'orage pas plus forte que la pluie
  ordinaire. Le volume reste réglable avec `VolumeSons`.

## 0.2.0
### Changed / Modifié
- The mod is renamed **Weather** (package `CastleStoryRework_Weather`, file `CastleStoryRework.Weather.dll`).
  Your settings and saves are kept. **Installing by hand? Delete the old `CastleStoryRework.Meteo.dll`** from
  `BepInEx\plugins` (BepInEx ignores it, and the log now points it out). Mod managers: the old package
  `CastleStoryRework_Meteo` is deprecated, install this one instead.
  Le mod s'appelle désormais **Weather** (paquet `CastleStoryRework_Weather`, fichier `CastleStoryRework.Weather.dll`).
  Vos réglages et vos sauvegardes sont gardés. **Installation à la main ? Supprimez l'ancien `CastleStoryRework.Meteo.dll`**
  de `BepInEx\plugins` (BepInEx l'ignore, et le journal le signale désormais). Gestionnaires de mods : l'ancien
  paquet `CastleStoryRework_Meteo` est abandonné, installez celui-ci à la place.

## 0.1.3
### Changed / Modifié
- The description links to the Complete Pack, which installs every published Castle Story Rework mod at once.
  Nothing changes in game.
  La description renvoie au Complete Pack, qui installe d'un coup tous les mods Castle Story Rework publiés.
  Rien ne change en jeu.

## 0.1.2
### Changed / Modifié
- Clearer description: the settings are now listed in tables, by section, with their default value and range.
  Description plus claire : les réglages sont présentés en tableaux, par section, avec leur valeur par défaut et leur plage.
- New picture at the top of the description: Bricktrons around their crystal in the rain.
  Nouvelle image en tête de la description : des Bricktrons autour de leur cristal sous la pluie.

## 0.1.1
### Changed / Modifié
- Shared code update (bug report and settings carry-over used by all Castle Story Rework plugins).
  Mise à jour du code commun (rapport de bug et reprise des réglages utilisés par tous les plugins Castle Story Rework).

## 0.1.0
### Added / Ajouté
- Weather: rain, thunderstorms with lightning and thunder, snow (winter maps) and morning fog, about one episode
  every 15 to 25 minutes, with smooth transitions. Snow (-15 %) and storms (-10 %) slow characters; lanterns light up
  in storms. Everything can be turned off in F1; **Ctrl+F7** cycles the weather for testing. Saves keep normal speeds; in
  multiplayer, players need the plugin to see the weather and the host is told if one doesn't.
  Météo : pluie, orages avec éclairs et tonnerre, neige (cartes d'hiver) et brume du matin, environ un épisode toutes
  les 15 à 25 minutes, avec des transitions progressives. La neige (-15 %) et l'orage (-10 %) ralentissent les
  personnages ; les lanternes s'allument sous l'orage. Tout se désactive dans F1 ; **Ctrl+F7** fait défiler la météo pour tester. Les
  sauvegardes gardent des vitesses normales ; en multijoueur, il faut le plugin pour voir la météo et l'hôte est prévenu
  si un joueur ne l'a pas.
- Rain and snow stop on roofs, terrain and trees (dry under a roof or an island), with small splashes where drops land
  and at the feet of walking characters, close up. Visual only, can be turned off in F1.
  La pluie et la neige s'arrêtent sur les toits, le terrain et les arbres (au sec sous un toit ou une île), avec de
  petites éclaboussures là où tombent les gouttes et aux pieds des personnages qui marchent, de près. Purement visuel,
  désactivable dans F1.
- Low mist on some mornings and after rain: it lies in hollows and below the islands, drifts with the wind and clears
  up by 10 am. It never reveals what the fog of war hides. Can be tuned or turned off in F1.
  Brume basse certains matins et après la pluie : elle reste dans les creux et sous les îles, glisse avec le vent et se
  dissipe avant 10 h. Elle ne révèle rien de ce que cache le brouillard de guerre. Réglable ou désactivable dans F1.
- Wet footprints behind characters walking in the rain (longer-lasting and lighter in the snow), which fade after a few
  seconds; they replace the footstep splashes. Can be turned off in F1.
  Traces de pas mouillées derrière les personnages qui marchent sous la pluie (plus durables et plus claires dans la
  neige), qui s'effacent en quelques secondes ; elles remplacent les éclaboussures des pas. Désactivables dans F1.
- Pressed-in footprints on snowy ground in any weather, even without falling snow. Can be turned off in F1.
  Empreintes enfoncées sur un sol enneigé par tous les temps, même sans neige qui tombe. Désactivables dans F1.
- A shared wind tilts rain and snow and pushes the mist in the same direction, stronger in storms. Can be turned off
  in F1.
  Un vent commun incline la pluie et la neige et pousse la brume dans la même direction, plus fort sous l'orage.
  Désactivable dans F1.
- Clouds darken under rain and storms and drift with the wind; storms bring gusts (leaves or dust, a gust of wind) and
  bend the smoke of fires and chimneys. Each can be turned off in F1.
  Les nuages foncent sous la pluie et l'orage et défilent avec le vent ; l'orage apporte des rafales (feuilles ou
  poussière, souffle du vent) et couche la fumée des feux et des cheminées. Chaque effet se désactive dans F1.
- More spectacular storms: branching lightning, flashes that light up only the clouds with a muffled rumble, and some
  close strikes with an immediate crack (visual only, nothing is hit). Each can be tuned in F1.
  Orages plus spectaculaires : éclairs ramifiés, éclairs qui n'illuminent que les nuages avec un tonnerre sourd, et
  quelques impacts proches avec un claquement immédiat (purement visuel, rien n'est touché). Chaque effet se règle
  dans F1.
- A weather icon in the top-right corner while the weather slows Bricktrons; hover it for the details and the time
  left. Can be turned off in F1.
  Une icône de météo dans le coin supérieur droit tant que la météo ralentit les Bricktrons ; au survol, le détail et
  le temps restant. Désactivable dans F1.
- The weather icon now sits left of the game's right-hand icon bar instead of overlapping it.
  L'icône de la météo est maintenant à gauche de la barre d'icônes du bord droit du jeu, au lieu de la recouvrir.
- The ground and blocks darken in the rain and dry afterwards; puddles form on flat ground after a long rain, and water
  drips from roof edges during and just after the rain. Puddles dry up quickly when snow comes, and turning the weather
  off brings the original ground back at once. Visual only, each can be turned off in F1.
  Le sol et les blocs foncent sous la pluie puis sèchent ; des flaques se forment sur les sols plats après une longue
  pluie, et l'eau goutte des bords de toit pendant et juste après la pluie. Les flaques sèchent vite quand la neige
  arrive, et couper la météo rend tout de suite le sol d'origine. Purement visuel, chaque effet se désactive
  dans F1.
- Puddles are subtle and natural: they darken the wet ground (never lighter grey patches), with a soft irregular edge
  and a faint sky reflection by day, almost invisible at night; scattered, of very different sizes, rather in hollows
  and against walls, and they no longer spill over field rows or steps. New `OpaciteFlaques` setting (puddle strength) in F1.
  Les flaques sont discrètes et naturelles : elles assombrissent le sol mouillé (plus de taches gris clair), avec un
  bord doux et irrégulier et un léger reflet de ciel le jour, presque invisibles la nuit ; clairsemées, de tailles très
  différentes, plutôt dans les creux et contre les murs, et elles ne débordent plus sur les rangs des champs ni sur les
  marches. Nouveau réglage `OpaciteFlaques` (intensité des flaques) dans F1.
- Puddles now truly reflect the scene: sky, nearby walls, trees and, at night, lanterns, more clearly when seen at a
  low angle, rippling under the rain. New `RefletsReels` setting in F1 (off = lighter dark puddles; also used
  automatically on low quality or if the reflection costs too much). With fog of war, the reflection only shows the
  surroundings of puddles well inside the vision; puddles at the edge of the vision stay dark.
  Les flaques reflètent vraiment la scène : ciel, murs proches, arbres et, la nuit, les lanternes, plus nettement vues
  de biais, avec des rides sous la pluie. Nouveau réglage `RefletsReels` dans F1 (désactivé = flaques sombres plus
  légères ; aussi utilisées d'office en qualité basse ou si le reflet coûte trop cher). Avec le brouillard de guerre,
  le reflet ne montre que les abords des flaques bien dans la vision ; celles au bord de la vision restent sombres.

### Fixed / Corrigé
- No more rain or thunderstorms on snowy maps (winter biome, or snowy ground seen near the camera): they turn into
  snow. Can be turned off in F1.
  Plus de pluie ni d'orage sur les cartes enneigées (biome d'hiver, ou sol enneigé vu près de la caméra) : ils se
  changent en neige. Désactivable dans F1.
- Weather announcements follow the game language (they were in English for French players).
  Les annonces de météo suivent la langue du jeu (elles étaient en anglais chez les joueurs en français).

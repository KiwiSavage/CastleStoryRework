# Castle Story Rework — Meteo

*English below · [Français plus bas](#français)*

Weather plugin for **Castle Story v1.8.8** (BepInEx 5). It works alone or with the other Castle Story Rework mods.

![A Bricktron reflected in a puddle under the night rain / Un Bricktron reflété dans une flaque sous la pluie de nuit](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/weather-flaques-reflet.jpg)

## Features
- **Rain**: streaks of rain around the area you are looking at, darker and greyer light, rain sound. Rain stops on
  roofs, terrain, trees and rocks (dry under a roof, a bridge or a floating island) with small splashes where drops
  land; close up, walking characters leave wet footprints.
- **Thunderstorm**: heavy rain, stronger darkening, branching lightning bolts with a short flash, thunder delayed by
  distance. Some flashes light up only the clouds, with a muffled rumble; a few strikes land close by with an
  immediate crack (never closer than 20 blocks to the camera; visual only, nothing is hit).
  Allied lanterns light up as at night while the storm is strong.
- **Snow** (winter maps, and snowy maps even when their biome says otherwise): slow drifting flakes, colder light;
  snow stops on roofs too. On these cold maps, rain and storms turn into snow.
- **Fog**: mostly at dawn (4 to 9 am), it clears up by itself before 10 am.
- **Low mist**: on some mornings and after rain, mist lies in hollows and below the floating islands and drifts with
  the wind, then clears up by 10 am. Its shape never gives away what the fog of war hides.
- **Footprints**: characters walking in the rain leave wet footprints that fade after a few seconds (longer and
  lighter in the snow); only characters you can see leave them. On snowy ground, they leave pressed-in bluish
  footprints in any weather, even without falling snow.
- **Wet ground**: the ground and blocks darken in the rain and dry within a few minutes; after a long rain, discreet
  puddles form on some flat open ground (never over a drop) and reflect the sky, walls, trees and lanterns, with rings when drops fall in them, and water drips from roof edges
  during and just after the rain. Trees and rocks are not affected. Visual only, each can be turned off.
- **Wind**: a shared wind tilts rain and snow and pushes the mist and the smoke of fires and chimneys, more strongly
  in storms; its direction turns slowly. Can be turned off (vertical rain).
- **Sky and gusts**: clouds darken under rain and storms and drift with the wind; storms bring gusts (rain tilts
  further, leaves or dust fly, a gust of wind is heard). Each can be turned off.
- **Rhythm**: 5 minutes of clear sky after loading, then about one episode every 15 to 25 minutes of game time,
  lasting around 5 minutes, with 60-second transitions. The weather follows the game speed and stops when paused.
  A loaded save starts with a clear sky.
- **Gameplay**: snow slows walking characters (Bricktrons, Corruptrons…) by 15 % and storms by 10 % (at full
  intensity); rain changes nothing. Normal speeds are put back while the game saves, so saves keep normal speeds.
  All values can be set to 0.
- **Announcements**: a short banner at the top of the screen when the weather starts and ends (can be turned off).
- **Weather icon**: while the weather slows Bricktrons or lights the lanterns, a small icon sits in the top-right
  corner; hover it to see the weather, its exact effects and roughly how long it will last. It never blocks clicks.
- Never in the map editor, the tutorial or the menus.

## Keys
- **Ctrl+F7**: next weather (Clear → Rain → Storm → Snow → Fog → back to automatic), 5-second transition. Host only.

## Installation
- **Mod manager** (r2modman, Gale, Thunderstore Mod Manager): install *CastleStoryRework_Meteo*.
- **Manual**: install [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) next to `Castle Story.exe`,
  run the game once, then extract the zip in the game folder.

## Settings
`BepInEx\config\fr.kiwisavage.castlestoryrework.meteo.cfg`, or **F1** in game with
[BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager). Setting names are in French:
`MeteoActive` (on/off), one switch per game mode and per phenomenon, `Frequence`, `DureeMoyenneMinutes`,
`RalentissementNeige` / `RalentissementOrage` / `RalentissementPluie` (%), `LanternesSousOrage`,
`DensiteParticules`, `PluieArreteeParToits` (rain stopped by roofs), `Eclaboussures` (splashes, 0 to 2),
`EclaboussuresPas` (footstep splashes, when footprints are off), `TracesDePas` (footprints), `TracesSurNeige` (footprints on snowy
ground), `DureeTraces` (footprint duration), `Assombrissement`, `EclairsFlash` (turn off for photosensitivity), `EclairsRamifies` (branching lightning),
`EclairsDansLesNuages` (lightning in the clouds), `EclairsProches` (share of close strikes, %),
`PluieDevientNeigeSurNeige` (snow instead of rain on cold maps), `VolumeSons`, `Annonces`,
the `Brume` section for low mist (`BrumeBasse` on/off, `ChanceBrumeMatin` morning chance, `ChanceBrumeApresPluie`
chance after rain, `DureeBrumeApresPluieMinutes`, `HeureFinBrume` end hour, `DensiteBrume` density, `OpaciteBrume`
opacity, `BrumeSousLesIles` mist below islands), `Vent` (wind on/off), `ForceVentMax` (wind strength), `Rafales`
(gusts), `NuagesSelonMeteo` (clouds follow the weather) and `FumeesDansLeVent` (smoke in the wind),
the `SolMouille` section for wet ground (`DureeSechageMinutes` drying time, `SurfacesMouillees` darker wet ground,
`ForceSurfacesMouillees` its strength, `Flaques` puddles, `OpaciteFlaques` their strength, `RefletsReels` real reflections in puddles (off = lighter), `GouttesBordsDeToit` dripping roof edges),
`AccepterDemandesOrage` (lets another mod ask for a storm), `IconeMeteo` (weather icon) with `IconeDecalageX` /
`IconeDecalageY` (icon offset), and `ForcerMeteo` / `ForcerBrume` for testing.

## Compatibility
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**.
- **Multiplayer**: **every player needs the mod** to see the weather. The host decides the weather and the slowdown;
  each player keeps his own display settings (particles, splashes, footprints, mist density, darkening, wet ground, puddles, flashes, volume, banners). A player without the
  mod sees no weather, and the host gets a banner telling him so.
- **Saves**: the weather itself is not saved and speeds are saved at their normal values; uninstalling is safe.

## Reporting a bug
Press **Ctrl+F12** in game (left or right Ctrl): a folder `BepInEx\rapports\<date>` opens. Compress it and attach it to an issue:
https://github.com/KiwiSavage/CastleStoryRework/issues.

## License
MIT. Castle Story and its files belong to their owners (Sauropod Studio); this package contains none of them.

---

## Français

Plugin de météo pour **Castle Story v1.8.8** (BepInEx 5). Il s'utilise seul ou avec les autres mods Castle Story Rework.

### Fonctions
- **Pluie** : gouttes étirées autour de la zone regardée, lumière plus sombre et plus grise, bruit de pluie. La pluie
  s'arrête sur les toits, le terrain, les arbres et les rochers (au sec sous un toit, un pont ou une île flottante),
  avec de petites éclaboussures là où tombent les gouttes ; de près, les personnages qui marchent laissent des
  traces de pas mouillées.
- **Orage** : pluie forte, assombrissement plus marqué, éclairs ramifiés avec un bref flash, tonnerre décalé selon la
  distance. Certains éclairs n'illuminent que les nuages, avec un tonnerre sourd ; quelques-uns tombent tout près avec
  un claquement immédiat (jamais à moins de 20 blocs de la caméra ; purement visuel, rien n'est touché).
  Les lanternes alliées s'allument comme la nuit tant que l'orage est fort.
- **Neige** (cartes d'hiver, et cartes enneigées même si leur biome dit autre chose) : flocons lents qui ondulent,
  lumière plus froide ; la neige s'arrête aussi sur les toits. Sur ces cartes froides, la pluie et l'orage se changent
  en neige.
- **Brouillard** : surtout au lever du jour (de 4 h à 9 h), il se dissipe de lui-même avant 10 h.
- **Brume basse** : certains matins et après la pluie, une brume reste dans les creux et sous les îles flottantes,
  glisse avec le vent, puis se dissipe avant 10 h. Sa forme ne révèle jamais ce que cache le brouillard de guerre.
- **Traces de pas** : les personnages qui marchent sous la pluie laissent des traces mouillées qui s'effacent en
  quelques secondes (plus longues et plus claires dans la neige) ; seuls les personnages visibles en laissent. Sur un
  sol enneigé, ils laissent des empreintes enfoncées et bleutées par tous les temps, même sans neige qui tombe.
- **Sol mouillé** : le sol et les blocs foncent sous la pluie et sèchent en quelques minutes ; après une longue pluie,
  des flaques se forment par endroits sur les sols plats dégagés (jamais au bord d'un vide) et reflètent le ciel, les murs, les arbres et les lanternes, avec des anneaux quand les gouttes y
  tombent, et l'eau goutte des bords de toit pendant et juste après la pluie. Arbres et rochers ne changent pas.
  Purement visuel, chaque effet se désactive.
- **Vent** : un vent commun incline la pluie et la neige et pousse la brume et la fumée des feux et des cheminées, plus
  fort sous l'orage ; sa direction tourne lentement. Désactivable (pluie verticale).
- **Ciel et rafales** : les nuages foncent sous la pluie et l'orage et défilent avec le vent ; l'orage apporte des
  rafales (pluie plus couchée, feuilles ou poussière qui volent, souffle du vent). Chaque effet se désactive.
- **Rythme** : 5 minutes de ciel clair après le chargement, puis environ un épisode toutes les 15 à 25 minutes de jeu,
  d'environ 5 minutes, avec des transitions de 60 secondes. La météo suit la vitesse du jeu et s'arrête en pause.
  Une sauvegarde rechargée repart au ciel clair.
- **Effets de jeu** : la neige ralentit les personnages qui marchent (Bricktrons, Corruptrons…) de 15 % et l'orage de
  10 % (à pleine intensité) ; la pluie ne change rien. Les vitesses normales sont remises pendant la sauvegarde : les
  parties gardent des vitesses normales. Toutes les valeurs peuvent être mises à 0.
- **Annonces** : un petit bandeau en haut de l'écran au début et à la fin d'un épisode (désactivable).
- **Icône de météo** : tant que la météo ralentit les Bricktrons ou allume les lanternes, une petite icône reste dans
  le coin supérieur droit ; au survol, le temps qu'il fait, ses effets exacts et sa durée approximative. Elle ne bloque
  jamais les clics.
- Jamais dans l'éditeur de cartes, le tutoriel ni les menus.

### Touches
- **Ctrl+F7** : météo suivante (Clair → Pluie → Orage → Neige → Brouillard → retour à l'automatique), transition de 5 s.
  Hôte seulement.

### Installation
- **Gestionnaire de mods** (r2modman, Gale, Thunderstore Mod Manager) : installer *CastleStoryRework_Meteo*.
- **À la main** : installer [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) à côté de
  `Castle Story.exe`, lancer le jeu une fois, puis extraire le zip dans le dossier du jeu.

### Réglages
`BepInEx\config\fr.kiwisavage.castlestoryrework.meteo.cfg`, ou **F1** en jeu avec
[BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager) : `MeteoActive`, un réglage
par mode de jeu et par phénomène, `Frequence`, `DureeMoyenneMinutes`, `RalentissementNeige` / `RalentissementOrage` /
`RalentissementPluie` (%), `LanternesSousOrage`, `DensiteParticules`, `PluieArreteeParToits` (pluie arrêtée par les
toits), `Eclaboussures` (0 à 2), `EclaboussuresPas` (éclaboussures des pas, si les traces sont coupées), `TracesDePas` (traces de pas), `TracesSurNeige` (traces sur sol
enneigé), `DureeTraces` (durée des traces), `Assombrissement`, `EclairsFlash` (à couper en
cas de photosensibilité), `EclairsRamifies` (éclairs ramifiés), `EclairsDansLesNuages` (éclairs dans les nuages),
`EclairsProches` (part des impacts proches, %), `PluieDevientNeigeSurNeige` (neige au lieu de pluie sur carte froide),
`VolumeSons`, `Annonces`, la section `Brume` pour la brume basse (`BrumeBasse`, `ChanceBrumeMatin`, `ChanceBrumeApresPluie`,
`DureeBrumeApresPluieMinutes`, `HeureFinBrume`, `DensiteBrume`, `OpaciteBrume`, `BrumeSousLesIles`), `Vent` (vent
actif ou non), `ForceVentMax` (force du vent), `Rafales`, `NuagesSelonMeteo` (nuages selon la météo) et
`FumeesDansLeVent` (fumées dans le vent), la section `SolMouille` pour le sol mouillé (`DureeSechageMinutes` durée du
séchage, `SurfacesMouillees` sol plus foncé, `ForceSurfacesMouillees` sa force, `Flaques`, `OpaciteFlaques` leur intensité, `RefletsReels` reflets réels des flaques (désactivé = plus léger), `GouttesBordsDeToit` gouttes
des bords de toit), `AccepterDemandesOrage` (laisse un autre mod demander un orage), `IconeMeteo` (icône de météo) avec `IconeDecalageX` /
`IconeDecalageY` (décalage de l'icône), et
`ForcerMeteo` / `ForcerBrume` pour tester.

### Compatibilité
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**.
- **Multijoueur** : **tous les joueurs doivent avoir le mod** pour voir la météo. L'hôte décide de la météo et du
  ralentissement ; chacun garde ses propres réglages d'affichage (particules, éclaboussures, traces, densité de la brume, assombrissement, sol mouillé, flaques, flashs, volume,
  bandeaux). Un joueur sans le mod ne voit aucune météo et l'hôte en est
  prévenu par un bandeau.
- **Sauvegardes** : la météo n'est pas enregistrée et les vitesses le sont à leur valeur normale ; on peut
  désinstaller sans risque.

### Signaler un bug
**Ctrl+F12** en jeu (Ctrl gauche ou droit) : un dossier `BepInEx\rapports\<date>` s'ouvre. Le compresser et le joindre à un ticket :
https://github.com/KiwiSavage/CastleStoryRework/issues.

### Licence
MIT. Castle Story et ses fichiers appartiennent à leurs ayants droit (Sauropod Studio) ; ce paquet n'en contient aucun.

# Castle Story Rework — Weather

*English below · [Français plus bas](#français)*

> **Renamed in 0.2.0:** formerly *CastleStoryRework_Meteo*. Settings and saves are kept. Mod manager: uninstall the old *CastleStoryRework_Meteo* package and install *CastleStoryRework_Weather*.
> Manual install: delete the old `CastleStoryRework.Meteo.dll`.

Weather plugin for **Castle Story v1.8.8** (BepInEx 5). It works alone or with the other Castle Story Rework mods.

![Bricktrons around their crystal in the rain, reflected in a puddle / Des Bricktrons autour de leur cristal sous la pluie, reflétés dans une flaque](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/weather-pluie-cristal.jpg)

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
- **Want every mod at once?** The [Complete Pack](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/) installs all the published Castle Story Rework mods, with BepInEx, in one go.
- **Mod manager** (r2modman, Gale, Thunderstore Mod Manager): install *CastleStoryRework_Weather*.
- **Manual**: install [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) next to `Castle Story.exe`,
  run the game once, then extract the zip in the game folder.

## Settings
`BepInEx\config\fr.kiwisavage.castlestoryrework.meteo.cfg`, or **F1** in game with
[BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager). Setting names are in French;
the tables below give them by section, with their default value. "Local" settings only change your own screen.

**Son** (sound, local)
| Setting | Default | Range | Effect |
|---|---|---|---|
| `VolumeSons` | 0.7 | 0 to 1 | Volume of all weather sounds: rain, thunder and wind gusts (0 = silent). Applies at once. |

**Meteo** (general)
| Setting | Default | Range | Effect |
|---|---|---|---|
| `MeteoActive` | on | | Turns the whole mod on or off. |
| `ModeBacASable` / `ModeConquete` / `ModeInvasion` / `ModeAutres` | on | | Weather in sandbox, conquest, invasion and other modes. |
| `Frequence` | 1 | 0.25 to 3 | How often episodes come (1 = one every 15 to 25 min of game time). |
| `DureeMoyenneMinutes` | 5 | 1 to 20 | Average length of an episode at full strength, in minutes. |
| `DelaiInitialMinutes` | 5 | 0 to 30 | Clear sky after loading a game, before the first episode. |
| `TransitionSecondes` | 60 | 10 to 180 | Length of the fade in and fade out of an episode. |
| `SelonBiome` | on | | Snow only on winter maps, no fog in the desert. |
| `PluieDevientNeigeSurNeige` | on | | Snow instead of rain on cold, snowy maps. |
| `AccepterDemandesOrage` | on | | Lets another mod ask for a storm. |

**Phenomenes** (phenomena)
| Setting | Default | Range | Effect |
|---|---|---|---|
| `Pluie` / `Orage` / `Neige` / `Brouillard` | on | | Rain, storm, snow and fog can each be turned off. |
| `IntensiteMax` | 1 | 0.2 to 1 | Maximum strength of an episode. |

**EffetsDeJeu** (gameplay effects)
| Setting | Default | Range | Effect |
|---|---|---|---|
| `RalentissementNeige` | 15 | 0 to 50 % | Walking and running slowdown under snow. |
| `RalentissementOrage` | 10 | 0 to 50 % | Slowdown under a storm. |
| `RalentissementPluie` | 0 | 0 to 50 % | Slowdown under rain. |
| `LanternesSousOrage` | on | | Allied lanterns light up during a strong storm. |

**Rendu** (display, local)
| Setting | Default | Range | Effect |
|---|---|---|---|
| `DensiteParticules` | 1 | 0 to 2 | Number of raindrops and snowflakes. |
| `Assombrissement` | 1 | 0 to 1 | How much the sky and light darken (0 = game light unchanged). |
| `PluieArreteeParToits` | on | | Rain and snow stop on roofs, trees and rocks. |
| `Eclaboussures` | 1 | 0 to 2 | Splashes on the ground. |
| `EclaboussuresPas` | on | | Footstep splashes, when footprints are off. |
| `TracesDePas` / `TracesSurNeige` | on | | Wet footprints, footprints on snowy ground. |
| `DureeTraces` | 6 | 2 to 15 s | How long footprints stay. |
| `EclairsFlash` | on | | Lightning flash: **turn off for photosensitivity** (the bolt stays). |
| `EclairsRamifies` / `EclairsDansLesNuages` | on | | Branching lightning, lightning inside the clouds. |
| `EclairsProches` | 15 | 0 to 50 % | Share of close strikes. |
| `Annonces` | on | | 5 s banner at the start and end of each episode. |

**Interface** (local)
| Setting | Default | Range | Effect |
|---|---|---|---|
| `IconeMeteo` | on | | Weather icon in a corner of the screen. |
| `IconeDecalageX` / `IconeDecalageY` | 0 | pixels | Icon offset. |

**Brume** (low mist)
| Setting | Default | Range | Effect |
|---|---|---|---|
| `BrumeBasse` | on | | Mist between and below the islands. |
| `ChanceBrumeMatin` | 60 | 0 to 100 % | Chance of morning mist. |
| `ChanceBrumeApresPluie` | 50 | 0 to 100 % | Chance of light mist after rain. |
| `DureeBrumeApresPluieMinutes` | 4 | 1 to 15 | Length of the mist after rain. |
| `HeureFinBrume` | 10 | 8 to 12 | Game hour when the morning mist is gone. |
| `DensiteBrume` / `OpaciteBrume` | 1 | 0 to 2 | Number and thickness of the mist banks (local). |
| `BrumeSousLesIles` | on | | Sea of mist below the islands (local). |

**CielEtVent** (sky and wind)
| Setting | Default | Range | Effect |
|---|---|---|---|
| `Vent` | on | | Wind. |
| `ForceVentMax` | 1 | 0 to 2 | Wind strength. |
| `Rafales` | on | | Gusts during storms and heavy rain. |
| `NuagesSelonMeteo` | on | | Clouds follow the weather. |
| `FumeesDansLeVent` | on | | Smoke bends in the wind. |

**SolMouille** (wet ground)
| Setting | Default | Range | Effect |
|---|---|---|---|
| `DureeSechageMinutes` | 3 | 1 to 15 | Drying time after the rain. |
| `SurfacesMouillees` | on | | Ground and blocks get darker when wet. |
| `ForceSurfacesMouillees` | 1 | 0 to 1.5 | Strength of that darkening. |
| `Flaques` | on | | Puddles on flat surfaces after a long rain. |
| `OpaciteFlaques` | 1 | 0 to 1.5 | Strength of the puddles. |
| `RefletsReels` | on | | Real reflections in puddles (off = lighter on the computer). |
| `GouttesBordsDeToit` | on | | Water dripping from roof edges. |

**Test**: `ForcerMeteo` and `ForcerBrume` force a weather or the mist, `ToucheMeteoSuivante` is the key for the next
weather; the other settings of this section are for troubleshooting.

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

> **Renommé en 0.2.0 :** anciennement *CastleStoryRework_Meteo*. Réglages et sauvegardes sont gardés. Gestionnaire de mods : désinstallez l'ancien
> paquet *CastleStoryRework_Meteo* et installez *CastleStoryRework_Weather*. Installation à la main : supprimez l'ancienne `CastleStoryRework.Meteo.dll`.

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
- **Tous les mods d'un coup ?** Le [Complete Pack](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/) installe en une fois tous les mods Castle Story Rework publiés, avec BepInEx.
- **Gestionnaire de mods** (r2modman, Gale, Thunderstore Mod Manager) : installer *CastleStoryRework_Weather*.
- **À la main** : installer [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) à côté de
  `Castle Story.exe`, lancer le jeu une fois, puis extraire le zip dans le dossier du jeu.

### Réglages
`BepInEx\config\fr.kiwisavage.castlestoryrework.meteo.cfg`, ou **F1** en jeu avec
[BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager). Les tableaux donnent les
réglages par section, avec leur valeur par défaut. Les réglages « locaux » ne changent que votre écran.

**Son** (local)
| Réglage | Défaut | Plage | Effet |
|---|---|---|---|
| `VolumeSons` | 0,7 | 0 à 1 | Volume de tous les sons de la météo : pluie, tonnerre et rafales (0 = silence). Appliqué tout de suite. |

**Meteo** (général)
| Réglage | Défaut | Plage | Effet |
|---|---|---|---|
| `MeteoActive` | oui | | Active ou coupe tout le mod. |
| `ModeBacASable` / `ModeConquete` / `ModeInvasion` / `ModeAutres` | oui | | Météo en bac à sable, conquête, invasion et autres modes. |
| `Frequence` | 1 | 0,25 à 3 | Fréquence des épisodes (1 = un toutes les 15 à 25 min de jeu). |
| `DureeMoyenneMinutes` | 5 | 1 à 20 | Durée moyenne d'un épisode à pleine intensité, en minutes. |
| `DelaiInitialMinutes` | 5 | 0 à 30 | Ciel clair après le chargement d'une partie, avant le premier épisode. |
| `TransitionSecondes` | 60 | 10 à 180 | Durée de la montée et de la descente d'un épisode. |
| `SelonBiome` | oui | | Neige seulement sur les cartes d'hiver, pas de brouillard dans le désert. |
| `PluieDevientNeigeSurNeige` | oui | | Neige au lieu de pluie sur les cartes froides et enneigées. |
| `AccepterDemandesOrage` | oui | | Laisse un autre mod demander un orage. |

**Phenomenes** (phénomènes)
| Réglage | Défaut | Plage | Effet |
|---|---|---|---|
| `Pluie` / `Orage` / `Neige` / `Brouillard` | oui | | Chaque phénomène peut être coupé. |
| `IntensiteMax` | 1 | 0,2 à 1 | Intensité maximale d'un épisode. |

**EffetsDeJeu** (effets sur le jeu)
| Réglage | Défaut | Plage | Effet |
|---|---|---|---|
| `RalentissementNeige` | 15 | 0 à 50 % | Ralentissement de la marche et de la course sous la neige. |
| `RalentissementOrage` | 10 | 0 à 50 % | Ralentissement sous l'orage. |
| `RalentissementPluie` | 0 | 0 à 50 % | Ralentissement sous la pluie. |
| `LanternesSousOrage` | oui | | Les lanternes alliées s'allument pendant un orage fort. |

**Rendu** (affichage, local)
| Réglage | Défaut | Plage | Effet |
|---|---|---|---|
| `DensiteParticules` | 1 | 0 à 2 | Nombre de gouttes et de flocons. |
| `Assombrissement` | 1 | 0 à 1 | Assombrissement du ciel et de la lumière (0 = lumière du jeu inchangée). |
| `PluieArreteeParToits` | oui | | La pluie et la neige s'arrêtent sur les toits, les arbres et les rochers. |
| `Eclaboussures` | 1 | 0 à 2 | Éclaboussures au sol. |
| `EclaboussuresPas` | oui | | Éclaboussures des pas, si les traces sont coupées. |
| `TracesDePas` / `TracesSurNeige` | oui | | Traces de pas mouillées, traces sur sol enneigé. |
| `DureeTraces` | 6 | 2 à 15 s | Durée des traces de pas. |
| `EclairsFlash` | oui | | Flash des éclairs : **à couper en cas de photosensibilité** (l'éclair reste visible). |
| `EclairsRamifies` / `EclairsDansLesNuages` | oui | | Éclairs ramifiés, éclairs dans les nuages. |
| `EclairsProches` | 15 | 0 à 50 % | Part des impacts proches. |
| `Annonces` | oui | | Bandeau de 5 s au début et à la fin de chaque épisode. |

**Interface** (local)
| Réglage | Défaut | Plage | Effet |
|---|---|---|---|
| `IconeMeteo` | oui | | Icône de météo dans un coin de l'écran. |
| `IconeDecalageX` / `IconeDecalageY` | 0 | pixels | Décalage de l'icône. |

**Brume** (brume basse)
| Réglage | Défaut | Plage | Effet |
|---|---|---|---|
| `BrumeBasse` | oui | | Brume entre les îles et sous elles. |
| `ChanceBrumeMatin` | 60 | 0 à 100 % | Chance de brume le matin. |
| `ChanceBrumeApresPluie` | 50 | 0 à 100 % | Chance d'une brume légère après la pluie. |
| `DureeBrumeApresPluieMinutes` | 4 | 1 à 15 | Durée de la brume d'après la pluie. |
| `HeureFinBrume` | 10 | 8 à 12 | Heure du jeu où la brume du matin a disparu. |
| `DensiteBrume` / `OpaciteBrume` | 1 | 0 à 2 | Nombre et épaisseur des nappes (local). |
| `BrumeSousLesIles` | oui | | Mer de brume sous les îles (local). |

**CielEtVent** (ciel et vent)
| Réglage | Défaut | Plage | Effet |
|---|---|---|---|
| `Vent` | oui | | Vent. |
| `ForceVentMax` | 1 | 0 à 2 | Force du vent. |
| `Rafales` | oui | | Rafales pendant les orages et les fortes pluies. |
| `NuagesSelonMeteo` | oui | | Les nuages suivent la météo. |
| `FumeesDansLeVent` | oui | | Les fumées penchent dans le vent. |

**SolMouille** (sol mouillé)
| Réglage | Défaut | Plage | Effet |
|---|---|---|---|
| `DureeSechageMinutes` | 3 | 1 à 15 | Durée du séchage après la pluie. |
| `SurfacesMouillees` | oui | | Le sol et les blocs foncent quand ils sont mouillés. |
| `ForceSurfacesMouillees` | 1 | 0 à 1,5 | Force de cet assombrissement. |
| `Flaques` | oui | | Flaques sur les surfaces planes après une longue pluie. |
| `OpaciteFlaques` | 1 | 0 à 1,5 | Intensité des flaques. |
| `RefletsReels` | oui | | Reflets réels dans les flaques (désactivé = plus léger pour l'ordinateur). |
| `GouttesBordsDeToit` | oui | | Gouttes qui tombent des bords de toit. |

**Test** : `ForcerMeteo` et `ForcerBrume` forcent une météo ou la brume, `ToucheMeteoSuivante` est la touche de la
météo suivante ; les autres réglages de cette section servent au dépannage.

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

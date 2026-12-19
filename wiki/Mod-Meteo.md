**English** · [[Français|FR-Mod-Meteo]]

# Weather — rain, storms, snow, fog

*Formerly **Meteo** (`CastleStoryRework.Meteo.dll`, package `CastleStoryRework_Meteo`), renamed on 19 December 2026. Settings and saves are kept.*

A weather mod. It works **alone** (no other mod needed) or with the other Castle Story Rework mods.

Downloads: [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Weather/) ·
[Nexus Mods](https://www.nexusmods.com/castlestory/mods/10) ·
[Releases](https://github.com/KiwiSavage/CastleStoryRework/releases) — [[All settings|Settings-Meteo]]

![Bricktrons around their crystal in the rain, reflected in a puddle](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/weather-pluie-cristal.jpg)

## Weather
- **Rain**: rain around the area you are looking at, darker light, rain sound. It stops on roofs, terrain, trees and
  rocks (dry under a roof or a floating island), with small splashes.
- **Thunderstorm**: heavy rain, branching lightning with a short flash, thunder delayed by distance, some flashes inside
  the clouds. Visual only: nothing is ever hit. Allied lanterns light up while the storm is strong.
- **Snow** on winter and snowy maps, where rain and storms turn into snow.
- **Fog** at dawn, and **low mist** in hollows and below the islands on some mornings and after rain. It never reveals
  what the fog of war hides.

![Snow](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/weather-neige.jpg)

## Around the weather
- **Wet ground**: ground and blocks darken in the rain and dry within minutes; after a long rain, puddles reflect the
  sky, walls and lanterns, and water drips from roof edges.
- **Footprints** in the rain and on snowy ground.
- **Wind** that tilts rain and snow and bends the smoke of fires; **gusts** in storms; clouds that follow the weather.
- **Banner** when an episode starts and ends, and a small **weather icon** while the weather slows Bricktrons or lights
  the lanterns (hover it for details).

![Puddle reflections](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/weather-flaques-reflet.jpg)

## Rhythm and effects on play
- 5 minutes of clear sky after loading, then about one episode every 15 to 25 minutes of game time, lasting around
  5 minutes. The weather follows the game speed and stops when paused. Never in the map editor, tutorial or menus.
- Snow slows walking characters by 15 % and storms by 10 %; rain changes nothing. Every value can be set to 0.

## Keys
| Key | Action |
|---|---|
| Ctrl+F7 | Next weather: Clear → Rain → Storm → Snow → Fog → back to automatic (host only) |

## Photosensitivity
Turn off **EclairsFlash** (section *Rendu*) to remove the lightning flash; the bolt itself stays. *Assombrissement*
sets how much the light darkens.

## Compatibility
- **Multiplayer**: every player needs the mod to see the weather. The host decides the weather and the slowdown; each
  player keeps their own display settings. A player without the mod sees no weather, and the host gets a banner saying
  so.
- **Saves**: the weather is not saved and speeds are saved at their normal values: uninstalling is safe.

# Castle Story Rework

**English** · [Français](README.fr.md)

<!-- versions:debut -->
[![Smarter Bricktrons 0.43.2](https://img.shields.io/badge/Smarter%20Bricktrons-0.43.2-2f6fb3)](VERSIONS.md#smarter-bricktrons) [![Logistics 0.2.3](https://img.shields.io/badge/Logistics-0.2.3-a0703c)](VERSIONS.md#logistics) [![Arcane 0.3.4](https://img.shields.io/badge/Arcane-0.3.4-7b3fb3)](VERSIONS.md#arcane) [![Performance 0.11.0](https://img.shields.io/badge/Performance-0.11.0-2e8b57)](VERSIONS.md#performance) [![Diagnostics 0.15.0](https://img.shields.io/badge/Diagnostics-0.15.0-6c757d)](VERSIONS.md#diagnostics) [![Weather 0.2.2](https://img.shields.io/badge/Weather-0.2.2-4a90b8)](VERSIONS.md#weather) [![Wardrobe 0.1.3](https://img.shields.io/badge/Wardrobe-0.1.3-b5527f)](VERSIONS.md#wardrobe) [![Complete Pack 0.3.6](https://img.shields.io/badge/Complete%20Pack-0.3.6-b8860b)](VERSIONS.md#complete-pack) [![Configuration Manager 19.1.0](https://img.shields.io/badge/Configuration%20Manager-19.1.0-34495e)](VERSIONS.md#configuration-manager)
<!-- versions:fin -->
[![Checks](https://github.com/KiwiSavage/CastleStoryRework/actions/workflows/verifications.yml/badge.svg?branch=development)](https://github.com/KiwiSavage/CastleStoryRework/actions/workflows/verifications.yml) [![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

**Mods to bring Castle Story back to life**: smarter Bricktrons, a smoother game, new content.

> [!TIP]
> **Want everything at once?** The **Complete Pack** installs all the published mods (Smarter Bricktrons, Logistics, Arcane,
> Weather, Performance, Wardrobe) with BepInEx and the F1 settings menu, in one download: [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/) ·
> [Nexus Mods](https://www.nexusmods.com/castlestory/mods/11) · [Releases](../../releases).

> **The game:** [Castle Story on Steam](https://store.steampowered.com/app/227860/Castle_Story/) ·
> developed and published by [Sauropod Studio](https://store.steampowered.com/developer/sauropodstudio) (Montreal) ·
> [Wikipedia](https://en.wikipedia.org/wiki/Castle_Story).
> **Unofficial** fan project, not affiliated with or endorsed by the studio.

| | |
|:---:|:---:|
| ![Snow (Weather)](docs/captures/weather-neige.jpg) | ![Wheelbarrows (Logistics)](docs/captures/logistics-brouettes.jpg) |
| *Weather: snow* | *Logistics: wheelbarrows* |
| ![Puddles reflecting the sky (Weather)](docs/captures/weather-flaques-reflet.jpg) | ![Blue crystal (Arcane)](docs/captures/arcane-cristal-bleu.jpg) |
| *Weather: puddles after the rain* | *Arcane: the blue crystal* |

---

## What is it?

[Castle Story](https://store.steampowered.com/app/227860/Castle_Story/) is a voxel castle-building game by the
Montreal studio [Sauropod Studio](https://store.steampowered.com/developer/sauropodstudio), funded on Kickstarter in
2012 and released on 17 August 2017. The studio ceased operations in 2019 and the game is no longer updated. It suffers
from flaws that were never fixed: Bricktrons standing idle doing nothing, priorities that barely matter, regular
freezes on large maps.

This project fixes them with **[BepInEx](https://github.com/BepInEx/BepInEx) plugins**, which modify the game in
memory at launch: **no original game file is modified**, and you uninstall by removing a DLL (details in
[Transparency](#transparency)). You need to own Castle Story on Steam; this repository contains no game files.

The project is developed in French: code, logs and in-game settings (F1 menu) are in French. Bug reports in English
are welcome.

## The mods

| | Mod | For whom | In short | ★ Thunderstore |
|---|---|---|---|---|
| <img src="mods/Pack/publication/icon.png" width="64"> | **[Complete Pack](mods/Pack/publication/README.md)** | All players | **Everything below in one install** (except Diagnostics): Smarter Bricktrons, Logistics, Arcane, Weather, Performance and Wardrobe, with BepInEx and the F1 menu. The simplest way to start: [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/), [Nexus Mods](https://www.nexusmods.com/castlestory/mods/11). | [![Thunderstore likes](https://img.shields.io/thunderstore/likes/KiwiSavage/CastleStoryRework_CompletePack?label=%E2%98%85&color=e0a800)](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/) |
| <img src="mods/AI/publication/icon.png" width="64"> | **[Smarter Bricktrons](mods/AI/publication/README.md)** | All players | Bricktrons that get back to work, tasks chosen by distance and access, priorities ×10, stuck Bricktrons detected (F7), speeds up to ×4. Base of the two content mods below. | [![Thunderstore likes](https://img.shields.io/thunderstore/likes/KiwiSavage/CastleStoryRework_SmarterBricktrons?label=%E2%98%85&color=e0a800)](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/) |
| <img src="mods/Logistique/publication/icon.png" width="64"> | **[Logistics](mods/Logistique/publication/README.md)** | All players (requires Smarter Bricktrons) | New content: **ladders** and half-ladders you can climb while carrying, **wheelbarrows** and their shelter. | [![Thunderstore likes](https://img.shields.io/thunderstore/likes/KiwiSavage/CastleStoryRework_Logistics?label=%E2%98%85&color=e0a800)](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Logistics/) |
| <img src="mods/Magique/publication/icon.png" width="64"> | **[Arcane](mods/Magique/publication/README.md)** | All players (requires Smarter Bricktrons) | New content: **blue crystals**, **magic furnace**, **teleportation portals**, glowing pallets. | [![Thunderstore likes](https://img.shields.io/thunderstore/likes/KiwiSavage/CastleStoryRework_Arcane?label=%E2%98%85&color=e0a800)](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Arcane/) |
| <img src="mods/Meteo/publication/icon.png" width="64"> | **[Weather](mods/Meteo/publication/README.md)** | All players | **Rain**, **thunderstorms** with lightning, **snow** on winter maps, **fog** and low mist, wet footprints and **puddles that reflect the scene**, layered on the day/night cycle. Snow and storms slow characters a little. Standalone, does not need Smarter Bricktrons. | [![Thunderstore likes](https://img.shields.io/thunderstore/likes/KiwiSavage/CastleStoryRework_Weather?label=%E2%98%85&color=e0a800)](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Weather/) |
| <img src="mods/Garderobe/publication/icon.png" width="64"> | **[Wardrobe](mods/Garderobe/publication/README.md)** | All players (requires Smarter Bricktrons) | **Dress your Bricktrons** with items earned by playing: Invasion and Conquest points unlock two paths of five outfits (Halloween hats from the game, tints, bags and candy bags), from a "Wardrobe" window and the Bricktron's action wheel. Cosmetic only. | [![Thunderstore likes](https://img.shields.io/thunderstore/likes/KiwiSavage/CastleStoryRework_Wardrobe?label=%E2%98%85&color=e0a800)](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Wardrobe/) |
| ![Coming soon](https://img.shields.io/badge/-Coming%20soon-e0a800) | **Logistics: wheelbarrow orders** | All players (requires Smarter Bricktrons) | Planned: a right-click wheel for the wheelbarrow with three orders: **wait until it is full before emptying**, **leave it here** and **empty it now**. Not available yet. | |
| <img src="mods/Perf/publication/icon.png" width="64"> | **[Performance](mods/Perf/publication/README.md)** | All players | Fewer freezes and faster loading, without changing gameplay: better Lua memory management, GameAnalytics statistics turned off. | [![Thunderstore likes](https://img.shields.io/thunderstore/likes/KiwiSavage/CastleStoryRework_Performance?label=%E2%98%85&color=e0a800)](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Performance/) |
| <img src="mods/Diag/publication/icon.png" width="64"> | **[Diagnostics](mods/Diag/publication/README.md)** | Troubleshooting tool | Measures freezes and memory (F10, F11, F8). **Install it only if asked to in a bug report**, then remove it. | [![Thunderstore likes](https://img.shields.io/thunderstore/likes/KiwiSavage/CastleStoryRework_Diagnostics?label=%E2%98%85&color=e0a800)](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Diagnostics/) |

The mods install separately: you can take Performance alone, Smarter Bricktrons + Performance, or Smarter Bricktrons + Logistics + Arcane + Performance, or all
of them at once with the Complete Pack.
Logistics, Arcane and Wardrobe need Smarter Bricktrons; Smarter Bricktrons alone does not change the game's content. Each one has its own page (in English,
then French) with its features, its settings (F1 in game) and its compatibility (multiplayer, saves).

> **Renamed in December 2026:** AI → Smarter Bricktrons, Logistique → Logistics, Magique → Arcane, Météo → Weather,
> Perf → Performance, Diag → Diagnostics. Settings and saves are kept; when updating by hand, delete the old
> `CastleStoryRework.<old name>.dll` (the log warns you if one is left).

## Installing

> **Available** on [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/), [Nexus Mods](https://www.nexusmods.com/castlestory/mods/5) and the [Releases](../../releases) page:
> Smarter Bricktrons ([Nexus](https://www.nexusmods.com/castlestory/mods/5)), Logistics ([Nexus](https://www.nexusmods.com/castlestory/mods/6)), Arcane ([Nexus](https://www.nexusmods.com/castlestory/mods/7)),
> Performance ([Nexus](https://www.nexusmods.com/castlestory/mods/8)), Diagnostics ([Nexus](https://www.nexusmods.com/castlestory/mods/9)), Weather ([Nexus](https://www.nexusmods.com/castlestory/mods/10)), Wardrobe ([Nexus](https://www.nexusmods.com/castlestory/mods/12)). *Farming*, *Enemies* and *Rival* are in development: none of them is online yet.
> **Complete Pack** (all the published mods except Diagnostics, BepInEx and the F1 menu included, in one download): [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/), [Nexus Mods](https://www.nexusmods.com/castlestory/mods/11).

- **With a mod manager** (the easiest): [r2modman](https://thunderstore.io/c/castle-story/p/ebkr/r2modman/)
  or [Gale](https://thunderstore.io/c/castle-story/p/Kesomannen/GaleModManager/), *Castle Story* community on
  Thunderstore, then install *CastleStoryRework_SmarterBricktrons*, *_Logistics*, *_Arcane*, *_Weather*, *_Performance* or *_Diagnostics*, or everything at once with *CastleStoryRework_CompletePack*. BepInEx (and Smarter Bricktrons for
  Logistics and Arcane) is installed along with it.
- **By hand**: install [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) in the game folder, launch
  the game once, then extract the mod's zip ([Releases](../../releases) page or Nexus Mods) into the game folder. For
  Logistics or Arcane, also extract the Smarter Bricktrons zip (same version or newer), otherwise BepInEx refuses to load them.
- **Copy of the game outside the Steam folder** (to test without touching the Steam install): add a
  `steam_appid.txt` file containing `227860` next to `Castle Story.exe`. Without it, the game starts but without Steam
  (no Workshop, no multiplayer).

Required game: **Castle Story v1.8.8** (Steam), Windows.

## Found a bug, have an idea?

1. In game, right after the problem, press **Ctrl+F12**: a `BepInEx\rapports\<date>` folder opens, with the logs and
   settings.
2. Zip it and attach it to an [issue](../../issues/new/choose) (English or French).

All platforms (Thunderstore, Nexus Mods) point here: it is the only place to follow.

## What we found in the game

Reading the game's code, we found among other things:
- construction sites took the **first** task in the list instead of the closest or most accessible one;
- a Bricktron that failed to reach its target could stay **idle forever**;
- the map of reachable areas was only recomputed every ~6.7 s;
- the High / Medium / Low priorities weighed almost nothing;
- the freezes come from Unity 5.6's garbage collector, which scans nearly 2 GB of data on every pass.

Details, version by version (in French), one log per mod: [AI](docs/changelog/ai.md), [Logistique](docs/changelog/logistique.md), [Magique](docs/changelog/magique.md), [Météo](docs/changelog/meteo.md), [Agriculture](docs/changelog/agriculture.md), [Ennemis](docs/changelog/ennemis.md), [Rival](docs/changelog/rival.md), [Garderobe](docs/changelog/garderobe.md), [Perf](docs/changelog/perf.md), [Diag](docs/changelog/diag.md)
(all mods together: [docs/CHANGELOG.md](docs/CHANGELOG.md)), and [notes/analyse-perf.md](notes/analyse-perf.md).

---

## Transparency

**What the mods change.** Everything happens in memory, while the game runs: game code (Harmony patches), Lua
scripts, texts and tables are modified at load time, without rewriting the original files. Removing the DLL restores
the original game. One exception, written to the game folder:
Performance saves the **save-game thumbnail** itself, at a smaller size, instead of the game.

Everything else (logs, settings, bug reports, Diagnostics measurements) is written to the `BepInEx` folder.

**Data.** No mod sends anything over the Internet: the code contains no network access. The Ctrl+F12 report stays on
your disk, and you choose whether to attach it to an issue. Performance even turns off the GameAnalytics statistics the game
used to send, to a server that no longer exists.

**Method.** The fixes come from reading the game's decompiled code, on the developer's machine. That decompiled code,
like the game files, is **never published**: it belongs to Sauropod Studio. The repository only keeps short excerpts of
scripts, used as anchors for the in-memory changes (`mods/*/Superpositions/remplacements.txt`).

**AI-assisted development.** The code is written with the help of Claude (Anthropic), directed by a player who tests
each version in game. The commits concerned carry the `Co-Authored-By: Claude` trailer, and the roles used are
described in [`.claude/agents/`](.claude/agents/) (in French).

**Where to find what.**

| I want to… | Where |
|---|---|
| Read the player guide, every setting, the FAQ | The [wiki](https://github.com/KiwiSavage/CastleStoryRework/wiki) (English and French) |
| Know what changes from one version to the next | Each mod's `CHANGELOG.md` (players), [VERSIONS.md](VERSIONS.md) and the detailed log of each mod in [docs/changelog/](docs/changelog/) (technical, in French) |
| See how packages are built and published | [docs/PUBLICATION.md](docs/PUBLICATION.md), [outils/Construire-Paquets.ps1](outils/Construire-Paquets.ps1), [.github/workflows/](.github/workflows/) |
| Verify a download | `SHA256SUMS.txt`, attached to each release |
| Report a bug or follow its fix | [Issues](../../issues) |

---

## For developers

C# plugins (`net35`, Unity 5.6 profile) with [HarmonyX](https://github.com/BepInEx/HarmonyX). Requirements: .NET 8 SDK
and a copy of Castle Story **outside the Steam folder** (the scripts refuse `steamapps\common`), with BepInEx 5 x64 installed:
it provides the game's DLLs to build against and runs the unreleased mods. Released mods are tested from Thunderstore.

```powershell
mods\AI\build.bat                               # builds a plugin and installs it into work\Castle Story
mods\Logistique\build.bat                       # content mods build AI first (outils\Compiler-Mod.ps1)
dotnet build CastleStoryRework.sln -c Release   # every plugin (also opens in Visual Studio / Rider)
dotnet build mods\AI\CastleStoryRework.AI.csproj -c Release -p:GameDir="D:\Jeux\Castle Story\"
outils\Construire-Paquets.ps1                   # Thunderstore / Nexus / GitHub packages in dist\
```

| Folder | Contents |
|---|---|
| `mods/AI`, `mods/Logistique`, `mods/Magique`, `mods/Meteo`, `mods/Agriculture`, `mods/Ennemis`, `mods/Rival`, `mods/Garderobe`, `mods/Perf`, `mods/Diag` | The plugins (Logistique, Magique, Agriculture, Ennemis, Rival and Garderobe depend on AI); `publication/` holds each package's manifest, README, player changelog and icon. |
| `mods/Directory.Build.props`, `.targets` | Build settings and references shared by every plugin. |
| `mods/Commun` | Code compiled into every plugin: version line in the log, Ctrl+F12 report. |
| `mods/ConfigManager` | Copy of BepInEx.ConfigurationManager (LGPL) with setting names in French: F1 menu. |
| `outils/`, `notes/tools/` | Icon and overlay generation, package building, .NET DLL analysis. |
| `docs/` | Technical log, [publishing](docs/PUBLICATION.md), design sheets. |

Code, comments and logs are in French. Testing happens in game: there are no automated tests of the game.
[CLAUDE.md](.claude/CLAUDE.md) describes the architecture in detail (in French). Work happens on the `development` branch;
`main` only receives versions validated in game, through pull requests.

**Contributing:** read [CONTRIBUTING](.github/CONTRIBUTING.md) first. Planned work is tracked in the
[issues](../../issues), [milestones](../../milestones) and the [project board](https://github.com/users/KiwiSavage/projects/1).
Questions and help: [Discussions](../../discussions/categories/q-a).

## License and credits

The code in this repository is under the **MIT** license ([LICENSE](LICENSE)), except `mods/ConfigManager` (LGPL, based
on BepInEx.ConfigurationManager). Unofficial project, not affiliated with or endorsed by
[Sauropod Studio](https://store.steampowered.com/developer/sauropodstudio):
[Castle Story](https://store.steampowered.com/app/227860/Castle_Story/), its files and its assets remain the property
of their rights holders. This repository contains none of them, nor any decompiled game code, apart from the short
anchor excerpts mentioned above. To support the game, buy it on Steam.

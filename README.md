# Castle Story Rework

**English** · [Français](README.fr.md)

<!-- versions:debut -->
[![IA 0.41.3](https://img.shields.io/badge/IA-0.41.3-2f6fb3)](VERSIONS.md#ia) [![Logistique 0.1.3](https://img.shields.io/badge/Logistique-0.1.3-a0703c)](VERSIONS.md#logistique) [![Magique 0.2.1](https://img.shields.io/badge/Magique-0.2.1-7b3fb3)](VERSIONS.md#magique) [![Perf 0.9.2](https://img.shields.io/badge/Perf-0.9.2-2e8b57)](VERSIONS.md#perf) [![Diag 0.14.2](https://img.shields.io/badge/Diag-0.14.2-6c757d)](VERSIONS.md#diag) [![Météo 0.1.2](https://img.shields.io/badge/M%C3%A9t%C3%A9o-0.1.2-4a90b8)](VERSIONS.md#météo) [![Agriculture 0.1.0](https://img.shields.io/badge/Agriculture-0.1.0-6b8e23)](VERSIONS.md#agriculture) [![Ennemis 0.1.0](https://img.shields.io/badge/Ennemis-0.1.0-8b2e2e)](VERSIONS.md#ennemis) [![Rival 0.1.0](https://img.shields.io/badge/Rival-0.1.0-c0392b)](VERSIONS.md#rival) [![Garderobe 0.1.0](https://img.shields.io/badge/Garderobe-0.1.0-b5527f)](VERSIONS.md#garderobe)
<!-- versions:fin -->

**Mods to bring Castle Story back to life**: smarter Bricktrons, a smoother game, new content.

> **The game:** [Castle Story on Steam](https://store.steampowered.com/app/227860/Castle_Story/) ·
> developed and published by [Sauropod Studio](https://store.steampowered.com/developer/sauropodstudio) (Montreal) ·
> [Wikipedia](https://en.wikipedia.org/wiki/Castle_Story).
> **Unofficial** fan project, not affiliated with or endorsed by the studio.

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

| | Mod | For whom | In short |
|---|---|---|---|
| <img src="mods/AI/publication/icon.png" width="64"> | **[AI](mods/AI/publication/README.md)** | All players | Bricktrons that get back to work, tasks chosen by distance and access, priorities ×10, stuck Bricktrons detected (F7), speeds up to ×4. Base of the two content mods below. |
| <img src="mods/Logistique/publication/icon.png" width="64"> | **[Logistique](mods/Logistique/publication/README.md)** | All players (requires AI) | New content: **ladders** and half-ladders you can climb while carrying, **wheelbarrows** and their shelter. |
| <img src="mods/Magique/publication/icon.png" width="64"> | **[Magique](mods/Magique/publication/README.md)** | All players (requires AI) | New content: **blue crystals**, **magic furnace**, **teleportation portals**, glowing pallets. |
| <img src="mods/Meteo/publication/icon.png" width="64"> | **[Météo](mods/Meteo/publication/README.md)** (weather) | All players | **Rain**, **thunderstorms** with lightning, **snow** on winter maps, **fog** and low mist, wet footprints and **puddles that reflect the scene**, layered on the day/night cycle. Snow and storms slow characters a little. Standalone, does not need AI. |
| ![Coming soon](https://img.shields.io/badge/-Coming%20soon-e0a800) | **Logistique: wheelbarrow orders** | All players (requires AI) | Planned: a right-click wheel for the wheelbarrow with three orders: **wait until it is full before emptying**, **leave it here** and **empty it now**. Not available yet. |
| <img src="mods/Agriculture/publication/icon.png" width="64"> | **[Agriculture](mods/Agriculture/publication/README.md)** (farming) | All players (requires AI) | **Fields** on grass or dirt: Bricktrons sow fibre, the plants grow in stages (faster in the rain, frozen under snow), are harvested when ripe and sown again. |
| <img src="mods/Ennemis/publication/icon.png" width="64"> | **[Ennemis](mods/Ennemis/publication/README.md)** (enemies) | All players (requires AI) | **Flying enemies** in Invasion and Conquest attacks: they fly over walls, dive on Bricktrons in the open and damage exposed top blocks. Roofs protect. |
| <img src="mods/Rival/publication/icon.png" width="64"> | **[Rival](mods/Rival/publication/README.md)** | Solo (requires AI) | A **Rival faction** in solo Conquest: another Bricktron color with its own stone castle, workers, knights and archers, which builds up an army and attacks your crystal every few minutes. |
| <img src="mods/Garderobe/publication/icon.png" width="64"> | **[Garderobe](mods/Garderobe/publication/README.md)** | Solo and multiplayer, local look (requires AI) | A **wardrobe** for your Bricktrons: earn points by building, gathering, surviving days and repelling waves, unlock hats, tints, bags and names (game assets) and pick them from the action wheel. Cosmetic only. |
| <img src="mods/Perf/publication/icon.png" width="64"> | **[Perf](mods/Perf/publication/README.md)** | All players | Fewer freezes and faster loading, without changing gameplay: better Lua memory management, GameAnalytics statistics turned off. |
| <img src="mods/Diag/publication/icon.png" width="64"> | **[Diag](mods/Diag/publication/README.md)** | Troubleshooting tool | Measures freezes and memory (F10, F11, F8). **Install it only if asked to in a bug report**, then remove it. |

The mods install separately: you can take Perf alone, AI + Perf, or AI + Logistique + Magique + Perf.
Logistique and Magique need AI; AI alone does not change the game's content. Each one has its own page (in English,
then French) with its features, its settings (F1 in game) and its compatibility (multiplayer, saves).

## Installing

> **Available** on [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_AI/), [Nexus Mods](https://www.nexusmods.com/castlestory/mods/5) and the [Releases](../../releases) page:
> AI ([Nexus](https://www.nexusmods.com/castlestory/mods/5)), Logistique ([Nexus](https://www.nexusmods.com/castlestory/mods/6)), Magique ([Nexus](https://www.nexusmods.com/castlestory/mods/7)),
> Perf ([Nexus](https://www.nexusmods.com/castlestory/mods/8)), Diag ([Nexus](https://www.nexusmods.com/castlestory/mods/9)), Météo ([Nexus](https://www.nexusmods.com/castlestory/mods/10)). *Agriculture*, *Ennemis*, *Rival* and *Garderobe* are in development and not online yet.

- **With a mod manager** (the easiest): [r2modman](https://thunderstore.io/c/castle-story/p/ebkr/r2modman/)
  or [Gale](https://thunderstore.io/c/castle-story/p/Kesomannen/GaleModManager/), *Castle Story* community on
  Thunderstore, then install *CastleStoryRework_AI*, *_Logistique*, *_Magique*, *_Meteo*, *_Agriculture*, *_Ennemis*, *_Rival*, *_Garderobe*, *_Perf* or *_Diag*. BepInEx (and AI for
  Logistique, Magique, Agriculture, Ennemis, Rival and Garderobe) is installed along with it.
- **By hand**: install [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) in the game folder, launch
  the game once, then extract the mod's zip ([Releases](../../releases) page or Nexus Mods) into the game folder. For
  Logistique or Magique, also extract the AI zip (same version or newer), otherwise BepInEx refuses to load them.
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
the original game. Two exceptions, written to the game folder:
- Logistique adds **one blueprint** (*AbriBrouettes*) to `Info\Blueprints`, once. The game only reads blueprints from
  disk. It is an ordinary blueprint: it stays if you uninstall the mod, and you can delete it;
- Perf saves the **save-game thumbnail** itself, at a smaller size, instead of the game.

Everything else (logs, settings, bug reports, Diag measurements) is written to the `BepInEx` folder.

**Data.** No mod sends anything over the Internet: the code contains no network access. The Ctrl+F12 report stays on
your disk, and you choose whether to attach it to an issue. Perf even turns off the GameAnalytics statistics the game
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
| Know what changes from one version to the next | Each mod's `CHANGELOG.md` (players), [VERSIONS.md](VERSIONS.md) and the detailed log of each mod in [docs/changelog/](docs/changelog/) (technical, in French) |
| See how packages are built and published | [docs/PUBLICATION.md](docs/PUBLICATION.md), [outils/Construire-Paquets.ps1](outils/Construire-Paquets.ps1), [.github/workflows/](.github/workflows/) |
| Verify a download | `SHA256SUMS.txt`, attached to each release |
| Report a bug or follow its fix | [Issues](../../issues) |

---

## For developers

C# plugins (`net35`, Unity 5.6 profile) with [HarmonyX](https://github.com/BepInEx/HarmonyX). Requirements: .NET 8 SDK
and a copy of Castle Story **outside the Steam folder** (the scripts refuse `steamapps\common`), with BepInEx installed.

```powershell
Installer.bat                                   # copies the game from Steam, installs BepInEx, builds everything
mods\AI\build.bat                               # builds a plugin and installs it into work\Castle Story
mods\Logistique\build.bat                       # (Logistique and Magique: build AI first)
dotnet build mods\AI\CastleStoryRework.AI.csproj -c Release -p:GameDir="D:\Jeux\Castle Story\"
outils\Construire-Paquets.ps1                   # Thunderstore / Nexus / GitHub packages in dist\
```

| Folder | Contents |
|---|---|
| `mods/AI`, `mods/Logistique`, `mods/Magique`, `mods/Meteo`, `mods/Agriculture`, `mods/Ennemis`, `mods/Rival`, `mods/Garderobe`, `mods/Perf`, `mods/Diag` | The plugins (Logistique, Magique, Agriculture, Ennemis, Rival and Garderobe depend on AI); `publication/` holds each package's manifest, README, player changelog and icon. |
| `mods/Commun` | Code compiled into every plugin: version line in the log, Ctrl+F12 report. |
| `mods/ConfigManager` | Copy of BepInEx.ConfigurationManager (LGPL) with setting names in French: F1 menu. |
| `patches/` | Old method (modifying game files on disk), replaced by AI's in-memory overlays; kept for already-patched copies. |
| `outils/`, `notes/tools/` | Icon and overlay generation, package building, .NET DLL analysis. |
| `docs/` | Technical log, [publishing](docs/PUBLICATION.md), design sheets. |

Code, comments and logs are in French. Testing happens in game: there are no automated tests of the game.
[CLAUDE.md](CLAUDE.md) describes the architecture in detail (in French). Work happens on the `development` branch;
`main` only receives versions validated in game, through pull requests.

## License and credits

The code in this repository is under the **MIT** license ([LICENSE](LICENSE)), except `mods/ConfigManager` (LGPL, based
on BepInEx.ConfigurationManager). Unofficial project, not affiliated with or endorsed by
[Sauropod Studio](https://store.steampowered.com/developer/sauropodstudio):
[Castle Story](https://store.steampowered.com/app/227860/Castle_Story/), its files and its assets remain the property
of their rights holders. This repository contains none of them, nor any decompiled game code, apart from the short
anchor excerpts mentioned above. To support the game, buy it on Steam.

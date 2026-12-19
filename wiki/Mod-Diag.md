**English** · [[Français|FR-Mod-Diag]]

# Diagnostics — freeze diagnostics

*Formerly **Diag** (`CastleStoryRework.Diag.dll`, package `CastleStoryRework_Diag`), renamed on 19 December 2026. Settings and saves are kept.*

A troubleshooting tool. **Install it only if you are asked to**, to help track down a freeze or a bug, then remove
it: the measurements cost a little performance. It does not change the game (except the optional experimental Lua
cleanup): it measures it.

Downloads: [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Diagnostics/) ·
[Nexus Mods](https://www.nexusmods.com/castlestory/mods/9) ·
[Releases](https://github.com/KiwiSavage/CastleStoryRework/releases) — [[All settings|Settings-Diag]]

## What it measures
- Long frames (freezes), and what happened during them, written to `BepInEx\CastleStoryRework_freezes.csv`.
- Time spent in suspect game functions (terrain, AI, meshes), Lua calls, menu building and loading steps.
- Memory, every 2 s during the first 5 minutes, then every 30 s.

## Keys
| Key | Action |
|---|---|
| F10 | On-screen panel: FPS, frame time, memory, freezes |
| F11 | Size of the game's big tables (to the CSV) |
| F8 | Object count by type (can take up to 60 s) |

The experimental Lua cleanup has no key by default. Every key can be changed in the section *Touches*.

## How to use it
Play until the problem happens, then press **Ctrl+F12**: the report folder contains the logs, the freeze CSV and the
settings. See [[Reporting a bug|Reporting-a-bug]].

## Compatibility
Nothing changes in the network or in saves.

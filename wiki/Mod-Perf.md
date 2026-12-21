**English** · [[Français|FR-Mod-Perf]]

# Performance — memory and loading

*Formerly **Perf** (`CastleStoryRework.Perf.dll`, package `CastleStoryRework_Perf`), renamed on 19 December 2026. Settings and saves are kept.*

A performance mod. It changes **nothing in the gameplay** and works alone or with the other Castle Story Rework mods.

Downloads: [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Performance/) ·
[Nexus Mods](https://www.nexusmods.com/castlestory/mods/8) ·
[Releases](https://github.com/KiwiSavage/CastleStoryRework/releases) — [[All settings|Settings-Perf]]

## What it does
- **Growable Lua heap**: the game reserves a fixed array of 10.5 million Lua values (~200 MB) that the garbage
  collector scans on every pass. It is replaced by a small array that grows automatically long before it is full.
- **Dead Lua references cleanup**: every Lua function and table keeps a weak reference that is never removed (over a
  million after a long game); dead ones are removed regularly.
- **Memory**: the managed heap is sized from your RAM at startup, to avoid long freezes while loading.
- **Faster loading and menus**: menu elements are kept instead of being destroyed and recreated, a useless cleanup at
  startup is skipped.
- **GameAnalytics disabled**: the statistics server no longer exists.
- **Smoother multiplayer for guests**: for players who join a game, units move at a steady speed instead of in small
  jerks between two positions received from the host. Only the joining player needs the mod for this.
- **Save thumbnail**: smaller screenshot when saving (640 px wide by default).

Every feature can be turned off in the settings; −1 means "automatic".

## Compatibility
- **Multiplayer**: no network change; players do not need the same mods.
- **Saves**: nothing is stored in saves; uninstalling is safe.
- Still getting freezes? See [[Reporting a bug|Reporting-a-bug]]; you may be asked to install [[Diagnostics|Mod-Diag]].

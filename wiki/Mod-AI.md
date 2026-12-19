**English** · [[Français|FR-Mod-IA]]

# Smarter Bricktrons — better Bricktron AI

*Formerly **AI** (`CastleStoryRework.AI.dll`, package `CastleStoryRework_AI`), renamed on 19 December 2026. Settings and saves are kept.*

Fixes the Bricktrons' AI, without modifying the game files. It is also the base of the two content mods,
[[Logistics|Mod-Logistique]] and [[Arcane|Mod-Magique]]. On its own, it adds no building or item: the game content
stays the original one.

Downloads: [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/) ·
[Nexus Mods](https://www.nexusmods.com/castlestory/mods/5) ·
[Releases](https://github.com/KiwiSavage/CastleStoryRework/releases) — [[All settings|Settings-AI]]

## What it fixes
Reading the game's code showed, among other things, that build sites took the **first** task in the list instead of
the closest or most accessible one, that a Bricktron that failed to reach its target could stay **idle forever**, that
the map of reachable areas was only recomputed every ~6.7 s, and that the High / Medium / Low priorities weighed
almost nothing.

## Features
- **No more idle Bricktrons**: one that failed to reach a target tries again after a few seconds.
- **Better task choice**: by score (distance, access, priority) instead of "first in the list"; workers spread over the
  build sites and keep working near the block they just placed.
- **Priorities that matter** (×10). Keypad **+** / **−** change the priority of the selected task.
- **Reachable areas** refreshed after every change instead of every ~6.7 s.
- **Stuck Bricktrons detected**: a banner appears, **F7** moves the camera to the next one.
- **Faster paths**: fewer zigzags and stops, stuck units pushed back onto the floor.
- **Logistics**: demolition refunds the blocks; Bricktrons deliver what they already carry and only pick up what is
  needed; pallets set to one resource are emptied of the others.
- **Soldiers and racks**: weapon racks filled and grouped, soldiers target their attackers, repairs over the whole map.
- **Build sites**: a new build site for every build order, readable names in the task list, empty sites removed,
  30 build sites instead of 15, 20 saved blueprints instead of 16.
- **Game speed** up to ×4 (setting *VitesseMax*).

## Keys
| Key | Action |
|---|---|
| F7 | Go to the next stuck Bricktron |
| Keypad + / − | Raise / lower the priority of the selected build site |
| F9 | Write carrying capacities to the log (diagnostics) |
| Ctrl+F12 | [[Bug report|Reporting-a-bug]] |

## Compatibility
- **Multiplayer**: every player needs the same version. Some features run on the host only. All players must have the
  same *LimiteChantiers*.
- **Saves**: nothing specific is stored; but a save that contains ladders, wheelbarrows, crystals or portals needs
  Logistics or Arcane as well.
- **Conflicts**: other mods that change the same game Lua files (task list, build menu, speed buttons); the log says
  `Patch Lua ÉCHEC` for each file it could not change.

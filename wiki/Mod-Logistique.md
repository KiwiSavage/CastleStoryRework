**English** · [[Français|FR-Mod-Logistique]]

# Logistics — ladders, wheelbarrows, toolkits

*Formerly **Logistique** (`CastleStoryRework.Logistique.dll`, package `CastleStoryRework_Logistique`), renamed on 19 December 2026. Settings and saves are kept.*

New content created at runtime from the game's own assets. **Requires the [[Smarter Bricktrons|Mod-AI]] mod** (0.42.0 or later):
without it, BepInEx does not load this mod.

Downloads: [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Logistics/) ·
[Nexus Mods](https://www.nexusmods.com/castlestory/mods/6) ·
[Releases](https://github.com/KiwiSavage/CastleStoryRework/releases) — [[All settings|Settings-Logistique]]

![Stacked ladders up a quarry wall](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/logistics-echelle.jpg)

## Ladders
Ladders and half-ladders (Structures menu, against a wall). Bricktrons climb them, **even while carrying materials**,
faster than a wall. Ladders stack, and path finding uses them. One Bricktron at a time per ladder column; the others
wait their turn (setting *GrimpeursParColonne*, 0 = no limit).

## Wheelbarrows
![Two wheelbarrows parked by the tool racks](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/logistics-brouettes.jpg)

Wheelbarrows, built from the Structures menu. A Bricktron pushing one carries more, slower, parks it next to
the storage and unloads it load by load. Wheelbarrows are never pushed up stairs.
- **Ctrl + left click** on a wheelbarrow to have it moved (host only).
- **Hold right-click** on a wheelbarrow, no need to select it, to open its wheel menu (with no Bricktron selected).
- Its wheel menu adds three orders (host only): **Wait until full** / **Empty when idle**, **Leave here** (its new
  return point) and **Empty**.

## Improved tools
Two toolkits made at the forge: *Iron toolkit* (2 iron, 2 plank blocks) and *Reinforced toolkit* (4 iron, 1 cog,
2 plank blocks). Store them in a weapon rack, then right-click the rack with a worker: they take the best toolkit.
A worker carrying one uses tinted tools and chops, digs and mines **1.5 times** (iron) or **2 times** (reinforced)
faster, and also builds faster by default. Between two tasks of the same priority, a toolkit carrier picks the one
that needs a tool (chopping, mining, digging; building and repairing too when construction is sped up): setting
`PrioriteTachesOutil`.

## Compatibility
- **Multiplayer**: every player needs the same mods and versions, and the same *Outils améliorés* settings. Moving a
  wheelbarrow and its wheel orders are host only.
- **Saves**: a save that contains ladders, wheelbarrows or toolkits needs this mod. Back up `Castle Story\Info\Saves`
  before uninstalling.

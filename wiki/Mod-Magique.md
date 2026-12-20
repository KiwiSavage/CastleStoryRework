**English** · [[Français|FR-Mod-Magique]]

# Arcane — blue crystals, magic furnace, portals, builder mage

*Formerly **Magique** (`CastleStoryRework.Magique.dll`, package `CastleStoryRework_Magique`), renamed on 19 December 2026. Settings and saves are kept.*

Blue magic crystals for the game, created at runtime from the game's own assets. **Requires the [[Smarter Bricktrons|Mod-AI]] mod**
(0.42.0 or later). Without this mod, the game has no blue crystal at all.

Downloads: [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Arcane/) ·
[Nexus Mods](https://www.nexusmods.com/castlestory/mods/7) ·
[Releases](https://github.com/KiwiSavage/CastleStoryRework/releases) — [[All settings|Settings-Magique]]

![Magic portal](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/arcane-portail.jpg)

## Blue crystals
- **Blue crystal veins** deep underground (planned by the studio, disabled in the game), also dropped by the stronger
  (purple) enemies.
- Quarries and tunnels can **keep or leave** the blue crystal; the storage filters get a blue-crystal button.
- **Glowing pallets** when they hold blue or purified crystals.

## Magic furnace
![Floating crystal altar](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/arcane-autel.jpg)

Purifies blue crystals (4 for 1 purified crystal by default). It looks like a stone altar with a floating crystal that
spins faster and glows while it works. Finished purified crystals waiting to be carried away sit on the altar, for every
player. Hover its button in the build menu to see what it does and costs.

## Portals
Built with purified crystals and stone blocks: a stone arch with inlaid crystals, a moving blue veil and fireflies.
- A Bricktron going through stops in front of the veil for 0.6 s (setting *PortailDelaiPassage*, 0 = instant), then
  reappears at the other portal.
- **Send Bricktrons through**: click the arch with Bricktrons selected (host only in multiplayer), or hold right click
  on it and choose **Cross the Portal** (every player). With several destinations, *Cross the Portal* opens a sub-wheel
  with one button per portal (up to 8).
- Bricktrons also use portals on their own for their tasks (fetching, delivering, storing…).
- The old looks (blue furnace, wooden arch) can be brought back in the section *Apparence magique*.

## Builder mage
![Builder mage in the rain](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/arcane-mage-pluie.jpg)

A *Builder mage kit* (wand, cape, pointed hat; 2 purified crystals, 1 plank, 1 fabric by default) made at the magic
workshop: its three pieces each get their own line in the queue, so you can remove the ones you do not need.
The Bricktron who puts it on at the rack stays a worker and makes building materials **fly** from a storage up
to 20 cells away; within 11 cells of the block he builds without walking. He carries up to 3 loads by magic, orbiting
around him. By default he only builds (setting *Specialise*). An archer, crossbowman, alchemist or artificer wearing a
mage piece keeps his job. « Builder mage » shows under his name above his head; with Logistics he takes neither
upgraded toolkits nor wheelbarrows.

## Compatibility
- **Multiplayer**: every player needs the same mods and versions. Portals take 3 cells in height; the *PortailArche*
  setting must have the same value for every player. Clicking a portal works for the host only; the wheel button works
  for everyone. The flight effects are shown on the host; the orbiting loads are seen by every player with the mod.
- **Saves**: a save that contains blue or purified crystals, a magic furnace, portals or mage kits needs this mod.
  Back up `Castle Story\Info\Saves` before uninstalling.

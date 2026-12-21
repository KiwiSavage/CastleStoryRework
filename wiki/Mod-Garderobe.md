**English** · [[Français|FR-Mod-Garderobe]]

# Wardrobe — dress your Bricktrons

A cosmetic mod: points earned by playing unlock hats, tints and bags for your Bricktrons. Everything comes from the
game's own files (the Halloween 2016 hats shipped with the game, the game's bags and scarf). No item changes a
Bricktron's skills. It **needs [[Smarter Bricktrons|Mod-AI]]** (0.43.1 or later) and is part of the
[[Complete Pack|Complete-Pack]].

Downloads: [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Wardrobe/) ·
[Nexus Mods](https://www.nexusmods.com/castlestory/mods/12) ·
[Releases](https://github.com/KiwiSavage/CastleStoryRework/releases) — [[All settings|Settings-Garderobe]]

![A Bricktron wearing the cowboy hat](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/wardrobe-chapeau-cowboy.jpg)

## Earning points
Points are kept on your machine and shared by all your games. Each game mode has its own points:
- **Invasion**: 40 per Corruptron wave repelled.
- **Conquest**: 40 for the first capture of each crystal in a game (starting crystals and crystals taken back do not
  count), 300 for a victory, once per game, if there was at least one opponent at the start.
- In both modes, also: blocks finished by your Bricktrons (1 point, up to 300 per in-game day), resources dropped in
  your stockpiles (1 point per 5 units, up to 200 per day) and 10 per dawn reached.
- Sandbox, Grab the Gems and the other modes give nothing by default (`PointsAutresModes`); the map editor, the
  tutorial and the credits island never do.
- A small banner at the top of the screen shows your gains.

## Tiers
Two paths of five tiers, each paid with the points of its mode (800, 2,000, 4,000, 7,000 and 12,000 by default). Each
tier is a full outfit: a hat, a colour and an accessory.

| Tier | Invasion (monsters) | Conquest (adventurers) |
|---|---|---|
| 1 | Vampire hair, red, bat candy bag | Cowboy hat, brown, pouch |
| 2 | Frankenstein head, green, cat candy bag | Clown wig, pink, bag |
| 3 | Werewolf head, grey, spiderweb candy bag | Pirate hat, black, satchel |
| 4 | Giant eye, blue, eyes candy bag | Witch hat, purple, backpack |
| 5 | Pumpkin, orange, cauldron candy bag | Alien head, cyan, scarf |

Rival points are already counted in Rival games; their outfits will come later.

## The Wardrobe window
- **"Wardrobe" button** in the left column of the title screen and of the Escape menu, or in the gear menu of the HUD.
- One tab per mode with its points, its five tiers, a picture of each item and the **Unlock** button of the next tier
  (click again within 5 s to confirm).
- The game pauses while it is open, in single player only.

## Dressing a Bricktron
Select **one** of your Bricktrons and hold right-click on it: the action wheel has a **"Wardrobe"** button. Previous /
next hat, tint and bag (unlocked items only), apply to all, remove all, remove all for everyone (click again within
8 s), and unlock the next tier. A hat is hidden while the Bricktron wears a helmet or a profession hat, a bag while its
slot is used. The wheel closes after each click.

## Compatibility
- **Multiplayer**: looks are only visible on your own screen. Each player who has the mod earns their own points. The
  host must have version 0.1.3 or later too: without it, players who join only earn points for dawns, crystals and
  Conquest victories.
- **Saves**: looks are saved next to each save in `csr_garderobe.json`; the game save is not changed. Without the mod,
  the save loads with the usual Bricktrons. On reload, looks are given back by position: a Bricktron that moved a lot
  since the save may lose its look.

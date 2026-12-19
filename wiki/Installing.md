**English** · [[Français|Installer]]

# Installing the mods

Required: **Castle Story v1.8.8** (Steam), on Windows. Every mod needs **BepInEx 5.4.x** (x64), which mod managers and
the all-in-one zip install for you.

## The easiest: a mod manager
1. Install [r2modman](https://thunderstore.io/c/castle-story/p/ebkr/r2modman/) or
   [Gale](https://thunderstore.io/c/castle-story/p/Kesomannen/GaleModManager/) and pick the *Castle Story* community.
2. Install **CastleStoryRework_CompletePack** for everything, or the mods you want one by one:
   *CastleStoryRework_SmarterBricktrons*, *_Logistics*, *_Arcane*, *_Weather*, *_Performance* (and *_Diagnostics* only if asked).
   BepInEx, and Smarter Bricktrons for Logistics and Arcane, are installed along with them.
3. Start the game from the mod manager.

The F1 settings menu is not installed by mod managers: add BepInEx.ConfigurationManager yourself if you want it (the
all-in-one zip below includes it, with French setting names). Smarter Bricktrons repairs by itself the BepInEx setting that kept
the mods from loading with Thunderstore Mod Manager and r2modman (since 0.43.0): nothing to fix by hand.

## All-in-one zip (Nexus Mods, GitHub Releases)
The [[Complete Pack|Complete-Pack]] zip contains BepInEx 5, the mods and the F1 menu with French setting names.
Extract it in the game folder, next to `Castle Story.exe`. Nothing else to install.

## By hand, mod by mod
1. Install [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) in the game folder and start the game once.
2. Extract the mod's zip in the game folder (its DLL goes to `BepInEx\plugins\`).
3. For Logistics or Arcane, also install Smarter Bricktrons (same version as required on their page, or newer), otherwise BepInEx
   refuses to load them and says so in `BepInEx\LogOutput.log`.

Already installed some mods separately and switching to the pack? **First delete their old DLLs**
(`CastleStoryRework.*.dll` in `BepInEx\plugins` and its subfolders) so that no mod is loaded twice. Your settings
(`BepInEx\config`) are kept.

## A copy of the game outside the Steam folder
To test without touching the Steam install, copy the game elsewhere and add a `steam_appid.txt` file containing
`227860` next to `Castle Story.exe`. Without it, the game starts without Steam (no Workshop, no multiplayer).
It is not needed in the Steam folder itself.

## Uninstalling
Remove the mod's DLL (or uninstall it from the mod manager). Back up your saves (`Castle Story\Info\Saves`) first:
a save that contains ladders, wheelbarrows, crystals, portals… needs the mod that created them. See the [[FAQ|FAQ]].

## Checking that it works
Open `BepInEx\LogOutput.log` after starting the game: each mod writes a header line with its version, then one
`Patch OK : …` line per change it applied. A `ÉCHEC` (failure) line tells which change could not be applied.

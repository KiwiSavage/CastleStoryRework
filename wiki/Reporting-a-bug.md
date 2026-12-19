**English** · [[Français|FR-Signaler-un-bug]]

# Reporting a bug

## 1. Make a report (Ctrl+F12)
Right after the problem, in game, press **Ctrl+F12** (left or right Ctrl). A folder `BepInEx\rapports\<date>` opens.
It contains `rapport.txt` (game, mods and versions), the BepInEx logs and your settings.

The report stays on your disk: nothing is sent anywhere.

## 2. Open an issue
1. Compress the report folder (right click → *Compress to ZIP file*).
2. Open an issue: https://github.com/KiwiSavage/CastleStoryRework/issues
3. Say what you did, what you expected and what happened, and attach the zip. A screenshot helps.

English or French, both are fine.

## No Ctrl+F12?
If the game crashes before you can press it, attach `BepInEx\LogOutput.log` (the log of the last launch) instead.
Every Harmony patch applied writes a `Patch OK : …` line there: if lines are missing, say so.

## Freezes
For a freeze or a slowdown, you may be asked to install [[Diagnostics|Mod-Diag]]: play until the freeze happens, then press
Ctrl+F12; the report then also contains `CastleStoryRework_freezes.csv`. Remove Diagnostics afterwards.

## Before reporting
- Check that you are on **Castle Story v1.8.8** with **BepInEx 5.4.x x64**.
- Check that no mod is installed twice (old `CastleStoryRework.*.dll` files in `BepInEx\plugins` or its subfolders).
- Check that all players have the same mods and versions in multiplayer.

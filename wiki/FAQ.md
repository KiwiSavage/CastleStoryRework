**English** · [[Français|FR-FAQ]]

# FAQ

### Which version of the game?
**Castle Story v1.8.8** on Steam, Windows, with **BepInEx 5.4.x x64**. Other versions are not supported.

### Is this an official mod?
No. Castle Story Rework is an unofficial, fan-made revival of a game its studio stopped updating. Castle Story and its
files belong to Sauropod Studio; the mods contain no game files.

### Which mods do I need?
[[Smarter Bricktrons|Mod-AI]] is the base: [[Logistics|Mod-Logistique]], [[Arcane|Mod-Magique]] and [[Wardrobe|Mod-Garderobe]] need it. [[Weather|Mod-Meteo]] and
[[Performance|Mod-Perf]] work alone. The simplest is the [[Complete Pack|Complete-Pack]]. [[Diagnostics|Mod-Diag]] is only for
troubleshooting.

### Do the mods change my game files?
Almost never: everything is changed in memory while the game runs, and removing a DLL gives the original game back. One
exception: Performance writes the save thumbnail itself, at a smaller size. Logs, settings and bug reports go to the `BepInEx` folder.

### Do the mods send data over the Internet?
No. The code contains no network access. The Ctrl+F12 bug report stays on your disk until you choose to attach it to an
issue. Performance even turns off the game's statistics, which went to a server that no longer exists.

### Are my saves safe?
- [[Smarter Bricktrons|Mod-AI]], [[Weather|Mod-Meteo]], [[Performance|Mod-Perf]] and [[Diagnostics|Mod-Diag]] store nothing special in saves:
  uninstalling them is safe. [[Wardrobe|Mod-Garderobe]] keeps the looks in a separate file next to the save
  (`csr_garderobe.json`): without it, the save loads with the usual Bricktrons.
- A save that contains content from [[Logistics|Mod-Logistique]] (ladders, wheelbarrows, toolkits) or
  [[Arcane|Mod-Magique]] (crystals, furnace, portals, mage kits) needs that mod to load.
- Before uninstalling a content mod, back up `Castle Story\Info\Saves`.

### Multiplayer?
Every player must have the same mods at the same versions. Some actions are host only (moving a wheelbarrow, clicking
a portal, Ctrl+F7 for the weather). Performance and Diagnostics change nothing on the network.

### How do I change the settings?
In the file `BepInEx\config\fr.kiwisavage.castlestoryrework.<mod>.cfg` (game closed), or with **F1** in game if
ConfigurationManager is installed (it comes with the Complete Pack all-in-one zip, or install BepInEx.ConfigurationManager yourself). Every setting is listed on the mod's settings page,
for example [[AI settings|Settings-AI]].

### Why are the setting names in French?
The project is developed in French. The settings pages of this wiki give each setting with an English description, and
the in-game texts added by the mods follow English or French.

### The game still freezes.
Install [[Performance|Mod-Perf]] if it is not already there. If it still happens, see [[Reporting a bug|Reporting-a-bug]].

### How do I uninstall?
Delete the `CastleStoryRework.*.dll` files from `BepInEx\plugins` (or disable the mods in your mod manager). To remove
every mod, also delete `BepInEx`, `winhttp.dll` and `doorstop_config.ini` next to the game. See
[[Installing|Installing]].

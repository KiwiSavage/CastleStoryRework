**English** · [[Français|FR-Complete-Pack]]

# Complete Pack

![Castle Story Rework – Complete Pack](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/pack-banniere.jpg)

Every published Castle Story Rework mod in a single install. The mods stay published separately: the pack only gathers
them, it does not change them.

Downloads: [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/) ·
[Nexus Mods](https://www.nexusmods.com/castlestory/mods/11) ·
[Releases](https://github.com/KiwiSavage/CastleStoryRework/releases)

## What is inside
- [[Smarter Bricktrons|Mod-AI]] — better Bricktron AI (required by the content mods);
- [[Logistics|Mod-Logistique]] — ladders, wheelbarrows, improved toolkits;
- [[Arcane|Mod-Magique]] — blue crystals, magic furnace, portals, builder mage;
- [[Weather|Mod-Meteo]] — rain, storms, snow, fog;
- [[Performance|Mod-Perf]] — fewer freezes, faster loading;
- [[Wardrobe|Mod-Garderobe]] — hats, tints and bags for your Bricktrons, earned by playing (cosmetic only);
- ConfigurationManager, the **F1** settings menu with French setting names — in the all-in-one zip only. With a mod manager, install BepInEx.ConfigurationManager yourself if you want it.

[[Diagnostics|Mod-Diag]] is left out on purpose: install it only if a bug report asks for it. Mods still in testing join the
pack once they are published (see the [[Roadmap|Roadmap]]).

## Installation
- **Mod manager** (r2modman, Gale, Thunderstore Mod Manager): install *CastleStoryRework_CompletePack*; every mod and
  BepInEx come with it. The F1 menu is not part of the Thunderstore pack.
- **All-in-one zip** (Nexus Mods, GitHub Releases): extract it next to `Castle Story.exe`. It contains BepInEx 5, the
  mods and the F1 menu. If BepInEx is already installed, let the zip overwrite it, or skip its `BepInEx\core`,
  `winhttp.dll` and `doorstop_config.ini`.
- Already installed some mods separately? **First delete their old DLLs** (`CastleStoryRework.*.dll` in
  `BepInEx\plugins` and its subfolders), so that no mod is loaded twice. Your settings (`BepInEx\config`) are kept.

More details: [[Installing|Installing]].

## Multiplayer
Every player needs the same mods at the same versions. Some features work for the host only: see each mod's page.

## Licences
BepInEx, Unity Doorstop (LGPL-2.1), HarmonyX, MonoMod and Mono.Cecil (MIT) are included unmodified. ConfigurationManager
(LGPL-3.0) is a **modified** copy (French setting names); its source is in `mods/ConfigManager` of the repository.
Licence texts are in `BepInEx\licences` in the all-in-one zip. The mods are MIT. Castle Story belongs to Sauropod
Studio; the pack contains no game files.

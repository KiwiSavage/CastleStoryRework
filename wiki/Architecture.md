**English** · [[Français|FR-Architecture]]

# Architecture

See also: [[Developers|Developers]] · [[Adding content|Adding-content]]

## The plugins
| Folder | Name (package) | GUID | Role |
|---|---|---|---|
| AI | Smarter Bricktrons | `fr.kiwisavage.castlestoryrework.ai` | Bricktron AI fixes, and the **extension points** used by the content mods. |
| Logistique | Logistics | `…logistique` | Ladders, wheelbarrows, toolkits. Depends on Smarter Bricktrons. |
| Magique | Arcane | `…magique` | Blue crystals, furnace, portals, builder mage. Depends on Smarter Bricktrons. |
| Meteo | Weather | `…meteo` | Weather. **Standalone**. |
| Perf | Performance | `…perf` | Memory, garbage collector, loading. Standalone. |
| Diag | Diagnostics | `…diag` | Freeze diagnostics (troubleshooting tool). Standalone. |
| ConfigManager | | | Copy of BepInEx.ConfigurationManager (LGPL) with French setting names. |

Content mods depend on Smarter Bricktrons (folder `mods/AI`: `[BepInDependency]`, reference to its DLL); it never references them.

## Inside a plugin
- `Plugin.cs` declares every `ConfigEntry` in `Awake()` (French sections, a detailed description that gives the
  original game's value; 0 or −1 usually means "off"), then applies the Harmony patches by hand, each in its own
  `try`, writing one `Patch OK : …` line to the log.
- Each feature lives in its own static class exposing `…Prefix` / `…Postfix` methods and, if needed, a `Tick()` called
  from the plugin's `Update()`.
- A C# → Lua bridge registers MoonSharp functions and globals that the game's Lua scripts can call.

## Extension points of AI
| Class | Used for |
|---|---|
| `Fabrique` | Cloning the game's assets and blueprints at runtime. |
| `LiensChemin` | Adding path links (ladders, portals) to path finding. |
| `Icones` | Registering icons. |
| `Portage` | Objects held in the hands. |
| `Minage` | Raw resources that quarries handle. |
| `Superpositions` | In-memory changes to the game's files (see below). |
| `Migration` | One-time copy of settings from the old AI settings file. |

## In-memory overlays
Game files (Lua scripts, texts, tables) are never rewritten on disk. Each plugin embeds a
`Superpositions/remplacements.txt` (text replacements anchored on short excerpts) and a `fichiers/` folder (added
files). AI's `Superpositions` engine applies them when the game reads the file, in the order Smarter Bricktrons → Logistics → Arcane.
Removing a plugin removes its changes.

## Network
New content gets network identifiers derived from its name, so multiplayer works when every player has the same mods.
Plugins that need their own messages use UNet message numbers reserved from 9431 upwards (listed in CLAUDE.md), and only send them to
players who announced they have the mod: a player without the mod would drop the rest of the packet.

## Shared code
`mods/Commun/*.cs` is compiled into every plugin: header line in the log and the Ctrl+F12 bug report, handled by the
first plugin loaded.

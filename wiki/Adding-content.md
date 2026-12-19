**English** · [[Français|FR-Ajouter-du-contenu]]

# Adding content

How Logistics and Arcane add new blocks, structures and items without any external asset. See also
[[Architecture|Architecture]].

## Principle: clone, never import
New content is created **at runtime** by cloning assets and blueprints that already exist in the game's factories
(`Factory.AddAsset<CloneTemplate>`, `FactoryRegistrator`), then changing their name, cost, look or behaviour. Every new
name starts with `Csr` (for example `Blueprints.CsrEchelle` for the ladder). No mesh, texture or sound is shipped: the
mods only use what the game already has, plus what they generate in code.

## Steps
1. **Design sheet** in `docs/design/` with acceptance criteria (what the player must see in game).
2. **Plugin**: a content mod that depends on AI (`[BepInDependency]` on `fr.kiwisavage.castlestoryrework.ai`, reference
   to `mods\AI\bin\Release\CastleStoryRework.SmarterBricktrons.dll`).
3. **Assets**: clone with AI's `Fabrique` helpers; register icons with `Icones.Enregistrer`, path links with
   `LiensChemin` (sorted by `Ordre`), held objects with `Portage`, raw resources with `Minage.Bruts`.
4. **Game files**: changes to Lua scripts, texts and tables go in the plugin's `Superpositions/remplacements.txt`
   (anchored replacements, directives `@DEJA` / `@TOUS`) and `Superpositions/fichiers/`, registered with
   `Superpositions.Enregistrer(assembly, mod, order)`. Lua and CSV files of the game are **Latin-1 with CRLF**; added
   Lua code carries the comment `-- [CastleStoryRework]`. Check with `python outils\Generer-Superpositions.py`.
5. **Settings**: one `ConfigEntry` per value worth tuning, French section and key, description giving the original
   value.
6. **Multiplayer**: network identifiers derive from the asset name, so they match when every player has the same mods.
   Mark host-only features clearly; reserve a new UNet number only if needed, and send only to players who announced
   the mod.
7. **Saves**: say in the mod's README whether a save needs the mod to load.
8. **Version and changelogs**, then test in game.

## Unfinished content
Content not yet tested in game can be compiled only on demand (for example Logistics' drawbridge, rails and wagons
use the `CSR_ESSAI` constant, built with `-p:Essai=true`); the package build refuses such a DLL.

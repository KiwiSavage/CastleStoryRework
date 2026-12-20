# Contributing / Contribuer

**English** · [Français](#français)

Thanks for your interest in Castle Story Rework! Bug reports and ideas are the most useful contributions: use the
[issue forms](https://github.com/KiwiSavage/CastleStoryRework/issues/new/choose) and attach the **Ctrl+F12** report folder for a bug.
Questions go to the [Discussions (Q&A)](https://github.com/KiwiSavage/CastleStoryRework/discussions/categories/q-a). Everyone follows the
[code of conduct](CODE_OF_CONDUCT.md).

## Ground rules

- **No game files, no decompiled code.** Castle Story belongs to Sauropod Studio: the repository must never contain
  game DLLs, assets, Lua or CSV files, nor decompiled code. Short anchors used by the in-memory overlays
  (`Superpositions/remplacements.txt`) are the only exception.
- **French inside the code.** Code, comments, settings, logs and commit messages are written in French; English
  contributions are welcome and will be translated. Public-facing texts (READMEs, wiki) exist in both languages.
- **Branch `development`.** Open pull requests against `development`; `main` only receives versions validated in game.
- **One version per cycle.** The first change to a mod since `main` bumps `Version` in its `Plugin.cs` and opens an entry
  in `docs/CHANGELOG.md` and `mods/<Mod>/publication/CHANGELOG.md`; later changes in the same cycle complete that entry.
  Build files (`*.csproj`, `build.bat`, `mods/Directory.Build.*`) do not count as a change, unless they change what gets compiled.
- **Check before pushing:** `python outils/Verifier-Depot.py --base origin/main` (the CI runs it on every pull request).
  After changing a setting, run `python outils/Generer-Wiki.py`; after a version or changelog change,
  `python outils/Generer-Versions.py`.
- **Tested in game.** There are no automated tests of the game: say in the pull request what you tested, or add the
  `needs in-game test` label.

Building, folder layout and architecture: see the [Developers](https://github.com/KiwiSavage/CastleStoryRework/wiki/Developers) wiki page and
[CLAUDE.md](https://github.com/KiwiSavage/CastleStoryRework/blob/main/.claude/CLAUDE.md). Planned work is tracked in the issues, milestones and the project board.

---

## Français

Merci de votre intérêt pour Castle Story Rework ! Les contributions les plus utiles sont les rapports de bug et les
idées : utilisez les [formulaires de ticket](https://github.com/KiwiSavage/CastleStoryRework/issues/new/choose) et joignez le dossier de rapport **Ctrl+F12**
pour un bug.
Les questions se posent dans les [Discussions (Q&A)](https://github.com/KiwiSavage/CastleStoryRework/discussions/categories/q-a). Chacun respecte
le [code de conduite](CODE_OF_CONDUCT.md#français).

## Règles

- **Aucun fichier du jeu, aucun code décompilé.** Castle Story appartient à Sauropod Studio : le dépôt ne doit contenir
  ni DLL, ni assets, ni fichiers Lua ou CSV du jeu, ni code décompilé. Seule exception : les courtes ancres des
  superpositions en mémoire (`Superpositions/remplacements.txt`).
- **Le code est en français** : code, commentaires, réglages, journaux et messages de commit. Une contribution en
  anglais est bienvenue et sera traduite. Les textes publics (README, wiki) existent dans les deux langues.
- **Branche `development`.** Les pull requests visent `development` ; `main` ne reçoit que des versions validées en jeu.
- **Une version par cycle.** La première modification d'un mod depuis `main` incrémente `Version` dans son `Plugin.cs`
  et ouvre une entrée dans `docs/CHANGELOG.md` et `mods/<Mod>/publication/CHANGELOG.md` ; les modifications suivantes
  du cycle complètent cette entrée. Les fichiers de compilation (`*.csproj`, `build.bat`, `mods/Directory.Build.*`) ne comptent pas, sauf s'ils changent ce qui est compilé.
- **Vérifier avant de pousser :** `python outils/Verifier-Depot.py --base origin/main` (la CI le lance sur chaque pull
  request). Après un changement de réglage, `python outils/Generer-Wiki.py` ; après un changement de version ou de
  changelog, `python outils/Generer-Versions.py`.
- **Testé en jeu.** Il n'y a pas de tests automatisés du jeu : indiquez dans la pull request ce que vous avez testé, ou
  ajoutez l'étiquette `needs in-game test`.

Compilation, dossiers et architecture : page [Développeurs](https://github.com/KiwiSavage/CastleStoryRework/wiki/FR-Developpeurs) du wiki et
[CLAUDE.md](https://github.com/KiwiSavage/CastleStoryRework/blob/main/.claude/CLAUDE.md). Le travail prévu est suivi dans les tickets, les milestones et le tableau du projet.

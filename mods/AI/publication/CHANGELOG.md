# Changelog — Castle Story Rework AI

Player-facing summary. Full technical log: `docs/CHANGELOG.md` in the GitHub repository.
Résumé pour les joueurs. Journal technique complet : `docs/CHANGELOG.md` dans le dépôt GitHub.

## 0.40.1
### Fixed / Corrigé
- With the "game files in memory" setting off, the mod no longer adds anything meant for the modified game files.
  Avec le réglage « fichiers du jeu en mémoire » désactivé, le mod n'ajoute plus rien qui était prévu pour les fichiers modifiés.

## 0.40.0 — first public release / première version publique
### Added / Ajouté
- Bug report key **Ctrl+F12** (`BepInEx\rapports`). Version line at the top of the log.
  Touche de rapport de bug **Ctrl+F12** (`BepInEx\rapports`). Ligne de versions en tête du journal.
### Changed / Modifié
- No more game files to patch: the Lua, CSV and DLL changes are applied in memory at startup.
  Plus aucun fichier du jeu à patcher : les modifications Lua, CSV et DLL sont appliquées en mémoire au lancement.
### Included / Inclus
- Smarter Bricktrons, priorities ×10, stuck Bricktrons (F7), ladders, wheelbarrows, blue crystals, magic furnace,
  teleport portals (see README).
  Bricktrons plus malins, priorités ×10, Bricktrons bloqués (F7), échelles, brouettes, cristaux bleus, fournaise
  magique, portails de téléportation (voir le README).

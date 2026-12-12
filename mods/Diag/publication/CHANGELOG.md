# Changelog — Castle Story Rework Diag

Player-facing summary. Full technical log: `docs/CHANGELOG.md` in the GitHub repository.
Résumé pour les joueurs. Journal technique complet : `docs/CHANGELOG.md` dans le dépôt GitHub.

## 0.14.0 — first public release / première version publique
### Added / Ajouté
- Bug report key **Ctrl+F12** (`BepInEx\rapports`), with the freeze CSV. Version line at the top of the log.
  Touche de rapport de bug **Ctrl+F12** (`BepInEx\rapports`), avec le CSV des gels. Ligne de versions en tête du journal.
### Changed / Modifié
- The Lua heap cleanup key is now **F12 alone** (Ctrl+F12 makes the bug report).
  Le nettoyage de la réserve Lua se fait maintenant avec **F12 seule** (Ctrl+F12 crée le rapport).
### Included / Inclus
- Freeze detection and CSV, function and Lua timing, memory readings, panel (F10), table census (F11), type count (F8).
  Détection des gels et CSV, chronométrage des fonctions et du Lua, relevés mémoire, panneau (F10), recensement (F11),
  comptage par type (F8).

# Changelog — Castle Story Rework Perf

Player-facing summary. Full technical log: `docs/CHANGELOG.md` in the GitHub repository.
Résumé pour les joueurs. Journal technique complet : `docs/CHANGELOG.md` dans le dépôt GitHub.

## 0.9.1
### Fixed / Corrigé
- The Lua memory reserve is also watched for array allocations, and a failure is now logged instead of silently
  stopping the watch. The startup cleanup is skipped again on every new game load.
  La réserve mémoire Lua est aussi surveillée pour les tableaux, et une erreur est journalisée au lieu de couper la
  surveillance sans rien dire. Le nettoyage de démarrage est de nouveau sauté à chaque chargement de partie.
### Changed / Modifié
- Free-memory reading and weak-reference cleanup now run only after a garbage collection (less work per frame).
  Le relevé de mémoire libre et le nettoyage des références faibles ne tournent qu'après un passage du ramasse-miettes.

## 0.9.0 — first public release / première version publique
### Added / Ajouté
- Bug report key **Ctrl+F12** (`BepInEx\rapports`). Version line at the top of the log.
  Touche de rapport de bug **Ctrl+F12** (`BepInEx\rapports`). Ligne de versions en tête du journal.
### Included / Inclus
- Growable Lua heap, dead Lua references cleanup, heap sized from RAM, faster loading and menus, GameAnalytics
  disabled, smaller save thumbnail.
  Réserve Lua extensible, nettoyage des références Lua mortes, tas selon la RAM, chargement et menus plus rapides,
  GameAnalytics coupé, miniature de sauvegarde réduite.

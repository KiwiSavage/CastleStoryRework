# Changelog — Castle Story Rework – Farming

Player-facing summary. Full technical log: `docs/CHANGELOG.md` in the GitHub repository.
Résumé pour les joueurs. Journal technique complet : `docs/CHANGELOG.md` dans le dépôt GitHub.

## 0.1.1
### Changed / Modifié
- English name **Farming**: the file is now `CastleStoryRework.Farming.dll` (delete the old `CastleStoryRework.Agriculture.dll`).
  Settings and saves are kept.
  Nom anglais **Farming** : le fichier devient `CastleStoryRework.Farming.dll` (supprimez l'ancien `CastleStoryRework.Agriculture.dll`).
  Réglages et sauvegardes gardés.
- Requires Smarter Bricktrons 0.42.0 (the AI mod under its new name).
  Demande Smarter Bricktrons 0.42.0 (le mod d'IA sous son nouveau nom).

## 0.1.0
### Added / Ajouté
- Field plots (Structures menu, next to the loom): builders sow each plot with one fibre; the plant grows in about
  8 minutes (faster in the rain with Meteo, not at all under snow), a harvest zone gathers ripe plants only (2 fibres
  each) and the plot is sown again.
  Champs (menu Structures, à côté du métier à tisser) : les bâtisseurs sèment chaque case avec une fibre ; la plante
  pousse en 8 minutes environ (plus vite sous la pluie avec Météo, pas du tout sous la neige), une zone de récolte ne
  prend que les plantes mûres (2 fibres chacune) et la case est resemée.
- A field plot must be free (harvest wild plants first). A plot broken before it is ripe is sown again (no fibre).
  Instant building (sandbox, editor) sows the field instead of placing a block.
  Une case de champ doit être libre (récoltez d'abord les plantes sauvages). Une case cassée avant maturité est
  resemée (sans fibre). La construction instantanée (bac à sable, éditeur) sème le champ au lieu de poser un bloc.

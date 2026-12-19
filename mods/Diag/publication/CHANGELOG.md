# Changelog — Castle Story Rework – Diagnostics

Player-facing summary. Full technical log: `docs/CHANGELOG.md` in the GitHub repository.
Résumé pour les joueurs. Journal technique complet : `docs/CHANGELOG.md` dans le dépôt GitHub.

## 0.15.0
### Changed / Modifié
- The mod is renamed **Diagnostics** (package `CastleStoryRework_Diagnostics`, file `CastleStoryRework.Diagnostics.dll`).
  Your settings and saves are kept. **Installing by hand? Delete the old `CastleStoryRework.Diag.dll`** from
  `BepInEx\plugins` (BepInEx ignores it, and the log now points it out). Mod managers: the old package
  `CastleStoryRework_Diag` is deprecated, install this one instead.
  Le mod s'appelle désormais **Diagnostics** (paquet `CastleStoryRework_Diagnostics`, fichier `CastleStoryRework.Diagnostics.dll`).
  Vos réglages et vos sauvegardes sont gardés. **Installation à la main ? Supprimez l'ancien `CastleStoryRework.Diag.dll`**
  de `BepInEx\plugins` (BepInEx l'ignore, et le journal le signale désormais). Gestionnaires de mods : l'ancien
  paquet `CastleStoryRework_Diag` est abandonné, installez celui-ci à la place.

## 0.14.2
### Changed / Modifié
- New plugin identifier `fr.kiwisavage.castlestoryrework.diag`: your settings are carried over automatically at the
  first launch (the old file is kept with the `.ancien` extension). Update all Castle Story Rework mods together.
  Nouvel identifiant du plugin `fr.kiwisavage.castlestoryrework.diag` : vos réglages sont repris automatiquement au
  premier lancement (l'ancien fichier est gardé avec l'extension `.ancien`). Mettez à jour tous les mods Castle Story
  Rework ensemble.

## 0.14.1
### Changed / Modifié
- All keys can be changed (`[Touches]` section). The experimental Lua cleanup has no key by default (it was F12):
  a panel or census key changed in `[Diagnostic]` is carried over once.
  Toutes les touches se règlent (section `[Touches]`). Le nettoyage Lua expérimental n'a plus de touche par défaut
  (c'était F12) : une touche du panneau ou du recensement changée dans `[Diagnostic]` est reprise une fois.
- Detailed menu timing is off by default (`DetailConstructionMenus`); lighter measurements and on-screen panel.
  Chronométrage détaillé des menus coupé par défaut (`DetailConstructionMenus`) ; mesures et panneau plus légers.
- Lua errors swallowed by the game are now written to the log; optional trace of the Structures/Blocks build menus
  (`SuiviPanneauxConstruction`, off by default, 300 lines max).
  Les erreurs Lua avalées par le jeu sont écrites au journal ; suivi facultatif des menus de construction Structures/Blocs
  (`SuiviPanneauxConstruction`, coupé par défaut, 300 lignes au plus).
### Fixed / Corrigé
- HarmonyX warning about a loading step at startup. / Avertissement HarmonyX sur une étape du chargement au démarrage.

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

# Changelog — Castle Story Rework – Performance

Player-facing summary. Full technical log: `docs/CHANGELOG.md` in the GitHub repository.
Résumé pour les joueurs. Journal technique complet : `docs/CHANGELOG.md` dans le dépôt GitHub.

## 0.11.0
### Fixed / Corrigé
- Multiplayer: for players who join a game, units now move at a steady speed instead of in small jerks between two
  positions received from the host, following the host's path without cutting through blocks. Install it on the joining
  player's PC; the host does not need it.
  Multijoueur : chez les joueurs qui rejoignent une partie, les unités avancent à vitesse constante au lieu d'avancer par
  à-coups entre deux positions reçues de l'hôte, en suivant le chemin de l'hôte sans traverser les blocs. À installer chez le joueur qui rejoint ; l'hôte n'en a pas besoin.
- Multiplayer: for a joining player, a Bricktron that dies no longer leaves its body sinking through the ground.
  Multijoueur : chez le joueur qui rejoint, le corps d'un Bricktron qui meurt ne passe plus à travers le sol.
- Multiplayer: when a joining player lags and clicks again, the host no longer places the same block twice at the same
  spot. Install it on the host's PC.
  Multijoueur : quand un joueur qui a rejoint la partie lagge et clique de nouveau, l'hôte ne pose plus deux fois le même
  bloc au même endroit. À installer chez l'hôte.

## 0.10.0
### Changed / Modifié
- The mod is renamed **Performance** (package `CastleStoryRework_Performance`, file `CastleStoryRework.Performance.dll`).
  Your settings and saves are kept. **Installing by hand? Delete the old `CastleStoryRework.Perf.dll`** from
  `BepInEx\plugins` (BepInEx ignores it, and the log now points it out). Mod managers: the old package
  `CastleStoryRework_Perf` is deprecated, install this one instead.
  Le mod s'appelle désormais **Performance** (paquet `CastleStoryRework_Performance`, fichier `CastleStoryRework.Performance.dll`).
  Vos réglages et vos sauvegardes sont gardés. **Installation à la main ? Supprimez l'ancien `CastleStoryRework.Perf.dll`**
  de `BepInEx\plugins` (BepInEx l'ignore, et le journal le signale désormais). Gestionnaires de mods : l'ancien
  paquet `CastleStoryRework_Perf` est abandonné, installez celui-ci à la place.

## 0.9.3
### Changed / Modifié
- The description links to the Complete Pack, which installs every published Castle Story Rework mod at once.
  Nothing changes in game.
  La description renvoie au Complete Pack, qui installe d'un coup tous les mods Castle Story Rework publiés.
  Rien ne change en jeu.

## 0.9.2
### Changed / Modifié
- New plugin identifier `fr.kiwisavage.castlestoryrework.perf`: your settings are carried over automatically at the
  first launch (the old file is kept with the `.ancien` extension). Update all Castle Story Rework mods together.
  Nouvel identifiant du plugin `fr.kiwisavage.castlestoryrework.perf` : vos réglages sont repris automatiquement au
  premier lancement (l'ancien fichier est gardé avec l'extension `.ancien`). Mettez à jour tous les mods Castle Story
  Rework ensemble.
- Shared code update (game language detection used by the other Castle Story Rework plugins).
  Mise à jour du code commun (détection de la langue du jeu utilisée par les autres plugins Castle Story Rework).
### Fixed / Corrigé
- The free-memory margin now grows in small steps, at least 5 s after a save: the garbage collection it can cause no longer lands right on top of the save.
  La marge de mémoire libre grandit maintenant par petits pas, au moins 5 s après une sauvegarde : le passage du ramasse-miettes qu'elle peut provoquer ne tombe plus juste sur la sauvegarde.
- The free-memory margin is filled in short slices starting 10 s after loading, instead of long pauses right at start.
  La marge de mémoire libre se remplit par tranches courtes à partir de 10 s après le chargement, au lieu de longues
  pauses dès le début.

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

# Changelog — Castle Story Rework Logistique

Player-facing summary. Full technical log: `docs/CHANGELOG.md` in the GitHub repository.
Résumé pour les joueurs. Journal technique complet : `docs/CHANGELOG.md` dans le dépôt GitHub.

## 0.1.2
### Changed / Modifié
- New plugin identifier `fr.kiwisavage.castlestoryrework.logistique`: your settings are carried over automatically at the
  first launch (the old file is kept with the `.ancien` extension). Update all Castle Story Rework mods together.
  Nouvel identifiant du plugin `fr.kiwisavage.castlestoryrework.logistique` : vos réglages sont repris automatiquement au
  premier lancement (l'ancien fichier est gardé avec l'extension `.ancien`). Mettez à jour tous les mods Castle Story
  Rework ensemble.
- Requires AI 0.41.3. / Nécessite l'IA 0.41.3.

## 0.1.1
### Fixed / Corrigé
- Wheelbarrows are now emptied: once they hold 12 items (or after 20 s without a new load), a worker pushes them to
  the nearest storage with room and unloads them.
  Les brouettes sont enfin vidées : à 12 objets (ou après 20 s sans nouveau dépôt), un ouvrier la pousse jusqu'au
  stockage le plus proche qui a de la place et la décharge.
- The barrow's owner is only called when idle. / Le propriétaire de la brouette n'est appelé que s'il est libre.
- A worker who changes job (e.g. archer) drops his wheelbarrow. / Un ouvrier qui change de métier (archer…) lâche sa brouette.
- Wheelbarrow building sites now produce a wheelbarrow. / Les chantiers de brouette donnent enfin une brouette.
- Wheelbarrows stay off stairs: parked before the first step. / Plus de brouette dans les escaliers : garée avant la première marche.
- Ladder columns taller than the wall get a partial path instead of none. / Une colonne d'échelles plus haute que le mur
  est reliée en partie au lieu de pas du tout.
- A storage a wheelbarrow cannot reach is skipped for a few minutes; after repeated failures the barrow stays parked,
  full, and is tried again later (its contents are never dumped on the ground). / Un stockage inaccessible avec une
  brouette est évité quelques minutes ; après plusieurs échecs, la brouette reste garée, pleine, et sera réessayée plus
  tard (son contenu n'est jamais versé au sol).
- A worker no longer stays stuck on stairs with his wheelbarrow: he parks it at the foot (never on a step) and, if the
  storage is close, unloads it by hand. / Un ouvrier ne reste plus coincé dans l'escalier avec sa brouette : il la gare
  au pied (jamais sur une marche) et, si le stockage est proche, la vide à la main.
- No more error at load time when setting the cost of the wheelbarrow and its shed. / Plus d'erreur au chargement en réglant le coût de la brouette et de son abri.
- A Bricktron passing at the top of a ladder no longer breaks its path. / Un Bricktron qui passe en haut d'une échelle
  ne coupe plus son chemin.
- Less memory used by ladders (fewer garbage-collector freezes). / Les échelles consomment moins de mémoire (moins de freezes).
### Changed / Modifié
- Unloading is visible: the barrow is parked next to the storage and emptied load by load. / Le déchargement se voit :
  la brouette est garée près du stockage et vidée charge par charge.
### Added / Ajouté
- Setting `[Brouette] SeuilVidage` (default 12). / Réglage `[Brouette] SeuilVidage` (12 par défaut).
- Bricktrons can pick tasks at the top of a ladder column (with the AI plugin 0.41.1).
  Les Bricktrons peuvent choisir des tâches en haut d'une colonne d'échelles (avec le plugin IA 0.41.1).

## 0.1.0 — first release / première version
### Added / Ajouté
- Ladders and wheelbarrows, previously in the AI plugin (0.40.1), now in their own plugin. Requires the AI plugin 0.41.0 or later.
  Your ladder settings are copied once from the AI plugin's settings file.
  Les échelles et brouettes, auparavant dans le plugin IA (0.40.1), ont maintenant leur propre plugin. Nécessite le
  plugin IA 0.41.0 ou plus récent. Vos réglages des échelles sont repris une fois du fichier de réglages de l'IA.

# Changelog — Castle Story Rework Logistique

Player-facing summary. Full technical log: `docs/CHANGELOG.md` in the GitHub repository.
Résumé pour les joueurs. Journal technique complet : `docs/CHANGELOG.md` dans le dépôt GitHub.

## 0.1.2
### Added / Ajouté
- Wheelbarrow wheel orders: Wait until full / Empty when idle, Leave here, Empty (host only; the mode is not saved).
  Ordres de roue de la brouette : Attendre qu'elle soit pleine / Vider dès que possible, Laisser ici, Vider (hôte
  seulement ; le mode n'est pas sauvegardé).
- Multiplayer: the host only sends wheelbarrow positions to players who have the plugin, and warns about the others.
  Multijoueur : l'hôte n'envoie les positions des brouettes qu'aux joueurs qui ont le plugin et signale les autres.
### Changed / Modifié
- Requires AI 0.41.2. / Nécessite l'IA 0.41.2.
- Wheelbarrow unloading is visible: small loads (4 items), round trips to the storage. / Le déchargement de la brouette
  se voit : petites charges (4 objets), allers-retours jusqu'au stockage.
- Ladder columns can be built from the ground up to 24 blocks high. / Les colonnes d'échelles se construisent depuis le
  sol jusqu'à 24 blocs de haut.
### Fixed / Corrigé
- Only free workers push wheelbarrows; a player order makes the Bricktron drop it. / Seuls les ouvriers libres poussent
  une brouette ; un ordre du joueur la lui fait poser.
- Wheelbarrow building sites get their cost right and are finished. / Les chantiers de brouette ont le bon coût et sont terminés.
- Fewer wheelbarrows on stairs; walking past stairs no longer makes a worker drop it. / Moins de brouettes dans les
  escaliers ; longer un escalier ne fait plus poser la brouette.
- A player order is obeyed even while moving or bringing back a wheelbarrow. / Un ordre du joueur est suivi même
  pendant un déplacement ou un retour de brouette.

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

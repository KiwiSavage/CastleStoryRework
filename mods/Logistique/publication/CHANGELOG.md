# Changelog — Castle Story Rework – Logistics

Player-facing summary. Full technical log: `docs/CHANGELOG.md` in the GitHub repository.
Résumé pour les joueurs. Journal technique complet : `docs/CHANGELOG.md` dans le dépôt GitHub.

## 0.2.3
### Fixed / Corrigé
- Hold right-click on a wheelbarrow to open its wheel menu: it no longer has to be selected first.
  Un clic droit maintenu sur une brouette ouvre sa roue : il n'est plus nécessaire de la sélectionner d'abord.
- Emptying a wheelbarrow no longer shows the blue move arrows over the Bricktron doing it.
  Vider une brouette n'affiche plus les flèches bleues de déplacement sur le Bricktron qui s'en charge.
- Bricktrons no longer slide back and fall once they reach the top of a ladder.
  Les Bricktrons ne reculent plus pour tomber une fois arrivés en haut d'une échelle.
- In multiplayer, players who joined no longer see Bricktrons stuck in the climbing animation after using a ladder (the
  host needs this version).
  En multijoueur, les joueurs qui ont rejoint ne voient plus les Bricktrons rester en animation de grimpe après une
  échelle (l'hôte doit avoir cette version).
- A Bricktron waiting for its turn at a busy ladder stands still instead of running on the spot.
  Un Bricktron qui attend son tour devant une échelle occupée reste immobile au lieu de courir sur place.
- Bricktrons arriving at the top of a ladder are no longer stopped as "path blocked" and keep following their orders.
  Les Bricktrons qui arrivent en haut d'une échelle ne sont plus arrêtés comme « chemin bloqué » et poursuivent leur ordre.
### Changed / Modifié
- Bricktrons carrying a toolkit now prefer tasks that need a tool (chopping, mining, digging, terraforming; building and
  repairing if *AccelererConstruction* is on). Setting *PrioriteTachesOutil* (0 = off); player priorities still come first.
  Les Bricktrons qui portent une trousse préfèrent désormais les tâches à outil (abattre, miner, creuser, terrasser ;
  construire et réparer si *AccelererConstruction* est activé). Réglage *PrioriteTachesOutil* (0 = désactivé) ; les
  priorités du joueur passent toujours avant.

## 0.2.2
### Fixed / Corrigé
- A Bricktron told to *Hold Position* next to a wheelbarrow no longer rushes to it: wheelbarrows (and rail wagons) never
  pick a Bricktron holding its position, and one that is pushing a wheelbarrow when told to hold sets it down.
  Un Bricktron à qui l'on dit *Tenir sa position* à côté d'une brouette ne fonce plus dessus : les brouettes (et les
  wagons) ne choisissent jamais un Bricktron qui tient sa position, et celui qui pousse une brouette la pose.
- A Bricktron wearing both a toolkit and the Arcane builder mage kit puts the kit back in the tool rack, and the toolkit
  too if there is room left.
  Un Bricktron qui porte une trousse et le kit du mage bâtisseur d'Arcane repose le kit au râtelier, la trousse aussi
  s'il reste de la place.
- Unequipping a whole selection into one tool rack: Bricktrons who find it full go to the nearest rack with room
  instead of keeping their equipment, so one order is enough.
  Déséquiper toute une sélection vers un même râtelier : les Bricktrons qui le trouvent plein vont au râtelier le plus
  proche qui a de la place au lieu de garder leur équipement ; un seul ordre suffit.

## 0.2.1
### Removed / Retiré
- The wheelbarrow shed blueprint (*AbriBrouettes*) is no longer installed: build wheelbarrows one by one from the
  Structures menu. A copy already in `Info\Blueprints` is an ordinary blueprint, delete it if you like. The mod no longer
  writes anything to the game folder.
  Le plan de l'abri à brouettes (*AbriBrouettes*) n'est plus installé : construisez les brouettes une à une depuis le
  menu Structures. Une copie déjà présente dans `Info\Blueprints` est un plan ordinaire, supprimez-la si vous voulez. Le
  mod n'écrit plus rien dans le dossier du jeu.

## 0.2.0
### Changed / Modifié
- The mod is renamed **Logistics** (package `CastleStoryRework_Logistics`, file `CastleStoryRework.Logistics.dll`).
  Your settings and saves are kept. **Installing by hand? Delete the old `CastleStoryRework.Logistique.dll`** from
  `BepInEx\plugins` (BepInEx ignores it, and the log now points it out). Mod managers: the old package
  `CastleStoryRework_Logistique` is deprecated, install this one instead.
  Le mod s'appelle désormais **Logistics** (paquet `CastleStoryRework_Logistics`, fichier `CastleStoryRework.Logistics.dll`).
  Vos réglages et vos sauvegardes sont gardés. **Installation à la main ? Supprimez l'ancien `CastleStoryRework.Logistique.dll`**
  de `BepInEx\plugins` (BepInEx l'ignore, et le journal le signale désormais). Gestionnaires de mods : l'ancien
  paquet `CastleStoryRework_Logistique` est abandonné, installez celui-ci à la place.
- Requires Smarter Bricktrons 0.42.0 (the AI mod under its new name).
  Demande Smarter Bricktrons 0.42.0 (le mod d'IA sous son nouveau nom).

## 0.1.4
### Changed / Modifié
- The description links to the Complete Pack, which installs every published Castle Story Rework mod at once.
  Nothing changes in game.
  La description renvoie au Complete Pack, qui installe d'un coup tous les mods Castle Story Rework publiés.
  Rien ne change en jeu.

## 0.1.3
### Added / Ajouté
- Improved tools: iron and reinforced toolkits made at the forge and stored in a weapon rack; a worker carrying one
  gets tinted tools and works 1.5 or 2 times faster (adjustable in F1).
  Outils améliorés : trousses d'outils de fer et renforcés, faites à la forge et rangées au râtelier ; un ouvrier qui
  en porte une prend des outils teintés et travaille 1,5 ou 2 fois plus vite (réglable dans F1).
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
- One Bricktron at a time climbs a ladder column; the others wait their turn at the end of the ladder (setting
  `GrimpeursParColonne`). / Un seul Bricktron à la fois grimpe une colonne d'échelles ; les autres attendent leur tour
  au bout de l'échelle (réglage `GrimpeursParColonne`).
- Ladder, half ladder and wheelbarrow names follow the game language. / Les noms de l'échelle, de la demi-échelle et
  de la brouette suivent la langue du jeu.
### Fixed / Corrigé
- Builder mage pieces (Arcane) on a rack no longer complete another kit next to a toolkit. / Les pièces du mage
  (Magique) posées sur un râtelier ne complètent plus un autre kit à côté d'une trousse.
- A finished toolkit is put into the nearest weapon rack with room (it used to be dropped on the ground, invisible
  and lost, then stayed stuck in the forge and blocked the next one). / Une trousse finie est mise dans le râtelier le
  plus proche qui a de la place (elle était posée au sol, invisible et perdue, puis restait coincée dans la forge et
  bloquait la suivante).
- A worker carrying a toolkit shows the ore bag again (the toolkit sat in the bag's place).
  Un ouvrier qui porte une trousse montre de nouveau le sac de minerai (la trousse occupait la place du sac).
- A worker can put their toolkit back: right-click them on a tool rack that has room for it.
  Un ouvrier peut reposer sa trousse : clic droit sur un râtelier qui a de la place.
- A toolkit carrier who took a soldier kit can unequip again; the toolkit goes back to a rack when the kit is taken.
  Un porteur de trousse qui a pris un kit de soldat peut de nouveau se déséquiper ; la trousse retourne au râtelier
  quand il prend le kit.
- Hovering a wheelbarrow shows all its contents, one line per type with its quantity. / Le survol
  d'une brouette affiche tout son contenu, une ligne par sorte avec sa quantité.
- Only free workers push wheelbarrows; a player order makes the Bricktron drop it. / Seuls les ouvriers libres poussent
  une brouette ; un ordre du joueur la lui fait poser.
- Wheelbarrow building sites get their cost right and are finished. / Les chantiers de brouette ont le bon coût et sont terminés.
- Fewer wheelbarrows on stairs; walking past stairs no longer makes a worker drop it. / Moins de brouettes dans les
  escaliers ; longer un escalier ne fait plus poser la brouette.
- A player order is obeyed even while moving or bringing back a wheelbarrow. / Un ordre du joueur est suivi même
  pendant un déplacement ou un retour de brouette.
- Wheelbarrow messages follow the game language (they were in English for French players).
  Les messages de la brouette suivent la langue du jeu (ils étaient en anglais chez les joueurs en français).
- Forge: queuing a toolkit no longer raises an error; the workbench shows a satchel while it is made.
  Forge : mettre une trousse en file ne provoque plus d'erreur ; l'établi montre une sacoche pendant la fabrication.
- Toolkits are now actually made at the forge: workers bring the planks and the cog it needs, and the finished toolkit is placed next to the forge.
  Les trousses d'outils se fabriquent enfin à la forge : les ouvriers y apportent les planches et l'engrenage, et la trousse finie est posée à côté de la forge.
- A built wheelbarrow keeps the building site as its place; storage runs never target a building site. / Une brouette
  construite garde l'emplacement du chantier comme place ; le vidage ne vise jamais un chantier.
- Fewer "Combine mesh instance is null" errors after placing a wheelbarrow site. / Moins d'erreurs « Combine mesh
  instance is null » après la pose d'un chantier de brouette.
- Bricktrons no longer get stuck in masses at both ends of a ladder: they start from the next tile and land on the
  floor. / Les Bricktrons ne se bloquent plus en masse aux deux bouts d'une échelle : ils partent depuis la case
  voisine et arrivent posés sur le sol.
- A worker no longer leaves the wheelbarrow in a narrow passage: it picks a nearby flat spot off its path.
  Un ouvrier ne laisse plus la brouette dans un passage étroit : il choisit une case plate voisine, hors de son chemin.
- More detailed log about wheelbarrows and ladders, to help track the remaining issues.
  Journal plus détaillé sur les brouettes et les échelles, pour suivre les problèmes restants.
- Requires AI 0.41.3. / Nécessite l'IA 0.41.3.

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

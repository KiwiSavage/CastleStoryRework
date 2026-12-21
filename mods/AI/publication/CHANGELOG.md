# Changelog — Castle Story Rework – Smarter Bricktrons

Player-facing summary. Full technical log: `docs/CHANGELOG.md` in the GitHub repository.
Résumé pour les joueurs. Journal technique complet : `docs/CHANGELOG.md` dans le dépôt GitHub.

## 0.43.2
### Fixed / Corrigé
- With Arcane portals: Bricktrons now take a portal when it shortens their trip, even if it lies in another direction,
  instead of walking all the way.
  Avec les portails d'Arcane : les Bricktrons prennent un portail quand il raccourcit leur trajet, même s'il est dans une
  autre direction, au lieu de tout faire à pied.
- Multiplayer, with *Repair on the whole map*: players who join a game no longer keep seeing repair markers on blocks
  the host's Bricktrons have already repaired.
  Multijoueur, avec *Réparation sur toute la carte* : les joueurs qui rejoignent une partie ne voient plus de marques de
  réparation sur les blocs déjà réparés par les Bricktrons de l'hôte.
- In long games, clicking a Build task in the task bar opens its window again, so its priority can be changed (new
  tasks stopped opening once many tasks had been created and deleted).
  Dans les longues parties, cliquer une tâche Bâtir dans la barre des tâches ouvre de nouveau sa fenêtre et permet de
  régler sa priorité (les nouvelles tâches ne s'ouvraient plus après beaucoup de tâches créées puis supprimées).
- A Bricktron knocked into the ground (fallen under the map) is brought back up to the surface instead of staying stuck.
  Un Bricktron projeté dans le sol (tombé sous la carte) est remonté à la surface au lieu de rester coincé.

## 0.43.1
### Fixed / Corrigé
- Pressing X (*Back to work*) right after loading a save now works the first time: soldiers put their equipment away
  as soon as the AI has finished mapping the castle, instead of needing several presses (another order given in the
  meantime takes precedence).
  La touche X (*Retour au travail*) juste après le chargement d'une partie marche dès le premier appui : les soldats
  rangent leur équipement dès que l'IA a fini de cartographier le château, au lieu de demander plusieurs appuis (un
  autre ordre donné entre-temps reste prioritaire).

### Added / Ajouté
- For the other mods: a Bricktron told to *Hold Position* can now be recognised, so that automatic jobs (wheelbarrows…)
  leave it where it is.
  Pour les autres mods : un Bricktron à qui l'on a dit *Tenir sa position* est maintenant reconnu, pour que les travaux
  automatiques (brouettes…) le laissent où il est.
- For the other mods: shared tool to recolour a tool or a bag (for future Wardrobe items; nothing changes on screen).
  Pour les autres mods : outil commun pour reteinter un outil ou un sac (pour de futurs objets de la garde-robe ; rien ne
  change à l'écran).

## 0.43.0
### Fixed / Corrigé
- **Thunderstore Mod Manager / r2modman**: the mods now load on the first launch. The BepInEx pack downloaded by the
  mod manager is set up for recent Unity games and did not start at all with Castle Story; a small BepInEx patcher
  shipped with this mod repairs that setting by itself, and also lets the game start outside Steam's own launcher
  (no `steam_appid.txt` to create by hand).
  **Thunderstore Mod Manager / r2modman** : les mods se chargent dès le premier lancement. Le paquet BepInEx installé
  par le gestionnaire de mods est réglé pour les jeux Unity récents et ne démarrait pas du tout avec Castle Story ; un
  petit patcher BepInEx livré avec ce mod corrige ce réglage tout seul, et permet aussi au jeu de démarrer hors du
  lanceur de Steam (plus de `steam_appid.txt` à créer à la main).

## 0.42.0
### Changed / Modifié
- The mod is renamed **Smarter Bricktrons** (package `CastleStoryRework_SmarterBricktrons`, file `CastleStoryRework.SmarterBricktrons.dll`).
  Your settings and saves are kept. **Installing by hand? Delete the old `CastleStoryRework.AI.dll`** from
  `BepInEx\plugins` (BepInEx ignores it, and the log now points it out). Mod managers: the old package
  `CastleStoryRework_AI` is deprecated, install this one instead.
  Le mod s'appelle désormais **Smarter Bricktrons** (paquet `CastleStoryRework_SmarterBricktrons`, fichier `CastleStoryRework.SmarterBricktrons.dll`).
  Vos réglages et vos sauvegardes sont gardés. **Installation à la main ? Supprimez l'ancien `CastleStoryRework.AI.dll`**
  de `BepInEx\plugins` (BepInEx l'ignore, et le journal le signale désormais). Gestionnaires de mods : l'ancien
  paquet `CastleStoryRework_AI` est abandonné, installez celui-ci à la place.

## 0.41.4
### Changed / Modifié
- The description links to the Complete Pack, which installs every published Castle Story Rework mod at once.
  Nothing changes in game.
  La description renvoie au Complete Pack, qui installe d'un coup tous les mods Castle Story Rework publiés.
  Rien ne change en jeu.

## 0.41.3
### Changed / Modifié
- New plugin identifier `fr.kiwisavage.castlestoryrework.ai`: your settings are carried over automatically at the
  first launch (the old file is kept with the `.ancien` extension). Update all Castle Story Rework mods together.
  Nouvel identifiant du plugin `fr.kiwisavage.castlestoryrework.ai` : vos réglages sont repris automatiquement au
  premier lancement (l'ancien fichier est gardé avec l'extension `.ancien`). Mettez à jour tous les mods Castle Story
  Rework ensemble.

## 0.41.2
### Added / Ajouté
- For content plugins: a way to keep some Bricktrons out of automatic worker tasks. / Pour les plugins de
  contenu : un moyen de tenir certains Bricktrons à l'écart des tâches automatiques d'ouvrier.
- For content plugins: rack items that tool-rack tidying leaves in place, and rack items outside the regular kit. /
  Pour les plugins de contenu : des objets de râtelier que le rangement des râteliers laisse en place, et des objets
  hors du kit ordinaire.
### Fixed / Corrigé
- No more script error when project labels are shown. / Plus d'erreur de script à l'affichage des étiquettes de projet.
- Stuck Bricktrons are freed at most every 10 s, never while climbing a modded ladder. / Les Bricktrons coincés sont
  dégagés au plus toutes les 10 s, jamais pendant qu'ils grimpent à une échelle d'un mod.
- Bricktrons climbing or waiting at a modded ladder are no longer counted as stuck. / Les Bricktrons qui grimpent à
  une échelle d'un mod ou qui y attendent leur tour ne sont plus comptés comme bloqués.
- A workshop no longer stops working when a save holds a recipe that no longer exists. / Un atelier ne se bloque
  plus quand une sauvegarde contient une recette qui n'existe plus.
- A save no longer fails to load ("Error" while entering the world) because of a broken modded recipe. / Une partie ne
  refuse plus de se charger (« Erreur » en entrant dans le monde) à cause d'une recette de mod défectueuse.
- Items from content plugins queued in a workshop no longer turn into other items (helmet, shield, bow). / Les objets
  des plugins de contenu mis en file dans un atelier ne se changent plus en d'autres objets (casque, bouclier, arc).
### Changed / Modifié
- The stuck Bricktrons banner and the speed button follow the game language (English or French).
  Le bandeau des Bricktrons bloqués et le bouton de vitesse suivent la langue du jeu (anglais ou français).
- The stuck-Bricktrons report in the log mentions a wheelbarrow standing at a blocked spot.
  Le rapport des Bricktrons bloqués dans le journal signale une brouette posée à un endroit bloqué.

## 0.41.1
### Fixed / Corrigé
- Modded build costs and storage sizes no longer overwrite each other (a portal asked for 16 purified crystals
  instead of 2).
  Les coûts de construction et capacités modifiés par les mods ne s'écrasent plus entre eux (un portail demandait
  16 cristaux purifiés au lieu de 2).
- Idle Bricktrons: the idle restart now waits longer for each Bricktron that keeps failing (up to 120 s) instead of
  restarting everyone every few seconds; fewer wrong task choices on blocks.
  Bricktrons inactifs : la relance attend plus longtemps pour un Bricktron qui échoue encore (jusqu'à 120 s) au lieu de
  relancer tout le monde toutes les quelques secondes ; moins de mauvais choix de blocs.
- Empty building sites keep their workers (host only); stuck workers are freed more reliably.
  Les chantiers vides gardent leurs ouvriers (hôte seulement) ; les ouvriers coincés sont mieux dégagés.
- Less memory churn in frequent checks (carrying, labels, icons, paths): fewer slowdowns and freezes.
  Moins d'allocations dans les vérifications fréquentes (portage, étiquettes, icônes, trajets) : moins de lenteurs et de gels.
- No more error spam when hovering task buttons after a building site disappeared.
  Plus d'erreurs en série au survol des boutons de tâches après la disparition d'un chantier.
- Build menus (Structures, Blocks) that would not open after loading some saves: an error in an end-of-frame game
  action no longer stops all the following ones.
  Menus de construction (Structures, Blocs) qui ne s'ouvraient plus après le chargement de certaines parties : une
  erreur dans une action de fin d'image du jeu n'arrête plus toutes les suivantes.
- Fewer repeated mining lines in the log. / Moins de lignes de minage répétées dans le journal.
- Bricktrons can pick tasks, and build, on the other side of a portal or a ladder (Magique and Logistique plugins).
  Les Bricktrons peuvent choisir des tâches, et construire, de l'autre côté d'un portail ou d'une échelle (plugins Magique et Logistique).
- Clearer log lines explaining why Bricktrons do not use a portal or a ladder on their own.
  Lignes de journal plus claires qui expliquent pourquoi les Bricktrons n'empruntent pas seuls un portail ou une échelle.

## 0.41.0
### Changed / Modifié
- Ladders and wheelbarrows move to the new **Logistique** plugin; blue crystals, magic furnace and portals to the new
  **Magique** plugin. Install them too to keep this content; their settings are copied from this plugin once.
  Les échelles et brouettes passent dans le nouveau plugin **Logistique** ; cristaux bleus, fournaise magique et portails
  dans le nouveau plugin **Magique**. Installez-les aussi pour garder ce contenu ; leurs réglages sont repris une fois.
- If this plugin is updated alone, the log warns that ladders and wheelbarrows (Logistique) or crystals, magic furnace
  and portals (Magique) of your saves will not be loaded. The old `[Echelle]` and `[Cristaux]` settings no longer do anything.
  Si ce plugin est mis à jour seul, le journal prévient que les échelles et brouettes (Logistique) ou les cristaux,
  la fournaise magique et les portails (Magique) de vos sauvegardes ne seront pas chargés. Les anciens réglages
  `[Echelle]` et `[Cristaux]` n'ont plus d'effet.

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

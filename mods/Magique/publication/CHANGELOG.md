# Changelog — Castle Story Rework – Arcane

Player-facing summary. Full technical log: `docs/CHANGELOG.md` in the GitHub repository.
Résumé pour les joueurs. Journal technique complet : `docs/CHANGELOG.md` dans le dépôt GitHub.

## 0.3.5
### Changed / Modifié
- The builder mage works at workshops again (chopping block, forge, loom…): he holds the workshop's tool while working,
  then takes his wand back.
  Le mage bâtisseur travaille de nouveau aux ateliers (billot, forge, métier à tisser…) : il tient l'outil de l'atelier
  le temps du travail, puis reprend sa baguette.

## 0.3.4
### Changed / Modifié
- Portals: Bricktrons use them more often instead of walking (new *PortailCoutTrajet* setting). Requires Smarter
  Bricktrons 0.43.2.
  Portails : les Bricktrons les prennent plus souvent au lieu de marcher (nouveau réglage *PortailCoutTrajet*). Demande
  Smarter Bricktrons 0.43.2.
- Builder mage kit: smaller icons in the altar's craft menu and queue, the same size as the game's crystals.
  Kit de mage bâtisseur : icônes plus petites dans le menu Fabriquer et la file de l'autel, à la taille des cristaux du
  jeu.
- Magic furnace: slightly smaller icon for the purified crystal recipe.
  Fournaise magique : icône un peu plus petite pour la recette du cristal purifié.
### Fixed / Corrigé
- A builder mage kit piece dropped on the ground (for example when the mage takes a soldier's weapon) no longer falls
  through the terrain and vanishes: it is put back on the ground where it was dropped, then into a tool rack. A lost wand can be
  crafted again on its own at the altar.
  Une pièce du kit de mage bâtisseur lâchée au sol (par exemple quand le mage prend une arme de soldat) ne traverse plus
  le terrain pour disparaître : elle est reposée sur le sol où elle a été lâchée, puis au râtelier. Une baguette perdue se refabrique
  seule à l'autel.
- The builder mage no longer works at workshops (chopping block, forge, loom…) with his tools hidden: he leaves that
  to workers.
  Le mage bâtisseur ne travaille plus aux ateliers (billot, forge, métier à tisser…) avec ses outils cachés : il laisse
  ce travail aux ouvriers.

## 0.3.3
### Changed / Modifié
- The builder mage now shows « Builder mage » under his name, above his head (on hover, when selected, or with the
  name tags key).
  Le mage bâtisseur affiche maintenant « Mage bâtisseur » sous son nom, au-dessus de sa tête (au survol, à la sélection
  ou avec la touche des étiquettes).
- With Logistics, the builder mage no longer picks up an upgraded toolkit and no longer pushes wheelbarrows: he keeps
  to building.
  Avec Logistics, le mage bâtisseur ne prend plus de trousse d'outils améliorés et ne pousse plus de brouette : il s'en
  tient à la construction.
### Fixed / Corrigé
- A builder mage who also wears a Logistics toolkit now obeys the first order to unequip into a tool rack.
  Un mage bâtisseur qui porte aussi une trousse de Logistics obéit maintenant dès le premier ordre de se déséquiper au
  râtelier.
- Unequipping several builder mages at once into one tool rack: those who find it full go to the nearest rack with room
  instead of keeping their kit.
  Déséquiper plusieurs mages bâtisseurs d'un coup vers un même râtelier : ceux qui le trouvent plein vont au râtelier le
  plus proche qui a de la place au lieu de garder leur kit.

## 0.3.2
### Fixed / Corrigé
- The builder mage's portrait no longer sticks out of its frame in the altar's Craft menu: it is now square like the
  game's icons.
  Le portrait du mage bâtisseur ne dépasse plus de son cadre dans le menu Fabriquer de l'autel : il est maintenant carré,
  comme les icônes du jeu.
### Changed / Modifié
- The builder mage kit now shows one line per piece (wand, cape, hat) in the workshop queue, each with its own cost:
  remove the pieces you do not need, for example to replace only a lost wand.
  Le kit de mage bâtisseur s'affiche maintenant pièce par pièce (baguette, cape, chapeau) dans la file de l'atelier,
  chacune avec son coût : retirez celles dont vous n'avez pas besoin, par exemple pour ne refaire qu'une baguette perdue.
- Each piece has its own icon, drawn to look like it: crystal wand, blue cape, pointed hat.
  Chaque pièce a sa propre icône, dessinée à son image : baguette à cristal, cape bleue, chapeau pointu.

## 0.3.1
### Fixed / Corrigé
- Three error lines `AdjectiveInfo … could not be found` no longer appear in the BepInEx log at startup (a leftover
  diagnostic read the crystal types too early). Nothing changes in game.
  Trois lignes d'erreur `AdjectiveInfo … could not be found` n'apparaissent plus dans le journal BepInEx au démarrage
  (un reste de diagnostic lisait les types de cristaux trop tôt). Rien ne change en jeu.

## 0.3.0
### Changed / Modifié
- The mod is renamed **Arcane** (package `CastleStoryRework_Arcane`, file `CastleStoryRework.Arcane.dll`).
  Your settings and saves are kept. **Installing by hand? Delete the old `CastleStoryRework.Magique.dll`** from
  `BepInEx\plugins` (BepInEx ignores it, and the log now points it out). Mod managers: the old package
  `CastleStoryRework_Magique` is deprecated, install this one instead.
  Le mod s'appelle désormais **Arcane** (paquet `CastleStoryRework_Arcane`, fichier `CastleStoryRework.Arcane.dll`).
  Vos réglages et vos sauvegardes sont gardés. **Installation à la main ? Supprimez l'ancien `CastleStoryRework.Magique.dll`**
  de `BepInEx\plugins` (BepInEx l'ignore, et le journal le signale désormais). Gestionnaires de mods : l'ancien
  paquet `CastleStoryRework_Magique` est abandonné, installez celui-ci à la place.
- Requires Smarter Bricktrons 0.42.0 (the AI mod under its new name).
  Demande Smarter Bricktrons 0.42.0 (le mod d'IA sous son nouveau nom).

## 0.2.3
### Changed / Modifié
- The description links to the Complete Pack, which installs every published Castle Story Rework mod at once.
  Nothing changes in game.
  La description renvoie au Complete Pack, qui installe d'un coup tous les mods Castle Story Rework publiés.
  Rien ne change en jeu.

## 0.2.2
### Changed / Modifié
- Description: the link to the required AI plugin now opens its page on the site you are browsing (Thunderstore or
  Nexus Mods). No change in game.
  Description : le lien vers le plugin IA requis ouvre maintenant sa page sur le site que vous consultez (Thunderstore ou
  Nexus Mods). Aucun changement en jeu.

## 0.2.1
### Changed / Modifié
- New plugin identifier `fr.kiwisavage.castlestoryrework.magique`: your settings are carried over automatically at the
  first launch (the old file is kept with the `.ancien` extension). Update all Castle Story Rework mods together.
  Nouvel identifiant du plugin `fr.kiwisavage.castlestoryrework.magique` : vos réglages sont repris automatiquement au
  premier lancement (l'ancien fichier est gardé avec l'extension `.ancien`). Mettez à jour tous les mods Castle Story
  Rework ensemble.

## 0.2.0
### Added / Ajouté
- Builder mage: a builder mage kit (wand, cape, pointed hat) made at the magic workshop. The Bricktron who puts it on
  at the rack makes building materials fly from nearby storage to the blocks he builds (settings in *Mage bâtisseur*).
  Mage bâtisseur : un kit (baguette, cape, chapeau pointu) fabriqué à l'atelier de magie. Le Bricktron qui l'enfile au
  râtelier fait voler les matériaux d'un stockage proche jusqu'aux blocs qu'il construit (réglages *Mage bâtisseur*).
  An archer or artificer wearing a mage piece keeps his job; the kit always costs at least 3 ingredients.
  Un archer ou un artificier qui porte une pièce du mage garde son métier ; le kit coûte toujours au moins 3 ingrédients.
  A kit put back on a rack shows the wand, cape and pointed hat (not the artificer's staff, satchel and hat).
  Un kit rangé sur un râtelier montre la baguette, la cape et le chapeau pointu (et non le bâton, la sacoche et le chapeau d'artificier).
- Finished purified crystals waiting to be carried away now sit on the magic altar, for every player.
  Les cristaux purifiés terminés, en attente d'être emportés, sont maintenant posés sur l'autel magique, chez tous les joueurs.
- A Bricktron going through a portal stops in front of the veil while fireflies are drawn in, then teleports (0.6 s,
  setting *PortailDelaiPassage*, 0 = instant as before).
  Un Bricktron qui passe un portail s'arrête devant le voile pendant l'aspiration des lucioles, puis il est téléporté
  (0,6 s, réglage *PortailDelaiPassage*, 0 = immédiat comme avant).
### Changed / Modifié
- Hovering a storage that holds blue and purified crystal now shows one line per crystal, each with its own icon and count.
  Le survol d'un stockage qui contient du cristal bleu et du cristal purifié montre une ligne par cristal, chacune avec son icône et sa quantité.
- Portal fireflies and spawn sound are now seen and heard by every player, not only the host.
  Les lucioles et le son de passage des portails sont maintenant vus et entendus par tous les joueurs, pas seulement l'hôte.
- Portal messages, "Keep Blue Crystal", portal and magic furnace names and tooltips follow the game language.
  Les messages du portail, « Garder le cristal bleu », les noms et infobulles du portail et de la fournaise magique
  suivent la langue du jeu.
- Builder mage: he now builds from a distance much more often (up to 11 cells, he only walks until in range),
  carries up to 3 loads by magic, orbiting around him in a blue glow, and the material flies from his hand
  (settings *ChargesPorteesParMagie*, *OrbiteDesCharges*).
  Mage bâtisseur : il construit beaucoup plus souvent à distance (jusqu'à 11 cases, il ne marche que jusqu'à portée),
  porte jusqu'à 3 charges par magie, en orbite autour de lui dans une lueur bleue, et le matériau part de sa main
  (réglages *ChargesPorteesParMagie*, *OrbiteDesCharges*).
- Builder mage cape: wider, opaque from every side, and supple: it flows behind him when he walks or turns and
  falls back at rest (setting *SouplesseCape*).
  Cape du mage bâtisseur : plus large, opaque de tous les côtés, et souple : elle flotte derrière lui quand il marche
  ou tourne et retombe au repos (réglage *SouplesseCape*).
- Builder mage cape: shaped on the Bricktron's real body, it no longer goes through the back and covers him from the
  neck to the thighs.
  Cape du mage bâtisseur : taillée sur le vrai corps du Bricktron, elle ne traverse plus le dos et le couvre du cou
  jusqu'aux cuisses.
### Fixed / Corrigé
- A mage piece left on the ground (the wand could get lost) is put back into the nearest tool rack with room after
  about 20 seconds. / Une pièce du mage laissée au sol (la baguette pouvait se perdre) est remise dans le râtelier le
  plus proche qui a de la place au bout de 20 secondes environ.
- A tool rack mixing mage pieces with other tools now gives the full mage kit, or leaves the mage pieces out of the
  other kit; a worker with empty hands can take back a lone mage piece (such as the pointed hat) with a right-click,
  and rack tidying no longer moves mage pieces.
  Un râtelier qui mêle des pièces du mage à d'autres outils donne maintenant le kit de mage entier, ou laisse les
  pièces du mage hors de l'autre kit ; un ouvrier les mains
  vides reprend une pièce de mage isolée (le chapeau pointu par exemple) par un clic droit, et le rangement des
  râteliers ne déplace plus les pièces du mage.
- Builder mage: the order to unequip on a tool rack works again; the three pieces go back to the rack and he becomes
  a worker again.
  Mage bâtisseur : l'ordre de déséquiper sur un râtelier fonctionne ; les trois pièces retournent au râtelier et il
  redevient ouvrier.
- Builder mage worn: the pointed hat sits on top of the head and the cape hangs close to the back, from the neck down;
  the wand is clearly visible and held tip up and forward; the original staff, satchel and hat never show up; the game's tools (axe, hammer, pick) are hidden while the wand is held, and come back when it is
  put away.
  Mage bâtisseur porté : le chapeau pointu est sur le sommet de la tête et la cape pend contre le dos, depuis le cou ;
  la baguette est bien visible, tenue pointe vers l'avant et le haut ; le bâton, la sacoche et le chapeau d'origine ne
  réapparaissent plus ; les outils du jeu (hache, marteau, pioche) sont cachés tant que la
  baguette est tenue et reviennent quand elle est rangée.
- Hovering a blue crystal pallet shows the crystal icon again. / Le survol d'une palette de cristaux bleus montre de
  nouveau l'icône du cristal.
- Builder mage kit: the wand, pointed hat and cape now look like mage gear when worn (no more red cap, satchel or
  floating crystal).
  Kit du mage bâtisseur : la baguette, le chapeau pointu et la cape ont maintenant l'air d'un équipement de mage une fois
  portés (plus de casquette rouge, de sacoche ni de cristal qui flotte).
- Builder mage kit: the magic altar no longer stops after the wand. The finished wand is carried away so the cape and
  the hat can be made, and the altar now accepts purified crystals for the kit.
  Kit du mage bâtisseur : l'autel magique ne s'arrête plus après la baguette. La baguette finie est emportée pour que la
  cape et le chapeau soient fabriqués, et l'autel accepte maintenant le cristal purifié pour le kit.
- The magic altar blueprint now shows its silhouette while placing it (also the arch portal).
  Le plan de l'autel magique montre sa silhouette pendant le placement (le portail en arche aussi).
- Builder mage kit: each step is now written in the log (piece started, made, left in the workshop, rack) to find why
  the order stopped after the wand; the altar now accepts purified crystal.
  Kit du mage bâtisseur : chaque étape est écrite dans le journal (pièce démarrée, fabriquée, laissée à l'atelier,
  râtelier) pour trouver pourquoi la commande s'arrêtait après la baguette ; l'autel accepte le cristal purifié.
- Portal fireflies no longer leave a trail.
  Les lucioles des portails ne laissent plus de traînée.
- A harmless warning about a missing network type no longer appears in the log at startup.
  Un avertissement sans gravité sur un type réseau introuvable n'apparaît plus dans le journal au lancement.
- Builder mage: ordering the kit at the magic workshop is now recognised (the kit was never detected), and portal
  messages in the log are limited to orders that involve a portal.
  Mage bâtisseur : la commande du kit à l'atelier de magie est maintenant reconnue (le kit n'était jamais détecté), et
  les messages du portail dans le journal se limitent aux ordres qui concernent un portail.

## 0.1.1
### Added / Ajouté
- The magic furnace is now a stone altar with a floating crystal; raw crystals appear on it while purifying.
  La fournaise magique devient un autel de pierre au cristal flottant ; des cristaux bruts y apparaissent pendant la purification.
- While it works, the altar now has fireflies spiralling up to the crystal, sparks drawn into it and a flash for each crystal made (setting *FournaiseLucioles*).
  Pendant la fabrication, l'autel a maintenant des lucioles qui montent en spirale vers le cristal, des étincelles aspirées et un éclair à chaque cristal produit (réglage *FournaiseLucioles*).
- Portals become a stone arch with crystals, a moving blue veil, light and fireflies; fireflies and a spawn sound when a
  Bricktron goes through (host only). Settings in the new *Apparence magique* section (old looks still available).
  Les portails deviennent une arche de pierre à cristaux, voile bleu animé, lumière et lucioles ; lucioles et son
  d'apparition au passage d'un Bricktron (hôte seulement). Réglages dans la nouvelle section *Apparence magique*
  (anciennes apparences toujours disponibles).
- Hovering the Portal and Magic furnace buttons in the build menu shows their cost and what they do (and the purified
  crystal recipe for the furnace).
  Au survol des boutons Portail et Fournaise magique du menu de construction : leur coût et leur rôle (et la recette du
  cristal purifié pour la fournaise).
- New build-menu icons for the crystal altar and the stone arch (old looks keep their old icons).
  Nouvelles icônes du menu de construction pour l'autel de cristal et l'arche de pierre (les anciennes apparences gardent leurs icônes).
- Order Bricktrons onto a portal and they walk through it (to the nearest destination if there are several). Host only
  in multiplayer. Settings in the new *Portails* section.
  Un ordre sur un portail fait traverser les Bricktrons (vers la destination la plus proche s'il y en a plusieurs).
  Hôte seulement en multijoueur. Réglages dans la nouvelle section *Portails*.
- **Cross the Portal** button in the portal's wheel (hold right click on the arch with Bricktrons selected); with
  several destinations it opens a sub-wheel, one button per portal (« Portal #1 - 123 blocks », up to 8). Works for
  every player.
  Bouton **Traverser le portail** dans la roue du portail (clic droit maintenu sur l'arche, Bricktrons sélectionnés) ;
  avec plusieurs destinations, il ouvre une sous-roue, un bouton par portail (« Portail n°1 - 123 blocs », 8 au plus).
  Marche pour tous les joueurs.
- Bricktrons now use portals on their own during their tasks (fetching, delivering, storing…).
  Les Bricktrons empruntent maintenant les portails d'eux-mêmes pendant leurs tâches (chercher, livrer, ranger…).
### Changed / Modifié
- Portals take 3 cells in height. / Les portails occupent 3 cases de haut.
- The separate portal destination window is gone: the destination is chosen in the game's own wheel.
  La fenêtre à part de choix de destination du portail disparaît : la destination se choisit dans la roue du jeu.
- Changing *FournaiseAutel* or *PortailArche* takes effect at the next game start; in multiplayer, use the same
  *PortailArche* value for every player.
  Changer *FournaiseAutel* ou *PortailArche* prend effet au prochain lancement du jeu ; en multijoueur, même valeur de
  *PortailArche* pour tous les joueurs.
### Fixed / Corrigé
- Bricktrons often stopped in front of a portal instead of going through it on their own.
  Les Bricktrons s'arrêtaient souvent devant un portail au lieu de le traverser d'eux-mêmes.
- Portals stopped leading to a portal after something was built or dug next to it; with 3 portals or more, every
  portal still leads to every other one.
  Les portails ne menaient plus vers un portail après une construction ou un minage à côté de lui ; avec 3 portails ou
  plus, chaque portail mène toujours à tous les autres.
- Portals were never finished: their cost could become 16 purified crystals; a portal blueprint that already has its
  materials is now turned into a portal.
  Les portails n'étaient jamais terminés : leur coût pouvait monter à 16 cristaux purifiés ; un plan de portail qui a
  déjà ses matériaux devient maintenant un portail.
- Misleading or empty lines in the log (purified crystal, current recipe, storage menu); shorter log at startup
  (detailed object dumps only with the new *JournalDetaille* setting).
  Lignes trompeuses ou vides dans le journal (cristal purifié, recette en cours, menu du stockage) ; journal plus court
  au démarrage (relevés détaillés seulement avec le nouveau réglage *JournalDetaille*).
- Some buildings (magic workshop, bomb workshop) never finished: they waited for blue crystals that were not in their
  cost. Blueprints already affected are repaired when the game is loaded (blue crystals already delivered are put down
  next to them).
  Certaines structures (atelier de magie, atelier des bombes) ne se validaient jamais : elles attendaient des cristaux
  bleus absents de leur coût. Les plans déjà touchés sont réparés au chargement (les cristaux bleus déjà livrés sont
  posés au sol à côté).
- Portals were never finished by Bricktrons; portal blueprints already placed are repaired when loaded.
  Les Bricktrons ne terminaient jamais les portails ; les plans de portail déjà posés sont réparés au chargement.
- The altar's stone was bright orange; the altar and the portal arch now use the game's own stone block texture.
  La pierre de l'autel était orange vif ; l'autel et l'arche du portail ont maintenant la texture des blocs de pierre du jeu.
- The magic furnace's wheel (hold right click) offered iron and glass; it now offers the purified crystal.
  La roue de la fournaise magique (clic droit maintenu) proposait le fer et le verre ; elle propose maintenant le cristal purifié.
- Clicking a portal with Bricktrons made them stop in front of it; they now go through.
  Un clic sur un portail avec des Bricktrons les arrêtait devant ; ils le traversent maintenant.
- Bricktrons sent to a portal (click, portal number, or *Move to* in the wheel) sometimes never went through; they
  now always end up on the other side.
  Les Bricktrons envoyés vers un portail (clic, numéro de portail ou *Se déplacer vers* de la roue) ne le traversaient
  parfois jamais ; ils arrivent maintenant toujours de l'autre côté.

## 0.1.0 — first release / première version
### Added / Ajouté
- Blue crystals, magic furnace, teleport portals and glowing pallets, previously in the AI plugin (0.40.1), now in
  their own plugin. Requires the AI plugin 0.41.0 or later. Your crystal settings are copied once from the AI plugin's settings file.
  Cristaux bleus, fournaise magique, portails de téléportation et palettes lumineuses, auparavant dans le plugin IA
  (0.40.1), ont maintenant leur propre plugin. Nécessite le plugin IA 0.41.0 ou plus récent. Vos réglages des cristaux sont repris une
  fois du fichier de réglages de l'IA.

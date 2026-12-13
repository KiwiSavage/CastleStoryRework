# Changelog — Castle Story Rework Magique

Player-facing summary. Full technical log: `docs/CHANGELOG.md` in the GitHub repository.
Résumé pour les joueurs. Journal technique complet : `docs/CHANGELOG.md` dans le dépôt GitHub.

## 0.2.0
### Added / Ajouté
- Finished purified crystals waiting to be carried away now sit on the magic altar, for every player.
  Les cristaux purifiés terminés, en attente d'être emportés, sont maintenant posés sur l'autel magique, chez tous les joueurs.
- A Bricktron going through a portal stops in front of the veil while fireflies are drawn in, then teleports (0.6 s,
  setting *PortailDelaiPassage*, 0 = instant as before).
  Un Bricktron qui passe un portail s'arrête devant le voile pendant l'aspiration des lucioles, puis il est téléporté
  (0,6 s, réglage *PortailDelaiPassage*, 0 = immédiat comme avant).
### Changed / Modifié
- Portal fireflies and spawn sound are now seen and heard by every player, not only the host.
  Les lucioles et le son de passage des portails sont maintenant vus et entendus par tous les joueurs, pas seulement l'hôte.
### Fixed / Corrigé
- Portal fireflies no longer leave a trail.
  Les lucioles des portails ne laissent plus de traînée.
- A harmless warning about a missing network type no longer appears in the log at startup.
  Un avertissement sans gravité sur un type réseau introuvable n'apparaît plus dans le journal au lancement.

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

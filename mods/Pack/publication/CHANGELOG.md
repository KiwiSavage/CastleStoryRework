# Changelog — Castle Story Rework – Complete Pack

Player-facing summary. The pack gets a new version whenever one of its mods changes; each mod's own changelog says what
changed in it.
Résumé pour les joueurs. Le pack change de version dès que l'un de ses mods change ; le journal de chaque mod dit ce
qui a changé dans ce mod.

## 0.3.6
### Changed / Modifié
- Weather 0.2.2: the weather volume is now the first setting of Weather in the F1 menu.
  Weather 0.2.2 : le volume de la météo est désormais le premier réglage de Weather dans le menu F1.
- Arcane 0.3.5: the builder mage works at workshops again, holding the workshop's tool, then takes his wand back.
  Arcane 0.3.5 : le mage bâtisseur travaille de nouveau aux ateliers, l'outil de l'atelier en main, puis reprend sa baguette.

## 0.3.5
### Fixed / Corrigé
- Wardrobe 0.1.3: in multiplayer, players who join a game now earn points for their blocks, resources and waves
  (every player, host included, needs this version). A clear message now says when you have enough points to unlock a
  tier.
  Wardrobe 0.1.3 : en multijoueur, les joueurs qui rejoignent une partie gagnent maintenant des points pour leurs blocs,
  leurs ressources et les vagues (tous les joueurs, hôte compris, doivent avoir cette version). Un message clair dit maintenant quand on a assez de points pour débloquer un palier.
- Performance 0.11.0: in multiplayer, units move smoothly for players who join a game, and a lagging player no longer
  places the same block twice.
  Performance 0.11.0 : en multijoueur, les unités avancent sans à-coups chez les joueurs qui rejoignent une partie, et un
  joueur qui lagge ne pose plus deux fois le même bloc.
- Logistics 0.2.3: Bricktrons no longer fall once they reach the top of a ladder; hold right-click on a wheelbarrow to
  open its wheel menu, without selecting it first; in multiplayer, Bricktrons no longer stay in the climbing animation
  for players who joined; Bricktrons carrying a toolkit prefer tasks that need a tool.
  Logistics 0.2.3 : les Bricktrons ne tombent plus une fois arrivés en haut d'une échelle ; un clic droit maintenu sur une
  brouette ouvre sa roue, sans la sélectionner d'abord ; en multijoueur, les Bricktrons ne restent plus en animation de
  grimpe chez les joueurs qui ont rejoint ; les porteurs de trousse préfèrent les tâches à outil.
- Arcane 0.3.4: a dropped builder mage kit piece no longer falls through the terrain and vanishes; the builder mage no
  longer works at workshops (chopping block, forge…) with his tools hidden.
  Arcane 0.3.4 : une pièce du kit de mage bâtisseur lâchée au sol ne traverse plus le terrain pour disparaître ; le mage
  bâtisseur ne travaille plus aux ateliers (billot, forge…) avec ses outils cachés.
- Smarter Bricktrons 0.43.2: in multiplayer, with *Repair on the whole map*, players who join no longer see repair
  markers on blocks already repaired.
  Smarter Bricktrons 0.43.2 : en multijoueur, avec *Réparation sur toute la carte*, les joueurs qui rejoignent ne voient
  plus de marques de réparation sur les blocs déjà réparés.
### Changed / Modifié
- Arcane 0.3.4: smaller icons for the builder mage kit.
  Arcane 0.3.4 : icônes plus petites pour le kit de mage bâtisseur.
- Weather 0.2.1: quieter storms.
  Weather 0.2.1 : orages moins bruyants.

## 0.3.4
### Added / Ajouté
- Wardrobe 0.1.2 joins the pack: points earned by playing unlock hats, tints and bags for your Bricktrons
  (cosmetic only).
  Wardrobe 0.1.2 entre dans le pack : des points gagnés en jouant débloquent chapeaux, teintes et sacs pour vos
  Bricktrons (purement visuel).
### Changed / Modifié
- Arcane 0.3.3: the builder mage shows « Builder mage » under his name, and no longer takes upgraded toolkits or
  wheelbarrows (with Logistics).
  Arcane 0.3.3 : le mage bâtisseur affiche « Mage bâtisseur » sous son nom, et ne prend plus de trousse d'outils
  améliorés ni de brouette (avec Logistics).
- Logistics 0.2.2 (with Smarter Bricktrons 0.43.1): a Bricktron told to *Hold Position* no longer rushes to a nearby
  wheelbarrow.
  Logistics 0.2.2 (avec Smarter Bricktrons 0.43.1) : un Bricktron à qui l'on dit *Tenir sa position* ne fonce plus vers
  une brouette voisine.

## 0.3.3
### Changed / Modifié
- Logistics 0.2.1: the wheelbarrow shed blueprint is no longer installed.
  Logistics 0.2.1 : le plan de l'abri à brouettes n'est plus installé.
- Arcane 0.3.2: the builder mage's portrait no longer sticks out of its frame.
  Arcane 0.3.2 : le portrait du mage bâtisseur ne dépasse plus de son cadre.
- Arcane 0.3.2: the builder mage kit is crafted piece by piece in the workshop queue.
  Arcane 0.3.2 : le kit de mage bâtisseur se fabrique pièce par pièce dans la file de l'atelier.

## 0.3.2
### Fixed / Corrigé
- Mod managers no longer fail to install the pack with "CastleStoryRework_ConfigurationManager could not be found":
  that package was turned down by Thunderstore, so the pack no longer depends on it. The **F1 settings menu** is now
  only in the all-in-one zip (Nexus Mods, GitHub Releases); mod manager users can install BepInEx.ConfigurationManager
  by hand.
  Les gestionnaires de mods n'échouent plus à installer le pack avec « CastleStoryRework_ConfigurationManager could not
  be found » : ce paquet a été refusé par Thunderstore, le pack n'en dépend donc plus. Le **menu des réglages F1** n'est
  plus que dans le zip tout-en-un (Nexus Mods, GitHub Releases) ; avec un gestionnaire de mods, on peut installer
  BepInEx.ConfigurationManager à la main.

## 0.3.1
### Changed / Modifié
- Arcane 0.3.1 (three error lines removed from the log at startup; nothing changes in game).
  Arcane 0.3.1 (trois lignes d'erreur retirées du journal au démarrage ; rien ne change en jeu).

## 0.3.0
### Added / Ajouté
- The **F1 settings menu** (*CastleStoryRework_ConfigurationManager* 19.1.0) is now installed with the pack by mod
  managers too.
  Le **menu des réglages F1** (*CastleStoryRework_ConfigurationManager* 19.1.0) s'installe désormais aussi avec le
  pack dans les gestionnaires de mods.
### Fixed / Corrigé
- Smarter Bricktrons 0.43.0: with Thunderstore Mod Manager or r2modman, the mods now load on the first launch, with
  nothing to fix by hand.
  Smarter Bricktrons 0.43.0 : avec Thunderstore Mod Manager ou r2modman, les mods se chargent dès le premier
  lancement, sans rien corriger à la main.

## 0.2.0
### Changed / Modifié
- The mods have English names: AI → Smarter Bricktrons 0.42.0, Logistique → Logistics 0.2.0, Magique → Arcane 0.3.0,
  Meteo → Weather 0.2.0, Perf → Performance 0.10.0. Settings and saves are kept. Mod manager: uninstall the old
  packages (CastleStoryRework_AI, _Logistique, _Magique, _Meteo, _Perf) if they stay listed. Manual install: delete the old
  `CastleStoryRework.AI.dll`, `.Logistique.dll`, `.Magique.dll`, `.Meteo.dll` and `.Perf.dll` (the BepInEx log warns
  you if one is left).
  Les mods prennent des noms anglais : IA → Smarter Bricktrons 0.42.0, Logistique → Logistics 0.2.0, Magique → Arcane
  0.3.0, Météo → Weather 0.2.0, Perf → Performance 0.10.0. Réglages et sauvegardes sont gardés. Gestionnaire de mods :
  désinstallez les anciens paquets (CastleStoryRework_AI, _Logistique, _Magique, _Meteo, _Perf) s'ils restent listés. Installation à la main :
  supprimer les anciennes `CastleStoryRework.AI.dll`, `.Logistique.dll`, `.Magique.dll`, `.Meteo.dll` et `.Perf.dll`
  (le journal BepInEx prévient s'il en reste une).

## 0.1.2
### Changed / Modifié
- Updated mods: AI 0.41.4, Logistique 0.1.4, Magique 0.2.3, Meteo 0.1.3, Perf 0.9.3. Their descriptions now link to
  this pack; nothing changes in game.
  Mods mis à jour : IA 0.41.4, Logistique 0.1.4, Magique 0.2.3, Météo 0.1.3, Perf 0.9.3. Leurs descriptions renvoient
  maintenant à ce pack ; rien ne change en jeu.

## 0.1.1
### Changed / Modifié
- Same mods as 0.1.0. The description no longer mentions a Nexus Collection: there is none (collections are made
  with Vortex, which does not support Castle Story).
  Mêmes mods que la 0.1.0. La description ne parle plus d'une Collection Nexus : il n'y en a pas (les collections se
  font avec Vortex, qui ne gère pas Castle Story).

## 0.1.0
### Added / Ajouté
- First version: AI 0.41.3, Logistique 0.1.3, Magique 0.2.2, Meteo 0.1.2, Perf 0.9.2; the all-in-one zip adds BepInEx 5 and the F1
  settings menu (ConfigurationManager, French names).
  Première version : IA 0.41.3, Logistique 0.1.3, Magique 0.2.2, Météo 0.1.2, Perf 0.9.2 ; le zip tout-en-un ajoute BepInEx 5 et le
  menu des réglages F1 (ConfigurationManager, noms français).

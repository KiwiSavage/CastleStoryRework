# Changelog — Castle Story Rework – Wardrobe

Player-facing summary. Full technical log: `docs/CHANGELOG.md` in the GitHub repository.
Résumé pour les joueurs. Journal technique complet : `docs/CHANGELOG.md` dans le dépôt GitHub.

## 0.1.3
### Fixed / Corrigé
- Multiplayer: players who join a game now earn points for their own blocks and resources, and for waves repelled.
  Until now only the host did. Every player, host included, needs version 0.1.3.
  Multijoueur : les joueurs qui rejoignent une partie gagnent maintenant des points pour leurs propres blocs et
  ressources, et pour les vagues repoussées. Jusqu'ici, seul l'hôte en gagnait. Tous les joueurs, hôte compris, doivent
  avoir la version 0.1.3.
### Changed / Modifié
- A clearer message, shown for 8 seconds, when you have enough points to unlock the next tier: "Enough points to unlock:
  … open the wardrobe". It now covers both tracks when the points are shared.
  Message plus clair, affiché 8 secondes, quand on a assez de points pour débloquer le palier suivant : « Assez de points
  pour débloquer : … ouvrez la garde-robe ». Il couvre maintenant les deux voies quand les points sont communs.

## 0.1.2
### Added / Ajouté
- Wardrobe window: one tab per game mode with its points and its five tiers, unlock the next one, from the title
  screen, the gear menu of the HUD or the Escape menu. The game pauses while it is open (single player).
  Fenêtre de la garde-robe : un onglet par mode avec ses points et ses cinq paliers, débloquer le suivant, depuis
  l'écran titre, le menu de la roue dentée du HUD ou le menu Échap. La partie est en pause tant qu'elle est ouverte (solo).
- Points by game mode: Invasion points (waves) unlock the monster outfits, Conquest points (crystals, victory) the
  adventurer outfits. Each tier is a full outfit: a hat, a colour and an accessory (Halloween candy bags included).
  Prices 800 / 2,000 / 4,000 / 7,000 / 12,000 (F1). Other modes give no points unless set in F1.
  Points par mode : les points d'Invasion (vagues) débloquent les tenues de monstres, ceux de Conquête (cristaux,
  victoire) les tenues d'aventuriers. Chaque palier est une tenue complète : un chapeau, une teinte et un accessoire
  (sacs de bonbons d'Halloween compris). Prix 800 / 2 000 / 4 000 / 7 000 / 12 000 (F1). Les autres modes ne
  rapportent rien, sauf réglage F1.
  A Conquest victory only pays if there was at least one opponent at the start of the game.
  Une victoire en Conquête ne rapporte que s'il y avait au moins un adversaire au début de la partie.
- "Remove all (everyone)" in the wardrobe wheel and a settings box (F1): removes the outfits of all your Bricktrons,
  after a second click to confirm. Points and tiers are kept.
  « Tout retirer (tous) » dans la roue de la garde-robe et une case des réglages (F1) : retire les tenues de tous vos
  Bricktrons, après un second clic de confirmation. Points et paliers gardés.
- The banner says when a hat or bag is hidden by a profession helmet or a quiver.
  Le bandeau signale quand un chapeau ou un sac est caché par un casque de métier ou un carquois.
### Changed / Modifié
- Points earned with earlier versions are given back once, sorted by mode, and every tier must be bought again.
  Outfits already worn are hidden until their tier is bought back, then come back on their own. The wheel only offers
  unlocked items.
  Les points gagnés avec les versions précédentes sont rendus une fois, rangés par mode, et tous les paliers sont à
  racheter. Les tenues déjà portées sont cachées jusqu'au rachat de leur palier, puis reviennent seules. La roue ne
  propose plus que les objets débloqués.
- The "Unlock" button of the wardrobe wheel, greyed out while points are missing, now says "N more points needed".
  Le bouton « Débloquer » de la roue, grisé tant que les points manquent, affiche « Il manque N points ».
- Pumpkin, giant eye and alien head are worn as helmets: the Bricktron's head no longer pokes through.
  Citrouille, œil géant et tête d'extraterrestre se portent en casque : la tête du Bricktron ne dépasse plus.
- New icons for the buttons of the wardrobe wheel, one per action.
  Nouvelles icônes pour les boutons de la roue de la garde-robe, une par action.
- The "Wardrobe" button is now a real button of the left column, in every submenu too: just before "Quit" in the main columns,
  just before "Back" in submenus (Play, Options…), on the title screen and in the Escape menu.
  Le bouton « Garde-robe » est maintenant un vrai bouton de la colonne de gauche, aussi dans chaque sous-menu : juste avant
  « Quitter » dans les colonnes principales, juste avant « Retour » dans les sous-menus (Jouer, Options…), à l'écran titre et dans le menu Échap.
- The wardrobe window and the banner take the look of the game (dark wood, gold, game font).
  La fenêtre de la garde-robe et le bandeau prennent l'allure du jeu (bois sombre, or, police du jeu).
- The "Wardrobe" button shows the mod icon (black hanger and trousers) instead of the cogwheel, and looks like the other
  buttons in the in-game Options menu (it was drawn as a big title).
  Le bouton « Garde-robe » montre l'icône du mod (cintre et pantalon en noir) au lieu du rouage, et ressemble aux autres
  boutons dans le menu Options en partie (il s'affichait en grand titre).
- Sharper wardrobe window: text, icons, frames and outfit previews are drawn at the real screen resolution.
  Fenêtre de la garde-robe plus nette : texte, icônes, cadres et aperçus des tenues dessinés à la vraie résolution de l'écran.
- Bricktron names (they did not work): the "Name" button of the wheel is gone. Saved outfits still load.
  Prénoms des Bricktrons (ils ne fonctionnaient pas) : le bouton « Prénom » de la roue disparaît. Les tenues
  sauvegardées se chargent toujours.

## 0.1.1
### Changed / Modifié
- English name **Wardrobe**: the file is now `CastleStoryRework.Wardrobe.dll` (delete the old `CastleStoryRework.Garderobe.dll`).
  Settings and saves are kept.
  Nom anglais **Wardrobe** : le fichier devient `CastleStoryRework.Wardrobe.dll` (supprimez l'ancien `CastleStoryRework.Garderobe.dll`).
  Réglages et sauvegardes gardés.
- Requires Smarter Bricktrons 0.42.0 (the AI mod under its new name).
  Demande Smarter Bricktrons 0.42.0 (le mod d'IA sous son nouveau nom).

## 0.1.0
### Added / Ajouté
- Wardrobe: earn points by building, gathering, surviving days and repelling waves, unlock six tiers, and dress your
  Bricktrons from a "Wardrobe" button of the action wheel (hats, tints, bags, scarf, names). Cosmetic only; appearances
  are kept with each save.
  Garde-robe : gagnez des points en construisant, en récoltant, en passant les jours et en repoussant les vagues,
  débloquez six paliers et habillez vos Bricktrons depuis un bouton « Garde-robe » de la roue (chapeaux, teintes, sacs,
  écharpe, prénoms). Purement visuel ; les apparences sont gardées avec chaque sauvegarde.

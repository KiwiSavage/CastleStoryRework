# Changelog — Castle Story Rework – Wardrobe

Player-facing summary. Full technical log: `docs/CHANGELOG.md` in the GitHub repository.
Résumé pour les joueurs. Journal technique complet : `docs/CHANGELOG.md` dans le dépôt GitHub.

## 0.1.2
### Added / Ajouté
- Wardrobe window: see your points and the six tiers, and unlock the next one, from the title screen, the gear menu of
  the HUD or the Escape menu. The game pauses while it is open (single player).
  Fenêtre de la garde-robe : voir ses points et les six paliers, et débloquer le suivant, depuis l'écran titre, le menu
  de la roue dentée du HUD ou le menu Échap. La partie est en pause tant qu'elle est ouverte (solo).
- Five Halloween candy bags in tier 4.
  Cinq sacs de bonbons d'Halloween au palier 4.
- "Remove all (everyone)" in the wardrobe wheel and a settings box (F1): removes the outfits of all your Bricktrons,
  after a second click to confirm. Points and tiers are kept.
  « Tout retirer (tous) » dans la roue de la garde-robe et une case des réglages (F1) : retire les tenues de tous vos
  Bricktrons, après un second clic de confirmation. Points et paliers gardés.
- The banner says when a hat or bag is hidden by a profession helmet or a quiver.
  Le bandeau signale quand un chapeau ou un sac est caché par un casque de métier ou un carquois.
### Changed / Modifié
- The "Unlock" button of the wardrobe wheel, greyed out while points are missing, now says "N more points needed".
  Le bouton « Débloquer » de la roue, grisé tant que les points manquent, affiche « Il manque N points ».
- Pumpkin, giant eye and alien head are worn as helmets: the Bricktron's head no longer pokes through.
  Citrouille, œil géant et tête d'extraterrestre se portent en casque : la tête du Bricktron ne dépasse plus.
- New icons for the buttons of the wardrobe wheel, one per action.
  Nouvelles icônes pour les boutons de la roue de la garde-robe, une par action.
- On the title screen, the "Wardrobe" button is now a real button of the main menu, under "Options".
  À l'écran titre, le bouton « Garde-robe » est maintenant un vrai bouton du menu principal, sous « Options ».
- The wardrobe window and the banner take the look of the game (dark wood, gold, game font).
  La fenêtre de la garde-robe et le bandeau prennent l'allure du jeu (bois sombre, or, police du jeu).
- Bricktron names (they did not work): the "Name" button of the wheel is gone; tier 1 now holds the hat tints only,
  same price. Saved outfits still load.
  Prénoms des Bricktrons (ils ne fonctionnaient pas) : le bouton « Prénom » de la roue disparaît ; le palier 1 ne
  contient plus que les teintes de chapeau, même prix. Les tenues sauvegardées se chargent toujours.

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

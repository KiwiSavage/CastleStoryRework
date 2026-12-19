# Changelog — Castle Story Rework – Rival

Player-facing summary. Full technical log: `docs/CHANGELOG.md` in the GitHub repository.
Résumé pour les joueurs. Journal technique complet : `docs/CHANGELOG.md` dans le dépôt GitHub.

## 0.1.1
### Changed / Modifié
- Requires Smarter Bricktrons 0.42.0 (the AI mod, renamed). The log warns about DLLs left over from before the
  renaming of the mods.
  Demande Smarter Bricktrons 0.42.0 (le mod d'IA, renommé). Le journal signale les DLL restées d'avant le
  renommage des mods.

## 0.1.0
### Added / Ajouté
- A new "Rival" game mode, right after Conquest in the single player menu (single player only): a Conquest against a
  free Bricktron color that starts on its own crystal, with a small stone castle, workers, knights and archers. It
  recruits soldiers over time and attacks your home crystal every few minutes (warning 30 s before). Half as many
  corrupted crystals. Easy, Normal and Hard presets in the menu. Ordinary Conquest is unchanged.
  Un nouveau mode de jeu « Rival », juste après Conquête dans le menu solo (solo uniquement) : une Conquête contre une
  couleur libre de Bricktrons qui part de son propre cristal, avec un petit château de pierre, des ouvriers, des
  chevaliers et des archers. Il recrute des soldats au fil du temps et attaque votre cristal maison toutes les quelques
  minutes (alerte 30 s avant). Moitié moins de cristaux corrompus. Presets Facile, Normal et Difficile dans le menu.
  La Conquête ordinaire ne change pas.
- Rival soldiers march on your home crystal when an attack is announced, and the Rival castle is built once the map is
  fully loaded. The in-game mode name shows "Rival".
  Les soldats du Rival marchent sur votre cristal maison quand une attaque est annoncée, et le château du Rival est
  posé une fois la carte entièrement chargée. Le nom du mode en partie affiche « Rival ».
### Fixed / Corrigé
- Before an attack, the Rival checks that its soldiers can reach your colony; if not, the attack is cancelled and
  retried later, then a single scout goes first, instead of the whole army piling up at the foot of a cliff.
  Avant une attaque, le Rival vérifie que ses soldats peuvent atteindre votre colonie ; sinon l'attaque est annulée et
  retentée plus tard, puis un seul éclaireur part d'abord, au lieu de toute l'armée entassée au pied d'une falaise.
- The Rival now checks the real walking path to your colony (one-way drops no longer count) and its soldiers follow it
  step by step. If your colony cannot be reached on foot, they march to the closest reachable point, hold it for
  3 minutes and go home (new `RepliSiInatteignable` setting). The castle always keeps a way out, even after repairs.
  Le Rival vérifie maintenant le vrai chemin à pied jusqu'à votre colonie (les descentes à sens unique ne comptent
  plus) et ses soldats le suivent étape par étape. Si votre colonie est inatteignable à pied, ils vont au point
  atteignable le plus proche, le tiennent 3 minutes et rentrent (nouveau réglage `RepliSiInatteignable`). Le château
  garde toujours une sortie, même après réparation.

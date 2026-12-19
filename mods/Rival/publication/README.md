# Castle Story Rework — Rival

*English below · [Français plus bas](#français)*

**⚠ REQUIRES the [CastleStoryRework_SmarterBricktrons](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/) plugin: install it first, without it this mod does not load.**

A new **"Rival" game mode** for **Castle Story v1.8.8**, **single player only**: a Conquest where, besides the
Corruptrons, another Bricktron color plays against you, with its own castle and its own army. Its Bricktrons are ordinary Bricktrons of the game; the game files
on disk are not modified. Part of Castle Story Rework: **requires the *CastleStoryRework_SmarterBricktrons* plugin** (0.42.0 or later).

## Features
- A **Rival** mode appears in the single player game mode list, right after Conquest, with its own picture, title and
  description. **Single player only**: it is not offered in multiplayer. Ordinary Conquest has no Rival.
- In a new Rival game, a free color (red, green, orange or blue) becomes the **Rival**. It gets a home crystal on
  a starting point far from yours, and the map has **half as many corrupted crystals**.
- At the start it receives **4 workers, 2 knights and 2 archers**, and a small **stone castle** appears around its
  crystal: a wall with crenels and a gate facing you, two towers, barracks and a stockpile.
- It earns a **military budget** over time and buys knights and archers with it (3 points each), up to a population
  cap. It also replaces lost workers (up to 6).
- Every few minutes it **attacks your home crystal** with part of its soldiers and keeps the rest as a garrison. A
  message warns you **30 s before** each attack.
- A destroyed block of its castle is **rebuilt** after 60 s if none of your Bricktrons is close.
- **Destroying its home crystal** eliminates it, like a defeated player.
- **Difficulty**, chosen with the mode's presets in the menu: Easy (less income, attacks every 12 min), Normal (every
  9 min), Hard (more income, every 6 min, the Rival sees the whole map). The first attack comes after 15 min.
- Settings (section `[Rival]`): `Actif` (shows the Rival mode in the menu), `RevenuRival`, `IntervalleAttaque` (0 = never attacks),
  `DelaiPremiereAttaque`, `PartDefense` (% of soldiers kept home), `PlafondRival` (max Rival Bricktrons), `Reparation`,
  `RepliSiInatteignable` (if your colony cannot be reached on foot, the soldiers hold the closest reachable point for
  3 min instead of cancelling the attack).

## Limits of this first version
- **Single player only**; the Rival mode accepts the same maps as Conquest, and a map with a single starting point has
  no Rival.
- The Rival's workers do not harvest or build yet: its budget is virtual and its castle appears at once.
- Only the difficulty is chosen in the menu; the finer settings are in F1.
- Saves of a Rival game are listed as Conquest (so that they still load without this plugin).
- The Rival only walks: it does not build stairs or ladders, nor break blocks, to reach a colony up a cliff.

## Installation
- **Mod manager** (r2modman, Gale, Thunderstore Mod Manager): install *CastleStoryRework_Rival*; the Smarter Bricktrons plugin and BepInEx are installed with it.
- **Manual**: install BepInEx 5.4.x x64 and the *CastleStoryRework_SmarterBricktrons* plugin (0.42.0 or later) first, then extract
  the zip in the game folder (the DLL goes to `BepInEx\plugins\`).
- Without the Smarter Bricktrons plugin, BepInEx does not load this plugin and says so in `BepInEx\LogOutput.log`.

## Settings
`BepInEx\config\fr.kiwisavage.castlestoryrework.rival.cfg` (text file, edit it with the game closed), or **F1** in game
with BepInEx.ConfigurationManager. Setting names and descriptions are in French. `Actif` = false hides the Rival
mode from the menu, as without the plugin (back to the main menu to see it); a Rival game already started keeps its
Rival.

## Compatibility
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_SmarterBricktrons* 0.42.0 or later. Works with the
  other Castle Story Rework plugins.
- **Multiplayer**: single player only. The Rival mode is not offered in multiplayer, and a Rival save loaded in a
  multiplayer game has no active Rival.
- **Saves**: the Rival's castle and units are ordinary blocks and Bricktrons, saved by the game; its budget and
  timers are saved with the game. Without this plugin, the Rival color stays on the map but does nothing. Back up
  `Castle Story\Info\Saves` before uninstalling.

## Reporting a bug
In game, press **Ctrl+F12** right after the problem, compress the folder that opens (`BepInEx\rapports\<date>`) and open
an issue: https://github.com/KiwiSavage/CastleStoryRework/issues

## License
MIT for the plugin code. Castle Story, its files and assets belong to their owners (Sauropod Studio);
this package contains none of them.

---

## Français

**⚠ NÉCESSITE le plugin [CastleStoryRework_SmarterBricktrons](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/) : installez-le d'abord, sans lui ce mod ne se charge pas.**

Un nouveau **mode de jeu « Rival »** pour **Castle Story v1.8.8**, **solo uniquement** : une Conquête où, en plus des
Corrompus, une autre couleur de Bricktrons joue contre vous, avec son château et son armée. Ses Bricktrons sont des Bricktrons ordinaires du jeu ; les fichiers du
jeu sur le disque ne sont pas modifiés. Fait partie de Castle Story Rework : **nécessite le plugin
*CastleStoryRework_SmarterBricktrons*** (0.42.0 ou plus récent).

### Fonctions
- Un mode **Rival** apparaît dans la liste des modes de jeu en solo, juste après Conquête, avec son image, son titre et
  sa description. **Solo uniquement** : il n'est pas proposé en multijoueur. La Conquête ordinaire n'a pas de Rival.
- Dans une nouvelle partie Rival, une couleur libre (rouge, vert, orange ou bleu) devient le **Rival**. Il reçoit
  un cristal maison sur un point de départ éloigné du vôtre, et la carte compte **moitié moins de cristaux corrompus**.
- Au départ, il a **4 ouvriers, 2 chevaliers et 2 archers**, et un petit **château de pierre** apparaît autour de son
  cristal : une enceinte crénelée avec une porte tournée vers vous, deux tours, une caserne et un dépôt.
- Il gagne un **budget militaire** avec le temps et achète des chevaliers et des archers (3 points chacun), jusqu'à un
  plafond de population. Il remplace aussi ses ouvriers perdus (jusqu'à 6).
- Toutes les quelques minutes, il **attaque votre cristal maison** avec une partie de ses soldats et garde le reste en
  garnison. Un message prévient **30 s avant** chaque attaque.
- Un bloc détruit de son château est **reposé** 60 s plus tard si aucun de vos Bricktrons n'est proche.
- **Détruire son cristal maison** l'élimine, comme un joueur vaincu.
- **Difficulté**, choisie par les presets du mode dans le menu : Facile (moins de revenu, une attaque toutes les
  12 min), Normal (toutes les 9 min), Difficile (plus de revenu, toutes les 6 min, le Rival voit toute la carte). La
  première attaque arrive après 15 min.
- Réglages (section `[Rival]`) : `Actif` (affiche le mode Rival au menu), `RevenuRival`, `IntervalleAttaque` (0 = n'attaque jamais),
  `DelaiPremiereAttaque`, `PartDefense` (% des soldats gardés au château), `PlafondRival` (Bricktrons rivaux au plus),
  `Reparation`, `RepliSiInatteignable` (si votre colonie est inatteignable à pied, les soldats tiennent 3 min le point
  atteignable le plus proche au lieu d'annuler l'attaque).

### Limites de cette première version
- **Solo uniquement** ; le mode Rival accepte les mêmes cartes que la Conquête, et une carte à un seul point de départ
  n'a pas de Rival.
- Les ouvriers du Rival ne récoltent ni ne construisent encore : son budget est virtuel et son château apparaît d'un coup.
- Seule la difficulté se choisit dans le menu ; les réglages fins sont dans F1.
- Les sauvegardes d'une partie Rival sont listées comme des Conquêtes (pour se recharger aussi sans ce plugin).
- Le Rival ne fait que marcher : il ne pose ni escalier ni échelle, et ne casse aucun bloc, pour atteindre une colonie
  en haut d'une falaise.

### Installation
- **Gestionnaire de mods** (r2modman, Gale, Thunderstore Mod Manager) : installer *CastleStoryRework_Rival* ; le plugin Smarter Bricktrons et BepInEx s'installent avec.
- **À la main** : installer d'abord BepInEx 5.4.x x64 et le plugin *CastleStoryRework_SmarterBricktrons* (0.42.0 ou plus récent),
  puis extraire le zip dans le dossier du jeu (la DLL va dans `BepInEx\plugins\`).
- Sans le plugin Smarter Bricktrons, BepInEx ne charge pas ce plugin et l'écrit dans `BepInEx\LogOutput.log`.

### Réglages
`BepInEx\config\fr.kiwisavage.castlestoryrework.rival.cfg` (fichier texte, à modifier jeu fermé), ou **F1** en jeu avec
BepInEx.ConfigurationManager. `Actif` = faux masque le mode Rival du menu, comme sans le plugin (visible au retour au
menu principal) ; une partie Rival déjà commencée garde son Rival.

### Compatibilité
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_SmarterBricktrons* 0.42.0 ou plus récent. Fonctionne
  avec les autres plugins Castle Story Rework.
- **Multijoueur** : solo uniquement. Le mode Rival n'est pas proposé en multijoueur, et une sauvegarde Rival chargée
  en multijoueur n'a pas de Rival actif.
- **Sauvegardes** : le château et les unités du Rival sont des blocs et des Bricktrons ordinaires, sauvés par le jeu ;
  son budget et ses minuteries sont sauvés avec la partie. Sans ce plugin, la couleur du Rival reste sur la carte mais
  ne fait plus rien. Sauvegardez `Castle Story\Info\Saves` avant de désinstaller.

### Signaler un bug
En jeu, appuyer sur **Ctrl+F12** juste après le problème, compresser le dossier qui s'ouvre (`BepInEx\rapports\<date>`)
et ouvrir un ticket : https://github.com/KiwiSavage/CastleStoryRework/issues

### Licence
MIT pour le code du plugin. Castle Story, ses fichiers et ses assets appartiennent à leurs ayants droit
(Sauropod Studio) ; ce paquet n'en contient aucun.

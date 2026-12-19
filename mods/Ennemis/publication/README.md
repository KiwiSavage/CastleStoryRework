# Castle Story Rework — Enemies

*English below · [Français plus bas](#français)*

**⚠ REQUIRES the [CastleStoryRework_SmarterBricktrons](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/) plugin: install it first, without it this mod does not load.**

Flying enemies for **Castle Story v1.8.8**: walls alone no longer stop a wave, your Bricktrons need roofs. The flyers
are Corruptrons of the game given a new way of moving; nothing in the game files is modified. Part of Castle Story
Rework: **requires the *CastleStoryRework_SmarterBricktrons* plugin** (0.42.0 or later).

## Features
- **Voltrons**, flying Corruptrons, join the **Invasion** waves from wave 4 and the corrupted attacks of **Conquest**
  (never in Sandbox). They take at most 25 % of a wave's budget (4 budget points each), so a wave has fewer
  Corruptrons on foot.
- They fly over the terrain and over your walls, and **dive** on a Bricktron left in the open (lone ones first), strike
  once and climb back.
- **Roofs protect**: a Bricktron with a solid block above its head (up to 7 blocks higher) is never targeted.
- With no Bricktron in the open, a flyer **lands on an exposed top block** of your castle and damages it, like a
  Corruptron hitting a wall. It leaves as soon as it is hit.
- They have **60 % of a Corruptron's health**. Archers and crossbowmen can shoot them; when they land, knights can hit them.
- With the **Weather** plugin, there are more flyers during a storm (×1.5).
- A message warns you of the first flyers of the session.
- Settings (section `[Ennemis]`): `Volants` (on/off), `PremiereVague`, `PartVolants` (% of the wave budget),
  `CoutVolant`, `VitesseVol`, `AltitudeVol`, `RayonCible`, `DegatsBlocs`, `BonusOrage` (0 = ignore the weather),
  `MaxVolants` (0 = unlimited), `PVVolants` (% of a Corruptron's health).

## Installation
- **Mod manager** (r2modman, Gale, Thunderstore Mod Manager): install *CastleStoryRework_Enemies*; the Smarter Bricktrons plugin and BepInEx are installed with it.
- **Manual**: install BepInEx 5.4.x x64 and the *CastleStoryRework_SmarterBricktrons* plugin (0.42.0 or later) first, then extract
  the zip in the game folder (the DLL goes to `BepInEx\plugins\`).
- Without the Smarter Bricktrons plugin, BepInEx does not load this plugin and says so in `BepInEx\LogOutput.log`.

## Settings
`BepInEx\config\fr.kiwisavage.castlestoryrework.ennemis.cfg` (text file, edit it with the game closed), or **F1** in game
with BepInEx.ConfigurationManager. Setting names and descriptions are in French. The wave settings apply to the next
wave; `Volants` = false gives the waves of the original game.

## Compatibility
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_SmarterBricktrons* 0.42.0 or later. *Weather* is optional.
- **Multiplayer**: every player must have the same plugins and versions. The host moves the flyers; the other players
  see the positions sent by the game.
- **Saves**: a flyer is saved as an ordinary Corruptron with a marker and flies again after loading. Without this
  plugin, it becomes a Corruptron on foot, without error. Back up `Castle Story\Info\Saves` before uninstalling.

## Reporting a bug
In game, press **Ctrl+F12** right after the problem, compress the folder that opens (`BepInEx\rapports\<date>`) and open
an issue: https://github.com/KiwiSavage/CastleStoryRework/issues

## License
MIT for the plugin code. Castle Story, its files and assets belong to their owners (Sauropod Studio);
this package contains none of them.

---

## Français

**⚠ NÉCESSITE le plugin [CastleStoryRework_SmarterBricktrons](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/) : installez-le d'abord, sans lui ce mod ne se charge pas.**

Des ennemis volants pour **Castle Story v1.8.8** : les murs ne suffisent plus à arrêter une vague, vos Bricktrons ont
besoin de toits. Les volants sont des Corruptrons du jeu qui se déplacent autrement ; aucun fichier du jeu n'est
modifié. Fait partie de Castle Story Rework : **nécessite le plugin *CastleStoryRework_SmarterBricktrons*** (0.42.0 ou plus récent).

### Fonctions
- Des **Voltrons**, Corruptrons volants, rejoignent les vagues d'**Invasion** à partir de la vague 4 et les attaques
  corrompues de **Conquête** (jamais en bac à sable). Ils prennent au plus 25 % du budget d'une vague (4 points chacun) :
  la vague compte donc moins de Corruptrons à pied.
- Ils survolent le relief et vos murs, et **piquent** sur un Bricktron à découvert (les isolés d'abord), frappent une
  fois puis remontent.
- **Les toits protègent** : un Bricktron avec un bloc plein au-dessus de la tête (jusqu'à 7 blocs plus haut) n'est
  jamais visé.
- Sans Bricktron à découvert, un volant **se pose sur un bloc exposé du sommet** de votre château et l'abîme, comme un
  Corruptron qui frappe un mur. Il repart dès qu'il est touché.
- Ils ont **60 % des PV d'un Corruptron**. Archers et arbalétriers peuvent les abattre ; posés, les chevaliers les frappent.
- Avec le plugin **Weather**, les volants sont plus nombreux pendant un orage (×1,5).
- Un message prévient des premiers volants de la session.
- Réglages (section `[Ennemis]`) : `Volants` (activé ou non), `PremiereVague`, `PartVolants` (% du budget de la vague),
  `CoutVolant`, `VitesseVol`, `AltitudeVol`, `RayonCible`, `DegatsBlocs`, `BonusOrage` (0 = ignorer la météo),
  `MaxVolants` (0 = illimité), `PVVolants` (% des PV d'un Corruptron).

### Installation
- **Gestionnaire de mods** (r2modman, Gale, Thunderstore Mod Manager) : installer *CastleStoryRework_Enemies* ; le plugin Smarter Bricktrons et BepInEx s'installent avec.
- **À la main** : installer d'abord BepInEx 5.4.x x64 et le plugin *CastleStoryRework_SmarterBricktrons* (0.42.0 ou plus récent),
  puis extraire le zip dans le dossier du jeu (la DLL va dans `BepInEx\plugins\`).
- Sans le plugin Smarter Bricktrons, BepInEx ne charge pas ce plugin et l'écrit dans `BepInEx\LogOutput.log`.

### Réglages
`BepInEx\config\fr.kiwisavage.castlestoryrework.ennemis.cfg` (fichier texte, à modifier jeu fermé), ou **F1** en jeu avec
BepInEx.ConfigurationManager. Les réglages de vague s'appliquent à la vague suivante ; `Volants` = faux redonne les
vagues du jeu d'origine.

### Compatibilité
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_SmarterBricktrons* 0.42.0 ou plus récent. *Weather* est facultatif.
- **Multijoueur** : tous les joueurs doivent avoir les mêmes plugins dans les mêmes versions. L'hôte fait voler les
  volants ; les autres joueurs voient les positions transmises par le jeu.
- **Sauvegardes** : un volant est sauvegardé comme un Corruptron ordinaire avec un marqueur, et revole au chargement.
  Sans ce plugin, il redevient un Corruptron à pied, sans erreur. Sauvegardez `Castle Story\Info\Saves` avant de désinstaller.

### Signaler un bug
En jeu, appuyer sur **Ctrl+F12** juste après le problème, compresser le dossier qui s'ouvre (`BepInEx\rapports\<date>`)
et ouvrir un ticket : https://github.com/KiwiSavage/CastleStoryRework/issues

### Licence
MIT pour le code du plugin. Castle Story, ses fichiers et ses assets appartiennent à leurs ayants droit
(Sauropod Studio) ; ce paquet n'en contient aucun.

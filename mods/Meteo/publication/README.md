# Castle Story Rework — Meteo

*English below · [Français plus bas](#français)*

Weather plugin for **Castle Story v1.8.8** (BepInEx 5). It works alone or with the other Castle Story Rework mods.

## Features
- **Rain**: streaks of rain around the area you are looking at, darker and greyer light, rain sound.
- **Thunderstorm**: heavy rain, stronger darkening, lightning bolts with a short flash, thunder delayed by distance.
  Allied lanterns light up as at night while the storm is strong.
- **Snow** (winter maps): slow drifting flakes, colder light.
- **Fog**: mostly at dawn (4 to 9 am), it clears up by itself before 10 am.
- **Rhythm**: 5 minutes of clear sky after loading, then about one episode every 15 to 25 minutes of game time,
  lasting around 5 minutes, with 60-second transitions. The weather follows the game speed and stops when paused.
  A loaded save starts with a clear sky.
- **Gameplay**: snow slows walking characters (Bricktrons, Corruptrons…) by 15 % and storms by 10 % (at full
  intensity); rain changes nothing. Normal speeds are put back while the game saves, so saves keep normal speeds.
  All values can be set to 0.
- **Announcements**: a short banner at the top of the screen when the weather starts and ends (can be turned off).
- Never in the map editor, the tutorial or the menus. V1 limit: rain and snow go through roofs.

## Keys
- **Ctrl+F7**: next weather (Clear → Rain → Storm → Snow → Fog → back to automatic), 5-second transition. Host only.

## Installation
- **Mod manager** (r2modman, Gale, Thunderstore Mod Manager): install *CastleStoryRework_Meteo*.
- **Manual**: install [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) next to `Castle Story.exe`,
  run the game once, then extract the zip in the game folder.

## Settings
`BepInEx\config\fr.ben.castlestoryrework.meteo.cfg`, or **F1** in game with
[BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager). Setting names are in French:
`MeteoActive` (on/off), one switch per game mode and per phenomenon, `Frequence`, `DureeMoyenneMinutes`,
`RalentissementNeige` / `RalentissementOrage` / `RalentissementPluie` (%), `LanternesSousOrage`,
`DensiteParticules`, `Assombrissement`, `EclairsFlash` (turn off for photosensitivity), `VolumeSons`, `Annonces`,
and `ForcerMeteo` for testing.

## Compatibility
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**.
- **Multiplayer**: **every player needs the mod** to see the weather. The host decides the weather and the slowdown;
  each player keeps his own display settings (particles, darkening, flashes, volume, banners). A player without the
  mod sees no weather, and the host gets a banner telling him so.
- **Saves**: the weather itself is not saved and speeds are saved at their normal values; uninstalling is safe.

## Reporting a bug
Press **Ctrl+F12** in game (left or right Ctrl): a folder `BepInEx\rapports\<date>` opens. Compress it and attach it to an issue:
https://github.com/KiwiSavage/CastleStoryRework/issues.

## License
MIT. Castle Story and its files belong to their owners (Sauropod Studio); this package contains none of them.

---

## Français

Plugin de météo pour **Castle Story v1.8.8** (BepInEx 5). Il s'utilise seul ou avec les autres mods Castle Story Rework.

### Fonctions
- **Pluie** : gouttes étirées autour de la zone regardée, lumière plus sombre et plus grise, bruit de pluie.
- **Orage** : pluie forte, assombrissement plus marqué, éclairs avec un bref flash, tonnerre décalé selon la distance.
  Les lanternes alliées s'allument comme la nuit tant que l'orage est fort.
- **Neige** (cartes d'hiver) : flocons lents qui ondulent, lumière plus froide.
- **Brouillard** : surtout au lever du jour (de 4 h à 9 h), il se dissipe de lui-même avant 10 h.
- **Rythme** : 5 minutes de ciel clair après le chargement, puis environ un épisode toutes les 15 à 25 minutes de jeu,
  d'environ 5 minutes, avec des transitions de 60 secondes. La météo suit la vitesse du jeu et s'arrête en pause.
  Une sauvegarde rechargée repart au ciel clair.
- **Effets de jeu** : la neige ralentit les personnages qui marchent (Bricktrons, Corruptrons…) de 15 % et l'orage de
  10 % (à pleine intensité) ; la pluie ne change rien. Les vitesses normales sont remises pendant la sauvegarde : les
  parties gardent des vitesses normales. Toutes les valeurs peuvent être mises à 0.
- **Annonces** : un petit bandeau en haut de l'écran au début et à la fin d'un épisode (désactivable).
- Jamais dans l'éditeur de cartes, le tutoriel ni les menus. Limite de la V1 : la pluie et la neige traversent les toits.

### Touches
- **Ctrl+F7** : météo suivante (Clair → Pluie → Orage → Neige → Brouillard → retour à l'automatique), transition de 5 s.
  Hôte seulement.

### Installation
- **Gestionnaire de mods** (r2modman, Gale, Thunderstore Mod Manager) : installer *CastleStoryRework_Meteo*.
- **À la main** : installer [BepInEx 5.4.x x64](https://github.com/BepInEx/BepInEx/releases) à côté de
  `Castle Story.exe`, lancer le jeu une fois, puis extraire le zip dans le dossier du jeu.

### Réglages
`BepInEx\config\fr.ben.castlestoryrework.meteo.cfg`, ou **F1** en jeu avec
[BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager) : `MeteoActive`, un réglage
par mode de jeu et par phénomène, `Frequence`, `DureeMoyenneMinutes`, `RalentissementNeige` / `RalentissementOrage` /
`RalentissementPluie` (%), `LanternesSousOrage`, `DensiteParticules`, `Assombrissement`, `EclairsFlash` (à couper en
cas de photosensibilité), `VolumeSons`, `Annonces`, et `ForcerMeteo` pour tester.

### Compatibilité
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**.
- **Multijoueur** : **tous les joueurs doivent avoir le mod** pour voir la météo. L'hôte décide de la météo et du
  ralentissement ; chacun garde ses propres réglages d'affichage (particules, assombrissement, flashs, volume,
  bandeaux). Un joueur sans le mod ne voit aucune météo et l'hôte en est
  prévenu par un bandeau.
- **Sauvegardes** : la météo n'est pas enregistrée et les vitesses le sont à leur valeur normale ; on peut
  désinstaller sans risque.

### Signaler un bug
**Ctrl+F12** en jeu (Ctrl gauche ou droit) : un dossier `BepInEx\rapports\<date>` s'ouvre. Le compresser et le joindre à un ticket :
https://github.com/KiwiSavage/CastleStoryRework/issues.

### Licence
MIT. Castle Story et ses fichiers appartiennent à leurs ayants droit (Sauropod Studio) ; ce paquet n'en contient aucun.

# Castle Story Rework — Arcane

*English below · [Français plus bas](#français)*

**⚠ REQUIRES the [CastleStoryRework_SmarterBricktrons](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/) plugin: install it first, without it this mod does not load.**

> **Renamed in 0.3.0:** formerly *CastleStoryRework_Magique*. Settings and saves are kept. Mod manager: uninstall the old *CastleStoryRework_Magique* package and install *CastleStoryRework_Arcane*.
> Manual install: delete the old `CastleStoryRework.Magique.dll`.

Blue magic crystals for **Castle Story v1.8.8**, created at runtime from the game's own assets, without modifying the
game files. Part of Castle Story Rework: **requires the *CastleStoryRework_SmarterBricktrons* plugin** (0.42.0 or later).
Until 0.40.1, this content was inside the AI plugin (now Smarter Bricktrons). Without this plugin, the game has no blue crystal at all.

![Magic portal / Portail magique](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/arcane-portail.jpg)

![Floating crystal altar / Autel à cristal flottant](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/arcane-autel.jpg)

![Builder mage next to the altar / Mage bâtisseur près de l'autel](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/arcane-mage-batisseur.jpg)

![Builder mage in the rain, wand and crystal orb / Mage bâtisseur sous la pluie, baguette et orbe de cristal](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/arcane-mage-pluie.jpg)

## Features
- **Blue crystal veins** deep underground (planned by the studio, disabled in the game), also dropped by the stronger
  (purple) enemies.
- Quarries and tunnels can **keep or leave** the blue crystal; a blue-crystal button in the storage filters.
- The **magic furnace** purifies blue crystals (4 for 1 purified crystal by default). It looks like a stone altar with a
  floating crystal that spins faster and glows while it works. Finished purified crystals waiting to be carried away
  are shown on the altar, for every player.
- **Teleport portals**, built with purified crystals and stone blocks: a stone arch with inlaid crystals, a moving blue
  veil and fireflies. A Bricktron going through stops in front of the veil while fireflies are drawn into it (0.6 s,
  setting *PortailDelaiPassage*, 0 = instant), then reappears at the other portal; fireflies and a spawn sound at both
  ends, seen by every player.
  Bricktrons take a portal on their own whenever it shortens their trip (setting *PortailCoutTrajet*).
- **Send Bricktrons through a portal**: click the arch (or use *Move to* in its wheel) with Bricktrons selected (host
  only in multiplayer), or hold
  right click on it and choose **Cross the Portal** (every player). With several destinations, a click sends them to
  the nearest one, and *Cross the Portal* opens a sub-wheel with one button per portal (« Portal #1 - 123 blocks »,
  direction in the tooltip, up to 8 destinations). Section *Portails*: *PortailOrdreTraverser*.
- Bricktrons also use portals on their own for their tasks (fetching, delivering, storing…).
- The old looks (blue furnace, wooden arch) can be brought back in the settings (section *Apparence magique*).
- Hover the Portal or Magic furnace button in the build menu to see what it does and what it costs.
- **Glowing pallets** that hold blue or purified crystals.
- **Builder mage**: a *Builder mage kit* (wand, cape, pointed hat; 2 purified crystals, 1 plank, 1 fabric by default)
  made at the magic workshop. The Bricktron who puts it on at the rack stays a worker and makes building materials fly
  from a storage up to 20 cells away; within 11 cells of the block he builds without walking (farther, he walks only
  until in range). He carries up to 3 loads by magic, orbiting around him. Storage too far: he walks. By default he only builds: no tidying up, litter, transforming or repairing (setting *Specialise*); even with
  *Specialise* off he never digs, mines, levels, chops, harvests, carves stairs or demolishes. An archer, crossbowman,
  alchemist or artificer wearing a mage piece keeps his job. « Builder mage » shows under his name above his head; with
  Logistics he takes neither upgraded toolkits nor wheelbarrows. Section *Mage bâtisseur*. The flight effects are shown on
  the host; the orbiting loads are seen by every player who has the plugin.

## Installation
- **Want every mod at once?** The [Complete Pack](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/) installs all the published Castle Story Rework mods, with BepInEx, in one go.
- **Mod manager** (r2modman, Gale, Thunderstore Mod Manager): install *CastleStoryRework_Arcane*; the Smarter Bricktrons plugin and BepInEx are installed with it.
- **Manual**: install BepInEx 5.4.x x64 and the *CastleStoryRework_SmarterBricktrons* plugin (0.42.0 or later) first, then extract
  the zip in the game folder (the DLL goes to `BepInEx\plugins\`).
- Without the Smarter Bricktrons plugin, BepInEx does not load this plugin and says so in `BepInEx\LogOutput.log`.

## Settings
`BepInEx\config\fr.kiwisavage.castlestoryrework.magique.cfg` (text file, edit it with the game closed), or **F1** in game with
BepInEx.ConfigurationManager. On first launch, the settings you had changed in the Smarter Bricktrons plugin's file
(before 0.41.0) are copied once; the log lists them (`Migration : …`).
Setting names and descriptions are in French. The Smarter Bricktrons plugin setting *Fichiers du jeu (en memoire) / Actives* also
applies to this plugin.

## Compatibility
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_SmarterBricktrons* 0.42.0 or later.
- **Multiplayer**: every player must have the same plugins and versions. Portals now take 3 cells in height (the cell
  above the arch can no longer be built on). The *PortailArche* setting also decides this volume: use the same value for
  every player (changes take effect at the next game start).
  Clicking a portal to go through works for the host only; the wheel's *Cross the Portal* button works for everyone.
- **Saves**: a save that contains blue or purified crystals, a magic furnace, portals or builder mage kits needs this plugin. Back up `Castle Story\Info\Saves` before uninstalling.

## Reporting a bug
In game, press **Ctrl+F12** right after the problem, compress the folder that opens (`BepInEx\rapports\<date>`) and open
an issue: https://github.com/KiwiSavage/CastleStoryRework/issues

## License
MIT for the plugin code. Castle Story, its files and assets belong to their owners (Sauropod Studio);
this package contains none of them.

---

## Français

**⚠ NÉCESSITE le plugin [CastleStoryRework_SmarterBricktrons](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/) : installez-le d'abord, sans lui ce mod ne se charge pas.**

> **Renommé en 0.3.0 :** anciennement *CastleStoryRework_Magique*. Réglages et sauvegardes sont gardés. Gestionnaire de mods : désinstallez l'ancien
> paquet *CastleStoryRework_Magique* et installez *CastleStoryRework_Arcane*. Installation à la main : supprimez l'ancienne `CastleStoryRework.Magique.dll`.

Cristaux magiques bleus pour **Castle Story v1.8.8**, créés au lancement à partir des assets du jeu, sans modifier les
fichiers du jeu. Fait partie de Castle Story Rework : **nécessite le plugin *CastleStoryRework_SmarterBricktrons*** (0.42.0 ou plus
récent). Jusqu'à la version 0.40.1, ce contenu était dans le plugin IA (aujourd'hui Smarter Bricktrons). Sans ce plugin, le jeu n'a aucun cristal bleu.

### Fonctions
- **Filons de cristal bleu** en profondeur (prévus par le studio, désactivés dans le jeu), lâchés aussi par les ennemis
  les plus forts (violets).
- Les carrières et tunnels peuvent **garder ou laisser** le cristal bleu ; bouton du cristal bleu dans les filtres du stockage.
- La **fournaise magique** purifie les cristaux bleus (4 pour 1 cristal purifié par défaut). Elle a l'apparence d'un
  autel de pierre au cristal flottant, qui tourne plus vite et brille pendant la fabrication. Les cristaux purifiés
  terminés, en attente d'être emportés, sont posés sur l'autel, chez tous les joueurs.
- **Portails de téléportation**, construits avec des cristaux purifiés et des blocs de pierre : arche de pierre aux
  cristaux incrustés, voile bleu animé et lucioles. Un Bricktron qui passe s'arrête devant le voile pendant que les
  lucioles y sont aspirées (0,6 s, réglage *PortailDelaiPassage*, 0 = immédiat), puis réapparaît à l'autre portail ;
  lucioles et son d'apparition aux deux bouts, vus par tous les joueurs.
  Les Bricktrons prennent d'eux-mêmes un portail dès qu'il raccourcit leur trajet (réglage *PortailCoutTrajet*).
- **Faire traverser un portail** : clic sur l'arche (ou *Se déplacer vers* de sa roue) avec des Bricktrons sélectionnés
  (hôte seulement en multijoueur), ou
  clic droit maintenu dessus puis **Traverser le portail** (tous les joueurs). Avec plusieurs destinations, le clic les
  envoie vers la plus proche, et *Traverser le portail* ouvre une sous-roue avec un bouton par portail (« Portail n°1 -
  123 blocs », direction dans l'infobulle, 8 destinations au plus). Section *Portails* : *PortailOrdreTraverser*.
- Les Bricktrons empruntent aussi les portails d'eux-mêmes pour leurs tâches (chercher, livrer, ranger…).
- Les anciennes apparences (fournaise bleue, arche en bois) se remettent dans les réglages (section *Apparence magique*).
- Survolez le bouton Portail ou Fournaise magique du menu de construction pour voir son rôle et son coût.
- **Palettes lumineuses** quand elles contiennent du cristal bleu ou purifié.
- **Mage bâtisseur** : un *Kit de mage bâtisseur* (baguette, cape, chapeau pointu ; 2 cristaux purifiés, 1 planche,
  1 tissu par défaut) fabriqué à l'atelier de magie. Le Bricktron qui l'enfile au râtelier reste un ouvrier et fait
  voler les matériaux d'un stockage jusqu'à 20 cases ; à 11 cases du bloc au plus, il construit sans marcher (plus loin,
  il ne marche que jusqu'à portée). Il porte jusqu'à 3 charges par magie, en orbite autour de lui. Stockage trop loin :
  il marche. Par défaut il ne fait que construire : ni rangement, ni détritus, ni transformation, ni
  réparation (réglage *Specialise*) ; même avec *Specialise* désactivé, il ne creuse, ne mine, n'aplanit, n'abat, ne
  récolte, ne taille d'escaliers ni ne démolit jamais. Un archer, arbalétrier, alchimiste ou artificier qui porte une
  pièce du mage garde son métier. « Mage bâtisseur » s'affiche sous son nom au-dessus de sa tête ; avec Logistics, il
  ne prend ni trousse d'outils améliorés ni brouette. Section *Mage bâtisseur*. Les
  effets de vol sont affichés chez l'hôte ; les charges en orbite sont vues par tous les joueurs qui ont le plugin.

### Installation
- **Tous les mods d'un coup ?** Le [Complete Pack](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_CompletePack/) installe en une fois tous les mods Castle Story Rework publiés, avec BepInEx.
- **Gestionnaire de mods** (r2modman, Gale, Thunderstore Mod Manager) : installer *CastleStoryRework_Arcane* ; le plugin Smarter Bricktrons et BepInEx s'installent avec.
- **À la main** : installer d'abord BepInEx 5.4.x x64 et le plugin *CastleStoryRework_SmarterBricktrons* (0.42.0 ou plus récent),
  puis extraire le zip dans le dossier du jeu (la DLL va dans `BepInEx\plugins\`).
- Sans le plugin Smarter Bricktrons, BepInEx ne charge pas ce plugin et l'écrit dans `BepInEx\LogOutput.log`.

### Réglages
`BepInEx\config\fr.kiwisavage.castlestoryrework.magique.cfg` (fichier texte, à modifier jeu fermé), ou **F1** en jeu avec
BepInEx.ConfigurationManager. Au premier lancement, les réglages que vous aviez modifiés dans le fichier de Smarter Bricktrons
(avant 0.41.0) sont repris une fois ; le journal les liste (`Migration : …`).
Le réglage de Smarter Bricktrons *Fichiers du jeu (en memoire) / Actives* s'applique aussi à ce plugin.

### Compatibilité
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_SmarterBricktrons* 0.42.0 ou plus récent.
- **Multijoueur** : tous les joueurs doivent avoir les mêmes plugins dans les mêmes versions. Les portails occupent
  désormais 3 cases de haut (la case au-dessus de l'arche ne peut plus être construite). Le réglage *PortailArche*
  décide aussi de ce volume : même valeur pour tous les joueurs (le changement prend effet au prochain lancement du jeu).
  Le clic sur un portail pour le traverser ne marche que pour l'hôte ; le bouton *Traverser le portail* de la roue marche pour tous.
- **Sauvegardes** : une partie qui contient du cristal bleu ou purifié, une fournaise magique, des portails ou des kits de mage bâtisseur a besoin de ce plugin. Sauvegardez `Castle Story\Info\Saves` avant de désinstaller.

### Signaler un bug
En jeu, appuyer sur **Ctrl+F12** juste après le problème, compresser le dossier qui s'ouvre (`BepInEx\rapports\<date>`)
et ouvrir un ticket : https://github.com/KiwiSavage/CastleStoryRework/issues

### Licence
MIT pour le code du plugin. Castle Story, ses fichiers et ses assets appartiennent à leurs ayants droit
(Sauropod Studio) ; ce paquet n'en contient aucun.

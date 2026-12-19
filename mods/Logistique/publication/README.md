# Castle Story Rework — Logistique

*English below · [Français plus bas](#français)*

**⚠ REQUIRES the [CastleStoryRework_AI](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_AI/) plugin: install it first, without it this mod does not load.**

Ladders, wheelbarrows, rails and mine carts, improved tools for **Castle Story v1.8.8**, created at runtime from the game's own assets, without
modifying the game files. Part of Castle Story Rework: **requires the *CastleStoryRework_AI* plugin** (0.41.3 or later).
Until AI 0.40.1, this content was inside the AI plugin.

![Stacked ladders up a quarry wall / Échelles empilées contre la paroi d'une carrière](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/logistics-echelle.jpg)

![Two wheelbarrows parked by the tool racks / Deux brouettes garées près des râteliers](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/logistics-brouettes.jpg)

## Features
- **Ladders** and half-ladders (Structures menu, against a wall): Bricktrons climb them, even while carrying materials,
  faster than a wall; ladders stack and are used by path finding. One Bricktron at a time per ladder column, the others
  wait their turn (setting `[Echelle] GrimpeursParColonne`, 0 = no limit).
- **Wheelbarrows** with their shed (*AbriBrouettes* blueprint): a Bricktron pushing one carries more, slower, parks it next
  to the storage and unloads it load by load. Wheelbarrows are never pushed up stairs. **Ctrl + left click** on a wheelbarrow to have it moved (host only).
  The wheelbarrow's wheel menu adds three orders (host only): **Wait until full** / **Empty when idle** (it only leaves to
  unload when full; not saved), **Leave here** (parks it on the spot, which becomes its return point) and **Empty**.
  Settings `[Brouette] OrdresRoue` (shows these orders) and `AttendrePleineParDefaut` (mode of new wheelbarrows).
- **Improved tools**: two toolkits made at the forge, *Iron toolkit* (2 iron, 2 plank blocks) and *Reinforced toolkit*
  (4 iron, 1 cog, 2 plank blocks). Store them in a weapon rack, then right-click the rack with a worker: he takes the
  best toolkit. A worker carrying one uses tinted tools and chops, digs and mines 1.5 times faster (iron) or 2 times
  faster (reinforced), and also builds faster by default. Settings in section `[Outils améliorés]`: `Activer`,
  `MultiplicateurFer`, `MultiplicateurRenforce`, `AccelererConstruction`.
- **Drawbridge and portcullis** (Structures menu, next to the heavy door): right-click with a Bricktron selected to
  raise or lower them. A raised drawbridge or a lowered portcullis lets no one through, your own Bricktrons included.
  Not saved: on load, drawbridges are lowered and
  portcullises raised. Settings in section `[Pont-levis et herse]`: `Activer`, `DureeManoeuvre`, `AttenteLibre`,
  `SoliditeHerse`.
- **Rails and mine carts** (build menu, next to the wheelbarrow): *Rail* (1 plank, 1 iron), *Sloped rail* (links two
  levels) and *Mine cart* (6 planks, 2 iron, 24 items). Place rails one by one: neighbouring rails join into a track
  with two ends (90° curves, no switches). The cart waits at the end farthest from storage, where passing carriers
  load it; when it holds 16 items or after 30 s, a worker pushes it to the other end and workers empty it into the
  nearest storage, then it comes back. Its wheel menu: **Leave now**, **Wait until full** / **Leave when idle**,
  **Empty** (host only). Settings in section `[Rails et wagons]`: `Activer`, `CapaciteWagon`, `SeuilWagon`,
  `DelaiDepart`, `VitessePoussee`, `DistanceStockage`.

## Installation
- **Mod manager** (r2modman, Gale, Thunderstore Mod Manager): install *CastleStoryRework_Logistique*; the AI plugin and BepInEx are installed with it.
- **Manual**: install BepInEx 5.4.x x64 and the *CastleStoryRework_AI* plugin (0.41.3 or later) first, then extract
  the zip in the game folder (the DLL goes to `BepInEx\plugins\`).
- Without the AI plugin, BepInEx does not load this plugin and says so in `BepInEx\LogOutput.log`.

## Settings
`BepInEx\config\fr.kiwisavage.castlestoryrework.logistique.cfg` (text file, edit it with the game closed), or **F1** in game with
BepInEx.ConfigurationManager. On first launch, the settings you had changed in the AI plugin's file
(before 0.41.0) are copied once; the log lists them (`Migration : …`).
Setting names and descriptions are in French. The AI plugin setting *Fichiers du jeu (en memoire) / Actives* also
applies to this plugin.

## Compatibility
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_AI* 0.41.3 or later.
- **Multiplayer**: every player must have the same plugins and versions. Moving a wheelbarrow (Ctrl + left click) and the wheel orders of wheelbarrows and mine carts are host only.
- **Multiplayer (improved tools)**: all players must use the same `[Outils améliorés]` settings.
- **Saves**: a save that contains ladders, wheelbarrows, toolkits, drawbridges, portcullises, rails or mine carts needs this plugin. Back up `Castle Story\Info\Saves` before uninstalling.

## Reporting a bug
In game, press **Ctrl+F12** right after the problem, compress the folder that opens (`BepInEx\rapports\<date>`) and open
an issue: https://github.com/KiwiSavage/CastleStoryRework/issues

## License
MIT for the plugin code. Castle Story, its files and assets belong to their owners (Sauropod Studio);
this package contains none of them.

---

## Français

**⚠ NÉCESSITE le plugin [CastleStoryRework_AI](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_AI/) : installez-le d'abord, sans lui ce mod ne se charge pas.**

Échelles, brouettes, rails et wagons, outils améliorés pour **Castle Story v1.8.8**, créées au lancement à partir des assets du jeu, sans modifier les
fichiers du jeu. Fait partie de Castle Story Rework : **nécessite le plugin *CastleStoryRework_AI*** (0.41.3 ou plus
récent). Jusqu'à l'IA 0.40.1, ce contenu était dans le plugin IA.

### Fonctions
- **Échelles** et demi-échelles (menu Structures, contre un mur) : les Bricktrons y grimpent, même chargés, plus vite
  que sur un mur ; on peut les empiler et le calcul des chemins les utilise. Un seul Bricktron à la fois par colonne
  d'échelles, les autres attendent leur tour (réglage `[Echelle] GrimpeursParColonne`, 0 = sans limite).
- **Brouettes** et leur abri (plan *AbriBrouettes*) : un Bricktron qui pousse une brouette porte plus, plus lentement,
  la gare près du stockage et la vide charge par charge. Les brouettes ne montent jamais les escaliers. **Ctrl + clic gauche** sur une brouette pour la faire déplacer (hôte seulement).
  La roue de la brouette ajoute trois ordres (hôte seulement) : **Attendre qu'elle soit pleine** / **Vider dès que
  possible** (elle ne part vider que pleine ; non sauvegardé), **Laisser ici** (la pose sur place, qui devient son point
  de retour) et **Vider**. Réglages `[Brouette] OrdresRoue` (affiche ces ordres) et `AttendrePleineParDefaut` (mode des brouettes).
- **Outils améliorés** : deux trousses à fabriquer à la forge, *Trousse d'outils de fer* (2 fer, 2 blocs de planches) et
  *Trousse d'outils renforcés* (4 fer, 1 engrenage, 2 blocs de planches). Rangez-les au râtelier, puis clic droit sur le
  râtelier avec un ouvrier : il prend la meilleure trousse. Un ouvrier qui en porte une utilise des outils teintés et
  abat, creuse et mine 1,5 fois plus vite (fer) ou 2 fois plus vite (renforcée), et construit aussi plus vite par
  défaut. Réglages de la section `[Outils améliorés]` : `Activer`, `MultiplicateurFer`, `MultiplicateurRenforce`,
  `AccelererConstruction`.
- **Pont-levis et herse** (menu Structures, à côté de la porte lourde) : clic droit avec un Bricktron sélectionné pour
  les lever ou les abaisser. Pont relevé ou herse baissée, personne ne passe, vos Bricktrons compris.
  Non sauvegardé : au chargement, les ponts sont abaissés et les herses
  levées. Réglages de la section `[Pont-levis et herse]` : `Activer`, `DureeManoeuvre`, `AttenteLibre`, `SoliditeHerse`.
- **Rails et wagons** (menu de construction, à côté de la brouette) : *Rail* (1 planche, 1 fer), *Rail en pente* (relie
  deux niveaux) et *Wagon* (6 planches, 2 fer, 24 objets). Les rails se posent un par un : les rails voisins forment une
  voie à deux bouts (courbes à 90°, pas d'aiguillage). Le wagon attend au bout le plus éloigné du stockage, où les
  porteurs qui passent le chargent ; à 16 objets ou après 30 s, un ouvrier le pousse jusqu'à l'autre bout, les ouvriers
  le vident dans le stockage le plus proche, puis il revient. Sa roue : **Partir maintenant**, **Attendre qu'il soit
  plein** / **Partir dès que possible**, **Vider** (hôte seulement). Réglages de la section `[Rails et wagons]` :
  `Activer`, `CapaciteWagon`, `SeuilWagon`, `DelaiDepart`, `VitessePoussee`, `DistanceStockage`.

### Installation
- **Gestionnaire de mods** (r2modman, Gale, Thunderstore Mod Manager) : installer *CastleStoryRework_Logistique* ; le plugin IA et BepInEx s'installent avec.
- **À la main** : installer d'abord BepInEx 5.4.x x64 et le plugin *CastleStoryRework_AI* (0.41.3 ou plus récent),
  puis extraire le zip dans le dossier du jeu (la DLL va dans `BepInEx\plugins\`).
- Sans le plugin IA, BepInEx ne charge pas ce plugin et l'écrit dans `BepInEx\LogOutput.log`.

### Réglages
`BepInEx\config\fr.kiwisavage.castlestoryrework.logistique.cfg` (fichier texte, à modifier jeu fermé), ou **F1** en jeu avec
BepInEx.ConfigurationManager. Au premier lancement, les réglages que vous aviez modifiés dans le fichier de l'IA
(avant 0.41.0) sont repris une fois ; le journal les liste (`Migration : …`).
Le réglage de l'IA *Fichiers du jeu (en memoire) / Actives* s'applique aussi à ce plugin.

### Compatibilité
- **Castle Story v1.8.8** (Steam), Windows, **BepInEx 5.4.x**, *CastleStoryRework_AI* 0.41.3 ou plus récent.
- **Multijoueur** : tous les joueurs doivent avoir les mêmes plugins dans les mêmes versions. Le déplacement d'une brouette (Ctrl + clic gauche) et les ordres de roue des brouettes et des wagons ne se font que chez l'hôte.
- **Multijoueur (outils améliorés)** : tous les joueurs doivent avoir les mêmes réglages `[Outils améliorés]`.
- **Sauvegardes** : une partie qui contient des échelles, des brouettes, des trousses, des ponts-levis, des herses, des rails ou des wagons a besoin de ce plugin. Sauvegardez `Castle Story\Info\Saves` avant de désinstaller.

### Signaler un bug
En jeu, appuyer sur **Ctrl+F12** juste après le problème, compresser le dossier qui s'ouvre (`BepInEx\rapports\<date>`)
et ouvrir un ticket : https://github.com/KiwiSavage/CastleStoryRework/issues

### Licence
MIT pour le code du plugin. Castle Story, ses fichiers et ses assets appartiennent à leurs ayants droit
(Sauropod Studio) ; ce paquet n'en contient aucun.

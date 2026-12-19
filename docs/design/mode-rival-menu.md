# Mode « Rival » dans la liste des modes de jeu

Fiche de conception, plugin **Rival** (`mods/Rival/`, version 0.1.0 au moment de la rédaction). Elle complète
`docs/design/rival.md` (comportement du château rival) et remplace la future « option dans le menu de Conquête » prévue
par `docs/ROADMAP.md:66-97`.

## Problème / objectif joueur

Aujourd'hui, pour jouer contre le Rival, le joueur doit savoir qu'il existe un réglage F1 (`Actif`), l'allumer, puis
lancer une **Conquête** : rien dans le menu ne lui dit qu'il va affronter un château rival. Pire, quand le plugin est
installé, *toutes* ses Conquêtes solo deviennent des parties Rival : impossible de jouer la Conquête d'origine sans
passer par F1 avant de lancer la partie.

Objectif : le joueur ouvre « Jouer », voit à côté de Conquête, Invasion et Bac à sable un mode **Rival**, avec sa
vignette, son titre et sa description. Il le choisit comme n'importe quel autre mode, prend une difficulté dans la
liste des préréglages (Facile, Normal, Difficile) et lance la partie. Il sait ce qu'il va jouer avant de cliquer.
La Conquête redevient celle du jeu d'origine.

Exigence de l'utilisateur : le mode n'apparaît **que si le plugin Rival est installé et chargé**. Si on retire la DLL,
il disparaît sans rien laisser sur le disque. Sa présentation est **identique à celle des modes du jeu de base** :
image, titre, description, mêmes options, même mise en page.

## Comportement d'origine

### Comment le jeu trouve les modes
- `AssetDispensary.gamemodes` est un `public static AssetHandler<Asset_Gamemode>` (champ non `readonly`) qui lit
  `Info/Lua/Gamemodes/`, `Info/UGC/Gamemodes/` et `Info/Downloads/Gamemodes/`
  (`notes/decompiled/firstpass/Brix.Assets/AssetDispensary.cs:25-31`).
- `AssetHandler<T>.RefreshCache()` (virtuel) fait `Directory.GetDirectories` sur chaque chemin, puis `AddFilesToList`
  appelle le constructeur `T(string path)` pour chaque dossier (`AssetHandler.cs:63-83`, `:122-139`). Un mode **est
  un dossier sur le disque**.
- `Asset_Gamemode(path)` lit `meta.json` par `File.Exists` + `File.ReadAllText` (`Asset_Gamemode.cs:153-157`, `:198-209`).
  `ReadBaseMeta` y prend `__CODENAME`, `__DISPLAYNAME`, `__DESCRIPTION` et `__PLAYABLECONTEXT`
  (`Asset_Base.cs:362-413`, contexte `:409-412`). `__GAMEMODE_ORDER` donne `order`.
- Le mode est identifié partout par son **nom de code** : `SendCodenameQuery` (`AssetHandler.cs:34-42`).
  Exemple : `Gamemodes/invasion/meta.json` = `invasion`, `##mode_invasion`, `##mode_invasion_info`, contexte 3.
- Une carte n'accepte que les modes de `__SUPPORTED_GAMEMODES` s'il est rempli (vide sur presque toutes les cartes
  officielles), sinon ceux dont le `map_validator.lua` accepte la carte (`Asset_Map.cs:72-103`, `:160`, `:296-344`).
  `GetGamemodes` trie par `order` décroissant (`Asset_Map.cs:207-220`).
- Le validateur de la Conquête exige 2 « Player Starting Point » (`Gamemodes/conquest/map_validator.lua:5-8`), le même
  seuil que `CsrRivalChoisir` aujourd'hui.

### Présentation d'un mode dans le menu
- **Titre** : `displayName`, issu de `__DISPLAYNAME` traduit par `language.csv` (`##mode_conquest,Conquête,`,
  `Info/Languages/French/language.csv:1801`). Si la carte ne le prend pas en charge, le jeu ajoute
  « (Non supporté) » (`Asset_Gamemode.cs:159-162`, `##mode_unsupported`, `language.csv:1845`).
- **Description** : `##mode_conquest_info` (FR `:1802`, EN `Info/Languages/English/language.csv:1808`).
- **Image** : il n'y a pas de champ d'image dans `meta.json`. L'image vient de trois fichiers fixes du dossier du mode,
  `victory.png`, `defeat.png` et `intro.png` (`Asset_Gamemode.cs:140-151`). Elle est chargée par
  `Disk_ReadIntroImage` / `Disk_ReadVictoryImage` / `Disk_ReadDefeatImage` dans les champs publics `texIntro`,
  `texVictory` et `texDefeat` (`:134-138`, `:310-341`), via `SubAsset_Texture2D.GetAssetSync(chemin)`. Ce dernier
  lit le fichier par `File.Exists` / `File.ReadAllBytes` et le met en cache par chemin
  (`SubAsset_Texture2D.cs:76-113`). Bogue d'origine : `GetIntroImagePath` renvoie `defeat.png`
  (`Asset_Gamemode.cs:193-196`).
- Le menu de choix du mode est C# et n'est pas décompilé :
  `Brix.UI.Builder.Menu.LegacyPlayGamemodeMenu` a `GetGamemodeCodename`, `GetGamemodeDisplayname`,
  `GetGamemodeDescription` et **`GetGamemodeTexture` (48 octets d'IL)**, `GetOperationGamemode`, `RefreshTabs`,
  `RefreshContent` et un `.cctor` de 192 octets (`notes/map/Assembly-CSharp-firstpass.tsv:38840-38862`). Le choix de la
  carte passe par `BaseMapStarterMenu.GetGamemodes` / `SelectedGamemode` (`tsv:33773-33785`) et
  `BaseMapLibraryMenu.GetMapGamemodes` / `GetMapDefaultGamemode` (`tsv:33656-33676`). Le menu Lua
  `LUI/Menus/Title/StartGameMenu.lua` est un prototype codé en dur, inutilisé.
- Les images d'origine sont toutes des **camaïeux orange** de 1024 × 1024. Plusieurs sont partagées :
  `conquest/intro.png` est la même scène (château et trois Bricktrons) que `sandbox/intro.png`, et
  `conquest/defeat.png` la même scène (Corruptrons géants autour d'un cristal) que `invasion/intro.png`.

### Préréglages (« presets »)
- `Asset_GamemodePreset.PresetHandler.RefreshCache` lit `Info/GMPresets/`, l'UGC, le Workshop, puis le dossier
  `Presets/` **de chaque mode** (`Asset_GamemodePreset.cs:14-35`). Un preset est rattaché à son mode par
  `__PRESET_GAMEMODE` (`:43-53`). Ses autres clés sont copiées dans la table Lua `sv_Settings` au chargement
  (`Asset_Gamemode.cs:211-249`, `ApplyPresetSettingsToScript`).
- Conquête solo (contexte 1) : `Easy` (ordre 0), `Normal` (1, par défaut), `Hard` (2), `LightsOut` (4). Multijoueur
  (contexte 2) : `COOP*`, `Versus` (par défaut), `PVE`. Exemple : `conquest/Presets/Normal.json:1-34`.
- `sv_Settings` est sauvé et rechargé par la Conquête (`conquest/serverside.lua:120`, `:367-368`) : une clé ajoutée par
  un preset suit donc la sauvegarde.

### Sauvegardes et multijoueur
- La sauvegarde écrit `__LASTPLAYED_GAMEMODE` = nom de code du mode et `__LASTPLAYED_GAMEMODEPRESET`
  (`Asset_Map.cs:643-671`, `:665`). Au rechargement, `GetLastPlayedGamemode` fait un `SendCodenameQuery`, qui renvoie
  `null` si le mode est inconnu (`Asset_Map.cs:236-248`, `:442-469`). Le jeu sait déjà réécrire ce champ dans ses
  migrations (`SaveUpdater13to14.cs:64`, remplacé par `sandbox`).
- En multijoueur, l'hôte envoie le nom de code du mode et du preset (`GameParam.cs:540-598`). L'invité le cherche chez
  lui (`GameParam.cs:503-538`, `:532`) : un invité qui n'a pas le mode obtient `null`.

### Rival aujourd'hui (projet)
- Réglage F1 `Actif` (vrai par défaut) et réglages de difficulté dans `mods/Rival/Plugin.cs`. `Cerveau.Reglages`
  renvoie `nil` si `Actif` est faux (`mods/Rival/Cerveau.cs:145-166`).
- Le Rival se greffe sur la Conquête par superpositions de `conquest/serverside.lua` et `Raid.lua`
  (`mods/Rival/Superpositions/remplacements.txt`). `CsrRivalChoisir` refuse le multijoueur, moins de 2 points de
  départ et l'absence de couleur libre. Son état est sauvé par `SetSaveData("csr_rival", "Etat")`.
- `docs/design/rival.md` prévoyait une option « Adversaire : Rival » dans le menu de Conquête (critère 10 : option
  désactivée = Conquête d'origine).

## Comportement visé

### Résumé
Un mode **Rival** est ajouté **en mémoire** à la liste des modes quand le plugin est chargé et que `Actif` est vrai.
Il réutilise tous les fichiers de la Conquête (scripts, validateur, factions, écrans de victoire et de défaite). Il a
son propre nom de code, son titre, sa description, sa vignette et trois préréglages Facile, Normal et Difficile. Le
Rival ne se déclenche plus que dans ce mode. La Conquête redevient celle du jeu d'origine.

### Technique : comparaison

| Critère | A1. Dossier `Gamemodes/rival/` écrit sur le disque | A2. Dossier virtuel servi par Superpositions | **B. Mode ajouté en mémoire (retenu)** |
|---|---|---|---|
| Présent seulement si le plugin est chargé | Non : le dossier reste après désinstallation | Oui | **Oui** |
| Rien sur le disque | **Non** (contraire à l'exigence) | Oui | **Oui** |
| Faisable | Oui | **Non** : le C# appelle `Directory.GetDirectories`, `File.Exists` et `File.ReadAllText` (`AssetHandler.cs:63-83`, `Asset_Gamemode.cs:198-209`, `:224-249`), que Superpositions n'intercepte pas (seulement `BrixScriptLoader.LoadFile`, `mods/AI/Superpositions.cs:381-394`) | Oui : la liste des modes est une `List<T>` en mémoire, la classe n'est pas scellée et ses champs sont `protected` |
| Copie de fichiers du jeu | Oui (scripts conquête recopiés) | Non | Non : le mode **pointe sur le dossier de la Conquête** |
| Désinstallation | Manuelle | Propre | **Propre** |

A1 est écarté par l'exigence de l'utilisateur, A2 parce qu'il est impossible sans patcher tout l'accès disque des
assets. **B est retenu.**

### Technique retenue (indications pour le développeur)
1. **Le mode.** Une classe `ModeRival : Asset_Gamemode` est construite sur le chemin du dossier
   `Info/Lua/Gamemodes/conquest/`. Le constructeur de base lit le `meta.json` de la Conquête, puis la sous-classe
   écrase `_codename = "rival"`, `_rawDisplayName = "##mode_rival"`, `_rawDescription = "##mode_rival_info"`,
   `playableContext = Singleplayer (1)` et `order` (voir « Place dans la liste »). Comme `path` reste celui de la
   Conquête, `clientside.lua`, `serverside.lua`, `factions.lua`, `map_validator.lua`, les `dofile` relatifs
   (`Spawner.lua`) et absolus (`ui.lua:142`) et les superpositions existantes du Rival fonctionnent sans changement.
2. **L'ajout à la liste.** Au `Awake` du plugin, `AssetDispensary.gamemodes` est remplacé par une sous-classe de
   `AssetHandler<Asset_Gamemode>` qui recopie `officialPath`, `ugcPath`, `downloadPath` et `workshopType`, et dont
   `RefreshCache` appelle la base puis insère `ModeRival` **si `Actif` est vrai**. Variante possible : postfix Harmony
   sur `AssetHandler<Asset_Gamemode>.RefreshCache`, filtré sur l'instance `AssetDispensary.gamemodes` (la méthode est
   générique et partagée par les cartes, presets, etc.). Le développeur choisit ; la fiche n'impose que le résultat.
3. **Les préréglages.** `PresetHandler.RefreshCache` lit le dossier `Presets/` de *chaque* mode : comme Rival partage
   le dossier de la Conquête, les presets de la Conquête seraient lus deux fois. Il faut donc (postfix ou
   remplacement) **supprimer les doublons** puis **ajouter trois presets Rival en mémoire**. Ce sont des sous-classes
   de `Asset_GamemodePreset` dont `Disk_ReadMeta` est surchargé et `settings` rempli. Chacun est cloné **à
   l'exécution** depuis `Easy.json`, `Normal.json` et `Hard.json` de la Conquête, lus sur le disque du joueur (aucun
   fichier du jeu dans le dépôt). On remplace ensuite :
   - `__CODENAME` : `rival_facile`, `rival_normal`, `rival_difficile` ;
   - `__PRESET_GAMEMODE` = `rival`, `__PLAYABLECONTEXT` = 1, ordre 0/1/2, **Normal par défaut** ;
   - `__DISPLAYNAME` / `__DESCRIPTION` = `##mode_rival_preset_<x>` / `##mode_rival_preset_<x>_info` ;
   - clés ajoutées : `csrRival = true`, `csrRivalDifficulte = "Facile" | "Normal" | "Difficile"`.
   Si un fichier source manque (installation abîmée), le preset Rival correspondant n'est pas créé et le journal le
   dit. Si aucun ne peut l'être, le mode n'est pas ajouté (jamais de mode sans preset).
4. **Le déclenchement.** `CsrRivalChoisir` ne lit plus `Actif` mais `sv_Settings.csrRival`. La difficulté vient de
   `sv_Settings.csrRivalDifficulte`, et non plus du réglage F1 `Difficulte`, qui disparaît (voir Réglages). Une
   Conquête lancée depuis le menu n'a jamais `csrRival` : elle est **strictement celle du jeu d'origine**, plugin
   installé ou non.
5. **La vignette** (voir ci-dessous) : un prefix Harmony sur `Disk_ReadIntroImage`, `Disk_ReadVictoryImage` et
   `Disk_ReadDefeatImage`, actif seulement quand l'instance est un `ModeRival`, renvoie la texture Rival construite en
   mémoire et remplit le champ `tex*`. Ces méthodes ne sont pas virtuelles : la sous-classe seule ne suffit pas.
6. **À vérifier avant de coder** (`python notes\tools\il_find.py` et `find_calls.py` sur
   `Assembly-CSharp-firstpass.dll`) :
   - ce que lit `LegacyPlayGamemodeMenu.GetGamemodeTexture` (48 o) : `texIntro`, `Disk_ReadIntroImage` (qui renvoie
     `defeat.png`) ou autre chose ? La vignette doit être branchée là où le menu la lit réellement ;
   - si le `.cctor` (192 o) ou `RefreshTabs` de `LegacyPlayGamemodeMenu`, ou le `.cctor` de `LegacyPlayCategoriesMenu`,
     contiennent une **liste de modes codée en dur**. Dans ce cas, il faut y ajouter `rival` (postfix) juste après
     `conquest` ;
   - `Legitimizer.SaveAllGamemodeAndPresetsHashes` (`tsv:36649`) : ce hachage ne doit pas lever d'erreur sur un mode
     sans `meta.json` propre ni sur des presets sans fichier ;
   - `GetMapDefaultGamemode` : il ne doit jamais proposer Rival par défaut sur une carte où la Conquête était le
     choix par défaut.

### Présentation dans le menu (identique aux modes d'origine)
- **Même menu, même mise en page.** Le mode est un `Asset_Gamemode` ordinaire pour les menus. Il passe donc par les
  mêmes listes, la même carte de sélection et la même liste déroulante de presets que Conquête ou Invasion, sans
  interface nouvelle. Aucun bouton, onglet ou panneau propre au plugin.
- **Titre** : « Rival » (FR et EN). **Description** : voir Textes visibles. Les deux passent par `language.csv`
  (superposition `@FICHIER Info/Languages/<Langue>/language.csv`, déjà utilisée par d'autres plugins via
  `Superpositions.LangueCsvPostfix`). Dans les langues sans traduction, la ligne anglaise est ajoutée, pour qu'aucune
  clé brute `##mode_rival` ne s'affiche.
- **Options** : sélection de la carte (mêmes cartes que la Conquête, même mention « (Non supporté) » si la carte est
  refusée), choix du preset, et les options de partie que le menu montre pour la Conquête solo. Le Rival en a
  exactement les mêmes.
- **Vignette** : une image propre au Rival, au **même format** que les images d'origine (1024 × 1024, camaïeu orange
  de la maison), pour ne pas détonner dans la liste. Elle est construite **en mémoire à l'exécution** :
  1. le plugin lit `Gamemodes/conquest/intro.png` sur le disque du joueur (fichier du jeu, jamais copié dans le
     dépôt) ;
  2. il compose « **deux châteaux face à face** » : la moitié gauche de l'image intacte, la moitié droite en **miroir
     horizontal** (les Bricktrons se font face), assombrie d'environ 25 % et décalée vers un orange plus rouge pour
     marquer le camp adverse. Une fine **diagonale claire** sépare les deux moitiés ;
  3. *facultatif, recommandé* : un petit **emblème original** créé pour le projet (deux bannières croisées, motif
     simple en aplats, PNG incorporé à la DLL) est posé en bas au centre. C'est notre création, il peut entrer dans
     le dépôt ;
  4. la texture est gardée par le plugin (non détruite au changement de scène) et servie par le prefix du point 5.
  - Écrans de victoire et de défaite : ceux de la Conquête (même dossier), qui conviennent au Rival.
  - Repli : si `intro.png` est illisible, la vignette est celle de la Conquête, **jamais vide ni par défaut**, et le
    journal le signale.
  - Si l'utilisateur préfère, l'étape 2 peut être remplacée par une recoloration simple (camaïeu rouge sombre au lieu
    d'orange). C'est moins cohérent avec les autres modes ; voir Questions ouvertes.

### Place dans la liste
Rival apparaît **juste après Conquête**. Le tri se fait par `order` décroissant (`Asset_Map.cs:207-220`) et
Conquête n'a pas d'ordre (-1, comme tous sauf Grab the Gems à 1). Il faut donc donner -1 au Rival et l'insérer juste
après `conquest` dans la liste, puis vérifier que le tri est stable. Sinon, prendre -2 (et vérifier qu'aucun autre
mode n'en a besoin). Le développeur vérifie l'ordre réel à l'écran.

### Cas limites
- **Plugin installé, `Actif` = vrai** : le mode est visible dans le menu solo.
- **Plugin installé, `Actif` = faux** : le mode est **masqué**, comme si le plugin n'était pas là. Une Conquête reste
  une Conquête d'origine. Changer `Actif` en jeu prend effet au prochain retour au menu principal (rafraîchissement
  de la liste) ; la description du réglage le dit.
- **Plugin absent** : aucun mode Rival, aucune trace sur le disque. La Conquête est celle du jeu d'origine.
- **Carte à un seul point de départ** : le validateur de la Conquête refuse la carte ; le Rival est marqué
  « (Non supporté) » exactement comme la Conquête.
- **Multijoueur** : le mode a le contexte Singleplayer : il n'apparaît pas dans un salon. Aucun invité ne reçoit le
  nom de code `rival`. `CsrRivalChoisir` garde son refus du multijoueur par sécurité.
- **Pas de couleur libre pour le Rival** : comportement actuel de `CsrRivalChoisir` (partie lancée sans Rival, message
  dans le journal). Inchangé.

### Sauvegardes
- **Ce qui est écrit** : pour qu'une sauvegarde Rival reste lisible sans le plugin, l'en-tête de la carte enregistre
  `__LASTPLAYED_GAMEMODE` = **`conquest`** et `__LASTPLAYED_GAMEMODEPRESET` = le preset Conquête de même difficulté
  (`conquest_easy_…`, `conquest_normal_…`, `conquest_hard_…`). Technique : prefix/postfix sur
  `Asset_Map.Disk_WriteMeta` qui remplace ces deux valeurs quand `GameParam.Gamemode` est un `ModeRival`. Le mode Rival
  reste porté par l'état de la partie : `sv_Settings.csrRival` et `csrRivalDifficulte` (sauvés avec `sv_Settings`,
  `serverside.lua:367-368`) et `csr_rival` (état du château rival).
- **Recharger une partie Rival avec le plugin** (`Actif` vrai ou faux) : la partie se recharge par la Conquête,
  `sv_Settings.csrRival` est relu et le Rival reprend là où il en était (`CsrRivalCharger`). Recommandation : `Actif`
  ne règle que **l'affichage du mode dans le menu**. Il n'éteint pas un Rival en cours : une partie commencée contre
  le Rival le reste.
- **Recharger une partie Rival sans le plugin** : le jeu voit une **Conquête** valide et la charge. La faction rivale
  et son château restent sur la carte, mais **inertes** : les superpositions ne sont plus là, donc aucun revenu,
  aucune attaque, aucune réparation. Ses Bricktrons sont des Bricktrons d'une faction sans joueur. Les Corruptrons de
  la Conquête reprennent normalement. Les données `csr_rival` et `csrRival` restent dans la sauvegarde sans être lues :
  si on réinstalle le plugin, le Rival reprend.
- **Inconvénient** : la liste des sauvegardes affiche « Conquête » pour une partie Rival. Alternative : écrire
  `rival`. Sans le plugin, `GetLastPlayedGamemode` renverrait `null`, et le comportement des menus non décompilés
  devant un mode inconnu est **non vérifié** (risque de plantage ou de partie non chargeable). D'où la recommandation
  `conquest` (Questions ouvertes, Q1).
- **Anciennes sauvegardes Rival 0.1.0** (Conquête avec `csr_rival`, sans `sv_Settings.csrRival`) : elles reprennent
  leur Rival si `csr_rival` contient un château rival actif (règle de compatibilité dans `CsrRivalCharger`).
  Sinon, ce sont des Conquêtes d'origine.

## Réglages

Section F1 : **Rival** (fichier `fr.kiwisavage.castlestoryrework.rival.cfg`).

| Clé | Défaut | Valeur « jeu d'origine » | Plage | Changement |
|---|---|---|---|---|
| `Actif` | vrai | faux (aucun mode Rival) | booléen | **Sens nouveau** : « Afficher le mode Rival dans la liste des modes de jeu ». Ne modifie plus la Conquête et n'arrête pas une partie Rival en cours. Pris en compte au retour au menu principal. |
| `Difficulte` | — | — | — | **Supprimé** : la difficulté se choisit par le preset du menu. Migration : ignorer l'ancienne valeur. |
| `RevenuRival` | 6 | — (pas de Rival) | 0-60 | Inchangé, ajustement fin appliqué **par-dessus** le multiplicateur du preset. |
| `IntervalleAttaque` | 540 | — | 0-3600 | Inchangé, idem. |
| `DelaiPremiereAttaque` | 900 | — | 60-3600 | Inchangé. |
| `PartDefense` | 40 | — | 0-100 | Inchangé. |
| `PlafondRival` | 25 | — | 5-60 | Inchangé. |
| `Reparation` | vrai | — | booléen | Inchangé. |

Ce que portent les presets (valeurs de `Cerveau.Reglages` actuelles, `Cerveau.cs:145-166`) :

| Preset | Base Conquête clonée | Revenu du Rival | Intervalle d'attaque | Vision |
|---|---|---|---|---|
| Rival facile | `Easy.json` | × 0,6 | × 4/3 | normale |
| Rival normal (défaut) | `Normal.json` | × 1 | × 1 | normale |
| Rival difficile | `Hard.json` | × 1,5 | × 2/3 | étendue |

Les clés Conquête clonées (vagues de Corruptrons, ouvriers de départ, etc.) gardent leurs valeurs d'origine : un
« Rival normal » est une Conquête Normale plus un château rival normal.

Option de menu supplémentaire : **aucune**. Le menu de partie n'offre pas de champ libre pour des clés de preset
(seulement le choix du preset) ; ajouter des curseurs demanderait une interface nouvelle. Les ajustements fins restent
en F1.

## Textes visibles

Ajoutés à `language.csv` par superposition (FR et EN ; les autres langues reçoivent la ligne EN).

| Clé | FR | EN |
|---|---|---|
| `##mode_rival` | Rival | Rival |
| `##mode_rival_info` | Solo uniquement. Un autre château s'élève sur l'île. Ses Bricktrons récoltent, bâtissent et attaquent, pendant que les corruptrons rôdent toujours. Serez-vous le dernier château debout ? | Single player only. Another castle rises on the island. Its Bricktrons gather, build and attack while corruptrons still roam the land. Will yours be the last castle standing? |
| `##mode_rival_preset_facile` | Facile | Easy |
| `##mode_rival_preset_facile_info` | Un rival lent, qui attaque rarement. | A slow rival that rarely attacks. |
| `##mode_rival_preset_normal` | Normal | Normal |
| `##mode_rival_preset_normal_info` | Un rival à votre mesure. | A rival your own size. |
| `##mode_rival_preset_difficile` | Difficile | Hard |
| `##mode_rival_preset_difficile_info` | Un rival riche et vigilant, qui attaque souvent. | A rich, watchful rival that attacks often. |

Description du réglage F1 `Actif` (FR) : « Afficher le mode Rival dans la liste des modes de jeu (solo uniquement,
jamais en multijoueur). Faux : le mode est masqué, comme sans le plugin ; une partie Rival déjà commencée garde son
Rival. Pris en compte au retour au menu principal. Jeu d'origine : faux. »

Les virgules des textes sont protégées selon la forme de `language.csv` (champ entre guillemets si nécessaire). Le
développeur vérifie le format exact des lignes existantes.

## Multijoueur, sauvegardes, performances

- **Multijoueur** : mode solo seulement (contexte 1), donc rien n'est envoyé aux invités et il n'y a pas d'écart entre
  joueurs avec et sans plugin. Le message réseau 9435 réservé au Rival reste inutilisé par cette fiche.
- **Sauvegardes** : voir plus haut. Mode enregistré = `conquest` ; Rival porté par `sv_Settings.csrRival` et
  `csr_rival`. Une sauvegarde Rival se recharge sans le plugin (Rival inerte) ; avec le plugin, le Rival reprend.
- **Disque** : **rien n'est écrit** par cette fonctionnalité dans le dossier du jeu (ni dossier de mode, ni preset, ni
  image). Les fichiers du jeu sont seulement **lus** (presets et `intro.png` de la Conquête).
- **Dépôt** : aucun fichier du jeu (ni image ni preset). Seul un emblème original facultatif peut y entrer.
- **Performances** : construction de la vignette une fois par session (une image 1024 × 1024, quelques dizaines de
  millisecondes au premier affichage du menu, ou au chargement du plugin). Le reste est négligeable.

## Critères d'acceptation

Présence et désinstallation
1. Plugin Rival installé, `Actif` = vrai : le menu « Jouer » en solo montre un mode **Rival** juste après
   **Conquête**.
2. Plugin Rival **retiré** (DLL supprimée) : le mode Rival n'apparaît nulle part dans les menus, et le dossier
   `Info\Lua\Gamemodes\` ne contient **aucun** dossier `rival` (ni aucun fichier ajouté par le plugin), ni avant ni
   après le retrait.
3. Plugin installé, `Actif` = faux puis retour au menu principal : le mode Rival est masqué. Remis à vrai puis retour
   au menu : il réapparaît.
4. Le journal BepInEx contient une ligne `Patch OK` pour l'ajout du mode, une pour les presets et une pour la vignette,
   et une ligne indiquant « mode Rival ajouté (3 presets) » ou « mode Rival masqué (Actif = faux) ».

Présentation identique aux modes d'origine
5. Présentation identique aux modes d'origine (image, titre, description), sans élément manquant ou par défaut : en
   comparant côte à côte Rival et Conquête dans le même menu, les mêmes zones sont remplies au même endroit et avec la
   même taille.
6. **Titre** : « Rival » en français et en anglais ; jamais `##mode_rival` ni texte vide.
7. **Description** : le texte de la fiche s'affiche entier, dans la langue du jeu (FR, EN ; une autre langue montre
   l'anglais), jamais une clé `##…`.
8. **Image** : une vignette s'affiche, différente de celle de la Conquête (deux châteaux face à face), dans le même
   camaïeu orange, sans carré blanc, gris ou rose ni image d'un autre mode. Si `intro.png` de la Conquête est
   renommé pour le test, la vignette Rival devient celle de la Conquête (pas un vide) et le journal le signale.
9. **Presets** : la liste déroulante du Rival propose « Facile », « Normal », « Difficile », Normal présélectionné,
   chacun avec sa description. La liste de la Conquête propose **exactement** ses presets d'origine (Facile, Normal,
   Difficile, Normal Mode Obscurité), **sans doublon**.
10. **Cartes** : les cartes acceptées par la Conquête le sont par le Rival. Une carte à un seul point de départ
    affiche « Rival (Non supporté) » comme « Conquête (Non supporté) ».

Comportement en partie
11. Une partie lancée en **Rival** (preset Normal) fait apparaître le château rival, ses récoltes et ses attaques comme
    décrit dans `docs/design/rival.md`. En Facile, il attaque nettement moins souvent qu'en Difficile (intervalle
    visible dans le journal).
12. Une partie lancée en **Conquête**, plugin installé et `Actif` = vrai, ne contient **aucun** Rival : pas de faction
    en plus, aucune ligne `Rival` d'activité dans le journal.
13. L'écran de victoire et celui de défaite d'une partie Rival affichent des images (celles de la Conquête), jamais
    vides.

Sauvegardes
14. Une partie Rival sauvegardée puis rechargée **avec** le plugin reprend avec son Rival actif (attaques et
    constructions continuent), y compris après avoir mis `Actif` à faux.
15. La même sauvegarde rechargée **sans** le plugin se charge comme une Conquête, sans erreur ni écran bloqué ; le
    château rival est présent mais ne fait plus rien ; les Corruptrons attaquent normalement.
16. Réinstaller le plugin et recharger cette sauvegarde : le Rival reprend.
17. Une sauvegarde de Rival 0.1.0 (Rival greffé sur la Conquête) se recharge avec son Rival.

Multijoueur
18. En créant un salon multijoueur, le mode Rival n'apparaît pas dans la liste des modes. Un invité **sans** le plugin
    rejoint une Conquête d'un hôte **avec** le plugin sans erreur, et la partie est une Conquête d'origine.
19. **Solo uniquement** : la description du mode au menu commence par « Solo uniquement » (FR) / « Single player only »
    (EN). Le mode ne peut pas être choisi en multijoueur : il est absent de la liste des modes du salon (mode et presets
    en contexte solo seulement, filtrés par le jeu) et la tuile n'existe que dans le menu solo. Si une sauvegarde Rival
    est quand même chargée dans un salon multijoueur, le Rival ne fait rien (ni base, ni recrutement, ni attaque) et le
    journal contient une fois la ligne `Rival : partie multijoueur, le Rival ne fait rien (mode solo uniquement).`

## Questions ouvertes

Tranchées le 18/12/2026 (recommandations retenues) : sauvegarde en `conquest` ; `Actif` ne règle que le menu ;
vignette « deux châteaux face à face » sans emblème pour l'instant (emblème en attente de l'utilisateur) ; trois
presets ; réglage `Difficulte` supprimé ; mode juste après Conquête.

1. **Mode enregistré dans la sauvegarde** : `conquest` (la partie se recharge sans le plugin, mais la liste des
   sauvegardes affiche « Conquête ») ou `rival` (libellé juste, mais rechargement sans plugin non garanti) ?
   *Recommandation : `conquest`.* On pourra afficher « Conquête (Rival) » dans la liste des sauvegardes plus tard,
   si le menu C# le permet.
2. **`Actif` = faux et partie Rival déjà commencée** : le Rival continue (recommandé : `Actif` ne règle que le menu),
   ou il devient inerte comme sans plugin ?
3. **Vignette** : composition « deux châteaux face à face » dans le camaïeu orange des autres modes (recommandé), ou
   simple recoloration en rouge sombre (plus visible mais détonne) ? Faut-il l'emblème original en bas de l'image ?
4. **Presets** : trois (Facile, Normal, Difficile, recommandé), ou aussi « Rival Mode Obscurité » cloné depuis
   `LightsOut.json` ?
5. **Réglage `Difficulte`** : le supprimer au profit des presets (recommandé), ou le garder comme surcharge F1 ?
6. **Place dans la liste** : juste après Conquête (recommandé), ou en fin de liste pour marquer le contenu ajouté ?

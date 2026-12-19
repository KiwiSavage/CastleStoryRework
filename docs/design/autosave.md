# Sauvegarde automatique (mod Autosave)

Fiche de conception du plugin **Castle Story Rework Autosave** (`mods/Autosave`, GUID
`fr.kiwisavage.castlestoryrework.autosave`, paquet Thunderstore `CastleStoryRework_Autosave`, tag `autosave-v<version>`).
Demande de l'utilisateur du 19/12/2026 : « un système d'autosave dans un mod à part ». Décisions de départ :
`docs/QUESTIONS.md`, section « Sauvegarde automatique (19/12) », questions 1 à 9.

Plugin **autonome**, comme Météo : il ne dépend pas de l'IA, ne modifie aucun fichier du jeu et n'ajoute aucun contenu.
Sa méthode de sauvegarde vient uniquement du code décompilé du jeu (`notes/decompiled/`).

## Problème / objectif joueur

**Avant :** Castle Story n'a pas de sauvegarde automatique. Une partie d'Invasion dure des heures ; un plantage, un gel
définitif (`notes/analyse-perf.md`) ou une vague perdue font perdre tout ce qui a été construit depuis la dernière
sauvegarde manuelle, que le joueur oublie souvent de faire. Il joue avec la crainte de tout perdre et s'interrompt pour
ouvrir le menu « par précaution ».

**Après :** le joueur construit sans y penser. Toutes les 10 minutes de jeu, et juste avant chaque vague, le château est
enregistré dans un des trois emplacements « Autosave 1 », « Autosave 2 », « Autosave 3 ». Un petit bandeau dit
« Sauvegarde automatique… » pendant le court gel. Ses propres sauvegardes ne sont jamais touchées. Après un plantage, il
recharge la plus récente depuis la liste habituelle des sauvegardes, même sans le mod.

Principes :
- **Jamais au mauvais moment** : pas en pause, pas au menu, pas pendant un chargement, pas pendant qu'il pose un plan.
- **Jamais destructrice** : seules les sauvegardes créées par le mod (repérées par un marqueur) peuvent être remplacées.
- **Jamais arrêtée par une erreur** : un échec est signalé, puis la sauvegarde suivante est retentée.
- **Lisible** : bandeau discret, une ligne de journal par sauvegarde avec sa durée.

## Comportement d'origine

### Aucune sauvegarde automatique, mais un type prévu
- `Asset_Map.SaveType { Unkown, Map, Manualsave, Autosave, Quicksave }` existe
  (`notes/decompiled/firstpass-full/Brix.Assets/Asset_Map.cs:53-60`), avec un filtre par type
  `SaveHandler.SendSaveQuery` (l.64-67) qui n'a aucun appelant dans le code décompilé. Rien ne crée de sauvegarde de type
  `Autosave` : le type est un reste de développement (`notes/analyse-perf.md:69` : aucune sauvegarde auto dans le code).
- Le type est **écrit** dans `meta.json` (`__SAVETYPE`, `Disk_WriteMeta`, l.643-671) et **relu** au chargement par
  `Enum.Parse` (`Disk_ReadMeta`, l.422-425). La ligne 882 (`saveType = type == "New" ? Map : Manualsave`) ne concerne que
  `SetMapInfoFromLegacy`, c'est-à-dire les anciennes sauvegardes dont le `meta.json` a une clé `version`. Un type
  `Autosave` écrit par le mod survit donc au rechargement. (Correction d'un constat antérieur de la roadmap.)

### Comment le jeu sauvegarde
- Sauvegarde manuelle du menu : `BaseMapSaverMenu.OnSave` (425 octets IL, `notes/map/Assembly-CSharp-firstpass.tsv:33717`,
  non décompilée). Sauvegarde rapide : bouton du menu de jeu `LUI/Menus/GameMenu.lua:3420-3428` (aussi
  `LUI/GS_TopMenu.lua:35-39`, `LUI/Menus/GS_TopMenu.lua:198-206`) qui appelle `MenuCalls.QuickSave()` (136 octets IL,
  tsv:37623, non décompilée).
- Création d'une sauvegarde à partir de la carte jouée : `Asset_Map.CreateShellFrom(otherMap, type)` (l.364-370) puis
  `FillFrom` (l.372-390) recopie nom affiché, nom personnalisé, type de sauvegarde et miniature ; le setter de `codename`
  tire un nouveau GUID (`Asset_Base.cs:62-72`).
- Écriture :
  - `Disk_WriteAsNew` (l.820-841) : `MoveToStaging`, `Disk_Save`, chemin =
    `AssetDispensary.saves.GetProperPath(this) + (customName ou nom aléatoire) + "/"` (l.831), `ApplyStaging`, signal
    `GameSignals.GameSaved` et message « Partie sauvegardée » (`##saved_game`) 2 s.
  - `Disk_Overwrite` (l.806-818) : même chose sur le dossier existant, message 1 s.
  - `Asset_Base.MoveToStaging` (l.282-299) écrit d'abord dans un dossier temporaire ; `ApplyStaging` (l.310-320) **supprime
    le dossier cible puis y copie le dossier temporaire**. Une sauvegarde « Autosave 2 » réécrite remplace donc
    proprement l'ancienne, sans fichier résiduel. `Disk_Delete` (l.329-335) refuse tout chemin hors de `/Info/`.
  - `Disk_Save` (l.843-865) : méta, miniature, voxels, factions, arbres, plantes (`Disk_WritePlants`, l.854), rochers,
    minerais, dégâts, blocs posés, marqueurs Lua, guide, bruit, puis objets via
    `GameObjectSerializer.GetJsonGameState("save")` (l.863-864). Le hook Lua `hk_OnSerializing` y passe les données des
    modes (`Gamemodes/invasion/serverside.lua:35-39`, `sandbox/serverside.lua:19-20`, `conquest/serverside.lua:367-368`).
  - `FillBaseMeta` (`Asset_Base.cs:463-476`) écrit `__CUSTOMNAME` et `__MODIFIEDTIME = DateTime.Now`.
- Dossiers : `AssetDispensary.saves` = `Info/Saves/` (officiel) et `Info/UGC/Saves/` (joueur)
  (`AssetDispensary.cs:17-23`) ; `AssetHandler.RefreshCache` (`AssetHandler.cs:63-83`) relit les dossiers, et la liste
  n'est relue que si le cache n'a jamais été rempli ou si la requête le demande (l.85-90).
- Durée : une sauvegarde manuelle a été mesurée à **2,8 s de gel** (`notes/analyse-perf.md:67`).
- Statistiques du profil (`StatsTracker`, tsv:27235-27271) : indépendantes des fichiers de sauvegarde, non écrites par
  `Disk_Save`.

### Repères utiles
- État de la saisie : `InputModeController` (statique, tsv:28326-28365) : `IsPaused`, `IsInMenu`, `IsPlacingProject`,
  `IsPlacingBlueprints`, `IsSelectingBlueprints`, `HarvestBeingPlaced`, `IsHoldingKey`, `GetCurrentMode` (mode
  `worldEditor` testé par `Asset_Map.cs:752`).
- Chargement : `GameLoader.BuildStep` / `StartStep` (`Brix.Engine/GameLoader.cs:122-217`, `264-314`) ; signal
  `LevelReady` à la fin (l.294, 309) ; le script Lua du mode est créé par `Disk_LoadGamemode` (l.397).
- Vagues d'Invasion : `Registry.waveTimer = Timer.New(sv_Settings.waveDuration)` (`Gamemodes/invasion/invasion.lua:120-147`),
  lu par `Registry.waveTimer:RemainingSeconds()` (`invasion/message.lua:59`, `invasion_ui.lua:10,28`) ; alerte musicale
  `Mus_Survival_Warning` à 30 s restantes (`invasion.lua:67-68`) ; vague encore vivante si
  `fy_RaidProject:CountOfFaction(CorruptedFaction) > 0` (`invasion.lua:72`). Ces fonctions tournent côté serveur.

### Ce que les autres mods du projet font déjà pendant une sauvegarde
- **Météo** : patch de `GetJsonGameState` qui remet les vitesses de marche et les couleurs du sol d'origine pendant la
  sérialisation (`mods/Meteo/Plugin.cs:311-316`, `MeteoEffets.cs:203`, `MeteoSurfaces.cs:224`). Valable pour tout appel.
- **Perf** : préfixe et finalizer sur `GetJsonGameState` (marge mémoire différée de 5 s, `mods/Perf/Plugin.cs:409-443`) et
  réduction de la miniature dans `Disk_WriteThumbnail` (l.694-749).
- **Garde-robe** et **Agriculture** : postfix sur `Asset_Map.Disk_WritePlants` qui écrit `csr_garderobe.json` /
  `csr_agriculture.json` dans `__instance.path`, c'est-à-dire le dossier temporaire pendant `Disk_Save`
  (`mods/Garderobe/Compagnon.cs:1-82`, `mods/Agriculture/Pousse.cs:12-13,87-89`). Ces fichiers suivent donc aussi une
  sauvegarde automatique.
- **Logistique (brouette)** : état en champs `[NonSerialized]`, rien d'écrit à la sauvegarde (`BrouetteOrdres.cs:9`).
- **Rival** : postfix sur `Disk_WriteMeta` (`mods/Rival/ModeRival.cs:126-129`), hérité tel quel.

## Comportement visé

### R1. Méthode de sauvegarde
1. Sur le fil principal (dans `Update` du plugin), entre deux images :
   `var s = Asset_Map.CreateShellFrom(GameParam.Map, MapType.Save)` ; `s.customName = "Autosave N"` ; `s.saveType = type`
   choisi (R5) ; `s.authorType = AssetAuthorType.UGC` ; puis `s.Disk_WriteAsNew(...)`. Le dossier visé est
   `Info/UGC/Saves/Autosave N/`.
2. **Ne jamais modifier `GameParam.Map`** : la carte jouée reste celle que le joueur a chargée ou sauvegardée, et sa
   prochaine sauvegarde manuelle (« Écraser ») va toujours dans sa propre sauvegarde.
3. Après l'écriture : écrire le marqueur `csr_autosave.json` dans le dossier (R3), puis rafraîchir le cache de la liste
   (`AssetDispensary.saves.RefreshCache()`) si le diagnostic du développeur montre que la liste ne relit pas le disque à
   l'ouverture.
4. **Diagnostic obligatoire avant d'écrire le code** (`notes/tools/il_find.py`) : lire `BaseMapSaverMenu.OnSave` et
   `MenuCalls.QuickSave` pour reprendre exactement la même suite d'appels (type de carte, auteur, rafraîchissement, message,
   miniature). Si le jeu passe par une autre méthode que `CreateShellFrom` + `Disk_WriteAsNew`, suivre le jeu et corriger
   cette fiche.
5. Le jeu affiche de lui-même « Partie sauvegardée » à la fin de `Disk_WriteAsNew` (l.840) : on le garde (repère connu du
   joueur).

### R2. Minuteur
1. Le minuteur compte en **temps réel de jeu actif** (`Time.unscaledDeltaTime`), seulement si toutes les conditions sont
   vraies :
   - niveau prêt (signal `LevelReady` reçu depuis le dernier chargement, comme `mods/Meteo/Meteo.cs:108-112`) ;
   - machine hôte ou partie solo (`NetworkServer.active`) ;
   - pas en pause (`InputModeController.IsPaused`, pause de la journée) ;
   - pas de menu ouvert (`InputModeController.IsInMenu`) ;
   - mode de jeu admis : pas l'éditeur de monde (`GetCurrentMode() == worldEditor`), pas le tutoriel, pas l'île des
     crédits, pas le menu titre (`GameParam.Gamemode.codename`).
2. La vitesse x2/x4 n'accélère pas le minuteur : l'intervalle reste en minutes réelles, pour ne pas multiplier les gels.
3. Le minuteur repart de zéro : à chaque chargement de partie, après chaque sauvegarde automatique réussie, et après
   chaque **sauvegarde manuelle ou rapide** du joueur (détectée par postfix sur `Asset_Map.Disk_WriteAsNew` et
   `Disk_Overwrite` pour une carte de type sauvegarde, hors sauvegarde du mod).
4. Intervalle 0 : aucune sauvegarde par intervalle (la sauvegarde avant vague reste possible si activée).

### R3. Emplacements et rotation
1. N emplacements (3 par défaut), nommés « Autosave 1 » … « Autosave N », **communs à toutes les parties**.
2. Un emplacement appartient au mod seulement si son dossier contient `csr_autosave.json` :
   `{ "emplacement": 2, "date": "2026-12-19T21:04:11", "partie": "<nom affiché de la partie d'origine>", "mode": "invasion", "version": "1.0.0" }`.
3. Choix de l'emplacement : d'abord le plus petit numéro dont le dossier n'existe pas ; sinon, parmi les dossiers avec
   marqueur, celui dont la date est la plus ancienne. Le choix se fait en relisant le disque au moment de sauvegarder :
   la rotation reste juste après un redémarrage du jeu.
4. Un dossier « Autosave N » **sans marqueur** (sauvegarde que le joueur a lui-même nommée ainsi) n'est **jamais**
   écrasé : l'emplacement est sauté, avec une ligne de journal. Si aucun emplacement n'est utilisable, la sauvegarde se
   fait sous « Autosave N (CSR) » avec le même numéro, et ainsi de suite.
5. Baisser le réglage d'emplacements (3 → 2) ne supprime rien : « Autosave 3 » reste sur le disque, il n'est plus écrit.
6. Le mod ne supprime jamais un dossier lui-même : seul `ApplyStaging` du jeu remplace le contenu de l'emplacement choisi.

### R4. Report
1. Au moment prévu, la sauvegarde est **reportée** tant que le joueur : place un plan ou un projet
   (`IsPlacingProject`, `IsPlacingBlueprints`, `IsSelectingBlueprints`), trace une zone de récolte (`HarvestBeingPlaced`),
   maintient un bouton de souris ou une touche de saisie (`IsHoldingKey`), ou a un menu ouvert.
2. Nouvel essai chaque seconde. Après `ReportMaxSecondes` (180 s par défaut), on sauvegarde au premier instant sans
   placement ni bouton maintenu (jamais au milieu d'un placement, même après le délai).
3. Pendant une vague vivante en Invasion (Corruptrons encore présents), la sauvegarde par intervalle est reportée à la fin
   de la vague, au plus 5 minutes (réglable). Un château mi-détruit n'est pas un bon point de reprise.
4. Une sauvegarde reportée qui finit par se faire remet le minuteur à zéro à ce moment.

### R5. Type écrit dans meta.json
- Par défaut `Manualsave` : la sauvegarde apparaît à coup sûr dans la liste du jeu, et se recharge sans le mod.
- Valeur possible `Autosave`, à n'activer par défaut que si le diagnostic montre que la liste des sauvegardes
  (`SpSaveGameLibraryMenu` / `MpSaveGameLibraryMenu`, `get_TypeContext`, tsv:35316-35323, 34902-34909) l'affiche.

### R6. Sauvegarde avant les vagues (Invasion)
1. Hôte seulement. Le script Lua du mode est capturé par postfix sur `Asset_Gamemode.Disk_LoadGamemode`
   (`GameLoader.cs:397`).
2. Chaque seconde, lecture protégée de `Registry.waveTimer:RemainingSeconds()`. Quand il reste au plus
   `SecondesAvantVague` (60 s par défaut, donc avant l'alerte musicale des 30 s), une sauvegarde est lancée, **une fois
   par numéro de vague** (`Registry.waveNumber`).
3. Pas de sauvegarde avant vague si une sauvegarde (auto ou manuelle) date de moins de `EcartMinimumMinutes` (2 min).
4. Les règles de report R4.1-2 s'appliquent, mais la sauvegarde avant vague n'attend pas la fin d'une vague (R4.3) et est
   abandonnée si la vague commence entretemps (ligne de journal).
5. Si la lecture Lua échoue (mode modifié, variable absente) : la fonction est coupée pour la partie, avec une ligne
   de journal ; la sauvegarde par intervalle continue.
6. Autres modes (Bac à sable, Conquête, Grab the gems, Rival) : intervalle seulement.

### R7. Robustesse
1. Toute la sauvegarde est dans un `try/catch`. En cas d'exception : annulation du dossier temporaire si la méthode du jeu
   le permet (`CancelStaging` ou équivalent), ligne d'erreur dans le journal, bandeau d'échec, compteur d'échecs.
2. Après un échec, nouvel essai au bout de 60 s, puis à l'intervalle normal. **L'autosave ne s'arrête jamais** à cause
   d'échecs, même répétés.
3. Le drapeau « sauvegarde du mod en cours » est remis à faux dans un `finally`.
4. Aucune sauvegarde n'est lancée pendant une autre (sauvegarde manuelle en cours, `GetJsonGameState` déjà actif).

### R8. Gel et bandeau
1. Le bandeau « Sauvegarde automatique… (Autosave 2) » est affiché (IMGUI, en haut au centre, même style que le bandeau
   de Météo) **une ou deux images avant** de lancer la sauvegarde, pour être vu pendant le gel ; il reste 2 s après.
2. La durée (création du shell → marqueur écrit) est mesurée au chronomètre et journalisée.
3. Miniature : par défaut, capture de l'écran courant à la fin d'une image, juste avant le bandeau (sans le bandeau),
   pour que la liste montre l'état actuel du château. Sinon, la miniature recopiée par `FillFrom` (ancienne) est gardée.
   Perf réduit ensuite la miniature comme pour une sauvegarde manuelle.

## Réglages (F1)

Fichier `BepInEx/config/fr.kiwisavage.castlestoryrework.autosave.cfg`. Portée : **H** = lu chez l'hôte seulement (seul
l'hôte sauvegarde), **L** = local.

| Section | Clé | Défaut | Jeu d'origine | Plage | Portée | Rôle |
|---|---|---|---|---|---|---|
| Sauvegarde automatique | `Activer` | true | false | booléen | H | Interrupteur général. |
| Sauvegarde automatique | `IntervalleMinutes` | 10 | 0 | 0-120 (0 = désactivé) | H | Minutes réelles de jeu actif entre deux sauvegardes. |
| Sauvegarde automatique | `Emplacements` | 3 | — | 1-10 | H | Nombre d'emplacements « Autosave N » en rotation. |
| Sauvegarde automatique | `TypeSauvegarde` | Manualsave | — | Manualsave, Autosave | H | Type écrit dans `meta.json` (R5). |
| Sauvegarde automatique | `CaptureMiniature` | true | — | booléen | H | Miniature = capture de l'écran (R8.3). |
| Vagues | `AvantVagues` | true | false | booléen | H | Sauvegarde avant chaque vague d'Invasion. |
| Vagues | `SecondesAvantVague` | 60 | — | 30-180 | H | Délai avant la vague. |
| Vagues | `EcartMinimumMinutes` | 2 | — | 0-30 | H | Pas de sauvegarde avant vague si une sauvegarde est plus récente. |
| Vagues | `ReporterPendantVague` | true | — | booléen | H | Reporter la sauvegarde par intervalle tant qu'une vague est vivante. |
| Vagues | `ReportVagueMaxMinutes` | 5 | — | 1-15 | H | Plafond de ce report. |
| Report | `ReportMaxSecondes` | 180 | — | 30-600 | H | Au-delà, sauvegarde au premier instant sans placement ni bouton maintenu. |
| Multijoueur | `EnMultijoueur` | true | — | booléen | H | Sauvegarder aussi quand on héberge une partie à plusieurs (gel ressenti par tous). |
| Affichage | `Bandeau` | true | — | booléen | L | Bandeau « Sauvegarde automatique… ». |
| Test | `ToucheSauvegarde` | Aucune | — | touche | L | Lance une sauvegarde automatique à la demande (pour tester). Aucune par défaut. |
| Test | `JournalDetaille` | false | — | booléen | L | Lignes de report et d'état du minuteur. |

Le mod n'a pas d'équivalent dans le jeu d'origine : `Activer = false` ou `IntervalleMinutes = 0` + `AvantVagues = false`
rétablissent exactement le jeu d'origine.

## Textes visibles

| Moment | FR | EN |
|---|---|---|
| Pendant la sauvegarde | Sauvegarde automatique… (Autosave 2) | Autosaving… (Autosave 2) |
| Avant une vague | Sauvegarde avant la vague 7… | Saving before wave 7… |
| Échec | Échec de la sauvegarde automatique : nouvel essai dans 1 min | Autosave failed: retrying in 1 min |
| Ensuite (texte du jeu) | Partie sauvegardée (`##saved_game`) | Game saved |

Langue du bandeau : celle du jeu (`fr` → français, sinon anglais). Noms des emplacements : « Autosave N » dans les deux
langues (nom de dossier). Le rapport n'est pas affiché : seulement journalisé.

## Multijoueur, sauvegardes, performances

- **Hôte seulement** : un invité ne sauvegarde jamais (`NetworkServer.active` faux) ; le mod chez un invité ne fait rien.
  Aucun message réseau, aucun numéro UNet réservé. Un invité sans le mod n'est pas gêné.
- Le gel de l'hôte se ressent chez tous les joueurs (le serveur ne répond plus pendant ~3 s) ; le bandeau n'est affiché
  que chez l'hôte. Réglage `EnMultijoueur` pour le couper.
- **Sauvegardes** : format strictement celui du jeu ; une sauvegarde automatique se recharge sans aucun plugin. Le seul
  ajout est `csr_autosave.json`, ignoré par le jeu. Les fichiers compagnons de Garde-robe et d'Agriculture sont inclus
  (écrits dans le dossier temporaire par `Disk_WritePlants`), Météo remet les vitesses d'origine pendant la
  sérialisation, la brouette n'écrit rien : aucune adaptation nécessaire.
- **Performances** : par image, un test de quelques booléens et un compteur. Lecture Lua du minuteur de vague une fois
  par seconde (Invasion, hôte). Lecture des dossiers « Autosave N » seulement au moment de sauvegarder. Le gel est celui
  d'une sauvegarde manuelle (~2,8 s mesurées) ; Perf diffère sa marge mémoire comme pour une sauvegarde manuelle.

## Journal attendu

```
[Autosave] Castle Story Rework Autosave 1.0.0 : intervalle 10 min, 3 emplacements, avant vagues 60 s
Patch OK : Asset_Map.Disk_WriteAsNew (détection des sauvegardes manuelles)
Patch OK : Asset_Map.Disk_Overwrite (détection des sauvegardes manuelles)
Patch OK : Asset_Gamemode.Disk_LoadGamemode (minuteur des vagues)
[Autosave] sauvegarde « Autosave 2 » (intervalle) en 2 850 ms
[Autosave] sauvegarde « Autosave 3 » (avant vague 7) en 3 010 ms
[Autosave] reportée : placement de plan
[Autosave] reportée : vague en cours
[Autosave] minuteur remis à zéro : sauvegarde manuelle
[Autosave] emplacement « Autosave 1 » sauté : sauvegarde du joueur sans marqueur
[Autosave] échec : IOException … ; nouvel essai dans 60 s (échecs : 1)
[Autosave] vagues : minuteur Lua illisible, sauvegarde avant vague coupée pour cette partie
```

## Critères d'acceptation

1. Partie d'Invasion ou de Bac à sable en solo, réglages par défaut : une sauvegarde « Autosave 1 » apparaît après 10 min
   de jeu actif (± 5 s), avec la ligne `sauvegarde « Autosave 1 » (intervalle) en … ms` et le bandeau pendant le gel.
2. En laissant le jeu en pause ou un menu ouvert 5 min au milieu, la sauvegarde arrive 5 min plus tard (le temps de
   pause n'est pas compté).
3. En vitesse x4, l'intervalle reste de 10 minutes réelles.
4. Trois intervalles puis un quatrième : les dossiers « Autosave 1 », « 2 », « 3 » sont créés dans l'ordre, puis
   « Autosave 1 » est réécrit (le plus ancien). Après un redémarrage du jeu, la rotation reprend sur le plus ancien.
5. Les sauvegardes manuelles du joueur sont intactes (dates et contenu inchangés), y compris une sauvegarde qu'il a
   lui-même nommée « Autosave 1 » : elle est sautée, avec la ligne `emplacement « Autosave 1 » sauté`.
6. Après une sauvegarde automatique, « Écraser » dans le menu de sauvegarde écrit toujours dans la sauvegarde du joueur,
   pas dans « Autosave N ».
7. Une sauvegarde automatique se recharge depuis la liste habituelle, **mod désinstallé**, avec le château, les
   Bricktrons, les ressources et la vague en cours identiques.
8. Une sauvegarde manuelle ou rapide remet le minuteur à zéro (ligne `minuteur remis à zéro`, sauvegarde automatique
   suivante 10 min après).
9. Placer un plan au moment prévu : la sauvegarde attend la fin du placement (ligne `reportée : placement de plan`), et
   ne coupe jamais un placement en cours.
10. Invasion : environ 60 s avant chaque vague, une sauvegarde `(avant vague N)` a lieu, une seule par vague ; aucune si
    une sauvegarde date de moins de 2 min.
11. Invasion, `ReporterPendantVague` actif : la sauvegarde par intervalle tombant pendant une vague vivante attend que
    les Corruptrons soient tués, au plus 5 min.
12. En multijoueur, l'invité ne crée aucune sauvegarde ; l'hôte en crée selon les mêmes règles. `EnMultijoueur = false` :
    aucune sauvegarde en multijoueur.
13. Échec provoqué (dossier `Info/UGC/Saves/Autosave 2` en lecture seule) : ligne d'échec, bandeau d'échec, nouvel essai
    60 s plus tard ; le jeu continue sans blocage et les sauvegardes suivantes reprennent normalement.
14. Aucune sauvegarde dans l'éditeur de monde, le tutoriel, l'île des crédits ni au menu titre.
15. Avec Garde-robe et Agriculture installés, le dossier « Autosave N » contient `csr_garderobe.json` et
    `csr_agriculture.json`, et leur état est rétabli au rechargement.
16. Avec Météo (pluie ou neige en cours), la sauvegarde automatique rechargée montre des Bricktrons à vitesse normale et
    un sol aux couleurs normales.
17. `IntervalleMinutes = 0` et `AvantVagues = false` : aucune sauvegarde, aucune ligne `[Autosave] sauvegarde`.
18. Chaque sauvegarde automatique a sa durée dans le journal ; elle reste du même ordre qu'une sauvegarde manuelle
    (moins de 5 s sur une partie moyenne).
19. `CaptureMiniature` actif : la miniature de « Autosave N » dans la liste montre l'état récent du château, sans bandeau.

## Risques

- **Filtre de la liste** : on ignore si la liste des sauvegardes montre une sauvegarde de type `Autosave` (R5) ; d'où
  `Manualsave` par défaut.
- **Méthodes du menu non décompilées** (`BaseMapSaverMenu.OnSave`, `MenuCalls.QuickSave`) : la suite d'appels exacte
  (auteur, rafraîchissement du cache, miniature) est à confirmer par `il_find.py` avant d'écrire le code (R1.4).
- **Gel** d'environ 3 s, inévitable avec la méthode du jeu (sauvegarde sur le fil principal) ; atténué par le report et
  le bandeau, mais commun à tous en multijoueur.
- **Cache de la liste** : une nouvelle sauvegarde pourrait ne pas apparaître avant un redémarrage sans `RefreshCache`.
- **Lua des vagues** : un mode modifié ou une version différente peut rendre `Registry.waveTimer` illisible ; la
  fonction se coupe proprement.
- **Nom de dossier** : collision avec une sauvegarde du joueur, traitée par le marqueur (R3.4).
- **Sauvegarde pendant une action du jeu** (Bricktron en train de porter, bloc à moitié posé) : même risque qu'une
  sauvegarde manuelle, rien de propre au mod.

## Points techniques pour le développeur

- Dossier `mods/Autosave` (csproj net35 comme Météo, `build.bat`, `publication/` avec manifest, README EN puis FR,
  CHANGELOG, icône), `mods/Commun/*.cs` compilé comme dans les autres plugins.
- Ajouter le mod aux outils : `outils/Verifier-Depot.py`, `outils/Construire-Paquets.ps1` (`-Mod Autosave`),
  `outils/Taguer-Versions.py` (préfixe `autosave-`), `outils/Generer-Versions.py`, `outils/Generer-Icones.py`,
  `Exporter-MAJ.bat`, `.github/workflows/publier.yml`, `docs/PUBLICATION.md`, README FR/EN, puis le Complete Pack après
  validation en jeu (question 8).
- Pas de `Superpositions` (aucun fichier du jeu modifié), donc aucune dépendance à l'IA.

## Questions ouvertes

Les questions 1 à 9 sont tranchées (`docs/QUESTIONS.md`). Nouvelles questions, valeur recommandée appliquée dans cette
fiche :
10. Type écrit dans `meta.json` : `Manualsave` (appliqué) ou `Autosave` si la liste l'affiche ?
11. Minuteur en temps réel de jeu actif, non accéléré par x2/x4 (appliqué) ?
12. Trois emplacements communs à toutes les parties (appliqué) ou trois par partie ?
13. Report de la sauvegarde par intervalle pendant une vague vivante, plafonné à 5 min (appliqué) ?
14. Sauvegarde avant vague 60 s avant (appliqué), avant l'alerte musicale des 30 s ?
15. Autosave active chez l'hôte en multijoueur malgré le gel commun (appliqué, réglable) ?
16. Miniature = capture de l'écran au moment de la sauvegarde (appliqué) ?
17. Touche de sauvegarde à la demande : aucune par défaut (appliqué), réglable pour les tests ?

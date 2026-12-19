# Journal détaillé : Enemies

Page générée par `python outils/Generer-Versions.py` à partir de [docs/CHANGELOG.md](../CHANGELOG.md) (toutes les
entrées dont le titre nomme Enemies) : ne pas la modifier à la main. Version actuelle : **0.1.1**.
Résumé pour les joueurs : [CHANGELOG de publication](../../mods/Ennemis/publication/CHANGELOG.md) ; versions et
liens « comparer » : [VERSIONS.md](../../VERSIONS.md#enemies).

## Enemies 0.1.1 — renommage anglais (anciennement Ennemis, non publié)

Demande de l'utilisateur du 18/12 (« lance le cycle du renommage des mods ») : les mods prennent des noms anglais publics. Rien ne change en jeu ; réglages (GUID BepInEx inchangé) et sauvegardes (clés `Csr…` inchangées) sont gardés.

- **Nom** : paquet `CastleStoryRework_Enemies` (ancien `CastleStoryRework_Ennemis`), DLL `CastleStoryRework.Enemies.dll` (`AssemblyName` du csproj) ; dossier, namespace et GUID inchangés. `build.bat` supprime l'ancienne `CastleStoryRework.Ennemis.dll` de `BepInEx\plugins` après la copie.
- **Ancienne DLL** : l'en-tête du journal (`mods/Commun/Rapport.cs`, tableau `AnciennesDll`) écrit « ATTENTION : ancienne(s) DLL… » si une DLL d'avant le renommage traîne dans `BepInEx\plugins` (BepInEx ne charge que la version la plus haute d'un même GUID, mais l'ancien fichier reste en trop).
- **Publication** : nom affiché, README (titre, bandeau « Renamed » / « Renommé » en tête des deux langues), CHANGELOG de publication, manifest. Dépend de Smarter Bricktrons 0.42.0.

## Ennemis 0.1.0 — nouveau plugin : le Voltron, Corruptron volant des vagues

Nouveau plugin `fr.kiwisavage.castlestoryrework.ennemis` (`mods/Ennemis`, nom affiché « Enemies »), qui dépend de l'IA 0.41.2 (fiche `docs/design/ennemis.md`, décisions de `docs/QUESTIONS.md` : nom Voltron, Invasion et attaques de Conquête seulement, blocs exposés du sommet à la force d'un Corruptron, toits protecteurs, pas de Crawler en V1). Dans le jeu d'origine, tous les ennemis marchent et cherchent un chemin : un mur fermé suffit à tenir une vague, et un Bricktron dehors ne craint rien tant que les murs tiennent.

- **Apparition** (superpositions, ordre 4) :
  - `invasion.lua` : après le calcul de `budgetForWave`, `CsrEnnemisVolants(vague, budget)` donne le nombre de volants, et leur coût (`CoutVolant`, 4) est retiré du budget avant les presets du jeu. La vague compte donc moins de Corruptrons à pied, pour le même budget. Les volants sont créés comme les Corruptrons de la vague (même niveau, même raid, même balise), puis `CsrVoltron(unité, cristal)` les marque.
  - `conquest/Raid.lua` : même partage de l'aggro d'une attaque contre un cristal du joueur. Un compteur `Registry.CsrAttaques`, sauvegardé avec la partie, tient lieu de numéro de vague pour `PremiereVague`. Le bac à sable n'a pas de vague et n'est pas touché.
  - Nombre = budget × `PartVolants` % / `CoutVolant`, arrondi par défaut et plafonné par `MaxVolants` (volants vivants compris). Avec Météo, pendant un orage, la part est ×`BonusOrage` (1,5), sans dépasser 100 %. L'orage est lu par réflexion (`CastleStoryRework.Meteo.Meteo.Actuel`), sans dépendance.
- **Vol** (`Volant.cs`, hôte) : un préfixe sur `Locomotion4.BrixUpdate` saute la locomotion des seuls volants : ni chemin, ni animation de marche, ni collage au sol. La `Labor` du Corruptron est désactivée, et la position passe par `Locomotion4.SetPosition(forcé)`. Le volant vole en ligne droite, à `AltitudeVol` (9) blocs au-dessus du voxel le plus haut sous lui et 4 blocs devant, lus toutes les 0,25 s ; un mur compte comme du sol. Il monte sur place si un voxel lui barre la route, et ne traverse jamais le terrain.
- **Cibles** (`Cibles.cs`), revues chaque seconde :
  1. un Bricktron à découvert dans `RayonCible` (16), les isolés d'abord (aucun autre à 4 blocs). Un Bricktron avec un voxel non vide à 7 blocs au plus au-dessus des pieds n'est jamais visé, et un piqué est annulé si sa cible s'abrite ;
  2. sinon, un bloc exposé du sommet (premier voxel d'une colonne vue du ciel, posé par un joueur, pas invincible) autour de la balise du raid. Le balayage est étalé (48 colonnes par image, rayon ≤ 20, relancé toutes les 4 s), et un bloc visé est réservé pour que les volants se répartissent ;
  3. sinon, le cristal visé ;
  4. sans aucune cible, le volant tourne autour de la balise.
- **Attaques** :
  - piqué à 3 blocs de la cible, un coup de griffe (`MeleeDamage` du Corruptron, `DamageReaction.Twitch`), puis remontée pendant 3 s ;
  - sur un bloc, le volant se pose et frappe toutes les 1,5 s avec `BlockBreaking` × `DegatsBlocs`, en dégâts de siège comme un Corruptron qui creuse. Il repart dès qu'il perd des PV ou qu'un Bricktron à découvert passe à portée.
- **Vulnérabilité** : PV max à `PVVolants` % (60) d'un Corruptron. Un préfixe sur `BricktronDamageReceiver.ApplyReactionServer` supprime le recul et l'étourdissement d'un volant ; les dégâts restent ceux du jeu. Un préfixe sur `_Kill` rend l'unité au jeu juste avant la mort (Labor réactivée, locomotion normale) : la chute et la disparition sont celles d'un Corruptron.
- **Sauvegarde** : marqueur dans `LuaDriver.UserTable`, sauvé avec l'unité (`CsrVolant`, `CsrVolantBalise`, `CsrVolantPV`). Un postfix sur `Labor.Start` (hôte) relit le marqueur pendant 15 s après le chargement, et le volant reprend son vol (`Ennemis : N volant(s) rechargé(s).`). Sans le plugin, ces clés sont ignorées et l'unité est un Corruptron à pied.
- **Alerte** : à la première vague avec des volants de la session, « Des créatures volantes approchent ! Abritez vos Bricktrons sous des toits. » (anglais selon la langue du jeu), par `GameSignals.OnAutoFadeDialog`.
- **Journal** : `Patch OK : Ennemis.RaidPresets / Vol / Reaction / Mort / Reprise` ; `Ennemis : vague 6, 3 volant(s) sur 12 unités (orage ×1,5)` ; toutes les 60 s s'il y a eu des coups, `Ennemis : N volant(s) en vol, M coup(s) de griffe en 60 s.`
- **Réglages** (F1, section `Ennemis`) : `Volants`, `PremiereVague`, `PartVolants`, `CoutVolant`, `VitesseVol`, `AltitudeVol`, `RayonCible`, `DegatsBlocs`, `BonusOrage`, `MaxVolants`, `PVVolants`. Avec `Volants` = faux, `CsrEnnemisVolants` rend 0 et les vagues sont celles du jeu.
- **Multijoueur** : tout tourne sur l'hôte, sans message réseau en V1 (le n° 9434 reste réservé). Les invités voient la position répliquée par le transform réseau du Corruptron.
- Outils et dépôt : Ennemis est ajouté à `versions_mods.py`, `Verifier-Depot.py`, `Generer-Versions.py`, `Generer-Icones.py` (fonction `ennemis()`), `Construire-Paquets.ps1` et `Generer-Superpositions.py`. Ce dernier a une nouvelle liste `HORS_WORK` (Agriculture, Ennemis) et compare à l'original les fichiers que seuls ces mods touchent. Ennemis figure aussi dans les workflows `publier.yml` (tag `ennemis-v…`, `NEXUS_FILE_ID_ENNEMIS`) et `etiquettes.yml` (« mod: Ennemis »), dans les modèles de ticket, les README et `publication/`.
- **Relecture** (code-reviewer) :
  - la Labor d'une unité neuve n'est plus coupée à l'enregistrement, avant son `Start`. `Volant.Tick` la coupe à partir de la 2e image, ou `Labor.Start` si elle démarre après ;
  - la Labor est toujours rendue quand un volant quitte le registre (objet désactivé ou recyclé, passage en invité), pour qu'un Corruptron recyclé par la réserve ne reste pas sans IA ;
  - le marqueur de sauvegarde n'est écrit que si l'unité est vraiment devenue un volant ;
  - les PV max réduits sont réimposés chaque seconde, au cas où `set_CharacterLevel` les recalcule après une reprise ;
  - en Conquête, le volant reçoit `OriginalSpawnCrystal` comme les Corruptrons de `Raid.SpawnAt` ;
  - un avertissement unique est écrit si `CsrVoltron` reçoit une unité illisible ;
  - garde sur le cristal en croisière ;
  - la description de `CoutVolant` cite les deux barèmes (Invasion : Corruptron 5, Biftron 20 ; Conquête : 3 et 12).
- **À observer en jeu** : vague 4 d'Invasion, des volants au-dessus des murs ; un Bricktron dehors attaqué en piqué, un Bricktron sous un toit ignoré ; archers qui les abattent ; volants posés sur le sommet du château ; sauvegarde puis rechargement en pleine vague ; vue d'un invité. Il faut surveiller la fluidité chez l'invité, l'animation figée en vol et la réaction des archers à une unité dont la Labor est coupée.
- Limites de la V1 :
  - aucune apparence propre : c'est un Corruptron qui vole, figé dans sa dernière pose, sans corps de Minitron ni particules ;
  - le nom « Voltron » n'est pas affiché ;
  - pas de contrôle de l'eau pour se poser ;
  - l'alerte ne s'affiche que chez l'hôte.

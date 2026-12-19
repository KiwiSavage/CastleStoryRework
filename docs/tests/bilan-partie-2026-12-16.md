# Bilan de la partie du 16/12/2026 (22:26 à 23:20)

Analyse en lecture seule, sans retour de l'utilisateur. Sources (copies locales, hors dépôt) :
- `work/Castle Story/BepInEx/csr_debug/partie-2026-12-16.log` (copie de `LogOutput.log`, 1508 lignes) ;
- `work/Castle Story/BepInEx/CastleStoryRework_freezes.csv` (session 22:26:25, lignes 26516 à 26877) ;
- `work/Castle Story/Castle Story_Data/output_log.txt` (journal Unity). `BepInEx.cfg` a `WriteUnityLog = false` :
  les exceptions Unity **ne figurent pas** dans `LogOutput.log`, seulement dans ce fichier.

Déroulé : invasion (partie existante avec un kit de mage) de 22:27 à 22:32 environ, puis conquête contre le Rival de
22:38 à 23:19, sauvegarde à 23:19:57, puis fermeture du jeu.

## 1. Versions chargées

| Plugin | Version chargée | Plugin.cs actuel | Remarque |
|---|---|---|---|
| IA | 0.41.2 | 0.41.2 | OK |
| Agriculture | 0.1.0 | 0.1.0 | OK |
| Diag | 0.14.1 | 0.14.1 | OK |
| Ennemis | 0.1.0 | 0.1.0 | OK |
| Logistique | 0.1.2 | 0.1.2 | OK |
| Magique | 0.2.0 | 0.2.0 | OK |
| Météo | 0.1.0 | 0.1.0 | OK |
| Perf | 0.9.2 | 0.9.2 | OK |
| Rival | 0.1.0 | 0.1.0 | OK |
| ConfigManager | 19.1 | - | OK |
| Garderobe | non chargé | 0.1.0 | DLL installée le 18/12 à 14:08, après la partie |

Depuis le début de la partie, seules les sources de Garderobe ont changé (aucun commit sur les autres mods depuis le
16/12 19:00). Les DLL testées correspondent donc aux sources actuelles des neuf autres plugins.

## 2. Patchs

- **C#** : 144 lignes « Patch OK », aucun « ECHEC ». Agriculture (7 patchs), Ennemis (5), Rival (Cerveau) sont présents.
- **Lua, appliqués en partie** : language.csv (Logistique 5/6, Magique 4/7), PieMenu_Buttons (3/4, 2/3), PieMenu_Menus
  (9/12, 5/8), GameMenu.lua (IA 1/10, Magique 3/5), Meta_Operable 2/3, Meta_Recipe 1/2, Meta_Structure (4/6, 4/6).
  Quatre fichiers sont signalés « déjà appliqué sur le disque » : `work/` contient encore d'anciens patchs disque, et
  les directives `@DEJA` expliquent probablement les blocs sautés. À confirmer avec
  `python outils\Generer-Superpositions.py` (comparaison avec `work/`). Rien n'indique un manque en jeu.
- Conformes aux protocoles : Rival serverside 9/9, Raid.lua 2/2 ; Ennemis invasion.lua 2/2.

## 3. Exceptions et erreurs

### 3.1 KeyNotFoundException à la forge (gravité haute)
`output_log.txt`, lignes 5678 à 5929 : 11 occurrences pendant la conquête (vers les lignes 1382 à 1404 du journal
BepInEx), absentes de `LogOutput.log`.
```
KeyNotFoundException: The given key was not present in the dictionary.
  Dictionary<AssetKey, Func<RecipeDisplay, GameObject>>.get_Item
  RecipeDisplay.DisplayOf <- RecipeDisplay.DisplayObject <- ShowRecipe <- FromStation
  <- Forge.OnInventoryChanged / Forge.OnQueueChanged
  <- Recepteur.ProcessInventoryChanged / Recepteur.FixedUpdate, CraftingState.Update
```
Cause probable : les trousses d'outils de Logistique (`mods/Logistique/OutilsAmeliores.cs`, recettes Lua 102/103,
clés `CsrTrousseFer` / `CsrTrousseRenforcee`) n'ont pas d'affichage dans le dictionnaire de `RecipeDisplay` de la
forge. L'exception interrompt le `FixedUpdate` du récepteur et les gestionnaires de la forge : la file de fabrication
et l'affichage de la forge peuvent se figer.

### 3.2 Erreur Lua « attempt to index a nil value » (gravité basse)
Journal, lignes 1506-1507 ; `output_log.txt`, lignes 8626-8634. Elle survient **pendant la fermeture du jeu**, dans
cet ordre :
1. sauvegarde, freeze de 180 ms, « Worcester a déchargé » ;
2. 5 NullReferenceException `TransformConstraint.Constrain/OnEnable <- CompassDispenser.CreateSoloCompass <-
   CompassDriverBricktron.KillCompass <- OnBricktronRemoved <- Bricktron.OnExitCreation <- Labor.OnDestroy` ;
3. `ScriptRuntimeException` (pile `Processor.ExecIndex`, sans nom de fichier Lua) ;
4. « Unloading 0 Unused Serialized files », « [Météo] arrêt (plugin détruit) » ;
5. NRE `FactorylessImprint.UnregisterId/OnDestroy`, puis déchargement de 20566 assets.

C'est le démontage de l'application, probablement le comportement d'origine. Le script fautif n'est pas identifiable :
les 8 cadres de pile notés par Diag sont tous internes à MoonSharp/MonoMod. Tous les appels `Csr…` des
`remplacements.txt` sont protégés par `~= nil`. Le Rival appelle `CsrRivalSauver` à la sauvegarde, mais l'erreur arrive
après celle-ci. Aucun lien avec un mod n'est établi. C'est la seule erreur Lua de la session.

### 3.3 Autres (bruit, probablement d'origine)
- NRE `NetworkLobbyPlayer.OnSceneLoaded` à chaque chargement de scène (`output_log.txt`, lignes 688, 1842, 2565) : UNet.
- 354 avertissements « script manquant » (StorageLocator, Construction, Harvest…) : préfabs du jeu.

## 4. Freezes

- Chargements : 1,8 à 2,8 s (`LuaMenu.LoadMenuTable` environ 2,2 s ; interfaces invasion/sandbox/conquest 1,8 à 2 s ;
  `LoadGameObjects` 1437 ms). Mêmes valeurs qu'avant.
- En conquête (22:38 à 23:19) : peu de freezes, de 150 à 940 ms. Ceux de plus de 800 ms ont tous un GC (+1).
  `Menu_TaskList.lua:1312` : 785 ms à 23:01:46. Mémoire de 2,7 à 3,6 Go.
- **Sauvegarde à 23:19:57 : 1720 ms, dont `GetJsonGameState` 1528 ms.** C'est la valeur de référence : depuis des
  semaines, la première sauvegarde complète (WriteAsNew) d'une session coûte de 1,2 à 2,5 s, et les suivantes de 56 à
  250 ms. **Ce n'est pas une régression d'un mod.** Le seul prefix de mod sur cette méthode
  (`MeteoEffets.SauvegardePrefix`) ne fait rien quand le ralentissement est à 0, et le temps était « Clair » (ligne 1383).

## 5. Validation des protocoles

### Rival (`docs/tests/protocole-rival.md`, fiche `docs/design/rival.md`)
| Critère | Verdict | Preuve |
|---|---|---|
| 0. Chargement, patchs | OK | ligne 264 « Patch OK : Rival.Cerveau », serverside 9/9, Raid.lua 2/2 |
| Départ (ouvriers, soldats, délai) | OK | « 4 ouvriers, 2 chevaliers, 2 archers ; première attaque dans 15 min 00 s » |
| 1. Base construite et vérifiée | **Échec** | ligne 773 : « base vérifiée, 0/360 blocs lus à leur place : réparation coupée » (ligne interdite par le protocole) |
| 1b. Unités rivales libres de sortir | **Échec probable** | [Arrêts] chemins bloqués autour de la base (507,133,640) : x 510-515, y 132, z 638-645, lignes 786, 870, 1196, 1244, 1282, 1318, 1396, 1421, 1442, 1486 |
| Alerte 30 s avant une attaque | OK | lignes 1017, 1221, 1392 |
| Attaques lancées | OK | n° 1, 2, 3 aux lignes 1029, 1227, 1400 (7 chevaliers, 4 archers) |
| Attaques qui atteignent le joueur | Non vérifiable | population stable (11 chevaliers, 8 archers) après trois attaques : elles n'arrivent peut-être pas. À confirmer par l'utilisateur |
| Budget | OK (à surveiller) | plafonné à 75, puis 51 (ligne 1479) |
| Nom de la faction | **Échec (mineur)** | « faction Faction (uid 4) » : couleur non résolue |
| Attaques corrompues | Non observé | « 0 cristal(aux) corrompu(s) gardé(s) sur 0 », puis « attaques corrompues coupées » |
| Sauvegarde / rechargement | Non observé | sauvegarde faite, aucun rechargement |
| Victoire / défaite | Non observé | - |
| Réglage d'origine (Actif = false) | Non observé | - |

### Ennemis (`docs/tests/protocole-ennemis.md`)
| Critère | Verdict | Preuve |
|---|---|---|
| Chargement, patchs | OK | lignes 143-147, invasion.lua 2/2 |
| Vagues avec volants, Voltron, bilan | Non observé | aucune ligne « vague N, n volant(s) » : l'invasion a duré environ 5 minutes |
| Réglage d'origine | Non observé | - |

### Agriculture (`docs/design/agriculture.md`)
| Critère | Verdict | Preuve |
|---|---|---|
| Chargement, plan CsrChamp | OK | lignes 64-70, 283, 286 |
| Champ posé, semis, récolte, resemis, sauvegarde | Non observé | aucune ligne de champ en jeu |

### Mage bâtisseur (Magique, `docs/design/mage-batisseur.md`)
| Critère | Verdict | Preuve |
|---|---|---|
| Kit chargé avec la partie | OK | CsrCape / CsrChapeau présents, clic de Ploug sur CsrChapeau |
| Commande du kit à l'atelier détectée | **Échec** | ligne 827 : « [Mage] kit : commande d'atelier non lue (System.MonoType : Brix.Lua.LuaCrafting+LuaRecipe) » |
| Recette 101 publiée | OK (bruit) | republiée à chaque chargement |
| Portail | Non vérifiable | 1 portail et 1 entrée : voyage impossible |

### Outils améliorés (Logistique, `docs/design/outils-ameliores.md`)
| Critère | Verdict | Preuve |
|---|---|---|
| Recettes enregistrées (identifiants stables) | OK | identifiants 245 / 240 (formule `Fabrique.IdRecetteStable`) |
| Affichage de la recette à la forge | **Échec probable** | KeyNotFoundException `RecipeDisplay.DisplayOf` (§ 3.1) |
| Trousse fabriquée, équipée, effet sur le travail | Non vérifiable | aucune ligne `[Outils]` de fabrication ni d'équipement |
| Fiche à jour | **Échec (doc)** | l'écart 10 de la fiche annonce 11020 / 11030, le journal montre 245 / 240 |

### Brouette (Logistique, `docs/design/brouette-menu.md`)
| Critère | Verdict | Preuve |
|---|---|---|
| Utilisation et déchargement | OK | nombreux déchargements, Habs décharge 40 objets en 257 s (ligne 1349) |
| Accès aux palettes | **Anomalie** | « Palette (xx) retenu inaccessible avec une brouette pendant 300 s (escalier avant la première marche) » répété autour de 474,135,384 |
| Ralentissement en poussant | Non appliqué | « vitesse en poussant X au lieu de X (100 %) » : réglage à 100 % ou sans effet, à vérifier dans F1 |
| Stockage plein | Info | « aucun stockage avec de la place » (ligne 1360) |
| Échelle | OK | échelle reliée (ligne 478) |

### Rails et wagons (`docs/design/rails-wagons.md`)
Non observé : aucun rail ni wagon dans le journal.

### IA 0.41.1 / 0.41.2 (`docs/tests/` 0.41.1-b)
Chargement et patchs OK. Les diagnostics [Arrêts] et [Bloqués] fonctionnent. Les seuls bloqués qui reviennent sont ceux
de la base du Rival (voir plus haut). Les autres critères ne sont pas vérifiables sans retour de l'utilisateur.

## 6. Corrections proposées (pour le développeur)

### Gravité haute
1. **Forge et trousses** (`mods/Logistique/OutilsAmeliores.cs`) : enregistrer un affichage pour `CsrTrousseFer` et
   `CsrTrousseRenforcee` dans le dictionnaire de `RecipeDisplay` (en clonant celui de la sacoche ou d'un outil), ou
   ajouter un prefix sur `RecipeDisplay.DisplayOf` qui renvoie l'affichage d'un objet existant quand la clé manque.
   La classe n'est pas dans `notes/decompiled/` : la décompiler d'abord. À journaliser : une ligne `[Outils]` à
   l'enregistrement de l'affichage, à la fabrication et à l'équipement d'une trousse.
2. **Base du Rival à 0/360** (`mods/Rival/RivalBase.cs`) : `Sante()` lit `Voxel.IsBlock` (dictionnaire
   `BlockEngine._blocks`), alors que `Poser` crée un plan à `p.ToVector3()` puis `MorphToObject`. Hypothèses : décalage
   d'un demi-bloc ou d'une case entre la position du plan et la case lue, ou vérification faite avant l'enregistrement
   des blocs. À journaliser : pour les 3 premiers blocs, la case visée, la position réelle de l'objet créé et la
   réponse de `IsBlock` sur la case et ses 6 voisines. Vérifier aussi que les murs ne ferment pas la sortie
   (bloqués 510-515, 132, 638-645).

### Gravité moyenne
3. **Commande du kit de mage** (`mods/Magique/MageBatisseur.cs`, `AjoutPrefix`, vers les lignes 388-412) :
   `__1[0]` est une userdata statique (son objet est un `System.Type`, `LuaCrafting+LuaRecipe`) et non la recette.
   Lire l'argument suivant, ou prendre l'objet de la userdata seulement s'il n'est pas un `Type`.
4. **Brouette et escalier** (Logistique) : palette retenue inaccessible pendant 300 s à répétition. Après un échec,
   choisir une autre palette ou faire porter à la main plus tôt.

### Gravité basse
5. Nom de couleur « Faction » dans les lignes du Rival (`Cerveau.NomCouleur`).
6. Pile des erreurs Lua inutile (`mods/Diag/LuaErreurs.cs`) : filtrer tout `MoonSharp.Interpreter.*` et `MonoMod.*`,
   et ajouter la position Lua (`InterpreterException.DecoratedMessage` ou `CallStack`).
7. Diagnostic `[Portail]` trop bavard (Magique) : il journalise des ordres sans lien (archers, roue de la brouette
   « AddMoveToGoal hôte »). Le limiter aux Bricktrons concernés par un portail.
8. Mettre à jour la fiche `docs/design/outils-ameliores.md` (identifiants 245/240).
9. Conseiller `WriteUnityLog = true` dans `BepInEx.cfg` pendant les tests, ou demander `output_log.txt` à chaque
   rapport : sans lui, l'exception de la forge serait passée inaperçue.
10. Erreurs à la fermeture (§ 3.2) : probablement d'origine, à ignorer sauf si elles apparaissent aussi en cours de partie.

## 7. Questions à poser à l'utilisateur
- La base du Rival était-elle construite et visible ? Ses soldats sortaient-ils, ou restaient-ils coincés derrière ses murs ?
- Les attaques du Rival sont-elles arrivées jusqu'à votre château ?
- Avez-vous fabriqué une trousse d'outils ? La forge s'affichait-elle correctement, et sa file avançait-elle ?
- Avez-vous commandé un kit de mage à l'atelier ?
- La brouette restait-elle bloquée devant un escalier ?

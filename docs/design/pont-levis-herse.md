# Pont-levis et herse

Plugin : **Logistique** (même cycle que `brouette-menu.md`). Nouvelles clés : plans `Blueprints.CsrPontLevis`,
`Blueprints.CsrHerse`, objets `ObjetsDynamiques.CsrPontLevis`, `ObjetsDynamiques.CsrHerse`, tag de roue
« CsrPassage ». Le futur mod Ennemis s'appuiera sur ces deux objets (ROADMAP « Prochaine mise à jour »).

## Problème / objectif joueur
Le château se défend surtout par ses murs ; la seule ouverture contrôlable est la porte, que les Corruptrons cassent ou
franchissent. Le joueur veut le geste classique du château fort : **couper l'accès** au moment de l'attaque et le
rouvrir ensuite, sans démolir ni reconstruire. Avant : on bouche l'entrée avec des blocs puis on les démolit.
Après : un fossé + un pont-levis qu'on relève, une herse qu'on baisse, d'un clic dans la roue ; les Bricktrons
recalculent leurs trajets, les ennemis doivent attaquer la herse ou faire le tour.

## Comportement d'origine (sources)
- **Portes du jeu** : `Brix.Legacy.Porte` (non décompilé ; méthodes listées dans
  `notes/map/Assembly-CSharp-firstpass.tsv:30599-30631`) : `locked`, `IsOpen/IsClosed/IsMoving`, `IsWalkable`,
  `CanSearchThrough`, `CanPassThrough`, `GetNiveauxAt`, `AutomateDoor`, `ForceOpen/ForceClose`, `CloseWhenFree`,
  `IsSomeoneUsingTheDoor`, `OnDommage`, état réseau `Network_doorState` / `Network_locked`. Verrou par la roue :
  `MENU Door` (`PieMenu_Menus.txt:171-174, 284-295`, boutons `PieMenu_Buttons.txt:14-22`, `Toggle_DoorLock`,
  `UNetContextualCmd.CmdLockDoor`, tsv:25933/25964). Plans `Blueprints.Door/HeavyDoor/ShakyDoor`
  (`notes/decompiled/firstpass-full/Brix.External.Factories/Blueprints.cs:121,167,169`), groupe 4 de
  `Meta_Structure.lua:19-21`.
- **Ennemis devant une porte** : `Brix.Game.AI.Nodes.AttackInfo.PassThroughDoor/IsClosedDoor/OpenDoor`
  (tsv:16995-16997).
- **Pont-levis inachevé du studio** : `notes/decompiled/firstpass-full/Brix.Game.Components/DrawBridge.cs` :
  `DrawBridge : Volume`, états `Down/Up/GoingUp/GoingDown`, rotation vers `modelUp`/`modelDown` à 10°/s
  (`UpdateRotation`, l.44-70), désinscription/réinscription du volume à chaque changement (`UpdateVolume`, l.72-83),
  rien de sérialisé. Assets déclarés `ObjetsDynamiques.DrawBridge` et `ObjetsDynamiques.MagicBridge`
  (`Brix.External.Factories/ObjetsDynamiques.cs:23,25`) ; existence du prefab en v1.8.8 inconnue.
- **Surface praticable par volume** : `TestPathfinding` ajoute les cases `VPropertyMask.walkable` d'un volume inscrit à
  `WalkableVolumeVoxels` et les marque sales (`Brix.Pathfinding.Test/TestPathfinding.cs:429-449`), puis crée des nœuds
  à la hauteur donnée par `PassThrough.GetNiveauxAt` (`:660-809`). `MagicBridge` (tsv:21052-21069) utilise ce mécanisme
  pour un pont au-dessus du vide. Les obstacles passent par `VProperty.obstacle` et `PassThrough.CanPassThrough/
  CanSearchThrough` (`SearchPathRequest.cs:591`, `DestinationRepathSearch.cs:68`).
- **Écriture de blocs** : `Brix.Engine.Voxel` ne fait que lire ; pas d'API simple pour poser/retirer des blocs.
- **Liens du plugin** : `mods/AI/LiensChemin.cs` n'ajoute que des branches (ne retire rien) ; utilisé par le portail
  (ordre 10) et l'échelle (ordre 20).

## Comportement visé
### Pont-levis
- Structure posée au bord d'un fossé : une **base** de 1 x 3 cases (côté château) et un **tablier** de 3 de large sur
  4 de long (V1 : taille fixe, rotation du plan comme les autres structures). Construit par les ouvriers comme une
  porte (plan fantôme, ressources livrées).
- **Abaissé** : le tablier est horizontal ; ses cases forment une surface praticable (volume walkable) : Bricktrons et
  ennemis traversent le fossé.
- **Relevé** : tablier vertical contre la base ; surface retirée, la base devient un obstacle de 3 cases de haut.
- **Manœuvre** : rotation de 90° en 9 s (10°/s, valeur du studio) ; pendant la manœuvre le tablier n'est pas praticable.
- **Relever avec quelqu'un dessus** : ordre mémorisé ; le pont attend que ses propres Bricktrons soient descendus
  (comme `CloseWhenFree`), au plus 10 s ; les ennemis présents ne retardent pas la manœuvre et tombent dans le fossé.
- Démolition, destruction : le tablier disparaît avec la base ; surface retirée.

### Herse
- Clone de la porte lourde (`HeavyDoor`, composant `Porte`) : même emprise, mêmes règles de chemin, même attaque par
  les ennemis ; apparence grille de bois et fer ; animation **verticale** (la grille glisse vers le haut) au lieu de la
  rotation des battants.
- **Levée** : passage libre pour tous (porte forcée ouverte, sans fermeture automatique).
- **Baissée** : verrouillée pour tous, y compris les Bricktrons du joueur ; les ennemis l'attaquent comme une porte
  fermée (`AttackInfo.IsClosedDoor`). Solidité : 1,5 fois celle de `HeavyDoor` (question ouverte).
- Baisser avec un Bricktron dessous : attendre qu'il soit passé (`IsSomeoneUsingTheDoor`), au plus 5 s, puis baisser.

### Commande (les deux)
- Roue du clic droit sur l'objet (tag « CsrPassage ») : bascule « Lever » / « Abaisser » (pont) et « Lever la herse » /
  « Baisser la herse », modèle `MENU Door`. Pas d'ouvrier nécessaire en V1 (mécanisme comme le verrou de porte).
- Raccourci : aucun en V1. Levier, déclenchement automatique à l'approche des ennemis : V2.
- Plusieurs objets sélectionnés : ordre appliqué à chacun.

## Points techniques (pour le développeur)
1. **Diagnostic d'abord** (journal, une ligne par élément) : présence des prefabs `ObjetsDynamiques.DrawBridge` et
   `MagicBridge` ; décompiler `Brix.Legacy.Porte`, `Volume`/`BaseVolume`, `VolumeRegistry`, `VProperty`,
   `IPassThrough`, `MagicBridge` (seulement dans `notes/map/`), pour confirmer `GetCases(VPropertyMask.walkable)` et
   `GetNiveauxAt`.
2. **Pont-levis** : plan cloné d'une structure existante (`Factory.AddAsset<CloneTemplate>`, `Fabrique.Retag/
   EnsurePool/FixNetworkId`), objet avec un composant `PontLevisCsr : Volume` (ou implémentation de `IPassThrough`)
   inspiré de `DrawBridge` : cases walkable du tablier seulement à l'état `Down`, `VolumeRegistry` unregister/register
   à chaque changement (les cases sont alors marquées sales par `TestPathfinding`, pas besoin de `LiensChemin`).
   Maillage généré à l'exécution (planches bois de la palette, chaînes/fer des textures existantes), pivot sur la base.
   Plan B si le volume walkable n'est pas réalisable : `LiensChemin.SourceLiens` (ordre 30) reliant les deux rives à
   l'état `Down` + déplacement guidé réutilisant les patchs `SkipWhileClimbing` de `mods/Logistique/EchelleChemin.cs`.
3. **Herse** : clone de `Blueprints.HeavyDoor` et de son objet ; état piloté par `Porte.ForceOpen/ForceClose` et
   `locked` (synchronisés par `Network_doorState/Network_locked`) ; patch postfix de `Porte.AutomateDoor` pour ne pas
   refermer/ouvrir une herse automatiquement ; remplacement des maillages des battants par la grille et animation
   verticale dans un composant `HerseCsr`.
4. **Roue** : boutons et `MENU CsrPassage` dans `Superpositions/remplacements.txt` ; tag par postfix `UISelectable.CheckTag`
   (modèle `mods/Magique/PortailRoue.cs:96-109`) ; commandes/conditions dans `Instructions.commendes/conditions`.
5. **Construction** : groupe 4 (portes) de `Meta_Structure.lua` par superposition ; coûts : pont 12 planches + 4 fer,
   herse 4 planches + 8 fer (question ouverte).

## Réglages (F1, plugin Logistique, section `[Pont-levis et herse]`)
| Clé | Défaut | Jeu d'origine | Plage | Effet |
|---|---|---|---|---|
| `Activer` | true | false | bool | Plans disponibles dans le menu de construction (false : plans cachés, objets existants figés ouverts) |
| `DureeManoeuvre` | 9 | — | 2-30 s | Durée d'un lever/abaisser du pont-levis |
| `AttenteLibre` | 10 | — | 0-30 s | Attente maximale que ses Bricktrons quittent le tablier/la herse (0 = immédiat) |
| `SoliditeHerse` | 150 | — | 50-300 % | Solidité de la herse par rapport à la porte lourde |

## Textes visibles
| Clé | FR | EN |
|---|---|---|
| `##structure_csr_pontlevis` | Pont-levis | Drawbridge |
| `##structure_csr_pontlevis_text` | Franchit un fossé. Se lève depuis la roue pour couper l'accès. | Spans a moat. Raise it from the wheel to cut off access. |
| `##structure_csr_herse` | Herse | Portcullis |
| `##structure_csr_herse_text` | Grille de fer : baissée, personne ne passe. | Iron gate: when lowered, no one passes. |
| `##gamemenu_pont_lever` / `_abaisser` | Lever le pont / Abaisser le pont | Raise / Lower |
| `##gamemenu_herse_lever` / `_baisser` | Lever la herse / Baisser la herse | Raise / Lower |
| message | Seul l'hôte peut manœuvrer ce passage. | Only the host can operate this gate. |

## Multijoueur, sauvegardes, performances
- **Multijoueur** : état décidé par l'hôte. Herse : synchronisée par le réseau de la porte (`Network_doorState`,
  `Network_locked`), invités autorisés comme pour verrouiller une porte (`CmdLockDoor`). Pont-levis : message réseau du
  plugin n° 9437 (id, état, instant de départ) hôte → invités, et invité → hôte pour l'ordre ; tous les joueurs
  doivent avoir le plugin (identifiants dérivés du nom).
- **Sauvegardes** : les objets clonés sont sauvegardés par le jeu. Herse : état verrouillé conservé par `Porte` (à
  vérifier au diagnostic). Pont-levis : `DrawBridge` ne sérialise rien ; V1 = état sauvegardé si la sérialisation du
  composant est possible, sinon pont **abaissé** au chargement (jamais coincé fermé). Sans le plugin, une sauvegarde
  contenant ces objets : objets inconnus ignorés par le jeu (risque à vérifier).
- **Performances** : chaque manœuvre marque une quinzaine de cases sales (recalcul local) ; rotation animée seulement
  pendant la manœuvre ; aucun coût au repos.

## Journal attendu
- `Patch OK : Pont-levis et herse (plans, roue, chemin)` ; au diagnostic `DrawBridge prefab : présent|absent`.
- `Pont-levis <id> : relevé|abaissé (n cases)`, `Herse <id> : baissée|levée`.

## Critères d'acceptation
1. Le menu de construction (groupe des portes) propose « Pont-levis » et « Herse » avec leur coût ; les ouvriers les
   construisent comme une porte.
2. Pont abaissé au-dessus d'un fossé de 4 cases : un Bricktron envoyé de l'autre côté marche sur le tablier.
3. « Lever le pont » : le tablier pivote en environ 9 s ; le même ordre de trajet fait alors faire le tour au Bricktron,
   ou affiche qu'il ne peut pas y aller.
4. Relever avec un Bricktron du joueur sur le tablier : la manœuvre attend qu'il soit descendu (au plus 10 s).
5. Un Corruptron sur le tablier au moment du relevage tombe dans le fossé.
6. Pont relevé : les Corruptrons ne traversent pas le fossé par le pont.
7. Herse baissée : ni Bricktron ni Corruptron ne passe ; les Corruptrons l'attaquent et finissent par la détruire.
8. Herse levée : passage libre, elle ne se referme pas seule.
9. La roue affiche la bascule correcte après chaque ordre (« Lever » quand abaissé, etc.).
10. Sauvegarder pont relevé et herse baissée, recharger : herse toujours baissée ; pont relevé (ou abaissé si la V1 ne
    sauvegarde pas l'état, comportement annoncé dans le changelog).
11. Multijoueur : l'invité voit les manœuvres de l'hôte en même temps (moins de 1 s d'écart).
12. `Activer = false` : les plans disparaissent du menu ; les objets existants restent ouverts et traversables.
13. Journal : lignes `Patch OK` et une ligne par manœuvre, aucune exception.

## Risques
- **Volume walkable maison** : interfaces `Volume`/`IPassThrough` non décompilées ; si l'inscription d'un volume
  personnalisé échoue, repli sur le plan B (LiensChemin + déplacement guidé), plus lourd.
- **Herse = porte modifiée** : `AutomateDoor` et l'IA ennemie peuvent ouvrir la porte d'eux-mêmes ; à neutraliser.
- Le tablier relevé doit bloquer les **projectiles**/la vue ? Non traité en V1.
- Ennemis qui tombent : dégâts de chute du jeu, pas de règle ajoutée.

## Questions ouvertes pour l'utilisateur
1. **Faut-il un Bricktron au treuil pour manœuvrer ?** Recommandation : non en V1 (ordre instantané comme le verrou de
   porte, lisible) ; option F1 « Manœuvre par un ouvrier » en V2.
2. **Relever avec ses propres Bricktrons dessus : attendre ou les faire tomber ?** Recommandation : attendre au plus
   10 s puis relever ; les ennemis, eux, tombent.
3. **Taille du pont-levis : fixe ou réglable ?** Recommandation : fixe en V1 (3 x 4), longueurs 2 à 6 en V2.
4. **La herse baissée bloque-t-elle aussi vos Bricktrons ?** Recommandation : oui (c'est la différence avec la porte
   verrouillée du jeu qui laisse passer les siens) ; sinon elle ferait doublon.
5. **Coûts et solidité ?** Recommandation : pont 12 planches + 4 fer ; herse 4 planches + 8 fer, solidité 150 % de la
   porte lourde.
6. **Fermeture automatique à l'arrivée des ennemis ?** Recommandation : V2, réglage F1 désactivé par défaut, à lier au
   mod Ennemis.
7. **État du pont perdu au chargement si la sérialisation échoue : abaissé ou relevé ?** Recommandation : abaissé
   (aucun risque de Bricktrons coincés) ; sauvegarde fiable via un point d'extension « sauvegarde annexe » commun avec
   la brouette.
8. **Son de manœuvre ?** Recommandation : réutiliser un son de porte ou de chaîne du jeu, rien de nouveau.

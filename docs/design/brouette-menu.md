# Brouette : ordres de la roue (« Attendre qu'elle soit pleine », « Laisser ici », « Vider »)

Plugin : **Logistique** (première modification du cycle : incrémenter `Version`, entrée en tête de `docs/CHANGELOG.md`
et de `publication/CHANGELOG.md`). Clés conservées : `ObjetsDynamiques.CsrBrouette…`, plan `Blueprints.CsrBrouette`,
tag de roue « Brouette ». À réaliser **en premier** des trois fiches Logistique (petite, sans nouvel objet).

## Problème / objectif joueur
Aujourd'hui la brouette se gère seule : elle part au stockage quand elle atteint le seuil (`SeuilVidage`, 12) **ou** après
20 s sans nouveau dépôt, puis revient à sa place ou à l'abri. Le joueur ne peut que la « Déplacer ». Trois frustrations :
- une brouette posée près d'un chantier de minage part vider avec 3 blocs, ce qui fait des allers-retours inutiles ;
- le joueur veut parfois vider **tout de suite** (il a besoin des pierres au stockage pour un chantier) ;
- après un « Déplacer », la brouette revient à l'abri au bout d'une minute : le joueur veut qu'elle **reste là**.

Objectif : trois ordres simples sur l'objet, dans la roue qu'il connaît déjà, avec un état lisible (le libellé de la
bascule dit ce que fait la brouette). Le contrôle reste indirect : on règle la brouette, les ouvriers exécutent.

## Comportement d'origine (sources)
- **Jeu d'origine** : pas de brouette. La palette (`Blueprints.Pallet`) est un stockage fixe ; sa roue offre les
  exclusions de ressources (`StockpileAcceptNone/All`, `StockpileExclusivityHub`).
- **Roue déjà en place (Logistique)** : `mods/Logistique/Superpositions/remplacements.txt` ajoute le bouton
  `BrouetteDeplacer` (Effect `Event_CsrBrouette_Deplacer`, icône `_Bricktron_MoveTo`) et le `MENU BrouetteAnywhere`
  (Déplacer, accepter rien/tout, exclusions, 4 `Hole`) atteint par `Else: Brouette / If: Condition_ActorIsMine` depuis
  `MENU Game` (brouette sélectionnée, `work/Castle Story/Info/Lua/…/PieMenu_Menus.txt:19-22`) et la branche Hover
  (Bricktrons survolant la brouette, `:102-105`). Tag « Brouette » posé par `Brouette.SetMenuTag`
  (`mods/Logistique/Brouette.cs:640-656`).
- **Modèle de bascule du jeu** : la porte : `MENU Door` avec `If: Condition_DoorLocked` → `UnlockDoor`, `Else` →
  `LockDoor` (`PieMenu_Menus.txt:284-295`, boutons `PieMenu_Buttons.txt:14-22`, Effect `Toggle_DoorLock`).
- **Vidage automatique** (hôte) : `Brouette.cs:1150-1320`. `BesoinVidage` (`:1166-1169`) =
  `n > 0 && (now - lastUse > VidageDelaiDepot (20 s) || Plein(b, n))` ; `Plein` (`:800-806`) = `SeuilVidage` ou
  `IsFull` ; `TenterVidage` (`:1196-1209`) choisit un ouvrier (`OuvrierLibre`, `:1182`) et un stockage
  (`StockagePour`, `Knowledge.ClosestStorageWithRoomFor`, `:1211-1265`) ; `Vider` (`:1301+`) enchaîne
  `VaVider → Vidage → Dechargement`. Appelé depuis `TickBarrows` (`:2040-2042`) quand l'état est `Posee`.
- **Retour** : `TryReturn` (`:1021-1050`) ramène la brouette à `homePos` ou à l'abri après 1 min, par un ouvrier de
  passage. `Deplacer` (`:2076-2348`) fixe une nouvelle place (picker, `Arm` hôte seulement `:2147-2154`).
- **Sauvegarde** : tous les champs de `BrouetteObjet` (`:2743+`) sont `[NonSerialized]` ; seul le contenu (comme une
  palette) est sauvegardé. Retour joueur à surveiller (`docs/CHANGELOG.md`, Logistique 0.1.1) : « brouette rechargée
  pleine avec une sauvegarde ».

## Comportement visé
Trois boutons ajoutés au `MENU BrouetteAnywhere`, juste après « Déplacer » (à la place de 3 des 4 `Hole`).

1. **Bascule « Attendre qu'elle soit pleine » / « Vider dès que possible »** (un seul emplacement, libellé selon
   l'état, modèle `MENU Door`) :
   - mode **Attendre pleine** : la règle des 20 s est ignorée pour cette brouette ; elle ne part vider que quand
     `Plein(b, n)` est vrai (seuil `SeuilVidage`, ou vraiment pleine si `SeuilVidage = 0`).
   - mode **Normal** (défaut) : comportement actuel (seuil ou 20 s).
   - Cas limite : basculer en « Normal » une brouette qui attend depuis plus de 20 s déclenche le vidage au tick suivant.
   - Cas limite : la brouette est en route (`Poussee`, `VaVider`…) : le mode change, le trajet en cours n'est pas
     interrompu.
2. **« Vider »** : ordre immédiat. Si la brouette contient au moins 1 objet et est `Posee`/`Libre`, lancer
   le vidage sans attendre le seuil (drapeau `viderForce`, lu au tick suivant par `TenterVidage`) (ouvrier : celui de la brouette s'il est libre, sinon `OuvrierLibre`).
   - Vide : rien ne se passe, message court « La brouette est vide. ».
   - Aucun stockage avec de la place : message « Aucun stockage n'a de place. » (la logique `SansPlace` existante
     reprend ensuite).
   - Déjà en cours de vidage : ignoré.
   - Après le vidage, la brouette revient à sa place comme aujourd'hui ; le mode n'est pas modifié.
3. **« Laisser ici »** : la brouette garde sa position actuelle comme nouvelle place (`homePos = position`,
   `hasHomePos = true`) ; `TryReturn` la ramène désormais ici, plus à l'abri. Si un ouvrier la pousse, il la pose sur
   place (`Park`/`PoserPres`) et est libéré (`Free`). Différence avec « Déplacer » : aucun choix d'endroit, aucun
   trajet.
   - **Pendant un vidage** (en route vers le stockage, garée au stockage, déchargement) : le vidage n'est pas
     interrompu (l'ouvrier pourrait garder un objet en main et le vidage repartirait 20 s plus tard). Seul le point de
     retour change ; le vidage se termine, puis la brouette revient à la place choisie. Journal : « point de retour
     changé, vidage en cours terminé d'abord ».

- L'ordre vise **la brouette** (`Instructions.objet`, sinon les brouettes parmi les sujets, comme
  `Deplacer.FromMenu`, `Brouette.cs:2127-2145`), jamais les Bricktrons sélectionnés. Les brouettes sélectionnées ne
  comptent que si la brouette visée fait partie de la sélection (ou si l'objet visé n'est pas une brouette).
- Sélection multiple de brouettes : l'ordre s'applique à chacune (la bascule prend l'état de la première).
- Réglage `OrdresRoue` à false : les trois boutons sont cachés (`Hole`) et le mode Attendre pleine est ignoré.

## Points techniques (pour le développeur)
- **Superpositions** (`mods/Logistique/Superpositions/remplacements.txt`) : boutons `BrouetteAttendre`,
  `BrouetteNormal`, `BrouetteLaisser`, `BrouetteVider` (Effect `Event_CsrBrouette_Attendre` / `_Normal` / `_Laisser` /
  `_Vider`) ; sous-menu `MENU BrouetteMode` avec `If: Condition_CsrBrouette_AttendrePleine` → `BrouetteNormal`,
  `Else` → `BrouetteAttendre`, inséré dans `BrouetteAnywhere`. Vérifier avec `python outils\Generer-Superpositions.py`.
- **Commandes et condition** : enregistrées dans `Brix.Legacy.Instructions.commendes` et `Instructions.conditions`
  (`Func<object>`), au même endroit que `Event_CsrBrouette_Deplacer` (`Brouette.cs:2116-2124`, attendre que
  `Event_Stockpile_Exclude_OrangeCrystal` existe), modèle `mods/Magique/PortailRoue.cs:113-164`.
- **État** : nouveau champ `[NonSerialized] public bool attendrePleine` dans `BrouetteObjet`, initialisé depuis le
  réglage `AttendrePleineParDefaut`. `BesoinVidage` : `n > 0 && (Plein(b, n) || (!b.attendrePleine && now - lastUse > 20 s))`.
- **Textes** : clés `##gamemenu_brouette_*` FR/EN dans `language.csv` par superposition (comme « Déplacer ») ; messages
  courts via le mécanisme de notification déjà utilisé par l'invité pour « Déplacer ».
- **Multijoueur** : les commandes s'exécutent sur la machine qui clique ; ne rien faire chez l'invité (`IsGuest`,
  `:1016`) sauf afficher « Seul l'hôte peut donner cet ordre à la brouette. » (même règle que `Arm`).

## Réglages (F1, plugin Logistique, section `[Brouette]`)
| Clé | Défaut | Jeu d'origine | Plage | Effet |
|---|---|---|---|---|
| `OrdresRoue` | true | false | bool | Affiche les trois ordres dans la roue de la brouette |
| `AttendrePleineParDefaut` | false | false | bool | Mode des brouettes au chargement et à la construction |
| `SeuilVidage` (existant) | 12 | — | 0-64 | Inchangé ; définit « pleine » en mode Attendre |

(« Jeu d'origine » n'a pas de brouette : la valeur d'origine est celle qui rétablit le comportement Logistique actuel.)

## Textes visibles
| Clé | FR | EN |
|---|---|---|
| `##gamemenu_brouette_attendre` | Attendre qu'elle soit pleine | Wait until full |
| `##gamemenu_brouette_attendre_text` | La brouette ne part vider que lorsqu'elle est pleine. | The wheelbarrow is only emptied once full. |
| `##gamemenu_brouette_normal` | Vider dès que possible | Empty when idle |
| `##gamemenu_brouette_normal_text` | La brouette part vider quand elle est pleine ou après 20 s sans dépôt. | The wheelbarrow is emptied when full or after 20 s without a new load. |
| `##gamemenu_brouette_laisser` | Laisser ici | Leave here |
| `##gamemenu_brouette_laisser_text` | La brouette reste à cet endroit et y revient après chaque trajet. | The wheelbarrow stays here and returns here after each trip. |
| `##gamemenu_brouette_vider` | Vider | Empty |
| `##gamemenu_brouette_vider_text` | Un ouvrier emmène tout de suite la brouette au stockage. | A worker takes the wheelbarrow to storage right away. |
| messages | La brouette est vide. / Aucun stockage n'a de place. / Seul l'hôte peut donner cet ordre à la brouette. | The wheelbarrow is empty. / No storage has room. / Only the host can give this order to the wheelbarrow. |

Les messages sont affichés dans la langue du jeu (`I2.Loc.LocalizationManager.CurrentLanguage`), en bandeau à y = 88
(sous ceux de Météo et du portail).

## Multijoueur, sauvegardes, performances
- **Multijoueur** : hôte seulement en V1 (les brouettes sont pilotées par l'hôte). V2 : message réseau du plugin
  n° 9439 (invité → hôte : id de brouette + ordre), sur le modèle de `BrouetteNet` (n° 9431). Le n° 9432 est pris par
  Météo ; le 9438 sert à l'annonce de l'invité (poignée de main de `BrouetteNet`, 0.1.2). Table des numéros :
  `docs/DECISIONS.md`, section Météo, point 15.
- **Sauvegardes** : le mode et la place « Laisser ici » ne sont **pas** sauvegardés en V1 (champs `NonSerialized`) :
  au chargement, mode = `AttendrePleineParDefaut`, place = comportement actuel. Aucun changement du format.
- **Performances** : une condition booléenne de plus par brouette et par tick ; négligeable.

## Journal attendu (`LogOutput.log`)
- `Patch OK : UISelectable.CheckTag (ordres de la roue de la brouette enregistrés avant l'ouverture)` au démarrage.
- `Patch OK : Brouette ordres de roue (Attendre, Laisser ici, Vider)` à l'enregistrement des commandes (partie chargée,
  ou première ouverture de la roue d'une brouette).
- Pendant un vidage : `point de retour changé (x,y,z), vidage en cours terminé d'abord`.
- À chaque ordre : `Brouette <id> : mode Attendre pleine` / `mode normal` / `laissée ici (x,y,z)` / `vidage demandé (n objets)`.

## Critères d'acceptation
1. Clic droit sur une brouette (sélectionnée, ou survolée sans rien de sélectionné ; Bricktrons sélectionnés = leur propre roue) : la roue montre
   « Déplacer », « Attendre qu'elle soit pleine », « Laisser ici », « Vider », avec les infobulles FR.
2. Après « Attendre qu'elle soit pleine », la roue de la même brouette affiche « Vider dès que possible ».
3. En mode Attendre, une brouette avec 3 blocs reste posée plus de 60 s sans partir vider.
4. En mode Attendre, elle part vider dès qu'elle atteint `SeuilVidage` (12 par défaut).
5. Repasser en « Vider dès que possible » une brouette chargée et immobile depuis plus de 20 s : un ouvrier vient la
   chercher dans les secondes qui suivent.
6. « Vider » sur une brouette contenant au moins 1 objet : un ouvrier l'emmène au stockage, la vide, puis la ramène.
7. « Vider » sur une brouette vide : message « La brouette est vide. », aucun ouvrier ne bouge.
8. « Laisser ici » loin de l'abri : après un vidage, la brouette revient à cet endroit et non à l'abri.
9. Deux brouettes : changer le mode de l'une ne change pas celui de l'autre.
10. Réglage `OrdresRoue = false` (F1) : seule la roue d'avant (Déplacer, exclusions) est visible.
11. Multijoueur, invité : les ordres affichent « Seul l'hôte peut donner cet ordre à la brouette. » ; aucune erreur.
12. Journal : ligne `Patch OK` présente, une ligne par ordre donné, aucune exception `Brouette`.

## Risques
- La bascule `If:` exige que la condition soit enregistrée avant l'ouverture de la roue : sinon libellé figé (même
  attente que `Event_CsrBrouette_Deplacer`).
- Brouette « Laisser ici » posée sur une case que les ouvriers ne peuvent pas atteindre : `Inaccessible` (`:1274`)
  doit continuer à s'appliquer.
- Le mode perdu au chargement peut surprendre : à documenter dans le changelog joueur.

## Questions ouvertes pour l'utilisateur
1. **Le mode « Attendre pleine » doit-il survivre à une sauvegarde ?** Recommandation : non en V1 (réglage F1 du mode par
   défaut) ; oui en V2 grâce à un point d'extension « sauvegarde annexe » dans l'IA, utile aussi au pont-levis.
2. **« Laisser ici » : place fixe sur l'endroit actuel, ou choix d'un endroit comme « Déplacer » ?** Recommandation :
   endroit actuel, sans picker (c'est la différence avec « Déplacer », qui doit lui aussi fixer la nouvelle place).
3. **« Vider » doit-il aussi faire vider une brouette en cours d'utilisation par un ouvrier qui la remplit ?**
   Recommandation : oui, l'ouvrier finit son dépôt en cours, puis la brouette part.
4. **Afficher l'état dans l'infobulle de la brouette (ex. « Attend d'être pleine », « Place fixe ») ?** Recommandation :
   oui, une ligne ajoutée à l'infobulle existante, faible coût ; pas d'icône flottante.
5. **Les invités peuvent-ils donner ces ordres ?** Recommandation : non en V1 (comme « Déplacer »), message réseau en V2.

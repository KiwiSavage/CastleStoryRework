# Mage bâtisseur : baguette, cape et chapeau pointu

Plugin **Magique**. Fiche d'apparence (character-designer). La mécanique (comment on obtient un mage, ce qu'il fait
voler, coût, portée, priorités) est dans `docs/design/mage-batisseur.md` (game-designer) : cette fiche ne la décide pas
et la cite seulement quand l'apparence en dépend.

Demande de l'utilisateur : « Son apparence devra être un magicien mais avec une baguette magique (sans sacoche) et avec
une cape. »

## Concept
Un Bricktron bâtisseur initié à la magie du cristal bleu, qui construit en faisant voler les ressources d'un geste de
baguette. Pour le joueur : une unité qu'on repère d'un coup d'œil sur un chantier et qui rend visible la magie
« du quotidien » du plugin (même bleu, mêmes lucioles que l'autel de la fournaise et le portail).

## Ce que le jeu fournit (relevé dans `notes/decompiled` et les Lua)
- **Base** : le Bricktron ordinaire (`Test.Bricktron`, `Brix.External.Factories/Test.cs:15`), profession `Builder`
  (`Brix.Game.AI/Builder.cs`). Tout son habillage passe par le **sac à outils** (`Toolbag` : `EquipTool`,
  `EquipMagicalTool`, `UnequipTool`, `GetToolLimbPair(Slot)`, signaux `OnToolEquiped/OnToolUnequiped`,
  `notes/map/Assembly-CSharp-firstpass.tsv:19593-19643`). Emplacements : `Slot` = `LeftHand, RightHand, Head, Back,
  LeftFoot, RightFoot, Neck, Front` (`Slot.cs`).
- **Points d'attache** : chaque membre porte un `GripSocket` (matrice `socketMatrix`, `GripSocket.cs`) ; chaque
  accessoire porte un `Grip` (`PropSlot`, `TakeType`, `gripMatrix`, `collapseLimb`) qui s'aligne chaque image sur le
  socket parent : `transform = socketMatrix * gripMatrix⁻¹` (`Grip.cs:56-61`). Les Lua d'Halloween 2017 montrent qu'on
  peut remplacer le maillage d'un accessoire et régler son `gripMatrix` (`Info/Lua/Mods/halloween2017/clientside.lua`).
  `GripSocket.AdjustFactionVision` allume/éteint **tous les `MeshRenderer` enfants** selon le brouillard de guerre.
- **Habillages existants** (`Accessories.cs`, `Visuals.cs`) : `Cap` (archer), `Helmet` (chevalier), `KettleHat`
  (hallebardier), `Kepi` (arbalétrier), `Bonnet` (alchimiste), `ArtificerHat`, `Staff` (bâton), `Sachel`/`Pouch`
  (sacoches), `Quiver`, `Backpack`, `Scarf` (écharpe de faction, `Neck`, posée sur les bâtisseurs en multijoueur,
  `Builder.cs:75-81`), outils `Hammer`, `Pick`, `Axe`, et le **sac de portage** `Bag` (objet tenu quand on porte des
  pierres, du minerai, des cristaux : `Recepteur.RequiresBothHands`, `types/Recepteur.cs:602-611`).
- **L'Artificier existe déjà** : unité de combat (« lance des projectiles avec son bâton ou soigne ») équipée de
  `fy_ArtificerWeapon` (bâton), `fy_ArtificerHat` et `fy_ArtificerPouch` (sacoche) (`Info/Lua/CreativeSidebar.lua:107-114`).
  Son outil a la catégorie `Adjectif.geomancerTool`, qui **change l'occupation** du porteur en `Archer` (combattant), le
  métier en `Artificer` et l'archétype d'animation en 5 (`Brix.Game.AI/Occupation.cs:53-147`). C'est le modèle de
  magicien le plus proche dans le jeu, et précisément celui dont le mage doit se distinguer (baguette au lieu du bâton,
  pas de sacoche, une cape).
- **Pas de cape, pas de baguette, pas de chapeau pointu** dans les accessoires connus (le chapeau de sorcière
  d'Halloween était un `.obj` externe, commenté et absent du jeu : on ne l'utilise pas).

## Apparence

### Principe technique (pour tous les éléments)
- Le mage reste un **Bricktron bâtisseur ordinaire** : même modèle, même `Builder`, `Occupation.Type.Builder`,
  `Job.Builder`, archétype d'animation 0. On ne lui donne **jamais** l'outil de l'Artificier ni aucun outil de catégorie
  `geomancerTool`/`archerTool` : il deviendrait un combattant et perdrait ses animations de chantier.
- Chapeau, cape et baguette sont des **objets purement visuels** (GameObject + `MeshFilter` + `MeshRenderer`) créés par
  le code et rattachés **aux transforms des membres** (le transform qui porte le `GripSocket` de la tête, du dos, de la
  main droite). Ils **ne passent pas par le `Toolbag`** : pas de statistiques d'outil, pas de changement d'occupation,
  pas de `NetworkIdentity`, rien de sauvegardé, aucun conflit avec l'échange d'outils du jeu (`Interaction.ChangeProp`
  vide la main droite quand on porte à deux mains, `Interaction.cs:98-115`).
- Placement : on reprend le `gripMatrix` de l'accessoire du jeu qui occupe le même emplacement (relevé à l'exécution sur
  le préfabriqué, sans l'instancier) pour poser nos objets comme lui : `Cap` pour la tête, `Quiver` (ou `Backpack`)
  pour le dos, `Hammer` pour la main droite. Repli : décalage fixe mesuré par le relevé de hiérarchie.
- Comme ces objets sont des enfants `MeshRenderer` des sockets, `AdjustFactionVision` les cache aussi sous le
  brouillard : **un mage ennemi invisible ne trahit pas sa présence par son chapeau** (à vérifier, voir plus bas).
- Maillages construits avec `Maillage` (`mods/Magique/ApparenceMagique.cs` : `Cylindre`, `Anneau`, `Prisme`, `Quad`,
  `Hexa`), une seule fois, partagés par tous les mages.

### Palette (cohérente avec l'autel et le portail)
| Usage | Couleur | Source |
|---|---|---|
| Étoffe (cape dehors, chapeau) | bleu nuit (0,10 ; 0,12 ; 0,32) | matière diffuse générée (comme `ApparenceMagique.Pierre`) |
| Doublure de la cape | bleu plus sombre (0,06 ; 0,07 ; 0,18) | idem |
| Liseré, bandeau du chapeau | bleu cristal (0,55 ; 0,80 ; 1), légèrement émissif | matière `CsrVoile` ou cristal (`ApparenceMagique.Voile()` / `Cristal`) |
| Pointe de la baguette | cristal brut du jeu, éclairci vers le purifié (0,85 ; 0,97 ; 1), émission (0,25 ; 0,55 ; 0,85) | maillage + matière de `RawResources.RawBlueCrystal` (`ApparenceMagique.CristalJeu`), mêmes valeurs que `FournaiseMagique.CreateProduct` |
| Lumière de la pointe | (0,45 ; 0,7 ; 1) | même lumière que le cristal de l'autel (`fournaise-magique-autel.md`) |
| Bois de la baguette | brun foncé | `Fabrique.PreparerBois()` (bois commun de l'IA), assombri |

Étoffe : `Legacy Shaders/Diffuse` (chaîne de repli de `ApparenceMagique.Pierre`) avec une petite **texture de tissu
générée** (64×64, trame fine, bruit léger), sans émission. On ne copie aucune matière du Bricktron (son shader
« Castle Story/... » dépend de la faction et des lueurs, risque de teinte orange comme la fournaise en 0.1.1).

### 1. Base : le Bricktron bâtisseur, sans sacoche
- **Source** : `Test.Bricktron` tel qu'il est en jeu ; on ne touche ni à son maillage ni à sa matière (le joueur doit
  toujours reconnaître un Bricktron de sa faction).
- **Écharpe de faction** (`Accessories.Scarf`, `Neck`) : **conservée** quand le jeu la pose (multijoueur) ; elle donne
  la couleur de l'équipe et ferme visuellement la cape au cou.
- **« Sans sacoche »**, trois cas :
  1. Jamais de `Sachel`, `HeldSachel`, `Pouch`, `ArtificerPouch`, `Backpack` sur le mage (on ne reprend pas le kit de
     l'Artificier).
  2. **Sac de portage** `Accessories.Bag` : quand le mage transporte, le jeu afficherait le sac. On l'empêche par le point
     d'extension existant `Portage.MainsVides` (`mods/AI/Portage.cs:55`, déjà utilisé par la brouette) : condition
     « ce porteur est un mage » → aucun objet tenu. Ce que voit alors le joueur : les charges en orbite (section
     « Charges en orbite » plus bas).
  3. Si le relevé de hiérarchie du Bricktron montre une sacoche **intégrée au modèle** (rendu séparé nommé
     `Bag`/`Pouch`/`Belt`…), elle est masquée **sur l'instance du mage seulement** (`Renderer.enabled = false`), et
     rétablie si l'unité redevient bâtisseur ou retourne dans la réserve d'objets. Si la sacoche fait partie du même
     maillage que le corps, on la laisse : impossible sans nouveau modèle (le dire au joueur dans le changelog).

### 2. Chapeau pointu (maillage procédural)
- **Pourquoi pas un chapeau du jeu** : `Cap`, `Kepi`, `Bonnet`, `KettleHat`, `Helmet` désignent déjà des métiers ;
  `ArtificerHat` désigne l'Artificier (combattant). Le chapeau pointu de magicien n'existe pas : on le fait en code.
- **Forme** (dimensions relatives à la boîte du `Cap` mesurée à l'exécution, pour s'adapter à la tête) :
  - bord : `Anneau` plat, rayon extérieur 1,25 × la demi-largeur du `Cap`, épaisseur 0,02, 12 côtés ;
  - cône : 3 troncs (`Cylindre`) empilés, hauteur totale ≈ 1,7 × la hauteur de la tête, le dernier tronc incliné de
    20-25° vers l'arrière (pointe « molle » de magicien) ; 10 côtés suffisent ;
  - bandeau : `Anneau` mince à la base du cône, matière liseré cristal ;
  - un petit éclat de cristal (`CristalJeu`, hauteur 0,05) planté devant le bandeau.
- **Attache** : transform du socket de la tête, pose = `gripMatrix` de `Accessories.Cap`.
- **Lisibilité** : c'est l'élément qui se voit de plus loin. Le chapeau dépasse la tête d'environ une demi-hauteur de
  Bricktron : **le mage est le plus haut des Bricktrons** et le seul à silhouette conique.

### 3. Cape (maillage procédural, deux pièces rigides)
- **Source** : aucune cape dans le jeu ; maillage en code. Pas de `Cloth` Unity (exige un `SkinnedMeshRenderer` et
  coûte cher) : deux pièces rigides suffisent au style « jouet » des Bricktrons.
- **Forme** : trapèze légèrement bombé (3 colonnes de quads pliées vers l'extérieur), largeur en haut = largeur des
  épaules (mesurée sur la boîte du torse), largeur en bas = 1,3 × ; longueur des épaules jusqu'aux mollets (≈ 70 % de la
  hauteur du corps sans la tête). **Double face** (deux séries de quads, normales opposées : le shader diffus élimine les
  faces arrière) : bleu nuit dehors, doublure plus sombre dedans.
  - **Pièce haute** (épaules → mi-dos) : fixe, rattachée au **torse**.
  - **Pièce basse** (mi-dos → bas) : sous un pivot à la jonction, **balancement** calculé par un seul composant :
    angle vers l'arrière proportionnel à la vitesse du Bricktron (0° à l'arrêt, 20-25° en course), lissé ; petite
    oscillation (± 3°, 1 Hz) pendant le geste magique. Écart arrière de 0,03-0,05 pour ne pas traverser les jambes.
  - **Liseré** cristal : bande de 0,02 le long du bas et des côtés (quads fins, matière liseré).
  - **Fermoirs** : deux petits cristaux (`CristalJeu`, hauteur 0,04) aux épaules, ou deux `Anneau` si le cristal est trop
    gros à cette taille.
- **Attache** : transform du socket du dos (`Slot.Back`, là où se posent `Quiver` et `Backpack`), pose = `gripMatrix`
  de `Accessories.Quiver`, recalée pour que le haut de la cape soit à la hauteur des épaules. Repli : le transform du
  torse trouvé par le relevé.
- **Conflits** : le mage ne porte ni carquois ni sac à dos (voir « sans sacoche »). Quand il grimpe une échelle
  (`Logistique`) ou tombe, la cape reste rigide sur le dos : acceptable.
- **Réalisé (retour du 18/12, 19:11 : « un peu de souplesse », « qu'on ne voie pas le dos à travers »)** : la plaque
  plate, plus étroite que le dos, était traversée par le dos rond du Bricktron. La cape est maintenant une **grille de
  6 × 8 points** (`CapeSouple.cs`), double face (triangles doublés, normales opposées), bombée autour d'un profil
  simplifié du dos (ellipse, profondeur 0,20 au cou → 0,40 en bas, + 0,04 de marge, 1,25 fois plus large que
  profonde) ; largeur 0,52 en haut → 0,92 en bas ; agrafe bleu clair au milieu du haut. La rangée du haut suit le repère
  rattaché à l'os Spine ; les autres suivent une simulation de Verlet (inertie amortie par l'air, gravité, longueurs
  conservées, rappel vers la forme de repos) : la cape flotte derrière lui quand il marche ou tourne, oscille avec les
  animations, retombe au repos. Aucun point n'entre dans le profil du dos ni ne passe devant l'axe. Calcul dans
  `LateUpdate` seulement si la cape est portée, visible et à moins de 60 m ; sinon forme de repos. Réglage F1
  `SouplesseCape` (0 rigide → 1, défaut 0,6). Pas de vent de Météo (aucune dépendance entre plugins).

### 4. Baguette (main gauche en jeu, os « L Hand » ; outils du jeu cachés dans les deux mains et le dos)
- **Pas le bâton du jeu** : `Accessories.Staff` est l'arme de l'Artificier (`geomancerTool`) et trop grand. Baguette en
  code :
  - manche : `Cylindre` 6 côtés, longueur = 0,8 × la longueur du `Hammer` (mesurée), rayon 0,015 → 0,012 (s'affine),
    bois commun assombri ;
  - bague : `Anneau` mince sous la pointe, matière liseré ;
  - pointe : **petit cristal bleu du jeu** (`ApparenceMagique.CristalJeu`, maillage `RawBlueCrystal`, hauteur 0,06)
    avec la matière éclaircie « purifiée ».
- **Attache** : constat en jeu (relevé du 18/12) : le jeu met la baguette (clone du bâton de l'Artificier) dans la
  **main gauche** (os `L Hand`). Elle y reste ; le visuel en code (longueur 0,42) est replacé chaque image à cette main,
  pointe vers l'avant et le haut du porteur.
- **Outils cachés** (implémenté le 18/12) : tant que la baguette est tenue, les `Renderer` **allumés** des outils du jeu
  portés en **main droite, main gauche et dans le dos** (sauf sacs) sont coupés, puis rallumés au rangement de la
  baguette, au retrait de l'outil ou à la désactivation de la pièce ; un rendu déjà éteint (brouillard, détail) n'est
  jamais rallumé par le mod.
- **Quand le jeu met un vrai outil dans la main droite** (marteau pour bâtir, pioche, hache, si la mécanique le lui
  laisse faire) : l'outil du jeu est **caché sur ce mage** et la baguette reste visible, à sa place. Les outils sont des
  objets de réserve partagés : on ne modifie **pas** leur maillage ; on coupe leurs `Renderer` à l'équipement
  (`OnToolEquiped`) et on les rallume au déséquipement (`OnToolUnequiped`) et en tout cas avant leur retour dans la
  réserve. `AdjustFactionVision` peut les rallumer : vérification dans le composant du mage (une fois par image, liste
  courte). Alternative si c'est fragile : un clone `HeldCsrBaguette` du `Hammer` dont le maillage est remplacé (même
  méthode que `HeldCsrPurifie` copié de `HeldIron`, `mods/Magique/PortagePurifie.cs`), substitué au marteau pour les
  mages seulement : à trancher par le développeur.
- **Lueur** : pointe émissive en permanence (faible). Pendant le geste magique seulement : `Light` ponctuelle (0,45 ;
  0,7 ; 1), portée 1,5, sans ombre, pulsation 0,8-1,2 ; 2-3 **lucioles** qui tournent autour de la pointe (gabarit
  privé de luciole du portail, `portail-magique.md` : visuel seulement, jamais de `Firefly` ni de `NetworkIdentity`),
  et un fin filet de particules bleues de la pointe vers la cible (`ApparenceMagique.Eclat`, matière de
  `BreakBlueCrystal`). La cible et la trajectoire de la ressource sont décidées par la fiche du game-designer.

### Lisibilité de loin (vue de stratégie, zoom arrière)
Trois signes, du plus visible au moins visible :
1. **Silhouette** : chapeau conique haut (aucun autre Bricktron n'a de pointe sur la tête) ;
2. **Masse sombre** : la cape bleu nuit couvre le dos, alors que les autres unités montrent leur corps clair ou un
   équipement brun/métal ;
3. **Point lumineux bleu** à hauteur de main, plus vif pendant le geste (le même bleu que l'autel et le portail).
Distinction avec l'**Artificier** : pas de bâton long, pas de sacoche, cape, chapeau pointu bleu nuit. Le mage reste
un ouvrier : il garde l'écharpe de faction et les animations de chantier.

### 5. Charges en orbite (retour en jeu du 18/12 : « la ressource au-dessus de la tête n'est pas jolie »)
- Ce que le mage porte (3 objets affichés au plus) **gravite autour de son buste** (hauteur 1,1, rayon 0,6), tourne
  lentement (≈ 0,9 rad/s) et ondule (±0,12) ; chaque charge (maillage de l'objet, 0,3 au plus) est dans un **halo bleu**
  translucide qui pulse légèrement et suivie d'une **luciole** à traînée ; une **faible lueur bleue** (portée 2,5,
  intensité ≈ 0,7, sans ombre) l'accompagne tant qu'il porte (réglage `Lumiere`).
- Plus d'objet au-dessus de la tête ni dans les mains (`Portage.MainsVides`).
- **Pose à distance** : la charge part de la main (devant le buste), vole en arc avec son halo et ses lucioles, et
  éclate en gerbe bleue sur le bloc ; les charges en trop rejoignent l'orbite avec un petit éclat.
- Objets créés une fois par place et recyclés (aucune allocation par image). Réglage F1 `OrbiteDesCharges` (défaut
  activé) ; désactivé : affichage du jeu (objet tenu).
- Visible sur chaque machine qui a le plugin (l'inventaire est répliqué) ; vols et gerbes : hôte seulement.

## Animations
- **Réutilisées telles quelles** (le mage est un `Builder`, archétype 0) : marche, course, demi-tour, montée/descente,
  échelles, chute, blessure, étourdissement, assis (`GridLocomotionControllerInterface.cs` : `WalkCycle`, `RunCycle`,
  `TurnOnSpot`, `ClimbUp`, `StepDown`, `Ladder*`, `Flailing`, `Hurting`, `Stunned`, `Sitting`), apparition par
  lucioles.
- **Geste de lévitation, proposition principale** : l'animation de construction **`HitBrick`** (paramètres
  `WorkState`/`WorkHeight`, déjà réglée en hauteur par le jeu selon le bloc visé), baguette en main au lieu du marteau :
  le mage « tapote » l'air vers le bloc, chaque coup synchronisé avec un petit éclat bleu à la pointe. Aucune
  animation nouvelle, aucun risque sur la machine à états.
- **Prise et dépôt** : `TakingOneHand` (un geste de main) plutôt que `TakingInBag`/`TakingTwoHands` quand la ressource
  « part » vers le chantier ; à confirmer avec la mécanique (si le jeu choisit l'animation d'après `CarryMode`, la
  condition `MainsVides` peut suffire à éviter le geste de sac).
- **Option à tester seulement en mode créatif** : la pose de visée de l'Artificier (archétype 5, `IsTakingArcheryStance`
  / `IsAiming`), bras tendu, serait le meilleur geste de « télékinésie ». Mais `Archetype` est synchronisé en réseau et
  pilote les états de combat : **à ne pas retenir** sans essai prouvant qu'on peut l'activer sans transformer le mage
  en combattant.
- **Manquante** : un vrai geste « chef d'orchestre » en boucle (bras levé, baguette qui décrit des cercles). Il
  demanderait un nouveau clip d'animation : **impossible**. Alternative la plus proche, en option : légère rotation
  additive de l'avant-bras droit dans `LateUpdate` (après l'Animator) pendant le geste. À ne faire que si
  `HitBrick` ne suffit pas visuellement.

## Comportement / IA
Décidé par `docs/design/mage-batisseur.md`. Contraintes de l'apparence sur l'IA :
- l'apparence suit un **état « mage »** porté par l'unité (marqueur synchronisé défini par le game-designer et le
  développeur) ; sa perte retire chapeau, cape, baguette et rallume tout ce qui a été caché ;
- aucune réaction propre à l'apparence (fuite, combat) : celles du bâtisseur s'appliquent.

## Statistiques
Fixées par la fiche du game-designer (référence attendue : le bâtisseur ordinaire). L'apparence n'ajoute **aucun**
effet : chapeau, cape et baguette ne sont pas des outils et ne modifient ni vitesse (`JobSpeedBonus`), ni vie, ni
charge, ni occupation.

## Nom, textes et sons
| Élément | Français | Anglais |
|---|---|---|
| Nom du métier | Mage bâtisseur | Builder Mage |
| Pluriel | Mages bâtisseurs | Builder Mages |
| Infobulle | « Bâtisseur initié à la magie du cristal bleu : d'un geste de baguette, il fait voler les matériaux jusqu'au chantier. » | "A builder trained in blue crystal magic: with a flick of the wand, materials fly to the building site." |
| Journal (première apparence) | `[Mage bâtisseur] apparence prête : chapeau, cape, baguette (attache : …)` | — |

- **Icône** (sélection, liste d'équipe) : enregistrée par `Icones.Enregistrer("mage", …)` dans `IconesMagique.cs` :
  icône du jeu `_Bricktron` (repli `_Face_Artificer`) teintée bleu nuit + `Badge` cristal existant ; repli dessiné
  (silhouette au chapeau pointu). `Builder.Icon32` choisit l'icône par métier (`Builder.cs:53`) : un postfix est
  nécessaire pour que le mage ait la sienne (développeur).
- **Sons existants** (noms Wwise à vérifier à l'oreille) :
  - devenir mage : `Bricktron_Artificer_Equip` (`ArtificerAudio.cs`) ;
  - geste magique : en premier choix le son du bris de cristal bleu (effet `BreakBlueCrystal`), à défaut un son de
    l'autel ; **pas** `Artificier_Shoot` (tir de combat, trompeur) ;
  - voix, pas, sélection : ceux du bâtisseur (`BuilderAudio`), inchangés ; `Footstep_Artificier_Walk` envisageable
    pour un pas « en robe », à écouter avant de décider.
- **Réglages F1** proposés (plugin Magique, section `Apparence magique`) : `MageApparence` (bool, défaut `true`,
  « jeu d'origine » : sans objet ; désactivé : le mage ressemble à un bâtisseur), `MageLumiere` (bool, lumière de la
  baguette pendant le geste), `MageLucioles` (0-4, défaut 2).

## Multijoueur et sauvegardes
- **Apparence locale** : chapeau, cape, baguette, lumière, lucioles sont créés par chaque client qui a Magique, à partir
  de l'état « mage » synchronisé ; aucun objet réseau, aucun message ajouté par l'apparence.
- Client **sans** Magique : il voit un bâtisseur ordinaire (sauf incompatibilité réseau décidée par la mécanique).
- **Sauvegardes** : rien n'est sauvegardé pour l'apparence ; au chargement, elle est reconstruite pour chaque unité
  restée mage. Les outils cachés ne doivent jamais rester invisibles dans une sauvegarde ou une réserve d'objets.
- **Performances** : maillages et matières partagés ; un composant par mage (balancement de cape, contrôle des outils
  cachés) ; lumière et lucioles seulement pendant le geste, coupées hors champ (`isVisible`). Objectif : 20 mages sans
  baisse d'images visible.

## Critères d'acceptation (visibles en jeu)
1. Un mage bâtisseur porte un **chapeau pointu bleu nuit** à pointe inclinée vers l'arrière, avec un bandeau bleu
   cristal et un petit éclat de cristal ; le chapeau suit la tête dans toutes les animations sans flotter ni traverser
   le crâne.
2. Il porte une **cape bleu nuit** des épaules aux mollets, doublure plus sombre visible de face par les côtés, liseré
   bleu cristal en bas et sur les côtés ; la cape est visible des deux côtés (pas de face transparente vue de dos ou
   de face).
3. Le bas de la cape **se soulève vers l'arrière** quand il court et retombe à l'arrêt ; elle ne traverse pas les
   jambes en marche normale.
4. Il tient dans la main gauche une **baguette** courte (plus courte que le marteau), en bois sombre, terminée par un
   **petit cristal bleu lumineux** ; il n'a **jamais de bâton** d'Artificier.
5. **Sans sacoche** : ni sacoche, ni sac à dos, ni carquois sur le mage, et **jamais le sac de portage** dans les mains
   quand il transporte des pierres, du minerai ou des cristaux.
6. Pendant qu'il bâtit, on ne voit **pas de marteau** : il fait le geste de construction avec la baguette, la pointe
   s'illumine (lumière bleue, pulsation) et 2 lucioles environ tournent autour ; tout s'éteint quand il s'arrête.
7. Après qu'un mage a bâti, les **autres Bricktrons** ont toujours un marteau, une pioche et une hache **visibles**
   (aucun outil de la réserve ne reste caché).
8. En vue de stratégie (zoom arrière maximal, 10 Bricktrons mélangés : bâtisseurs, archers, chevaliers, Artificier),
   un testeur montre le ou les mages **sans hésiter**, grâce au chapeau pointu et à la cape sombre.
9. Le mage garde les **animations du bâtisseur** (marche, course, échelles, chute, chantier) et n'adopte **jamais**
   les poses de combat de l'Artificier ; il reste compté parmi les ouvriers.
10. En multijoueur, l'**écharpe de faction** reste visible au cou du mage par-dessus la cape ; un client avec Magique
    voit le même chapeau, la même cape et la même baguette que l'hôte.
11. Un mage ennemi caché par le brouillard de guerre ne laisse voir **ni chapeau, ni cape, ni baguette** flottant seuls.
12. Après sauvegarde puis chargement, chaque mage a retrouvé chapeau, cape et baguette ; un mage redevenu bâtisseur
    (si la mécanique le permet) ne garde aucun élément et retrouve ses outils visibles.
13. `MageApparence = false` (F1) : le mage ressemble à un bâtisseur ordinaire (outils visibles, pas de chapeau, de cape
    ni de baguette).
14. L'infobulle et le nom s'affichent en français (« Mage bâtisseur ») et en anglais (« Builder Mage ») selon la
    langue du jeu ; l'icône du mage diffère de celle du bâtisseur.
15. `LogOutput.log` contient la ligne `[Mage bâtisseur] apparence prête…` et aucune `Exception` liée au mage.
16. Quand il porte, **jusqu'à 3 charges** tournent lentement autour de son buste en ondulant, chacune dans un halo bleu
    avec une luciole ; une faible lueur bleue l'entoure ; **rien** au-dessus de sa tête ni dans ses mains.
17. À la pose à distance, la charge part de sa main, vole en arc avec une traînée bleue et éclate en gerbe bleue sur
    le bloc ; le nombre de charges en orbite baisse d'autant.
18. `OrbiteDesCharges = false` (F1) : plus d'orbite, de halo ni de lueur ; le jeu affiche de nouveau l'objet tenu.
19. Aucune baisse d'images visible avec 5 mages chargés à l'écran.
20. De dos, la cape est opaque, **plus large que le dos**, sans trou ni « V » jaune ; on ne voit le dos à travers sous
    aucun angle, à l'arrêt comme en marche.
21. La cape **flotte vers l'arrière** quand il marche ou court, **balance** quand il tourne, bouge un peu quand il
    travaille, et **retombe droite** au repos ; elle ne passe jamais dans le corps. `SouplesseCape = 0` : cape rigide.

## Assets et points à vérifier par le développeur
- **Hiérarchie de `Test.Bricktron`** (`ApparenceMagique.Releve`) : noms des transforms qui portent les `GripSocket` de la
  tête, du dos et de la main droite ; correspondance `Slot` → socket (`GripSocket` n'a pas de champ `Slot` : passer par
  `Toolbag.GetToolLimbPair(Slot)` / `ToolLimbPair`, champs à relire dans la DLL) ; rendu séparé éventuel d'une sacoche.
- **`gripMatrix`** et boîtes de `Accessories.Cap`, `Accessories.Quiver` (ou `Backpack`), `Accessories.Hammer` :
  référence de pose et d'échelle.
- **Apparence réelle de `ArtificerHat`, `Staff`, `Sachel`** (relevé + capture en mode créatif, bouton « Spawn
  Artificer ») : confirmer la distinction visuelle ; si `ArtificerHat` est déjà pointu, garder quand même le chapeau
  procédural (couleur et liseré propres au mage).
- **Sacoche intégrée ?** Le bâtisseur de base porte-t-il une sacoche dans son propre modèle, ou la « sacoche » de la
  demande désigne-t-elle le sac de portage `Bag` / la sacoche de l'Artificier ? La fiche traite les trois cas.
- **Outils de réserve** : couper/rallumer les `Renderer` du marteau sans fuite (pool, `AdjustFactionVision`,
  `UpdateToolsVision`), ou clone `HeldCsrBaguette`.
- **`CarryMode` / `TakingInBag`** : vérifier qu'avec `MainsVides` le geste de mise au sac ne se joue plus.
- **Sons** : existence et rendu de `Bricktron_Artificer_Equip`, du son de `BreakBlueCrystal`, de
  `Footstep_Artificier_Walk`.
- **Icônes** `_Bricktron`, `_Face_Artificer` lisibles par `Icones.FromGame`.

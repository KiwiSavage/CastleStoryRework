# Météo : effets visuels de la pluie (éclaboussures, toits, pas des Bricktrons)

Statut : **effets 1 et 4 implémentés** (arrêt par les toits + éclaboussures, éclaboussures aux pieds), à tester en
jeu ; validés par l'utilisateur (« ok vas-y pour les éclaboussures »), questions tranchées selon les recommandations
(voir « Décisions et mise en œuvre » en fin de fiche). Surfaces mouillées (2) et bords de toit / flaques (3) : non faits.
**Traces de pas mouillées** (demande du 18/12/2026) : proposition, section en fin de fiche. Plugin **Meteo**
(`fr.kiwisavage.castlestoryrework.meteo`, autonome, version 0.1.0 du cycle en cours : cette fiche complète la même version,
sans nouveau numéro). Suite de `docs/design/meteo.md`. Demande de l'utilisateur du 13/12/2026 : « tu penses pouvoir
ajouter des effets visuels sur les objets sous pluie ? ».

## Problème / objectif joueur
Aujourd'hui, la pluie de Météo 0.1.0 est un rideau de traits qui tombe **devant** le décor, sans jamais le toucher :
les gouttes traversent les toits, les tours et les îles flottantes, et rien ne se passe là où elles arrivent. On voit
qu'il pleut, mais on ne voit pas le château **sous** la pluie.

- **Avant** : une pluie « collée sur l'écran ». Il pleut dans la grande salle couverte comme dehors, et sous une île
  flottante comme au-dessus.
- **Après** : la pluie **rebondit** sur les créneaux, les toits et l'herbe en petites gerbes ; elle s'arrête sur les
  toits (au sec sous une halle, sous un pont, sous une île) ; sous l'orage, les gerbes sont plus nombreuses et plus
  hautes. De près, les Bricktrons qui marchent sous l'averse soulèvent de petites éclaboussures à chaque pas. Le château
  paraît habité par le temps qu'il fait, sans que rien ne change aux règles du jeu.

Principes : purement visuel et local, discret (on doit le remarquer en zoomant, pas en être gêné en vue générale),
désactivable dans F1, aucun asset ajouté (textures générées par le code, comme les sons de `MeteoSon.cs`).

## Comportement d'origine (sources)

### La pluie de Météo 0.1.0
- Un seul `ParticleSystem` « CsrMeteoPluie », créé à la première averse (`mods/Meteo/MeteoRendu.cs:246-299`) : boîte
  de 60 × 60 blocs (× 1 à × 2 selon le zoom) placée **30 blocs au-dessus du point visé** (`MeteoRendu.cs:227-231`),
  gouttes en `Stretch` (`velocityScale` 0,06, `lengthScale` 2), vitesse 25, vie 1,2 s, simulation dans l'espace du
  monde, sans gravité, sans collision, sans ombre (`MeteoRendu.cs:257-294`).
- Nombre : au plus 1 500 × `DensiteParticules` × (0,5 en qualité de terrain basse) × intensité, × 0,7 hors orage ;
  `maxParticles` = ce nombre, émission = nombre / vie (`MeteoRendu.cs:202-243`). Couleur multipliée par la lumière
  ambiante (`MeteoRendu.cs:237-240`). Pilotage 4 fois par seconde (`MeteoRendu.cs:177-186`), rien au-delà de
  250 blocs de caméra ni en pause (`MeteoRendu.cs:210`).
- Conséquence utile : 30 blocs à 25 blocs/s = 1,2 s, la durée de vie exacte. Les gouttes meurent donc **à hauteur du
  point visé**, pas « au sol » : elles traversent ce qui dépasse (toit, tour, île) et s'éteignent en l'air au-dessus
  d'un terrain plus bas (falaise, bord d'île).
- Matière : texture ronde 32 × 32 générée, shader trouvé dans l'ordre `Particles/Alpha Blended`, `Legacy Shaders/…`,
  `Mobile/…`, `Sprites/Default`, `Particles/Additive` (`MeteoRendu.cs:301-326`), journalisé au chargement
  (`MeteoRendu.cs:135-142`).
- Limite connue et acceptée en V1 : « la pluie traverse les toits » (`docs/design/meteo.md:226-227`, question 7 ;
  `docs/QUESTIONS.md:16` ; `docs/CHANGELOG.md:15`). L'arrêt par les toits était annoncé comme « première amélioration
  de la V2 » (`meteo.md:440-441`, `meteo.md:497-498`).
- Neige : même principe, 800 flocons, vie 12 s, vitesse 2,5, bruit (`MeteoRendu.cs:214, 261-283`). Elle traverse aussi
  les toits.

### Le jeu a-t-il des colliders sur le terrain et les blocs ? Oui.
- **Terrain en voxels** : chaque « méga-voxel » (morceau de terrain) de niveau de détail 0 reçoit un `MeshCollider`
  construit à partir d'un maillage de collision dédié : `useColliders = true` par défaut
  (`notes/decompiled/brix-core/Brix.Engine.FlatWorld.Layers/TestWorldConfig3.cs:176`), `CreateLocalizedCollider` puis
  `RefreshCollider` (`TestWorldConfig3.cs:812-827, 850-864`), `MegaVoxelGeo.RefreshCollider`
  (`notes/decompiled/brix-core/MegaVoxelGeo.cs:68-89`). Les niveaux de détail lointains n'ont que leur rendu
  (`TestWorldConfig3.cs:866-889`). L'objet garde sa couche de son parent (`Brix.Engine.FlatWorld/Display.cs:345`) :
  **numéro de couche du terrain inconnu**, à lire en jeu.
- **Blocs du château** : regroupés par matière dans des `MaterialCombineHarvester` qui exigent un `MeshCollider`
  (`notes/decompiled/firstpass-full/Brix.Engine/MaterialCombineHarvester.cs:9, 93-96`), sur la **couche 10**
  (`Brix.Engine/MaterialCombineDispatcher.cs:15, 43-48`, modifiable par `SetLayer`, l. 64-71).
- **Nature** (arbres, rochers, minerais regroupés) : couche **17**, `MeshCollider` selon `HasCollider`
  (`Brix.Engine/MegaVoxel.cs:512-524, 568-578`), rochers et minerais abîmés aussi (`Brix.Engine.Nature/BoulderRegistry.cs:495-512`,
  `MineralRegistry.cs:345-362`).
- Des **déclencheurs** existent (`ColliderUpdater`, `BoxCollider` en `isTrigger`,
  `notes/decompiled/brix-core/Brix.Engine.FlatWorld/ColliderUpdater.cs:50-60`) : à ignorer.
- Preuves en jeu que les rayons touchent le terrain : `MeteoRendu.Recaler` trouve le point visé par `Physics.Raycast`
  (`MeteoRendu.cs:190-200`) ; la brouette sélectionne par `Physics.RaycastAll` (`mods/Logistique/Brouette.cs:2517`) ;
  les projectiles du jeu font de même avec un masque de couches (`Brix.Game.AI/KinematicProjectile.cs:383`,
  `Projectile.cs:14`).

### Matières et rendu (pour l'aspect mouillé)
- Le terrain utilise des shaders maison `FlatWorld/<matière>`, repli `Diffuse` (`brix-core/Brix.Engine.FlatWorld/MatExtender.cs:10-24`),
  **partagés** entre tous les morceaux (tableau statique, l. 8, 21-24). La nature copie ses matières par niveau de
  détail (`new Material(originalMaterials[lod])`, `MegaVoxel.cs:526-544`). Les blocs partagent les matières de leurs
  modèles (`MaterialCombineHarvester.cs:45-51`). Les propriétés de ces shaders (`_Color`, brillance…) sont **inconnues**.
- Le jeu a une pile de post-traitement Unity avec réflexions d'écran (`UnityEngine.PostProcessing/PostProcessingProfile.cs:13`,
  `ScreenSpaceReflectionComponent.cs`), utilisable seulement en rendu différé (`PostProcessingContext.cs:15`). On ne sait
  ni si elle est active, ni si les shaders du jeu écrivent une brillance dans le G-buffer.

### Ce que le jeu n'a pas
- Ni pluie, ni flaques, ni eau au sol, ni décalques (`meteo.md:95-96`). Le vide sous les îles n'a pas de surface.

## Comportement visé

### Classement des quatre pistes

| # | Effet | Rendu pour le joueur | Coût de dév. | Coût d'images | Risque | Décision |
|---|---|---|---|---|---|---|
| 1 | **Arrêt par les toits + éclaboussures** (collision des gouttes + sous-émetteur) | fort : la pluie touche enfin le château, sec sous les toits | faible (modules Unity) | moyen, plafonné | faible à moyen (couches à identifier) | **retenu, en premier** |
| 4 | **Éclaboussures aux pieds des Bricktrons** | moyen, de près seulement | faible (réutilise le système de 1) | faible | faible | **retenu, en second** (après 1) |
| 2 | **Surfaces mouillées** (assombries, brillantes) | fort si ça marche | moyen à élevé | faible | **élevé** (shaders inconnus, matières partagées, copies) | **diagnostic seulement** ; effet décidé après lecture du journal |
| 3 | **Gouttes aux bords des toits, ruissellement, flaques** | moyen | élevé | moyen | élevé | **plus tard** |

Recommandation : livrer **1 puis 4** dans ce cycle (Météo 0.1.0), avec le **diagnostic de 2** au chargement. Ne rien
écrire dans les matières du jeu tant que le diagnostic n'a pas été lu.

### 1. La pluie s'arrête sur ce qu'elle touche, avec une éclaboussure

**Rendu attendu** : là où une goutte touche un toit, un mur, l'herbe, un arbre ou un rocher, elle disparaît et laisse
parfois une petite gerbe : 0 à 2 gouttelettes qui jaillissent à 10-30 cm et retombent en 0,25 s, et une fois sur deux
un petit anneau plat qui s'élargit et s'efface (0,3 s). Sous un toit, sous un pont ou sous une île : plus aucune goutte.
Au bord d'une île, les gouttes continuent de tomber dans le vide.

**Règles** :
- **Collision** du système « CsrMeteoPluie » : module `collision` en mode `World`, `quality` **Medium** (cache des
  colliders statiques ; le terrain et les blocs sont statiques, `MegaVoxel.cs:516`, `MaterialCombineDispatcher.cs:46`),
  `enableDynamicColliders = false` (les personnages ne bloquent pas la pluie), `bounce` 0, `lifetimeLoss` 1 (la goutte
  meurt au contact), `maxCollisionShapes` 256, triggers ignorés.
- **Masque des couches** (`collidesWith`) : couche du terrain (lue au chargement, voir « Diagnostic ») + 10 (blocs) +
  17 (nature). Tant que la couche du terrain n'est pas connue, masque de repli = couche du premier objet touché par le
  rayon du point visé (`Recaler`), + 10 + 17. Les couches de l'interface, des plans fantômes et des personnages sont
  exclues (à vérifier : critère 6).
- **Durée de vie** portée de 1,2 s à **2,4 s** quand la collision est active (les gouttes meurent au contact ; celles
  qui passent le bord d'une île tombent 30 blocs de plus dans le vide). L'émission reste `nombre / 1,2` pour garder la
  même densité au-dessus du sol ; `maxParticles` = `nombre × 2` (marge pour les gouttes qui tombent dans le vide). Le
  nombre de gouttes vivantes au-dessus d'une île ne change pas.
- **Boîte d'émission** : inchangée (30 blocs au-dessus du point visé). Si un toit dépasse ce niveau (tour de plus de
  30 blocs au-dessus du point visé), les gouttes naissent sous lui : limite acceptée (rare, et la tour est alors
  hors de la zone regardée).
- **Sous-émetteur à la collision** (module `subEmitters`, déclencheur `Collision`, sans héritage) : deux petits
  systèmes enfants, simulés dans le monde, sans collision, sans ombre.
  - « CsrMeteoGerbe » : rafale de **0 à 2** gouttelettes (`Burst(0, 0, 2)` ; 0 à 3 sous l'orage), taille 0,04-0,07,
    vitesse 1,5-3 vers le haut dans un cône de 35°, gravité 1, vie 0,2-0,3 s, couleur de la goutte (alpha 0,6).
  - « CsrMeteoAnneau » : rafale de **0 à 1** anneau, `HorizontalBillboard`, taille 0,1 → 0,5 sur la vie, alpha 0,5 → 0,
    vie 0,3 s. Texture d'anneau 32 × 32 générée par le code. **Coupé si le shader trouvé est `Particles/Additive`**
    (le shader additif ignore la transparence, `docs/CHANGELOG.md:282`) : les anneaux seraient des disques lumineux.
  - Couleur des deux systèmes recalculée avec celle des gouttes, à chaque pilotage (suit la lumière ambiante, donc
    sombres la nuit).
- **Plafonds** (à `Eclaboussures = 1`) : gerbes 600 particules, anneaux 300. Multipliés par `Eclaboussures` (0 à 2) et
  par 0,5 en qualité de terrain basse, comme la pluie. Les rafales au-delà du plafond sont simplement perdues (Unity
  ne crée pas de particule quand `maxParticles` est atteint) : le coût ne peut pas dépasser le plafond.
- **Distance** : éclaboussures coupées (émission des sous-systèmes à 0, collision gardée) quand la caméra est à plus de
  **120 blocs** du point visé : invisibles de si loin. Au-delà de 250 blocs, plus de pluie du tout (règle existante).
- **Intensité** (`Meteo.Intensite`) : le nombre de gouttes suit déjà l'intensité, donc le nombre de gerbes aussi, sans
  autre règle. **Orage** : rafales de 0 à 3 gouttelettes, gouttelettes 1,3 × plus grandes et plus rapides ; **pluie** :
  0 à 2. **Neige** : pas d'éclaboussure.
- **Neige arrêtée par les toits** (même réglage) : même module de collision sur « CsrMeteoNeige », sans sous-émetteur,
  `lifetimeLoss` 1 ; vie portée de 12 à 20 s pour les flocons qui passent le bord d'une île (émission inchangée, `maxParticles` × 1,7).
- **Pause et vitesse x2/x4** : les particules suivent le temps du jeu (déjà le cas) ; en pause, gouttes et gerbes figées.

### 4. Éclaboussures aux pieds des Bricktrons

**Rendu attendu** : de près (zoom rapproché), un Bricktron qui marche ou court sous la pluie soulève 1 à 2
gouttelettes à chaque pas environ ; à l'arrêt, rien ; sous un toit, rien.

**Règles** :
- Actif seulement pendant la pluie ou l'orage, intensité > 0,3, caméra à moins de **60 blocs** du point visé.
- Toutes les 0,5 s réelles : liste des `Locomotion4` (balayage `FindObjectsOfType` **une fois par seconde**, pas à
  chaque passage), gardés seulement s'ils sont à moins de 40 blocs du point visé, **30 au plus** (les plus proches).
  Tous les personnages comptent (Bricktrons, Corruptrons, Minitrons), comme pour le ralentissement (`meteo.md:252-254`).
- Un personnage « marche » si sa position a bougé de plus de 0,4 bloc depuis le passage précédent (vitesse calculée
  par nous, aucune lecture d'état réseau). Un personnage **à couvert** (rayon vers le haut de 25 blocs qui touche le
  masque de la pluie, résultat gardé 2 s) n'éclabousse pas.
- Émission par `Emit` dans le système « CsrMeteoGerbe » déjà créé (même plafond, partagé avec la pluie) : 1 à 2
  gouttelettes (2 à 3 sous l'orage) aux pieds, avec un léger élan vers l'arrière du déplacement. Au plus 30 × 2
  émissions par seconde.
- Ne lit ni n'écrit rien dans les personnages ; indépendant du ralentissement (qui ne tourne que chez l'hôte) : marche
  aussi chez un invité.

### 2. Surfaces mouillées : diagnostic d'abord, effet plus tard

**Ce qu'on voudrait** : sol et blocs un peu plus sombres et légèrement brillants pendant l'averse, qui sèchent
progressivement après.

**Pourquoi pas tout de suite** (incertitudes réelles) :
- Les shaders `FlatWorld/<matière>` du terrain et ceux des blocs sont des shaders maison : on ne sait pas s'ils ont un
  `_Color`, une brillance (`_Glossiness`, `_Shininess`, `_SpecColor`) ni ce que ces valeurs font à l'image.
- L'assombrissement par la lumière existe déjà (`MeteoRendu.cs:439-451`) : une matière assombrie en plus doublerait
  l'effet ; c'est la brillance qui donnerait l'impression de mouillé, et c'est la partie la plus incertaine.
- **Matières partagées et copiées** : modifier une matière du terrain change toute la carte (voulu), mais la nature
  copie ses matières à la volée (`MegaVoxel.cs:535`). Une copie faite pendant l'averse hériterait de la valeur
  modifiée et la garderait pour toujours si on ne la connaît pas. Le principe de « dernière valeur écrite » de
  `MeteoRendu` (on retient l'original, on réécrit à chaque passage, on rend à la fin) ne suffit pas pour une copie
  née d'un original déjà modifié.
- Les réflexions d'écran du jeu demandent le rendu différé et une brillance écrite par les shaders : coût d'images
  important, résultat incertain.

**Ce qui est livré maintenant** : un **diagnostic au chargement**, sans aucune écriture, une ligne
`[Météo] surfaces : …` qui donne : chemin de rendu de la caméra (`actualRenderingPath`), présence et état de
`PostProcessingBehaviour` et de ses réflexions d'écran, et pour 3 matières du terrain, 3 des blocs (couche 10) et 2 de
la nature : nom du shader et présence de `_Color`, `_Glossiness`, `_Shininess`, `_SpecColor`, `_Metallic`.

**Suite possible** (fiche à compléter après lecture du journal, réglage `SurfacesMouillees`, défaut à décider) :
seulement si une propriété de brillance existe et fait un effet visible : écrire une valeur relative
(original × (1 + k × humidité)) sur la liste fermée des matières **originales** (tableau `FlatWorld`, matières des
blocs), jamais sur les copies ; humidité qui monte avec l'intensité et redescend en 2 min après la pluie ; originaux
rendus **exactement** à la fin de l'épisode, avant chaque sauvegarde (`GetJsonGameState`, comme `MeteoEffets`), au
déchargement et à l'arrêt du plugin ; changement de scène : on oublie sans écrire (comme `MeteoRendu.Lacher`). Les
matières ne sont pas dans la sauvegarde, mais les restaurer avant protège contre une capture de miniature mouillée.

### 3. Gouttes aux bords des toits, ruissellement, flaques : plus tard
- **Bords de toit** : il faudrait savoir où sont les bords. Le jeu ne le dit pas ; il faudrait parcourir les voxels
  autour de la caméra (interdit par le budget de `meteo.md:372`) ou recueillir les points de collision des gouttes
  (`OnParticleCollision` + `GetCollisionEvents`, coûteux à 1 500 gouttes) et en déduire les arêtes. Beaucoup de code
  pour un détail.
- **Ruissellement** sur les murs : sans shader ni texture animée du jeu prévue pour cela, il faudrait des particules
  qui glissent le long des faces, donc connaître les faces (même problème).
- **Flaques** : il faudrait des décalques ou des projecteurs (rendu mal maîtrisé en rendu différé), trouver les creux
  plats du terrain, les faire grandir et sécher, et décider s'ils restent après un rechargement. Sans art du jeu, des
  disques plats générés risquent de faire « autocollant ».
- Piste la moins chère pour plus tard : quelques anneaux d'éclaboussure en plus sur les surfaces horizontales
  touchées le plus souvent (statistique des collisions), qui donneraient l'illusion d'eau stagnante. À reconsidérer
  après le retour sur 1 et 4.

### Cas limites
- **Brouillard de guerre** : les éclaboussures sont des particules transparentes, dessinées comme les gouttes. Si
  l'effet d'image du brouillard de guerre s'applique avant les objets transparents, elles apparaissent par-dessus,
  et la pluie qui s'arrête sur un toit **pourrait dessiner un château ennemi caché** en conquête. À vérifier (critère 9,
  question 3).
- **Plans de construction** (blocs prévus, pas encore posés) : ne doivent pas arrêter la pluie (critère 6).
- **Bricktron porté par une brouette, sur une échelle** (Logistique) : les éclaboussures aux pieds suivent le
  déplacement ; sur une échelle à couvert, rien. Pas de traitement spécial.
- **Caméra sous une île ou en vue première personne** : collision et éclaboussures inchangées ; la boîte suit le point
  visé (règle existante, `meteo.md:282-283`).
- **Changement de qualité, de `Eclaboussures` ou de `PluieArreteeParToits` dans F1** : pris en compte au pilotage
  suivant (0,25 s). Passer `PluieArreteeParToits` à faux coupe la collision et rend la vie de 1,2 s (comportement 0.1.0).
- **Construction ou destruction de blocs pendant l'averse** : le cache de collision Medium d'Unity se met à jour quand
  les colliders changent ; un toit tout juste posé peut laisser passer quelques gouttes pendant une fraction de
  seconde. Accepté.

## Réglages (F1, plugin Meteo, section `Rendu`)
Ce sont des réglages **visuels et locaux** : ils rejoignent la section `Rendu` de la page Météo, à côté de
`DensiteParticules` (`mods/Meteo/Plugin.cs:103-115`). Clés sans accents, comme les autres. La « valeur d'origine »
est ici le comportement de Météo 0.1.0 (le jeu d'origine n'a pas de pluie du tout).

| Section | Clé | Défaut | Valeur d'origine (0.1.0) | Plage | Portée |
|---|---|---|---|---|---|
| `Rendu` | `PluieArreteeParToits` | `true` | `false` | bool | L |
| `Rendu` | `Eclaboussures` | `1.0` | `0` | 0 à 2 (0 = aucune) | L |
| `Rendu` | `EclaboussuresPas` | `true` | `false` | bool | L |

Descriptions F1 :
- `PluieArreteeParToits` : « La pluie et la neige s'arrêtent sur le terrain, les toits, les arbres et les rochers : on
  reste au sec sous un toit ou sous une île. Désactivé (comme en 0.1.0) : la pluie traverse tout. Réglage local. »
- `Eclaboussures` : « Petites gerbes et anneaux là où la pluie touche (1 = au plus 600 gouttelettes et 300 anneaux,
  moitié en qualité basse). 0 = aucune éclaboussure. Sans effet si PluieArreteeParToits est désactivé. Réglage local. »
- `EclaboussuresPas` : « Les personnages qui marchent sous la pluie soulèvent de petites éclaboussures (de près
  seulement). Sans effet si Eclaboussures vaut 0. Réglage local. »

`DensiteParticules = 0` coupe déjà toutes les particules, donc aussi les éclaboussures. `JournalDetaille` (section
`Test`) ajoute le bilan d'éclaboussures de chaque épisode.

## Textes visibles
Aucun bandeau ni texte en jeu. Seuls les libellés et descriptions F1 ci-dessus (français ; passage en anglais selon
la langue du jeu traité avec le chantier « Textes anglais et français » de `docs/ROADMAP.md`). Noms affichés par
`NomsFrancais.cs` : « Pluie arrêtée par les toits », « Éclaboussures », « Éclaboussures des pas ».
EN (pour le README et la traduction F1 à venir) : « Rain stopped by roofs », « Splashes », « Footstep splashes ».

## Multijoueur, sauvegardes, performances
- **Multijoueur** : **purement local**. Rien sur le réseau, aucun nouveau numéro de message. Chaque joueur calcule ses
  gouttes et ses éclaboussures à partir de la météo reçue de l'hôte (n° 9432) et de ses propres réglages L. Deux
  joueurs ne voient pas les mêmes gerbes au même endroit : sans importance. Un invité sans le plugin ne voit rien,
  comme aujourd'hui.
- **Sauvegardes** : rien n'est sauvé ni écrit dans le monde. Les systèmes de particules sont des objets du plugin
  (`DontSave`, sous « CsrMeteo », `MeteoRendu.cs:100-112`). Aucune matière du jeu modifiée (la piste 2 se limite à un
  diagnostic en lecture). Changement de scène : `Lacher` arrête la pluie et ses enfants (déjà `Stop(true, …)`,
  `MeteoRendu.cs:509`).
- **Performances** (cible de `meteo.md:374` : moins de 0,3 ms par image en orage, à remesurer avec Diag) :
  - collision Medium : coût par goutte vivante, plafonné par le nombre de gouttes (1 500 au plus) ; `maxCollisionShapes`
    256 ; aucune collision avec les personnages ; aucun rappel C# par collision (pas de `OnParticleCollision`) ;
  - sous-systèmes : 900 particules au plus en tout (600 + 300) à `Eclaboussures = 1`, sans collision, sans ombre ;
  - pas des personnages : un `FindObjectsOfType<Locomotion4>` par seconde, au plus 30 personnages suivis, 15 rayons
    vers le haut par seconde au plus (résultat gardé 2 s), aucune allocation par passage (listes réutilisées) ;
  - rien du tout hors pluie et hors orage ; en vue lointaine (> 120 blocs) plus d'éclaboussures, (> 250) plus de pluie ;
  - repli : si la mesure dépasse la cible, passer la qualité de collision à Low avant de baisser le nombre de gouttes.

## Diagnostic et journal attendu (`LogOutput.log`)
- Au chargement, avec la ligne `[Météo] rendu : …` existante :
  `[Météo] effets pluie : arrêt par les toits oui, collision Medium (couches 10, 17 + terrain à lire), éclaboussures x1,0 (600 + 300, anneaux oui|non : shader additif), pas oui ; mode « … » (brouillard de guerre non géré par les éclaboussures : à vérifier en jeu).`
  (la parenthèse sur le brouillard de guerre n'apparaît qu'en conquête).
- À la première averse, une fois par partie :
  `[Météo] couche du terrain : n (objet « … »), masque de la pluie : a, b, c.`
- Au chargement (diagnostic de la piste 2, lecture seule ; **non fait**, décision du 13/12, ligne absente du journal) :
  `[Météo] surfaces : rendu Deferred|Forward, réflexions d'écran présentes|absentes (actives|inactives) ; terrain « FlatWorld/… » (_Color oui, _Glossiness non…) ; blocs « … » (…) ; nature « … » (…).`
- À la fin de chaque épisode de pluie ou d'orage, si `JournalDetaille` :
  `[Météo] éclaboussures : gouttes vivantes max n, gerbes max n, anneaux max n, personnages suivis max n.`
- En cas d'échec de création des modules (version d'Unity, shader absent) :
  `[Météo] effets pluie : collision indisponible (raison), pluie comme en 0.1.0.` puis plus rien (pas d'exception
  répétée).

## Critères d'acceptation
1. Sandbox, carte verte, `ForcerMeteo = Pluie`, zoom rapproché sur une prairie : de petites gerbes apparaissent au sol
   là où tombent les gouttes ; aucune goutte ne s'enfonce dans l'herbe. Ligne `effets pluie : arrêt par les toits oui`.
2. Construire un toit plat de 5 × 5 blocs sur poteaux (ou se placer sous une arche) : **aucune goutte sous le toit**,
   des gerbes sur le toit. Même chose sous un pont ou sous une île flottante.
3. Viser le bord d'une île : les gouttes qui passent le bord continuent de tomber dans le vide, sans gerbe en l'air.
4. `ForcerMeteo = Orage` : gerbes visiblement plus nombreuses et plus hautes qu'à la pluie (comparer deux captures au
   même endroit). Pendant la montée de l'averse, les gerbes deviennent plus nombreuses à mesure que la pluie forcit.
5. Neige forcée sur une carte d'hiver avec `PluieArreteeParToits = true` : pas de flocon sous un toit, aucune
   éclaboussure.
6. Placer un plan de construction (blocs prévus non posés) : la pluie le traverse comme s'il n'existait pas. Les
   Bricktrons n'arrêtent pas les gouttes.
7. `PluieArreteeParToits = false` : la pluie redevient celle de 0.1.0 (traverse le toit du critère 2, aucune gerbe),
   en moins d'une seconde, sans relancer la partie.
8. `Eclaboussures = 0` : la pluie s'arrête toujours sur les toits, mais sans aucune gerbe ni anneau. `Eclaboussures = 2` :
   plus de gerbes, sans erreur.
9. Conquête ou carte avec brouillard de guerre : regarder une zone non explorée sous la pluie. Noter si les gerbes
   dessinent les formes cachées (réponse attendue pour la question 3) ; aucun bloc caché ne doit devenir visible.
10. Zoom rapproché sur un groupe de Bricktrons qui marchent sous la pluie : petites éclaboussures à leurs pieds ; aucune
    quand ils sont à l'arrêt ou sous le toit du critère 2. `EclaboussuresPas = false` : plus aucune.
11. En multijoueur (hôte et invité avec le plugin), l'invité voit les gerbes et les éclaboussures des pas chez lui,
    avec ses propres réglages ; aucune nouvelle ligne réseau dans les deux journaux.
12. Dézoomer au-delà d'environ 120 blocs : les gerbes disparaissent, la pluie reste ; au-delà de 250 blocs, plus de
    pluie (règle existante).
13. Pause : gouttes et gerbes figées ; vitesse x4 : aucune explosion du nombre de gerbes (plafond respecté, critère 14).
14. Orage forcé sur une base de 100 Bricktrons, zoom moyen : mesure Diag, moins de 0,3 ms par image ajoutée par
    rapport à 0.1.0 (pluie sans collision) ; avec `JournalDetaille`, la ligne `éclaboussures : …` montre des maxima
    inférieurs ou égaux aux plafonds (gerbes ≤ 600, anneaux ≤ 300 à `Eclaboussures = 1`).
15. Le journal contient au chargement la ligne `effets pluie : …` (la ligne `surfaces : …` n'est pas attendue : surfaces
    mouillées et leur diagnostic non faits, décision du 13/12), et à la première averse la ligne
    `couche du terrain : …`. Aucune ligne `Exception` liée à `[Météo]`.
16. Sauvegarder sous l'orage, recharger : aucune erreur, rien d'anormal sur le terrain ni les blocs (couleur et
    brillance identiques à une partie sans le plugin).
17. Sans shader à transparence (ligne `rendu : … shader des particules Particles/Additive`) : aucun anneau, la ligne
    `effets pluie` l'indique (`anneaux non : shader additif`).

## Questions ouvertes pour l'utilisateur
1. **Ordre et contenu** : arrêt par les toits + éclaboussures d'abord, puis éclaboussures aux pieds, dans ce cycle ;
   surfaces mouillées seulement après un diagnostic ; bords de toit et flaques plus tard. D'accord ?
   *Recommandation : oui.*
2. **Éclaboussures aux pieds activées par défaut** ? *Recommandation : oui (coût faible, visible seulement de près,
   désactivable).*
3. **Brouillard de guerre** : si les gerbes trahissent la forme d'un château ennemi caché en conquête, faut-il couper
   les éclaboussures (et l'arrêt par les toits) dans les zones non explorées ? *Recommandation : vérifier d'abord en
   jeu (critère 9) ; si c'est le cas, couper les éclaboussures en conquête et en multijoueur tant qu'on ne sait pas
   lire le brouillard de guerre, garder l'arrêt par les toits.*
4. **Surfaces mouillées** : après le diagnostic, tenter une brillance « mouillée » sur les matières d'origine (avec
   restauration exacte), ou s'en tenir à l'assombrissement actuel par la lumière ? *Recommandation : décider sur la
   ligne `surfaces : …` ; sans propriété de brillance utilisable, abandonner (pas de remplacement de shaders).*
5. **Neige** : l'arrêter aussi sur les toits avec le même réglage (proposé) ? *Recommandation : oui, même règle pour la
   pluie et la neige ; un tapis de neige sur les toits reste une idée « plus tard » (`meteo.md:438-439`).*

## Décisions et mise en œuvre (13/12/2026)
- Réponses retenues (recommandations) : 1. ordre 1 puis 4 dans ce cycle ; 2. éclaboussures aux pieds **activées par
  défaut** ; 3. brouillard de guerre : **rien de spécial pour l'instant**, la ligne `effets pluie` journalise le mode de
  jeu ; **à vérifier en jeu (critère 9)** : si les gerbes dessinent un château caché en conquête, couper les
  éclaboussures en conquête et en multijoueur (garder l'arrêt par les toits) ; 4. surfaces mouillées : **non faites**
  dans ce cycle, ni l'écriture ni le diagnostic `[Météo] surfaces : …` (critère 15 : seule la ligne `effets pluie`
  et la ligne `couche du terrain` sont attendues) ; 5. **neige arrêtée aussi** par les toits (même réglage).
- Code : `mods/Meteo/MeteoGouttes.cs` (collision, sous-émetteurs, pas des personnages, bilan), appelé par
  `MeteoRendu.Piloter` (4 fois par seconde) et `MeteoRendu.Tick` ; nettoyage dans `MeteoRendu.Lacher` et `Restaurer`.
- Couche du terrain : lue sur le `MegaVoxelGeo` touché par le rayon du point visé, sinon par une recherche
  `FindObjectsOfType<MegaVoxelGeo>` toutes les 5 s tant qu'elle est inconnue (pendant la pluie seulement) ; en
  attendant, repli sur la couche du premier objet visé (ligne `couche du terrain : pas encore lue, repli …`).
- Incertitudes à lever en jeu : orientation du cône de la gerbe pour un sous-émetteur (gouttelettes censées partir vers
  le haut) ; numéro de la couche du terrain (s'il vaut 0 « Default », vérifier que plans de construction et objets du
  jeu sur cette couche n'arrêtent pas la pluie, critère 6) ; coût de la collision Medium (critère 14).

## Traces de pas mouillées (proposition, demande du 18/12/2026)
Demande de l'utilisateur : « ajouter, si possible, la trace des pas derrière les bricktrons sous la pluie (avec le même
effet d'eau qui tombe au sol que tu as déjà fait) ». Questions reprises dans `docs/QUESTIONS.md`, « Traces de pas
(Météo, 18/12) ». Même plugin, même version 0.1.0 (pas encore publiée).

### Problème / objectif joueur
Les éclaboussures aux pieds (effet 4) disent « il pleut sur ce Bricktron », mais elles disparaissent en une demi-seconde :
le passage ne laisse rien. **Après** : de près, une file d'empreintes sombres et humides suit chaque Bricktron qui marche
sous l'averse, avec une petite gerbe à chaque pas ; elles pâlissent et s'effacent en quelques secondes. On lit d'un coup
d'œil les allées et venues autour du dépôt ou du chantier. Sous la neige, les empreintes restent plus longtemps.
Purement décoratif, local, désactivable.

### Comportement d'origine (sources)
- Le jeu n'a **aucune empreinte ni décalque** : pas de `Projector` ni de système de décalques dans le code décompilé ;
  les effets de particules du jeu sont listés dans `notes/decompiled/firstpass-full/Brix.External.Factories/EffetsParticules.cs:5-29`
  (aucune trace au sol).
- **Pas des Bricktrons** : ils n'existent que par le son. Chaque métier a des sons Wwise `Footstep_<Métier>_Walk` /
  `_Run` (`work/Castle Story/…/SoundbanksInfo.xml`, vers les lignes 2269-2278) rangés dans
  `BricktronSoundEffects.FootstepWalk/FootstepRun` (`notes/decompiled/firstpass-full/Brix.Game.Audio/BricktronSoundEffects.cs:70-72`,
  affectés dans `BuilderAudio.cs:24-25`, `KnightAudio.cs:22-23`, etc.). Aucun code ne lit directement ces champs : les sons
  passent probablement par la recherche par nom (`BricktronSoundEffects.cs:136-151`), déclenchée par les **évènements
  d'animation** : `Brix.Game.AI.Behaviors.AnimationEventBoard.NewEvent(Object)` (privé) reçoit un `AnimationEvent`
  (objet avec `SoundEvent`, `SoundSwitchName`, `IsSwitchingOnSurface`, `IsBricktronSoundEffect`…) et le relaie par son
  signal `OnEvent`. Si les clips de marche portent un évènement « Footstep », c'est l'instant exact où le pied touche le
  sol. **À vérifier en jeu** (diagnostic ci-dessous).
- Météo 0.1.0 (effet 4) : `MeteoGouttes.TickPas` toutes les 0,5 s, au plus 30 `Locomotion4` à moins de 40 blocs du
  point visé, caméra à moins de 60 blocs (`mods/Meteo/MeteoGouttes.cs:342-368`) ; « marche » si déplacement > 0,4 bloc
  en 0,5 s (`MeteoGouttes.cs:432`) ; abri par rayon vers le haut gardé 2 s (`MeteoGouttes.cs:435`) ; gerbe émise dans
  « CsrMeteoGerbe » (`MeteoGouttes.cs:446-452`).

### Faisabilité : comment dessiner une empreinte
- **Projecteur Unity (`Projector`)** : écarté. Il faut un shader de projection (`Projector/Multiply` des Standard Assets,
  sans doute absent du build), il ne marche pas en rendu différé (chemin probable du jeu, `FogComponent.cs:44-49`), et
  chaque projecteur redessine tous les objets qu'il touche : 100 projecteurs = 100 passes de plus.
- **Décalques** : Unity 5.6 n'en a pas, le jeu non plus.
- **Retenu : petits plans posés à plat, tenus par un système de particules.** Un `ParticleSystem` « CsrMeteoEmpreintes »
  sous `CsrMeteo`, alignement **Monde** (`ParticleSystemRenderer.alignment = World`), chaque empreinte émise par
  `Emit(EmitParams, 1)` avec une **rotation 3D** qui la couche sur le sol et l'oriente dans le sens de la marche. Le
  système sert de **réserve sans allocation** : il gère lui-même la vie, le fondu et le recyclage (plafond =
  `maxParticles`). Une seule matière, un seul appel de dessin pour toutes les empreintes.
- **Texture** : une semelle ovale (16 × 24) générée une fois par le code, bords doux, comme la tache ronde de
  `MeteoRendu.CreerMateriau` ; aucun fichier ajouté. **Couleur** : sombre (noir-brun, alpha 0,25 à 0,3) × lumière
  ambiante, avec la matière alpha déjà trouvée par `MeteoRendu`. **Shader additif seulement** : impossible d'assombrir,
  donc pas d'empreintes (ligne de journal), les gerbes restent.
- **Pose** : un rayon vers le bas (2 blocs, depuis la hanche) sur le masque de la pluie (`MeteoGouttes.Masque` : blocs
  10, nature et terrain) donne le point et la normale ; empreinte à 0,02 bloc au-dessus (pas de scintillement), inclinée
  sur la normale (pentes, escaliers de blocs). Pas de sol touché : pas d'empreinte (échelle, pont de corde, saut).
  Alternance pied gauche / pied droit : décalage de ± 0,12 bloc perpendiculaire à la marche. Taille 0,18 × 0,28 bloc
  (à ajuster sur capture : la semelle d'un Bricktron).
- **Gerbe à chaque pas** : la même gerbe que l'effet 4 (« CsrMeteoGerbe », 1 à 2 gouttelettes, 2 à 3 sous l'orage),
  mais au moment de chaque empreinte, au point posé. Elle **remplace** l'émission périodique de l'effet 4 quand les
  traces sont actives (pas de double gerbe) ; si `TracesDePas` est désactivé, l'effet 4 reste comme aujourd'hui.

### Comportement visé : rythme des pas
- **Piste 1 (préférée) : évènement d'animation.** Postfix Harmony sur `AnimationEventBoard.NewEvent` : si l'évènement a
  un `SoundEvent` qui contient « Footstep », on note un pas pour le personnage propriétaire (le tableau
  d'évènements est porté par le personnage ; on le relie à son `Locomotion4` par une table remplie une fois par
  personnage suivi). Le postfix ne fait **rien** hors pluie/neige, hors des 30 personnages suivis, ou si la caméra est
  loin : un test de booléen, sans allocation. **Diagnostic** au premier épisode de pluie : `[Météo] traces de pas :
  évènements de pas reçus n/s (piste animation)` ; si aucun pas n'arrive en 10 s alors que des personnages marchent,
  bascule définitive sur la piste 2 pour la session.
  *Décision d'implémentation (18/12)* : les 10 s comptent le **temps de marche** (cumulé seulement quand des
  personnages suivis marchent), et pendant cette fenêtre de diagnostic seuls les évènements d'animation posent des
  empreintes (aucune par la distance, pour ne pas fausser le comptage) ; la fenêtre repart à zéro à l'arrêt de la météo
  ou au changement de scène si la décision n'est pas prise.
- **Piste 2 (repli) : distance parcourue.** Pour chaque personnage suivi, à 10 Hz : distance horizontale depuis la
  dernière empreinte ; à chaque **0,7 bloc** (0,9 en course, si le déplacement dépasse 4 blocs/s), une empreinte,
  positions interpolées sur le segment si plusieurs pas tombent dans le même intervalle (au plus 3 par passage).
  Arrêt (moins de 0,4 bloc en 0,5 s, même règle que `MeteoGouttes.cs:432`) : plus d'empreintes, le compteur repart à 0.
- Dans les deux cas, la liste des personnages suivis, le test d'abri (gardé 2 s) et la distance à la caméra sont ceux de
  l'effet 4 : aucun balayage supplémentaire.

### Règles et cas limites
- **Quand** : seulement pendant la pluie, l'orage ou la neige, avec intensité > 0,2 (au début et à la fin de l'averse,
  pas d'empreinte). Après la pluie : les empreintes vivantes finissent leur vie, aucune nouvelle (question T4 sur un
  sol qui reste humide quelques minutes).
- **Sous un toit** : rien (test d'abri de l'effet 4). **Pieds mouillés** : un Bricktron qui vient de l'averse et entre
  sous un toit laisse encore ses **3 premiers pas**, de plus en plus pâles (alpha × 0,6, 0,35, 0,15), puis plus rien ;
  il les retrouve en ressortant. Ne demande qu'un compteur par personnage suivi (question T2).
- **Vie** : `DureeTraces` (6 s) sous la pluie, fondu sur la deuxième moitié de la vie ; sous l'orage × 0,7 (l'averse
  lave plus vite). **Neige** : empreintes plus durables (× 3, soit 18 s), plus claires (gris-bleu, alpha 0,35 : le pied
  tasse la neige), **sans gerbe** (question T3).
- **Sol** : sur l'herbe, la terre, la roche et les blocs du château (créneaux, sols de cour). Pas sur l'eau (il n'y en a
  pas) ni dans le vide.
- **Personnages concernés** : tous les `Locomotion4` suivis (Bricktrons, chevaliers, et aussi Corruptrons et
  Mangeurs s'ils en ont un). Un Corruptron laisse donc des traces (cohérent, et lisible en défense). Les personnages
  portés par une brouette (Logistique) n'ont pas de déplacement propre : pas d'empreinte (la brouette n'en laisse pas,
  question T5). Sur une échelle : pas de sol sous les pieds, rien.
- **Pause** : empreintes figées. **Vitesse x4** : la vie suit le temps de jeu ; le plafond empêche l'explosion.
- **Brouillard de guerre** : des empreintes dans une zone non explorée trahiraient des ennemis. Les traces ne sont
  posées que pour des personnages **à moins de 40 blocs du point visé**, mais ce n'est pas une garantie : même
  vérification que le critère 9, même décision (couper en conquête si c'est le cas). Recommandation de mise en œuvre :
  ne poser des empreintes que pour les personnages dont le rendu est visible (`Renderer.isVisible` du modèle), ce qui
  suit le brouillard de guerre si le jeu cache les modèles des ennemis non vus.
- **Changement de scène** : système arrêté et vidé (`MeteoRendu.Lacher`), tables de personnages oubliées.

### Budget
- **200 empreintes** simultanées au plus en qualité haute, **100** en qualité basse (`terrainLodQuality < 2`) ; au-delà,
  Unity recycle les plus anciennes (comportement voulu : on perd les plus pâles). Neige : même plafond.
- Seulement si la caméra est à **moins de 60 blocs** du point visé (règle de l'effet 4) et pour **30 personnages** au
  plus à moins de 40 blocs.
- **Rayons** : un par empreinte, au plus **60 par seconde** (au-delà, l'empreinte est posée à la hauteur du pied sans
  inclinaison).
- **Aucune allocation** : `EmitParams` réutilisé, tables de personnages à taille fixe (30 entrées, réutilisées), texture
  et matière créées une fois, postfix sans fermeture ni boxing.
- Coût visé : moins de 0,05 ms par image en plus de l'effet 4 (mesure Diag avec 30 Bricktrons qui marchent sous l'orage).
- Rien du tout hors pluie et neige : système arrêté, postfix réduit à un test.

### Réglages (F1, section `Rendu`, locaux)
| Section | Clé | Défaut | Valeur d'origine (0.1.0, jeu d'origine) | Plage | Portée |
|---|---|---|---|---|---|
| `Rendu` | `TracesDePas` | `true` | `false` | bool | L |
| `Rendu` | `DureeTraces` | `6` | sans objet | 2 à 15 s (neige × 3) | L |
| `Rendu` | `TracesSurNeige` | `true` | aucune (jeu d'origine) | bool | L |

- `TracesDePas` : « Les personnages qui marchent sous la pluie ou la neige laissent des empreintes humides qui s'effacent
  en quelques secondes, avec une petite gerbe d'eau à chaque pas (de près seulement). Désactivé (jeu d'origine) : pas
  d'empreintes. Réglage local. »
- `DureeTraces` : « Durée de vie d'une empreinte sous la pluie, en secondes (plus courte sous l'orage, trois fois plus
  longue dans la neige). Réglage local. »
- `DensiteParticules = 0` coupe aussi les empreintes. `TracesDePas` ne dépend pas de `Eclaboussures` (les empreintes
  restent si les gerbes sont coupées ; la gerbe du pas suit alors `Eclaboussures = 0` : pas de gerbe).
- `TracesSurNeige` (ajout du 18/12, retour en jeu « sur une map avec de la neige, je ne vois pas les traces ») : « Les
  personnages qui marchent sur un sol enneigé (bloc de neige) y laissent des empreintes enfoncées, bleutées, par tous les
  temps, même sans neige qui tombe ; elles durent comme les traces dans la neige et ne font pas d'éclaboussure (de près
  seulement). Jeu d'origine : aucune. » Sans effet si `TracesDePas` est désactivé.
- Noms affichés : « Traces de pas », « Durée des traces », « Traces sur sol enneigé ». EN : « Footprints », « Footprint
  duration », « Footprints on snowy ground ».

### Sol enneigé (ajout du 18/12, réponse à T3)
- Un bloc est « de neige » si sa surface est `VoxelSurface.Snow` ou si le nom de sa clé contient « Snow »
  (`Blocks.Snow_Block`). Le biome n'y est pour rien : une carte peut renvoyer `GetBiomeType() = Green` avec un sol
  enneigé ; le tirage de la météo n'en tient pas compte (inchangé).
- Case lue (convention du jeu : blocs centrés sur des entiers, `XYZ.FromVector3` arrondit) : le support des pieds est
  `XYZ.Round(x, y - 0,5, z)` ; s'il n'est pas de neige, la case au-dessus compte seulement si c'est une couche de neige
  partielle (`IsPartialBloc` ou `IsTerrainOverlay`). Le bloc sous le support n'est jamais lu : un plancher posé sur la
  neige ne laisse pas d'empreinte. Après 5 erreurs de lecture, le sol enneigé est ignoré jusqu'au niveau suivant.
- Lecture : le bloc sous le point visé par la caméra est sondé une fois par seconde (seulement hors précipitations) ; tant
  qu'une neige au sol a été vue depuis moins de 30 s (sous ce point ou sous un marcheur), les personnages proches sont
  suivis et le bloc sous les pieds de chaque marcheur visible est relu au plus toutes les 0,5 s. Chaque appel à
  `Voxel.GetBlockInfo` (une ou deux cases, sonde comprise) compte dans un budget de 30 lectures par seconde (nature du
  bloc gardée par identifiant, oubliée à chaque niveau). Sans neige vue, aucun balayage hors pluie.
- Empreinte : gris bleuté plus sombre et plus marqué (alpha 0,5) que la trace de la neige qui tombe, un peu plus grande,
  durée « neige » (`DureeTraces` × 3), ni gerbe ni « pieds mouillés » (la neige garde l'empreinte, à couvert ou non). Sous
  la pluie, un marcheur sur la neige laisse la même empreinte enfoncée, sans gerbe.
- Mêmes règles qu'ailleurs : modèle visible et dans la vision du joueur, personnage porté exclu, 200 empreintes au plus,
  60 rayons par seconde, caméra à moins de 60 blocs. Le diagnostic de la piste animation (10 s de marche) se fait aussi
  sur la neige, hors pluie.

### Textes visibles
Aucun texte en jeu, seulement les libellés F1 ci-dessus.

### Multijoueur, sauvegardes, performances
- **Purement local** : rien sur le réseau, aucun numéro de message. Chaque joueur dessine les empreintes des
  personnages qu'il voit, d'après la météo reçue de l'hôte. Le postfix sur `AnimationEventBoard` est passif (il ne
  change ni l'évènement ni le son) et tourne aussi chez l'invité.
- **Sauvegardes** : rien de sauvé, rien d'écrit dans le monde (particules `DontSave`).
- **Performances** : voir « Budget ».

### Journal attendu
- Au chargement, ajouté à la ligne `effets pluie : …` : `…, traces de pas oui (plafond 200, piste animation|distance,
  sol enneigé oui|non)`
  ou `traces de pas non : shader additif`.
- À la première pluie : `[Météo] traces de pas : évènements de pas reçus 7,5/s (piste animation)` ou
  `[Météo] traces de pas : aucun évènement de pas en 10 s, repli sur la distance parcourue.`
- À la première neige vue de chaque niveau : `[Météo] traces de pas : sol enneigé détecté (bloc Snow_Block, id n,
  surface Snow) ; personnage|sonde caméra : pieds y = 12,50, bloc y = 12 (support|couche partielle au-dessus du
  support).` (la différence pieds/bloc d'environ 0,5 confirme l'arrondi).
- Avec `JournalDetaille`, en fin d'épisode : la ligne `éclaboussures : …` gagne `empreintes max n, rayons max n/s`.
  *Décision d'implémentation (18/12)* : ce bilan n'est écrit qu'en fin d'épisode de **pluie ou d'orage** (la ligne
  `éclaboussures` n'existe pas pour la neige) ; les traces dans la neige n'ont pas de bilan propre.

### Critères d'acceptation (suite de la numérotation de la fiche)
18. Sandbox, `ForcerMeteo = Pluie`, zoom rapproché sur des Bricktrons qui marchent : une file d'empreintes sombres,
    alternées gauche/droite et orientées dans le sens de la marche, apparaît derrière chacun ; une petite gerbe d'eau
    jaillit à chaque empreinte. Les empreintes pâlissent et ont disparu en 6 s environ.
19. Les empreintes sont posées à plat sur l'herbe, la roche et les blocs (cour, créneaux), suivent les pentes, ne
    scintillent pas et ne flottent pas en l'air ; aucune dans le vide ni sur une échelle.
20. Un Bricktron à l'arrêt ne laisse pas de nouvelle empreinte. Sous le toit du critère 2 : au plus 3 empreintes de
    plus en plus pâles en entrant, puis plus rien.
21. Orage : empreintes qui s'effacent un peu plus vite qu'à la pluie ; neige forcée (carte d'hiver) : empreintes plus
    claires, sans gerbe, qui restent environ 18 s.
22. Début ou fin d'averse (intensité faible) et temps clair, hors sol enneigé : aucune empreinte nouvelle ; les
    dernières finissent de s'effacer.
23. Dézoomer au-delà de 60 blocs : plus de nouvelles empreintes. Groupe de 50 Bricktrons qui marchent : jamais plus de
    200 empreintes (ligne `JournalDetaille`), les plus anciennes disparaissent en premier.
24. `TracesDePas = false` : plus d'empreintes, et les éclaboussures aux pieds de l'effet 4 reviennent comme avant
    (critère 10). `DureeTraces = 2` puis `15` : différence visible, sans relancer la partie.
25. Le journal indique la piste utilisée (`piste animation` ou `repli sur la distance parcourue`) et la fréquence des pas
    reçus ; avec la piste animation, les gerbes tombent au moment où le pied touche le sol (à vérifier à l'œil, au
    ralenti si possible).
26. Multijoueur : l'invité voit les empreintes chez lui ; aucune nouvelle ligne réseau ; aucun son de pas modifié ni
    manquant chez l'hôte ou l'invité.
27. Mesure Diag, 30 Bricktrons sous l'orage, zoom rapproché : moins de 0,05 ms par image en plus par rapport aux seules
    éclaboussures ; aucune ligne `Exception` liée à `[Météo]` ou à `AnimationEventBoard`.
28. Conquête : en même temps que le critère 9, noter si des empreintes apparaissent dans une zone non explorée.
29. Sol enneigé par temps clair (carte au sol de neige, même de biome `Green`, aucune météo en cours) : zoom rapproché
    sur des Bricktrons qui marchent sur la neige, une file d'empreintes enfoncées gris bleuté apparaît, sans gerbe, et
    reste environ 18 s ; le journal écrit une fois « traces de pas : sol enneigé détecté (bloc …) », puis la ligne de
    piste (animation ou distance) après 10 s de marche. En quittant la neige pour l'herbe : plus d'empreintes.
    Un plancher posé sur la neige : pas d'empreinte. `TracesSurNeige = false` : plus rien par temps clair. Pas d'image saccadée (mêmes plafonds qu'au critère 23).

### Questions ouvertes (traces de pas)
- **T1. Activées par défaut ?** *Recommandation : oui (de près seulement, coût faible, désactivable), et elles
  remplacent la gerbe périodique de l'effet 4 par une gerbe à chaque pas.*
- **T2. Pieds mouillés sous un toit** (3 empreintes qui pâlissent en entrant) ? *Recommandation : oui, c'est ce qui rend
  l'effet crédible, pour presque rien.*
- **T3. Neige** : empreintes plus durables (18 s), claires, sans gerbe, pendant la neige seulement ? *Recommandation :
  oui ; des empreintes sur une carte d'hiver par temps clair ou sur un tapis de neige restent pour plus tard, avec le
  « tapis de neige » de `meteo.md`.*
- **T4. Sol humide après la pluie** : continuer à laisser des empreintes pâles pendant 1 à 2 min après l'averse ?
  *Recommandation : non pour l'instant (garder une règle simple : il pleut ou il neige) ; à reconsidérer avec les
  surfaces mouillées (effet 2).*
- **T5. Brouette et Corruptrons** : les ennemis laissent aussi des traces (oui, proposé) ; la brouette laisserait-elle
  deux sillons ? *Recommandation : ennemis oui ; pas de sillons de brouette (Météo est autonome et ne connaît pas
  Logistique).*
- **T6. Brouillard de guerre** : si des empreintes trahissent des ennemis non vus, les couper en conquête ?
  *Recommandation : ne poser d'empreintes que pour les modèles visibles (`isVisible`) ; vérifier au critère 28, et
  couper en conquête si cela ne suffit pas.*

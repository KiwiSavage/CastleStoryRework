# Rails et wagons

Plugin : **Logistique** (même cycle que `brouette-menu.md`). Nouvelles clés : plans `Blueprints.CsrRail`,
`Blueprints.CsrRailPente`, `Blueprints.CsrWagon` ; objets `ObjetsDynamiques.CsrRail…`, `ObjetsDynamiques.CsrWagon` ;
tag de roue « CsrWagon ». S'appuie sur la brouette (`mods/Logistique/Brouette.cs`) : à faire **après**
`brouette-menu.md`.

## Problème / objectif joueur
Une mine loin du château = des dizaines d'allers-retours à pied, un bloc par voyage. La brouette aide sur 20-30 cases,
mais pas pour une carrière à 80 cases. Le joueur veut **organiser** un flux : poser une voie, voir un wagon plein de
pierres rouler vers le stockage. Avant : file indienne de Bricktrons chargés. Après : quelques ouvriers chargent le
wagon à la mine, un seul le pousse, il se vide au bout de la voie. Effet attendu : sentiment d'avoir bâti une
infrastructure, lisible d'un coup d'œil (la voie montre le trajet).

## Comportement d'origine (sources)
- **Jeu d'origine** : aucun transport collectif ; chaque Bricktron porte un objet (`Labor`, `Portage`). La palette
  (`Blueprints.Pallet`) est un stockage fixe.
- **Brouette (Logistique)** : clone de palette poussé par un ouvrier (`Brouette.cs:421-510`, `CreateBarrow`,
  `CreateBarrowBp` : 3 planches + 1 rondin) ; rangement proposé aux porteurs par postfix `Labor.BestRecepteurToStore`
  (`BestPostfix`, `:820-880`) ; vidage au stockage hôte (`:1150-1320`, `Vider` : `VaVider → Vidage → Dechargement`) ;
  évitement des escaliers par `SearchPathRequest.BranchEvaluator.CanCross` (`Init`, `:336-419`) ; position
  synchronisée par `BrouetteNet` (message n° 9431, 6/s, `mods/Logistique/BrouetteNet.cs:1-50`).
- **Déplacement guidé** : l'échelle déplace un Bricktron hors du calcul de chemin et neutralise
  `Locomotion4.PathBlockedAt`, `ComputeAnimatorMotion`, `CheckSnapToFloor` pendant l'escalade
  (`mods/Logistique/EchelleChemin.cs:1-95`, prefix `SkipWhileClimbing`).
- **Liens de chemin** : `mods/AI/LiensChemin.cs` (`SourceLiens`, `AjouterBranche`, `MarquerSale`).
- **Pose par glisser** : ponts de corde (`RopeBridgePlacementFitter`, `Blueprints.RopeBridgePlacement`) ; non repris en V1.

## V1 (cette version)
### Rails
- Structure de **1 case**, posée sur un bloc plein, **traversable** (on marche dessus, comme une palette vide).
  Coût : 1 planche + 1 fer. Construite par les ouvriers comme toute structure (plan fantôme).
- **Liaison automatique** aux rails voisins (4 directions horizontales) : droit, virage à 90° ou fin de voie, choisi à
  l'affichage. Un rail avec 3-4 voisins est affiché en croisement mais **n'aiguille pas** en V1 : le wagon va tout
  droit s'il peut, sinon il s'arrête (message dans le journal).
- **Pente** : plan séparé `CsrRailPente`, posé sur une marche (1 bloc de dénivelé sur 1 case), orientable.
- **Voie** = suite connexe de rails. Ses deux extrémités sont des **terminus**.

### Wagon
- Clone de palette (comme la brouette), capacité 24 objets (réglable), posé sur un rail. Coût : 6 planches + 2 fer.
- **Chargement** : à l'arrêt à un terminus, le wagon est proposé comme rangement aux porteurs proches (même postfix que
  la brouette, `BestPostfix`) si sa voie mène plus près d'un stockage que le porteur.
- **Départ** : quand il atteint le seuil (`SeuilWagon`, 16) ou après 30 s sans dépôt, un ouvrier libre vient le
  **pousser** jusqu'à l'autre terminus : déplacement guidé case par case le long des rails (vitesse de marche
  x 1,2), animation de poussée de la brouette.
- **Déchargement** : au terminus d'arrivée, routine de vidage de la brouette (`Vider`, stockage le plus proche avec de
  la place) ; si aucun stockage n'est à moins de `DistanceStockage` (12 cases), les objets restent dans le wagon et il
  attend. Puis l'ouvrier le ramène vide au terminus de départ et retourne à son travail.
- **Roue** (tag « CsrWagon ») : « Partir maintenant », « Vider », « Attendre qu'il soit plein » (mêmes boutons que la
  brouette, `brouette-menu.md`), exclusions de ressources comme la palette.
- Cas limites : rail détruit sous le wagon ou devant lui → le wagon s'arrête, l'ouvrier est libéré, le wagon reste un
  stockage ; un Bricktron ou ennemi sur la voie → le wagon attend (au plus 10 s) puis passe à travers (pas de
  collision) ; wagon posé hors rail → refusé (plan fantôme rouge).

### Repoussé en V2
Aiguillages commandés par la roue ; pose par glisser (modèle `RopeBridgePlacementFitter`) ; wagons sans pousseur
(pente, cheval, mécanisme) ; trains de plusieurs wagons ; transport de Bricktrons ; quais/gares avec chargement
automatique depuis un stockage ; pentes de plus d'un bloc ; ponts de rails au-dessus du vide.

## Points techniques (pour le développeur)
1. **Plans et objets** : clones de `Blueprints.Pallet` / `ObjetsDynamiques.Palette` (`Factory.AddAsset<CloneTemplate>`,
   `Fabrique.Retag/EnsurePool/FixNetworkId`), comme `CreateBarrowBp`. Maillage du rail généré à l'exécution (traverses
   = planches, rails = texture de fer), 4 variantes (droit, virage, fin, croisement) choisies par un composant
   `RailCsr` qui relit ses voisins à la pose et à la destruction d'un voisin. Groupe de construction : `Meta_Structure.lua`
   (groupe 1, avec la brouette) par superposition.
2. **Réseau de voies** : registre statique des rails (`Dictionary<XYZ, RailCsr>`), recalculé seulement aux
   constructions/destructions ; voie = parcours en largeur jusqu'aux terminus.
3. **Déplacement** : composant sur l'ouvrier (copie du mouvement d'escalade) ; prefix `SkipWhileClimbing`-like sur
   `Locomotion4.PathBlockedAt`, `ComputeAnimatorMotion`, `CheckSnapToFloor` (`EchelleChemin.cs`) ; le wagon suit l'ouvrier
   avec le code de poussée de la brouette (états à ajouter : `VaPousser`, `Roule`, `Decharge`, `Revient`).
4. **Logistique** : `Labor.BestRecepteurToStore` (postfix existant de la brouette) étendu aux wagons ; choix d'ouvrier
   par `OuvrierLibre` (`Brouette.cs:1182`) ; stockage par `StockagePour` (`:1211-1265`).
5. **Chemin** : les rails ne changent pas le calcul de chemin des Bricktrons en V1 (traversables, pas de liens).

## Réglages (F1, plugin Logistique, section `[Rails et wagons]`)
| Clé | Défaut | Jeu d'origine | Plage | Effet |
|---|---|---|---|---|
| `Activer` | true | false | bool | Plans rails/pente/wagon dans le menu de construction |
| `CapaciteWagon` | 24 | — | 8-64 | Objets transportés |
| `SeuilWagon` | 16 | — | 0-64 | Départ automatique (0 = seulement plein ou ordre « Partir ») |
| `DelaiDepart` | 30 | — | 0-300 s | Départ après ce délai sans dépôt (0 = jamais) |
| `VitessePoussee` | 1.2 | — | 0.5-3 | Multiplicateur de la vitesse de marche du pousseur |
| `DistanceStockage` | 12 | — | 4-40 cases | Distance max. d'un stockage au terminus pour décharger |

## Textes visibles
| Clé | FR | EN |
|---|---|---|
| `##structure_csr_rail` | Rail | Rail |
| `##structure_csr_rail_text` | Voie pour les wagons. Se relie aux rails voisins. | Track for carts. Connects to nearby rails. |
| `##structure_csr_railpente` | Rail en pente | Sloped rail |
| `##structure_csr_wagon` | Wagon | Mine cart |
| `##structure_csr_wagon_text` | Chargé à un bout de la voie, poussé par un ouvrier, vidé à l'autre bout. | Loaded at one end, pushed by a worker, emptied at the other end. |
| `##gamemenu_wagon_partir` | Partir maintenant | Leave now |
| (reprises de la brouette) | Vider / Attendre qu'il soit plein / Vider dès que possible | Empty / Wait until full / Empty when idle |
| message | Le wagon doit être posé sur un rail. | The cart must be placed on a rail. |

## Multijoueur, sauvegardes, performances
- **Multijoueur** : wagons pilotés par l'hôte (comme les brouettes) ; position synchronisée par `BrouetteNet` étendu
  (même message n° 9431, nouveau type d'objet) ; ordres de roue hôte seulement en V1. Tous les joueurs doivent avoir
  le plugin.
- **Sauvegardes** : rails et wagons sont des objets clonés sauvegardés par le jeu (contenu du wagon comme une palette) ;
  l'état de trajet ne l'est pas : au chargement, un wagon en route est posé là où il est et repart avec un nouvel
  ouvrier. Sans le plugin : objets inconnus (risque à vérifier, comme pour la brouette).
- **Performances** : registre des rails mis à jour aux seuls événements de construction ; un wagon en mouvement =
  un déplacement guidé (pas de calcul de chemin) ; cible : 10 wagons et 500 rails sans baisse d'images mesurable (Diag).

## Journal attendu
- `Patch OK : Rails et wagons (plans, voies, poussée)`.
- `Voie <id> : n rails, terminus (x,y,z) – (x,y,z)` à chaque changement ; `Wagon <id> : départ (n objets)`,
  `arrivé`, `déchargé`, `retour`, `arrêt : rail manquant (x,y,z)`.

## Critères d'acceptation
1. Le menu de construction propose Rail, Rail en pente, Wagon avec leur coût ; les ouvriers les construisent.
2. Une ligne de rails posés un par un s'affiche comme une voie continue ; un coude à 90° s'affiche en virage.
3. Une pente posée sur une marche relie deux voies de niveaux différents ; le wagon la monte et la descend.
4. Un wagon ne peut pas être posé hors d'un rail (fantôme rouge, message).
5. Des Bricktrons qui minent près d'un terminus déposent leurs blocs dans le wagon.
6. Au seuil (16) ou après 30 s sans dépôt, un ouvrier pousse le wagon le long des rails jusqu'à l'autre terminus,
   sans quitter la voie.
7. À l'arrivée, le contenu est vidé dans le stockage le plus proche ; le wagon revient vide au départ.
8. Rail détruit pendant le trajet : le wagon s'arrête, l'ouvrier repart travailler, aucune erreur.
9. Roue du wagon : « Partir maintenant » fait partir un wagon non plein ; « Vider » et « Attendre qu'il soit plein »
   se comportent comme pour la brouette.
10. Sauvegarder avec un wagon chargé, recharger : wagon et contenu présents, il reprend son service.
11. Multijoueur : l'invité voit le wagon rouler de façon fluide ; aucune erreur dans son journal.
12. `Activer = false` : plans absents du menu ; objets existants inertes mais conservés.
13. Journal : `Patch OK`, une ligne par voie modifiée et par étape de trajet, aucune exception.

## Risques
- Déplacement guidé + poussée = deux mécanismes existants combinés : risque de glissements visuels sur les virages.
- Proposer le wagon comme rangement peut détourner les porteurs du stockage proche : à limiter (wagon seulement si
  la voie rapproche du stockage).
- Taille de la fonctionnalité : à découper en deux livraisons (rails + wagon manuel, puis départ automatique).

## Questions ouvertes pour l'utilisateur
1. **Qui fait avancer le wagon en V1 ?** Recommandation : un ouvrier qui le pousse (lisible, réutilise la brouette) ;
   roulage par gravité ou traction en V2.
2. **Aiguillages en V1 ?** Recommandation : non ; voies simples à deux terminus. Aiguillages commandés par la roue en V2.
3. **Pose rail par rail ou par glisser ?** Recommandation : rail par rail en V1 (plan d'une case, comme les blocs avec
   le glisser déjà offert par le jeu pour les structures s'il marche) ; glisser dédié en V2.
4. **Chargement : porteurs de passage ou ouvriers assignés au wagon ?** Recommandation : porteurs de passage (comme la
   brouette), pas de nouveau métier.
5. **Déchargement : dans le stockage proche par un ouvrier, ou le terminus d'arrivée devient lui-même un stockage ?**
   Recommandation : vidage dans le stockage le plus proche (routine de la brouette), à 12 cases maximum.
6. **Les Bricktrons peuvent-ils monter dans le wagon ?** Recommandation : non (V2 éventuelle).
7. **Capacité et coûts ?** Recommandation : wagon 24 objets, 6 planches + 2 fer ; rail 1 planche + 1 fer.
8. **Le wagon bloque-t-il le passage sur la voie ?** Recommandation : non, pas de collision (évite les blocages de
   Bricktrons).

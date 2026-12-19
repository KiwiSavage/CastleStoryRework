# Ennemis (mod « Enemies »)

Statut : fiche de design, V1 à implémenter. Plugin de contenu `fr.kiwisavage.castlestoryrework.ennemis` (dossier
`mods/Ennemis/`, nom affiché « Enemies »), dépendant de l'IA. Apparence à détailler par le character-designer ;
cette fiche reste mécanique. Demande : `docs/ROADMAP.md`, « Prochaine mise à jour ».

## Problème / objectif joueur

- **Avant** : en Invasion et en Conquête, toutes les menaces marchent. Un mur fermé et quelques archers suffisent ;
  les tours, toits et arbalétriers n'ont pas d'intérêt particulier, et la défense devient routinière après quelques vagues.
- **Après** : des **Voltrons** (monstres volants) passent au-dessus des murs, plongent sur les Bricktrons isolés et les
  blocs du sommet. Le joueur doit couvrir le ciel : archers sur les tours, toits, arbalétriers. Une menace
  différente, lisible de loin (silhouette dans le ciel, son), qui donne du sens à la verticalité du château.

## Comportement d'origine (sources)

- Corruptron : `CombatAggro` 0,33, `RaidProjectAggro` 3, pas d'endurance, peut sauter et se frayer un chemin, griffe
  `Accessories.CorruptronClaw`, dégâts aux blocs `BlockBreaking × CombatRules.UnitToVoxelDamageMultiplier`
  (`notes/decompiled/firstpass-full/Brix.Game.AI/Corruptron.cs`). Biftron : taille 1,9, poing, ne court pas (`Biftron.cs`).
  Crawler : `CanClimbWall() = vrai`, `CanBreakVoxels() = faux` (`Crawler.cs`) — seul ennemi existant qui sort du sol.
- Types fermés : `Occupation.Type` {Builder, Knight, Archer, Corruptron, Biftron, Minitron, Magitron, Unassigned, Crawler}
  (`Brix.Game.AI/Occupation.cs`) ; ajouter un type casserait sauvegardes et Lua.
- Vagues : `DoWaveSpawns` (serveur seul) crée un `fy_RaidProject` pour la faction corrompue, balise sur le cristal,
  choisit un preset sous budget (`RaidPresets.GetUnderBudget`) (`work/Castle Story/Info/Lua/Gamemodes/invasion/invasion.lua:177-236`) ;
  presets `Raid1..Raid24` de paires {nombre, `Characters.X`} et coûts (`invasion/RaidPresets.lua:133-154`) ;
  coûts Conquête : Corruptron 3, Biftron 12, Minitron 1,5, Magitron 18 (`conquest/config.lua:41-66`) ; attaques
  Conquête `Raid.SendPlayerAttack` (`conquest/Raid.lua:131-168`).
- Vol existant : la **luciole** (`Firefly`) vole sans chemin : `TravelTo`, `DashTo`, `WanderAround`,
  `TerrainCollisionCheck`, `CrystalCollisionCheck`, mouvement répliqué par `movementSource/movementTarget`
  (`notes/map/Assembly-CSharp-firstpass.tsv:21107-21200`). Ne jamais cloner `Firefly` ni son `NetworkIdentity` pour un
  visuel : cela fait apparaître des Bricktrons (`docs/design/mage-batisseur.md`).
- Projectiles : `KinematicProjectile`, `ProjectileAttack`, `AttackCharacterGoal` (`Brix.Game.AI/`) ; les archers visent
  des cibles `Labor` (`types/Labor.cs:792-795`, `GetClosestEnemies`).

## Comportement visé — V1 (le Voltron)

1. **Unité** : un Corruptron (type `Corruptron` conservé pour les sauvegardes et le Lua) porteur d'un composant
   `CsrVolant`. Il garde PV, faction, ciblage et dégâts du Corruptron ; seule la locomotion change. Coût de vague :
   **4** (entre Corruptron 3 et Biftron 12).
2. **Apparence proposée** (assets existants) : corps de Minitron réduit (0,8), teinte corrompue violette, particules de
   cristal corrompu en traînée, battement simulé par une oscillation verticale ; vol à 8-12 blocs au-dessus du sol.
   Son d'apparition : celui du Corruptron, plus aigu. Le character-designer fixera la version finale.
3. **Vol** (hôte) : sans recherche de chemin. Le Voltron vole en ligne droite vers sa cible à altitude de croisière
   (au-dessus du bloc le plus haut sur sa route + 3), évite le terrain par `TerrainCollisionCheck`-like (montée si
   obstacle). Vitesse `VitesseVol` (défaut 6 m/s, un peu plus qu'un Bricktron qui court).
4. **Cibles**, par ordre : (a) Bricktron **sans toit** au-dessus de lui dans `RayonCible` (16 blocs) — priorité aux
   isolés (aucun allié à 4 blocs) ; (b) sinon bloc **exposé du sommet** du château le plus proche de la balise de raid ;
   (c) sinon le cristal visé par la vague. Un Bricktron sous un toit (bloc plein au-dessus, à 6 blocs maximum) n'est
   jamais ciblé : **les toits protègent**, c'est la règle à retenir pour le joueur.
5. **Attaque** : piqué jusqu'au contact, 1 coup de griffe (dégâts du Corruptron), puis remontée et nouveau piqué après
   3 s. Contre un bloc : se pose dessus, frappe `DegatsBlocs`× la valeur du Corruptron, repart si attaqué.
6. **Vulnérabilité** : en vol, touchable par flèches et carreaux comme une unité au sol (les archers le ciblent dans
   leur rayon habituel) ; posé, aussi au corps à corps. PV : 60 % d'un Corruptron. À la mort, chute et disparaît
   comme un Corruptron (même effet).
7. **Apparition** : ajouté aux presets de vague par superposition Lua (`invasion/RaidPresets.lua`, attaques joueur
   de `conquest/Raid.lua`) à partir de la vague `PremiereVague` ; jamais plus de `PartVolants` % du budget d'une vague.
   Avec Météo : pendant un orage, ×1,5 sur la part de volants (`invasion.lua:185`, idée de `docs/design/meteo.md`).
8. **Cas limites** : un Voltron qui perd toute cible rejoint la balise du raid et tourne autour ; un raid vide se
   détruit (comportement du `RaidProject`, `Brix.Game.AI/RaidProject.cs`) ; jamais d'atterrissage dans l'eau ni sous
   un plafond ; une herse ou un pont-levis (Logistique) ne l'arrête pas.

## V2

- **Crawler en vague** : remettre en jeu l'ennemi grimpeur existant (`Crawler`) dans les presets, avec dégâts aux
  blocs (aujourd'hui `CanBreakVoxels` faux), pour punir les murs sans créneaux.
- **Porteur** : Voltron lourd qui dépose un Corruptron sur un rempart (clone, taille 1,3).
- **Baliste** : défense dédiée (clone de l'atelier d'arbalétrier ou d'une tour), à concevoir avec Logistique.

## Réglages (F1, section « Ennemis »)

| Section | Clé | Défaut | Jeu d'origine | Plage | Portée |
|---|---|---|---|---|---|
| Ennemis | `Volants` | vrai | faux (aucun volant) | vrai/faux | H |
| Ennemis | `PremiereVague` (n° de vague) | 4 | 0 | 0-50 | H |
| Ennemis | `PartVolants` (% du budget max) | 25 | 0 | 0-100 | H |
| Ennemis | `CoutVolant` (budget) | 4 | — | 1-20 | H |
| Ennemis | `VitesseVol` (m/s) | 6 | — | 2-15 | H |
| Ennemis | `RayonCible` (blocs) | 16 | — | 4-40 | H |
| Ennemis | `DegatsBlocs` (× Corruptron) | 1 | — | 0-5 | H |
| Ennemis | `BonusOrage` (×, 0 = ignorer Météo) | 1,5 | 0 | 0-3 | H |
| Ennemis | `MaxVolants` (simultanés, 0 = illimité) | 20 | 0 | 0-100 | H |

## Textes visibles

| Clé | FR | EN |
|---|---|---|
| Nom de l'unité | Voltron | Voltron |
| Alerte première apparition | Des créatures volantes approchent ! Abritez vos Bricktrons sous des toits. | Flying creatures incoming! Shelter your Bricktrons under roofs. |

## Multijoueur, sauvegardes, performances

- **Hôte** : vol, ciblage et dégâts tournent sur l'hôte (comme toute l'IA corrompue, `Corruptron` = FreeAgent).
  La position est répliquée par le transform réseau du Corruptron ; si elle saccade, message UNet n° **9434**
  (cible et altitude, 4 fois par seconde) pour interpoler côté client.
- **Sauvegardes** : un Voltron est un Corruptron sauvegardé normalement ; un marqueur `CsrVolant` (données à part,
  identifiant de l'unité) le rend volant au rechargement. Sans le mod : il redevient un Corruptron au sol, sans erreur.
- **Performances** : pas de recherche de chemin (moins cher qu'un Corruptron) ; un rayon de sol par Voltron et par
  0,25 s pour l'altitude ; plafond `MaxVolants`.

## Journal attendu

- `Patch OK : Ennemis.RaidPresets` ; `Ennemis : vague 6, 3 volants sur 12 unités (orage ×1,5)`.
- `Ennemis : 2 volants rechargés`.

## Critères d'acceptation

1. En Invasion, à partir de la vague 4, des créatures volent au-dessus du relief et franchissent les murs sans les casser.
2. Un Bricktron seul dehors est attaqué en piqué ; un Bricktron sous un toit n'est jamais visé.
3. Les archers et arbalétriers tirent sur les volants et peuvent les abattre ; posés, les chevaliers les frappent.
4. Sans Bricktron exposé, un volant se pose sur un bloc du sommet et l'endommage.
5. La part de volants ne dépasse jamais 25 % du budget de la vague (journal) ; avec Météo, elle augmente pendant un orage.
6. Aucun volant ne traverse le terrain ni ne reste bloqué dans une falaise.
7. Sauvegarde/rechargement en pleine vague : les volants volent toujours.
8. En multijoueur, un client voit les volants se déplacer de façon fluide, aux mêmes positions que l'hôte.
9. `Volants` = faux : vagues identiques au jeu d'origine.
10. Sans le plugin, une sauvegarde avec volants se charge ; ce sont des Corruptrons au sol.

## Risques

- Locomotion : le Corruptron s'appuie sur `Locomotion4` et le chemin ; il faut la neutraliser proprement pour le Voltron
  (patch des déplacements limité aux porteurs de `CsrVolant`).
- Ciblage des archers en hauteur : vérifier que les tirs atteignent une cible à +10 blocs.
- Frustration : un volant inaccessible et invincible serait injuste ; d'où PV réduits et règle des toits.

## Questions ouvertes

1. Nom de l'unité ? *Recommandation : « Voltron » en V1 (nom de travail), validé par le character-designer.*
2. Volants aussi en Conquête et en Sandbox ? *Recommandation : Invasion et attaques de Conquête ; jamais en Sandbox sans ennemis.*
3. Les volants cassent-ils des blocs ? *Recommandation : oui, seulement les blocs exposés du sommet, à force de Corruptron.*
4. Les toits protègent-ils totalement ? *Recommandation : oui, règle simple et lisible qui donne une parade au joueur.*
5. Activer le Crawler (grimpeur existant) dès la V1 ? *Recommandation : non, V2, après avoir validé les volants.*

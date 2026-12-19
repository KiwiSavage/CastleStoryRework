# Rival (mode contre une faction IA, mod « Rival »)

Statut : fiche de design, V1 réduite à implémenter. Plugin `fr.kiwisavage.castlestoryrework.rival` (dossier `mods/Rival/`),
dépendant de l'IA. Gros sujet : la V1 vise un adversaire crédible sans économie réelle ; les étapes suivantes le
rendent autonome. Demande : `docs/ROADMAP.md`, « Prochaine mise à jour ».

## Problème / objectif joueur

- **Avant** : la Conquête n'a d'adversaire Bricktron qu'en multijoueur ; seul, on n'affronte que des Corruptrons,
  qui ne construisent rien. Pas de château ennemi à assiéger.
- **Après** : le joueur choisit une Conquête « contre un Rival ». En face, un château d'une autre couleur, des
  Bricktrons qui travaillent, des soldats qui sortent en colonnes et attaquent son cristal. Il peut lui aussi
  assiéger le château rival : la victoire est l'explosion du cristal ennemi, comme en multijoueur.

## Comportement d'origine (sources)

- Factions Conquête : Bleu uid 3, Rouge uid 4, Vert uid 5, Orange uid 6 (lucioles, couleur de cristal), Corrompus
  uid 2 (`isAI`, vision globale) (`work/Castle Story/Info/Lua/Gamemodes/conquest/factions.lua`) ; API `Faction`
  (`isAI`, `HasOwner`, `SetFactionRelation`, `FindByName`) (`notes/map/Assembly-CSharp-firstpass.tsv:24848-24959`) ;
  `AffiliationComponent` (`tsv:20059-20084`).
- Départ : marqueurs « Player Starting Point », `DetermineCrystals`, `SetAsHomeCrystal`, `Spawner.Around(fy_Bricktron, …)`
  (`conquest/serverside.lua:33-116, 193-289`) ; sauvegarde `SetSaveData("conquest", …)` (`:366-370`).
- Fin : côté serveur, `DoServersideCrystalBoomCheck` nettoie le perdant et **saute les factions `isAI`**
  (`serverside.lua:412-444`) ; côté client, `DoCrystalBoomCheck` donne la victoire quand plus aucun cristal
  « maison » ou `isAI` ennemi ne reste (`conquest/clientside.lua:147-185`).
- Attaques : `Raid.CreateRaid` crée un `fy_RaidProject` avec balise (`conquest/Raid.lua:172-180`),
  `SendPlayerAttack` (`:131-168`), apparition étalée `StackSpawn` ; `RaidProject.OnHire` affecte la faction du raid
  aux recrues (`notes/decompiled/firstpass-full/Brix.Game.AI/RaidProject.cs`).
- Plans pour une autre faction : `_PrepareSpawnBlueprint` prend la faction de l'utilisateur, `_FinishSpawnBlueprint`
  ajoute au `BuildGoalProvider` ou appelle `MorphToObject()` pour une pose instantanée
  (`notes/decompiled/types/UNetBlueprint.cs:60-95`) ; projets liés à `ProjectDatabase.For(faction)`, API Lua
  `AssignLabor` (`types/Project.cs:290, 1170-1181`).

## Comportement visé — V1 (« château rival »)

1. **Lancement** : nouvelle option dans le menu Conquête solo, « Adversaire : Rival » (sinon partie normale). Carte
   requise : au moins 2 « Player Starting Point ». Le Rival prend la première couleur libre (Rouge par défaut).
2. **Faction** : couleur Conquête **sans propriétaire** et **non `isAI`** (pour réutiliser telle quelle la victoire et
   la défaite des cristaux maison) ; ennemie du joueur et des Corrompus. Le cerveau est notre plugin, sur l'hôte.
3. **Base préfabriquée** : au départ, sur le point le plus éloigné du joueur, l'hôte pose **instantanément**
   (`MorphToObject`) un petit château fixe : enceinte basse, porte, 2 tours d'archers, dépôt, caserne, autour du cristal
   maison. Plan décrit dans un fichier de données du mod (liste de blocs relatifs, matériaux du jeu), adapté au relief
   (fondations comblées jusqu'au sol). Départ : 4 ouvriers, 2 chevaliers, 2 archers.
4. **Économie simplifiée** : les ouvriers rivaux récoltent réellement autour de la base (zones de récolte posées par le
   cerveau ; décor vivant), mais le **budget militaire** est virtuel : +`RevenuRival` points par minute (+ bonus selon la
   difficulté). Le cristal maison recrute (lucioles) jusqu'à `PlafondRival` Bricktrons.
5. **Armée** : les points achètent des soldats (coûts : chevalier 3, archer 3, hallebardier 4, artificier 6), apparus
   près du cristal rival comme `Raid.StackSpawn`. Défense : `PartDefense` % des soldats restent en garnison (raid
   Défensif autour du cristal) et répondent à toute attaque à 20 blocs de la base.
6. **Attaques** : toutes les `IntervalleAttaque` secondes (première après `DelaiPremiereAttaque`), l'hôte crée un raid
   Offensif rival (même mécanique que `Raid.CreateRaid`, faction Rival) avec la garnison excédentaire, balise sur le
   cristal du joueur. Taille : budget accumulé, plafonnée. Les soldats franchissent les murs comme les Corruptrons
   (les archers tirent, les chevaliers frappent la porte ou le mur le plus bas) ; artificiers à partir de la 3e attaque.
   Une alerte annonce l'attaque 30 s avant.
   *Codé (0.1.0, retour du 18/12)* : ordre « attaquer en se déplaçant » à chaque soldat, précédé d'une analyse à pied
   orientée (`Chemins.cs`) du cristal rival au cristal du joueur. Chemin trouvé : les soldats suivent des étapes toutes
   les 20 cases. Aucun chemin : ralliement sur un Bricktron du joueur atteignable, sinon repli (`RepliSiInatteignable`)
   sur le point atteignable le plus proche, tenu 3 min, sinon annulation ; la cause (« base fermée » ou « joueur
   inatteignable à pied ») est écrite dans le journal. Les portes fermées du joueur comptent comme des obstacles
   (référence : un Bricktron rival ; s'il n'y en a aucun, les obstacles sont ignorés).
7. **Réparation** : un bloc de la base détruit est reposé (plan ordinaire de la faction Rival) par les ouvriers rivaux
   après 60 s si aucun ennemi n'est à proximité. La base garde toujours une sortie à pied : un bloc dont la pose
   fermerait la dernière sortie est laissé ouvert (contrôle orienté depuis le cristal, journal au chargement).
8. **Fin** : le cristal rival explose → victoire du joueur (logique client existante) ; notre plugin nettoie les
   Bricktrons rivaux côté serveur (que `DoServersideCrystalBoomCheck` fait déjà pour une faction non `isAI`, à vérifier).
   Le cristal du joueur explose → défaite normale.
9. **Difficulté** (un seul réglage) : Facile (revenu ×0,6, attaques tous les 12 min), Normal (×1, 9 min), Difficile
   (×1,5, 6 min, vision de la base du joueur).
10. **Cas limites** : base posée sur l'eau ou un vide → décalée au point valide le plus proche, sinon partie normale et
    message ; les Corrompus attaquent aussi le Rival ; le joueur peut capturer les petits cristaux du Rival.

## Étapes suivantes

- **V2 — Rival bâtisseur** : le cerveau pose de vrais plans (agrandissement du château par étapes prédéfinies),
  paye avec les ressources réellement stockées (fin du budget virtuel), équipe ses Bricktrons au râtelier ; échelles
  (Logistique) et démolition ciblée pour les sièges.
- **V3 — Rival adaptatif** : composition de l'armée selon les défenses vues (archers si le joueur a peu de toits, artificiers
  contre les murs épais), retraite, contre-attaque, plusieurs Rivaux ou joueurs coopératifs contre un Rival en multijoueur.

## Réglages (F1, section « Rival »)

| Section | Clé | Défaut | Jeu d'origine | Plage | Portée |
|---|---|---|---|---|---|
| Rival | `Actif` (option visible dans le menu) | vrai | faux | vrai/faux | H |
| Rival | `Difficulte` | Normal | — | Facile/Normal/Difficile | H |
| Rival | `RevenuRival` (points/min, 0 = pas d'armée) | 6 | 0 | 0-60 | H |
| Rival | `IntervalleAttaque` (s, 0 = jamais) | 540 | 0 | 0-3600 | H |
| Rival | `DelaiPremiereAttaque` (s) | 900 | — | 60-3600 | H |
| Rival | `PartDefense` (%) | 40 | — | 0-100 | H |
| Rival | `PlafondRival` (Bricktrons) | 25 | — | 5-60 | H |
| Rival | `Reparation` | vrai | faux | vrai/faux | H |
| Rival | `RepliSiInatteignable` | vrai | — (pas de Rival) | vrai/faux | H |

## Textes visibles

| Clé | FR | EN |
|---|---|---|
| Option du menu | Adversaire : Rival | Opponent: Rival |
| Carte invalide | Cette carte n'a qu'un point de départ : partie sans Rival. | This map has a single starting point: no Rival. |
| Alerte | Le Rival prépare une attaque ! | The Rival is preparing an attack! |
| Nom de la faction | Rival (couleur) | Rival (colour) |

## Multijoueur, sauvegardes, performances

- **Hôte** : tout le cerveau tourne sur l'hôte ; les clients ne voient que des unités, plans et raids ordinaires
  répliqués par le jeu. V1 limitée au **solo** ; multijoueur coopératif (plusieurs joueurs contre un Rival) en V3. Message
  UNet réservé n° **9435** pour l'alerte et l'état du Rival si besoin.
- **Sauvegardes** : bâtiments, Bricktrons et cristaux sont sauvés par le jeu. L'état du cerveau (faction, budget,
  minuteries, liste des blocs de la base pour la réparation) va dans `SetSaveData("csr_rival", …)`. Sans le mod, la
  partie se charge comme une Conquête avec une faction sans joueur, inerte.
- **Performances** : le Rival double environ le nombre de Bricktrons (plafond 25) ; le cerveau décide toutes les 5 s,
  sans calcul lourd ; la pose instantanée de la base se fait en plusieurs images pour éviter un gel au chargement.

## Journal attendu

- `Rival : faction Rouge (uid 4), base posée (412 blocs) en (x, y, z)`.
- `Rival : budget 34, attaque n° 2 lancée (5 chevaliers, 3 archers)` ; `Rival : bloc réparé (12 en attente)`.
- `Rival : cristal détruit, victoire du joueur` / `Rival : état rechargé`.

## Critères d'acceptation

1. Sur une carte à deux points de départ, l'option « Rival » donne un château d'une autre couleur au point opposé, posé dès le départ et bien appuyé au sol.
2. Les ouvriers rivaux récoltent autour de leur base ; la population rivale augmente sans dépasser 25.
3. Une alerte précède chaque attaque ; la première arrive vers 15 minutes, les suivantes environ toutes les 9 minutes (Normal).
4. Les soldats rivaux marchent jusqu'au cristal du joueur, attaquent les défenseurs, la porte et les murs.
5. Une partie de la garnison reste et défend la base quand le joueur l'attaque.
5 bis. Les soldats sortent toujours de l'enceinte ; si la colonie du joueur est inatteignable à pied, le journal le dit
   (« joueur inatteignable à pied ») et les soldats tiennent le point atteignable le plus proche 3 min (réglage vrai),
   ou l'attaque est annulée (réglage faux).
6. Un bloc rival détruit est reposé quelque temps plus tard si aucun ennemi n'est proche.
7. Détruire le cristal maison rival affiche la victoire ; perdre son cristal affiche la défaite habituelle.
8. Facile et Difficile changent nettement la fréquence et la taille des attaques (journal).
9. Sauvegarde/rechargement : le Rival reprend son budget et ses minuteries (journal « état rechargé »).
10. Option désactivée : la Conquête solo est celle du jeu d'origine.

## Risques

- Faction sans propriétaire non `isAI` : vérifier les comportements du jeu qui supposent un utilisateur (lucioles,
  `ProjectDatabase.For(faction)`, limite de projets `projectCap`).
- Soldats Bricktrons en mode raid : ils sont `InstinctOnly` par défaut (`Occupation.cs:282-294`) ; à forcer en agents
  libres pendant l'attaque.
- Équilibre : un Rival trop passif ennuie, trop fort décourage ; d'où le réglage de difficulté et les délais généreux.

## Questions ouvertes

1. Le Rival est-il `isAI` ? *Recommandation : non, faction ordinaire sans propriétaire, pour réutiliser la victoire et la défaite existantes.*
2. Économie réelle ou virtuelle en V1 ? *Recommandation : budget militaire virtuel en V1 (fiabilité), économie réelle en V2.*
3. Base préfabriquée unique ou plusieurs styles ? *Recommandation : une seule en V1, une par biome en V2.*
4. Multijoueur en V1 ? *Recommandation : non, solo seulement ; coopératif en V3.*
5. Le Rival peut-il capturer des cristaux neutres ? *Recommandation : non en V1, oui en V2 avec l'économie réelle.*
6. Les Corrompus restent-ils présents dans une partie Rival ? *Recommandation : oui, mais avec moitié moins de cristaux corrompus (réglage de partie existant), pour que le duel reste lisible.*

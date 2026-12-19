# Météo : brume basse (nappes entre les îles et au ras du sol)

Statut : **proposition** à valider par l'utilisateur (voir « Questions ouvertes », reprises dans `docs/QUESTIONS.md`,
« Brume basse (Météo, 18/12) »). Plugin **Meteo** (`fr.kiwisavage.castlestoryrework.meteo`, autonome, version 0.1.0 du
cycle en cours, pas encore publiée : cette fiche complète la même version, sans nouveau numéro). Suite de
`docs/design/meteo.md` et de `docs/design/meteo-effets-pluie.md`. Demande de l'utilisateur du 13/12/2026
(`docs/ROADMAP.md:29-32`) : des nappes de brume basses qui flottent entre les îles et au ras du sol, surtout au lever du
jour et après la pluie, et qui se dissipent dans la matinée.

## Problème / objectif joueur
Aujourd'hui, le seul « brouillard » de Météo est un **voile global** : la scène entière pâlit, le lointain disparaît,
puis tout revient d'un coup de propre. Rien ne flotte **dans** le paysage. Or ce qui fait le charme d'un matin sur des
îles volantes, ce sont des bancs de brume qui traînent dans le vide entre les îles, une mer de nuages sous elles, et
quelques filets au creux des vallons, qui s'effilochent quand le soleil monte.

- **Avant** : ciel clair ou voile gris uniforme. Le matin ressemble à midi, en plus pâle.
- **Après** : à l'aube, le joueur voit des nappes blanches glisser lentement entre ses îles et sous elles. Son château
  émerge au-dessus, bien net. Vers 8 h, elles s'amincissent et montent un peu, et à 10 h il n'en reste plus rien. Après
  une averse, une brume légère remonte du sol mouillé pendant quelques minutes. Il ne perd jamais de vue ce qu'il
  regarde : la brume s'écarte de la zone visée et de la caméra.

Principes : **purement décoratif** (aucun effet sur la vue des unités, le combat ni l'IA), lisible (jamais devant ce
qu'on regarde), discret et fréquent (une ambiance, pas un évènement), réglable et désactivable dans F1, aucun asset
ajouté (texture du jeu lue à l'exécution, sinon générée par le code).

## Comportement d'origine (sources)

### Le jeu d'origine
- **Aucune brume locale**. Les effets de particules du jeu sont `Dust`, `Leaves`, `PillarOfSmoke`, `Explosion`,
  `BreakStones`… (`notes/decompiled/firstpass-full/Brix.External.Factories/EffetsParticules.cs:5-29`) : rien de
  météo. `PillarOfSmoke` (colonne de fumée) et `Dust` (poussière) ont des matières de fumée douce, candidates pour la
  texture (voir « Rendu »).
- **Brume de distance** du jeu : `Brix.Legacy.Sunlight.SetBrumeDistance` (8 octets d'IL, simple affectation probable)
  et `Sunlight.Update` (1 046 octets) qui l'utilise (`notes/map/Assembly-CSharp-firstpass.tsv:30444-30448`). Elle
  agit sur tout l'écran, selon la distance : ce n'est pas une nappe.
- **Nuages** : `Brix.Game.Components.Skybox.Clouds` (`Start`, `BrixSlowUpdate`, `AppliquerVent`, `AppliquerLoopage`,
  `CalculerAltitudeApparente`, `tsv:22118-22128`) et `Brix.Legacy.CloudsColor.Update` (`tsv:30428-30429`). Les nuages
  ont donc un rendu, une altitude, une teinte et un vent : leur texture est la meilleure candidate pour des nappes
  cohérentes avec le ciel du jeu. Classes non décompilées : texture et shader **à lire en jeu**.
- **Brouillard Unity** : `FogComponent` du post-traitement, actif seulement si `RenderSettings.fog` et rendu différé
  (`notes/decompiled/firstpass-full/UnityEngine.PostProcessing/FogComponent.cs:22,44-49`).
- **Brouillard de guerre** : effet d'image `FogOfWarRenderer` (`tsv:12937-12953`), qui ne doit pas être contourné.
- **Pas de niveau du vide** : aucune « altitude de mort » ni niveau de mer dans les méthodes du jeu (recherche
  `kill|void|fall` + `height|level` sans résultat dans `notes/map/`). Les creux entre les îles se trouvent donc par
  des rayons vers le bas (comme le point visé, `mods/Meteo/MeteoRendu.cs:197-213`).
- **Colliders** : terrain (couche 17 donnée par `MegaVoxel.CreateGameObject`, plus une éventuelle couche propre au
  terrain lue en jeu), blocs du château (couche 10), nature (couche 17) (`docs/design/meteo-effets-pluie.md:48-67`,
  `docs/CHANGELOG.md:161`).

### Météo 0.1.0 (ce que le projet fait déjà)
- Phénomène **Brouillard** : un épisode parmi d'autres de la machine à états, un seul phénomène à la fois
  (`mods/Meteo/Meteo.cs:10-11, 179-186` de `meteo.md`). Poids × 3 entre 4 h et 9 h, × 0,3 entre 12 h et 17 h
  (`Meteo.cs:280-284`) ; poids 40 en verdoyant, 30 en hiver, 0 dans le désert (`Meteo.cs:270-277`). Le plateau finit
  de lui-même entre 9,6 h et 12 h, « brume du matin » (`Meteo.cs:234-236`).
- Rendu du brouillard (`MeteoRendu.cs:452-503`) : (1) brume du jeu `BrumeDistance` × 0,35 à pleine intensité, par
  « dernière valeur écrite » (`MeteoRendu.cs:13-32, 478-482`) ; (2) brouillard Unity linéaire qui commence 10 blocs
  derrière le point visé et finit 40 à 150 blocs plus loin, couleur grise tirée de l'ambiante (`MeteoRendu.cs:484-501`),
  valeurs d'origine rendues à la fin (`MeteoRendu.cs:516-522`) ; (3) ambiante pâlie de 10 % au plus (`MeteoRendu.cs:118-128,
  469`). Personne n'a encore vérifié en jeu l'effet de `BrumeDistance` ni du brouillard Unity (`docs/CHANGELOG.md:159`).
- Particules : matière alpha trouvée dans l'ordre `Particles/Alpha Blended` → … → `Particles/Additive`
  (`MeteoRendu.cs:326-351`), texture ronde générée ; le shader additif ignore la transparence (`docs/CHANGELOG.md:282`).
  Systèmes créés à la première utilisation sous l'objet `CsrMeteo` (`DontSave`, `MeteoRendu.cs:104-116`), pilotés
  4 fois par seconde (`MeteoRendu.cs:183-195`), couleur multipliée par la lumière ambiante (`MeteoRendu.cs:260-264`).
- Lecture d'une matière de particules du jeu : modèle déjà écrit dans Magique, `Factory.Exist` puis
  `Factory.Peek(clé).GetComponentsInChildren<ParticleSystemRenderer>(true)` (`mods/Magique/ApparenceMagique.cs:515-518`).
- Réseau : l'hôte envoie l'état n° 9432 (`MeteoNetMsg` : phénomène, phase, intensité, cible, vitesse, restant,
  ralenti, graine, `mods/Meteo/MeteoNet.cs:15-32`) aux seules connexions annoncées (n° 9436), à chaque changement de
  phase et toutes les 30 s (`MeteoNet.cs:201-225`, `Meteo.cs:244`).

## Comportement visé

### 1. Une couche à part, pas un nouveau phénomène
La brume basse **n'est pas** un sixième phénomène de la machine à états (qui n'en admet qu'un à la fois,
`meteo.md:180`). C'est une **couche d'ambiance** avec son propre niveau `Brume` (0 à 1), qui peut coexister avec le
ciel clair (cas le plus fréquent), le brouillard global et la fin d'une pluie. Elle ne touche **ni la lumière, ni
`BrumeDistance`, ni `RenderSettings.fog`** : uniquement des particules à nous. Elle ne peut donc ni s'ajouter à
l'assombrissement ni laisser de trace dans les réglages du jeu.

Niveau affiché = `max(Matin, ApresPluie, 0,8 × intensité du Brouillard global)` × `(1 − intensité de la pluie, de
l'orage ou de la neige en cours)`. La pluie qui commence chasse donc la brume, et la brume d'après-pluie monte
quand la pluie retombe.

### 2. Déclenchement

**a. Brume du matin** (source principale)
- Un tirage **par matinée de jeu**, quand l'heure passe 3 h (lue sur `Journee.instance.Heure`, comme `Meteo.cs:96-109`).
  Chance = `ChanceBrumeMatin` (60 %) × facteur de biome × 1,5 s'il a plu ou neigé depuis 18 h la veille (sol humide),
  plafonnée à 100 %.
- Facteur de biome (avec `SelonBiome`) : verdoyant × 1 ; hiver × 0,7 (brume givrée, teinte bleutée) ; désert × 0
  (aucune humidité), sauf après la pluie (b). Sans `SelonBiome` : × 1 partout.
- Courbe en heures de jeu (elle suit donc la vitesse du jour, `dayLengthFactor`) : montée de 3,5 h à 5 h, plateau
  jusqu'à 7,5 h, **dissipation de 7,5 h à `HeureFinBrume`** (10 h). Niveau visé tiré entre 0,6 et 1.
- Chargement d'une partie entre 3 h et 10 h : le tirage a lieu tout de suite, avec la courbe de l'heure courante (une
  partie lancée à 6 h peut commencer dans la brume). La brume ne gêne rien, donc **pas de `DelaiInitialMinutes`** pour
  elle (question 3).

**b. Brume d'après la pluie**
- Quand une **pluie ou un orage** entre en descente (`Phase.Descente`) et que son intensité passe sous 0,3, tirage
  avec `ChanceBrumeApresPluie` (50 %). Désert : chance × 0,5. Neige : pas de brume d'après-neige.
- Niveau visé = 0,4 + 0,5 × l'intensité maximale de l'averse (0,4 à 0,9). Montée en 60 s de jeu, plateau de
  `DureeBrumeApresPluieMinutes` (4 min) tiré entre 0,75 × et 1,25 ×, descente en 120 s.
- Entre 12 h et 17 h (sol chaud), plateau × 0,5. De nuit, la brume d'après-pluie existe aussi (teinte sombre, voir § 4).
- Une pluie suivie d'un orage (`Meteo.cs:326-338`) ne déclenche le tirage qu'à la fin de l'orage.

**c. Avec le brouillard global**
- Pendant un épisode **Brouillard**, les nappes l'accompagnent (0,8 × son intensité) : le voile global cache le
  lointain, les nappes donnent du relief au premier plan. Aucune règle nouvelle pour le brouillard global lui-même.

**d. Cas limites de l'heure**
- **Journée figée** par le mode (`dayPause`) : l'heure ne bouge plus. Si elle est figée entre 3 h et 10 h, la brume du
  matin dure `DureeBrumeApresPluieMinutes` × 2 (8 min) puis se dissipe en 120 s, et ne revient pas (pas de nouvelle
  matinée). Sinon, seule la brume d'après la pluie existe.
- **Nuit permanente** (« Lights out ») : pas de brume du matin ; brume d'après la pluie possible, sombre.
- **Vitesse x2/x4** : tout est en temps de jeu ; pause : nappes figées, aucun tirage.
- Éditeur de cartes, tutoriel, menus : rien (même règle que la météo, `Meteo.cs:123-133`).

### 3. Rendu : où et comment

**Deux systèmes de particules à nous**, créés à la première brume sous `CsrMeteo` et réutilisés :

| Système | Rôle | Orientation | Taille | Hauteur | Alpha (niveau 1) | Plafond (qualité haute) |
|---|---|---|---|---|---|---|
| `CsrMeteoBrumeNappes` | mer de brume **sous les îles** et bancs **entre les îles** | à plat (`HorizontalBillboard`), rotation au hasard | 20 à 45 blocs | voir les zones ci-dessous | 0,22 à 0,32 | 90 |
| `CsrMeteoBrumeSol` | filets **au ras du sol**, au creux des vallons | face caméra (`Billboard`) | 5 à 12 blocs | sol + 0,5 à 2,5 blocs | 0,10 à 0,18 | 50 |

Les nappes à plat se lisent bien depuis la vue habituelle (caméra en hauteur, regard vers le bas) et ne coupent pas
le relief ; les filets du sol sont petits et pâles pour ne pas faire « mur » en vue rasante.

**Où les poser : la grille de sondage**
- Grille de **9 × 9 cases de 20 blocs** (180 blocs de côté) centrée sur le point visé (`MeteoRendu.Recaler`). Chaque
  case reçoit un rayon vertical vers le bas, partant de 60 blocs au-dessus de la hauteur du point visé `H`, long de
  140 blocs, sur le masque **terrain seulement** (couche 17 + couche du terrain lue par `MeteoGouttes`), **sans la
  couche 10 des blocs** : la brume suit le relief naturel, pas les châteaux (aucune information sur un château caché,
  voir § 6).
- Les rayons sont étalés : **16 par pilotage** (4 fois par seconde), donc une grille complète en 1,3 s. On ne
  re-sonde que si le point visé s'est déplacé de plus de 40 blocs (recentrage) ou toutes les 10 s sinon. Aucun rayon
  quand le niveau vaut 0.
- Classement de chaque case :
  - **Vide** : aucun sol, ou sol plus bas que `H − 30` : c'est un creux entre les îles.
  - **Creux** : sol à moins de `H − 30`, et plus bas d'au moins 3 blocs que la moyenne de ses voisines touchées.
  - **Sol** : le reste.
- Zones d'émission :
  - **Mer de brume** (`Nappes`, 60 % du plafond) : cases Vide **et** Sol, à `H − 12` à `H − 30` blocs. Les îles
    cachent la partie qui passe sous elles ; on la voit dans le vide entre les îles et sur les bords. Réglage
    `BrumeSousLesIles`.
  - **Bancs entre les îles** (`Nappes`, 40 %) : cases Vide seulement, à `H − 4` à `H + 2` blocs, à hauteur des
    îles.
  - **Ras du sol** (`Sol`) : cases Creux (poids 3) et Sol (poids 1), à la hauteur touchée + 0,5 à 2,5 blocs.
- Si aucune case n'est Vide (grande île, vue rapprochée), tout le plafond des nappes passe à la mer de brume, qui
  n'est alors visible qu'au bord : c'est voulu.

**Texture** (aucun fichier dans le dépôt, aucun asset externe) : lue **à l'exécution**, dans cet ordre, et
journalisée au chargement :
1. la texture principale de la matière des **nuages du jeu** (premier `Renderer` sous un composant
   `Brix.Game.Components.Skybox.Clouds` de la scène, `sharedMaterial.mainTexture`) ;
2. sinon celle de la matière de `EffetsParticules.PillarOfSmoke`, puis `Dust` (lecture comme
   `ApparenceMagique.cs:515-518`) ;
3. sinon une **tache de bruit générée** par le code (64 × 64, bruit de Perlin à bords très doux), comme la tache
   ronde de `MeteoRendu.CreerMateriau`.
Seule la **texture** du jeu est reprise ; la matière est la nôtre (`CsrMeteoBrume`), avec le shader à transparence
déjà trouvé par `MeteoRendu`. On ne modifie jamais la matière du jeu. Si la texture des nuages contient plusieurs
nuages (atlas), elle est quand même utilisable (formes variées) ; si elle donne des bords nets, on passe à la suivante
(test : alpha moyen du bord < 0,1, mesuré une fois sur une copie lisible ; si la texture n'est pas lisible, on la
prend telle quelle).
- **Shader additif seulement** (`Particles/Additive`) : les nappes seraient des taches lumineuses, surtout la nuit.
  La brume basse est alors **coupée**, ligne de journal à l'appui ; le brouillard global reste.

**Couleur**
- Blanc légèrement bleuté × lumière ambiante (même règle que les gouttes, `MeteoRendu.cs:261`, bornée 0,25 à 1), un
  peu teinté par la couleur du ciel (`ambientSkyColor`, 30 %) : rosée à l'aube, grise la nuit. Hiver : × (0,9 ; 0,95 ;
  1,05). Recalculée à chaque pilotage.

**Mouvement**
- **Vent** : toutes les nappes dérivent dans la même direction, à 0,3 à 0,8 bloc/s, direction tirée par l'hôte au début
  de chaque brume (graine partagée, § 7). Légère houle verticale (± 0,3 bloc, module `noise` faible, une seule fois à
  la création).
- Vie de chaque nappe : 40 à 80 s ; apparition et disparition en fondu (courbe de couleur créée une fois : 0 → 1 sur
  les 20 premiers %, 1 → 0 sur les 25 derniers %). Les nappes qui sortent de la grille meurent naturellement, de
  nouvelles naissent dans la grille : la brume suit la caméra sans glisser avec elle.
- Émission : à chaque pilotage, au plus 4 nouvelles nappes par système (`Emit` avec paramètres réutilisés), jusqu'au
  nombre visé = plafond × niveau × `DensiteBrume`.

**Dissipation**
- Le niveau descend (après 7,5 h le matin, fin du plateau après la pluie, pluie qui recommence) : l'émission baisse
  d'autant, et les nappes vivantes **s'amincissent et montent** : alpha × niveau courant, vitesse verticale + 0,15
  bloc/s tant que le niveau descend. À niveau 0, plus d'émission ; les dernières nappes s'effacent en 10 s au plus
  (alpha ramené à 0), puis les systèmes s'arrêtent.

**Lisibilité : la brume s'écarte de ce qu'on regarde**
- Passe de lisibilité à chaque pilotage (4 fois par seconde), sur les nappes vivantes (lecture et écriture dans un
  tableau de particules **alloué une fois**) : alpha × atténuation, où l'atténuation vaut 0 puis remonte en douceur
  sur 10 blocs au-delà de :
  - **8 + 0,15 × distance caméra–point visé** blocs autour du point visé (dans le plan horizontal) ;
  - **15 blocs** autour de la caméra ;
  - **6 blocs** autour du segment caméra → point visé (pas de nappe entre l'œil et la zone regardée).
  - *Décision d'implémentation (18/12)* : chacun de ces rayons est agrandi de **0,4 × la taille de la nappe**, pour
    qu'une grande nappe dont le centre est hors de la zone n'y déborde pas.
- Taille à l'écran plafonnée (`maxParticleSize` 0,35 de la hauteur d'écran) : une nappe ne couvre jamais l'écran,
  même en vue rapprochée.
- Rien au-delà de **400 blocs** de caméra (vue stratégique très haute) sauf la mer de brume, avec la moitié de son
  plafond.

### 4. Effet sur la visibilité : aucun effet de jeu
- Pas de réduction de la vue des unités, de la portée de vigilance (`Labor.GetClosestEnemies`), ni du brouillard de
  guerre. La « vue réduite par le brouillard » reste une idée à part, avec sa propre fiche (`meteo.md:430-432`).
- La seule baisse de visibilité est visuelle, dans le décor lointain et sous les îles, jamais sur la zone visée
  (§ 3, « Lisibilité »).

### 5. Lien avec le brouillard global
- Inchangé : poids, heures et rendu du phénomène Brouillard restent ceux de 0.1.0.
- Pendant un Brouillard, nappes à 0,8 × son intensité (§ 1). À la fin du Brouillard (9,6 h au plus tard), la brume du
  matin, si elle a été tirée, prend le relais jusqu'à 10 h : le voile se lève d'abord, les nappes traînent un peu,
  comme une vraie brume matinale.
- Le tirage du Brouillard global **n'est pas modifié** (question 2 : faut-il baisser son poids du matin, puisque la
  brume basse occupe déjà les aubes ?).

### 6. Cas limites
- **Brouillard de guerre** (conquête) : les nappes ne sont posées que d'après le terrain (pas la couche 10), donc
  elles ne dessinent aucun château. Elles peuvent en revanche montrer où sont les îles et le vide dans une zone non
  explorée si elles sont dessinées par-dessus l'effet d'image. À vérifier (critère 13, question 5).
  *Décision d'implémentation (18/12)* : le **mode restreint** de la question 5 est appliqué d'office, sans attendre
  l'essai : dès que la carte a un brouillard de guerre (`FogOfWarRenderer.VisionArray`, lu 4 fois par seconde), la
  mer de brume est uniforme, les filets ne naissent qu'à moins de 60 blocs du point visé et dans les cercles de vision,
  et aucun banc n'est posé dans le noir.
- **Caméra sous une île, vue première personne** (`MainCamera.FPSmode`) : la passe de lisibilité écarte les nappes
  proches ; la mer de brume peut être traversée par la caméra : atténuation des 15 blocs autour de la caméra.
- **Changement de qualité ou de densité dans F1** : pris en compte au pilotage suivant.
- **`BrumeBasse = false` en pleine brume** : niveau ramené à 0 en 5 s, puis plus rien.
- **`MeteoActive = false`** : la brume suit (descente rapide, `Meteo.cs:206-217`).
- **Changement de scène** : systèmes arrêtés et vidés sans rien écrire (comme `MeteoRendu.Lacher`, `MeteoRendu.cs:527-543`).
- **Construction en cours dans le vide** (pont entre deux îles) : les rayons ignorent les blocs, des bancs peuvent
  passer sous ou à travers le pont. Accepté (c'est de la brume).

## Réglages (F1, plugin Meteo)
Nouvelle section **`Brume`**, clés sans accents. « Jeu d'origine » : pas de brume basse (le jeu n'en a pas ; 0.1.0
non plus). **H** = décidé par l'hôte ; **L** = local.

| Section | Clé | Défaut | Jeu d'origine | Plage | Portée |
|---|---|---|---|---|---|
| `Brume` | `BrumeBasse` | `true` | `false` | bool | H (L pour l'affichage) |
| `Brume` | `ChanceBrumeMatin` | `60` | `0` | 0 à 100 (%) | H |
| `Brume` | `ChanceBrumeApresPluie` | `50` | `0` | 0 à 100 (%) | H |
| `Brume` | `DureeBrumeApresPluieMinutes` | `4` | sans objet | 1 à 15 | H |
| `Brume` | `HeureFinBrume` | `10` | sans objet | 8 à 12 (h) | H |
| `Brume` | `DensiteBrume` | `1.0` | `0` | 0 à 2 (0 = aucune nappe) | L |
| `Brume` | `OpaciteBrume` | `1.0` | `0` | 0 à 2 (multiplie les alphas du § 3) | L |
| `Brume` | `BrumeSousLesIles` | `true` | `false` | bool | L |
| `Test` | `ForcerBrume` | `false` | `false` | bool | H |

`DensiteParticules = 0` (`Plugin.cs:105-108`) coupe aussi la brume. `JournalDetaille` ajoute le bilan de la grille.

Descriptions F1 :
- `BrumeBasse` : « Nappes de brume qui flottent entre les îles, sous elles et au ras du sol, surtout au lever du jour
  et après la pluie ; elles se dissipent dans la matinée. Purement visuel : la vue des unités ne change pas.
  Désactivé (jeu d'origine) : pas de brume basse. En multijoueur, c'est la valeur de l'hôte qui compte. »
- `ChanceBrumeMatin` : « Chance qu'une matinée de jeu commence dans la brume (× 1,5 s'il a plu la veille, × 0,7 en
  hiver, jamais dans le désert si SelonBiome). 0 = jamais. Valeur de l'hôte. »
- `ChanceBrumeApresPluie` : « Chance qu'une brume légère remonte du sol à la fin d'une pluie ou d'un orage. 0 = jamais.
  Valeur de l'hôte. »
- `DureeBrumeApresPluieMinutes` : « Durée moyenne de la brume d'après la pluie, en minutes de jeu (moitié l'après-midi). »
- `HeureFinBrume` : « Heure du jeu à laquelle la brume du matin a fini de se dissiper (elle commence à s'amincir à 7 h 30). »
- `DensiteBrume` : « Nombre de nappes (1 = au plus 90 nappes et 50 filets au sol, moitié en qualité basse). 0 = aucune.
  Réglage local. »
- `OpaciteBrume` : « Épaisseur des nappes. 0 = invisibles. Réglage local. »
- `BrumeSousLesIles` : « Mer de brume sous les îles, visible dans le vide entre elles. Désactivé : seulement les bancs
  entre les îles et les filets au sol. Réglage local. »
- `ForcerBrume` : « Pour tester : brume au niveau maximal tout de suite (montée de 5 s), à toute heure. Hôte seulement. »

Noms affichés (`NomsFrancais.cs`) : « Brume basse », « Chance de brume le matin », « Chance de brume après la pluie »,
« Durée de la brume après la pluie », « Heure de fin de la brume », « Densité de la brume », « Opacité de la brume »,
« Brume sous les îles », « Forcer la brume ». EN : « Low mist », « Morning mist chance », « Mist after rain chance »,
« Mist after rain duration », « Mist end hour », « Mist density », « Mist opacity », « Mist below islands »,
« Force mist ».

## Textes visibles
**Aucun bandeau** pour la brume (question 4) : elle est fréquente et sans effet de jeu, un bandeau chaque matin
deviendrait du bruit. Seul le forçage s'annonce, par le bandeau existant de `MeteoBandeau` :

| Usage | FR | EN |
|---|---|---|
| `ForcerBrume` activé | Brume forcée. | Mist forced. |
| `ForcerBrume` chez un invité | Seul l'hôte décide de la météo. (existant) | Only the host controls the weather. (existing) |

## Multijoueur, sauvegardes, performances

### Multijoueur
- **L'hôte décide** du niveau de brume (tirages du matin et d'après la pluie, forçage) ; chaque joueur calcule **ses**
  nappes autour de **sa** caméra (grille, positions, lisibilité) avec ses réglages L. Deux joueurs ne voient pas les
  mêmes nappes au même endroit, mais la même brume au même moment, dérivant dans le même sens.
- **Extension du message n° 9432, sans nouveau numéro** : quatre champs **ajoutés à la fin** de `MeteoNetMsg` :
  `byte versionBrume` (= 1), `float brume` (niveau courant), `float brumeCible`, `float brumeVitesse` (variation par
  seconde de jeu), `short ventDegres` (direction du vent). 15 octets de plus (moins de 50 au total). Envoi aux mêmes
  moments qu'aujourd'hui (`MeteoNet.cs:201-225`), plus à chaque changement de phase de la brume. L'invité interpole
  comme pour l'intensité (`Meteo.cs:476-484`).
- **Compatibilité** :
  - Lecture tolérante : `Deserialize` ne lit les champs de brume que s'ils sont tous présents
    (`r.Position + 15 <= r.Length`, décision d'implémentation du 18/12 : un message tronqué n'est pas lu à moitié) ;
    sinon brume = 0 (« hôte sans brume »). Un invité récent chez un hôte plus ancien n'a donc ni erreur ni brume.
  - Un invité plus ancien chez un hôte récent lit ses champs habituels et ignore la fin du message, **si** UNet donne
    à chaque message un lecteur borné à sa taille annoncée (`NetworkConnection.HandleReader`, Unity 5.6, non
    décompilé : **à vérifier**, critère 16). Comme Météo 0.1.0 n'est pas encore publié, tous les joueurs auront de
    toute façon la même version à la première publication : le risque ne concerne que les versions suivantes.
  - Aucun message vers un invité sans le plugin (règle des connexions annoncées inchangée).
- Rien ne dépend de l'hôte pour le gameplay : la brume n'a aucun effet de jeu.

### Sauvegardes
- **Rien n'est sauvé** : ni le niveau de brume, ni les tirages. Au chargement, si l'heure est entre 3 h et 10 h, le
  tirage du matin est refait (§ 2a). Les systèmes de particules sont des objets du plugin (`DontSave`). Aucune
  matière, aucune lumière, aucun réglage du jeu n'est écrit.

### Performances (cible : moins de 0,15 ms par image ajoutée, à mesurer avec Diag)
- **Budget de particules** : 90 nappes + 50 filets à `DensiteBrume = 1` en qualité de terrain haute ; **moitié** en
  qualité Low/Medium (`Neo.terrainLodQuality < 2`, comme `MeteoRendu.cs:220-222`) ; × `DensiteBrume` (0 à 2, donc
  280 au plus). Aucune collision, aucune ombre, aucun sous-émetteur.
- **Remplissage d'écran** (le vrai coût des grandes particules transparentes) : alphas faibles, `maxParticleSize` 0,35,
  nappes écartées de la caméra et de la zone visée, plafond bas. Repli si la mesure dépasse la cible : baisser d'abord
  la taille maximale à l'écran, puis le plafond.
- **Rayons** : 16 par pilotage, seulement pendant une re-sonde et quand le niveau est > 0, plus un rayon vers le sol par
  filet émis : environ 80 par seconde (décision d'implémentation du 18/12, au lieu de 64 au plus).
- **Passe de lisibilité** : 4 fois par seconde, `GetParticles` / `SetParticles` sur un tableau de 280 particules alloué
  une fois.
- **Aucune allocation par image** : grille (81 hauteurs, 81 types) et tableaux fixes, `EmitParams` réutilisé, courbe
  de couleur créée une fois, texture lue ou générée une seule fois par session.
- **Rien du tout** quand le niveau vaut 0 : systèmes arrêtés, aucun rayon, aucune passe.

## Journal attendu (`LogOutput.log`)
- Au chargement (avec la ligne `[Météo] rendu : …`) :
  `[Météo] brume basse : texture « … » (nuages du jeu | fumée PillarOfSmoke | poussière Dust | générée), shader …, plafond 90 + 50 (qualité …), masque du terrain …, réglage actif|coupé.`
  ou `[Météo] brume basse : coupée (shader additif seulement), brouillard global inchangé.`
- Tirage du matin (hôte) : `[Météo] brume : matin (heure du jeu 3,0), chance 0,60 × 1,0 × 1,5 → brume, niveau visé 0,82, dissipation 7,5 h → 10,0 h.`
  ou `[Météo] brume : matin (heure du jeu 3,0), chance 0,60 → pas de brume.`
- Après la pluie (hôte) : `[Météo] brume : après Orage, niveau visé 0,77, plateau 241 s.` ou `… → pas de brume.`
- Phases : `[Météo] brume : montée → plateau`, `plateau → dissipation (heure du jeu 7,5)`, `dissipée (heure du jeu 10,0).`
- Forçage : `[Météo] brume forcée (F1).`
- Invité : `[Météo] réseau : brume reçue de l'hôte (niveau 0,62, vent 135°)` (premier message, puis avec
  `JournalDetaille`) ; `[Météo] réseau : état de l'hôte sans brume (version plus ancienne) : pas de brume basse.`
- Avec `JournalDetaille`, toutes les 30 s pendant une brume :
  `[Météo] brume : grille 81 cases (vide 23, creux 9, sol 49), nappes 74/90, filets 31/50, rayons 64/s, niveau 0,71.`
- À la fin de chaque brume, avec `JournalDetaille` : `[Météo] brume : bilan, nappes max 88, filets max 47, durée 412 s.`

## Critères d'acceptation
1. Au chargement d'une partie, la ligne `brume basse : texture « … » …` indique la source de la texture et le plafond
   (90 + 50 en qualité haute, 45 + 25 en qualité basse).
2. Sandbox, carte verte, `ForcerBrume = true` : en 5 s, des nappes blanches apparaissent dans le vide entre les îles et
   sous elles, et quelques filets dans les creux du terrain. Ligne `brume forcée (F1)`. Le château et la zone visée
   restent nets.
3. Viser différents endroits et zoomer : aucune nappe ne recouvre le point visé ni ne passe entre la caméra et lui ;
   en vue très rapprochée, aucune nappe ne remplit l'écran.
4. Déplacer la caméra de 200 blocs : les nappes ne glissent pas avec elle ; de nouvelles apparaissent en fondu autour
   du nouveau point visé en quelques secondes ; aucune n'apparaît d'un coup en plein milieu de l'écran.
5. Les nappes dérivent toutes dans le même sens, lentement (moins d'un bloc par seconde).
6. `ForcerBrume = false` : les nappes s'amincissent, montent un peu et disparaissent en 10 s au plus ; ligne `dissipée`.
7. `Auto`, carte verte, `ChanceBrumeMatin = 100` : en accélérant le temps (x4) d'une nuit au matin, la brume monte
   entre 3 h 30 et 5 h, reste jusqu'à 7 h 30, s'amincit, et a disparu à 10 h (heure du jeu). Lignes `matin`, phases,
   `dissipée (heure du jeu 10,0)` à ± 0,2 h.
8. `ChanceBrumeApresPluie = 100`, `ForcerMeteo = Pluie` puis `Auto` : quand la pluie retombe, une brume légère monte,
   dure environ 4 min de jeu puis se dissipe. Ligne `après Pluie`.
9. Carte de désert (`SelonBiome = true`) : jamais de brume du matin sur plusieurs matinées (lignes `pas de brume`
   avec chance 0) ; carte d'hiver : brume plus bleutée.
10. Une pluie qui commence pendant la brume la chasse : les nappes s'effacent pendant la montée de la pluie.
11. `BrumeBasse = false`, ou `DensiteBrume = 0`, ou `OpaciteBrume = 0`, ou `DensiteParticules = 0` : aucune nappe ; la
    lumière, `BrumeDistance` et le brouillard Unity sont identiques à une partie sans brume (la ligne `[Météo] rendu`
    et une capture à la même heure le confirment).
12. `BrumeSousLesIles = false` : plus de mer de brume sous les îles, les bancs et les filets restent.
13. Conquête avec brouillard de guerre : viser une zone non explorée pendant une brume forcée. Aucun bloc ni château
    caché n'est dessiné par la brume ; noter si les nappes montrent la forme des îles inexplorées (réponse attendue
    pour la question 5).
14. Brouillard global forcé (`ForcerMeteo = Brouillard`) : les nappes l'accompagnent ; à son retour automatique le
    matin, le voile se lève avant 10 h et la brume basse finit de se dissiper juste après.
15. Pause : nappes figées, aucun tirage. Éditeur de cartes, tutoriel, menus : aucune brume, aucune ligne `brume :`.
16. Multijoueur, hôte et invité avec le plugin : l'invité voit la brume monter et se dissiper en même temps que l'hôte
    (à quelques secondes près), avec la même direction de vent ; ligne `brume reçue de l'hôte`. `ForcerBrume` chez
    l'invité affiche « Seul l'hôte décide de la météo. ». Aucune ligne `Unknown message ID`, aucune exception de
    lecture dans les deux journaux.
17. Performances : brume forcée sur une base de 100 Bricktrons, qualité haute : moins de 0,15 ms par image ajoutée
    (mesure Diag) et aucune baisse d'images visible en vue rapprochée ; avec `JournalDetaille`, nappes ≤ 90, filets
    ≤ 50, rayons ≤ 80/s environ (filets compris, décision du 18/12).
18. Sauvegarder pendant une brume, recharger à la même heure : aucune erreur ; la brume est retirée au sort (elle peut
    revenir ou non), lumière et brume du jeu normales.
19. Aucune ligne `Exception` liée à `[Météo]`, aucun conflit avec la pluie, les éclaboussures, les éclairs, ni les
    lueurs de Magique et les objets de Logistique.

## Questions ouvertes pour l'utilisateur
1. **Fréquence** : brume du matin une matinée sur deux environ (60 %, plus après une pluie) et une fin de pluie sur
   deux. Trop souvent ? *Recommandation : garder ces valeurs pour la première partie de test ; c'est une ambiance
   douce, réglable dans F1.*
2. **Brouillard global du matin** : son poids est triplé entre 4 h et 9 h. Avec la brume basse, faut-il le ramener à
   × 1,5 pour que les matins ne soient pas tous voilés ? *Recommandation : ne rien changer avant d'avoir vu les deux
   ensemble ; si le brouillard global paraît trop fréquent le matin, passer à × 1,5.*
3. **Brume au début d'une partie** : une partie lancée à l'aube peut commencer dans la brume, sans attendre le délai
   initial de 5 min. *Recommandation : oui, la brume ne gêne rien et rend le premier lever de soleil plus beau.*
4. **Bandeau** : aucun bandeau pour la brume, sauf en forçage. *Recommandation : pas de bandeau (fréquent, sans effet de
   jeu) ; à revoir si tu trouves qu'on ne la remarque pas.*
5. **Brouillard de guerre** : si les nappes montrent la forme des îles inexplorées en conquête (critère 13), faut-il les
   limiter ? *Recommandation : vérifier d'abord en jeu ; si c'est le cas, en conquête ne garder que la mer de brume sous
   les îles et les filets à moins de 60 blocs du point visé.*
6. **Texture** : préférer la texture des nuages du jeu (cohérente avec le ciel) à la fumée ou à une tache générée ?
   *Recommandation : oui, nuages d'abord ; la ligne de chargement dira laquelle a été prise, et une capture tranchera.*
7. **Plus tard, brume du soir** au-dessus du vide (idée de `meteo.md:446`) : même système, de 19 h à 22 h, plus rare ?
   *Recommandation : oui, après le retour sur la brume du matin ; une seule chance à ajouter (`ChanceBrumeSoir`, 0 par
   défaut au départ).*

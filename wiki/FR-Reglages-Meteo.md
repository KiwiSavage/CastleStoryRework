[[English|Settings-Meteo]] · **Français**

# Réglages — Weather 0.2.2

<!-- Page générée par outils/Generer-Wiki.py depuis mods/Meteo/Plugin.cs (Meteo 0.2.2) : ne pas modifier à la main. -->

Mod : [[Weather|FR-Mod-Meteo]]

Ces réglages se changent en jeu avec **F1** (menu de configuration), ou dans le fichier `BepInEx/config/fr.kiwisavage.castlestoryrework.meteo.cfg`. La plupart s'appliquent tout de suite. Les descriptions indiquent la valeur du jeu d'origine ; « 0 » ou « -1 » veut souvent dire « désactivé ».

## Son

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `VolumeSons` | décimal | `0.7` | 0 – 1 | Volume de tous les sons de la météo : pluie, tonnerre et rafales de vent. 0 = silence, 1 = le plus fort. Appliqué tout de suite, sans relancer la partie. Réglage local. |

## Meteo

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `MeteoActive` | booléen | `true` |  | Pluie, orage, neige et brouillard passent de temps en temps, avec des transitions progressives. Désactivé (jeu d'origine) : ciel du jeu sans aucune météo. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `ModeBacASable` | booléen | `true` |  | Météo en bac à sable. Jeu d'origine : pas de météo. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `ModeConquete` | booléen | `true` |  | Météo en conquête. Jeu d'origine : pas de météo. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `ModeInvasion` | booléen | `true` |  | Météo en invasion. Jeu d'origine : pas de météo. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `ModeAutres` | booléen | `true` |  | Météo dans les autres modes (Grab the gems…). Jamais dans l'éditeur de cartes, le tutoriel ni l'île des crédits. Jeu d'origine : pas de météo. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `Frequence` | décimal | `1` | 0.25 – 3 | Multiplie la fréquence des épisodes : le ciel clair entre deux épisodes dure 8 à 20 min divisées par ce nombre. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `DureeMoyenneMinutes` | décimal | `5` | 1 – 20 | Durée moyenne d'un épisode à pleine intensité, hors transitions (tirée entre la moitié et 1,5 fois). En multijoueur, c'est la valeur de l'hôte qui compte. |
| `DelaiInitialMinutes` | décimal | `5` | 0 – 30 | Minutes de ciel clair après le chargement d'une partie, avant le premier épisode. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `TransitionSecondes` | décimal | `60` | 10 – 180 | Durée de la montée et de la descente d'un épisode, en secondes de jeu. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `SelonBiome` | booléen | `true` |  | Phénomènes selon le biome de la carte : neige seulement en hiver, pas de brouillard dans le désert. Désactivé : mêmes chances partout (neige possible sur une carte verte). En multijoueur, c'est la valeur de l'hôte qui compte. |
| `PluieDevientNeigeSurNeige` | booléen | `true` |  | Carte froide (biome hiver, ou sol enneigé vu au point visé par la caméra, même si le biome se dit vert) : au tirage, la pluie devient de la neige et l'orage une neige forte (même intensité, pas d'éclairs sur la neige) ; chances de l'hiver. Sans effet si la neige est désactivée. Une pluie en cours se termine normalement ; l'épisode suivant est tiré en neige. Les forçages (F1, touche) et les orages demandés par un autre mod ne sont pas convertis. Jeu d'origine : pas de météo. Désactivé : pluie et orage possibles sur la neige. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `AccepterDemandesOrage` | booléen | `true` |  | Laisse un autre mod (Enemies, nuits d'orage) demander un orage : il arrive par la transition normale et dure 2 à 15 min. Refusé si la météo est forcée, si l'orage est désactivé ou chez un invité. Jeu d'origine : jamais. En multijoueur, c'est la valeur de l'hôte qui compte. |

## Phenomenes

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `Pluie` | booléen | `true` |  | Autorise la pluie. Jeu d'origine : jamais. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `Orage` | booléen | `true` |  | Autorise l'orage (éclairs, tonnerre). Jeu d'origine : jamais. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `Neige` | booléen | `true` |  | Autorise la neige. Jeu d'origine : jamais. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `Brouillard` | booléen | `true` |  | Autorise le brouillard, surtout au lever du jour (4 h à 9 h). Jeu d'origine : jamais. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `IntensiteMax` | décimal | `1` | 0.2 – 1 | Intensité maximale des épisodes (tirée entre 60 % et 100 % de cette valeur). En multijoueur, c'est la valeur de l'hôte qui compte. |

## EffetsDeJeu

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `RalentissementNeige` | entier | `15` | 0 – 50 | Sous la neige, tous les personnages marchent et courent moins vite de ce pourcentage (à pleine intensité). 0 = jeu d'origine. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `RalentissementOrage` | entier | `10` | 0 – 50 | Sous l'orage, tous les personnages marchent et courent moins vite de ce pourcentage (à pleine intensité). 0 = jeu d'origine. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `RalentissementPluie` | entier | `0` | 0 – 50 | Sous la pluie, tous les personnages marchent et courent moins vite de ce pourcentage (à pleine intensité). 0 = jeu d'origine. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `LanternesSousOrage` | booléen | `true` |  | Pendant un orage fort, les lanternes alliées s'allument comme la nuit ; le jeu reprend sa règle à la fin. Jeu d'origine : lanternes allumées la nuit seulement. Réglage local. |

## Rendu

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `DensiteParticules` | décimal | `1` | 0 – 2 | Nombre de gouttes et de flocons (1 = 1 500 gouttes ou 800 flocons au plus, moitié en qualité basse). 0 = aucune particule (l'assombrissement et les éclairs restent). Réglage local. |
| `Assombrissement` | décimal | `1` | 0 – 1 | Force de l'assombrissement du ciel et de la lumière par la météo. 0 = lumière du jeu inchangée. Réglage local. |
| `PluieArreteeParToits` | booléen | `true` |  | La pluie et la neige s'arrêtent sur le terrain, les toits, les arbres et les rochers : on reste au sec sous un toit, sous un pont ou sous une île ; les gouttes qui passent le bord d'une île continuent de tomber dans le vide. Les personnages et les plans de construction n'arrêtent pas la pluie. Désactivé : pluie sans collision, qui traverse tout (le jeu d'origine n'a pas de pluie). Réglage local. |
| `Eclaboussures` | décimal | `1` | 0 – 2 | Petites gerbes et anneaux là où la pluie touche (1 = au plus 600 gouttelettes et 300 anneaux, moitié en qualité basse ; plus nombreuses et plus hautes sous l'orage ; coupées au-delà de 120 blocs de caméra). 0 = aucune éclaboussure (le jeu d'origine n'a pas de pluie). Sans effet si PluieArreteeParToits est désactivé. Réglage local. |
| `EclaboussuresPas` | booléen | `true` |  | Les personnages qui marchent sous la pluie soulèvent de petites éclaboussures à leurs pieds (de près seulement : caméra à moins de 60 blocs, 30 personnages au plus ; rien à l'arrêt ni à couvert). Désactivé : aucune éclaboussure aux pieds (le jeu d'origine n'a pas de pluie). Sans effet si Eclaboussures vaut 0. Réglage local. |
| `TracesDePas` | booléen | `true` |  | Les personnages qui marchent sous la pluie ou la neige laissent des empreintes humides qui s'effacent en quelques secondes, avec une petite gerbe d'eau à chaque pas (de près seulement). Désactivé (jeu d'origine) : pas d'empreintes. Réglage local. |
| `TracesSurNeige` | booléen | `true` |  | Les personnages qui marchent sur un sol enneigé (bloc de neige) y laissent des empreintes enfoncées, bleutées, par tous les temps, même sans neige qui tombe ; elles durent comme les traces dans la neige et ne font pas d'éclaboussure (de près seulement). Jeu d'origine : aucune. Désactivé : empreintes seulement sous la pluie ou la neige. Sans effet si TracesDePas est désactivé. Réglage local. |
| `DureeTraces` | décimal | `6` | 2 – 15 | Durée de vie d'une empreinte sous la pluie, en secondes (plus courte sous l'orage, trois fois plus longue dans la neige). Réglage local. |
| `EclairsFlash` | booléen | `true` |  | Flash lumineux des éclairs. Désactiver si les flashs gênent : l'éclair reste visible, sans flash (écran, lumière et nuages). Réglage local. |
| `EclairsRamifies` | booléen | `true` |  | Éclairs avec des branches (1 à 3 par éclair au sol). Désactivé : un trait simple. Jeu d'origine : pas d'éclairs. Réglage local. |
| `EclairsDansLesNuages` | booléen | `true` |  | Certains éclairs (environ un sur trois) illuminent seulement les nuages, sans trait au sol, avec un tonnerre plus sourd ; invisible si EclairsFlash est coupé (seul le tonnerre reste). Jeu d'origine : pas d'éclairs. Réglage local. |
| `EclairsProches` | entier | `15` | 0 – 50 | Part des éclairs (en %) qui tombent près de la caméra (25 à 60 blocs du point visé, jamais à moins de 20 blocs de la caméra), avec un tonnerre immédiat. Purement visuel : rien n'est touché. 0 = jamais. Jeu d'origine : pas d'éclairs. Réglage local. |
| `Annonces` | booléen | `true` |  | Bandeau de 5 s en haut de l'écran au début et à la fin de chaque épisode. Réglage local. |

## Interface

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `IconeMeteo` | booléen | `true` |  | Petite icône en haut à droite de l'écran tant que la météo change le comportement des Bricktrons (ralentissement, lanternes) ; au survol, le temps qu'il fait, ses effets exacts et la durée restante. Jeu d'origine : aucune. Réglage local. |
| `IconeDecalageX` | entier | `0` | -2000 – 0 | Décalage horizontal de l'icône, en pixels (négatif = vers la gauche). 0 = juste à gauche de la barre d'icônes du bord droit du jeu. Réglage local. |
| `IconeDecalageY` | entier | `0` | -76 – 2000 | Décalage vertical de l'icône, en pixels (positif = vers le bas). 0 = à 76 px du haut, sous le menu du coin supérieur droit du jeu. Réglage local. |

## Brume

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `BrumeBasse` | booléen | `true` |  | Nappes de brume qui flottent entre les îles, sous elles et au ras du sol, surtout au lever du jour et après la pluie ; elles se dissipent dans la matinée. Purement visuel : la vue des unités ne change pas. Désactivé (jeu d'origine) : pas de brume basse. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `ChanceBrumeMatin` | décimal | `60` | 0 – 100 | Chance (en %) qu'une matinée de jeu commence dans la brume (× 1,5 s'il a plu la veille, × 0,7 en hiver, jamais dans le désert si SelonBiome). 0 = jamais. Jeu d'origine : pas de brume basse. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `ChanceBrumeApresPluie` | décimal | `50` | 0 – 100 | Chance (en %) qu'une brume légère remonte du sol à la fin d'une pluie ou d'un orage. 0 = jamais. Jeu d'origine : pas de brume basse. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `DureeBrumeApresPluieMinutes` | décimal | `4` | 1 – 15 | Durée moyenne de la brume d'après la pluie, en minutes de jeu (moitié l'après-midi). En multijoueur, c'est la valeur de l'hôte qui compte. |
| `HeureFinBrume` | décimal | `10` | 8 – 12 | Heure du jeu à laquelle la brume du matin a fini de se dissiper (elle commence à s'amincir à 7 h 30). En multijoueur, c'est la valeur de l'hôte qui compte. |
| `DensiteBrume` | décimal | `1` | 0 – 2 | Nombre de nappes (1 = au plus 90 nappes et 50 filets au sol, moitié en qualité basse). 0 = aucune (jeu d'origine : pas de brume basse). DensiteParticules = 0 coupe aussi la brume. Réglage local. |
| `OpaciteBrume` | décimal | `1` | 0 – 2 | Épaisseur des nappes. 0 = invisibles (jeu d'origine : pas de brume basse). Réglage local. |
| `BrumeSousLesIles` | booléen | `true` |  | Mer de brume sous les îles, visible dans le vide entre elles. Désactivé : seulement les bancs entre les îles et les filets au sol. Réglage local. |

## CielEtVent

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `Vent` | booléen | `true` |  | Un vent commun pousse la pluie, la neige, la brume et les fumées dans la même direction, qui tourne lentement. Désactivé : pluie verticale, brume avec sa propre direction, sans vent commun. Jeu d'origine : pas de vent visible. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `ForceVentMax` | décimal | `1` | 0 – 2 | Multiplie la force du vent (0 = air calme, sans rafale ; la force de base reste plafonnée à 1, au-delà de 1 le vent atteint plus souvent ce plafond ; les rafales d'orage peuvent la pousser au-delà, jusqu'à 1,6). Jeu d'origine : 0. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `Rafales` | booléen | `true` |  | Coups de vent pendant les orages et les fortes pluies : feuilles, poussière et souffle. Jeu d'origine : aucun. Réglage local. |
| `NuagesSelonMeteo` | booléen | `true` |  | Les nuages foncent sous la pluie et l'orage, et défilent dans le sens du vent. Jeu d'origine : mêmes nuages par tous les temps. Réglage local. |
| `FumeesDansLeVent` | booléen | `true` |  | Les fumées des feux et des cheminées se couchent dans le vent. Jeu d'origine : fumée droite. Réglage local. |

## SolMouille

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `DureeSechageMinutes` | décimal | `3` | 1 – 15 | Temps, en minutes, pour que le sol sèche complètement après une forte pluie (deux fois plus la nuit, de 20 h à 6 h). Règle la durée du sol foncé et des flaques. Jeu d'origine : pas de sol mouillé. En multijoueur, c'est la valeur de l'hôte qui compte. |
| `SurfacesMouillees` | booléen | `true` |  | Le sol et les blocs foncent sous la pluie, puis sèchent (les shaders du jeu n'ont pas de brillance : assombrissement seul). Jeu d'origine : jamais. Réglage local. |
| `ForceSurfacesMouillees` | décimal | `1` | 0 – 1.5 | Intensité de l'effet de sol mouillé (1 = sol trempé 15 % plus sombre). Jeu d'origine : 0. 0 = désactivé. Réglage local. |
| `Flaques` | booléen | `true` |  | Des flaques se forment sur les surfaces planes après une longue pluie, puis sèchent. Jeu d'origine : aucune. Réglage local. |
| `OpaciteFlaques` | décimal | `1` | 0 – 1.5 | Intensité des flaques : à quel point elles assombrissent le sol, et leur petit reflet de ciel (1 = normal, sol mouillé 25 à 40 % plus sombre ; 1,5 = plus marquées). Jeu d'origine : pas de flaques. 0 = flaques désactivées. Réglage local. |
| `RefletsReels` | booléen | `true` |  | Les flaques reflètent vraiment la scène (ciel, murs, arbres, lanternes la nuit) grâce à une seconde caméra en basse résolution, rendue une image sur deux (coût attendu : 1 à 3 ms par rendu). Faux = flaques sombres avec une petite tache de ciel, plus légères. Le rendu léger reprend aussi tout seul en qualité basse ou si le reflet coûte trop cher. Jeu d'origine : pas de flaques. Réglage local. |
| `GouttesBordsDeToit` | booléen | `true` |  | L'eau goutte des bords de toit pendant et juste après la pluie. Jeu d'origine : aucune. Réglage local. |

## Test

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `ForcerMeteo` | liste | `Auto` |  | Pour tester : impose un temps (transition de 5 s). Auto = météo normale. Hôte seulement. |
| `ToucheMeteoSuivante` | raccourci | `LeftControl + F7` |  | Passe au phénomène suivant (Clair → Pluie → Orage → Neige → Brouillard → Clair), transition de 5 s. Hôte seulement ; chez un invité, affiche « Seul l'hôte décide de la météo. ». Revenir à Clair rend la main à la météo automatique. |
| `JournalDetaille` | booléen | `false` |  | Journalise chaque éclair, chaque message réseau et le bilan d'éclaboussures de chaque épisode. Réglage local. |
| `ForcerBrume` | booléen | `false` |  | Pour tester : brume au niveau maximal tout de suite (montée de 5 s), à toute heure. Hôte seulement. |
| `DiagnosticSurfaces` | booléen | `false` |  | Écrit dans le journal, une fois par partie, les shaders du sol, des blocs et des nuages (aide au développement, rien n'est modifié). Jeu d'origine : sans objet. Réglage local. |
| `ForcerHumidite` | décimal | `-1` | -1 – 1 | Pour tester : impose le niveau d'humidité du sol, de 0 (sec) à 1 (trempé). -1 = automatique (jeu d'origine : pas d'humidité). Hôte seulement. |


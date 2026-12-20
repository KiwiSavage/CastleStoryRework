[[English|Settings-AI]] · **Français**

# Réglages — Smarter Bricktrons 0.43.1

<!-- Page générée par outils/Generer-Wiki.py depuis mods/AI/Plugin.cs (AI 0.43.1) : ne pas modifier à la main. -->

Mod : [[Smarter Bricktrons|FR-Mod-IA]]

Ces réglages se changent en jeu avec **F1** (menu de configuration), ou dans le fichier `BepInEx/config/fr.kiwisavage.castlestoryrework.ai.cfg`. La plupart s'appliquent tout de suite. Les descriptions indiquent la valeur du jeu d'origine ; « 0 » ou « -1 » veut souvent dire « désactivé ».

## Inactivite

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `SecondesAvantNouvelEssai` | décimal | `6` |  | Un Bricktron disponible mais inactif depuis ce nombre de secondes oublie ses « cibles inaccessibles » et réessaie. Sans succès, le délai de ce Bricktron double à chaque essai (6, 12, 24… jusqu'à 120 s) et revient à cette valeur dès qu'il reprend une tâche. (Jeu d'origine : jamais tant qu'il ne réussit pas une tâche.) 0 = désactivé. |

## Construction

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `PenaliteBlocDejaVise` | entier | `50` |  | Pénalité de priorité quand un autre Bricktron vise déjà ce bloc (jeu d'origine : 10, ~10 m de distance). Plus grand = les Bricktrons se répartissent davantage sur le chantier. 10 = comportement d'origine. |
| `NouveauChantierAChaqueFois` | booléen | `true` |  | Les boutons Blocs / Structures / Blueprints créent un NOUVEAU chantier au lieu de revenir au dernier chantier Bâtir utilisé (InputModeController : UIGameObserver.projects.LastSelectedBuild). Pour agrandir un chantier : le choisir dans la liste des tâches, puis Blocs. |
| `DemolitionRemboursee` | booléen | `true` |  | Quand tu fais démolir une structure (plan de démolition), son contenu tombe au sol et 100 % de ses matériaux de construction sont rendus. Ne concerne pas les blocs/murs ni les destructions par l'ennemi. |
| `LivrerCeQuIlPorte` | booléen | `true` |  | Un Bricktron qui a déjà des matériaux en main peut les apporter directement à un bloc du chantier (le jeu d'origine refuse le bloc quand il a les mains pleines, et il va ranger ses matériaux). |
| `GarderMateriauxSecondes` | décimal | `8` |  | Quand un Bricktron d'un chantier « Bâtir » encore en cours se retrouve sans bloc avec des matériaux en main, il les garde ce nombre de secondes avant d'aller les ranger. IGNORÉ depuis 0.19.3 (immobilisait les Bricktrons sans jamais servir). |
| `PenaliteDernierAcces` | entier | `300` |  | Un bloc qui boucherait la dernière case libre d'où l'on peut poser un bloc voisin pas encore construit passe derrière (1 étage = 10 points). Évite les blocs inaccessibles et les Bricktrons murés. 0 = désactivé. |
| `BonusContinuite` | entier | `30` |  | Bonus pour continuer près du dernier bloc pris (même hauteur ou plus bas), pour finir une zone avant d'aller ailleurs. 0 = désactivé. |
| `RayonContinuite` | décimal | `8` |  | Distance (en cases) au-delà de laquelle le bonus de continuité tombe à 0. |
| `PrendreSeulementLeNecessaire` | booléen | `true` |  | Pour un bloc, un Bricktron ne prend que ce qu'il manque encore au bloc (le jeu d'origine prend tout ce qu'il peut porter, jusqu'à 20, et rapporte ensuite le surplus). |
| `BlocsVoisinsEnPlus` | entier | `3` |  | En plus du bloc visé, le Bricktron prend de quoi servir jusqu'à ce nombre de blocs voisins du même chantier qui attendent le même matériau (et que personne d'autre n'a pris). 0 = seulement le bloc visé. |
| `RayonBlocsVoisins` | décimal | `4` |  | Distance maximale (en cases) d'un bloc voisin pour qu'on prenne de quoi le servir. |

## Rythme

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `PauseApresTacheTicks` | entier | `3` |  | Pause après une tâche terminée, en ticks d'IA (30 par seconde). Jeu d'origine : 10. -1 = ne pas modifier. |
| `PauseApresEchecTicks` | entier | `15` |  | Pause après une tâche échouée, en ticks (30 par seconde). Jeu d'origine : 30. -1 = ne pas modifier. |

## Priorites

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `ForceDesPriorites` | décimal | `10` |  | Multiplie l'effet de la priorité manuelle des chantiers (Basse 0 / Moyenne 4 / Haute 8 / Verrouillée -10). Jeu d'origine : 1 (Haute = +8, compensé dès 8 ouvriers de plus -> les ouvriers s'étalent). 10 : un chantier Haute prend ses ouvriers avant les Moyenne, eux-mêmes avant les Basse ; Verrouillée = en pause. |
| `FideliteALaTache` | décimal | `6` |  | Bonus d'un Bricktron pour la tâche sur laquelle il travaille déjà, quand il choisit sa prochaine action. Jeu d'origine : 1 (2 pour Bâtir), alors que chaque ouvrier présent coûte -1 (lui compris) : à priorité égale, il change de tâche après chaque bloc pour équilibrer les équipes (« deux coups de pioche puis il part »). 6 : il reste, sauf si une autre tâche de même priorité a 5 ouvriers de moins. Ne change rien aux priorités. |

## Reactivite

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `RecalculImmediatApresChangement` | booléen | `true` |  | Recalcule la carte des zones accessibles dès qu'un bloc est posé/détruit ou le terrain creusé, au lieu d'attendre la fin du délai fixe (jeu d'origine : 200 ticks = 6,7 s ; patch DLL : 45 ticks = 1,5 s). |
| `DelaiMinimumSecondes` | décimal | `0.2` |  | Délai minimum entre deux recalculs, pour ne pas recalculer en boucle pendant un gros chantier. |
| `AttenteMaxTicks` | entier | `45` |  | Délai maximum entre deux recalculs de la carte des zones accessibles, en ticks (30 par seconde). Jeu d'origine : 200 (6,7 s) ; 45 = 1,5 s (ce que faisait le patch d'octets de la DLL). 0 = jeu d'origine (200). |
| `SelecteurParEchantillon` | booléen | `true` |  | Les chantiers choisissent leurs ouvriers avec le sélecteur « SampleSelector » en tenant compte de l'accès (ce que faisait le patch d'octets de la DLL). Jeu d'origine : désactivé (sélecteur « First », sans vérifier l'accès). |

## Fichiers du jeu (en memoire)

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `Actives` | booléen | `true` |  | Applique en mémoire, au chargement, les modifications des scripts Lua, du Livre et des langues (liste des tâches, nouveau chantier, vitesse x4, budgets de chemins…), pour ce plugin ET pour les plugins Logistics et Arcane s'ils sont installés (échelle, brouette, cristal bleu…). Les fichiers du jeu sur le disque ne sont pas modifiés. Un fichier déjà patché par Appliquer-Patchs.ps1 est reconnu. false = fichiers du jeu d'origine, et rien n'est publié pour eux dans le Lua : ni noms de chantiers (Project.CsrSummary, CsrSpeedLabel, icônes), ni, avec Logistics et Arcane, recette de la fournaise magique (CsrOperableType), commandes de menu (Déplacer la brouette, garder le cristal bleu/purifié) ou copie du plan de l'abri. Les structures de ces plugins restent créées (pour charger une sauvegarde qui en contient) mais n'apparaissent plus dans les menus. Nécessite de relancer le jeu. |

## Rangement

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `CorrigerRemplissageRateliers` | booléen | `true` |  | Corrige le calcul du remplissage d'un râtelier (le jeu ne voyait que « vide » ou « au moins un kit complet »), pour que les armes aillent compléter un râtelier entamé au lieu d'être éparpillées. |
| `BonusRatelierRempli` | décimal | `20` |  | Pour un kit complet rangé par un soldat : un râtelier plein compte comme s'il était plus proche de ce nombre de cases (même poids que le jeu pour les armes seules). 0 = râtelier le plus proche, comme à l'origine. |
| `BonusPaletteRemplie` | décimal | `30` |  | Une palette déjà entamée attire les ressources du même type : une palette pleine compte comme si elle était plus proche de ce nombre de cases. Le jeu ne le faisait que pour la pierre et les bûches (planches, fer, verre… à 0). 0 = comportement d'origine. |
| `RegrouperRateliers` | booléen | `true` |  | Quand un soldat ne trouve plus de râtelier avec la place pour tout son équipement, un ouvrier inactif déplace les objets du râtelier le moins rempli vers les autres pour en libérer un. |
| `RangerRateliersEnPermanence` | booléen | `true` |  | Les ouvriers inactifs regroupent aussi, en tâche de fond, les râteliers à moins de moitié pleins dans les plus remplis, sans attendre qu'un soldat manque de place. |
| `RenvoiRetourAuTravailSecondes` | décimal | `60` |  | Touche X (« Retour au travail ») juste après le chargement d'une partie : tant que l'IA n'a pas fini son premier calcul des régions, aucun râtelier ne paraît accessible et l'ordre de ranger l'équipement échoue (il fallait rappuyer). L'ordre d'un soldat que l'IA ne connaît pas encore est renvoyé une fois, dès qu'elle le connaît, pendant au plus ce nombre de secondes (hôte). Un autre ordre donné au soldat entre-temps annule le renvoi. Jeu d'origine : pas de renvoi. 0 = désactivé. |
| `PenaliteHauteurParBloc` | décimal | `3` |  | Pour choisir où ranger, chaque bloc de dénivelé entre le Bricktron et la palette compte comme ce nombre de cases de distance en plus : les palettes du bas (ou du même étage) sont remplies avant celles en haut d'un escalier. 0 = jeu d'origine (distance à vol d'oiseau). |
| `PalettesReservees` | booléen | `true` |  | Quand une palette est réglée sur « n'accepter que » une ressource, des ouvriers inactifs en retirent les autres ressources et y apportent la ressource demandée depuis les palettes non réservées (le jeu d'origine attend simplement qu'elle arrive). |

## Vitesse

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `VitesseMax` | entier | `4` |  | Le bouton « Vitesse x2 » fait défiler x1, x2, x3… jusqu'à cette vitesse. 2 = comportement d'origine. Au-delà de 4, la physique et l'IA peuvent devenir saccadées. |

## Bloques

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `DelaiSecondes` | décimal | `30` |  | Un ouvrier est signalé « bloqué » quand, pendant ce temps, tous les blocs de son chantier qu'il essaie sont inaccessibles et qu'il n'en prend aucun. Un bandeau s'affiche en haut de l'écran. 0 = désactivé. |
| `TouchePourAllerVoir` | liste | `F7` |  | Sélectionne le Bricktron bloqué suivant et y amène la caméra (un clic sur le bandeau fait pareil). |

## Raccourcis

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `MonterPriorite` | liste | `KeypadPlus` |  | Monte la priorité du chantier sélectionné (comme le bouton du jeu, marche aussi en multijoueur). |
| `BaisserPriorite` | liste | `KeypadMinus` |  | Baisse la priorité du chantier sélectionné. |

## Reparation

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `SurTouteLaCarte` | booléen | `true` |  | Une tâche « Réparation » répare tous les blocs abîmés de la carte, pas seulement ceux de sa zone. Il suffit d'en créer une et d'y affecter quelques Bricktrons. Utilise la liste des briques abîmées du jeu (pas de parcours de la carte). false = zone d'origine. |

## Soldats

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `MemoireAttaqueSecondes` | décimal | `10` |  | Les soldats visent en priorité, parmi les ennemis à portée, ceux qui ont abîmé un bloc, une structure ou un Bricktron depuis moins de ce nombre de secondes (au lieu du plus proche). 0 = choix d'origine. |

## Chemins

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `EtapesAmeliorationChemin` | entier | `400` |  | Nombre maximum d'étapes pour améliorer un chemin trouvé (jeu d'origine : 100, codé en dur). Plus grand = trajets plus directs, un peu plus de calcul. 100 = comportement d'origine. |

## Deplacements

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `CalculCheminMultiplicateur` | décimal | `4` |  | Mesuré en jeu : un calcul de chemin prenait 50 à 150 images (1 à 2,5 s, jusqu'à 16 s) parce que le jeu n'explore que 160 à 400 cases par mise à jour du Bricktron, qui attend sur place pendant ce temps (arrêts, à-coups). Multiplie ce nombre de cases par mise à jour pour tous les Bricktrons (pas les Corruptrons). 1 = jeu d'origine. |
| `EtapesAmeliorationParMiseAJour` | entier | `8` |  | Étapes d'amélioration du chemin enchaînées dans une même mise à jour (jeu d'origine : 1 étape, puis attente). |
| `AttenteAvantCroisement` | décimal | `0.7` |  | Un Bricktron bloqué par un allié (escalier ou couloir d'une case) le traverse après ce nombre de secondes au lieu d'attendre puis de recalculer son chemin. 0 = jeu d'origine (seules certaines professions traversent). |
| `DegagerBricktronsCoinces` | booléen | `true` |  | Un Bricktron dont le pas suivant tombe sans arrêt sur une case sans sol (le jeu déclare alors son chemin bloqué des dizaines de fois par seconde, au même endroit) est replacé sur la case libre la plus proche. |
| `JournalDesArrets` | booléen | `true` |  | Écrit toutes les 2 minutes dans le journal les arrêts en marche des Bricktrons (chargés ou non, sur un escalier, en escalade, bousculade) et les endroits les plus touchés. |
| `CalculCheminSansAttente` | booléen | `true` |  | Le calcul du chemin commence dans la même mise à jour du Bricktron au lieu d'attendre la suivante (un Bricktron n'est mis à jour que toutes les 15-25 images : c'était l'essentiel du temps d'arrêt). Effet au prochain lancement du jeu. |
| `CalculCheminChargeMultiplicateur` | décimal | `4` |  | Un Bricktron chargé ne peut pas escalader : son chemin est beaucoup plus long à trouver, et le jeu ne calcule qu'un petit nombre de cases par image (160 à 400) ; il attend sur place pendant le calcul, d'où les arrêts et les à-coups. Multiplie ce budget par image pour les Bricktrons chargés. 1 = jeu d'origine. |
| `LissageDiagonales2` | booléen | `false` |  | EXPÉRIMENTAL, désactivé : les Bricktrons coupent en diagonale au lieu de marcher en escalier. Le jeu refuse ces pas en diagonale (blocages et à-coups en boucle) ; ne pas activer pour l'instant. |

## Chantiers

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `LimiteChantiers` | entier | `30` |  | Nombre maximum de chantiers/tâches (jeu d'origine : 15). Tous les joueurs d'une partie doivent avoir la même valeur. |
| `SupprimerVidesApresSecondes` | décimal | `20` |  | Un chantier Bâtir qui n'a plus aucun plan à construire (terminé, ou créé sans rien poser) et qui n'est pas sélectionné et n'a plus d'ouvrier affecté est supprimé après ce délai (par l'hôte seulement en multijoueur). Jeu d'origine : seulement au moment où on le désélectionne ou où son dernier ouvrier part. 0 = désactivé. |


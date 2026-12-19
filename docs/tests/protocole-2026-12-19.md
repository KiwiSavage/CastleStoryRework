# Protocole de test : ce qui reste à valider sur `development` (19/12/2026)

Ce protocole fait l'ordre de passage. Le détail de chaque étape (quoi construire, quoi regarder, lignes du journal)
est dans les protocoles déjà écrits, cités à chaque séance.

## Avant la partie (fait le 19/12)
- DLL installées dans `work\Castle Story\BepInEx\plugins` et contrôlées octet par octet avec `bin\Release` :
  IA 0.41.3, Logistique 0.1.3, Magique 0.2.1, Perf 0.9.2, Diag 0.14.2, Météo 0.1.1, Agriculture 0.1.0,
  Ennemis 0.1.0, Rival 0.1.0, Garderobe 0.1.0.
- Journal précédent (premier lancement avec les nouveaux identifiants, 9 lignes « Réglages repris ») sauvegardé dans
  `BepInEx\csr_debug\`.
- Déjà validé, à ne pas refaire : échelles (y compris hautes), chantier de brouette, poussée et déchargement visible,
  ordres du joueur et changement de métier, ordres de roue, escaliers, trousse de fer au râtelier, sacoche au cou.

**Le jeu écrase `LogOutput.log` à chaque lancement** (la séance d'avant passe dans `LogOutput.log.1`, puis elle est perdue) :
prévenez-moi après chaque séance, ou au plus tard après deux, pour que je copie le journal.

## Séance 1 : nouveaux identifiants, second lancement (2 min, priorité)
`docs/tests/protocole-guid.md`, section « Second lancement ».
- Lancer le jeu jusqu'au menu, puis fermer.
- À voir : **aucune** ligne `Réglages repris de l'ancien fichier` ; les réglages changés dans F1 sont toujours là.

## Séance 2 : Logistique 0.1.3, ce qui reste (30 à 45 min, priorité)
1. **Trousse renforcée et rangement** (`protocole-logistique-0.1.2.md`, étape 7) : fabriquer une trousse renforcée
   (4 fer, 1 engrenage, 2 blocs de planches). Elle doit arriver au râtelier, et la suivante en file démarrer. Puis
   clic droit sur un porteur de trousse pour la ranger au râtelier (étape 7.4).
2. **Pont-levis et herse** (étape 8) : les construire à côté de la porte lourde, les lever et les abaisser depuis
   leur roue. Pont relevé ou herse baissée : personne ne passe. Après rechargement : pont abaissé, herse levée.
3. **Rails et wagons** (`protocole-rails-wagons.md`, étapes 0 à 7 marquées **prioritaire**) : menu et coûts, voie
   droite et virage, pente, wagon posé et chargé par les mineurs, poussée, montée, déchargement et retour.
4. Multijoueur (étape 9) : seulement si un second joueur avec les mêmes plugins est disponible.

## Séance 3 : Météo, partie E (15 min)
`docs/tests/protocole-meteo.md`, partie E : sol mouillé, flaques et gouttes des bords de toit. Ctrl+F7 passe à la
météo suivante. Si le temps le permet, regarder aussi le ciel, les rafales, les fumées et les éclairs ramifiés
pendant un orage, et la neige sur une carte froide.

## Séance 4 : Agriculture (20 min)
Rien n'a encore été vu en jeu au-delà du chargement (bilan du 16/12). En bac à sable : poser un plan Champ, laisser
semer, attendre la pousse, récolter, vérifier le resemis, puis sauvegarder et recharger. Critères :
`docs/design/agriculture.md`.

## Séance 5 : Ennemis, le Voltron (40 min)
`docs/tests/protocole-ennemis.md`, étapes **priorité** : archers qui abattent un volant (4), mort comme un Corruptron (6),
Corruptron recyclé (7), sauvegarde et rechargement en pleine vague (9).

## Séance 6 : Rival (1 h, en deux fois si besoin)
1. `docs/tests/protocole-rival-menu.md`, parties A à D : le mode « Rival » au menu, cartes, conquête ordinaire sans
   Rival, partie Rival.
2. `docs/tests/protocole-rival.md`, étapes **priorité** : base du Rival (2), alerte et 1re attaque (3), réparation (6),
   sauvegarde et rechargement (7), victoire en détruisant son cristal (8).

## Séance 7 : Garde-robe (45 min)
Garderobe doit encore être relue avant le test : séance facultative cette fois-ci.
`docs/tests/protocole-garderobe.md`, étapes **priorité** : la roue (2), chapeaux, teintes, sacs et prénoms (3), gains et
paliers en Invasion (6), Bricktron habillé qui meurt (7), persistance des points au redémarrage (9).

## À me rapporter
- Après chaque séance : ce que vous avez vu (une phrase suffit par étape), et prévenir pour que je copie le journal.
- En cas de freeze ou de comportement bizarre : l'heure approximative, et Ctrl+F12 pour un rapport de bug
  (`BepInEx\rapports\<date>`).
- Une étape sautée n'est pas un échec : dites seulement laquelle.

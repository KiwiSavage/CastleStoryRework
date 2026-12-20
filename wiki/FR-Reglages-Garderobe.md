[[English|Settings-Garderobe]] · **Français**

# Réglages — Wardrobe 0.1.2

<!-- Page générée par outils/Generer-Wiki.py depuis mods/Garderobe/Plugin.cs (Garderobe 0.1.2) : ne pas modifier à la main. -->

Mod : [[Wardrobe|FR-Mod-Garderobe]]

Ces réglages se changent en jeu avec **F1** (menu de configuration), ou dans le fichier `BepInEx/config/fr.kiwisavage.castlestoryrework.garderobe.cfg`. La plupart s'appliquent tout de suite. Les descriptions indiquent la valeur du jeu d'origine ; « 0 » ou « -1 » veut souvent dire « désactivé ».

## Garde-robe

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `Activer` | booléen | `true` |  | Bricktrons personnalisés : points gagnés en jouant, bouton « Garde-robe » de la roue (clic droit maintenu sur un Bricktron sélectionné seul), chapeaux, teintes et sacs. Purement visuel. Jeu d'origine : false (rien de tout cela). |
| `PointsParBloc` | entier | `1` | 0 – 10 | Points pour un bloc terminé par vos Bricktrons (un bloc reposé au même endroit le même jour ne compte qu'une fois). Jeu d'origine : 0. 0 = les blocs ne rapportent rien. |
| `RessourcesParPoint` | entier | `5` | 0 – 100 | Unités de ressources déposées dans vos stocks pour gagner 1 point. Jeu d'origine : 0. 0 = les ressources ne rapportent rien. |
| `PointsParVague` | entier | `25` | 0 – 500 | Remplacé par PointsVagueInvasion (refonte des paliers) : n'est plus lu. |
| `PointsVagueInvasion` | entier | `40` | 0 – 500 | Points d'Invasion pour une vague de Corruptrons repoussée (hôte ou solo). Version 0.1.1 : 25. Jeu d'origine : 0. 0 = désactivé. |
| `PointsCristalConquete` | entier | `40` | 0 – 500 | Points de Conquête pour la première prise de chaque cristal par votre faction dans une partie (le reprendre après l'avoir perdu ne rapporte rien ; les cristaux de départ ne comptent pas). Jeu d'origine : 0. 0 = désactivé. |
| `PointsVictoireConquete` | entier | `300` | 0 – 5000 | Points de Conquête pour une victoire en Conquête, une fois par partie, s'il y avait au moins un adversaire au début (rien pour une défaite). Jeu d'origine : 0. 0 = désactivé. |
| `PointsParJour` | entier | `10` | 0 – 500 | Points à chaque aube atteinte. Jeu d'origine : 0. 0 = désactivé. |
| `PlafondBlocs` | entier | `300` | 0 – 5000 | Points de blocs gagnés au plus par jour de jeu (remis à zéro à l'aube). Jeu d'origine : pas de points. 0 = sans plafond. |
| `PlafondRessources` | entier | `200` | 0 – 5000 | Points de ressources gagnés au plus par jour de jeu (remis à zéro à l'aube). Jeu d'origine : pas de points. 0 = sans plafond. |
| `PointsBacASable` | booléen | `false` |  | Remplacé par PointsAutresModes (repris une fois : vrai devient « Invasion ») : n'est plus lu. |
| `PointsAutresModes` | liste | `Aucun` |  | Type de points gagné en bac à sable, en Grab the Gems et dans les autres modes sans type (ressources souvent illimitées) : Aucun, Invasion ou Conquête. L'éditeur, le tutoriel et l'île des crédits ne rapportent jamais rien. Jeu d'origine : pas de points. Aucun = pas de points dans ces modes. |
| `ReserveCommune` | booléen | `false` |  | Un seul compteur pour les deux voies, comme en 0.1.1 : les onglets Invasion et Conquête montrent la somme de vos points, et un achat la dépense (d'abord les points de la voie achetée). Les gains restent notés par type. Jeu d'origine : sans objet. false = chaque voie se paie avec les points de son mode. |
| `PrixMode1` | entier | `800` | 0 – 100000 | Prix du palier 1 de chaque voie (Invasion : … ; Conquête : …), payé avec les points du mode de la voie. Version 0.1.1 : 100. Jeu d'origine : rien à débloquer. 0 = gratuit. |
| `PrixMode2` | entier | `2000` | 0 – 100000 | Prix du palier 2 de chaque voie (Invasion : … ; Conquête : …), payé avec les points du mode de la voie. Version 0.1.1 : 250. Jeu d'origine : rien à débloquer. 0 = gratuit. |
| `PrixMode3` | entier | `4000` | 0 – 100000 | Prix du palier 3 de chaque voie (Invasion : … ; Conquête : …), payé avec les points du mode de la voie. Version 0.1.1 : 500. Jeu d'origine : rien à débloquer. 0 = gratuit. |
| `PrixMode4` | entier | `7000` | 0 – 100000 | Prix du palier 4 de chaque voie (Invasion : … ; Conquête : …), payé avec les points du mode de la voie. Version 0.1.1 : 1000. Jeu d'origine : rien à débloquer. 0 = gratuit. |
| `PrixMode5` | entier | `12000` | 0 – 100000 | Prix du palier 5 de chaque voie (Invasion : … ; Conquête : …), payé avec les points du mode de la voie. Version 0.1.1 : 2000. Jeu d'origine : rien à débloquer. 0 = gratuit. |
| `PrixPalier1` | entier | `100` | 0 – 100000 | Remplacé par PrixMode1 à PrixMode5 (refonte des paliers) : n'est plus lu. |
| `PrixPalier2` | entier | `250` | 0 – 100000 | Remplacé par PrixMode1 à PrixMode5 (refonte des paliers) : n'est plus lu. |
| `PrixPalier3` | entier | `500` | 0 – 100000 | Remplacé par PrixMode1 à PrixMode5 (refonte des paliers) : n'est plus lu. |
| `PrixPalier4` | entier | `1000` | 0 – 100000 | Remplacé par PrixMode1 à PrixMode5 (refonte des paliers) : n'est plus lu. |
| `PrixPalier5` | entier | `2000` | 0 – 100000 | Remplacé par PrixMode1 à PrixMode5 (refonte des paliers) : n'est plus lu. |
| `PrixPalier6` | entier | `3000` | 0 – 100000 | Remplacé par PrixMode1 à PrixMode5 (refonte des paliers) : n'est plus lu. |
| `BandeauGains` | booléen | `true` |  | Petit bandeau en haut de l'écran : « +40 points d'Invasion (vague 12) », au plus un toutes les 10 s (les gains se cumulent). Jeu d'origine : false. false = seulement les messages des boutons de la garde-robe. |
| `ApparencesAuHasard` | booléen | `false` |  | Les nouveaux Bricktrons de votre faction reçoivent un chapeau, une teinte et un sac au hasard parmi les objets débloqués. Jeu d'origine : false. |
| `JournalDetaille` | booléen | `false` |  | Écrit chaque gain de points au journal BepInEx (« [Garde-robe] +N (source) »). Jeu d'origine : false. |
| `RemettreAZero` | booléen | `false` |  | Case qui se décoche seule : cocher deux fois en 10 s remet à zéro les trois types de points ET les paliers débloqués des deux voies sur cette machine (sans nouvelle reprise de l'ancien fichier). Jeu d'origine : sans objet. |
| `RetirerToutesTenues` | booléen | `false` |  | Case qui se décoche seule : cocher deux fois en 10 s retire chapeau, teinte et sac de TOUS les Bricktrons de votre faction (comme « Tout retirer (tous) » dans la roue du Bricktron). Points et paliers débloqués inchangés. En partie seulement : cochée à l'écran titre, elle se décoche sans rien faire. Jeu d'origine : sans objet. |
| `ToutDebloquer` | booléen | `false` |  | Pour les essais : tous les paliers des deux voies, plus les teintes Jaune et Blanc, sont considérés comme débloqués tant que la case est cochée, sans toucher aux points ni au fichier. Jeu d'origine : sans objet. |
| `BoutonEcranTitre` | booléen | `true` |  | Bouton « Garde-robe » dans la colonne de gauche du menu de l'écran titre, juste avant « Quitter » (copie d'un bouton du jeu ; en repli, bouton à droite de la colonne) : voir ses points et débloquer des paliers sans lancer de partie. Jeu d'origine : sans objet. false = pas de bouton à l'écran titre. |
| `BoutonEnPartie` | booléen | `true` |  | Bouton « Garde-robe » en partie : dans la colonne de gauche du menu Échap, juste avant « Quitter » (même place qu'à l'écran titre), et dans le menu de la roue dentée du HUD. Jeu d'origine : sans objet. false = fenêtre accessible seulement depuis l'écran titre (l'habillage reste dans la roue du Bricktron). |
| `PauseFenetre` | booléen | `true` |  | Met la partie en pause (la pause du jeu) tant que la fenêtre de la garde-robe est ouverte, en solo seulement ; jamais en multijoueur. Jeu d'origine : sans objet. false = la partie continue derrière la fenêtre. |
| `ConfirmerDeblocage` | booléen | `true` |  | Dans la fenêtre de la garde-robe, « Débloquer » demande un second clic dans les 5 s (« Confirmer »). Jeu d'origine : sans objet. false = un seul clic débloque. |
| `MiniaturesRendues` | booléen | `true` |  | Miniatures des objets de la fenêtre rendues en 3D à partir des modèles du jeu (une par image à l'ouverture, gardées en mémoire). Jeu d'origine : sans objet. false = silhouettes dessinées, sans rendu. |


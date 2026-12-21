[[English|Settings-Logistique]] · **Français**

# Réglages — Logistics 0.2.3

<!-- Page générée par outils/Generer-Wiki.py depuis mods/Logistique/Plugin.cs (Logistique 0.2.3) : ne pas modifier à la main. -->

Mod : [[Logistics|FR-Mod-Logistique]]

Ces réglages se changent en jeu avec **F1** (menu de configuration), ou dans le fichier `BepInEx/config/fr.kiwisavage.castlestoryrework.logistique.cfg`. La plupart s'appliquent tout de suite. Les descriptions indiquent la valeur du jeu d'origine ; « 0 » ou « -1 » veut souvent dire « désactivé ».

## Echelle

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `Activer` | booléen | `true` |  | Ajoute la structure « Échelle » (menu Structures, à poser contre un mur). À côté d'une échelle, un Bricktron peut grimper même en portant des matériaux. Jeu d'origine : pas d'échelle. Tous les joueurs d'une partie multijoueur doivent avoir le même réglage. |
| `CasesTraversables` | booléen | `false` |  | Rend les cases de l'échelle traversables (ancien comportement). Désactivé : on ne marche pas dans l'échelle, ce qui évite de tomber du haut du mur quand la colonne dépasse. |
| `VitesseEscalade` | décimal | `2` |  | Le long d'une échelle, les Bricktrons grimpent ce nombre de fois plus vite (1 = comme un mur). |
| `GrimpeursParColonne` | entier | `1` |  | Nombre de Bricktrons à la fois sur une même colonne d'échelles (montée et descente confondues) ; les suivants attendent leur tour au bout de l'échelle sans être comptés comme bloqués. Jeu d'origine : sans objet (pas d'échelle). 0 = sans limite (ancien comportement : plusieurs Bricktrons superposés sur l'échelle). |

## Brouette

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `SeuilVidage` | entier | `12` |  | Nombre d'objets à partir duquel une brouette posée est ramenée au stockage le plus proche pour y être vidée (elle l'est aussi après 20 s sans nouveau dépôt). Le vidage est confié à son ouvrier dès qu'il est libre, sinon à un ouvrier sans travail proche. Jeu d'origine : pas de brouette ; Logistique 0.1.0 : seulement quand le jeu la jugeait pleine, ce qui n'arrivait presque jamais. 0 = seulement quand elle est vraiment pleine. |
| `OrdresRoue` | booléen | `true` |  | Ajoute à la roue de la brouette (clic droit) trois ordres : « Attendre qu'elle soit pleine » / « Vider dès que possible », « Laisser ici » et « Vider ». Ordres réservés à l'hôte d'une partie à plusieurs. Le mode et la place ne sont pas sauvegardés. Jeu d'origine : pas de brouette ; Logistique 0.1.1 : seulement « Déplacer ». false = boutons cachés et mode « Attendre » ignoré. |
| `AttendrePleineParDefaut` | booléen | `false` |  | Mode des brouettes à la construction et au chargement d'une partie : true = elles ne partent vider que pleines (seuil SeuilVidage), sans la règle des 20 s. Se change brouette par brouette dans sa roue. Jeu d'origine : pas de brouette ; Logistique 0.1.1 : false (pleine ou 20 s sans dépôt). |

## Outils améliorés

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `Activer` | booléen | `true` |  | Deux trousses d'outils à forger (fer, renforcée) et à ranger au râtelier : un ouvrier qui en porte une prend des outils teintés et travaille plus vite. false = recettes absentes de la forge et trousses sans effet. Pris en compte au prochain chargement d'une partie (au plus tard au redémarrage du jeu). Jeu d'origine : false (pas d'outils améliorés) ; Logistique 0.1.1 : idem. Tous les joueurs d'une partie multijoueur doivent avoir le même réglage. |
| `MultiplicateurFer` | décimal | `1.5` | 1 – 3 | Vitesse des gestes de travail (abattre, miner, creuser, terrasser) d'un ouvrier portant la trousse de fer. 1 = aucun effet. Jeu d'origine : 1 ; Logistique 0.1.1 : pas d'outils améliorés. Même valeur pour tous les joueurs. |
| `MultiplicateurRenforce` | décimal | `2` | 1 – 4 | Vitesse des gestes de travail d'un ouvrier portant la trousse renforcée. 1 = aucun effet. Jeu d'origine : 1 ; Logistique 0.1.1 : pas d'outils améliorés. Même valeur pour tous les joueurs. |
| `AccelererConstruction` | booléen | `true` |  | Accélère aussi les coups de marteau (construction, réparation) et le travail aux engins de siège. false = seulement la hache et la pioche. Jeu d'origine : false ; Logistique 0.1.1 : pas d'outils améliorés. |
| `PrioriteTachesOutil` | décimal | `3` | 0 – 12 | Bonus de priorité qu'un ouvrier portant une trousse donne aux tâches qui demandent un outil accéléré par la trousse (abattre, miner, creuser, terrasser ; construire et réparer si AccelererConstruction) quand il choisit son travail. Un cran de priorité du joueur (basse, moyenne, haute) vaut 4 : sous 4, les priorités du joueur passent avant ; 8 ou plus les dépasse. 0 = désactivé. Jeu d'origine : 0 (pas de trousse) ; Logistique 0.2.2 : 0. Hôte seulement. |


# Feuille de route

Tenue par l'agent chef-de-projet. Les idées viennent des retours de l'utilisateur ; chaque entrée passe par une fiche
de `docs/design/` avant d'être codée.

## Cycle en cours (IA 0.41.1, Logistique 0.1.1, Magique 0.1.1, Perf 0.9.1, Diag 0.14.1)
- Corrections des retours de partie du 13/12/2026 : brouettes (profession, chantier, vidage visible, escaliers),
  échelles en hauteur, freezes, autel de cristal, portail en arche. Partie de validation faite (portails, roue et pierre
  validés en jeu le 13/12/2026) ; reste la publication.

## Prochaine mise à jour

### Magique : unité de construction au cristal purifié (idée de l'utilisateur, 13/12/2026)
- Le cristal bleu purifié (raffiné à l'autel) sert à créer une **nouvelle unité de construction**.
- Elle **fait voler les ressources** jusqu'au chantier pour construire, **avec une portée limitée**.
- À concevoir (game-designer + character-designer) : coût en cristal purifié, portée, vitesse et capacité de lévitation,
  apparence (assets du jeu existants), effets (lucioles, lueur bleue comme le portail), interaction avec l'IA de
  construction (`BuildGoal`, `Project`), multijoueur (hôte seulement ou synchronisé).
- Conçu (« mage bâtisseur ») : `docs/design/mage-batisseur.md` et `docs/design/personnages/mage-batisseur.md`, décisions
  de l'utilisateur du 13/12/2026 consignées. Reste : développement, premier chantier du cycle suivant.

### Nouveau mod : météo (demande de l'utilisateur, 13/12/2026)
- Plugin de contenu séparé (`Meteo`, dépendant de l'IA comme Logistique et Magique) : pluie, neige, brouillard, orages…
- À concevoir (game-designer) : effets visuels et sonores (assets du jeu existants), durée et fréquence, effets sur le jeu
  (vitesse des Bricktrons, visibilité, feux, cultures) ou purement visuel, réglages, multijoueur (météo décidée par l'hôte)
  et coût en performance.
- Proposition rédigée : `docs/design/meteo.md` (couche posée sur le cycle jour/nuit du jeu, V1 recommandée, 10 questions ouvertes).
- **Brume** (demande de l'utilisateur, 13/12/2026) : nappes de brume basses qui flottent entre les îles et au ras du
  sol, surtout au lever du jour et après la pluie, puis se dissipent dans la matinée. À concevoir avec le reste : rendu
  (particules ou plans transparents, distance de brume du jeu `Sunlight.SetBrumeDistance`), densité, effet ou non sur la
  visibilité et le coût en performance.

### Nouveau mod : agriculture (demande de l'utilisateur, 13/12/2026)
- Plugin de contenu séparé (`Agriculture`, dépendant de l'IA comme Logistique, Magique et Météo) : le jeu d'origine n'a
  ni champs ni cultures (constat de la fiche météo).
- À concevoir (game-designer) : champs à délimiter comme une zone ou à poser comme un plan, cultures (blé, légumes…)
  et leurs stades de pousse, semis et récolte par les Bricktrons (nouvelle tâche ou métier, lien avec `Rangement`,
  `Portage`, stockages), produits obtenus et usage (nourriture ? les Bricktrons ne mangent pas dans le jeu d'origine :
  à décider, par exemple recettes, commerce, fabrication), apparence à partir des assets du jeu (herbe, plantes, terre),
  lien avec la météo (pluie qui fait pousser, neige qui arrête la croissance), multijoueur et sauvegardes.

### Nouveau mod : ennemis (« Enemies », demande de l'utilisateur, 13/12/2026)
- Plugin de contenu séparé (dépendant de l'IA) : nouveaux ennemis, dont des **monstres volants**.
- À concevoir (game-designer + character-designer) : types d'ennemis (à partir des Corruptrons et des assets du jeu),
  déplacement en vol (le jeu n'a que des ennemis au sol : chemin aérien, cibles, atterrissage), attaques et dégâts
  sur les Bricktrons et les blocs, défenses possibles (archers, arbalétriers, tours ; lien avec le pont-levis et la herse
  de Logistique), apparition (vagues du mode Invasion, nuits d'orage avec le mod Météo), réglages de difficulté,
  multijoueur (IA ennemie sur l'hôte) et sauvegardes.

### Nouveau mode de jeu : contre une faction IA (demande de l'utilisateur, 13/12/2026)
- Une **faction de Bricktrons adverse dirigée par l'IA**, qui se développe comme le joueur (récolte, stockage,
  construction, fabrication d'équipement, recrutement par ses lucioles) et dont le but est de **détruire le cristal du
  joueur**, pendant que le joueur doit détruire le sien. C'est comme une partie Conquête multijoueur, mais l'adversaire
  est l'IA.
- Dans un **mod à part** (décision de l'utilisateur), dépendant de l'IA ; nom : « Rival ».
- À concevoir (game-designer) :
  - « cerveau » de la faction : ordre de développement (économie, puis défenses, puis armée), choix des plans de
    construction (plans du jeu ou bases préfabriquées), répartition des métiers ;
  - attaque : quand lancer une vague, composition de l'armée (soldats, archers, artificiers), trajet jusqu'au cristal,
    et franchissement des murs (échelles, démolition) ;
  - défense : réaction aux attaques du joueur, réparation ;
  - niveaux de difficulté (vitesse de décision, bonus de ressources), triche ou non sur la vision (brouillard de guerre) ;
  - réutilisation des factions et des cristaux du mode Conquête du jeu (`AffiliationComponent`, équipes, condition de
    victoire), cartes compatibles (deux points de départ) ;
  - performance (deux fois plus de Bricktrons), sauvegardes, et multijoueur (plusieurs joueurs contre l'IA ?).
- Prérequis : une IA de nos Bricktrons fiable (cœur du mod IA), réutilisée telle quelle pour la faction adverse.

### Logistique : rails et wagons (demande de l'utilisateur, 13/12/2026)
- Dans le plugin Logistique (décision de l'utilisateur), à côté des échelles et de la brouette : rails à poser comme des
  blocs ou des plans, et wagons qui transportent des ressources (et peut-être des Bricktrons).
- À concevoir (game-designer) : pose des rails (droits, virages, pentes, aiguillages), coût, chargement et déchargement
  des wagons par les ouvriers ou automatique aux stockages, traction (poussé par un Bricktron, pente, autre), lien avec
  la brouette et l'IA de livraison (`Livraison`, `Portage`), apparence à partir des assets du jeu, multijoueur et
  sauvegardes.

### Logistique : pont-levis et herse (demande de l'utilisateur, 13/12/2026)
- Deux structures de château mobiles : un **pont-levis** qui se lève et s'abaisse au-dessus d'un fossé ou d'un vide,
  et une **herse** (grille) qui monte et descend dans une porte.
- Dans le plugin Logistique (décision de l'utilisateur), à côté des échelles, de la brouette et des rails.
- À concevoir (game-designer) :
  - commande : roue du clic droit (« Ouvrir » / « Fermer »), levier, ou automatique (fermeture à l'approche des
    Corruptrons, ouverture pour les Bricktrons) ;
  - effet sur le chemin : la case est franchissable seulement quand c'est ouvert (lien de chemin activé ou coupé, comme
    `LiensChemin` pour les portails et les échelles), et ce que font les Bricktrons et les ennemis bloqués devant ;
  - apparence et animation de mouvement à partir des assets du jeu (planches, fer, chaînes), avec un son ;
  - tailles, coût, plan fantôme, solidité face aux attaques ;
  - multijoueur (état décidé par l'hôte) et sauvegardes (état ouvert ou fermé conservé).

### Logistique : menu contextuel de la brouette (demande de l'utilisateur, 13/12/2026)
- Une roue du clic droit propre à la brouette (tag de PieMenu, comme la roue du portail `CsrPortail` de Magique),
  avec trois ordres :
  - **« Attendre qu'elle soit pleine pour vider »** : l'ouvrier ne vide la brouette dans un stockage que lorsqu'elle
    est pleine, au lieu de la vider après chaque tournée ;
  - **« Laisser ici »** : l'ouvrier pose la brouette à l'endroit visé et la libère (elle reste là jusqu'au prochain
    ordre ou au prochain ouvrier qui la prend) ;
  - **« Vider »** : l'ouvrier va tout de suite vider la brouette dans le stockage le plus proche qui a de la place.
- À concevoir (game-designer) :
  - à qui s'adresse l'ordre (la brouette visée, l'ouvrier qui la pousse, ou les Bricktrons sélectionnés) ;
  - si « Attendre qu'elle soit pleine » est un réglage durable de cette brouette ;
  - comment l'état choisi s'affiche (infobulle, icône) ;
  - lien avec le vidage visible et l'abri de brouette (`Brouette`, `BrouetteNet`) ;
  - multijoueur (ordre exécuté chez l'hôte) et sauvegardes (mode de la brouette conservé).

## Plus tard
- Spam « ne va pas miner : il porte Iron » (IA).
- Mémoire au-delà du tas maximal annoncé par Perf.

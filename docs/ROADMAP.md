# Feuille de route

Tenue par l'agent chef-de-projet. Les idées viennent des retours de l'utilisateur ; chaque entrée passe par une fiche
de `docs/design/` avant d'être codée.

## Cycle en cours (Logistique 0.1.3 ; publiés le 19/12/2026 : IA 0.41.3, Logistique 0.1.2, Magique 0.2.1, Perf 0.9.2, Diag 0.14.2, Météo 0.1.1)
- Logistique 0.1.3 : **validée en jeu le 19/12/2026** avec la DLL publiable (échelles hautes, menu sans pont-levis ni
  rails, brouettes, outils améliorés ; `docs/tests/protocole-logistique-0.1.3-publiable.md`). Non revus : chantier de
  brouette, coups accélérés au palier 2 (trousse de fer), multijoueur.
  Le pont-levis et la herse, les rails et wagons ne sont compilés que dans la version d'essai (`build.bat`,
  `-p:Essai=true`) : ils restent hors des paquets publiés tant qu'ils n'ont pas été testés en jeu (décision du 19/12/2026).
- Météo 0.1.2 : **validée en jeu le 19/12/2026** (pluie, orage, brume, ralentissement ; `docs/tests/protocole-meteo.md`).
  Magique 0.2.2 : description seulement, aucun changement de code.

## Prochaine mise à jour

### Magique : unité de construction au cristal purifié (idée de l'utilisateur, 13/12/2026)
- Le cristal bleu purifié (raffiné à l'autel) sert à créer une **nouvelle unité de construction**.
- Elle **fait voler les ressources** jusqu'au chantier pour construire, **avec une portée limitée**.
- À concevoir (game-designer + character-designer) : coût en cristal purifié, portée, vitesse et capacité de lévitation,
  apparence (assets du jeu existants), effets (lucioles, lueur bleue comme le portail), interaction avec l'IA de
  construction (`BuildGoal`, `Project`), multijoueur (hôte seulement ou synchronisé).
- Conçu (« mage bâtisseur ») : `docs/design/mage-batisseur.md` et `docs/design/personnages/mage-batisseur.md`, décisions
  de l'utilisateur du 13/12/2026 consignées. **Développé dans ce cycle (Magique 0.2.0)**, relu et corrigé ; test en jeu
  en cours (`docs/tests/protocole-mage-batisseur.md`).
- **À faire : fabrication pièce par pièce, comme les armes et armures du jeu** (retour du 18/12/2026 : « la baguette a
  été perdu je crois », « est-ce que je peux reconstruire une baguette seule ? », puis décision de l'utilisateur : les
  outils seront fabriqués de la même manière que le reste des armes et armures, pièce par pièce).
  - Aujourd'hui : la commande du kit (recette Lua n° 101 : 2 cristaux purifiés, 1 planche, 1 tissu) met bien trois
    recettes en file (baguette 250, cape 249, chapeau 248), mais la file de l'atelier les **regroupe** en une seule
    ligne (`Grouper`, affichage « x1 » au lieu de « x3 ») : impossible d'en retirer une ; une baguette perdue oblige à
    refaire cape et chapeau.
  - Voulu : chaque pièce apparaît **séparément dans la file**, avec son coût, comme les pièces d'armure du jeu. On
    lance la fabrication d'un mage bâtisseur, puis on **retire de la file les pièces qui n'intéressent pas** (garder
    seulement la baguette, par exemple).
  - À vérifier : coût réparti par pièce (une pièce sans ingrédient n'est pas fabricable), suivi du kit à l'autel
    (`SuivreSiKit`, pièce suivante attendue), retrait d'une ligne (`RemoveRecipeAt`, déjà protégé), multijoueur (même
    plugin chez tous), sauvegardes (identifiants 248 à 250 inchangés).
  - Même principe pour les **outils améliorés** de Logistique (trousses à la forge) et les futurs outils `Csr…`.
  - Lié : relevé des pièces égarées (`PiecesEgarees.cs`, Magique 0.2.0), qui doit dire comment la baguette s'est perdue.

### Nouveau mod : météo (demande de l'utilisateur, 13/12/2026)
- Plugin **autonome** (`Meteo`, ne dépend pas de l'IA) : pluie, neige, brouillard, orages…
- À concevoir (game-designer) : effets visuels et sonores (assets du jeu existants), durée et fréquence, effets sur le jeu
  (vitesse des Bricktrons, visibilité, feux, cultures) ou purement visuel, réglages, multijoueur (météo décidée par l'hôte)
  et coût en performance.
- Proposition rédigée : `docs/design/meteo.md` (couche posée sur le cycle jour/nuit du jeu, V1 recommandée, 10 questions ouvertes).
- **Brume** (demande de l'utilisateur, 13/12/2026) : nappes de brume basses qui flottent entre les îles et au ras du
  sol, surtout au lever du jour et après la pluie, puis se dissipent dans la matinée. À concevoir avec le reste : rendu
  (particules ou plans transparents, distance de brume du jeu `Sunlight.SetBrumeDistance`), densité, effet ou non sur la
  visibilité et le coût en performance. **Fiche rédigée le 18/12** : `docs/design/meteo-brume.md` (couche d'ambiance
  à part, sans effet de jeu : brume du matin et d'après la pluie, nappes de particules à la texture des nuages du jeu,
  9432 étendu en fin de message ; 7 questions dans `docs/QUESTIONS.md`, « Brume basse (Météo, 18/12) »).
- **Traces de pas mouillées** (demande de l'utilisateur, 18/12/2026) : section ajoutée à
  `docs/design/meteo-effets-pluie.md` (empreintes posées à plat par un système de particules, au rythme des évènements
  de pas de l'animation ou de la distance parcourue, gerbe à chaque pas, plus durables dans la neige ; local). 6
  questions dans `docs/QUESTIONS.md`, « Traces de pas (Météo, 18/12) ».
- **Effets visuels de la pluie — fiche rédigée** (demande de l'utilisateur, 13/12/2026) :
  `docs/design/meteo-effets-pluie.md`. Pluie arrêtée par les toits avec éclaboussures, puis éclaboussures aux pieds
  des personnages (Météo 0.1.0) ; surfaces mouillées après diagnostic ; flaques et bords de toit plus tard.
  5 questions dans `docs/QUESTIONS.md`.
- **Suite de la Météo — fiche rédigée le 18/12** (demande « lancer la roadmap pour la météo ») :
  `docs/design/meteo-suite.md`. Humidité et vent communs décidés par l'hôte (fin du message 9432), puis cinq lots :
  **A socle** (diagnostic des shaders, humidité, vent, pluie inclinée, brume dans le vent, état public et demande
  d'orage pour Ennemis), **B ciel et vent** (nuages assombris, rafales, fumées), **C orage** (éclairs ramifiés, dans les
  nuages, impacts proches), **D surfaces mouillées** (selon le diagnostic), **E flaques et gouttes des bords de toit**.
  Premier lot recommandé : A. 8 questions dans `docs/QUESTIONS.md`, « Suite de la Météo (18/12) ».
  Lot A codé le 18/12 (avec l'icône de météo), lot B (ciel, rafales, fumées) et lot C (éclairs ramifiés, dans les nuages, proches) codés le 18/12, avec la carte froide (neige au lieu de pluie sur sol enneigé) ; tous en attente du test en jeu.
  Lots D (surfaces mouillées : assombrissement seul, cas B du diagnostic) et E (flaques, gouttes des bords de toit)
  codés le 18/12, purement locaux ; en attente du test en jeu (`docs/tests/protocole-meteo.md`, partie E). Les cinq
  lots de la fiche sont codés ; les 8 questions sont tranchées.
- **À la sortie de Météo** : passer `[Test] DiagnosticSurfaces` à faux par défaut dans `mods/Meteo/Plugin.cs`
  (laissé à vrai pour le test du lot A).

### Nouveau mod : agriculture (demande de l'utilisateur, 13/12/2026)
- Plugin de contenu séparé (`Agriculture`, dépendant de l'IA comme Logistique, Magique et Météo) : le jeu d'origine n'a
  ni champs ni cultures (constat de la fiche météo).
- À concevoir (game-designer) : champs à délimiter comme une zone ou à poser comme un plan, cultures (blé, légumes…)
  et leurs stades de pousse, semis et récolte par les Bricktrons (nouvelle tâche ou métier, lien avec `Rangement`,
  `Portage`, stockages), produits obtenus et usage (nourriture ? les Bricktrons ne mangent pas dans le jeu d'origine :
  à décider, par exemple recettes, commerce, fabrication), apparence à partir des assets du jeu (herbe, plantes, terre),
  lien avec la météo (pluie qui fait pousser, neige qui arrête la croissance), multijoueur et sauvegardes.
- **V1 codée (16/12/2026), en attente du test en jeu** : Agriculture 0.1.0 (`mods/Agriculture`, fiche
  `docs/design/agriculture.md`). Plan « Champ » (`CsrChamp`, 1 fibre) sur herbe ou terre, semis d'une plante du jeu,
  pousse en 8 min (pluie ×1,5, neige ×0), récolte des seules plantes mûres (2 fibres) par la zone de récolte, resemis
  automatique, sauvegarde `csr_agriculture.json`, réseau n° 9433/9440. Prochaine étape : code-reviewer puis game-tester
  (11 critères) ; questions ouvertes en fin de `docs/QUESTIONS.md`.

### Nouveau mod : ennemis (« Enemies », demande de l'utilisateur, 13/12/2026)
- Plugin de contenu séparé (dépendant de l'IA) : nouveaux ennemis, dont des **monstres volants**.
- À concevoir (game-designer + character-designer) : types d'ennemis (à partir des Corruptrons et des assets du jeu),
  déplacement en vol (le jeu n'a que des ennemis au sol : chemin aérien, cibles, atterrissage), attaques et dégâts
  sur les Bricktrons et les blocs, défenses possibles (archers, arbalétriers, tours ; lien avec le pont-levis et la herse
  de Logistique), apparition (vagues du mode Invasion, nuits d'orage avec le mod Météo), réglages de difficulté,
  multijoueur (IA ennemie sur l'hôte) et sauvegardes.
- **V1 codée (16/12/2026), en attente du test en jeu** : Ennemis 0.1.0 (`mods/Ennemis`, fiche `docs/design/ennemis.md`).
  Le Voltron, Corruptron volant (coût 4, 60 % des PV), dans les vagues d'Invasion dès la vague 4 et les attaques de
  Conquête (25 % du budget au plus, ×1,5 pendant un orage avec Météo) : vol sans chemin, piqué sur les Bricktrons à
  découvert (les toits protègent), pose sur les blocs exposés du sommet. Hôte seulement, sans message réseau en V1.
  Prochaine étape : code-reviewer puis game-tester (10 critères) ; choix du codage en fin de `docs/QUESTIONS.md`.
  V2 : Crawler en vague, porteur, baliste.
- **Boss de vague** (demande de l'utilisateur, 19/12/2026) : un ennemi unique, bien plus fort, qui mène certaines
  vagues d'Invasion (et peut-être les grosses attaques de Conquête). Accueil prévu : le mod Ennemis, après la
  validation en jeu de sa V1 (Voltron). À concevoir (game-designer, puis character-designer pour l'apparence ;
  fiche `docs/design/boss-de-vague.md`) :
  - **apparence** à partir des assets du jeu seulement : Corruptron agrandi, teinté, avec une aura ou des particules
    (rien d'externe), reconnaissable de loin ; nom et courte annonce à son arrivée (bandeau, son du jeu) ;
  - **rythme** : une vague sur N (par exemple toutes les 5 vagues), coût pris sur le budget de la vague, et la vague
    elle-même un peu allégée pour rester jouable ;
  - **capacités** : beaucoup de PV, coups qui cassent plusieurs blocs, une ou deux capacités spéciales (renfort de
    Corruptrons, charge contre les murs, onde qui projette les Bricktrons), faiblesses lisibles pour le joueur
    (archers, pièges, pont-levis et herse de Logistique) ;
  - **interface** : barre de vie à l'écran tant qu'il est en vie ;
  - **récompense** à sa mort : ressources rares (cristal, fer), lien possible avec Magique (cristal bleu) et avec
    les points de la Garde-robe ;
  - réglages F1 (activé, fréquence, puissance), hôte seulement en multijoueur (message réseau à réserver s'il faut
    montrer la barre de vie aux invités), sauvegarde en pleine vague, mode Rival (la faction IA n'en a pas en V1).
- Questions ouvertes : `docs/QUESTIONS.md`, section « Boss de vague ».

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
- **V1 codée (16/12/2026), en attente du test en jeu** : Rival 0.1.0 (`mods/Rival`, fiche `docs/design/rival.md`).
  Conquête solo : une couleur libre devient le Rival (faction ordinaire, pas `isAI`), avec un cristal maison éloigné,
  4 ouvriers, 2 chevaliers, 2 archers et une base de pierre générée autour du cristal (enceinte crénelée, porte, deux
  tours, caserne, dépôt), réparée blocs par blocs. Budget militaire virtuel (revenu × difficulté), achats 60 %
  chevaliers / 40 % archers sous un plafond, attaque du cristal du joueur toutes les 9 min (alerte 30 s avant), garnison
  gardée au château. Moitié moins de cristaux corrompus. Hôte seulement, solo seulement, sans message réseau (9435
  reste réservé). Prochaine étape : code-reviewer puis game-tester ; choix du codage en fin de `docs/QUESTIONS.md`.
- **Mode « Rival » au menu codé (18/12/2026), en attente du test en jeu** (fiche `docs/design/mode-rival-menu.md`) :
  un mode de jeu à part, juste après Conquête dans le menu solo (solo uniquement), avec sa vignette, et des presets
  Facile, Normal et Difficile. Il est créé en mémoire, sans rien écrire dans le dossier du jeu. La Conquête ordinaire
  n'a plus de Rival ; le réglage `Difficulte` est supprimé. Emblème de la vignette en attente de l'utilisateur.
  Reste pour la V2 :
  - vraie économie : ouvriers qui récoltent, stockent et construisent la base (plans du jeu) au lieu d'une base posée
    d'un coup et d'un budget virtuel ; fabrication d'équipement, recrutement par les lucioles ;
  - option dans le menu de Conquête (aujourd'hui réglage F1 `Actif`) ; plans de base en fichier plutôt que dans le code ;
  - archers postés sur les tours, vraie porte, hallebardiers et artificiers, franchissement des murs (échelles,
    démolition) ;
  - multijoueur (plusieurs joueurs contre le Rival, message 9435) ; prise des cristaux neutres ;
  - réaction fine aux attaques du joueur (aujourd'hui : garnison seulement).

### Logistique : rails et wagons (demande de l'utilisateur, 13/12/2026)
- **État (16/12)** : conçu (`docs/design/rails-wagons.md`) et **codé dans Logistique 0.1.2 (V1), non testé en jeu** :
  plans Rail / Rail en pente / Wagon (copies de la palette), voies sans aiguillage à deux bouts, chargement par les
  porteurs au bout le plus éloigné du stockage, wagon poussé par un ouvrier, vidage au stockage à 12 cases, roue
  Partir / Attendre plein / Vider (hôte seulement), positions aux invités par le message 9431. Choix et écarts :
  fin de `docs/QUESTIONS.md` (16/12). Reste (V2) : aiguillages et boucles, Bricktrons transportés, fantôme rouge hors
  rail, pose par glisser, état du trajet sauvegardé, ordres de roue des invités, collisions.
- Dans le plugin Logistique (décision de l'utilisateur), à côté des échelles et de la brouette : rails à poser comme des
  blocs ou des plans, et wagons qui transportent des ressources (et peut-être des Bricktrons).
- À concevoir (game-designer) : pose des rails (droits, virages, pentes, aiguillages), coût, chargement et déchargement
  des wagons par les ouvriers ou automatique aux stockages, traction (poussé par un Bricktron, pente, autre), lien avec
  la brouette et l'IA de livraison (`Livraison`, `Portage`), apparence à partir des assets du jeu, multijoueur et
  sauvegardes.

### Logistique : pont-levis et herse (demande de l'utilisateur, 13/12/2026)
- **État (14/12)** : conçu (`docs/design/pont-levis-herse.md`) et **implémenté dans Logistique 0.1.2, à tester en jeu**
  (structures `CsrPontLevis` / `CsrHerse` copiées de la porte lourde, roue Lever / Abaisser, cases du tablier retirées
  du chemin quand le pont est relevé, réseau par la porte d'origine). Choix faits en attendant les réponses :
  `docs/QUESTIONS.md` (14/12). Reste : sauvegarde de l'état, treuil manœuvré par un Bricktron, fermeture automatique
  à l'approche des ennemis (avec le mod Ennemis), tailles réglables, son propre.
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

### Logistique : outils améliorés (demande de l'utilisateur, 13/12/2026)
- Dans le plugin Logistique (décision de l'utilisateur) : des versions **améliorées des outils** des ouvriers (marteau,
  hache, pioche) qui les font **travailler plus vite** : construire, abattre, miner.
- Piste technique : le jeu lit déjà une efficacité par outil (`Tool.EfficiencyOf`, valeur `Accessoire` de la
  description de l'apparence, archétypes `Hammer` / `Axe` / `Pick`) ; les nouveaux outils seraient des clones des
  outils existants (`Csr…`, comme les pièces du kit de mage) avec une efficacité plus haute, fabriqués à un atelier.
- À concevoir (game-designer) :
  - paliers (par exemple fer, puis acier ou renforcé), gain de vitesse par palier et réglage F1 du multiplicateur
    (valeur du jeu d'origine indiquée) ;
  - coût et atelier de fabrication (forge, atelier existant), déblocage éventuel ;
  - apparence : outil d'origine teinté ou orné (aucun asset externe), icône ;
  - comportement : le meilleur outil est-il choisi automatiquement au râtelier (`SelectBestTool`) ; usure ou non ;
  - lien avec le mage bâtisseur (Magique) et l'IA de répartition, équilibrage face au rythme de la partie ;
  - multijoueur (hôte) et sauvegardes (outils `Csr…` conservés, sauvegardes lisibles avec le réglage coupé).
- Fiche rédigée : `docs/design/outils-ameliores.md` (trousse d'outils à la forge, 2 paliers, gestes accélérés ;
  10 questions dans `docs/QUESTIONS.md`). Avant de coder : vérifier `CanChopTrees` (inventaire vide exigé),
  `DropUnrelatedTools`, l'emplacement accessoire, et créer dans l'IA un point d'extension commun pour
  `SelectBestTool` / `Occupation.Get*FromToolbag`, déjà patchés par le mage de Magique.
- **Codé dans Logistique 0.1.2** (`OutilsAmeliores.cs`, relu, à tester en jeu) : trousses de fer et renforcée à la
  forge (recettes Lua 102 et 103, recettes C# n° 245 et 240), outils teintés, gestes accélérés, réglages F1 « Outils améliorés ».

### Personnalisation des Bricktrons gagnée en jouant (demande de l'utilisateur, 13/12/2026)
- Demande de l'utilisateur : « un système de personnalisation des bricktrons au fur et à mesure qu'on gagne des
  points en jouant ».
- Plugin d'accueil à décider (IA, ou nouveau mod de contenu dépendant de l'IA).
- À concevoir (game-designer, puis character-designer pour les apparences) :
  - **points** : ce qui en rapporte (blocs posés, ressources récoltées, ennemis vaincus, nuits survécues, temps de
    jeu…), par partie ou cumulés sur toutes les parties (fichier à part, hors sauvegarde du jeu), affichage ;
  - **personnalisations** : couleurs, chapeaux et accessoires tirés des assets existants (aucun asset externe),
    teintes de peau ou de vêtements, prénoms ; déblocage par paliers de points ;
  - **interface** : où choisir (fiche du Bricktron, menu dédié), par Bricktron ou par faction ;
  - **jeu** : purement esthétique ou avec de petits bonus (à équilibrer, réglage F1 pour les couper) ;
  - multijoueur (apparence vue par les autres joueurs, numéro UNet à réserver) et sauvegardes (lisibles sans le mod).
- Fiche rédigée : `docs/design/personnalisation-bricktrons.md` (plugin « Bricktrons personnalisés », points cumulés
  sur la machine, chapeaux d'Halloween 2016 du jeu, bouton « Garde-robe » dans la roue, fichier compagnon hors
  sauvegarde, 9440/9441 à réserver ; 8 questions ouvertes).
- **Codé dans Garderobe 0.1.0** (`mods/Garderobe`, plugin à part dépendant de l'IA, à relire puis à tester en jeu) :
  points cumulés sur la machine (blocs, ressources, aubes, vagues), 6 paliers, 10 chapeaux d'Halloween 2016, 12 teintes,
  4 sacs et une écharpe, prénoms du jeu, sous-menu « Garde-robe » de la roue, fichier `csr_garderobe.json`.
  Prochaine étape : code-reviewer puis game-tester. Reste pour une version suivante :
  - multijoueur : diffuser les apparences (n° 9441 / 9442 à réserver avec l'accord de l'utilisateur) ;
  - garde-robe pour les métiers sans menu « Self » (hallebardier, arbalétrier, alchimiste, artificier) ;
  - tête repliée pour la citrouille, l'œil et l'extraterrestre ; sac caché pendant un portage ;
  - petits bonus (fiche : coupés par défaut) ; autres sources de points (ennemis vaincus) ;
  - écran de garde-robe dédié (aperçu, total de points) au lieu des boutons de la roue.

### Nouveau mod : sauvegarde automatique (« Autosave », demande de l'utilisateur, 19/12/2026)
- Demande de l'utilisateur : « un système d'autosave dans un mod à part ».
- Constat dans le code du jeu : `Asset_Map.SaveType` déclare `Autosave` et `Quicksave`, mais le jeu ne s'en sert
  jamais lui-même. Le type d'une sauvegarde est relu depuis son `meta.json` (`Asset_Map.cs`, l.422-425) ; la l.882
  ne vaut que pour les anciennes sauvegardes (`SetMapInfoFromLegacy`). Le jeu ne sauvegarde donc jamais seul, et un
  plantage ou un freeze fait perdre toute la partie depuis la dernière sauvegarde manuelle.
- Plugin à part, **autonome** comme Météo (ne dépend pas de l'IA), nom provisoire `CastleStoryRework_Autosave`,
  GUID `fr.kiwisavage.castlestoryrework.autosave`, tag `autosave-v<v>`.
- À concevoir (game-designer, fiche `docs/design/autosave.md`) :
  - **déclencheur** : intervalle réglable (F1, 10 min par défaut, 0 = désactivé), plus éventuellement avant une vague
    d'invasion et à l'aube ; jamais pendant un menu, un chargement ou un combat en cours si le jeu le permet ;
  - **méthode** : passer par la sauvegarde du jeu (`Asset_Map` → `GetJsonGameState("save")`, chemin du menu « Sauvegarder »)
    pour garder des fichiers lisibles sans le mod ; repérer le point d'appel Lua (`GameMenu.lua`, `GS_TopMenu*.lua`) ;
  - **rotation** : N emplacements tournants (3 par défaut), nommés « Autosave 1…N » ou marqués `SaveType.Autosave`
    s'il s'affiche proprement dans la liste des sauvegardes, sans écraser les sauvegardes manuelles ;
  - **gel** : mesurer la durée d'une sauvegarde (Diag) ; si elle fige le jeu plusieurs secondes, bandeau « Sauvegarde
    automatique… » avant, et report si l'utilisateur est en train de construire ;
  - **multijoueur** : hôte seulement (les invités ne sauvegardent pas), aucun message réseau a priori ;
  - **cohérence avec les autres mods** : Météo remet les vitesses d'origine pendant `GetJsonGameState` (déjà fait),
    vérifier que la Garde-robe et la brouette n'écrivent rien d'incohérent pendant une sauvegarde déclenchée en jeu.
- **Existant : un autre mod d'autosave sur Thunderstore** (non maintenu depuis 2022). Il écrase **un seul** emplacement (`SaveType.Autosave` « --Auto Quicksave-- » ou
  `Quicksave`) toutes les N secondes de temps réel, par `Asset_Map.CreateShellFrom(GameParam.Map, MapType.Save)` +
  `Disk_WriteAsNew`, puis `Disk_Overwrite`, qui sont les méthodes de sauvegarde du jeu lui-même. **Notre code est écrit indépendamment, à
  partir du code du jeu** (décision de l'utilisateur, 19/12/2026 : on ne cite pas ce mod). Limites qu'il faut éviter :
  - le minuteur continue au menu principal : la première sauvegarde ratée arrête l'autosave jusqu'à la partie suivante ;
  - il compte aussi pendant la pause, et ne vérifie ni l'hôte en multijoueur, ni un combat ou un chargement en cours ;
  - les réglages se font dans un fichier Lua à écrire soi-même (`Info/Lua/modconf/auto_qsave.lua`), relu par un
    `FileSystemWatcher` recréé à chaque chargement, qui appelle Lua hors du fil principal ;
  - pas de rotation, pas de bandeau, pas de mesure du gel.
  Notre mod garde donc sa raison d'être : réglages F1, rotation, hôte seulement, minuteur en temps de jeu et seulement
  en partie, sauvegarde avant les vagues.
- **Fiche rédigée** : `docs/design/autosave.md` (19/12) : `CreateShellFrom` + `Disk_WriteAsNew` sous
  `Info/UGC/Saves/Autosave N`, marqueur `csr_autosave.json`, minuteur en temps réel de jeu actif, report pendant un
  placement ou une vague, sauvegarde 60 s avant une vague, hôte seulement ; diagnostic `il_find.py` sur
  `BaseMapSaverMenu.OnSave` et `MenuCalls.QuickSave` avant de coder. Questions 10 à 17 dans `docs/QUESTIONS.md`.
- Publication : page Nexus et paquet Thunderstore à créer, ajout au Complete Pack une fois validé en jeu.

## Textes anglais et français selon la langue du jeu (demande de l'utilisateur, 13/12/2026)

- Tous les textes vus par le joueur, dans **tous les mods** (Météo en premier, puis IA, Logistique, Magique, Perf,
  Diag), s'affichent en **français si le jeu est en français, en anglais sinon** (langue lue par
  `I2.Loc.LocalizationManager.CurrentLanguage`, langues installées du jeu : `Info/Languages/English` et `French`).
- Existant : bandeaux de Météo et de la brouette déjà bilingues (fonctions `Francais()` en double), clés des plans et
  objets ajoutées aux deux `language.csv` par les superpositions de Logistique et Magique.
- Fait (13/12/2026, à tester en jeu) : `mods/Commun/Langue.cs` (`Langue.Francais`, `Langue.T(fr, en)`, code de
  langue du jeu relu toutes les 500 ms ; l'ancien test sur le nom de langue, un GUID, affichait l'anglais aux joueurs
  français) ; bandeaux Météo, brouette et Bricktrons bloqués, bouton de vitesse, messages des portails, noms des
  échelles, de la brouette, du portail et de la fournaise magique, infobulles et coût du portail et de la fournaise
  (clés ajoutées aux deux `language.csv`). Reste : Diag (outil de dépannage), journaux BepInEx (français voulu).
- Proposition F1 (non faite) : garder clés et sections telles quelles (noms dans les `.cfg`) et traduire seulement
  l'affichage dans ConfigManager (`NomsFrancais.cs` : table anglaise choisie avec `Langue.Francais`, descriptions
  écrites en deux langues séparées par un repère) ; réglages F1 (sections, noms, descriptions) : à étudier, car les clés servent aussi de noms
  dans les fichiers `.cfg` et ne doivent pas changer.
- Pièges : invités multijoueur dans une autre langue (chaque machine affiche dans sa langue, jamais de texte traduit
  envoyé sur le réseau), textes construits avant le chargement des langues du jeu.

## Identifiants des plugins sans nom personnel (décision de l'utilisateur, 13/12/2026) — fait le 19/12/2026

- Noms anglais validés : Smarter Bricktrons (IA), Logistics, Arcane (Magique), Weather (Météo), Performance (Perf), Diagnostics (Diag), Farming (Agriculture), Enemies (Ennemis), Rival, Wardrobe (Garderobe) (décisions des 13/12 et 18/12/2026).
- **Fait (IA 0.41.3, Logistique 0.1.2, Magique 0.2.1, Perf 0.9.2, Diag 0.14.2, Météo 0.1.1)** : tous les GUID sont en `fr.kiwisavage.castlestoryrework.<mod>` (demande de l'utilisateur du 19/12 : « il faut uniformiser »). L'ancien préfixe ne reste que dans `Rapport.AncienPrefixeGuid` (`mods/Commun/Rapport.cs`), pour la reprise des réglages.
- Reprise automatique (`Rapport.ReprendreAncienFichier`, au début de `Rapport.Initialiser`) : si l'ancien fichier de réglages existe et pas le nouveau, il est recopié sous le nouveau nom, la configuration est rechargée et l'ancien est renommé en `.ancien` ; une ligne dans le journal. `Migration.Reprendre` (IA → Logistique/Magique) lit l'ancien fichier de l'IA, sa copie `.ancien` ou le nouveau fichier.
- **Testé en jeu le 19/12/2026 : validé.** Les 9 anciens fichiers ont été repris (9 lignes « Réglages repris » dans le journal), renommés en `.ancien`, avec des valeurs identiques une fois les commentaires retirés. Les 10 plugins se chargent sans erreur ; la Garde-robe garde ses 4427 points.
- Reste : publication des six paquets avec l'accord de l'utilisateur, ce qui corrige aussi les README Thunderstore. Les DLL déjà publiées gardent l'ancien identifiant : une IA 0.41.3 avec un Logistique ou un Magique plus ancien ne charge pas ces derniers (« absent ou trop ancien » dans le journal) ; les CHANGELOG demandent de tout mettre à jour ensemble.
- Hors périmètre (choix de l'utilisateur) : réécrire l'historique git.

## Mod pack complet (demande de l'utilisateur, 18/12/2026)

- Demande de l'utilisateur : « faire un mod pack complet qui contiendra tout ».
- Un seul paquet à installer pour avoir tous les mods de Castle Story Rework, en plus des paquets séparés qui restent
  publiés tels quels.
- Pistes, selon la plateforme (à préciser par le chef de projet, puis à valider par l'utilisateur) :
  - **Thunderstore** : paquet « modpack » sans DLL, qui ne contient que `manifest.json` (avec la liste `dependencies`
    de tous les paquets KiwiSavage, à leur version publiée), `README.md` et `icon.png` ; le gestionnaire de mods installe
    tout d'un coup, BepInEx compris ;
  - **Nexus Mods** : soit un zip unique qui contient toutes les DLL (BepInEx inclus ou non), soit une « Collection »
    Nexus qui regroupe les pages existantes ;
  - **GitHub Releases** : un zip « tout-en-un » joint à chaque release, construit par `outils\Construire-Paquets.ps1`
    (nouvelle option `-Mod Pack`).
- **Décidé par l'utilisateur (18/12/2026)** : pas de Diag (outil de dépannage) ; ConfigManager (F1) inclus ; BepInEx
  inclus dans le zip tout-en-un (pas sur Thunderstore, où le gestionnaire l'ajoute) ; nom « Castle Story Rework –
  Complete Pack » ; sur Nexus, **un zip sur une nouvelle page et une Collection** qui regroupe les pages des mods
  (installation par Vortex) ; numéro de version propre au pack (tag `pack-v<version>`), qui augmente quand l'un des
  mods change.
- Vérifications : `Verifier-Depot.py` contrôle que les dépendances du pack suivent les versions des mods ; profil Nexus
  (`docs/nexus-profil.md`) et README mis à jour à sa sortie.
- **Outillage fait (18/12/2026), pack 0.1.0 non publié** : `mods/Pack/` (`composition.json`, point unique à tenir à
  jour ; `publication/` manifest, README, CHANGELOG, icône ; `licences/`), `Construire-Paquets.ps1 -Mod Pack` (zip
  Thunderstore sans DLL et zip tout-en-un avec BepInEx 5, IA, Logistique, Magique, Perf et ConfigManager),
  `Verifier-Depot.py` (section « Complete Pack »), tag `pack-` dans `Taguer-Versions.py` / `Generer-Versions.py`.
  Contient seulement les mods déjà publiés : Météo, Agriculture, Ennemis, Rival et Garde-robe y entreront à leur
  publication (`publie: true` dans `composition.json`).
- **Publié** (pack 0.1.2 le 19/12/2026) : page Nexus mods/11, Thunderstore `KiwiSavage/CastleStoryRework_CompletePack` ;
  `publier.yml` publie seul le brouillon `pack-v<v>` (job `pack`). **Pas de Collection Nexus** : elle ne se crée que
  depuis Vortex, qui n'a pas d'extension Castle Story (constat du 19/12/2026). Reste : test du zip tout-en-un sur une
  copie propre du jeu.
- **À la sortie** : `docs/nexus-profil.md` (anglais et français), README du dépôt (tableau des dossiers, avec
  `mods/Pack`), `docs/PUBLICATION.md`, et retirer « (non publié) » du titre de l'entrée « Pack 0.1.0 » de
  `docs/CHANGELOG.md`.

## Plus tard
- Nom de l'abri à brouettes en anglais : le nom d'un plan sauvegardé (`__CUSTOMNAME`) n'est affiché que dans le
  champ éditable du plan sélectionné (`SidebarFloatingMenu.lua`, `BlueprintSelection.GetCurrentName`) et sert de
  chemin de sauvegarde : le traduire à l'affichage pourrait renommer le plan du joueur. Laissé en français
  (question dans `docs/QUESTIONS.md`). Réglé : spam « ne va pas miner : il porte Iron » (limité depuis IA 0.41.1).
- Mémoire au-delà du tas maximal annoncé par Perf.

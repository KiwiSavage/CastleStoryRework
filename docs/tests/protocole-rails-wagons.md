# Protocole de test : Rails et wagons V1 (Logistique 0.1.2)

Ce protocole vérifie la V1 des rails et des wagons. Références :
- fiche `docs/design/rails-wagons.md` (critères d'acceptation 1 à 13) ;
- choix et écarts du codage en fin de `docs/DECISIONS.md` (section « Logistique 0.1.2 : rails et wagons ») ;
- entrée Logistique 0.1.2 de `docs/CHANGELOG.md`, paragraphes « Rails et wagons (V1) », « À observer (rails et
  wagons) » et « Relecture (rails et wagons) ».

Le code est dans `mods/Logistique/` :
- `Rails.cs` : objets et plans, coût, voies, apparence des rails ;
- `Wagon.cs` : conduite du wagon (attente, poussée, déchargement, retour) et roue du clic droit ;
- `Plugin.cs` : section F1 « Rails et wagons ».

## État avant la partie (vérifié le 2026-12-16)

- `dotnet build mods\Logistique\CastleStoryRework.Logistique.csproj -c Release -nologo` : **réussi, 0 avertissement,
  0 erreur**.
- Les DLL **Logistique 0.1.2** (16/12 22:04) et **AI 0.41.2** de `work\Castle Story\BepInEx\plugins\` sont identiques,
  octet par octet, à celles de `bin\Release\` (même MD5). **Rien à copier.**
- `fr.kiwisavage.castlestoryrework.logistique.cfg` n'a pas encore de section « Rails et wagons » : elle sera ajoutée au
  premier lancement, avec les valeurs par défaut.
- Le `LogOutput.log` actuel date du 15/12 : il ne contient encore aucune ligne `[Rails]`.
- BepInEx **écrase** `LogOutput.log` à chaque lancement du jeu, et ses lignes n'ont pas d'heure. Enchaîner les étapes
  **sans quitter le jeu** autant que possible (menu, puis chargement). Avant chaque relancement, **copier**
  `LogOutput.log` vers `BepInEx\csr_debug\rails-partie1.log`, puis `rails-partie2.log`, etc.

### Ce qui n'est pas un échec (limites connues de la V1)
- **Pas de fantôme rouge** pour un wagon hors rail : le plan se pose, puis le wagon reste immobile et le bandeau dit
  « Le wagon doit être posé sur un rail. ».
- Le wagon se pose **sur la case à côté** d'un rail (deux objets ne partagent pas une case). Il saute ensuite sur la
  voie la plus proche, à moins de 1,6 m. Une fois accroché, il partage la case d'un rail.
- **Pas d'aiguillage** : un croisement, une fourche ou une boucle rend la voie inutilisable. Deux rails parallèles
  côte à côte se relient entre eux : ne pas poser deux voies collées.
- Chaque rail ajouté crée une **nouvelle voie, avec un nouveau numéro** : une voie de 20 rails posés un par un donne
  environ 19 lignes `Voie n : …`, avec n qui augmente. Ce n'est pas une erreur.
- La **roue d'un rail** est celle de la palette.
- Le contenu du wagon s'affiche comme sur une palette (un tas). La capacité est approchée : une charge peut la
  dépasser un peu.
- L'IA du jeu peut donner une tâche au pousseur en route : le wagon s'arrête alors, et un autre ouvrier est cherché.
- Une voie modifiée (rail ajouté ou détruit, même loin) **arrête** le wagon en route.
- Non sauvegardés : le trajet en cours et le mode « Attendre qu'il soit plein ». Au chargement, le wagon reprend en
  attente là où il est, avec son contenu.
- Ordres de la roue du wagon : **hôte seulement**.

## Préparation

1. Lancer `work\Castle Story` et **noter l'heure du PC**. Ensuite, noter l'heure de chaque problème.
2. Au menu principal, ouvrir F1, plugin Logistique, section **Rails et wagons**. Les **6 réglages** doivent être là.
   Pour tester vite, mettre :
   - `Activer = true` ;
   - `CapaciteWagon = 8` (minimum) : un wagon plein vite ;
   - `SeuilWagon = 4` : départ dès 4 objets ;
   - `DelaiDepart = 20` : départ 20 s après le dernier dépôt ;
   - `VitessePoussee = 1.2` (défaut) ;
   - `DistanceStockage = 12` (défaut).

   Ces réglages, sauf `Activer`, comptent **tout de suite**, même en pleine partie. `Activer` est relu toutes les 2 s
   pour les wagons. Pour le menu de construction, il ne compte qu'au **prochain chargement** d'une partie.
3. Partie : **Bac à sable neuf**, sur une carte avec un grand terrain plat et de la pierre à miner (un rocher ou une
   falaise). Il faut :
   - **8 à 10 Bricktrons ouvriers**, dont 1 ou 2 **sans tâche** (les pousseurs sont choisis de préférence parmi les
     oisifs) ;
   - au moins **40 planches** et **30 fer** disponibles, dans des stockages **près du château** (pas près de la mine).
4. Prévoir des captures (Impr. écran ou F12 Steam). Compter **2 h à 2 h 30**. Les étapes 2 à 8, 10, 15, 16 et 17
   sont prioritaires.

### Le circuit à construire (étapes 3 et 4)

Une seule voie d'environ **25 rails**, qui sert à presque tout le protocole :

```
  vue de dessus                                   vue de côté du bout « château »
                                                  (la voie monte vers la droite)
  M  M                                            niveau haut :          [R][R][R]  S
  M [W][R][R]...(10 rails)...[R]                  niveau bas  : [R][R][P][#][#][#]
                               [R]  <- virage     sol         : ======================
                               [R]
                               ...(8 rails)       [R] rail   [P] rail en pente   [#] bloc de pierre
                               [P] pente          S  stockage (palette) à 3 cases du dernier rail
                               [R][R][R]  S       M  pierre à miner   W  wagon (à côté du 1er rail)
```

- **Bout de la mine** (chargement) : à côté d'un rocher à miner, **à plus de 15 cases** de tout stockage.
- **Bout du château** (déchargement) : sur une **marche de 1 bloc** (une rangée de 3 à 4 blocs de pierre posés au sol,
  sur la largeur du rail et à côté, pour que l'ouvrier puisse monter à côté du wagon). Une **palette** (stockage vide)
  à **3 cases** du dernier rail.
- Le rail en pente se pose sur le **sol bas, au pied de la marche** : le rail suivant est **sur** le premier bloc de la
  marche. Son sens (vers où il monte) est trouvé seul d'après les rails voisins.
- Laisser une **case libre** le long de la voie, des deux côtés si possible : l'ouvrier marche à côté du wagon.
- Construire la palette du bout du château **avant** les rails : le bout de chargement est celui qui est le plus loin
  d'un stockage.

## Étapes

Dans les lignes de journal ci-dessous, `n`, `v`, `k`, `d` et les coordonnées varient. `Wagon n` est le nom donné au
wagon par le plugin.

### 0. Démarrage (2 min) : chargement du plugin, **prioritaire**
Lancer le jeu, aller jusqu'au menu principal, puis ouvrir la partie de bac à sable.
- **Journal attendu**, au lancement :
  - l'en-tête Logistique **0.1.2** et AI **0.41.2** ;
  - `Superpositions [Logistique] : 36 bloc(s) dans 7 fichier(s), 3 fichier(s) ajouté(s).` (sans ligne
    `Superpositions … introuvable` ni `ancre absente`) ;
  - `Patch OK : UISelectable.CheckTag (roue du wagon enregistrée avant l'ouverture)` ;
  - **`Patch OK : Rails et wagons (plans, voies, poussée)`** : cette ligne n'apparaît que si les **7 patchs**
    s'appliquent (`Recepteur.HasRoomFor`, `Blueprint.OnRequested`, `Blueprint.OnReceivedNewItem`,
    `Labor.BestRecepteurToStore`, `Locomotion4.CanRun`, `Recepteur.Carries`, `LuaCrafting.Register`).
- **Journal attendu**, au chargement de la partie :
  - `[Rails] objet créé : CsrRail (copie de …).`, puis la même ligne pour `CsrRailPente` et `CsrWagon` ;
  - trois lignes `[Rails] plan … → … (coût N planche(s) + M fer).` ;
  - `Patch OK : Rails et wagons, ordres de roue (partir, attendre plein, vider)`.
- **Échec** :
  - `Patch partiel (k/7) : Rails et wagons …` ;
  - `[Rails] patch … échoué` ;
  - `[Rails] création impossible (essai 5/5)` ;
  - `[Rails] globale Lua CsrRailsInactifs : …`.

### 1. Menu et coûts (3 min) : critère 1, **prioritaire**
Ouvrir le menu de construction, groupe de la logistique (là où est la brouette).
- **À voir** : après la brouette, trois entrées, avec leurs textes en français :
  - **Rail** : « Voie pour les wagons. Se relie aux rails voisins. » ;
  - **Rail en pente** : « Rail qui relie deux niveaux. À poser sur la marche entre les deux. » ;
  - **Wagon** : « Chargé à un bout de la voie, poussé par un ouvrier, vidé à l'autre bout. ».

  **Noter le coût affiché** de chacune. Poser **un seul rail**, au milieu de nulle part : un ouvrier apporte les
  matériaux, puis le plan devient un rail.
- **Journal attendu** :
  - aucune ligne à la pose ni à la fin du chantier (`[Rails] coût du chantier : …` et `[Rails] fin du chantier : …`
    sont des **avertissements**, donc des échecs) ;
  - si le jeu ne transforme pas seul un plan rempli, la ligne
    `[Rails] chantier « … » avec ses n matériaux mais pas « plein » pour le jeu : transformation forcée.` (correct,
    à me signaler pour information) ;
  - environ 0,5 s plus tard, `[Rails] 1 rail(s) hors de toute voie (rail isolé, croisement, embranchement ou boucle).`
- **Échec** :
  - entrées absentes, ou texte brut (clé `CsrRail…`) ;
  - coût affiché différent des matériaux réellement apportés ;
  - plan qui reste « en construction » avec tous ses matériaux.

### 2. Voie droite et virage (10 min) : critère 2, **prioritaire**
Construire la partie plate du circuit : 10 rails droits, un virage à angle droit, puis 8 rails (voir le schéma).
Démolir le rail d'essai de l'étape 1.
- **À voir** : les rails se raccordent visuellement les uns aux autres, virage compris.
- **Journal attendu** : à chaque rail terminé, une ligne
  `[Rails] Voie n : k rails, terminus (x,y,z) – (x,y,z) (chargement au premier, déchargement au second).`, avec k qui
  augmente et n qui change à chaque fois (limite connue).
- **Facultatif** : ajouter un rail qui fait une fourche (un 3e voisin). La ligne
  `[Rails] k rail(s) hors de toute voie …` doit apparaître, et plus aucune ligne `Voie`. Démolir ce rail : la ligne
  `Voie` revient.
- **Échec** : rails qui ne se relient pas visuellement, ou ligne `Voie` absente pour une chaîne simple.

### 3. Pente (10 min) : critère 3, **prioritaire**
Poser la rangée de blocs de pierre (la marche). Poser le **Rail en pente** sur le sol, au pied de la marche, dans le
prolongement de la voie. Poser ensuite 3 rails **sur** la marche. La palette du bout du château doit être à 3 cases du
dernier rail.
- **À voir** : le rail en pente est incliné **vers le haut de la marche** et rejoint les rails du haut.
- **Journal attendu** : une ligne `Voie n : k rails …`, dont le second terminus a un **y plus grand de 1** que le
  premier. Si le bout de chargement est du côté du château, une ligne
  `[Rails] Voie n : sens inversé, chargement en …, déchargement en … (stockage le plus proche).` apparaît dans les 10 s
  qui suivent la pose d'un wagon.
- **Échec** :
  - rail en pente tourné du mauvais côté ;
  - voie coupée en deux au niveau de la pente (deux lignes `Voie`, ou rails « hors de toute voie »).

  Faire une **capture**.

### 4. Wagon hors rail (3 min) : critère 4
Poser un **Wagon** loin de tout rail (au moins 3 cases), et attendre sa construction.
- **À voir** : le plan se pose (pas de fantôme rouge, limite connue) et le wagon se construit. Il reste ensuite
  immobile, et le bandeau « Le wagon doit être posé sur un rail. » s'affiche quelques secondes après.
- **Journal attendu** :
  `[Rails] Wagon n posé hors des rails en (x,y,z) : immobile tant qu'il n'est pas à côté d'une voie (rail isolé ou voie invalide ?).`
- **Échec** : un ouvrier vient le pousser, ou on peut le charger.

  Démolir ce wagon ensuite.

### 5. Pose du wagon et chargement par les mineurs (10 min) : critère 5, **prioritaire**
Poser un Wagon **à côté du premier rail du bout de la mine** (case voisine du rail, pas sur le rail). Désigner ensuite
des blocs de pierre à miner à côté du wagon, avec 2 ou 3 mineurs.
- **À voir** :
  - le wagon saute sur le rail ;
  - les mineurs y déposent leurs pierres au lieu de marcher jusqu'au château (le stockage est à plus de 15 cases) ;
  - le tas grossit dans le wagon.
- **Journal attendu** :
  - `[Rails] Wagon n sur la voie v (s m sur L m).`, avec s proche de 0 ;
  - `[Rails] <ouvrier> dépose sa charge dans le Wagon n (d m au lieu de D m).`, avec D au moins égal à 12 (10 lignes
    au plus).
- **Échec** :
  - les mineurs marchent jusqu'au château alors que le wagon est vide et tout près ;
  - le wagon reste à côté du rail.
- **À noter** : s'il est posé au **milieu** de la voie, le wagon part de lui-même au bout de 5 s, vers le départ s'il
  est vide. Ce n'est pas un échec.

### 6. Départ et poussée, montée de la pente (10 min) : critère 6, **prioritaire**
Laisser les mineurs travailler jusqu'à **4 objets** (SeuilWagon = 4).
- **À voir** :
  - un ouvrier (de préférence sans tâche) vient se placer derrière le wagon et le pousse le long de la voie, virage
    compris ;
  - le wagon **monte la pente** sans sortir du rail ;
  - l'ouvrier marche à côté. Si l'ouvrier s'éloigne, le wagon l'attend.
- **Journal attendu**, dans l'ordre :
  - `[Rails] Wagon n : départ (k objets), voie v, d m.` ;
  - `[Rails] Wagon n : <ouvrier> vient le pousser (d m).` ;
  - `[Rails] Wagon n : arrivé au bout de la voie v (k objets).`, avec **le même k qu'au départ** : personne n'a puisé
    en route.
- **Échec** :
  - le wagon sort de la voie, flotte, traverse le sol, ou saute brutalement ;
  - le wagon avance seul, sans ouvrier à moins de 3 m ;
  - k différent entre le départ et l'arrivée ;
  - la ligne `ne suit plus depuis 20 s` revient en boucle sur une voie dégagée.

  **Noter l'heure** et faire une **capture** du wagon dans la pente.
- **Facultatif, départ au délai (crit. 6, 2e partie)** :
  - mettre **SeuilWagon = 16** en F1 ;
  - au retour du wagon, ne laisser déposer que 1 ou 2 objets, puis arrêter la mine ;
  - le wagon doit partir **environ 20 s** (DelaiDepart) après le dernier dépôt.

  Remettre ensuite SeuilWagon = 4.

### 7. Déchargement et retour (5 min) : critère 7, **prioritaire**
- **À voir** : au bout de la voie, un ouvrier prend les pierres du wagon par charges de 4 et les range dans la palette
  voisine. Le wagon repart ensuite **vide** vers la mine, poussé.
- **Journal attendu** :
  - `[Rails] Wagon n : <ouvrier> vient le vider (d m).` ;
  - `[Rails] Wagon n : déchargé (c voyage(s)).` ;
  - `[Rails] Wagon n : retour, voie v, d m.` ;
  - `[Rails] Wagon n : arrivé au départ de la voie v (0 objets).`
- **Échec** :
  - pierres rangées ailleurs que dans le stockage le plus proche ;
  - wagon qui reste plein au bout ;
  - wagon qui repart avec des objets.
- **Variante, stockage trop loin** :
  - mettre **DistanceStockage = 4** (la palette est à 3 cases du dernier rail, mais le wagon s'arrête un peu avant ;
    si cela suffit encore, la déplacer à 6 cases) ;
  - au voyage suivant, le journal doit dire
    `[Rails] Wagon n : aucun stockage avec de la place à moins de 4 cases ; nouvel essai dans 20 s.` ;
  - remettre 12 : le vidage reprend dans les 20 s.

### 8. Roue du wagon (10 min) : critère 9
Clic droit sur le wagon (sélection d'un wagon, puis roue).
- **À voir** : la roue montre les ordres **Partir maintenant**, **Attendre qu'il soit plein** et **Vider**, avec leurs
  icônes et textes en français. **Partir dès que possible** remplace « Attendre qu'il soit plein » quand ce mode est
  actif.
- **Cas à faire** :
  1. **Vider**, sur le wagon vide au départ. Bandeau « Le wagon est vide. » et ligne
     `[Rails] ordre « Vider » : 0 wagon(s), 1 vide(s).`
  2. **Partir maintenant** :
     - mettre SeuilWagon = 16 et DelaiDepart = 0 (le délai est désactivé) ;
     - laisser déposer 2 objets, puis donner l'ordre ;
     - ligne `[Rails] ordre « Partir maintenant » : 1 wagon(s).`, puis `: départ (2 objets) …` dans les secondes qui
       suivent.
  3. **Attendre qu'il soit plein** :
     - au retour, donner l'ordre ; ligne `[Rails] ordre « Attendre qu'il soit plein » : 1 wagon(s).` ;
     - le wagon ne part plus au seuil ni au délai : il attend environ 8 objets (CapaciteWagon) ;
     - rouvrir la roue : **Partir dès que possible** est proposé ; le choisir, puis vérifier la ligne
       `[Rails] ordre « Partir dès que possible » : 1 wagon(s).`
  4. **Vider** au départ, avec quelques objets dedans et une palette à moins de 12 cases du bout de la mine (sinon
     ligne `aucun stockage …`, normale) : un ouvrier vient le vider sur place.

  Remettre ensuite SeuilWagon = 4 et DelaiDepart = 20.
- **Échec** :
  - roue de palette au lieu de celle du wagon ;
  - roue vide, ou sans effet ;
  - ligne `[Rails] ordre « … » : aucun wagon visé.` alors qu'un wagon est sélectionné.

### 9. Personne ne puise dans un wagon (15 min, à mener pendant les étapes 5 à 8) : relecture, point 4, **prioritaire**
Pendant que le wagon se remplit au bout de la mine, poser **à côté** un chantier qui demande de la **pierre** (un mur
de quelques blocs, par exemple). Pendant un trajet, poser aussi un chantier en pierre près de la voie.
- **À voir** :
  - les bâtisseurs vont chercher la pierre au château ou chez les mineurs, **jamais dans le wagon** ;
  - le tas du wagon ne baisse pas, sauf quand l'ouvrier le vide au bout.
- **Journal attendu** : k identique entre `départ (k objets)` et `arrivé au bout … (k objets)`.
- **Échec** :
  - un ouvrier prend des pierres dans un wagon en attente ou en route ;
  - le compte baisse entre départ et arrivée.

  **Noter l'heure.**

### 10. Rail détruit pendant le trajet (5 min) : critère 8, **prioritaire**
Pendant un trajet (wagon chargé, poussé), **démolir un rail** devant lui, au milieu de la voie.
- **À voir** :
  - le wagon s'arrête net, sans tomber ni traverser le sol ;
  - le pousseur s'en va ;
  - aucun freeze notable.
- **Journal attendu** :
  - `[Rails] Wagon n : arrêt : rail manquant (x,y,z).` ou `[Rails] Wagon n : arrêt : voie changée.` ;
  - deux nouvelles lignes `Voie …` pour les deux morceaux, ou `rail(s) hors de toute voie` pour un morceau d'un seul
    rail.
- **Reconstruire le rail.** Une nouvelle ligne `Voie n : …` apparaît pour la voie entière. Le wagon se raccroche à la
  voie (`Wagon n sur la voie v …`) et repart, vers le bout s'il est chargé.
- **Échec** :
  - le wagon continue dans le vide ;
  - le wagon reste bloqué pour toujours une fois la voie réparée ;
  - exception dans le journal.

### 11. Pousseur parti ou tué en plein trajet (10 min) : relecture, point 2
Pendant un trajet, **retirer le pousseur** :
- **soit** en lui donnant un ordre (le sélectionner, l'envoyer ailleurs, ou changer son métier) ;
- **soit**, si une partie le permet (Invasion ou Conquête avec Corruptrons, chute dans le vide, etc.), en le faisant
  **mourir**.

Le cas « tué » est le plus intéressant, mais l'ordre donne la même ligne de journal.
- **À voir** :
  - le wagon s'arrête **sur place**, et ne continue pas seul ;
  - dans les secondes qui suivent, un **autre** ouvrier vient le pousser.
- **Journal attendu** :
  - `[Rails] Wagon n : arrêt, le pousseur est parti (ordre du joueur, métier changé ou disparu).` ;
  - puis `[Rails] Wagon n : <autre ouvrier> vient le pousser (d m).`
- **Échec** :
  - wagon qui avance sans pousseur ;
  - wagon bloqué indéfiniment alors que des ouvriers sont libres ;
  - `NullReferenceException` ou `[Rails] wagons (…) : …` dans le journal (ce cas est le plus probable après une mort).
- **Variante, sans ouvrier libre** :
  - donner une tâche à tous les ouvriers ;
  - après 60 s, la ligne `: personne n'est venu le pousser en 60 s, nouvel essai dans 15 s.` doit apparaître ;
  - libérer un ouvrier : il vient.

### 12. Wagon démoli puis reconstruit (5 min) : relecture, point 3
- Mettre un wagon en mode **Attendre qu'il soit plein** (roue), avec quelques objets.
- **Le démolir** : les objets tombent au sol, comme pour une palette.
- Reposer un wagon **au même endroit**.
- **À voir** : le nouveau wagon part au seuil normal (4 objets) ; il n'attend pas d'être plein. Il n'est pas non plus
  « en route » sans pousseur.
- **Journal attendu** : `[Rails] Wagon n sur la voie v …`, avec un **nouveau** numéro n, puis un départ normal.
- **Échec** :
  - le nouveau wagon attend le plein ou repart tout seul ;
  - le nouveau wagon garde l'ancien numéro avec son état.

### 13. Plan annulé (3 min) : relecture, point 5
Poser un plan de **Rail** et un plan de **Wagon**. Les **annuler** (clic droit, annuler ou démolir le plan) pendant
qu'un ouvrier y apporte les matériaux, ou juste après le dernier apport.
- **À voir** : les plans disparaissent, les matériaux sont rendus, aucun rail ni wagon n'apparaît.
- **Journal** : **aucune** ligne `transformation forcée` pour ces plans.
- **Échec** : un rail ou un wagon apparaît malgré l'annulation.

### 14. Sauvegarde et rechargement (10 min) : critère 10, **prioritaire**
Mettre en place **deux wagons** sur deux voies distinctes, séparées d'au moins 2 cases ; une voie courte de 6 rails
suffit pour la seconde :
- le wagon A **en attente** au départ, avec 2 ou 3 objets ;
- le wagon B **en route**, chargé.

**Sauvegarder** (noter le nom), retourner au **menu principal** (ne pas quitter le jeu), puis **recharger** la
sauvegarde.
- **À voir** :
  - les rails sont tous là, raccordés ;
  - les deux wagons sont là, **avec leur contenu** ;
  - A reste en attente ; B, à l'endroit où il était, reprend en attente (limite connue), puis repart vers le bout
    chargé dans les 5 s.
- **Journal attendu**, au chargement :
  - à nouveau les lignes `[Rails] objet créé : …` ;
  - une ligne `Voie …` par voie ;
  - `[Rails] Wagon n sur la voie v …` pour chaque wagon.
- **Échec** :
  - wagon vide, disparu, ou remplacé par une palette ;
  - rails transformés en palettes ;
  - erreur au chargement.

  **Capture** avant et après.

### 15. Deuxième partie sans revenir au bureau (10 min) : relecture, point 1, **prioritaire**
Sans quitter le jeu (le processus reste le même), revenir au menu, puis ouvrir une **nouvelle partie** de bac à sable
(ou une autre sauvegarde).
- Poser 3 rails en ligne et un wagon.
- **À voir** : les plans se **construisent** normalement (matériaux apportés, transformation en rail ou en wagon). Ils
  ne restent pas plans pour toujours, et ne donnent pas une palette.
- **Journal attendu** :
  - de nouveau `[Rails] objet créé : …` et `[Rails] plan … → …` ;
  - `Voie n : 3 rails …`.
- **Échec** : plans qui ne se terminent pas, coût faux, objets sans apparence de rail. **Noter l'heure.**

### 16. Activer = false (15 min) : critère 12, **prioritaire**
1. **En direct** :
   - en pleine partie, avec un wagon en route, mettre `Activer = false` en F1 ;
   - **À voir** : dans les 2 s, le wagon s'arrête et le pousseur repart ;
   - les rails et wagons restent visibles ;
   - la roue du wagon donne le bandeau « Rails et wagons désactivés (réglage F1). ».
   - **À observer** : un bâtisseur peut-il **puiser** dans le wagon (chantier en pierre à côté) ? La protection est
     retirée quand le réglage est faux. Rapporter ce qu'on voit, sans que ce soit un échec.
2. **Au chargement** :
   - sauvegarder, revenir au menu, recharger ;
   - **À voir** : Rail, Rail en pente et Wagon **absents du menu** de construction ;
   - les objets déjà posés sont toujours là, immobiles.
   - **Journal attendu** : une ligne `Patch OK : Rails et wagons (plans, voies, poussée) ; réglage Activer = false :
     absents du menu, wagons existants immobiles` **si le jeu a été relancé**. Sinon, au moins aucune ligne `Voie`
     ni `Wagon` de mouvement.
3. **Facultatif** : quitter le jeu, puis le relancer avec `Activer = false` (copier d'abord le journal), et vérifier
   la ligne ci-dessus.
4. **Retour à l'ancien comportement** :
   - avec `Activer = false`, une partie **neuve** doit se jouer comme sans rails ;
   - les palettes, les brouettes et le rangement doivent fonctionner comme d'habitude.
5. **Retour à true** : remettre `Activer = true`, puis recharger. Les entrées reviennent au menu, et les wagons
   reprennent.
- **Échec** :
  - entrées toujours au menu après rechargement ;
  - wagon qui bouge encore ;
  - erreur au changement de réglage.

### 17. Non-régression des brouettes et des palettes (10 min) : **prioritaire**
Les rails partagent plusieurs patchs avec la brouette (`Recepteur.HasRoomFor`, `Blueprint.OnRequested`,
`Blueprint.OnReceivedNewItem`, `UISelectable.CheckTag`).
- Construire une **brouette** et une **palette** ordinaire : leurs coûts et leurs constructions sont normaux.
- La brouette transporte comme avant, et sa roue (Attendre, Laisser ici, Vider) fonctionne.
- Les porteurs rangent dans les palettes ordinaires. **Un rail ne reçoit jamais d'objet** : aucun ouvrier ne dépose
  sur un rail.
- Facultatif : un pont-levis ou une herse se construit et s'ouvre toujours.
- **Journal attendu** : toutes les lignes `Patch OK : brouette …` habituelles, sans `Patch partiel`.
- **Échec** :
  - brouette qui ne se construit plus ;
  - roue de la brouette remplacée par celle du wagon (ou l'inverse) ;
  - objets posés sur un rail.

### 18. Multijoueur (facultatif, 20 min) : critère 11
L'hôte et un invité doivent avoir **les mêmes plugins** (AI 0.41.2, Logistique 0.1.2). L'hôte monte une petite voie
avec un wagon, et fait faire un trajet complet.
- **À voir, chez l'invité** :
  - rails et wagon visibles et raccordés ;
  - wagon qui avance **sans à-coups importants** pendant la poussée ;
  - roue du wagon : bandeau « Seul l'hôte de la partie peut donner des ordres au wagon. ».
- **Journal de l'invité** : aucune exception `[Rails]`, aucun message réseau inconnu. Les deux joueurs envoient leur
  `LogOutput.log`.
- **Échec** :
  - wagon figé chez l'invité alors qu'il roule chez l'hôte ;
  - désynchronisation durable (position différente après l'arrêt) ;
  - déconnexion.

### 19. Fin (2 min)
Appuyer sur **Ctrl+F12** (rapport de bug dans `BepInEx\rapports\<date>`), puis quitter le jeu normalement.

## À me rapporter
- L'**heure de début** et l'heure de chaque problème.
- Pour chaque étape : OK, échec ou pas fait, et une phrase d'impression (fluidité de la poussée, aspect des rails dans
  le virage et la pente, comportement des ouvriers).
- Les **captures** :
  - voie avec virage ;
  - wagon dans la pente ;
  - roue du wagon ;
  - avant et après le rechargement.
- Le **coût affiché** du rail, du rail en pente et du wagon.
- Ce qui a été vu à l'étape 16.1 : un bâtisseur a-t-il puisé dans le wagon une fois les rails désactivés ?
- Le ressenti de la **vitesse** de poussée (1.2), et du seuil et du délai par défaut, si une partie normale a été
  jouée.
- Les freezes ressentis (pose de rails, toutes les 10 s, arrivée d'un wagon).
- Les fichiers à laisser en place :
  - `BepInEx\LogOutput.log` ;
  - les copies `BepInEx\csr_debug\rails-partieN.log` ;
  - `BepInEx\CastleStoryRework_freezes.csv` ;
  - le dossier `BepInEx\rapports\<date>`.

## Lignes attendues pour l'analyse

**Démarrage** (une fois par lancement) :
- `Superpositions [Logistique] : 36 bloc(s) dans 7 fichier(s), 3 fichier(s) ajouté(s).` ;
- `Patch OK : UISelectable.CheckTag (roue du wagon enregistrée avant l'ouverture)` ;
- `Patch OK : Rails et wagons (plans, voies, poussée)`, avec le suffixe `; réglage Activer = false : …` si le jeu a
  été lancé avec le réglage à faux.

**Création** (à chaque chargement de partie) :
- `[Rails] objet créé : CsrRail|CsrRailPente|CsrWagon (copie de …).` ;
- `[Rails] plan … → … (coût N planche(s) + M fer).` ;
- `Patch OK : Rails et wagons, ordres de roue (partir, attendre plein, vider)`, ou
  `[Rails] roue : commandes de nouveau enregistrées (dictionnaires refaits par le jeu).` ;
- `[Rails] CsrWagon : étiquette de roue CsrWagon (n UISelectable).`

**En jeu** :
- `Voie n : k rails, terminus …` et `sens inversé` ;
- `rail(s) hors de toute voie` ;
- `Wagon n sur la voie` ou `posé hors des rails` ;
- `départ`, `vient le pousser`, `arrivé au bout`, `vient le vider`, `déchargé`, `retour`, `arrivé au départ` ;
- `dépose sa charge dans le Wagon` ;
- `ordre « … »`.

**À surveiller** (normales si rares, anomalies si elles reviennent en boucle) :
- `personne n'est venu le pousser en 60 s` ;
- `ne suit plus depuis 20 s` ;
- `n'a pas rangé sa charge en 30 s` ;
- `n'a rien pu prendre` ;
- `aucun stockage avec de la place` ;
- `transformation forcée` (normale pour un plan rempli, anomalie sur un plan annulé).

**Interdits** :
- `Patch partiel (k/7)` et `[Rails] patch … échoué` ;
- `[Rails] création impossible` et `[Rails] calcul des voies : …` ;
- `[Rails] wagons (…) : …`, `[Rails] prise dans le wagon : …`, `[Rails] coût …` et `[Rails] fin du chantier : …` ;
- `[Rails] roue : étiquette : …` et `[Rails] globale Lua CsrRailsInactifs : …` ;
- toute `Exception` ou `NullReferenceException` dont la pile cite `CastleStoryRework.Logistique`.

**Freezes** (`CastleStoryRework_freezes.csv`) :
- pas de gel nouveau à la pose d'un rail : recalcul des voies 0,5 s après ;
- pas de gel régulier toutes les 10 s : revue du sens et recherche des stockages ;
- comparer avec la partie précédente du même fichier.

La fiche vise 10 wagons et 500 rails sans gêne. Ce n'est pas testé ici, sauf si l'envie y est : une voie de 100
rails avec 3 wagons donne déjà une idée.

## Récapitulatif à cocher

| # | Critère | Étape | OK / Échec / Non vérifiable | Heure, remarque |
|---|---------|-------|-----------------------------|-----------------|
| 0 | Plugin chargé, 7 patchs, superpositions | 0 | | |
| 1 | Menu et coûts | 1 | | |
| 2 | Voie continue, virage | 2 | | |
| 3 | Pente montée et descendue | 3, 6, 7 | | |
| 4 | Wagon hors rail refusé (inerte, bandeau) | 4 | | |
| 5 | Mineurs qui déposent dans le wagon | 5 | | |
| 6 | Départ au seuil, poussé sans quitter la voie | 6 | | |
| 6b | Départ au délai sans dépôt | 6 (facultatif) | | |
| 7 | Vidage au stockage le plus proche, retour à vide | 7 | | |
| 8 | Rail détruit pendant le trajet | 10 | | |
| 9 | Roue : Partir, Attendre plein, Partir dès que possible, Vider | 8 | | |
| 10 | Sauvegarde et rechargement (2 wagons) | 14 | | |
| 11 | Multijoueur fluide | 18 (facultatif) | | |
| 12 | Activer = false, puis retour à true | 16 | | |
| 13 | Journal sans exception | toutes | | |
| R1 | Deuxième partie sans quitter : plans productifs | 15 | | |
| R2 | Pousseur parti ou tué : arrêt puis relève | 11 | | |
| R3 | Wagon démoli et reconstruit sans état hérité | 12 | | |
| R4 | Personne ne puise dans un wagon en attente ou en route | 9 | | |
| R5 | Plan annulé non transformé | 13 | | |
| NR | Brouettes et palettes inchangées | 17 | | |

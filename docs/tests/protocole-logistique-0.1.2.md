# Protocole de test : Logistique 0.1.2 (hors rails et wagons)

Ce protocole couvre tout ce que Logistique 0.1.2 apporte, sauf les rails et les wagons, qui ont leur propre protocole
(`docs/tests/protocole-rails-wagons.md`). Référence : entrée « Logistique 0.1.2 » de `docs/CHANGELOG.md`.

## Avant la partie (vérifié le 18/12)
- Les DLL **IA 0.41.2** et **Logistique 0.1.2** de `work\Castle Story\BepInEx\plugins\` sont identiques à celles
  compilées. Rien à copier.
- BepInEx **écrase** `LogOutput.log` à chaque lancement et ses lignes n'ont pas d'heure. Enchaîner les étapes sans
  quitter le jeu. Avant chaque relancement, copier `LogOutput.log` vers `BepInEx\csr_debug\logistique-partieN.log`.
- Garder aussi `output_log.txt` (dossier `Castle Story_Data`), pour les erreurs Unity.
- Partie conseillée : Bac à sable ou Conquête, une colonie d'au moins 8 ouvriers, du bois, des planches, du fer.

Pour chaque étape, noter **OK / KO / pas vu**, avec ce que vous avez vu si c'est KO.

## Résultats (partie du 18/12)
- **0. Chargement : OK** (journal du 18/12 : toutes les lignes `Patch OK` attendues, aucun `Patch partiel` ni `échoué`).
- **1. Chantier de brouette : OK** (retour joueur).
- **2. Poussée et déchargement visible : OK** (retour joueur ; journal : Zefram gare la brouette près de Palette (5),
  « 8 objet(s) en 3 voyage(s), 16 s »).
- **6. Échelles : OK** pour la montée et la descente (colonne de 10 échelles reliée, montée 9,6 s, descente 9,4 s,
  un grimpeur à la fois). **À suivre** : à chaque échelle terminée, freeze de 1,5 à 2 s et le tas grossit de 0,6 à
  1,5 Go sans redescendre (4,4 → 11 Go pour 10 échelles) ; les étapes mesurées de Logistique restent à +0 Mo.
  **Corrigé et validé (3e partie du 18/12)** : cases de l'échelle calculées avec les maillages vidés, dont la boîte
  est à l'origine du monde. Après correction : plus de lags (retour joueur), chargement de la partie aux 10 échelles
  avec un tas de 2,0 Go au lieu de 12 Go et sans le freeze de 10 s, échelle n° 11 terminée sans freeze (+0 Mo).
- **5. Escaliers : OK** (retour joueur ; journal : 3 types de blocs escalier reconnus, dont Stone_Staircase et
  Stone_StairSpiralLeft, « 37 case(s) d'escalier évitée(s) en 2 min » par les pousseurs, aucune brouette laissée au pied
  ni saut).
- **4. Ordres de roue de la brouette : OK** (retour joueur : « étape 4 ça a l'air bon » ; journal : roue reconnue sur la
  brouette (« Brouette → oui »), « Pilip (ouvrier libre) va vider une brouette chargée (1 objets) dans Palette (10) »,
  puis « 1 objet(s) en 1 voyage(s), 13 s » ; aucune brouette vidée au sol). Les ordres eux-mêmes ne laissent pas de
  ligne dédiée dans le journal : verdict sur le retour joueur.
- **3. Ordres du joueur et changement de métier : OK** (retour joueur ; journal : « Coin a reçu un ordre du joueur
  (Builder/Builder) : brouette posée sur place et libérée, elle sera confiée à un autre ouvrier (2 objet(s) dedans) »,
  puis la brouette est reprise par un ouvrier libre). Le cas de l'archer ne laisse aucune ligne « n'est plus ouvrier »
  dans le journal : verdict sur le retour joueur seul (« c'est bon pour l'archer et la brouette » ; aucun archer vu avec une brouette).
- **7. Trousses d'outils : KO** (retour joueur : « le kit est fabriqué mais n'est pas visible et pas entreposé dans les rateliers », « aucun kit ne sort de la forge » ; journal : « fin de fabrication … posée à côté de la forge »). La trousse était posée au sol, sans rendu, et jamais ramassée. Premier correctif (trousse gardée dans la forge) : la trousse renforcée suivante est bloquée, « pas de place pour le produit » (la trousse de fer occupe la place d'outil, personne ne l'en sort). Second correctif : la trousse finie est mise directement au râtelier le plus proche ; **OK** le 18/12 (« la trousse était bien au ratelier et le bricktron a miner plus vite »). Sac de minerai invisible chez le porteur (la trousse occupait l'emplacement Back du sac) : trousse déplacée au cou (« emplacement Back → Neck »), **OK** le 18/12 (« le sac est visible et le rendu est pas mal »). Porteur incapable de reposer sa trousse (« le bricktron avec la sacoche dans le dos ne peut pas se déséquiper ») : rangement au râtelier par clic droit ajouté, à tester (étape 7.4). Reste à voir : trousse renforcée fabriquée puis rangée au râtelier.
- 0, 8, 9 : pas encore testées.

## 0. Chargement
Dans `LogOutput.log`, chercher les lignes `Patch OK` de Logistique. Il ne doit y avoir aucun `Patch partiel` ni
`échoué`. Lignes attendues, entre autres :
- `Patch OK : brouette, ordres du joueur reconnus (Labor.SendOrder)` ;
- `Patch OK : UISelectable.CheckTag (ordres de la roue de la brouette …)` ;
- `Patch OK : RecepteurOverheadDisplayDriver.OnInventoryChanged (survol des brouettes et wagons…)` ;
- `Patch OK : outils améliorés (…)`, dont `(forge : place des ingrédients et des trousses)` ;
- `Patch OK : Pont-levis et herse (plans, roue, chemin)` ;
- `Patch OK : TestPathfinding.RefreshLod (mesure mémoire…)`.

## 1. Chantier de brouette
1. Poser un chantier de brouette (menu de construction, groupe de la brouette).
2. Attendre que les ouvriers livrent 3 planches et 1 rondin.

À voir :
- la brouette apparaît **à l'emplacement du chantier** ;
- aucune ressource ne reste au sol à cet endroit ;
- personne ne continue à livrer au chantier une fois la brouette construite.

Au journal :
- `[Brouette] chantier de brouette N posé à …`, une seule fois par état, jamais `DOUBLE` ;
- puis `[Brouette] Brouette n construite : chantier à (x, y, z), objet créé à (x, y, z) (écart d m)`, avec un écart
  inférieur à 2 m.

Dans `output_log.txt` : plus de `Combine mesh instance 1 is null` après la pose du chantier.

## 2. Poussée et déchargement visible
1. Laisser travailler les bûcherons ou les mineurs près d'une brouette, loin d'un stockage.

À voir :
- seuls des ouvriers poussent la brouette, jamais un soldat ou un archer ;
- au stockage, la brouette est **garée à côté** (3,5 m au plus), pas dessus ;
- l'ouvrier fait des allers-retours avec de petites charges, jusqu'à ce que la brouette soit vide ;
- la brouette n'est garée ni dans un couloir d'une case, ni sur un chantier.

Au journal : `prend n objet(s)` avec n ≤ 4, puis `a vidé la brouette dans … (a → 0 objets)`.

## 3. Ordres du joueur et changement de métier
1. Pendant qu'un ouvrier pousse une brouette, lui donner un ordre de déplacement.
2. Recommencer avec un autre ouvrier, et l'équiper en archer au râtelier.

À voir :
- dans les deux cas, la brouette est **posée sur place** et le Bricktron obéit sans y revenir ;
- aucun archer ni chevalier avec une brouette pendant toute la partie.

Au journal : `X a reçu un ordre du joueur (…) : brouette posée sur place et libérée`.

## 4. Ordres de roue de la brouette
Clic droit sur une brouette : la roue a trois cases après « Déplacer ».
1. **Attendre qu'elle soit pleine** sur une brouette à moitié chargée : elle ne part pas vider pendant plus de 60 s.
   Remettre ensuite « Vider dès que possible ».
2. **Vider** sur une brouette chargée : un ouvrier vient la vider (son propre ouvrier, ou un autre au bout de 5 s).
   Sur une brouette vide, le bandeau doit dire « La brouette est vide. ».
3. **Laisser ici** :
   - sur une brouette poussée : elle est posée, et cette place devient sa place de retour ;
   - pendant un vidage : le déchargement se termine, puis elle revient à la place choisie.
4. Survoler une brouette qui contient plusieurs sortes de ressources : une ligne par sorte, avec la bonne quantité.

## 5. Escaliers
1. Mettre un stockage en haut d'un escalier, et une brouette en bas.

À voir :
- aucune brouette ne monte ni ne descend un escalier ;
- l'ouvrier la laisse au pied ;
- un ouvrier qui **longe** un escalier à plat garde sa brouette.

Au journal : lignes `laisse sa brouette au pied de l'escalier`, `sous la brouette … (escalier oui/non)`, et
éventuellement `a sauté de d m`.

## 6. Échelles
1. Construire une colonne d'au moins **6 échelles** contre un mur haut, depuis le sol.
2. Faire monter plusieurs ouvriers en même temps (chantier en haut du mur).

À voir :
- la colonne se construit **jusqu'en haut** ;
- un seul Bricktron grimpe à la fois ; les autres attendent au pied ou en haut, puis montent l'un après l'autre ;
- les arrivées sont posées au niveau du sol : personne ne s'enfonce ni ne flotte ;
- aucune rafale de Bricktrons bloqués aux deux bouts de l'échelle ;
- dans un jeu en anglais, les noms Ladder / Half Ladder / Wheelbarrow dans le menu de construction (facultatif).

Au journal :
- `cases d'accès ajoutées au plan (… jusqu'à 24 cases …)` ;
- dans le rapport `[Échelle]` toutes les 2 min : `au plus 1 grimpeur(s) à la fois sur une colonne` ;
- aucune ligne `[Arrêts] … dégagé` pour un Bricktron qui grimpe ;
- lignes `mesure mémoire` autour de la pose d'une échelle : signaler si le tas saute d'1 Go ou plus.

## 7. Outils améliorés (trousses d'outils)
1. Construire une forge et mettre en file une **trousse d'outils de fer** (2 fer, 2 blocs de planches), puis une
   **trousse renforcée** (4 fer, 1 engrenage, 2 blocs de planches).

À voir :
- les ouvriers apportent fer, planches et engrenage, puis frappent à la forge ;
- la trousse finie apparaît dans le râtelier le plus proche (il faut un râtelier avec de la place), et la trousse
  suivante en file démarre ;
- la sacoche s'affiche sur l'établi pendant la fabrication ;
- les infobulles des deux trousses donnent le bon multiplicateur (1,5 et 2).

2. Cliquer un ouvrier sur le râtelier qui contient la trousse.

À voir :
- il prend la trousse ; au geste suivant, ses outils changent de couleur ;
- il abat, mine et construit visiblement plus vite ;
- quand il mine et remplit son sac, le sac de minerai est visible sur son dos (main sur l'épaule) et la trousse
  reste visible ailleurs sur le corps (dire où) ;
- un chevalier ou un archer ne prend **jamais** de trousse, et son kit reste complet sans elle ;
- les chevaliers (KnightKit) et les engrenages se fabriquent toujours.

3. Sauvegarder puis recharger avec une trousse portée : l'ouvrier la garde.

4. Cliquer (clic droit) l'ouvrier qui porte la trousse sur un râtelier qui a de la place.

À voir :
- il va au râtelier et y pose la trousse ; elle disparaît de son dos et apparaît sur le râtelier ;
- il garde sa hache et sa pioche ; au geste suivant, ses outils reprennent leur couleur d'origine et sa cadence normale ;
- un autre ouvrier peut ensuite la prendre (clic droit sur le même râtelier) ;
- s'il porte des ressources, il les range d'abord : recliquer ensuite.

5. **Sauvegarde bloquée (Micro, archer avec trousse)** : jeu fermé, installer la nouvelle DLL de Logistique, charger la
   partie. Micro range son kit d'archer tout seul ou par un clic droit sur un râtelier (de préférence vide).

À voir :
- il se déséquipe une seule fois et redevient ouvrier ; plus de va-et-vient au râtelier ;
- sa trousse est rangée avec le kit si le râtelier a la place ; sinon il la garde : clic droit sur un râtelier vide
  pour la reposer (étape 4).

6. Porteur de trousse qui prend un kit d'archer : mettre un ouvrier avec trousse en archer sur un râtelier qui contient
   un kit d'archer complet et encore une place, puis le déséquiper (clic droit sur un râtelier, ou le remettre ouvrier).
   Refaire avec un râtelier plein (la trousse doit alors aller dans un autre râtelier libre de la colonie).

À voir :
- en prenant le kit, la trousse quitte son corps et apparaît dans le râtelier (le même, ou un autre râtelier libre) ;
- il a bien arc, carquois et chapeau ;
- au déséquipement, il range son kit une fois et redevient ouvrier ; aucune trousse au sol.

Au journal :
- `[Outils] clones créés : 2 trousses, 6 outils … ; recettes C# n° 245 et 240.`, avec les mêmes numéros à chaque
  partie ;
- `[Outils] CsrTrousseFer : emplacement Back → Neck, pour laisser la place au sac de portage (…)` (idem pour
  CsrTrousseRenforcee) ;
- `[Outils] forge « … » : accepte maintenant les ingrédients des trousses` ;
- `début de fabrication`, puis `fin de fabrication …, rangée dans la forge`, puis `… rangée dans le râtelier « … »` ;
- `[Outils] coups accélérés : N (palier 1), M (palier 2)` ;
- `[Outils] … a reposé sa trousse (palier n) dans le râtelier « … »` (sinon `… ne peut pas reposer sa trousse sur « … » : raison`) ;
- étape 6 : `[Outils] … a pris un kit de soldat au râtelier « … » : trousse … « … »` (ou `… et garde sa trousse : …`) ;
- étapes 5 et 6 : `… a reposé sa trousse … avec le reste de son équipement` ou `… reste dans son sac, le râtelier n'a
  pas de place pour elle` ; **aucune** répétition de `n'a pas pu reposer sa trousse` ; au pire un avertissement
  `ordre annulé, il garde sa trousse` puis au plus une ligne de bilan par minute.

Si rien ne se fabrique, la ligne `ne peut pas démarrer depuis … s (…)` dit ce qui manque. Dans `output_log.txt` :
aucune `KeyNotFoundException`.

## 8. Pont-levis et herse
1. Construire un pont-levis (12 planches et 4 fer) et une herse (4 planches et 8 fer), à côté de la porte lourde dans
   le menu de construction.
2. Clic droit sur chacun : la roue propose Lever / Abaisser le pont, Lever / Baisser la herse. La roue de la porte
   ordinaire ne doit pas s'ouvrir.

À voir :
- le tablier est devant la porte, du côté choisi au placement ;
- pont relevé ou herse baissée, **aucun Bricktron ne passe** ;
- avant de se relever, le pont attend que les alliés quittent le tablier (10 s au plus) ;
- le pont met environ 9 s à s'abaisser, et la herse tombe en 1,5 s ;
- noter ce que devient un ennemi resté sur le tablier : sa chute n'est pas codée, ce n'est pas un échec.

Au journal :
- `[Passages] Pont-levis N : prêt (hôte, abaissé, k case(s) de tablier)`, sans avertissement
  `case(s) de tablier trouvée(s) … attendue(s)` ;
- puis `relevé (k cases)` / `abaissé (k cases)`, et `Herse N : baissée` / `levée`.

Ce qui n'est pas un échec : au chargement d'une sauvegarde, le pont est abaissé et la herse levée (état non
sauvegardé).

## 9. Multijoueur (facultatif, avec un second joueur qui a les mêmes plugins)
- Chez l'invité : `[Brouette] réseau : annonce à l'hôte`, puis `l'hôte a Logistique (accusé reçu …)` ; les brouettes
  bougent chez lui.
- Chez l'hôte : `la connexion n° N a Logistique`.
- Un ordre de pont-levis donné par l'invité est suivi, et l'animation se voit chez les deux joueurs.

## Après la partie
Copier `LogOutput.log` et `output_log.txt`, puis me dire « partie finie » avec vos notes par étape. J'analyserai les
journaux et rendrai un verdict pour chaque étape.

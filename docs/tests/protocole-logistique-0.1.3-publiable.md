# Protocole de test : brouettes et outils améliorés, version publiable de Logistique 0.1.3 (19/12/2026)

Ce test sert à valider en jeu **la DLL qui sera publiée**, avant la fusion de la PR n° 8 vers main. Cette DLL est
compilée sans `-p:Essai=true` : elle ne contient ni le pont-levis, ni la herse, ni les rails, ni les wagons. Le code
de la brouette a changé pour cette séparation (survol, messages réseau, test « voie ou wagon ») : les brouettes
déjà validées le 18/12 sont donc à revoir rapidement. Les outils ont encore des étapes jamais vues en jeu.

Références : entrée « Logistique 0.1.3 » de `docs/CHANGELOG.md` ; détail des étapes dans
`docs/tests/protocole-logistique-0.1.2.md` (étapes 1 à 5 et 7).

## Avant la partie (fait le 19/12)
- `work\Castle Story\BepInEx\plugins\CastleStoryRework.Logistique.dll` : version publiable (353 280 octets), identique
  à `mods\Logistique\bin\Release` (contrôle `cmp`). L'ancienne DLL d'essai et le journal précédent sont dans
  `BepInEx\csr_debug\`.
- **Prendre une nouvelle partie**, ou une sauvegarde **sans** pont-levis, herse, rail ni wagon : cette DLL n'a plus le
  code de ces objets.
- Partie conseillée : Bac à sable, au moins 8 ouvriers, du bois, des planches, du fer, un engrenage, une forge, deux
  râteliers et un escalier près d'un stockage.
- BepInEx **écrase** `LogOutput.log` à chaque lancement : enchaîner les étapes sans quitter le jeu, ou me prévenir
  avant de relancer pour que je copie le journal.

Pour chaque étape, noter **OK / KO / pas vu**, avec ce que vous avez vu si c'est KO. Une étape sautée n'est pas un
échec.

## Résultats (partie du 19/12)
- **0. Chargement et menu : OK** (retour joueur : « menu c'est bon » ; journal : 191 `Patch OK`, dont `LuaCrafting.Register (pont-levis, herse, rails et wagons absents du menu)`, aucune ligne « version d'essai », aucun patch de pont-levis ou de rails, aucun `Patch partiel` ni `échoué`). Un seul avertissement attendu de HarmonyX, `Could not find type named CastleStoryRework.Logistique.WagonCsr` : Magique cherche le wagon pour l'ignorer au survol, le type absent est traité comme « pas de wagon » et la recherche n'est faite qu'une fois.
- **1. Brouettes : OK** (retour joueur : « brouette validé » ; journal : 32 prises, déchargements complets dans le
  stockage, par exemple « 40 objet(s) en 10 voyage(s), 58 s », 4 ordres du joueur qui libèrent la brouette, 2 escaliers
  évités). Pas de chantier de brouette dans cette partie : la construction n'a pas été revue.
  Point noté, sans lien établi avec la brouette : cinq mineurs ont vidé leur sac de pierres au sol (11 à 20 pierres
  chacun, vers (511, 128, 339)) au moment où leur brouette était « libérée : parti ailleurs ». Ce passage ne vide rien
  (il libère seulement la brouette) et Bluche a vidé son sac sans être allé chercher de brouette : c'est
  le jeu, qui fait poser son sac à un ouvrier réaffecté : le joueur confirme avoir réaffecté ces mineurs au tunnel.
  Comportement normal, rien à corriger.
- **2. Outils améliorés : OK** (retour joueur : « outils validés » ; journal : 2 trousses et 6 outils clonés, recettes
  240 et 245 aux identifiants stables, forge qui accepte les ingrédients, coups accélérés relevés à chaque bilan
  (6, 14 et 10 au palier 1), pièces du mage posées et outil du jeu caché, aucune exception des plugins). Le journal ne
  montre aucun coup accéléré au palier 2 (trousse de fer) : à surveiller à la prochaine partie, sans bloquer.
  Seule exception dans `output_log.txt` : `NullReferenceException` dans `NetworkLobbyPlayer.OnSceneLoaded` au
  chargement, propre au jeu d'origine (aucun plugin dans la pile).
- 3. Multijoueur : non testé (facultatif).
- **Critères de fusion remplis** pour Logistique (étapes 0, 1 et 2 OK).

## 0. Chargement et menu (2 min, priorité)
1. Lancer le jeu et charger la partie.
2. Ouvrir le menu de construction.

À voir :
- la brouette, son abri, l'échelle et la demi-échelle sont présents ;
- **aucun** pont-levis ni herse à côté de la porte lourde ; **aucun** rail, rail en pente ni wagon à côté de la
  brouette ; pas de case vide à leur place ;
- F1 (section Logistique) : pas de section « Pont-levis et herse » ni « Rails et wagons » active. Si l'ancien fichier
  de réglages les contient encore, elles sont sans effet.

Au journal :
- `Patch OK : LuaCrafting.Register (pont-levis, herse, rails et wagons absents du menu)` ;
- **aucune** ligne `Logistique : version d'essai` ;
- **aucune** ligne `Patch OK : Pont-levis et herse…` ni `Patch OK : Rails et wagons…` ;
- les lignes habituelles : `Patch OK : brouette, ordres du joueur reconnus (Labor.SendOrder)`,
  `Patch OK : Brouette ordres de roue (Attendre, Laisser ici, Vider)`,
  `Patch OK : RecepteurOverheadDisplayDriver.OnInventoryChanged (survol …)`, `Patch OK : outils améliorés (…)` ;
- aucun `Patch partiel`, `échoué` ni exception de Logistique. Dans `output_log.txt` : aucune `TypeLoadException` ni
  `MissingMethodException` qui cite `WagonCsr`, `RailCsr` ou `PassageCsr`.

## 1. Brouettes : revue rapide (15 min, priorité)
Les étapes de `protocole-logistique-0.1.2.md`, en version courte.

1. **Chantier** (étape 1) : poser un chantier de brouette. La brouette apparaît à l'emplacement du chantier, sans
   ressource laissée au sol. Journal : `Brouette n construite : … (écart d m)`, avec d < 2.
2. **Poussée et déchargement visible** (étape 2) : seuls des ouvriers poussent ; au stockage, la brouette est garée à
   côté (pas dessus), puis vidée en petites charges. Journal : `prend n objet(s)` avec n ≤ 4, puis
   `a vidé la brouette dans … (a → 0 objets)`.
3. **Survol** (étape 4.4, touché par la séparation) : survoler une brouette qui contient plusieurs sortes de
   ressources : une ligne par sorte, avec la bonne quantité. Survoler aussi un stockage ordinaire (palette) :
   affichage du jeu, inchangé.
4. **Ordres du joueur et changement de métier** (étape 3) : un ordre de déplacement à un pousseur, puis un autre
   pousseur équipé en archer. Dans les deux cas, la brouette est posée sur place. Aucun archer ni chevalier ne
   pousse de brouette pendant toute la partie. Journal : `X a reçu un ordre du joueur (…) : brouette posée sur place
   et libérée`.
5. **Ordres de roue** (étape 4) : « Attendre qu'elle soit pleine » (elle ne part pas avant d'être pleine), « Vider »
   (un ouvrier vient la vider ; sur une brouette vide, le bandeau dit « La brouette est vide. »), « Laisser ici » (elle
   est posée et revient ensuite à cette place). **Ctrl + clic gauche** sur une brouette : un ouvrier la déplace.
6. **Escaliers** (étape 5) : stockage en haut d'un escalier, brouette en bas. Aucune brouette ne monte ni ne descend
   l'escalier ; un ouvrier qui longe l'escalier à plat garde sa brouette. Journal :
   `case(s) d'escalier évitée(s)`, éventuellement `laisse sa brouette au pied de l'escalier`.
7. **Sauvegarder puis recharger** : les brouettes sont à leur place avec leur contenu, puis reprises par des ouvriers.

## 2. Outils améliorés (20 min, priorité)
Détail et lignes du journal : `protocole-logistique-0.1.2.md`, étape 7. Déjà validés le 18/12 : trousse de fer
fabriquée et rangée au râtelier, ouvrier plus rapide, sac de minerai visible. Restent :

1. **Trousse renforcée** (7.1) : mettre en file une trousse de fer puis une trousse renforcée (4 fer, 1 engrenage,
   2 blocs de planches). La trousse renforcée arrive au râtelier le plus proche qui a de la place, et la suivante en
   file démarre. Infobulles : multiplicateurs 1,5 (fer) et 2 (renforcée).
   Journal : `fin de fabrication …`, puis `… rangée dans le râtelier « … »` ; si rien ne démarre, la ligne
   `ne peut pas démarrer depuis … s (…)` dit ce qui manque.
2. **Prise de la meilleure trousse** (7.2) : clic droit d'un ouvrier sur un râtelier qui contient les deux trousses :
   il prend la renforcée ; ses outils changent de couleur au geste suivant et il travaille nettement plus vite
   (environ 2 fois). Un chevalier ou un archer ne prend jamais de trousse.
3. **Sauvegarder et recharger** (7.3) avec une trousse portée : l'ouvrier la garde, ses outils restent teintés.
4. **Reposer sa trousse** (7.4, jamais vu en jeu) : clic droit de l'ouvrier qui porte une trousse sur un râtelier qui
   a de la place. Il y pose la trousse, garde hache et pioche, et ses outils reprennent leur couleur et leur cadence
   d'origine. Un autre ouvrier peut ensuite la prendre. Journal : `[Outils] … a reposé sa trousse (palier n) dans le
   râtelier « … »`, sinon `… ne peut pas reposer sa trousse sur « … » : raison`.
5. **Porteur de trousse qui devient archer** (7.6, jamais vu en jeu) : un ouvrier avec trousse prend un kit d'archer
   complet sur un râtelier qui a encore une place, puis se déséquipe. Refaire avec un râtelier plein : la trousse doit
   aller dans un autre râtelier libre de la colonie.
   À voir : la trousse quitte son corps et apparaît dans un râtelier ; il a arc, carquois et chapeau ; au
   déséquipement, il range son kit une seule fois et redevient ouvrier ; aucune trousse au sol.
   Journal : `[Outils] … a pris un kit de soldat au râtelier « … » : trousse …` ; aucune répétition de
   `n'a pas pu reposer sa trousse`.
6. **Pièces du mage bâtisseur** (seulement si Magique est installé) : sur un même râtelier, une trousse et des pièces
   du mage ne forment pas de kit mélangé ; un ouvrier qui prend la trousse ne devient pas mage.

## 3. Multijoueur (facultatif, avec un second joueur qui a les mêmes plugins et la même version publiable)
- Les brouettes bougent chez l'invité comme chez l'hôte ; les ordres de roue et Ctrl + clic gauche ne marchent que
  chez l'hôte (un invité voit « Seul l'hôte peut donner cet ordre à la brouette. »).
- Un ouvrier avec trousse travaille aussi vite chez les deux joueurs (mêmes réglages `[Outils améliorés]`).

## À me rapporter
- Pour chaque étape : OK / KO / pas vu, une phrase suffit.
- Me prévenir avant de relancer le jeu, pour que je copie `LogOutput.log` (et `output_log.txt` en cas d'erreur).
- En cas de freeze ou de comportement bizarre : l'heure approximative, et **Ctrl+F12** juste après pour un rapport de
  bug (`BepInEx\rapports\<date>`).

## Critères de fusion
La PR n° 8 peut être fusionnée côté Logistique si les étapes 0, 1 et 2.1 à 2.4 sont OK. L'étape 2.5, si elle est KO,
devient un correctif de Logistique 0.1.4 et ne bloque pas la fusion, sauf si une trousse est perdue ou un
Bricktron bloqué. Météo 0.1.2 reste à valider à part (`docs/tests/protocole-meteo.md`).

# Protocole de test : mage bâtisseur (Magique 0.2.0)

Ce protocole vérifie le mage bâtisseur de Magique 0.2.0 (fiche `docs/design/mage-batisseur.md`, code
`mods/Magique/MageBatisseur.cs`, réglages F1 dans `mods/Magique/Plugin.cs`). Le reste de Magique 0.2.0 (délai de
passage du portail, cristaux sur l'autel) et Logistique 0.1.2 ne sont pas couverts ici : il faudra un autre protocole.

## État avant la partie (vérifié le 2026-12-13)

- `dotnet build mods\Magique\CastleStoryRework.Magique.csproj -c Release -nologo` : **réussi, 0 avertissement, 0 erreur**.
- DLL de `work\Castle Story\BepInEx\plugins\` : **Magique** (21:14:30) et **AI** (21:14:30) identiques, octet par octet,
  à celles de `bin\Release\`. **Rien à copier pour ce test.** Hors sujet ici : Diag installé (17:33) est plus ancien que
  ses sources (18:42). Logistique et Perf ont été recompilés à 21:00 sans être recopiés (même taille).
- `LogOutput.log` actuel : partie de 19:03 avec **Magique 0.1.1**, 65 lignes `Patch OK`. Au lancement, BepInEx
  **écrase** `LogOutput.log` (il n'écrit dans `LogOutput.log.1` que si le premier est verrouillé). Ce protocole demande **deux relancements** (étapes 19 et 20).
  **Avant chaque relancement, copier** `LogOutput.log` vers `csr_debug\mage-partie1.log` (puis `mage-partie2.log`),
  sinon la partie principale sera perdue.
- `fr.kiwisavage.castlestoryrework.magique.cfg` n'a pas encore de section `[Mage bâtisseur]` : elle sera créée au lancement
  avec les valeurs par défaut.

### Différences avec la fiche, voulues par le développeur (ce ne sont pas des échecs)
- Le kit comprend **trois pièces** (baguette, cape, chapeau pointu), fabriquées par **une seule commande**. La recette
  occupe le **6e emplacement** de l'atelier de magie, qui n'a pas de touche de raccourci.
- L'infobulle du râtelier donne aux pièces **les noms des pièces d'artificier**. Seule l'icône du portrait change.
- Plan annulé pendant un vol : les objets volants **s'effacent** au lieu de revenir vers le mage. La charge est déjà
  dans son inventaire.
- Mage à plus de `PorteePose` cases du bloc : les objets volent **jusqu'à lui**, puis il marche au pied du bloc comme un
  ouvrier.
- La lueur bleue est **au-dessus du mage**, pas au bout de la baguette.
- Seul **le premier objet** porté flotte au-dessus de sa tête.
- Ces sources ne servent jamais au sort (le mage va alors chercher à pied) : un objet **au sol**, un objet tenu ou
  réservé par un autre Bricktron, un objet dans un autre chantier, un stockage qui bouge.
- **Limites connues** : rien n'empêche encore le mage d'**opérer un atelier**, ni d'être choisi pour **pousser ou vider une
  brouette** (Logistique). À noter si ça arrive, sans le compter comme échec.

## Préparation

1. Fermer le jeu, lancer `work\Castle Story`. **Noter l'heure du PC** au lancement, puis l'heure de chaque problème.
2. Prendre une sauvegarde (ou une partie Bac à sable) qui contient :
   - un **atelier de magie** (`fy_Altar`, celui qui fait le kit d'artificier), un **râtelier vide**, une **fournaise
     magique** avec du soufre et des cristaux bleus (ou déjà au moins **6 cristaux purifiés** en stock), un **métier à
     tisser** ou du tissu, des planches ;
   - au moins **8 Bricktrons**, dont 4 ouvriers, plus si possible **1 arbalétrier** et **1 artificier** ;
   - des **palettes de briques** (au moins 60 briques au total), une **brouette** avec son abri (Logistique) ;
   - un terrain plat pour poser des murs, et une île ou une falaise (pour faire tomber un Bricktron, étape 12).
3. F1 → Magique → section **Mage bâtisseur**. Les 15 réglages doivent avoir leur valeur par défaut :
   `Actif = true`, `Portee = 14`, `PorteePose = 6`, `VitesseVol = 6`, `HorsPortee = 0`, `Specialise = true`,
   `LigneDeVue = false`, `KitCristauxPurifies = 2`, `KitPlanches = 1`, `KitTissus = 1`, `Lucioles = 3`,
   `Lumiere = true`, `Son = true`, `Son du sort = Alchemist_Attack_Prepare`, `Son de pose` vide.
4. Durée : **60 à 90 min**. Avoir de quoi chronométrer (étape 6) et faire des captures (Impr. écran ou F12 Steam).
5. **Compter les Bricktrons** de la colonie au début (critère 14) et noter le nombre.

## Étapes

### 1. Démarrage (2 min)
1. Arriver au menu principal, puis charger la sauvegarde.
- **À voir** : aucune fenêtre d'erreur ; la section « Mage bâtisseur » apparaît dans F1 avec ses 15 réglages.
- **Échec** : section absente, réglage en double, erreur au chargement.
- **Journal attendu** : 22 lignes `Patch OK : mage bâtisseur (…)` (liste à la fin), dont
  `Patch OK : mage bâtisseur (visuels éteints au changement de scène)`. **Aucune** ligne contenant `HasWepon`. Puis :
  `[Mage] kit : baguette clonée depuis …, cape depuis …, chapeau depuis … ; recettes n° a, b, c (coût : 2 cristal purifié, 1 planche, 1 tissu).`,
  `[Mage] kit : recette n° 101 reliée aux 3 recettes C# (kit).`,
  `[Mage] kit : recette n° 101 publiée (coût : 2 cristal purifié, 1 planche, 1 tissu).` (sans `(valeur … : à vérifier)`).

### 2. Recette à l'atelier de magie (5 min) : critère 2
1. Sélectionner l'atelier de magie et ouvrir la liste de ses recettes.
2. Lancer **une** commande « Kit de mage bâtisseur » avec un ouvrier affecté. Noter les stocks de cristaux purifiés,
   de planches et de tissu **avant** et **après**.
- **À voir** : 6e case, à côté du kit d'artificier, nom « Kit de mage bâtisseur », icône du mage (chapeau pointu bleu
  nuit et baguette), info « Baguette, cape et chapeau… ». Coût affiché : 2 cristaux purifiés, 1 planche, 1 tissu. La
  commande consomme **exactement** cela et produit **trois objets** : baguette, cape, chapeau.
- **Échec** : recette absente, case sans nom ou sans icône, coût différent, une seule pièce produite, atelier bloqué.

### 3. Kit au râtelier (3 min) : critère 3
1. Laisser les ouvriers ranger les trois pièces (un **râtelier vide** à proximité).
- **À voir** : le râtelier montre la baguette (bâton bleuté avec un cristal au bout), la cape et le chapeau. Noms
  d'artificier dans l'infobulle : attendu.
- **Échec** : pièces laissées au sol ou dans un stockage quelconque, râtelier qui refuse une pièce.

### 4. Équipement : le mage reste ouvrier (3 min) : critère 4
1. Sélectionner un ouvrier (noter son nom), clic droit sur le râtelier.
- **À voir** : il enfile baguette, cape bleu nuit et chapeau pointu, **sans sacoche**. Son portrait prend **l'icône
  du mage**. Il reste compté parmi les **ouvriers**, pas parmi les artificiers ni les archers. Il ne tire pas.
- **Échec** : il devient artificier ou archer (icône, menu de métier, animation de tir), pièce manquante, sacoche
  visible, portrait inchangé.
- **Journal attendu** : `[Mage] <nom> s'équipe de la baguette : mage bâtisseur.`

### 5. Premier chantier : lévitation et son du sort (8 min) : critères 5, 6
1. Poser une palette de briques pleine. À **8 cases** d'elle, poser un **mur en plan** de 6 à 10 blocs de long et
   d'un bloc de haut. Garder le mage seul libre (mettre les autres ouvriers ailleurs, ou loin).
2. Regarder le mage, avec le son allumé.
- **À voir** : il marche vers le mur et **s'arrête à 6 cases ou moins** des blocs. Puis, **sans retourner à la
  palette**, il lève la baguette. À chaque sort : le **son du sort** (`Alchemist_Attack_Prepare`, préparation de
  l'alchimiste), au plus une fois toutes les 3 s ; une **lueur bleue au-dessus de lui** ; 1 à 3 briques **quittent la
  palette** (son compte baisse) et volent **en arc** avec **3 lucioles** autour de chacune ; **éclat bleu** puis bloc
  construit à l'arrivée. Tant que les blocs restent à 6 cases ou moins, **il ne bouge pas** d'un bloc à l'autre.
  **Aucun son d'apparition de Bricktron** (`Bricktron_Spawn`, le son du cristal et du portail).
- **Échec** : allers-retours à la palette, briques qui disparaissent sans voler, bloc non construit, brique en double,
  lumière restée allumée après le sort, traînée lumineuse continue, son d'apparition au sort.
- **Journal attendu** : `[Mage] <nom> fait voler n × <brique> de <palette> (d cases) vers <plan> (x, y, z).` (les 12
  premières, ensuite une toutes les 20 s avec `[N sorts]`).

### 6. Chronométrage mage contre ouvrier (15 min) : critère 7
1. Mur de **20 blocs**, palette à **10 cases**, **un mage seul** : noter l'heure du premier sort et l'heure du dernier
   bloc posé.
2. Même mur, même distance, **un ouvrier seul** (le mage occupé ailleurs ou retiré au râtelier) : même mesure.
- **À voir** : le mage met **moins de la moitié** du temps de l'ouvrier.
- **Échec** : le mage met plus de la moitié du temps de l'ouvrier, ou reste inactif entre deux sorts plus de 3 s.
- À rapporter : les deux temps.

### 7. Palette hors de portée, `HorsPortee = 0` (8 min) : critère 8
1. Retirer ou vider les palettes proches. Laisser une palette de briques à **20 cases** d'un nouveau mur en plan.
2. Suivre le mage.
- **À voir** : il va chercher les briques **à pied**. Ce qu'il porte **flotte au-dessus de sa tête** et tourne
  lentement. **Rien dans ses mains**, pas d'animation de port. Il pose à pied.
- **Échec** : rien ne flotte, brique dans les mains, mage figé, brique qui vole depuis plus de 14 cases.
- **Journal attendu** : `[Mage] <nom> : aucune source à moins de 14 cases pour <plan> : va chercher à pied.`
  (autres raisons possibles : `objet au sol`, `objet réservé`, `aucune source connue`).
3. Variante « amené puis posé à pied » : palette à **10 cases** du mage, mais bloc à **plus de 6 cases** de lui (bloc
   isolé, loin de son mur actuel).
- **À voir** : les briques volent **jusqu'au mage** (sans son de pose : il ne retentit qu'à l'arrivée au chantier),
  puis il marche au pied du bloc et le pose.
- C'est le 2e compteur du bilan (étape 22).

### 8. `HorsPortee = 1` sans stockage à portée (5 min) : critère 8 (suite)
1. F1 : `HorsPortee = 1` (effet immédiat). Même situation qu'à l'étape 7.1 (seule palette à 20 cases), avec **un
   ouvrier libre** en plus du mage.
- **À voir** : le mage **ne prend pas** ce chantier, il reste inactif. **Aucun aller-retour** : il ne part pas vers le
  mur pour l'abandonner aussitôt. L'**ouvrier** construit le mur. Si on rapproche une palette à moins de 14 cases, le
  mage reprend le chantier en lévitation dans les 3 s.
- **Échec** : mage qui marche vers le mur puis revient en boucle, chantier que personne ne prend, mage qui va chercher
  à pied.
- **Journal attendu** : `[Mage] <nom> : aucune source à portée pour <plan> (aucune source à moins de 14 cases) :
  chantier refusé au choix du travail.`, **une seule fois** par couple plan/mage (au-delà de 12 lignes, une toutes les
  30 s avec `[n refus]`). Aucune ligne `va chercher à pied` ni `fait voler` pour ce mur. Une ligne `… : laisse le
  chantier.` peut apparaître (refus à l'exécution) ; elle ne doit pas se répéter en boucle. Le compteur `l` du bilan
  compte ce chantier **une fois**.
2. Remettre `HorsPortee = 0`.

### 9. Brouette comme source (8 min) : critère 9
1. Laisser une brouette se remplir de briques ou de pierres, puis la **garer** (ordre « Laisser ici ») à 6-10 cases
   d'un mur en plan qui demande ce matériau. Pas d'autre stockage à portée.
2. Ensuite, pendant qu'un ouvrier **pousse** une brouette pleine près du mage, regarder.
- **À voir** : brouette garée : les matériaux **s'envolent de la brouette**. Brouette poussée : **jamais**, le mage
  attend ou marche.
- **Échec** : objet qui part d'une brouette en mouvement, brouette garée ignorée alors qu'elle est la seule source.
- **Journal** : `fait voler … de <brouette> …`. Brouette poussée : `stockage en mouvement`.

### 10. Spécialisation (10 min, en même temps que d'autres étapes) : critère 10
1. Aucun chantier pour le mage. Donner du travail aux ouvriers : arbres à abattre, zone à creuser, détritus à ranger,
   atelier à faire tourner, plan de démolition, escalier.
- **À voir** : le mage **n'abat pas, ne creuse pas, ne range pas, ne démolit pas, ne construit pas d'escalier** ; il
  attend. Sa baguette reste en main.
- **Échec** : mage qui abat, creuse, démolit ou range, baguette lâchée.
- **À noter, sans le compter comme échec** : le mage opère un atelier, pousse ou vide une brouette (limite connue).
2. F1 : `Specialise = false` (effet immédiat). Le mage peut maintenant ranger et réparer, mais il ne creuse et n'abat
   **toujours pas**. Remettre `true`.

### 11. Plan annulé pendant un vol (5 min) : critère 11
1. Compter les briques : palette + chantier en cours + ce que porte le mage. Pendant qu'une brique vole, **annuler le
   plan** du bloc visé (ou tout le mur).
- **À voir** : les objets volants **s'éteignent dans un petit éclat là où ils sont** (dans les 0,2 s), sans finir leur
  vol. Ensuite, la brique **flotte au-dessus du mage**, puis il la pose dans un autre bloc ou la range. **Total identique** avant et après : rien de perdu, rien en double.
- **Échec** : brique perdue ou dupliquée, objet volant figé en l'air ou qui termine son vol, mage bloqué avec sa charge.
- **Journal attendu** : `[Mage] sort interrompu (chantier annulé) : charge gardée par <nom>.` (ou
  `(chantier annulé ou plein)` si la dépose le voit la première), une seule ligne par sort.

### 12. Ordre du joueur pendant un vol, puis mage tué (8 min) : critère 12
1. Pendant un vol, donner au mage un **ordre de déplacement**.
- **À voir** : il obéit. Les objets volants **s'éteignent dans un petit éclat là où ils sont**, la lueur bleue
  s'éteint. La charge reste dans son inventaire (elle flotte au-dessus de lui), rien ne se perd.
- **Journal attendu** : `[Mage] sort interrompu (ordre du joueur ou travail changé) : charge gardée par <nom>.`
- **Échec** : brique volante qui continue jusqu'au bloc, pas de ligne `sort interrompu`.
2. Faire tuer le mage **pendant qu'il porte quelque chose** : chute d'une île ou d'une falaise, ou ennemis.
- **À voir** : la charge **tombe au sol** comme pour un ouvrier, et **la copie qui flottait disparaît** dans les 2 s.
  Aucun objet ne reste en l'air à l'endroit de sa mort.
- **Échec** : objet flottant laissé dans le vide, charge disparue.
- Si on ne peut pas le faire tuer : **Non vérifiable**. Le dire.

### 13. Tireurs avec une pièce du mage, et kit d'artificier (8 min)
1. Fabriquer un **kit d'artificier** à l'atelier de magie et l'équiper sur un ouvrier.
- **À voir** : c'est un vrai artificier (bâton et sacoche d'origine, attaque), pas un mage.
2. Faire porter une pièce du mage (chapeau ou cape) par un **arbalétrier**, puis par un **artificier**. Par exemple,
   un râtelier qui contient une arbalète et le chapeau de mage, ou échange de pièces entre râteliers.
- **À voir** : chacun **garde son métier** (tir, icône d'origine) et ne fait voler aucun matériau.
- **Échec** : arbalétrier ou artificier ramené à « ouvrier », icône du mage sur un tireur, kit d'artificier qui sort
  avec des pièces de mage.
- Si le jeu ne permet pas ce mélange de pièces : **Non vérifiable**. Le dire.

### 14. Ranger le kit (3 min) : critère 13
1. Clic droit du mage sur un râtelier vide (ou ordre de ranger son équipement).
- **À voir** : il redevient un **ouvrier normal** : portrait d'ouvrier, porte dans les mains, marche chercher les
  matériaux, peut creuser et abattre. Le râtelier contient de nouveau les trois pièces.
- **Journal attendu** : `[Mage] <nom> a rangé sa baguette : ouvrier.`
2. Rééquiper un Bricktron pour la suite.

### 15. Aucun Bricktron en trop (tout au long) : critère 14
- Après **50 blocs** posés par lévitation au moins (étapes 5 à 9), **recompter** les Bricktrons.
- **À voir** : même nombre, aux morts volontaires de l'étape 12 près. Aucun Bricktron apparu au cristal.

### 16. Réglages visuels et sons (10 min) : critère 17
Tous ces réglages prennent effet immédiatement. Garder un mur en lévitation devant le mage.
1. `PorteePose = 0` : il va **à côté de chaque bloc** avant de le poser, mais la source reste à distance (les briques
   volent vers lui). Remettre 6.
2. `Lucioles = 0` : vols **sans lucioles**. Remettre 3.
3. `Lumiere = false` : plus de lueur bleue. Remettre `true`.
4. Sons. Écouter à chaque fois 3 ou 4 sorts :
   - a. `Son du sort = Alchemist_Attack_Prepare` (défaut) ;
   - b. `Son du sort = Warlock_Shoot_Prepare` ;
   - c. `Son du sort = Artificier_Shoot` ;
   - d. `Son du sort = Bricktron_Spawn` : **aucun son** au sort (refusé par le plugin) ;
   - e. `Son de pose = Bricktron_Places_Block` (avec le son du sort préféré) : un son supplémentaire à **chaque objet
     arrivé au chantier**, jusqu'à 3 par sort (aucun quand les objets rejoignent le mage, cas de l'étape 7.3). Dire s'il fait doublon avec le son de pose du jeu ;
   - f. `Son = false` : plus aucun son ajouté. Seuls restent les sons du jeu (prise, pose).
- **À rapporter** : **lequel des trois sons du sort sonne le mieux**, et s'il faut garder le `Son de pose`.
- Remettre `Son = true`, `Son du sort = Alchemist_Attack_Prepare`, `Son de pose` vide (ou le choix préféré, à dire).

### 17. Sauvegarde pendant un vol (5 min) : critère 15
1. Pendant un vol, **sauvegarder**. Retourner au menu, recharger cette sauvegarde.
- **À voir** : le mage a toujours **baguette, cape et chapeau** et l'icône du mage. La charge du vol est dans son
  inventaire, elle flotte au-dessus de lui, puis il la **pose**. Les kits rangés au râtelier y sont encore. Aucun
  objet ne vole ni ne flotte, figé, à l'endroit d'avant.
- **Échec** : chargement en erreur, pièces disparues, mage devenu artificier, charge perdue.
- **Journal** : `[Mage] <nom> s'équipe de la baguette : mage bâtisseur.` de nouveau après le chargement, et pas
  d'exception `[Mage]`.

### 18. Retour au menu, puis une autre partie (5 min)
1. Retour au menu principal **pendant qu'un mage porte une charge**. Charger **une autre** sauvegarde (ou partie
   neuve) avec un atelier de magie.
- **À voir** : **aucune charge flottante** ni objet volant dans le vide de la nouvelle partie, aucune lueur bleue
  orpheline. Le **kit est encore proposé et fabricable** à l'atelier de magie (lancer une commande).
- **Échec** : objet qui flotte à l'endroit où était le mage dans l'autre partie, recette absente, pièces fabriquées
  invisibles ou impossibles à ranger.
- **Journal** : peut-être `[Mage] kit : fabrique recréée, 3 pièce(s) du kit refaite(s).` (normal si le jeu a recréé
  ses fabriques). Interdits : `[Mage] kit : clonage impossible`, `[Mage] Tick :`, `[Mage] charge :`.
2. Fin de la partie principale : **sauvegarder**, **Ctrl+F12** (rapport de bug), **quitter**. Copier `LogOutput.log`
   vers `BepInEx\csr_debug\mage-partie1.log`.

### 19. Coût réglé à 1 cristal + 0 planche + 0 tissu (5 min, relancement)
1. F1 (au menu) : `KitCristauxPurifies = 1`, `KitPlanches = 0`, `KitTissus = 0`. Quitter, relancer, charger une partie
   avec atelier de magie.
- **À voir** : le kit coûte **1 cristal purifié + 2 planches** : il faut 3 ingrédients, un par pièce, et le plugin
  ajoute 2 planches. La commande consomme exactement cela et donne les 3 pièces.
- **Journal attendu** :
  `[Mage] kit : coût réglé à 1 cristal purifié, 0 planche, 0 tissu, moins de 3 ingrédients pour 3 pièces : 2 planche(s) ajoutée(s).`
  (avertissement), puis `… (coût : 1 cristal purifié, 2 planche, 0 tissu).` dans les lignes `kit : baguette clonée` et
  `recette n° 101 publiée`.
2. Remettre 2 / 1 / 1. Quitter. Copier `LogOutput.log` vers `csr_debug\mage-partie2.log`.

### 20. Valeur d'origine : `Actif = false` (5 min, en dernier) : critère 16
1. Relancer, charger la sauvegarde de l'étape 18 (avec mage). F1 : `Actif = false` (effet immédiat sur la lévitation).
- **À voir tout de suite** : le mage **marche** chercher les matériaux comme un ouvrier, rien ne vole. Il garde son
  apparence (baguette, cape, chapeau) et **reste ouvrier** (pas artificier). Le portrait reprend l'icône d'ouvrier, et
  plus rien ne flotte au-dessus de lui : il porte dans les mains.
2. Quitter, relancer, recharger la même sauvegarde.
- **À voir** : la sauvegarde se charge. La recette « Kit de mage bâtisseur » **n'est plus proposée** à l'atelier de
  magie. Le porteur est un ouvrier ordinaire.
- **Journal attendu** (nouveau `LogOutput.log`) : `[Mage] recette n° 101 non publiée : Actif = false.` ;
  `[Mage] <nom> s'équipe de la baguette : mage bâtisseur (Actif = false : ouvrier ordinaire).` éventuel ; aucune
  ligne `fait voler`.
3. Remettre `Actif = true`, quitter. **Ne plus relancer avant l'analyse.**

### 21. Multijoueur (facultatif, 15 min) : critère 18
Hôte et invité ont les mêmes plugins et les mêmes réglages `Actif` et coûts du kit.
1. L'hôte a un mage sur un mur en lévitation. L'invité regarde.
- **À voir chez l'hôte** : vol en arc, lucioles, éclat, lueur, son du sort.
- **À voir chez l'invité** : le mage équipé (baguette, cape, chapeau). La **charge flotte au-dessus de lui**, la palette
  se vide, les blocs se construisent. **Pas d'arc de vol, pas de lucioles, pas de lueur, pas de son du sort** :
  attendu en v1.
- **Échec** : chez l'invité, mage vu en artificier, objet dans ses mains, charge flottante figée après la pose, erreur
  de connexion.
- À rapporter : les deux `LogOutput.log` (hôte et invité), avec l'heure.

### 22. Bilan (analyse) : critère 19
Rien à faire en jeu. Toutes les 5 min, s'il y a des mages, le journal écrit :
`[Mage] bilan : n mage(s), k objet(s) posé(s) par lévitation, a amené(s) par lévitation puis posé(s) à pied, p trajet(s) à pied, l chantier(s) laissé(s), i sort(s) interrompu(s).`
- `k` (posés par lévitation) doit dominer aux étapes 5, 6 et 9. `a` (amenés puis posés à pied) doit augmenter après
  l'étape 7.3 et avec `PorteePose = 0`. `p` (trajets à pied) doit augmenter après l'étape 7.1 : il compte des
  **trajets**, pas des objets. `l` compte des chantiers distincts (étape 8). `i` doit valoir au moins 2 après les
  étapes 11 et 12.
- **Échec** : bilan absent alors qu'un mage existe, ou compteurs incohérents avec ce qui a été vu (par exemple
  `k = 0` alors que les briques ont volé).

### 23. Râtelier mélangé (8 min, retour du 18/12)
Retour de l'utilisateur : sur un râtelier où les pièces du mage étaient mêlées à des outils et des armes, le chapeau
du mage ne pouvait plus être repris, et un Bricktron sans équipement ne pouvait plus redevenir mage.
1. Sur un même râtelier, ranger un kit de mage complet **et** un kit d'artificier (rangez un mage, puis un artificier).
2. Clic droit d'un ouvrier **sans équipement** sur ce râtelier : il prend la baguette, la cape **et** le chapeau
   pointu, et devient mage (pas de mélange bâton d'artificier + chapeau pointu).
3. Ne laisser que le chapeau pointu sur un râtelier qui contient aussi des outils d'artificier. Clic droit d'un
   ouvrier les mains vides : il **reprend le chapeau**.
4. Laisser jouer 5 min avec plusieurs râteliers : les pièces du mage ne doivent pas être déplacées d'un râtelier à
   l'autre par le rangement automatique.
5. Râtelier avec **deux kits complets** (mage et artificier) : le kit de mage est toujours donné en premier (limite
   connue, pas un échec). Pour un artificier, prenez un râtelier sans pièce de mage.
6. **Pièce égarée** : faire reprendre le chapeau par un ouvrier (étape 3), puis lui donner un autre ordre pour qu'il le
   lâche, ou le retrouver au sol. En 20 à 30 s, le chapeau doit revenir dans le râtelier le plus proche qui a de la
   place. Vérifier aussi que la baguette n'est jamais perdue pendant toute la partie.
- **Journal** : « [Mage] pièce « CsrBaguette (0) » : … » à chaque changement d'état (portée, sur le râtelier, tenue,
  au sol) ; pour l'étape 6 : « [Mage] pièce « … » égarée au sol à (x, y, z) : rangée dans le râtelier « … » (n m). ».
  Éventuellement « [Mage] râtelier « … » mélangé : pièce(s) de mage isolée(s) (…) laissée(s) hors du
  kit… » (une fois par râtelier) ; aucune ligne « … a présenté … » ou regroupement qui cite une baguette, une cape ou
  un chapeau de mage.
- **Échec** : chapeau impossible à reprendre, kit incohérent (pièces de deux métiers), pièce du mage déplacée par
  le rangement des râteliers, pièce restée au sol plus d'une minute ou introuvable.

## À me rapporter
- Pour chaque étape : OK / problème / non fait, avec l'**heure approximative**.
- Les deux temps du chronométrage (étape 6).
- **Le son du sort préféré** (a, b ou c) et l'avis sur le `Son de pose` (étape 16).
- Impressions : portée 14 et pose à 6 cases, vitesse de vol, lisibilité du sort, apparence de la baguette, de la cape
  et du chapeau, icône.
- Captures : mage équipé (et son portrait), recette à l'atelier, briques en vol, charge flottante, tout objet figé en
  l'air, tireur avec une pièce du mage.
- Le dossier du rapport Ctrl+F12 (`work\Castle Story\BepInEx\rapports\<date>`), `csr_debug\mage-partie1.log`,
  `mage-partie2.log`.
- Nombre de Bricktrons avant et après (étape 15).

## Lignes attendues pour l'analyse (`work\Castle Story\BepInEx\LogOutput.log` et copies `csr_debug\mage-partie*.log`)

### `Patch OK : mage bâtisseur (…)` : 28 attendues
`recette du kit, n° 101` ; `métier d'ouvrier (type)` ; `métier d'ouvrier (emploi)` ; `animations d'ouvrier` ;
`équipement de la baguette` ; `rangement de la baguette` ; `métier recalculé à chaque changement d'équipement` ;
`kit d'artificier inchangé` ; `icône du mage` ; `lévitation des matériaux` ; `pas de démolition de plan` ;
`refus DigGoal`, `refus LandscapeGoal`, `refus TreeGoal`, `refus NatureHarvestGoal`, `refus BuildStairsGoal` ;
`refus CleanUpGoal (Specialise)`, `refus LitterGoal (Specialise)`, `refus TransformGoal (Specialise)`,
`refus RepairGoal (Specialise)` ; `visuels éteints au changement de scène` ; `charge qui flotte, Portage.MainsVides`.
Plus les trois patchs du râtelier mélangé (`RatelierMage.cs`) : `râtelier mélangé : kit de mage complet ou kit sans
pièce de mage`, `… : kit complet sans pièce de mage isolée`, `… : un ouvrier reprend une pièce de mage`, puis `râtelier mélangé : pièces de mage laissées en place par le
regroupement des râteliers`, `râtelier mélangé : pièces de mage hors du kit ordinaire, trousse de Logistique comprise`
et `pièces égarées : relevé et retour au râtelier`.
Aucune ligne `HasWepon` (patch retiré à la relecture). En-tête : `Castle Story Rework - Magique 0.2.0`.

### Lignes `[Mage]` attendues
- Démarrage : `kit : baguette clonée depuis …`, `kit : recette n° 101 reliée aux 3 recettes C# (kit).`,
  `kit : recette n° 101 publiée (coût : …).`
- Jeu : `s'équipe de la baguette : mage bâtisseur.`, `a rangé sa baguette : ouvrier.`, `fait voler n × …`,
  `: … : va chercher à pied.`, `: … : laisse le chantier.`, `: aucune source à portée pour … : chantier refusé au choix du travail.`,
  `sort interrompu (chantier annulé | chantier annulé ou plein | ordre du joueur ou travail changé) : charge gardée par …`,
  `bilan : …`. Éventuellement `kit : fabrique recréée, n pièce(s) du kit refaite(s).`
- Étape 19 : avertissement `kit : coût réglé à 1 cristal purifié, 0 planche, 0 tissu … 2 planche(s) ajoutée(s).`
- Étape 20 : `recette n° 101 non publiée : Actif = false.`

### Interdits
- `Mage bâtisseur : patch … échoué`, `Mage bâtisseur : SceneManager.sceneLoaded`, `Mage bâtisseur : Portage.MainsVides`.
- `[Mage] kit : clonage impossible.`, `[Mage] kit : <exception>`, `[Mage] tables des recettes :`,
  `[Mage] table des recettes : forme inconnue`, `[Mage] publication de la recette :`, `(valeur … : à vérifier)`.
- `[Mage] Tick :`, `[Mage] sort : … : travail du jeu.`, `[Mage] GetWorkNode :`, `[Mage] visuel du vol :`,
  `[Mage] charge :`, `[Mage] recensement :`, `[Mage] changement de scène :`, `[Mage] apparence de …`.
- Partout : `Exception`, `NullReference`, `[Error` liés à `[Mage]`, `Csr` (Baguette, Cape, Chapeau), `Toolbag`,
  `Occupation`, `BuildGoal`.

### Freezes
- `CastleStoryRework_freezes.csv`, session du jour : nombre de `FREEZE`, part de 1 s ou plus, et surtout aucun gel
  régulier pendant les sorts. Comparer aux parties du 13/12 : 90 freezes en 60 min, moyenne 432 ms.

## Récapitulatif à cocher

| # | Critère | Étape | OK / Échec / Non vérifiable | Heure, remarque |
|---|---|---|---|---|
| 1 | 22 `Patch OK : mage bâtisseur`, ligne « visuels éteints au changement de scène », pas de `HasWepon`, kit et recette n° 101 publiés, sans exception | 1 | | |
| 2 | Recette « Kit de mage bâtisseur » à l'atelier de magie (icône, nom, info), coût 2 cristaux purifiés + 1 planche + 1 tissu, 3 pièces | 2 | | |
| 3 | Kit rangé au râtelier, pièces visibles | 3 | | |
| 4 | Équipement au râtelier : baguette, cape, chapeau, sans sacoche, icône du mage, reste ouvrier | 4 | | |
| 5 | Briques qui quittent la palette, volent en arc avec lucioles, bloc construit à l'arrivée, sans retour à la palette | 5 | | |
| 6 | Mage immobile tant que les blocs sont à 6 cases ou moins | 5 | | |
| 7 | Mur de 20 blocs : mage en moins de la moitié du temps d'un ouvrier | 6 | | |
| 8a | Palette à plus de 14 cases : à pied, charge qui flotte, mains vides, ligne `va chercher à pied` | 7 | | |
| 8b | Bloc à plus de 6 cases : briques amenées au mage puis posées à pied | 7.3 | | |
| 8c | `HorsPortee = 1` sans stockage à portée : chantier non pris, pas d'aller-retour, un ouvrier le prend, une ligne `chantier refusé au choix du travail` | 8 | | |
| 9 | Brouette garée = source ; brouette poussée jamais | 9 | | |
| 10 | `Specialise` : ni abattre, ni creuser, ni ranger, ni démolir (atelier et brouette : à noter seulement) | 10 | | |
| 11 | Plan annulé pendant un vol : objets volants éteints sur place, rien de perdu ni de doublé, `sort interrompu` | 11 | | |
| 12a | Ordre du joueur pendant un vol : objets volants éteints sur place, charge gardée, `sort interrompu (ordre du joueur…)` | 12 | | |
| 12b | Mage tué avec une charge : elle tombe, la charge flottante disparaît | 12 | | |
| 13a | Kit d'artificier inchangé | 13 | | |
| 13b | Arbalétrier ou artificier avec une pièce du mage : garde son métier | 13 | | |
| 14 | Kit rangé : redevient ouvrier normal | 14 | | |
| 15 | Même nombre de Bricktrons après 50 blocs | 15 | | |
| 16 | `PorteePose = 0`, `Lucioles = 0`, `Lumiere = false` : effets immédiats conformes | 16 | | |
| 17a | Son du sort au lancement, au plus toutes les 3 s ; jamais `Bricktron_Spawn` (même saisi) | 5, 16 | | |
| 17b | `Son de pose` vide par défaut ; essai `Bricktron_Places_Block` | 16 | | |
| 17c | Son préféré : Alchemist_Attack_Prepare / Warlock_Shoot_Prepare / Artificier_Shoot | 16 | | |
| 18 | Sauvegarde pendant un vol : kit et charge conservés, charge posée après chargement | 17 | | |
| 19 | Retour au menu puis autre partie : kit fabricable, aucune charge flottant dans le vide | 18 | | |
| 20 | Coût 1 + 0 + 0 : 2 planches ajoutées, avertissement dans le journal | 19 | | |
| 21 | `Actif = false` : marche tout de suite ; au relancement, recette absente, sauvegarde chargée | 20 | | |
| 22 | Multijoueur : invité voit mage, charge flottante, blocs ; arc, lumière et son chez l'hôte seulement | 21 | | |
| 23 | Bilan `[Mage] bilan :` cohérent (posés par lévitation / amenés puis posés à pied / à pied / interrompus) | 22 | | |
| 24 | Râtelier mélangé : kit de mage entier, chapeau isolé repris par clic droit, pièces du mage jamais regroupées, pièce au sol rendue au râtelier | 23 | | |

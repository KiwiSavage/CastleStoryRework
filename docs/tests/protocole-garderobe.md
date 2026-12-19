# Protocole de test : Garde-robe (Garderobe 0.1.0)

Ce protocole vérifie la V1 du plugin Garderobe : des points gagnés en jouant, six paliers à débloquer, et des chapeaux,
teintes, sacs et prénoms posés sur ses Bricktrons depuis la roue du jeu. Les références sont la fiche
`docs/design/personnalisation-bricktrons.md` (critères d'acceptation 1 à 19), les choix du codage en fin de
`docs/QUESTIONS.md` (section « Garderobe 0.1.0 ») et l'entrée de `docs/CHANGELOG.md`, avec son paragraphe « Relecture ».
Le code est dans `mods/Garderobe/` :
- `Sources.cs` : gains de points (blocs, ressources, aube, vague) ;
- `Points.cs` : total, paliers, fichier de points, remise à zéro ;
- `GarderobeRoue.cs` : sous-menu « Garde-robe » de la roue ;
- `Apparence.cs`, `Catalogue.cs` : chapeaux, teintes, sacs, prénoms ;
- `Compagnon.cs` : apparences d'une partie dans `csr_garderobe.json` ;
- `Bandeau.cs` : messages en haut de l'écran.

## État avant la partie (vérifié le 2026-12-18)

- `dotnet build mods\Garderobe\CastleStoryRework.Garderobe.csproj -c Release -nologo` : **réussi, 0 avertissement,
  0 erreur**.
- Les DLL **Garderobe** et **AI** 0.41.2 de `work\Castle Story\BepInEx\plugins\` sont identiques, octet par octet, à
  celles de `bin\Release\` (même MD5). **Rien à copier.** Diag 0.14.1 est installé : il écrit
  `CastleStoryRework_freezes.csv`.
- Le plugin n'a **jamais été lancé** : pas de `fr.kiwisavage.castlestoryrework.garderobe.cfg`, pas de fichier de points dans
  `BepInEx\config`. Le premier lancement crée le `.cfg` avec les valeurs par défaut.
- Modèles d'Halloween 2016 présents dans `Info\Lua\Mods\halloween2016` (10 dossiers de chapeaux) et `Info\Name.csv`
  présent (environ 225 prénoms « Intégré »).
- BepInEx **écrase** `LogOutput.log` à chaque lancement, et ses lignes n'ont pas d'heure. Avant chaque relancement,
  **copier** `LogOutput.log` vers `BepInEx\csr_debug\garderobe-partie1.log`, puis `garderobe-partie2.log`, etc.
- Les sauvegardes sont dans `work\Castle Story\Info\Saves\<nom>\`.

### Ce qui n'est pas un échec (limites connues de la V1)
- **Pas de garde-robe** pour les hallebardiers, arbalétriers, alchimistes et artificiers : le jeu n'a de menu « sur
  soi-même » que pour l'ouvrier, le chevalier et l'archer.
- La roue **se ferme après chaque clic** : il faut la rouvrir pour enchaîner.
- Sur un **chevalier** ou un **archer**, le chapeau de la garde-robe est **toujours caché** : le casque ou la casquette
  du métier passe avant. Le sac peut aussi être caché par le carquois.
- Le sac **reste visible** pendant un portage de ressources.
- Le bouton **« Débloquer »** n'apparaît (ou n'est actif) **que si** le palier suivant est abordable. La fiche prévoyait
  un bouton grisé avec « Il manque N points » : ce texte n'apparaît pas dans la roue en V1.
- **Citrouille, œil géant, tête d'extraterrestre** : la tête du Bricktron n'est pas repliée. Il est possible que la tête
  dépasse du modèle. C'est à noter, mais ce n'est pas un échec.
- **Multijoueur** : chacun ne voit que ses propres apparences (aucun message réseau en V1). `Petits bonus` et
  `Voir les apparences des autres joueurs` de la fiche n'existent pas encore.
- Le **prénom** ne s'affiche que dans le titre de la roue et dans le bandeau, pas dans l'infobulle de survol.

## Préparation

1. **Reprise de l'ancien fichier de points** (à faire **avant le premier lancement**, jeu fermé) : créer
   `work\Castle Story\BepInEx\config\fr.kiwisavage.castlestoryrework.garderobe.points.json` avec ce contenu :
   ```
   {"v":1,"total":7,"paliers":0}
   ```
   Au lancement, le plugin doit le renommer en `castlestoryrework.garderobe.points.json` et reprendre 7 points.
2. Lancer `work\Castle Story` et **noter l'heure du PC**. Ensuite, noter l'heure de chaque problème.
3. Au menu principal, ouvrir F1, section **Garde-robe**. Les **19 réglages** doivent y être : `Activer`,
   `PointsParBloc`, `RessourcesParPoint`, `PointsParVague`, `PointsParJour`, `PlafondBlocs`, `PlafondRessources`,
   `PointsBacASable`, `PrixPalier1` à `PrixPalier6`, `BandeauGains`, `ApparencesAuHasard`, `JournalDetaille`,
   `RemettreAZero`, `ToutDebloquer`. Pour tester vite, mettre :
   - `JournalDetaille = true` : chaque gain est écrit au journal ;
   - `PrixPalier1 = 10`, `PrixPalier2 = 20` (les autres par défaut) : les deux premiers paliers se débloquent vite ;
   - `PlafondBlocs = 5` : le plafond se vérifie en 5 blocs ;
   - le reste par défaut (`Activer = true`, `ToutDebloquer = false`, `PointsBacASable = false`, `BandeauGains = true`).
4. Prévoir des captures (Impr. écran ou F12 Steam), surtout des chapeaux vus de près. Compter **1 h 30 à 2 h**.
   Les étapes 2 à 6 et 9 sont prioritaires.

## Étapes

### 1. Démarrage du jeu (2 min) : critère 1
1. Arriver au menu principal.
- **À voir** : aucune fenêtre d'erreur ; la section « Garde-robe » dans F1 ; le fichier
  `config\castlestoryrework.garderobe.points.json` existe et l'ancien fichier de points (ancien préfixe de GUID) a disparu.
- **Journal attendu** :
  - `Loading [Castle Story Rework - Garderobe 0.1.0]`, puis l'en-tête `=== Castle Story Rework - Garderobe 0.1.0 | jeu v1.8.8 | …` ;
  - `[Garde-robe] fichier de points repris de fr.kiwisavage.castlestoryrework.garderobe.points.json.` ;
  - `[Garde-robe] Points chargés : 7 (déblocages : aucun).` ;
  - `Superpositions [Garderobe] : 7 bloc(s) dans 5 fichier(s), 0 fichier(s) ajouté(s).` ;
  - **six** lignes `Patch OK` :
    - `Patch OK : Garderobe.Sources (Blueprint.OnReceivedNewItem : distinguer construction et pose instantanée)` ;
    - `Patch OK : Garderobe.Sources (Blueprint.MorphToObject : points des blocs posés)` ;
    - `Patch OK : Garderobe.Sources (CompoundRecepteur.AddRessource : points des ressources déposées)` ;
    - `Patch OK : Garderobe.Sources (Project.RegisterClass : CsrGarderobeVague, points des vagues)` ;
    - `Patch OK : PieContenu.GetButtonData (textes de la garde-robe dans la roue)` ;
    - `Patch OK : Garderobe.Compagnon (Asset_Map.Disk_WritePlants / Disk_ReadPlants : apparences dans csr_garderobe.json)` ;
  - après le chargement des fichiers du jeu : `Patch Lua OK [Garderobe] : …PieMenu_Menus.txt (3/3 bloc(s))`,
    `…PieMenu_Buttons.txt (1/1 bloc(s))`, et une ligne pour chaque `language.csv` (anglais et français) ;
  - `[Garde-robe] roue : 8 boutons et 4 conditions enregistrés ; … commandes, … conditions.`
- **Échec** : une de ces lignes absente, ou `… patch … échoué`, `Superpositions : enregistrement échoué`,
  `Patch Lua ÉCHEC [Garderobe]`, `[Garde-robe] roue : … introuvable`, `roue : enregistrement des boutons échoué`,
  `fichier de points illisible`, `fichier de points inaccessible`.

### 2. Partie A, bac à sable : la roue (10 min) : critères 7 et 14, **priorité**
1. Lancer un **bac à sable** neuf, avec au moins 4 ouvriers. Attendre 20 s.
- **Journal attendu** : `[Garde-robe] niveau prêt (mode « sandbox ») : bac à sable, pas de points (PointsBacASable).`
2. Sélectionner **un seul ouvrier**, puis maintenir le clic droit **sur lui**.
- **À voir** : un bouton **« Garde-robe »** à la place de la première case vide de la roue. Sa bulle dit
  « Habiller ce Bricktron. Points : 7. Prochain palier : 10 points. » Au survol, le sous-menu montre **8 boutons**
  (7 si « Débloquer » est caché : avec 7 points, le palier 1 à 10 n'est pas abordable).
- **Journal attendu** : `[Garde-robe] roue : sous-menu « Garde-robe » proposé (première ouverture).`
3. Survoler chaque bouton. Les titres doivent être lisibles, sans clé brute du type `##gamemenu_csr_…` :
   « Chapeau précédent : … (verrouillé, palier 5) », « Chapeau suivant : Chapeau de cowboy (verrouillé, palier 3) »,
   « Teinte du chapeau : Rouge (verrouillé, palier 1) », « Sac ou écharpe : Sac à dos (verrouillé, palier 2) »,
   « Prénom (verrouillé, palier 1) », « Appliquer à tous », « Tout retirer ».
4. Cliquer **Chapeau suivant**. Le bandeau en haut de l'écran affiche « Chapeau de cowboy : verrouillé, 500 points ».
   Rien n'est posé sur le Bricktron. Faire de même avec Teinte (« Teintes : verrouillé, 10 points ») et Sac.
5. Recommencer les étapes 2 et 3 avec **un chevalier seul**, puis **un archer seul**.
6. **Cas négatifs** : sélectionner **deux** Bricktrons et ouvrir la roue sur l'un d'eux ; ouvrir la roue sur un
   **Bricktron d'une autre faction**, ou sur un Corruptron s'il y en a un.
- **Échec** : pas de bouton sur l'ouvrier, le chevalier ou l'archer seul ; un bouton « Garde-robe » avec une sélection
  multiple ou sur un Bricktron adverse ; une case vide qui disparaît ou décale les autres boutons ; un objet verrouillé
  posé.
7. **Langue** : dans les options du jeu, passer en **anglais**, sans relancer. Rouvrir la roue sur l'ouvrier.
- **À voir** : « Wardrobe », « Next hat: Cowboy hat (locked, tier 3) », « Dress this Bricktron. Points: 7. … ». Le
  bandeau suit aussi (« Cowboy hat: locked, 500 points »). Revenir en **français** : « Garde-robe » revient sans relancer.
- **Échec** : un mélange des deux langues, ou une clé `##…` à l'écran.

### 3. Partie A : chapeaux, teintes, sacs, prénoms (20 min) : critères 9 et 10, **priorité**
1. Dans F1, mettre `ToutDebloquer = true`. Le total de points ne doit pas changer.
2. Sur un ouvrier seul, cliquer **Chapeau suivant** 10 fois, en rouvrant la roue chaque fois, et regarder chaque
   chapeau de près, de face et de profil, à l'arrêt puis en marche :
   - palier 3 : chapeau de cowboy, chapeau de pirate, chapeau de sorcière, perruque de clown ;
   - palier 4 : coiffe de vampire, tête de Frankenstein, tête de loup-garou ;
   - palier 5 : citrouille, œil géant, tête d'extraterrestre (tête non repliée, voir les limites).
   Le 11e clic revient à « Sans chapeau ». « Chapeau précédent » parcourt la liste dans l'autre sens.
- **À voir** : chaque chapeau est **posé sur la tête** : ni flottant, ni enfoncé dans le visage, ni tourné de travers.
  Il suit la tête quand le Bricktron marche, travaille ou saute. Il a ses couleurs et sa texture, pas un aplat blanc,
  gris ou rose.
- **Journal attendu** : à la première pose de chaque chapeau, `[Garde-robe] chapeau chargé : <nom> (N sommets).` ;
  avec `JournalDetaille`, une ligne `[Garde-robe] Bricktron, bâtisseur : chapeau : <nom>, sac : aucun.` par clic.
- **Échec** : chapeau mal placé (noter lequel et prendre une capture) ; `[Garde-robe] chapeau « … » retiré du
  catalogue` ; `shader « Shader Forge/… » introuvable : matériau de secours` ; bandeau « modèle introuvable » ; un
  gel visible à la pose d'un chapeau (noter l'heure : le premier chargement d'un modèle peut prendre un instant, mais
  pas les suivants).
3. Avec un chapeau posé, cliquer **Teinte suivante** plusieurs fois.
- **À voir** : 12 couleurs puis « Couleur d'origine » (rouge, orange, jaune, vert, cyan, bleu, rose, gris, blanc,
  noir, brun, violet). Le chapeau change de couleur à chaque clic.
4. Cliquer **Sac suivant** : sac à dos, bourse, besace, sac, écharpe, puis « Sans sac ».
- **À voir** : chaque sac est accroché au dos ou à la ceinture, sans flotter.
- **Journal attendu** : `[Garde-robe] accessoire chargé : <nom> (emplacement <Back|…>).` à la première pose.
5. Cliquer **Prénom** plusieurs fois. Le bandeau affiche « Prénom : <prénom> », et le titre du bouton « Garde-robe »
   devient « Garde-robe : <prénom>, bâtisseur ».
- **Journal attendu** : `[Garde-robe] N prénoms lus dans Info/Name.csv.`, avec N proche de 225.
6. **Le métier passe avant** : poser un chapeau de cowboy sur un ouvrier, puis l'équiper en **chevalier** comme
   d'habitude.
- **À voir** : le chapeau disparaît dès que le casque est sur la tête, et revient quand le Bricktron redevient ouvrier.
7. **Rien ne change pour l'IA** : laisser 3 ou 4 ouvriers habillés travailler 5 min (construire, couper, miner).
- **À voir** : ils travaillent comme les autres ; le râtelier ne leur retire rien ; aucun changement de métier.
- **Échec** : un Bricktron habillé qui reste bloqué, change de métier ou refuse un outil ;
  `[Garde-robe] apparence non construite` ; toute exception liée à `Labor`, `Toolbag` ou `GripSocket`.
8. **Tout retirer** : le chapeau, le sac et le prénom disparaissent ; le bandeau affiche « Apparence retirée ».

### 4. Partie A : « Appliquer à tous » (5 min)
1. Habiller un ouvrier (chapeau de pirate, teinte rouge, sac à dos). Laisser au moins un autre ouvrier sans rien, un
   autre ouvrier avec un autre chapeau, et un chevalier sans rien.
2. Sur l'ouvrier habillé, cliquer **Appliquer à tous**.
- **À voir** : le bandeau « Apparence copiée sur N bâtisseur(s) » ; les ouvriers sans rien reçoivent le même chapeau,
  la même teinte et le même sac, mais pas le prénom ; l'ouvrier qui avait déjà un chapeau le garde ; le **chevalier**
  ne reçoit rien.
- **Journal attendu** : `[Garde-robe] « Appliquer à tous » : apparence copiée sur N Bricktron(s).`
3. Sur un ouvrier sans rien, cliquer **Appliquer à tous** : le bandeau dit « Ce Bricktron n'a rien à copier ».

### 5. Partie A : gains en bac à sable (10 min) : relecture
1. `PointsBacASable = false` (défaut). Faire construire 5 blocs par les ouvriers.
- **À voir** : aucun bandeau « +… points ». **Journal** : aucune ligne `[Garde-robe] +…`.
2. Mettre `PointsBacASable = true`, **sortir au menu puis relancer un bac à sable** (le mode est lu au chargement).
- **Journal attendu** : `[Garde-robe] niveau prêt (mode « sandbox ») : points comptés après 20 s.`
3. Si le bac à sable propose la **construction instantanée**, poser 5 blocs ainsi : **aucun point**. Puis faire
   construire 5 blocs **par les ouvriers** : **+1 point par bloc** (`[Garde-robe] +1 (blocs posés) : total …`).
- **Échec** : des points pour une pose instantanée ; aucun point pour une vraie construction.
4. Remettre `PointsBacASable = false`.

### 6. Partie B, Invasion : gains et paliers (40 min) : critères 3, 4, 5 et 8, **priorité**
1. Dans F1, remettre `ToutDebloquer = false`. Lancer une **Invasion** neuve. Attendre 20 s.
- **Journal attendu** : `[Garde-robe] niveau prêt (mode « invasion ») : points comptés après 20 s.` et
  `Patch Lua OK [Garderobe] : Info/Lua/Gamemodes/invasion/invasion.lua (1/1 bloc(s))`.
2. **Blocs** : faire construire 3 blocs.
- **À voir** : le bandeau « +3 points : blocs posés » (ou plusieurs bandeaux, **au plus un toutes les 10 s**) ; la
  bulle du bouton « Garde-robe » donne le nouveau total.
- **Journal attendu** : `[Garde-robe] +1 (blocs posés) : total 8.`, puis 9, puis 10, et
  `[Garde-robe] Palier 1 abordable (10 points, total 10).`, avec le bandeau « Nouvel objet abordable : Prénoms et teintes ».
3. **Débloquer** : ouvrir la garde-robe. Le bouton « Débloquer le palier 1 (10 points) » est maintenant visible.
   Cliquer dessus.
- **À voir** : le bandeau « Palier 1 débloqué ! » ; le total baisse de 10 ; « Teinte » et « Prénom » ne sont plus
  verrouillés ; le bouton « Débloquer » disparaît (le palier 2 coûte 20).
- **Journal attendu** : `[Garde-robe] Palier 1 débloqué (10 points) : reste 0.`
4. **Plafond** (`PlafondBlocs = 5`) : faire construire 6 ou 7 autres blocs le même jour.
- **À voir** : les points s'arrêtent à +5 blocs pour la journée (2 + 3 déjà comptés ici : noter les nombres).
- **Échec** : plus de 5 points de blocs dans la même journée.
5. **Même bloc, même jour** (si le plafond n'est pas atteint, sinon le faire après l'aube) : faire démolir un bloc
   construit, puis le faire reconstruire **au même endroit**. **Aucun point** pour le second.
6. **Ressources** : laisser les ouvriers couper du bois et le déposer au stock.
- **Journal attendu** : `[Garde-robe] +1 (ressources récoltées) : total …` toutes les **5 unités** déposées.
- **Échec** : un point par unité, ou aucun point après 10 unités déposées.
7. **Aube** : attendre la fin de la première nuit.
- **Journal attendu** : `[Garde-robe] +10 (jour survécu) : total …` au lever du jour ; ensuite, les blocs rapportent à
  nouveau (plafond remis à zéro).
8. **Vague** : repousser la première vague de Corruptrons. **Noter l'heure** de la disparition du dernier Corruptron.
- **À voir** : environ **2 s** après la fin de la vague, le bandeau « +25 points : vague repoussée ».
- **Journal attendu** : `[Garde-robe] +25 (vague repoussée) : total …`. S'il y a plusieurs raids dans la vague, noter
  le nombre de lignes (une seule est attendue).
9. Avec 20 points ou plus, débloquer le **palier 2** et poser un sac.
- **Journal attendu** : `[Garde-robe] Palier 2 débloqué (20 points) : reste …`.

### 7. Partie B : Bricktron habillé qui meurt (10 min) : relecture, **priorité**
1. Poser une teinte et un sac sur un ouvrier (avec un chapeau, si `ToutDebloquer` est remis à `true` pour l'occasion).
   L'envoyer face aux Corruptrons pendant une vague, ou le faire tomber dans le vide, jusqu'à sa mort.
- **À voir** : le sac et le chapeau disparaissent avec lui ; rien ne reste au sol ou en l'air.
2. Recruter **un ou deux nouveaux Bricktrons** au cristal.
- **À voir** : ils arrivent **sans** chapeau ni sac (le jeu réutilise les Bricktrons morts : aucun ne doit hériter de
  la tenue).
- **Échec** : un nouveau Bricktron qui porte la tenue du mort ; un chapeau qui flotte là où il est mort ;
  `[Garde-robe] libération d'un Bricktron : …`.

### 8. Partie B : sauvegarde et rechargement (10 min) : critère 12
1. Avoir 3 Bricktrons habillés de façons différentes, dont un avec un prénom. Les arrêter (tenir la position) et
   **noter qui porte quoi** (capture).
2. Sauvegarder.
- **Journal attendu** : `[Garde-robe] Apparences sauvegardées : 3 Bricktron(s).` Le fichier `csr_garderobe.json`
  apparaît dans `Info\Saves\<nom de la sauvegarde>\`.
3. Retourner au menu, puis recharger cette sauvegarde.
- **À voir** : environ 3 s après le chargement, les tenues reviennent sur **les mêmes** Bricktrons, prénoms compris
  (titre de la roue).
- **Journal attendu** : `[Garde-robe] csr_garderobe.json lu : 3 apparence(s) à remettre.`, puis
  `[Garde-robe] Apparences rechargées : 3 (non retrouvés : 0).`
- **Échec** : M > 0 dans un cas simple ; une tenue sur le mauvais Bricktron ;
  `[Garde-robe] lecture des apparences` / `attribution des apparences` / `sauvegarde des apparences`.
4. **Quitter pendant une vague** : attendre le début d'une vague, puis retourner au menu **avant** qu'elle soit
   repoussée.
- **Journal** : **aucune** ligne `+25 (vague repoussée)` au moment de la sortie.

### 9. Redémarrage : persistance des points (5 min) : critère 6, **priorité**
1. Noter le total (bulle du bouton « Garde-robe ») et les paliers débloqués. Quitter le jeu **par le menu**.
2. Ouvrir `BepInEx\config\castlestoryrework.garderobe.points.json` : `total` et `paliers` doivent correspondre.
3. Copier `LogOutput.log` vers `csr_debug\garderobe-partie1.log`, puis relancer le jeu.
- **Journal attendu** : `[Garde-robe] Points chargés : <total noté> (déblocages : paliers 1..2).` ; **pas** de ligne
  `fichier de points repris de …`.
4. Lancer une **autre** partie (Invasion ou bac à sable) : la teinte et le sac restent débloqués.

### 10. Remise à zéro (5 min) : critère 18
1. Avoir au moins un Bricktron avec une teinte et un sac, `ToutDebloquer = false`.
2. Dans F1, cocher `RemettreAZero` **une fois**.
- **À voir** : la case se **décoche seule** ; le bandeau « Cliquer encore pour confirmer la remise à zéro ».
- **Journal attendu** : `[Garde-robe] Remise à zéro demandée : cocher encore dans les 10 s pour confirmer.`
3. Attendre **plus de 10 s**, cocher à nouveau : c'est une **nouvelle demande**, rien n'est effacé.
4. Cocher **deux fois en moins de 10 s**.
- **À voir** : le bandeau « Points et paliers remis à zéro. » ; la teinte et le sac disparaissent du Bricktron ; la
  bulle du bouton affiche 0 point.
- **Journal attendu** : `[Garde-robe] Remise à zéro : points et déblocages effacés sur cette machine.`, puis
  `[Garde-robe] objets reverrouillés retirés de N Bricktron(s).` ; dans le fichier, `"total": 0` et `"paliers": 0`.

### 11. Réglage à la valeur d'origine : `Activer = false` (5 min) : critère 2
1. En partie, avec des Bricktrons habillés, mettre `Activer = false` dans F1.
- **À voir** : tous les chapeaux et sacs disparaissent **tout de suite** ; la roue sur un ouvrier seul n'a **plus** de
  bouton « Garde-robe » (case vide comme dans le jeu d'origine) ; plus aucun gain (construire 3 blocs : rien).
- **Journal** : aucune ligne `[Garde-robe] +…` pendant cette phase.
2. Remettre `Activer = true`.
- **À voir** : en moins d'une seconde, les tenues reviennent ; le bouton revient dans la roue.
3. **Facultatif, sans le plugin** (critères 2 et 13) : jeu fermé, déplacer `CastleStoryRework.Garderobe.dll` hors de
   `plugins`, relancer et charger la sauvegarde de l'étape 8.
- **À voir** : la partie se charge normalement, sans message « non pris en charge » ; aucun bouton « Garde-robe ».
  Remettre la DLL ensuite.

### 12. Beaucoup de Bricktrons : freezes (15 min) : critère 19
1. Bac à sable avec **30 à 50 Bricktrons**, `ToutDebloquer = true`. Habiller un ouvrier, puis **Appliquer à tous**
   (et faire de même pour les chevaliers, si possible).
2. Les faire travailler **5 min**, caméra sur eux. **Noter l'heure.**
3. Mettre `Activer = false`, puis jouer encore **5 min** dans les mêmes conditions. **Noter l'heure.**
- **À voir** : aucune baisse d'images perceptible entre les deux phases ; aucun petit gel régulier **toutes les 5 s**
  (recensement des Bricktrons).
- **Échec** : un gel régulier, ou des images nettement plus lentes avec les tenues.

### 13. Fin
1. Sauvegarder, appuyer sur **Ctrl+F12** (rapport de bug), puis quitter **par le menu**. Copier `LogOutput.log` vers
   `csr_debug\garderobe-partieN.log`.

## À me rapporter
- Pour chaque étape : OK, problème ou non fait, avec l'**heure approximative**.
- Étape 3 : **une capture par chapeau** (de profil), en signalant ceux qui flottent, s'enfoncent ou sont tournés ; dire
  si la tête dépasse de la citrouille, de l'œil ou de la tête d'extraterrestre ; une capture d'un sac et de l'écharpe.
- Étape 6 : les totaux notés à chaque étape, l'heure de fin de la vague et celle du bandeau « +25 ».
- Étape 7 : ce qui reste (ou non) après la mort, et l'apparence des recrues.
- Étape 8 : qui portait quoi avant et après le rechargement.
- Étape 12 : le nombre de Bricktrons, les heures des deux phases, l'impression de fluidité.
- Tes impressions :
  - le rythme des gains et les prix par défaut (100 / 250 / 500 / 1000 / 2000 / 3000) te semblent-ils bons ?
  - le bandeau gêne-t-il ?
  - les teintes sont-elles lisibles ?
  - les chapeaux brouillent-ils la lecture des métiers ?
- Les fichiers :
  - le dossier du rapport Ctrl+F12 (`work\Castle Story\BepInEx\rapports\<date>`) ;
  - les copies `csr_debug\garderobe-partie*.log` ;
  - `config\castlestoryrework.garderobe.points.json` ;
  - le `csr_garderobe.json` de la sauvegarde de l'étape 8.

## Lignes attendues pour l'analyse (`LogOutput.log` et copies `csr_debug\garderobe-partie*.log`)

### Démarrage du jeu
- `Loading [Castle Story Rework - Garderobe 0.1.0]`, en-tête `=== Castle Story Rework - Garderobe 0.1.0 | …`.
- `[Garde-robe] fichier de points repris de fr.kiwisavage.castlestoryrework.garderobe.points.json.` (premier lancement seulement).
- `[Garde-robe] Points chargés : N (déblocages : aucun | palier 1 | paliers 1..k).`
- `Superpositions [Garderobe] : 7 bloc(s) dans 5 fichier(s), 0 fichier(s) ajouté(s).`
- Six `Patch OK` : `Garderobe.Sources` ×4 (`Blueprint.OnReceivedNewItem`, `Blueprint.MorphToObject`,
  `CompoundRecepteur.AddRessource`, `Project.RegisterClass`), `PieContenu.GetButtonData`, `Garderobe.Compagnon`.
- `Patch Lua OK [Garderobe]` : `PieMenu_Menus.txt` (3/3), `PieMenu_Buttons.txt` (1/1), deux `language.csv` (1/1) ;
  `invasion.lua` (1/1) au lancement d'une Invasion.
- `[Garde-robe] roue : 8 boutons et 4 conditions enregistrés ; …`

### En jeu
- `[Garde-robe] niveau prêt (mode « … ») : …` à chaque partie.
- `[Garde-robe] roue : sous-menu « Garde-robe » proposé (première ouverture).`
- `[Garde-robe] +N (blocs posés | ressources récoltées | vague repoussée | jour survécu) : total T.` (avec `JournalDetaille`).
- `[Garde-robe] Palier p abordable (…)`, `[Garde-robe] Palier p débloqué (… points) : reste …`.
- `[Garde-robe] chapeau chargé : …`, `[Garde-robe] accessoire chargé : … (emplacement …)`, `[Garde-robe] N prénoms lus …`.
- `[Garde-robe] « Appliquer à tous » : apparence copiée sur N Bricktron(s).`
- `[Garde-robe] Apparences sauvegardées : N Bricktron(s).`, `[Garde-robe] csr_garderobe.json lu : N …`,
  `[Garde-robe] Apparences rechargées : N (non retrouvés : M).`
- `[Garde-robe] Remise à zéro demandée …`, `[Garde-robe] Remise à zéro : …`, `[Garde-robe] objets reverrouillés retirés de N Bricktron(s).`

### Interdits
- `Garderobe.Sources : patch … échoué`, `Garderobe.Compagnon : patch de sauvegarde échoué`,
  `[Garde-robe] roue : patch PieContenu.GetButtonData échoué`, `Garderobe : patchs … échoués`,
  `Superpositions : enregistrement échoué`, `Patch Lua ÉCHEC [Garderobe]`.
- `[Garde-robe] roue : … introuvable`, `roue : enregistrement des boutons échoué`, `roue : bouton n°…`,
  `roue : texte d'un bouton`.
- `[Garde-robe] point de bloc :`, `point de ressource :`, `point de vague :`, `CsrGarderobeVague non publiée`.
- `[Garde-robe] apparence non construite`, `… retiré du catalogue`, `shader … introuvable`, `casque du jeu illisible`,
  `prénoms illisibles`, `libération d'un Bricktron :`.
- `[Garde-robe] sauvegarde des apparences`, `lecture des apparences`, `attribution des apparences`.
- `[Garde-robe] points non écrits`, `fichier de points illisible`, `fichier de points inaccessible`.
- Erreur Lua dans `invasion.lua` (`CsrGarderobeVague`), `Exception` ou `NullReference` liés à `Labor`, `Toolbag`,
  `GripSocket`, `Blueprint`, `CompoundRecepteur`, `PieContenu` ou `Asset_Map`.
- Une ligne `+25 (vague repoussée)` juste au retour au menu.

### Freezes
- `CastleStoryRework_freezes.csv` : comparer les deux phases de l'étape 12 (tenues actives, puis `Activer = false`), et
  chercher un gel qui revient toutes les 5 s. Les gels isolés à la **première** pose d'un chapeau (chargement du
  modèle, étape 3) sont à relever avec leur durée.

## Récapitulatif à cocher

| # | Critère | Étape | OK / Échec / Non vérifiable | Heure, remarque |
|---|---|---|---|---|
| 1 | 6 `Patch OK`, superpositions 7 blocs / 5 fichiers, `Patch Lua OK`, `Points chargés`, `roue : 8 boutons` | 1, 6 | | |
| 1b | Ancien fichier de points (ancien préfixe de GUID) repris (7 points), nouveau fichier créé dans `config` | 1 | | |
| 2 | `Activer = false` : pas de bouton, tenues cachées, aucun gain ; retour à `true` immédiat | 11 | | |
| 3 | Blocs : +1 par bloc construit, bandeau au plus toutes les 10 s | 6 | | |
| 3b | Bac à sable : rien par défaut ; avec `PointsBacASable`, rien pour la pose instantanée | 5 | | |
| 4 | Même bloc reposé le même jour : un seul point ; plafond respecté jusqu'à l'aube | 6 | | |
| 5 | 5 unités déposées = 1 point ; aube = 10 ; vague = 25, environ 2 s après, rien en quittant la carte | 6, 8 | | |
| 6 | Total et paliers conservés après redémarrage, dans une autre partie | 9 | | |
| 7 | Bouton « Garde-robe » pour l'ouvrier, le chevalier et l'archer seuls ; jamais en sélection multiple ni sur un adverse | 2 | | |
| 8 | Objet verrouillé : prix affiché, rien posé ; « Débloquer » seulement si abordable, palier entier, prix retiré | 2, 6 | | |
| 9 | Chapeaux bien placés (10 modèles) ; caché sous le casque, revient ensuite | 3 | | |
| 10 | Bricktron habillé : travail, outils, métier inchangés ; aucune erreur | 3 | | |
| 11 | Brouillard de guerre | — | | Non vérifiable en solo (ses propres Bricktrons sont toujours visibles) |
| 12 | Sauvegarde et rechargement : tenues et prénoms sur les mêmes Bricktrons, `non retrouvés : 0` | 8 | | |
| 13 | Sauvegarde chargée sans le plugin, sans erreur | 11 | | Facultatif |
| 14 | Anglais « Wardrobe », retour au français sans relancer | 2 | | |
| 15-17 | Multijoueur, petits bonus | — | | Non prévus en V1 |
| 18 | `RemettreAZero` : confirmation, effacement en 10 s, objets retirés | 10 | | |
| 19 | 30 à 50 Bricktrons habillés : pas de baisse d'images ni de gel toutes les 5 s | 12 | | |
| R1 | Bricktron habillé mort : tenue disparue, recrues sans tenue héritée | 7 | | |
| R2 | « Appliquer à tous » : même métier, Bricktrons sans rien, pas le prénom | 4 | | |

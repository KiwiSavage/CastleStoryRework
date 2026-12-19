# Protocole de test : Rival (Rival 0.1.0)

Ce protocole vérifie la V1 du plugin Rival : une Conquête solo contre une couleur Bricktron menée par le plugin. Les
références sont la fiche `docs/design/rival.md` (critères d'acceptation 1 à 10), les choix du codage en fin de
`docs/QUESTIONS.md` (section « Rival 0.1.0 ») et l'entrée de `docs/CHANGELOG.md`, avec son paragraphe « Relecture ».
Le code est dans `mods/Rival/` :
- `Cerveau.cs` : fonctions Lua, journal, messages à l'écran ;
- `RivalBase.cs` : pose et réparation de la base ;
- `Superpositions/remplacements.txt` : le cerveau Lua, dans `conquest/serverside.lua` et `conquest/Raid.lua`.

## État avant la partie (vérifié le 2026-12-16)

- `dotnet build mods\Rival\CastleStoryRework.Rival.csproj -c Release -nologo` : **réussi, 0 avertissement, 0 erreur**.
- Les DLL **Rival** (16/12 21:41) et **AI** 0.41.2 de `work\Castle Story\BepInEx\plugins\` sont identiques, octet par
  octet, à celles de `bin\Release\` (même MD5). **Rien à copier.** Ennemis, Agriculture, Météo, Logistique, Magique,
  Perf et Diag sont aussi installés.
- `fr.kiwisavage.castlestoryrework.rival.cfg` n'existe pas encore. Il sera créé au premier lancement, avec les valeurs par défaut.
- BepInEx **écrase** `LogOutput.log` à chaque lancement du jeu, et ses lignes n'ont pas d'heure. Il vaut mieux enchaîner
  les parties A à E **sans quitter le jeu** (menu, puis nouvelle partie). Avant chaque relancement, **copier**
  `LogOutput.log` vers `BepInEx\csr_debug\rival-partie1.log`, puis `rival-partie2.log`, etc.
- Cartes : nombre de points de départ, lu dans `Info\Maps\*\LuaMarkersCount.json` :
  - **2 points** : **ViperPass**, **Komorebi**, **Apex** (petites), **Helix** (moyenne) ;
  - **5 points** : **TroubledHeaps** (petite) ;
  - **1 point** : **Tortuga** et **Zuma** (petites), **Exile** et **Pineburg** (moyennes).

### Ce qui n'est pas un échec (limites connues de la V1)
- **Pas d'option dans le menu de Conquête** : c'est le réglage F1 `Actif` qui ajoute le Rival à toute nouvelle Conquête solo.
- Les **ouvriers rivaux flânent** autour du cristal : ils ne récoltent pas et ne construisent pas. Le budget est virtuel.
  Le critère 2 de la fiche, « récoltent », est donc reporté à la V2.
- La base apparaît **d'un coup**, en moins d'une seconde. Un bloc réparé **réapparaît** lui aussi d'un coup : aucun
  ouvrier ne vient le poser.
- La porte est une **ouverture de 3 blocs**, sans vraie porte. Les archers ne sont pas postés sur les tours.
- Pas de hallebardiers ni d'artificiers : seulement des chevaliers et des archers.
- Les soldats achetés **apparaissent** près du cristal rival, comme les recrues du jeu.
- La **vision globale** du mode Difficile ne se voit pas de ton côté : seul le Rival voit toute la carte. Aucune ligne de
  journal ne la confirme.

## Préparation

1. Lancer `work\Castle Story` et **noter l'heure du PC**. Ensuite, noter l'heure de chaque problème, et l'heure de
   chaque alerte du Rival.
2. Au menu principal, ouvrir F1, section **Rival**. Les 8 réglages doivent être là. Pour tester vite, mettre :
   - `Actif = true`, `Difficulte = Normal` ;
   - `DelaiPremiereAttaque = 60` (minimum) : première attaque 60 s après la fermeture de l'écran d'intro ;
   - `IntervalleAttaque = 180` : une attaque toutes les 3 min en Normal ;
   - `RevenuRival = 6`, `PartDefense = 40`, `PlafondRival = 25`, `Reparation = true` (valeurs par défaut).
   - Le délai de la première attaque est lu **à la création de la partie**. L'intervalle compte **après l'attaque
     suivante**. Le revenu, la part de défense et le plafond comptent tout de suite.
3. Avec ces réglages, en Normal :
   - le Rival gagne 6 points par minute, soit un soldat toutes les 30 s environ (3 points par soldat) ;
   - il garde 40 % de ses soldats, arrondi au-dessus, et envoie le reste ;
   - la 1re attaque devrait compter 3 ou 4 soldats.
4. Prévoir des captures (Impr. écran ou F12 Steam). Compter **2 h à 2 h 30** pour tout le protocole. Les parties A, B et
   D sont prioritaires.

## Étapes

### 1. Démarrage du jeu (2 min)
1. Arriver au menu principal.
- **À voir** : aucune fenêtre d'erreur ; une section « Rival » dans F1.
- **Journal attendu** :
  - `Loading [Castle Story Rework - Rival 0.1.0]` puis l'en-tête `=== Castle Story Rework - Rival 0.1.0 | jeu v1.8.8 | …` ;
  - `Superpositions [Rival] : 11 bloc(s) dans 2 fichier(s), 0 fichier(s) ajouté(s).` ;
  - `Patch OK : Rival.Cerveau (Project.RegisterClass : CsrRivalReglages, CsrRivalNote, CsrRivalDemarrer, CsrRivalBase…)`.
- **Échec** : l'une de ces lignes absente, ou une ligne parmi les suivantes :
  - `Rival.Cerveau : patch échoué`, `Rival : patch échoué` ;
  - `Superpositions : enregistrement échoué` ;
  - `Rival : fonctions Lua non publiées`.

### 2. Partie A : création du Rival et de sa base (5 min) : critère 1, **priorité**
1. Lancer une **Conquête solo neuve** sur **ViperPass** (ou Komorebi), avec les réglages du menu par défaut. **Ne pas
   fermer** tout de suite l'écran d'intro (le message du début de partie).
- **À voir** :
  - au point de départ opposé, un **cristal d'une autre couleur** que le tien (rouge, si tu n'es pas rouge) ;
  - autour, une **enceinte** de 17 × 17 blocs, 3 blocs de haut, avec des créneaux, et une **ouverture de 3 blocs**
    tournée vers ton cristal ;
  - **deux tours** de 5 blocs aux coins côté ouverture ;
  - une **caserne couverte** de 5 × 5 au fond, avec sa porte vers le cristal ;
  - **deux palettes** à droite de la caserne ;
  - **8 Bricktrons** rouges : 4 ouvriers, 2 chevaliers et 2 archers.
- Aller voir la base, **sans y entrer** avec tes Bricktrons (étape 7), et vérifier :
  - pas de bloc flottant : chaque colonne repose sur le sol, avec des fondations comblées sur une pente ;
  - aucun Bricktron **pris dans un mur**, ou **enfermé** sans sortie. La caserne et l'enceinte ont chacune une ouverture ;
  - aucun trou dans l'enceinte, ou peu (un Bricktron qui se tenait là pendant la pose). Compter les trous.
- **Échec** :
  - pas de base ;
  - une base décalée d'un demi-bloc, ou une base à moitié dans le relief ;
  - un Bricktron emmuré ;
  - une ouverture tournée à l'opposé de ton camp ;
  - des blocs en l'air au-dessus du vide ;
  - un freeze visible (gel de plus d'une demi-seconde) au début de la partie.
- **Journal attendu**, dans cet ordre :
  1. `Patch Lua OK [Rival] : Info/Lua/Gamemodes/conquest/serverside.lua (9/9 bloc(s))` ;
  2. `Patch Lua OK [Rival] : Info/Lua/Gamemodes/conquest/Raid.lua (2/2 bloc(s))` (après la ligne d'Ennemis pour ce fichier) ;
  3. `Rival : faction Rouge (uid 4), ennemie de N faction(s).` (N ≥ 2 : les autres couleurs et les Corrompus).
     Cette ligne vient **deux fois**, au choix du Rival puis au départ ;
  4. `Rival : 0 cristal(aux) corrompu(s) gardé(s) sur 0 (moitié, le Rival a son point de départ).` : la carte n'a que
     2 points, tous pris ;
  5. `Rival : aucun cristal corrompu sur la carte (points de départ tous pris), attaques corrompues coupées.` ;
  6. `Rival : départ, 4 ouvriers, 2 chevaliers, 2 archers ; première attaque dans 1 min 00 s.` ;
  7. `Rival : faction Rouge (uid 4), base posée (N blocs) en (x, y, z).`
     - **N ≈ 360** sur un sol plat (300 blocs de murs, tours et caserne, et 60 créneaux et blocs de toit) ;
     - N est plus grand sur une pente (fondations, 12 blocs au plus par colonne), et plus petit si une colonne est
       au-dessus du vide ou dans le relief ;
     - N < 250 est à signaler ;
  8. 10 à 15 s plus tard : `Rival : base vérifiée, P/N blocs en place.`, avec **P = N**, ou très proche.
- **Échec (journal)** :
  - `Patch Lua ÉCHEC [Rival]` ;
  - `Rival : base non posée (faction illisible ou pas hôte).` ;
  - `Rival : aucun bloc de base posable autour du cristal (vide ou relief), base absente.` ;
  - `Rival : plan Stone_Brick introuvable, base non posée.` ;
  - `Rival : base vérifiée, P/N blocs lus à leur place : réparation coupée.` : la position calculée est fausse ;
  - `Rival : pose de bloc : …`.
- **Freezes** : noter l'heure de lancement de la partie. L'analyse regardera les lignes `FREEZE` de
  `CastleStoryRework_freezes.csv` dans les 30 s qui suivent.

### 3. Le cerveau tourne : alerte et 1re attaque (10 min) : critères 3 et 4, **priorité**
1. Fermer l'écran d'intro et **noter l'heure** : le cerveau démarre à ce moment.
2. Rester près de ton cristal, avec tes soldats autour.
- **À voir** :
  - environ **30 s** après la fermeture de l'intro, le message **« Le Rival prépare une attaque ! »** (« The Rival is
    preparing an attack! » si le jeu est en anglais) ;
  - environ **30 s plus tard**, 3 ou 4 soldats rivaux sortent par l'ouverture et **marchent jusqu'à ton cristal** ;
  - toutes les 30 s environ, de nouveaux soldats rouges apparaissent près du cristal rival.
- Laisser l'attaque arriver (3 à 5 min de marche selon la carte).
- **À voir, à l'arrivée** :
  - les chevaliers **attaquent tes défenseurs** ;
  - ils **frappent ton cristal**, ou un mur s'il y en a un sur leur chemin. Les archers tirent ;
  - un mur fermé autour de ton cristal est **contourné ou attaqué** (noter ce qu'ils font).
- **Échec** :
  - pas d'alerte, ou une alerte sans attaque ;
  - une attaque sans alerte ;
  - des soldats qui ne quittent pas leur base ;
  - des soldats qui partent ailleurs que vers ton cristal, ou qui restent figés en route plus d'une minute ;
  - des soldats qui arrivent mais n'attaquent rien ;
  - toute la garnison qui part (avec `PartDefense = 40`, il doit en rester).
- **Journal attendu** :
  - `Rival : attaque n° 1 dans 30 s.` ;
  - `Rival : budget B, attaque n° 1 lancée (X chevaliers, Y archers).`
    - X + Y vaut environ 60 % des soldats rivaux (3 ou 4) ;
    - B est petit (0 à 3) : le budget part au fur et à mesure en soldats.
- **Autre ligne possible** : `Rival : attaque n° 1 annulée, aucun soldat disponible (budget B).`. C'est un échec si le
  Rival avait plus de 2 soldats.
3. Attendre la 2e attaque, environ 3 min après la 1re.
- **Journal attendu** : `attaque n° 2 dans 30 s.`, puis `attaque n° 2 lancée (…)`. Noter l'heure des deux alertes à
  l'écran : l'écart attendu est d'environ **3 min**.

### 4. Bilans et plafond (pendant l'étape 3, 10 min) : critère 2
- **Journal attendu** : 5 min après la fermeture de l'intro, puis toutes les 5 min :
  `Rival : budget B, O ouvriers, C chevaliers, A archers ; prochaine attaque dans M min SS s.`
  - le nombre d'ouvriers monte de 4 à **6** au plus (un toutes les 60 s) ;
  - O + C + A ≤ `PlafondRival` (25) ;
  - une fois le plafond atteint, B monte jusqu'à 75 au plus (3 × `PlafondRival`) ;
  - « prochaine attaque dans » est inférieur à 3 min 00 s.
- **À voir** : compter les Bricktrons rouges au moins une fois, vers 10 min de jeu. Il doit y en avoir 25 au plus.
- Mettre `PlafondRival = 10` dans F1. **À voir** : plus aucun soldat n'apparaît tant que le Rival a 10 Bricktrons ou plus.
  Remettre 25.
- **Échec** :
  - aucune ligne `bilan` après 6 min de jeu : le cerveau ne tourne pas ;
  - plus de 25 Bricktrons rivaux ;
  - plus de 6 ouvriers.

### 5. La garnison défend (10 min) : critère 5
1. Après une attaque, envoyer 3 ou 4 de tes soldats **jusqu'à 10 blocs de l'ouverture** de la base rivale.
- **À voir** : les soldats restés autour du cristal rival **sortent et combattent**. Les archers tirent depuis l'intérieur.
- **Échec** : la garnison regarde tes soldats sans réagir ; tes soldats atteignent le cristal sans opposition.
- Ramener tes soldats.

### 6. Réparation (10 min) : critère 6, **priorité**
1. Faire tomber **un bloc de l'enceinte** rivale, par exemple un créneau ou un bloc du mur extérieur. Essayer d'abord
   l'ordre de démolition, puis une bombe ou des coups de chevalier. **Noter ce qui marche.**
2. **Éloigner tous tes Bricktrons à plus de 20 blocs** de ce bloc. Les Corruptrons comptent aussi comme ennemis, sur
   une carte qui en a.
3. Attendre **70 s** en regardant l'endroit.
- **À voir** : le bloc **réapparaît d'un coup**, entre 60 et 70 s après sa chute.
- **Journal attendu** : `Rival : bloc réparé (0 en attente)`, ou `Rival : K blocs réparés (…)` s'il y en a plusieurs.
4. Recommencer, en laissant cette fois **un de tes soldats à moins de 15 blocs** du trou pendant 2 min.
- **À voir** : le trou **reste ouvert** tant que le soldat est là, puis se referme environ 5 s après son départ.
5. Facultatif : poser **un de tes blocs** dans un trou de l'enceinte, avant la réparation.
- **Journal attendu** : `Rival : bloc de base abandonné (place prise ou obstruée), 1 en tout.` Ton bloc reste en place.
- **Échec** :
  - le bloc n'est jamais reposé ;
  - un bloc reposé alors que ton soldat est à côté ;
  - un bloc reposé **sur** un Bricktron ;
  - des blocs reposés ailleurs que dans le trou ;
  - la même ligne `réparé` en boucle toutes les 5 s.

### 7. Sauvegarde et rechargement (10 min) : critère 9, **priorité**
1. Juste après une **ligne `bilan`**, ou une alerte, noter :
   - le nombre de Bricktrons rivaux ;
   - le numéro de la prochaine attaque ;
   - le temps qui reste avant elle (calculé depuis la dernière alerte).

   Si possible, **pendant qu'une attaque rivale marche vers toi**, sauvegarder. Puis revenir au menu, et recharger la
   sauvegarde.
- **À voir** :
  - la base est **toujours là, une seule fois**, sans blocs en double ;
  - **même nombre** de Bricktrons rivaux, et pas de nouvelle vague de 8 Bricktrons de départ ;
  - les soldats de garnison restent autour du cristal rival ;
  - l'alerte suivante vient **au bon moment**, sans repartir du début (pas de « première attaque dans 1 min ») ;
  - l'attaque en marche continue vers toi, ou rentre à la base (voir « garnison recréée » ci-dessous).
- **Journal attendu**, après le chargement :
  - `Patch Lua OK [Rival] : …serverside.lua …` (à nouveau, ou pas si le fichier est en cache) ;
  - `Rival : faction Rouge (uid 4), ennemie de N faction(s).` ;
  - `Rival : état rechargé (budget B, attaque n° K dans M min SS s, garnison retrouvée).`, ou `… garnison recréée).`
    - B et K correspondent à la sauvegarde ;
    - le délai est cohérent avec le temps noté ;
    - **retrouvée** est le résultat espéré ;
    - **recréée** veut dire que la garnison n'a pas survécu à la sauvegarde. Les soldats en attaque rentrent alors à la
      base. Ce n'est pas un échec, mais il faut le noter : c'est un point à trancher ;
  - **aucune** nouvelle ligne `Rival : départ, …` ni `base posée`, sauf si la sauvegarde a été faite pendant la pose ;
  - **aucune** ligne `base vérifiée` : le contrôle déjà fait n'est pas refait ;
  - le bilan suivant arrive moins de 5 min après le chargement.
2. Faire tomber un bloc de l'enceinte **après** le rechargement et refaire l'étape 6.1 à 6.3.
- **À voir** : le bloc est reposé. La liste des blocs de la base a bien été rechargée.
- **Échec** :
  - pas de ligne `état rechargé` ;
  - le Rival ne fait plus rien (plus de bilan ni d'attaque) ;
  - les minuteries repartent à zéro ;
  - des Bricktrons rivaux en double ;
  - `Rival : état de la base illisible, réparation coupée.` ;
  - une erreur Lua au chargement.
3. Copier `LogOutput.log` vers `csr_debug\rival-partie1.log` si tu dois relancer le jeu.

### 8. Partie B : victoire en détruisant le cristal rival (20 à 40 min) : critère 7, **priorité**
1. Dans F1, mettre `RevenuRival = 0` (le Rival n'achète plus de soldats) et `IntervalleAttaque = 0` (il n'attaque
   jamais). Lancer une **Conquête neuve sur une carte à 2 points** (ViperPass, Komorebi ou Apex). Sur ces cartes,
   aucun cristal corrompu n'empêche la victoire.
- **Journal attendu** : `Rival : départ, 4 ouvriers, 2 chevaliers, 2 archers ; première attaque dans jamais.`
2. Former une armée d'au moins 6 soldats, puis attaquer la base rivale. Tuer la garnison, puis **frapper le cristal
   rival** jusqu'à son explosion.
- **À voir** :
  - le cristal rival **explose** ;
  - quelques secondes plus tard, tous les Bricktrons rouges **meurent**, et les cristaux rouges deviennent neutres ;
  - la fenêtre de **victoire** et la musique de victoire arrivent.
- **Journal attendu** : `Rival : cristal maison détruit, le Rival est vaincu.` Ensuite, plus aucune ligne `bilan`,
  `attaque` ni `réparé`.
- **Échec** :
  - le cristal rival est invincible ;
  - pas de victoire après l'explosion ;
  - des Bricktrons rouges survivent et continuent d'agir ;
  - des blocs de la base sont encore reposés après la fin.
3. Remettre `RevenuRival = 6` et `IntervalleAttaque = 180`.
4. Facultatif, la défaite : dans une partie, ne pas défendre ton cristal et mettre `PartDefense = 0`.
- **À voir** : l'explosion de ton cristal donne la **défaite habituelle**.

### 9. Partie C : cristaux corrompus et Difficile (20 min) : critères 8 et 10 de la fiche (cas limites)
1. Dans F1, mettre `Difficulte = Difficile`. Lancer une Conquête neuve sur **TroubledHeaps** (5 points), avec
   **2 cristaux corrompus** dans les réglages de la partie (valeur par défaut du jeu). Noter la valeur choisie.
- **À voir** :
  - un cristal rival ;
  - **1 seul cristal corrompu** sur la carte (la moitié de 2), au lieu de 2 ;
  - les points libres ont un cristal neutre.
- **Journal attendu** :
  - `Rival : 1 cristal(aux) corrompu(s) gardé(s) sur 2 (moitié, le Rival a son point de départ).` ;
  - pas de ligne `aucun cristal corrompu` ;
  - `départ, …` et `base posée`.
2. Fermer l'intro et noter l'heure des alertes.
- **À voir** : avec `IntervalleAttaque = 180`, environ **2 min** entre deux attaques (180 × 2/3 = 120 s). Les
  attaques sont plus grosses qu'en Normal à la même heure (revenu ×1,5).
- **Journal attendu** :
  - les lignes `bilan` disent « prochaine attaque dans » 2 min 00 s au plus ;
  - le nombre de soldats envoyés augmente plus vite qu'en partie A.
3. Observer si les **Corrompus attaquent aussi le Rival**. Le cristal rouge peut être leur cible, comme le tien.
4. Sauvegarder, revenir au menu et recharger.
- **Journal attendu** : `état rechargé (…)`. La vision Difficile n'a pas de ligne : ce point reste **non vérifiable**
  par le journal.
- **Échec** :
  - 2 cristaux corrompus avec la ligne `gardé(s) sur 2` ;
  - aucune ligne `gardé(s) sur` ;
  - les attaques ne sont pas plus fréquentes qu'en Normal ;
  - des défenseurs corrompus apparaissent autour du cristal rival.
5. Facultatif, Facile : remettre `Difficulte = Facile` dans la même partie.
- **À voir** : après l'attaque suivante, l'écart passe à environ **4 min** (180 × 4/3 = 240 s).
6. Remettre `Difficulte = Normal`.

### 10. Partie D : `Actif = false`, jeu d'origine (10 min) : critère 10, **priorité**
1. Dans F1, mettre `Actif = false`. Lancer une Conquête neuve sur **TroubledHeaps**, avec 2 cristaux corrompus.
- **À voir** :
  - **aucun** cristal ni Bricktron d'une autre couleur ;
  - **2 cristaux corrompus** ;
  - pas de base, pas d'alerte du Rival ;
  - les attaques corrompues du jeu d'origine.
- **Journal attendu** :
  - les lignes `Patch Lua OK [Rival]` peuvent être là : les blocs Lua sont en place, mais ne font rien ;
  - **aucune** autre ligne `Rival : …` pendant la partie.
- **Freezes** : noter l'heure du lancement. Ce début de partie, sans base, sert de référence pour l'étape 2.
2. Facultatif : charger la sauvegarde de la partie A avec `Actif = false`.
- **À voir** : le Rival est **inerte**. Il ne gagne rien, n'attaque pas et ne répare rien. Pas d'erreur.
- **Journal attendu** : pas de ligne `état rechargé`.
- **Attention** : **ne pas sauvegarder** cette partie par-dessus : l'état du Rival serait perdu.
3. Remettre `Actif = true`.

### 11. Partie E : carte à un seul point de départ (3 min)
1. Lancer une Conquête neuve sur **Tortuga** ou **Zuma** (1 point).
- **À voir** :
  - le message **« Cette carte n'a qu'un point de départ : partie sans Rival. »** ;
  - une Conquête normale, avec ses cristaux corrompus.
- **Journal attendu** : `Rival : la carte n'a qu'un point de départ, partie sans Rival.`, puis plus aucune ligne
  `Rival : …`.
- **Échec** : un Rival quand même, ou une erreur au lancement.

### 12. Conquête multijoueur (facultatif, 15 min)
1. Héberger une Conquête **multijoueur**, avec un invité si possible.
- **À voir** : aucune couleur rivale, et une partie identique à celle du jeu d'origine.
- **Journal attendu** : `Rival : partie multijoueur, pas de Rival (solo seulement en V1).`, puis aucune autre ligne
  `Rival : …`.
- **Échec** : un Rival en multijoueur, ou une déconnexion de l'invité.

### 13. Fin
1. Sauvegarder, appuyer sur **Ctrl+F12** (rapport de bug), puis quitter. Copier `LogOutput.log` vers
   `csr_debug\rival-partieN.log`.

## À me rapporter
- Pour chaque étape : OK, problème ou non fait, avec l'**heure approximative**. Donner aussi l'heure de fermeture de
  l'intro et celle de chaque alerte du Rival.
- Étape 2 :
  - le nombre de trous dans l'enceinte ;
  - le nom de la carte ;
  - le relief : plat, pente ou bord de falaise ;
  - une capture de la base vue de haut et une capture de l'ouverture.
- Étape 3 : ce que font les soldats rivaux devant un mur (contournent, frappent, restent bloqués). Une capture de
  l'attaque.
- Étape 6 : le moyen qui a fait tomber un bloc rival.
- Étape 7 :
  - les nombres notés avant la sauvegarde, et ceux constatés après ;
  - « garnison retrouvée » ou « recréée ».
- Étape 8 : le temps pour vaincre le Rival, et une capture de la fenêtre de victoire.
- Étape 9 : le nombre de cristaux corrompus vus sur la carte.
- Tes impressions :
  - le Rival est-il trop passif ou trop fort ?
  - le rythme des attaques avec les valeurs par défaut (15 min, puis 9 min) est-il bon ?
  - la base est-elle lisible et crédible ?
  - les ouvriers inactifs gênent-ils ?
- Les fichiers :
  - le dossier du rapport Ctrl+F12 (`work\Castle Story\BepInEx\rapports\<date>`) ;
  - les copies `csr_debug\rival-partie*.log`.

## Lignes attendues pour l'analyse (`LogOutput.log` et copies `csr_debug\rival-partie*.log`)

### Démarrage du jeu
- `Loading [Castle Story Rework - Rival 0.1.0]`, en-tête `=== Castle Story Rework - Rival 0.1.0 | …`.
- `Superpositions [Rival] : 11 bloc(s) dans 2 fichier(s), 0 fichier(s) ajouté(s).`
- `Patch OK : Rival.Cerveau (Project.RegisterClass : CsrRivalReglages, CsrRivalNote, CsrRivalDemarrer, CsrRivalBase…)`.

### Lancement d'une Conquête
- `Patch Lua OK [Rival] : Info/Lua/Gamemodes/conquest/serverside.lua (9/9 bloc(s))`.
- `Patch Lua OK [Rival] : Info/Lua/Gamemodes/conquest/Raid.lua (2/2 bloc(s))`.
- `Rival : faction <couleur> (uid <n>), ennemie de N faction(s).` : deux fois pour une partie neuve, une fois au chargement.
- `Rival : M cristal(aux) corrompu(s) gardé(s) sur T (moitié, le Rival a son point de départ).`, avec M = min(T, ⌈réglage/2⌉).
- `Rival : aucun cristal corrompu sur la carte (points de départ tous pris), attaques corrompues coupées.` : seulement
  si T = 0.
- `Rival : départ, 4 ouvriers, 2 chevaliers, 2 archers ; première attaque dans <durée|jamais>.`
- `Rival : faction <couleur> (uid <n>), base posée (N blocs) en (x, y, z).` : environ 360 blocs sur un sol plat.
- `Rival : base vérifiée, P/N blocs en place.`, 10 à 15 s après.
- Autres cas : `Rival : la carte n'a qu'un point de départ, partie sans Rival.` ; `Rival : partie multijoueur, pas de
  Rival (solo seulement en V1).` ; `Rival : aucune couleur libre, partie sans Rival.` ; `Rival : pas de cristal maison
  pour le Rival (point de départ manquant), partie sans Rival.`

### En jeu
- `Rival : budget B, O ouvriers, C chevaliers, A archers ; prochaine attaque dans <durée>.` : toutes les 5 min de jeu.
- `Rival : attaque n° K dans 30 s.`, puis `Rival : budget B, attaque n° K lancée (X chevaliers, Y archers).` (ou
  `… annulée, aucun soldat disponible (budget B).`).
- `Rival : bloc réparé (W en attente)` / `Rival : R blocs réparés (W en attente)`.
- `Rival : bloc de base abandonné (place prise ou obstruée), Z en tout.`
- `Rival : état rechargé (budget B, attaque n° K dans <durée>, garnison retrouvée|recréée).`
- `Rival : cristal maison détruit, le Rival est vaincu.`

### Interdits
- `Rival.Cerveau : patch échoué`, `Rival : patch échoué`, `Superpositions : enregistrement échoué`,
  `Rival : fonctions Lua non publiées`, `Patch Lua ÉCHEC [Rival]`.
- `Rival : faction illisible, relations inchangées.` ; `Rival : base non posée (…)` ; `Rival : aucun bloc de base
  posable …` ; `Rival : plan … introuvable, base non posée.` ; `Rival : état de la base illisible, réparation coupée.` ;
  `Rival : base vérifiée, P/N blocs lus à leur place : réparation coupée.`
- Toute ligne `Rival : <endroit> : <message>`, où l'endroit est l'un des suivants : `CsrRivalReglages`, `CsrRivalNote`,
  `CsrRivalDemarrer`, `CsrRivalLibre`, `CsrRivalMetier`, `CsrRivalBase`, `CsrRivalBaseTexte`, `CsrRivalBaseCharger`,
  `relations <faction>`, `pose de bloc`, `message`.
- Erreurs Lua dans `serverside.lua` ou `Raid.lua` (`ScriptRuntimeException`, `attempt to …`, `CsrRival…`).
- `Exception`, `NullReference` liés à `Blueprint`, `MorphToObject`, `Faction`, `Labor` ou `RaidProject`.

### Freezes
- `CastleStoryRework_freezes.csv` : lignes `FREEZE` dans les 30 s qui suivent le lancement des parties A, B et C
  (pose de la base). On les compare au lancement sans Rival de la partie D. On vérifie aussi qu'aucun gel ne revient
  toutes les 5 s (cerveau, réparation) en cours de partie.

## Récapitulatif à cocher

| # | Critère | Étape | OK / Échec / Non vérifiable | Heure, remarque |
|---|---|---|---|---|
| 0 | `Patch OK : Rival.Cerveau`, superpositions (11 blocs, 2 fichiers), `Patch Lua OK` 9/9 et 2/2 | 1, 2 | | |
| 1 | Base d'une autre couleur au point opposé, appuyée au sol, ouverture vers le joueur, `base posée` ≈ 360, `vérifiée` P = N | 2 | | |
| 1b | Aucun Bricktron emmuré ni enfermé ; peu ou pas de trous | 2 | | |
| 1c | Pas de gel notable à la pose (freezes comparés à la partie D) | 2, 10 | | |
| 2 | Bilans toutes les 5 min ; population ≤ `PlafondRival`, ouvriers ≤ 6 (récolte : reportée en V2) | 4 | | |
| 3 | Alerte à l'écran et dans le journal 30 s avant chaque attaque ; 1re à `DelaiPremiereAttaque`, puis tous les `IntervalleAttaque` | 3 | | |
| 4 | Les soldats rivaux marchent jusqu'au cristal du joueur et attaquent défenseurs, cristal et murs | 3 | | |
| 5 | Une partie de la garnison reste et défend la base | 3, 5 | | |
| 6 | Bloc rival détruit reposé après 60 s sans ennemi à 20 blocs, pas avec un ennemi proche | 6 | | |
| 6b | Place prise : `bloc de base abandonné`, pas de boucle | 6 | | |
| 7 | Cristal rival détruit : Rival éliminé, victoire, `le Rival est vaincu` ; défaite habituelle sinon | 8 | | |
| 8 | Difficile : attaques ×2/3 plus fréquentes et plus grosses ; Facile : ×4/3 (journal et heures) | 9 | | |
| 9 | Rechargement : `état rechargé` (budget, n° d'attaque, délai cohérents), base et population intactes, réparation active | 7 | | |
| 9b | Garnison `retrouvée` (sinon `recréée`, à noter) | 7 | | |
| 9c | Vision Difficile remise au chargement | 9 | | Non vérifiable par le journal |
| 10 | `Actif = false` : Conquête d'origine (aucun Rival, 2 corrompus), aucune ligne `Rival : …` | 10 | | |
| 10b | Moitié des cristaux corrompus avec le Rival (`1 … gardé(s) sur 2`) | 9 | | |
| 11 | Carte à un point : message et partie sans Rival | 11 | | |
| 12 | Conquête multijoueur sans Rival, inchangée | 12 | | |

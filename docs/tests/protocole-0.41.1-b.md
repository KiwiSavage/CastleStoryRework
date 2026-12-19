# Protocole de test (complément) : IA 0.41.1, Logistique 0.1.1, Magique 0.1.1, Perf 0.9.1, Diag 0.14.1

Deuxième partie du cycle. Elle vérifie les corrections faites après la partie du 13/12 (11:59 à 12:59, environ 60 min) :
brouettes (métier changé, chantier, déchargement visible, escaliers, échecs), échelles en hauteur, mémoire, autel de la
fournaise magique, portail en arche. Le protocole précédent (`docs/tests/protocole-0.41.1.md`) reste valable pour ce
qui n'a pas changé (ateliers, IA, touches Diag).

## État avant la partie (vérifié le 2026-12-13)

- DLL de `work\Castle Story\BepInEx\plugins\` identiques (octet par octet) à celles de `mods\<Mod>\bin\Release\` :
  AI 13:36:50, Logistique 13:36:51, Magique 13:36:51, Perf 13:36:52, Diag 13:36:53. Toutes plus récentes que leurs
  sources. **Rien à copier.**
- `LogOutput.log` actuel = partie du 13/12 (fin 12:59). BepInEx le renomme en `LogOutput.log.1` au lancement : il sera
  **perdu au lancement d'après**. Le cas « réglages à false » (étape 10) demande un relancement : le faire **en dernier**,
  puis ne plus relancer avant l'analyse.
- `fr.kiwisavage.castlestoryrework.magique.cfg` n'a pas encore de section `[Apparence magique]` : elle sera créée au lancement
  avec les valeurs par défaut (`FournaiseAutel = true`, `FournaiseLumiere = true`, `PortailArche = true`,
  `PortailLucioles = 4`, `PortailEffetsPassage = true`, `PortailLumiere = true`). Logistique : `SeuilVidage = 12`.

### Chiffres de référence (partie du 13/12, 0.41.1 première compilation)
- 46 lignes `Patch OK`, 0 `Exception` / `Error`.
- Freezes (CSV, session `DEMARRAGE … version 0.14.1` de 11:59:18) : **90 freezes, dont 11 de 1 s ou plus, moyenne
  432 ms, maximum 2401 ms** (chargement). Mémoire relevée dans le CSV : 2,1 Go au début, 7,9 Go à 34 min, 8,6 Go à
  55 min (le tas qui grossit, signalé avec les échelles).
- Échelles : colonne x=528 z=602 (y140–149) en « pas de sol au-dessus du mur, pas de lien ». Aucune ligne
  « [Échelle] mesure » (elles n'existaient pas encore).

## Préparation

1. Fermer le jeu. Lancer `work\Castle Story`. **Noter l'heure du PC** au lancement, puis l'heure de chaque problème.
2. Avoir sous la main :
   - **la sauvegarde du 13/12** (chantier de brouette qui ne se finit pas, colonne d'échelles x=528 z=602, brouettes) ;
   - une sauvegarde avec des **portails et une fournaise magique déjà posés** (si possible un portail avec un **bloc
     juste au-dessus**, dans la 3e case) ;
   - au moins **10 Bricktrons** dont 3-4 ouvriers, des palettes, du bois, de la pierre, du soufre et des cristaux bleus.
3. Ne rien changer dans F1 avant l'étape 10. Vérifier seulement dans F1 → Magique la section **Apparence magique**
   (6 réglages ci-dessus) et dans Logistique `[Brouette] SeuilVidage = 12`.
4. Durée : **40 à 60 min**, avec de la construction en continu (pour comparer freezes et mémoire).

## Étapes

### 1. Démarrage et freezes de début de partie (3 min)
1. Charger la sauvegarde du 13/12. Ouvrir le panneau **F10**, noter la mémoire affichée.
2. Ne rien faire pendant 1 min, puis appuyer sur **F8** (comptage par type).
- **À voir** : pas de gel de plus de 2-3 s après le chargement (le gel de chargement de 2,4 s est connu).
- **Échec** : fenêtre d'erreur, un plugin absent de F1, gels répétés dans la première minute.

### 2. Nouveau chantier de brouette (5 min)
1. Regarder d'abord l'**ancien plan de brouette** (posé avant cette mise à jour) : il doit finir par donner une brouette
   une fois ses 4 matériaux livrés.
2. Poser un **nouveau** plan de brouette (abri à brouettes ou brouette seule) près des palettes.
- **À voir** : les Bricktrons livrent planches et rondin ; au 4e matériau, le plan **devient une brouette**.
- **Échec** : plan complet (4/4) qui reste plan plus de 30 s ; brouette qui n'apparaît pas.
- Journal attendu : `[Brouette] chantier de brouette : n/4 matériau(x) (…)` puis `[Brouette] brouette construite à (x, y, z).`
  Si le jeu ne juge pas le plan plein : avertissement `… avec ses 4 matériaux mais pas « plein » pour le jeu (reste …)
  … transformation forcée.` — **à noter** (la correction a dû forcer, l'hypothèse n'est qu'en partie juste).
  Interdit : `chantier de brouette terminé à … mais aucun objet créé`, `[Brouette] chantier de brouette : <exception>`.

### 3. Vidage visible au stockage (10 min, en même temps que l'étape 6)
1. Laisser les ouvriers récolter (bois, démolition) jusqu'à environ 12 objets dans une brouette.
2. Suivre la brouette (caméra dessus).
- **À voir** : un ouvrier **libre** la pousse jusqu'à une palette, la **gare à côté** (geste et son de dépôt), puis fait
  des **allers-retours** brouette → palette (geste de ramassage, objets qui apparaissent sur la palette). À la fin, la
  brouette est vide ; **rien au sol**. Un ouvrier qui travaillait sur un chantier n'est pas détourné.
- **Échec** : contenu qui passe d'un coup dans la palette ; objets posés au sol ; ouvrier qui range dans la brouette
  qu'il vide ; brouette pleine plus de 2 min avec des ouvriers inactifs.
- Journal attendu : `gare la brouette près de <stockage> et la décharge (n objets)`, `prend n objet(s) dans la brouette
  pour <stockage> (k restent)`, `a déchargé la brouette : n objet(s) en k voyage(s), t s.`

### 4. Stockage seulement accessible par un escalier (8 min)
1. Construire un escalier (bois **et** un en pierre si possible) menant à une plate-forme avec **une palette en haut**.
2. Rendre les autres palettes indisponibles pour le contenu de la brouette (pleines, ou exclure ce type d'objet dans
   leur menu), pour que la seule place libre soit en haut de l'escalier.
3. Attendre le vidage d'une brouette chargée, 5 à 10 min.
- **À voir** : la brouette **ne monte jamais une marche** ; elle est garée **avant la première marche**, l'ouvrier
  continue sans elle ou abandonne ; ensuite un autre stockage est choisi (si on en libère un) ou la brouette reste
  garée, pleine, et l'ouvrier repart travailler. Pas de trajet relancé en boucle toutes les 20 s.
- **Échec** : brouette sur une marche ou au milieu de l'escalier ; contenu au sol ; même trajet répété sans fin.
- Journal attendu : `[Brouette] type de bloc escalier reconnu : <nom> (id n).` (une fois par type : bois, pierre) ;
  `[Brouette] chemin d'un pousseur : case d'escalier (x, y, z) évitée.` (**son absence** = contournement des escaliers
  inactif, à signaler même si rien de grave ne se voit) ; `vidage échoué (…), échec n/5 : nouvel essai dans d s.` ou
  `déchargement arrêté (…) … (échec n/5)` ; `<stockage> retenu inaccessible avec une brouette pendant 300 s (2 échecs)` ;
  au 5e échec : `vidage abandonné après 5 échecs de suite : brouette laissée garée avec n objet(s), nouvel essai dans …`.
  Délais attendus entre essais : 20, 40, 80, 160 s.

### 5. Ouvrier avec brouette qui change de métier (3 min)
1. Pendant qu'un ouvrier **pousse** une brouette, le passer **archer** (menu du Bricktron, bouton de métier).
2. Recommencer avec un ouvrier **en plein déchargement** (charge prise dans la brouette, en route vers la palette),
   passé **soldat** (chevalier).
- **À voir** : 1) la brouette est **posée sur place** et l'archer part sans elle ; un autre ouvrier peut la reprendre.
  2) la charge qu'il portait **revient dans la brouette** (rien au sol, rien dans les mains du soldat).
- **Échec** : archer ou soldat qui pousse une brouette ; objets au sol ; brouette qui reste « tenue » sans personne.
- Journal attendu : `[Brouette] <nom> n'est plus ouvrier (<métier>) : brouette posée sur place et libérée (n objet(s) dedans).`
  Ces libérations ne doivent **pas** compter comme échec (`échec n/5` absent juste après).

### 6. Échelles en hauteur, mémoire (10 min)
1. Revenir à la colonne x=528 z=602 : les Bricktrons doivent **monter** et continuer le mur.
2. Ailleurs, poser une **colonne de 5 échelles ou plus** contre un mur en construction (plus haut que le mur au départ),
   les faire construire jusqu'en haut. Noter la mémoire F10 **avant** et **après** la pose des 5 échelles, et appuyer
   sur F8 après.
- **À voir** : construction jusqu'au sommet ; Bricktrons qui montent et descendent ; pas de Bricktron figé au pied.
  Pas de gel à chaque échelle posée ; la mémoire ne grimpe pas d'environ 1 Go par échelle.
- **Échec** : Bricktrons bloqués au pied ou en haut ; gel de plus d'1 s à chaque échelle ; mémoire +1 Go par segment.
- Journal attendu : `[Échelle] colonne … : pied … relié à …` ou `… reliée EN PARTIE, pied … → …` ; refus avec raison
  (`case pleine`, `pas de sol plein dessous`, `pas de nœud de chemin`, `nœud de chemin vide`, `obstacle sur la case`) ;
  bilan `[Échelle] n colonne(s) d'échelles reliée(s), dont p en partie, s sans lien (k échelle(s) construite(s))`.
  `[Échelle] mesure : …` **au plus une par minute** (noter s'il y en a et lesquelles : balayage, SetCells, marquage,
  « 3 s après la mise à jour des chemins, mémoire +… »). À signaler : `les liens d'échelle ont changé 4 fois en moins
  d'une minute`.

### 7. Fournaise magique en autel (8 min)
1. Dans le menu Structures, regarder le **plan** de la fournaise magique, le poser (mêmes cases qu'une fournaise).
2. Construite, au repos : la regarder 10 s. Puis lancer 3 commandes de cristal purifié (soufre, ouvrier affecté).
3. **Annuler** une commande en cours. Laisser produire au moins 2 cristaux. Ravitailler en soufre, vider le cristal purifié.
4. Regarder une **fournaise normale** en marche.
- **À voir** : plan = socle rond, 4 piliers, cristal central, aucune forme de fournaise. Au repos : pas de feu orangé,
  pas de lingots, **pas de son de feu**, cristal qui flotte et tourne lentement, lueur bleue faible. En fabrication :
  rotation plus rapide, lumière qui pulse, un cristal par commande dans le bassin (6 au plus), le cristal en cours
  s'éclaircit et grossit, **un éclat à chaque cristal produit, aucun à l'annulation**. Fournaise normale : feu, lingots,
  son, inchangés. La sauvegarde avec fournaise magique l'affiche en autel.
- **Échec** : feu ou ronflement sur l'autel ; lingots visibles ; bassin qui ne suit pas la file ; éclat à l'annulation ;
  fournaise normale sans feu.
- Journal attendu : `[Fournaise magique] apparence figée pour cette session : autel de cristal.`, `[Fournaise magique]
  autel construit sur « … » (plan, …)` et `(objet, …)`, `[Fournaise magique] état : …` (opérateur, contenu cohérents).

### 8. Portail en arche (10 min)
1. Charger la sauvegarde avec portails : arche de pierre sur tous, sans erreur. Regarder le portail qui a un **bloc
   au-dessus** : l'arche traverse le bloc, aucun Bricktron coincé, aucun message d'erreur.
2. Poser un nouveau portail (plan : arche arrondie, ≈ 3 cases). Une fois construit, essayer de **poser un bloc dans la
   3e case au-dessus** et d'y faire passer un mur.
3. **Compter les Bricktrons**, puis faire faire **20 passages** (trajet qui oblige à passer par deux portails),
   recompter.
4. Regarder les lucioles d'ambiance, le voile, et une **palette de cristaux bleus** ainsi qu'un **filon** de cristal.
- **À voir** : arche de pierre, 5 cristaux, voile bleu qui **défile**, lueur, 4 lucioles autour, **sans traînée**
  (pas de trait lumineux entre deux positions). Au passage : nuée aspirée au départ, gerbe à l'arrivée, son
  d'apparition. Bloc refusé en 3e case (rouge). **Même nombre de Bricktrons** après 20 passages. Le cristal des palettes
  et des filons **ne défile pas** (ne « coule » pas).
- **Échec** : Bricktron en plus ; luciole qui part vers la base ; traînées ; lucioles invisibles ; bloc posé dans
  l'arche ; cristal des palettes qui défile.
- Journal attendu : `[Portail] apparence figée pour cette session : arche de pierre (3 cases de haut).`,
  `[Portail] case (0,2,0) de « … » : masque de (0,1,0) = …, masque ajouté = …`, `[Portail] arche de pierre construite
  sur « … » (…) … case (0,2,0) : ajoutée`, `[Portail] lucioles : modèle … retirés : … ; gardés : N ParticleSystem …`
  (ou `… : repli`, à noter), `[Portail] réseau : N portail(s), … tous reliés.`, `[Portail] <nom> passe de … à …
  (n passage(s) depuis le début).` (20 de plus). **Interdit** : `Can't remove` (dans `LogOutput.log` et dans
  `Castle Story_Data\output_log.txt`).

### 9. Fin de la partie principale (2 min)
Sauvegarder (avec portails et fournaises). F10 : noter la mémoire. **Ctrl+F12** : rapport de bug.

### 10. Cas « valeur d'avant » : Apparence magique à false (5 min, en dernier)
1. F1 → Magique → Apparence magique : `FournaiseLumiere = false`, `PortailLumiere = false`, `PortailLucioles = 0`,
   `PortailEffetsPassage = false` → **effet immédiat** : plus de lumière, plus de lucioles, bris de cristal au passage.
2. `FournaiseAutel = false` et `PortailArche = false` → **rien ne change tout de suite** (normal). Quitter le jeu,
   relancer, recharger la sauvegarde de l'étape 9.
- **À voir** : fournaise teintée en bleu (apparence d'avant), arche en bois de 2 cases ; sauvegarde chargée sans erreur.
- Journal attendu (nouveau `LogOutput.log`) : `[Fournaise magique] apparence figée pour cette session : fournaise
  teintée (apparence d'avant).`, `[Portail] apparence figée pour cette session : arche en bois (2 cases de haut).`
3. Remettre les 6 réglages par défaut (true, true, true, 4, true, true), quitter. **Ne plus relancer avant l'analyse**
   (la partie principale est alors dans `LogOutput.log.1`).

## À me rapporter
- Pour chaque étape : OK / problème, avec l'**heure approximative**.
- Mémoire F10 au début, avant/après les 5 échelles, à la fin ; impressions sur les gels comparées au 13/12.
- Captures : brouette dans un escalier, objets au sol, Bricktron bloqué à une échelle, autel ou portail anormal,
  traînées de lucioles, nombre de Bricktrons avant/après les 20 passages.
- Le dossier du rapport Ctrl+F12 (`work\Castle Story\BepInEx\rapports\<date>`).

## Lignes attendues pour l'analyse (`work\Castle Story\BepInEx\LogOutput.log`)

### `Patch OK` : 50 attendus (46 de la partie du 13/12 + 4 nouveaux)
- Nouveaux : `brouette, fin du chantier suivie (Blueprint.OnReceivedNewItem, MorphToObject)`, `brouette, chemins des
  pousseurs sans escalier (BranchEvaluator.CanCross, n boucle(s) de recherche suivie(s))` (n > 0),
  `fournaise magique, StartBurning (feu coupé sur l'autel)`, `fournaise magique, StopBurning (feu coupé sur l'autel)`.
- Logistique (déjà là) : `brouette, rangement réel distingué de l'évaluation des tâches`, `brouettes posables (place,
  vidage)` (pas de « ? »), `échelle (grimper chargé le long d'une échelle)`, `échelles utilisables (liens de chemin +
  montée/descente)`.
- Magique (déjà là) : `cristaux bleus dans la profondeur (…)`, `ennemis violets → cristal bleu au lieu de pierre`,
  `tri du cristal bleu dans les carrières et tunnels`, `icônes du cristal bleu`, `fournaise magique (recette cristal purifié)`.
- IA, Perf (inchangés) : `ordre de construction (dernier accès, continuité sur le bloc retenu)`, `TerrainPathNode.Init
  (liens de chemin : échelles, portails)`, `démolition remboursée (…)`, `journal des arrêts en marche`, `signalement des
  Bricktrons bloqués (F7)`, `réserve Lua … (Allocate).` et `(Allocate(int[])).`, `nettoyage de démarrage sauté à chaque
  chargement de partie`, etc.
- Interdits : `[Brouette] SearchPathRequest.BranchEvaluator.CanCross introuvable`, `[Brouette] suivi du chantier de
  brouette : …`, `Fournaise magique : patch du feu échoué`, `Portail : liens de chemin échoués`.

### Interdits partout
- Aucune ligne `Exception`, `NullReference`, `[Error`. Avertissement HarmonyX toléré : `isBatchMode` seul.
- `[Brouette] suivi d'une brouette : …`, `prise d'une charge dans la brouette : …`, `dépôt dans la brouette : …`.
- `[Capacités] … après 6 essais`, exceptions liées à `CsrAutel`, `[Fournaise magique]`, `[Portail]`, lucioles.

### Freezes
- `CastleStoryRework_freezes.csv`, session `DEMARRAGE … version 0.14.1` du jour : nombre de `FREEZE`, part ≥ 1 s,
  moyenne, rapportés au temps de jeu ; colonne `memoire_mo` dans le temps (pente par rapport au 13/12 : 2,1 → 8,6 Go
  en 55 min), en particulier autour de l'heure de pose des 5 échelles.

# Portail : ordre « traverser » et choix de la destination

Plugin : **Magique** (version 0.1.1 inchangée, même cycle). Clé conservée : `ObjetsDynamiques.CsrPortail`
(composant `PortailMarqueur`). Complète `docs/design/portail-magique.md` (arche, voile, effets de passage).

> **Mise à jour (retours de la cinquième partie)** : le menu IMGUI décrit plus bas est remplacé par la roue du jeu
> (`PortailRoue.cs`) : « Traverser le portail » devient, avec plusieurs destinations, un sous-menu de 8 boutons fixes
> « Portail n°K - N blocs » (cachés s'ils sont vides, direction dans l'infobulle). Le clic simple envoie vers la
> destination la plus proche. Le réglage `PortailMenuToujours` et le blocage clavier/souris (Rewired) sont supprimés.
> Les critères qui portent sur la fenêtre (touches 1-9, Échap, « Aller au portail sans le traverser ») ne s'appliquent
> plus ; « Se déplacer vers » de la roue garde ce rôle (aller au portail).

## Problème / objectif joueur
Retour joueur : « Comment on utilise le portail, avec un bricktron en cliquant dessus mais il ne se passe rien, il faudrai
une action spécifique lié au portail ».

Aujourd'hui le portail n'est qu'un **raccourci caché du calcul de chemin** : le joueur construit deux portails, clique
dessus avec un Bricktron… et rien de visible ne se produit. Il ne sait ni que le portail marche, ni comment s'en servir,
ni où il mène. Objectif : un geste que le joueur connaît déjà (l'ordre « aller » sur un objet) qui donne un résultat
immédiat et lisible : le Bricktron marche jusqu'à l'arche et ressort ailleurs, au portail **choisi par le joueur**.
Le contrôle reste indirect (on donne un ordre, le Bricktron l'exécute), comme pour l'échelle (`EchelleChemin`).

## Comportement d'origine (sources)
- **Réseau de portails** : `Portail.Scan` (`mods/Magique/Portail.cs:228-264`) relève une case d'entrée par portail
  (`Portail.Entry`, `Portail.cs:327-343` : à côté de l'arche, devant d'abord, praticable, sol plein) et relie chaque entrée
  à toutes les autres (`Links`). Le calcul de chemin reçoit ces liens par le point d'extension `LiensChemin` du plugin IA,
  poids 30 (`Portail.Source`, `Portail.cs:348-359`). `_portailDe` (`Portail.cs:41`) donne le portail d'une entrée.
- **Passage** : `TryTeleport(Locomotion4)` (`Portail.cs:363-394`) déplace le Bricktron (`transform.position`) quand il
  est sur une entrée et que son prochain point de chemin (`PositionNext`) est l'entrée d'un autre portail ; effets
  `PortailArche.Passage` (`mods/Magique/PortailArche.cs:439`), sinon bris de cristal. Exécuté là où tourne la
  locomotion, donc **chez l'hôte**.
- **Clic d'ordre sur un objet** (clic droit court, Bricktrons sélectionnés) : le jeu donne soit « aller vers ce volume »
  soit « aller à cette position » (point touché). Le plugin Logistique intercepte déjà ces deux ordres pour l'échelle :
  `DirectOrderProject.AddMoveToGoal(Labor, Vector3, Boolean, Boolean)` et
  `DirectOrderProject.AddMoveToVolumeGoal(Labor, IVolume, Boolean)` (signatures relevées dans
  `work/Castle Story/BepInEx/LogOutput.log:136`), patchs `MoveToPrefix` / `MoveToVolumePrefix`
  (`mods/Logistique/EchelleChemin.cs:96-202`). Le dernier booléen est la mise en file (Maj)
  (`EchelleChemin.cs:194-196`). Le même `AddMoveToGoal` sert aux ordres de marche du plugin
  (`mods/Logistique/Brouette.cs:2106-2108`, `2251-2260`).
- Autre chemin possible du clic sur un objet : l'instruction `Order.Transfer.SmartTransfer`
  (`notes/decompiled/firstpass-full/Brix.Game.AI/Order.cs:110-112`) → `Labor.GetSmartTransferNode`
  (`notes/decompiled/types/Labor.cs:1028-1036`) : ranger dedans, sinon prendre, sinon `RunToExactly(Location.Of(objet))`.
  Le portail (copie de statue) n'a rien à ranger ni à prendre : on retombe sur « courir jusqu'à l'objet ». Le Bricktron
  s'arrête à côté de l'arche : c'est le « il ne se passe rien » du retour.
- **Après un ordre du joueur** : `Labor.SendOrder` (`types/Labor.cs:1087-1101`) passe l'autonomie à `OnPlayerOrder` ;
  à la fin de la tâche, `OnTaskEnded` (`types/Labor.cs:1103-1110`) remet l'autonomie de fin d'ordre du jeu.
- **Réseau du jeu** : les commandes du joueur passent par des commandes réseau vers l'hôte (ex.
  `UNetProjectCmd.CallCmdSetAutonomy`, `types/Labor.cs:1112-1117`) ; l'IA et les ordres s'exécutent chez l'hôte.
  `DirectOrderProject` n'est pas décompilé (`Assembly-CSharp`) : rien ne prouve encore de quel côté `AddMoveTo*` est
  appelé (voir « Multijoueur »). Précédent : le déplacement de brouette est **hôte seulement**
  (`Brouette.cs:1016` `IsGuest`, `2149`).
- **Interface du mod** : IMGUI déjà utilisé (`mods/AI/Bloques.cs:84,109-127` bandeau cliquable, `useGUILayout = false`) ;
  la fenêtre F1 bloque le jeu par `ResetInputAxes()` (`mods/ConfigManager/src/ConfigurationManager.Shared/ConfigurationManager.cs:319-354`) ;
  mais le jeu lit ses boutons par Rewired (`PickingUtility.Player.GetButtonDown`, `notes/decompiled/types/InputModeController.cs:119,129`),
  que `ResetInputAxes` ne couvre pas forcément. Mode « choisir un point » avec Échap / clic droit pour annuler :
  `Brouette.cs:2181-2208`.

## Comportement visé

### 1. Ce qui déclenche l'ordre « traverser »
Bricktrons du joueur sélectionnés, **clic d'ordre** (clic droit court) :
- sur l'**objet portail** (ordre « aller vers ce volume » ou `SmartTransfer` dont la cible porte `PortailMarqueur`) ;
- ou sur un **point de l'arche** elle-même : ordre « aller à la position » dont la case touchée est une case du portail
  (`(0,0,0)`, `(0,1,0)`, `(0,2,0)` au-dessus de sa case de base).
Un clic sur le **sol devant** le portail (y compris la case d'entrée) reste un ordre de marche normal : c'est le moyen de
s'arrêter devant l'arche sans la traverser.

Le portail cliqué est le **portail de départ (A)**. Les passages automatiques par le calcul de chemin restent tels quels.

Pas d'ordre « traverser » (ordre du jeu inchangé, petit message, voir Textes) si :
- le portail A n'a **pas de case d'entrée** (aucune case libre et praticable à côté) ;
- il n'existe **aucun autre portail avec une entrée** (portail seul).

### 2. Choix de la destination
- **Une seule autre destination** : **pas de menu**, les Bricktrons partent tout de suite vers A puis traversent vers
  l'autre portail. Justification : zéro choix possible, un menu ne serait qu'un clic de plus ; le geste reste celui d'un
  ordre normal du jeu (un clic, une action). Pour ne pas traverser, le joueur clique le sol devant l'arche. (Réglage
  `PortailMenuToujours` pour avoir quand même le menu.)
- **Deux destinations ou plus** : un **menu de choix** s'ouvre **au clic d'ordre**, avant toute marche. L'ordre du jeu
  est retenu : les Bricktrons **continuent ce qu'ils faisaient** tant que le joueur n'a pas choisi.

### 3. Le menu
- Petite fenêtre près du curseur (décalée de 16 px, gardée dans l'écran). Titre « Traverser le portail » et le nombre de
  Bricktrons. Une ligne par portail de destination, puis deux lignes fixes.
- **Nom d'un portail** (le plus simple, sans saisie ni sauvegarde) : **numéro par distance** au portail de départ
  (1 = le plus proche), **distance en blocs** (arrondie), **direction vue de la caméra** au moment du clic (devant,
  derrière, à gauche, à droite, en combinant deux si l'écart dépasse 30°), et la **hauteur** si l'écart dépasse 4 blocs
  (« plus haut de 12 », « plus bas de 6 »). Exemple : « 2 — à 84 blocs, devant à gauche, plus haut de 12 ».
  Les numéros ne sont valables que pour ce menu (ils changent si on clique un autre portail : c'est voulu, la distance
  compte plus qu'un nom fixe).
- **Survol d'une ligne** : le portail de destination se signale (voile et lumière du portail plus intenses, pulsation
  rapide, mêmes objets que `PortailArche`, aucun nouvel art). Pas de déplacement de caméra.
- Lignes fixes : « Aller au portail sans le traverser » (ordre du jeu d'origine) et « Annuler (Échap) ».
- **Choix** : clic gauche sur une ligne, ou touches **1 à 9** du clavier.
- **Fermeture sans ordre** (annulation, aucun Bricktron ne change d'action) : Échap, clic droit n'importe où, clic gauche
  hors du menu, tous les Bricktrons du groupe morts ou retirés, ou le portail A détruit. Si un portail de destination
  disparaît pendant que le menu est ouvert, la liste est refaite (au plus 2 fois par seconde) ; s'il n'en reste qu'une,
  le menu reste ouvert (le joueur a déjà vu un menu, on ne part pas sans son accord).
- **Blocage du jeu sous le menu** : tant que le menu est ouvert, les clics de souris ne doivent pas arriver au jeu (pas
  de nouvelle sélection, pas de nouvel ordre). Voir « Points techniques ». La caméra (clavier, molette) reste libre.
- Un seul menu à la fois : un nouveau clic d'ordre sur un portail pendant qu'un menu est ouvert est impossible (clics
  bloqués) ; Échap d'abord.

### 4. Groupe de Bricktrons
- Tous les Bricktrons de l'ordre vont vers la **même destination**. Le groupe = tous les ordres « aller » visant le même
  portail dans la **même image** (le jeu envoie un ordre par Bricktron sélectionné).
- Chacun marche vers l'entrée de A et **traverse dès qu'il y arrive**, sans attendre les autres.
- Arrivée « sur l'entrée » : à 1,5 bloc au plus de l'entrée (à l'horizontale) et à moins de 1,5 bloc de hauteur, pour
  qu'une foule devant l'arche n'empêche pas les derniers de passer.
- Côté arrivée, chacun est posé sur l'entrée de B puis reçoit un **petit ordre de dégagement** vers une case praticable
  libre autour de l'entrée de B (8 voisines, puis 2 blocs), pour ne pas boucher l'entrée aux suivants.

### 5. Arrivée
Le Bricktron reste **à côté du portail d'arrivée** et se comporte **comme après un ordre « aller » du jeu** (même
autonomie de fin d'ordre, `types/Labor.cs:1103-1110`) : on ne lui invente pas de nouvelle conduite. Un ouvrier qui
appartient à un chantier y retournera comme après tout ordre du joueur ; un soldat reste où il est.

### 6. Cas limites pendant le trajet
- **Nouvel ordre du joueur** au Bricktron (n'importe lequel) : son voyage est oublié sans message (le joueur a changé
  d'avis).
- **N'atteint pas le portail** : chemin introuvable, ou immobile 10 s loin de l'entrée sans tâche en cours, ou 180 s
  écoulées : voyage abandonné, le Bricktron reste où il est ; message court « X n'atteint pas le portail ».
- **Portail de départ détruit** (ou sans entrée) en route : voyage abandonné ; le Bricktron finit la marche donnée par le
  jeu puis s'arrête ; message.
- **Portail d'arrivée détruit** (ou sans entrée) en route : à l'arrivée sur A, il ne traverse pas et reste devant A ;
  message « Le portail choisi n'existe plus ». S'il reste exactement une autre destination, pas de choix automatique.
- **Entrée déplacée** (bloc posé, terrain refait, `Scan` recalcule l'entrée) : le voyage retient les **portails**
  (`PortailMarqueur`), pas les cases ; l'entrée est relue à chaque vérification.
- **Déjà sur l'entrée de A** au moment de l'ordre : traverse tout de suite.
- **Le chemin vers A passe par un autre portail** (raccourci automatique) : permis, c'est le comportement actuel.
- **Mort, métier changé, Bricktron pris en charge par une autre fonction** (brouette, échelle en cours) : voyage
  abandonné sans message s'il meurt ; sinon il traverse quand il atteint l'entrée.
- **Ordre en file (Maj)** : ignoré en première version, le voyage remplace l'ordre en cours (question ouverte).
- **Sauvegarde/chargement pendant un voyage** : voyage perdu, le Bricktron reste où il est (aucune donnée sauvegardée).

## Points techniques (pour le développeur)

### Interception de l'ordre (Harmony, plugin Magique)
- Préfixes sur `Brix.Game.AI.DirectOrderProject.AddMoveToVolumeGoal(Labor, IVolume, bool)` et
  `AddMoveToGoal(Labor, Vector3, bool, bool)`, sur le modèle de `EchelleChemin.MoveToVolumePrefix` / `MoveToPrefix`
  (`mods/Logistique/EchelleChemin.cs:144-202`), avec `object[] __args` (pas de référence au type `IVolume`).
  Cible portail : `GetComponentInParent<PortailMarqueur>()` sur le volume ; pour `Vector3`, case touchée égale à une
  case du portail.
- Préfixe aussi sur `Labor.GetSmartTransferNode(GameObject, bool)` (`types/Labor.cs:1028`) si la cible porte
  `PortailMarqueur` : rendre un nœud vide (`Node.Empty`) et traiter comme un ordre « traverser ».
- **Première étape obligatoire** (avant le menu) : journaliser lequel des trois est appelé par un clic d'ordre sur un
  portail, de quel côté (hôte/client) et combien d'appels par image pour un groupe. Si aucun ne l'est (portail non
  ciblable : le clic tombe sur le sol derrière), le cas « point touché dans une case du portail » d'`AddMoveToGoal`
  couvre le clic.
- Retenir l'ordre : le préfixe rend `false` (ordre du jeu bloqué) et ajoute le Bricktron au groupe en cours (même image,
  même portail). Le menu (ou le départ direct) est décidé à l'image suivante, dans `Tick`.
- Coexistence avec Logistique : les deux plugins patchent les mêmes méthodes ; le préfixe portail ne fait rien si la
  cible n'est pas un portail (et celui de l'échelle rien si ce n'est pas une échelle). Pas d'ordre de priorité requis.
- Les ordres que le plugin donne lui-même (marche vers A, dégagement) passent par ces mêmes méthodes : un drapeau
  `_ordreInterne` évite de les intercepter ou de les prendre pour un « nouvel ordre du joueur ».

### Faire traverser vers le portail choisi
Recommandé : **deux temps, sans dépendre du calcul de chemin**.
1. Ordre de marche du jeu vers la **case d'entrée de A** (`AddMoveToGoal(labor, entréeA, false, false)`, comme
   `Brouette.MoveTo`, `Brouette.cs:2251-2260`). Voyage mémorisé par Bricktron : `{ portail A, portail B, heure, dernière
   position }`.
2. `Tick` (toutes les 0,2 s, seulement s'il y a des voyages) : Bricktron arrivé sur l'entrée de A (règle du §4) →
   **même routine que `TryTeleport`**, extraite en `Traverser(Transform, XYZ depuis, XYZ vers)` (position, effets
   `PortailArche.Passage` ou bris de cristal, compteur), puis ordre de dégagement autour de B. Vérifier 1 s après que le
   Bricktron est bien près de B (sinon ligne « À SIGNALER » : la locomotion l'a replacé).
Écarté : « ordre de marche vers l'entrée de B en espérant le lien A→B ». Le calcul de chemin choisirait la marche si B
est à moins de ~30 blocs, ou partirait d'un autre portail plus proche du Bricktron ; les liens sont communs à tous
(`Source.Branches`, `Portail.cs:352-357`), on ne peut pas en garder un seul pour un Bricktron.

### Menu : IMGUI (recommandé)
- `MonoBehaviour` du plugin Magique avec `OnGUI` (`useGUILayout = false`, `GUI.Box` + `GUI.Button`, comme
  `Bloques.cs:84,109-127`), dessiné seulement quand un menu est ouvert. Textes refaits à l'ouverture et au rafraîchissement,
  pas à chaque `OnGUI`.
- Écartés : le menu en roue du jeu (Livre `PieMenu_*.txt`, liste fixe, ne peut pas lister des portails variables) et
  l'interface Coherent/Lua (lourde, fragile, rien de comparable dans le projet).
- **Blocage des clics** : (1) `Input.ResetInputAxes()` à chaque image où le menu est ouvert (comme la fenêtre F1) ;
  (2) désactiver les cartes **souris** du joueur Rewired du jeu (`PickingUtility.Player`, par réflexion :
  `controllers.maps.SetMapsEnabled(false, ControllerType.Mouse)`) à l'ouverture et les réactiver à la fermeture, dans un
  `finally`, aussi à la destruction du composant et au changement de scène. Si (2) est introuvable : journaliser
  « blocage souris Rewired ABSENT » et garder le menu (risque : un clic sous le menu peut aussi sélectionner/ordonner,
  à confirmer en jeu). Les clics du menu sont lus dans `OnGUI` (`Event.current`), pas par `Input`.

### Multijoueur
- Les ordres du joueur sont très probablement exécutés **chez l'hôte** (commandes réseau du jeu ; IA et locomotion chez
  l'hôte). Si `AddMoveTo*` n'est appelé que chez l'hôte : chez un client, le préfixe ne voit jamais le clic, donc pas de
  menu.
- **Première version : ordre « traverser » hôte seulement** (la partie solo est un hôte). Chez l'hôte, un ordre venu
  d'un **invité** (reconnu car le Bricktron n'est pas dans la sélection locale, `UIGameSelector`, ou aucun clic droit
  local dans les 0,5 s) : pas de menu chez l'hôte ; s'il n'y a qu'**une** destination, il traverse (aucun choix à
  faire) ; sinon ordre du jeu d'origine (marcher au portail). Ligne de journal dans les deux cas.
- Si le journal montre que `AddMoveTo*` est appelé **chez le client** avant l'envoi réseau : le menu peut s'ouvrir chez
  le client, mais la marche et la traversée doivent être faites par l'hôte ; il faudrait un message réseau propre au mod
  : hors de cette fiche (à refaire en fiche dédiée). Chez un client, laisser alors passer l'ordre du jeu.
- Effets de passage : inchangés (voir `portail-magique.md`, hôte seulement sauf détection locale).

## Réglages (F1, plugin Magique)
Nouvelle section **`Portails`** (le comportement n'est pas de l'apparence).

| Clé | Défaut | Valeur « jeu d'origine » | Plage | Prise en compte |
|---|---|---|---|---|
| `PortailOrdreTraverser` | `true` | `false` (clic sur le portail = marcher jusqu'à lui) | bool | immédiate |
| `PortailMenuToujours` | `false` | sans objet (`false`) | bool | immédiate |

Descriptions F1 :
- `PortailOrdreTraverser` : « Un ordre « aller » sur un portail fait marcher les Bricktrons sélectionnés jusqu'à lui puis
  le traverser. Avec plusieurs destinations, un menu permet de choisir. Désactivé (jeu d'origine) : ils marchent
  jusqu'au portail sans le traverser ; les passages automatiques par le chemin restent. »
- `PortailMenuToujours` : « Ouvrir le menu de destination même quand le portail ne mène qu'à un seul autre portail
  (désactivé : départ direct, pas de menu). »

## Textes visibles
Textes IMGUI du mod (français, comme le bandeau des Bricktrons bloqués) ; anglais si le jeu est en anglais (à confirmer,
voir questions).

| Usage | FR | EN |
|---|---|---|
| Titre du menu | Traverser le portail — {n} Bricktron(s) | Go through the portal — {n} Bricktron(s) |
| Ligne destination | {i} — à {d} blocs, {direction}{, plus haut de h / plus bas de h} | {i} — {d} blocks, {direction}{, h higher / h lower} |
| Directions | devant, derrière, à gauche, à droite, devant à gauche… | ahead, behind, left, right, ahead left… |
| Ligne fixe | Aller au portail sans le traverser | Walk to the portal without going through |
| Ligne fixe | Annuler (Échap) | Cancel (Esc) |
| Message, portail seul | Ce portail n'est relié à aucun autre. | This portal is not linked to any other. |
| Message, pas d'entrée | Ce portail n'a pas de case libre devant lui. | This portal has no free tile in front of it. |
| Message, non atteint | {nom} n'atteint pas le portail. | {name} cannot reach the portal. |
| Message, destination détruite | Le portail choisi n'existe plus. | The chosen portal no longer exists. |

Messages : petit bandeau en haut de l'écran pendant 4 s (style du bandeau `Bloques`), au plus un à la fois.

## Multijoueur, sauvegardes, performances
- **Multijoueur** : voir plus haut ; hôte seulement en première version, à écrire dans le changelog et le README.
- **Sauvegardes** : aucune donnée sauvegardée (voyages et menu en mémoire) ; pas de changement de l'objet portail.
- **Performances** : préfixes qui sortent tout de suite si la cible n'est pas un portail (un `GetComponentInParent` par
  ordre, ou un test de case dans un dictionnaire des cases de portail, refait par `Scan`) ; `Tick` des voyages toutes
  les 0,2 s seulement s'il y en a ; `OnGUI` ne dessine que si le menu est ouvert ; aucune allocation par image hors
  menu ouvert.

## Journal attendu (`LogOutput.log`)
- Au chargement : `[Portail] ordre « traverser » : AddMoveToGoal(…) ; AddMoveToVolumeGoal(…) ; GetSmartTransferNode ok ; blocage souris Rewired ok.` (ou `ABSENT`).
- `[Portail] ordre : clic sur le portail en (x, y, z) par <méthode>, n Bricktron(s) : menu ouvert, k destination(s).`
- `[Portail] ordre : une seule destination (x, y, z) : n Bricktron(s) vont traverser.`
- `[Portail] ordre : destination n°i (x, y, z, d blocs) choisie pour n Bricktron(s).`
- `[Portail] ordre : « aller au portail sans le traverser » pour n Bricktron(s).`
- `[Portail] ordre annulé (Échap | clic droit | clic hors du menu | plus de Bricktron | portail de départ détruit).`
- `[Portail] ordre : X arrive au portail (x, y, z) et traverse vers (x, y, z).` (40 lignes au plus, puis un bilan par minute)
- `[Portail] ordre : X n'atteint pas le portail (chemin introuvable | immobile 10 s | 180 s écoulées).`
- `[Portail] ordre : portail d'arrivée détruit, X reste devant le portail de départ.`
- `[Portail] ordre venu d'un invité : <traverse (une seule destination) | ordre du jeu inchangé>.`
- `[Portail] ordre : X replacé par la locomotion après la traversée (À SIGNALER).` (ne doit pas apparaître)
- Diagnostic de la première étape : `[Portail] ordre (diagnostic) : <méthode> appelée <hôte|client> pour X, cible « … ».`

## Critères d'acceptation
1. Avec deux portails construits, sélectionner un Bricktron et faire un clic droit court sur l'arche du portail A : sans
   menu, il marche jusqu'à A, disparaît avec les effets de passage et réapparaît au portail B ; ligne
   `une seule destination` puis `arrive au portail … et traverse`.
2. Après l'arrivée, il se décale d'une case (l'entrée de B reste libre) et se comporte comme après un ordre « aller »
   normal (un ouvrier rattaché à un chantier y retourne, un soldat reste sur place).
3. Clic droit sur le **sol devant** l'arche : il marche jusque-là et ne traverse pas.
4. Avec trois portails ou plus : le clic d'ordre sur un portail ouvre le menu près du curseur, avant toute marche ; les
   destinations sont numérotées du plus proche au plus loin, avec distance, direction et hauteur cohérentes avec ce que
   montre la caméra.
5. Survoler une ligne fait briller le portail correspondant ; choisir la ligne (clic ou touche du numéro) envoie les
   Bricktrons à A puis vers ce portail-là, même si un autre portail est plus proche du départ.
6. Échap, clic droit, ou clic gauche hors du menu : le menu se ferme, les Bricktrons continuent ce qu'ils faisaient ;
   ligne `ordre annulé (…)`.
7. Pendant que le menu est ouvert, un clic dans le menu ne désélectionne pas les Bricktrons et ne donne aucun ordre du
   jeu à l'endroit cliqué.
8. « Aller au portail sans le traverser » : comportement d'avant (marche jusqu'à l'arche, reste devant).
9. Groupe de 6 Bricktrons : un seul menu ; tous traversent vers la même destination, chacun dès son arrivée, sans
   bouchon durable à l'entrée de A ni de B.
10. Donner un autre ordre à un Bricktron en route : il obéit au nouvel ordre et ne traverse pas.
11. Portail A muré (aucun accès) : message « X n'atteint pas le portail » au plus tard 180 s après, ligne
    `n'atteint pas le portail`, pas de boucle.
12. Détruire le portail choisi pendant la marche : arrivés à A, ils restent devant ; message « Le portail choisi n'existe
    plus ».
13. Un portail seul (aucun autre) ou sans case libre devant lui : le clic d'ordre donne l'ordre du jeu d'origine et le
    message correspondant.
14. Les passages automatiques restent : un Bricktron envoyé travailler loin passe toujours par les portails quand c'est
    plus court (ligne `passe de … à …`).
15. `PortailOrdreTraverser = false` : clic sur un portail = marcher jusqu'à lui, aucun menu, aucun message.
    `PortailMenuToujours = true` : le menu s'ouvre aussi avec deux portails seulement.
16. Les échelles (plugin Logistique) gardent leur ordre « emprunter l'échelle » (ligne `[Échelle] ordre : … emprunte
    l'échelle`).
17. Multijoueur, hôte + invité avec Magique : chez l'hôte, tout ce qui précède ; un ordre de l'invité sur un portail à
    une seule destination fait traverser, à plusieurs destinations donne l'ordre du jeu d'origine (ligne `ordre venu
    d'un invité`). Aucune erreur chez l'invité.
18. Sauvegarder pendant un voyage puis recharger : aucune erreur, Bricktrons immobiles.
19. Aucune ligne `Exception` liée à `[Portail]`, aucun `À SIGNALER`, la souris remarche normalement après chaque
    fermeture du menu (y compris après Échap et après la destruction du portail A menu ouvert).

## Risques
- **Méthode d'ordre inconnue** pour un clic sur le portail (`AddMoveToVolumeGoal`, `AddMoveToGoal`, `SmartTransfer` ou
  autre) : d'où l'étape de diagnostic avant le reste.
- **Côté réseau** de `DirectOrderProject` inconnu : si l'appel a lieu chez le client, la fonction reste hôte seulement.
- **Blocage des clics** : Rewired peut ne pas se laisser couper par réflexion ; un oubli de réactivation laisserait la
  souris morte (d'où le `finally` et le critère 19).
- **Téléportation hors locomotion** : `TryTeleport` déplace le Bricktron pendant un pas de chemin ; le faire à l'arrêt
  pourrait être annulé par `Locomotion4` (replacement) : contrôle à 1 s et ordre de dégagement qui relance la
  locomotion depuis la nouvelle position.
- **Conflit avec Logistique** sur les mêmes méthodes patchées : préfixes indépendants, à vérifier (critère 16).
- **Reconnaissance de l'ordre local chez l'hôte** (sélection locale, clic récent) : une erreur ferait ouvrir un menu à
  l'hôte pour un ordre de l'invité ; repli sûr = ordre du jeu inchangé.

## Questions ouvertes pour l'utilisateur
1. Une seule autre destination : départ direct sans menu (proposé), ou toujours le menu ?
2. Nommer les portails : numéro + distance + direction (proposé, rien à sauvegarder), ou permettre au joueur de leur
   donner un nom (saisie au clavier, nom gardé dans la sauvegarde : plus long à faire) ?
3. À l'arrivée : comportement d'un ordre « aller » normal (proposé), ou rester sur place en « tenir la position » ?
4. Maj + clic (ordre en file) : faut-il qu'il mette la traversée en file après l'ordre en cours ?
5. Multijoueur : accepter « hôte seulement » pour le menu en première version ?
6. Textes du menu en anglais quand le jeu est en anglais, ou français seulement comme les autres bandeaux du mod ?

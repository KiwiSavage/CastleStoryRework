# Portail magique : arche de pierre, voile et lucioles

Plugin : **Magique**. Clé conservée : `Blueprints.CsrPortail` → `ObjetsDynamiques.CsrPortail`.

## Problème / objectif joueur
Retour joueur : « il faudrait une structure plus impressionnante et magique et on pourrait utiliser les petites lucioles
avant qu'un bricktron n'apparaisse et le bruit d'apparition pour la téléportation ». Aujourd'hui : une arche de planches
fine avec une plaque bleue, et un bris de cristal au passage. Objectif : un portail qu'on repère de loin, qui « vit »
même au repos, et une téléportation qui rappelle l'apparition d'un Bricktron (lucioles + son), donc compréhensible sans
explication.

## Comportement d'origine (sources)
- Copie de la statue de chevalier (`Blueprints.KnightStatue`), maillage remplacé par 2 montants + linteau en bois et un
  voile (plaque fine, matière `RawBlueCrystal`) (`mods/Magique/Portail.cs:51-157`). Volume de la statue : 1 case au sol,
  2 de haut (`(0,0,0)` et `(0,1,0)` obstacle/occupy, cases d'accès autour) (`LogOutput.log:199`).
- Passage instantané dans `TryTeleport` (déplacement de `transform.position`) + `Effect()` =
  `EffetsParticules.BreakBlueCrystal` aux deux bouts (`Portail.cs:287-324`). Exécuté là où tourne la locomotion, donc
  **chez l'hôte** : un client ne voit aujourd'hui ni l'effet ni le passage autrement que par le saut de position.
- Luciole du jeu : `Environment.BricktronFirefly` (visuel) et `Environment.Firefly` (objet réseau à comportement)
  (`notes/decompiled/firstpass-full/Brix.External.Factories/Environment.cs:7,43`). Le composant `Firefly`
  (`Brix.Game.Components.Firefly`, `notes/map/Assembly-CSharp-firstpass.tsv:21107-21146` : `TravelTo`, `GoToHeaven`,
  `OnTriggerEnter`, `SpawnableFirefliesForFaction`…) va vers la base et **fait réapparaître un Bricktron** ; il est créé
  par `Transactor.SpawnUNet` à la mort (`Corpse.cs:153-162`).
- Son d'apparition : évènement Wwise `Bricktron_Spawn` (`BricktronSoundEffects.Spawn`, ex. `BuilderAudio.cs:39`), joué
  par `Brix.Audio.SoundEngine.Play(nom, gameObject)` comme dans `FurnaceEffects.cs:28`.

## Comportement visé
**Structure** (maillage procédural comme `Portail.Box` et `Echelle.BuildRoundLadder`, `mods/Logistique/Echelle.cs:418`) :
- Arche **en pierre** (matière d'un bloc de pierre du jeu, sinon celle de la statue d'origine) : deux montants
  0,25 × 0,25 avec base élargie, arc en plein cintre au sommet (8-10 voussoirs), hauteur totale **2,8** ; largeur
  intérieure 0,8 (tient dans la case).
- **Cristaux incrustés** (maillage + matière `RawBlueCrystal`) : 2 par montant (à 0,6 et 1,5), 1 gros en clé de voûte
  (×1,3), légèrement saillants.
- **Voile animé** : quad double face dans l'ouverture, matière copiée du cristal brut, rendue transparente si le shader le
  permet (sinon alpha de la couleur), décalage de texture qui défile (`mainTextureOffset`) et petite rotation d'un
  cristal fantôme au centre ; `Light` ponctuelle bleue (portée 4, sans ombre), légère pulsation (0,8-1,2).
- **Lucioles d'ambiance** : `PortailLucioles` lucioles qui flottent lentement autour de l'ouverture (orbite lente +
  bruit vertical), restent dans un rayon de 1 case.
- **Plan fantôme** : même silhouette (arche + cristaux + voile) avec la matière fantôme du plan de la statue ; sans
  lumière ni lucioles ni animation.

**Volume** : la statue occupe 2 cases de haut ; l'arche de 2,8 déborde dans la 3e case. Proposé : ajouter `(0,2,0)`
en obstacle/occupy au volume de la copie (plan et objet) pour qu'on ne puisse plus poser un bloc dans l'arche. Les
portails déjà posés sous un bloc restent tels quels (pas de revalidation au chargement : l'arche traverse le bloc).

**Téléportation** (le passage lui-même ne change pas : instantané, même règle, même poids 30) :
- **Départ** (case d'entrée A) : son `Bricktron_Spawn` sur le portail A ; une nuée de 10-14 lucioles apparaît autour de
  la position du Bricktron et est **aspirée** en 0,6 s vers le centre du voile A, où elle s'éteint ; le voile A pulse.
- **Arrivée** (case d'entrée B) : son `Bricktron_Spawn` sur le portail B ; 10-14 lucioles **jaillissent** du voile B vers
  la position du Bricktron puis se dispersent et s'éteignent en ~1,2 s.
- Remplace `BreakBlueCrystal` (conservé si `PortailEffetsPassage = false`).
- Passages groupés : au plus 1 nuée par portail et par 0,3 s (les autres passages jouent le son seulement) pour éviter
  une avalanche de particules.

**Lucioles : visuel seulement, jamais le comportement**
- **Interdit** : `Transactor.SpawnUNet(Environment.Firefly…)`, `Factory.Instantiate` d'un objet portant `Firefly`,
  `FireflyNest` ou `NetworkIdentity`. Une vraie luciole rejoindrait la base et ferait **réapparaître un Bricktron**
  (unité gratuite, désynchronisation réseau).
- Méthode : une seule fois, instancier `Factory.Peek(Environment.BricktronFirefly)` **sous un parent inactif** (pas
  d'`Awake`/`OnEnable`), journaliser ses composants (`Fabrique.Dump`), puis `DestroyImmediate` de tout ce qui n'est pas
  `Transform`, `MeshFilter`, `Renderer`, `ParticleSystem`, `Light`, `TrailRenderer` (en particulier `Firefly`,
  `NetworkIdentity`, colliders, `Rigidbody`, `FactoryImprint`, `Trackable`). Ce gabarit privé (non enregistré dans
  une fabrique) est cloné et animé par notre propre composant.
- Repli si l'asset manque ou n'a aucun rendu : `ParticleSystem` créé par le code (points bleu clair additifs, matière
  prise sur `BreakBlueCrystal`).

## Réglages (F1, plugin Magique, section `Apparence magique`)
| Clé | Défaut | Valeur « d'avant » | Plage | Prise en compte |
|---|---|---|---|---|
| `PortailArche` | `true` | `false` (arche en bois v0.30) | bool | prochain lancement |
| `PortailLucioles` | `4` | `0` | 0-12 | immédiate |
| `PortailEffetsPassage` | `true` | `false` (bris de cristal) | bool | immédiate |
| `PortailLumiere` | `true` | `false` | bool | immédiate |

## Textes visibles
Aucun nouveau texte en jeu. Descriptions F1 :
- `PortailArche` : « Arche de pierre avec cristaux incrustés et voile animé (désactivé : arche en bois d'avant). Prise
  en compte au prochain lancement. »
- `PortailLucioles` : « Nombre de lucioles qui flottent autour de chaque portail (0 = aucune). Purement visuelles. »
- `PortailEffetsPassage` : « Lucioles et son d'apparition au départ et à l'arrivée (désactivé : bris de cristal). »
- `PortailLumiere` : « Lumière bleue du voile. »

## Multijoueur, sauvegardes, performances
- **Arche, voile, lumière, lucioles d'ambiance** : construits localement, **visibles par tous les clients qui ont
  Magique**.
- **Effets de passage** : `TryTeleport` ne s'exécute que chez l'hôte. Pour que tous les voient, chaque client détecte
  localement le passage : un Bricktron qui, d'une image à l'autre, quitte une case d'entrée de portail et réapparaît sur
  une autre entrée (saut > 3 cases) déclenche les deux effets. Aucun message réseau. Si cette détection n'est pas faite,
  les effets sont **réservés à l'hôte** (le dire dans le changelog). L'hôte ne doit pas jouer l'effet deux fois.
- **Sauvegardes** : clé et composants sérialisés inchangés (`PortailMarqueur` sans état). Seul changement : la case
  `(0,2,0)` du volume (voir plus haut). Lucioles jamais sauvegardées (pas d'objet de fabrique).
- **Performances** : lucioles animées par un seul composant par portail, coupées hors champ (`isVisible`) ; nuées
  détruites ou recyclées après 2 s ; une lumière sans ombre par portail.

## Critères d'acceptation
1. Le plan fantôme du portail montre une arche en pierre arrondie, des cristaux aux montants et à la clé, plus haute que
   l'ancienne (≈ 3 cases).
2. On ne peut pas poser de bloc dans la 3e case au-dessus d'un portail (si la case `(0,2,0)` est retenue).
3. Construit : arche de pierre, 5 cristaux, voile bleu qui défile, lueur bleue, 4 lucioles qui flottent autour.
4. `PortailLucioles = 0` : plus aucune luciole d'ambiance ; `12` : douze, sans baisse d'images visible avec 6 portails.
5. Au passage d'un Bricktron : au départ, une nuée de lucioles est aspirée dans le voile avec le son d'apparition d'un
   Bricktron ; à l'arrivée, des lucioles jaillissent avec le même son ; plus de bris de cristal.
6. Aucune luciole de portail ne part vers la base et **aucun Bricktron n'apparaît** au cristal (compter les unités avant
   et après 20 passages).
7. Les passages fonctionnent comme avant (journal `[Portail] … passe de … à …`, réseau `tous reliés`).
8. `PortailEffetsPassage = false` : retour au bris de cristal ; `PortailArche = false` + relance : arche en bois d'avant.
9. Une sauvegarde contenant des portails se charge sans erreur et les affiche avec la nouvelle arche.
10. En multijoueur (hôte + client avec Magique) : le client voit l'arche et les lucioles d'ambiance ; il voit aussi les
    effets de passage si la détection locale est implémentée (sinon, noté « hôte seulement »).
11. Aucune ligne `Exception` liée à `[Portail]` ou aux lucioles dans `LogOutput.log` ; la ligne de `Fabrique.Dump` de
    `BricktronFirefly` liste les composants retirés.

## Questions ouvertes
- Accepter d'occuper la 3e case (arche bloquante en hauteur) ou garder 2 cases avec une arche plus basse (2,0) ?
- Faut-il un petit délai (≈ 0,4 s, Bricktron masqué) entre départ et arrivée pour mieux voir l'aspiration ? Proposé :
  non, la téléportation reste instantanée (pas d'effet sur les trajets).
- Le son `Bricktron_Spawn` à chaque passage peut devenir répétitif avec beaucoup de trafic : limiter à 1 son par portail
  et par seconde ?

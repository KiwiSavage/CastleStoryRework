# Portail magique : arche de pierre, voile animé et lucioles

Plugin : **Magique**. Clés conservées : `Blueprints.CsrPortail` → `<fabrique résultat>.CsrPortail` (copie de
`KnightStatue`). Implémentation : `mods/Magique/PortailArche.cs` (0.1.1), appelée par `Portail.Create`
(`mods/Magique/Portail.cs:76-92`). Ordre « traverser » : voir `portail-ordre.md`.

## Problème / objectif joueur
Retour joueur : « il faudrait une structure plus impressionnante et magique et on pourrait utiliser les petites lucioles
avant qu'un Bricktron n'apparaisse et le bruit d'apparition pour la téléportation » (`docs/CHANGELOG.md:52`).
Avant : une arche de planches fine et une plaque bleue plate, et un bris de cristal au passage.
Objectif : un portail qu'on repère de loin, qui « vit » même au repos, et une téléportation qui rappelle l'apparition
d'un Bricktron (lucioles + son), donc compréhensible sans explication.

## Comportement d'origine (sources)
- Avant 0.1.1 : copie de la statue de chevalier, maillage remplacé par 2 montants + linteau en bois et un voile plat en
  matière `RawBlueCrystal` (`Portail.cs:127-169`, `Restyle`, gardé pour `PortailArche = false`). Volume de la statue :
  1 case au sol, 2 de haut.
- Passage : instantané (`transform.position` déplacé, `Portail.Traverser`, `Portail.cs:597-616`), décidé dans
  `TryTeleport` **chez l'hôte seulement** (`Portail.cs:430`) ; effet `EffetsParticules.BreakBlueCrystal` aux deux bouts
  (`Portail.cs:639-649`). Un client ne voit que le saut de position (synchronisé).
- Lucioles du jeu : `Environment.BricktronFirefly` (visuel) et `Environment.Firefly` (objet réseau)
  (`notes/decompiled/firstpass-full/Brix.External.Factories/Environment.cs:7,43`). Le composant `Firefly` rejoint la base
  et **fait réapparaître un Bricktron** (créé par `Transactor.SpawnUNet` à la mort).
- Son d'apparition : évènement `Bricktron_Spawn` (`firstpass-full/Brix.Game.Audio/BuilderAudio.cs:39`), joué par
  `Brix.Audio.SoundEngine.Play(nom, gameObject)`.

## Comportement visé
**Structure** (enfant `CsrArche`, maillages construits par le code ; rendus de la statue neutralisés par
`ApparenceMagique.MasquerOrigine`). L'arche s'étend sur l'axe le plus long de la boîte, ouverture face à la case d'entrée.
| Élément | Dimensions (blocs) | Matière |
|---|---|---|
| Socles ×2 | montant + 0,05 de chaque côté, h 0,25 | pierre du jeu (`Blocks/Stone_Brick`, repli `CsrPierre`) |
| Montants ×2 | section 0,25 × 0,25, de 0,25 à la naissance de l'arc (2,15) | pierre du jeu |
| Arc en plein cintre | 9 voussoirs (joint de 0,006 rad), rayon intérieur 0,4, extérieur 0,65 ; **sommet 2,8** | pierre du jeu |
| Cristaux incrustés ×5 | prismes hexagonaux qui traversent la pierre, pointe vers l'avant : 2 par montant (à 0,6 et 1,5, rayon 0,075), clé de voûte ×1,3 | cristal brut |
| Voile | rectangle + demi-disque double face remplissant l'ouverture (0,8 de large, de 0,05 à 2,55), sans ombre | `CsrVoile` : copie du cristal sur un shader transparent, couleur (0,55 ; 0,80 ; 1 ; α 0,55), teinte (0,30 ; 0,55 ; 0,9 ; 0,5) |
| Cristal du voile | maillage `RawBlueCrystal` ×0,7, centré à 1,3 | matière du voile |

**Volume** : case `(0,2,0)` ajoutée (objet : `occupy | obstacle` ; plan : `fantome` seul, sinon le chantier ne se termine
jamais, `docs/CHANGELOG.md:62`) ; `BoxCollider` porté à 3 cases. On ne peut plus poser de bloc dans l'arche. Un portail
d'une ancienne sauvegarde sous un bloc garde ce bloc (pas de revalidation).

**États**
| État | Rendu |
|---|---|
| **Plan fantôme / en construction** | Même silhouette (arche, cristaux, voile, cristal du voile) en matière fantôme du plan de la statue ; ni lumière, ni animation, ni lucioles. |
| **Construit, au repos** | Voile qui défile (décalage de texture 0,04/s en U, 0,11/s en V, un seul calcul par image pour tous les portails) ; cristal du voile qui tourne à 25°/s ; `Light` ponctuelle (0,45 ; 0,7 ; 1), portée 4, sans ombre, intensité 1 ± 0,2 (période ≈ 2,6 s, déphasée par portail) ; `PortailLucioles` (4) lucioles en orbite lente (rayon 0,45-0,9, hauteur 0,4-2,3, 0,5-0,9 rad/s, ±0,15 en hauteur), sens alternés. |
| **Destination survolée** dans la roue « Traverser » | Lumière 3 ± 1,5, portée 7, cristal à 200°/s (`portail-ordre.md`). |
| **Passage** | voir ci-dessous. |

**Téléportation** (règle et poids 30 inchangés ; 0.2.0 : délai avant le saut, décision utilisateur) :
- **Délai** (hôte) : le Bricktron qui doit passer reste immobile devant le voile, tourné vers lui, pendant
  `PortailDelaiPassage` secondes (0,6), puis il est téléporté. Annulé sans téléportation si le Bricktron meurt ou
  disparaît, si son ordre est annulé ou change, si le joueur lui donne un autre ordre, ou si un des deux portails est
  détruit ou désactivé. Une attente par Bricktron. L'IA (dégagements, relance) ne le déplace pas : sa position est
  réécrite à chaque image après elle. Sauvegarde pendant l'attente : il est enregistré devant le voile, pas téléporté.
- **Départ** (portail A) : son `Bricktron_Spawn` sur A ; nuée de 12 lucioles posées autour du Bricktron (0,7-1,2 bloc,
  vers le haut) **aspirée** pendant le délai (0,6 s au moins) dans le centre du voile A, en accélérant et en rétrécissant
  (×0,2) ; le Bricktron disparaît (saut de position) à la fin du délai.
- **Arrivée** (portail B) : son `Bricktron_Spawn` sur B ; 12 lucioles **jaillissent** du voile B, montent de 0,25, se
  dispersent et s'éteignent en 1,2 s ; le Bricktron apparaît sur l'entrée de B.
- Limites : 1 son par portail et par 0,5 s, 1 nuée par portail et par 0,3 s, 16 nuées en réserve (192 lucioles au plus,
  recyclées) ; les passages en trop jouent seulement le son.
- `PortailEffetsPassage = false` ou nuée impossible : bris de cristal d'avant.

**Lucioles : visuel seulement, jamais le comportement**
- **Interdit** : `Transactor.SpawnUNet` d'une luciole, ou instancier un objet actif portant `Firefly`, `FireflyNest`,
  `NetworkIdentity`.
- Méthode : une seule fois, `Instantiate(Factory.Peek(Environment.BricktronFirefly))` **sous un parent inactif** (aucun
  `Awake`/`OnEnable`) ; destruction de tout ce qui n'est pas `Transform`, `MeshFilter`, `Renderer` (dont
  `TrailRenderer`), `ParticleSystem`, `Light` (lumières éteintes : une seule par portail) ; particules forcées en lecture
  automatique et en boucle. Ce gabarit privé, jamais enregistré dans une fabrique, est cloné et animé par nos composants
  (`LucioleFx` efface traînées et particules à chaque recyclage).
- Clé cherchée dans l'ordre `BricktronFirefly`, `Firefly`, `MinitronFirefly`, `CrystalFirefly`, `BiftronFirefly`, puis
  toute clé de `Environment` contenant « fire ». Repli si rien n'est trouvé, si un composant résiste ou si rien n'est
  visible : `ParticleSystem` créé par le code (points bleu clair (0,65 ; 0,9 ; 1) additifs, taille 0,09, 14/s).

## Réglages (F1, plugin Magique, section `Apparence magique`)
| Clé | Défaut | Valeur « d'avant » | Plage | Prise en compte |
|---|---|---|---|---|
| `PortailArche` | `true` | `false` (arche en bois, 2 cases) | bool | prochain lancement ; décide aussi du volume |
| `PortailLucioles` | `4` | `0` | 0-12 | immédiate |
| `PortailEffetsPassage` | `true` | `false` (bris de cristal) | bool | immédiate |
| `PortailLumiere` | `true` | `false` | bool | immédiate |
| `PortailDelaiPassage` (section `Portails`) | `0.6` | `0` (passage instantané) | 0-2 s, 0 = désactivé | immédiate ; décidé par l'hôte |

## Textes visibles
Aucun nouveau texte en jeu (icône du menu redessinée en arche, `docs/CHANGELOG.md:64`). Descriptions F1 :
`mods/Magique/Plugin.cs:66-77`.

## Multijoueur, sauvegardes, performances
- **Arche, voile, lumière, lucioles d'ambiance** : construits localement, visibles par **tous les clients qui ont
  Magique**. `PortailArche` change le volume : **même valeur obligatoire chez tous les joueurs**.
- **Effets de passage** (0.2.0, décision utilisateur) : **vus par tous les joueurs**, sans message réseau. L'hôte les
  joue au moment de sa décision (aspiration au début du délai, jaillissement à la téléportation). Chaque invité suit
  lui-même les Bricktrons à 5 blocs au plus (horizontale) d'un portail : un Bricktron vu près du portail A puis près
  d'un autre portail B, à 3 blocs au moins, à plus de 10 blocs/s, en 1,5 s au plus, a traversé → les deux effets, avec
  les mêmes limites. On suit la position des portails (pas les entrées, qui viennent du calcul de chemin) et on tolère
  une position reçue lissée sur quelques images. L'hôte ne détecte rien : jamais deux fois. Chez l'invité, l'aspiration
  est jouée au moment du saut (il ne voit pas l'attente commencer).
- **Délai** : décidé et tenu par l'hôte seul ; l'invité voit le Bricktron immobile par la position synchronisée.
- **Sauvegardes** : clé et composants sérialisés inchangés (`PortailMarqueur`, `PortailAnim`, `LucioleFx` sans état
  sérialisé) ; seul changement : la case `(0,2,0)` ; les anciens plans au masque erroné sont réparés à l'activation
  (`PortailPlanVerif`). Lucioles jamais sauvegardées.
- **Performances** : 1 lumière sans ombre par portail ; 1 `Update` par portail (lucioles d'ambiance, défilement), coupé
  hors champ (`isVisible`) ; nuées animées par un seul `Tick` global, qui ne fait rien sans nuée active ; aucune création
  d'objet au passage après la première nuée (réserve).

## Risques
- Une luciole du jeu non nettoyée ferait apparaître des Bricktrons gratuits et désynchroniserait le réseau : d'où le
  parent inactif, le nettoyage avant toute activation et le journal des composants retirés (critère 7).
- Le shader transparent du voile peut manquer : le voile reste opaque (matière du cristal) et ne défile pas (journalisé).
- Son répétitif avec beaucoup de trafic : limité à 2 par seconde et par portail.
- Détection client : un Bricktron qui tombe ou est poussé près de deux portails proches pourrait déclencher un faux
  effet ; exiger un saut ≥ 3 blocs à plus de 10 blocs/s. Si la position reçue de l'hôte est lissée trop lentement
  (plus de 1,5 s), l'invité ne verrait pas l'effet.
- Délai : pendant l'attente, l'animation de marche du jeu peut continuer sur place (la position seule est tenue).

## Critères d'acceptation
1. Le plan fantôme montre une arche arrondie avec cristaux aux montants et à la clé, ≈ 3 cases de haut.
2. Un portail posé se termine (journal `[Portail] plan en (x,y,z) transformé en objet « CsrPortail » (portail reconnu)`).
3. Construit : arche en pierre grise texturée comme les blocs de pierre, 5 cristaux, voile bleu translucide qui défile,
   cristal qui tourne au milieu, lueur bleue, 4 lucioles qui flottent autour.
4. On ne peut pas poser de bloc dans la 3e case au-dessus d'un portail ; journal `[Portail] arche de pierre construite …
   case (0,2,0) : ajoutée`.
5. `PortailLucioles = 0` : aucune luciole d'ambiance ; `12` : douze, sans baisse d'images visible avec 6 portails.
6. Au passage d'un Bricktron (autonome ou sur ordre) : nuée aspirée dans le voile de départ avec le son d'apparition,
   lucioles qui jaillissent du voile d'arrivée avec le même son ; plus de bris de cristal.
7. Journal `[Portail] lucioles : modèle Environment.… , composants : … ; retirés : … ; gardés : …` (ou `… luciole de
   repli`) ; après 20 passages, **aucun Bricktron n'est apparu** (compter les unités avant/après) et aucune luciole ne
   part vers la base.
8. Les passages fonctionnent comme avant (`[Portail] passage (…)`, réseau `tous reliés`).
9. 10 passages en rafale par le même portail : pas plus de 2 sons par seconde, pas de saccade.
10. `PortailEffetsPassage = false` : bris de cristal ; `PortailLumiere = false` : plus de lumière ; `PortailArche = false`
    + relance : arche en bois, 2 cases.
11. Une sauvegarde contenant des portails (et un ancien plan de portail) se charge sans erreur, affiche la nouvelle arche,
    et le plan se termine.
12. Multijoueur (hôte + client avec Magique) : le client voit l'arche, le voile et les lucioles d'ambiance ; à chaque
    passage, le client voit les lucioles et entend le son aux deux portails (journal du client `[Portail] invité :
    passage vu …`), l'hôte une seule fois.
13. Aucune `Exception` liée à `[Portail]`, `PortailAnim` ou aux lucioles dans `LogOutput.log`.
14. Délai : un Bricktron qui passe s'arrête ≈ 0,6 s devant le voile pendant l'aspiration, puis apparaît de l'autre côté
    (journal `[Portail] délai (n/10) : X attend 0,6 s devant le portail …`). Deux Bricktrons ensemble passent tous les
    deux.
15. Pendant le délai : ordre annulé ou changé, Bricktron tué, portail démoli → pas de téléportation, journal
    `[Portail] délai : passage de X annulé (raison) …`, et le Bricktron reprend son nouvel ordre.
16. `PortailDelaiPassage = 0` : passage instantané comme en 0.1.1.
17. Les lucioles des nuées et d'ambiance ne laissent aucune traînée.

## Décisions (0.2.0)
- Détection locale des passages chez les invités : **faite** (effets vus par tous, sans message réseau, limites gardées,
  l'hôte ne joue pas l'effet deux fois).
- Délai avant la téléportation : **oui, ≈ 0,6 s**, Bricktron immobile devant le voile pendant l'aspiration (pas masqué),
  réglage `PortailDelaiPassage` (0 = passage instantané d'avant), décidé par l'hôte seul.

## Questions ouvertes
- Arche bloquante sur 3 cases (retenu en 0.1.1) : convient-elle, ou faut-il une variante basse de 2 cases ?

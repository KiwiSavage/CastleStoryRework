# Météo : la suite (surfaces mouillées, flaques, ciel et vent, orage)

Fiche du 18/12/2026, rédigée à la demande « lancer la roadmap pour la météo ». Elle prolonge, sans les contredire :
`docs/design/meteo.md` (fiche de base, V1), `docs/design/meteo-effets-pluie.md` (toits, éclaboussures, traces de pas :
**un développeur y travaille, cette fiche n'y touche pas**) et `docs/design/meteo-brume.md` (brume basse).
Plugin concerné : `mods/Meteo` (autonome, `fr.kiwisavage.castlestoryrework.meteo`, 0.1.0 non publiée).

Quatre chantiers, dans l'ordre proposé par l'utilisateur :
1. surfaces mouillées (sol et toits plus sombres et plus brillants sous la pluie, puis qui sèchent) ;
2. flaques après une longue pluie, gouttes qui tombent des bords de toit ;
3. ciel et vent (couverture nuageuse qui suit la météo, une direction de vent commune, rafales d'orage) ;
4. orage (éclairs plus spectaculaires, et ce que Météo fournit au mod Ennemis pour ses nuits d'orage).

La section « Découpage en lots » (à la fin) propose un ordre de livraison légèrement différent, et explique pourquoi.

---

## 1. Problème / objectif joueur

Aujourd'hui, une averse se voit **en l'air** (gouttes, assombrissement, éclairs) et depuis peu **au contact** (gouttes
arrêtées par les toits, éclaboussures, traces de pas). Mais le monde lui-même ne change pas : le sol est aussi sec et
mat après vingt minutes de pluie qu'avant, la pluie tombe toujours tout droit, les nuages du jeu gardent la même allure
par grand beau et par orage, et un orage ne fait pas plus peur qu'une averse avec quelques traits blancs.

Ce que le joueur doit ressentir après :
- **Avant la pluie** : le ciel se charge, le vent se lève, la brume et la pluie partent dans la même direction.
- **Pendant** : le château « prend l'eau » : sol et toits foncent et luisent, l'eau s'accumule en flaques sur les
  surfaces planes, des gouttes tombent des avancées de toit.
- **Après** : le monde sèche en quelques minutes, les flaques rétrécissent, les bords de toit gouttent encore un peu.
  On sait qu'il a plu sans avoir regardé l'écran.
- **Pendant un orage** : des éclairs ramifiés qui éclairent les nuages de l'intérieur, parfois un impact tout proche
  avec le tonnerre immédiat ; des rafales qui couchent la pluie. Et, avec le mod Ennemis, une nuit d'orage qui annonce
  plus de volants.

Tout reste **décoratif** (aucun effet de jeu nouveau : les ralentissements et lanternes de `meteo.md` ne changent pas)
et **lisible** : rien ne doit masquer les Bricktrons, les blocs en construction ou les ennemis.

---

## 2. Comportement d'origine

### Jeu d'origine (Castle Story 1.8.8)
- Aucune météo. Ciel, nuages et brume suivent seulement le cycle jour/nuit : `Clouds` (`notes/map/Assembly-CSharp.tsv:22118-22128`,
  dont `Clouds.AppliquerVent`, 19 octets d'IL, non décompilé), `CloudsColor.Update` (tsv:30428-30429),
  `Sunlight` (tsv:30444-30448, dont la distance de brume), `SunGlow` (tsv:32505-32506).
- **Pas de vent visible** : aucune propriété de vent dans les shaders utilisés par le code décompilé (aucun `_Wind`
  ni `WindZone` dans `notes/decompiled/`). Les arbres et la végétation sont des maillages voxel statiques
  (`MegaVoxel.cs:512-544` : couche 17, `isStatic = true`), donc **pas de balancement possible** sans nouvel art.
  Le seul vent est sonore : paramètre Wwise `ENV_Island_Distance` et ambiance `ENV_Island_Ambiance`
  (`SoundbanksInfo.xml` l.217, 482-484), plus les particules `Leaves` et `Dust` (`EffetsParticules.cs:5-29`).
- **Matériaux** :
  - terrain : tableau statique de 56 matériaux partagés FlatWorld (`MatExtender.cs`, repli sur le shader « Diffuse ») ;
  - nature (arbres, rochers, minerais) : **copie par niveau de détail** `new Material(originalMaterials[lod])` puis
    `InitMaterial` (`_WarpTex`, `_TPacking`) (`MegaVoxel.cs:352-356`, `512-544`). Une copie faite pendant que l'original
    est modifié hérite de la valeur modifiée ;
  - blocs du château : matériaux partagés des modèles (couche 10, `MaterialCombineDispatcher`) ;
  - le jeu pose lui-même des `MaterialPropertyBlock` : arbres (`TestWorldConfig3.cs:693-719`, bloc vide posé à la
    création) et `SetFloat("_Threshold")` sur les rochers et minerais abîmés (`BoulderRegistry`, `MineralRegistry`).
    Un bloc posé par le plugin **remplacerait** le leur.
- Pas d'invasion liée au temps : `invasion.lua:185` fixe le budget des vagues sans notion de météo.

### Ce que Météo 0.1.0 fait déjà (code de `mods/Meteo`)
- État décidé par l'hôte (`Meteo.cs:16-23` : `Actuel`, `PhaseActuelle`, `Intensite`, `EnJeu`), diffusé par
  `MeteoNetMsg` n° 9432 aux invités annoncés (n° 9436) ; lecture tolérante des champs ajoutés en fin de message
  (`MeteoNet.cs:30-45`, bloc brume de 15 octets : `versionBrume, brume, brumeCible, brumeVitesse, ventDegres`).
- Pluie : émetteur boîte de 60 × 60 blocs, 30 blocs au-dessus du point visé, gouttes **verticales** à 25 blocs/s,
  rendu étiré (`MeteoRendu.cs:254-330`) ; neige avec un bruit léger (`MeteoRendu.cs:311-318`).
- Toits et éclaboussures (`MeteoGouttes.cs`, plafonds gerbes 600, anneaux 300, `MeteoGouttes.cs:199-209`), traces de
  pas (`MeteoTraces.cs`, 200 au plus).
- Brume basse : direction `ventDegres` **tirée par l'hôte au début de chaque brume** (`MeteoBrume.cs:497`), vitesse
  0,3 à 0,8 bloc/s dérivée de l'angle (`MeteoBrume.cs:469-473`). Texture des nuages du jeu lue sur
  `Clouds` (`MeteoBrume.cs:113-134`), sinon `PillarOfSmoke`, sinon `Dust`.
- Éclairs (`MeteoRendu.cs:364-459`) : seulement en orage d'intensité ≥ 0,6 ; un trait `LineRenderer` « CsrEclair »
  de 150 blocs, 8 à 12 segments, ± 8 blocs de zigzag, largeur 1,2 → 0,4, impact à 60-200 blocs du point visé dans un
  cône de ± 35° ; lumière directionnelle « CsrEclairFlash » à 0,8 ; double flash d'écran 0,08 s + 0,15 s si
  `EclairsFlash` ; 3 éclairs au plus par seconde réelle ; tonnerre retardé de dist/340 × 0,3 s (`meteo.md`).
- **Surfaces mouillées : rien**. `meteo-effets-pluie.md` (effet 2) prévoyait un diagnostic en lecture seule ;
  la décision du 13/12 a remis à plus tard l'écriture et le diagnostic `[Météo] surfaces : …`. Question T4 de cette
  fiche : « sol humide après la pluie, à revoir avec les surfaces mouillées ».
- **Lien avec Ennemis déjà en place, sans dépendance** : `mods/Ennemis/MeteoLien.cs:1-33` lit par réflexion
  `CastleStoryRework.Meteo.Meteo.Actuel` (énumération `Clair, Pluie, Orage, Neige, Brouillard`, orage = 2) et
  `Meteo.EnJeu` ; `Voltrons.cs:156-157` multiplie la part de volants par `BonusOrage` (1,5). Sans Météo : jamais
  d'orage, sans erreur.

---

## 3. Comportement visé

### 3.0 Socle commun : humidité et vent partagés

Deux grandeurs nouvelles, **décidées par l'hôte**, servent à tous les chantiers.

**Humidité** `h` (0 à 1), « à quel point le monde est mouillé » :
- cible selon le temps : Pluie et Orage → intensité courante ; Brouillard → 0,15 ; Neige et Clair → 0 ;
- montée : au plus 1/90 par seconde (une averse forte mouille tout en 1 min 30) ;
- séchage : vers la cible à `1 / (60 × DureeSechageMinutes)` par seconde de jeu (3 min par défaut pour passer de
  1 à 0), **deux fois plus lent la nuit** (heure du jeu entre 20 h et 6 h) ;
- jeu en pause : rien ne bouge ; vitesse de jeu accélérée : suit le temps de jeu ;
- changement de niveau ou retour au menu : remise à 0, pas de reprise depuis la sauvegarde (comme la météo, `meteo.md`).

**Vent** : une direction `ventDegres` (0-359) et une force `ventForce` (0 à 1) :
- force de base selon le temps : Clair 0,15 ; Brouillard 0,05 ; Neige 0,3 ; Pluie 0,35 + 0,25 × intensité ;
  Orage 0,6 + 0,4 × intensité ; multipliée par `ForceVentMax` ;
- direction : tirée par l'hôte au chargement, puis tourne de ± 20° au plus à chaque changement de phénomène, et
  de ± 5° au plus toutes les 2 minutes (jamais de demi-tour brutal) ;
- **la brume utilise cette direction** : quand `Vent` est actif, l'hôte écrit la direction commune dans le champ
  `ventDegres` existant du bloc brume au lieu d'en tirer une à chaque brume. Un invité 0.1.0 reste donc cohérent.
  `Vent` coupé : comportement actuel (une direction par brume) ;
- **rafales** (orage, et pluie forte au-delà de 0,7) : surcroît de force de + 0,3 à + 0,6 pendant 2 à 6 s, toutes les
  10 à 40 s. Les rafales sont **locales** (chaque machine tire les siennes) : elles ne touchent que du décor.

Toutes les autres règles visuelles (inclinaison, nuages, flaques…) se calculent **localement** à partir de `h`,
`ventDegres`, `ventForce` et de l'état météo déjà diffusé.

### 3.1 Surfaces mouillées (chantier 1)

**Rendu visé** : sous la pluie, le terrain et les blocs du château foncent (jusqu'à − 25 % de luminosité de la couleur
du matériau) et, si le shader le permet, deviennent plus brillants (reflet du ciel ou du soleil). L'effet suit `h` :
il apparaît en une minute, persiste après l'averse et disparaît en séchant. La neige ne mouille pas.

**Faisabilité : à trancher par un diagnostic**, parce que les propriétés des shaders du jeu sont inconnues
(Clouds et les shaders ne sont pas décompilés) :
- diagnostic en lecture seule, écrit une fois par partie dans le journal (repris de `meteo-effets-pluie.md`, effet 2) :
  chemin de rendu de la caméra (`actualRenderingPath`), présence de `PostProcessingBehaviour` et de réflexions en
  espace écran, puis pour 3 matériaux de terrain, 3 de blocs et 2 de nature : nom du shader et présence de
  `_Color`, `_Glossiness`, `_Shininess`, `_SpecColor`, `_Metallic`, `_Threshold` ;
- **règle de décision** selon le résultat :
  - **cas A, brillance disponible** (`_Glossiness` ou `_Shininess`/`_SpecColor`) sur le terrain et les blocs :
    écriture **relative** sur la liste fermée des matériaux d'origine (les 56 FlatWorld et les matériaux partagés des
    modèles de blocs), valeur d'origine mémorisée au premier passage : couleur × (1 − 0,25 × h × force), brillance
    d'origine + 0,35 × h × force (plafonnée à 0,8). Écriture au plus 2 fois par seconde, et seulement si `h` a changé
    de plus de 0,02 ;
  - **cas B, couleur seule** (`_Color` mais pas de brillance) : assombrissement seul, réduit à − 15 % × h ; moins
    convaincant, mais lisible parce qu'il suit la pluie et persiste après ;
  - **cas C, rien d'utilisable** (shaders sans ces propriétés) : chantier abandonné, les flaques (3.2) portent seules
    l'idée du sol mouillé.
- **Nature exclue de la première version** : les copies par niveau de détail créées pendant la pluie hériteraient de
  la valeur mouillée et ne seraient jamais restaurées. Pour l'inclure plus tard, il faudrait suivre ces copies
  (suffixe sur `InitMaterial`) et les traiter comme les originaux.
- **Pas de `MaterialPropertyBlock` sur le terrain** : des milliers de morceaux de terrain, et un bloc posé remplacerait
  ceux du jeu (arbres, `_Threshold` des rochers abîmés).
- **Restauration obligatoire** des valeurs d'origine : fin de l'humidité, arrêt de la météo, réglage coupé, retour au
  menu ou changement de niveau (les matériaux partagés survivent au changement de scène), déchargement du plugin.
  Les matériaux ne sont pas dans la sauvegarde, mais la restauration avant `GetJsonGameState` est gardée par prudence,
  comme pour les vitesses (`meteo.md`).
- **Mise en garde honnête** : sous un ciel couvert, le reflet du soleil est faible ; si le jeu rend en « forward »
  sans réflexions, la brillance se verra surtout au coucher du soleil et sous les éclairs. Le gain réel sera jugé sur
  une capture avant/après. Si la différence n'est pas visible, on garde seulement l'assombrissement (cas B).

Cas limites : un bloc posé pendant la pluie utilise le matériau partagé, il est donc mouillé lui aussi (voulu) ;
le gris des bâtiments en construction (plans transparents) ne doit pas être touché : liste fermée, pas de recherche
par nom de shader.

### 3.2 Flaques et gouttes des bords de toit (chantier 2)

**Flaques** :
- apparaissent quand `h ≥ 0,7` depuis au moins 2 minutes ; leur taille suit ensuite `h` ; elles rétrécissent quand
  `h` passe sous 0,5 et disparaissent sous 0,25 ;
- emplacements : là où la pluie touche **souvent une surface horizontale** dégagée (points de collision des gouttes
  de `MeteoGouttes` dont la normale est verticale à 0,9 près), comptés sur une grille de cases de 2 blocs autour du
  point visé ; une case devient flaque quand elle a reçu assez d'impacts ; jamais sous un toit (la pluie n'y arrive pas),
  jamais sur le vide ;
- **place** (retour du 18/12 : bandes grises à bords droits dans un champ) : une case dont une voisine est plus basse
  de plus de 0,05 n'a pas de flaque ; à la création, 12 directions × 5 sondes (0,5 à 2,5 blocs) mesurent la place :
  chaque direction s'arrête au premier point plus haut ou plus bas de 0,05, pas plat ou portant une plante du jeu
  (rangs d'un champ semé, herbes : `PlantRegistry`) ; la flaque et son bord fondu restent dans cette place, rien sous
  0,6 bloc ;
- **répartition naturelle** (retour du 18/12 à 22 h 58, de nuit sur de l'herbe : « c'est trop visible et pas assez
  naturel », une tache gris clair par case, toutes de même taille, en quadrillage) : une case ne peut porter de flaque
  que selon un hasard fixe par case, 30 % à découvert, 45 % contre un bord plus haut, 60 % dans un creux (au moins 2
  voisines plus hautes) ; écart minimal tiré par flaque entre 3 et 6 blocs (moyenne des deux écarts) ; taille × 0,4 à
  × 1,3, tirée au carré (les petites plus fréquentes) ; centre décalé de ± 0,6 bloc dans sa case. Le plafond reste un
  maximum, pas une cible. Une mesure (61 rayons au plus) toutes les 0,3 s de temps
  réel au plus, soit environ 200 rayons/s. Les champs ne sont pas reconnus par le nom de l'objet touché : le rayon touche le maillage commun du
  terrain, ce sont les plantes et le relief des rangs qui écartent les flaques ;
- **rendu réel** (demande de l'utilisateur après la version « discrète » : des flaques réalistes qui reflètent vraiment
  la scène ; réglage local `RefletsReels`, vrai par défaut ; `MeteoFlaquesReflet.cs`). Les shaders du terrain n'ont pas
  de brillance (cas B du lot A) et aucun shader ne peut être compilé : le reflet est calculé par une seconde caméra,
  avec les shaders intégrés à Unity :
  - **plan** : la hauteur de la flaque visible la plus proche du point visé, gardée tant qu'une de ses flaques reste à
    moins de 1,5 × cette distance + 4 blocs ; les flaques à plus de 0,1 de ce plan prennent le rendu de repli ;
  - **caméra de reflet** désactivée, rendue à la main juste avant la caméra du jeu (`Camera.onPreCull`), miroir de
    celle-ci par rapport au plan, projection oblique (rien sous l'eau), culling inversé ; texture sans alpha (RGB565)
    au quart de l'écran, 512 de large au plus ; Forward, sans HDR, anticrénelage, post-traitement, ombres ni composant
    de la caméra du jeu, une seule lumière par pixel, LOD plus grossiers ; couches de la caméra du jeu moins l'interface
    et les couches UnitPhysics / UnitsPicking (les Bricktrons restent reflétés, voulu) ; pluie, neige, éclaboussures, anneaux, traces de pas et flaques masquées ; fond : la skybox du
    jeu, sinon la couleur du ciel ; UV = position du sommet à l'écran de la caméra du jeu au moment du rendu (miroir
    exactement au plan, seul le plan de coupe est un peu plus bas) ;
  - **brouillard de guerre** (toujours présent en mode invasion) : la caméra de reflet n'a pas l'effet d'image du
    brouillard (`CameraCustomImageEffect` ajouté à `Camera.main`) et révélerait les zones cachées ; le reflet est donc
    **limité à R = 20 blocs** autour de chaque flaque reflétée, et une flaque n'entre dans le reflet que si **toute sa
    zone de portée est vue** : `MeteoVision.Vu` sur le centre, 8 points à mi-portée et 8 points sur le cercle de rayon
    R + bord de la flaque (taille maximale, halo compris) + 2 blocs, à la hauteur de la flaque ; résultat gardé par
    flaque, revu pour 8 flaques par passage (10 par seconde), soit toutes en 0,5 s au plus ; faux pour une flaque
    nouvelle et quand le brouillard revient (rendu de repli jusqu'à la vérification) ; les flaques au bord de la vision
    prennent le rendu de repli. Limite : `farClipPlane` ne marche pas (avec la projection oblique, le plan lointain est
    lié au plan de coupe : le long de l'eau, plus aucune limite) ; à la place, une **sphère cache** de la couleur du
    fond, centrée sur la caméra miroir, de rayon d + R (d : plus petite distance caméra → bord d'une flaque reflétée,
    moins 2 blocs), allumée le temps du rendu seulement et dessinée en dernier (file 4000, test de profondeur) ; un
    rayon reflété par une flaque à la distance d' ≥ d s'arrête donc à D − d' ≤ R blocs après l'eau ; les flaques plus
    lointaines ne montrent que la couleur du fond. Sans brouillard de guerre : aucun changement. Journal :
    `brouillard de guerre : reflet limité à 20 blocs, flaques au bord de la vision en repli.` ; le bilan des 5 min donne
    le nombre moyen de flaques en reflet et en repli. Risque accepté : une flaque vue il y a moins de 0,5 s ;
  - **cadence** : une image sur deux (trois si le rendu dépasse 3 ms ou si le jeu est sous 30 images/s, quatre au-delà
    de 5 ms), seulement quand une flaque est dans le champ (sinon maillage caché) ; le chronomètre ne mesure que le
    temps processeur : au-delà de 8 ms en moyenne pendant 10 s, ou jeu sous 25 images/s pendant 10 s reflet affiché,
    repli jusqu'au prochain niveau ; bilan du coût dans le journal toutes les 5 min ;
  - **maillage** dynamique unique (`Sprites/Default`) : par flaque un polygone irrégulier de 28 côtés (rayon bruité
    fixe par flaque, × 0,86 à 1), étiré et tourné comme la silhouette de repli, avec un anneau intérieur (eau pleine
    jusqu'à 0,6 du rayon), un bord fondu et un halo transparent à 1,2 ; UV = position du sommet à l'écran de la caméra
    de reflet, avec une petite ondulation animée (plus forte sous la pluie) ;
  - **couleur par sommet** : Fresnel de 0,2 en vue plongeante à 0,85 en vue rasante (× 0,7 sous une pluie forte) ;
    l'eau garde 70 % de la teinte du sol hors reflet, teinte à peine bleutée ; × `OpaciteFlaques` × 0,65 à 1 selon `h` ;
    le bord de l'eau assombrit seulement (sol mouillé). La nuit, le reflet montre de lui-même le ciel sombre et les
    lanternes ;
- **rendu de repli** (`RefletsReels` faux, qualité basse, zone de portée pas entièrement vue sous le brouillard de
  guerre, création impossible, budget dépassé,
  flaques hors du plan, flaques du plan tant que le reflet n'est pas affiché : avant le premier rendu, caméra sous le plan) :
  particule à plat alignée sur le monde, à 0,04 bloc au-dessus de la surface, rayon d'eau 0,6 à 1,5 bloc × la taille
  tirée, borné par la place :
  - silhouette : atlas 256 × 256 de 4 formes (3 disques fondus), tournée et étirée (0,8 à 1,25) par flaque ; bord
    déformé par un bruit à 3 fréquences, réduit au 1/7 à l'intérieur (pas de marbrure) ; alpha de 0 à 1 sur une large
    bande autour du bord (rien au-delà de 1,2 × le rayon) ; centre un peu plus sombre (0,85) ;
  - eau : mélange alpha d'un bleu-noir, opacité 0,21 à 0,3 × `OpaciteFlaques` (`Particles/Multiply` n'existe pas dans
    le jeu, journal du 18/12 : le chemin multiplicatif a été retiré) ;
  - tache de ciel additive (`Particles/Additive` ; sautée s'il manque) du côté opposé à la caméra, qui ondule
    lentement ; force 0,12 × h × `OpaciteFlaques` × lumière³ (nulle la nuit), moitié moins sous une pluie forte ;
- pendant la pluie, des anneaux
  d'éclaboussure **supplémentaires** tombent dans les flaques (environ 4 par seconde et par flaque à pleine intensité,
  pris dans le plafond des anneaux de `MeteoGouttes`) : les anneaux existants ne sont pas déplacés (écart accepté à la
  relecture du lot E, le 18/12 ; la fiche disait « la moitié des anneaux existants ») ;
- sous la neige, aucune flaque ne naît et celles qui restent sèchent vite ; météo coupée (`MeteoActive`), flaques et
  gouttes disparaissent tout de suite ;
- contrôle toutes les 2 s par un rayon vers le bas : la flaque disparaît si la surface a été retirée (bloc démoli,
  minage) ou si un bloc a été posé dessus ;
- **plafond** : 40 flaques (20 en qualité basse), seulement à moins de 80 blocs de la caméra ; rien au-delà de 120 blocs.

**Gouttes des bords de toit** :
- un « bord » est une case de la grille de rayons (celle de la brume et des toits) où la surface touchée est au moins
  2 blocs plus haute que celle d'une case voisine : l'eau du toit tombe là ;
- pendant la pluie : une grosse goutte lente (départ 0 bloc/s, gravité normale, rendu étiré) tous les 0,3 à 1 s par
  bord, avec une petite gerbe à l'arrivée (gerbe existante) ;
- après la pluie : le rythme ralentit jusqu'à s'arrêter en 60 s × h ;
- **plafond** : 24 bords actifs (12 en qualité basse), 150 gouttes vivantes, seulement à moins de 60 blocs de la caméra.

Cas limites : un toit en construction (blocs fantômes) n'arrête pas la pluie et ne fait pas de bord ; les échelles et
les objets fins ne comptent pas (rayons sur les mêmes couches que les toits).

### 3.3 Ciel et vent (chantier 3)

**Couverture nuageuse** :
- les nuages du jeu (`Clouds`, couleur pilotée par `CloudsColor.Update`) foncent et se ternissent avec le temps :
  Pluie − 30 % × intensité, Orage − 55 % × intensité, Neige − 15 % (gris clair), Brouillard − 10 % ;
- technique : « dernière valeur écrite » en `LateUpdate`, comme la lumière (`MeteoRendu`), sur la couleur que le jeu
  vient d'écrire ; jamais d'écriture permanente, base rendue au jeu dès que la météo cesse ;
- si le diagnostic trouve une propriété de densité ou de seuil sur le matériau des nuages, elle sert à **épaissir**
  la couverture (plus de nuages, pas seulement plus sombres) ; sinon, couleur seule ;
- le vent fait défiler les nuages dans la direction commune, plus vite par orage, **si** `Clouds.AppliquerVent` ou un
  champ de `Clouds` le permet (diagnostic des champs). Sinon, pas de défilement imposé.

**Vent sur la pluie, la neige et la brume** :
- pluie inclinée dans le sens du vent : composante horizontale de 6 blocs/s × `ventForce` (rafales comprises),
  soit une inclinaison de 13° en pluie forte, 25° au plus en rafale d'orage ; l'émetteur est décalé contre le vent
  pour que la pluie couvre toujours le point visé ;
- neige : dérive de 0,5 à 2 blocs/s selon `ventForce`, le bruit actuel est gardé ;
- brume : direction commune (voir 3.0), vitesse actuelle × (0,7 + 0,6 × `ventForce`).

**Rafales** :
- technique proposée : **une `WindZone` directionnelle** créée sous « CsrMeteo » (Unity 5.6), dont la force et les
  pulsations (`windPulseMagnitude`, `windPulseFrequency`) donnent les rafales ; nos systèmes de particules activent leur
  module « forces externes » et la suivent sans calcul par particule ;
- à chaque rafale près du point visé : quelques feuilles `Leaves` (près des arbres) ou un voile de poussière `Dust`
  (sur le sable ou la roche), 1 émission par rafale, 30 particules au plus ;
- son : un souffle généré par `MeteoSon` (le plugin génère déjà ses sons), volume selon la rafale et `VolumeSons`.
  Le paramètre Wwise `ENV_Island_Distance` du jeu n'est **pas** écrit dans un premier temps : on ne sait pas qui
  l'écrit ni à quel rythme (diagnostic d'abord) ;
- **fumées du jeu** (cheminées, feux, fournaises : systèmes de particules du jeu dont le nom contient « Smoke ») :
  si l'option est active, leur module « forces externes » est activé pour qu'elles se couchent dans le vent, valeur
  d'origine mémorisée et remise à l'arrêt. On ne touche qu'aux instances de la scène, jamais aux modèles.

**Hors de portée** : balancement des arbres et de l'herbe (pas de propriété de vent dans les shaders, maillages
statiques). La tempête de sable du désert (`meteo.md`, idées) reste une idée pour plus tard.

### 3.4 Orage (chantier 4)

**Éclairs plus spectaculaires** (tout reste décoratif, rien n'est frappé) :
- **ramifications** : 1 à 3 branches par éclair, tirées sur les segments du tiers supérieur, longueur 20 à 50 % du
  trait principal, largeur moitié, mêmes zigzags ; un `LineRenderer` par branche, réutilisé (réserve de 8 traits) ;
- **éclair dans les nuages** : un éclair sur trois ne descend pas au sol ; il illumine seulement les nuages
  (couleur des nuages × 2,5 pendant 0,1 s puis 0,15 s, au rythme du double flash actuel) et fait gronder un tonnerre
  plus sourd ; la lumière directionnelle n'est pas allumée ;
- **impact proche** : probabilité `EclairsProches` (15 % par défaut) qu'un éclair tombe à 25-60 blocs du point visé ;
  tonnerre immédiat et plus fort (claquement), flash à 1,0 au lieu de 0,8, petite gerbe d'étincelles à l'impact si un
  effet purement visuel du jeu convient (à choisir parmi `EffetsParticules`, **jamais** `ExplosionGameplay`) ; jamais
  dans un rayon de 20 blocs de la caméra ;
- règles gardées : seulement en orage d'intensité ≥ 0,6, 3 éclairs au plus par seconde réelle, `EclairsFlash` coupé
  supprime **tous** les flashs (écran, lumière, nuages) pour la photosensibilité, les traits restent.

**Ce que Météo fournit à Ennemis (aucune dépendance entre les deux mods)** :
1. **Contrat actuel garanti** : `CastleStoryRework.Meteo.Meteo.Actuel`, `Meteo.EnJeu` et l'ordre de l'énumération
   `Phenomene` (`Clair = 0, Pluie = 1, Orage = 2, Neige = 3, Brouillard = 4`) ne changent plus de nom ni de valeur,
   puisque `Ennemis 0.1.0` les lit (`MeteoLien.cs:1-33`).
2. **Façade publique stable** pour les lecteurs futurs : classe statique `CastleStoryRework.Meteo.EtatPublic`,
   lisible par réflexion, en lecture seule :
   `Version` (int, 1), `EnJeu` (bool), `Phenomene` (int, même codage), `Intensite` (0-1), `Orage` (bool, orage en cours),
   `OrageFort` (bool, intensité ≥ 0,6 : les éclairs tombent), `SecondesRestantes` (float), `Humidite`, `VentDegres`,
   `VentForce`. Sur un invité, ces valeurs sont celles reçues de l'hôte (les vagues sont décidées par l'hôte de toute façon).
3. **Demande d'orage** (pour les « nuits d'orage » d'Ennemis) : méthode statique publique
   `EtatPublic.DemanderOrage(float minutes)` appelée par réflexion, qui renvoie `true` si elle est acceptée.
   Acceptée seulement sur l'hôte (ou en solo), si `MeteoActive`, `Orage` et le mode de jeu sont autorisés, et si
   `AccepterDemandesOrage` est actif ; l'orage arrive alors par la transition normale (`TransitionSecondes`) et dure
   au moins `minutes` (2 à 15). Refusée sinon, sans erreur. Une demande pendant un orage en cours le prolonge.
   Ennemis décide quand demander (sa fiche, pas celle-ci) ; Météo ne connaît pas Ennemis.

---

## 4. Réglages (F1)

« H » : en multijoueur, c'est la valeur de l'hôte qui compte (suffixe de description existant). « L » : réglage local.

| Section | Clé | Défaut | Jeu d'origine | Plage | Portée | Lot |
|---|---|---|---|---|---|---|
| Meteo | `AccepterDemandesOrage` | vrai | faux | oui/non | H | A |
| CielEtVent | `Vent` | vrai | faux (pluie verticale, une direction par brume) | oui/non | H | A |
| CielEtVent | `ForceVentMax` | 1 | 0 | 0-2 | H | A |
| CielEtVent | `Rafales` | vrai | faux | oui/non | L | B |
| CielEtVent | `NuagesSelonMeteo` | vrai | faux | oui/non | L | B |
| CielEtVent | `FumeesDansLeVent` | vrai | faux | oui/non | L | B |
| SolMouille | `DureeSechageMinutes` | 3 | (sans objet) | 1-15 | H | A |
| SolMouille | `SurfacesMouillees` | selon diagnostic (vrai si cas A ou B) | faux | oui/non | L | D |
| SolMouille | `ForceSurfacesMouillees` | 1 | 0 | 0-1,5 | L | D |
| SolMouille | `Flaques` | vrai | faux | oui/non | L | E |
| SolMouille | `OpaciteFlaques` | 1 | (pas de flaques) | 0-1,5 | L | E |
| SolMouille | `RefletsReels` | vrai | (pas de flaques) | oui/non | L | E |
| SolMouille | `GouttesBordsDeToit` | vrai | faux | oui/non | L | E |
| Rendu | `EclairsRamifies` | vrai | faux | oui/non | L | C |
| Rendu | `EclairsDansLesNuages` | vrai | faux | oui/non | L | C |
| Rendu | `EclairsProches` | 15 | 0 | 0-50 % | L | C |
| Test | `DiagnosticSurfaces` | vrai (une ligne par partie) | faux | oui/non | L | A |
| Test | `ForcerHumidite` | -1 (auto) | -1 | -1 ou 0-1 | H | A |

Descriptions F1 (français, avec la valeur « jeu d'origine ») :
- `AccepterDemandesOrage` : « Laisse un autre mod (Ennemis, nuits d'orage) demander un orage. Jeu d'origine : jamais. »
- `Vent` : « Un vent commun pousse la pluie, la neige, la brume et les fumées dans la même direction. Désactivé : pluie
  verticale, brume avec sa propre direction (comportement de Météo 0.1.0). Jeu d'origine : pas de vent visible. »
- `ForceVentMax` : « Multiplie la force du vent (0 = air calme). Jeu d'origine : 0. »
- `Rafales` : « Coups de vent pendant les orages et les fortes pluies : feuilles, poussière et souffle. Jeu d'origine : aucun. »
- `NuagesSelonMeteo` : « Les nuages foncent sous la pluie et l'orage. Jeu d'origine : mêmes nuages par tous les temps. »
- `FumeesDansLeVent` : « Les fumées des feux et des cheminées se couchent dans le vent. Jeu d'origine : fumée droite. »
- `DureeSechageMinutes` : « Temps pour que le sol sèche complètement après une forte pluie (deux fois plus la nuit). »
- `SurfacesMouillees` : « Le sol et les blocs foncent et brillent sous la pluie, puis sèchent. Jeu d'origine : jamais. »
- `ForceSurfacesMouillees` : « Intensité de l'effet de sol mouillé. Jeu d'origine : 0. »
- `Flaques` : « Des flaques se forment sur les surfaces planes après une longue pluie. Jeu d'origine : aucune. »
- `OpaciteFlaques` : « Intensité des flaques : à quel point elles assombrissent le sol, et leur petit reflet de ciel (1 = normal, sol mouillé 25 à 40 % plus sombre ; 1,5 = plus marquées). Jeu d'origine : pas de flaques. 0 = flaques désactivées. »
- `GouttesBordsDeToit` : « L'eau goutte des bords de toit pendant et juste après la pluie. Jeu d'origine : aucune. »
- `EclairsRamifies` : « Éclairs avec des branches. Jeu d'origine : pas d'éclairs. »
- `EclairsDansLesNuages` : « Certains éclairs illuminent seulement les nuages. Jeu d'origine : pas d'éclairs. »
- `EclairsProches` : « Part des éclairs qui tombent près de la caméra, avec un tonnerre immédiat (0 = jamais). »
- `DiagnosticSurfaces` : « Écrit dans le journal les shaders du sol, des blocs et des nuages (aide au développement). »
- `ForcerHumidite` : « Test : impose le niveau d'humidité (-1 = automatique). »

Le ConfigurationManager affiche les noms de section et de clé tels quels ; ajouter `CielEtVent` → « Ciel et vent » et
`SolMouille` → « Sol mouillé » dans `NomsFrancais.cs` s'il traduit les sections.

---

## 5. Textes visibles

- **Aucun nouveau bandeau** : l'arrivée de l'orage est déjà annoncée par `MeteoBandeau` ; le vent et l'humidité se voient.
- Une demande d'orage acceptée (Ennemis) utilise le bandeau d'orage existant, sans texte supplémentaire.
- Textes F1 : ci-dessus (français). Les README anglais des paquets décriront les options ainsi :
  *Wind* (« a shared wind tilts rain and snow and pushes mist and smoke »), *Gusts*, *Clouds follow the weather*,
  *Wet surfaces*, *Puddles*, *Dripping roof edges*, *Branched lightning*, *Cloud lightning*, *Close strikes*.
- Lignes de journal attendues par le testeur (non visibles en jeu) :
  - `[Météo] surfaces : rendu <chemin>, post-traitement <oui/non>, terrain <shader> [_Color, _Glossiness…], blocs …, nature …, nuages …` (une fois par partie) ;
  - `[Météo] nuages : champs Clouds <liste>, vent appliqué par <champ ou « rien »>` ;
  - `[Météo] vent : <degrés>°, force <0,00>` à chaque changement de phénomène ;
  - `[Météo] humidité : <0,00> (cible <0,00>)` toutes les 30 s si `JournalDetaille` ;
  - `[Météo] surfaces mouillées : <n> matériaux suivis, cas <A/B/C>` et `[Météo] surfaces : valeurs d'origine remises (<n>)` ;
  - `[Météo] orage demandé par un autre mod : <minutes> min, accepté/refusé (<raison>)` ;
  - `[Météo] réseau : suite reçue de l'hôte (humidité <0,00>, vent <degrés>°, force <0,00>)`.

---

## 6. Multijoueur, sauvegardes, performances

### Réseau : extension du message 9432
Nouveau bloc **ajouté après le bloc brume**, avec son propre octet de version (13 octets) :

| Champ | Type | Sens |
|---|---|---|
| `versionSuite` | byte | 1 ; 0 = bloc absent |
| `humidite` | float | niveau courant de l'hôte |
| `humiditeCible` | float | cible courante (l'invité interpole entre deux messages) |
| `ventForce` | float | force de base, hors rafales |

- La direction du vent passe par le champ `ventDegres` du bloc brume (voir 3.0) : pas de doublon, et un invité 0.1.0
  voit déjà la brume dans le bon sens.
- Lecture tolérante sur le modèle existant : `if ((int)r.Position + 13 <= r.Length)`, sinon `versionSuite = 0` et
  l'invité calcule humidité et vent lui-même à partir de l'état reçu (même règle que l'hôte, au pire légèrement décalé).
- Envoi aux mêmes moments qu'aujourd'hui (changement de phase, toutes les 30 s, annonce d'un invité). Pas de message
  nouveau, pas de numéro réseau nouveau.
- **Hôte seulement** : humidité, direction et force du vent, acceptation des demandes d'orage, état de `EtatPublic`
  qui fait foi. **Local** : rafales, nuages, surfaces mouillées, flaques, gouttes de bord de toit, éclairs (positions
  et branches), fumées. Deux joueurs peuvent donc voir des flaques à des endroits un peu différents : sans conséquence.

### Sauvegardes
- **Rien n'est sauvegardé** : humidité et vent repartent de zéro au chargement, comme la météo.
- Les seules écritures dans des objets du jeu (matériaux partagés, fumées, couleur des nuages) sont restaurées avant
  `GetJsonGameState`, au retour au menu, au changement de niveau et à l'arrêt. Aucune n'entre dans le JSON de sauvegarde.
- La demande d'orage ne change pas la sauvegarde.

### Performances et plafonds
| Élément | Coût | Plafond (qualité basse : moitié) |
|---|---|---|
| Humidité, vent | quelques calculs 4 fois/s | — |
| Surfaces mouillées | écriture de ~60-150 matériaux, 2 fois/s au plus, seulement si `h` change | liste fermée |
| Flaques | 2 systèmes de particules (eau, reflets), grille de 2 blocs, rayon de contrôle toutes les 2 s, mesure de place à la création (~200 rayons/s au plus) | 40 flaques, < 80 blocs |
| Reflet réel des flaques | 1 caméra rendue une image sur 2 à 4 dans une texture ≤ 512 de large, Forward sans ombres ni post-traitement, 1 lumière par pixel (attendu 1 à 3 ms par rendu) ; 1 maillage dynamique (3400 sommets au plus) mis à jour 10 fois/s, UV et couleurs à chaque rendu ; aucune allocation par image | coupé au-delà de 8 ms de temps processeur pendant 10 s ou sous 25 images/s pendant 10 s ; repli en qualité basse ; brouillard de guerre : reflet limité à 20 blocs (sphère cache, 17 tests de vision pour 8 flaques par passage) |
| Gouttes de bord de toit | 1 système, détection sur la grille de rayons existante | 24 bords, 150 gouttes, < 60 blocs |
| Rafales | 1 `WindZone`, ~30 particules par rafale | 1 rafale à la fois |
| Nuages | 1 écriture de couleur par image | — |
| Éclairs | réserve de 8 `LineRenderer` | 3 éclairs par seconde réelle (inchangé) |
| Fumées | module activé une fois par système trouvé, recherche toutes les 10 s | 64 systèmes suivis |

Aucune recherche de type `FindObjectsOfType` à chaque image : recherche des fumées et des nuages espacée (10 s), et
seulement quand la météo est active.

---

## 7. Critères d'acceptation

### Lot A : socle (diagnostic, humidité, vent, contrat Ennemis)
1. Au chargement d'une partie, le journal contient une ligne `[Météo] surfaces : …` donnant le chemin de rendu et les
   shaders du terrain, des blocs, de la nature et des nuages, et une ligne `[Météo] nuages : …` ; aucune erreur.
2. Pendant une pluie forte forcée (`ForcerMeteo`), les gouttes tombent en biais, toutes dans la même direction ;
   l'inclinaison est plus forte en orage.
3. Avec `Vent` coupé, la pluie tombe verticalement comme en 0.1.0.
4. Une brume qui apparaît après la pluie dérive dans la même direction que la pluie inclinée.
5. La direction du vent ne fait jamais de demi-tour : d'une averse à la suivante, elle change de 20° au plus (journal `[Météo] vent`).
6. Avec `JournalDetaille`, `[Météo] humidité` monte pendant la pluie, puis redescend à 0 en environ 3 min de jeu
   après la fin (6 min la nuit) ; `DureeSechageMinutes = 10` allonge ce délai.
7. En multijoueur, l'invité reçoit `[Météo] réseau : suite reçue de l'hôte …` et voit la pluie inclinée dans le même
   sens que l'hôte ; un invité avec Météo 0.1.0 continue de recevoir la météo sans erreur.
8. Avec Ennemis installé, un orage donne toujours la ligne `Ennemis : vague …, (orage ×1,5)` (contrat actuel intact).
9. Un mod qui appelle `EtatPublic.DemanderOrage(5)` sur l'hôte obtient un orage dans la minute (journal « accepté »),
   qui dure au moins 5 min ; sur un invité, ou avec `Orage` coupé, la demande est refusée sans erreur.

### Lot B : ciel et vent
10. Sous la pluie, les nuages sont nettement plus sombres que par temps clair ; en orage, encore plus ; ils retrouvent
    leur couleur en fin de transition ; la nuit, ils ne deviennent pas plus clairs que le ciel.
11. Avec `NuagesSelonMeteo` coupé, les nuages sont identiques au jeu d'origine par tous les temps.
12. En orage, des rafales visibles : la pluie se couche davantage pendant quelques secondes, des feuilles ou de la
    poussière passent près du point visé, un souffle se fait entendre.
13. La fumée d'un feu ou d'une fournaise se couche dans la direction du vent pendant la pluie, puis redevient droite
    au retour du temps clair ou quand `FumeesDansLeVent` est coupé.
14. Aucune baisse d'images par seconde perceptible par rapport au lot A sur une grande carte (comparaison avec F10 de Diag si besoin).

### Lot C : orage
15. Les éclairs au sol ont des branches visibles ; avec `EclairsRamifies` coupé, ils redeviennent un trait simple.
16. Environ un éclair sur trois éclaire seulement les nuages, sans trait au sol, avec un tonnerre sourd.
17. De temps en temps (environ 1 sur 7), un éclair tombe près de la caméra, avec un claquement immédiat ; jamais à moins de 20 blocs.
18. Avec `EclairsFlash` coupé, aucun flash (écran, lumière, nuages) : seuls les traits restent visibles.
19. Aucun bloc, Bricktron ou ennemi n'est touché par un éclair.

### Lot D : surfaces mouillées (seulement si le diagnostic donne le cas A ou B)
20. Capture avant/après une pluie forte au même endroit et à la même heure : sol et blocs plus sombres (et plus
    brillants dans le cas A) ; arbres et rochers inchangés.
21. Après la pluie, l'effet s'estompe progressivement et disparaît en même temps que l'humidité tombe à 0.
22. Un bloc posé pendant la pluie est mouillé comme ses voisins ; les plans de construction transparents ne changent pas.
23. Quitter vers le menu pendant la pluie puis recharger une partie par temps clair : sol et blocs ont leur aspect
    d'origine (ligne `valeurs d'origine remises`).
24. Sauvegarder pendant la pluie, recharger : aucune différence d'aspect une fois sec, aucune erreur.
25. Avec `SurfacesMouillees` coupé en pleine pluie, l'aspect d'origine revient tout de suite.

### Lot E : flaques et bords de toit
26. Après au moins 2 minutes de pluie forte, des flaques apparaissent sur les sols plats dégagés, jamais sous un
    toit ni au-dessus du vide ; des anneaux d'éclaboussure tombent en plus dans les flaques. Elles ressemblent à de
    l'eau : elles **assombrissent** le sol (jamais de tache plus claire que lui ni d'aplat gris), avec un petit reflet
    de ciel le jour, et se voient à peine de nuit ; leur bord est doux et irrégulier, jamais droit ni coupé par le
    relief voisin (rangs d'un champ, bord de bloc) ; pas de bande continue de flaques fondues ; clairsemées, de tailles
    très variées, sans quadrillage.
27. Une flaque disparaît dans les 2 s quand on démolit ou mine le bloc qui la porte, ou quand on pose un bloc dessus.
28. Les flaques rétrécissent puis disparaissent en séchant ; jamais plus de 40 à la fois.
29. Des grosses gouttes tombent des bords des toits pendant la pluie, et continuent un peu moins d'une minute après.
30. Avec `Flaques` et `GouttesBordsDeToit` coupés, plus aucune flaque ni goutte de bord, le reste de la pluie est inchangé.

---

## 8. Découpage en lots (recommandation)

| Lot | Contenu | Pourquoi à cette place |
|---|---|---|
| **A, socle** | diagnostic surfaces et nuages, humidité et vent décidés par l'hôte (bloc 9432), pluie et neige inclinées, brume dans le vent commun, `EtatPublic` et `DemanderOrage` | peu coûteux, visible tout de suite (pluie en biais), et il **lève l'inconnue** des shaders dont dépend le chantier 1 |
| **B, ciel et vent** | nuages assombris, rafales (`WindZone`, feuilles, poussière, souffle), fumées dans le vent | s'appuie sur le vent du lot A ; gros gain d'ambiance pour peu de risque |
| **C, orage** | branches, éclairs dans les nuages, impacts proches | indépendant, court ; rend les nuits d'orage d'Ennemis plus marquantes |
| **D, surfaces mouillées** | selon le cas A/B/C du diagnostic | remonte juste après A si le diagnostic est favorable (cas A) ; abandonné en cas C |
| **E, flaques et bords de toit** | flaques, gouttes de bords | le plus coûteux en réglage ; dépend de l'humidité (A) et profite des statistiques de collision des toits |

L'utilisateur avait placé les surfaces mouillées en premier. Je les fais précéder du lot A parce que, sans connaître
les propriétés des shaders, on ne peut ni promettre le rendu ni chiffrer le travail ; le diagnostic tient en une ligne
de journal et part avec le premier lot. Si le journal montre une brillance utilisable, l'ordre devient A, D, B, C, E.

Tout touche `mods/Meteo` seulement (une seule version par cycle) ; aucun changement dans Ennemis n'est nécessaire pour
les lots A à E (la demande d'orage côté Ennemis sera une tâche de la fiche Ennemis).

---

## 9. Questions ouvertes

Reportées dans `docs/QUESTIONS.md`, section « Suite de la Météo (18/12) », chacune avec ma recommandation :
1. Ordre des lots : A (socle et vent) avant les surfaces mouillées ?
2. Surfaces mouillées en cas B (assombrissement seul, sans brillance) : le garder ou abandonner ?
3. Inclure la nature (arbres, rochers) dans le sol mouillé plus tard, au prix d'un suivi des copies de matériaux ?
4. Le vent commun remplace la direction tirée à chaque brume ?
5. Fumées du jeu couchées par le vent (on modifie des objets du jeu en mémoire, restaurés à l'arrêt) ?
6. Impacts d'éclairs proches : 15 % par défaut, trop ?
7. Autoriser Ennemis à demander un orage pour ses nuits d'orage (`AccepterDemandesOrage` actif par défaut) ?
8. Flaques et gouttes de bord : locales (positions différentes selon les joueurs) ?

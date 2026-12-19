# Protocole de test en jeu : Météo 0.1.0

Plugin `fr.kiwisavage.castlestoryrework.meteo` (mods/Meteo), jamais testé en jeu jusqu'ici.
Références : `docs/design/meteo.md` (critères M1 à M19, plus M13 bis et M13 ter ; la lettre renvoie à la fiche, le numéro à celui de la fiche), `docs/design/meteo-effets-pluie.md`
(critères E1 à E17 pour les effets de pluie, E18 à E28 pour les traces de pas), `docs/design/meteo-brume.md` (critères B1 à B19),
et l'entrée Météo 0.1.0 de `docs/CHANGELOG.md`.

Vérification avant la partie (18/12/2026) : la compilation Release passe (0 avertissement, 0 erreur). La DLL
`work\Castle Story\BepInEx\plugins\CastleStoryRework.Meteo.dll` est identique à celle de `bin\Release`
(même taille et même date) : rien à copier.

**Résultat du 19/12/2026 (cycle Météo 0.1.2) : OK** (retour joueur : « la météo est testé ca fonctionne »). La partie
tournait avec la DLL 0.1.1, et la 0.1.2 ne change que le numéro de version et la description (même code). Journal : deux
orages (dont un forcé par F1) et une pluie, avec montée, plateau, descente et retour au clair ; brume du matin et brume
après l'orage, puis dissipation ; Bricktrons ralentis (facteur 0,90 à 0,91) ; sons générés ; aucune erreur. La DLL 0.1.2
a été installée dans `work` après la partie.

Le test complet est long. On peut le faire en plusieurs séances, **une partie (A, B, C, D, E) par séance**.
Il faut alors me rendre le journal de **chaque** séance, car le jeu écrase `LogOutput.log` au lancement suivant
(la séance précédente reste dans `LogOutput.log.1`, puis elle est perdue).

---

## 0. Préparation

1. Jeu fermé, copier `work\Castle Story\BepInEx\config\fr.kiwisavage.castlestoryrework.meteo.cfg` à côté sous le nom
   `….cfg.sauve`. Ce fichier servira à revenir aux réglages d'origine à la fin.
2. Lancer le jeu. Appuyer sur F1, page **Météo**, section **Test**, et mettre **JournalDetaille = true**.
   Ce réglage reste actif pour tout le test : sans lui, une partie des lignes de journal citées plus bas n'apparaît pas.
3. Pendant le jeu, **noter l'heure réelle** (horloge de Windows) de chaque problème, et prendre une capture (F12 Steam ou Impr. écran).
4. Pour mesurer les FPS, utiliser le compteur de FPS de Steam (Paramètres > En jeu). Sinon, juger à l'œil (fluide ou saccadé).
5. Cartes à prévoir :
   - **Carte verte** (herbe, arbres), en **bac à sable**, avec 20 à 50 Bricktrons. Construire tout près du départ :
     un **toit plat de 5×5 blocs** sur des piliers, à 3 ou 4 blocs de haut ; un **escalier** ou une **pente** ; une **échelle**
     si le plugin Logistique est installé (avec une brouette, pour l'étape C13).
   - **Carte d'hiver** (neige) et **carte de désert**, en bac à sable, pour les étapes B9 et A12.
   - **Conquête** (ou Invasion), avec le brouillard de guerre (zones noires non explorées), pour A16, B13 et C14.
6. Dans F1, **ne rien modifier d'autre** que ce que demande chaque étape. À la fin de chaque étape, remettre la valeur
   indiquée entre parenthèses (« remettre … »).

### Étape 0 : journal au chargement de la première carte (à me rendre, rien à faire à l'écran)
Charger la carte verte, attendre 10 s, puis continuer. Je chercherai dans le journal :
- `Castle Story Rework` (en-tête) et `Météo` **0.1.0** dans la liste des plugins chargés ;
- 5 lignes `Patch OK` :
  `GameObjectSerializer.GetJsonGameState`, `Occupation.OnJobChange`, `Profession.set_CharacterLevel`,
  `ActivateAtNight.BrixSlowUpdate`, `AnimationEventBoard.NewEvent`, ainsi que `Abonnement OK : SceneManager.activeSceneChanged`.
  Une absente, ou `[Météo] ralentissement désactivé`, ou `Patch AnimationEventBoard.NewEvent :` = **échec** ;
- `[Météo] niveau prêt : biome …, mode …, météo …, premier tirage dans … s` ;
- `[Météo] rendu : Sunlight …, soleil …, lune …, brume du jeu …, brouillard Unity …, shader des particules …, qualité du terrain …`
  (si `aucun shader de particules trouvé` = échec) ;
- `[Météo] effets pluie : arrêt par les toits oui, collision …, éclaboussures x1,0 (600 + 300, anneaux oui), pas oui, traces de pas oui (plafond 200, piste animation, à confirmer à la première pluie)` (critère B1/E15) ;
- `[Météo] couche du terrain : n « nom » …` (ou `pas encore lue, repli`, qui doit être suivie plus tard de la ligne normale) ;
- `[Météo] brume basse : texture « … » (nuages du jeu | fumée PillarOfSmoke | poussière Dust | générée), shader …, plafond 90 + 50 (qualité haute) …` (critère B1) ;
- `[Météo] son : unity ok` (ou `wwise seulement`).

---

## Partie A : météo de base (meteo.md et meteo-effets-pluie.md)

Dans chaque étape, « ForcerMeteo » est le réglage F1 Météo > Test > ForcerMeteo.

| N° | Action | Résultat attendu | Échec si | Critère |
|---|---|---|---|---|
| A1 | ForcerMeteo = **Pluie**. Noter l'heure. | En 5 s au plus : pluie visible autour du point visé, bandeau « Météo forcée : pluie. » (puis éventuellement « Il commence à pleuvoir. »). Ciel légèrement assombri. | Rien après 10 s ; pluie seulement autour de la caméra et pas du point visé ; écran noir. | M1, E1 |
| A2 | Zoomer au maximum, puis dézoomer au maximum. Faire tourner la caméra. | La pluie suit le point visé. Au-delà d'environ 250 blocs de distance, il n'y a plus de particules, seulement l'assombrissement. Pas de « boîte » visible de gouttes qui découpe le paysage. | Boîte de pluie visible avec des bords nets ; pluie restée sur place quand la caméra bouge. | M2, E12 |
| A3 | Sous la pluie, regarder le sol de près : herbe, puis le **toit 5×5**, puis **sous** le toit. | De petites gerbes et des anneaux se forment là où les gouttes touchent le sol et le toit. **Aucune goutte ne tombe sous le toit.** | Gouttes qui traversent le toit ; aucune gerbe au sol. | E1, E2 |
| A4 | Viser le **bord d'une île** (vide en dessous). | Les gouttes continuent dans le vide, sans gerbe en l'air. | Gerbes qui flottent dans le vide. | E3 |
| A5 | Poser un **plan de construction** (fantôme bleu) et regarder des Bricktrons sous la pluie. | Les gouttes **traversent** les plans et les Bricktrons (pas de gerbe sur un fantôme ni sur une tête). | Gerbes sur les plans. | E6 |
| A6 | F1 Rendu > **Eclaboussures = 0**, puis **2** (remettre **1**). | À 0 : aucune gerbe. À 2 : environ deux fois plus de gerbes. | Pas de différence visible. | E8 |
| A7 | F1 Rendu > **PluieArreteeParToits = false** (remettre **true**). | Il pleut **sous** le toit 5×5 (comportement simple, sans collision). | Toujours arrêtée par le toit. | E7 |
| A8 | Dézoomer à plus de 120 blocs. | Plus de gerbes au sol, la pluie reste. | — | E12 |
| A9 | ForcerMeteo = **Orage**. Attendre 1 minute. | Bandeau « Météo forcée : orage. ». Plus de gerbes qu'avec la pluie. Un éclair toutes les 8 à 25 s : trait, **double flash**, puis tonnerre quelques secondes après. **De nuit**, ou en mettant l'heure à la nuit : les lanternes s'allument aussi sous l'orage en journée. | Pas d'éclair en 1 min ; un flash qui reste blanc ; tonnerre muet ; lanternes éteintes sous l'orage ; l'heure du jeu qui n'avance plus. | M4, M13 bis, E4 |
| A10 | F1 Rendu > **EclairsFlash = false** (remettre **true**). | Éclairs encore visibles (trait et son), **sans** flash de tout l'écran. | Flash encore présent. | M5 |
| A11 | ForcerMeteo = **Neige**. Choisir un Bricktron sans métier. Lui faire parcourir **30 blocs** en terrain plat, et chronométrer. Recommencer en ForcerMeteo = **Clair**. | Sous la neige, le trajet dure environ **15 % de plus** (par ex. 10 s, puis 11,5 s). La neige s'arrête sur le toit 5×5. Ligne `vitesse : facteur visé 0,85 (Neige) ; n personnage(s) ralenti(s)`. | Même temps ; Bricktron arrêté ou téléporté ; neige qui traverse le toit. | M6, E5 |
| A12 | Sous la neige, F1 EffetsDeJeu > **RalentissementNeige = 0** (remettre **15**). Rechronométrer. | Temps normal. Ligne `vitesse : … rendu(s) à leur vitesse d'origine`. | Toujours ralenti. | M7 |
| A13 | Sous la neige (ralentissement à 15), **sauvegarder**. Quitter vers le menu, recharger cette sauvegarde, puis mettre ForcerMeteo = **Clair** et rechronométrer. | Vitesse normale après le rechargement. Ligne `sauvegarde : n vitesse(s) d'origine remise(s) pendant l'écriture`. | Bricktrons restés lents par temps clair (vitesse réduite enregistrée dans la sauvegarde). | M8 |
| A14 | ForcerMeteo = **Brouillard**. Tous les zooms. | Brouillard gris, le terrain reste lisible au zoom maximum, l'horizon disparaît en dézoomant. | Écran gris uni ; aucun changement. | M9 |
| A15 | ForcerMeteo = **Auto**. | Bandeau « Le ciel se dégage. » ou retour progressif. La lumière redevient **exactement** celle d'avant (comparer à une capture faite avant A1, à la même heure du jeu si possible). Ligne `forcée : Clair (…), retour à la météo automatique`. | Ciel resté sombre ou teinté. | M3 |
| A16 | **Ctrl+F7** cinq fois de suite, en attendant 5 s entre chaque appui. | Ordre : Clair, Pluie, Orage, Neige, Brouillard, puis Clair. Un bandeau à chaque fois. Ligne `forcée : X (touche)`. | Ordre différent ; aucun effet. | M11 |
| A17 | Sous la pluie : **pause**, puis **vitesse x4**. | En pause, les gouttes et les gerbes restent **figées**. En x4, les transitions sont 4 fois plus courtes, sans clignotement et sans explosion du nombre de gerbes. Aucun freeze. | Freeze ; gouttes qui continuent en pause ; clignotement continu en x4. | M12, E13 |
| A18 | F1 Rendu > **DensiteParticules = 0** (remettre **1**). | Plus de gouttes, l'assombrissement reste. | Gouttes encore visibles. | M17 |
| A19 | Ouvrir l'**éditeur de carte**, le **tutoriel**, puis les **menus**. | Aucune pluie, aucune brume, aucune trace. Ligne `niveau prêt : mode « x », pas de météo dans ce mode` pour l'éditeur. | Pluie dans le menu ou l'éditeur. | M14 |
| A20 | F1 Meteo > **MeteoActive = false** sous l'orage (remettre **true**). | Tout disparaît en environ 3 s : lumière normale, vitesses normales. Ligne `arrêt (…) : lumière, brouillard et vitesses rendus au jeu`. Remise à true : ligne `réactivée`. | Restes de pluie, ciel sombre figé. | M15 |
| A21 | (Facultatif, long) ForcerMeteo = Auto, F1 Meteo > **Frequence = 3**, **DelaiInitialMinutes = 1** (remettre **1** et **5**). Jouer 15 minutes en x4. | Plusieurs épisodes séparés par du ciel clair, bandeaux d'annonce. Lignes `épisode : X, intensité …` et `phase : …`. Le brouillard apparaît surtout entre 4 h et 9 h du jeu. | Jamais de pluie ; météo qui ne s'arrête jamais. | M10, M13 ter |
| A21 bis | Choisir le préréglage de lumière **« Lights out »** (réglages de partie), puis ForcerMeteo = Orage. | La météo passe, la scène reste jouable (assombrissement limité). | Écran presque noir. | M13 |
| A21 ter | En **conquête** sous la pluie, regarder une zone **non explorée** (noire). | Aucune gerbe ni anneau au-dessus du noir. | Gerbes qui dessinent les blocs ou le relief cachés. | E9 |
| A22 | Pendant A9 (orage), jeter un œil au **compteur de FPS** avec 30 à 50 Bricktrons. | Perte de moins de 5 FPS environ par rapport au temps clair. | Chute nette ou saccades. | M18, E14 |

---

## Partie B : brume basse (meteo-brume.md)

Les réglages sont dans F1 Météo > section **Brume**, et ForcerBrume dans **Test**. ForcerMeteo = **Auto** au départ.

| N° | Action | Résultat attendu | Échec si | Critère |
|---|---|---|---|---|
| B1 | Vérifier la ligne `brume basse : texture …` de l'étape 0. | Texture « nuages du jeu » de préférence ; plafond 90 + 50 (ou 45 + 25 en qualité basse). | Ligne absente ; `coupée (shader additif seulement)`. | B1 |
| B2 | **ForcerBrume = true**. Noter l'heure. | En 5 s environ : des nappes de brume basse, douces et transparentes, dans les creux et au ras du sol autour du point visé, et quelques filets plus fins. Ligne `brume forcée (F1).` et bandeau « Brume forcée. ». | Rien après 10 s ; **carrés** blancs ou gris à bords nets ; brume noire ou opaque. Capture demandée dans tous les cas. | B2 |
| B3 | Zoomer sur un Bricktron dans la brume, puis tourner la caméra autour. | La brume **ne cache jamais** le point visé ni ce qui est entre la caméra et lui : elle s'efface autour. | Bricktron noyé dans un nuage opaque au centre de l'écran. | B3 |
| B4 | Déplacer la caméra de **200 blocs** dans un sens, puis revenir. | La brume se reforme autour du nouveau point. Aucune nappe ne « glisse » avec la caméra. | Nappes collées à la caméra ; trou durable. | B4 |
| B5 | Caméra immobile pendant 30 s. | Toutes les nappes dérivent lentement **dans le même sens** (moins de 1 bloc par seconde). | Nappes qui partent dans tous les sens ; nappes immobiles et figées qui clignotent. | B5 |
| B6 | **ForcerBrume = false**. | La brume se dissipe en 10 s au plus. Lignes `brume : forçage levé (F1), retour à la brume automatique.` puis `brume : … → dissipation` et `brume : dissipée`. | Brume restée ; disparition d'un coup en 1 image. | B6 |
| B7 | **ChanceBrumeMatin = 100** (remettre **60**). Avancer jusqu'à la nuit, puis passer en **x4** et observer de 3 h à 10 h du jeu. | Montée entre 3,5 h et 5 h, plateau jusqu'à 7,5 h, dissipation finie vers 10 h (± 0,2 h). Lignes `brume : matin (heure du jeu …), chance … → brume, niveau visé …, dissipation 7,5 h → 10,0 h`, `aucune → montée`, `montée → plateau`, `dissipée (heure du jeu …)`. | Pas de brume le matin ; brume encore là à midi. | B7 |
| B8 | **ChanceBrumeApresPluie = 100** (remettre **50**). ForcerMeteo = Pluie pendant 1 minute, puis Auto. | Pendant la pluie, **pas** de brume (la pluie la chasse). Après la pluie, la brume monte et dure environ 4 min. Ligne `brume : après Pluie, niveau visé …, plateau … s`. | Brume sous la pluie ; aucune brume après. | B8, B10 |
| B9 | Charger la **carte de désert**, ForcerBrume = true, puis la **carte d'hiver**, ForcerBrume = true. | Désert : très peu ou pas de brume en automatique (en forçage, elle peut apparaître, faible). Hiver : brume **légèrement bleutée**. Ligne `brume basse : texture …` **à chaque chargement**. | Brume du matin sur le désert en automatique ; hiver identique au vert ; ligne de texture absente au second chargement. | B9, B1 |
| B10 | **Test de la deuxième carte (important).** Lancer le jeu, charger une carte **sans** mettre ForcerBrume et sans qu'il y ait de brume. Quitter vers le menu. Charger **une autre carte**, puis ForcerBrume = true. | La brume apparaît normalement, avec la même texture que d'habitude. | Brume invisible ; carrés blancs (texture perdue) ; `[Météo] erreur (…)` dans le journal. | B1, B19 |
| B11 | Mettre à 0, l'un après l'autre et en remettant la valeur à chaque fois, **BrumeBasse = false**, **DensiteBrume = 0**, **OpaciteBrume = 0**, puis Rendu > **DensiteParticules = 0**, avec ForcerBrume = true. | Plus aucune nappe dans chaque cas. | Brume visible avec un de ces réglages. | B11 |
| B12 | Viser le bord d'une île. **BrumeSousLesIles = true**, puis **false** (remettre **true**). | true : de la brume flotte sous l'île. false : rien sous l'île. | Pas de différence. | B12 |
| B13 | En **conquête**, ForcerBrume = true, puis regarder une zone **non explorée** (noire), puis la limite de la zone vue. | **Aucune** nappe visible au-dessus du noir. Dans la zone vue, la brume est plus régulière (sans bancs), avec des filets près des unités. Ligne de bilan détaillée avec `brouillard de guerre : mode restreint`. | Nappes claires qui dessinent le relief des zones inexplorées. | B13 |
| B14 | ForcerBrume = true **et** ForcerMeteo = Brouillard. | Les deux se combinent sans écran blanc ; le terrain reste lisible au zoom maximum. | Écran blanc ou gris uni. | B14 |
| B15 | Avec la brume : **pause**, puis **x4**. Ouvrir l'éditeur. | En pause, les nappes sont **figées**. Aucune brume ni ligne `brume :` dans l'éditeur, le tutoriel ou les menus. | Freeze ; nappes qui bougent en pause ; brume dans l'éditeur. | B15 |
| B16 | Avec ForcerBrume = true, **sauvegarder**, quitter, ForcerBrume = false, puis recharger. | Aucune erreur. La brume n'est pas enregistrée : elle est retirée au sort (elle peut revenir ou non). Lumière et brume du jeu normales, aucun objet blanc ou nuage figé. | Nappes figées après le chargement ; `[Météo] erreur`. | B18 |
| B17 | **FPS** : noter les FPS avec ForcerBrume = true, puis false (même endroit, même zoom). | Écart faible (moins de 5 FPS environ). | Chute nette. | B17 |

---

## Partie C : traces de pas mouillées (meteo-effets-pluie.md, critères 18 à 28)

Carte verte, ForcerMeteo = **Pluie**, caméra à **moins de 60 blocs** d'un groupe de Bricktrons en marche
(leur donner un ordre de déplacement ou un travail de récolte loin du stock).

| N° | Action | Résultat attendu | Échec si | Critère |
|---|---|---|---|---|
| C1 | Laisser **10 s de marche** au moins sous la pluie, puis regarder le journal. | Ligne `traces de pas : évènements de pas reçus x/s (piste animation).` (c'est la piste souhaitée), ou `traces de pas : aucun évènement de pas en 10 s, repli sur la distance parcourue. Évènements d'animation vus : « … »` (repli accepté, **à me signaler** avec la liste des évènements). | Aucune des deux lignes après 1 minute de marche. | E25 |
| C2 | Zoomer sur **un** Bricktron qui marche tout droit. | Une file d'empreintes sombres et mouillées, **alternées gauche/droite**, une petite gerbe à chaque pas. Elles disparaissent en **environ 6 s**. | Empreintes toutes au centre ; pas de gerbe ; elles restent. | E18 |
| C3 | **Orientation** : regarder la file depuis au-dessus, puis le faire tourner (marche en virage). | L'empreinte est **allongée dans le sens de la marche** (pas en travers), **la partie la plus large vers l'avant** ; dans un virage, les empreintes suivent la courbe. | Empreintes en travers ; talon devant ; toutes orientées pareil quel que soit le sens. **Capture demandée.** | E18 |
| C4 | Faire marcher un Bricktron sur une **pente**, un **escalier**, puis une **échelle** (Logistique), et au bord d'une île. | Empreintes **à plat sur le sol**, inclinées avec la pente. Aucune empreinte sur l'échelle ni dans le vide. | Empreintes qui flottent, traversent le sol, ou apparaissent dans le vide. | E19 |
| C5 | Bricktron **à l'arrêt** (au travail, immobile). | Aucune nouvelle empreinte. | Empreintes qui s'accumulent sous un Bricktron immobile. | E20 |
| C6 | Faire **passer** un Bricktron sous le toit 5×5. | Une fois sous le toit, il laisse **au plus 3 empreintes, de plus en plus pâles**, puis plus rien jusqu'à sa sortie. | Traces normales sous le toit. | E20 |
| C7 | ForcerMeteo = **Orage**, puis **Neige**. | Orage : traces plus courtes (environ 4 s). Neige : empreintes **claires**, sans gerbe, qui durent environ 18 s. | Empreintes sombres et gerbes sous la neige. | E21 |
| C8 | Mode Auto au **début** d'une pluie (ou F1 Phenomenes > **IntensiteMax** baissé à 0,2, remettre la valeur d'origine). | Pas d'empreinte tant que la pluie est faible (intensité ≤ 0,2). | Empreintes dès les premières gouttes. | E22 |
| C9 | Dézoomer à plus de **60 blocs**. | Plus de nouvelles empreintes (les anciennes s'effacent). | — | E23 |
| C10 | Avec 30 à 50 Bricktrons en marche en même temps, zoom moyen. | Au plus 200 empreintes en même temps. Ligne de fin de pluie `éclaboussures : … empreintes max n …` avec **n ≤ 200**. | n > 200. | E23 |
| C11 | Rendu > **TracesDePas = false** (remettre **true**). | Plus d'empreintes, mais de petites éclaboussures périodiques aux pieds des Bricktrons qui marchent (ancien comportement). | Encore des empreintes ; plus rien du tout. | E24, E10 |
| C12 | Rendu > **DureeTraces = 2**, puis **15** (remettre **6**). | Traces visibles 2 s, puis 15 s. | Aucune différence. | E24 |
| C13 | **Brouette** (Logistique) : faire porter un Bricktron blessé ou endormi dans une brouette, ou en mettre un dedans si possible, et suivre la brouette sous la pluie. | **Aucune** empreinte sous le Bricktron porté. Seul le pousseur en laisse. | Empreintes laissées par le Bricktron porté, surtout si la ligne C1 indiquait le **repli sur la distance**. Risque connu : le code n'exclut pas les personnages portés. | (demande du cycle) |
| C14 | En **conquête**, sous la pluie : regarder un ennemi ou un Corruptron qui marche **dans le brouillard de guerre**, puis dans une zone vue. | Pas d'empreinte dans le noir ; les empreintes apparaissent quand l'unité est vue. | Empreintes qui trahissent des ennemis invisibles. | E28 |
| C15 | Sous la pluie avec des empreintes, **sauvegarder**, mettre ForcerMeteo = Clair, puis recharger. | Aucune empreinte après le rechargement. | Empreintes figées dans le monde. | E16 |
| C16 | **FPS** : 30 à 50 Bricktrons en marche sous la pluie, TracesDePas = true puis false. | Écart non mesurable à l'œil. | Chute nette avec les traces. | E27 |

---

## Partie D : multijoueur (facultatif, deux PC avec Météo 0.1.0)

| N° | Action | Résultat attendu | Échec si | Critère |
|---|---|---|---|---|
| D1 | L'hôte lance une partie, l'invité la rejoint. | Chez l'invité : `réseau : invité, la météo vient de l'hôte.` et `réseau : annonce …`. Chez l'hôte : `la connexion n° X a Météo`. | `ne s'est pas annoncée en 60 s` alors que l'invité a le plugin. | M16 |
| D2 | L'hôte met ForcerMeteo = Orage. | L'invité voit l'orage en quelques secondes : pluie, éclairs, gerbes, traces. Ligne invité `météo reçue de l'hôte (…)`. | Ciel clair chez l'invité. | M16, E11 |
| D3 | L'invité tente Ctrl+F7 ou ForcerMeteo. | Bandeau « Seul l'hôte décide de la météo. ». | La météo de l'invité change. | M16 |
| D4 | L'hôte met ForcerBrume = true. | L'invité voit la brume. Ligne invité `réseau : brume reçue de l'hôte (niveau, vent °)`. | Pas de brume chez l'invité, ou brume décalée dans le temps. | B16 |
| D5 | Chez les deux, sous la pluie, écouter les **sons de pas** et les autres sons. | Sons de pas intacts (les traces ne les coupent pas). | Sons de pas disparus ; empreintes absentes chez l'invité. | E26 |
| D6 | (Si possible) un invité **sans** Météo rejoint l'hôte. | Partie normale chez lui, sans météo, aucun `Unknown message ID` dans son journal. | Déconnexion ; erreurs réseau. | M16, B16 |

---

## Partie E : sol mouillé, flaques et gouttes des bords de toit (meteo-suite.md, lots D et E, critères 20 à 30)

Carte verte, bac à sable, caméra à **30-50 blocs** du toit plat de 5×5 blocs de la préparation, avec un sol plat
dégagé à côté (herbe ou dalles) et le bord d'une île visible. Le nombre de lignes `Patch OK` ne change pas (**5**) ;
celle de `GameObjectSerializer.GetJsonGameState` se termine maintenant par « (vitesses et couleurs du sol d'origine
pendant la sauvegarde) ». Pour aller plus vite : `[Test] ForcerHumidite = 1` (remettre **-1** à la fin).

| N° | Action | Résultat attendu | Échec si | Critère |
|---|---|---|---|---|
| E1 | Capture **avant** (temps clair, sol sec), puis ForcerMeteo = **Orage** et attendre 90 s ; capture **après**, même cadrage. | Ligne `surfaces mouillées : n matériaux suivis, cas B (assombrissement seul, pas de brillance sur ces shaders).` (n de 1 à 16). Sol **et** blocs posés nettement plus foncés ; arbres, rochers et plantes inchangés ; plans transparents des constructions inchangés. | Ligne absente ou `0 matériaux` ; aucune différence visible entre les captures ; arbres foncés ; plans foncés ; scintillement du sol (alternance foncé/clair). | 20, 22 |
| E2 | ForcerMeteo = **Clair** et ForcerHumidite = **-1**, attendre 3 à 6 min (ou ForcerHumidite = 0 pour aller plus vite). | Le sol éclaircit progressivement, puis `surfaces : valeurs d'origine remises (n).` et aspect identique à la capture « avant ». | Sol qui reste foncé ; teinte différente de l'origine. | 21 |
| E3 | Sous la pluie (sol foncé), **sauvegarder**. | Ligne `surfaces : valeurs d'origine remises (n) pendant la sauvegarde.` ; le sol refonce en moins d'une seconde. | Pas de ligne ; sol resté clair après la sauvegarde ; aspect différent une fois rechargé et sec. | 24 |
| E4 | Sous la pluie, **ForceSurfacesMouillees = 0**, puis 1,5, puis **SurfacesMouillees = false**. | 0 et false : aspect d'origine tout de suite, ligne `valeurs d'origine remises`. 1,5 : plus foncé qu'à 1. | Sol encore foncé avec 0 ou false. | 25 |
| E5 | Sous la pluie, quitter vers le menu puis recharger la partie (ou charger une autre carte). | Ligne `arrêt (…)` ou `changement de scène`, sol d'origine dans le menu et la carte suivante (sec au chargement). | Carte suivante déjà foncée par temps clair. | 23 |
| E6 | ForcerMeteo = **Pluie** (ou Orage), ForcerHumidite = 1, attendre **2 à 4 min** en regardant le sol plat. | `flaques : première flaque (humidité x, sol trempé depuis y min) ; plafond 40.` puis `flaques : rendu prêt, reflet réel L × H (format, Forward sans ombres ni post-traitement, … ; fond skybox du jeu | couleur du ciel) ; couches reflétées : … .` (**noter** le fond et la liste des couches ; cette ligne revient à chaque niveau et à chaque reprise de la météo, c'est normal ; au début d'un niveau, `rendu prêt, repli par particules (caméra du jeu pas encore trouvée).` peut la précéder) ; avec RefletsReels = false ou en qualité basse : `flaques : rendu prêt, repli par particules (raison).` ; avec le brouillard de guerre : `flaques : brouillard de guerre : reflet limité à 20 blocs, flaques au bord de la vision en repli.` puis (une fois par lancement du jeu ; la génération de l'atlas peut donner un petit à-coup unique) `flaques : rendu de repli prêt (particules, …).` ; toutes les 5 min : `flaques : reflet réel, N rendu(s) en 5 min, x ms de temps processeur en moyenne (y au plus), une image sur k, …` (**relever** x, y et k) ; flaques posées à plat, irrégulières, sur sol plat dégagé et sur le toit plat, **clairsemées** (une partie des cases seulement, plutôt dans les creux et contre les murs), de tailles très différentes (beaucoup de petites), jamais en quadrillage régulier ; des anneaux y tombent sous la pluie. Le nombre de flaques reste souvent bien sous 40. | Aucune flaque après 5 min ; flaques alignées une par case à intervalle régulier, toutes de même taille ; flaques qui flottent ou s'enfoncent ; flaques verticales ; flaques au bord du vide de l'île ou sous le toit (au sec). | 26, 27 |
| E6b | Même pluie, avec **RefletsReels = false** (rendu de repli), regarder les flaques **de près** (vue de dessus puis rasante), d'abord sur un chemin ou une place dallée, puis dans un **champ** (rangs de terre et plantes, comme la capture du 18/12), de jour puis de nuit, et **de nuit sur de l'herbe sombre** (comme la capture du 18/12 à 22 h 58). Essayer **OpaciteFlaques** à 0,5 puis 1,5. | Du sol mouillé : la flaque **assombrit** le sol (herbe, terre, dalles un peu plus foncées, texture du sol toujours visible), centre un peu plus sombre, bord très progressif et irrégulier, sans liseré ni halo marqué, intérieur uni ; de jour, une petite tache de ciel discrète du côté opposé à la caméra, qui ondule doucement ; **de nuit, à peine visible** et aucun reflet. Formes et tailles variées. Dans le champ : pas de flaque entre les rangs ou seulement de petites flaques qui ne touchent ni les plantes ni le rang plus haut. OpaciteFlaques change l'intensité. | **Tache plus claire que le sol** (gris clair, « fumée », « peinture grise »), surtout de nuit ; **aplat gris ou bleu-gris opaque** (« béton ») ; bord net ou opaque ; intérieur marbré ; **bord droit** ou coupé net par le relief (rang de terre, bord de bloc) ; plusieurs flaques fondues en **bande** rectangulaire ; flaque qui flotte visiblement au-dessus du sol ; reflet qui clignote ou reste du même côté quand on tourne la caméra ; reflet éblouissant la nuit. | 26 |
| E6c | Même pluie, **RefletsReels = true** (défaut), qualité graphique normale ou haute. Regarder une flaque sur sol plat dégagé (vue plongeante puis rasante), puis une flaque **au pied d'un mur ou d'un arbre**, puis **de nuit près d'une lanterne** ou d'un feu. Noter les images/s (F8 du plugin Diag ou compteur Steam) flaque dans le champ, puis avec **RefletsReels = false**, puis sans flaque dans le champ. Enfin, en mode **invasion** ou sur une carte **avec brouillard de guerre** (zones non explorées cachées), regarder une flaque **au centre de la base** (bien vue, à plus de 25 blocs du bord de la vision), puis une flaque **au bord de la vision**, près d'une zone cachée ; tourner la caméra en vue rasante vers la zone cachée. | La flaque **reflète la scène** : ciel (et nuages) à l'endroit voulu, **mur ou arbre à l'envers**, prolongeant l'objet sous sa base, qui bouge correctement quand on tourne la caméra ; reflet plus fort en vue rasante, plus faible en vue plongeante (on voit le sol) ; image qui ondule un peu, plus sous une pluie forte ; de nuit, ciel sombre et **lanterne reflétée** en point lumineux ; Bricktrons reflétés (voulu, décision du 19/12) ; ni goutte de pluie ni élément d'interface dans le reflet. Coût : écart de 1 à 3 ms par image au plus entre true et false (bilan x ≤ 3 ms de temps processeur : la carte graphique n'y est pas comptée, d'où la mesure des images/s), aucun écart sans flaque dans le champ. Brouillard de guerre : `brouillard de guerre : reflet limité à 20 blocs, flaques au bord de la vision en repli.` ; **reflet réel** pour la flaque du centre de la base (murs, arbres proches), le lointain remplacé par une couleur de ciel unie ; **rendu de repli** (tache sombre) pour la flaque au bord de la vision ; **rien de la zone cachée** (terrain, arbres, ennemis) dans l'eau, même en vue rasante ; bilan des 5 min : `en moyenne a flaque(s) en reflet et b en repli (brouillard de guerre : portée 20 blocs)` (**relever** a et b). | Reflet **à l'endroit** (non retourné), décalé ou qui glisse par rapport à l'objet ; image **noire**, blocs ou terrain **absents** du reflet (shaders du jeu non rendus) ; fond gris uni au lieu du ciel ; pluie ou interface dans le reflet ; objets **sous** le sol visibles ; scintillement, bord dur ; à-coups réguliers ; `reflet coupé` dans le journal ; écart de plus de 5 ms ; avec le brouillard de guerre, zone cachée visible dans une flaque, reflet réel sur une flaque au bord de la vision, aucun reflet réel au centre de la base (a = 0 au bilan), bord net de la couleur unie qui gêne ou qui scintille. | 26 |
| E7 | Poser un bloc **sur** une flaque ; creuser sous une autre. | La flaque disparaît en 2 s environ. | Flaque qui reste dans le bloc ou en l'air. | 27 |
| E8 | ForcerMeteo = Clair, ForcerHumidite = -1, attendre le séchage. | Les flaques rétrécissent puis disparaissent ; `flaques : toutes parties (sol sec) ; N au plus en même temps, M retirée(s) …` (N ≤ 40). | Flaques figées après le séchage. | 28 |
| E9 | Sous la pluie, caméra à 20-40 blocs du **toit plat** (au moins 2 blocs au-dessus du sol). | `gouttes des bords de toit : N bord(s) actif(s) (plafond 24, gouttes vivantes 150 au plus).` ; grosses gouttes lentes qui tombent **du bord** du toit, éclaboussure au sol. Remarque : une falaise ou une colonne de terrain en escalier (marche de 2 blocs ou plus) peut aussi goutter comme un bord de toit ; c'est accepté, mais **notez-le** si ces bords naturels prennent les places (plafond 24) au point que le toit plat proche ne goutte plus. | Gouttes qui partent du milieu du toit, sous le sol, ou qui traversent le sol ; aucune goutte. | 29 |
| E10 | Arrêter la pluie (ForcerMeteo = Clair) près du toit. | Les gouttes s'espacent puis cessent en une minute environ ; `gouttes des bords de toit : arrêt ; … rayons R/s au plus.` (R ≤ 650 : au plus 240 rayons de grille, 40 vérifications de flaques, 96 rayons pour 24 bords nouveaux et environ 250 rayons de mesure de place des flaques nouvelles dans la même seconde ; autour de 240 en temps normal). | Gouttes qui continuent plusieurs minutes ; R au-dessus de 650. | 29 |
| E11 | **Flaques = false** et **GouttesBordsDeToit = false** sous la pluie. | Plus aucune flaque ni goutte de bord, le reste de la pluie inchangé (anneaux, gerbes, traces). | Flaques ou gouttes restantes. | 30 |
| E12 | **Conquête** sous la pluie (brouillard de guerre). | Ni flaque ni goutte de bord dans les zones noires. | Flaques ou gouttes qui dessinent des bâtiments non explorés. | (fiche § 6) |
| E13 | **FPS** sous l'orage près du toit avec des flaques, puis Flaques et GouttesBordsDeToit coupés. | Écart non mesurable à l'œil. | Chute nette ou à-coups réguliers (toutes les secondes). | (fiche § 6) |
| E15 | Sous la pluie, sol foncé, flaques et gouttes de bord visibles : **MeteoActive = false**. | En quelques secondes : sol d'origine (`surfaces : valeurs d'origine remises (n).`), flaques effacées (`flaques : toutes parties (réglage) …`), gouttes de bord arrêtées. Remettre **true** ensuite. | Sol encore foncé, flaques ou gouttes restantes alors que la pluie a disparu. | 21, 28, 29 |
| E14 | (Multijoueur, facultatif) invité sous la même pluie, puis **MeteoActive = false** chez l'invité seulement. | Sol foncé et flaques chez l'invité aussi (positions un peu différentes, c'est attendu) ; une fois la météo coupée chez lui, sol d'origine, ni flaque ni goutte de bord chez l'invité. | Sol sec chez l'invité ; erreurs réseau. | (Q8) |

---

## Retour aux valeurs d'origine (dernière étape)

1. F1 : **MeteoActive = false**. Résultat attendu : le jeu redevient celui d'origine (lumière, vitesses, aucune particule, aucune brume, aucune trace). Ligne `arrêt (…)`.
2. MeteoActive = true, puis **BrumeBasse = false** et **TracesDePas = false** : la météo de base reste, sans brume ni empreinte, avec les éclaboussures périodiques des pas.
3. Jeu fermé, remettre `fr.kiwisavage.castlestoryrework.meteo.cfg.sauve` à la place du `.cfg` (ou laisser JournalDetaille = true si un autre test suit).

---

## Lignes du journal que j'analyserai ensuite

- Chargement : `Patch OK` (5) et `Abonnement OK`, `niveau prêt`, `rendu :`, `effets pluie :`, `couche du terrain :`, `brume basse : texture`, `son :`.
- Météo : `épisode :`, `phase :`, `forcée :`, `arrêt (`, `réactivée`, `changement de scène`, `vitesse :`, `sauvegarde :`, `éclair n°`.
- Traces : `traces de pas : évènements de pas reçus` ou `repli sur la distance`, `création impossible`.
- Brume : `brume forcée`, `brume : matin`, `brume : après`, `montée`, `plateau`, `dissipation`, `dissipée`, `bilan`, `grille 81 cases … nappes a/b` (si **nappes 0/90** alors que la brume est forcée, `Emit` ne fonctionne pas), `brouillard de guerre : mode restreint`.
- Effets : `éclaboussures : gouttes vivantes max, gerbes max, anneaux max, … empreintes max` (si **gerbes max 0** sous la pluie, ou **empreintes max 0** après de la marche, l'émission échoue).
- Réseau : `réseau :`.
- Sol mouillé (partie E) : `surfaces mouillées :`, `surfaces : valeurs d'origine remises`, `flaques : rendu prêt`, `flaques : première flaque`, `flaques : toutes parties`, `registre des plantes illisible`, `reflets impossibles`, `gouttes des bords de toit :`, `erreur (surfaces mouillées`, `erreur (flaques et bords de toit`, `création impossible`.
- Problèmes : `[Météo] erreur (`, `Exception`, `NullReference`, `Unknown message ID`, `aucun MegaVoxelGeo`, `collision indisponible`.
  Attention : le plugin n'écrit que les **5 premières** erreurs `[Météo] erreur` d'une session. S'il y en a 5, il peut y en avoir d'autres.
- Freezes : `CastleStoryRework_freezes.csv`, comparé avec une séance sans Météo si possible.

## Ce qu'il faut me rapporter

- Le **numéro de chaque étape** réussie ou ratée, avec une phrase d'impression (surtout : l'aspect de la brume, l'orientation des empreintes, le rendu de la neige).
- Les **captures** : brume (B2, B13), file d'empreintes vue de dessus (C3), brouette (C13), toute anomalie.
- L'**heure réelle** de chaque problème.
- Les FPS notés en A22, B17 et C16.
- Les fichiers `work\Castle Story\BepInEx\LogOutput.log` (et `LogOutput.log.1` si plusieurs séances) et `CastleStoryRework_freezes.csv`, que je lirai directement : il suffit de ne pas relancer le jeu deux fois avant l'analyse.

---

## Tableau des critères

À remplir après la partie : OK / Échec / Non vérifiable.

| Critère (fiche) | Étape(s) | Résultat | Preuve |
|---|---|---|---|
| M1 pluie forcée en 5 s, bandeau | A1 | | |
| M2 pluie autour du point visé, pas de glissement | A2 | | |
| M3 retour à la lumière exacte en Auto | A15 | | |
| M4 éclairs, double flash, tonnerre, lanternes | A9 | | |
| M5 EclairsFlash = false | A10 | | |
| M6 neige -15 % | A11 | | |
| M7 RalentissementNeige = 0 | A12 | | |
| M8 sauvegarde avec vitesses d'origine | A13 | | |
| M9 brouillard lisible | A14 | | |
| M10 Frequence = 3 en Auto | A21 | | |
| M11 Ctrl+F7 | A16 | | |
| M12 vitesse x4 | A17 | | |
| M13 Lights out | A21 bis | | |
| M13 bis cycle jour/nuit intact | A9 | | |
| M13 ter brouillard surtout entre 4 h et 9 h | A21 | | |
| M14 éditeur, tutoriel, menus | A19 | | |
| M15 MeteoActive = false | A20, retour | | |
| M16 multijoueur | D1 à D3, D6 | | |
| M17 DensiteParticules = 0 | A18 | | |
| M18 performances | A22 | | |
| M19 aucune Exception, pas de conflit avec IA, Logistique, Magique | journal | | |
| E1 gerbes au sol | A1, A3 | | |
| E2 toit 5×5 | A3 | | |
| E3 bord d'île | A4 | | |
| E4 orage, plus de gerbes | A9 | | |
| E5 neige arrêtée par les toits | A11 | | |
| E6 plans traversés | A5 | | |
| E7 PluieArreteeParToits = false | A7 | | |
| E8 Eclaboussures 0 / 2 | A6 | | |
| E9 brouillard de guerre (gerbes) | A21 ter | | |
| E10 éclaboussures aux pieds (sans traces) | C11 | | |
| E11 multijoueur | D2 | | |
| E12 plus de gerbes au-delà de 120 blocs | A2, A8 | | |
| E13 pause, x4 | A17 | | |
| E14 performances, plafonds | A22, journal (bilan) | | |
| E15 lignes `effets pluie` et `couche du terrain` (la ligne `surfaces` n'est pas faite, décision du 13/12) | étape 0 | | |
| E16 sauvegarde sous l'orage | A13, C15 | | |
| E17 shader additif sans anneaux | journal (`rendu :`) | | |
| E18 empreintes alternées, orientées, gerbe, 6 s | C2, C3 | | |
| E19 à plat, pentes, ni échelle ni vide | C4 | | |
| E20 rien à l'arrêt, 3 empreintes pâles sous un toit | C5, C6 | | |
| E21 orage plus court, neige claire de 18 s | C7 | | |
| E22 rien sous une intensité de 0,2 | C8 | | |
| E23 60 blocs, plafond de 200 | C9, C10 | | |
| E24 TracesDePas = false, DureeTraces | C11, C12 | | |
| E25 piste journalisée | C1 | | |
| E26 multijoueur, sons de pas | D5 | | |
| E27 performances des traces | C16 | | |
| E28 conquête, brouillard de guerre | C14 | | |
| Brouette sans traces (demande du cycle) | C13 | | |
| B1 texture et plafond, à chaque carte | étape 0, B9, B10 | | |
| B2 ForcerBrume en 5 s | B2 | | |
| B3 point visé dégagé | B3 | | |
| B4 déplacement de 200 blocs | B4 | | |
| B5 dérive commune | B5 | | |
| B6 dissipation en 10 s au plus | B6 | | |
| B7 brume du matin | B7 | | |
| B8 brume après la pluie | B8 | | |
| B9 désert et hiver | B9 | | |
| B10 la pluie chasse la brume | B8 | | |
| B11 réglages à 0 | B11 | | |
| B12 BrumeSousLesIles | B12 | | |
| B13 brouillard de guerre | B13 | | |
| B14 avec le brouillard global | B14 | | |
| B15 pause, éditeur | B15 | | |
| B16 multijoueur | D4, D6 | | |
| B17 performances | B17 | | |
| B18 sauvegarde et rechargement | B16 | | |
| B19 aucune Exception | journal, B10 | | |
| 20 sol et blocs foncés, nature intacte | E1 | | |
| 21 séchage progressif | E2 | | |
| 22 bloc posé mouillé, plans intacts | E1 | | |
| 23 menu puis rechargement | E5 | | |
| 24 sauvegarde | E3 | | |
| 25 SurfacesMouillees coupé | E4 | | |
| 26-28 flaques | E6, E6b, E6c, E7, E8 | | |
| 29 gouttes des bords de toit | E9, E10 | | |
| 30 réglages coupés | E11 | | |

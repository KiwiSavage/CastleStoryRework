# Fournaise magique : autel à cristal flottant

Plugin : **Magique**. Clé conservée : `Blueprints.CsrFournaiseMagique` → `<fabrique résultat>.CsrFournaiseMagique`.

## Problème / objectif joueur
Retour joueur : « il faudrait complètement un autre modèle que la fournaise normale, on voit les lingots en cours de
fabrication alors que ce sont des cristaux, et la structure n'a rien de magique ». Aujourd'hui le joueur voit une
fournaise teintée en bleu, avec du feu orangé et des lingots « fantômes » : rien ne dit qu'on purifie du cristal.
Objectif : reconnaître la fournaise magique d'un coup d'œil (plan, construite, au travail) et **voir** les cristaux se
purifier, sans rien changer à son fonctionnement (soufre, recette, ouvrier, vidage).

## Comportement d'origine (sources)
- Structure = copie complète de la fournaise (plan + objet), matières teintées, 5 cristaux `RawBlueCrystal` collés dessus
  (`mods/Magique/FournaiseMagique.cs:66-105`, `Tint` :325-348, `AddCrystals` :275-321).
- Boîte des rendus de la copie : 2,2 × 3,0 × 3,3 (`work/Castle Story/BepInEx/LogOutput.log:195`), soit une empreinte
  d'environ **2 × 3 cases au sol, 3 cases de haut** (à confirmer par le `VolumeDataComponent` de `Furnace`, cf. ci-dessous).
- Les « lingots » : `Furnace.RefreshIngots` appelle `FurnaceRecipeDisplay.Set(fer, verre, file)`
  (`notes/decompiled/firstpass-full/Brix.Game.Components/Furnace.cs:39-42`). Pour la fournaise magique fer = verre = 0,
  donc on voit autant de lingots en matière « plan » que de commandes en file. La valeur est une **SyncVar** `ingots`
  (Vector3, x = fer, y = verre, z = file), répliquée à tous les clients, masquée pour les factions non alliées
  (`FurnaceRecipeDisplay.cs:22-62`).
- Feu : `FurnaceEffects.BurnForSeconds(ms/1000)` depuis `Furnace.OnProcess` ; animateur `Active`, particules, sons
  `Furnace_InProgress_Start/Stop` (`FurnaceEffects.cs:16-50`, `Furnace.cs:28-31`).

## Comportement visé
**Principe** : on garde l'objet cloné tel quel (Furnace, CraftingStation, Recepteur, VolumeDataComponent, BoxCollider,
cases d'accès, FurnaceRecipeDisplay, FurnaceEffects) ; on **désactive tous ses `Renderer`** (y compris les
`ParticleSystemRenderer` du feu et les lingots) et on ajoute un enfant `CsrAutel` construit par le code. Plus de `Tint`
ni d'`AddCrystals` sur ce modèle.

**Géométrie** (repère de la boîte de l'objet, empreinte ≈ 2 × 3 cases, hauteur ≤ 3 cases pour ne rien occuper de plus) :
- Dalle basse rectangulaire couvrant toute l'empreinte (0,15 de haut), puis socle **circulaire** (cylindre à 16-24 côtés,
  comme `AddRod`/`BuildRoundLadder`, `mods/Logistique/Echelle.cs:418-469`) de diamètre = petit côté − 0,2, hauteur 0,5,
  avec une couronne (anneau 0,1) en bordure. Matière : la pierre prise sur un `Renderer` de la fournaise d'origine
  (premier matériau non transparent), sinon celle d'un bloc de pierre.
- **4 piliers de cristal** sur le pourtour du socle (aux diagonales), hauteur 1,2 à 1,6 (variées), légèrement inclinés
  vers l'extérieur (8-12°) : maillage `RawResources.RawBlueCrystal` étiré en hauteur, ou prisme hexagonal effilé
  procédural, matière du cristal brut.
- **Cristal central** : maillage `RawBlueCrystal` à l'échelle ×2,5-3, à ~2,2 de hauteur (sommet ≤ 3,0), qui **flotte**
  (oscillation verticale ±0,06, période 3 s) et **tourne** sur Y.
- **Lumière** : `Light` ponctuelle bleue (0,45 ; 0,7 ; 1), portée 5, sans ombre, au cristal central.
- **Vasque de purification** : sur le socle, jusqu'à N emplacements en cercle (N = nombre de lingots de
  `FurnaceRecipeDisplay.blueprints` de la source, 6 au plus) où apparaissent des cristaux bruts (maillage + matière
  `RawBlueCrystal`, échelle ×0,6).

**États**
| État | Visuel |
|---|---|
| **Plan (fantôme)** | Même silhouette (dalle, socle, piliers, cristal central immobile à sa hauteur), tous les maillages avec la matière fantôme que le jeu met déjà sur le plan Furnace (récupérée sur ses `Renderer`). Pas de lumière, pas d'animation, pas de cristaux dans la vasque. |
| **Construit, au repos** (file = 0) | Rotation lente 8°/s, flottement, lumière fixe faible (intensité 0,4), vasque vide. |
| **En fabrication** | Rotation 30°/s, lumière qui **pulse** 0,6 → 1,8 (≈ 1 Hz). Vasque : `min(ingots.z, N)` cristaux bruts. Le premier (« en cours ») passe progressivement de la teinte du cristal brut à celle du **cristal purifié** (mêmes valeurs que `CreateProduct` : couleur `Lerp(.., (0.85,0.97,1), 0.55)`, émission (0.25,0.55,0.85), `FournaiseMagique.cs:214-216`) et grossit légèrement, puis disparaît dans un petit éclat (ParticleSystem bleu clair, 10-15 particules) quand la file baisse. |

- « En fabrication » = `FurnaceEffects` en train de brûler (champ privé `burning`/`burnUntil`) **ou**, si l'info n'est
  pas disponible sur un client, `ingots.z > 0`. Progression du cristal en cours : `(t − début)/(burnUntil − début)`,
  sinon boucle de 4 s.
- Règle d'alliance identique au jeu : vasque vide si la fournaise n'est pas alliée au joueur local (`IsAllied`).
- Sons `Furnace_InProgress_Start/Stop` (feu) : coupés pour la fournaise magique (préfixe sur `StartBurning`/`StopBurning`
  si `IsMagic`) ; voir questions.
- Sélection, cases d'accès, ouvrier, soufre, vidage : **inchangés** (collider et volume d'origine).

## Réglages (F1, plugin Magique, section `Apparence magique`)
| Clé | Défaut | Valeur « d'avant » | Plage | Prise en compte |
|---|---|---|---|---|
| `FournaiseAutel` | `true` | `false` (fournaise teintée + 5 cristaux, v0.30.4) | bool | prochain lancement (modèle construit une fois) |
| `FournaiseLumiere` | `true` | `false` | bool | immédiate |
(La fournaise magique n'existe pas dans le jeu d'origine : la valeur « d'avant » rétablit l'apparence CSR actuelle.)

## Textes visibles
Aucun nouveau texte en jeu. Descriptions F1 (FR) :
- `FournaiseAutel` : « Apparence d'autel à cristal flottant pour la fournaise magique (désactivé : fournaise teintée en
  bleu, apparence d'avant). Prise en compte au prochain lancement. »
- `FournaiseLumiere` : « Lumière bleue du cristal central, qui pulse pendant la fabrication. »

## Multijoueur, sauvegardes, performances
- **Visible par tous les clients qui ont Magique** : modèle construit localement à partir du même modèle ; l'état « en
  fabrication » s'appuie sur la SyncVar `ingots` répliquée. Un client sans Magique ne peut de toute façon pas charger la
  structure.
- **Sauvegardes** : clé, volume, composants sérialisés inchangés ; le composant d'animation ajouté n'a aucun champ
  sérialisé. Les fournaises magiques des sauvegardes existantes prennent le nouveau modèle au chargement.
- **Performances** : un `Update` par fournaise, animation coupée si aucun rendu visible ; une lumière ponctuelle sans
  ombre par fournaise (éteinte si `FournaiseLumiere = false`) ; maillages et matières partagés entre instances.

## Critères d'acceptation
1. Le plan fantôme de la fournaise magique (menu Structures) montre un socle rond, 4 piliers et un cristal central, et
   plus aucune forme de fournaise.
2. Le plan occupe la même empreinte que la fournaise : il se pose aux mêmes endroits (mêmes cases rouges/vertes).
3. Construite et inactive : aucun feu orangé, aucun lingot ; le cristal central flotte et tourne lentement, lueur bleue faible.
4. Recette « cristal purifié » lancée (soufre présent, ouvrier affecté) : le cristal tourne plus vite, la lumière pulse,
   des cristaux bleus bruts apparaissent sur le socle (autant que de commandes en file, 6 au plus).
5. Pendant la fabrication, le cristal en cours s'éclaircit jusqu'à la teinte du cristal purifié, puis disparaît dans un
   éclat quand un cristal purifié est produit.
6. Sélection, menu de la fournaise, ravitaillement en soufre et vidage du cristal purifié fonctionnent comme avant
   (journal `[Fournaise magique] état :` avec opérateur et contenu cohérents).
7. Une sauvegarde contenant déjà une fournaise magique se charge sans erreur et l'affiche en autel.
8. `FournaiseAutel = false` puis relance : la fournaise teintée avec cristaux réapparaît.
9. `FournaiseLumiere = false` : plus de lumière, le reste de l'animation continue.
10. En multijoueur (hôte + client avec Magique), le client voit l'autel et ses cristaux en fabrication.
11. La fournaise normale du jeu est inchangée (feu, lingots, sons).
12. Aucune ligne `Exception` liée à `CsrAutel` / `[Fournaise magique]` dans `LogOutput.log`.

## Questions ouvertes
- Couper le son de feu (`Furnace_InProgress_*`) ou le garder faute de son « magique » dans le jeu ? Proposé : couper.
- 4 piliers (proposé, lisibles aux diagonales d'une empreinte rectangulaire) ou 3 ?
- Afficher aussi les cristaux purifiés **terminés** (en attente de vidage) en plus clair sur le socle ? Leur nombre
  n'est pas dans la SyncVar : visible sur l'hôte seulement, sauf patch de `RefreshIngots`.

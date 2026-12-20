# Apparence des outils et des sacs de portage

Fiche du 20/12/2026. Demande de l'utilisateur : « Est-ce que tu peux changer l'apparence des outils classiques du jeu
ainsi que des sacs tenus dans le dos quand ils ont des ressources ? »

La demande se découpe en quatre fonctions :
1. **Variantes de la garde-robe** : des outils et des sacs à débloquer et à choisir par Bricktron, comme les chapeaux.
2. **Nouveau style pour tous** : une apparence par défaut retravaillée pour tous les outils et tous les sacs.
3. **Sac qui montre son contenu** : le sac change selon la ressource portée.
4. **Outil selon le palier** : l'outil change d'aspect avec les outils améliorés.

Fiches liées :
- `docs/design/personnalisation-bricktrons.md` : garde-robe, section « Refonte des paliers (points par mode) ».
- `docs/design/outils-ameliores.md` : outils de fer et renforcés.

Correction : les outils améliorés ne sont pas dans `mods/AI/OutilsAmeliores.cs` mais dans
`mods/Logistique/OutilsAmeliores.cs`, plugin **Logistics** (version 0.1.3, cycle en cours, pas encore testée en jeu).

Contrainte technique commune : on n'ajoute aucun modèle 3D et aucun fichier du jeu au dépôt. On ne fait que reprendre en
mémoire des maillages et des matériaux déjà chargés par le jeu (teinte, lueur, petite pièce existante accrochée).

---

## 1. Problème / objectif joueur

Dans le jeu d'origine, tous les Bricktrons ont la même hache, la même pioche et le même marteau, et un seul sac brun pour
tout ce qui ne se porte pas à la main. Quand un ouvrier passe, on ne sait pas ce que contient son sac : pierre brute, fer
ou cristal, c'est le même sac. La garde-robe a déjà rendu les Bricktrons reconnaissables par leur tête et leur dos.
Leurs mains, elles, restent anonymes.

- **Avant** : « tous mes ouvriers ont le même outil gris et le même sac ; je dois cliquer pour savoir ce qu'il porte. »
- **Après** :
  - « mon bûcheron préféré a sa hache Corsaire noir et or » (variante gagnée en Conquête) ;
  - « je vois au premier coup d'œil que ce Bricktron rapporte du fer : son sac est roux et un morceau de minerai dépasse » ;
  - « mes ouvriers qui ont la trousse renforcée ont un outil bleu acier avec un petit engrenage, je les repère de loin ».

Principes :
- **Lisibilité d'abord** : ce qui donne une information de jeu (palier d'outil, contenu du sac) passe avant ce qui est
  décoratif (variante choisie).
- **Les règles ne changent pas** : on ne touche ni à ce que porte un Bricktron, ni à quand il le porte, ni à ses
  animations. On change seulement la manière de dessiner l'objet déjà présent.
- **Contrôle indirect conservé** : le joueur choisit une apparence, mais le Bricktron reste libre de prendre l'outil que
  son métier demande.

---

## 2. Comportement d'origine (sources)

### 2.1 Outils tenus
- Les outils sont des assets `Accessories` de la fabrique : `Pick` (`notes/decompiled/firstpass-full/Brix.External.Factories/Accessories.cs:19`),
  `Axe` (l.69), `Hammer` (l.85). Chaque outil est un composant `Tool` posé dans un emplacement (`Slot`) : LeftHand,
  RightHand, Head, Back, Neck, Front, LeftFoot, RightFoot.
- Le placement passe par `Grip` (gripMatrix, PropSlot, TakeType) et `GripSocket` (socketMatrix, Limb).
  `GripSocket.AdjustFactionVision` cache l'objet sous le brouillard de guerre.
- La gestion est faite par `Toolbag`. Cette classe n'est pas décompilée (fichier vide), mais sa carte est disponible :
  `notes/map/Assembly-CSharp-firstpass.tsv:19593-19641`. Elle contient `EquipMagicalTool`, `SpawnTool`, `OnEquipTool`,
  `OnUnequipTool`, les signaux `OnToolEquiped` / `OnToolUnequiped`, `ToolAt`, `HasRealToolAt`, et
  `OnObjectTracked` / `AddObject` (suivi réseau des objets, côté invité).
- Les instances viennent de la réserve d'objets (`ObjectPoolSingleton`) et y retournent. Une même instance de hache
  peut donc passer d'un Bricktron à l'autre.

### 2.2 Sac de portage
- C'est l'**hôte** qui décide de ce qu'un Bricktron tient pour porter.
  - `Interaction.UpdateCarrying()` est branché sur `recepteur.Changed`, seulement si `NetworkServer.active`
    (`notes/decompiled/firstpass-full/Brix.Game.AI/Interaction.cs:50-57`).
  - Il appelle `recepteur.CarryType()`, puis `ChangeProp`, qui retire l'ancien objet (`_toolbag.UnequipTool`),
    équipe le nouveau (`_toolbag.EquipMagicalTool`) et règle le paramètre d'Animator `CarryMode`
    (`Interaction.cs:77-115`).
  - Le sac est donc un **vrai objet `Tool` répliqué** : `Accessories.Bag` (`Accessories.cs:41`), porté au dos.
- `Recepteur.CarryType()` (`notes/decompiled/types/Recepteur.cs:806-815`) prend le premier objet stocké
  (`FirstObject`), lit son apparence principale (`Apparence.PrincipaleOf`) et demande l'objet à tenir à la table
  `Brix.Game.Semantique.Props.GetProp`, remplie dans un constructeur statique non décompilé
  (`Assembly-CSharp-firstpass.tsv:26874-26876`).
- Ce que le projet a déjà changé (`mods/AI/Portage.cs`) :
  - `CarryTypePostfix` remplace le sac par l'objet tenu à la main quand la charge est un bloc :
    `HeldBrick`, `HeldLog`, `HeldPlank1-3`, `HeldIron1-3`, `HeldGlass1-3`, selon le nombre ;
  - le résultat est gardé 0,5 s, avec au plus 500 entrées en cache ;
  - points d'extension : `MainsVides` (l.55) et `AjouterObjetTenu` (l.58), utilisés par la brouette
    (`mods/Logistique/Plugin.cs:140`), le mage bâtisseur (`mods/Magique/MageBatisseur.cs:270`) et le cristal purifié
    (`mods/Magique/PortagePurifie.cs:80`).
  - Conséquence : **le sac ne reste visible que pour les charges en vrac** (pierre brute, fer brut, cristaux,
    nourriture…), qui sont justement celles qu'on ne sait pas distinguer.

### 2.3 Garde-robe (Wardrobe)
- Les objets de la garde-robe sont **purement visuels** : un MeshFilter et un MeshRenderer en `sharedMaterial`, sans
  `Tool` ni `NetworkIdentity`. Ils sont accrochés sous `prise.transform` avec `prise.socketMatrix * Locale`
  (`mods/Garderobe/Apparence.cs`, `Construire()` / `Objet()`).
- Le métier passe avant le cosmétique : le chapeau est caché si la tête porte un vrai objet, et le sac cosmétique si le
  dos porte une charge (`ChapeauMasque`, `SacMasque` dans `Apparence.cs`).
- Restauration quand un objet retourne à la réserve : `Brancher()` / `AvantLiberation` sur
  `GameObjectBeforeReleasedSignal` (`Apparence.cs:107-130`).
- Catalogue (`mods/Garderobe/Catalogue.cs`) : `NombrePaliers = 5`, deux voies (Invasion = 1, Conquête = 2),
  `Voies[voie, palier] = {chapeau, teinte, accessoire}`. `Teinter()` (luminance × couleur × 1,6) travaille sur des jpg
  lisibles chargés depuis `Info/Lua/Mods/halloween2016`. Les matériaux sont mis en cache (`MateriauChapeau`, clé
  chapeau*100+teinte).
- Fichier compagnon `csr_garderobe.json` (`mods/Garderobe/Compagnon.cs:138-164`) : une liste par Bricktron. Le lecteur
  exige au moins 8 champs et n'en lit que 8. Ajouter des champs 9 et 10 reste lisible par une ancienne version.
- La roue a un sous-menu de 8 commandes (`mods/Garderobe/GarderobeRoue.cs:34-37`), toutes occupées.

### 2.4 Outils améliorés (Logistics 0.1.3, non testés)
- Clones `CsrHacheFer` / `CsrPiocheFer` / `CsrMarteauFer` (palier 1) et `CsrHacheRenforcee` / `CsrPiocheRenforcee` /
  `CsrMarteauRenforce` (palier 2), faits à partir de Axe/Pick/Hammer et enregistrés dans la fabrique (clé d'asset
  répliquée). Ils portent la marque `CsrMarqueOutil {Palier, Genre}`.
- `Teinter(go, palier)` (`mods/Logistique/OutilsAmeliores.cs:768-791`) : un `new Material` par matériau source et par
  palier (en cache), avec `color` modifiée **seulement si le shader a `_Color`**.
  - TeinteFer : 0.62, 0.66, 0.72.
  - TeinteRenforcee : 0.35, 0.45, 0.75.
- Les shaders des accessoires sont des « Shader Forge / FalloffBumpDiffuse… », qui n'ont peut-être pas de `_Color`.
  Dans ce cas, la teinte promise (« outils gris acier », `docs/design/outils-ameliores.md:16`, l.152-155) serait
  invisible. Les critères de cette fiche (`outils-ameliores.md:270`, l.286) n'ont pas encore été observés en jeu.

### 2.5 Précédent dans le jeu
Les mods Lua d'Halloween remplacent le maillage et le matériau d'un asset par sa clé
(`work/Castle Story/Info/Lua/Mods/halloween2017/clientside.lua:70-71`, `Mesh.SetOnAssetKey` /
`Material.SetOnAssetKey`). Le jeu sait donc habiller un asset côté client, sans réseau. Cette fiche préfère pourtant
travailler instance par instance (voir 3.6), pour pouvoir revenir à l'origine et appliquer une variante à un seul
Bricktron.

---

## 3. Comportement visé

### 3.1 Répartition entre plugins

| Fonction | Plugin | Pourquoi |
|---|---|---|
| 1. Variantes à débloquer | **Wardrobe** | Même catalogue, mêmes paliers, même fichier compagnon que les chapeaux. |
| 2. Style par défaut | **Wardrobe** | C'est du contenu visuel. Depuis 0.41.0, l'IA ne garde plus de contenu. Purement local. |
| 3. Sac qui montre son contenu | **Wardrobe** | Visuel local. Il lit la charge sans la modifier et ne touche pas à `Portage`. |
| 4. Aspect selon le palier | **Logistics** | Logistics possède les clones d'outils. L'asset est répliqué : tout joueur qui a Logistics voit le palier, même sans Wardrobe. |
| Outil commun « matériau variante » | **IA** (`Fabrique`) | Sert à Wardrobe et à Logistics. Aucun changement de comportement pour l'IA, mais une nouvelle version de l'IA (décision 3). |

Dépendances :
- Wardrobe dépend déjà de l'IA.
- Wardrobe **ne référence pas** Logistics. Il reconnaît un outil amélioré en cherchant le composant par son nom de type
  (`GetComponent("CsrMarqueOutil")`, puis lecture du champ `Palier` par réflexion, mis en cache une fois). Sans
  Logistics, Wardrobe fonctionne seul.
- Logistics ne connaît pas Wardrobe.

### 3.2 Priorité de rendu
De la plus forte à la plus faible. Une règle plus forte décide de ce qu'elle couvre, et la suivante complète le reste.

0. **Règles du jeu, jamais touchées** : ce que le Bricktron tient (outil du métier, objet `Held*`, mains vides du mage
   ou de la brouette), l'emplacement, l'animation. Un objet `Held*` (bûche, brique, planche…) n'est jamais habillé.
1. **Palier d'outil** (Logistics) : il fixe la **couleur du métal**. C'est une information de jeu, elle passe avant la
   couleur d'une variante.
2. **Variante choisie** (Wardrobe) :
   - elle donne la couleur du métal et du manche quand l'outil n'a pas de palier ;
   - elle ajoute toujours son **ornement**, même avec un palier.
   Exemple : une hache renforcée avec la variante Corsaire a un métal bleu acier, un manche noir et une garde dorée.
3. **Contenu du sac** :
   - le **morceau qui dépasse** est toujours montré, variante ou pas, car c'est une information ;
   - la **teinte de contenu** ne s'applique que si le Bricktron n'a pas de variante de sac.
4. **Style par défaut** : tout ce qui reste.
5. **Origine** : si le réglage de style vaut « Origine » et qu'aucune règle plus forte ne s'applique.

### 3.3 Fonction 2 : style par défaut
- Concerne `Accessories.Axe`, `Pick`, `Hammer` et `Bag`, **seulement pour les Bricktrons de la faction du joueur
  local** (décision 2). Les autres factions (rivaux, autres joueurs, Corruptrons) gardent l'aspect d'origine.
  - Faction du joueur local : celle que contrôle ce poste. En coopération, si plusieurs joueurs partagent une faction,
    chacun voit cette faction habillée.
  - Spectateur ou joueur sans faction : rien n'est habillé.
  - Si un Bricktron change de faction (conversion, prise de contrôle), il est habillé ou rendu à l'origine au prochain
    contrôle, au plus 0,5 s plus tard.
- Aspect proposé : il doit rester **nettement distinct du gris acier du palier 1**, sinon on confondrait outil de base
  et outil de fer.
  - Outils : métal plus chaud (bronze patiné léger) et manche bois plus foncé, obtenus par teinte du matériau d'origine.
  - Sac : toile un peu plus claire et une **corde nouée au col**, faite d'une copie réduite du maillage de `HeldRope`
    (`Accessories.cs:129`).
- Exclusions : les armes (Sword, Shield, Bow, Crossbow, Poleaxe, Staff), les objets de métier (lanternes, Held*Ward…),
  les objets `Held*` et les clones des autres plugins (brouette, cristal purifié…) ne changent pas.
- Si le diagnostic du lot A montre qu'aucune teinte n'est possible sur ces shaders, sans même passer par une copie
  teintée de la texture (3.6), le style par défaut se limite aux ornements (corde du sac, bague de manche) et la fiche
  sera révisée.

### 3.4 Fonction 3 : sac qui montre son contenu
Comme le style par défaut, cette fonction ne concerne **que les Bricktrons de la faction du joueur local**
(décision 2). Le sac d'un Bricktron d'une autre faction garde l'aspect d'origine, sans morceau.

Quand un Bricktron de sa faction porte le sac (`Accessories.Bag` au dos, équipé par l'hôte), Wardrobe lit la charge (premier objet
stocké, la même règle que `CarryType`) et applique les règles suivantes.

**Morceau qui dépasse** (si le réglage vaut « Teinte et morceau ») :
- C'est un petit objet visuel créé sous le sac. Il reprend le maillage (`sharedMesh`) et le matériau partagé de la
  ressource portée, réduit d'après ses bornes à environ 0,15 bloc, et posé à l'ouverture du sac.
- Il est créé une fois par instance de sac, puis on change seulement son maillage et son matériau (en cache par
  ressource).

**Teinte du sac** :

| Charge | Teinte de la toile | Morceau |
|---|---|---|
| Pierre brute | gris pierre | caillou |
| Fer brut | brun rouille | minerai |
| Cristal (énergie) | toile claire, lueur légère couleur cristal | éclat |
| Cristal bleu (Arcane) | lueur bleue | éclat bleu (`HeldBlueCrystalChunck`, `Accessories.cs:123`) |
| Nourriture / citrouille | vert paille | petite citrouille (`HeldPumpkin`, l.139) |
| Tissu, corde, engrenage | toile naturelle | `HeldFabric` / `HeldRope` / `HeldCog` (l.127, 129, 125) |
| Ressource inconnue (autre mod) | style par défaut | aucun |

Cas limites :
- **Charge mélangée** : c'est le premier objet qui décide, comme le jeu pour choisir ce qu'on porte.
- **Charge qui change** : on met à jour au prochain contrôle, au plus 0,5 s plus tard.
- **Sac vidé** : le jeu retire le sac (`ChangeProp`) ; à son retrait, on remet ses matériaux d'origine et on cache le
  morceau.
- **Invité** : si la charge n'est pas lisible chez lui (stock non répliqué), il voit le sac au style par défaut, sans
  morceau. Rien de faux n'est affiché.
- **Sac cosmétique de la garde-robe** : il reste caché pendant le portage (règle existante, `SacMasque`).

### 3.5 Fonction 4 : aspect selon le palier (Logistics)
- La teinte `_Color` de 0.1.3 est remplacée par la technique de 3.6, qui fonctionne même si le shader n'a pas `_Color`.
- Palier 1 « fer » : métal gris acier froid, sans ornement.
- Palier 2 « renforcé » : métal acier bleui avec un léger reflet doré (lueur faible), plus un **petit engrenage**
  (copie réduite de `HeldCog`) fixé à la base du fer. La recette demande justement un engrenage.
- Comme le clone est répliqué, l'invité qui a Logistics voit le même palier. Les teintes sont appliquées une fois, quand
  le clone est créé, puis à chaque sortie de la réserve si l'instance a été restaurée.
- Wardrobe applique ensuite l'ornement de la variante par-dessus, sans changer la couleur du métal (priorité 1).

### 3.6 Technique d'habillage (commune)
- **Instance par instance** : on remplace `sharedMaterials` par des matériaux variantes **en cache**
  (`Dictionary<(Material source, int variante), Material>`), chacun créé une seule fois, à la première demande.
  - Les matériaux d'origine de l'instance sont gardés pour pouvoir être remis.
  - Aucun `renderer.material`, qui cloneraient un matériau à chaque appel.
- **Teinte** :
  - d'abord par les propriétés présentes dans le shader (`_Color`, `_FalloffColor`, `_EmissionColor`, testées par
    `HasProperty`) ;
  - à défaut, par une **copie teintée de la texture principale**, faite une seule fois (Graphics.Blit vers une
    RenderTexture puis en Texture2D, car les textures du jeu ne sont pas lisibles par GetPixels) ;
  - les deux méthodes sont mises en cache par couleur.
- **Ornements** : des enfants MeshFilter + MeshRenderer nommés `CsrHabillage…`, sans `Tool`, sans collider et sans
  `NetworkIdentity`, créés une fois par instance d'outil puis activés ou désactivés.
- **Détection des changements** :
  - de préférence, un postfix sur `Toolbag.OnEquipTool` / `OnUnequipTool` ou un abonnement aux signaux
    `OnToolEquiped` / `OnToolUnequiped` ;
  - à vérifier : l'invité passe-t-il aussi par là (`OnObjectTracked` → `AddObject`) ? Sinon, repli sur un balayage
    toutes les 0,5 s des emplacements `ToolAt` des Bricktrons déjà recensés par Wardrobe (recensement toutes les 5 s),
    comparé à l'identifiant d'instance en cache, sans allocation.
- **Retour à la réserve** : sur `GameObjectBeforeReleasedSignal` et à chaque retrait d'outil, on remet les matériaux
  d'origine et on cache les ornements. Sinon, le prochain Bricktron qui reçoit l'instance hériterait de la variante.
- **Outil commun proposé** : `Fabrique.MateriauVariante(Material source, Color teinte, Color lueur)` dans l'IA, avec le
  cache, la détection des propriétés et le repli par Blit. Il sert à Wardrobe et à Logistics.

### 3.7 Fonction 1 : variantes de la garde-robe
- On ajoute deux nouvelles familles au catalogue : **Outils** (un jeu assorti hache + pioche + marteau) et
  **Sac de portage** (habillage du sac `Bag` pendant les trajets, à ne pas confondre avec l'accessoire cosmétique de dos
  déjà existant).
- **Une variante d'outils et une variante de sac par palier**, ajoutées au tableau de la refonte des paliers
  (`personnalisation-bricktrons.md`, §1 de la refonte). Les prix ne changent pas.

| Palier | Invasion | Conquête |
|---|---|---|
| 1 | **Crépuscule** : métal noirci, liseré rouge, ruban rouge (`HeldFabric`) | **Pionnier** : métal brun, manche clair, corde (`HeldRope`) |
| 2 | **Rapiécé** : vert, corde nouée | **Forain** : rose avec liseré jaune, ruban |
| 3 | **Lune** : argent pâle, liseré blanc | **Corsaire** : noir et or |
| 4 | **Œil** : bleu nuit, éclat de cristal bleu (`HeldBlueCrystalChunck`) | **Grimoire** : violet, éclat de cristal |
| 5 | **Citrouille** : orange, petite citrouille (`HeldPumpkin`), lueur verte | **Céleste** : cyan avec lueur, éclat de cristal |

  - Le sac de portage de chaque variante reprend la teinte et accroche la même pièce sur le rabat.
  - L'éclat de cristal bleu reprend un maillage de base du jeu : il ne dépend pas d'Arcane.
- **Déblocage** : les joueurs qui ont déjà acheté des paliers reçoivent les nouveaux objets aussitôt, puisque le
  catalogue est dans le code. Pas de nouveau fichier de points.
- **Choix** :
  - Fenêtre : deux colonnes de plus, « Outils » et « Sac de portage », avec les mêmes cartes, le même cadenas et la même
    coche que les colonnes existantes.
  - Fenêtre : les deux colonnes se choisissent **séparément** (décision 1). On peut prendre les outils Corsaire et le
    sac Lune.
  - Roue : les 8 cases du sous-menu sont prises, et on n'en ajoute pas. Le bouton « Sac » existant parcourt toujours
    les accessoires de dos. Un appui long, ou un clic droit, applique d'un coup la **tenue de travail** suivante, c'est-à-dire
    les outils et le sac **du même nom** (décision 1). La tenue parcourue ne comprend que les variantes débloquées,
    plus « Style par défaut ». Si le Bricktron avait deux variantes différentes, la roue part de sa variante d'outils.
    Le moyen exact (appui long, clic droit, ou troisième état du bouton) est laissé au développeur selon ce que permet
    le menu radial du jeu, à condition qu'il reste découvrable par une infobulle.
  - « Tout retirer » et « Tout retirer (tous) » remettent aussi outils et sac au style par défaut.
- **Sauvegarde** : dans le fichier compagnon `csr_garderobe.json`, le champ 9 contient les outils (0 = aucun) et le
  champ 10 le sac de portage. Une ancienne version de Wardrobe ignore ces champs.
- **Exclusions** : les armes et les objets de métier n'ont pas de variante (soldats, archers, porteurs de lanterne gardent
  leur lecture militaire).
- Un outil retiré de la main (pause, changement de métier) n'emporte pas la variante : elle est attachée au **Bricktron**
  et appliquée à l'outil qu'il tient, quel qu'il soit.

---

## 4. Réglages (F1)

| Plugin, section | Clé | Défaut | Valeur « jeu d'origine » | Plage |
|---|---|---|---|---|
| Wardrobe, « Outils et sacs » | `StyleOutilsSacs` | `Retravaille` | `Origine` | `Retravaille` / `Origine` |
| Wardrobe, « Outils et sacs » | `SacMontreContenu` | `TeinteEtMorceau` | `Aucun` | `Aucun` / `Teinte` / `TeinteEtMorceau` |
| Wardrobe, « Outils et sacs » | `VariantesOutilsSacs` | `true` | `false` | booléen (faux : les variantes sont cachées, pas oubliées) |
| Logistics, « Outils améliorés » | `AspectPalier` | `Retravaille` | `TeinteSeule` (comportement 0.1.3) | `Retravaille` / `TeinteSeule` / `Aucun` |

- Tout changement de réglage s'applique sans relancer : le prochain contrôle (au plus 0,5 s) remet les instances à jour.
- Avec les trois réglages de Wardrobe à leur valeur d'origine, aucun outil ni sac n'est modifié. Les objets
  `CsrHabillage` sont cachés et les matériaux d'origine remis.

---

## 5. Textes visibles

| Où | FR | EN |
|---|---|---|
| En-tête de colonne (fenêtre) | Outils | Tools |
| En-tête de colonne (fenêtre) | Sac de portage | Carrying bag |
| Carte vide | Style par défaut | Default style |
| Noms des variantes | Crépuscule, Rapiécé, Lune, Œil, Citrouille, Pionnier, Forain, Corsaire, Grimoire, Céleste | Dusk, Patched, Moon, Eye, Pumpkin, Pioneer, Fairground, Corsair, Grimoire, Celestial |
| Infobulle de la carte | Hache, pioche et marteau assortis. Le palier d'outil garde sa couleur. | Matching axe, pickaxe and hammer. Tool tier keeps its colour. |
| Infobulle (sac) | Visible quand ce Bricktron porte des ressources en vrac. | Shown when this Bricktron carries loose resources. |
| Infobulle du bouton « Sac » (roue) | ajoute « Appui long : tenue de travail suivante (outils et sac assortis). » (texte à adapter au geste retenu) | adds “Hold: next work outfit (matching tools and bag).” |
| Récompense de palier (bandeau) | ajoute « + outils <nom> + sac <nom> » à la ligne existante | adds “+ <name> tools + <name> bag” |
| Descriptions F1 | en français, avec la valeur « jeu d'origine » | (wiki : `wiki/sources/reglages-en.json`) |

---

## 6. Multijoueur, sauvegardes, performances

**Multijoueur**
- Style par défaut et contenu du sac : calculés **localement**, sans réseau, et **chaque machine n'habille que sa
  propre faction** (décision 2).
  - Avec deux joueurs qui ont Wardrobe, chacun voit ses Bricktrons habillés et ceux de l'autre à l'origine.
  - Un joueur sans Wardrobe voit tout à l'origine.
  - L'hôte n'a pas de rôle particulier : il n'habille que sa faction, comme un invité.
- Contenu du sac chez un invité, pour sa propre faction : selon ce qui est lisible chez lui. Repli sur le style par
  défaut sans morceau.
- Variantes : **locales, seulement pour sa propre faction**. Les autres joueurs voient le style par défaut. La
  diffusion des apparences par les numéros 9441/9442, déjà prévue pour les chapeaux, pourra plus tard porter aussi les
  champs outils et sac. Ce n'est pas dans ces lots.
- Palier (Logistics) : l'asset cloné est répliqué. Le palier est visible par tous les joueurs qui ont Logistics, que ce
  soit sur l'hôte ou chez un invité, **et pour toutes les factions**.
  - Ce n'est pas incohérent avec la décision 2. Le palier n'est pas un habillage : c'est l'aspect propre d'un objet
    différent (`CsrHacheFer` n'est pas `Axe`), comme les autres objets du jeu dont on voit l'aspect chez l'adversaire
    (épée, arbalète). C'est une information de jeu (cet ouvrier va plus vite), au même titre que l'équipement d'un
    soldat.
  - Conséquence visible : chez un adversaire, on voit l'outil d'origine ou l'outil de palier ; chez soi, le style
    par défaut ou l'outil de palier. Les trois aspects restent distincts (critère 85).
  - L'ornement d'une variante, lui, reste réservé à sa faction : un adversaire voit l'outil de palier sans la garde
    dorée de Corsaire.
- Aucun message réseau nouveau, aucun changement de clé d'asset envoyée.

**Sauvegardes**
- Rien dans la sauvegarde du jeu. Les ornements `CsrHabillage` ne sont pas des objets suivis. **À vérifier dans le
  lot A** : une sauvegarde faite pendant qu'un outil porte un ornement, rechargée sans Wardrobe, doit se charger sans
  erreur ni objet fantôme.
- Variantes : champs 9 et 10 du fichier compagnon, compatibles avec une ancienne version.

**Performances**
- Rien n'est fait à chaque image.
  - Les matériaux variantes sont créés une fois par couple (source, variante). On attend quelques dizaines de matériaux
    au total.
  - Les copies teintées de texture sont faites une fois, par Blit, au plus une par couleur et par texture source.
  - Les ornements sont créés une fois par instance d'outil (la réserve limite le nombre d'instances).
- Contrôle des changements :
  - par signal si possible ;
  - sinon par un balayage étalé toutes les 0,5 s : quelques entiers comparés par Bricktron, sans allocation, ce qui
    reste négligeable pour 100 Bricktrons.
- Le morceau du sac : un seul objet par instance de sac, dont on change seulement le maillage et le matériau partagés.

---

## 7. Découpage en versions (lots livrables séparément)

| Lot | Contenu | Plugin(s) | Dépend de |
|---|---|---|---|
| **A** | Diagnostic au journal (shaders et propriétés de Axe/Pick/Hammer/Bag), `Fabrique.MateriauVariante`, détection des changements d'outil, restauration à la réserve, **style par défaut** et réglage `StyleOutilsSacs` | IA (+ version), Wardrobe | — |
| **B** | **Sac qui montre son contenu** (teinte, morceau, invité) et réglage `SacMontreContenu` | Wardrobe | A |
| **C** | **Aspect selon le palier** (nouvelle teinte, engrenage du palier 2) et `AspectPalier`, à fusionner dans le cycle Logistics 0.1.3 encore non testé | Logistics | A (outil commun) |
| **D** | **Variantes de la garde-robe** : catalogue, paliers, fichier compagnon (champs 9-10), colonnes de la fenêtre, roue, `VariantesOutilsSacs` | Wardrobe | A ; C pour la priorité du palier |
| **E** | Aperçu 3D de la fenêtre avec l'outil et le sac (fiche de l'aperçu, Wardrobe 0.1.3) | Wardrobe | D |

Le lot A peut révéler que la teinte ne passe pas par les propriétés du shader. Le repli par Blit est alors obligatoire
avant B, C et D, et le diagnostic dira aussi si la teinte actuelle des outils améliorés (0.1.3) est visible.

---

## 8. Critères d'acceptation

Numérotation à la suite de la fiche garde-robe (qui s'arrête à 83). Les critères 108 à 112 ont été ajoutés après les
décisions du 20/12/2026 ; ils sont rangés dans le lot qu'ils vérifient.

**Lot A : style par défaut**
84. Au lancement, le journal BepInEx contient une ligne de diagnostic par asset (Axe, Pick, Hammer, Bag) avec le nom du
    shader et les propriétés de couleur trouvées.
85. Avec `StyleOutilsSacs = Retravaille`, un bûcheron, un mineur et un bâtisseur tiennent un outil de couleur visiblement
    différente de l'origine, et différente du gris acier d'un outil de fer (Logistics).
86. Un Bricktron qui porte des pierres brutes a un sac avec une corde nouée au col.
87. Les armes des soldats et archers, les lanternes et les objets portés à la main (bûche, brique, planche, fer en
    lingot, verre) gardent leur aspect d'origine.
111. Dans une partie avec un rival (ou en multijoueur), les ouvriers des autres factions tiennent des outils et des sacs
    d'aspect d'origine, pendant que les siens ont le style retravaillé.
88. Passer `StyleOutilsSacs` à `Origine` dans F1 rend l'aspect d'origine à tous les outils et sacs en moins d'une seconde,
    sans relancer.
89. Faire changer de métier une dizaine de Bricktrons à plusieurs reprises : aucun outil ne garde un ornement ou une
    couleur qui ne correspond pas à son porteur (pas de fuite par la réserve).
90. Sauvegarder pendant que des Bricktrons travaillent, quitter, retirer Wardrobe, recharger : la partie se charge sans
    erreur au journal et sans objet flottant.
91. Avec 100 Bricktrons au travail, pas de baisse d'images par seconde mesurable par rapport au réglage `Origine`
    (Diagnostics, F8).

**Lot B : contenu du sac**
92. Un Bricktron qui rapporte du fer brut a un sac brun rouille avec un morceau de minerai qui dépasse. Un autre qui
    rapporte de la pierre brute a un sac gris avec un caillou.
93. Un Bricktron qui porte des cristaux a un sac avec une lueur légère et un éclat qui dépasse. Avec Arcane, le cristal
    bleu donne une lueur bleue.
94. `SacMontreContenu = Teinte` : la teinte change mais aucun morceau ne dépasse. `Aucun` : sac au style par défaut.
95. Quand le sac se vide et disparaît, puis réapparaît sur un autre Bricktron avec une autre ressource, il montre la
    bonne ressource.
96. Chez un invité, aucun sac de sa faction ne montre une ressource fausse (soit la bonne, soit le style par défaut).
112. Un ouvrier d'une autre faction qui rapporte du fer brut a un sac d'aspect d'origine, sans morceau qui dépasse.

**Lot C : palier (Logistics)**
97. Un Bricktron équipé d'une trousse de fer tient un outil gris acier bien visible ; avec la trousse renforcée, un outil
    bleu acier avec un petit engrenage à la base du fer.
98. Un invité qui a Logistics voit les mêmes couleurs de palier que l'hôte, y compris sur les outils des Bricktrons de
    l'hôte (le palier est visible pour toutes les factions).
99. `AspectPalier = TeinteSeule` rétablit l'aspect 0.1.3 ; `Aucun` donne un outil identique à l'outil de base.

**Lot D : variantes**
100. Après l'achat du palier 1 de Conquête, la fenêtre montre les cartes « Pionnier » dans les colonnes Outils et Sac de
     portage ; les autres variantes ont le cadenas.
101. Un Bricktron réglé en « Corsaire » tient une hache noir et or en bûcheron, puis une pioche noir et or s'il devient
     mineur.
102. Le même Bricktron avec la trousse renforcée a un métal bleu acier (palier) mais garde la garde dorée de Corsaire.
103. Avec une variante de sac, ce Bricktron porte des pierres dans un sac à la teinte de la variante, et le caillou
     dépasse quand même.
104. Les variantes choisies sont retrouvées après sauvegarde et rechargement. Une ancienne version de Wardrobe recharge
     le fichier compagnon sans erreur.
105. « Tout retirer » remet outils et sac au style par défaut.
106. `VariantesOutilsSacs = false` montre le style par défaut à tous ses Bricktrons ; le remettre à `true` rend les variantes
     choisies.
107. En multijoueur, un autre joueur voit les outils et sacs de mes Bricktrons à l'aspect d'origine, ou à l'aspect de
     palier s'ils ont une trousse (pas d'erreur, pas de variante, pas d'ornement).
108. Dans la fenêtre, on peut choisir les outils « Corsaire » et le sac « Lune » pour le même Bricktron ; les deux sont
     visibles en jeu.
109. Dans la roue, l'action de tenue de travail donne au Bricktron les outils et le sac du même nom, en ne parcourant que
     les variantes débloquées puis « Style par défaut » ; une infobulle indique comment la déclencher.
110. Le bouton « Sac » de la roue, en clic simple, parcourt toujours les accessoires de dos comme avant.

---

## 9. Décisions (réponses de l'utilisateur du 20/12/2026)

1. **Choix séparé dans la fenêtre, choix groupé dans la roue.** La fenêtre a deux colonnes indépendantes, Outils et Sac
   de portage. Dans la roue, une seule action applique les outils et le sac du même nom (voir 3.7, critères 108 à 110).
2. **Style par défaut et sac qui montre son contenu : seulement pour la faction du joueur.** C'est le contraire de la
   recommandation de la fiche. Les autres factions gardent l'aspect d'origine, et chaque machine n'habille que sa
   faction locale (voir 3.3, 3.4, 6, critères 107, 111 et 112).
   - Le palier de Logistics reste visible par tous ceux qui ont Logistics, sur toutes les factions. Ce n'est pas
     incohérent : c'est l'aspect propre d'un objet différent et une information de jeu, pas un habillage (voir 6).
   - Seul point à surveiller : chez soi, il faut distinguer trois aspects (style par défaut, fer, renforcé) au lieu de
     deux. C'est déjà exigé par le critère 85.
3. **Outil commun dans `Fabrique` de l'IA** (`Fabrique.MateriauVariante`). Il demande une nouvelle version de l'IA,
   livrée avec le lot A.
4. **Le palier passe avant la couleur de la variante ; armes et objets de métier exclus.** Ces règles étaient déjà
   celles de 3.2, 3.3 et 3.7 ; elles sont confirmées.

Il ne reste aucune question ouverte. Le moyen exact de déclencher la tenue de travail dans la roue (appui long, clic
droit ou troisième état du bouton) est laissé au développeur, avec une infobulle obligatoire (critère 109).

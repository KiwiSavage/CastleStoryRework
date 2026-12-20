# Protocole de test : Voltrons (Ennemis 0.1.0)

Ce protocole vérifie la V1 du plugin Ennemis : le Voltron, un Corruptron qui vole. Les références sont la fiche
`docs/design/ennemis.md`, les choix du codage dans `docs/DECISIONS.md` (section « Ennemis 0.1.0 ») et l'entrée de
`docs/CHANGELOG.md`. Le code est dans `mods/Ennemis/` : `Voltrons.cs` (vagues, registre, patchs), `Volant.cs` (vol)
et `Cibles.cs` (toits, cibles). Les blocs Lua ajoutés sont dans `Superpositions/remplacements.txt`.

## État avant la partie (vérifié le 2026-12-16)

- `dotnet build mods\Ennemis\CastleStoryRework.Ennemis.csproj -c Release -nologo` : **réussi, 0 avertissement, 0 erreur**.
- DLL de `work\Castle Story\BepInEx\plugins\` : **Ennemis** (16/12 20:50) et **AI** identiques, octet par octet, à
  celles de `bin\Release\`. **Rien à copier.** Météo 0.1.0 est installé : le bonus d'orage peut être testé.
- `fr.kiwisavage.castlestoryrework.ennemis.cfg` n'existe pas encore. Il sera créé au premier lancement, avec les valeurs par défaut.
- Le `LogOutput.log` actuel date d'une partie sans Ennemis. Au lancement, BepInEx **écrase** ce fichier. Ce protocole
  demande des relancements : **avant chaque relancement, copier** `LogOutput.log` vers
  `BepInEx\csr_debug\ennemis-partie1.log`, puis `ennemis-partie2.log`, etc.

### Ce qui n'est pas un échec (limites connues de la V1)
- Le volant **ressemble à un Corruptron**, figé dans sa dernière pose, qui oscille un peu. Il n'a ni corps de
  Minitron, ni particules, ni le nom « Voltron ».
- L'alerte « Des créatures volantes approchent ! » ne s'affiche **qu'une fois par session**, et seulement chez l'hôte.
- Un volant peut piquer sur un Bricktron qui nage, car l'eau n'est pas contrôlée.
- Les blocs du sommet ne sont cherchés qu'à **20 blocs au plus** du cristal visé.
- Un arbre ne protège pas : seul un voxel (un bloc ou un rocher) compte comme toit.

## Préparation

1. Lancer `work\Castle Story` et **noter l'heure du PC**. Ensuite, noter l'heure de chaque problème.
2. Au menu principal, ouvrir F1, section **Ennemis**. Les 11 réglages doivent être là. Pour tester vite, mettre :
   - `Volants = true`, `PremiereVague = 1`, `PartVolants = 50`, `CoutVolant = 1` ;
   - `VitesseVol = 6`, `AltitudeVol = 9`, `RayonCible = 16`, `DegatsBlocs = 1`, `BonusOrage = 1,5`,
     `MaxVolants = 20`, `PVVolants = 60` (valeurs par défaut).
   - Avec ces réglages et un premier budget de 6 (Invasion facile), la vague 1 compte **3 volants**
     (6 × 50 % / 1).
3. Lancer une **Invasion neuve**, en difficulté facile, sur une carte plate et petite. Prévoir **10 Bricktrons** :
   2 ou 3 **archers** (ou arbalétriers), 2 **chevaliers**, les autres ouvriers.
4. Avant d'appeler la première vague, construire près du cristal :
   - **A** : une **tour** de 4 à 5 blocs avec les archers en haut, à découvert ;
   - **B** : un **abri** à 3 blocs du sol (4 piliers et un toit plein de 3 × 3). Y garer un ouvrier (ordre de déplacement) ;
   - **C** : un **ouvrier seul**, dehors, à 10 blocs de tout autre Bricktron et à moins de 16 blocs du cristal ;
   - **D** : un **mur fermé** de 3 blocs de haut autour d'une partie du camp ;
   - **E** : quelques **blocs exposés** (rien au-dessus) à moins de 15 blocs du cristal, par exemple le haut de la tour ou du mur.
5. Prévoir des captures (Impr. écran ou F12 Steam). La partie dure **60 à 90 min**.
6. Pour appeler une vague tout de suite, utiliser le **bouton « vague suivante »** du panneau du minuteur des
   ennemis (hôte seulement). Les réglages F1 sont lus au moment de la vague : un changement vaut pour la vague suivante.

## Étapes

### 1. Démarrage (2 min) : chargement et patchs
1. Arriver au menu principal, puis lancer la partie.
- **À voir** : aucune fenêtre d'erreur, section « Ennemis » dans F1.
- **Journal attendu** :
  - `Loading [Castle Story Rework - Enemies 0.1.0]` puis l'en-tête `=== Castle Story Rework - Ennemis 0.1.0 | jeu v1.8.8 | …` ;
  - `Superpositions [Ennemis] : 3 bloc(s) dans 2 fichier(s), 0 fichier(s) ajouté(s).` ;
  - les cinq lignes `Patch OK` :
    - `Patch OK : Ennemis.RaidPresets (Project.RegisterClass : CsrEnnemisVolants, CsrVoltron, CsrEnnemisBilan)`
    - `Patch OK : Ennemis.Vol (Locomotion4.BrixUpdate)`
    - `Patch OK : Ennemis.Reaction (BricktronDamageReceiver.ApplyReactionServer)`
    - `Patch OK : Ennemis.Mort (BricktronDamageReceiver._Kill)`
    - `Patch OK : Ennemis.Reprise (Labor.Start)`
  - `Ennemis : Météo trouvé (orage ×BonusOrage sur la part de volants).`
- **Échec** : une ligne `Patch OK` absente, ou une ligne `Ennemis.… : patch échoué`, `Superpositions : enregistrement échoué`
  ou `Ennemis : fonctions Lua non publiées`.

### 2. Vague 1 : apparition et décollage (5 min) : critère 1
1. Regarder le point d'apparition des ennemis, puis appuyer sur **vague suivante**.
- **À voir** :
  - l'alerte « Des créatures volantes approchent ! Abritez vos Bricktrons sous des toits. » s'affiche ;
  - **3 volants** quittent le sol **tout de suite**, montent d'environ 9 blocs et volent en ligne droite vers le camp ;
  - ils passent **au-dessus** du mur D **sans le casser** ;
  - au-dessus du relief, ils montent sur place devant une falaise au lieu de la traverser.
- **Échec** :
  - un volant **fait un premier pas au sol**, joue l'animation de marche ou se tourne vers un mur avant de décoller ;
  - un volant reste au sol ou traverse le terrain ;
  - un volant reste coincé dans une falaise plus de 5 s ;
  - plus ou moins de 3 volants.
- **Journal attendu** : `Ennemis : vague 1, 3 volant(s) sur T unités ; 3 volant(s) en vol.` (T = 3 + les ennemis à pied
  de la vague). Aucune ligne `CsrVoltron a reçu une unité illisible` ni `cristal visé non reçu par CsrVoltron`.

### 3. Piqués et toits (10 min) : critère 2
1. Laisser les volants trouver l'ouvrier seul C, puis l'ouvrier sous le toit B.
- **À voir** :
  - C est attaqué **en piqué** : le volant descend droit sur lui, frappe **une fois**, remonte et revient environ 3 s plus tard ;
  - l'ouvrier sous le toit B n'est **jamais** visé, même si un volant passe juste au-dessus.
2. Pendant qu'un volant pique sur C, **envoyer C sous le toit B**.
- **À voir** : le volant **renonce** et remonte, sans frapper C sous le toit.
- **Échec** :
  - un Bricktron sous un toit plein (à 6 blocs ou moins au-dessus de sa tête) est frappé ;
  - un volant reste collé au Bricktron, en le frappant sans arrêt ;
  - un Bricktron est repoussé à travers un mur.
- **Journal attendu** : toutes les 60 s, s'il y a eu des coups, `Ennemis : N volant(s) en vol, M coup(s) de griffe en 60 s.`

### 4. Les archers abattent un volant (10 min) : critère 3, **priorité**
1. Laisser les archers de la tour A face aux volants. Si les volants restent hors de leur portée, rapprocher un
   ouvrier « appât » à découvert au pied de la tour.
- **À voir** :
  - les archers **visent les volants en vol**, tirent, et **touchent** une cible à environ 9 blocs au-dessus du sol ;
  - un volant touché **ne recule pas et n'est pas étourdi**, mais ses PV baissent ;
  - il **meurt** sous les flèches.
- **À rapporter** :
  - le nombre de flèches nécessaires pour abattre un volant, si possible ;
  - le nombre pour un Corruptron à pied de la même vague. Avec 60 % des PV, il en faut environ 6 pour 10.
- **Échec** :
  - les archers ignorent les volants : aucun tir pendant qu'un volant est à portée ;
  - les flèches passent au travers ;
  - un volant ne perd jamais de PV.
- Ensuite, faire frapper un volant **posé** par les chevaliers (étape 5).

### 5. Blocs du sommet (10 min) : critère 4
1. Mettre **tous** les Bricktrons sous un toit : dans l'abri B, ou à l'intérieur d'un bâtiment couvert.
- **À voir** :
  - un volant **se pose** sur un bloc exposé E et le **frappe** toutes les 1,5 s environ ;
  - le bloc s'abîme puis casse, comme sous les coups d'un Corruptron qui creuse ;
  - s'il y a plusieurs volants, ils **se répartissent** sur des blocs différents.
2. Faire sortir un chevalier qui frappe le volant posé, ou un archer qui lui tire dessus.
- **À voir** : dès qu'il perd des PV, le volant **redécolle**. Il redécolle aussi si un Bricktron à découvert passe à portée.
- **Échec** :
  - un volant se pose sur le terrain, dans l'eau ou sous un plafond ;
  - un volant reste immobile sans frapper ;
  - un volant reste posé alors qu'on le frappe ;
  - un bloc à plus de 20 blocs du cristal est attaqué alors que des blocs plus proches sont exposés.

### 6. Mort comme un Corruptron (pendant les étapes 4 et 5) : **priorité**
- **À voir** :
  - à la mort, le volant **tombe et disparaît** avec le même effet qu'un Corruptron ;
  - il lâche le **même butin**, de la pierre (ou du cristal bleu pour un ennemi violet, avec Magique) ;
  - aucun corps ne reste figé en l'air ;
  - la vague se termine normalement quand tous les ennemis sont morts.
- **Échec** :
  - corps suspendu dans le vide ;
  - unité morte qui continue de voler ;
  - butin absent ou en double ;
  - vague qui ne se termine jamais.

### 7. Corruptron recyclé après un volant (15 min) : **priorité**
Le jeu réutilise les Corruptrons morts pour les vagues suivantes. Un Corruptron neuf peut donc être un ancien volant.
1. Après la mort des volants de la vague 1, mettre `PartVolants = 25` et `CoutVolant = 4` (valeur par défaut) dans F1.
   Appeler les vagues 2 et 3.
- **À voir** :
  - chaque vague mélange 1 ou 2 volants et plusieurs **Corruptrons à pied** ;
  - chaque Corruptron à pied **marche, cherche un chemin, saute, casse le mur D et attaque** les Bricktrons comme dans le jeu d'origine.
- **Échec** :
  - un Corruptron à pied reste **figé**, sans IA, à son point d'apparition ;
  - il glisse sans animation, ou vole sans être compté ;
  - un volant qui marche ;
  - plus de volants à l'écran que le journal n'en annonce.
- **Journal attendu** : une ligne `Ennemis : vague 2, …` puis `Ennemis : vague 3, …`. Le nombre de volants vaut au plus
  budget × 25 % / 4, arrondi par défaut. Le total `en vol` doit correspondre à ce qu'on voit.

### 8. Orage (facultatif, 10 min) : critère 5
1. Dans F1, section Météo, mettre `ForcerMeteo` sur orage (ou utiliser Ctrl+F7 jusqu'à l'orage), puis appeler une vague.
- **À voir** : plus de volants qu'à la vague précédente, à budget voisin.
- **Journal attendu** : `Ennemis : vague N, n volant(s) sur T unités (orage ×1,5) ; …`.
- Remettre `ForcerMeteo` à `Auto`.

### 9. Sauvegarde et rechargement en pleine vague (10 min) : critère 7, **priorité**
1. Appeler une vague. **Pendant que 2 volants au moins sont en vol**, compter les volants, sauvegarder, puis
   revenir au menu et recharger la sauvegarde.
- **À voir** :
  - au plus 15 s après le chargement, les volants **volent toujours**, à la même altitude, et reprennent leurs cibles ;
  - leurs **PV restent réduits** : ils meurent toujours sous environ 60 % des flèches d'un Corruptron ;
  - un volant blessé avant la sauvegarde reste blessé ;
  - aucun volant n'est **un Corruptron au sol qui marche**.
- **Échec** :
  - volants retombés au sol, qui marchent ;
  - volants figés en l'air sans bouger ;
  - PV pleins d'un Corruptron (il faut autant de flèches qu'à pied) ;
  - erreur au chargement.
- **Journal attendu** : `Ennemis : N volant(s) rechargé(s).`, avec **N = le nombre de volants compté avant la
  sauvegarde**.
2. Copier `LogOutput.log` vers `csr_debug\ennemis-partie1.log` avant toute relance du jeu.

### 10. Valeur d'origine : `Volants = false` (10 min) : critère 9
1. Dans F1, mettre `Volants = false`, puis appeler une vague.
- **À voir** : **aucun volant** ; la vague ne compte que des ennemis à pied, comme dans le jeu d'origine.
- **Journal attendu** : **aucune** nouvelle ligne `Ennemis : vague …`.
2. Remettre `Volants = true`. Appeler une vague avec des volants, sauvegarder pendant qu'ils volent, puis mettre
   `Volants = false` et recharger.
- **À voir** : les volants de la sauvegarde sont des **Corruptrons au sol** qui marchent et attaquent normalement.
  C'est le cas le plus proche de « sauvegarde ouverte sans le plugin » (critère 10).
- **Journal attendu** : **pas** de ligne `volant(s) rechargé(s)`.
- **Échec** :
  - volants présents avec `Volants = false` ;
  - Corruptrons rechargés figés ;
  - erreur au chargement.
3. Remettre `Volants = true`.

### 11. Conquête : 4e attaque (20 à 30 min) : critère 1 en Conquête
1. Dans F1, remettre `PremiereVague = 4`, `PartVolants = 25` et `CoutVolant = 4`. Lancer une **Conquête** neuve, avec au
   moins un cristal corrompu sur la carte.
2. **Compter les attaques** des Corruptrons contre tes cristaux.
- **À voir** :
  - les attaques 1 à 3 n'ont **aucun volant** ;
  - à partir de la **4e**, des volants partent du cristal corrompu avec les Corruptrons et volent vers ton cristal.
  Leur comportement est celui des étapes 2 à 6.
- **Journal attendu** : `Ennemis : vague 4, n volant(s) sur T unités ; …`. Ici, le numéro est celui de l'**attaque**
  (compteur `Registry.CsrAttaques`). Aucune ligne `vague 1`, `vague 2` ni `vague 3`.
3. Facultatif : sauvegarder après la 2e attaque et recharger. Les volants doivent encore arriver à la 4e : le compteur
  est sauvegardé.
- **Échec** :
  - volants avant la 4e attaque ;
  - aucun volant à la 4e alors que l'attaque compte au moins 2 ennemis ;
  - volants en Bac à sable.

### 12. Multijoueur (facultatif, 15 min) : critère 8
Les deux joueurs ont les mêmes plugins (IA, Ennemis…).
1. L'hôte lance une Invasion avec les réglages rapides de la Préparation et appelle une vague. L'invité regarde.
- **À voir chez l'invité** :
  - les volants **se déplacent de façon fluide**, aux mêmes positions que chez l'hôte, et meurent en même temps ;
  - les Bricktrons de l'invité attaqués en piqué perdent bien des PV.
- **Ce qui est attendu en V1** : pas d'alerte chez l'invité.
- **Échec** :
  - saccades fortes ou téléportations ;
  - volants vus au sol chez l'invité ;
  - déconnexion.
- **À rapporter** : les deux `LogOutput.log` (hôte et invité), avec l'heure.

### 13. Fin
1. Sauvegarder, appuyer sur **Ctrl+F12** (rapport de bug), puis quitter. Copier `LogOutput.log` vers
   `csr_debug\ennemis-partie2.log` (ou le numéro suivant).

## À me rapporter
- Pour chaque étape : OK, problème ou non fait, avec l'**heure approximative**.
- Le nombre de flèches pour abattre un volant, et pour abattre un Corruptron (étapes 4 et 9).
- Le nombre de volants avant la sauvegarde et après le rechargement (étape 9).
- Le numéro de l'attaque avec les premiers volants en Conquête (étape 11).
- Tes impressions :
  - vitesse et altitude ;
  - le volant est-il lisible à l'écran (« Corruptron figé ») ?
  - difficulté avec 25 % ;
  - la règle des toits est-elle comprise ?
  - frustration éventuelle (volant hors de portée, invincible).
- Des captures :
  - un volant en vol, un piqué, un volant posé sur un bloc ;
  - tout corps figé en l'air, tout Corruptron immobile.
- Les fichiers : le dossier du rapport Ctrl+F12 (`work\Castle Story\BepInEx\rapports\<date>`) et les copies
  `csr_debug\ennemis-partie*.log`.

## Lignes attendues pour l'analyse (`LogOutput.log` et copies `csr_debug\ennemis-partie*.log`)

### Démarrage
- `Loading [Castle Story Rework - Enemies 0.1.0]`, en-tête `=== Castle Story Rework - Ennemis 0.1.0 | …`.
- `Superpositions [Ennemis] : 3 bloc(s) dans 2 fichier(s), 0 fichier(s) ajouté(s).`
- Les 5 lignes `Patch OK : Ennemis.RaidPresets / Vol / Reaction / Mort / Reprise`.
- `Ennemis : Météo trouvé (…)` ou `absent (…)`.

### En jeu
- `Ennemis : vague N, n volant(s) sur T unités[ (orage ×1,5)] ; K volant(s) en vol.` : une ligne par vague (ou
  attaque) avec des volants. Pour n, plusieurs plafonds :
  - n ≤ budget × `PartVolants` % / `CoutVolant` ;
  - n + volants vivants ≤ `MaxVolants`.
- `Ennemis : N volant(s) en vol, M coup(s) de griffe en 60 s.` : au plus une fois par minute.
- `Ennemis : N volant(s) rechargé(s).` : après le rechargement de l'étape 9 seulement.

### Interdits
- `Ennemis.… : patch échoué`, `Superpositions : enregistrement échoué`, `Ennemis : fonctions Lua non publiées`.
- `Ennemis : CsrVoltron a reçu une unité illisible`, `Ennemis : cristal visé non reçu par CsrVoltron`.
- Toute ligne `Ennemis : <endroit> : <message>`, où l'endroit est l'un des suivants : `vol`, `reprise`,
  `mort d'un volant`, `PV d'un volant`, `alerte`, `CsrEnnemisVolants`, `CsrVoltron`, `CsrEnnemisBilan`.
- Erreurs Lua dans `invasion.lua` ou `Raid.lua` (`ScriptRuntimeException`, `attempt to …`).
- `Exception`, `NullReference` liés à `Locomotion4`, `Labor`, `BricktronDamageReceiver` ou `Corruptron`.

### Freezes
- `CastleStoryRework_freezes.csv`, session du jour : nombre de `FREEZE`, et surtout aucun gel régulier quand des
  volants sont en vol ou posés. Le balayage des blocs se relance toutes les 4 s. À comparer aux parties
  précédentes.

## Récapitulatif à cocher

| # | Critère | Étape | OK / Échec / Non vérifiable | Heure, remarque |
|---|---|---|---|---|
| 0 | 5 `Patch OK : Ennemis.…`, superpositions (3 blocs, 2 fichiers), Météo trouvé, sans erreur | 1 | | |
| 1 | Volants dès la vague `PremiereVague`, au-dessus du relief, franchissent les murs sans les casser | 2 | | |
| 1b | Pas de premier pas au sol : décollage immédiat à l'apparition | 2 | | |
| 2a | Bricktron seul dehors attaqué en piqué (un coup, remontée, nouveau piqué) | 3 | | |
| 2b | Bricktron sous un toit jamais visé ; piqué annulé s'il s'abrite | 3 | | |
| 3a | Archers et arbalétriers visent, touchent et abattent un volant | 4 | | |
| 3b | Volant posé frappé par les chevaliers, sans recul ni étourdissement | 4, 5 | | |
| 4 | Sans Bricktron exposé : volant posé sur un bloc du sommet, qui l'endommage et repart s'il est attaqué | 5 | | |
| 5a | Part de volants ≤ `PartVolants` % du budget (journal) | 2, 7 | | |
| 5b | Orage : part ×1,5, ligne `(orage ×1,5)` | 8 | | |
| 6 | Aucun volant ne traverse le terrain ni ne reste bloqué dans une falaise | 2 à 5 | | |
| 6b | Mort comme un Corruptron : chute, disparition, butin, pas de corps en l'air | 6 | | |
| 6c | Corruptrons recyclés après des volants : marchent et attaquent normalement | 7 | | |
| 7 | Rechargement en pleine vague : volants en vol, PV réduits, `N volant(s) rechargé(s)` avec le bon N | 9 | | |
| 8 | Multijoueur : vol fluide chez l'invité, mêmes positions | 12 | | |
| 9 | `Volants = false` : aucun volant, aucune ligne `vague …` | 10 | | |
| 10 | Sauvegarde avec volants rechargée avec `Volants = false` : Corruptrons au sol, sans erreur | 10 | | |
| 11 | Conquête : premiers volants à la 4e attaque, ligne `vague 4` | 11 | | |

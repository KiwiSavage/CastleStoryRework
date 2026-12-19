# Protocole de test : IA 0.41.1, Logistique 0.1.1, Magique 0.1.1, Perf 0.9.1, Diag 0.14.1

Première partie avec les mods découpés (avant : IA 0.40.0 monolithique + Perf 0.9.0 + Diag 0.14.0, sauvegarde des
anciennes DLL dans `work\Castle Story\BepInEx\sauvegarde-plugins-0.40.0`).

## État avant la partie (vérifié le 2026-12-13)

- Compilation Release des cinq plugins : 0 erreur.
- DLL de `work\Castle Story\BepInEx\plugins\` identiques (taille, heure) à celles de `mods\<Mod>\bin\Release\` :
  AI 11:51, Logistique 11:51, Magique 11:51, Diag 11:49, Perf 11:31. Rien à copier.
- `LogOutput.log` actuel = partie précédente en 0.40.0 (12/12, 19:37). BepInEx l'écrase au lancement et garde
  l'ancien en `LogOutput.log.1` : **rien à faire**.
- Ancien `fr.kiwisavage.castlestoryrework.ai.cfg` : sections `[Echelle]` et `[Cristaux]` toutes aux valeurs par défaut.
  La migration doit donc écrire « aucun réglage modifié à reprendre » (et non « réglage repris »).
- Ancien `fr.kiwisavage.castlestoryrework.diag.cfg` : `[Diagnostic] TouchePanneau = F10`, `ToucheRecensement = F11` (valeurs
  par défaut) : pas de ligne « ancien réglage repris » attendue, mais ces deux clés doivent disparaître du fichier.

### Chiffres de référence (partie 0.40.0 du 12/12, environ 67 min de jeu)
- 41 lignes `Patch OK`, 0 `Error` / `Exception`.
- Avertissements HarmonyX : isBatchMode (ConfigManager, toléré), NatureRegistry, `<StartLua>c__AnonStorey10` et `F`,
  BlockInfoGenerator, BaseVoxelTransform.
- Freezes (CSV, session « version 0.14.0 ») : 40 freezes, dont 5 de 1 s ou plus, moyenne 597 ms.
- 4 « chantier vide supprimé », 0 « Bricktron(s) dégagé(s) », 2 lignes « Inactivité » (7 relances/min en moyenne).
- Brouette : des lignes « va vider une brouette chargée (59 objets) » existaient déjà, mais le joueur rapporte qu'elles ne
  sont jamais vidées dans le stockage.

## Préparation

1. Fermer le jeu s'il tourne. Lancer `work\Castle Story` (le raccourci habituel).
2. Avoir sous la main :
   - la sauvegarde où l'**atelier de magie** et/ou l'**atelier des bombes** restent en plan sans se valider ;
   - une sauvegarde (ou partie neuve) avec au moins **8 à 10 Bricktrons**, un stockage (palettes), du bois et de la
     pierre, et si possible un abri à brouettes avec une brouette **déjà pleine** (c'est utile pour l'étape 4).
3. Ne rien changer dans F1 avant la première partie (réglages par défaut : `[Brouette] SeuilVidage = 12`,
   `[Inactivite] SecondesAvantNouvelEssai = 6`).
4. Noter l'heure du PC au lancement. Pendant toute la partie, **noter l'heure approximative** de chaque problème vu
   (Bricktron immobile, freeze, objet qui disparaît, bâtiment bloqué…).
5. Durée : **au moins 30 à 45 min de jeu** avec de la construction en continu.

## Étapes

### 1. Menu principal : chargement des plugins (2 min)
- **À voir** : le jeu arrive au menu sans fenêtre d'erreur.
- F1 : les sections Castle Story Rework apparaissent pour IA, Logistique, Magique, Perf, Diag. Dans Logistique :
  `[Echelle]` et `[Brouette] SeuilVidage = 12`. Dans Magique : `[Cristaux]`.
- **Échec** : un des cinq plugins absent de F1, ou section `[Echelle]` / `[Cristaux]` vide.

### 2. Charger la sauvegarde aux ateliers bloqués (5 min)
1. Charger la partie. Attendre **15 s** sans rien faire, la caméra près de l'atelier bloqué.
2. **À voir** :
   - si l'atelier avait déjà reçu tous ses matériaux : il **se transforme en bâtiment** ; des **cristaux bleus** peuvent
     apparaître au sol à côté (ceux livrés en trop) ;
   - sinon : les Bricktrons livrent ce qui manque (soufre, bois…) puis il se transforme. **Il ne doit plus demander de
     cristal bleu** (sauf si l'atelier en coûte d'origine).
3. Poser un **nouvel atelier de magie** et un **nouvel atelier des bombes** : ils doivent se valider à la fin.
4. Vérifier qu'une palette accepte toujours le cristal bleu (bouton cristal bleu de la palette, cristal rangé dessus).
- **Échec** : atelier encore plan après 2 min avec tous les matériaux livrés ; cristaux qui disparaissent ; palette qui
  refuse le cristal bleu.

### 3. Contenu des mods (5 min)
Dans le menu de construction, vérifier la présence de : **échelle et demi-échelle**, **abri à brouettes**, **fournaise
magique**, **portail**. Dans la sauvegarde : les échelles, la brouette, la fournaise, le cristal purifié et les portails
existants sont toujours là (rien de disparu, pas de bloc rose ou invisible).
- Faire monter un Bricktron à une échelle (chargé si possible).
- Si possible : un cristal bleu dans la fournaise magique donne du cristal purifié ; un Bricktron passe par un portail.
- **Échec** : un élément absent du menu, objet disparu de la sauvegarde, Bricktron qui ne monte pas à l'échelle.

### 4. Brouettes (10 min, en même temps que l'étape 5)
1. Si la sauvegarde a une brouette **pleine** posée : dans la minute, un Bricktron sans travail va la chercher, la pousse
   jusqu'au stockage et la **vide dans le stockage** (les objets apparaissent sur les palettes, pas en tas par terre).
2. Laisser les Bricktrons ranger (récolte de bois, démolition). Quand une brouette a **environ 12 objets**, ou n'a rien
   reçu depuis 20 s, son ouvrier (s'il est libre) ou un ouvrier libre proche l'emmène au stockage et la vide.
3. **Échec** : brouette qui reste pleine plus de 2 min alors que des Bricktrons sont inactifs ; contenu versé par terre
   (sauf après plusieurs échecs, cas rare) ; Bricktron qui abandonne son chantier pour une brouette alors qu'il
   travaillait.

### 5. Construction active et IA (25 min ou plus)
Poser un gros chantier (mur ou tour de plusieurs étages, plusieurs chantiers en même temps), affecter des Bricktrons.
- **À voir** :
  - peu de Bricktrons « Inactif » alors qu'il reste du travail accessible ; ceux qui le sont repartent d'eux-mêmes ;
  - un Bricktron continue sur les blocs voisins de celui qu'il vient de poser (pas d'aller-retour d'un bout à l'autre) ;
  - pas de bloc posé qui bouche l'accès aux autres ;
  - un chantier dont tous les plans sont finis **garde ses Bricktrons affectés** (ils ne repassent pas tous Inactif) ;
  - un Bricktron coincé dans un bloc est replacé à côté.
- **Échec** : groupe de Bricktrons inactifs plus de 1 min avec du travail ; affectation perdue ; Bricktron figé.
- Freezes : noter l'heure de chaque gel d'une seconde ou plus, et dire si c'est plus ou moins qu'avant.

### 6. Touches de diagnostic (2 min)
1. **F10** : le panneau de diagnostic s'ouvre / se ferme.
2. **F11** : recensement (message, ou ligne dans le journal).
3. **F8** : comptage par type.
4. **F12 seule** : **rien ne doit se passer**.
5. **Ctrl+F12** : un rapport est créé dans `work\Castle Story\BepInEx\rapports\<date>`.
- **Échec** : une touche sans effet, F12 seule qui fait quelque chose, pas de dossier de rapport.

### 7. Second chargement (2 min)
Revenir au menu principal (sauvegarder d'abord), puis recharger une partie. Le chargement doit être aussi rapide
(le nettoyage de démarrage est sauté aussi la 2e fois).

### 8. Cas « réglage à la valeur d'origine » (5 min, en fin de partie)
Dans F1 :
- Logistique `[Brouette] SeuilVidage = 0` : la brouette n'est plus vidée à 12 objets, seulement quand elle est vraiment
  pleine (ou après 20 s sans dépôt).
- IA `[Inactivite] SecondesAvantNouvelEssai = 0` : plus aucune relance des inactifs (comportement du jeu d'origine ;
  plus de ligne « Inactivité » dans le journal).
Remettre ensuite **12** et **6**.

## À me rapporter
- Impressions générales (inactifs, choix de tâches, lenteurs) comparées à la partie précédente.
- Pour chaque étape : OK / problème, avec l'**heure approximative**.
- Captures d'écran des problèmes (atelier bloqué, brouette pleine non vidée, Bricktrons inactifs).
- Le dossier de rapport Ctrl+F12 s'il a été créé.
- Ne pas relancer le jeu avant l'analyse (sinon `LogOutput.log` passe en `.1`, puis est perdu au lancement suivant).

## Lignes attendues dans `work\Castle Story\BepInEx\LogOutput.log` (pour l'analyse)

### Chargement
- En-têtes : `=== Castle Story Rework - IA 0.41.1`, `Logistique 0.1.1`, `Magique 0.1.1`, `Perf 0.9.1`, `Diag 0.14.1`.
- **Aucune** ligne `Plugin Logistique absent` / `Plugin Magique absent`.
- `Migration : aucun réglage modifié à reprendre de l'IA pour Logistique` et `… pour Magique` (une seule fois ; absentes
  au second lancement). Un `Migration : réglage repris de l'IA` serait inattendu ici (valeurs par défaut).
- `Patch Lua OK [IA]`, `[Logistique]`, `[Magique]` ; **aucun** `Patch Lua ÉCHEC`.
- Diag : `Diagnostic actif. Panneau : F10, recensement : F11, types : F8, nettoyage Lua : désactivé`. Pas de
  `Touches : ancien réglage repris` (anciennes valeurs = défaut) ; après la partie, `[Diagnostic] TouchePanneau` et
  `ToucheRecensement` absents de `config\fr.kiwisavage.castlestoryrework.diag.cfg`, section `[Touches]` présente.

### `Patch OK` à trouver
- IA : `ordre de construction (dernier accès, continuité sur le bloc retenu)`, `journal des arrêts en marche`,
  `signalement des Bricktrons bloqués (`, `livraison des matériaux portés`, `TerrainPathNode.Init (liens de chemin : échelles, portails)`,
  `palettes réservées`, `blocs de pierre portés en main`, `pas de minage les mains prises`, `trajets lissés`, `calcul des chemins accéléré`, `noms de chantiers`, `démolition remboursée`, etc.
- Logistique : `échelles utilisables (liens de chemin + montée/descente)`, `échelle (grimper chargé le long d'une échelle)`,
  `brouettes posables (place, vidage)`, `brouette, rangement réel distingué de l'évaluation des tâches`.
- Magique : `cristaux bleus dans la profondeur`, `ennemis violets → cristal bleu`, `tri du cristal bleu`,
  `icônes du cristal bleu`, `fournaise magique (recette cristal purifié)`.
- Perf : `réserve Lua, agrandissement immédiat avant saturation (Allocate).` **et** `(Allocate(int[])).`,
  `nettoyage de démarrage sauté à chaque chargement de partie`.
- Total attendu nettement au-dessus de 41 (nouveaux patchs Perf et Logistique).

### Contenu
- `[Brouette] structure créée`, `[Brouette] objet brouette créé`, `[Fournaise magique] structure créée`,
  `[Fournaise magique] recette créée`, `[Portail] structure créée`, `[Portail] réseau : N portail(s)`,
  `[Capacités] modèles : N contenant(s) acceptent maintenant le cristal bleu / purifié (plans et chantiers exclus).`

### Avertissements HarmonyX
- Seul toléré : `isBatchMode`. Plus de `NatureRegistry`, `BlockInfoGenerator`, `BaseVoxelTransform`, `AnonStorey`,
  `GoalIsRejected`, `CheckSnapToFloor`, `PopOutOfGround`.

### Ateliers (Magique)
- `[Capacités] plan réparé : <nom>` avec, selon le cas, `(cristal bleu retiré du coût)`,
  `(N cristal(aux) hors coût posé(s) au sol)`, `(complet : transformation relancée)` ou `; reste à livrer : …`.
- Échec : `[Capacités] plan … : cristaux hors coût toujours présents après 6 essais`, ou `réparation du plan … : <exception>`.

### Brouettes (Logistique)
- `[Brouette] <nom> (son ouvrier | …) va vider une brouette chargée (N objets) dans <stockage> (D m)`.
- `[Brouette] <nom> a vidé la brouette dans <stockage> (avant → après objets).` : la preuve du vidage réel.
- Problèmes : `vidage échoué (<raison>), essai n/3`, `3 vidages échoués : contenu déposé au sol`,
  `aucun stockage avec de la place`, `le jeu propose une brouette comme stockage général`, `suivi d'une brouette : <exception>`.

### IA
- `Inactivité : N Bricktron(s) relancé(s) dans la dernière minute.` (doit rester faible et baisser quand ils échouent).
- `[Ordre] dernière minute : …` (pénalités « dernier accès », choix favorisés par la continuité).
- `[Arrêts] 2 dernières minutes : …`, `[Arrêts] origine des blocages : … CheckSnapToFloor > PopOutOfGround …`,
  `[Arrêts] N Bricktron(s) dégagé(s)`.
- `[Chantiers] chantier vide supprimé` : seulement pour des chantiers sans ouvriers.

### Perf
- `Vidangeur : nettoyage de démarrage ignoré.` **à chaque chargement** (2 fois si l'étape 7 est faite).
- `Marge libre : tas …` peu fréquent ; `Références faibles : A -> B (… mortes retirées, … scripts) en X ms.`
- `Réserve Lua agrandie en urgence` éventuelle (sans erreur).

### Freezes
- `CastleStoryRework_freezes.csv`, dernière session (`DEMARRAGE … version 0.14.1`) : nombre de `FREEZE`, part
  de 1 s ou plus, moyenne, rapportés au temps de jeu ; à comparer aux 40 / 5 / 597 ms de la session 0.14.0.

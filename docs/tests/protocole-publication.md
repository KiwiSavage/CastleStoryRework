# Protocole de test avant la première publication

Versions testées : **IA 0.40.0, Perf 0.9.0, Diag 0.14.0** (zips de `dist\`, construits le 2026-12-12).
Ce qui n'a jamais été vu en jeu : les fichiers du jeu modifiés en mémoire (IA 0.39.0), l'en-tête du journal et le
rapport de bug Ctrl+F12 (0.40.0 / 0.9.0 / 0.14.0), l'installation par les zips sur un jeu **non patché**.

Durée : environ 1 h 15 pour les parties A à E, plus 20 min pour la partie F (gestionnaire de mods, facultative).
**Pendant toute la séance, note l'heure (horloge Windows) de chaque problème**, même s'il est petit.

Vérifié avant la séance (testeur) : les trois plugins compilent sans erreur ; les DLL des zips `-manuel` et
`-thunderstore` sont identiques à celles de `work\Castle Story\BepInEx\plugins` (mêmes empreintes SHA-256) et aucun
fichier source n'a changé depuis. Le jeu d'origine (`original\Castle Story`) n'a pas de dossier `Info\Blueprints` ni de
`steam_appid.txt`.

---

## A. Préparer une copie du jeu non patchée (15 min)

On copie la référence `original\Castle Story` (lecture seule, elle n'est pas modifiée) vers un dossier de test hors du
dépôt et hors de Steam. **Ne pas utiliser `Installer.bat`** : il applique `Appliquer-Patchs.ps1` (étape 4/4) et copie
les DLL directement dans `BepInEx\plugins`, ce qui n'est pas la situation d'un joueur.

**A1. Copier le jeu.** Dans PowerShell :
```powershell
robocopy "E:\CastleStory-rework\original\Castle Story" "E:\CSR-test\manuel\Castle Story" /E
```
- Attendu : la copie se termine sans « ERREUR ».

**A2. Vérifier que la copie n'est pas patchée.**
```powershell
$o = "E:\CastleStory-rework\original\Castle Story"; $t = "E:\CSR-test\manuel\Castle Story"
(Get-FileHash "$o\Castle Story_Data\Managed\Assembly-CSharp-firstpass.dll").Hash -eq (Get-FileHash "$t\Castle Story_Data\Managed\Assembly-CSharp-firstpass.dll").Hash
Get-ChildItem $t -Recurse -Filter *.orig
Get-ChildItem "$t\Info" -Recurse -Include *.lua,*.txt,*.csv | Select-String -Pattern CastleStoryRework -List
Test-Path "$t\steam_appid.txt"; Test-Path "$t\Info\Blueprints"
```
- Attendu : `True`, puis rien, puis rien, puis `False`, `False`.
- Sinon : arrêter et me prévenir (la copie n'est pas « vierge »).

**A3. Installer BepInEx comme un joueur.** Télécharger `BepInEx_win_x64_5.4.23.x.zip` (dernière 5.4.x) sur
https://github.com/BepInEx/BepInEx/releases et l'extraire dans `E:\CSR-test\manuel\Castle Story` (à côté de
`Castle Story.exe`).
- Attendu : `winhttp.dll`, `doorstop_config.ini` et le dossier `BepInEx\core` à côté de l'exe.
- Si pas d'accès à Internet : copier depuis `work\Castle Story` seulement `winhttp.dll`, `doorstop_config.ini`,
  `.doorstop_version` et `BepInEx\core` (rien d'autre : ni `plugins`, ni `config`). Noter la méthode utilisée.

**A4. Premier lancement, BepInEx seul, sans `steam_appid.txt`.** Steam ouvert, double-clic sur
`E:\CSR-test\manuel\Castle Story\Castle Story.exe`. Attendre le menu principal, quitter.
- Attendu : `BepInEx\LogOutput.log` et `BepInEx\config\BepInEx.cfg` créés dans la copie de test.
- À noter : est-ce bien la copie de test qui a démarré, ou Steam a-t-il relancé son propre jeu (aucun
  `LogOutput.log` créé dans la copie, ou un message Steam) ? Le README dit que `steam_appid.txt` n'est plus nécessaire :
  c'est vrai dans le dossier Steam, mais je veux savoir ce qui se passe pour une copie hors Steam.
- Si le jeu ne démarre pas depuis la copie : créer le fichier (ce n'est pas une modification du jeu, seulement le
  lanceur Steam) puis relancer :
  `Set-Content -NoNewline "E:\CSR-test\manuel\Castle Story\steam_appid.txt" 227860`
- Constaté le 2026-12-12 : sans ce fichier, la copie hors Steam **démarre** et BepInEx se charge, mais `output_log.txt`
  contient `InvalidOperationException: Steamworks is not initialized` (`SteamWorkshopAgent.Awake`) : pas de Workshop,
  ni sans doute de multijoueur. Sans effet sur les tests A à E en solo ; le créer pour la partie F ou tout test réseau.
  Le README précise désormais que ce fichier n'est utile que pour une copie hors du dossier Steam.

**A5. Installer les trois zips `-manuel`.** Jeu fermé, extraire dans `E:\CSR-test\manuel\Castle Story` (clic droit >
Extraire tout, en choisissant le dossier du jeu, ou `Expand-Archive <zip> -DestinationPath <dossier du jeu>`) :
`dist\CastleStoryRework_SmarterBricktrons-0.42.0-manuel.zip`, `dist\CastleStoryRework_Performance-0.10.0-manuel.zip`,
`dist\CastleStoryRework_Diagnostics-0.15.0-manuel.zip`.
- Attendu : trois dossiers `BepInEx\plugins\CastleStoryRework.SmarterBricktrons\`, `…Performance\`, `…Diagnostics\`, chacun avec sa DLL, `README.md`
  et `CHANGELOG.md`. Aucune DLL directement dans `BepInEx\plugins\`.
- Pas de ConfigurationManager (F1) : un joueur ne l'a pas ; les réglages se modifieront dans les `.cfg`.

---

## B. Démarrage : journal et fichiers sur le disque (10 min)

**B1. Lancer le jeu, rester au menu principal 30 s, quitter.** Ouvrir `BepInEx\LogOutput.log` dans le Bloc-notes et
chercher (Ctrl+F) :
- `=== Castle Story Rework -` : **trois** lignes (IA 0.40.0, Perf 0.9.0, Diag 0.14.0), chacune avec `jeu v1.8.8`,
  `BepInEx 5.4…` et la liste des trois DLL (`CastleStoryRework.SmarterBricktrons\CastleStoryRework.SmarterBricktrons.dll`, …).
- **Aucune** ligne `ATTENTION`.
- `Rapport de bug : touche` : **une seule** ligne (le premier mod chargé).
- `Superpositions : 38 bloc(s) dans 12 fichier(s), 5 fichier(s) ajouté(s).`
- `Superpositions : plan installé Info/Blueprints/AbriBrouettes/…` (trois lignes : graph.json, meta.json, thumbnail.png).
- `Patch OK : Livre.Lire (2 lecture(s) remplacée(s))`, `Patch OK : BrixScriptLoader.LoadFile`,
  `Patch OK : UIGameObserver.lua_GetFilenamesAtPath`, `Patch OK : Asset_Language.Disk_ReadCSV`,
  `Patch OK : Project.Initialize (1 sélecteur(s) remplacé(s))`,
  `Patch OK : KnowledgeUpdater.CreateTree (1 attente(s) remplacée(s), réactive)`, `IA améliorée active.`
- Des lignes `Patch Lua OK : Info/Languages/…` (2 lignes, lues au démarrage). Les lignes `Patch Lua OK : Info/Livre/…`
  et `Info/Lua/…` n'apparaissent **qu'en partie** (le Livre, les menus circulaires, est lu au chargement de la carte) :
  les vérifier après la partie C. Au total, après une partie : 12 fichiers et 38 blocs (chaque ligne en `n/n bloc(s)`).
- Échec : `ÉCHEC`, `aucun sélecteur remplacé`, `aucune attente remplacée`, `méthode introuvable`, `Exception`.
- À noter : les lignes manquantes ou en trop (copier-coller).
- Déjà connus, sans lien avec les mods (présents aussi dans `work`) : 4 avertissements `HarmonyX` (`isBatchMode`,
  `NatureRegistry`, `StartLua…MoveNext`, recherches facultatives) et, dans `output_log.txt`, une
  `NullReferenceException` dans `NetworkLobbyPlayer.OnSceneLoaded` (code réseau d'Unity) au chargement d'une partie.

**B2. Vérifier le disque.** Le dossier `Info\Blueprints\AbriBrouettes\` existe maintenant (3 fichiers). Relancer la
commande `Select-String` de A2 : toujours **rien** (les Lua, le Livre et les langues ne sont pas modifiés sur le disque).

---

## C. Partie : ce que les fichiers en mémoire doivent montrer (25 min)

Nouvelle partie (bac à sable / carte libre), langue du jeu en **français**, au moins 6 Bricktrons, ressources de
départ suffisantes. Le journal doit ensuite contenir des `Patch Lua OK : Info/Lua/…` (gameplayTest, Menu_TaskList,
GameMenu, Data_Operable, Meta_*).

| # | Action | Attendu | Échec à noter |
|---|---|---|---|
| C1 | Regarder le bouton de vitesse en haut. Cliquer dessus plusieurs fois. | Libellé « Vitesse x… » qui suit la vitesse réelle, jusqu'à ×4. | Libellé d'origine « x2 », pas de ×4. |
| C2 | Bouton **Blocs**, poser quelques blocs ; refaire **Blocs** et poser d'autres blocs ailleurs. | Deux chantiers distincts dans la liste des tâches : « Bâtir 1 - n » et « Bâtir 2 - n » (numéro + tâches restantes). | Tout dans un seul chantier ; noms sans numéro. |
| C3 | Survoler un chantier « Bâtir » dans la liste des tâches. | Cadre sombre au-dessus : « Bloc de bois x10 »… | Rien ne s'affiche, ou texte vide. |
| C4 | Choisir un chantier existant dans la liste, puis **Blocs**. | Les nouveaux blocs s'ajoutent à **ce** chantier. | Nouveau chantier créé. |
| C5 | Ouvrir le menu des structures. | **Échelle**, **Demi-échelle**, **Portail**, **Fournaise magique**, **Brouette** présentes avec nom et icône. | Entrée absente, sans nom, ou icône d'un autre objet (tableau, établi). |
| C6 | Construire une échelle contre un mur et une brouette. | Elles se construisent, les Bricktrons grimpent l'échelle. | Blocage, erreur. |
| C7 | Clic sur la brouette (menu circulaire). | Menu « Brouette » avec **Déplacer** et les exclusions, dont **Cristal bleu** et **Cristal purifié**. Tester **Déplacer** : un ouvrier la pousse. | Menu d'origine ou vide. |
| C8 | Créer un tunnel ou une carrière, le sélectionner. | Bouton **Garder le cristal bleu** (icône cristal) ; au survol, infobulle « Garder le cristal bleu… ». Le basculer. | Bouton absent ; infobulle vide ou en anglais. |
| C9 | Menu d'une palette (zone de stockage) > exclusivités. | **Cristal bleu** et **Cristal purifié** présents, textes en français. | Textes `##gamemenu_…` bruts. |
| C10 | Bibliothèque de plans (bouton Plans). | Plan **AbriBrouettes** visible et posable. | Absent. |
| C11 | Construire une fournaise magique, y amener du cristal bleu (si la carte en donne rapidement ; sinon, sauter). | Recette « Cristal purifié », infobulles en français. | Fournaise sans recette. |
| C12 | **Sauvegarder** la partie (nom : `test-csr`) avec au moins une échelle, une brouette, un portail et une fournaise magique posés (même non terminés). | Sauvegarde OK. | Erreur. |

Partout : un texte qui commence par `##` est une clé de langue non traduite, à noter avec l'endroit.

---

## D. Rapport de bug Ctrl+F12 et F12 seule (10 min)

| # | Action | Attendu | À noter |
|---|---|---|---|
| D1 | En partie : **Ctrl gauche + F12**. | Message en bas de l'écran « Rapport de bug créé : …\BepInEx\rapports\<date> » pendant environ 8 s ; l'explorateur s'ouvre sur ce dossier. | Message absent ou durée très différente ; explorateur fermé ou caché derrière le jeu. |
| D2 | Contenu du dossier. | `rapport.txt`, `LogOutput.log`, `output_log.txt`, les `.cfg` `fr.kiwisavage.castlestoryrework.*` (+ `LogOutput.log.1` et `CastleStoryRework_freezes.csv` s'ils existent). | Fichier manquant ; section `[Fichiers non copiés]` dans `rapport.txt`. |
| D3 | Ouvrir `rapport.txt`. | Versions (jeu v1.8.8, BepInEx, Unity 5.6), trois plugins CSR sans « NON CHARGÉ », trois DLL, réglages modifiés « (aucun) », scène, vitesse, système. Accents lisibles. | Section vide, accents cassés. |
| D4 | **Ctrl droit + F12**, attendre 2 s. | Un **deuxième** dossier (heure différente). | Rien ne se passe. |
| D5 | Au menu principal : Ctrl+F12. | Rapport créé aussi (scène du menu). | Erreur. |
| D6 | En partie : **F12 seule**. | Nettoyage Lua du mod Diag : une ligne `reserve_lua: … NETTOYAGE: …` dans le journal, **pas** de nouveau dossier de rapport. | Rapport créé, ou pas de nettoyage. |
| D7 | Ctrl+F12 : la ligne `reserve_lua … NETTOYAGE` ne doit **pas** apparaître. | Seulement le rapport. | Les deux se déclenchent. |

Si l'explorateur ne s'ouvre pas en plein écran, réessayer en mode fenêtré et noter la différence.

---

## E. Réglage « valeur d'origine », avertissements, sauvegarde sans le mod IA (20 min)

**E1. Couper les fichiers en mémoire.** Jeu fermé, dans `BepInEx\config\fr.kiwisavage.castlestoryrework.ai.cfg`, section
`[Fichiers du jeu (en memoire)]` : `Actives = false`. Dans `[Reactivite]` : `AttenteMaxTicks = 200`,
`SelecteurParEchantillon = false`. Lancer, **nouvelle** partie (pas `test-csr`).
- Attendu : plus aucune ligne `Patch Lua OK` ; bouton vitesse d'origine (pas de ×4), pas de « Garder le cristal
  bleu », pas de numéro dans les noms de chantiers, menus de brouette et de palette d'origine. Le jeu reste jouable.
- À noter : ce que deviennent l'échelle, la brouette, le portail et la fournaise magique dans le menu des structures
  (absents, sans nom, erreur ?). Faire Ctrl+F12 : `rapport.txt` doit lister les trois réglages modifiés avec leur
  valeur par défaut.
- Remettre ensuite `Actives = true`, `AttenteMaxTicks = 45`, `SelecteurParEchantillon = true`.

**E2. Avertissement « DLL en double ».** Jeu fermé, copier `BepInEx\plugins\CastleStoryRework.Performance\CastleStoryRework.Performance.dll`
aussi directement dans `BepInEx\plugins\`. Lancer jusqu'au menu, quitter.
- Attendu : dans le journal, sous les lignes `=== Castle Story Rework`, `ATTENTION : DLL installée(s) en double :
  CastleStoryRework.Performance.dll`. BepInEx ne charge qu'une copie (message de BepInEx sur le doublon).
- Supprimer ensuite la copie en trop.

**E3. Avertissement « version du jeu ».** Jeu fermé, ouvrir le fichier `version` (sans extension) de la copie de test,
remplacer `v1.8.8` par `v1.8.7`. Lancer jusqu'au menu, quitter.
- Attendu : `ATTENTION : ces mods sont faits pour Castle Story v1.8.8.` (trois fois) et
  `Superpositions : jeu en version « v1.8.7 »…`. Les `Patch Lua OK` restent présents.
- **Remettre `v1.8.8`.**

**E4. Sauvegarde contenant des objets Csr chargée sans le mod IA** (question ouverte de `docs/PUBLICATION.md`).
1. Jeu fermé : copier le dossier `Info\Saves\test-csr…` dans `E:\CSR-test\sauvegarde-test-csr` (sécurité).
2. Déplacer le dossier `BepInEx\plugins\CastleStoryRework.SmarterBricktrons` hors du jeu (par ex. dans `E:\CSR-test\`).
3. Lancer, charger `test-csr`.
4. À noter : la partie se charge-t-elle (oui / non / plantage) ? Que deviennent l'échelle, la brouette, le portail,
   la fournaise magique (invisibles, cubes, à leur place) ? Les Bricktrons travaillent-ils ? Faire **Ctrl+F12** : le
   rapport doit fonctionner sans l'IA (repris par Diag ou Perf).
5. Quitter **sans sauvegarder**. Remettre le dossier `CastleStoryRework.SmarterBricktrons`, relancer, recharger `test-csr` : les
   objets sont-ils toujours là ?

**E5. Copie déjà patchée (`work\Castle Story`, 3 min).** Ses DLL sont déjà celles des zips. Lancer
`work\Castle Story\Castle Story.exe`, charger une partie quelconque, quitter.
- Attendu : `Patch Lua OK : … (déjà appliqué sur le disque)` pour les fichiers patchés sur le disque, aucun `ÉCHEC`,
  et toujours `Patch OK : Project.Initialize (1 …)` et `Patch OK : KnowledgeUpdater.CreateTree (1 …)` (la DLL
  firstpass y est patchée aux octets).

---

## F. Gestionnaire de mods (facultatif, 20 min)

Sur une **deuxième** copie vierge, pour ne pas toucher au dossier Steam (un gestionnaire copie `winhttp.dll` dans le
dossier du jeu).

1. `robocopy "E:\CastleStory-rework\original\Castle Story" "E:\CSR-test\gestionnaire\Castle Story" /E` (+
   `steam_appid.txt` contenant `227860`, voir A4).
2. Dans **Gale** (ou r2modman) : choisir Castle Story. À noter : le jeu est-il dans la liste ?
3. Réglages du gestionnaire : remplacer le dossier du jeu par `E:\CSR-test\gestionnaire\Castle Story` ; lancement
   direct (pas par Steam) si l'option existe.
4. Nouveau profil, installer **BepInExPack** depuis la liste en ligne, puis importer en local (menu Importer >
   mod local / « Import local mod ») les trois zips `-thunderstore` de `dist\`.
   - Attendu : les trois mods apparaissent avec leur icône, leur version et leur description ; la dépendance
     BepInExPack est reconnue.
5. Lancer depuis le gestionnaire, aller en partie, vérifier C1, C5 et C8, puis **Ctrl+F12**.
   - Attendu : rapport créé dans le dossier `BepInEx` **du profil** (l'explorateur l'ouvre), en-têtes avec des chemins
     `CastleStoryRework_SmarterBricktrons\…` ou équivalents, sans `ATTENTION`.
   - À noter : où le plan AbriBrouettes a été copié (`Info\Blueprints` de la copie `gestionnaire`).

---

## Ce qu'il faut me renvoyer

Dire simplement « c'est fait » suffit si tout est dans les dossiers ci-dessous : je lis les fichiers directement.

1. **Le dossier de rapport le plus récent** de chaque partie testée :
   - `E:\CSR-test\manuel\Castle Story\BepInEx\rapports\` (garder tous les dossiers : D1, D4, D5, E1, E4) ;
   - pour F : le dossier `rapports` du profil (chemin affiché à l'écran au Ctrl+F12).
2. Sinon, à la main : `BepInEx\LogOutput.log`, `BepInEx\LogOutput.log.1`, `Castle Story_Data\output_log.txt`,
   `BepInEx\config\fr.kiwisavage.castlestoryrework.*.cfg`, et `BepInEx\CastleStoryRework_freezes.csv` s'il existe.
3. Tes notes, numérotées comme les étapes (A4, B1, C1…D7, E1…E4, F2…F5) : OK / problème, avec **l'heure** et ce que
   tu as vu.
4. Des captures d'écran pour : C1 (vitesse), C3 (contenu du chantier), C5 (menu des structures), C7 (menu brouette),
   C8 (bouton et infobulle cristal), D1 (message à l'écran), E1 (menu des structures, fichiers coupés), E4 (partie
   chargée sans l'IA).

Après la séance, je vérifierai aussi que la copie `manuel` ne diffère de `original\Castle Story` que par BepInEx, les
mods, les réglages, les sauvegardes, `Info\Blueprints\AbriBrouettes` et éventuellement `steam_appid.txt`.

# Publication des mods

Sept paquets : **CastleStoryRework_SmarterBricktrons**, **CastleStoryRework_Logistics**, **CastleStoryRework_Arcane**,
**CastleStoryRework_Weather**, **CastleStoryRework_Performance**, **CastleStoryRework_Diagnostics** et
**CastleStoryRework_Wardrobe** (dossier `mods/Garderobe`, publié le 21/12/2026, Nexus mods/12, dans le Complete Pack
depuis 0.3.4), publiés sur Thunderstore (communauté `castle-story`), GitHub Releases et Nexus Mods
(https://www.nexusmods.com/games/castlestory).
S'y ajoutent le Complete Pack et, depuis le 19/12/2026, **CastleStoryRework_ConfigurationManager** (menu F1, copie LGPL de
BepInEx.ConfigurationManager, version 19.1.0 de l'amont, tag `configmanager-v…`) : Thunderstore et GitHub seulement,
pas de page Nexus (`NEXUS_FILE_ID_CONFIGMANAGER` vide). Le paquet Thunderstore a été **rejeté** par la modération
(« Invalid submission ») : il n'est plus une dépendance du pack depuis le pack 0.3.2 (`composition.json` :
`configmanager.dependance_pack: false`) ; le menu F1 n'est que dans le zip tout-en-un. Le job `pack` de `publier.yml`
refuse une dépendance dont le `review_status` vaut `rejected` dans la communauté castle-story (l'API par version
répond 200 même pour un paquet rejeté).
Toutes les plateformes renvoient les bugs vers un seul endroit : les issues GitHub
(modèles dans `.github/ISSUE_TEMPLATE/`). Les étiquettes `mod: <nom anglais>` (`mod: Smarter Bricktrons`, `mod: Logistics`,
`mod: Arcane`, `mod: Weather`, `mod: Performance`, `mod: Diagnostics`, `mod: Farming`, `mod: Enemies`, `mod: Rival`,
`mod: Wardrobe`, `mod: Complete Pack`) sont posées automatiquement d'après la réponse « Mod » du formulaire
(`.github/workflows/etiquettes.yml`, renommées le 20/12/2026) ; elles doivent exister dans le dépôt (Issues > Labels),
sinon `gh issue edit` échoue. Un nouveau mod demande son option dans les formulaires, sa ligne `ajouter` et son étiquette.

**Dépendances (depuis IA 0.41.0).** Logistique (échelles, brouette) et Magique (cristal bleu, fournaise, portails)
dépendent de l'IA : `[BepInDependency("fr.kiwisavage.castlestoryrework.ai")]` dans le code et
`KiwiSavage-CastleStoryRework_SmarterBricktrons-<version>` dans leur `manifest.json` (le préfixe doit être l'équipe Thunderstore,
`THUNDERSTORE_NAMESPACE`). Publier l'IA **avant** eux quand la version requise change ; `Construire-Paquets.ps1` refuse
un paquet dont la dépendance ne correspond pas à `Plugin.Version` de l'IA.

## Contenu d'un paquet (`mods/<Mod>/publication/`)

| Fichier | Rôle |
|---|---|
| `manifest.json` | Format Thunderstore : `name` (`[A-Za-z0-9_]`), `version_number` (= `Plugin.Version`), `description` (250 caractères au plus), `website_url`, `dependencies`. |
| `README.md` | Anglais puis français : fonctions, installation, réglages, compatibilité, signaler un bug. |
| `CHANGELOG.md` | Court, pour les joueurs. Le journal technique reste `docs/CHANGELOG.md`. |
| `icon.png` | 256×256, généré par `python outils\Generer-Icones.py`. |

La DLL `CastleStoryRework.<Mod>.dll` est ajoutée à la construction (`outils\Construire-Paquets.ps1`, ci-dessous).

## Construire les paquets

```powershell
powershell -ExecutionPolicy Bypass -File outils\Construire-Paquets.ps1            # les six mods
powershell -ExecutionPolicy Bypass -File outils\Construire-Paquets.ps1 -Mod AI -SansCompiler
powershell -ExecutionPolicy Bypass -File outils\Construire-Paquets.ps1 -Mod Logistique,Magique   # compile l'IA d'abord
```

Le script compile en Release, lit `Plugin.Version` et refuse de construire si le manifest ou la première entrée du
`CHANGELOG.md` n'ont pas cette version, si la description dépasse 250 caractères, si l'icône n'est pas en 256×256 ou si
un fichier inattendu se trouve dans `publication/`. Il ne publie rien. Résultat dans `dist/` (ignoré par git) :

| Fichier | Pour |
|---|---|
| `CastleStoryRework_<Mod>-<v>-thunderstore.zip` | Thunderstore (manifest, README, CHANGELOG, icon à la racine, DLL dans `plugins/`). |
| `CastleStoryRework_<Mod>-<v>-manuel.zip` | GitHub Releases et Nexus : `BepInEx/plugins/CastleStoryRework.<Mod>/…`, à extraire dans le dossier du jeu. |
| `<Mod>/notes-de-version.md` | Texte de la release GitHub (entrée du CHANGELOG). |
| `<Mod>/nexus-description.txt` | Description de la page Nexus (README converti en BBCode). |
| `SHA256SUMS.txt` | Empreintes de tous les zips, à joindre à la release. |

## Mettre en ligne

**Première fois (à la main, une seule fois par mod)**
1. Dépôt GitHub public créé et poussé.
2. Thunderstore : se connecter, créer l'équipe (= `namespace` du paquet), envoyer le zip `-thunderstore` par
   https://thunderstore.io/package/create/ (communauté Castle Story, catégorie `mods`). Puis, pour l'automatisation :
   Settings > Teams > <équipe> > Service Accounts > jeton.
3. Nexus Mods : créer la page du mod sur https://www.nexusmods.com/games/castlestory, coller
   `nexus-description.txt`, mettre le lien « Bugs » vers les issues GitHub, envoyer le zip `-manuel`. Relever
   l'identifiant du fichier (onglet Files > « Advanced », ou menu d'édition de Manage Files). Clé d'API :
   https://www.nexusmods.com/settings/api-keys.

**Ensuite, à chaque sortie : la release GitHub déclenche tout** (`.github/workflows/publier.yml`)
1. `Construire-Paquets.ps1 -Mod <Mod>`.
2. Créer la release **sur le tag déjà posé dans `main`** à la fusion de la version (`smarter-v<version>`,
   `logistics-v<version>`, `arcane-v<version>`, `weather-v<version>`, `performance-v<version>` ou `diagnostics-v<version>` ;
   `ia-`, `logistique-`, `magique-`, `meteo-`, `perf-`, `diag-` avant le renommage anglais, voir « Branches et versions »
   dans `CLAUDE.md`), avec le texte de `notes-de-version.md` et, en pièces jointes, les deux zips et `SHA256SUMS.txt`
   (page Releases de GitHub, ou `gh release create smarter-v0.42.0 --verify-tag dist\CastleStoryRework_SmarterBricktrons-0.42.0-*.zip dist\SHA256SUMS.txt --notes-file dist\AI\notes-de-version.md --discussion-category Announcements`).
   L'option `--discussion-category` ouvre une discussion d'annonce par release, où les joueurs peuvent réagir.
   Construire les zips depuis `main` à ce tag (`git switch --detach smarter-v0.42.0`), pas depuis `development`.
3. À la publication de la release, le workflow vérifie les empreintes et la version du manifest, publie le zip
   Thunderstore avec `tcli publish --file`, puis ajoute le zip manuel comme nouvelle version du fichier Nexus avec
   l'action officielle `Nexus-Mods/upload-action` (l'ancienne version est archivée). Une « pre-release » ne déclenche
   rien ; on peut relancer à la main (Actions > Publier > Run workflow, avec le tag et la plateforme). Thunderstore et
   Nexus sont deux jobs séparés : si l'un échoue, « Re-run failed jobs » ne relance que lui.
4. **Complete Pack** : quand des mods du pack changent, le pack change dans le même cycle (la CI l'exige). Construire
   aussi `Construire-Paquets.ps1 -Mod Pack`, puis créer sa release **en brouillon**, en même temps que celles des mods :
   `gh release create pack-v<v> --draft --verify-tag dist\CastleStoryRework_CompletePack-<v>-*.zip <SHA256SUMS du pack> --notes-file dist\Pack\notes-de-version.md` (sans `--discussion-category` : GitHub refuse une discussion sur un brouillon ; celle de la release du pack ne s'ouvre pas).
   Après chaque mod publié sur Thunderstore, le job « pack » de `publier.yml` vérifie les dépendances du manifest du
   pack (sur `main`) par l'API Thunderstore ; quand elles sont toutes en ligne, il publie le brouillon et lance la
   publication du pack (Thunderstore et Nexus). Rien à faire de plus : l'ordre des mods n'a pas d'importance.
   Mods publiés à quelques secondes d'intervalle : GitHub annule une partie des jobs « pack » en attente (groupe de
   concurrence), mais celui qui tourne attend la fin de l'étape Thunderstore de toutes les autres publications en cours
   avant de décider (corrigé après le pack 0.3.5, publié à la main le 21/12/2026). Si le pack reste malgré tout en
   brouillon : `gh release edit pack-v<v> --draft=false`, puis `gh workflow run publier.yml --ref main -f tag=pack-v<v> -f plateformes=les-deux`.
   À savoir : les jobs « pack » annulés par le groupe de concurrence apparaissent en gris (« cancelled ») sans être une
   erreur ; un job vert peut finir sur l'avis « reste en brouillon » (un mod du pack pas encore publié) : vérifier
   l'état du brouillon (`gh release view pack-v<v> --json isDraft`), pas la couleur de l'exécution. Un job rouge
   « publiées mais toujours absentes de Thunderstore » est un retard d'indexation : relancer ce job (Re-run) plus tard.

Réglages du dépôt GitHub (Settings > Secrets and variables > Actions). Une plateforme dont la variable est vide est
sautée ; si la variable est remplie mais le secret absent, le job échoue avec un message clair :

| Nom | Type | Valeur |
|---|---|---|
| `THUNDERSTORE_TOKEN` | secret | jeton du compte de service Thunderstore |
| `NEXUSMODS_API_KEY` | secret | clé d'API Nexus |
| `THUNDERSTORE_NAMESPACE` | variable | nom de l'équipe Thunderstore (vide = étape Thunderstore sautée) |
| `NEXUS_FILE_ID_AI`, `_LOGISTIQUE`, `_MAGIQUE`, `_METEO`, `_PERF`, `_DIAG`, `_GARDEROBE`, `_PACK`, `_CONFIGMANAGER` | variables | identifiant du fichier Nexus de chaque mod (vide = étape Nexus sautée ; `_CONFIGMANAGER` reste vide : pas de page Nexus) ; Complete Pack : page mods/11, fichier API 8641869 (zip tout-en-un). Relever le « File ID » API (Files > menu du fichier > Advanced), pas le file_id des liens publics |

Les jetons ne vont jamais dans le dépôt ni dans un fichier local suivi par git.

À vérifier au premier passage : les noms des entrées de l'action Nexus (encore en bêta, renommées entre deux versions :
lire son README au tag `v1.0.0-beta.11`, épinglé par commit ; une entrée mal nommée ne donne qu'un avertissement
« Unexpected input » dans le job), la commande `tcli publish --help` (tcli 0.2.4 épinglé ; la doc date de 2023) et la
catégorie `mods`. Reconstruire toujours zips et `SHA256SUMS.txt` ensemble : PowerShell 5.1 et 7 ne compressent pas
à l'identique.

## Première publication de Wardrobe (0.1.2), faite le 21/12/2026

Page Nexus n° 12 (https://www.nexusmods.com/castlestory/mods/12), fichier API 8655105. La page du Complete Pack n'a
pas de prérequis Nexus (son zip tout-en-un contient tous les mods) : seuls sa description et son résumé citent Wardrobe.


Paquet `CastleStoryRework_Wardrobe`, DLL `CastleStoryRework.Wardrobe.dll`, tag `wardrobe-v0.1.2`, dépendance
`KiwiSavage-CastleStoryRework_SmarterBricktrons-0.43.1`. L'outillage le connaît déjà (`versions_mods.py`,
`Construire-Paquets.ps1`, `publier.yml` : `wardrobe-v*` → `Garderobe`, étiquette `mod: Wardrobe`). Brouillon de la page
Nexus (champs, résumé, prérequis) : `prive/nexus-wardrobe.md` (local, hors dépôt). Chaque étape en ligne demande
l'accord explicite de l'utilisateur.

- [x] Testé en jeu (checklist de sortie ci-dessous) et fusionné dans `main` ; tag `wardrobe-v0.1.2` posé par « Tags des
      versions » (`composition.json` : `publie: true` depuis le 20/12/2026).
- [x] Smarter Bricktrons **0.43.1** en ligne sur Thunderstore **avant** Wardrobe (sinon la dépendance du manifest ne se
      résout pas et le job « pack » attend).
- [x] Zips construits depuis `main` au tag : `git switch --detach wardrobe-v0.1.2`, puis
      `outils\Construire-Paquets.ps1 -Mod Garderobe` (les zips de `dist\` construits sur `development` ne valent pas).
- [x] Nexus, **à la main** (l'action Nexus ne crée pas de page) : créer la page « Castle Story Rework - Wardrobe »,
      coller `dist\Garderobe\nexus-description.txt`, prérequis Smarter Bricktrons (mods/5) et BepInEx, lien « Bugs »
      vers les issues GitHub, envoyer `dist\CastleStoryRework_Wardrobe-0.1.2-manuel.zip`.
- [x] Variable du dépôt `NEXUS_FILE_ID_GARDEROBE` = « File ID » API du fichier envoyé (variable, pas secret). Tant qu'elle
      est vide, `publier.yml` saute l'étape Nexus de Wardrobe ; la remplir **après** l'envoi manuel, pour que la release
      ne renvoie pas le même fichier.
- [x] `outils\Construire-Paquets.ps1` : ajouter `Wardrobe = <n>` à `$PagesNexus` (numéro de la page Nexus), puis
      reconstruire : sans cela, les descriptions Nexus renvoient vers la page Thunderstore de Wardrobe (avertissement).
- [x] Thunderstore : rien à faire à la main (équipe `KiwiSavage` déjà créée) ; la release envoie le zip `-thunderstore`.
- [x] Release : `gh release create wardrobe-v0.1.2 --verify-tag dist\CastleStoryRework_Wardrobe-0.1.2-*.zip dist\SHA256SUMS.txt --notes-file dist\Garderobe\notes-de-version.md --discussion-category Announcements`.
- [x] Complete Pack **0.3.4** : release **en brouillon** avec ses zips (voir « Mettre en ligne », point 4) ; le job
      « pack » la publie dès que Wardrobe 0.1.2 (et les autres versions du cycle) sont sur Thunderstore. Recoller la
      description Nexus du pack (mods/11), qui cite maintenant Wardrobe.
- [x] Profil Nexus : `prive/nexus-profil.md` (ligne Wardrobe, `NN` à remplacer par le numéro de la page), remis en ligne.
- [x] Wiki : `Mod-Garderobe` / `FR-Mod-Garderobe` et la feuille de route passent de « bientôt disponible » à « publié »
      (avec les liens Thunderstore et Nexus) ; README racine : retirer Wardrobe de la phrase « pas encore en ligne » ;
      README du Complete Pack : déjà à jour.

## Wiki GitHub
- Pages dans `wiki/` (anglais + français), recopiées dans le wiki par `.github/workflows/wiki.yml` quand `main` change ;
  aucune modification dans le navigateur.
- À chaque publication : `python outils\Generer-Wiki.py` (pages de réglages à la nouvelle version) et relecture de la
  page du mod et de la feuille de route (`Roadmap.md`, `FR-Feuille-de-route.md`).
- Le dépôt du wiki n'existe qu'après la création d'une première page dans l'interface web de GitHub (une seule fois).

## Suivi intégré aux plugins (`mods/Commun/Rapport.cs`)
- Ligne d'en-tête dans `BepInEx\LogOutput.log` : mod, version, version du jeu, BepInEx, DLL CSR installées
  (avertissement si une DLL est en double ou si le jeu n'est pas en v1.8.8).
- **Ctrl+F12** : dossier `BepInEx\rapports\<date>` (rapport.txt + journaux + réglages), à joindre au ticket.

## Checklist de sortie (tenue par le chef de projet)

Pour chaque mod publié :
- [ ] Testé en jeu par l'utilisateur sur une copie **non patchée** du jeu (aucun ancien patch sur disque) avec seulement
      BepInEx et les DLL du paquet : le journal contient les `Patch OK` / `Patch Lua OK`, aucun `ÉCHEC`.
- [ ] `Plugin.Version` incrémentée ; même version en tête de `mods/<Mod>/publication/CHANGELOG.md` et dans
      `manifest.json` ; entrée détaillée dans `docs/CHANGELOG.md`.
- [ ] README à jour (fonctions, touches, compatibilité, conflits connus).
- [ ] Relecture du `code-reviewer` faite, constats bloquants corrigés.
- [ ] Ctrl+F12 testé : dossier créé, `rapport.txt` complet.
- [ ] Chaîne BepInExPack à jour (`BepInEx-BepInExPack-5.4.2305`, dernière version d'après l'API Thunderstore le
      2026-12-12 : https://thunderstore.io/api/experimental/package/BepInEx/BepInExPack/).
- [ ] Adresse du dépôt GitHub confirmée dans `website_url` et les README (aujourd'hui supposée
      `https://github.com/KiwiSavage/CastleStoryRework`).
- [ ] Version fusionnée dans `main` par pull request, tag `<préfixe>-v<version>` posé par « Tags des versions ».
- [ ] Vérifications GitHub (« Vérifications », `python outils\Verifier-Depot.py` en local) au vert sur le commit publié.
- [ ] Paquet construit par `Construire-Paquets.ps1` sans erreur (il refuse tout fichier autre que nos DLL, `.md`,
      `.json` et `.png`).
- [ ] Import local dans r2modman ou Gale : le jeu démarre avec le mod.
- [ ] Profil Nexus (https://www.nexusmods.com/profile/CheckBabyMan) à jour : `prive/nexus-profil.md` (local, hors dépôt) suit la liste,
      le rôle et l'état des mods ; s'il diffère du profil en ligne, l'agent principal le remet en ligne avec la
      publication (Settings → Profile → About Me → Edit), dans le même accord.
- [ ] **Première publication après le renommage anglais (19/12/2026) seulement**, chacun avec l'accord de
      l'utilisateur : marquer les anciens paquets Thunderstore (`CastleStoryRework_AI`, `_Logistique`, `_Magique`,
      `_Perf`, `_Diag`, `_Meteo`) comme dépréciés, avec un lien vers le nouveau paquet dans leur description ;
      retitrer les pages Nexus 5 à 11 aux noms anglais (Smarter Bricktrons, Logistics, Arcane, Performance,
      Diagnostics, Weather, Complete Pack), en gardant « formerly … » dans la description.
      Fait le 19/12/2026 : les six anciens paquets Thunderstore sont dépréciés (Thunderstore ne permet pas de les
      supprimer soi-même : demande aux modérateurs si besoin) ; les anciens fichiers des pages Nexus 5 à 11 étaient
      déjà archivés par l'envoi automatique. Titres, résumés et descriptions des pages Nexus 5 à 11 remplacés le
      même jour par les noms anglais et les `nexus-description.txt` (le pack garde son résumé Nexus, qui parle du
      zip tout-en-un).
- [ ] **Accord explicite de l'utilisateur** avant chaque mise en ligne (Thunderstore, GitHub Release, Nexus) et
      avant chaque `git push`.

## Questions ouvertes
- Menu F1 : tranché le 19/12/2026 (« oui lance les deux corrections ») : notre copie est publiée comme paquet
  `CastleStoryRework_ConfigurationManager`, dépendance du Complete Pack. Paquet rejeté par la modération Thunderstore
  (« Invalid submission ») : retiré des dépendances au pack 0.3.2 ; demander la raison aux modérateurs (Discord) pour
  le remettre (voir `docs/DECISIONS.md`).
- Thunderstore Mod Manager : BepInExPack 5.4.2305 vise `UnityEngine.CoreModule.dll` (absent sous Unity 5.6) ; le patcher
  de Smarter Bricktrons (`mods/AI/Amorce`, 0.43.0) le corrige au premier lancement et fournit `SteamAppId`. Le numéro Steam
  par variable d'environnement reste à confirmer en jeu.
- Sauvegardes : comportement d'une partie contenant des objets `Csr*` (échelles, brouettes, cristaux, portails) chargée
  sans Logistique ou sans Magique (IA seule) — à tester, puis à préciser dans les README.

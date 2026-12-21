# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Projet

Reprise non officielle de **Castle Story v1.8.8** (Unity 5.6 / Mono, jeu abandonné) : plugins BepInEx 5 + Harmony
qui corrigent l'IA des Bricktrons et les performances et ajoutent du contenu ; les fichiers du jeu (Lua, CSV) sont
modifiés en mémoire, jamais sur le disque.
Tout est rédigé en français (code, commentaires, clés de configuration, journaux, messages de commit) : garder cette langue.
L'utilisateur teste en jeu et rapporte ce qu'il voit ; les entrées du changelog citent ces retours. Les mods publiés se
testent depuis Thunderstore (r2modman) ; les mods non publiés et les versions d'essai, dans `work/Castle Story`.

## Dossiers et règles absolues

- `original/Castle Story` : copie de référence v1.8.8. **Ne jamais modifier.**
- `work/Castle Story` : copie de travail (BepInEx installé) : source des DLL du jeu pour compiler, et lieu d'essai des
  mods non publiés (les `build.bat` y installent les plugins).
- `notes/decompiled/` : code décompilé du jeu (`brix-core`, `firstpass`, `ns`, `types`…) — la référence pour comprendre
  les classes à patcher (`Brix.Game.AI`, `BuildGoal`, `Project`, `SearchPathRequest`, `Knowledge`…). `notes/map/*.tsv` :
  carte des méthodes et tailles IL par assemblage.
- `prive/` (ignoré par git) : notes de communication qui ne doivent pas être publiques (`COMMUNICATION.md`,
  `nexus-profil.md`, `steam.md`, `DECISIONS-communication.md`), copie de secours dans `Documents\CastleStoryRework`.
- `.gitignore` exclut volontairement DLL, EXE, assets, `decompiled/`, `original/`, `work/`, `dist/` : le dépôt ne doit
  contenir **aucun fichier du jeu ni code décompilé** (propriété de Sauropod Studio).
- Ne jamais pointer un script vers le dossier Steam (`steamapps\common`) : les scripts le refusent.

## Compilation et installation

Prérequis : SDK .NET 8. Les plugins ciblent `net35` (profil Unity 5.6) via `Microsoft.NETFramework.ReferenceAssemblies`,
et référencent les DLL du jeu et de BepInEx depuis `$(GameDir)` (par défaut `..\..\work\Castle Story\`).
Tout ce qui est commun aux plugins est dans `mods/Directory.Build.props` (propriétés, `GameDir`) et
`mods/Directory.Build.targets` (`Commun/*.cs`, superpositions incorporées, références du jeu, de BepInEx, de Harmony et,
avec `<CsrDependIA>true</CsrDependIA>`, de l'IA) : un csproj ne garde que son nom et ses particularités (Amorce de
l'IA, `Essai` de Logistique). `mods/ConfigManager/src` a son propre `Directory.Build.props` et n'en hérite pas.

```powershell
# Un plugin (compile puis copie la DLL dans work\Castle Story\BepInEx\plugins) :
mods\AI\build.bat            # chaque mods\<Mod>\build.bat appelle outils\Compiler-Mod.ps1 -Mod <Mod> -Installer (ConfigManager : le sien)
# Sans pause, pour un usage non interactif (-Installer pour copier dans work\, -Essai pour Logistique) :
powershell -ExecutionPolicy Bypass -File outils\Compiler-Mod.ps1 -Mod Logistique -Installer -Essai
# Compiler seul, sans installer (ou tous les plugins : CastleStoryRework.sln) :
dotnet build mods\AI\CastleStoryRework.AI.csproj -c Release -nologo
# Vers une autre copie du jeu :
dotnet build mods\AI\CastleStoryRework.AI.csproj -c Release -p:GameDir="D:\Jeux\Castle Story\"
```

Les `build.bat` se terminent par `pause` : pour un usage non interactif, appeler `outils\Compiler-Mod.ps1` (compile l'IA
d'abord pour les mods de contenu, copie `bin\Release\CastleStoryRework.<Ident>.dll` au nom anglais, voir « Noms publics »,
et le patcher de l'IA, retire l'ancienne DLL au nom français). Le jeu doit être fermé pour remplacer une DLL.

Pas de tests automatisés du jeu : la validation se fait en jeu. Seule vérification automatique, sans le jeu :
`python outils\Verifier-Depot.py` (aucun fichier du jeu suivi, versions Plugin.cs = manifest = CHANGELOG de publication,
manifests et icônes, forme des `remplacements.txt`, syntaxe Python/JSON), relancée avec YAML et PowerShell par
`.github/workflows/verifications.yml` à chaque push. Le journal BepInEx
(`work\Castle Story\BepInEx\LogOutput.log`) contient les lignes `Patch OK : …` de chaque patch Harmony appliqué et les
diagnostics des plugins ; les réglages sont dans `work\Castle Story\BepInEx\config\fr.kiwisavage.castlestoryrework.<mod>.cfg`
(F1 en jeu via ConfigurationManager).

## Architecture

### Noms publics (renommage du 18/12/2026)
Dossier → nom anglais (paquet `CastleStoryRework_<Ident>`, DLL `CastleStoryRework.<Ident>.dll`) : AI → Smarter Bricktrons
(`SmarterBricktrons`), Logistique → Logistics, Magique → Arcane, Meteo → Weather, Perf → Performance, Diag → Diagnostics,
Agriculture → Farming, Ennemis → Enemies, Rival → Rival, Garderobe → Wardrobe, Pack → Complete Pack (`CompletePack`).
Source unique : `outils/versions_mods.py` (`NOM_ANGLAIS`, `IDENT`, `PREFIXE_TAG`, `ANCIEN_PREFIXE_TAG`, `RENOMMAGE`).
Dossiers, namespaces, csproj, GUID (réglages), clés `Csr…` (sauvegardes) et noms des pages du wiki gardent leur nom français.
Dans ce fichier, « l'IA » désigne le plugin du dossier `mods/AI` (Smarter Bricktrons).

### Plugins (`mods/`)
- **AI** (`fr.kiwisavage.castlestoryrework.ai`) : le gros du travail. `Plugin.cs` déclare tous les `ConfigEntry` dans `Awake()`
  (sections françaises, description détaillée avec la valeur « jeu d'origine », 0/-1 = désactivé), puis applique les
  patchs Harmony à la main (`h.Patch(AccessTools.Method(...), prefix/postfix: new HarmonyMethod(typeof(X).GetMethod("…")))`),
  chacun dans son `try` avec une ligne `Patch OK`. Chaque fonctionnalité vit dans sa propre classe statique
  (`Rangement`, `Trajets`, `Bloques`, `Demolition`…) exposant des méthodes publiques `XxxPrefix`/`XxxPostfix`
  et, si besoin, un `Tick()` appelé depuis `Update()` du plugin.
  - Depuis 0.41.0, l'IA seule laisse le contenu du jeu d'origine : elle fournit les **points d'extension** des plugins
    de contenu : `Fabrique` (outils de clonage d'assets, `BoisRepris`, `PreparerBois`, `Tick`), `LiensChemin` (sources de
    liens de chemin `SourceLiens`, triées par `Ordre`), `Icones.Enregistrer/Get`, `Portage.MainsVides` /
    `AjouterObjetTenu`, `Minage.Bruts`, `Superpositions.Enregistrer(assemblage, mod, ordre)` / `Superpositions.Sauter`,
    `Migration.Reprendre` (reprise unique des réglages depuis l'ancien fichier de réglages de l'IA, d'avant 0.41.0).
  - Patcher BepInEx `CastleStoryRework.SmarterBricktrons.Patcher.dll` (`mods/AI/Amorce/`, projet à part compilé avec
    l'IA, livré dans `patchers/`) : corrige le point d'entrée de `BepInEx.cfg` écrit par BepInExPack pour Unity récent
    (`UnityEngine.CoreModule.dll` → `UnityEngine.dll`) et fournit `SteamAppId=227860` au jeu lancé hors de Steam.
  - Pont C# → Lua : enregistrement de fonctions/globales MoonSharp (ex. `ProjectLabels` ajoute `Project.CsrSummary`).
  - Le numéro `Version` de `Plugin.cs` est incrémenté **une fois par cycle** (voir « Branches et versions ») et repris
    dans `docs/CHANGELOG.md`.
- **Logistique** (`fr.kiwisavage.castlestoryrework.logistique`) et **Magique** (`fr.kiwisavage.castlestoryrework.magique`) : plugins de
  contenu qui **dépendent de l'IA** (`[BepInDependency]`, référence à `mods\AI\bin\Release\CastleStoryRework.SmarterBricktrons.dll` ;
  l'IA ne les référence jamais). Logistique : échelles (`Echelle`, `EchelleChemin`), brouette (`Brouette`,
  `BrouetteNet`). Magique : cristal bleu (`Cristaux`, `CristauxLueur`, `PaletteBleue`, `PaletteCristaux`), fournaise
  magique, cristal purifié (`PortagePurifie`), portails (`Portail`), `Capacites`. Sans Magique, aucune trace du cristal bleu.
  - Logistique : le pont-levis, la herse, les rails et les wagons (non testés en jeu) ne sont compilés qu'avec
    `-p:Essai=true` (constante `CSR_ESSAI`, utilisée par `build.bat`) ; la compilation par défaut est celle des paquets,
    et `Construire-Paquets.ps1` refuse une DLL d'essai.
  - Nouveau contenu : créé **à l'exécution** en clonant des assets/plans existants dans les fabriques du jeu
    (`Factory.AddAsset<CloneTemplate>`, `FactoryRegistrator`), préfixés `Csr` (ex. `Blueprints.CsrEchelle`). Les
    identifiants réseau dérivent du nom : multijoueur possible si tous les joueurs ont les mêmes plugins ; certaines
    fonctions sont « hôte seulement ».
- **Meteo** (`fr.kiwisavage.castlestoryrework.meteo`) : plugin **autonome** (ne dépend pas de l'IA). Pluie, orage, neige,
  brouillard : machine à états (`Meteo`), rendu par « dernière valeur écrite » de la lumière et de la brume du jeu
  (`MeteoRendu`), sons générés (`MeteoSon`), ralentissement et lanternes (`MeteoEffets` : vitesses écrites dans
  `Movement.Walking/Running` de chaque personnage, valeurs d'origine remises pendant la sauvegarde
  `GetJsonGameState` et les recalculs `OnJobChange` / `set_CharacterLevel` ; le jeu ne lit pas les accesseurs de
  `Locomotion4`), état diffusé par l'hôte (`MeteoNet`, n° 9432) aux seuls invités qui s'annoncent (n° 9436), bandeau
  (`MeteoBandeau`). Fiche : `docs/design/meteo.md`.
- **Messages réseau des plugins** (numéros UNet, à ne pas réutiliser) : 9431 brouette, 9432/9436 Météo, 9433
  agriculture, 9434 ennemis, 9435 Rival, 9437 pont-levis, 9438/9439 brouette (annonce, ordres), 9440 agriculture (annonce de l'invité),
  9441 Garde-robe (apparences, réservé), 9442/9443 Garde-robe (annonce de l'invité, points envoyés par l'hôte). Un invité sans le
  plugin jette le reste du paquet sur un numéro inconnu : n'envoyer qu'aux connexions annoncées.
- **Perf** : mémoire et GC (réserve Lua, GameAnalytics coupé, miniature de sauvegarde).
- **Diag** : diagnostic de freezes, temps Lua, recensement des types (touches F8/F10/F11/F12). **Outil de dépannage**
  (décision du 13/12/2026) : présenté « à n'installer que si on vous le demande », republié seulement quand ses
  propres fichiers changent (un changement de `mods/Commun/` seul ne l'oblige pas : avertissement de `Verifier-Depot.py`).
- **ConfigManager** : copie de BepInEx.ConfigurationManager (LGPL), avec noms français (`NomsFrancais.cs`, `Translations/fr`).
  Publié seul sur Thunderstore (`CastleStoryRework_ConfigurationManager`, rejeté par la modération : plus une dépendance
  du pack depuis 0.3.2, `composition.json` → `dependance_pack`) : pas de `Plugin.cs`, version
  dans `publication/manifest.json` (celle de l'amont, 19.1.0), tag `configmanager-v…`, pas de page Nexus.

### Fichiers Lua/Livre du jeu
- Ils sont en **Latin-1 avec fins de ligne CRLF** : lire/écrire en Latin-1 (`GetEncoding(28591)` en PowerShell,
  `decode('latin-1')` en Python), jamais en UTF-8. Le code Lua ajouté porte le commentaire `-- [CastleStoryRework]`.
- Les anciens patchs sur disque (`patches\Appliquer-Patchs.ps1` et scripts Python, retirés du dépôt le 20/12/2026,
  dans l'historique git) sont remplacés par les superpositions en mémoire ; l'IA reconnaît encore une copie déjà patchée.

### Outils (`notes/tools/`)
Lecteur de métadonnées .NET minimal en Python, utilisé pour trouver les offsets IL :
`dotnet_map.py <dll> [out.tsv]` (types/méthodes/taille IL), `il_find.py <dll> <Type> <Méthode>` (corps IL),
`find_calls.py <dll> <nom>…` (qui appelle une méthode).

## Équipe d'agents (`.claude/agents/`)

Enchaînement par défaut d'une nouvelle fonctionnalité (c'est l'agent principal qui appelle chaque agent) :
0. **chef-de-projet** : découpe la demande, donne l'ordre des tâches, tient le projet GitHub « Castle Story Rework – Roadmap », les milestones et les issues (par `gh`, que lance l'agent
   principal ; `docs/ROADMAP.md` n'en est que le résumé, `docs/DECISIONS.md` l'historique des décisions) et refait le point à la fin du cycle.
1. **game-designer** (et **character-designer** s'il y a un personnage) : fiche dans `docs/design/`, avec des critères d'acceptation.
2. **developpeur** : implémentation, compilation, version et changelog.
3. **code-reviewer** (lecture seule) : relecture ; les corrections repassent par le développeur.
4. **game-tester** : protocole de test ; l'utilisateur joue ; le tester analyse ensuite les journaux BepInEx.

Pour un petit correctif : developpeur puis code-reviewer.
Pour une recherche de fichiers, la lecture d'un journal, un résumé de code ou une petite modification simple :
**fast-helper** (modèle Haiku, rapide et peu coûteux).

## Branches et versions
- `main` (branche par défaut, protégée) ne reçoit que des versions **validées en jeu**, par une pull request depuis
  `development`, fusionnée en merge commit avec l'accord de l'utilisateur. On travaille et on commite sur `development`,
  jamais sur `main` ; `development` n'est jamais supprimée.
- **Une version par cycle** : la première modification d'un mod depuis `main` incrémente sa `Version` et ouvre une entrée
  en haut de `docs/CHANGELOG.md` (`## <Mod> <version> — titre`) et de `publication/CHANGELOG.md` ; les modifications
  suivantes du cycle complètent ces entrées sans changer le numéro (`git diff origin/main --stat -- mods/<Mod>` dit si le
  mod a déjà changé). Modifier un fichier de `mods/Commun/` compte pour les six mods, sauf Diag (facultatif) ; en ajouter un nouveau ne donne qu'un avertissement.
  Les fichiers de compilation (`*.csproj`, `build.bat`, `mods/Directory.Build.*`) ne comptent pas (décision du
  20/12/2026), sauf s'ils changent ce qui est compilé (sources, ressources incorporées, constantes) : la DLL change
  alors, et le mod demande une version. Pour s'en assurer, comparer les SHA-256 des DLL avant et après.
- À la fusion, `.github/workflows/tags.yml` pose le tag `<préfixe>-v<version>` (`smarter-`, `logistics-`, `arcane-`, `weather-`,
  `performance-`, `diagnostics-`… ; `ia-`, `logistique-`… pour les versions d'avant le renommage) de chaque nouvelle version (`outils/Taguer-Versions.py`) ; une release se crée ensuite sur ce tag. Si le
  commit de fusion modifie `.github/workflows/`, GitHub refuse ce tag au jeton du workflow : le poser depuis le poste
  (`git fetch origin --tags` puis `python outils\Taguer-Versions.py --ref origin/main --pousser`).
- `VERSIONS.md` (versions, historique, liens « comparer » entre tags) et les badges en tête du README sont générés par
  `python outils\Generer-Versions.py`, à relancer après chaque changement de version ou de CHANGELOG.
- `python outils\Verifier-Depot.py --base origin/main` contrôle tout cela (la CI le lance sur chaque pull request).

## Publication
- Sept paquets (Smarter Bricktrons, Logistics, Arcane, Weather, Performance, Diagnostics, Wardrobe), plus le Complete Pack et le
  Configuration Manager (GitHub ; paquet Thunderstore rejeté), pour Thunderstore, GitHub Releases et Nexus Mods ; checklist et questions ouvertes dans
  `docs/PUBLICATION.md`. Aucune mise en ligne ni `git push` sans l'accord explicite de l'utilisateur.
- `mods/<Mod>/publication/` : `manifest.json` (Thunderstore), `README.md` anglais puis français, `CHANGELOG.md` court pour
  les joueurs (même version que `Plugin.Version`), `icon.png` (`python outils\Generer-Icones.py`).
- `outils\Construire-Paquets.ps1 [-Mod AI|Perf|Diag|Logistique|Magique|Meteo|ConfigManager|Pack] [-SansCompiler]` : vérifications et zips dans `dist\` (ne publie rien).
  Une release GitHub au tag `smarter-v<v>`/`logistics-v<v>`/`arcane-v<v>`/`weather-v<v>`/`performance-v<v>`/`diagnostics-v<v>` avec ces zips déclenche `.github/workflows/publier.yml`
  (Thunderstore par tcli, Nexus par `Nexus-Mods/upload-action`) : pas de compilation en CI, faute de DLL du jeu.
  La release du Complete Pack (`pack-v<v>`) se crée **en brouillon** avec ses zips : le job `pack` de `publier.yml` la
  publie tout seul dès que toutes ses dépendances sont en ligne sur Thunderstore (voir `docs/PUBLICATION.md`).
- `mods/Commun/*.cs` est compilé dans chaque plugin : ligne d'en-tête dans le journal et rapport de bug Ctrl+F12
  (`BepInEx\rapports\<date>`), pris en charge par le premier plugin CSR chargé (marqueur dans l'AppDomain).
- Les modifications des fichiers du jeu sont appliquées en mémoire par le moteur de l'IA (`Superpositions.cs`) : chaque
  plugin a son `Superpositions/remplacements.txt` (+ `fichiers/` ajoutés), incorporé à sa DLL et enregistré par
  `Superpositions.Enregistrer` ; ordre IA → Logistique → Magique, directives `@DEJA` / `@TOUS`. Fichier source tenu à la
  main, vérifié par `python outils\Generer-Superpositions.py` (quatre combinaisons, comparaison avec `work/`).

## Documentation
- `README.md` (page d'accueil du dépôt, en anglais) et `README.fr.md` (en français) : même contenu, à modifier ensemble ;
  leurs badges de version sont réécrits par `outils\Generer-Versions.py`.
- `docs/CHANGELOG.md` : journal détaillé par version de plugin (le plus récent en haut) — à compléter à chaque changement.
  `docs/changelog/<mod>.md` (un journal par mod, affiché sur le dépôt) en est extrait par `outils\Generer-Versions.py` :
  ne jamais le modifier à la main, relancer le script après chaque entrée.
- `wiki/` : pages du wiki GitHub, en anglais et en français (première ligne = lien vers la page dans l'autre langue,
  pages françaises préfixées `FR-`), relues par PR comme le reste et recopiées dans le wiki par
  `.github/workflows/wiki.yml` à chaque arrivée sur `main` (ne jamais modifier le wiki dans le navigateur ; repli :
  `python outils\Generer-Wiki.py --publier`, action publique). Les pages `Settings-<Mod>` / `FR-Reglages-<Mod>` sont
  générées depuis les `Config.Bind` de `Plugin.cs` par `python outils\Generer-Wiki.py` (descriptions anglaises dans
  `wiki/sources/reglages-en.json`) : relancer après tout changement de réglage ou de version. Revoir la page du mod et
  `Roadmap` / `FR-Feuille-de-route` quand une fonction visible des joueurs change. `Verifier-Depot.py` contrôle les
  pages générées, les liens `[[…|Page]]` et les paires de langues.
- `notes/CHANGELOG.md` : historique des premiers patchs (octets, Lua) ; `notes/analyse-perf.md`, `notes/inventaire.md`.

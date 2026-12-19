# Journal détaillé : Farming

Page générée par `python outils/Generer-Versions.py` à partir de [docs/CHANGELOG.md](../CHANGELOG.md) (toutes les
entrées dont le titre nomme Farming) : ne pas la modifier à la main. Version actuelle : **0.1.1**.
Résumé pour les joueurs : [CHANGELOG de publication](../../mods/Agriculture/publication/CHANGELOG.md) ; versions et
liens « comparer » : [VERSIONS.md](../../VERSIONS.md#farming).

## Farming 0.1.1 — renommage anglais (anciennement Agriculture, non publié)

Demande de l'utilisateur du 18/12 (« lance le cycle du renommage des mods ») : les mods prennent des noms anglais publics. Rien ne change en jeu ; réglages (GUID BepInEx inchangé) et sauvegardes (clés `Csr…` inchangées) sont gardés.

- **Nom** : paquet `CastleStoryRework_Farming` (ancien `CastleStoryRework_Agriculture`), DLL `CastleStoryRework.Farming.dll` (`AssemblyName` du csproj) ; dossier, namespace et GUID inchangés. `build.bat` supprime l'ancienne `CastleStoryRework.Agriculture.dll` de `BepInEx\plugins` après la copie.
- **Ancienne DLL** : l'en-tête du journal (`mods/Commun/Rapport.cs`, tableau `AnciennesDll`) écrit « ATTENTION : ancienne(s) DLL… » si une DLL d'avant le renommage traîne dans `BepInEx\plugins` (BepInEx ne charge que la version la plus haute d'un même GUID, mais l'ancien fichier reste en trop).
- **Publication** : nom affiché, README (titre, bandeau « Renamed » / « Renommé » en tête des deux langues), CHANGELOG de publication, manifest. Dépend de Smarter Bricktrons 0.42.0.

## Agriculture 0.1.0 — nouveau plugin : champs de fibre (semis, pousse, récolte, resemis)

Nouveau plugin `fr.kiwisavage.castlestoryrework.agriculture` (`mods/Agriculture`), qui dépend de l'IA 0.41.2 (fiche `docs/design/agriculture.md`, décisions de `docs/QUESTIONS.md` : graine = 1 fibre, récolte par la zone de récolte existante, pas de repousse sauvage, pas de faim, herbe ou terre suffisent). Dans le jeu d'origine, une plante ne pousse jamais : `PlantRegistry` garde une croissance fixe, et une plante récoltée ne revient pas, si bien que la fibre finit par manquer.

- **Plan « Champ »** (`Champ.cs`, `Blueprints.CsrChamp`) : copie du plan de bloc de haie (`Hedge_Block`, à défaut `Stone_Brick`) créée à l'exécution comme l'échelle de Logistique (`Factory.AddAsset<CloneTemplate>`, identifiant réseau tiré du nom). Il coûte `CoutGraine` fibres (1 par défaut). Un composant `ChampMarqueur` le distingue. Il est rangé dans le menu des structures, groupe des ateliers, après le métier à tisser (`Meta_Structure.lua` et les deux `language.csv` en superposition, ordre 3 après Magique, icône `CsrIcon("champ")` = plante teintée en vert).
- **Pose** : un postfix sur `ValidatorComponent.Validate` et `GetCurrentState`, et un préfixe sur `UpdateBlueprintState`, qui écrit `_validateCache`, rendent le plan « Obstrué » (rouge) si la case sous le plan n'est pas de l'herbe (ID 2) ou de la terre (ID 6, 7, 9, ou nom en Grass ou Dirt). Même résultat si la case n'est pas le sommet de sa colonne, s'il y a un bloc dans les 12 cases au-dessus, une plante (même sauvage), un arbre ou un rocher, si elle est déjà semée, ou si `MaxCasesSemees` est atteint (cases semées + plans Champ posés en attente). Le contrôle est fait une seule fois par image, par plan et par case.
- **Semis** : un préfixe sur `Blueprint.OnReceivedNewItem` (hôte, plan plein) remplace la transformation en bloc. L'hôte crée une plante du jeu (`PlantRegistry.Add(sol, -1, 0.05)`, type tiré de la case, donc le même chez tous, avec le tirage `UnityEngine.Random` sauvegardé puis rendu), puis le plan est détruit. Aucun bloc n'est jamais posé.
- **Pousse** (`Pousse.cs`, hôte) : toutes les `IntervallePousse` s (10) de jeu, les cases semées, et elles seules, gagnent `intervalle / DureePousse` (480 s) × multiplicateur. Le désert et l'hiver valent ×0,5. La pluie et l'orage du plugin Météo valent ×`BonusPluie` (1,5), la neige ×0 ; ces valeurs sont lues par réflexion, sans dépendance. `GameSignals.PlantChanged` n'est envoyé que si le stade visible change ou si la plante devient mûre. Le coût est linéaire : 400 cases au plus par défaut, sans allocation par image.
- **Récolte** : un préfixe sur `NatureHarvestGoal.IsMatchFor` refuse une plante semée tant qu'elle n'est pas mûre. Un préfixe sur `PlantRegistry.Break` (hôte) donne `RecolteChamp` fibres (2) pour une plante semée mûre et rien pour une plante pas encore mûre ; puis, si `Resemer` est actif, il replace un plan Champ sur la case, au plus 10 par image. Une plante semée cassée avant maturité ne rend rien, mais sa case est elle aussi resemée. Le plan rejoint son projet d'origine ; si ce projet a disparu ou a été recyclé (netId changé), il va dans un projet de construction de repli de sa faction, comme `UNetBlueprint`. Les plantes sauvages ne changent pas.
- **Sauvegarde** : un postfix sur `Asset_Map.Disk_WritePlants` écrit `csr_agriculture.json` à côté de `plants.json` (case, position et rotation du plan). Il est relu par un postfix sur `Disk_ReadPlants`. La croissance est déjà sauvée par le jeu. Une case dont la plante a disparu (bloc creusé, recouvert) est oubliée après 10 s. Sans le plugin, le fichier est ignoré et les plantes restent figées.
- **Multijoueur** (`AgricultureNet.cs`, état n° 9433, annonce n° 9440, nouveau numéro) : copie de la poignée de main de Météo. L'invité qui a le plugin s'annonce, l'hôte lui envoie la liste complète puis, au fil de la partie, les semis, les changements de stade, les maturités et les retraits, par lots de 50 cases au plus. Un invité sans le plugin ne reçoit rien et voit les plantes figées.
- `Actif = false` : une ligne de journal, puis aucun patch, aucune superposition, aucun plan : c'est le jeu d'origine.
- Outils et dépôt : Agriculture est ajouté à `versions_mods.py`, `Verifier-Depot.py`, `Generer-Versions.py`, `Generer-Icones.py` (fonction `agriculture()`), `Construire-Paquets.ps1` et `Generer-Superpositions.py` (toutes les combinaisons, et application sur la copie `work/`, qui ne l'a pas). Il figure aussi dans les workflows `publier.yml` (tag `agriculture-v…`, `NEXUS_FILE_ID_AGRICULTURE`) et `etiquettes.yml` (« mod: Agriculture »), dans les modèles de ticket et dans `publication/`.
- **Relecture** (code-reviewer) :
  - une tâche de récolte (`NatureHarvestGoal`) garde la donnée de la plante qu'elle visait. Une plante sauvage déjà visée (croissance 1) et remplacée par un semis était donc récoltée tout de suite. `IsMatchFor` et `Break` relisent maintenant la plante actuelle de la case, et une case qui porte déjà une plante est refusée ;
  - la construction instantanée (bac à sable, éditeur : `UNetBlueprint._FinishSpawnBlueprint` → `Blueprint.MorphToObject`) posait un bloc de haie. Un préfixe sur `MorphToObject` sème la case, détruit le plan et ne rend aucun objet. Les plans de démolition (`IsAnti`) restent au jeu et à `Demolition.MorphToObjectPrefix` de l'IA ;
  - le cache de validation d'un plan passait à l'objet recyclé par la réserve, si bien que des cases valides étaient refusées. Le cache garde maintenant la case contrôlée et il est remis à zéro dans `OnEnable`/`OnDisable` ;
  - le resemis appelait `BuildGoalProvider.AddObject` par réflexion, mais c'est une méthode d'extension (`Brix.Game.Network`), si bien que la réflexion ne la trouvait pas. Elle est maintenant appelée directement, dans un `try` par case ;
  - le patch `OnReceivedNewItem` est posé en premier ; s'il échoue, aucun plan Champ n'est créé ;
  - le plafond compte les plans en attente ;
  - la faction est sauvée par case (champ facultatif, l'ancien format reste lisible) ;
  - il y a un projet de repli par faction ;
  - l'échec d'accès à `_validateCache` donne un avertissement unique ;
  - le README ne promet plus rien aux joueurs sans le plugin.
- Limites de la V1 :
  - les messages « Pose refusée » et « Plafond atteint » de la fiche ne sont pas affichés : seul le rouge du plan les signale ;
  - après un rechargement, un resemis garde sa faction (nom gardé dans `csr_agriculture.json`), mais il est attribué à l'utilisateur local de l'hôte ;
  - une plante semée cassée avant maturité ne rend rien (la case est resemée) ;
  - la fiche prévoit `CoutGraine` de 0 à 5 ; la plage est ici de 1 à 5, car un plan sans coût ne serait jamais « plein ».
- À observer en jeu :
  - les lignes `Patch OK : Agriculture.…` (OnReceivedNewItem en premier, MorphToObject, Validate, UpdateBlueprintState, PlantRegistry.Break, NatureHarvestGoal.IsMatchFor, Asset_Map) ;
  - `Agriculture : plan CsrChamp enregistré (…)` et `Agriculture : coût du plan : … → …` ;
  - `Agriculture : N cases semées, M mûres (tic, …)` au plus une fois par minute ;
  - `Agriculture : N cases semées sauvegardées` et `… rechargées` ;
  - côté invité, `Agriculture réseau : champs reçus de l'hôte`.
  - Points à vérifier en priorité :
    - les bâtisseurs remplissent-ils le plan (chemin des plans de bloc) ;
    - une zone de récolte déjà tracée prend-elle les plantes qui mûrissent ensuite ;
    - le plan est-il visible sans déblocage ;
    - en bac à sable avec construction instantanée, un plan Champ donne une jeune pousse et pas de bloc de haie ;
    - une case portant une plante sauvage est rouge ;
    - une plante semée cassée avant maturité (creusée ou piétinée) laisse la ligne `plante semée cassée avant maturité … case remise au resemis` et un nouveau plan ;
    - après un rechargement, le resemis appartient à la bonne faction (`nouveau projet de construction pour les resemis (faction …)`).

[[English|Adding-content]] · **Français**

# Ajouter du contenu

Comment Logistics et Arcane ajoutent des blocs, des structures et des objets sans aucun asset externe. Voir aussi
[[Architecture|FR-Architecture]].

## Principe : cloner, jamais importer
Le nouveau contenu est créé **à l'exécution** en clonant des assets et des plans qui existent déjà dans les fabriques du
jeu (`Factory.AddAsset<CloneTemplate>`, `FactoryRegistrator`), puis en changeant leur nom, leur coût, leur apparence ou
leur comportement. Chaque nouveau nom commence par `Csr` (par exemple `Blueprints.CsrEchelle` pour l'échelle). Aucun
maillage, texture ni son n'est fourni : les mods n'utilisent que ce que le jeu a déjà, plus ce qu'ils génèrent dans le
code.

## Étapes
1. **Fiche de design** dans `docs/design/`, avec des critères d'acceptation (ce que le joueur doit voir en jeu).
2. **Plugin** : un mod de contenu qui dépend de Smarter Bricktrons (`[BepInDependency]` sur `fr.kiwisavage.castlestoryrework.ai`,
   référence à `mods\AI\bin\Release\CastleStoryRework.SmarterBricktrons.dll`).
3. **Assets** : cloner avec les outils `Fabrique` de l'IA ; enregistrer les icônes avec `Icones.Enregistrer`, les liens
   de chemin avec `LiensChemin` (triés par `Ordre`), les objets tenus avec `Portage`, les ressources brutes avec
   `Minage.Bruts`.
4. **Fichiers du jeu** : les modifications des scripts Lua, textes et tables vont dans le
   `Superpositions/remplacements.txt` du plugin (remplacements ancrés, directives `@DEJA` / `@TOUS`) et
   `Superpositions/fichiers/`, enregistrés par `Superpositions.Enregistrer(assemblage, mod, ordre)`. Les fichiers Lua et
   CSV du jeu sont en **Latin-1 avec fins de ligne CRLF** ; le code Lua ajouté porte le commentaire
   `-- [CastleStoryRework]`. Vérifier avec `python outils\Generer-Superpositions.py`.
5. **Réglages** : un `ConfigEntry` par valeur utile à régler, section et clé en français, description qui donne la
   valeur d'origine.
6. **Multijoueur** : les identifiants réseau dérivent du nom de l'asset, ils concordent donc si tous les joueurs ont les
   mêmes mods. Signaler clairement les fonctions réservées à l'hôte ; ne réserver un numéro UNet que si besoin, et
   n'envoyer qu'aux joueurs qui ont annoncé le mod.
7. **Sauvegardes** : dire dans le README du mod si une partie a besoin du mod pour se charger.
8. **Version et journaux des modifications**, puis test en jeu.

## Contenu inachevé
Le contenu pas encore testé en jeu peut n'être compilé qu'à la demande (par exemple le pont-levis, les rails et les
wagons de Logistics utilisent la constante `CSR_ESSAI`, compilée avec `-p:Essai=true`) ; la construction des paquets
refuse une telle DLL.

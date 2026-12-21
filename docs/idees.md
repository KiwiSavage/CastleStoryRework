# Idées à étudier

Liste du 21/12/2026, pour mémoire.

Rien n'est encore vérifié dans notre code ni dans l'IL du jeu.

## Performance
1. **Piles de l'interpréteur Lua** (ticket #90) :
   - chaque script ou coroutine MoonSharp réserve environ 18 Mo de piles d'un coup ;
   - jusqu'à 72 Mo vivants, que chaque passage du ramasse-miettes parcourt ;
   - notre réglage `ReserveLua` ne touche pas ces piles ;
   - piste : les ramener à moins de 2 Mo à leur création, car l'ajout sur la pile ne peut pas être patché.
2. **Fuites à chaque aller-retour entre le menu et une partie** (ticket #91) :
   - les scripts des menus Lua ne sont jamais arrêtés ;
   - des fonctions Lua mortes restent branchées sur les événements du jeu, ce qui peut rendre muets les boutons Structures
     et Blocs ;
   - `LuaIdUtility.UnregisterMenu` retirerait l'identifiant du mauvais menu (à vérifier dans l'IL) ;
   - des abonnements aux signaux ne sont jamais coupés.
3. **Cache de compilation des gros fichiers Lua**, pour un chargement plus rapide.

## Smarter Bricktrons
- Bulle « ne peut pas atteindre : bûche, à 12 blocs, 3 plus haut » et tâches inaccessibles affichées en rouge, en
  complément de `Bloques` (ticket #92).
- Plus de 8 Bricktrons par tâche (réglable jusqu'à 31), pause d'une tâche, limite d'équipe par tâche (par exemple 4 sur
  une carrière).
- Un Bricktron enfermé dans un trou creuse lui-même pour sortir.
- En vidant son sac, l'ouvrier passe d'abord par un atelier proche à qui il manque un ingrédient ou du combustible.
- Une tâche qui n'avait rien pour un ouvrier n'est plus redemandée pendant 1 à 5 s, sauf si quelque chose change : la
  recherche coûte moins cher.
- Clic droit sur une tâche : les Bricktrons sélectionnés s'y mettent tout de suite.

## Logistics et ateliers
- Filtre de palette, qui s'appuie sur la liste « accepte seulement » du jeu.
- Message dans le chat quand les palettes sont pleines, au plus une fois par ressource toutes les 3 minutes.
- Rayon de collecte des ingrédients pour chaque atelier.
- Copier-coller la configuration d'un atelier à un autre.

## Multijoueur
- Battement de cœur : un joueur muet depuis 8 s est signalé dans le chat. Ce serait utile dans Diagnostics pour
  comprendre les lags (test #82).
- Pause partagée, décidée par l'hôte.
- Équipes conservées au chargement d'une sauvegarde.
- Plantage possible en quittant après une longue partie à plusieurs : à vérifier.

## Enemies
- Une vague bloquée depuis 20 minutes est relancée.
- Les ennemis creusent quand aucun chemin ne mène à leur cible.
- Les ouvriers sans arme fuient au lieu de se battre.

## Petits conforts de jeu
- Bouton « Continuer », qui charge la dernière sauvegarde.
- « Enregistrer et quitter ».
- Recherche dans le monde avec Ctrl+F.
- Alt+Tab n'ouvre plus le menu de construction.
- Sauvegarde automatique : rejoint le ticket #32.

## Outils de développement
- Outils de développement dans le jeu : API HTTP, scénarios de test joués en jeu, serveur MCP. Ce serait un
  gros chantier, mais c'est une réponse à notre « pas de tests automatisés ».

## Priorités proposées
Les trois idées qui rapportent le plus pour le moins de risque : les piles de l'interpréteur Lua (#90), les fuites des
menus (#91) et la bulle « ne peut pas atteindre » (#92).

[[English|Mod-Garderobe]] · **Français**

# Wardrobe — habillez vos Bricktrons

Un mod purement visuel : des points gagnés en jouant débloquent chapeaux, teintes et sacs pour vos Bricktrons. Tout
vient des fichiers du jeu (chapeaux d'Halloween 2016 livrés avec le jeu, sacs et écharpe du jeu). Aucun objet ne change
les capacités d'un Bricktron. Il **nécessite [[Smarter Bricktrons|FR-Mod-IA]]** (0.43.1 ou plus récent) et fait
partie du [[Complete Pack|FR-Complete-Pack]].

Téléchargements : [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Wardrobe/) ·
[Nexus Mods](https://www.nexusmods.com/castlestory/mods/12) ·
[Releases](https://github.com/KiwiSavage/CastleStoryRework/releases) — [[Tous les réglages|FR-Reglages-Garderobe]]

![Un Bricktron coiffé du chapeau de cowboy](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/wardrobe-chapeau-cowboy.jpg)

## Gagner des points
Les points sont gardés sur votre machine et communs à toutes vos parties. Chaque mode de jeu a les siens :
- **Invasion** : 40 par vague de Corruptrons repoussée.
- **Conquête** : 40 pour la première prise de chaque cristal dans une partie (les cristaux de départ et les cristaux
  repris ne comptent pas), 300 pour une victoire, une fois par partie, s'il y avait au moins un adversaire au début.
- Dans les deux modes, en plus : les blocs terminés par vos Bricktrons (1 point, 300 au plus par jour de jeu), les
  ressources déposées dans vos stocks (1 point pour 5 unités, 200 au plus par jour) et 10 par aube atteinte.
- Le bac à sable, Grab the Gems et les autres modes ne rapportent rien par défaut (`PointsAutresModes`) ; l'éditeur de
  cartes, le tutoriel et l'île des crédits jamais.
- Un petit bandeau en haut de l'écran montre vos gains.

## Paliers
Deux voies de cinq paliers, chacune payée avec les points de son mode (800, 2 000, 4 000, 7 000 et 12 000 par défaut).
Chaque palier est une tenue complète : un chapeau, une teinte et un accessoire.

| Palier | Invasion (monstres) | Conquête (aventuriers) |
|---|---|---|
| 1 | Coiffe de vampire, rouge, sac de bonbons chauves-souris | Chapeau de cowboy, brun, bourse |
| 2 | Tête de Frankenstein, vert, sac de bonbons chat | Perruque de clown, rose, sac |
| 3 | Tête de loup-garou, gris, sac de bonbons toile d'araignée | Chapeau de pirate, noir, besace |
| 4 | Œil géant, bleu, sac de bonbons yeux | Chapeau de sorcière, violet, sac à dos |
| 5 | Citrouille, orange, sac de bonbons chaudron | Tête d'extraterrestre, cyan, écharpe |

Les points de Rival sont déjà comptés dans les parties Rival ; leurs tenues viendront plus tard.

## La fenêtre de la garde-robe
- **Bouton « Garde-robe »** dans la colonne de gauche de l'écran titre et du menu Échap, ou dans le menu de la roue
  dentée du HUD.
- Un onglet par mode avec ses points, ses cinq paliers, une image de chaque objet et le bouton **Débloquer** du palier
  suivant (cliquer encore dans les 5 s pour confirmer).
- La partie est en pause tant qu'elle est ouverte, en solo seulement.

## Habiller un Bricktron
Sélectionnez **un seul** de vos Bricktrons et maintenez le clic droit sur lui : la roue d'actions a un bouton
**« Garde-robe »**. Chapeau, teinte et sac précédents / suivants (objets débloqués seulement), à tous, tout retirer,
tout retirer pour tous (cliquer encore dans les 8 s) et débloquer le palier suivant. Un chapeau est caché quand le
Bricktron porte un casque ou un chapeau de métier, un sac quand sa place est prise. La roue se ferme après chaque clic.

## Compatibilité
- **Multijoueur** : les apparences ne se voient que sur votre écran. Chaque joueur qui a le mod gagne ses propres
  points. L'hôte doit aussi avoir la version 0.1.3 ou plus récente : sans elle, les invités ne gagnent que les aubes, les
  cristaux et les victoires en Conquête.
- **Sauvegardes** : les apparences sont sauvées à côté de chaque sauvegarde, dans `csr_garderobe.json` ; la sauvegarde
  du jeu n'est pas modifiée. Sans le mod, la partie se charge avec les Bricktrons habituels. Au rechargement, les
  apparences sont rendues selon la position : un Bricktron qui a beaucoup bougé depuis la sauvegarde peut perdre la
  sienne.

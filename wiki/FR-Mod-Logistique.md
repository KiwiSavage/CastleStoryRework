[[English|Mod-Logistique]] · **Français**

# Logistique — échelles, brouettes, trousses d'outils

Du nouveau contenu créé au lancement à partir des assets du jeu. **Nécessite le mod [[IA|FR-Mod-IA]]** (0.41.3 ou plus
récent) : sans lui, BepInEx ne charge pas ce mod.

Téléchargements : [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Logistique/) ·
[Nexus Mods](https://www.nexusmods.com/castlestory/mods/6) ·
[Releases](https://github.com/KiwiSavage/CastleStoryRework/releases) — [[Tous les réglages|FR-Reglages-Logistique]]

![Échelles empilées contre la paroi d'une carrière](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/logistics-echelle.jpg)

## Échelles
Échelles et demi-échelles (menu Structures, contre un mur). Les Bricktrons y grimpent, **même chargés**, plus vite que
sur un mur. On peut les empiler, et le calcul des chemins les utilise. Un seul Bricktron à la fois par colonne
d'échelles ; les autres attendent leur tour (réglage *GrimpeursParColonne*, 0 = sans limite).

## Brouettes
![Deux brouettes garées près des râteliers](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/logistics-brouettes.jpg)

Brouettes et leur abri (plan *AbriBrouettes*). Un Bricktron qui pousse une brouette porte plus, plus lentement, la gare
près du stockage et la vide charge par charge. Les brouettes ne montent jamais les escaliers.
- **Ctrl + clic gauche** sur une brouette pour la faire déplacer (hôte seulement).
- Sa roue ajoute trois ordres (hôte seulement) : **Attendre qu'elle soit pleine** / **Vider dès que possible**,
  **Laisser ici** (son nouveau point de retour) et **Vider**.

## Outils améliorés
Deux trousses à fabriquer à la forge : *Trousse d'outils de fer* (2 fer, 2 blocs de planches) et *Trousse d'outils
renforcés* (4 fer, 1 engrenage, 2 blocs de planches). Les ranger au râtelier, puis clic droit sur le râtelier avec un
ouvrier : il prend la meilleure trousse. Un ouvrier qui en porte une utilise des outils teintés et abat, creuse et mine
**1,5 fois** (fer) ou **2 fois** (renforcée) plus vite, et construit aussi plus vite par défaut.

## Compatibilité
- **Multijoueur** : tous les joueurs ont besoin des mêmes mods dans les mêmes versions, et des mêmes réglages
  *Outils améliorés*. Le déplacement d'une brouette et les ordres de sa roue ne se font que chez l'hôte.
- **Sauvegardes** : une partie qui contient des échelles, des brouettes ou des trousses a besoin de ce mod.
  Sauvegardez `Castle Story\Info\Saves` avant de désinstaller.
- Le plan de l'abri (*AbriBrouettes*) est écrit une fois dans `Info\Blueprints`, car le jeu ne lit les plans que sur le
  disque. C'est un plan ordinaire : il reste si vous désinstallez le mod, et vous pouvez le supprimer.

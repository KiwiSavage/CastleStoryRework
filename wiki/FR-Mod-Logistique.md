[[English|Mod-Logistique]] · **Français**

# Logistics — échelles, brouettes, trousses d'outils

*Anciennement **Logistique** (`CastleStoryRework.Logistique.dll`, paquet `CastleStoryRework_Logistique`), renommé le 19 décembre 2026. Réglages et parties sont conservés.*

Du nouveau contenu créé au lancement à partir des assets du jeu. **Nécessite le mod [[Smarter Bricktrons|FR-Mod-IA]]** (0.42.0 ou plus
récent) : sans lui, BepInEx ne charge pas ce mod.

Téléchargements : [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Logistics/) ·
[Nexus Mods](https://www.nexusmods.com/castlestory/mods/6) ·
[Releases](https://github.com/KiwiSavage/CastleStoryRework/releases) — [[Tous les réglages|FR-Reglages-Logistique]]

![Échelles empilées contre la paroi d'une carrière](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/logistics-echelle.jpg)

## Échelles
Échelles et demi-échelles (menu Structures, contre un mur). Les Bricktrons y grimpent, **même chargés**, plus vite que
sur un mur. On peut les empiler, et le calcul des chemins les utilise. Un seul Bricktron à la fois par colonne
d'échelles ; les autres attendent leur tour (réglage *GrimpeursParColonne*, 0 = sans limite).

## Brouettes
![Deux brouettes garées près des râteliers](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/logistics-brouettes.jpg)

Brouettes, à construire depuis le menu Structures. Un Bricktron qui pousse une brouette porte plus, plus lentement, la gare
près du stockage et la vide charge par charge. Les brouettes ne montent jamais les escaliers.
- **Ctrl + clic gauche** sur une brouette pour la faire déplacer (hôte seulement).
- **Clic droit maintenu** sur une brouette, sans la sélectionner, pour ouvrir sa roue (Bricktrons désélectionnés).
- Sa roue ajoute trois ordres (hôte seulement) : **Attendre qu'elle soit pleine** / **Vider dès que possible**,
  **Laisser ici** (son nouveau point de retour) et **Vider**.

## Outils améliorés
Deux trousses à fabriquer à la forge : *Trousse d'outils de fer* (2 fer, 2 blocs de planches) et *Trousse d'outils
renforcés* (4 fer, 1 engrenage, 2 blocs de planches). Les ranger au râtelier, puis clic droit sur le râtelier avec un
ouvrier : il prend la meilleure trousse. Un ouvrier qui en porte une utilise des outils teintés et abat, creuse et mine
**1,5 fois** (fer) ou **2 fois** (renforcée) plus vite, et construit aussi plus vite par défaut. Entre deux tâches de même priorité, un porteur de trousse choisit
celle qui demande un outil (abattre, miner, creuser ; construire et réparer aussi quand la construction est accélérée) :
réglage `PrioriteTachesOutil`.

## Compatibilité
- **Multijoueur** : tous les joueurs ont besoin des mêmes mods dans les mêmes versions, et des mêmes réglages
  *Outils améliorés*. Le déplacement d'une brouette et les ordres de sa roue ne se font que chez l'hôte.
- **Sauvegardes** : une partie qui contient des échelles, des brouettes ou des trousses a besoin de ce mod.
  Sauvegardez `Castle Story\Info\Saves` avant de désinstaller.

[[English|Settings-Magique]] · **Français**

# Réglages — Arcane 0.3.5

<!-- Page générée par outils/Generer-Wiki.py depuis mods/Magique/Plugin.cs (Magique 0.3.5) : ne pas modifier à la main. -->

Mod : [[Arcane|FR-Mod-Magique]]

Ces réglages se changent en jeu avec **F1** (menu de configuration), ou dans le fichier `BepInEx/config/fr.kiwisavage.castlestoryrework.magique.cfg`. La plupart s'appliquent tout de suite. Les descriptions indiquent la valeur du jeu d'origine ; « 0 » ou « -1 » veut souvent dire « désactivé ».

## Cristaux

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `CristauxBleus` | booléen | `true` |  | Fait apparaître des filons de cristal bleu en profondeur quand on creuse (prévu par le studio, désactivé dans le jeu). Jeu d'origine : aucun filon. Tous les joueurs d'une partie multijoueur doivent avoir le même réglage. |
| `PortailCristauxPurifies` | entier | `2` |  | Cristaux purifiés pour construire un portail. |
| `PortailBlocsDePierre` | entier | `2` |  | Blocs de pierre pour construire un portail (0 = aucun). |
| `CristauxParPurification` | entier | `4` |  | Nombre de cristaux bleus pour 1 cristal purifié à la fournaise magique. |
| `NiveauEnnemiCristal` | entier | `2` |  | Les ennemis de ce niveau ou plus (apparence violette) lâchent du cristal bleu au lieu de pierre à leur mort. Jeu d'origine : pierre. |
| `Lueur` | booléen | `true` |  | Halo et lumière bleus sur les palettes qui contiennent du cristal bleu ou purifié (comme le soufre). |
| `Profondeur` | entier | `20` |  | Les filons de cristal bleu apparaissent dans ce nombre de couches sous la surface rocheuse (jeu : 10). 0 = réglage du jeu. |
| `Seuil` | décimal | `0` |  | Rareté des filons : 0 = valeur du plugin (0,62, filons visibles dans les falaises ; le jeu : 0,715). Plus bas = plus de cristaux, plus haut = moins. |

## Apparence magique

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `FournaiseAutel` | booléen | `true` |  | Apparence d'autel à cristal flottant pour la fournaise magique (désactivé : fournaise teintée en bleu, apparence d'avant). Le changement prend effet au prochain lancement du jeu (le plan et l'objet sont créés une fois avec la même valeur). Avant 0.1.1 : désactivé. |
| `FournaiseLumiere` | booléen | `true` |  | Lumière bleue du cristal central, qui pulse pendant la fabrication. Avant 0.1.1 : aucune lumière. |
| `FournaiseLucioles` | entier | `6` | 0 – 12 | Nombre de lucioles qui montent en spirale vers le cristal central pendant la fabrication (0 = aucune). Purement visuelles, avec les étincelles aspirées par le cristal et l'éclair à chaque cristal produit. Avant 0.1.1 : aucune. |
| `PortailArche` | booléen | `true` |  | Arche de pierre avec cristaux incrustés et voile animé (désactivé : arche en bois d'avant). Décide aussi du volume : l'arche de pierre occupe 3 cases de haut (case au-dessus de l'arche bloquée), l'arche en bois 2. Multijoueur : même valeur pour tous les joueurs. Le changement prend effet au prochain lancement du jeu. Avant 0.1.1 : désactivé. |
| `PortailLucioles` | entier | `4` | 0 – 12 | Nombre de lucioles qui flottent autour de chaque portail (0 = aucune). Purement visuelles. Avant 0.1.1 : 0. |
| `PortailEffetsPassage` | booléen | `true` |  | Lucioles et son d'apparition au départ et à l'arrivée (désactivé : bris de cristal, comme avant 0.1.1). Vus par tous les joueurs depuis 0.2.0 (chaque invité détecte lui-même le saut d'un Bricktron d'un portail à l'autre ; avant 0.2.0 : sur l'hôte seulement). |
| `PortailLumiere` | booléen | `true` |  | Lumière bleue du voile. Avant 0.1.1 : aucune lumière. |

## Portails

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `PortailOrdreTraverser` | booléen | `true` |  | Un clic d'ordre (clic simple) sur un portail fait traverser les Bricktrons sélectionnés (la roue du clic droit maintenu a aussi un bouton « Traverser le portail »). Avec plusieurs destinations, le clic simple mène à la plus proche ; le choix se fait dans la roue (sous-menu « Traverser le portail », un bouton par destination, 8 au plus). Désactivé (jeu d'origine) : ils marchent jusqu'au portail sans le traverser ; les passages automatiques par le chemin et le bouton de la roue restent. Clic simple : hôte de la partie seulement (en multijoueur, les clics des invités gardent le comportement du jeu ; la roue marche pour tous). |
| `PortailDelaiPassage` | décimal | `0.6` | 0 – 2 | Secondes pendant lesquelles un Bricktron reste immobile devant le voile, aspiré par les lucioles, avant d'être téléporté. Ordre annulé, Bricktron tué ou portail détruit pendant ce temps : il n'est pas téléporté. Décidé par l'hôte seulement. Avant 0.2.0 : 0 (passage instantané). 0 = désactivé. |
| `PortailCoutTrajet` | entier | `3` | -1 – 50 | Longueur, en cases de marche, comptée pour un passage de portail dans le calcul de chemin des Bricktrons. Plus petit = portail préféré plus souvent à la marche. Le calcul de chemin vise aussi les portails qui rapprochent du but, même s'ils sont dans une autre direction. Pris en compte en une seconde. Décidé par l'hôte (chemins calculés chez lui). Jeu d'origine : sans objet ; avant 0.3.4 : la distance entre les deux portails, comme à pied. -1 = désactivé (calcul d'avant). |

## Diagnostic

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `JournalDetaille` | booléen | `false` |  | Écrit dans le journal la hiérarchie complète des objets créés (portail, fournaise magique : objet et plan), environ 90 lignes au démarrage, utile pour un rapport de bug d'apparence. Jeu d'origine : sans objet. Désactivé par défaut. |

## Mage bâtisseur

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `Actif` | booléen | `true` |  | Recette du kit de mage bâtisseur à l'atelier de magie et lévitation des matériaux. Désactivé (jeu d'origine) : pas de recette, une baguette déjà fabriquée n'a aucun effet. Recette : prochain lancement ; lévitation : immédiate. Multijoueur : même valeur pour tous. Jeu d'origine : désactivé (le mage n'existe pas). |
| `PorteeSources` | entier | `20` | 4 – 32 | Distance maximale (cases) entre le mage et le stockage d'où il fait voler les matériaux. Au-delà, il va les chercher à pied puis revient poser à distance. Jeu d'origine : sans objet (un ouvrier va chercher à pied). |
| `PorteeDePose` | entier | `11` | 0 – 16 | Distance maximale (cases) entre le mage et le bloc qu'il pose à distance. Plus loin, il marche vers le bloc seulement jusqu'à cette distance, puis pose par magie. 0 = désactivé : il va au pied du bloc comme un ouvrier. Jeu d'origine : 0. |
| `ChargesPorteesParMagie` | entier | `3` | 1 – 3 | Charges portées par magie : objets que le mage fait venir à chaque sort, même si le bloc n'en demande qu'un ; les suivantes servent aux blocs suivants sans repasser au stockage. La capacité d'un Bricktron pour cette ressource reste la limite du jeu (relevé dans le journal). Hôte seulement. 1 = jeu d'origine (seulement ce que demande le bloc). |
| `OrbiteDesCharges` | booléen | `true` |  | Les charges portées (3 au plus) gravitent autour du buste du mage, dans un halo bleu, avec une faible lueur et une luciole chacune, au lieu de l'objet tenu du jeu. Sur chaque machine qui a le plugin. Désactivé : affichage du jeu (objet tenu). Jeu d'origine : désactivé. |
| `SouplesseCape` | décimal | `0.6` | 0 – 1 | Souplesse de la cape du mage : 0 = rigide (forme de repos, sans simulation), 1 = très souple. Elle flotte derrière lui quand il marche ou tourne et retombe au repos ; calcul seulement si elle est visible et à moins de 60 m. Visuel local, sur chaque machine qui a le plugin. Jeu d'origine : sans objet (pas de cape). |
| `VitesseVol` | décimal | `6` | 2 – 20 | Vitesse des matériaux en vol (cases par seconde). Jeu d'origine : sans objet. |
| `HorsPortee` | entier | `0` | 0 – 1 | Aucun stockage à portée : 0 = il va chercher à pied, 1 = il laisse le chantier aux ouvriers. Jeu d'origine : sans objet (à pied). |
| `Specialise` | booléen | `true` |  | Le mage ne fait que construire : il refuse aussi le rangement, les détritus, la transformation et la réparation (désactivé : il fait ces travaux d'ouvrier). Il travaille aux ateliers (billot, forge, métier à tisser…) avec l'outil de l'atelier en main, puis reprend sa baguette. Dans les deux cas, il refuse toujours le terrassement (creuser, miner, aplanir), la récolte (abattre, cueillir), les escaliers (BuildStairsGoal) et les démolitions de plan. Jeu d'origine : désactivé (un ouvrier fait tout). |
| `LigneDeVue` | booléen | `false` |  | Le stockage doit être visible depuis le mage (aucun bloc entre les deux). Jeu d'origine : sans objet. Désactivé par défaut. |
| `KitCristauxPurifies` | entier | `2` | 1 – 10 | Coût du kit de mage bâtisseur (cristaux purifiés). Les trois coûts font au moins 3 ingrédients (un par pièce : baguette, cape, chapeau) ; s'il en manque, des planches sont ajoutées (journal). Prochain lancement ; multijoueur : même valeur pour tous. Jeu d'origine : sans objet. |
| `KitPlanches` | entier | `1` | 0 – 10 | Coût du kit de mage bâtisseur (planches, 0 = aucune). Les trois coûts font au moins 3 ingrédients (un par pièce : baguette, cape, chapeau) ; s'il en manque, des planches sont ajoutées (journal). Prochain lancement ; multijoueur : même valeur pour tous. Jeu d'origine : sans objet. |
| `KitTissus` | entier | `1` | 0 – 5 | Coût du kit de mage bâtisseur (tissus, 0 = aucun). Les trois coûts font au moins 3 ingrédients (un par pièce : baguette, cape, chapeau) ; s'il en manque, des planches sont ajoutées (journal). Prochain lancement ; multijoueur : même valeur pour tous. Jeu d'origine : sans objet. |
| `Lucioles` | entier | `3` | 0 – 8 | Lucioles qui suivent chaque objet en vol (0 = aucune) ; avec OrbiteDesCharges, une luciole par charge en orbite. Purement visuelles : celles des vols chez l'hôte seulement, celles de l'orbite sur chaque machine qui a le plugin. Jeu d'origine : 0. |
| `Lumiere` | booléen | `true` |  | Lueur bleue au-dessus du mage pendant le sort (chez l'hôte seulement) et faible lueur bleue des charges en orbite (sur chaque machine qui a le plugin). Jeu d'origine : aucune. |
| `Son` | booléen | `true` |  | Sons du sort : « Son du sort » au lancement (au plus toutes les 3 s par mage) et, s'il est renseigné, « Son de pose » à l'arrivée de chaque objet. Jeu d'origine : sans objet. |
| `Son du sort` | texte | `Alchemist_Attack_Prepare` |  | Évènement sonore du jeu joué au lancement du sort (vide = aucun). Le son d'apparition « Bricktron_Spawn » est réservé au cristal et au portail et n'est pas accepté. Autres essais possibles : Warlock_Shoot_Prepare, Artificier_Shoot. Jeu d'origine : sans objet. |
| `Son de pose` | texte | `` |  | Évènement sonore du jeu joué en plus quand un objet volant arrive au chantier (vide = aucun, par défaut : le jeu joue déjà son propre son de pose). Essai possible : Bricktron_Places_Block. Jeu d'origine : sans objet. |


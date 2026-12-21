[[English|Settings-Perf]] · **Français**

# Réglages — Performance 0.11.0

<!-- Page générée par outils/Generer-Wiki.py depuis mods/Perf/Plugin.cs (Perf 0.11.0) : ne pas modifier à la main. -->

Mod : [[Performance|FR-Mod-Perf]]

Ces réglages se changent en jeu avec **F1** (menu de configuration), ou dans le fichier `BepInEx/config/fr.kiwisavage.castlestoryrework.perf.cfg`. La plupart s'appliquent tout de suite. Les descriptions indiquent la valeur du jeu d'origine ; « 0 » ou « -1 » veut souvent dire « désactivé ».

## ReserveLua

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `Activer` | booléen | `true` |  | Remplace la réserve Lua fixe de 10,5 millions de cases (~200 Mo) par une réserve extensible. |
| `TailleInitiale` | entier | `1048576` |  | Nombre de cases au départ (1 048 576 ≈ 20 Mo). Une partie en utilise ~177 000. |
| `MargeAvantAgrandissement` | entier | `262144` |  | La réserve double dès qu'il reste moins de cases libres que cette marge (vérifié chaque seconde). |

## GameAnalytics

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `Desactiver` | booléen | `true` |  | Neutralise l'envoi de statistiques vers le serveur GameAnalytics du studio (hors ligne). |

## ReferencesFaibles

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `NettoyageToutesLesSecondes` | décimal | `20` |  | Retire des listes Script._childClosures / _childTables les références vers des fonctions/tables Lua qui n'existent plus. Ne tourne qu'après un passage du ramasse-miettes (avant, aucune référence n'a pu mourir) ; durée journalisée si elle dépasse 20 ms. Jeu d'origine : jamais nettoyées. 0 = désactivé. |

## Memoire

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `TasMinimalMo2` | entier | `-1` |  | Fait grandir une fois, au démarrage, le tas mémoire de Mono jusqu'à cette taille (en Mo). Ce tas ne rétrécit jamais : avec de la place d'avance, le ramasse-miettes se déclenche beaucoup moins souvent pendant le chargement d'une partie (qui gelait ~11 s avec une douzaine de passages). 0 = désactivé. -1 = automatique selon la RAM : 24 Go et plus → 3584 ; 12 Go et plus → 2560 ; sinon 2048. Mesuré le 3/12 : avec 2048, le tas était plein (2024 Mo utilisés) en fin de chargement → 2 passages complets du ramasse-miettes, gel de 9,6 s. |
| `MargeLibreMo` | entier | `-1` |  | Place libre gardée en permanence dans le tas Mono pendant la partie. Sans marge, le tas est plein après le chargement et le ramasse-miettes repasse dès que 15-30 Mo sont alloués (gel ~0,5 s toutes les 20-30 s). Mesurée juste après un passage naturel du ramasse-miettes (au plus toutes les 10 s), quand l'occupation du tas est exacte : mesurée à un autre moment, les objets morts pas encore ramassés comptaient comme utilisés et la marge grandissait pour rien. L'agrandissement se fait par blocs de 32 Mo, en lots de 35 ms au plus toutes les 0,25 s, au moins 3 s après le ramasse-miettes et 10 s après le niveau prêt, jamais pendant une sauvegarde ni dans les 5 s qui suivent. Jeu d'origine : aucune marge. -1 = automatique selon la RAM du PC (32 Go : 1024 ; 16 Go : 768 ; 8 Go : 256). 0 = désactivé. |
| `TasMaximalMo` | entier | `-1` |  | Taille maximale du tas que la marge libre peut atteindre. -1 = automatique : 40 % de la RAM du PC (8 Go → 3,2 Go ; 32 Go → plafonné à 6 Go). |

## Sauvegarde

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `LargeurMiniature` | entier | `640` |  | Largeur maximale (pixels) de la miniature enregistrée avec chaque sauvegarde. Le jeu enregistrait une capture plein écran (~9 Mo de PNG, encodée pendant la sauvegarde). 0 = taille d'origine. |

## Chargement

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `RangementRapideDesObjetsCrees` | booléen | `true` |  | Chaque objet créé par le jeu (dont les 25 000 éléments des menus au chargement) était rangé deux fois avec un calcul de position monde et une vérification de chemin coûteuse. Version rapide quand le dossier par défaut est à l'origine (résultat identique). |
| `GarderLesElementsDesMenus` | booléen | `true` |  | À chaque ouverture d'un menu, le jeu détruisait puis recréait tous ses éléments déjà créés (mesuré : ~2,8 s de destructions par menu au chargement d'une partie, plus la re-création). Les éléments existants sont gardés et simplement réinitialisés. Désactiver si un menu s'affiche mal. |
| `SauterNettoyageDeDemarrage` | booléen | `true` |  | Le « Vidangeur » du jeu lance un grand nettoyage (Resources.UnloadUnusedAssets, vidage des réserves d'objets, GC.Collect) juste quand la partie devient prête : plusieurs secondes de gel, alors que rien n'est à jeter juste après un chargement. Les nettoyages périodiques (toutes les 5-15 min, caméra immobile) sont conservés. |

## Multijoueur

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `DeplacementsFluidesInvite` | booléen | `true` |  | Chez l'invité d'une partie multijoueur, les unités avancent à vitesse constante en passant par chaque position reçue de l'hôte (une marche se franchit sans couper à travers le bloc) ; à sa mort, une unité est replacée à la dernière position de l'hôte avant que son cadavre apparaisse, pour qu'il ne naisse pas dans le sol. Jeu d'origine : elles partent vite puis freinent à chaque position reçue (au plus 6 par seconde), donc avancent par à-coups. Sans effet chez l'hôte et en solo ; l'hôte n'a pas besoin du mod. Redémarrage nécessaire. |
| `RefusPosesEnDoubleSecondes` | décimal | `3` |  | Chez l'hôte : refuse la pose d'un plan identique, au même endroit et dans la même orientation, qu'un plan posé il y a moins de ce nombre de secondes et toujours là (poses de l'hôte lui-même comprises). Pendant un lag, l'invité ne voit pas son bloc apparaître, clique de nouveau, et l'hôte reçoit plusieurs ordres de pose identiques à la fois. Jeu d'origine : ils peuvent tous passer et deux plans se retrouvent au même endroit. 0 = désactivé. Seul l'hôte a besoin du mod. Redémarrage nécessaire. |


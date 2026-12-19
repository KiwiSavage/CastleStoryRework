[[English|Settings-Diag]] · **Français**

# Réglages — Diagnostics 0.15.0

<!-- Page générée par outils/Generer-Wiki.py depuis mods/Diag/Plugin.cs (Diag 0.15.0) : ne pas modifier à la main. -->

Mod : [[Diagnostics|FR-Mod-Diag]]

Ces réglages se changent en jeu avec **F1** (menu de configuration), ou dans le fichier `BepInEx/config/fr.kiwisavage.castlestoryrework.diag.cfg`. La plupart s'appliquent tout de suite. Les descriptions indiquent la valeur du jeu d'origine ; « 0 » ou « -1 » veut souvent dire « désactivé ».

## Diagnostic

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `SeuilFreezeMs` | décimal | `150` |  | Une image plus longue que ce seuil (ms) est notée comme freeze. |
| `SeuilAppelLentMs` | décimal | `20` |  | Un appel à une fonction surveillée plus long que ce seuil (ms) est noté. |
| `DetailConstructionMenus` | booléen | `false` |  | Détaille la construction des menus (temps de Instantiate et de ~40 fonctions Unity et du jeu : GetComponent, SetActive, SetParent…). Ces fonctions sont appelées partout, à chaque image : les surveiller coûte un peu même hors des menus. Désactivé : seule la durée totale de chaque menu de plus de 500 ms est notée. Pris en compte au prochain lancement du jeu. |
| `SuiviPanneauxConstruction` | booléen | `false` |  | Écrit dans le journal le chemin suivi par les boutons Structures et Blocs (lignes « [Panneaux] », 300 au plus), pour comprendre un menu de construction qui refuse de s'ouvrir. Surveille une fonction appelée à chaque image : à n'activer que pour enquêter. Jeu d'origine : sans objet. Désactivé par défaut. Pris en compte au prochain lancement du jeu. |

## Touches

| Clé | Type | Défaut | Plage | Description |
|---|---|---|---|---|
| `TouchePanneau` | raccourci | `F10` |  | Affiche/masque le panneau de diagnostic. Vide = désactivé. |
| `ToucheRecensement` | raccourci | `F11` |  | Recense la taille des grosses tables du jeu (résultat dans le CSV). Vide = désactivé. |
| `ToucheComptageTypes` | raccourci | `F8` |  | Compte les objets en mémoire par type (jusqu'à 60 s de calcul, jeu figé pendant ce temps). Vide = désactivé. |
| `ToucheNettoyageLua` | raccourci | `(aucune)` |  | EXPÉRIMENTAL : vide les cases mortes de la réserve Lua (F12 avant la version 0.14.1). Désactivé par défaut, car une pression accidentelle modifie l'état du jeu ; saisir par exemple F12 pour le réactiver. Vide = désactivé. |


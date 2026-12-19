[[English|Architecture]] · **Français**

# Architecture

Voir aussi : [[Développeurs|FR-Developpeurs]] · [[Ajouter du contenu|FR-Ajouter-du-contenu]]

## Les plugins
| Dossier | Nom (paquet) | GUID | Rôle |
|---|---|---|---|
| AI | Smarter Bricktrons | `fr.kiwisavage.castlestoryrework.ai` | Corrections de l'IA des Bricktrons, et **points d'extension** des mods de contenu. |
| Logistique | Logistics | `…logistique` | Échelles, brouettes, trousses. Dépend de Smarter Bricktrons. |
| Magique | Arcane | `…magique` | Cristaux bleus, fournaise, portails, mage bâtisseur. Dépend de Smarter Bricktrons. |
| Meteo | Weather | `…meteo` | Météo. **Autonome**. |
| Perf | Performance | `…perf` | Mémoire, ramasse-miettes, chargements. Autonome. |
| Diag | Diagnostics | `…diag` | Diagnostic des gels (outil de dépannage). Autonome. |
| ConfigManager | | | Copie de BepInEx.ConfigurationManager (LGPL) avec les noms des réglages en français. |

Les mods de contenu dépendent de Smarter Bricktrons (dossier `mods/AI` : `[BepInDependency]`, référence à sa DLL) ; lui ne les référence jamais.

## Dans un plugin
- `Plugin.cs` déclare tous les `ConfigEntry` dans `Awake()` (sections en français, description détaillée qui donne la
  valeur du jeu d'origine ; 0 ou −1 veut souvent dire « désactivé »), puis applique les patchs Harmony à la main, chacun
  dans son `try`, avec une ligne `Patch OK : …` dans le journal.
- Chaque fonction vit dans sa propre classe statique, avec des méthodes `…Prefix` / `…Postfix` et, si besoin, un
  `Tick()` appelé depuis `Update()` du plugin.
- Un pont C# → Lua enregistre des fonctions et des globales MoonSharp que les scripts Lua du jeu peuvent appeler.

## Points d'extension de l'IA
| Classe | Rôle |
|---|---|
| `Fabrique` | Cloner à l'exécution les assets et plans du jeu. |
| `LiensChemin` | Ajouter des liens de chemin (échelles, portails) à la recherche de chemin. |
| `Icones` | Enregistrer des icônes. |
| `Portage` | Objets tenus en main. |
| `Minage` | Ressources brutes gérées par les carrières. |
| `Superpositions` | Modifications en mémoire des fichiers du jeu (voir plus bas). |
| `Migration` | Reprise unique des réglages depuis l'ancien fichier de l'IA. |

## Superpositions en mémoire
Les fichiers du jeu (scripts Lua, textes, tables) ne sont jamais réécrits sur le disque. Chaque plugin incorpore un
`Superpositions/remplacements.txt` (remplacements de texte ancrés sur de courts extraits) et un dossier `fichiers/`
(fichiers ajoutés). Le moteur `Superpositions` de l'IA les applique quand le jeu lit le fichier, dans l'ordre Smarter Bricktrons →
Logistics → Arcane. Retirer un plugin retire ses modifications.

## Réseau
Le nouveau contenu reçoit des identifiants réseau dérivés de son nom : le multijoueur marche si tous les joueurs ont les
mêmes mods. Les plugins qui ont besoin de leurs propres messages utilisent des numéros UNet réservés à partir de 9431 (liste dans
CLAUDE.md), et ne les envoient qu'aux joueurs qui ont annoncé avoir le mod : un joueur sans le mod jetterait le reste du
paquet.

## Code commun
`mods/Commun/*.cs` est compilé dans chaque plugin : ligne d'en-tête dans le journal et rapport de bug Ctrl+F12, pris en
charge par le premier plugin chargé.

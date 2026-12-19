[[English|Mod-Diag]] · **Français**

# Diagnostics — diagnostic des gels

*Anciennement **Diag** (`CastleStoryRework.Diag.dll`, paquet `CastleStoryRework_Diag`), renommé le 19 décembre 2026. Réglages et parties sont conservés.*

Un outil de dépannage. **À n'installer que si on vous le demande**, pour aider à trouver un gel ou un bug, puis à
retirer : les mesures coûtent un peu de performances. Il ne change pas le jeu (sauf le nettoyage Lua expérimental,
facultatif) : il le mesure.

Téléchargements : [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Diagnostics/) ·
[Nexus Mods](https://www.nexusmods.com/castlestory/mods/9) ·
[Releases](https://github.com/KiwiSavage/CastleStoryRework/releases) — [[Tous les réglages|FR-Reglages-Diag]]

## Ce qu'il mesure
- Les images trop longues (gels) et ce qui s'est passé pendant, écrits dans `BepInEx\CastleStoryRework_freezes.csv`.
- Le temps passé dans les fonctions suspectes du jeu (terrain, IA, maillages), les appels Lua, la construction des
  menus et les étapes du chargement.
- La mémoire, toutes les 2 s pendant les 5 premières minutes, puis toutes les 30 s.

## Touches
| Touche | Action |
|---|---|
| F10 | Panneau à l'écran : FPS, durée d'image, mémoire, gels |
| F11 | Taille des grandes tables du jeu (dans le CSV) |
| F8 | Comptage des objets par type (jusqu'à 60 s) |

Le nettoyage Lua expérimental n'a pas de touche par défaut. Toutes les touches se changent dans la section *Touches*.

## Comment s'en servir
Jouez jusqu'au problème, puis appuyez sur **Ctrl+F12** : le dossier du rapport contient les journaux, le CSV des gels et
les réglages. Voir [[Signaler un bug|FR-Signaler-un-bug]].

## Compatibilité
Rien ne change dans le réseau ni dans les sauvegardes.

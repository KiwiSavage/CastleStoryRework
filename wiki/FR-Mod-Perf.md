[[English|Mod-Perf]] · **Français**

# Performance — mémoire et chargements

*Anciennement **Perf** (`CastleStoryRework.Perf.dll`, paquet `CastleStoryRework_Perf`), renommé le 19 décembre 2026. Réglages et parties sont conservés.*

Un mod de performances. Il ne change **rien au jeu** et marche seul ou avec les autres mods Castle Story Rework.

Téléchargements : [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Performance/) ·
[Nexus Mods](https://www.nexusmods.com/castlestory/mods/8) ·
[Releases](https://github.com/KiwiSavage/CastleStoryRework/releases) — [[Tous les réglages|FR-Reglages-Perf]]

## Ce qu'il fait
- **Réserve Lua extensible** : le jeu réserve un tableau fixe de 10,5 millions de valeurs Lua (~200 Mo) que le ramasse-
  miettes parcourt à chaque passage. Il est remplacé par un petit tableau qui s'agrandit tout seul bien avant d'être
  plein.
- **Nettoyage des références Lua mortes** : chaque fonction et table Lua garde une référence faible jamais retirée (plus
  d'un million après une longue partie) ; les mortes sont retirées régulièrement.
- **Mémoire** : le tas géré est dimensionné selon votre mémoire vive au lancement, pour éviter de longs gels au
  chargement.
- **Chargements et menus plus rapides** : les éléments de menu sont gardés au lieu d'être détruits et recréés, un
  nettoyage inutile au lancement est sauté.
- **GameAnalytics coupé** : le serveur de statistiques n'existe plus.
- **Multijoueur plus fluide chez l'invité** : chez les joueurs qui rejoignent une partie, les unités avancent à vitesse
  constante au lieu d'avancer par à-coups entre deux positions reçues de l'hôte. Seul l'invité a besoin du mod pour cela.
- **Miniature de sauvegarde** : capture plus petite à la sauvegarde (640 px de large par défaut).

Chaque fonction se désactive dans les réglages ; −1 veut dire « automatique ».

## Compatibilité
- **Multijoueur** : aucun changement réseau ; les joueurs n'ont pas besoin des mêmes mods.
- **Sauvegardes** : rien n'est enregistré dans les parties ; désinstaller est sans risque.
- Encore des gels ? Voir [[Signaler un bug|FR-Signaler-un-bug]] ; on pourra vous demander d'installer
  [[Diagnostics|FR-Mod-Diag]].

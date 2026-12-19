[[English|Mod-AI]] · **Français**

# Smarter Bricktrons — des Bricktrons plus malins

*Anciennement **IA** (`CastleStoryRework.AI.dll`, paquet `CastleStoryRework_AI`), renommé le 19 décembre 2026. Réglages et parties sont conservés.*

Corrige l'IA des Bricktrons, sans modifier les fichiers du jeu. C'est aussi la base des deux mods de contenu,
[[Logistics|FR-Mod-Logistique]] et [[Arcane|FR-Mod-Magique]]. Seul, il n'ajoute ni construction ni objet : le
contenu du jeu reste celui d'origine.

Téléchargements : [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_SmarterBricktrons/) ·
[Nexus Mods](https://www.nexusmods.com/castlestory/mods/5) ·
[Releases](https://github.com/KiwiSavage/CastleStoryRework/releases) — [[Tous les réglages|FR-Reglages-IA]]

## Ce qu'il corrige
La lecture du code du jeu a montré, entre autres, que les chantiers prenaient la **première** tâche de la liste au lieu
de la plus proche ou de la plus accessible, qu'un Bricktron qui n'atteignait pas sa cible pouvait rester **inactif pour
toujours**, que la carte des zones accessibles n'était recalculée que toutes les ~6,7 s, et que les priorités Haute /
Moyenne / Basse ne pesaient presque rien.

## Fonctions
- **Plus de Bricktrons plantés** : celui qui n'a pas atteint sa cible réessaie au bout de quelques secondes.
- **Meilleur choix des tâches** : selon un score (distance, accès, priorité) et non plus « la première de la liste » ;
  les ouvriers se répartissent sur les chantiers et continuent près du bloc qu'ils viennent de poser.
- **Des priorités qui comptent** (×10). **+** et **−** du pavé numérique changent la priorité de la tâche sélectionnée.
- **Zones accessibles** recalculées après chaque changement, au lieu de toutes les ~6,7 s.
- **Bricktrons bloqués repérés** : un bandeau s'affiche, **F7** déplace la caméra vers le suivant.
- **Trajets plus rapides** : moins de zigzags et d'arrêts, Bricktrons coincés remis au sol.
- **Logistique (transport)** : démolition remboursée ; les Bricktrons livrent ce qu'ils portent et ne ramassent que le nécessaire ;
  les palettes réservées à une ressource sont vidées des autres.
- **Soldats et râteliers** : râteliers remplis et regroupés, soldats qui ciblent leurs attaquants, réparation sur toute
  la carte.
- **Chantiers** : un nouveau chantier à chaque construction, noms lisibles dans la liste des tâches, chantiers vides
  supprimés, 30 chantiers au lieu de 15, 20 plans sauvegardés au lieu de 16.
- **Vitesse du jeu** jusqu'à ×4 (réglage *VitesseMax*).

## Touches
| Touche | Action |
|---|---|
| F7 | Aller au Bricktron bloqué suivant |
| + / − du pavé numérique | Monter / baisser la priorité du chantier sélectionné |
| F9 | Écrire les capacités de port dans le journal (diagnostic) |
| Ctrl+F12 | [[Rapport de bug|FR-Signaler-un-bug]] |

## Compatibilité
- **Multijoueur** : tous les joueurs ont besoin de la même version. Certaines fonctions ne tournent que chez l'hôte.
  Tous les joueurs doivent avoir la même *LimiteChantiers*.
- **Sauvegardes** : rien de particulier n'est enregistré ; mais une partie qui contient des échelles, brouettes,
  cristaux ou portails a aussi besoin de Logistics ou d'Arcane.
- **Conflits** : les autres mods qui modifient les mêmes fichiers Lua du jeu (liste des tâches, menu de construction,
  boutons de vitesse) ; le journal affiche `Patch Lua ÉCHEC` pour chaque fichier non modifié.

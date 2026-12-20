[[English|FAQ]] · **Français**

# Questions fréquentes

### Quelle version du jeu ?
**Castle Story v1.8.8** sur Steam, Windows, avec **BepInEx 5.4.x x64**. Les autres versions ne sont pas prises en
charge.

### Est-ce un mod officiel ?
Non. Castle Story Rework est une reprise non officielle, faite par des joueurs, d'un jeu que son studio ne met plus à
jour. Castle Story et ses fichiers appartiennent à Sauropod Studio ; les mods ne contiennent aucun fichier du jeu.

### Quels mods me faut-il ?
[[Smarter Bricktrons|FR-Mod-IA]] est la base : [[Logistics|FR-Mod-Logistique]], [[Arcane|FR-Mod-Magique]] et [[Wardrobe|FR-Mod-Garderobe]] en ont besoin.
[[Weather|FR-Mod-Meteo]] et [[Performance|FR-Mod-Perf]] marchent seuls. Le plus simple est le
[[Complete Pack|FR-Complete-Pack]]. [[Diagnostics|FR-Mod-Diag]] ne sert qu'au dépannage.

### Les mods modifient-ils mes fichiers du jeu ?
Presque jamais : tout est modifié en mémoire pendant que le jeu tourne, et retirer une DLL rend le jeu d'origine. Une
exception : Performance écrit lui-même la miniature de sauvegarde, en plus petit. Journaux, réglages et rapports de bug vont dans le dossier `BepInEx`.

### Les mods envoient-ils des données sur Internet ?
Non. Le code ne contient aucun accès réseau. Le rapport de bug Ctrl+F12 reste sur votre disque tant que vous ne
choisissez pas de le joindre à un ticket. Performance coupe même les statistiques du jeu, qui partaient vers un serveur qui
n'existe plus.

### Mes sauvegardes sont-elles en sécurité ?
- [[Smarter Bricktrons|FR-Mod-IA]], [[Weather|FR-Mod-Meteo]], [[Performance|FR-Mod-Perf]] et [[Diagnostics|FR-Mod-Diag]] n'enregistrent rien de
  particulier dans les parties : les désinstaller est sans risque. [[Wardrobe|FR-Mod-Garderobe]] garde les apparences
  dans un fichier à part, à côté de la sauvegarde (`csr_garderobe.json`) : sans lui, la partie se charge avec les
  Bricktrons habituels.
- Une partie qui contient du contenu de [[Logistics|FR-Mod-Logistique]] (échelles, brouettes, trousses) ou de
  [[Arcane|FR-Mod-Magique]] (cristaux, fournaise, portails, kits de mage) a besoin de ce mod pour se charger.
- Avant de désinstaller un mod de contenu, sauvegardez `Castle Story\Info\Saves`.

### Multijoueur ?
Tous les joueurs doivent avoir les mêmes mods aux mêmes versions. Certaines actions sont réservées à l'hôte (déplacer
une brouette, cliquer sur un portail, Ctrl+F7 pour la météo). Performance et Diagnostics ne changent rien au réseau.

### Comment changer les réglages ?
Dans le fichier `BepInEx\config\fr.kiwisavage.castlestoryrework.<mod>.cfg` (jeu fermé), ou avec **F1** en jeu si
ConfigurationManager est installé (il vient avec le zip tout-en-un du Complete Pack, ou installez vous-même BepInEx.ConfigurationManager). Chaque réglage est décrit sur la page des réglages
du mod, par exemple [[Réglages de l'IA|FR-Reglages-IA]].

### Pourquoi les noms des réglages sont-ils en français ?
Le projet est développé en français. Les pages de réglages du wiki existent aussi en anglais, et les textes ajoutés en
jeu par les mods suivent l'anglais ou le français.

### Le jeu gèle encore.
Installez [[Performance|FR-Mod-Perf]] s'il n'y est pas déjà. Si cela continue, voir [[Signaler un bug|FR-Signaler-un-bug]].

### Comment désinstaller ?
Supprimez les fichiers `CastleStoryRework.*.dll` de `BepInEx\plugins` (ou désactivez les mods dans votre gestionnaire).
Pour tout retirer, supprimez aussi `BepInEx`, `winhttp.dll` et `doorstop_config.ini` à côté du jeu. Voir
[[Installer|Installer]].

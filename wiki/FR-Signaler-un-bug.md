[[English|Reporting-a-bug]] · **Français**

# Signaler un bug

## 1. Faire un rapport (Ctrl+F12)
Juste après le problème, en jeu, appuyez sur **Ctrl+F12** (Ctrl gauche ou droit). Un dossier
`BepInEx\rapports\<date>` s'ouvre. Il contient `rapport.txt` (jeu, mods et versions), les journaux BepInEx et vos
réglages.

Le rapport reste sur votre disque : rien n'est envoyé nulle part.

## 2. Ouvrir un ticket
1. Compressez le dossier du rapport (clic droit → *Compresser dans un fichier ZIP*).
2. Ouvrez un ticket : https://github.com/KiwiSavage/CastleStoryRework/issues
3. Dites ce que vous avez fait, ce que vous attendiez et ce qui s'est passé, et joignez le zip. Une capture aide.

En français ou en anglais, au choix.

## Pas de Ctrl+F12 ?
Si le jeu plante avant que vous ne puissiez appuyer, joignez plutôt `BepInEx\LogOutput.log` (le journal du dernier
lancement). Chaque patch Harmony appliqué y écrit une ligne `Patch OK : …` : s'il en manque, dites-le.

## Gels
Pour un gel ou un ralentissement, on pourra vous demander d'installer [[Diagnostics|FR-Mod-Diag]] : jouez jusqu'au gel, puis
appuyez sur Ctrl+F12 ; le rapport contient alors aussi `CastleStoryRework_freezes.csv`. Retirez Diagnostics ensuite.

## Avant de signaler
- Vérifiez que vous êtes sur **Castle Story v1.8.8** avec **BepInEx 5.4.x x64**.
- Vérifiez qu'aucun mod n'est installé deux fois (anciennes `CastleStoryRework.*.dll` dans `BepInEx\plugins` ou ses
  sous-dossiers).
- En multijoueur, vérifiez que tous les joueurs ont les mêmes mods et versions.

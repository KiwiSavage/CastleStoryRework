# Castle Story – Inventaire de la copie (28/11/2026)

Source : copie de `E:\steam\steamapps\common\Castle Story` dans `E:\CastleStory-rework\Castle Story`
Version du jeu : **v1.8.8** — 3,4 Go, 6 947 fichiers

## Moteur
- **Unity 5.6.5f1** (2cac56bf7bb6)
- Backend **Mono** (dossier `Castle Story_Data/Mono`, pas d'IL2CPP) → code C# décompilable (ILSpy/dnSpy) et patchable (BepInEx 5 + Harmony)
- `castlestory-launcher.exe` = launcher Electron (page web) ; `Castle Story.exe` = le jeu Unity

## Répartition
| Dossier | Taille | Contenu |
|---|---|---|
| `Castle Story_Data` | 2,2 Go | moteur, niveaux (level0–23), assets, code |
| `OST` | 777 Mo | bande-son mp3 + flac |
| `Info` | 281 Mo | données moddables : Lua, cartes, langues, sauvegardes, réglages |
| `resources` | 59 Mo | launcher Electron |

## Code (Castle Story_Data/Managed)
- `Assembly-CSharp-firstpass.dll` (6,2 Mo) → **l'essentiel du code du jeu**
- `Brix.Core.dll` (1,4 Mo), `brix-common.dll` → moteur voxel maison (« Brix »), cible n°1 pour les perfs
- `Assembly-CSharp.dll` (8 Ko, quasi vide)
- `MoonSharp.Interpreter.dll` → interpréteur Lua (C#) qui exécute `Info/Lua`
- Autres : Rewired (contrôles), Cinemachine, AmplifyOcclusion (AO), Newtonsoft.Json, log4net, UnityScript/Boo (legacy)

## Lua (Info/Lua) – 764 fichiers, 59 Mo
- Modes de jeu : conquest, invasion, sandbox, grabthegems, rttt, tutorial, world_editor, creditisland, nothing
- UI en Lua (`LUI`, `LUI2.lua`), données (`Data/`), `gameplayTest.lua`, `defaultconfigs.lua`
- Mods officiels d'exemple : halloween2016, halloween2017

## Pistes de performance identifiées
1. `LodManagerSettings.json` + `UserSettings` : réglages LOD / distance
2. MoonSharp (Lua interprété en C#) : souvent lent → profiler les scripts appelés à chaque frame
3. `Brix.Core.dll` : génération/maillage des chunks voxel
4. Unity 5.6 / Mono ancien : pas de multithreading moderne, GC coûteux

## Prochaines étapes
- [ ] Créer `original\` (référence intouchable) et `work\` (copie modifiée)
- [ ] Décompiler `Assembly-CSharp-firstpass.dll` et `Brix.Core.dll` (lecture seule)
- [ ] Lancer la copie `work\` hors Steam et mesurer les FPS de référence

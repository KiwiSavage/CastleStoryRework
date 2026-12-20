# Captures en jeu

Images de parties de test, affichées dans les README (GitHub, Thunderstore) et sur les pages Nexus.
Ce ne sont pas des fichiers du jeu, mais des captures d'écran de nos parties (décision du 13/12/2026).

- **Source** : l'utilisateur dépose ses captures brutes dans `captures\` à la racine (ignoré par git). Elles sont
  ensuite triées, recadrées et compressées ici.
- **Nom** : `<mod>-<sujet>.jpg`, en minuscules, sans accent (ex. `weather-orage.jpg`, `logistics-roue-brouette.jpg`).
- **Format** : JPEG, 1600 px de large au plus, qualité ~85, **600 Kio au plus** ; GIF animés de ~6 s, 480 px de large,
  12 images/s, **2 Mio au plus**. `outils/Verifier-Depot.py` contrôle l'extension et le poids.
- **Conversion** : `python outils\Convertir-Capture.py captures\<fichier> <mod>-<sujet>` (image → JPEG, vidéo → GIF
  avec ffmpeg ; `--debut` et `--duree` en secondes pour choisir le passage d'une vidéo).
- **Vidéos** : la Xbox Game Bar enregistre le jeu avec Win+Alt+R (dossier `Vidéos\Captures`) ; déposer le .mp4 dans
  `captures\`. GIF prévus : `weather-orage.gif` (pluie, éclair, puis neige) et `arcane-portail.gif` (téléportation
  par le portail, autel de cristal en marche).
- **Dans un README publié** (Thunderstore ne connaît pas les chemins du dépôt) : lien absolu
  `https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/<fichier>`, donc valable
  seulement une fois l'image fusionnée dans `main`.
- **Images composées** : `python outils\Generer-Banniere-Pack.py` produit `pack-banniere.jpg` (1600×900, page du Complete
  Pack) ; avec `--taille 1280x640 --titre "Castle Story Rework"` et la sortie `apercu-github.jpg`, l'image d'aperçu du
  dépôt (à déposer à la main dans Settings → Social preview : pas d'API).

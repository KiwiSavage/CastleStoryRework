# Protocole — nouveaux identifiants des plugins (IA 0.41.3, Logistique 0.1.2, Magique 0.2.1, Perf 0.9.2, Diag 0.14.2, Météo 0.1.1)

But : vérifier que le passage des GUID à `fr.kiwisavage.castlestoryrework.<mod>` garde les réglages du joueur.

## Préparation (jeu fermé)
1. Copier `BepInEx\LogOutput.log` dans `BepInEx\csr_debug\` (sauvegarde du journal précédent).
2. Dans `BepInEx\config`, vérifier que les anciens fichiers de réglages des plugins sont présents (ceux de la partie
   précédente, avant ce changement) et qu'**aucun** fichier `fr.kiwisavage.castlestoryrework.*.cfg` n'existe, sauf celui
   de Météo.
3. Noter deux réglages déjà modifiés (exemple : une touche de Diag, un réglage de la brouette dans Logistique).
4. Installer les nouvelles DLL de tous les plugins **ensemble**.

## Premier lancement
- Journal attendu, une fois par plugin (IA, Logistique, Magique, Perf, Diag, et les nouveaux plugins s'ils avaient
  déjà un fichier) : `Réglages repris de l'ancien fichier … (gardé sous ….ancien) vers fr.kiwisavage.castlestoryrework.<mod>.cfg.`
- **Pas** de ligne `Plugin Logistique absent ou trop ancien` ni `Plugin Magique absent ou trop ancien`.
- Lignes `Patch OK` habituelles ; Logistique et Magique se chargent (échelles, brouettes, cristaux visibles dans une sauvegarde).
- F1 : les deux réglages notés ont gardé leur valeur.
- `BepInEx\config` : les nouveaux fichiers existent, les anciens sont devenus `….cfg.ancien`.
- Ctrl+F12 : le dossier du rapport contient les fichiers `fr.kiwisavage.castlestoryrework.*.cfg`, et la section
  « Réglages différents des valeurs par défaut » liste les réglages modifiés.

## Second lancement
- Plus aucune ligne `Réglages repris de l'ancien fichier`, ni `Migration : réglage repris`.

## Cas d'erreur (facultatif)
- Remettre une ancienne DLL de Logistique (0.1.1) avec la nouvelle IA : Logistique ne se charge pas, et le journal de
  l'IA dit `Plugin Logistique absent ou trop ancien` (le Chainloader de BepInEx signale la dépendance manquante). Remettre ensuite la
  nouvelle DLL.

Après la partie : copier `LogOutput.log` dans `BepInEx\csr_debug\guid.log`.

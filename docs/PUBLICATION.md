# Publication des mods

Trois paquets : **CastleStoryRework_AI**, **CastleStoryRework_Perf**, **CastleStoryRework_Diag**, publiés sur
Thunderstore (communauté `castle-story`), GitHub Releases et Nexus Mods (https://www.nexusmods.com/games/castlestory).
Toutes les plateformes renvoient les bugs vers un seul endroit : les issues GitHub
(modèles dans `.github/ISSUE_TEMPLATE/`).

## Contenu d'un paquet (`mods/<Mod>/publication/`)

| Fichier | Rôle |
|---|---|
| `manifest.json` | Format Thunderstore : `name` (`[A-Za-z0-9_]`), `version_number` (= `Plugin.Version`), `description` (250 caractères au plus), `website_url`, `dependencies`. |
| `README.md` | Anglais puis français : fonctions, installation, réglages, compatibilité, signaler un bug. |
| `CHANGELOG.md` | Court, pour les joueurs. Le journal technique reste `docs/CHANGELOG.md`. |
| `icon.png` | 256×256, généré par `python outils\Generer-Icones.py`. |

La DLL `CastleStoryRework.<Mod>.dll` est ajoutée à la construction (phase 5 : `outils\Construire-Paquets.ps1`, à écrire).

## Suivi intégré aux plugins (`mods/Commun/Rapport.cs`)
- Ligne d'en-tête dans `BepInEx\LogOutput.log` : mod, version, version du jeu, BepInEx, DLL CSR installées
  (avertissement si une DLL est en double ou si le jeu n'est pas en v1.8.8).
- **Ctrl+F12** : dossier `BepInEx\rapports\<date>` (rapport.txt + journaux + réglages), à joindre au ticket.

## Checklist de sortie (tenue par le chef de projet)

Pour chaque mod publié :
- [ ] Testé en jeu par l'utilisateur sur une copie **non patchée** du jeu (sans `Appliquer-Patchs.ps1`) avec seulement
      BepInEx et les DLL du paquet : le journal contient les `Patch OK` / `Patch Lua OK`, aucun `ÉCHEC`.
- [ ] `Plugin.Version` incrémentée ; même version en tête de `mods/<Mod>/publication/CHANGELOG.md` et dans
      `manifest.json` ; entrée détaillée dans `docs/CHANGELOG.md`.
- [ ] README à jour (fonctions, touches, compatibilité, conflits connus).
- [ ] Relecture du `code-reviewer` faite, constats bloquants corrigés.
- [ ] Ctrl+F12 testé : dossier créé, `rapport.txt` complet.
- [ ] **Chaîne BepInExPack vérifiée** sur https://thunderstore.io/c/castle-story/ (aujourd'hui supposée
      `BepInEx-BepInExPack-5.4.2305`, non confirmée).
- [ ] Adresse du dépôt GitHub confirmée dans `website_url` et les README (aujourd'hui supposée
      `https://github.com/KiwiSavage/CastleStoryRework`).
- [ ] Paquet construit : uniquement nos DLL, `.md`, `.json` et `.png` — aucun fichier du jeu, aucun `.lua`.
- [ ] Import local dans r2modman ou Gale : le jeu démarre avec le mod.
- [ ] **Accord explicite de l'utilisateur** avant chaque mise en ligne (Thunderstore, GitHub Release, Nexus) et
      avant chaque `git push`.

## Questions ouvertes
- Menu F1 : aucun ConfigurationManager n'est publié pour Castle Story sur Thunderstore. Option : publier notre copie
  (`mods/ConfigManager`, LGPL, noms français) comme 4ᵉ paquet avec le lien vers ses sources.
- Sauvegardes : comportement d'une partie contenant des objets `Csr*` (échelles, brouettes, cristaux, portails) chargée
  sans le mod IA — à tester, puis à préciser dans le README.

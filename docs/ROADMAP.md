# Feuille de route

Depuis le 20/12/2026, la feuille de route vit sur GitHub ; ce fichier n'en garde que le résumé.

- **Projet** : « Castle Story Rework – Roadmap » (états : In review, Todo, Waiting for answer, Design, In progress
  — trois au plus —, Needs in-game test, Done ; champs Mod et Priority ; vues By milestone, Board, To test) : https://github.com/users/KiwiSavage/projects/1
- **Milestones** (une étape par mod ou par chantier) : https://github.com/KiwiSavage/CastleStoryRework/milestones
- **Issues** : une par chantier ; les questions encore ouvertes ont l'étiquette `question`.
- **Décisions prises** : `docs/DECISIONS.md` (historique, anciennement `QUESTIONS.md`). L'ancienne feuille de route
  détaillée (354 lignes) reste dans l'historique git, au commit `d41492c`.

Tenue par l'agent chef-de-projet (voir `.claude/agents/chef-de-projet.md`) : une demande de l'utilisateur devient une
issue (étiquette de mod, milestone, place dans le projet), qui renvoie à sa fiche `docs/design/` et à son protocole
`docs/tests/`.

## Cycle en cours

- Publiés : Smarter Bricktrons 0.43.0, Logistics 0.2.0, Arcane 0.3.1, Weather 0.2.0, Performance 0.10.0,
  Diagnostics 0.15.0, Complete Pack 0.3.2 (versions et liens : `VERSIONS.md`).
- Codés, en attente du test en jeu : Farming, Enemies, Rival et Wardrobe 0.1.1 ; dans Logistics, le pont-levis, la
  herse, les rails et les wagons (version d'essai seulement, `-p:Essai=true`).

## Milestones

| Milestone | Issues |
|---|---|
| Logistics – drawbridge, portcullis, rails | #23 pont-levis et herse, #24 rails et wagons, #25 points non revus |
| Farming – first release | #26, question #40 |
| Enemies – first release | #27, question #41 |
| Rival – first release | #28, question #42 |
| Wardrobe – first release | #29, question #43 |
| Weather – next steps | #30 lots de la suite à confirmer, #31 idées suivantes |
| Autosave – new mod | #32 |
| Localization EN/FR | #33 réglages F1 en anglais |
| Later | #35 rails V2, #36 nom anglais de l'abri à brouettes, #37 mémoire au-delà du tas, #38 boss de vague |
| (sans milestone) | #34 fabrication pièce par pièce (Arcane) ; questions #39 (Arcane), #45 (partie du 16/12) |

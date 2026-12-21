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

- Publiés le 21/12/2026 : Smarter Bricktrons 0.43.1, Logistics 0.2.2, Arcane 0.3.3, Wardrobe 0.1.2 (première
  mise en ligne, Nexus n° 12) et Complete Pack 0.3.4 ; déjà en ligne : Weather 0.2.0, Performance 0.10.0,
  Diagnostics 0.15.0 (versions et liens : `VERSIONS.md`).
- Codés, en attente du test en jeu : Farming, Enemies et Rival 0.1.1 ; dans Logistics, le pont-levis, la
  herse, les rails et les wagons (version d'essai seulement, `-p:Essai=true`).
- Suite de Wardrobe : apparence des outils et des sacs (#65, socle `OutilsSacs.cs` seulement).

## Milestones

| Milestone | Issues |
|---|---|
| Logistics – drawbridge, portcullis, rails | #23 pont-levis et herse, #24 rails et wagons, #25 points non revus |
| Farming – first release | #26, question #40, #61 message de refus et propriétaire du resemis |
| Enemies – first release | #27, question #41 |
| Rival – first release | #28, question #42, #62 victoire au cristal et emblème |
| Wardrobe – next version | #65 apparence des outils et des sacs (Wardrobe – first release clos le 21/12/2026) |
| Weather – next steps | #30 lots de la suite à confirmer, #31 idées suivantes |
| Autosave – new mod | #32 |
| Localization EN/FR | #33 réglages F1 en anglais, #52 et #53 relecture des textes anglais |
| Later | #35 rails V2, #37 mémoire au-delà du tas, #38 boss de vague |
| Arcane – next version | question #39 (mage bâtisseur : ateliers) |
| Smarter Bricktrons – next version | #63 évènements communs « bloc terminé » et « ressource déposée » |
| Bugs and test feedback | question #45 (partie du 16/12, plantage au chargement), #72 reprise d'une pièce de mage au râtelier, #73 NullReferenceException au clic droit groupé |

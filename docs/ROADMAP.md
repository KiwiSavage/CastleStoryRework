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

- Publiés le 21/12/2026 au soir (PR #75) : Smarter Bricktrons 0.43.2, Logistics 0.2.3, Arcane 0.3.4,
  Performance 0.11.0, Weather 0.2.1, Wardrobe 0.1.3 et Complete Pack 0.3.5 ; Diagnostics 0.15.0 inchangé (versions et
  liens : `VERSIONS.md`). **Tout ce lot est non testé en jeu** : publié avant le test, à la demande de l'utilisateur,
  pour que l'invité puisse tester le multijoueur depuis Thunderstore (`docs/DECISIONS.md`, 21/12/2026).
- Prochaine étape : la partie à deux sur cette publication (#82 : chantiers Bâtir, fluidité et corps chez l'invité,
  échelles, portails, Bricktron enterré, points de la Garde-robe), puis l'analyse des journaux de l'hôte **et** de
  l'invité. Les régressions éventuelles passent avant tout nouveau chantier.
- Points de relecture laissés ouverts : poids du lien des portails (#83, seulement si les Bricktrons boudent encore le
  portail), rechargement de la barre des tâches au-delà de 18 chantiers (#84), bandeaux sur écran très étroit (#85).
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
| Later | #35 rails V2, #37 mémoire au-delà du tas, #38 boss de vague, #85 bandeaux sur écran très étroit |
| Arcane – next version | question #39 (mage bâtisseur : ateliers, tranché en partie par Arcane 0.3.4), #72 reprise d'une pièce de mage au râtelier, #83 poids du lien des portails |
| Smarter Bricktrons – next version | #63 évènements communs « bloc terminé » et « ressource déposée », #73 NullReferenceException au clic droit groupé, #84 barre des tâches au-delà de 18 chantiers |
| Bugs and test feedback | #82 test multijoueur de la publication du 21/12, question #45 (partie du 16/12, plantage au chargement) |

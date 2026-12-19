# Agriculture (mod « Agriculture »)

Statut : fiche de design, V1 à implémenter. Plugin de contenu `fr.kiwisavage.castlestoryrework.agriculture` (dossier
`mods/Agriculture/`), dépendant de l'IA comme Logistique et Magique. Demande : `docs/ROADMAP.md`, « Prochaine mise à jour ».

## Problème / objectif joueur

- **Avant** : les plantes de la carte ne repoussent jamais. Dans une longue partie, la fibre (cordes, arcs, échelles,
  certains plans) s'épuise : le joueur ratisse toute l'île avec des zones de récolte, puis il est bloqué. Il n'a aucune
  activité « de fond » pour ses Bricktrons au repos.
- **Après** : le joueur trace un **champ** près du château. Ses Bricktrons le sèment, les pousses grandissent à vue d'oeil
  (plus vite sous la pluie), puis une zone de récolte ordinaire ramasse la fibre. Une ressource renouvelable, lisible,
  pilotée comme le reste du jeu (zones et plans, sans ordre direct).

## Comportement d'origine (sources)

- Plantes : `PlantRegistry` tient position, type et croissance (0 à 1) ; `Add(p, type, growth)` et `AddOrGrow` existent
  mais ne sont appelés qu'au chargement et par l'éditeur (`notes/decompiled/firstpass-full/Brix.Engine.Nature/PlantRegistry.cs:53-98`).
  Elles sont sauvegardées en JSON (x, y, z, s = croissance, t = type) (`PlantRegistry.cs:26-41`). `FillMap` ne les place
  que sur l'herbe (bloc 2) (`PlantRegistry.cs:189-199`). Casser une plante donne 2 garnottes `RawFiber` (`PlantRegistry.cs:161-179`).
- Variantes visuelles : 4 tailles selon la croissance, 5 maillages, 24 rotations (`Brix.Engine.Nature/PlantData.cs`,
  `PlantVariation.cs`).
- Récolte : `NatureHarvestGoal` (but stockable) exige `Profession.CanCollectPlants()` (`Brix.Game.AI/NatureHarvestGoal.cs:94`),
  frappe la plante puis appelle `NatureRegistry.HarvestAt` (`:146-155`) ; rendement `RawFiber` ×2, animation Harvest
  (`Brix.Engine.Nature/NatureData.cs`). Zone de récolte : `HarvestProject`, drapeau `NatureType.plant` basculé par
  `ToggleNatureTypeFlag` (`Brix.Game.AI/HarvestProject.cs`, `Info/Lua/.../GameMenu.lua:1668-1690`).
- Réseau : `NatureRegistry` n'a que des ClientRpc de **retrait** (RemoveNatureAt, DamageAt, BreakAt, HarvestAt) ;
  **aucun message pour ajouter ou faire pousser** une plante (`Brix.Engine.Nature/NatureRegistry.cs`).
- Les Bricktrons ne mangent pas ; l'endurance n'existe que pour les soldats qui parent (`Builder.UsesStamina`,
  `Brix.Game.AI/Builder.cs:51` ; `ProjectileWeapon.HasEnoughStamina`, `:69-71`).

## Comportement visé — V1 (fibre renouvelable)

1. **Plan « Champ »** (`Blueprints.CsrChamp`), dans la barre de construction, catégorie des structures, débloqué d'office.
   Clone d'un plan d'une case au sol (base : un plan de bloc plein 1×1, rendu fantôme habituel). Le joueur le trace en
   rectangle comme des blocs. Pose valide seulement **sur un bloc d'herbe ou de terre** à ciel ouvert, case libre
   (pas de plante, d'arbre ni de bloc au-dessus) ; sinon fantôme rouge (validateur `Obstructed`, comme les autres plans).
2. **Semis** : chaque case est un plan qui demande **1 fibre** (la graine). Les bâtisseurs l'apportent par le
   `BuildGoal` ordinaire (même priorité, même rangement). À la livraison (`Blueprint.OnReceivedNewItem`, déjà utilisé par
   `mods/Magique/Capacites.cs:7-11`), le plan disparaît **sans poser de bloc** et l'hôte plante une pousse
   (`PlantRegistry.Add`, croissance 0,05, type de plante tiré parmi ceux du biome). Le bloc d'herbe/terre reste.
3. **Pousse** : toutes les `IntervallePousse` secondes, l'hôte fait grandir les **pousses semées** (pas les plantes
   sauvages) de `1 / DureePousse × intervalle` jusqu'à 1. Les 4 tailles du jeu donnent les stades visibles
   (pousse, jeune, adulte, mûre). Une plante n'est récoltable que **mûre** (croissance 1) ; avant, la zone de récolte
   l'ignore.
4. **Météo** (si le mod Météo est présent et actif) : pluie et orage ×`BonusPluie`, neige = pousse arrêtée, brouillard
   sans effet. Sans Météo : vitesse de base.
5. **Récolte** : par une zone de récolte avec le drapeau « plantes » (rien de neuf). Rendement `RecolteChamp` fibres
   (2 par défaut, comme le jeu). Après récolte, la case est libre : si `Resemer` est actif, le plan Champ se recrée
   automatiquement sur la case (la parcelle reste cultivée tant que le joueur ne la supprime pas).
6. **Suppression** : annuler le plan d'une case non semée rend la fibre déjà livrée (comportement normal des plans).
   Casser ou miner le bloc sous une pousse la détruit (comportement du jeu pour les plantes).
7. **Cas limites** : une pousse semée hors de portée d'un dépôt reste ; les Corruptrons ne ciblent pas les plantes ;
   sur Désert la pousse est ×0,5 et sur Hiver ×0,5 (`GameParam.GetBiomeType()`, `firstpass-full/GameParam.cs:470-490`) ;
   un champ ne s'étend pas tout seul.

## V2 (après validation de la V1)

- **Blé** : nouvelle ressource `CsrBle` (clone de garnotte `RawFiber`, teinte jaune), culture dédiée sur le même champ
  (choix de culture dans la fiche du plan ; maillage de plante existant, teinte).
- **Rations** : recette à l'atelier (numéro de recette Lua libre après 100/101 de Magique) : blé → ration. Une ration
  rangée dans un dépôt proche permet aux soldats de **regagner leur endurance plus vite** et de **soigner** lentement
  hors combat (`BricktronDamageReceiver.CurrentStamina` / `Heal`, `notes/map/Assembly-CSharp-firstpass.tsv:24475-24507`).
  Pas de faim, pas de pénalité : un bonus, jamais une corvée.
- **Épouvantail** (clone de mannequin d'entraînement) qui protège un champ des monstres du mod Ennemis.

## Réglages (F1, section « Agriculture »)

| Section | Clé | Défaut | Jeu d'origine | Plage | Portée |
|---|---|---|---|---|---|
| Agriculture | `Actif` | vrai | faux (plan Champ absent) | vrai/faux | H |
| Agriculture | `DureePousse` (s, semis à maturité) | 480 | 0 (pas de pousse) | 0-3600 | H |
| Agriculture | `IntervallePousse` (s entre deux tics) | 10 | 0 | 0-120 | H |
| Agriculture | `CoutGraine` (fibres par case) | 1 | — | 0-5 | H |
| Agriculture | `RecolteChamp` (fibres par plante mûre) | 2 | 2 | 1-6 | H |
| Agriculture | `Resemer` | vrai | faux | vrai/faux | H |
| Agriculture | `BonusPluie` (multiplicateur, 0 = ignorer Météo) | 1,5 | 0 | 0-4 | H |
| Agriculture | `MaxCasesSemees` (0 = illimité) | 400 | — | 0-5000 | H |

H = réglage de l'hôte, appliqué à toute la partie.

## Textes visibles

| Clé | FR | EN |
|---|---|---|
| Nom du plan | Champ | Field |
| Infobulle | Les bâtisseurs y sèment une fibre. La plante pousse puis se récolte avec une zone de récolte. | Builders sow one fibre here. The plant grows, then harvest it with a harvest zone. |
| Pose refusée | Il faut de l'herbe ou de la terre à ciel ouvert. | Needs open grass or dirt. |
| Plafond atteint | Trop de cases semées. | Too many sown plots. |

## Multijoueur, sauvegardes, performances

- **Hôte** : semis, pousse et resemis sont décidés par l'hôte. Le jeu n'ayant aucun RPC d'ajout ni de croissance de
  plante, un message UNet propre (n° **9433**, à côté de 9431 Logistique et 9432 Météo) envoie aux clients
  « plante ajoutée / croissance changée » par lots (une fois par tic, seulement les cases modifiées). Un client qui
  rejoint reçoit l'état via la sauvegarde/synchronisation de la carte, puis un lot complet des pousses semées.
- **Sauvegardes** : les plantes et leur croissance sont déjà sauvées par `PlantRegistry`. Il faut en plus la **liste des
  cases semées** (pour ne pas faire pousser les plantes sauvages, et pour le resemis) : données à part
  (`SetSaveData("csr_agriculture", …)` côté Lua ou fichier compagnon), lues au chargement. Sans le mod, la sauvegarde
  se charge : les pousses restent des plantes normales figées, les plans `CsrChamp` non construits sont ignorés
  (vérifier qu'ils ne bloquent pas le chargement, comme pour `CsrEchelle`).
- **Performances** : un tic toutes les 10 s, coût linéaire au nombre de cases semées (plafonné à 400) ; la mise à jour
  visuelle passe par `GameSignals.PlantChanged` (un rafraîchissement de chunk par case qui change de stade, pas à chaque tic).

## Journal attendu

- `Patch OK : Agriculture.OnReceivedNewItem` et `Agriculture : plan CsrChamp enregistré`.
- `Agriculture : 37 cases semées, 12 mûres (tic, Météo pluie ×1,5)` au plus une fois par minute.
- `Agriculture : 37 cases semées rechargées` au chargement.

## Critères d'acceptation

1. Le plan « Champ » apparaît dans la barre de construction ; il est vert sur l'herbe, rouge sur la pierre ou sous un bloc.
2. Un rectangle de 5×5 cases est semé par les bâtisseurs : chaque case consomme 1 fibre et laisse une petite pousse, aucun bloc posé.
3. Les pousses passent visiblement par plusieurs tailles et sont toutes mûres en environ 8 minutes (défaut) par temps sec.
4. Avec Météo : sous la pluie, la maturité arrive nettement plus tôt (environ 5 min 20 s) ; sous la neige, les tailles ne bougent plus.
5. Une zone de récolte « plantes » sur le champ ne prend que les plantes mûres et rapporte 2 fibres chacune au dépôt.
6. Avec `Resemer` actif, chaque case récoltée redevient un plan Champ et est ressemée.
7. Les plantes sauvages autour du champ ne grandissent pas et ne repoussent pas.
8. Sauvegarder pendant la pousse puis recharger : mêmes tailles, la pousse reprend ; le journal affiche les cases rechargées.
9. En multijoueur, un client voit les pousses apparaître et grandir en même temps que l'hôte.
10. Avec `Actif` = faux : plus de plan Champ, aucune pousse ne grandit ; la partie est celle du jeu d'origine.
11. Sans le plugin Agriculture, une sauvegarde contenant des champs se charge sans erreur.

## Risques

- Plan sans bloc à poser : le `BuildGoal` attend un voxel au bout ; intercepter la livraison doit éviter qu'un bloc
  fantôme reste « en cours » (à valider dès le premier prototype, sinon passer par un plan de type objet).
- Rafraîchissement de chunk à chaque changement de stade : à mesurer sur 400 cases.
- La zone de récolte doit ignorer les pousses non mûres : filtre à ajouter dans `NatureHarvestGoal` (patch Harmony).

## Questions ouvertes

1. Graine = 1 fibre, ou semis gratuit ? *Recommandation : 1 fibre (gain net de +1 par cycle, décision lisible, aucun
   ravitaillement infini).*
2. Récolte par zone de récolte existante ou automatique dès maturité ? *Recommandation : zone existante, cohérent avec le
   contrôle indirect ; automatique en option plus tard.*
3. Faut-il faire repousser aussi les plantes sauvages (sans champ) ? *Recommandation : non en V1 ; éventuel réglage V2
   « repousse sauvage », désactivé par défaut.*
4. Nourriture pour les Bricktrons (faim) ? *Recommandation : jamais d'obligation ; seulement un bonus de soldats (rations V2).*
5. Le champ doit-il exiger de la terre labourée (bloc spécial) ? *Recommandation : non, herbe ou terre suffisent ; pas de nouveau bloc.*

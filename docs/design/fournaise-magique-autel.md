# Fournaise magique : autel à cristal flottant

Plugin : **Magique**. Clés conservées : `Blueprints.CsrFournaiseMagique` → `<fabrique résultat>.CsrFournaiseMagique`
(sauvegardes conservées). Implémentation : `mods/Magique/FournaiseAutel.cs` (0.1.1), appelée par
`FournaiseMagique.Create` (`mods/Magique/FournaiseMagique.cs:86-101`).

## Problème / objectif joueur
Retour joueur : « la structure n'a rien de magique, et on voit des lingots en cours de fabrication alors que ce sont des
cristaux ». Puis, une fois l'autel en place : « quand elle produit il y a juste une lueur bleutée, il faudrait un peu plus
de magie avec des lucioles » (`docs/CHANGELOG.md:44,49`).
Objectif : reconnaître la fournaise magique d'un coup d'œil (plan, chantier, construite, au travail) et **voir** les
cristaux se purifier, sans rien changer à son fonctionnement (soufre, recette, ouvrier, vidage).

## Comportement d'origine (sources)
- Avant 0.1.1 : copie complète de la fournaise (plan + objet), matières teintées en bleu, 5 cristaux `RawBlueCrystal`
  collés dessus (`FournaiseMagique.cs:295-368`, `AddCrystals` et `Tint`, gardés pour `FournaiseAutel = false`).
- Lingots : `Furnace.RefreshIngots` → `FurnaceRecipeDisplay.Set(fer, verre, file)` ; SyncVar `ingots` (x = fer,
  y = verre, z = file) répliquée à tous ; `SwitchMats` réactive `blueprints[i].gameObject` et change sa matière, sans
  toucher à `Renderer.enabled` ; tout est caché pour une faction non alliée
  (`notes/decompiled/firstpass-full/FurnaceRecipeDisplay.cs:22-101`). Pour la fournaise magique fer = verre = 0 : on
  voyait autant de lingots « plan » que de commandes.
- Feu : `FurnaceEffects.BurnForSeconds` depuis `Furnace.OnProcess` (hôte seulement), animateur, particules, sons
  `Furnace_InProgress_Start/Stop` (`firstpass-full/Brix.Game.Components/FurnaceEffects.cs:16-50`).

## Comportement visé
**Principe** : l'objet cloné garde tous ses composants (`Furnace`, `CraftingStation`, `Recepteur`, `VolumeDataComponent`,
`BoxCollider`, cases d'accès, `FurnaceRecipeDisplay`, `FurnaceEffects`). Tous ses rendus sont neutralisés
(`ApparenceMagique.MasquerOrigine` : maillage vide sur chaque `MeshFilter`/`SkinnedMeshRenderer`, sinon `enabled = false`
et émission coupée). Le maillage vide résiste à `SwitchMats`, qui réactive les objets lingots : **plus aucun lingot ne peut
réapparaître**. Un enfant `CsrAutel`, construit par le code, porte la nouvelle apparence.

**Géométrie** (origine au bas de la boîte, au centre ; empreinte = celle de la fournaise, environ 2 × 3 cases, lue sur le
`BoxCollider` et écrite dans le journal ; rien ne dépasse 3,0 de haut) :
| Élément | Forme | Dimensions (blocs) | Matière |
|---|---|---|---|
| Dalle | pavé sur toute l'empreinte, marge 0,05 | h 0,15 | pierre du jeu |
| Socle | cylindre 20 côtés, légèrement évasé | rayon r = (petit côté − 0,2)/2, h 0,5 | pierre du jeu |
| Rebord | anneau sur le socle | épaisseur 0,12, h 0,1 | pierre du jeu |
| Piliers ×4 | aux diagonales, à 0,25 du bord, penchés de 10° vers l'extérieur, tournés de 37° l'un après l'autre | h 1,5 / 1,25 / 1,6 / 1,35 ; section ≈ 0,26 | cristal brut |
| Cristal central | maillage `RawResources.RawBlueCrystal` ×2,75 | h 0,5 à 1,2, centre vers 2,2, sommet ≤ 2,94 | cristal brut |
| Cuvette | N emplacements en cercle (rayon r/2) sur le socle, N = lingots de la fournaise source, 6 au plus (3 si illisible) | cristal ×0,6 | cristal brut |

- **Pierre** : matière partagée du bloc `Blocks/Stone_Brick` (puis `Stone_DoubleBrick`, `Stone_Column_Middle`,
  `Stone_Arch`), UV ramenés dans sa zone d'atlas ; repli : texture de pierre générée `CsrPierre` grise
  (0,70 ; 0,67 ; 0,61) (`ApparenceMagique.cs:260-318`). Jamais une matière de la fournaise (lueur orange du foyer,
  `docs/CHANGELOG.md:63`).
- **Piliers** : maillage `RawBlueCrystal` étiré en hauteur (choix de l'utilisateur) ; repli accepté : prisme hexagonal
  effilé procédural avec la matière du cristal (c'est ce que fait 0.1.1, `FournaiseAutel.cs:113-126`).
- **Couleurs** : cristal brut = matière du jeu ; cristal purifié = couleur `Lerp(brut, (0,85 ; 0,97 ; 1), 0,55)` et
  émission (0,25 ; 0,55 ; 0,85), mêmes valeurs que l'objet produit (`FournaiseMagique.cs:234-236`) ; lumière
  (0,45 ; 0,7 ; 1) ; étincelles (0,6 ; 0,85 ; 1) → (0,3 ; 0,6 ; 1).

**États**
| État | Rendu |
|---|---|
| **Plan fantôme** (menu, pose) | Même silhouette (dalle, socle, rebord, piliers, cristal central à sa hauteur), tout en matière fantôme du plan `Furnace`. Ni lumière, ni animation, ni cuvette, ni lucioles. |
| **En construction** (plan posé, matériaux en cours) | Comme le plan fantôme : c'est le plan du jeu qui se remplit, le modèle construit apparaît à la transformation (`Blueprint.MorphToObject`). |
| **Construite, à l'arrêt** (file = 0) | Cristal central qui flotte (±0,06, période 3 s) et tourne à 8°/s ; lumière fixe, intensité 0,4, portée 5 ; cuvette vide ; aucun feu, aucun son de feu. |
| **En marche** | Un cristal brut par commande en file (6 au plus, alliés seulement). Le premier (« en cours ») s'éclaircit de la teinte brute à la teinte purifiée et grossit jusqu'à ×1,4 selon l'avancement `(t − début)/(burnUntil − début)` (boucle de 4 s si `burnUntil` est illisible). Cristal central : 30 → 90°/s selon l'avancement. Lumière : pulse à 1 Hz entre 0,6 et ≈ 2,2. Lucioles (`FournaiseLucioles`, 6) en spirale montante du fond de la cuvette au cristal central (2,6 s par tour). Étincelles aspirées de la cuvette vers le cristal, 10 → 30 par seconde. |
| **Cristal produit** (la file baisse à la fin d'un cycle) | Éclat de 12 étincelles sur le cristal en cours, gerbe de 24 au cristal central, éclair de lumière (+3, s'éteint en 0,5 s). Pas d'éclat pour une commande annulée ni si la fournaise cesse d'être alliée. |

- « En marche » = `FurnaceEffects.burning` (tenu par les préfixes ci-dessous) ; sur un client (`BurnForSeconds` n'y est
  jamais appelé) ou si les patchs manquent : file > 0.
- Feu, particules, animateur et sons `Furnace_InProgress_*` coupés **uniquement** sur l'autel : préfixes sur
  `FurnaceEffects.StartBurning/StopBurning`, actifs si les deux sont posés et si l'objet porte `FournaiseAutelAnim`.
- Sélection, menu, cases d'accès, ouvrier, soufre, vidage : inchangés (collider et volume d'origine).

## Réglages (F1, plugin Magique, section `Apparence magique`)
La fournaise magique n'existe pas dans le jeu d'origine : la valeur « d'avant » rétablit l'apparence CSR antérieure.
| Clé | Défaut | Valeur « d'avant » | Plage | Prise en compte |
|---|---|---|---|---|
| `FournaiseAutel` | `true` | `false` (fournaise teintée + 5 cristaux) | bool | prochain lancement (figé à la première lecture, plan et objet identiques) |
| `FournaiseLumiere` | `true` | `false` | bool | immédiate |
| `FournaiseLucioles` | `6` | `0` | 0-12 | immédiate |

## Textes visibles
Aucun nouveau texte en jeu (l'icône du menu de construction est redessinée en autel, `docs/CHANGELOG.md:64`).
Descriptions F1 : celles de `mods/Magique/Plugin.cs:57-65`.

## Multijoueur, sauvegardes, performances
- **Tous les clients qui ont Magique** voient l'autel, la cuvette (SyncVar `ingots`), la rotation rapide, la pulsation
  et les lucioles. **Hôte seulement** : avancement exact du cristal en cours et éclat de fin (`burnUntil` n'existe que
  chez l'hôte) ; un client voit une boucle de 4 s, et son éclat suit l'arrivée d'un cristal terminé (0.2.0 ; pas
  d'éclat au premier relevé, quand il rejoint ou charge une partie où l'autel en contient déjà). `FournaiseAutel` doit être identique chez tous les
  joueurs (apparence seulement : le volume ne change pas).
- **Cristaux terminés** (0.2.0, décision utilisateur) : un postfixe de `Furnace.RefreshIngots`, limité à la fournaise
  magique, écrit dans la SyncVar `ingots` le nombre de cristaux purifiés terminés en attente de vidage (encodage
  `(−n, n, commandes)`, que la fournaise normale ne produit jamais). Chaque client qui a Magique les affiche sur
  l'autel ; la fournaise normale garde la SyncVar d'origine.
- **Sauvegardes** : clé, volume et composants sérialisés inchangés ; `FournaiseAutelAnim` n'a aucun champ sérialisé ;
  une fournaise magique déjà construite prend l'autel au chargement.
- **Performances** : 1 lumière ponctuelle sans ombre par fournaise ; 1 `Update` par fournaise (contrôle de la file toutes
  les 0,25 s, aucun `Find`/`GetComponent` par image) ; mouvement, étincelles et lucioles coupés hors champ
  (`Renderer.isVisible`) et hors fabrication ; maillages et matières partagés, deux matières propres par fournaise
  (cristal en cours, cristal purifié terminé `CsrCristalTermine`) ; lucioles créées à la première fabrication puis recyclées (12 au plus).

## Risques
- La matière fantôme est « la première trouvée » sur le plan `Furnace` : si c'est une matière de particule ou de
  lueur, le fantôme sera mal teinté. Vérifier visuellement (critère 1).
- `burnUntil` est un champ privé : si son nom change ou est illisible, avancement en boucle de 4 s (journalisé).
- Un seul des deux préfixes posé : feu d'origine gardé sur l'autel (avertissement), pour ne jamais laisser un feu
  allumé sans arrêt.
- Les lucioles dépendent du modèle nettoyé du portail (`PortailArche.NouvelleLuciole`) : même risque et même repli
  (voir `portail-magique.md`).

## Critères d'acceptation
1. Menu Structures : le plan fantôme montre dalle, socle rond, 4 piliers penchés et cristal central ; aucune forme de
   fournaise.
2. Le plan se pose aux mêmes endroits que la fournaise (mêmes cases rouges/vertes) ; journal
   `[Fournaise magique] autel construit sur « CsrFournaiseMagique » (plan, …, empreinte X × Z …)` puis `(objet, …)` avec
   la même empreinte.
3. Pendant la construction, on voit la silhouette fantôme de l'autel ; à la fin, l'autel en pierre grise (texture des
   blocs de pierre, pas d'orange) apparaît.
4. Construite et à l'arrêt : aucun feu, aucun lingot, aucun son de fournaise ; le cristal central flotte et tourne
   lentement, faible lueur bleue.
5. Recette « cristal purifié » lancée (soufre présent, ouvrier affecté) : autant de cristaux bruts sur le socle que de
   commandes (6 au plus), cristal central plus rapide, lumière qui pulse, lucioles en spirale, étincelles aspirées.
6. Le cristal en cours s'éclaircit et grossit jusqu'à la teinte du cristal purifié ; à chaque cristal produit, éclat et
   éclair ; annuler une commande ne fait aucun éclat.
7. Sélection, roue (cristal purifié seulement), ravitaillement en soufre et vidage du cristal purifié fonctionnent :
   journal `[Fournaise magique] état : … opérateur …` cohérent.
8. Journal : `[Fournaise magique] apparence figée pour cette session : autel de cristal`, `Patch OK : fournaise magique,
   StartBurning …` et `… StopBurning …`.
9. Une sauvegarde contenant une fournaise magique se charge sans erreur et l'affiche en autel.
10. `FournaiseLumiere = false` : plus de lumière, le reste continue ; `FournaiseLucioles = 0` : plus de lucioles ;
    `FournaiseAutel = false` puis relance : fournaise teintée avec cristaux.
11. Multijoueur (hôte + client avec Magique) : le client voit l'autel, la cuvette et la pulsation.
11 bis. Cristaux purifiés terminés et non vidés : visibles sur l'autel chez l'hôte et chez le client, leur nombre baisse
    au vidage ; journal `Patch OK : … RefreshIngots …`.
12. La fournaise normale est inchangée (feu, lingots, sons).
13. Aucune `Exception` liée à `CsrAutel`, `FournaiseAutelAnim` ou `[Fournaise magique]` dans `LogOutput.log` ; pas de
    baisse d'images visible avec 4 autels en marche.

## Décisions (0.2.0)
- Piliers : **prismes procéduraux, 4 piliers** (version 0.1.1 gardée telle quelle).
- Cristaux purifiés **terminés** : **affichés sur l'autel chez tous les joueurs**, par un patch de `RefreshIngots`
  limité à l'autel (voir Multijoueur).

## Questions ouvertes
- Faut-il un son « magique » en marche ? Aucun son adapté identifié dans le jeu ; proposé : silence (feu coupé).

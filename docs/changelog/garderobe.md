# Journal détaillé : Wardrobe

Page générée par `python outils/Generer-Versions.py` à partir de [docs/CHANGELOG.md](../CHANGELOG.md) (toutes les
entrées dont le titre nomme Wardrobe) : ne pas la modifier à la main. Version actuelle : **0.1.3**.
Résumé pour les joueurs : [CHANGELOG de publication](../../mods/Garderobe/publication/CHANGELOG.md) ; versions et
liens « comparer » : [VERSIONS.md](../../VERSIONS.md#wardrobe).

## Wardrobe 0.1.3 — points des invités en multijoueur

Retour de l'utilisateur du 21/12/2026 : « la collecte de points ne fonctionne pas en multijoueur ».

- Cause : les blocs terminés (`Blueprint.MorphToObject`), les dépôts de ressources (`CompoundRecepteur.AddRessource`) et
  les vagues (`_OnRemoveRaid`) ne se voient que chez l'hôte, et n'y étaient crédités qu'à la faction de l'hôte. Un invité
  ne gagnait que les aubes, les cristaux et la victoire de Conquête. Journal de l'hôte de cette partie : 109 points
  comptés normalement (55 blocs, 54 ressources).
- Nouveau `GarderobeNet.cs` : l'invité s'annonce à l'hôte (message n° 9442, vide), l'hôte répond puis lui envoie ses
  événements au plus une fois par seconde (n° 9443 : positions des blocs, unités déposées, vagues). L'invité les crédite
  avec ses propres réglages, son type de points et ses plafonds. Rien n'est envoyé à une connexion non annoncée. Le
  n° 9441 reste réservé aux apparences.
- Ressources d'un invité : le stock commun (`FactionStorage`) ne contient que les palettes du joueur local ; l'hôte lit
  donc `Recepteur.SetResourceAdded` sur les palettes de la faction de l'invité (une fois par objet et par jour).
- Les réglages de l'hôte (`Activer`, barème) ne changent rien aux points des invités. Joueurs d'une même faction : chacun
  est payé. Vagues : tous les joueurs annoncés, sauf les spectateurs.
- Hôte sans Wardrobe 0.1.3 : après 75 s, avertissement dans le journal et bandeau chez l'invité.
- Tous les joueurs doivent avoir la 0.1.3, l'hôte compris. **Non testé en jeu.**
- À observer, à deux : chez l'hôte, `réseau : la connexion n° … a la Garde-robe` puis `faction « … »` ; chez l'invité,
  `réseau : l'hôte envoie les points…`, et ses points montent quand SES Bricktrons terminent un bloc ou déposent une
  ressource, et à chaque vague repoussée ; ceux de l'hôte ne montent pas pour le travail de l'invité (factions séparées).

### Annonce « Assez de points pour débloquer »

Demande de l'utilisateur du 21/12/2026 : « Il faudrait un message pour dire que j'ai obtenu assez de points pour
débloquer une personnalisation de la garde-robe ».

- L'annonce existait (« Nouvel objet abordable », 4 s), mais elle passait inaperçue. Elle ne regardait que la voie du
  mode en cours : avec `ReserveCommune`, l'autre voie n'était jamais annoncée. Un gain de vague, de cristal ou de victoire
  arrivé juste après la remplaçait. Le texte ne disait pas quoi faire.
- `Points.SignalerAbordables` (après chaque gain, hôte ou invité) contrôle les deux voies. Elle annonce une fois chaque
  palier qui devient abordable : « Assez de points pour débloquer : Chapeau… (palier 2, voie Invasion), ouvrez la
  garde-robe ». Un palier redevenu trop cher (réserve commune dépensée dans l'autre voie) est réarmé. Rien au chargement
  des points ni avec `ToutDebloquer`.
- `Bandeau` : annonce prioritaire de 8 s. Les gains qui arrivent pendant qu'elle est affichée attendent le bandeau groupé
  suivant, au lieu de la remplacer.
- **Non testé en jeu.** À observer : la ligne `Palier N de la voie … abordable` au journal, au moment où le bandeau
  s'affiche.

Relecture générale du 21/12/2026 (usage par le plus grand nombre) : nouveau `Commun/Ecran.cs` (échelle = hauteur de
l'écran / 1080, entre 0,75 et 2, et une rangée par plugin pour les bandeaux du haut de l'écran).
- Bandeau des annonces : rangée lue dans `Commun.Ecran` (même place qu'avant, 86 px à 1080p).

## Complete Pack 0.3.5 — Smarter Bricktrons 0.43.2, Wardrobe 0.1.3, Arcane 0.3.4, Logistics 0.2.3, Performance 0.11.0, Weather 0.2.1

- Dépendances `KiwiSavage-CastleStoryRework_SmarterBricktrons-0.43.2`, `KiwiSavage-CastleStoryRework_Wardrobe-0.1.3`, `KiwiSavage-CastleStoryRework_Arcane-0.3.4`,
  `KiwiSavage-CastleStoryRework_Logistics-0.2.3`, `KiwiSavage-CastleStoryRework_Performance-0.11.0` et `KiwiSavage-CastleStoryRework_Weather-0.2.1`, tableau du README, liens de la source du ConfigManager au tag
  `pack-v0.3.5`.

## Wardrobe 0.1.2 — fenêtre de la garde-robe, bouton « Il manque N points », chapeaux d'Halloween en casque, « Tout retirer (tous) », paliers par mode, socle des variantes d'outils et de sacs

Décisions de l'utilisateur du 20/12 sur les questions de #43 : « bouton grisé » et « en casque ».

- `GarderobeRoue` : le bouton « Débloquer » était déjà grisé par sa condition (`Condition_CsrGarderobe_Abordable`, clé
  `accept` de `PieContenu.GetButtonData`) ; son titre disait encore « Débloquer le palier N (prix) ». Il affiche
  maintenant « Il manque N points » (texte prévu par la fiche), l'infobulle gardant le palier, son prix et son contenu.
- `Apparence.CacherTete` : sous la citrouille, l'œil géant et la tête d'extraterrestre (`Chapeau.Replie`), le maillage de
  la prise de tête passe en `ShadowCastingMode.ShadowsOnly` (ombre gardée, maillage invisible). Le brouillard de guerre
  (`GripSocket.AdjustFactionVision`) ne touche qu'à `Renderer.enabled` : pas de conflit. Le réglage d'origine est remis
  quand le chapeau change, est caché (casque de métier, brouillard), quand la garde-robe est coupée et avant que la
  réserve d'objets reprenne le Bricktron (`Supprimer`). Jamais appliqué au `SkinnedMeshRenderer` du corps entier.
- Points à observer : la tête ne dépasse plus des trois chapeaux, et réapparaît dès qu'on change de chapeau ou que le
  Bricktron devient chevalier ; le titre du bouton « Débloquer » suit le total de points.

- `BoutonTitre` (retours du 20/12 : « à la place du rouage, l'icône du mod, le cintre et le pantalon en noir » ; capture du
  menu Options en partie, où le bouton s'affichait en grand titre) :
  - `RemplacerIcone` : toute `Image` de la copie autre que le fond du bouton reçoit `Ressources.Silhouette("garderobe_64")`
    (couleurs au noir, transparence gardée, faite une fois) ; la ligne « Bouton « Garde-robe » ajouté » nomme l'image remplacée ;
  - `EstEntete` : le titre de colonne (`Reskin_HeaderLabel`, libellé `##mainmenu_options` en tête de « Left: Options ») a
    un `Button`, il était pris pour modèle ; il est maintenant exclu, le modèle est un vrai bouton (Réglages, Contrôles).
- À observer : icône noire dans chaque colonne (titre, Jouer, menu Échap, Options), bouton d'Options en jeu de la même
  allure que « Réglages » (son sous-titre et sa flèche, s'il en a, seront ceux du modèle).

### Fenêtre de la garde-robe (fiche V2, `docs/design/personnalisation-bricktrons.md`, critères 20 à 38)

Décisions de l'utilisateur : trois boutons d'ouverture (QV2-1), pause en solo (QV2-2), second clic de confirmation
(QV2-3), sacs de bonbons au palier 4 (QV2-4).

- `GarderobeFenetre` (nouveau) : fenêtre IMGUI centrée (900 × 760 au plus, échelle hauteur/1080 bornée à 0,75–2) :
  total de points, prochain palier et barre de progression, six cartes (débloqué / prochain abordable / prochain trop
  cher / verrouillé), miniatures avec infobulle, pastilles des 12 teintes et trois prénoms d'exemple au palier 1,
  bouton « Débloquer » puis « Confirmer (-prix) » pendant 5 s (`ConfirmerDeblocage`), « Il manque N points »,
  « Débloquez d'abord le palier N ». Le déblocage passe par `Points.Debloquer` (même message au bandeau et même ligne
  de journal que la roue). Textes refaits seulement quand le total, les prix, la langue ou la confirmation changent :
  pas d'allocation par image.
- Ouverture : (1) bouton « Garde-robe » dans le menu de la roue dentée du HUD, après « Muet » (`GameMenu.lua`,
  superposition, fonctions `CsrGarderobeOuvrir` / `CsrGarderobeBoutons` publiées par `Sources`) ; (2) bouton IMGUI en
  bas au centre du menu Échap du jeu (prefab C#, pas de Lua) : il ferme le menu (`InputModeController.ToggleMainMenu`)
  puis ouvre la fenêtre ; (3) bouton IMGUI en bas à gauche de l'écran titre : `TitleMenu.lua` n'est jamais chargé
  (`BackgroundMenu.lua` appelle `dofile("TestTitleMenu.lua")`, fichier absent), d'où l'IMGUI. Écran titre = pas de
  niveau prêt et ni `GameSignals.LoadingStarted` ni `LoadingGame` reçus (ces signaux sont remis à zéro au changement de
  scène). Réglages `BoutonEcranTitre` et `BoutonEnPartie`.
- Modale : voile noir à 55 %, clics et molette consommés ; canevas uGUI transparent (ordre 32000) au-dessus de
  l'interface du jeu pour arrêter ses clics et ceux du monde ; en partie, contexte de commandes « menu »
  (`InputModeController.ChangeInputToMenu`, comme le menu du jeu) ; préfixe Harmony sur `InputModeController.Update`
  (Échap, pause, modes) muet tant que la fenêtre est ouverte et jusqu'au relâchement d'Échap. Échap ferme la fenêtre
  seulement ; si le menu du jeu s'ouvre quand même à cause de cet Échap, il est refermé une fois. Fermeture automatique au
  changement de niveau, au retour au titre, au lancement d'une partie, si `Activer` passe à false ou si le menu du jeu
  s'ouvre par-dessus (F10).
- Pause (`PauseFenetre`, vrai par défaut) : la pause du jeu (`InputModeController.TogglePause`, celle du bouton du HUD),
  en solo seulement (jamais en multijoueur, que la fonction du jeu refuse aussi), retirée à la fermeture si c'est la
  fenêtre qui l'a mise et que le jeu est toujours en pause.
- `Miniatures` (nouveau) : miniatures 128 × 128 rendues à l'exécution (une par image, fenêtre ouverte) à partir des
  modèles et matériaux de la garde-robe, sur un calque libre, caméra et lumière temporaires loin sous la carte, fond
  transparent (double rendu blanc/noir), gardées en mémoire ; échec ou `MiniaturesRendues = false` : silhouettes
  incorporées (`repli_chapeau`, `repli_tete`, `repli_sac`, `repli_echarpe`). `Ressources` (nouveau) lit les PNG
  incorporés (`CsrGarderobe/<nom>.png`) et enregistre l'icône `CsrGarderobe` auprès de l'IA (`Icones.Enregistrer`).
- `Catalogue` : la fenêtre peut s'ouvrir à l'écran titre, fabriques du jeu vides. Le décalage du casque n'est plus
  mémorisé tant que `Accessories.Helmet` n'est pas lisible (`Chapeau.Locale` calculé à la demande depuis
  `PriseInverse`), et `AccessoireLisible` empêche de marquer « absents » les sacs du jeu lus trop tôt.
- Palier 4 : cinq sacs de bonbons d'Halloween (QV2-4), portés en main gauche.
- À observer : les trois boutons ouvrent la fenêtre ; aucun clic ne traverse vers le monde ou l'interface du jeu ; la
  pause solo est posée puis retirée ; Échap ferme la fenêtre sans ouvrir le menu du jeu ; les miniatures sont
  reconnaissables (orientation, lumière) ; journal : `Patch OK : InputModeController.Update (garde-robe …)`,
  `[Garde-robe] Fenêtre ouverte (…)`, aucun avertissement `[Garde-robe] miniature …` ni `image … introuvable`.

Suites de la relecture :
- `Plugin.Update` : `GarderobeFenetre.Tick` d'abord, puis chaque `Tick` dans son propre `try`, erreur journalisée une
  seule fois par fonction ; `Plugin.OnGUI` : une exception de la fenêtre la ferme (`Fermer(false)`, pause et contexte
  de commandes rendus) au lieu de se répéter à chaque image. Les textes de la fenêtre ne sont marqués prêts qu'après
  un `Refaire` réussi.
- `Catalogue` : à l'écran titre (`Sources.NiveauPret` faux), le matériau de secours d'un chapeau (shader introuvable,
  casque illisible) et un sac de bonbons incomplet ne sont plus mis en cache : la partie relit les vrais assets.
  `PremierObjet` parcourt les chapeaux avant les accessoires (le bandeau du palier 4 annonce la coiffe de vampire).
  `ContenuPalierEn`, inutilisé, est retiré.
- Échap de fermeture : le menu du jeu n'est surveillé que s'il n'était pas ouvert avant cet Échap, pendant que la
  touche est enfoncée puis 5 images après son relâchement (au plus 10 s). Fermeture par le menu F10 alors que la
  fenêtre avait mis la pause : la pause est retirée à la première image où le menu se referme (solo, même niveau).
- `Miniatures` : rendu sous une lumière ambiante grise uniforme, sans brouillard, les lumières de la scène (soleil)
  retirées du calque des miniatures ; tout est remis dans le `finally`.
- Fiche : pas d'infobulle sur le bouton de la roue dentée (`TooltipPath` renvoie aux tables d'infobulles du jeu),
  « un nouveau clic la ferme » retiré du critère 21, réglages des boutons « sans objet » pour le jeu d'origine.
- À observer en plus : miniatures à l'éclairage identique de jour, de nuit et dans le brouillard ; F10 pendant la
  fenêtre en pause puis fermeture du menu : la partie reprend ; chapeaux corrects en partie après une ouverture de la
  fenêtre à l'écran titre.

Suites du premier test en jeu (journal du 20/12, 19:42) :
- `Miniatures` : « aucun calque libre : miniatures remplacées par des silhouettes ». Castle Story nomme les calques 8
  à 31 : `CalqueLibre` se rabat sur le calque 31 (nom journalisé). L'isolement vient de l'espace : racine à
  y = -5000, plans de coupe de la caméra serrés à 1,1 rayon autour de l'objet, et toutes les lumières de la scène
  éteintes (`Light.enabled`) pendant les deux `Render()`, remises dans le `finally` ; seule la lumière temporaire
  éclaire.
- `Catalogue` : « accessoire « Sac à dos » retiré du catalogue : aucun maillage dans Accessories.Backpack » (le
  modèle n'a ni `MeshFilter` ni `SkinnedMeshRenderer`, enfants compris). Essai de `Visuals.Backpack`, puis de
  `Accessories.HeldBackpack` ; si rien n'a de maillage, le sac reste retiré proprement (fenêtre, tirage) et l'arbre
  du modèle (noms et composants) est écrit au journal pour trouver le maillage.
- À observer : ligne `[Garde-robe] aucun calque libre : miniatures rendues sur le calque 31 (…)`, miniatures rendues
  (plus de silhouettes) sans éléments du décor ; au déblocage du palier 2 : `« Sac à dos » : maillage pris dans …`
  ou, à défaut, `contenu de Accessories.Backpack : …` à transmettre.

Icônes de la roue (retour : « les icônes de la roue n'étaient pas toutes bonnes ») :
- Cause : les `Icon :` des huit boutons dans `PieMenu_Buttons.txt` étaient des icônes du jeu prises sans rapport
  avec le sens du bouton (`_Bricktron_TurnAround` pour « Chapeau précédent », `_Bricktron_Jump` pour « Prénom »,
  `_Fabric` deux fois…).
- `PieContenu.GetButtonData` rend une table neuve à chaque appel, avec `sprite` (Sprite) et `icone` / `iconeGris`
  (Texture) tirés du champ `Icon`. Le postfix de `GarderobeRoue` y pose désormais les dessins du plugin (seules les
  clés déjà remplies par le jeu changent ; `iconeGris` reçoit une copie grisée) : chapeau et flèche gauche / droite,
  pinceau et gouttes, sac noué, étiquette, trois chapeaux, chapeau barré, cadenas ouvert, et l'icône de la garde-robe
  pour le sous-menu. Dessins originaux de `outils/Generer-Icones-Garderobe.py` (`Ressources/roue_*_64.png`),
  sprites et copies grisées gardés en cache (`Ressources.SpriteDe`, `Ressources.Grise`).
- Repli (image absente) : nouvelles icônes du jeu, sans doublon : `_Fabric` (sous-menu), `Radius_Decrease` /
  `Radius_Increase` (chapeau précédent / suivant), `UI_PlantBrush` (teinte), `_Take_Here` (sac), `_Bricktron`
  (prénom), `_Recall_Workers` (appliquer à tous), `UI_Trash` (tout retirer), `Unlock` (débloquer).
- À observer : dans la roue, les neuf icônes dessinées à la place de celles du jeu, nettes et à la bonne taille ;
  « Débloquer » grisé quand les points manquent, avec l'icône grise ; une seule ligne
  `[Garde-robe] roue : icônes du plugin posées sur les boutons de la garde-robe.` et aucun avertissement
  `icône d'un bouton`.

Finition de la fenêtre (retour : « le menu de garde robe dans le menu principal manque de finition ») :
- Cause du bouton IMGUI de l'écran titre (plan B) : l'écran titre n'est pas une interface LUI mais un prefab uGUI de la
  scène (`Container` / `Containee`, clic → `ContainerGenericPopulator.OnItemClick` selon `LegacyBaseMenu.Operation`,
  libellés par `LegacySimpleTextLocalizer`, clés `##mainmenu_…`) ; `LUI/Menus/Title/*.lua` n'est jamais chargé.
- `BoutonTitre` (nouveau) : copie à l'exécution du bouton « Options » du menu titre (repli : « Quitter »), nommée
  `CsrGarderobeBoutonTitre`, placée juste dessous (même parent, index suivant ; sans `LayoutGroup`, sous le bouton le
  plus bas avec le même écart). La copie perd les localiseurs du jeu, son lien au `Container` (`Containee.container =
  null`) et les appels persistants de ses `EventTrigger` : son clic ne déclenche que l'ouverture de la fenêtre (son
  « Select » du menu) et le survol joue les sons du menu. Elle suit l'état actif de l'original (sous-menus),
  `Activer` et `BoutonEcranTitre`, et la langue ; refaite si le menu est reconstruit. Introuvable après 15 s ou copie en
  échec : avertissement unique et retour au bouton IMGUI en bas à gauche (repli journalisé, levé si le bouton apparaît
  plus tard). Ligne `[Garde-robe] Bouton « Garde-robe » ajouté au menu titre (copie de …)`.
- `Habillage` (nouveau) : apparence commune de la fenêtre et du bandeau, dans les tons du jeu (bois sombre, liseré
  or, parchemin). Police : celle des textes uGUI du jeu (police dynamique la plus fréquente, hors Arial ; à défaut la
  police par défaut d'IMGUI) ; fond des boutons : le sprite du bouton du menu titre copié s'il n'est pas dans un atlas,
  sinon dessiné. Panneau, cartes, boutons (normal, survol, appui, grisé, confirmer), croix de fermeture, barre de
  progression, barre de défilement, infobulle et bandeau sont dessinés dans le code (textures 9 tranches créées une
  fois). Pendant le dessin, la fenêtre pose un `GUISkin` copié du skin courant (défilement et police), remis ensuite.
  Ligne unique au journal : `[Garde-robe] Habillage : police … ; fond des boutons … ; …` (ce qui vient du jeu et ce
  qui est dessiné).
- `Plugin.BoutonEcranTitre` : description mise à jour (copie du bouton sous « Options », repli en bas à gauche).
- À observer : à l'écran titre, un bouton « Garde-robe » identique aux autres sous « Options » (police, fond, survol,
  sons, majuscules comme les autres), qui ouvre la fenêtre ; il disparaît dans les sous-menus du titre et revient au
  retour ; fenêtre et bandeau dans le nouveau style, lisibles en 1080p et en 4K ; aucun avertissement
  `[Garde-robe] … repli` au journal.

« Tout retirer (tous) » (demande : retirer d'un coup les tenues de tous les Bricktrons de sa faction) :
- `Apparence.ToutRetirerTous` : recense les Bricktrons de sa faction, `Supprimer` la tenue de chacun (chapeau, teinte,
  sac, prénom) ; points et paliers débloqués inchangés. Bandeau « Tenues retirées : N Bricktrons » et une ligne de
  journal toujours écrite (`[Garde-robe] « Tout retirer (tous) » (roue | case F1) : tenues retirées de N Bricktron(s)
  …`). Destructif : `DemandeToutRetirerTous` arme d'abord une confirmation, un délai par origine (roue 8 s, case 10 s).
- Roue : neuvième bouton `CsrGarderobeRetirerTous` dans le sous-menu « Garde-robe » des menus ArcherSelf, BuilderSelf
  et KnightSelf (`PieMenu_Menus.txt`, `PieMenu_Buttons.txt`, commande `Event_CsrGarderobe_RetirerTous`, action 8 de
  `GarderobeRoue.Executer`). Premier clic : bandeau « Cliquez encore pour tout retirer » et titre du bouton
  « Confirmer : tout retirer (tous) » ; second clic dans les 8 s : tout est retiré. Icône originale
  `roue_retirer_tous_64` (trois chapeaux au-dessus d'une croix rouge) ; repli du jeu `UI_X`. Clés
  `##gamemenu_csr_wardrobe_remove_all(_text)` dans les deux `language.csv`.
- Réglage F1 `RetirerToutesTenues` : case qui se décoche seule, comme `RemettreAZero` ; cochée deux fois en 10 s, elle
  retire tout. À l'écran titre, elle se décoche sans rien faire (ligne de journal).
- À observer : premier clic = message de confirmation sans effet ; second clic = toutes les tenues de ses Bricktrons
  disparaissent (pas celles des autres factions), points et paliers inchangés dans la fenêtre ; troisième clic plus de
  8 s après = de nouveau une demande de confirmation ; même chose avec la case F1 (deux coches en 10 s).

Chapeau caché par un casque de métier (demande : le signaler) :
- `Apparence.ChapeauMasque` / `SacMasque` : le test de masquage de `Visibilite` (prise de tête, ou prise de
  l'accessoire, occupée par un vrai objet) mis en commun. Juste après `Construire`, `ChapeauSuivant` et
  `TeinteSuivante` ajoutent au bandeau « (caché tant qu'il porte son casque) » / « (hidden while wearing a helmet) »,
  `SacSuivant` « (caché tant que sa place est prise) » / « (hidden while its slot is used) » ; « Appliquer à tous »
  compte les chapeaux et sacs cachés parmi les Bricktrons habillés (« chapeau caché chez N … »).
- À observer : sur un chevalier casqué, « Chapeau suivant » affiche le nom suivi de « (caché tant qu'il porte son
  casque) » ; sur un bâtisseur, le nom seul ; sur un archer, un sac porté au même emplacement que le carquois affiche
  « (caché tant que sa place est prise) ».

Suites de la seconde relecture :
- `Habillage` : le fond repris du bouton du jeu garde trois états (normal ; survol éclairci ×1,25 ; appui assombri
  ×0,75), lus une fois par sprite (copie par `RenderTexture`) ; un sprite presque transparent (alpha moyen < 0,15) ou
  illisible fait repasser au fond dessiné, avec la raison au journal.
- `BoutonTitre` : la casse (majuscules) ne vient que du texte principal (voir plus bas : `Item.IsTitleCaps`) ; un autre `Text` du modèle qui
  portait le même texte (ombre, contour) reçoit « Garde-robe », les autres seulement le sous-titre ; une copie tombée
  en exception n'est plus retentée (plus d'Instantiate/Destroy toutes les 2 s, bouton IMGUI de repli).
- `Apparence.Vider` : les confirmations « Tout retirer (tous) » en attente sont oubliées au changement de partie.

Bouton de l'écran titre (retour du test de 20:17 : « Le bouton n'est pas accessible (la barre de gauche passe
par-dessus) dans le menu principal et il s'affiche pendant les animations de lancement du jeu » ; journal : « Bouton
« Options » du menu titre introuvable après 15 s ») :
- Cause : les boutons de la colonne de gauche (`Container` « Left: Main ») ne sont pas dans la scène : `Container.Populate`
  les crée au lancement depuis sa liste `items` (`##mainmenu_play`, `##mainmenu_options`, `##mainmenu_exit`) et
  `Container.Apply` écrit le texte traduit dans `Containee.title` ; aucun localiseur ne porte la clé sur le bouton,
  d'où l'échec de la recherche par localiseur. Le repli IMGUI s'affichait après un simple délai, pendant les
  animations, en bas à gauche, sous la colonne.
- `BoutonTitre` cherche maintenant dans `Container.items` l'élément `##mainmenu_options` (sinon `##mainmenu_exit`), copie
  son `Containee` dans le même parent, juste avant « Quitter », coupe les appels du conteneur (`Containee.container` vidé,
  appels persistants vers un `Containee` retirés) ; la casse vient de `Item.IsTitleCaps`.
- Le repli IMGUI n'apparaît que si le menu titre est vraiment affiché et utilisable (`Containee` actif, état différent
  de `Closed`, bouton interactif, opacité des `CanvasGroup` parents ≥ 0,9), et se place à droite de la colonne du menu
  (coins de son `RectTransform`), à défaut en bas à droite.
- Diagnostic unique au journal si rien n'est trouvé après 15 s : scène, `Container` (chemins, clés de leurs éléments),
  20 `Selectable` actifs au plus (chemin, texte, composants, opacité).
- À observer : « Garde-robe » entre « Options » et « Quitter » dans la colonne de gauche, même allure et même son que
  ses voisins, absent pendant les animations de lancement ; journal « Bouton « Garde-robe » ajouté au menu titre
  (copie de … du Container « Left: Main » …) ». Sinon le bouton de repli à droite de la colonne, une fois le menu affiché, et le bloc de diagnostic.

Prénoms retirés (demande de l'utilisateur : « enlève la possibilité de prénom, de toute façon ça ne fonctionne pas ») :
- Le prénom n'était qu'affiché par la garde-robe (titre de la roue, bandeau), jamais donné au Bricktron du jeu.
- Retirés : le bouton `CsrGarderobePrenom` des trois menus et sa déclaration (superpositions), ses deux textes dans
  les deux `language.csv`, la commande `Event_CsrGarderobe_Prenom` (n° 4 laissé libre, numéros suivants inchangés),
  l'icône `roue_prenom_64.png`, `Apparence.PrenomSuivant`, `Catalogue.Prenoms` (lecture de `Info/Name.csv`) et
  `PalierPrenoms`, les prénoms d'exemple de la fenêtre ; « Tout retirer » ne parle plus de prénom.
- Palier 1 : il garde les teintes de chapeau, renommé « Teintes » / "Colours", **prix inchangé** (100 points).
- Sauvegardes : le 8e champ de `csr_garderobe.json` (ancien index de prénom) est toujours écrit à -1 et ignoré à la
  lecture : une tenue sauvée avec un prénom se recharge sans erreur ; points déjà dépensés inchangés.
- À observer : la roue de la garde-robe a 8 boutons ; une partie sauvée avec la 0.1.1 ou une version précédente de la
  0.1.2 recharge chapeaux, teintes et sacs (« Apparences rechargées : N »).

Bouton toujours au même endroit, même en jeu (demande de l'utilisateur : « Est-ce que tu peux laisser le bouton
toujours au même endroit dans la barre de gauche ? même en jeu ? ») :
- Cause : en partie, le menu Échap n'avait qu'un bouton IMGUI en bas au centre, hors de la colonne ; à l'écran titre, la
  copie était posée une seule fois, sans être remise en place si le `Container` réordonnait ses boutons.
- Le bouton « Garde-robe » est maintenant une copie d'un bouton du menu dans les deux cas, toujours **juste avant
  « Quitter »** : écran titre (« ##mainmenu_exit », colonne « Left: Main ») et menu Échap en partie (« Quit »). Le modèle
  copié est un voisin du même parent (« Options », sinon « Save Game », « Return », sinon « Quitter » lui-même).
- En partie, le clic referme le menu Échap puis ouvre la fenêtre (comme l'ancien bouton) ; la copie suit
  `BoutonEnPartie` (et donc `CsrGarderobeBoutons`).
- Place tenue : toutes les 0,5 s, la copie est remise juste avant « Quitter » si l'ordre a changé (retour de Jouer /
  Options, `Container.Populate`) ; refaite si « Quitter » est détruit ou si un autre « Quitter » s'affiche ; toute copie
  égarée (`CsrGarderobeBouton*`) est retirée avant d'en poser une, pour n'en voir jamais deux. La colonne trouvée est
  gardée par contexte : pas de recherche dans toute la scène pendant un sous-menu.
- Retiré : le bouton IMGUI en bas au centre du menu Échap. Le seul bouton IMGUI restant est le repli (copie impossible ou
  « Quitter » introuvable 15 s), à droite de la colonne, à l'écran titre comme en partie. Le bouton de la roue dentée du
  HUD (superposition de `GameMenu.lua`) reste : c'est un autre menu, pas un doublon.
- Suites de la relecture du bouton : la copie est posée dès que le menu s'affiche (plus d'attente de 0,5 s à la
  première image) ; la ligne « ajouté » n'est écrite qu'une fois par contexte (écran titre, menu Échap) ; pendant un
  sous-menu (Jouer, Options, Charger, Sauvegarder…), la colonne est cachée : ni recherche, ni délai de repli, ni bouton
  IMGUI dessiné par-dessus ; en-tête de `GarderobeFenetre` mis à jour (plus de bouton en bas au centre).
- À observer : « Garde-robe » entre « Options » et « Quitter » à l'écran titre, et juste avant « Quit » dans le menu
  Échap, visible **en même temps** que le reste du menu (pas d'apparition décalée) ; même place après un aller-retour
  dans Jouer ou Options et après plusieurs ouvertures du menu Échap ; un seul bouton ; en partie, le clic ferme le menu
  et ouvre la fenêtre (« Fenêtre ouverte (menu Échap, … ») ; aucun bouton IMGUI par-dessus les sous-menus (Options,
  Charger…) ; au journal, « Bouton « Garde-robe » ajouté au menu titre / au menu Échap (copie de … avant « … ») » **une
  seule fois par contexte** ; la ligne « remis juste avant « Quitter » » est possible si le menu réordonne ses boutons,
  mais pas attendue ; aucun avertissement « introuvable après 15 s ».

Bouton dans tous les sous-menus de la colonne de gauche (retour de l'utilisateur sur la DLL du commit 2f8a44c : après
« Jouer », le bouton disparaît et ne revient qu'avec « Retour » ; il le veut aussi dans Jouer, Options et les autres
sous-menus, avant « Retour ») :
- Cause : la copie n'existait que dans la colonne principale (« Left: Main », « Left: Ingame ») ; chaque sous-menu est
  une autre colonne « Left: … » (Play, Options, Settings, Keybindings, Play: Single Player, Play: Multiplayer…), que
  l'ancien code cachait sans y poser de bouton.
- `BoutonTitre` réécrit : une copie **par colonne** (« Left: … » ou colonne qui contient « Quitter »), gardée en cache
  par contexte (écran titre, menu Échap) ; une seule visible, celle de la colonne affichée (opaque d'abord, puis la plus
  profonde, nom le plus long), toutes les autres cachées. Place : juste avant « Quitter » dans les colonnes principales,
  juste avant « Retour » (`##mainmenu_back`, `##mainmenu_options_back`, `##gamemenu_return`, ou titre Back / Return /
  Retour) dans les sous-menus ; sans bouton de retour reconnu, en dernier, avec un avertissement unique.
- Pas de recherche dans toute la scène à chaque image : tant qu'une colonne connue est affichée, rien n'est cherché ;
  un sous-menu jamais vu est trouvé par un nouveau relevé limité à une fois par seconde (toutes les 3 s après cinq
  relevés vains). Pendant une transition (aucune colonne affichée alors que des colonnes sont connues), ni repli IMGUI
  ni délai : le repli ne vient que si aucune colonne n'a jamais été trouvée en 15 s, ou si la copie échoue dans la
  colonne affichée (abandon pour cette colonne seulement).
- Clic depuis n'importe quelle colonne : la fenêtre s'ouvre ; en partie, le menu Échap est refermé d'abord
  (`ToggleMainMenu`, comme avant).
- Journal (une ligne par colonne, une seule fois) : « Bouton « Garde-robe » ajouté dans « Left: … » (contexte, copie de
  …, clé, place) ; boutons de la colonne : … » ; avertissement « … en dernier, après « X » (aucun bouton « Retour »
  reconnu) » ; pour tout autre `Container` rencontré, une ligne « … pas une colonne de gauche » avec son chemin et ses
  boutons, pour identifier les menus non couverts (Sauvegarder, Charger…).
- À observer : « Garde-robe » dans Jouer, Options (et ses onglets Réglages, Touches), Solo, Multijoueur, et dans les
  Options du menu Échap, toujours juste avant « Retour » ; dans les colonnes principales, toujours avant « Quitter » ;
  un seul bouton à l'écran ; aucun bouton IMGUI pendant les transitions ; au premier passage dans un sous-menu, le
  bouton peut arriver avec jusqu'à une seconde de retard (relevé limité), puis tout de suite les fois suivantes ; le
  clic depuis un sous-menu ouvre la fenêtre (en partie, le menu Échap se ferme) ; au journal, la liste des colonnes
  et des boutons, et les éventuels avertissements « en dernier ».

Netteté de la fenêtre (retour de l'utilisateur : « L'affichage des gardes robes manque de netteté, les éléments sont
assez flous ») :
- Cause : la fenêtre était dessinée à la taille 1080p puis agrandie ou réduite par `GUI.matrix` ; texte, textures de
  l'habillage et icônes étaient donc rééchantillonnés (flou à toute résolution autre que 1080p). Les miniatures 3D
  étaient rendues à 128 px puis affichées à 52 px sans mipmaps (réduction par simple échantillonnage), le disque de
  teinte de 64 px réduit de même, et les pictogrammes étirés à la taille demandée.
- Plus de `GUI.matrix` : la mise en page reste en unités de référence (1080p), mais chaque rectangle est converti en
  pixels réels et arrondi (`Mathf.Round`), et chaque police reçoit sa taille réelle en pixels (police dynamique du jeu,
  sans étirement). Info-bulle, barre de progression, barre de défilement et bandeau suivent la même règle.
- Habillage : les textures dessinées par le code (cadres, dégradés) sont refaites à un facteur entier
  (`max(1, arrondi(échelle))`) et posées en 9 tranches (`GUIStyle.border` multiplié d'autant) ; `wrapMode = Clamp`,
  sans mipmaps ni filtrage anisotrope. La bordure du sprite du jeu reste à 1:1.
- Pictogrammes : chaque icône est prise à sa taille exacte en pixels (variantes 16, 24, 32, 64, 128) ou réduite une
  seule fois par moyenne de surface (alpha prémultiplié) depuis la variante supérieure, puis mise en cache ; nouvelles
  variantes 64 px de la coche, du cadenas et des points (`outils/Generer-Icones-Garderobe.py`). Le disque de teinte est
  dessiné à sa taille finale.
- Miniatures 3D : rendu suréchantillonné ×3 (128 à 512 px) puis réduit par moyenne de surface exactement à la taille
  affichée, dessinées pixel pour pixel ; refaites si la taille affichée change.
- Journal (une ligne par échelle) : « [Garde-robe] Netteté de la fenêtre : écran W×H, échelle k (sans GUI.matrix) ;
  polices … px ; textures de l'habillage ×F en 9 tranches ; miniatures affichées N px, rendues M px puis réduites. »
- À observer : texte, icônes et cadres nets en 1080p, 1440p et 4K (et sur un petit écran, échelle 0,75) ; allure
  bois et or inchangée ; miniatures nettes et sans crénelage ; disque de teinte bien rond ; info-bulle et barre de
  défilement à leur place ; éventuel décalage d'un pixel entre deux zones voisines (arrondis séparés).

Suites de la relecture (bouton des sous-menus et netteté) :
- Sprite de l'habillage : `Habillage.DepuisBoutonDuJeu` n'est plus appelé que pour une colonne principale (celle de
  « Quitter »), et le sprite n'est lu qu'une fois ; les trois anciennes copies sont détruites avant remplacement. Avant,
  chaque aller-retour entre la colonne principale et un sous-menu (autre sprite) relisait la texture (ReadPixels),
  faisait alterner le fond des boutons de la fenêtre et laissait trois textures en mémoire.
- Recherche : elle se lance aussi quand la colonne retenue est fondue ou fermée (« Left: Main » encore active pendant
  l'ouverture de « Left: Play » : avant, le sous-menu n'était jamais découvert) ; les essais repartent de zéro dès
  qu'une colonne est affichée, et l'intervalle passe à 10 s après cinq essais vains si des colonnes sont déjà connues
  (panneau sans colonne). Pendant un fondu croisé, la colonne déjà retenue est gardée.
- Modèle copié : jamais « Retour » ni « Quitter » s'il existe un autre bouton dans la colonne (« Return » retiré des
  modèles préférés). Sur la copie, tout MonoBehaviour qui ne vient pas de Unity est retiré (sauf `Containee`, détaché),
  pour qu'aucun script du jeu (annulation par Échap, raccourci) ne déclenche la garde-robe ; la ligne « Bouton … ajouté »
  donne la liste des composants de la copie et des scripts retirés.
- Opacité des colonnes (remontée des `CanvasGroup`) gardée 0,2 s par objet, sans allocation.
- Facteur des textures arrondi vers le bas (`FloorToInt(échelle + 0,25)` : ×2 à partir de l'échelle 1,75) et curseur
  de défilement d'au moins ses deux bords (padding vertical), pour que ses 9 tranches ne se chevauchent jamais.
- Changement de résolution : icônes réduites, silhouettes et disques refaits à la nouvelle taille (`Ressources.ViderTailles`),
  défilement remis en haut, miniatures redemandées si leur taille change fenêtre ouverte, nouvelle ligne « Netteté ».
  `Ressources.Disque` (64 px, plus utilisé) est retiré.
- Clic depuis un sous-menu du menu Échap : `InputModeController.ToggleMainMenu` n'émet que le signal
  `GameSignals.OnMenuToggleRequest`, dont le récepteur n'est pas dans le code décompilé : impossible de vérifier dans le
  code qu'il ferme proprement le menu depuis « Left: Options ».
- À observer : naviguer plusieurs fois entre la colonne principale et les sous-menus (titre et Échap) : fond des boutons
  de la fenêtre stable, pas de ligne « Habillage » répétée au journal ; « Garde-robe » apparaît dans « Left: Play »
  au plus une seconde après son ouverture ; Échap dans un sous-menu revient en arrière sans ouvrir la garde-robe ;
  clic sur « Garde-robe » depuis Options du menu Échap : le menu se ferme entièrement et la fenêtre s'ouvre (sinon,
  noter ce qui reste affiché) ; changer de résolution fenêtre ouverte, puis la rouvrir : tout reste net.

Refonte des paliers (points par mode) (fiche, section « Refonte des paliers », critères 58 à 83 ; décisions de
l'utilisateur du 20/12 : un accessoire par palier, monstres pour l'Invasion et aventuriers pour la Conquête, tout
rendre et tout reverrouiller, tenues cachées et non effacées, prix 800 / 2 000 / 4 000 / 7 000 / 12 000) :
- Cause : un seul compteur pour toutes les parties et six paliers mêlant chapeaux, teintes et sacs ; rien ne reliait
  ce qu'on débloque au mode où on l'a gagné, et le bac à sable remplissait le compteur aussi vite qu'une Invasion.
- `Catalogue` : deux voies de cinq paliers (`Voies[voie, palier] = { chapeau, teinte, accessoire }`) ; Invasion :
  vampire, Frankenstein, loup-garou, œil géant, citrouille avec les cinq sacs de bonbons ; Conquête : cowboy, clown,
  pirate, sorcière, extraterrestre avec bourse, sac, besace, sac à dos, écharpe ; Jaune et Blanc hors voie (Rival, #64).
  `ContenuPalier` (langue du jeu), `Origine(voie, palier)` pour les infobulles.
- `Points` : trois types (Invasion, Conquête, Rival), type du gain = mode de la partie (`Sources.LireMode`, Rival
  reconnu par `CsrGarderobeRival`) ; nouveau fichier `castlestoryrework.garderobe.points-modes.json` (v2, préfixes
  `invasion_` / `conquete_` / `rival_`). Reprise unique de l'ancien `…garderobe.points.json`, jamais modifié : points
  gagnés rendus (Invasion = vagues + moitié du reste, arrondie au-dessus ; Conquête = l'autre moitié), paliers
  reverrouillés, drapeau `reprise_v1`, message montré au premier écran titre. `PointsBacASable` repris une fois dans
  `PointsAutresModes` (vrai → Invasion).
- Gains de mode : vague repoussée 40 (`PointsVagueInvasion`, numéro de vague passé par la superposition d'Invasion) ;
  première prise d'un cristal par sa faction 40 (`PointsCristalConquete`, cristaux de départ exclus, reprise d'un
  cristal perdu sans effet) ; victoire en Conquête 300 (`PointsVictoireConquete`, une fois par partie, prise ou
  explosion). Quatre blocs dans `Gamemodes/conquest/clientside.lua` ; cristaux payés et victoire gardés dans
  `csr_garderobe.json` (champs `cristaux`, `victoire`) pour ne pas payer deux fois après un rechargement.
- Réglages : `PointsAutresModes` (Aucun / Invasion / Conquête) remplace `PointsBacASable` ; `ReserveCommune` (un seul
  compteur, dépensé d'abord dans la voie achetée) ; `PrixMode1` à `PrixMode5` remplacent `PrixPalier1` à `PrixPalier6`
  et `PointsVagueInvasion` remplace `PointsParVague` (anciennes clés gardées, plus lues) ; `ToutDebloquer` rouvre aussi
  Jaune et Blanc et rebâtit les tenues portées.
- `Apparence` : tenue « cachée, pas effacée » : chapeau, teinte et sac enregistrés gardés, seuls les objets débloqués
  sont construits (`ChapeauEffectif`, `TeinteEffective`, `SacEffectif`) ; `Reappliquer()` rebâtit tout après un
  achat, une remise à zéro ou `ToutDebloquer` (ligne de journal avec le nombre de tenues dont un objet est caché).
  `Suivant` ne parcourt que « rien » et les objets débloqués (« Aucun chapeau débloqué », etc.) ; apparences au hasard
  tirées parmi les objets débloqués.
- Fenêtre : onglets Invasion / Conquête (Rival seulement avec des points de Rival ou le plugin Rival : « Tenues à
  venir »), onglet du mode de la partie à l'ouverture, sinon le dernier regardé ; cinq cartes par voie (chapeau,
  pastille de teinte, accessoire ; objets verrouillés avec infobulle « débloqué au palier N de la voie X ») ;
  « Débloquer » achète dans la voie de l'onglet. Roue : « Débloquer » utilise la voie du mode de la partie (grisé
  hors voie : « Pas de tenue à débloquer dans ce mode », en Rival « Les tenues de Rival sont à venir », voie finie :
  « Toutes les tenues d'… sont débloquées ») ; les infobulles des boutons « suivant » signalent un objet caché.
- Pas encore : les colonnes d'aperçu du critère 76 et le bouton « Essai » appartiennent à l'aperçu 3D (0.1.3) ;
  l'infobulle d'origine est posée sur les miniatures des cartes verrouillées.
- À observer : au premier lancement, message de reprise à l'écran titre et ligne `[Garde-robe] Reprise de castlestoryrework.garderobe.points.json (laissé intact) : …` avec les
  points rendus par type, tous les paliers verrouillés ; un Bricktron qui portait un objet racheté depuis le retrouve
  sans rien faire ; en Invasion, +40 points d'Invasion par vague (bandeau « vague N ») ; en Conquête, +40 à la
  première prise de chaque cristal (pas aux cristaux de départ ni à une reprise) et +300 à la victoire, pas de nouveau
  gain après un rechargement ; en bac à sable, aucun point par défaut ; la fenêtre s'ouvre sur l'onglet du mode ; la
  roue ne propose que les objets débloqués ; `RemettreAZero` remet les trois types à 0 sans nouvelle reprise ; jeu en
  anglais : onglets, cartes, bandeaux et message de reprise en anglais.
### Suites de la relecture de la refonte
- **Partie Rival rechargée comptée en Conquête** : cause, Rival enregistre ses parties sous le mode `conquest` et
  `CsrGarderobeRival()` n'était appelé que dans `OnNewLevelReady`, qui ne passe pas au chargement. La superposition de
  `Gamemodes/conquest/clientside.lua` est déplacée dans `OnLevelReady` (nouvelle partie et chargement, garde
  `sv_Settings.csrRival`, `@DEJA CsrGarderobeEnnemis`) ; `LireMode` écrit « niveau prêt (mode « … »[, partie Rival
  signalée par sv_Settings.csrRival]) ».
- **Cristaux de départ oubliés au rechargement** : la même superposition note, au niveau prêt, les cristaux déjà à la
  faction du joueur sans rien payer (`CsrGarderobeCristal(x, y, z, true)` sur `fy_Crystal:GetAll()` filtré par
  `alliedFaction`). `Sources.Cristal` n'ajoute un cristal à la liste que s'il est de départ, ou s'il est payé (points
  actifs, partie de Conquête) : une prise pendant les 20 premières secondes n'est plus notée sans être payée.
- **Victoire sans adversaire** (décision du 20/12/2026) : la superposition compte les foyers adverses du début selon le
  critère de victoire du jeu (`isFireflyHome` ou faction IA, `IsEnemyTo`) et les passe à la nouvelle fonction Lua
  `CsrGarderobeEnnemis(n)` ; la victoire n'est payée que si ce nombre est au moins 1 (ligne « victoire en Conquête
  non payée : aucun adversaire au début de la partie » sinon). Ligne au niveau prêt : « [Garde-robe] Conquête, niveau
  prêt : N cristal(aux) à soi ou déjà payé(s), M foyer(s) adverse(s) ». Réglage `PointsVictoireConquete` décrit en
  conséquence.
- `Points.RepriseAutresModes` remet `PointsBacASable` à faux après l'avoir repris (pas de seconde reprise si le
  fichier v2 est perdu). `Points.Reprendre` : sur `IOException` ou `UnauthorizedAccessException` (ancien fichier
  verrouillé, droits), aucun fichier v2 n'est écrit de la session et la reprise est refaite au prochain lancement
  (avertissement « ancien fichier de points inaccessible »). Textes et commentaires sur l'ancien système : « 0.1.1 »
  au lieu de « 0.1.2 » (`Points.cs`, descriptions F1 de `Plugin.cs`).
- Victoire déjà payée avant la sauvegarde : l'hôte (et le solo) la retrouve dans `csr_garderobe.json` (`victoire`,
  repris par `Compagnon.ReadPostfix` puis `Sources.Synchroniser`) et ne la paie pas deux fois.
- **Limite connue** : un invité ne lit pas le fichier compagnon de l'hôte ; d'un chargement à l'autre, il ne garde ni
  les cristaux ni la victoire déjà payés, et peut donc être payé de nouveau pour un cristal repris ou une victoire.
  Acceptée, sans message réseau (fiche, « Limites connues (refonte) »).
- À observer : partie Rival rechargée, ligne « niveau prêt (mode « conquest », partie Rival signalée par
  sv_Settings.csrRival) » et gains en points de Rival ; Conquête rechargée, ligne « Conquête, niveau prêt : N
  cristal(aux)…, M foyer(s) adverse(s) », aucun gain pour les cristaux déjà à soi ; victoire sur une carte sans
  adversaire non payée ; victoire payée puis partie rechargée et regagnée : pas de second paiement (hôte ou solo) ;
  `PointsBacASable` à faux dans le fichier de réglages après la reprise.

### Socle des variantes d'outils et de sacs (lot A de `docs/design/apparence-outils-sacs.md`, #65, critères 84 et 111)

Décisions de l'utilisateur : seulement la faction du joueur local ; armes et objets de métier exclus ; rien par image,
rien dans la sauvegarde, rien sur le réseau. Après le premier essai en jeu (outils et sac non teintés, corde au milieu
du dos), l'utilisateur a précisé : **aucun style par défaut** ; les nouvelles apparences des outils et des sacs
alimenteront la garde-robe, débloquées avec des points (lot D, § 3.7 de la fiche). Rien ne change donc à l'écran.

- `OutilsSacs` (nouveau) : socle des variantes. Une `VarianteOutils` (nom, teinte des outils, teinte du sac, corde)
  s'attribue par Bricktron (`OutilsSacs.Attribuer`) ; aucune n'est attribuée pour l'instant. Sans variante, un
  Bricktron garde ses outils et son sac du jeu d'origine, sans teinte ni corde. La passe toutes les 0,5 s ne fait que
  le relevé tant qu'aucune variante n'est attribuée et que rien n'est habillé.
- Le réglage `StyleOutilsSacs` du premier jet est retiré, ainsi que `ShadersCopieTexture` (réglage d'essai sans effet
  sans variante ; `Fabrique.ShadersCopieTexture` reste dans l'IA).
- Objets reconnus par `FactoryImprint.AssetKey` (`Accessories.Axe/Pick/Hammer/Bag`) : armes, `Held*`, objets de métier
  et clones de Logistics (`CsrHacheFer`…) ne sont jamais touchés. Passe sur les prises (`Toolbag.ToolAt`) des
  Bricktrons de sa faction (`Apparence.Miens`), sans allocation une fois les objets connus ; pas de patch du
  `Toolbag` (non décompilé), donc valable aussi chez un invité. Seulement si la garde-robe est active (`Activer`) et
  proposée (`Sources.ModeAutorise`).
- Matériaux : `sharedMaterials` de l'instance remplacés par les variantes partagées de `Fabrique.MateriauVariante`
  (jamais `renderer.material`) ; ceux d'origine sont gardés et remis quand l'objet quitte la main du Bricktron, que
  celui-ci change de faction ou de variante, que l'objet repart dans la réserve du jeu
  (`GameObjectBeforeReleasedSignal`), au changement de niveau et quand la garde-robe est coupée. Le suivi est posé en
  même temps que les matériaux teintés, chaque objet de la passe a son `try` (erreur journalisée une fois par sorte).
- Corde (variante qui la demande seulement) : `CsrHabillageCorde`, copie réduite du maillage de
  `Accessories.HeldRope`. Pose à revoir avant le lot D : au premier essai elle était au milieu du dos (axe « haut » du
  maillage du sac probablement z et non y).
- Relevé au journal (critère 84) : `[Garde-robe] relevé des matériaux Accessories.<X> : …` pour `Axe`, `Pick`,
  `Hammer`, `Bag`, `HeldRope` et les six clones des outils améliorés de Logistics s'ils existent (les clones absents
  sont abandonnés 30 s après le premier niveau).
- À observer : aucune différence visible avec le jeu d'origine (outils, sac, pas de corde) ; les lignes de relevé
  doivent maintenant citer `_Diffuse=« … » L×H` pour les matériaux « Shader Forge/FalloffBumpDiffuse » et le verdict
  « teinte par copie de la texture _Diffuse … » ; plus aucune ligne « premier objet … habillé ».
- Limite connue (pour le lot D) : la passe a lieu toutes les 0,5 s ; un objet qui change de main garde l'apparence
  précédente pendant 0,5 s au plus.

## Complete Pack 0.3.4 — Arcane 0.3.3, Logistics 0.2.2, Smarter Bricktrons 0.43.1, Wardrobe 0.1.2

- **Wardrobe entre dans le pack** dès sa première mise en ligne (décision de l'utilisateur du 20/12/2026) : `publie: true` pour
  Garderobe dans `composition.json`, dépendance `KiwiSavage-CastleStoryRework_Wardrobe-0.1.2`, ligne Wardrobe du tableau
  du README, description du manifest, « à venir » sans la garde-robe. Le pack ne peut être publié qu'une fois Wardrobe en
  ligne sur Thunderstore (le job `pack` de `publier.yml` attend toutes ses dépendances).
- Dépendance `KiwiSavage-CastleStoryRework_Arcane-0.3.3`, tableau du README, liens de la source du ConfigManager au tag `pack-v0.3.4`.
- Dépendances `KiwiSavage-CastleStoryRework_SmarterBricktrons-0.43.1` et `KiwiSavage-CastleStoryRework_Logistics-0.2.2`
  (« Tenir sa position » respecté par les brouettes), et versions correspondantes dans le tableau du README.

## Wardrobe 0.1.1 — renommage anglais (anciennement Garderobe, non publié)

Demande de l'utilisateur du 18/12 (« lance le cycle du renommage des mods ») : les mods prennent des noms anglais publics. Rien ne change en jeu ; réglages (GUID BepInEx inchangé) et sauvegardes (clés `Csr…` inchangées) sont gardés.

- **Nom** : paquet `CastleStoryRework_Wardrobe` (ancien `CastleStoryRework_Garderobe`), DLL `CastleStoryRework.Wardrobe.dll` (`AssemblyName` du csproj) ; dossier, namespace et GUID inchangés. `build.bat` supprime l'ancienne `CastleStoryRework.Garderobe.dll` de `BepInEx\plugins` après la copie.
- **Ancienne DLL** : l'en-tête du journal (`mods/Commun/Rapport.cs`, tableau `AnciennesDll`) écrit « ATTENTION : ancienne(s) DLL… » si une DLL d'avant le renommage traîne dans `BepInEx\plugins` (BepInEx ne charge que la version la plus haute d'un même GUID, mais l'ancien fichier reste en trop).
- **Publication** : nom affiché, README (titre, bandeau « Renamed » / « Renommé » en tête des deux langues), CHANGELOG de publication, manifest. Dépend de Smarter Bricktrons 0.42.0.

## Garderobe 0.1.0 — nouveau plugin : une garde-robe pour les Bricktrons, gagnée en jouant

Nouveau plugin `fr.kiwisavage.castlestoryrework.garderobe` (`mods/Garderobe`, nom affiché « Wardrobe »), qui dépend de l'IA 0.41.2 (fiche `docs/design/personnalisation-bricktrons.md`, décisions de `docs/QUESTIONS.md` : plugin à part, points cumulés sur la machine, purement visuel, fichier compagnon à côté de la sauvegarde, assets du jeu seulement).

- **Points** (`Points.cs`, `Sources.cs`) : total gardé dans `BepInEx/config/castlestoryrework.garderobe.points.json` (écrit régulièrement après un gain, à chaque sauvegarde de partie, à un déblocage et à la fermeture du jeu ; renommé `.bak` s'il est illisible). Sources : bloc terminé par vos Bricktrons (postfix `Blueprint.MorphToObject`, un même emplacement ne compte qu'une fois par jour, plafond `PlafondBlocs`), ressources déposées dans vos stocks (postfix `CompoundRecepteur.AddRessource`, stock de la faction lu par réflexion car `FactionStorage.storage` est privé, 1 point pour `RessourcesParPoint` unités, plafond `PlafondRessources`), chaque aube (`Journee.IsDayTime`, s'il reste un Bricktron à soi), chaque vague repoussée en Invasion (superposition de `invasion.lua` après `Registry.waveSurvived + 1`, fonction `CsrGarderobeVague` publiée par `Project.RegisterClass`). Rien en bac à sable (`PointsBacASable`) ni dans l'éditeur de monde.
- **Paliers** (`Catalogue.cs`) : 6 paliers débloqués dans l'ordre en dépensant les points (`PrixPalier1..6` : 100, 250, 500, 1000, 2000, 3000) : prénoms et teintes ; sac à dos, bourse, besace, sac ; chapeaux de cowboy, de pirate, de sorcière, perruque de clown ; vampire, Frankenstein, loup-garou ; citrouille, œil géant, tête d'extraterrestre ; écharpe. Chapeaux : modèles d'Halloween 2016 livrés avec le jeu (`Info/Lua/Mods/halloween2016`), chargés par l'`ObjImporter` du jeu à la première utilisation, avec le shader et la matrice de prise de ce script ; un modèle absent retire le chapeau du catalogue. Teintes : copie teintée de la texture diffuse. Sacs et écharpe : maillages et matériaux des accessoires du jeu, sans composant `Tool` ni `NetworkIdentity`. Prénoms : `Info/Name.csv`.
- **Roue** (`GarderobeRoue.cs`, superpositions ordre 6 de `PieMenu_Menus.txt`, `PieMenu_Buttons.txt`, `English/French language.csv`) : le trou des menus `ArcherSelf`, `BuilderSelf` et `KnightSelf` (clic droit maintenu sur son propre Bricktron sélectionné seul) devient un sous-menu « Garde-robe » de 8 boutons : chapeau précédent / suivant, teinte, sac, prénom, appliquer à tous (Bricktrons du même métier qui n'ont encore rien), tout retirer, débloquer le palier suivant (visible seulement si abordable). Titres et bulles réécrits à l'affichage (postfix `PieContenu.GetButtonData`, textes `Langue.T`). Une condition distincte par menu pour que chaque `@DEJA` soit unique.
- **Apparence** (`Apparence.cs`) : objets `CsrGarderobeChapeau` / `CsrGarderobeSac` placés sous la prise du Bricktron, sans collision ni réseau ; chapeau caché tant qu'un outil occupe la tête (casque, chapeau de métier), sac caché tant que sa place est prise, tout caché avec le corps. Recensement des Bricktrons toutes les 5 s, visibilité toutes les 0,5 s, sans allocation par image.
- **Sauvegardes** (`Compagnon.cs`) : postfix `Asset_Map.Disk_WritePlants` / `Disk_ReadPlants`, fichier `csr_garderobe.json` dans le dossier de la sauvegarde (position, métier, chapeau, teinte, sac, prénom) ; la sauvegarde du jeu n'est pas modifiée. Au chargement, chaque apparence revient au Bricktron libre le plus proche (2 blocs au plus, même métier de préférence) ; un objet reverrouillé entre-temps est retiré.
- **Bandeau** (`Bandeau.cs`) : « +N points : … » en haut de l'écran, au plus un toutes les 10 s (`BandeauGains`).
- **Réglages** (F1, section `Garde-robe`) : `Activer`, `PointsParBloc`, `RessourcesParPoint`, `PointsParVague`, `PointsParJour`, `PlafondBlocs`, `PlafondRessources`, `PointsBacASable`, `PrixPalier1..6`, `BandeauGains`, `ApparencesAuHasard`, `JournalDetaille`, `RemettreAZero` (deux fois en 10 s), `ToutDebloquer` (essais, sans toucher au fichier).
- **Multijoueur** : V1 locale, aucun message réseau (9441 / 9442 proposés dans `docs/QUESTIONS.md`, pas encore réservés dans `CLAUDE.md`). Les apparences ne se voient que chez soi ; les points de blocs ne sont comptés que chez l'hôte.
- **Journal** : `Patch OK : Garderobe.Sources (…)` ×4 (dont `Blueprint.OnReceivedNewItem`), `Patch OK : PieContenu.GetButtonData (…)`, `Patch OK : Garderobe.Compagnon (…)`, `[Garde-robe] Points chargés : N`, `[Garde-robe] roue : 8 boutons et 4 conditions enregistrés`, `[Garde-robe] chapeau chargé : …`, `[Garde-robe] Palier N débloqué`, `[Garde-robe] Apparences sauvegardées : N`, `[Garde-robe] Apparences rechargées : N (non retrouvés : M).`
- Outils et dépôt : Garderobe est ajouté à `versions_mods.py`, `Verifier-Depot.py`, `Generer-Versions.py`, `Generer-Icones.py` (fonction `garderobe()`), `Construire-Paquets.ps1`, `Generer-Superpositions.py`, aux workflows `publier.yml` (tag `garderobe-v…`) et `etiquettes.yml`, aux modèles de ticket et aux deux README.
- **À observer en jeu** : la ligne `roue : 8 boutons` ; le sous-menu « Garde-robe » au clic droit maintenu sur un ouvrier, un archer et un chevalier sélectionnés seuls ; la position des chapeaux sur la tête (surtout citrouille, œil, extraterrestre, dont la tête n'est pas repliée) ; le chapeau qui disparaît sous un casque ; les gains (bloc, dépôt, aube, vague) dans le bandeau ; le total gardé après redémarrage du jeu ; la ligne `Apparences rechargées` après chargement d'une sauvegarde.
- **Relecture (même version).** Corrections avant le premier test : les Bricktrons sont recyclés par `ObjectPoolSingleton` ; une tenue restait donc sur un Bricktron mort puis réutilisé. Le plugin s'abonne à `GameObjectBeforeReleasedSignal` (comme `Demolition` de l'IA) et traite un Bricktron libéré ou inactif comme mort (tenue retirée, oublié) ; la sauvegarde des apparences (`Compagnon`) et la roue font le même test. Fichier de points : nom fixe `castlestoryrework.garderobe.points.json` indépendant du GUID (l'ancien nom est repris une fois), lecture du `.tmp` si le fichier principal manque, `.bak` seulement sur une erreur de format, une erreur d'accès garde le fichier et coupe l'écriture pour la session, le fichier n'est marqué propre qu'après une écriture réussie. Points de ressources comptés seulement chez l'hôte ou en solo. Blocs : seule une vraie construction compte (nouveau patch `Blueprint.OnReceivedNewItem` ; la pose instantanée du bac à sable ne rapporte rien). Points de vague versés 2 s après la fin de la vague et seulement si le niveau n'a pas changé (le déchargement de la carte ne paie plus). Mode de jeu lu par `shortCodename` (sinon le nom du dossier). Le `Tick` s'arrête quand `Activer` est faux, après avoir caché les tenues. « Appliquer à tous » vise les Bricktrons du même métier, texte de la roue aligné. **À observer** : un Bricktron mort perd son chapeau et un nouveau Bricktron n'en hérite pas ; aucun point en posant des plans en bac à sable instantané ; ligne `Patch OK : Garderobe.Sources (Blueprint.OnReceivedNewItem …)` ; le nouveau fichier de points créé dans `BepInEx\config` ; les points de vague 2 s après la victoire.

# Questions en attente

Questions posées pendant l'enchaînement de la feuille de route (demande du 13/12/2026 : « enchaîne la roadmap, poste
tes questions dans un fichier à part, j'y répondrai plus tard »). Pour ne pas bloquer, chaque question est traitée
**avec la valeur recommandée** (marquée « appliqué ») ; tout passe par un réglage F1 quand c'est possible, pour pouvoir
changer d'avis sans recoder. Réponds directement sous chaque question (« Réponse : … »).

## Météo (nouveau mod, `docs/design/meteo.md`)
Développement lancé avec les recommandations de la fiche :
1. Effets de jeu par défaut : ralentissement doux (neige -15 %, orage -10 %) et lanternes sous l'orage — **appliqué** (tout réglable à 0 dans F1). Ou météo purement visuelle ?
2. Sons : générés par le code si le son Unity le permet, sinon un son du jeu détourné pour le tonnerre — **appliqué**.
3. Neige seulement sur les cartes d'hiver — **appliqué** (`SelonBiome`).
4. Bandeaux d'annonce au début et à la fin d'un épisode — **appliqué**, désactivable.
5. Un épisode toutes les 15 à 25 min, d'environ 5 min — **appliqué**, à ajuster après test.
6. Invasion : météo identique en V1 ; « nuits d'orage = vagues plus fortes » plus tard — **appliqué**.
7. Pluie qui traverse toits et îles en V1 — **accepté** ; arrêt par les toits en V2.
8. Rechargement d'une sauvegarde toujours au soleil — **appliqué**.
9. Multijoueur : tous les joueurs doivent avoir le plugin — **appliqué**.
10. Plus tard : la foudre qui frappe les tours (paratonnerre en fer) ? — noté pour une fiche après la V1.

Après la relecture de Météo 0.1.0 (13/12) :
11. Météo est **autonome** : il ne dépend pas de l'IA, alors que la fiche prévoyait cette dépendance. On peut donc l'installer seul. — **appliqué** (fiche mise à jour).
12. Le ralentissement ne marchait pas tel quel : le jeu ne relit pas la vitesse par l'accesseur patché, et une montée de niveau sous la neige pouvait figer une vitesse réduite. La correction écrit la vitesse directement et la remet avant chaque sauvegarde. Si aucun point d'accroche sûr n'est trouvé pour la sauvegarde, le ralentissement sera **à 0 par défaut** (météo visuelle seulement) jusqu'à une version suivante. Cela te va ?
13. Avant la fusion et la première publication, il faut deux actions publiques sur GitHub, que je ne ferai qu'avec ton accord : créer l'étiquette « mod: Météo » et la variable `NEXUS_FILE_ID_METEO`. Cette variable n'existera qu'une fois la page Nexus de Météo créée.
14. Multijoueur : un invité sans le plugin recevait le message réseau 9432 (« Unknown message ID » dans son journal, et peut-être le reste du paquet perdu). La correction ajoute une annonce de l'invité, et l'hôte n'envoie qu'aux invités qui ont le plugin. **Le même risque existe pour la brouette (message 9431)** : faut-il lui appliquer la même correction dans Logistique 0.1.2 ? *Recommandation : oui.* — **appliqué** (annonce 9438, `BrouetteNet`).
15. Numéros de messages réseau, pour éviter les doublons (l'agriculture et le pont-levis avaient tous deux prévu le 9433) — **appliqué** :

    | N° | Usage |
    |---|---|
    | 9431 | Brouette |
    | 9432 | Météo, état |
    | 9433 | Agriculture |
    | 9434 | Ennemis |
    | 9435 | Rival |
    | 9436 | Météo, annonce |
    | 9437 | Pont-levis |
    | 9438 | Brouette, annonce de l'invité et accusé de l'hôte (Logistique 0.1.2) |
    | 9439 | Brouette, ordre de roue invité → hôte (prévu, V2 de `docs/design/brouette-menu.md`) |

## Mage bâtisseur (Magique, `docs/design/mage-batisseur.md`)
Questions restées ouvertes après tes décisions du 13/12, traitées avec les valeurs proposées :
1. Construire hors d'atteinte (haut d'un mur sans accès) : **non** — **appliqué**.
2. Chantier hors de portée : le mage va chercher à pied — **appliqué**.
3. Portée 14 cases, pose à 6 cases, vitesse 6 cases/s — **appliqué**, réglable.
4. Son `Bricktron_Spawn` à chaque objet : désactivé par défaut — **appliqué**.
5. Arc de vol visible chez l'hôte seulement en v1 (le client voit l'objet flotter près du mage) — **appliqué**.
6. Nom « Mage bâtisseur » dans le panneau de l'unité, ou seulement l'icône en v1 ?

## Agriculture (nouveau mod, `docs/design/agriculture.md`)
Champ `CsrChamp` semé par le chantier habituel, pousse sur l'hôte, récolte par zone de récolte. Recommandations retenues :
1. Graine à 1 fibre par case (gain net +1 par cycle) plutôt que semis gratuit — **appliqué**.
2. Récolte par la zone de récolte existante (pas automatique) — **appliqué** ; automatique en option plus tard.
3. Repousse des plantes sauvages : non en V1 — **appliqué**.
4. Faim des Bricktrons : jamais obligatoire ; seulement un bonus de rations pour les soldats en V2 — **appliqué**.
5. Pas de terre labourée spéciale : herbe ou terre suffisent — **appliqué**.

## Ennemis (nouveau mod, `docs/design/ennemis.md`)
Corruptron volant qui plonge sur les Bricktrons exposés puis les blocs du sommet, ajouté aux vagues dès la vague 4 :
1. Nom de travail « Voltron » — **appliqué** en attendant ton avis (ou le character-designer).
2. Présent en Invasion et dans les attaques de Conquête, jamais en Sandbox sans ennemis — **appliqué**.
3. Casse seulement les blocs exposés du sommet, à la force d'un Corruptron — **appliqué**.
4. Les toits protègent totalement — **appliqué**.
5. Crawler grimpeur : en V2, pas en V1 — **appliqué**.

## Rival (nouveau mod, `docs/design/rival.md`)
Conquête solo contre une faction sans propriétaire, base préfabriquée, ouvriers réels, budget militaire virtuel :
1. Faction ordinaire, **non** `isAI`, pour réutiliser la victoire et la défaite du jeu — **appliqué**.
2. Budget militaire virtuel en V1, vraie économie en V2 — **appliqué**.
3. Une seule base préfabriquée en V1, une par biome en V2 — **appliqué**.
4. Solo seulement en V1 ; coopératif en V3 — **appliqué**.
5. Le Rival ne capture pas les cristaux neutres en V1 — **appliqué**.
6. Corrompus présents, avec moitié moins de cristaux corrompus — **appliqué**.

## Menu de la brouette (Logistique, `docs/design/brouette-menu.md`)
Trois ordres ajoutés à la roue de la brouette : « Attendre qu'elle soit pleine / Vider dès que possible », « Vider », « Laisser ici » :
1. Mode « Attendre pleine » non sauvegardé en V1 (défaut réglable dans F1) ; sauvegarde en V2 — **appliqué**.
2. « Laisser ici » = l'endroit actuel, sans choix ; « Déplacer » fixe aussi la nouvelle place — **appliqué**.
3. « Vider » pendant un remplissage : l'ouvrier finit son dépôt, puis la brouette part — **appliqué**.
4. État affiché par une ligne dans l'infobulle, pas d'icône flottante — **appliqué**.
5. Ordres réservés à l'hôte en V1, comme « Déplacer » — **appliqué**.

## Pont-levis et herse (Logistique, `docs/design/pont-levis-herse.md`)
1. Pas de Bricktron au treuil en V1 : ordre instantané comme le verrou de porte — **appliqué**.
2. Relever avec ses propres Bricktrons dessus : attente de 10 s au plus, puis relevé ; les ennemis tombent — **appliqué**.
3. Pont de taille fixe 3 × 4 en V1 ; longueur 2 à 6 en V2 — **appliqué**.
4. La herse baissée bloque aussi tes Bricktrons (différence avec la porte verrouillée) — **appliqué**.
5. Coûts : pont 12 planches + 4 fer ; herse 4 planches + 8 fer, 150 % de la solidité de la porte lourde — **appliqué**.
6. Fermeture automatique à l'arrivée des ennemis : en V2, désactivée par défaut — **appliqué**.
7. Au chargement d'une sauvegarde, pont remis abaissé — **appliqué**.
8. Son : un son de porte ou de chaîne du jeu — **appliqué**.

## Rails et wagons (Logistique, `docs/design/rails-wagons.md`)
1. Le wagon est poussé par un ouvrier en V1 ; gravité ou traction en V2 — **appliqué**.
2. Pas d'aiguillage en V1 (voies simples à deux terminus) — **appliqué**.
3. Pose rail par rail en V1 ; pose par glisser en V2 — **appliqué**.
4. Chargement par les porteurs de passage, sans nouveau métier — **appliqué**.
5. Vidage dans le stockage le plus proche (12 cases au plus), routine de la brouette — **appliqué**.
6. Les Bricktrons ne montent pas dans le wagon — **appliqué**.
7. Wagon de 24 objets (6 planches + 2 fer) ; rail 1 planche + 1 fer — **appliqué**.
8. Le wagon ne bloque pas le passage sur la voie — **appliqué**.

## Autel et portail (Magique 0.2.0)
Tes quatre décisions du 13/12 sont appliquées (prismes et 4 piliers, effets vus par tous, délai de 0,6 s réglable dans F1 via `PortailDelaiPassage`, cristaux terminés affichés sur l'autel). Il reste :
1. Arche du portail bloquante sur 3 cases de haut : convient-elle, ou faut-il une variante basse de 2 cases ? — **3 cases conservées**.
2. Son de l'autel en marche : aucun son adapté trouvé dans le jeu — **silence appliqué** (le feu de la fournaise est coupé).

## Nexus : mods de contenu téléchargés sans l'IA

Constat : Logistique et Magique sont téléchargés sans l'IA. Sans l'IA, BepInEx ne les charge pas : il le signale seulement dans le journal (« missing dependencies »), et le joueur ne voit rien en jeu. Perf et Diag n'ont pas besoin de l'IA : pour eux, c'est normal.

1. Faut-il afficher un avertissement en jeu quand l'IA manque ? Il viendrait du code commun (`mods/Commun`), pris en charge par n'importe quel plugin CSR chargé, et signalerait « Logistique/Magique installé mais IA absente ». Comme cela touche `mods/Commun`, Perf et Diag passent à une nouvelle version. *Recommandation : oui, au prochain cycle. Pas encore fait.*
2. Faut-il mettre « REQUIRES CastleStoryRework_AI » en gras, en tête de la description Nexus et dans le nom du fichier ? — **Fait le 13/12** : bannière rouge en gras en tête des pages 6 et 7 (anglais et français), avec un lien vers le mod 5. Elle est aussi dans les `publication/README.md`, donc sur Thunderstore à la prochaine version. Le convertisseur BBCode de `Construire-Paquets.ps1` gère maintenant un italique dans un gras.
3. Faut-il vérifier à la main que l'onglet Requirements des pages Nexus 6 et 7 liste bien l'IA (mod 5) ? Son contenu n'a pas pu être lu par le navigateur automatisé. *À faire par toi : voir la page en étant connecté.*
4. Faut-il ajouter un fichier optionnel « tout-en-un » (IA + Logistique + Magique) sur la page IA ? *Recommandation : non, pour l'instant ; cela fait doublon avec Vortex et Thunderstore.*

## Noms anglais des mods (décision du 13/12)

Tes choix :
- **Noms** : Smarter Bricktrons (IA), Logistics (Logistique), Arcane (Magique), Weather (Météo), Performance (Perf), Diagnostics (Diag).
- **Portée** : tout ce que voit le public.
  - Titres Nexus.
  - Nouveaux paquets Thunderstore (`CastleStoryRework_SmarterBricktrons`…). Les anciens restent en ligne, marqués obsolètes, avec un lien vers le nouveau.
  - Noms des DLL et des zips.
  - README.
  - Préfixes des tags (`smarter-v…`).
  - **Inchangés** :
    - les identifiants BepInEx (`fr.ben.castlestoryrework.ai`…), pour que les réglages F1 restent valables ;
    - les clés `Csr…` des objets, pour que les sauvegardes restent valables ;
    - les dossiers du code (`mods/AI`…).
- **Moment** : avec le cycle en cours, à la prochaine publication, après ton test en jeu.

À faire quand les agents en cours auront fini (ils modifient les mêmes fichiers). Encore ouvert :
1. Un joueur qui installe à la main gardera l'ancienne DLL à côté de la nouvelle. BepInEx n'en charge qu'une (même identifiant) et le signale dans le journal. *Recommandation : le dire en tête des README et des pages Nexus pour une version (« supprimez CastleStoryRework.AI.dll »), et faire signaler l'ancienne DLL par le plugin au démarrage.*
2. Les pages Nexus 5 à 9 gardent leur numéro et changent seulement de titre. Les modifier est une action publique : je te demanderai l'accord au moment de publier.

## Captures en jeu (demande du 13/12)

Je ne peux pas prendre les captures moi-même : c'est toi qui les feras pendant ton test, par la touche de capture de Steam (F12) ou celle de Windows (Win+Maj+S). Dépose-les dans `captures\` à la racine du dépôt (dossier ignoré par git), avec n'importe quel nom. Je les trierai, les recadrerai et les compresserai, puis je les placerai dans :
- les README (GitHub, Thunderstore) ;
- la galerie « Media » de chaque page Nexus (avec ton accord) ;
- la page d'accueil du dépôt.

Liste proposée (1 à 3 images par ligne suffisent) :

| Mod | À capturer |
|---|---|
| Smarter Bricktrons (IA) | <ul><li>un chantier où les ouvriers se répartissent bien ;</li><li>le résumé d'un projet (`CsrSummary`) ;</li><li>la fenêtre F1 des réglages.</li></ul> |
| Logistics | <ul><li>une brouette poussée pleine ;</li><li>la roue de la brouette avec les nouveaux ordres ;</li><li>l'abri à brouettes ;</li><li>des échelles sur un mur.</li></ul> |
| Arcane | <ul><li>l'autel à cristal flottant en marche ;</li><li>le portail, et si possible une téléportation (lucioles) ;</li><li>le mage bâtisseur au travail ;</li><li>le cristal bleu.</li></ul> |
| Weather | <ul><li>pluie ;</li><li>orage avec un éclair ;</li><li>neige sur une carte d'hiver ;</li><li>brouillard ;</li><li>le bandeau d'annonce.</li></ul> |
| Performance | une image avant/après n'apporte rien. *Recommandation : pas de capture, juste les chiffres du journal.* |
| Diagnostics | l'affichage F10/F11. |

Questions :
1. Faut-il mettre les captures dans le dépôt, dans `docs/captures/` en JPEG d'environ 200 Ko, pour que les README GitHub et Thunderstore puissent les afficher ? Ce ne sont pas des fichiers du jeu, mais des images de ta partie. *Recommandation : oui.* — **Décidé le 13/12 : oui.**
2. Faut-il aussi un GIF court, par exemple d'un orage ou d'une téléportation ? **Décidé le 13/12 : oui, pour Weather et Arcane** (outil `outils/Convertir-Capture.py`). *Recommandation : oui pour Weather et Arcane, si tu as un outil d'enregistrement (la Xbox Game Bar, Win+Alt+R, enregistre en vidéo ; je la convertirai).*

## Diag, outil de dépannage (décision du 13/12)

- **Décidé** : Diag reste publié comme outil de dépannage, « à n'installer que si on vous le demande dans un rapport de bug ».
  Il n'est cité que dans la section « Signaler un bug » du README de l'IA et dans le tableau du README du dépôt.
- **Décidé** : Diag n'est republié que si ses propres fichiers changent ; un changement de `mods/Commun/` seul donne un
  avertissement de `Verifier-Depot.py`, pas une erreur.
- **À faire à la prochaine publication** (action publique, avec ton accord) : en tête de la description Nexus du mod 9,
  « Troubleshooting tool: install it only if asked to in a bug report. / Outil de dépannage : à n'installer que si on
  vous le demande. » Le manifest Thunderstore le dit déjà ; il ne change qu'avec une nouvelle version de Diag.

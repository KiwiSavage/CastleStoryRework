# Décisions de conception

Historique des questions posées pendant les cycles (depuis la demande du 13/12/2026 : « poste tes questions dans un
fichier à part ») et des décisions prises. Anciennement `QUESTIONS.md`. Depuis le 20/12/2026, les questions encore
ouvertes sont suivies sur GitHub par des issues `question` (projet « Castle Story Rework – Roadmap ») ; ce fichier
garde l'historique et reçoit chaque décision prise, avec sa date.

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
    - les identifiants BepInEx (`fr.kiwisavage.castlestoryrework.ai`…), pour que les réglages F1 restent valables ;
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

## Outils améliorés (Logistique, fiche `docs/design/outils-ameliores.md`)

- **Constat** : dans le jeu d'origine, l'« efficacité » d'un outil sert seulement à choisir où aller le chercher, pas à
  travailler plus vite, et les ouvriers créent leurs outils à la volée. Une simple hache plus forte ne servirait donc
  à rien : la fiche propose une **trousse d'outils** portée comme accessoire, qui accélère les gestes de travail.
- **Questions** (recommandation entre parenthèses ; sans réponse, je pars sur la recommandation) :
  1. Trousse unique par palier ou outils fabriqués un par un ? (trousse : une recette par palier, rien lâché au sol)
  2. Atelier de fabrication ? (la forge, qui n'a que 2 recettes)
  3. Paliers ? (deux : fer ×1,5 et renforcé ×2 ; ×3 rendrait le terrassement trivial)
  4. Coûts ? (fer : 2 fer + 2 planches ; renforcé : 4 fer + 1 rouage + 2 planches, à ajuster après test)
  5. Usure ? (aucune, comme les kits et le mage)
  6. La construction n'est presque pas accélérée (le marteau ne sert qu'à la pose) : l'accepter et le dire dans
     l'infobulle ? (oui)
  7. Palier renforcé au cristal purifié quand Magique est installé ? (non : pas de recette qui change selon les plugins)
  8. Les ouvriers équipés sont-ils choisis en priorité pour abattre et creuser ? (non, le joueur garde le contrôle)
  9. Accélérer l'animation ou multiplier les dégâts par coup ? (l'animation, les dégâts seulement en repli)
  10. Sauvegarde avec trousses chargée sans Logistique : prise en charge ? (non, le dire dans le README)

## Effets visuels de la pluie (Météo, fiche `docs/design/meteo-effets-pluie.md`)

- **Constat** : le terrain (morceaux de niveau de détail 0), les blocs du château (couche 10) et la nature (couche 17)
  ont des colliders : la pluie peut s'arrêter dessus avec le module de collision des particules d'Unity, sans parcourir
  les voxels. Les shaders du terrain et des blocs sont des shaders maison dont on ne connaît pas les propriétés.
- **Questions** (recommandation entre parenthèses ; sans réponse, je pars sur la recommandation) :
  1. Ordre : arrêt par les toits + éclaboussures, puis éclaboussures aux pieds dans ce cycle ; surfaces mouillées
     après diagnostic ; bords de toit et flaques plus tard ? (oui)
  2. Éclaboussures aux pieds des personnages activées par défaut ? (oui : coût faible, visibles de près seulement,
     désactivables)
  3. Si les gerbes trahissent un château ennemi caché sous le brouillard de guerre en conquête, faut-il les couper
     dans les zones non explorées ? (vérifier d'abord en jeu ; si oui, couper les éclaboussures en conquête et en
     multijoueur, garder l'arrêt par les toits)
  4. Surfaces mouillées : tenter une brillance sur les matières d'origine après le diagnostic, ou garder seulement
     l'assombrissement par la lumière ? (décider sur la ligne `[Météo] surfaces : …` ; sans propriété utilisable,
     abandonner, pas de remplacement de shaders)
  5. Neige arrêtée par les toits avec le même réglage ? (oui)

## Personnalisation des Bricktrons gagnée en jouant (ROADMAP, demande du 13/12)

- **Constat** : la demande est notée dans `docs/ROADMAP.md`. Avant la fiche du game-designer, il reste des choix de cadrage.
  Les personnalisations seront tirées des assets du jeu (chapeaux, couleurs, accessoires des professions) : aucun
  modèle externe.
- **Questions** (recommandation entre parenthèses ; sans réponse, je pars sur la recommandation) :
  1. Dans quel plugin ? (un nouveau plugin autonome « Bricktrons personnalisés », qui ne dépend que de l'IA pour les
     icônes ; l'IA reste sans contenu)
  2. Les points se gagnent par partie ou s'accumulent d'une partie à l'autre ? (cumulés sur le poste, dans un fichier
     de BepInEx, pour garder l'envie de jouer ; remise à zéro possible dans F1)
  3. Comment gagner des points ? (blocs posés, ressources récoltées, vagues de Corruptrons repoussées, jours survécus ;
     barème réglable)
  4. Esthétique seulement, ou aussi de petits bonus ? (esthétique par défaut ; bonus légers derrière un réglage F1
     coupé par défaut, et toujours coupés en multijoueur)
  5. En multijoueur, les autres joueurs voient-ils les personnalisations ? (oui si tous ont le plugin, par un message
     réseau envoyé aux seules connexions annoncées, nouveau numéro 9440)

## Retours de test en attente (cycle IA 0.41.2 / Logistique 0.1.2 / Magique 0.2.0 / Météo 0.1.0)

- **Constat** : les DLL sont installées dans `work`, rien n'est encore vu en jeu.
- **Questions** (recommandation entre parenthèses ; sans réponse, je pars sur la recommandation) :
  1. Nouvelle pluie : volume, densité des gouttes, grave ou aigu, tremblement de hauteur gênant ? (garder les réglages
     actuels tant qu'aucun retour ; le tremblement est réglable)
  2. Icône du mage : le portrait dépasse-t-il les autres en hauteur ? (si oui, le recadrer à la taille des autres
     portraits)
  3. Kit de mage bloqué dans la file : merci d'exporter le journal après un essai, les lignes `[Mage] kit` disent
     quelle pièce bloque. (pistes : pas de tissu, aucun râtelier n'accepte la baguette, rangement automatique coupé)
  4. Trousses : elles ne se déposent pas encore au râtelier, et le mage peut en prendre une. Faut-il l'en exclure ?
     (oui : inscrire le mage à `Ouvriers.Exclus` pour les trousses)

## Fiche « Personnalisation des Bricktrons » : questions du game-designer (13/12)

- **Constat** : la fiche `docs/design/personnalisation-bricktrons.md` est écrite (plugin `mods/Garderobe`, points
  cumulés sur le poste, garde-robe dans la roue, messages réseau 9441/9442 depuis le 16/12). Ses 8 questions ouvertes sont à la fin de
  la fiche (section « Questions ouvertes ») ; sans réponse, je pars sur ses recommandations.
- **Questions** à trancher en priorité (recommandation entre parenthèses) :
  1. Le plugin dépend-il de l'IA pour le bouton de roue (Superpositions) en plus des icônes ? (oui)
  2. Apparences rangées dans un fichier compagnon à côté de la sauvegarde ? (oui, la sauvegarde du jeu reste intacte)
  3. Points gagnés aussi en bac à sable ? (non)
  4. Chapeaux de métier exclus de la garde-robe ? (oui, pour garder les métiers lisibles)

## Plantage au retour au menu après « Erreur » au chargement (13/12)

- **Constat** : la partie affiche la fenêtre « Erreur » du jeu pendant le chargement, puis le jeu plante (`mono.dll`)
  en revenant au menu. L'exception n'était écrite nulle part ; l'IA la recopie maintenant dans `LogOutput.log`
  (lignes `[Chargement]`).
- **Question** : relancer la même partie et me prévenir ; je corrige d'après la ligne `[Chargement]`. (si l'erreur vient
  d'un plugin de contenu, je le corrige ; si elle vient du jeu, je l'intercepte pour que la partie se charge)

## Traductions (13/12)

- **Constat** : les textes vus par le joueur suivent la langue du jeu (français ou anglais) dans les six mods. Perf
  passe en 0.9.2 (code commun). Le nom de l'abri à brouettes reste en français (plan sans clé de traduction).
- **Questions** :
  1. Traduire aussi l'affichage des réglages F1 en anglais pour un jeu en anglais, sans changer les clés des `.cfg` ?
     (oui, table anglaise dans `NomsFrancais.cs`)
  2. Diag reste-t-il seulement en français ? (oui, outil de dépannage)

## Pont-levis et herse : choix faits en attendant ta réponse (14/12)

- **Constat** : le pont-levis et la herse sont codés dans Logistique 0.1.2 (fiche `docs/design/pont-levis-herse.md`),
  pas encore testés en jeu. Les 8 questions de la fiche ont reçu le choix recommandé ; ce qui est réglable est dans F1,
  section « Pont-levis et herse ».
- **Choix faits** (réglage F1 entre parenthèses) :
  1. Pas de Bricktron au treuil : l'ordre de la roue suffit, la manœuvre prend quelques secondes (`DureeManoeuvre`, 9 s).
  2. En relevant le pont, vos Bricktrons sur le tablier ont jusqu'à 10 s pour descendre ; les ennemis, eux, tombent
     (`AttenteLibre`, 10 s ; 0 = tout de suite).
  3. Taille fixe : celle de la porte lourde, avec un tablier de 4 cases devant.
  4. La herse baissée bloque tout le monde, vos Bricktrons compris.
  5. Coûts : pont 12 planches + 4 fer, herse 4 planches + 8 fer ; herse 150 % plus solide que la porte lourde
     (`SoliditeHerse`, 50 à 300).
  6. Pas de fermeture automatique à l'arrivée des ennemis (prévue plus tard, avec le mod Ennemis).
  7. L'état n'est pas sauvegardé : au chargement, le pont est abaissé et la herse levée (personne n'est coincé).
  8. Pas de son nouveau : la porte d'origine joue le sien.
- **Question** : un de ces choix te gêne-t-il ? (sinon je les garde)

## Pont-levis : chute des ennemis (relecture du 14/12)
La fiche (`docs/design/pont-levis-herse.md`, critère 5) prévoit qu'un ennemi resté sur le tablier tombe quand on relève le pont. Ce n'est pas codé : relever le pont retire seulement les cases praticables. J'ai donc retiré cette promesse des infobulles et du README.
**Choix par défaut :** voir d'abord en jeu ce que fait un Corruptron resté sur le tablier. S'il reste suspendu dans le vide, ajouter une vraie chute (poussée dans le fossé, dégâts de chute du jeu). Réponse attendue : **garder la chute dans la fiche** ou **la retirer**.

## Nom de l'abri à brouettes en anglais (16/12)
Le nom d'un plan sauvegardé n'apparaît que dans le champ de saisie du plan sélectionné (menu des plans), et ce nom
sert aussi de chemin de sauvegarde du plan. L'afficher traduit risquerait de renommer ton plan au moindre clic dans
le champ.
**Choix par défaut :** le nom reste « Abri a brouettes » dans toutes les langues ; tu peux le renommer en jeu.
**Autre possibilité :** installer le plan sous le nom « Wheelbarrow shed » quand le jeu est en anglais, seulement à
la première installation (un plan déjà copié garde son nom). Réponse attendue : **garder** ou **installer selon la langue**.
— **Sans objet le 20/12 :** « On va supprimer l'abri des brouette, ca ne sert à rien » : le plan est retiré de Logistics 0.2.1 (#36 fermée).

## Agriculture 0.1.0 : choix faits pendant le codage (16/12)
Le développeur a pris les décisions ci-dessous pour ne pas bloquer la V1. Chacune peut être changée après le test en jeu.
1. **Nom anglais** : le paquet s'appelle `CastleStoryRework_Agriculture` et le README dit « Agriculture (farming) ». La fiche proposait aussi « Farming ». **Choix par défaut :** garder « Agriculture » partout, comme Logistique et Magique. Réponse attendue : **garder** ou **renommer en Farming**. — **Répondu le 18/12 : renommer en Farming** (à la prochaine publication, avec les autres).
2. **Numéro réseau de l'annonce** : l'invité s'annonce sur le n° **9440**, un numéro nouveau, et l'hôte envoie l'état sur le n° 9433. Il faut l'ajouter à la liste des numéros dans `CLAUDE.md`.
3. **Sauvegarde** : la liste des cases semées est écrite dans un fichier à part, `csr_agriculture.json`, à côté de `plants.json`. La croissance est déjà sauvée par le jeu. Si ce fichier manque (sauvegarde copiée sans lui), les plantes restent mais ne sont plus des cultures.
4. **Après un rechargement**, le resemis d'une case garde sa faction (son nom est sauvé avec la case) et va dans un projet de construction de repli de cette faction. Le créateur d'origine n'est pas connu : c'est l'utilisateur local de l'hôte qui est noté. Cela gêne-t-il en multijoueur ?
9. **Case libre** : suite à la relecture, une case qui porte une plante sauvage est refusée (plan rouge), comme le dit la fiche. Il faut d'abord récolter la plante. Si c'est trop contraignant, on peut accepter la plante sauvage, mais il faudrait alors annuler la tâche de récolte qui la vise.
5. **Coût de la graine** : la plage va de 1 à 5 fibres, et non de 0 à 5 comme dans la fiche. Un plan qui ne coûte rien ne serait jamais « rempli » par les bâtisseurs.
6. **Messages « Pose refusée » et « Plafond atteint »** : ils ne sont pas affichés en V1. Seul le rouge du plan les signale, et le plafond est écrit dans le journal. Faut-il un message à l'écran ?
7. **Sauvegarde ouverte sans le plugin** : les plans Champ pas encore semés y figurent. Le critère 11 vérifiera ce que fait le jeu. Le README conseille d'annuler ces plans avant de retirer le plugin.
8. **GitHub** : l'étiquette « mod: Agriculture » doit être créée sur le dépôt pour que `etiquettes.yml` puisse la poser.

## Accords en attente après Agriculture 0.1.0 (16/12)
Rien de tout cela n'est fait sans ta réponse :
1. Ajouter Agriculture (plugin de contenu, dépend de l'IA) et le numéro réseau 9440 (annonce d'un invité) à `CLAUDE.md` ?
2. Créer l'étiquette GitHub « mod: Agriculture » sur le dépôt (utilisée par `etiquettes.yml`) ?
3. Supprimer `mods/bash.exe.stackdump` (fichier de plantage de bash, sans rapport avec les mods) ?

## Numéros réseau de la personnalisation (16/12)

- **Constat** : la fiche `docs/design/personnalisation-bricktrons.md` réservait 9440 et 9441, mais 9440 est maintenant
  pris par l'annonce d'Agriculture.
- **Choix fait en attendant ta réponse** : la personnalisation prendra **9441** (apparences) et **9442** (annonce
  « j'ai le plugin »), à ajouter à la liste de `CLAUDE.md` avec ton accord, au moment où le mod sera codé.

## Ennemis 0.1.0 : choix faits pendant le codage (16/12)
Le développeur a pris les décisions ci-dessous pour ne pas bloquer la V1. Chacune peut être changée après le test en jeu.
1. **Deux réglages en plus** de la fiche : `AltitudeVol` (9 blocs au-dessus du sol, la fiche disait 8-12) et
   `PVVolants` (60 % des PV d'un Corruptron, la fiche le fixait).
2. **Numéro de vague en Conquête** : il n'y a pas de vague, seulement des attaques. Un compteur `Registry.CsrAttaques`
   (sauvegardé avec la partie) compte les attaques sur tes cristaux et sert pour `PremiereVague` : les volants arrivent
   à partir de la 4e attaque.
3. **Règle des toits** : un Bricktron est protégé s'il y a un voxel plein (bloc ou rocher) jusqu'à 7 blocs au-dessus de
   ses pieds, soit 6 blocs au-dessus de sa tête, comme le dit la fiche. Un arbre ne compte pas, car ce n'est pas un voxel.
4. **Blocs du sommet** : cherchés autour de la balise du raid (le cristal visé), dans un rayon de `RayonCible` limité à
   20 blocs, pour borner le coût. Un château plus étendu n'est attaqué que près du cristal.
5. **Réseau** : pas de message n° 9434 en V1. Les invités voient la position que le jeu transmet pour tout Corruptron.
   Si le vol saccade chez un invité, le message de la fiche (cible et altitude 4 fois par seconde) sera ajouté.
6. **IA du Corruptron coupée** pendant le vol (sa `Labor` est désactivée) : c'est le plugin qui choisit les cibles.
   À vérifier : les archers tirent-ils bien sur une unité dans cet état ?
7. **Apparence** : aucune en V1, faute de fiche de personnage. Le volant est un Corruptron figé dans sa dernière pose,
   qui oscille légèrement. Corps de Minitron, teinte et particules attendent la fiche du character-designer.
8. **Alerte** : affichée une seule fois par session, à la première vague qui contient des volants, et seulement chez
   l'hôte (pas de message réseau).
9. **Eau** : pas de contrôle de l'eau. Un volant ne se pose que sur un bloc posé par un joueur, donc jamais dans l'eau,
   mais il peut piquer sur un Bricktron qui nage.
10. **Nom du paquet** : `CastleStoryRework_Ennemis` (règle du vérificateur : nom du dossier), README titré « Enemies ».
11. **GitHub** : l'étiquette « mod: Ennemis » doit être créée sur le dépôt pour que `etiquettes.yml` puisse la poser.
    Faut-il aussi ajouter Ennemis à la liste des plugins de `CLAUDE.md` ? Rien n'est fait sans ton accord.

## Rival 0.1.0 : choix faits pendant le codage (16/12)
Le développeur a pris les décisions ci-dessous pour livrer un socle jouable. Chacune peut être changée après le test en jeu.
1. **Activation** : pas d'option dans le menu de Conquête en V1 (il faudrait modifier l'interface Coherent). Le réglage
   F1 `Actif` (vrai par défaut) ajoute le Rival à **toute nouvelle Conquête solo** ; `Actif` = faux redonne la Conquête
   d'origine. Faut-il plutôt le laisser faux par défaut ?
2. **Couleur du Rival** : la première couleur libre dans l'ordre rouge, vert, orange, bleu. Ses relations (ennemi du
   joueur, ennemi des Corrompus) sont posées dès ce choix, avant la répartition des cristaux, pour que le jeu le place
   loin du joueur. Une carte à un seul point de départ n'a pas de Rival (message à l'écran).
3. **Socle de la V1** : les ouvriers du Rival sont des Bricktrons du jeu, sans tâche (ils flânent autour du cristal) ;
   ils ne récoltent ni ne construisent. Le budget est virtuel et la base est **posée d'un coup** (20 blocs par image)
   au départ, par le système de plans du jeu. La vraie économie est notée pour la V2 dans la ROADMAP.
4. **Base** : générée dans le code (`RivalBase.cs`) plutôt que lue dans un fichier de plan : enceinte de rayon 8,
   hauteur 3, créneaux, porte de 3 blocs tournée vers le cristal du joueur, deux tours 3×3 de 5 blocs aux coins
   avant, caserne 5×5 couverte à l'arrière, deux palettes. Fondations jusqu'à 12 blocs ; une colonne au-dessus du vide
   est sautée. Pas de vraie porte (ouverture libre). Si moins de la moitié des blocs a pu être posée (relief), la
   réparation est coupée pour la partie.
5. **Réparation** : un bloc manquant depuis 60 s est reposé d'un coup (pas par un ouvrier) si aucun Bricktron ennemi
   n'est à moins de 20 blocs, 10 blocs au plus toutes les 5 s. Réglage `Reparation`.
6. **Budget** : `RevenuRival` points par minute (6), ×0,6 / ×1 / ×1,5 selon la difficulté, plafonné à 3 × `PlafondRival`.
   Chevalier ou archer : 3 points, 2 achats au plus par pas, 60 % chevaliers / 40 % archers. Un ouvrier perdu est
   remplacé gratuitement toutes les 60 s, jusqu'à 6. Pas de hallebardiers ni d'artificiers en V1.
7. **Attaques** : première après `DelaiPremiereAttaque` (15 min, sans multiplicateur de difficulté), puis toutes les
   `IntervalleAttaque` s (9 min en Normal, 12 en Facile, 6 en Difficile). `PartDefense` (40 %) des soldats reste en
   garnison. L'attaque réutilise le raid du jeu (`RaidProject` vers le cristal maison du joueur), avec des Bricktrons
   au lieu de Corruptrons : leur comportement dans ce raid est à vérifier en jeu. Alerte à l'écran 30 s avant.
8. **Vision** : en Difficile, `hasGlobalFogVision` est mis sur la faction rivale (« triche » de la fiche).
9. **Corrompus** : moitié moins de cristaux corrompus (arrondi au-dessus), retirés après la répartition et seulement si le Rival a reçu un point de départ. Leurs attaques peuvent viser aussi le
   cristal du Rival, comme celui d'un joueur. Si aucun cristal corrompu ne reste (tous les points de départ pris),
   les missions de raid sont coupées.
10. **Sauvegarde** : l'état du Rival (faction, budget, minuteries, blocs de la base) est sauvé avec la partie. La
    garnison est gardée sur le cristal maison pour être retrouvée au chargement (à vérifier en jeu) ; sinon les
    soldats, même partis en attaque, y reviennent. Sans le plugin, la couleur rivale reste sur la
    carte, inerte.
11. **À vérifier en jeu, non garanti par le code** : que la destruction du cristal maison du Rival compte bien comme
    une élimination pour la victoire du joueur (le Rival n'est pas `isAI`) ; que le plafond de population et les
    lucioles du jeu ne gênent pas une faction sans joueur.
12. **GitHub** : l'étiquette « mod: Rival » doit être créée sur le dépôt pour `etiquettes.yml`. Faut-il ajouter Rival
    à la liste des plugins et des messages réseau de `CLAUDE.md` ? Rien n'est fait sans ton accord.

## Rival 0.1.0 : attaque et nom du mode (18/12)
Choix faits par le développeur après la partie du 18/12. Chacun peut être changé après le test en jeu.
1. **Joueur hors d'atteinte** (relief, pas d'escalier, île) : un soldat bloqué 30 s ou après 3 échecs de chemin vise
   un relais posé 40 blocs plus loin vers le joueur, puis le suivant ; si même le relais échoue, il est déclaré « sans
   chemin », rentre à son cristal, et le journal l'écrit une fois par attaque. **Recommandation** : garder ce
   comportement en V1 (pas de soldat figé au pied d'une falaise) ; en V2, des ouvriers rivaux qui posent escaliers,
   échelles ou ponts vers le joueur. L'ancien point 7 (attaque par le `RaidProject` du jeu) est remplacé : les
   chevaliers et archers ne consultent jamais un projet, ils reçoivent maintenant l'ordre « attaquer en se déplaçant ».
2. **« Conquête » dans les listes de sauvegardes** : une partie Rival est sauvée comme Conquête (pour se recharger sans
   le plugin), et la liste « Charger une partie » comme la liste des sauvegardes en jeu affichent le mode de cette
   méta (`__LASTPLAYED_GAMEMODE`). Le changer à l'affichage demande une clé de méta en plus, lue par ces deux menus.
   **Recommandation** : laisser ainsi en 0.1.0 ; plus tard, une clé `csr_mode = rival` écrite à côté, lue seulement
   pour l'affichage (le jeu sans le plugin l'ignore).
3. **« Similaire » dans le menu de sauvegarde en jeu** : le jeu regroupe les sauvegardes du même mode. Dans une
   nouvelle partie Rival (mode `rival`), les anciennes sauvegardes Rival (méta `conquest`) tombent sous « Autres » ;
   dans une partie rechargée, le titre de la section dit « Conquête ». **Recommandation** : même solution que le
   point 2, en même temps.
4. **Joueur inatteignable à pied** (retour du 18/12 : « le rival ne peut pas sortir de son château ») : une analyse
   orientée du graphe de chemin remplace la vérification par régions (qui ne voit pas le sens des descentes). Quand
   aucun chemin ne monte jusqu'au joueur, choix retenu : ralliement sur un Bricktron du joueur atteignable, sinon
   **repli** (réglage `RepliSiInatteignable`, vrai par défaut) : les soldats vont au point atteignable le plus proche du
   cristal du joueur, y restent 3 min, puis rentrent, et l'attaque suivante attend le délai doublé. Autres possibilités
   écartées pour la V1 : annuler sans rien montrer (le joueur croit que le Rival ne fait rien, c'est le retour reçu) ;
   casser des blocs pour monter (le jeu n'offre au chemin que `canBreakVoxels`, sans API simple de destruction côté
   plugin, et ce serait injouable sur une falaise de 80 blocs). **Recommandation** : garder le repli en V1 ; en V2, des
   ouvriers rivaux qui posent un escalier ou des échelles (Logistique) depuis le point de repli vers le joueur, ce qui
   rendrait l'attaque réelle et visible.
5. **Base fermée par la réparation** : la porte n'est jamais réparée, mais un mur rebouché pourrait fermer la seule
   sortie si la porte est obstruée (terrain, objets). Avant chaque réparation, le plugin vérifie qu'une sortie reste
   avec les blocs reposés ; sinon les blocs du chemin de sortie actuel sont laissés ouverts. **Recommandation** :
   garder ; pas de brèche automatique dans une base fermée par le terrain (signalée seulement dans le journal).

## Logistique 0.1.2 : rails et wagons, choix faits pendant le codage (16/12)

Choix retenus (recommandations de `docs/design/rails-wagons.md`) : un ouvrier pousse le wagon ; pas d'aiguillage, rails
posés un par un ; les porteurs qui passent chargent le wagon ; vidage au stockage le plus proche à 12 cases ; aucun
Bricktron dans le wagon ; wagon 24 objets pour 6 planches + 2 fer ; rail 1 planche + 1 fer ; pas de collision.

Écarts et limites de la V1 :
1. **Wagon hors rail** : pas de fantôme rouge (le plan de palette ne sait pas refuser une case). Le wagon est accroché
   à la voie la plus proche à moins de 1,6 m ; plus loin il reste **inerte** et le bandeau dit « Le wagon doit être posé
   sur un rail. » (chez tous les joueurs). Une fois accroché, le wagon et un rail partagent la même case.
2. **Voie** : une chaîne d'au moins 2 rails avec exactement 2 bouts. Un croisement, une fourche ou une boucle rend la
   voie inutilisable (journal « n rail(s) hors de toute voie ») ; deux rails parallèles côte à côte se relient. Le sens
   d'un rail en pente est trouvé seul (côté qui rejoint un rail plus haut) ; la pente demande que l'ouvrier puisse
   marcher à côté.
3. **Rails** : ce sont des palettes fermées au stockage ; leur roue reste celle de la palette.
4. **Chargement** : le wagon n'est ouvert au rangement qu'à l'arrêt au bout de chargement (choisi toutes les 10 s :
   le plus loin d'un stockage). La capacité est approchée (fermeture par `HasRoomFor`, une charge peut la dépasser un
   peu). L'affichage du contenu est celui de la palette (tas). Relecture : les Bricktrons ne puisent plus dans un
   wagon en chargement ou en route (postfixe `Recepteur.Carries(Ressource)`, qui filtre aussi les appels Lua) ; ils
   peuvent prendre dans un wagon arrivé au bout de déchargement.
5. **Poussée** : le wagon avance seul le long de la voie tant que l'ouvrier est à moins de 3 m ; l'ouvrier marche à
   côté ou devant. Un ouvrier oisif est préféré pendant 20 s, puis n'importe quel ouvrier libre. L'IA du jeu peut encore
   lui donner une tâche pendant la poussée (`Ouvriers.Exclus` ne couvre que les plugins) : le wagon s'arrête alors et
   un autre ouvrier est cherché.
6. **Voie modifiée** pendant un trajet (rail ajouté ou détruit) : le wagon s'arrête et l'ouvrier est libéré, même si
   le rail touché est loin du wagon.
7. **Sauvegarde** : le wagon et son contenu sont sauvés comme une palette ; l'état du trajet et le mode « Attendre
   qu'il soit plein » ne le sont pas (au chargement, le wagon reprend en attente sur la voie).
8. **Multijoueur** : wagons pilotés par l'hôte ; positions envoyées par le message des brouettes (n° 9431, nouveau
   type d'objet), aux seuls invités annoncés (9438) ; **aucun nouveau numéro**. Ordres de roue **hôte seulement**.
9. **Réglage `Activer` faux** : les objets et les plans sont toujours créés (sauvegardes) ; seules les entrées du menu
   disparaissent (globale Lua `CsrRailsInactifs`) et les wagons posés restent inertes.
10. **Point d'extension de l'IA** : aucun n'a été ajouté. Un moyen d'exclure le pousseur des tâches de l'IA du jeu
    (pas seulement des plugins) rendrait la poussée plus sûre : à décider.

## Garderobe 0.1.0 : choix faits pendant le codage (16/12)
Le développeur a pris les décisions ci-dessous pour livrer un socle jouable. Chacune peut être changée après le test en jeu.
1. **Accès** : le sous-menu « Garde-robe » prend la place du trou (`Hole`) des menus `ArcherSelf`, `BuilderSelf` et
   `KnightSelf` de la roue : clic droit maintenu sur **son propre** Bricktron sélectionné seul. Les autres métiers
   (hallebardier, arbalétrier, alchimiste, artificier) n'ont pas de menu « Self » dans le jeu : pas de garde-robe pour
   eux en V1. La roue se ferme après chaque clic (comportement du jeu) : il faut la rouvrir pour enchaîner.
2. **Paliers** : débloqués **dans l'ordre**, en dépensant les points (prix réglables, 100 / 250 / 500 / 1000 / 2000 /
   3000). Le bouton « Débloquer » n'apparaît que si le palier suivant est abordable.
3. **Points** : 1 par bloc terminé (plafond 300 par jour de jeu), 1 pour 5 ressources déposées (plafond 200), 10 par
   aube, 25 par vague repoussée (Invasion). Blocs et ressources ne sont comptés que chez l'hôte ou en solo, et seul un bloc vraiment construit compte (la pose
   instantanée du bac à sable, qui appelle aussi `MorphToObject`, ne rapporte rien). Un bloc reposé au même
   endroit le même jour ne compte qu'une fois. Rien en bac à sable par défaut (`PointsBacASable`), rien dans l'éditeur.
4. **Chapeaux à tête repliée** (citrouille, œil, extraterrestre) : le script d'Halloween repliait la tête du
   Bricktron ; la V1 ne la replie pas (elle ne touche pas au corps du jeu) et pose le modèle à l'échelle du script.
   À regarder en jeu : si la tête dépasse, passer ces trois chapeaux en « casque » (tête cachée) dans une version suivante.
5. **Casque et chapeau de métier** : prioritaires ; le chapeau de la garde-robe est caché tant que la tête est occupée.
   Le sac est caché tant que son emplacement est pris par un outil du jeu, mais **pas** pendant un portage de ressources.
6. **Multijoueur** : V1 **locale** (apparences vues seulement par soi), aucun message réseau ; 9441 / 9442 restent
   proposés et ne sont à ajouter à la liste de `CLAUDE.md` qu'avec ton accord, quand l'apparence sera diffusée.
7. **Rechargement** : `csr_garderobe.json` garde la position et le métier de chaque Bricktron habillé ; au chargement,
   l'apparence revient au Bricktron libre le plus proche (2 blocs au plus). Le jeu n'a pas d'identifiant stable de
   Bricktron accessible sans toucher sa sauvegarde.
8. **`ApparencesAuHasard`** : faux par défaut (les nouveaux Bricktrons gardent l'apparence d'origine).
9. **Points d'extension de l'IA** : aucun ajouté. Un événement « bloc terminé par la faction X » et « ressource déposée »
   dans l'IA éviterait à chaque plugin de patcher `Blueprint.MorphToObject` et `CompoundRecepteur.AddRessource` (plusieurs
   plugins patchent déjà l'une ou l'autre) : à décider.

## Partie du 16/12 et Garde-robe (18/12)
Bilan de la partie du 16/12 (retiré du dépôt le 20/12, dans l'historique git). Correctifs en cours (forge, base du Rival, kit de mage).
1. La base du Rival était-elle visible, et ses soldats en sortaient-ils ? Ses attaques sont-elles arrivées jusqu'à toi ?
2. La forge s'est-elle figée (file ou affichage) quand tu as voulu fabriquer des trousses d'outils ?
3. As-tu commandé un kit de mage à l'atelier ? Le mage a-t-il été fabriqué ?
4. Une brouette restait-elle bloquée devant un escalier vers 474,135,384 ?
5. Proposition : mettre `WriteUnityLog = true` dans `BepInEx.cfg` de `work/` pendant les tests (certaines erreurs ne vont
   que dans `output_log.txt`). Recommandé : oui.
6. Garde-robe : le bouton « Débloquer » n'apparaît que si le palier est abordable (pas de « Il manque N points ») ; chez le
   chevalier et l'archer, le chapeau est toujours caché par le casque. Garder ainsi en V1 ? Recommandé : afficher
   « Il manque N points » en bouton grisé, et laisser le casque passer avant.

## Mod pack complet (18/12) — répondu le 18/12

Décisions de l'utilisateur : recommandations acceptées (pas de Diag, BepInEx dans le zip tout-en-un, nom
« Castle Story Rework – Complete Pack ») ; sur Nexus, **les deux** : un zip sur une nouvelle page et une Collection.

### Mod pack : outillage (18/12), questions et choix faits

1. **Ligne proposée pour `CLAUDE.md`** (non ajoutée, il faut ton accord), dans « Publication » :
   « - **Complete Pack** (`mods/Pack/`, pas un plugin) : `composition.json` est le point unique qui dit quels mods
     entrent dans le pack (`publie`), sous quel nom de paquet et quelle DLL ; sa version est celle de
     `publication/manifest.json` (tag `pack-v<version>`), à augmenter quand un mod du pack change.
     `Construire-Paquets.ps1 -Mod Pack` fait un zip Thunderstore sans DLL et un zip tout-en-un (BepInEx 5 de
     `work/`, DLL des mods publiés sauf Diag, ConfigManager, licences) ; `Verifier-Depot.py` vérifie que les
     dépendances suivent `Plugin.Version`. »
2. **Mods non publiés** (Météo, Agriculture, Ennemis, Rival, Garde-robe) : présents dans `composition.json` avec
   `publie: false` et annoncés « à venir » dans le README du pack, mais **absents des dépendances et du zip** :
   Thunderstore refuse une dépendance vers un paquet qui n'existe pas. À leur publication : passer `publie` à `true`,
   ajouter la dépendance et la ligne du tableau du README (le vérificateur le signale), augmenter la version du pack.
3. **ConfigManager** : **tranché le 19/12/2026** : publié à part sur Thunderstore
   (*CastleStoryRework_ConfigurationManager* 19.1.0), dépendance du Complete Pack 0.3.0.
4. **Noms anglais et GUID `fr.kiwisavage`** : à appliquer au prochain renommage, en un seul endroit pour le pack
   (`mods/Pack/composition.json` : champs `paquet`, puis les dépendances du manifest et le tableau du README, que le
   vérificateur contrôle).
5. **Publication automatique** : `tags.yml` posera le tag `pack-v0.1.0` (`Taguer-Versions.py` connaît le préfixe),
   mais `publier.yml` ne sait pas encore publier un pack (pas de DLL, zip tout-en-un). À traiter au moment de la
   publication : sur Thunderstore, le pack devra être rangé dans la catégorie « modpacks » ; il n'y a pas de zip
   `-manuel` pour le pack (le zip `-tout-en-un` le remplace sur Nexus et GitHub). Ou publier le pack à la main la
   première fois.
6. **Version de BepInEx** : le zip tout-en-un prend BepInEx 5.4.23.6 de `work/`, le manifest dépend de
   `BepInEx-BepInExPack-5.4.2305` (même série 5.4.23). À garder alignés si BepInEx est mis à jour.
7. **Licences** : `mods/Pack/licences/` (BepInEx 5.4.23.6 et UnityDoorstop 4.6.0 LGPL-2.1, HarmonyX, MonoMod et
   Mono.Cecil MIT, ConfigurationManager LGPL-3.0 et le texte de la GPL-3.0 qu'elle complète), copiées dans
   `BepInEx/licences/` du zip. `LISEZMOI-licences.txt` donne des liens figés sur les versions incluses (commit 4865251 de
   BepInEx, tag v4.6.0 de Doorstop), signale que ConfigurationManager est modifié (décembre 2026) et pointe vers sa
   source exacte au tag `pack-v<version>`. Pour BepInEx et Doorstop, distribués sans modification, un lien vers la
   source correspondante est la pratique courante des modpacks, mais **ne suffit pas forcément** à une lecture stricte
   de la LGPL-2.1 (voir la question 8).
8. **Archives source de BepInEx et Doorstop** : faut-il joindre aux releases GitHub du pack les archives source de
   BepInEx 5.4.23.6 et de Doorstop 4.6.0 ? La LGPL-2.1 §4 permet de remplacer la source jointe par un accès équivalent
   « depuis le même endroit » ; un lien vers un dépôt tiers n'en est pas un au sens strict. **Recommandation : oui** —
   toujours le lien vers les releases officielles (déjà fait), et en plus les deux archives source jointes à chaque
   release GitHub du pack si l'on veut être strict (quelques Mo, sans effort de maintenance).

## Mode Rival au menu principal (18/12) — fiche `docs/design/mode-rival-menu.md`

Choix recommandés appliqués au développement (à corriger si besoin) :
1. Mode enregistré dans la sauvegarde : `conquest` (la partie se recharge sans le plugin). Recommandé.
2. `Actif` = faux pendant une partie Rival commencée : le Rival continue, `Actif` ne règle que le menu. Recommandé.
3. Vignette : deux châteaux face à face, dans le camaïeu orange des autres modes. Emblème original : oui ou non ?
4. Préréglages : Facile, Normal, Difficile (sans variante « Obscurité »). Recommandé.
5. Réglage F1 `Difficulte` supprimé au profit des préréglages. Recommandé.
6. Place dans la liste : juste après Conquête. Recommandé.

## Noms anglais des nouveaux mods (18/12) — répondu le 18/12

**Validé par l'utilisateur** : Farming, Enemies, Rival (et Wardrobe).

Proposition, dans la suite des noms du 13/12 : **Farming** (Agriculture), **Enemies** (Ennemis), **Rival** (inchangé),
**Wardrobe** (Garderobe, déjà utilisé dans son README). Le renommage se fait avec les autres à la prochaine publication.

## Brume basse (Météo, 18/12) — répondu le 18/12

**Recommandations acceptées par l'utilisateur.** — fiche `docs/design/meteo-brume.md`

- **Constat** : le brouillard de Météo 0.1.0 est un voile global sur tout l'écran. La fiche propose une couche
  d'ambiance à part : nappes de brume entre les îles, mer de brume sous elles et filets au ras du sol, au lever du jour
  (une matinée sur deux environ, dissipée à 10 h) et après la pluie (quelques minutes). Purement visuel, réglable dans F1,
  décidé par l'hôte en multijoueur.
- **Questions** (recommandation entre parenthèses ; sans réponse, je pars sur la recommandation) :
  1. Fréquence : 60 % des matinées, 50 % des fins de pluie, trop souvent ? (garder pour la première partie de test)
  2. Le brouillard global, triplé entre 4 h et 9 h, doit-il être rendu plus rare le matin ? (ne rien changer avant de
     voir les deux ensemble ; sinon passer à × 1,5)
  3. Une partie lancée à l'aube peut-elle commencer dans la brume, sans le délai initial ? (oui)
  4. Un bandeau quand la brume arrive ? (non, sauf en forçage)
  5. Si les nappes montrent la forme des îles inexplorées en conquête, les limiter ? (vérifier en jeu ; si oui, seulement
     la mer de brume et les filets près du point visé en conquête)
  6. Texture : celle des nuages du jeu en premier ? (oui ; une capture tranchera)
  7. Plus tard, une brume du soir au-dessus du vide ? (oui, après le retour sur celle du matin)

## Traces de pas (Météo, 18/12) — répondu le 18/12

**Recommandations acceptées par l'utilisateur.** — fiche `docs/design/meteo-effets-pluie.md`, section « Traces de pas mouillées »

- **Constat** : sous la pluie, les Bricktrons soulèvent déjà de petites éclaboussures, mais ne laissent aucune trace.
  La section propose des empreintes sombres posées à plat derrière chaque personnage qui marche, avec une gerbe à chaque
  pas, effacées en 6 s (18 s dans la neige) ; de près seulement, 200 au plus, local (rien sur le réseau).
- **Questions** (recommandation entre parenthèses ; sans réponse, je pars sur la recommandation) :
  1. Activées par défaut, à la place de la gerbe périodique des pieds ? (oui)
  2. En entrant sous un toit, 3 empreintes de plus en plus pâles (pieds mouillés) ? (oui)
  3. Neige : empreintes plus claires, plus durables, sans gerbe, pendant la neige seulement ? (oui ; empreintes par temps
     clair sur une carte d'hiver plus tard)
  4. Continuer les empreintes 1 à 2 min après la pluie (sol humide) ? (non pour l'instant)
  5. Corruptrons avec des traces, brouette avec des sillons ? (Corruptrons oui, pas de sillons)
  6. Brouillard de guerre : ne poser d'empreintes que pour les personnages visibles, et couper en conquête si cela ne
     suffit pas ? (oui)

## Suite de la Météo (18/12)

Fiche : `docs/design/meteo-suite.md`

- **Constat** : la pluie se voit en l'air et au contact, mais le monde ne change pas : sol toujours sec, pluie toujours
  verticale, nuages identiques par tous les temps, orages peu impressionnants. La fiche propose une humidité et un vent
  communs décidés par l'hôte (ajoutés en fin du message 9432), puis cinq lots : A socle et vent, B ciel et rafales,
  C orage, D surfaces mouillées (selon un diagnostic des shaders), E flaques et gouttes des bords de toit. Tout reste
  décoratif, réglable dans F1, rien n'est sauvegardé.
- **Questions** (recommandation entre parenthèses ; sans réponse, je pars sur la recommandation) :
  1. Commencer par le lot A (diagnostic des shaders, humidité, vent commun, pluie inclinée, contrat avec Ennemis) avant
     les surfaces mouillées ? (oui : sans le diagnostic, on ne sait pas si les shaders du jeu permettent la brillance ;
     si c'est le cas, les surfaces mouillées passent juste après A) — **appliqué** (lot A codé, diagnostic
     `[Météo] surfaces : conclusion cas …` au chargement)
  2. Si les shaders n'ont pas de brillance, garder un simple assombrissement du sol mouillé ? (oui, s'il se voit sur
     une capture avant/après ; sinon abandonner, les flaques suffisent) — **appliqué** (lot D, cas B du diagnostic :
     sol et blocs 15 % plus sombres à humidité 1, `SurfacesMouillees` et `ForceSurfacesMouillees` ; capture avant/après à
     faire au test)
  3. Mouiller aussi les arbres et rochers plus tard, au prix d'un suivi des copies de matériaux du jeu ? (non pour
     l'instant : sol et blocs d'abord) — **appliqué** (arbres, rochers et plantes, couche 17, exclus du lot D)
  4. Le vent commun remplace la direction tirée au début de chaque brume ? (oui, quand le réglage `Vent` est actif)
     — **appliqué**
  5. Coucher les fumées des feux et cheminées dans le vent (objets du jeu modifiés en mémoire, remis à l'arrêt) ? (oui)
     — **appliqué** (lot B, réglage `FumeesDansLeVent`)
  6. Impacts d'éclairs proches avec tonnerre immédiat : 15 % des éclairs par défaut ? (oui, à revoir après la partie
     de test) — **appliqué** (lot C, réglage `EclairsProches`)
  7. Laisser Ennemis demander un orage pour ses nuits d'orage (`AccepterDemandesOrage` actif par défaut, hôte seulement) ?
     (oui ; le côté Ennemis sera une tâche de sa fiche) — **appliqué** côté Météo (`EtatPublic.DemanderOrage`)
  8. Flaques et gouttes de bord de toit calculées par chaque joueur (positions un peu différentes en multijoueur) ?
     (oui : décor seulement, aucun trafic réseau) — **appliqué** (lot E, `MeteoFlaques`, rien sur le réseau)

## Icône de météo (18/12)

Fiche : `docs/design/meteo.md`, § 7 bis.

- **Constat** : le menu du coin supérieur droit du jeu (`GS_TopCorner` dans `GS_TopMenu.lua` : accueil 65 × 64, puis
  pause, sauvegarde rapide, capture, son, rayons X) est placé par un prefab : sa position et le sens de sa liste ne se
  lisent ni dans le Lua ni dans le code décompilé.
- **Questions** (recommandation entre parenthèses ; sans réponse, je pars sur la recommandation) :
  1. Placer l'icône à 12 px du bord droit et 76 px du haut, sous le bouton d'accueil ? (oui — **appliqué** ; si elle
     recouvre un bouton du jeu à la partie de test, changer la position par défaut d'après la capture,
     `IconeDecalageX` / `IconeDecalageY` en attendant)
  2. Pendant la montée, un invité ne connaît pas la durée du plateau : ajouter cette durée au message 9432 pour afficher
     la fin dès le début de l'épisode ? (non pour l'instant : la durée s'affiche dès le plateau, soit après 60 s)

## Sauvegarde automatique (19/12) — nouveau mod, `docs/ROADMAP.md`
Questions posées avant la fiche ; la fiche partira des valeurs recommandées :
1. Mod **autonome** (installable sans l'IA), comme Météo — *recommandé*. Ou dépendant de l'IA ?
2. Intervalle par défaut : **10 min**, réglable dans F1 (0 = désactivé) — *recommandé*. Plus court ou plus long ?
3. Nombre d'emplacements tournants : **3** (« Autosave 1 » à « Autosave 3 »), sans jamais toucher aux sauvegardes manuelles — *recommandé*.
4. Sauvegarder aussi juste avant chaque vague d'invasion — *recommandé : oui, désactivable*.
5. Bandeau discret « Sauvegarde automatique… » pendant la sauvegarde — *recommandé : oui*.
6. Multijoueur : sauvegarde chez l'hôte seulement — *recommandé*.
7. Nom affiché : « Castle Story Rework Autosave » (anglais, comme les noms des autres nouveaux mods) — *recommandé*.
8. Ajout au Complete Pack après validation en jeu — *recommandé : oui*.
9. Un autre mod d'autosave existe déjà (limites dans la roadmap) : on fait quand même le nôtre ? — **Réponse (19/12) : oui, notre mod, sans citer l'autre ; code écrit à partir de celui du jeu, sans reprendre le sien.**
10. Type écrit dans `meta.json` : **`Manualsave`** (appliqué), ou `Autosave` si la liste des sauvegardes l'affiche bien ?
11. Minuteur en **temps réel de jeu actif**, non accéléré par x2/x4 (appliqué) ?
12. **Trois emplacements communs** à toutes les parties (appliqué), ou trois par partie ?
13. Report de la sauvegarde par intervalle pendant une vague vivante, **plafonné à 5 min** (appliqué) ?
14. Sauvegarde avant vague **60 s avant** (appliqué), avant l'alerte musicale des 30 s ?
15. Autosave **active chez l'hôte** en multijoueur malgré le gel commun (appliqué, réglable) ?
16. Miniature = **capture de l'écran** au moment de la sauvegarde (appliqué) ?
17. Touche de sauvegarde à la demande : **aucune par défaut** (appliqué), réglable pour les tests ?

## Boss de vague (19/12) — nouvelle entrée de la roadmap (mod Ennemis)
La fiche partira des valeurs recommandées :
1. Le boss vit dans le mod **Ennemis**, et sa conception attend la validation en jeu du Voltron (V1) — *recommandé*. Ou un mod à part ?
2. Fréquence : un boss **toutes les 5 vagues** d'Invasion, à partir de la vague 5 — *recommandé*, réglable dans F1.
3. Aussi dans les grosses attaques du mode Conquête — *recommandé : oui, désactivable*.
4. Apparence : **Corruptron géant** (environ 2,5 fois plus grand), teinté, avec une aura du jeu — *recommandé*. Ou un autre modèle de base ?
5. Barre de vie à l'écran et bandeau d'annonce à son arrivée — *recommandé : oui*.
6. Récompense à sa mort (ressources rares, points de Garde-robe) — *recommandé : oui*.
7. Un seul type de boss en V1, d'autres plus tard — *recommandé*.

## ConfigurationManager rejeté par Thunderstore (19/12) — Complete Pack 0.3.2
Retour de l'utilisateur : « KiwiSavage-CastleStoryRework_ConfigurationManager-19.1.0 could not be found » dans le
gestionnaire de mods. Le paquet a été rejeté par la modération (« Invalid submission »).
1. Demander la raison du rejet aux modérateurs Thunderstore (Discord, à faire par l'utilisateur) pour remettre le menu F1
   dans le pack, ou **abandonner la dépendance** (appliqué : pack 0.3.2, menu F1 dans le seul zip tout-en-un) ?
2. Le README de Smarter Bricktrons cite encore le paquet : corrigé au **prochain cycle de Smarter Bricktrons**, pour ne
   pas monter sa version pour une phrase (appliqué) ?

## Renommage anglais des mods (19/12) — cycle « lance le cycle du renommage des mods »
Noms décidés par l'utilisateur ; choix restants, appliqués avec la valeur recommandée :
1. Préfixes de tag : `smarter-` (donné par l'utilisateur), puis **`logistics-`, `arcane-`, `weather-`, `performance-`, `diagnostics-`, `farming-`, `enemies-`, `rival-`, `wardrobe-`** ; `pack-` inchangé ; les anciens tags (`ia-v…`…) restent tels quels pour les versions d'avant (appliqué).
2. Versions : changement de version mineure pour les mods publiés (Smarter Bricktrons 0.42.0, Logistics 0.2.0, Arcane 0.3.0, Weather 0.2.0, Performance 0.10.0, Diagnostics 0.15.0, pack 0.2.0) et correctif pour les mods non publiés (0.1.1) (appliqué).
3. Ancienne DLL laissée par une installation à la main : **avertissement dans l'en-tête du journal**, sans suppression automatique par le plugin ; `build.bat` la supprime dans `work` (appliqué).
4. Les GUID, les dossiers, les namespaces, les clés `Csr…` et les noms des pages du wiki **ne changent pas** : réglages, sauvegardes et liens gardés (appliqué).
5. Paquets Thunderstore : publier les nouveaux noms, puis marquer les anciens paquets comme obsolètes (« deprecated ») avec un renvoi — *recommandé*, à faire avec l'accord de l'utilisateur à la publication.
6. Pages Nexus : garder les mêmes pages (mods/5 à 11) et changer leurs titres — *recommandé*, avec accord.
7. Noms affichés en anglais **aussi dans les textes français** (README, wiki, badges, titres des releases) (appliqué).

## Questions des issues #39 à #45 (20/12) — réponses de l'utilisateur
1. #39 Mage bâtisseur : le nom **« Mage bâtisseur » est affiché** dans le panneau de l'unité (pas seulement l'icône).
2. #39 : le mage est **exclu des trousses** (`Ouvriers.Exclus`).
3. #40 Agriculture : le resemis après rechargement est **à corriger** (enregistrer le propriétaire du champ au lieu de
   l'attribuer à l'utilisateur local de l'hôte).
4. #40 : les refus de pose (« Pose refusée », « Plafond atteint ») donnent un **message à l'écran**, en plus du plan rouge.
5. #40 : une case avec une plante sauvage **reste refusée** tant qu'elle n'est pas récoltée.
6. #41 Ennemis : le volant garde le nom **« Voltron »** (nom aussi porté par une série connue : choix maintenu).
7. #42 Rival : la destruction de son cristal maison **donne la victoire** au joueur.
8. #42 : la vignette du menu reçoit un **emblème original**.
9. #43 Garde-robe : bouton **grisé « Il manque N points »** au lieu de cacher « Débloquer ».
10. #43 : chapeaux citrouille, œil et extraterrestre **en casque** (tête cachée).
11. #43 : évènements « bloc terminé par la faction X » et « ressource déposée » **ajoutés à l'IA**, communs aux plugins
    qui patchent `Blueprint.MorphToObject` et `CompoundRecepteur.AddRessource`.
12. #45 : `WriteUnityLog = true` pendant les tests (appliqué dans `work\Castle Story\BepInEx\config\BepInEx.cfg`).

## Garde-robe : fenêtre (0.1.2) et aperçu 3D (0.1.3) (20/12) — réponses de l'utilisateur

Détail dans `docs/design/personnalisation-bricktrons.md` (sections V2 et « Aperçu 3D »).

1. Fenêtre de la garde-robe dessinée par le plugin, ouverte depuis l'écran titre, la **roue dentée** et le **menu Échap**.
2. Sacs de bonbons ajoutés au palier 4 ; pause en solo pendant la fenêtre (**réglable**) ; déblocage par **second clic**
   de confirmation (réglable).
3. Icônes de la roue : **dessins originaux** du plugin, icônes du jeu en repli.
4. Aperçu 3D d'un Bricktron prévu pour **Wardrobe 0.1.3** (après la fusion de la 0.1.2) : mannequin copié en partie,
   disponible ensuite jusqu'à la fermeture du jeu ; **pas de chargement forcé** des modèles à l'écran titre.
5. Objets verrouillés **essayables** sur le mannequin ; bouton **« Appliquer à {prénom} »** (révise QV2-6) ; **sélecteur
   de métier** ; rotation lente au repos ; fenêtre élargie à 1240.
6. **Prénoms retirés** (« enlève la possibilité de prénom, de toute façon ça ne fonctionne pas ») : plus de bouton
   « Prénom » ni de prénoms dans la fenêtre ; le palier 1 garde les teintes, **prix inchangé** ; « Appliquer à {prénom} »
   (point 5) devient « Appliquer au Bricktron ».
7. **Refonte des paliers (points par mode)**, dans Wardrobe 0.1.2 (fiche, section « Refonte des paliers ») : deux
   voies de cinq paliers, payées avec les points de leur mode (Invasion, Conquête ; Rival à venir) ; **un accessoire par
   palier** ; **monstres pour l'Invasion, aventuriers pour la Conquête**, Jaune et Blanc réservés à Rival (#64) ;
   **tout point gagné est rendu et tous les paliers sont reverrouillés** ; les tenues déjà portées sont **cachées, pas
   effacées** ; prix **800 / 2 000 / 4 000 / 7 000 / 12 000**, nouvelles clés F1 `PrixMode1` à `PrixMode5`.
   Après relecture : la **victoire en Conquête ne paie que s'il y avait au moins une faction adverse au début de la
   partie** (pas de victoire gratuite sur une carte sans adversaire) ; un invité ne garde pas, d'un chargement à
   l'autre, la liste des cristaux et de la victoire déjà payés (limite acceptée, pas de message réseau).

## Touche X : ranger les armes (21/12) — réponse de l'utilisateur

1. **X ne concerne que les soldats** : la touche range les armes des soldats sélectionnés ; les ouvriers et les autres métiers de la sélection sont laissés tels quels. Un seul appui suffit
   (Smarter Bricktrons 0.43.1, `mods/AI/RetourTravail.cs` : l'ordre `StoreWeapons` est renvoyé une fois les régions
   connues), validé en jeu le 21/12/2026.

## Publication avant le test en jeu (21/12) — demande de l'utilisateur

1. **Exception à la règle « main ne reçoit que des versions validées en jeu »** : le lot du 21/12/2026 au soir (PR #75 :
   Smarter Bricktrons 0.43.2, Logistics 0.2.3, Arcane 0.3.4, Performance 0.11.0, Weather 0.2.1, Wardrobe 0.1.3,
   Complete Pack 0.3.5) est fusionné et mis en ligne **sans test en jeu**, à la demande de l'utilisateur, pour que
   l'invité puisse tester le multijoueur avec les versions de Thunderstore (r2modman). Les entrées de `docs/CHANGELOG.md`
   restent marquées « Non testé en jeu » jusqu'au test.
2. Conséquence : le test à deux de ce lot (issue #82) est la priorité du cycle suivant ; une régression qu'il montre
   donne un correctif publié aussitôt (nouvelle version du mod concerné), avant tout nouveau chantier.
3. Ce n'est pas une règle générale : la publication suivante revient à « test en jeu, puis fusion », sauf nouvelle
   demande de l'utilisateur pour la même raison (test multijoueur qui demande les versions en ligne).

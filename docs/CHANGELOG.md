# Journal des modifications de work/

## Météo 0.1.0 — nouveau plugin de météo (pluie, orage, neige, brouillard)

Nouveau plugin autonome `fr.ben.castlestoryrework.meteo` (`mods/Meteo`), sans dépendance à l'IA (fiche `docs/design/meteo.md`). Le jeu d'origine n'a aucune météo : ciel toujours dégagé, seul le cycle jour/nuit (`Journee`, `Brix.Legacy.Sunlight`) change la lumière.

- **Épisodes** (`Meteo.cs`) : tirage d'un épisode toutes les 15 à 25 min de jeu (`[Meteo] Frequence`, premier après `DelaiInitialMinutes` = 5), d'environ 5 min (`DureeMoyenneMinutes`), avec une montée et une descente de `TransitionSecondes` (60). Pluie, orage, neige (cartes d'hiver seulement si `SelonBiome`, d'après `GameParam.GetBiomeType()`), brouillard du matin (de 4 h à 9 h). Bac à sable, conquête et invasion ont la même météo (un réglage par mode) ; rien dans l'éditeur de carte (`Journee.PausedByWorldEditor`) ni en pause ; la météo repart au retour de l'éditeur. Au changement de scène (`SceneManager.activeSceneChanged`), tout est lâché sans rien écrire. Une partie rechargée repart d'un ciel dégagé. Ctrl+F7 passe à la météo suivante, `[Test] ForcerMeteo` force une météo (F1).
- **Rendu** (`MeteoRendu.cs`, LateUpdate) : particules `CsrMeteoPluie` / `CsrMeteoNeige` autour du point visé par la caméra (au plus 1500 / 800 gouttes ou flocons × `DensiteParticules`, moitié en qualité de terrain basse), assombrissement du soleil et teinte de la lumière ambiante (plafonné la nuit), distance de brume du jeu réduite, brouillard Unity linéaire pour le brouillard seulement. Chaque valeur écrite est suivie : si le jeu l'a changée depuis, sa valeur devient la nouvelle base (pas de conflit avec le cycle jour/nuit) ; tout est rendu à la fin de l'épisode. Orage : éclairs (`CsrEclair`, flash `CsrEclairFlash`, au plus 3 par seconde réelle), tonnerre retardé selon la distance.
- **Sons** (`MeteoSon.cs`) : pluie en boucle et tonnerre générés à l'exécution (aucun fichier ajouté). Le jeu passe par Wwise : si la sortie Unity reste muette, le tonnerre retombe sur un son du jeu (`SoundEngine.Play("Explosion")`). L'`AudioListener` ajouté faute d'écouteur est détruit quand la pluie cesse, à l'arrêt, au changement de scène ou si un autre écouteur apparaît.
- **Effets de jeu** (`MeteoEffets.cs`) : vitesse de marche et de course des personnages qui marchent (`Locomotion4` : Bricktrons, Corruptrons…) -15 % sous la neige, -10 % sous l'orage, 0 sous la pluie (réglables à 0). Cause trouvée à la relecture : les accesseurs `WalkSpeedMperS` / `RunSpeedMperS` ne sont pas lus par la locomotion, qui lit directement `Movement.Walking.WalkSpeedMperS` / `Movement.Running.RunSpeedMperS` ; un suffixe sur les accesseurs ne ralentissait donc rien. Méthode de la fiche (§6) : la vitesse ralentie est écrite dans ces champs (propres à chaque personnage) une fois par seconde réelle, la vitesse d'origine de chaque personnage est gardée ; si le jeu a écrit une autre valeur entre-temps, elle devient la nouvelle base. Les vitesses d'origine sont remises pendant `GameObjectSerializer.GetJsonGameState` (seul appelant : `Asset_Map.Disk_Save`, la sauvegarde garde donc des vitesses normales), pendant `Occupation.OnJobChange` et `Profession.set_CharacterLevel` (vitesse du métier ou du niveau calculée sans ralentissement, puis ralentie de nouveau), à la fin d'un épisode, à l'arrêt et au changement de scène. Si l'un de ces trois patchs manque, le ralentissement est désactivé. Les lanternes (`ActivateAtNight`) s'allument pendant l'orage.
- **Annonces** (`MeteoBandeau.cs`) : bandeau de 5 s au début et à la fin d'un épisode (français ou anglais selon la langue du jeu), désactivable (`[Rendu] Annonces`) ; les bandeaux de météo forcée et « hôte seulement » restent affichés.
- **Multijoueur** (`MeteoNet.cs`, état n° 9432, annonce n° 9436) : l'hôte décide de la météo. Un invité qui a Météo s'annonce à l'hôte 2 et 12 s après le chargement, puis toutes les 20 s pendant 5 min, jusqu'à recevoir l'état ; l'hôte n'envoie l'état (`conn.Send`) qu'aux connexions annoncées. Le gestionnaire d'annonce est enregistré dès que le serveur est actif, même avant que le niveau soit prêt, et réenregistré si le serveur est recréé (`NetworkServer.Shutdown` à chaque partie). Un invité sans le plugin ne reçoit rien et ne voit aucune météo ; 60 s après que sa connexion est prête sans annonce, l'hôte l'écrit dans le journal et affiche le bandeau « un joueur n'a pas le plugin Météo » (« a finalement Météo » si l'annonce arrive plus tard). Les connexions suivies sont oubliées à la déconnexion (UNet réutilise les numéros). Un invité qui a Météo chez un hôte qui ne l'a pas fait écrire des « Unknown message ID » au journal de l'hôte (une par annonce, une vingtaine en 5 min au plus) ; comme `NetworkConnection.HandleReader` jette le reste d'un paquet après un identifiant inconnu, chaque annonce part seule dans son paquet (`FlushChannels` avant et après) pour ne pas emporter un ordre du joueur.
- Outils et dépôt : Météo ajouté à `Construire-Paquets.ps1`, `Verifier-Depot.py`, `versions_mods.py`, `Generer-Versions.py`, `Generer-Icones.py` (fonction `meteo()`, et un ou plusieurs mods en argument), aux workflows `publier.yml` (tag `meteo-v*`, variable `NEXUS_FILE_ID_METEO`) et `etiquettes.yml`, aux modèles de ticket, aux README et à `PUBLICATION.md` ; noms français des réglages dans `NomsFrancais.cs` (ConfigManager).
- Limites de la V1 : la pluie traverse les toits ; couleur des nuages et vent non traités (la lune est assombrie comme le soleil) ; `Journee` et `Sunlight` n'ont pas été décompilés (seules leurs signatures ont été lues : le sens de `BrumeDistance` est à confirmer en jeu) ; brouillard Unity peut-être ignoré par les shaders du jeu.
- À observer : lignes `Patch OK : …` (`GameObjectSerializer.GetJsonGameState`, `Occupation.OnJobChange`, `Profession.set_CharacterLevel`, lanternes `ActivateAtNight.BrixSlowUpdate`) et « Abonnement OK : SceneManager.activeSceneChanged », « [Météo] niveau prêt … », « [Météo] rendu : Sunlight …, soleil …, lune …, brume du jeu … », « phase : … → … », « épisode : … », « vitesse : facteur visé … ; n personnage(s) ralenti(s) » (n > 0 sous la neige ou l'orage, sans « DÉSACTIVÉ »), « sauvegarde : n vitesse(s) d'origine remise(s) pendant l'écriture » à chaque sauvegarde pendant un épisode (les Bricktrons doivent avoir leur vitesse normale après rechargement), « réseau : annonce n° i à l'hôte » / « la connexion n° X a Météo » / « ne s'est pas annoncée en 60 s » / « a finalement Météo », « changement de scène », « son : notre écouteur audio retiré », « son : unity ok » ou « son : wwise seulement », « éclair n° … » (avec `JournalDetaille`), « arrêt (…) » ; à la fin d'un épisode, lumière et brume identiques à avant ; aucune météo dans l'éditeur, et la météo reprend après en être sorti ; partie rechargée au ciel dégagé.

## IA 0.41.2 — étiquettes de projet sans erreur, dégagements espacés, relevés complets

- **`Project.CsrSummary` : `ScriptRuntimeException ConvertObjectFailed`** (journal du 13/12, pile dans `ProjectLabels.Summary`). `args[0].ToObject<Project>()` levait une exception (rattrapée, mais coûteuse et visible dans le journal) quand le Lua passait autre chose qu'un projet (nil, table). Seule une valeur userdata est lue maintenant, par `ToObject<object>()` puis `as Project` : aucune conversion forcée.
- **Dégagements en boucle (`Arrets`, `CheckSnapToFloor`)**. Un Bricktron dégagé pouvait l'être de nouveau dès les 20 échecs suivants (3 s). Maintenant : 10 s au moins entre deux dégagements du même Bricktron, et jamais pendant qu'un plugin de contenu le pilote (nouveau point d'extension `SourceLiens.Pilote(Locomotion4)`, `LiensChemin.Pilote` ; l'échelle de Logistique 0.1.2 le fournit). Trois dégagements en moins d'une minute : avertissement « [Arrêts] X dégagé 3 fois en moins d'une minute (dernier : … → …) : il retourne se coincer au même endroit… » (10 au plus). Le journal du 13/12 ne montrait pas de vraie boucle (1 ou 2 dégagements en 2 min autour de 549,140,614) : ce garde-fou est préventif.
- **« [Arrêts] relevé impossible »** : le message disait seulement « Exception has been thrown by the target of an invocation ». Le relevé appelle maintenant `Voxel.GetBlockInfo` directement, case par case : une case illisible est notée « ? » et le reste du relevé est gardé (« [Arrêts] relevé partiel (cases « ? ») : Type : message » avec la vraie cause) ; les autres erreurs de dégagement donnent aussi l'exception interne.
- Relecture : la table des dégagements (`Arrets._snaps`, une entrée par Bricktron) est vidée au-delà de 256 entrées (Bricktrons morts, parties rechargées).
- **Lignes `[Rythme]` répétées** (fin du journal, jeu en pause) : elles viennent du plugin Diag (« Castle Story Rework - Diagnostic »), pas de l'IA. Rien de changé ici.
- À observer : plus de `ConvertObjectFailed` ni de pile `ProjectLabels` ; étiquettes de projet toujours affichées ; « dégagé 3 fois » rare ou absent ; aucun Bricktron dégagé pendant qu'il grimpe à une échelle ; « relevé partiel » avec un vrai nom d'exception au lieu de « relevé impossible ».

## Logistique 0.1.2 — brouette réservée aux ouvriers, ordres de roue de la brouette, chantier de brouette, déchargement visible, escaliers, échelles hautes

Nécessite IA 0.41.2 (`SourceLiens.Pilote`) : dépendance relevée dans `Plugin.cs` et le manifeste.

- **Un archer poussait encore une brouette** (test du 13/12). Cause : un ordre du joueur (déplacer, attaquer…) passait par-dessus le pilotage de la brouette, et un Bricktron qui n'était plus ouvrier pouvait encore être choisi. Préfixe sur `Labor.SendOrder` (« Patch OK : brouette, ordres du joueur reconnus (Labor.SendOrder) ») : un ordre du joueur libère la brouette (posée sur place, « X a reçu un ordre du joueur : brouette posée… »), nos ordres internes (dépôt, déplacement) sont marqués pour ne pas se déclencher eux-mêmes. Le choix d'un pousseur (`Dispo`) exclut les non-ouvriers, les Bricktrons sous ordre du joueur, ceux qui portent quelque chose et ceux qui travaillent. Une libération n'est pas comptée comme un échec de vidage. À la fin de la poussée, le contrôleur d'animation de l'ouvrier n'est remis que si le contrôleur actuel est bien celui de la poussée (sinon « a déjà un autre contrôleur »).
- **Le chantier de brouette n'était jamais construit.** Cause probable (à confirmer) : le dictionnaire d'adjectifs du plan, préchargé et partagé par les instances du jeu, gardait le coût de la palette copiée ; le correctif de 0.1.1 sur le récepteur ne suffisait pas. Le coût (3 planches + 1 rondin, plusieurs types acceptés, dictionnaire non préchargé) est réécrit sur **chaque** plan posé (postfixe `Blueprint.OnRequested`, puis `ResetDescriptions`). Journal : « chantier de brouette posé à … coût … reste … plusieurs ressources … » (postfixe `Blueprint.StateChange`) et « dépôt refusé (n/5) » quand le chantier refuse un matériau (postfixe `Recepteur.HasRoomFor`).
- **Déchargement visible.** Charges limitées à 4 objets par voyage (16 avant), durée minimale de 1,5 s par phase (garage, prise, dépôt), brouette garée à 3,5 m au plus du stockage ; une place de garage occupée par un objet (`VolumeRegistry`, propriété « occupe ») est refusée.
- **Brouette dans les escaliers (suite).** `OnStairs` repère un saut de position (plus de 3 m en moins de 0,5 s, téléportation) : palier remis à zéro et dénivelé ignoré 1 s (« X a sauté de d m : dénivelé ignoré pendant 1 s. »). La case **sous la brouette** compte aussi comme escalier ; l'exemption « escalade de terrain » ne vaut plus sur une marche. Diagnostic toutes les 10 s au plus (30 lignes) : « [Brouette] X : sous la brouette … (escalier oui/non), sous lui …, devant …, escalade … ». Les lignes « dénivelé sans escalier » vont jusqu'à 20 (5 avant).
- **Échelles : Bricktrons coincés en haut d'une colonne.** Colonne 528,140→149,602 (pied 528,138,602, mur « PPPPP ») : la 6e échelle, posée à y150, n'avait de cases d'accès que jusqu'à y140, à 2 cases au-dessus du sol : aucun ouvrier ne pouvait l'atteindre, et un lien partiel vers le haut est impossible (pas de nœud de chemin dans le vide). Les cases d'accès ajoutées au plan descendent maintenant à 24 cases (10 avant), soit une colonne d'une douzaine d'échelles (`Echelle.ProfondeurAcces` ; « cases d'accès ajoutées au plan (construction en colonne depuis le sol jusqu'à 24 cases, ou depuis le sommet) : n »). La ligne « pas de sol au-dessus du mur » donne la hauteur de la prochaine échelle et dit si elle est hors de portée. L'échelle déclare au plugin IA les Bricktrons qu'elle fait grimper (`Pilote`) : ils ne sont jamais « dégagés » pendant la montée.
- **Mémoire de 3,7 à 7 Go.** Aucune fuite trouvée dans le code des échelles (le balayage n'alloue qu'en cas de changement). Le journal montre « mémoire -4903 Mo, 1 passage(s) du ramasse-miettes » 3 s après une mise à jour des chemins : environ 5 Go de déchets libérés d'un coup. Hypothèse : le tas agrandi à l'avance par Perf (3,8 Go, maximum 6 Go) se remplit de déchets jusqu'au passage suivant du ramasse-miettes. Pour le vérifier, les 20 premières mises à jour des chemins sont toujours journalisées avec la taille du tas et le nombre total de passages (« … (tas N Mo, k passage(s) depuis le lancement) »).
- **Relecture.** (1) Un ordre du joueur ne libérait la brouette que pendant un vidage : il la libère maintenant dans tous les états où l'ouvrier la tient (poussée, retour, rapatriement, déplacement demandé, vidage) : brouette posée sur place, « X a reçu un ordre du joueur (…) : brouette posée sur place et libérée ». L'ouvrier n'est plus renvoyé à son ancien travail par-dessus l'ordre ; pendant un déplacement demandé, les relances de marche vers la nouvelle place ne remplacent plus un ordre du joueur, et un ouvrier sous ordre du joueur n'est plus choisi pour ce déplacement. L'ordre est mémorisé avec la brouette tenue à ce moment (une autre brouette n'est pas libérée), entrée oubliée à la libération ou à la fin du vidage. (2) La case sous la brouette ne compte comme marche que s'il y a aussi un dénivelé (0,15 au moins) ou une marche devant l'ouvrier : un ouvrier qui longe un escalier à plat ne pose plus sa brouette parce qu'il s'arrête un instant. (3) Le postfixe `Recepteur.HasRoomFor` (appelé pour tous les contenants) est retiré après ses 5 lignes de journal : « journal des dépôts refusés terminé (5 lignes) : patch de Recepteur.HasRoomFor retiré. ». (4) Les propriétés `DicoAdjectif` / `Preloaded` sont cherchées une seule fois ; absentes, un avertissement unique « … introuvable : le coût du chantier de brouette peut revenir à celui de la palette ».
- **Ordres de roue sur la brouette** (fiche `docs/design/brouette-menu.md`). Avant, le joueur ne pouvait que déplacer la brouette : elle se vidait seule au bout de quelques secondes, même à moitié vide, et revenait toujours vers son abri. La roue de la brouette gagne trois cases, après « Déplacer » : **Attendre qu'elle soit pleine** / **Vider dès que possible** (bascule : la brouette ne part vider que pleine ; les autres raisons de partir restent), **Laisser ici** (pose la brouette sur place, libère l'ouvrier, et cette place devient son point de retour ; pendant un vidage, le vidage se termine d'abord et seul le point de retour change, « point de retour changé, vidage en cours terminé d'abord ») et **Vider** (vidage vers le stockage le plus proche ; le vidage est lancé même si la brouette n'est pas pleine, et n'attend son propre ouvrier que 5 s avant d'en prendre un autre). Commandes `Event_CsrBrouette_*` et conditions `Condition_CsrBrouette_Ordres` / `_AttendrePleine` enregistrées dans la table des instructions de la roue (`BrouetteOrdres`), boutons et textes EN/FR ajoutés par les superpositions (`PieMenu_Buttons`, `PieMenu_Menus`, `language.csv`). Hôte seulement : un invité voit « Seul l'hôte peut donner cet ordre à la brouette. » (messages du bandeau en français ou en anglais selon la langue du jeu, à y = 88 sous Météo et le portail). Le mode n'est pas sauvegardé : chaque brouette repart au mode par défaut au chargement. Réglages F1 (section Brouette) : `OrdresRoue` (vrai ; faux masque les trois cases) et `AttendrePleineParDefaut` (faux). Non fait : l'état du mode dans l'infobulle de la brouette (mécanisme d'infobulle non trouvé).
- **Relecture des ordres de roue.** (1) « Laisser ici » pendant un vidage appelait `Free` sans la précaution de `PlusOuvrier` : l'ouvrier gardait l'objet en main, son ordre était écrasé par `Restore` et le vidage repartait 20 s plus tard. Pendant un vidage, seul le point de retour change ; ailleurs, `Free` est appelé sous `_liberation`. (2) Les commandes sont aussi enregistrées au premier test du tag « Brouette » (postfixe `UISelectable.CheckTag`, « Patch OK : UISelectable.CheckTag (ordres de la roue de la brouette …) ») : la roue ne s'ouvre plus avant elles. (3) « Vider » teste les stockages avec un ouvrier de la colonie de la brouette (ou de son abri). (4) Un clic droit sur une brouette hors sélection ne donne l'ordre qu'à elle, pas aux brouettes sélectionnées. (5) Mode et vidage demandé remis à zéro dans `OnDisable` (objets réutilisés).
- **Multijoueur : poignée de main des brouettes** (message 9438, modèle `MeteoNet`). Avant, l'hôte envoyait les positions (9431) à tous, y compris à un invité sans le plugin (« Unknown message ID » chez lui, et la suite du paquet perdue). Un invité qui a Logistique s'annonce, dans un paquet à part, à 2 et 12 s puis toutes les 20 s pendant 5 min, jusqu'à l'accusé de l'hôte ; l'hôte enregistre le gestionnaire dès que le serveur est actif (revérifié chaque seconde), n'envoie qu'aux connexions annoncées (`conn.Send`, un message réutilisé au lieu d'un par brouette), renvoie toutes les positions à un invité qui s'annonce, et signale après 60 s une connexion muette (journal et bandeau « Un joueur n'a pas le plugin Logistique : il ne voit pas les brouettes bouger. »). Tous les joueurs doivent toujours avoir le plugin (objet réseau de la brouette inconnu sans lui). Contre-relecture : délai de 60 s compté depuis `isReady`, client local de l'hôte jamais compté comme invité, clients des parties quittées oubliés, annonces relancées si le même client se reconnecte, positions déjà envoyées oubliées à l'arrêt du serveur.
- À observer : un ouvrier qui pousse une brouette (au travail, en retour ou en déplacement demandé) et reçoit un ordre du joueur (ou devient archer) la pose sur place et obéit sans revenir à la brouette ; un ouvrier qui longe un escalier à plat garde sa brouette ; plus aucun archer avec une brouette ; un chantier de brouette posé donne la ligne « chantier de brouette posé » puis « brouette construite » ; « prend n objet(s) » avec n ≤ 4 et des allers-retours visibles ; aucune brouette dans un escalier (lignes « sous la brouette », « a sauté de ») ; une colonne d'au moins 6 échelles se construit jusqu'en haut ; aucune ligne « [Arrêts] … dégagé » pour un Bricktron qui grimpe ; lignes « [Échelle] mesure : 3 s après la mise à jour des chemins … (tas N Mo …) » : le tas doit retomber après un passage du ramasse-miettes. Ordres de roue : « Attendre qu'elle soit pleine » garde une brouette à 3 blocs posée plus de 60 s ; « Laisser ici » pendant un vidage laisse finir le déchargement, puis la brouette revient à la place choisie ; « Vider » sur une brouette vide affiche « La brouette est vide. ». En multijoueur : chez l'invité « [Brouette] réseau : annonce à l'hôte » puis « l'hôte a Logistique (accusé reçu …) » ; chez l'hôte « la connexion n° N a Logistique » et les brouettes bougent chez l'invité.

## Magique 0.2.0 — délai de passage du portail, effets vus par tous, cristaux terminés sur l'autel

- **Délai de passage** (décision utilisateur, fiche `portail-magique.md`). Avant, le Bricktron était téléporté dès la décision, sans temps pour l'aspiration des lucioles. Chez l'hôte, `Portail.TryTeleport` (passage automatique) et la traversée commandée (`PortailOrdre`, via le nouveau `Portail.Passer`) ouvrent maintenant une **attente** : le Bricktron reste immobile devant le voile, tourné vers lui, pendant `[Portails] PortailDelaiPassage` secondes (0,6 par défaut, 0 à 2 ; avant 0.2.0 : 0 ; 0 = désactivé), l'aspiration est jouée au début (durée = délai), puis il est téléporté et le jaillissement est joué à l'arrivée. La position est réécrite à chaque image par `Source.Poursuivre` (LateUpdate de `LiensChemin` du plugin IA, après la locomotion du jeu et les dégagements de l'IA ; même principe que l'échelle) ; `Source.Occupe` garde la boucle active. Une attente par Bricktron (deux Bricktrons au même portail attendent chacun). **Annulations** (pas de téléportation, ligne « [Portail] délai : passage de X annulé (raison) ») : Bricktron tué (préfixe sur `Locomotion4.Die`, « Patch OK : Locomotion4.Die … »), disparu ou retiré (partie rechargée : purge dans `Portail.Tick`), portail de départ ou d'arrivée détruit ou désactivé, lien disparu, ordre annulé ou changé (chemin refait qui ne passe plus à 2 cases de l'entrée d'arrivée dans la fenêtre lue autour du nœud visé), nouvel ordre du joueur pendant une traversée commandée. À l'annulation, la recharge de 3 s devient une recharge de 0,5 s : nouvel essai possible si le nouveau chemin passe encore par le portail, mais pas à chaque image. Relecture : sans elle, une attente pouvait être annulée puis relancée à chaque image (aspirations répétées, Bricktron figé tant que sa destination changeait, effet rejoué juste après la mort). `TryTeleport` ignore aussi un Bricktron inactif (mort ou retiré). Pour un lien suivi par le jeu, l'attente commence à 1 case de l'entrée et non plus à 3 (le chemin y mène). Le Bricktron tenu est signalé à l'IA par `SourceLiens.Pilote` (IA 0.41.2, dépendance minimale relevée à 0.41.2) : le dégagement des Bricktrons coincés le laisse tranquille. Relecture : un vrai ordre du joueur donné dans les 3 s suivant un ordre interne du plugin était absorbé par le compteur `attendus` sans annuler l'attente ; `SendOrderPrefix` annule maintenant l'attente avant ce test. Sauvegarde pendant l'attente : le Bricktron est enregistré devant le voile, sans téléportation au chargement. Seul l'hôte décide.
- **Effets de passage vus par tous** (avant : hôte seulement, faute de message réseau). Chaque invité suit lui-même les Bricktrons proches d'un portail (`Portail.DetecterClient`, dans `Source.Poursuivre`, seulement chez un invité pur et avec au moins deux portails) : vu près du portail A puis près d'un autre portail B, à 3 blocs au moins, à plus de 10 blocs/s, en 1,5 s au plus et avec un écart de hauteur inférieur à la moitié de la distance (un Bricktron qui tombe d'un portail en hauteur n'est pas un passage) → lucioles et son aux deux portails, avec les mêmes limites que chez l'hôte (1 son / 0,5 s et 1 nuée / 0,3 s par portail, 16 nuées). L'hôte ne détecte rien : il joue ses effets au moment de sa décision, jamais deux fois. Limite : chez l'invité, l'aspiration est jouée au moment du saut (il ne voit pas l'attente commencer). Journal : « [Portail] invité : passage vu (n) … ».
- **Cristaux purifiés terminés sur l'autel** (décision utilisateur, fiche `fournaise-magique-autel.md`). Seule la SyncVar `FurnaceRecipeDisplay.ingots` est répliquée. Postfixe sur `Furnace.RefreshIngots` (« Patch OK : fournaise magique, Furnace.RefreshIngots … »), pour l'autel seulement : si le contenu compte n cristaux purifiés (adjectif `PurifiedBlueCrystal`, méthode `Value` trouvée une fois par réflexion et journalisée), l'affichage reçoit (−n, n, commandes) : l'affichage d'origine n'y montre aucun lingot, et l'animation de l'autel (`FournaiseAutelAnim`) pose les cristaux terminés dans les emplacements libres de la cuvette (matière purifiée, échelle 1,3), chez tous les joueurs ; chez un invité, l'éclat du cristal central et l'éclair suivent la hausse de ce nombre (sauf au premier relevé : pas d'éclat parasite en rejoignant ou en chargeant une partie où l'autel contient déjà des cristaux terminés). La fournaise normale ne change pas.
- **Lucioles sans traînée** : le modèle `Environment.Firefly` gardait un `TrailRenderer` ; il est retiré au nettoyage (désactivé s'il reste), et les traînées des systèmes de particules (`ParticleSystem.trails`) sont coupées. Journal du modèle : « … TrailRenderer (désactivé), n traînée(s) de particules coupée(s) ».
- **Avertissement HarmonyX « Could not find type named Brix.Input.ContextualOrders.UNetContextualCmd »** : le type est dans `Brix.Game.Network` ; `PortailOrdre` le cherche maintenant dans l'assemblage de `ContextualActor` (`ChercherType`, sans `AccessTools.TypeByName`).
- **`Capacites`** : plus de `FindObjectsOfType<Recepteur>` toutes les 5 s. Registre alimenté par un postfixe sur `Recepteur.Start` (« Patch OK : Recepteur.Start … ») ; un balayage complet ne reste qu'une fois par minute en filet (ou toutes les 5 s si le patch échoue).
- À observer : un Bricktron qui passe un portail s'arrête environ 0,6 s devant le voile pendant l'aspiration, puis apparaît de l'autre côté (lignes « [Portail] délai (n/10) … ») ; ordre annulé, Bricktron tué ou portail démoli pendant l'attente : pas de téléportation, ligne « annulé (…) » ; deux Bricktrons ensemble passent tous les deux ; en multijoueur, l'invité voit lucioles et son à chaque passage (« invité : passage vu »), l'hôte une seule fois ; cristaux purifiés terminés visibles sur l'autel chez l'hôte et l'invité, absents de la fournaise normale ; lucioles sans traînée ; plus d'avertissement HarmonyX sur `UNetContextualCmd` ; `PortailDelaiPassage = 0` redonne le passage instantané.

## Logistique 0.1.1 — brouettes vidées au stockage, échelles en hauteur, moins de mémoire

- Retour joueur : « les bricktrons ne déchargent jamais les brouettes ». Cause : la brouette, copie de palette, n'est presque jamais « pleine » au sens du jeu ; l'ouvrier prenait un seul objet (`Transaction.Take`) en espérant que le choix de rangement le fasse pousser la brouette (état Retour), mais `BestRecepteurToStoreInventory` est aussi appelée pour **évaluer** des goals (CleanUpGoal, StorableGoal, ateliers…), plusieurs fois par image, et chaque évaluation remettait l'état à zéro.
- Seul le vrai rangement (`StoreNode` → `BestRecepteurToStoreInventory`, repéré par une profondeur d'appel remise à zéro à chaque image) change maintenant l'état de la brouette ; une évaluation ne fait que la proposer comme destination.
- Vidage piloté par l'hôte (`TenterVidage` / `TickVidage`) : une brouette posée qui atteint le seuil (nouveau réglage `[Brouette] SeuilVidage`, 12 par défaut ; 0 = seulement quand le jeu la juge pleine) ou reste 20 s sans dépôt est confiée à son ouvrier dès qu'il est libre à côté, sinon (après 30 s) à un ouvrier sans travail, mains vides, le plus proche. Il va la chercher, la pousse jusqu'au stockage le plus proche qui a de la place (`Knowledge.ClosestStorageWithRoomFor`, sinon recherche du plugin), la gare à côté et la décharge charge par charge (voir « Retours du 13/12 »). Le vidage ne dépose jamais le contenu au sol. Le propriétaire de la brouette n'est choisi que s'il est vraiment libre (projet inactif), comme un autre ouvrier : il n'est plus détourné de son travail. Vidage interrompu (échelle, escalier, action) : l'ouvrier reprend son travail, nouvel essai plus tard. Une brouette chargée sans personne (partie rechargée) est vidée par un ouvrier libre proche, au lieu d'un dépôt au sol au bout de 5 min.
- Suivi des brouettes plus léger : collider du stockage visé gardé en cache dans la brouette, contenu compté une fois par brouette et par passage ; une exception sur une brouette est journalisée (au plus 10 fois) sans arrêter le suivi des autres.
- Journal : un plafond par type de message (avant, un seul compteur, vite épuisé, masquait les lignes de vidage et de déplacement). Le patch de `BaseVoxelTransform` vise le bon type (avertissement HarmonyX corrigé).
- À observer : brouette remplie à 12 objets, lignes de vidage dans `LogOutput.log`, ouvrier qui la pousse au stockage puis la vide ; brouette rechargée pleine avec une sauvegarde ; plus d'avertissement HarmonyX sur `BaseVoxelTransform`.
- **Échelles et choix de tâches de l'IA** : `SourceEchelle.Paires` donne les paires pied → haut des colonnes au plugin IA (`LiensRegions`), qui réunit les régions des deux bouts : l'IA peut choisir une tâche en haut d'une colonne d'échelles. À observer : ligne `[Liens] régions de l'IA : …` (compte aussi les liens d'échelle).
### Retours du 13/12

- **Un archer poussait une brouette.** Cause : le propriétaire n'était jamais revu après un changement de métier. `PlusOuvrier` (appelé dans le suivi des brouettes, l'ordre « déplacer », le vidage et le déchargement) pose la brouette sur place et la libère dès que son pousseur n'est plus ouvrier. Journal : « [Brouette] X n'est plus ouvrier (…) : brouette posée sur place et libérée (n objet(s) dedans). »
- **Le chantier de brouette reçoit ses matériaux mais ne donne jamais de brouette.** Cause probable (hypothèse, à confirmer par le journal) : le récepteur du plan acceptait un seul type de ressource à la fois (`Recepteur.AcceptMultipleResourceType` faux) ; après la première planche, sa capacité se réduisait aux planches, le rondin n'était jamais compté et `IsFull()` restait faux, donc `Blueprint.OnReceivedNewItem` ne lançait jamais `MorphToObject`. Le plan (et l'abri) acceptent maintenant plusieurs types ; un plan posé avec l'ancien modèle est corrigé à la réception. Postfix sur `OnReceivedNewItem` (hôte) : « chantier de brouette : n/4 matériau(x) » ; si les 4 matériaux sont là sans que le jeu le juge plein, transformation forcée (avertissement « …transformation forcée. », garde de 5 s). `MorphToObject` est suivi : « brouette construite à (x, y, z). », ou une erreur s'il échoue.
- **Le déchargement ne se voyait pas** (le contenu passait d'un coup dans le stockage). L'ouvrier pousse la brouette jusqu'au stockage, la **gare à côté** (son, geste de dépôt ; nouvel état `Dechargement`), puis fait des allers-retours : il prend une charge dans la brouette (jusqu'à 16 objets, dans la limite de ses mains et de la place du stockage ; geste et son de ramassage) et la range dans le stockage par l'ordre du jeu « ranger dans » (`DirectOrderProject.AddGoDropInto`). Jusqu'à 4 types d'objets différents sont essayés pour trouver un stockage. Sans stockage, nouvel essai après un délai croissant (15 s, 30 s… jusqu'à 3 min) au lieu d'un échec compté. Journal : « gare la brouette près de X et la décharge (n objets) », « prend n objet(s)… (k restent) », « a déchargé la brouette : n objet(s) en k voyage(s), t s. ». Le choix de rangement n'envoie plus un ouvrier ranger dans la brouette qu'il est en train de vider.
- **Brouettes poussées dans les escaliers.** La détection d'escalier lit maintenant le type de bloc (`Voxel.GetBlockInfo`, noms contenant Stair, Ramp ou Escalier ; « type de bloc escalier reconnu : … » à la première rencontre) sous le pousseur et sur sa case suivante, au lieu d'un rayon. Le pousseur gare la brouette **avant la première marche** (et non plus au milieu de l'escalier) sans vider son contenu par terre. Les chemins des pousseurs évitent les cases d'escalier (postfix sur `SearchPathRequest.BranchEvaluator.CanCross`, appliqué seulement aux recherches d'un Bricktron qui pousse une brouette : « chemin d'un pousseur : case d'escalier X évitée. »). Si la destination n'est accessible que par un escalier, la brouette est posée quand il s'arrête et il continue sans elle. Les recherches de « re-chemin » (`DestinationRepathSearch`) ne sont pas couvertes.
- **Échelles en hauteur : Bricktrons bloqués** (colonne x=528 z=602, échelles y140–149, journal « pas de sol au-dessus du mur » puis « pas de case praticable au pied »). Une colonne sans dessus de mur derrière son sommet (mur pas encore monté, ou plus bas que la colonne) n'avait aucun lien. Maintenant, **lien partiel** entre le pied le plus bas trouvé et le dessus de mur le plus haut trouvé derrière un des segments (« colonne … reliée EN PARTIE, pied … → … »). Les lignes de refus disent pourquoi une case n'est pas praticable (case pleine, pas de sol plein dessous, pas de nœud de chemin, nœud vide, obstacle). Chaque colonne est journalisée quand son état change (et plus seulement la première fois), et le bilan « n colonne(s) reliée(s), dont p en partie, s sans lien (k échelle(s) construite(s)) » à chaque changement du nombre d'échelles ou de colonnes. La relance des inactifs de l'IA ne touche pas un Bricktron qui grimpe (seulement les inactifs disponibles).
- **Freezes : le tas grossit d'environ 1 Go par segment d'échelle.** Le balayage des colonnes allouait à chaque passage (toutes les 2 s) : chaînes « x;z;mur » découpées et relues, lambda, tableaux, dictionnaires neufs, textes de diagnostic reconstruits même quand ils étaient déjà journalisés. Il ne crée plus rien en régime établi : clés numériques, collections réutilisées, textes construits seulement quand un état change, et il ne tourne plus que si une échelle a changé (`Echelle.Version`) ou si une colonne est incomplète, sinon toutes les 10 s. Aussi allégés : `Echelle.Markers` (plus de copie en liste), escalade accélérée (`IsClimbing` par délégué au lieu de `Traverse` à chaque image, nettoyage sans lambda), démolition des échelles (collections réutilisées, champ `commited` lu directement), départ de montée (`PositionNext` lu directement). Rien ne prouve que ces allocations expliquent à elles seules 1 Go : des **mesures** sont journalisées au-delà de 20 ms ou 4 Mo pour le balayage des colonnes, `Echelle.SetCells` et le marquage des cases à refaire (« [Échelle] mesure : … »), plus la mémoire 3 s après chaque mise à jour des chemins par le jeu (au-delà de 16 Mo ou si le ramasse-miettes est passé) et un avertissement si les liens changent 4 fois en moins d'une minute (colonnes instables : le jeu reconstruirait les chemins sans arrêt).
- **Relecture (échecs de vidage).** Avant, aucun échec n'était compté (le dépôt au sol de dernier recours était du code mort) et un stockage inatteignable (en haut d'un escalier) relançait le même trajet toutes les 20 s, sans fin. Sont maintenant comptés : ouvrier jamais arrivé à la brouette (90 s), stockage jamais atteint (150 s), brouette posée en chemin pendant le vidage (escalier, échelle, blocage), charge jamais rangée, ouvrier jamais revenu, aucun objet prenable. Délai croissant 20, 40, 80, 160 s ; deux échecs de suite vers le même stockage le retiennent **inaccessible 5 min** (« X retenu inaccessible avec une brouette pendant 300 s (2 échecs) : un autre stockage sera choisi. ») ; au 5e échec de suite, **abandon propre** : brouette laissée garée et pleine, ouvrier libéré, nouvel essai dans 5 min (avertissement « vidage abandonné après 5 échecs de suite… »). Une simple libération (métier changé, ouvrier parti) ne compte pas. Les lignes « vidage échoué (…), échec n/5 : nouvel essai dans d s. » et « déchargement arrêté (…) … (échec n/5) » donnent le compte.
- **Relecture (divers).** La prise d'une charge parcourt tous les objets de la brouette et s'arrête à 16 objets pris (avant, seuls les 16 premiers étaient regardés : 0 objet pris et relance). Le propriétaire indisponible n'est plus testé à chaque image pendant 30 s (toutes les 0,5 s ; Animator gardé par ouvrier, plus de `ToLowerInvariant`). Un ouvrier qui porte une charge de la brouette et change de métier la remet dans la brouette. La présence du pousseur en cours de recherche de chemin est remise à zéro à chaque image (une exception dans `Work` la laissait fixée). Le refus des cases d'escalier reste limité au niveau de détail 0 (un nœud grossier couvre une région entière). La garde des transformations forcées est purgée. Les liens d'échelle sont comparés aussi sur le point d'escalade (`climbX`/`climbZ`). Les avertissements « [Échelle] mesure » sont limités à un par minute (le suivant dit combien ont été tus). Champs morts `videVerif`/`videAvant` retirés.
- À observer (13/12) : un ouvrier qui pousse une brouette puis devient archer la pose et la lâche ; un chantier de brouette avec ses 4 matériaux donne une brouette (lignes « chantier de brouette » puis « brouette construite ») ; le déchargement se voit (brouette garée, allers-retours) ; aucune brouette dans un escalier, garée avant la première marche ; la colonne x=528 z=602 donne un lien (complet ou « EN PARTIE ») et les Bricktrons montent ; lignes « [Échelle] mesure » pendant la construction d'une colonne (et leur absence), avec la mémoire dans le rapport Diag ; stockage en haut d'un escalier : « retenu inaccessible », puis un autre stockage ou l'abandon propre, sans boucle sans fin ni contenu au sol.

### Partie du 13/12, analyse du journal (deuxième passe)

- **Esope coincé 150 s dans l'escalier avec sa brouette** (« 0,02 m/s (100 s de poussée) », puis « stockage trop long à atteindre »), même chose pour Zenya et Francisco dans l'escalier en colimaçon (552-553, 137-147, 593). Causes : dans `OnStairs`, la case suivante n'était lue que **hors** d'une marche, et sur une marche seul un dénivelé de 0,15 depuis le palier déclenchait la pose : un pousseur arrêté sur la première marche n'était jamais garé ; `TickVidage` n'avait aucun arrêt sur immobilité (seulement le délai de 150 s). Le refus de `CanCross` ne porte que sur le niveau de détail 0 : un chemin grossier (nœuds `IsFull` de LOD supérieur, acceptés sans test de présence par le jeu) peut passer par l'escalier, et quand le chemin fin refuse les marches le pousseur reste sur place. Refuser aussi les nœuds grossiers couperait toute une région (2^n cases) et les chemins sans escalier qui la traversent : non fait, c'est l'arrêt sur immobilité qui rattrape ce cas.
- `OnStairs` : la case suivante est lue même sur une marche ; un pousseur sur une case d'escalier pose sa brouette s'il monte ou descend (0,15), si la case suivante est une marche, ou s'il est immobile depuis 0,5 s, quel que soit le dénivelé ; le palier et le chemin mémorisé ne sont plus mis à jour sur une marche. Journal : « laisse sa brouette sur la première marche / dans l'escalier / avant la première marche (case …, dessous …) ».
- Vidage : pousseur immobile 4 s **sur ou devant une marche** (un premier nouvel ordre de marche est donné à 2 s, puis toutes les 4 s), escalier ou échelle sur le chemin → `GarerEtDecharger` : le stockage est retenu « sans brouette » **dès ce premier abandon** (5 min, liste à part `_sansBrouette`), la brouette est garée au dernier palier (au pied de l'échelle, pas à la hauteur où il est monté), et si le stockage est à moins de 40 m (distance 3D, hauteur comprise) l'ouvrier la **décharge à la main** depuis là (charges portées par l'ordre du jeu, qui peut monter l'escalier : le déchargement à la main ignore cette liste) ; plus loin, échec compté et brouette laissée garée, pleine. Immobile ailleurs (foule, long calcul de chemin) : pas de garage, relances puis délai de 150 s comme avant (sinon le stockage serait banni 5 min pour toute la colonie à tort). Journal : « X retenu inaccessible avec une brouette pendant 300 s (…) : déchargement à la main seulement », « gare la brouette (…) et la décharge à la main vers X (d m, n objets) ».
- `PoserPres` (fin de vidage, pose en chemin, arrivée au stockage) : jamais sur une case d'escalier, ni dans un mur, ni au-dessus du vide (`PlaceLibre` : case non pleine, sol plein dessous, pas de marche) ; autre côté, sinon dernier palier, sinon dernier point plat du chemin, tourné dans le sens de la marche (« est sur une marche / n'a pas de place libre à côté de lui : brouette posée … »). Garage au pied d'un escalier : le chemin mémorisé est souvent vide (vidé à chaque pose), le recul tout droit de 2,5 m est donc vérifié de même, sinon 1,5 puis 0,5 m, sinon `PoserPres`. Après une escalade de terrain, le palier n'est repris que hors d'une marche.
- Diagnostic : pousseur immobile plus de 3 s, ou brouette garée en chemin → position, état, blocs sous ses pieds et stockage visé, toutes les 10 s au plus (« immobile depuis n s avec sa brouette (…) en x, y, z : case …, dessous … », 40 lignes au plus pour la session). Détection de l'escalade et de l'échelle sans allocation à chaque image (Animator gardé, liste de clips réutilisée, champ `Locomotion` gardé). Les cases d'escalier évitées ne sont plus détaillées 5 fois puis tues : un résumé toutes les 2 min (« chemins des pousseurs : n case(s) d'escalier évitée(s) en 2 min (par exemple …) »).
- **Erreur au chargement sur le coût de l'abri et de la brouette** (« [Brouette] coût : Object reference not set… », « coût de la brouette : … »). Cause : la ligne 0.1.1 `rec.AcceptMultipleResourceType = true` sur un **modèle** (plan cloné, jamais activé) : le setter écrit le champ puis recalcule les capacités (`RegenerateDescriptionsWithExclusions`), qui lève une NullReferenceException. Le coût était sans doute déjà en place (champ écrit avant l'exception) ; manquaient la ligne de journal du coût et un chargement sans erreur. Le champ sérialisé `_acceptMultipleResouceType` (sic) est maintenant écrit directement (`AccepteMelange`, aussi dans `RestyleBarrow`), recopié par `Instantiate` dans chaque chantier.
- **Échelles : colonne 545,139,599 reliée puis déliée 72 fois.** Cause : `TerrainPathNode.ObstacleCount` compte aussi les Bricktrons de passage ; celui qui arrivait en haut coupait le lien. Le test du nœud est remplacé : les présences ne comptent plus ; un volume « obstacle » de `VolumeRegistry` compte s'il n'est pas traversable (même règle que `BuildGoalFinder.PresenceTest` : une porte ouverte derrière le haut de l'échelle ne coupe pas le lien) ; **règle ajoutée** : rochers et minerais de `NatureRegistry` refusent la case. **Colonne 528,140,602 → 528,149,602 jamais reliée** : le pied est trouvé (528,138,602 ; le premier refus « pas de sol plein dessous » était passager), mais le mur derrière le haut de l'échelle est plein de y-1 à y+3 (« PPPPP ») : il dépasse l'échelle d'au moins 3 blocs, il n'y a pas de dessus où sortir. Pas de changement de règle (une sortie sur le côté demanderait un autre mouvement d'escalade) ; la ligne du journal le dit au joueur : « allonger l'échelle jusqu'au sommet du mur… ».
- Journal : « menu en roue : … → non » (×47) n'est plus écrit, seuls les tests réussis (30 au plus) ; après « vidage abandonné après 5 échecs », plus de ligne trompeuse « vidage échoué (…), échec 0/5 : nouvel essai dans 300 s ».
- À observer : un pousseur qui arrive à un escalier gare sa brouette au pied, jamais sur une marche, et ne reste plus immobile des minutes (lignes « immobile depuis … » au plus quelques-unes) ; vidage vers un stockage en haut d'un escalier : « retenu inaccessible … déchargement à la main seulement » puis allers-retours à la main ; lignes « [Brouette] coût : … → … » et « coût de la brouette : … → … » sans avertissement, abri à 4 planches + 2 fer et brouette à 3 planches + 1 rondin dans le menu de construction ; colonne 545,139,599 qui ne change plus d'état quand un Bricktron y passe ; plus de « Hover: Palette → non ».

## Magique 0.1.1 — ateliers validés, autel de cristal et portail en arche

- Retour joueur : « des structures ne se valident pas à la fin de la construction (atelier de magie et atelier pour les bombes) ». Cause : pour un plan (`Blueprint`) ou un chantier (`BuildGoal`), la capacité du récepteur **est** le coût de construction, et `Blueprint.OnReceivedNewItem` ne transforme le plan que si `IsFull()` (toutes les quantités à 0). `Capacites` ajoutait « BlueCrystal → n » à tout contenant qui accepte le soufre, plans compris : un atelier qui coûte du soufre attendait n cristaux bleus pour toujours.
- Les plans et chantiers sont exclus de l'ajout. Les plans déjà touchés sont réparés en jeu, 10 s après leur première vue : le cristal bleu / purifié est retiré du coût s'il n'est pas dans le modèle de la fabrique ; sur l'hôte, les cristaux bleus ou purifiés **déjà livrés** hors coût sont sortis du contenu et posés au sol près du plan (`ClasseMoi.Move`, puis `Recepteur.ResetDescriptions`), sinon le plan ne pouvait jamais être « plein » ; un plan complet est ensuite revérifié (`OnReceivedNewItem`) pour qu'il se transforme enfin. Le plan n'est marqué réparé que si la réparation a abouti : sinon nouvel essai toutes les 10 s (6 au plus, puis un avertissement ; un client attend l'hôte). Si le plan n'est pas encore plein, le journal donne ce qui reste à livrer. Les plans de démolition sont ignorés.
- `Cristaux` : le patch de `BlockInfoGenerator` vise le type du bon espace de noms (avertissement HarmonyX corrigé).
- À observer : ligne `[Capacités] plan réparé : …` sur une sauvegarde avec un atelier bloqué (cristaux posés au sol à côté, « reste à livrer » si incomplet), puis l'atelier qui devient un bâtiment ; un nouvel atelier de magie ou des bombes se valide normalement ; les palettes et stockages acceptent toujours le cristal bleu.

### Fournaise magique : autel de cristal (fiche docs/design/fournaise-magique-autel.md)
- Retour joueur : « on voit les lingots en cours de fabrication alors que ce sont des cristaux, et la structure n'a rien de magique ». **Cause** : la fournaise magique n'était qu'une fournaise teintée en bleu, avec feu et ronflement de fournaise.
- **Changement** : l'objet et le plan sont redessinés à l'exécution en autel (socle et anneau de pierre, 4 piliers inclinés, cristal central en rotation, bassin). Le feu et sa boucle sonore sont coupés par deux préfixes sur `FurnaceEffects.StartBurning/StopBurning`, limités aux objets porteurs de `FournaiseAutelAnim` : la fournaise normale ne change pas. Chaque article de la file apparaît comme un cristal dans le bassin (6 au plus, faction alliée seulement). Le cristal en cours grandit et prend la teinte du produit selon `burnUntil` ; un éclat marque la fin d'un article ; une lumière bleue pulse pendant la fabrication. Nouveaux réglages F1 « Apparence magique » : `FournaiseAutel`, `FournaiseLumiere` (avant 0.1.1 : fournaise teintée, sans lumière).
- **Après relecture** : le réglage `FournaiseAutel` est figé à la première lecture (au démarrage) et sert à l'objet comme à chaque plan refait : avant, le plan relisait le réglage et pouvait différer de l'objet (prend effet au prochain lancement du jeu). Un `try` et une ligne `Patch OK` par préfixe ; le feu n'est coupé que si les deux sont posés. L'éclat ne part plus que pour un cristal produit (baisse de la file à la fin `burnUntil` d'un cycle) : plus d'éclat sur une commande annulée ni quand la fournaise cesse d'être alliée ; sur un client (pas de `burnUntil`), plus d'éclat.
- **À observer** : `[Fournaise magique] apparence figée pour cette session : …`, `Patch OK : fournaise magique, StartBurning …` et `… StopBurning …`, `[Fournaise magique] autel construit sur …`. Plus de son de feu sur la fournaise magique ; les cristaux du bassin suivent la file, avec un éclat à chaque cristal produit et aucun quand on annule une commande.

- Retour joueur : « quand elle produit il y a juste une lueur bleutée, il faudrait ajouter un peu plus de magie avec des lucioles ». **Changement** (`FournaiseAutelAnim`) : pendant la fabrication, des lucioles (copies nettoyées de `PortailArche.NouvelleLuciole`, sans comportement) montent en spirale du fond de la cuvette vers le cristal central, et leur traînée est relancée à chaque tour ; un flux d'étincelles (`ApparenceMagique.Eclat` « CsrFlux », 10 à 30 par seconde selon l'avancement) est aspiré des cristaux bruts et de la cuvette vers le cristal ; le cristal tourne plus vite (30 à 90 °/s) et la lumière pulse plus fort ; à chaque cristal produit, gerbe de 24 étincelles et éclair de lumière. Rien hors fabrication, rien hors champ. Nouveau réglage `Apparence magique / FournaiseLucioles` (6, de 0 à 12 ; 0 = sans lucioles ; avant 0.1.1 : aucune).

### Portail : arche de pierre, voile et lucioles (fiche docs/design/portail-magique.md)
- Retour joueur : « il faudrait une structure plus impressionnante et magique », avec les lucioles et le bruit d'apparition d'un Bricktron pour la téléportation. **Cause** : le portail était un bloc teinté, sans effet lisible au passage.
- **Changement** : arche de pierre de 3 cases de haut (socles, montants, 9 voussoirs) avec 5 cristaux encastrés, voile translucide qui défile, cristal fantôme, lumière et lucioles d'ambiance (`PortailLucioles`, 0 à 12). Le volume reçoit la case (0,2,0) (occupe la case, fait obstacle) et le BoxCollider passe à 3 cases de haut. Au passage d'un Bricktron : nuée de lucioles aspirée au départ, gerbe à l'arrivée, son `Bricktron_Spawn`. Les nuées sont mises en réserve (16 × 12) avec un délai de 0,3 s par portail (0,5 s pour le son). Effets sur l'hôte seulement. Les lucioles reprennent `Environment.BricktronFirefly` dépouillé de tout composant autre que rendu, particules et lumière (pour éviter toute apparition de Bricktron), avec un repli en ParticleSystem créé en code. Réglages : `PortailArche`, `PortailEffetsPassage`, `PortailLumiere`, `PortailLucioles` (avant 0.1.1 : bloc teinté, effet BreakBlueCrystal).
- **Après relecture** : `PortailArche` est figé à la création de l'objet et réutilisé pour chaque plan refait (plan et objet avaient pu différer, case (0,2,0) sur le plan seulement) ; il décide aussi du volume, donc même valeur pour tous les joueurs en multijoueur (dit dans F1 et le README). La case (0,2,0) reçoit un masque explicite `occupy | obstacle` (+ `fantome` si le volume en porte, c'est-à-dire sur le plan) au lieu d'une copie de la case (0,1,0). Lucioles : particules gardées forcées en lecture automatique et en boucle, repli si rien de visible (aucun ParticleSystem qui émet ni MeshRenderer), traînées et particules effacées au recyclage (plus de trait entre l'ancienne et la nouvelle position). Le voile ne défile que sur sa propre matière `CsrVoile`, jamais sur la matière partagée du cristal.
- **À observer** : `[Portail] apparence figée pour cette session : …`, `[Portail] case (0,2,0) de « … » : masque de (0,1,0) = …, masque ajouté = …`, `[Portail] arche de pierre construite … case (0,2,0) : ajoutée`, `[Portail] lucioles : modèle … retirés : … ; gardés : N ParticleSystem (…), M MeshRenderer visible(s), T TrailRenderer` (ou `… : repli`). Les lucioles d'ambiance et des nuées doivent être visibles, sans traînée parasite ; aucun Bricktron ne doit apparaître après de nombreux passages ; rien ne doit se construire dans la case au-dessus d'un portail ; le cristal des palettes et des filons ne doit pas « couler ».

### Journal : lignes trompeuses ou vides corrigées
- `Exclude` était écrit dans le journal avant la création de l'objet visé ; le produit purifié était décrit (`DescribeProduct`) avant d'exister ; la recherche de la surcharge `RepresentativeOf` s'arrêtait sur le type de base (on passe à `IsInstanceOfType`) ; l'identifiant de recette est maintenant écrit en `.Info` ; l'avertissement de `TypeByName` sur `IDigGoalResourceSetting` est supprimé (`typeof`).
- **À observer** : plus d'avertissement ni de ligne vide de ces origines dans LogOutput.log.

### Retours de la deuxième partie : portails inachevés, pierre orange, icônes, recette illisible
- Retour joueur : « les Bricktrons ne terminent pas les portails ». **Cause** : la case (0,2,0) ajoutée au plan recevait `obstacle | occupy | fantome` (38), une case pleine dans un plan qui n'a que des cases fantômes (`BuildGoal` lit `volume.GetCases(VProperty.fantome)`). **Changement** : le plan reçoit `fantome` seul, l'objet `occupy | obstacle` ; un plan déjà posé avec l'ancien masque (sauvegarde, modèle d'une version précédente) est réparé à son activation par le composant `PortailPlanVerif` (bits `occupy | obstacle` retirés par `VolumeDataComponent.RemoveVPropertiesAt`). Suivi de la construction : postfix sur `Blueprint.OnReceivedNewItem` et `Blueprint.MorphToObject`, filtrés par `PortailPlanVerif` ; bilan des chantiers de portail une fois par minute au plus (`PortailSuivi.Tick`, liste des plans actifs sans `FindObjectsOfType`), une ligne par plan dont l'état a changé : chantier, objectifs, ouvriers, contenu reçu, reste à livrer.
- Retour joueur : « le socle et l'anneau de l'autel sont orange vif avec un motif rayonnant ». **Cause** : la pierre copiait la première matière texturée du modèle, pour la fournaise « Furnace_GlowShadow » (émissive, lueur du foyer). **Changement** : matière `CsrPierre` (remplacé plus bas par la pierre du jeu) propre (Legacy Shaders/Diffuse, texture de pierre générée, non émissive) ; les matières du modèle ne servent plus qu'au journal.
- Retour joueur : « les icônes de la fournaise magique et du portail dans le menu de construction montrent encore la fournaise et la statue de chevalier ». **Changement** : icônes dessinées par code qui suivent l'apparence figée de la session : autel de pierre grise au cristal bleu flottant (`FournaiseAutel` vrai), arche de pierre grise au voile bleu et cristaux sur la voûte (`PortailArche` vrai) ; ancienne apparence → anciennes icônes (fournaise teintée, arche en bois). Pas de rendu 3D du modèle (jugé trop risqué en Unity 5.6 sans caméra dédiée).
- Retour joueur : « on ne comprend pas la recette ni le coût », et il n'existait que 4 cristaux purifiés dans la partie. **Cause** : le jeu n'affiche aucun coût de construction, et le menu de construction n'a pas d'infobulle. **Changement** : infobulle au survol des boutons « Portail » et « Fournaise magique » du menu de construction : description, coût lu sur le plan (`CsrCoutPlan("CsrPortail")` en C#, capacité du récepteur du modèle de plan, affichée par `Panel_CsrCout.lua` avec le panneau Recipe du jeu, texte de repli sinon) et, pour la fournaise, la recette du cristal purifié. Superpositions : `GameMenu` bloc 3 (`h.CsrTooltip`), `SidebarFloatingMenu` (survol des boutons), `Meta_Structure` blocs 3 et 4, articles `Structure_CsrPortail` / `Structure_CsrFournaiseMagique` / `Panel_CsrCout`. Retirée un temps parce qu'on la croyait responsable du blocage des panneaux Structures / Blocs (« je ne peux plus ouvrir les panneaux de constructions et structures et blocs ») : son retrait n'a rien changé, la vraie cause (coroutine de fin d'image du jeu arrêtée par une exception au chargement) est corrigée dans l'IA 0.41.1 (« actions de fin d'image protégées »), et l'infobulle est remise. Ligne de journal : `[Fournaise magique] infobulle : coût de Blueprints.CsrPortail = PurifiedBlueCrystal ×2, StoneBlock ×2`.
- Lucioles : la clé `Environment.BricktronFirefly` est cherchée parmi plusieurs noms (`Firefly`, `MinitronFirefly`…), puis parmi les clés de la fabrique contenant « fire » ; le repli en ParticleSystem est gardé, et le journal dit ce qui a été trouvé.
- Demande de l'utilisateur : « vérifier si les portails de téléportation fonctionnent, comment ça se passe si j'en mets 3 ». **Fonctionnement** : toutes les entrées sont reliées entre elles (3 portails = 6 liens, A↔B, A↔C, B↔C, coût de 30 chacun, soit 3 pas de 10) ; le calcul de chemin choisit le portail de départ et d'arrivée qui raccourcit le trajet, sans enchaîner deux portails. **Cause d'une panne trouvée en relisant** : le jeu recrée les nœuds de chemin autour de toute case modifiée (`TestPathfinding.RebuildLod0` fait `new TerrainPathNode`). Le lien posé depuis un portail lointain gardait l'ancien nœud, vidé : après une construction, un minage ou un bloc posé à côté d'un portail, les autres portails ne menaient plus vers lui. **Changement** : toutes les 2 s, `Portail.VerifierLiens` contrôle chaque lien au niveau le plus fin et aux niveaux grossiers (`ParentNode` / `PathLodNode.Siblings`, utilisés pour les longs trajets). S'il en trouve un périmé, il refait les entrées de tous les portails d'un coup (une seule reconstruction où les nouveaux nœuds se relient entre eux ; entrée par entrée, elles se périmeraient l'une l'autre sans fin), au plus une fois toutes les 10 s. Le réseau est aussi journalisé quand il compte moins de 2 entrées (avant : rien), avec la raison d'un portail sans entrée. `PositionNext` est lu directement (avant : `Traverse`). Lignes : `[Portail] réseau : N portail(s), M entrée(s) praticable(s) …`, `[Portail] lien (x,y,z) → (x,y,z) périmé (terrain refait près d'un portail) : entrées des N portails refaites (k fois depuis le début).`, `[Portail] <Bricktron> passe de … à … (n passage(s) depuis le début).`
- Portail jamais terminé (retour partie 3, cause dans `Fabrique.DescSet` de l'IA 0.41.1 : coût faussé à 16 cristaux purifiés). Un plan chargé déjà complet ne reçoit plus rien, et `Blueprint.OnReceivedNewItem` n'était jamais rappelé. Le bilan par minute des plans de portail le relance sur l'hôte (`IsFull` et non vide, hors plans de démolition) : `[Portail] plan en (x,y,z) : complet (« … » sur « … ») sans avoir été transformé : transformation relancée.`
- **Nouvelles lignes de journal** : `Patch OK : Blueprint.OnReceivedNewItem (suivi des plans de portail)` et `… MorphToObject …` ; `[Portail] plan « … » réparé : case (0,2,0) … → … (ancien masque d'une version précédente)` ; `[Portail] plan en (x,y,z) : matériau reçu, contenu « … »`, `… transformé en objet « … »`, `[Portail] plan en (x,y,z) : <état>.` (une fois par minute au plus) ; `[Apparence magique] matière de pierre : « CsrPierre » (remplacé plus bas par la pierre du jeu) …` ; `[Icônes] menu de construction : icône dessinée « autel de cristal (fournaise magique) »` / `« arche de pierre (portail) »`.
- **Après relecture** : version minimale de l'IA alignée sur 0.41.1 partout (`BepInDependency` de Magique et de Logistique, README de publication, comme les manifests) ; lignes « matériau reçu » plafonnées à 50 pour la partie ; le bilan par minute oublie les plans disparus ; `AjouterCaseHaute` décide plan / objet selon l'appelant (plus d'après les cases du volume, case haute comprise), avec un avertissement si les cases d'origine (y < 2) disent l'inverse ; une image après une réparation d'ancien plan, le registre des volumes (`VolumeRegistry`) est relu sur la case haute : s'il garde `occupy | obstacle` de ce plan, la réparation est refaite et le volume réenregistré (`Unregister` / `Register`). Lignes : `[Portail] plan « … » : registre des volumes vérifié, case … sans occupy ni obstacle de ce plan.` ou `… réparation refaite et volume réenregistré : case libérée.`
- **À observer** : un portail posé se termine (ligne « transformé en objet ») ; le socle de l'autel est gris ; les deux icônes du menu montrent l'autel et l'arche de pierre; les panneaux Constructions, Structures et Blocs s'ouvrent ; aucun bouton en double dans le menu ; lucioles visibles.

### Fournaise magique : roue du clic droit maintenu
- Retour joueur : la roue de la fournaise magique proposait le fer et le verre. **Cause** : la fournaise magique est une copie de `Furnace`, avec le même `PieMenuTag` « Furnace » ; la roue lisait donc `MENU Furnace` (lingots de fer, verre).
- **Changement** (`FournaiseRoue.cs`) : la fournaise magique reçoit l'étiquette `CsrAutelMagique` (postfix sur `UISelectable.CheckTag` et sur le survol `Menu.<TestHover>m__0`) ; nouveau `MENU CsrAutelMagique` dans les superpositions (bouton `Crafting_CsrProduireCristal` « Cristal purifié », Arrêter), branches `Else: CsrAutelMagique` dans `PieMenu` et textes EN/FR dans `language.csv` ; la commande `Event_Crafting_CsrProduireCristal` est ajoutée à `Instructions` (postfix sur `Batire_Crafting`) et appelle `Instructions.ProduceRecipe` avec la recette du cristal purifié. La fournaise normale garde sa roue.
- **À observer** : `Patch OK : UISelectable.CheckTag (roue de la fournaise magique)`, `… Menu.TestHover …`, `… Instructions.Batire_Crafting …`, `[Fournaise magique] roue : bouton « Event_Crafting_CsrProduireCristal » enregistré`, puis au clic `[Fournaise magique] roue : ordre « produire du cristal purifié » envoyé` ; la roue de la fournaise magique ne montre plus le fer ni le verre, et le bouton lance bien la purification (y compris chez un invité : à vérifier, l'hôte doit accepter la recette).

### Portail : ordre « traverser » (fiche docs/design/portail-ordre.md)
- Demande joueur : pouvoir envoyer des Bricktrons de l'autre côté d'un portail d'un simple ordre. **Avant** : un ordre « aller » sur un portail les faisait s'arrêter à côté ; seul le calcul de chemin empruntait les portails, quand il y trouvait un raccourci.
- **Diagnostic (IL de firstpass)** : `DirectOrderProject.AddMoveToGoal`, `AddMoveToVolumeGoal` et `AddSmartTransferGoal` tournent sur la machine qui clique (son « aller », `AssignToIdle`) puis envoient `UNetProjectCmd.CallCmdAdd…`. Chez l'hôte, on ne voit donc que ses propres ordres ; ceux d'un invité arrivent par la commande réseau. D'où **hôte seulement** : chez un invité, l'ordre du jeu est gardé (une ligne de journal le dit).
- **Changement** (`PortailOrdre.cs`) : préfixes sur ces trois méthodes ; la cible est le portail (objet, ou case de l'arche jusqu'à 2 cases au-dessus de la base). Les ordres de l'image (un par Bricktron sélectionné) sont regroupés et décidés à l'image suivante : une seule autre destination → départ direct (réglage `PortailMenuToujours`, faux par défaut) ; sinon petit menu IMGUI près du curseur : destinations triées par distance (9 au plus), « n — à d blocs, direction vue de la caméra, plus haut / plus bas de h », « Aller au portail sans le traverser », « Annuler (Échap) » ; touches 1-9, Échap, clic droit ou clic hors du menu pour fermer ; le portail survolé brille et son cristal tourne vite (arche de pierre seulement). Pendant le menu, les cartes souris et clavier Rewired actives sont coupées et rendues exactement, une fois les touches relâchées (3 s au plus, tout de suite si le composant disparaît). Les Bricktrons marchent vers l'entrée du portail par l'ordre « aller » du jeu, sont suivis toutes les 0,2 s, traversent comme au passage automatique (`Portail.Traverser`, mêmes effets) puis reçoivent un petit ordre de dégagement vers une case libre autour de l'entrée d'arrivée (pour ne pas boucher le portail). Tout autre ordre du joueur annule le voyage ; abandon (avec message) si immobile 10 s ou après 180 s ; portail d'arrivée détruit → « Le portail choisi n'existe plus. ». Messages : « Ce portail n'a pas de case libre devant lui. », « Ce portail n'est relié à aucun autre. ». Nouvelle section F1 « Portails » : `PortailOrdreTraverser` (vrai ; faux = jeu d'origine) et `PortailMenuToujours` (faux).
- **Écarts à la fiche** : Maj + clic (mise en file) n'est pas géré : la traversée remplace l'ordre en cours (une ligne de journal le dit) ; le clavier est coupé aussi pendant le menu (Échap ouvrirait le menu pause et 1-9 les groupes), donc pas de caméra au clavier pendant le choix ; pas de traversée pour un invité, même avec une seule destination (critère 17 partiel) ; mise en valeur limitée à l'arche de pierre ; noms de portails non gérés (décision : numéro et distance).
- **À observer** : `[Portail] ordre « traverser » : AddMoveToGoal(…) ; AddMoveToVolumeGoal(…) ; AddSmartTransferGoal(…) ; Labor.SendOrder ok ; blocage souris Rewired ok.` puis `Patch OK : ordre « traverser » des portails …` ; au clic `[Portail] ordre (diagnostic) : <méthode> appelée hôte pour …` (dit quelle méthode le jeu utilise pour un clic sur un portail) ; `… une seule destination … vont traverser` ou `… menu ouvert, k destination(s)` ; `… destination n°i … choisie` ; `[Portail] ordre : X arrive au portail … et traverse vers …` ; **À SIGNALER** : `… replacé par la locomotion après la traversée`, `blocage souris Rewired ABSENT`. En jeu : aucun clic ni touche ne passe au jeu sous le menu, la souris et le clavier refonctionnent toujours après fermeture, les Bricktrons ne restent pas sur la case d'arrivée.

### Retours de la troisième partie : ordre de portail sans effet, roue « Traverser », trajets autonomes
- Journal : `Patch Menu.TestHover : Null method`. **Cause** : `UISelectable.Assembly.GetType("Menu")` rend null (la classe `Menu` du Livre n'est pas dans cette assemblée). **Correctif** (`FournaiseRoue.TypeMenu`) : recherche de `Menu` (avec `TestHover`) dans toutes les assemblées, comme la brouette ; patch facultatif (sans lui, la roue passe par `UISelectable.CheckTag` seul, ligne d'information).
- Retour joueur : « je ne vois pas l'ordre pour utiliser un portail même en clic droit, et quand je clique sur le portail avec un bricktron il s'arrête devant » ; « Se déplacer vers » près de l'autre portail fonctionne (le calcul de chemin passe par le lien). **Cause** : le clic simple ne passe pas par `DirectOrderProject.AddMoveTo*` (qui ne sert qu'aux boutons de la roue) mais par `UNetContextualCmd.CallCmdBatchedContextualAction…` → chez l'hôte `ContextualAction` → `ContextualActor.Prepare` (`BuilderActor.ToGameComponent` choisit `Move.MoveToVolume` : arrêt devant le volume) → `ContextualActor.SendOrder`. Les préfixes de 0.1.1 ne voyaient donc jamais ce clic, et ne journalisaient que pour une cible portail.
- **Changement** (`PortailOrdre.cs`) : postfix sur `ContextualActor.Prepare` (retient l'acteur et le portail visé), préfixe sur `ContextualActor.SendOrder` (le clic d'un portail par l'hôte est intercepté), préfixe sur les `CallCmdBatchedContextualAction*` (reconnaît les clics de cette machine ; ceux d'un invité gardent l'ordre du jeu, une ligne le dit). Les préfixes `DirectOrderProject` ne font plus que noter (diagnostic) : « Se déplacer vers » sur un portail garde l'ordre du jeu. Le départ (`Partir`) envoie chaque Bricktron par l'ordre « aller » du jeu vers une case libre autour de l'**entrée du portail d'arrivée** : le calcul de chemin passe lui-même par le lien (fonctionne aussi chez un invité) ; repli hôte seulement (marche vers l'entrée puis téléportation) s'il n'y a aucune case libre.
- **Roue du clic droit maintenu** (`PortailRoue.cs`, nouvelles superpositions) : le portail reçoit l'étiquette `CsrPortail` (postfix sur `UISelectable.CheckTag`) ; `MENU CsrPortail` (Traverser le portail, Casser, Se tourner vers, Se déplacer vers), branche `Else: CsrPortail` dans `MENU Bricktron`, bouton `CsrPortailTraverser` (`Event_CsrPortail_Traverser`, icône de « Se déplacer vers »), textes EN/FR. La commande est ajoutée à `Instructions` (quand `Action_MoveTo` y figure) : une destination → départ direct, plusieurs → menu IMGUI ; messages « Sélectionnez des Bricktrons pour traverser le portail. » et « Ce portail n'est relié à aucun autre (il en faut 2). ».
- Retour joueur : les Bricktrons n'empruntent jamais un portail d'eux-mêmes pendant leurs tâches. **Cause** (code décompilé) : l'IA du jeu ne choisit que des objets de la même région que le Bricktron (`Knowledge.RegionsOf`), régions calculées par un parcours du graphe de chemin à plusieurs niveaux qui ne voit presque jamais les liens ajoutés aux nœuds fins (voir AI 0.41.1, `LiensRegions`). **Changement** : `Portail.Source.Paires` donne les paires entrée → entrée reliée au plugin IA, qui réunit les régions des deux côtés. Diagnostic : `[Portail] trajet autonome (i/12) : X passe par le portail A → B pour sa tâche (projet)` (dernier ordre du Bricktron qui ne vient pas du joueur), puis `[Portail] trajets autonomes : n passage(s) décidé(s) par l'IA…` toutes les 5 min s'il y en a de nouveaux.
- **À observer** : `Patch OK : Menu.TestHover (…)` (ou la ligne d'information) ; `Patch OK : ContextualActor.Prepare / SendOrder (…)`, `Patch OK : UNetContextualCmd.CallCmdBatchedContextualAction… (n méthode(s)…)` ; au clic sur un portail `[Portail] clic d'ordre (diagnostic i/12) : … = PORTAIL en (x,y,z), clic de cette machine` puis `[Portail] ordre : N Bricktron(s) envoyé(s) près de l'entrée (x,y,z) (chemin par le portail)` ; roue : `[Portail] roue : bouton « Event_CsrPortail_Traverser » enregistré`, puis `[Portail] roue : « Traverser le portail » : …` ; tâches : `[Liens] régions de l'IA : n lien(s) de chemin, k réunion(s)…` puis des lignes `[Portail] trajet autonome`. Construction : `[Liens] chantiers (i/12) : X cherche des blocs à poser de l'autre côté d'un lien A → B (projet …)` (AI 0.41.1, `LiensChantiers`). **Limite** : pour les ressources, les stockages et les autres cibles, la distance reste à vol d'oiseau (pas de coût du détour par le portail) ; seuls les chantiers suivent l'ordre du parcours, détour compris.

### Retours de la quatrième partie : portail sans traversée, pierre du jeu
- Retour joueur : « le portail fonctionne pas bien, ils ne traversent pas seuls et même en sélectionnant un numéro de portail ça ne fonctionne pas » ; « Se déplacer vers » près de l'autre portail fonctionne. **Constat** (journal et code décompilé) : l'ordre envoyé par le plugin est le même que celui d'un clic sur le terrain (`DirectOrderProject.AddMoveToGoal` → `Order.Move.RunToward`) ; le joueur n'a jamais cliqué « Traverser le portail » mais « Se déplacer vers » de la roue (`AddMoveToVolumeGoal`, non intercepté : le Bricktron s'arrêtait devant l'arche) et le clic simple. Ce qui manquait : un suivi des Bricktrons envoyés et une traversée garantie quand le chemin par le lien n'est pas suivi.
- **Changement** (`PortailOrdre.cs`) : « Se déplacer vers » de la roue sur un portail est intercepté comme le clic simple (réglage `PortailOrdreTraverser`, sinon l'ordre du jeu est gardé et une ligne le dit). Sur l'hôte, chaque Bricktron envoyé est suivi : il marche vers une case libre près de l'entrée de l'autre portail (chemin par le lien) ; s'il arrive près de cette entrée, la traversée est comptée ; s'il reste immobile 4 s hors de l'entrée, ou 90 s sans traverser, **repli** : marche vers l'entrée de départ puis téléportation par `Portail.Traverser` ; posé sur l'entrée sans téléportation par le lien, la traversée est commandée. Les ordres du plugin n'annulent plus le suivi (`SendOrder` n'annule que les ordres du joueur). Un invité garde la marche simple (hôte seulement).
- **À observer** : `[Portail] « Se déplacer vers » de la roue … (traversée)` ; `[Portail] ordre : N Bricktron(s) envoyé(s) près de l'entrée … (chemin par le portail, suivis : repli automatique si pas de traversée)` ; pour les 12 premiers Bricktrons, `[Portail] suivi 1 s / 3 s / 6 s : … à d de l'entrée A, à d de l'entrée B, en marche / immobile depuis n s, case suivante …, projet …` ; puis `… a traversé par le chemin du portail (…)`, ou `… chemin par le lien non suivi (immobile 4 s), repli : marche vers l'entrée … puis téléportation (repli n° N)`, ou `… est sur l'entrée … sans téléportation par le lien : traversée commandée`. Le Bricktron doit finir de l'autre côté dans tous les cas.
- Retour joueur : « il faudrait appliquer la même texture que la pierre du jeu sur le portail et la fournaise magique ». **Changement** (`ApparenceMagique.Pierre`) : la pierre de l'arche et de l'autel prend la matière des blocs de pierre du jeu, lue à l'exécution comme le fait le jeu pour les blocs posés (`Factory.Peek(Blocks/Stone_Brick).GetComponent<MeshRenderer>().sharedMaterial`, puis `Stone_DoubleBrick`, `Stone_Column_Middle`, `Stone_Arch`) ; matière partagée, jamais modifiée, aucun fichier ajouté au dépôt. Les UV de chaque face du maillage sont ramenés dans la zone UV qu'utilise le bloc (`Maillage.ZoneUv`, une répétition au plus par face) pour ne pas déborder sur une autre case si la texture est un atlas. Repli, si aucun bloc n'est trouvé : l'ancienne texture générée `CsrPierre`. Cristaux, voile, lumière et plan fantôme inchangés.
- **À observer** : `[Apparence magique] matière de pierre : trouvée, celle du bloc « Blocks/Stone_Brick » : « … », shader « … », texture « … », zone UV du bloc (…) → (…)` (ou `texture entière`), sinon l'avertissement `… repli sur la texture générée « CsrPierre » … bloc de pierre du jeu introuvable (…)`. En jeu : l'arche et l'autel ressemblent aux blocs de pierre posés (même grain, même teinte, pas de couleurs d'une autre case, pas de bandes étirées) ; le plan fantôme reste bleu translucide.
- Retour joueur : « il faudrait aussi intégrer le menu des portails dans la DA du jeu ». **Choix** de cette partie : garder une fenêtre IMGUI (la roue du jeu semblait trop rigide), dessinée avec les ressources de l'interface du jeu ; elle a été remplacée dès la partie suivante par un sous-menu de la vraie roue (voir plus bas). **Ce qui en reste** (`PortailMenuStyle.cs`) : le bandeau de messages de `PortailOrdre` prend la police la plus utilisée par les textes uGUI du jeu (`UnityEngine.UI.Text`, hors Arial) et, comme fond, le sprite 9-tranches le plus fréquent des `Image` du jeu qui ne sont pas le graphisme d'un `Selectable`, dessiné en 9 morceaux (marche aussi dans un atlas ; sprites intégrés d'Unity exclus). Sans sprite trouvé, le fond est noir à 90 %, comme l'infobulle du jeu (`Tooltip.Show`). Le code de l'ancienne fenêtre (sons, sprite et couleurs de bouton, survol) a été retiré à la relecture. Aucun fichier ajouté.
- **À observer** : au premier bandeau affiché, la ligne `[Portail] bandeau de messages : présentation aux couleurs du jeu (le choix de destination est dans la roue) ; police « … » (n texte(s) du jeu), fond « … » (n image(s), bords …).` Les éléments manquants y sont nommés (police de l'IMGUI, fond noir de l'infobulle). En jeu : le bandeau a la police et le cadre des panneaux du jeu, texte lisible, sans sprite étiré ni déformé.

### Retours de la cinquième partie : traversée autonome des portails, choix de destination dans la roue
- Retour joueur : « ils ont du mal à passer tout seul au portail quand meme ». **Cause** (`Portail.TryTeleport`) : la traversée n'était déclenchée que si le Bricktron occupait la case d'entrée **et** si `Locomotion4.PositionNext` était une entrée reliée. Or `PositionNext` est le nœud qui suit le nœud visé : au moment où le Bricktron atteint l'entrée, il désigne déjà la case située après la sortie (ou rien), si bien que le test échouait le plus souvent ; le Bricktron restait devant l'arche ou faisait demi-tour. Les régions de l'IA ne sont pas en cause.
- **Changement** (`Portail.cs`) : le déclenchement lit les nœuds du chemin suivi (`PathIterator` : nœuds et indice courant) et part dans deux cas : « lien suivi par le jeu » (le nœud courant ou un nœud proche du chemin est l'entrée et le suivant une sortie reliée) et « proximité + chemin vers l'autre côté » (Bricktron à moins d'une case de l'entrée, et une sortie reliée plus loin sur son chemin). Délai de 3 s par Bricktron après une traversée (pas d'aller-retour). Le suivi des ordres de `PortailOrdre` passe par ce même déclenchement ; son repli (téléportation forcée si le Bricktron reste devant l'entrée) ne sert plus qu'en dernier recours. Les échelles de Logistique (mêmes liens, sans téléportation) ne passent pas par ce code.
- Retour joueur : « le menu des portails n'est toujours pas dans la DA du jeu, ça se voit que c'est un menu en plus, je parlais du menu circulaire ». **Changement** (`PortailRoue.cs`, superpositions) : la fenêtre IMGUI est supprimée (ainsi que le blocage du clavier et de la souris par Rewired et le réglage `PortailMenuToujours`). Dans la roue du clic droit maintenu sur un portail, « Traverser le portail » reste un bouton direct si le portail ne mène qu'à un autre ; avec plusieurs destinations, c'est un sous-menu de la vraie roue du jeu : 8 emplacements fixes `CsrPortailDest1…8` (`Event_CsrPortail_DestK`, survol `Event_CsrPortail_SurvolK`), chacun caché (`Hole`) si la destination n'existe pas (`If: Condition_CsrPortail_DestK`). Le titre « Portail n°1 - 123 blocs » et l'infobulle (direction vue de la caméra, hauteur) sont écrits à l'ouverture de la roue par un postfix sur `PieContenu.GetButtonData` (texte préfixé `&&`, affiché tel quel par `I2Helper.TryGet`). Destinations numérotées de la plus proche à la plus lointaine. Le survol fait briller le portail d'arrivée, le clic envoie les Bricktrons sélectionnés (même départ et même suivi que le clic simple). Casser, Se tourner vers et Se déplacer vers restent dans la roue.
- Clic simple sur un portail à plusieurs destinations : départ vers la **plus proche** (la roue ne peut pas s'ouvrir sur un clic simple) ; un bandeau le dit une fois par partie (« Clic droit maintenu sur le portail pour choisir »). `PortailMenuStyle` ne sert plus qu'à ce bandeau de messages.
- **Limites** : 8 destinations au plus dans la roue (les suivantes ne sont pas proposées). Multijoueur : les boutons s'exécutent sur la machine qui clique ; chez un invité, seul l'ordre de marche part (téléportation et suivi par l'hôte, qui doit avoir le plugin) ; l'interception du clic simple reste hôte seulement.
- **À observer** : `Patch OK : PieContenu.GetButtonData (textes des destinations du portail dans la roue)` ; `[Portail] roue : boutons enregistrés : « Event_CsrPortail_Traverser », 8 destinations (…)` ; à l'ouverture du sous-menu, `[Portail] roue (n/10) : sous-menu « Traverser le portail » du portail en (x,y,z) : N destination(s) : « Portail n°1 - … blocs », …` ; au clic `[Portail] ordre : destination n°K (x, y, z, N blocs) choisie dans la roue pour n Bricktron(s) …` ; pour la traversée, `[Portail] passage (lien suivi par le jeu, k/15) : …` ou `[Portail] passage (proximité + chemin vers l'autre côté, k/15) : …`, et toutes les 5 min `[Portail] bilan 5 min : a traversée(s) autonome(s), o traversée(s) d'ordre, r repli(s) des ordres (…)`. En jeu : avec 3 portails, la roue montre « Traverser le portail » → 2 boutons « Portail n°1/2 - N blocs » aux couleurs du jeu, aucun bouton vide ; avec 2 portails, bouton direct ; les Bricktrons occupés à une tâche de l'autre côté passent l'arche sans s'arrêter devant ; les échelles marchent comme avant.

### Après relecture (portails validés en jeu le 13/12/2026, comportement inchangé sauf la recharge)
- `Portail.Traverser` pose aussi la recharge de 3 s du Bricktron traversé (comme `TryTeleport`) : après un repli forcé de `PortailOrdre`, `TryTeleport` ne peut plus le renvoyer aussitôt à son point de départ.
- `PortailSuivi.Tick` : un plan de portail complet non transformé reçoit au plus **6** relances de `Blueprint.OnReceivedNewItem` (une par minute) ; la ligne dit `(essai i/6)`, puis `dernier essai`.
- `PortailOrdre` : le type `UNetContextualCmd` est cherché d'abord par son nom court (le nom long ne résolvait pas : avertissement HarmonyX à chaque lancement) ; la table des sources d'ordre (`_sourceJoueur`) est purgée des Bricktrons détruits chaque minute, avec les recharges.
- `PortailMenuStyle` : code mort de l'ancienne fenêtre retiré (sons, sprite et couleurs de bouton, survol, couleur de texte) ; restent la police, le fond et le cadre du bandeau. Ligne de journal corrigée.
- Journal moins bavard : nouveau réglage `[Diagnostic] JournalDetaille` (false, jeu d'origine : sans objet) ; la hiérarchie des objets du portail et de la fournaise (`ApparenceMagique.Releve`, environ 90 lignes au démarrage) n'est écrite que s'il est vrai, et la coquille « hiérarchie de le portail » devient « hiérarchie du portail ». `CsrCoutPlan` ne journalise le coût qu'une fois par plan.
- **À observer** : plus d'avertissement HarmonyX sur `UNetContextualCmd` au lancement ; pas de lignes `[Apparence magique] hiérarchie …` avec le réglage par défaut ; une seule ligne `[Fournaise magique] infobulle : coût de Blueprints.CsrPortail = …` par plan ; un Bricktron replié qui traverse ne repart pas en sens inverse ; les portails se comportent comme lors de la validation.

## AI 0.41.1 — Bricktrons inactifs, choix de tâches et allocations

- Retours joueur : « Bricktrons inactifs, mauvais choix de tâches, freezes / lenteurs ».
- Relance des inactifs : délai propre à chaque Bricktron, doublé à chaque relance sans succès (plafond 120 s) et remis au réglage dès qu'il a travaillé ; les Bricktrons disparus sont oubliés (les dictionnaires ne grossissent plus sans fin).
- Ordre de construction : le « dernier bloc pris » était retenu par `BuildGoalProvider.ReactToAcceptedGoal`, appelé pour **chaque** bloc évalué ; la continuité suivait le dernier bloc examiné. Il est maintenant retenu à la fin de la sélection (`GoalSelector.GoalIsRejected` rend false). `Bloques` passe en priorité Last, après la livraison directe, pour voir la réponse finale.
- Chantiers : un chantier vide qui garde des ouvriers n'est plus supprimé (ils repassaient Inactif et le joueur perdait son affectation) ; seul l'hôte fait le ménage (chaque joueur envoyait sa commande).
- Allocations retirées des chemins fréquents : délégués au lieu de `MethodInfo.Invoke` (`Livraison`, `Trajets`), `NatureRegistry` pris dans `Brix.Engine.Nature` (l'ancien nom n'existait pas : avertissement HarmonyX), réflexion préparée une fois et compteurs autour de `CheckSnapToFloor` et de `PopOutOfGround` (qu'il appelle, et qui appelle aussi `PathBlockedAt`) au lieu d'une `StackTrace` à chaque chemin bloqué (`Arrets` : le diagnostic nomme `CheckSnapToFloor > PopOutOfGround` quand c'est lui ; dégagement inchangé), tampons réutilisés (`ProjectLabels`), icône ratée retentée après 10 s seulement (`Icones`), `Portage` sans `ToList()` ni texte construit quand il n'est pas journalisé. Code mort de la garde des matériaux (0.19.x) retiré.
- `LiensChemin` : une exception d'une source de liens n'est journalisée qu'une fois, avec sa trace ; le nombre de répétitions est donné toutes les 5 min. `Escaliers` : le rapport compte des épisodes (une paire Bricktron / allié bloquant) et non plus chaque image d'attente.
- `Minage` (journal du 13/12 : « Francisco ne va pas miner : il porte PurifiedBlueCrystal » ×8 de suite, puis plus rien pour les autres) : une ligne par Bricktron et par minute, 60 au plus pour la session (compteur non remis à zéro au chargement d'une partie).
- Retour joueur (partie 2) : erreurs `NullReferenceException` en série dans `Project.GetGoalCount` au survol des boutons d'objectifs. **Cause** : `Data_Project:GetSelectedGoalCount` appelle sans `pcall` `Project.GetGoalCount` sur un chantier sélectionné qui n'existe plus côté C# (chantier vide retiré, plan de portail transformé). **Changement** : finaliseur HarmonyX sur `Project.lua_GetGoalCount` (`Patch OK : Project.GetGoalCount (chantier disparu → 0 objectif au lieu d'une erreur)`) : l'exception devient « 0 objectif », aussi pour `UnityEngine.MissingReferenceException` (objet Unity détruit), journalisée 5 fois au plus (`[Noms] Project.GetGoalCount sur un chantier disparu (…) : 0 renvoyé au lieu de l'erreur`).
- Retour joueur (partie en invasion) : « je ne peux plus ouvrir les panneaux de constructions et structures et blocs », « bloqué dès le chargement », « j'ai un bâtir qui s'est créé mais le panneau est resté fermé ». **Cause** (suivi `[Panneaux]` du Diag) : le clic crée bien le chantier « Bâtir » (`UNetGroupe.CmdCreate`), et `UISelectable.OnStartClient` demande sa sélection par `Neo.Relais(() => UIGameSelector.AddToSelection(…))`, qui n'est jamais exécutée. `Brix.Engine.Neo.Relais(Action, string)` range l'action dans une file vidée par la coroutine `UpdateEndOfFrame`, **sans try/catch** : une seule exception arrête la coroutine pour toute la partie, et toutes les actions de fin d'image suivantes sont perdues (sélections, ouvertures de panneaux…). Au chargement, une `NullReferenceException` dans `ItemCounts.GetExistingResource` (relais de `ItemCounts.SetOrAddResource` qui lit `transform` sur un affichage déjà détruit) l'arrêtait (`output_log.txt`). **Changement** (`RelaisProtege`, toujours actif) : préfixe sur `Neo.Relais(Action, string)` qui enveloppe l'action dans un try/catch ; l'exception est journalisée (`[Relais] exception dans l'action de fin d'image « … »`, pile complète la 1re fois, puis à la 10e et à la 100e pour un même nom) et la coroutine continue. Ligne `Patch OK : Neo.Relais (actions de fin d'image protégées)`. La surcharge `Relais(Action, float, string)` passe par `Update()`, déjà protégé : non modifiée. La source de l'exception `ItemCounts` reste à identifier grâce à cette ligne.
- Retour joueur (partie 3) : « j'ai mis la priorité au max pour qu'ils finissent un portail et ils ne le font pas ». Le journal montrait un plan de portail qui demandait « cristal purifié -> 16 » (modèle : 2) et attendait encore 10 cristaux purifiés, absents de la partie. **Cause** : `Fabrique.DescSet` appelait `Description.Add(adjectif)`, qui range l'objet tel quel, sans copie (IL de `Description::Add`). Avec un adjectif statique du jeu (`Adjectif.purifiedBlueCrystal`, `plankBlock`, `iron`, `woodBlock`…), `Set(adjectif, n)` réglait la quantité de l'objet **partagé** par toutes les descriptions qui l'avaient reçu : coût du portail (2), place du produit de la fournaise (8), contenants de `Capacites`, coûts de la brouette et de son abri. Le dernier réglage s'imposait à tous, et les `Add` sur l'adjectif déjà présent doublaient la valeur. **Correctif** : `DescSet` insère une copie (`Adjectif.Clone`). Ligne d'avertissement unique `[Fabrique] Adjectif.Clone indisponible pour … : l'adjectif partagé est ajouté tel quel.` si la copie échoue.
- Retour joueur (portails) : les Bricktrons ne passent jamais d'eux-mêmes par un portail ou une échelle pendant leurs tâches, alors qu'un « Se déplacer vers » y passe. **Cause** : l'IA ne choisit que des objets de la région du Bricktron (`Knowledge.RegionsOf`, lu par `CanReach`, `ReacheableObjectsFromWithKey`, `ClosestStorageWithRoomFor`…). Ces régions sont recalculées en boucle par `KnowledgeDisjointRegionsFinder`, un parcours du graphe de chemin à plusieurs niveaux : dès qu'un nœud fin a un parent « plein », il monte au parent (`PathLodBuilder.PushOuterPaths`) sans lire les voisins du nœud fin, où `LiensChemin` ajoute ses liens. **Changement** (`LiensRegions.cs`, nouvelle méthode virtuelle `SourceLiens.Paires`) : postfix sur `PrepareVolumesStep` (relevé des nœuds des extrémités de liens, fin et parents pleins), sur `Accepter.Visit` (région qui atteint chaque extrémité) et préfixe sur `ResultStep` (réunion des régions des deux bouts par `UnionRegion.UnionWith`). Sans source de liens, rien n'est fait. Journal : `Patch OK : KnowledgeDisjointRegionsFinder (…)`, puis à chaque changement `[Liens] régions de l'IA : n lien(s) de chemin, k réunion(s) de régions[, m lien(s) dont un bout n'a aucune région connue].` Limite : distance à vol d'oiseau inchangée pour le choix des ressources et stockages.
- **Construire de l'autre côté d'un lien** (`LiensChantiers.cs`) : un bâtisseur cherche ses blocs avec `BuildGoalFinder`, parcours en largeur depuis sa position qui monte aux parents pleins comme celui des régions, et ne franchissait donc pas les liens. **Changement** : postfix sur `BuildGoalFinder.Accepter.Visit` ; quand le nœud visité contient le départ d'un lien (table de `LiensRegions`, refaite à chaque calcul des régions), le nœud d'arrivée est mis en file (`Searched.Add` + `Queue.Enqueue`), et le parcours continue de l'autre côté. Les chantiers trouvés gardent l'ordre du parcours : le détour par le lien compte pour eux. Si une zone de recherche est déjà fixée (±25 autour d'un bloc accepté, `ConstrainBounds`), un lien dont l'arrivée est hors zone n'est pas franchi. Table vide = sortie immédiate. Journal : `Patch OK : BuildGoalFinder (…)`, puis au plus 12 lignes `[Liens] chantiers (i/12) : X cherche des blocs à poser de l'autre côté d'un lien A → B (projet …)` et un bilan toutes les 5 min. À observer : un projet de construction posé uniquement de l'autre côté d'un portail ou en haut d'une échelle doit être construit sans ordre du joueur.
- **Régions et liens : diagnostic** (`LiensRegions.cs`, retour « 8 liens, 0 réunion ») : 0 réunion ne voulait pas dire un échec, mais que les deux bouts de chaque lien étaient **déjà dans la même région** (le parcours du jeu traverse le lien par les nœuds fins près de l'arche) : la région n'est alors pas ce qui empêche les Bricktrons de passer. Le résumé distingue maintenant les causes (`[Liens] régions de l'IA : N lien(s) de chemin : F réunion(s) faite(s) par le plugin, D lien(s) déjà dans une même région, S … aucune région, K … pas de nœud de chemin`), lit aussi la table `_nodeRegions` du parcours pour les bouts qui n'avaient pas de région, et donne une ligne par lien et par cause (`[Liens] région du lien X → Y : …`, 24 au plus par session). Nouveau patch `Knowledge.SignalOutOfReach` (diagnostic seul) : quand un chemin échoue, le jeu raye l'objet visé et ses voisins pour ce Bricktron (`KnowledgeExcluder`) ; si des liens existent, une ligne `[Liens] exclusion de l'IA (n/12) : chemin échoué de A vers « B » … ; lien le plus proche …` le dit (12 au plus).
- Logistique et Magique dépendent de `KiwiSavage-CastleStoryRework_AI-0.41.1` dans leur manifest (minimum `BepInDependency` : 0.41.1, comme le manifest).
- Après relecture : `RelaisProtege` reste toujours actif, sans réglage (le jeu d'origine se bloque sans lui) ; la ligne `Patch OK : Neo.Relais …` le dit. `LiensChemin.Erreur` ouvre sa fenêtre de 5 min à la première erreur (elle partait de 0 : la première erreur survenue après 5 min de jeu vidait aussitôt le compteur).
- À observer : Bricktrons inactifs relancés de moins en moins souvent s'ils échouent, puis au travail ; `Patch OK : ordre de construction (dernier accès, continuité sur le bloc retenu)` et rapport `[Ordre]` ; chantier vidé de ses plans qui garde ses ouvriers ; dégagement des Bricktrons coincés ; plus d'avertissement HarmonyX (`GoalIsRejected`, `CheckSnapToFloor`, `NatureRegistry`) ; journal de portage toujours présent ; moins de gels pendant une grosse construction.

## Perf 0.9.1 — surveillance de la réserve Lua et travail après GC seulement

- `Allocate(int[])` (tableaux Lua) est aussi surveillé (`AllocateArrayPrefix`, sans tableau d'arguments) ; la réserve est doublée jusqu'à couvrir le besoin (`VerifierReserve`). Une erreur est journalisée : avant, un `catch` vide coupait la surveillance sans rien dire.
- Le nettoyage de démarrage est de nouveau sauté à chaque chargement de partie (prefix sur `GameLoader.LoadNewGameFromGameParams`), et plus seulement au premier.
- Le relevé « Marge libre » et le nettoyage des références faibles ne tournent qu'après un GC naturel (`GC.CollectionCount(0)` a changé) et quand le délai est écoulé ; le nettoyage est chronométré et journalisé s'il retire des références ou dépasse 20 ms. Miniature de sauvegarde : `RenderTexture` temporaire toujours libérée et `RenderTexture.active` restaurée, même sur exception.
- À observer : `Patch OK` d'`Allocate(int[])` et de `LoadNewGameFromGameParams` ; nettoyage de démarrage sauté au 2e chargement ; lignes « Marge libre » seulement après un GC ; durées du nettoyage des références faibles.

## Diag 0.14.1 — touches réglables et mesures plus légères

- Touches dans une section `[Touches]` : panneau F10, recensement F11, comptage par type F8, nettoyage Lua **sans touche par défaut** (c'était F12 seule, trop proche du rapport Ctrl+F12). Les anciennes clés `[Diagnostic] TouchePanneau` / `ToucheRecensement` (seules réglables avant) sont reprises une fois : lues dans les entrées orphelines du `ConfigFile` (`OrphanedEntries`, par réflexion), reportées dans `[Touches]` si elles différaient de F10/F11 et que la nouvelle clé est au défaut, puis retirées du fichier (ligne `Touches : ancien réglage repris`).
- Nouveau réglage `[Diagnostic] DetailConstructionMenus` (false) : la cinquantaine de patchs de mesure des menus (fonctions chaudes, Instantiate) n'est posée que s'il est vrai ; `HotFinalizer` sort tout de suite hors d'un menu.
- Moins d'allocations : `object __0` au lieu de `object[] __args` (signaux, temps Lua), textes du panneau refaits toutes les 0,5 s, `useGUILayout = false`. Doublon `LuaMenuComponent|Load` retiré. Les types imbriqués du chargement qui ne sont pas des énumérateurs sont sautés (avertissement HarmonyX sur `<StartLua>c__AnonStorey10` corrigé).
- Erreurs Lua : le jeu avale les `InterpreterException` de MoonSharp ; `LuaErreurs` les journalise (message, emplacement, pile Lua), de même que celles reçues par `LuaExceptionCatcher`, avec un plafond. Une exception levée par un menu est journalisée par le finaliseur de `MenuTiming`.
- Suivi `[Panneaux]` (300 lignes au plus) : chemin d'ouverture des panneaux Structures / Blocs, du bouton Lua (`lua_structuresPanelButtonPressed`, `lua_bricksPanelButtonPressed`) à `InputModeController.Update` / `StructuresModeButtonPressed` / `BricksModeButtonPressed` / `SetCurrentMode`, `UNetGroupe.CallCmdCreate` / `CmdCreate`, `UISelectable.OnStartClient` (sélection à l'apparition, créateur = joueur local ou non, sélectionnable) et `UIGameSelector.AddToSelection` / `Select` : ligne `Panneaux Structures/Blocs : 11 point(s) de suivi.` C'est lui qui a trouvé le blocage corrigé dans l'IA 0.41.1.
- Après relecture : le suivi `[Panneaux]` regardait `InputModeController.Update` à chaque image et allouait (deux lectures par champ) ; il n'est plus posé que si le nouveau réglage `[Diagnostic] SuiviPanneauxConstruction` est vrai (false par défaut, jeu d'origine : sans objet ; `RelaisProtege` de l'IA a corrigé le blocage), et chaque champ est lu une fois par image. `LuaErreurs` teste son plafond de 60 avant de construire la moindre chaîne. Ligne de journal : `Panneaux Structures/Blocs : suivi désactivé (SuiviPanneauxConstruction).`
- Non modifié : la description de la touche du rapport (`mods/Commun/Rapport.cs`) mentionne encore « Éviter F12 seule (nettoyage Lua du mod Diag) », devenu inutile mais sans danger.
- À observer : F10, F11, F8 fonctionnent ; une touche changée en 0.14.0 est conservée et l'ancienne clé disparaît du .cfg ; F12 seule ne fait rien ; Ctrl+F12 crée le rapport ; lignes `[Menu]` sans détail ; plus d'avertissement HarmonyX sur `AnonStorey`.

## AI 0.41.0 / Logistique 0.1.0 / Magique 0.1.0 — l'IA découpée en trois plugins

- Demande de l'utilisateur : séparer le contenu ajouté de l'IA. **IA** (`fr.ben.castlestoryrework.ai`) garde l'IA des Bricktrons, les outils communs et le moteur des fichiers du jeu en mémoire ; seule, elle laisse le contenu du jeu d'origine (ni échelle, ni brouette, ni cristal bleu). **Logistique** (`fr.ben.castlestoryrework.logistique`) : échelles, demi-échelles, brouette et son abri. **Magique** (`fr.ben.castlestoryrework.magique`) : cristal bleu (filons, ennemis violets, tri des carrières et tunnels, bouton des palettes, icônes), fournaise magique, cristal purifié, portails, palettes lumineuses, capacités. Les deux nouveaux dépendent de l'IA (`BepInDependency`, dépendance Thunderstore `KiwiSavage-CastleStoryRework_AI-0.41.0`) ; l'IA ne les référence pas. Aucun code en double, identifiants `Csr…` et réseau inchangés (les sauvegardes et parties en réseau restent compatibles si les trois plugins sont installés).
- Points d'extension ajoutés dans l'IA : `LiensChemin` (sources de liens de chemin `SourceLiens` : échelles, ordre 20 ; portails, ordre 10), `Icones.Enregistrer/Get`, `Portage.MainsVides` / `AjouterObjetTenu`, `Minage.Bruts`, `Fabrique` (outils de clonage, `BoisRepris`, `PreparerBois`, `Tick`), `Superpositions.Enregistrer(assemblage, mod, ordre)` et `Superpositions.Sauter`, `Migration.Reprendre`.
- Fichiers du jeu en mémoire : un `remplacements.txt` par plugin (IA 14 blocs, Logistique 8, Magique 18), appliqués dans l'ordre IA → Logistique → Magique, tout ou rien par plugin et par fichier (journal `Patch Lua OK [mod] …` / `Patch Lua ÉCHEC [mod] …`). Nouvelles directives `@DEJA <texte>` (bloc sauté si le texte est déjà là : copie du jeu patchée à l'ancienne) et `@TOUS` (remplace toutes les occurrences). Le plan AbriBrouettes et les deux infobulles « garder le cristal bleu » suivent leur plugin. Le réglage IA « Fichiers du jeu (en memoire) / Actives » vaut pour les trois. `outils\Generer-Superpositions.py` ne génère plus : il vérifie les quatre combinaisons (IA, IA+Logistique, IA+Magique, les trois), la stabilité, et compare le résultat des trois avec `work/` (identique ; les deux `language.csv` ont les mêmes lignes dans un autre ordre).
- Réglages : les sections [Echelle] (Activer, CasesTraversables, VitesseEscalade) et [Cristaux] (CristauxBleus, PortailCristauxPurifies, PortailBlocsDePierre, CristauxParPurification, NiveauEnnemiCristal, Lueur, Profondeur, Seuil) quittent l'IA. Au premier lancement de Logistique / Magique, les valeurs différentes du défaut sont reprises une fois de `fr.ben.castlestoryrework.ai.cfg` (lignes `Migration : réglage repris de l'IA : [S] K = v`, marqueur `[Migration] ReglagesReprisDepuisIA`).
- Changements de comportement voulus : `Brouette.Tick` et les ticks magiques ne dépendent plus de [Echelle] Activer (ils tournaient avant dans `EchelleChemin.Update`) ; le cristal purifié tenu en main est vérifié toutes les secondes (`PortagePurifie.Tick`) au lieu d'à chaque portage.
- Publication : paquets `CastleStoryRework_Logistique` et `CastleStoryRework_Magique` (manifest, README, CHANGELOG, icônes), `Construire-Paquets.ps1 -Mod Logistique,Magique` (compile l'IA d'abord, vérifie la dépendance à la version de l'IA), tags `logistique-v…` / `magique-v…` dans le workflow, modèles de tickets. Icône de l'IA : un engrenage (l'échelle passe à Logistique).
- Correctifs de relecture (même version) :
  - `Logistique` et `Magique` exigent l'IA **0.41.0 minimum** (`BepInDependency(…, "0.41.0")`) : une IA 0.40.x contient encore ce contenu, d'où des identifiants `Csr` en double.
  - Les recherches de composants entre plugins (brouette ↔ palette de cristaux) passent par `Fabrique.TypeEntrePlugins(nomComplet)` (type résolu une fois par `AccessTools.TypeByName`, mis en cache, null si le plugin manque) et `GetComponent(Type)` ; `Fabrique.AParentAvecComposant` prend un `Type`.
  - IA mise à jour seule : au `Start()` (Chainloader terminé), avertissement si `fr.ben.castlestoryrework.logistique` ou `.magique` manque (« les échelles et brouettes / les cristaux, la fournaise magique et les portails des sauvegardes ne seront pas chargés »). Même phrase dans le README et le CHANGELOG de publication de l'IA, avec la note sur les anciennes sections `[Echelle]` et `[Cristaux]` restées sans effet dans `….ai.cfg`.
  - `Superpositions.Enregistrer(asm, mod, ordre, journal)` : les lignes `Patch Lua OK/ÉCHEC [mod]`, `fichier ajouté en mémoire` et `plan installé` sont écrites dans la source de journal du plugin concerné.
  - Échelle : le matériau bois commun `Fabrique.Bois` est réutilisé à chaque reconstruction au lieu d'en recréer un.
  - `PortagePurifie` : le plafond de 600 essais ne compte que les essais où la fabrique `RawResources` existe (plus d'abandon pendant le menu).
  - Magique, `PieMenu_Menus.txt` bloc 1 (`@TOUS`, « Hole » retiré) : `@DEJA Button: ExclusionBlueCrystal` (texte absent de l'original, ajouté par le bloc 2 du même plugin) ; résultat identique, vérifié par `Generer-Superpositions.py`.
  - À observer en plus : avec l'IA seule, deux lignes `[Warning:Castle Story Rework - IA] Plugin Logistique absent…` / `Plugin Magique absent…` ; avec les trois, aucune ; les lignes `Patch Lua … [Logistique]` portent la source `Castle Story Rework - Logistique` (idem Magique).
- À tester : IA seule (aucun menu d'échelle, de brouette ni de cristal, aucune erreur `Patch Lua ÉCHEC`) ; IA + Logistique ; IA + Magique ; les trois ; la sauvegarde de test avec brouette, échelles, fournaise et cristal purifié (chargement, montée aux échelles, brouette poussée et vidée, fournaise, portail) ; lignes `Migration` au premier lancement seulement.

## AI 0.40.1 — « Fichiers du jeu (en memoire) / Actives = false » ne publie plus rien pour les Lua modifiés

- Test E1-visuel du 2026-12-12, avec Actives = false : plantage (`mono_gc_out_of_memory` dans une coroutine de menu Lua, juste après `sandbox/ui.lua:67`, probablement pendant la construction du `GameMenu.lua` d'origine). Le lien n'est pas prouvé, mais le C# publiait encore dans le Lua des éléments qui n'ont de sens qu'avec les blocs modifiés.
- Avec Actives = false, sont maintenant sautés (une ligne `[…] non publié(e) : Fichiers du jeu (en memoire) / Actives = false` par élément) : la recette n° 100 et la ressource n° 100 de la fournaise magique dans le Lua (patch de `LuaCrafting.Register` non posé : ni `Recipe/Resource.CsrCristalPurifie`, ni `CsrRecipeCristal`, `CsrResourceCristal`, `CsrOperableType`). Le mappage C# de `MapLua` (tables `_luaRecipeToRecipeInfo`, `_recipeInfoToLuaRecipe`, `_luaResourceToResource`, `_adjectiveToLuaResource`) reste fait comme en 0.40.0 : `LuaCrafting.ToLuaResource` / `ToLuaRecipe` lisent par indexeur, et une sauvegarde avec du cristal purifié en stock ou la recette 100 en file lèverait sinon `KeyNotFoundException` à chaque `GetContent` ; le patch de `Project.RegisterClass` (`CsrSpeedLabel`, `CsrLadderIcon`, `CsrIcon`, `Project.CsrSummary`) ; la commande `Event_CsrBrouette_Deplacer` ; les commandes `Event_Stockpile_Exclude_BlueCrystal` / `_PurifiedBlueCrystal`. La copie du plan de l'abri était déjà sautée.
- Gardés : les structures et objets créés à l'exécution (échelle et demi-échelle, portail, fournaise magique, abri et brouette, objet « cristal purifié », son représentant, la recette C# et son mappage C#). Ils ne sont dans aucun menu sans `Meta_Structure` modifié, mais une sauvegarde qui en contient doit se charger : `GameObjectSerializer.CreateGameObjects` désérialise tous les objets d'un bloc, une clé de fabrique inconnue ferait perdre toute la sauvegarde. Ctrl + clic sur une brouette (déplacement) reste disponible. Avec Actives = true, rien ne change.
- Description du réglage mise à jour (redémarrage nécessaire).
- À tester : avec Actives = false, les lignes « non publié(e) » dans `LogOutput.log` (4), plus de ligne `Patch OK : noms de chantiers` ni `Patch OK : fournaise magique` ; le menu principal et une partie se chargent sans plantage ; avec Actives = true, tout comme en 0.40.0 (fournaise magique, liste des tâches, vitesse, menus des palettes et de la brouette).

## AI 0.40.0 / Perf 0.9.0 / Diag 0.14.0 — suivi : en-tête du journal et rapport de bug

- Code commun `mods/Commun/Rapport.cs`, compilé dans les trois plugins. Au démarrage, chaque plugin écrit une ligne `=== Castle Story Rework - <mod> <version> | jeu v1.8.8 | BepInEx 5.4.x | DLL : … ===` ; avertissement si une DLL `CastleStoryRework.*.dll` est installée en double dans `BepInEx\plugins` (installation à la main + gestionnaire de mods) ou si le jeu n'est pas en v1.8.8.
- Rapport de bug : **Ctrl+F12** (réglage « Rapport de bug / Touche », présent seulement dans le premier mod CSR chargé — l'IA si elle est installée, sinon Diag, sinon Perf ; marqueur dans l'AppDomain) crée `BepInEx\rapports\<date>\` avec `rapport.txt` (versions du jeu, de BepInEx et d'Unity, plugins chargés, DLL CSR, réglages différents des valeurs par défaut, scène, vitesse, système) et des copies de `LogOutput.log`, `LogOutput.log.1`, `CastleStoryRework_freezes.csv`, `output_log.txt` et des `.cfg` CSR, puis ouvre le dossier. Message à l'écran pendant 8 s.
- Diag : le nettoyage de la réserve Lua ne se déclenche plus qu'avec **F12 seule** (Ctrl+F12 = rapport).
- Paquets de publication `mods/<Mod>/publication/` (manifest Thunderstore, README anglais/français, CHANGELOG pour les joueurs, icône 256×256 générée par `outils\Generer-Icones.py`), checklist de sortie `docs/PUBLICATION.md`.
- À tester : Ctrl+F12 en partie (dossier créé et complet, explorateur ouvert), F12 seule toujours active dans Diag, ligne d'en-tête des trois plugins dans `LogOutput.log`.

## AI 0.39.0 — fichiers du jeu modifiés en mémoire (préparation de la publication)

- Le mod n'a plus besoin de `patches\Appliquer-Patchs.ps1` ni des scripts `patches\*.py` : les modifications des Lua, du Livre et des langues (38 blocs dans 12 fichiers : budgets de chemins ×4, liste des tâches, nouveau chantier, vitesse, échelle, cristal bleu, fournaise, brouette…) sont appliquées **en mémoire** au chargement (`Superpositions.cs`). Les fichiers du disque ne sont pas touchés : c'est la condition pour être installé par un gestionnaire de mods (Thunderstore, r2modman, Gale).
- Les blocs sont incorporés à la DLL (ressource `Superpositions/remplacements.txt`), générés par `outils\Generer-Superpositions.py` à partir de la différence `original/` → `work/`. Application tout ou rien par fichier ; une copie déjà patchée sur le disque est reconnue (« déjà appliqué »). Journal : `Patch Lua OK : <fichier> (n/m bloc(s))` ou `Patch Lua ÉCHEC : …`.
- Accroches : `BrixScriptLoader.LoadFile` (tous les Lua), `Livre.Lire` (transpiler sur `File.ReadAllText`), `Asset_Language.Disk_ReadCSV`, `UIGameObserver.lua_GetFilenamesAtPath` (les deux infobulles « garder le cristal bleu » sont ajoutées en mémoire). Le plan AbriBrouettes est copié une seule fois dans `Info\Blueprints` si son dossier est absent (seul fichier écrit dans le jeu : le jeu liste les plans sur le disque ; il reste si on désinstalle le mod).
- Les 3 octets modifiés dans `Assembly-CSharp-firstpass.dll` sont remplacés par des transpilers Harmony : attente de `KnowledgeUpdater.CreateTree` (réglage Reactivite / AttenteMaxTicks = 45, jeu d'origine 200, appliqué aussi quand le recalcul réactif est désactivé) et sélecteur de `Project.Initialize` (Reactivite / SelecteurParEchantillon = activé : SampleSelector avec accès). Fonctionne avec une DLL d'origine ou déjà patchée ; réglages à 0 / désactivé = comportement d'origine dans les deux cas. Avertissement dans le journal si un transpiler ne trouve rien à remplacer.
- Nouveau réglage « Fichiers du jeu (en memoire) / Actives » (activé) pour tout couper.
- À tester : sur une copie **non patchée** du jeu, la liste des tâches, le bouton vitesse ×4, l'échelle dans le menu, le bouton cristal bleu et ses infobulles, l'abri à brouettes, les textes français.

## AI 0.38.22 — après la brouette, pas de chevalier ni de retour en arrière

- Vu en jeu : après avoir posé la brouette, l'ouvrier repartait avec un bruit de Bricktron en armure, et depuis l'endroit où la brouette était au départ. Le changement de contrôleur d'animation (poussée à deux mains, puis retour au contrôleur du jeu) remet tous ses paramètres à zéro (dont la classe du Bricktron : pas de chevalier) : paramètres, pose du modèle et position sont maintenant recopiés à chaque changement, et un déplacement causé par le changement est journalisé et annulé.
- Suivi : position de l'ouvrier 0,1 s, 1 s et 4 s après la pose (distance à la nouvelle place et au départ de la brouette).
- Journal 0.38.21 : vidage des brouettes actif (« Mombo va vider une brouette chargée »).

## AI 0.38.21 — plus de Bricktron qui glisse figé

- Vu en jeu : le Bricktron qui venait de déplacer une brouette se déplaçait sans bouger les jambes. Le geste « pose » (clip joué par-dessus l'animateur) n'était arrêté que tant que la brouette avait un ouvrier ; lâchée juste après (pose à sa nouvelle place, et déjà avant : rangement à l'abri en passant), le geste restait actif et figeait le Bricktron. Tous les gestes sont maintenant détruits à leur terme, indépendamment de la brouette.
- Vidage : la méthode du jeu est Take(GameObject, bool) ; elle est maintenant reconnue (0.38.20 cherchait Take(GameObject) seule).
- Journal 0.38.20 : bouton « Déplacer » du menu en roue, clic de placement et déplacement par un ouvrier fonctionnent (Queequeg a pris et posé la brouette à 18 m).

## AI 0.38.20 — déplacement par clic, brouettes vidées

- Journal 0.38.19 : le clic gauche ne posait pas la brouette (la souris était vue « sur l'interface » : test retiré ; un clic sans sol est maintenant journalisé). Le bouton « Déplacer » du menu en roue n'avait pas de commande : l'enregistrement s'arrêtait au bout de 600 images, avant la fin du chargement ; il est retenté chaque seconde jusqu'à réussir.
- Cause des brouettes laissées pleines : Transaction.Take(GameObject) introuvable (avertissement répété dans le journal), le vidage ne partait jamais. La méthode est cherchée parmi toutes les surcharges (statique ou non), une seule fois, signatures journalisées.

## AI 0.38.19 — déplacer une brouette sur demande

- Demande du 6/12 : pouvoir demander de déplacer une brouette. Menu en roue de la brouette → « Déplacer » (en haut), ou Ctrl + clic gauche sur la brouette ; une brouette fantôme verte suit la souris, clic gauche pour choisir la place, clic droit ou Échap pour annuler.
- Un ouvrier (de préférence sans travail et les mains vides, sinon le plus proche) reçoit un ordre de marche du jeu jusqu'à la brouette, la prend, la pousse jusqu'à la place choisie et l'y pose ; c'est sa nouvelle place (le retour automatique l'y ramène). Il reprend ensuite le travail qu'il avait.
- Patch patches/brouette_deplacer.py : bouton BrouetteDeplacer (icône « aller à »), textes français et anglais.
- Hôte seulement en multijoueur.

## AI 0.38.18 — cristal purifié porté en main

- Demande du 6/12 : le cristal purifié est porté en main comme un lingot, mais en forme de cristal. Trois objets tenus HeldCsrPurifie1/2/3 sont copiés de HeldIron1/2/3 (1, 2 ou 3 lingots) ; chaque lingot y est remplacé par le cristal de la fournaise magique (même place, même taille). Le sac n'est plus utilisé pour cette ressource.

## AI 0.38.17 — le cristal purifié sort de la fournaise

- Cause trouvée : un ouvrier ne vide une station que des objets dont le modèle est le « représentant » de leur ressource (Description.RepresentativeOf). Le jeu associe le cristal purifié à BuildResources.PurifiedBrimstone, pas à l'objet que fabrique la fournaise magique : les cristaux finis n'étaient jamais à ramasser, donc jamais sur les palettes. Le représentant pointe maintenant sur RawResources.CsrCristalPurifie (0.38.16 cherchait le type Description sous le mauvais nom ; corrigé en 0.38.17).
- Essai en jeu 0.38.15 : suivi du menu en roue actif, détection d'escalier par l'objet sous les pieds (plus de faux escalier sur pente ou blocs en vrac), prise / pose de brouette avec gestes, poussée à deux mains (32 animations), vitesse en poussant 3,2 m/s contre 3,4 m/s à pied.

## AI 0.38.15 — escaliers détectés par l'objet sous les pieds

- Essai en jeu : « Pog laisse sa brouette au pied de l'escalier » juste après l'avoir prise, au milieu de blocs d'escalier en vrac posés au sol (la pente du terrain lissé suffisait aussi). Il faut maintenant marcher sur une pièce posée dont le nom contient « Stair » ou « Ramp » (rayon vers le bas sous ses pieds), avec 0,15 de dénivelé depuis le dernier palier. Journal des dénivelés sans escalier (objets sous les pieds) pour régler.
- Vu en jeu : la caisse de cristal bleu est remplie (cristaux visibles en haut), le survol d'une brouette affiche son contenu, son cercle de sélection reste.
- Suivi du menu en roue : la classe Menu est cherchée parmi tous les types chargés (méthodes statiques comprises).

## AI 0.38.14 — essais en jeu (6/12, après-midi)

- Vu en jeu (0.38.13) : la caisse bleue s'affiche bien sur les étagères de palettes (« cristaux posés dans la caisse Crate_CsrBleu ») mais les cristaux étaient au fond, à peine visibles : tas placé en haut de la caisse, cristaux plus gros.
- Fournaise magique, vu en jeu : « Requis : soufre 0/3, cristal bleu 36/4, Terminé 2 », « x 0/1 » ouvrier : la fabrication attend un ouvrier affecté et 3 soufres par fournée (chaleur), comme la fournaise du jeu ; les 2 cristaux purifiés finis restent dans la fournaise jusqu'à ce qu'un ouvrier les emporte.
- Suivi du menu en roue : la classe Menu est cherchée dans tous les assemblages (introuvable via celui de Labor).

## AI 0.38.13 — cristaux sur palette : équipement et diagnostic

- Retour du 6/12 : toujours pas de caisse autour du cristal bleu. Journal : la caisse est ajoutée aux palettes (27 + nouvelles), mais PaletteCristaux n'a jamais rien montré (aucune ligne « cristal stocké », « cristaux posés »). Il n'était posé que si l'affichage (RecepteurDisplay) et le contenant (Recepteur) sont sur le même objet ; il l'est maintenant sur le contenant, même parent de l'affichage ; la caisse et la bâche sont cherchées dans les enfants. Journal : nombre d'affichages équipés, contenu et capacité d'une palette à cristal, erreurs (n'étaient pas affichées).
- Fournaise magique : 2 cristaux purifiés fabriqués (restés dans la fournaise), file de 7, aucun opérateur affecté à ce moment.

## AI 0.38.12 — brouette laissée avant l'escalier, suivi du menu en roue

- Retour du 6/12 : la brouette laissée « au pied de l'escalier » rentrait dans les marches. Elle est maintenant posée 2,5 en arrière sur le chemin déjà parcouru (points mémorisés tous les 0,3 sur le palier), dans l'axe de la marche.
- Menu de la brouette : le journal 0.38.11 montre que le jeu reconnaît bien la brouette (« Brouette » → oui, sélectionnable). On suit maintenant chaque test du menu en roue (Menu.Test : Sel / Hover / If) qui concerne la brouette, la palette, « ActorIsMine » ou les commandes de stock, pour voir quelle condition échoue.

## AI 0.38.11 — pas d'escalier avec une brouette

- Retour du 6/12 : un Bricktron qui pousse et commence à monter ou descendre (plus de 0,35 de dénivelé depuis le dernier palier, hors animation d'escalade) laisse la brouette au dernier palier, au pied de l'escalier ou de la rampe ; s'il la ramenait au stockage, il la vide là et les ouvriers montent le tas. Une marche de terrain (ClimbUp / ClimbDown) reste permise. Les échelles l'étaient déjà (0.35).

## AI 0.38.10 — roue au sol en poussant

- Retour du 6/12 : la roue ne touchait pas le sol pendant la poussée : l'inclinaison (-10°) se faisait autour du centre de la brouette et dans le mauvais sens (roue levée, poignées basses). La brouette bascule maintenant de +12° autour du point de contact de sa roue, posé au sol à 1,9 devant les pieds du Bricktron : roue au sol, pieds relevés, bouts des poignées vers 0,8 de haut à portée de ses mains.

## AI 0.38.9 — les brouettes sont vidées

- Retour du 6/12 : les Bricktrons laissaient les brouettes pleines. Une brouette chargée qui est pleine, ou qui ne reçoit plus rien depuis 20 s, est ramenée au stockage dès que son ouvrier est libre à côté (moins de 3,5 m) ; sinon par n'importe quel ouvrier libre qui passe à côté (moins de 3 m). Mécanisme : l'ouvrier prend un objet de la brouette (Transaction.Take) ; le jeu l'envoie le ranger, et la brouette marquée « à vider » est poussée jusqu'au stockage et vidée à côté (Recepteur.DropAll), les ouvriers rangent le tas.
- Une brouette libérée (2 min sans usage, ouvrier parti) n'est plus renversée sur place : elle attend qu'on la vide ; elle n'est renversée sur place qu'après 5 min sans personne.

## AI 0.38.8 — diagnostic du menu en roue

- Journal 0.38.7 : la sélection d'objets ne passe pas par projects.CurrentSelected (seuls les chantiers). Le menu en roue teste les objets sélectionnés par Oracle.TrouverTag (composants PieMenuable). Au chargement, journal pour 2 brouettes et une palette : composants PieMenuable (et leur étiquette), réponses de TrouverTag pour « Brouette », « Palette », « Selectionnable ».

## AI 0.38.7 — diagnostic de sélection élargi

- Journal 0.38.6 : aucune ligne « brouette sélectionnée ». On journalise maintenant toute sélection (UIGameObserver.projects.CurrentSelected, 30 premières) et le survol d'une brouette, pour voir si la brouette est sélectionnable.

## AI 0.38.6 — menu de la brouette : étiquette partout + diagnostic

- Retour du 6/12 : le menu contextuel ne s'ouvre pas sur la brouette. L'étiquette « Brouette » est posée sur tous les UISelectable de l'objet (modèle et brouettes déjà en jeu, pas seulement la racine du modèle). Journal à la sélection d'une brouette : étiquettes trouvées (avant changement), CheckTag(« Brouette ») / CheckTag(« Palette »), rattachement à la colonie.

## AI 0.38.5 — brouettes : qui va les chercher

- Journal du 6/12 : « jamais venu la chercher » pour des brouettes à 1–2 m (Moshi, Pog) : ils portaient des matériaux de construction (planches, blocs) et partaient bâtir. Un ouvrier ne va chercher une brouette que s'il ne porte que des récoltes (pierres, fer brut, soufre, cristal, rondins, plantes, argile, bâtons) ; et s'il s'éloigne de plus de 5 m de la brouette qu'il devait chercher, elle est libérée tout de suite.
- Ancien abri tout fait : retrait de l'agrandissement du volume (0.37.2) : la statue d'origine occupe déjà 15 cases (et non 1), recopiées en 35 avec leurs drapeaux, ce qui bloquait les abords. Il redevient tel qu'avant ; l'abri se fait maintenant en blocs (0.38.0).

## AI 0.38.4 — survol de la brouette

- Retour du 6/12 : le cercle jaune du survol disparaissait aussitôt : l'affichage du contenu cachait toutes les pièces de la brouette qui n'étaient pas les siennes, y compris le cercle de survol / sélection. On ne cache plus que les tas de l'affichage de palette (PaletteBleue.DisplayTargets) et les objets stockés.
- La boîte de survol de la brouette fait 0,9 de haut (celle de la palette n'était qu'un plateau au ras du sol).

## AI 0.38.3 — menu contextuel de la brouette

- Demande du 6/12 : clic droit maintenu sur une brouette sélectionnée → menu « Brouette » : n'accepter rien (laisser vide), tout accepter, n'accepter que … (même liste que les palettes, cristal bleu et purifié compris ; pas de conversion des pierres). La brouette a sa propre étiquette de menu (UISelectable.PieMenuTag = « Brouette ») et son menu MENU BrouetteAnywhere (patches/brouette_menu.py, Info/Livre/PieMenu_Menus.txt). Le choix est respecté : un ouvrier ne range dans une brouette que ce qu'elle accepte, et ne va pas chercher une brouette qui n'accepte rien.
- Les brouettes créées par un abri n'étaient rattachées à aucune colonie (mauvais composant) : elles le sont maintenant (AffiliationComponent.faction), nécessaire pour ouvrir le menu.

## AI 0.38.2 — rien sur le dos en poussant

- Retour du 6/12 : le Bricktron qui poussait pouvait garder son chargement (sac) sur le dos. Pendant la poussée, l'objet tenu (Recepteur.CarryType) est vide : ni sac ni bloc sur lui, il pousse à deux mains, sa charge est montrée dans la caisse. Au départ, ce qu'il porte est rangé dans la brouette (0.36.3) ; en la ramenant pleine, l'objet qui l'envoie au stockage reste compté comme porté (sinon il n'irait pas) mais n'est plus visible sur lui.

## AI 0.38.1 — pousser la brouette à deux mains

- Demande du 6/12 : pendant qu'il pousse (aller, retour au stockage, retour à sa place), le contrôleur d'animation du Bricktron est remplacé par une copie (AnimatorOverrideController) où marche, course, attente et demi-tours (y compris les versions « une main », « sac », « dos ») deviennent celles du portage à deux mains, bras tendus devant lui ; rendu à la pose de la brouette. Les poignées sont un peu plus levées (inclinaison 10°). Journal « poussée à deux mains : n animation(s) remplacée(s) ».

## AI 0.38.0 — abri à brouettes en blocs, brouette à construire

- Demande du 6/12 (option 2, « le modèle doit toujours être le même ») : l'abri n'est plus une structure toute faite mais un plan de construction du jeu, Info/Blueprints/AbriBrouettes (patches/abri_blueprint.py) : 3 stalles de 2×2 cases (taille d'une palette) séparées par des rangées de poteaux de bois (3 de haut), toit de planches posé sur les poteaux, et une brouette dans chaque stalle. Les ouvriers le construisent bloc par bloc avec les matériaux de base ; les poteaux sont de vrais blocs (on ne traverse plus). À charger depuis « Charger un plan ».
- Nouvelle structure « Brouette » (Blueprints.CsrBrouette, copie du plan de la palette : 2×2, traversable) : 3 planches + 1 rondin ; elle remplace l'abri tout fait dans le menu Structures (patches/brouette2_lua.py). Sa place est l'endroit où elle a été construite : une brouette libre y est ramenée par un ouvrier qui passe. L'ancien abri reste fonctionnel dans les parties existantes.
- Exporter-MAJ inclut Info\Blueprints (et ignore les dossiers absents).

## AI 0.37.3 — pas de minage les mains prises

- Retour du 6/12 : en lançant un tunnel, des Bricktrons qui portaient déjà quelque chose allaient miner et ne ramassaient jamais ce qu'ils minaient. Le jeu (DigGoal.IsMatchFor) n'écarte que les mains pleines (deux mains) ou un sac de 20 ; il ne compte pas le cristal bleu, ni rien d'autre que le minerai brut. Postfix (Minage.cs) : un Bricktron ne prend un chantier de minage que les mains vides, ou avec un sac de minerai brut (pierres, fer brut, soufre, cristal bleu) qui a encore de la place ; sinon il range d'abord. Journal « [Minage] … ne va pas miner : il porte … » (8 premiers cas, avec le contenu).

## AI 0.37.2 — l'abri ne se traverse plus

- Retour du 6/12 : les Bricktrons traversaient l'abri (copie de la statue : une seule case occupée, alors que l'appentis s'étendait sur 4 cases × 3 rangées).
- L'abri occupe maintenant aussi la rangée de derrière sur toute sa largeur (VolumeDataComponent.AddVPropertiesAt, mêmes propriétés que sa case, sur le plan et sur l'objet) ; tout ce qui est solide y est placé : mur du fond, poteaux, muret gauche, râtelier et établi. Le devant des 3 places reste libre (accès aux brouettes) ; le toit, en porte-à-faux sur des jambes de force, passe au-dessus des têtes ; plus de poteaux ni de muret dans les places.
- Journal : « abri … : volume … → n case(s) » à la création, « abri posé : n case(s) occupée(s) » en jeu. Les abris déjà construits prennent le nouveau volume au prochain chargement.

## AI 0.37.1 — caisse de cristal allumée par le plugin, plus de carré bleu

- Capture du 6/12 (0.36.10) : cristaux toujours à plat sur un carré bleu. Journal : la caisse bleue était bien ajoutée aux 106 palettes, mais les conditions du jeu ne l'allumaient jamais (aucun « cristaux posés dans la caisse »). Les copies de la caisse ne sont plus confiées au jeu : PaletteCristaux allume la caisse (cristal bleu, ou purifié s'il domine) dès qu'il y a du cristal, l'éteint à vide, y pose les cristaux et masque la bâche « par défaut » de la palette (RecepteurDisplay.defaultDummy).
- Le quad du halo (carré bleu plein : le shader additif du jeu ignore la transparence) est supprimé, y compris sur les palettes déjà équipées ; seule la lumière bleue reste.

## AI 0.37.0 — brouettes : multijoueur, retour à l'abri, retrait avec l'abri

- Multijoueur : la position des brouettes qui bougent est envoyée par l'hôte 6 fois par seconde (message réseau du plugin n° 9431, BrouetteNet.cs) ; chez l'invité la brouette glisse vers cette position, sa roue tourne et le bruit de roue est joué. Les brouettes ne sont plus créées ni pilotées chez l'invité (hôte seul).
- Retour à l'abri : une brouette libre et vide, laissée à plus de 4 m d'une place libre de son abri depuis 1 min, est poussée jusqu'à l'abri par un ouvrier qui passe à côté (moins de 2,5 m), les mains vides, en marchant vers l'abri ; s'il s'arrête, agit ou ramasse quelque chose, il la laisse là.
- Abri démoli : ses brouettes déposent leur contenu à côté puis sont retirées 3 s plus tard (journal « abri démoli : n brouette(s) retirée(s) »).

## AI 0.36.10 — tour de contrôle des ajouts

- Relecture de tous les ajouts (échelles, cristaux, fournaise magique, portails, capacités, palettes, brouettes, portage) contre le journal du 6/12 : tous les patchs s'appliquent (« Patch OK »), portails utilisés (4 passages), échelles et demi-échelles créées, capacités appliquées (10 modèles).
- Corrigé : une brouette libre restée chargée (partie rechargée, ouvrier parti) gardait ses ressources hors du stock de la colonie ; après 3 min sans usage, son contenu est déposé à côté pour être rangé.
- Limites connues : multijoueur (la brouette poussée n'est déplacée que chez l'hôte) ; une brouette laissée loin ne revient pas seule à l'abri ; démolir un abri ne retire pas ses brouettes ; butin des ennemis violets pas encore observé en jeu.

## AI 0.36.9 — la fournaise magique fabrique enfin

- Retour du 6/12 (« pas de cristal raffiné ») : la recette restait en file avec 10 cristaux bleus et aucun opérateur. Cause : la fournaise magique (copie de la fournaise) n'avait pas de place pour le cristal purifié ; le jeu ne fait travailler un Bricktron que si le produit a sa place (CraftingStation.NeedsWork → Recepteur.HasRoomFor(recette.Creates)). La fournaise magique accepte maintenant 8 cristaux purifiés (modèle + fournaises déjà construites).

## AI 0.36.8 — brouette ramenée seulement si elle est chargée

- Journal du 6/12 : « Bluche ramène sa brouette pleine (2 objets) » : la brouette n'avait pas de place pour la ressource qu'il portait (autre sorte), pas « pleine ». Elle n'est ramenée au stockage que si elle est pleine ou contient au moins 12 objets ; sinon il range ailleurs et elle reste posée.
- Vitesse mesurée (0.36.5) : 2,8 m/s en poussant contre 5,1 m/s pour les ouvriers sans brouette (il marche au lieu de courir).

## AI 0.36.7 — caisse en bois d'origine

- Images de contrôle (BepInEx/csr_debug) : la texture de la caisse du soufre n'est que du bois ; la recoloration de 0.36.1 teintait en bleu les arêtes claires des planches. Retirée : la caisse garde son bois, les cristaux bleus sont posés dedans (0.36.6).
- Menu des palettes : les commandes « n'accepter que cristal bleu / purifié » existent bien au moment où le menu s'en sert (créées par le jeu après le premier contrôle).

## AI 0.36.6 — cristaux dans la caisse

- Retour du 6/12 : la caisse du soufre est vide dans le modèle (matière « Crate » seule) ; ce sont les objets stockés qui la remplissent, et ceux du cristal bleu ne sont pas montrés par le jeu. Donc : la caisse bleue s'affiche tout de suite (RecepteurDisplay.UpdateElements après l'ajout, sans attendre un changement de contenu) et PaletteCristaux pose ses cristaux DANS cette caisse (grille 4×4 à la taille de la caisse, cristaux réduits), halo au même endroit. Sans caisse (palette pas encore traitée), affichage d'avant.

## AI 0.36.5 — menu des palettes (commandes), portage des planches, caisse (diagnostic)

- Journal du 6/12 :
  - les commandes « n'accepter que cristal bleu / purifié » n'existaient pas (le jeu ne les crée que pour les ressources de type 3) : elles sont ajoutées dans Instructions.commendes avec la même fermeture que le jeu ;
  - le sac remplaçait aussi 2–3 planches de construction (Wood_DoublePlank) et les blocs d'escalier en pierre : l'objet tenu est rendu selon la ressource et le nombre (bloc, rondin, 1–3 planches, 1–3 lingots de fer ou de verre) ; résultat gardé 0,5 s par porteur ;
  - caisse du cristal : aucune texture trouvée sous « _MainTex » / « _EmissionMap » ; on cherche maintenant sous une vingtaine de noms et le journal donne le shader et les textures de la matière « Crate ».

## AI 0.36.4 — blocs de pierre portés en main

- Retour du 6/12 : des Bricktrons portaient des blocs de pierre dans un sac. Le jeu choisit l'objet tenu d'après la ressource principale du premier objet porté (pierres, fer brut, cristaux → sac ; bloc de pierre → bloc tenu). Postfix sur Recepteur.CarryType : si le jeu choisit le sac alors que la charge contient un bloc de pierre, le bloc est rendu (Accessories.HeldBrick). Journal « [Portage] » : cas corrigés et premiers cas de sac (objets portés et leur ressource principale).

## AI 0.36.3 — vider ses mains dans la brouette avant de la prendre

- Retour du 6/12 : au moment de prendre la brouette, ce que le Bricktron porte encore est rangé dedans (Transaction.StoreEverything, comme un rangement normal). En la ramenant pleine au stockage, l'objet qui a déclenché le retour reste « porté » pour le jeu (sinon il n'irait pas au stockage) mais il est montré dans la caisse, pas sur le dos (journal « pousse en portant … montrés dans la caisse »).

## AI 0.36.2 — avec une brouette, on marche

- Retour du 6/12 : le Bricktron qui pousse marche au lieu de courir (Locomotion4.CanRun → faux tant qu'il pousse : animation de marche et pas de marche du jeu). Le freinage artificiel à 80 % est retiré.

## AI 0.36.1 — caisse de cristal (texture), retour au stockage, mesure de vitesse

- Journal du 6/12 : l'affichage du soufre est une seule matière « Crate » (cristaux peints dans la texture) → rien n'était recoloré. Copie de la texture où seuls les orangés vifs et lumineux passent au bleu (bleu clair pour le purifié) ; images avant/après dans BepInEx/csr_debug pour vérification.
- Le modèle de palette n'est plus marqué quand il n'a rien reçu (sinon les nouvelles palettes restaient sans caisse bleue).
- Menu des palettes : journal de présence des commandes Exclude_BlueCrystal / Exclude_PurifiedBlueCrystal.
- Brouette : monter / descendre une marche (ClimbUp / ClimbDown) n'est plus une « action » ; en la ramenant au stockage, il ne la lâche qu'après 3 s d'arrêt (avant : 0,8 s, d'où les allers-retours « ramène / pose » sans jamais vider).
- Vitesse : la mesure de 0.36.0 confirme 80 % du pas ; le journal compare maintenant aussi au pas des ouvriers sans brouette.

## AI 0.36.0 — cristal en caisse, menu des palettes, sons et vitesse des brouettes

- Demandes du 6/12.
- Palettes : le cristal bleu (et le purifié) est rangé dans la même caisse que le soufre. Les éléments d'affichage du soufre de la palette (RecepteurDisplay) sont dupliqués pour le cristal bleu / purifié : même caisse, mêmes seuils ; cristaux avec la matière du cristal bleu du jeu (plus claire pour le purifié), lumières et particules passées en bleu. Modèle de palette + palettes déjà posées. Les cristaux à plat de PaletteCristaux sont retirés (le halo reste). Journal « [Palettes] affichage du soufre … » (matières recolorées marquées *).
- Menu des palettes (clic droit maintenu → n'accepter que) : « Cristal bleu » et « Cristal purifié » ajoutés entre le soufre et la plante (patches/palette_menu.py : Info/Livre/PieMenu_Buttons.txt, PieMenu_Menus.txt, langues). Journal « [Palettes] adjectifs : … type … » (le jeu crée la commande pour les adjectifs de type 3).
- Brouettes : bruit de roue (événement Wwise « Catapult_Move » / « Catapult_Stop ») tant qu'elle avance ; sons de prise (Bricktron_PickUp_TwoHanded) et de dépôt / pose (Bricktron_Drop) ; geste aussi quand il pose la brouette.
- Vitesse : journal toutes les 2 min « vitesse en poussant : x m/s au lieu de y m/s (80 %) ».

## AI 0.35.3 — contenu des brouettes dans la caisse

- Capture du 6/12 : un tas énorme posé par-dessus la brouette (affichage de palette prévu pour un plateau d'une case + cristaux et halo de PaletteCristaux). Sur une brouette, ces affichages sont coupés ; chaque objet stocké est montré par une petite copie de son modèle, posée au fond de la caisse (jusqu'à 12, deux couches, mêmes ressources côte à côte).

## AI 0.35.2 — la brouette ne sert qu'à marcher

- Retour du 6/12 : le Bricktron qui pousse pouvait faire d'autres actions avec la brouette. Il la lâche maintenant dès qu'il joue une animation qui n'est pas marche / course / attente / demi-tour (outil, établi, forge, combat, saut…) ou qu'il s'arrête 0,8 s. S'il la lâche en la ramenant, à moins de 8 m du stockage, il la vide d'abord.

## AI 0.35.1 — gestes de la brouette

- Journal du 6/12 : le jeu n'a aucun clip « poser / prendre » (le geste « prise » avait choisi le coup de pioche, « dépôt » rien). On utilise la cueillette : Harvest_Plants_Picking (dépôt), Harvest_Plants_Start (prise de la brouette), Harvest_Plants_End (vidage), recherche par nom exact.

## AI 0.35.0 — brouettes : abri lisible, charge dans la caisse, roue, lenteur, gestes

- Retour du 6/12.
- Abri : vrai appentis à trois places (mur du fond en planches, murets, poteaux, toit en pente) ; la case de l'objet porte un râtelier mural et un établi ; les 3 brouettes se rangent sous le toit, à sa droite, chacune devant une cale.
- Ce que porte le Bricktron qui pousse est montré dans la caisse (plus de ressource sur le dos en poussant).
- La brouette accepte plusieurs ressources à la fois (avant : une seule sorte, d'où « que de la pierre »).
- Roue séparée qui tourne selon la distance parcourue.
- Le Bricktron qui pousse avance à 80 % de son pas ; pas d'échelle avec une brouette (posée au pied).
- Gestes : dépôt dans la brouette, prise de la brouette, vidage au stockage (clips du studio choisis par nom, journal « [Brouette] clips du Bricktron » et « geste … »).

## AI 0.34.0 — brouettes posables

- Demande du 5/12 : la brouette doit être posée près du travail, remplie, et son contenu visible (au survol aussi).
- Une brouette est maintenant un vrai objet du jeu (copie de la palette : contenant, contenu visible, infobulle), hors du stock de la colonie. Chaque abri en fait apparaître 3 à côté de lui ; l'abri n'a plus que son toit, ses poteaux et un établi.
- Cycle : un ouvrier qui rapporte une ressource à plus de 12 m de tout stockage va la ranger dans une brouette libre proche → il la pousse en retournant travailler → il la pose dès qu'il s'arrête pour travailler (ou ramasse la ressource suivante) → il range sa récolte dedans → pleine, il la pousse au stockage, la vide à côté (les ouvriers rangent le tas) et repart avec. Sans usage pendant 2 min, elle est vidée sur place et redevient libre.
- Fin du « ×3 de capacité » de la v0.33 (remplacé par ce cycle).
- Fournaise magique : journal de l'état des fournaises (recette, file, opérateur, contenu) toutes les 20 s.

## AI 0.33.3 — halo des palettes

- Capture du 5/12 : un carré bleu plein sous les cristaux d'une palette. C'était le halo : le shader additif du jeu ignore la transparence de l'image. L'image du halo est maintenant prémultipliée (fondu réel) ; halo plus petit, un peu plus haut.

## AI 0.33.2 — brouettes à la bonne taille, vrai abri

- Capture du 5/12 : brouettes minuscules. Brouette de l'abri ×1,6 et brouette poussée ×1,5 (à l'échelle d'un Bricktron), posée plus loin devant lui, charge plus haut.
- L'abri est maintenant un abri : quatre poteaux et un toit à un pan au-dessus de la brouette (deux brouettes si l'objet est assez large). Les brouettes restent rangées à l'abri, pas dans les râteliers.

## AI 0.33.1 — icônes vérifiées en jeu

- Vérifié en jeu (5/12) : cristal bleu stocké sur palette (tas de cristaux bleus) et compté dans la liste sous la minimap (icône de cristal, 18) ; filons visibles dans les falaises ; coût du portail (2 purifiés + 2 pierre), de l'abri à brouettes (4 planches + 2 fer) et description du cristal purifié corrects ; icônes brouette et échelle correctes.
- Fournaise magique : son icône (fournaise du jeu dont le feu orangé devient bleu) se distinguait mal → petit cristal bleu taillé en haut à droite.
- Portail : l'icône composée avec le cristal du jeu débordait de sa case → arche dessinée + petit cristal taillé.
- Demi-échelle : icône propre (échelle coupée à mi-hauteur). Patch Lua : patches/icon2_lua.py.

## AI 0.33.0 — brouettes, butin des ennemis violets, lueur sur les palettes

- Brouettes : nouvelle structure « Abri à brouettes » (menu Structures, à côté du râtelier ; 4 planches + 2 fer ; deux brouettes en bois des planches). Chaque abri fournit 3 brouettes. Un ouvrier qui transporte des ressources prend une brouette libre : capacité ×3 pour les ressources lourdes (quantités 1 à 5 : blocs, planches, fer, cristal…), la charge est posée dans la caisse de la brouette qu'il pousse devant lui (objets en main masqués), il va un peu moins vite (animation à 85 %). Après 10 s les mains vides, la brouette retourne à l'abri. Icône dessinée (brouette de profil). Patch Lua : patches/brouette_lua.py.
- Ennemis violets (niveau ≥ 2, réglage Cristaux / NiveauEnnemiCristal) : ils lâchent du cristal bleu au lieu de pierre à leur mort (LetterDropOnDestroy.DropStuff). Journal : niveau des premiers ennemis vaincus.
- Lueur : retirée du terrain (elle ralentissait le jeu). Les palettes qui contiennent du cristal bleu ou purifié ont un halo bleu qui palpite et une lumière bleue, comme le soufre.

## AI 0.32.2 — le cristal se transporte et se stocke

- Cause trouvée (relevé du 5/12) : la capacité de transport d'un ouvrier liste « OrangeCrystal -> 20 », « PurifiedBrimstone -> 3 »… mais pas le cristal bleu : le cristal miné n'était jamais porté ni stocké. Désormais, tout contenant (Bricktrons, palettes, ateliers…) qui accepte le soufre accepte autant de cristal bleu, et celui qui accepte le soufre purifié accepte autant de cristal purifié (modèles des fabriques + objets déjà en jeu).
- Description du jeu : Add(adjectif) puis Set(adjectif, quantité) (relevé : « Add(Adjectif) Add(Description) Set(Quantifiable, Int32) »). Corrige aussi le coût du portail et la description du cristal purifié, qui restaient vides.
- Icônes : lecture des icônes du jeu vérifiée (fournaise 56 % opaque, cristal 58 %).

## AI 0.32.1 — icônes dans le style du jeu

- Cristal purifié : icône du cristal bleu brut du jeu, éclaircie en bleu glacé (le contour peint reste), avec trois éclats blancs.
- Fournaise magique : icône de la fournaise du jeu, dont le feu orangé devient bleu (pierre et contour inchangés).
- Portail : arche en bois peinte (planches, lumière du haut, ombre du bas, contour brun foncé) avec un voile bleu tourbillonnant, et le cristal bleu du jeu au centre.
- Lecture des icônes du jeu refaite (rendu de la seule zone de l'icône) ; journal : taille et part opaque de chaque icône lue. Si une icône ne peut pas être lue, l'icône dessinée est utilisée.

## AI 0.32.0 — lueur bleue des cristaux, ressource du bloc de cristal

- Lueur : les blocs de cristal bleu à l'air libre, autour de la zone regardée, reçoivent un halo bleu qui palpite (comme la lueur du soufre, en bleu) et les plus proches une lumière bleue. Exploration par tranches (pas de ralentissement), halos retirés quand le bloc est miné. Réglage : Cristaux / Lueur.
- Bloc de cristal (journal 0.30.8 : « Crystal_BlueBlock donnait RawStone, ressource Stones ») : la ressource du bloc (lue pour le tri et le stockage) est maintenant celle du cristal bleu, reprise du bloc « croûte de cristal » du jeu qui est correct.
- Journal : premier cristal stocké sur une palette.

## AI 0.31.0 — filons de cristal visibles

- Filons de cristal bleu plus fréquents et plus proches de la surface : seuil 0,62 (jeu : 0,715) et 20 couches sous la surface rocheuse (jeu : 10). Ils affleurent dans les falaises et flancs rocheux et se repèrent de loin. Réglages : Cristaux / Seuil (0 = valeur du plugin), Cristaux / Profondeur (0 = valeur du jeu).
- La couche profonde étant calculée à la demande, le changement s'applique aussi aux cartes existantes au prochain chargement (sauf blocs déjà creusés). En multijoueur, tous les joueurs doivent avoir les mêmes réglages.

## AI 0.30.8 — file de fabrication de la fournaise magique

- Fournaise magique impossible à sélectionner une fois la fabrication lancée : la recette était connue dans le sens « numéro → recette » mais pas « recette → numéro » (KeyNotFoundException dans LuaCrafting.ToLuaRecipe, appelée par la file de fabrication). Les deux sens sont maintenant publiés.

## AI 0.30.7 — le cristal miné donne du cristal

- Cristal bleu miné jamais stocké et icône de pierre/fer au-dessus de la tête : la roche cristalline (voxel 38) donnait la ressource d'une autre roche (données du studio). Au chargement, le plugin corrige la fiche du bloc (BlockInfo.ResourceKey → RawResources.RawBlueCrystal, et sa ressource → cristal bleu). Journal : « [Cristaux] blocs de cristal : … donnait … → cristal bleu brut ».

## AI 0.30.6 — démolition des échelles

- Un plan de démolition posé sur une échelle n'était jamais exécuté : ses cases d'accès sont dans le vide (échelle en hauteur, cases de l'échelle occupées depuis 0.25.1). Une fois le plan validé, le plugin l'exécute lui-même après 2 s (Blueprint.MorphToObject, comme à la fin du travail d'un ouvrier) : l'échelle disparaît et ses planches sont rendues (démolition remboursée). Hôte seulement.

## AI 0.30.5 — menu de la fournaise magique

- Menu de fabrication cassé (« attempt to index a nil value », Data_Operable.lua) : la fournaise magique était annoncée au Lua comme atelier « CsrMagicFurnace » alors que sa recette n'avait pas pu être publiée, donc sans fiche d'atelier. Elle n'est annoncée que si la recette l'est ; côté Lua, un type d'atelier sans fiche retombe sur celui du jeu (la fournaise).

## AI 0.30.4 — fournaise magique reconnaissable, cristaux sur palette

- Icônes de la fournaise magique et du cristal purifié : dessinées par le plugin (fournaise de pierre à la bouche bleue surmontée d'un cristal ; cristal taillé clair avec halo). La copie teintée des icônes du jeu donnait une image vide.
- Fournaise magique : grappes de cristaux bleus sur le dessus et aux angles (plan et structure), en plus de la teinte : elle ne se confond plus avec la fournaise.
- Palettes : le jeu n'a pas d'affichage pour le cristal bleu sur une palette (elle paraissait vide). Chaque palette pose maintenant sur son plateau autant de cristaux que d'unités stockées (jusqu'à 16), modèle et matière du cristal brut ; plus clairs pour le cristal purifié.
- Portail : si le coût ne peut pas être changé, le journal liste les méthodes disponibles (diagnostic).
- Recettes : les valeurs Lua ajoutées sont créées avec le même descripteur d'énumération que celles du jeu (avant : « énumération non enregistrée », la recette n'apparaissait pas).
- Cristal purifié : sa description garde les propriétés du cristal (encombrement, stockage…) ; seul le cristal bleu est remplacé.

## AI 0.30.3 — coût du portail

- Le portail ne coûtait rien (journal : « StoneBlock -> 2 → » vide) : Description.Set(adjectif, quantité) ne modifie qu'un adjectif déjà présent. On l'ajoute d'abord (Set(adjectif)), puis on règle la quantité. Même correction pour la description du cristal purifié.

## AI 0.30.2 — correctif chargement (fournaise magique)

- Erreur de chargement de partie : « bad argument #1 to 'GetRecipeInfo' (userdata expected, got number) » (Data_Recipe.lua) : la recette ajoutée était publiée en nombre, le jeu attend une valeur d'énumération C#. Elle est maintenant de même type que les recettes du jeu (et rien n'est publié si ce n'est pas possible).
- Cristal purifié : l'objet prévu par le studio (BuildResources.PurifiedBrimstone) n'existe pas. Nouvel objet RawResources.CsrCristalPurifie : copie du cristal brut, plus clair et lumineux, un peu plus petit, décrit comme « cristal purifié ». Produit par la recette.

## AI 0.30.1 — icônes des nouveautés

- Nouvelle fonction Lua CsrIcon(nom) (le Lua garde l'icône du jeu si le plugin manque) :
  - « fournaise » : icône de la fournaise teintée bleu cristal (menu Structures, atelier) ;
  - « purifie » : icône du cristal bleu éclaircie, avec halo (cristal purifié : ressource, palette, recette, au-dessus de la tête) ;
  - « portail » : arche dessinée (bois + voile de cristal) ;
  - « echelle » : icône dessinée de l'échelle (déjà utilisée par l'échelle et la demi-échelle).
- Bilan : échelle, demi-échelle, fournaise magique, portail, cristal bleu (icônes du jeu), cristal purifié et bouton de tri ont tous une icône (patches/icon_lua.py).

## AI 0.30.0 — portails de téléportation

- Nouvelle structure « Portail » (menu Structures, groupe des protections magiques) : arche en bois des planches avec un voile de cristal bleu, posée au sol (copie de la statue de chevalier). Coût : cristal purifié ×2 + bloc de pierre ×2 (réglages Cristaux / PortailCristauxPurifies, PortailBlocsDePierre).
- Réseau : tous les portails construits sont reliés entre eux. Chaque portail a une case d'entrée praticable à côté de lui ; le calcul de chemin passe par les portails quand c'est plus court (poids 30).
- Passage : un Bricktron arrivé sur l'entrée d'un portail, dont le prochain point est l'entrée d'un autre, est transporté d'un coup, avec l'effet de bris de cristal aux deux bouts.
- Patch Lua : entrée « CsrPortail » de Meta_Structure.lua (patches/portal_lua.py).
- Journal : réseau (portails, entrées), passages (1 ligne par minute au plus), coût.

## AI 0.29.0 — fournaise magique (première version)

- Nouvelle structure « Fournaise magique » (menu Structures, à côté de la fournaise) : copie de la fournaise, matières teintées bleu cristal. Elle se chauffe au soufre comme la fournaise.
- Recette « Cristal purifié » (créée avec le système de recettes du jeu) : cristal bleu ×4 (réglage Cristaux / CristauxParPurification) + chaleur → 1 cristal purifié (adjectif PurifiedBlueCrystal prévu par le studio).
- La fournaise magique n'offre que cette recette ; la fournaise normale garde fer et verre (Lua : CsrOperableType, entrée « CsrMagicFurnace » de Meta_Operable).
- Lua : recette n° 100 et ressource n° 100 publiées (globales CsrRecipeCristal / CsrResourceCristal, aucune erreur si le plugin manque). Fichiers : Meta_Operable, Meta_Recipe, Meta_Resource, Meta_Structure, Data_Operable (patches/furnace_lua.py).
- Journal : recette créée, publication Lua, objet produit.

## AI 0.28.2 — icône du cristal bleu porté

- Au-dessus de la tête d'un Bricktron qui porte du cristal bleu, le jeu affichait l'icône de la pierre ou du fer : la fiche AdjectiveInfo du cristal bleu (données du studio, jamais finie) pointe vers une autre icône. Le plugin renvoie l'icône de cristal bleu brut (et celle de cristal sur palette pour l'icône « stockée »), pour BlueCrystal / RawBlueCrystal / BlueCrystalChunck.
- Journal : icône remplacée (ancienne → nouvelle), une fois par ressource.
- Modèles 3D vérifiés (journal 0.28.1) : le cristal brut au sol a son modèle (même forme que le cristal orange, matière bleue « GarnotteCrystalBleu ») ; morceau de cristal et cristal porté aussi.

## AI 0.28.1 — textes du cristal bleu

- Infobulles : « Garder le cristal bleu » (carrières et tunnels, fichiers Task_Quarry/Tunnel_KeepBlueCrystal.lua) ; description du cristal bleu (le jeu affichait la blague du studio « Y revient-tu ou y revient-tu pas?? ») ; textes du futur cristal purifié. Français, anglais et master.csv (notes/crystal_text.py).
- Liste des ressources : le cristal bleu y est déjà prévu (ressource n° 7, icône du jeu) ; il apparaît dès qu'il y en a en stock.
- Journal : modèles 3D du cristal présents dans le jeu (au sol, porté, sur palette).
- Exporter-MAJ : inclut maintenant les fichiers de langue modifiés (Info\Languages).

## AI 0.28.0 — tri du cristal bleu

- Carrières et tunnels : nouveau bouton « Garder le cristal bleu » (icône de cristal bleu brut), à côté de pierre / fer / cristal orange. Activé par défaut (chantiers existants compris) ; décoché, les blocs de cristal bleu sont détruits au lieu d'être ramassés.
- Technique : DigGoal.MustOverkill (postfix) pour les ressources RawBlueCrystal / BlueCrystalChunck ; drapeau 8 inversé (8 = ne pas garder) pour ne rien changer aux chantiers existants. Patch Lua 3f (GameMenu.lua).

## AI 0.27.1 — correctif écran blanc

- Écran blanc au chargement : la demi-échelle recevait la même clé de fabrique que l'échelle (« CsrEchelle ») → deux réserves d'objets sous la même clé (ObjectPoolSingleton.GeneratePools). Chaque objet reçoit maintenant sa propre clé.
- Cristaux : activation seulement une fois la configuration du terrain prête (plus d'avertissement en boucle) ; message d'erreur détaillé une seule fois.

## AI 0.27.0 — cristaux magiques, étape 1 : les filons

- Réactive les filons de cristal bleu prévus par le studio (voxel 38 « RocheCristal », bruit Noise.BlueCrystalNoise, réglage de mode « blueCrystalDeeplayer » qu'aucun mode n'activait). Ils apparaissent dans la couche profonde quand on creuse, y compris sur une carte existante (zones pas encore creusées).
- Réglages : Cristaux / CristauxBleus (activé), Cristaux / Seuil (0 = rareté du jeu ; plus bas = plus de cristaux).
- Journal : « [Cristaux] filons de cristal bleu activés (seuil, profondeur) ».

## AI 0.26.0 — demi-échelle

- Nouvelle structure « Demi-echelle » (menu Structures, à côté de l'échelle) : 1 bloc de haut, 1 planche, même bois et mêmes montants que l'échelle. Elle se pose sur ou sous une échelle et termine une colonne pile au ras du mur.
- Colonnes : la hauteur de chaque pièce (2 ou 1) est prise en compte pour relier le pied et le haut.
- Pose : une demi-échelle doit avoir son unique case de mur pleine (pas de pose dans le vide).
- Patch Lua 3d : entrée « CsrDemiEchelle » dans Meta_Structure.lua.

## AI 0.25.1 — chutes en haut des échelles

- Les cases de l'échelle restent occupées (comme le tableau d'origine) : les Bricktrons qui marchent sur le dessus du mur ne mettent plus le pied dans le haut d'une colonne qui dépasse du mur, d'où ils tombaient. La montée et la descente restent pilotées par le plugin. Ancien comportement : réglage Echelle / CasesTraversables.
- Haut de colonne : la case d'arrivée est maintenant la plus basse posée sur le dessus du mur (avant : la première trouvée, qui pouvait flotter au-dessus du mur quand la colonne dépasse). Pied : devant l'échelle ou sous une échelle suspendue, jamais dans l'échelle.
- Animation : arrêt sur l'échelle un peu sous le bord, puis le Bricktron se hisse pendant le clip d'arrivée (et passe le bord en se baissant en descente).

## AI 0.25.0 — échelle : finitions

- Raccords : les montants s'arrêtent pile au bord de chaque échelle (plus de chevauchement de 4 cm) ; une colonne d'échelles empilées paraît d'un seul tenant.
- Transitions : saisie de l'échelle (clips « Ladder_GoingUp_Start » / « Ladder_GoingDown_Start », le Bricktron s'arrête le temps de l'attraper), cycle de montée/descente, puis arrivée (« Ladder_GoignUp_End » / « Ladder_GoingDown_End », dernier pas à la vitesse du clip).
- Ordre direct : Bricktron(s) sélectionné(s) + clic sur une échelle reliée → ils empruntent l'échelle jusqu'à l'autre bout de la colonne (en haut s'ils sont en bas, au pied s'ils sont en haut). Fonctionne pour un clic sur l'objet (« aller vers ») et pour un point touché sur l'échelle ; un clic au sol au pied de l'échelle reste un ordre normal. Maj (file d'ordres) est conservé.
- Journal : objet porté pendant la montée, ordres « emprunte l'échelle ».

## AI 0.24.2

- Animation d'échelle : le contrôleur d'animation n'a plus d'état « Ladder_Cycle » (journal : introuvable), seuls les clips existent. Le plugin les joue directement sur le Bricktron (lecture de clip Unity) pendant la partie verticale : Ladder_Cycle_GoingUp en montée, Ladder_Cycle_GoingDown en descente ; à la fin, le contrôleur du jeu reprend la main.

## Perf 0.8.2 — erreur au chargement d'une partie

- Cause (journal du jeu, 5/12) : la réserve Lua (1 048 576 cases au départ) était vérifiée une fois par seconde ; au chargement de l'interface, le jeu a créé plus de 262 144 valeurs Lua dans une seule image → réserve pleine (1 048 578 cases demandées) → IndexOutOfRangeException dans HeapAllocatedDynValue.Allocate → erreur de chargement.
- Correction : contrôle aussi pendant les allocations (toutes les 4 096), agrandissement immédiat (×2) quand il reste moins de la moitié de la marge.

## AI 0.24.1

- Animation d'échelle : les clips du studio existent (Ladder_Cycle_GoingUp/GoingDown, débuts et fins), mais le contrôleur restait sur la course, faute de transition depuis la marche. Le plugin entre maintenant directement dans l'état « Ladder_Cycle_GoingUp » ou « GoingDown » pendant la partie verticale, puis ramène le Bricktron à son animation d'avant (marche, port de charge).
- Journal : état d'animation trouvé (calque et nom).

## AI 0.24.0 — animation d'échelle

- Le contrôleur d'animation des Bricktrons a gardé l'échelle du studio (paramètres « IsGrabbingLadderFromBottom/Top », état Ladder, mouvement Movement.Ladder). Pendant la partie verticale de la montée ou de la descente, le plugin déclenche cette échelle d'origine (UseLadder, destination = haut ou bas de l'échelle) ; à défaut, il règle directement les paramètres d'animation. Le déplacement reste tenu par le plugin.
- Journal : paramètres et clips d'échelle trouvés, méthode utilisée, animation réellement jouée pendant la montée.

## AI 0.23.8

- Échelle : elle reprend maintenant le vrai matériau des planches du jeu (« Plank », shader Castle Story, texture Planks_Diffuse avec relief et reflets) et la zone de texture d'une planche : même teinte et mêmes finitions que les planches portées et posées. Le bois généré ne sert plus qu'en attendant que ce matériau soit chargé.
- Journal : « bois des planches repris » avec la zone de texture utilisée.

## AI 0.23.7

- Échelle : bois généré plus proche des planches du jeu (brun doré plus soutenu, veines sombres marquées).
- Journal : diagnostic des textures de bois chargées et des propriétés du shader « Castle Story » sur les palettes et objets en bois, pour reprendre ensuite la vraie texture des planches.

## AI 0.23.6

- Échelle toujours noire : le matériau de la palette n'a pas de texture propre (le jeu la lui donne autrement), le plugin ne pouvait donc ni la lire ni la reproduire. L'échelle a maintenant son propre matériau : copie d'un matériau texturé du tableau d'origine (même éclairage), avec une texture de bois générée couleur des planches (brun doré, veines dans la longueur). Le matériau est réappliqué chaque seconde sur les échelles construites.
- Journal : matériaux trouvés sur le tableau et base retenue.

## AI 0.23.5

- Échelle noire : le bois était pris sur la plus grande face de la palette, qui tombait sur une zone sombre de la texture. Le plugin lit maintenant la texture de la palette et choisit la face dont la couleur ressemble le plus à une planche (brun clair), resserrée sur une seule planche. Il ne force plus de couleur de sommet.
- Journal : couleur du bois retenue.

## AI 0.23.4

- Échelle : un Bricktron qui arrive à une case du bout de l'échelle (au pied ou sur le dessus du mur) s'y engage tout de suite, au lieu d'essayer d'aller en ligne droite vers l'autre bout et de tourner autour jusqu'à tomber pile sur la bonne case.

## AI 0.23.3

- Échelle : la montée n'avançait pas (le jeu replaçait le Bricktron à chaque image selon son animation, puis le plugin le posait d'office au bout de 20 s). Le plugin tient maintenant lui-même la position et suspend le déplacement par animation du jeu pendant la montée ou la descente.

## AI 0.23.2

- Échelle : la hauteur des pieds du Bricktron est conservée en haut comme en bas (plus de décalage d'une demi-case à l'arrivée) ; il s'oriente dans le sens de la marche pour rejoindre l'échelle, puis face au mur pendant la montée ou la descente.
- Journal : chaque montée/descente (départ, arrivée, durée) et, quand un Bricktron vise l'échelle depuis la mauvaise case, sa position exacte.

## AI 0.23.1

- Échelle accrochée au-dessus du sol : le pied de la colonne est cherché jusqu'à 4 cases plus bas (sous l'échelle ou juste devant). Le haut aussi, avec plus de tolérance.
- Journal : quand une colonne n'est pas reliée, le contenu des cases autour du pied ou du haut du mur est affiché.

## AI 0.23.1

- Échelle accrochée au-dessus du sol : le pied de la colonne est cherché jusqu'à 4 cases plus bas (sous l'échelle ou juste devant). Le haut aussi, avec plus de tolérance.
- Journal : quand une colonne n'est pas reliée, le contenu des cases autour du pied ou du haut du mur est affiché.

## AI 0.23.0 — échelles utilisables

- Une colonne d'échelles construites contre un mur relie désormais le pied de la colonne au dessus du mur : le calcul de chemin peut l'emprunter (dans les deux sens).
- Les Bricktrons montent et descendent l'échelle face au mur (déplacement piloté par le plugin, contrôles de sol suspendus pendant la montée).
- Journal : « [Échelle] colonne … reliée à … » ou la raison du refus (pas de sol au pied / au-dessus du mur), et un bilan des passages toutes les 2 minutes.

## 28/11/2026 – Test IA n°1 (Lua)
- `Info/Lua/gameplayTest.lua` : budgets de recherche de chemin ×4 (100→400, 40→160 ; corruptrons inchangés).
  Le budget = nombre d'étapes A* par tick d'IA (30 ticks/s), confirmé dans le code.
- Sauvegarde : `notes/backup/gameplayTest.lua.orig` (identique à original/).
- Résultat (Ben) : « c'est mieux j'ai l'impression ».

## 28/11/2026 – Patch IA n°2 (DLL, 1 octet)
- `Castle Story_Data/Managed/Assembly-CSharp-firstpass.dll`, offset 0xAC180 :
  `KnowledgeUpdater.CreateTree` → `Node.WaitForTicks(200)` devient `WaitForTicks(45)`.
  Carte des zones accessibles recalculée toutes les ~1,5 s au lieu de ~6,7 s.
- Octets : `20 C8 00 00 00` → `20 2D 00 00 00` (ldc.i4 200 → ldc.i4 45). Taille du fichier inchangée.
- Sauvegarde : `notes/backup/Assembly-CSharp-firstpass.dll.orig` (identique à original/).
- Retour arrière : copier la sauvegarde sur la DLL de work/ (jeu fermé).
- Résultat : à remplir après test (réactivité après construction/creusage, FPS).

## 28/11/2026 – Patch IA n°3 : choix de tâche plus intelligent (DLL, 2 octets)
Constat (code décompilé) : `Project.Initialize` crée le sélecteur de tâches avec `GoalSelector.Type.First`
→ le Bricktron prend la PREMIÈRE tâche valide de la liste. La priorité calculée par chaque tâche
(ex. `BuildGoal.PriorityFor` = hauteur ×10, −100 si bloc dessous manquant, −10 si un autre ouvrier la vise,
−distance) était calculée puis ignorée. Seuls Harvest (GoodEnoughInTypeCategory) et Landscape (GoodEnoughFromSample)
utilisaient déjà un vrai sélecteur.
- `Assembly-CSharp-firstpass.dll`, `Project.Initialize`, appel `GoalSelector.GetSelectorFromType(type, errorStore, chooseWithAccess)` :
  - offset 0xCACD2 : `16` → `1A` (ldc.i4.0 → ldc.i4.4) : `First` → `SampleSelector`
    (examine 10 candidats, garde la meilleure priorité ; coût borné, étalé sur plusieurs ticks).
  - offset 0xCACD9 : `16` → `17` (false → true) : `chooseWithAccess` → à priorité égale, la tâche la plus proche gagne.
- Projets de récolte / terrassement : inchangés (ils redéfinissent leur sélecteur).
- Sauvegarde : `notes/backup/Assembly-CSharp-firstpass.dll.orig`.
- À observer : ordre de construction (bas → haut, blocs proches d'abord), moins de Bricktrons sur le même bloc,
  moins d'allers-retours à travers la carte ; délai de décision ; FPS avec beaucoup de Bricktrons.
- Si le délai de décision augmente trop : essayer `LocalMaximum` (19) ou revenir à `First` (16).

## 28/11/2026 – Plugin IA 0.1 (`mods/AI`, BepInEx) — sans modifier les fichiers du jeu
Constats dans le code :
- Inactivité : quand un Bricktron n'atteint pas une cible, `Knowledge.SignalOutOfReach` l'EXCLUT pour lui.
  Les exclusions ne sont effacées (`Knowledge.ResetExclusionsFor`) qu'après une tâche RÉUSSIE (`Task.OnFinally`).
  Si toutes les tâches proches sont exclues, il ne réussit plus rien → inactif indéfiniment.
- `Task.DelayOnFinished = 10` ticks (0,33 s) après chaque tâche ; `Task.DelayOnFail = 30` ticks (1 s) après un échec.
- `BuildGoal.PriorityFor` : « autre ouvrier sur ce bloc » = −10 seulement (≈ 10 m) → agglutinement.
- `Labor.OffsetWaitTime` : étalement volontaire des recherches de travail (8 Bricktrons max par vague, 2 ticks d'écart).
Corrections (réglables dans `BepInEx/config/fr.ben.castlestoryrework.ai.cfg`) :
- Bricktron disponible et inactif depuis 6 s → ses exclusions sont effacées (il réessaie).
- Pénalité « bloc déjà visé » : 10 → 50.
- Pause après tâche : 10 → 3 ticks ; après échec : 30 → 15 ticks.
Transport : la capacité de port est une `Description` définie dans les données des objets (pas en Lua) → à étudier.

## 28/11/2026 – Liste des tâches : chantiers distinguables (Lua)
- `Info/Lua/LUI/Menus/Game/Menu_TaskList.lua`, `_data.GetProjectName` : le nom affiché était seulement le TYPE
  (« Construction ») pour tous les chantiers. Il devient « Construction 2 - 34 » : type + numéro du chantier
  (par type, dans l'ordre de création) + nombre de tâches restantes (`Project.GetGoalCount`).
- Sauvegarde : `notes/backup/Menu_TaskList.lua.orig` (identique à original/). Fichier gardé en ASCII / CRLF.
- Plugin IA 0.2 : réglage `ForceDesPriorites` (×10 par défaut) : Haute = +80, Moyenne = +40, Verrouillée = -100.

## 28/11/2026 – Steam réactivé dans la copie (blueprints)
- Constat : la copie tournait sans Steamworks (« Steamworks is not initialized » dans le journal), donc sans Workshop
  ni Cloud Steam. Les blueprints sont cherchés dans `Info/Blueprints/` (officiels), `Info/UGC/Blueprints/` (créés),
  `Info/Downloads/Blueprints/` et les abonnements Workshop (via Steam). La copie n'a ni `UGC` ni `Downloads`.
- Ajout de `work/Castle Story/steam_appid.txt` contenant `227860` (identifiant Steam de Castle Story, trouvé dans le jeu).
  Avec ce fichier, `SteamAPI.RestartAppIfNecessary` ne relance pas la version Steam et Steamworks s'initialise
  si le client Steam est ouvert.

## 28/11/2026 – Plugin IA 0.3, nouveau plugin Perf 0.1, Diag 0.6 (non encore testés en jeu)
IA (`mods/AI`) :
- **Réaction immédiate** : `TestPathfinding.Rebuild` (appelé à chaque bloc posé/détruit, terrain creusé, arbre/rocher
  récolté, échelle/échafaudage) signale un changement ; l'attente fixe `Node.WaitForTicks(45)` de
  `KnowledgeUpdater.CreateTree` est remplacée (transpiler Harmony) par une attente qui se termine dès qu'un
  changement arrive (minimum 0,2 s entre deux recalculs, maximum 1,5 s comme avant). Les déplacements des
  Bricktrons ne déclenchent rien.
- **Chemins** : `SearchPathRequest.InitSearch` plafonnait l'amélioration d'un chemin à 100 étapes (codé en dur) → 400.
- **Transport** : F9 relève la capacité de port réelle (`Recepteur.BaseCapacity`, en « encombrement ») avant toute modification.
Perf (`mods/Perf`) :
- **Réserve Lua** (`MoonSharp.HeapAllocatedDynValue`) : tableaux fixes de 10 485 760 cases (~200 Mo, parcourus à chaque GC)
  remplacés par 1 048 576 cases (~20 Mo) qui doublent automatiquement s'il reste moins de 262 144 cases libres.
  La constante `HEAP_SIZE` n'est utilisée que dans l'initialisation (vérifié dans l'IL).
- **GameAnalytics** : envois neutralisés (ancien SDK `GA_Queue`/`GA_Submit` et système maison `ThirdParty.GameAnalytics`).
Diag (`mods/Diag`) :
- **F8** : comptage des objets en mémoire par type (parcours complet, pile explicite, max 25 s / 6 M objets).

## 28/11/2026 – Nouveau chantier à chaque construction (Lua)
- Constat : `BlueprintPlacementPicker.PlaceBlueprint` envoie chaque plan au chantier actuellement sélectionné
  (`UIGameObserver.projects.CurrentSelected`). Dans `GameMenu.lua`, les boutons « Blocs » et « Structures » font :
  « si un chantier Bâtir est sélectionné → on continue dedans ». Or un chantier qui vient d'être créé reste
  sélectionné : toutes les constructions suivantes s'y ajoutaient.
- Correction (`Info/Lua/LUI/Menus/GameMenu.lua`, fichier Latin-1/CRLF conservé) : on retient le chantier sélectionné
  automatiquement après sa création ; « Blocs »/« Structures » créent alors un nouveau chantier. Pour agrandir un
  chantier existant : le choisir dans la liste des tâches, puis « Blocs ».
- Sauvegarde : `notes/backup/GameMenu.lua.orig`. Ajouté à `patches/Appliquer-Patchs.ps1` (vérifié identique à l'octet).
- Diag 0.7 : F8 indique aussi l'origine des gros tableaux et des `WeakReference` (plafond 20 M objets / 60 s).

## 28/11/2026 – Chantiers (suite) : vraie cause côté C# ; nettoyage des références faibles Lua
- Constat : `InputModeController.BricksModeButtonPressed` / `StructuresModeButtonPressed` / `BlueprintModeButtonPressed`
  reviennent au **dernier chantier Bâtir utilisé** (`UIGameObserver.projects.LastSelectedBuild`) et n'en créent un
  nouveau (`UNetGroupe.CallCmdCreate`) que s'il n'en existe aucun. La correction Lua seule ne suffisait donc pas.
- Plugin IA 0.4 : transpiler sur ces 3 méthodes, la lecture de `LastSelectedBuild` renvoie « aucun » → le jeu crée
  un nouveau chantier (réglage `NouveauChantierAChaqueFois`).
- `GameMenu.lua` : le bouton de la bibliothèque de blueprints suit la même règle (nouveau chantier, puis ouverture
  automatique de la bibliothèque) sauf si le chantier a été choisi dans la liste des tâches. Script de patchs mis à jour
  (vérifié identique à l'octet).
- Comptage F8 (7,2 M objets, complet) : **1 070 221 `WeakReference`**, détenues par `Script._childClosures` (887 244)
  et `Script._childTables` (182 977) — MoonSharp modifié par le studio : une référence faible vers chaque fonction/table
  Lua jamais créée, jamais retirée. Autres gros postes : bytecode Lua (`Instruction` x1,8 M), `String` x605 000.
- Plugin Perf 0.2 : retire toutes les 20 s les références faibles mortes de ces listes (seuls RegisterClosure/
  RegisterTable/DeregisterTable/_Kill y accèdent, sans mémoriser de position — vérifié dans l'IL).

## 28/11/2026 – Correctif : menu de construction qui se rouvrait sans arrêt
- Cause : bug d'origine dans `InputModeController` — à chaque image, les drapeaux `bricksPanelButtonPressed` et
  `structuresPanelButtonPressed` sont remis à zéro, mais pas `blueprintsPanelButtonPressed`. Le Lua d'origine n'appelait
  jamais `BlueprintsPanelButtonPressed` ; notre bibliothèque de blueprints l'appelait → drapeau bloqué, le jeu
  « réappuyait » sur Blueprints à chaque retour en mode commande (menu rouvert, chantier resélectionné).
- `GameMenu.lua` : la bibliothèque crée son chantier via `BricksPanelButtonPressed` (bien remis à zéro).
- Plugin IA 0.4.1 : `blueprintsPanelButtonPressed` est remis à zéro dès qu'il est utilisé (préfixe sur
  `BlueprintModeButtonPressed`).

## 28/11/2026 – Bibliothèque de blueprints : règle simplifiée
- L'ouverture automatique de la bibliothèque après création du chantier ne fonctionnait pas (le jeu repasse en mode
  Blocs à la fin de la création et referme la bibliothèque). Retirée.
- Nouvelle règle (`GameMenu.lua`, `CsrContinueSelectedBuild`) : un chantier sélectionné automatiquement mais encore
  VIDE (aucune tâche) est réutilisé ; s'il contient déjà des plans, Blocs/Structures/Blueprints créent un nouveau
  chantier. Un chantier choisi dans la liste des tâches reste toujours modifiable.
- Nouveau blueprint dans son propre chantier : 1er clic sur Blueprints = nouveau chantier, 2e clic = bibliothèque.

## 28/11/2026 – Démolition remboursée (plugin IA 0.5, non encore testé)
- Constat : la démolition d'une structure se termine par `Blueprint.MorphToObject` (plan « anti ») qui libère l'objet
  (`ObjectPoolSingleton.Release`) ; à la libération, `Recepteur.Wipe` détruit le contenu stocké ; aucun matériau rendu.
  Le jeu possède `SpillContentOnDeath` (contenu renversé à la mort) mais seulement sur certains objets.
- `mods/AI/Demolition.cs` : les structures visées par un plan de démolition du joueur sont marquées (même règle que
  `BuildGoal.AntiBlueprintNode` / `Blueprint.MorphToObject`). Juste avant leur libération
  (`ObjectPoolSingleton.GameObjectBeforeReleasedSignal`) : `Recepteur.DropAll()` (contenu au sol) + 100 % des
  matériaux du plan d'origine (capacité du `Recepteur` du plan dont `BlueprintResult` = la structure), posés avec
  `Recepteur.ScatterObjects`. Côté hôte uniquement. Blocs/murs et destructions ennemies non concernés.
- Réglage : `Construction.DemolitionRemboursee`.

## 28/11/2026 – Livraison des matériaux portés (plugin IA 0.5.1, non encore testé)
- Constat : `BuildGoal.IsMatchFor` refuse un bloc quand l'ouvrier n'a pas la place de *ramasser* le matériau
  (`labor.recepteur.HasRoomFor(labor.Find(...))`), même s'il porte déjà ce qu'il faut. Mains pleines, tous les blocs
  sont refusés → tâche Inactif → `IdleProject.DecideWhatToDo` : « porte quelque chose → va ranger ». D'où les planches
  posées sur les palettes au milieu d'un chantier prioritaire.
- `mods/AI/Livraison.cs` : postfix sur `IsMatchFor` (accepte le bloc si ce qu'il porte y rentre et que les autres
  vérifications du jeu passent) + prefix sur `IdleProject._GetInstruction` (un membre d'un chantier Bâtir encore en
  cours garde ses matériaux 8 s avant de les ranger).
- Réglages : `Construction.LivrerCeQuIlPorte`, `Construction.GarderMateriauxSecondes`. Journal : lignes `[Livraison]`.
- Correctif de compilation de `Demolition.cs` (Slinq → `.ToList()`).
- Démolition, correctif : `Recepteur.DropAll` ne fait que déplacer les objets, la fin de l'opération arrive après la
  libération de la structure, qui efface le contenu (test : palette avec 2 rondins → seule la planche rendue). Le contenu
  est désormais relevé avant la destruction et recréé au sol, comme les matériaux.

## 29/11/2026 – Noms de chantiers (plugin IA 0.6, non encore testé)
- `mods/AI/ProjectLabels.cs` : ajoute `Project.CsrSummary(project)` côté Lua (postfix sur `Project.RegisterClass`) :
  liste des plans d'un chantier (`BuildGoalProvider.TrackedBlueprints`, regroupés par type, du plus fréquent au moins).
- `Menu_TaskList.lua` : le titre devient « Bâtir 3 - Palette x2, Poutre x10 » (2 types max, « +N » au-delà ; noms
  traduits via `Meta.Structure`/`Meta.WoodBlock`/`Meta.StoneBlock`). Recalculé seulement quand le nombre de tâches change.
- `patches/Appliquer-Patchs.ps1` mis à jour (sortie vérifiée identique à la copie de travail).

## 29/11/2026 – Chargement : tas mémoire agrandi d'avance (plugin Perf 0.3, non encore testé)
- Constat (journal du 29/11, 09:53) : au moment « level ready », deux gels de ~11 s, chacun avec 12 passages du
  ramasse-miettes ; puis ~35 gels de 200-350 ms avec 1 passage chacun pendant la première minute.
- Mono 5.6 (Boehm) n'expose aucun réglage (seul `GC_DONT_GC` est lu) et `GC_INITIAL_HEAP_SIZE` est ignoré.
  Le tas ne rétrécit jamais : `Memoire.TasMinimalMo` (2048 par défaut) le fait grandir une fois au démarrage en
  allouant puis relâchant des tableaux de 16 Mo, pour laisser de la marge pendant le chargement.
  Taille mesurée par `mono_gc_get_heap_size` (exportée par mono.dll). Jeu 64 bits (vérifié).

## 29/11/2026 – Ordre de construction (plugin IA 0.7, non encore testé)
- Problèmes signalés : blocs devenus inaccessibles, Bricktrons qui se murent, construction « un peu partout ».
- `mods/AI/Ordre.cs`, ajouté à la fin de `BuildGoal.PriorityFor` :
  - Dernier accès : pour chaque case du bloc, `VolumeRegistry.VolumesWithPropertyAt(case, VProperty.access)` donne
    les plans voisins qui s'en servent comme position de pose. Si l'un d'eux n'a plus aucune autre case d'accès libre
    (ni occupée, ni plan), le bloc reçoit `-PenaliteDernierAcces` (300 ; 1 étage = 10). Cache 1 s par bloc ; les
    structures de plus de 8 cases sont ignorées.
  - Continuité : bonus jusqu'à `BonusContinuite` (30) pour un bloc proche du dernier pris par l'ouvrier
    (`BuildGoalProvider.ReactToAcceptedGoal`), seulement à hauteur égale ou plus bas ; nul à `RayonContinuite` (8).
- Journal : lignes `[Ordre]` chaque minute.
- Noms de chantiers, retour du test : trop de texte dans la case. Le titre redevient « Bâtir 3 - 12 » ; la liste
  complète (10 types max) s'affiche dans un panneau au-dessus de la case quand la souris la survole (l'infobulle
  « Sélectionner » du jeu est alors masquée pour ne pas se superposer). Script de patch réécrit en 3 remplacements.

## 29/11/2026 – Rangement des armes (plugin IA 0.8, non encore testé)
- Constat (IL de `ToolRack`, `ToolRack.KitCount`, `PickupBonuses`) : le rangement d'une arme utilise
  distance - bonus, avec bonus = 15 si le râtelier manque de cet objet + 20 × `KitCount.Fullness`. Or
  `Fullness = 1 - (4 - kitsComplets) / 4` est calculé en entiers → 0 ou 1. Un râtelier vide (« il lui manque tout »)
  vaut donc un râtelier entamé : chaque arme part au plus proche → éparpillement. La reprise utilise 1 - Fullness.
  Les kits complets (`Knowledge.ClosestToolRackWithSpace`) prennent le râtelier le plus proche, sans bonus.
- `mods/AI/Rangement.cs` : `Fullness` = (armes + accessoires + chapeaux) / 12 ; pour un kit, choix parmi les mêmes
  râteliers (accessibles, avec de la place) en minimisant distance - `BonusRatelierRempli` (20) × remplissage.
- Réglages : `Rangement.CorrigerRemplissageRateliers`, `Rangement.BonusRatelierRempli`. Journal : `[Rangement]`.
- Outil : `tools/ildasm.py`, mini-désassembleur IL (lit le code du jeu sans ILSpy, donc sans prendre l'écran).

## 29/11/2026 – Correctifs « dernier accès » et « livraison directe » (plugin IA 0.8.1, non encore testé)
- Journal de 10 h 37 : 0 bloc retardé, 0 livraison directe. Cause probable : le jeu lit le récepteur, le plan et le
  volume d'un bloc par les propriétés `GameComponent.recepteur` / `.Blueprint` / `.volume` (vu dans l'IL de
  `BuildGoal.IsMatchFor` et `AdjacentLower`), alors que j'utilisais `GetComponent<…>()` sur le même objet.
- Ordre : en plus du registre (`VProperty.access`), recherche directe des plans voisins (3×3×3) dont l'accès contient
  la case. Journal enrichi : blocs vérifiés, sans case, voisins trouvés.
- Livraison : le journal compte les raisons de refus (ne rentre pas, plan non valide, inaccessible…).

## 29/11/2026 – Sauvegarde et mesure du chargement (Perf 0.4, Diag 0.8, non encore testés)
- Sauvegarde : la miniature `thumbnail.png` faisait 9 Mo (`Asset_Map.Disk_WriteThumbnail` encode la capture plein
  écran telle quelle). Perf la réduit à `Sauvegarde.LargeurMiniature` (640 px) par le GPU (`Graphics.Blit` +
  `ReadPixels`) avant l'encodage, et journalise le temps. En cas d'erreur, la miniature d'origine est gardée.
- Chargement : les gels restants (7,7 s + 6,5 s) se produisent avec 0-1 passage du GC, c'est donc du calcul.
  Diag chronomètre maintenant chaque étape de `Brix.Engine.GameLoader` (MoveNext des coroutines) et recopie les
  jalons du profileur du jeu (`Brix.Utils.LoadingProfiler.AddEntry` : TerrainLoaded, LevelLoaded, LevelReady…).
- Outils : `tools/strref.py` (méthodes qui utilisent une chaîne), `tools/fields.py` (champs d'un type).

## 29/11/2026 – Vitesses de jeu (plugin IA 0.9, non encore testé)
- IL de `ClockConfig` : `ClockSpeedMap` associe chaque vitesse à une échelle de temps (normal 1, double 2, …) ;
  `MenuCalls.ToggleSpeedX2` → `ClockConfig.ToggleClockSpeed(2)` bascule normal/double (forcé à normal en multijoueur).
- `mods/AI/Vitesse.cs` : prefix sur `ToggleClockSpeed` ; chaque clic remplace la valeur de « double » par x2, x3,
  x4 (`Vitesse.VitesseMax`), puis revient à x1 par le chemin d'origine. Pause/reprise et règle multijoueur conservées.
- `GameMenu.lua` : le bouton affiche « Vitesse x3 » (fonction Lua `CsrSpeedLabel`, ajoutée par le plugin) ;
  section 3c du script de patch.

## 29/11/2026 – Bricktrons bloqués (plugin IA 0.10, non encore testé)
- Le menu « Alertes » du jeu est vide (jamais terminé). `mods/AI/Bloques.cs` : bandeau IMGUI en haut de l'écran
  « N Bricktrons bloqués — F7 ou clic pour aller voir ».
- Détection : postfix sur `BuildGoal.IsMatchFor` (un refus vérifié par seconde et par ouvrier via
  `CanReachWithKnowledge`) et sur `BuildGoalProvider.ReactToAcceptedGoal`. Bloqué = depuis `DelaiSecondes` (30) :
  ≥ 3 refus « inaccessible », aucun bloc accessible, aucun bloc pris, et toujours en recherche.
- Aller voir : `UIGameSelector.Select(bricktron)` puis `CameraScript.FocusOnTarget()` (centre sur la sélection).

## 29/11/2026 – Crash au chargement (Perf 0.4.1)
- Crash 11 h 15 (`2026-11-29_111544`) : `mono_gc_out_of_memory` pendant le chargement des menus Lua, alors que
  seuls ~1,16 Go étaient utilisés sur ~2 Go de tas. `mono.dll` contient « Too many heap sections: Increase MAXHINCR or
  MAX_HEAP_SECTS » : Boehm a un nombre fixe de sections de tas. L'agrandissement d'avance du tas (Perf 0.3) se faisait
  par blocs de 16 Mo → ~128 sections, plus celles du jeu → limite atteinte.
- Correctif : blocs de 512 Mo (4 sections pour 2 Go).
- Au passage (Diag 0.8) : `LoadGameObjects` 1,3 s, `StartStep` 1,2 s, construction du terrain ~3,7 s (21,7 → 25,4 s).

## 29/11/2026 – Ramassage limité au besoin (plugin IA 0.11, non encore testé)
- IL : `BuildGoal.GetWorkNode` → `PickUpNode.FindAndPickUp(ouvrier, récepteur du bloc, 20)` → `NodeFindAndPickUp` →
  `TakeSome` → `Transaction.StoreEverything(objet, ouvrier, 20)` : l'ouvrier prend tout ce qu'il peut porter (≤ 20),
  sans regarder le besoin du bloc ; le surplus repart au rangement.
- `mods/AI/Ramassage.cs` : prefix sur `FindAndPickUp(Labor, Recepteur, int)` (retient le bloc) et sur
  `NodeFindAndPickUp(Labor, int, GameObject)` (quantité ramenée à la place libre du bloc pour ce type d'objet, lue
  dans `Recepteur.CurrentCapacity`). Réglage `Construction.PrendreSeulementLeNecessaire`. Journal `[Ramassage]`.
- Ramassage (IA 0.11.1) : en plus du bloc visé, la quantité couvre jusqu'à `BlocsVoisinsEnPlus` (3) blocs voisins du
  même chantier (`BuildGoal.Provider.TrackedBlueprints`), à moins de `RayonBlocsVoisins` (4) cases, qui attendent le
  même matériau et ne sont pas déjà pris par un autre ouvrier ; du plus proche au plus loin. Toujours plafonné par
  la quantité d'origine (ce qu'il peut porter).

## 29/11/2026 – Palettes et raccourcis de priorité (plugin IA 0.13, non encore testé)
- Palettes : `PickupBonuses.Init` donne aux poids de rangement (Presence, Ratio) : pierre et bûches (10, 30), toutes les
  autres ressources (10, 0) → aucune préférence pour une palette entamée (planches, fer, blocs, verre, rouages…).
  Postfix : `Ratio` porté à `Rangement.BonusPaletteRemplie` (30) pour tout. La reprise préférait déjà la palette
  la moins remplie (1 - ratio).
- Priorités : `Priorites.cs`, touches `Raccourcis.MonterPriorite` / `BaisserPriorite` (pavé numérique + / -) sur le
  chantier sélectionné, via `UNetGroupe.CallCmdRaisePriority` / `CallCmdLowerPriority` (comme les boutons du jeu).

## 29/11/2026 – Menu de réglages en jeu
- `mods/ConfigManager` : copie de la source de BepInEx.ConfigurationManager (LGPL-3.0, commit indiqué dans
  `src/VERSION_SOURCE.txt`, compatible BepInEx 5 / Unity 5.6) + `build.bat` qui la compile (dépendances NuGet
  téléchargées au premier build) et l'installe dans `work\Castle Story\BepInEx\plugins\ConfigurationManager`.
  En jeu : F1 → tous les réglages des plugins Castle Story Rework, avec leurs descriptions.

## 29/11/2026 – Réparation sur toute la carte (plugin IA 0.14, non encore testé)
- IL : `RepairGoalProvider.OnDataChange` → `SetVolume(Bounds)` : la tâche Réparation parcourt toutes les cases du cube
  autour de sa balise ; `RepairProject.IsInRange` = ces bornes. Le jeu tient pourtant la liste des briques abîmées
  (`BlockEngine.BlockTracker.DamagedBlocks`).
- `mods/AI/Reparation.cs` : `SetVolume` reçoit une énumération paresseuse des positions de `DamagedBlocks` (relue à
  chaque tour de la boucle) ; `IsInRange` vrai. Une seule tâche Réparation couvre la carte, coût ∝ nombre de dégâts.
  Réglage `Reparation.SurTouteLaCarte`.

## 29/11/2026 – Installateur en un clic
- `Installer.bat` / `Installer.ps1` : trouve Castle Story dans Steam (registre + bibliothèques), copie le jeu dans
  `..\CastleStoryRework-jeu` (refuse toute destination dans steamapps), installe BepInEx (copie depuis
  `work\Castle Story` ou zip `-BepInExZip`), compile IA / Perf / Diag (`-p:GameDir=` pointant sur la copie) et
  ConfigurationManager, puis lance `patches\Appliquer-Patchs.ps1`. Options `-Dest`, `-Source`, `-SansDiag`, `-Force`.
- Archers : flèches illimitées dans Castle Story (seules les catapultes ont des munitions et vont déjà les chercher).

## 29/11/2026 – Bilan de la partie de test (12 h) et correctifs (IA 0.14.1, Diag 0.9)
- Mesures : miniature 185 Ko (au lieu de 9 Mo) mais `BaseMapSaverMenu.OnSave` toujours ~2,3 s → Diag 0.9 chronomètre
  chaque `Asset_Map.Disk_Write*`, `GameObjectSerializer.GetJsonGameState`, `StatsTracker.SaveStats`.
  Chargement : `LoadGameObjects` 1,3 s ; gel de 7,0 s sans fonction surveillée juste avant `LevelReady` ;
  `GameLoader.StartStep` 7,4 s (charge `gameplayTest.lua` + signaux LevelLoaded/LevelReady). Diag 0.9 surveille
  `LuaLoader.Load_Impl/LoadPure/LoadPureBytecode`, `Asset_Gamemode.Disk_LoadGamemode`, `Asset_Mod.Disk_LoadMod`,
  `Script.LoadString/DoString`, `LuaMenuComponent.Load`.
- Mémoire : partie de 11 h 45-11 h 58 stable (2,15 → 2,19 Go en 13 min) : plus de fuite notable depuis le nettoyage
  des références faibles. Recensement F8 : String 75 Mo, Instruction (bytecode Lua) 69+20 Mo, SpawnOrder[] ×19 65 Mo,
  Color32[] 59 Mo, CallStackItem[] 46 Mo.
- Réparation : échec du patch (« SetVolume attend IVoxelVolume ») → classe `DamagedVolume : IVoxelVolume`
  (bornes immenses, `Contains` vrai, cases = briques abîmées relues à chaque parcours).
- Ordre : 150 blocs « dernier accès » sur 178 vérifiés (84 %) : les cases d'accès qui sont elles-mêmes des plans
  ne comptent plus comme bouchées.
- Priorités : le raccourci visait la tâche Inactif (toujours « sélectionnée ») → ignorée.
- Livraison : refus « inaccessible » uniquement (153) : le diagnostic « mains pleines » était faux ; c'est
  l'accessibilité qui bloque. Le délai de 8 s reste utile (jusqu'à 10 rangements retenus par minute).

## 29/11/2026 – Mesures (Diag 0.10)
- Partie de 12 h 19 : patch Réparation appliqué ; « dernier accès » ne se déclenche plus à tort (0 sur ~100-200
  vérifiés/min) ; sauvegarde de 12 h 12 : `OnSave` 1,73 s (2,3-2,8 s avant la miniature réduite).
- Chargement : `StartStep` 7,2 s et un gel de 8,9 s, dont seulement ~0,5 s de chargement Lua. `StartStep` invoque
  les signaux LoadUI, LoadGamemode, LevelFirstReady, LevelSaveReady, GamemodeLoaded, LevelReady (×2),
  SoundEngineReady. Diag 0.10 chronomètre chaque `GameSignals.Invoke` (> 100 ms → journal, avec le nom du signal).

## 29/11/2026 – Petits gels en jeu : marge libre du tas (Perf 0.5, non encore testé)
- Constat (partie de 12 h 19) : gel de ~0,5 s (1 passage du GC) toutes les 20-30 s. Entre deux passages, la mémoire
  utilisée ne monte que de 15-30 Mo (2142 → 2157 Mo) : le tas (~2,17 Go, agrandi au démarrage) est plein après le
  chargement (~2,14 Go vivants) ; Boehm préfère ramasser plutôt qu'agrandir dès qu'il manque de place.
  Évolution par session : 1 gel / 90 s (10 h 29), / 51 s (11 h 30), / 27 s (12 h 19), à mesure que la partie grossit.
- Perf 0.5 : toutes les 10 s, si la place libre (`mono_gc_get_heap_size` - `mono_gc_get_used_size`) passe sous la
  moitié de `Memoire.MargeLibreMo` (1024), le tas est agrandi jusqu'à utilisé + marge (blocs de 512 Mo, 8 fois au
  plus, plafond `Memoire.TasMaximalMo` 6144).
- Perf 0.5.1 : marge et plafond automatiques selon `SystemInfo.systemMemorySize` (≥ 24 Go : 1024 Mo ; ≥ 12 Go :
  768 ; ≥ 7 Go : 256 ; moins : désactivé ; tas maximal = 40 % de la RAM, plafonné à 6 Go). Pour pouvoir partager
  la version avec un PC de 8 Go.

## 29/11/2026 – Chargement : le « Vidangeur » (Perf 0.6, Diag 0.11, non encore testés)
- Partie de 12 h 45 : signal `LevelReady` = 6,2 s ; gel de 7,1 s juste avant (signal générique non chronométré,
  +650 Mo pendant ce gel) ; marge libre : tas 2,1 → 4,0 Go, OK.
- `tools/sigrefs.py` : liste les méthodes qui utilisent un champ de `GameSignals` et les fonctions qu'elles y branchent.
  Abonnés de LevelReady : notamment `Brix.Legacy.Vidangeur.LancerLaCollecte` (branché par `LateConnectOnce` si
  `collecteOnStart`), `VolumeRegistryComponent.RevalidateAllRegisteredObjects`, `MiniMap.Init`,
  `CameraScript.GenerateSkybox`, `LuaLoader.ConnectLoadToSignal`…
- Vidangeur (IL) : `LancerLaCollecte(unity, réserves, dotnet, log)` → `Resources.UnloadUnusedAssets`,
  `CollectionPool/ObjectPool/ObjectPool2.ClearAll*`, `GC.Collect` (avec `AddMemoryPressure` 2 Go). Périodique dans
  `Update` : entre 300 et 900 s, plus tôt si la caméra est immobile.
- Perf 0.6 : le premier `LancerLaCollecte()` (celui de LevelReady) est ignoré (`Chargement.SauterNettoyageDeDemarrage`) ;
  les suivants (périodiques, bouton « Collecte Mémoire ») sont conservés et chronométrés dans le journal.
- Diag 0.11 surveille les autres abonnés de LevelReady listés ci-dessus.

## 29/11/2026 – Regroupement des râteliers (plugin IA 0.15, non encore testé)
- Demande : quand un soldat ne peut plus ranger son équipement alors que les râteliers pourraient être réorganisés,
  un Bricktron doit les regrouper tout seul.
- `mods/AI/Rateliers.cs` : `Knowledge.ClosestToolRackWithSpace` renvoie null → demande en attente 2 min. Toutes les 3 s,
  plan : râtelier « donneur » le moins rempli dont chaque objet trouve place (`Recepteur.HasRoomFor`, exclusivités du
  jeu comprises) dans un râtelier au moins aussi rempli. Exécution par un ouvrier inactif les mains vides, via
  `IdleProject._GetInstruction` : `Order.Transfer.GoPickUpOne(objet)`, puis `Order.Transfer.GoStoreInto(cible)`.
  Réglage `Rangement.RegrouperRateliers`. Journal `[Râteliers]`.

## 29/11/2026 – Soldats : cibler les attaquants (plugin IA 0.16, non encore testé)
- IL : `LaborInstinct.FightableEnemy(out validEnemy, out isClose, out priority)` parcourt
  `Labor.GetClosestEnemies(aggro)` du plus proche au plus loin ; arrêt sur une cible de priorité ≥ 4, sinon garde la
  dernière combattable. Les dégâts passent par `ApplyDamage(valeur, attacker)` (blocs, structures, objets, Bricktrons).
- `mods/AI/Soldats.cs` : postfix sur ces `ApplyDamage` → attaquant noté ; postfix sur `FightableEnemy` → si un ennemi à
  portée a fait des dégâts depuis moins de `Soldats.MemoireAttaqueSecondes` (10) et se combat de la même façon,
  il devient la cible. Les cibles de priorité ≥ 4 du jeu sont conservées. Journal `[Soldats]`.

## 29/11/2026 – Menu de réglages en français
- `mods/ConfigManager` (fork local) : textes de l'interface traduits (boutons, filtres, astuces, raccourcis, Activé /
  Désactivé, Défaut…) ; `NomsFrancais.cs` donne un nom d'affichage français à chaque section et réglage des plugins
  IA / Perf / Diag et du menu lui-même. Les clés des fichiers .cfg ne changent pas (valeurs conservées).
- IA 0.16.1 (râteliers) : partie de 13 h 25 : 16 kits rangés normalement, aucune recherche sans résultat → le
  regroupement (lié à ce seul cas) ne se déclenchait jamais. Ajout du rangement de fond
  (`Rangement.RangerRateliersEnPermanence`, râteliers à moins de 6 objets sur 12 regroupés dans les plus remplis
  par les ouvriers inactifs) ; correction du plan (une cible pouvait recevoir un seul objet) ; journal des échecs.
- Vidangeur : le nettoyage périodique a tourné avec (unity=False, réserves=True, dotnet=False) en 1 ms : ce n'est pas
  lui qui faisait les 6 s de LevelReady. Mesure des autres abonnés à refaire en chargeant une sauvegarde.

## 29/11/2026 – Mesures de 13 h 45 (Diag 0.12, IA : diagnostic râteliers)
- Sauvegarde 2,53 s : `GameObjectSerializer.GetJsonGameState` 2,32 s (sérialisation JSON des objets), écriture disque
  négligeable (`Disk_WriteVoxelEngineData` 42 ms).
- Chargement : `LevelReady` 6,1 s dont abonnés C# surveillés négligeables (Revalidate 38 ms, MiniMap 73 ms) ;
  gel de 7,9 s juste avant (LevelSaveReady / GamemodeLoaded). Hypothèse : exécution Lua (interface, mode de jeu).
  Diag 0.12 (`LuaTiming.cs`) chronomètre `Script.Call` / `Closure.Call` (appel le plus externe, finaliseur pour le
  compteur) et indique fichier:ligne de la fonction Lua (point d'entrée du bytecode → SourceRef).
- Râteliers : « un soldat ne trouve pas de râtelier » alors que 4 sur 6 étaient vides. Ajout d'un diagnostic par
  râtelier (accessible, même camp, place pour un kit, accepte l'équipement) dans le journal.
- Partie de 14 h 10 : dans `LevelReady` (6,2 s), un seul appel Lua de 6 050 ms. Le nom n'a pas pu être lu :
  `SourceRef.SourceIdx/FromLine` sont des propriétés dans ce MoonSharp → corrigé.

## AI 0.17.0 — Échelle (prototype)
- Nouvelle structure « Echelle » (menu Structures, groupe des décorations murales), créée à l'exécution à partir du grand tableau : modèle généré (montants + barreaux), coût du grand tableau pour l'instant.
- À côté d'une échelle, un Bricktron chargé peut grimper (chemins : `SearchPathRequest.BranchEvaluator.CanCross` ; escalade : `Locomotion4.CanClimb`).
- Patch Lua 3d : entrée `Blueprints.CsrEchelle` dans `Meta_Structure.lua`.
- Réglage `[Echelle] Activer`.

## AI 0.17.1 — Échelle plus simple à poser, 20 blueprints
- Échelle : une seule case de mur pleine suffit pour la poser (le tableau exigeait tout le mur derrière lui) ; journal détaillé du modèle (composants, cases du volume, coût) pour les réglages suivants.
- Écran blanc au démarrage corrigé (clé héritée du tableau), icône dessinée par le plugin.
- Patch Lua 3e : 20 blueprints sauvegardés au lieu de 16.

## AI 0.17.2 — Limite de tâches
- Cause : chaque clic Blocs/Structures/Blueprints crée un chantier, et le jeu ne supprime un chantier vide que s'il n'a plus d'ouvriers (jamais en multijoueur à plusieurs dans une faction) : les chantiers terminés s'accumulaient jusqu'à la limite de 15.
- Ménage automatique : chantier Bâtir sans plan restant et non sélectionné → supprimé après 20 s (`[Chantiers] SupprimerVidesApresSecondes`).
- Limite portée à 30 (`[Chantiers] LimiteChantiers`).

## AI 0.18.0 — Palettes réservées
- Vérification : la commande « n'accepter que » (UNetProjectCmd.CmdStockpileAcceptOnly → Recepteur.MakeExclusive) est bien appliquée et sauvegardée, et les mods ne la contournent pas (rangement via HasRoomFor). Mais elle est passive : ce qui est déjà sur la palette y reste (palette bloquée), et personne ne va chercher la ressource demandée.
- Nouveau : des ouvriers inactifs retirent les autres ressources d'une palette réservée et y apportent la ressource demandée depuis les palettes non réservées (`[Rangement] PalettesReservees`).
- Journal : « [Palettes] Palette (n) n'accepte plus que : … ».

## AI 0.19.0 — Trajets sans zigzags
- Cause : le terrain de marche ne relie chaque case qu'à ses 4 voisines et la longueur se compte en pas de grille : une diagonale devient un escalier et tous les escaliers « coûtent » pareil → zigzags.
- Correctif : après la conversion du chemin (`PathUnroll.ConvertVoxelListToPath`), chaque coin d'escalier sur terrain plat devient une diagonale, si l'autre coin est une case de marche libre reliée normalement (jamais à travers l'angle d'un mur). Réglage `[Deplacements] LissageDiagonales`.

## AI 0.19.1 — Réparation visible chez l'autre joueur
- Bug du jeu d'origine : `PlacedBlockDamageReceiver.currentHpChanged` (rappel de la SyncVar des points de vie d'un bloc) n'applique l'aspect que si `_ready`, drapeau mis à vrai par le premier changement → le premier changement est avalé. Chez le client, un bloc abîmé avant son arrivée et réparé d'un coup restait fissuré.
- Correctif : `_ready` mis à vrai avant le rappel dès que le bloc est connu. À installer sur les deux PC.

## AI 0.19.2 — Fidélité à la tâche
- Cause : à chaque fin d'action (un bloc creusé, posé…), le Bricktron re-note les tâches. Chaque ouvrier présent coûte -1 (lui compris) et le bonus « tâche actuelle » ne vaut que +1 (+2 pour Bâtir) : à priorité égale il part dès qu'une autre tâche a un ouvrier de moins.
- Correctif : bonus « tâche actuelle » porté à 6 pour toutes les tâches du joueur (`[Priorites] FideliteALaTache`). Les priorités restent respectées.

## AI 0.19.3 — Bricktrons immobiles
- Cause principale (journal de la partie) : la « garde des matériaux » (8 s) immobilisait les Bricktrons chargés des dizaines de fois par minute sans jamais déboucher sur une livraison (« 0 livraison directe autorisée », blocs inaccessibles chargé). Supprimée (`GarderMateriauxSecondes` ignoré).
- Palettes réservées : l'objet ramassé change d'identité quand les ressources s'empilent → le transport était abandonné (0 apporté, 7 abandons). On vérifie maintenant ce que l'ouvrier porte.

## AI 0.19.4 — Bricktrons chargés : arrêts et à-coups
- Cause probable : un Bricktron chargé ne peut pas escalader (Interaction.CanClimb) ; son chemin, qui doit contourner par des pentes/escaliers, explore beaucoup plus de cases. Le jeu n'en calcule que 160 à 400 par image (AutonomyStatus.PathfindingBudget → SearchPathRequest.SearchPerUpdate) et le Bricktron attend sur place pendant le calcul.
- Correctif : budget par image ×4 pour les Bricktrons chargés (`[Deplacements] CalculCheminChargeMultiplicateur`).
- Mesure : toutes les 2 minutes, le journal compare les calculs de chemin libres/chargés (réussite, durée en images, cases explorées).

## AI 0.19.5 — Calcul des chemins accéléré (mesuré)
- Mesure 0.19.4 sur une partie : 150-330 calculs de chemin par 2 min, durée moyenne 51 à 149 images (max 1009 ≈ 16 s) pour seulement 150-425 cases explorées ; aucun calcul « chargé » (les ouvriers peuvent escalader chargés : hypothèse 0.19.4 fausse). Le Bricktron attend sur place pendant le calcul → arrêts, à-coups, pour tous.
- Causes : budget de 160-400 cases par mise à jour du Bricktron, et l'amélioration du chemin ne fait qu'une étape (un niveau de détail) par mise à jour.
- Correctif : budget ×4 pour tous les Bricktrons (`CalculCheminMultiplicateur`), jusqu'à 8 étapes d'amélioration enchaînées par mise à jour (`EtapesAmeliorationParMiseAJour`).

## AI 0.19.6 — Calcul des chemins sans attente
- Mesure 0.19.5 : 50-73 images par calcul en moyenne malgré un budget suffisant pour tout calculer en un tour → le temps vient des attentes : WorkLoop/ImproveLoop commencent chaque tour par Node.WaitForTicks(1), et un Bricktron n'est mis à jour qu'environ toutes les 15-25 images.
- Correctif : WorkLoop/ImproveLoop remplacés par Node.WaitForCondition (calcul dans la même mise à jour, nouvelle attente seulement si pas fini). Réglage `[Deplacements] CalculCheminSansAttente`.

## AI 0.19.7 — Journal des arrêts en marche
- Diagnostic « ils buggent devant les escaliers avec leur ressource » : toutes les 2 min, arrêts en marche (≥ 2 s sans bouger en suivant un chemin) et chemins bloqués (Locomotion4.PathBlockedAt), avec part chargés / sur marche ou pente / en escalade / autre Bricktron à moins d'1 m, et les 3 cases les plus touchées. Réglage `[Deplacements] JournalDesArrets`.

## AI 0.20.0 — Escaliers étroits et stockage en hauteur
- Croisement : un Bricktron bloqué par le même allié depuis 0,7 s le traverse (LocomotionMovementState.CanPassThroughBlocker, réservé d'origine à certaines professions) au lieu d'attendre puis de recalculer. `[Deplacements] AttenteAvantCroisement`.
- Palettes du bas d'abord : KnowledgeUtility.StorageDistance + 3 par bloc de dénivelé (`[Rangement] PenaliteHauteurParBloc`) ; ex. blueprint « Stackable storage Spiral stairs » (20 palettes, un colimaçon d'une case).

## AI 0.20.1 — Diagnostic des blocages
- Mesure 0.20.0 : 40 puis 100 « chemins bloqués » / 2 min, 80-83 % chargés, presque tous sur la même case (521,165,487 : 21 puis 32+13 fois) ; autre Bricktron à moins d'1 m seulement 5-36 % → ce n'est pas surtout un embouteillage. Calcul des chemins : 22-35 images en moyenne (contre 50-150 avant).
- Le journal donne maintenant l'origine de chaque blocage (méthode du jeu qui l'a déclenché, dénivelé du pas suivant) et le relevé des blocs autour de la case la plus touchée.
- Escaliers : recherche d'Affiliation.IsAllied corrigée (correspondance ambiguë).

## AI 0.20.2 — Bricktrons coincés (SnapToFloor)
- Mesure 0.20.1 : jusqu'à 1947 « chemins bloqués » / 2 min, dont ~1800 venant de Locomotion4.CheckSnapToFloor (le pas suivant tombe sur une case sans sol praticable : le jeu déclare le chemin bloqué à chaque image), groupés sur 1-3 cases à l'intérieur d'une construction en cours (85 % avec d'autres Bricktrons à moins d'1 m). Calcul des chemins : 5 à 35 images en moyenne.
- Dégagement : 20 échecs SnapToFloor en moins de 3 s → replacé sur la case libre la plus proche (Locomotion4.GetNearestFreePosition). `[Deplacements] DegagerBricktronsCoinces`.
- Journal : part des blocages sur une diagonale lissée (pour vérifier que le lissage n'y est pour rien).

## AI 0.20.3 — Lissage en diagonale désactivé (cause des à-coups)
- Mesure 0.20.2 : 150-590 blocages / 2 min, 89-100 % sur une case d'une diagonale lissée ; origine principale LocomotionWalkableCycleState.Move (pas refusé puis délai dépassé).
- Cause : LocomotionMovementState.IsWalkable/IsNavigatable vérifient PathNodeRegistry.PermissionVers(case occupée, case suivante), qui ne connaît que les 4 voisines → une diagonale est « vide » → le pas est refusé, le Bricktron attend, le jeu recalcule le chemin… lissé de nouveau → boucle.
- Lissage désactivé par défaut (nouvelle clé `LissageDiagonales2`, l'ancienne est ignorée). Dégagement : 9 + 1 + 8 Bricktrons replacés pendant la partie. Croisements : 100-160 / 2 min depuis la correction d'IsAllied.

## Diag 0.13.0 — Chargement et rythme de l'IA
- Lua lent : la description fichier:ligne ne plantait plus (Script.GetSourceCode inexistant → m_Sources ; première instruction sans source → on regarde les suivantes).
- Pendant un appel Lua de plus de 150 ms : les rappels C# appelés depuis Lua les plus coûteux (temps cumulé, nombre d'appels, méthode C#) — pour trouver ce qui fige le chargement (≈ 7 s dans LevelReady, ≈ 9 s avant).
- [Rythme] toutes les 2 min : images/s, ticks d'IA/s (FixedUpdate, là où les Bricktrons décident), fixedDeltaTime, images par décision.

## Diag 0.13.1 — Mesures du 2 déc. au soir et détail des appels Lua imbriqués
- Rythme de l'IA : 41-50 ticks/s (fixedDeltaTime 0,02 s), 114-288 images/s → une décision toutes les 2 à 7 images : rien à gagner en accélérant le rythme (point 6 abandonné).
- Chargement : 1,5 s dans invasion_ui.lua:350 (LoadTaskbarMenu → GS_Taskbar:LoadMenu, menu principal du jeu) ; 6,1 s dans serverside.lua:57 (LevelReady → messages serveur → clientside OnReady → LoadAllMenus : menus Scoreboard et Modal du mode Invasion) ; un gel de 7,5 s non attribué juste avant.
- Les appels Lua imbriqués de plus de 100 ms sont maintenant détaillés (profondeur, fichier:ligne) pour trouver le menu ou le morceau de menu qui coûte.

## Perf 0.6.1 / Diag 0.13.2 — Chargement (mesures du 3 déc.)
- Gel de 9,6 s après « GamemodeLoaded » : tas plein (2024 Mo utilisés sur 2210) → 2 passages complets du ramasse-miettes (avec 1,29 million de références faibles Lua à traiter). Perf : taille initiale du tas automatique selon la RAM (`TasMinimalMo2` : 3584 Mo dès 24 Go, 2560 dès 12 Go, sinon 2048).
- 7,1 s à « LevelReady » : message.lua:208 (_OnServerMessage) → OnReady → LoadAllMenus (Scoreboard 1,1 s côté Lua ; le reste hors Lua, dans la construction C# des menus). 2,2 s au chargement de l'interface : LoadTaskbarMenu → require du menu principal.
- Diag : chronométrage de la construction des menus (LuaMenu.LoadMenuTable/ReadMenuTable/CopyMenuTable/AddPanels/AddMenus/AddHookConnections, LuaMenuComponent.Load/AddToTable).

## Diag 0.13.3 — Mesure du 3 déc. (19h45) et détail de la construction des menus
- Perf 0.6.1 : tas porté à 3808 Mo au démarrage ; plus de gel « ramasse-miettes » de 9,6 s (GC +0). Mais deux gels de ~7,3 s restent, tous deux dans LuaMenu.LoadMenuTable (7129 ms à GamemodeLoaded, 6866 ms à LevelReady) ; LoadUI : 2 s (ReadMenuTable).
- Diag : pour chaque LoadMenuTable > 500 ms, nom du menu et répartition code Lua / Object.Instantiate / reste.

## Diag 0.13.4 — Où passe le « reste » de la construction des menus
- Mesure 0.13.3 : « LUI/Menus/GameMenu.lua » 7183 ms (Lua 1037 ms / 81 463 appels, Instantiate 607 ms / 15 366, reste C# 5539 ms) ; menu modal de LevelReady 6992 ms (Lua 456 ms, Instantiate 1200 ms / 9627, reste 5336 ms).
- Ajout : temps cumulé, pendant la construction, des opérations candidates (BuilderUtility.*Tree, LuaWidget.Lua_Init/Lua_SetHandle, LayoutRebuilder, SetParent, SetActive, AddComponent, Text, GetComponent…).

## Perf 0.7.0 / Diag 0.13.5 — Construction des menus
- Mesure 0.13.4 (menu principal 8,1 s ; dialogues 6,3 s) : BuilderUtility.Instantiate 4,7 s / 3,7 s (dont Object.Instantiate 1,4 s / 0,4 s), Transform.SetParent 1,4 s / 1,3 s (30 732 / 19 254 appels : 2 par élément), RefreshTree 1,7 s / 0,8 s, SetActive 0,9 s / 0,8 s.
- Cause identifiée : Factory.ReparentToDefault, à chaque objet créé, recalcule le chemin complet du dossier par défaut (FullPath) et y range l'objet en conservant sa position monde, juste avant que le menu le range ailleurs.
- Perf : rangement rapide (chemin vérifié une seule fois, SetParent(parent, false) quand le dossier est à l'origine — résultat identique). `[Chargement] RangementRapideDesObjetsCrees`.
- Diag : détail ajouté (ReparentToDefault, InitializeGO, OnGameObjectInstantiated, BasePanel.Request/Release, FullPath).

## Perf 0.7.1 / Diag 0.13.6
- Mesure Perf 0.7.0 : aucun gain (menu principal 8213 ms, dialogues 6530 ms) ; Transform.SetParent toujours ~1,4 s : le coût vient du rangement DANS le menu (ParentToTrs), pas du dossier par défaut. Bug : le contrôle « dossier vérifié » ne gardait qu'un dossier ; deux usines alternaient → 1 800 lignes de journal. Corrigé (un contrôle par dossier).
- Nouvelle piste : BasePanel.Release = 2,8 s par menu (15 366 / 9 627 appels) alors qu'elle ne fait que détruire l'instance précédente → les menus auraient déjà des instances (construits deux fois ?). Diag : Object.Destroy/DestroyImmediate et BasePanel.get_BaseInstance chronométrés.

## Perf 0.8.0 — Menus : éléments gardés au lieu d'être détruits et recréés
- Mesure Diag 0.13.6 : Object.Destroy = 2783 ms (10 609 appels) pour le menu principal, 2911 ms (7 906) pour les fenêtres de dialogue. Cause : BaseMenu.OpenSelf → BuilderUtility.InstantiateTree avec InstantiateOnlyIfMissing codé à false → chaque élément existant est détruit puis recréé.
- Perf : InstantiateOnlyIfMissing → true (les éléments existants sont gardés, puis rangés/réinitialisés/rafraîchis comme d'habitude). `[Chargement] GarderLesElementsDesMenus`.

## Perf 0.8.1 — Mesure 0.8.0 et rangement des éléments gardés
- Mesure Perf 0.8.0 : menu principal 7,5 s → 3,2 s, fenêtres de dialogue 7,2 s → 2,2 s ; gels de chargement 7,8 s + 7,6 s → 3,3 s + 2,6 s.
- Reste notable : fenêtres de dialogue, BasePanel.ParentToTrs → SetParent 1,26 s alors que les éléments gardés sont déjà sous le bon parent. Perf 0.8.1 saute ce SetParent quand le parent ne change pas.

## AI 0.21.0 — Échelle : aspect et usage
- Données du journal : le plan « grand tableau » fait 1×2 cases (fantome en 0 et +1), s'appuie sur 2 cases de mur derrière lui (mainSupportReq en x-1), avec WallFitterV2 (s'oriente tout seul contre le mur). On garde cette base : pose contre n'importe quel mur, une seule case de mur suffit (0.17.1), empilable.
- Aspect : montants carrés trapus, 3 barreaux par bloc, proportions calculées sur la taille de l'objet, texture du bois de la palette (mêmes coordonnées de texture) → même bois que le reste du jeu.
- Coût : 2 « planche simple » (au lieu du coût du grand tableau), journalisé.
- Usage : les Bricktrons grimpent 2× plus vite le long d'une échelle (`[Echelle] VitesseEscalade`). Constat : toutes les professions peuvent déjà grimper chargées (Profession.CanClimbWithLoad = vrai), l'ancien avantage « grimper chargé » n'apportait rien.

## AI 0.21.1 — Échelle : corrections d'après la capture
- Capture du 5/12 : échelle trop petite (≈ 1 case au lieu de 2), montants noirs, et l'image du tableau visible entre les montants.
- Le maillage est maintenant construit sur la boîte de sélection de l'objet (ses 2 cases) au lieu du maillage du tableau, plaqué contre le mur (côté trouvé grâce au décalage du tableau), largeur 80 % d'une case.
- Tous les autres maillages (cadre, toile) sont vidés, pas seulement masqués.
- Faces : sens et normales recalculés après le changement de repère (plus de double face qui assombrissait le bois).

## AI 0.21.2 — Échelle : diagnostic de pose en hauteur et bois
- Capture : forme correcte, mais échelle construite noire, plans empilés avec des trous, et les échelles du haut jamais construites. Journal : coût bien passé de « 1 planche + 1 tissu » à 2 planches.
- Cause probable des échelles du haut : un ouvrier doit se tenir dans une des cases « accès » du tableau (devant, côtés, dessous) ; sur une falaise elles sont dans le vide, et dessous il y a l'échelle précédente.
- Diagnostic ajouté : cases de la structure construite (passage possible ou non), taille de la boîte et du maillage, zone de texture de la palette. Couleurs de sommet blanches (shaders du jeu), bois pris sur le premier triangle de la palette.

## AI 0.22.0 — Échelle : grosse, arrondie, en bois, empilable et passable
- Journal 0.21.2 : la structure construite du tableau OCCUPE ses 2 cases (« occupy ») → personne ne peut passer, grimper ou se tenir devant l'échelle pour construire celle du dessus ; boîte de sélection 1,5 de haut (le tableau) alors que l'objet fait 2 cases ; zone de texture de la palette prise sur un triangle de ferrure (noir).
- Cases de l'échelle construite libérées (occupy/obstacle retirés).
- Nouveau modèle construit dans l'espace de l'objet : pile 2 cases de haut (plus de trou entre échelles empilées), 0,84 de large, montants et barreaux octogonaux (arrondis, low poly), décollée du mur de 0,13.
- Bois : attributs (texture, 2e coordonnées, couleur) de la PLUS GRANDE face de la palette (une planche), journalisés.

## AI 0.22.1 — Échelles en colonne
- Journal 0.22.0 : cases de l'échelle construite bien libérées (plus d'« occupy »), mais les plans du dessus restent sans ouvrier : leurs cases d'accès (devant, côtés, 2 dessous) sont dans le vide.
- Accès ajoutés au plan : devant le mur jusqu'à 10 cases plus bas (colonne de 5 échelles construite depuis le sol) et sur le dessus du mur derrière le haut de l'échelle (depuis le sommet).

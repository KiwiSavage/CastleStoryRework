# Météo : pluie, orage, neige, brouillard (proposition)

Statut : **proposition** à valider par l'utilisateur (voir « Questions ouvertes »). Nouveau plugin de contenu **Meteo**
(`fr.kiwisavage.castlestoryrework.meteo`, version 0.1.0). Choix validé à l'implémentation : le plugin est **autonome**, sans
dépendance à l'IA (ni `[BepInDependency]` ni référence à sa DLL) ; il s'installe seul ou avec les autres mods. Demande de l'utilisateur du 13/12/2026 (`docs/ROADMAP.md`, « Nouveau mod : météo »).

## Problème / objectif joueur
Aujourd'hui, le ciel de Castle Story ne change qu'avec l'heure : soleil, crépuscule, nuit, aube. Une partie de deux heures
garde toujours la même ambiance. L'utilisateur veut un ciel qui vit : une averse qui arrive, un orage la nuit, la neige
sur une carte d'hiver, le brouillard du matin au-dessus des îles.

Ce que le joueur doit ressentir :
- **Avant** : un décor figé, de belles îles, mais un temps toujours au beau fixe.
- **Après** : il voit le temps changer **progressivement**. Le ciel s'assombrit, les premières gouttes tombent, puis
  l'averse passe. Il peut en tenir compte sans se faire punir : sous la neige, ses Bricktrons avancent un peu moins
  vite, et les lanternes s'allument pendant l'orage. Un bandeau discret annonce chaque changement et son effet.
  Rien ne détruit son château et rien ne l'oblige à changer son plan de construction.

Principes : lisibilité (on comprend tout de suite quel temps il fait, et l'effet est annoncé), contrôle indirect
inchangé (pas de nouvel ordre), effets doux et réglables, et rien du tout si on désactive le plugin.

**Le cycle jour/nuit existe déjà dans le jeu et reste le maître.** La météo n'en est pas une nouveauté et ne le
remplace pas. C'est une **couche posée par-dessus** : elle lit l'heure du jeu pour choisir et doser ses phénomènes
(brume au lever du jour, orages plus fréquents et plus sombres la nuit, neige plus pâle à midi), et elle module la
lumière **que le jeu vient de calculer pour cette heure**, sans jamais écrire l'heure, la pause ni les couleurs
synchronisées par le réseau. Voir « Branchements sur le cycle jour/nuit existant ».

## Comportement d'origine (sources) : ce que le jeu offre déjà

### Cycle jour/nuit, ciel, lumière
- **`Journee`** (singleton `Journee.instance`, MonoBehaviour, `Assembly-CSharp-firstpass`, non décompilé) : heure
  `Heure` (0-24), `IsDayTime`, `SunOrbit.BiasedElevation`, `SunElevationLimits`, pause, `Update` (393 octets d'IL),
  `EnvoyerAuSoundEngine`, `lua_ambientColor` (lecture/écriture de la couleur ambiante), `lua_ForceUpdateTime`
  (`notes/map/Assembly-CSharp-firstpass.tsv:25155-25186`). On peut l'atteindre par Harmony et par réflexion.
- L'heure découpe la journée en **aube** (5,6-6,6 h), **jour**, **crépuscule** (17,5-18,5 h) et **nuit** (18,5-5,6 h), avec
  les évènements Wwise `Time_Dawn`, `Time_Day`, `Time_Dusk` et `Time_Night` (`notes/decompiled/firstpass-full/Brix.Engine.Loop/MusicLoop.cs:21-55`).
  On peut s'en servir pour lier la météo à l'heure.
- **Synchronisation réseau de l'heure** par l'hôte : `UNetJourneeSync` (`NetworkHeure`, `NetworkPause`,
  `NetworkAtmosphereColor`, `tsv:26036-26059`). Le jeu ne synchronise que l'heure et la couleur d'atmosphère. Aucune
  météo n'existe.
- Côté Lua, `Skybox.dayLengthFactor`, `nightLengthFactor`, `dayPause`, `dayTime`, `Skybox.Sun.SunElevationLimits` et
  `Skybox.Atmosphere:UpdateAtmosphere()` sont réglés par chaque mode (`Info/Lua/Gamemodes/invasion/clientside.lua:87-98`,
  `Info/Lua/TestMovieSidebar.lua:63-81`). Les préréglages « Lights out » imposent une nuit permanente (`startingTimeOfDay 0`,
  `pauseTimeOfDay true`, `sunElevationMin/Max 0` : `Info/Lua/Gamemodes/invasion/Presets/invasion_lightsout_…json:28-35`).
- **Nuages** : `Brix.Game.Components.Skybox.Clouds` dispose de `AppliquerVent`, `AppliquerLoopage` et `BrixSlowUpdate`
  (`tsv:22118-22128`), et `Brix.Legacy.CloudsColor.Update` (`tsv:30428-30429`) gère leur couleur. Le jeu a donc déjà
  une notion de **vent** pour les nuages. **Lumière** : `Brix.Legacy.Sunlight` (`SetBrumeDistance`, `InterpolateCouleurs`,
  `tsv:30444-30448`), `Brix.Skybox.SkyboxLighting.Update`, `MoonLightIntensity`, `SunGlow`, `SunGain` (`tsv:32482-32508`).
  Le ciel est rendu à part (`SkyboxCameraDrawer`, `tsv:22143-22149`).
- **Lanternes la nuit** : `ActivateAtNight.BrixSlowUpdate` allume une `Light` quand `SunOrbit.BiasedElevation < 0,5`
  et règle son intensité entre les seuils 0,5 et 0,4, alliés seulement (`notes/decompiled/firstpass-full/ActivateAtNight.cs:10-37`).
  C'est un point d'accroche simple pour « les lanternes s'allument pendant l'orage ».
- **Brouillard de rendu** : le post-traitement Unity du jeu contient `FogComponent`, actif seulement si `RenderSettings.fog`
  est vrai et si le G-buffer est disponible (rendu différé). Il lit `fogColor`, `fogDensity`, `fogStartDistance` et
  `fogEndDistance` (`notes/decompiled/firstpass-full/UnityEngine.PostProcessing/FogComponent.cs:22,44-49`). Personne
  n'a encore vérifié si le jeu active ce brouillard ni si ses shaders « Castle Story/… » en tiennent compte (voir Risques).
- **Biome de la carte** : `GameParam.GetBiomeType()` renvoie `Green`, `Desert` ou `Winter` (`notes/decompiled/firstpass-full/GameParam.cs:470-490`),
  aussi visible en Lua (`GetBiomeName()`, `Info/Lua/LUI/Menus/WorldEditor/WeTerrainBrushSettingsMenu.lua:341-345`).
  On peut donc limiter la neige aux cartes d'hiver.
- **Qualité graphique** : `Neo.terrainLodQuality` et `NatureLodManager.QualityLevels` (Low/Medium/High/Extreme)
  (`notes/decompiled/firstpass-full/Brix.Engine.Environment.Configs/NatureLodManager.cs:12,216-259`), réglage
  `graphics.qualitySettings` (`Info/Lua/Data/OptionsData.lua:77-80`).

### Branchements sur le cycle jour/nuit existant
Le cycle du jeu tourne ainsi : `Journee.Update` fait avancer l'heure (`CurrentTime`, `daySpanTime`/`nightSpanTime`
réglés par `Skybox.dayLengthFactor`/`nightLengthFactor`, pause par `IsPaused`), positionne le soleil (`SunOrbit`,
`SunElevationLimits`) et prévient Wwise (`EnvoyerAuSoundEngine`) ; les composants du ciel lisent ensuite cet état à
chaque image ou en mise à jour lente : `Brix.Legacy.Sunlight.Update` (1 046 octets d'IL : couleurs du soleil et de
l'ambiante interpolées par `InterpolateCouleurs`, **distance de brume** `SetBrumeDistance`), `SkyboxLighting.Update`,
`CloudsColor.Update` (teinte des nuages), `MoonLightIntensity.BrixSlowUpdate`/`Apply` (lune, selon l'angle et
l'intensité du soleil), `SunGlow`/`SunGlowSpot`, `ActivateAtNight` (lanternes), `PropertyDriveByJournee` (propriétés
animées selon l'heure). L'hôte diffuse l'heure par `UNetJourneeSync` (`tsv:25155-25186, 26036-26059, 30428-30448,
32482-32508, 40717-40720`). Côté joueur, l'option graphique `fogOpacity` règle l'opacité du brouillard de guerre
(`Info/Lua/Data/OptionsData.lua:53-56`), et chaque mode peut fixer `moonlight` et `ambientColor`
(`invasion/config.lua:33-34`, idem sandbox, conquest, grabthegems).

| Élément du cycle existant | Utilisation par la météo | Lecture / écriture | Risque de conflit et parade |
|---|---|---|---|
| `Journee.instance.CurrentTime` / `Heure`, `IsDayTime` | facteurs horaires du tirage, dosage du rendu (§ 3, § 5) | lecture seule | aucun |
| `Journee.IsPaused`, `PausedByWorldEditor` | figer la météo, ne rien faire dans l'éditeur | lecture seule | aucun |
| `SunOrbit.BiasedElevation` | savoir s'il fait nuit (< 0,5, même seuil qu'`ActivateAtNight`) pour plafonner l'assombrissement et durcir les orages nocturnes | lecture seule | aucun |
| `Sunlight.Update` (soleil + ambiante) | suffixe : multiplier par `1 - k × intensité` la couleur que le jeu vient de calculer pour l'heure | écriture **après** le jeu, à chaque image | le jeu réécrit la valeur à l'image suivante, donc aucun cumul ni dérive ; plugin coupé = valeur du jeu |
| `Sunlight.SetBrumeDistance` | brume au lever du jour et brouillard : rapprocher la brume **existante** du jeu (piste prioritaire, avant `RenderSettings.fog`) | écriture, valeur d'origine retenue et rendue | si le jeu la recalcule chaque image, la réappliquer en suffixe |
| `CloudsColor.Update` | nuages plus gris sous la pluie et l'orage | suffixe sur la couleur | idem |
| `MoonLightIntensity.Apply` | orage de nuit : la lune est voilée (× 0,6 au plus), d'où une nuit plus sombre mais pas noire | suffixe | plafond de nuit (§ 3) |
| `ActivateAtNight.BrixSlowUpdate` | lanternes allumées sous l'orage de jour | suffixe | à la fin de l'orage, le jeu reprend sa règle |
| `UNetJourneeSync` (heure, couleur d'atmosphère) | **jamais touché** ; la météo a son propre message (n° 9432) | aucun | aucun |
| `Skybox.dayLengthFactor`, `dayPause`, `lua_ambientColor`, `lua_time` (Lua des modes) | **jamais écrits** : ce sont les réglages du mode et des préréglages | aucun | aucun |

Conséquences pour le joueur : à heure égale, un orage à midi rend une lumière d'après-midi grise ; le même orage à
minuit voile la lune et rend la nuit plus noire (dans la limite du plafond), avec des éclairs bien plus visibles. Le
lever et le coucher du soleil, la durée des journées, les sons `Time_*` et les lanternes du soir restent ceux du jeu.

### Particules
- Effets du jeu (`notes/decompiled/firstpass-full/Brix.External.Factories/EffetsParticules.cs:5-29`) : `Dust`, `Leaves`,
  `PillarOfSmoke`, `Explosion`, `BreakStones`, `BreakBlueCrystal`, `WoodParticles`… Le jeu n'a **ni pluie ni neige**.
  `Leaves` (feuilles) et `Dust` (poussière) peuvent servir aux rafales de vent.
- Le projet crée déjà des `ParticleSystem` et des `Light` par code : `ApparenceMagique.Eclat` reprend la matière des
  particules de `BreakBlueCrystal`, avec repli sur `Particles/Additive` (`mods/Magique/ApparenceMagique.cs:341-387`),
  `PortailArche.cs:393`, `CristauxLueur.cs:69,97`. Limite connue : « le shader additif du jeu ignore la transparence »
  (`docs/CHANGELOG.md:282`). Les gouttes devront donc être fines et peu lumineuses, ou utiliser une matière à
  transparence si le jeu en contient une.

### Sons (Wwise)
- Banque `StreamingAssets/Windows/SoundbanksInfo.xml` : **aucun évènement de pluie, de tonnerre ou d'orage**. Le dossier
  ENVIRONMENT contient `ENV_Island_Ambiance`, les grappes (`ENV_Tree_Cluster`, `ENV_Iron_Cluster`…) et les quatre
  `Time_*` (`SoundbanksInfo.xml:2256-2267, 2542-2545`). `Catapult_Wind` (l. 2176) correspond au remontage de la
  catapulte, pas au vent. Pour un grondement, on peut détourner `Explosion` (l. 2268) ou `Bomb_Explode` (l. 2075).
- **Vent : il existe déjà dans le jeu** (précision de l'utilisateur, 13/12/2026). Il fait partie de l'ambiance
  `ENV_Island_Ambiance`, lancée par `Brix.Audio.Environment.EnvironmentSoundManager` (l. 482). Deux paramètres Wwise la
  règlent : `ENV_Island_Distance` (l. 217 et 483, distance à l'île) et `ENV_Island_Mass` (l. 484). Piste V1 : pendant un
  orage, une pluie forte ou du vent, la météo relève `ENV_Island_Distance` (postfix après le calcul du jeu, par
  `SoundEngine.SetParam`) pour renforcer le vent, avec un retour progressif à la valeur du jeu. Diagnostic à faire :
  confirmer en jeu quel paramètre fait monter le vent, et dans quelle plage.
- Le jeu joue ses sons par `SoundEngine.Play("Nom", gameObject)` (`FurnaceEffects.cs:28`, `MusicLoop.cs:42-51`).

### Feu
- Il n'y a **aucun incendie** : pas de composant de feu, de brûlure ni de propagation (aucune classe `Fire`/`Burn`/`Flame`
  dans `tsv`, aucune occurrence dans les Lua). Les seuls « feux » sont visuels : `FurnaceEffects`
  (`BurnForSeconds`, particules, `notes/decompiled/firstpass-full/FurnaceEffects.cs:16-50`), `ForgeEffects.Fire`
  (`tsv:20729`), les lanternes (`LanterneScript`, `tsv:21791-21793`). Les idées « la pluie éteint les feux » et
  « la foudre met le feu » n'ont donc **rien sur quoi s'appuyer** : il faudrait créer un système d'incendie complet.

### Cultures, nourriture
- **Aucune agriculture** : pas de champs, de cultures, de nourriture ni de faim. Les ressources sont la pierre, le bois,
  le fer, le cristal, le verre, la fibre et l'argile (`notes/decompiled/firstpass-full/Brix.External.Factories/RawResources.cs:5-21`).
  Aucun effet sur les cultures n'est donc possible.

### Déplacement, vision, Corruptrons
- **Vitesse** : `Locomotion4` a des propriétés `WalkSpeedMperS` et `RunSpeedMperS` avec accesseurs en lecture et en
  écriture (`tsv:16549-16553`, corps non décompilé). La locomotion s'exécute chez l'hôte (`docs/design/portail-ordre.md`,
  « Comportement d'origine »).
- **Vision** : `LocalFactionVision` est un composant réseau (`OnSerialize`, `OnRebuildObservers`, `UpdateHostVisibility`,
  `tsv:21797-21833`), `LineOfSightRange` est utilisé par le rendu du brouillard de guerre (`notes/decompiled/firstpass-full/FogOfWarRenderer.cs:127,204-217`),
  `GeneralRules.FogOfWarDistance` (`tsv:26379-26380`), `Faction.hasGlobalFogVision` (`tsv:24857-24955`). La détection des
  ennemis par l'IA passe par `Labor.GetClosestEnemies(vigilanceRadius)` (`notes/decompiled/types/Labor.cs:792-795`).
  Réduire la vue touche donc à la fois le réseau, l'IA et le brouillard de guerre : c'est un effet lourd.
- **Invasion** : les vagues partent sur une **minuterie** (`waveDuration` 480 s, `invasion/config.lua:5-8` ;
  `_InvasionTrack`/`NextWave`/`DoWaveSpawns`, `invasion/invasion.lua:59-147,177-236`), pas sur la nuit. Le budget
  d'une vague se calcule en `invasion.lua:185,232-233`, chez le serveur seulement (`if IsServer()`, l. 178).
- **Messages réseau** : en Lua, le serveur envoie des messages par `Hooks.Invoke(hk_OnServerMessage, {t})`
  (`invasion/message.lua:40-63`). En C#, le plugin Logistique a déjà son propre message UNet (n° 9431, `MessageBase`
  écrit à la main, `NetworkServer.SendToAll` / `RegisterHandler`, `mods/Logistique/BrouetteNet.cs:14-88`). C'est le
  modèle à reprendre pour la météo.

### Bilan de faisabilité

| Élément | Ce qui existe | Faisabilité |
|---|---|---|
| Assombrir ciel et lumière | `Journee`, ambiante `lua_ambientColor`, lumière du soleil, `CloudsColor` | élevée (suffixe sur `Sunlight.Update`, relatif à l'heure du jeu) |
| Pluie, neige (particules) | aucun effet du jeu ; particules par code déjà faites par le projet | élevée (visuel), moyenne pour la transparence |
| Éclairs (flash + trait) | lumières par code ; trait en `LineRenderer` additif | élevée |
| Brouillard | `RenderSettings.fog` + `FogComponent` (non vérifié en jeu) | moyenne (diagnostic d'abord) |
| Vent | `Clouds.AppliquerVent`, particules `Leaves`/`Dust` | moyenne |
| Vent | déjà dans l'ambiance du jeu (`ENV_Island_Ambiance`, paramètre `ENV_Island_Distance`) | élevée (à confirmer en jeu) |
| Sons pluie/tonnerre | absents de Wwise | faible avec Wwise ; moyenne avec un son généré par le code (à vérifier) |
| Bricktrons plus lents | `Locomotion4.Walk/RunSpeedMperS` | moyenne (hôte, méthode à valider) |
| Lanternes allumées sous l'orage | `ActivateAtNight` | élevée |
| Vue réduite par le brouillard | `LocalFactionVision`, `vigilanceRadius` (réseau + IA) | faible en V1 |
| Pluie qui éteint les feux | aucun système de feu | sans objet |
| Effets sur les cultures | aucune agriculture | sans objet |
| Vagues plus fortes par orage | budget Lua `invasion.lua:185,232` | moyenne (superposition Lua, hôte) |

## Comportement visé

### 1. Phénomènes (par ordre de priorité)

| # | Phénomène | Rendu | Effet de jeu V1 | Faisabilité |
|---|---|---|---|---|
| 1 | **Pluie** | gouttes étirées gris-bleu autour de la zone regardée, ciel et lumière assombris (-25 % au maximum), nuages plus gris, bruit de pluie (si son possible) | aucun par défaut (`RalentissementPluie` = 0 %) | élevée |
| 2 | **Orage** | pluie forte, assombrissement de -45 %, **éclairs** (double flash de lumière de 0,1 à 0,2 s + trait lumineux loin de la caméra), tonnerre décalé selon la distance, rafales (feuilles `Leaves`) | Bricktrons et ennemis **-10 %** de vitesse ; lanternes alliées allumées comme la nuit | élevée (visuel), moyenne (son) |
| 3 | **Neige** | flocons blancs lents qui ondulent, lumière plus froide (ambiante bleutée), peu d'assombrissement (-15 %) | **-15 %** de vitesse | élevée |
| 4 | **Brouillard** | brouillard de rendu blanc-gris qui commence derrière le point regardé, ambiante pâle ; surtout le matin | aucun en V1 (vue réduite : plus tard) | moyenne |
| 5 | Vent (plus tard) | nuages plus rapides (`Clouds.AppliquerVent`), feuilles ou poussière (`Dust` dans le désert) | aucun | moyenne |

Les valeurs d'assombrissement et de vitesse sont celles de l'intensité 1, à son maximum. Pendant une transition,
tout varie en proportion de l'intensité courante.

### 2. Machine à états
- Un seul phénomène à la fois, plus l'état **Clair** (le jeu d'origine).
- Chaque **épisode** suit les phases montée, plateau et descente. L'intensité passe de 0 à `I` (tirée entre 0,6 et 1 ×
  `IntensiteMax`) en `TransitionSecondes` (60 s par défaut), reste à ce niveau pendant le plateau, puis redescend à 0
  dans le même temps.
- On ne passe **jamais directement** d'un phénomène à un autre : il y a toujours une phase Clair entre deux. Seule
  exception : pluie → orage → pluie, qui se suivent en continu (l'orage « monte » à partir d'une pluie).
- L'horloge utilise le **temps de jeu** (`Time.time`). La météo suit donc la vitesse x2/x4 et s'arrête quand le jeu est en pause.

### 3. Rythme (valeurs par défaut)
- **Délai initial** : `DelaiInitialMinutes` = 5 min de ciel clair après le chargement (le temps d'installer sa base).
- **Ciel clair entre deux épisodes** : tiré entre 8 et 20 min, divisé par `Frequence` (1 par défaut).
- **Durée d'un épisode** (plateau, hors transitions) : tirée entre 0,5 × et 1,5 × `DureeMoyenneMinutes` (5 min par défaut).
- Il y a donc environ **un épisode toutes les 15 à 25 minutes de jeu**, soit 20 à 30 % du temps sous la météo.
- **Tirage du phénomène** : poids selon le biome, multipliés par un facteur horaire (lu sur `Journee.instance.Heure`).

| Biome | Pluie | Orage | Neige | Brouillard |
|---|---|---|---|---|
| Green (verdoyant) | 45 | 15 | 0 | 40 |
| Winter (hiver) | 5 | 0 | 65 | 30 |
| Desert | 15 | 25 | 0 | 0 (vent de sable plus tard) |

- Facteur horaire, calé sur les phases du jeu (`MusicLoop.cs:21-55`) : brouillard × 3 de la fin de nuit à la fin de
  l'aube (4 h à 9 h, « brume du lever du jour »), × 0,3 entre 12 h et 17 h ; orage × 1,5 du crépuscule à l'aube
  (17,5 h à 5,6 h). La pluie et la neige ne dépendent pas de l'heure. Un brouillard tiré le matin se dissipe de
  lui-même avant 10 h (fin du plateau avancée si besoin), comme une brume qui se lève avec le soleil.
- Si la journée est figée par le mode (`dayPause`), le facteur est celui de l'heure figée.
- Un phénomène désactivé dans F1 a un poids nul. Si tous les poids sont nuls, il fait toujours clair.
- `SelonBiome = false` : poids identiques partout (pluie 35, orage 15, neige 20, brouillard 30), pour avoir de la neige
  sur les cartes vertes.
- **Carte froide** (demande du 18/12, réglage `PluieDevientNeigeSurNeige`, vrai par défaut, hôte) : biome hiver, ou sol
  enneigé vu dans le niveau (sonde de l'hôte au point visé, une fois par seconde à moins de 60 blocs, indépendante des
  réglages d'affichage), même si le biome se dit vert ; sans effet si la neige est désactivée. Poids de
  l'hiver ; au tirage, la pluie devient de la neige et l'orage une neige forte (même intensité, pas d'éclairs sur la
  neige). Une pluie en cours au moment de la détection ne bascule pas : elle descend normalement (pas d'enchaînement
  vers l'orage) et l'épisode suivant est tiré froid. Forçages (F1, touche) et orages demandés par un autre mod non
  convertis. Une ligne `[Météo] carte froide : pluie → neige (raison : biome | sol enneigé)` par niveau.
- **Nuit permanente** (« Lights out », `pauseTimeOfDay` + soleil sous l'horizon) : la météo reste possible, mais
  l'assombrissement est **plafonné à -15 %** pour garder le jeu jouable dans le noir. Les éclairs restent visibles.

### 4. Modes et contextes
- Météo active en **bac à sable**, **conquête**, **invasion** et **Grab the gems**, chaque mode ayant son réglage.
- **Jamais** dans l'éditeur de cartes (`world_editor`), le tutoriel, l'île des crédits ni les menus. La météo démarre au
  signal « niveau prêt » (comme `MusicLoop`, `GameSignals.LevelReady`, `MusicLoop.cs:17`), toujours en Clair, puis
  s'éteint (retour instantané au Clair, lumières rendues) au déchargement.

### 5. Rendu, règles précises
- **Particules autour de la zone regardée** : une boîte de 60 × 60 blocs (pluie, neige) centrée sur le **point visé par
  la caméra** (rayon depuis la caméra jusqu'au sol, à défaut 40 blocs devant elle), recalée 4 fois par seconde. Les
  particules naissent 30 blocs au-dessus de ce point. La boîte grandit avec le zoom (× 1 à × 2) pour couvrir l'écran.
  Elles vivent dans l'espace du monde : elles ne glissent pas quand la caméra bouge.
- Au plus **1 500 gouttes** ou **800 flocons** à l'intensité 1 et à `DensiteParticules = 1`. La moitié en qualité de terrain
  Low/Medium (`Neo.terrainLodQuality`). Aucune particule si la caméra est à plus de 250 blocs du point visé (vue
  stratégique très haute) : il reste l'assombrissement et le son.
- **V1 : pas d'occlusion**. La pluie traverse les toits et les îles flottantes (pas de collision avec les voxels).
  Limite acceptée pour la V1 (voir questions).
- **Assombrissement** : appliqué **après** la mise à jour de lumière du jeu pour l'heure courante (suffixe Harmony sur
  `Sunlight.Update`, à défaut `LateUpdate` du plugin). On multiplie l'intensité de la lumière du soleil et
  `RenderSettings.ambientLight` par `1 - k × intensité`, avec une teinte (gris pour la pluie et l'orage, bleuté pour la
  neige). Le facteur est **relatif** à la lumière du jeu : l'aube, le crépuscule et la nuit gardent leur couleur, en
  plus terne. La nuit (`BiasedElevation < 0,5`), l'orage voile aussi la lune (`MoonLightIntensity`, × 0,6 au plus) et
  l'assombrissement total est plafonné à -35 % (-15 % en nuit permanente) pour que la base reste lisible. On ne touche pas aux valeurs
  réseau de `UNetJourneeSync`, et on n'appelle jamais `lua_ambientColor` en écriture. À l'arrêt (Clair, plugin désactivé,
  déchargement), le jeu reprend la main dès l'image suivante.
- **Éclairs** (orage seulement) : un toutes les 8 à 25 s au plateau. Le point de chute est tiré entre 60 et 200 blocs
  du point visé, dans un secteur visible de la caméra. Chaque éclair produit (a) un flash : une lumière directionnelle
  ajoutée à 0,8 d'intensité, en double impulsion de 0,08 s puis 0,15 s, désactivable (`EclairsFlash`, pour le confort
  et la photosensibilité) ; (b) un trait brisé (`LineRenderer`, 8 à 12 segments, matière additive des particules du
  jeu, `ApparenceMagique.Particules`) visible 0,25 s ; (c) le tonnerre, déclenché `distance / 340 × 0,3` s plus tard
  (raccourci pour rester lisible). L'éclair est **décoratif** en V1 : il ne touche rien.
- **Brouillard** : piste 1, la **brume du jeu** (`Sunlight.SetBrumeDistance`), rapprochée selon l'intensité puis
  rendue à sa valeur d'origine ; piste 2 si elle ne suffit pas, `RenderSettings.fog = true`, mode linéaire, `fogStartDistance` = distance caméra–point visé
  + 10 blocs, `fogEndDistance` = début + 150 blocs (intensité 0) jusqu'à début + 40 blocs (intensité 1). Le brouillard
  suit donc le zoom et la zone regardée reste toujours lisible. On restaure les valeurs d'origine du jeu quand il se
  dissipe. Si le diagnostic montre que le jeu n'en tient pas compte, repli sur un voile de particules lentes et pâles
  (« brume ») plus une ambiante pâle (voir Risques).
- **Son** (si le diagnostic l'autorise) : une boucle de pluie dont le volume suit l'intensité, et un tonnerre à chaque
  éclair. Volume réglable (`VolumeSons`). Voir la question ouverte 2 sur la source des sons.

### 6. Effets de jeu V1 (hôte)
- **Ralentissement** : vitesses de marche et de course × `(1 - r × intensité)`, avec r = `RalentissementNeige` (15 %),
  `RalentissementOrage` (10 %) ou `RalentissementPluie` (0 %). Il s'applique à **tous** les personnages (Bricktrons,
  Corruptrons, Minitrons…), pour rester juste. Il s'applique aussi sous un toit en V1 (règle simple, annoncée).
- Méthode recommandée : **suffixe sur les accesseurs en lecture** `Locomotion4.get_WalkSpeedMperS` et
  `get_RunSpeedMperS`, qui multiplie la valeur rendue. Aucune vitesse n'est écrite, donc rien ne peut rester dans une
  sauvegarde. Il faut d'abord vérifier en jeu que la locomotion lit bien ces propriétés et que Mono ne les inline pas
  (journal « [Météo] vitesse : accesseur lu n fois/s »). En repli : écriture par l'accesseur en écriture, avec la valeur
  d'origine retenue par Bricktron et rétablie avant chaque sauvegarde et à l'arrêt.
- **Constat à l'implémentation** : les accesseurs ne sont pas lus par la locomotion (elle lit directement
  `Movement.Walking.WalkSpeedMperS` / `Movement.Running.RunSpeedMperS`). C'est donc la méthode de repli qui est retenue :
  vitesses écrites, origines rétablies pendant la sauvegarde (`GameObjectSerializer.GetJsonGameState`), pendant les
  recalculs du jeu (`Occupation.OnJobChange`, `Profession.set_CharacterLevel`), à la fin de l'épisode, à l'arrêt et au
  changement de scène. Faute de l'un de ces crochets, le ralentissement est désactivé.
- **Lanternes sous l'orage** (`LanternesSousOrage`, local, visuel mais utile) : suffixe sur `ActivateAtNight.BrixSlowUpdate`.
  Si un orage est à plus de 50 % d'intensité, la lumière s'allume comme la nuit (mêmes règles d'alliés, intensité
  × l'intensité de l'orage). On rend la main au jeu à la fin de l'orage.
- La vue, le combat, la construction et les ressources ne changent pas en V1.

### 7. Annonces (bandeau)
Petit bandeau en haut de l'écran pendant 5 s, dans le style du bandeau des Bricktrons bloqués (`mods/AI/Bloques.cs`).
Il s'affiche au **début de la montée** et à la **fin de la descente**. Un seul à la fois. Désactivable (`Annonces`).

### 7 bis. Icône de météo (demande du 18/12)
Demande de l'utilisateur : « quand la météo altère le comportement des Bricktrons, il faudrait avoir une icône en haut à
droite de l'écran pour qu'au survol on puisse avoir la description du temps de la météo » (`MeteoIcone.cs`).
- **Quand** : tant qu'un effet de jeu est actif, c'est-à-dire un ralentissement (`MeteoEffets.Facteur < 1`, calculé chez
  un invité à partir du ralentissement reçu de l'hôte) ou des lanternes allumées sous l'orage. Brume et brouillard sont
  purement visuels et n'affichent pas d'icône. Apparition et disparition en fondu de 0,6 s.
- **Image** : 36 px dessinés par le code (aucun fichier), fond sombre arrondi au bord jaune du bandeau ; nuage et
  gouttes (pluie), nuage sombre et éclair (orage), flocon (neige), bancs horizontaux (brouillard).
- **Position** : à 12 px du bord droit et 76 px du haut, sous le bouton d'accueil (65 × 64) du menu du coin supérieur
  droit du jeu (`GS_TopMenu.lua`, `GS_TopCorner`, placé par un prefab : position exacte à confirmer en jeu) ;
  `IconeDecalageX` / `IconeDecalageY` dans F1 (section Interface).
- **Info-bulle au survol**, dans la langue du jeu : phénomène et intensité (faible < 0,4, modérée < 0,75, forte),
  « Les Bricktrons avancent X % moins vite. », « Les lanternes alliées s'allument comme la nuit. », puis « Fin dans
  environ N min. » (fin du plateau + descente). Chez un invité, la durée n'apparaît que pendant le plateau et la descente
  (l'hôte diffuse la fin du plateau, pas sa durée pendant la montée) ; météo forcée sur l'hôte : « pas de fin prévue ».
  Rien que des dessins (`GUI.DrawTexture`, `GUI.Box`) : aucun bouton, les clics passent au jeu.
- **Performance** : état relu 4 fois par seconde, texte refait seulement quand le phénomène, la classe d'intensité, le
  pourcentage, les lanternes, la minute restante ou la langue changent ; textures créées une fois.
- `IconeMeteo` (vrai ; jeu d'origine : aucune), réglage local.

Critères d'acceptation (icône) :
- I1. Sous la neige ou l'orage (ralentissement > 0), l'icône apparaît en fondu en haut à droite sans recouvrir le menu
  du jeu ; elle disparaît en fondu à la fin de l'épisode. Pluie avec `RalentissementPluie = 0` : pas d'icône.
- I2. Au survol : « Neige (forte) / Les Bricktrons avancent 15 % moins vite. / Fin dans environ N min. » (en anglais si
  le jeu est en anglais) ; sous l'orage fort, la ligne des lanternes s'ajoute.
- I3. Un clic sur la zone de l'icône agit sur le jeu comme si elle n'était pas là.
- I4. Ctrl+F7 (météo forcée) : « pas de fin prévue » ; invité : même icône et même pourcentage que l'hôte, durée absente
  pendant la montée.
- I5. `IconeMeteo` coupé : rien ; `IconeDecalageX = -100` : l'icône se décale de 100 px vers la gauche.
- I6. Aucune pointe de mémoire ni ligne d'erreur « [Météo] … icône » dans le journal.

### 8. Cas limites
- **Vitesse x4** : transitions et éclairs suivent le temps de jeu. Au plus 3 éclairs par seconde réelle (les suivants
  sont sautés) pour ne pas clignoter.
- **Pause** : tout se fige (particules en pause, pas d'éclair, son en sourdine).
- **Changement de qualité ou de densité dans F1** : appliqué à la prochaine recalée de la boîte (0,25 s).
- **`MeteoActive` passé à faux en pleine averse** : descente rapide en 3 s, puis plus rien (lumières rendues au jeu,
  vitesses normales, lanternes rendues).
- **Chargement d'une sauvegarde** : Clair, puis délai initial.
- **Caméra sous une île ou en vue « première personne »** (`MainCamera.FPSmode`, `TestMovieSidebar.lua:83-93`) : la boîte
  suit le point visé. Aucun traitement spécial en V1.
- **Brouillard de guerre** actif : notre brouillard s'ajoute à l'effet d'image du jeu (`FogOfWarRenderer`) sans le
  remplacer. Critère 9 : la zone reste lisible.

## Réglages (F1, plugin Meteo)
Clés et sections sans accents, comme les autres plugins (`Deplacements`, `Portails`). « Jeu d'origine » = pas de météo.
**H** = décidé par l'hôte en multijoueur ; **L** = local (chaque joueur).

| Section | Clé | Défaut | Jeu d'origine | Plage | Portée |
|---|---|---|---|---|---|
| `Meteo` | `MeteoActive` | `true` | `false` | bool | H (L pour l'affichage) |
| `Meteo` | `ModeBacASable` / `ModeConquete` / `ModeInvasion` / `ModeAutres` | `true` | `false` | bool | H |
| `Meteo` | `Frequence` | `1.0` | sans objet | 0.25 à 3 | H |
| `Meteo` | `DureeMoyenneMinutes` | `5` | sans objet | 1 à 20 | H |
| `Meteo` | `DelaiInitialMinutes` | `5` | sans objet | 0 à 30 | H |
| `Meteo` | `TransitionSecondes` | `60` | sans objet | 10 à 180 | H |
| `Meteo` | `SelonBiome` | `true` | sans objet | bool | H |
| `Meteo` | `PluieDevientNeigeSurNeige` | `true` | sans objet (pas de météo) | bool | H |
| `Phenomenes` | `Pluie` / `Orage` / `Neige` / `Brouillard` | `true` | `false` | bool | H |
| `Phenomenes` | `IntensiteMax` | `1.0` | sans objet | 0.2 à 1 | H |
| `EffetsDeJeu` | `RalentissementNeige` | `15` | `0` | 0 à 50 (%) | H |
| `EffetsDeJeu` | `RalentissementOrage` | `10` | `0` | 0 à 50 (%) | H |
| `EffetsDeJeu` | `RalentissementPluie` | `0` | `0` | 0 à 50 (%) | H |
| `EffetsDeJeu` | `LanternesSousOrage` | `true` | `false` | bool | L |
| `Rendu` | `DensiteParticules` | `1.0` | sans objet | 0 à 2 (0 = aucune) | L |
| `Rendu` | `Assombrissement` | `1.0` | sans objet | 0 à 1 | L |
| `Rendu` | `EclairsFlash` | `true` | sans objet | bool | L |
| `Rendu` | `VolumeSons` | `0.7` | sans objet | 0 à 1 | L |
| `Rendu` | `Annonces` | `true` | sans objet | bool | L |
| `Test` | `ForcerMeteo` | `Auto` | `Auto` | Auto, Clair, Pluie, Orage, Neige, Brouillard | H |
| `Test` | `ToucheMeteoSuivante` | `Ctrl+F7` | aucune | raccourci | H |
| `Test` | `JournalDetaille` | `false` | `false` | bool | L |

Descriptions F1 (extraits) :
- `MeteoActive` : « Pluie, orage, neige et brouillard passent de temps en temps, avec des transitions progressives.
  Désactivé (jeu d'origine) : ciel du jeu sans aucune météo. »
- `RalentissementNeige` : « Sous la neige, tous les personnages marchent et courent moins vite de ce pourcentage (à
  pleine intensité). 0 = jeu d'origine. En multijoueur, c'est la valeur de l'hôte qui compte. »
- `ForcerMeteo` : « Pour tester : impose un temps (transition de 5 s). Auto = météo normale. Hôte seulement. »
- `ToucheMeteoSuivante` : « Passe au phénomène suivant (Clair → Pluie → Orage → Neige → Brouillard → Clair), transition
  de 5 s. Hôte seulement ; chez un invité, affiche « Seul l'hôte décide de la météo. » »
- `EclairsFlash` : « Flash lumineux des éclairs. Désactiver si les flashs gênent : l'éclair reste visible, sans flash. »

Touches déjà prises par le projet : F1 (réglages), F8/F10/F11/F12 (Diag), Ctrl+F12 (rapport). D'où le choix de Ctrl+F7.

## Textes visibles
Bandeaux IMGUI du plugin. Anglais si le jeu est en anglais (même question que pour les autres bandeaux du projet).

| Usage | FR | EN |
|---|---|---|
| Début pluie | Il commence à pleuvoir. | It's starting to rain. |
| Début orage | Un orage éclate : les Bricktrons avancent un peu moins vite. | A storm breaks: Bricktrons move a little slower. |
| Début neige | Il neige : les Bricktrons avancent moins vite. | It's snowing: Bricktrons move slower. |
| Début brouillard | Le brouillard se lève. | Fog is rolling in. |
| Fin (tous) | Le ciel se dégage. | The sky is clearing. |
| Invité qui force | Seul l'hôte décide de la météo. | Only the host controls the weather. |
| Forçage | Météo forcée : {phénomène}. | Weather forced: {weather}. |

La mention de vitesse n'apparaît que si le ralentissement correspondant est supérieur à 0. Sinon, le bandeau s'arrête
avant les deux-points.

## Multijoueur, sauvegardes, performances
- **Multijoueur** : la météo est **décidée par l'hôte** (la partie solo est un hôte). L'hôte envoie un message UNet du
  plugin (**n° 9432**, à côté du 9431 des brouettes, même technique que `BrouetteNet.cs:14-88`) :
  `{ phénomène, intensité cible, phase, secondes restantes dans la phase, graine des éclairs }`. Il l'envoie à chaque
  changement de phase et toutes les 30 s pour les joueurs qui arrivent en cours de partie (moins de 40 octets). Chaque
  invité recalcule localement les transitions et tire les éclairs avec la même graine. Un léger décalage des éclairs
  est accepté (c'est décoratif).
  - **Poignée de main (message n° 9436)** : un invité qui a le plugin s'annonce à l'hôte (message vide, 2 et 12 s après
    le chargement, puis toutes les 20 s pendant 5 min, tant qu'il n'a pas reçu d'état). Chaque annonce part seule dans
    son paquet (`FlushChannels` avant et après) : un hôte sans le plugin jette le reste d'un paquet après un identifiant
    inconnu. L'hôte enregistre le gestionnaire dès que son serveur est actif (vérifié chaque seconde, le serveur étant
    recréé à chaque partie) et n'envoie l'état n° 9432 (`conn.Send`) qu'aux connexions annoncées, tout de suite à
    l'annonce puis comme ci-dessus. Les connexions sont suivies par objet et oubliées à la déconnexion.
  - Invité avec le plugin et hôte sans : **aucune météo** (ciel du jeu), journal « pas de météo de l'hôte » ; l'hôte
    journalise des « Unknown message ID » pour les annonces.
  - Hôte avec le plugin et invité sans : l'invité ne reçoit rien et voit le ciel normal. Il subit quand même le
    ralentissement, puisque la locomotion tourne chez l'hôte. 60 s après que sa connexion est prête sans annonce,
    l'hôte journalise « ne s'est pas annoncée en 60 s » et affiche le bandeau « un joueur n'a pas le plugin Météo ».
    Le README le dit (« tous les joueurs doivent avoir le plugin »).
  - Réglages L (densité, flash, volume, annonces, lanternes) : chacun les siens. Réglages H : seuls ceux de l'hôte comptent.
- **Sauvegardes** : **la météo n'est pas sauvée en V1**. Les vitesses ralenties sont écrites dans les personnages (§6),
  mais les vitesses d'origine sont remises pendant l'écriture de la sauvegarde (`GameObjectSerializer.GetJsonGameState`) :
  la partie est enregistrée avec des vitesses normales. Au chargement, le temps est clair. Une sauvegarde faite sous l'orage se recharge au soleil, ce qui
  est accepté (question 8).
- **Performances** :
  - un seul `ParticleSystem` par phénomène (créé à la première utilisation, puis réutilisé), sans collision ni ombre,
    `maxParticles` plafonné (1 500/800), émission proportionnelle à l'intensité, désactivé en Clair ;
  - recalage de la boîte et calcul de la lumière 4 fois par seconde ; seuls le flash et le trait de l'éclair s'animent
    à chaque image, pendant 0,3 s ;
  - aucune allocation par image en Clair, aucun parcours de voxels ; les vitesses sont réécrites une fois par seconde
    réelle pendant un épisode seulement (recherche des `Locomotion4`), rien hors épisode ;
  - coût cible : moins de 0,3 ms par image en orage. À mesurer avec le plugin Diag (temps par image avant et après).

## Journal attendu (`LogOutput.log`)
- Au chargement : `[Météo] version 0.1.0 : patchs Sunlight.Update ok ; CloudsColor ok ; MoonLightIntensity ok ; ActivateAtNight ok ; Locomotion4 vitesse ok (accesseur lu) ; matière particules « … » ; son : <unity ok | wwise seulement | aucun> ; brouillard : <RenderSettings.fog utilisé | repli brume>.`
- `[Météo] niveau prêt : biome Green, mode sandbox, météo active, premier tirage dans 300 s.`
- `[Météo] épisode : Pluie, intensité 0,82, plateau 312 s (heure du jeu 14,2).`
- `[Météo] phase : montée → plateau → descente → Clair (prochain épisode dans 742 s).`
- `[Météo] éclair n°k à (x, y, z), 143 blocs.` (seulement si `JournalDetaille`)
- `[Météo] réseau : message envoyé (Orage, plateau, 210 s)` / `réseau : météo reçue de l'hôte (Orage…)` / `pas de météo de l'hôte`.
- `[Météo] forcée : Neige (touche | F1).`
- `[Météo] vitesse : facteur 0,85 (Neige) ; accesseur lu n fois/s.` (une fois par épisode)

## Critères d'acceptation (V1)
1. Plugin installé, sandbox sur une carte verte, `ForcerMeteo = Pluie` : en 5 s, le ciel et le terrain s'assombrissent
   visiblement et la pluie tombe autour de la zone regardée. Bandeau « Il commence à pleuvoir. ». Ligne `forcée : Pluie`.
2. En déplaçant et en zoomant la caméra, la pluie couvre toujours la zone visible. Elle ne glisse pas avec la caméra
   et disparaît en vue très haute (plus de 250 blocs), où seul l'assombrissement reste.
3. `ForcerMeteo = Auto` en pleine pluie : descente progressive, puis retour à la lumière exacte du jeu (comparer une
   capture avant et après à la même heure). Bandeau « Le ciel se dégage. ».
4. Orage forcé : éclairs toutes les 8 à 25 s, chacun avec un double flash et un trait loin de la caméra, puis le tonnerre
   un peu plus tard (si le son est disponible). Les lanternes alliées s'allument en plein jour et s'éteignent à la fin
   de l'orage.
5. `EclairsFlash = false` : les éclairs restent visibles (trait), sans flash de la scène.
6. Neige forcée sur une carte d'hiver : flocons lents, lumière plus froide. Un Bricktron chronométré sur 30 blocs met
   environ 15 % de temps en plus qu'au Clair (à ± 5 %). Les Corruptrons sont ralentis eux aussi. Ligne `vitesse :
   facteur 0,85`.
7. `RalentissementNeige = 0` : même trajet, même temps qu'au Clair.
8. Sauvegarder sous la neige, quitter, recharger : temps clair, vitesses normales (chronométrage identique au Clair),
   aucune erreur.
9. Brouillard forcé : le lointain disparaît dans un voile gris, mais la zone regardée reste lisible à tous les zooms,
   y compris avec le brouillard de guerre. La ligne de chargement indique le mode de brouillard utilisé.
10. Avec `Auto` sur une carte verte et `Frequence = 3` : en 30 min de jeu, au moins deux épisodes de phénomènes
    différents, toujours séparés par du ciel clair, sans changement brutal (transitions d'environ 60 s). Jamais de neige
    (sauf `SelonBiome = false`).
11. Ctrl+F7 fait défiler Clair → Pluie → Orage → Neige → Brouillard → Clair, avec des transitions de 5 s.
12. Vitesse x4 : les transitions durent 4 fois moins longtemps en temps réel, sans clignotement continu. Pause : pluie
    figée, aucun éclair.
13. Préréglage « Lights out » : la météo passe, la scène reste jouable (assombrissement limité).
13 bis. Cycle jour/nuit intact : avec un orage forcé, l'heure avance au même rythme qu'au Clair, l'aube et le
    crépuscule gardent leur teinte (plus terne), les sons `Time_*` et l'allumage des lanternes au soir restent ceux du
    jeu ; un orage la nuit rend la scène plus sombre qu'un orage le jour, sans la rendre illisible. En multijoueur,
    hôte et invité gardent la même heure.
13 ter. Sur plusieurs parties en `Auto`, le brouillard apparaît surtout entre 4 h et 9 h (heure du jeu) et se dissipe
    avant 10 h ; les orages sont plus fréquents le soir et la nuit.
14. Éditeur de cartes, tutoriel, menus : aucune météo, aucune ligne `épisode`.
15. `MeteoActive = false` en pleine averse : tout disparaît en 3 s environ, lumière et vitesses du jeu d'origine.
16. Multijoueur, hôte et invité avec le plugin : l'invité voit le même phénomène que l'hôte, à quelques secondes près,
    même en arrivant pendant un épisode. Ctrl+F7 chez l'invité affiche « Seul l'hôte décide de la météo. ». Hôte sans
    le plugin : l'invité n'a aucune météo.
17. `DensiteParticules = 0` : plus de particules, l'assombrissement et les éclairs restent.
18. Orage sur une base de 100 Bricktrons : pas de baisse d'images visible par rapport au Clair (mesure Diag : moins de
    0,3 ms par image ajoutée).
19. Aucune ligne `Exception` liée à `[Météo]`, et aucun conflit avec les plugins IA, Logistique ou Magique (lueurs
    bleues, portail et brouette inchangés sous la pluie).
19 bis. Carte froide (18/12) : sur une carte d'hiver, ou sur une carte enneigée en biome vert après que la caméra s'est
    approchée d'un sol enneigé, une ligne `[Météo] carte froide : pluie → neige (raison : biome | sol enneigé)` ; en
    `Auto`, plus aucun épisode de pluie ni d'orage ne commence (les lignes `épisode : Neige (pluie convertie…)` ou
    `Neige forte (orage converti…)` remplacent la pluie et l'orage), jamais d'éclair sur la neige. Une pluie déjà en
    cours se termine normalement, sans basculer d'un coup. `ForcerMeteo = Pluie` ou Ctrl+F7 donnent toujours la pluie.
    `PluieDevientNeigeSurNeige = false` : comportement précédent.

## Idées pour plus tard (hors V1)
- **Brouillard qui réduit la vue** : portée de vigilance (`Labor.GetClosestEnemies(vigilanceRadius)`, `types/Labor.cs:792`)
  et brouillard de guerre (`LocalFactionVision`) réduits de 30 %. Effet fort sur le combat et sensible au réseau :
  à prévoir avec une fiche dédiée.
- **Foudre qui frappe** le bloc le plus haut des environs : une tour haute attire l'éclair (dégâts légers par
  `Architecte.ExplosionSimple` / `ExplosionGameplay`, `tsv:12336-12338, 21086-21098`). Un bloc de fer au sommet
  servirait de **paratonnerre**. Cela donnerait une vraie décision de construction, dans l'esprit du jeu. Hôte seulement.
- **Invasion : nuits d'orage** : vagues de +20 % de budget si un orage est en cours à leur départ (superposition Lua sur
  `invasion.lua:185`, hôte), réglage désactivé par défaut, avec l'annonce « La tempête attire les Corruptrons ».
- **Neige qui s'accumule** : sol et toits blanchis peu à peu (teinte des matières de terrain ou couche de particules
  posées). Coûteux et risqué avec les shaders du jeu.
- **Pluie arrêtée par les toits** : test de hauteur par colonne (grille de 2 × 2 blocs autour du point visé) pour couper
  les gouttes sous les toits et les îles.
- **Vent** : nuages accélérés (`Clouds.AppliquerVent`), feuilles et poussière, vent de sable dans le désert
  (`EffetsParticules.Dust`). Plus tard, effet sur les flèches et les catapultes.
- **Saisons** : probabilités qui changent au fil des jours de jeu (jours comptés par `Journee`). Une neige d'hiver sur les
  cartes vertes. Pas de changement de végétation (pas d'art).
- **Arc-en-ciel** après la pluie (quad additif dans le ciel), **brume du soir** sur l'eau du vide.
- **Météo sauvegardée** (épisode en cours repris au chargement), si l'utilisateur la demande.

## Points techniques (pour le développeur)
- Nouveau dossier `mods/Meteo/` sur le modèle de `mods/Magique/` : `Plugin.cs` (GUID `fr.kiwisavage.castlestoryrework.meteo`,
  `[BepInDependency("fr.kiwisavage.castlestoryrework.ai")]`), `build.bat`, `publication/` (manifest, README EN puis FR,
  CHANGELOG, icône). Ajouter le sixième paquet dans `outils/Verifier-Depot.py`, `outils/Construire-Paquets.ps1`,
  `outils/Taguer-Versions.py` (préfixe de tag `meteo-`), `outils/Generer-Versions.py`, `Exporter-MAJ.bat` et
  `docs/PUBLICATION.md`. À planifier par le chef de projet.
- Classes proposées : `Meteo` (machine à états, tirage, horloge), `MeteoRendu` (particules, lumière, brouillard,
  éclairs), `MeteoSon`, `MeteoEffets` (vitesse, lanternes), `MeteoNet` (message 9432), `MeteoBandeau`.
- **Diagnostics à faire avant tout le reste**, journalisés au chargement : (0) ce que fait
  `Sunlight.SetBrumeDistance` (8 octets d'IL : simple affectation d'un champ ?) et si `Sunlight.Update` l'utilise ; (1) le son Unity est-il actif (un
  `AudioSource` joue-t-il un `AudioClip.Create` généré) ; (2) `RenderSettings.fog` change-t-il l'image (shaders du jeu,
  rendu différé, `PostProcessingBehaviour`) ; (3) `Locomotion4.get_WalkSpeedMperS` est-il appelé, et combien de fois ;
  (4) quelle lumière est le soleil (`RenderSettings.sun` ou la lumière directionnelle sous `Skybox`) et si `Journee.Update`
  la réécrit à chaque image ; (5) existe-t-il une matière de particules à transparence dans les assets du jeu.

## Risques
- **Le jeu réécrit la lumière à chaque image** (`Journee.Update`, `SkyboxLighting.Update`, `Sunlight.Update`) : il faut
  appliquer nos facteurs **après** ces mises à jour, sinon l'image scintille. Parade : suffixe Harmony sur les trois,
  ou ordre d'exécution tardif du composant du plugin.
- **Brouillard sans effet** si les shaders du jeu ignorent le brouillard Unity. Parade : brume de particules plus
  ambiante pâle (rendu moins convaincant).
- **Son** : la banque Wwise n'a ni pluie ni tonnerre. Si le son Unity est coupé dans le jeu, il ne reste que des
  détournements Wwise (explosion lointaine pour le tonnerre) ou le silence.
- **Transparence des particules** : le shader additif du jeu ignore l'alpha (`CHANGELOG.md:282`). La pluie peut paraître
  trop lumineuse la nuit. Parade : couleur des gouttes multipliée par la lumière ambiante courante.
- **Accesseur de vitesse inliné** par Mono (petit corps, 17 octets d'IL) : le suffixe ne serait jamais appelé. Parade :
  écriture par l'accesseur en écriture, avec restauration avant sauvegarde (plus fragile).
- **Mélange avec le brouillard de guerre** (effet d'image du jeu) : un double voile peut rendre la vue illisible
  (critère 9).
- **Sensibilité aux flashs** : réglage `EclairsFlash`, au plus 3 éclairs par seconde réelle.

## Questions ouvertes pour l'utilisateur
1. **Effets de jeu par défaut** : ralentissement doux (neige -15 %, orage -10 %, pluie 0) et lanternes sous l'orage,
   ou météo **purement visuelle** par défaut ? *Recommandation : effets doux activés, puisqu'installer le plugin est
   déjà un choix ; tout se règle à 0 dans F1.*
2. **Sons** : la banque du jeu n'a ni pluie ni tonnerre. (a) Sons **générés par le code** (bruit filtré pour la pluie,
   grondement grave pour le tonnerre), sans fichier ajouté ; (b) détourner des sons du jeu (explosion lointaine pour le
   tonnerre, rien pour la pluie) ; (c) pas de son. *Recommandation : (a) si le diagnostic montre que le son Unity marche,
   sinon (b) pour le tonnerre seulement. Le vent, lui, vient de l'ambiance du jeu (`ENV_Island_Ambiance`), renforcée
   pendant les orages.*
3. **Neige** seulement sur les cartes d'hiver (proposé), ou partout ? *Recommandation : hiver seulement par défaut,
   `SelonBiome = false` pour l'avoir partout.*
4. **Bandeaux d'annonce** au début et à la fin de chaque épisode : oui (proposé) ou non ? *Recommandation : oui, c'est
   ce qui rend l'effet sur la vitesse lisible ; désactivable.*
5. **Fréquence** : un épisode toutes les 15 à 25 min de jeu, d'environ 5 min. Trop, pas assez ? *Recommandation : garder
   ces valeurs pour la première partie de test, puis ajuster.*
6. **Invasion** : météo identique aux autres modes en V1, et « nuits d'orage = vagues plus fortes » plus tard (désactivé
   par défaut) ? *Recommandation : oui, cette idée en V2 seulement.*
7. **Pluie qui traverse les toits et les îles** en V1 : acceptable ? *Recommandation : oui pour la V1 ; l'arrêt par les
   toits est la première amélioration de la V2.*
8. **Sauvegarde** : rechargement toujours au soleil (proposé) ou épisode repris ? *Recommandation : soleil en V1, rien à
   sauvegarder.*
9. **Multijoueur** : tous les joueurs doivent avoir le plugin (comme Logistique), et un invité sans l'hôte n'a pas de
   météo. D'accord ? *Recommandation : oui.*
10. **Plus tard, la foudre qui frappe les tours (paratonnerre en fer)** vous tente-t-elle ? C'est la seule idée qui
    donnerait à la météo une vraie influence sur la construction. *Recommandation : oui, en fiche dédiée après la V1.*

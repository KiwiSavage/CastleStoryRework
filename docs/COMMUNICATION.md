# Communication visuelle

But : qu'un joueur de Castle Story reconnaisse et choisisse nos mods **sur une image seule** (vignette Nexus, icône
Thunderstore, aperçu d'un lien partagé), avant même de lire un mot. Les mises en ligne restent des actions publiques,
faites avec l'accord de l'utilisateur (voir `PUBLICATION.md`).

## 1. Une identité, six déclinaisons

Le joueur doit voir du premier coup d'œil que les six mods vont ensemble, puis lequel est lequel.

- **Gabarit commun** (déjà en place dans `outils/Generer-Icones.py`) : cadre arrondi sombre, fond de briques, pictogramme
  doré ou coloré au centre, bandeau de nom en bas. À garder pour tous les visuels : icônes, vignettes, bannières.
- **Une couleur par mod**, reprise partout (icône, liseré des vignettes, titres des bannières) :

  | Mod | Pictogramme | Couleur |
  |---|---|---|
  | Smarter Bricktrons (IA) | engrenage | bleu acier |
  | Logistics | échelle | brun bois |
  | Arcane | cristal | violet / bleu cristal |
  | Weather | nuage et éclair | bleu orage |
  | Performance | jauge | vert |
  | Diagnostics | loupe et courbe | brique |

- **Signature** « CastleStoryRework » en petit sur chaque visuel (coin inférieur), toujours au même endroit.
- Au renommage, régénérer les icônes avec les noms anglais dans le bandeau (« SMARTER », « LOGISTICS », « ARCANE »,
  « WEATHER », « PERFORMANCE », « DIAGNOSTICS ») : le bandeau doit rester lisible à 64 px.

## 2. La vignette fait le clic

Dans les listes (Nexus, Thunderstore, recherche), on ne voit qu'une petite image et un titre. Règles :

- **Une seule idée par vignette**, compréhensible à la taille d'un timbre : un portail qui brille, un château sous la
  neige, une file de Bricktrons qui travaillent. Pas de capture d'interface, pas de plan large où rien ne ressort.
- **Une vraie capture en jeu** comme fond (les joueurs reconnaissent leur jeu : c'est ce qui rassure), recadrée en 16:9,
  avec le contraste et la saturation un peu relevés.
- **Trois mots au plus** en surimpression, gros, avec contour : « SMARTER BRICKTRONS », « RAIN · STORM · SNOW »,
  « MAGIC PORTALS ». Plus le petit écusson de l'icône du mod dans un coin, pour faire le lien avec la famille.
- **Même mise en page pour les six** : écusson toujours en haut à gauche, titre toujours en bas. Sur la page
  « mods de l'auteur », la série se reconnaît d'un coup.
- **Avant / après** pour les mods qui corrigent (IA, Performance) : image coupée en deux, à gauche « VANILLA » (Bricktrons
  bloqués, file d'attente, saccade), à droite « WITH MOD ». C'est le format qui vend le mieux un correctif : le gain se
  voit sans explication.

## 3. Le mouvement montre ce qu'une image ne dit pas

- **GIF de 6 s** en tête de chaque page (README, Nexus, Thunderstore) : Weather (orage puis neige), Arcane (téléportation),
  Logistics (brouette qui roule, échelle qu'on monte), IA (un chantier qui avance tout seul). Méthode et limites :
  `docs/captures/README.md` ; conversion : `python outils\Convertir-Capture.py`.
- **Les 2 premières secondes comptent** : commencer directement sur l'action (l'éclair, le portail qui s'ouvre), jamais
  sur un plan fixe.
- **Une courte vidéo par grande version** (30 à 60 s, sans voix, sous-titres anglais) : pour YouTube et la page Nexus.
  Le même montage, recadré en vertical, sert aussi de format court.

## 4. Les galeries : raconter une partie

Sur Nexus (onglet Images) et dans le README, 4 à 6 images par mod, dans cet ordre :

1. la vignette (section 2) ;
2. la fonctionnalité en action, en gros plan ;
3. une vue d'ensemble d'un château « habité » grâce au mod ;
4. le menu de réglages (F1) en français et en anglais : montre que tout se règle ;
5. pour l'IA : la comparaison avant / après.

Chaque image a une légende d'une ligne en anglais, puis en français.

## 5. Être trouvé : mots et endroits

- **Titres** commençant par le nom du jeu dans la description et les légendes (« Castle Story — Weather »), car les
  recherches se font sur le nom du jeu. Mots-clés à reprendre : *Castle Story, Bricktrons, BepInEx, AI fix, mod*.
- **Catégories et étiquettes** remplies sur Nexus et Thunderstore (à vérifier sur chaque site au moment de la
  publication).
- **Aperçu de lien** : une image « social preview » du dépôt GitHub (1280×640) avec les six écussons alignés : c'est ce
  qui s'affiche quand quelqu'un colle le lien du dépôt dans Discord, Reddit ou un forum.
- **Où montrer** (toujours avec l'accord de l'utilisateur, un message par grande version, pas plus) :
  - le hub communautaire Steam de Castle Story (captures et GIF, onglet Captures / Illustrations, plus un guide
    « How to install the mods ») ;
  - les communautés de joueurs (subreddit et serveurs Discord consacrés au jeu, s'ils sont actifs) ;
  - la page « auteur » Nexus, complétée (voir `QUESTIONS.md`, « Profil Nexus »).
- **Un lien partout vers tout** : chaque page de mod renvoie aux cinq autres par leurs écussons (bandeau « More from
  CastleStoryRework »), et le README du dépôt montre les six vignettes côte à côte.

## 6. Plan d'action

| Étape | Qui | Quand |
|---|---|---|
| Captures et vidéos brutes en jeu (`captures\`, liste dans `docs/captures/README.md`) | utilisateur | prochaine partie de test |
| GIF et images finales dans `docs/captures/` | Claude (`Convertir-Capture.py`) | après les captures |
| Icônes avec les noms anglais | Claude (`Generer-Icones.py`) | générateur prêt le 19/12/2026 (versions 64 px du README déjà à jour) ; les `icon.png` des paquets se régénèrent (`python outils\Generer-Icones.py`) dans le cycle du renommage, qui monte les versions |
| Gabarit de vignette 16:9 (écusson, titre, liseré coloré) : script `outils/Generer-Vignettes.py` qui assemble une capture et l'icône | Claude | avec les premières captures |
| Image d'aperçu du dépôt (1280×640) | Claude, réglage sur GitHub par l'utilisateur | renommage |
| Galeries Nexus, vignettes Thunderstore, profil Nexus | Claude avec l'accord de l'utilisateur | prochaine publication |
| Messages sur le hub Steam et les communautés | utilisateur (ou Claude avec accord pour chaque message) | après la publication |
| Guide Steam et sujet Discussions qui mettent en avant le Complete Pack (brouillons dans `docs/steam.md`) | utilisateur (ou Claude avec accord pour chaque message) | après la mise en ligne des nouvelles icônes |

## 7. Ce qu'on ne fait pas

- Aucune image qui fasse croire à un mod officiel : ni logo du jeu ou de Sauropod Studio, ni leurs illustrations
  promotionnelles. Nos propres captures en jeu suffisent.
- Pas de maquette dessinée présentée comme une capture : les prototypes (`scratchpad`) restent marqués « MAQUETTE ».
- Pas de promesse que le mod ne tient pas : chaque visuel montre une fonction qui existe dans la version publiée.

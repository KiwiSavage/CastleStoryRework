[[English|Mod-Magique]] · **Français**

# Arcane — cristaux bleus, fournaise magique, portails, mage bâtisseur

*Anciennement **Magique** (`CastleStoryRework.Magique.dll`, paquet `CastleStoryRework_Magique`), renommé le 19 décembre 2026. Réglages et parties sont conservés.*

Cristaux magiques bleus, créés au lancement à partir des assets du jeu. **Nécessite le mod [[Smarter Bricktrons|FR-Mod-IA]]**
(0.42.0 ou plus récent). Sans ce mod, le jeu n'a aucun cristal bleu.

Téléchargements : [Thunderstore](https://thunderstore.io/c/castle-story/p/KiwiSavage/CastleStoryRework_Arcane/) ·
[Nexus Mods](https://www.nexusmods.com/castlestory/mods/7) ·
[Releases](https://github.com/KiwiSavage/CastleStoryRework/releases) — [[Tous les réglages|FR-Reglages-Magique]]

![Portail magique](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/arcane-portail.jpg)

## Cristaux bleus
- **Filons de cristal bleu** en profondeur (prévus par le studio, désactivés dans le jeu), lâchés aussi par les ennemis
  les plus forts (violets).
- Les carrières et tunnels peuvent **garder ou laisser** le cristal bleu ; bouton du cristal bleu dans les filtres du
  stockage.
- **Palettes lumineuses** quand elles contiennent du cristal bleu ou purifié.

## Fournaise magique
![Autel à cristal flottant](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/arcane-autel.jpg)

Purifie les cristaux bleus (4 pour 1 cristal purifié par défaut). Elle a l'apparence d'un autel de pierre au cristal
flottant, qui tourne plus vite et brille pendant la fabrication. Les cristaux purifiés terminés attendent sur l'autel,
chez tous les joueurs. Survolez son bouton du menu de construction pour voir son rôle et son coût.

## Portails
Construits avec des cristaux purifiés et des blocs de pierre : arche de pierre aux cristaux incrustés, voile bleu animé
et lucioles.
- Un Bricktron qui passe s'arrête 0,6 s devant le voile (réglage *PortailDelaiPassage*, 0 = immédiat), puis réapparaît
  à l'autre portail.
- **Faire traverser** : clic sur l'arche avec des Bricktrons sélectionnés (hôte seulement en multijoueur), ou clic droit
  maintenu dessus puis **Traverser le portail** (tous les joueurs). Avec plusieurs destinations, *Traverser le portail*
  ouvre une sous-roue avec un bouton par portail (8 au plus).
- Les Bricktrons empruntent aussi les portails d'eux-mêmes pour leurs tâches (chercher, livrer, ranger…).
- Les anciennes apparences (fournaise bleue, arche en bois) se remettent dans la section *Apparence magique*.

## Mage bâtisseur
![Mage bâtisseur sous la pluie](https://raw.githubusercontent.com/KiwiSavage/CastleStoryRework/main/docs/captures/arcane-mage-pluie.jpg)

Un *Kit de mage bâtisseur* (baguette, cape, chapeau pointu ; 2 cristaux purifiés, 1 planche, 1 tissu par défaut)
fabriqué à l'atelier de magie : ses trois pièces ont chacune leur ligne dans la file, et l'on retire celles dont on
n'a pas besoin. Le Bricktron qui l'enfile au râtelier reste un ouvrier et fait **voler** les matériaux
d'un stockage jusqu'à 20 cases ; à 11 cases du bloc au plus, il construit sans marcher. Il porte jusqu'à 3 charges par
magie, en orbite autour de lui. Par défaut il ne fait que construire (réglage *Specialise*). Un archer, arbalétrier,
alchimiste ou artificier qui porte une pièce du mage garde son métier. « Mage bâtisseur » s'affiche sous son nom
au-dessus de sa tête ; avec Logistics, il ne prend ni trousse d'outils améliorés ni brouette.

## Compatibilité
- **Multijoueur** : tous les joueurs doivent avoir les mêmes mods dans les mêmes versions. Les portails occupent 3 cases
  de haut ; le réglage *PortailArche* doit avoir la même valeur chez tous. Le clic sur un portail ne marche que pour
  l'hôte ; le bouton de la roue marche pour tous. Les effets de vol sont affichés chez l'hôte ; les charges en orbite
  sont vues par tous les joueurs qui ont le mod.
- **Sauvegardes** : une partie qui contient du cristal bleu ou purifié, une fournaise magique, des portails ou des kits
  de mage a besoin de ce mod. Sauvegardez `Castle Story\Info\Saves` avant de désinstaller.

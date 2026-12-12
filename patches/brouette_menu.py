# v0.38.3 : menu contextuel de la brouette (clic droit maintenu sur une brouette sélectionnée) : « n'accepter rien »
# (laisser vide), « tout accepter », « n'accepter que … » (même liste que les palettes, sans la conversion des pierres).
# La brouette porte l'étiquette de menu « Brouette » (UISelectable.PieMenuTag, plugin IA). Idempotent.
import sys, os
p = os.path.join(sys.argv[1], 'Info', 'Livre', 'PieMenu_Menus.txt')
s = open(p, 'rb').read().decode('latin-1')
if 'MENU BrouetteAnywhere' in s:
    print('déjà présent'); sys.exit(0)
# 1. dans les arbres qui mènent au menu des palettes : la brouette d'abord
block = '\tElse: Brouette\r\n\t\tIf: Condition_ActorIsMine\r\n\t\t\tMenu: BrouetteAnywhere\r\n\t\tEnd\r\n'
out = []; i = 0; n = 0
lines = s.split('\r\n')
k = 0
res = []
while k < len(lines):
    l = lines[k]
    st = l.lstrip('\t')
    if st.startswith('Else: Palette') and k + 2 < len(lines) and 'Menu: PaletteAnywhere' in lines[k + 2]:
        ind = l[:len(l) - len(st)]
        res += [ind + 'Else: Brouette', ind + '\tIf: Condition_ActorIsMine', ind + '\t\tMenu: BrouetteAnywhere', ind + '\tEnd']
        n += 1
    res.append(l); k += 1
s = '\r\n'.join(res)
# 2. le menu lui-même : copie de PaletteAnywhere sans « Auto Convert »
a = s.index('MENU PaletteAnywhere')
b = s.index('\r\nMENU ', a + 5)
menu = s[a:b].replace('MENU PaletteAnywhere', 'MENU BrouetteAnywhere').replace('Title: Stockpile', 'Title: Brouette')
menu = menu.replace('Button: Auto Convert', 'Hole')   # même nombre de cases dans la roue
s = s[:b] + '\r\n\r\n' + menu.rstrip('\r\n') + '\r\n' + s[b:]
open(p, 'wb').write(s.encode('latin-1'))
print('menu de la brouette ajouté (' + str(n) + ' accès)')

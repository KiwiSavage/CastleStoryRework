# Menu en roue de la brouette : bouton « Déplacer » (commande Event_CsrBrouette_Deplacer, ajoutée par le mod). Idempotent.
import sys, os
root = sys.argv[1]   # dossier "Castle Story"
LV = os.path.join(root, 'Info', 'Livre')

def rw(path, fn):
    s = open(path, 'rb').read().decode('latin-1')
    s2 = fn(s)
    if s2 != s:
        open(path, 'wb').write(s2.encode('latin-1')); return True
    return False

BTN = ("\tBUTTON BrouetteDeplacer\r\n"
       "\tName : ##gamemenu_brouette_deplacer\r\n"
       "\tEffect: Event_CsrBrouette_Deplacer\r\n"
       "\tIcon : _Bricktron_MoveTo\r\n"
       "\tTooltip : ##gamemenu_brouette_deplacer_text\r\n"
       "\t\r\n")

def buttons(s):
    if 'BUTTON BrouetteDeplacer' in s: return s
    a = s.find('\tBUTTON StockpileAcceptNone')
    if a < 0: raise SystemExit('StockpileAcceptNone introuvable')
    return s[:a] + BTN + s[a:]

def menus(s):
    if 'Button: BrouetteDeplacer' in s: return s
    i = s.find('MENU BrouetteAnywhere')
    if i < 0: raise SystemExit('menu de la brouette introuvable (lancer brouette_menu.py avant)')
    h = s.find('Hole', i)                       # premier trou de la roue (en haut)
    if h < 0 or h > s.find('Button:', i): raise SystemExit('trou du menu introuvable')
    return s[:h] + 'Button: BrouetteDeplacer' + s[h + 4:]

print('boutons :', rw(os.path.join(LV, 'PieMenu_Buttons.txt'), buttons))
print('menus :', rw(os.path.join(LV, 'PieMenu_Menus.txt'), menus))

FR = {"##gamemenu_brouette_deplacer": "Déplacer",
      "##gamemenu_brouette_deplacer_text": "Choisir une nouvelle place pour la brouette (clic gauche). Un ouvrier va l'y pousser."}
EN = {"##gamemenu_brouette_deplacer": "Move",
      "##gamemenu_brouette_deplacer_text": "Choose a new spot for the wheelbarrow (left click). A worker will push it there."}
def patch(path, vals):
    b = open(path, 'rb').read().decode('utf-8')
    lines = b.split('\r\n'); done = set()
    for i, l in enumerate(lines):
        k = l.split(',', 1)[0]
        if k in vals: lines[i] = k + ',' + ','.join(vals[k]) + ','; done.add(k)
    for k in vals:
        if k not in done: lines.insert(len(lines) - 1 if lines[-1] == '' else len(lines), k + ',' + ','.join(vals[k]) + ',')
    open(path, 'wb').write('\r\n'.join(lines).encode('utf-8'))
L = os.path.join(root, 'Info', 'Languages')
patch(os.path.join(L, 'French', 'language.csv'), {k: [v] for k, v in FR.items()})
patch(os.path.join(L, 'English', 'language.csv'), {k: [v] for k, v in EN.items()})
patch(os.path.join(L, 'master.csv'), {k: [EN[k], FR[k]] for k in FR})
print('ok')

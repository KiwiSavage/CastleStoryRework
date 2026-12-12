# Menu des palettes (clic droit maintenu) : « n'accepter que » le cristal bleu brut et le cristal purifie. Idempotent.
# Les commandes Event_Stockpile_Exclude_<adjectif> sont creees par le jeu pour chaque ressource (Instructions.ExclusionEvents).
import sys, os
root = sys.argv[1]   # dossier "Castle Story"
LV = os.path.join(root, 'Info', 'Livre')

def rw(path, fn):
    b = open(path, 'rb').read()
    s = b.decode('latin-1')
    s2 = fn(s)
    if s2 != s:
        open(path, 'wb').write(s2.encode('latin-1'))
        return True
    return False

BTN = (
    "\tBUTTON ExclusionBlueCrystal\r\n"
    "\tName : ##gamemenu_stockpilewheel_bluecrystal\r\n"
    "\tEffect: Event_Stockpile_Exclude_BlueCrystal\r\n"
    "\tCondition : Condition_CanChangeSettings\r\n"
    "\tIcon : _Raw_Blue_Crystal\r\n"
    "\tTooltip : ##gamemenu_stockpilewheel_bluecrystal_text\r\n"
    "\t\r\n"
    "\tBUTTON ExclusionPurifiedBlueCrystal\r\n"
    "\tName : ##gamemenu_stockpilewheel_purifiedbluecrystal\r\n"
    "\tEffect: Event_Stockpile_Exclude_PurifiedBlueCrystal\r\n"
    "\tCondition : Condition_CanChangeSettings\r\n"
    "\tIcon : _Crystal_Blue\r\n"
    "\tTooltip : ##gamemenu_stockpilewheel_purifiedbluecrystal_text\r\n"
    "\t\r\n")

def buttons(s):
    if 'ExclusionBlueCrystal' in s: return s
    a = s.find('\tBUTTON ExclusionPlant')
    if a < 0: raise SystemExit('ExclusionPlant introuvable')
    return s[:a] + BTN + s[a:]

def menus(s):
    if 'ExclusionBlueCrystal' in s: return s
    i = s.find('MENU PaletteAnywhere')
    j = s.find('Button: ExclusionOrangeCrystal', i)
    k = s.find('Button: ExclusionPlant', j)
    if i < 0 or j < 0 or k < 0: raise SystemExit('menu des palettes introuvable')
    # un trou avant le bois et un apres la plante sont remplaces (meme nombre de cases dans la roue)
    h1 = s.rfind('Hole', i, s.find('Button: ExclusionWood', i))
    e1 = s.find('\n', h1) + 1
    l = s.find('\n', k) + 1
    h2 = s.find('Hole', l)
    e2 = s.find('\n', h2) + 1
    if h1 < 0 or h2 < 0: raise SystemExit('trous du menu introuvables')
    ind = s[s.rfind('\n', 0, j) + 1:j]
    ins = ind + 'Button: ExclusionBlueCrystal\r\n' + ind + 'Button: ExclusionPurifiedBlueCrystal\r\n'
    # ordre : bois, pierre, fer, soufre, cristal bleu, cristal purifie, plante
    s = s[:h2 - len(ind)] + s[e2:]                      # retire le trou apres la plante
    jj = s.find('\n', s.find('Button: ExclusionOrangeCrystal', i)) + 1
    s = s[:jj] + ins + s[jj:]
    h1 = s.rfind('Hole', i, s.find('Button: ExclusionWood', i))
    e1 = s.find('\n', h1) + 1
    s = s[:h1 - len(ind)] + s[e1:]                      # retire le trou avant le bois
    return s

print('boutons :', rw(os.path.join(LV, 'PieMenu_Buttons.txt'), buttons))
print('menus :', rw(os.path.join(LV, 'PieMenu_Menus.txt'), menus))

FR = {"##gamemenu_stockpilewheel_bluecrystal": "Cristal bleu",
      "##gamemenu_stockpilewheel_bluecrystal_text": "Accepte seulement le cristal bleu",
      "##gamemenu_stockpilewheel_purifiedbluecrystal": "Cristal purifié",
      "##gamemenu_stockpilewheel_purifiedbluecrystal_text": "Accepte seulement le cristal purifié"}
EN = {"##gamemenu_stockpilewheel_bluecrystal": "Blue crystal",
      "##gamemenu_stockpilewheel_bluecrystal_text": "Only accept blue crystal",
      "##gamemenu_stockpilewheel_purifiedbluecrystal": "Purified crystal",
      "##gamemenu_stockpilewheel_purifiedbluecrystal_text": "Only accept purified crystal"}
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

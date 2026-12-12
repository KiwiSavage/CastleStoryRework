# Textes du cristal bleu (infobulles) : langues + fichiers d'infobulle + GameMenu.lua. Idempotent.
import sys, os
root = sys.argv[1]   # dossier "Castle Story"
FR = {
 "##resource_bluecrystal_info": "Cristal magique extrait des profondeurs. Il se raffine dans la fournaise magique.",
 "##task_keepbluecrystal_info": "<color=#ffc50a>Garder le cristal bleu</color>\\n\\nLes Bricktrons entreposeront le cristal bleu récolté",
 "##resource_purifiedbluecrystal": "Cristal purifié",
 "##resource_purifiedbluecrystal_info": "Cristal bleu raffiné dans la fournaise magique. Sert à fabriquer les objets et structures magiques.",
}
EN = {
 "##resource_bluecrystal_info": "Magic crystal mined deep underground. It is refined in the magic furnace.",
 "##task_keepbluecrystal_info": "<color=#ffc50a>Keep Blue Crystal</color>\\n\\nBricktrons will bring back harvested blue crystal",
 "##resource_purifiedbluecrystal": "Purified Crystal",
 "##resource_purifiedbluecrystal_info": "Blue crystal refined in the magic furnace. Used to craft magical items and structures.",
}
def patch(path, vals):
    b = open(path, 'rb').read().decode('utf-8')
    lines = b.split('\r\n'); done = set()
    for i, l in enumerate(lines):
        k = l.split(',', 1)[0]
        if k in vals:
            parts = l.split(',')
            if len(vals[k]) and len(parts) >= 2:
                lines[i] = k + ',' + ','.join(vals[k]) + ','
            done.add(k)
    for k in vals:
        if k not in done: lines.insert(len(lines) - 1 if lines[-1] == '' else len(lines), k + ',' + ','.join(vals[k]) + ',')
    open(path, 'wb').write('\r\n'.join(lines).encode('utf-8'))
L = os.path.join(root, 'Info', 'Languages')
patch(os.path.join(L, 'French', 'language.csv'), {k: [v] for k, v in FR.items()})
patch(os.path.join(L, 'English', 'language.csv'), {k: [v] for k, v in EN.items()})
patch(os.path.join(L, 'master.csv'), {k: [EN[k], FR[k]] for k in FR})
T = os.path.join(root, 'Info', 'Lua', 'LUI', 'Article', 'Tooltip')
for kind in ('Quarry', 'Tunnel'):
    open(os.path.join(T, 'Task_%s_KeepBlueCrystal.lua' % kind), 'wb').write(
        b'return {\r\n\t{\r\n\t\ttype = "MiniLabel",\r\n\t\tText = ||GetLocalized("##task_keepbluecrystal_info"),\r\n\t},\r\n}')
g = os.path.join(root, 'Info', 'Lua', 'LUI', 'Menus', 'GameMenu.lua')
s = open(g, 'rb').read().decode('latin-1')
for kind in ('Quarry', 'Tunnel'):
    i = s.find('--%s.options.KeepBlueCrystal' % kind.lower())
    if i < 0: continue
    j = s.find('h.TooltipPath', i)
    e = s.find('\r\n', j)
    s = s[:j] + 'h.TooltipPath = ||{"Task", "%s", "KeepBlueCrystal"}' % kind + s[e:]
open(g, 'wb').write(s.encode('latin-1'))
print('ok')

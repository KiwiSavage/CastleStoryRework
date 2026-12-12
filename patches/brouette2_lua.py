# v0.38 : menu Structures : « Brouette » (Blueprints.CsrBrouette, construite où l'on veut, par ex. dans l'abri en blocs
# Info/Blueprints/AbriBrouettes) à la place de l'ancien abri tout fait (gardé pour les parties existantes). Idempotent.
import sys, os
p = os.path.join(sys.argv[1], 'Info', 'Lua', 'LUI', 'Meta', 'Meta_Structure.lua')
s = open(p, 'rb').read().decode('latin-1')
line = '_t.Add(AssetKey.New("Blueprints", "CsrBrouette"),\t{ Name = ||"Brouette",\t\t\t\t\t\t\t\t\tIcon = ||(CsrIcon and CsrIcon("brouette")) or IconKeys._Tool_Rack:Get64(),\t\t\t\tHotkey = "",\tgroupId = 1 }) -- [CastleStoryRework] brouette\r\n'
if '"CsrBrouette"' in s:
    print('déjà présent')
else:
    i = s.find('_t.Add(AssetKey.New("Blueprints", "CsrAbriBrouettes")')
    if i >= 0:
        e = s.index('\n', i) + 1
        s = s[:i] + line + s[e:]
        print('abri remplacé par la brouette')
    else:
        a = '_t.Add(AssetKey.New("Blueprints", "Toolrack"),'
        i = s.index(a); e = s.index('\n', i) + 1
        s = s[:e] + line + s[e:]
        print('brouette ajoutée')
    open(p, 'wb').write(s.encode('latin-1'))

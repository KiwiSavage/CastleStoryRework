# Abri à brouettes : entrée du menu Structures (idempotent). Arg : dossier "Castle Story".
import sys, os
p = os.path.join(sys.argv[1], 'Info', 'Lua', 'LUI', 'Meta', 'Meta_Structure.lua')
s = open(p, 'rb').read().decode('latin-1')
if 'CsrAbriBrouettes' not in s:
    a = '_t.Add(AssetKey.New("Blueprints", "Toolrack"),'
    i = s.index(a); e = s.index('\n', i) + 1
    s = s[:e] + '_t.Add(AssetKey.New("Blueprints", "CsrAbriBrouettes"),\t{ Name = ||"Abri a brouettes",\t\t\t\t\t\t\t\tIcon = ||(CsrIcon and CsrIcon("brouette")) or IconKeys._Tool_Rack:Get64(),\t\t\t\tHotkey = "",\tgroupId = 1 }) -- [CastleStoryRework] brouettes\r\n' + s[e:]
    open(p, 'wb').write(s.encode('latin-1')); print('ajouté')
else: print('déjà présent')

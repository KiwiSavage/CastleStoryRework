# Portail : entrée du menu Structures (idempotent). Arg : dossier "Castle Story".
import sys, os
p = os.path.join(sys.argv[1], 'Info', 'Lua', 'LUI', 'Meta', 'Meta_Structure.lua')
s = open(p, 'rb').read().decode('latin-1')
if 'CsrPortail' not in s:
    a = '_t.Add(AssetKey.New("Blueprints", "CaptureWard"),'
    i = s.index(a); e = s.index('\n', i) + 1
    s = s[:e] + '_t.Add(AssetKey.New("Blueprints", "CsrPortail"),\t\t\t{ Name = ||"Portail",\t\t\t\t\t\t\t\t\t\tIcon = ||IconKeys._Crystal_Blue:Get64(),\t\t\t\tHotkey = "",\tgroupId = 5 }) -- [CastleStoryRework] portail\r\n' + s[e:]
    open(p, 'wb').write(s.encode('latin-1')); print('ajouté')
else: print('déjà présent')

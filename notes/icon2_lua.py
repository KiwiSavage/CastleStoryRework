import sys, os
p = os.path.join(sys.argv[1], 'Info', 'Lua', 'LUI', 'Meta', 'Meta_Structure.lua')
s = open(p, 'rb').read().decode('latin-1')
a = '"CsrDemiEchelle"),\t\t{ Name = ||"Demi-echelle",\t\t\t\t\t\t\t\t\tIcon = ||(CsrLadderIcon and CsrLadderIcon()) or IconKeys._Painting_Small:Get64(),'
b = '"CsrDemiEchelle"),\t\t{ Name = ||"Demi-echelle",\t\t\t\t\t\t\t\t\tIcon = ||(CsrIcon and CsrIcon("demiechelle")) or (CsrLadderIcon and CsrLadderIcon()) or IconKeys._Painting_Small:Get64(),'
if b in s: print('déjà')
elif a in s: s = s.replace(a, b); open(p, 'wb').write(s.encode('latin-1')); print('modifié')
else: print('motif introuvable')

# Icônes des nouveautés dans les menus Lua (idempotent). Arg : dossier "Castle Story".
import sys, os
M = os.path.join(sys.argv[1], 'Info', 'Lua', 'LUI', 'Meta')
def rw(f, pairs):
    p = os.path.join(M, f); s = open(p, 'rb').read().decode('latin-1'); n = s
    for a, b in pairs:
        if b not in n: n = n.replace(a, b)
    if n != s: open(p, 'wb').write(n.encode('latin-1')); print('modifié', f)
    else: print('inchangé', f)
# fournaise magique (menu Structures + atelier)
rw('Meta_Structure.lua', [
  ('"CsrFournaiseMagique"),\t{ Name = ||"Fournaise magique",\t\t\t\t\t\t\t\tIcon = ||IconKeys._Furnace:Get64(),',
   '"CsrFournaiseMagique"),\t{ Name = ||"Fournaise magique",\t\t\t\t\t\t\t\tIcon = ||(CsrIcon and CsrIcon("fournaise")) or IconKeys._Furnace:Get64(),'),
  ('Icon = ||IconKeys._Crystal_Blue:Get64(),', 'Icon = ||(CsrIcon and CsrIcon("portail")) or IconKeys._Crystal_Blue:Get64(),'),
])
rw('Meta_Operable.lua', [
  ('_t:Add("CsrMagicFurnace", {\r\n\tIcon = ||IconKeys._Furnace:Get64(),', '_t:Add("CsrMagicFurnace", {\r\n\tIcon = ||(CsrIcon and CsrIcon("fournaise")) or IconKeys._Furnace:Get64(),'),
])
rw('Meta_Recipe.lua', [
  ('Info = ||GetLocalized("##resource_purifiedbluecrystal_info"), Icon = ||IconKeys._Raw_Blue_Crystal:Get64()}) end',
   'Info = ||GetLocalized("##resource_purifiedbluecrystal_info"), Icon = ||(CsrIcon and CsrIcon("purifie")) or IconKeys._Raw_Blue_Crystal:Get64()}) end'),
])
rw('Meta_Resource.lua', [
  ('Icon = ||IconKeys._Raw_Blue_Crystal:Get64(), StockpiledIcon = ||IconKeys._Stockpiled_Raw_Blue_Crystal:Get64()}) end',
   'Icon = ||(CsrIcon and CsrIcon("purifie")) or IconKeys._Raw_Blue_Crystal:Get64(), StockpiledIcon = ||(CsrIcon and CsrIcon("purifie")) or IconKeys._Stockpiled_Raw_Blue_Crystal:Get64()}) end'),
])

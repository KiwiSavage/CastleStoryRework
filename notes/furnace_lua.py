# Fournaise magique : entrées Lua (idempotent). Arg : dossier "Castle Story".
import sys, os
root = sys.argv[1]; L = os.path.join(root, 'Info', 'Lua', 'LUI')
def rw(p, f):
    s = open(p, 'rb').read().decode('latin-1'); n = f(s)
    if n != s: open(p, 'wb').write(n.encode('latin-1')); print('modifié', p)
    else: print('inchangé', p)
TAG = '-- [CastleStoryRework]'
def before_return(s, block, mark):
    if mark in s: return s
    i = s.rfind('return _t')
    return s[:i] + block + '\r\n' + s[i:]
rw(os.path.join(L, 'Meta', 'Meta_Operable.lua'), lambda s: before_return(s,
 'if CsrRecipeCristal then ' + TAG + ' fournaise magique\r\n'
 '_t:Add("CsrMagicFurnace", {\r\n\tIcon = ||IconKeys._Furnace:Get64(),\r\n\tName = ||"Fournaise magique",\r\n'
 '\tInfo = ||"Raffine le cristal bleu en cristal purifie. Se chauffe au soufre comme la fournaise.",\r\n'
 '\tRecipes = { CsrRecipeCristal },\r\n})\r\nend\r\n', 'CsrMagicFurnace'))
rw(os.path.join(L, 'Meta', 'Meta_Recipe.lua'), lambda s: before_return(s,
 'if CsrRecipeCristal then _t:Add(CsrRecipeCristal, {Name = ||GetLocalized("##resource_purifiedbluecrystal"), '
 'Info = ||GetLocalized("##resource_purifiedbluecrystal_info"), Icon = ||IconKeys._Raw_Blue_Crystal:Get64()}) end ' + TAG + '\r\n', 'CsrRecipeCristal'))
rw(os.path.join(L, 'Meta', 'Meta_Resource.lua'), lambda s: before_return(s,
 'if CsrResourceCristal then _t:Add(CsrResourceCristal, {Name = ||GetLocalized("##resource_purifiedbluecrystal"), '
 'Info = ||GetLocalized("##resource_purifiedbluecrystal_info"), Icon = ||IconKeys._Raw_Blue_Crystal:Get64(), '
 'StockpiledIcon = ||IconKeys._Stockpiled_Raw_Blue_Crystal:Get64()}) end ' + TAG + '\r\n', 'CsrResourceCristal'))
def struct(s):
    if 'CsrFournaiseMagique' in s: return s
    a = '_t.Add(AssetKey.New("Blueprints", "Furnace"),'
    i = s.index(a); e = s.index('\n', i) + 1
    return s[:e] + '_t.Add(AssetKey.New("Blueprints", "CsrFournaiseMagique"),\t{ Name = ||"Fournaise magique",\t\t\t\t\t\t\t\tIcon = ||IconKeys._Furnace:Get64(),\t\t\t\tHotkey = "",\tgroupId = 2 }) ' + TAG + ' fournaise magique\r\n' + s[e:]
rw(os.path.join(L, 'Meta', 'Meta_Structure.lua'), struct)
def oper(s):
    old = 'self._getSelectedType = selected and selected.type'
    if old not in s: return s
    return s.replace(old, 'local csrType = selected and CsrOperableType and CsrOperableType(selected) ' + TAG + ' fournaise magique\r\n\t\tif csrType and not Meta.Operable[csrType] then csrType = nil end\r\n\t\tself._getSelectedType = selected and (csrType or selected.type)')
rw(os.path.join(L, 'Data', 'Data_Operable.lua'), oper)

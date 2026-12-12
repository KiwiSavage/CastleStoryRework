import sys
def block(kind, Kind):
    return ("\r\n--" + kind + ".options.KeepBlueCrystal [CastleStoryRework] (drapeau 8 = NE PAS garder le cristal bleu)\r\n"
"do\r\n"
"local h = MenuHandle.New()\r\n"
"h.Visible = ||Data.Project:IsSelectedOfType" + Kind + "()\r\n"
"h.Icon = ||IconKeys._Raw_Blue_Crystal:Get64()\r\n"
"h.IconColor = ||White\r\n"
"h.IconSize = ||64\r\n"
"h.Label = ||\"Garder le cristal bleu\"\r\n"
"h.OnAction = function() if not UIGame.IsPaused() and Data.Project:IsSelectedOfType" + Kind + "() then Data.Project:GetSelected():ToggleResourceTypeFlag(8) end end\r\n"
"h.hasHotkey = false\r\n"
"h.Highlight = function() if Data.Project:IsSelectedOfType" + Kind + "() and not Data.Project:GetSelected():GetResourceTypeFlag(8) then return HighlightMode.All end return HighlightMode.None end\r\n"
"h.TooltipPath = ||{\"Task\", \"Quarry\", \"KeepIron\"}\r\n"
"h.onRefreshHighlight = Event.New()\r\n"
"\r\n"
"_m.onResourceTypeKeptChanged:AddListener(||h.onRefreshHighlight:Invoke())\r\n"
"_m.sh." + kind + ".ev_onLoad:AddListener(function(m, sh) m.AddMenuHandleToggle(h, sh) end)\r\n"
"\r\n"
"_m.mg.projectContext:AddChild(h)\r\n"
"_m.mh." + kind + "KeepBlueCrystal = h\r\n"
"end\r\n")
p=sys.argv[1]; s=open(p,'rb').read().decode('latin-1')
if 'KeepBlueCrystal' in s: print('deja'); sys.exit(0)
for kind,Kind in (('quarry','Quarry'),('tunnel','Tunnel')):
    a='_m.mh.'+kind+'KeepBrimstone = h'
    i=s.index(a); e=s.index('end',i); e=s.index('\n',e)+1
    s=s[:e]+block(kind,Kind)+s[e:]
open(p,'wb').write(s.encode('latin-1')); print('ok')

# Castle Story Rework - applique les modifications sur TA copie du jeu (v1.8.8).
# Le dépôt ne contient aucun fichier du jeu : ce script modifie ta propre copie.
# Utilisation (PowerShell) :
#   powershell -ExecutionPolicy Bypass -File Appliquer-Patchs.ps1 -GameDir "E:\CastleStory-rework\work\Castle Story"
# Ne jamais l'utiliser sur le dossier Steam d'origine : travaille sur une copie.
param(
    [Parameter(Mandatory = $true)][string]$GameDir
)
$ErrorActionPreference = 'Stop'

function Hash($p) { (Get-FileHash -Algorithm SHA256 -LiteralPath $p).Hash.ToLower() }
function Backup($p) {
    $b = "$p.orig"
    if (-not (Test-Path -LiteralPath $b)) { Copy-Item -LiteralPath $p -Destination $b }
}

if (-not (Test-Path -LiteralPath (Join-Path $GameDir 'Castle Story.exe'))) { throw "Castle Story.exe introuvable dans $GameDir" }
if ($GameDir -match '\\steamapps\\common\\') { throw "Refus : c'est le dossier Steam. Fais une copie du jeu et pointe le script dessus." }
$version = (Get-Content -LiteralPath (Join-Path $GameDir 'version') -Raw).Trim()
if ($version -ne 'v1.8.8') { throw "Version $version : ces patchs sont prévus pour v1.8.8 uniquement." }

# --- 1. Assembly-CSharp-firstpass.dll (3 octets) -------------------------------------------
$dll = Join-Path $GameDir 'Castle Story_Data\Managed\Assembly-CSharp-firstpass.dll'
$origHash = '6f11399f7350ccbca05efca7f47ccb3f041b7dac36ae5b1bb2f1ab5b457a9f31'
$patches = @(
    # offset, octet d'origine, nouvel octet, description
    @(0xAC180, 0xC8, 0x2D, 'KnowledgeUpdater : carte des zones accessibles toutes les 45 ticks (1,5 s) au lieu de 200 (6,7 s)'),
    @(0xCACD2, 0x16, 0x1A, 'Project.Initialize : selecteur de taches First -> SampleSelector'),
    @(0xCACD9, 0x16, 0x17, 'Project.Initialize : chooseWithAccess = true (a priorite egale, la plus proche)')
)
$bytes = [System.IO.File]::ReadAllBytes($dll)
$already = $true
foreach ($p in $patches) { if ($bytes[$p[0]] -ne $p[2]) { $already = $false } }
if ($already) {
    Write-Host "[DLL] deja patchee." -ForegroundColor Green
} else {
    if ((Hash $dll) -ne $origHash) { throw "[DLL] fichier inattendu (ni d'origine, ni patché). Abandon." }
    Backup $dll
    foreach ($p in $patches) {
        if ($bytes[$p[0]] -ne $p[1]) { throw ("[DLL] octet inattendu a 0x{0:X}" -f $p[0]) }
        $bytes[$p[0]] = [byte]$p[2]
        Write-Host ("[DLL] 0x{0:X} : {1}" -f $p[0], $p[3])
    }
    [System.IO.File]::WriteAllBytes($dll, $bytes)
}

# --- 2. Budgets de recherche de chemin (Lua) ×4 --------------------------------------------
$lua = Join-Path $GameDir 'Info\Lua\gameplayTest.lua'
$t = [System.IO.File]::ReadAllText($lua)
if ($t -match 'defaultSearchPathBudget = 400') {
    Write-Host "[Lua] budgets deja modifies." -ForegroundColor Green
} else {
    Backup $lua
    $t = $t -replace 'Rules\.defaultSearchPathBudget = 100', 'Rules.defaultSearchPathBudget = 400'
    $t = $t -replace 'Rules\.freeAgentSearchPathBudget = 100', 'Rules.freeAgentSearchPathBudget = 400'
    $t = $t -replace 'Rules\.buildProjectSearchPathBudget = 40', 'Rules.buildProjectSearchPathBudget = 160'
    $t = $t -replace 'Rules\.knowledgeUpdaterSearchPathBudget = 100', 'Rules.knowledgeUpdaterSearchPathBudget = 400'
    $t = $t -replace 'Rules\.knowledgeExcluderSearchPathBudget = 40', 'Rules.knowledgeExcluderSearchPathBudget = 160'
    [System.IO.File]::WriteAllText($lua, $t, (New-Object System.Text.ASCIIEncoding))
    Write-Host "[Lua] budgets de recherche de chemin x4"
}

# --- 3. Liste des taches : chantiers numerotes + contenu au survol (Lua) -------------------
$menu = Join-Path $GameDir 'Info\Lua\LUI\Menus\Game\Menu_TaskList.lua'
$m = [System.IO.File]::ReadAllText($menu)
if ($m -match 'CsrHasContent') {
    Write-Host "[Lua] liste des taches deja modifiee." -ForegroundColor Green
} else {
    if ($m -match 'CastleStoryRework') { throw "[Lua] Menu_TaskList.lua : ancienne version modifiee, repartir de l'original." }
    $pairs = @(
        @(@'
		local project = _data.GetProject(id)
		if not project then return "null project" end
		return Data.Project:GetName(project.type)
	end
'@, @'
		local project = _data.GetProject(id)
		if not project then return "null project" end
		-- [CastleStoryRework] numero par chantier + taches restantes, pour distinguer les projets du meme type
		local name = Data.Project:GetName(project.type)
		local num = _data.ProjectNumber(id, project.type)
		local ok, goals = pcall(Project.GetGoalCount, project)
		if ok and goals and goals > 0 then
			return name .. " " .. num .. " - " .. goals
		end
		return name .. " " .. num
	end

-- [CastleStoryRework] contenu d'un chantier Batir : "Palette x2, Poutre x10" (recalcule quand le nombre de taches change)
_data._csrContentCache = {}
_data._csrNameByAsset = nil
_data.CsrAssetName =
	function(entry)
		local metas = { Meta.Structure, Meta.WoodBlock, Meta.StoneBlock }
		if entry.key then
			for _, m in ipairs(metas) do
				local ok, v = pcall(function() return m[entry.key] end)
				if ok and v and v.Name then
					local ok2, n = pcall(v.Name)
					if ok2 and n then return n end
				end
			end
		end
		if not _data._csrNameByAsset then
			_data._csrNameByAsset = {}
			for _, m in ipairs(metas) do
				for i = 1, #m do
					local k = m[i]
					local ok, n = pcall(function() return k.Name end)
					if ok and n then _data._csrNameByAsset[tostring(n)] = m[k] end
				end
			end
		end
		local v = _data._csrNameByAsset[entry.name]
		if v and v.Name then
			local ok, n = pcall(v.Name)
			if ok and n then return n end
		end
		return entry.name
	end
_data.CsrContent =
	function(id)
		if not Project.CsrSummary then return nil, 0 end
		if not _data.ProjectExists(id) then return nil, 0 end
		local project = _data.GetProject(id)
		if not project then return nil, 0 end
		local okg, goals = pcall(Project.GetGoalCount, project)
		goals = okg and goals or 0
		local c = _data._csrContentCache[id]
		if c and c.goals == goals then return c.text, c.lines end
		local text, lines = "", 0
		local ok, list = pcall(Project.CsrSummary, project)
		if ok and list then
			local parts = {}
			for i = 1, #list do
				if i > 10 then
					parts[#parts + 1] = "+" .. (#list - 10) .. " ..."
					break
				end
				parts[#parts + 1] = _data.CsrAssetName(list[i]) .. " x" .. list[i].count
			end
			text = table.concat(parts, "\n")
			lines = #parts
		end
		_data._csrContentCache[id] = { goals = goals, text = text, lines = lines }
		return text, lines
	end
_data.CsrHasContent =
	function(id)
		local t = _data.CsrContent(id)
		return t ~= nil and t ~= ""
	end

-- [CastleStoryRework] numerotation stable des projets : 1, 2, 3... par type, dans l'ordre de creation
_data._projectNumbers = {}
_data._projectCounters = {}
_data.ProjectNumber =
	function(id, projectType)
		local n = _data._projectNumbers[id]
		if n then return n end
		local key = tostring(projectType)
		n = (_data._projectCounters[key] or 0) + 1
		_data._projectCounters[key] = n
		_data._projectNumbers[id] = n
		return n
	end
'@),
        @(@'
		if id ~= Data.Project.knightId and id ~= Data.Project.archerId then
			local tooltipPath
'@, @'
		if id ~= Data.Project.knightId and id ~= Data.Project.archerId and not _data.CsrHasContent(id) then
			local tooltipPath
'@),
        @(@'
		_projectPanels[id].title = p
		_projectPanels[id].AddPanel(p)
		end
'@, @'
		_projectPanels[id].title = p
		_projectPanels[id].AddPanel(p)
		end

		-- [CastleStoryRework] contenu du chantier, affiche au survol
		do
		local function csrVisible() return _GetHover(id) and _data.CsrHasContent(id) end
		local function csrHeight() local _, n = _data.CsrContent(id) return (n or 0) * 22 + 16 end
		local bg =
			Panels.Image:New()
			.SetWidgetHandle(Widgets.LayoutElement, Handles.Visible, ||csrVisible())
			.SetWidgetHandle(Widgets.LayoutElement, Handles.IgnoreLayout, ||true, true)
			.SetWidgetHandle(Widgets.LayoutElement, Handles.AnchorMin, ||Vector2.New(0.5, 1), true)
			.SetWidgetHandle(Widgets.LayoutElement, Handles.AnchorMax, ||Vector2.New(0.5, 1), true)
			.SetWidgetHandle(Widgets.LayoutElement, Handles.Pivot, ||Vector2.New(0.5, 0), true)
			.SetWidgetHandle(Widgets.LayoutElement, Handles.AnchoredPosition, ||Vector2.New(0, 8), true)
			.SetWidgetHandle(Widgets.LayoutElement, Handles.AnchoredWidth, ||240, true)
			.SetWidgetHandle(Widgets.LayoutElement, Handles.AnchoredHeight, ||csrHeight())
			.SetWidgetHandle(Widgets.Image, Handles.Enabled, ||true, true)
			.SetWidgetHandle(Widgets.Image, Handles.Raycasts, ||false, true)
			.SetWidgetHandle(Widgets.Image, Handles.Color, ||Color.New(22/255,22/255,22/255,0.92), true)
		_projectTaskPanels[id].ev_refresh:AddListener(||bg.Refresh())
		_projectPanels[id].csrContentBg = bg
		_projectPanels[id].AddPanel(bg)

		local lbl =
			Panels.Label:New()
			.SetWidgetHandle(Widgets.LabelLayoutElement, Handles.Visible, ||csrVisible())
			.SetWidgetHandle(Widgets.LabelLayoutElement, Handles.IgnoreLayout, ||true, true)
			.SetWidgetHandle(Widgets.LabelLayoutElement, Handles.AnchorMin, ||Vector2.New(0.5, 1), true)
			.SetWidgetHandle(Widgets.LabelLayoutElement, Handles.AnchorMax, ||Vector2.New(0.5, 1), true)
			.SetWidgetHandle(Widgets.LabelLayoutElement, Handles.OffsetMin, ||Vector2.New(-112, 16), true)
			.SetWidgetHandle(Widgets.LabelLayoutElement, Handles.OffsetMax, ||Vector2.New(112, csrHeight()))
			.SetWidgetHandle(Widgets.Label, Handles.Enabled, ||true, true)
			.SetWidgetHandle(Widgets.Label, Handles.Raycasts, ||false, true)
			.SetWidgetHandle(Widgets.Label, Handles.Text, ||(_data.CsrContent(id)) or "")
			.SetWidgetHandle(Widgets.Label, Handles.Color, ||White, true)
			.SetWidgetHandle(Widgets.Label, Handles.FontSize, ||16, true)
			.SetWidgetHandle(Widgets.Label, Handles.Alignment, ||Alignment.MiddleLeft, true)
			.SetWidgetHandle(Widgets.Image, Handles.Raycasts, ||false, true)
		_projectTaskPanels[id].ev_refresh:AddListener(||lbl.Refresh())
		_projectPanels[id].csrContentLabel = lbl
		_projectPanels[id].AddPanel(lbl)
		end
'@)
    )
    Backup $menu
    foreach ($p in $pairs) {
        $o = ($p[0] -replace "`r?`n", "`r`n")
        $n = ($p[1] -replace "`r?`n", "`r`n")
        if (-not $m.Contains($o)) { throw "[Lua] Menu_TaskList.lua : bloc attendu introuvable." }
        $m = $m.Replace($o, $n)
    }
    [System.IO.File]::WriteAllText($menu, $m, (New-Object System.Text.ASCIIEncoding))
    Write-Host "[Lua] liste des taches : chantiers numerotes, contenu au survol"
}

# --- 3b. Construction : nouveau chantier a chaque clic sur Blocs/Structures/Blueprints (Lua, Latin-1)
# (la partie C# est dans le plugin mods/AI : InputModeController ne revient plus au dernier chantier Bâtir)
$gm = Join-Path $GameDir 'Info\Lua\LUI\Menus\GameMenu.lua'
$latin1 = [System.Text.Encoding]::GetEncoding(28591)
function CRLF($t) { ($t -replace "`r?`n", "`r`n") }
$g = [System.IO.File]::ReadAllText($gm, $latin1)
if ($g -match 'CastleStoryRework') {
    Write-Host "[Lua] GameMenu deja modifie." -ForegroundColor Green
} else {
    $anchor = "_m.onSetSelectedProject = Event.New()`r`n_m.onDeselectBuildProject = Event.New()`r`n"
    if (-not $g.Contains($anchor)) { throw "[Lua] GameMenu.lua : point d'insertion introuvable." }
    $track = @'
-- [CastleStoryRework] Nouveau chantier a chaque clic sur "Blocs"/"Structures".
-- Avant : le chantier qui vient d'etre cree restait selectionne, donc toutes les constructions
-- suivantes s'y ajoutaient. Maintenant on retient le chantier selectionne AUTOMATIQUEMENT apres
-- sa creation : s'il contient deja des plans, "Blocs"/"Structures"/"Blueprints" creent un nouveau
-- chantier ; s'il est encore vide, on le reutilise. Pour agrandir un chantier existant,
-- on le choisit soi-meme dans la liste des taches, puis "Blocs".
_m._csrAwaitingNew = false
_m._csrAutoProject = nil
_m.onSetSelectedProject:AddListener(function()
	local sel = Data.Project:GetSelected()
	if _m._csrAwaitingNew and Data.Project:IsSelectedOfTypeBuild() then
		_m._csrAutoProject = sel
		_m._csrAwaitingNew = false
	elseif sel ~= _m._csrAutoProject then
		_m._csrAutoProject = nil
	end
end)
_m.CsrContinueSelectedBuild = function()
	if not Data.Project:IsSelectedOfTypeBuild() then return false end
	local sel = Data.Project:GetSelected()
	if sel ~= _m._csrAutoProject then return true end -- choisi dans la liste des taches
	local ok, goals = pcall(Project.GetGoalCount, sel)
	return ok and (goals == nil or goals == 0) -- chantier cree automatiquement mais encore vide : on le reutilise
end
_m.CsrStartNewBuild = function()
	_m._csrAwaitingNew = true
	_m._csrAutoProject = nil
end

'@
    $g = $g.Replace($anchor, $anchor + "`r`n" + (CRLF $track))
    foreach ($pair in @(@('_stoneBlockKey', 'BricksPanelButtonPressed'), @('_stockpileKey', 'StructuresPanelButtonPressed'))) {
        $old = "`t`tif Data.Project:IsSelectedOfTypeBuild() then`r`n`t`t`tPicking.SetHeldBlueprint($($pair[0]))`r`n`t`t`th:Open()`r`n`t`telseif Data.Project:HasSelected() then `r`n`t`t`tData.Project:SetSelection(Data.Project:GetIdle(), true)`r`n`t`t`tInputModeController.$($pair[1])()"
        $new = "`t`tif _m.CsrContinueSelectedBuild() then -- [CastleStoryRework] chantier choisi dans la liste : on l'agrandit`r`n`t`t`tPicking.SetHeldBlueprint($($pair[0]))`r`n`t`t`th:Open()`r`n`t`telseif Data.Project:HasSelected() then `r`n`t`t`t_m.CsrStartNewBuild() -- [CastleStoryRework] sinon : nouveau chantier`r`n`t`t`tData.Project:SetSelection(Data.Project:GetIdle(), true)`r`n`t`t`tInputModeController.$($pair[1])()"
        if (-not $g.Contains($old)) { throw "[Lua] GameMenu.lua : bouton $($pair[1]) introuvable." }
        $g = $g.Replace($old, $new)
    }
    $libOld = @'
h.OnAction = function() 
	if not UIGame.IsPaused() then
		if Data.Project:IsSelectedOfTypeBuild() then
			h:Open()
			Picking.SetIsSelectingBlueprints(true)
			_m.onSetInputMode:Invoke()
		end
	end
end
'@
    $libNew = @'
h.OnAction = function() 
	if not UIGame.IsPaused() then
		if _m.CsrContinueSelectedBuild() then -- [CastleStoryRework] chantier choisi dans la liste : bibliotheque pour ce chantier
			h:Open()
			Picking.SetIsSelectingBlueprints(true)
			_m.onSetInputMode:Invoke()
		elseif Data.Project:HasSelected() then -- [CastleStoryRework] sinon : nouveau chantier (un 2e clic ouvre la bibliotheque)
			_m.CsrStartNewBuild()
			Data.Project:SetSelection(Data.Project:GetIdle(), true)
			InputModeController.BricksPanelButtonPressed() -- (BlueprintsPanelButtonPressed n'est jamais remis a zero par le jeu)
		end
	end
end
'@
    $libOld = CRLF $libOld; $libNew = CRLF $libNew
    if (-not $g.Contains($libOld)) { throw "[Lua] GameMenu.lua : bouton bibliotheque introuvable." }
    $g = $g.Replace($libOld, $libNew)
    Backup $gm
    [System.IO.File]::WriteAllText($gm, $g, $latin1)
    Write-Host "[Lua] Blocs/Structures/Blueprints : nouveau chantier a chaque fois"
}

# --- 3c. Bouton de vitesse : affiche la vitesse actuelle (Lua, Latin-1) ------------------
$g = [System.IO.File]::ReadAllText($gm, $latin1)
if ($g -match 'CsrSpeedLabel') {
    Write-Host "[Lua] bouton de vitesse deja modifie." -ForegroundColor Green
} else {
    $old = "`th.Label = ||GetLocalized(`"##gamemenu_topmenu_speedx2`")`r`n`th.hasFgLabel = true`r`n`th.OnAction = ||MenuCalls.ToggleSpeedX2()"
    $new = "`th.Label = ||(CsrSpeedLabel and (`"Vitesse `" .. CsrSpeedLabel())) or GetLocalized(`"##gamemenu_topmenu_speedx2`") -- [CastleStoryRework] vitesse actuelle`r`n`th.hasFgLabel = true`r`n`th.OnAction = ||MenuCalls.ToggleSpeedX2()"
    if (-not $g.Contains($old)) { throw "[Lua] GameMenu.lua : bouton de vitesse introuvable." }
    $g = $g.Replace($old, $new)
    [System.IO.File]::WriteAllText($gm, $g, $latin1)
    Write-Host "[Lua] bouton de vitesse : vitesse actuelle affichee"
}

# --- 3e. Blueprints sauvegardes : 20 au lieu de 16 (Lua, Latin-1) -------------------------
$g = [System.IO.File]::ReadAllText($gm, $latin1)
if ($g -match 'local maxCompound = 20') {
    Write-Host "[Lua] limite de blueprints deja a 20." -ForegroundColor Green
} elseif ($g.Contains("local maxCompound = 16`r`n")) {
    $g = $g.Replace("local maxCompound = 16`r`n", "local maxCompound = 20 -- [CastleStoryRework] 16 a l origine`r`n")
    [System.IO.File]::WriteAllText($gm, $g, $latin1)
    Write-Host "[Lua] limite de blueprints : 20"
} else { Write-Host "[Lua] GameMenu.lua : limite de blueprints introuvable." -ForegroundColor Yellow }

# --- 3d. Echelle dans le menu Structures (Lua ; la structure est creee par le plugin mods/AI) ----
$ms = Join-Path $GameDir 'Info\Lua\LUI\Meta\Meta_Structure.lua'
$m = [System.IO.File]::ReadAllText($ms, $latin1)
# anciennes versions de la ligne : icone remplacee par celle dessinee par le plugin
if ($m -match 'CsrEchelle' -and $m -notmatch 'CsrLadderIcon') {
    $m = [regex]::Replace($m, '(CsrEchelle.*?Icon = \|\|)(IconKeys\.Ladder|IconKeys\._Painting_Tall)(:Get64\(\))', '$1(CsrLadderIcon and CsrLadderIcon()) or IconKeys._Painting_Tall$3')
    [System.IO.File]::WriteAllText($ms, $m, $latin1)
}
if ($m -match 'CsrEchelle') {
    Write-Host "[Lua] echelle deja dans le menu Structures." -ForegroundColor Green
} else {
    $anchor = '_t.Add(AssetKey.New("Blueprints", "PaintingTall"),'
    $i = $m.IndexOf($anchor)
    if ($i -lt 0) { throw "[Lua] Meta_Structure.lua : entree PaintingTall introuvable." }
    $eol = $m.IndexOf("`n", $i) + 1
    $line = "_t.Add(AssetKey.New(`"Blueprints`", `"CsrEchelle`"),`t`t`t{ Name = ||`"Echelle`",`t`t`t`t`t`t`t`t`t`tIcon = ||(CsrLadderIcon and CsrLadderIcon()) or IconKeys._Painting_Tall:Get64(),`t`t`t`tHotkey = `"`",`tgroupId = 6 }) -- [CastleStoryRework] echelle`r`n"
    Backup $ms
    $m = $m.Insert($eol, $line)
    [System.IO.File]::WriteAllText($ms, $m, $latin1)
    Write-Host "[Lua] echelle ajoutee au menu Structures"
}
if ($m -match 'CsrDemiEchelle') {
    Write-Host "[Lua] demi-echelle deja dans le menu Structures." -ForegroundColor Green
} else {
    $anchor = '_t.Add(AssetKey.New("Blueprints", "CsrEchelle"),'
    $i = $m.IndexOf($anchor)
    if ($i -lt 0) { throw "[Lua] Meta_Structure.lua : entree CsrEchelle introuvable." }
    $eol = $m.IndexOf("`n", $i) + 1
    $line = "_t.Add(AssetKey.New(`"Blueprints`", `"CsrDemiEchelle`"),`t`t{ Name = ||`"Demi-echelle`",`t`t`t`t`t`t`t`t`tIcon = ||(CsrLadderIcon and CsrLadderIcon()) or IconKeys._Painting_Small:Get64(),`t`t`t`tHotkey = `"`",`tgroupId = 6 }) -- [CastleStoryRework] demi-echelle`r`n"
    Backup $ms
    $m = $m.Insert($eol, $line)
    [System.IO.File]::WriteAllText($ms, $m, $latin1)
    Write-Host "[Lua] demi-echelle ajoutee au menu Structures"
}

# --- 3f. Cristal bleu : bouton « garder le cristal bleu » des carrieres et tunnels (plugin IA >= 0.28) ---
$gmCrystal = Join-Path $GameDir 'Info\Lua\LUI\Menus\GameMenu.lua'
$g = [System.IO.File]::ReadAllText($gmCrystal, $latin1)
if ($g -match 'KeepBlueCrystal') {
    Write-Host "[Lua] bouton cristal bleu deja present." -ForegroundColor Green
} else {
    Backup $gmCrystal
    foreach ($kind in @(@('quarry','Quarry'), @('tunnel','Tunnel'))) {
        $k = $kind[0]; $K = $kind[1]
        $a = "_m.mh.${k}KeepBrimstone = h"
        $i = $g.IndexOf($a)
        if ($i -lt 0) { throw "[Lua] GameMenu.lua : $a introuvable." }
        $e = $g.IndexOf('end', $i); $e = $g.IndexOf("`n", $e) + 1
        $b = "`r`n--${k}.options.KeepBlueCrystal [CastleStoryRework] (drapeau 8 = NE PAS garder le cristal bleu)`r`n" +
             "do`r`nlocal h = MenuHandle.New()`r`n" +
             "h.Visible = ||Data.Project:IsSelectedOfType${K}()`r`n" +
             "h.Icon = ||IconKeys._Raw_Blue_Crystal:Get64()`r`nh.IconColor = ||White`r`nh.IconSize = ||64`r`n" +
             "h.Label = ||`"Garder le cristal bleu`"`r`n" +
             "h.OnAction = function() if not UIGame.IsPaused() and Data.Project:IsSelectedOfType${K}() then Data.Project:GetSelected():ToggleResourceTypeFlag(8) end end`r`n" +
             "h.hasHotkey = false`r`n" +
             "h.Highlight = function() if Data.Project:IsSelectedOfType${K}() and not Data.Project:GetSelected():GetResourceTypeFlag(8) then return HighlightMode.All end return HighlightMode.None end`r`n" +
             "h.TooltipPath = ||{`"Task`", `"Quarry`", `"KeepIron`"}`r`nh.onRefreshHighlight = Event.New()`r`n`r`n" +
             "_m.onResourceTypeKeptChanged:AddListener(||h.onRefreshHighlight:Invoke())`r`n" +
             "_m.sh.${k}.ev_onLoad:AddListener(function(m, sh) m.AddMenuHandleToggle(h, sh) end)`r`n`r`n" +
             "_m.mg.projectContext:AddChild(h)`r`n_m.mh.${k}KeepBlueCrystal = h`r`nend`r`n"
        $g = $g.Insert($e, $b)
    }
    [System.IO.File]::WriteAllText($gmCrystal, $g, $latin1)
    Write-Host "[Lua] bouton « garder le cristal bleu » ajoute aux carrieres et tunnels"
}

# --- 4. Steam (blueprints Workshop / Cloud) ------------------------------------------------
$appid = Join-Path $GameDir 'steam_appid.txt'
if (-not (Test-Path -LiteralPath $appid)) {
    [System.IO.File]::WriteAllText($appid, '227860')
    Write-Host "[Steam] steam_appid.txt cree (227860)"
}

Write-Host ""
Write-Host "Termine. Sauvegardes : fichiers *.orig a cote des fichiers modifies." -ForegroundColor Green
Write-Host "Etapes suivantes : installer BepInEx 5 x64 dans $GameDir, puis lancer mods\Diag\build.bat et mods\AI\build.bat."

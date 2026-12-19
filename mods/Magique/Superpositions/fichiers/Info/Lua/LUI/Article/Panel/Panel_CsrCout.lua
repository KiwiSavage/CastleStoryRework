-- [CastleStoryRework] coût de construction d'un plan, pour les infobulles du menu de construction.

-- Argument : plan = "CsrPortail" (nom du plan dans la fabrique Blueprints), fallback = texte si le coût est introuvable
-- (clé de language.csv si elle commence par « ## », traduite selon la langue du jeu).

-- Réutilise le panneau Recipe du jeu (icône + « 2x Nom ») avec la liste {ressource, nombre} lue par CsrCoutPlan (C#).

local _arg = unpack({...}) or {}



local _list = {}

local ok, cout = pcall(function() return CsrCoutPlan and CsrCoutPlan(_arg.plan) end)

if ok and type(cout) == "table" then

	for i = 1, #cout do

		local e = cout[i]

		local res = nil

		if e.name == "PurifiedBlueCrystal" then

			res = CsrResourceCristal

		else

			local okR, r = pcall(function() return Resource[e.name] end)

			if okR then res = r end

		end

		local okM, m = pcall(function() return res ~= nil and Meta.Resource[res] end)

		if res ~= nil and okM and m then table.insert(_list, {res, e.count}) end

	end

end



local _p = nil

if #_list > 0 and Data.Article.Panel.Recipe and Data.Recipe then

	local R = Data.Recipe

	local old = R.GetResourceInfos

	R.GetResourceInfos = function() return _list end

	local okP, p = pcall(Data.Article.Panel.Recipe, {showInput = true, showOutput = false, showCount = true, menu = _arg.menu, t_path = _arg.t_path})

	R.GetResourceInfos = old

	if okP and p then _p = p end

end



if not _p then

	local fallback = _arg.fallback or ""

	_p = Data.Article.Panel.MiniLabel({Text = ||(string.sub(fallback, 1, 2) == "##" and GetLocalized(fallback) or fallback), menu = _arg.menu, t_path = _arg.t_path})

end



return _p

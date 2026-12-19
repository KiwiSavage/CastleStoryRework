-- [CastleStoryRework] infobulle de la fournaise magique dans le menu de construction (plugin Magique)

local _t = {

	{

		type = "MiniLabel",

		-- textes de language.csv (anglais et français, plugin Magique) : langue du jeu
		Text = ||"<color=#" .. HexCastleYellow .. ">" .. GetLocalized("##gamemenu_constructionwheel_csr_fournaisemagique") .. "</color>"

		.. "\n\n" .. GetLocalized("##tooltip_csr_fournaisemagique_info")

		.. "\n\n<color=#" .. HexCastleYellow .. ">" .. GetLocalized("##tooltip_csr_cout") .. "</color>",

	},

	{

		type = "CsrCout",

		plan = "CsrFournaiseMagique",

		fallback = "##tooltip_csr_cout_fournaise",

	},

}

if CsrRecipeCristal then

	table.insert(_t, {

		type = "MiniLabel",

		Text = ||"<color=#" .. HexCastleYellow .. ">" .. GetLocalized("##tooltip_csr_recette") .. "</color> " .. GetLocalized("##resource_purifiedbluecrystal"),

	})

	table.insert(_t, {

		type = "Recipe",

		recipe = CsrRecipeCristal,

		showInput = true,

		showOutput = false,

		showCount = true,

	})

end

return _t

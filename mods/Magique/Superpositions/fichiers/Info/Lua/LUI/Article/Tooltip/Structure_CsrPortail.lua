-- [CastleStoryRework] infobulle du portail dans le menu de construction (plugin Magique)

return {

	{

		type = "MiniLabel",

		-- textes de language.csv (anglais et français, plugin Magique) : langue du jeu
		Text = ||"<color=#" .. HexCastleYellow .. ">" .. GetLocalized("##gamemenu_constructionwheel_csr_portail") .. "</color>"

		.. "\n\n" .. GetLocalized("##tooltip_csr_portail_info")

		.. "\n\n<color=#" .. HexCastleYellow .. ">" .. GetLocalized("##tooltip_csr_cout") .. "</color>",

	},

	{

		type = "CsrCout",

		plan = "CsrPortail",

		fallback = "##tooltip_csr_cout_portail",

	},

}

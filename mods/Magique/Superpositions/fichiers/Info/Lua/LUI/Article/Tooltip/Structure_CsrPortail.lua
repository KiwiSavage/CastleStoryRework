-- [CastleStoryRework] infobulle du portail dans le menu de construction (plugin Magique)

return {

	{

		type = "MiniLabel",

		Text = ||"<color=#" .. HexCastleYellow .. ">Portail</color>"

		.. "\n\nRelie les portails construits : un Bricktron qui entre dans l'un ressort par un autre."

		.. "\n\nLe cristal purifié se raffine dans la fournaise magique (cristal bleu ×4 + chaleur au soufre → 1 cristal purifié)."

		.. "\n\n<color=#" .. HexCastleYellow .. ">Coût</color> :",

	},

	{

		type = "CsrCout",

		plan = "CsrPortail",

		fallback = "Cristal purifié ×2, bloc de pierre ×2",

	},

}

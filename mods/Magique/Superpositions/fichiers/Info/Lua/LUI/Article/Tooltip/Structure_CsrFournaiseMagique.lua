-- [CastleStoryRework] infobulle de la fournaise magique dans le menu de construction (plugin Magique)

local _t = {

	{

		type = "MiniLabel",

		Text = ||"<color=#" .. HexCastleYellow .. ">Fournaise magique</color>"

		.. "\n\nRaffine le cristal bleu en cristal purifié, qui sert à construire les portails. Se chauffe au soufre comme la fournaise."

		.. "\n\n<color=#" .. HexCastleYellow .. ">Coût</color> :",

	},

	{

		type = "CsrCout",

		plan = "CsrFournaiseMagique",

		fallback = "Comme la fournaise",

	},

}

if CsrRecipeCristal then

	table.insert(_t, {

		type = "MiniLabel",

		Text = ||"<color=#" .. HexCastleYellow .. ">Recette</color> : cristal purifié",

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

// NomMode : en partie, le nom du mode affiché est « Rival » (et la difficulté Rival) quand le Rival est actif.
// Cause (0.1.0) : la partie Rival tourne sur les fichiers de la Conquête et se sauvegarde en mode « conquest »
// (ModeRival.SauverPrefix, pour qu'elle se recharge sans le plugin). Une partie Rival rechargée a donc pour mode la
// Conquête et pour preset un preset Conquête : UIGame.GetModeName() / GetPresetName() rendaient « ##mode_conquest » et
// « ##mode_conquest_preset_normal » (titre de l'introduction, sous-titre de la victoire et de la défaite). Le panneau
// des factions (conquest/Menu/ConquestFactionPlayersPanel.lua) écrit lui « ##mode_conquest » en dur, en nouvelle
// partie comme au chargement (corrigé par une superposition qui suit GetModeName).
// Affichage seulement : GameParam.Gamemode, GameParam.Preset et l'écriture de la sauvegarde ne changent pas.
// Rival actif = mode ou preset Rival choisi au menu (nouvelle partie), ou faction Rival démarrée par le cerveau Lua
// (CsrRivalDemarrer, appelé aussi au chargement d'une partie Rival).
using System;
using Brix.Assets;
using HarmonyLib;
using MoonSharp.Interpreter;

namespace CastleStoryRework.Rival
{
    internal static class NomMode
    {
        const string CleConquete = "##mode_conquest";
        const string CleRival = "##mode_rival";
        const string PrefixePresetConquete = "##mode_conquest_preset_";

        // valeurs Lua créées une fois (DynValue est une structure dans le MoonSharp du jeu) : GetModeName est lu à chaque
        // image tant qu'un dialogue est ouvert
        static readonly DynValue _rival = DynValue.NewString(CleRival);
        static readonly DynValue _facile = DynValue.NewString("##mode_rival_preset_facile");
        static readonly DynValue _normal = DynValue.NewString("##mode_rival_preset_normal");
        static readonly DynValue _difficile = DynValue.NewString("##mode_rival_preset_difficile");

        internal static void Init(Harmony h)
        {
            try
            {
                h.Patch(AccessTools.Method(typeof(UIGameObserver), "lua_GetModeName"),
                    postfix: new HarmonyMethod(typeof(NomMode).GetMethod("ModePostfix")));
                Plugin.Log.LogInfo("Patch OK : Rival.NomMode (UIGameObserver.lua_GetModeName : « Rival » en partie Rival)");
            }
            catch (Exception e) { Plugin.Log.LogError("Rival.NomMode : patch GetModeName échoué : " + e.Message); }
            try
            {
                h.Patch(AccessTools.Method(typeof(UIGameObserver), "lua_GetPresetName"),
                    postfix: new HarmonyMethod(typeof(NomMode).GetMethod("PresetPostfix")));
                Plugin.Log.LogInfo("Patch OK : Rival.NomMode (UIGameObserver.lua_GetPresetName : difficulté Rival)");
            }
            catch (Exception e) { Plugin.Log.LogError("Rival.NomMode : patch GetPresetName échoué : " + e.Message); }
        }

        internal static bool RivalActif
        {
            get
            {
                if (GameParam.instance == null) return false;
                Asset_Gamemode m = GameParam.Gamemode;
                if (m != null && m is AssetRival) return true;
                if (GameParam.Preset is PresetRival) return true;
                return Cerveau.FactionRival != null;   // comparaison Unity : faux une fois la scène de la partie détruite
            }
        }

        public static void ModePostfix(ref DynValue __result)
        {
            try
            {
                if (__result.Type != DataType.String || __result.String != CleConquete) return;
                if (RivalActif) __result = _rival;
            }
            catch (Exception e) { Cerveau.Avertir("GetModeName", e); }
        }

        public static void PresetPostfix(ref DynValue __result)
        {
            try
            {
                if (__result.Type != DataType.String) return;
                string s = __result.String;
                if (s == null || !s.StartsWith(PrefixePresetConquete, StringComparison.Ordinal)) return;   // preset Rival : déjà bon
                if (!RivalActif) return;
                switch (Cerveau.Difficulte)
                {
                    case "Facile": __result = _facile; break;
                    case "Difficile": __result = _difficile; break;
                    default: __result = _normal; break;
                }
            }
            catch (Exception e) { Cerveau.Avertir("GetPresetName", e); }
        }
    }
}

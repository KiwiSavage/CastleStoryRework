// Vitesses de jeu : le bouton « Vitesse x2 » fait défiler x1 → x2 → x3 → x4 → x1 (jusqu'à VitesseMax).
//
// Le jeu (ClockConfig) associe chaque vitesse (enum ClockSpeed) à une échelle de temps dans ClockSpeedMap ;
// ToggleClockSpeed(2) bascule entre normal et « double ». On garde ce mécanisme (pause, reprise, refus en
// multijoueur) et on change seulement la valeur associée à « double » à chaque clic.
using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using CastleStoryRework.Commun;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Vitesse
    {
        static Type _clock, _speedEnum;
        static FieldInfo _map, _unpaused, _multiplayer;
        static MethodInfo _setTimeScale, _getPaused;

        internal static MethodInfo Init()
        {
            _clock = AccessTools.TypeByName("ClockConfig");
            if (_clock == null) return null;
            MethodInfo toggle = AccessTools.Method(_clock, "ToggleClockSpeed");
            if (toggle == null) return null;
            _speedEnum = toggle.GetParameters()[0].ParameterType;
            _map = AccessTools.Field(_clock, "ClockSpeedMap");
            _unpaused = AccessTools.Field(_clock, "_unpausedClockSpeed");
            _setTimeScale = AccessTools.Method(_clock, "SetTimeScale");
            _getPaused = AccessTools.PropertyGetter(_clock, "Paused");
            Type neo = AccessTools.TypeByName("Brix.Engine.Neo") ?? AccessTools.TypeByName("Neo");
            if (neo != null) _multiplayer = AccessTools.Field(neo, "multiplayer");
            return (_map != null && _unpaused != null && _setTimeScale != null) ? toggle : null;
        }

        static object Speed(int v) { return Enum.ToObject(_speedEnum, v); }

        // Prefix sur ClockConfig.ToggleClockSpeed(ClockSpeed speed).
        public static bool TogglePrefix(object[] __args)
        {
            try
            {
                int max = Plugin.MaxGameSpeed.Value;
                if (max <= 2 || __args == null || __args.Length < 1) return true;
                if (Convert.ToInt32(__args[0]) != 2) return true;                 // autre vitesse : jeu d'origine
                if (_multiplayer != null && Convert.ToBoolean(_multiplayer.GetValue(null))) return true;

                IDictionary map = (IDictionary)_map.GetValue(null);
                bool inDouble = Convert.ToInt32(_unpaused.GetValue(null)) == 2;
                float cur = inDouble ? Convert.ToSingle(map[Speed(2)]) : 1f;
                float next = inDouble ? Mathf.Round(cur) + 1f : 2f;
                if (next > max)
                {
                    // retour à x1 : on remet la valeur d'origine et on laisse le jeu désactiver la vitesse rapide
                    map[Speed(2)] = 2f;
                    Plugin.Log.LogInfo("[Vitesse] x1");
                    return true;
                }
                map[Speed(2)] = next;
                _unpaused.SetValue(null, Speed(2));
                bool paused = _getPaused != null && Convert.ToBoolean(_getPaused.Invoke(null, null));
                if (!paused) _setTimeScale.Invoke(null, new object[] { Speed(2) });
                Plugin.Log.LogInfo("[Vitesse] x" + next);
                return false;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Vitesse] " + e.Message);
                return true;
            }
        }

        // Pour l'étiquette du bouton (Lua, CsrSpeedLabel) : « Vitesse x2 » / « Speed x2 » selon la langue du jeu
        // (0.41.2 ; avant, « x2 » seul et « Vitesse » écrit en dur dans GameMenu.lua). Texte gardé tant que le
        // multiplicateur et la langue ne changent pas : le bouton est redessiné souvent.
        static string _label;
        static float _labelMult = -1f;
        static int _labelLangue = -1;

        internal static string Label()
        {
            float mult = 1f;
            try
            {
                if (_unpaused != null && Convert.ToInt32(_unpaused.GetValue(null)) == 2)
                    mult = Mathf.Round(Convert.ToSingle(((IDictionary)_map.GetValue(null))[Speed(2)]));
            }
            catch { }
            int langue = Langue.Version;
            if (_label == null || mult != _labelMult || langue != _labelLangue)
            {
                _labelMult = mult; _labelLangue = langue;
                _label = Langue.T("Vitesse x", "Speed x") + mult;
            }
            return _label;
        }
    }
}

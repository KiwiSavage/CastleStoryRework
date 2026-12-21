// Bricktrons bloqués : repère les ouvriers qui ne peuvent plus atteindre aucun bloc de leur chantier
// (murés, ou chantier devenu inaccessible) et les signale par un bandeau en haut de l'écran.
// Un clic sur le bandeau (ou la touche TouchePourAllerVoir, F7) sélectionne le suivant et y amène la caméra
// (UIGameSelector.Select + CameraScript.FocusOnTarget, comme le jeu quand on centre sur la sélection).
//
// Détection, à partir de BuildGoal.IsMatchFor (postfix) :
//   - chaque bloc accepté ou pris remet le compteur à zéro ;
//   - au plus une fois par seconde et par ouvrier, un refus est vérifié : bloc inaccessible ?
//   - bloqué = depuis DelaiSecondes, au moins 3 refus « inaccessible », aucun bloc accessible, aucun bloc pris,
//     et l'ouvrier cherche toujours (dernière évaluation il y a moins de 10 s).
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Game.AI;
using CastleStoryRework.Commun;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public class Bloques : MonoBehaviour
    {
        class State { public float lastOk, lastSample, lastSeen, since; public int unreach; }

        static readonly Dictionary<Labor, State> _states = new Dictionary<Labor, State>();
        static readonly List<Labor> _stuck = new List<Labor>();
        static MethodInfo _select, _focus;
        static readonly List<Labor> _dead = new List<Labor>();
        static FieldInfo _camInstance;
        static int _cursor;
        static float _nextScan;
        static GUIStyle _style;
        static string _txt;
        static readonly GUIContent _contenuTxt = new GUIContent();
        static float _largeurTxt = -1f;
        static int _versionEcran = -1;   // échelle de l'écran du style en cache (Commun.Ecran)
        static int _txtCount;
        static int _txtLangue = -1;

        internal static void Init()
        {
            Type sel = AccessTools.TypeByName("Brix.UI.GameSelector.UIGameSelector");
            if (sel != null)
                foreach (MethodInfo m in sel.GetMethods(BindingFlags.Public | BindingFlags.Static))
                    if (m.Name == "Select" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(GameObject)) _select = m;
            Type cam = AccessTools.TypeByName("Brix.Input.CameraScript");
            if (cam != null)
            {
                _camInstance = AccessTools.Field(cam, "Instance");
                _focus = AccessTools.Method(cam, "FocusOnTarget");
            }
        }

        static State Get(Labor l)
        {
            State s;
            if (!_states.TryGetValue(l, out s)) { s = new State { lastOk = Time.time, since = Time.time }; _states[l] = s; }
            return s;
        }

        // Postfix sur BuildGoal.IsMatchFor, après celui de Livraison (priorité Last) : voit la réponse finale.
        public static void IsMatchForPostfix(BuildGoal __instance, Labor labor, bool __result)
        {
            if (Plugin.StuckDelay.Value <= 0f || labor == null || __instance == null) return;
            try
            {
                State s = Get(labor);
                float now = Time.time;
                s.lastSeen = now;
                if (__result) { s.lastOk = now; s.unreach = 0; s.since = now; return; }
                var canReach = Livraison.CanReach;   // 0.41.1 : délégué partagé, plus de MethodInfo.Invoke
                if (__instance.IsAnti || now - s.lastSample < 1f || canReach == null) return;
                s.lastSample = now;
                bool reach = canReach(__instance, labor);
                if (reach) { s.lastOk = now; s.unreach = 0; s.since = now; }
                else s.unreach++;
            }
            catch { }
        }

        // Appelé par Ordre.SelectedPostfix quand un bloc est vraiment retenu : un bloc pris = pas bloqué.
        public static void AcceptedPostfix(Labor labor)
        {
            if (labor == null) return;
            State s = Get(labor);
            s.lastOk = Time.time; s.unreach = 0; s.since = Time.time;
        }

        void Awake() { useGUILayout = false; }   // 0.41.1 : pas de passe de mise en page IMGUI (GUI.Button seul)

        void Update()
        {
            float delay = Plugin.StuckDelay.Value;
            if (delay <= 0f) return;
            float now = Time.time;
            if (now >= _nextScan)
            {
                _nextScan = now + 2f;
                _stuck.Clear();
                _dead.Clear();
                foreach (var kv in _states)
                {
                    Labor l = kv.Key; State s = kv.Value;
                    if (l == null || !l.gameObject.activeInHierarchy) { _dead.Add(l); continue; }
                    bool searching = now - s.lastSeen < 10f;
                    if (searching && s.unreach >= 3 && now - s.lastOk > delay) _stuck.Add(l);
                }
                foreach (Labor l in _dead) _states.Remove(l);
                if (_cursor >= _stuck.Count) _cursor = 0;
            }
            if (_stuck.Count > 0 && Input.GetKeyDown(Plugin.StuckKey.Value)) GoToNext();
        }

        void OnGUI()
        {
            if (_stuck.Count == 0 || Plugin.StuckDelay.Value <= 0f) return;
            if (_style == null || _versionEcran != Ecran.Version)
            {
                // police et taille suivent la hauteur de l'écran (16 px à 1080p)
                _versionEcran = Ecran.Version;
                _style = new GUIStyle(GUI.skin.button) { fontSize = Ecran.Police(16), fontStyle = FontStyle.Bold };
                _style.normal.textColor = new Color(1f, 0.85f, 0.3f);
                _style.hover.textColor = Color.white;
                _largeurTxt = -1f;
            }
            int langue = Langue.Version;
            if (_txt == null || _txtCount != _stuck.Count || _txtLangue != langue)   // texte refait seulement si le nombre ou la langue change
            {
                _txtCount = _stuck.Count;
                _txtLangue = langue;
                string s = _stuck.Count > 1 ? "s" : "";
                _txt = Langue.Francais
                    ? string.Format("{0} Bricktron{1} bloqué{1} — {2} ou clic pour aller voir", _stuck.Count, s, Plugin.StuckKey.Value)
                    : string.Format("{0} stuck Bricktron{1} — {2} or click to go see", _stuck.Count, s, Plugin.StuckKey.Value);
                _contenuTxt.text = _txt;
                _largeurTxt = -1f;
            }
            // largeur au texte (460 px au moins à 1080p) : un nom de touche long ou une autre langue ne déborde plus
            if (_largeurTxt < 0f) _largeurTxt = Ecran.Largeur(_style, _contenuTxt, 460f);
            if (GUI.Button(Ecran.Bandeau(Ecran.RangeeBloques, _largeurTxt, 34f), _contenuTxt, _style)) GoToNext();
        }

        static void GoToNext()
        {
            if (_stuck.Count == 0) return;
            if (_cursor >= _stuck.Count) _cursor = 0;
            Labor l = _stuck[_cursor++];
            try
            {
                if (_select != null) _select.Invoke(null, new object[] { l.gameObject });
                object cam = _camInstance == null ? null : _camInstance.GetValue(null);
                if (cam != null && _focus != null) _focus.Invoke(cam, null);
                Plugin.Log.LogInfo("[Bloqués] caméra sur " + l.name + " (" + _stuck.Count + " bloqué(s)).");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Bloqués] " + e.Message); }
        }
    }
}

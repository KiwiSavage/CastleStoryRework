// Voltrons : registre des volants, fonctions Lua des vagues, patchs Harmony, reprise après rechargement.
//
// Lua (superpositions de invasion.lua et conquest/Raid.lua, serveur seul), fonctions publiées par un postfix de
// Project.RegisterClass(Script) :
//   CsrEnnemisVolants(vague, budget) -> nombre de volants de la vague (0 si Volants = false, avant PremiereVague, ou
//     plafond MaxVolants atteint) ; le Lua retire nombre × CsrEnnemisCout() du budget avant les presets du jeu.
//   CsrVoltron(unité, cristal) : marque un Corruptron neuf comme volant et le confie à l'hôte.
//   CsrEnnemisBilan(vague, volants, total) : ligne de journal et, une fois par session, alerte à l'écran.
// Marqueur de sauvegarde : LuaDriver.UserTable (sauvegardé avec l'unité, vidé quand l'objet est recyclé) :
//   « CsrVolant » = true, « CsrVolantBalise » = "x;y;z", « CsrVolantPV » = PV max réduits. Sans le plugin, ces clés
//   sont ignorées : l'unité redevient un Corruptron au sol.
// Patchs (hôte) :
//   Locomotion4.BrixUpdate (préfixe) : sauté pour les volants (animation, chemin, collage au sol).
//   BricktronDamageReceiver.ApplyReactionServer (préfixe) : pas de recul / étourdissement d'un volant (les dégâts et
//     la mort restent ceux du jeu).
//   BricktronDamageReceiver._Kill (préfixe) : le volant est rendu au jeu (Labor réactivée, locomotion normale) juste
//     avant la mort, pour que la chute et la disparition soient celles d'un Corruptron.
//   Labor.Start (postfix) : après un chargement, les unités portant le marqueur reprennent le vol.
using System;
using System.Collections.Generic;
using System.Globalization;
using Brix.Engine;
using Brix.Game.AI;
using Brix.Game.AI.Damage;
using Brix.Lua;
using HarmonyLib;
using MoonSharp.Interpreter;
using UnityEngine;
using UnityEngine.Networking;

namespace CastleStoryRework.Ennemis
{
    internal static class Voltrons
    {
        internal const string CleMarqueur = "CsrVolant", CleBalise = "CsrVolantBalise", ClePV = "CsrVolantPV";

        static readonly List<Volant> _volants = new List<Volant>(32);
        static readonly Dictionary<Locomotion4, Volant> _parLoco = new Dictionary<Locomotion4, Volant>();
        static readonly Dictionary<GameObject, Volant> _parGo = new Dictionary<GameObject, Volant>();
        static int _nb;                                         // _volants.Count, lu par les préfixes

        // reprise après chargement : Labor démarrées, vérifiées une fois par seconde pendant 15 s
        static readonly List<Labor> _candidats = new List<Labor>(64);
        static readonly List<float> _candidatsDebut = new List<float>(64);
        static float _prochaineReprise, _finReprise;
        static int _repris;

        static bool _alerteMontree, _derniereOrage, _cristalAbsentSignale, _uniteAbsenteSignalee;
        static float _prochainBilanDiag;
        internal static int Coups;
        static readonly HashSet<string> _avertis = new HashSet<string>();

        internal static int Vivants { get { return _nb; } }

        internal static void Init(Harmony h)
        {
            try
            {
                h.Patch(AccessTools.Method(typeof(Project), "RegisterClass", new[] { typeof(Script) }),
                    postfix: new HarmonyMethod(typeof(Voltrons).GetMethod("RegisterClassPostfix")));
                Plugin.Log.LogInfo("Patch OK : Ennemis.RaidPresets (Project.RegisterClass : CsrEnnemisVolants, CsrVoltron, CsrEnnemisBilan)");
            }
            catch (Exception e) { Plugin.Log.LogError("Ennemis.RaidPresets : patch échoué : " + e.Message); }

            try
            {
                h.Patch(AccessTools.Method(typeof(Locomotion4), "BrixUpdate"),
                    prefix: new HarmonyMethod(typeof(Voltrons).GetMethod("BrixUpdatePrefix")));
                Plugin.Log.LogInfo("Patch OK : Ennemis.Vol (Locomotion4.BrixUpdate)");
            }
            catch (Exception e) { Plugin.Log.LogError("Ennemis.Vol : patch échoué : " + e.Message); }

            try
            {
                h.Patch(AccessTools.Method(typeof(BricktronDamageReceiver), "ApplyReactionServer"),
                    prefix: new HarmonyMethod(typeof(Voltrons).GetMethod("ReactionPrefix")));
                Plugin.Log.LogInfo("Patch OK : Ennemis.Reaction (BricktronDamageReceiver.ApplyReactionServer)");
            }
            catch (Exception e) { Plugin.Log.LogError("Ennemis.Reaction : patch échoué : " + e.Message); }

            try
            {
                h.Patch(AccessTools.Method(typeof(BricktronDamageReceiver), "_Kill"),
                    prefix: new HarmonyMethod(typeof(Voltrons).GetMethod("KillPrefix")));
                Plugin.Log.LogInfo("Patch OK : Ennemis.Mort (BricktronDamageReceiver._Kill)");
            }
            catch (Exception e) { Plugin.Log.LogError("Ennemis.Mort : patch échoué : " + e.Message); }

            try
            {
                h.Patch(AccessTools.Method(typeof(Labor), "Start"),
                    postfix: new HarmonyMethod(typeof(Voltrons).GetMethod("LaborStartPostfix")));
                Plugin.Log.LogInfo("Patch OK : Ennemis.Reprise (Labor.Start)");
            }
            catch (Exception e) { Plugin.Log.LogError("Ennemis.Reprise : patch échoué : " + e.Message); }
        }

        // ---------- Lua ----------

        public static void RegisterClassPostfix(Script script)
        {
            try
            {
                script.Globals.Set("CsrEnnemisVolants", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try { return DynValue.NewNumber(NombreVolants(Nombre(a, 0), Nombre(a, 1))); }
                    catch (Exception e) { Avertir("CsrEnnemisVolants", e); return DynValue.NewNumber(0); }
                }));
                script.Globals.Set("CsrEnnemisCout", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                    DynValue.NewNumber(Plugin.CoutVolant.Value)));
                script.Globals.Set("CsrVoltron", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try
                    {
                        Component u = Composant(a, 0);
                        if (u == null && !_uniteAbsenteSignalee)
                        {
                            _uniteAbsenteSignalee = true;
                            Plugin.Log.LogWarning("Ennemis : CsrVoltron a reçu une unité illisible ; elle reste un Corruptron au sol.");
                        }
                        Marquer(u, Composant(a, 1));
                    }
                    catch (Exception e) { Avertir("CsrVoltron", e); }
                    return DynValue.Nil;
                }));
                script.Globals.Set("CsrEnnemisBilan", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try { Bilan((int)Nombre(a, 0), (int)Nombre(a, 1), (int)Nombre(a, 2)); }
                    catch (Exception e) { Avertir("CsrEnnemisBilan", e); }
                    return DynValue.Nil;
                }));
            }
            catch (Exception e) { Plugin.Log.LogWarning("Ennemis : fonctions Lua non publiées : " + e.Message); }
        }

        static double Nombre(CallbackArguments a, int i)
        {
            if (a.Count <= i) return 0;
            DynValue v = a[i];
            return v.Type == DataType.Number ? v.Number : 0;
        }

        static Component Composant(CallbackArguments a, int i)
        {
            if (a.Count <= i || a[i].Type != DataType.UserData) return null;
            object o = null;
            try { o = a[i].ToObject<object>(); } catch { }
            return o as Component;
        }

        static int NombreVolants(double vague, double budget)
        {
            if (!Plugin.Volants.Value || Plugin.PartVolants.Value <= 0 || budget <= 0) return 0;
            if (Plugin.PremiereVague.Value > 0 && vague < Plugin.PremiereVague.Value) return 0;
            float part = Plugin.PartVolants.Value / 100f;
            _derniereOrage = Plugin.BonusOrage.Value > 0f && MeteoLien.OrageEnCours();
            if (_derniereOrage) part *= Plugin.BonusOrage.Value;
            part = Mathf.Min(part, 1f);
            int n = (int)Math.Floor(budget * part / Math.Max(1, Plugin.CoutVolant.Value));
            if (Plugin.MaxVolants.Value > 0) n = Math.Min(n, Math.Max(0, Plugin.MaxVolants.Value - _nb));
            return Math.Max(0, n);
        }

        static void Bilan(int vague, int volants, int total)
        {
            if (volants <= 0) return;
            string orage = _derniereOrage
                ? " (orage ×" + Plugin.BonusOrage.Value.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',') + ")" : "";
            Plugin.Log.LogInfo("Ennemis : vague " + vague + ", " + volants + " volant(s) sur " + total + " unités" + orage
                               + " ; " + _nb + " volant(s) en vol.");
            if (_alerteMontree) return;
            _alerteMontree = true;
            try
            {
                GameSignals.Invoke(GameSignals.OnAutoFadeDialog,
                    Commun.Langue.T("Des créatures volantes approchent ! Abritez vos Bricktrons sous des toits.",
                                    "Flying creatures incoming! Shelter your Bricktrons under roofs."), 6f);
            }
            catch (Exception e) { Avertir("alerte", e); }
        }

        // ---------- marquage et registre ----------

        static void Marquer(Component unite, Component cristal)
        {
            if (unite == null) return;
            LuaDriver driver = unite as LuaDriver ?? unite.GetComponent<LuaDriver>();
            GameObject go = unite.gameObject;
            GameObject cr = cristal != null ? cristal.gameObject : null;
            if (cr == null && !_cristalAbsentSignale)
            {
                _cristalAbsentSignale = true;
                Plugin.Log.LogWarning("Ennemis : cristal visé non reçu par CsrVoltron ; la balise du volant est son point d'apparition.");
            }
            Vector3 balise = cr != null ? cr.transform.position : go.transform.position;
            if (!Enregistrer(go, driver, balise, cr, true)) return;
            if (driver != null)
            {
                driver.UserTable[CleMarqueur] = true;
                driver.UserTable[CleBalise] = balise.x.ToString("R", CultureInfo.InvariantCulture) + ";"
                    + balise.y.ToString("R", CultureInfo.InvariantCulture) + ";" + balise.z.ToString("R", CultureInfo.InvariantCulture);
            }
        }

        static bool Enregistrer(GameObject go, LuaDriver driver, Vector3 balise, GameObject cristal, bool neuf)
        {
            if (go == null || _parGo.ContainsKey(go)) return false;
            Labor labor = go.GetComponent<Labor>();
            Locomotion4 loco = go.GetComponent<Locomotion4>();
            DamageReceiver pv = go.GetComponent<DamageReceiver>();
            if (labor == null || pv == null || pv.CurrentHP <= 0f) return false;

            // PV réduits une seule fois ; au rechargement, le maximum noté est remis s'il a été recalculé
            float pvMax = -1f;
            object o;
            if (driver != null && driver.UserTable.TryGetValue(ClePV, out o) && o != null)
            {
                try { pvMax = Convert.ToSingle(o, CultureInfo.InvariantCulture); } catch { pvMax = -1f; }
            }
            if (pvMax <= 0f)
            {
                pvMax = Mathf.Max(1f, pv.MaxHP * Plugin.PVVolants.Value / 100f);
                if (driver != null) driver.UserTable[ClePV] = (double)pvMax;
            }
            if (pv.MaxHP > pvMax + 0.5f) pv.MaxHP = pvMax;

            // La Labor n'est pas coupée ici : une unité neuve n'a pas encore lancé Labor.Start. Volant.Tick la coupe à
            // partir de la 2e image après l'enregistrement (LaborStartPostfix, tout de suite si Start arrive après).
            var v = new Volant(go, labor, loco, pv, balise, cristal) { PvMax = pvMax, ImageEnregistrement = Time.frameCount };
            _volants.Add(v);
            if (loco != null) _parLoco[loco] = v;
            _parGo[go] = v;
            _nb = _volants.Count;
            if (!neuf) _repris++;
            return true;
        }

        // PV max réduits remis s'ils ont été recalculés (set_CharacterLevel après la reprise) ; true si changés.
        internal static bool ImposerPV(Volant v)
        {
            try
            {
                if (v.Pv == null || v.PvMax <= 0f || v.Pv.MaxHP <= v.PvMax + 0.5f) return false;
                v.Pv.MaxHP = v.PvMax;
                return true;
            }
            catch (Exception e) { Avertir("PV d'un volant", e); return false; }
        }

        static void Retirer(int i, bool rendre)
        {
            Volant v = _volants[i];
            _volants.RemoveAt(i);
            if (v.Loco != null) _parLoco.Remove(v.Loco);
            if (v.Go != null) _parGo.Remove(v.Go);
            _nb = _volants.Count;
            v.Liberer();
            if (rendre && v.Labor != null) { try { v.Labor.enabled = true; } catch { } }
        }

        // ---------- patchs ----------

        public static bool BrixUpdatePrefix(Locomotion4 __instance)
        {
            return _nb == 0 || !_parLoco.ContainsKey(__instance);
        }

        public static bool ReactionPrefix(BricktronDamageReceiver __instance)
        {
            return _nb == 0 || !_parGo.ContainsKey(__instance.gameObject);
        }

        public static void KillPrefix(BricktronDamageReceiver __instance)
        {
            if (_nb == 0) return;
            try
            {
                Volant v;
                if (!_parGo.TryGetValue(__instance.gameObject, out v)) return;
                int i = _volants.IndexOf(v);
                if (i >= 0) Retirer(i, true);
            }
            catch (Exception e) { Avertir("mort d'un volant", e); }
        }

        public static void LaborStartPostfix(Labor __instance)
        {
            try
            {
                if (!NetworkServer.active || __instance == null) return;
                if (_nb > 0 && _parGo.ContainsKey(__instance.gameObject)) { __instance.enabled = false; return; }
                _candidats.Add(__instance);
                _candidatsDebut.Add(Time.time);
                _finReprise = Time.time + 15f;
            }
            catch { }
        }

        // ---------- image ----------

        internal static void Tick()
        {
            if (!NetworkServer.active)
            {
                if (_nb > 0 || _candidats.Count > 0) Vider();
                return;
            }
            float t = Time.time;
            if (_candidats.Count > 0 && t >= _prochaineReprise) { _prochaineReprise = t + 1f; Reprendre(t); }
            if (_nb == 0) return;

            float dt = Time.deltaTime;
            for (int i = _volants.Count - 1; i >= 0; i--)
            {
                Volant v = _volants[i];
                if (v.Go == null || !v.Go.activeInHierarchy || v.Pv == null) { Retirer(i, v.Labor != null); continue; }
                if (v.Pv.CurrentHP <= 0f) { Retirer(i, true); continue; }
                try { v.Tick(t, dt); }
                catch (Exception e) { Avertir("vol", e); }
            }
            Cibles.Tick();

            if (t >= _prochainBilanDiag)
            {
                _prochainBilanDiag = t + 60f;
                if (Coups > 0) { Plugin.Log.LogInfo("Ennemis : " + _nb + " volant(s) en vol, " + Coups + " coup(s) de griffe en 60 s."); Coups = 0; }
            }
        }

        static void Reprendre(float t)
        {
            for (int i = _candidats.Count - 1; i >= 0; i--)
            {
                Labor l = _candidats[i];
                bool fini = l == null || t - _candidatsDebut[i] > 15f;
                if (!fini)
                {
                    try
                    {
                        LuaDriver d = l.GetComponent<LuaDriver>();
                        object m;
                        if (d != null && d.UserTable.TryGetValue(CleMarqueur, out m) && m is bool && (bool)m)
                        {
                            fini = true;
                            if (Plugin.Volants.Value && !_parGo.ContainsKey(l.gameObject))
                                Enregistrer(l.gameObject, d, LireBalise(d, l.transform.position), null, false);
                        }
                    }
                    catch (Exception e) { fini = true; Avertir("reprise", e); }
                }
                if (fini) { _candidats.RemoveAt(i); _candidatsDebut.RemoveAt(i); }
            }
            if (_candidats.Count == 0 || t > _finReprise)
            {
                _candidats.Clear(); _candidatsDebut.Clear();
                if (_repris > 0) { Plugin.Log.LogInfo("Ennemis : " + _repris + " volant(s) rechargé(s)."); _repris = 0; }
            }
        }

        static Vector3 LireBalise(LuaDriver d, Vector3 defaut)
        {
            object o;
            if (!d.UserTable.TryGetValue(CleBalise, out o) || !(o is string)) return defaut;
            string[] p = ((string)o).Split(';');
            float x, y, z;
            if (p.Length == 3
                && float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x)
                && float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y)
                && float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out z))
                return new Vector3(x, y, z);
            return defaut;
        }

        static void Vider()
        {
            for (int i = _volants.Count - 1; i >= 0; i--) Retirer(i, _volants[i].Labor != null);
            _candidats.Clear(); _candidatsDebut.Clear();
            Cibles.Vider();
        }

        internal static void Avertir(string ou, Exception e)
        {
            string cle = ou + "|" + e.GetType().Name;
            if (_avertis.Count < 50 && _avertis.Add(cle)) Plugin.Log.LogWarning("Ennemis : " + ou + " : " + e.Message);
        }
    }
}

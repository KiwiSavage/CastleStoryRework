// Suivi des boutons Structures / Blocs (0.14.1) : quand ces panneaux refusent de s'ouvrir, dit où s'arrête le chemin
// bouton Lua -> InputModeController.Update -> StructuresModeButtonPressed / BricksModeButtonPressed -> UNetGroupe.CallCmdCreate
// -> sélection du nouveau chantier. Tout passe par la réflexion (Diag ne référence pas les assemblages du jeu) ; chaque
// étape écrit une ligne « [Panneaux] … », avec un plafond par session. Posé seulement si [Diagnostic]
// SuiviPanneauxConstruction est activé (désactivé par défaut depuis la relecture : RelaisProtege a corrigé le blocage).
using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Diag
{
    public static class Panneaux
    {
        const int Plafond = 300;
        static int _lignes;
        static Type _imc;
        static FieldInfo _fStruct, _fBricks, _fLock, _fPreS, _fPreB;
        static MethodInfo _mMode, _mDefault, _mStorage, _mBlueprints;

        public static int Patch(Harmony h)
        {
            _imc = AccessTools.TypeByName("Brix.Input.InputModeController");
            if (_imc == null) { Plugin.Instance.Logger.LogWarning("[Panneaux] InputModeController introuvable."); return 0; }
            _fStruct = AccessTools.Field(_imc, "structuresPanelButtonPressed");
            _fBricks = AccessTools.Field(_imc, "bricksPanelButtonPressed");
            _fLock = AccessTools.Field(_imc, "_buildModeLock");
            _fPreS = AccessTools.Field(_imc, "preStepStructures");
            _fPreB = AccessTools.Field(_imc, "preStepBricks");
            _mMode = AccessTools.Method(_imc, "GetCurrentMode");
            _mDefault = AccessTools.PropertyGetter(_imc, "DefaultMode");
            _mStorage = AccessTools.Method(_imc, "IsSelectingStorage");
            _mBlueprints = AccessTools.Method(_imc, "IsSelectingBlueprints");

            int n = 0;
            n += Poser(h, AccessTools.Method(_imc, "lua_structuresPanelButtonPressed"), "LuaStructuresPrefix");
            n += Poser(h, AccessTools.Method(_imc, "lua_bricksPanelButtonPressed"), "LuaBricksPrefix");
            n += Poser(h, AccessTools.Method(_imc, "Update"), "UpdatePrefix");
            n += Poser(h, AccessTools.Method(_imc, "StructuresModeButtonPressed"), "StructuresPrefix");
            n += Poser(h, AccessTools.Method(_imc, "BricksModeButtonPressed"), "BricksPrefix");
            n += Poser(h, AccessTools.Method(_imc, "SetCurrentMode"), "SetModePrefix");
            Type groupe = AccessTools.TypeByName("Brix.Game.Network.UNetGroupe");
            if (groupe != null)
            {
                n += Poser(h, AccessTools.Method(groupe, "CallCmdCreate"), "CallCmdCreatePrefix");
                n += Poser(h, AccessTools.Method(groupe, "CmdCreate"), "CmdCreatePrefix");
            }
            Type uis = AccessTools.TypeByName("UISelectable");
            if (uis != null)
            {
                _fSelectOnSpawn = AccessTools.Field(uis, "SelectOnSpawn");
                _mAffil = AccessTools.PropertyGetter(uis, "affiliation");
                _mIsSel = AccessTools.Method(uis, "IsSelectable");
                n += Poser(h, AccessTools.Method(uis, "OnStartClient"), "OnStartClientPrefix");
            }
            Type user = AccessTools.TypeByName("User");
            _mLocalUser = user == null ? null : (MemberInfo)AccessTools.Field(user, "LocalUser") ?? AccessTools.Property(user, "LocalUser");
            Type sel = AccessTools.TypeByName("Brix.UI.GameSelector.UIGameSelector");
            if (sel != null)
                n += Poser(h, AccessTools.Method(sel, "AddToSelection", new[] { typeof(GameObject) }), "AddToSelectionPrefix");
            if (sel != null)
                foreach (MethodInfo m in sel.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                    if (m.Name == "Select" && !m.IsGenericMethodDefinition)
                    {
                        ParameterInfo[] p = m.GetParameters();
                        if (p.Length >= 1 && p[0].ParameterType == typeof(GameObject)) n += Poser(h, m, "SelectPrefix");
                    }
            return n;
        }

        static int Poser(Harmony h, MethodBase m, string prefix)
        {
            if (m == null) { Plugin.Instance.Logger.LogWarning("[Panneaux] méthode introuvable pour " + prefix); return 0; }
            try { h.Patch(m, prefix: new HarmonyMethod(typeof(Panneaux).GetMethod(prefix))); return 1; }
            catch (Exception e) { Plugin.Instance.Logger.LogWarning("[Panneaux] " + m.Name + " : " + e.Message); return 0; }
        }

        static void Note(string s)
        {
            if (_lignes >= Plafond) return;
            _lignes++;
            Plugin.Instance.Logger.LogInfo("[Panneaux] " + s + (_lignes == Plafond ? " (plafond atteint, suivi arrêté)" : ""));
        }

        static object Lire(FieldInfo f, object inst) { try { return f == null ? "?" : f.GetValue(f.IsStatic ? null : inst); } catch { return "!"; } }
        static object Appel(MethodInfo m) { try { return m == null ? "?" : m.Invoke(null, null); } catch (Exception e) { return "!" + (e.InnerException ?? e).GetType().Name; } }

        static string Etat(object inst, FieldInfo pre)
        {
            return "mode " + Appel(_mMode) + ", défaut " + Appel(_mDefault) + ", verrou " + Lire(_fLock, null)
                + ", Alt " + Input.GetKey(KeyCode.LeftAlt) + ", préétape " + Lire(pre, inst)
                + ", sélection stockage " + Appel(_mStorage) + ", plans " + Appel(_mBlueprints);
        }

        public static void LuaStructuresPrefix() { Note("Lua : bouton Structures transmis (" + Etat(null, null) + ")."); }
        public static void LuaBricksPrefix() { Note("Lua : bouton Blocs transmis (" + Etat(null, null) + ")."); }

        public static void UpdatePrefix(object __instance)
        {
            if (_lignes >= Plafond) return;
            // un seul GetValue par champ et par image (le résultat est mis en boîte : deux lectures = deux allocations)
            object vs = Lire(_fStruct, null), vb = Lire(_fBricks, null);
            bool s = vs is bool && (bool)vs;
            bool b = vb is bool && (bool)vb;
            if (!s && !b) return;
            Note("Update : drapeau " + (s ? "Structures" : "") + (b ? " Blocs" : "") + " vu (" + Etat(__instance, s ? _fPreS : _fPreB) + ").");
        }

        public static void StructuresPrefix(object __instance) { Note("StructuresModeButtonPressed (" + Etat(__instance, _fPreS) + ")."); }
        public static void BricksPrefix(object __instance) { Note("BricksModeButtonPressed (" + Etat(__instance, _fPreB) + ")."); }
        public static void SetModePrefix(object __0) { Note("SetCurrentMode → " + __0 + " (était " + Appel(_mMode) + ")."); }
        public static void CallCmdCreatePrefix() { Note("UNetGroupe.CallCmdCreate (demande de nouveau chantier)."); }
        public static void CmdCreatePrefix() { Note("UNetGroupe.CmdCreate (création côté hôte)."); }
        public static void SelectPrefix(GameObject __0) { Note("UIGameSelector.Select(" + (__0 == null ? "null" : __0.name) + ")."); }
        public static void AddToSelectionPrefix(GameObject __0) { Note("UIGameSelector.AddToSelection(" + (__0 == null ? "null" : __0.name) + ")."); }

        static FieldInfo _fSelectOnSpawn;
        static MethodInfo _mAffil, _mIsSel;
        static MemberInfo _mLocalUser;

        static string Nom(object o) { var u = o as UnityEngine.Object; return o == null ? "null" : (u == null ? "détruit" : u.name + "#" + u.GetInstanceID()); }

        // Conditions de UISelectable.OnStartClient pour sélectionner un objet à son apparition : SelectOnSpawn, affiliation
        // présente, affiliation.UserCreator == User.LocalUser.gameObject, IsSelectable() ; la sélection passe ensuite par
        // Neo.Relais puis UIGameSelector.AddToSelection.
        public static void OnStartClientPrefix(Component __instance)
        {
            try
            {
                object sos = Lire(_fSelectOnSpawn, __instance);
                if (!(sos is bool) || !(bool)sos) return;
                object aff = null; try { aff = _mAffil == null ? null : _mAffil.Invoke(__instance, null); } catch { }
                object createur = "?";
                if (aff != null) { FieldInfo f = AccessTools.Field(aff.GetType(), "UserCreator"); if (f != null) createur = f.GetValue(aff); }
                object local = null;
                try { local = _mLocalUser is FieldInfo ? ((FieldInfo)_mLocalUser).GetValue(null) : _mLocalUser is PropertyInfo ? ((PropertyInfo)_mLocalUser).GetValue(null, null) : null; } catch { }
                object localGo = local is Component && (Component)local != null ? (object)((Component)local).gameObject : null;
                object selectionnable = "?"; try { selectionnable = _mIsSel == null ? "?" : _mIsSel.Invoke(__instance, null); } catch (Exception e) { selectionnable = "!" + (e.InnerException ?? e).GetType().Name; }
                Note("OnStartClient « " + __instance.name + " » : sélection à l'apparition demandée ; affiliation " + Nom(aff)
                    + ", créateur " + Nom(createur) + ", joueur local " + Nom(localGo)
                    + (createur != null && localGo != null && ReferenceEquals(createur, localGo) ? " (même)" : " (DIFFÉRENT)")
                    + ", sélectionnable " + selectionnable + ".");
            }
            catch (Exception e) { Note("OnStartClient : " + e.Message); }
        }
    }
}

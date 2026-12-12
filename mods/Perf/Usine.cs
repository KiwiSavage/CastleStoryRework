// Chargement des menus (mesuré le 3/12 : menu principal 7-8 s, fenêtres de dialogue 6-7 s) : 25 000 éléments
// d'interface créés par Factory.Instantiate. Pour CHAQUE objet créé, Factory.ReparentToDefault :
//   - recalcule le chemin complet du dossier par défaut (« /Jeu/UnclassedObjects », GameObjectExtender.FullPath :
//     liste + StringBuilder + chaîne) pour vérifier qu'il n'a pas changé ;
//   - y range l'objet avec Transform.SetParent(parent) en conservant sa position MONDE (calcul de matrices),
//     avant que le menu le re-range ailleurs (SetParent(…, false)) : 2 rangements par élément, 1,3-1,4 s par menu.
// Ici : le dossier par défaut est vérifié UNE fois (puis à chaque fois qu'il change) ; s'il est à l'origine (position 0,
// rotation nulle, échelle 1) — ce qui est le cas d'un objet créé par le jeu —, garder la position monde ou la position
// locale revient au même, et on range avec SetParent(parent, false), beaucoup moins coûteux. Sinon, comportement d'origine.
using System;
using Brix.External.Factories;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Perf
{
    public static class Usine
    {
        static AccessTools.FieldRef<Factory, Transform> _defaultParent;
        static readonly System.Collections.Generic.Dictionary<Transform, bool> _checkedParents = new System.Collections.Generic.Dictionary<Transform, bool>();
        static int _fast, _slow;

        // Menus : BaseMenu.OpenSelf reconstruit TOUT à chaque ouverture : BuilderUtility.InstantiateTree avec
        // InstantiateOnlyIfMissing = false (codé en dur) → chaque élément déjà créé est détruit (Object.Destroy) puis recréé.
        // Mesuré : 10 609 destructions = 2,8 s pour le menu principal, 7 906 = 2,9 s pour les fenêtres de dialogue, plus
        // la re-création. Avec true, les éléments existants sont gardés (puis re-rangés, réinitialisés et rafraîchis par
        // la suite de OpenSelf, comme d'habitude).
        public static void OnlyIfMissingPostfix(ref bool __result) { if (Plugin.ReuseMenuElements) __result = true; }

        // Éléments gardés : BasePanel.ParentToTrs les re-range quand même (SetParent) alors qu'ils sont déjà sous le bon
        // parent ; mesuré 1,26 s pour 9 627 éléments (fenêtres de dialogue). Unity recalcule tout même si le parent ne
        // change pas : on saute ce cas.
        static System.Reflection.FieldInfo _baseInstance;
        static int _sameParent;
        public static bool ParentToTrsPrefix(object __instance, Transform __0)
        {
            if (!Plugin.ReuseMenuElements || __0 == null) return true;
            try
            {
                if (_baseInstance == null) return true;
                UnityEngine.Component c = _baseInstance.GetValue(__instance) as UnityEngine.Component;
                if (c == null) return true;
                if (c.transform.parent == __0) { _sameParent++; return false; }
            }
            catch { }
            return true;
        }

        internal static void Init(Harmony h)
        {
            try
            {
                Type bp = AccessTools.TypeByName("Brix.UI.Builder.Panel.BasePanel");
                _baseInstance = AccessTools.Field(bp, "<BaseInstance>k__BackingField");
                h.Patch(AccessTools.Method(bp, "ParentToTrs"), prefix: new HarmonyMethod(typeof(Usine).GetMethod("ParentToTrsPrefix")));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Usine] rangement des éléments gardés : " + e.Message); }
            try
            {
                h.Patch(AccessTools.PropertyGetter(AccessTools.TypeByName("Brix.UI.Builder.Menu.BaseMenu"), "InstantiateOnlyIfMissing"),
                    postfix: new HarmonyMethod(typeof(Usine).GetMethod("OnlyIfMissingPostfix")));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Usine] menus : " + e.Message); }
            _defaultParent = AccessTools.FieldRefAccess<Factory, Transform>("_defaultParent");
            h.Patch(AccessTools.Method(typeof(Factory), "ReparentToDefault"),
                prefix: new HarmonyMethod(typeof(Usine).GetMethod("ReparentPrefix")));
        }

        public static bool ReparentPrefix(Factory __instance, Transform newObject)
        {
            if (!Plugin.FastFactory) return true;
            try
            {
                Transform p = _defaultParent(__instance);
                if (p == null || newObject == null) { _slow++; return true; }
                bool ok;
                if (!_checkedParents.TryGetValue(p, out ok))
                {
                    if (_checkedParents.Count > 64) _checkedParents.Clear();
                    ok = p.gameObject.FullPath() == __instance.InstantiatedObjectDefaultPath &&
                         p.position == Vector3.zero && p.rotation == Quaternion.identity && p.lossyScale == Vector3.one;
                    _checkedParents[p] = ok;
                    Plugin.Log.LogInfo("[Usine] dossier par défaut « " + __instance.InstantiatedObjectDefaultPath + " » : " +
                                       (ok ? "à l'origine, rangement rapide activé." : "pas à l'origine, comportement d'origine."));
                }
                if (!ok) { _slow++; return true; }
                newObject.SetParent(p, false);
                _fast++;
                return false;
            }
            catch { return true; }
        }
    }
}

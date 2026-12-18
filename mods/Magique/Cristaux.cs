// Cristaux magiques, étape 1 (v0.27) : faire apparaître les cristaux bleus sous terre.
//
// Le studio avait prévu des filons de cristal bleu (type de voxel 38 « RocheCristal ») dans la couche profonde du
// terrain : bruit « Noise.BlueCrystalNoise » (seuil 0,715, dans les 10 premières couches de la profondeur), activé
// par le réglage de mode de jeu « blueCrystalDeeplayer » (GameLoader.ReadPresetDeepResourcesSettings), qu'aucun mode
// n'active. La couche profonde est calculée à la demande (DeepLayer.GetDeepType) : en l'activant, les cristaux
// apparaissent quand on creuse, y compris sur une carte existante (dans les zones pas encore creusées).
// Ici : on active ce bruit à chaque initialisation / lecture des réglages de mode de jeu.
using System;
using System.Reflection;
using Brix.Game.AI;
using HarmonyLib;
using CastleStoryRework.AI;

namespace CastleStoryRework.Magique
{
    public static class Cristaux
    {
        const int BlueCrystalType = 38;

        internal static void Init(Harmony h)
        {
            Type cfg = AccessTools.TypeByName("Brix.Engine.VoxelNoiseConfigurator") ?? AccessTools.TypeByName("VoxelNoiseConfigurator");
            Type loader = AccessTools.TypeByName("Brix.Engine.GameLoader") ?? AccessTools.TypeByName("GameLoader");
            var post = new HarmonyMethod(typeof(Cristaux).GetMethod("Enable"));
            if (cfg != null && AccessTools.Method(cfg, "Init") != null) h.Patch(AccessTools.Method(cfg, "Init"), postfix: post);
            if (loader != null && AccessTools.Method(loader, "ReadPresetDeepResourcesSettings") != null)
                h.Patch(AccessTools.Method(loader, "ReadPresetDeepResourcesSettings"), postfix: post);
            InitFilter(h);
            InitIcons(h);
            CristauxSurvol.Init(h);   // 0.2.0 : icône du cristal bleu au survol des palettes
            InitEnemyDrops(h);
            Plugin.Log.LogInfo("Patch OK : cristaux bleus dans la profondeur (réglage Cristaux / CristauxBleus = " + Plugin.BlueCrystals.Value + ")");
        }

        // ---------------------------------------------------------------- tri dans les carrières et tunnels
        // Le jeu décide de garder ou de détruire (« overkill ») chaque bloc miné selon les ressources cochées du chantier
        // (DigGoal.MustOverkill → RessourceKeyToGroundResource : pierre 1, cristal orange 2, fer 4 ; tout le reste est
        // toujours gardé). On ajoute le cristal bleu avec le drapeau 8 inversé : 8 coché = NE PAS garder, pour que les
        // chantiers existants (drapeaux 1|2|4) gardent le cristal sans rien changer. Bouton : GameMenu.lua (patch 3f).
        static object _rawBlue, _chunk;
        static System.Reflection.FieldInfo _setting;
        static System.Reflection.MethodInfo _types;
        static bool _filterLogged;
        static void InitFilter(Harmony h)
        {
            try
            {
                Type dig = AccessTools.TypeByName("Brix.Game.AI.DigGoal");
                Type raw = AccessTools.TypeByName("Brix.External.Factories.RawResources") ?? AccessTools.TypeByName("RawResources");
                if (dig == null || raw == null) { Plugin.Log.LogWarning("[Cristaux] tri : types introuvables."); return; }
                _rawBlue = AccessTools.Field(raw, "RawBlueCrystal")?.GetValue(null);
                _chunk = AccessTools.Field(raw, "BlueCrystalChunck")?.GetValue(null);
                _setting = AccessTools.Field(dig, "ResourceSetting");
                System.Reflection.MethodInfo target = null;
                foreach (var m in dig.GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
                    if (m.Name == "MustOverkill" && m.GetParameters().Length == 1) target = m;
                if (target == null || _setting == null) { Plugin.Log.LogWarning("[Cristaux] tri : MustOverkill introuvable."); return; }
                h.Patch(target, postfix: new HarmonyMethod(typeof(Cristaux).GetMethod("OverkillPostfix")));
                Plugin.Log.LogInfo("Patch OK : tri du cristal bleu dans les carrières et tunnels");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Cristaux] tri : " + e.Message); }
        }

        public static void OverkillPostfix(object __instance, object __0, ref bool __result)
        {
            try
            {
                if (__0 == null || !(__0.Equals(_rawBlue) || __0.Equals(_chunk))) return;
                object setting = _setting.GetValue(__instance);
                if (setting == null) return;
                if (_types == null)
                {
                    Type itf = typeof(IDigGoalResourceSetting);   // 0.1.1 : interface de l'espace de noms global (TypeByName faisait avertir HarmonyX)
                    _types = (itf != null ? AccessTools.PropertyGetter(itf, "TypesToHarvest") : null) ?? AccessTools.PropertyGetter(setting.GetType(), "TypesToHarvest");
                }
                int flags = Convert.ToInt32(_types.Invoke(setting, null));
                __result = (flags & 8) != 0;
                if (!_filterLogged) { _filterLogged = true; Plugin.Log.LogInfo("[Cristaux] bloc de cristal bleu miné : " + (__result ? "détruit (non gardé)" : "gardé") + " (ressource " + __0 + ")."); }
            }
            catch { }
        }

        // v0.30.7 (journal du 5/12 : cristal miné jamais stocké, icône de pierre/fer au-dessus de la tête) : la roche
        // cristalline du jeu (voxel 38) donne la ressource d'une autre roche. On corrige la fiche du bloc
        // (BlockInfo.ResourceKey, lue au minage) pour qu'il donne du cristal bleu brut.
        static bool _dropsFixed;
        static object _blueRessource;
        static void FixDrops()
        {
            if (_dropsFixed) return;
            try
            {
                Type gen = typeof(BlockInfoGenerator);   // espace de noms global (l'ancien nom « Brix.Engine.… » faisait avertir HarmonyX)
                var dict = gen == null ? null : AccessTools.Field(gen, "_idToBlockInfos")?.GetValue(null) as System.Collections.IDictionary;
                if (dict == null || dict.Count == 0) return;
                _dropsFixed = true;
                Type raw = AccessTools.TypeByName("Brix.External.Factories.RawResources");
                object blue = AccessTools.Field(raw, "RawBlueCrystal").GetValue(null);
                var sb = new System.Text.StringBuilder("[Cristaux] blocs de cristal :");
                int fixedN = 0;
                foreach (object info in dict.Values)
                {
                    if (info == null) continue;
                    var tr = Traverse.Create(info);
                    string key = Convert.ToString(tr.Field("Key").GetValue());
                    object type = tr.Field("Type").GetValue();
                    bool crystal = (key != null && key.IndexOf("Blue", StringComparison.OrdinalIgnoreCase) >= 0 && key.IndexOf("Crystal", StringComparison.OrdinalIgnoreCase) >= 0)
                                   || Convert.ToString(type) == "38";
                    if (!crystal) continue;
                    try { CristauxLueur.CrystalIds.Add(Convert.ToInt32(tr.Field("ID").GetValue())); } catch { }
                    object rk = tr.Field("ResourceKey").GetValue();
                    sb.Append(" | " + key + " (type " + type + ", id " + tr.Field("ID").GetValue() + ") donnait " + rk + ", ressource " + tr.Field("Ressource").GetValue());
                    if (rk == null || !rk.Equals(blue))
                    {
                        FieldInfo f = AccessTools.Field(info.GetType(), "ResourceKey");
                        if (f.FieldType.IsInstanceOfType(blue)) { f.SetValue(info, blue); fixedN++; sb.Append(" → cristal bleu brut"); }
                    }
                    // fiche de ressource associée (« Ressource », lue pour le tri et le stockage) : on reprend celle du bloc
                    // « croûte de cristal » du jeu, qui est correcte (BlueCrystal)
                    try
                    {
                        object cur = tr.Field("Ressource").GetValue();
                        if (_blueRessource == null)
                            foreach (object other in dict.Values)
                            {
                                if (other == null) continue;
                                object r2 = Traverse.Create(other).Field("Ressource").GetValue();
                                if (r2 != null && r2.GetType().Name == "BlueCrystal") { _blueRessource = r2; break; }
                            }
                        if (_blueRessource != null && (cur == null || cur.GetType() != _blueRessource.GetType()))
                        { tr.Field("Ressource").SetValue(_blueRessource); sb.Append(" ; ressource → " + _blueRessource.GetType().Name); }
                    }
                    catch (Exception ex) { sb.Append(" ; ressource non modifiée (" + ex.Message + ")"); }
                }
                Plugin.Log.LogInfo(sb.ToString() + " | " + fixedN + " corrigé(s).");
            }
            catch (Exception e) { _dropsFixed = true; Plugin.Log.LogWarning("[Cristaux] blocs de cristal : " + (e.InnerException ?? e).Message); }
        }

        // Diagnostic (une fois) : modèles 3D du cristal bleu présents dans le jeu (au sol, porté, sur palette)
        static bool _modelsLogged;
        static void ModelDiag()
        {
            if (_modelsLogged) return;
            _modelsLogged = true;
            var sb = new System.Text.StringBuilder("[Cristaux] modèles du jeu :");
            foreach (string k in new[] { "RawResources.RawBlueCrystal", "RawResources.BlueCrystalChunck", "Accessories.HeldBlueCrystalChunck",
                                         "Accessories.HeldCrystal", "BuildResources.Crystal", "RawResources.RawOrangeCrystal", "Accessories.HeldOrangeCrystal" })
            {
                try
                {
                    string[] p = k.Split('.');
                    var key = new Brix.External.Factories.Factory.AssetKey(p[0], p[1]);
                    if (!Brix.External.Factories.Factory.Exist(key)) { sb.Append(" | " + k + " : absent"); continue; }
                    UnityEngine.GameObject go = Brix.External.Factories.Factory.Peek(key);
                    sb.Append(" | " + k + " :");
                    foreach (UnityEngine.MeshFilter mf in go.GetComponentsInChildren<UnityEngine.MeshFilter>(true))
                    {
                        var r = mf.GetComponent<UnityEngine.Renderer>();
                        sb.Append(" " + mf.name + "(" + (mf.sharedMesh != null ? mf.sharedMesh.name + " " + mf.sharedMesh.vertexCount + "s" : "vide") +
                                  (r != null && r.sharedMaterial != null ? ", " + r.sharedMaterial.name : "") + ")");
                    }
                }
                catch (Exception e) { sb.Append(" | " + k + " : " + e.Message); }
            }
            Plugin.Log.LogInfo(sb.ToString());
        }

        // ---------------------------------------------------------------- butin des ennemis (v0.33)
        // Les ennemis lâchent des pierres à leur mort (LetterDropOnDestroy.DropStuff : 10 × RawStone via Garnotte.Nouvelle).
        // Ceux qui ont changé d'apparence (violets : niveau ≥ réglage Cristaux / NiveauEnnemiCristal, 2 par défaut)
        // lâchent du cristal bleu à la place.
        static MethodInfo _nouvelle;
        static void InitEnemyDrops(Harmony h)
        {
            try
            {
                Type t = AccessTools.TypeByName("Brix.Game.Components.LetterDropOnDestroy");
                MethodInfo m = t == null ? null : AccessTools.Method(t, "DropStuff");
                Type g = AccessTools.TypeByName("Brix.Legacy.Garnotte");
                foreach (MethodInfo mi in (g == null ? new MethodInfo[0] : g.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)))
                    if (mi.Name == "Nouvelle" && mi.GetParameters().Length == 4) { _nouvelle = mi; break; }
                if (m == null || _nouvelle == null) { Plugin.Log.LogWarning("[Cristaux] butin des ennemis : méthodes introuvables."); return; }
                h.Patch(m, prefix: new HarmonyMethod(typeof(Cristaux).GetMethod("DropPrefix")));
                Plugin.Log.LogInfo("Patch OK : ennemis violets → cristal bleu au lieu de pierre");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Cristaux] butin des ennemis : " + e.Message); }
        }

        static int _dropLogs;
        public static bool DropPrefix(UnityEngine.Component __instance)
        {
            try
            {
                Labor lab = __instance.GetComponent<Labor>() ?? __instance.GetComponentInParent<Labor>();
                int level = lab != null && lab.Profession != null ? lab.Profession.CharacterLevel : 0;
                bool purple = level >= Plugin.EnemyCrystalLevel.Value;
                if (_dropLogs++ < 6) Plugin.Log.LogInfo("[Cristaux] ennemi « " + __instance.name + " » vaincu (niveau " + level + ") : " + (purple ? "cristal bleu" : "pierre") + ".");
                if (!purple) return true;
                Type raw = AccessTools.TypeByName("Brix.External.Factories.RawResources");
                object blue = AccessTools.Field(raw, "RawBlueCrystal").GetValue(null);
                object qty = Traverse.Create(__instance).Field("Quantity").GetValue();
                var ps = _nouvelle.GetParameters();
                _nouvelle.Invoke(null, new[] { (object)__instance.transform.position, Convert.ChangeType(qty ?? 10, ps[1].ParameterType), blue, Convert.ChangeType(1, ps[3].ParameterType) });
                return false;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Cristaux] butin : " + (e.InnerException ?? e).Message); return true; }
        }

        // ---------------------------------------------------------------- icônes (au-dessus de la tête, inventaire)
        // L'icône d'une ressource portée vient de la fiche AdjectiveInfo de l'adjectif (données du jeu) : celle du
        // cristal bleu, jamais finie par le studio, pointe vers une icône de pierre / fer. On renvoie celles du cristal.
        static System.Reflection.FieldInfo _codeName;
        static readonly System.Collections.Generic.Dictionary<string, UnityEngine.Sprite> _icons = new System.Collections.Generic.Dictionary<string, UnityEngine.Sprite>();
        static readonly System.Collections.Generic.HashSet<string> _iconLogged = new System.Collections.Generic.HashSet<string>();
        static void InitIcons(Harmony h)
        {
            try
            {
                Type ai = AccessTools.TypeByName("Brix.Game.AI.AdjectiveInfo") ?? AccessTools.TypeByName("AdjectiveInfo");
                if (ai == null) return;
                _codeName = AccessTools.Field(ai, "codeName");
                h.Patch(AccessTools.PropertyGetter(ai, "icon"), postfix: new HarmonyMethod(typeof(Cristaux).GetMethod("IconPostfix")));
                h.Patch(AccessTools.PropertyGetter(ai, "storedIcon"), postfix: new HarmonyMethod(typeof(Cristaux).GetMethod("StoredIconPostfix")));
                Plugin.Log.LogInfo("Patch OK : icônes du cristal bleu");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Cristaux] icônes : " + e.Message); }
        }

        static bool IsPurified(object info)
        {
            string code = _codeName == null ? null : _codeName.GetValue(info) as string;
            return code == "PurifiedBlueCrystal";
        }

        static bool IsBlue(object info, out string code)
        {
            code = _codeName == null ? null : _codeName.GetValue(info) as string;
            return code != null && (code == "BlueCrystal" || code == "RawBlueCrystal" || code == "BlueCrystalChunck");
        }

        static UnityEngine.Sprite Icon(string field, bool size32)
        {
            string k = field + (size32 ? "32" : "64");
            UnityEngine.Sprite sp;
            if (_icons.TryGetValue(k, out sp) && sp != null) return sp;
            try
            {
                Type ik = (AccessTools.TypeByName("Brix.UI.Icons.IconKeys") ?? AccessTools.TypeByName("IconKeys"));
                object key = ik == null ? null : AccessTools.Field(ik, field)?.GetValue(null);
                if (key == null) return null;
                var m = AccessTools.Method(key.GetType(), size32 ? "Get32" : "Get64");
                sp = m == null ? null : m.Invoke(key, null) as UnityEngine.Sprite;
                if (sp != null) _icons[k] = sp;
                return sp;
            }
            catch { return null; }
        }

        public static void IconPostfix(object __instance, ref UnityEngine.Sprite __result)
        {
            string code;
            if (IsPurified(__instance)) { var ps = Icones.Get("purifie"); if (ps != null) __result = ps; return; }
            if (!IsBlue(__instance, out code)) return;
            UnityEngine.Sprite sp = Icon("_Raw_Blue_Crystal", true) ?? Icon("_Raw_Blue_Crystal", false);
            if (sp == null) return;
            if (_iconLogged.Add(code)) Plugin.Log.LogInfo("[Cristaux] icône de « " + code + " » : " + (__result != null ? __result.name : "aucune") + " → " + sp.name);
            __result = sp;
        }

        public static void StoredIconPostfix(object __instance, ref UnityEngine.Sprite __result)
        {
            string code;
            if (IsPurified(__instance)) { var ps = Icones.Get("purifie"); if (ps != null) __result = ps; return; }
            if (!IsBlue(__instance, out code)) return;
            UnityEngine.Sprite sp = Icon("_Stockpiled_Raw_Blue_Crystal", true) ?? Icon("_Stockpiled_Raw_Blue_Crystal", false);
            if (sp != null) __result = sp;
        }

        static bool _logged;
        static System.Reflection.MethodInfo _get, _init;
        static bool _warned;
        public static void Enable()
        {
            if (!Plugin.BlueCrystals.Value) return;
            try
            {
                // par réflexion : NoiseConfig est une classe imbriquée du jeu
                if (_get == null)
                {
                    Type cfg = AccessTools.TypeByName("Brix.Engine.VoxelNoiseConfigurator");
                    _get = cfg == null ? null : AccessTools.Method(cfg, "GetNoiseConfigFromVoxelTerrainType");
                    if (_get == null) return;
                }
                if (_init == null) _init = AccessTools.Method(_get.DeclaringType, "IsInitialized");
                if (_init != null && !(bool)_init.Invoke(null, null)) return;   // pas encore de carte chargée
                object c;
                try { c = _get.Invoke(null, new object[] { BlueCrystalType }); }
                catch { return; }                                                 // configuration pas encore prête
                if (c == null) { if (!_logged) { _logged = true; Plugin.Log.LogInfo("[Cristaux] bruit des cristaux bleus absent de cette carte."); } return; }
                var tr = Traverse.Create(c);
                bool was = tr.Field("Enabled").GetValue<bool>();
                tr.Field("Enabled").SetValue(true);
                // v0.31 : filons plus fréquents et visibles dans les falaises (0 = réglage du plugin : seuil 0,62,
                // 20 couches sous la surface rocheuse ; le jeu : 0,715 et 10 couches). La couche profonde est calculée à la
                // demande : le changement s'applique aussi aux cartes existantes (hors zones déjà creusées).
                float t = Plugin.BlueCrystalThreshold.Value;
                if (!(t > 0f && t < 1f)) t = 0.62f;
                tr.Field("Threshold").SetValue(t);
                int depth = Plugin.BlueCrystalDepth.Value;
                if (depth > 0) { tr.Field("UseRange").SetValue(true); tr.Field("Start").SetValue(0); tr.Field("End").SetValue(depth); }
                ModelDiag();
                FixDrops();
                if (!was || !_logged)
                {
                    _logged = true;
                    Plugin.Log.LogInfo("[Cristaux] filons de cristal bleu activés (seuil " + tr.Field("Threshold").GetValue() + ", profondeur " +
                        (tr.Field("UseRange").GetValue<bool>() ? tr.Field("Start").GetValue() + "–" + tr.Field("End").GetValue() : "toute") + ").");
                }
            }
            catch (Exception e) { if (!_warned) { _warned = true; Plugin.Log.LogWarning("[Cristaux] activation : " + (e.InnerException ?? e).Message); } }
        }
    }
}

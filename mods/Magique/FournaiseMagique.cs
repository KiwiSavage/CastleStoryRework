// Cristaux magiques, étape 2 (v0.29) : fournaise magique et cristal purifié.
//
//  - Structure « Blueprints.CsrFournaiseMagique » : copie de la fournaise (plan + objet), en autel à cristal flottant
//    depuis 0.1.1 (FournaiseAutel.cs ; avant : matières teintées en bleu + cristaux, toujours avec FournaiseAutel = false).
//    Même composant Furnace / CraftingStation que la fournaise : le jeu la fait fonctionner pareil (chaleur au soufre).
//  - Recette « cristal purifié » : créée à l'exécution avec le RecipeMaker du jeu (comme les recettes de CookBook) :
//    cristal bleu ×4 + chaleur → 1 cristal purifié (adjectif PurifiedBlueCrystal prévu par le studio ; le jeu le
//    représente par l'objet BuildResources.PurifiedBrimstone).
//  - Lua : la recette reçoit le numéro 100 dans l'énumération Recipe (Recipe.CsrCristalPurifie) et dans la table
//    numéro → recette de LuaCrafting ; la ressource reçoit le numéro 100 dans Resource (Resource.CsrCristalPurifie).
//    La fournaise magique est reconnue côté Lua par CsrOperableType(sélection) = "CsrMagicFurnace", qui a sa propre
//    liste de recettes dans Meta_Operable.lua (patch 3h).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Brix.External.Factories;
using Brix.External.Factories.Templates;
using HarmonyLib;
using MoonSharp.Interpreter;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Magique
{
    public static class FournaiseMagique
    {
        public const string Name = "CsrFournaiseMagique";
        public const int LuaRecipeId = 100, LuaResourceId = 100;
        internal static readonly Factory.AssetKey ProductKey = new Factory.AssetKey("RawResources", "CsrCristalPurifie");
        static bool _productDone;
        static Factory _createdIn;
        static float _next;
        static int _fails;
        static object _recipe;          // RecipeInfo
        internal static object Recette { get { return _recipe; } }   // 0.1.1 : bouton de la roue (FournaiseRoue)
        static bool _recipeTried, _mapped, _mapFailed;
        static Type _recipeEnum, _resourceEnum;

        internal static void Init(Harmony h)
        {
            // 0.40.1 : sans les blocs Lua (Meta_Operable, Data_Recipe, Data_Resource d'origine), ni recette n° 100, ni
            // ressource n° 100, ni CsrOperableType. La structure, l'objet « cristal purifié », son représentant et la
            // recette C# restent créés : une sauvegarde qui en contient doit pouvoir se charger.
            if (Superpositions.Sauter("Fournaise magique : recette et ressource Lua")) return;
            Type lc = AccessTools.TypeByName("Brix.Lua.LuaCrafting");
            MethodInfo reg = lc == null ? null : AccessTools.Method(lc, "Register");
            if (reg != null) h.Patch(reg, postfix: new HarmonyMethod(typeof(FournaiseMagique).GetMethod("RegisterPostfix")));
            Plugin.Log.LogInfo("Patch OK : fournaise magique (recette cristal purifié)");
        }

        // ---------------------------------------------------------------- structure
        internal static void Tick()
        {
            if (Time.realtimeSinceStartup < _next || _fails >= 5) return;
            _next = Time.realtimeSinceStartup + 1f;
            EnsureRecipe();
            MapLua();   // tables C# du jeu (recette/ressource n° 100) : gardé même avec Actives = false, pour les sauvegardes
            StationDiag();
            if (!_productDone) try { _productDone = CreateProduct(); } catch (Exception e) { _productDone = true; Plugin.Log.LogError("[Fournaise magique] cristal purifié : " + e); }
            if (_productDone && !_repDone) try { _repDone = FixRepresentative(); } catch (Exception e) { _repDone = true; Plugin.Log.LogError("[Fournaise magique] représentant : " + e); }
            Factory cur = Fabrique.FindFactory("Blueprints");
            if (cur == null || cur == _createdIn) return;
            try { if (Create()) _createdIn = cur; }
            catch (Exception e) { _fails++; Plugin.Log.LogError("[Fournaise magique] création impossible : " + e); }
        }

        static bool Create()
        {
            Factory bpFactory = Fabrique.FindFactory("Blueprints");
            var srcBpKey = new Factory.AssetKey("Blueprints", "Furnace");
            if (bpFactory == null || !Factory.Exist(srcBpKey)) return false;
            foreach (Factory.AssetKey k in bpFactory.AssetKeys) if (k.Name == Name) return true;
            GameObject srcBp = Factory.Peek(srcBpKey);
            Brix.Game.Components.Blueprint sb = srcBp.GetComponent<Brix.Game.Components.Blueprint>();
            if (sb == null) throw new Exception("plan Furnace sans composant Blueprint");
            Factory.AssetKey srcResultKey = sb.BlueprintResult;
            Factory resultFactory = Fabrique.FindFactory(srcResultKey.Factory);
            if (resultFactory == null || !Factory.Exist(srcResultKey)) return false;

            Factory.AssetKey resultKey = new Factory.AssetKey(srcResultKey.Factory, Name);
            if (!Factory.Exist(resultKey))
            {
                GameObject result = UnityEngine.Object.Instantiate(Factory.Peek(srcResultKey));
                result.name = Name;
                // 0.1.1 : autel à cristal flottant (réglage FournaiseAutel, figé à la première lecture) ; sinon apparence d'avant
                if (FournaiseAutel.Actif) FournaiseAutel.Construire(result, false);
                else { Tint(result); AddCrystals(result); }
                AllowProduct(result);
                ApparenceMagique.Releve("de la fournaise magique (objet)", result);
                Fabrique.Retag(result, resultFactory.name);
                resultKey = resultFactory.AddAsset<CloneTemplate>(result);
                Fabrique.EnsurePool(resultKey);
                Fabrique.FixNetworkId(result, resultKey);
                FactoryRegistrator.RegisterFactory(resultFactory);
            }
            GameObject bp = UnityEngine.Object.Instantiate(srcBp);
            bp.name = Name;
            bp.GetComponent<Brix.Game.Components.Blueprint>().BlueprintResult = resultKey;
            if (FournaiseAutel.Actif) FournaiseAutel.Construire(bp, true);   // même choix que l'objet (plan refait à chaque fabrique)
            else { Tint(bp); AddCrystals(bp); }
            ApparenceMagique.Releve("de la fournaise magique (plan)", bp);
            Fabrique.Retag(bp, bpFactory.name);
            Factory.AssetKey bpKey = bpFactory.AddAsset<CloneTemplate>(bp);
            Fabrique.EnsurePool(bpKey);
            Fabrique.FixNetworkId(bp, bpKey);
            FactoryRegistrator.RegisterFactory(bpFactory);
            Plugin.Log.LogInfo("[Fournaise magique] structure créée : plan " + bpKey + " → " + resultKey + " (copie de " + srcResultKey + ").");
            return true;
        }

        // v0.36.9 (journal du 6/12) : la fournaise n'acceptait pas le cristal purifié (copie de la fournaise : fer, verre,
        // terre cuite…). Le jeu ne fait travailler un Bricktron que si le produit a sa place dans la station
        // (CraftingStation.NeedsWork → Recepteur.HasRoomFor(recette.Creates)) : la recette restait en file, sans opérateur.
        static object _pureAdj; static bool _allowLogged;
        internal static void AllowProduct(GameObject go)
        {
            try
            {
                Brix.Game.Semantique.Recepteur r = go.GetComponent<Brix.Game.Semantique.Recepteur>();
                if (r == null || r.BaseCapacity == null) return;
                if (_pureAdj == null) _pureAdj = AccessTools.Field(AccessTools.TypeByName("Brix.Game.AI.Adjectif"), "purifiedBlueCrystal")?.GetValue(null);
                if (_pureAdj == null) return;
                string cap = r.BaseCapacity.GetPrintableDescription();
                if (cap.Contains("PurifiedBlueCrystal")) return;
                if (!Fabrique.DescSet(r.BaseCapacity, _pureAdj, 8)) return;
                foreach (string m in new[] { "RegenerateDescriptionsWithExclusions", "ResetDescriptions" })
                {
                    MethodInfo mi = AccessTools.Method(typeof(Brix.Game.Semantique.Recepteur), m);
                    if (mi != null && mi.GetParameters().Length == 0) { try { mi.Invoke(r, null); } catch { } break; }
                }
                if (!_allowLogged || go.scene.IsValid()) { _allowLogged = true; Plugin.Log.LogInfo("[Fournaise magique] « " + go.name + " » accepte maintenant le cristal purifié (8) : la fabrication peut démarrer."); }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Fournaise magique] place du produit : " + e.Message); }
        }

        // diagnostic (toutes les 20 s, tant qu'il change) : état des fournaises magiques construites
        static float _nextDiag; static string _lastDiag;
        static void StationDiag()
        {
            if (Time.realtimeSinceStartup < _nextDiag) return;
            _nextDiag = Time.realtimeSinceStartup + 20f;
            try
            {
                var sb = new System.Text.StringBuilder();
                foreach (Brix.Game.Components.CraftingStation cs in UnityEngine.Object.FindObjectsOfType<Brix.Game.Components.CraftingStation>())
                {
                    if (cs == null || !IsMagic(cs.gameObject)) continue;
                    AllowProduct(cs.gameObject);
                    var tr = Traverse.Create(cs);
                    object cur = null, q = null, op = null, mode = null;
                    try { cur = tr.Property("CurrentRecipe").GetValue(); } catch { }
                    try { q = tr.Property("QueueCount").GetValue(); } catch { }
                    try { op = tr.Property("Operator").GetValue(); } catch { }
                    try { mode = tr.Property("CurrentMode").GetValue(); } catch { }
                    var rec = cs.GetComponent<Brix.Game.Semantique.Recepteur>();
                    string content = rec == null || rec.ContentDescription == null ? "?" : rec.ContentDescription.GetPrintableDescription().Replace("\n", ", ").Replace("Brix.Game.AI.", "");
                    string cap = rec == null || rec.BaseCapacity == null ? "?" : rec.BaseCapacity.GetPrintableDescription().Replace("\n", ", ").Replace("Brix.Game.AI.", "");
                    sb.Append(" | recette en cours " + RecipeName(cur) + ", file " + q + ", mode " + mode +
                              ", opérateur " + (op == null ? "aucun" : op.ToString()) + ", contenu [" + content + "], accepte [" + cap + "]");
                }
                string d = sb.ToString();
                if (d.Length > 0 && d != _lastDiag) { _lastDiag = d; Plugin.Log.LogInfo("[Fournaise magique] état :" + d); }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Fournaise magique] état : " + e.Message); _nextDiag = Time.realtimeSinceStartup + 120f; }
        }

        // 0.1.1 (journal du 12/13 : « recette en cours , file 1 ») : CurrentRecipe est un Recipe (enveloppe) ; le numéro
        // est dans Recipe.Info (RecipeInfo.id)
        static string RecipeName(object cur)
        {
            if (cur == null) return "aucune";
            try
            {
                Brix.Game.Components.Recipe r = cur as Brix.Game.Components.Recipe;
                if (r == null || r.Info == null) return cur.ToString();
                object id = Traverse.Create(r.Info).Field("id").GetValue();
                return (id == null ? "?" : id.ToString()) + " (→ " + r.Creates + (_recipe != null && ReferenceEquals(r.Info, _recipe) ? ", cristal purifié" : "") + ")";
            }
            catch { return cur.ToString(); }
        }

        // v0.38.16 : le cristal purifié restait dans la fournaise. Les ouvriers ne vident une station que des objets dont le
        // modèle est le « représentant » de leur ressource (CraftingInventory.uniqueStorable ← Description.RepresentativeOf).
        // Le jeu associe PurifiedBlueCrystal à BuildResources.PurifiedBrimstone, pas à notre objet : rien n'était à ramasser.
        static bool _repDone;
        static bool FixRepresentative()
        {
            Type desc = AccessTools.Property(typeof(Brix.Game.Semantique.Recepteur), "BaseCapacity")?.PropertyType;
            Type adjT = AccessTools.TypeByName("Brix.Game.AI.Adjectif");
            object adj = AccessTools.Field(adjT, "purifiedBlueCrystal")?.GetValue(null);
            if (desc == null || adj == null) { Plugin.Log.LogWarning("[Fournaise magique] représentant : types introuvables."); return true; }
            MethodInfo repOf = null;
            foreach (MethodInfo m in desc.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                if (m.Name == "RepresentativeOf" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType.IsInstanceOfType(adj)) repOf = m;   // 0.1.1 : surcharge qui accepte l'adjectif (sinon noms vides)
            object before = repOf?.Invoke(null, new[] { adj }); // initialise le dictionnaire
            object reps = AccessTools.Field(desc, "reps").GetValue(null);
            if (reps == null) return false;
            object key = AccessTools.Method(adjT, "GetKey").Invoke(adj, null);
            Type vt = null;
            for (Type t = reps.GetType(); t != null && vt == null; t = t.BaseType)
                if (t.IsGenericType && t.GetGenericArguments().Length == 2) vt = t.GetGenericArguments()[1];
            object val = ProductKey;
            if (vt != null && !vt.IsInstanceOfType(val)) val = Activator.CreateInstance(vt, new object[] { ProductKey.Factory, ProductKey.Name });
            PropertyInfo item = reps.GetType().GetProperty("Item");
            if (item != null) item.SetValue(reps, val, new[] { key });
            else
            {
                AccessTools.Method(reps.GetType(), "Remove", new[] { key.GetType() })?.Invoke(reps, new[] { key });
                AccessTools.Method(reps.GetType(), "Add").Invoke(reps, new[] { key, val });
            }
            object after = repOf?.Invoke(null, new[] { adj });
            Plugin.Log.LogInfo("[Fournaise magique] représentant du cristal purifié : " + before + " → " + after + " (les ouvriers peuvent vider la fournaise).");
            return true;
        }

        // ---------------------------------------------------------------- objet « cristal purifié »
        static bool CreateProduct()
        {
            var src = new Factory.AssetKey("RawResources", "RawBlueCrystal");
            Factory f = Fabrique.FindFactory("RawResources");
            if (f == null || !Factory.Exist(src)) return false;
            if (Factory.Exist(ProductKey)) return true;
            GameObject go = UnityEngine.Object.Instantiate(Factory.Peek(src));
            go.name = ProductKey.Name;
            // matière plus claire et lumineuse
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                Material[] ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null) continue;
                    var m = new Material(ms[i]) { name = ms[i].name + " (purifié)" };
                    foreach (string pn in new[] { "_Color", "_Tint", "_BaseColor" })
                        if (m.HasProperty(pn)) m.SetColor(pn, Color.Lerp(m.GetColor(pn), new Color(0.85f, 0.97f, 1f, 1f), 0.55f));
                    if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(0.25f, 0.55f, 0.85f)); }
                    ms[i] = m;
                }
                r.sharedMaterials = ms;
            }
            go.transform.localScale = go.transform.localScale * 0.85f;   // un peu plus petit : cristal taillé
            int changed = Redescribe(go);
            Fabrique.Retag(go, f.name);
            Factory.AssetKey key = f.AddAsset<CloneTemplate>(go);
            Fabrique.EnsurePool(key);
            Fabrique.FixNetworkId(go, key);
            FactoryRegistrator.RegisterFactory(f);
            Plugin.Log.LogInfo("[Fournaise magique] objet « cristal purifié » créé : " + key + " (description remplacée dans " + changed + " composant(s)).");
            DescribeProduct(key);
            return true;
        }

        // remplace « cristal bleu » par « cristal purifié » dans les descriptions de l'objet
        static int Redescribe(GameObject go)
        {
            int n = 0;
            Type descType = typeof(Brix.Game.Semantique.Recepteur).GetProperty("BaseCapacity").PropertyType;
            Type adj = AccessTools.TypeByName("Brix.Game.AI.Adjectif");
            object pur = AccessTools.Field(adj, "purifiedBlueCrystal").GetValue(null);
            MethodInfo set = null;
            foreach (MethodInfo m in descType.GetMethods())
            {
                var ps = m.GetParameters();
                if (m.Name == "Set" && ps.Length == 2 && ps[0].ParameterType.IsAssignableFrom(pur.GetType()) && (ps[1].ParameterType == typeof(int) || ps[1].ParameterType == typeof(float))) { set = m; break; }
            }
            MethodInfo clear = AccessTools.Method(descType, "Clear");
            var log = new System.Text.StringBuilder();
            foreach (Component c in go.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                for (Type t = c.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                    foreach (FieldInfo fi in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (!descType.IsAssignableFrom(fi.FieldType)) continue;
                        object d = fi.GetValue(c);
                        if (d == null || set == null || clear == null) continue;
                        string before = Traverse.Create(d).Method("GetPrintableDescription").GetValue<string>();
                        // on garde les autres propriétés (encombrement, granulaire, stockage…) : ajout du cristal purifié,
                        // puis retrait du cristal bleu
                        if (!Fabrique.DescSet(d, pur, 1)) continue;
                        object blue = AccessTools.Field(adj, "blueCrystal").GetValue(null);
                        foreach (MethodInfo rm in descType.GetMethods())
                            if (rm.Name == "Remove" && rm.GetParameters().Length == 1 && rm.GetParameters()[0].ParameterType.IsAssignableFrom(blue.GetType()))
                            { try { rm.Invoke(d, new[] { blue }); } catch { } break; }
                        string after = Traverse.Create(d).Method("GetPrintableDescription").GetValue<string>();
                        log.Append(" " + c.GetType().Name + "." + fi.Name + " [" + (before ?? "").Replace("\n", ",") + "] → [" + (after ?? "").Replace("\n", ",") + "]");
                        n++;
                    }
            }
            Plugin.Log.LogInfo("[Fournaise magique] descriptions modifiées :" + (n == 0 ? " aucune trouvée" : log.ToString()));
            return n;
        }

        // v0.30.4 : silhouette différente de la fournaise : grappes de cristaux bleus sur le dessus et aux angles
        static void AddCrystals(GameObject go)
        {
            try
            {
                var k = new Factory.AssetKey("RawResources", "RawBlueCrystal");
                if (!Factory.Exist(k)) return;
                GameObject src = Factory.Peek(k);
                MeshFilter smf = src.GetComponentInChildren<MeshFilter>(true);
                Renderer sr = src.GetComponentInChildren<Renderer>(true);
                if (smf == null || sr == null) return;
                Quaternion rot0 = Quaternion.Inverse(src.transform.rotation) * smf.transform.rotation;
                Vector3 sc0 = smf.transform.lossyScale;
                Bounds b = new Bounds(); bool any = false;
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                {
                    Bounds lb = r.bounds;
                    if (!any) { b = lb; any = true; } else b.Encapsulate(lb);
                }
                if (!any) return;
                Transform root = go.transform;
                Vector3 c = b.center, e = b.extents;
                var spots = new[]
                {
                    new Vector4(c.x, b.max.y - 0.05f, c.z, 1.3f),
                    new Vector4(c.x - e.x * 0.7f, b.max.y - 0.25f, c.z - e.z * 0.7f, 0.9f),
                    new Vector4(c.x + e.x * 0.7f, b.max.y - 0.25f, c.z + e.z * 0.7f, 0.9f),
                    new Vector4(c.x - e.x * 0.8f, b.min.y + 0.05f, c.z + e.z * 0.8f, 1.0f),
                    new Vector4(c.x + e.x * 0.8f, b.min.y + 0.05f, c.z - e.z * 0.8f, 1.0f),
                };
                int n = 0;
                foreach (Vector4 sp in spots)
                {
                    var g = new GameObject("CsrCristalDeco");
                    g.transform.SetParent(root, false);
                    g.transform.position = new Vector3(sp.x, sp.y, sp.z);
                    g.transform.rotation = Quaternion.Euler(0f, n * 71f, 0f) * rot0;
                    Vector3 ps = root.lossyScale;
                    Vector3 ls = sc0 * sp.w;
                    g.transform.localScale = new Vector3(ls.x / Mathf.Max(0.01f, ps.x), ls.y / Mathf.Max(0.01f, ps.y), ls.z / Mathf.Max(0.01f, ps.z));
                    g.AddComponent<MeshFilter>().sharedMesh = smf.sharedMesh;
                    g.AddComponent<MeshRenderer>().sharedMaterial = sr.sharedMaterial;
                    n++;
                }
                Plugin.Log.LogInfo("[Fournaise magique] " + n + " cristaux ajoutés sur « " + go.name + " » (taille " + b.size + ").");
            }
            catch (Exception ex) { Plugin.Log.LogWarning("[Fournaise magique] cristaux décoratifs : " + ex.Message); }
        }

        // teinte bleu « cristal » des matières (copies, la fournaise d'origine n'est pas touchée)
        static readonly Dictionary<Material, Material> _tinted = new Dictionary<Material, Material>();
        static void Tint(GameObject go)
        {
            Color blue = new Color(0.55f, 0.75f, 1.25f, 1f);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                Material[] ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    Material m = ms[i];
                    if (m == null) continue;
                    Material t;
                    if (!_tinted.TryGetValue(m, out t))
                    {
                        t = new Material(m) { name = m.name + " (cristal)" };
                        foreach (string p in new[] { "_Color", "_Tint", "_BaseColor" })
                            if (t.HasProperty(p)) t.SetColor(p, t.GetColor(p) * blue);
                        if (t.HasProperty("_EmissionColor")) { t.EnableKeyword("_EMISSION"); t.SetColor("_EmissionColor", new Color(0.05f, 0.18f, 0.45f)); }
                        _tinted[m] = t;
                    }
                    ms[i] = t;
                }
                r.sharedMaterials = ms;
            }
        }

        internal static bool IsMagic(GameObject go)
        {
            if (go == null) return false;
            foreach (FactoryImprint fi in go.GetComponentsInParent<FactoryImprint>(true))
                if (fi.AssetKey.Name == Name) return true;
            return go.name.StartsWith(Name);
        }

        // ---------------------------------------------------------------- recette
        static void EnsureRecipe()
        {
            if (_recipeTried) return;
            try
            {
                Type cook = AccessTools.TypeByName("Brix.Game.Components.CookBook");
                Type maker = AccessTools.TypeByName("Brix.Game.Components.RecipeMaker");
                Type adj = AccessTools.TypeByName("Brix.Game.AI.Adjectif") ?? AccessTools.TypeByName("Adjectif");
                Type build = AccessTools.TypeByName("Brix.External.Factories.BuildResources");
                Type icons = (AccessTools.TypeByName("Brix.UI.Icons.IconKeys") ?? AccessTools.TypeByName("IconKeys"));
                if (cook == null || maker == null || adj == null || build == null) return;
                _recipeTried = true;
                object iron = AccessTools.Field(cook, "IronIngot").GetValue(null);           // force l'initialisation de CookBook
                object blue = AccessTools.Field(adj, "blueCrystal").GetValue(null);
                // v0.30.2 : l'objet prévu par le studio (BuildResources.PurifiedBrimstone) n'existe pas dans le jeu : on crée
                // le nôtre (copie du cristal brut, plus clair, décrit comme « cristal purifié »), voir CreateProduct
                object product = ProductKey;
                Type ft = AccessTools.Field(build, "IronIngot").FieldType;   // même type de clé que les produits du jeu
                if (!ft.IsInstanceOfType(product))
                {
                    product = Activator.CreateInstance(ft, new object[] { ProductKey.Factory, ProductKey.Name });
                    Plugin.Log.LogInfo("[Fournaise magique] clé de produit convertie en " + ft.FullName);
                }
                object rm = Activator.CreateInstance(maker);
                var tr = Traverse.Create(rm);
                tr.Field("Work").SetValue(0);
                tr.Field("Heat").SetValue(3);
                tr.Field("Creates").SetValue(product);
                tr.Field("QteCreated").SetValue(1);
                tr.Field("DropOnCompletion").SetValue(false);
                object icon = icons == null ? null : AccessTools.Field(icons, "_Raw_Blue_Crystal")?.GetValue(null);
                if (icon != null) { tr.Field("Icon").SetValue(icon); tr.Field("Drawing").SetValue(icon); }
                MethodInfo with = AccessTools.Method(maker, "With");
                rm = with.Invoke(rm, new object[] { blue, Math.Max(1, Plugin.PurifyCost.Value) }) ?? rm;
                // identifiant stable 255 (recette Lua 100) au lieu du compteur de CookBook
                _recipe = Fabrique.RecetteStable(rm as Brix.Game.Components.RecipeMaker, Fabrique.IdRecetteStable(LuaRecipeId, 0), "cristal purifié")
                          ?? AccessTools.Method(maker, "Make").Invoke(rm, null);
                Plugin.Log.LogInfo("[Fournaise magique] recette créée : cristal bleu ×" + Plugin.PurifyCost.Value + " + chaleur → " + product +
                                   " (id " + Traverse.Create(_recipe).Field("id").GetValue() + ", modèle de référence : lingot de fer " + Traverse.Create(iron).Field("id").GetValue() + ").");
                // 0.1.1 (journal du 12/13) : l'objet produit est décrit par CreateProduct, une fois créé (ici, il ne l'est pas
                // encore : « objet produit absent » trompeur)
            }
            catch (Exception e) { Plugin.Log.LogError("[Fournaise magique] recette : " + (e.InnerException ?? e)); }
        }

        static void DescribeProduct(object key)
        {
            try
            {
                var k = key as Factory.AssetKey;
                if (k == null || !Factory.Exist(k)) { Plugin.Log.LogInfo("[Fournaise magique] objet produit absent : " + key); return; }
                GameObject go = Factory.Peek(k);
                var sbuf = new System.Text.StringBuilder("[Fournaise magique] objet produit " + key + " :");
                foreach (Component c in go.GetComponents<Component>()) sbuf.Append(" " + (c == null ? "?" : c.GetType().Name));
                foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
                    sbuf.Append(" | maillage " + (mf.sharedMesh != null ? mf.sharedMesh.name : "vide"));
                Plugin.Log.LogInfo(sbuf.ToString());
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Fournaise magique] objet produit : " + e.Message); }
        }

        // ---------------------------------------------------------------- Lua
        // LuaCrafting.Register(script) : énumérations Recipe / Resource publiées dans le Lua → on y ajoute nos numéros,
        // et dans les tables de correspondance C#.
        public static void RegisterPostfix(object[] __args)
        {
            try
            {
                EnsureRecipe();
                Script script = __args != null && __args.Length > 0 ? __args[0] as Script : null;
                MapLua();
                if (script == null) return;
                bool published = false;
                if (_mapped && _recipe != null)   // sinon le Lua n'affiche pas la recette (pas d'erreur à l'écran de chargement)
                {
                    DynValue rv = AddEnum(script, "Recipe", "CsrCristalPurifie", LuaRecipeId, _recipeEnum);
                    DynValue sv = AddEnum(script, "Resource", "CsrCristalPurifie", LuaResourceId, _resourceEnum);
                    script.Globals.Set("CsrRecipeCristal", rv);
                    script.Globals.Set("CsrResourceCristal", sv);
                    published = rv.Type == DataType.UserData;
                }
                script.Globals.Set("CsrOperableType", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try
                    {
                        if (a.Count < 1) return DynValue.Nil;
                        object o = null; try { o = a[0].ToObject<object>(); } catch { }
                        Component comp = o as Component;
                        // seulement si la recette est publiée dans ce script (sinon le menu de l'atelier n'existe pas)
                        return published && comp != null && IsMagic(comp.gameObject) ? DynValue.NewString("CsrMagicFurnace") : DynValue.Nil;
                    }
                    catch { return DynValue.Nil; }
                }));
                // 0.1.1 : coût de construction d'un plan, pour l'infobulle du menu de construction (Panel_CsrCout.lua)
                script.Globals.Set("CsrCoutPlan", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) => CoutPlan(c, a)));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Fournaise magique] Lua : " + e.Message); }
        }

        // CsrCoutPlan("CsrPortail") → { {name = "PurifiedBlueCrystal", count = 2}, {name = "StoneBlock", count = 2} } :
        // capacité du récepteur du modèle de plan (= coût de construction, lignes « Brix.Game.AI.X -> n »).
        // Liste vide si le plan n'existe pas encore. Appelé une fois par infobulle, au chargement de l'interface.
        static readonly HashSet<string> _coutsNotes = new HashSet<string>();   // relecture : une ligne de journal par plan
        static DynValue CoutPlan(ScriptExecutionContext c, CallbackArguments a)
        {
            DynValue result = DynValue.NewTable(c.OwnerScript);
            string nom = "?";
            try
            {
                if (a.Count < 1 || a[0].Type != DataType.String) return result;
                nom = a[0].String;
                var key = new Factory.AssetKey("Blueprints", nom);
                if (!Factory.Exist(key)) { if (_coutsNotes.Add("absent|" + nom)) Plugin.Log.LogInfo("[Fournaise magique] infobulle : plan Blueprints." + nom + " absent, coût non affiché."); return result; }
                GameObject bp = Factory.Peek(key);
                var rec = bp != null ? bp.GetComponentInChildren<Brix.Game.Semantique.Recepteur>(true) : null;
                if (rec == null || rec.BaseCapacity == null) return result;
                string d = rec.BaseCapacity.GetPrintableDescription();
                var sb = new System.Text.StringBuilder();
                int n = 0;
                foreach (string ligne in d.Split('\n', ','))
                {
                    int fl = ligne.IndexOf("->", StringComparison.Ordinal);
                    if (fl < 0) continue;
                    string type = ligne.Substring(0, fl).Trim();
                    int pt = type.LastIndexOf('.');
                    if (pt >= 0) type = type.Substring(pt + 1);
                    int qte;
                    if (type.Length == 0 || !int.TryParse(ligne.Substring(fl + 2).Trim(), out qte) || qte <= 0) continue;
                    Table e = new Table(c.OwnerScript);
                    e.Set("name", DynValue.NewString(type));
                    e.Set("count", DynValue.NewNumber(qte));
                    result.Table.Set(++n, DynValue.NewTable(e));
                    if (sb.Length > 0) sb.Append(", ");
                    sb.Append(type).Append(" ×").Append(qte);
                }
                if (_coutsNotes.Add(nom)) Plugin.Log.LogInfo("[Fournaise magique] infobulle : coût de Blueprints." + nom + " = " + (n > 0 ? sb.ToString() : "aucun"));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Fournaise magique] infobulle : coût de " + nom + " : " + e.Message); }
            return result;
        }

        internal static DynValue AddEnum(Script script, string table, string name, int value, Type enumType)
        {
            DynValue t = script.Globals.Get(table);
            if (t.Type != DataType.Table) { Plugin.Log.LogInfo("[Fournaise magique] « " + table + " » n'est pas une table Lua (" + t.Type + ")."); return DynValue.NewNumber(value); }
            if (t.Table.Get(name).Type != DataType.Nil) return t.Table.Get(name);
            // même forme que les valeurs du jeu (nombre, ou valeur d'énumération C#)
            DynValue sample = DynValue.Nil;
            foreach (var kv in t.Table.Pairs) { sample = kv.Value; break; }
            DynValue v = DynValue.NewNumber(value);
            // v0.30.2 : les valeurs du jeu sont des énumérations C# : la nôtre doit l'être aussi (sinon « userdata expected,
            // got number » dans Data_Recipe.lua et la partie ne se charge pas)
            if (sample.Type == DataType.UserData)
            {
                // v0.30.4 : le jeu crée ses valeurs avec un descripteur d'énumération (LuaEnumDescriptor) : on refait pareil
                // à partir d'une valeur existante (même type d'objet, même descripteur)
                v = DynValue.Nil;
                try
                {
                    object ud = sample.UserData;
                    var tud = Traverse.Create(ud);
                    Type wt = tud.Property("UnderlyingType").GetValue<Type>();
                    object desc = tud.Property("Descriptor").GetValue();
                    Type et = enumType != null && enumType.IsEnum ? enumType : (wt != null && wt.IsGenericType ? wt.GetGenericArguments()[0] : wt);
                    object ev = Enum.ToObject(et, value);
                    object obj = wt == null || wt.IsEnum ? ev : Activator.CreateInstance(wt, new[] { ev });
                    MethodInfo cwd = null;
                    foreach (MethodInfo m in typeof(UserData).GetMethods(BindingFlags.Public | BindingFlags.Static))
                        if (m.Name == "CreateWithDescriptor" && m.IsGenericMethodDefinition) { cwd = m; break; }
                    if (cwd != null && desc != null) v = (DynValue)cwd.MakeGenericMethod(obj.GetType()).Invoke(null, new[] { obj, desc });
                    Plugin.Log.LogInfo("[Fournaise magique] " + table + " : valeur créée comme celles du jeu (" + (wt != null ? wt.Name : "?") + ").");
                }
                catch (Exception e) { Plugin.Log.LogWarning("[Fournaise magique] " + table + " : " + (e.InnerException ?? e).Message); }
                if (v.Type != DataType.UserData) { Plugin.Log.LogWarning("[Fournaise magique] " + table + " : énumération non reproduite, valeur non ajoutée."); return DynValue.Nil; }
            }
            t.Table.Set(name, v);
            Plugin.Log.LogInfo("[Fournaise magique] " + table + "." + name + " = " + value + " (valeurs du jeu : " + sample.Type + ").");
            return v;
        }

        static void MapLua()
        {
            if (_mapped || _mapFailed || _recipe == null) return;
            try
            {
                Type lc = AccessTools.TypeByName("Brix.Lua.LuaCrafting");
                object map = AccessTools.Field(lc, "_luaRecipeToRecipeInfo").GetValue(null);
                if (map == null) return;
                // clé : valeur d'énumération LuaRecipe ; valeur : liste de RecipeInfo (les kits en ont plusieurs)
                Type[] ga = map.GetType().GetGenericArguments();
                Type keyType = ga.Length > 0 ? ga[0] : null;
                Type listType = ga.Length > 1 ? ga[1] : null;
                if (keyType == null || listType == null) { Plugin.Log.LogInfo("[Fournaise magique] table des recettes : forme inconnue " + map.GetType()); return; }
                _recipeEnum = keyType;
                object key = keyType.IsEnum ? Enum.ToObject(keyType, LuaRecipeId) : Convert.ChangeType(LuaRecipeId, keyType);
                object list = Activator.CreateInstance(listType);
                ((IList)list).Add(_recipe);
                MethodInfo add = AccessTools.Method(map.GetType(), "Add", new[] { keyType, listType });
                if (add == null) { Plugin.Log.LogInfo("[Fournaise magique] table des recettes : pas de méthode Add."); return; }
                add.Invoke(map, new[] { key, list });
                // sens inverse (recette → numéro Lua), utilisé par la file de fabrication (CraftingStation lua_GetQueue)
                var back = AccessTools.Field(lc, "_recipeInfoToLuaRecipe").GetValue(null) as IDictionary;
                if (back != null && !back.Contains(_recipe)) back.Add(_recipe, key);
                else if (back == null) Plugin.Log.LogInfo("[Fournaise magique] table recette → numéro introuvable.");
                Plugin.Log.LogInfo("[Fournaise magique] recette n° " + LuaRecipeId + " publiée pour le Lua.");
                // ressource produite : cristal purifié ↔ Resource n° 100 (sinon l'interface ne sait pas l'afficher)
                Type adj = AccessTools.TypeByName("Brix.Game.AI.Adjectif") ?? AccessTools.TypeByName("Adjectif");
                object pur = AccessTools.Field(adj, "purifiedBlueCrystal").GetValue(null);
                object pkey = AccessTools.Method(pur.GetType(), "GetKey").Invoke(pur, null);
                var toRes = AccessTools.Field(lc, "_luaResourceToResource").GetValue(null) as IDictionary;
                var toLua = AccessTools.Field(lc, "_adjectiveToLuaResource").GetValue(null) as IDictionary;
                if (toRes != null && toLua != null)
                {
                    Type resEnum = toRes.GetType().GetGenericArguments()[0];
                    _resourceEnum = resEnum;
                    object rv = resEnum.IsEnum ? Enum.ToObject(resEnum, LuaResourceId) : Convert.ChangeType(LuaResourceId, resEnum);
                    if (!toRes.Contains(rv)) toRes.Add(rv, pkey);
                    if (!toLua.Contains(pkey)) toLua.Add(pkey, rv);
                    // l'objet produit (PurifiedBrimstone) peut se décrire avec son propre adjectif : on le relie aussi
                    try
                    {
                        object pb = AccessTools.Field(adj, "purifiedBrimstone")?.GetValue(null);
                        object pbk = pb == null ? null : AccessTools.Method(pb.GetType(), "GetKey").Invoke(pb, null);
                        if (pbk != null && !toLua.Contains(pbk)) toLua.Add(pbk, rv);
                    }
                    catch { }
                    Plugin.Log.LogInfo("[Fournaise magique] ressource n° " + LuaResourceId + " = " + pkey + " publiée pour le Lua.");
                }
                else { Plugin.Log.LogInfo("[Fournaise magique] tables des ressources introuvables."); return; }
                _mapped = true;
            }
            catch (Exception e) { _mapFailed = true; Plugin.Log.LogWarning("[Fournaise magique] publication Lua : " + (e.InnerException ?? e).Message); }
        }
    }
}

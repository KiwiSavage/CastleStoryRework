// Cristal bleu rangé en caisse sur les palettes (v0.36).
// Une palette montre son contenu par des « éléments d'affichage » (RecepteurDisplay.displayElements) : un objet du modèle
// (caisse, tas, pile…) que le jeu active quand une condition sur le contenu est vraie (ConditionElement : ressource +
// test). Le soufre (OrangeCrystal) est montré dans une caisse ; rien n'était prévu pour le cristal bleu.
// Ici, pour chaque élément du soufre, on ajoute une copie pour le cristal bleu (et une pour le cristal purifié) : même
// caisse, mêmes seuils, l'objet est dupliqué et ses cristaux prennent la matière du cristal bleu du jeu (plus claire pour
// le purifié) ; lumières et particules passent de l'orange au bleu. Fait sur le modèle de la palette (palettes à venir et
// chargées) et sur les palettes déjà posées. Les cristaux posés à plat par PaletteCristaux sont alors retirés (seul le
// halo reste).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Brix.External.Factories;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class PaletteBleue
    {
        static float _next;
        static bool _prefabDone, _logged, _failed;
        static Type _rdType, _deType, _ceType, _akType;
        static FieldInfo _elements, _target, _conditions;
        static MethodInfo _getAdj, _setAdj, _getCopy;
        static object _orange, _blue, _pureKey;
        static Material _blueMat, _pureMat;

        internal static void Tick()
        {
            if (_failed || Time.realtimeSinceStartup < _next) return;
            _next = Time.realtimeSinceStartup + 3f;
            try
            {
                if (!Init()) return;
                RegisterMenu();
                var src = new Factory.AssetKey("ObjetsDynamiques", "Palette");
                if (!_prefabDone && Factory.Exist(src)) { _prefabDone = true; int n = Patch(Factory.Peek(src)); Plugin.Log.LogInfo("[Palettes] modèle de palette : " + n + " affichage(s) du cristal ajouté(s)."); }
                int live = 0;
                foreach (Component d in UnityEngine.Object.FindObjectsOfType(_rdType))
                    if (d != null && d.GetComponent<PaletteBleueMarqueur>() == null && d.GetComponent<BrouetteObjet>() == null && Patch(d.gameObject) > 0) live++;
                if (live > 0) Plugin.Log.LogInfo("[Palettes] cristal en caisse ajouté à " + live + " palette(s) déjà posée(s).");
            }
            catch (Exception e) { _failed = true; Plugin.Log.LogWarning("[Palettes] caisse du cristal : " + e); }
        }

        static bool Init()
        {
            if (_elements != null) return _blue != null && _orange != null;
            _rdType = AccessTools.TypeByName("Brix.Game.Storage.RecepteurDisplay");
            _deType = AccessTools.TypeByName("DisplayElement");
            _ceType = AccessTools.TypeByName("ConditionElement");
            _akType = AccessTools.TypeByName("Brix.Game.AI.AdjectiveKey");
            if (_rdType == null || _deType == null || _ceType == null || _akType == null) { _failed = true; Plugin.Log.LogWarning("[Palettes] types d'affichage introuvables."); return false; }
            _elements = AccessTools.Field(_rdType, "displayElements");
            _target = AccessTools.Field(_deType, "targetObject");
            _conditions = AccessTools.Field(_deType, "conditions");
            _getCopy = AccessTools.Method(_deType, "GetCopy");
            _getAdj = AccessTools.PropertyGetter(_ceType, "relatedAdjective");
            _setAdj = AccessTools.PropertySetter(_ceType, "relatedAdjective");
            var all = AccessTools.Field(_akType, "AllKeys").GetValue(null) as IEnumerable;
            if (all != null)
                foreach (object k in all)
                {
                    string c = Code(k);
                    if (c == "OrangeCrystal") _orange = k;
                    else if (c == "BlueCrystal") _blue = k;
                    else if (c == "PurifiedBlueCrystal") _pureKey = k;
                }
            // types d'adjectif (le menu des palettes ne crée ses commandes que pour le type 3)
            try
            {
                var sb = new System.Text.StringBuilder();
                foreach (object k in new[] { _orange, _blue, _pureKey })
                {
                    if (k == null) continue;
                    object info = AccessTools.Method(_akType, "GetInfo").Invoke(k, null);
                    sb.Append(Code(k)).Append(" type ").Append(Traverse.Create(info).Field("type").GetValue()).Append(", ");
                }
                Plugin.Log.LogInfo("[Palettes] adjectifs : " + sb);
            }
            catch { }
            Materials();
            try
            {
                Type ins = AccessTools.TypeByName("Brix.Legacy.Instructions");
                var cmds = ins == null ? null : AccessTools.Field(ins, "commendes")?.GetValue(null) as IDictionary;
                if (cmds != null)
                    Plugin.Log.LogInfo("[Palettes] commandes du menu : Exclude_BlueCrystal " + (cmds.Contains("Event_Stockpile_Exclude_BlueCrystal") ? "présente" : "ABSENTE") +
                                       ", Exclude_PurifiedBlueCrystal " + (cmds.Contains("Event_Stockpile_Exclude_PurifiedBlueCrystal") ? "présente" : "ABSENTE") + ".");
            }
            catch { }
            return _blue != null && _orange != null;
        }

        // ---------------------------------------------------------------- menu des palettes : commandes manquantes
        // v0.36.5 (journal du 6/12) : le jeu ne crée « Event_Stockpile_Exclude_<ressource> » que pour les ressources de
        // type 3 (Instructions.ExclusionEvents) ; le cristal bleu et le purifié n'en sont pas. On crée les deux commandes
        // de la même façon que le jeu (même fermeture <ExclusionEvents>c__AnonStoreyD, champ adj = la ressource).
        static bool _menuDone;
        static void RegisterMenu()
        {
            if (_menuDone) return;
            // 0.40.1 : les boutons « garder le cristal bleu / purifié » n'existent que dans le Livre modifié
            if (Superpositions.Sauter("Palettes : commandes Event_Stockpile_Exclude_BlueCrystal / PurifiedBlueCrystal")) { _menuDone = true; return; }
            Type ins = AccessTools.TypeByName("Brix.Legacy.Instructions");
            var cmds = ins == null ? null : AccessTools.Field(ins, "commendes")?.GetValue(null) as IDictionary;
            if (cmds == null || !cmds.Contains("Event_Stockpile_Exclude_OrangeCrystal")) return;   // pas encore rempli
            _menuDone = true;
            try
            {
                Type closure = null;
                foreach (Type n in ins.GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public)) if (n.Name.Contains("ExclusionEvents")) { closure = n; break; }
                MethodInfo body = closure == null ? null : AccessTools.Method(closure, "<>m__0");
                FieldInfo adjField = closure == null ? null : AccessTools.Field(closure, "adj");
                Type valueType = cmds.GetType().GetGenericArguments().Length == 2 ? cmds.GetType().GetGenericArguments()[1] : null;
                if (body == null || adjField == null || valueType == null) { Plugin.Log.LogWarning("[Palettes] menu : fermeture du jeu introuvable."); return; }
                var done = new List<string>();
                foreach (object key in new[] { _blue, _pureKey })
                {
                    if (key == null) continue;
                    string name = "Event_Stockpile_Exclude_" + Code(key);
                    if (cmds.Contains(name)) { done.Add(name + " (déjà là)"); continue; }
                    object info = AccessTools.Method(_akType, "GetInfo").Invoke(key, null);
                    object inst = Activator.CreateInstance(closure, true);
                    adjField.SetValue(inst, info);
                    cmds[name] = Delegate.CreateDelegate(valueType, inst, body);
                    done.Add(name);
                }
                Plugin.Log.LogInfo("[Palettes] menu : commandes ajoutées : " + string.Join(", ", done.ToArray()) + ".");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Palettes] menu : " + (e.InnerException ?? e).Message); }
        }

        // objets de l'affichage de palette (tas, caisses, bâche) d'un contenant : la brouette les cache
        internal static List<GameObject> DisplayTargets(GameObject go)
        {
            var res = new List<GameObject>();
            try
            {
                if (_rdType == null) { _rdType = AccessTools.TypeByName("Brix.Game.Storage.RecepteurDisplay"); _deType = AccessTools.TypeByName("DisplayElement"); }
                if (_rdType == null || _deType == null) return res;
                if (_elements == null) _elements = AccessTools.Field(_rdType, "displayElements");
                if (_target == null) _target = AccessTools.Field(_deType, "targetObject");
                if (_dummy == null) _dummy = AccessTools.Field(_rdType, "defaultDummy");
                foreach (Component rd in go.GetComponentsInChildren(_rdType, true))
                {
                    var list = _elements.GetValue(rd) as IList;
                    if (list != null) foreach (object e in list) { var t = e == null ? null : _target.GetValue(e) as GameObject; if (t != null) res.Add(t); }
                    object d = _dummy == null ? null : _dummy.GetValue(rd);
                    GameObject g = d as GameObject ?? (d is Component ? ((Component)d).gameObject : null);
                    if (g != null) res.Add(g);
                }
            }
            catch { }
            return res;
        }

        // objet « par défaut » de l'affichage de la palette (bâche montrée quand aucun élément ne correspond au contenu)
        static FieldInfo _dummy;
        internal static void HideDummy(GameObject pallet)
        {
            try
            {
                if (_rdType == null) return;
                Component rd = pallet.GetComponentInChildren(_rdType, true);
                if (rd == null) return;
                if (_dummy == null) _dummy = AccessTools.Field(_rdType, "defaultDummy");
                object d = _dummy == null ? null : _dummy.GetValue(rd);
                GameObject g = d as GameObject ?? (d is Component ? ((Component)d).gameObject : null);
                if (g != null && g.activeSelf) g.SetActive(false);
            }
            catch { }
        }

        static string Code(object key)
        {
            try { return Traverse.Create(key).Property("codeName").GetValue() as string; } catch { return null; }
        }

        static void Materials()
        {
            try
            {
                var k = new Factory.AssetKey("RawResources", "RawBlueCrystal");
                if (!Factory.Exist(k)) return;
                Renderer r = Factory.Peek(k).GetComponentInChildren<Renderer>(true);
                if (r == null) return;
                _blueMat = r.sharedMaterial;
                _pureMat = new Material(_blueMat) { name = _blueMat.name + " (purifié, caisse)" };
                foreach (string pn in new[] { "_Color", "_Tint", "_BaseColor" })
                    if (_pureMat.HasProperty(pn)) _pureMat.SetColor(pn, Color.Lerp(_pureMat.GetColor(pn), new Color(0.85f, 0.97f, 1f, 1f), 0.55f));
                if (_pureMat.HasProperty("_EmissionColor")) { _pureMat.EnableKeyword("_EMISSION"); _pureMat.SetColor("_EmissionColor", new Color(0.25f, 0.55f, 0.85f)); }
            }
            catch { }
        }

        static bool IsCrystalMat(Material m)
        {
            if (m == null) return false;
            string n = m.name.ToLowerInvariant();
            return n.Contains("crystal") || n.Contains("cristal") || n.Contains("brimstone") || n.Contains("orange") || n.Contains("sulf") || n.Contains("gem");
        }

        static Color Swap(Color c) { return new Color(c.b, c.g, c.r, c.a); }

        // ajoute les copies bleues des éléments du soufre ; renvoie leur nombre
        static int Patch(GameObject go)
        {
            if (go == null || go.GetComponent<PaletteBleueMarqueur>() != null) return 0;
            Component rd = go.GetComponent(_rdType);
            if (rd == null) return 0;
            var list = _elements.GetValue(rd) as IList;
            if (list == null) return 0;
            var add = new List<object>();
            foreach (object e in list)
            {
                if (e == null || !Mentions(e, _orange)) continue;
                var tgt = _target.GetValue(e) as GameObject;
                if (tgt == null) continue;
                if (!_logged) { _logged = true; LogTarget(tgt); }
                foreach (object to in new[] { _blue, _pureKey })
                {
                    if (to == null) continue;
                    bool pure = to == _pureKey;
                    GameObject clone = UnityEngine.Object.Instantiate(tgt, tgt.transform.parent, false);
                    clone.name = tgt.name + (pure ? "_CsrPurifie" : "_CsrBleu");
                    clone.transform.localPosition = tgt.transform.localPosition;
                    clone.transform.localRotation = tgt.transform.localRotation;
                    clone.transform.localScale = tgt.transform.localScale;
                    clone.SetActive(false);
                    Recolor(clone, pure);
                    // v0.36.11 : la caisse n'est plus confiée aux conditions du jeu (elle ne s'allumait jamais pour le cristal
                    // bleu) ; PaletteCristaux l'allume elle-même selon le contenu
                    add.Add(clone);
                }
            }

            if (add.Count > 0) go.AddComponent<PaletteBleueMarqueur>();   // v0.36.1 : pas de marque sans caisse (modèle vide)
            return add.Count;
        }

        static bool Mentions(object element, object adj)
        {
            var conds = _conditions.GetValue(element) as IList;
            if (conds == null) return false;
            foreach (object c in conds) if (c != null && Code(_getAdj.Invoke(c, null)) == Code(adj)) return true;
            return false;
        }

        static void Recolor(GameObject clone, bool pure)
        {
            foreach (Renderer r in clone.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                Material[] ms = r.sharedMaterials;
                bool changed = false;
                bool anyCrystal = false; foreach (Material m in ms) if (IsCrystalMat(m)) anyCrystal = true;
                if (!anyCrystal)
                {
                    // v0.36.1 (journal du 6/12) : la caisse du soufre est UNE matière « Crate » ; les cristaux sont peints
                    // dans sa texture. On en fait une copie où seuls les orangés vifs (les cristaux) passent au bleu.
                    // v0.36.7 : vérifié (images csr_debug) : la texture « Crate_diffuse » n'est que du bois, sans cristal ;
                    // la recoloration teintait les reflets du bois en bleu. La caisse reste telle quelle (les cristaux
                    // sont posés dedans par PaletteCristaux). BlueTextured est gardé pour d'autres usages.
                    continue;
                }
                for (int i = 0; i < ms.Length; i++)
                {
                    if (!IsCrystalMat(ms[i])) continue;
                    Material blue = pure ? _pureMat : _blueMat;
                    if (blue == null) { ms[i] = new Material(ms[i]); foreach (string pn in new[] { "_Color", "_Tint", "_TintColor", "_EmissionColor" }) if (ms[i].HasProperty(pn)) ms[i].SetColor(pn, Swap(ms[i].GetColor(pn))); }
                    else ms[i] = blue;
                    changed = true;
                }
                if (changed) r.sharedMaterials = ms;
            }
            foreach (Light l in clone.GetComponentsInChildren<Light>(true)) l.color = Swap(l.color);
            foreach (ParticleSystem ps in clone.GetComponentsInChildren<ParticleSystem>(true))
            {
                try
                {
                    var main = ps.main;
                    var sc = main.startColor;
                    if (sc.mode == ParticleSystemGradientMode.Color) { sc.color = Swap(sc.color); main.startColor = sc; }
                    else if (sc.mode == ParticleSystemGradientMode.TwoColors) { sc.colorMin = Swap(sc.colorMin); sc.colorMax = Swap(sc.colorMax); main.startColor = sc; }
                }
                catch { }
                Renderer pr = ps.GetComponent<Renderer>();
                if (pr != null && pr.sharedMaterial != null)
                {
                    var m = new Material(pr.sharedMaterial);
                    foreach (string pn in new[] { "_Color", "_TintColor", "_EmissionColor" }) if (m.HasProperty(pn)) m.SetColor(pn, Swap(m.GetColor(pn)));
                    pr.sharedMaterial = m;
                }
            }
        }

        // ---------------------------------------------------------------- texture recolorée (orangés vifs → bleu)
        static readonly Dictionary<string, Material> _texMats = new Dictionary<string, Material>();
        static bool _shaderLogged;
        static readonly string[] TexProps = { "_MainTex", "_BaseMap", "_Albedo", "_AlbedoTex", "_AlbedoMap", "_Diffuse", "_DiffuseTex", "_DiffuseMap", "_Tex", "_ColorTex", "_ColorMap",
                                              "_EmissionMap", "_Emissive", "_EmissiveTex", "_EmissiveMap", "_Illum", "_GlowTex", "_SpecGlossMap", "_MetallicGlossMap" };
        static Material BlueTextured(Material src, bool pure)
        {
            if (src == null) return null;
            string key = src.GetInstanceID() + (pure ? "p" : "b");
            Material done;
            if (_texMats.TryGetValue(key, out done)) return done;
            done = null;
            try
            {
                var m = new Material(src) { name = src.name + (pure ? " (cristal purifié)" : " (cristal bleu)") };
                int n = 0;
                var found = new System.Text.StringBuilder();
                foreach (string prop in TexProps)
                {
                    if (!m.HasProperty(prop)) continue;
                    Texture2D t = m.GetTexture(prop) as Texture2D;
                    found.Append(prop).Append(t == null ? "(vide) " : "(" + t.name + ") ");
                    if (t == null) continue;
                    int changedPx;
                    Texture2D nt = Recolor(t, pure, n == 0 && !pure, out changedPx);
                    if (nt == null) continue;
                    m.SetTexture(prop, nt);
                    n++;
                    Plugin.Log.LogInfo("[Palettes] texture " + prop + " « " + t.name + " » " + t.width + "x" + t.height + " : " + changedPx + " pixels passés au " + (pure ? "bleu clair" : "bleu") + ".");
                }
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Swap(m.GetColor("_EmissionColor")));
                if (!_shaderLogged) { _shaderLogged = true; Plugin.Log.LogInfo("[Palettes] matière « " + src.name + " », shader « " + (src.shader == null ? "?" : src.shader.name) + " », textures : " + (found.Length > 0 ? found.ToString() : "aucune reconnue")); }
                done = n > 0 ? m : null;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Palettes] texture de caisse : " + e.Message); }
            _texMats[key] = done;
            return done;
        }

        static Texture2D Recolor(Texture2D src, bool pure, bool dump, out int changed)
        {
            changed = 0;
            int w = src.width, h = src.height;
            RenderTexture prev = RenderTexture.active, rt = null;
            try
            {
                rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
                t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                Color[] px = t.GetPixels();
                if (dump) Dump(t, "caisse_origine");
                for (int i = 0; i < px.Length; i++)
                {
                    Color c = px[i];
                    float hh, ss, vv;
                    Color.RGBToHSV(c, out hh, out ss, out vv);
                    // orangés / jaunes vifs et lumineux (cristaux de soufre) ; le bois (brun) est plus sombre ou plus terne
                    if (hh < 0.02f || hh > 0.17f || ss < 0.5f || vv < 0.55f) continue;
                    float k = Mathf.Clamp01((ss - 0.5f) / 0.2f) * Mathf.Clamp01((vv - 0.55f) / 0.15f);
                    Color blue = Color.HSVToRGB(0.56f + (hh - 0.08f) * 0.4f, pure ? ss * 0.45f : ss, pure ? Mathf.Min(1f, vv * 1.1f) : vv);
                    blue.a = c.a;
                    px[i] = Color.Lerp(c, blue, k);
                    changed++;
                }
                t.SetPixels(px);
                t.Apply(true);
                t.name = src.name + (pure ? "_CsrPurifie" : "_CsrBleu");
                if (dump) Dump(t, "caisse_bleue");
                return t;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Palettes] lecture de la texture « " + src.name + " » : " + e.Message); return null; }
            finally { RenderTexture.active = prev; if (rt != null) RenderTexture.ReleaseTemporary(rt); }
        }

        static void Dump(Texture2D t, string name)
        {
            try
            {
                string dir = System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "csr_debug");
                System.IO.Directory.CreateDirectory(dir);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + ".png"), t.EncodeToPNG());
            }
            catch { }
        }

        static void LogTarget(GameObject tgt)
        {
            var sb = new System.Text.StringBuilder();
            foreach (Renderer r in tgt.GetComponentsInChildren<Renderer>(true))
            {
                sb.Append(r.name).Append(" [");
                foreach (Material m in r.sharedMaterials) if (m != null) sb.Append(m.name).Append(IsCrystalMat(m) ? "*" : "").Append(' ');
                sb.Append("] ");
            }
            Plugin.Log.LogInfo("[Palettes] affichage du soufre « " + tgt.name + " » : " + sb + "(* = recoloré en bleu)");
        }
    }

    public class PaletteBleueMarqueur : MonoBehaviour { }
}

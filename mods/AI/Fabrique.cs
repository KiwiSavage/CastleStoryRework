// Outils communs pour créer du contenu nouveau dans les fabriques du jeu (v0.41.0).
// Repris d'Echelle.cs, Portail.cs et PaletteBleue.cs quand l'IA a été découpée en trois plugins : les plugins
// Logistique (échelles, brouettes) et Magique (cristal bleu, fournaise, portail) s'en servent pour cloner des modèles et
// des plans existants (empreinte, réserve d'objets, identifiant réseau), régler un coût et partager le matériau bois.
// L'IA seule n'appelle rien ici, à part Tick() qui ne fait rien tant qu'aucun bois n'a été fabriqué.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Brix.External.Factories;
using Brix.External.Factories.Templates;
using Brix.Game.Components;
using Brix.Game.Components.Volumes;
using Brix.Game.Semantique;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Fabrique
    {
        const System.Reflection.BindingFlags AnyInst = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        public static object GetField(object o, string n) { var f = o.GetType().GetField(n, AnyInst); return f == null ? null : f.GetValue(o); }
        public static void SetField(object o, string n, object v)
        {
            var f = o.GetType().GetField(n, AnyInst);
            if (f != null) f.SetValue(o, Convert.ChangeType(v, f.FieldType));
        }

        // Journal : composants et cases du volume (pour régler la pose et le coût).
        public static void Dump(string label, GameObject go)
        {
            try
            {
                var sb = new System.Text.StringBuilder("[Fabrique] " + label + " « " + go.name + " » : ");
                foreach (Component c in go.GetComponents<Component>()) if (c != null) sb.Append(c.GetType().Name).Append(' ');
                foreach (ValidatorComponent vc in go.GetComponentsInChildren<ValidatorComponent>(true))
                    sb.Append("| validateur type=").Append(GetField(vc, "validatorType")).Append(" manque max=").Append(GetField(vc, "MaxMissingSupport")).Append(" invalide ok=").Append(GetField(vc, "CanPlaceInvalid")).Append(' ');
                foreach (VolumeDataComponent v in go.GetComponentsInChildren<VolumeDataComponent>(true))
                    foreach (object kv in (System.Collections.IEnumerable)v)
                    {
                        var t = kv.GetType();
                        object k = t.GetProperty("Key") != null ? t.GetProperty("Key").GetValue(kv, null) : kv;
                        object val = t.GetProperty("Value") != null ? t.GetProperty("Value").GetValue(kv, null) : null;
                        sb.Append("| ").Append(k).Append(' ');
                        if (val != null)
                        {
                            long m = Convert.ToInt64(val);
                            for (int b = 0; b < 63; b++) if ((m & (1L << b)) != 0) sb.Append(Enum.GetName(typeof(VProperty), b) ?? b.ToString()).Append(',');
                        }
                    }
                Recepteur r = go.GetComponent<Brix.Game.Semantique.Recepteur>();
                if (r != null && r.BaseCapacity != null) sb.Append("| coût : ").Append(r.BaseCapacity);
                Plugin.Log.LogInfo(sb.ToString());
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Fabrique] journal : " + e.Message); }
        }

        // Le clone garde l'empreinte du tableau (FactoryImprint = « PaintingTall »), qui fixe sa clé dans la fabrique :
        // sans ça, deux modèles ont la même clé et la création des réserves d'objets plante (écran blanc).
        // v0.27.1 : nom de l'objet (et non plus toujours « CsrEchelle ») : la demi-échelle recevait la même clé que
        // l'échelle → deux réserves d'objets sous la même clé → écran blanc au chargement
        public static void Retag(GameObject go, string factory)
        {
            var key = new Factory.AssetKey(factory, go.name);
            FactoryImprint[] imps = go.GetComponents<FactoryImprint>();
            if (imps.Length == 0) go.AddComponent<FactoryImprint>().AssetKey = key;
            foreach (FactoryImprint fi in imps) fi.AssetKey = key;
        }

        // Si les réserves d'objets sont déjà créées, on ajoute celle du nouveau modèle (sinon elles l'incluront).
        public static void EnsurePool(Factory.AssetKey key)
        {
            try
            {
                var ops = Brix.Lifecycle.Pooling.ObjectPoolSingleton.Instance;
                if (ops == null || ops.IndexedPools == null || ops.IndexedPools.Count == 0 || ops.IndexedPools.ContainsKey(key)) return;
                var m = ops.GetType().GetMethod("AddPoolForKey",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                if (m != null) m.Invoke(ops, new object[] { key });
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Fabrique] réserve d'objets : " + e.Message); }
        }

        public static Factory FindFactory(string name)
        {
            foreach (Factory f in Factory.GetFactories())
                if (f != null && f.name == name) return f;
            return null;
        }

        // Le clone garde l'identifiant réseau du tableau : on lui donne le sien (sinon un client verrait un tableau).
        public static void FixNetworkId(GameObject go, Factory.AssetKey key)
        {
            try
            {
                var ni = go.GetComponent<UnityEngine.Networking.NetworkIdentity>();
                if (ni == null) return;
                var f = typeof(UnityEngine.Networking.NetworkIdentity).GetField("m_AssetId",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (f != null) f.SetValue(ni, key.AssetId);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Fabrique] identifiant réseau : " + e.Message); }
        }

        // Description : Add(adjectif) ajoute l'adjectif (quantité par défaut), Set(adjectif, n) règle la quantité.
        // Retour partie 3 (« le portail demande 16 cristaux purifiés ») : Description.Add range l'objet tel quel, sans copie.
        // Avec un adjectif statique du jeu (Adjectif.purifiedBlueCrystal, plankBlock, iron…), Set(adj, n) réglait donc la
        // quantité de l'objet partagé par toutes les descriptions qui l'avaient reçu (portail 2, fournaise 8, ajouts
        // cumulés → 16). On insère une copie (Adjectif.Clone) quand l'adjectif n'est pas encore dans la description.
        static bool _cloneSignale;
        public static bool DescSet(object desc, object adj, int qty)
        {
            MethodInfo add = null, set = null;
            foreach (MethodInfo m in desc.GetType().GetMethods())
            {
                var ps = m.GetParameters();
                if (ps.Length < 1 || !ps[0].ParameterType.IsAssignableFrom(adj.GetType())) continue;
                if (ps.Length == 1 && (m.Name == "Add" || m.Name == "Set")) add = m;
                else if (ps.Length == 2 && m.Name == "Set" && ps[1].ParameterType.IsPrimitive) set = m;
            }
            if (add == null || set == null)
            {
                var sb = new System.Text.StringBuilder("[Fabrique] méthodes de Description :");
                foreach (MethodInfo m in desc.GetType().GetMethods())
                    if (m.Name == "Set" || m.Name == "Add") { sb.Append(" " + m.Name + "("); foreach (var p in m.GetParameters()) sb.Append(p.ParameterType.Name + " "); sb.Append(")"); }
                Plugin.Log.LogInfo(sb.ToString());
                return false;
            }
            object copie = adj;
            MethodInfo clone = adj.GetType().GetMethod("Clone", Type.EmptyTypes);
            if (clone != null) { try { copie = clone.Invoke(adj, null) ?? adj; } catch { copie = adj; } }
            if (ReferenceEquals(copie, adj) && !_cloneSignale)
            {
                _cloneSignale = true;
                Plugin.Log.LogWarning("[Fabrique] Adjectif.Clone indisponible pour " + adj.GetType().Name + " : l'adjectif partagé est ajouté tel quel.");
            }
            // Add sur un adjectif déjà présent additionne les quantités : sans effet ici, Set règle la valeur juste après
            add.Invoke(desc, new[] { copie });
            set.Invoke(desc, new[] { adj, Convert.ChangeType(qty, set.GetParameters()[1].ParameterType) });
            return true;
        }

        // objets de l'affichage de palette (tas, caisses, bâche) d'un contenant : la brouette les cache
        static Type _rdType, _deType;
        static FieldInfo _elements, _target, _dummy;
        public static List<GameObject> ElementsAffichage(GameObject go)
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

        // Type d'un autre plugin CSR, par son nom complet (ex. « CastleStoryRework.Logistique.BrouetteObjet »), résolu une
        // seule fois puis gardé en cache ; null si ce plugin n'est pas installé. Sert entre plugins qui ne se référencent pas.
        // À n'appeler qu'en jeu (Update / Tick), quand le Chainloader a chargé tous les plugins.
        static readonly Dictionary<string, Type> _typesEntrePlugins = new Dictionary<string, Type>();
        public static Type TypeEntrePlugins(string nomComplet)
        {
            Type t;
            if (!_typesEntrePlugins.TryGetValue(nomComplet, out t))
            {
                t = AccessTools.TypeByName(nomComplet);
                _typesEntrePlugins[nomComplet] = t;
            }
            return t;
        }

        // Vrai si l'objet ou un de ses parents porte un composant de ce type (null = plugin absent : faux).
        // Par exemple Magique qui ignore les brouettes de Logistique.
        public static bool AParentAvecComposant(Component c, Type type)
        {
            if (type == null) return false;
            for (Transform t = c == null ? null : c.transform; t != null; t = t.parent)
                if (t.GetComponent(type) != null) return true;
            return false;
        }

        // ---------------------------------------------------------------- bois commun
        // v0.23.6 (capture du 5/12 : échelle toujours noire) : le matériau « Stockpile » de la palette n'a pas de texture
        // propre (elle lui est donnée en jeu par un autre composant), d'où le noir. On fabrique notre matériau : copie d'un
        // matériau texturé du tableau (même éclairage que le reste du jeu) avec une texture de bois générée, couleur des
        // planches du jeu.
        // zone de la texture des planches utilisée : coin, axe de la longueur, axe de la largeur (en UV)
        static bool _plank;
        static Vector2 _pO, _pLong, _pWide;

        // coordonnées « unité » (le long de la pièce 0..1, autour 0..1, longueur) → UV
        public static Vector2 MapUv(Vector3 k)
        {
            if (!_plank)
                return k.z < 0f ? new Vector2(k.x * 0.3f, k.y * 0.3f) : new Vector2(k.x * k.z * 0.6f, k.y * 1.2f);
            if (k.z < 0f) return _pO + _pLong * (0.45f + 0.1f * k.x) + _pWide * (0.2f + 0.6f * k.y);   // bouts : petit carré de bois
            // montants (2 m) sur toute la longueur de la planche, barreaux (0,8 m) sur une partie ; le tour de la pièce sur
            // 60 % de la largeur (évite les bords de planche)
            float along = Mathf.Clamp01(k.z / 2.1f);
            return _pO + _pLong * ((0.5f - along * 0.5f) + k.x * along) + _pWide * (0.2f + 0.6f * k.y);
        }

        public static void Tangents(Mesh m)
        {
            try { var mi = typeof(Mesh).GetMethod("RecalculateTangents", Type.EmptyTypes); if (mi != null) mi.Invoke(m, null); } catch { }
        }

        // v0.23.8 (capture et journal du 5/12) : les planches portées par les Bricktrons utilisent le matériau « Plank »
        // (shader du jeu, texture Planks_Diffuse). On prend ce matériau tel quel, et la zone de texture de la plus grande
        // face du maillage de planche ; l'échelle a ainsi exactement le bois, l'éclairage et les finitions des planches.
        static float _nextPlankTry;
        static int _plankTries;
        public static void TryPlank()
        {
            if (_plank || !BoisGenere || _plankTries >= 120 || Time.realtimeSinceStartup < _nextPlankTry) return;
            _nextPlankTry = Time.realtimeSinceStartup + 5f;
            if (++_plankTries == 120) Plugin.Log.LogInfo("[Fabrique] matériau des planches introuvable après 10 min, bois généré conservé.");
            try
            {
                foreach (MeshRenderer r in Resources.FindObjectsOfTypeAll<MeshRenderer>())
                {
                    Material mat = r.sharedMaterial;
                    if (mat == null || mat.name != "Plank" || mat.shader == null || !mat.shader.name.StartsWith("Castle Story")) continue;
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                    Mesh pm = mf.sharedMesh;
                    Vector3[] pv = pm.vertices; Vector2[] puv = pm.uv; int[] tri = pm.triangles;
                    if (puv == null || puv.Length != pv.Length) continue;
                    // plus grande face, puis toutes les faces coplanaires (même normale) pour avoir la planche entière
                    int best = -1; float bestA = 0f; Vector3 bestN = Vector3.zero;
                    for (int k = 0; k + 2 < tri.Length; k += 3)
                    {
                        Vector3 cr = Vector3.Cross(pv[tri[k + 1]] - pv[tri[k]], pv[tri[k + 2]] - pv[tri[k]]);
                        if (cr.sqrMagnitude > bestA) { bestA = cr.sqrMagnitude; best = k; bestN = cr.normalized; }
                    }
                    if (best < 0) continue;
                    var face = new List<int>();
                    for (int k = 0; k + 2 < tri.Length; k += 3)
                    {
                        Vector3 cr = Vector3.Cross(pv[tri[k + 1]] - pv[tri[k]], pv[tri[k + 2]] - pv[tri[k]]);
                        if (cr.sqrMagnitude > bestA * 0.05f && Vector3.Dot(cr.normalized, bestN) > 0.99f) { face.Add(tri[k]); face.Add(tri[k + 1]); face.Add(tri[k + 2]); }
                    }
                    // axe 3D le plus long de la face, et sa direction en UV
                    int ia = face[0], ib = face[0]; float far = 0f;
                    foreach (int x in face) foreach (int y in face) { float d = (pv[x] - pv[y]).sqrMagnitude; if (d > far) { far = d; ia = x; ib = y; } }
                    Vector3 axis3 = (pv[ib] - pv[ia]).normalized;
                    Vector3 side3 = Vector3.Cross(bestN, axis3).normalized;
                    // UV = O + a*L + b*W : on cherche les extrêmes le long et en travers
                    float aMin = float.MaxValue, aMax = float.MinValue, bMin = float.MaxValue, bMax = float.MinValue;
                    foreach (int x in face)
                    {
                        float a = Vector3.Dot(pv[x], axis3), b = Vector3.Dot(pv[x], side3);
                        aMin = Mathf.Min(aMin, a); aMax = Mathf.Max(aMax, a);
                        bMin = Mathf.Min(bMin, b); bMax = Mathf.Max(bMax, b);
                    }
                    // gradient UV le long de chaque axe (moindres carrés simples sur les sommets de la face)
                    Vector2 gA = Vector2.zero, gB = Vector2.zero; float sAA = 0, sBB = 0;
                    Vector2 uvC = Vector2.zero; float cA = 0, cB = 0;
                    foreach (int x in face) { uvC += puv[x]; cA += Vector3.Dot(pv[x], axis3); cB += Vector3.Dot(pv[x], side3); }
                    uvC /= face.Count; cA /= face.Count; cB /= face.Count;
                    foreach (int x in face)
                    {
                        float da = Vector3.Dot(pv[x], axis3) - cA, db = Vector3.Dot(pv[x], side3) - cB;
                        Vector2 du = puv[x] - uvC;
                        gA += du * da; sAA += da * da; gB += du * db; sBB += db * db;
                    }
                    if (sAA < 1e-6f || sBB < 1e-6f) continue;
                    gA /= sAA; gB /= sBB;   // UV par unité de longueur
                    _pLong = gA * (aMax - aMin);
                    _pWide = gB * (bMax - bMin);
                    _pO = uvC - gA * (cA - aMin) - gB * (cB - bMin);
                    _plank = true;
                    Bois = mat;
                    // les maillages en bois (échelles, portails, abris…) recalculent leurs UV
                    if (BoisRepris != null)
                        foreach (Action a in BoisRepris.GetInvocationList())
                            try { a(); } catch (Exception e) { Plugin.Log.LogWarning("[Fabrique] bois des planches (abonné) : " + e.Message); }
                    Plugin.Log.LogInfo("[Fabrique] bois des planches repris : matériau « " + mat.name + " » (" + r.name + "), zone UV " + _pO.ToString("F3") + " long " + _pLong.ToString("F3") + " large " + _pWide.ToString("F3") + ".");
                    return;
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Fabrique] bois des planches : " + e.Message); }
        }
                // matériau bois commun aux structures en bois créées par les plugins (null tant qu'il n'est pas fabriqué)
        public static Material Bois;
        // Copie d'un matériau texturé de « src » avec une texture de bois générée (devient Fabrique.Bois).
        public static Material MateriauBois(GameObject src)
        {
            try
            {
                Material basis = null;
                var seen = new System.Text.StringBuilder();
                foreach (Renderer r in src.GetComponentsInChildren<Renderer>(true))
                    foreach (Material m in r.sharedMaterials)
                    {
                        if (m == null) continue;
                        Texture mt = m.HasProperty("_MainTex") ? m.mainTexture : null;
                        seen.Append(m.name + " (" + m.shader.name + ", texture " + (mt == null ? "aucune" : mt.name) + ") ; ");
                        if (basis == null && mt != null) basis = m;
                    }
                Shader fallback = null;
                if (basis == null)
                    foreach (string sn in new[] { "Legacy Shaders/Diffuse", "Diffuse", "Standard", "Mobile/Diffuse" })
                        if ((fallback = Shader.Find(sn)) != null) break;
                Plugin.Log.LogInfo("[Fabrique] matériaux du tableau : " + seen + "→ base " + (basis != null ? basis.name : fallback != null ? fallback.name : "aucune"));
                if (basis == null && fallback == null) return null;
                Material w = basis != null ? new Material(basis) : new Material(fallback);
                w.name = "CsrEchelleBois";
                w.mainTexture = WoodTexture();
                w.mainTextureScale = Vector2.one; w.mainTextureOffset = Vector2.zero;
                if (w.HasProperty("_Color")) w.color = Color.white;
                BoisGenere = true;
                Bois = w;
                return w;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Fabrique] matériau bois : " + e.Message); return null; }
        }

        // bois des planches du jeu : brun doré, veines dans la longueur
        static Texture2D WoodTexture()
        {
            // v0.23.7 (capture du 5/12) : teinte des planches du jeu, brun doré plus soutenu, veines sombres marquées
            // comme les planches peintes à la main du jeu.
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "CsrEchelleBois", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[S * S];
            var rnd = new System.Random(227860);
            Color light = new Color(0.86f, 0.63f, 0.30f), mid = new Color(0.76f, 0.53f, 0.22f), dark = new Color(0.47f, 0.30f, 0.11f);
            float[] vein = new float[S];
            for (int y = 0; y < S; y++) vein[y] = (float)rnd.NextDouble();
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    // y = autour de la pièce (8 facettes → 8 bandes), x = dans la longueur
                    float g = 0.5f + 0.5f * Mathf.Sin(y * 1.7f + Mathf.Sin(x * 0.18f + vein[y] * 6f) * 1.6f);
                    Color c = Color.Lerp(mid, light, g * 0.8f + 0.1f * vein[y]);
                    // veines sombres fines
                    float streak = Mathf.Abs(Mathf.Sin(y * 0.55f + Mathf.Sin(x * 0.10f) * 2.5f));
                    if (streak < 0.10f) c = Color.Lerp(c, dark, 0.55f);
                    c *= 0.97f + 0.06f * (float)rnd.NextDouble();
                    px[y * S + x] = new Color32((byte)Mathf.Clamp(c.r * 255, 0, 255), (byte)Mathf.Clamp(c.g * 255, 0, 255), (byte)Mathf.Clamp(c.b * 255, 0, 255), 255);
                }
            tex.SetPixels32(px);
            tex.Apply(true);
            return tex;
        }

        // vrai quand le bois est un matériau fabriqué (texture générée) : les UV passent alors par MapUv
        public static bool BoisGenere { get; private set; }

        // Appelé quand le bois des planches du jeu a été repris (Fabrique.Bois change, MapUv aussi) : chaque structure en
        // bois recalcule les UV de ses maillages.
        public static event Action BoisRepris;

        // Fabrique le bois commun s'il n'existe pas encore, à partir du grand tableau (comme l'échelle) ; null si impossible.
        public static Material PreparerBois()
        {
            if (Bois != null) return Bois;
            try
            {
                GameObject bp = Factory.Peek(new Factory.AssetKey("Blueprints", "PaintingTall"));
                Blueprint b = bp == null ? null : bp.GetComponent<Blueprint>();
                if (b == null || Factory.AssetKey.IsNullOrEmpty(b.BlueprintResult) || !Factory.Exist(b.BlueprintResult)) return null;
                GameObject src = Factory.Peek(b.BlueprintResult);
                return src == null ? null : MateriauBois(src);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Fabrique] bois commun : " + e.Message); return null; }
        }

        // Appelé chaque image par le plugin IA : reprise du bois des planches dès qu'elles sont chargées (rien à faire tant
        // qu'aucun bois n'a été fabriqué).
        internal static void Tick() { if (BoisGenere && !_plank) TryPlank(); }
    }
}

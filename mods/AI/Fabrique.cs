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

        // Un clone dont l'Apparence n'a pas de ressource principale casse LuaExtenders.ToDynValue (affichage des
        // recettes) : on relance Apparence.Initialize, puis, faute de mieux, on recopie la principale du modèle.
        public static void AssurerApparence(GameObject go, GameObject modele)
        {
            try
            {
                if (go == null || Apparence.PrincipaleOf(go) != null) return;
                var fP = typeof(Apparence).GetField("_principale", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                var mI = typeof(Apparence).GetMethod("Initialize", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public, null, Type.EmptyTypes, null);
                Component[] apps = go.GetComponentsInChildren(typeof(Apparence), true);
                foreach (Component c in apps)
                    if (mI != null && fP != null && fP.GetValue(c) == null) mI.Invoke(c, null);
                if (Apparence.PrincipaleOf(go) != null) { Plugin.Log.LogInfo("[Fabrique] " + go.name + " : apparence réinitialisée."); return; }
                object p = modele != null ? (object)Apparence.PrincipaleOf(modele) : null;
                if (p != null && fP != null)
                    foreach (Component c in apps) if (fP.GetValue(c) == null) fP.SetValue(c, p);
                if (Apparence.PrincipaleOf(go) != null) Plugin.Log.LogInfo("[Fabrique] " + go.name + " : ressource principale reprise du modèle.");
                else Plugin.Log.LogWarning("[Fabrique] " + go.name + " : toujours sans ressource principale (" + apps.Length + " Apparence).");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Fabrique] apparence de " + (go != null ? go.name : "?") + " : " + e.Message); }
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

        // ---- Recettes à identifiant stable ----
        // RecipeMaker.Make() prend CookBook.GetNextID() : l'identifiant d'une recette ajoutée dépend de l'ordre de création
        // (plugins installés, recréations), alors qu'il est sérialisé (file de l'atelier, ordres réseau). Les plugins de
        // contenu passent par RecetteStable avec un identifiant fixe tiré de leur numéro de recette Lua.
        static FieldInfo _fRecettes, _fProchain, _fId;
        static readonly Dictionary<int, RecipeInfo> _stables = new Dictionary<int, RecipeInfo>();

        // Identifiant fixe, compté depuis le haut de l'octet : 255 - (numéro de recette Lua - 100) × 5 - pièce (0-4).
        // La file d'un atelier est synchronisée et sauvegardée dans un seul long (CraftingState.ToLong / FromLong :
        // ids[i] << 8i, relu par (v >> 8i) & 255) : un identifiant doit tenir dans un octet (1-255), sinon il déborde
        // sur les cases voisines (0.41.2 avant correction : 10000 + numLua × 10 + pièce, 11010 relu comme la recette 2,
        // d'où un casque, un bouclier et un arc à la place du kit de mage). Les recettes du jeu prennent les numéros
        // bas (CookBook.cctor, une trentaine) : 100 → 255, 101 → 250-254, 102 → 245, 103 → 240… jusqu'à 140 environ.
        public static int IdRecetteStable(int numLua, int piece) { return 255 - (numLua - 100) * 5 - piece; }

        // Fabrique la recette avec rm.Make() puis la réenregistre sous l'identifiant demandé. Une recette déjà créée sous
        // cet identifiant par cet appel est renvoyée telle quelle (pas de Make, compteur inchangé). Si l'identifiant est
        // pris par une recette étrangère, la recette garde son identifiant ordinaire et l'erreur est journalisée.
        public static RecipeInfo RecetteStable(RecipeMaker rm, int id, string libelle)
        {
            if (rm == null) return null;
            RecipeInfo deja;
            if (_stables.TryGetValue(id, out deja)) return deja;
            if (id < 1 || id > 255)
            {
                Plugin.Log.LogError("[Fabrique] recette « " + libelle + " » : identifiant " + id + " hors de 1-255 (la file d'atelier ne garde qu'un octet par recette), identifiant ordinaire gardé.");
                return rm.Make();
            }
            RecipeInfo r = rm.Make();
            if (r == null) return null;
            try
            {
                if (_fRecettes == null) _fRecettes = AccessTools.Field(typeof(CookBook), "RecipesById");
                if (_fProchain == null) _fProchain = AccessTools.Field(typeof(CookBook), "nextId");
                var dict = _fRecettes == null ? null : _fRecettes.GetValue(null) as Dictionary<int, RecipeInfo>;
                if (dict == null) { Plugin.Log.LogWarning("[Fabrique] recette « " + libelle + " » : CookBook.RecipesById introuvable, identifiant " + r.id + " gardé."); return r; }
                if (dict.ContainsKey(id))
                {
                    Plugin.Log.LogError("[Fabrique] recette « " + libelle + " » : l'identifiant " + id + " est déjà pris par une autre recette, identifiant " + r.id + " gardé (non stable).");
                    return r;
                }
                // champ cherché avant de toucher au dictionnaire : sans lui, la recette garde son numéro ordinaire
                if (_fId == null) _fId = AccessTools.Field(typeof(RecipeInfo), "id");
                if (_fId == null) { Plugin.Log.LogWarning("[Fabrique] recette « " + libelle + " » : champ RecipeInfo.id introuvable, identifiant " + r.id + " gardé."); return r; }
                int ancien = r.id;
                dict.Remove(ancien);
                // Rend le numéro consommé par Make si personne n'en a pris d'autre entre-temps.
                if (_fProchain != null && (int)_fProchain.GetValue(null) == ancien + 1) _fProchain.SetValue(null, ancien);
                // RecipeInfo.id est en lecture seule (readonly) : écrit par réflexion, une fois par recette
                try { _fId.SetValue(r, id); }
                catch { dict[ancien] = r; throw; } // la recette reste joignable sous son ancien numéro
                dict[id] = r;
                _stables[id] = r;
                Plugin.Log.LogInfo("[Fabrique] recette « " + libelle + " » enregistrée sous l'identifiant stable " + id + ".");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Fabrique] recette « " + libelle + " » : " + e.Message); }
            return r;
        }

        // ---- File d'atelier sauvegardée avec une recette inconnue ----
        // CraftingState.ArrayToRecipe(int[] source, List<RecipeInfo> result) relit les 8 cases de la file synchronisée :
        // result.Clear() puis, pour chaque numéro non nul, result.Add(CookBook.GetById(n)). Une sauvegarde faite avant les
        // identifiants stables (ou avec un plugin de contenu retiré) contient un numéro absent de CookBook.RecipesById :
        // KeyNotFoundException à chaque rafraîchissement de l'atelier, qui ne fabrique plus rien. Même boucle, en sautant
        // les numéros inconnus (journalisés une fois chacun) ; la case disparaît à la prochaine modification de la file.
        static readonly HashSet<int> _inconnues = new HashSet<int>();

        public static bool ArrayToRecipePrefix(int[] source, List<RecipeInfo> result)
        {
            Dictionary<int, RecipeInfo> dict;
            try
            {
                if (_fRecettes == null) _fRecettes = AccessTools.Field(typeof(CookBook), "RecipesById");
                dict = _fRecettes == null ? null : _fRecettes.GetValue(null) as Dictionary<int, RecipeInfo>;
            }
            catch { dict = null; }
            if (dict == null || source == null || result == null) return true; // comportement d'origine
            result.Clear();
            for (int i = 0; i < source.Length && i < 8; i++)
            {
                int n = source[i];
                if (n == 0) continue;
                RecipeInfo r;
                if (dict.TryGetValue(n, out r)) { result.Add(r); continue; }
                if (_inconnues.Add(n))
                    Plugin.Log.LogWarning("[Fabrique] file d'atelier : recette n° " + n + " inconnue (sauvegarde ancienne ou plugin retiré), ignorée.");
            }
            return false;
        }
        // ---------------------------------------------------------------- recettes passées au Lua
        // LuaExtenders.ToDynValue(List<RecipeInfo>, Script) (appelé par Crafting.GetRecipeInfo, Data_Recipe.lua) lit sur
        // chaque recette Ingredients(), heat et Apparence.PrincipaleOf(Factory.Peek(Creates)).GetKey() sans aucun contrôle :
        // une recette nulle, un produit absent de sa fabrique ou sans ressource principale lève une NullReferenceException,
        // et si c'est au chargement d'une partie le jeu affiche « Erreur » et retourne au menu. On retire ces recettes de
        // la liste transmise (copie, la liste du jeu n'est pas touchée) et on dit laquelle, une fois chacune.
        static readonly HashSet<string> _recettesLuaSignalees = new HashSet<string>();

        public static void ToDynValuePrefix(ref List<RecipeInfo> recipes)
        {
            try
            {
                if (recipes == null) { recipes = new List<RecipeInfo>(); Signaler("liste", "liste de recettes nulle, remplacée par une liste vide."); return; }
                List<RecipeInfo> propre = null;
                for (int i = 0; i < recipes.Count; i++)
                {
                    string motif = MotifRecetteInvalide(recipes[i]);
                    if (motif == null) { if (propre != null) propre.Add(recipes[i]); continue; }
                    if (propre == null) { propre = new List<RecipeInfo>(recipes.Count); for (int j = 0; j < i; j++) propre.Add(recipes[j]); }
                    string id = recipes[i] == null ? "nulle" : recipes[i].id.ToString();
                    Signaler(id, "recette " + id + " retirée de l'affichage Lua : " + motif + ".");
                }
                if (propre != null) recipes = propre;
            }
            catch (Exception e) { Signaler("exception", "contrôle des recettes Lua : " + e.Message); }
        }

        static string MotifRecetteInvalide(RecipeInfo r)
        {
            if (r == null) return "recette nulle";
            if (r.Ingredients() == null) return "ingrédients nuls";
            if (r.Creates == null) return "aucun produit";
            GameObject go = Factory.Exist(r.Creates) ? Factory.Peek(r.Creates) : null;
            if (go == null) return "produit " + r.Creates + " absent de sa fabrique";
            if (Apparence.PrincipaleOf(go) == null) return "produit " + r.Creates + " sans ressource principale (Apparence)";
            return null;
        }

        static void Signaler(string cle, string texte)
        {
            if (_recettesLuaSignalees.Add(cle)) Plugin.Log.LogError("[Fabrique] " + texte);
        }

        // ---------------------------------------------------------------- matériaux variantes (0.43.1, fiche apparence-outils-sacs § 3.6)
        // Habillage des objets déjà chargés par le jeu (outils, sacs) sans toucher à leurs matériaux partagés : une copie
        // teintée par couple (matériau source, teinte, lueur), créée une seule fois à la première demande puis gardée en
        // cache. Sert à Wardrobe (variantes d'outils et de sacs) et, plus tard, à Logistics (aspect selon le palier).
        //  - teinte : multipliée à la couleur du matériau. D'abord par la première propriété de couleur présente
        //    (ProprietesCouleurTeinte : `_Color`…) ; à défaut, par une copie teintée de la première texture présente
        //    (ProprietesTextureTeinte : `_MainTex`, puis les noms des nœuds Shader Forge, `_Diffuse` pour les
        //    « FalloffBumpDiffuse » du jeu) : Graphics.Blit vers une RenderTexture puis lecture en Texture2D (les textures
        //    du jeu ne sont pas lisibles par GetPixels), elle aussi faite une fois par (texture, teinte). `_FalloffColor`
        //    (liseré) ne sert jamais à teindre.
        //    Composantes au-dessus de 1 : éclaircit (bornée à 255 dans la copie de texture).
        //  - lueur (alpha > 0) : `_EmissionColor` (mot-clé _EMISSION), à défaut `_FalloffColor` (reflet de bord des
        //    shaders « FalloffBumpDiffuse » du jeu). Color.clear = aucune lueur.
        // Chaque matériau source est journalisé une fois avec la méthode retenue. Ne jamais appeler à chaque image sur de
        // nouvelles couleurs : chaque couleur différente crée un matériau.

        // Propriétés de couleur et de texture cherchées par HasProperty (Unity 5.6 ne sait pas lister celles d'un shader).
        // Couleurs (valeur au relevé), textures (nom et taille au relevé), autres (nom seul).
        static readonly string[] _couleursConnues =
        {
            "_Color", "_MainColor", "_TintColor", "_BaseColor", "_DiffuseColor", "_Tint", "_FalloffColor", "_RimColor",
            "_EmissionColor", "_SpecColor"
        };
        static readonly string[] _texturesConnues =
        {
            "_MainTex", "_Diffuse", "_Albedo", "_MainTexture", "_Texture", "_Normals", "_BumpMap", "_Normal", "_EmissionMap",
            "_DiffuseCracks", "_NormalsCracks", "_Mask"
        };
        static readonly string[] _autresConnues =
            { "_Falloff", "_FalloffPower", "_Emission", "_Gloss", "_Shininess", "_SpecularLevel", "_Cutoff", "_Parallax" };

        // Propriétés qui servent à teindre, dans l'ordre d'essai (couleur d'abord, sauf shader forcé vers la copie).
        static readonly string[] ProprietesCouleurTeinte = { "_Color", "_BaseColor", "_Tint", "_DiffuseColor" };
        static readonly string[] ProprietesTextureTeinte = { "_MainTex", "_Diffuse", "_Albedo", "_MainTexture", "_Texture" };

        static string ProprieteCouleur(Material m)
        {
            for (int i = 0; i < ProprietesCouleurTeinte.Length; i++) if (m.HasProperty(ProprietesCouleurTeinte[i])) return ProprietesCouleurTeinte[i];
            return null;
        }

        // première propriété de texture présente et remplie
        static string ProprieteTexture(Material m, out Texture tx)
        {
            for (int i = 0; i < ProprietesTextureTeinte.Length; i++)
            {
                string p = ProprietesTextureTeinte[i];
                if (!m.HasProperty(p)) continue;
                tx = m.GetTexture(p);
                if (tx != null) return p;
            }
            tx = null;
            return null;
        }

        struct CleVariante
        {
            public int Source, Tr, Tg, Tb, Ta, Lr, Lg, Lb, La;
        }

        sealed class ComparateurCle : IEqualityComparer<CleVariante>
        {
            public bool Equals(CleVariante a, CleVariante b)
            {
                return a.Source == b.Source && a.Tr == b.Tr && a.Tg == b.Tg && a.Tb == b.Tb && a.Ta == b.Ta
                       && a.Lr == b.Lr && a.Lg == b.Lg && a.Lb == b.Lb && a.La == b.La;
            }

            public int GetHashCode(CleVariante k)
            {
                unchecked
                {
                    int h = k.Source;
                    h = h * 31 + k.Tr; h = h * 31 + k.Tg; h = h * 31 + k.Tb; h = h * 31 + k.Ta;
                    h = h * 31 + k.Lr; h = h * 31 + k.Lg; h = h * 31 + k.Lb; h = h * 31 + k.La;
                    return h;
                }
            }
        }

        static readonly Dictionary<CleVariante, Material> _variantes = new Dictionary<CleVariante, Material>(new ComparateurCle());
        static readonly Dictionary<CleVariante, Texture2D> _texturesTeintees = new Dictionary<CleVariante, Texture2D>(new ComparateurCle());
        static readonly HashSet<int> _variantesSignalees = new HashSet<int>();

        // couleur arrondie au centième : deux appels avec « la même » couleur retombent sur la même entrée
        static int Q(float v) { return Mathf.RoundToInt(v * 100f); }

        static CleVariante Cle(int source, Color teinte, Color lueur)
        {
            return new CleVariante
            {
                Source = source, Tr = Q(teinte.r), Tg = Q(teinte.g), Tb = Q(teinte.b), Ta = Q(teinte.a),
                Lr = Q(lueur.r), Lg = Q(lueur.g), Lb = Q(lueur.b), La = Q(lueur.a)
            };
        }

        /// <summary>Copie teintée (et éventuellement lumineuse) de <paramref name="source"/>, en cache : le même appel
        /// rend toujours le même matériau. Null si la source est nulle. Si le shader n'offre ni `_Color` ni texture
        /// principale, la copie est rendue sans teinte (journalisé une fois).</summary>
        public static Material MateriauVariante(Material source, Color teinte, Color lueur)
        {
            if (source == null) return null;
            CleVariante k = Cle(source.GetInstanceID(), teinte, lueur);
            Material m;
            if (_variantes.TryGetValue(k, out m) && m != null) return m;
            m = null;
            try
            {
                m = new Material(source) { name = source.name + "_CsrVariante" };
                string methode;
                bool change = false; // la copie diffère-t-elle de la source ?
                string pc = CopieForcee(source) ? null : ProprieteCouleur(m);
                if (pc != null)
                {
                    m.SetColor(pc, Multiplier(source.GetColor(pc), teinte));
                    methode = "teinte par " + pc;
                    change = true;
                }
                else
                {
                    Texture src;
                    string pt = ProprieteTexture(source, out src);
                    Texture2D tt = pt != null ? TextureTeintee(src, teinte) : null;
                    string forcee = CopieForcee(source) ? " (shader forcé vers la copie de texture)" : "";
                    if (tt != null) { m.SetTexture(pt, tt); methode = "teinte par copie de la texture « " + tt.name + " » (" + pt + ")" + forcee; change = true; }
                    else methode = EstNeutre(teinte) ? "sans teinte" : "aucune teinte possible" + forcee
                        + (pt == null ? " (aucune propriété de texture reconnue : " + string.Join(", ", ProprietesTextureTeinte) + ")" : " (shader de copie absent ou copie impossible)");
                }
                if (lueur.a > 0f)
                {
                    if (m.HasProperty("_EmissionColor")) { m.SetColor("_EmissionColor", lueur); m.EnableKeyword("_EMISSION"); methode += ", lueur par _EmissionColor"; change = true; }
                    else if (m.HasProperty("_FalloffColor")) { m.SetColor("_FalloffColor", lueur); methode += ", lueur par _FalloffColor"; change = true; }
                    else methode += ", lueur impossible";
                }
                if (_variantesSignalees.Add(source.GetInstanceID()))
                    Plugin.Log.LogInfo("[Fabrique] matériau variante de « " + source.name + " » (shader « " + (source.shader != null ? source.shader.name : "?") + " ») : " + methode
                                       + (change ? "" : " ; la source sert telle quelle") + ".");
                if (!change)
                {
                    // copie identique à la source : inutile de la garder
                    UnityEngine.Object.Destroy(m);
                    m = source;
                }
                _variantes[k] = m;
                return m;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Fabrique] matériau variante de « " + source.name + " » : " + e.Message);
                if (m != null && m != source) { try { UnityEngine.Object.Destroy(m); } catch { } }
                _variantes[k] = source; // pas de nouvel essai à chaque appel : la source telle quelle
                return source;
            }
        }

        static bool EstNeutre(Color c) { return Q(c.r) == 100 && Q(c.g) == 100 && Q(c.b) == 100; }

        static Color Multiplier(Color a, Color b) { return new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a); }

        /// <summary>Noms de shaders qui ont `_Color` sans s'en servir : leurs matériaux passent toujours par la copie
        /// teintée de la texture. Vide par défaut ; rempli par un plugin (Wardrobe : réglage ShadersCopieTexture) d'après
        /// le relevé du journal. Ne touche que les variantes créées ensuite (cache).</summary>
        public static readonly HashSet<string> ShadersCopieTexture = new HashSet<string>();

        static bool CopieForcee(Material m)
        {
            return ShadersCopieTexture.Count > 0 && m != null && m.shader != null && ShadersCopieTexture.Contains(m.shader.name);
        }

        /// <summary>Chemin de teinte que prendra <see cref="MateriauVariante"/> pour ce matériau (texte du relevé).</summary>
        public static string CheminTeinte(Material m)
        {
            if (m == null) return "pas de teinte possible";
            bool forcee = CopieForcee(m);
            string pc = forcee ? null : ProprieteCouleur(m);
            if (pc != null) return "teinte par " + pc;
            Texture tx;
            string pt = ProprieteTexture(m, out tx);
            if (pt != null)
            {
                if (MatMultiplication() == null) return "pas de teinte possible (shader de copie absent)";
                return "teinte par copie de la texture " + pt + " « " + tx.name + " » (carte graphique)" + (forcee ? ", shader forcé" : "");
            }
            return "pas de teinte possible : aucune couleur (" + string.Join(", ", ProprietesCouleurTeinte) + ") ni texture remplie ("
                   + string.Join(", ", ProprietesTextureTeinte) + ") reconnue" + (forcee ? ", shader forcé" : "");
        }

        // Matériau qui multiplie la couleur déjà présente dans la cible par _Color, sans toucher à l'alpha de la copie :
        // Hidden/Internal-Colored en mélange DstColor × Zero (résultat = couleur de destination × couleur du shader).
        // _Color garde un alpha de 1, car DstColor/Zero multiplie aussi l'alpha de la destination.
        // (Sprites/Default et UI/Default, essayés avant, prémultipliaient la couleur par l'alpha ou mettaient l'alpha au carré.)
        const string ShaderMultiplication = "Hidden/Internal-Colored";
        static Material _matMultiplication;
        static bool _matMultiplicationCherche;

        static Material MatMultiplication()
        {
            if (_matMultiplicationCherche) return _matMultiplication;
            _matMultiplicationCherche = true;
            try
            {
                Shader sh = Shader.Find(ShaderMultiplication);
                if (sh != null)
                {
                    Material mat = new Material(sh) { name = "CsrMultiplicationTeinte", hideFlags = HideFlags.DontSave };
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.DstColor);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                    mat.SetInt("_ZWrite", 0);
                    mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
                    if (mat.HasProperty("_ZTest")) mat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
                    _matMultiplication = mat;
                    Plugin.Log.LogInfo("[Fabrique] copie teintée des textures sur la carte graphique : copie exacte puis multiplication de la couleur par « " + sh.name + " » (alpha conservé).");
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Fabrique] shader de copie « " + ShaderMultiplication + " » inutilisable : " + e.Message);
                _matMultiplication = null;
            }
            if (_matMultiplication == null)
                Plugin.Log.LogWarning("[Fabrique] shader de copie « " + ShaderMultiplication + " » absent : pas de copie teintée des textures, matériaux sans _Color laissés tels quels.");
            return _matMultiplication;
        }

        // Copie teintée de la texture principale, une fois par (texture, teinte), sur la carte graphique (aucun tableau
        // de pixels côté processeur ; Apply(true, true) libère la copie lisible) : copie exacte par Graphics.Blit, puis
        // multiplication de la seule couleur (voir MatMultiplication). Null si pas de texture, teinte neutre, shader de
        // copie absent ou erreur.
        // Sous Direct3D 9, la couleur passée au sommet est bornée à 1 (et la cible ARGB32 aussi) : une teinte qui
        // éclaircit (ex. 1,18 du sac) reste sans effet sur ce chemin seulement ; elle est juste par _Color.
        static Texture2D TextureTeintee(Texture src, Color teinte)
        {
            if (EstNeutre(teinte) || src == null) return null;
            CleVariante k = Cle(src.GetInstanceID(), teinte, Color.clear);
            Texture2D t;
            if (_texturesTeintees.TryGetValue(k, out t)) return t;
            _texturesTeintees[k] = null; // un seul essai par (texture, teinte), même en cas d'échec
            Material mult = MatMultiplication();
            if (mult == null) return null;
            float debut = Time.realtimeSinceStartup;
            int w = src.width, h = src.height;
            // au plus 2048 de côté : Blit réduit la copie
            while (w > 2048 || h > 2048) { w = Mathf.Max(1, w / 2); h = Mathf.Max(1, h / 2); }
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            RenderTexture avant = RenderTexture.active;
            t = null;
            Color centreSource, centreCopie;
            try
            {
                t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = src.name + "_CsrTeinte" };
                // 1) copie exacte
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                t.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                centreSource = t.GetPixel(w / 2, h / 2);
                // 2) couleur de la copie × teinte, alpha inchangé
                mult.color = new Color(teinte.r, teinte.g, teinte.b, 1f);
                Graphics.Blit(Texture2D.whiteTexture, rt, mult);
                RenderTexture.active = rt;
                t.ReadPixels(new Rect(0, 0, w, h), 0, 0, true);
                centreCopie = t.GetPixel(w / 2, h / 2);
                t.wrapMode = src.wrapMode;
                t.filterMode = src.filterMode;
                t.anisoLevel = src.anisoLevel;
                t.Apply(true, true);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Fabrique] copie teintée de la texture « " + src.name + " » impossible : " + e.Message);
                if (t != null) { try { UnityEngine.Object.Destroy(t); } catch { } }
                return null;
            }
            finally
            {
                RenderTexture.active = avant;
                RenderTexture.ReleaseTemporary(rt);
            }
            _texturesTeintees[k] = t;
            Plugin.Log.LogInfo("[Fabrique] texture « " + src.name + " » (" + src.width + "×" + src.height + ") copiée teintée en " + w + "×" + h
                               + " (" + Mathf.RoundToInt((Time.realtimeSinceStartup - debut) * 1000f) + " ms) ; pixel central : source "
                               + centreSource + ", copie " + centreCopie + ".");
            return t;
        }

        /// <summary>Relevé des matériaux d'un objet pour le journal : par rendu, chaque matériau avec son shader, ses
        /// propriétés connues présentes (couleur avec sa valeur), sa texture principale (taille, lisible ou non) et ses
        /// mots-clés. Ne modifie rien.</summary>
        public static string DecrireMateriaux(GameObject go)
        {
            if (go == null) return "objet absent";
            var sb = new System.Text.StringBuilder();
            try
            {
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null || r is ParticleSystemRenderer) continue;
                    sb.Append("[rendu « ").Append(r.name).Append(" » ").Append(r.GetType().Name);
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null) sb.Append(", maillage « ").Append(mf.sharedMesh.name).Append(" »");
                    sb.Append("] ");
                    foreach (Material m in r.sharedMaterials)
                    {
                        if (m == null) { sb.Append("(matériau nul) ; "); continue; }
                        sb.Append("« ").Append(m.name).Append(" » shader « ").Append(m.shader != null ? m.shader.name : "?").Append(" » :");
                        int trouvees = 0;
                        foreach (string p in _couleursConnues)
                        {
                            if (!m.HasProperty(p)) continue;
                            trouvees++;
                            Color c = m.GetColor(p);
                            sb.Append(' ').Append(p).Append('=').Append(c.r.ToString("F2")).Append('/').Append(c.g.ToString("F2")).Append('/').Append(c.b.ToString("F2")).Append('/').Append(c.a.ToString("F2"));
                            if (p == "_FalloffColor") sb.Append(" (liseré, jamais teint)");
                        }
                        foreach (string p in _texturesConnues)
                        {
                            if (!m.HasProperty(p)) continue;
                            trouvees++;
                            Texture tx = m.GetTexture(p);
                            sb.Append(' ').Append(p);
                            if (tx == null) { sb.Append("=aucune"); continue; }
                            sb.Append("=« ").Append(tx.name).Append(" » ").Append(tx.width).Append('×').Append(tx.height);
                            bool lisible = false;
                            var t2 = tx as Texture2D;
                            if (t2 != null) { try { t2.GetPixel(0, 0); lisible = true; } catch { } }
                            sb.Append(lisible ? " lisible" : " non lisible");
                        }
                        foreach (string p in _autresConnues)
                            if (m.HasProperty(p)) { trouvees++; sb.Append(' ').Append(p); }
                        if (trouvees == 0) sb.Append(" aucune propriété connue");
                        string[] mc = m.shaderKeywords;
                        if (mc != null && mc.Length > 0) sb.Append(" mots-clés ").Append(string.Join(",", mc));
                        sb.Append(" → ").Append(CheminTeinte(m));
                        sb.Append(" ; ");
                    }
                }
            }
            catch (Exception e) { sb.Append("erreur : ").Append(e.Message); }
            return sb.Length == 0 ? "aucun rendu" : sb.ToString();
        }
    }
}

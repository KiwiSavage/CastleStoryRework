// 0.1.2 (fiche docs/design/rails-wagons.md) : rails, rail en pente et wagon, trois structures du menu.
//
// Création à l'exécution (modèle : Brouette.CreateBarrow / CreateBarrowBp) : les trois objets sont des copies de la
// palette (ObjetsDynamiques.Palette : une case, traversable, contenant, sauvegardée avec son contenu) nommées
// « CsrRail », « CsrRailPente » et « CsrWagon » ; leurs plans sont des copies du plan de la palette (Blueprints.Pallet).
// Les objets sont toujours créés (une sauvegarde qui en contient se charge même avec Activer = false) ; seules les
// entrées du menu dépendent du réglage (globale Lua CsrRailsInactifs lue par Meta_Structure.lua, Superpositions).
//
// Les rails ne gardent rien : leur contenant est fermé (postfix de Recepteur.HasRoomFor, ensemble Fermes). Le wagon
// n'est ouvert qu'en attente au départ de la voie (voir Wagons).
//
// Voies : graphe recalculé 0,5 s après la pose ou la disparition d'un rail. Chaque rail a des « bouts » en coordonnées
// doublées (milieu des faces de sa case) ; deux rails qui partagent un bout sont reliés. Une voie valide est une chaîne :
// chaque rail a au plus deux voisins, exactement deux terminus, au moins deux rails. Croisement, embranchement ou boucle :
// la composante n'est pas une voie (pas d'aiguillage en V1). Le rail en pente relie sa case au niveau du dessus ; son
// sens (vers où il monte) est déduit des rails voisins, à défaut de son orientation de pose.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Engine;
using Brix.External.Factories;
using Brix.External.Factories.Templates;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Game.Semantique;
using Brix.Game.AI.KnowledgeSpace;
using HarmonyLib;
using MoonSharp.Interpreter;
using UnityEngine;
using UnityEngine.Networking;
using CastleStoryRework.AI;

namespace CastleStoryRework.Logistique
{
    // Une voie : chaîne de rails entre deux terminus, parcourue par une ligne brisée (indice 0 = départ, où l'on charge).
    internal class Voie
    {
        public int Id;
        public long Signature;
        public readonly List<RailCsr> Rails = new List<RailCsr>();
        public readonly List<Vector3> Points = new List<Vector3>();
        public float[] Cumul = new float[0];
        public float Longueur;
        public XYZ CelluleDebut, CelluleFin;

        public void Mesurer()
        {
            Cumul = new float[Points.Count];
            float l = 0f;
            for (int i = 1; i < Points.Count; i++) { l += Vector3.Distance(Points[i - 1], Points[i]); Cumul[i] = l; }
            Longueur = l;
        }

        public void Inverser()
        {
            Points.Reverse(); Rails.Reverse();
            XYZ c = CelluleDebut; CelluleDebut = CelluleFin; CelluleFin = c;
            Mesurer();
        }

        // point à l'abscisse s (0..Longueur) et direction de la ligne à cet endroit
        public Vector3 Point(float s, out Vector3 tangente)
        {
            tangente = Vector3.forward;
            int n = Points.Count;
            if (n == 0) return Vector3.zero;
            if (n == 1) return Points[0];
            if (s <= 0f) { tangente = (Points[1] - Points[0]).normalized; return Points[0]; }
            for (int i = 1; i < n; i++)
            {
                if (s > Cumul[i] && i < n - 1) continue;
                float seg = Cumul[i] - Cumul[i - 1];
                float k = seg <= 0.0001f ? 0f : Mathf.Clamp01((s - Cumul[i - 1]) / seg);
                tangente = (Points[i] - Points[i - 1]).normalized;
                return Vector3.Lerp(Points[i - 1], Points[i], k);
            }
            return Points[n - 1];
        }

        // abscisse du point de la ligne le plus proche de p, et distance
        public float Projeter(Vector3 p, out float dist)
        {
            dist = float.MaxValue;
            float best = 0f;
            for (int i = 1; i < Points.Count; i++)
            {
                Vector3 a = Points[i - 1], b = Points[i], ab = b - a;
                float l2 = ab.sqrMagnitude;
                float k = l2 <= 0.000001f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2);
                float d = Vector3.Distance(p, a + ab * k);
                if (d < dist) { dist = d; best = Cumul[i - 1] + (Cumul[i] - Cumul[i - 1]) * k; }
            }
            return best;
        }

        public static string Txt(XYZ c) { return "(" + c.x + "," + c.y + "," + c.z + ")"; }
    }

    // Composant posé sur les deux modèles de rail (droit et en pente).
    public class RailCsr : MonoBehaviour
    {
        internal static readonly HashSet<RailCsr> Tous = new HashSet<RailCsr>();
        public bool pente;

        // calculé à chaque reconstruction des voies
        [NonSerialized] internal XYZ cellule;
        [NonSerialized] internal Vector3 sol, decalage;   // centre du sol de la case (monde) ; sol - centre de la case
        [NonSerialized] internal int dirPente = -1;       // indice de direction monde (Rails.DX/DZ) vers où il monte
        [NonSerialized] internal int[] bouts;             // 3 entiers par bout (coordonnées doublées)
        [NonSerialized] internal int masque, degre, composante;
        [NonSerialized] internal int cleMaillage = -1;
        [NonSerialized] MeshFilter _mf;
        [NonSerialized] int _recId;

        void OnEnable()
        {
            Tous.Add(this);
            Rails.Sale();
            Recepteur r = GetComponent<Recepteur>();
            _recId = r == null ? 0 : r.GetInstanceID();
            if (_recId != 0) Rails.Fermes.Add(_recId);
        }

        void OnDisable()
        {
            Tous.Remove(this);
            Rails.Sale();
            if (_recId != 0) Rails.Fermes.Remove(_recId);
            cleMaillage = -1;
        }

        internal void Maille(int cle)
        {
            if (cle == cleMaillage) return;
            if (_mf == null)
            {
                Transform t = transform.Find(Rails.NomMaillage);
                _mf = t == null ? null : t.GetComponent<MeshFilter>();
            }
            Mesh m = Rails.Maillage(cle);
            if (_mf == null || m == null) return;
            _mf.sharedMesh = m;
            cleMaillage = cle;
        }
    }

    public static class Rails
    {
        public const string NomRail = "CsrRail", NomPente = "CsrRailPente", NomWagon = "CsrWagon", NomMaillage = "CsrVoieMaillage";
        internal static Factory.AssetKey CleRail, ClePente, CleWagon;
        internal static bool Actif = true;                                   // réglage Activer, relu toutes les 2 s
        internal static readonly HashSet<int> Fermes = new HashSet<int>();   // Recepteur fermés au rangement (rails, wagons)
        internal static readonly List<Voie> Voies = new List<Voie>();
        internal static readonly HashSet<int> Proteges = new HashSet<int>(); // wagons où l'IA du jeu ne puise pas (hors vidage)
        internal static readonly int[] DX = { 1, -1, 0, 0 }, DZ = { 0, 0, 1, -1 };

        static bool _sale, _fini;
        static float _saleA, _prochain, _prochainReglage;
        static int _echecs, _prochainId = 1, _horsVoieJrn = -1;
        static Factory _creeDans;
        static Vector3 _baseLocale = new Vector3(0f, -0.5f, 0f);   // centre du sol de la case dans le repère du modèle

        // ================================================================ patchs
        internal static void Init(Harmony h)
        {
            int ok = 0;
            ok += Patch(h, AccessTools.Method(typeof(Recepteur), "HasRoomFor", new[] { typeof(GameObject) }), null, "PlacePostfix", "Recepteur.HasRoomFor (rails et wagons fermés au rangement)");
            ok += Patch(h, AccessTools.Method(typeof(Blueprint), "OnRequested"), null, "PlanDemandePostfix", "Blueprint.OnRequested (coût des chantiers)");
            ok += Patch(h, AccessTools.Method(typeof(Blueprint), "OnReceivedNewItem"), null, "PlanRecuPostfix", "Blueprint.OnReceivedNewItem (fin des chantiers)");
            MethodInfo best = null;
            foreach (MethodInfo m in typeof(Labor).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (m.Name == "BestRecepteurToStore" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType != typeof(GameObject)) best = m;
            ok += Patch(h, best, null, "RangementPostfix", "Labor.BestRecepteurToStore (chargement du wagon)", Priority.Low);
            ok += Patch(h, AccessTools.PropertyGetter(typeof(Locomotion4), "CanRun"), null, "CourirPostfix", "Locomotion4.CanRun (le pousseur marche)");
            ok += Patch(h, AccessTools.Method(typeof(Recepteur), "Carries", new[] { typeof(Ressource) }), null, "PrisePostfix", "Recepteur.Carries(Ressource) (pas de ramassage dans un wagon hors vidage)");
            try
            {
                Type lc = AccessTools.TypeByName("Brix.Lua.LuaCrafting");
                MethodInfo reg = lc == null ? null : AccessTools.Method(lc, "Register");
                if (reg == null) throw new Exception("LuaCrafting.Register introuvable");
                h.Patch(reg, postfix: new HarmonyMethod(typeof(Rails).GetMethod("LuaPostfix")) { priority = Priority.Low });
                ok++;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Rails] globale Lua CsrRailsInactifs : " + e.Message + " (le menu montrera les rails même désactivés)."); }
            Wagons.Init();
            WagonOrdres.Init(h);
            Plugin.Log.LogInfo((ok == 7 ? "Patch OK : " : "Patch partiel (" + ok + "/7) : ") + "Rails et wagons (plans, voies, poussée)" + (Plugin.RailsActiver.Value ? "" : " ; réglage Activer = false : absents du menu, wagons existants immobiles"));
        }

        static int Patch(Harmony h, MethodBase m, string prefix, string postfix, string quoi, int priorite = -1)
        {
            try
            {
                if (m == null) throw new Exception("méthode introuvable");
                HarmonyMethod post = postfix == null ? null : new HarmonyMethod(typeof(Rails).GetMethod(postfix));
                if (post != null && priorite >= 0) post.priority = priorite;
                h.Patch(m, prefix: prefix == null ? null : new HarmonyMethod(typeof(Rails).GetMethod(prefix)), postfix: post);
                return 1;
            }
            catch (Exception e) { Plugin.Log.LogError("[Rails] patch " + quoi + " échoué : " + e.Message); return 0; }
        }

        // appelé très souvent pour tous les contenants : sortie immédiate dans le cas courant
        public static void PlacePostfix(Recepteur __instance, ref bool __result)
        {
            if (!__result || Fermes.Count == 0 || __instance == null) return;
            if (Fermes.Contains(__instance.GetInstanceID())) __result = false;
        }

        // relecture : Knowledge.ClosestObjectToPickup passe par Carries(Ressource) ; un wagon en chargement ou en route
        // n'est pas une réserve (le vidage du wagon prend lui-même les objets par Transactor.Take)
        public static void PrisePostfix(Recepteur __instance, ref bool __result)
        {
            if (!__result || Proteges.Count == 0 || __instance == null) return;
            if (Proteges.Contains(__instance.GetInstanceID())) __result = false;
        }

        public static void RangementPostfix(Labor __instance, ref GameObject __result) { Wagons.Rangement(__instance, ref __result); }
        public static void CourirPostfix(Locomotion4 __instance, ref bool __result) { Wagons.Courir(__instance, ref __result); }

        // Activer = false : globale lue par les lignes ajoutées à Meta_Structure.lua (entrées du menu absentes)
        public static void LuaPostfix(object[] __args)
        {
            try
            {
                Script script = __args != null && __args.Length > 0 ? __args[0] as Script : null;
                if (script == null) return;
                script.Globals.Set("CsrRailsInactifs", Plugin.RailsActiver.Value ? DynValue.False : DynValue.True);
            }
            catch { }
        }

        internal static void Sale() { if (!_sale) { _sale = true; _saleA = Time.realtimeSinceStartup + 0.5f; } }

        // ================================================================ Tick du plugin
        internal static void Tick()
        {
            float now = Time.realtimeSinceStartup;
            if (now >= _prochainReglage)
            {
                _prochainReglage = now + 2f;
                Actif = Plugin.RailsActiver.Value;
            }
            if (!_fini && now >= _prochain)
            {
                _prochain = now + 1f;
                Factory cur = Fabrique.FindFactory("Blueprints");
                if (cur != null && cur != _creeDans)
                {
                    try { if (Creer()) { _creeDans = cur; _echecs = 0; } }
                    catch (Exception e)
                    {
                        if (++_echecs >= 5) _fini = true;
                        Plugin.Log.LogError("[Rails] création impossible (essai " + _echecs + "/5) : " + e);
                    }
                }
            }
            if (_sale && now >= _saleA)
            {
                _sale = false;
                try { Reconstruire(); } catch (Exception e) { Plugin.Log.LogError("[Rails] calcul des voies : " + e); }
            }
            try { Wagons.Tick(); } catch (Exception e) { Wagons.Erreur("suivi", e); }
            try { WagonOrdres.Tick(); } catch (Exception e) { Wagons.Erreur("roue", e); }
        }

        // ================================================================ création des objets et des plans
        static bool Creer()
        {
            Type od = AccessTools.TypeByName("Brix.External.Factories.ObjetsDynamiques") ?? AccessTools.TypeByName("ObjetsDynamiques");
            Factory.AssetKey src = null;
            try { src = od == null ? null : AccessTools.Field(od, "Palette").GetValue(null) as Factory.AssetKey; } catch { }
            if (src == null) src = new Factory.AssetKey("ObjetsDynamiques", "Palette");
            if (!Factory.Exist(src)) return false;
            Factory f = Fabrique.FindFactory(src.Factory);
            if (f == null) return false;
            // relecture : sans condition, la fabrique peut être refaite à chaque chargement (Objet repart si la clé existe)
            CleRail = Objet(src, f, NomRail, 0);
            ClePente = Objet(src, f, NomPente, 1);
            CleWagon = Objet(src, f, NomWagon, 2);
            if (CleRail == null || ClePente == null || CleWagon == null) return false;
            return Plan(NomRail, CleRail, 0) && Plan(NomPente, ClePente, 1) && Plan(NomWagon, CleWagon, 2);
        }

        // genre : 0 rail, 1 rail en pente, 2 wagon
        static Factory.AssetKey Objet(Factory.AssetKey src, Factory f, string nom, int genre)
        {
            var key = new Factory.AssetKey(src.Factory, nom);
            if (Factory.Exist(key)) return key;
            GameObject go = UnityEngine.Object.Instantiate(Factory.Peek(src));
            go.name = nom;
            Fabrique.PreparerBois();
            if (genre == 2) { StyleWagon(go); go.AddComponent<WagonCsr>(); }
            else { StyleRail(go, genre == 1); go.AddComponent<RailCsr>().pente = genre == 1; }
            try { Recepteur rec = go.GetComponent<Recepteur>(); if (rec != null) Melange(rec); } catch { }
            Fabrique.Retag(go, f.name);
            key = f.AddAsset<CloneTemplate>(go);
            Fabrique.EnsurePool(key);
            Fabrique.FixNetworkId(go, key);
            FactoryRegistrator.RegisterFactory(f);
            Plugin.Log.LogInfo("[Rails] objet créé : " + key + " (copie de " + src + ").");
            return key;
        }

        static bool Plan(string nom, Factory.AssetKey resultat, int genre)
        {
            Factory bpFactory = Fabrique.FindFactory("Blueprints");
            var srcBpKey = new Factory.AssetKey("Blueprints", "Pallet");
            if (bpFactory == null || !Factory.Exist(srcBpKey)) return false;
            foreach (Factory.AssetKey k in bpFactory.AssetKeys) if (k.Name == nom) return true;
            GameObject bp = UnityEngine.Object.Instantiate(Factory.Peek(srcBpKey));
            bp.name = nom;
            var blueprint = bp.GetComponent<Blueprint>();
            if (blueprint == null) { UnityEngine.Object.Destroy(bp); return false; }
            blueprint.BlueprintResult = resultat;
            // fantôme du plan : l'objet construit
            MeshFilter target = null;
            foreach (MeshFilter mf in bp.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) { target = mf; break; }
            if (target != null)
            {
                Transform root = bp.transform, mt = target.transform;
                BoxCollider bc = bp.GetComponent<BoxCollider>();
                Vector3 b = bc == null ? new Vector3(0f, -0.5f, 0f) : new Vector3(bc.center.x, bc.center.y - bc.size.y * 0.5f, bc.center.z);
                var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector3>(); var t = new List<int>();
                if (genre == 2) MailleWagon(v, n, u, t, b);
                else MailleVoie(v, n, u, t, b, genre == 1 ? 16 + 2 : 12);
                for (int i = 0; i < v.Count; i++) { v[i] = mt.InverseTransformPoint(root.TransformPoint(v[i])); n[i] = mt.InverseTransformDirection(root.TransformDirection(n[i])).normalized; }
                target.sharedMesh = Brouette.Build(nom + "Plan", v, n, u, t);
                foreach (Renderer o in bp.GetComponentsInChildren<Renderer>(true))
                {
                    MeshFilter mf = o.GetComponent<MeshFilter>();
                    if (mf != null && mf != target && mf.sharedMesh != null) mf.sharedMesh = new Mesh();
                }
            }
            try
            {
                Recepteur rec = bp.GetComponent<Recepteur>();
                if (rec != null && rec.BaseCapacity != null) Cout(rec, genre);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Rails] coût de " + nom + " : " + (e.InnerException ?? e).Message); }
            Fabrique.Retag(bp, bpFactory.name);
            Factory.AssetKey bpKey = bpFactory.AddAsset<CloneTemplate>(bp);
            Fabrique.EnsurePool(bpKey);
            Fabrique.FixNetworkId(bp, bpKey);
            FactoryRegistrator.RegisterFactory(bpFactory);
            Plugin.Log.LogInfo("[Rails] plan " + bpKey + " → " + resultat + " (coût " + Planches(genre) + " planche(s) + " + Fer(genre) + " fer).");
            return true;
        }

        static int Planches(int genre) { return genre == 2 ? 6 : 1; }
        static int Fer(int genre) { return genre == 2 ? 2 : 1; }

        // ================================================================ coût (modèle : Passages.Cout)
        static object _adjPlanche, _adjFer; static MethodInfo _clear; static FieldInfo _melange;
        static PropertyInfo _dico, _pre; static bool _dicoCherche, _preCherche;

        static void Melange(Recepteur rec)
        {
            if (_melange == null) _melange = AccessTools.Field(typeof(Recepteur), "_acceptMultipleResouceType");
            if (_melange != null) _melange.SetValue(rec, true);
        }

        static void Cout(Recepteur rec, int genre)
        {
            if (_adjPlanche == null)
            {
                Type adj = AccessTools.TypeByName("Brix.Game.AI.Adjectif");
                _adjPlanche = AccessTools.Field(adj, "plankBlock").GetValue(null);
                _adjFer = AccessTools.Field(adj, "iron").GetValue(null);
            }
            object desc = rec.BaseCapacity;
            if (_clear == null) _clear = AccessTools.Method(desc.GetType(), "Clear");
            _clear.Invoke(desc, null);
            Fabrique.DescSet(desc, _adjPlanche, Planches(genre));
            Fabrique.DescSet(desc, _adjFer, Fer(genre));
            Melange(rec);
            try
            {
                if (!_dicoCherche) { _dicoCherche = true; _dico = AccessTools.Property(desc.GetType(), "DicoAdjectif"); }
                object d = _dico == null ? null : _dico.GetValue(desc, null);
                if (d == null) return;
                if (!_preCherche) { _preCherche = true; _pre = AccessTools.Property(d.GetType(), "Preloaded"); }
                if (_pre != null && (bool)_pre.GetValue(d, null)) _pre.SetValue(d, false, null);
            }
            catch { }
        }

        static int Genre(Blueprint bp)
        {
            if (bp == null || CleRail == null) return -1;
            Factory.AssetKey r = bp.BlueprintResult;
            if (CleRail.Equals(r)) return 0;
            if (ClePente != null && ClePente.Equals(r)) return 1;
            if (CleWagon != null && CleWagon.Equals(r)) return 2;
            return -1;
        }

        // chaque chantier posé reçoit le coût (le modèle seul peut être recopié avec le coût de la palette)
        public static void PlanDemandePostfix(Blueprint __instance)
        {
            try
            {
                int g = Genre(__instance);
                if (g < 0) return;
                Recepteur rec = __instance.GetComponent<Recepteur>();
                if (rec == null || rec.BaseCapacity == null) return;
                Cout(rec, g);
                rec.ResetDescriptions();
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Rails] coût du chantier : " + (e.InnerException ?? e).Message); }
        }

        // matériaux tous livrés sans que le jeu tienne le plan pour « plein » : transformation forcée (modèle : brouette)
        static readonly Dictionary<int, float> _morphes = new Dictionary<int, float>();
        static PropertyInfo _released; static bool _releasedCherche;
        // plan de destruction (anti), ou déjà rendu au pool / en destruction (propriété Released, comme le jeu)
        static bool PlanHorsJeu(Blueprint b)
        {
            if (b.IsAnti) return true;
            if (!_releasedCherche) { _releasedCherche = true; _released = AccessTools.Property(typeof(Blueprint), "Released"); }
            try { return _released != null && (bool)_released.GetValue(b, null); } catch { return true; }
        }
        public static void PlanRecuPostfix(Blueprint __instance)
        {
            try
            {
                if (!NetworkServer.active || __instance == null) return;
                int g = Genre(__instance);
                if (g < 0 || !__instance.gameObject.activeInHierarchy) return;
                if (PlanHorsJeu(__instance)) return;   // relecture : plan libéré ou en destruction, pas de transformation
                Recepteur rec = __instance.GetComponent<Recepteur>();
                if (rec == null) return;
                int n = rec.StoredItems.Count;
                if (n < Planches(g) + Fer(g) || rec.IsFull()) return;
                int id = __instance.GetInstanceID();
                float now = Time.realtimeSinceStartup, t;
                if (_morphes.TryGetValue(id, out t) && now - t < 5f) return;
                if (_morphes.Count > 16) _morphes.Clear();
                _morphes[id] = now;
                Plugin.Log.LogInfo("[Rails] chantier « " + __instance.name + " » avec ses " + n + " matériaux mais pas « plein » pour le jeu : transformation forcée.");
                __instance.MorphToObject();
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Rails] fin du chantier : " + (e.InnerException ?? e).Message); }
        }

        // ================================================================ apparence
        static void StyleRail(GameObject go, bool pente)
        {
            BoxCollider bc = go.GetComponent<BoxCollider>();
            if (bc != null) { _baseLocale = new Vector3(bc.center.x, bc.center.y - bc.size.y * 0.5f, bc.center.z); }
            var enfant = new GameObject(NomMaillage);
            enfant.transform.SetParent(go.transform, false);
            enfant.AddComponent<MeshFilter>().sharedMesh = Maillage(pente ? 16 + 2 : 12);
            var r = enfant.AddComponent<MeshRenderer>();
            if (Fabrique.Bois != null) r.sharedMaterial = Fabrique.Bois;
            foreach (Renderer o in go.GetComponentsInChildren<Renderer>(true))
            {
                if (o == r) continue;
                MeshFilter mf = o.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) mf.sharedMesh = new Mesh();
            }
        }

        static void StyleWagon(GameObject go)
        {
            MeshFilter target = null;
            foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) { target = mf; break; }
            if (target == null) return;
            Transform root = go.transform, mt = target.transform;
            BoxCollider bc = go.GetComponent<BoxCollider>();
            Vector3 b = bc == null ? new Vector3(0f, -0.5f, 0f) : new Vector3(bc.center.x, bc.center.y - bc.size.y * 0.5f, bc.center.z);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector3>(); var t = new List<int>();
            MailleWagon(v, n, u, t, b);
            for (int i = 0; i < v.Count; i++) { v[i] = mt.InverseTransformPoint(root.TransformPoint(v[i])); n[i] = mt.InverseTransformDirection(root.TransformDirection(n[i])).normalized; }
            target.sharedMesh = Brouette.Build(NomWagon, v, n, u, t);
            // boîte de survol sur tout le wagon (celle de la palette n'est qu'un plateau au ras du sol), bas conservé
            if (bc != null && bc.size.y < 0.9f) { float bottom = bc.center.y - bc.size.y * 0.5f; bc.size = new Vector3(bc.size.x, 0.9f, bc.size.z); bc.center = new Vector3(bc.center.x, bottom + 0.45f, bc.center.z); }
            WagonOrdres.Etiqueter(go);
            Renderer r = target.GetComponent<Renderer>();
            if (r != null && Fabrique.Bois != null) r.sharedMaterial = Fabrique.Bois;
            foreach (Renderer o in go.GetComponentsInChildren<Renderer>(true))
            {
                if (o == r) continue;
                MeshFilter mf = o.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null && o.GetComponent<Recepteur>() == null) mf.sharedMesh = new Mesh();
            }
        }

        // maillages des rails, dans le repère du modèle : clé 0..15 = rail droit (bits des directions locales reliées
        // +x, -x, +z, -z), 16..19 = rail en pente montant vers la direction locale (clé - 16)
        static readonly Dictionary<int, Mesh> _maillages = new Dictionary<int, Mesh>();
        internal static Mesh Maillage(int cle)
        {
            Mesh m;
            if (_maillages.TryGetValue(cle, out m) && m != null) return m;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector3>(); var t = new List<int>();
            MailleVoie(v, n, u, t, _baseLocale, cle);
            m = Brouette.Build(NomRail + cle, v, n, u, t);
            _maillages[cle] = m;
            return m;
        }

        static Vector3 Dir(int i) { return new Vector3(DX[i], 0f, DZ[i]); }

        static void Poutre(List<Vector3> v, List<Vector3> n, List<Vector3> u, List<int> t, Vector3 a, Vector3 b, float w, float h)
        {
            Vector3 d = b - a;
            if (d.sqrMagnitude < 0.00001f) return;
            Brouette.AddBox(v, n, u, t, a, Quaternion.LookRotation(d), new Vector3(-w, -h, 0f), new Vector3(w, h, d.magnitude));
        }

        const float Ecart = 0.3f, HautRail = 0.1f;
        static void MailleVoie(List<Vector3> v, List<Vector3> n, List<Vector3> u, List<int> t, Vector3 b, int cle)
        {
            Vector3 up = Vector3.up;
            if (cle >= 16)
            {
                Vector3 d = Dir(cle - 16), l = new Vector3(-d.z, 0f, d.x);
                Vector3 lo = b - d * 0.5f, hi = b + d * 0.5f + up;
                for (int s = -1; s <= 1; s += 2)
                    Poutre(v, n, u, t, lo + l * (Ecart * s) + up * HautRail, hi + l * (Ecart * s) + up * HautRail, 0.035f, 0.035f);
                for (int k = 0; k < 4; k++)
                {
                    Vector3 c = Vector3.Lerp(lo, hi, (k + 0.5f) / 4f) + up * 0.03f;
                    Poutre(v, n, u, t, c - l * 0.45f, c + l * 0.45f, 0.06f, 0.03f);
                }
                // poteaux sous le haut de la pente
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 p = b + d * 0.42f + l * (0.38f * s);
                    Poutre(v, n, u, t, p, p + up * 0.92f, 0.04f, 0.04f);
                }
                return;
            }
            int m = cle & 15, cnt = 0;
            for (int i = 0; i < 4; i++) if ((m & (1 << i)) != 0) cnt++;
            if (cnt == 0) m = 12;
            else if (cnt == 1) m = (m & 3) != 0 ? 3 : 12;
            bool courbe = cnt == 2 && m != 3 && m != 12;
            if (courbe)
            {
                int i1 = -1, i2 = -1;
                for (int i = 0; i < 4; i++) if ((m & (1 << i)) != 0) { if (i1 < 0) i1 = i; else i2 = i; }
                Vector3 d1 = Dir(i1), d2 = Dir(i2), cn = b + (d1 + d2) * 0.5f;
                const int seg = 6;
                for (int s = -1; s <= 1; s += 2)
                {
                    float r = 0.5f + Ecart * s;
                    for (int k = 0; k < seg; k++)
                    {
                        float a0 = Mathf.PI * 0.5f * k / seg, a1 = Mathf.PI * 0.5f * (k + 1) / seg;
                        Vector3 p0 = cn + (-d2 * Mathf.Cos(a0) - d1 * Mathf.Sin(a0)) * r + up * HautRail;
                        Vector3 p1 = cn + (-d2 * Mathf.Cos(a1) - d1 * Mathf.Sin(a1)) * r + up * HautRail;
                        Poutre(v, n, u, t, p0, p1, 0.035f, 0.035f);
                    }
                }
                for (int k = 0; k < 3; k++)
                {
                    float a = Mathf.PI * 0.5f * (k + 0.5f) / 3f;
                    Vector3 rad = -d2 * Mathf.Cos(a) - d1 * Mathf.Sin(a);
                    Poutre(v, n, u, t, cn + rad * 0.05f + up * 0.03f, cn + rad * 0.95f + up * 0.03f, 0.06f, 0.03f);
                }
                return;
            }
            for (int i = 0; i < 4; i++)
            {
                if ((m & (1 << i)) == 0) continue;
                Vector3 d = Dir(i), l = new Vector3(-d.z, 0f, d.x);
                for (int s = -1; s <= 1; s += 2)
                    Poutre(v, n, u, t, b + l * (Ecart * s) + up * HautRail, b + d * 0.5f + l * (Ecart * s) + up * HautRail, 0.035f, 0.035f);
                for (int k = 0; k < 2; k++)
                {
                    Vector3 c = b + d * (0.1f + 0.25f * k) + up * 0.03f;
                    Poutre(v, n, u, t, c - l * 0.45f, c + l * 0.45f, 0.06f, 0.03f);
                }
            }
        }

        // wagon : caisse ouverte sur quatre roues, origine au sol (b), avant vers +z
        static void MailleWagon(List<Vector3> v, List<Vector3> n, List<Vector3> u, List<int> t, Vector3 b)
        {
            Quaternion q = Quaternion.identity;
            Action<Vector3, Vector3> box = (lo, hi) => Brouette.AddBox(v, n, u, t, b, q, lo, hi);
            box(new Vector3(-0.4f, 0.14f, -0.45f), new Vector3(0.4f, 0.2f, 0.45f));
            box(new Vector3(-0.4f, 0.2f, -0.45f), new Vector3(-0.35f, 0.55f, 0.45f));
            box(new Vector3(0.35f, 0.2f, -0.45f), new Vector3(0.4f, 0.55f, 0.45f));
            box(new Vector3(-0.35f, 0.2f, -0.45f), new Vector3(0.35f, 0.55f, -0.4f));
            box(new Vector3(-0.35f, 0.2f, 0.4f), new Vector3(0.35f, 0.55f, 0.45f));
            // essieux et roues
            for (int k = -1; k <= 1; k += 2)
            {
                box(new Vector3(-0.44f, 0.09f, 0.3f * k - 0.03f), new Vector3(0.44f, 0.15f, 0.3f * k + 0.03f));
                for (int s = -1; s <= 1; s += 2)
                    Brouette.WheelMesh(v, n, u, t, b + new Vector3(0.43f * s, 0.12f, 0.3f * k), q, 0.9f);
            }
        }

        // ================================================================ voies
        static readonly List<RailCsr> _rails = new List<RailCsr>();
        static readonly Dictionary<long, RailCsr> _parCellule = new Dictionary<long, RailCsr>();
        static readonly Dictionary<long, List<RailCsr>> _parBout = new Dictionary<long, List<RailCsr>>();

        const int Off = 1 << 20;
        internal static long Cle(int x, int y, int z) { return ((long)(x + Off) << 42) | ((long)(y + Off) << 21) | (long)(z + Off); }
        static long Cle(XYZ c) { return Cle(c.x, c.y, c.z); }

        static XYZ Cellule(GameObject go)
        {
            BaseVoxelTransform bvt = go.GetComponent<BaseVoxelTransform>();
            if (bvt != null) return bvt.position;
            return XYZ.FromVector3(go.transform.position);
        }

        static void Mesurer(RailCsr r)
        {
            r.cellule = Cellule(r.gameObject);
            BoxCollider bc = r.GetComponent<BoxCollider>();
            if (bc != null)
            {
                Vector3 c = r.transform.TransformPoint(bc.center);
                float y = r.transform.TransformPoint(new Vector3(bc.center.x, bc.center.y - bc.size.y * 0.5f, bc.center.z)).y;
                r.sol = new Vector3(c.x, y, c.z);
            }
            else r.sol = r.cellule.ToVector3() + new Vector3(0f, -0.5f, 0f);
            r.decalage = r.sol - r.cellule.ToVector3();
        }

        static int DirMonde(Vector3 v)
        {
            if (Mathf.Abs(v.x) >= Mathf.Abs(v.z)) return v.x >= 0f ? 0 : 1;
            return v.z >= 0f ? 2 : 3;
        }

        static bool RailA(int x, int y, int z, bool penteSeulement, int dirPente)
        {
            RailCsr r;
            if (!_parCellule.TryGetValue(Cle(x, y, z), out r)) return false;
            if (!penteSeulement) return !r.pente;
            return r.pente && (dirPente < 0 || r.dirPente == dirPente);
        }

        static void Reconstruire()
        {
            _rails.Clear(); _parCellule.Clear(); _parBout.Clear();
            foreach (RailCsr r in RailCsr.Tous) if (r != null && r.isActiveAndEnabled) _rails.Add(r);
            for (int i = 0; i < _rails.Count; i++)
            {
                RailCsr r = _rails[i];
                Mesurer(r);
                long k = Cle(r.cellule);
                if (!_parCellule.ContainsKey(k)) _parCellule[k] = r;
                r.dirPente = -1; r.masque = 0; r.degre = 0; r.composante = -1;
            }
            // sens des pentes : vers le rail du dessus (+2), depuis un rail du dessous (+1), à défaut l'orientation de pose
            for (int pass = 0; pass < 2; pass++)
                foreach (RailCsr r in _rails)
                {
                    if (!r.pente) continue;
                    XYZ s = r.cellule;
                    int av = DirMonde(r.transform.forward), best = av;
                    float bs = -1f;
                    for (int i = 0; i < 4; i++)
                    {
                        float sc = i == av ? 0.5f : 0f;
                        if (_parCellule.ContainsKey(Cle(s.x + DX[i], s.y + 1, s.z + DZ[i]))) sc += 2f;
                        if (RailA(s.x - DX[i], s.y, s.z - DZ[i], false, -1) || RailA(s.x - DX[i], s.y - 1, s.z - DZ[i], true, pass == 0 ? -1 : i)) sc += 1f;
                        if (sc > bs) { bs = sc; best = i; }
                    }
                    r.dirPente = best;
                }
            // bouts
            foreach (RailCsr r in _rails)
            {
                XYZ c = r.cellule;
                if (r.pente)
                {
                    int i = r.dirPente;
                    r.bouts = new[] { 2 * c.x - DX[i], 2 * c.y, 2 * c.z - DZ[i], 2 * c.x + DX[i], 2 * c.y + 2, 2 * c.z + DZ[i] };
                }
                else
                {
                    r.bouts = new int[12];
                    for (int i = 0; i < 4; i++) { r.bouts[3 * i] = 2 * c.x + DX[i]; r.bouts[3 * i + 1] = 2 * c.y; r.bouts[3 * i + 2] = 2 * c.z + DZ[i]; }
                }
                for (int j = 0; j < r.bouts.Length; j += 3)
                {
                    long k = Cle(r.bouts[j], r.bouts[j + 1], r.bouts[j + 2]);
                    List<RailCsr> l;
                    if (!_parBout.TryGetValue(k, out l)) { l = new List<RailCsr>(2); _parBout[k] = l; }
                    l.Add(r);
                }
            }
            // degrés et masques
            foreach (RailCsr r in _rails)
                for (int j = 0, b = 0; j < r.bouts.Length; j += 3, b++)
                {
                    List<RailCsr> l = _parBout[Cle(r.bouts[j], r.bouts[j + 1], r.bouts[j + 2])];
                    if (l.Count >= 2) { r.degre += l.Count - 1; r.masque |= 1 << b; }
                }
            // composantes
            var anciennes = new List<Voie>(Voies);
            Voies.Clear();
            int comp = 0, horsVoie = 0;
            var pile = new Stack<RailCsr>();
            var membres = new List<RailCsr>();
            foreach (RailCsr r0 in _rails)
            {
                if (r0.composante >= 0) continue;
                membres.Clear();
                r0.composante = comp; pile.Push(r0);
                while (pile.Count > 0)
                {
                    RailCsr r = pile.Pop();
                    membres.Add(r);
                    for (int j = 0; j < r.bouts.Length; j += 3)
                        foreach (RailCsr o in _parBout[Cle(r.bouts[j], r.bouts[j + 1], r.bouts[j + 2])])
                            if (o.composante < 0) { o.composante = comp; pile.Push(o); }
                }
                comp++;
                Voie v = Chaine(membres);
                if (v == null) { horsVoie += membres.Count; continue; }
                Voies.Add(v);
            }
            // identifiants et sens repris des anciennes voies identiques
            foreach (Voie v in Voies)
            {
                Voie a = null;
                foreach (Voie o in anciennes) if (o.Signature == v.Signature) { a = o; break; }
                if (a != null)
                {
                    v.Id = a.Id;
                    if (!v.CelluleDebut.Equals(a.CelluleDebut)) v.Inverser();
                }
                else
                {
                    v.Id = _prochainId++;
                    Orienter(v, false);
                    Plugin.Log.LogInfo("[Rails] Voie " + v.Id + " : " + v.Rails.Count + " rails, terminus " + Voie.Txt(v.CelluleDebut) + " – " + Voie.Txt(v.CelluleFin) + " (chargement au premier, déchargement au second).");
                }
            }
            if (horsVoie != _horsVoieJrn)
            {
                if (horsVoie > 0 || _horsVoieJrn > 0)
                    Plugin.Log.LogInfo("[Rails] " + horsVoie + " rail(s) hors de toute voie (rail isolé, croisement, embranchement ou boucle).");
                _horsVoieJrn = horsVoie;
            }
            // maillages (repère local de chaque rail)
            foreach (RailCsr r in _rails)
            {
                Quaternion inv = Quaternion.Inverse(r.transform.rotation);
                if (r.pente) { r.Maille(16 + DirMonde(inv * Dir(r.dirPente))); continue; }
                int ml = 0;
                for (int i = 0; i < 4; i++) if ((r.masque & (1 << i)) != 0) ml |= 1 << DirMonde(inv * Dir(i));
                r.Maille(ml);
            }
            Wagons.ApresReconstruction(anciennes);
        }

        static long Melanger(long x)
        {
            ulong z = (ulong)x + 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return (long)(z ^ (z >> 31));
        }

        // une composante en chaîne → voie (sinon null)
        static Voie Chaine(List<RailCsr> membres)
        {
            if (membres.Count < 2) return null;
            RailCsr debut = null; int terminus = 0;
            foreach (RailCsr r in membres)
            {
                if (r.degre > 2) return null;
                for (int j = 0; j < r.bouts.Length; j += 3)
                    if (_parBout[Cle(r.bouts[j], r.bouts[j + 1], r.bouts[j + 2])].Count > 2) return null;
                if (r.degre == 1) { terminus++; if (debut == null) debut = r; }
                else if (r.degre == 0) return null;
            }
            if (terminus != 2 || debut == null) return null;
            var v = new Voie();
            long sig = membres.Count;
            RailCsr prev = null, cur = debut;
            int entree = -1;   // bout par lequel on entre dans cur
            while (cur != null)
            {
                v.Rails.Add(cur);
                sig += Melanger(Cle(cur.cellule) * 4 + (cur.pente ? 1 + cur.dirPente : 0));
                // bout de sortie
                RailCsr next = null; int sortie = -1, entreeNext = -1;
                for (int j = 0, b = 0; j < cur.bouts.Length; j += 3, b++)
                {
                    if (b == entree || (cur.masque & (1 << b)) == 0) continue;
                    foreach (RailCsr o in _parBout[Cle(cur.bouts[j], cur.bouts[j + 1], cur.bouts[j + 2])])
                        if (o != cur && o != prev) { next = o; sortie = b; }
                    if (next != null) break;
                }
                AjouterCentre(v, cur, entree, sortie);
                if (next == null) break;
                int jx = 3 * sortie;
                v.Points.Add(new Vector3(cur.bouts[jx] * 0.5f, cur.bouts[jx + 1] * 0.5f, cur.bouts[jx + 2] * 0.5f) + cur.decalage);
                for (int j = 0, b = 0; j < next.bouts.Length; j += 3, b++)
                    if (next.bouts[j] == cur.bouts[jx] && next.bouts[j + 1] == cur.bouts[jx + 1] && next.bouts[j + 2] == cur.bouts[jx + 2]) { entreeNext = b; break; }
                prev = cur; cur = next; entree = entreeNext;
                if (v.Rails.Count > membres.Count) return null;   // sécurité
            }
            if (v.Rails.Count != membres.Count) return null;
            v.Signature = sig;
            v.CelluleDebut = v.Rails[0].cellule;
            v.CelluleFin = v.Rails[v.Rails.Count - 1].cellule;
            v.Mesurer();
            return v;
        }

        // centre d'un rail sur la ligne ; dans une courbe, trois points sur l'arc dessiné
        static void AjouterCentre(Voie v, RailCsr r, int entree, int sortie)
        {
            if (r.pente) { v.Points.Add(r.sol + Vector3.up * 0.5f); return; }
            int e = entree, s = sortie;
            if (e >= 0 && s >= 0 && (e >> 1) != (s >> 1))
            {
                Vector3 d1 = Dir(e), d2 = Dir(s), cn = r.sol + (d1 + d2) * 0.5f;
                for (int k = 1; k <= 3; k++)
                {
                    float a = Mathf.PI * 0.5f * k / 4f;
                    v.Points.Add(cn + (-d2 * Mathf.Cos(a) - d1 * Mathf.Sin(a)) * 0.5f);
                }
                return;
            }
            v.Points.Add(r.sol);
        }

        // départ (chargement) = terminus le plus loin d'un stockage ; vrai si le sens a changé
        internal static bool Orienter(Voie v, bool journal)
        {
            float a = Wagons.DistanceStockage(v.Points[0]), b = Wagons.DistanceStockage(v.Points[v.Points.Count - 1]);
            if (a >= b - 0.01f) return false;
            v.Inverser();
            if (journal) Plugin.Log.LogInfo("[Rails] Voie " + v.Id + " : sens inversé, chargement en " + Voie.Txt(v.CelluleDebut) + ", déchargement en " + Voie.Txt(v.CelluleFin) + " (stockage le plus proche).");
            return true;
        }
    }
}

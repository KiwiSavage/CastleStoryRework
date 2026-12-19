// Plan « Champ » (Blueprints.CsrChamp) : copie du plan de bloc de haie (Hedge_Block, à défaut Stone_Brick), créée à
// l'exécution dans la fabrique des plans (même méthode que l'échelle de Logistique : Instantiate, AddAsset<CloneTemplate>,
// identifiant réseau calculé depuis le nom). Le plan ne devient jamais un bloc : quand les bâtisseurs y ont apporté la
// graine (CoutGraine fibres), Blueprint.OnReceivedNewItem est intercepté, la case sous le plan est semée (Pousse.Semer)
// et le plan est détruit.
// Pose : en plus des contrôles du jeu (case libre, appui), la case sous le plan doit être de l'herbe ou de la terre au
// sommet de sa colonne, sans plante, arbre ni rocher, sans bloc au-dessus, pas déjà semée, et le plafond MaxCasesSemees
// (cases semées + plans Champ posés en attente) non atteint.
// Construction instantanée (bac à sable, éditeur : UNetBlueprint._FinishSpawnBlueprint → Blueprint.MorphToObject) :
// MorphToObject est intercepté de la même façon (semis, pas de bloc de haie). Une case refusée rend le plan « Obstrué » (rouge) : à la pose chez le joueur, et chez l'hôte qui relâche le
// plan (UNetBlueprint._PrepareSpawnBlueprint).
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Engine;
using Brix.Engine.Nature;
using Brix.External.Factories;
using Brix.External.Factories.Templates;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Game.Semantique;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;
using CastleStoryRework.AI;

namespace CastleStoryRework.Agriculture
{
    // Marque le plan CsrChamp (copié avec lui par Instantiate et par la réserve d'objets) ; garde le résultat de la
    // vérification de la case pour l'image en cours (Validate et GetCurrentState sont appelés plusieurs fois par image).
    // Le cache retient aussi la case contrôlée et il est remis à zéro quand l'objet sort de la réserve ou y retourne :
    // un plan recyclé ne réutilise jamais le résultat de son ancienne case.
    public class ChampMarqueur : MonoBehaviour
    {
        [NonSerialized] public int Image = -1;
        [NonSerialized] public XYZ CaseControlee;
        [NonSerialized] public bool CaseOk;

        // Plans Champ actifs (posés ou en cours de pose), pour compter ceux en attente dans le plafond
        internal static readonly List<ChampMarqueur> Actifs = new List<ChampMarqueur>();

        void OnEnable() { Image = -1; if (!Actifs.Contains(this)) Actifs.Add(this); }
        void OnDisable() { Image = -1; Actifs.Remove(this); }
    }

    internal static class Champ
    {
        public const string Nom = "CsrChamp";
        internal static Factory.AssetKey BlueprintKey;
        static bool _abandon, _signaleEchec, _signaleCache;
        static float _prochainEssai;
        static int _echecs;
        static Factory _creeDans;

        // ---------- Création du plan ----------

        // Appelé chaque image : réessaie toutes les secondes tant que la fabrique des plans (recréée au chargement
        // d'une partie) ne contient pas le champ.
        internal static void Tick()
        {
            if (_abandon || Time.realtimeSinceStartup < _prochainEssai) return;
            _prochainEssai = Time.realtimeSinceStartup + 1f;
            Factory cur = Fabrique.FindFactory("Blueprints");
            if (cur == null || cur == _creeDans) return;
            try { if (Creer(cur)) { _creeDans = cur; _echecs = 0; } }
            catch (Exception e)
            {
                if (++_echecs >= 5) _abandon = true;
                Plugin.Log.LogError("Agriculture : création du plan impossible (essai " + _echecs + "/5) : " + e);
            }
        }

        static bool Creer(Factory bpFactory)
        {
            foreach (Factory.AssetKey k in bpFactory.AssetKeys)
                if (k.Name == Nom) { BlueprintKey = k; return true; }
            Factory.AssetKey srcKey = new Factory.AssetKey("Blueprints", "Hedge_Block");
            if (!Factory.Exist(srcKey)) srcKey = new Factory.AssetKey("Blueprints", "Stone_Brick");
            if (!Factory.Exist(srcKey))
            {
                if (!_signaleEchec) { _signaleEchec = true; Plugin.Log.LogWarning("Agriculture : plans Hedge_Block et Stone_Brick introuvables (réessai)."); }
                return false;
            }
            GameObject src = Factory.Peek(srcKey);
            if (src == null || src.GetComponent<Blueprint>() == null) return false;

            GameObject bp = UnityEngine.Object.Instantiate(src);
            bp.name = Nom;
            bp.AddComponent<ChampMarqueur>();
            FixerCout(bp, Plugin.CoutGraine.Value);
            Fabrique.Retag(bp, bpFactory.name);
            Factory.AssetKey key = bpFactory.AddAsset<CloneTemplate>(bp);
            Fabrique.EnsurePool(key);
            Fabrique.FixNetworkId(bp, key);
            FactoryRegistrator.RegisterFactory(bpFactory);
            BlueprintKey = key;
            Fabrique.Dump("plan d'origine du champ", src);
            Fabrique.Dump("plan champ", bp);
            Plugin.Log.LogInfo("Agriculture : plan " + Nom + " enregistré (" + key + ", copie de " + srcKey + ").");
            return true;
        }

        // Coût du plan : n fibres (Adjectif.plant, la ressource « fibre » du jeu) et rien d'autre
        static void FixerCout(GameObject bp, int n)
        {
            try
            {
                var rec = bp.GetComponent<Recepteur>();
                if (rec == null || rec.BaseCapacity == null) { Plugin.Log.LogWarning("Agriculture : plan sans réceptacle, coût d'origine gardé."); return; }
                string avant = rec.BaseCapacity.GetPrintableDescription();
                Type adj = AccessTools.TypeByName("Brix.Game.AI.Adjectif");
                object desc = rec.BaseCapacity;
                AccessTools.Method(desc.GetType(), "Clear").Invoke(desc, null);
                Fabrique.DescSet(desc, AccessTools.Field(adj, "plant").GetValue(null), n);
                Plugin.Log.LogInfo("Agriculture : coût du plan : " + avant.Replace("\n", ", ") + " → " + rec.BaseCapacity.GetPrintableDescription().Replace("\n", ", "));
            }
            catch (Exception e) { Plugin.Log.LogWarning("Agriculture : coût du plan : " + (e.InnerException ?? e).Message); }
        }

        internal static void EnregistrerIcone()
        {
            Icones.Enregistrer("champ", () => Icones.Tinted("_Plant", new Color(0.55f, 0.95f, 0.45f, 1f), new Color(0.05f, 0.12f, 0f, 0f), false));
        }

        // ---------- Patchs ----------

        internal static void Init(Harmony h)
        {
            // En premier : sans ce patch, un plan Champ rempli deviendrait un bloc de haie. Échec = aucun plan créé.
            try
            {
                h.Patch(AccessTools.Method(typeof(Blueprint), "OnReceivedNewItem"),
                    prefix: new HarmonyMethod(typeof(Champ).GetMethod("OnReceivedNewItemPrefix")));
                Plugin.Log.LogInfo("Patch OK : Agriculture.OnReceivedNewItem (semis au lieu d'un bloc)");
            }
            catch (Exception e)
            {
                _abandon = true;
                Plugin.Log.LogError("Agriculture : patch OnReceivedNewItem échoué, plan Champ non créé : " + e.Message);
                return;
            }
            try
            {
                h.Patch(AccessTools.Method(typeof(Blueprint), "MorphToObject"),
                    prefix: new HarmonyMethod(typeof(Champ).GetMethod("MorphToObjectPrefix")));
                Plugin.Log.LogInfo("Patch OK : Agriculture.MorphToObject (construction instantanée : semis au lieu d'un bloc)");
            }
            catch (Exception e) { Plugin.Log.LogError("Agriculture : patch MorphToObject échoué (construction instantanée = bloc de haie) : " + e.Message); }

            int n = 0;
            var post = new HarmonyMethod(typeof(Champ).GetMethod("ValidatePostfix"));
            foreach (MethodInfo m in AccessTools.GetDeclaredMethods(typeof(ValidatorComponent)))
            {
                if ((m.Name != "Validate" && m.Name != "GetCurrentState") || m.ReturnType != typeof(ValidationResult)) continue;
                h.Patch(m, postfix: post);
                n++;
            }
            if (n == 0) throw new Exception("ValidatorComponent.Validate introuvable");
            Plugin.Log.LogInfo("Patch OK : Agriculture.Validate (" + n + " méthode(s), case d'herbe ou de terre à ciel ouvert)");

            try
            {
                h.Patch(AccessTools.Method(typeof(ValidatorComponent), "UpdateBlueprintState"),
                    prefix: new HarmonyMethod(typeof(Champ).GetMethod("UpdateBlueprintStatePrefix")));
                Plugin.Log.LogInfo("Patch OK : Agriculture.UpdateBlueprintState (plan rouge sur une case refusée)");
            }
            catch (Exception e) { Plugin.Log.LogError("Agriculture : patch UpdateBlueprintState échoué : " + e.Message); }
        }

        static AccessTools.FieldRef<ValidatorComponent, ValidationResult> _cache;

        public static void ValidatePostfix(ValidatorComponent __instance, ref ValidationResult __result)
        {
            if (__result == ValidationResult.Obstructed) return;
            ChampMarqueur m = __instance.GetComponentInParent<ChampMarqueur>();
            if (m == null || CaseAcceptee(m)) return;
            __result = ValidationResult.Obstructed;
        }

        public static void UpdateBlueprintStatePrefix(ValidatorComponent __instance)
        {
            ChampMarqueur m = __instance.GetComponentInParent<ChampMarqueur>();
            if (m == null || CaseAcceptee(m)) return;
            try
            {
                if (_cache == null) _cache = AccessTools.FieldRefAccess<ValidatorComponent, ValidationResult>("_validateCache");
                _cache(__instance) = ValidationResult.Obstructed;
            }
            catch (Exception e)
            {
                if (!_signaleCache)
                {
                    _signaleCache = true;
                    Plugin.Log.LogWarning("Agriculture : _validateCache inaccessible, un plan refusé peut rester vert : " + e.Message);
                }
            }
        }

        // Résultat gardé pour l'image en cours et la case contrôlée
        static bool CaseAcceptee(ChampMarqueur m)
        {
            Blueprint b = m.GetComponent<Blueprint>();
            if (b == null) return true;     // pas un plan (ne devrait pas arriver) : contrôles du jeu seuls
            int image = Time.frameCount;
            XYZ sol;
            try { sol = Sol(b); }
            catch { return false; }
            if (m.Image == image && m.CaseControlee.Equals(sol)) return m.CaseOk;
            m.Image = image;
            m.CaseControlee = sol;
            m.CaseOk = false;
            try { m.CaseOk = CaseValide(sol, false, m); }
            catch { m.CaseOk = false; }
            return m.CaseOk;
        }

        // Plans Champ posés et pas encore semés (comptés une fois par image), sauf celui qu'on contrôle
        static int _imageEnAttente = -1, _enAttente;
        static int PlansEnAttente(ChampMarqueur sauf)
        {
            int image = Time.frameCount;
            if (_imageEnAttente != image)
            {
                _imageEnAttente = image;
                _enAttente = 0;
                List<ChampMarqueur> l = ChampMarqueur.Actifs;
                for (int i = 0; i < l.Count; i++)
                {
                    ChampMarqueur m = l[i];
                    if (m == null) continue;
                    Blueprint b = m.GetComponent<Blueprint>();
                    if (b != null && !b.Released && (b.State & PlacementFlags.placed) != 0) _enAttente++;
                }
            }
            int n = _enAttente;
            if (sauf != null)
            {
                Blueprint b = sauf.GetComponent<Blueprint>();
                if (b != null && !b.Released && (b.State & PlacementFlags.placed) != 0) n--;
            }
            return n;
        }

        internal static XYZ Sol(Blueprint b)
        {
            XYZ p = b.voxel.position;
            return new XYZ(p.x, p.y - 1, p.z);
        }

        // Case de sol où semer : herbe ou terre, sommet de sa colonne, ciel ouvert, libre (ni plante, ni arbre, ni rocher),
        // pas déjà semée. resemis : la case vient d'être récoltée (déjà retirée de la liste, plafond non compté).
        // plan : le plan contrôlé (exclu du compte des plans en attente).
        internal static bool CaseValide(XYZ sol, bool resemis, ChampMarqueur plan = null)
        {
            try
            {
                if (!resemis && Pousse.EstSemee(sol)) return false;
                if (!resemis && Plugin.MaxCasesSemees.Value > 0
                    && Pousse.Nombre + PlansEnAttente(plan) >= Plugin.MaxCasesSemees.Value) return false;
                if (!EstHerbeOuTerre(Voxel.GetBlockInfo(sol))) return false;
                // terrain plus haut dans la colonne (surplomb, grotte) : refusé
                if (VoxelEngine.GetColumnTop(sol.x, sol.z) - 1 > sol.y) return false;
                // bloc posé au-dessus (toit, pont, mur) : refusé
                for (int dy = 1; dy <= 12; dy++)
                {
                    BlockInfo b = Voxel.GetBlockInfo(new XYZ(sol.x, sol.y + dy, sol.z));
                    if (b != null && b.ID > 0) return false;
                }
                // case libre : ni plante (sauvage ou semée), ni arbre, ni rocher. Une plante sauvage déjà visée par une
                // zone de récolte garderait sa tâche (NatureHarvestGoal) sur la case semée.
                if (NatureRegistry.HasNatureAt(sol) || PlantRegistry.IsPlant(sol)) return false;
                return true;
            }
            catch { return false; }
        }

        // Herbe (2) et terres (6, 7, 9) du jeu, ou tout bloc dont le nom dit « Grass » ou « Dirt » (biomes)
        static bool EstHerbeOuTerre(BlockInfo b)
        {
            if (b == null || b.ID <= 0) return false;
            if (b.ID == 2 || b.ID == 6 || b.ID == 7 || b.ID == 9) return true;
            string nom = b.Key != null ? b.Key.Name : null;
            return nom != null && (nom.IndexOf("Grass", StringComparison.OrdinalIgnoreCase) >= 0 || nom.IndexOf("Dirt", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        // Semis : le plan rempli devient une plante au lieu d'un bloc de haie. Hôte seulement (comme l'original).
        public static bool OnReceivedNewItemPrefix(Blueprint __instance)
        {
            if (__instance.GetComponent<ChampMarqueur>() == null) return true;
            try
            {
                if (!NetworkServer.active || __instance.Released || __instance.recepteur == null || !__instance.recepteur.IsFull()) return false;
                Pousse.Semer(Sol(__instance), __instance);
                __instance.gameObject.SafeNetworkDestroy();
            }
            catch (Exception e) { Plugin.Log.LogError("Agriculture : semis impossible : " + e); }
            return false;   // jamais de bloc de haie à la place du champ
        }

        // Construction instantanée (bac à sable, éditeur) et tout autre appel de MorphToObject sur un plan Champ, côté
        // hôte : semis, plan détruit, aucun objet rendu. Cohabite avec Demolition.MorphToObjectPrefix de l'IA, qui ne
        // traite que les plans de démolition (IsAnti), laissés ici au jeu.
        public static bool MorphToObjectPrefix(Blueprint __instance, ref GameObject __result)
        {
            if (__instance == null || __instance.IsAnti || __instance.GetComponent<ChampMarqueur>() == null) return true;
            __result = null;
            if (!NetworkServer.active) return false;
            try
            {
                if (!__instance.Released)
                {
                    Pousse.Semer(Sol(__instance), __instance);
                    __instance.gameObject.SafeNetworkDestroy();
                }
            }
            catch (Exception e) { Plugin.Log.LogError("Agriculture : semis (construction instantanée) impossible : " + e); }
            return false;
        }
    }
}

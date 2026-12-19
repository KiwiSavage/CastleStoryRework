// 0.1.2 (fiche docs/design/pont-levis-herse.md) : pont-levis et herse, deux structures du menu des portes.
//
// Création à l'exécution (modèle : Echelle) : le plan « Blueprints.HeavyDoor » et la porte lourde qu'il construit
// (ObjetsDynamiques.HeavyDoor, composant Brix.Legacy.Porte) sont clonés en « CsrPontLevis » et « CsrHerse ».
// La porte d'origine garde tout ce qui marche déjà : chemin (IPassThrough : cases obstacle franchissables seulement
// ouverte, en mode manuel), attaque par les ennemis, réseau (SyncVar _doorState et _locked, commande CmdLockDoor des
// invités, état reçu par l'invité qui rejoint). Le plugin ajoute :
//   - pont-levis : 4 cases de tablier devant la porte (volume walkable), retirées de la surface praticable du
//     pathfinding (TestPathfinding.WalkableVolumeVoxels) tant que le pont n'est pas abaissé ;
//   - herse : solidité multipliée (SoliditeHerse), fermeture pour tous (porte verrouillée) ;
//   - pour les deux : apparence générée (cadre, tablier qui pivote, grille qui glisse), roue du clic droit
//     (PassagesRoue), coût propre, aucune ouverture automatique (prefix OnDoorUseRequest / AutomateDoor).
// L'ordre passe par le verrou de la porte (Porte.locked) : chez l'hôte, le prefix de set_locked le confie au composant
// (attente que ses Bricktrons soient descendus, durée de manœuvre) ; chez l'invité, le jeu l'envoie à l'hôte
// (CmdLockDoor). Le message réseau n° 9437 réservé par la fiche n'est donc pas utilisé.
// État non sauvegardé (Porte ne sérialise rien) : pont abaissé et herse levée au chargement (choix 7 de la fiche).
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Engine;
using Brix.External.Factories;
using Brix.External.Factories.Templates;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Game.Components.Volumes;
using Brix.Game.Semantique;
using Brix.Legacy;
using HarmonyLib;
using MoonSharp.Interpreter;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Logistique
{
    // Forme de la porte d'origine dans son volume (coordonnées locales des cases), commune à tous les objets d'un type.
    internal class GeoPassage
    {
        public bool ProfondeurZ;          // axe de profondeur (étendue 1) : z, sinon x
        public int W0, W1, Y0, Y1, D0, D1; // cases de la porte : largeur W0..W1, hauteur Y0..Y1, profondeur D0..D1

        // point local à partir de (largeur, hauteur, profondeur)
        public Vector3 P(float w, float y, float d) { return ProfondeurZ ? new Vector3(w, y, d) : new Vector3(d, y, w); }
        public XYZ C(int w, int y, int d) { return ProfondeurZ ? new XYZ(w, y, d) : new XYZ(d, y, w); }
        public Vector3 DirProfondeur { get { return ProfondeurZ ? Vector3.forward : Vector3.right; } }
        public override string ToString()
        {
            return "profondeur " + (ProfondeurZ ? "z" : "x") + ", largeur " + W0 + ".." + W1 + ", hauteur " + Y0 + ".." + Y1 + ", profondeur " + D0 + ".." + D1;
        }
    }

    public static class Passages
    {
        public const string NomPont = "CsrPontLevis", NomHerse = "CsrHerse";
        public const int LongueurTablier = 4;
        internal static Factory.AssetKey PlanPont, ResultatPont, PlanHerse, ResultatHerse;
        internal static GeoPassage GeoPont, GeoHerse;
        internal static bool Actif = true;            // réglage Activer, relu toutes les 2 s
        static bool _fini, _diag;
        static float _prochain, _prochainReglage;
        static int _echecs;
        static Factory _creeDans;
        static FieldInfo _manuel;

        // ================================================================ patchs
        internal static void Init(Harmony h)
        {
            _manuel = AccessTools.Field(typeof(Porte), "_manuelMode");
            if (_manuel == null) Plugin.Log.LogWarning("[Passages] Porte._manuelMode introuvable : les passages pourraient laisser passer les alliés fermés.");
            int ok = 0;
            ok += Patch(h, AccessTools.PropertySetter(typeof(Porte), "locked"), "VerrouPrefix", null, "Porte.locked (ordre confié au passage)");
            ok += Patch(h, AccessTools.Method(typeof(Porte), "OnDoorUseRequest"), "SansAutoPrefix", null, "Porte.OnDoorUseRequest (pas d'ouverture au passage)");
            ok += Patch(h, AccessTools.Method(typeof(Porte), "AutomateDoor"), "SansAutoPrefix", null, "Porte.AutomateDoor (pas de mode automatique)");
            ok += Patch(h, AccessTools.Method(typeof(Blueprint), "OnRequested"), null, "PlanDemandePostfix", "Blueprint.OnRequested (coût des chantiers)");
            try
            {
                Type lc = AccessTools.TypeByName("Brix.Lua.LuaCrafting");
                MethodInfo reg = lc == null ? null : AccessTools.Method(lc, "Register");
                if (reg == null) throw new Exception("LuaCrafting.Register introuvable");
                h.Patch(reg, postfix: new HarmonyMethod(typeof(Passages).GetMethod("LuaPostfix")) { priority = Priority.Low });
                ok++;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Passages] globale Lua CsrPassagesInactifs : " + e.Message + " (le menu montrera les passages même désactivés)."); }
            PassagesRoue.Init(h);
            Plugin.Log.LogInfo((ok == 5 ? "Patch OK : " : "Patch partiel (" + ok + "/5) : ") + "Pont-levis et herse (plans, roue, chemin)" + (Plugin.PassagesActiver.Value ? "" : " ; réglage Activer = false : absents du menu, objets existants laissés ouverts"));
        }

        static int Patch(Harmony h, MethodBase m, string prefix, string postfix, string quoi)
        {
            try
            {
                if (m == null) throw new Exception("méthode introuvable");
                h.Patch(m, prefix: prefix == null ? null : new HarmonyMethod(typeof(Passages).GetMethod(prefix)),
                    postfix: postfix == null ? null : new HarmonyMethod(typeof(Passages).GetMethod(postfix)));
                return 1;
            }
            catch (Exception e) { Plugin.Log.LogError("[Passages] patch " + quoi + " échoué : " + e.Message); return 0; }
        }

        // Ordre de la roue (ou du jeu) sur un passage, chez l'hôte : confié au composant. Chez l'invité, le jeu envoie
        // CmdLockDoor à l'hôte, qui repasse ici.
        public static bool VerrouPrefix(Porte __instance, bool value)
        {
            try
            {
                if (__instance == null || !__instance.isServer) return true;
                PassageCsr p = __instance.GetComponent<PassageCsr>();
                if (p == null) return true;
                p.Ordre(value);
                return false;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Passages] ordre : " + e.Message); return true; }
        }

        // ouverture au passage d'un allié et retour au mode automatique : jamais pour un passage
        public static bool SansAutoPrefix(Porte __instance)
        {
            return __instance == null || __instance.GetComponent<PassageCsr>() == null;
        }

        internal static void Manuel(Porte p)
        {
            try { if (_manuel != null) _manuel.SetValue(p, true); } catch { }
        }

        // Activer = false : globale lue par la ligne ajoutée à Meta_Structure.lua (entrées du menu absentes)
        public static void LuaPostfix(object[] __args)
        {
            try
            {
                Script script = __args != null && __args.Length > 0 ? __args[0] as Script : null;
                if (script == null) return;
                script.Globals.Set("CsrPassagesInactifs", Plugin.PassagesActiver.Value ? DynValue.False : DynValue.True);
            }
            catch { }
        }

        // ================================================================ création (Tick du plugin)
        internal static void Tick()
        {
            float now = Time.realtimeSinceStartup;
            if (now >= _prochainReglage)
            {
                _prochainReglage = now + 2f;
                Actif = Plugin.PassagesActiver.Value;
            }
            PassagesRoue.Tick();
            if (_fini || now < _prochain) return;
            _prochain = now + 1f;
            Factory cur = Fabrique.FindFactory("Blueprints");
            if (cur == null || cur == _creeDans) return;
            try
            {
                if (Creer(true) && Creer(false)) { _creeDans = cur; _echecs = 0; }
            }
            catch (Exception e)
            {
                if (++_echecs >= 5) _fini = true;
                Plugin.Log.LogError("[Passages] création impossible (essai " + _echecs + "/5) : " + e);
            }
        }

        static bool Creer(bool pont)
        {
            string nom = pont ? NomPont : NomHerse;
            Factory bpFactory = Fabrique.FindFactory("Blueprints");
            if (bpFactory == null) return false;
            var srcBpKey = new Factory.AssetKey("Blueprints", "HeavyDoor");
            if (!Factory.Exist(srcBpKey)) return false;
            foreach (Factory.AssetKey k in bpFactory.AssetKeys) if (k.Name == nom) return true;

            if (!_diag)
            {
                _diag = true;
                bool db = false;
                try { db = Factory.Exist(new Factory.AssetKey("ObjetsDynamiques", "DrawBridge")); } catch { }
                Plugin.Log.LogInfo("[Passages] DrawBridge prefab : " + (db ? "présent" : "absent") + " (non utilisé : le pont-levis est une copie de la porte lourde).");
            }

            GameObject srcBp = Factory.Peek(srcBpKey);
            Blueprint srcBlueprint = srcBp.GetComponent<Blueprint>();
            if (srcBlueprint == null || Factory.AssetKey.IsNullOrEmpty(srcBlueprint.BlueprintResult)) throw new Exception("plan HeavyDoor sans résultat");
            Factory.AssetKey srcResultKey = srcBlueprint.BlueprintResult;
            Factory resultFactory = Fabrique.FindFactory(srcResultKey.Factory);
            if (resultFactory == null || !Factory.Exist(srcResultKey)) return false;
            GameObject srcResult = Factory.Peek(srcResultKey);
            if (srcResult == null) return false;
            if (srcResult.GetComponent<Porte>() == null) throw new Exception("la porte lourde " + srcResultKey + " n'a pas de composant Porte");

            // 1. la structure (déjà présente si seule la fabrique des plans a été recréée)
            var existing = new Factory.AssetKey(srcResultKey.Factory, nom);
            Factory.AssetKey resultKey;
            if (Factory.Exist(existing)) resultKey = existing;
            else
            {
                GameObject result = UnityEngine.Object.Instantiate(srcResult);
                result.name = nom;
                GeoPassage geo = Geometrie(result);
                if (geo == null) throw new Exception("forme de la porte lourde non reconnue (aucune case obstacle)");
                if (pont) GeoPont = geo; else GeoHerse = geo;
                Plugin.Log.LogInfo("[Passages] " + nom + " : porte d'origine " + geo + ".");
                if (pont) AjouterTablier(result, geo, false);
                else Solidite(result);
                PassageVisuel.Habiller(result, geo, pont);
                if (pont) result.AddComponent<PontLevisCsr>(); else result.AddComponent<HerseCsr>();
                PassagesRoue.Etiqueter(result);
                Fabrique.Retag(result, resultFactory.name);
                resultKey = resultFactory.AddAsset<CloneTemplate>(result);
                Fabrique.EnsurePool(resultKey);
                Fabrique.FixNetworkId(result, resultKey);
                FactoryRegistrator.RegisterFactory(resultFactory);
                Fabrique.Dump("structure " + nom, result);
            }
            if (pont && GeoPont == null) GeoPont = Geometrie(Factory.Peek(resultKey));
            if (!pont && GeoHerse == null) GeoHerse = Geometrie(Factory.Peek(resultKey));

            // 2. le plan
            GameObject bp = UnityEngine.Object.Instantiate(srcBp);
            bp.name = nom;
            Blueprint b = bp.GetComponent<Blueprint>();
            b.BlueprintResult = resultKey;
            if (pont && GeoPont != null)
            {
                GeoPassage gp = Geometrie(bp);
                if (gp != null) AjouterTablier(bp, gp, true);
            }
            Recepteur rec = bp.GetComponent<Recepteur>();
            if (rec != null && rec.BaseCapacity != null)
            {
                string avant = rec.BaseCapacity.GetPrintableDescription().Replace("\n", ", ");
                Cout(rec, pont);
                Plugin.Log.LogInfo("[Passages] " + nom + " : coût " + avant + " → " + rec.BaseCapacity.GetPrintableDescription().Replace("\n", ", "));
            }
            Fabrique.Retag(bp, bpFactory.name);
            Factory.AssetKey bpKey = bpFactory.AddAsset<CloneTemplate>(bp);
            Fabrique.EnsurePool(bpKey);
            Fabrique.FixNetworkId(bp, bpKey);
            if (pont) { PlanPont = bpKey; ResultatPont = resultKey; } else { PlanHerse = bpKey; ResultatHerse = resultKey; }
            FactoryRegistrator.RegisterFactory(bpFactory);
            if (pont) { Fabrique.Dump("plan d'origine", srcBp); Fabrique.Dump("plan " + nom, bp); }
            Plugin.Log.LogInfo("[Passages] structure créée : plan " + bpKey + " → " + resultKey + " (copie de " + srcResultKey + ").");
            return true;
        }

        // cases obstacle de la porte (coordonnées locales du volume) → forme
        static VolumeDataComponent Volume(GameObject go)
        {
            foreach (VolumeDataComponent v in go.GetComponentsInChildren<VolumeDataComponent>(true))
                foreach (KeyValuePair<XYZ, long> kv in v.IndexedVolumetricProperties)
                    if ((kv.Value & (long)VPropertyMask.obstacle) != 0) return v;
            return null;
        }

        internal static GeoPassage Geometrie(GameObject go)
        {
            VolumeDataComponent v = go == null ? null : Volume(go);
            if (v == null) return null;
            int x0 = int.MaxValue, x1 = int.MinValue, y0 = int.MaxValue, y1 = int.MinValue, z0 = int.MaxValue, z1 = int.MinValue;
            foreach (KeyValuePair<XYZ, long> kv in v.IndexedVolumetricProperties)
            {
                if ((kv.Value & (long)VPropertyMask.obstacle) == 0) continue;
                XYZ c = kv.Key;
                x0 = Math.Min(x0, c.x); x1 = Math.Max(x1, c.x);
                y0 = Math.Min(y0, c.y); y1 = Math.Max(y1, c.y);
                z0 = Math.Min(z0, c.z); z1 = Math.Max(z1, c.z);
            }
            var g = new GeoPassage { Y0 = y0, Y1 = y1 };
            g.ProfondeurZ = (z1 - z0) <= (x1 - x0);
            if (g.ProfondeurZ) { g.W0 = x0; g.W1 = x1; g.D0 = z0; g.D1 = z1; }
            else { g.W0 = z0; g.W1 = z1; g.D0 = x0; g.D1 = x1; }
            return g;
        }

        // Tablier : 4 cases devant la porte (côté +profondeur), au niveau du bas de la porte, sur toute sa largeur.
        // Structure : masque de la case du bas de la porte, sans obstacle ni besoin d'appui, avec walkable (on y marche,
        // hauteur de marche de Porte.GetWalkHeight = bas de la case). Plan : occupy seulement (place libre exigée).
        static void AjouterTablier(GameObject go, GeoPassage g, bool plan)
        {
            VolumeDataComponent v = Volume(go);
            if (v == null) return;
            const long retirer = (long)(VPropertyMask.obstacle | VPropertyMask.mainSupportReq | VPropertyMask.auxiliarySupportReq | VPropertyMask.access | VPropertyMask.breakableAccess | VPropertyMask.walkable);
            int n = 0;
            for (int w = g.W0; w <= g.W1; w++)
            {
                long bas;
                v.IndexedVolumetricProperties.TryGetValue(g.C(w, g.Y0, g.D1), out bas);
                long m = (bas & ~retirer) | (long)VPropertyMask.occupy;
                if (!plan) m |= (long)VPropertyMask.walkable;
                for (int d = 1; d <= LongueurTablier; d++)
                {
                    XYZ c = g.C(w, g.Y0, g.D1 + d);
                    if (v.IndexedVolumetricProperties.ContainsKey(c)) continue;
                    v.AddVPropertiesAt(c, (VPropertyMask)m);
                    n++;
                }
            }
            Plugin.Log.LogInfo("[Passages] pont-levis " + (plan ? "(plan)" : "(structure)") + " : " + n + " case(s) de tablier ajoutée(s) au volume.");
        }

        static FieldInfo _maxHp;
        static void Solidite(GameObject go)
        {
            try
            {
                if (_maxHp == null) _maxHp = AccessTools.Field(typeof(Brix.Game.AI.Damage.DamageReceiver), "_maxHP");
                if (_maxHp == null) { Plugin.Log.LogWarning("[Passages] DamageReceiver._maxHP introuvable : herse aussi solide que la porte lourde."); return; }
                float k = Mathf.Clamp(Plugin.SoliditeHerse.Value, 50, 300) / 100f;
                var sb = new System.Text.StringBuilder();
                foreach (Brix.Game.AI.Damage.DamageReceiver dr in go.GetComponentsInChildren<Brix.Game.AI.Damage.DamageReceiver>(true))
                {
                    float avant = (float)_maxHp.GetValue(dr);
                    _maxHp.SetValue(dr, avant * k);
                    sb.Append(avant.ToString("0.#")).Append(" → ").Append((avant * k).ToString("0.#")).Append(' ');
                }
                Plugin.Log.LogInfo("[Passages] herse : points de vie " + (sb.Length == 0 ? "(aucun DamageReceiver)" : sb.ToString()) + "(" + Plugin.SoliditeHerse.Value + " %).");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Passages] solidité de la herse : " + e.Message); }
        }

        // ================================================================ coût (modèle : Brouette.CoutPlanBrouette)
        static object _adjPlanche, _adjFer; static MethodInfo _clear; static FieldInfo _melange;
        static PropertyInfo _dico, _pre; static bool _dicoCherche, _preCherche;

        static void Cout(Recepteur rec, bool pont)
        {
            if (_adjPlanche == null)
            {
                Type adj = AccessTools.TypeByName("Brix.Game.AI.Adjectif");
                _adjPlanche = AccessTools.Field(adj, "plankBlock").GetValue(null);
                _adjFer = AccessTools.Field(adj, "iron").GetValue(null);
                _melange = AccessTools.Field(typeof(Recepteur), "_acceptMultipleResouceType");
            }
            object desc = rec.BaseCapacity;
            if (_clear == null) _clear = AccessTools.Method(desc.GetType(), "Clear");
            _clear.Invoke(desc, null);
            Fabrique.DescSet(desc, _adjPlanche, pont ? 12 : 4);
            Fabrique.DescSet(desc, _adjFer, pont ? 4 : 8);
            if (_melange != null) _melange.SetValue(rec, true);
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

        // chaque chantier posé reçoit le coût (le modèle seul peut être recopié avec le coût de la porte lourde)
        public static void PlanDemandePostfix(Blueprint __instance)
        {
            try
            {
                if (__instance == null || ResultatPont == null) return;
                Factory.AssetKey r = __instance.BlueprintResult;
                bool pont = ResultatPont.Equals(r);
                if (!pont && (ResultatHerse == null || !ResultatHerse.Equals(r))) return;
                Recepteur rec = __instance.GetComponent<Recepteur>();
                if (rec == null || rec.BaseCapacity == null) return;
                Cout(rec, pont);
                rec.ResetDescriptions();
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Passages] coût du chantier : " + (e.InnerException ?? e).Message); }
        }
    }
}

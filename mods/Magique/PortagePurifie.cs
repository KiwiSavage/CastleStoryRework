// Cristal purifié porté en main (anciennement Portage.PureHeld du plugin IA, v0.38.18).
using System;
using Brix.External.Factories;
using Brix.External.Factories.Templates;
using HarmonyLib;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Magique
{
    public static class PortagePurifie
    {
        // v0.38.18 : le cristal purifié est porté en main comme un lingot (copie de HeldIron1/2/3 dont les lingots sont
        // remplacés par le cristal fabriqué dans la fournaise magique), au lieu d'un sac.
        static bool _pureTried; static int _pureFails;
        static float _next;

        // essai toutes les secondes, jusqu'à ce que le produit de la fournaise magique existe (600 essais au plus, comptés
        // seulement quand la fabrique RawResources existe : le temps passé dans les menus ne compte pas)
        internal static void Tick()
        {
            if (_pureTried || Time.realtimeSinceStartup < _next) return;
            _next = Time.realtimeSinceStartup + 1f;
            PureHeld();
        }

        static void PureHeld()
        {
            try
            {
                Factory.AssetKey prod = FournaiseMagique.ProductKey;
                if (!Factory.Exist(prod)) { if (Fabrique.FindFactory("RawResources") != null && ++_pureFails > 600) _pureTried = true; return; }
                _pureTried = true;
                Type acc = AccessTools.TypeByName("Brix.External.Factories.Accessories");
                object pur = AccessTools.Field(AccessTools.TypeByName("Brix.Game.AI.Adjectif"), "purifiedBlueCrystal")?.GetValue(null);
                if (acc == null || pur == null) return;
                GameObject prodGo = Factory.Peek(prod);
                MeshFilter pmf = prodGo.GetComponentInChildren<MeshFilter>(true);
                MeshRenderer pmr = prodGo.GetComponentInChildren<MeshRenderer>(true);
                if (pmf == null || pmf.sharedMesh == null || pmr == null) { Plugin.Log.LogWarning("[Portage] cristal purifié sans maillage."); return; }
                Mesh crystal = pmf.sharedMesh; Material[] mats = pmr.sharedMaterials;
                var keys = new Factory.AssetKey[3];
                for (int i = 1; i <= 3; i++)
                {
                    var src = AccessTools.Field(acc, "HeldIron" + i)?.GetValue(null) as Factory.AssetKey;
                    if (src == null || !Factory.Exist(src)) return;
                    Factory f = Fabrique.FindFactory(src.Factory);
                    if (f == null) return;
                    var k = new Factory.AssetKey(src.Factory, "HeldCsrPurifie" + i);
                    if (!Factory.Exist(k))
                    {
                        GameObject go = UnityEngine.Object.Instantiate(Factory.Peek(src));
                        go.name = k.Name;
                        int n = 0;
                        foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
                        {
                            if (mf.sharedMesh == null) continue;
                            Vector3 o = mf.sharedMesh.bounds.size, c = crystal.bounds.size;
                            float oldMax = Mathf.Max(o.x, Mathf.Max(o.y, o.z)), newMax = Mathf.Max(c.x, Mathf.Max(c.y, c.z));
                            Vector3 centre = mf.sharedMesh.bounds.center, sOld = mf.transform.localScale;
                            float f2 = newMax > 0.0001f ? oldMax / newMax * 0.9f : 1f;
                            Vector3 sNew = sOld * f2;
                            mf.sharedMesh = crystal;
                            mf.transform.localScale = sNew;
                            // le cristal prend la place du lingot (même centre)
                            mf.transform.localPosition += mf.transform.localRotation * (Vector3.Scale(sOld, centre) - Vector3.Scale(sNew, crystal.bounds.center));
                            Renderer r = mf.GetComponent<Renderer>();
                            if (r != null) r.sharedMaterials = mats;
                            n++;
                        }
                        Fabrique.Retag(go, f.name);
                        k = f.AddAsset<CloneTemplate>(go);
                        Fabrique.EnsurePool(k);
                        if (go.GetComponent<UnityEngine.Networking.NetworkIdentity>() != null) Fabrique.FixNetworkId(go, k);
                        FactoryRegistrator.RegisterFactory(f);
                        Plugin.Log.LogInfo("[Portage] objet tenu « " + k.Name + " » : " + n + " lingot(s) remplacé(s) par le cristal purifié.");
                    }
                    keys[i - 1] = k;
                }
                Portage.AjouterObjetTenu(pur, keys);
            }
            catch (Exception e) { _pureTried = true; Plugin.Log.LogError("[Portage] cristal purifié en main : " + e); }
        }
    }
}

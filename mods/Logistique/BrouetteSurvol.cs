// Logistique 0.1.2 (retour du 18/12 : « quand une brouette contient plusieurs ressources, l'info au survol n'en
// affiche qu'une ») : contenu complet au survol des brouettes et des wagons, une ligne par sorte d'objet.
//
// Le survol d'un contenant est l'affichage au-dessus de l'objet (RecepteurOverheadDisplayDriver → ItemCounts), nourri
// par InventoryTracker : à chaque changement, le jeu ne transmet que les écarts (une ressource apparue, changée ou
// tombée à 0), regroupés par adjectif « UIRelevant », et ItemCounts ajoute ou retire une ligne. Ce chemin n'a été
// éprouvé que sur des palettes, qui n'ont qu'une sorte de ressource à la fois. Avec un contenu mélangé, deux défauts
// d'ItemCounts sont lisibles dans le code (aucun n'est vérifié en jeu) :
//  - quand une ligne tombe à 0, SetOrAddResource compare le nombre de lignes au nombre de lignes retirées dans l'image
//    (diviseurs compris, retrait immédiat ou différé selon l'objet) et peut cacher tout le panneau ;
//  - le retrait de la dernière ligne garde son diviseur, et les ajouts suivants sont différés d'une image (Neo.Relais).
// Pour les brouettes et les wagons seulement, chaque changement signalé reconstruit ici la liste entière à partir
// du contenu réel du récepteur, une ligne par sorte d'objet (clé d'asset), avec le nom et l'icône de la ressource
// du jeu : d'abord les retraits, puis les ajouts (qui remettent le panneau visible). Les palettes et les autres
// stockages gardent le chemin du jeu.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.External.Factories;
using Brix.Game.AI;
using Brix.Game.Semantique;
using Brix.NewUI.OverheadDisplay;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Logistique
{
    internal static class BrouetteSurvol
    {
        // noms des lignes posées par nous, par panneau (instance d'ItemCounts) : pour retirer celles qui n'ont plus lieu d'être
        static readonly Dictionary<int, List<string>> _affiches = new Dictionary<int, List<string>>();
        // tampons réutilisés (appelé seulement quand le contenu change)
        static readonly Dictionary<Factory.AssetKey, int> _parCle = new Dictionary<Factory.AssetKey, int>();
        static readonly Dictionary<Factory.AssetKey, Adjectif> _adjCle = new Dictionary<Factory.AssetKey, Adjectif>();
        static readonly List<Factory.AssetKey> _cles = new List<Factory.AssetKey>();
        static readonly Dictionary<string, int> _qte = new Dictionary<string, int>();
        static readonly Dictionary<string, Sprite> _icone = new Dictionary<string, Sprite>();
        static readonly List<string> _ordre = new List<string>();
        static bool _erreur, _premier;

        internal static void Init(Harmony h)
        {
            try
            {
                MethodInfo m = AccessTools.Method(typeof(RecepteurOverheadDisplayDriver), "OnInventoryChanged");
                if (m == null) { Plugin.Log.LogWarning("[Brouette] survol : RecepteurOverheadDisplayDriver.OnInventoryChanged introuvable, affichage du jeu gardé."); return; }
                h.Patch(m, prefix: new HarmonyMethod(typeof(BrouetteSurvol).GetMethod("ChangementPrefix")));
                Plugin.Log.LogInfo("Patch OK : RecepteurOverheadDisplayDriver.OnInventoryChanged (survol des brouettes et wagons : tout le contenu, une ligne par sorte)");
            }
            catch (Exception e) { Plugin.Log.LogError("[Brouette] survol : patch échoué : " + e.Message); }
        }

        // vrai = chemin du jeu (palettes, stockages ordinaires, ou échec de la reconstruction avant toute modification)
        public static bool ChangementPrefix(RecepteurOverheadDisplayDriver __instance)
        {
            try
            {
                if (__instance == null) return true;
                #if CSR_ESSAI
                if (__instance.GetComponent<BrouetteObjet>() == null && __instance.GetComponent<WagonCsr>() == null) return true;
#else
                if (__instance.GetComponent<BrouetteObjet>() == null) return true;
#endif
                return !Reconstruire(__instance);
            }
            catch (Exception e)
            {
                if (!_erreur) { _erreur = true; Plugin.Log.LogWarning("[Brouette] survol : reconstruction du contenu : " + e.Message); }
                return true;
            }
        }

        static bool Reconstruire(RecepteurOverheadDisplayDriver d)
        {
            OverheadDisplay od = d.overheadDisplay;
            Recepteur rec = d.GetComponent<Recepteur>();
            if (od == null || rec == null || od.ItemCounts == null || !od.ItemCounts.IsSpawned) return false;
            ItemCounts ic = od.ItemCounts.Get;
            if (ic == null) return false;

            // contenu réel, par sorte d'objet
            _parCle.Clear(); _adjCle.Clear(); _cles.Clear();
            foreach (IDescriptor item in rec.StoredItems)
            {
                if (item == null || Factory.AssetKey.IsNullOrEmpty(item.AssetKey) || item.Description == null) continue;
                Factory.AssetKey k = item.AssetKey;
                int n;
                if (_parCle.TryGetValue(k, out n)) { _parCle[k] = n + 1; continue; }
                Adjectif adj = null;
                foreach (Adjectif a in item.Description.GetUIRelevant()) { adj = a; break; }
                if (adj == null) continue;   // comme le jeu : rien à montrer pour un objet sans ressource « UIRelevant »
                _parCle[k] = 1; _adjCle[k] = adj; _cles.Add(k);
            }
            _qte.Clear(); _icone.Clear(); _ordre.Clear();
            for (int i = 0; i < _cles.Count; i++)
            {
                Factory.AssetKey k = _cles[i];
                AdjectiveInfo info = _adjCle[k].GetKey().GetInfo();
                string nom = info.descriptiveName;
                if (string.IsNullOrEmpty(nom)) nom = k.Name;
                if (_qte.ContainsKey(nom)) nom = nom + " (" + k.Name + ")";   // deux sortes d'objets sous le même nom de ressource
                _qte[nom] = _parCle[k]; _icone[nom] = info.icon; _ordre.Add(nom);
            }

            int id = ic.GetInstanceID();
            List<string> avant;
            if (!_affiches.TryGetValue(id, out avant))
            {
                if (_affiches.Count > 256) _affiches.Clear();   // panneaux du pool réutilisés : la liste ne grossit pas sans fin
                avant = new List<string>();
                _affiches[id] = avant;
            }
            // retraits d'abord (le jeu peut cacher le panneau), puis ajouts (qui le remettent visible)
            for (int i = 0; i < avant.Count; i++) if (!_qte.ContainsKey(avant[i])) ic.SetOrAddResource(null, 0, avant[i]);
            for (int i = 0; i < _ordre.Count; i++) ic.SetOrAddResource(_icone[_ordre[i]], _qte[_ordre[i]], _ordre[i]);
            avant.Clear(); avant.AddRange(_ordre);
            od.ShowOrHide();
            if (!_premier && _ordre.Count > 1)
            {
                _premier = true;
                Plugin.Log.LogInfo("[Brouette] survol : contenu mélangé affiché en entier (" + _ordre.Count + " lignes : " + string.Join(", ", _ordre.ToArray()) + ").");
            }
            return true;
        }
    }
}

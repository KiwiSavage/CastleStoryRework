// Icône du cristal bleu dans le survol des palettes (retour en jeu du 18/12 : la palette de cristaux bleus s'affiche
// sans icône au survol).
//
// Le survol d'un contenant (RecepteurOverheadDisplayDriver.OnInventoryChanged, nourri par InventoryTracker) prend
// l'icône par AdjectiveInfo.icon, c'est-à-dire « _icon.Get32 » : un accesseur d'une ligne que le JIT de Mono recopie
// dans l'appelant. Le postfix de Cristaux sur cet accesseur n'y passe donc pas forcément, et la clé d'icône laissée par
// le studio pour le cristal bleu (vide ou absente de la base d'icônes) donne l'icône « Missing », transparente.
// Hypothèse non vérifiée en jeu ; deux corrections indépendantes :
//   1. données : la clé d'icône (_icon / _storedIcon) des fiches du cristal bleu est réécrite vers celles du jeu
//      (_Raw_Blue_Crystal / _Stockpiled_Raw_Blue_Crystal) : tous les lecteurs, inlinés ou non, la voient ;
//   2. survol : préfixe sur OnInventoryChanged. Un contenant qui contient du cristal (hors brouettes et wagons, repris
//      par Logistique) est réaffiché en entier depuis son contenu réel, une ligne par sorte : cristal bleu et cristal
//      purifié (reconnu par Description.Value(Adjectif.purifiedBlueCrystal)) ont chacun leur nom, leur quantité et
//      leur icône (le purifié n'a pas de clé dans la base d'icônes : icône du plugin).
// Rien n'est alloué en régime établi : la table nom → icône est faite une fois, quand les fiches sont enregistrées.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.External.Factories;
using Brix.Game.AI;
using Brix.Game.Semantique;
using Brix.NewUI.OverheadDisplay;
using Brix.UI.Icons;
using HarmonyLib;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Magique
{
    internal static class CristauxSurvol
    {
        static readonly string[] CodesBleus = { "BlueCrystal", "RawBlueCrystal", "BlueCrystalChunck" };
        static readonly Dictionary<string, Sprite> _parNom = new Dictionary<string, Sprite>();
        static FieldInfo _allInfos;
        static bool _pret, _averti, _premier;   // _premier : première reconstruction notée au journal
        // relecture finale : fiches pas encore chargées, la réflexion n'est relancée qu'au plus toutes les 5 s, ou dès
        // le chargement d'un niveau (au lieu de chaque survol)
        static float _prochainEssai;
        // fiches marquées « à montrer » : les stockages déjà posés sont recomptés une fois, à l'image suivante
        static bool _recompter;
        // reconstruction du panneau : adjectif et nom/icône des deux cristaux, tampons réutilisés
        static Adjectif _adjPur;
        static string _nomBleu, _nomPur;
        static Sprite _icoBleu, _icoPur;
        static readonly List<AdjectiveInfo> _infosBleues = new List<AdjectiveInfo>();
        static readonly Dictionary<int, List<string>> _affiches = new Dictionary<int, List<string>>();
        static readonly Dictionary<string, int> _qte = new Dictionary<string, int>();
        static readonly Dictionary<string, Sprite> _icone = new Dictionary<string, Sprite>();
        static readonly List<string> _ordre = new List<string>();

        internal static void Init(Harmony h)
        {
            try
            {
                _allInfos = AccessTools.Field(typeof(AdjectiveInfo), "_allInfos");
                h.Patch(AccessTools.Method(typeof(RecepteurOverheadDisplayDriver), "OnInventoryChanged"),
                    prefix: new HarmonyMethod(typeof(CristauxSurvol).GetMethod("ChangementPrefix")));
                Plugin.Log.LogInfo("Patch OK : RecepteurOverheadDisplayDriver.OnInventoryChanged (survol des contenants à cristaux : une ligne par sorte, icônes du cristal bleu et purifié)");
                UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { _prochainEssai = 0f; };
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Cristaux] survol : " + e.Message); }
        }

        // Appelé à chaque image par le plugin : prépare les fiches sans attendre un survol, puis recompte une fois les
        // stockages déjà posés (InventoryTracker.Refresh), pour que leurs cristaux apparaissent sans changement de contenu.
        internal static void Tick()
        {
            try
            {
                if (!_pret && Time.realtimeSinceStartup >= _prochainEssai) Preparer();
                if (!_recompter) return;
                _recompter = false;
                int n = 0;
                foreach (Brix.Game.Components.InventoryTracker t in UnityEngine.Object.FindObjectsOfType<Brix.Game.Components.InventoryTracker>())
                {
                    if (t == null) continue;
                    try { t.Refresh(false); n++; } catch { }
                }
                Plugin.Log.LogInfo("[Cristaux] survol : " + n + " stockage(s) recompté(s) pour afficher leurs cristaux.");
            }
            catch (Exception e)
            {
                if (!_averti) { _averti = true; Plugin.Log.LogWarning("[Cristaux] survol : " + e.Message); }
            }
        }

        // Vrai = chemin du jeu. Un contenant (hors brouettes et wagons, repris par Logistique) qui contient du cristal bleu ou
        // purifié est réaffiché ici en entier à partir de son contenu réel : le jeu ne transmet que des écarts, groupés par
        // nom de ressource, et la correspondance par nom de la 0.2.0 n'a jamais pris (retour du 18/12 : « je ne vois
        // toujours pas la bonne infobulle au survol d'une palette qui contient cristal bleu et bleu raffiné » ; aucune
        // ligne « premier remplacement » au journal).
        public static bool ChangementPrefix(RecepteurOverheadDisplayDriver __instance, string name, ref Sprite icon)
        {
            try
            {
                if (!_pret && Time.realtimeSinceStartup >= _prochainEssai) Preparer();
                if (!_pret || __instance == null || !Plugin.BlueCrystals.Value) return true;
                if (Fabrique.AParentAvecComposant(__instance, Fabrique.TypeEntrePlugins("CastleStoryRework.Logistique.BrouetteObjet"))
                    || Fabrique.AParentAvecComposant(__instance, Fabrique.TypeEntrePlugins("CastleStoryRework.Logistique.WagonCsr"))) return true;
                // repli : l'ancien remplacement d'icône par le nom, si la ligne transmise en est une
                Sprite s;
                if (name != null && _parNom.TryGetValue(name, out s) && s != null) icon = s;
                return !Reconstruire(__instance, name, icon);
            }
            catch (Exception e)
            {
                if (!_averti) { _averti = true; Plugin.Log.LogWarning("[Cristaux] survol : " + e.Message); }
                return true;
            }
        }

        static bool Reconstruire(RecepteurOverheadDisplayDriver d, string nomRecu, Sprite iconeRecue)
        {
            OverheadDisplay od = d.overheadDisplay;
            Recepteur rec = d.GetComponent<Recepteur>();
            if (od == null || rec == null || od.ItemCounts == null || !od.ItemCounts.IsSpawned) return false;
            ItemCounts ic = od.ItemCounts.Get;
            if (ic == null) return false;
            int id = ic.GetInstanceID();
            List<string> avant;
            bool repris = _affiches.TryGetValue(id, out avant);

            _qte.Clear(); _icone.Clear(); _ordre.Clear();
            bool cristal = false;
            foreach (IDescriptor item in rec.StoredItems)
            {
                if (item == null || item.Description == null) continue;
                Adjectif adj = null;
                foreach (Adjectif a in item.Description.GetUIRelevant()) { adj = a; break; }
                string nom; Sprite ico;
                if (_adjPur != null && item.Description.Value(_adjPur) > 0f && _nomPur != null)
                { nom = _nomPur; ico = _icoPur; cristal = true; }
                else if (adj != null && _infosBleues.Contains(adj.GetKey().GetInfo()))
                { nom = _nomBleu; ico = _icoBleu; cristal = true; }
                else if (adj != null)
                {
                    AdjectiveInfo info = adj.GetKey().GetInfo();
                    nom = string.IsNullOrEmpty(info.descriptiveName) ? (Factory.AssetKey.IsNullOrEmpty(item.AssetKey) ? null : item.AssetKey.Name) : info.descriptiveName;
                    ico = info.icon;
                }
                else continue;   // comme le jeu : rien à montrer pour un objet sans ressource « UIRelevant »
                if (nom == null) continue;
                int n;
                if (_qte.TryGetValue(nom, out n)) { _qte[nom] = n + 1; continue; }
                _qte[nom] = 1; _icone[nom] = ico; _ordre.Add(nom);
            }
            if (!cristal && !repris) return false;   // contenant sans cristal jamais repris : chemin du jeu

            if (!repris)
            {
                if (_affiches.Count > 256) _affiches.Clear();   // panneaux du pool réutilisés : la table ne grossit pas sans fin
                avant = new List<string>();
                _affiches[id] = avant;
                // lignes déjà posées par le jeu (noms inconnus, icône « Missing ») : on repart d'un panneau vide
                ic.ClearAllResources();
            }
            for (int i = 0; i < avant.Count; i++) if (!_qte.ContainsKey(avant[i])) ic.SetOrAddResource(null, 0, avant[i]);
            for (int i = 0; i < _ordre.Count; i++) ic.SetOrAddResource(_icone[_ordre[i]], _qte[_ordre[i]], _ordre[i]);
            avant.Clear(); avant.AddRange(_ordre);
            od.ShowOrHide();
            if (!_premier && cristal)
            {
                _premier = true;
                var lignes = new List<string>();
                for (int i = 0; i < _ordre.Count; i++)
                    lignes.Add(_ordre[i] + " ×" + _qte[_ordre[i]] + " (" + (_icone[_ordre[i]] == null ? "sans icône" : _icone[_ordre[i]].name) + ")");
                Plugin.Log.LogInfo("[Cristaux] survol : contenant à cristaux réaffiché depuis son contenu : " + string.Join(", ", lignes.ToArray()) +
                                   " ; le jeu transmettait « " + (nomRecu ?? "?") + " » (icône " + (iconeRecue == null ? "nulle" : "« " + iconeRecue.name + " »") + ").");
            }
            return true;
        }

        // Une fois les fiches enregistrées (FactoriesReady) : réécrit les clés et remplit la table nom → icône.
        static void Preparer()
        {
            var infos = _allInfos == null ? null : _allInfos.GetValue(null) as Dictionary<string, AdjectiveInfo>;
            if (infos == null || infos.Count == 0)
            {
                _prochainEssai = Time.realtimeSinceStartup + 5f;   // pas encore chargées : nouvel essai dans 5 s au plus tôt
                return;
            }
            _pret = true;
            if (!Plugin.BlueCrystals.Value) return;

            string cle = NomCle("_Raw_Blue_Crystal"), cleStock = NomCle("_Stockpiled_Raw_Blue_Crystal");
            Sprite sp = string.IsNullOrEmpty(cle) ? null : IconKey.FromString(cle).Get32();
            var nomsBleus = new List<string>();
            for (int i = 0; i < CodesBleus.Length; i++)
            {
                AdjectiveInfo info;
                if (!infos.TryGetValue(CodesBleus[i], out info) || info == null)
                {
                    Plugin.Log.LogInfo("[Cristaux] survol : fiche « " + CodesBleus[i] + " » absente des fiches du jeu : icône non réécrite.");
                    continue;
                }
                string avant = info._icon == null ? "(aucune)" : (string.IsNullOrEmpty(info._icon.key) ? "(vide)" : info._icon.key);
                if (!string.IsNullOrEmpty(cle))
                {
                    if (info._icon == null) info._icon = new IconKey.IconKeyLink();
                    info._icon.key = cle;
                }
                if (!string.IsNullOrEmpty(cleStock))
                {
                    if (info._storedIcon == null) info._storedIcon = new IconKey.IconKeyLink();
                    info._storedIcon.key = cleStock;
                }
                Plugin.Log.LogInfo("[Cristaux] survol : icône de « " + CodesBleus[i] + " » (" + info.descriptiveName + ") : " + avant + " → " + (cle ?? "(introuvable)"));
                _infosBleues.Add(info);
                if (_nomBleu == null && !string.IsNullOrEmpty(info.descriptiveName)) _nomBleu = info.descriptiveName;
                if (sp != null && !string.IsNullOrEmpty(info.descriptiveName))
                {
                    _parNom[info.descriptiveName] = sp;
                    nomsBleus.Add(info.descriptiveName);
                }
            }

            AdjectiveInfo pur;
            if (infos.TryGetValue("PurifiedBlueCrystal", out pur) && pur != null && !string.IsNullOrEmpty(pur.descriptiveName)
                && !nomsBleus.Contains(pur.descriptiveName))
            {
                Sprite ps = Icones.Get("purifie");
                if (ps != null) _parNom[pur.descriptiveName] = ps;
                _nomPur = pur.descriptiveName; _icoPur = ps;
                Plugin.Log.LogInfo("[Cristaux] survol : « PurifiedBlueCrystal » (" + pur.descriptiveName + ") : icône du plugin " + (ps != null ? "« " + ps.name + " »" : "introuvable") + ".");
            }
            else Plugin.Log.LogInfo("[Cristaux] survol : fiche « PurifiedBlueCrystal » absente ou de même nom qu'un cristal bleu : pas d'icône propre.");
            _icoBleu = sp;
            // Cause du survol vide (journal du 18/12, ni « premier remplacement » ni « réaffiché ») : le jeu ne compte pour
            // l'affichage d'un contenant que les ressources dont la fiche est « UIRelevant » (Description.GetUIRelevant,
            // InventoryTracker.CountInventory), et le studio n'a pas coché ce drapeau pour le cristal bleu ni le purifié.
            var marquees = new List<string>();
            foreach (string code in new[] { "BlueCrystal", "PurifiedBlueCrystal" })
            {
                AdjectiveInfo f;
                if (infos.TryGetValue(code, out f) && f != null && !f.UIRelevant) { f.UIRelevant = true; marquees.Add(code); }
            }
            if (marquees.Count > 0) _recompter = true;
            Plugin.Log.LogInfo("[Cristaux] survol : fiches marquées « à montrer » (UIRelevant) : " + (marquees.Count == 0 ? "aucune (déjà marquées)" : string.Join(", ", marquees.ToArray())) + ".");
            if (_nomBleu == null) _nomBleu = "Blue Crystal";
            _adjPur = AccessTools.Field(typeof(Adjectif), "purifiedBlueCrystal")?.GetValue(null) as Adjectif;
            if (_adjPur == null) Plugin.Log.LogInfo("[Cristaux] survol : adjectif Adjectif.purifiedBlueCrystal introuvable : le cristal purifié n'a pas de ligne propre.");
            Plugin.Log.LogInfo("[Cristaux] survol : " + _parNom.Count + " nom(s) affiché(s) remplacé(s) au survol" + (sp == null ? " (sprite du cristal bleu introuvable)" : "") + ".");
        }

        // Nom (clé de la base d'icônes) d'un champ statique IconKeys, ou null s'il n'existe pas.
        static string NomCle(string champ)
        {
            var f = AccessTools.Field(typeof(IconKeys), champ);
            var k = f == null ? null : f.GetValue(null) as IconKey;
            return k != null && IconKey.KeyExists(k.Name) ? k.Name : null;
        }
    }
}

// Capacités pour le cristal (v0.32.2). Relevé du 5/12 : un ouvrier peut porter « OrangeCrystal -> 20 »,
// « PurifiedBrimstone -> 3 »… mais rien pour le cristal bleu : le cristal miné restait au sol, jamais porté ni stocké.
// Règle : tout contenant (Bricktron, palette, atelier…) qui accepte le soufre (OrangeCrystal) accepte la même quantité de
// cristal bleu, et celui qui accepte le soufre purifié accepte autant de cristal purifié. Appliqué aux modèles des
// fabriques (une fois) et aux objets déjà en jeu (toutes les 5 s, jusqu'à ce que tout soit à jour ; depuis Magique 0.2.0,
// registre rempli par Recepteur.Start au lieu d'un FindObjectsOfType toutes les 5 s).
//
// Magique 0.1.1 (retour joueur : « des structures ne se valident pas à la fin de la construction (atelier de magie et
// atelier pour les bombes) ») : pour un plan (Blueprint) ou un chantier (BuildGoal), la capacité du récepteur EST le coût de
// construction, et Blueprint.OnReceivedNewItem ne transforme le plan que si recepteur.IsFull() (toutes les quantités à 0).
// Ajouter « BlueCrystal -> n » au coût d'un atelier qui coûte du soufre le laissait attendre n cristaux bleus pour toujours.
// Les plans et chantiers sont maintenant exclus ; les plans déjà touchés sont réparés en jeu (entrées retirées) et, sur
// l'hôte, les plans complets sont revérifiés pour qu'ils se transforment enfin.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.External.Factories;
using Brix.Game.Components;
using Brix.Game.Semantique;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;
using CastleStoryRework.AI;

namespace CastleStoryRework.Magique
{
    public static class Capacites
    {
        static bool _prefabsDone;
        static float _next;
        static readonly HashSet<int> _done = new HashSet<int>();
        // plans vus en jeu : heure du prochain examen (le premier 10 s après la première vue, pour laisser au chargement
        // le temps de remplir le contenu ; puis toutes les 10 s tant que la réparation n'a pas abouti)
        static readonly Dictionary<int, float> _plansVus = new Dictionary<int, float>();
        static readonly Dictionary<int, int> _essais = new Dictionary<int, int>();
        static readonly List<GameObject> _horsCout = new List<GameObject>();
        const int EssaisMax = 6;
        static readonly HashSet<int> _plansFaits = new HashSet<int>();
        static readonly List<int> _aRetirer = new List<int>();
        static object _blue, _pure;
        static int _fixedTotal;
        static Type _buildGoal;
        static MethodInfo _regen;
        static bool _regenCherche;

        static bool Adjs()
        {
            if (_blue != null) return true;
            Type adj = AccessTools.TypeByName("Brix.Game.AI.Adjectif");
            if (adj == null) return false;
            _blue = AccessTools.Field(adj, "blueCrystal")?.GetValue(null);
            _pure = AccessTools.Field(adj, "purifiedBlueCrystal")?.GetValue(null);
            _buildGoal = AccessTools.TypeByName("Brix.Game.AI.BuildGoal");
            return _blue != null;
        }

        // 0.2.0 : registre des récepteurs au lieu d'un FindObjectsOfType<Recepteur> toutes les 5 s. Chaque Recepteur.Start
        // (postfixe) inscrit le récepteur dans _suivis ; Tick examine les suivis toutes les 5 s : contenant ordinaire mis à
        // jour puis oublié, plan ou chantier gardé (réparation, puis contenant une fois construit) jusqu'à sa disparition.
        // Balayage complet de sûreté toutes les 60 s (récepteur recyclé ou dont le Start n'appelle pas la base), et toutes
        // les 5 s comme avant si le patch n'a pas pu être posé.
        static readonly List<Recepteur> _suivis = new List<Recepteur>();
        static readonly HashSet<int> _suivisIds = new HashSet<int>();
        static bool _registreOk;
        static float _prochainBalayage;

        internal static void Init(Harmony h)
        {
            try
            {
                h.Patch(AccessTools.Method(typeof(Recepteur), "Start"), postfix: new HarmonyMethod(typeof(Capacites).GetMethod("RecepteurStartPostfix")));
                _registreOk = true;
                Plugin.Log.LogInfo("Patch OK : Recepteur.Start (registre des contenants pour le cristal bleu / purifié)");
            }
            catch (Exception e) { Plugin.Log.LogError("[Capacités] patch Recepteur.Start échoué (balayage toutes les 5 s gardé) : " + e.Message); }
        }

        public static void RecepteurStartPostfix(Recepteur __instance)
        {
            if (__instance == null) return;
            if (_suivisIds.Add(__instance.GetInstanceID())) _suivis.Add(__instance);
        }

        static void Suivre(Recepteur r)
        {
            int id = r.GetInstanceID();
            if (_done.Contains(id) || _plansFaits.Contains(id) && !EstPlan(r)) return;
            if (_suivisIds.Add(id)) _suivis.Add(r);
        }

        internal static void Tick()
        {
            if (Time.realtimeSinceStartup < _next) return;
            _next = Time.realtimeSinceStartup + 5f;
            try
            {
                if (!Adjs()) return;
                int n = 0;
                if (!_prefabsDone && Fabrique.FindFactory("Blueprints") != null)
                {
                    _prefabsDone = true;
                    foreach (Factory f in Factory.GetFactories())
                    {
                        if (f == null) continue;
                        foreach (Factory.AssetKey k in f.AssetKeys)
                        {
                            GameObject go = null;
                            try { go = Factory.Peek(k); } catch { }
                            if (go == null) continue;
                            foreach (Recepteur r in go.GetComponentsInChildren<Recepteur>(true)) if (Fix(r)) n++;
                        }
                    }
                    Plugin.Log.LogInfo("[Capacités] modèles : " + n + " contenant(s) acceptent maintenant le cristal bleu / purifié (plans et chantiers exclus).");
                }
                if (!_registreOk || Time.realtimeSinceStartup >= _prochainBalayage)
                {
                    _prochainBalayage = Time.realtimeSinceStartup + 60f;
                    foreach (Recepteur r in UnityEngine.Object.FindObjectsOfType<Recepteur>()) if (r != null) Suivre(r);
                }
                int live = 0;
                for (int i = _suivis.Count - 1; i >= 0; i--)
                {
                    Recepteur r = _suivis[i];
                    bool oublier;
                    if (r == null) oublier = true;   // détruit
                    else
                    {
                        int id = r.GetInstanceID();
                        if (_done.Contains(id)) oublier = true;
                        else if (EstPlan(r)) { VerifierPlan(r); oublier = false; }   // plan suivi jusqu'à sa construction ou sa disparition
                        else
                        {
                            _done.Add(id);
                            if (Fix(r)) live++;
                            oublier = true;
                        }
                    }
                    if (!oublier) continue;
                    if (!ReferenceEquals(r, null)) _suivisIds.Remove(r.GetInstanceID());   // identifiant lisible même après destruction
                    _suivis.RemoveAt(i);
                }
                if (live > 0) { _fixedTotal += live; Plugin.Log.LogInfo("[Capacités] en jeu : " + live + " contenant(s) mis à jour (total " + _fixedTotal + ")."); }
                PurgerPlans();
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Capacités] " + e.Message); _next = Time.realtimeSinceStartup + 60f; }
        }

        // plan ou chantier : la capacité du récepteur est le coût de construction, on n'y touche pas
        static bool EstPlan(Recepteur r)
        {
            return Fabrique.AParentAvecComposant(r, typeof(Blueprint)) || Fabrique.AParentAvecComposant(r, _buildGoal);
        }

        static bool Fix(Recepteur r)
        {
            object cap = r.BaseCapacity;
            if (cap == null || EstPlan(r)) return false;
            string d = r.BaseCapacity.GetPrintableDescription();
            int orange = Qty(d, "OrangeCrystal"), brim = Qty(d, "PurifiedBrimstone");
            bool changed = false;
            if (orange > 0 && Qty(d, "BlueCrystal") <= 0 && Fabrique.DescSet(cap, _blue, orange)) changed = true;
            if (brim > 0 && _pure != null && Qty(d, "PurifiedBlueCrystal") <= 0 && Fabrique.DescSet(cap, _pure, brim)) changed = true;
            // Magique 0.2.0 (retour joueur : « le mage n'est jamais fabriqué ») : le kit de mage se fabrique à l'autel
            // (fy_Altar), dont le récepteur accepte le soufre (kit d'artificier) mais pas le soufre purifié : la règle
            // ci-dessus ne lui donnait donc jamais de place pour le cristal purifié. Les ouvriers ne livrent un ingrédient
            // que si le récepteur l'accepte : la baguette restait en file, sans livraison ni travail. Même cause que la
            // fournaise magique en 0.36.9 (FournaiseMagique.AllowProduct).
            if (_pure != null && Qty(d, "PurifiedBlueCrystal") <= 0 && EstAutel(r) && Fabrique.DescSet(cap, _pure, CristauxAutel))
            {
                changed = true;
                if (!_autelSignale || r.gameObject.scene.IsValid())
                {
                    _autelSignale = true;
                    Plugin.Log.LogInfo("[Capacités] autel « " + r.gameObject.name + " » : accepte maintenant le cristal purifié (" + CristauxAutel +
                                       ") pour le kit de mage.");
                }
            }
            if (changed) Regenerer(r);
            return changed;
        }

        // le kit de mage demande au plus 9 cristaux purifiés pour une pièce (réglage MageKitCristaux, 10 au plus, 1 sur la baguette)
        const int CristauxAutel = 10;
        static bool _autelSignale;

        // récepteur d'une structure de la fabrique fy_Altar (parcours à la main : GetComponentInParent ignore les
        // modèles inactifs des fabriques)
        static bool EstAutel(Recepteur r)
        {
            for (Transform t = r.transform; t != null; t = t.parent)
            {
                FactoryImprint fi = t.GetComponent<FactoryImprint>();
                if (fi == null) continue;
                if (fi.AssetKey == null) return false;
                // 14/12 : « fy_Altar » est le nom de la variable Lua, pas celui de la fabrique : aucun autel n'était reconnu
                // (pas de ligne « autel … accepte maintenant le cristal purifié »), le kit de mage n'était jamais livré.
                string fab = fi.AssetKey.Factory ?? "", nom = fi.AssetKey.Name ?? "";
                return fab == "fy_Altar" || fab.IndexOf("Altar", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       nom.IndexOf("Altar", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            return false;
        }

        static void Regenerer(Recepteur r)
        {
            if (!_regenCherche)
            {
                _regenCherche = true;
                foreach (string m in new[] { "RegenerateDescriptionsWithExclusions", "ResetDescriptions" })
                {
                    MethodInfo mi = AccessTools.Method(typeof(Recepteur), m);
                    if (mi != null && mi.GetParameters().Length == 0) { _regen = mi; break; }
                }
            }
            if (_regen != null) { try { _regen.Invoke(r, null); } catch { } }
        }

        // Réparation des plans touchés par les versions précédentes (10 s après la première vue, puis toutes les 10 s tant
        // qu'elle n'a pas abouti, EssaisMax fois au plus) :
        // 1) retire BlueCrystal / PurifiedBlueCrystal du coût si le modèle de la fabrique n'en contient pas ;
        // 2) sur l'hôte, sort du plan les cristaux bleus / purifiés déjà livrés qui ne font plus partie du coût : sinon
        //    _currentCapacity = coût − contenu garde une entrée non nulle et IsFull() reste faux pour toujours. Ils sont
        //    posés au sol près du plan (ClasseMoi.Move, comme Recepteur.DropAll ; le récepteur les éparpille lui-même) ;
        // 3) sur l'hôte, un plan au coût en soufre déjà complet (contenu livré, plus rien à recevoir) est revérifié par
        //    Blueprint.OnReceivedNewItem, qui le transforme en bâtiment. Les plans de démolition (anti) sont ignorés.
        // Le plan n'est classé « fait » que si plus rien n'est hors coût (coût et contenu), plein ou pas.
        static void VerifierPlan(Recepteur r)
        {
            int id = r.GetInstanceID();
            if (_plansFaits.Contains(id)) return;
            float t = Time.realtimeSinceStartup, quand;
            if (!_plansVus.TryGetValue(id, out quand)) { _plansVus[id] = t + 10f; return; }
            if (t < quand) return;
            int essai;
            _essais.TryGetValue(id, out essai);
            essai++;
            Blueprint bp = r.GetComponentInParent<Blueprint>();
            if (bp == null) bp = r.GetComponent<Blueprint>();
            string nom = bp != null ? bp.name : r.name;
            bool fini = true;
            try
            {
                string d = r.BaseCapacity == null ? "" : r.BaseCapacity.GetPrintableDescription();
                bool aBleu = Qty(d, "BlueCrystal") > 0, aPur = Qty(d, "PurifiedBlueCrystal") > 0;
                bool coutSoufre = Qty(d, "OrangeCrystal") > 0 || Qty(d, "PurifiedBrimstone") > 0;
                bool retire = false;
                if (aBleu || aPur)
                {
                    string modele = DescriptionModele(r, bp);
                    if (modele != null)
                    {
                        if (aBleu && Qty(modele, "BlueCrystal") <= 0 && Retirer(r.BaseCapacity, _blue)) { retire = true; aBleu = false; }
                        if (aPur && _pure != null && Qty(modele, "PurifiedBlueCrystal") <= 0 && Retirer(r.BaseCapacity, _pure)) { retire = true; aPur = false; }
                    }
                    if (retire) Regenerer(r);
                }

                // cristaux livrés hors coût (coût sans bleu / purifié, contenu qui en a)
                int sortis = 0;
                bool horsCout = false;
                if (!aBleu || !aPur)
                {
                    string c = r.ContentDescription == null ? "" : r.ContentDescription.GetPrintableDescription();
                    horsCout = (!aBleu && Qty(c, "BlueCrystal") > 0) || (!aPur && Qty(c, "PurifiedBlueCrystal") > 0);
                }
                if (horsCout && NetworkServer.active && bp != null && !bp.IsAnti)
                {
                    _horsCout.Clear();
                    foreach (IDescriptor item in r.StoredItems)
                    {
                        if (item == null || item.Description == null || item.GameObject == null) continue;
                        string di = item.Description.GetPrintableDescription();
                        if ((!aBleu && Qty(di, "BlueCrystal") > 0) || (!aPur && Qty(di, "PurifiedBlueCrystal") > 0))
                            _horsCout.Add(item.GameObject);
                    }
                    for (int i = 0; i < _horsCout.Count; i++)
                    {
                        try { Brix.Utils.ClasseMoi.Move(_horsCout[i]); sortis++; }
                        catch (Exception e) { Plugin.Log.LogWarning("[Capacités] plan " + nom + " : cristal hors coût non sorti : " + e.Message); }
                    }
                    _horsCout.Clear();
                    if (sortis > 0)
                    {
                        r.ResetDescriptions();   // contenu relu depuis StoredItems, capacité = coût − contenu
                        string c = r.ContentDescription == null ? "" : r.ContentDescription.GetPrintableDescription();
                        horsCout = (!aBleu && Qty(c, "BlueCrystal") > 0) || (!aPur && Qty(c, "PurifiedBlueCrystal") > 0);
                    }
                }

                bool relance = false;
                if (!horsCout && bp != null && NetworkServer.active && (retire || sortis > 0 || coutSoufre) && !bp.IsAnti && !r.IsEmpty() && r.IsFull())
                {
                    bp.OnReceivedNewItem();
                    relance = true;
                }
                fini = !horsCout;   // bleu / purifié légitimes (dans le modèle) : horsCout reste faux, rien à sortir
                if (retire || sortis > 0 || relance)
                {
                    string msg = "[Capacités] plan réparé : " + nom + (retire ? " (cristal bleu retiré du coût)" : "") +
                        (sortis > 0 ? " (" + sortis + " cristal(aux) hors coût posé(s) au sol)" : "") +
                        (relance ? " (complet : transformation relancée)" : "");
                    if (!relance && !r.IsFull() && r.CurrentCapacity != null)
                        msg += " ; reste à livrer : " + r.CurrentCapacity.GetPrintableDescription().Replace("\r", "").Replace("\n", " ");
                    Plugin.Log.LogInfo(msg);
                }
                if (!fini && essai >= EssaisMax)
                {
                    Plugin.Log.LogWarning("[Capacités] plan " + nom + " : cristaux hors coût toujours présents après " + essai +
                        " essais (" + (NetworkServer.active ? "hôte" : "client : c'est l'hôte qui les sort") + "), abandon.");
                    fini = true;
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Capacités] réparation du plan " + nom + " : " + e); fini = essai >= EssaisMax; }

            if (fini)
            {
                _plansFaits.Add(id);
                _plansVus.Remove(id);
                _essais.Remove(id);
            }
            else
            {
                _plansVus[id] = t + 10f;
                _essais[id] = essai;
            }
        }

        // coût d'origine : récepteur du modèle de la fabrique (plus jamais modifié pour les plans)
        static string DescriptionModele(Recepteur r, Blueprint bp)
        {
            Factory.AssetKey key = null;
            try { key = bp != null ? bp.AssetKey : r.AssetKey; } catch { }
            if (key == null) return null;
            GameObject go = null;
            try { go = Factory.Peek(key); } catch { }
            if (go == null) return null;
            Recepteur mr = go.GetComponentInChildren<Recepteur>(true);
            return mr == null || mr.BaseCapacity == null ? null : mr.BaseCapacity.GetPrintableDescription();
        }

        static MethodInfo _remove;
        static bool _removeCherche;
        static bool Retirer(object desc, object adj)
        {
            if (desc == null || adj == null) return false;
            if (!_removeCherche)
            {
                _removeCherche = true;
                foreach (MethodInfo m in desc.GetType().GetMethods())
                {
                    if (m.Name != "Remove") continue;
                    var ps = m.GetParameters();
                    if (ps.Length == 1 && ps[0].ParameterType.IsAssignableFrom(adj.GetType())) { _remove = m; break; }
                }
            }
            if (_remove != null) { try { _remove.Invoke(desc, new[] { adj }); return true; } catch { } }
            return Fabrique.DescSet(desc, adj, 0);   // à défaut : quantité 0 (ignorée par IsFull / NoneOrZeros)
        }

        // oublie les plans disparus (transformés, annulés)
        static void PurgerPlans()
        {
            if (_plansVus.Count == 0) return;
            _aRetirer.Clear();
            foreach (KeyValuePair<int, float> kv in _plansVus)
                if (Time.realtimeSinceStartup - kv.Value > 120f) _aRetirer.Add(kv.Key);   // prochain examen dépassé de 2 min : plan disparu
            for (int i = 0; i < _aRetirer.Count; i++) { _plansVus.Remove(_aRetirer[i]); _essais.Remove(_aRetirer[i]); }
        }

        // quantité « Nom -> n » dans une description imprimée (nom exact de la classe d'adjectif)
        static int Qty(string desc, string name)
        {
            foreach (string line in desc.Split('\n'))
            {
                string l = line.Trim().TrimEnd(',');
                string head = l.IndexOf(" -> ") < 0 ? l : l.Substring(0, l.IndexOf(" -> "));
                string cls = head.Substring(head.LastIndexOf('.') + 1);
                if (cls != name) continue;
                if (l.IndexOf(" -> ") < 0) return 1;
                int v; if (int.TryParse(l.Substring(l.IndexOf(" -> ") + 4).Trim(), out v)) return v;
                float fv; if (float.TryParse(l.Substring(l.IndexOf(" -> ") + 4).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out fv)) return Mathf.RoundToInt(fv);
                return 1;
            }
            return 0;
        }
    }
}

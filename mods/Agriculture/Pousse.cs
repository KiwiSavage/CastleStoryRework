// Cases semées : liste tenue par l'hôte (et recopiée chez les invités par AgricultureNet), pousse, récolte, resemis,
// sauvegarde.
// - La plante d'une case semée est une plante ordinaire du jeu (PlantRegistry), créée avec une croissance de 0,05 :
//   le jeu l'affiche, la sauvegarde (plants.json garde la croissance) et la propose à la zone de récolte.
// - Pousse (hôte) : toutes les IntervallePousse secondes de jeu, croissance + intervalle / DureePousse × multiplicateur
//   (biome désert ou hiver × 0,5 ; pluie ou orage de Météo × BonusPluie, neige × 0). Les plantes sauvages ne sont pas
//   dans la liste et ne poussent jamais. Le signal PlantChanged (refait le maillage de la zone) n'est émis que quand le
//   stade visible change ou que la plante devient mûre.
// - Récolte : NatureHarvestGoal.IsMatchFor refuse une plante semée pas encore mûre (croissance relue dans PlantRegistry,
//   pas dans la donnée gardée par la tâche) ; PlantRegistry.Break d'une plante semée donne RecolteChamp fibres si elle
//   est mûre (rien sinon) et, si Resemer, replace un plan sur la case (mûre ou pas : la case n'est jamais perdue).
// - Sauvegarde : fichier compagnon csr_agriculture.json à côté de plants.json (Asset_Map.Disk_WritePlants) ; relu par
//   Asset_Map.Disk_ReadPlants. Une partie sans ce fichier n'a aucune case semée (les plantes restent, figées).
//   La faction de chaque case y est notée (par son nom) pour que le resemis après rechargement aille à la bonne faction.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Brix.Assets;
using Brix.Engine;
using Brix.Engine.Environment;
using Brix.Engine.Nature;
using Brix.External.Factories;
using Brix.Game;
using Brix.Game.AI;
using Brix.Game.Beacons;
using Brix.Game.Components;
using Brix.Game.Network;
using Brix.Legacy;
using Brix.Lifecycle.Pooling;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;
using CastleStoryRework.AI;

namespace CastleStoryRework.Agriculture
{
    internal sealed class CaseSemee
    {
        public XYZ Sol;
        public Vector3 PosPlan;
        public Quaternion RotPlan;
        public GameObject Createur;      // utilisateur qui a posé le plan (perdu au rechargement)
        public Faction Faction;
        public string NomFaction;        // gardé dans la sauvegarde ; retrouve la faction après un rechargement
        public GameObject Projet;        // projet de construction du plan (perdu au rechargement)
        public uint ProjetId;            // netId du projet : un objet recyclé par la réserve n'est plus le même projet
        public float Absente = -1f;      // moment où la plante a disparu (délai de grâce)
    }

    internal static class Pousse
    {
        public const string Fichier = "csr_agriculture.json";
        const float DelaiAbsence = 10f;

        static readonly List<CaseSemee> _cases = new List<CaseSemee>();
        static readonly Dictionary<XYZ, CaseSemee> _parSol = new Dictionary<XYZ, CaseSemee>();
        static readonly Queue<CaseSemee> _aResemer = new Queue<CaseSemee>();
        static readonly List<CaseSemee> _modifiees = new List<CaseSemee>();
        static readonly List<CaseSemee> _retirees = new List<CaseSemee>();

        static Journee _journee;
        static bool _enJeu, _chargeEnAttente;
        static float _prochainTic, _prochainJournal, _prochainControle;
        static readonly Dictionary<Faction, GameObject> _projetsRepli = new Dictionary<Faction, GameObject>();
        static readonly Dictionary<Faction, uint> _projetsRepliId = new Dictionary<Faction, uint>();

        internal static int Nombre { get { return _cases.Count; } }
        internal static List<CaseSemee> Cases { get { return _cases; } }
        internal static bool EstSemee(XYZ sol) { return _parSol.ContainsKey(sol); }
        internal static bool EnJeu { get { return _enJeu; } }

        // ---------- Patchs ----------

        internal static void Init(Harmony h)
        {
            h.Patch(AccessTools.Method(typeof(PlantRegistry), "Break", new[] { typeof(PlantData) }),
                prefix: new HarmonyMethod(typeof(Pousse).GetMethod("BreakPrefix")));
            Plugin.Log.LogInfo("Patch OK : Agriculture.PlantRegistry.Break (récolte d'un champ, resemis)");
            h.Patch(AccessTools.Method(typeof(NatureHarvestGoal), "IsMatchFor"),
                prefix: new HarmonyMethod(typeof(Pousse).GetMethod("IsMatchForPrefix")));
            Plugin.Log.LogInfo("Patch OK : Agriculture.NatureHarvestGoal.IsMatchFor (plantes semées récoltées mûres seulement)");
            try
            {
                h.Patch(AccessTools.Method(typeof(Asset_Map), "Disk_WritePlants"),
                    postfix: new HarmonyMethod(typeof(Pousse).GetMethod("WritePlantsPostfix")));
                h.Patch(AccessTools.Method(typeof(Asset_Map), "Disk_ReadPlants"),
                    postfix: new HarmonyMethod(typeof(Pousse).GetMethod("ReadPlantsPostfix")));
                Plugin.Log.LogInfo("Patch OK : Agriculture.Asset_Map (sauvegarde des cases semées dans " + Fichier + ")");
            }
            catch (Exception e) { Plugin.Log.LogError("Agriculture : patch de la sauvegarde échoué : " + e.Message); }
        }

        static AccessTools.FieldRef<NatureHarvestGoal, NatureData> _nData;

        // Une plante semée pas encore mûre n'est pas une cible de récolte
        public static bool IsMatchForPrefix(NatureHarvestGoal __instance, ref bool __result)
        {
            if (_cases.Count == 0) return true;
            try
            {
                if (_nData == null) _nData = AccessTools.FieldRefAccess<NatureHarvestGoal, NatureData>("NData");
                PlantData p = _nData(__instance) as PlantData;
                if (p == null || !_parSol.ContainsKey(p.RootPos)) return true;
                // la tâche garde la donnée de la plante qu'elle visait : relire la plante actuelle de la case
                PlantData actuelle = PlantRegistry.PlantAt(p.RootPos);
                if (actuelle != null && actuelle.Growth >= 1f) return true;
                __result = false;
                return false;
            }
            catch { return true; }
        }

        // Plante semée cassée (récoltée, creusée…) : hôte seulement ; chez l'invité, le jeu retire la plante (sans fibre,
        // Garnotte ne fait rien chez un client) et l'hôte envoie le retrait.
        public static bool BreakPrefix(PlantData plant)
        {
            if (plant == null || !NetworkServer.active) return true;
            CaseSemee c;
            if (!_parSol.TryGetValue(plant.RootPos, out c)) return true;
            try
            {
                XYZ sol = plant.RootPos;
                PlantData actuelle = PlantRegistry.PlantAt(sol);   // la donnée passée peut être celle d'une ancienne plante
                bool mure = (actuelle ?? plant).Growth >= 0.999f;
                Retirer(c);
                PlantRegistry.Remove(sol);
                if (mure)
                    Garnotte.Nouvelle(sol.ToVector3() + new Vector3(0f, 0.5f, 0f), Plugin.RecolteChamp.Value, RawResources.RawFiber);
                else
                    Plugin.Log.LogInfo("Agriculture : plante semée cassée avant maturité en " + sol + " (aucune fibre)"
                                       + (Plugin.Resemer.Value ? ", case remise au resemis." : "."));
                // mûre ou pas, la case n'est pas perdue : un plan est replacé (nouvelle graine)
                if (Plugin.Resemer.Value) _aResemer.Enqueue(c);
                AgricultureNet.EnvoyerRetrait(sol);
            }
            catch (Exception e) { Plugin.Log.LogError("Agriculture : récolte d'une case semée : " + e); }
            return false;
        }

        // ---------- Liste ----------

        static void Ajouter(CaseSemee c)
        {
            CaseSemee ancienne;
            if (_parSol.TryGetValue(c.Sol, out ancienne)) _cases.Remove(ancienne);
            _parSol[c.Sol] = c;
            _cases.Add(c);
        }

        static void Retirer(CaseSemee c)
        {
            _parSol.Remove(c.Sol);
            _cases.Remove(c);
        }

        static void Vider()
        {
            _cases.Clear();
            _parSol.Clear();
            _aResemer.Clear();
            _projetsRepli.Clear();
            _projetsRepliId.Clear();
        }

        static uint NetId(GameObject go)
        {
            if (go == null) return 0;
            NetworkIdentity ni = go.GetComponent<NetworkIdentity>();
            return ni != null ? ni.netId.Value : 0;
        }

        // Projet encore vivant et toujours le même objet (la réserve recycle les projets terminés)
        static bool ProjetVivant(GameObject go, uint id)
        {
            return go != null && go.activeInHierarchy && NetId(go) == id;
        }

        static string NomDe(Faction f)
        {
            try { return f != null ? f.lua_FactionName : null; }
            catch { return null; }
        }

        static Faction FactionNommee(string nom)
        {
            if (string.IsNullOrEmpty(nom)) return null;
            try
            {
                foreach (Faction f in Faction.GetAllFactions())
                    if (f != null && NomDe(f) == nom) return f;
            }
            catch { }
            return null;
        }

        // Ajoute une plante sans toucher au tirage aléatoire du jeu : PlantVariation fait Random.InitState
        internal static PlantData PlanterSansAleas(XYZ sol, int type, float croissance)
        {
            UnityEngine.Random.State etat = UnityEngine.Random.state;
            try
            {
                PlantRegistry.Remove(sol);
                PlantRegistry.Add(sol, type, croissance);
            }
            finally { UnityEngine.Random.state = etat; }
            return PlantRegistry.PlantAt(sol);
        }

        // Semis (hôte, plan rempli) : la plante sauvage éventuelle est remplacée par une jeune pousse
        internal static void Semer(XYZ sol, Blueprint bp)
        {
            PlantData p = PlanterSansAleas(sol, -1, 0.05f);
            if (p == null)
            {
                Plugin.Log.LogWarning("Agriculture : semis refusé par le jeu en " + sol + " (arbre ou rocher ?) : fibre perdue.");
                return;
            }
            GameObject projet = bp.Project != null ? bp.Project.gameObject : null;
            var c = new CaseSemee
            {
                Sol = sol,
                PosPlan = bp.transform.position,
                RotPlan = bp.transform.rotation,
                Faction = bp.faction,
                NomFaction = NomDe(bp.faction),
                Createur = bp.affiliation != null ? bp.affiliation.NetworkUserCreator : null,
                Projet = projet,
                ProjetId = NetId(projet),
            };
            Ajouter(c);
            _modifiees.Clear();
            _modifiees.Add(c);
            AgricultureNet.EnvoyerCases(_modifiees, false);
            if (Plugin.MaxCasesSemees.Value > 0 && _cases.Count == Plugin.MaxCasesSemees.Value)
                Plugin.Log.LogInfo("Agriculture : plafond de " + _cases.Count + " cases semées atteint (MaxCasesSemees).");
        }

        // ---------- Image ----------

        internal static void Tick()
        {
            SonderNiveau();
            if (!_enJeu || !NetworkServer.active) return;
            try
            {
                // resemis en attente (au plus 10 par image)
                for (int n = 0; n < 10 && _aResemer.Count > 0; n++)
                {
                    CaseSemee c = _aResemer.Dequeue();
                    try { Resemer(c); }
                    catch (Exception e) { Plugin.Log.LogError("Agriculture : resemis en " + c.Sol + " : " + e); }
                }

                int intervalle = Plugin.IntervallePousse.Value;
                if (intervalle > 0 && Time.time >= _prochainTic)
                {
                    _prochainTic = Time.time + intervalle;
                    Pousser(intervalle);
                }
                float reel = Time.realtimeSinceStartup;
                if (reel >= _prochainControle)
                {
                    _prochainControle = reel + 2f;
                    ControlerAbsentes();
                }
            }
            catch (Exception e) { Plugin.Log.LogError("Agriculture : tic : " + e); }
        }

        // Partie en cours = cycle jour/nuit présent et niveau prêt (comme Météo). Nouveau niveau sans chargement de nos
        // cases juste avant : liste vidée (sinon les cases d'une partie précédente resteraient).
        static void SonderNiveau()
        {
            Journee j = Journee.instance;
            bool pret = j != null && GameSignals.Received(GameSignals.LevelReady);
            if (pret && !ReferenceEquals(j, _journee))
            {
                _journee = j;
                if (!_chargeEnAttente) Vider();
                _chargeEnAttente = false;
                _enJeu = true;
                _prochainTic = Time.time + Mathf.Max(1, Plugin.IntervallePousse.Value);
                _prochainJournal = Time.realtimeSinceStartup + 60f;
                AgricultureNet.Demarrer();
            }
            else if (!pret && _enJeu)
            {
                _enJeu = false;
                _journee = null;
            }
        }

        static void Pousser(int intervalle)
        {
            int duree = Plugin.DureePousse.Value;
            if (duree <= 0 || _cases.Count == 0) return;
            string raison;
            float mult = Multiplicateur(out raison);
            float pas = intervalle / (float)duree * mult;
            int mures = 0;
            _modifiees.Clear();
            for (int n = 0; n < _cases.Count; n++)
            {
                CaseSemee c = _cases[n];
                PlantData p = PlantRegistry.PlantAt(c.Sol);
                if (p == null) continue;
                if (p.Growth >= 1f) { mures++; continue; }
                if (pas <= 0f) continue;
                int stade = p.SizeVariation;
                p.Growth = Mathf.Min(1f, p.Growth + pas);
                bool mure = p.Growth >= 1f;
                if (mure) mures++;
                if (mure || p.SizeVariation != stade)
                {
                    GameSignals.Invoke(GameSignals.PlantChanged, c.Sol);
                    _modifiees.Add(c);
                }
            }
            if (_modifiees.Count > 0) AgricultureNet.EnvoyerCases(_modifiees, false);
            float reel = Time.realtimeSinceStartup;
            if (reel >= _prochainJournal)
            {
                _prochainJournal = reel + 60f;
                Plugin.Log.LogInfo("Agriculture : " + _cases.Count + " cases semées, " + mures + " mûres (tic, " + raison + ")");
            }
        }

        // Plantes disparues (terrain creusé, bloc posé dessus, plante cassée sans passer par Break) : case oubliée
        // après un délai de grâce (au chargement, plants.json peut être relu après nos cases).
        static void ControlerAbsentes()
        {
            if (_cases.Count == 0) return;
            float t = Time.time;
            _retirees.Clear();
            for (int n = 0; n < _cases.Count; n++)
            {
                CaseSemee c = _cases[n];
                if (PlantRegistry.IsPlant(c.Sol)) { c.Absente = -1f; continue; }
                if (c.Absente < 0f) { c.Absente = t; continue; }
                if (t - c.Absente > DelaiAbsence) _retirees.Add(c);
            }
            for (int n = 0; n < _retirees.Count; n++)
            {
                Retirer(_retirees[n]);
                AgricultureNet.EnvoyerRetrait(_retirees[n].Sol);
            }
            if (_retirees.Count > 0) Plugin.Log.LogInfo("Agriculture : " + _retirees.Count + " case(s) semée(s) sans plante oubliée(s).");
            _retirees.Clear();
        }

        // ---------- Multiplicateur (biome, Météo) ----------

        static Type _meteo;
        static bool _meteoCherche;
        static FieldInfo _meteoActuel, _meteoEnJeu;

        static float Multiplicateur(out string raison)
        {
            float mult = 1f;
            raison = "clair";
            try
            {
                BiomeType b = GameParam.GetBiomeType();
                if (b == BiomeType.Desert || b == BiomeType.Winter) { mult *= 0.5f; raison = (b == BiomeType.Desert ? "désert" : "hiver") + " ×0,5"; }
            }
            catch { }
            float bonus = Plugin.BonusPluie.Value;
            if (bonus <= 0f) return mult;
            try
            {
                if (!_meteoCherche)
                {
                    _meteoCherche = true;
                    _meteo = Fabrique.TypeEntrePlugins("CastleStoryRework.Meteo.Meteo");
                    if (_meteo != null)
                    {
                        const BindingFlags f = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                        _meteoActuel = _meteo.GetField("Actuel", f);
                        _meteoEnJeu = _meteo.GetField("EnJeu", f);
                    }
                }
                if (_meteoActuel == null || _meteoEnJeu == null || !(bool)_meteoEnJeu.GetValue(null)) return mult;
                int ph = Convert.ToInt32(_meteoActuel.GetValue(null));   // Phenomene : Clair, Pluie, Orage, Neige, Brouillard
                if (ph == 1 || ph == 2)
                {
                    mult *= bonus;
                    raison = "Météo " + (ph == 1 ? "pluie" : "orage") + " ×" + bonus.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',')
                             + (raison == "clair" ? "" : ", " + raison);
                }
                else if (ph == 3) { mult = 0f; raison = "Météo neige ×0"; }
            }
            catch { }
            return mult;
        }

        // ---------- Resemis ----------

        static void Resemer(CaseSemee c)
        {
            if (Champ.BlueprintKey == null || _parSol.ContainsKey(c.Sol)) return;
            if (!Champ.CaseValide(c.Sol, true))
            {
                if (Plugin.MaxCasesSemees.Value <= 0 || _cases.Count < Plugin.MaxCasesSemees.Value)
                    Plugin.Log.LogInfo("Agriculture : resemis impossible en " + c.Sol + " (case plus valide).");
                return;
            }
            Blueprint t;
            ObjectPoolSingleton.RequestComponent<Blueprint>(out t, Champ.BlueprintKey, c.PosPlan, c.RotPlan);
            if (t == null) return;
            GameObject createur = c.Createur;
            Faction faction = c.Faction ?? FactionNommee(c.NomFaction);
            if (createur == null || faction == null)
            {
                User u = User.LocalUser;
                if (u != null)
                {
                    if (createur == null) createur = u.gameObject;
                    if (faction == null) faction = u.faction;
                }
            }
            t.affiliation.NetworkUserCreator = createur;
            t.faction = faction;
            ValidatorComponent v = t.GetComponent<ValidatorComponent>();
            if (v != null && (v.Validate() & ValidationResult.Obstructed) != 0)
            {
                ObjectPoolSingleton.Release(t.gameObject);
                Plugin.Log.LogInfo("Agriculture : resemis refusé en " + c.Sol + " (case obstruée).");
                return;
            }
            GameObject projet = c.Projet;
            if (!ProjetVivant(projet, c.ProjetId)) projet = ProjetRepli(createur, faction);
            if (projet != null)
            {
                BuildGoalProvider bgp = projet.GetComponent<BuildGoalProvider>();
                if (bgp != null) bgp.AddObject(t.gameObject);
            }
            t.State |= PlacementFlags.placed;
            NetworkServer.Spawn(t.gameObject, t.AssetKey.AssetId);
        }

        // Projet de construction pour les resemis dont le projet d'origine a disparu (terminé, ou partie rechargée) :
        // un par faction, gardé tant qu'il existe (comme UNetBlueprint.CmdSendBlueprintsToNewProject).
        static GameObject ProjetRepli(GameObject createur, Faction faction)
        {
            if (faction == null) return null;
            GameObject go;
            uint id;
            if (_projetsRepli.TryGetValue(faction, out go) && _projetsRepliId.TryGetValue(faction, out id) && ProjetVivant(go, id))
                return go;
            _projetsRepli.Remove(faction);
            _projetsRepliId.Remove(faction);
            try
            {
                BeaconDriver b;
                ObjectPoolSingleton.RequestComponent<BeaconDriver>(out b, Groupes.Construction);
                if (b == null) return null;
                b.faction = faction;
                b.affiliation.NetworkUserCreator = createur;
                if (b.GetComponent<NetworkIdentity>() != null) NetworkServer.Spawn(b.gameObject, Groupes.Construction.AssetId);
                _projetsRepli[faction] = b.gameObject;
                _projetsRepliId[faction] = NetId(b.gameObject);
                Plugin.Log.LogInfo("Agriculture : nouveau projet de construction pour les resemis (faction " + (NomDe(faction) ?? "?") + ").");
                return b.gameObject;
            }
            catch (Exception e) { Plugin.Log.LogWarning("Agriculture : projet des resemis : " + e.Message); }
            return null;
        }

        // ---------- Sauvegarde ----------

        // Format : {"v":1,"cases":[[x,y,z,px,py,pz,qx,qy,qz,qw,"faction"],…]} (case de sol, position et rotation du plan,
        // nom de la faction facultatif : les fichiers sans lui restent lisibles). Le nom est écrit avec des \uXXXX pour
        // tout caractère hors lettres et chiffres ASCII : jamais de virgule ni de crochet dans le texte.
        public static void WritePlantsPostfix(Asset_Map __instance)
        {
            try
            {
                string chemin = __instance.path + Fichier;
                if (_cases.Count == 0)
                {
                    if (File.Exists(chemin)) File.Delete(chemin);
                    return;
                }
                var sb = new StringBuilder(64 + _cases.Count * 80);
                sb.Append("{\"v\":1,\"cases\":[");
                CultureInfo ci = CultureInfo.InvariantCulture;
                for (int n = 0; n < _cases.Count; n++)
                {
                    CaseSemee c = _cases[n];
                    if (n > 0) sb.Append(',');
                    sb.Append('[').Append(c.Sol.x).Append(',').Append(c.Sol.y).Append(',').Append(c.Sol.z);
                    sb.Append(',').Append(c.PosPlan.x.ToString("R", ci)).Append(',').Append(c.PosPlan.y.ToString("R", ci)).Append(',').Append(c.PosPlan.z.ToString("R", ci));
                    sb.Append(',').Append(c.RotPlan.x.ToString("R", ci)).Append(',').Append(c.RotPlan.y.ToString("R", ci))
                      .Append(',').Append(c.RotPlan.z.ToString("R", ci)).Append(',').Append(c.RotPlan.w.ToString("R", ci));
                    string nom = c.NomFaction ?? NomDe(c.Faction);
                    if (!string.IsNullOrEmpty(nom)) { sb.Append(','); EcrireNom(sb, nom); }
                    sb.Append(']');
                }
                sb.Append("]}");
                File.WriteAllText(chemin, sb.ToString());
                Plugin.Log.LogInfo("Agriculture : " + _cases.Count + " cases semées sauvegardées.");
            }
            catch (Exception e) { Plugin.Log.LogError("Agriculture : sauvegarde des cases semées : " + e.Message); }
        }

        public static void ReadPlantsPostfix(Asset_Map __instance)
        {
            try
            {
                Vider();
                _chargeEnAttente = true;
                string chemin = __instance.path + Fichier;
                if (!File.Exists(chemin)) return;
                string texte = File.ReadAllText(chemin);
                int debut = texte.IndexOf("\"cases\"", StringComparison.Ordinal);
                if (debut < 0) return;
                CultureInfo ci = CultureInfo.InvariantCulture;
                int i = texte.IndexOf('[', debut);   // tableau des cases
                while (i >= 0)
                {
                    int a = texte.IndexOf('[', i + 1);
                    if (a < 0) break;
                    int b = texte.IndexOf(']', a);
                    if (b < 0) break;
                    string[] v = texte.Substring(a + 1, b - a - 1).Split(',');
                    i = b;
                    if (v.Length < 10) continue;
                    var c = new CaseSemee
                    {
                        Sol = new XYZ(int.Parse(v[0], ci), int.Parse(v[1], ci), int.Parse(v[2], ci)),
                        PosPlan = new Vector3(float.Parse(v[3], ci), float.Parse(v[4], ci), float.Parse(v[5], ci)),
                        RotPlan = new Quaternion(float.Parse(v[6], ci), float.Parse(v[7], ci), float.Parse(v[8], ci), float.Parse(v[9], ci)),
                        NomFaction = v.Length > 10 ? LireNom(v[10]) : null,
                    };
                    Ajouter(c);
                }
                Plugin.Log.LogInfo("Agriculture : " + _cases.Count + " cases semées rechargées");
            }
            catch (Exception e) { Plugin.Log.LogError("Agriculture : lecture des cases semées : " + e.Message); }
        }

        static void EcrireNom(StringBuilder sb, string nom)
        {
            sb.Append('"');
            for (int i = 0; i < nom.Length; i++)
            {
                char ch = nom[i];
                if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9') || ch == ' ' || ch == '_' || ch == '-')
                    sb.Append(ch);
                else
                    sb.Append("\\u").Append(((int)ch).ToString("x4", CultureInfo.InvariantCulture));
            }
            sb.Append('"');
        }

        static string LireNom(string brut)
        {
            string t = brut.Trim();
            if (t.Length < 2 || t[0] != '"' || t[t.Length - 1] != '"') return null;
            t = t.Substring(1, t.Length - 2);
            var sb = new StringBuilder(t.Length);
            for (int i = 0; i < t.Length; i++)
            {
                if (t[i] == '\\' && i + 5 < t.Length && t[i + 1] == 'u')
                {
                    sb.Append((char)int.Parse(t.Substring(i + 2, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                    i += 5;
                }
                else sb.Append(t[i]);
            }
            return sb.ToString();
        }

        // ---------- Invité ----------

        // État reçu de l'hôte : complet = la liste remplace la nôtre
        internal static void RecevoirCase(int x, int y, int z, float croissance, int type, bool retiree)
        {
            var sol = new XYZ(x, y, z);
            CaseSemee c;
            if (retiree)
            {
                if (_parSol.TryGetValue(sol, out c)) Retirer(c);
                PlantRegistry.Remove(sol);
                return;
            }
            if (!_parSol.TryGetValue(sol, out c)) { c = new CaseSemee { Sol = sol }; Ajouter(c); }
            PlantData p = PlantRegistry.PlantAt(sol);
            if (p == null || p.PlantType != type) p = PlanterSansAleas(sol, type, croissance);
            else if (Mathf.Abs(p.Growth - croissance) > 0.0001f)
            {
                p.Growth = croissance;
                GameSignals.Invoke(GameSignals.PlantChanged, sol);
            }
        }

        internal static void ViderInvite()
        {
            Vider();
        }
    }
}

// Outils améliorés (Logistique 0.1.2) : deux « trousses d'outils » fabriquées à la forge (recettes Lua 102 et 103),
// rangées au râtelier comme un accessoire. Un ouvrier qui en porte une crée des outils teintés (hache, pioche, marteau
// clonés) et ses gestes de travail sont plus rapides. Fiche : docs/design/outils-ameliores.md.
//
// Principe :
// - Trousses : clones de la sacoche (CookBook.Sachel.Creates) sous les noms CsrTrousseFer / CsrTrousseRenforcee,
//   marqués CsrMarqueTrousse et rendus « esthétiques » (Tool.Aesthetic) : CompileToolStatistics les ignore, donc le métier
//   ne change pas (Occupation lit ToolStatistics), DropUnrelatedTools ne les lâche pas, et le sac ne compte pas comme un
//   objet porté (CanChopTrees lit l'inventaire, pas les accessoires).
// - Outils : clones de Accessories.Axe / Pick / Hammer (CsrHacheFer…, CsrMarteauRenforce), marqués CsrMarqueOutil, magiques
//   comme les originaux. Le jeu demande ses outils par clé (WorkNodeGenerator.Work → EquipMagicalTool, Interaction) ou par
//   gabarit (ToolNode.GoEquipBestToolOfType → SelectBestTool → HasTool → SpawnEquip) : chaque porte d'entrée remplace
//   l'outil d'origine par la variante du palier de l'ouvrier (0 = outil d'origine). HasTool(clé) répond pour « la bonne
//   variante » : un ouvrier qui prend ou rend une trousse change d'outil au geste suivant.
// - Râtelier : le jeu ne donne un kit que s'il est complet (HasFullKit) et propose sinon à l'ouvrier de vider le râtelier
//   (GoPickUpFrom). Postfixes : un ouvrier sans trousse, cliqué sur un râtelier qui en contient une, va la prendre
//   (GoEquipRackContent) ; GetKit renvoie alors la meilleure trousse seule pendant EquipRackContent.
// - Cadence : toutes les 0,25 s, la vitesse de l'Animator d'un porteur est multipliée par k quand son état de travail
//   (paramètre WorkState) est Axe (4) ou Pick (5), et Hammer (3) / Catapult (2) si AccelererConstruction ; remise à 1 dès
//   qu'il en sort. Les coups sont des événements d'animation (AnimationNodes.WaitForHit) : ils suivent la vitesse ; le
//   délai anti-doublon des événements (AnimationEvent.SleepDelay, AnimationEventBoard.NewEvent) est divisé par k.
// - Les objets C# (clones, recettes) sont toujours créés, pour les sauvegardes ; Activer ne coupe que l'effet et la
//   publication des recettes dans le Lua (au chargement d'une partie).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using Brix.Engine;
using Brix.External.Factories;
using Brix.External.Factories.Templates;
using Brix.Game.AI;
using Brix.Game.AI.Behaviors;
using Brix.Game.AI.Nodes;
using Brix.Game.Components;
using Brix.Game.Semantique;
using HarmonyLib;
using MoonSharp.Interpreter;
using UnityEngine;
using UnityEngine.Networking;
using CastleStoryRework.AI;

namespace CastleStoryRework.Logistique
{
    /// <summary>Marque des deux trousses d'outils (palier 1 = fer, 2 = renforcée).</summary>
    public class CsrMarqueTrousse : MonoBehaviour { public int Palier; }

    /// <summary>Marque des outils améliorés (Genre : 0 = hache, 1 = pioche, 2 = marteau).</summary>
    public class CsrMarqueOutil : MonoBehaviour { public int Palier; public int Genre; }

    public static class OutilsAmeliores
    {
        internal const int RecetteFer = 102, RecetteRenforcee = 103;
        static readonly string[] NomsTrousses = { null, "CsrTrousseFer", "CsrTrousseRenforcee" };
        // [genre, palier] ; palier 0 = outil d'origine
        static readonly string[,] NomsOutils =
        {
            { "Axe", "CsrHacheFer", "CsrHacheRenforcee" },
            { "Pick", "CsrPiocheFer", "CsrPiocheRenforcee" },
            { "Hammer", "CsrMarteauFer", "CsrMarteauRenforce" },
        };
        static readonly Color TeinteFer = new Color(0.62f, 0.66f, 0.72f);        // gris acier
        static readonly Color TeinteRenforcee = new Color(0.35f, 0.45f, 0.75f);  // acier bleui

        // états WorkState de l'Animator (Working.WorkStates)
        const int EtatCatapulte = 2, EtatMarteau = 3, EtatHache = 4, EtatPioche = 5;

        // ---------------------------------------------------------------- objets
        static bool _faits, _echec, _luaFait, _luaEchec;
        static string _fabriqueOutils;                                        // fabrique des outils d'origine (« Accessories »)
        static readonly Factory.AssetKey[] _clesTrousses = new Factory.AssetKey[3];
        static readonly Factory.AssetKey[,] _clesOutils = new Factory.AssetKey[3, 3];
        static readonly FactoryTemplate[,] _gabarits = new FactoryTemplate[3, 3];
        static readonly Dictionary<string, int> _codes = new Dictionary<string, int>();      // nom d'outil → genre * 3 + palier
        static readonly Dictionary<string, int> _paliersTrousses = new Dictionary<string, int>();
        static readonly Dictionary<string, Factory.AssetKey> _sources = new Dictionary<string, Factory.AssetKey>(); // clone → modèle
        static readonly Dictionary<Material, Material>[] _teintes = { null, new Dictionary<Material, Material>(), new Dictionary<Material, Material>() };
        static RecipeInfo _recetteFer, _recetteRenforcee;
        static Type _recipeEnum;

        // ---------------------------------------------------------------- état
        struct Sac { public int Brut; public bool Exclu; public float Expire; }
        static readonly Dictionary<Toolbag, Sac> _sacs = new Dictionary<Toolbag, Sac>();
        static readonly List<Toolbag> _sacsMorts = new List<Toolbag>();
        static bool _garde;                                                   // HasTool appelé par nous : réponse brute
        static Labor _laborEnCours;                                           // EquipRackContent en cours
        static int _cadreEnCours = -1;

        static float _prochainTick, _prochainRecensement, _prochaineVerif, _prochainJournal;
        static Locomotion4[] _locos = new Locomotion4[0];
        static Animator[] _anims = new Animator[0];
        static Labor[] _labors = new Labor[0];
        static AccessTools.FieldRef<Locomotion4, Animator> _animDe;
        static readonly int HashEtat = Animator.StringToHash("WorkState");
        static readonly Dictionary<Animator, int> _acceleres = new Dictionary<Animator, int>();
        static readonly List<Animator> _animsMorts = new List<Animator>();
        static readonly Dictionary<AnimationEventBoard, Animator> _animParPlanche = new Dictionary<AnimationEventBoard, Animator>();
        static readonly List<AnimationEventBoard> _planchesMortes = new List<AnimationEventBoard>();
        static FieldInfo _champListe, _champEvt, _champReveil;
        // ReviveTime lu et écrit sans boxing (le type ExhaustedEvent n'est pas public : méthodes dynamiques)
        static Func<object, float> _lireReveil;
        static Action<object, float> _ecrireReveil;
        static int _rechercheAuto;                                            // dans Knowledge._ClosestToolFrom_Test
        static Labor _rangeur;                                                // ToolNode.StoreToolsIn d'un porteur de trousse
        static int _cadreRangeur;                                             // image de ce rangement (garde si le postfix ne passe pas)
        static readonly Dictionary<int, int> _refusRangement = new Dictionary<int, int>();   // une ligne par ouvrier/râtelier/raison
        static bool _kitTrousseSeule;                                         // GetKit remplacé par la trousse seule (EquipRackContent en cours)
        // listes statiques privées de ToolRack (lues une fois)
        static List<Ressource> _armes, _accessoires, _chapeaux;
        static List<List<Ressource>> _classes;
        static Dictionary<CategorieOutil, List<Ressource>> _exclusivite;
        static bool _listesLues;
        static readonly List<GameObject> _horsTrousse = new List<GameObject>();
        static int _coups1, _coups2;

        static OutilsAmeliores()
        {
            for (int g = 0; g < 3; g++)
                for (int p = 1; p < 3; p++) _codes[NomsOutils[g, p]] = g * 3 + p;
            _paliersTrousses[NomsTrousses[1]] = 1;
            _paliersTrousses[NomsTrousses[2]] = 2;
        }

        static bool Activer { get { return Plugin.OutilsActiver != null && Plugin.OutilsActiver.Value; } }

        internal static float Multiplicateur(int palier)
        {
            if (palier <= 0) return 1f;
            if (palier == 1) return Mathf.Clamp(Plugin.MultiplicateurFer.Value, 1f, 3f);
            return Mathf.Clamp(Plugin.MultiplicateurRenforce.Value, 1f, 4f);
        }

        // ================================================================ patchs
        internal static void Init(Harmony h)
        {
            try
            {
                Type lc = AccessTools.TypeByName("Brix.Lua.LuaCrafting");
                var reg = lc == null ? null : AccessTools.Method(lc, "Register");
                if (reg == null) throw new Exception("LuaCrafting.Register introuvable");
                h.Patch(reg, postfix: new HarmonyMethod(typeof(OutilsAmeliores).GetMethod("RegisterPostfix")) { priority = Priority.Low });
                Plugin.Log.LogInfo("Patch OK : outils améliorés (recettes " + RecetteFer + " et " + RecetteRenforcee + ")");
            }
            catch (Exception e) { Plugin.Log.LogError("Outils améliorés : patch des recettes échoué : " + e.Message); }

            Patch(h, AccessTools.Method(typeof(Toolbag), "SelectBestTool"), null, "SelectBestToolPostfix", "choix des outils, SelectBestTool");
            Patch(h, AccessTools.Method(typeof(ToolNode), "SpawnEquip"), "SpawnEquipPrefix", null, "outil créé selon la trousse");
            Patch(h, AccessTools.Method(typeof(Toolbag), "EquipMagicalTool", new[] { typeof(Factory.AssetKey) }), "EquipMagicalToolPrefix", null, "outil équipé selon la trousse");
            Patch(h, AccessTools.Method(typeof(Toolbag), "UnequipTool", new[] { typeof(Factory.AssetKey) }), "UnequipToolPrefix", null, "outil rangé quelle que soit sa variante");
            Patch(h, AccessTools.Method(typeof(Toolbag), "HasTool", new[] { typeof(Factory.AssetKey) }), null, "HasToolPostfix", "outil porté selon la trousse");
            Patch(h, AccessTools.Method(typeof(Toolbag), "CompileToolStatistics"), null, "CompileToolStatisticsPostfix", "trousse relue à chaque changement d'équipement");
            Patch(h, AccessTools.Method(typeof(ToolRack), "GetContextualActionFor"), null, "ActionRatelierPostfix", "râtelier : prendre une trousse");
            Patch(h, AccessTools.Method(typeof(ToolRack), "GetContextualActionFor"), null, "RangerTroussePostfix", "râtelier : reposer sa trousse (clic droit)");
            Patch(h, AccessTools.Method(typeof(Recepteur), "HasRoomForAllOf", new[] { typeof(Toolbag) }), "PlaceTroussePrefix", null, "râtelier : seule la trousse compte pour la place");
            Patch(h, AccessTools.Method(typeof(ToolNode), "StoreToolsIn"), "RangementPrefix", "RangementPostfix", "râtelier : rangement de la trousse (trousse seule pour un ouvrier)");
            // 20/12 : journal de l'ordre de reposer la trousse (roue ou clic droit), une ligne par ordre
            Patch(h, AccessTools.Method(typeof(ToolNode), "GoStoreToolsInRack"), "OrdreRangementPrefix", null, "journal : ordre de reposer la trousse reçu");
            Type cmd = AccessTools.TypeByName("Brix.Game.Network.UNetContextualCmd");
            Patch(h, cmd == null ? null : AccessTools.Method(cmd, "CmdUnequipIntoRack"), "RoueRatelierPrefix", null, "journal : roue « ranger au râtelier » d'un porteur de trousse");
            Patch(h, cmd == null ? null : AccessTools.Method(cmd, "CmdUnequipAllTools"), "RoueToutLacherPrefix", null, "journal : roue « déséquiper » d'un porteur de trousse");
            // 20/12 : ordre de groupe vers un râtelier qui n'a de place que pour le premier arrivé (renvoi vers un autre râtelier)
            Type acteur = AccessTools.TypeByName("Brix.Input.ContextualOrders.ContextualActor");
            Patch(h, acteur == null ? null : AccessTools.Method(acteur, "SendOrder"), "OrdreJoueurPrefix", null, "râtelier : ordre « ranger au râtelier » du clic droit noté");
            // classe distincte : son __state ne doit pas écraser celui de RangementPrefix (même méthode StoreToolsIn)
            Patch(h, AccessTools.Method(typeof(ToolNode), "StoreToolsIn"), "RenvoiPrefix", "RenvoiPostfix", "râtelier plein à l'arrivée : renvoi vers un autre râtelier (ordre du joueur)", typeof(Renvoi));
            try
            {
                UnityEngine.SceneManagement.SceneManager.sceneLoaded += SceneChargee;
                Plugin.Log.LogInfo("Patch OK : outils améliorés (ordres du joueur oubliés au changement de scène)");
            }
            catch (Exception e) { Plugin.Log.LogError("Outils améliorés : SceneManager.sceneLoaded : " + e.Message); }
            Patch(h, AccessTools.Method(typeof(ToolRack), "StoreFromToolBag", new[] { typeof(GameObject) }), "DepotOutilPrefix", null, "râtelier : outils d'ouvrier gardés au rangement de la trousse");
            Patch(h, AccessTools.Method(typeof(ToolNode), "CanEquipRackContent"), null, "PeutPrendreTroussePostfix", "râtelier : trousse accessible à un ouvrier");
            Patch(h, AccessTools.Method(typeof(ToolNode), "EquipRackContent"), "PriseRatelierPrefix", "PriseRatelierPostfix", "râtelier : prise de la trousse, trousse reposée à la prise d'un kit de soldat");
            Patch(h, AccessTools.Method(typeof(ToolRack), "GetKit"), "GetKitPrefix", "GetKitPostfix", "râtelier : trousse hors des kits de soldat, trousse seule");
            Patch(h, AccessTools.Method(typeof(ToolRack), "HasFullKit"), null, "KitCompletPostfix", "râtelier : trousse hors des kits de soldat (HasFullKit)");
            Patch(h, AccessTools.Method(typeof(Brix.Game.AI.KnowledgeSpace.Knowledge), "_ClosestToolFrom_Test"), "RechercheAutoPrefix", "RechercheAutoPostfix", "râtelier : trousse réservée au clic du joueur");
            try
            {
                _affichages = AccessTools.Field(typeof(RecipeDisplay), "displays");
                if (_affichages == null || !_affichages.IsStatic) throw new Exception("RecipeDisplay.displays introuvable");
                Patch(h, AccessTools.Method(typeof(RecipeDisplay), "DisplayOf"), "DisplayOfPrefix", null, "affichage de la forge pour les trousses");
            }
            catch (Exception e) { Plugin.Log.LogError("Outils améliorés : affichage de la forge : " + e.Message); }
            try
            {
                _typeForge = AccessTools.TypeByName("Brix.Game.Components.Forge");
                _champInventaire = AccessTools.Field(typeof(CraftingStation), "inventory");
                _champPlafond = AccessTools.Field(typeof(CraftingInventory), "_resourceCap");
                _rafraichir = AccessTools.Method(typeof(CraftingInventory), "RefreshAmounts");
                _champDepot = AccessTools.Field(typeof(RecipeInfo), "DropOnCompletion");
                _champTravail = AccessTools.Field(typeof(Recipe), "work");
                if (_typeForge == null) throw new Exception("classe Forge introuvable");
                if (_champInventaire == null || _champPlafond == null || _rafraichir == null)
                    Plugin.Log.LogWarning("[Outils] forge : CraftingInventory illisible, plafond des ingrédients non relevé.");
                Patch(h, AccessTools.Method(typeof(CraftingStation), "Initialize"), null, "StationInitPostfix", "forge : place des ingrédients et des trousses");
                Patch(h, AccessTools.Method(_typeForge, "OnWorkStarted"), null, "ForgeTravailPostfix", "journal : début de fabrication d'une trousse");
                Patch(h, AccessTools.Method(typeof(CraftingLabor), "FinishRecipe"), "FinRecettePrefix", null, "journal : fin de fabrication d'une trousse");
            }
            catch (Exception e) { Plugin.Log.LogError("Outils améliorés : forge : " + e.Message); }
            try
            {
                _champListe = AccessTools.Field(typeof(AnimationEventBoard), "ExhaustionList");
                Type ee = AccessTools.Inner(typeof(AnimationEventBoard), "ExhaustedEvent");
                _champEvt = ee == null ? null : AccessTools.Field(ee, "Event");
                _champReveil = ee == null ? null : AccessTools.Field(ee, "ReviveTime");
                if (_champListe == null || _champEvt == null || _champReveil == null) throw new Exception("AnimationEventBoard.ExhaustionList illisible");
                AccesReveil(ee);
                _animDe = AccessTools.FieldRefAccess<Locomotion4, Animator>("animator");
                Patch(h, AccessTools.Method(typeof(AnimationEventBoard), "NewEvent"), null, "NouvelEvenementPostfix", "cadence de travail");
            }
            catch (Exception e) { Plugin.Log.LogError("Outils améliorés : cadence de travail : " + e.Message); }
        }

        // classe : celle qui déclare les méthodes du patch (OutilsAmeliores par défaut). HarmonyX range __state par classe
        // patchante : deux patchs d'une même méthode qui ont chacun un __state doivent venir de deux classes distinctes.
        static void Patch(Harmony h, MethodInfo m, string prefix, string postfix, string libelle, Type classe = null)
        {
            try
            {
                if (m == null) throw new Exception("méthode introuvable");
                if (classe == null) classe = typeof(OutilsAmeliores);
                h.Patch(m, prefix: prefix == null ? null : new HarmonyMethod(classe.GetMethod(prefix)),
                        postfix: postfix == null ? null : new HarmonyMethod(classe.GetMethod(postfix)));
                Plugin.Log.LogInfo("Patch OK : outils améliorés (" + libelle + ")");
            }
            catch (Exception e) { Plugin.Log.LogError("Outils améliorés : patch « " + libelle + " » échoué : " + e.Message); }
        }

        // ================================================================ affichage de la forge
        // RecipeDisplay.DisplayOf(clé) lit displays[clé] sans TryGetValue : une recette dont l'objet créé n'a pas d'affichage
        // (nos trousses, ou tout autre clone Csr) lève KeyNotFoundException à chaque changement de la forge (OnQueueChanged,
        // OnInventoryChanged). On prête l'affichage du modèle cloné (la sacoche pour les trousses) ; sinon null, que
        // DisplayObject tolère (rien d'affiché sur l'établi).
        static FieldInfo _affichages;
        static Dictionary<Factory.AssetKey, Func<RecipeDisplay, GameObject>> _dicoAffichages;
        static readonly HashSet<Factory.AssetKey> _affichagesSignales = new HashSet<Factory.AssetKey>();
        static bool _dicoEchec;   // dictionnaire introuvable ou d'un autre type : on laisse faire le jeu, sans relire

        public static bool DisplayOfPrefix(RecipeDisplay __instance, Factory.AssetKey __0, ref GameObject __result)
        {
            try
            {
                if (__0 == null) return true;
                if (_dicoEchec) return true;
                if (_dicoAffichages == null)
                {
                    _dicoAffichages = _affichages == null ? null : _affichages.GetValue(null) as Dictionary<Factory.AssetKey, Func<RecipeDisplay, GameObject>>;
                    if (_dicoAffichages == null)
                    {
                        _dicoEchec = true;
                        Plugin.Log.LogWarning("[Outils] affichage de forge : RecipeDisplay.displays absent ou d'un autre type, affichage du jeu laissé tel quel.");
                        return true;
                    }
                }
                if (_dicoAffichages.ContainsKey(__0)) return true;

                Func<RecipeDisplay, GameObject> f = null;
                Factory.AssetKey src;
                if (_sources.TryGetValue(__0.Name, out src) && src != null) _dicoAffichages.TryGetValue(src, out f);
                __result = f != null ? f(__instance) : null;
                if (_affichagesSignales.Add(__0))
                    Plugin.Log.LogInfo("[Outils] affichage de forge pour " + __0 + " : " +
                                       (f != null ? "celui du modèle " + src : "aucun (rien posé sur l'établi)") + ".");
                return false;
            }
            catch (Exception e)
            {
                if (_affichagesSignales.Add(__0)) Plugin.Log.LogWarning("[Outils] affichage de forge pour " + __0 + " : " + e.Message);
                __result = null;
                return false;
            }
        }

        // ================================================================ forge : place des ingrédients et de la trousse
        // 0.1.2 (retour du 18/12 : « la trousse d'outils n'a pas l'air de se fabriquer » ; journal : recette 240 en file à la
        // forge, aucune fabrication, aucune erreur). La forge d'origine ne connaît que le fer (KnightKit, Cog) : sa capacité
        // (Recepteur.BaseCapacity) ne prévoit ni planches ni engrenage, et le plafond des ingrédients à aller chercher est
        // figé à sa création (CraftingInventory._resourceCap = plus grande quantité de ressource de la capacité, puis CapAt).
        // Or le jeu ne fait travailler un ouvrier que si tous les ingrédients sont dans la station et que le produit y a sa
        // place ou est posé à côté (CraftingStation.NeedsWork → Recipe.HasIngredientsIn, puis DropOnCompletion ou
        // Recepteur.HasRoomFor(Creates)) : les planches (et l'engrenage, et le 3e/4e lingot de la trousse renforcée) ne
        // pouvaient jamais être livrés, la recette restait en file sans opérateur. Même cause que la fournaise magique.
        // Correctif : chaque forge (CraftingStation.Initialize, puis revérifiée toutes les 5 s) accepte fer 4, engrenage 1,
        // planches 2 et plusieurs ressources à la fois ; le plafond des ingrédients est relevé. Activer = false : forges et
        // recettes remises comme à l'origine.
        // Retour suivant (18/12 : « le kit est fabriqué mais n'est pas visible et pas entreposé dans les râteliers » ; journal :
        // « fin de fabrication … posée à côté de la forge ») : une trousse posée au sol (DropOnCompletion → Recipe.DropAll →
        // Recepteur.ScatterObjects) est une sacoche hors de tout porteur ou râtelier, sans rendu, et aucun ouvrier ne ramasse
        // un accessoire au sol : elle était perdue. Correctif : la trousse reste dans la forge (DropOnCompletion d'origine,
        // faux), comme les pièces du kit de chevalier, puis elle est mise au râtelier (SortirTrousses) ; la forge reçoit, si sa
        // capacité ne la prévoit pas déjà (HasBaseRoomFor), les adjectifs non ressources de la trousse (quantité 1).
        static Type _typeForge;
        static FieldInfo _champInventaire, _champPlafond, _champDepot, _champTravail;
        static MethodInfo _rafraichir;
        static readonly List<CraftingStation> _forges = new List<CraftingStation>();
        static readonly HashSet<CraftingStation> _forgesPretes = new HashSet<CraftingStation>();

        // capacité d'origine de chaque forge, prise avant la première modification
        sealed class Origine { public Description Capacite; public bool Multiple; public int Plafond = -1; public bool Modifiee; }
        static readonly Dictionary<CraftingStation, Origine> _origines = new Dictionary<CraftingStation, Origine>();
        static bool _forgeDetaillee, _depotOrigine;
        static int _depotEtat = -1;   // -1 inconnu, 0 valeur d'origine, 1 trousse gardée dans la forge
        static bool _placeSignalee;
        static int _forgesAjustees, _forgesRemises;
        static Recipe _dernierDebut;
        static int _lignesTrousse;
        const int MaxLignesTrousse = 40;

        struct Attente { public float Depuis; public int Signature; public string Dernier; public float Prochain; }
        static readonly Dictionary<CraftingStation, Attente> _attentes = new Dictionary<CraftingStation, Attente>();
        static readonly List<CraftingStation> _forgesMortes = new List<CraftingStation>();
        static Description _ingrFer, _ingrRenforcee;
        const float DelaiBlocage = 60f;     // s sans progrès avant de journaliser la raison
        const float RappelBlocage = 300f;   // puis réexamen toutes les 5 min (une raison inchangée n'est pas répétée)

        static void JournalTrousse(string m)
        {
            if (_lignesTrousse > MaxLignesTrousse) return;
            _lignesTrousse++;
            if (_lignesTrousse > MaxLignesTrousse) { Plugin.Log.LogInfo("[Outils] journal des trousses plafonné à " + MaxLignesTrousse + " lignes : lignes suivantes tues."); return; }
            Plugin.Log.LogInfo(m);
        }

        static bool EstTrousse(RecipeInfo i)
        {
            if (i == null) return false;
            return (_recetteFer != null && i.id == _recetteFer.id) || (_recetteRenforcee != null && i.id == _recetteRenforcee.id);
        }

        static string NomTrousse(RecipeInfo i)
        {
            return (_recetteRenforcee != null && i.id == _recetteRenforcee.id ? "trousse d'outils renforcés" : "trousse d'outils de fer") + " (recette n° " + i.id + ")";
        }

        static string Texte(Description d)
        {
            return d == null ? "?" : d.GetPrintableDescription().Replace("\n", ", ").Replace("Brix.Game.AI.", "");
        }

        public static void StationInitPostfix(object __instance)
        {
            try
            {
                CraftingStation cs = __instance as CraftingStation;
                if (cs == null || _typeForge == null || !_typeForge.IsInstanceOfType(cs)) return;
                if (!_forges.Contains(cs)) _forges.Add(cs);
                _forgesPretes.Remove(cs);   // objet du pool réinitialisé : capacité revérifiée
                if (!Activer) RemettreForge(cs);
                else if (_faits) AjusterForge(cs);   // sinon dans 5 s (Forges), une fois les trousses clonées
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Outils] forge (initialisation) : " + e.Message); }
        }

        static bool Assurer(Description b, Adjectif adj, int qte, ref string avant)
        {
            if (adj == null || b.Value(adj) >= qte) return false;
            if (avant == null) avant = Texte(b);
            return Fabrique.DescSet(b, adj, qte);
        }

        // idempotent : sans effet sur une forge déjà prête
        static void AjusterForge(CraftingStation cs)
        {
            if (cs == null || _forgesPretes.Contains(cs)) return;
            Recepteur r = cs.recepteur;
            if (r == null || r.BaseCapacity == null) return;
            Description b = r.BaseCapacity;
            Origine o;
            if (!_origines.TryGetValue(cs, out o))
            {
                o = new Origine { Capacite = b.Clone(), Multiple = r.AcceptMultipleResourceType };
                object inv = _champInventaire != null && _champPlafond != null ? _champInventaire.GetValue(cs) : null;
                if (inv != null) o.Plafond = (int)_champPlafond.GetValue(inv);
                _origines[cs] = o;
            }
            string avant = null;
            bool change = Assurer(b, Adjectif.iron, 4, ref avant);
            change |= Assurer(b, Adjectif.cog, 1, ref avant);
            change |= Assurer(b, Adjectif.plankBlock, 2, ref avant);
            change |= PlaceTrousses(r, b, ref avant);
            bool multiple = !r.AcceptMultipleResourceType;
            if (multiple) { if (avant == null) avant = Texte(b); r.AcceptMultipleResourceType = true; change = true; }
            if (change)
            {
                o.Modifiee = true;
                r.ResetDescriptions();
                RelirePlafond(cs, b);
            }
            _forgesPretes.Add(cs);
            if (!change) return;
            _forgesAjustees++;
            if (_forgeDetaillee) return;
            _forgeDetaillee = true;
            Plugin.Log.LogInfo("[Outils] forge « " + cs.gameObject.name + " » : accepte maintenant les ingrédients des trousses (fer 4, engrenage 1, planches 2" +
                               (multiple ? ", plusieurs ressources à la fois" : "") + ")" +
                               (_depotEtat == 1 ? " ; la trousse finie est mise au râtelier le plus proche" : "") +
                               ". Capacité avant [" + avant + "], après [" + Texte(b) + "].");
        }

        // place d'une trousse finie dans la forge (NeedsWork demande Recepteur.HasRoomFor(Creates) quand rien n'est posé à côté)
        static bool PlaceTrousses(Recepteur r, Description b, ref string avant)
        {
            bool change = false;
            for (int p = 1; p < 3; p++)
            {
                Factory.AssetKey k = _clesTrousses[p];
                if (k == null || !Factory.Exist(k) || r.HasBaseRoomFor(k)) continue;
                IDescriptor d = Factory.Peek(k).GetComponent<Apparence>() as IDescriptor;
                if (d == null || d.Description == null) continue;
                foreach (KeyValuePair<Type, Adjectif> kv in d.Description.DicoAdjectif)
                    if (kv.Value != null && !(kv.Value is Ressource) && kv.Value.quantifiable != null)
                        change |= Assurer(b, kv.Value, 1, ref avant);
                if (!_placeSignalee)
                {
                    _placeSignalee = true;
                    Plugin.Log.LogInfo("[Outils] forge : la trousse [" + Texte(d.Description) + "] n'avait pas sa place dans la forge (capacité [" +
                                       (avant ?? Texte(b)) + "]) : adjectifs ajoutés à la capacité.");
                }
            }
            return change;
        }

        // Activer = false : capacité, ressources multiples et plafond d'origine remis (seulement si on les avait changés)
        static void RemettreForge(CraftingStation cs)
        {
            _forgesPretes.Remove(cs);
            Origine o;
            if (cs == null || !_origines.TryGetValue(cs, out o) || !o.Modifiee) return;
            o.Modifiee = false;
            Recepteur r = cs.recepteur;
            if (r == null || r.BaseCapacity == null) return;
            r.BaseCapacity.CopyFrom(o.Capacite);
            if (r.AcceptMultipleResourceType != o.Multiple) r.AcceptMultipleResourceType = o.Multiple;
            r.ResetDescriptions();
            object inv = _champInventaire != null && _champPlafond != null && o.Plafond >= 0 ? _champInventaire.GetValue(cs) : null;
            if (inv != null)
            {
                _champPlafond.SetValue(inv, o.Plafond);
                if (_rafraichir != null) _rafraichir.Invoke(inv, null);
            }
            _forgesRemises++;
            if (_forgesRemises == 1) Plugin.Log.LogInfo("[Outils] forge « " + cs.gameObject.name + " » remise comme à l'origine (Activer = false) : accepte [" + Texte(r.BaseCapacity) + "].");
        }

        // trousse gardée dans la forge (jamais posée au sol, où elle serait invisible et perdue) ; valeur d'origine si Activer = false
        static void AppliquerDepot(bool actif)
        {
            if (_champDepot == null || _recetteFer == null || _recetteRenforcee == null) return;
            int voulu = actif ? 1 : 0;
            if (_depotEtat == voulu) return;
            try
            {
                if (_depotEtat < 0) _depotOrigine = _recetteFer.DropOnCompletion;
                bool v = !actif && _depotOrigine;
                _champDepot.SetValue(_recetteFer, v);
                _champDepot.SetValue(_recetteRenforcee, v);
                _depotEtat = voulu;
            }
            catch (Exception e)
            {
                _depotEtat = voulu;   // pas de nouvel essai toutes les 5 s
                Plugin.Log.LogWarning("[Outils] forge : réglage du dépôt de la trousse à côté de la forge impossible : " + e.Message);
            }
        }

        // CraftingInventory._resourceCap est calculé une fois, à la création de la station
        static void RelirePlafond(CraftingStation cs, Description b)
        {
            if (_champInventaire == null || _champPlafond == null || _rafraichir == null) return;
            object inv = _champInventaire.GetValue(cs);
            if (inv == null) return;
            int max = 0;
            foreach (KeyValuePair<Type, Adjectif> kv in b.DicoAdjectif)
                if (kv.Value is Ressource && kv.Value.quantifiable.valeur > max) max = kv.Value.quantifiable.valeur;
            if ((int)_champPlafond.GetValue(inv) >= max) return;
            _champPlafond.SetValue(inv, max);
            _rafraichir.Invoke(inv, null);
        }

        public static void ForgeTravailPostfix(object __instance)
        {
            try
            {
                CraftingStation cs = __instance as CraftingStation;
                Recipe cur = cs == null ? null : cs.CurrentRecipe;
                if (cur == null || !EstTrousse(cur.Info) || ReferenceEquals(cur, _dernierDebut)) return;
                _dernierDebut = cur;
                _attentes.Remove(cs);
                Labor op = cs.Operator;
                JournalTrousse("[Outils] forge « " + cs.gameObject.name + " » : début de fabrication d'une " + NomTrousse(cur.Info) +
                               ", ouvrier " + (op == null ? "?" : op.gameObject.name) + ".");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Outils] journal (début de trousse) : " + e.Message); }
        }

        public static void FinRecettePrefix(CraftingLabor __instance, Recipe __0)
        {
            try
            {
                if (__0 == null || !EstTrousse(__0.Info)) return;
                if (ReferenceEquals(__0, _dernierDebut)) _dernierDebut = null;   // le pool de Recipe réutilise les objets
                JournalTrousse("[Outils] forge « " + __instance.gameObject.name + " » : fin de fabrication d'une " + NomTrousse(__0.Info) +
                               (__0.DropOnCompletion ? ", posée à côté de la forge" : ", rangée dans la forge (elle sera mise au râtelier le plus proche)") +
                               (__instance.LoopRecipe ? ", recette relancée (en boucle)" : "") + ".");
                CraftingStation cs = __instance.GetComponent<CraftingStation>();
                if (cs != null) _attentes.Remove(cs);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Outils] journal (fin de trousse) : " + e.Message); }
        }

        // toutes les 5 s : forges revérifiées, et raison journalisée si une trousse en file ne progresse plus depuis 60 s
        static void Forges(float now)
        {
            if (_faits) AppliquerDepot(Activer);
            _forgesMortes.Clear();
            for (int i = _forges.Count - 1; i >= 0; i--)
            {
                CraftingStation cs = _forges[i];
                if (cs == null) { _forges.RemoveAt(i); continue; }
                try
                {
                    if (!Activer) RemettreForge(cs);
                    else if (_faits) AjusterForge(cs);
                    SurveillerForge(cs, now);
                    if (Activer) SortirTrousses(cs, now);
                }
                catch (Exception e) { Plugin.Log.LogWarning("[Outils] forge « " + cs.name + " » : " + e.Message); }
            }
            foreach (CraftingStation cs in _forgesPretes) if (cs == null) _forgesMortes.Add(cs);
            foreach (CraftingStation cs in _attentes.Keys) if (cs == null) _forgesMortes.Add(cs);
            foreach (CraftingStation cs in _origines.Keys) if (cs == null) _forgesMortes.Add(cs);
            foreach (CraftingStation cs in _sortieProchaine.Keys) if (cs == null) _forgesMortes.Add(cs);
            for (int i = 0; i < _forgesMortes.Count; i++) { _forgesPretes.Remove(_forgesMortes[i]); _attentes.Remove(_forgesMortes[i]); _origines.Remove(_forgesMortes[i]); _sortieProchaine.Remove(_forgesMortes[i]); }
            _forgesMortes.Clear();
        }

        static void SurveillerForge(CraftingStation cs, float now)
        {
            if (!NetworkServer.active) return;   // la fabrication se décide chez l'hôte
            Recipe cur = cs.CurrentRecipe;
            RecipeInfo info = cur != null ? cur.Info : cs.FirstRecipe;
            if (!EstTrousse(info)) { _attentes.Remove(cs); return; }
            Recepteur r = cs.recepteur;
            if (r == null) return;
            Description ingr = Ingredients(info);
            Description contenu = r.ContentDescription;
            int sig = cur == null ? -1 : (_champTravail != null ? (int)_champTravail.GetValue(cur) : 0);
            foreach (KeyValuePair<Type, Adjectif> kv in ingr.DicoAdjectif) sig = sig * 31 + contenu.Value(kv.Value);
            Attente a;
            if (!_attentes.TryGetValue(cs, out a) || a.Signature != sig) { _attentes[cs] = new Attente { Depuis = now, Signature = sig, Dernier = a.Dernier, Prochain = 0f }; return; }
            if (now - a.Depuis < DelaiBlocage || now < a.Prochain) return;

            string manque = "";
            foreach (KeyValuePair<Type, Adjectif> kv in ingr.DicoAdjectif)
            {
                int a2 = contenu.Value(kv.Value), voulu = kv.Value.quantifiable.valeur;
                if (a2 < voulu) manque += (manque.Length > 0 ? ", " : "") + kv.Key.Name + " " + a2 + "/" + voulu;
            }
            bool place = info.DropOnCompletion || r.HasRoomFor(info.Creates);
            Description chercher = null;
            try { chercher = cs.StuffToFetch(); } catch { }
            Labor op = cs.Operator;
            string raison = (cur == null ? "recette en file mais pas commencée" : "recette commencée, plus de progrès") +
                            (manque.Length > 0 ? " ; ingrédients manquants dans la forge : " + manque : " ; ingrédients complets") +
                            (place ? "" : " ; pas de place pour le produit") +
                            " ; à chercher [" + (chercher == null ? "rien" : Texte(chercher)) + "]" +
                            " ; opérateur " + (op == null ? "aucun" : op.gameObject.name) +
                            " ; accepte [" + Texte(r.CurrentCapacity) + "]" +
                            " ; contient [" + Texte(r.ContentDescription) + "]";
            a.Prochain = now + RappelBlocage;
            if (raison != a.Dernier)
            {
                a.Dernier = raison;
                JournalTrousse("[Outils] forge « " + cs.gameObject.name + " » : la " + NomTrousse(info) + " ne peut pas démarrer depuis " +
                               Mathf.RoundToInt(now - a.Depuis) + " s (" + raison + ").");
            }
            _attentes[cs] = a;
        }

        // 0.1.2 (retour du 18/12 : « aucun kit ne sort de la forge » ; journal : trousse renforcée bloquée, « pas de place
        // pour le produit », capacité Outil -> 0) : la trousse finie reste dans la forge (voir plus haut), mais aucun
        // ouvrier ne l'en sort pour la porter au râtelier ; elle occupe la seule place d'outil de la forge et bloque la
        // trousse suivante. Correctif : chez l'hôte, toutes les 5 s, une trousse présente dans une forge est rangée
        // directement dans le râtelier de la même colonie le plus proche qui a de la place (changement de parent,
        // synchronisé par le GenericParentTracker du jeu). Sans râtelier libre, elle reste dans la forge (raison
        // journalisée, nouvel essai toutes les 30 s).
        static readonly List<GameObject> _aSortir = new List<GameObject>();
        static readonly Dictionary<CraftingStation, float> _sortieProchaine = new Dictionary<CraftingStation, float>();
        static int _sortiesJournal;
        static bool _sansRatelierSignale;
        const float RappelSortie = 30f;

        static void SortirTrousses(CraftingStation cs, float now)
        {
            if (!NetworkServer.active) return;
            Recepteur r = cs.recepteur;
            if (r == null || r.StoredItems == null || r.StoredItems.Count == 0) return;
            float t;
            if (_sortieProchaine.TryGetValue(cs, out t) && now < t) return;
            _aSortir.Clear();
            foreach (IDescriptor d in r.StoredItems)
                if (d != null && d.GameObject != null && EstTrousse(d)) _aSortir.Add(d.GameObject);
            if (_aSortir.Count == 0) { _sortieProchaine.Remove(cs); return; }
            ToolRack[] rateliers = UnityEngine.Object.FindObjectsOfType<ToolRack>();
            object fac = Brouette.FactionDe(cs.gameObject);
            Vector3 pos = cs.transform.position;
            bool reste = false, sortie = false;
            for (int i = 0; i < _aSortir.Count; i++)
            {
                GameObject go = _aSortir[i];
                IDescriptor d = go.GetComponent<IDescriptor>();
                ToolRack best = null; float bd = float.MaxValue; int vus = 0;
                foreach (ToolRack tr in rateliers)
                {
                    if (tr == null || !tr.isActiveAndEnabled || tr.recepteur == null) continue;
                    if (!Equals(Brouette.FactionDe(tr.gameObject), fac)) continue;   // forge sans colonie lue : râteliers sans colonie seulement
                    vus++;
                    if (!tr.recepteur.HasRoomFor(d)) continue;
                    float dist = (tr.transform.position - pos).sqrMagnitude;
                    if (dist < bd) { bd = dist; best = tr; }
                }
                if (best == null)
                {
                    reste = true;
                    if (!_sansRatelierSignale)
                    {
                        _sansRatelierSignale = true;
                        Plugin.Log.LogInfo("[Outils] forge « " + cs.gameObject.name + " » : " + go.name + " reste dans la forge, " +
                                           (vus == 0 ? "aucun râtelier dans la colonie" : "aucun des " + vus + " râteliers n'a de place") +
                                           " (nouvel essai toutes les " + (int)RappelSortie + " s).");
                    }
                    continue;
                }
                best.recepteur.AddObject(go, false);
                _sansRatelierSignale = false;
                sortie = true;
                if (_sortiesJournal++ < MaxLignesTrousse)
                    Plugin.Log.LogInfo("[Outils] forge « " + cs.gameObject.name + " » : " + go.name + " rangée dans le râtelier « " + best.gameObject.name +
                                       " » (" + Mathf.RoundToInt(Mathf.Sqrt(bd)) + " m).");
                // une seule par passage : la place du râtelier n'est peut-être comptée qu'au suivi du changement de parent
                if (i < _aSortir.Count - 1) reste = true;
                break;
            }
            _aSortir.Clear();
            // une trousse sortie : la suivante au prochain passage (5 s) ; aucune : nouvel essai dans 30 s
            if (reste && !sortie) _sortieProchaine[cs] = now + RappelSortie; else _sortieProchaine.Remove(cs);
        }

        static Description Ingredients(RecipeInfo info)
        {
            bool renf = _recetteRenforcee != null && info.id == _recetteRenforcee.id;
            Description d = renf ? _ingrRenforcee : _ingrFer;
            if (d != null) return d;
            d = new Description();
            info.AddTo(d);
            if (renf) _ingrRenforcee = d; else _ingrFer = d;
            return d;
        }

        // ================================================================ clones et recettes
        static void EnsureClones()
        {
            if (_faits || _echec) return;
            if (CookBook.Sachel == null || CookBook.Sword == null) return;
            Factory.AssetKey sac = CookBook.Sachel.Creates;
            if (sac == null || !Factory.Exist(sac)) return;
            Factory.AssetKey[] orig = { Accessories.Axe, Accessories.Pick, Accessories.Hammer };
            for (int g = 0; g < 3; g++) if (orig[g] == null || !Factory.Exist(orig[g])) return;
            try
            {
                _fabriqueOutils = orig[0].Factory;
                int trousses = 0, outils = 0;
                for (int p = 1; p < 3; p++)
                {
                    _clesTrousses[p] = Cloner(sac, NomsTrousses[p], p, -1);
                    if (_clesTrousses[p] != null) trousses++;
                }
                for (int g = 0; g < 3; g++)
                {
                    _clesOutils[g, 0] = orig[g];
                    for (int p = 1; p < 3; p++)
                    {
                        _clesOutils[g, p] = Cloner(orig[g], NomsOutils[g, p], p, g);
                        if (_clesOutils[g, p] != null) outils++;
                    }
                }
                if (trousses < 2 || outils < 6)
                {
                    _echec = true;
                    Plugin.Log.LogError("[Outils] clonage incomplet : " + trousses + " trousse(s), " + outils + " outil(s) sur 2 et 6.");
                    return;
                }
                _recetteFer = Recette(1, _clesTrousses[1]);
                _recetteRenforcee = Recette(2, _clesTrousses[2]);
                Array.Clear(_gabarits, 0, _gabarits.Length);
                _faits = true;
                AppliquerDepot(Activer);   // trousse gardée dans la forge
                Plugin.Log.LogInfo("[Outils] clones créés : " + trousses + " trousses, " + outils + " outils (trousses depuis " + sac +
                                   ") ; recettes C# n° " + _recetteFer.id + " et " + _recetteRenforcee.id + ".");
            }
            catch (Exception e) { _echec = true; Plugin.Log.LogError("[Outils] clonage : " + e); }
        }

        static Factory.AssetKey Cloner(Factory.AssetKey src, string nom, int palier, int genre)
        {
            Factory f = Fabrique.FindFactory(src.Factory);
            if (f == null) return null;
            var k = new Factory.AssetKey(src.Factory, nom);
            if (!Factory.Exist(k))
            {
                GameObject go = UnityEngine.Object.Instantiate(Factory.Peek(src));
                go.name = nom;
                if (genre < 0)
                {
                    go.AddComponent<CsrMarqueTrousse>().Palier = palier;
                    // esthétique : ni statistique d'outil (métier inchangé), ni lâchée par DropUnrelatedTools
                    Tool t = go.GetComponentInChildren<Tool>(true);
                    if (t != null) t.Aesthetic = true;
                    else Plugin.Log.LogWarning("[Outils] " + nom + " : pas de composant Tool, la trousse pourrait compter comme un outil.");
                    PlacerTrousse(go, nom);
                }
                else
                {
                    var m = go.AddComponent<CsrMarqueOutil>();
                    m.Palier = palier; m.Genre = genre;
                }
                try { Teinter(go, palier); }
                catch (Exception e) { Plugin.Log.LogWarning("[Outils] teinte de " + nom + " : " + e.Message + " (apparence du modèle gardée)"); }
                Fabrique.Retag(go, f.name);
                Fabrique.AssurerApparence(go, Factory.Peek(src));
                k = f.AddAsset<CloneTemplate>(go);
                Fabrique.EnsurePool(k);
                if (go.GetComponent<NetworkIdentity>() != null) Fabrique.FixNetworkId(go, k);
                FactoryRegistrator.RegisterFactory(f);
            }
            _sources[nom] = src;
            return k;
        }

        // Retour du 18/12 : un porteur de trousse qui mine avait la pose du sac (main sur l'épaule) sans sac visible.
        // Le sac de portage (Accessories.Bag, Interaction.UpdateCarrying → Toolbag.EquipMagicalTool) n'est équipé que si
        // son emplacement n'a pas de « vrai » outil (HasRealToolAt) : la trousse, copie non magique de la sacoche, occupe
        // ce même emplacement, donc le sac est refusé alors que la pose (CarryMode) est réglée. La trousse est accrochée
        // ailleurs : réglé sur le modèle cloné, donc identique chez tous les joueurs et dans les sauvegardes.
        static readonly Slot[] EmplacementsTrousse = { Slot.Front, Slot.Neck, Slot.LeftFoot };

        static void PlacerTrousse(GameObject go, string nom)
        {
            Grip g = go.GetComponentInChildren<Grip>(true);
            if (g == null) { Plugin.Log.LogWarning("[Outils] " + nom + " : pas de Grip, emplacement inchangé."); return; }
            var pris = new HashSet<Slot> { Slot.RightHand, Slot.Invalid };
            var noms = new List<string>();
            // sac de portage et objets tenus (Accessories.Held*) : emplacements à laisser libres
            foreach (FieldInfo f in typeof(Accessories).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (f.FieldType != typeof(Factory.AssetKey) || (f.Name != "Bag" && !f.Name.StartsWith("Held"))) continue;
                try
                {
                    var cle = (Factory.AssetKey)f.GetValue(null);
                    if (cle == null || !Factory.Exist(cle)) continue;
                    GameObject p = Factory.Peek(cle);
                    Grip pg = p == null ? null : p.GetComponentInChildren<Grip>(true);
                    if (pg == null) continue;
                    if (pris.Add(pg.PropSlot) || f.Name == "Bag") noms.Add(f.Name + " " + pg.PropSlot);
                }
                catch (Exception) { }
            }
            Slot avant = g.PropSlot;
            if (!pris.Contains(avant))
            {
                Plugin.Log.LogInfo("[Outils] " + nom + " : emplacement " + avant + " gardé (portage : " + string.Join(", ", noms.ToArray()) + ").");
                return;
            }
            foreach (Slot s in EmplacementsTrousse)
            {
                if (pris.Contains(s)) continue;
                g.PropSlot = s;
                Plugin.Log.LogInfo("[Outils] " + nom + " : emplacement " + avant + " → " + s + ", pour laisser la place au sac de portage (" +
                                   string.Join(", ", noms.ToArray()) + ").");
                return;
            }
            Plugin.Log.LogWarning("[Outils] " + nom + " : aucun emplacement libre, " + avant + " gardé : le sac de portage peut rester invisible (" +
                                  string.Join(", ", noms.ToArray()) + ").");
        }

        static void Teinter(GameObject go, int palier)
        {
            Color c = palier == 1 ? TeinteFer : TeinteRenforcee;
            Dictionary<Material, Material> cache = _teintes[palier];
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material s = mats[i];
                    if (s == null) continue;
                    Material t;
                    if (!cache.TryGetValue(s, out t) || t == null)
                    {
                        t = new Material(s) { name = s.name + "_Csr" + palier };
                        if (t.HasProperty("_Color")) t.color = c;
                        cache[s] = t;
                    }
                    mats[i] = t;
                }
                r.sharedMaterials = mats;
            }
        }

        // coûts fixés (fiche § 3.2) : partagés entre joueurs, pas de réglage
        static RecipeInfo Recette(int palier, Factory.AssetKey cree)
        {
            RecipeInfo modele = CookBook.Sword;
            var rm = new RecipeMaker();
            rm.Heat = modele.heat; rm.Work = palier == 1 ? 6 : 10; rm.Creates = cree; rm.QteCreated = 1;
            rm.Icon = CookBook.Sachel.icon; rm.Drawing = CookBook.Sachel.drawing; rm.DropOnCompletion = modele.DropOnCompletion;
            rm = rm.With(Adjectif.iron, palier == 1 ? 2 : 4) ?? rm;
            if (palier == 2) rm = rm.With(Adjectif.cog, 1) ?? rm;
            rm = rm.With(Adjectif.plankBlock, 2) ?? rm;
            // identifiant stable (245 / 240) : le même d'une partie et d'une configuration de plugins à l'autre
            return Fabrique.RecetteStable(rm, Fabrique.IdRecetteStable(palier == 1 ? RecetteFer : RecetteRenforcee, 0), palier == 1 ? "trousse de fer" : "trousse renforcée");
        }

        // fabrique recréée (chargement d'une partie) : clones disparus refaits ; les recettes gardent leurs clés
        static void VerifierClones()
        {
            int refaits = 0;
            for (int p = 1; p < 3; p++)
            {
                if (_clesTrousses[p] != null && !Factory.Exist(_clesTrousses[p]) && Refaire(NomsTrousses[p], p, -1)) refaits++;
                for (int g = 0; g < 3; g++)
                    if (_clesOutils[g, p] != null && !Factory.Exist(_clesOutils[g, p]) && Refaire(NomsOutils[g, p], p, g)) refaits++;
            }
            if (refaits == 0) return;
            Array.Clear(_gabarits, 0, _gabarits.Length);
            Plugin.Log.LogInfo("[Outils] clones refaits : " + refaits);
        }

        static bool Refaire(string nom, int palier, int genre)
        {
            Factory.AssetKey src;
            if (!_sources.TryGetValue(nom, out src) || src == null || !Factory.Exist(src)) return false;
            try { return Cloner(src, nom, palier, genre) != null; }
            catch (Exception e) { Plugin.Log.LogWarning("[Outils] " + nom + " non refait : " + e.Message); return false; }
        }

        // ================================================================ Lua (recettes 102 et 103)
        public static void RegisterPostfix(object[] __args)
        {
            try
            {
                EnsureClones();
                MapLua();
                Script script = __args != null && __args.Length > 0 ? __args[0] as Script : null;
                if (script == null || !_luaFait) return;
                // infobulle : multiplicateur du réglage, relu à chaque affichage
                script.Globals.Set("CsrTexteTrousse", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    string t = a.Count > 0 && a[0].Type == DataType.String ? a[0].String : "";
                    int p = a.Count > 1 && a[1].Type == DataType.Number ? (int)a[1].Number : 1;
                    float k = Mathf.Round(Multiplicateur(p) * 10f) / 10f;
                    string en = k.ToString("0.#", CultureInfo.InvariantCulture);
                    return DynValue.NewString(t.Replace("{k,}", en.Replace('.', ',')).Replace("{k}", en));
                }));
                if (!Activer) { Plugin.Log.LogInfo("[Outils] recettes " + RecetteFer + " et " + RecetteRenforcee + " non publiées : Activer = false."); return; }
                if (Superpositions.Sauter("Outils améliorés : recettes Lua")) return;
                DynValue v1 = AddEnum(script, "Recipe", "CsrTrousseFer", RecetteFer, _recipeEnum);
                DynValue v2 = AddEnum(script, "Recipe", "CsrTrousseRenforcee", RecetteRenforcee, _recipeEnum);
                script.Globals.Set("CsrRecipeTrousseFer", v1);
                script.Globals.Set("CsrRecipeTrousseRenforcee", v2);
                Plugin.Log.LogInfo("[Outils] recettes " + RecetteFer + " et " + RecetteRenforcee + " ajoutées à la forge" +
                                   (v1.Type == DataType.UserData && v2.Type == DataType.UserData ? "." : " (valeurs " + v1.Type + " / " + v2.Type + " : à vérifier)."));
            }
            catch (Exception e) { Plugin.Log.LogError("[Outils] publication des recettes : " + e); }
        }

        // tables C# du jeu : n° Lua → recette, et sens inverse ; toujours, pour les sauvegardes
        static void MapLua()
        {
            if (_luaFait || _luaEchec || !_faits) return;
            try
            {
                Type lc = AccessTools.TypeByName("Brix.Lua.LuaCrafting");
                object map = AccessTools.Field(lc, "_luaRecipeToRecipeInfo").GetValue(null);
                if (map == null) return;
                Type[] ga = map.GetType().GetGenericArguments();
                if (ga.Length < 2) { _luaEchec = true; Plugin.Log.LogWarning("[Outils] table des recettes : forme inconnue " + map.GetType()); return; }
                _recipeEnum = ga[0];
                var back = AccessTools.Field(lc, "_recipeInfoToLuaRecipe").GetValue(null) as IDictionary;
                Relier(map, back, ga[0], ga[1], RecetteFer, _recetteFer);
                Relier(map, back, ga[0], ga[1], RecetteRenforcee, _recetteRenforcee);
                _luaFait = true;
                Plugin.Log.LogInfo("[Outils] recettes n° " + RecetteFer + " et " + RecetteRenforcee + " reliées aux recettes C#.");
            }
            catch (Exception e) { _luaEchec = true; Plugin.Log.LogError("[Outils] tables des recettes : " + e); }
        }

        static void Relier(object map, IDictionary back, Type keyType, Type listType, int id, RecipeInfo r)
        {
            object key = keyType.IsEnum ? Enum.ToObject(keyType, id) : Convert.ChangeType(id, keyType);
            var dict = map as IDictionary;
            if (dict != null && dict.Contains(key)) return;
            object list = Activator.CreateInstance(listType);
            ((IList)list).Add(r);
            AccessTools.Method(map.GetType(), "Add", new[] { keyType, listType }).Invoke(map, new[] { key, list });
            if (back != null && !back.Contains(r)) back.Add(r, key);
        }

        // même forme que les valeurs du jeu (copie de FournaiseMagique.AddEnum, interne à Magique)
        static DynValue AddEnum(Script script, string table, string name, int value, Type enumType)
        {
            DynValue t = script.Globals.Get(table);
            if (t.Type != DataType.Table) { Plugin.Log.LogInfo("[Outils] « " + table + " » n'est pas une table Lua (" + t.Type + ")."); return DynValue.NewNumber(value); }
            if (t.Table.Get(name).Type != DataType.Nil) return t.Table.Get(name);
            DynValue sample = DynValue.Nil;
            foreach (var kv in t.Table.Pairs) { sample = kv.Value; break; }
            DynValue v = DynValue.NewNumber(value);
            if (sample.Type == DataType.UserData)
            {
                v = DynValue.Nil;
                try
                {
                    object ud = sample.UserData;
                    var tud = Traverse.Create(ud);
                    Type wt = tud.Property("UnderlyingType").GetValue<Type>();
                    object desc = tud.Property("Descriptor").GetValue();
                    Type et = enumType != null && enumType.IsEnum ? enumType : (wt != null && wt.IsGenericType ? wt.GetGenericArguments()[0] : wt);
                    object ev = Enum.ToObject(et, value);
                    object obj = wt == null || wt.IsEnum ? ev : Activator.CreateInstance(wt, new[] { ev });
                    MethodInfo cwd = null;
                    foreach (MethodInfo m in typeof(UserData).GetMethods(BindingFlags.Public | BindingFlags.Static))
                        if (m.Name == "CreateWithDescriptor" && m.IsGenericMethodDefinition) { cwd = m; break; }
                    if (cwd != null && desc != null) v = (DynValue)cwd.MakeGenericMethod(obj.GetType()).Invoke(null, new[] { obj, desc });
                }
                catch (Exception e) { Plugin.Log.LogWarning("[Outils] " + table + " : " + (e.InnerException ?? e).Message); }
                if (v.Type != DataType.UserData) { Plugin.Log.LogWarning("[Outils] " + table + " : énumération non reproduite, valeur non ajoutée."); return DynValue.Nil; }
            }
            t.Table.Set(name, v);
            return v;
        }

        // ================================================================ palier d'un ouvrier
        static int Code(Factory.AssetKey k, out int genre, out int palier)
        {
            genre = -1; palier = 0;
            if (k == null || !_faits) return -1;
            string n = k.Name;
            if (n == null) return -1;
            int c;
            if (_codes.TryGetValue(n, out c)) { genre = c / 3; palier = c % 3; return c; }
            if (k.Factory != _fabriqueOutils) return -1;
            for (int g = 0; g < 3; g++) if (n == NomsOutils[g, 0]) { genre = g; return g * 3; }
            return -1;
        }

        static int TrousseDe(Toolbag tb)
        {
            int p = 0;
            p = Math.Max(p, TrousseDe(tb.Head)); p = Math.Max(p, TrousseDe(tb.Neck)); p = Math.Max(p, TrousseDe(tb.Front));
            p = Math.Max(p, TrousseDe(tb.RightHand)); p = Math.Max(p, TrousseDe(tb.LeftHand)); p = Math.Max(p, TrousseDe(tb.Back));
            p = Math.Max(p, TrousseDe(tb.RightFoot)); p = Math.Max(p, TrousseDe(tb.LeftFoot));
            return p;
        }

        static int TrousseDe(Toolbag.ToolLimbPair lp)
        {
            if (lp == null || lp.Tool == null) return 0;
            CsrMarqueTrousse m = lp.Tool.GetComponent<CsrMarqueTrousse>();
            return m != null ? m.Palier : 0;
        }

        static Sac LireSac(Toolbag tb)
        {
            Sac s;
            float now = Time.realtimeSinceStartup;
            if (_sacs.TryGetValue(tb, out s) && now < s.Expire) return s;
            s.Brut = TrousseDe(tb);
            Labor l = s.Brut > 0 ? tb.GetComponent<Labor>() : null;
            s.Exclu = l != null && Ouvriers.EstExclu(l);    // mage bâtisseur… : pas d'outils améliorés
            s.Expire = now + 2f;
            _sacs[tb] = s;
            return s;
        }

        /// <summary>Palier effectif (0 = outils d'origine) : trousse portée, réglage Activer, ouvrier non exclu.</summary>
        internal static int Palier(Toolbag tb)
        {
            if (tb == null || !_faits || !Activer) return 0;
            Sac s = LireSac(tb);
            return s.Exclu ? 0 : s.Brut;
        }

        static FactoryTemplate Gabarit(int genre, int palier)
        {
            FactoryTemplate t = _gabarits[genre, palier];
            if (t != null) return t;
            Factory.AssetKey k = _clesOutils[genre, palier];
            if (k == null) return null;
            Factory f = Fabrique.FindFactory(k.Factory);
            t = f != null ? f.GetTemplate(k.Name) : null;
            _gabarits[genre, palier] = t;
            return t;
        }

        // ================================================================ choix et création des outils
        // SelectBestTool peut tomber sur un clone (leçon du mage) : on rend toujours le modèle ; le palier est appliqué ensuite
        public static void SelectBestToolPostfix(ref FactoryTemplate __result)
        {
            if (__result == null || !_faits) return;
            try
            {
                Factory.AssetKey k = __result.AssetKey;
                Factory.AssetKey src;
                if (k == null || k.Name == null || !_sources.TryGetValue(k.Name, out src)) return;
                Factory fs = Fabrique.FindFactory(src.Factory);
                FactoryTemplate t = fs != null ? fs.GetTemplate(src.Name) : null;
                if (t != null) __result = t;
            }
            catch { }
        }

        public static void SpawnEquipPrefix(Labor __0, ref FactoryTemplate __1)
        {
            if (__1 == null || __0 == null || !_faits) return;
            try
            {
                int g, p;
                if (Code(__1.AssetKey, out g, out p) < 0) return;
                int voulu = Palier(__0.toolbag);
                if (voulu == p) return;
                FactoryTemplate t = Gabarit(g, voulu);
                if (t != null) __1 = t;
            }
            catch { }
        }

        public static void EquipMagicalToolPrefix(Toolbag __instance, ref Factory.AssetKey __0)
        {
            if (__0 == null || !_faits) return;
            try
            {
                int g, p;
                if (Code(__0, out g, out p) < 0) return;
                int voulu = Palier(__instance);
                if (voulu != p && _clesOutils[g, voulu] != null) __0 = _clesOutils[g, voulu];
            }
            catch { }
        }

        // ranger « la hache » : celle qui est portée, quelle que soit sa variante
        public static void UnequipToolPrefix(Toolbag __instance, ref Factory.AssetKey __0)
        {
            if (__0 == null || !_faits || _garde) return;
            try
            {
                int g, p;
                if (Code(__0, out g, out p) < 0) return;
                _garde = true;
                try
                {
                    if (__instance.HasTool(__0)) return;
                    for (int q = 0; q < 3; q++)
                        if (q != p && _clesOutils[g, q] != null && __instance.HasTool(_clesOutils[g, q])) { __0 = _clesOutils[g, q]; return; }
                }
                finally { _garde = false; }
            }
            catch { }
        }

        // « a-t-il sa hache ? » : vrai seulement pour la variante de son palier (sinon il recrée la bonne au geste suivant)
        public static void HasToolPostfix(Toolbag __instance, Factory.AssetKey __0, ref bool __result)
        {
            if (_garde || !_faits || __0 == null) return;
            try
            {
                int g, p;
                if (Code(__0, out g, out p) < 0) return;
                int voulu = Palier(__instance);
                if (voulu == p) return;
                Factory.AssetKey k = _clesOutils[g, voulu];
                if (k == null) return;
                _garde = true;
                try { __result = __instance.HasTool(k); }
                finally { _garde = false; }
            }
            catch { }
        }

        public static void CompileToolStatisticsPostfix(Toolbag __instance)
        {
            if (__instance != null && _sacs.Count > 0) _sacs.Remove(__instance);
        }

        // ================================================================ râtelier
        static GameObject MeilleureTrousse(ToolRack r)
        {
            Recepteur rc = r != null ? r.recepteur : null;
            if (rc == null) return null;
            HashSet<IDescriptor> stock = rc.StoredItems;
            if (stock == null || stock.Count == 0) return null;
            GameObject best = null; int bp = 0;
            foreach (IDescriptor d in stock)
            {
                if (d == null) continue;
                Factory.AssetKey k = d.AssetKey;
                int p;
                if (k == null || k.Name == null || !_paliersTrousses.TryGetValue(k.Name, out p) || p <= bp) continue;
                GameObject go = d.GameObject;
                if (go == null) continue;
                best = go; bp = p;
            }
            return best;
        }

        static bool OuvrierSansTrousse(Labor l)
        {
            if (l == null || l.toolbag == null) return false;
            if (l.Occupation == null || l.Occupation.CurrentOccupation != Occupation.Type.Builder) return false;
            if (Ouvriers.EstExclu(l)) return false;
            return TrousseDe(l.toolbag) == 0;
        }

        // le jeu propose à un ouvrier de vider le râtelier (GoPickUpFrom) : s'il y a une trousse, il la prend
        public static void ActionRatelierPostfix(ToolRack __instance, Labor __0, ref OrderPackage<Labor> __result)
        {
            if (!_faits || !Activer || __0 == null || __instance == null) return;
            try
            {
                if (!OuvrierSansTrousse(__0)) return;
                if (__0.recepteur != null && __instance.recepteur.HasRoomForSomeOf(__0.recepteur)) return;  // il range ce qu'il porte
                if (__instance.HasFullKit()) return;                                                        // kit de soldat : jeu d'origine
                if (__0.faction == null || !__0.faction.IsSame(__instance.gameObject)) return;
                if (MeilleureTrousse(__instance) == null) return;
                __result = Order.Package.OfGameObject<Labor>(Order.AboutTools.GoEquipRackContent, __instance.gameObject, Labor.DecisionSource.User);
            }
            catch { }
        }

        // Le jeu ne propose « ranger au râtelier » (GoStoreInRack) qu'aux soldats : un ouvrier porteur de trousse ne pouvait
        // pas la reposer (retour du 18/12 : « le bricktron avec la sacoche dans le dos ne peut pas se déséquiper »).
        // Clic droit d'un porteur sur un râtelier de sa faction qui a de la place pour la trousse : ordre de rangement.
        // Le rangement lui-même est celui du jeu (ToolNode.StoreToolsIn) ; seules les trousses y passent (DepotOutilPrefix).
        public static void RangerTroussePostfix(ToolRack __instance, Labor __0, ref OrderPackage<Labor> __result)
        {
            if (!_faits || __0 == null || __instance == null) return;
            try
            {
                Labor l = __0;
                if (l.toolbag == null || l.Occupation == null || l.Occupation.CurrentOccupation != Occupation.Type.Builder) return;
                if (TrousseDe(l.toolbag) == 0) return;   // appelé au survol à chaque image : test le moins cher d'abord
                // 20/12 : un ordre avec valeur (OrderPackage<Labor, GameObject>) ne remplit que InstructionValue, jamais
                // Instruction : l'ancien test ne reconnaissait aucun ordre. GoStoreInto (ranger ce qu'il tient en main) reste
                // remplacé par GoStoreInRack, comme c'était le cas de fait : « déséquiper » range d'abord l'équipement.
                if (EstOrdre(__result, Order.AboutTools.GoStoreInRack)) return;
                string raison = null;
                if (l.faction == null || !l.faction.IsSame(__instance.gameObject)) raison = "râtelier d'une autre faction";
                else if (!__instance.HasRoomForEquipmentOf(l)) raison = "pas de place pour la trousse";
                if (raison == null)
                {
                    __result = Order.Package.OfGameObject<Labor>(Order.AboutTools.GoStoreInRack, __instance.gameObject, Labor.DecisionSource.User);
                    return;
                }
                // kit complet proposé par le jeu, ou râtelier d'une autre faction survolé : pas un refus à noter
                if (raison[0] != 'p' || EstOrdre(__result, Order.AboutTools.GoEquipRackContent)) return;
                int cle = l.GetInstanceID() ^ (__instance.GetInstanceID() * 397);
                int code = raison[0] == 'p' ? 2 : 1;
                int avant;
                if (_refusRangement.TryGetValue(cle, out avant) && avant == code) return;
                if (_refusRangement.Count > 200) _refusRangement.Clear();
                _refusRangement[cle] = code;
                Plugin.Log.LogInfo("[Outils] " + l.gameObject.name + " ne peut pas reposer sa trousse sur « " + __instance.gameObject.name + " » : " + raison + ".");
            }
            catch { }
        }

        // 0.1.2 (retour du 18/12 : « un porteur de kit, qui a équipé un archer, ne peut plus se déséquiper » ; journal :
        // 836 fois « Micro n'a pas pu reposer sa trousse … rangement accepté, palier après : 1 »). Cause : Toolbag.Tools()
        // omet par défaut les outils esthétiques (includeAesthetic = false) ; la trousse l'est, donc ni HasRoomForAllOf ni
        // ToolNode.StoreToolsIn ne la voient jamais. Notre filtre « trousse seule » s'appliquait pourtant à tout porteur :
        // l'archer ne déposait ni son arc ni le reste, la trousse n'était pas déposée non plus, StoreToolsIn répondait vrai
        // et la boucle du jeu (ToolNode.GoStoreTools, jusqu'à redevenir ouvrier) recommençait sans fin.
        // Correctif : le filtre ne vaut que pour un ouvrier (métier Builder) ; la trousse est déposée par nous, après le
        // rangement du jeu, si le râtelier a sa place ; un autre métier range tout son équipement comme à l'origine.

        static bool EstOuvrier(Labor l)
        {
            return l != null && l.Occupation != null && l.Occupation.CurrentOccupation == Occupation.Type.Builder;
        }

        // 20/12 : ouvrier dont la trousse est le seul équipement à reposer. Un ouvrier qui porte aussi des pièces d'un
        // équipement rangeable (kit du mage bâtisseur d'Arcane, compté comme ouvrier) les range avec le rangement du jeu ;
        // le filtre « trousse seule » les aurait gardées dans son sac.
        static bool OuvrierTrousseSeule(Labor l)
        {
            return EstOuvrier(l) && l.toolbag != null && !PorteEquipementSoldat(l.toolbag);
        }

        // trousse portée (la meilleure), lue emplacement par emplacement : Toolbag.Tools() l'omet par défaut
        static GameObject TrousseObjet(Toolbag tb)
        {
            GameObject best = null; int bp = 0;
            for (int i = 0; i < 8; i++)
            {
                Toolbag.ToolLimbPair lp = Paire(tb, i);
                int p = TrousseDe(lp);
                if (p > bp) { bp = p; best = lp.Tool; }
            }
            return best;
        }

        static Toolbag.ToolLimbPair Paire(Toolbag tb, int i)
        {
            switch (i)
            {
                case 0: return tb.Head;
                case 1: return tb.RightHand;
                case 2: return tb.LeftHand;
                case 3: return tb.Back;
                case 4: return tb.RightFoot;
                case 5: return tb.LeftFoot;
                case 6: return tb.Neck;
                default: return tb.Front;
            }
        }

        // équipement de soldat : outil ni esthétique (trousse, chapeau décoratif) ni magique (outils d'ouvrier créés au geste)
        static bool PorteEquipementSoldat(Toolbag tb)
        {
            for (int i = 0; i < 8; i++)
            {
                Toolbag.ToolLimbPair lp = Paire(tb, i);
                if (lp == null || lp.Tool == null) continue;
                Tool t = lp.Tool.GetComponent<Tool>();
                if (t != null && !t.Aesthetic && !t.Magical) return true;
            }
            return false;
        }

        // Recepteur.HasRoomForAllOf(sac) : pour un râtelier et le sac d'un OUVRIER porteur de trousse, seule la trousse
        // compte (sa hache et sa pioche, outils « magiques », ne vont jamais au râtelier et restent dans le sac). Autre
        // métier : calcul du jeu, qui ignore déjà la trousse (esthétique), donc elle ne bloque jamais son rangement.
        public static bool PlaceTroussePrefix(Recepteur __instance, Toolbag __0, ref bool __result)
        {
            if (!_faits || __instance == null || __0 == null) return true;
            try
            {
                if (TrousseDe(__0) == 0 || __instance.GetComponent<ToolRack>() == null) return true;
                if (!OuvrierTrousseSeule(__0.GetComponent<Labor>())) return true;
                GameObject t = TrousseObjet(__0);
                if (t == null) return true;
                __result = __instance.HasRoomFor(t);
                return false;
            }
            catch { return true; }
        }

        // garde-fou : échecs répétés d'un même ouvrier au même râtelier (une ligne, puis un bilan par minute au plus)
        struct Echec { public int Fois; public int Palier; public int Tus; public float Bilan; }
        static readonly Dictionary<int, Echec> _echecsRangement = new Dictionary<int, Echec>();
        const float BilanEchecs = 60f;

        static int Cle(Labor l, GameObject rack) { return l.GetInstanceID() ^ (rack.GetInstanceID() * 397); }

        public static void RangementPrefix(Labor __0, GameObject __1, out int __state)
        {
            __state = 0;
            _rangeur = null;
            if (!_faits || __0 == null || __0.toolbag == null) return;
            try
            {
                __state = TrousseDe(__0.toolbag);
                // soldat, archer… : rangement du jeu d'origine (tout l'équipement), trousse traitée au postfix
                // ouvrier codé dans le signe de __state (négatif) : le postfix ne relit pas l'état statique, qui peut être périmé
                if (__state > 0 && OuvrierTrousseSeule(__0)) { _rangeur = __0; _cadreRangeur = Time.frameCount; __state = -__state; }
            }
            catch { }
        }

        public static void RangementPostfix(Labor __0, GameObject __1, ref bool __result, int __state)
        {
            if (__state == 0) return;
            bool ouvrier = __state < 0;
            if (ouvrier) __state = -__state;
            _rangeur = null;
            try
            {
                Toolbag tb = __0 != null ? __0.toolbag : null;
                if (tb == null || __1 == null) return;
                ToolRack r = __1.GetComponent<ToolRack>();
                GameObject t = TrousseObjet(tb);
                // rangement accepté (place vérifiée par le jeu) : la trousse, absente de la liste du jeu, est déposée ici,
                // après le reste (un râtelier devient exclusif à la classe de son premier objet)
                if (__result && t != null && r != null && r.recepteur != null && r.recepteur.HasRoomFor(t))
                {
                    r.StoreFromToolBag(t);
                    tb.CompileToolStatistics();
                }
                int apres = TrousseDe(tb);
                string rat = __1.name;
                int cle = Cle(__0, __1);
                if (apres == 0)
                {
                    _echecsRangement.Remove(cle);
                    Plugin.Log.LogInfo("[Outils] " + __0.gameObject.name + " a reposé sa trousse (palier " + __state + ") dans le râtelier « " + rat +
                                       " »" + (ouvrier ? " : outils d'origine au prochain geste." : ", avec le reste de son équipement."));
                    return;
                }
                if (!ouvrier)
                {
                    // soldat : son équipement est rangé par le jeu, la trousse reste dans son sac (rien de bloqué)
                    if (!__result)
                    {
                        // 20/12 : refus du jeu (HasRoomForEquipmentOf) jusqu'ici muet ; une ligne par couple et par minute
                        int tus = NoterOrdre(_notesRefus, cle, 60f);
                        if (tus >= 0)
                            Plugin.Log.LogInfo("[Outils] " + __0.gameObject.name + " arrive au râtelier « " + rat + " » mais le jeu refuse son équipement (" +
                                               EtatTrousse(__0, __1) + ")" + Tus(tus) + ".");
                        return;
                    }
                    int avant;
                    if (_refusRangement.TryGetValue(cle, out avant) && avant == 3) return;
                    if (_refusRangement.Count > 200) _refusRangement.Clear();
                    _refusRangement[cle] = 3;
                    Plugin.Log.LogInfo("[Outils] " + __0.gameObject.name + " a rangé son équipement dans « " + rat + " » ; sa trousse (palier " + apres +
                                       ") reste dans son sac, le râtelier n'a pas de place pour elle.");
                    return;
                }
                // ouvrier dont la trousse n'est pas entrée : l'ordre échoue (le jeu ne recommence pas en boucle) ; râtelier
                // plein sur ordre du joueur : renvoi au Tick suivant (Renvoi.RenvoiPrefix), sa ligne dit la suite
                __result = false;
                if (_aRenvoyer.Contains(__0)) return;
                NoterEchec(__0, cle, rat, apres);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Outils] rangement de la trousse : " + e.Message); }
        }

        static void NoterEchec(Labor l, int cle, string rat, int palier)
        {
            float now = Time.realtimeSinceStartup;
            Echec e;
            if (!_echecsRangement.TryGetValue(cle, out e) || e.Palier != palier)
            {
                e = new Echec { Palier = palier, Bilan = now + BilanEchecs };
                Plugin.Log.LogWarning("[Outils] " + l.gameObject.name + " n'a pas pu reposer sa trousse (palier " + palier + ") dans « " + rat +
                                      " » : ordre annulé, il garde sa trousse (essais suivants résumés une fois par minute).");
            }
            else
            {
                e.Tus++;
                if (now >= e.Bilan)
                {
                    Plugin.Log.LogWarning("[Outils] " + l.gameObject.name + " : " + e.Tus + " nouvel(s) échec(s) en 1 min pour reposer sa trousse dans « " + rat +
                                          " » (" + (e.Fois + 1) + " en tout).");
                    e.Tus = 0;
                    e.Bilan = now + BilanEchecs;
                }
            }
            e.Fois++;
            if (_echecsRangement.Count > 200) _echecsRangement.Clear();
            _echecsRangement[cle] = e;
        }

        // ---------------------------------------------------------------- journal des ordres de rangement (20/12)
        // Retour joueur (20/12) : « ils n'obéissent pas tout de suite (j'ai dû appuyer 3 fois) », sans aucune ligne pour les
        // deux premiers ordres. Une ligne par ordre pour tout porteur de trousse : chemin (roue, sinon clic droit), état et
        // place au râtelier ; les répétitions de la boucle du jeu (ToolNode.GoStoreTools) sont tues puis comptées.
        struct Note { public float Prochain; public int Tus; }
        // ordres : clés id*4 (roue) et id*4+1 (ordre exécuté) ; refus : clés Cle(porteur, râtelier), dans leur propre dictionnaire
        static readonly Dictionary<int, Note> _notesOrdres = new Dictionary<int, Note>();
        static readonly Dictionary<int, Note> _notesRefus = new Dictionary<int, Note>();

        // -1 : ligne à taire ; sinon nombre de lignes tues depuis la précédente
        static int NoterOrdre(Dictionary<int, Note> notes, int cle, float delai)
        {
            float now = Time.realtimeSinceStartup;
            Note n;
            if (notes.TryGetValue(cle, out n) && now < n.Prochain) { n.Tus++; notes[cle] = n; return -1; }
            int tus = n.Tus < 0 ? 0 : n.Tus;
            if (notes.Count > 400) notes.Clear();
            n.Prochain = now + delai; n.Tus = 0;
            notes[cle] = n;
            return tus;
        }

        // la ligne de la roue vient d'être écrite : l'ordre exécuté qui suit (GoStoreToolsInRack) se tait, une ligne par ordre
        // (Tus = -1 : ce silence attendu n'est pas compté)
        static void TaireOrdre(Labor l)
        {
            Note n;
            n.Prochain = Time.realtimeSinceStartup + 3f; n.Tus = -1;
            if (_notesOrdres.Count > 400) _notesOrdres.Clear();
            _notesOrdres[l.GetInstanceID() * 4 + 1] = n;
        }

        // porte une pièce du kit du mage d'Arcane (marque CsrMarqueMage, cherchée par son nom : Logistics ne dépend pas
        // d'Arcane) : c'est alors Arcane qui écrit les lignes de l'ordre ([Mage] déséquiper), une seule ligne suffit
        static bool PortePieceMage(Toolbag tb)
        {
            if (tb == null) return false;
            Toolbag.ToolLimbPair[] e = { tb.Head, tb.Neck, tb.Front, tb.RightHand, tb.LeftHand, tb.Back, tb.RightFoot, tb.LeftFoot };
            for (int i = 0; i < e.Length; i++)
                if (e[i] != null && e[i].Tool != null && e[i].Tool.GetComponent("CsrMarqueMage") != null) return true;
            return false;
        }

        static string Tus(int n) { return n > 0 ? " (" + n + " ligne(s) semblable(s) tue(s))" : ""; }

        // « trousse palier N, métier X, place : … »
        static string EtatTrousse(Labor l, GameObject rack)
        {
            string metier = "?";
            try { metier = l.Occupation.CurrentOccupation.ToString(); } catch { }
            string place;
            ToolRack r = rack != null ? rack.GetComponent<ToolRack>() : null;
            if (r == null) place = "ce n'est pas un râtelier";
            else
            {
                GameObject t = TrousseObjet(l.toolbag);
                bool tout = r.HasRoomForEquipmentOf(l);
                bool trousse = t != null && r.recepteur != null && r.recepteur.HasRoomFor(t);
                string contenu = "";
                try { if (r.recepteur != null) contenu = " ; contenu du râtelier : [" + Texte(r.recepteur.ContentDescription).Replace("\r", "") + "]"; }
                catch { contenu = " ; contenu du râtelier : ?"; }
                place = "place pour l'équipement : " + (tout ? "oui" : "non") + ", pour la trousse : " + (trousse ? "oui" : "non") + contenu;
            }
            return "trousse palier " + TrousseDe(l.toolbag) + ", métier " + metier +
                   (OuvrierTrousseSeule(l) ? " (ouvrier : trousse seule)" : (EstOuvrier(l) ? " (ouvrier avec un autre équipement)" : "")) + ", " + place;
        }

        static Labor PorteurTrousse(GameObject go)
        {
            if (!_faits || go == null) return null;
            Labor l = go.GetComponent<Labor>();
            return l != null && l.toolbag != null && TrousseDe(l.toolbag) > 0 ? l : null;
        }

        // porteur de trousse dont Logistics écrit la ligne de la roue : un ouvrier sans pièce du kit du mage (un ordre de
        // groupe ne donne qu'une ligne par Bricktron ; soldats et porteurs du kit ont la ligne de l'ordre exécuté ou celle d'Arcane)
        static Labor OuvrierRoue(GameObject go)
        {
            Labor l = PorteurTrousse(go);
            return l != null && EstOuvrier(l) && !PortePieceMage(l.toolbag) ? l : null;
        }

        // roue « ranger au râtelier » (UNetContextualCmd.CmdUnequipIntoRack, chez l'hôte) ; le clic droit n'y passe pas
        public static void RoueRatelierPrefix(GameObject __0, GameObject __1)
        {
            try
            {
                NoterOrdreJoueur(__0 != null ? __0.GetComponent<Labor>() : null, __1, "roue « ranger au râtelier »");
                Labor l = OuvrierRoue(__0);
                if (l == null) return;
                int tus = NoterOrdre(_notesOrdres, l.GetInstanceID() * 4, 1f);
                if (tus < 0) return;
                TaireOrdre(l);
                Plugin.Log.LogInfo("[Outils] ordre de la roue « ranger au râtelier » pour " + l.gameObject.name + " vers « " + (__1 != null ? __1.name : "?") +
                                   " » (" + EtatTrousse(l, __1) + ")" + Tus(tus) + ".");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Outils] journal de la roue : " + e.Message); }
        }

        // roue « déséquiper » (UNetContextualCmd.CmdUnequipAllTools) : le jeu lâche l'équipement au sol (ToolNode.UnequipTools)
        public static void RoueToutLacherPrefix(GameObject __0)
        {
            try
            {
                Labor l = OuvrierRoue(__0);
                if (l == null) return;
                int tus = NoterOrdre(_notesOrdres, l.GetInstanceID() * 4, 1f);
                if (tus < 0) return;
                Plugin.Log.LogInfo("[Outils] ordre de la roue « déséquiper » pour " + l.gameObject.name + " : le jeu lâche son équipement au sol (trousse palier " +
                                   TrousseDe(l.toolbag) + ")" + Tus(tus) + ".");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Outils] journal de la roue : " + e.Message); }
        }

        // ToolNode.GoStoreToolsInRack : ordre exécuté (clic droit, roue pour un soldat, ou boucle du jeu ; après la ligne de
        // la roue d'un ouvrier, il se tait). Porteur d'une pièce du kit du mage : ligne laissée à Arcane.
        public static void OrdreRangementPrefix(Labor __0, GameObject __1)
        {
            try
            {
                if (!_faits || __0 == null || __0.toolbag == null || TrousseDe(__0.toolbag) == 0 || PortePieceMage(__0.toolbag)) return;
                int tus = NoterOrdre(_notesOrdres, __0.GetInstanceID() * 4 + 1, 3f);
                if (tus < 0) return;
                Plugin.Log.LogInfo("[Outils] " + __0.gameObject.name + " a reçu l'ordre de ranger son équipement sur « " + (__1 != null ? __1.name : "?") +
                                   " » (" + EtatTrousse(__0, __1) + ")" + Tus(tus) + ".");
            }
            catch { }
        }

        // ---------------------------------------------------------------- ordre de groupe vers un râtelier plein (20/12)
        // Retour joueur (20/12) : déséquiper UN Bricktron marche du premier coup ; toute une sélection demande encore
        // plusieurs appuis. Cause (jeu d'origine) : la roue (Instructions « Action_UnequipToolIntoRackContent »,
        // ForSubjectsOnTarget) comme le clic droit groupé (UNetContextualCmd.CmdBatchedContextualActionGameObject, puis
        // ToolRack.GetContextualActionFor pour chacun) envoient TOUS les Bricktrons vers le râtelier visé, et
        // ToolNode.StoreToolsIn ne teste la place (HasRoomForEquipmentOf) qu'à l'arrivée. Un râtelier tient 4 objets
        // (TOOLRACK_CAPACITY) et devient exclusif à la classe de son premier objet : le premier arrivé le remplit ou le
        // réserve, les suivants échouent sans bruit (StorageBecameFull) et gardent leur équipement jusqu'au prochain ordre.
        // Correctif : un Bricktron qui arrive, sur ordre du joueur, à un râtelier qui n'a plus la place est renvoyé vers le
        // râtelier le plus proche de sa faction qui l'a (Labor.BestToolRackToStore, test du jeu CanStoreToolOnRack), au plus
        // RenvoisMax fois par ordre ; sinon une ligne dit pourquoi. Porteur d'une pièce du kit du mage : traité par Arcane.
        // BestToolRackToStore ne réserve rien : chaque renvoi promet ses places au râtelier choisi (Cible, Places) jusqu'à
        // l'arrivée, et un râtelier déjà promis n'est repris que s'il lui reste la place (sinon le plus proche qui l'a).
        // Promesse d'un Bricktron mort ou disparu en route (Qui) : plus comptée, et la note est retirée au renvoi suivant.
        // La note d'ordre du joueur est consommée à l'arrivée à un râtelier qui a la place, ou effacée par un autre ordre
        // du clic droit : une boucle de rangement automatique (GoStoreTools) n'est pas prise pour un ordre du joueur.
        const float DureeOrdreJoueur = 120f;
        const int RenvoisMax = 4;
        const int CapaciteRatelier = 4;   // ToolRack.TOOLRACK_CAPACITY
        struct OrdreJoueur { public float Quand; public int Renvois; public GameObject Cible; public int Places; public Labor Qui; }
        static readonly Dictionary<int, OrdreJoueur> _ordresJoueur = new Dictionary<int, OrdreJoueur>();
        static readonly List<int> _notesPerdues = new List<int>();   // réutilisée par TraiterRenvois (pas d'allocation)
        // renvois en attente, envoyés au Tick suivant (pas d'ordre donné pendant l'exécution de la tâche qui échoue)
        static readonly List<Labor> _aRenvoyer = new List<Labor>();
        static readonly List<GameObject> _ratelierPlein = new List<GameObject>();
        static readonly List<string> _raisonPlein = new List<string>();
        static ToolRack[] _rateliersRenvoi;   // relevés une fois par TraiterRenvois, si le premier choix est déjà promis

        // changement de scène (retour au menu, autre partie) : ordres et renvois en attente oubliés
        static void SceneChargee(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            _ordresJoueur.Clear(); _aRenvoyer.Clear(); _ratelierPlein.Clear(); _raisonPlein.Clear(); _rateliersRenvoi = null;
        }

        static bool EstOrdre(OrderPackage<Labor> p, Brix.Game.AI.InstructionType.WorkInstruction<Labor, GameObject> instr)
        {
            OrderPackage<Labor, GameObject> v = p as OrderPackage<Labor, GameObject>;
            return v != null && ReferenceEquals(v.InstructionValue, instr);
        }

        // a quelque chose que le râtelier peut reprendre : soldat, archer… (métier autre qu'ouvrier) ou porteur de trousse
        static bool ARanger(Labor l)
        {
            return l != null && l.toolbag != null && !PortePieceMage(l.toolbag) && (!EstOuvrier(l) || TrousseDe(l.toolbag) > 0);
        }

        // ordre du joueur « ranger au râtelier » (roue ou clic droit), une fois par Bricktron et par ordre ; la roue l'envoie
        // N fois à chacun des N Bricktrons sélectionnés (Instructions.Act boucle déjà sur les sujets) : lignes tues 1 s
        static void NoterOrdreJoueur(Labor l, GameObject rack, string chemin)
        {
            if (!_faits || !ARanger(l)) return;
            int id = l.GetInstanceID();
            OrdreJoueur o; o.Quand = Time.realtimeSinceStartup; o.Renvois = 0; o.Cible = null; o.Places = 0; o.Qui = l;
            if (_ordresJoueur.Count > 200) _ordresJoueur.Clear();
            _ordresJoueur[id] = o;
            // porteur de trousse : lignes de la roue et de l'ordre exécuté ; soldat sans trousse : cette ligne seule
            if (TrousseDe(l.toolbag) > 0) return;
            int tus = NoterOrdre(_notesOrdres, id * 4 + 2, 1f);
            if (tus < 0) return;
            ToolRack r = rack != null ? rack.GetComponent<ToolRack>() : null;
            Plugin.Log.LogInfo("[Outils] ordre du joueur (" + chemin + ") reçu par " + l.gameObject.name + " : ranger son équipement sur « " +
                               (rack != null ? rack.name : "?") + " » (métier " + (l.Occupation != null ? l.Occupation.CurrentOccupation.ToString() : "?") + ", place à l'ordre : " +
                               (r == null ? "?" : (r.HasRoomForEquipmentOf(l) ? "oui" : "non")) + ")" + Tus(tus) + ".");
        }

        // ContextualActor.SendOrder : clic droit (seul ou groupé), une fois par Bricktron ; le survol n'y passe pas
        public static void OrdreJoueurPrefix(Labor ___subject, OrderPackage<Labor> ___orderPackage)
        {
            try
            {
                if (___subject == null) return;
                if (!EstOrdre(___orderPackage, Order.AboutTools.GoStoreInRack))
                {
                    // autre ordre du joueur : l'ordre de ranger en cours est abandonné, sa note avec
                    if (_ordresJoueur.Count > 0) _ordresJoueur.Remove(___subject.GetInstanceID());
                    return;
                }
                NoterOrdreJoueur(___subject, ((OrderPackage<Labor, GameObject>)___orderPackage).data, "clic droit");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Outils] ordre du joueur (clic droit) : " + e.Message); }
        }

        // Patchs de ToolNode.StoreToolsIn du renvoi, dans une classe à part : HarmonyX range __state par classe patchante,
        // et RangementPrefix/RangementPostfix (même méthode, classe OutilsAmeliores) ont le leur.
        internal static class Renvoi
        {
            // 1 = ordre du joueur, place au râtelier ; 2 = ordre du joueur, plus de place ; +4 : sans trousse
            public static void RenvoiPrefix(Labor __0, GameObject __1, out int __state)
            {
                __state = 0;
                if (!_faits || __0 == null || __1 == null || _ordresJoueur.Count == 0) return;
                try
                {
                    int id = __0.GetInstanceID();
                    OrdreJoueur o;
                    if (!_ordresJoueur.TryGetValue(id, out o)) return;
                    if (Time.realtimeSinceStartup - o.Quand > DureeOrdreJoueur || !ARanger(__0)) { _ordresJoueur.Remove(id); return; }
                    // arrivé : les places promises à ce râtelier par un renvoi ne sont plus à compter
                    if (o.Cible != null) { o.Cible = null; o.Places = 0; _ordresJoueur[id] = o; }
                    ToolRack r = __1.GetComponent<ToolRack>();
                    __state = (r != null && r.HasRoomForEquipmentOf(__0)) ? 1 : 2;
                    if (TrousseDe(__0.toolbag) == 0) __state += 4;
                    if ((__state == 2 || __state == 6) && !_aRenvoyer.Contains(__0))
                    {
                        // raison écrite maintenant (au Tick, un autre Bricktron peut avoir changé le râtelier), et avant les
                        // ajouts : une exception ne laisse pas les trois listes désalignées
                        string raison = EtatTrousse(__0, __1);
                        _aRenvoyer.Add(__0); _ratelierPlein.Add(__1); _raisonPlein.Add(raison);
                    }
                }
                catch (Exception e) { Plugin.Log.LogWarning("[Outils] renvoi vers un autre râtelier : " + e.Message); }
            }

            public static void RenvoiPostfix(Labor __0, GameObject __1, bool __result, int __state)
            {
                if (__state == 0) return;
                try
                {
                    if ((__state & 3) == 2) return;   // renvoi au Tick suivant
                    // arrivé à un râtelier qui avait la place : l'ordre du joueur est consommé, réussi ou non (échec avec
                    // place : ligne du rangement, RangementPostfix) ; une boucle de rangement du jeu ne sera pas prise pour lui
                    _ordresJoueur.Remove(__0.GetInstanceID());
                    // soldat sans trousse : aucune autre ligne ne dit que l'ordre a abouti
                    if (__state == 5 && __result && !ARanger(__0))
                        Plugin.Log.LogInfo("[Outils] " + __0.gameObject.name + " a rangé son équipement dans « " + __1.name + " » (ordre du joueur) ; métier : " +
                                           (__0.Occupation != null ? __0.Occupation.CurrentOccupation.ToString() : "?") + ".");
                }
                catch (Exception e) { Plugin.Log.LogWarning("[Outils] renvoi vers un autre râtelier : " + e.Message); }
            }
        }

        // places que le rangement occupera : la trousse seule pour un ouvrier, un kit (arme, accessoire, chapeau) sinon
        static int PlacesDe(Labor l) { return OuvrierTrousseSeule(l) ? 1 : 3; }

        // Bricktron mort ou disparu (objet Unity détruit) : sa promesse de place ne compte plus
        static bool Perdu(Labor l)
        {
            if (l == null) return true;
            Locomotion4 m = l.GetComponent<Locomotion4>();
            return m != null && m.IsDead;
        }

        // places promises à ce râtelier par les renvois encore en route (autres que celui de « sauf »)
        static int PlacesPromises(GameObject rack, int sauf, float now)
        {
            int n = 0;
            foreach (KeyValuePair<int, OrdreJoueur> kv in _ordresJoueur)
                if (kv.Key != sauf && kv.Value.Cible == rack && now - kv.Value.Quand <= DureeOrdreJoueur && !Perdu(kv.Value.Qui)) n += kv.Value.Places;
            return n;
        }

        // notes des Bricktrons morts ou disparus en route : retirées, leurs places promises avec
        static void OublierPerdus()
        {
            _notesPerdues.Clear();
            foreach (KeyValuePair<int, OrdreJoueur> kv in _ordresJoueur)
                if (kv.Value.Cible != null && Perdu(kv.Value.Qui)) _notesPerdues.Add(kv.Key);
            for (int k = 0; k < _notesPerdues.Count; k++) _ordresJoueur.Remove(_notesPerdues[k]);
            _notesPerdues.Clear();
        }

        // râtelier acceptable pour un renvoi : pas celui qui vient de refuser ; s'il est déjà promis à d'autres, il doit
        // lui rester la place après eux (sans promesse, le test du jeu, déjà fait par l'appelant, suffit)
        static bool PeutPromettre(GameObject rack, GameObject plein, int besoin, int id, float now)
        {
            if (rack == null || rack == plein) return false;
            int promises = PlacesPromises(rack, id, now);
            if (promises == 0) return true;
            ToolRack r = rack.GetComponent<ToolRack>();
            if (r == null || r.recepteur == null || r.recepteur.StoredItems == null) return false;
            return CapaciteRatelier - r.recepteur.StoredItems.Count - promises >= besoin;
        }

        // premier choix (BestToolRackToStore) déjà promis : râtelier de la faction le plus proche qui accepte son
        // équipement (test du jeu CanStoreToolOnRack) et à qui il reste la place
        static GameObject AutreRatelier(Labor l, GameObject plein, int besoin, int id, float now)
        {
            if (_rateliersRenvoi == null) _rateliersRenvoi = UnityEngine.Object.FindObjectsOfType<ToolRack>();
            GameObject best = null;
            float bd = float.MaxValue;
            Vector3 pos = l.transform.position;
            for (int k = 0; k < _rateliersRenvoi.Length; k++)
            {
                ToolRack tr = _rateliersRenvoi[k];
                if (tr == null || !tr.isActiveAndEnabled || tr.faction != l.faction) continue;
                GameObject go = tr.gameObject;
                if (!l.CanStoreToolOnRack(go) || !PeutPromettre(go, plein, besoin, id, now)) continue;
                float d = (tr.transform.position - pos).sqrMagnitude;
                if (d < bd) { bd = d; best = go; }
            }
            return best;
        }

        static void TraiterRenvois()
        {
            float now = Time.realtimeSinceStartup;
            _rateliersRenvoi = null;
            try { OublierPerdus(); }
            catch (Exception e) { Plugin.Log.LogWarning("[Outils] renvoi vers un autre râtelier (notes perdues) : " + e.Message); }
            for (int i = 0; i < _aRenvoyer.Count; i++)
            {
                Labor l = _aRenvoyer[i];
                GameObject plein = _ratelierPlein[i];
                try
                {
                    if (Perdu(l)) { if (!ReferenceEquals(l, null)) _ordresJoueur.Remove(l.GetInstanceID()); continue; }
                    if (!ARanger(l)) continue;
                    int id = l.GetInstanceID();
                    OrdreJoueur o;
                    if (!_ordresJoueur.TryGetValue(id, out o)) continue;
                    string nomPlein = plein != null ? plein.name : "?";
                    int besoin = PlacesDe(l);
                    GameObject autre = null;
                    if (o.Renvois < RenvoisMax)
                    {
                        autre = l.BestToolRackToStore(null);
                        if (!PeutPromettre(autre, plein, besoin, id, now)) autre = AutreRatelier(l, plein, besoin, id, now);
                    }
                    if (autre != null)
                    {
                        o.Renvois++; o.Cible = autre; o.Places = besoin;
                        TaireOrdre(l);   // la ligne « a reçu l'ordre » de l'ordre renvoyé est remplacée par celle-ci
                        Order.AboutTools.GoStoreInRack.Send(l, autre, Labor.DecisionSource.User);
                        _ordresJoueur[id] = o;   // après l'envoi : une note refaite pendant l'envoi ne remet pas les renvois à zéro
                        Plugin.Log.LogInfo("[Outils] ordre de groupe : « " + nomPlein + " » n'a plus la place pour " + l.gameObject.name + " (" + _raisonPlein[i] +
                                           ") ; renvoyé vers « " + autre.name + " » (renvoi " + o.Renvois + "/" + RenvoisMax + ", " + besoin + " place(s) promise(s)).");
                        continue;
                    }
                    _ordresJoueur.Remove(id);
                    int tus = NoterOrdre(_notesOrdres, id * 4 + 3, 10f);
                    if (tus < 0) continue;
                    Plugin.Log.LogInfo("[Outils] ordre de groupe refusé pour " + l.gameObject.name + " : « " + nomPlein + " » n'a plus la place (" + _raisonPlein[i] + ") et " +
                                       (o.Renvois >= RenvoisMax ? RenvoisMax + " renvois déjà faits" : "aucun autre râtelier de la faction n'a la place (renvois en route compris)") +
                                       " ; il garde son équipement" + Tus(tus) + ".");
                }
                catch (Exception e) { Plugin.Log.LogWarning("[Outils] renvoi vers un autre râtelier : " + e.Message); }
            }
            _aRenvoyer.Clear(); _ratelierPlein.Clear(); _raisonPlein.Clear();
            _rateliersRenvoi = null;
        }

        // pendant le rangement d'un OUVRIER porteur de trousse, le râtelier ne prend que la trousse (hache et pioche gardées)
        public static bool DepotOutilPrefix(GameObject __0, ref bool __result)
        {
            if (_rangeur == null || __0 == null) return true;
            if (Time.frameCount != _cadreRangeur) { _rangeur = null; return true; }
            if (__0.GetComponent<CsrMarqueTrousse>() != null) return true;
            __result = true;
            return false;
        }

        public static void PeutPrendreTroussePostfix(Labor __0, GameObject __1, ref bool __result)
        {
            // recherche autonome d'un outil (Knowledge.ClosestToolFrom) : jeu d'origine ; seul l'ordre du joueur
            // (GoEquipRackContent, venu du clic contextuel) autorise la trousse
            if (__result || _rechercheAuto > 0 || !_faits || !Activer || __0 == null || __1 == null) return;
            try
            {
                if (!OuvrierSansTrousse(__0)) return;
                if (__0.faction == null || !__0.faction.IsSame(__1)) return;
                if (MeilleureTrousse(__1.GetComponent<ToolRack>()) != null) __result = true;
            }
            catch { }
        }

        public static void RechercheAutoPrefix() { _rechercheAuto++; }
        public static void RechercheAutoPostfix() { if (_rechercheAuto > 0) _rechercheAuto--; }

        public static void PriseRatelierPrefix(Labor __0) { _laborEnCours = __0; _cadreEnCours = Time.frameCount; _kitTrousseSeule = false; }

        // Un porteur de trousse qui prend un kit de soldat (EquipRackContent) la gardait : DropUnrelatedTools passe par
        // Toolbag.Tools(), qui omet les outils esthétiques. Elle est reposée dès la prise du kit : dans ce râtelier s'il a
        // la place (il vient d'être vidé du kit), sinon dans le râtelier de la colonie le plus proche qui en a, sinon elle
        // reste dans le sac (sans gêne depuis la correction du rangement). Jamais posée au sol : une sacoche au sol n'a pas
        // de rendu et aucun ouvrier ne la ramasse (voir la forge), elle serait perdue.
        public static void PriseRatelierPostfix(Labor __0, GameObject __1)
        {
            bool seule = _kitTrousseSeule;
            _kitTrousseSeule = false;
            _laborEnCours = null;
            if (seule || !_faits || __0 == null || __0.toolbag == null || __1 == null || !NetworkServer.active) return;
            try
            {
                Toolbag tb = __0.toolbag;
                GameObject t = TrousseObjet(tb);
                if (t == null || !PorteEquipementSoldat(tb)) return;
                ToolRack r = __1.GetComponent<ToolRack>();
                IDescriptor d = t.GetComponent<IDescriptor>();
                ToolRack dest = null; float dist = 0f; int vus = 0;
                if (r != null && r.recepteur != null && d != null && r.recepteur.HasRoomFor(d)) dest = r;
                else if (d != null) dest = RatelierLibre(d, Brouette.FactionDe(__0.gameObject), __0.transform.position, out dist, out vus);
                if (dest == null)
                {
                    Plugin.Log.LogInfo("[Outils] " + __0.gameObject.name + " a pris un kit de soldat au râtelier « " + __1.name + " » et garde sa trousse : " +
                                       (vus == 0 ? "aucun autre râtelier dans la colonie" : "aucun râtelier à moins de 15 m n'a de place") + " (elle sera rangée avec son équipement).");
                    return;
                }
                dest.StoreFromToolBag(t);
                tb.CompileToolStatistics();
                Plugin.Log.LogInfo("[Outils] " + __0.gameObject.name + " a pris un kit de soldat au râtelier « " + __1.name + " » : trousse " +
                                   (TrousseDe(tb) == 0 ? "reposée dans « " + dest.gameObject.name + " »" + (ReferenceEquals(dest, r) ? "" : " (" + Mathf.RoundToInt(dist) + " m)") : "non reposée, gardée dans son sac") + ".");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Outils] prise d'un kit par un porteur de trousse : " + e.Message); }
        }

        const float DistanceRatelierVoisin = 15f;

        // râtelier actif de la colonie à moins de 15 m, le plus proche, qui a de la place pour l'objet (null si aucun ; vus = râteliers de la colonie)
        static ToolRack RatelierLibre(IDescriptor d, object fac, Vector3 pos, out float dist, out int vus)
        {
            ToolRack best = null; float bd = float.MaxValue; vus = 0;
            dist = 0f;
            if (fac == null) return null;   // colonie inconnue : aucun râtelier d'une autre faction (ou sans faction)
            foreach (ToolRack tr in UnityEngine.Object.FindObjectsOfType<ToolRack>())
            {
                if (tr == null || !tr.isActiveAndEnabled || tr.recepteur == null) continue;
                if (!Equals(Brouette.FactionDe(tr.gameObject), fac)) continue;
                vus++;
                if (!tr.recepteur.HasRoomFor(d)) continue;
                float dd = (tr.transform.position - pos).sqrMagnitude;
                // dépôt sans transport (la trousse change de conteneur sur place) : seulement un râtelier voisin
                if (dd > DistanceRatelierVoisin * DistanceRatelierVoisin) continue;
                if (dd < bd) { bd = dd; best = tr; }
            }
            dist = best != null ? Mathf.Sqrt(bd) : 0f;
            return best;
        }

        public static void GetKitPrefix(ref List<GameObject> __0, out int __state) { __state = __0 != null ? __0.Count : 0; }

        // GetKit prend la première arme, le premier accessoire et le premier chapeau du râtelier sans vérifier leur classe :
        // la trousse (clone de la sacoche d'artificier, qui en garde l'adjectif d'accessoire) compléterait un kit de soldat
        // ou d'artificier. Si le râtelier contient une trousse, le kit est recalculé sans elle ; puis, pendant
        // EquipRackContent d'un ouvrier sans kit complet, la trousse seule.
        public static void GetKitPostfix(ToolRack __instance, ref List<GameObject> __0, ref bool __result, int __state)
        {
            if (!_faits || __0 == null || __instance == null) return;
            try
            {
                if (MeilleureTrousse(__instance) != null) __result = KitSansTrousse(__instance, __0, __state);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Outils] râtelier : kit recalculé sans la trousse : " + e.Message); }
            Labor l = _laborEnCours;
            if (__result || l == null || Time.frameCount != _cadreEnCours || !Activer) return;
            try
            {
                if (!OuvrierSansTrousse(l)) return;
                GameObject t = MeilleureTrousse(__instance);
                if (t == null) return;
                __0.Clear();
                __0.Add(t);
                __result = true;
                _kitTrousseSeule = true;
            }
            catch { }
        }

        static bool LireListes()
        {
            if (_listesLues) return _armes != null;
            _listesLues = true;
            _armes = AccessTools.Field(typeof(ToolRack), "Weapons").GetValue(null) as List<Ressource>;
            _accessoires = AccessTools.Field(typeof(ToolRack), "Props").GetValue(null) as List<Ressource>;
            _chapeaux = AccessTools.Field(typeof(ToolRack), "Hats").GetValue(null) as List<Ressource>;
            _classes = AccessTools.Field(typeof(ToolRack), "AllClasses").GetValue(null) as List<List<Ressource>>;
            _exclusivite = AccessTools.Field(typeof(ToolRack), "Exclusivity").GetValue(null) as Dictionary<CategorieOutil, List<Ressource>>;
            if (_armes == null || _accessoires == null || _chapeaux == null || _classes == null || _exclusivite == null)
            {
                Plugin.Log.LogError("[Outils] râtelier : listes de ToolRack illisibles, la trousse peut compléter un kit de soldat.");
                _armes = null;
                return false;
            }
            return true;
        }

        static bool EstDe(List<Ressource> liste, GameObject go)
        {
            for (int i = 0; i < liste.Count; i++) if (Apparence.Is(go, liste[i])) return true;
            return false;
        }

        static bool EstTrousse(IDescriptor d)
        {
            Factory.AssetKey k = d.AssetKey;
            return k != null && k.Name != null && _paliersTrousses.ContainsKey(k.Name);
        }

        // objets du râtelier hors trousses, dans l'ordre de StoredItems (celui de GetKit)
        static List<GameObject> HorsTrousse(ToolRack r)
        {
            _horsTrousse.Clear();
            Recepteur rc = r.recepteur;
            HashSet<IDescriptor> stock = rc != null ? rc.StoredItems : null;
            if (stock == null) return _horsTrousse;
            foreach (IDescriptor d in stock)
            {
                if (d == null || EstTrousse(d)) continue;
                GameObject go = d.GameObject;
                // pièces déclarées hors du kit ordinaire (Magique : kit de mage), comptées par leur plugin
                if (go != null && !CastleStoryRework.AI.Rateliers.EstHorsKit(go)) _horsTrousse.Add(go);
            }
            return _horsTrousse;
        }

        // même calcul que ToolRack.GetKit, trousses exclues ; la liste reçue garde ce qu'elle contenait avant l'appel
        static bool KitSansTrousse(ToolRack r, List<GameObject> liste, int depart)
        {
            if (!LireListes()) return false;
            if (depart < 0 || depart > liste.Count) depart = liste.Count;
            liste.RemoveRange(depart, liste.Count - depart);
            List<GameObject> objets = HorsTrousse(r);
            bool arme = false, acc = false, chap = false;
            CategorieOutil cat = null;
            for (int i = 0; i < objets.Count; i++)
            {
                GameObject go = objets[i];
                bool pris = false;
                if (!arme && EstDe(_armes, go)) { arme = pris = true; }
                else if (!acc && EstDe(_accessoires, go)) { acc = pris = true; }
                else if (!chap && EstDe(_chapeaux, go)) { chap = pris = true; }
                if (!pris) continue;
                liste.Add(go);
                if (cat == null) cat = Categorie(go);
            }
            _horsTrousse.Clear();
            List<Ressource> kit;
            return cat != null && _exclusivite.TryGetValue(cat, out kit) && liste.Count == kit.Count;
        }

        static CategorieOutil Categorie(GameObject go)
        {
            foreach (KeyValuePair<CategorieOutil, List<Ressource>> kv in _exclusivite)
                if (kv.Key != null && Apparence.Is(go, kv.Key)) return kv.Key;
            return null;
        }

        // HasFullKit compte les adjectifs du râtelier : la trousse y passe pour une sacoche. Recalcul sans elle.
        public static void KitCompletPostfix(ToolRack __instance, ref bool __result)
        {
            if (!__result || !_faits || __instance == null) return;
            try
            {
                if (MeilleureTrousse(__instance) == null || !LireListes()) return;
                List<GameObject> objets = HorsTrousse(__instance);
                bool complet = false;
                for (int c = 0; c < _classes.Count && !complet; c++)
                {
                    List<Ressource> cls = _classes[c];
                    bool tout = cls.Count > 0;
                    for (int i = 0; i < cls.Count && tout; i++)
                    {
                        bool trouve = false;
                        for (int j = 0; j < objets.Count && !trouve; j++) if (Apparence.Is(objets[j], cls[i])) trouve = true;
                        if (!trouve) tout = false;
                    }
                    if (tout) complet = true;
                }
                _horsTrousse.Clear();
                __result = complet;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Outils] râtelier : HasFullKit recalculé sans la trousse : " + e.Message); }
        }

        static void AccesReveil(Type ee)
        {
            try
            {
                var lire = new System.Reflection.Emit.DynamicMethod("CsrLireReveil", typeof(float), new[] { typeof(object) }, typeof(OutilsAmeliores).Module, true);
                var il = lire.GetILGenerator();
                il.Emit(System.Reflection.Emit.OpCodes.Ldarg_0);
                il.Emit(System.Reflection.Emit.OpCodes.Castclass, ee);
                il.Emit(System.Reflection.Emit.OpCodes.Ldfld, _champReveil);
                il.Emit(System.Reflection.Emit.OpCodes.Ret);
                var ecrire = new System.Reflection.Emit.DynamicMethod("CsrEcrireReveil", typeof(void), new[] { typeof(object), typeof(float) }, typeof(OutilsAmeliores).Module, true);
                il = ecrire.GetILGenerator();
                il.Emit(System.Reflection.Emit.OpCodes.Ldarg_0);
                il.Emit(System.Reflection.Emit.OpCodes.Castclass, ee);
                il.Emit(System.Reflection.Emit.OpCodes.Ldarg_1);
                il.Emit(System.Reflection.Emit.OpCodes.Stfld, _champReveil);
                il.Emit(System.Reflection.Emit.OpCodes.Ret);
                var l = (Func<object, float>)lire.CreateDelegate(typeof(Func<object, float>));
                var e = (Action<object, float>)ecrire.CreateDelegate(typeof(Action<object, float>));
                _lireReveil = l; _ecrireReveil = e;
            }
            catch (Exception ex) { Plugin.Log.LogWarning("[Outils] cadence : accès direct à ReviveTime impossible, réflexion gardée : " + ex.Message); }
        }

        // ================================================================ cadence
        public static void NouvelEvenementPostfix(AnimationEventBoard __instance, UnityEngine.Object __0)
        {
            if (_acceleres.Count == 0 || __instance == null) return;
            try
            {
                Animator a;
                if (!_animParPlanche.TryGetValue(__instance, out a))
                {
                    a = __instance.GetComponent<Animator>();
                    if (a == null) a = __instance.GetComponentInChildren<Animator>();
                    _animParPlanche[__instance] = a;
                }
                int p;
                if (a == null || !_acceleres.TryGetValue(a, out p)) return;
                var evt = __0 as Brix.Game.AI.Behaviors.AnimationEvent;
                if (evt == null) return;
                if (evt.SleepDelay <= 0f) return;                                  // rien à raccourcir : coup non compté
                IList liste = _champListe.GetValue(__instance) as IList;
                if (liste == null || liste.Count == 0) return;
                object e = liste[liste.Count - 1];
                if (!ReferenceEquals(_champEvt.GetValue(e), evt)) return;          // événement ignoré (déjà en attente)
                float now = Time.timeSinceLevelLoad;
                float reveil = _lireReveil != null ? _lireReveil(e) : (float)_champReveil.GetValue(e);
                if (Mathf.Abs(reveil - (now + evt.SleepDelay)) > 0.001f) return;    // ajouté plus tôt : pas celui-ci
                if (_ecrireReveil != null) _ecrireReveil(e, now + evt.SleepDelay / Multiplicateur(p));
                else _champReveil.SetValue(e, now + evt.SleepDelay / Multiplicateur(p));
                Compter(p);
            }
            catch { }
        }

        static void Compter(int p) { if (p == 1) _coups1++; else _coups2++; }

        static bool EtatAccelere(int etat)
        {
            if (etat == EtatHache || etat == EtatPioche) return true;
            return (etat == EtatMarteau || etat == EtatCatapulte) && Plugin.AccelererConstruction.Value;
        }

        internal static void Tick()
        {
            float now = Time.realtimeSinceStartup;
            if (now >= _prochaineVerif)
            {
                _prochaineVerif = now + 5f;
                try
                {
                    if (!_faits) EnsureClones(); else VerifierClones();
                    if (_faits && !_luaFait) MapLua();
                }
                catch (Exception e) { Plugin.Log.LogWarning("[Outils] vérification des clones : " + e.Message); }
                try { Forges(now); }
                catch (Exception e) { Plugin.Log.LogWarning("[Outils] forges : " + e.Message); }
            }
            if (_aRenvoyer.Count > 0) TraiterRenvois();
            if (now < _prochainTick) return;
            _prochainTick = now + 0.25f;
            try { Cadence(now); } catch (Exception e) { Plugin.Log.LogWarning("[Outils] cadence : " + e.Message); _prochainTick = now + 5f; }
            if (now >= _prochainJournal)
            {
                _prochainJournal = now + 60f;
                if (_coups1 + _coups2 > 0)
                {
                    Plugin.Log.LogInfo("[Outils] coups accélérés : " + _coups1 + " (palier 1), " + _coups2 + " (palier 2)");
                    _coups1 = 0; _coups2 = 0;
                }
            }
        }

        static void Cadence(float now)
        {
            bool actif = _faits && Activer && _animDe != null;
            if (!actif && _acceleres.Count == 0) return;
            if (actif && now >= _prochainRecensement) Recenser(now);
            for (int i = 0; i < _anims.Length; i++)
            {
                Animator a = _anims[i];
                if (a == null) continue;
                int voulu = 0;
                if (actif && _labors[i] != null)
                {
                    int p = Palier(_labors[i].toolbag);
                    if (p > 0 && Multiplicateur(p) > 1.001f && EtatAccelere(a.GetInteger(HashEtat))) voulu = p;
                }
                int avant;
                bool etait = _acceleres.TryGetValue(a, out avant);
                if (voulu > 0 && !Echelle.Boost(a))   // l'escalade le long d'une échelle garde sa propre vitesse
                {
                    if (!etait || avant != voulu) _acceleres[a] = voulu;
                    float k = Multiplicateur(voulu);
                    if (Mathf.Abs(a.speed - k) > 0.001f) a.speed = k;
                }
                else if (etait)
                {
                    _acceleres.Remove(a);
                    if (!Echelle.Boost(a)) a.speed = 1f;
                }
            }
        }

        static void Recenser(float now)
        {
            _prochainRecensement = now + 2.5f;
            _locos = Echelle.Personnages(false);   // liste commune avec l'échelle : un seul FindObjectsOfType toutes les 2 s
            if (_anims.Length != _locos.Length) { _anims = new Animator[_locos.Length]; _labors = new Labor[_locos.Length]; }
            for (int i = 0; i < _locos.Length; i++)
            {
                Locomotion4 l = _locos[i];
                _anims[i] = l != null ? _animDe(l) : null;
                _labors[i] = l != null ? l.GetComponent<Labor>() : null;
            }
            // nettoyage des objets détruits (sans lambda)
            if (_acceleres.Count > 0)
            {
                _animsMorts.Clear();
                foreach (Animator a in _acceleres.Keys) if (a == null) _animsMorts.Add(a);
                for (int i = 0; i < _animsMorts.Count; i++) _acceleres.Remove(_animsMorts[i]);
                _animsMorts.Clear();
            }
            if (_animParPlanche.Count > 0)
            {
                _planchesMortes.Clear();
                foreach (KeyValuePair<AnimationEventBoard, Animator> kv in _animParPlanche) if (kv.Key == null || kv.Value == null) _planchesMortes.Add(kv.Key);
                for (int i = 0; i < _planchesMortes.Count; i++) _animParPlanche.Remove(_planchesMortes[i]);
                _planchesMortes.Clear();
            }
            if (_sacs.Count > 0)
            {
                _sacsMorts.Clear();
                foreach (Toolbag tb in _sacs.Keys) if (tb == null) _sacsMorts.Add(tb);
                for (int i = 0; i < _sacsMorts.Count; i++) _sacs.Remove(_sacsMorts[i]);
                _sacsMorts.Clear();
            }
        }
    }
}

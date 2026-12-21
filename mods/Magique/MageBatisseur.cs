// Mage bâtisseur (Magique 0.2.0) : un Bricktron équipé de la baguette de bâtisseur (kit fabriqué à l'atelier de magie
// fy_Altar : baguette + cape + chapeau pointu) fait voler les matériaux d'un stockage proche jusqu'au chantier.
// Fiche : docs/design/mage-batisseur.md (et docs/design/personnages/mage-batisseur.md).
//
// Principe :
// - Kit : trois accessoires clonés à l'exécution depuis ceux du kit d'artificier (Accessories.Staff / Sachel /
//   ArtificerHat) sous les noms CsrBaguette / CsrCape / CsrChapeau, et trois recettes regroupées sous le numéro Lua 101
//   (comme Recipe.ArtificerKit) ; chaque pièce a aussi son numéro Lua (104-106, comme Recipe.Staff / Sachel /
//   ArtificerHat), sous lequel elle s'affiche dans la file de l'atelier. Les objets C# sont toujours créés
//   (sauvegardes) ; seule la publication Lua dépend de Actif et des superpositions.
// - Statut : déduit à chaque fois de l'équipement (aucun champ sauvegardé). Les clones gardent la catégorie d'outil de
//   l'artificier : les postfix sur Occupation ramènent le porteur au métier d'ouvrier (Builder).
// - Travail : préfixe de BuildGoal.GetWorkNode, sur l'hôte seulement. Le mage prend la charge à distance
//   (PickUpNode.TakeSome, transfert immédiat sans contrôle de distance ; au moins ChargesPorteesParMagie objets, dans
//   la limite de capacité du jeu), attend le temps du vol, puis la dépose dans le plan (StoreNode.StoreIn) depuis sa
//   place s'il est à portée de pose ; sinon il marche vers le bloc jusqu'à cette portée seulement (GoStoreIn interrompu
//   par une condition, repris par un Catcher), puis pose à distance. Source refusée (objet au sol, trop loin, réservé…) :
//   ramassage à pied par le code du jeu, puis même décision (pose à distance dès qu'il est à portée).
// - Visuels : arc de vol, halo, lucioles, éclat, lumière et sons (sort, pose ; jamais celui d'apparition) sur l'hôte ;
//   charges en orbite autour du buste (3 au plus, halo, luciole, lueur) sur toutes les machines qui ont le plugin
//   (l'inventaire est répliqué par le jeu).
using System;
using System.Collections.Generic;
using Brix.Engine;
using Brix.External.Factories;
using Brix.External.Factories.Templates;
using Brix.Game.AI;
using Brix.Game.AI.KnowledgeSpace;
using Brix.Game.AI.Nodes;
using Brix.Game.Components;
using Brix.Game.Semantique;
using HarmonyLib;
using MoonSharp.Interpreter;
using Motus.Behavior;
using UnityEngine;
using UnityEngine.Networking;
using CastleStoryRework.AI;

namespace CastleStoryRework.Magique
{
    /// <summary>Marque des trois pièces du kit de mage (baguette, cape, chapeau).</summary>
    public class CsrMarqueMage : MonoBehaviour
    {
        // pièces vivantes (modèles compris) : l'autel les cherche dans son contenu sans parcourir tous les stockages
        internal static readonly List<CsrMarqueMage> Vivantes = new List<CsrMarqueMage>();
        void Awake() { Vivantes.Add(this); }
        void OnDestroy() { Vivantes.Remove(this); }
    }

    /// <summary>Marque de la baguette seule : c'est elle qui fait le mage.</summary>
    public class CsrBaguetteMage : MonoBehaviour { }

    /// <summary>Garde l'apparence d'une pièce du kit. Retour en jeu (Magique 0.2.0) : une fois portées, les pièces
    /// montraient le bâton, la sacoche et la casquette d'origine ; quelque chose rétablit maillages ou matières après
    /// l'apparition. Vérifie à l'activation, toutes les 0,5 s pendant 10 s, puis toutes les 3 s.</summary>
    public class CsrApparenceMage : MonoBehaviour
    {
        public int Piece;   // 0 baguette, 1 cape, 2 chapeau (champ public : recopié par Instantiate)
        float _prochain; int _verifs;
        static readonly bool[] _note = new bool[3];
        // portée (relecture du 18/12) : porteur (Toolbag), visuel de la baguette tenu chaque image, rendus des outils
        // du jeu coupés sur ce mage (baguette seulement). Non sérialisés : jamais recopiés par Instantiate.
        [NonSerialized] internal Transform Porteur;
        [NonSerialized] internal Transform Visuel;
        [NonSerialized] internal readonly List<Renderer> Caches = new List<Renderer>();
        // pose locale de départ du repère (baguette : visuel ; cape, chapeau : repère) et échelle de la pièce, notées
        // avant la première pose sur un corps et remises au rangement ou à la désactivation (relecture du 18/12)
        [NonSerialized] internal Transform Rep, RepParent;
        [NonSerialized] internal bool PoseNotee, PoseCalee;
        [NonSerialized] internal Vector3 RepPos, RepEch, PieceEch, DernierePos;
        [NonSerialized] internal Quaternion RepRot;
        [NonSerialized] internal Toolbag Sac;
        // baguette : porteur au travail à un atelier (outil de l'atelier montré, visuel de la baguette rangé), relu à ProchainAtelier
        [NonSerialized] internal bool Atelier;
        [NonSerialized] internal float ProchainAtelier;
        [NonSerialized] internal int VersionAtelier;   // relu tout de suite quand un atelier commence (MageBatisseur._versionAteliers)
        // relecture finale : porteur désactivé puis réactivé, OnDisable a oublié le porteur (Restaurer) et aucun
        // OnEquipTool ne viendra ; la pièce encore équipée est reprise à la première image (LateUpdate : pas de
        // changement de hiérarchie pendant l'activation)
        [NonSerialized] bool _reprendre;
        void OnEnable() { _prochain = 0f; _verifs = 0; _dejaPasse = false; _reprendre = true; }
        void OnDisable() { _reprendre = false; MageBatisseur.Rallumer(this); MageBatisseur.Restaurer(this); }
        // pièce détruite pendant qu'elle est portée : la cape rattachée à l'os du porteur ne lui survit pas
        void OnDestroy()
        {
            try { if (Rep != null && !Rep.IsChildOf(transform)) Destroy(Rep.gameObject); } catch { }
        }
        internal void Refaire() { _refaire = true; }
        internal void Fenetre() { _prochain = 0f; _verifs = 0; }   // nouvelle fenêtre de 10 s (équipement)
        internal int Verifs { get { return _verifs; } }
        void LateUpdate()
        {
            // chaque image, sans allocation (après l'animation) ; aussi quand le porteur vient d'être détruit (null de Unity)
            if (_reprendre) { _reprendre = false; if (ReferenceEquals(Porteur, null)) MageBatisseur.Reprendre(this); }
            if (!ReferenceEquals(Porteur, null)) MageBatisseur.Tenir(this);
            if (_refaire) Recenser();
            Neutraliser();                                     // chaque image, sans allocation
            float t = Time.time;
            if (t < _prochain) return;
            _verifs++;
            _prochain = t + (_verifs < 20 ? 0.5f : 3f);
            if (Porteur != null) { try { MageBatisseur.Recaler(this); } catch { } }
            Recenser();   // le sous-objet « Visual » (CloneTemplate) peut être refait par le jeu : nouveaux rendus
            int i = Mathf.Clamp(Piece, 0, 2);
            if (_orig.Count > 0 && !_note[i])
            {
                _note[i] = true;
                var noms = new System.Text.StringBuilder();
                for (int k = 0; k < _orig.Count; k++) if (_orig[k] != null) noms.Append(noms.Length > 0 ? ", " : "").Append(_orig[k].name);
                Plugin.Log.LogInfo("[Mage] « " + name + " » : " + _orig.Count + " rendu(s) d'origine neutralisé(s) à chaque image (" + noms + ") ; le jeu en avait rallumé " + _rallumes + " jusqu'ici (relevé unique par pièce).");
            }
        }

        // Rendus d'origine (bâton, sacoche, chapeau d'Artificier) : test en jeu du 18/12, le jeu les réaffichait entre
        // deux contrôles (Staff, Metal, Crystal ; Satchel, boucles ; Hat, Talisman). Le jeu peut garder des références
        // à ces rendus (vision de faction, listes) : ils ne sont pas détruits, mais éteints et vidés à chaque image,
        // depuis une liste refaite au plus toutes les 0,5 s (ou dès qu'un rendu a disparu). Nos enfants « Csr… » exceptés.
        [NonSerialized] readonly List<Renderer> _orig = new List<Renderer>();
        [NonSerialized] readonly List<MeshFilter> _filtres = new List<MeshFilter>();
        [NonSerialized] bool _refaire = true;
        [NonSerialized] int _rallumes;
        [NonSerialized] bool _dejaPasse;   // la première extinction (rendus allumés à l'activation) n'est pas un rallumage du jeu
        static readonly List<Renderer> _tampon = new List<Renderer>();

        void Recenser()
        {
            _refaire = false;
            _tampon.Clear();
            GetComponentsInChildren(true, _tampon);
            _orig.Clear(); _filtres.Clear();
            for (int k = 0; k < _tampon.Count; k++)
            {
                Renderer r = _tampon[k];
                if (ApparenceMagique.SousCsr(r.transform, transform)) continue;
                _orig.Add(r);
                _filtres.Add(r.GetComponent<MeshFilter>());
            }
            _tampon.Clear();
        }

        void Neutraliser()
        {
            Mesh vide = ApparenceMagique.Vide;
            for (int k = 0; k < _orig.Count; k++)
            {
                Renderer r = _orig[k];
                if (r == null) { _refaire = true; continue; }
                if (r.enabled) { r.enabled = false; if (_dejaPasse) _rallumes++; }
                MeshFilter mf = _filtres[k];
                if (mf != null) { if (mf.sharedMesh != vide) mf.sharedMesh = vide; }
                else
                {
                    var smr = r as SkinnedMeshRenderer;
                    if (smr != null && smr.sharedMesh != vide) smr.sharedMesh = vide;
                }
            }
            _dejaPasse = _orig.Count > 0;
        }
    }

    public static class MageBatisseur
    {
        internal const int LuaRecipeId = 101;
        // Arcane 0.3.2 (issue #34, retour du 18/12 : « une baguette perdue oblige à refaire cape et chapeau ») : numéros Lua
        // propres aux pièces, comme Recipe.Staff / Sachel / ArtificerHat pour le kit d'artificier. Le bouton du menu reste
        // le kit (101) ; la file montre chaque pièce sous son nom, avec son coût, et la retire seule. Numéros Lua seulement
        // (102-103 : trousses de Logistique) : les recettes C# gardent leurs identifiants 248-250 (sauvegardes).
        internal static readonly int[] LuaPieces = { 104, 105, 106 };
        static readonly string[] NomsLuaPieces = { "CsrBaguetteMage", "CsrCapeMage", "CsrChapeauMage" };
        static readonly string[] GlobalesPieces = { "CsrRecipeBaguetteMage", "CsrRecipeCapeMage", "CsrRecipeChapeauMage" };
        internal const string NomBaguette = "CsrBaguette", NomCape = "CsrCape", NomChapeau = "CsrChapeau";

        // constantes de la fiche (hors F1)
        const float Geste = 0.6f;          // s, avant le départ des objets
        const float Arc = 1.5f;            // cases, hauteur de l'arc de vol
        const int VolsAffiches = 3;        // objets volants affichés au plus par sort
        const int ReserveVols = 24;        // vols simultanés au plus
        const int ChargeMax = 20;          // unités au plus par sort

        // ---------------------------------------------------------------- état du kit
        static bool _kitFait, _kitEchec, _luaFait, _baguetteVue;
        static int _coutCr, _coutPl, _coutTi;          // coût effectif du kit (après correction)
        static float _prochainVerifKit;
        static Factory.AssetKey _cleBaguette;
        static float _prochainKit;
        static readonly List<RecipeInfo> _recettes = new List<RecipeInfo>();
        static readonly Dictionary<string, Factory.AssetKey> _sources = new Dictionary<string, Factory.AssetKey>(); // clone → modèle
        static Type _recipeEnum;

        internal static void Init(Harmony h)
        {
            // 0.3.3 : le mage est écarté des travaux automatiques des autres plugins (trousses d'outils améliorés et
            // brouettes de Logistique), point d'extension Ouvriers.Exclus de l'IA ; décision du 20/12/2026 (#39)
            Ouvriers.Exclus.Add(l => EstMage(l));

            // recette : après la fournaise (même méthode patchée, enregistrée après elle → numéros de recette stables)
            try
            {
                Type lc = AccessTools.TypeByName("Brix.Lua.LuaCrafting");
                var reg = lc == null ? null : AccessTools.Method(lc, "Register");
                if (reg == null) throw new Exception("LuaCrafting.Register introuvable");
                h.Patch(reg, postfix: new HarmonyMethod(typeof(MageBatisseur).GetMethod("RegisterPostfix")) { priority = Priority.Low });
                Plugin.Log.LogInfo("Patch OK : mage bâtisseur (recette du kit, n° " + LuaRecipeId + ")");
            }
            catch (Exception e) { Plugin.Log.LogError("Mage bâtisseur : patch de la recette échoué : " + e.Message); }

            Patch(h, typeof(Occupation), "GetOccupationTypeFromToolbag", null, "OccupationPostfix", "métier d'ouvrier (type)");
            Patch(h, typeof(Occupation), "GetJobFromToolbag", null, "JobPostfix", "métier d'ouvrier (emploi)");
            Patch(h, typeof(Occupation), "GetAnimationArchetypeFromToolbag", null, "AnimationPostfix", "animations d'ouvrier");
            Patch(h, typeof(Toolbag), "OnEquipTool", null, "EquipementPostfix", "équipement de la baguette");
            Patch(h, typeof(Toolbag), "OnUnequipTool", null, "EquipementPostfix", "rangement de la baguette");
            // relecture du 18/12 : pièces orientées sur le corps à l'équipement, outils du jeu cachés sur un mage
            Patch(h, typeof(Toolbag), "OnEquipTool", null, "PorterPostfix", "pièces du kit posées sur le corps, outils du jeu cachés");
            Patch(h, typeof(Toolbag), "OnUnequipTool", null, "RangerPostfix", "outils du jeu rallumés au rangement");
            // le jeu recalcule le métier dans CompileToolStatistics (signal OnToolStatiticChanged) : état du kit relu juste avant
            Patch(h, typeof(Toolbag), "CompileToolStatistics", "EquipementPostfix", null, "métier recalculé à chaque changement d'équipement");
            Patch(h, typeof(Toolbag), "SelectBestTool", null, "SelectBestToolPostfix", "kit d'artificier inchangé");
            Patch(h, typeof(Builder), "get_Icon32", null, "IconePostfix", "icône du mage");
            MageNom.Init(h);   // 0.3.3 : nom affiché dans l'étiquette au-dessus de la tête (#39)
            // file de fabrication : le jeu met un kit en file pièce par pièce (3 commandes), chacune affichée et retirable
            // seule (numéros Lua 104-106) ; la lecture de la file sert encore à suivre l'autel
            PatchLambda(h, "<lua_GetQueue>", null, "FileLuaPostfix", "file de l'atelier : suivi de l'autel");
            PatchLambda(h, "<lua_AddToQueue>", "AjoutPrefix", null, "file de l'atelier : journal des commandes de kit");
            // hôte : un retrait hors bornes (commande en double, file déjà changée) est ignoré au lieu de lever une exception
            Patch(h, AccessTools.TypeByName("Brix.Game.Components.CraftingLabor"), "RemoveRecipeAt", "RetraitHorsBornesPrefix", null, "file de l'atelier : retrait hors bornes ignoré");
            // journal de la chaîne du kit (retour joueur : « le mage n'est jamais fabriqué ») : pièce finie, kit complet au râtelier
            Patch(h, typeof(CraftingStation), "Finish", null, "PieceFiniePostfix", "journal : pièce du kit fabriquée");
            // retour joueur (14/12) : « seulement le bâton qui reste dedans ». Le jeu ne voit comme produit à emporter que
            // celui de la recette EN COURS : dès que la cape démarre, la baguette n'est plus ni produit ni ingrédient,
            // personne ne la sort, et elle occupe la seule place d'outil de l'autel (Outil -> 1) : la cape attend sans fin.
            Patch(h, TypeInventaireAtelier(), "ItemToPickup", null, "ProduitAEmporterPostfix", "pièce du kit finie emportée de l'autel");
            Patch(h, typeof(CraftingStation), "ProductionIs", null, "ProductionIsPostfix", "pièce du kit finie reconnue comme produit");
            Patch(h, typeof(ToolRack), "GetKit", null, "KitRatelierPostfix", "journal : kit de mage complet sur un râtelier", Priority.Low);
            // retour joueur (18/12) : râtelier mélangé, chapeau du mage impossible à reprendre (RatelierMage.cs)
            try { RatelierMage.Init(h); }
            catch (Exception e) { Plugin.Log.LogError("Mage bâtisseur : râtelier mélangé : " + e.Message); }
            try { PiecesEgarees.Init(); }
            catch (Exception e) { Plugin.Log.LogError("Mage bâtisseur : pièces égarées : " + e.Message); }
            // retour joueur (18/12, 19:20) : déséquiper sur un râtelier sans effet (le porteur du kit passe pour un ouvrier)
            // postfix bas : après OutilsAmeliores.ActionRatelierPostfix de Logistique
            Patch(h, typeof(ToolRack), "GetContextualActionFor", null, "RatelierContextuelPostfix", "déséquiper : clic droit sur un râtelier", Priority.Low);
            Patch(h, typeof(Recepteur), "HasRoomForAllOf", "ToutLeSacPrefix", null, "déséquiper : seules les pièces du kit comptent pour le râtelier");
            Patch(h, typeof(ToolNode), "GoStoreToolsInRack", "OrdreRatelierPrefix", null, "déséquiper : journal de l'ordre reçu");
            // 20/12 : chemin de l'ordre (roue « ranger au râtelier » ou « déséquiper ») ; le clic droit n'y passe pas
            Patch(h, AccessTools.TypeByName("Brix.Game.Network.UNetContextualCmd"), "CmdUnequipIntoRack", "RoueRatelierPrefix", null, "déséquiper : journal de la roue (ranger au râtelier)");
            Patch(h, AccessTools.TypeByName("Brix.Game.Network.UNetContextualCmd"), "CmdUnequipAllTools", "RoueToutLacherPrefix", null, "déséquiper : journal de la roue (tout lâcher)");
            Patch(h, typeof(ToolNode), "StoreToolsIn", "RangerKitPrefix", "RangerKitPostfix", "déséquiper : journal du rangement au râtelier");
            // 20/12 : ordre de groupe vers un râtelier qui n'a de place que pour le premier kit arrivé (renvoi vers un autre râtelier)
            Patch(h, AccessTools.TypeByName("Brix.Input.ContextualOrders.ContextualActor"), "SendOrder", "OrdreJoueurPrefix", null, "déséquiper : ordre du clic droit noté");
            // classe distincte : son __state (int) ne doit pas écraser celui de RangerKitPrefix (bool, même méthode StoreToolsIn)
            Patch(h, typeof(ToolNode), "StoreToolsIn", "RenvoiPrefix", "RenvoiPostfix", "déséquiper : râtelier plein à l'arrivée, renvoi vers un autre râtelier", -1, typeof(Renvoi));
            try
            {
                var m = AccessTools.Method(typeof(ToolRack), "StoreFromToolBag", new Type[] { typeof(Tool) });
                if (m == null) throw new Exception("ToolRack.StoreFromToolBag(Tool) introuvable");
                h.Patch(m, prefix: new HarmonyMethod(typeof(MageBatisseur).GetMethod("RendrePiecePrefix")),
                        postfix: new HarmonyMethod(typeof(MageBatisseur).GetMethod("RendrePiecePostfix")));
                Plugin.Log.LogInfo("Patch OK : mage bâtisseur (déséquiper : journal de chaque pièce rendue)");
            }
            catch (Exception e) { Plugin.Log.LogError("Mage bâtisseur : patch « pièce rendue au râtelier » échoué : " + e.Message); }
            Patch(h, typeof(BuildGoal), "GetWorkNode", "GetWorkNodePrefix", null, "lévitation des matériaux");
            // refus de travaux (postfix bas : après Livraison de l'IA, avant Bloques qui est en dernier)
            Patch(h, typeof(BuildGoal), "IsMatchFor", null, "BuildIsMatchForPostfix", "pas de démolition de plan", Priority.Low);
            string[] jamais = { "DigGoal", "LandscapeGoal", "TreeGoal", "NatureHarvestGoal", "BuildStairsGoal" };
            foreach (string n in jamais)
                Patch(h, AccessTools.TypeByName("Brix.Game.AI." + n), "IsMatchFor", null, "JamaisPostfix", "refus " + n, Priority.Low);
            string[] specialise = { "CleanUpGoal", "LitterGoal", "TransformGoal", "RepairGoal" };
            foreach (string n in specialise)
                Patch(h, AccessTools.TypeByName("Brix.Game.AI." + n), "IsMatchFor", null, "SpecialisePostfix", "refus " + n + " (Specialise)", Priority.Low);
            // ateliers (billot, forge, métier à tisser…) : demande du 21/12/2026 « Le mage batisseur peut travailler aux
            // ateliers mais il doit avoir l'outil associé en main le temps de faire puis reprend sa baguette ». Le refus
            // de CanWork (Arcane 0.3.4) est retiré. Le jeu met lui-même l'outil de l'atelier en main au début du travail
            // (AnimationNodes.Work → Toolbag.EquipMagicalTool(Working.RecommendedTools[animation]) : hache au billot,
            // marteau à la forge) ; OutilsCaches le cachait sur un mage. CraftingState.RefreshWorking (crochet de la
            // variable synchronisée « travail en cours », appelé chez l'hôte et chez chaque invité) tient la liste des
            // ateliers au travail ; la baguette (Tenir, chaque image) y cherche son porteur : outil montré, baguette
            // rangée, puis l'inverse à la fin du travail.
            Patch(h, typeof(CraftingState), "RefreshWorking", null, "TravailAtelierPostfix", "outil de l'atelier en main, baguette rangée pendant le travail");
            // invité arrivé pendant un travail : l'état initial de OnDeserialize écrit « travail en cours » sans appeler
            // le crochet RefreshWorking (relecture du 21/12/2026)
            Patch(h, typeof(CraftingState), "OnDeserialize", null, "EtatInitialAtelierPostfix", "atelier déjà au travail à l'arrivée d'un invité");
            // chaque ordre de l'atelier (apporter, ranger) inscrit l'ouvrier comme opérateur (Hire) et HasRoomFor n'admet
            // que lui : un mage qui a apporté les troncs bloquait le billot. Un ouvrier ordinaire peut le remplacer
            // (son Hire congédie le mage sans annuler ses ordres en cours).
            Patch(h, typeof(CraftingStation), "HasRoomFor", null, "AtelierPlacePostfix", "atelier rendu aux ouvriers", Priority.Low);

            try
            {
                UnityEngine.SceneManagement.SceneManager.sceneLoaded += SceneChargee;
                Plugin.Log.LogInfo("Patch OK : mage bâtisseur (visuels éteints au changement de scène)");
            }
            catch (Exception e) { Plugin.Log.LogError("Mage bâtisseur : SceneManager.sceneLoaded : " + e.Message); }

            // rien dans les mains : la charge flotte au-dessus de la baguette (point d'extension de l'IA)
            try
            {
                Portage.MainsVides.Add(MainsVidesMage);
                Plugin.Log.LogInfo("Patch OK : mage bâtisseur (charge qui flotte, Portage.MainsVides)");
            }
            catch (Exception e) { Plugin.Log.LogError("Mage bâtisseur : Portage.MainsVides : " + e.Message); }
        }

        // classe : celle qui déclare les méthodes du patch (MageBatisseur par défaut). HarmonyX range __state par classe
        // patchante : deux patchs d'une même méthode qui ont chacun un __state doivent venir de deux classes distinctes.
        static void Patch(Harmony h, Type t, string methode, string prefix, string postfix, string libelle, int priorite = -1, Type classe = null)
        {
            try
            {
                if (t == null) throw new Exception("type introuvable");
                var m = AccessTools.Method(t, methode);
                if (m == null) throw new Exception(t.Name + "." + methode + " introuvable");
                if (classe == null) classe = typeof(MageBatisseur);
                HarmonyMethod pre = null, post = null;
                if (prefix != null) { pre = new HarmonyMethod(classe.GetMethod(prefix)); if (priorite >= 0) pre.priority = priorite; }
                if (postfix != null) { post = new HarmonyMethod(classe.GetMethod(postfix)); if (priorite >= 0) post.priority = priorite; }
                h.Patch(m, prefix: pre, postfix: post);
                Plugin.Log.LogInfo("Patch OK : mage bâtisseur (" + libelle + ")");
            }
            catch (Exception e) { Plugin.Log.LogError("Mage bâtisseur : patch « " + libelle + " » échoué : " + e.Message); }
        }

        static bool Actif { get { return Plugin.MageActif != null && Plugin.MageActif.Value; } }

        // fonctions Lua de CraftingStation : lambdas privées « <lua_Xxx>m__N » (nom du compilateur, d'où la recherche par préfixe)
        static void PatchLambda(Harmony h, string prefixeNom, string prefix, string postfix, string libelle)
        {
            try
            {
                System.Reflection.MethodInfo m = null;
                foreach (var mi in typeof(CraftingStation).GetMethods(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static))
                    if (mi.Name.StartsWith(prefixeNom, StringComparison.Ordinal)) { m = mi; break; }
                if (m == null) throw new Exception("CraftingStation." + prefixeNom + "… introuvable");
                h.Patch(m, prefix: prefix == null ? null : new HarmonyMethod(typeof(MageBatisseur).GetMethod(prefix)),
                           postfix: postfix == null ? null : new HarmonyMethod(typeof(MageBatisseur).GetMethod(postfix)));
                Plugin.Log.LogInfo("Patch OK : mage bâtisseur (" + libelle + ", " + m.Name + ")");
            }
            catch (Exception e) { Plugin.Log.LogError("Mage bâtisseur : patch « " + libelle + " » échoué : " + e.Message); }
        }

        // ================================================================ file de fabrication (1 pièce = 1 ligne)
        // CraftingStation.lua_AddToQueue met en file chaque RecipeInfo du kit (CallCmdcraftingQueueRecipe une fois par
        // pièce), comme pour le kit d'artificier du jeu, dont les pièces s'affichent sous leur propre nom. Jusqu'à 0.3.1,
        // nos pièces n'avaient que le numéro Lua 101 (la file montrait trois fois « Kit de mage » : regroupées en une
        // ligne, retirées ensemble). Depuis 0.3.2 (issue #34), chaque pièce a son numéro Lua (MapLua) : la file du jeu
        // les montre une à une, avec leur coût, et en retire une seule, sans aide.
        static Func<CraftingStation> _stationChoisie;
        static bool _accesFileEchec;
        static float _prochainJournalFile;
        static int _journauxTus;

        static bool AccesFile()
        {
            if (_stationChoisie != null) return true;
            if (_accesFileEchec) return false;
            try
            {
                _stationChoisie = (Func<CraftingStation>)Delegate.CreateDelegate(typeof(Func<CraftingStation>), AccessTools.Method(typeof(CraftingStation), "SelectedStation"));
                return true;
            }
            catch (Exception e)
            {
                _accesFileEchec = true;
                Plugin.Log.LogError("[Mage] kit : accès à l'atelier choisi impossible (" + e.Message + ") : l'autel ne sera suivi qu'à la commande.");
                return false;
            }
        }

        // rang de la pièce dans le kit (0 baguette, 1 cape, 2 chapeau), -1 si ce n'est pas une pièce du kit de mage
        static int Piece(RecipeInfo r)
        {
            if (r == null) return -1;
            for (int i = 0; i < _recettes.Count; i++) if (_recettes[i].id == r.id) return i;
            return -1;
        }

        static bool JournalFilePermis()
        {
            if (Time.realtimeSinceStartup < _prochainJournalFile) { _journauxTus++; return false; }
            _prochainJournalFile = Time.realtimeSinceStartup + 10f;
            return true;
        }

        static string Tus()
        {
            if (_journauxTus == 0) return "";
            string s = " (" + _journauxTus + " ligne(s) semblable(s) tue(s) depuis la précédente)";
            _journauxTus = 0;
            return s;
        }

        // la file affichée n'est plus modifiée : sa lecture démarre seulement le suivi de l'autel
        public static void FileLuaPostfix()
        {
            try
            {
                if (_recettes.Count != 3 || !AccesFile()) return;
                CraftingStation st = _stationChoisie();
                if (st == null || st.IsNullOrReleased()) return;   // même test que la fonction Lua d'origine
                SuivreSiKit(st, st.QueuedRecipes);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Mage] kit : file de l'atelier : " + e.Message); }
        }

        // CraftingLabor.RemoveRecipeAt(int) : QueuedRecipes.RemoveAt sans contrôle → ArgumentOutOfRangeException sur l'hôte
        public static bool RetraitHorsBornesPrefix(CraftingLabor __instance, int __0)
        {
            try
            {
                if (__instance == null) return true;
                List<RecipeInfo> q = __instance.QueuedRecipes;
                if (q == null || (__0 >= 0 && __0 < q.Count)) return true;
                if (JournalFilePermis())
                    Plugin.Log.LogInfo("[Mage] file de l'atelier : retrait de l'entrée " + (__0 + 1) + " ignoré (file de " + q.Count + " entrée(s))." + Tus());
                return false;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Mage] file de l'atelier : contrôle du retrait : " + e.Message); return true; }
        }

        // Le suivi de l'autel ne démarrait qu'avec AjoutPrefix, qui n'a pas reconnu la commande dans la partie du 14/12 :
        // il démarre aussi dès que la file affichée d'un atelier contient une pièce du kit.
        static void SuivreSiKit(CraftingStation st, List<RecipeInfo> q)
        {
            if (q == null || ReferenceEquals(st, _stationKit)) return;
            for (int i = 0; i < q.Count; i++)
                if (Piece(q[i]) >= 0)
                {
                    _stationKit = st; _prochainDiagKit = 0f; _dernierDiagKit = null; _recetteSuivie = -1; _pieceDansAutel = null;
                    Plugin.Log.LogInfo("[Mage] kit : pièce du kit vue dans la file de « " + st.name + " » (" + q.Count + " entrée(s), modèle " + Empreinte(st.transform) + ") : suivi de l'atelier.");
                    return;
                }
        }

        static string Empreinte(Transform t)
        {
            for (; t != null; t = t.parent)
            {
                FactoryImprint fi = t.GetComponent<FactoryImprint>();
                if (fi != null && fi.AssetKey != null) return fi.AssetKey.Factory + "." + fi.AssetKey.Name;
            }
            return "?";
        }

        static bool _ajoutTypeSignale;
        static bool _lectureSignalee;
        static bool _diagArgsFait;
        static System.Reflection.MethodInfo _getGenerique;
        static readonly Dictionary<Type, System.Reflection.MethodInfo> _getParType = new Dictionary<Type, System.Reflection.MethodInfo>();
        static readonly Dictionary<Type, System.Reflection.FieldInfo> _champProxy = new Dictionary<Type, System.Reflection.FieldInfo>();

        // Cause (rapport du 18/12, 17:40) : CraftingStation.AddToQueue lit sa recette par
        // args.AsEnum<LuaRecipe>(0) = args.AsUserData<LuaEnumProxy<LuaRecipe>>(0).value (MoonSharp modifié du jeu).
        // La valeur Lua est donc un UserDataStruct<LuaEnumProxy<LuaRecipe>> : UnderlyingType = LuaEnumProxy<LuaRecipe>
        // (ni énumération ni primitif, l'ancien correctif sautait sa lecture) et ToObject<object>() rend le Type du
        // descripteur (LuaRecipe). On lit maintenant Get<LuaEnumProxy<T>>() puis son champ « value ».
        static object LireValeur(DynValue a)
        {
            try
            {
                IUserData ud = a.UserData;
                Type t = ud != null ? ud.UnderlyingType : null;
                if (t != null && ud.HasValue())
                {
                    bool proxy = t.IsValueType && t.IsGenericType && t.GetGenericTypeDefinition().Name.StartsWith("LuaEnumProxy");
                    if (t.IsEnum || t.IsPrimitive || proxy)
                    {
                        System.Reflection.MethodInfo m;
                        if (!_getParType.TryGetValue(t, out m))
                        {
                            if (_getGenerique == null)
                                // relecture du 18/12 : la méthode générique Get<T>() sans paramètre (GetMethod(nom, types) peut la manquer)
                                foreach (System.Reflection.MethodInfo g in typeof(IUserData).GetMethods())
                                    if (g.Name == "Get" && g.IsGenericMethodDefinition && g.GetParameters().Length == 0) { _getGenerique = g; break; }
                            m = _getGenerique != null && _getGenerique.IsGenericMethodDefinition ? _getGenerique.MakeGenericMethod(t) : null;
                            _getParType[t] = m;
                        }
                        if (m != null)
                        {
                            object v = m.Invoke(ud, null);
                            if (!proxy || v == null) return v;
                            System.Reflection.FieldInfo f;
                            if (!_champProxy.TryGetValue(t, out f))
                            {
                                f = t.GetField("value", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                                _champProxy[t] = f;
                            }
                            if (f != null) return f.GetValue(v);
                        }
                        if (!_lectureSignalee)
                        {
                            _lectureSignalee = true;
                            Plugin.Log.LogWarning("[Mage] commande d'atelier : lecture de " + t.Name + " impossible (Get<T> ou champ « value » introuvable), repli sur ToObject.");
                        }
                    }
                }
            }
            catch (Exception e)
            {
                if (!_lectureSignalee)
                {
                    _lectureSignalee = true;
                    Plugin.Log.LogWarning("[Mage] commande d'atelier : lecture par Get<T> impossible (" + (e.InnerException ?? e).Message + "), repli sur ToObject.");
                }
            }
            object o = null;
            try { o = a.ToObject<object>(); } catch { }
            return o;   // un Type ici (descripteur sans valeur) est sauté par l'appelant
        }

        // Diagnostic unique : forme exacte des arguments reçus, pour conclure en jeu si la lecture échoue encore.
        static void DiagArguments(CallbackArguments args)
        {
            if (_diagArgsFait) return;
            _diagArgsFait = true;
            try
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder("[Mage] kit : diagnostic de la commande d'atelier : ");
                sb.Append(args.Count).Append(" argument(s), appel de méthode ").Append(args.IsMethodCall ? "oui" : "non");
                for (int i = 0; i < args.Count && i < 4; i++)
                {
                    DynValue a = args[i];
                    sb.Append(" ; n° ").Append(i).Append(" : ").Append(a.Type);
                    if (a.Type != DataType.UserData) { sb.Append(" = ").Append(a.ToPrintString()); continue; }
                    IUserData ud = a.UserData;
                    if (ud == null) { sb.Append(" (UserData nul)"); continue; }
                    Type ut = null; bool val = false; Type dt = null;
                    try { ut = ud.UnderlyingType; } catch { }
                    try { val = ud.HasValue(); } catch { }
                    try { dt = ud.Descriptor != null ? ud.Descriptor.Type : null; } catch { }
                    object o = null;
                    try { o = a.ToObject<object>(); } catch { }
                    sb.Append(" (classe ").Append(ud.GetType().Name)
                      .Append(", valeur ").Append(val ? "oui" : "non")
                      .Append(", type sous-jacent ").Append(ut != null ? ut.FullName : "nul")
                      .Append(", descripteur ").Append(dt != null ? dt.FullName : "nul")
                      .Append(", ToObject ").Append(o != null ? o.GetType().Name + " « " + o + " »" : "nul").Append(")");
                }
                Plugin.Log.LogInfo(sb.ToString());
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Mage] kit : diagnostic de la commande : " + e.Message); }
        }

        public static void AjoutPrefix(CallbackArguments __1)
        {
            try
            {
                if (__1.Count < 1) return;
                // La recette est le premier argument lisible : on saute un userdata sans valeur (descripteur statique,
                // self d'un appel « : ») ou dont la lecture rend un Type.
                int n = 0; bool lu = false; object nonLu = null;
                for (int i = 0; i < __1.Count && i < 4 && !lu; i++)
                {
                    DynValue a = __1[i];
                    if (a.Type == DataType.Number) { n = (int)a.Number; lu = true; }
                    else if (a.Type == DataType.UserData)
                    {
                        object o = LireValeur(a);
                        if (o == null || o is Type) { if (nonLu == null) nonLu = o; continue; }
                        try { n = Convert.ToInt32(o); lu = true; }
                        catch { if (nonLu == null) nonLu = o; }
                    }
                    else if (nonLu == null) nonLu = "type Lua " + a.Type;
                }
                if (!lu)
                {
                    if (!_ajoutTypeSignale)
                    {
                        _ajoutTypeSignale = true;
                        Plugin.Log.LogInfo("[Mage] kit : commande d'atelier non lue (" + (nonLu != null ? nonLu.GetType().FullName + " : " + nonLu : "aucune valeur") + ").");
                        DiagArguments(__1);
                    }
                    return;
                }
                if (n != LuaRecipeId) return;
                DiagArguments(__1);   // une fois, sur la première commande de kit reconnue : confirme la forme lue
                if (AccesFile()) { CraftingStation st = _stationChoisie(); if (st != null && !st.IsNullOrReleased()) { _stationKit = st; _prochainDiagKit = 0f; _dernierDiagKit = null; _recetteSuivie = -1; _pieceDansAutel = null; } }
                if (!JournalFilePermis()) return;
                Plugin.Log.LogInfo("[Mage] kit : commande d'un kit de mage → " + _recettes.Count + " pièces mises en file (baguette, cape, chapeau), " +
                                   "coût total " + _coutCr + " cristal purifié, " + _coutPl + " planche(s), " + _coutTi + " tissu(s), payé une fois ; " +
                                   "une ligne par pièce dans la file, retirable seule." + Tus());
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Mage] kit : journal de commande : " + e.Message); }
        }

        // ---------------------------------------------------------------- journal de la chaîne du kit
        // Retour joueur (13/12) : « le mage n'est jamais fabriqué ». Le journal de cette partie ne disait rien après la
        // publication de la recette : chaque étape a maintenant sa ligne (commande, état de l'autel tant qu'une pièce est en
        // file, pièce fabriquée, kit complet sur un râtelier, ouvrier qui prend la baguette : EquipementPostfix).
        static CraftingStation _stationKit;           // autel où le joueur a commandé le dernier kit (machine qui commande)
        static float _prochainDiagKit;
        static string _dernierDiagKit;
        static readonly HashSet<int> _ratteliersSignales = new HashSet<int>();
        // Précision du joueur : « la commande reste dans la file sans avancer, j'ai juste vu le bâton rester dans
        // l'atelier ». Suivi léger toutes les 2 s : recette démarrée, pièce posée dans l'autel, pièce retirée.
        static float _prochainSuiviKit;
        static int _recetteSuivie = -1;               // n° de la recette en cours à l'autel au dernier passage (-1 : aucune)
        static GameObject _pieceDansAutel;            // pièce du kit vue dans l'autel au dernier passage
        static float _pieceDepuis;

        // type du champ « inventory » de l'atelier (classe sans espace de noms, peut-être imbriquée) : pas de nom en dur
        static Type TypeInventaireAtelier()
        {
            var f = AccessTools.Field(typeof(CraftingStation), "inventory");
            return f != null ? f.FieldType : AccessTools.TypeByName("CraftingInventory");
        }

        static System.Reflection.FieldInfo _champRecepteurInventaire;
        static bool _emporterSignale, _emporterCoupe;

        // une pièce du kit finie (marque CsrMarqueMage) posée dans ce récepteur, ou null.
        // Pas de filtre sur l'état des pièces : une pièce rangée dans l'autel peut être inactive ou rattachée ailleurs.
        static bool _diagStockSignale;
        static GameObject PieceStockee(Recepteur rec)
        {
            if (rec == null || CsrMarqueMage.Vivantes.Count == 0) return null;
            // parcours sans liste intermédiaire (relecture finale : appelé souvent par l'inventaire de l'atelier)
            var s = rec.StoredGameObjectsSlinq;
            int n = 0;
            while (s.current.isSome)
            {
                GameObject g = s.current.value;
                n++;
                if (g != null && (g.GetComponent<CsrMarqueMage>() != null || g.GetComponentInChildren<CsrMarqueMage>(true) != null))
                {
                    s.Dispose();
                    return g;
                }
                s.Skip();
            }
            if (!_diagStockSignale && _stationKit != null && ReferenceEquals(rec, _stationKit.recepteur) && n > 0)
            {
                _diagStockSignale = true;
                List<GameObject> stock = rec.StoredGameObjectsSlinq.ToList();   // diagnostic unique
                var noms = new System.Text.StringBuilder();
                foreach (GameObject g in stock) if (g != null) noms.Append(g.name).Append(" (actif ").Append(g.activeInHierarchy ? "oui" : "non").Append(") ");
                Plugin.Log.LogInfo("[Mage] kit : objets stockés dans « " + _stationKit.name + " » : " + noms + "— aucune pièce marquée du kit ; " +
                                   CsrMarqueMage.Vivantes.Count + " pièce(s) marquée(s) connue(s).");
            }
            return null;
        }

        public static void ProduitAEmporterPostfix(object __instance, ref GameObject __0, ref bool __result)
        {
            if (__result || _emporterCoupe || CsrMarqueMage.Vivantes.Count == 0) return;
            try
            {
                if (_champRecepteurInventaire == null) _champRecepteurInventaire = AccessTools.Field(__instance.GetType(), "recepteur");
                Recepteur rec = _champRecepteurInventaire != null ? _champRecepteurInventaire.GetValue(__instance) as Recepteur : null;
                if (rec == null || _stationKit == null || !ReferenceEquals(rec, _stationKit.recepteur)) return;
                GameObject piece = PieceStockee(rec);
                if (piece == null) return;
                __0 = piece; __result = true;
                if (!_emporterSignale)
                {
                    _emporterSignale = true;
                    Plugin.Log.LogInfo("[Mage] kit : " + NomPiece(piece) + " finie dans « " + rec.name + " » donnée à emporter (la recette suivante attendait sa place).");
                }
            }
            catch (Exception e) { _emporterCoupe = true; Plugin.Log.LogWarning("[Mage] kit : pièce à emporter, correctif coupé pour la session : " + e.Message); }
        }

        // ProductionIs(Ressource) : la pièce du kit finie, encore dans l'autel, compte comme production à emporter
        public static void ProductionIsPostfix(CraftingStation __instance, Ressource __0, ref bool __result)
        {
            if (__result || __0 == null || _emporterCoupe || CsrMarqueMage.Vivantes.Count == 0) return;
            if (_stationKit == null || !ReferenceEquals(__instance, _stationKit)) return;
            try
            {
                GameObject piece = PieceStockee(__instance.recepteur);
                if (piece == null) return;
                Ressource r = Apparence.PrincipaleOf(piece);
                if (r != null && r.Equals(__0)) __result = true;
            }
            catch (Exception e) { _emporterCoupe = true; Plugin.Log.LogWarning("[Mage] kit : produit de l'autel, correctif coupé pour la session : " + e.Message); }
        }

        public static void PieceFiniePostfix(CraftingStation __instance, Recipe __0)
        {
            try
            {
                if (__0 == null) return;
                int p = Piece(__0.Info);
                if (p < 0) return;
                Plugin.Log.LogInfo("[Mage] kit : " + (p == 0 ? "baguette" : p == 1 ? "cape" : "chapeau") + " du mage fabriqué(e) à « " +
                                   (__instance != null ? __instance.name : "?") + " » (recette n° " + __0.Info.id + ").");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Mage] kit : journal de fabrication : " + e.Message); }
        }

        // appelé souvent (recherche de kit) : ne coûte qu'un test tant que le résultat est faux, une ligne par râtelier
        public static void KitRatelierPostfix(ToolRack __instance, List<GameObject> __0, bool __result)
        {
            try
            {
                if (!__result || __instance == null || __0 == null || __0.Count == 0) return;
                bool baguette = false;
                for (int i = 0; i < __0.Count; i++)
                    if (__0[i] != null && __0[i].GetComponent<CsrBaguetteMage>() != null) { baguette = true; break; }
                if (!baguette || !_ratteliersSignales.Add(__instance.GetInstanceID())) return;
                Plugin.Log.LogInfo("[Mage] kit : kit de mage complet sur le râtelier « " + __instance.name + " » (" + __0.Count +
                                   " pièce(s)) : un ouvrier peut le prendre.");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Mage] kit : journal du râtelier : " + e.Message); }
        }

        // ---------------------------------------------------------------- déséquiper sur un râtelier
        // Retour joueur (18/12, 19:20) : « il ne peut se déséquiper, je lui donne l'ordre sur un râtelier sans effet ».
        // Cause : ToolRack.GetContextualActionFor ne propose GoStoreInRack (ranger l'équipement) qu'à un Bricktron dont
        // le métier n'est pas ouvrier (OccupationType != Builder). Or OccupationPostfix fait passer le porteur du kit
        // pour un ouvrier : le clic droit tombait sur GoPickUpFrom (prendre dans le râtelier vide), sans rien faire.
        // Le porteur du kit reçoit donc GoStoreInRack comme l'artificier d'origine ; la roue (UnequipIntoRack) passait
        // déjà par le même ordre.
        static readonly Dictionary<int, int> _refusRatelier = new Dictionary<int, int>();   // couple Bricktron/râtelier -> code du refus déjà écrit

        static string RefusRatelier(ToolRack rack, Labor labor)
        {
            if (rack == null || labor == null || labor.Profession == null || labor.Profession.toolbag == null) return "Bricktron ou râtelier absent";
            if (!rack.recepteur.HasRoomForAllOf(labor.Profession.toolbag))
                return "le râtelier n'a pas de place pour les pièces du kit (" + DetailPieces(rack.recepteur, labor.Profession.toolbag) +
                       " ; contenu [" + Court(rack.recepteur.ContentDescription) + "], place [" + Court(rack.recepteur.CurrentCapacity) + "])";
            if (!rack.HasRoomForKit()) return "râtelier plein ou réservé à un autre kit (contenu [" + Court(rack.recepteur.ContentDescription) + "])";
            return null;
        }

        // « pièce : oui/non » pour chaque objet du sac ; les outils d'ouvrier (hache…) sont marqués « hors kit »
        static string DetailPieces(Recepteur rec, Toolbag tb)
        {
            List<GameObject> outils = new List<GameObject>();
            tb.Tools(ref outils);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < outils.Count; i++)
            {
                GameObject go = outils[i];
                if (go == null) continue;
                if (sb.Length > 0) sb.Append(", ");
                bool kit = go.GetComponent<CsrMarqueMage>() != null;
                sb.Append(go.name).Append(kit ? "" : " (hors kit)").Append(" : ").Append(rec.HasRoomFor(go) ? "accepté" : "refusé");
            }
            return sb.Length > 0 ? sb.ToString() : "sac vide";
        }

        // Retour joueur (18/12, 20:05) : « aucune action n'est faite après l'ordre donné ». Journal : « le râtelier n'a pas de
        // place pour toutes les pièces portées ». Recepteur.HasRoomForAllOf(Toolbag) exige que TOUT le sac tienne sur le
        // râtelier ; le porteur du kit, compté comme ouvrier, garde aussi son outil d'ouvrier (hache), qu'aucun râtelier
        // n'accepte. Pour le sac d'un porteur et le récepteur d'un râtelier, seules les pièces du kit comptent ; les autres
        // restent dans le sac (StoreFromToolBag passe un outil refusé sans erreur).
        [ThreadStatic] static List<GameObject> _outilsTest;
        public static bool ToutLeSacPrefix(Recepteur __instance, Toolbag __0, ref bool __result)
        {
            try
            {
                if (__instance == null || __0 == null || !EstPorteur(__0) || __instance.GetComponent<ToolRack>() == null) return true;
                if (_outilsTest == null) _outilsTest = new List<GameObject>();
                _outilsTest.Clear();
                __0.Tools(ref _outilsTest);
                int pieces = 0;
                bool ok = true;
                for (int i = 0; i < _outilsTest.Count && ok; i++)
                {
                    GameObject go = _outilsTest[i];
                    if (go == null || go.GetComponent<CsrMarqueMage>() == null) continue;
                    pieces++;
                    ok = __instance.HasRoomFor(go);
                }
                _outilsTest.Clear();
                if (pieces == 0) return true;
                __result = ok;
                return false;
            }
            catch { return true; }
        }

        public static void RatelierContextuelPostfix(ToolRack __instance, Labor __0, ref OrderPackage<Labor> __result)
        {
            try
            {
                Labor labor = __0;
                if (__instance == null || labor == null || labor.Profession == null || !EstPorteur(labor.Profession.toolbag)) return;
                // 20/12 : un ordre avec valeur (OrderPackage<Labor, GameObject>) ne remplit que InstructionValue, jamais
                // Instruction : l'ancien test ne reconnaissait aucun ordre. GoStoreInto (ranger ce qu'il tient en main) reste
                // remplacé par GoStoreInRack, comme c'était le cas de fait : « déséquiper » range d'abord le kit.
                if (EstOrdre(__result, Order.AboutTools.GoStoreInRack)) return;
                // appelé aussi au survol, à chaque image : test du jeu d'abord, aucune chaîne construite sans ligne à écrire
                if (__instance.HasRoomForEquipmentOf(labor))
                {
                    __result = Order.Package.OfGameObject(Order.AboutTools.GoStoreInRack, __instance.gameObject, Labor.DecisionSource.User);
                    return;
                }
                // le jeu propose de s'équiper du kit complet du râtelier : pas un refus
                if (EstOrdre(__result, Order.AboutTools.GoEquipRackContent)) return;
                // une ligne par couple Bricktron/râtelier et par raison
                int cle = labor.GetInstanceID() ^ (__instance.GetInstanceID() * 397);
                int code = !__instance.recepteur.HasRoomForAllOf(labor.Profession.toolbag) ? 1 : 2;
                int avant;
                if (_refusRatelier.TryGetValue(cle, out avant) && avant == code) return;
                if (_refusRatelier.Count > 200) _refusRatelier.Clear();
                _refusRatelier[cle] = code;
                string raison = RefusRatelier(__instance, labor) ?? "raison inconnue";
                Plugin.Log.LogInfo("[Mage] déséquiper : " + Nom(labor) + " ne peut pas ranger son kit sur « " + __instance.name + " » : " + raison + ".");
            }
            catch (Exception e) { if (!_averti) { _averti = true; Plugin.Log.LogWarning("[Mage] déséquiper (clic droit) : " + e); } }
        }

        // ---------------------------------------------------------------- journal du déséquipement (20/12)
        // Une ligne par ordre, pour tout Bricktron qui porte une pièce du kit (porteur ou non) : chemin (roue ou clic droit),
        // ordre exécuté, arrivée au râtelier et raison d'un refus. Les répétitions de la boucle du jeu (ToolNode.GoStoreTools
        // recommence tant que le métier n'est pas ouvrier) sont tues puis comptées.
        struct Note { public float Prochain; public int Tus; }
        static readonly Dictionary<int, Note> _notes = new Dictionary<int, Note>();
        const int CanalRoue = 0, CanalOrdre = 1, CanalRefus = 2, CanalBilan = 3;

        // -1 : ligne à taire ; sinon nombre de lignes tues depuis la précédente
        static int Noter(Labor l, int canal, float delai)
        {
            int cle = l.GetInstanceID() * 8 + canal;
            float now = Time.realtimeSinceStartup;
            Note n;
            if (_notes.TryGetValue(cle, out n) && now < n.Prochain) { n.Tus++; _notes[cle] = n; return -1; }
            int tus = n.Tus < 0 ? 0 : n.Tus;
            if (_notes.Count > 400) _notes.Clear();
            n.Prochain = now + delai; n.Tus = 0;
            _notes[cle] = n;
            return tus;
        }

        // la ligne de la roue vient d'être écrite : l'ordre exécuté qui suit (GoStoreToolsInRack) se tait, une ligne par
        // Bricktron et par ordre (Tus = -1 : ce silence attendu n'est pas compté)
        static void Taire(Labor l, int canal, float delai)
        {
            Note n;
            n.Prochain = Time.realtimeSinceStartup + delai; n.Tus = -1;
            if (_notes.Count > 400) _notes.Clear();
            _notes[l.GetInstanceID() * 8 + canal] = n;
        }

        static string Tus(int n) { return n > 0 ? " (" + n + " ligne(s) semblable(s) tue(s))" : ""; }

        static Toolbag.ToolLimbPair Emplacement(Toolbag tb, int i)
        {
            switch (i)
            {
                case 0: return tb.Head;
                case 1: return tb.Neck;
                case 2: return tb.Front;
                case 3: return tb.RightHand;
                case 4: return tb.LeftHand;
                case 5: return tb.Back;
                case 6: return tb.RightFoot;
                default: return tb.LeftFoot;
            }
        }

        // porte au moins une pièce du kit, avec ou sans outil de tireur (sans cache : appelé une fois par ordre)
        static bool PortePiece(Toolbag tb)
        {
            if (tb == null) return false;
            for (int i = 0; i < 8; i++)
            {
                Toolbag.ToolLimbPair p = Emplacement(tb, i);
                if (p != null && p.Tool != null && p.Tool.GetComponent<CsrMarqueMage>() != null) return true;
            }
            return false;
        }

        // premier outil de tireur porté (hors pièces du kit et outils esthétiques), ou null
        static string OutilTireur(Toolbag tb)
        {
            for (int i = 0; i < 8; i++)
            {
                Toolbag.ToolLimbPair p = Emplacement(tb, i);
                if (p == null || p.Tool == null || p.Tool.GetComponent<CsrMarqueMage>() != null || Esthetique(p.Tool)) continue;
                if (EstTireur(p.Tool)) return p.Tool.name;
            }
            return null;
        }

        static string Metier(Labor l)
        {
            try
            {
                Occupation.Type ty = l.Profession.OccupationType;
                return ty.ToString() + (ty == Occupation.Type.Builder ? " (ouvrier)" : "");
            }
            catch { return "?"; }
        }

        // « métier X, porteur du kit » ou « métier X, kit porté avec l'outil de tireur « Y » (métier du jeu) »
        static string EtatKit(Labor l)
        {
            Toolbag tb = l.Profession != null ? l.Profession.toolbag : null;
            if (tb == null) return "sac introuvable";
            string tireur = OutilTireur(tb);
            return "métier " + Metier(l) + (tireur == null ? ", porteur du kit" :
                   ", kit porté avec l'outil de tireur « " + tireur + " » : métier du jeu, correctifs du mage non appliqués");
        }

        static string PlaceRatelier(Labor l, GameObject go)
        {
            ToolRack rack = go != null ? go.GetComponent<ToolRack>() : null;
            if (rack == null) return "ce n'est pas un râtelier";
            if (rack.HasRoomForEquipmentOf(l)) return "le râtelier a la place";
            return RefusRatelier(rack, l) ?? "le râtelier refuse (raison inconnue)";
        }

        // roue « ranger au râtelier » (UNetContextualCmd.CmdUnequipIntoRack, chez l'hôte) : le clic droit n'y passe pas
        public static void RoueRatelierPrefix(GameObject __0, GameObject __1)
        {
            try
            {
                Labor l = __0 != null ? __0.GetComponent<Labor>() : null;
                if (l == null || l.Profession == null || !PortePiece(l.Profession.toolbag)) return;
                NoterOrdreJoueur(l);
                int tus = Noter(l, CanalRoue, 1f);
                if (tus < 0) return;
                Taire(l, CanalOrdre, 3f);
                Plugin.Log.LogInfo("[Mage] déséquiper : ordre de la roue « ranger au râtelier » pour " + Nom(l) + " vers « " +
                                   (__1 != null ? __1.name : "?") + " » (" + EtatKit(l) + " ; " + PlaceRatelier(l, __1) + ")" + Tus(tus) + ".");
            }
            catch (Exception e) { if (!_averti) { _averti = true; Plugin.Log.LogWarning("[Mage] déséquiper (roue) : " + e); } }
        }

        // roue « déséquiper » (UNetContextualCmd.CmdUnequipAllTools) : le jeu lâche tout au sol (ToolNode.UnequipTools)
        public static void RoueToutLacherPrefix(GameObject __0)
        {
            try
            {
                Labor l = __0 != null ? __0.GetComponent<Labor>() : null;
                if (l == null || l.Profession == null || !PortePiece(l.Profession.toolbag)) return;
                int tus = Noter(l, CanalRoue, 1f);
                if (tus < 0) return;
                Plugin.Log.LogInfo("[Mage] déséquiper : ordre de la roue « déséquiper » pour " + Nom(l) + " : le jeu lâche son équipement au sol (" +
                                   EtatKit(l) + ")" + Tus(tus) + ".");
            }
            catch (Exception e) { if (!_averti) { _averti = true; Plugin.Log.LogWarning("[Mage] déséquiper (roue, tout lâcher) : " + e); } }
        }

        // ToolNode.GoStoreToolsInRack : construit au moment où l'ordre (clic droit ou roue) est exécuté ; après la ligne de la
        // roue, il se tait : cette ligne vient donc du clic droit (ou de la boucle du jeu)
        public static void OrdreRatelierPrefix(Labor __0, GameObject __1)
        {
            try
            {
                if (__0 == null || __0.Profession == null || !PortePiece(__0.Profession.toolbag)) return;
                int tus = Noter(__0, CanalOrdre, 3f);
                if (tus < 0) return;
                Plugin.Log.LogInfo("[Mage] déséquiper : " + Nom(__0) + " a reçu l'ordre de ranger son kit sur « " +
                                   (__1 != null ? __1.name : "?") + " » (" + EtatKit(__0) + ")" + Tus(tus) + ".");
            }
            catch { }
        }

        // ToolNode.StoreToolsIn (privée) : arrivée au râtelier, pièces rendues une à une ; le jeu répond faux sans rien
        // rendre si ce n'est plus un râtelier ou si HasRoomForEquipmentOf refuse
        public static void RangerKitPrefix(Labor __0, GameObject __1, out bool __state)
        {
            __state = false;
            try
            {
                if (__0 == null || __0.Profession == null || !PortePiece(__0.Profession.toolbag)) return;
                __state = true;
                ToolRack rack = __1 != null ? __1.GetComponent<ToolRack>() : null;
                string raison = rack == null ? "ce n'est plus un râtelier" : (rack.HasRoomForEquipmentOf(__0) ? null : (RefusRatelier(rack, __0) ?? "raison inconnue"));
                if (raison == null) return;
                int tus = Noter(__0, CanalRefus, 10f);
                if (tus < 0) return;
                Plugin.Log.LogWarning("[Mage] déséquiper : " + Nom(__0) + " arrive au râtelier mais le jeu refuse : " + raison + " (" +
                                      EtatKit(__0) + ")" + Tus(tus) + ".");
            }
            catch { }
        }

        public static void RangerKitPostfix(Labor __0, bool __result, bool __state)
        {
            if (!__state) return;
            try
            {
                Toolbag tb = __0.Profession != null ? __0.Profession.toolbag : null;
                bool reste = PortePiece(tb);
                if (__result && !reste)
                {
                    Plugin.Log.LogInfo("[Mage] déséquiper : " + Nom(__0) + " a rangé son kit ; métier : " + Metier(__0) + ".");
                    return;
                }
                int tus = Noter(__0, CanalBilan, 10f);
                if (tus < 0) return;
                Plugin.Log.LogWarning("[Mage] déséquiper : " + Nom(__0) + " n'a pas tout rangé (résultat " + __result +
                                      ", porte encore une pièce : " + reste + ", métier : " + Metier(__0) + ")" + Tus(tus) + ".");
            }
            catch { }
        }

        // ---------------------------------------------------------------- ordre de groupe vers un râtelier plein (20/12)
        // Retour joueur (20/12) : déséquiper UN Bricktron marche du premier coup ; toute une sélection demande encore
        // plusieurs appuis. Cause (jeu d'origine) : la roue (Instructions « Action_UnequipToolIntoRackContent »,
        // ForSubjectsOnTarget) comme le clic droit groupé (UNetContextualCmd.CmdBatchedContextualActionGameObject) envoient
        // TOUS les Bricktrons vers le râtelier visé, et ToolNode.StoreToolsIn ne teste la place (HasRoomForEquipmentOf)
        // qu'à l'arrivée. Un râtelier tient 4 objets : un kit de mage (3 pièces) le remplit et le réserve à sa classe ; les
        // porteurs suivants échouent sans bruit (StorageBecameFull) et gardent leur kit jusqu'au prochain ordre.
        // Correctif : un porteur qui arrive, sur ordre du joueur, à un râtelier qui n'a plus la place est renvoyé vers le
        // râtelier le plus proche de sa faction qui l'a (Labor.BestToolRackToStore, test du jeu CanStoreToolOnRack), au plus
        // RenvoisMax fois par ordre ; sinon une ligne dit pourquoi. Soldats et porteurs de trousse : Logistics.
        // BestToolRackToStore ne réserve rien : chaque renvoi promet ses places au râtelier choisi (Cible, Places) jusqu'à
        // l'arrivée, et un râtelier déjà promis n'est repris que s'il lui reste la place (sinon le plus proche qui l'a).
        // Promesse d'un Bricktron mort ou disparu en route (Qui) : plus comptée, et la note est retirée au renvoi suivant.
        // La note d'ordre du joueur est consommée à l'arrivée à un râtelier qui a la place, ou effacée par un autre ordre
        // du clic droit : une boucle de rangement automatique (GoStoreTools) n'est pas prise pour un ordre du joueur.
        const float DureeOrdreJoueur = 120f;
        const int RenvoisMax = 4, CanalRenvoi = 4;
        const int CapaciteRatelier = 4, PlacesKit = 3;   // ToolRack.TOOLRACK_CAPACITY ; baguette, cape et chapeau
        struct OrdreJoueur { public float Quand; public int Renvois; public GameObject Cible; public int Places; public Labor Qui; }
        static readonly Dictionary<int, OrdreJoueur> _ordresJoueur = new Dictionary<int, OrdreJoueur>();
        static readonly List<int> _notesPerdues = new List<int>();   // réutilisée par TraiterRenvois (pas d'allocation)
        // renvois en attente, envoyés au Tick suivant (pas d'ordre donné pendant l'exécution de la tâche qui échoue)
        static readonly List<Labor> _aRenvoyer = new List<Labor>();
        static readonly List<GameObject> _ratelierPlein = new List<GameObject>();
        static readonly List<string> _raisonPlein = new List<string>();
        static ToolRack[] _rateliersRenvoi;   // relevés une fois par TraiterRenvois, si le premier choix est déjà promis

        static bool EstOrdre(OrderPackage<Labor> p, Brix.Game.AI.InstructionType.WorkInstruction<Labor, GameObject> instr)
        {
            OrderPackage<Labor, GameObject> v = p as OrderPackage<Labor, GameObject>;
            return v != null && ReferenceEquals(v.InstructionValue, instr);
        }

        static bool PorteKit(Labor l) { return l != null && l.Profession != null && PortePiece(l.Profession.toolbag); }

        // ordre du joueur « ranger au râtelier » (roue ou clic droit) ; la roue l'envoie N fois à chacun des N Bricktrons
        // sélectionnés (Instructions.Act boucle déjà sur les sujets) : sans effet, la note est seulement refaite
        static void NoterOrdreJoueur(Labor l)
        {
            OrdreJoueur o; o.Quand = Time.realtimeSinceStartup; o.Renvois = 0; o.Cible = null; o.Places = 0; o.Qui = l;
            if (_ordresJoueur.Count > 200) _ordresJoueur.Clear();
            _ordresJoueur[l.GetInstanceID()] = o;
        }

        // ContextualActor.SendOrder : clic droit (seul ou groupé), une fois par Bricktron ; le survol n'y passe pas.
        // La ligne « a reçu l'ordre » est celle de GoStoreToolsInRack (OrdreRatelierPrefix).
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
                if (!PorteKit(___subject)) return;
                NoterOrdreJoueur(___subject);
            }
            catch (Exception e) { if (!_averti) { _averti = true; Plugin.Log.LogWarning("[Mage] déséquiper (clic droit, ordre noté) : " + e); } }
        }

        // Patchs de ToolNode.StoreToolsIn du renvoi, dans une classe à part : HarmonyX range __state par classe patchante,
        // et RangerKitPrefix/RangerKitPostfix (même méthode, classe MageBatisseur) ont le leur.
        internal static class Renvoi
        {
            // 1 = ordre du joueur et place au râtelier ; 2 = ordre du joueur, plus de place (renvoi)
            public static void RenvoiPrefix(Labor __0, GameObject __1, out int __state)
            {
                __state = 0;
                if (__0 == null || __1 == null || _ordresJoueur.Count == 0) return;
                try
                {
                    int id = __0.GetInstanceID();
                    OrdreJoueur o;
                    if (!_ordresJoueur.TryGetValue(id, out o)) return;
                    if (Time.realtimeSinceStartup - o.Quand > DureeOrdreJoueur || !PorteKit(__0)) { _ordresJoueur.Remove(id); return; }
                    // arrivé : les places promises à ce râtelier par un renvoi ne sont plus à compter
                    if (o.Cible != null) { o.Cible = null; o.Places = 0; _ordresJoueur[id] = o; }
                    ToolRack rack = __1.GetComponent<ToolRack>();
                    if (rack != null && rack.HasRoomForEquipmentOf(__0)) { __state = 1; return; }
                    __state = 2;
                    if (_aRenvoyer.Contains(__0)) return;
                    // raison écrite maintenant (au Tick, un autre Bricktron peut avoir changé le râtelier), et avant les
                    // ajouts : une exception ne laisse pas les trois listes désalignées
                    string raison = rack == null ? "ce n'est plus un râtelier" : (RefusRatelier(rack, __0) ?? "raison inconnue");
                    _aRenvoyer.Add(__0); _ratelierPlein.Add(__1); _raisonPlein.Add(raison);
                }
                catch (Exception e) { if (!_averti) { _averti = true; Plugin.Log.LogWarning("[Mage] déséquiper (renvoi) : " + e); } }
            }

            // arrivé à un râtelier qui avait la place : l'ordre du joueur est consommé, réussi ou non (ligne « a rangé son
            // kit » ou « n'a pas tout rangé » : RangerKitPostfix) ; une boucle de rangement du jeu ne sera pas prise pour lui
            public static void RenvoiPostfix(Labor __0, int __state)
            {
                if (__state != 1) return;
                try { _ordresJoueur.Remove(__0.GetInstanceID()); }
                catch { }
            }
        }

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
        // lui rester la place d'un kit après eux (sans promesse, le test du jeu, déjà fait par l'appelant, suffit)
        static bool PeutPromettre(GameObject rack, GameObject plein, int id, float now)
        {
            if (rack == null || rack == plein) return false;
            int promises = PlacesPromises(rack, id, now);
            if (promises == 0) return true;
            ToolRack r = rack.GetComponent<ToolRack>();
            if (r == null || r.recepteur == null || r.recepteur.StoredItems == null) return false;
            return CapaciteRatelier - r.recepteur.StoredItems.Count - promises >= PlacesKit;
        }

        // premier choix (BestToolRackToStore) déjà promis : râtelier de la faction le plus proche qui accepte le kit
        // (test du jeu CanStoreToolOnRack) et à qui il reste la place
        static GameObject AutreRatelier(Labor l, GameObject plein, int id, float now)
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
                if (!l.CanStoreToolOnRack(go) || !PeutPromettre(go, plein, id, now)) continue;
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
            catch (Exception e) { if (!_averti) { _averti = true; Plugin.Log.LogWarning("[Mage] déséquiper (renvoi, notes perdues) : " + e); } }
            for (int i = 0; i < _aRenvoyer.Count; i++)
            {
                Labor l = _aRenvoyer[i];
                GameObject plein = _ratelierPlein[i];
                try
                {
                    if (Perdu(l)) { if (!ReferenceEquals(l, null)) _ordresJoueur.Remove(l.GetInstanceID()); continue; }
                    if (!PorteKit(l)) continue;
                    int id = l.GetInstanceID();
                    OrdreJoueur o;
                    if (!_ordresJoueur.TryGetValue(id, out o)) continue;
                    string nomPlein = plein != null ? plein.name : "?";
                    GameObject autre = null;
                    if (o.Renvois < RenvoisMax)
                    {
                        autre = l.BestToolRackToStore(null);
                        if (!PeutPromettre(autre, plein, id, now)) autre = AutreRatelier(l, plein, id, now);
                    }
                    if (autre != null)
                    {
                        o.Renvois++; o.Cible = autre; o.Places = PlacesKit;
                        Taire(l, CanalOrdre, 3f);   // la ligne « a reçu l'ordre » de l'ordre renvoyé est remplacée par celle-ci
                        Order.AboutTools.GoStoreInRack.Send(l, autre, Labor.DecisionSource.User);
                        _ordresJoueur[id] = o;   // après l'envoi : une note refaite pendant l'envoi ne remet pas les renvois à zéro
                        Plugin.Log.LogInfo("[Mage] déséquiper (ordre de groupe) : « " + nomPlein + " » n'a plus la place pour " + Nom(l) + " (" + _raisonPlein[i] +
                                           ") ; renvoyé vers « " + autre.name + " » (renvoi " + o.Renvois + "/" + RenvoisMax + ", " + PlacesKit + " places promises).");
                        continue;
                    }
                    _ordresJoueur.Remove(id);
                    int tus = Noter(l, CanalRenvoi, 10f);
                    if (tus < 0) continue;
                    Plugin.Log.LogWarning("[Mage] déséquiper (ordre de groupe) refusé pour " + Nom(l) + " : « " + nomPlein + " » n'a plus la place (" + _raisonPlein[i] + ") et " +
                                          (o.Renvois >= RenvoisMax ? RenvoisMax + " renvois déjà faits" : "aucun autre râtelier de la faction n'a la place (renvois en route compris)") +
                                          " ; il garde son kit (" + EtatKit(l) + ")" + Tus(tus) + ".");
                }
                catch (Exception e) { if (!_averti) { _averti = true; Plugin.Log.LogWarning("[Mage] déséquiper (renvoi) : " + e); } }
            }
            _aRenvoyer.Clear(); _ratelierPlein.Clear(); _raisonPlein.Clear();
            _rateliersRenvoi = null;
        }

        // ToolRack.StoreFromToolBag(Tool) : 0 = autre outil, 1 = pièce du kit et place libre (rendue), 2 = pas de place
        public static void RendrePiecePrefix(ToolRack __instance, Tool __0, out int __state)
        {
            __state = 0;
            try
            {
                if (__instance == null || __0 == null || __0.GetComponent<CsrApparenceMage>() == null) return;
                __state = __instance.recepteur.HasRoomFor(__0.gameObject) ? 1 : 2;
            }
            catch { }
        }

        public static void RendrePiecePostfix(ToolRack __instance, Tool __0, int __state)
        {
            if (__state == 0) return;
            try
            {
                if (__state == 1)
                    Plugin.Log.LogInfo("[Mage] déséquiper : « " + __0.name + " » rendue au râtelier « " + __instance.name + " ».");
                else
                    Plugin.Log.LogWarning("[Mage] déséquiper : pas de place pour « " + __0.name + " » sur « " + __instance.name + " » (" +
                                          __instance.recepteur.ContentDescription + ").");
            }
            catch { }
        }

        // toutes les 20 s tant qu'une pièce du kit est en file à l'autel de la dernière commande, si l'état a changé
        static void DiagKit(float rt)
        {
            if (_stationKit == null) return;
            if (rt >= _prochainSuiviKit) { _prochainSuiviKit = rt + 2f; SuiviKit(rt); }
            if (_stationKit == null || rt < _prochainDiagKit) return;
            _prochainDiagKit = rt + 20f;
            try
            {
                if (_stationKit.IsNullOrReleased()) { _stationKit = null; return; }
                List<RecipeInfo> q = _stationKit.QueuedRecipes;
                int pieces = 0;
                if (q != null) for (int i = 0; i < q.Count; i++) if (Piece(q[i]) >= 0) pieces++;
                if (pieces == 0)
                {
                    Plugin.Log.LogInfo("[Mage] kit : plus aucune pièce du kit en file à « " + _stationKit.name + " ».");
                    _stationKit = null; _dernierDiagKit = null;
                    return;
                }
                Recepteur rec = _stationKit.GetComponent<Recepteur>();
                Recipe cur = _stationKit.CurrentRecipe;
                Description afetcher = null;
                try { afetcher = _stationKit.StuffToFetch(); } catch { }
                string d = pieces + " pièce(s) du kit en file sur " + (q != null ? q.Count : 0) + ", en cours " +
                           (cur != null && cur.Info != null ? cur.Info.id.ToString() : "aucune") +
                           ", opérateur " + (_stationKit.Operator != null ? _stationKit.Operator.name : "aucun") +
                           ", à livrer [" + Court(afetcher) + "], contenu [" + Court(rec != null ? rec.ContentDescription : null) +
                           "], accepte [" + Court(rec != null ? rec.BaseCapacity : null) + "], rangement auto " +
                           (_stationKit.AutoStore ? "oui" : "NON (le produit reste dans l'autel)");
                if (_pieceDansAutel != null) d += ", " + NomPiece(_pieceDansAutel) + " dans l'autel depuis " + (rt - _pieceDepuis).ToString("F0") + " s (" + Rangement(_pieceDansAutel) + ")";
                if (d == _dernierDiagKit) return;
                _dernierDiagKit = d;
                Plugin.Log.LogInfo("[Mage] kit : autel « " + _stationKit.name + " » : " + d + ".");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Mage] kit : état de l'autel : " + e.Message); _prochainDiagKit = rt + 120f; }
        }

        // recette démarrée / pièce posée dans l'autel / pièce retirée : une ligne à chaque changement, rien sinon
        static void SuiviKit(float rt)
        {
            try
            {
                if (_stationKit.IsNullOrReleased()) { _stationKit = null; return; }
                Recipe cur = _stationKit.CurrentRecipe;
                int id = cur != null && cur.Info != null ? cur.Info.id : -1;
                if (id != _recetteSuivie)
                {
                    _recetteSuivie = id;
                    int p = cur != null ? Piece(cur.Info) : -1;
                    if (p >= 0)
                    {
                        Description manque = null;
                        try { manque = _stationKit.StuffToFetch(); } catch { }
                        Plugin.Log.LogInfo("[Mage] kit : " + (p == 0 ? "baguette" : p == 1 ? "cape" : "chapeau") + " démarré(e) à « " + _stationKit.name +
                                           " » (recette n° " + id + ", à livrer [" + Court(manque) + "]).");
                    }
                }
                GameObject piece = null;
                GameObject prod;
                if (_stationKit.ProductionToPickup(out prod) && prod != null && prod.GetComponent<CsrMarqueMage>() != null) piece = prod;
                if (piece == _pieceDansAutel) return;
                if (_pieceDansAutel != null)
                    Plugin.Log.LogInfo("[Mage] kit : " + NomPiece(_pieceDansAutel) + " retirée de « " + _stationKit.name + " » après " +
                                       (rt - _pieceDepuis).ToString("F0") + " s.");
                if (piece != null)
                    Plugin.Log.LogInfo("[Mage] kit : " + NomPiece(piece) + " posée dans « " + _stationKit.name + " », rangement auto " +
                                       (_stationKit.AutoStore ? "oui" : "non") + " (" + Rangement(piece) + ").");
                _pieceDansAutel = piece; _pieceDepuis = rt;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Mage] kit : suivi de l'autel : " + e.Message); _prochainSuiviKit = rt + 60f; }
        }

        static string NomPiece(GameObject g)
        {
            string n = g != null ? g.name : "";
            return n.StartsWith(NomBaguette) ? "baguette" : n.StartsWith(NomCape) ? "cape" : n.StartsWith(NomChapeau) ? "chapeau" : n;
        }

        // y a-t-il un rangement (râtelier, entrepôt) qui accepte la pièce, vu par l'opérateur de l'autel ?
        static string Rangement(GameObject piece)
        {
            try
            {
                Labor l = _stationKit != null ? _stationKit.Operator : null;
                if (l == null) return "rangement non vérifié : pas d'opérateur";
                GameObject dest = l.BestRecepteurToStore(piece);
                return dest != null ? "rangement possible : « " + dest.name + " »" : "AUCUN rangement n'accepte la pièce";
            }
            catch (Exception e) { return "rangement non vérifié : " + e.Message; }
        }

        static string Court(Description d)
        {
            if (d == null) return "?";
            return d.GetPrintableDescription().Replace("\r", "").Replace("\n", ", ").Replace("Brix.Game.AI.", "");
        }

        // ================================================================ kit
        static void EnsureKit()
        {
            if (_kitFait || _kitEchec) return;
            if (CookBook.Staff == null || CookBook.Sachel == null || CookBook.ArtificerHat == null) return;
            Factory.AssetKey sb = CookBook.Staff.Creates, sc = CookBook.Sachel.Creates, sh = CookBook.ArtificerHat.Creates;
            if (sb == null || sc == null || sh == null || !Factory.Exist(sb) || !Factory.Exist(sc) || !Factory.Exist(sh)) return;
            try
            {
                Factory.AssetKey kb = Cloner(sb, NomBaguette, true, ApparenceBaguette);
                Factory.AssetKey kc = Cloner(sc, NomCape, false, ApparenceCape);
                Factory.AssetKey kh = Cloner(sh, NomChapeau, false, ApparenceChapeau);
                if (kb == null || kc == null || kh == null) { _kitEchec = true; Plugin.Log.LogError("[Mage] kit : clonage impossible."); return; }

                // coût réparti sur les trois pièces (la somme fait le coût du kit, comme le kit d'artificier)
                int cr = Mathf.Clamp(Plugin.MageKitCristaux.Value, 1, 10), pl = Mathf.Clamp(Plugin.MageKitPlanches.Value, 0, 10), ti = Mathf.Clamp(Plugin.MageKitTissus.Value, 0, 5);
                // trois pièces, chacune avec au moins un ingrédient : 3 ingrédients au moins (le manque est pris en planches)
                if (cr + pl + ti < 3)
                {
                    int manque = 3 - (cr + pl + ti);
                    Plugin.Log.LogWarning("[Mage] kit : coût réglé à " + cr + " cristal purifié, " + pl + " planche, " + ti + " tissu, moins de 3 ingrédients " +
                                          "pour 3 pièces : " + manque + " planche(s) ajoutée(s).");
                    pl += manque;
                }
                _coutCr = cr; _coutPl = pl; _coutTi = ti;
                int[] crP = new int[3], plP = new int[3], tiP = new int[3];
                crP[0] = 1; crP[2] = cr - 1; plP[0] = pl; tiP[1] = ti;
                Repartir(crP, plP, tiP);
                _recettes.Clear();
                _recettes.Add(Recette(0, CookBook.Staff, kb, crP[0], plP[0], tiP[0]));
                _recettes.Add(Recette(1, CookBook.Sachel, kc, crP[1], plP[1], tiP[1]));
                _recettes.Add(Recette(2, CookBook.ArtificerHat, kh, crP[2], plP[2], tiP[2]));
                _kitFait = true;
                _cleBaguette = kb;
                Plugin.Log.LogInfo("[Mage] kit : baguette clonée depuis " + sb + ", cape depuis " + sc + ", chapeau depuis " + sh +
                                   " ; recettes n° " + _recettes[0].id + ", " + _recettes[1].id + ", " + _recettes[2].id +
                                   " (coût : " + cr + " cristal purifié, " + pl + " planche, " + ti + " tissu).");
            }
            catch (Exception e) { _kitEchec = true; Plugin.Log.LogError("[Mage] kit : " + e); }
        }

        // une pièce sans ingrédient prend une unité à la pièce la plus garnie (une recette vide n'est pas fabricable)
        // fabrique recréée (chargement d'une partie) : les clones disparus sont refaits (comme Échelle, Brouette, Fournaise, Portail).
        // Les recettes gardent leurs clés (fabrique + nom) : elles restent valables.
        static void VerifierKit()
        {
            if (_cleBaguette == null || Factory.Exist(_cleBaguette)) return;
            int refaits = 0;
            string[] noms = { NomBaguette, NomCape, NomChapeau };
            for (int i = 0; i < noms.Length; i++)
            {
                Factory.AssetKey src;
                if (!_sources.TryGetValue(noms[i], out src) || src == null || !Factory.Exist(src)) continue;
                Action<GameObject> app = i == 0 ? (Action<GameObject>)ApparenceBaguette : i == 1 ? (Action<GameObject>)ApparenceCape : ApparenceChapeau;
                if (Cloner(src, noms[i], i == 0, app) != null) refaits++;
            }
            Plugin.Log.LogInfo("[Mage] kit : fabrique recréée, " + refaits + " pièce(s) du kit refaite(s).");
        }

        // modèle (gabarit de la fabrique) d'une pièce du kit : 0 baguette, 1 cape, 2 chapeau ; null si pas encore cloné
        internal static GameObject ModelePiece(int piece)
        {
            string nom = piece == 0 ? NomBaguette : piece == 1 ? NomCape : NomChapeau;
            Factory.AssetKey src;
            if (!_sources.TryGetValue(nom, out src) || src == null) return null;
            var k = new Factory.AssetKey(src.Factory, nom);
            return Factory.Exist(k) ? Factory.Peek(k) : null;
        }

        static void Repartir(int[] cr, int[] pl, int[] ti)
        {
            for (int i = 0; i < 3; i++)
            {
                if (cr[i] + pl[i] + ti[i] > 0) continue;
                int best = -1, bestN = 1;
                for (int j = 0; j < 3; j++) { int n = cr[j] + pl[j] + ti[j]; if (n > bestN) { bestN = n; best = j; } }
                if (best < 0) continue;
                if (cr[best] > 1 || (cr[best] > 0 && best != 0)) { cr[best]--; cr[i]++; }
                else if (pl[best] > 0) { pl[best]--; pl[i]++; }
                else if (ti[best] > 0) { ti[best]--; ti[i]++; }
            }
        }

        static RecipeInfo Recette(int piece, RecipeInfo modele, Factory.AssetKey cree, int cristaux, int planches, int tissus)
        {
            var rm = new RecipeMaker();
            rm.Heat = modele.heat; rm.Work = modele.work; rm.Creates = cree; rm.QteCreated = Math.Max(1, modele.QtyCreated);
            rm.Icon = modele.icon; rm.Drawing = modele.drawing; rm.DropOnCompletion = modele.DropOnCompletion;
            if (cristaux > 0) rm = rm.With(Adjectif.purifiedBlueCrystal, cristaux) ?? rm;
            if (planches > 0) rm = rm.With(Adjectif.plankBlock, planches) ?? rm;
            if (tissus > 0) rm = rm.With(Adjectif.fabric, tissus) ?? rm;
            // identifiants stables 250, 249, 248 (recette Lua 101, pièces 0-2)
            return Fabrique.RecetteStable(rm, Fabrique.IdRecetteStable(LuaRecipeId, piece), piece == 0 ? "baguette du mage" : piece == 1 ? "cape du mage" : "chapeau du mage");
        }

        static Factory.AssetKey Cloner(Factory.AssetKey src, string nom, bool baguette, Action<GameObject> apparence)
        {
            Factory f = Fabrique.FindFactory(src.Factory);
            if (f == null) return null;
            var k = new Factory.AssetKey(src.Factory, nom);
            if (!Factory.Exist(k))
            {
                GameObject go = UnityEngine.Object.Instantiate(Factory.Peek(src));
                go.name = nom;
                go.AddComponent<CsrMarqueMage>();
                if (baguette) go.AddComponent<CsrBaguetteMage>();
                go.AddComponent<CsrApparenceMage>().Piece = baguette ? 0 : nom == NomCape ? 1 : 2;
                try { apparence(go); }
                catch (Exception e) { Plugin.Log.LogWarning("[Mage] apparence de " + nom + " : " + e.Message + " (apparence du modèle gardée)"); }
                Fabrique.Retag(go, f.name);
                k = f.AddAsset<CloneTemplate>(go);
                Fabrique.EnsurePool(k);
                if (go.GetComponent<NetworkIdentity>() != null) Fabrique.FixNetworkId(go, k);
                FactoryRegistrator.RegisterFactory(f);
                if (Plugin.JournalDetaille.Value) ApparenceMagique.Releve("Mage : " + nom, go);
            }
            _sources[nom] = src;
            return k;
        }

        // ---------------------------------------------------------------- apparence des pièces
        static Material _tissu, _doublure, _liseré, _boisTeinte;
        static Material Couleur(ref Material m, string nom, Color c)
        {
            if (m != null) return m;
            Shader s = Shader.Find("Legacy Shaders/Diffuse") ?? Shader.Find("Diffuse");
            m = new Material(s) { name = nom, color = c };
            return m;
        }
        static Material Tissu { get { return Couleur(ref _tissu, "CsrMageTissu", new Color(0.10f, 0.12f, 0.32f)); } }
        static Material Doublure { get { return Couleur(ref _doublure, "CsrMageDoublure", new Color(0.06f, 0.07f, 0.18f)); } }
        static Material Lisere { get { return Couleur(ref _liseré, "CsrMageLisere", new Color(0.55f, 0.80f, 1f)); } }
        static Material Bois { get { return Couleur(ref _boisTeinte, "CsrMageBois", new Color(0.22f, 0.14f, 0.08f)); } }

        // Repère au centre du maillage d'origine, accroché à son rendu (il suit la pièce là où le jeu l'affiche) mais
        // orienté comme la racine ; puis masquage de l'origine. Repli : boîte de la racine (version précédente).
        static Transform AncreSurRendu(GameObject go, string nom)
        {
            Bounds bornes;
            Renderer principal = ApparenceMagique.RenduPrincipal(go, out bornes);
            Transform rep;
            if (principal != null)
            {
                rep = ApparenceMagique.Repere(principal.transform, nom, bornes.center);
                rep.rotation = go.transform.rotation;
            }
            else
            {
                Vector3 centre, taille; string source;
                ApparenceMagique.Boite(go, out centre, out taille, out source);
                rep = ApparenceMagique.Repere(go, nom, centre);
            }
            Material m0;
            ApparenceMagique.MasquerOrigine(go, out m0);
            return rep;
        }

        // baguette (relecture du 18/12) : le bâton de l'Artificier, long et tenu pointe en bas, est masqué comme
        // l'origine des deux autres pièces ; baguette courte en code (manche, bague, cristal du jeu), sous un repère
        // « CsrBaguetteVisuel » que Tenir() place chaque image à la main, pointe vers l'avant et le haut.
        internal const string NomVisuelBaguette = "CsrBaguetteVisuel";
        const float LongueurBaguette = 0.65f;   // test du 18/12 : 0,42 et un manche de 0,02 restaient illisibles
        static void ApparenceBaguette(GameObject go)
        {
            Material m0;
            ApparenceMagique.MasquerOrigine(go, out m0);
            Transform rep = ApparenceMagique.Repere(go, NomVisuelBaguette, Vector3.zero);
            // tenue au quart de sa longueur : le bas dépasse sous le poing, le reste devant la main
            float bas = -LongueurBaguette * 0.25f, haut = bas + LongueurBaguette;
            var manche = new Maillage();
            manche.Cylindre(new Vector3(0f, bas, 0f), 0.035f, 0.024f, LongueurBaguette, 8, true);
            ApparenceMagique.Enfant(rep, "CsrManche", manche.Construire("CsrBaguetteManche"), Bois);
            var bague = new Maillage();
            bague.Anneau(new Vector3(0f, haut - 0.05f, 0f), 0.038f, 0.022f, 0.03f, 8);
            ApparenceMagique.Enfant(rep, "CsrBague", bague.Construire("CsrBaguetteBague"), Lisere);
            ApparenceMagique.CristalJeu(rep, "CsrCristalBaguette", new Vector3(0f, haut - 0.02f, 0f), 0.16f, ApparenceMagique.Cristal);
            // non tenue (au sol, en stockage) : couchée et centrée sur l'origine de la pièce, juste au-dessus (relecture du
            // 18/12 : debout, le bas passait sous l'origine). Pose notée par Noter et remise par Restaurer ; tenue, Tenir
            // la replace à chaque image.
            float milieu = (bas + haut + 0.14f) * 0.5f;
            rep.localRotation = Quaternion.Euler(0f, 0f, 90f);   // +Y local → -X
            rep.localPosition = new Vector3(milieu, 0.04f, 0f);
        }

        // chapeau pointu : cône + bord
        static void ApparenceChapeau(GameObject go)
        {
            Transform rep = AncreSurRendu(go, "CsrChapeau");
            var mb = new Maillage();
            mb.Cylindre(new Vector3(0f, 0.02f, 0f), 0.16f, 0.01f, 0.35f, 10, true);
            ApparenceMagique.Enfant(rep, "CsrCone", mb.Construire("CsrChapeauCone"), Tissu);
            var bord = new Maillage();
            bord.Anneau(Vector3.zero, 0.27f, 0.12f, 0.025f, 14);
            ApparenceMagique.Enfant(rep, "CsrBord", bord.Construire("CsrChapeauBord"), Doublure);
            var bande = new Maillage();
            bande.Anneau(new Vector3(0f, 0.025f, 0f), 0.165f, 0.15f, 0.04f, 10);
            ApparenceMagique.Enfant(rep, "CsrBande", bande.Construire("CsrChapeauBande"), Lisere);
        }

        // cape : grille souple double face, bombée autour du dos et plus large que lui (CapeSouple.cs, retour du
        // 18/12 19:11 : l'ancienne plaque plate laissait voir le dos jaune), agrafe bleu clair au milieu du haut
        // (replacée sur le tissu par CsrCapeSouple quand le profil du corps est mesuré)
        static void ApparenceCape(GameObject go)
        {
            Transform rep = AncreSurRendu(go, "CsrCape");
            GameObject pan = ApparenceMagique.Enfant(rep, "CsrPan", CsrCapeSouple.Construire(), Tissu);
            pan.AddComponent<CsrCapeSouple>();
            var col = new Maillage();
            col.Pave(new Vector3(-0.07f, 0.07f, -0.02f), new Vector3(0.07f, 0.13f, 0.03f));
            ApparenceMagique.Enfant(rep, "CsrCol", col.Construire("CsrCapeCol"), Lisere);
        }

        // ================================================================ Lua (recette n° 101)
        public static void RegisterPostfix(object[] __args)
        {
            try
            {
                EnsureKit();
                MapLua();
                Script script = __args != null && __args.Length > 0 ? __args[0] as Script : null;
                if (script == null || !_luaFait) return;
                if (!Actif) { Plugin.Log.LogInfo("[Mage] recette n° " + LuaRecipeId + " non publiée : Actif = false."); return; }
                if (Superpositions.Sauter("Mage bâtisseur : recette Lua")) return;
                // pièces d'abord (nom et icône de chaque ligne de la file : Meta_Recipe), puis le kit (bouton du menu)
                for (int i = 0; i < LuaPieces.Length; i++)
                {
                    DynValue pv = FournaiseMagique.AddEnum(script, "Recipe", NomsLuaPieces[i], LuaPieces[i], _recipeEnum);
                    if (pv.Type != DataType.Nil) script.Globals.Set(GlobalesPieces[i], pv);
                }
                DynValue v = FournaiseMagique.AddEnum(script, "Recipe", "CsrKitMage", LuaRecipeId, _recipeEnum);
                script.Globals.Set("CsrRecipeKitMage", v);
                Plugin.Log.LogInfo("[Mage] kit : recette n° " + LuaRecipeId + " publiée (coût : " + _coutCr + " cristal purifié, " +
                                   _coutPl + " planche, " + _coutTi + " tissu)" +
                                   (v.Type == DataType.UserData ? "." : " (valeur " + v.Type + " : à vérifier)."));
            }
            catch (Exception e) { Plugin.Log.LogError("[Mage] publication de la recette : " + e); }
        }

        // tables C# du jeu : n° 101 → 3 recettes (kit) ; n° 104-106 → 1 recette chacun (pièce) ; sens inverse : chaque
        // pièce → son propre numéro (c'est lui que la file Lua affiche, comme pour les pièces du kit d'artificier) ;
        // toujours, pour les sauvegardes
        static void MapLua()
        {
            if (_luaFait || !_kitFait || _recettes.Count != 3) return;
            try
            {
                Type lc = AccessTools.TypeByName("Brix.Lua.LuaCrafting");
                object map = AccessTools.Field(lc, "_luaRecipeToRecipeInfo").GetValue(null);
                if (map == null) return;
                Type[] ga = map.GetType().GetGenericArguments();
                if (ga.Length < 2) { _kitEchec = true; Plugin.Log.LogWarning("[Mage] table des recettes : forme inconnue " + map.GetType()); return; }
                Type keyType = ga[0], listType = ga[1];
                _recipeEnum = keyType;
                var dict = map as System.Collections.IDictionary;
                var back = AccessTools.Field(lc, "_recipeInfoToLuaRecipe").GetValue(null) as System.Collections.IDictionary;
                var ajout = AccessTools.Method(map.GetType(), "Add", new[] { keyType, listType });
                // pièces : une recette par numéro, et le sens inverse remplacé (101 jusqu'à 0.3.1)
                for (int i = 0; i < _recettes.Count; i++)
                {
                    object pk = Cle(keyType, LuaPieces[i]);
                    if (dict == null || !dict.Contains(pk))
                    {
                        var une = (System.Collections.IList)Activator.CreateInstance(listType);
                        une.Add(_recettes[i]);
                        ajout.Invoke(map, new[] { pk, une });
                    }
                    if (back != null) back[_recettes[i]] = pk;
                }
                // kit : les 3 recettes sous le n° 101, mises en file ensemble par lua_AddToQueue
                object key = Cle(keyType, LuaRecipeId);
                if (dict == null || !dict.Contains(key))
                {
                    var il = (System.Collections.IList)Activator.CreateInstance(listType);
                    for (int i = 0; i < _recettes.Count; i++) il.Add(_recettes[i]);
                    ajout.Invoke(map, new[] { key, il });
                    object kits = AccessTools.Field(lc, "_kits").GetValue(null);
                    if (kits != null) AccessTools.Method(kits.GetType(), "Add").Invoke(kits, new[] { key });
                }
                _luaFait = true;
                Plugin.Log.LogInfo("[Mage] kit : recette n° " + LuaRecipeId + " reliée aux 3 recettes C# (kit), pièces sous les n° " +
                                   LuaPieces[0] + ", " + LuaPieces[1] + " et " + LuaPieces[2] + " (une ligne chacune dans la file).");
            }
            catch (Exception e) { _kitEchec = true; Plugin.Log.LogError("[Mage] tables des recettes : " + e); }
        }

        static object Cle(Type keyType, int n) { return keyType.IsEnum ? Enum.ToObject(keyType, n) : Convert.ChangeType(n, keyType); }

        // ================================================================ détection
        // Porteur : au moins une pièce du kit ; Tireur : un autre outil (non marqué mage) d'une catégorie de tireur (arc,
        // fronde, arbalète, alchimiste, artificier) : un vrai tireur qui porte une pièce du mage garde son métier.
        struct Etat { public bool Porteur, Baguette, Tireur; public float Expire; }
        static CategorieOutil[] _tireurs;
        static readonly Dictionary<Toolbag, Etat> _etats = new Dictionary<Toolbag, Etat>();
        static float _purge;

        static Etat Lire(Toolbag tb)
        {
            Etat e;
            float now = Time.realtimeSinceStartup;
            if (_etats.TryGetValue(tb, out e) && now < e.Expire) return e;
            bool avant = e.Baguette;
            bool mageAvant = e.Baguette && !e.Tireur;
            bool connu = e.Expire > 0f;
            e.Porteur = false; e.Baguette = false; e.Tireur = false;
            Examiner(tb.Head, ref e); Examiner(tb.Neck, ref e); Examiner(tb.Front, ref e); Examiner(tb.RightHand, ref e);
            Examiner(tb.LeftHand, ref e); Examiner(tb.Back, ref e); Examiner(tb.RightFoot, ref e); Examiner(tb.LeftFoot, ref e);
            e.Expire = now + 2f;
            _etats[tb] = e;
            if (e.Baguette != avant && (connu || e.Baguette))
            {
                string nom = Nom(tb);
                if (e.Baguette) Plugin.Log.LogInfo("[Mage] " + nom + " s'équipe de la baguette : mage bâtisseur" + (Actif ? "." : " (Actif = false : ouvrier ordinaire)."));
                else Plugin.Log.LogInfo("[Mage] " + nom + " a rangé sa baguette : ouvrier.");
            }
            // 0.3.3 : « Mage bâtisseur » sous son nom, ou effacé (aussi quand un outil de tireur s'y ajoute ou s'en va)
            if ((e.Baguette && !e.Tireur) != mageAvant && (connu || e.Baguette)) MageNom.Maj(tb);
            return e;
        }

        static void Examiner(Toolbag.ToolLimbPair p, ref Etat e)
        {
            if (p == null || p.Tool == null) return;
            if (p.Tool.GetComponent<CsrMarqueMage>() == null)
            {
                if (!e.Tireur && !Esthetique(p.Tool) && EstTireur(p.Tool.gameObject)) e.Tireur = true;
                return;
            }
            e.Porteur = true;
            if (p.Tool.GetComponent<CsrBaguetteMage>() != null) { e.Baguette = true; _baguetteVue = true; }
            ReleveEquipe(p.Tool);
        }

        // relevé unique par pièce, sans condition : où le jeu accroche la pièce et ce qu'elle affiche une fois portée
        static readonly HashSet<string> _relevesPortes = new HashSet<string>();
        static void ReleveEquipe(GameObject go)
        {
            if (!_relevesPortes.Add(go.name)) return;
            try
            {
                var sb = new System.Text.StringBuilder();
                Transform t = go.transform.parent;
                for (int i = 0; i < 6 && t != null; i++, t = t.parent) sb.Append(i == 0 ? "" : " < ").Append(t.name);
                Plugin.Log.LogInfo("[Mage] « " + go.name + " » portée (relevé unique) : actif " + go.activeInHierarchy +
                                   ", position monde " + ApparenceMagique.V(go.transform.position) + ", échelle " +
                                   ApparenceMagique.V(go.transform.lossyScale) + ", accrochée à " + sb);
                ApparenceMagique.Releve("de la pièce portée « " + go.name + " »", go, true);
            }
            catch (Exception ex) { Plugin.Log.LogWarning("[Mage] relevé de la pièce portée : " + ex.Message); }
        }

        // Retour joueur (20/12) : « ils n'obéissent pas tout de suite (j'ai dû appuyer 3 fois) ». Journal : ni « a reçu
        // l'ordre » ni « a rangé son kit » pour Pebble, porteur du kit ET de la trousse de Logistique (CsrTrousseFer au cou),
        // alors que ToolNode.StoreToolsIn avait bien tourné (ligne « a reposé sa trousse … avec le reste de son équipement »,
        // donc métier ≠ ouvrier). La trousse est un clone de la sacoche d'artificier (catégorie geomancerTool) : Examiner la
        // prenait pour un outil de tireur, EstPorteur répondait faux, le porteur restait artificier et aucun correctif du
        // déséquipement (ni journal) ne s'appliquait. Le jeu ignore les outils esthétiques pour le métier
        // (Toolbag.Tools(…, includeAesthetic = false) dans CompileToolStatistics) : on fait de même.
        static bool Esthetique(GameObject outil)
        {
            Tool t = outil.GetComponent<Tool>();
            return t != null && t.Aesthetic;
        }

        // mêmes catégories que Occupation.OccupationsPerTools → Type.Archer
        static bool EstTireur(GameObject outil)
        {
            if (_tireurs == null)
                _tireurs = new CategorieOutil[] { Adjectif.archerTool, Adjectif.slingerTool, Adjectif.crossbowTool, Adjectif.alchemistTool, Adjectif.geomancerTool };
            try
            {
                for (int i = 0; i < _tireurs.Length; i++)
                    if (_tireurs[i] != null && Apparence.CategorieOutilIs(outil, _tireurs[i])) return true;
            }
            catch { }
            return false;
        }

        static string Nom(Component c)
        {
            if (c == null) return "?";
            try { var lab = c.GetComponent<Labor>(); if (lab != null) return lab.name; } catch { }
            return c.name;
        }

        /// <summary>Porte une pièce du kit et aucun outil de tireur d'origine (métier forcé à ouvrier, même avec Actif = false).</summary>
        internal static bool EstPorteur(Toolbag tb)
        {
            if (tb == null) return false;
            Etat e = Lire(tb);
            return e.Porteur && !e.Tireur;
        }

        /// <summary>Porte la baguette, aucun outil de tireur d'origine, et le mage est actif.</summary>
        internal static bool EstMage(Toolbag tb)
        {
            if (tb == null || !Actif) return false;
            Etat e = Lire(tb);
            return e.Baguette && !e.Tireur;
        }

        internal static bool EstMage(Labor l) { return l != null && EstMage(l.toolbag); }

        static Toolbag ToolbagDe(Occupation o)
        {
            Profession p = o.Profession;
            if (p != null && p.toolbag != null) return p.toolbag;
            Labor l = o.GetComponent<Labor>();
            return l != null ? l.toolbag : null;
        }

        // ---------------------------------------------------------------- patchs de métier
        public static void OccupationPostfix(Occupation __instance, ref Occupation.Type __result)
        {
            if (__result != Occupation.Type.Archer || __instance == null) return;
            try { if (EstPorteur(ToolbagDe(__instance))) __result = Occupation.Type.Builder; } catch { }
        }

        public static void JobPostfix(Occupation __instance, ref Occupation.Job __result)
        {
            if (__result != Occupation.Job.Artificer || __instance == null) return;
            try { if (EstPorteur(ToolbagDe(__instance))) __result = Occupation.Job.Builder; } catch { }
        }

        public static void AnimationPostfix(Occupation __instance, ref int __result)
        {
            if (__result != 5 || __instance == null) return;
            try { if (EstPorteur(ToolbagDe(__instance))) __result = 0; } catch { }
        }

        public static void EquipementPostfix(Toolbag __instance)
        {
            if (__instance == null) return;
            Etat e;
            if (_etats.TryGetValue(__instance, out e)) { e.Expire = 0.0001f; _etats[__instance] = e; }   // relu au prochain appel
        }

        // ================================================================ pièces portées (relecture du 18/12)
        // Capture du 18/12 : chapeau couché au niveau du visage, cape invisible, bâton long pointe en bas, hache visible.
        // Cause lue dans le relevé : nos repères gardaient les axes de la pièce d'origine, posée par le jeu sur l'os
        // (axes d'os : le « haut » de l'os n'est pas le Y du monde), et la cape héritait de l'échelle (-1, 1, 1) et de la
        // place de la sacoche (sur la hanche). À l'équipement, on remet l'échelle de la pièce en positif et on place nos
        // repères en coordonnées du monde, d'après le corps du porteur (boîte de ses rendus animés) ; ils suivent
        // ensuite l'os. La baguette est replacée à la main chaque image (pointe vers l'avant et le haut).
        static readonly HashSet<string> _relevesPose = new HashSet<string>();
        static readonly string[] CleCale = { "cale0", "cale1", "cale2" }, ClePiece = { "piece0", "piece1", "piece2" };
        static bool _averti;
        static System.Reflection.MethodInfo _majVision;

        public static void PorterPostfix(Toolbag __instance, GameObject item)
        {
            if (__instance == null || item == null) return;
            try
            {
                CsrApparenceMage app = item.GetComponent<CsrApparenceMage>();
                if (app != null) Poser(__instance, item, app);
                OutilsCaches(__instance);
            }
            catch (Exception e) { if (!_averti) { _averti = true; Plugin.Log.LogWarning("[Mage] pièce portée : " + e); } }
        }

        // pièce réactivée encore équipée (porteur désactivé puis réactivé) : reposée comme à l'équipement
        internal static void Reprendre(CsrApparenceMage app)
        {
            try
            {
                Toolbag tb = app.GetComponentInParent<Toolbag>();
                if (tb == null) return;
                GameObject go = app.gameObject;
                for (int k = 0; k < 8; k++)
                    if (Outil(tb, k) == go) { PorterPostfix(tb, go); return; }
            }
            catch (Exception e) { if (!_averti) { _averti = true; Plugin.Log.LogWarning("[Mage] pièce reprise : " + e); } }
        }

        public static void RangerPostfix(Toolbag __instance, GameObject item)
        {
            if (__instance == null || item == null) return;
            try
            {
                CsrApparenceMage app = item.GetComponent<CsrApparenceMage>();
                if (app != null) { Rallumer(app); Restaurer(app); }
                OutilsCaches(__instance);
            }
            catch (Exception e) { if (!_averti) { _averti = true; Plugin.Log.LogWarning("[Mage] pièce rangée : " + e); } }
        }

        static Vector3 Devant(Transform t)
        {
            Vector3 f = t.forward; f.y = 0f;
            return f.sqrMagnitude < 1e-4f ? Vector3.forward : f.normalized;
        }

        // boîte (monde) des rendus animés du porteur : le corps, sans les outils (rendus rigides)
        static bool Corps(Toolbag tb, out Bounds b)
        {
            b = new Bounds(); bool any = false;
            _peaux.Clear();
            tb.GetComponentsInChildren(false, _peaux);   // liste réutilisée : pas de tableau alloué pendant la fenêtre de recalage
            for (int i = 0; i < _peaux.Count; i++)
            {
                SkinnedMeshRenderer r = _peaux[i];
                if (r == null || r.GetComponentInParent<CsrMarqueMage>() != null) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            _peaux.Clear();
            return any;
        }

        static readonly List<SkinnedMeshRenderer> _peaux = new List<SkinnedMeshRenderer>();

        static float Appui(Bounds b, Vector3 d)
        {
            Vector3 e = b.extents;
            return Vector3.Dot(b.center, d) + Mathf.Abs(e.x * d.x) + Mathf.Abs(e.y * d.y) + Mathf.Abs(e.z * d.z);
        }

        static float Inverse(float v) { return Mathf.Abs(v) < 0.001f ? (v < 0f ? -1000f : 1000f) : 1f / v; }

        static Transform Chercher(Transform t, string nom)
        {
            if (t.name == nom) return t;
            for (int i = 0; i < t.childCount; i++) { Transform r = Chercher(t.GetChild(i), nom); if (r != null) return r; }
            return null;
        }

        // pose locale de départ, notée une fois (avant toute modification) ; remise par Restaurer
        static void Noter(CsrApparenceMage app, Transform rep)
        {
            if (app.PoseNotee || rep == null) return;
            app.Rep = rep;
            app.RepParent = rep.parent;
            app.RepPos = rep.localPosition; app.RepRot = rep.localRotation; app.RepEch = rep.localScale;
            app.PieceEch = app.transform.localScale;
            app.PoseNotee = true;
        }

        internal static void Restaurer(CsrApparenceMage app)
        {
            SortirAtelier(app);
            app.Porteur = null; app.Sac = null; app.PoseCalee = false;
            if (!app.PoseNotee) return;
            if (app.Rep == null)
            {
                // repère détruit avec l'os d'un ancien porteur (cape) : pose à renoter, repère refait par Poser
                app.PoseNotee = false; app.Rep = null; app.RepParent = null;
            }
            else
            {
                if (app.Piece == 1)
                {
                    var souple = app.Rep.GetComponentInChildren<CsrCapeSouple>(true);
                    if (souple != null) souple.Portee = false;   // plus portée : forme de repos
                }
                // cape : repère rattaché à l'os Spine du porteur (relecture du 18/12) : remis sous la pièce
                if (app.RepParent != null && app.Rep.parent != app.RepParent)
                {
                    try { app.Rep.SetParent(app.RepParent, false); } catch { }   // hiérarchie en cours de destruction
                }
                app.Rep.localPosition = app.RepPos; app.Rep.localRotation = app.RepRot; app.Rep.localScale = app.RepEch;
            }
            app.transform.localScale = app.PieceEch;
        }

        // chapeau et cape : nouvelle pose pendant la fenêtre de 10 s qui suit l'équipement, de préférence porteur
        // immobile, tant que le corps n'a pas été mesuré ; ensuite le décalage local par rapport à l'os est gardé
        internal static void Recaler(CsrApparenceMage app)
        {
            if (app.Piece == 0 || app.PoseCalee || app.Sac == null || app.Verifs > 20) return;
            Vector3 p = app.Porteur.position;
            bool immobile = (p - app.DernierePos).sqrMagnitude < 0.0004f;
            app.DernierePos = p;
            if (!immobile && app.Verifs < 18) return;   // en fin de fenêtre, on accepte la posture du moment
            if (Poser(app.Sac, app.gameObject, app, immobile))
            {
                app.PoseCalee = true;
                if (_relevesPose.Add(CleCale[Mathf.Clamp(app.Piece, 0, 2)]))
                    Plugin.Log.LogInfo("[Mage] « " + app.name + " » recalée sur le corps " + (immobile ? "porteur immobile" : "en mouvement (fin de fenêtre)") + ", après " + app.Verifs + " essai(s) ; repère à " + ApparenceMagique.V(app.Rep != null ? app.Rep.position : Vector3.zero) + " (relevé unique).");
            }
        }

        // renvoie vrai si la pose a pu s'appuyer sur le corps mesuré. calage : appelé par Recaler, porteur immobile
        // (seule mesure de la cape gardée pour la session ; celle de l'équipement peut tomber en pose de liaison)
        static bool Poser(Toolbag tb, GameObject item, CsrApparenceMage app, bool calage = false)
        {
            Transform socket = item.transform.parent;
            if (socket == null) return false;
            bool premiere = app.Porteur == null;
            app.Porteur = tb.transform;
            app.Sac = tb;
            if (premiere) { app.Fenetre(); app.PoseCalee = false; app.DernierePos = tb.transform.position; }
            Vector3 avant = Devant(tb.transform);
            Bounds corps; bool aCorps = Corps(tb, out corps);
            // échelle de la pièce remise en positif (les trois pièces, relecture du 18/12 : la baguette aussi)
            Vector3 ls = item.transform.localScale;
            if (ls.x < 0f || ls.y < 0f || ls.z < 0f)
                item.transform.localScale = new Vector3(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z));
            Transform rep;
            string detail;
            if (app.Piece == 0)
            {
                app.Visuel = item.transform.Find(NomVisuelBaguette);
                rep = app.Visuel;
                Noter(app, rep);
                if (rep != null)
                {
                    Vector3 s = rep.parent.lossyScale;
                    rep.localScale = new Vector3(Inverse(s.x), Inverse(s.y), Inverse(s.z));
                    Tenir(app);
                }
                detail = "tenue à « " + socket.name + " », pointe vers l'avant et le haut";
            }
            else
            {
                // le repère peut être sous le rendu d'origine (AncreSurRendu) : recherche dans les enfants, pas la racine
                string nomRep = app.Piece == 1 ? NomCape : NomChapeau;
                // repère détruit avec l'os d'un ancien porteur (porteur détruit, pièce survivante) : relecture finale
                if (app.PoseNotee && app.Rep == null) { app.PoseNotee = false; app.Rep = null; app.RepParent = null; }
                rep = app.PoseNotee ? app.Rep : null;   // cape déjà rattachée à l'os Spine : plus sous la pièce
                for (int i = 0; i < item.transform.childCount && rep == null; i++) rep = Chercher(item.transform.GetChild(i), nomRep);
                if (rep == null && app.Piece == 1)
                {
                    // cape refaite sur la pièce (même construction que le modèle), puis cherchée de nouveau
                    ApparenceCape(item);
                    app.Refaire();
                    for (int i = 0; i < item.transform.childCount && rep == null; i++) rep = Chercher(item.transform.GetChild(i), nomRep);
                    if (rep != null && _relevesPose.Add("capeRefaite"))
                        Plugin.Log.LogInfo("[Mage] « " + item.name + " » : repère de la cape perdu avec l'os d'un ancien porteur, refait (relevé unique).");
                }
                if (rep == null) return false;
                Noter(app, rep);
                // échelle du monde ramenée à 1, signe compris (un parent en miroir retournerait nos faces)
                Vector3 s = rep.parent.lossyScale;
                rep.localScale = new Vector3(Inverse(s.x), Inverse(s.y), Inverse(s.z));
                if (app.Piece == 2)
                {
                    // sur le sommet de la tête : aplomb de l'os de la tête, juste sous le haut du corps
                    Vector3 p = socket.position;
                    if (aCorps) p.y = Mathf.Clamp(corps.max.y - 0.06f, socket.position.y, socket.position.y + 0.6f);
                    rep.position = p;
                    detail = "sommet " + (aCorps ? "du corps" : "de l'os") + " à y " + p.y.ToString("0.00");
                }
                else
                {
                    // collée au dos : test du 18/12, la boîte du corps (1,25 × 1,77 au sol, outils et animations
                    // compris) donnait 0,60 derrière, cape détachée. Distance fixe derrière l'os Spine, le long de
                    // -avant du porteur ; haut au cou, bas aux fesses (hauteur du bassin), quelle que soit la posture.
                    Transform cou = Chercher(tb.transform, "Bricktron Neck");
                    Transform dos = Chercher(tb.transform, "Bricktron Spine");
                    Transform bassin = Chercher(tb.transform, "Bricktron Pelvis");
                    // Capture du 18/12 19:20 (« la cape passe à travers ») : repère sur l'axe de l'os Spine, à hauteur
                    // du cou (agrafe), échelle 1 ; la forme vient du corps mesuré (CsrCapeSouple.Mesurer).
                    Vector3 axe = dos != null ? dos.position : socket.position;
                    float yHaut = cou != null ? cou.position.y + 0.02f : axe.y + 0.37f;
                    rep.position = new Vector3(axe.x, yHaut, axe.z);
                    rep.rotation = Quaternion.LookRotation(avant, Vector3.up);
                    detail = "haut au " + (cou != null ? "cou" : "dos + 0,37") + ", sur l'axe de l'os " + (dos != null ? dos.name : socket.name);
                    // relecture du 18/12 : le repère suivait l'os de la sacoche (AncreSurRendu), la cape se décollait quand
                    // le buste se penche. Rattaché à l'os Spine en gardant la pose du monde : il suit la colonne.
                    // Remis sous la pièce par Restaurer (rangement, pièce lâchée, désactivation).
                    if (dos != null && rep.parent != dos) { rep.SetParent(dos, true); detail += ", rattachée à l'os"; }
                    var souple = rep.GetComponentInChildren<CsrCapeSouple>(true);
                    if (souple != null)
                    {
                        // simulation de la cape (CapeSouple.cs) sur le profil mesuré du porteur
                        detail += ", souple, " + souple.Mesurer(tb.transform, rep, cou, dos, bassin, calage);
                        souple.Portee = true;
                    }
                    else detail += ", rigide (ancienne cape sans simulation)";
                }
                if (app.Piece == 2) rep.rotation = Quaternion.LookRotation(avant, Vector3.up);
            }
            if (_relevesPose.Add(ClePiece[Mathf.Clamp(app.Piece, 0, 2)])) RelevePose(tb, item, rep, aCorps, corps, detail);
            return aCorps;
        }

        // baguette : chaque image, à la main, pointe vers l'avant et le haut (après l'animation : LateUpdate)
        internal static void Tenir(CsrApparenceMage app)
        {
            Transform main = app.transform.parent;
            // pièce détachée sans OnUnequipTool (mise en stockage, dans un tas, porteur mort) : relecture du 18/12
            if (main == null || app.Porteur == null || app.Sac == null || !main.IsChildOf(app.Porteur))
            {
                Rallumer(app); Restaurer(app);
                return;
            }
            if (!Actif) { SortirAtelier(app); Rallumer(app); return; }
            if (app.Piece != 0) return;
            // relecture du 21/12 : SortirAtelier appelé pendant la désactivation de la hiérarchie (OnDisable → Restaurer)
            // peut voir son SetActive(true) refusé par Unity ; la baguette est rallumée ici, hors travail à l'atelier
            if (!app.Atelier && app.Visuel != null && !app.Visuel.gameObject.activeSelf) app.Visuel.gameObject.SetActive(true);
            // travail à un atelier : relu toutes les 0,25 s, et tout de suite quand un atelier commence (outil de
            // l'atelier visible dès le premier coup) ; pendant le travail, l'outil reste visible et la baguette rangée
            float t = Time.time;
            if (t >= app.ProchainAtelier || app.VersionAtelier != _versionAteliers)
            {
                app.ProchainAtelier = t + 0.25f;
                app.VersionAtelier = _versionAteliers;
                bool a = AuTravailAtelier(app.Sac);
                if (a != app.Atelier) BasculerAtelier(app, a);
            }
            if (app.Atelier) { if (app.Caches.Count > 0) Rallumer(app); return; }
            if (app.Visuel != null)
            {
                Vector3 avant = Devant(app.Porteur);
                app.Visuel.position = main.position;
                app.Visuel.rotation = Quaternion.FromToRotation(Vector3.up, (avant * 0.55f + Vector3.up * 0.85f).normalized);
            }
            List<Renderer> c = app.Caches;
            for (int i = 0; i < c.Count; i++) { Renderer r = c[i]; if (r != null && r.enabled) r.enabled = false; }
        }

        // outils du jeu (main, dos) d'un porteur de baguette : rendus coupés, rallumés dès qu'ils ne sont plus portés
        static bool OutilCachable(GameObject o)
        {
            if (o == null || o.GetComponent<CsrMarqueMage>() != null) return false;
            string n = o.name;
            return n.IndexOf("Bag", StringComparison.Ordinal) < 0 && n.IndexOf("Backpack", StringComparison.Ordinal) < 0;
        }

        static GameObject Outil(Toolbag tb, int k)
        {
            Toolbag.ToolLimbPair p;
            switch (k)
            {
                case 0: p = tb.RightHand; break;
                case 1: p = tb.LeftHand; break;
                case 2: p = tb.Back; break;
                case 3: p = tb.Head; break;
                case 4: p = tb.Neck; break;
                case 5: p = tb.Front; break;
                case 6: p = tb.RightFoot; break;
                default: p = tb.LeftFoot; break;
            }
            return p != null ? p.Tool : null;
        }

        // emplacements 0 à 2 (mains et dos) : outils cachés ; 0 à 7 : recherche de la baguette
        static void OutilsCaches(Toolbag tb)
        {
            CsrApparenceMage b = null;
            for (int k = 0; k < 8 && b == null; k++)
            {
                GameObject o = Outil(tb, k);
                if (o != null && o.GetComponent<CsrBaguetteMage>() != null) b = o.GetComponent<CsrApparenceMage>();
            }
            if (b == null) return;
            if (!EstMage(tb)) { Rallumer(b); return; }   // mage inactif, ou tireur (arc, arbalète) : outils visibles
            if (b.Atelier) { Rallumer(b); return; }      // au travail à un atelier : l'outil de l'atelier reste en main
            // rallumer ce qui n'est plus porté
            for (int i = b.Caches.Count - 1; i >= 0; i--)
            {
                Renderer r = b.Caches[i];
                bool porte = false;
                if (r != null)
                    for (int k = 0; k < 3 && !porte; k++)
                    {
                        GameObject o = Outil(tb, k);
                        porte = o != null && r.transform.IsChildOf(o.transform) && OutilCachable(o);
                    }
                if (porte) continue;
                b.Caches.RemoveAt(i);
                if (r != null) { r.enabled = true; MajVision(r.gameObject); }
            }
            // ne coupe (et ne retient) que les rendus allumés : un détail éteint exprès ou un mage ennemi sous le
            // brouillard reste éteint, Rallumer ne touchera jamais qu'à ce que l'on a coupé
            for (int k = 0; k < 3; k++)
            {
                GameObject o = Outil(tb, k);
                if (!OutilCachable(o)) continue;
                int n = 0;
                foreach (Renderer r in o.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.enabled || b.Caches.Contains(r)) continue;
                    b.Caches.Add(r); n++;
                    r.enabled = false;
                }
                if (n > 0 && _relevesPose.Add("outil:" + o.name))
                    Plugin.Log.LogInfo("[Mage] outil du jeu caché sur un mage (relevé unique par outil) : « " + o.name + " », " + n + " rendu(s), porté à « " + (o.transform.parent != null ? o.transform.parent.name : "?") + " ».");
            }
        }

        internal static void Rallumer(CsrApparenceMage app)
        {
            if (app == null || app.Caches.Count == 0) return;
            for (int i = 0; i < app.Caches.Count; i++)
            {
                Renderer r = app.Caches[i];
                if (r != null) { r.enabled = true; MajVision(r.gameObject); }
            }
            app.Caches.Clear();
        }

        // le brouillard de guerre du jeu (LocalFactionVision) reprend la main sur un outil rallumé
        static void MajVision(GameObject go)
        {
            try
            {
                Component v = go.GetComponentInParent(typeof(LocalFactionVision));
                if (v == null) return;
                if (_majVision == null) _majVision = AccessTools.Method(typeof(LocalFactionVision), "UpdateVisibility");
                if (_majVision != null) _majVision.Invoke(v, null);
            }
            catch { }
        }

        static void RelevePose(Toolbag tb, GameObject item, Transform rep, bool aCorps, Bounds corps, string detail)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("[Mage] « ").Append(item.name).Append(" » posée sur le corps (relevé unique) : ").Append(detail)
              .Append(" ; porteur ").Append(tb.name).Append(", corps ").Append(aCorps ? "y " + corps.min.y.ToString("0.00") + "→" + corps.max.y.ToString("0.00") + ", taille " + ApparenceMagique.V(corps.size) : "introuvable")
              .Append(", os ").Append(item.transform.parent.name).Append(" à ").Append(ApparenceMagique.V(item.transform.parent.position))
              .Append(", échelle de la pièce ").Append(ApparenceMagique.V(item.transform.lossyScale));
            if (rep != null) sb.Append(", repère ").Append(rep.name).Append(" à ").Append(ApparenceMagique.V(rep.position)).Append(" haut ").Append(ApparenceMagique.V(rep.up));
            int vis = 0, masq = 0;
            var noms = new System.Text.StringBuilder();
            foreach (Renderer r in item.GetComponentsInChildren<Renderer>(true))
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                bool visible = r.enabled && r.gameObject.activeInHierarchy && !(mf != null && (mf.sharedMesh == null || mf.sharedMesh == ApparenceMagique.Vide));
                if (r is ParticleSystemRenderer) visible = false;
                if (visible) { vis++; noms.Append(noms.Length > 0 ? ", " : "").Append(r.name); } else masq++;
            }
            sb.Append(" ; rendus visibles ").Append(vis).Append(" (").Append(noms).Append("), masqués ").Append(masq).Append('.');
            Plugin.Log.LogInfo(sb.ToString());
        }

        // un kit d'artificier fabriqué ou un outil choisi par catégorie ne doit jamais devenir une pièce du mage
        public static void SelectBestToolPostfix(ref FactoryTemplate __result)
        {
            if (__result == null) return;
            try
            {
                Factory.AssetKey k = __result.AssetKey;
                Factory.AssetKey src;
                if (k == null || !_sources.TryGetValue(k.Name, out src)) return;
                Factory fs = Fabrique.FindFactory(src.Factory);
                FactoryTemplate t = fs != null ? fs.GetTemplate(src.Name) : null;
                if (t != null) __result = t;
            }
            catch { }
        }

        public static void IconePostfix(Builder __instance, ref Sprite __result)
        {
            if (__instance == null || !Actif) return;
            try
            {
                if (!EstMage(__instance.toolbag)) return;
                Sprite s = Icones.Get("mage");
                if (s != null) __result = s;
            }
            catch { }
        }

        // ---------------------------------------------------------------- refus de travaux
        public static void JamaisPostfix(Labor labor, ref bool __result)
        {
            if (!__result || labor == null) return;
            try { if (EstMage(labor)) __result = false; } catch { }
        }

        // ---------------------------------------------------------------- travail aux ateliers (demande du 21/12)
        // ateliers dont le travail est en cours, vus localement (hôte et invités : crochet de la variable synchronisée)
        static readonly List<CraftingState> _ateliersAuTravail = new List<CraftingState>();
        static readonly HashSet<string> _relevesAtelier = new HashSet<string>();
        // incrémenté à chaque début de travail : chaque baguette relit la liste à l'image suivante, sans attendre 0,25 s
        static int _versionAteliers;

        public static void TravailAtelierPostfix(CraftingState __instance, bool __0)
        {
            if (__instance == null) return;
            try
            {
                if (__0) { if (!_ateliersAuTravail.Contains(__instance)) _ateliersAuTravail.Add(__instance); _versionAteliers++; }
                else _ateliersAuTravail.Remove(__instance);
            }
            catch { }
        }

        // état initial reçu par un invité : atelier déjà au travail ajouté à la liste (le crochet n'est pas appelé)
        public static void EtatInitialAtelierPostfix(CraftingState __instance, bool __1)
        {
            if (!__1 || __instance == null) return;
            try
            {
                if (__instance.Working && !_ateliersAuTravail.Contains(__instance)) { _ateliersAuTravail.Add(__instance); _versionAteliers++; }
            }
            catch { }
        }

        // le porteur de ce sac est-il l'opérateur d'un atelier au travail ? (ateliers détruits ou arrêtés retirés au passage)
        static bool AuTravailAtelier(Toolbag sac)
        {
            if (sac == null) return false;
            for (int i = _ateliersAuTravail.Count - 1; i >= 0; i--)
            {
                CraftingState st = _ateliersAuTravail[i];
                // atelier détruit, arrêté, ou rendu à la réserve (WrapNode saute WorkEnded si l'atelier est libéré)
                if (st == null || !st.Working || !st.isActiveAndEnabled) { _ateliersAuTravail.RemoveAt(i); continue; }
                Labor op = st.Operator;
                if (op != null && op.toolbag == sac) return true;
            }
            return false;
        }

        // cet ouvrier opère-t-il un atelier au travail ? (même nettoyage que AuTravailAtelier)
        static bool OpereAtelierAuTravail(Labor labor)
        {
            if (labor == null) return false;
            for (int i = _ateliersAuTravail.Count - 1; i >= 0; i--)
            {
                CraftingState st = _ateliersAuTravail[i];
                if (st == null || !st.Working || !st.isActiveAndEnabled) { _ateliersAuTravail.RemoveAt(i); continue; }
                if (st.Operator == labor) return true;
            }
            return false;
        }

        // début du travail : outils du jeu rallumés (l'outil de l'atelier en main), baguette rangée ; fin : l'inverse
        static void BasculerAtelier(CsrApparenceMage app, bool auTravail)
        {
            app.Atelier = auTravail;
            if (app.Visuel != null) app.Visuel.gameObject.SetActive(!auTravail);
            if (auTravail) Rallumer(app);
            else if (app.Sac != null) OutilsCaches(app.Sac);
            if (_relevesAtelier.Add(auTravail ? "debut" : "fin"))
            {
                string qui = app.Porteur != null ? app.Porteur.name : "?";
                Plugin.Log.LogInfo(auTravail
                    ? "[Mage] " + qui + " travaille à un atelier : outil de l'atelier en main, baguette rangée (relevé unique)."
                    : "[Mage] " + qui + " a fini à l'atelier : outil caché, baguette reprise (relevé unique).");
            }
        }

        // baguette montrée de nouveau (pièce rangée, lâchée, désactivée, mage désactivé)
        internal static void SortirAtelier(CsrApparenceMage app)
        {
            if (!app.Atelier) return;
            app.Atelier = false;
            if (app.Visuel != null) app.Visuel.gameObject.SetActive(true);
        }

        public static void AtelierPlacePostfix(CraftingStation __instance, Labor __0, ref bool __result)
        {
            if (__result || __0 == null || __instance == null) return;
            try
            {
                // relecture du 21/12 : pas pendant le travail du mage à cet atelier (sinon deux Bricktrons sur la même
                // recette, et la baguette du mage revenait en plein travail)
                Labor op = __instance.Operator;
                if (EstMage(op) && !EstMage(__0) && !OpereAtelierAuTravail(op)) __result = true;
            }
            catch { }
        }

        public static void SpecialisePostfix(Labor labor, ref bool __result)
        {
            if (!__result || labor == null || !Plugin.MageSpecialise.Value) return;
            try { if (EstMage(labor)) __result = false; } catch { }
        }

        public static void BuildIsMatchForPostfix(BuildGoal __instance, Labor labor, ref bool __result)
        {
            if (!__result || labor == null || __instance == null) return;
            try
            {
                if (!EstMage(labor)) return;
                if (__instance.IsAnti) { __result = false; return; }
                // HorsPortee = 1 : sans source à portée, le chantier est laissé dès le choix du travail (sinon il était
                // accepté, échouait à l'exécution, puis repris en boucle)
                if (Plugin.MageHorsPortee.Value == 1 && NetworkServer.active)
                {
                    long cle = ((long)__instance.GetInstanceID() << 32) | (uint)labor.GetInstanceID();
                    string raison = RaisonHorsPortee(__instance, labor, cle);
                    if (raison != null)
                    {
                        __result = false;
                        Laisse(__instance);
                        JournalRefus(labor, __instance, raison, cle);
                    }
                }
            }
            catch { }
        }

        // raison du refus retenue 3 s par couple (chantier, mage) : IsMatchFor est appelé très souvent (null = source à portée)
        static readonly Dictionary<long, KeyValuePair<float, string>> _portees = new Dictionary<long, KeyValuePair<float, string>>();
        static string RaisonHorsPortee(BuildGoal goal, Labor labor, long cle)
        {
            float now = Time.realtimeSinceStartup;
            KeyValuePair<float, string> c;
            if (_portees.TryGetValue(cle, out c) && now < c.Key) return c.Value;
            string raison = labor.recepteur.FirstThatFitsIn(goal.recepteur) != null ? null
                            : Refus(labor, labor.Find(goal.recepteur), labor.transform.position);
            _portees[cle] = new KeyValuePair<float, string>(now + 3f, raison);
            if (raison != null) NoterRaison(raison);
            return raison;
        }

        // chantiers laissés : comptés une fois chacun (refus au choix du travail et échec à l'exécution confondus)
        static readonly HashSet<int> _chantiersLaisses = new HashSet<int>();
        static void Laisse(BuildGoal goal)
        {
            if (goal != null && _chantiersLaisses.Add(goal.GetInstanceID())) _laisses++;
        }

        // refus au choix du travail : une ligne par couple (chantier, mage) ; au-delà de 12 lignes, une toutes les 30 s
        static readonly HashSet<long> _refusJournalises = new HashSet<long>();
        static int _journalRefus;
        static float _prochainJournalRefus;
        static void JournalRefus(Labor labor, BuildGoal goal, string raison, long cle)
        {
            if (_refusJournalises.Contains(cle)) return;
            float now = Time.realtimeSinceStartup;
            _journalRefus++;
            if (_journalRefus > 12 && now < _prochainJournalRefus) return;
            _prochainJournalRefus = now + 30f;
            _refusJournalises.Add(cle);
            Plugin.Log.LogInfo("[Mage] " + Nom(labor) + " : aucune source à portée pour " + goal.name + " (" + raison +
                               ") : chantier refusé au choix du travail." + (_journalRefus > 12 ? " [" + _journalRefus + " refus]" : ""));
        }

        // ---------------------------------------------------------------- mains vides (toutes les machines)
        // charges en orbite : le jeu n'affiche pas d'objet tenu par le mage (OrbiteDesCharges désactivé : affichage du jeu)
        static readonly Dictionary<Recepteur, KeyValuePair<float, bool>> _mains = new Dictionary<Recepteur, KeyValuePair<float, bool>>();
        static bool MainsVidesMage(Recepteur r)
        {
            if (r == null || !Actif || !Plugin.MageOrbite.Value) return false;
            KeyValuePair<float, bool> c;
            float now = Time.realtimeSinceStartup;
            if (_mains.TryGetValue(r, out c) && now < c.Key) return c.Value;
            Labor l = r.GetComponent<Labor>();
            bool v = l != null && EstMage(l.toolbag);
            _mains[r] = new KeyValuePair<float, bool>(now + 1f, v);
            return v;
        }

        // ================================================================ travail (hôte)
        // Retour en jeu du 18/12 (« il pose trop souvent comme un ouvrier ») : causes trouvées
        // - portée de pose de 6 cases : la plupart des blocs d'un chantier étaient plus loin ;
        // - déjà chargé mais trop loin : il allait au pied du bloc (GoStoreIn) et posait à la main ;
        // - source refusée (au sol, trop loin, hors de vue…) : tout le travail repassait au jeu, pose à la main comprise.
        // Désormais : il marche vers le bloc seulement jusqu'à la portée de pose (Approche), et après un ramassage à pied
        // il reprend la décision (ApresRamassage), donc pose à distance dès qu'il est assez près.
        static int _poses, _amenes, _aPied, _laisses, _interrompus, _approches, _posesPied;
        // compteurs de la minute (une ligne au plus toutes les 60 s) et raisons de refus de la minute
        static int _minDist, _minPied, _minApproches, _minRamassages;
        static readonly Dictionary<string, int> _minRaisons = new Dictionary<string, int>();
        static float _prochaineMinute;
        static readonly HashSet<string> _plafondsSignales = new HashSet<string>();
        // sort en cours : charge (comptée à la pose), chantier et tâche du jeu au lancement (tâche changée = ordre du joueur)
        struct EnVol { public int N; public BuildGoal Goal; public object Tache; }
        static readonly Dictionary<Labor, EnVol> _enVol = new Dictionary<Labor, EnVol>();
        static readonly List<Labor> _volsCoupes = new List<Labor>();
        static float _prochainVerifVols;
        static int _journalVol, _journalPied;
        static float _prochainJournalVol, _prochainJournalPied;

        static readonly Func<BuildGoal, Labor, Node> _travail = Travail;
        static readonly Func<BuildGoal, Labor, Node> _depose = Depose;
        static readonly Func<BuildGoal, Labor, Node> _apresVol = ApresVol;
        static readonly Func<BuildGoal, Labor, Node> _apresRamassage = ApresRamassage;
        static readonly Func<BuildGoal, Labor, Node> _poseAuPied = PoseAuPied;
        static readonly Func<BuildGoal, Labor, Node> _ramassagePied = RamassagePied;
        static readonly Func<Labor, BuildGoal, bool> _aPortee = APortee;
        static readonly Func<Exceptions.ObjectHasBeenMovedFromRecepteur, BuildGoal, Labor, Node> _reprise = Reprise;

        public static bool GetWorkNodePrefix(BuildGoal __instance, Labor labor, ref Node __result)
        {
            try
            {
                if (!NetworkServer.active || !Actif || __instance == null || labor == null || __instance.IsAnti) return true;
                if (!EstMage(labor)) return true;
                // décision au moment où le nœud s'exécute (pas quand le travail est choisi)
                __result = Node.Do(_travail, __instance, labor);
                return false;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Mage] GetWorkNode : " + e.Message); return true; }
        }

        static Vector3 PosChantier(BuildGoal g) { return g.transform.position + new Vector3(0f, 0.5f, 0f); }

        static bool Invalide(BuildGoal goal, Labor labor) { return goal.IsNullOrReleased() || labor.IsNullOrReleased() || !goal.IsValid(); }

        static Node Travail(BuildGoal goal, Labor labor)
        {
            try
            {
                if (Invalide(goal, labor)) return Node.Empty;
                Vector3 pm = labor.transform.position, pc = PosChantier(goal);
                int portee = Plugin.MagePorteePose.Value;
                bool posePossible = portee > 0 && Vector3.Distance(pm, pc) <= portee;

                // A. il porte déjà ce qu'il faut (charges en orbite, ramassage à pied, sort précédent)
                GameObject porte = labor.recepteur.FirstThatFitsIn(goal.recepteur);
                if (porte != null)
                {
                    if (!posePossible) return Approche(goal, labor);
                    int np = ChargeUtile(labor, goal, porte);
                    int ms = Vol(labor, porte, Main(labor), pc, np, true);
                    Lancement(labor, goal, np);
                    return (StaticNode)Node.Sequence.Do(NavigationNodes.TurnToward(labor, XYZ.FromVector3(pc)) as StaticNode ?? Node.Empty)
                        .Do(Node.WaitForMilliseconds(ms)).Do(_depose, goal, labor);
                }

                // B. une source à portée
                GameObject item = labor.Find(goal.recepteur);
                string raison = Refus(labor, item, pm);
                if (raison != null)
                {
                    NoterRaison(raison);
                    if (Plugin.MageHorsPortee.Value == 1)
                    {
                        Laisse(goal);
                        JournalPied(labor, goal, raison, true);
                        return Node.Fail(Exceptions.CannotFindWhatINeedToPickUp.Get);
                    }
                    return APied(goal, labor, raison);
                }

                GameComponent comp = item.GetComponent<GameComponent>();
                Recepteur src = comp.ParentRecepteur;
                Factory.AssetKey cle = comp.AssetKey;
                int besoin = ChargeMax;
                try { if (cle != null) besoin = Mathf.Clamp(goal.recepteur.CanFitUpTo(cle), 1, ChargeMax); } catch { }
                // charges portées par magie : au moins MageCharges objets par sort (les suivants servent aux blocs suivants) ;
                // la capacité du Bricktron reste la limite du jeu (TakeSome ne transfère que ce qui tient dans l'inventaire)
                int upTo = Mathf.Clamp(Mathf.Max(besoin, Plugin.MageCharges.Value), 1, ChargeMax);
                // Refus n'a regardé que le premier objet : la prise est bornée au nombre d'objets du même modèle non réservés
                // du stockage. TakeSome choisit lui-même lesquels : un objet réservé peut encore partir si le stockage mélange
                // réservés et libres (rare : l'autre Bricktron retrouvera un objet équivalent).
                if (cle != null) upTo = Mathf.Min(upTo, Mathf.Max(1, Libres(src, cle, upTo)));
                Vector3 ps = item.transform.position;
                int avant = Compte(labor.recepteur);
                PickUpNode.TakeSome(labor, comp, upTo);
                int n = Compte(labor.recepteur) - avant;
                if (n <= 0 || labor.recepteur.FirstThatFitsIn(goal.recepteur) == null)
                {
                    // rien pris (objet tenu par un Bricktron selon le jeu, déjà parti, inventaire d'un autre type…)
                    NoterRaison("prise à distance refusée par le jeu");
                    if (n > 0) return Node.Empty;   // pris mais inutilisable ici : le jeu choisira le travail suivant
                    return APied(goal, labor, "prise à distance refusée par le jeu");
                }
                if (n < upTo && n < Plugin.MageCharges.Value) Plafond(item, n);

                JournalVol(labor, n, item, src, Vector3.Distance(pm, ps), goal);
                Son(labor);
                int pose = Mathf.Min(n, besoin);
                if (posePossible)
                {
                    // ce que demande le bloc vole vers lui ; le reste rejoint l'orbite du mage
                    Lancement(labor, goal, pose);
                    int ms = Vol(labor, item, ps, pc, pose, true);
                    if (n > pose) Vol(labor, item, ps, Main(labor), n - pose, false);
                    return (StaticNode)Node.Sequence.Do(NavigationNodes.TurnToward(labor, XYZ.FromVector3(ps)) as StaticNode ?? Node.Empty)
                        .Do(Node.WaitForMilliseconds(ms)).Do(_depose, goal, labor);
                }
                Lancement(labor, goal, n);
                int ms2 = Vol(labor, item, ps, Main(labor), n, false);
                return (StaticNode)Node.Sequence.Do(Node.WaitForMilliseconds(ms2)).Do(_apresVol, goal, labor);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Mage] sort : " + e.Message + " : travail du jeu.");
                _minPied++; _posesPied++;
                try { return goal.GetWorkNodeOriginal(labor); } catch { return Node.Empty; }
            }
        }

        // ramassage à pied (code du jeu, borné par l'IA si PrendreSeulementLeNecessaire), puis nouvelle décision : pose à
        // distance dès qu'il est à portée du bloc
        static Node APied(BuildGoal goal, Labor labor, string raison)
        {
            _aPied++; _minRamassages++;
            JournalPied(labor, goal, raison, false);
            return (StaticNode)Node.Sequence.Do(_ramassagePied, goal, labor).Do(_apresRamassage, goal, labor);
        }

        static Node RamassagePied(BuildGoal g, Labor l) { return PickUpNode.FindAndPickUp(l, g.recepteur, 20); }

        static Node ApresRamassage(BuildGoal goal, Labor labor)
        {
            if (Invalide(goal, labor)) return Node.Empty;
            // rien d'utile ramassé : le travail s'arrête, le jeu en choisira un autre (pas de boucle de ramassage)
            if (labor.recepteur.FirstThatFitsIn(goal.recepteur) == null) return Node.Empty;
            return Travail(goal, labor);
        }

        // chargé mais trop loin : il marche vers le bloc (trajet du jeu, GoStoreIn) et s'arrête dès qu'il est à portée de
        // pose (condition vérifiée à chaque pas : échec volontaire attrapé par le Catcher, puis nouvelle décision)
        static Node Approche(BuildGoal goal, Labor labor)
        {
            if (Plugin.MagePorteePose.Value <= 0)
            {
                _minPied++; _posesPied++;
                return StoreNode.GoStoreIn(labor, goal);
            }
            _approches++; _minApproches++;
            var marche = StoreNode.GoStoreIn(labor, goal)
                .FailWhen(Exceptions.ObjectHasBeenMovedFromRecepteur.Get).Condition(_aPortee, labor, goal).ToNode;
            return (StaticNode)Node.Catcher.Do((StaticNode)Node.Sequence.Do(marche).Do(_poseAuPied, goal, labor)).Catch(_reprise, goal, labor);
        }

        static bool APortee(Labor l, BuildGoal g)
        {
            if (l == null || g == null) return false;
            return Vector3.Distance(l.transform.position, PosChantier(g)) <= Plugin.MagePorteePose.Value - 0.5f;
        }

        static Node Reprise(Exceptions.ObjectHasBeenMovedFromRecepteur e, BuildGoal goal, Labor labor) { return Travail(goal, labor); }

        // arrivé au pied du bloc sans être passé à portée (portée réglée très courte) : pose faite par le jeu
        static Node PoseAuPied(BuildGoal goal, Labor labor) { _minPied++; _posesPied++; return Node.Empty; }

        // charge utile d'une pose depuis l'inventaire : ce que le bloc accepte, sans dépasser ce que porte le mage
        static int ChargeUtile(Labor labor, BuildGoal goal, GameObject porte)
        {
            int n = Compte(labor.recepteur);
            try
            {
                GameComponent gc = porte.GetComponent<GameComponent>();
                if (gc != null && gc.AssetKey != null) n = Mathf.Min(n, goal.recepteur.CanFitUpTo(gc.AssetKey));
            }
            catch { }
            return Mathf.Max(1, n);
        }

        static void NoterRaison(string raison)
        {
            int c;
            _minRaisons.TryGetValue(raison, out c);
            _minRaisons[raison] = c + 1;
        }

        // le jeu a donné moins que les charges demandées : capacité d'un Bricktron pour cette ressource (une ligne par ressource)
        static void Plafond(GameObject item, int n)
        {
            string nom = NomObjet(item);
            if (!_plafondsSignales.Add(nom)) return;
            Plugin.Log.LogInfo("[Mage] « " + nom + " » : le jeu limite la charge à " + n + " (capacité d'un Bricktron pour cette ressource), " +
                               "réglage ChargesPorteesParMagie = " + Plugin.MageCharges.Value + ".");
        }

        static void JournalMinute()
        {
            if (_minDist + _minPied + _minApproches + _minRamassages == 0 && _minRaisons.Count == 0) return;
            string raison = null; int nb = 0;
            foreach (var kv in _minRaisons) if (kv.Value > nb) { nb = kv.Value; raison = kv.Key; }
            Plugin.Log.LogInfo("[Mage] dernière minute : " + _minDist + " pose(s) à distance, " + _minPied + " pose(s) au pied du bloc, " +
                               _minApproches + " approche(s) jusqu'à portée, " + _minRamassages + " ramassage(s) à pied" +
                               (raison != null ? " ; refus principal : « " + raison + " » (" + nb + " fois)" : " ; aucun refus") + ".");
            _minDist = _minPied = _minApproches = _minRamassages = 0;
            _minRaisons.Clear();
        }

        // dépose depuis la place du mage (le jeu ne contrôle pas la distance dans StoreIn) ; chantier annulé : il garde la charge
        static Node Depose(BuildGoal goal, Labor labor)
        {
            bool enCours;
            int n = Retirer(labor, out enCours);
            if (Invalide(goal, labor))
            {
                // déjà compté par VerifierVols si l'entrée a été retirée entre-temps
                if (enCours) { EteindreVolsDe(labor); Interrompu(labor, "chantier annulé ou plein"); }
                return Node.Empty;
            }
            _poses += n; _minDist += n;
            return StoreNode.StoreIn(labor, goal);
        }

        // charge arrivée au mage (source loin du bloc) : nouvelle décision (approche jusqu'à portée puis pose à distance)
        static Node ApresVol(BuildGoal goal, Labor labor)
        {
            bool enCours;
            int n = Retirer(labor, out enCours);
            if (Invalide(goal, labor))
            {
                if (enCours) { EteindreVolsDe(labor); Interrompu(labor, "chantier annulé ou plein"); }
                return Node.Empty;
            }
            _amenes += n;
            return Travail(goal, labor);
        }

        static void Lancement(Labor labor, BuildGoal goal, int n)
        {
            object tache = null;
            try { tache = labor.CurrentTask; } catch { }
            _enVol[labor] = new EnVol { N = n, Goal = goal, Tache = tache };
        }

        static int Retirer(Labor labor, out bool enCours)
        {
            EnVol e;
            enCours = false;
            if (labor == null || !_enVol.TryGetValue(labor, out e)) return 0;
            _enVol.Remove(labor);
            enCours = true;
            return e.N;
        }

        // hôte, toutes les 0,2 s pendant un sort : la tâche du mage a changé (ordre du joueur, travail annulé) ou le
        // chantier a disparu → le nœud de dépose ne s'exécutera jamais : vol éteint, sort compté interrompu
        static void VerifierVols()
        {
            _volsCoupes.Clear();
            foreach (var kv in _enVol)
            {
                Labor l = kv.Key;
                if (l == null) { _volsCoupes.Add(l); continue; }
                EnVol e = kv.Value;
                if (e.Goal.IsNullOrReleased() || l.IsNullOrReleased() || (e.Tache != null && !ReferenceEquals(l.CurrentTask, e.Tache)))
                    _volsCoupes.Add(l);
            }
            for (int i = 0; i < _volsCoupes.Count; i++)
            {
                Labor l = _volsCoupes[i];
                EnVol e;
                _enVol.TryGetValue(l, out e);
                _enVol.Remove(l);
                if (l == null) continue;   // mage détruit : TickVols efface ses vols
                EteindreVolsDe(l);
                Interrompu(l, e.Goal.IsNullOrReleased() ? "chantier annulé" : "ordre du joueur ou travail changé");
            }
            _volsCoupes.Clear();
        }

        // objets du même modèle que cle, non réservés, dans le stockage (compte arrêté à max)
        static int Libres(Recepteur src, Factory.AssetKey cle, int max)
        {
            int n = 0;
            try
            {
                Knowledge k = Knowledge.Instance;
                foreach (IDescriptor d in src.StoredItems)
                {
                    if (d == null || d.GameObject == null) continue;
                    GameComponent gc = d.GameObject.GetComponent<GameComponent>();
                    if (gc == null || gc.AssetKey == null || gc.AssetKey.Name != cle.Name || gc.AssetKey.Factory != cle.Factory) continue;
                    if (k != null && k.IsReserved(d.GameObject)) continue;
                    if (++n >= max) break;
                }
            }
            catch { return max; }
            return n;
        }

        static void Interrompu(Labor labor, string raison)
        {
            _interrompus++;
            Plugin.Log.LogInfo("[Mage] sort interrompu (" + raison + ") : charge gardée par " + Nom(labor) + ".");
        }

        // raison de ne pas faire voler (null = sort possible)
        static string Refus(Labor labor, GameObject item, Vector3 pm)
        {
            if (item == null) return "aucune source connue";
            GameComponent comp = item.GetComponent<GameComponent>();
            if (comp == null) return "objet inconnu";
            Recepteur src = comp.ParentRecepteur;
            if (src == null) return "objet au sol";
            if (src == labor.recepteur) return "déjà porté";
            if (src.GetComponent<Goal>() != null) return "objet dans un autre chantier";
            if (src.GetComponent<Labor>() != null || src.GetComponentInParent<Labor>() != null) return "objet porté par un Bricktron";
            Rigidbody rb = src.GetComponentInParent<Rigidbody>();
            if (rb != null && !rb.isKinematic && rb.velocity.sqrMagnitude > 0.04f) return "stockage en mouvement";
            if (Bouge(src)) return "stockage en mouvement";
            try { if (Knowledge.Instance != null && Knowledge.Instance.IsReserved(item)) return "objet réservé"; } catch { }
            float d = Vector3.Distance(pm, item.transform.position);
            if (d > Plugin.MagePortee.Value) return "aucune source à moins de " + Plugin.MagePortee.Value + " cases";
            if (Plugin.MageLigneDeVue.Value)
            {
                Vector3 a = pm + Vector3.up * 1.2f, b = src.transform.position + Vector3.up * 0.5f;
                RaycastHit hit;
                if (Physics.Linecast(a, b, out hit) && hit.collider != null && hit.collider.transform.root != src.transform.root && hit.collider.transform.root != labor.transform.root)
                    return "stockage hors de vue";
            }
            return null;
        }

        // stockage déplacé depuis le dernier regard (brouette poussée) : position retenue 1 s
        static readonly Dictionary<Recepteur, KeyValuePair<float, Vector3>> _positions = new Dictionary<Recepteur, KeyValuePair<float, Vector3>>();
        static bool Bouge(Recepteur src)
        {
            Vector3 p = src.transform.position;
            float now = Time.realtimeSinceStartup;
            KeyValuePair<float, Vector3> c;
            bool bouge = _positions.TryGetValue(src, out c) && now - c.Key < 3f && (c.Value - p).sqrMagnitude > 0.01f;
            _positions[src] = new KeyValuePair<float, Vector3>(now, p);
            return bouge;
        }

        static int Compte(Recepteur r)
        {
            if (r == null) return 0;
            return r.StoredItems.Count;
        }

        static void JournalVol(Labor labor, int n, GameObject item, Recepteur src, float dist, BuildGoal goal)
        {
            float now = Time.realtimeSinceStartup;
            _journalVol++;
            if (_journalVol > 12 && now < _prochainJournalVol) return;
            _prochainJournalVol = now + 20f;
            XYZ v = XYZ.FromVector3(goal.transform.position);
            Plugin.Log.LogInfo("[Mage] " + Nom(labor) + " fait voler " + n + " × " + NomObjet(item) + " de " + (src != null ? src.name : "?") +
                               " (" + dist.ToString("F1") + " cases) vers " + goal.name + " (" + v.x + ", " + v.y + ", " + v.z + ")" +
                               (_journalVol > 12 ? " [" + _journalVol + " sorts]" : "") + ".");
        }

        static void JournalPied(Labor labor, BuildGoal goal, string raison, bool laisse)
        {
            float now = Time.realtimeSinceStartup;
            _journalPied++;
            if (_journalPied > 12 && now < _prochainJournalPied) return;
            _prochainJournalPied = now + 20f;
            Plugin.Log.LogInfo("[Mage] " + Nom(labor) + " : " + raison + " pour " + (goal != null ? goal.name : "?") +
                               (laisse ? " : laisse le chantier." : " : va chercher à pied.") + (_journalPied > 12 ? " [" + _journalPied + " fois]" : ""));
        }

        static string NomObjet(GameObject g)
        {
            if (g == null) return "?";
            string n = g.name;
            int i = n.IndexOf('(');
            return i > 0 ? n.Substring(0, i).Trim() : n;
        }

        // main de la baguette (devant le buste) : départ des charges posées depuis l'orbite, arrivée de celles qu'il fait venir
        static Vector3 Main(Labor labor)
        {
            Transform t = labor.transform;
            return t.position + Vector3.up * 1.3f + t.forward * 0.35f;
        }

        // ================================================================ visuels
        // ---------------------------------------------------------------- vols (hôte)
        sealed class VolFx
        {
            public GameObject Go; public MeshFilter Mf; public MeshRenderer Mr; public GameObject Halo;
            public Transform[] L = new Transform[8]; public LucioleFx[] F = new LucioleFx[8]; public int NbL;
            public Vector3 A, B; public float Debut, Duree; public bool Actif; public float Phase;
            public Labor Mage; public bool VersChantier;   // arrivée au chantier (son de pose) ou au mage (silence)
        }
        static readonly VolFx[] _vols = new VolFx[ReserveVols];
        static GameObject _racine;
        static ParticleSystem _eclat;
        static readonly Dictionary<Labor, Light> _lumieres = new Dictionary<Labor, Light>();
        static readonly Dictionary<Labor, float> _finSort = new Dictionary<Labor, float>();
        static readonly Dictionary<Labor, float> _dernierSon = new Dictionary<Labor, float>();
        static readonly List<Labor> _aEteindre = new List<Labor>();

        static Transform Racine()
        {
            if (_racine == null)
            {
                _racine = new GameObject("CsrMageVisuels");
                UnityEngine.Object.DontDestroyOnLoad(_racine);
            }
            return _racine.transform;
        }

        // lance l'affichage de n objets (3 au plus) ; renvoie l'attente en ms (geste + vol + décalage)
        static int Vol(Labor labor, GameObject modele, Vector3 a, Vector3 b, int n, bool versChantier)
        {
            float vitesse = Mathf.Max(0.5f, Plugin.MageVitesseVol.Value);
            float duree = Vector3.Distance(a, b) / vitesse;
            int k = Mathf.Clamp(n, 1, VolsAffiches);
            int ms = Mathf.RoundToInt((Geste + duree + 0.2f * (k - 1)) * 1000f);
            try
            {
                float now = Time.time;
                for (int i = 0; i < k; i++) Lancer(labor, modele, a, b, now + Geste + 0.2f * i, duree, versChantier);
                Allumer(labor, now + Geste + duree + 0.2f * (k - 1));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Mage] visuel du vol : " + e.Message); }
            return Mathf.Max(200, ms);
        }

        static void Lancer(Labor labor, GameObject modele, Vector3 a, Vector3 b, float debut, float duree, bool versChantier)
        {
            VolFx v = null;
            for (int i = 0; i < _vols.Length; i++)
            {
                if (_vols[i] == null) { _vols[i] = NouveauVol(i); v = _vols[i]; break; }
                if (!_vols[i].Actif) { v = _vols[i]; break; }
            }
            if (v == null) return;   // réserve pleine : pas de visuel
            MeshFilter mf = modele != null ? modele.GetComponentInChildren<MeshFilter>(true) : null;
            Renderer mr = mf != null ? mf.GetComponent<Renderer>() : null;
            v.Mf.sharedMesh = mf != null ? mf.sharedMesh : null;
            v.Mr.sharedMaterial = mr != null ? mr.sharedMaterial : ApparenceMagique.Cristal;
            float s = 1f;
            if (mf != null && mf.sharedMesh != null)
            {
                Vector3 t = Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.lossyScale);
                float m = Mathf.Max(t.x, Mathf.Max(t.y, t.z));
                s = m > 0.35f ? 0.35f / m : 1f;
                v.Go.transform.localScale = mf.transform.lossyScale * s;
                v.Go.transform.rotation = mf.transform.rotation;
            }
            v.A = a; v.B = b; v.Debut = debut; v.Duree = Mathf.Max(0.05f, duree); v.Mage = labor; v.VersChantier = versChantier; v.Phase = UnityEngine.Random.value * 6.28f;
            v.Go.transform.position = a;
            v.Go.SetActive(true);
            if (v.Halo != null) { v.Halo.transform.position = a; v.Halo.SetActive(true); }
            v.Actif = true;
            int nl = Mathf.Clamp(Plugin.MageLucioles.Value, 0, 8);
            for (int i = 0; i < 8; i++)
            {
                if (i < nl && v.L[i] == null)
                {
                    v.L[i] = PortailArche.NouvelleLuciole(Racine());
                    if (v.L[i] != null) v.F[i] = v.L[i].GetComponent<LucioleFx>();
                }
                if (v.L[i] == null) continue;
                if (i < nl)
                {
                    v.L[i].position = a + Orbite(v, i, nl, 0f);
                    PortailArche.Activer(v.L[i], v.F[i]);
                }
                else v.L[i].gameObject.SetActive(false);
            }
            v.NbL = nl;
        }

        static VolFx NouveauVol(int i)
        {
            var v = new VolFx();
            v.Go = new GameObject("CsrMageVol" + i);
            v.Go.transform.SetParent(Racine(), false);
            v.Mf = v.Go.AddComponent<MeshFilter>();
            v.Mr = v.Go.AddComponent<MeshRenderer>();
            v.Mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            v.Go.SetActive(false);
            v.Halo = NouveauHalo("CsrMageVolHalo" + i);
            return v;
        }

        // halo bleu autour d'une charge (sphère du jeu, sans collision, matière « voile » transparente) : créé une fois, recyclé
        static Mesh _sphere;
        static GameObject NouveauHalo(string nom)
        {
            try
            {
                Material voile = ApparenceMagique.Voile();
                if (voile == null) return null;
                if (_sphere == null)
                {
                    GameObject p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    _sphere = p.GetComponent<MeshFilter>().sharedMesh;
                    UnityEngine.Object.DestroyImmediate(p);
                }
                var g = new GameObject(nom);
                g.layer = 2;   // Ignore Raycast
                g.transform.SetParent(Racine(), false);
                g.AddComponent<MeshFilter>().sharedMesh = _sphere;
                MeshRenderer r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = voile;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                g.transform.localScale = new Vector3(HaloTaille, HaloTaille, HaloTaille);
                g.SetActive(false);
                return g;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Mage] halo : " + e.Message); return null; }
        }

        static Vector3 Orbite(VolFx v, int i, int n, float t)
        {
            float a = v.Phase + t * 5f + i * 6.2832f / Mathf.Max(1, n);
            return new Vector3(Mathf.Cos(a) * 0.35f, Mathf.Sin(a * 1.3f) * 0.15f, Mathf.Sin(a) * 0.35f);
        }

        static void Allumer(Labor labor, float fin)
        {
            _finSort[labor] = fin;
            if (!Plugin.MageLumiere.Value) return;
            Light l;
            if (!_lumieres.TryGetValue(labor, out l) || l == null)
            {
                var g = new GameObject("CsrMageLumiere");
                g.transform.SetParent(labor.transform, false);
                g.transform.localPosition = new Vector3(0f, 1.9f, 0.3f);
                l = g.AddComponent<Light>();
                l.type = LightType.Point; l.color = new Color(0.45f, 0.7f, 1f); l.range = 3f; l.intensity = 1.6f; l.shadows = LightShadows.None;
                _lumieres[labor] = l;
            }
            l.enabled = true;
        }

        static void Son(Labor labor)
        {
            if (!Plugin.MageSon.Value || labor == null) return;
            float now = Time.time, t;
            if (_dernierSon.TryGetValue(labor, out t) && now - t < 3f) return;
            _dernierSon[labor] = now;
            Jouer(Plugin.MageSonSort.Value, labor.gameObject);
        }

        // le son d'apparition est réservé au cristal et au portail
        static void Jouer(string evenement, GameObject ou)
        {
            if (!Plugin.MageSon.Value || ou == null || string.IsNullOrEmpty(evenement)) return;
            evenement = evenement.Trim();
            if (evenement.Length == 0 || evenement == "Bricktron_Spawn") return;
            try { Brix.Audio.SoundEngine.Play(evenement, ou); } catch { }
        }

        static void TickVols()
        {
            float now = Time.time;
            for (int i = 0; i < _vols.Length; i++)
            {
                VolFx v = _vols[i];
                if (v == null || !v.Actif) continue;
                if (v.Mage == null) { Eteindre(v); continue; }   // mage disparu : le visuel s'efface (la charge est dans son inventaire)
                float t = (now - v.Debut) / v.Duree;
                Vector3 p;
                if (t < 0f) p = v.A + Vector3.up * (0.25f * Mathf.Sin((now - v.Debut + Geste) * 6f) + 0.1f);
                else if (t >= 1f)
                {
                    // gerbe à l'impact sur le bloc, petit éclat quand la charge rejoint l'orbite du mage
                    Eclat(v.B, v.VersChantier ? 24 : 6);
                    // son de pose : seulement à l'arrivée au chantier (pas quand la charge rejoint le mage)
                    if (v.VersChantier && v.Mage != null) Jouer(Plugin.MageSonPose.Value, v.Mage.gameObject);
                    Eteindre(v);
                    continue;
                }
                else p = Vector3.Lerp(v.A, v.B, t) + Vector3.up * (Arc * 4f * t * (1f - t));
                v.Go.transform.position = p;
                v.Go.transform.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
                if (v.Halo != null) v.Halo.transform.position = p;
                for (int j = 0; j < v.NbL; j++) if (v.L[j] != null) v.L[j].position = p + Orbite(v, j, v.NbL, now - v.Debut);
            }
            // lumières : éteintes à la fin du sort
            if (_finSort.Count > 0)
            {
                _aEteindre.Clear();
                foreach (var kv in _finSort) if (kv.Key == null || now > kv.Value) _aEteindre.Add(kv.Key);
                for (int i = 0; i < _aEteindre.Count; i++)
                {
                    Labor l = _aEteindre[i];
                    _finSort.Remove(l);
                    Light li;
                    if (l != null && _lumieres.TryGetValue(l, out li) && li != null) li.enabled = false;
                }
            }
        }

        static void Eteindre(VolFx v)
        {
            v.Actif = false;
            v.Mage = null;
            if (v.Go != null) v.Go.SetActive(false);
            if (v.Halo != null) v.Halo.SetActive(false);
            for (int j = 0; j < 8; j++) if (v.L[j] != null) v.L[j].gameObject.SetActive(false);
        }

        // sort interrompu : les objets en vol de ce mage s'éteignent dans un petit éclat là où ils sont (inventaire intact)
        static void EteindreVolsDe(Labor labor)
        {
            try
            {
                for (int i = 0; i < _vols.Length; i++)
                {
                    VolFx v = _vols[i];
                    if (v == null || !v.Actif || !ReferenceEquals(v.Mage, labor)) continue;
                    if (v.Go != null && v.Go.activeSelf) Eclat(v.Go.transform.position, 5);
                    Eteindre(v);
                }
                _finSort.Remove(labor);
                Light li;
                if (labor != null && _lumieres.TryGetValue(labor, out li) && li != null) li.enabled = false;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Mage] extinction du vol : " + e.Message); }
        }

        static void Eclat(Vector3 p) { Eclat(p, 10); }

        static void Eclat(Vector3 p, int n)
        {
            if (_eclat == null) _eclat = ApparenceMagique.Eclat(Racine(), "CsrMageEclat", 0.5f, 1.2f, 0.08f);
            if (_eclat == null) return;
            _eclat.transform.position = p;
            _eclat.Emit(n);
        }

        // ---------------------------------------------------------------- charges en orbite (toutes les machines)
        // Retour en jeu du 18/12 (« la ressource au-dessus de la tête n'est pas jolie ») : jusqu'à 3 charges de l'inventaire
        // gravitent lentement autour du buste, en ondulant, chacune dans un halo bleu avec une luciole (traînée) ; une faible
        // lueur bleue suit le mage tant qu'il porte. Tout est créé une fois par place puis recyclé (aucune allocation par
        // image). Relevé de l'inventaire toutes les 0,25 s, mouvement à chaque image. Les charges en vol (hôte) sont
        // retirées du compte pour ne pas apparaître deux fois.
        const int Orbitales = 3;
        const float RayonOrbite = 0.6f, HauteurOrbite = 1.1f, HaloTaille = 0.42f, TailleCharge = 0.3f;
        sealed class Orbitale { public GameObject Go; public MeshFilter Mf; public MeshRenderer Mr; public Mesh Mesh; public GameObject Halo; public Transform L; public LucioleFx F; public bool Visible; }
        sealed class Flotte { public Labor Mage; public float Phase; public int Nb; public Light Lueur; public readonly Orbitale[] O = new Orbitale[Orbitales]; }
        static readonly List<Flotte> _flottes = new List<Flotte>();
        static readonly List<Labor> _mages = new List<Labor>();
        static readonly GameObject[] _premiers = new GameObject[Orbitales];
        static float _prochainRecensement, _prochainCharge;
        static bool _visuelsEteints;

        static void Recenser()
        {
            _mages.Clear();
            if (!Actif) return;
            Labor[] tous = UnityEngine.Object.FindObjectsOfType<Labor>();
            for (int i = 0; i < tous.Length; i++)
            {
                Labor l = tous[i];
                if (l == null || l.toolbag == null) continue;
                try { if (EstMage(l.toolbag)) _mages.Add(l); } catch { }
            }
        }

        static Flotte FlottePour(Labor l)
        {
            for (int i = 0; i < _flottes.Count; i++) if (_flottes[i].Mage == l) return _flottes[i];
            for (int i = 0; i < _flottes.Count; i++) if (_flottes[i].Mage == null) { _flottes[i].Mage = l; return _flottes[i]; }
            var f = new Flotte { Mage = l, Phase = UnityEngine.Random.value * 6.28f };
            _flottes.Add(f);
            return f;
        }

        static Orbitale NouvelleOrbitale(int k)
        {
            var o = new Orbitale();
            o.Go = new GameObject("CsrMageCharge" + k);
            o.Go.transform.SetParent(Racine(), false);
            o.Mf = o.Go.AddComponent<MeshFilter>();
            o.Mr = o.Go.AddComponent<MeshRenderer>();
            o.Mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            o.Go.SetActive(false);
            o.Halo = NouveauHalo("CsrMageChargeHalo" + k);
            return o;
        }

        static void CacherOrbitale(Orbitale o)
        {
            if (o == null || !o.Visible) return;
            o.Visible = false;
            if (o.Go != null) o.Go.SetActive(false);
            if (o.Halo != null) o.Halo.SetActive(false);
            if (o.L != null) o.L.gameObject.SetActive(false);
        }

        static void CacherFlotte(Flotte f)
        {
            for (int i = 0; i < Orbitales; i++) CacherOrbitale(f.O[i]);
            f.Nb = 0;
            if (f.Lueur != null) f.Lueur.enabled = false;
        }

        static void MontrerOrbitale(Flotte f, int i, GameObject modele)
        {
            Orbitale o = f.O[i];
            if (o == null) { o = NouvelleOrbitale(_flottes.IndexOf(f) * Orbitales + i); f.O[i] = o; }
            MeshFilter mf = modele.GetComponentInChildren<MeshFilter>(true);
            if (mf == null || mf.sharedMesh == null) { CacherOrbitale(o); return; }
            if (o.Mesh != mf.sharedMesh)
            {
                o.Mesh = mf.sharedMesh;
                o.Mf.sharedMesh = mf.sharedMesh;
                Renderer mr = mf.GetComponent<Renderer>();
                o.Mr.sharedMaterial = mr != null ? mr.sharedMaterial : null;
                Vector3 t = Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.lossyScale);
                float m = Mathf.Max(t.x, Mathf.Max(t.y, t.z));
                o.Go.transform.localScale = mf.transform.lossyScale * (m > TailleCharge ? TailleCharge / m : 1f);
            }
            // lucioles réglées à 0 pendant que la charge tourne déjà : éteintes tout de suite (relecture finale)
            if (o.L != null && Plugin.MageLucioles.Value <= 0 && o.L.gameObject.activeSelf) o.L.gameObject.SetActive(false);
            if (o.Visible) return;
            o.Visible = true;
            Vector3 p = PosOrbite(f, i, Mathf.Max(1, f.Nb), Time.time);
            o.Go.transform.position = p;
            o.Go.SetActive(true);
            if (o.Halo != null) { o.Halo.transform.position = p; o.Halo.SetActive(true); }
            if (Plugin.MageLucioles.Value > 0)
            {
                if (o.L == null)
                {
                    o.L = PortailArche.NouvelleLuciole(Racine());
                    if (o.L != null) o.F = o.L.GetComponent<LucioleFx>();
                }
                if (o.L != null) { o.L.position = p; PortailArche.Activer(o.L, o.F); }
            }
            else if (o.L != null) o.L.gameObject.SetActive(false);
        }

        static Vector3 PosOrbite(Flotte f, int i, int nb, float now)
        {
            float a = now * 0.9f + f.Phase + i * 6.2832f / nb;
            return f.Mage.transform.position + new Vector3(Mathf.Cos(a) * RayonOrbite,
                HauteurOrbite + 0.12f * Mathf.Sin(now * 1.7f + i * 2.1f + f.Phase), Mathf.Sin(a) * RayonOrbite);
        }

        // vols en cours de ce mage (hôte) : la charge est encore dans l'inventaire, elle ne doit pas tourner en même temps
        static int VolsActifs(Labor l)
        {
            int n = 0;
            for (int i = 0; i < _vols.Length; i++) if (_vols[i] != null && _vols[i].Actif && ReferenceEquals(_vols[i].Mage, l)) n++;
            return n;
        }

        static void MajCharges()
        {
            bool orbite = Plugin.MageOrbite.Value;
            // flottes des mages disparus, qui ne le sont plus, ou orbite désactivée
            for (int i = 0; i < _flottes.Count; i++)
            {
                Flotte f = _flottes[i];
                // f.Mage == null est aussi vrai pour un Labor détruit (null de Unity) : les charges ne restent pas affichées
                if (!orbite || f.Mage == null || !_mages.Contains(f.Mage)) { f.Mage = null; CacherFlotte(f); }
            }
            if (!orbite) return;
            bool hote = NetworkServer.active;
            for (int i = 0; i < _mages.Count; i++)
            {
                Labor l = _mages[i];
                if (l == null) continue;
                int total = 0;
                Recepteur r = l.recepteur;
                if (r != null)
                    foreach (IDescriptor d in r.StoredItems)
                    {
                        if (d == null || d.GameObject == null) continue;
                        if (total < Orbitales) _premiers[total] = d.GameObject;
                        total++;
                    }
                int nb = Mathf.Clamp(total - (hote ? VolsActifs(l) : 0), 0, Orbitales);
                Flotte f = FlottePour(l);
                f.Nb = nb;
                for (int k = 0; k < Orbitales; k++)
                {
                    if (k < nb) MontrerOrbitale(f, k, _premiers[Mathf.Min(k, total - 1)]);
                    else CacherOrbitale(f.O[k]);
                }
                for (int k = 0; k < Orbitales; k++) _premiers[k] = null;
                // faible lueur bleue tant qu'il porte (réglage Lumiere)
                if (nb > 0 && Plugin.MageLumiere.Value)
                {
                    if (f.Lueur == null)
                    {
                        var g = new GameObject("CsrMageLueur");
                        g.transform.SetParent(Racine(), false);
                        f.Lueur = g.AddComponent<Light>();
                        f.Lueur.type = LightType.Point; f.Lueur.color = new Color(0.4f, 0.65f, 1f); f.Lueur.range = 2.5f;
                        f.Lueur.intensity = 0.7f; f.Lueur.shadows = LightShadows.None;
                    }
                    f.Lueur.enabled = true;
                }
                else if (f.Lueur != null) f.Lueur.enabled = false;
            }
        }

        static void TickCharges()
        {
            if (_flottes.Count == 0) return;
            float now = Time.time, dt = Time.deltaTime;
            for (int i = 0; i < _flottes.Count; i++)
            {
                Flotte f = _flottes[i];
                if (f.Nb == 0) continue;
                if (f.Mage == null) { f.Mage = null; CacherFlotte(f); continue; }   // mage détruit entre deux relevés
                for (int k = 0; k < f.Nb; k++)
                {
                    Orbitale o = f.O[k];
                    if (o == null || !o.Visible) continue;
                    Vector3 p = PosOrbite(f, k, f.Nb, now);
                    o.Go.transform.position = p;
                    o.Go.transform.Rotate(0f, 50f * dt, 0f, Space.World);
                    if (o.Halo != null)
                    {
                        o.Halo.transform.position = p;
                        float s = HaloTaille + 0.05f * Mathf.Sin(now * 3f + k * 1.7f);
                        o.Halo.transform.localScale = new Vector3(s, s, s);
                    }
                    if (o.L != null)
                    {
                        float b = now * 2.6f + k * 2.1f;
                        o.L.position = p + new Vector3(Mathf.Cos(b) * 0.2f, 0.1f * Mathf.Sin(now * 4f + k), Mathf.Sin(b) * 0.2f);
                    }
                }
                if (f.Lueur != null && f.Lueur.enabled)
                {
                    f.Lueur.transform.position = f.Mage.transform.position + Vector3.up * HauteurOrbite;
                    f.Lueur.intensity = 0.6f + 0.15f * Mathf.Sin(now * 2.3f + f.Phase);
                }
            }
        }

        // ================================================================ Tick
        static float _prochainBilan;

        static bool _tickErreur;

        internal static void Tick()
        {
            try { TickInterne(); }
            catch (Exception e)
            {
                if (_tickErreur) return;
                _tickErreur = true;
                Plugin.Log.LogError("[Mage] Tick : " + e + " (erreur suivante non journalisée)");
            }
        }

        // changement de scène (retour au menu, autre partie) : vols, charges et lumières éteints, caches vidés
        internal static void SceneChargee(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            try
            {
                EteindreVisuels();
                _mages.Clear(); _etats.Clear(); _mains.Clear(); _positions.Clear(); _portees.Clear(); _enVol.Clear();
                _chantiersLaisses.Clear(); _refusJournalises.Clear(); _minRaisons.Clear(); _ateliersAuTravail.Clear();
                _lumieres.Clear(); _finSort.Clear(); _dernierSon.Clear();
                _prochainRecensement = 0f;
                _stationKit = null; _dernierDiagKit = null; _ratteliersSignales.Clear(); _refusRatelier.Clear(); _ordresJoueur.Clear(); _aRenvoyer.Clear(); _ratelierPlein.Clear(); _raisonPlein.Clear(); _rateliersRenvoi = null; _recetteSuivie = -1; _pieceDansAutel = null;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Mage] changement de scène : " + e.Message); }
        }

        static void EteindreVisuels()
        {
            for (int i = 0; i < _vols.Length; i++) if (_vols[i] != null && _vols[i].Actif) Eteindre(_vols[i]);
            for (int i = 0; i < _flottes.Count; i++) { _flottes[i].Mage = null; CacherFlotte(_flottes[i]); }
            foreach (var kv in _lumieres) if (kv.Value != null) kv.Value.enabled = false;
        }

        static void TickInterne()
        {
            float rt = Time.realtimeSinceStartup;
            if (_kitFait && rt >= _prochainVerifKit) { _prochainVerifKit = rt + 5f; VerifierKit(); }
            if (!_kitFait && !_kitEchec && rt >= _prochainKit)
            {
                _prochainKit = rt + 1f;
                EnsureKit();
                MapLua();
            }
            else if (_kitFait && !_luaFait && !_kitEchec && rt >= _prochainKit) { _prochainKit = rt + 1f; MapLua(); }
            DiagKit(rt);
            if (_aRenvoyer.Count > 0) TraiterRenvois();

            if (rt >= _purge)
            {
                _purge = rt + 60f;
                if (_etats.Count > 400) _etats.Clear();
                if (_mains.Count > 400) _mains.Clear();
                if (_positions.Count > 200) _positions.Clear();
                if (_dernierSon.Count > 100) _dernierSon.Clear();
                if (_portees.Count > 400) _portees.Clear();
                if (_chantiersLaisses.Count > 2000) _chantiersLaisses.Clear();
                if (_refusJournalises.Count > 2000) _refusJournalises.Clear();
                // clés détruites (Bricktron mort, partie quittée sans changement de scène)
                _aEteindre.Clear();
                foreach (var kv in _lumieres) if (kv.Key == null || kv.Value == null) _aEteindre.Add(kv.Key);
                for (int i = 0; i < _aEteindre.Count; i++) _lumieres.Remove(_aEteindre[i]);
                _aEteindre.Clear();
                foreach (var kv in _enVol) if (kv.Key == null) _aEteindre.Add(kv.Key);
                for (int i = 0; i < _aEteindre.Count; i++) _enVol.Remove(_aEteindre[i]);
                _aEteindre.Clear();
            }

            // recensement toutes les 2 s une fois qu'une baguette a été vue, sinon toutes les 10 s (filet : invité, partie chargée)
            if (rt >= _prochainRecensement) { _prochainRecensement = rt + (_baguetteVue ? 2f : 10f); try { Recenser(); } catch (Exception e) { Plugin.Log.LogWarning("[Mage] recensement : " + e.Message); } }
            if (rt >= _prochainCharge) { _prochainCharge = rt + 0.25f; try { MajCharges(); } catch (Exception e) { Plugin.Log.LogWarning("[Mage] charge : " + e.Message); _prochainCharge = rt + 10f; } }
            TickCharges();
            if (NetworkServer.active)
            {
                if (_enVol.Count > 0 && rt >= _prochainVerifVols) { _prochainVerifVols = rt + 0.2f; VerifierVols(); }
                if (rt >= _prochaineMinute) { _prochaineMinute = rt + 60f; JournalMinute(); }
                TickVols();
                _visuelsEteints = false;
            }
            else if (!_visuelsEteints)
            {
                // plus hôte (partie quittée) : les vols en cours ne restent pas figés
                _visuelsEteints = true;
                for (int i = 0; i < _vols.Length; i++) if (_vols[i] != null && _vols[i].Actif) Eteindre(_vols[i]);
            }

            if (rt >= _prochainBilan)
            {
                _prochainBilan = rt + 300f;
                if (_mages.Count > 0 || _poses + _amenes + _aPied + _laisses + _interrompus + _approches + _posesPied > 0)
                    Plugin.Log.LogInfo("[Mage] bilan : " + _mages.Count + " mage(s), " + _poses + " objet(s) posé(s) à distance, " +
                                       _amenes + " amené(s) jusqu'au mage, " + _approches + " approche(s) jusqu'à portée, " + _aPied +
                                       " ramassage(s) à pied, " + _posesPied + " pose(s) au pied du bloc, " + _laisses +
                                       " chantier(s) laissé(s), " + _interrompus + " sort(s) interrompu(s).");
            }
        }
    }

    internal static class MageBuildGoalExt
    {
        // Nœud de travail du jeu (le préfixe est contourné : appel du code d'origine par Harmony)
        internal static Node GetWorkNodeOriginal(this BuildGoal g, Labor labor)
        {
            if (labor.recepteur.FirstThatFitsIn(g.recepteur) != null)
                return Node.Do(_go, g, labor);
            return (StaticNode)Node.Sequence.Do(_pick, g, labor).Do(_go, g, labor);
        }
        static readonly Func<BuildGoal, Labor, Node> _go = (BuildGoal g, Labor l) => StoreNode.GoStoreIn(l, g);
        static readonly Func<BuildGoal, Labor, Node> _pick = (BuildGoal g, Labor l) => PickUpNode.FindAndPickUp(l, g.recepteur, 20);
    }
}

// Sources de points de la garde-robe (barème en F1, Points.Gagner applique les plafonds) :
//  - blocs : postfix de Blueprint.MorphToObject (le plan devient un bloc ou un objet posé ; appelé par l'hôte seul,
//    depuis OnReceivedNewItem quand NetworkServer.active), plan de la faction du joueur local, pas une démolition
//    (IsAnti) ; un même emplacement (position arrondie au demi-bloc) ne rapporte qu'une fois par jour de jeu ;
//  - ressources : postfix de CompoundRecepteur.AddRessource (signal OnResourceAdded d'un stock), seulement pour le stock
//    commun de la faction du joueur local (Faction.Storage.storage) ; un même objet ne compte qu'une fois par jour
//    (passage d'un stock à l'autre) ; RessourcesParPoint unités = 1 point ;
//  - vagues : fonction Lua CsrGarderobeVague() publiée par un postfix de Project.RegisterClass et appelée par la
//    superposition de Gamemodes/invasion/invasion.lua dans _OnRemoveRaid (raid détruit = vague repoussée) ;
//  - jours : passage de la nuit au jour (Journee.IsDayTime), s'il reste au moins un Bricktron à soi.
// Rien n'est compté : plugin désactivé, pas de niveau prêt, pendant les 20 premières secondes d'un niveau (chargement),
// en pause, dans l'éditeur de cartes, le tutoriel, l'île des crédits, et en bac à sable sauf PointsBacASable.
using System;
using System.Collections.Generic;
using Brix.Engine;
using Brix.Game;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Game.Storage;
using Brix.Lua;
using CastleStoryRework.Commun;
using HarmonyLib;
using MoonSharp.Interpreter;
using UnityEngine;

namespace CastleStoryRework.Garderobe
{
    internal static class Sources
    {
        const float DelaiDebutNiveau = 20f;
        const int MaxObjetsRetenus = 50000;

        static Journee _journee;
        static float _pretDepuis;
        static bool _modeInterdit, _bacASable, _actif, _jourLu, _jourPrecedent;
        static int _unitesRessources;                                // unités pas encore converties en point
        static readonly HashSet<int> _objetsComptes = new HashSet<int>();
        static bool _avertiBloc, _avertiRessource, _avertiVague;
        static int _construction;                                    // > 0 pendant Blueprint.OnReceivedNewItem (vraie construction)
        const float DelaiVague = 2f;                                 // une vague n'est payée que si le niveau tient encore 2 s
        static int _vaguesEnAttente, _niveauVague;
        static float _payerVagueA;

        /// <summary>Niveau prêt (signal LevelReady reçu, cycle jour/nuit présent).</summary>
        internal static bool NiveauPret { get { return _journee != null; } }

        /// <summary>Augmente à chaque nouveau niveau prêt (changement de partie sans retour au menu compris).</summary>
        internal static int NumeroNiveau;

        /// <summary>Secondes écoulées depuis que le niveau est prêt (0 sans niveau).</summary>
        internal static float DepuisNiveau { get { return _journee == null ? 0f : Time.realtimeSinceStartup - _pretDepuis; } }

        /// <summary>Niveau où la garde-robe a un sens (pas l'éditeur, le tutoriel, l'île des crédits).</summary>
        internal static bool ModeAutorise { get { return _journee != null && !_modeInterdit; } }

        internal static void Init(Harmony h)
        {
            try
            {
                // seule une pose venue d'une vraie construction (plan rempli par les Bricktrons) rapporte un point ;
                // la pose instantanée (UNetBlueprint, instant = vrai) appelle MorphToObject hors de cette méthode
                h.Patch(AccessTools.Method(typeof(Blueprint), "OnReceivedNewItem"),
                    prefix: new HarmonyMethod(typeof(Sources).GetMethod("OnReceivedNewItemPrefix")),
                    finalizer: new HarmonyMethod(typeof(Sources).GetMethod("OnReceivedNewItemFinalizer")));
                Plugin.Log.LogInfo("Patch OK : Garderobe.Sources (Blueprint.OnReceivedNewItem : distinguer construction et pose instantanée)");
            }
            catch (Exception e) { Plugin.Log.LogError("Garderobe.Sources : patch Blueprint.OnReceivedNewItem échoué (pas de points de blocs) : " + e.Message); }
            try
            {
                h.Patch(AccessTools.Method(typeof(Blueprint), "MorphToObject"),
                    postfix: new HarmonyMethod(typeof(Sources).GetMethod("MorphToObjectPostfix")));
                Plugin.Log.LogInfo("Patch OK : Garderobe.Sources (Blueprint.MorphToObject : points des blocs posés)");
            }
            catch (Exception e) { Plugin.Log.LogError("Garderobe.Sources : patch Blueprint.MorphToObject échoué (pas de points de blocs) : " + e.Message); }
            try
            {
                h.Patch(AccessTools.Method(typeof(CompoundRecepteur), "AddRessource"),
                    postfix: new HarmonyMethod(typeof(Sources).GetMethod("AddRessourcePostfix")));
                Plugin.Log.LogInfo("Patch OK : Garderobe.Sources (CompoundRecepteur.AddRessource : points des ressources déposées)");
            }
            catch (Exception e) { Plugin.Log.LogError("Garderobe.Sources : patch CompoundRecepteur.AddRessource échoué (pas de points de ressources) : " + e.Message); }
            try
            {
                h.Patch(AccessTools.Method(typeof(Project), "RegisterClass", new[] { typeof(Script) }),
                    postfix: new HarmonyMethod(typeof(Sources).GetMethod("RegisterClassPostfix")));
                Plugin.Log.LogInfo("Patch OK : Garderobe.Sources (Project.RegisterClass : CsrGarderobeVague, points des vagues)");
            }
            catch (Exception e) { Plugin.Log.LogError("Garderobe.Sources : patch Project.RegisterClass échoué (pas de points de vagues) : " + e.Message); }
        }

        static Faction FactionLocale()
        {
            User u = User.LocalUser;
            return u == null ? null : u.faction;
        }

        // ------------------------------------------------------------------ blocs
        public static void OnReceivedNewItemPrefix() { _construction++; }

        public static Exception OnReceivedNewItemFinalizer(Exception __exception)
        {
            if (_construction > 0) _construction--;
            return __exception;
        }

        public static void MorphToObjectPostfix(Blueprint __instance, GameObject __result)
        {
            if (!_actif || _construction <= 0 || __result == null || __instance == null) return;
            try
            {
                if (__instance.IsAnti) return;
                Faction f = __instance.faction;
                if (f == null || f != FactionLocale()) return;
                int n = Plugin.PointsParBloc.Value;
                if (n <= 0) return;
                Vector3 p = __result.transform.position;
                long cle = ((long)(Mathf.RoundToInt(p.x * 2f) & 0x1FFFFF) << 42) | ((long)(Mathf.RoundToInt(p.y * 2f) & 0x1FFFFF) << 21)
                           | (long)(Mathf.RoundToInt(p.z * 2f) & 0x1FFFFF);
                if (!Points.BlocNouveau(cle)) return;
                Points.Gagner(Points.Blocs, n);
            }
            catch (Exception e)
            {
                if (_avertiBloc) return;
                _avertiBloc = true;
                Plugin.Log.LogWarning("[Garde-robe] point de bloc : " + e.Message);
            }
        }

        // ------------------------------------------------------------------ ressources
        static readonly System.Reflection.FieldInfo _champStock = AccessTools.Field(typeof(FactionStorage), "storage");
        static FactionStorage _stockFaction;
        static CompoundRecepteur _stockCompose;

        public static void AddRessourcePostfix(CompoundRecepteur __instance, Brix.Game.Semantique.IDescriptor __0)
        {
            if (!_actif || __instance == null || __0 == null) return;
            // comme pour les blocs : compté chez l'hôte ou en solo seulement (le dépôt est décidé par le serveur)
            if (!UnityEngine.Networking.NetworkServer.active) return;
            try
            {
                int parPoint = Plugin.RessourcesParPoint.Value;
                if (parPoint <= 0) return;
                Faction f = FactionLocale();
                if (f == null || f.Storage == null) return;
                // FactionStorage.storage est privé : relu par réflexion seulement quand la faction change
                if (!ReferenceEquals(f.Storage, _stockFaction))
                {
                    _stockFaction = f.Storage;
                    _stockCompose = _champStock == null ? null : _champStock.GetValue(f.Storage) as CompoundRecepteur;
                }
                if (!ReferenceEquals(_stockCompose, __instance)) return;
                GameObject go = __0.GameObject;
                if (go != null)
                {
                    if (_objetsComptes.Count >= MaxObjetsRetenus) _objetsComptes.Clear();
                    if (!_objetsComptes.Add(go.GetInstanceID())) return;
                }
                _unitesRessources++;
                if (_unitesRessources < parPoint) return;
                _unitesRessources = 0;
                Points.Gagner(Points.Ressources, 1);
            }
            catch (Exception e)
            {
                if (_avertiRessource) return;
                _avertiRessource = true;
                Plugin.Log.LogWarning("[Garde-robe] point de ressource : " + e.Message);
            }
        }

        // ------------------------------------------------------------------ vagues (Lua)
        public static void RegisterClassPostfix(Script script)
        {
            try
            {
                script.Globals.Set("CsrGarderobeVague", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try { Vague(); }
                    catch (Exception e)
                    {
                        if (!_avertiVague) { _avertiVague = true; Plugin.Log.LogWarning("[Garde-robe] point de vague : " + e.Message); }
                    }
                    return DynValue.Nil;
                }));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] CsrGarderobeVague non publiée : " + e.Message); }

            // fenêtre de la garde-robe : bouton de la roue dentée du HUD (GameMenu.lua)
            try
            {
                script.Globals.Set("CsrGarderobeOuvrir", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try { GarderobeFenetre.Basculer(GarderobeFenetre.OrigineRoue); }
                    catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] ouverture de la fenêtre : " + e.Message); }
                    return DynValue.Nil;
                }));
                script.Globals.Set("CsrGarderobeBoutons", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                    GarderobeFenetre.BoutonsVisibles() ? DynValue.True : DynValue.False));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] fonctions de la fenêtre non publiées : " + e.Message); }
        }

        // _OnRemoveRaid part aussi quand le niveau se décharge (raids détruits avec la carte) : la vague est mise en
        // attente et payée 2 s plus tard seulement si le même niveau est toujours prêt
        static void Vague()
        {
            if (!_actif || Journee.instance == null || !ReferenceEquals(Journee.instance, _journee)) return;
            if (_vaguesEnAttente == 0) _payerVagueA = Time.realtimeSinceStartup + DelaiVague;
            _vaguesEnAttente++;
            _niveauVague = NumeroNiveau;
        }

        static void PayerVagues()
        {
            if (_vaguesEnAttente == 0 || Time.realtimeSinceStartup < _payerVagueA) return;
            int nb = _vaguesEnAttente;
            _vaguesEnAttente = 0;
            if (_journee == null || _niveauVague != NumeroNiveau || !_actif) return;
            int n = Plugin.PointsParVague.Value;
            if (n > 0) Points.Gagner(Points.Vague, n * nb);
        }

        // ------------------------------------------------------------------ niveau, pause, aube
        internal static void Tick()
        {
            Journee j = Journee.instance;
            bool pret = j != null && GameSignals.Received(GameSignals.LevelReady);
            if (pret && !ReferenceEquals(j, _journee))
            {
                _journee = j;
                NumeroNiveau++;
                _pretDepuis = Time.realtimeSinceStartup;
                _jourLu = false;
                _unitesRessources = 0;
                _objetsComptes.Clear();
                Points.NouveauJour();
                LireMode();
            }
            else if (!pret && _journee != null)
            {
                _journee = null;
                _vaguesEnAttente = 0;
                Points.EcrireSiChange();
            }

            bool actif = false;
            if (_journee != null && Plugin.Activer.Value && !_modeInterdit && (!_bacASable || Plugin.PointsBacASable.Value)
                && Time.realtimeSinceStartup - _pretDepuis >= DelaiDebutNiveau && Time.timeScale > 0f)
            {
                bool pause = false, editeur = false;
                try { pause = _journee.IsPaused; editeur = Journee.PausedByWorldEditor; } catch { }
                actif = !pause && !editeur;
            }
            _actif = actif;
            if (_journee == null) return;
            PayerVagues();

            // aube : la nuit devient le jour
            bool jour;
            try { jour = _journee.IsDayTime; } catch { return; }
            if (!_jourLu) { _jourLu = true; _jourPrecedent = jour; return; }
            if (jour == _jourPrecedent) return;
            _jourPrecedent = jour;
            if (!jour) return;
            Points.NouveauJour();
            _objetsComptes.Clear();
            if (!_actif || Apparence.NombreBricktrons == 0) return;
            int n = Plugin.PointsParJour.Value;
            if (n > 0) Points.Gagner(Points.Jour, n);
        }

        static void LireMode()
        {
            string id = "";
            try
            {
                var gm = GameParam.Gamemode;
                if (gm != null)
                {
                    // nom court du mode, sinon nom de son dernier dossier : jamais le chemin complet (un dossier
                    // parent nommé « sandbox » ou « nothing » fausserait le test)
                    string nom = gm.shortCodename;
                    if (string.IsNullOrEmpty(nom) && !string.IsNullOrEmpty(gm.path))
                        nom = System.IO.Path.GetFileName(gm.path.TrimEnd('/', '\\'));
                    id = (nom ?? "").ToLowerInvariant();
                }
            }
            catch { }
            _modeInterdit = id.Contains("world_editor") || id.Contains("worldeditor") || id.Contains("tutorial")
                || id.Contains("creditisland") || id.Contains("nothing");
            _bacASable = id.Contains("sandbox");
            Plugin.Log.LogInfo("[Garde-robe] niveau prêt (mode « " + id + " ») : " +
                (_modeInterdit ? "pas de garde-robe dans ce mode."
                 : (_bacASable && !Plugin.PointsBacASable.Value ? "bac à sable, pas de points (PointsBacASable)." : "points comptés après 20 s.")));
        }
    }
}

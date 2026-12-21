// Sources de points de la garde-robe (barème en F1, Points.Gagner applique les plafonds) :
//  - blocs : postfix de Blueprint.MorphToObject (le plan devient un bloc ou un objet posé ; appelé par l'hôte seul,
//    depuis OnReceivedNewItem quand NetworkServer.active), plan de la faction du joueur local, pas une démolition
//    (IsAnti) ; un même emplacement (position arrondie au demi-bloc) ne rapporte qu'une fois par jour de jeu ;
//  - ressources : postfix de CompoundRecepteur.AddRessource (signal OnResourceAdded d'un stock), seulement pour le stock
//    commun de la faction du joueur local (Faction.Storage.storage) ; un même objet ne compte qu'une fois par jour
//    (passage d'un stock à l'autre) ; RessourcesParPoint unités = 1 point ;
//  - vagues (Invasion) : fonction Lua CsrGarderobeVague(n) publiée par un postfix de Project.RegisterClass et appelée par
//    la superposition de Gamemodes/invasion/invasion.lua dans _OnRemoveRaid (raid détruit = vague repoussée, n = numéro) ;
//  - jours : passage de la nuit au jour (Journee.IsDayTime), s'il reste au moins un Bricktron à soi ;
//  - cristaux et victoire (Conquête) : CsrGarderobeCristal(x, y, z[, depart]) et CsrGarderobeVictoire(), appelées par la
//    superposition de Gamemodes/conquest/clientside.lua (vue par chaque client : un invité gagne aussi ses points) ;
//    première prise de chaque cristal dans la partie (liste gardée dans le fichier compagnon, Compagnon.cs), cristaux
//    déjà à soi au niveau prêt (départ, ou chargement) notés sans paiement, victoire une fois par partie et seulement
//    s'il y avait au moins un foyer adverse au niveau prêt (CsrGarderobeEnnemis(n), décision du 20/12/2026).
//    Limite : un invité ne relit pas le fichier compagnon de l'hôte ; un cristal perdu puis repris après un
//    rechargement, ou une victoire déjà payée avant la sauvegarde, peuvent lui être payés de nouveau.
// Multijoueur : blocs, ressources et vagues ne se voient que chez l'hôte, qui les observe aussi pour la faction de chaque
// invité (_observe, sans dépendre de ses propres réglages) et les lui envoie (GarderobeNet) ; l'invité les crédite avec son
// barème (GainsDeLHote). Le stock commun (FactionStorage) ne contient que les palettes du joueur LOCAL, quelle que soit la
// faction : les dépôts d'un invité se lisent sur Recepteur.SetResourceAdded des palettes de sa faction.
// Type de points de la partie (Points.TypeCourant, refonte du 20/12/2026) : invasion → Invasion, conquest → Conquête,
// partie Rival (mode « rival » ou sv_Settings.csrRival, signalé par CsrGarderobeRival) → Rival, autres modes (bac à
// sable, Grab the Gems…) → réglage PointsAutresModes (Aucun par défaut).
// Rien n'est compté : plugin désactivé, pas de niveau prêt, pendant les 20 premières secondes d'un niveau (chargement),
// en pause, dans l'éditeur de cartes, le tutoriel, l'île des crédits, et dans un mode sans type de points.
using System;
using System.Collections.Generic;
using Brix.Engine;
using Brix.Game;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Game.Semantique;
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
        static bool _modeInterdit, _actif, _jourLu, _jourPrecedent;
        static bool _observe;                                        // partie en cours comptable, réglages du joueur mis à part
        static readonly HashSet<long> _objetsInvites = new HashSet<long>();   // hôte : (faction, objet) déjà envoyés du jour
        static int _unitesRessources;                                // unités pas encore converties en point
        static readonly HashSet<int> _objetsComptes = new HashSet<int>();
        static bool _avertiBloc, _avertiRessource, _avertiVague;
        static int _construction;                                    // > 0 pendant Blueprint.OnReceivedNewItem (vraie construction)
        const float DelaiVague = 2f;                                 // une vague n'est payée que si le niveau tient encore 2 s
        static int _vaguesEnAttente, _niveauVague, _derniereVague;
        static float _payerVagueA;

        // cristaux déjà payés (ou de départ) et victoire de la partie en cours, liés à l'instance de Journee du niveau
        static readonly HashSet<long> _cristaux = new HashSet<long>();
        static bool _victoire, _avertiCristal;
        static Journee _journeeCristaux;
        // valeurs lues dans le fichier compagnon au chargement d'une sauvegarde (avant que le niveau soit prêt) :
        // fusionnées dans la partie dont l'instance de Journee n'est pas celle d'un niveau déjà prêt au moment de la lecture
        static readonly List<long> _cristauxLus = new List<long>();
        static bool _victoireLue, _lusEnAttente;
        static Journee _journeeInterdite;
        static Journee _rivalJournee;                                // partie signalée Rival par CsrGarderobeRival
        static int _ennemisDebut = -1;                               // foyers adverses au niveau prêt (CsrGarderobeEnnemis) ; -1 = inconnu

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
                h.Patch(AccessTools.Method(typeof(Recepteur), "SetResourceAdded"),
                    postfix: new HarmonyMethod(typeof(Sources).GetMethod("SetResourceAddedPostfix")));
                Plugin.Log.LogInfo("Patch OK : Garderobe.Sources (Recepteur.SetResourceAdded : ressources déposées par les invités)");
            }
            catch (Exception e) { Plugin.Log.LogError("Garderobe.Sources : patch Recepteur.SetResourceAdded échoué (pas de points de ressources pour les invités) : " + e.Message); }
            try
            {
                h.Patch(AccessTools.Method(typeof(Project), "RegisterClass", new[] { typeof(Script) }),
                    postfix: new HarmonyMethod(typeof(Sources).GetMethod("RegisterClassPostfix")));
                Plugin.Log.LogInfo("Patch OK : Garderobe.Sources (Project.RegisterClass : CsrGarderobeVague, CsrGarderobeCristal, CsrGarderobeVictoire, CsrGarderobeEnnemis, CsrGarderobeRival)");
            }
            catch (Exception e) { Plugin.Log.LogError("Garderobe.Sources : patch Project.RegisterClass échoué (pas de points de vagues) : " + e.Message); }
        }

        static long Cle(float x, float y, float z)
        {
            return ((long)(Mathf.RoundToInt(x * 2f) & 0x1FFFFF) << 42) | ((long)(Mathf.RoundToInt(y * 2f) & 0x1FFFFF) << 21)
                   | (long)(Mathf.RoundToInt(z * 2f) & 0x1FFFFF);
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
            if (!_observe || _construction <= 0 || __result == null || __instance == null) return;
            try
            {
                if (__instance.IsAnti) return;
                Faction f = __instance.faction;
                if (f == null) return;
                Vector3 p = __result.transform.position;
                long cle = Cle(p.x, p.y, p.z);
                if (UnityEngine.Networking.NetworkServer.active && GarderobeNet.AInvites) GarderobeNet.Bloc(f, cle);
                if (_actif && f == FactionLocale()) CrediterBloc(cle);
            }
            catch (Exception e)
            {
                if (_avertiBloc) return;
                _avertiBloc = true;
                Plugin.Log.LogWarning("[Garde-robe] point de bloc : " + e.Message);
            }
        }

        static void CrediterBloc(long cle)
        {
            int n = Plugin.PointsParBloc.Value;
            if (n <= 0 || !Points.BlocNouveau(cle)) return;
            Points.Gagner(Points.Blocs, n);
        }

        // ------------------------------------------------------------------ ressources
        static readonly System.Reflection.FieldInfo _champStock = AccessTools.Field(typeof(FactionStorage), "storage");
        static FactionStorage _stockFaction;
        static CompoundRecepteur _stockCompose;

        public static void AddRessourcePostfix(CompoundRecepteur __instance, IDescriptor __0)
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
                CrediterRessources(1);
            }
            catch (Exception e)
            {
                if (_avertiRessource) return;
                _avertiRessource = true;
                Plugin.Log.LogWarning("[Garde-robe] point de ressource : " + e.Message);
            }
        }

        static void CrediterRessources(int unites)
        {
            int parPoint = Plugin.RessourcesParPoint.Value;
            if (parPoint <= 0 || unites <= 0) return;
            _unitesRessources += unites;
            int points = _unitesRessources / parPoint;
            if (points == 0) return;
            _unitesRessources %= parPoint;
            Points.Gagner(Points.Ressources, points);
        }

        /// <summary>Hôte : objet arrivé dans une palette de la faction d'un invité (une fois par objet et par jour).</summary>
        public static void SetResourceAddedPostfix(Recepteur __instance, IDescriptor __0)
        {
            if (!_observe || !GarderobeNet.AInvites || __0 == null) return;
            try
            {
                if (!UnityEngine.Networking.NetworkServer.active || __instance.AssetKey != Brix.External.Factories.ObjetsDynamiques.Palette) return;
                AffiliationComponent a = __instance.GetComponent<AffiliationComponent>();
                Faction f = a == null ? null : a.faction;
                if (f == null || !GarderobeNet.Concerne(f)) return;
                GameObject go = __0.GameObject;
                if (go != null)
                {
                    if (_objetsInvites.Count >= MaxObjetsRetenus) _objetsInvites.Clear();
                    if (!_objetsInvites.Add(((long)f.GetInstanceID() << 32) | (uint)go.GetInstanceID())) return;
                }
                GarderobeNet.Ressource(f);
            }
            catch (Exception e)
            {
                if (_avertiRessource) return;
                _avertiRessource = true;
                Plugin.Log.LogWarning("[Garde-robe] ressource d'un invité : " + e.Message);
            }
        }

        // ------------------------------------------------------------------ gains envoyés par l'hôte (invité)
        /// <summary>Crédite les événements reçus de l'hôte avec les réglages, le type de points et les plafonds de ce joueur.
        /// Début de niveau, pause et éditeur sont déjà écartés par l'hôte.</summary>
        internal static void GainsDeLHote(GarderobeGainsMsg m)
        {
            if (_journee == null || _modeInterdit || !Plugin.Activer.Value || Points.TypeCourant == Points.Aucun) return;
            for (int i = 0; i < m.blocs.Count; i++) CrediterBloc(m.blocs[i]);
            CrediterRessources(m.unites);
            CrediterVagues(m.vagues, m.derniereVague);
        }

        // ------------------------------------------------------------------ vagues (Lua)
        public static void RegisterClassPostfix(Script script)
        {
            try
            {
                script.Globals.Set("CsrGarderobeVague", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try { Vague(Entier(a, 0)); }
                    catch (Exception e)
                    {
                        if (!_avertiVague) { _avertiVague = true; Plugin.Log.LogWarning("[Garde-robe] point de vague : " + e.Message); }
                    }
                    return DynValue.Nil;
                }));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] CsrGarderobeVague non publiée : " + e.Message); }

            // Conquête (clientside.lua) : prise d'un cristal, victoire, partie Rival
            try
            {
                script.Globals.Set("CsrGarderobeCristal", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try { Cristal(Reel(a, 0), Reel(a, 1), Reel(a, 2), a.Count > 3 && a[3].CastToBool()); }
                    catch (Exception e)
                    {
                        if (!_avertiCristal) { _avertiCristal = true; Plugin.Log.LogWarning("[Garde-robe] point de cristal : " + e.Message); }
                    }
                    return DynValue.Nil;
                }));
                script.Globals.Set("CsrGarderobeVictoire", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try { Victoire(); }
                    catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] points de victoire : " + e.Message); }
                    return DynValue.Nil;
                }));
                script.Globals.Set("CsrGarderobeEnnemis", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try { Ennemis(Entier(a, 0)); }
                    catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] adversaires de Conquête : " + e.Message); }
                    return DynValue.Nil;
                }));
                script.Globals.Set("CsrGarderobeRival", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try { PartieRival(); }
                    catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] partie Rival : " + e.Message); }
                    return DynValue.Nil;
                }));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] fonctions de Conquête non publiées (pas de points de cristal ni de victoire) : " + e.Message); }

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
        static void Vague(int numero)
        {
            if (!_observe || Journee.instance == null || !ReferenceEquals(Journee.instance, _journee)) return;
            if (_vaguesEnAttente == 0) _payerVagueA = Time.realtimeSinceStartup + DelaiVague;
            _vaguesEnAttente++;
            _niveauVague = NumeroNiveau;
            _derniereVague = numero;
        }

        static int Entier(CallbackArguments a, int i)
        {
            if (a.Count <= i || a[i].Type != DataType.Number) return 0;
            double d = a[i].Number;
            return d > 0 && d < int.MaxValue ? (int)d : 0;
        }

        static float Reel(CallbackArguments a, int i)
        {
            if (a.Count <= i || a[i].Type != DataType.Number) return 0f;
            return (float)a[i].Number;
        }

        static void PayerVagues()
        {
            if (_vaguesEnAttente == 0 || Time.realtimeSinceStartup < _payerVagueA) return;
            int nb = _vaguesEnAttente;
            _vaguesEnAttente = 0;
            if (_journee == null || _niveauVague != NumeroNiveau) return;
            if (UnityEngine.Networking.NetworkServer.active) GarderobeNet.Vagues(nb, _derniereVague);
            if (Plugin.Activer.Value) CrediterVagues(nb, _derniereVague);
        }

        static void CrediterVagues(int nb, int derniere)
        {
            if (nb <= 0 || Points.TypeCourant != Points.Invasion) return;
            int n = Plugin.PointsVagueInvasion.Value;
            if (n > 0) Points.Gagner(Points.Vague, n * nb, derniere);
        }

        // ------------------------------------------------------------------ cristaux et victoire (Conquête)
        /// <summary>Lie la liste des cristaux et la victoire à l'instance de Journee du niveau en cours, puis y fusionne
        /// les valeurs lues dans le fichier compagnon.</summary>
        static void Synchroniser()
        {
            Journee j = Journee.instance;
            if (!ReferenceEquals(j, _journeeCristaux))
            {
                _journeeCristaux = j;
                _cristaux.Clear();
                _victoire = false;
                _ennemisDebut = -1;
            }
            if (_lusEnAttente && j != null && !ReferenceEquals(j, _journeeInterdite))
            {
                _lusEnAttente = false;
                for (int i = 0; i < _cristauxLus.Count; i++) _cristaux.Add(_cristauxLus[i]);
                if (_victoireLue) _victoire = true;
                _cristauxLus.Clear();
                if (Plugin.JournalDetaille.Value)
                    Plugin.Log.LogInfo("[Garde-robe] partie chargée : " + _cristaux.Count + " cristal(aux) déjà payé(s)" + (_victoire ? ", victoire déjà payée." : "."));
            }
        }

        static void Cristal(float x, float y, float z, bool depart)
        {
            VerifierNiveau();
            Synchroniser();
            if (Journee.instance == null) return;
            long cle = Cle(x, y, z);
            // cristal déjà à soi (départ, ou au chargement d'une sauvegarde) : noté sans paiement, même pendant les 20
            // premières secondes ; une prise n'est notée que si elle peut être payée (Conquête, comptage actif)
            if (depart) { _cristaux.Add(cle); return; }
            if (!_actif || Points.TypeCourant != Points.Conquete) return;
            if (!_cristaux.Add(cle)) return;
            int n = Plugin.PointsCristalConquete.Value;
            if (n > 0) Points.Gagner(Points.Cristal, n);
        }

        static void Victoire()
        {
            VerifierNiveau();
            Synchroniser();
            if (Journee.instance == null || _victoire || Points.TypeCourant != Points.Conquete) return;
            _victoire = true;
            if (!_actif) return;
            // décision du 20/12/2026 : une partie sans adversaire au début ne rapporte pas la victoire
            if (_ennemisDebut <= 0)
            {
                Plugin.Log.LogInfo("[Garde-robe] victoire en Conquête non payée : " +
                    (_ennemisDebut == 0 ? "aucun adversaire au début de la partie." : "adversaires du début inconnus."));
                return;
            }
            int n = Plugin.PointsVictoireConquete.Value;
            if (n > 0) Points.Gagner(Points.Victoire, n);
        }

        static void Ennemis(int n)
        {
            VerifierNiveau();
            Synchroniser();
            if (Journee.instance == null) return;
            _ennemisDebut = Math.Max(0, n);
            Plugin.Log.LogInfo("[Garde-robe] Conquête, niveau prêt : " + _cristaux.Count + " cristal(aux) à soi ou déjà payé(s), " +
                _ennemisDebut + " foyer(s) adverse(s)" + (_ennemisDebut == 0 ? " : la victoire ne rapportera rien." : "."));
        }

        static void PartieRival()
        {
            Journee j = Journee.instance;
            if (j == null || ReferenceEquals(j, _rivalJournee)) return;
            _rivalJournee = j;
            // niveau déjà lu comme une Conquête (le signal Lua peut arriver après LevelReady) : il passe en Rival
            if (ReferenceEquals(j, _journee) && Points.TypeCourant == Points.Conquete)
            {
                Points.TypeCourant = Points.Rival;
                Points.Version++;
                Plugin.Log.LogInfo("[Garde-robe] niveau prêt (mode « conquest », partie Rival signalée par sv_Settings.csrRival après coup) : les points vont aux points de Rival (tenues à venir).");
            }
        }

        /// <summary>Cristaux déjà payés de la partie en cours (fichier compagnon, à la sauvegarde).</summary>
        internal static void CristauxPayes(List<long> dest, out bool victoire)
        {
            Synchroniser();
            dest.Clear();
            foreach (long k in _cristaux) dest.Add(k);
            victoire = _victoire;
        }

        /// <summary>Valeurs lues dans le fichier compagnon d'une sauvegarde chargée.</summary>
        internal static void ValeursLues(List<long> cristaux, bool victoire)
        {
            _cristauxLus.Clear();
            if (cristaux != null) _cristauxLus.AddRange(cristaux);
            _victoireLue = victoire;
            _lusEnAttente = true;
            Journee j = Journee.instance;
            // lecture pendant qu'un autre niveau est encore prêt : attendre le niveau suivant
            _journeeInterdite = j != null && GameSignals.Received(GameSignals.LevelReady) ? j : null;
        }

        // ------------------------------------------------------------------ niveau, pause, aube
        internal static void Tick()
        {
            VerifierNiveau();

            bool observe = false;
            if (_journee != null && !_modeInterdit
                && Time.realtimeSinceStartup - _pretDepuis >= DelaiDebutNiveau && Time.timeScale > 0f)
            {
                bool pause = false, editeur = false;
                try { pause = _journee.IsPaused; editeur = Journee.PausedByWorldEditor; } catch { }
                observe = !pause && !editeur;
            }
            _observe = observe;
            _actif = observe && Plugin.Activer.Value && Points.TypeCourant != Points.Aucun;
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
            _objetsInvites.Clear();
            if (!_actif || Apparence.NombreBricktrons == 0) return;
            int n = Plugin.PointsParJour.Value;
            if (n > 0) Points.Gagner(Points.Jour, n);
        }

        /// <summary>Détecte un nouveau niveau prêt ou le déchargement (appelé aussi par les fonctions Lua, qui peuvent
        /// précéder le Tick du plugin dans l'image où le niveau devient prêt).</summary>
        static void VerifierNiveau()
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
                _objetsInvites.Clear();
                Points.NouveauJour();
                LireMode();
            }
            else if (!pret && _journee != null)
            {
                _journee = null;
                _vaguesEnAttente = 0;
                Points.EcrireSiChange();
                Points.TypeCourant = Points.Aucun;
                _actif = _observe = false;
            }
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
            int type;
            bool signaleRival = _rivalJournee != null && ReferenceEquals(_rivalJournee, Journee.instance);
            if (_modeInterdit) type = Points.Aucun;
            else if (id.Contains("rival") || signaleRival) type = Points.Rival;
            else if (id.Contains("invasion")) type = Points.Invasion;
            else if (id.Contains("conquest")) type = Points.Conquete;
            else
            {
                switch (Plugin.PointsAutresModes.Value)
                {
                    case Plugin.AutresModes.Invasion: type = Points.Invasion; break;
                    case Plugin.AutresModes.Conquête: type = Points.Conquete; break;
                    default: type = Points.Aucun; break;
                }
            }
            Points.TypeCourant = type;
            Points.Version++;
            Plugin.Log.LogInfo("[Garde-robe] niveau prêt (mode « " + id + " »" + (signaleRival ? ", partie Rival signalée par sv_Settings.csrRival" : "") + ") : " +
                (_modeInterdit ? "pas de garde-robe dans ce mode."
                 : (type == Points.Aucun ? "mode sans type de points, aucun gain (PointsAutresModes = Aucun)."
                    : "points " + (type == Points.Invasion ? "d'Invasion" : (type == Points.Conquete ? "de Conquête" : "de Rival")) + " comptés après 20 s.")));
        }
    }
}

// 0.1.1 : ordre « traverser » sur un portail (fiche docs/design/portail-ordre.md).
//
//  - Bricktrons sélectionnés + clic d'ordre sur un portail (l'objet, ou un point de l'arche) : au lieu de s'arrêter à
//    côté, ils marchent jusqu'à l'entrée du portail puis le traversent vers la destination choisie.
//  - Une seule autre destination : départ direct. Plusieurs : le clic simple envoie vers la plus proche (la roue ne
//    peut pas s'ouvrir d'un clic simple, c'est le geste du jeu pour choisir) ; le choix se fait dans la roue du clic
//    droit maintenu, sous-menu « Traverser le portail » (PortailRoue, un bouton par destination). Depuis 0.1.1 (retour
//    joueur) il n'y a plus de fenêtre à part : seul reste un bandeau de messages (PortailMenuStyle).
//  - Chemin réel du clic simple (IL, 0.1.1) : il ne passe PAS par DirectOrderProject (qui ne sert qu'aux boutons de la
//    roue, Action_MoveTo…) mais par Brix.Input.ContextualOrders : UNetContextualCmd.CallCmdBatchedContextualAction… sur
//    la machine qui clique, puis, chez l'hôte, CmdBatchedContextualAction… → new ContextualAction(labor, …, cible) →
//    ContextualActor.Prepare(cible) (BuilderActor.ToGameComponent : Move.MoveToVolume, d'où l'arrêt devant le portail)
//    → ContextualAction.Resolve → ContextualActor.SendOrder → Labor.SendOrder. Interception : postfix sur Prepare (note la
//    cible), préfixe sur SendOrder (retient l'ordre). Tourne chez l'hôte, y compris pour les clics des invités : seuls les
//    clics de l'hôte (préfixe sur CallCmd… dans la même image) sont détournés.
//  - Roue du clic droit maintenu (PortailRoue) : bouton « Traverser le portail » (Commander) ou, avec plusieurs
//    destinations, un bouton par destination (CommanderVers) ; « Se déplacer vers » sur un portail
//    (DirectOrderProject.AddMoveToVolumeGoal) suit la voie du clic simple (retour joueur 0.1.1).
//  - Traversée : ordre « aller » du jeu vers une case libre autour de l'entrée du portail d'arrivée ; le calcul de chemin
//    passe par le lien du portail (LiensChemin, Portail.Source), comme un « Se déplacer vers » près de l'autre portail.
//    Chez l'hôte, chaque Bricktron est suivi : sur l'entrée de A sans téléportation, immobile 4 s ou 90 s sans traverser
//    → repli garanti : marche vers l'entrée de A puis téléportation (Portail.Traverser). Sans case libre là-bas : repli
//    d'emblée. Journal : « [Portail] suivi 1 s / 3 s / 6 s » pour les 12 premiers Bricktrons ordonnés.
//  - 0.2.0 : la traversée commandée passe par Portail.Passer (délai devant le voile, réglage PortailDelaiPassage) ;
//    dégagement à la fin du délai (FinAttente), abandon si l'attente est annulée ou si le joueur donne un autre ordre.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Brix.Engine;
using Brix.Game.AI;
using Brix.Game.AI.Pathfinding;
using Brix.Pathfinding;
using Brix.Pathfinding.Test;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;

namespace CastleStoryRework.Magique
{
    public static class PortailOrdre
    {
        // portail d'arrivée survolé dans la roue (lu par PortailArche pour le faire briller)
        internal static PortailMarqueur Signale;

        static MethodInfo _moveTo, _moveToVol, _smart;
        static bool _ordreInterne;
        static bool IsGuest { get { return NetworkClient.active && !NetworkServer.active; } }

        // methode null : ordre venu de la roue (rien à rendre au jeu, « sans traverser » = marche vers l'entrée)
        sealed class Ordre { public Labor labor; public MethodInfo methode; public object cible; public object[] args; }

        // chemin du clic simple (Brix.Input.ContextualOrders)
        static MethodInfo _acteurSendOrder;
        static FieldInfo _acteurSujet, _acteurFile;
        static object _acteurPrepare;            // dernier ContextualActor préparé sur un portail
        static PortailMarqueur _acteurPortail;
        static int _clicLocalImage = -100;       // image du dernier clic d'ordre envoyé par cette machine
        static int _diagPrepare, _diagSendOrder;
        static bool _inviteClicSignale;

        // ordres retenus de l'image en cours (le jeu envoie un ordre par Bricktron sélectionné)
        static readonly List<Ordre> _groupe = new List<Ordre>();
        static PortailMarqueur _groupeA;
        static int _groupeImage = -1;
        static string _groupeMethode;
        static bool _groupeFile;
        static readonly List<PortailMarqueur> _tmp = new List<PortailMarqueur>();

        // ---------------------------------------------------------------- installation
        internal static void Init(Harmony h)
        {
            Type dop = AccessTools.TypeByName("Brix.Game.AI.DirectOrderProject") ?? AccessTools.TypeByName("DirectOrderProject");
            if (dop == null) { Plugin.Log.LogWarning("[Portail] ordre « traverser » : DirectOrderProject introuvable, fonction absente."); return; }
            _moveTo = AccessTools.Method(dop, "AddMoveToGoal");
            _moveToVol = AccessTools.Method(dop, "AddMoveToVolumeGoal");
            _smart = AccessTools.Method(dop, "AddSmartTransferGoal");
            string bilan = "";
            bilan += Patcher(h, _moveTo, "MoveToPrefix") + " ; ";
            bilan += Patcher(h, _moveToVol, "VolumePrefix") + " ; ";
            bilan += Patcher(h, _smart, "SmartPrefix") + " ; ";
            try
            {
                MethodInfo so = AccessTools.Method(typeof(Labor), "SendOrder");
                h.Patch(so, prefix: new HarmonyMethod(typeof(PortailOrdre).GetMethod("SendOrderPrefix")));
                bilan += "Labor.SendOrder ok ; ";
            }
            catch (Exception e) { bilan += "Labor.SendOrder ABSENT (" + e.Message + ") ; "; }
            bilan += "choix de la destination dans la roue (PortailRoue), clic simple vers la plus proche.";
            Plugin.Log.LogInfo("[Portail] ordre « traverser » : " + bilan);
            Plugin.Log.LogInfo("Patch OK : diagnostic des ordres « aller » des portails (DirectOrderProject, Labor.SendOrder)");
            InitClic(h);
        }

        // clic simple : Brix.Input.ContextualOrders (voir l'en-tête)
        static void InitClic(Harmony h)
        {
            Type acteur = AccessTools.TypeByName("Brix.Input.ContextualOrders.ContextualActor");
            if (acteur == null) { Plugin.Log.LogWarning("[Portail] clic sur le portail : ContextualActor introuvable, seule la roue (clic droit maintenu) permet de traverser."); return; }
            _acteurSujet = AccessTools.Field(acteur, "subject");
            _acteurFile = AccessTools.Field(acteur, "queue");
            _acteurSendOrder = AccessTools.Method(acteur, "SendOrder");
            try
            {
                MethodInfo prep = AccessTools.Method(acteur, "Prepare");
                h.Patch(prep, postfix: new HarmonyMethod(typeof(PortailOrdre).GetMethod("PreparePostfix")));
                h.Patch(_acteurSendOrder, prefix: new HarmonyMethod(typeof(PortailOrdre).GetMethod("ActeurSendOrderPrefix")));
                Plugin.Log.LogInfo("Patch OK : ContextualActor.Prepare / SendOrder (clic d'ordre sur un portail, hôte)");
            }
            catch (Exception e) { Plugin.Log.LogError("[Portail] clic sur le portail : patch ContextualActor échoué : " + e.Message); }
            try
            {
                Type cmd = ChercherType(acteur.Assembly, "UNetContextualCmd");   // 0.2.0 : sans AccessTools.TypeByName (avertissement HarmonyX « Could not find type » à chaque lancement)
                int n = 0;
                if (cmd != null)
                    foreach (MethodInfo m in cmd.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (!m.Name.StartsWith("CallCmdBatchedContextualAction")) continue;
                        h.Patch(m, prefix: new HarmonyMethod(typeof(PortailOrdre).GetMethod("ClicLocalPrefix")));
                        n++;
                    }
                if (n > 0) Plugin.Log.LogInfo("Patch OK : UNetContextualCmd.CallCmdBatchedContextualAction… (" + n + " méthode(s), clics de l'hôte reconnus)");
                else Plugin.Log.LogWarning("[Portail] clic sur le portail : UNetContextualCmd.CallCmd… introuvable, clic simple laissé au jeu (la roue reste).");
            }
            catch (Exception e) { Plugin.Log.LogError("[Portail] clic sur le portail : patch UNetContextualCmd échoué : " + e.Message); }
        }

        // Type cherché d'abord par son nom complet (Brix.Game.Network, carte IL) dans l'assemblage de ContextualActor, puis par son nom court dans tous les
        // types de cet assemblage (espace de noms inconnu), sans journal d'erreur de HarmonyX
        static Type ChercherType(Assembly a, string nom)
        {
            Type t = a.GetType("Brix.Game.Network." + nom, false);
            if (t != null) return t;
            Type[] types;
            try { types = a.GetTypes(); }
            catch (ReflectionTypeLoadException e) { types = e.Types; }
            for (int i = 0; i < types.Length; i++)
                if (types[i] != null && types[i].Name == nom) return types[i];
            return null;
        }

        public static void ClicLocalPrefix() { _clicLocalImage = Time.frameCount; }

        // cible du clic : GameObject (structure, objet) ou Vector3? (terrain) ; on ne garde que les portails
        public static void PreparePostfix(object __instance, object[] __args)
        {
            _acteurPrepare = null; _acteurPortail = null;
            try
            {
                object o = __args != null && __args.Length > 0 ? __args[0] : null;
                GameObject go = o as GameObject;
                if (go == null && o is Component) go = ((Component)o).gameObject;
                PortailMarqueur a = go != null && Portail.Markers.Count > 0 ? go.GetComponentInParent<PortailMarqueur>() : null;
                if (a != null && _diagPrepare < 12)   // bilan du 16/12 : seulement les clics sur un portail
                {
                    _diagPrepare++;
                    Labor l = _acteurSujet == null ? null : _acteurSujet.GetValue(__instance) as Labor;
                    Plugin.Log.LogInfo("[Portail] clic d'ordre (diagnostic " + _diagPrepare + "/12) : " + __instance.GetType().Name + " de " +
                        (l != null ? l.name : "?") + ", cible " + (o == null ? "aucune" : (go != null ? "« " + go.name + " »" : o.GetType().Name)) +
                        " = PORTAIL en " + Case(a) + ", clic " + (Time.frameCount - _clicLocalImage <= 2 ? "de cette machine" : "d'un invité ou ancien") + ".");
                }
                if (a == null) return;
                _acteurPrepare = __instance; _acteurPortail = a;
            }
            catch { }
        }

        public static bool ActeurSendOrderPrefix(object __instance, bool __runOriginal)
        {
            if (!__runOriginal) return false;
            if (_ordreInterne || _acteurPortail == null || !ReferenceEquals(__instance, _acteurPrepare)) return true;
            PortailMarqueur a = _acteurPortail;
            _acteurPrepare = null; _acteurPortail = null;
            try
            {
                if (!Plugin.PortailOrdreTraverser.Value) return true;
                Labor labor = _acteurSujet == null ? null : _acteurSujet.GetValue(__instance) as Labor;
                if (labor == null) return true;
                if (Time.frameCount - _clicLocalImage > 2)
                {
                    if (!_inviteClicSignale)
                    {
                        _inviteClicSignale = true;
                        Plugin.Log.LogInfo("[Portail] clic d'un invité sur un portail : ordre du jeu inchangé (l'invité peut utiliser la roue, bouton « Traverser le portail »).");
                    }
                    return true;
                }
                bool file = false;
                try { file = _acteurFile != null && (bool)_acteurFile.GetValue(__instance); } catch { }
                return Intercepter(_acteurSendOrder, __instance, new object[0], labor, file, "clic d'ordre", a);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Portail] clic sur le portail : " + (e.InnerException ?? e).Message); return true; }
        }

        static string Patcher(Harmony h, MethodInfo m, string prefixe)
        {
            if (m == null) return "méthode absente";
            try
            {
                h.Patch(m, prefix: new HarmonyMethod(typeof(PortailOrdre).GetMethod(prefixe)));
                var sb = new System.Text.StringBuilder(m.Name + "(");
                ParameterInfo[] ps = m.GetParameters();
                for (int i = 0; i < ps.Length; i++) sb.Append(i > 0 ? ", " : "").Append(ps[i].ParameterType.Name);
                return sb.Append(")").ToString();
            }
            catch (Exception e) { return m.Name + " : ÉCHEC (" + e.Message + ")"; }
        }

        // ---------------------------------------------------------------- ordres de la roue (DirectOrderProject)
        // Ces méthodes servent aux boutons de la roue (« Se déplacer vers », « Briser »…). 0.1.1 : retour joueur, « Se
        // déplacer vers » sur un portail (AddMoveToVolumeGoal) est traité comme le clic simple : traversée (vers la
        // destination la plus proche s'il y en a plusieurs). Appelé sur la machine qui clique
        // (hôte ou invité). Les autres préfixes ne font qu'oublier un voyage en cours et noter un diagnostic limité.
        public static bool VolumePrefix(object[] __args)
        {
            PortailMarqueur a = CibleObjet(__args);
            Noter("AddMoveToVolumeGoal", __args, a);
            if (a == null || _ordreInterne) return true;
            try
            {
                if (!Plugin.PortailOrdreTraverser.Value) return true;
                Labor labor = __args[0] as Labor;
                if (labor == null) return true;
                bool file = false;
                try { file = __args.Length > 2 && __args[2] is bool && (bool)__args[2]; } catch { }
                object[] copie = (object[])__args.Clone();
                return Intercepter(_moveToVol, null, copie, labor, file, "« Se déplacer vers » de la roue", a);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Portail] « Se déplacer vers » sur le portail : " + (e.InnerException ?? e).Message); return true; }
        }
        public static bool SmartPrefix(object[] __args) { Noter("AddSmartTransferGoal", __args, CibleObjet(__args)); return true; }
        public static bool MoveToPrefix(object[] __args) { Noter("AddMoveToGoal", __args, null); return true; }

        static PortailMarqueur CibleObjet(object[] args)
        {
            try
            {
                if (_ordreInterne || Portail.Markers.Count == 0 || args == null || args.Length < 2 || args[1] == null) return null;
                object o = args[1];
                GameObject go = o as GameObject;
                if (go == null && o is Component) go = ((Component)o).gameObject;
                if (go == null)
                {
                    // IVolume : propriété GameObject (pas de référence au type)
                    PropertyInfo p = o.GetType().GetProperty("GameObject");
                    if (p != null) go = p.GetValue(o, null) as GameObject;
                }
                return go == null ? null : go.GetComponentInParent<PortailMarqueur>();
            }
            catch { return null; }
        }

        static int _diagnostics, _dernierMessageImage = -1;
        static bool _fileSignalee;

        static void Noter(string nom, object[] args, PortailMarqueur a)
        {
            try
            {
                if (_ordreInterne || args == null || args.Length < 2) return;
                Labor labor = args[0] as Labor;
                if (labor == null) return;
                if (_voyages.Count > 0) _voyages.Remove(labor);
                if (a == null || _diagnostics >= 12) return;   // bilan du 16/12 : ordres sans portail tus
                _diagnostics++;
                Plugin.Log.LogInfo("[Portail] ordre de la roue (diagnostic " + _diagnostics + "/12) : " + nom + " " + (IsGuest ? "client" : "hôte") +
                    " pour " + labor.name + ", sur le portail en " + Case(a) +
                    (Plugin.PortailOrdreTraverser.Value ? " (traversée)" : " (ordre du jeu gardé, réglage de traversée coupé)") + ".");
            }
            catch { }
        }

        // ---------------------------------------------------------------- interception du clic simple
        static bool Intercepter(MethodInfo methode, object cible, object[] args, Labor labor, bool file, string nom, PortailMarqueur a)
        {
            if (_voyages.Count > 0) _voyages.Remove(labor);
            if (!Verifier(a)) return true;
            if (_groupe.Count > 0 && _groupeImage != Time.frameCount) Decider();
            if (_groupe.Count > 0 && _groupeA != a) return true;   // deux portails dans la même image : le second garde l'ordre du jeu
            if (_groupe.Count == 0) { _groupeA = a; _groupeImage = Time.frameCount; _groupeMethode = nom; _groupeFile = false; }
            for (int i = 0; i < _groupe.Count; i++) if (_groupe[i].labor == labor) return false;
            _groupe.Add(new Ordre { labor = labor, methode = methode, cible = cible, args = args });
            if (file) _groupeFile = true;
            return false;
        }

        // entrée praticable et au moins une destination, sinon message (une fois par image)
        static bool Verifier(PortailMarqueur a)
        {
            XYZ ea;
            string m = null, en = null;
            if (!Portail.EntreeDe(a, out ea)) { m = "Ce portail n'a pas de case libre devant lui."; en = "This portal has no free tile in front of it."; }
            else
            {
                Portail.Destinations(a, _tmp);
                if (_tmp.Count == 0) { m = "Ce portail n'est relié à aucun autre (il en faut 2)."; en = "This portal is not linked to any other (2 are needed)."; }
            }
            if (m == null) return true;
            if (_dernierMessageImage != Time.frameCount)
            {
                _dernierMessageImage = Time.frameCount;
                Message(m, en);
                Plugin.Log.LogInfo("[Portail] ordre : portail en " + Case(a) + " : " + m);
            }
            return false;
        }

        // bouton « Traverser le portail » de la roue (PortailRoue) : Bricktrons sélectionnés, portail visé
        internal static void Commander(List<Labor> labors, PortailMarqueur a)
        {
            if (a == null) return;
            if (labors.Count == 0)
            {
                Message("Sélectionnez des Bricktrons pour traverser le portail.",
                    "Select Bricktrons to cross the portal.");
                Plugin.Log.LogInfo("[Portail] roue : « Traverser le portail » sans Bricktron sélectionné.");
                return;
            }
            if (!Verifier(a)) return;
            var groupe = new List<Ordre>(labors.Count);
            foreach (Labor l in labors)
            {
                if (l == null) continue;
                if (_voyages.Count > 0) _voyages.Remove(l);
                groupe.Add(new Ordre { labor = l });
            }
            Lancer(groupe, a, "la roue");
        }

        // 0.1.1 : source du dernier ordre de chaque Bricktron (vrai = joueur), lue par le diagnostic des trajets autonomes
        static readonly Dictionary<Labor, bool> _sourceJoueur = new Dictionary<Labor, bool>();
        internal static bool OrdreDuJoueur(Labor l)
        {
            bool j;
            return l != null && _sourceJoueur.TryGetValue(l, out j) && j;
        }

        // relecture : retire les Bricktrons nuls ou détruits (test Unity) ; appelé avec la purge des recharges de
        // Portail.Bilan, une fois par minute
        static readonly List<Labor> _sourcesPurge = new List<Labor>();
        internal static void PurgerSources()
        {
            if (_sourceJoueur.Count == 0) return;
            _sourcesPurge.Clear();
            foreach (KeyValuePair<Labor, bool> kv in _sourceJoueur) if (kv.Key == null) _sourcesPurge.Add(kv.Key);
            for (int i = 0; i < _sourcesPurge.Count; i++) _sourceJoueur.Remove(_sourcesPurge[i]);
            _sourcesPurge.Clear();
        }

        // Labor.SendOrder (chez l'hôte) : un ordre du joueur qui n'est pas le nôtre fait oublier le voyage
        public static void SendOrderPrefix(Labor __instance, object[] __args)
        {
            if (__instance == null) return;
            try
            {
                if (__args == null || __args.Length < 2 || __args[1] == null) return;
                bool joueur = __args[1].ToString() == "User";
                if (_sourceJoueur.Count > 400) _sourceJoueur.Clear();   // Bricktrons disparus : on repart de zéro
                _sourceJoueur[__instance] = joueur;
                if (joueur && _diagSendOrder < 12 && (_ordreInterne || _voyages.ContainsKey(__instance)))   // seulement un Bricktron en voyage
                {
                    _diagSendOrder++;
                    Plugin.Log.LogInfo("[Portail] ordre du joueur (diagnostic " + _diagSendOrder + "/12) : Labor.SendOrder(" +
                        (__args[0] == null ? "null" : __args[0].GetType().Name) + ", User) pour " + __instance.name + (_ordreInterne ? " (ordre du plugin)" : "") + ".");
                }
                if (_voyages.Count == 0 || !joueur || _ordreInterne) return;
                Voyage v;
                if (!_voyages.TryGetValue(__instance, out v)) return;
                // 0.2.0 : ordre du joueur pendant le délai devant le voile : jamais absorbé par « attendus » (les ordres
                // internes du plugin sortent plus haut sans le décrémenter, il peut rester > 0)
                Transform corps = Corps(__instance);
                if (Portail.EnAttente(corps))
                {
                    _voyages.Remove(__instance);
                    Portail.AnnulerAttente(corps, "nouvel ordre du joueur");
                    return;
                }
                if (v.attendus > 0 && Time.realtimeSinceStartup <= v.attendusJusque) { v.attendus--; return; }
                _voyages.Remove(__instance);
                // 0.2.0 : nouvel ordre pendant le délai devant le voile : pas de téléportation
                Portail.AnnulerAttente(Corps(__instance), "nouvel ordre du joueur");
            }
            catch { }
        }
        // ---------------------------------------------------------------- décision (image suivante)
        static void Decider()
        {
            var groupe = new List<Ordre>(_groupe);
            PortailMarqueur a = _groupeA;
            string nom = _groupeMethode;
            bool file = _groupeFile;
            _groupe.Clear(); _groupeA = null;
            groupe.RemoveAll(o => o.labor == null || !o.labor.gameObject.activeInHierarchy);
            if (groupe.Count == 0) return;
            if (file && !_fileSignalee)
            {
                _fileSignalee = true;
                Plugin.Log.LogInfo("[Portail] ordre : Maj (mise en file) ignorée pour la traversée : elle remplace l'ordre en cours (première version).");
            }
            XYZ ea;
            Portail.Destinations(a, _tmp);
            if (a == null || !Portail.EntreeDe(a, out ea) || _tmp.Count == 0)
            {
                Rejouer(groupe);
                Plugin.Log.LogInfo("[Portail] ordre : portail de départ ou destinations disparus entre deux images, ordre du jeu rendu.");
                return;
            }
            Lancer(groupe, a, nom);
        }

        // une seule destination : départ direct ; plusieurs : la plus proche (la roue du clic droit maintenu, ouverte par
        // le joueur, est le seul endroit où l'on choisit : un clic simple ne peut pas l'ouvrir)
        static void Lancer(List<Ordre> groupe, PortailMarqueur a, string nom)
        {
            Portail.Destinations(a, _tmp);
            if (_tmp.Count == 0) return;
            PortailMarqueur b = _tmp[0];
            if (_tmp.Count > 1)
            {
                Vector3 pa = a.transform.position;
                float meilleure = float.MaxValue;
                foreach (PortailMarqueur m in _tmp)
                {
                    float d = (m.transform.position - pa).sqrMagnitude;
                    if (d < meilleure) { meilleure = d; b = m; }
                }
            }
            XYZ eb; Portail.EntreeDe(b, out eb);
            if (_tmp.Count == 1)
                Plugin.Log.LogInfo("[Portail] ordre : une seule destination " + eb + " : " + groupe.Count + " Bricktron(s) vont traverser (portail en " + Case(a) + ", par " + nom + ").");
            else
            {
                Plugin.Log.LogInfo("[Portail] ordre : " + _tmp.Count + " destinations, la plus proche " + eb + " (" + Mathf.RoundToInt((b.transform.position - a.transform.position).magnitude) +
                                   " blocs) choisie pour " + groupe.Count + " Bricktron(s) (portail en " + Case(a) + ", par " + nom + ") ; les autres se choisissent dans la roue du clic droit maintenu.");
                if (!_conseilRoue) { _conseilRoue = true; Message("Plusieurs destinations : la plus proche. Clic droit maintenu sur le portail pour choisir.",
                    "Several destinations: the nearest one. Hold right click on the portal to choose."); }
            }
            Partir(groupe, a, b);
        }
        static bool _conseilRoue;

        static void Rejouer(List<Ordre> groupe)
        {
            foreach (Ordre o in groupe)
            {
                if (o.labor == null) continue;
                if (o.methode == null) continue;   // ordre de la roue : rien à rendre au jeu
                _ordreInterne = true;
                try { o.methode.Invoke(o.cible, o.args); }
                catch (Exception e) { Plugin.Log.LogWarning("[Portail] ordre rendu au jeu : " + (e.InnerException ?? e).Message); }
                finally { _ordreInterne = false; }
            }
        }

        // ordre de marche du jeu (comme Brouette.MoveTo), sans être intercepté
        static bool Marcher(Labor l, XYZ dest, Voyage v)
        {
            if (_moveTo == null || l == null) return false;
            ParameterInfo[] ps = _moveTo.GetParameters();
            var args = new object[ps.Length];
            args[0] = ps[0].ParameterType == typeof(GameObject) ? (object)l.gameObject : l;
            args[1] = ps[1].ParameterType == typeof(Vector3) ? (object)dest.ToVector3() : dest;
            for (int i = 2; i < ps.Length; i++) args[i] = ps[i].ParameterType.IsValueType ? Activator.CreateInstance(ps[i].ParameterType) : null;
            if (v != null) { v.attendus++; v.attendusJusque = Time.realtimeSinceStartup + 3f; }
            _ordreInterne = true;
            try { _moveTo.Invoke(null, args); return true; }
            catch (Exception e) { Plugin.Log.LogWarning("[Portail] ordre de marche : " + (e.InnerException ?? e).Message); return false; }
            finally { _ordreInterne = false; }
        }

        // ---------------------------------------------------------------- voyages
        sealed class Voyage
        {
            public Labor labor;
            public PortailMarqueur a, b;
            public float t0, dernierMouvement, controle;
            public Vector3 dernierePos;
            public bool traverse;
            public XYZ entreeB;
            public int attendus;
            public float attendusJusque;
            // 0.1.1 : vrai = envoyé par le chemin du jeu vers une case près de B (lien du portail) ; faux = repli
            // « marche jusqu'à l'entrée de A puis téléportation »
            public bool parLien;
            public XYZ caseB;
            public int diag;              // nombre de lignes de suivi déjà écrites (1 s, 3 s, 6 s)
            public bool suivi;            // ce voyage fait partie des Bricktrons suivis dans le journal
        }
        static readonly Dictionary<Labor, Voyage> _voyages = new Dictionary<Labor, Voyage>();
        static readonly List<Voyage> _liste = new List<Voyage>();
        static float _prochainSuivi, _prochainBilan;
        static int _lignesTraverse, _traversesBilan, _degagements, _voyagesSuivis, _replis, _parChemin;
        internal static int Replis { get { return _replis; } }   // bilan 5 min de Portail
        const int MaxSuivis = 12;                 // Bricktrons suivis dans le journal (lignes à 1 s, 3 s, 6 s)
        static readonly float[] InstantsSuivi = { 1f, 3f, 6f };

        // Ordre « aller » du jeu vers une case libre autour de l'entrée de B (une case différente par Bricktron) : le calcul
        // de chemin passe par le lien du portail (Portail.Source), comme « Se déplacer vers » près de l'autre portail
        // (retour joueur 0.1.1 : ce chemin-là fonctionne). C'est le même ordre que le clic du joueur sur le terrain
        // (DirectOrderProject.AddMoveToGoal → Order.Move.RunToward, Location.Of, source User).
        // Chez l'hôte, chaque Bricktron est ensuite suivi (SuivreVoyages) : s'il arrive sur l'entrée de A sans avoir été
        // téléporté, ou s'il reste immobile 4 s loin de B, repli garanti = marche vers l'entrée de A puis Portail.Traverser.
        // Chez un invité : ordre seul (pas de suivi, la téléportation est faite par l'hôte).
        static void Partir(List<Ordre> groupe, PortailMarqueur a, PortailMarqueur b)
        {
            XYZ ea, eb;
            if (!Portail.EntreeDe(a, out ea) || !Portail.EntreeDe(b, out eb)) return;
            float now = Time.time;
            int parLien = 0, parSuivi = 0;
            foreach (Ordre o in groupe)
            {
                Labor l = o.labor;
                if (l == null) continue;
                XYZ c;
                bool caseLibre = CaseAutour(eb, _degagements++, out c);
                if (IsGuest)
                {
                    if (caseLibre && Marcher(l, c, null)) parLien++;
                    continue;
                }
                var v = new Voyage { labor = l, a = a, b = b, t0 = now, dernierMouvement = now, dernierePos = Corps(l).position,
                                     parLien = caseLibre, caseB = c, entreeB = eb };
                if (_voyagesSuivis < MaxSuivis) { _voyagesSuivis++; v.suivi = true; }
                _voyages[l] = v;
                if (Marcher(l, caseLibre ? c : ea, v)) { if (caseLibre) parLien++; else parSuivi++; }
                else _voyages.Remove(l);
            }
            Plugin.Log.LogInfo("[Portail] ordre : " + parLien + " Bricktron(s) envoyé(s) près de l'entrée " + eb + " (chemin par le portail" +
                (IsGuest ? ", invité : sans suivi)" : ", suivis : repli automatique si pas de traversée)") +
                (parSuivi > 0 ? ", " + parSuivi + " vers l'entrée " + ea + " puis téléportation (aucune case libre à l'arrivée)" : "") + ".");
            if (parLien + parSuivi == 0) { if (IsGuest) Message("Aucune case libre de l'autre côté du portail.", "No free tile on the other side of the portal.");
                                       else Message("Les Bricktrons ne peuvent pas partir.", "The Bricktrons cannot leave."); }
            _prochainSuivi = 0f;   // déjà sur l'entrée : traverse au prochain suivi
        }

        // ligne de suivi d'un Bricktron ordonné (diagnostic limité : MaxSuivis Bricktrons, 3 lignes chacun)
        static void LigneSuivi(Voyage v, Transform t, Vector3 p, XYZ ea, float now)
        {
            if (!v.suivi || v.diag >= InstantsSuivi.Length || now - v.t0 < InstantsSuivi[v.diag]) return;
            float instant = InstantsSuivi[v.diag];
            v.diag++;
            Vector3 pa = ea.ToVector3(), pb = v.entreeB.ToVector3();
            string suivante = "?", projet = "?";
            try { Project pr = v.labor.Project; projet = pr == null ? "aucun" : pr.name; } catch { }
            try
            {
                Locomotion4 loc = t.GetComponent<Locomotion4>();
                if (loc != null) suivante = loc.PositionNext.ToString();
            }
            catch { }
            Plugin.Log.LogInfo("[Portail] suivi " + instant.ToString("0") + " s : " + v.labor.name + " en " + XYZ.FromVector3(p) +
                ", à " + Horizontale(p, pa).ToString("0.0") + " de l'entrée A " + ea + ", à " + Horizontale(p, pb).ToString("0.0") +
                " de l'entrée B " + v.entreeB + ", " + (now - v.dernierMouvement < 0.5f ? "en marche" : "immobile depuis " + (now - v.dernierMouvement).ToString("0.0") + " s") +
                ", case suivante " + suivante + ", projet " + projet + ", mode " + (v.parLien ? "chemin par le lien" : "repli (marche + téléportation)") + ".");
        }

        // passage au repli : marche vers l'entrée de A ; la téléportation suit à l'arrivée (SuivreVoyages)
        static void Repli(Voyage v, XYZ ea, string raison, float now)
        {
            v.parLien = false;
            v.dernierMouvement = now;
            v.t0 = now;
            _replis++;
            Plugin.Log.LogInfo("[Portail] ordre : " + v.labor.name + " : chemin par le lien non suivi (" + raison + "), repli : marche vers l'entrée " + ea +
                " puis téléportation (repli n° " + _replis + ").");
            Marcher(v.labor, ea, v);
        }

        static void SuivreVoyages()
        {
            _liste.Clear();
            foreach (Voyage v in _voyages.Values) _liste.Add(v);
            float now = Time.time;
            for (int i = 0; i < _liste.Count; i++)
            {
                Voyage v = _liste[i];
                Labor l = v.labor;
                if (l == null || !l.gameObject.activeInHierarchy) { Retirer(v); continue; }   // mort ou retiré : sans message
                Transform t = Corps(l);
                Vector3 p = t.position;
                // 0.2.0 : délai devant le voile (Portail.Attente) : rien à décider avant la fin
                if (Portail.EnAttente(t)) { v.dernierMouvement = now; v.dernierePos = p; continue; }
                if (v.traverse)
                {
                    if (now < v.controle) continue;
                    Vector3 eb = v.entreeB.ToVector3();
                    if (Horizontale(p, eb) > 3.5f || Mathf.Abs(p.y - eb.y) > 2f)
                        Plugin.Log.LogWarning("[Portail] ordre : " + l.name + " replacé par la locomotion après la traversée (À SIGNALER) : en " + XYZ.FromVector3(p) + " au lieu de " + v.entreeB + ".");
                    Retirer(v);
                    continue;
                }
                XYZ ea;
                if (v.a == null || !Portail.Markers.Contains(v.a) || !Portail.EntreeDe(v.a, out ea))
                {
                    Plugin.Log.LogInfo("[Portail] ordre : portail de départ détruit ou sans entrée, voyage de " + l.name + " abandonné.");
                    Message(l.name + " n'atteint pas le portail.", l.name + " cannot reach the portal.");
                    Retirer(v);
                    continue;
                }
                if ((p - v.dernierePos).sqrMagnitude > 0.09f) { v.dernierePos = p; v.dernierMouvement = now; }
                LigneSuivi(v, t, p, ea, now);
                Vector3 pa = ea.ToVector3();
                float dh = Horizontale(p, pa), dv = Mathf.Abs(p.y - pa.y);
                if (v.parLien)
                {
                    // déjà de l'autre côté (téléporté par le lien du portail, Portail.TryTeleport) : réussite
                    Vector3 pb = v.entreeB.ToVector3();
                    if (Horizontale(p, pb) <= 3f && Mathf.Abs(p.y - pb.y) < 2.5f)
                    {
                        _parChemin++;
                        if (v.suivi || _parChemin <= 20)
                            Plugin.Log.LogInfo("[Portail] ordre : " + l.name + " a traversé par le chemin du portail (" + (now - v.t0).ToString("0.0") +
                                               " s, " + _parChemin + " traversée(s) par le chemin, " + _replis + " repli(s) depuis le début).");
                        Retirer(v);
                        continue;
                    }
                    // sur l'entrée de A sans avoir été téléporté : traversée commandée tout de suite (ci-dessous)
                    bool surA = dv < 1.5f && dh <= 1.5f;
                    if (!surA)
                    {
                        if (now - v.dernierMouvement >= 4f) Repli(v, ea, "immobile 4 s", now);
                        else if (now - v.t0 > 90f) Repli(v, ea, "90 s sans traverser", now);
                        continue;
                    }
                    if (v.suivi || _lignesTraverse < 40)
                        Plugin.Log.LogInfo("[Portail] ordre : " + l.name + " est sur l'entrée " + ea + " sans téléportation par le lien : traversée commandée.");
                }
                bool arrive = dv < 1.5f && (dh <= 1.5f || (dh <= 2.5f && now - v.dernierMouvement >= 1.5f));   // foule devant l'arche
                if (arrive)
                {
                    XYZ eb;
                    if (v.b == null || !Portail.Markers.Contains(v.b) || !Portail.EntreeDe(v.b, out eb))
                    {
                        Plugin.Log.LogInfo("[Portail] ordre : portail d'arrivée détruit, " + l.name + " reste devant le portail de départ.");
                        Message("Le portail choisi n'existe plus.", "The chosen portal no longer exists.");
                        Retirer(v);
                        continue;
                    }
                    // 0.2.0 : délai devant le voile ; la suite (dégagement ou abandon) vient à la fin de l'attente
                    Voyage vv = v;
                    XYZ ebv = eb;
                    if (!Portail.Passer(t, ea, eb, ok => FinAttente(vv, ebv, ok))) continue;
                    _traversesBilan++;
                    if (_lignesTraverse < 40)
                    {
                        _lignesTraverse++;
                        Plugin.Log.LogInfo("[Portail] ordre : " + l.name + " arrive au portail " + ea + " et traverse vers " + eb + ".");
                    }
                    else if (now >= _prochainBilan)
                    {
                        _prochainBilan = now + 60f;
                        Plugin.Log.LogInfo("[Portail] ordre : " + _traversesBilan + " traversée(s) commandée(s) depuis le début.");
                    }
                    v.traverse = true; v.entreeB = eb; v.controle = now + 1f;
                    Degager(l, eb, v);
                    continue;
                }
                if (now - v.dernierMouvement > 10f) { Abandon(v, "immobile 10 s"); continue; }
                if (now - v.t0 > 180f) { Abandon(v, "180 s écoulées"); continue; }
            }
        }

        // 0.2.0 : fin du délai de la traversée commandée
        static void FinAttente(Voyage v, XYZ eb, bool ok)
        {
            Labor l = v.labor;
            if (!ok || l == null)
            {
                if (l != null) Plugin.Log.LogInfo("[Portail] ordre : traversée de " + l.name + " annulée pendant le délai devant le portail.");
                Retirer(v);
                return;
            }
            _traversesBilan++;
            if (_lignesTraverse < 40)
            {
                _lignesTraverse++;
                Plugin.Log.LogInfo("[Portail] ordre : " + l.name + " traverse vers " + eb + " après le délai devant le portail.");
            }
            v.traverse = true; v.entreeB = eb; v.controle = Time.time + 1f;
            Degager(l, eb, v);
        }

        static void Abandon(Voyage v, string raison)
        {
            Plugin.Log.LogInfo("[Portail] ordre : " + v.labor.name + " n'atteint pas le portail (" + raison + ").");
            Message(v.labor.name + " n'atteint pas le portail.", v.labor.name + " cannot reach the portal.");
            Retirer(v);
        }

        static void Retirer(Voyage v)
        {
            if (v.labor != null) _voyages.Remove(v.labor);
            else
            {
                // clé détruite (Unity) : on retire l'entrée par valeur
                Labor cle = null;
                foreach (KeyValuePair<Labor, Voyage> kv in _voyages) if (kv.Value == v) { cle = kv.Key; break; }
                if ((object)cle != null) _voyages.Remove(cle);
            }
        }

        static Transform Corps(Labor l)
        {
            Locomotion4 loc = l.GetComponent<Locomotion4>();
            return loc != null ? ((Component)(object)loc).transform : l.transform;
        }

        static float Horizontale(Vector3 a, Vector3 b) { float dx = a.x - b.x, dz = a.z - b.z; return Mathf.Sqrt(dx * dx + dz * dz); }

        static readonly XYZ[] Autour =
        {
            new XYZ(1, 0, 0), new XYZ(0, 0, 1), new XYZ(-1, 0, 0), new XYZ(0, 0, -1),
            new XYZ(1, 0, 1), new XYZ(-1, 0, 1), new XYZ(-1, 0, -1), new XYZ(1, 0, -1),
            new XYZ(2, 0, 0), new XYZ(0, 0, 2), new XYZ(-2, 0, 0), new XYZ(0, 0, -2),
            new XYZ(2, 0, 1), new XYZ(1, 0, 2), new XYZ(-1, 0, 2), new XYZ(-2, 0, 1),
            new XYZ(-2, 0, -1), new XYZ(-1, 0, -2), new XYZ(1, 0, -2), new XYZ(2, 0, -1),
        };

        // petit ordre « aller » vers une case praticable libre autour de l'entrée d'arrivée (8 voisines, puis 2 blocs),
        // en tournant d'un Bricktron à l'autre pour étaler un groupe
        static void Degager(Labor l, XYZ eb, Voyage v)
        {
            XYZ c;
            if (CaseAutour(eb, _degagements++, out c)) { Marcher(l, c, v); return; }
            Plugin.Log.LogInfo("[Portail] ordre : aucune case libre autour de l'entrée " + eb + ", " + l.name + " reste sur l'entrée.");
        }

        static bool CaseAutour(XYZ eb, int depart, out XYZ c)
        {
            for (int anneau = 0; anneau < 2; anneau++)
            {
                int debut = anneau == 0 ? 0 : 8, n = anneau == 0 ? 8 : 12;
                for (int k = 0; k < n; k++)
                {
                    XYZ off = Autour[debut + (depart + k) % n];
                    for (int dy = 0; dy <= 2; dy++)
                    {
                        int y = dy == 0 ? 0 : (dy == 1 ? 1 : -1);
                        c = eb + new XYZ(off.x, y, off.z);
                        if (Praticable(c)) return true;
                    }
                }
            }
            c = eb;
            return false;
        }

        static bool Praticable(XYZ c)
        {
            try
            {
                if (Portail.EstEntree(c)) return false;
                WalkablePathNode n = PathNodeRegistry.At(c);
                return n != null && !n.IsEmpty && !Voxel.IsFull(c) && Voxel.IsFull(c - XYZ.up);
            }
            catch { return false; }
        }

        static string Case(PortailMarqueur m) { return m == null ? "?" : XYZ.FromVector3(m.transform.position + Vector3.up * 0.1f).ToString(); }

        // ---------------------------------------------------------------- tick (Update du plugin)
        internal static void Tick()
        {
            if (_groupe.Count > 0 && Time.frameCount != _groupeImage)
            {
                try { Decider(); }
                catch (Exception e) { _groupe.Clear(); Plugin.Log.LogWarning("[Portail] ordre : " + e.Message); }
            }
            if (Signale != null && Time.realtimeSinceStartup >= _signaleJusque) Signale = null;
            if (_voyages.Count > 0 && Time.time >= _prochainSuivi)
            {
                _prochainSuivi = Time.time + 0.2f;
                try { SuivreVoyages(); }
                catch (Exception e) { Plugin.Log.LogWarning("[Portail] ordre (suivi) : " + e.Message); }
            }
        }

        // ---------------------------------------------------------------- choix dans la roue (PortailRoue)
        static float _signaleJusque;

        // survol d'un bouton de destination dans la roue : le portail d'arrivée brille 2 s
        internal static void Signaler(PortailMarqueur b)
        {
            Signale = b;
            _signaleJusque = Time.realtimeSinceStartup + 2f;
        }

        // bouton « Portail n°K » du sous-menu « Traverser le portail » : Bricktrons sélectionnés, portail visé a, arrivée b
        internal static void CommanderVers(List<Labor> labors, PortailMarqueur a, PortailMarqueur b, int numero)
        {
            if (a == null || b == null) return;
            Signale = null;
            if (labors.Count == 0)
            {
                Message("Sélectionnez des Bricktrons pour traverser le portail.",
                    "Select Bricktrons to cross the portal.");
                Plugin.Log.LogInfo("[Portail] roue : destination n°" + numero + " sans Bricktron sélectionné.");
                return;
            }
            if (!Verifier(a)) return;
            Portail.Destinations(a, _tmp);
            XYZ eb;
            if (!_tmp.Contains(b) || !Portail.EntreeDe(b, out eb))
            {
                Message("Ce portail d'arrivée n'est plus accessible.", "This arrival portal can no longer be reached.");
                Plugin.Log.LogInfo("[Portail] roue : destination n°" + numero + " (portail en " + Case(b) + ") plus accessible au moment du clic.");
                return;
            }
            var groupe = new List<Ordre>(labors.Count);
            foreach (Labor l in labors)
            {
                if (l == null) continue;
                if (_voyages.Count > 0) _voyages.Remove(l);
                groupe.Add(new Ordre { labor = l });
            }
            Plugin.Log.LogInfo("[Portail] ordre : destination n°" + numero + " (" + eb.x + ", " + eb.y + ", " + eb.z + ", " +
                Mathf.RoundToInt((b.transform.position - a.transform.position).magnitude) + " blocs) choisie dans la roue pour " +
                groupe.Count + " Bricktron(s) (portail en " + Case(a) + (IsGuest ? ", invité : ordre de marche seul" : "") + ").");
            Partir(groupe, a, b);
        }

        // ---------------------------------------------------------------- bandeau de messages (PortailMenu.OnGUI)
        // les deux langues sont gardées, le texte affiché est choisi au dessin (Commun/Langue)
        internal static string MessageTexte, MessageAnglais;
        internal static float MessageJusque;
        static GUIStyle _bandeau;
        static int _versionEcran = -1;   // échelle de l'écran du style en cache (Commun.Ecran)
        static readonly GUIContent _contenuBandeau = new GUIContent();
        static string _texteMesure;        // texte dont la largeur est en cache (Langue.T rend une chaîne existante)
        static float _largeurBandeau = -1f;

        internal static void Message(string fr, string en) { MessageTexte = fr; MessageAnglais = en; MessageJusque = Time.realtimeSinceStartup + 4f; }

        internal static void Dessiner()
        {
            if (MessageTexte == null || Time.realtimeSinceStartup >= MessageJusque) return;
            PortailMenuStyle.Preparer();
            if (_bandeau == null || _versionEcran != CastleStoryRework.Commun.Ecran.Version)
            {
                // police et taille suivent la hauteur de l'écran (17 px à 1080p)
                _versionEcran = CastleStoryRework.Commun.Ecran.Version;
                _bandeau = new GUIStyle(GUI.skin.label) { fontSize = CastleStoryRework.Commun.Ecran.Police(17), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, font = PortailMenuStyle.Police };
                _bandeau.normal.textColor = new Color(1f, 0.85f, 0.3f);
                _largeurBandeau = -1f;
            }
            // rangée des réponses aux ordres (avant : la même que la Météo, les deux bandeaux se recouvraient)
            string texte = CastleStoryRework.Commun.Langue.T(MessageTexte, MessageAnglais);
            if (_largeurBandeau < 0f || !ReferenceEquals(texte, _texteMesure))
            {
                // mesuré une fois par texte, pas à chaque événement OnGUI
                _texteMesure = texte;
                _contenuBandeau.text = texte;
                _largeurBandeau = CastleStoryRework.Commun.Ecran.Largeur(_bandeau, _contenuBandeau, 600f);
            }
            Rect rb = CastleStoryRework.Commun.Ecran.Bandeau(CastleStoryRework.Commun.Ecran.RangeeOrdres, _largeurBandeau, 36f);
            if (Event.current.type == EventType.Repaint) PortailMenuStyle.Cadre(rb, PortailMenuStyle.Fond, PortailMenuStyle.CouleurFond);
            GUI.Label(rb, _contenuBandeau, _bandeau);
        }

        // composant détruit (fin du jeu, rechargement du plugin) : plus de surbrillance ni de message
        internal static void Urgence() { Signale = null; MessageTexte = null; }
    }

    // Bandeau des messages du portail (« Ce portail n'est relié à aucun autre »…), ajouté au GameObject du plugin.
    // Rien n'est dessiné, et OnGUI ne coûte presque rien, quand il n'y a pas de message.
    public class PortailMenu : MonoBehaviour
    {
        void Awake() { useGUILayout = false; }
        void OnGUI()
        {
            if (PortailOrdre.MessageTexte == null || Time.realtimeSinceStartup >= PortailOrdre.MessageJusque) return;
            try { PortailOrdre.Dessiner(); }
            catch (Exception e) { Plugin.Log.LogWarning("[Portail] bandeau : " + e.Message); PortailOrdre.Urgence(); }
        }
        void OnDisable() { PortailOrdre.Urgence(); }
        void OnDestroy() { PortailOrdre.Urgence(); }
    }
}

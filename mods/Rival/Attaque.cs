// Attaque : envoi des soldats du Rival sur le cristal du joueur, suivi et diagnostic dans le journal.
//
// Cause (retour joueur 0.1.0 : « il attaque jamais ») : les chevaliers et archers Bricktrons ne peuvent pas être
// « agent libre » ni « attachés à un projet » (AutonomyStatus invalide pour eux → « instinct seulement »). Dans ce
// mode, un Bricktron ne demande jamais d'instructions à un projet : le projet de raid (fy_RaidProject) créé par le
// cerveau n'était jamais consulté, et les soldats restaient chez eux. Le raid du jeu ne marche que pour les Corruptrons.
// Correction : l'ordre « attaquer en se déplaçant » du joueur (DirectOrderProject.AddMoveAttackGoal → serveur
// UNetProjectCmd.CmdMoveAttack) : labor.AssignToIdle(), puis Order.Combat.MoveAttack.Send(labor, SpaceLocation,
// DecisionSource.User). Le soldat marche vers la cible et combat tout ennemi croisé ; l'ordre fini, il redevient
// « instinct seulement » sur place.
//
// Suivi (hôte seul, toutes les 2 s, sans allocation) : un soldat qui n'a plus d'ordre est relancé ; un soldat qui ne se
// rapproche plus pendant 30 s (ou dont le calcul de chemin échoue 3 fois : postfix de Task.OnPathFailed, car pour un ordre
// DecisionSource.User le jeu n'appelle pas Labor.HandlePathFail) part vers un relais posé 40 blocs plus loin
// dans la direction de la cible, sur une case marchable ; atteint, le relais laisse place à la cible (relais successifs).
// Si le relais échoue aussi, le soldat est déclaré « sans chemin », rentre à son cristal et un avertissement est écrit
// (une fois par attaque). Choix consigné dans docs/QUESTIONS.md.
// Journal : une ligne toutes les 30 s pendant l'attaque (engagés, distance moyenne, sans chemin, arrivés, morts, relances),
// « arrivée » au premier soldat à moins de 15 blocs de la cible, bilan quand plus aucun soldat n'est engagé ; au bilan,
// les survivants rentrent à leur cristal. Un soldat mort, recyclé (pool d'objets) ou passé à une autre faction n'est
// plus commandé. Au chargement d'une partie, l'attaque en cours n'est reprise qu'une fois le niveau prêt (LevelReady).
//
// Vérification avant l'envoi (journal du 18/12 : « 9 envoyés, 0 arrivé, 9 sans chemin », soldats à y = 55, colonie à
// y ≈ 137) : le jeu tient des « régions » connexes du graphe de chemin (Knowledge.knowledgeUpdater.RegionsOf, recalculées
// toutes les 200 tics, escalade comprise ; ce sont elles que l'IA lit pour savoir si un objet est atteignable). Avant
// d'envoyer une vague, on cherche, dans les régions des soldats rivaux près de leur cristal, l'objet connu le plus proche
// de la cible : à moins de 15 blocs, la cible est gardée ; à moins de 80 blocs, ou à défaut un Bricktron du joueur, cet
// objet devient la cible (point de ralliement atteignable) ; sinon l'attaque est annulée, avec une ligne de journal, et
// le Lua la retente après un délai qui double (1, 2, 4, 8 puis 15 min au plus). Régions inconnues (calcul pas encore
// fait) : l'attaque part comme avant. Une attaque partie dont aucun soldat n'arrive et où des soldats restent sans
// chemin compte aussi comme un échec : la suivante attend ce même délai et ne part qu'avec un éclaireur (un seul
// soldat) ; dès qu'un soldat arrive, la suite d'échecs est remise à zéro.
// Un soldat qui a déjà essayé un relais et cumule 3 échecs de chemin est « sans chemin » au prochain échec (plus de
// relances en boucle). Les soldats renvoyés chez eux visent chacun leur case, en couronne à 4 à 6 blocs du cristal
// rival, au lieu de tous la même case (bouchon de Bricktrons vu en 480, 55, 357).
//
// Analyse à pied avant l'envoi (retour du 18/12 : « le rival ne peut pas sortir de son château pour m'attaquer ») :
// les régions du jeu ne tiennent pas compte du sens des branches (une descente à sens unique du plateau du joueur vers
// celui du Rival les réunit) ; elles disaient « atteignable » pour une colonie 82 blocs plus haut, sans chemin montant.
// Avant chaque attaque, une recherche orientée (Chemins.cs : A* sur le graphe de chemin du jeu, mêmes règles de passage
// que les soldats, découpée en tranches de 1 500 cases par image, 120 000 cases et 60 s au plus) part d'une case près du
// cristal rival vers le cristal du joueur ; pendant ce temps, Assaut renvoie 5 s au Lua.
//   - chemin trouvé : les soldats suivent des étapes posées toutes les 20 cases le long de ce chemin (le calcul de chemin
//     du jeu, plafonné, n'a plus à trouver 300 blocs d'un coup), le progrès se mesure en longueur restante ;
//   - recherche épuisée (aucun chemin) : la cause est écrite (« base fermée » si les soldats ne sortent pas de l'enceinte,
//     sinon « joueur inatteignable à pied ») ; un Bricktron du joueur atteignable devient le point de ralliement ; à
//     défaut, si RepliSiInatteignable est vrai, les soldats vont au point atteignable le plus proche du cristal du joueur,
//     y restent 3 min et rentrent (délai doublé avant la suivante) ; sinon l'attaque est annulée ;
//   - recherche interrompue (plafond ou durée) ou impossible : vérification par régions, comme avant.
// Au chargement, l'attaque reprise refait l'analyse : soldats remis sur les étapes, ou rappelés si le joueur est inatteignable.
//
// Fonctions Lua (publiées par Cerveau) :
//   CsrRivalAssaut(n, cx, cy, cz, fx, fy, fz) -> 0 si l'attaque part, sinon délai en secondes avant de la retenter :
//     nouvelle attaque n° n, cible c (cristal du joueur), foyer f (cristal Rival).
//   CsrRivalEnvoyer(unité, siLoin) : envoie le soldat (vrai s'il est parti) ; siLoin = 1 → seulement s'il est à plus de
//     30 blocs du foyer (reprise après un chargement : ceux qui étaient en route repartent). Attaque d'éclaireur : un seul.
//   CsrRivalAttaqueEnCours() : 1 tant qu'une attaque est suivie (ou en attente du niveau prêt), sinon 0.
using System;
using System.Collections.Generic;
using Brix.Engine;
using Brix.Game;
using Brix.Game.Components;
using Brix.Game.AI;
using Brix.Game.AI.KnowledgeSpace;
using Brix.Game.AI.Pathfinding;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;

namespace CastleStoryRework.Rival
{
    internal static class Attaque
    {
        const float IntervalleSuivi = 2f, IntervalleJournal = 30f;
        const float RayonArrivee = 15f, RayonRelais = 6f, RayonFoyerReprise = 30f;
        const float DelaiRelance = 6f, DelaiSansProgres = 30f, ProgresMin = 3f, PasRelais = 40f;
        const int EchecsCheminRelais = 3;
        const float DureeSuiviMax = 900f;   // au-delà, plus de suivi ni de journal (les soldats restent sur place)
        // vérification avant l'envoi : objet connu à moins de RayonCibleGardee → cible gardée ; à moins de
        // RayonRalliement → point de ralliement ; soldats comptés à moins de RayonFoyerReprise du cristal rival
        const float RayonCibleGardee = 15f, RayonRalliement = 80f;
        static readonly float[] DelaisReessai = { 60f, 120f, 240f, 480f, 900f };

        sealed class Soldat
        {
            public Labor labor;
            public float meilleure, dernierProgres, dernierEnvoi;
            public int echecs;          // échecs de calcul de chemin depuis le dernier progrès
            public int echecsCumul;     // échecs de calcul de chemin depuis l'envoi (jamais remis à zéro)
            public int relances;
            public bool relais, relaisEssaye, arrive, sansChemin, mort;
            public Vector3 dest;
            public int etape;           // étape suivante du chemin à pied (>= nombre d'étapes : cible directe)
        }

        enum Verdict { Atteignable, Ralliement, Inaccessible, Inconnu }

        // suite d'échecs (annulations, attaques sans arrivée) : délai avant la prochaine tentative, éclaireur seul
        static int _suiteEchecs;
        static float _prochainePermise = -1f;
        static bool _eclaireur;
        static bool _versRalliement;   // attaque lancée vers un point de ralliement : une arrivée n'y prouve aucun chemin jusqu'au joueur
        static int _retours;            // soldats renvoyés chez eux (rang dans la couronne autour du cristal rival)
        static readonly HashSet<KnowledgeRegion> _regionsSoldats = new HashSet<KnowledgeRegion>();

        static readonly List<Soldat> _soldats = new List<Soldat>(32);
        static readonly Dictionary<Labor, Soldat> _parLabor = new Dictionary<Labor, Soldat>();
        static int _numero;
        static bool _actif, _arriveeNotee, _avertiChemin;
        static Vector3 _cible, _foyer;
        static float _debut, _prochainSuivi, _prochainJournal;
        static int _relaisPoses, _echecsTotal, _relancesTotal;
        static Faction _faction;    // faction rivale au lancement de l'attaque

        // reprise au chargement, différée jusqu'au niveau prêt
        static bool _enAttente;
        static int _numeroAttente;
        static Vector3 _cibleAttente, _foyerAttente;
        static readonly List<Labor> _laborsAttente = new List<Labor>(32);
        static readonly List<bool> _siLoinAttente = new List<bool>(32);

        // analyse à pied (Chemins.cs), avant l'envoi ou après une reprise
        enum Usage { Aucune, Avant, Reprise }
        enum Issue { Joueur, Ralliement, Repli, Aucune, Inconnue }
        const int BudgetAnalyse = 1500, MaxCasesAnalyse = 120000, RayonButAnalyse = 10, PasEtapes = 20;
        const float HauteurEtape = 4f;      // écart de hauteur au-delà duquel une étape n'est pas « proche » (lacets)
        const float DureeAnalyseMax = 60f, FraicheurAnalyse = 120f, AttenteAnalyse = 5f, DureeRepli = 180f;
        static readonly RechercheOrientee _rech = new RechercheOrientee();
        static Usage _usage;
        static int _analyseNumero = -1;
        static float _analyseDebut, _analyseFin = -1f;
        static Vector3 _analyseCible, _analyseFoyer;
        static readonly List<XYZ> _chemin = new List<XYZ>(512);
        static readonly List<Vector3> _etapes = new List<Vector3>(32);
        static readonly List<int> _restes = new List<int>(32);     // cases restantes depuis chaque étape jusqu'au bout du chemin
        static bool _repli;             // attaque partie vers le point atteignable le plus proche (joueur inatteignable)
        static float _premiereArrivee;

        internal static void Init(Harmony h)
        {
            try
            {
                // Task.OnPathFailed (privée, unique) : Labor.HandlePathFail n'y est appelé que hors ordre du joueur
                // (DecisionSource.User), or les soldats en attaque ont justement un ordre User.
                h.Patch(AccessTools.Method(typeof(Brix.Game.AI.Task), "OnPathFailed"),
                    postfix: new HarmonyMethod(typeof(Attaque).GetMethod("OnPathFailedPostfix")));
                Plugin.Log.LogInfo("Patch OK : Rival.Attaque (Task.OnPathFailed : échecs de chemin des soldats en attaque)");
            }
            catch (Exception e) { Plugin.Log.LogError("Rival.Attaque : patch échoué : " + e.Message); }
        }

        // Compte les échecs de chemin des seuls soldats suivis (aucun coût hors attaque : dictionnaire vide).
        public static void OnPathFailedPostfix(Labor worker)
        {
            if (!_actif || worker == null) return;
            Soldat s;
            if (_parLabor.TryGetValue(worker, out s)) { s.echecs++; s.echecsCumul++; _echecsTotal++; }
        }

        internal static bool EnCours { get { return _actif || _enAttente; } }

        // ---------- Lua ----------

        // Renvoie 0 si l'attaque part (ou est mise en attente du niveau prêt), sinon le délai avant de la retenter.
        internal static float Assaut(int numero, Vector3 cible, Vector3 foyer)
        {
            if (!NetworkServer.active) return 0f;
            if (!GameSignals.Received(GameSignals.LevelReady))
            {
                // chargement d'une partie : terrain et chemins pas encore prêts, reprise dans Tick
                ViderAttente();
                _enAttente = true;
                _numeroAttente = numero;
                _cibleAttente = cible;
                _foyerAttente = foyer;
                Plugin.Log.LogInfo("Rival : attaque n° " + numero + " en cours à la sauvegarde, reprise quand le niveau sera prêt.");
                return 0f;
            }
            // relecture : bilan de l'attaque remplacée d'abord (il peut compter un échec), avant de choisir la composition
            if (_actif && _soldats.Count > 0) Bilan("remplacée par l'attaque n° " + numero);
            float t = Time.time;
            if (_prochainePermise > t + DelaisReessai[DelaisReessai.Length - 1]) _prochainePermise = -1f;   // nouvelle session
            if (_prochainePermise > t)
            {
                float reste = Mathf.Max(30f, _prochainePermise - t);
                Plugin.Log.LogInfo("Rival : attaque n° " + numero + " repoussée de " + reste.ToString("0") + " s : la précédente n'a pas trouvé de chemin ("
                                   + _suiteEchecs + " échec(s) de suite).");
                return reste;
            }
            Faction rival = Cerveau.FactionRival;

            // analyse à pied : lancée au premier appel, le Lua rappelle toutes les 5 s jusqu'à la fin
            if (_rech.EnCours && _usage == Usage.Avant && _analyseNumero == numero) return AttenteAnalyse;
            bool fraiche = _rech.Fini && _usage == Usage.Avant && _analyseNumero == numero && t - _analyseFin <= FraicheurAnalyse
                           && (_analyseCible - cible).sqrMagnitude < 9f;
            if (!fraiche && DemarrerAnalyse(numero, rival, cible, foyer, Usage.Avant))
            {
                Plugin.Log.LogInfo("Rival : attaque n° " + numero + ", analyse du chemin à pied depuis le cristal rival jusqu'au joueur "
                                   + Texte(cible) + " (" + Distance(foyer, cible).ToString("0") + " blocs, dénivelé "
                                   + (cible.y - foyer.y).ToString("0") + ")…");
                return AttenteAnalyse;
            }
            string prefixe = "";
            if (fraiche)
            {
                _usage = Usage.Aucune;      // résultat consommé
                Vector3 dest;
                string det;
                Issue iss = Conclure(rival, cible, foyer, out dest, out det);
                _rech.Compacter();          // résultat lu : mémoire rendue après une grosse recherche
                if (iss == Issue.Joueur || iss == Issue.Ralliement || iss == Issue.Repli)
                {
                    _eclaireur = false;     // chemin vérifié case par case : toute l'attaque part
                    if (iss == Issue.Repli)
                    {
                        float d = Echec();
                        Plugin.Log.LogWarning("Rival : attaque n° " + numero + " : " + det + " ; repli : les soldats vont au point atteignable le plus proche "
                                              + Texte(dest) + ", à " + Distance(dest, cible).ToString("0") + " blocs du cristal du joueur, y restent "
                                              + DureeRepli.ToString("0") + " s puis rentrent (attaque suivante dans " + d.ToString("0") + " s au plus tôt).");
                    }
                    else
                        Plugin.Log.LogInfo("Rival : attaque n° " + numero + ", vérification du chemin à pied : " + det + ".");
                    Lancer(numero, rival, dest, foyer);
                    _versRalliement = iss != Issue.Joueur;
                    _repli = iss == Issue.Repli;
                    return 0f;
                }
                if (iss == Issue.Aucune)
                {
                    _etapes.Clear(); _restes.Clear();
                    float d = Echec();
                    Plugin.Log.LogWarning("Rival : attaque n° " + numero + " annulée, ne peut pas sortir : " + det
                                          + (Plugin.RepliInatteignable.Value ? "" : " (repli désactivé : RepliSiInatteignable = false)")
                                          + " ; nouvel essai dans " + d.ToString("0") + " s (" + _suiteEchecs + " échec(s) de suite).");
                    return d;
                }
                prefixe = det + " ; ";      // Inconnue : vérification par régions, comme avant
            }
            _etapes.Clear(); _restes.Clear();
            Vector3 retenue;
            string detail;
            Verdict v = Verifier(rival, cible, foyer, out retenue, out detail);
            detail = prefixe + detail;
            if (v == Verdict.Inaccessible)
            {
                float d = Echec();
                Plugin.Log.LogWarning("Rival : attaque n° " + numero + " annulée, aucune cible atteignable depuis le cristal rival (" + detail
                                      + ") ; nouvel essai dans " + d.ToString("0") + " s (" + _suiteEchecs + " échec(s) de suite).");
                return d;
            }
            _eclaireur = _suiteEchecs > 0;
            Plugin.Log.LogInfo("Rival : attaque n° " + numero + ", vérification du chemin : " + detail
                               + (_eclaireur ? " ; après " + _suiteEchecs + " échec(s), un seul soldat part en éclaireur." : "."));
            Lancer(numero, rival, v == Verdict.Ralliement ? retenue : cible, foyer);
            _versRalliement = v == Verdict.Ralliement;
            _repli = false;
            return 0f;
        }

        // Échec d'attaque (annulée, ou partie sans aucune arrivée) : délai doublé avant la suivante.
        static float Echec()
        {
            _suiteEchecs++;
            float d = DelaisReessai[Mathf.Clamp(_suiteEchecs - 1, 0, DelaisReessai.Length - 1)];
            _prochainePermise = Time.time + d;
            return d;
        }

        static void Lancer(int numero, Faction rival, Vector3 cible, Vector3 foyer)
        {
            if (_actif && _soldats.Count > 0) Bilan("remplacée par l'attaque n° " + numero);
            _soldats.Clear();
            _parLabor.Clear();
            _faction = rival;
            _numero = numero;
            _cible = CaseMarchable(cible, 8);
            _foyer = foyer;
            _retours = 0;
            _actif = true;
            _arriveeNotee = _avertiChemin = _repli = false;
            _premiereArrivee = 0f;
            _relaisPoses = _echecsTotal = _relancesTotal = 0;
            float t = Time.time;
            _debut = t;
            _prochainSuivi = t + IntervalleSuivi;
            _prochainJournal = t + IntervalleJournal;
            Plugin.Log.LogInfo("Rival : attaque n° " + numero + ", cible " + Texte(_cible) + " à " + Distance(foyer, _cible).ToString("0")
                               + " blocs du cristal rival (dénivelé " + (_cible.y - foyer.y).ToString("0") + ").");
        }

        internal static bool Envoyer(Component unite, bool siLoin)
        {
            if (unite == null || !NetworkServer.active) return false;
            if (_enAttente)
            {
                Labor la = unite.GetComponent<Labor>();
                if (la == null) return false;
                _laborsAttente.Add(la);
                _siLoinAttente.Add(siLoin);
                return true;
            }
            if (!_actif) return false;
            return EnvoyerLabor(unite.GetComponent<Labor>(), siLoin);
        }

        static bool EnvoyerLabor(Labor l, bool siLoin)
        {
            if (Mort(l)) return false;
            Vector3 p = l.transform.position;
            if (siLoin && Distance(p, _foyer) <= RayonFoyerReprise) return false;
            Soldat s;
            if (!_parLabor.TryGetValue(l, out s))
            {
                if (_eclaireur && _soldats.Count >= 1) return false;   // après un échec : un seul soldat part
                s = new Soldat { labor = l };
                _parLabor[l] = s;
                _soldats.Add(s);
            }
            float t = Time.time;
            s.meilleure = Distance(p, _cible);
            s.dernierProgres = t;
            s.relais = s.relaisEssaye = s.arrive = s.sansChemin = s.mort = false;
            s.echecs = s.echecsCumul = 0;
            s.etape = siLoin ? EtapeProche(p, 0) : 0;      // au départ du foyer : première étape du chemin
            s.meilleure = Reste(s, p);
            return Ordonner(s, Destination(s), t);
        }

        static bool Ordonner(Soldat s, Vector3 dest, float t)
        {
            s.dest = dest;
            s.dernierEnvoi = t;
            try
            {
                s.labor.AssignToIdle();     // quitte la garnison, comme l'ordre du joueur
                Order.Combat.MoveAttack.Send(s.labor, new SpaceLocation(dest), Labor.DecisionSource.User);
                return true;
            }
            catch (Exception e) { Cerveau.Avertir("ordre d'attaque", e); return false; }
        }

        // ---------- vérification avant l'envoi ----------

        // Régions de chemin du jeu (Knowledge) : régions des soldats rivaux près de leur cristal, puis objet connu de ces
        // régions le plus proche de la cible, et Bricktron du joueur de ces régions le plus proche de la cible.
        // Un seul parcours du dictionnaire par passe, une fois par attaque (aucun coût en dehors).
        static Verdict Verifier(Faction rival, Vector3 cible, Vector3 foyer, out Vector3 retenue, out string detail)
        {
            retenue = cible;
            detail = "";
            try
            {
                Knowledge k = Knowledge.Instance;
                Dictionary<GameObject, List<KnowledgeRegion>> regionsDe = k == null || k.knowledgeUpdater == null ? null : k.knowledgeUpdater.RegionsOf;
                if (regionsDe == null || regionsDe.Count == 0) { detail = "régions de chemin pas encore calculées, envoi sans vérification"; return Verdict.Inconnu; }
                _regionsSoldats.Clear();
                int soldats = 0;
                foreach (KeyValuePair<GameObject, List<KnowledgeRegion>> kv in regionsDe)
                {
                    GameObject go = kv.Key;
                    if (go == null || kv.Value == null || kv.Value.Count == 0) continue;
                    if (Distance(go.transform.position, foyer) > RayonFoyerReprise) continue;
                    Labor l = go.GetComponent<Labor>();
                    if (l == null || l.faction != rival || !EstSoldat(l)) continue;
                    soldats++;
                    for (int i = 0; i < kv.Value.Count; i++) if (kv.Value[i] != null) _regionsSoldats.Add(kv.Value[i]);
                }
                if (_regionsSoldats.Count == 0) { detail = "aucun soldat rival dans une région de chemin connue, envoi sans vérification"; return Verdict.Inconnu; }

                GameObject proche = null, joueur = null;
                float dProche = float.MaxValue, dJoueur = float.MaxValue;
                foreach (KeyValuePair<GameObject, List<KnowledgeRegion>> kv in regionsDe)
                {
                    GameObject go = kv.Key;
                    if (go == null || kv.Value == null || !Partage(kv.Value)) continue;
                    float d = Distance(go.transform.position, cible);
                    if (d >= dProche && d >= dJoueur) continue;
                    if (d < dProche) { dProche = d; proche = go; }
                    if (d < dJoueur)
                    {
                        Labor l = go.GetComponent<Labor>();
                        if (l != null && l.faction != null && l.faction != rival && !l.faction.isAI) { dJoueur = d; joueur = go; }
                    }
                }
                string base_ = soldats + " soldat(s) dans " + _regionsSoldats.Count + " région(s)";
                if (proche != null && dProche <= RayonCibleGardee)
                {
                    detail = base_ + ", objet atteignable à " + dProche.ToString("0") + " blocs de la cible : cible gardée";
                    return Verdict.Atteignable;
                }
                if (proche != null && dProche <= RayonRalliement)
                {
                    retenue = proche.transform.position;
                    detail = base_ + ", cible hors d'atteinte : ralliement sur « " + proche.name + " » " + Texte(retenue) + ", à "
                             + dProche.ToString("0") + " blocs de la cible";
                    return Verdict.Ralliement;
                }
                if (joueur != null)
                {
                    retenue = joueur.transform.position;
                    detail = base_ + ", cible hors d'atteinte : ralliement sur le Bricktron du joueur « " + joueur.name + " » "
                             + Texte(retenue) + ", à " + dJoueur.ToString("0") + " blocs de la cible";
                    return Verdict.Ralliement;
                }
                detail = base_ + ", objet atteignable le plus proche de la cible "
                         + (proche == null ? "aucun" : "à " + dProche.ToString("0") + " blocs") + ", aucun Bricktron du joueur atteignable";
                return Verdict.Inaccessible;
            }
            catch (Exception e)
            {
                Cerveau.Avertir("vérification du chemin", e);
                detail = "vérification impossible (" + e.GetType().Name + "), envoi sans vérification";
                return Verdict.Inconnu;
            }
            finally { _regionsSoldats.Clear(); }
        }

        static bool Partage(List<KnowledgeRegion> regions)
        {
            for (int i = 0; i < regions.Count; i++)
                if (regions[i] != null && _regionsSoldats.Contains(regions[i])) return true;
            return false;
        }

        static bool EstSoldat(Labor l)
        {
            if (l.Occupation == null) return false;
            Occupation.Job j = l.Occupation.CurrentJob;
            return j == Occupation.Job.Knight || j == Occupation.Job.Archer;
        }

        // ---------- analyse à pied ----------

        static bool DemarrerAnalyse(int numero, Faction rival, Vector3 cible, Vector3 foyer, Usage usage)
        {
            try
            {
                XYZ dep;
                if (!RechercheOrientee.CaseDepart(foyer, 3, 6, out dep)) return false;
                bool grimpe;
                _rech.Reference = SoldatReference(rival, foyer, out grimpe);
                if (!_rech.DemarrerVersBut(dep, XYZ.FromVector3(cible), RayonButAnalyse, MaxCasesAnalyse, grimpe)) return false;
                _usage = usage;
                _analyseNumero = numero;
                _analyseDebut = Time.time;
                _analyseFin = -1f;
                _analyseCible = cible;
                _analyseFoyer = foyer;
                return true;
            }
            catch (Exception e) { Cerveau.Avertir("analyse du chemin à pied", e); return false; }
        }

        // Bricktron rival de référence pour la recherche à pied : un soldat près de pres de préférence, sinon le Bricktron
        // rival le plus proche ; null si aucun (obstacles alors ignorés). Les portes vues comme obstacles pour lui (celles
        // du joueur) décident des cases traversables (SearchPathRequest.HasBlockerAt). grimpe : CanClimb du soldat trouvé
        // (rien en main, ou métier qui grimpe chargé), sinon vrai (un soldat n'a rien en main).
        internal static GameObject SoldatReference(Faction rival, Vector3 pres, out bool grimpe)
        {
            grimpe = true;
            if (rival == null) return null;
            Labor[] tous = UnityEngine.Object.FindObjectsOfType<Labor>();
            Labor proche = null;
            float dMin = float.MaxValue;
            for (int i = 0; i < tous.Length; i++)
            {
                Labor l = tous[i];
                if (l == null || l.faction != rival) continue;
                GameObject go = l.gameObject;
                if (go.IsNullOrReleased() || !go.activeInHierarchy) continue;
                float d = Distance(l.transform.position, pres);
                if (EstSoldat(l) && l.interaction != null && d <= RayonFoyerReprise)
                {
                    grimpe = l.interaction.CanClimb();
                    return go;
                }
                if (d < dMin) { dMin = d; proche = l; }
            }
            return proche != null ? proche.gameObject : null;
        }

        // Tranche d'analyse par image ; fin : décision différée (Avant : au prochain appel du Lua) ou immédiate (Reprise).
        static void AvancerAnalyse(float t)
        {
            if (!NetworkServer.active) { _rech.Vider(); _usage = Usage.Aucune; _analyseNumero = -1; return; }
            if (t - _analyseDebut > DureeAnalyseMax) _rech.Interrompre();
            else if (!_rech.Avancer(BudgetAnalyse)) return;
            _analyseFin = t;
            if (_usage == Usage.Reprise) { _usage = Usage.Aucune; FinReprise(); }
        }

        // Lecture du résultat de l'analyse : chemin et étapes (_chemin, _etapes), destination, ligne de journal.
        static Issue Conclure(Faction rival, Vector3 cible, Vector3 foyer, out Vector3 dest, out string detail)
        {
            dest = cible;
            _etapes.Clear(); _restes.Clear();
            int vues = _rech.Visites;
            if (_rech.Erreur || (!_rech.Atteint && _rech.Tronque))
            {
                detail = "analyse à pied " + (_rech.Erreur ? "en erreur" : "interrompue") + " après " + vues + " cases parcourues";
                return Issue.Inconnue;
            }
            if (_rech.Atteint)
            {
                _rech.Chemin(_rech.CleFin, _chemin);
                PoserEtapes();
                detail = "chemin trouvé, " + _chemin.Count + " cases, " + _etapes.Count + " étape(s) (" + vues + " cases parcourues)";
                return Issue.Joueur;
            }
            // recherche épuisée : aucun chemin à pied
            // « fermée » d'après cette recherche seule, mesurée à l'instant (le contrôle de la base peut dater)
            bool fermee = _rech.EloignementMax <= RivalBase.RayonBase + 3;
            XYZ meilleur = RechercheOrientee.Position(_rech.CleMeilleur);
            float auPlusPres = Distance(meilleur.ToVector3(), cible);
            if (fermee)
                detail = "base fermée : les soldats ne sortent pas de l'enceinte (" + vues + " cases parcourues, au plus loin à "
                         + _rech.EloignementMax + " blocs du cristal rival)";
            else
                detail = "joueur inatteignable à pied : aucun chemin praticable jusqu'à sa colonie (dénivelé " + (cible.y - foyer.y).ToString("0")
                         + ", " + vues + " cases parcourues, au plus près à " + auPlusPres.ToString("0") + " blocs, en " + Texte(meilleur.ToVector3()) + ")";
            if (fermee) return Issue.Aucune;

            // (a) Bricktron du joueur sur une case atteinte : vraie cible de ralliement (combat)
            Labor[] tous = UnityEngine.Object.FindObjectsOfType<Labor>();
            float dMin = float.MaxValue;
            XYZ trouve = meilleur, c;
            string nom = null;
            for (int i = 0; i < tous.Length; i++)
            {
                Labor l = tous[i];
                if (l == null || l.faction == null || l.faction == rival || l.faction.isAI) continue;
                GameObject go = l.gameObject;
                if (go.IsNullOrReleased() || !go.activeInHierarchy) continue;
                Vector3 pos = l.transform.position;
                float d = Distance(pos, cible);
                if (d >= dMin) continue;
                if (!_rech.VuPres(XYZ.FromVector3(pos), 3, out c)) continue;
                dMin = d; trouve = c; nom = l.name;
            }
            if (nom != null)
            {
                _rech.Chemin(RechercheOrientee.Cle(trouve), _chemin);
                PoserEtapes();
                dest = trouve.ToVector3();
                detail += " ; ralliement sur le Bricktron du joueur « " + nom + " » " + Texte(dest) + ", atteignable à pied ("
                          + _chemin.Count + " cases, " + _etapes.Count + " étape(s))";
                return Issue.Ralliement;
            }
            // (b) repli sur le point atteint le plus proche du cristal du joueur
            if (!Plugin.RepliInatteignable.Value) return Issue.Aucune;
            _rech.Chemin(_rech.CleMeilleur, _chemin);
            if (_chemin.Count < PasEtapes) return Issue.Aucune;     // rien de mieux que le pied du château
            PoserEtapes();
            dest = meilleur.ToVector3();
            return Issue.Repli;
        }

        // Étapes le long de _chemin : une toutes les PasEtapes cases, plus la dernière case.
        static void PoserEtapes()
        {
            _etapes.Clear(); _restes.Clear();
            int n = _chemin.Count;
            if (n == 0) return;
            for (int i = PasEtapes; i < n - 1; i += PasEtapes)
            {
                _etapes.Add(_chemin[i].ToVector3());
                _restes.Add(n - 1 - i);
            }
            _etapes.Add(_chemin[n - 1].ToVector3());
            _restes.Add(0);
        }

        // Étape à viser depuis p : parmi les étapes proches du soldat (à moins de PasEtapes blocs, presque à la même
        // hauteur : sur une rampe en lacets, l'étape du lacet du dessus ne compte pas), la plus avancée (plus petit reste) ;
        // aucune proche : on garde courante.
        static int EtapeProche(Vector3 p, int courante)
        {
            int best = -1, min = int.MaxValue;
            for (int i = 0; i < _etapes.Count; i++)
            {
                if (!EtapeVoisine(p, _etapes[i], PasEtapes)) continue;
                if (_restes[i] < min) { min = _restes[i]; best = i; }
            }
            return best >= 0 ? best : courante;
        }

        static bool EtapeVoisine(Vector3 p, Vector3 e, float rayon)
        {
            return Mathf.Abs(p.y - e.y) <= HauteurEtape && Distance(p, e) <= rayon;
        }

        static Vector3 Destination(Soldat s)
        {
            if (s.relais) return s.dest;
            return s.etape < _etapes.Count ? _etapes[s.etape] : _cible;
        }

        // Longueur restante estimée jusqu'à la cible (mesure du progrès).
        static float Reste(Soldat s, Vector3 p)
        {
            if (s.etape < _etapes.Count) return Distance(p, _etapes[s.etape]) + _restes[s.etape];
            return Distance(p, _cible);
        }

        // Fin de l'analyse d'une attaque reprise après chargement : étapes posées et ordres redonnés, ou rappel.
        static void FinReprise()
        {
            if (!_actif || _numero != _analyseNumero) return;
            Vector3 dest;
            string det;
            Issue iss = Conclure(_faction, _analyseCible, _analyseFoyer, out dest, out det);
            _rech.Compacter();
            if (iss == Issue.Inconnue) { Plugin.Log.LogInfo("Rival : attaque n° " + _numero + " reprise : " + det + ", soldats laissés en route."); return; }
            if (iss == Issue.Aucune)
            {
                // échec compté ici ; _repli / _versRalliement : Bilan ne recompte pas et ne remet pas la suite à zéro
                float d = Echec();
                _repli = true;
                _versRalliement = true;
                Plugin.Log.LogWarning("Rival : attaque n° " + _numero + " reprise, ne peut pas aboutir : " + det + " ; attaque suivante dans "
                                      + d.ToString("0") + " s au plus tôt (" + _suiteEchecs + " échec(s) de suite).");
                Bilan("arrêtée (" + (det.StartsWith("base fermée") ? "base fermée" : "joueur inatteignable à pied") + "), soldats rappelés");
                return;
            }
            _cible = iss == Issue.Joueur ? CaseMarchable(dest, 8) : dest;   // Joueur : dest = cristal (plein), case marchable voisine
            _versRalliement = iss != Issue.Joueur;
            _repli = iss == Issue.Repli;
            if (_repli) Echec();
            float t = Time.time;
            int n = 0;
            for (int i = 0; i < _soldats.Count; i++)
            {
                Soldat s = _soldats[i];
                if (s.mort || s.sansChemin || Mort(s.labor)) continue;
                Vector3 p = s.labor.transform.position;
                s.relais = false;
                s.etape = EtapeProche(p, 0);
                s.meilleure = Reste(s, p);
                s.dernierProgres = t;
                s.echecs = 0;
                if (Ordonner(s, Destination(s), t)) n++;
            }
            Plugin.Log.LogInfo("Rival : attaque n° " + _numero + " reprise, chemin à pied : " + det
                               + (_repli ? " ; repli sur " + Texte(dest) : "") + " ; " + n + " soldat(s) remis en route.");
        }

        // ---------- suivi ----------

        internal static void Tick()
        {
            if (_enAttente) Reprendre();
            float t = Time.time;
            if (_rech.EnCours && _usage != Usage.Aucune) AvancerAnalyse(t);
            if (!_actif) return;
            if (t < _prochainSuivi) return;
            _prochainSuivi = t + IntervalleSuivi;
            if (!NetworkServer.active) { Arreter(); return; }
            try { Suivre(t); }
            catch (Exception e) { Cerveau.Avertir("suivi d'attaque", e); }
        }

        // fin de partie, Rival vaincu ou nouvelle partie : plus de suivi ni de reprise en attente
        internal static void Arreter()
        {
            Fin();
            ViderAttente();
            _suiteEchecs = 0;
            _prochainePermise = -1f;
            _eclaireur = false;
            _rech.Vider();
            _usage = Usage.Aucune;
            _analyseNumero = -1;
            _etapes.Clear(); _restes.Clear(); _chemin.Clear();
        }

        // fin de l'attaque suivie (la reprise en attente, elle, est gardée : Reprendre → Assaut → Bilan)
        static void Fin()
        {
            _actif = false;
            _soldats.Clear();
            _parLabor.Clear();
            _faction = null;
        }

        static void ViderAttente()
        {
            _enAttente = false;
            _laborsAttente.Clear();
            _siLoinAttente.Clear();
        }

        // Reprise différée d'une attaque chargée : au niveau prêt, l'attaque est relancée et les soldats notés renvoyés.
        static void Reprendre()
        {
            if (!NetworkServer.active) { ViderAttente(); return; }
            if (!GameSignals.Received(GameSignals.LevelReady)) return;
            _enAttente = false;
            _eclaireur = false;     // reprise : sans vérification ni éclaireur, les soldats en route repartent
            Lancer(_numeroAttente, Cerveau.FactionRival, _cibleAttente, _foyerAttente);
            _versRalliement = false;
            _etapes.Clear(); _restes.Clear();
            int n = 0;
            for (int i = 0; i < _laborsAttente.Count; i++)
                if (EnvoyerLabor(_laborsAttente[i], _siLoinAttente[i])) n++;
            ViderAttente();
            Plugin.Log.LogInfo("Rival : attaque n° " + _numero + " reprise après chargement, " + n + " soldat(s) renvoyé(s) ; analyse du chemin à pied en cours.");
            // les soldats repartent tout de suite ; l'analyse (quelques secondes) leur donne ensuite des étapes, ou les rappelle
            if (n > 0) DemarrerAnalyse(_numero, _faction, _cibleAttente, _foyerAttente, Usage.Reprise);
        }

        static void Suivre(float t)
        {
            int engages = 0;
            for (int i = 0; i < _soldats.Count; i++)
            {
                Soldat s = _soldats[i];
                if (s.mort || s.sansChemin) continue;
                Labor l = s.labor;
                if (Mort(l)) { s.mort = true; _parLabor.Remove(l); continue; }
                engages++;
                Vector3 p = l.transform.position;
                float d = Distance(p, _cible);
                bool enOrdre = l.Activity == Activity.Fighting;

                if (d <= RayonArrivee)
                {
                    if (!s.arrive)
                    {
                        s.arrive = true;
                        if (_premiereArrivee <= 0f) _premiereArrivee = t;
                        if (!_versRalliement)
                        {
                            _suiteEchecs = 0;       // un chemin existe jusqu'au joueur : fin de la suite d'échecs
                            _prochainePermise = -1f;
                        }
                        if (!_arriveeNotee)
                        {
                            _arriveeNotee = true;
                            Plugin.Log.LogInfo("Rival : attaque n° " + _numero + ", arrivée : premier soldat à " + d.ToString("0")
                                               + " blocs de la cible, " + (t - _debut).ToString("0") + " s après le départ.");
                        }
                    }
                    // sur place : l'ordre fini, il repart balayer les abords de la cible (combat au contact)
                    if (!enOrdre && t - s.dernierEnvoi >= DelaiRelance * 2f) { s.relais = false; Ordonner(s, _cible, t); }
                    continue;
                }

                // étape presque atteinte (moins de PasEtapes/2 blocs) : étape suivante sans s'y arrêter (progrès remis à la
                // nouvelle mesure)
                if (s.etape < _etapes.Count && EtapeVoisine(p, _etapes[s.etape], PasEtapes / 2f))
                {
                    while (s.etape < _etapes.Count && EtapeVoisine(p, _etapes[s.etape], PasEtapes / 2f)) s.etape++;
                    s.meilleure = Reste(s, p);
                    s.dernierProgres = t;
                    s.echecs = 0;
                    if (!s.relais) { Ordonner(s, Destination(s), t); continue; }
                }

                float reste = Reste(s, p);
                if (reste < s.meilleure - ProgresMin) { s.meilleure = reste; s.dernierProgres = t; s.echecs = 0; }

                // relais atteint : retour vers l'étape la plus utile, ou la cible
                if (s.relais && Distance(p, s.dest) <= RayonRelais)
                {
                    s.relais = false;
                    s.dernierProgres = t;
                    s.etape = Mathf.Max(s.etape, EtapeProche(p, s.etape));   // jamais en arrière
                    s.meilleure = Reste(s, p);
                    Ordonner(s, Destination(s), t);
                    continue;
                }

                // relais déjà essayé et 3 échecs cumulés : au prochain échec, plus de relance ni de relais
                if (s.relaisEssaye && s.echecs > 0 && s.echecsCumul >= EchecsCheminRelais)
                {
                    SansChemin(s, p, d, t);
                    engages--;
                    continue;
                }

                bool bloque = t - s.dernierProgres >= DelaiSansProgres || s.echecs >= EchecsCheminRelais;
                if (bloque)
                {
                    if (!s.relais)
                    {
                        Vector3 relais;
                        if (Relais(p, Destination(s), out relais))
                        {
                            s.relais = s.relaisEssaye = true;
                            s.dernierProgres = t;
                            s.echecs = 0;
                            _relaisPoses++;
                            Ordonner(s, relais, t);
                            continue;
                        }
                    }
                    // relais impossible ou bloqué à son tour (sans combat en cours, ou avec échecs de chemin) : abandon
                    if (!s.relais || s.echecs > 0 || !enOrdre)
                    {
                        SansChemin(s, p, d, t);
                        engages--;
                        continue;
                    }
                }

                if (!enOrdre && t - s.dernierEnvoi >= DelaiRelance)
                {
                    s.relances++;
                    _relancesTotal++;
                    Ordonner(s, Destination(s), t);
                }
            }

            if (t >= _prochainJournal) { _prochainJournal = t + IntervalleJournal; Journal(t); }
            if (engages == 0) Bilan("terminée");
            else if (_repli && _premiereArrivee > 0f && t - _premiereArrivee >= DureeRepli)
                Bilan("repli tenu " + DureeRepli.ToString("0") + " s (joueur inatteignable à pied), soldats rappelés");
            else if (t - _debut >= DureeSuiviMax) Bilan("suivie 15 min, suivi arrêté");
        }

        static void SansChemin(Soldat s, Vector3 p, float d, float t)
        {
            s.sansChemin = true;
            s.relais = false;
            if (!_avertiChemin)
            {
                _avertiChemin = true;
                Plugin.Log.LogWarning("Rival : attaque n° " + _numero + ", aucun chemin trouvé jusqu'au joueur pour " + s.labor.name
                                      + " (en " + Texte(p) + ", à " + d.ToString("0") + " blocs de la cible, " + s.echecsCumul
                                      + " échec(s) de chemin) : il rentre à son cristal.");
            }
            Ordonner(s, PointRetour(), t);
            _parLabor.Remove(s.labor);
        }

        // Case de retour du soldat suivant : couronne de 4 à 6 blocs autour du cristal rival, 12 directions décalées à
        // chaque tour (les soldats rentrés ne s'entassent plus sur la même case, au passage des ouvriers).
        static Vector3 PointRetour()
        {
            int k = _retours++;
            float angle = (k % 12) * (Mathf.PI / 6f) + (k / 12) * 0.26f;
            float rayon = 4f + (k % 3);
            Vector3 q = _foyer + new Vector3(Mathf.Cos(angle) * rayon, 0f, Mathf.Sin(angle) * rayon);
            XYZ c;
            if (Marchable(XYZ.FromVector3(q), 4, out c)) return c.ToVector3();
            return CaseMarchable(_foyer, 8);
        }

        // Relais : PasRelais blocs vers but (étape ou cible, horizontalement), à la hauteur du soldat ramenée vers celle de la cible,
        // puis case marchable la plus proche en hauteur (± 30). Faux si aucune case marchable.
        static bool Relais(Vector3 p, Vector3 but, out Vector3 relais)
        {
            Vector3 h = new Vector3(but.x - p.x, 0f, but.z - p.z);
            float n = h.magnitude;
            relais = p;
            if (n < 1f) return false;
            float pas = Mathf.Min(PasRelais, n);
            Vector3 q = p + h * (pas / n);
            q.y = p.y + Mathf.Clamp(but.y - p.y, -20f, 20f) * (pas / n);
            XYZ c;
            if (!Marchable(XYZ.FromVector3(q), 30, out c)) return false;
            relais = c.ToVector3();
            return true;
        }

        static Vector3 CaseMarchable(Vector3 v, int max)
        {
            XYZ c;
            return Marchable(XYZ.FromVector3(v), max, out c) ? c.ToVector3() : v;
        }

        // Comme PathNodeRegistry.WalkableAt(voxel, max) : 0, +1, -1, +2, -2… en hauteur ; garde la case trouvée.
        static bool Marchable(XYZ v, int max, out XYZ trouve)
        {
            trouve = v;
            try
            {
                for (int k = 0; k <= max; k = -k + (k <= 0 ? 1 : 0))
                {
                    XYZ c = v + XYZ.up * k;
                    if (PathNodeRegistry.At(c) != null) { trouve = c; return true; }
                }
            }
            catch (Exception e) { Cerveau.Avertir("case marchable", e); }
            return false;
        }

        // ---------- journal ----------

        static void Journal(float t)
        {
            int engages = 0, sans = 0, arrives = 0, morts = 0, relais = 0;
            float somme = 0f;
            for (int i = 0; i < _soldats.Count; i++)
            {
                Soldat s = _soldats[i];
                if (s.mort) { morts++; continue; }
                if (s.sansChemin) { sans++; continue; }
                engages++;
                if (s.arrive) arrives++;
                if (s.relais) relais++;
                somme += Distance(s.labor.transform.position, _cible);
            }
            Plugin.Log.LogInfo("Rival : attaque n° " + _numero + ", t+" + (t - _debut).ToString("0") + " s : engagés " + engages
                               + ", distance moyenne " + (engages > 0 ? (somme / engages).ToString("0") : "-") + " blocs, sans chemin "
                               + sans + ", arrivés " + arrives + ", morts " + morts + ", en route vers un relais " + relais
                               + " (relais posés " + _relaisPoses + ", échecs de chemin " + _echecsTotal + ", relances " + _relancesTotal + ").");
        }

        static void Bilan(string etat)
        {
            int sans = 0, arrives = 0, morts = 0, rentres = 0;
            float t = Time.time;
            for (int i = 0; i < _soldats.Count; i++)
            {
                Soldat s = _soldats[i];
                if (!s.mort && Mort(s.labor)) s.mort = true;
                if (s.mort) morts++;
                else if (s.sansChemin) sans++;          // déjà renvoyé chez lui
                else if (Ordonner(s, PointRetour(), t)) rentres++;   // survivant : retour au cristal rival
                if (s.arrive) arrives++;
            }
            Plugin.Log.LogInfo("Rival : attaque n° " + _numero + " " + etat + " après " + (Time.time - _debut).ToString("0") + " s : "
                               + _soldats.Count + " soldat(s) envoyé(s), " + arrives + " arrivé(s), " + morts + " mort(s), "
                               + sans + " sans chemin, " + rentres + " renvoyé(s) au cristal rival.");
            if (arrives == 0 && sans > 0 && !_repli)
            {
                float d = Echec();
                Plugin.Log.LogWarning("Rival : attaque n° " + _numero + " sans aucune arrivée (" + _suiteEchecs
                                      + " échec(s) de suite) : prochaine attaque dans " + d.ToString("0")
                                      + " s au plus tôt, avec un seul soldat en éclaireur.");
            }
            else if (sans == 0 && _suiteEchecs > 0 && !_versRalliement)
            {
                // relecture : aucun soldat « sans chemin » (l'éclaireur a trouvé une route, même s'il est mort en chemin) :
                // fin de la suite d'échecs, sinon toutes les attaques suivantes ne partiraient qu'avec un seul soldat
                _suiteEchecs = 0;
                _prochainePermise = -1f;
                Plugin.Log.LogInfo("Rival : attaque n° " + _numero + " : aucun soldat sans chemin, la prochaine attaque repart au complet.");
            }
            Fin();
        }

        // ---------- outils ----------

        // mort, recyclé par le pool d'objets, inactif ou passé à une autre faction : plus aucun ordre
        static bool Mort(Labor l)
        {
            if (l == null) return true;
            GameObject go = l.gameObject;
            return go.IsNullOrReleased() || !go.activeInHierarchy || l.faction != _faction;
        }

        static float Distance(Vector3 a, Vector3 b) { return (a - b).magnitude; }

        static string Texte(Vector3 v)
        {
            return "(" + Mathf.RoundToInt(v.x) + ", " + Mathf.RoundToInt(v.y) + ", " + Mathf.RoundToInt(v.z) + ")";
        }
    }
}

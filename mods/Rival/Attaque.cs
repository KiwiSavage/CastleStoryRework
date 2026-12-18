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
            Vector3 retenue;
            string detail;
            Verdict v = Verifier(rival, cible, foyer, out retenue, out detail);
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
            _arriveeNotee = _avertiChemin = false;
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
            return Ordonner(s, _cible, t);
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

        // ---------- suivi ----------

        internal static void Tick()
        {
            if (_enAttente) Reprendre();
            if (!_actif) return;
            float t = Time.time;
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
            int n = 0;
            for (int i = 0; i < _laborsAttente.Count; i++)
                if (EnvoyerLabor(_laborsAttente[i], _siLoinAttente[i])) n++;
            ViderAttente();
            Plugin.Log.LogInfo("Rival : attaque n° " + _numero + " reprise après chargement, " + n + " soldat(s) renvoyé(s).");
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

                if (d < s.meilleure - ProgresMin) { s.meilleure = d; s.dernierProgres = t; s.echecs = 0; }

                // relais atteint : retour vers la cible
                if (s.relais && Distance(p, s.dest) <= RayonRelais)
                {
                    s.relais = false;
                    s.dernierProgres = t;
                    Ordonner(s, _cible, t);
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
                        if (Relais(p, out relais))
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
                    Ordonner(s, s.relais ? s.dest : _cible, t);
                }
            }

            if (t >= _prochainJournal) { _prochainJournal = t + IntervalleJournal; Journal(t); }
            if (engages == 0) Bilan("terminée");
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

        // Relais : PasRelais blocs vers la cible (horizontalement), à la hauteur du soldat ramenée vers celle de la cible,
        // puis case marchable la plus proche en hauteur (± 30). Faux si aucune case marchable.
        static bool Relais(Vector3 p, out Vector3 relais)
        {
            Vector3 h = new Vector3(_cible.x - p.x, 0f, _cible.z - p.z);
            float n = h.magnitude;
            relais = p;
            if (n < 1f) return false;
            float pas = Mathf.Min(PasRelais, n);
            Vector3 q = p + h * (pas / n);
            q.y = p.y + Mathf.Clamp(_cible.y - p.y, -20f, 20f) * (pas / n);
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
            if (arrives == 0 && sans > 0)
            {
                float d = Echec();
                Plugin.Log.LogWarning("Rival : attaque n° " + _numero + " sans aucune arrivée (" + _suiteEchecs
                                      + " échec(s) de suite) : prochaine attaque dans " + d.ToString("0")
                                      + " s au plus tôt, avec un seul soldat en éclaireur.");
            }
            else if (sans == 0 && _suiteEchecs > 0)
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

// 0.1.2 (fiche docs/design/rails-wagons.md) : le wagon, sa conduite et sa roue.
//
// Le wagon est une copie de palette (voir Rails.Creer) : un contenant sauvegardé avec son contenu. Il s'accroche à une
// voie quand il est à moins de 1,6 m de sa ligne (on le pose à côté d'un rail : deux objets ne partagent pas une case).
// Il ne reçoit des objets qu'en attente au départ de la voie (ailleurs, Rails.Fermes le ferme au rangement) ; les
// porteurs qui passent y déposent leurs blocs (postfix de Labor.BestRecepteurToStore).
// Départ au seuil (SeuilWagon objets), après DelaiDepart s sans dépôt, plein, ou sur ordre « Partir maintenant » :
// un ouvrier libre vient le pousser ; le wagon avance seul sur la ligne de la voie, à 1,3 m/s × VitessePoussee, tant que
// le pousseur reste à moins de 3 m (il marche devant lui, ordres de marche du jeu). Au bout, il le vide dans le
// stockage le plus proche (à moins de DistanceStockage cases), puis le ramène vide.
// Tout est décidé par l'hôte ; la position est diffusée aux invités par BrouetteNet (message n° 9431).
// Non sauvegardé : le trajet en cours et « attendre qu'il soit plein » (au chargement, le wagon reprend en attente là
// où il est, avec son contenu).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Brix.Game.AI;
using Brix.Game.AI.KnowledgeSpace;
using Brix.Game.Components;
using Brix.Game.Semantique;
using HarmonyLib;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Logistique
{
    public class WagonCsr : MonoBehaviour
    {
        internal enum Etat { Inerte, Attente, VaPousser, Roule, Decharge }

        public static readonly HashSet<WagonCsr> Tous = new HashSet<WagonCsr>();
        static int _prochainNum = 1;

        // réseau (BrouetteNet) : position reçue de l'hôte
        [NonSerialized] public Vector3 netPos;
        [NonSerialized] public Quaternion netRot = Quaternion.identity;
        [NonSerialized] public float netTime;

        [NonSerialized] internal int num, recId;
        [NonSerialized] internal Recepteur rec;
        [NonSerialized] internal Etat etat = Etat.Inerte;
        [NonSerialized] internal Voie voie;
        [NonSerialized] internal float s, cible;
        [NonSerialized] internal Labor pousseur;
        [NonSerialized] internal float depuis, reprise, dernierDepot, prochainAccroche, prochainOrdre, prochainPlace, prochainChoix;
        [NonSerialized] internal float marqueS, marqueT;   // progrès (abandon après 20 s sans avancer)
        [NonSerialized] internal int dernierCompte = -1, phase, charges;
        [NonSerialized] internal bool attendrePlein, partir, vider, avertiHorsRail, ouvert, roule;
        [NonSerialized] internal float active;
        [NonSerialized] internal Vector3 baseLocale = new Vector3(0f, -0.5f, 0f);

        void Awake()
        {
            BoxCollider bc = GetComponent<BoxCollider>();
            if (bc != null) baseLocale = new Vector3(bc.center.x, bc.center.y - bc.size.y * 0.5f, bc.center.z);
        }

        void OnEnable()
        {
            Tous.Add(this);
            if (num == 0) num = _prochainNum++;
            // relecture : instance réutilisée par le pool, aucun état du trajet précédent
            attendrePlein = partir = vider = avertiHorsRail = roule = false;
            dernierCompte = -1; phase = 0; charges = 0;
            s = cible = 0f; reprise = prochainAccroche = prochainOrdre = prochainPlace = prochainChoix = dernierDepot = 0f;
            marqueS = marqueT = 0f; voie = null; pousseur = null; etat = Etat.Inerte;
            rec = GetComponent<Recepteur>();
            recId = rec == null ? 0 : rec.GetInstanceID();
            if (recId != 0) { Rails.Fermes.Add(recId); Rails.Proteges.Add(recId); }   // fermé jusqu'à ce que la conduite l'ouvre
            ouvert = false;
            active = Time.timeSinceLevelLoad;
            depuis = Time.time;
            try { if (rec != null && !rec.AcceptMultipleResourceType) rec.AcceptMultipleResourceType = true; } catch { }
        }

        void OnDisable()
        {
            Tous.Remove(this);
            if (recId != 0) { Rails.Fermes.Remove(recId); Rails.Proteges.Remove(recId); }
            Wagons.Liberer(this);
            voie = null; etat = Etat.Inerte; netTime = 0f;
        }

        // chez l'invité, chaque image : le wagon rejoint la position reçue
        void Update()
        {
            if (netTime <= 0f || !Brouette.IsGuest) return;
            float k = Mathf.Clamp01(Time.deltaTime * 10f);
            transform.position = Vector3.Lerp(transform.position, netPos, k);
            transform.rotation = Quaternion.Slerp(transform.rotation, netRot, k);
        }

        internal Vector3 Base { get { return transform.position + transform.rotation * Vector3.Scale(baseLocale, transform.lossyScale); } }
        internal int Compte { get { return rec == null ? 0 : rec.StoredItems.Count; } }
        internal string Nom { get { return "Wagon " + num; } }
    }

    internal static class Wagons
    {
        const float VitesseBase = 1.3f, DistPousse = 2.5f, DistSuivi = 3f, Accroche = 1.6f;
        static readonly List<WagonCsr> _liste = new List<WagonCsr>(8);
        static readonly List<WagonCsr> _ouverts = new List<WagonCsr>(4);
        static readonly Dictionary<Labor, WagonCsr> _pousseurs = new Dictionary<Labor, WagonCsr>();
        static readonly List<GameObject> _prise = new List<GameObject>(32);
        static FieldInfo _locoLabor, _tx; static MethodInfo _take;
        static float _prochainSens;
        static int _erreurs;

        internal static void Init()
        {
            _locoLabor = AccessTools.Field(typeof(Locomotion4), "Labor");
            Ouvriers.Exclus.Add(EstPousseur);   // les brouettes (et autres travaux des plugins) laissent nos pousseurs
        }

        static bool PousseurDetruit(WagonCsr w) { return !ReferenceEquals(w.pousseur, null) && w.pousseur == null; }

        // relecture : clés détruites (Bricktron mort) retirées toutes les 10 s, sans allocation
        static readonly List<Labor> _morts = new List<Labor>(4);
        static void Purger()
        {
            if (_pousseurs.Count == 0) return;
            _morts.Clear();
            foreach (KeyValuePair<Labor, WagonCsr> kv in _pousseurs)
                if (kv.Key == null || kv.Value == null || !ReferenceEquals(kv.Value.pousseur, kv.Key)) _morts.Add(kv.Key);
            for (int i = 0; i < _morts.Count; i++) _pousseurs.Remove(_morts[i]);
            _morts.Clear();
        }

        internal static bool EstPousseur(Labor l) { return _pousseurs.Count > 0 && l != null && _pousseurs.ContainsKey(l); }

        internal static void Erreur(string quoi, Exception e)
        {
            if (_erreurs++ < 10) Plugin.Log.LogWarning("[Rails] wagons (" + quoi + ") : " + e);
        }

        static int Capacite { get { return Plugin.CapaciteWagon == null ? 24 : Plugin.CapaciteWagon.Value; } }
        static int Seuil { get { return Plugin.SeuilWagon == null ? 16 : Plugin.SeuilWagon.Value; } }
        static float Delai { get { return Plugin.DelaiDepart == null ? 30f : Plugin.DelaiDepart.Value; } }
        static float Vitesse { get { return VitesseBase * (Plugin.VitessePoussee == null ? 1.2f : Plugin.VitessePoussee.Value); } }
        static int Portee { get { return Plugin.DistanceStockage == null ? 12 : Plugin.DistanceStockage.Value; } }

        static string Txt(Vector3 p) { return "(" + p.x.ToString("0") + "," + p.y.ToString("0") + "," + p.z.ToString("0") + ")"; }

        // ================================================================ chaque image (Rails.Tick)
        internal static void Tick()
        {
            _ouverts.Clear();
            if (WagonCsr.Tous.Count == 0) return;
            _liste.Clear();
            foreach (WagonCsr w in WagonCsr.Tous) _liste.Add(w);
            bool hote = !Brouette.IsGuest;
            float now = Time.time;
            for (int i = 0; i < _liste.Count; i++)
            {
                WagonCsr w = _liste[i];
                if (w == null || !w.isActiveAndEnabled) continue;
                try
                {
                    if (hote) Conduire(w, now);
                    bool ouvert = hote && Rails.Actif && w.etat == WagonCsr.Etat.Attente && w.voie != null && w.s <= 0.05f
                                  && w.rec != null && w.Compte < Capacite && !w.rec.IsFull();
                    if (ouvert != w.ouvert)
                    {
                        w.ouvert = ouvert;
                        if (ouvert) Rails.Fermes.Remove(w.recId); else if (w.recId != 0) Rails.Fermes.Add(w.recId);
                    }
                    if (ouvert) _ouverts.Add(w);
                    if (w.recId != 0)
                    {
                        if (Rails.Actif && w.etat != WagonCsr.Etat.Decharge) Rails.Proteges.Add(w.recId);
                        else Rails.Proteges.Remove(w.recId);
                    }
                }
                catch (Exception e) { Erreur(w.Nom, e); }
            }
            if (hote && now >= _prochainSens) { _prochainSens = now + 10f; Sens(); Purger(); }
        }

        // ================================================================ accroche à une voie
        static bool Accrocher(WagonCsr w, float now)
        {
            if (now < w.prochainAccroche) return false;
            w.prochainAccroche = now + 1f;
            Vector3 b = w.Base;
            Voie best = null; float bs = 0f, bd = Accroche;
            foreach (Voie v in Rails.Voies)
            {
                float d, s = v.Projeter(b, out d);
                if (d < bd) { bd = d; best = v; bs = s; }
            }
            if (best == null)
            {
                if (!w.avertiHorsRail && w.active > 30f && Time.timeSinceLevelLoad - w.active > 3f)
                {
                    w.avertiHorsRail = true;
                    BrouetteBandeau.Message("Le wagon doit être posé sur un rail.", "The cart must be placed on a rail.");
                    Plugin.Log.LogInfo("[Rails] " + w.Nom + " posé hors des rails en " + Txt(b) + " : immobile tant qu'il n'est pas à côté d'une voie (rail isolé ou voie invalide ?).");
                }
                return false;
            }
            w.voie = best; w.s = bs; w.cible = bs;
            w.etat = WagonCsr.Etat.Attente; w.depuis = now;
            Poser(w, true);
            Plugin.Log.LogInfo("[Rails] " + w.Nom + " sur la voie " + best.Id + " (" + bs.ToString("0.0") + " m sur " + best.Longueur.ToString("0.0") + " m).");
            return true;
        }

        // place le wagon à l'abscisse s ; voxel (Brouette.Place) seulement si demandé
        static void Poser(WagonCsr w, bool voxel)
        {
            Vector3 tan;
            Vector3 p = w.voie.Point(w.s, out tan);
            if (tan.sqrMagnitude < 0.0001f) tan = w.transform.forward;
            Quaternion rot = Quaternion.LookRotation(tan, Vector3.up);
            Vector3 at = p - rot * Vector3.Scale(w.baseLocale, w.transform.lossyScale);
            if (voxel) Brouette.Place(w.gameObject, at, rot);
            else { w.transform.position = at; w.transform.rotation = rot; }
        }

        // ================================================================ conduite (hôte)
        static void Conduire(WagonCsr w, float now)
        {
            if (!Rails.Actif)
            {
                if (w.pousseur != null || w.etat != WagonCsr.Etat.Inerte && w.etat != WagonCsr.Etat.Attente)
                {
                    Liberer(w);
                    if (w.voie != null) { w.etat = WagonCsr.Etat.Attente; Poser(w, true); }
                }
                return;
            }
            if (w.voie == null || w.etat == WagonCsr.Etat.Inerte)
            {
                w.voie = null;
                if (!Accrocher(w, now)) return;
            }
            int n = w.Compte;
            if (n != w.dernierCompte)
            {
                if (n > w.dernierCompte && w.dernierCompte >= 0) w.dernierDepot = now;
                if (w.dernierCompte < 0) w.dernierDepot = now;
                w.dernierCompte = n;
            }
            switch (w.etat)
            {
                case WagonCsr.Etat.Attente: Attente(w, n, now); break;
                case WagonCsr.Etat.VaPousser: VaPousser(w, now); break;
                case WagonCsr.Etat.Roule: Roule(w, now); break;
                case WagonCsr.Etat.Decharge: Decharge(w, now); break;
            }
        }

        static void Attente(WagonCsr w, int n, float now)
        {
            if (now < w.reprise) return;
            Voie v = w.voie;
            bool debut = w.s <= 0.05f, fin = w.s >= v.Longueur - 0.05f;
            if (w.vider)
            {
                w.vider = false;
                if (n > 0) { Entrer(w, WagonCsr.Etat.Decharge, now); return; }
            }
            if (debut)
            {
                int cap = Capacite, seuil = Seuil; float delai = Delai;
                bool go = n > 0 && (w.partir || n >= cap || w.rec.IsFull()
                          || (!w.attendrePlein && ((seuil > 0 && n >= seuil) || (delai > 0f && now - w.dernierDepot >= delai))));
                w.partir = false;
                if (go) Depart(w, v.Longueur, now);
                return;
            }
            w.partir = false;
            if (fin && n > 0) { Entrer(w, WagonCsr.Etat.Decharge, now); return; }
            if (now - w.depuis >= 5f) Depart(w, n > 0 ? v.Longueur : 0f, now);
        }

        static void Entrer(WagonCsr w, WagonCsr.Etat e, float now)
        {
            w.etat = e; w.depuis = now; w.phase = 0; w.prochainOrdre = 0f; w.prochainChoix = 0f; w.charges = 0;
            w.marqueS = w.s; w.marqueT = now;
        }

        static void Depart(WagonCsr w, float cible, float now)
        {
            w.cible = cible;
            Entrer(w, WagonCsr.Etat.VaPousser, now);
            if (cible > w.s) Plugin.Log.LogInfo("[Rails] " + w.Nom + " : départ (" + w.Compte + " objets), voie " + w.voie.Id + ", " + (cible - w.s).ToString("0.0") + " m.");
            else Plugin.Log.LogInfo("[Rails] " + w.Nom + " : retour, voie " + w.voie.Id + ", " + (w.s - cible).ToString("0.0") + " m.");
        }

        // un ouvrier libre (de préférence inoccupé les 20 premières secondes)
        static bool Choisir(WagonCsr w, float now)
        {
            if (PousseurDetruit(w)) Liberer(w);
            if (w.pousseur != null) return true;
            if (now < w.prochainChoix) return false;
            w.prochainChoix = now + 2f;
            if (!Brouette.Deplacer.PeutMarcher) return false;
            bool inoccupe = now - w.depuis < 20f;
            Vector3 p = w.transform.position;
            Labor best = null; float bd = 60f;
            foreach (Labor l in Brouette.Travailleurs)
            {
                if (l == null || !l.isActiveAndEnabled || w.rec == null || l.faction != w.rec.faction) continue;
                float d = Vector3.Distance(l.transform.position, p);
                if (d >= bd) continue;
                if (!Brouette.EstOuvrier(l) || Brouette.OrdreJoueur(l) || Brouette.Carrying(l) || Brouette.OwnedBy(l) != null) continue;
                if (Brouette.CurrentAction(l) != null) continue;
                if (inoccupe && !Brouette.Deplacer.IsIdleProject(Brouette.Deplacer.Projet(l))) continue;
                if (Brouette.TientPosition(l, "[Rails]")) continue;   // 0.2.2 : « Tenir sa position » (projet d'inactivité, mais pas libre ; testé en dernier : journal)
                bd = d; best = l;
            }
            if (best == null) return false;
            w.pousseur = best;
            _pousseurs[best] = w;
            w.prochainOrdre = 0f;
            Plugin.Log.LogInfo("[Rails] " + w.Nom + " : " + best.name + " vient " + (w.etat == WagonCsr.Etat.Decharge ? "le vider" : "le pousser") + " (" + bd.ToString("0") + " m).");
            return true;
        }

        static bool PousseurValide(Labor l)
        {
            if (l == null || !l.isActiveAndEnabled) return false;
            Profession pr = l.Profession;
            return pr != null && pr.IsWorker() && !Brouette.OrdreJoueur(l) && !Brouette.TientPosition(l, "[Rails]");   // 0.2.2 : position tenue : pousseur libéré
        }

        static void VaPousser(WagonCsr w, float now)
        {
            if (w.pousseur != null && !PousseurValide(w.pousseur)) Liberer(w);
            if (now - w.depuis > 60f)
            {
                if (Brouette.Jrn("wagon-sans-pousseur", 20)) Plugin.Log.LogInfo("[Rails] " + w.Nom + " : personne n'est venu le pousser en 60 s, nouvel essai dans 15 s.");
                Liberer(w); Attendre(w, now, 15f);
                return;
            }
            if (!Choisir(w, now)) return;
            Labor l = w.pousseur;
            Vector3 lp = l.transform.position, wp = w.transform.position;
            if (Vector3.Distance(lp, wp) <= DistPousse)
            {
                Entrer(w, WagonCsr.Etat.Roule, now);
                Brouette.Speed(l, true);
                Brouette.Sound(w.gameObject, "Catapult_Move");
                w.roule = true;
                return;
            }
            if (now >= w.prochainOrdre)
            {
                w.prochainOrdre = now + 4f;
                Brouette.Deplacer.MoveTo(l, wp - (w.cible > w.s ? 1f : -1f) * w.transform.forward * 1.2f);
            }
        }

        static void Roule(WagonCsr w, float now)
        {
            Labor l = w.pousseur;
            if (!PousseurValide(l))
            {
                if (Brouette.Jrn("wagon-pousseur-parti", 20)) Plugin.Log.LogInfo("[Rails] " + w.Nom + " : arrêt, le pousseur est parti (ordre du joueur, métier changé ou disparu).");
                Liberer(w); Attendre(w, now, 15f); Poser(w, true);
                return;
            }
            Voie v = w.voie;
            float dir = w.cible >= w.s ? 1f : -1f;
            Vector3 lp = l.transform.position, wp = w.transform.position;
            Vector3 dh = lp - wp; dh.y = 0f;
            if (dh.sqrMagnitude <= DistSuivi * DistSuivi)
            {
                float pas = Vitesse * Time.deltaTime;
                float rest = Mathf.Abs(w.cible - w.s);
                w.s = rest <= pas ? w.cible : w.s + dir * pas;
                Poser(w, false);
                if (!w.roule) { w.roule = true; Brouette.Sound(w.gameObject, "Catapult_Move"); }
            }
            else if (w.roule) { w.roule = false; Brouette.Sound(w.gameObject, "Catapult_Stop"); }
            if (now >= w.prochainPlace) { w.prochainPlace = now + 0.5f; Poser(w, true); }
            if (Mathf.Abs(w.s - w.marqueS) >= 0.5f) { w.marqueS = w.s; w.marqueT = now; }
            if (Mathf.Abs(w.cible - w.s) < 0.001f)
            {
                w.s = w.cible;
                Poser(w, true);
                bool fin = w.s >= v.Longueur - 0.05f;
                Plugin.Log.LogInfo("[Rails] " + w.Nom + " : arrivé " + (fin ? "au bout" : "au départ") + " de la voie " + v.Id + " (" + w.Compte + " objets).");
                if (fin && w.Compte > 0)
                {
                    if (w.roule) { w.roule = false; Brouette.Sound(w.gameObject, "Catapult_Stop"); }
                    Brouette.Speed(l, false);
                    Entrer(w, WagonCsr.Etat.Decharge, now);   // le pousseur reste pour vider
                }
                else { Liberer(w); Attendre(w, now, 0f); }
                return;
            }
            if (now - w.marqueT > 20f)
            {
                if (Brouette.Jrn("wagon-bloque", 20)) Plugin.Log.LogInfo("[Rails] " + w.Nom + " : arrêt, le pousseur " + l.name + " ne suit plus depuis 20 s (chemin à pied impossible le long de la voie ?) ; nouvel essai dans 15 s.");
                Liberer(w); Attendre(w, now, 15f); Poser(w, true);
                return;
            }
            if (now >= w.prochainOrdre)
            {
                w.prochainOrdre = now + 1f;
                Vector3 tan;
                Vector3 but = v.Point(Mathf.Clamp(w.s + dir * 1.5f, 0f, v.Longueur), out tan);
                Brouette.Deplacer.MoveTo(l, but);
            }
        }

        static void Attendre(WagonCsr w, float now, float delai)
        {
            w.etat = WagonCsr.Etat.Attente; w.depuis = now;
            w.reprise = Mathf.Max(w.reprise, now + delai);
        }

        // ================================================================ déchargement
        static void Decharge(WagonCsr w, float now)
        {
            if (PousseurDetruit(w)) Liberer(w);
            int n = w.Compte;
            Labor l = w.pousseur;
            if (n == 0 && (l == null || !Brouette.Carrying(l)))
            {
                Plugin.Log.LogInfo("[Rails] " + w.Nom + " : déchargé (" + w.charges + " voyage(s)).");
                if (w.s > 0.05f && PousseurValide(l))
                {
                    w.cible = 0f;
                    Entrer(w, WagonCsr.Etat.VaPousser, now);
                    Plugin.Log.LogInfo("[Rails] " + w.Nom + " : retour, voie " + w.voie.Id + ", " + w.s.ToString("0.0") + " m.");
                }
                else { Liberer(w); Attendre(w, now, w.s > 0.05f ? 5f : 0f); }
                return;
            }
            if (l != null && !PousseurValide(l)) { Liberer(w); l = null; }
            if (l == null)
            {
                if (now - w.depuis > 60f) { Liberer(w); Attendre(w, now, 15f); return; }
                if (!Choisir(w, now)) return;
                l = w.pousseur;
            }
            if (w.phase == 1)
            {
                if (!Brouette.Carrying(l)) { w.phase = 0; w.depuis = now; return; }
                if (now - w.depuis > 30f)
                {
                    if (Brouette.Jrn("wagon-depot", 20)) Plugin.Log.LogInfo("[Rails] " + w.Nom + " : " + l.name + " n'a pas rangé sa charge en 30 s ; nouvel essai dans 20 s.");
                    Liberer(w); Attendre(w, now, 20f);
                }
                return;
            }
            if (n == 0) return;   // attend que la dernière charge soit rangée
            Vector3 wp = w.transform.position;
            if (Vector3.Distance(l.transform.position, wp) > DistPousse)
            {
                if (now - w.depuis > 60f) { Liberer(w); Attendre(w, now, 15f); return; }
                if (now >= w.prochainOrdre) { w.prochainOrdre = now + 3f; Brouette.Deplacer.MoveTo(l, wp); }
                return;
            }
            GameObject item = Premier(w.rec);
            GameObject sto = item == null ? null : Stockage(w, item);
            if (sto == null)
            {
                Plugin.Log.LogInfo("[Rails] " + w.Nom + " : aucun stockage avec de la place à moins de " + Portee + " cases ; nouvel essai dans 20 s.");
                Liberer(w); Attendre(w, now, 20f);
                return;
            }
            int pris = Prendre(w, l, sto);
            if (pris == 0)
            {
                if (Brouette.Jrn("wagon-prise", 20)) Plugin.Log.LogInfo("[Rails] " + w.Nom + " : " + l.name + " n'a rien pu prendre ; nouvel essai dans 20 s.");
                Liberer(w); Attendre(w, now, 20f);
                return;
            }
            Brouette.Sound(l.gameObject, "Bricktron_PickUp_TwoHanded");
            Brouette.DeposerDans(l, sto);
            w.charges++;
            w.phase = 1; w.depuis = now;
        }

        static GameObject Premier(Recepteur r)
        {
            if (r == null) return null;
            foreach (var d in r.StoredItems) if (d != null && d.GameComponent != null) return d.GameComponent.GameObject;
            return null;
        }

        // copie de Brouette.Charger : l'ouvrier prend jusqu'à 4 objets du wagon (transaction du jeu)
        static int Prendre(WagonCsr w, Labor l, GameObject sto)
        {
            Recepteur from = w.rec, mains = l.GetComponent<Recepteur>(), dest = sto.GetComponent<Recepteur>();
            if (from == null || mains == null) return 0;
            int pris = 0;
            try
            {
                if (_tx == null) _tx = AccessTools.Field(typeof(Labor), "transaction");
                object tx = _tx == null ? null : _tx.GetValue(l);
                if (tx == null) return 0;
                if (_take == null) _take = AccessTools.Method(tx.GetType(), "Take", new[] { typeof(GameObject), typeof(bool) });
                if (_take == null) return 0;
                _prise.Clear();
                foreach (var d in from.StoredItems) if (d != null && d.GameComponent != null) _prise.Add(d.GameComponent.GameObject);
                for (int i = 0; i < _prise.Count && pris < 4; i++)
                {
                    GameObject g = _prise[i];
                    if (g == null || !mains.HasRoomFor(g) || (dest != null && !dest.HasRoomFor(g))) continue;
                    _take.Invoke(tx, new object[] { g, pris == 0 });
                    pris++;
                }
                _prise.Clear();
            }
            catch (Exception e) { if (Brouette.Jrn("wagon-prise-err", 5)) Plugin.Log.LogWarning("[Rails] prise dans le wagon : " + (e.InnerException ?? e).Message); }
            return pris;
        }

        // ================================================================ stockages
        static Recepteur[] _scan; static float _scanA = -100f;
        static Recepteur[] Scan()
        {
            float now = Time.realtimeSinceStartup;
            if (_scan == null || now - _scanA > 10f) { _scan = UnityEngine.Object.FindObjectsOfType<Recepteur>(); _scanA = now; }
            return _scan;
        }

        static bool EstStockage(Recepteur r)
        {
            return r != null && r.isActiveAndEnabled && r.Fonction == FonctionDeContenant.entrepot
                   && r.GetComponent<BrouetteObjet>() == null && r.GetComponent<WagonCsr>() == null && r.GetComponent<RailCsr>() == null;
        }

        // distance au stockage le plus proche (sens des voies) ; float.MaxValue s'il n'y en a pas
        internal static float DistanceStockage(Vector3 p)
        {
            float bd = float.MaxValue;
            foreach (Recepteur r in Scan())
            {
                try
                {
                    if (!EstStockage(r)) continue;
                    float d = Vector3.Distance(r.transform.position, p);
                    if (d < bd) bd = d;
                }
                catch { }
            }
            return bd;
        }

        static GameObject Stockage(WagonCsr w, GameObject item)
        {
            Vector3 p = w.transform.position;
            GameObject best = null; float bd = Portee + 0.5f;
            foreach (Recepteur r in Scan())
            {
                try
                {
                    if (!EstStockage(r) || r.faction != w.rec.faction) continue;
                    float d = Vector3.Distance(r.transform.position, p);
                    if (d >= bd || !r.HasRoomFor(item)) continue;
                    bd = d; best = r.gameObject;
                }
                catch { }
            }
            return best;
        }

        // ================================================================ fin de trajet
        internal static void Liberer(WagonCsr w)
        {
            if (w == null) return;
            if (w.roule) { w.roule = false; try { Brouette.Sound(w.gameObject, "Catapult_Stop"); } catch { } }
            Labor l = w.pousseur;
            w.pousseur = null;
            // relecture : un pousseur détruit (l == null pour Unity) reste une clé du dictionnaire ; on la retire d'abord
            if (ReferenceEquals(l, null)) return;
            WagonCsr x;
            if (_pousseurs.TryGetValue(l, out x) && ReferenceEquals(x, w)) _pousseurs.Remove(l);
            if (l == null) return;
            try { Brouette.Speed(l, false); } catch { }
            // 0.2.2 (relecture) : libéré parce qu'il tient sa position : il s'arrête (notre dernier ordre de marche est annulé)
            if (Ouvriers.TientPosition(l)) Brouette.AnnulerMarche(l, "[Rails]");
        }

        // après un nouveau calcul des voies : le wagon garde sa voie si elle est identique, sinon il s'arrête
        internal static void ApresReconstruction(List<Voie> anciennes)
        {
            foreach (WagonCsr w in WagonCsr.Tous)
            {
                if (w == null || w.voie == null) continue;
                Voie a = w.voie, nv = null;
                foreach (Voie v in Rails.Voies) if (v.Signature == a.Signature) { nv = v; break; }
                if (nv != null) { w.voie = nv; continue; }
                bool trajet = w.etat == WagonCsr.Etat.Roule || w.etat == WagonCsr.Etat.VaPousser || w.etat == WagonCsr.Etat.Decharge;
                string manque = null;
                foreach (RailCsr r in a.Rails) if (r == null || !r.isActiveAndEnabled) { manque = Voie.Txt(r.cellule); break; }
                if (trajet || manque != null)
                    Plugin.Log.LogInfo("[Rails] " + w.Nom + " : arrêt : " + (manque != null ? "rail manquant " + manque : "voie changée") + ".");
                Liberer(w);
                w.voie = null; w.etat = WagonCsr.Etat.Inerte; w.prochainAccroche = 0f;
            }
        }

        // sens des voies revu toutes les 10 s (un stockage construit ou détruit), sauf pendant un trajet
        static void Sens()
        {
            foreach (Voie v in Rails.Voies)
            {
                bool bouge = false;
                for (int i = 0; i < _liste.Count; i++)
                {
                    WagonCsr w = _liste[i];
                    if (w != null && w.voie == v && w.etat != WagonCsr.Etat.Attente && w.etat != WagonCsr.Etat.Inerte) { bouge = true; break; }
                }
                if (bouge || !Rails.Orienter(v, true)) continue;
                for (int i = 0; i < _liste.Count; i++)
                {
                    WagonCsr w = _liste[i];
                    if (w != null && w.voie == v) { w.s = v.Longueur - w.s; w.cible = w.s; }
                }
            }
        }

        // ================================================================ patchs
        // un porteur qui passe près du départ d'une voie dépose dans le wagon plutôt que dans un stockage lointain
        internal static void Rangement(Labor l, ref GameObject res)
        {
            if (_ouverts.Count == 0 || l == null) return;
            try
            {
                if (res != null && (res.GetComponent<BrouetteObjet>() != null || res.GetComponent<WagonCsr>() != null)) return;
                if (EstPousseur(l) || !Brouette.Carrying(l) || Ouvriers.EstExclu(l)) return;
                Profession pr = l.Profession;
                if (pr == null || !pr.IsWorker()) return;
                Vector3 p = l.transform.position;
                float d = res == null ? float.MaxValue : Vector3.Distance(p, res.transform.position);
                if (d < 12f) return;
                WagonCsr best = null; float bd = 20f;
                for (int i = 0; i < _ouverts.Count; i++)
                {
                    WagonCsr w = _ouverts[i];
                    if (w == null || w.rec == null || w.rec.faction != l.faction) continue;
                    float dw = Vector3.Distance(p, w.transform.position);
                    if (dw >= bd || dw + 8f >= d) continue;
                    bd = dw; best = w;
                }
                if (best == null || !best.rec.HasRoomForSomeOf(l.gameObject) || !Brouette.CarriesRawOnly(l)) return;
                res = best.gameObject;
                if (Brouette.Jrn("wagon-charge", 10)) Plugin.Log.LogInfo("[Rails] " + l.name + " dépose sa charge dans le " + best.Nom + " (" + bd.ToString("0") + " m au lieu de " + (d == float.MaxValue ? "aucun stockage" : d.ToString("0") + " m") + ").");
            }
            catch (Exception e) { Erreur("chargement", e); }
        }

        // le pousseur marche (il ne court pas en poussant)
        internal static void Courir(Locomotion4 loco, ref bool res)
        {
            if (!res || _pousseurs.Count == 0 || _locoLabor == null) return;
            try
            {
                Labor l = _locoLabor.GetValue(loco) as Labor;
                WagonCsr w;
                if (l != null && _pousseurs.TryGetValue(l, out w) && w != null && w.etat == WagonCsr.Etat.Roule) res = false;
            }
            catch { }
        }
    }

    // ==================================================================== roue du clic droit
    // Modèle : PassagesRoue. Le modèle du wagon porte l'étiquette « CsrWagon » ; le menu « CsrWagon » est ajouté par
    // Superpositions (PieMenu_Menus / PieMenu_Buttons). Ordres donnés chez l'hôte seulement.
    internal static class WagonOrdres
    {
        internal const string Tag = "CsrWagon";
        const string CmdPartir = "Event_CsrWagon_Partir", CmdAttendre = "Event_CsrWagon_Attendre",
                     CmdNormal = "Event_CsrWagon_Normal", CmdVider = "Event_CsrWagon_Vider";
        const string CondPlein = "Condition_CsrWagon_AttendrePlein";
        const string Etape = "Rails et wagons : roue du wagon";
        static readonly object Vrai = true, Faux = false;

        static bool _init, _echec, _fait, _patchOk;
        static float _prochain;
        static FieldInfo _fCmds, _fConds, _objet, _sujets, _tagF;
        static Type _selT;
        static readonly List<WagonCsr> _cibles = new List<WagonCsr>(4);

        internal static void Init(Harmony h)
        {
            try
            {
                MethodInfo m = AccessTools.Method(AccessTools.TypeByName("Brix.UI.GameSelector.UISelectable"), "CheckTag", new[] { typeof(string) });
                if (m == null) { Plugin.Log.LogWarning("[Rails] roue : UISelectable.CheckTag introuvable, enregistrement par le Tick seulement."); return; }
                h.Patch(m, postfix: new HarmonyMethod(typeof(WagonOrdres).GetMethod("CheckTagPostfix")));
                Plugin.Log.LogInfo("Patch OK : UISelectable.CheckTag (roue du wagon enregistrée avant l'ouverture)");
            }
            catch (Exception e) { Plugin.Log.LogError("[Rails] roue : patch UISelectable.CheckTag échoué : " + e.Message); }
        }

        public static void CheckTagPostfix(string __0, bool __result)
        {
            if (_fait || _echec || !__result || __0 != Tag) return;
            try
            {
                if (Superpositions.Sauter(Etape)) { _echec = true; return; }
                Enregistrer();
            }
            catch { }
        }

        internal static void Tick()
        {
            float now = Time.realtimeSinceStartup;
            if (_echec || now < _prochain) return;
            _prochain = now + (_fait ? 10f : 2f);
            if (Superpositions.Sauter(Etape)) { _echec = true; return; }
            Enregistrer();
        }

        static void Enregistrer()
        {
            try
            {
                if (!_init)
                {
                    _init = true;
                    Type ins = AccessTools.TypeByName("Brix.Legacy.Instructions");
                    _fCmds = ins == null ? null : AccessTools.Field(ins, "commendes");
                    _fConds = ins == null ? null : AccessTools.Field(ins, "conditions");
                    _objet = ins == null ? null : AccessTools.Field(ins, "objet");
                    _sujets = ins == null ? null : AccessTools.Field(ins, "sujets");
                    if (_fCmds == null || _fConds == null || _objet == null)
                    {
                        _echec = true;
                        Plugin.Log.LogError("[Rails] roue : Instructions.commendes / conditions / objet introuvable, pas d'ordres dans la roue du wagon.");
                        return;
                    }
                }
                IDictionary cmds = _fCmds.GetValue(null) as IDictionary;
                IDictionary conds = _fConds.GetValue(null) as IDictionary;
                if (cmds == null || conds == null || !cmds.Contains("Event_Stockpile_Exclude_OrangeCrystal")) return;
                _fait = true;
                if (cmds.Contains(CmdVider) && conds.Contains(CondPlein)) return;
                cmds[CmdPartir] = new Action(Partir);
                cmds[CmdAttendre] = new Action(AttendrePlein);
                cmds[CmdNormal] = new Action(Normal);
                cmds[CmdVider] = new Action(Vider);
                conds[CondPlein] = new Func<object>(EstEnAttenteDePlein);
                if (!_patchOk)
                {
                    _patchOk = true;
                    Plugin.Log.LogInfo("Patch OK : Rails et wagons, ordres de roue (partir, attendre plein, vider)");
                }
                else Plugin.Log.LogInfo("[Rails] roue : commandes de nouveau enregistrées (dictionnaires refaits par le jeu).");
            }
            catch (Exception e) { _echec = true; Plugin.Log.LogError("[Rails] roue : enregistrement échoué : " + e); }
        }

        internal static void Etiqueter(GameObject go)
        {
            try
            {
                if (_selT == null) { _selT = AccessTools.TypeByName("Brix.UI.GameSelector.UISelectable"); _tagF = _selT == null ? null : AccessTools.Field(_selT, "PieMenuTag"); }
                if (_selT == null || _tagF == null) { Plugin.Log.LogWarning("[Rails] roue : UISelectable introuvable, le wagon garde la roue de la palette."); return; }
                int n = 0;
                foreach (Component us in go.GetComponentsInChildren(_selT, true)) { _tagF.SetValue(us, Tag); n++; }
                Plugin.Log.LogInfo("[Rails] " + go.name + " : étiquette de roue " + Tag + " (" + n + " UISelectable).");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Rails] roue : étiquette : " + e.Message); }
        }

        static object EstEnAttenteDePlein()
        {
            try { return Cibles() > 0 && _cibles[0].attendrePlein ? Vrai : Faux; }
            catch { return Faux; }
        }

        static int Cibles()
        {
            _cibles.Clear();
            GameObject o = _objet == null ? null : Objet(_objet.GetValue(null));
            WagonCsr p = o == null ? null : o.GetComponentInParent<WagonCsr>();
            if (p == null) return 0;
            _cibles.Add(p);
            IEnumerable subs = _sujets == null ? null : _sujets.GetValue(null) as IEnumerable;
            if (subs == null) return 1;
            bool visee = false;
            foreach (object x in subs)
            {
                GameObject g = Objet(x);
                WagonCsr s = g == null ? null : g.GetComponentInParent<WagonCsr>();
                if (s == null) continue;
                if (s == p) visee = true;
                else if (!_cibles.Contains(s)) _cibles.Add(s);
            }
            if (!visee && _cibles.Count > 1) { _cibles.Clear(); _cibles.Add(p); }
            return _cibles.Count;
        }

        static GameObject Objet(object x)
        {
            GameObject g = x as GameObject;
            if (g == null && x is Component) g = ((Component)x).gameObject;
            return g;
        }

        static void Partir() { Ordre(0, "Partir maintenant"); }
        static void AttendrePlein() { Ordre(1, "Attendre qu'il soit plein"); }
        static void Normal() { Ordre(2, "Partir dès que possible"); }
        static void Vider() { Ordre(3, "Vider"); }

        // 0 partir, 1 attendre plein, 2 normal, 3 vider
        static void Ordre(int quoi, string nom)
        {
            try
            {
                if (Brouette.IsGuest)
                {
                    BrouetteBandeau.Message("Seul l'hôte de la partie peut donner des ordres au wagon.", "Only the host can give orders to the cart.");
                    return;
                }
                if (!Rails.Actif)
                {
                    BrouetteBandeau.Message("Rails et wagons désactivés (réglage F1).", "Rails and carts are disabled (F1 setting).");
                    return;
                }
                if (Cibles() == 0) { Plugin.Log.LogInfo("[Rails] ordre « " + nom + " » : aucun wagon visé."); return; }
                int n = 0, vides = 0;
                foreach (WagonCsr w in _cibles)
                {
                    if (w == null) continue;
                    if ((quoi == 0 || quoi == 3) && w.Compte == 0) { vides++; continue; }
                    if (quoi == 0) w.partir = true;
                    else if (quoi == 1) w.attendrePlein = true;
                    else if (quoi == 2) w.attendrePlein = false;
                    else w.vider = true;
                    if (quoi == 0 || quoi == 3) w.reprise = 0f;
                    n++;
                }
                if (n == 0 && vides > 0) BrouetteBandeau.Message("Le wagon est vide.", "The cart is empty.");
                Plugin.Log.LogInfo("[Rails] ordre « " + nom + " » : " + n + " wagon(s)" + (vides > 0 ? ", " + vides + " vide(s)" : "") + ".");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Rails] ordre « " + nom + " » : " + e); }
        }
    }
}

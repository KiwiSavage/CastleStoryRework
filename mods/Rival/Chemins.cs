// Chemins : recherche ORIENTÉE dans le graphe de chemin du jeu (niveau de détail 0), pour savoir où un soldat rival peut
// réellement aller à pied.
//
// Pourquoi (retour du 18/12 : « le rival ne peut pas sortir de son château pour m'attaquer ») : les « régions » du jeu
// (Knowledge.knowledgeUpdater.RegionsOf, calculées par KnowledgeDisjointRegionsFinder) réunissent deux zones dès qu'une
// recherche passe de l'une à l'autre (union-find), sans tenir compte du sens. Une descente à sens unique (branche
// StepDown : on saute d'une marche haute, on ne la remonte pas) depuis le plateau du joueur (y ≈ 137) vers celui du Rival
// (y ≈ 55) met les deux dans la même région : la vérification par régions disait « atteignable », les soldats partaient,
// échouaient à chaque calcul de chemin et rentraient au château. Ici, on suit les branches dans leur sens, avec le même
// test de passage que les soldats (SearchPathRequest.BranchEvaluator.CanCross, escalade comprise si le soldat sait
// grimper ; les extensions des autres plugins, comme les échelles, s'y appliquent aussi).
//
// Deux usages :
//   - sortie de la base (RivalBase) : parcours en largeur, dans une boîte autour du cristal, jusqu'à une case hors de
//     l'enceinte ; petit (quelques milliers de cases), fait d'un coup ;
//   - attaque (Attaque) : A* pondéré vers le cristal du joueur, découpé en tranches de quelques milliers de cases par
//     image (pas de gel), plafonné. Le chemin trouvé donne des étapes aux soldats ; sinon, la case atteinte la plus
//     proche de la cible sert de repli.
// Mémoire : une seule table (case → parent, longueur), gardée d'une recherche à l'autre (Clear garde la capacité) ;
// Compacter la rend après une grosse recherche (plus de 20 000 cases).
// Obstacles : comme le jeu (CanCrossAt), une case où SearchPathRequest.HasBlockerAt voit un obstacle pour la référence
// (un soldat rival : portes fermées du joueur) est refusée.
using System;
using System.Collections.Generic;
using Brix.Engine;
using Brix.Game.AI;
using Brix.Game.AI.Pathfinding;
using Brix.Pathfinding;
using UnityEngine;

namespace CastleStoryRework.Rival
{
    internal sealed class RechercheOrientee
    {
        struct Info { public long parent; public int g; }

        Dictionary<long, Info> _vus = new Dictionary<long, Info>();
        PathNode[] _tas = new PathNode[1024];
        int[] _clesTas = new int[1024];
        int _taille, _ordre;

        static PathLod _lod;
        static PathBranchIterator _iter;
        static SearchPathRequest.BranchEvaluator _eval;     // partagé : Reset au début de chaque tranche
        // Test de présence du jeu (CanCrossAt) : une case portant un obstacle pour l'objet de référence (porte fermée d'une
        // autre faction…) ne se traverse pas. Sans référence (aucun soldat rival trouvé), pas de test : toutes les cases.
        static GameObject _refActuelle;
        static readonly Func<XYZ, bool> PresenceTest = TestBloqueur;
        static bool TestBloqueur(XYZ p) { return _refActuelle == null || !SearchPathRequest.HasBlockerAt(_refActuelle, p); }

        // Objet de référence pour les obstacles (un soldat rival) ; à poser avant Demarrer… ; null = obstacles ignorés.
        public GameObject Reference;

        bool _versBut, _grimpe;
        XYZ _depart, _but, _centre;
        int _rayonBut2, _rayonSortie, _boiteH, _boiteV, _max;
        HashSet<long> _interdits;

        public bool EnCours, Fini, Atteint, Tronque, Erreur;
        public long CleFin, CleMeilleur;
        public int DistanceMeilleur2 = int.MaxValue;
        public int EloignementMax;          // plus grand écart horizontal (Chebyshev) atteint depuis le départ

        public int Visites { get { return _vus.Count; } }
        public XYZ Depart { get { return _depart; } }

        // ---------- lancement ----------

        // A* pondéré vers but : atteint à moins de rayonBut blocs (distance 3D) ; au plus max cases.
        public bool DemarrerVersBut(XYZ depart, XYZ but, int rayonBut, int max, bool grimpe)
        {
            if (!Preparer(depart, max, grimpe, null)) return false;
            _versBut = true;
            _but = but;
            _rayonBut2 = rayonBut * rayonBut;
            return Semer();
        }

        // Parcours en largeur jusqu'à une case à rayonSortie blocs ou plus (Chebyshev, horizontal) du centre, sans quitter
        // la boîte (boiteH horizontal, boiteV en hauteur). interdits : cases (Cle) considérées pleines (blocs à reposer).
        public bool DemarrerSortie(XYZ depart, XYZ centre, int rayonSortie, int boiteH, int boiteV, int max, bool grimpe, HashSet<long> interdits)
        {
            if (!Preparer(depart, max, grimpe, interdits)) return false;
            _versBut = false;
            _centre = centre;
            _rayonSortie = rayonSortie;
            _boiteH = boiteH;
            _boiteV = boiteV;
            return Semer();
        }

        bool Preparer(XYZ depart, int max, bool grimpe, HashSet<long> interdits)
        {
            Vider();
            PathLod lod = PathNodeRegistry.TerrainLod;
            if (lod == null) return false;
            if (!ReferenceEquals(lod, _lod) || _iter == null) { _lod = lod; _iter = lod.GetIterator(); }
            _refActuelle = Reference;
            if (_eval == null) _eval = new SearchPathRequest.BranchEvaluator(PresenceTest, grimpe, false, false);
            else _eval.Reset(PresenceTest, grimpe, false, false);
            _grimpe = grimpe;
            _depart = depart;
            _max = max;
            _interdits = interdits;
            return true;
        }

        bool Semer()
        {
            PathNode n = PathNodeRegistry.At(_depart);
            if (n == null) return false;
            long k = Cle(_depart);
            _vus[k] = new Info { parent = -1, g = 0 };
            Empiler(n, 0);
            CleMeilleur = k;
            EnCours = true;
            return true;
        }

        public void Vider()
        {
            _vus.Clear();
            for (int i = 0; i < _taille; i++) _tas[i] = null;
            _taille = _ordre = 0;
            EnCours = Fini = Atteint = Tronque = Erreur = false;
            CleFin = CleMeilleur = -1;
            DistanceMeilleur2 = int.MaxValue;
            EloignementMax = 0;
            _interdits = null;
        }

        // Après une grosse recherche (résultat lu) : rend la mémoire de la table et du tas, ramenés à leur taille de départ.
        public void Compacter()
        {
            if (EnCours || _vus.Count <= 20000) return;
            _vus = new Dictionary<long, Info>();
            _tas = new PathNode[1024];
            _clesTas = new int[1024];
            _taille = 0;
            Fini = false;     // table vidée : plus de résultat à lire
        }

        // ---------- avance ----------

        // Traite au plus budget cases ; vrai quand la recherche est finie (atteinte, épuisée ou en erreur).
        public bool Avancer(int budget)
        {
            if (!EnCours) return true;
            try
            {
                // évaluateur partagé entre les deux usages (sortie de la base, attaque) : remis à nos règles à chaque tranche
                _refActuelle = Reference;
                _eval.Reset(PresenceTest, _grimpe, false, false);
                while (budget-- > 0)
                {
                    if (_taille == 0) { Terminer(false); return true; }
                    PathNode n = Depiler();
                    XYZ p = n.RepresentativePosition;
                    long k = Cle(p);
                    int ecart = Math.Max(Math.Abs(p.x - _depart.x), Math.Abs(p.z - _depart.z));
                    if (ecart > EloignementMax) EloignementMax = ecart;
                    if (_versBut)
                    {
                        int d2 = Carre(p, _but);
                        if (d2 < DistanceMeilleur2) { DistanceMeilleur2 = d2; CleMeilleur = k; }
                        if (d2 <= _rayonBut2) { CleFin = k; Terminer(true); return true; }
                    }
                    else if (Math.Max(Math.Abs(p.x - _centre.x), Math.Abs(p.z - _centre.z)) >= _rayonSortie)
                    {
                        CleFin = k; CleMeilleur = k; Terminer(true); return true;
                    }
                    Info inf;
                    if (!_vus.TryGetValue(k, out inf)) continue;
                    int g = inf.g + 1;
                    // un seul énumérateur partagé : rien d'autre ne parcourt _iter pendant cette boucle
                    foreach (PathBranch br in _iter.GetSiblings(n))
                    {
                        PathNode m = br.Node;
                        if (m == null || m.IsEmpty || m.Lod != 0) continue;
                        if (!_eval.CanCross(br)) continue;
                        XYZ q = m.RepresentativePosition;
                        if (!_versBut)
                        {
                            if (Math.Max(Math.Abs(q.x - _centre.x), Math.Abs(q.z - _centre.z)) > _boiteH) continue;
                            if (Math.Abs(q.y - _centre.y) > _boiteV) continue;
                            if (_interdits != null && _interdits.Count > 0
                                && (_interdits.Contains(Cle(q)) || _interdits.Contains(Cle(new XYZ(q.x, q.y + 1, q.z))))) continue;
                        }
                        long kq = Cle(q);
                        if (_vus.ContainsKey(kq)) continue;
                        if (_vus.Count >= _max) { Tronque = true; continue; }
                        _vus[kq] = new Info { parent = k, g = g };
                        // A* pondéré (heuristique × 2 : chemin un peu plus long, beaucoup moins de cases) ; FIFO pour la sortie
                        int cle = _versBut ? g * 10 + 2 * (int)(Mathf.Sqrt(Carre(q, _but)) * 10f) : ++_ordre;
                        Empiler(m, cle);
                    }
                }
                return false;
            }
            catch (Exception e)
            {
                Cerveau.Avertir("recherche de chemin orientée", e);
                Erreur = true;
                Terminer(false);
                return true;
            }
        }

        // Arrêt avant la fin (durée dépassée) : résultat « tronqué », comme un plafond de cases atteint.
        public void Interrompre()
        {
            if (!EnCours) return;
            Tronque = true;
            Terminer(false);
        }

        void Terminer(bool atteint)
        {
            Atteint = atteint;
            EnCours = false;
            Fini = true;
            for (int i = 0; i < _taille; i++) _tas[i] = null;
            _taille = 0;
        }

        // ---------- résultats ----------

        public bool Vu(XYZ p) { return _vus.ContainsKey(Cle(p)); }

        // Case vue à la verticale de p (± dy), la plus proche en hauteur ; faux si aucune.
        public bool VuPres(XYZ p, int dy, out XYZ trouve)
        {
            trouve = p;
            for (int k = 0; k <= dy; k = -k + (k <= 0 ? 1 : 0))
            {
                XYZ c = new XYZ(p.x, p.y + k, p.z);
                if (_vus.ContainsKey(Cle(c))) { trouve = c; return true; }
            }
            return false;
        }

        // Chemin du départ jusqu'à la case fin (comprise), dans l'ordre ; vide si fin inconnue.
        public void Chemin(long fin, List<XYZ> sortie)
        {
            sortie.Clear();
            Info inf;
            long k = fin;
            int garde = _vus.Count + 1;
            while (k >= 0 && garde-- > 0 && _vus.TryGetValue(k, out inf))
            {
                sortie.Add(Position(k));
                k = inf.parent;
            }
            sortie.Reverse();
        }

        // ---------- outils ----------

        internal static long Cle(XYZ p)
        {
            return ((long)(p.x + 100000) << 40) | ((long)(p.y + 100000) << 20) | (long)(p.z + 100000);
        }

        internal static XYZ Position(long k)
        {
            return new XYZ((int)(k >> 40) - 100000, (int)((k >> 20) & 0xFFFFF) - 100000, (int)(k & 0xFFFFF) - 100000);
        }

        static int Carre(XYZ a, XYZ b)
        {
            int dx = a.x - b.x, dy = a.y - b.y, dz = a.z - b.z;
            long s = (long)dx * dx + (long)dy * dy + (long)dz * dz;
            return s > int.MaxValue ? int.MaxValue : (int)s;
        }

        // Case marchable près de c (objet plein comme un cristal) : spirale horizontale jusqu'à rayon blocs, ± dy en hauteur.
        internal static bool CaseDepart(Vector3 c, int rayon, int dy, out XYZ trouve)
        {
            XYZ o = XYZ.FromVector3(c);
            trouve = o;
            for (int r = 0; r <= rayon; r++)
                for (int x = -r; x <= r; x++)
                    for (int z = -r; z <= r; z++)
                    {
                        if (Math.Max(Math.Abs(x), Math.Abs(z)) != r) continue;
                        for (int k = 0; k <= dy; k = -k + (k <= 0 ? 1 : 0))
                        {
                            XYZ v = new XYZ(o.x + x, o.y + k, o.z + z);
                            if (PathNodeRegistry.At(v) != null) { trouve = v; return true; }
                        }
                    }
            return false;
        }

        // ---------- tas binaire (clé la plus petite en tête) ----------

        void Empiler(PathNode n, int cle)
        {
            if (_taille == _tas.Length)
            {
                Array.Resize(ref _tas, _tas.Length * 2);
                Array.Resize(ref _clesTas, _clesTas.Length * 2);
            }
            int i = _taille++;
            while (i > 0)
            {
                int p = (i - 1) >> 1;
                if (_clesTas[p] <= cle) break;
                _tas[i] = _tas[p]; _clesTas[i] = _clesTas[p];
                i = p;
            }
            _tas[i] = n; _clesTas[i] = cle;
        }

        PathNode Depiler()
        {
            PathNode tete = _tas[0];
            int n = --_taille;
            PathNode dernier = _tas[n];
            int cle = _clesTas[n];
            _tas[n] = null;
            if (n > 0)
            {
                int i = 0;
                while (true)
                {
                    int f = 2 * i + 1;
                    if (f >= n) break;
                    if (f + 1 < n && _clesTas[f + 1] < _clesTas[f]) f++;
                    if (_clesTas[f] >= cle) break;
                    _tas[i] = _tas[f]; _clesTas[i] = _clesTas[f];
                    i = f;
                }
                _tas[i] = dernier; _clesTas[i] = cle;
            }
            return tete;
        }
    }
}

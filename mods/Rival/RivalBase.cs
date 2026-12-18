// RivalBase : pose instantanée de la base du Rival autour de son cristal maison, puis réparation des blocs détruits.
//
// Plan (V1, un seul style, généré ici plutôt que lu dans un fichier de données) : coordonnées locales, cristal en (0, 0),
// porte vers +Z, tourné d'un quart de tour à la fois pour que la porte regarde le cristal du joueur :
//   - enceinte carrée de 17 × 17 (rayon 8), 3 blocs de haut, créneaux un bloc sur deux, porte de 3 blocs ;
//   - 2 tours pleines de 3 × 3, 5 blocs de haut, aux coins avant (de part et d'autre de la porte) ;
//   - caserne de 5 × 5 au fond (murs de 3, toit, porte vers le cristal) ;
//   - 2 palettes (dépôt) à droite de la caserne.
// Le niveau de la base est le premier vide au-dessus du sol sous le cristal ; chaque colonne est comblée depuis son
// propre sol (fondations, au plus 12 blocs), une colonne au-dessus du vide ou du relief plus haut est sautée.
// Pose : comme la construction instantanée du jeu (UNetBlueprint._PrepareSpawnBlueprint / _FinishSpawnBlueprint) :
// plan Stone_Brick de la faction Rival, validé (obstrué = réessayé plus tard), puis Blueprint.MorphToObject().
// Calcul du plan et pose attendent le niveau prêt (signal LevelReady + 2 s) : en 0.1.0 la pose partait pendant le
// chargement (LevelFirstLoaded, avant TerrainReady / PhysicsReady) et les blocs créés n'étaient pas inscrits dans le
// moteur de blocs (contrôle de santé : 0/354 blocs lus). Si le contrôle trouve la base absente (cases vides), elle est
// reposée une fois ; un second échec coupe la réparation.
// 20 blocs par image, du bas vers le haut, sur l'hôte seul ; les blocs sont ensuite des blocs ordinaires du jeu, sauvés
// par lui. La liste des blocs posés (pour la réparation) va dans la sauvegarde par le Lua (CsrRivalBaseTexte).
// Réparation : toutes les 5 s, un bloc posé qui manque depuis 60 s est reposé si aucun Bricktron ennemi n'est à moins
// de 20 blocs (au plus 10 par passage). Un bloc dont la place est prise par autre chose, ou obstruée 12 fois de suite,
// est abandonné (plus de recherche d'ennemis pour lui). Arrêtée quand le cristal du Rival est détruit.
// Sortie (retour du 18/12 : « le rival ne peut pas sortir de son château ») : 10 s après la pose, et au chargement une
// fois le niveau prêt, une recherche orientée (Chemins.cs, mêmes règles de passage que les soldats) part d'une case
// marchable près du cristal et cherche une case hors de l'enceinte ; une ligne de journal dit si la base a une sortie
// praticable à pied, et par où elle passe le mur. Avant chaque passe de réparation, la même recherche est refaite en
// comptant comme pleins les blocs à reposer : si la base resterait ouverte, tout est réparé ; sinon, les blocs posés sur
// le chemin de sortie actuel (brèche) sont laissés ouverts, avec une ligne de journal. Le centre (cristal) est sauvé avec
// la base ; une ancienne sauvegarde sans centre prend le milieu des blocs posés.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Brix.Engine;
using Brix.External.Factories;
using Brix.Game;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Lifecycle.Pooling;
using UnityEngine;
using UnityEngine.Networking;

namespace CastleStoryRework.Rival
{
    internal static class RivalBase
    {
        const int Rayon = 8, HauteurMur = 3, HauteurTour = 5, FondationMax = 12;
        const int ParImage = 20, ReparationsParPassage = 10, EssaisMax = 5, EchecsReparationMax = 12;
        const float DelaiReparation = 60f, IntervalleVerif = 5f, IntervalleReessai = 3f, RayonEnnemi = 20f;

        static Faction _faction;
        static bool _actif, _fini, _annonce, _sante, _reparationCoupee;
        static Vector3 _origine;
        static int _iPoser;
        static float _prochaineVerif, _prochainReessai, _verifSante;
        static readonly List<XYZ> _aPoser = new List<XYZ>(512);
        static readonly List<XYZ> _reessais = new List<XYZ>(64);
        static readonly Dictionary<long, int> _essais = new Dictionary<long, int>();
        static readonly List<XYZ> _poses = new List<XYZ>(512);
        static readonly List<XYZ> _palettes = new List<XYZ>(2);
        static readonly Dictionary<long, float> _manquants = new Dictionary<long, float>();
        static readonly Dictionary<long, int> _echecsReparation = new Dictionary<long, int>();
        static readonly HashSet<long> _abandonnes = new HashSet<long>();
        static readonly List<Vector3> _ennemis = new List<Vector3>(64);
        static bool _signaleCle;
        // attente du niveau prêt (calcul du plan différé), nouvelle pose unique si la base est absente au contrôle
        static bool _calculEnAttente, _reposee;
        static Vector3 _cristalAttente, _joueurAttente;
        static float _pretDepuis = -1f;
        const float DelaiApresNiveauPret = 2f;
        static int _diagReprises;
        // diagnostic des 3 premiers blocs posés (case visée, case réelle), relu au contrôle de santé
        static int _diagPoses;
        static readonly XYZ[] _diagCases = new XYZ[3], _diagReelles = new XYZ[3];
        static readonly GameObject[] _diagObjets = new GameObject[3];
        static readonly XYZ[] Voisins = { new XYZ(1, 0, 0), new XYZ(-1, 0, 0), new XYZ(0, 1, 0), new XYZ(0, -1, 0), new XYZ(0, 0, 1), new XYZ(0, 0, -1) };
        static readonly Dictionary<Factory.AssetKey, Vector3> _decalages = new Dictionary<Factory.AssetKey, Vector3>();
        // sortie de la base : centre (cristal), contrôle orienté, cases du chemin de sortie protégées de la réparation
        const int MaxCasesSortie = 6000, HauteurBoiteSortie = 14;
        static Vector3 _centre;
        static bool _sortieControlee;
        static float _verifSortie;
        static int _etatSortie;     // 0 = pas contrôlée, 1 = ouverte, 2 = fermée, 3 = contrôle impossible
        static readonly RechercheOrientee _rechSortie = new RechercheOrientee();
        static readonly HashSet<long> _bouches = new HashSet<long>();      // blocs à reposer, comptés pleins (simulation)
        static int _sigNombre = -1;                                         // signature des blocs dus au dernier contrôle
        static long _sigSomme, _sigOu;
        static float _sigDepuis;
        static readonly HashSet<long> _protegees = new HashSet<long>();    // cases du chemin de sortie (et 2 au-dessus)
        static readonly List<XYZ> _cheminSortie = new List<XYZ>(64);

        // état de la sortie, lu par Attaque pour dire pourquoi une attaque ne part pas
        internal static int EtatSortie { get { return _etatSortie; } }
        internal static Vector3 Centre { get { return _centre; } }
        internal const int RayonBase = Rayon;

        static Vector3 DecalageCentre(Factory.AssetKey cle)
        {
            Vector3 d;
            if (_decalages.TryGetValue(cle, out d)) return d;
            GameObject modele = Factory.Peek(cle);
            BaseVoxelTransform vt = modele != null ? modele.GetComponent<BaseVoxelTransform>() : null;
            d = vt != null ? vt.CenterOffset : Vector3.zero;
            _decalages[cle] = d;
            return d;
        }

        static string Texte(XYZ p) { return "(" + p.x + ", " + p.y + ", " + p.z + ")"; }

        enum Resultat { Pose, Occupe, Obstrue, Echec }

        // ---------- lancement, sauvegarde ----------

        internal static void Lancer(Faction f, Vector3 cristal, Vector3 joueur)
        {
            Reinitialiser();
            if (f == null || !NetworkServer.active) { Plugin.Log.LogWarning("Rival : base non posée (faction illisible ou pas hôte)."); return; }
            _faction = f;
            _origine = cristal;
            _centre = cristal;
            // plan calculé et posé quand le niveau est prêt (Tick) : le terrain et le moteur de blocs sont alors complets
            _cristalAttente = cristal;
            _joueurAttente = joueur;
            _calculEnAttente = true;
            _actif = true;
            Plugin.Log.LogInfo("Rival : base en attente du niveau prêt (cristal en (" + Mathf.RoundToInt(cristal.x) + ", "
                               + Mathf.RoundToInt(cristal.y) + ", " + Mathf.RoundToInt(cristal.z) + ")).");
        }

        internal static void Arreter()
        {
            _fini = true;
            _actif = false;
        }

        // Exception dans Tick (Plugin.Update) : une pose en cours est coupée (sinon elle serait retentée à chaque image) ;
        // les blocs déjà posés restent, la réparation est coupée pour la partie.
        internal static void Panne()
        {
            if (!_actif) return;
            bool enPose = _calculEnAttente || _iPoser < _aPoser.Count || _reessais.Count > 0 || _palettes.Count > 0;
            if (!enPose) return;
            _calculEnAttente = false;
            _iPoser = _aPoser.Count;
            _reessais.Clear();
            _palettes.Clear();
            _reparationCoupee = true;
            Plugin.Log.LogWarning("Rival : erreur pendant la pose de la base, pose arrêtée (" + _poses.Count + " blocs posés), réparation coupée.");
        }

        static void Reinitialiser()
        {
            _faction = null;
            _actif = _fini = _annonce = _sante = _reparationCoupee = false;
            _calculEnAttente = _reposee = false;
            _pretDepuis = -1f;
            _iPoser = 0;
            _diagPoses = 0; _diagReprises = 0;
            for (int i = 0; i < _diagObjets.Length; i++) _diagObjets[i] = null;
            _aPoser.Clear(); _reessais.Clear(); _essais.Clear(); _poses.Clear(); _palettes.Clear(); _manquants.Clear();
            _echecsReparation.Clear(); _abandonnes.Clear();
            _prochaineVerif = _prochainReessai = _verifSante = 0f;
            _sortieControlee = false;
            _verifSortie = 0f;
            _etatSortie = 0;
            _bouches.Clear(); _protegees.Clear(); _cheminSortie.Clear();
            _sigNombre = -1; _sigSomme = _sigOu = 0; _sigDepuis = 0f;
            _rechSortie.Vider();
        }

        // Format : « 1;x,y,z|x,y,z…;x,y,z|…;s » = version ; blocs posés ; blocs restant à poser (palettes non suivies) ;
        // contrôle de santé (0 = pas encore fait, 1 = fait, 2 = fait et réparation coupée ; absent = 0) ; centre de la base
        // (cristal) « x,y,z » (absent dans les sauvegardes d'avant le 18/12 : milieu des blocs posés).
        internal static string Texte()
        {
            if (_faction == null) return "";
            var sb = new StringBuilder(_poses.Count * 14 + 16);
            sb.Append("1;");
            Ecrire(sb, _poses, 0);
            sb.Append(';');
            Ecrire(sb, _aPoser, _iPoser);
            if (_reessais.Count > 0) { if (_iPoser < _aPoser.Count) sb.Append('|'); Ecrire(sb, _reessais, 0); }
            sb.Append(';').Append(_reparationCoupee ? '2' : (_sante ? '1' : '0'));
            sb.Append(';').Append(Mathf.RoundToInt(_centre.x).ToString(CultureInfo.InvariantCulture)).Append(',')
              .Append(Mathf.RoundToInt(_centre.y).ToString(CultureInfo.InvariantCulture)).Append(',')
              .Append(Mathf.RoundToInt(_centre.z).ToString(CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        static void Ecrire(StringBuilder sb, List<XYZ> l, int debut)
        {
            for (int i = debut; i < l.Count; i++)
            {
                if (i > debut) sb.Append('|');
                XYZ p = l[i];
                sb.Append(p.x.ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(p.y.ToString(CultureInfo.InvariantCulture)).Append(',')
                  .Append(p.z.ToString(CultureInfo.InvariantCulture));
            }
        }

        internal static void Charger(Faction f, string texte)
        {
            Reinitialiser();
            if (f == null || string.IsNullOrEmpty(texte)) return;
            string[] parts = texte.Split(';');
            if (parts.Length < 3 || parts[0] != "1") { Plugin.Log.LogWarning("Rival : état de la base illisible, réparation coupée."); return; }
            _faction = f;
            Lire(parts[1], _poses);
            Lire(parts[2], _aPoser);
            _annonce = _aPoser.Count == 0;
            _actif = true;
            // contrôle de santé déjà fait avant la sauvegarde : pas refait (les blocs détruits depuis fausseraient le compte)
            string sante = parts.Length > 3 ? parts[3] : "0";
            _sante = sante == "1" || sante == "2";
            _reparationCoupee = sante == "2";
            if (!_sante) _verifSante = Time.time + 10f;
            if (_poses.Count > 0) _origine = _poses[0].ToVector3();
            List<XYZ> c = new List<XYZ>(1);
            if (parts.Length > 4) Lire(parts[4], c);
            if (c.Count == 1) _centre = c[0].ToVector3();
            else _centre = MilieuDesBlocs();
        }

        // Ancienne sauvegarde sans centre : milieu des blocs posés en plan ; en hauteur, la plus basse couche presque
        // complète (le pied des murs : les fondations ont moins de blocs, les créneaux aussi).
        static Vector3 MilieuDesBlocs()
        {
            if (_poses.Count == 0) return _origine;
            long sx = 0, sz = 0;
            var parCouche = new Dictionary<int, int>();
            int max = 0;
            for (int i = 0; i < _poses.Count; i++)
            {
                XYZ p = _poses[i];
                sx += p.x; sz += p.z;
                int n;
                parCouche.TryGetValue(p.y, out n);
                parCouche[p.y] = ++n;
                if (n > max) max = n;
            }
            int y = int.MaxValue;
            foreach (KeyValuePair<int, int> kv in parCouche) if (kv.Value * 5 >= max * 4 && kv.Key < y) y = kv.Key;
            if (y == int.MaxValue) y = _poses[0].y;
            return new Vector3((float)sx / _poses.Count, y, (float)sz / _poses.Count);
        }

        static void Lire(string s, List<XYZ> l)
        {
            if (string.IsNullOrEmpty(s)) return;
            string[] blocs = s.Split('|');
            for (int i = 0; i < blocs.Length; i++)
            {
                string[] c = blocs[i].Split(',');
                int x, y, z;
                if (c.Length == 3 && Entier(c[0], out x) && Entier(c[1], out y) && Entier(c[2], out z)) l.Add(new XYZ(x, y, z));
            }
        }

        static bool Entier(string s, out int v)
        {
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
        }

        // ---------- plan ----------

        static void Calculer(Vector3 cristal, Vector3 joueur)
        {
            int cx = Mathf.RoundToInt(cristal.x), cz = Mathf.RoundToInt(cristal.z), cy = Mathf.RoundToInt(cristal.y);
            int sol = Sol(cx, cz, cy + 6, cy - 20);
            if (sol == int.MinValue) sol = cy - 1;
            int baseY = sol + 1;

            // orientation : 0 = porte vers +Z, 1 = -Z, 2 = +X, 3 = -X
            Vector3 d = joueur - cristal;
            int sens = Mathf.Abs(d.x) > Mathf.Abs(d.z) ? (d.x >= 0 ? 2 : 3) : (d.z >= 0 ? 0 : 1);

            var hauteurs = new Dictionary<long, int>();   // colonne locale -> nombre de couches au-dessus de baseY
            var dessus = new List<int>(128);              // blocs isolés en hauteur : lx, couche, lz (créneaux, toit)

            // enceinte et porte
            for (int lx = -Rayon; lx <= Rayon; lx++)
                for (int lz = -Rayon; lz <= Rayon; lz++)
                {
                    bool bord = lx == -Rayon || lx == Rayon || lz == -Rayon || lz == Rayon;
                    if (!bord) continue;
                    if (lz == Rayon && Math.Abs(lx) <= 1) continue;              // porte
                    Hauteur(hauteurs, lx, lz, HauteurMur);
                    if (((lx + lz) & 1) == 0 && !Tour(lx, lz) && !(lz == Rayon && Math.Abs(lx) == 2))
                        { dessus.Add(lx); dessus.Add(HauteurMur); dessus.Add(lz); }   // créneau
                }
            // tours aux coins avant
            for (int s = -1; s <= 1; s += 2)
                for (int lx = Rayon - 1; lx <= Rayon + 1; lx++)
                    for (int lz = Rayon - 1; lz <= Rayon + 1; lz++)
                    {
                        Hauteur(hauteurs, s * lx, lz, HauteurTour);
                        if (lx != Rayon && lz != Rayon) { dessus.Add(s * lx); dessus.Add(HauteurTour); dessus.Add(lz); }   // créneaux d'angle
                    }
            // caserne au fond : murs de 3, porte vers le cristal, toit sur toute l'emprise
            for (int lx = -2; lx <= 2; lx++)
                for (int lz = -7; lz <= -3; lz++)
                {
                    bool bord = lx == -2 || lx == 2 || lz == -7 || lz == -3;
                    if (bord && !(lz == -3 && lx == 0)) Hauteur(hauteurs, lx, lz, HauteurMur);
                    dessus.Add(lx); dessus.Add(HauteurMur); dessus.Add(lz);
                }

            // colonnes -> blocs, fondations comprises
            foreach (KeyValuePair<long, int> kv in hauteurs)
            {
                int lx = (int)(kv.Key >> 32) - 1000, lz = (int)(kv.Key & 0xFFFFFFFF) - 1000;
                int wx, wz;
                Monde(cx, cz, sens, lx, lz, out wx, out wz);
                int s0 = Sol(wx, wz, baseY + kv.Value + 2, baseY - FondationMax - 1);
                if (s0 == int.MinValue) continue;                          // vide : colonne sautée
                for (int y = s0 + 1; y < baseY + kv.Value; y++) _aPoser.Add(new XYZ(wx, y, wz));
            }
            for (int i = 0; i + 2 < dessus.Count; i += 3)
            {
                int wx, wz;
                Monde(cx, cz, sens, dessus[i], dessus[i + 2], out wx, out wz);
                int y = baseY + dessus[i + 1];
                if (!Voxel.IsNonEmpty(new XYZ(wx, y - 1, wz)) && !Contient(hauteurs, dessus[i], dessus[i + 2], dessus[i + 1])
                    && !(dessus[i] >= -2 && dessus[i] <= 2 && dessus[i + 2] >= -7 && dessus[i + 2] <= -3)) continue;   // créneau sans appui
                _aPoser.Add(new XYZ(wx, y, wz));
            }
            // du bas vers le haut : chaque bloc a son appui avant d'être posé
            _aPoser.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : (a.x != b.x ? a.x.CompareTo(b.x) : a.z.CompareTo(b.z)));

            // dépôt : deux palettes posées sur le sol, à droite de la caserne
            for (int lz = -6; lz <= -4; lz += 2)
            {
                int wx, wz;
                Monde(cx, cz, sens, 5, lz, out wx, out wz);
                int s0 = Sol(wx, wz, baseY + 3, baseY - 4);
                if (s0 != int.MinValue) _palettes.Add(new XYZ(wx, s0 + 1, wz));
            }
        }

        static bool Tour(int lx, int lz)
        {
            return lz >= Rayon - 1 && Math.Abs(lx) >= Rayon - 1;
        }

        static void Hauteur(Dictionary<long, int> h, int lx, int lz, int n)
        {
            long k = ((long)(lx + 1000) << 32) | (long)(lz + 1000);
            int v;
            if (!h.TryGetValue(k, out v) || v < n) h[k] = n;
        }

        static bool Contient(Dictionary<long, int> h, int lx, int lz, int couche)
        {
            int v;
            return h.TryGetValue(((long)(lx + 1000) << 32) | (long)(lz + 1000), out v) && v >= couche;
        }

        static void Monde(int cx, int cz, int sens, int lx, int lz, out int wx, out int wz)
        {
            switch (sens)
            {
                case 1: wx = cx - lx; wz = cz - lz; break;   // porte vers -Z
                case 2: wx = cx + lz; wz = cz - lx; break;   // porte vers +X
                case 3: wx = cx - lz; wz = cz + lx; break;   // porte vers -X
                default: wx = cx + lx; wz = cz + lz; break;  // porte vers +Z
            }
        }

        // Plus haut voxel plein (terrain ou bloc) de la colonne entre haut et bas, sinon int.MinValue.
        static int Sol(int x, int z, int haut, int bas)
        {
            for (int y = haut; y >= bas; y--)
                if (Voxel.IsNonEmpty(new XYZ(x, y, z))) return y;
            return int.MinValue;
        }

        static long Cle(XYZ p)
        {
            return ((long)(p.x + 100000) << 40) | ((long)(p.y + 100000) << 20) | (long)(p.z + 100000);
        }

        // ---------- image par image ----------

        internal static void Tick()
        {
            if (!_actif) return;
            if (_faction == null) { Reinitialiser(); return; }     // scène changée : la faction a été détruite
            if (!NetworkServer.active) return;
            float t = Time.time;

            // rien avant le niveau prêt (+ 2 s) : ni calcul du plan, ni pose, ni contrôle
            if (!GameSignals.Received(GameSignals.LevelReady)) { _pretDepuis = -1f; return; }
            if (_pretDepuis < 0f)
            {
                _pretDepuis = t;
                if (!_sante && _verifSante > 0f) _verifSante = Mathf.Max(_verifSante, t + DelaiApresNiveauPret + 10f);
            }
            if (t < _pretDepuis + DelaiApresNiveauPret) return;
            if (_calculEnAttente)
            {
                _calculEnAttente = false;
                Calculer(_cristalAttente, _joueurAttente);
                if (_aPoser.Count == 0 && _palettes.Count == 0)
                {
                    _actif = false;
                    Plugin.Log.LogWarning("Rival : aucun bloc de base posable autour du cristal (vide ou relief), base absente.");
                    return;
                }
                Plugin.Log.LogInfo("Rival : niveau prêt, pose de la base (" + _aPoser.Count + " blocs prévus).");
            }

            if (_iPoser < _aPoser.Count) { PoserLot(); return; }
            if (_reessais.Count > 0 && t >= _prochainReessai) { _prochainReessai = t + IntervalleReessai; Reessayer(); }
            if (_palettes.Count > 0)
            {
                for (int i = 0; i < _palettes.Count; i++) Poser(_palettes[i], Blueprints.Pallet);
                _palettes.Clear();
            }
            if (!_annonce && _reessais.Count == 0)
            {
                _annonce = true;
                _verifSante = t + 10f;
                Plugin.Log.LogInfo("Rival : faction " + Cerveau.NomCouleur(_faction) + " (uid " + _faction.ID + "), base posée ("
                                   + _poses.Count + " blocs) en (" + Mathf.RoundToInt(_origine.x) + ", " + Mathf.RoundToInt(_origine.y)
                                   + ", " + Mathf.RoundToInt(_origine.z) + ").");
                _verifSortie = t + 10f;     // graphe de chemin mis à jour après la pose
            }
            // contrôle de la sortie : 10 s après la pose, ou 10 s après le niveau prêt pour une partie chargée
            if (!_sortieControlee && !_fini && _annonce && _reessais.Count == 0 && t >= _pretDepuis + 10f && t >= _verifSortie)
            {
                _sortieControlee = true;
                ControlerSortie(false, true);
            }
            if (_fini || _reparationCoupee || !Plugin.Reparation.Value || t < _prochaineVerif) return;
            _prochaineVerif = t + IntervalleVerif;
            if (!_sante) { if (t >= _verifSante && _verifSante > 0f) Sante(); return; }
            Verifier(t);
        }

        static void PoserLot()
        {
            int fin = Math.Min(_aPoser.Count, _iPoser + ParImage);
            for (; _iPoser < fin; _iPoser++)
            {
                XYZ p = _aPoser[_iPoser];
                Resultat r = Poser(p, Blueprints.Stone_Brick);
                if (r == Resultat.Pose) _poses.Add(p);
                else if (r == Resultat.Obstrue) _reessais.Add(p);
                else if (r == Resultat.Echec) { _iPoser = _aPoser.Count; _reessais.Clear(); return; }   // plan introuvable : abandon
            }
        }

        static void Reessayer()
        {
            for (int i = _reessais.Count - 1; i >= 0; i--)
            {
                XYZ p = _reessais[i];
                Resultat r = Poser(p, Blueprints.Stone_Brick);
                long k = Cle(p);
                int n;
                _essais.TryGetValue(k, out n);
                n++;
                if (r == Resultat.Pose) _poses.Add(p);
                if (r != Resultat.Obstrue || n >= EssaisMax) { _reessais.RemoveAt(i); _essais.Remove(k); }
                else _essais[k] = n;
            }
        }

        static Resultat Poser(XYZ p, Factory.AssetKey cle)
        {
            if (Voxel.IsNonEmpty(p)) return Resultat.Occupe;
            if (!Factory.Exist(cle))
            {
                if (!_signaleCle) { _signaleCle = true; Plugin.Log.LogWarning("Rival : plan " + cle + " introuvable, base non posée."); }
                return Resultat.Echec;
            }
            // Le plan est posé par son transform, et sa case vaut Round(transform + CenterOffset) (BaseVoxelTransform.position) :
            // comme le jeu (BlockEngine.SpawnPlacedBlockGO), retirer le décalage du modèle, sinon le bloc tombe à côté.
            Vector3 decalage = DecalageCentre(cle);
            Blueprint b;
            if (!ObjectPoolSingleton.RequestComponent<Blueprint>(out b, cle, p.ToVector3() - decalage, Quaternion.identity) || b == null)
                return Resultat.Echec;
            try
            {
                BaseVoxelTransform vt = b.GetComponent<BaseVoxelTransform>();
                XYZ casePlan = vt != null ? vt.position : p;
                if (vt != null && casePlan != p)
                {
                    // Repli : le décalage de l'instance diffère de celui du modèle. Déplacer le transform ne garantit pas
                    // que le volume testé par Validate() suive : on relâche le plan et on le redemande à la bonne position,
                    // avec le décalage corrigé, mémorisé pour les poses suivantes. S'il reste un écart, on abandonne.
                    decalage += casePlan.ToVector3() - p.ToVector3();
                    _decalages[cle] = decalage;
                    ObjectPoolSingleton.Release(b.gameObject);
                    b = null;
                    if (!ObjectPoolSingleton.RequestComponent<Blueprint>(out b, cle, p.ToVector3() - decalage, Quaternion.identity) || b == null)
                        return Resultat.Echec;
                    vt = b.GetComponent<BaseVoxelTransform>();
                    XYZ reprise = vt != null ? vt.position : p;
                    if (_diagReprises < 5)
                    {
                        _diagReprises++;
                        Plugin.Log.LogInfo("Rival : plan " + cle + " redemandé (case " + Texte(casePlan) + " au lieu de " + Texte(p)
                                           + "), nouveau décalage " + decalage + ", case obtenue " + Texte(reprise) + ".");
                    }
                    if (reprise != p)
                    {
                        ObjectPoolSingleton.Release(b.gameObject);
                        return Resultat.Obstrue;
                    }
                }
                b.affiliation.NetworkUserCreator = null;
                b.faction = _faction;
                ValidatorComponent v = b.GetComponent<ValidatorComponent>();
                if (v != null && (v.Validate() & ValidationResult.Obstructed) != 0)
                {
                    ObjectPoolSingleton.Release(b.gameObject);
                    return Resultat.Obstrue;
                }
                GameObject go = b.MorphToObject();
                if (_diagPoses < 3 && cle == Blueprints.Stone_Brick)
                {
                    BaseVoxelTransform vr = go != null ? go.GetComponent<BaseVoxelTransform>() : null;
                    XYZ caseReelle = vr != null ? vr.position : p;
                    _diagCases[_diagPoses] = p;
                    _diagReelles[_diagPoses] = caseReelle;
                    _diagObjets[_diagPoses] = go;
                    _diagPoses++;
                    Plugin.Log.LogInfo("Rival : pose n° " + _diagPoses + " : case visée " + Texte(p) + ", décalage du plan " + decalage
                                       + ", case du plan " + Texte(casePlan) + (casePlan != p ? " (plan redemandé)" : "")
                                       + ", bloc créé en " + (vr != null ? Texte(caseReelle) : "?") + ".");
                }
                return Resultat.Pose;
            }
            catch (Exception e)
            {
                Cerveau.Avertir("pose de bloc", e);
                try { ObjectPoolSingleton.Release(b.gameObject); } catch { }
                return Resultat.Obstrue;
            }
        }

        // ---------- réparation ----------

        // Contrôle unique, 10 s après la pose : si moins de la moitié des blocs posés sont lus comme des blocs, la
        // position calculée ne correspond pas à celle du jeu (décalage d'un demi-bloc…) : réparation coupée plutôt
        // que de reposer la base en boucle.
        static void Sante()
        {
            _sante = true;
            int presents = 0;
            for (int i = 0; i < _poses.Count; i++) if (Voxel.IsBlock(_poses[i])) presents++;
            for (int i = 0; i < _diagPoses; i++)
            {
                XYZ c = _diagCases[i];
                int voisins = 0;
                for (int d = 0; d < 6; d++) if (Voxel.IsBlock(c + Voisins[d])) voisins++;
                Plugin.Log.LogInfo("Rival : contrôle n° " + (i + 1) + " : case visée " + Texte(c) + " IsBlock=" + Voxel.IsBlock(c)
                                   + ", case du bloc créé " + Texte(_diagReelles[i]) + " IsBlock=" + Voxel.IsBlock(_diagReelles[i])
                                   + ", voisins bloc " + voisins + "/6, objet " + EtatObjet(_diagObjets[i]) + ".");
            }
            if (_poses.Count > 0 && presents * 2 < _poses.Count)
            {
                // base absente (cases vides) : blocs détruits ou jamais inscrits. Une seule nouvelle pose, sinon coupure.
                int vides = 0;
                for (int i = 0; i < _poses.Count; i++) if (!Voxel.IsNonEmpty(_poses[i])) vides++;
                if (!_reposee && vides * 2 >= _poses.Count)
                {
                    _reposee = true;
                    _sante = false;
                    _annonce = false;
                    _aPoser.Clear();
                    for (int i = 0; i < _poses.Count; i++) if (!Voxel.IsNonEmpty(_poses[i])) _aPoser.Add(_poses[i]);
                    _aPoser.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : (a.x != b.x ? a.x.CompareTo(b.x) : a.z.CompareTo(b.z)));
                    for (int i = _poses.Count - 1; i >= 0; i--) if (!Voxel.IsNonEmpty(_poses[i])) _poses.RemoveAt(i);
                    _iPoser = 0;
                    _diagPoses = 0;
                    for (int i = 0; i < _diagObjets.Length; i++) _diagObjets[i] = null;
                    Plugin.Log.LogWarning("Rival : base vérifiée, " + presents + "/" + (_poses.Count + _aPoser.Count) + " blocs lus, "
                                          + vides + " cases vides : base absente, nouvelle pose de " + _aPoser.Count + " blocs.");
                    return;
                }
                _reparationCoupee = true;
                Plugin.Log.LogWarning("Rival : base vérifiée, " + presents + "/" + _poses.Count + " blocs lus à leur place ("
                                      + vides + " cases vides" + (_reposee ? ", après une nouvelle pose" : "") + ") : réparation coupée.");
            }
            else Plugin.Log.LogInfo("Rival : base vérifiée, " + presents + "/" + _poses.Count + " blocs en place.");
        }

        static string EtatObjet(GameObject go)
        {
            if (ReferenceEquals(go, null)) return "non suivi";
            if (go == null) return "détruit";
            BaseVoxelTransform vt = go.GetComponent<BaseVoxelTransform>();
            return go.name + (go.activeInHierarchy ? " actif" : " inactif") + (vt != null ? " en " + Texte(vt.position) : "");
        }

        static void Verifier(float t)
        {
            bool dus = false;
            for (int i = 0; i < _poses.Count; i++)
            {
                XYZ p = _poses[i];
                long k = Cle(p);
                if (_abandonnes.Count > 0 && _abandonnes.Contains(k)) continue;
                if (Voxel.IsBlock(p)) { if (_manquants.Count > 0) _manquants.Remove(k); continue; }
                float depuis;
                if (!_manquants.TryGetValue(k, out depuis)) _manquants[k] = t;
                else if (t - depuis >= DelaiReparation) dus = true;
            }
            if (!dus) return;

            // sortie : si reposer tous les blocs dus fermerait la base, le chemin de sortie actuel est laissé ouvert.
            // Recherche refaite seulement si l'ensemble des blocs dus change (signature : nombre, somme, ou exclusif des
            // clés) ou toutes les 60 s ; sinon les cases protégées du dernier contrôle restent (pas de recherche toutes les
            // 5 s pendant un siège).
            _bouches.Clear();
            long somme = 0, ou = 0;
            for (int i = 0; i < _poses.Count; i++)
            {
                long k = Cle(_poses[i]);
                float depuis;
                if (_manquants.TryGetValue(k, out depuis) && t - depuis >= DelaiReparation && _bouches.Add(k)) { somme += k; ou ^= k; }
            }
            if (_bouches.Count != _sigNombre || somme != _sigSomme || ou != _sigOu || t - _sigDepuis >= 60f)
            {
                _sigNombre = _bouches.Count; _sigSomme = somme; _sigOu = ou; _sigDepuis = t;
                _protegees.Clear();
                if (!ControlerSortie(true, false))
                {
                    // fermée une fois réparée : chemin de sortie d'aujourd'hui (sans simulation), protégé
                    if (ControlerSortie(false, false)) ProtegerChemin();
                }
            }
            _bouches.Clear();

            // ennemis proches : une seule recherche par passage, seulement quand un bloc est à reposer
            _ennemis.Clear();
            Labor[] tous = UnityEngine.Object.FindObjectsOfType<Labor>();
            for (int i = 0; i < tous.Length; i++)
            {
                Labor l = tous[i];
                if (l == null) continue;
                Faction f = l.faction;
                if (f == null || f == _faction) continue;
                if (Affiliation.GetRelation(_faction, f) != Affiliation.Relation.Enemy) continue;   // les deux sens
                _ennemis.Add(l.transform.position);
            }

            int repares = 0;
            for (int i = 0; i < _poses.Count && repares < ReparationsParPassage; i++)
            {
                XYZ p = _poses[i];
                long k = Cle(p);
                float depuis;
                if (!_manquants.TryGetValue(k, out depuis) || t - depuis < DelaiReparation) continue;
                if (EnnemiProche(p.ToVector3())) continue;
                if (_protegees.Count > 0 && _protegees.Contains(k))
                {
                    _manquants.Remove(k);
                    _echecsReparation.Remove(k);
                    if (_abandonnes.Add(k))
                        Plugin.Log.LogInfo("Rival : bloc de base " + Texte(p) + " laissé ouvert : le reposer fermerait la dernière sortie à pied de la base ("
                                           + _abandonnes.Count + " bloc(s) abandonné(s) en tout).");
                    continue;
                }
                Resultat r = Poser(p, Blueprints.Stone_Brick);
                if (r == Resultat.Pose) { repares++; _manquants.Remove(k); _echecsReparation.Remove(k); }
                else if (r == Resultat.Occupe) Abandonner(k);              // autre chose à la place : rien à faire
                else if (r == Resultat.Echec) break;
                else
                {
                    int n;
                    _echecsReparation.TryGetValue(k, out n);
                    if (++n >= EchecsReparationMax) Abandonner(k); else _echecsReparation[k] = n;
                }
            }
            if (repares > 0)
            {
                int attente = 0;
                for (int i = 0; i < _poses.Count; i++) if (_manquants.ContainsKey(Cle(_poses[i]))) attente++;
                Plugin.Log.LogInfo(repares == 1
                    ? "Rival : bloc réparé (" + attente + " en attente)"
                    : "Rival : " + repares + " blocs réparés (" + attente + " en attente)");
            }
        }

        // Bloc laissé de côté jusqu'au prochain chargement : il ne déclenche plus de réparation ni de recherche d'ennemis.
        static void Abandonner(long k)
        {
            _manquants.Remove(k);
            _echecsReparation.Remove(k);
            if (_abandonnes.Add(k))
                Plugin.Log.LogInfo("Rival : bloc de base abandonné (place prise ou obstruée), " + _abandonnes.Count + " en tout.");
        }

        // ---------- sortie de la base ----------

        // Recherche orientée depuis le cristal jusqu'à une case hors de l'enceinte (Rayon + 2, Chebyshev). simuler : les blocs
        // à reposer (_bouches) comptent comme pleins. journal : ligne complète ; sinon une ligne seulement si l'état change
        // (hors simulation). Vrai si une sortie existe (ou si le contrôle est impossible : rien n'est alors bloqué).
        static bool ControlerSortie(bool simuler, bool journal)
        {
            XYZ dep;
            if (!RechercheOrientee.CaseDepart(_centre, 3, 6, out dep))
            {
                if (!simuler && (journal || _etatSortie != 3))
                    Plugin.Log.LogWarning("Rival : sortie de la base non contrôlée : aucune case marchable près du cristal ("
                                          + Texte(XYZ.FromVector3(_centre)) + ").");
                if (!simuler) _etatSortie = 3;
                return true;
            }
            XYZ c = XYZ.FromVector3(_centre);
            bool grimpe;     // non utilisé : la base se contrôle escalade comprise
            _rechSortie.Reference = Attaque.SoldatReference(Cerveau.FactionRival, _centre, out grimpe);   // portes fermées
            if (!_rechSortie.DemarrerSortie(dep, c, Rayon + 2, Rayon + 5, HauteurBoiteSortie, MaxCasesSortie, true, simuler ? _bouches : null))
            {
                if (!simuler) _etatSortie = 3;
                return true;
            }
            _rechSortie.Avancer(int.MaxValue);
            if (_rechSortie.Erreur) { if (!simuler) _etatSortie = 3; return true; }
            if (_rechSortie.Tronque && !_rechSortie.Atteint)
            {
                // plafond de cases atteint sans conclure : contrôle impossible, rien n'est bloqué
                if (!simuler && (journal || _etatSortie != 3))
                    Plugin.Log.LogWarning("Rival : sortie de la base non contrôlée : recherche arrêtée au plafond de " + MaxCasesSortie + " cases.");
                if (!simuler) _etatSortie = 3;
                return true;
            }
            bool ouverte = _rechSortie.Atteint;
            if (simuler) return ouverte;
            int avant = _etatSortie;
            _etatSortie = ouverte ? 1 : 2;
            if (!journal && avant == _etatSortie) return ouverte;
            if (ouverte)
            {
                _rechSortie.Chemin(_rechSortie.CleFin, _cheminSortie);
                XYZ mur = _cheminSortie.Count > 0 ? _cheminSortie[_cheminSortie.Count - 1] : dep;
                for (int i = 0; i < _cheminSortie.Count; i++)
                {
                    XYZ q = _cheminSortie[i];
                    if (Math.Max(Math.Abs(q.x - c.x), Math.Abs(q.z - c.z)) >= Rayon) { mur = q; break; }
                }
                Plugin.Log.LogInfo("Rival : base, sortie praticable à pied : passage du mur en " + Texte(mur) + ", "
                                   + _cheminSortie.Count + " cases du cristal " + Texte(c) + " jusqu'à l'extérieur ("
                                   + _rechSortie.Visites + " cases parcourues).");
            }
            else
                Plugin.Log.LogWarning("Rival : base fermée : aucune sortie praticable à pied depuis le cristal " + Texte(c) + " ("
                                      + _rechSortie.Visites + " cases parcourues dans l'enceinte) ; les soldats ne pourront pas sortir attaquer.");
            return ouverte;
        }

        // Cases du chemin de sortie trouvé (dans l'enceinte et la rangée de murs), et les deux au-dessus : la réparation n'y
        // repose aucun bloc.
        static void ProtegerChemin()
        {
            _protegees.Clear();
            _rechSortie.Chemin(_rechSortie.CleFin, _cheminSortie);
            XYZ c = XYZ.FromVector3(_centre);
            for (int i = 0; i < _cheminSortie.Count; i++)
            {
                XYZ q = _cheminSortie[i];
                if (Math.Max(Math.Abs(q.x - c.x), Math.Abs(q.z - c.z)) > Rayon + 1) continue;
                for (int h = 0; h <= 2; h++) _protegees.Add(Cle(new XYZ(q.x, q.y + h, q.z)));
            }
        }

        static bool EnnemiProche(Vector3 p)
        {
            float r2 = RayonEnnemi * RayonEnnemi;
            for (int i = 0; i < _ennemis.Count; i++) if ((_ennemis[i] - p).sqrMagnitude <= r2) return true;
            return false;
        }
    }
}

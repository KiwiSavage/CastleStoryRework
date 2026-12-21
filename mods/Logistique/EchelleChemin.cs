// Échelle utilisable (v0.23) : dans Castle Story, un Bricktron ne se hisse que sur une marche d'un bloc ; le système
// d'échelle du studio (type de branche « Ladder ») a été retiré. Ici :
//   1. CHEMINS : chaque colonne d'échelles construites (contiguës, même mur) relie la case au pied de la colonne à la case
//      sur le dessus du mur, juste derrière le haut de la colonne. Le lien est ajouté aux voisins du nœud de chemin
//      (TerrainPathNode.Init, postfix) ; quand les colonnes changent, les cases concernées sont marquées « à refaire »
//      (TestPathfinding.DirtyVoxels) : le jeu reconstruit lui-même les niveaux de détail et les régions connues.
//   2. MOUVEMENT : quand un Bricktron se trouve au bout d'un lien et que son prochain point de passage est l'autre bout,
//      le plugin le fait monter (ou descendre) le long de l'échelle à vitesse régulière, face au mur ; pendant ce temps
//      les contrôles « sol sous les pieds » et « chemin bloqué » du jeu sont suspendus pour lui.
//   3. (0.1.2) Départ aussi depuis une case voisine du bout, un grimpeur à la fois par colonne (les autres attendent leur
//      tour sur place), arrivée posée sur le sol réel du bout, nouveau balayage si la case d'arrivée n'est plus
//      praticable ; mesures mémoire autour des changements d'échelle (EchelleMemoire).
using System;
using System.Collections.Generic;
using Brix.Engine;
using Brix.Game.AI;
using Brix.Game.AI.Pathfinding;
using Brix.Game.Components.Volumes;
using Brix.Game.Semantique;
using Brix.Pathfinding;
using Brix.Pathfinding.Test;
using HarmonyLib;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Logistique
{
    public class EchelleChemin : MonoBehaviour
    {
        // ---------------------------------------------------------------- colonnes et liens
        class Link { public XYZ other; public int weight; public Vector3 wallDir; public float climbX, climbZ; }
        static Dictionary<XYZ, Link> _links = new Dictionary<XYZ, Link>();
        static float _nextScan, _nextDemo, _dernierComplet = -100f;

        // v0.30.6 : démolition des échelles. Un plan de démolition (« anti-plan ») posé sur une échelle n'était jamais
        // exécuté : les cases d'accès sont dans le vide (échelle en hauteur, cases de l'échelle occupées). Une fois le
        // plan validé (commit), le plugin l'exécute lui-même après 2 s, comme si un ouvrier l'avait terminé
        // (Blueprint.MorphToObject : la structure est retirée, le plan disparaît, matériaux rendus par la démolition
        // remboursée). Hôte seulement.
        static readonly Dictionary<int, float> _antiSeen = new Dictionary<int, float>();
        // 0.1.1 : collections et accès au champ réutilisés (avant : HashSet, liste et Traverse alloués chaque seconde ; « commited » est un champ public)
        static readonly HashSet<int> _antiVivants = new HashSet<int>();
        static readonly List<int> _antiPartis = new List<int>();
        static void DemolishLadders()
        {
            if (Time.realtimeSinceStartup < _nextDemo) return;
            _nextDemo = Time.realtimeSinceStartup + 1f;
            if (Echelle.Count == 0) return;
            try
            {
                if (!UnityEngine.Networking.NetworkServer.active) return;
                var alive = _antiVivants; alive.Clear();
                foreach (Brix.Game.Components.Blueprint bp in FindObjectsOfType<Brix.Game.Components.Blueprint>())
                {
                    if (bp == null || !bp.IsAnti) continue;
                    if (!bp.commited) continue;
                    var v = bp.GetComponent<IVolume>();
                    if (v == null) continue;
                    bool ladder = false;
                    foreach (var item in VolumeRegistry.VolumesWithPropertyAt(v.blueprint, VProperty.occupy))
                        if (item != null && item.GameObject != null && item.GameObject.GetComponent<EchelleMarqueur>() != null) { ladder = true; break; }
                    if (!ladder) continue;
                    int id = bp.GetInstanceID();
                    alive.Add(id);
                    float t0;
                    if (!_antiSeen.TryGetValue(id, out t0)) { _antiSeen[id] = Time.realtimeSinceStartup; continue; }
                    if (Time.realtimeSinceStartup - t0 < 2f) continue;
                    _antiSeen.Remove(id);
                    bp.MorphToObject();
                    Plugin.Log.LogInfo("[Échelle] démolition d'une échelle exécutée (plan de démolition validé).");
                }
                if (_antiSeen.Count > 0)
                {
                    var gone = _antiPartis; gone.Clear();
                    foreach (int k in _antiSeen.Keys) if (!alive.Contains(k)) gone.Add(k);
                    for (int i = 0; i < gone.Count; i++) _antiSeen.Remove(gone[i]);
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] démolition : " + e.Message); _nextDemo = Time.realtimeSinceStartup + 30f; }
        }
        // case d'une échelle reliée → (pied, haut) de sa colonne
        static Dictionary<XYZ, KeyValuePair<XYZ, XYZ>> _cols = new Dictionary<XYZ, KeyValuePair<XYZ, XYZ>>();
        static int _columns;

        internal static void Init(Harmony h)
        {
            InitOrders(h);
            // 0.1.0 : liens de chemin par le point d'extension commun du plugin IA (LiensChemin, partagé avec les portails)
            LiensChemin.Enregistrer(new SourceEchelle());
            // 0.1.2 : « chemin bloqué » suspendu aussi pour un Bricktron qui attend son tour ou qui va partir (bout visé à une case)
            try
            {
                h.Patch(AccessTools.Method(typeof(Locomotion4), "PathBlockedAt"),
                    prefix: new HarmonyMethod(typeof(EchelleChemin).GetMethod("SkipBlocked")));
                Plugin.Log.LogInfo("Patch OK : Locomotion4.PathBlockedAt (échelle : montée, attente, départ)");
            }
            catch (Exception e) { Plugin.Log.LogError("Patch Locomotion4.PathBlockedAt (échelle) : " + e.Message); }
            // le jeu replace le Bricktron à chaque image selon l'animation (TargetMatcher) : suspendu pendant la montée
            // et pendant l'attente au bout de l'échelle (il reste sur place)
            try
            {
                h.Patch(AccessTools.Method(typeof(Locomotion4), "ComputeAnimatorMotion"),
                    prefix: new HarmonyMethod(typeof(EchelleChemin).GetMethod("SkipMotion")));
                Plugin.Log.LogInfo("Patch OK : Locomotion4.ComputeAnimatorMotion (échelle)");
            }
            catch (Exception e) { Plugin.Log.LogError("Patch Locomotion4.ComputeAnimatorMotion (échelle) : " + e.Message); }
            try
            {
                h.Patch(AccessTools.Method(typeof(Locomotion4), "CheckSnapToFloor"),
                    prefix: new HarmonyMethod(typeof(EchelleChemin).GetMethod("SkipWhileClimbing")));
                Plugin.Log.LogInfo("Patch OK : Locomotion4.CheckSnapToFloor (échelle)");
            }
            catch (Exception e) { Plugin.Log.LogError("Patch Locomotion4.CheckSnapToFloor (échelle) : " + e.Message); }
            // 0.1.2 : mesures mémoire (rapport du 18/12 : tas +1,2 Go quand l'échelle est reliée)
            EchelleMemoire.Init(h);
        }

        // ---------------------------------------------------------------- ordre « emprunter l'échelle »
        // Bricktron(s) sélectionné(s) + clic sur une échelle reliée : le jeu donne soit un ordre « aller vers ce volume »
        // (clic sur l'objet), soit « aller à cette position » (point touché sur l'échelle). Dans les deux cas on remplace la
        // destination par l'autre bout de la colonne : le haut si le Bricktron est en bas, le pied s'il est en haut.
        static System.Reflection.MethodInfo _moveTo;
        static void InitOrders(Harmony h)
        {
            try
            {
                Type dop = AccessTools.TypeByName("Brix.Game.AI.DirectOrderProject") ?? AccessTools.TypeByName("DirectOrderProject");
                if (dop == null) { Plugin.Log.LogWarning("[Échelle] ordres : DirectOrderProject introuvable."); return; }
                _moveTo = AccessTools.Method(dop, "AddMoveToGoal");
                System.Reflection.MethodInfo vol = AccessTools.Method(dop, "AddMoveToVolumeGoal");
                if (_moveTo != null)
                    h.Patch(_moveTo, prefix: new HarmonyMethod(typeof(EchelleChemin).GetMethod("MoveToPrefix")));
                if (vol != null)
                    h.Patch(vol, prefix: new HarmonyMethod(typeof(EchelleChemin).GetMethod("MoveToVolumePrefix")));
                Plugin.Log.LogInfo("[Échelle] ordre « emprunter l'échelle » : " + Sig(_moveTo) + " ; " + Sig(vol));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] ordres : " + e.Message); }
        }
        static string Sig(System.Reflection.MethodInfo m)
        {
            if (m == null) return "absent";
            var sb = new System.Text.StringBuilder(m.Name + "(");
            foreach (var p in m.GetParameters()) sb.Append(p.ParameterType.Name + " ");
            return sb.Append(")").ToString();
        }

        static XYZ? CellOf(object v)
        {
            if (v is Vector3) return XYZ.FromVector3((Vector3)v);
            if (v is XYZ) return (XYZ)v;
            return null;
        }

        // destination de l'autre bout de colonne pour ce Bricktron, si « cell » est une case d'échelle reliée
        static bool LadderDest(Component who, XYZ cell, bool strictlyAboveFoot, out XYZ dest)
        {
            dest = default(XYZ);
            KeyValuePair<XYZ, XYZ> col;
            if (!_cols.TryGetValue(cell, out col)) return false;
            if (strictlyAboveFoot && cell.y <= col.Key.y) return false;   // clic au sol au pied : ordre normal
            float y = who == null ? col.Key.y : who.transform.position.y;
            dest = y < (col.Key.y + col.Value.y) * 0.5f ? col.Value : col.Key;
            return true;
        }

        public static void MoveToPrefix(object[] __args)
        {
            try
            {
                if (_cols.Count == 0 || __args == null || __args.Length < 2) return;
                XYZ? cell = CellOf(__args[1]);
                if (!cell.HasValue) return;
                XYZ dest;
                // le point touché sur l'échelle peut tomber sur la case de l'échelle ou juste devant
                XYZ c0 = cell.Value;
                Component who = __args[0] as Component;
                if (!LadderDest(who, c0, true, out dest))
                {
                    bool found = false;
                    foreach (XYZ off in Around)
                        if (off.y == 0 && LadderDest(who, c0 + off, true, out dest)) { found = true; break; }
                    if (!found) return;
                }
                __args[1] = __args[1] is Vector3 ? (object)dest.ToVector3() : dest;
                Plugin.Log.LogInfo("[Échelle] ordre : " + (who != null ? who.name : "?") + " emprunte l'échelle vers " + dest + ".");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] ordre : " + e.Message); }
        }

        public static bool MoveToVolumePrefix(object[] __args)
        {
            try
            {
                if (_cols.Count == 0 || _moveTo == null || __args == null || __args.Length < 2) return true;
                GameObject target = __args[1] as GameObject;
                if (target == null && __args[1] is Component) target = ((Component)__args[1]).gameObject;
                EchelleMarqueur m = target == null ? null : target.GetComponentInParent<EchelleMarqueur>();
                if (m == null) return true;
                Component who = __args[0] as Component;
                XYZ cell = XYZ.FromVector3(m.transform.position + Vector3.up * 0.1f), dest;
                if (!LadderDest(who, cell, false, out dest) && !LadderDest(who, cell + XYZ.up, false, out dest))
                {
                    Plugin.Log.LogInfo("[Échelle] ordre : cette échelle n'est pas reliée (colonne incomplète), ordre normal.");
                    return true;
                }
                // on remplace par « aller à » l'autre bout (mêmes options : ordre en file si demandé)
                var ps = _moveTo.GetParameters();
                var args = new object[ps.Length];
                args[0] = __args[0];
                args[1] = ps[1].ParameterType == typeof(Vector3) ? (object)dest.ToVector3() : dest;
                for (int i = 2; i < ps.Length; i++)
                {
                    Type pt = ps[i].ParameterType;
                    args[i] = pt.IsValueType ? Activator.CreateInstance(pt) : null;
                }
                // dernier booléen de l'ordre d'origine = mise en file d'attente (Maj)
                if (ps.Length >= 3 && ps[ps.Length - 1].ParameterType == typeof(bool) && __args[__args.Length - 1] is bool)
                    args[ps.Length - 1] = __args[__args.Length - 1];
                _moveTo.Invoke(null, args);
                Plugin.Log.LogInfo("[Échelle] ordre : " + (who != null ? who.name : "?") + " emprunte l'échelle vers " + dest + ".");
                return false;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] ordre (volume) : " + (e.InnerException ?? e).Message); return true; }
        }

        // Source de liens « échelle » : liens pied ↔ haut des colonnes, montée/descente le long de l'échelle
        sealed class SourceEchelle : SourceLiens
        {
            public override int Ordre { get { return 20; } }
            public override bool Vide { get { return _links.Count == 0; } }
            public override bool Occupe { get { return _climbing.Count > 0 || _attente.Count > 0; } }
            public override void Branches(TerrainPathNode noeud, TestTerrainLod lod, XYZ at)
            {
                Link l;
                if (_links.TryGetValue(at, out l)) LiensChemin.AjouterBranche(noeud, lod, l.other, l.weight);
            }
            public override bool Poursuivre(Locomotion4 l)
            {
                Climb c;
                if (_climbing.TryGetValue(l, out c)) { Step(l, c); return true; }
                Attente a;
                if (_attente.Count > 0 && _attente.TryGetValue(l, out a)) return Patienter(l, a);
                return false;
            }
            public override bool Demarrer(Locomotion4 l) { return TryStart(l); }
            // 0.1.2 : l'IA ne « dégage » pas et ne compte pas « bloqué » un Bricktron que nous faisons grimper, qui attend
            // son tour au bout de l'échelle ou qui va partir (Arrets : CheckSnapToFloor, chemins bloqués, arrêts)
            public override bool Pilote(Locomotion4 l) { return Retenu(l); }
            // 0.1.1 : pied → haut (et retour) de chaque colonne, pour que l'IA réunisse les régions des deux bouts (LiensRegions)
            public override void Paires(List<XYZ> de, List<XYZ> vers)
            {
                foreach (KeyValuePair<XYZ, Link> kv in _links) { de.Add(kv.Key); vers.Add(kv.Value.other); }
            }
        }

        // Recalcule les colonnes à partir des échelles construites (EchelleMarqueur).
        // 0.1.1 (rapport du 13/12 : le tas grossit d'environ 1 Go par segment d'échelle, freezes du ramasse-miettes) :
        // balayage sans allocation (clés numériques au lieu de chaînes « x;z;mur », collections réutilisées, textes de
        // diagnostic construits seulement quand l'état d'une colonne change), relancé quand une échelle change
        // (Echelle.Version), toutes les 2 s tant qu'une colonne n'est pas reliée en entier (le mur se construit), sinon
        // toutes les 10 s. Mesures (durée, mémoire) journalisées au-delà d'un seuil.
        // Colonne incomplète (rapport du 13/12 : colonne x=528 z=602, échelles y140–149, « pas de sol au-dessus du mur »
        // puis Bricktrons bloqués en hauteur) : lien PARTIEL entre le pied le plus bas trouvé et le dessus de mur le plus
        // haut trouvé derrière un des segments, au lieu d'aucun lien.
        static readonly Vector3[] Murs = { Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
        static readonly XYZ[] MursXYZ = { new XYZ(-1, 0, 0), new XYZ(1, 0, 0), new XYZ(0, 0, 1), new XYZ(0, 0, -1) };
        static readonly List<XYZ> _echCases = new List<XYZ>();
        static readonly List<int> _echMurs = new List<int>();
        static readonly Dictionary<XYZ, int> _hauteurs = new Dictionary<XYZ, int>();
        static readonly Dictionary<long, List<int>> _groupes = new Dictionary<long, List<int>>();
        static readonly Dictionary<long, int> _premiere = new Dictionary<long, int>();   // colonne → indice de sa première échelle
        static readonly Stack<List<int>> _reserveListes = new Stack<List<int>>();
        static readonly Dictionary<XYZ, Link> _liensB = new Dictionary<XYZ, Link>();
        static readonly Dictionary<XYZ, KeyValuePair<XYZ, XYZ>> _colsB = new Dictionary<XYZ, KeyValuePair<XYZ, XYZ>>();
        static readonly HashSet<XYZ> _sale = new HashSet<XYZ>();
        static readonly Dictionary<XYZ, int> _etatColonne = new Dictionary<XYZ, int>();   // pied de colonne → code d'état journalisé
        static readonly List<XYZ> _etatVus = new List<XYZ>();
        static readonly System.Diagnostics.Stopwatch _chrono = new System.Diagnostics.Stopwatch();
        static int _versionVue = -1, _incompletes, _sansLien, _partielles;
        static int _logEchelles = -1, _logCols = -1, _logPartielles = -1, _logSansLien = -1;
        // suivi de la mise à jour des chemins par le jeu après un changement de liens
        static float _saleAt = -1f, _saleMinute;
        static long _saleMem;
        static int _saleGc, _saleCompte;

        static long Cle(int x, int z, int mur) { return ((long)(x & 0xFFFFFF) << 32) | ((long)(z & 0xFFFFFF) << 4) | (long)mur; }

        static List<int> Liste()
        {
            if (_reserveListes.Count > 0) return _reserveListes.Pop();
            return new List<int>(8);
        }

        static void ViderGroupes()
        {
            foreach (List<int> ys in _groupes.Values) { ys.Clear(); _reserveListes.Push(ys); }
            _groupes.Clear();
            _premiere.Clear();
        }

        // Seuils des mesures : plus de 20 ms ou plus de 4 Mo alloués. « detail » n'est construit qu'au-delà.
        // Relecture 0.1.1 : un avertissement par minute au plus (les dépassements tus sont comptés dans le suivant).
        static int _dernierAvert = int.MinValue, _avertsTus;
        internal static bool Depasse(System.Diagnostics.Stopwatch c, long mem0, out string detail)
        {
            detail = null;
            long ms = c.ElapsedMilliseconds;
            long d = GC.GetTotalMemory(false) - mem0;
            if (ms < 20 && d < 4L * 1024 * 1024) return false;
            int t = Environment.TickCount;
            if (_dernierAvert != int.MinValue && unchecked(t - _dernierAvert) < 60000) { _avertsTus++; return false; }
            _dernierAvert = t;
            detail = ms + " ms, mémoire " + (d >= 0 ? "+" : "") + (d / (1024 * 1024)) + " Mo" + (_avertsTus > 0 ? " (+" + _avertsTus + " dépassement(s) tus depuis la minute précédente)" : "");
            _avertsTus = 0;
            return true;
        }

        static void Scan(bool force)
        {
            if (!force && Echelle.Version == _versionVue) return;
            bool versionChangee = Echelle.Version != _versionVue;
            _versionVue = Echelle.Version;
            _chrono.Reset(); _chrono.Start();
            long mem0 = GC.GetTotalMemory(false);
            long memLiens = mem0, memAvantMarquage = 0, memApresMarquage = 0;
            _echCases.Clear(); _echMurs.Clear(); _hauteurs.Clear();
            foreach (EchelleMarqueur m in Echelle.Markers)
            {
                if (m == null || !m.isActiveAndEnabled) continue;
                Transform t = m.transform;
                Vector3 wd = t.TransformDirection(Vector3.left);  // le mur est du côté -x de l'objet
                int mur = Mathf.Abs(wd.x) >= Mathf.Abs(wd.z) ? (wd.x < 0 ? 0 : 1) : (wd.z > 0 ? 2 : 3);
                XYZ cell = XYZ.FromVector3(t.position + Vector3.up * 0.1f);
                // le mur doit être plein : sinon on essaie les autres directions horizontales
                if (!Voxel.IsFull(cell + MursXYZ[mur]))
                    for (int d = 0; d < 4; d++)
                        if (Voxel.IsFull(cell + MursXYZ[d])) { mur = d; break; }
                _echCases.Add(cell); _echMurs.Add(mur);
                _hauteurs[cell] = m.Half ? 1 : 2;
            }
            // regroupement par colonne : même x, z, mur ; échelles empilées tous les 2 blocs
            ViderGroupes();
            for (int i = 0; i < _echCases.Count; i++)
            {
                XYZ c = _echCases[i];
                long k = Cle(c.x, c.z, _echMurs[i]);
                List<int> ys; if (!_groupes.TryGetValue(k, out ys)) { ys = Liste(); _groupes[k] = ys; _premiere[k] = i; }
                ys.Add(c.y);
            }
            _liensB.Clear(); _colsB.Clear();
            int cols = 0, incompletes = 0, sansLien = 0, partielles = 0;
            _etatVus.Clear();
            foreach (var g in _groupes)
            {
                int mur = (int)(g.Key & 0xF);
                List<int> ys = g.Value;
                XYZ premiere = _echCases[_premiere[g.Key]];
                int x = premiere.x, z = premiere.z;
                Vector3 wd = Murs[mur];
                XYZ w = MursXYZ[mur];
                ys.Sort();
                int start = 0;
                for (int i = 1; i <= ys.Count; i++)
                {
                    int hPrev = H(_hauteurs, x, ys[i - 1], z);
                    if (i < ys.Count && ys[i] - ys[i - 1] <= hPrev) continue;
                    int fin = i;          // segments [start, fin)
                    int debut = start;
                    start = i;
                    XYZ bottom = new XYZ(x, ys[debut], z), top = new XYZ(x, ys[fin - 1] + hPrev - 1, z);
                    // pied : le plus bas trouvé, segment par segment en montant
                    XYZ foot = default(XYZ); int segPied = -1;
                    for (int j = debut; j < fin && segPied < 0; j++)
                        if (Pied(new XYZ(x, ys[j], z), w, out foot)) segPied = j;
                    // haut : le dessus de mur le plus haut trouvé derrière un segment, en descendant, au-dessus du pied
                    XYZ topNode = default(XYZ); int segHaut = -1;
                    if (segPied >= 0)
                        for (int j = fin - 1; j >= segPied && segHaut < 0; j--)
                        {
                            XYZ segTop = new XYZ(x, ys[j] + H(_hauteurs, x, ys[j], z) - 1, z);
                            if (Sommet(segTop, w, out topNode) && topNode.y > foot.y + 1) segHaut = j;
                        }
                    int etat = segPied < 0 ? 2 : segHaut < 0 ? 3 : (segPied > debut || segHaut < fin - 1) ? 1 : 0;
                    int code = etat * 1000003 ^ (top.y - bottom.y) * 7919 ^ (etat <= 1 ? foot.y * 131 ^ topNode.y : 0);
                    _etatVus.Add(bottom);
                    int ancien;
                    if (!_etatColonne.TryGetValue(bottom, out ancien) || ancien != code)
                    {
                        _etatColonne[bottom] = code;
                        JournalColonne(etat, bottom, top, w, foot, topNode);
                    }
                    if (etat >= 2) { sansLien++; incompletes++; continue; }
                    if (etat == 1) { partielles++; incompletes++; }
                    int weight = 40 + 10 * (topNode.y - foot.y + 2);
                    int colFrom = ys[segPied], colTo = ys[segHaut] + H(_hauteurs, x, ys[segHaut], z) - 1;
                    for (int cy = colFrom; cy <= colTo; cy++) _colsB[new XYZ(x, cy, z)] = new KeyValuePair<XYZ, XYZ>(foot, topNode);
                    Link ab, ba;
                    // liens inchangés : mêmes objets (rien d'alloué)
                    if (!_links.TryGetValue(foot, out ab) || !(ab.other == topNode) || ab.climbX != x || ab.climbZ != z)
                        ab = new Link { other = topNode, weight = weight, wallDir = wd, climbX = x, climbZ = z };
                    if (!_links.TryGetValue(topNode, out ba) || !(ba.other == foot) || ba.climbX != x || ba.climbZ != z)
                        ba = new Link { other = foot, weight = weight + 60, wallDir = wd, climbX = x, climbZ = z };
                    _liensB[foot] = ab;
                    _liensB[topNode] = ba;
                    cols++;
                }
            }
            // états des colonnes disparues : oubliés (la colonne sera rejournalisée si elle revient)
            if (_etatColonne.Count > _etatVus.Count)
            {
                _sale.Clear();
                foreach (XYZ k in _etatColonne.Keys) _sale.Add(k);
                for (int i = 0; i < _etatVus.Count; i++) _sale.Remove(_etatVus[i]);
                foreach (XYZ k in _sale) _etatColonne.Remove(k);
                _sale.Clear();
            }
            _incompletes = incompletes; _sansLien = sansLien; _partielles = partielles;
            memLiens = GC.GetTotalMemory(false);
            // les lecteurs (chemins du jeu) voient toujours un dictionnaire complet : nouvelle copie seulement si changement
            if (!SameCols(_colsB, _cols)) _cols = new Dictionary<XYZ, KeyValuePair<XYZ, XYZ>>(_colsB);
            bool change = !Same(_liensB, _links);
            if (change)
            {
                _sale.Clear();
                foreach (XYZ k in _links.Keys) _sale.Add(k);
                foreach (XYZ k in _liensB.Keys) _sale.Add(k);
                _links = new Dictionary<XYZ, Link>(_liensB);
                _columns = cols;
                _chrono.Stop();
                memAvantMarquage = GC.GetTotalMemory(false);
                MarquerSaleMesure();
                memApresMarquage = GC.GetTotalMemory(false);
                _chrono.Start();
            }
            if (change || _logEchelles != _echCases.Count || _logCols != cols || _logPartielles != partielles || _logSansLien != sansLien)
            {
                _logEchelles = _echCases.Count; _logCols = cols; _logPartielles = partielles; _logSansLien = sansLien;
                Plugin.Log.LogInfo("[Échelle] " + cols + " colonne(s) d'échelles reliée(s), dont " + partielles + " en partie, "
                    + sansLien + " sans lien (" + _echCases.Count + " échelle(s) construite(s))" + (change ? ", chemins mis à jour." : "."));
            }
            _chrono.Stop();
            // 0.1.2 (rapport du 18/12 : tas +1,2 Go juste avant « 1 colonne(s) reliée(s) ») : taille du tas avant, pendant et
            // après le balayage quand une échelle a changé ; le reste (chemins et régions du jeu) est suivi par EchelleMemoire
            long memFin = GC.GetTotalMemory(false);
            long marquage = change ? memApresMarquage - memAvantMarquage : 0;
            EchelleMemoire.NoterBalayage(memLiens - mem0, marquage);
            if (versionChangee && _lignesMem < 40)
            {
                _lignesMem++;
                Plugin.Log.LogInfo("[Échelle] mesure mémoire (échelle n° " + _versionVue + ") : tas avant le balayage " + (mem0 / (1024 * 1024))
                    + " Mo, colonnes et liens " + Signe(memLiens - mem0) + (change ? ", marquage des cases " + Signe(marquage) : ", liens inchangés")
                    + ", après " + (memFin / (1024 * 1024)) + " Mo (" + _chrono.ElapsedMilliseconds + " ms).");
            }
            string mesure;
            if (Depasse(_chrono, mem0, out mesure))
                Plugin.Log.LogWarning("[Échelle] mesure : balayage des colonnes " + mesure + " (" + _echCases.Count + " échelle(s)).");
        }

        static int _lignesMem;
        static string Signe(long octets) { long mo = octets / (1024 * 1024); return (octets >= 0 ? "+" : "") + mo + " Mo"; }

        // Marque les cases des liens changés « à refaire » et suit ce que la reconstruction des chemins par le jeu coûte
        // (mémoire 3 s plus tard), pour savoir si la croissance du tas vient de là. Avertit si les liens changent sans cesse.
        static void MarquerSaleMesure()
        {
            // 0.1.2 : fenêtre de mesure mémoire (le jeu reconstruit chemins et régions dans les images qui suivent)
            EchelleMemoire.Ouvrir("changement des liens d'échelle");
            var c = System.Diagnostics.Stopwatch.StartNew();
            long mem0 = GC.GetTotalMemory(false);
            LiensChemin.MarquerSale(_sale);
            int n = _sale.Count;
            _sale.Clear();
            c.Stop();
            string mesure;
            if (Depasse(c, mem0, out mesure))
                Plugin.Log.LogWarning("[Échelle] mesure : marquage de " + n + " case(s) à refaire " + mesure + ".");
            float now = Time.realtimeSinceStartup;
            if (_saleAt < 0f) { _saleAt = now; _saleMem = GC.GetTotalMemory(false); _saleGc = GC.CollectionCount(0); }
            if (now - _saleMinute > 60f) { _saleMinute = now; _saleCompte = 0; }
            if (++_saleCompte == 4)
                Plugin.Log.LogWarning("[Échelle] les liens d'échelle ont changé 4 fois en moins d'une minute : colonnes instables, chaque changement fait reconstruire les chemins par le jeu.");
        }

        static int _saleJournal;

        static void SuiviSale()
        {
            if (_saleAt < 0f || Time.realtimeSinceStartup - _saleAt < 3f) return;
            long d = GC.GetTotalMemory(false) - _saleMem;
            int gc = GC.CollectionCount(0) - _saleGc;
            _saleAt = -1f;
            // 0.1.2 (test du 13/12 : tas de 3,7 à 7 Go, puis « mémoire -4903 Mo, 1 passage ») : les 20 premières mises à jour
            // sont toujours journalisées avec la taille du tas et le nombre de passages depuis le lancement, pour distinguer
            // une fuite (le tas reste haut après un passage) de déchets accumulés dans le tas agrandi par Perf (il retombe)
            bool premieres = _saleJournal < 20;
            if (d >= 16L * 1024 * 1024 || gc > 0 || premieres)
            {
                _saleJournal++;
                Plugin.Log.LogInfo("[Échelle] mesure : 3 s après la mise à jour des chemins, mémoire " + (d >= 0 ? "+" : "") + (d / (1024 * 1024))
                    + " Mo, " + gc + " passage(s) du ramasse-miettes (tas " + (GC.GetTotalMemory(false) / (1024 * 1024)) + " Mo, "
                    + GC.CollectionCount(0) + " passage(s) depuis le lancement).");
            }
        }

        // pied : jamais dans une case de l'échelle (occupée) : devant l'échelle, ou sous une échelle suspendue (4 cases)
        static bool Pied(XYZ bottom, XYZ w, out XYZ foot)
        {
            foot = bottom - w;
            if (Usable(foot)) return true;
            for (int dy = -1; dy >= -4; dy--)
            {
                foot = bottom + XYZ.up * dy; if (Usable(foot)) return true;
                foot = bottom - w + XYZ.up * dy; if (Usable(foot)) return true;
            }
            foot = default(XYZ);
            return false;
        }

        // haut : la case la plus BASSE sur le dessus du mur, posée sur du plein, autour du haut du segment (y-3… y+3)
        static bool Sommet(XYZ top, XYZ w, out XYZ node)
        {
            for (int dy = -3; dy <= 3; dy++)
            {
                node = top + w + XYZ.up * dy;
                if (Voxel.IsFull(node) || !Voxel.IsFull(node - XYZ.up)) continue;
                if (Usable(node)) return true;
            }
            node = default(XYZ);
            return false;
        }

        // une ligne par changement d'état d'une colonne (textes construits ici seulement)
        static void JournalColonne(int etat, XYZ bottom, XYZ top, XYZ w, XYZ foot, XYZ topNode)
        {
            string col = "[Échelle] colonne " + bottom + "→" + top + " (mur " + w + ") : ";
            if (etat == 0) Plugin.Log.LogInfo(col + "pied " + foot + " relié à " + topNode + ".");
            else if (etat == 1)
                Plugin.Log.LogInfo(col + "reliée EN PARTIE, pied " + foot + " → " + topNode + " (le reste de la colonne n'a pas de pied ou pas de dessus de mur praticable). Haut du mur derrière le sommet (y-1… y+3) : " + Column(top + w));
            else if (etat == 2)
                Plugin.Log.LogInfo(col + "pas de case praticable au pied, pas de lien. " + Describe(bottom, w) + " Refus : devant " + (bottom - w) + " " + (Refus(bottom - w) ?? "?")
                    + ", dessous " + (bottom - XYZ.up) + " " + (Refus(bottom - XYZ.up) ?? "?") + ".");
            else
            {
                // 0.1.1 (journal du 13/12 : colonne 528,140,602, « PPPPP ») : mur plein de y-1 à y+3 derrière le haut de
                // l'échelle : le mur dépasse l'échelle d'au moins 3 blocs, il n'y a pas de dessus où sortir. On le dit au joueur.
                string haut = Column(top + w);
                string conseil = haut == "PPPPP" ? " Le mur dépasse le haut de l'échelle d'au moins 3 blocs : allonger l'échelle jusqu'au sommet du mur (ou dégager une case libre posée sur du plein derrière son dernier barreau)."
                    : " Il faut, derrière le haut de l'échelle (3 blocs plus bas à 3 blocs plus haut), une case libre posée sur du plein.";
                // 0.1.2 : une échelle de plus se pose au-dessus ; elle se construit depuis le pied tant qu'elle est à moins de
                // Echelle.ProfondeurAcces cases du sol (au-delà, l'ouvrier ne l'atteint pas : elle reste en chantier)
                int reste = top.y + 1 - foot.y;
                conseil += " Prochaine échelle à " + reste + " case(s) au-dessus du pied" + (reste > Echelle.ProfondeurAcces
                    ? " : HORS de portée des ouvriers depuis le sol (" + Echelle.ProfondeurAcces + " cases), elle ne sera pas construite."
                    : " (portée depuis le sol : " + Echelle.ProfondeurAcces + " cases).");
                Plugin.Log.LogInfo(col + "pas de sol au-dessus du mur, pas de lien (aucun segment n'a de dessus de mur praticable au-dessus du pied " + foot
                    + "). Haut du mur (y-1… y+3) : " + haut + ", derrière le sommet " + (top + w) + " : " + (Refus(top + w) ?? "praticable") + "." + conseil);
            }
        }

        // diagnostic : contenu des cases autour du pied (P = plein, N = nœud de chemin, . = vide)
        static string Describe(XYZ b, XYZ w)
        {
            var sb = new System.Text.StringBuilder("Sous le pied (y, y-1… y-4) : ");
            foreach (XYZ off in new[] { new XYZ(0, 0, 0), new XYZ(-w.x, 0, -w.z), w })
            {
                sb.Append(off == w ? "mur " : off.x == 0 && off.z == 0 ? "échelle " : "devant ");
                for (int dy = 0; dy >= -4; dy--)
                {
                    XYZ c = b + off + XYZ.up * dy;
                    WalkablePathNode n = null; try { n = PathNodeRegistry.At(c); } catch { }
                    sb.Append(Voxel.IsFull(c) ? 'P' : (n != null && !n.IsEmpty) ? 'N' : '.');
                }
                sb.Append("  ");
            }
            return sb.ToString();
        }

        static string Column(XYZ c)
        {
            var sb = new System.Text.StringBuilder();
            for (int dy = -1; dy <= 3; dy++)
            {
                XYZ p = c + XYZ.up * dy;
                WalkablePathNode n = null; try { n = PathNodeRegistry.At(p); } catch { }
                sb.Append(Voxel.IsFull(p) ? 'P' : (n != null && !n.IsEmpty) ? 'N' : '.');
            }
            return sb.ToString();
        }

        static readonly Func<IVolume, bool> _bloque = Bloque;
        static bool Bloque(IVolume v)
        {
            try { return v.PassThrough == null || !v.PassThrough.CanPassThrough(null); } catch { return true; }
        }

        // case praticable : nœud de chemin, sol plein dessous, sans obstacle fixe
        static bool Usable(XYZ c) { return Refus(c) == null; }

        // 0.1.1 : raison du refus d'une case (null = praticable), pour le diagnostic des colonnes sans lien. Textes constants.
        static string Refus(XYZ c)
        {
            WalkablePathNode n = null;
            try { n = PathNodeRegistry.At(c); } catch { return "registre des chemins illisible"; }
            if (Voxel.IsFull(c)) return "case pleine";
            if (!Voxel.IsFull(c - XYZ.up)) return "pas de sol plein dessous";
            if (n == null) return "pas de nœud de chemin";
            if (n.IsEmpty) return "nœud de chemin vide";
            // 0.1.1 (journal du 13/12 : colonne 545,139,599 reliée puis déliée 72 fois) : TerrainPathNode.ObstacleCount compte
            // aussi les Bricktrons de passage (présences) : celui qui arrive en haut de l'échelle coupait le lien, qui revenait
            // à son départ. Seuls les obstacles fixes comptent : volumes « obstacle » (bâtiments, objets posés) et nature.
            // Relecture : comme le jeu (BuildGoalFinder.PresenceTest), un volume traversable (porte ouverte, tas) ne bloque
            // pas : une porte derrière le haut de l'échelle ne coupe plus le lien. Aucun personnage ici : test sans source
            // (null) ; un volume dont le test échoue compte comme obstacle.
            try { if (VolumeRegistry.HasVolumesWithPropertyAt(c, VProperty.obstacle, _bloque)) return "obstacle sur la case"; } catch { }
            try { if (Brix.Engine.Nature.NatureRegistry.HasNatureBlockerAt(c)) return "arbre ou rocher sur la case"; } catch { }
            return null;
        }

        static int H(Dictionary<XYZ, int> h, int x, int y, int z) { int v; return h.TryGetValue(new XYZ(x, y, z), out v) ? v : 2; }


        static bool Same(Dictionary<XYZ, Link> a, Dictionary<XYZ, Link> b)
        {
            if (a.Count != b.Count) return false;
            foreach (var kv in a) { Link o; if (!b.TryGetValue(kv.Key, out o) || !(o.other == kv.Value.other) || o.climbX != kv.Value.climbX || o.climbZ != kv.Value.climbZ) return false; }
            return true;
        }

        static bool SameCols(Dictionary<XYZ, KeyValuePair<XYZ, XYZ>> a, Dictionary<XYZ, KeyValuePair<XYZ, XYZ>> b)
        {
            if (a.Count != b.Count) return false;
            foreach (var kv in a)
            {
                KeyValuePair<XYZ, XYZ> o;
                if (!b.TryGetValue(kv.Key, out o) || !(o.Key == kv.Value.Key) || !(o.Value == kv.Value.Value)) return false;
            }
            return true;
        }

        // ---------------------------------------------------------------- mouvement
        class Climb { public Vector3[] pts; public int seg; public Quaternion face; public float since; public bool up, animOn, lache; public string name; public Vector3 pos; public Animator anim; public int prevState; public bool hadPrev; public object graph; public string clipName; public float holdUntil, endSpeed; public int phase;
            public float colX, colZ; public XYZ dest; }
        static readonly Dictionary<Locomotion4, Climb> _climbing = new Dictionary<Locomotion4, Climb>();
        static int _climbs;

        // 0.1.2 (rapport du 18/12 : 1812 puis 402 chemins bloqués en 2 min aux deux bouts de la première échelle) : un seul
        // grimpeur à la fois par colonne (réglage GrimpeursParColonne) ; les suivants attendent sur place au bout de
        // l'échelle, sans être comptés bloqués ni dégagés par l'IA, et partent dans l'ordre d'arrivée.
        class Attente { public Link link; public XYZ start, next; public float since, colX, colZ; public Vector3 pos; public string name; public bool arret, marche, course; }
        static readonly Dictionary<Locomotion4, Attente> _attente = new Dictionary<Locomotion4, Attente>();
        static readonly List<Locomotion4> _morts = new List<Locomotion4>();
        static int _attentes, _attentesForcees, _grimpeursMax, _lignesPassage;
        static float _nextPurge, _nextArriveeLog;
        static bool _forcerScan;
        const float AttenteMax = 30f;
        // 0.2.3 (retour du 21/12 : « les bricktrons ne veulent pas tout le temps obéir et utiliser l'échelle pour monter » ;
        // journal : jusqu'à 196 « chemins bloqués » en 2 min, presque tous sur la case du haut de l'échelle, par
        // Locomotion4.CheckSnapToFloor et PopOutOfGround, via PathBlockedAt) : juste après l'arrivée, l'accrochage au sol du jeu peut échouer une image ou deux
        // (pieds posés d'office, autre Bricktron à moins d'un mètre) ; le jeu déclarait alors le chemin bloqué, arrêtait le
        // Bricktron et pouvait lui faire abandonner son ordre. « Chemin bloqué » ignoré pendant ce court délai.
        static readonly Dictionary<Locomotion4, float> _arrivee = new Dictionary<Locomotion4, float>();
        const float DelaiArrivee = 1.5f;

        public static bool SkipWhileClimbing(Locomotion4 __instance) { return !_climbing.ContainsKey(__instance); }
        public static bool SkipMotion(Locomotion4 __instance)
        {
            return !_climbing.ContainsKey(__instance) && !(_attente.Count > 0 && _attente.ContainsKey(__instance));
        }
        // « chemin bloqué » : ni pendant la montée, ni pendant l'attente, ni juste avant le départ (le jeu, qui ne connaît
        // pas l'échelle, voit l'autre bout à deux cases de haut et déclare le chemin bloqué ; Demarrer le fait partir)
        public static bool SkipBlocked(Locomotion4 __instance) { return !Retenu(__instance); }

        static bool Retenu(Locomotion4 l)
        {
            if (_climbing.ContainsKey(l)) return true;
            if (_attente.Count > 0 && _attente.ContainsKey(l)) return true;
            float fin;
            if (_arrivee.Count > 0 && _arrivee.TryGetValue(l, out fin) && Time.time < fin) return true;
            if (_links.Count == 0) return false;
            try
            {
                Link link; XYZ start, next; bool voisin;
                return Candidat(l, ((Component)(object)l).transform.position, out link, out start, out next, out voisin);
            }
            catch { return false; }
        }

        // Le Bricktron va-t-il emprunter une échelle ? Son prochain point de passage est un bout d'échelle (« next »), il se
        // tient sur l'autre bout (« start ») ou à une case de lui (le jeu lisse le chemin : il vise le bout lointain
        // depuis la case d'avant, ou depuis une case au-dessus du haut), mais pas à côté du bout visé lui-même
        // (« voisin » : il y va en marchant, rien à faire).
        static bool Candidat(Locomotion4 l, Vector3 from, out Link link, out XYZ start, out XYZ next, out bool voisin)
        {
            link = null; start = default(XYZ); voisin = false;
            next = l.PositionNext;
            if (!Plugin.LadderEnabled.Value) return false;
            Link want;
            if (!_links.TryGetValue(next, out want)) return false;
            start = want.other;
            Link k;
            if (!_links.TryGetValue(start, out k) || !(k.other == next)) return false;
            XYZ occ = XYZ.FromVector3(from + Vector3.up * 0.1f);
            if (occ == start) { link = k; return true; }
            if (Mathf.Abs(occ.x - next.x) <= 1 && Mathf.Abs(occ.z - next.z) <= 1 && Mathf.Abs(occ.y - next.y) <= 1) { voisin = true; return false; }
            int dy = occ.y - start.y;
            if (Mathf.Abs(occ.x - start.x) <= 1 && Mathf.Abs(occ.z - start.z) <= 1 && dy >= -1 && dy <= 2) { link = k; return true; }
            return false;
        }

        // nombre de grimpeurs sur la colonne (montée et descente) ; une montée de plus de 25 s ne compte plus
        static bool ColonneLibre(float x, float z)
        {
            int max = Plugin.GrimpeursParColonne.Value;
            if (max <= 0) return true;
            int n = 0; float now = Time.time;
            foreach (KeyValuePair<Locomotion4, Climb> kv in _climbing)
                if (kv.Value.colX == x && kv.Value.colZ == z && kv.Key != null && now - kv.Value.since < 25f) n++;
            return n < max;
        }

        // quelqu'un attend-il déjà cette colonne ? (sans allocation)
        static bool AttenteSur(float x, float z)
        {
            if (_attente.Count == 0) return false;
            foreach (KeyValuePair<Locomotion4, Attente> kv in _attente)
                if (kv.Key != null && kv.Value.colX == x && kv.Value.colZ == z) return true;
            return false;
        }

        // premier arrivé parmi ceux qui attendent la même colonne
        static bool Premier(Attente a)
        {
            foreach (KeyValuePair<Locomotion4, Attente> kv in _attente)
            {
                Attente o = kv.Value;
                if (o != a && o.colX == a.colX && o.colZ == a.colZ && o.since < a.since && kv.Key != null) return false;
            }
            return true;
        }

        // Logistics 0.2.3 (retour du 21/12 : « en attendant de pouvoir utiliser l'échelle occupée, le bricktron continue de
        // courir ») : le déplacement est suspendu pendant l'attente, mais l'Animator gardait son cycle de marche ou de
        // course. Les deux paramètres sont baissés par le contrôleur du jeu (diffusés aux invités) et remis tels quels à la
        // fin de l'attente, pour que le jeu reprenne le déplacement là où il l'avait laissé.
        static bool _arretErreur;
        static void Arreter(Locomotion4 l, Attente a)
        {
            try
            {
                GridLocomotionControllerInterface c = l.controller;
                if (c == null || c.IsWalkCycling == null || c.IsRunCycling == null) return;
                a.marche = c.IsWalkCycling.Get();
                a.course = c.IsRunCycling.Get();
                if (a.marche) c.IsWalkCycling.Set(false);
                if (a.course) c.IsRunCycling.Set(false);
                a.arret = true;
            }
            catch (Exception e) { if (!_arretErreur) { _arretErreur = true; Plugin.Log.LogWarning("[Échelle] arrêt pendant l'attente : " + e.Message); } }
        }
        static void Reprendre(Locomotion4 l, Attente a)
        {
            if (a == null || !a.arret) return;
            a.arret = false;
            try
            {
                if (l == null) return;
                GridLocomotionControllerInterface c = l.controller;
                if (c == null) return;
                if (a.marche && c.IsWalkCycling != null) c.IsWalkCycling.Set(true);
                if (a.course && c.IsRunCycling != null) c.IsRunCycling.Set(true);
            }
            catch (Exception e) { if (!_arretErreur) { _arretErreur = true; Plugin.Log.LogWarning("[Échelle] reprise après l'attente : " + e.Message); } }
        }

        static bool Patienter(Locomotion4 l, Attente a)
        {
            try
            {
                Transform t = ((Component)(object)l).transform;
                Link link;
                // le jeu a changé de chemin, ou la colonne a disparu : fin de l'attente, le jeu reprend la main
                if (!(l.PositionNext == a.next) || !_links.TryGetValue(a.start, out link) || !(link.other == a.next))
                {
                    _attente.Remove(l);
                    Reprendre(l, a);
                    return false;
                }
                float attendu = Time.time - a.since;
                bool libre = ColonneLibre(a.colX, a.colZ) && Premier(a);
                if (libre || attendu > AttenteMax)
                {
                    _attente.Remove(l);
                    Reprendre(l, a);
                    if (!libre)
                    {
                        _attentesForcees++;
                        Plugin.Log.LogInfo("[Échelle] " + a.name + " attend depuis plus de " + AttenteMax.ToString("F0") + " s au bout de l'échelle " + a.start + " : il part quand même.");
                    }
                    t.position = a.pos;
                    return Begin(l, link, a.start, a.pos);
                }
                t.position = a.pos;   // reste sur place
                return true;
            }
            catch (Exception e) { _attente.Remove(l); Reprendre(l, a); Plugin.Log.LogWarning("[Échelle] attente : " + e.Message); return false; }
        }

        // clés de Bricktrons disparus (morts, partie quittée), chaque seconde, sans allocation
        static void Purger()
        {
            _morts.Clear();
            foreach (KeyValuePair<Locomotion4, Climb> kv in _climbing) if (kv.Key == null) _morts.Add(kv.Key);
            for (int i = 0; i < _morts.Count; i++) _climbing.Remove(_morts[i]);
            _morts.Clear();
            float now = Time.time;
            foreach (KeyValuePair<Locomotion4, Attente> kv in _attente)
                if (kv.Key == null || now - kv.Value.since > 2f * AttenteMax) _morts.Add(kv.Key);
            for (int i = 0; i < _morts.Count; i++)
            {
                Attente a;
                if (_morts[i] != null && _attente.TryGetValue(_morts[i], out a)) Reprendre(_morts[i], a);
                _attente.Remove(_morts[i]);
            }
            _morts.Clear();
            if (_arrivee.Count == 0) return;
            foreach (KeyValuePair<Locomotion4, float> kv in _arrivee)
                if (kv.Key == null || now >= kv.Value) _morts.Add(kv.Key);
            for (int i = 0; i < _morts.Count; i++) _arrivee.Remove(_morts[i]);
            _morts.Clear();
        }

        // 0.1.0 : les tâches des autres fonctions (brouette, cristaux…) sont appelées par leur propre plugin ;
        // le mouvement (LateUpdate) est fait par LiensChemin (plugin IA)
        void Update()
        {
            DemolishLadders();
            if (Time.realtimeSinceStartup >= _nextPurge)
            {
                _nextPurge = Time.realtimeSinceStartup + 1f;
                if (_climbing.Count > 0 || _attente.Count > 0 || _arrivee.Count > 0) Purger();
            }
            if (!Plugin.LadderEnabled.Value) return;
            EchelleMemoire.Tick();
            ReportTick();
            SuiviSale();
            if (Time.realtimeSinceStartup >= _nextScan)
            {
                // tous les 2 s si une échelle a changé ou si une colonne n'est pas reliée en entier, sinon toutes les 10 s ;
                // 0.1.2 : tout de suite après une arrivée sur une case qui n'est plus praticable (_forcerScan)
                float now = Time.realtimeSinceStartup;
                bool force = _forcerScan || _incompletes > 0 || now - _dernierComplet >= 10f;
                _forcerScan = false;
                _nextScan = now + 2f;
                try { Scan(force); if (force) _dernierComplet = now; }
                catch (Exception e) { Plugin.Log.LogWarning("[Échelle] colonnes : " + e.Message); }
            }
        }

        // objet porté (les objets tenus en main s'appellent « Held… » dans le jeu)
        static string Held(Transform t)
        {
            foreach (Transform x in t.GetComponentsInChildren<Transform>())
                if (x.gameObject.activeInHierarchy && x.name.StartsWith("Held")) return x.name;
            return null;
        }

        static float _nextNearLog;
        static readonly XYZ[] Around = {
            new XYZ(1,0,0), new XYZ(-1,0,0), new XYZ(0,0,1), new XYZ(0,0,-1),
            new XYZ(1,1,0), new XYZ(-1,1,0), new XYZ(0,1,1), new XYZ(0,1,-1),
            new XYZ(1,-1,0), new XYZ(-1,-1,0), new XYZ(0,-1,1), new XYZ(0,-1,-1),
            new XYZ(1,0,1), new XYZ(1,0,-1), new XYZ(-1,0,1), new XYZ(-1,0,-1) };
        static bool TryStart(Locomotion4 l)
        {
            try
            {
                if (_links.Count == 0) return false;
                Transform t = ((Component)(object)l).transform;
                Vector3 from = t.position;
                Link link; XYZ start, next; bool voisin;
                // 0.1.2 : départ depuis l'autre bout de l'échelle ou depuis une case voisine (chemin lissé par le jeu : le
                // Bricktron vise le bout lointain depuis la case d'avant ou depuis une case au-dessus du haut)
                if (!Candidat(l, from, out link, out start, out next, out voisin))
                {
                    // diagnostic : un Bricktron vise un bout d'échelle depuis une case proche qui ne permet pas de partir
                    // (0.1.2 : sauf s'il est à côté du bout visé, où il arrive en marchant : diagnostic trompeur avant)
                    Link want;
                    if (!voisin && Time.realtimeSinceStartup >= _nextNearLog && _links.TryGetValue(next, out want))
                    {
                        XYZ occ = XYZ.FromVector3(from + Vector3.up * 0.1f);
                        if (!(occ == want.other) && Mathf.Abs(occ.x - want.other.x) + Mathf.Abs(occ.z - want.other.z) <= 2 && Mathf.Abs(occ.y - want.other.y) <= 2)
                        {
                            _nextNearLog = Time.realtimeSinceStartup + 3f;
                            Plugin.Log.LogInfo("[Échelle] " + ((Component)(object)l).name + " en " + occ + " (pos " + from.ToString("F2") + ") vise " + next + " mais n'est pas sur " + want.other + " ni à une case.");
                        }
                    }
                    return false;
                }
                // colonne occupée : il attend son tour ici
                // (un nouvel arrivant passe aussi en file si d'autres attendent déjà cette colonne : ordre d'arrivée)
                if (!ColonneLibre(link.climbX, link.climbZ) || AttenteSur(link.climbX, link.climbZ))
                {
                    Attente nouvelle = new Attente { link = link, start = start, next = next, since = Time.time, colX = link.climbX, colZ = link.climbZ, pos = from, name = ((Component)(object)l).name };
                    _attente[l] = nouvelle;
                    _attentes++;
                    Arreter(l, nouvelle);
                    return true;
                }
                return Begin(l, link, start, from);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] départ : " + e.Message); return false; }
        }

        // Hauteur du sol sous « p » d'après le nœud de chemin de la case c (ou de la case dessous / dessus si c n'en a pas)
        static bool Sol(XYZ c, Vector3 p, out float h)
        {
            for (int i = 0; i < 3; i++)
            {
                XYZ k = i == 0 ? c : i == 1 ? c - XYZ.up : c + XYZ.up;
                WalkablePathNode n = null;
                try { n = PathNodeRegistry.At(k); } catch { }
                if (n == null || n.IsEmpty) continue;
                try { h = n.GetSurfaceHeight(p); } catch { continue; }
                if (Mathf.Abs(h - (c.y - 0.5f)) <= 1.01f) return true;
            }
            h = c.y - 0.5f;
            return false;
        }

        static bool Begin(Locomotion4 l, Link link, XYZ start, Vector3 from)
        {
            try
            {
                Transform t = ((Component)(object)l).transform;
                XYZ occ = XYZ.FromVector3(from + Vector3.up * 0.1f);
                // 0.1.2 (journal du 18/12 : « Greg descend … → (562,136.44,644) », 0,23 sous le sol ; « Riker → 137.39 »,
                // 0,7 au-dessus) : avant, le décalage pieds / case du départ était recopié tel quel à l'arrivée, faux dès que
                // le Bricktron partait d'une case voisine ou d'une marche. Maintenant : hauteur des pieds au-dessus du sol
                // du départ, reportée sur le sol réel de chaque bout ; à défaut, pieds à 0,33 sous le centre de la case.
                float sOcc, sStart, sTo, off = 0f;
                bool ok = Sol(occ, from, out sOcc) & Sol(start, start.ToVector3(), out sStart) & Sol(link.other, link.other.ToVector3(), out sTo);
                if (ok) { off = from.y - sOcc; if (off < -0.2f || off > 1f) ok = false; }
                float yEntry = ok ? sStart + off : start.y - 0.33f;
                float yTo = ok ? sTo + off : link.other.y - 0.33f;
                Vector3 entry = new Vector3(start.x, yEntry, start.z);
                Vector3 to = new Vector3(link.other.x, yTo, link.other.z);
                // le long de l'échelle : dans la case de l'échelle, devant le mur
                Vector3 rail = new Vector3(link.climbX, 0f, link.climbZ) - link.wallDir * 0.05f;
                bool up = to.y > from.y;
                Vector3[] pts = up
                    // v0.25.1 : en haut, le Bricktron s'arrête sur l'échelle un peu sous le bord (0,45) et se hisse pendant le
                    // clip d'arrivée ; en descente, il passe le bord en se baissant d'autant avant de saisir l'échelle
                    ? new[] { from, entry, new Vector3(rail.x, entry.y, rail.z), new Vector3(rail.x, to.y - 0.45f, rail.z), to }
                    : new[] { from, entry, new Vector3(rail.x, entry.y - 0.45f, rail.z), new Vector3(rail.x, to.y, rail.z), to };
                var c = new Climb { pts = pts, seg = 0, face = Quaternion.LookRotation(link.wallDir, Vector3.up), since = Time.time, pos = from, up = up, name = ((Component)(object)l).name, colX = link.climbX, colZ = link.climbZ, dest = link.other };
                SetSnap(l, false);
                SetLadder(l, true);
                _climbing[l] = c;
                _climbs++;
                // 0.1.2, suite (rapport du 18/12) : le plus grand nombre de grimpeurs vus à la fois sur une même colonne,
                // pour vérifier que GrimpeursParColonne est tenu (sans allocation)
                int ensemble = 0;
                foreach (KeyValuePair<Locomotion4, Climb> kv in _climbing)
                    if (kv.Key != null && kv.Value.colX == c.colX && kv.Value.colZ == c.colZ) ensemble++;
                if (ensemble > _grimpeursMax) _grimpeursMax = ensemble;
                // relecture : 30 lignes « monte/descend » au plus par période de rapport (2 min), le rapport donne le total
                if (_lignesPassage < 30)
                {
                    _lignesPassage++;
                    string held = Held(t);
                    Plugin.Log.LogInfo("[Échelle] " + c.name + (up ? " monte" : " descend") + (held != null ? " en portant « " + held + " »" : "") + " : " + from.ToString("F2") + " → " + to.ToString("F2") + "."
                        + (_lignesPassage == 30 ? " (dernière ligne de passage avant le prochain rapport)" : ""));
                }
                return true;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] départ : " + e.Message); return false; }
        }

        static void Step(Locomotion4 l, Climb c)
        {
            Transform t = ((Component)(object)l).transform;
            if (Time.time - c.since > 20f || c.seg >= c.pts.Length - 1) { End(l, c, t); return; }
            Vector3 target = c.pts[c.seg + 1];
            // 0.1.2 : le premier segment (jusqu'au bout de l'échelle, parfois une case plus haut ou plus bas) se fait en marchant
            bool vertical = c.seg > 0 && Mathf.Abs(target.y - c.pts[c.seg].y) > 0.5f;
            bool last = c.seg == c.pts.Length - 2;
            // 0.2.3 : dès le dernier pas, l'échelle du jeu est lâchée, pour qu'elle soit déjà quittée à l'arrivée
            if (last && !c.lache) { c.lache = true; LacherEchelle(l, c); }
            if (vertical && !c.animOn) LadderAnim(l, c, true, target);                // saisie de l'échelle
            else if (!vertical && c.animOn && c.phase != 3)
            {
                if (last && c.graph != null) EndClip(c);                               // on se hisse / on pose le pied
                else LadderAnim(l, c, false, Vector3.zero);
            }
            bool holding = Time.time < c.holdUntil;
            if (!holding && c.phase == 1 && c.anim != null) { PlayNamed(c, c.anim, c.up ? "Ladder_Cycle_GoingUp" : "Ladder_Cycle_GoingDown"); c.phase = 2; }
            float speed = vertical ? 1.4f * Mathf.Max(1f, Plugin.LadderClimbSpeed.Value) : (c.phase == 3 && c.endSpeed > 0f ? c.endSpeed : 1.5f);
            // position tenue par le plugin (le jeu peut encore toucher au transform entre deux images)
            Vector3 p = holding ? c.pos : Vector3.MoveTowards(c.pos, target, speed * Time.deltaTime);
            c.pos = p;
            t.position = p;
            if (vertical && c.animOn && _animOk && c.anim != null)
            {
                try { c.anim.SetBool(c.up ? _fromBottom : _fromTop, true); } catch { }
                if ((c.pos - c.pts[c.seg]).sqrMagnitude > 1f) LogAnimState(c);
            }
            if (vertical || c.phase == 3) t.rotation = c.face;
            else { Vector3 d = target - c.pts[c.seg]; d.y = 0; if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d.normalized, Vector3.up); }
            if ((p - target).sqrMagnitude < 0.0004f) c.seg++;
            if (c.seg >= c.pts.Length - 1) End(l, c, t);
        }

        static void End(Locomotion4 l, Climb c, Transform t)
        {
            LacherEchelle(l, c);   // avant LadderAnim, qui baisse les paramètres sans prévenir les autres joueurs
            if (c.animOn) LadderAnim(l, c, false, Vector3.zero);
            bool timeout = c.seg < c.pts.Length - 1;
            t.position = c.pts[c.pts.Length - 1];
            // 0.2.3 (retour du 21/12 : « une fois arrivé en haut l'animation les fait reculer et tomber ») : le déplacement du
            // jeu visait encore le haut de l'échelle, devant le mur. On l'annule : il repart de la position d'arrivée.
            try { if (l.targetMatcher != null) l.targetMatcher.Cancel(); }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] arrivée : " + e.Message); }
            Plugin.Log.LogInfo("[Échelle] " + c.name + (c.up ? " arrivé en haut" : " arrivé en bas") + (timeout ? " (temps dépassé, placé d'office)" : "") + " en " + (Time.time - c.since).ToString("F1") + " s.");
            SetSnap(l, true);   // 0.2.3 : comme la sortie de l'échelle du jeu (l'état du départ pouvait être « sans accrochage »)
            SetLadder(l, false);
            _climbing.Remove(l);
            // 0.1.2 : case d'arrivée devenue impraticable (mur modifié, objet posé) : nouveau balayage des colonnes tout de
            // suite, pour retirer ou déplacer le lien avant que d'autres Bricktrons ne l'empruntent
            string refus = Refus(c.dest);
            if (refus == null) _arrivee[l] = Time.time + DelaiArrivee;   // case d'arrivée praticable seulement
            if (refus != null)
            {
                _forcerScan = true;
                _nextScan = 0f;
                if (Time.realtimeSinceStartup >= _nextArriveeLog)
                {
                    _nextArriveeLog = Time.realtimeSinceStartup + 10f;
                    Plugin.Log.LogWarning("[Échelle] " + c.name + " est arrivé sur " + c.dest + " qui n'est plus praticable (" + refus + ") : nouveau balayage des colonnes.");
                }
            }
        }

        static System.Reflection.FieldInfo _snapField;
        // Animation : le contrôleur d'animation des Bricktrons a gardé l'échelle du studio (paramètres
        // « IsGrabbingLadderFromBottom » / « IsGrabbingLadderFromTop », utilisés par l'ancien état Ladder du jeu).
        // On les active pendant la partie verticale ; s'ils n'existent pas, on le note et le Bricktron garde sa marche.
        static readonly int _fromBottom = Animator.StringToHash("IsGrabbingLadderFromBottom"), _fromTop = Animator.StringToHash("IsGrabbingLadderFromTop");
        static bool _animChecked, _animOk;
        static void LadderAnim(Locomotion4 l, Climb c, bool on, Vector3 dest)
        {
            c.animOn = on;
            try
            {
                if (c.anim == null) c.anim = ((Component)(object)l).GetComponentInChildren<Animator>();
                Animator a = c.anim;
                if (a == null) return;
                if (!_animChecked)
                {
                    _animChecked = true;
                    var ps = new System.Text.StringBuilder();
                    foreach (AnimatorControllerParameter p in a.parameters)
                    {
                        string n = p.name.ToLowerInvariant();
                        if (n.Contains("ladder") || n.Contains("climb") || n.Contains("echelle")) ps.Append(p.name + " ");
                        if (p.nameHash == _fromBottom || p.nameHash == _fromTop) _animOk = true;
                    }
                    var clips = new System.Text.StringBuilder();
                    if (a.runtimeAnimatorController != null)
                        foreach (AnimationClip cl in a.runtimeAnimatorController.animationClips)
                        {
                            string n = cl.name.ToLowerInvariant();
                            if (n.Contains("ladder") || n.Contains("climb") || n.Contains("echelle")) clips.Append(cl.name + " ");
                        }
                    Plugin.Log.LogInfo("[Échelle] animation : paramètres « " + ps + "», clips « " + clips + "» → " + (_animOk ? "animation d'échelle utilisée" : "pas d'animation d'échelle, marche conservée"));
                }
                if (!_animOk) return;
                if (on && !c.hadPrev) { c.prevState = a.GetCurrentAnimatorStateInfo(0).fullPathHash; c.hadPrev = true; }
                if (!on)
                {
                    LacherEchelle(l, c);   // par le contrôleur du jeu : l'invité est prévenu aussi
                    StopCycle(c);   // le contrôleur d'animation du jeu reprend la main
                    return;
                }
                a.SetBool(c.up ? _fromBottom : _fromTop, true);
                // saisie de l'échelle (clip « Start »), puis cycle de montée/descente
                float len = PlayNamed(c, a, c.up ? "Ladder_GoingUp_Start" : "Ladder_GoingDown_Start");
                if (len > 0f) { c.holdUntil = Time.time + Mathf.Min(len, 1.2f); c.phase = 1; }
                else { PlayNamed(c, a, c.up ? "Ladder_Cycle_GoingUp" : "Ladder_Cycle_GoingDown"); c.phase = 2; }
                // de préférence par l'échelle d'origine du jeu (Movement.Ladder.UseLadder) : elle règle la destination,
                // envoie l'animation aux autres joueurs et la relâche d'elle-même à 0,5 bloc de l'arrivée
                if (on && UseLadder(l, dest)) return;
                a.SetBool(c.up ? _fromBottom : _fromTop, on);
                if (!on) { a.SetBool(_fromBottom, false); a.SetBool(_fromTop, false); }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] animation : " + e.Message); }
        }

        // 0.2.3 : l'échelle du jeu vise désormais le point d'arrivée, et ses deux paramètres d'animation sont baissés (par le
        // contrôleur du jeu, qui prévient aussi les autres joueurs ; à défaut, sur l'Animator)
        static System.Reflection.FieldInfo _ladderDest, _ctrlBottom, _ctrlTop;
        static System.Reflection.PropertyInfo _ladderCtrl;
        static bool _lacherErreur;
        static void LacherEchelle(Locomotion4 l, Climb c)
        {
            try
            {
                object mv = _movementProp == null ? null : _movementProp.GetValue(l, null);
                object ls = mv == null || _ladderStateField == null ? null : _ladderStateField.GetValue(mv);
                if (ls != null)
                {
                    if (_ladderDest == null) _ladderDest = AccessTools.Field(ls.GetType(), "LadderDestination");
                    if (_ladderDest != null) _ladderDest.SetValue(ls, c.pts[c.pts.Length - 1]);
                    if (_ladderCtrl == null) _ladderCtrl = AccessTools.Property(ls.GetType(), "controller");
                    object ctrl = _ladderCtrl == null ? null : _ladderCtrl.GetValue(ls, null);
                    if (ctrl != null)
                    {
                        if (_ctrlBottom == null) _ctrlBottom = AccessTools.Field(ctrl.GetType(), "IsGrabbingLadderFromBottom");
                        if (_ctrlTop == null) _ctrlTop = AccessTools.Field(ctrl.GetType(), "IsGrabbingLadderFromTop");
                        BoolParameter bas = _ctrlBottom == null ? null : _ctrlBottom.GetValue(ctrl) as BoolParameter;
                        BoolParameter haut = _ctrlTop == null ? null : _ctrlTop.GetValue(ctrl) as BoolParameter;
                        // toujours envoyés (retour du 21/12 : « l'invité voit tous les bricktrons qui ont utilisé l'échelle en
                        // animation de grimpage ») : Get() lit l'Animator de l'hôte, déjà baissé sans prévenir le réseau ; le
                        // drapeau réseau (UNetAnimator) restait levé. L'échelle du jeu ne baisse d'elle-même que l'autre
                        // paramètre (« FromTop » en montée), jamais celui qu'elle a levé.
                        if (bas != null) bas.Set(false);
                        if (haut != null) haut.Set(false);
                    }
                }
                if (c.anim != null && _animOk) { c.anim.SetBool(_fromBottom, false); c.anim.SetBool(_fromTop, false); }
            }
            catch (Exception e)
            {
                if (!_lacherErreur) { _lacherErreur = true; Plugin.Log.LogWarning("[Échelle] fin de montée : " + (e.InnerException ?? e).Message); }
            }
        }

        static System.Reflection.PropertyInfo _movementProp;
        static System.Reflection.FieldInfo _ladderStateField;
        static System.Reflection.MethodInfo _useLadder;
        static bool _useLadderLogged;
        static bool UseLadder(Locomotion4 l, Vector3 dest)
        {
            try
            {
                if (_movementProp == null) _movementProp = AccessTools.Property(typeof(Locomotion4), "Movement");
                object mv = _movementProp == null ? null : _movementProp.GetValue(l, null);
                if (mv == null) return false;
                if (_ladderStateField == null) _ladderStateField = AccessTools.Field(mv.GetType(), "Ladder");
                object ls = _ladderStateField == null ? null : _ladderStateField.GetValue(mv);
                if (ls == null) return false;
                if (_useLadder == null) _useLadder = AccessTools.Method(ls.GetType(), "UseLadder");
                if (_useLadder == null) return false;
                _useLadder.Invoke(ls, new object[] { dest });
                if (!_useLadderLogged) { _useLadderLogged = true; Plugin.Log.LogInfo("[Échelle] animation lancée par l'échelle d'origine du jeu (UseLadder)."); }
                return true;
            }
            catch (Exception e)
            {
                if (!_useLadderLogged) { _useLadderLogged = true; Plugin.Log.LogWarning("[Échelle] UseLadder : " + (e.InnerException ?? e).Message + " — paramètres d'animation réglés directement."); }
                return false;
            }
        }

        // v0.24.2 (journal du 5/12) : les clips du studio existent (Ladder_Cycle_GoingUp/Down) mais le contrôleur
        // d'animation n'a plus d'état qui les joue. On les joue directement sur l'Animator du Bricktron
        // (AnimationPlayableUtilities.PlayClip, Unity 5.6) pendant la partie verticale ; à la fin, le graphe est détruit
        // et le contrôleur du jeu reprend la main (marche, port de charge…).
        static Type _apu;
        static System.Reflection.MethodInfo _playClip;
        static bool _playChecked;
        static readonly Dictionary<string, AnimationClip> _clips = new Dictionary<string, AnimationClip>();

        static AnimationClip Clip(Animator a, string name)
        {
            AnimationClip cl;
            if (_clips.TryGetValue(name, out cl) && cl != null) return cl;
            if (a.runtimeAnimatorController == null) return null;
            foreach (AnimationClip x in a.runtimeAnimatorController.animationClips)
                if (x != null && x.name == name) { _clips[name] = x; return x; }
            return null;
        }

        // joue un clip d'échelle par son nom ; renvoie sa durée (0 si impossible)
        static float PlayNamed(Climb c, Animator a, string name)
        {
            if (c.clipName == name && c.graph != null) return 0f;
            if (!_playChecked)
            {
                _playChecked = true;
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    _apu = asm.GetType("UnityEngine.Experimental.Director.AnimationPlayableUtilities") ?? asm.GetType("UnityEngine.Animations.AnimationPlayableUtilities");
                    if (_apu != null) break;
                }
                if (_apu != null)
                    foreach (var m in _apu.GetMethods())
                        if (m.Name == "PlayClip" && m.GetParameters().Length == 3) { _playClip = m; break; }
                Plugin.Log.LogInfo("[Échelle] lecture directe des clips d'échelle : " + (_playClip != null ? "disponible" : "indisponible"));
            }
            if (_playClip == null) return 0f;
            AnimationClip clip = Clip(a, name);
            if (clip == null && name == "Ladder_GoingUp_End") clip = Clip(a, "Ladder_GoignUp_End");   // nom mal orthographié dans le jeu
            if (clip == null && name.StartsWith("Ladder_Cycle")) clip = Clip(a, "Ladder_Cycle_GoingUp");
            if (clip == null) { if (_missing.Add(name)) Plugin.Log.LogInfo("[Échelle] clip « " + name + " » introuvable."); return 0f; }
            StopCycle(c);
            try
            {
                var args = new object[] { a, clip, null };
                _playClip.Invoke(null, args);
                c.graph = args[2];
                c.clipName = name;
                return clip.length;
            }
            catch (Exception e) { _playClip = null; Plugin.Log.LogWarning("[Échelle] lecture du clip : " + (e.InnerException ?? e).Message); return 0f; }
        }
        static readonly HashSet<string> _missing = new HashSet<string>();

        // dernier pas : on se hisse en haut / on pose le pied en bas, à la vitesse du clip « End »
        static void EndClip(Climb c)
        {
            c.phase = 3;
            float len = c.anim == null ? 0f : PlayNamed(c, c.anim, c.up ? "Ladder_GoingUp_End" : "Ladder_GoingDown_End");
            float dist = (c.pts[c.pts.Length - 1] - c.pos).magnitude;
            c.endSpeed = len > 0.1f ? Mathf.Max(0.3f, dist / len) : 1.5f;
        }

        static void StopCycle(Climb c)
        {
            if (c.graph == null) return;
            try { var d = c.graph.GetType().GetMethod("Destroy", Type.EmptyTypes); if (d != null) d.Invoke(c.graph, null); }
            catch (Exception e) { Plugin.Log.LogWarning("[Échelle] fin du clip : " + (e.InnerException ?? e).Message); }
            c.graph = null;
            c.clipName = null;
        }

        static float _nextAnimLog;
        static void LogAnimState(Climb c)
        {
            if (c.anim == null || Time.realtimeSinceStartup < _nextAnimLog) return;
            _nextAnimLog = Time.realtimeSinceStartup + 10f;
            try
            {
                var sb = new System.Text.StringBuilder();
                foreach (AnimatorClipInfo ci in c.anim.GetCurrentAnimatorClipInfo(0)) if (ci.clip != null) sb.Append(ci.clip.name + " ");
                Plugin.Log.LogInfo("[Échelle] " + c.name + " sur l'échelle, " + (c.graph != null ? "clip d'échelle joué directement" : "animation jouée : " + sb));
            }
            catch { }
        }

        static System.Reflection.FieldInfo _ladderField;
        static void SetLadder(Locomotion4 l, bool v)
        {
            try { if (_ladderField == null) _ladderField = AccessTools.Field(typeof(Locomotion4), "IsUsingLadder"); if (_ladderField != null && _ladderField.FieldType == typeof(bool)) _ladderField.SetValue(l, v); } catch { }
        }
        static void SetSnap(Locomotion4 l, bool v) { try { if (_snapField == null) _snapField = AccessTools.Field(typeof(Locomotion4), "AutoSnapToFloor"); if (_snapField != null) _snapField.SetValue(l, v); } catch { } }

        float _nextReport;
        void ReportTick()
        {
            if (Time.realtimeSinceStartup < _nextReport) return;
            _nextReport = Time.realtimeSinceStartup + 120f;
            if (_climbs > 0 || _attentes > 0)
                Plugin.Log.LogInfo("[Échelle] 2 dernières minutes : " + _climbs + " passage(s) par une échelle (" + _columns + " colonne(s)), "
                    + _attentes + " attente(s) de son tour au bout d'une échelle" + (_attentesForcees > 0 ? " dont " + _attentesForcees + " partie(s) après " + AttenteMax.ToString("F0") + " s" : "")
                    + ", au plus " + _grimpeursMax + " grimpeur(s) à la fois sur une colonne (réglage GrimpeursParColonne = " + Plugin.GrimpeursParColonne.Value + ").");
            _climbs = 0; _attentes = 0; _attentesForcees = 0; _grimpeursMax = 0; _lignesPassage = 0;
        }

        internal static string Report()
        {
            string s = _climbs > 0 ? _climbs + " passage(s) par une échelle" : null;
            _climbs = 0;
            return s;
        }
    }
}

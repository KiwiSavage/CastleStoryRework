// Diagnostic des arrêts en marche (« ils buggent devant les escaliers avec leur ressource ») :
//   - arrêt = un Bricktron du joueur qui suit un chemin mais n'a pas bougé de plus de 15 cm depuis 2 s ;
//   - chemin bloqué = Locomotion4.PathBlockedAt (le jeu abandonne le pas suivant et recalcule).
// Pour chacun : chargé ou non, sur une marche d'escalier / pente (hauteur de sol non entière) ou non,
// en escalade, et un autre Bricktron juste devant ou non. Toutes les 2 minutes, un résumé + les 3 endroits les plus
// touchés (coordonnées de case) dans le journal.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Engine;
using Brix.Game.AI;
using Brix.Game.AI.Pathfinding;
using Brix.Engine.Nature;
using Brix.Pathfinding.Test;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;

namespace CastleStoryRework.AI
{
    public class Arrets : MonoBehaviour
    {
        class Track { public Vector3 pos; public float since; public bool stalled; public float stallStart; }
        class Stat { public int n, loaded, stairs, climbing, crowd, diag; public float seconds; }

        static readonly Dictionary<Locomotion4, Track> _tracks = new Dictionary<Locomotion4, Track>();
        static Stat _stall = new Stat(), _blocked = new Stat();
        static readonly Dictionary<XYZ, int> _spots = new Dictionary<XYZ, int>();
        static readonly Dictionary<string, int> _why = new Dictionary<string, int>();
        static FieldInfo _labor, _iter;
        static PropertyInfo _hasCurrent;
        static float _next, _nextReport;
        static Locomotion4[] _locos = new Locomotion4[0];
        static float _locosAt = -100f;
        // 0.41.1 : réflexion préparée une fois (avant : Traverse à chaque chemin bloqué) ; appel depuis CheckSnapToFloor
        // repéré par un compteur posé autour de cette méthode (avant : StackTrace à chaque chemin bloqué)
        static Func<Locomotion4, bool> _isClimbing;
        // 0.41.2 : PositionNext renvoie une case (XYZ) : le délégué en Vector3 n'était jamais créé, « dy » manquait au journal
        static Func<Locomotion4, XYZ> _positionNext;
        [ThreadStatic] static int _snapDepth;
        // 0.41.1 : PopOutOfGround (appelé seulement par CheckSnapToFloor) appelle aussi PathBlockedAt : compteur à part pour
        // que le diagnostic nomme le bon appelant (le dégagement, lui, dépend toujours du seul _snapDepth).
        [ThreadStatic] static int _popDepth;
        static float _nextTrace;
        // 0.41.2 (rapport du 18/12 : 1030 blocages sur 1812 « origine non relevée ») : la pile d'appels est relevée au moins
        // une fois par endroit (case) ; les blocages suivants au même endroit, quand le relevé est rationné, reprennent
        // cette origine. Au plus MaxOrigines endroits par période de 2 min (un relevé chacun).
        static readonly Dictionary<XYZ, string> _origineIci = new Dictionary<XYZ, string>();
        const int MaxOrigines = 64;
        static int _attribuees, _ignoresEchelle;

        internal static void Init(Harmony h)
        {
            _labor = AccessTools.Field(typeof(Locomotion4), "Labor");
            _iter = AccessTools.Field(typeof(Locomotion4), "PathIterator");
            _isClimbing = Delegue<Func<Locomotion4, bool>>(AccessTools.Method(typeof(Locomotion4), "IsClimbing"));
            PropertyInfo next = AccessTools.Property(typeof(Locomotion4), "PositionNext");
            _positionNext = next == null ? null : Delegue<Func<Locomotion4, XYZ>>(next.GetGetMethod(true));
            MethodInfo snap = AccessTools.Method(typeof(Locomotion4), "CheckSnapToFloor");
            if (snap != null)
                h.Patch(snap, prefix: new HarmonyMethod(typeof(Arrets).GetMethod("SnapPrefix")),
                    finalizer: new HarmonyMethod(typeof(Arrets).GetMethod("SnapFinalizer")));
            else Plugin.Log.LogWarning("[Arrêts] Locomotion4.CheckSnapToFloor introuvable : dégagement inactif.");
            try
            {
                MethodInfo pop = AccessTools.Method(typeof(Locomotion4), "PopOutOfGround");
                if (pop != null)
                    h.Patch(pop, prefix: new HarmonyMethod(typeof(Arrets).GetMethod("PopPrefix")),
                        finalizer: new HarmonyMethod(typeof(Arrets).GetMethod("PopFinalizer")));
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Arrêts] PopOutOfGround non suivi (diagnostic seulement) : " + e.Message); }
            h.Patch(AccessTools.Method(typeof(Locomotion4), "PathBlockedAt"),
                postfix: new HarmonyMethod(typeof(Arrets).GetMethod("PathBlockedPostfix")));
        }

        static T Delegue<T>(MethodInfo m) where T : class
        {
            if (m == null) return null;
            try { return Delegate.CreateDelegate(typeof(T), m) as T; } catch { return null; }
        }

        public static void SnapPrefix() { _snapDepth++; }
        public static void SnapFinalizer() { if (_snapDepth > 0) _snapDepth--; }
        public static void PopPrefix() { _popDepth++; }
        public static void PopFinalizer() { if (_popDepth > 0) _popDepth--; }

        static Labor LaborOf(Locomotion4 l) { try { return _labor == null ? null : _labor.GetValue(l) as Labor; } catch { return null; } }

        static bool Loaded(Labor lab) { try { return lab != null && lab.recepteur != null && !lab.recepteur.IsEmpty(); } catch { return false; } }

        static bool OnStairs(Vector3 p)
        {
            try
            {
                XYZ v = new XYZ(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y + 0.3f), Mathf.FloorToInt(p.z));
                for (int dy = 0; dy >= -1; dy--)
                {
                    WalkablePathNode n = PathNodeRegistry.At(new XYZ(v.x, v.y + dy, v.z));
                    if (n == null || n.IsEmpty) continue;
                    float hgt = n.GetSurfaceHeight(0f, 0f);
                    float frac = hgt - Mathf.Floor(hgt);
                    return frac > 0.05f && frac < 0.95f;
                }
            }
            catch { }
            return false;
        }

        static bool Crowded(Locomotion4 me, Vector3 p)
        {
            foreach (Locomotion4 o in _locos)
                if (o != null && o != me && (o.transform.position - p).sqrMagnitude < 1.2f * 1.2f) return true;
            return false;
        }

        static void Count(Stat s, Locomotion4 l, Labor lab, Vector3 p, float seconds)
        {
            s.n++; s.seconds += seconds;
            if (Loaded(lab)) s.loaded++;
            if (OnStairs(p)) s.stairs++;
            try { if (_isClimbing != null && _isClimbing(l)) s.climbing++; } catch { }
            if (Crowded(l, p)) s.crowd++;
            if (Trajets.NearCut(XYZ.FromVector3(p))) s.diag++;
            // 0.41.2 : case arrondie comme XYZ.FromVector3 (avant : FloorToInt, les pieds à y = 136,67 tombaient dans la case
            // 136, sous la case réelle 137 : endroits du rapport décalés d'une case vers le bas et en x/z)
            XYZ k = XYZ.FromVector3(p);
            int cnt; _spots.TryGetValue(k, out cnt); _spots[k] = cnt + 1;
        }

        public static void PathBlockedPostfix(Locomotion4 __instance)
        {
            // 0.41.1 : rien à faire (journal coupé et pas un échec de SnapToFloor à dégager) → sortie immédiate
            bool diag = Plugin.StallDiagnostic.Value;
            bool snap = _snapDepth > 0;
            if (!diag && !(snap && Plugin.Unstick.Value)) return;
            try
            {
                // 0.41.2 (rapport du 18/12 : 1812 « chemins bloqués » en 2 min aux deux bouts d'une échelle) : Harmony appelle
                // ce postfix même quand le plugin Logistique a sauté PathBlockedAt (Bricktron sur l'échelle, qui attend son
                // tour au bout ou qui va la prendre) : ce ne sont pas des blocages, on les compte à part
                if (LiensChemin.Pilote(__instance)) { if (diag) _ignoresEchelle++; return; }
                Labor lab = LaborOf(__instance);
                if (lab == null || lab.faction == null || lab.faction.isAI) return;
                if (snap) Unstick(__instance);
                if (!diag) return;
                Vector3 pos = __instance.transform.position;
                Count(_blocked, __instance, lab, pos, 0f);
                XYZ ici = XYZ.FromVector3(pos);
                string caller;
                if (snap) caller = _popDepth > 0 ? "Locomotion4.CheckSnapToFloor > PopOutOfGround" : "Locomotion4.CheckSnapToFloor";
                else
                {
                    string connue;
                    bool deja = _origineIci.TryGetValue(ici, out connue);
                    // pile d'appels relevée au plus 5 fois par seconde (coûteuse sous Mono), et une fois au moins par endroit
                    if (Time.realtimeSinceStartup >= _nextTrace || (!deja && _origineIci.Count < MaxOrigines))
                    {
                        _nextTrace = Time.realtimeSinceStartup + 0.2f;
                        caller = Origine();
                        if (deja || _origineIci.Count < MaxOrigines) _origineIci[ici] = caller;
                    }
                    else if (deja) { caller = connue; _attribuees++; }
                    else caller = "(origine non relevée)";
                }
                string dy = "";
                try
                {
                    if (_positionNext != null)
                        dy = " dy" + (_positionNext(__instance).y - ici.y);
                }
                catch { }
                string key = caller + dy + (Loaded(lab) ? " chargé" : "");
                int c0; _why.TryGetValue(key, out c0); _why[key] = c0 + 1;
            }
            catch { }
        }

        static string Origine()
        {
            var st = new System.Diagnostics.StackTrace(2, false);
            for (int i = 0; i < Math.Min(8, st.FrameCount); i++)
            {
                MethodBase m = st.GetFrame(i).GetMethod();
                if (m == null || m.Name.Contains("PathBlockedAt") || m.DeclaringType == typeof(Arrets)) continue;
                return (m.DeclaringType == null ? "" : m.DeclaringType.Name + ".") + m.Name;
            }
            return "?";
        }

        // Dégagement : « SnapToFloor » échoue à chaque image (le pas suivant tombe sur une case sans sol praticable,
        // ex. un bloc posé sur la case où se tient le Bricktron) → le jeu déclare le chemin bloqué en boucle, des
        // centaines de fois par minute, au même endroit. Après 20 échecs en moins de 3 s, on replace le Bricktron sur la
        // case libre la plus proche (FloorPicker, comme le jeu quand il sort un Bricktron d'un obstacle).
        // 0.41.2 (journal du 13/12 : 37 blocages par CheckSnapToFloor en 549, 140, 614) : deux dégagements du même Bricktron
        // sont espacés de 10 s au moins (le jeu a le temps de recalculer son chemin) ; trois dégagements en moins d'une
        // minute = boucle (il retourne se coincer au même endroit) : une ligne au journal, avec la position.
        // Un Bricktron qui monte une échelle (LiensChemin.Pilote) n'est jamais dégagé.
        class Snap { public int n; public float since, dernier = -100f, boucleDebut = -100f; public int boucle; }
        static readonly Dictionary<Locomotion4, Snap> _snaps = new Dictionary<Locomotion4, Snap>();
        static MethodInfo _nearest;
        static int _unstuck, _bouclesNotees, _remontesNotes;
        const int RemonteeMax = 48;   // cases au plus au-dessus du Bricktron enterré

        // Bricktron dans un bloc plein : sa case (au niveau des hanches) est pleine. Relecture : pas « non ouverte »,
        // vrai aussi sur une marche ou un bloc partiel sous un plafond bas (escaliers, blocs partiels et échelles ne
        // sont jamais pleins).
        static bool Enterre(Vector3 p)
        {
            try { return Voxel.IsFull(XYZ.FromVector3(p + Vector3.up * 0.5f)); } catch { return false; }
        }

        // Personnage porté, en l'air, mort ou parenté à autre chose (collider de chute) : le déplacer serait écrasé
        // par son parent ou fausserait sa position (même test que MeteoGouttes.Porte, sans allocation).
        static bool Porte(Locomotion4 l)
        {
            if (l.IsGrabbed || l.IsAirborne || l.IsDead) return true;
            Transform p = l.ParentAtCreation;
            return p != null && l.transform.parent != p;
        }

        // Première case au-dessus qui a un nœud de chemin praticable et deux cases d'air (Voxel.IsOpen teste déjà la
        // case et celle du dessus), sans rocher ni minerai (comme FloorPicker.IsOpen) : le jeu y trouve alors une place
        // libre, ou on prend la case elle-même, posée sur sa surface.
        static bool Remonter(Locomotion4 l, Vector3 from, out Vector3 to)
        {
            to = from;
            XYZ c = XYZ.FromVector3(from + Vector3.up * 0.5f);
            for (int k = 1; k <= RemonteeMax; k++)
            {
                XYZ v = new XYZ(c.x, c.y + k, c.z);
                if (!Voxel.IsOpen(v) || NatureRegistry.HasNatureBlockerAt(v)) continue;
                WalkablePathNode n = PathNodeRegistry.At(v);
                if (n == null || n.IsEmpty) continue;
                Vector3 pos = v.ToVector3();
                pos.y = n.GetSurfaceHeight(pos);
                object r = _nearest.Invoke(l, new object[] { pos });
                to = r is Vector3 && (Vector3)r != Vector3.zero ? (Vector3)r : pos;
                return true;
            }
            return false;
        }
        static void Unstick(Locomotion4 l)
        {
            if (!Plugin.Unstick.Value) return;   // (le compteur de CheckSnapToFloor dit déjà que c'est un échec de sol)
            float now = Time.time;
            Snap s;
            if (!_snaps.TryGetValue(l, out s))
            {
                if (_snaps.Count > 256) _snaps.Clear();   // relecture 0.41.2 : Bricktrons disparus (morts, partie rechargée)
                s = new Snap(); _snaps[l] = s;
            }
            if (now - s.since > 3f) { s.n = 1; s.since = now; return; }
            if (++s.n < 20) return;
            s.n = 0; s.since = now;
            if (now - s.dernier < 10f) return;          // dégagé il y a moins de 10 s : on laisse le jeu recalculer
            if (LiensChemin.Pilote(l)) return;          // montée d'échelle en cours : surtout pas
            s.dernier = now;                            // relecture : même si la suite échoue (pas de message toutes les 3 s)
            try
            {
                if (_nearest == null) _nearest = AccessTools.Method(typeof(Locomotion4), "GetNearestFreePosition");
                if (_nearest == null) return;
                object r = _nearest.Invoke(l, new object[] { l.transform.position });
                if (!(r is Vector3)) return;
                Vector3 to = (Vector3)r;
                Vector3 from = l.transform.position;
                // 0.43.2 (journal du 21/12 : Kobalt et Bulba projetés par un coup, « BricktronFlailingCollider », retombés
                // 9 et 13 cases sous la surface, dans la terre) : le jeu ne cherche une case libre qu'à 5 cases autour et
                // rend la position d'origine s'il n'en trouve pas ; le dégagement « replaçait » alors le Bricktron sur
                // place, en boucle. Enterré : on le remonte par sa colonne jusqu'à la première case praticable.
                bool remonte = false;
                // Relecture : seulement le vrai « rien trouvé » (FloorPicker rend alors l'origine telle quelle ; == de Unity
                // tolère 1e-5), chez l'hôte (seul à décider des déplacements), pour un Bricktron qui marche lui-même.
                if (to == from && NetworkServer.active && !Porte(l) && Enterre(from))
                {
                    Vector3 haut;
                    if (!Remonter(l, from, out haut)) return;
                    to = haut; remonte = true;
                }
                if (to == Vector3.zero || (!remonte && (to - from).sqrMagnitude > 25f)) return;
                l.transform.position = to;
                _unstuck++;
                if (remonte && _remontesNotes++ < 10)
                    Plugin.Log.LogWarning("[Arrêts] " + l.name + " enterré en " + from.ToString("F1") + " (sous le sol, sans case libre autour) : remonté en "
                        + to.ToString("F1") + ".");
                if (now - s.boucleDebut > 60f) { s.boucleDebut = now; s.boucle = 0; }
                if (++s.boucle == 3 && _bouclesNotees++ < 10)
                    Plugin.Log.LogWarning("[Arrêts] " + l.name + " dégagé 3 fois en moins d'une minute (dernier : " + from.ToString("F1") + " → " + to.ToString("F1")
                        + ") : il retourne se coincer au même endroit (sol ou bloc mal relié par le jeu).");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Arrêts] dégagement impossible : " + (e.InnerException ?? e).Message); }
        }

        static bool Following(Locomotion4 l)
        {
            try
            {
                object it = _iter == null ? null : _iter.GetValue(l);
                if (it == null) return false;
                if (_hasCurrent == null) _hasCurrent = it.GetType().GetProperty("HasCurrent");
                return _hasCurrent != null && (bool)_hasCurrent.GetValue(it, null);
            }
            catch { return false; }
        }

        void Update()
        {
            if (!Plugin.StallDiagnostic.Value) return;
            float now = Time.time;
            if (now < _next) return;
            _next = now + 0.5f;
            if (Time.realtimeSinceStartup - _locosAt > 5f) { _locos = FindObjectsOfType<Locomotion4>(); _locosAt = Time.realtimeSinceStartup; }
            foreach (Locomotion4 l in _locos)
            {
                if (l == null) continue;
                Labor lab = LaborOf(l);
                if (lab == null || lab.faction == null || lab.faction.isAI) continue;
                Track t;
                if (!_tracks.TryGetValue(l, out t)) { t = new Track { pos = l.transform.position, since = now }; _tracks[l] = t; continue; }
                Vector3 p = l.transform.position;
                bool following = Following(l);
                // 0.41.2 : sur une échelle ou en attente de son tour au bout : ni arrêt en marche, ni dégagement
                if (LiensChemin.Pilote(l)) { t.stalled = false; t.pos = p; t.since = now; continue; }
                if ((p - t.pos).sqrMagnitude > 0.15f * 0.15f || !following)
                {
                    if (t.stalled) Count(_stall, l, lab, t.pos, now - t.stallStart);
                    t.stalled = false; t.pos = p; t.since = now;
                    continue;
                }
                if (!t.stalled && now - t.since >= 2f) { t.stalled = true; t.stallStart = t.since; }
            }
            Report(now);
        }

        static string Describe(Stat s, bool withTime)
        {
            if (s.n == 0) return "aucun";
            return s.n + (withTime ? " (" + (s.seconds / s.n).ToString("0.0") + " s en moyenne)" : "") + " : chargés " + Pct(s.loaded, s.n) +
                   ", sur marche/pente " + Pct(s.stairs, s.n) + ", en escalade " + Pct(s.climbing, s.n) + ", autre Bricktron à moins d'1 m " + Pct(s.crowd, s.n) + ", sur une diagonale lissée " + Pct(s.diag, s.n);
        }

        // Blocs autour de l'endroit le plus touché (étages y-1, y, y+1 ; 3x3), pour comprendre la géométrie.
        static readonly HashSet<XYZ> _dumped = new HashSet<XYZ>();
        static void DumpSpot(XYZ c)
        {
            if (_dumped.Contains(c) || _dumped.Count > 10) return;
            _dumped.Add(c);
            // 0.41.2 (journal du 13/12 : « relevé impossible : Exception has been thrown by the target of an invocation ») :
            // Voxel.GetBlockInfo appelé directement (avant : par réflexion, l'erreur réelle était cachée) et case par case :
            // une case illisible (hors du monde chargé) s'affiche « ? » au lieu d'annuler tout le relevé ; la première
            // erreur est journalisée avec sa vraie cause.
            Exception premiere = null;
            var sb = new System.Text.StringBuilder("[Arrêts] blocs autour de " + c + " (x-1..x+1, z-1..z+1) : ");
            for (int dy = -1; dy <= 1; dy++)
            {
                sb.Append(" | y").Append(dy >= 0 ? "+" : "").Append(dy).Append(':');
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        XYZ p = new XYZ(c.x + dx, c.y + dy, c.z + dz);
                        string name = "?";
                        try
                        {
                            BlockInfo bi = Voxel.GetBlockInfo(p);
                            name = bi == null || bi.Key == null ? "-" : bi.Key.ToString();
                            if (name.Contains(".")) name = name.Substring(name.LastIndexOf('.') + 1);
                            if (name.Length == 0 || name == "Empty") name = "-";
                        }
                        catch (Exception e) { if (premiere == null) premiere = e.InnerException ?? e; }
                        bool marche = false;
                        try { WalkablePathNode n = PathNodeRegistry.At(p); marche = n != null && !n.IsEmpty; } catch (Exception e) { if (premiere == null) premiere = e.InnerException ?? e; }
                        sb.Append(' ').Append(name).Append(marche ? "*" : "");
                    }
            }
            Plugin.Log.LogInfo(sb.Append("   (* = case où l'on peut marcher)").ToString());
            if (premiere != null) Plugin.Log.LogWarning("[Arrêts] relevé partiel (cases « ? ») : " + premiere.GetType().Name + " : " + premiere.Message);
        }

        // 0.41.2, suite (rapport du 18/12 : endroits bloqués près d'une brouette posée ?) : une brouette (composant
        // « BrouetteObjet » du plugin Logistique, cherché par son nom : l'IA ne référence jamais Logistique) à 1 m ou
        // moins d'un endroit du rapport ? Recherche faite une fois par rapport (toutes les 2 minutes), pas à chaque image.
        static Type _typeBrouette;
        static bool _typeBrouetteCherche;
        static UnityEngine.Object[] Brouettes()
        {
            try
            {
                if (!_typeBrouetteCherche)
                {
                    _typeBrouetteCherche = true;
                    _typeBrouette = AccessTools.TypeByName("CastleStoryRework.Logistique.BrouetteObjet");
                }
                return _typeBrouette == null ? null : UnityEngine.Object.FindObjectsOfType(_typeBrouette);
            }
            catch { return null; }
        }

        // distance de la brouette la plus proche (à 1 m ou moins) du centre de la case, -1 sinon
        static float BrouettePres(UnityEngine.Object[] brouettes, XYZ c)
        {
            if (brouettes == null) return -1f;
            Vector3 centre = c.ToVector3();
            float best = -1f;
            for (int i = 0; i < brouettes.Length; i++)
            {
                Component b = brouettes[i] as Component;
                if (b == null) continue;
                float d = Vector3.Distance(b.transform.position, centre);
                if (d <= 1f && (best < 0f || d < best)) best = d;
            }
            return best;
        }

        static string Pct(int a, int n) { return (100 * a / Math.Max(1, n)) + " %"; }

        static void Report(float now)
        {
            if (now < _nextReport) return;
            bool first = _nextReport == 0f;
            _nextReport = now + 120f;
            if (first || _stall.n + _blocked.n + _ignoresEchelle == 0) return;
            var top = new List<KeyValuePair<XYZ, int>>(_spots);
            top.Sort((a, b) => b.Value.CompareTo(a.Value));
            var sb = new System.Text.StringBuilder();
            UnityEngine.Object[] brouettes = Brouettes();
            for (int i = 0; i < Math.Min(3, top.Count); i++)
            {
                sb.Append(top[i].Key).Append(" x").Append(top[i].Value);
                float d = BrouettePres(brouettes, top[i].Key);
                if (d >= 0f) sb.Append(" [brouette à ").Append(d.ToString("F1")).Append(" m]");
                sb.Append("  ");
            }
            Plugin.Log.LogInfo("[Arrêts] 2 dernières minutes : arrêts en marche " + Describe(_stall, true) + " | chemins bloqués " +
                               Describe(_blocked, false) + " | endroits : " + sb);
            if (_why.Count > 0)
            {
                var w = new List<KeyValuePair<string, int>>(_why);
                w.Sort((a, b) => b.Value.CompareTo(a.Value));
                var sw = new System.Text.StringBuilder();
                for (int i = 0; i < Math.Min(5, w.Count); i++) sw.Append(w[i].Key).Append(" x").Append(w[i].Value).Append(" ; ");
                Plugin.Log.LogInfo("[Arrêts] origine des blocages : " + sw + (_attribuees > 0 ? "(dont " + _attribuees + " attribué(s) d'après l'origine relevée au même endroit)" : ""));
            }
            if (_ignoresEchelle > 0)
                Plugin.Log.LogInfo("[Arrêts] " + _ignoresEchelle + " « chemin bloqué » ignoré(s) : Bricktron sur une échelle, en attente de son tour ou au départ (le jeu ne le déplace pas à ce moment-là).");
            _attribuees = 0; _ignoresEchelle = 0; _origineIci.Clear();
            if (top.Count > 0 && top[0].Value >= 5) DumpSpot(top[0].Key);
            if (_unstuck > 0) Plugin.Log.LogInfo("[Arrêts] " + _unstuck + " Bricktron(s) dégagé(s) (replacés sur la case libre la plus proche).");
            _unstuck = 0;
            if (_snaps.Count > 500) _snaps.Clear();
            _stall = new Stat(); _blocked = new Stat(); _spots.Clear(); _why.Clear();
            if (_tracks.Count > 2000) _tracks.Clear();
        }
    }
}

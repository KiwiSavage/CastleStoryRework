// Déplacements fluides chez l'invité d'une partie multijoueur (0.11.0).
// Le jeu synchronise les positions avec Brix.Game.Network.UNetTransform : l'hôte en envoie au plus 6 par seconde, et
// l'invité parcourt à chaque image une fraction FIXE du reste du chemin (Lerp, taux 9 par seconde). Il part donc vite
// puis freine avant la position suivante : une unité qui marche à vitesse constante avance par à-coups.
// Ici, l'unité suit à vitesse constante le chemin des positions reçues, et arrive à la dernière un peu après l'arrivée
// prévue de la suivante.
// Chemin et non ligne droite (retour du 21/12/2026 : « l'invité voit un bricktron passer à travers le sol ») : une
// première version gardait la ligne droite du jeu vers la dernière position reçue, en ralentissant seulement. L'unité,
// pas encore arrivée à la position précédente, coupait alors en diagonale vers la suivante, à travers l'arête d'un bloc
// quand elle montait ou descendait une marche. Maintenant elle passe par chaque position reçue, et une marche se
// franchit en deux temps : en montée elle s'élève puis avance, en descente elle avance puis descend.
// Mort d'une unité (retour du 21/12/2026 : « le bricktron devait mourir mais [il] est resté au sol et a traversé ») :
// Locomotion4.RpcDie crée le cadavre chez chaque joueur, à la position AFFICHÉE de l'unité (Corpse.Spawn copie le
// transform). Chez l'invité, cette position a du retard sur l'hôte (le jeu comme ce mod la rejoignent en douceur) et
// peut être au bord d'une marche, dans le bloc : les pièces physiques du cadavre, nées dans le sol, passent au travers.
// Juste avant, l'unité est replacée à la dernière position reçue de l'hôte, où elle se tenait vraiment.
// La téléportation au-delà de 10 m et les objets physiques (UpdateOnlyOnSleep) restent à la méthode d'origine.
// Rien n'est envoyé sur le réseau et rien ne change chez l'hôte : le mod n'est utile que chez l'invité.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Game.AI;
using Brix.Game.Network;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;

namespace CastleStoryRework.Perf
{
    static class FluiditeInvite
    {
        const float IntervalleDepart = 0.2f, IntervalleMin = 0.1f, IntervalleMax = 0.4f;
        const float EcartMax = 0.5f;     // au-delà, l'unité était à l'arrêt : l'écart ne mesure pas la cadence d'envoi
        const float Marge = 1.3f;        // arrivée prévue après la position suivante, pour ne pas s'arrêter entre deux
        const float DelaiPurge = 30f;
        const float Teleportation = 10f; // même seuil que le jeu : au-delà, la méthode d'origine replace l'unité d'un coup
        const float MarcheMin = 0.2f;    // écart de hauteur à partir duquel le pas se fait en deux temps (marche)
        const float AvanceMin = 0.05f;   // en dessous, déplacement vertical seul (échelle, chute) : pas de coin
        const float MarcheMax = 1.1f;    // au-delà (chute, projection), pas une marche : ligne droite
        const float AvanceMax = 1.5f;    // idem pour l'avance horizontale d'un pas
        const float AbsenceMax = 0.5f;   // objet non vu depuis plus longtemps (rendu à la réserve puis resservi) : repart à zéro
        const int PointsMax = 8;         // chemin en attente au plus (en retard, les plus anciens sont sautés)

        class Suivi
        {
            public UNetTransform Objet;
            public Vector3 Position;
            public Quaternion Rotation;
            public float Recue, Fin, Vue, Intervalle = IntervalleDepart;
            public readonly List<Vector3> Chemin = new List<Vector3>(4);   // le dernier point est la dernière position reçue
        }

        static readonly Dictionary<int, Suivi> Suivis = new Dictionary<int, Suivi>();
        static readonly List<int> Perdus = new List<int>();
        static float _prochainePurge;
        static bool _arrete;
        static AccessTools.FieldRef<UNetTransform, bool> _basculeMaj;   // UNetTransform._updateToggle (privé)

        public static void Init(Harmony h)
        {
            MethodInfo m = AccessTools.DeclaredMethod(typeof(UNetTransform), "BrixUpdate");
            if (m == null) throw new MissingMethodException("UNetTransform.BrixUpdate");
            if (AccessTools.Field(typeof(UNetTransform), "_updateToggle") == null) throw new MissingFieldException("UNetTransform._updateToggle");
            _basculeMaj = AccessTools.FieldRefAccess<UNetTransform, bool>("_updateToggle");
            h.Patch(m, prefix: new HarmonyMethod(typeof(FluiditeInvite).GetMethod("BrixUpdatePrefix")));
            try
            {
                MethodInfo mort = AccessTools.DeclaredMethod(typeof(Locomotion4), "RpcDie");
                if (mort == null) throw new MissingMethodException("Locomotion4.RpcDie");
                if (AccessTools.Field(typeof(Locomotion4), "IsCorpse") != null)
                    _estCadavre = AccessTools.FieldRefAccess<Locomotion4, bool>("IsCorpse");
                h.Patch(mort, prefix: new HarmonyMethod(typeof(FluiditeInvite).GetMethod("MortPrefix")));
                Plugin.Log.LogInfo("Patch OK : Locomotion4.RpcDie (cadavre à la position de l'hôte chez l'invité)");
            }
            catch (Exception e) { Plugin.Log.LogWarning("Cadavre chez l'invité : " + e.Message); }
        }

        static bool _sansSynchroSignale;
        static AccessTools.FieldRef<Locomotion4, bool> _estCadavre;   // Locomotion4.IsCorpse (privé)

        // Chez l'invité seulement, avant la création du cadavre : unité replacée là où l'hôte l'a vue en dernier.
        // IsCorpse vrai : RpcDie ne fait rien (déjà mort), on ne touche à rien non plus.
        public static void MortPrefix(Locomotion4 __instance)
        {
            if (_arrete || NetworkServer.active || __instance == null || (_estCadavre != null && _estCadavre(__instance))) return;
            try
            {
                UNetTransform t = __instance.GetComponent<UNetTransform>();
                if (t == null)
                {
                    if (!_sansSynchroSignale) { _sansSynchroSignale = true; Plugin.Log.LogInfo("Cadavre chez l'invité : unité sans UNetTransform (" + __instance.name + "), laissée telle quelle"); }
                    return;
                }
                Transform tr = __instance.transform;
                Vector3 p = t.NetworkLastServerPosition;
                if (p == Vector3.zero) return;   // garde-fou : Awake et l'état initial du réseau la remplissent toujours
                tr.position = p;
                tr.rotation = t.NetworkLastServerRotation;
                Suivis.Remove(t.GetInstanceID());
            }
            catch (Exception e) { Plugin.Log.LogWarning("Cadavre chez l'invité : " + e.Message); }
        }

        // BrixUpdate ne tourne que chez l'invité (UNetTransform.HasUpdate = !NetworkServer.active).
        // false : déplacement fait ici, la méthode d'origine est sautée.
        public static bool BrixUpdatePrefix(UNetTransform __instance)
        {
            // UpdateOnlyOnSleep : objets physiques, dont l'hôte n'envoie la position qu'à l'arrêt ; laissés au jeu.
            // UpdateToggle faux : la méthode d'origine ne déplace rien non plus.
            if (_arrete || __instance.UpdateOnlyOnSleep || !_basculeMaj(__instance)) return true;
            try { return !Regler(__instance); }
            catch (Exception e)
            {
                _arrete = true;
                Suivis.Clear();
                Plugin.Log.LogWarning("Déplacements chez l'invité : " + e.Message + " (déplacement d'origine remis)");
                return true;
            }
        }

        // true si l'unité a été déplacée ici
        static bool Regler(UNetTransform t)
        {
            float maintenant = Time.time, dt = Time.deltaTime;
            if (maintenant >= _prochainePurge || maintenant < _prochainePurge - DelaiPurge) Purger(maintenant);

            Transform tr = t.transform;
            Vector3 actuelle = tr.position;
            Vector3 p = t.NetworkLastServerPosition;
            Quaternion r = t.NetworkLastServerRotation;
            int id = t.GetInstanceID();
            Suivi s;
            if (!Suivis.TryGetValue(id, out s))
            {
                s = new Suivi { Objet = t };
                Suivis[id] = s;
                Repartir(s, p, r, maintenant);
                return false;
            }
            if (maintenant - s.Vue > AbsenceMax)
            {
                // objet recyclé par la réserve du jeu (même GameObject, même identifiant) ou longtemps désactivé :
                // l'ancien chemin ne vaut plus rien, sans quoi l'unité ferait un aller-retour vers l'ancienne position
                Repartir(s, p, r, maintenant);
                return false;
            }
            s.Vue = maintenant;
            if ((actuelle - p).sqrMagnitude > Teleportation * Teleportation)
            {
                // téléportation par la méthode d'origine ; le chemin repart de la position reçue
                Repartir(s, p, r, maintenant);
                return false;
            }
            // comparaison exacte, composante par composante : l'opérateur == de Unity ignore les petits écarts, et Equals
            // (sans IEquatable dans Unity 5.6) mettrait l'argument en boîte à chaque image
            bool bouge = !Meme(p, s.Position);
            if (bouge || !Meme(r, s.Rotation))
            {
                float ecart = maintenant - s.Recue;
                if (ecart > 0f && ecart <= EcartMax)
                    s.Intervalle = Mathf.Clamp(Mathf.Lerp(s.Intervalle, ecart, 0.2f), IntervalleMin, IntervalleMax);
                if (bouge) Ajouter(s, s.Position, p);
                s.Position = p;
                s.Rotation = r;
                s.Recue = maintenant;
                // l'image en cours compte déjà un pas de déplacement
                s.Fin = maintenant - dt + s.Intervalle * Marge;
            }

            // fraction du reste à parcourir pendant cette image : vitesse constante jusqu'à Fin, puis taux du jeu
            float reste = s.Fin - (maintenant - dt);
            float fraction = reste > 0f ? (dt <= 0f ? 0f : Mathf.Min(1f, dt / reste)) : Mathf.Clamp01(t.InterpolationRate * dt);

            List<Vector3> c = s.Chemin;
            float longueur = 0f;
            Vector3 a = actuelle;
            for (int i = 0; i < c.Count; i++) { longueur += Vector3.Distance(a, c[i]); a = c[i]; }
            float pas = longueur * fraction;
            Vector3 pos = actuelle;
            int atteints = 0;
            while (pas > 0f && atteints < c.Count)
            {
                Vector3 w = c[atteints];
                float d = Vector3.Distance(pos, w);
                if (d <= pas) { pos = w; pas -= d; atteints++; }
                else { pos += (w - pos) * (pas / d); pas = 0f; }
            }
            // le dernier point (position reçue) reste : l'unité y revient si autre chose la déplace
            if (atteints >= c.Count) atteints = c.Count - 1;
            if (atteints > 0) c.RemoveRange(0, atteints);

            tr.position = pos;
            tr.rotation = Quaternion.Lerp(tr.rotation, r, fraction);
            return true;
        }

        // Ajoute le pas de « de » à « vers » au chemin, en deux temps s'il franchit une marche
        static void Ajouter(Suivi s, Vector3 de, Vector3 vers)
        {
            List<Vector3> c = s.Chemin;
            float dy = vers.y - de.y;
            float dx = vers.x - de.x, dz = vers.z - de.z;
            float h2 = dx * dx + dz * dz;
            // vraie marche seulement : une chute ou une projection en diagonale reste en ligne droite
            if (Mathf.Abs(dy) >= MarcheMin && Mathf.Abs(dy) <= MarcheMax && h2 >= AvanceMin * AvanceMin && h2 <= AvanceMax * AvanceMax)
                c.Add(dy > 0f ? new Vector3(de.x, vers.y, de.z)      // montée : s'élever sur place, puis avancer
                              : new Vector3(vers.x, de.y, vers.z));  // descente : avancer, puis descendre
            c.Add(vers);
            if (c.Count > PointsMax) c.RemoveRange(0, c.Count - PointsMax);
        }

        // Chemin réduit à la position reçue (première vue, téléportation, objet recyclé)
        static void Repartir(Suivi s, Vector3 p, Quaternion r, float maintenant)
        {
            s.Position = p; s.Rotation = r; s.Recue = maintenant; s.Fin = maintenant; s.Vue = maintenant;
            s.Chemin.Clear(); s.Chemin.Add(p);
        }

        static bool Meme(Vector3 a, Vector3 b) { return a.x == b.x && a.y == b.y && a.z == b.z; }
        static bool Meme(Quaternion a, Quaternion b) { return a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w; }

        static void Purger(float maintenant)
        {
            _prochainePurge = maintenant + DelaiPurge;
            Perdus.Clear();
            foreach (KeyValuePair<int, Suivi> kv in Suivis)
                if (kv.Value.Objet == null) Perdus.Add(kv.Key);
            for (int i = 0; i < Perdus.Count; i++) Suivis.Remove(Perdus[i]);
        }
    }
}

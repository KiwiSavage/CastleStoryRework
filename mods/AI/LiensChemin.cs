// Liens de chemin supplémentaires (0.41.0) : point d'extension commun aux plugins Logistique (échelles) et Magique (portails).
// Une « source de liens » relie des cases que le jeu ne sait pas relier (pied et haut d'une colonne d'échelles, deux portails) :
//   1. CHEMINS : les liens sont ajoutés aux voisins du nœud de chemin (TerrainPathNode.Init, postfix) ; la source marque
//      elle-même les cases à refaire (MarquerSale) quand ses liens changent.
//   2. MOUVEMENT : à chaque image, pour chaque Locomotion4, les sources dans l'ordre (Ordre croissant) peuvent poursuivre un
//      mouvement en cours (montée d'échelle) puis en démarrer un (téléportation, départ de montée).
// Avec le plugin IA seul, aucune source n'est enregistrée : aucun patch n'est appliqué, aucun composant n'est créé.
using System;
using System.Collections.Generic;
using Brix.Engine;
using Brix.Game.AI;
using Brix.Game.AI.Pathfinding;
using Brix.Pathfinding;
using Brix.Pathfinding.Test;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public abstract class SourceLiens
    {
        /// <summary>Ordre de passage (petit = d'abord). Portail : 10, échelle : 20.</summary>
        public virtual int Ordre { get { return 100; } }
        /// <summary>Vrai s'il n'y a aucun lien (la source est alors ignorée dans Init et pour les départs).</summary>
        public abstract bool Vide { get; }
        /// <summary>Vrai si un mouvement est en cours (Poursuivre doit être appelé même sans lien).</summary>
        public virtual bool Occupe { get { return false; } }
        /// <summary>Ajoute les branches du nœud situé en « at » (appeler LiensChemin.AjouterBranche).</summary>
        public abstract void Branches(TerrainPathNode noeud, TestTerrainLod lod, XYZ at);
        /// <summary>Poursuit un mouvement en cours ; vrai si ce Bricktron est pris en charge pour cette image.</summary>
        public virtual bool Poursuivre(Locomotion4 l) { return false; }
        /// <summary>Démarre un mouvement si le Bricktron est au bout d'un lien ; vrai si démarré.</summary>
        public virtual bool Demarrer(Locomotion4 l) { return false; }
        /// <summary>0.41.1 : ajoute les paires de cases reliées (de[i] → vers[i]) ; sert à réunir les régions connexes de
        /// Knowledge (LiensRegions), sans quoi l'IA ne choisit pas de tâche de l'autre côté d'un lien.</summary>
        public virtual void Paires(List<XYZ> de, List<XYZ> vers) { }
        /// <summary>0.41.2 : vrai si ce Bricktron est déplacé ou retenu par la source en ce moment (montée d'échelle, attente
        /// de son tour, départ imminent) : le dégagement des Bricktrons coincés et le diagnostic des arrêts (Arrets) le
        /// laissent alors tranquille. Appelé à chaque « chemin bloqué » : doit rester bon marché.</summary>
        public virtual bool Pilote(Locomotion4 l) { return false; }
        /// <summary>0.43.2 : longueur, en cases de marche, comptée pour franchir un lien de cette source dans le calcul de
        /// chemin, à la place de la distance entre ses deux bouts ; l'estimation de la distance restante passe aussi par ces
        /// liens (LiensRaccourcis). -1 = calcul du jeu (échelle : la hauteur de la colonne). Lu une fois par seconde.</summary>
        public virtual int CoutTrajet { get { return -1; } }
    }

    public static class LiensChemin
    {
        static readonly List<SourceLiens> _sources = new List<SourceLiens>();
        static bool _patche;
        static AccessTools.FieldRef<TerrainPathNode, PathBranch[]> _siblings;

        internal static List<SourceLiens> Sources { get { return _sources; } }

        /// <summary>0.41.2 : vrai si une source de liens déplace ce Bricktron (montée d'échelle en cours).</summary>
        public static bool Pilote(Locomotion4 l)
        {
            for (int i = 0; i < _sources.Count; i++)
            {
                // relecture 0.41.2 : aussi quand la source a des liens sans mouvement en cours (Bricktron qui va prendre l'échelle)
                try { SourceLiens s = _sources[i]; if ((s.Occupe || !s.Vide) && s.Pilote(l)) return true; } catch { }
            }
            return false;
        }

        /// <summary>Enregistre une source (à appeler dans Awake du plugin qui l'apporte).</summary>
        public static void Enregistrer(SourceLiens source)
        {
            if (source == null || _sources.Contains(source)) return;
            _sources.Add(source);
            _sources.Sort((a, b) => a.Ordre.CompareTo(b.Ordre));
            if (_patche) return;
            _patche = true;
            try
            {
                var h = new Harmony("fr.kiwisavage.castlestoryrework.ai.liens");
                h.Patch(AccessTools.Method(typeof(TerrainPathNode), "Init"),
                    postfix: new HarmonyMethod(typeof(LiensChemin).GetMethod("NodeInitPostfix")));
                Plugin.Log.LogInfo("Patch OK : TerrainPathNode.Init (liens de chemin : échelles, portails)");
            }
            catch (Exception e) { Plugin.Log.LogError("Patch liens de chemin : " + e); }
            // 0.43.2 : coût réduit des liens de portail et estimation de distance par ces liens (patchs séparés)
            try { LiensRaccourcis.Patcher(new Harmony("fr.kiwisavage.castlestoryrework.ai.raccourcis")); }
            catch (Exception e) { Plugin.Log.LogError("Patch raccourcis de chemin : " + e); }
            LiensRegions.Init();
            LiensChantiers.Init();
            try
            {
                var go = new GameObject("CsrLiensChemin");
                UnityEngine.Object.DontDestroyOnLoad(go);
                go.hideFlags = HideFlags.HideAndDontSave;
                go.AddComponent<LiensCheminComposant>();
            }
            catch (Exception e) { Plugin.Log.LogError("Liens de chemin (composant) : " + e); }
        }

        /// <summary>Marque des cases « à refaire » : le jeu reconstruit leurs nœuds de chemin.</summary>
        public static void MarquerSale(IEnumerable<XYZ> cases)
        {
            try
            {
                TestPathfinding tp = TestPathfinding.Instance;
                if (tp != null) foreach (XYZ d in cases) tp.DirtyVoxels.Add(d);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Liens] mise à jour des chemins : " + e.Message); }
        }

        public static void NodeInitPostfix(TerrainPathNode __instance, TestTerrainLod __0)
        {
            for (int i = 0; i < _sources.Count; i++)
            {
                SourceLiens s = _sources[i];
                if (s.Vide) continue;
                try { s.Branches(__instance, __0, __instance.RepresentativePosition); }
                catch (Exception e) { Plugin.Log.LogWarning("[Liens] lien de chemin : " + e.Message); }
            }
        }

        /// <summary>Ajoute au nœud une branche vers la case « to » (sans doublon).</summary>
        public static void AjouterBranche(TerrainPathNode node, TestTerrainLod lod, XYZ to, int poids)
        {
            TerrainPathNode other = lod.GetPathNode(to) as TerrainPathNode;
            if (other == null) return;
            if (_siblings == null) _siblings = AccessTools.FieldRefAccess<TerrainPathNode, PathBranch[]>("siblings");
            PathBranch[] cur = _siblings(node) ?? new PathBranch[0];
            foreach (PathBranch b in cur) if (b.Node == other) return;
            var next = new PathBranch[cur.Length + 1];
            Array.Copy(cur, next, cur.Length);
            next[cur.Length] = new PathBranch(other, PathBranch.BranchType.Full, poids);
            _siblings(node) = next;
        }
    }

    public class LiensCheminComposant : MonoBehaviour
    {
        Locomotion4[] _locos = new Locomotion4[0];
        float _locosAt = -100f;

        // 0.41.1 : une exception répétée à chaque image (pour chaque Bricktron) n'est journalisée qu'une fois par type
        // d'erreur, puis comptée toutes les 5 minutes
        readonly Dictionary<string, int> _erreurs = new Dictionary<string, int>();
        float _erreursAt = -1f;   // relecture : début de la fenêtre de 5 min, posé à la première erreur (pas à 0)
        void Erreur(string quoi, Exception e)
        {
            string cle = quoi + "|" + e.GetType().Name + "|" + e.Message;
            int n;
            _erreurs.TryGetValue(cle, out n);
            _erreurs[cle] = n + 1;
            if (n == 0) Plugin.Log.LogWarning("[Liens] " + quoi + " : " + e);
            float now = Time.realtimeSinceStartup;
            if (_erreursAt < 0f) _erreursAt = now;
            else if (now - _erreursAt > 300f)
            {
                foreach (var kv in _erreurs) if (kv.Value > 1) Plugin.Log.LogWarning("[Liens] " + kv.Key + " : " + kv.Value + " fois depuis 5 min.");
                _erreurs.Clear();
                _erreursAt = now;
            }
        }

        void LateUpdate()
        {
            LiensRaccourcis.Tick();   // 0.43.2 : relevé des liens de portail (une fois par seconde)
            List<SourceLiens> src = LiensChemin.Sources;
            bool actif = false;
            for (int i = 0; i < src.Count; i++) if (!src[i].Vide || src[i].Occupe) { actif = true; break; }
            if (!actif) return;
            if (Time.realtimeSinceStartup - _locosAt > 1f) { _locos = FindObjectsOfType<Locomotion4>(); _locosAt = Time.realtimeSinceStartup; }
            foreach (Locomotion4 l in _locos)
            {
                if (l == null) continue;
                bool pris = false;
                for (int i = 0; i < src.Count && !pris; i++)
                {
                    try { pris = src[i].Poursuivre(l); } catch (Exception e) { Erreur("mouvement", e); }
                }
                for (int i = 0; i < src.Count && !pris; i++)
                {
                    if (src[i].Vide) continue;
                    try { pris = src[i].Demarrer(l); } catch (Exception e) { Erreur("départ", e); }
                }
            }
        }
    }
}

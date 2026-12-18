// Effets de jeu : ralentissement sous la neige, l'orage ou la pluie, et lanternes allumées sous l'orage.
//
// Ralentissement (fiche meteo.md §6, méthode de repli) : les accesseurs Locomotion4.get_WalkSpeedMperS /
// get_RunSpeedMperS ne sont pas lus par la locomotion, qui lit directement Movement.Walking.WalkSpeedMperS et
// Movement.Running.RunSpeedMperS. On écrit donc ces champs (par les accesseurs en écriture, qui les visent), en gardant
// la vitesse d'origine de chaque personnage. Les valeurs d'origine sont remises :
//  - pendant chaque sauvegarde (GameObjectSerializer.GetJsonGameState, seul passage de l'état des objets vers le JSON),
//  - pendant Occupation.OnJobChange et Profession.set_CharacterLevel, qui recalculent la vitesse à partir de celle
//    du modèle ou de la vitesse courante : le jeu calcule toujours sur les vraies valeurs, et ce qu'il écrit devient
//    la nouvelle base ;
//  - à la fin de l'épisode, à l'arrêt de la météo et au changement de scène.
// Une vitesse changée par le jeu entre deux passages (valeur différente de la dernière écrite) devient la nouvelle base.
using System;
using System.Collections.Generic;
using Brix.Game.AI;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    public static class MeteoEffets
    {
        sealed class Vitesses
        {
            internal float Marche, Course;              // valeurs d'origine (base)
            internal float MarcheEcrite, CourseEcrite;  // dernières valeurs écrites par nous
        }

        internal static float Facteur = 1f;       // multiplicateur visé (1 = jeu d'origine)
        internal static float RalentiHote;        // pourcentage (0 à 1) reçu de l'hôte, chez un invité
        internal static float Lanternes;          // intensité d'orage appliquée aux lanternes (0 = règle du jeu)
        internal static bool GardeFouAbsent;      // un patch de protection a échoué : ralentissement coupé

        static readonly Dictionary<Locomotion4, Vitesses> _suivis = new Dictionary<Locomotion4, Vitesses>();
        static readonly List<Locomotion4> _morts = new List<Locomotion4>();
        static float _prochainBalayage;
        static int _profondeur;                   // sauvegarde ou recalcul du jeu en cours : vitesses d'origine en place
        static int _sauvegardesJournalisees;

        static readonly AccessTools.FieldRef<ActivateAtNight, float> _intensiteNuit =
            AccessTools.FieldRefAccess<ActivateAtNight, float>("_intensityAtNight");

        internal static int Suivis { get { return _suivis.Count; } }

        internal static float RalentissementActuel()
        {
            if (Meteo.EstInvite) return RalentiHote;
            switch (Meteo.Actuel)
            {
                case Phenomene.Neige: return Plugin.RalentissementNeige.Value / 100f;
                case Phenomene.Orage: return Plugin.RalentissementOrage.Value / 100f;
                case Phenomene.Pluie: return Plugin.RalentissementPluie.Value / 100f;
            }
            return 0f;
        }

        internal static void Tick()
        {
            float f = 1f - Mathf.Clamp01(RalentissementActuel()) * Meteo.Intensite;
            Facteur = f > 0.999f || GardeFouAbsent ? 1f : f;
            Lanternes = Plugin.LanternesSousOrage.Value && Meteo.Actuel == Phenomene.Orage && Meteo.Intensite > 0.5f
                ? Meteo.Intensite : 0f;

            if (_profondeur > 0) return;
            if (Facteur == 1f)
            {
                if (_suivis.Count > 0) RestaurerTout("fin du ralentissement");
                return;
            }
            float reel = Time.realtimeSinceStartup;
            if (reel < _prochainBalayage) return;
            _prochainBalayage = reel + 1f;
            Balayer();
        }

        // Personnages de la scène, relus au plus une fois par seconde (FindObjectsOfType alloue un tableau) : partagé par le
        // ralentissement et les éclaboussures des pas (MeteoGouttes). Le tableau peut contenir des objets détruits depuis.
        static Locomotion4[] _personnages = new Locomotion4[0];
        static float _personnagesLus = -10f;
        internal static Locomotion4[] Personnages()
        {
            float reel = Time.realtimeSinceStartup;
            if (reel - _personnagesLus >= 0.9f || reel < _personnagesLus)
            {
                _personnages = UnityEngine.Object.FindObjectsOfType<Locomotion4>();
                _personnagesLus = reel;
            }
            return _personnages;
        }

        // Une fois par seconde pendant un ralentissement : nouveaux personnages, nouvelle base, nouveau facteur.
        static void Balayer()
        {
            Locomotion4[] tous = Personnages();
            float f = Facteur;
            for (int n = 0; n < tous.Length; n++)
            {
                Locomotion4 l = tous[n];
                if (l == null) continue;
                try
                {
                    Vitesses v;
                    if (!_suivis.TryGetValue(l, out v))
                    {
                        v = new Vitesses { Marche = l.WalkSpeedMperS, Course = l.RunSpeedMperS };
                        _suivis[l] = v;
                    }
                    Ecrire(l, v, f);
                }
                catch (Exception e) { Meteo.Erreur("vitesse", e); }
            }
            Purger();
        }

        static void Ecrire(Locomotion4 l, Vitesses v, float f)
        {
            float m = l.WalkSpeedMperS, c = l.RunSpeedMperS;
            if (Mathf.Abs(m - v.MarcheEcrite) > 1e-4f) v.Marche = m;   // changée par le jeu : nouvelle base
            if (Mathf.Abs(c - v.CourseEcrite) > 1e-4f) v.Course = c;
            v.MarcheEcrite = v.Marche * f;
            v.CourseEcrite = v.Course * f;
            l.WalkSpeedMperS = v.MarcheEcrite;
            l.RunSpeedMperS = v.CourseEcrite;
        }

        static void Purger()
        {
            _morts.Clear();
            foreach (KeyValuePair<Locomotion4, Vitesses> kv in _suivis)
                if (kv.Key == null) _morts.Add(kv.Key);
            for (int n = 0; n < _morts.Count; n++) _suivis.Remove(_morts[n]);
            _morts.Clear();
        }

        // Remet les vitesses d'origine sans oublier les personnages (rend ce que le jeu verra pendant un recalcul).
        static int RemettreOrigines()
        {
            int n = 0;
            foreach (KeyValuePair<Locomotion4, Vitesses> kv in _suivis)
            {
                Locomotion4 l = kv.Key;
                if (l == null) continue;
                Vitesses v = kv.Value;
                try
                {
                    // valeur changée par le jeu depuis notre écriture : c'est la sienne qu'on garde
                    if (Mathf.Abs(l.WalkSpeedMperS - v.MarcheEcrite) <= 1e-4f) l.WalkSpeedMperS = v.Marche;
                    else v.Marche = l.WalkSpeedMperS;
                    if (Mathf.Abs(l.RunSpeedMperS - v.CourseEcrite) <= 1e-4f) l.RunSpeedMperS = v.Course;
                    else v.Course = l.RunSpeedMperS;
                    v.MarcheEcrite = v.Marche;
                    v.CourseEcrite = v.Course;
                    n++;
                }
                catch (Exception e) { Meteo.Erreur("vitesse (retour)", e); }
            }
            return n;
        }

        // Réécrit le ralentissement après un recalcul du jeu (ce qu'il a écrit devient la nouvelle base).
        static void Reappliquer()
        {
            float f = Facteur;
            if (f == 1f) { RestaurerTout(null); return; }
            foreach (KeyValuePair<Locomotion4, Vitesses> kv in _suivis)
            {
                if (kv.Key == null) continue;
                try { Ecrire(kv.Key, kv.Value, f); }
                catch (Exception e) { Meteo.Erreur("vitesse", e); }
            }
        }

        // Fin d'épisode, arrêt, changement de scène : vitesses d'origine et plus aucun suivi.
        internal static void RestaurerTout(string raison)
        {
            int n = 0;
            try { n = RemettreOrigines(); }
            catch (Exception e) { Meteo.Erreur("vitesse (retour)", e); }
            _suivis.Clear();
            _prochainBalayage = 0f;
            if (raison != null && n > 0 && Plugin.JournalDetaille.Value)
                Plugin.Log.LogInfo("[Météo] vitesse : " + n + " personnage(s) rendu(s) à leur vitesse d'origine (" + raison + ").");
        }

        internal static void Arreter()
        {
            Facteur = 1f;
            Lanternes = 0f;
            RalentiHote = 0f;
            _profondeur = 0;
            RestaurerTout("arrêt");
        }

        internal static void JournaliserVitesse()
        {
            if (RalentissementActuel() <= 0f) return;
            Plugin.Log.LogInfo(string.Format("[Météo] vitesse : facteur visé {0:0.00} ({1}) ; {2} personnage(s) ralenti(s){3}.",
                1f - Mathf.Clamp01(RalentissementActuel()) * Meteo.Cible, Meteo.Actuel, _suivis.Count,
                GardeFouAbsent ? " — DÉSACTIVÉ (patch de protection absent)" : ""));
        }

        // ------------------------------------------------------------------ patchs de protection
        // GameObjectSerializer.GetJsonGameState : la sauvegarde lit les vitesses d'origine.
        public static void SauvegardePrefix()
        {
            // couleurs du sol et des blocs d'origine pendant l'écriture (lot D) ; reprises au finaliseur
            try { MeteoSurfaces.AvantSauvegarde(); }
            catch (Exception e) { Meteo.Erreur("surfaces mouillées", e); }
            if (_profondeur++ > 0) return;
            int n = RemettreOrigines();
            if (n > 0 && _sauvegardesJournalisees < 10)
            {
                _sauvegardesJournalisees++;
                Plugin.Log.LogInfo("[Météo] sauvegarde : " + n + " vitesse(s) d'origine remise(s) pendant l'écriture.");
            }
        }

        // Occupation.OnJobChange et Profession.set_CharacterLevel : le jeu recalcule sur les vraies valeurs.
        public static void RecalculPrefix()
        {
            if (_profondeur++ > 0) return;
            RemettreOrigines();
        }

        // Finaliseur commun (appelé même si la méthode du jeu lève une exception).
        public static void ProtectionFinalizer()
        {
            if (_profondeur <= 0) { _profondeur = 0; return; }
            if (--_profondeur > 0) return;
            try { Reappliquer(); }
            catch (Exception e) { Meteo.Erreur("vitesse", e); }
            try { MeteoSurfaces.ApresSauvegarde(); }
            catch (Exception e) { Meteo.Erreur("surfaces mouillées", e); }
        }

        // ------------------------------------------------------------------ lanternes
        // ActivateAtNight.BrixSlowUpdate : sous un orage fort, la lanterne s'allume comme la nuit (mêmes règles d'alliés)
        public static void LanternePostfix(ActivateAtNight __instance)
        {
            float k = Lanternes;
            if (k <= 0f) return;
            try
            {
                Light l = __instance.Light;
                if (l == null) return;
                if (__instance.AlliesOnly)
                {
                    var p = __instance.SignificantParent;
                    if (p == null || p.faction == null || !p.faction.IsAlliedToMe) return;
                }
                float voulu = _intensiteNuit(__instance) * k;
                if (!l.enabled) { l.enabled = true; l.intensity = voulu; }
                else if (l.intensity < voulu) l.intensity = voulu;
            }
            catch { }
        }
    }
}

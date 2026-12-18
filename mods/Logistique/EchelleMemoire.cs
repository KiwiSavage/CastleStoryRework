// Mesures mémoire autour des échelles (0.1.2).
// Rapport du 18/12 : FREEZE de 1889 ms (un passage du ramasse-miettes) et tas +1,2 Go juste avant « 1 colonne(s)
// d'échelles reliée(s) » ; la seule mesure existante (« 3 s après la mise à jour des chemins ») était prise APRÈS le pic.
// Ici, sans rien corriger encore (aucune cause évidente dans le code du plugin) :
//   - la taille du tas est relevée à chaque image dans un tableau tournant (512 images, rien d'alloué) ;
//   - les étapes coûteuses sont mesurées une à une : balayage des colonnes et marquage des cases (EchelleChemin),
//     mise à jour des chemins par le jeu (TestPathfinding.RefreshLod), calcul des régions de l'IA
//     (KnowledgeDisjointRegionsFinder : préparation, racines, parcours, résultat, où LiensRegions réunit les régions) ;
//   - quand une échelle change (Echelle.Version) ou que les liens changent, une fenêtre de 20 s s'ouvre : le journal dit
//     ce qui s'est passé dans les 3 s AVANT (relu dans le tableau tournant) puis, à la fermeture, le plus gros saut d'une
//     image à l'autre avec les étapes qui ont tourné dans cette image, les passages du ramasse-miettes et le coût de
//     chaque étape. Une étape seule qui alloue 64 Mo ou plus est signalée tout de suite.
// Textes construits seulement au moment de journaliser ; au plus MaxLignes résumés ordinaires par session (au-delà,
// seulement les fenêtres remarquables).
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Engine;
using Brix.Game.AI.KnowledgeSpace;
using Brix.Pathfinding.Test;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Logistique
{
    public static class EchelleMemoire
    {
        // étapes (bits) relevées dans l'image en cours
        public const int Balayage = 1, Marquage = 2, Chemins = 4, Regions = 8, ChangementEchelle = 16, Ramasse = 32, Construction = 64;
        const long Mo = 1024L * 1024L;
        const float DureeFenetre = 20f, DureeAvant = 3f;
        const int MaxLignes = 40;

        const int Taille = 512;
        static readonly long[] _tas = new long[Taille];
        static readonly float[] _t = new float[Taille];
        static readonly int[] _etapes = new int[Taille];
        static int _i = -1, _remplis, _gcPrec = -1, _versionVue = int.MinValue;
        static int _etapesImage;

        // fenêtre en cours
        static float _debut, _fin = -1f;
        static string _raison;
        static int _changements, _gc, _lignes;
        static long _tasDebut, _tasMax, _sautMax, _chuteMax;
        static float _tasMaxAt, _sautAt, _chuteAt;
        static int _sautEtapes;
        // étapes (cumul depuis l'ouverture de la fenêtre)
        static int _nChemins, _nRegions, _casesMax;
        static long _memChemins, _memRegions, _maxChemins, _maxRegions, _memBalayage, _memMarquage;
        static int _dernierAvert = int.MinValue;

        internal static void Init(Harmony h)
        {
            try
            {
                MethodInfo m = AccessTools.Method(typeof(TestPathfinding), "RefreshLod");
                if (m == null) Plugin.Log.LogWarning("[Échelle] mesure mémoire : TestPathfinding.RefreshLod introuvable.");
                else
                {
                    h.Patch(m, prefix: new HarmonyMethod(typeof(EchelleMemoire).GetMethod("AvantChemins")),
                        postfix: new HarmonyMethod(typeof(EchelleMemoire).GetMethod("ApresChemins")));
                    Plugin.Log.LogInfo("Patch OK : TestPathfinding.RefreshLod (mesure mémoire de la mise à jour des chemins)");
                }
            }
            catch (Exception e) { Plugin.Log.LogError("Patch mesure TestPathfinding.RefreshLod : " + e.Message); }
            string[] etapes = { "PrepareVolumesStep", "AddRootsStep", "MapStep", "ResultStep" };
            for (int k = 0; k < etapes.Length; k++)
            {
                try
                {
                    MethodInfo m = AccessTools.Method(typeof(KnowledgeDisjointRegionsFinder), etapes[k]);
                    if (m == null) { Plugin.Log.LogWarning("[Échelle] mesure mémoire : KnowledgeDisjointRegionsFinder." + etapes[k] + " introuvable."); continue; }
                    h.Patch(m, prefix: new HarmonyMethod(typeof(EchelleMemoire).GetMethod("AvantRegions")),
                        postfix: new HarmonyMethod(typeof(EchelleMemoire).GetMethod("ApresRegions")));
                    Plugin.Log.LogInfo("Patch OK : KnowledgeDisjointRegionsFinder." + etapes[k] + " (mesure mémoire des régions de l'IA)");
                }
                catch (Exception e) { Plugin.Log.LogError("Patch mesure KnowledgeDisjointRegionsFinder." + etapes[k] + " : " + e.Message); }
            }
            // 0.1.2 (partie du 18/12) : à chaque échelle terminée, freeze de 1,5 à 2 s et tas +0,6 à 1,5 Go, alors que toutes
            // les étapes ci-dessus restent à +0 Mo. Le plan qui devient objet (Blueprint.MorphToObject) est mesuré à son tour.
            try
            {
                MethodInfo m = AccessTools.Method(typeof(Brix.Game.Components.Blueprint), "MorphToObject");
                if (m == null) Plugin.Log.LogWarning("[Échelle] mesure mémoire : Blueprint.MorphToObject introuvable.");
                else
                {
                    h.Patch(m, prefix: new HarmonyMethod(typeof(EchelleMemoire).GetMethod("AvantConstruction")),
                        postfix: new HarmonyMethod(typeof(EchelleMemoire).GetMethod("ApresConstruction")));
                    Plugin.Log.LogInfo("Patch OK : Blueprint.MorphToObject (mesure mémoire des constructions terminées)");
                }
            }
            catch (Exception e) { Plugin.Log.LogError("Patch mesure Blueprint.MorphToObject : " + e.Message); }
        }

        // ---------------------------------------------------------------- construction terminée (plan → objet)
        static readonly System.Diagnostics.Stopwatch _chronoConstr = new System.Diagnostics.Stopwatch();
        static int _gcConstr, _lignesConstr;
        const int MaxLignesConstr = 30;

        public static void AvantConstruction(out long __state)
        {
            __state = GC.GetTotalMemory(false);
            _gcConstr = GC.CollectionCount(0);
            _chronoConstr.Reset(); _chronoConstr.Start();
        }

        public static void ApresConstruction(Brix.Game.Components.Blueprint __instance, long __state)
        {
            _chronoConstr.Stop();
            _etapesImage |= Construction;
            long d = GC.GetTotalMemory(false) - __state;
            int gc = GC.CollectionCount(0) - _gcConstr;
            long ms = _chronoConstr.ElapsedMilliseconds;
            bool remarquable = d >= 64 * Mo || ms >= 200;
            if (_lignesConstr >= MaxLignesConstr && !remarquable) return;
            _lignesConstr++;
            string nom = "?";
            try { if (__instance != null) nom = __instance.name + (__instance.IsAnti ? " (démolition)" : ""); } catch { }
            string ligne = "[Échelle] mesure mémoire : construction terminée « " + nom + " » : " + (d >= 0 ? "+" : "") + (d / Mo) + " Mo en "
                + ms + " ms" + (gc > 0 ? ", " + gc + " passage(s) du ramasse-miettes pendant" : "") + " (tas " + (GC.GetTotalMemory(false) / Mo) + " Mo).";
            if (remarquable) Plugin.Log.LogWarning(ligne); else Plugin.Log.LogInfo(ligne);
        }

        // ---------------------------------------------------------------- étapes mesurées
        public static void AvantChemins(out long __state) { __state = GC.GetTotalMemory(false); }

        public static void ApresChemins(long __state, HashSet<XYZ> __0)
        {
            long d = GC.GetTotalMemory(false) - __state;   // négatif : le ramasse-miettes est passé pendant l'étape
            _etapesImage |= Chemins;
            _nChemins++;
            if (d <= 0) return;
            _memChemins += d;
            int cases = __0 == null ? 0 : __0.Count;
            if (d > _maxChemins) { _maxChemins = d; _casesMax = cases; }
            if (d >= 64 * Mo) Alerte("mise à jour des chemins par le jeu (RefreshLod, " + cases + " case(s) à refaire)", d);
        }

        public static void AvantRegions(out long __state) { __state = GC.GetTotalMemory(false); }

        public static void ApresRegions(long __state)
        {
            long d = GC.GetTotalMemory(false) - __state;
            _etapesImage |= Regions;
            _nRegions++;
            if (d <= 0) return;
            _memRegions += d;
            if (d > _maxRegions) _maxRegions = d;
            if (d >= 64 * Mo) Alerte("calcul des régions de l'IA (KnowledgeDisjointRegionsFinder)", d);
        }

        /// <summary>Coût du balayage des colonnes et du marquage des cases (appelé par EchelleChemin.Scan).</summary>
        internal static void NoterBalayage(long balayage, long marquage)
        {
            _etapesImage |= Balayage | (marquage != 0 ? Marquage : 0);
            if (balayage > 0) _memBalayage += balayage;
            if (marquage > 0) _memMarquage += marquage;
        }

        static void Alerte(string etape, long d)
        {
            int t = Environment.TickCount;
            if (_dernierAvert != int.MinValue && unchecked(t - _dernierAvert) < 60000) return;
            _dernierAvert = t;
            Plugin.Log.LogWarning("[Échelle] mesure mémoire : " + etape + " +" + (d / Mo) + " Mo en une fois (tas " + (GC.GetTotalMemory(false) / Mo) + " Mo).");
        }

        // ---------------------------------------------------------------- relevé par image (EchelleChemin.Update)
        internal static void Tick()
        {
            float now = Time.realtimeSinceStartup;
            long m = GC.GetTotalMemory(false);
            int gc = GC.CollectionCount(0);
            int prec = _i;
            _i = (_i + 1) % Taille;
            if (_remplis < Taille) _remplis++;
            bool ramasse = _gcPrec >= 0 && gc != _gcPrec;
            int version = Echelle.Version;
            bool change = _versionVue != int.MinValue && version != _versionVue;
            _tas[_i] = m; _t[_i] = now;
            _etapes[_i] = _etapesImage | (ramasse ? Ramasse : 0) | (change ? ChangementEchelle : 0);
            _etapesImage = 0;
            _gcPrec = gc;
            bool premiere = _versionVue == int.MinValue;
            _versionVue = version;
            if (change) Ouvrir("changement d'échelle n° " + version, now, m);
            else if (premiere) return;
            if (_fin < 0f || prec < 0) return;
            long d = m - _tas[prec];
            if (ramasse)
            {
                _gc++;
                if (-d > _chuteMax) { _chuteMax = -d; _chuteAt = now - _debut; }
            }
            else if (d > _sautMax) { _sautMax = d; _sautAt = now - _debut; _sautEtapes = _etapes[_i]; }
            if (m > _tasMax) { _tasMax = m; _tasMaxAt = now - _debut; }
            if (now >= _fin) Fermer(m);
        }

        /// <summary>Ouvre (ou prolonge) la fenêtre de mesure. Appelé au changement d'échelle et au changement des liens.</summary>
        internal static void Ouvrir(string raison)
        {
            if (_i < 0) return;
            Ouvrir(raison, Time.realtimeSinceStartup, GC.GetTotalMemory(false));
        }

        static void Ouvrir(string raison, float now, long m)
        {
            if (_fin >= 0f)
            {
                _changements++;
                if (now + DureeFenetre - _debut <= 60f) _fin = now + DureeFenetre;   // prolongée, 60 s au plus
                return;
            }
            _debut = now; _fin = now + DureeFenetre; _raison = raison; _changements = 1;
            _gc = 0; _tasDebut = m; _tasMax = m; _tasMaxAt = 0f; _sautMax = 0; _sautAt = 0f; _sautEtapes = 0; _chuteMax = 0; _chuteAt = 0f;
            _nChemins = 0; _nRegions = 0; _casesMax = 0; _memChemins = 0; _memRegions = 0; _maxChemins = 0; _maxRegions = 0;
            _memBalayage = 0; _memMarquage = 0;
            // les 3 s précédentes, relues dans le tableau tournant
            long avantSaut = 0; float avantAt = 0f; int avantEtapes = 0, avantGc = 0; long avantChute = 0;
            int j = _i;
            for (int n = 1; n < _remplis; n++)
            {
                int p = (j - 1 + Taille) % Taille;
                if (now - _t[p] > DureeAvant) break;
                long d = _tas[j] - _tas[p];
                if ((_etapes[j] & Ramasse) != 0) { avantGc++; if (-d > avantChute) avantChute = -d; }
                else if (d > avantSaut) { avantSaut = d; avantAt = _t[j] - now; avantEtapes = _etapes[j]; }
                j = p;
            }
            bool remarquable = avantSaut >= 64 * Mo || avantChute >= 256 * Mo;
            if (_lignes >= MaxLignes && !remarquable) return;
            _lignes++;
            Plugin.Log.LogInfo("[Échelle] mesure mémoire : " + raison + ", tas " + (m / Mo) + " Mo (" + GC.CollectionCount(0)
                + " passage(s) du ramasse-miettes depuis le lancement). 3 s avant : plus gros saut d'une image +" + (avantSaut / Mo) + " Mo"
                + (avantSaut > 0 ? " à " + avantAt.ToString("F1") + " s (" + Etapes(avantEtapes) + ")" : "")
                + ", " + avantGc + " passage(s) du ramasse-miettes" + (avantGc > 0 ? " (tas -" + (avantChute / Mo) + " Mo)" : "") + ".");
        }

        static void Fermer(long m)
        {
            _fin = -1f;
            bool remarquable = _sautMax >= 64 * Mo || _chuteMax >= 256 * Mo || _maxChemins >= 64 * Mo || _maxRegions >= 64 * Mo;
            if (_lignes >= MaxLignes && !remarquable) return;
            _lignes++;
            float duree = Time.realtimeSinceStartup - _debut;
            Plugin.Log.LogInfo("[Échelle] mesure mémoire : " + duree.ToString("F0") + " s après « " + _raison + " »"
                + (_changements > 1 ? " (" + _changements + " changements)" : "") + " : tas de " + (_tasDebut / Mo) + " à " + (m / Mo)
                + " Mo (au plus " + (_tasMax / Mo) + " Mo à +" + _tasMaxAt.ToString("F1") + " s) ; plus gros saut d'une image +" + (_sautMax / Mo)
                + " Mo à +" + _sautAt.ToString("F1") + " s (" + Etapes(_sautEtapes) + ") ; " + _gc + " passage(s) du ramasse-miettes"
                + (_gc > 0 ? " (plus grosse chute -" + (_chuteMax / Mo) + " Mo à +" + _chuteAt.ToString("F1") + " s)" : "")
                + " ; mise à jour des chemins : " + _nChemins + " fois, +" + (_memChemins / Mo) + " Mo (plus gros +" + (_maxChemins / Mo) + " Mo, "
                + _casesMax + " case(s)) ; régions de l'IA : " + _nRegions + " étape(s), +" + (_memRegions / Mo) + " Mo (plus grosse +" + (_maxRegions / Mo)
                + " Mo) ; balayage des colonnes +" + (_memBalayage / Mo) + " Mo, marquage des cases +" + (_memMarquage / Mo) + " Mo.");
        }

        static string Etapes(int f)
        {
            if (f == 0) return "aucune étape mesurée dans cette image : le jeu lui-même (construction, objets)";
            var sb = new System.Text.StringBuilder();
            if ((f & Construction) != 0) sb.Append("construction terminée, ");
            if ((f & ChangementEchelle) != 0) sb.Append("changement d'échelle, ");
            if ((f & Balayage) != 0) sb.Append("balayage des colonnes, ");
            if ((f & Marquage) != 0) sb.Append("marquage des cases, ");
            if ((f & Chemins) != 0) sb.Append("mise à jour des chemins, ");
            if ((f & Regions) != 0) sb.Append("régions de l'IA, ");
            if ((f & Ramasse) != 0) sb.Append("ramasse-miettes, ");
            sb.Length -= 2;
            return "étapes de l'image : " + sb;
        }
    }
}

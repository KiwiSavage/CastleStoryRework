// Surfaces mouillées (lot D de docs/design/meteo-suite.md, § 3.1, critères 20 à 25).
// Diagnostic du lot A (journal du 18/12) : cas B. Les matériaux du terrain et des blocs (« Castle Story/Terrain/Terrain 2
// MultiTrans ») ont _Color mais aucune brillance : le sol et les blocs foncent seulement, de 15 % × humidité × force.
//  - Liste fermée : les copies « (Lod n) » que le jeu crée lui-même au chargement (LodSorter.CreateProfileMaterial), posées
//    sur les enfants « Lod n » de TestWorldConfig3.renderTarget et recopiées sur chaque morceau du monde (Display). Terrain
//    et blocs posés sont des voxels du même monde : un bloc posé sous la pluie est mouillé comme les autres.
//    Jamais le matériau du biome (Biome.BiomeMat, ressource qui survit au niveau), jamais la nature (arbres, rochers,
//    plantes, couche 17), jamais les plans transparents des constructions (autres matériaux, absents de la liste).
//    Repli si TestWorldConfig3 est introuvable : matériaux des MegaVoxelGeo dont le nom contient « (Lod », relus au plus
//    toutes les 10 s tant que la liste est vide.
//  - Couleur d'origine retenue au premier passage ; si quelqu'un d'autre a écrit entre-temps, sa valeur devient l'origine
//    (même principe que MeteoCiel). Écriture au plus 2 fois par seconde, et seulement si l'humidité a bougé de 0,02.
//  - Remise exacte des couleurs d'origine : sol sec, réglage coupé, arrêt de la météo, changement de scène, plugin
//    détruit, et pendant la sauvegarde (GameObjectSerializer.GetJsonGameState, via MeteoEffets).
// Purement local : rien sur le réseau (l'humidité vient déjà de l'hôte, message n° 9432), rien de sauvegardé.
// Aucune allocation par image : tableaux fixes, recherche des matériaux seulement au démarrage et toutes les 30 s.
using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    internal static class MeteoSurfaces
    {
        const int Max = 16;
        const float Assombrissement = 0.15f;      // fiche : −15 % × humidité × force
        const float PasEcriture = 0.5f;           // 2 écritures par seconde au plus
        const float EcartHumidite = 0.02f;
        const float RechercheVide = 10f, RecherchePleine = 30f;

        static readonly int IdCouleur = Shader.PropertyToID("_Color");

        static readonly Material[] _mats = new Material[Max];
        static readonly Color[] _base = new Color[Max];
        static readonly Color[] _ecrit = new Color[Max];
        static readonly bool[] _pilote = new bool[Max];
        static int _nb;
        static int _nbDit = -1;

        static float _prochaineEcriture, _prochaineRecherche;
        static float _facteurEcrit = 1f;          // dernier facteur écrit (1 = couleurs d'origine)
        static bool _reprendre;                    // après une sauvegarde : réécrire dès le prochain passage
        static bool _rechercheRatee;
        static int _sauvegardesDites;

        // TestWorldConfig3 (classe interne du jeu) : lue par réflexion une seule fois
        static Type _typeMonde;
        static FieldInfo _champCible;
        static bool _typeCherche;

        static float Force { get { return Mathf.Clamp(Plugin.ForceSurfacesMouillees.Value, 0f, 1.5f); } }

        /// <summary>Facteur visé : 1 − 0,15 × humidité × force (1 = sec, réglage coupé ou météo coupée).</summary>
        static float FacteurVise()
        {
            // météo coupée (MeteoActive) : sol d'origine, chez l'hôte comme chez l'invité, même si l'humidité reçue reste haute
            if (!Meteo.EnJeu || !Plugin.SurfacesMouillees.Value || !Plugin.MeteoActive.Value) return 1f;
            float h = Mathf.Clamp01(MeteoSocle.Humidite);
            return 1f - Assombrissement * h * Force;
        }

        // ------------------------------------------------------------------ démarrage, Tick
        internal static void Demarrer()
        {
            // couleurs d'origine rendues avant d'oublier la liste (un matériau encore vivant ne doit pas rester foncé)
            Arreter();
            _prochaineRecherche = 0f;
            _prochaineEcriture = 0f;
        }

        internal static void Tick()
        {
            float reel = Time.realtimeSinceStartup;
            if (reel < _prochaineEcriture) return;
            _prochaineEcriture = reel + PasEcriture;
            try
            {
                float f = FacteurVise();
                if (f >= 0.9995f)
                {
                    // sol sec ou réglage coupé : couleurs d'origine, puis plus rien à faire
                    if (_facteurEcrit < 1f || _reprendre) Rendre(true);
                    _reprendre = false;
                    return;
                }
                if (reel >= _prochaineRecherche)
                {
                    _prochaineRecherche = reel + (_nb == 0 ? RechercheVide : RecherchePleine);
                    Rechercher();
                }
                if (_nb == 0) return;
                // l'humidité varie de 0,02 au moins (soit 0,003 sur le facteur à force 1)
                float seuil = Assombrissement * EcartHumidite * Mathf.Max(Force, 0.01f);
                if (!_reprendre && Mathf.Abs(f - _facteurEcrit) < seuil) return;
                _reprendre = false;
                Ecrire(f);
            }
            catch (Exception e) { Meteo.Erreur("surfaces mouillées", e); }
        }

        // ------------------------------------------------------------------ liste fermée
        static void Rechercher()
        {
            int avant = _nb;
            try
            {
                if (!_typeCherche)
                {
                    _typeCherche = true;
                    _typeMonde = AccessTools.TypeByName("Brix.Engine.FlatWorld.Layers.TestWorldConfig3");
                    _champCible = _typeMonde != null ? AccessTools.Field(_typeMonde, "renderTarget") : null;
                }
                bool trouve = false;
                if (_typeMonde != null && _champCible != null)
                {
                    UnityEngine.Object monde = UnityEngine.Object.FindObjectOfType(_typeMonde);
                    Transform cible = monde != null ? _champCible.GetValue(monde) as Transform : null;
                    if (cible != null)
                    {
                        trouve = true;
                        for (int i = 0; i < cible.childCount; i++)
                        {
                            Transform enfant = cible.GetChild(i);
                            if (!enfant.name.StartsWith("Lod ", StringComparison.Ordinal)) continue;
                            MeshRenderer r = enfant.GetComponent<MeshRenderer>();
                            Material m = r != null ? r.sharedMaterial : null;
                            // seulement les copies « (Lod n) » du jeu, jamais un matériau partagé posé là par erreur
                            if (m != null && m.name.IndexOf("(Lod", StringComparison.Ordinal) >= 0) Ajouter(m);
                        }
                    }
                }
                if (!trouve && _nb == 0)
                {
                    // repli : copies « (Lod n) » portées par les morceaux du monde
                    MegaVoxelGeo[] geos = UnityEngine.Object.FindObjectsOfType<MegaVoxelGeo>();
                    for (int i = 0; i < geos.Length && _nb < Max; i++)
                    {
                        MeshRenderer r = geos[i] != null ? geos[i].meshRenderer : null;
                        Material m = r != null ? r.sharedMaterial : null;
                        if (m != null && m.name.IndexOf("(Lod", StringComparison.Ordinal) >= 0) Ajouter(m);
                    }
                }
            }
            catch (Exception e)
            {
                if (!_rechercheRatee)
                {
                    _rechercheRatee = true;
                    Plugin.Log.LogWarning("[Météo] surfaces mouillées : recherche des matériaux impossible (" + e.GetType().Name +
                        " : " + e.Message + ").");
                }
            }
            // un matériau détruit (niveau rechargé sans changement de scène) est retiré de la liste
            for (int i = _nb - 1; i >= 0; i--)
                if (_mats[i] == null) Retirer(i);
            if (_nb != _nbDit && (_nb > 0 || avant > 0 || _nbDit < 0))
            {
                _nbDit = _nb;
                Plugin.Log.LogInfo("[Météo] surfaces mouillées : " + _nb + " matériaux suivis, cas B (assombrissement seul, " +
                    "pas de brillance sur ces shaders).");
            }
        }

        static void Ajouter(Material m)
        {
            if (m == null || _nb >= Max || !m.HasProperty(IdCouleur)) return;
            for (int i = 0; i < _nb; i++) if (ReferenceEquals(_mats[i], m)) return;
            _mats[_nb] = m;
            _pilote[_nb] = false;
            _nb++;
            // ajouté pendant la pluie : assombri au prochain passage, sans attendre que l'humidité bouge
            if (_facteurEcrit < 1f) _reprendre = true;
        }

        static void Retirer(int i)
        {
            _nb--;
            _mats[i] = _mats[_nb]; _base[i] = _base[_nb]; _ecrit[i] = _ecrit[_nb]; _pilote[i] = _pilote[_nb];
            _mats[_nb] = null; _pilote[_nb] = false;
        }

        // ------------------------------------------------------------------ écriture, remise
        static void Ecrire(float f)
        {
            for (int i = 0; i < _nb; i++)
            {
                Material m = _mats[i];
                if (m == null) continue;
                Color c = m.GetColor(IdCouleur);
                // première fois, ou couleur changée par quelqu'un d'autre : elle devient l'origine
                if (!_pilote[i] || c != _ecrit[i]) _base[i] = c;
                Color b = _base[i];
                Color n = new Color(b.r * f, b.g * f, b.b * f, b.a);
                m.SetColor(IdCouleur, n);
                _ecrit[i] = n;
                _pilote[i] = true;
            }
            _facteurEcrit = f;
        }

        /// <summary>Remet les couleurs d'origine (seulement là où notre valeur est encore en place).</summary>
        static int Rendre(bool journal)
        {
            int n = 0;
            for (int i = 0; i < _nb; i++)
            {
                if (!_pilote[i]) continue;
                _pilote[i] = false;
                Material m = _mats[i];
                if (m == null) continue;
                try
                {
                    if (m.GetColor(IdCouleur) == _ecrit[i]) { m.SetColor(IdCouleur, _base[i]); n++; }
                }
                catch (Exception e) { Meteo.Erreur("surfaces mouillées (remise)", e); }
            }
            _facteurEcrit = 1f;
            if (journal && n > 0) Plugin.Log.LogInfo("[Météo] surfaces : valeurs d'origine remises (" + n + ").");
            return n;
        }

        // ------------------------------------------------------------------ sauvegarde (MeteoEffets)
        /// <summary>Début de GetJsonGameState : couleurs d'origine pendant l'écriture.</summary>
        internal static void AvantSauvegarde()
        {
            if (_facteurEcrit >= 1f) return;
            int n = Rendre(false);
            _reprendre = true;
            if (n > 0 && _sauvegardesDites < 10)
            {
                _sauvegardesDites++;
                Plugin.Log.LogInfo("[Météo] surfaces : valeurs d'origine remises (" + n + ") pendant la sauvegarde.");
            }
        }

        /// <summary>Fin de la sauvegarde : le sol refonce au passage suivant (une demi-seconde au plus).</summary>
        internal static void ApresSauvegarde()
        {
            if (_reprendre) _prochaineEcriture = 0f;
        }

        // ------------------------------------------------------------------ arrêt
        /// <summary>Arrêt de la météo, plugin détruit ou changement de scène : couleurs d'origine, liste oubliée.</summary>
        internal static void Arreter()
        {
            try { Rendre(true); }
            catch (Exception e) { Meteo.Erreur("surfaces mouillées", e); }
            Oublier();
        }

        static void Oublier()
        {
            for (int i = 0; i < Max; i++) { _mats[i] = null; _pilote[i] = false; }
            _nb = 0;
            _nbDit = -1;
            _facteurEcrit = 1f;
            _reprendre = false;
            _rechercheRatee = false;
        }
    }
}

// Brume basse (fiche docs/design/meteo-brume.md) : couche d'ambiance à part, qui n'est pas un phénomène de la machine
// à états. Niveau propre (0 à 1) = max(brume du matin, brume d'après la pluie, 0,8 × brouillard global) × (1 − pluie,
// orage ou neige en cours) ; forçage F1 = 1. L'hôte décide du niveau (tirages, forçage) et le diffuse dans le message
// n° 9432 (champs ajoutés à la fin) ; chaque joueur pose ses nappes autour de sa caméra avec ses réglages locaux.
// Rendu : deux systèmes de particules à nous (« CsrMeteoBrumeNappes » à plat, « CsrMeteoBrumeSol » face caméra),
// posés d'après une grille de 9 × 9 rayons sur le terrain seul (sans la couche 10 des blocs), écartés du point visé,
// de la caméra et du segment entre les deux. Ne touche ni la lumière, ni BrumeDistance, ni RenderSettings.fog.
// Brouillard de guerre (décision du 18/12) : en mode restreint (MeteoVision), mer de brume uniforme sur toute la
// grille (rien ne suit le relief), pas de bancs, filets seulement à moins de 60 blocs du point visé et dans un cercle
// de vision.
// Vent (lot A de docs/design/meteo-suite.md) : quand le réglage Vent est actif, la dérive suit le vent commun de
// MeteoSocle (direction diffusée par l'hôte, vitesse selon sa force) ; Vent coupé : une direction tirée par brume.

// Aucune allocation par image : grille et tableaux fixes, EmitParams et tableau de particules réutilisés ; rien du tout
// tant que le niveau vaut 0 (aucun objet créé, aucun rayon).
using System;
using Brix.Engine.Environment;
using Brix.External.Factories;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    internal static class MeteoBrume
    {
        // ------------------------------------------------------------------ constantes de la fiche
        const int Cote = 9, Cases = Cote * Cote;
        const float TailleCase = 20f;
        const int RayonsParPilotage = 16;
        const int PlafondNappes = 90, PlafondSol = 50;
        const float VitesseNiveau = 0.2f;          // montée en 5 s (forçage), descente en 5 s au plus
        const byte Vide = 0, Creux = 1, Sol = 2;
        enum EtatBrume { Aucune, Montee, Plateau, Dissipation }

        // ------------------------------------------------------------------ niveau (hôte et invité)
        internal static float Niveau;
        static float _brut;                         // niveau visé (hôte) ou reçu (invité)
        static float _vitesseRecue = VitesseNiveau;
        static short _ventDeg;
        static Vector3 _vent;                       // dérive commune, en blocs par seconde
        static readonly System.Random _rnd = new System.Random();

        // sources de l'hôte
        static float _heurePrec = -1f;
        static bool _matinActif, _matinFige;
        static float _matinCible, _matinDebut;
        static bool _apresActif;
        static float _apresCible, _apresDebut, _apresPlateau;
        static bool _solHumide, _tirageApresFait, _orageVu;
        static float _maxAverse;

        // phases (journal, envois)
        static EtatBrume _etat = EtatBrume.Aucune;
        static float _niveauEchantillon, _prochainEchantillon, _dernierEnvoiNiveau, _prochainEnvoiPossible;
        static float _debutBrume;
        static int _maxNappes, _maxFilets;

        // invité
        static bool _presente, _recue, _sansBrumeJournalise;

        // ------------------------------------------------------------------ rendu
        static bool _coupee;                        // shader additif ou absent : brume basse coupée
        static ParticleSystem _nappes, _sol;
        static Material _mat;
        static string _texNom = "?", _texSource = "?";
        static bool _texChoisie;
        static ParticleSystem.EmitParams _ep;
        static ParticleSystem.Particle[] _buf;
        static Color _couleur = Color.white;

        // grille : sonde en cours (S) puis grille classée
        static readonly float[] _hautS = new float[Cases], _haut = new float[Cases];
        static readonly bool[] _toucheS = new bool[Cases];
        static readonly byte[] _type = new byte[Cases];
        static Vector3 _centreS, _centre;
        static float _hS, _h;
        static int _sonde = -1;                     // prochaine case à sonder, -1 = pas de sonde en cours
        static bool _grillePrete;
        static float _prochaineSonde;
        static int _nbVide, _nbCreux, _nbSol;

        // rayons et journal détaillé
        static int _rayonsSeconde, _rayonsDerniereSeconde;
        static float _debutSecondeRayons, _prochainJournal;

        static int MasqueTerrain { get { return MeteoGouttes.Masque & ~(1 << 10); } }

        // ------------------------------------------------------------------ chargement d'un niveau
        internal static void Diagnostic(string shader)
        {
            _coupee = shader == "Particles/Additive" || shader == "aucun";
            if (_coupee)
            {
                Plugin.Log.LogInfo("[Météo] brume basse : coupée (shader additif seulement), brouillard global inchangé.");
                return;
            }
            // texture empruntée (nuages, fumée, poussière) détruite d'une partie à l'autre : on la choisit de nouveau
            if (_texture == null || (_mat != null && _mat.mainTexture == null)) _texChoisie = false;
            if (!_texChoisie) ChoisirTexture();
            bool basse = MeteoRendu.QualiteBasse;
            float q = basse ? 0.5f : 1f;
            Plugin.Log.LogInfo(string.Format(
                "[Météo] brume basse : texture « {0} » ({1}), shader {2}, plafond {3} + {4} (qualité {5}), masque du terrain {6}, réglage {7}.",
                _texNom, _texSource, shader, Mathf.RoundToInt(PlafondNappes * q), Mathf.RoundToInt(PlafondSol * q),
                basse ? "basse" : "haute", NomsMasque(MasqueTerrain), Plugin.BrumeBasse.Value ? "actif" : "coupé"));
        }

        static string NomsMasque(int m)
        {
            string s = "";
            for (int c = 0; c < 32; c++)
                if ((m & (1 << c)) != 0) s += (s.Length > 0 ? ", " : "") + c;
            return s;
        }

        // Texture : nuages du jeu, puis fumée PillarOfSmoke, puis poussière Dust, sinon tache de bruit générée.
        static void ChoisirTexture()
        {
            _texChoisie = true;
            Texture t = null;
            try
            {
                Type tc = AccessTools.TypeByName("Brix.Game.Components.Skybox.Clouds");
                UnityEngine.Object nuages = tc != null ? UnityEngine.Object.FindObjectOfType(tc) : null;
                Component c = nuages as Component;
                if (c != null)
                {
                    Renderer r = c.GetComponentInChildren<Renderer>(true);
                    if (r != null && r.sharedMaterial != null) t = r.sharedMaterial.mainTexture;
                }
                if (Acceptable(t)) { Retenir(t, "nuages du jeu"); return; }
            }
            catch (Exception e) { Meteo.Erreur("texture des nuages", e); }
            if (Essayer(EffetsParticules.PillarOfSmoke, "fumée PillarOfSmoke")) return;
            if (Essayer(EffetsParticules.Dust, "poussière Dust")) return;
            Retenir(Generer(), "générée");
        }

        static bool Essayer(Factory.AssetKey cle, string source)
        {
            try
            {
                if (cle == null || !Factory.Exist(cle)) return false;
                GameObject modele = Factory.Peek(cle);
                if (modele == null) return false;
                ParticleSystemRenderer[] rs = modele.GetComponentsInChildren<ParticleSystemRenderer>(true);
                for (int n = 0; n < rs.Length; n++)
                {
                    Material m = rs[n] != null ? rs[n].sharedMaterial : null;
                    Texture t = m != null ? m.mainTexture : null;
                    if (Acceptable(t)) { Retenir(t, source); return true; }
                }
            }
            catch (Exception e) { Meteo.Erreur("texture " + source, e); }
            return false;
        }

        // Bords doux (alpha moyen du bord < 0,1) et pas vide (alpha moyen > 0,05), mesurés sur une copie 64 × 64.
        static bool Acceptable(Texture t)
        {
            if (t == null) return false;
            RenderTexture rt = null, avant = RenderTexture.active;
            Texture2D copie = null;
            try
            {
                rt = RenderTexture.GetTemporary(64, 64, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(t, rt);
                RenderTexture.active = rt;
                copie = new Texture2D(64, 64, TextureFormat.ARGB32, false);
                copie.ReadPixels(new Rect(0, 0, 64, 64), 0, 0);
                Color[] px = copie.GetPixels();
                float bord = 0f, tout = 0f; int nb = 0;
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float a = px[y * 64 + x].a;
                        tout += a;
                        if (x == 0 || y == 0 || x == 63 || y == 63) { bord += a; nb++; }
                    }
                return bord / nb < 0.1f && tout / 4096f > 0.05f;
            }
            catch { return true; }   // texture illisible : prise telle quelle
            finally
            {
                RenderTexture.active = avant;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                if (copie != null) UnityEngine.Object.Destroy(copie);
            }
        }

        static void Retenir(Texture t, string source)
        {
            _texNom = t != null ? t.name : "?";
            _texSource = source;
            if (_mat != null) _mat.mainTexture = t;
            _texture = t;
        }
        static Texture _texture;

        static Texture Generer()
        {
            var tex = new Texture2D(64, 64, TextureFormat.ARGB32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.name = "CsrMeteoBrume";
            float ox = UnityEngine.Random.Range(0f, 100f), oy = UnityEngine.Random.Range(0f, 100f);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float dx = (x - 31.5f) / 31.5f, dy = (y - 31.5f) / 31.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float bord = Mathf.Clamp01(1f - r);
                    bord = bord * bord * (3f - 2f * bord);   // bords très doux
                    float bruit = Mathf.PerlinNoise(ox + x * 0.08f, oy + y * 0.08f) * 0.6f
                                + Mathf.PerlinNoise(ox + x * 0.2f, oy + y * 0.2f) * 0.4f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(bord * (0.35f + 0.9f * bruit))));
                }
            tex.Apply();
            tex.hideFlags = HideFlags.DontSave;
            return tex;
        }

        // ------------------------------------------------------------------ démarrage, arrêt
        /// <summary>Niveau prêt : partie lancée entre 3 h et HeureFinBrume = tirage du matin tout de suite (pas de délai initial).</summary>
        internal static void Demarrer()
        {
            Reinitialiser();
            _heurePrec = Meteo.Heure;
            if (Meteo.EstInvite) return;
            float h = Meteo.Heure;
            if (Permise && !Meteo.NuitPermanente && h >= 3f && h < Plugin.HeureFinBrume.Value) TirerMatin();
            if (Plugin.ForcerBrume.Value) ForcageChange();
        }

        /// <summary>Arrêt de la météo (niveau déchargé, éditeur) : nappes effacées, sources oubliées.</summary>
        internal static void Arreter()
        {
            Bilan();
            Reinitialiser();
            Couper();
        }

        /// <summary>Changement de scène : objets de la grille oubliés, systèmes vidés (rien du jeu n'est écrit).</summary>
        internal static void Lacher()
        {
            Arreter();
        }

        static void Reinitialiser()
        {
            Niveau = 0f; _brut = 0f; _vitesseRecue = VitesseNiveau;
            _heurePrec = -1f;
            _matinActif = _matinFige = _apresActif = false;
            _solHumide = _tirageApresFait = _orageVu = false;
            _maxAverse = 0f;
            _etat = EtatBrume.Aucune;
            _niveauEchantillon = 0f; _dernierEnvoiNiveau = 0f;
            _presente = _recue = _sansBrumeJournalise = false;
            _sonde = -1; _grillePrete = false; _prochaineSonde = 0f;
            _maxNappes = _maxFilets = 0;
        }

        static bool Permise { get { return Plugin.BrumeBasse.Value && Meteo.MeteoPermise; } }

        // ------------------------------------------------------------------ forçage (F1)
        internal static void ForcageChange()
        {
            if (!Meteo.EnJeu) return;
            if (Meteo.EstInvite) { MeteoBandeau.HoteSeulement(); return; }
            if (Plugin.ForcerBrume.Value)
            {
                Plugin.Log.LogInfo("[Météo] brume forcée (F1).");
                MeteoBandeau.BrumeForcee();
            }
            else Plugin.Log.LogInfo("[Météo] brume : forçage levé (F1), retour à la brume automatique.");
        }

        // ------------------------------------------------------------------ boucle (Update, après la météo)
        internal static void Tick()
        {
            if (!Meteo.EnJeu) return;
            float dt = Time.deltaTime;
            if (dt <= 0f || Time.timeScale <= 0f) return;   // pause : niveau et tirages figés
            try
            {
                if (Meteo.EstInvite) AvancerInvite(dt);
                else AvancerHote(dt);
                SuivrePhase();
                SuivreVentCommun();
            }
            catch (Exception e) { Meteo.Erreur("brume", e); }
        }

        static void AvancerHote(float dt)
        {
            float h = Meteo.Heure, t = Time.time;
            Phenomene p = Meteo.Actuel;
            float i = Meteo.Intensite;
            bool precipitation = p == Phenomene.Pluie || p == Phenomene.Orage || p == Phenomene.Neige;
            bool permise = Permise;

            // sol humide : il a plu ou neigé depuis 18 h la veille
            if (precipitation && i > 0.3f && (h >= 18f || h < 3f)) _solHumide = true;

            // tirage du matin, quand l'heure passe 3 h
            if (_heurePrec >= 0f && _heurePrec < 3f && h >= 3f && !Meteo.NuitPermanente && permise) TirerMatin();
            _heurePrec = h;

            // tirage d'après la pluie : pluie ou orage en descente sous 0,3 (une pluie suivie d'un orage attend la fin de l'orage)
            if (p == Phenomene.Pluie || p == Phenomene.Orage)
            {
                Phase ph = Meteo.PhaseActuelle;
                if (ph == Phase.Montee || ph == Phase.Plateau) _tirageApresFait = false;
                if (i > _maxAverse) _maxAverse = i;
                if (p == Phenomene.Orage) _orageVu = true;
                if (ph == Phase.Descente && i < 0.3f && !_tirageApresFait)
                {
                    _tirageApresFait = true;
                    if (permise) TirerApres(h, t);
                    _maxAverse = 0f; _orageVu = false;
                }
            }

            float brut = Mathf.Max(SourceMatin(h, t), SourceApres(t));
            if (p == Phenomene.Brouillard) brut = Mathf.Max(brut, 0.8f * i);
            if (precipitation) brut *= 1f - i;
            if (Plugin.ForcerBrume.Value) brut = 1f;
            if (!permise) brut = 0f;
            _brut = brut;
            Niveau = Mathf.MoveTowards(Niveau, brut, VitesseNiveau * dt);

            // envoi aux invités : écart de niveau de plus de 0,05, 3 s au moins entre deux envois
            float reel = Time.realtimeSinceStartup;
            if (Mathf.Abs(Niveau - _dernierEnvoiNiveau) > 0.05f && reel >= _prochainEnvoiPossible) Envoyer();
        }

        static void Envoyer()
        {
            _dernierEnvoiNiveau = Niveau;
            _prochainEnvoiPossible = Time.realtimeSinceStartup + 3f;
            MeteoNet.Envoyer();
        }

        static float FacteurBiome(bool apresPluie)
        {
            if (!Plugin.SelonBiome.Value) return 1f;
            BiomeType b = Meteo.Biome;
            if (b == BiomeType.Desert) return apresPluie ? 0.5f : 0f;
            if (b == BiomeType.Winter && !apresPluie) return 0.7f;
            return 1f;
        }

        static void TirerMatin()
        {
            float h = Meteo.Heure;
            float c = Plugin.ChanceBrumeMatin.Value / 100f;
            float b = FacteurBiome(false);
            float humide = _solHumide ? 1.5f : 1f;
            _solHumide = false;
            float chance = Mathf.Min(1f, c * b * humide);
            bool oui = chance > 0f && _rnd.NextDouble() < chance;
            if (!oui)
            {
                Plugin.Log.LogInfo(string.Format("[Météo] brume : matin (heure du jeu {0:0.0}), chance {1:0.00} × {2:0.0} × {3:0.0} → pas de brume.",
                    h, c, b, humide));
                return;
            }
            _matinActif = true;
            _matinCible = Mathf.Lerp(0.6f, 1f, (float)_rnd.NextDouble());
            _matinFige = Meteo.JourneeFigee;
            _matinDebut = Time.time;
            if (_matinFige)
                Plugin.Log.LogInfo(string.Format("[Météo] brume : matin (heure du jeu {0:0.0}, journée figée), chance {1:0.00} × {2:0.0} × {3:0.0} → brume, " +
                    "niveau visé {4:0.00}, plateau {5:0} s puis dissipation en 120 s.", h, c, b, humide, _matinCible,
                    Plugin.DureeBrumeApresPluieMinutes.Value * 120f));
            else
                Plugin.Log.LogInfo(string.Format("[Météo] brume : matin (heure du jeu {0:0.0}), chance {1:0.00} × {2:0.0} × {3:0.0} → brume, " +
                    "niveau visé {4:0.00}, dissipation 7,5 h → {5:0.0} h.", h, c, b, humide, _matinCible, Plugin.HeureFinBrume.Value));
        }

        static void TirerApres(float h, float t)
        {
            string nom = _orageVu ? "Orage" : "Pluie";
            float chance = Mathf.Min(1f, Plugin.ChanceBrumeApresPluie.Value / 100f * FacteurBiome(true));
            if (!(chance > 0f && _rnd.NextDouble() < chance))
            {
                Plugin.Log.LogInfo(string.Format("[Météo] brume : après {0}, chance {1:0.00} → pas de brume.", nom, chance));
                return;
            }
            _apresActif = true;
            _apresCible = Mathf.Clamp01(0.4f + 0.5f * _maxAverse);
            _apresPlateau = Plugin.DureeBrumeApresPluieMinutes.Value * 60f * Mathf.Lerp(0.75f, 1.25f, (float)_rnd.NextDouble());
            if (h >= 12f && h < 17f) _apresPlateau *= 0.5f;   // sol chaud
            _apresDebut = t;
            Plugin.Log.LogInfo(string.Format("[Météo] brume : après {0}, niveau visé {1:0.00}, plateau {2:0} s.", nom, _apresCible, _apresPlateau));
        }

        // Courbe du matin en heures de jeu : montée 3,5 h → 5 h, plateau jusqu'à 7,5 h, dissipation jusqu'à HeureFinBrume.
        // Journée figée : montée 60 s, plateau 2 × DureeBrumeApresPluieMinutes, descente 120 s, une seule fois.
        static float SourceMatin(float h, float t)
        {
            if (!_matinActif) return 0f;
            if (_matinFige)
            {
                float e = t - _matinDebut, plateau = Plugin.DureeBrumeApresPluieMinutes.Value * 120f;
                float v = Courbe(e, 60f, plateau, 120f);
                if (e > 60f + plateau + 120f) _matinActif = false;
                return _matinCible * v;
            }
            float fin = Mathf.Max(7.6f, Plugin.HeureFinBrume.Value);
            if (h < 3f || h >= fin) { _matinActif = false; return 0f; }
            if (h < 3.5f) return 0f;
            if (h < 5f) return _matinCible * (h - 3.5f) / 1.5f;
            if (h < 7.5f) return _matinCible;
            return _matinCible * (fin - h) / (fin - 7.5f);
        }

        static float SourceApres(float t)
        {
            if (!_apresActif) return 0f;
            float e = t - _apresDebut;
            if (e > 60f + _apresPlateau + 120f) { _apresActif = false; return 0f; }
            return _apresCible * Courbe(e, 60f, _apresPlateau, 120f);
        }

        static float Courbe(float e, float montee, float plateau, float descente)
        {
            if (e < 0f) return 0f;
            if (e < montee) return e / montee;
            e -= montee;
            if (e < plateau) return 1f;
            e -= plateau;
            return Mathf.Clamp01(1f - e / descente);
        }

        // ------------------------------------------------------------------ réseau
        internal static void RemplirMessage(MeteoNetMsg m)
        {
            m.brume = Niveau;
            m.brumeCible = _brut;
            m.brumeVitesse = VitesseNiveau;
            // vent commun (fiche meteo-suite.md, 3.0) : sa direction passe par ce champ, un invité plus ancien suit donc
            // la brume dans le même sens
            m.ventDegres = MeteoSocle.VentActif ? (short)MeteoSocle.VentDegres : _ventDeg;
        }

        internal static void RecevoirEtat(bool presente, float niveau, float cible, float vitesse, short vent)
        {
            if (!presente)
            {
                _presente = false;
                if (!_sansBrumeJournalise)
                {
                    _sansBrumeJournalise = true;
                    Plugin.Log.LogInfo("[Météo] réseau : état de l'hôte sans brume (version plus ancienne) : pas de brume basse.");
                }
                return;
            }
            bool premier = !_recue;
            _presente = true; _recue = true;
            _brut = Mathf.Clamp01(cible);
            _vitesseRecue = Mathf.Max(0.001f, vitesse);
            if (vent != _ventDeg) { _ventDeg = vent; CalculerVent(); }
            if (premier || Mathf.Abs(Niveau - niveau) > 0.25f) Niveau = Mathf.Clamp01(niveau);
            if (premier || Plugin.JournalDetaille.Value)
                Plugin.Log.LogInfo(string.Format("[Météo] réseau : brume reçue de l'hôte (niveau {0:0.00}, vent {1}°).", niveau, _ventDeg));
        }

        static void AvancerInvite(float dt)
        {
            float cible = _presente ? _brut : 0f;
            if (!Plugin.BrumeBasse.Value || !Plugin.MeteoActive.Value) cible = 0f;   // affichage coupé localement
            Niveau = Mathf.MoveTowards(Niveau, cible, _vitesseRecue * dt);
        }

        static void CalculerVent()
        {
            float vitesse = 0.3f + 0.5f * (((_ventDeg * 37) % 100 + 100) % 100) / 100f;
            if (MeteoSocle.VentVisible)
            {
                // vent commun : direction lissée de la pluie, vitesse × (0,7 + 0,6 × force)
                _vent = MeteoSocle.Direction * (vitesse * (0.7f + 0.6f * MeteoSocle.ForceRendu));
                return;
            }
            float a = _ventDeg * Mathf.Deg2Rad;
            _vent = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * vitesse;
        }

        // Vent commun actif : la brume suit sa direction (lissée) et sa force, recalculées une fois par seconde.
        static float _prochainVentCommun;
        static void SuivreVentCommun()
        {
            if (!MeteoSocle.VentVisible || Niveau <= 0f) return;
            float reel = Time.realtimeSinceStartup;
            if (reel < _prochainVentCommun) return;
            _prochainVentCommun = reel + 1f;
            if (!Meteo.EstInvite) _ventDeg = (short)MeteoSocle.VentDegres;
            CalculerVent();
        }

        // ------------------------------------------------------------------ phases (une fois par seconde)
        static void SuivrePhase()
        {
            float reel = Time.realtimeSinceStartup;
            if (reel < _prochainEchantillon) return;
            _prochainEchantillon = reel + 1f;
            float d = Niveau - _niveauEchantillon;
            _niveauEchantillon = Niveau;
            EtatBrume nouveau;
            if (Niveau <= 0f) nouveau = EtatBrume.Aucune;
            else if (d > 0.002f) nouveau = EtatBrume.Montee;
            else if (d < -0.002f) nouveau = EtatBrume.Dissipation;
            else nouveau = EtatBrume.Plateau;
            if (nouveau == _etat) return;

            EtatBrume ancien = _etat;
            _etat = nouveau;
            if (ancien == EtatBrume.Aucune)
            {
                _debutBrume = Time.time;
                _maxNappes = _maxFilets = 0;
                // vent commun actif : direction commune ; sinon brume avec sa propre direction, sans vent commun
                if (!Meteo.EstInvite) { _ventDeg = MeteoSocle.VentActif ? (short)MeteoSocle.VentDegres : (short)_rnd.Next(0, 360); CalculerVent(); }
                else CalculerVent();

            }
            if (nouveau == EtatBrume.Aucune)
            {
                Plugin.Log.LogInfo(string.Format("[Météo] brume : dissipée (heure du jeu {0:0.0}).", Meteo.Heure));
                Bilan();
            }
            else if (nouveau == EtatBrume.Dissipation)
                Plugin.Log.LogInfo(string.Format("[Météo] brume : {0} → dissipation (heure du jeu {1:0.0}).", Nom(ancien), Meteo.Heure));
            else
                Plugin.Log.LogInfo("[Météo] brume : " + Nom(ancien) + " → " + Nom(nouveau) + ".");
            if (!Meteo.EstInvite) Envoyer();
        }

        static string Nom(EtatBrume e)
        {
            switch (e)
            {
                case EtatBrume.Montee: return "montée";
                case EtatBrume.Plateau: return "plateau";
                case EtatBrume.Dissipation: return "dissipation";
            }
            return "aucune";
        }

        static void Bilan()
        {
            if (_maxNappes == 0 && _maxFilets == 0) return;
            if (Plugin.JournalDetaille.Value)
                Plugin.Log.LogInfo(string.Format("[Météo] brume : bilan, nappes max {0}, filets max {1}, durée {2:0} s.",
                    _maxNappes, _maxFilets, Time.time - _debutBrume));
            _maxNappes = _maxFilets = 0;
        }

        // ------------------------------------------------------------------ rendu (4 fois par seconde, depuis MeteoRendu)
        internal static void Piloter(Camera cam, Vector3 point, float distCam)
        {
            if (cam == null || Time.timeScale <= 0f) return;   // pause : nappes figées
            float densite = Plugin.DensiteBrume.Value, opacite = Plugin.OpaciteBrume.Value;
            bool voulu = Meteo.EnJeu && !_coupee && Niveau > 0.001f && densite > 0f && opacite > 0f
                && Plugin.DensiteParticules.Value > 0f && MeteoRendu.MateriauParticules != null;
            if (!voulu) { Couper(); return; }
            try
            {
                if (_nappes == null || _sol == null) Creer();
                if (_nappes == null || _sol == null) { _coupee = true; return; }

                float q = MeteoRendu.QualiteBasse ? 0.5f : 1f;
                int capN = Mathf.Max(1, Mathf.RoundToInt(PlafondNappes * q * densite));
                int capS = Mathf.Max(1, Mathf.RoundToInt(PlafondSol * q * densite));
                bool loin = distCam > 400f;
                var mn = _nappes.main; if (mn.maxParticles != capN) mn.maxParticles = capN;
                var ms = _sol.main; if (ms.maxParticles != capS) ms.maxParticles = capS;
                if (!_nappes.isPlaying) _nappes.Play(false);
                if (!_sol.isPlaying) _sol.Play(false);

                CalculerCouleur();
                Sonder(point);
                if (_grillePrete)
                {
                    bool restreint = MeteoVision.Restreint;
                    int viseN = Mathf.RoundToInt((loin ? capN * 0.5f : capN) * Niveau);
                    int viseS = loin ? 0 : Mathf.RoundToInt(capS * Niveau);
                    EmettreNappes(viseN, loin, restreint);
                    EmettreFilets(viseS, point, restreint);
                }
                Lisibilite(_nappes, cam, point, distCam, opacite);
                Lisibilite(_sol, cam, point, distCam, opacite);

                if (_nappes.particleCount > _maxNappes) _maxNappes = _nappes.particleCount;
                if (_sol.particleCount > _maxFilets) _maxFilets = _sol.particleCount;
                JournalDetaille(capN, capS);
            }
            catch (Exception e) { Meteo.Erreur("brume (rendu)", e); }
        }

        static void Couper()
        {
            if (_nappes != null && (_nappes.isPlaying || _nappes.particleCount > 0)) _nappes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_sol != null && (_sol.isPlaying || _sol.particleCount > 0)) _sol.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _sonde = -1; _grillePrete = false; _prochaineSonde = 0f;
        }

        static void CalculerCouleur()
        {
            float lum = Mathf.Clamp(RenderSettings.ambientLight.grayscale * 1.6f, 0.25f, 1f);
            Color c = new Color(0.92f * lum, 0.95f * lum, 1f * lum, 1f);
            Color ciel = RenderSettings.ambientSkyColor;
            c = Color.Lerp(c, new Color(ciel.r, ciel.g, ciel.b, 1f), 0.3f);
            if (Meteo.Biome == BiomeType.Winter) { c.r *= 0.9f; c.g *= 0.95f; c.b = Mathf.Min(1f, c.b * 1.05f); }
            c.a = 1f;
            _couleur = c;
        }

        // ------------------------------------------------------------------ grille de sondage
        static void Sonder(Vector3 point)
        {
            float reel = Time.realtimeSinceStartup;
            if (_sonde < 0)
            {
                Vector3 d = point - _centre; d.y = 0f;
                if (_grillePrete && d.sqrMagnitude < 40f * 40f && reel < _prochaineSonde) return;
                _sonde = 0;
                _centreS = point;
                _hS = point.y;
            }
            int masque = MasqueTerrain;
            int fin = Mathf.Min(Cases, _sonde + RayonsParPilotage);
            RaycastHit hit;
            for (int k = _sonde; k < fin; k++)
            {
                Vector3 o = PositionCase(_centreS, k);
                o.y = _hS + 60f;
                bool touche = Physics.Raycast(o, Vector3.down, out hit, 140f, masque, QueryTriggerInteraction.Ignore);
                _toucheS[k] = touche;
                _hautS[k] = touche ? hit.point.y : float.NegativeInfinity;
                CompterRayon();
            }
            _sonde = fin;
            if (_sonde < Cases) return;

            // grille complète : classement
            _sonde = -1;
            _prochaineSonde = reel + 10f;
            _centre = _centreS; _h = _hS;
            _nbVide = _nbCreux = _nbSol = 0;
            for (int k = 0; k < Cases; k++)
            {
                _haut[k] = _hautS[k];
                if (!_toucheS[k] || _hautS[k] < _h - 30f) { _type[k] = Vide; _nbVide++; continue; }
                int gx = k % Cote, gz = k / Cote, nb = 0;
                float somme = 0f;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int x = gx + dx, z = gz + dz;
                        if (x < 0 || z < 0 || x >= Cote || z >= Cote) continue;
                        int v = x + z * Cote;
                        if (!_toucheS[v]) continue;
                        somme += _hautS[v]; nb++;
                    }
                if (nb > 0 && _hautS[k] <= somme / nb - 3f) { _type[k] = Creux; _nbCreux++; }
                else { _type[k] = Sol; _nbSol++; }
            }
            _grillePrete = true;
        }

        static Vector3 PositionCase(Vector3 centre, int k)
        {
            int gx = k % Cote, gz = k / Cote;
            return new Vector3(centre.x + (gx - Cote / 2) * TailleCase, centre.y, centre.z + (gz - Cote / 2) * TailleCase);
        }

        static void CompterRayon()
        {
            float reel = Time.realtimeSinceStartup;
            if (reel - _debutSecondeRayons >= 1f)
            {
                _rayonsDerniereSeconde = _rayonsSeconde;
                _rayonsSeconde = 0;
                _debutSecondeRayons = reel;
            }
            _rayonsSeconde++;
        }

        // ------------------------------------------------------------------ émission
        static void EmettreNappes(int vise, bool loin, bool restreint)
        {
            bool mer = Plugin.BrumeSousLesIles.Value;
            bool bancs = !loin && !restreint && _nbVide > 0;
            if (!mer && !bancs) return;
            int n = Mathf.Min(4, vise - _nappes.particleCount);
            for (int e = 0; e < n; e++)
            {
                bool versMer = mer && (!bancs || _rnd.NextDouble() < 0.6);
                int k = -1;
                for (int essai = 0; essai < 8 && k < 0; essai++)
                {
                    int c = _rnd.Next(Cases);
                    if (versMer) { if (restreint || _type[c] != Creux) k = c; }
                    else if (_type[c] == Vide) k = c;
                }
                if (k < 0) continue;
                Vector3 pos = PositionCase(_centre, k);
                pos.x += Lerp(-10f, 10f); pos.z += Lerp(-10f, 10f);
                pos.y = versMer ? _h - Lerp(12f, 30f) : _h + Lerp(-4f, 2f);
                Emettre(_nappes, pos, Lerp(20f, 45f), 0.22f, 0.32f);
            }
        }

        static void EmettreFilets(int vise, Vector3 point, bool restreint)
        {
            int n = Mathf.Min(4, vise - _sol.particleCount);
            int masque = MasqueTerrain;
            RaycastHit hit;
            for (int e = 0; e < n; e++)
            {
                int k = -1;
                for (int essai = 0; essai < 8 && k < 0; essai++)
                {
                    int c = _rnd.Next(Cases);
                    if (_type[c] == Creux || (_type[c] == Sol && _rnd.NextDouble() < 1.0 / 3.0)) k = c;
                }
                if (k < 0) continue;
                Vector3 pos = PositionCase(_centre, k);
                pos.x += Lerp(-10f, 10f); pos.z += Lerp(-10f, 10f);
                if (restreint)
                {
                    float dx = pos.x - point.x, dz = pos.z - point.z;
                    if (dx * dx + dz * dz > 60f * 60f) continue;
                }
                pos.y = _haut[k] + 15f;
                CompterRayon();
                if (!Physics.Raycast(pos, Vector3.down, out hit, 40f, masque, QueryTriggerInteraction.Ignore)) continue;
                pos.y = hit.point.y + Lerp(0.5f, 2.5f);
                if (restreint && !MeteoVision.Vu(pos)) continue;
                Emettre(_sol, pos, Lerp(5f, 12f), 0.10f, 0.18f);
            }
        }

        static void Emettre(ParticleSystem ps, Vector3 pos, float taille, float a0, float a1)
        {
            uint graine = (uint)_rnd.Next();
            _ep.position = pos;
            _ep.velocity = _vent;
            _ep.startSize = taille;
            _ep.startLifetime = Lerp(40f, 80f);
            _ep.rotation = Lerp(0f, 360f);
            _ep.randomSeed = graine;
            _ep.startColor = new Color(_couleur.r, _couleur.g, _couleur.b, 0f);   // alpha posé par la passe de lisibilité
            ps.Emit(_ep, 1);
        }

        static float Lerp(float a, float b) { return a + (b - a) * (float)_rnd.NextDouble(); }

        // Alpha de base stable, tiré de la graine de la particule.
        static float AlphaBase(uint graine, bool nappe)
        {
            float u = (graine % 1000u) / 1000f;
            return nappe ? 0.22f + 0.10f * u : 0.10f + 0.08f * u;
        }

        // ------------------------------------------------------------------ passe de lisibilité
        // alpha = base × niveau × opacité × atténuation, l'atténuation remontant sur 10 blocs au-delà de :
        // 8 + 0,15 × distance caméra autour du point visé (plan horizontal), 15 autour de la caméra, 6 autour du segment
        // caméra → point visé ; chaque rayon est agrandi de 0,4 × la taille de la nappe (une grande nappe déborde).
        static void Lisibilite(ParticleSystem ps, Camera cam, Vector3 point, float distCam, float opacite)
        {
            int n = ps.GetParticles(_buf);
            if (n == 0) return;
            bool nappe = ReferenceEquals(ps, _nappes);
            Vector3 c = cam.transform.position;
            Vector3 seg = point - c;
            float segL2 = Mathf.Max(1e-4f, seg.sqrMagnitude);
            float rPoint = 8f + 0.15f * distCam;
            Vector3 vitesse = _vent;
            if (_etat == EtatBrume.Dissipation) vitesse.y += 0.15f;   // la brume qui s'en va monte un peu
            float k = Niveau * opacite;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = _buf[i].position;
                float marge = 0.4f * _buf[i].startSize;
                float dx = p.x - point.x, dz = p.z - point.z;
                float a = Rampe(Mathf.Sqrt(dx * dx + dz * dz), rPoint + marge);
                a = Mathf.Min(a, Rampe(Vector3.Distance(p, c), 15f + marge));
                float tt = Mathf.Clamp01(Vector3.Dot(p - c, seg) / segL2);
                a = Mathf.Min(a, Rampe(Vector3.Distance(p, c + seg * tt), 6f + marge));
                a *= AlphaBase(_buf[i].randomSeed, nappe) * k;
                _buf[i].startColor = new Color(_couleur.r, _couleur.g, _couleur.b, Mathf.Clamp01(a));
                _buf[i].velocity = vitesse;
            }
            ps.SetParticles(_buf, n);
        }

        static float Rampe(float d, float r) { return Mathf.Clamp01((d - r) / 10f); }

        // ------------------------------------------------------------------ création (première brume)
        static void Creer()
        {
            if (_texture == null) _texChoisie = false; // texture empruntée détruite depuis le choix
            if (!_texChoisie) ChoisirTexture();
            if (_mat == null)
            {
                Material modele = MeteoRendu.MateriauParticules;
                if (modele == null) return;
                _mat = new Material(modele) { name = "CsrMeteoBrume", hideFlags = HideFlags.DontSave };
                _mat.mainTexture = _texture;
            }
            if (_buf == null) _buf = new ParticleSystem.Particle[2 * PlafondNappes];   // DensiteBrume ≤ 2
            if (_nappes == null) _nappes = CreerSysteme("CsrMeteoBrumeNappes", ParticleSystemRenderMode.HorizontalBillboard);
            if (_sol == null) _sol = CreerSysteme("CsrMeteoBrumeSol", ParticleSystemRenderMode.Billboard);
        }

        static ParticleSystem CreerSysteme(string nom, ParticleSystemRenderMode mode)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(MeteoRendu.Racine.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.duration = 10f;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1;
            main.startLifetime = 60f;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = new ParticleSystem.MinMaxCurve(0f);
            var forme = ps.shape;
            forme.enabled = false;

            // fondu d'apparition et de disparition : 0 → 1 sur les 20 premiers %, 1 → 0 sur les 25 derniers %
            var couleur = ps.colorOverLifetime;
            couleur.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            couleur.color = new ParticleSystem.MinMaxGradient(g);

            // légère houle verticale (± 0,3 bloc)
            var bruit = ps.noise;
            bruit.enabled = true;
            bruit.separateAxes = true;
            bruit.strengthX = new ParticleSystem.MinMaxCurve(0f);
            bruit.strengthY = new ParticleSystem.MinMaxCurve(0.3f);
            bruit.strengthZ = new ParticleSystem.MinMaxCurve(0f);
            bruit.frequency = 0.05f;
            bruit.scrollSpeed = new ParticleSystem.MinMaxCurve(0.05f);
            bruit.quality = ParticleSystemNoiseQuality.Low;

            var rendu = go.GetComponent<ParticleSystemRenderer>();
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendu.receiveShadows = false;
            rendu.sharedMaterial = _mat;
            rendu.renderMode = mode;
            rendu.maxParticleSize = 0.35f;
            return ps;
        }

        // ------------------------------------------------------------------ journal détaillé (toutes les 30 s)
        static void JournalDetaille(int capN, int capS)
        {
            if (!Plugin.JournalDetaille.Value) return;
            float reel = Time.realtimeSinceStartup;
            if (reel < _prochainJournal) return;
            _prochainJournal = reel + 30f;
            Plugin.Log.LogInfo(string.Format("[Météo] brume : grille {0} cases (vide {1}, creux {2}, sol {3}), nappes {4}/{5}, filets {6}/{7}, " +
                "rayons {8}/s, niveau {9:0.00}{10}.", Cases, _nbVide, _nbCreux, _nbSol, _nappes.particleCount, capN, _sol.particleCount, capS,
                _rayonsDerniereSeconde, Niveau, MeteoVision.Restreint ? ", brouillard de guerre : mode restreint" : ""));
        }
    }
}

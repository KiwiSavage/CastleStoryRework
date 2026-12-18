// Traces de pas mouillées (fiche docs/design/meteo-effets-pluie.md, « Traces de pas mouillées », critères 18 à 28).
// Sous la pluie, l'orage ou la neige, de près, les personnages suivis par MeteoGouttes (30 au plus, à moins de 40 blocs
// du point visé) laissent des empreintes posées à plat sur le sol, alternées gauche/droite, qui pâlissent et s'effacent.
//  - Empreintes : petits plans d'un système de particules « CsrMeteoEmpreintes » (alignement Monde, rotation 3D), qui
//    gère lui-même la vie, le fondu et le recyclage (plafond 200, 100 en qualité basse) : un seul appel de dessin.
//  - Rythme : piste 1 = évènements d'animation « Footstep » (postfix passif sur AnimationEventBoard.NewEvent) ;
//    piste 2 (repli définitif pour la session si aucun pas n'arrive en 10 s de marche) = un pas tous les 0,7 bloc.
//  - Gerbe d'eau à chaque pas (MeteoGouttes.GerbePas), sauf sous la neige ; elle remplace la gerbe périodique.
//  - Pieds mouillés : en entrant sous un toit, 3 empreintes de plus en plus pâles, puis plus rien.
//  - Brouillard de guerre : seulement pour un modèle visible (Renderer.isVisible) dans un cercle de vision (MeteoVision).
//  - Sol enneigé (réglage TracesSurNeige) : par tous les temps, un personnage qui marche sur un bloc de neige
//    (VoxelSurface.Snow ou nom de clé contenant « Snow », ex. Blocks.Snow_Block) laisse des empreintes enfoncées,
//    bleutées, de durée « neige », sans gerbe ni pieds mouillés. Le bloc sous les pieds est relu au plus toutes les
//    0,5 s par personnage qui marche ; chaque appel à Voxel.GetBlockInfo (sonde sous la caméra comprise) compte dans un
//    budget de 30 lectures par seconde ; nature du bloc gardée par identifiant ; lecture coupée après 5 erreurs.
// Purement visuel et local : rien sur le réseau, rien de sauvegardé, rien d'écrit dans les personnages ni dans le monde.
// Aucune allocation par image : tableaux fixes échangés au balayage, EmitParams réutilisé, texture et matière créées une fois.
using System;
using System.Collections.Generic;
using Brix.Engine;
using Brix.Game.AI;
using Brix.Game.AI.Behaviors;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    internal static class MeteoTraces
    {
        const int MaxSuivis = 30;
        const float DistancePas = 60f;
        const float PasMarche = 0.7f, PasCourse = 0.9f, VitesseCourse = 4f, VitesseArret = 0.8f;
        const float FenetreDiagnostic = 10f;
        const int RayonsParSeconde = 60;
        const int LecturesSolParSeconde = 30;
        const float RelectureSol = 0.5f;
        static readonly float[] AlphaPiedsMouilles = { 0.6f, 0.35f, 0.15f };

        /// <summary>Traces possibles en ce moment (mis à jour par MeteoGouttes.TickPas, 2 fois par seconde).</summary>
        internal static bool Actif;
        /// <summary>Patch de l'évènement d'animation absent : piste de la distance d'emblée.</summary>
        internal static bool PatchAbsent;

        // piste : 0 = à décider (fenêtre de diagnostic), 1 = animation, 2 = distance parcourue
        static int _piste;
        static float _tempsMarche;              // secondes de fenêtre passées avec au moins un marcheur suivi
        static int _evenementsFenetre;
        static readonly string[] _nomsVus = new string[4];
        static int _nbNomsVus;

        // états par personnage suivi (mêmes indices que MeteoGouttes), deux jeux échangés à chaque balayage
        static Locomotion4[] _loco = new Locomotion4[MaxSuivis], _locoB = new Locomotion4[MaxSuivis];
        static Renderer[] _rendu = new Renderer[MaxSuivis], _renduB = new Renderer[MaxSuivis];
        static AnimationEventBoard[] _board = new AnimationEventBoard[MaxSuivis], _boardB = new AnimationEventBoard[MaxSuivis];
        static Vector3[] _pos = new Vector3[MaxSuivis], _posB = new Vector3[MaxSuivis];
        static Vector3[] _dir = new Vector3[MaxSuivis], _dirB = new Vector3[MaxSuivis];
        static float[] _temps = new float[MaxSuivis], _tempsB = new float[MaxSuivis];
        static float[] _vitesse = new float[MaxSuivis], _vitesseB = new float[MaxSuivis];
        static float[] _cumul = new float[MaxSuivis], _cumulB = new float[MaxSuivis];
        static bool[] _gauche = new bool[MaxSuivis], _gaucheB = new bool[MaxSuivis];
        static int[] _mouille = new int[MaxSuivis], _mouilleB = new int[MaxSuivis];
        static bool[] _eligible = new bool[MaxSuivis], _eligibleB = new bool[MaxSuivis];
        static bool[] _neigeSol = new bool[MaxSuivis], _neigeSolB = new bool[MaxSuivis];
        static float[] _solJusqua = new float[MaxSuivis], _solJusquaB = new float[MaxSuivis];
        static int _nb;

        // sol enneigé : nature des blocs gardée par identifiant (aucune chaîne après la première fois), budget de lectures
        static readonly Dictionary<int, bool> _blocNeige = new Dictionary<int, bool>();
        static int _lecturesSeconde;
        static bool _neigeDite;
        /// <summary>Sol enneigé vu au moins une fois dans ce niveau (lu par Meteo : carte froide).</summary>
        internal static bool SolEnneigeVu;
        static float _prochaineSondeFroide;
        static int _echecsSol;        // erreurs de lecture du sol ; 5 = lecture coupée jusqu'au niveau suivant
        static bool _precipitation;   // pluie, orage ou neige qui tombe assez fort en ce moment
        // neige vue (sous le point visé par la caméra, sondé chaque seconde, ou sous un marcheur) : tant qu'elle est
        // récente, les personnages sont suivis hors précipitations ; sinon aucun balayage ni lecture de sol.
        const float NeigeRecente = 30f;
        static float _neigeVueJusqua, _prochaineSonde;

        static ParticleSystem _ps;
        static ParticleSystem _vuPs;
        static Renderer _rPs;
        // masqué pendant le rendu du reflet des flaques (MeteoFlaquesReflet)
        internal static Renderer Rendu { get { return MeteoRendu.RenduDe(_ps, ref _vuPs, ref _rPs); } }
        static Material _mat;
        static bool _creationRatee;
        static int _plafond = -1;
        static float _prochainTick;
        static ParticleSystem.EmitParams _ep;
        static float _lum = 1f;
        static Phenomene _phenomene;

        // rayons et bilan
        static float _debutSeconde;
        static int _rayonsSeconde, _maxRayons, _maxEmpreintes;

        static float Duree { get { return Plugin.DureeTraces.Value; } }

        // ------------------------------------------------------------------ conditions
        /// <summary>Shader des particules capable d'assombrir (un shader additif ne peut qu'éclaircir).</summary>
        static bool ShaderPossible
        {
            get
            {
                string s = MeteoRendu.ShaderParticules;
                return s != "Particles/Additive" && s != "aucun" && MeteoRendu.MateriauParticules != null;
            }
        }

        /// <summary>Pluie, orage ou neige qui tombe assez fort.</summary>
        static bool Precipitation()
        {
            Phenomene p = Meteo.Actuel;
            return (p == Phenomene.Pluie || p == Phenomene.Orage || p == Phenomene.Neige) && Meteo.Intensite > 0.2f;
        }

        /// <summary>
        /// Caméra proche, réglages actifs, et pluie, orage ou neige assez forts ; ou, par tous les temps, neige au sol
        /// vue depuis moins de 30 s (le sol est ensuite lu personnage par personnage dans Tick). Appelé 2 fois par seconde.
        /// </summary>
        internal static bool Actives(float distCam, Vector3 point)
        {
            if (!Meteo.EnJeu || !Plugin.TracesDePas.Value || Plugin.DensiteParticules.Value <= 0f) return false;
            if (distCam >= DistancePas || Time.timeScale <= 0f || _creationRatee || !ShaderPossible) return false;
            if (Precipitation()) return true;
            if (!Plugin.TracesSurNeige.Value) return false;
            float reel = Time.realtimeSinceStartup;
            if (reel >= _prochaineSonde && _lecturesSeconde + 2 <= LecturesSolParSeconde)
            {
                _prochaineSonde = reel + 1f;
                if (SolEnneige(point, "sonde caméra")) _neigeVueJusqua = reel + NeigeRecente;
            }
            return reel < _neigeVueJusqua;
        }

        /// <summary>
        /// Sonde de la carte froide (chez l'hôte, réglage PluieDevientNeigeSurNeige) : une lecture du sol au point visé
        /// par seconde tant que la caméra est à moins de 60 blocs, indépendante des réglages d'affichage (traces,
        /// densité des particules, shader). Arrêtée dès qu'un sol enneigé a été vu dans le niveau.
        /// </summary>
        internal static void SonderNeige(Vector3 point, float distCam)
        {
            if (SolEnneigeVu || !Meteo.EnJeu || Meteo.EstInvite || !Plugin.PluieDevientNeigeSurNeige.Value) return;
            if (distCam >= DistancePas) return;
            float reel = Time.realtimeSinceStartup;
            if (reel < _prochaineSondeFroide) return;
            _prochaineSondeFroide = reel + 1f;
            SolEnneige(point, "sonde carte froide");
        }

        /// <summary>Morceau de la ligne « effets pluie » au chargement.</summary>
        internal static string Diagnostic()
        {
            if (!ShaderPossible) return "traces de pas non : shader additif";
            if (!Plugin.TracesDePas.Value) return "traces de pas non (réglage)";
            return string.Format("traces de pas oui (plafond {0}, piste {1}, sol enneigé {2})", MeteoRendu.QualiteBasse ? 100 : 200,
                PatchAbsent || _piste == 2 ? "distance" : _piste == 1 ? "animation"
                    : Plugin.TracesSurNeige.Value ? "animation, à confirmer aux premiers pas" : "animation, à confirmer à la première pluie",
                Plugin.TracesSurNeige.Value ? "oui" : "non");
        }

        // ------------------------------------------------------------------ table des personnages (MeteoGouttes.Balayer)
        /// <summary>Entrée i du nouveau jeu : reprend l'état de l'entrée « ancien » ou prépare un nouveau personnage.</summary>
        internal static void Copier(int i, int ancien, Locomotion4 l)
        {
            if (ancien >= 0 && ReferenceEquals(_loco[ancien], l))
            {
                _locoB[i] = l;
                _renduB[i] = _rendu[ancien];
                _boardB[i] = _board[ancien];
                _posB[i] = _pos[ancien];
                _dirB[i] = _dir[ancien];
                _tempsB[i] = _temps[ancien];
                _vitesseB[i] = _vitesse[ancien];
                _cumulB[i] = _cumul[ancien];
                _gaucheB[i] = _gauche[ancien];
                _mouilleB[i] = _mouille[ancien];
                _eligibleB[i] = _eligible[ancien];
                _neigeSolB[i] = _neigeSol[ancien];
                _solJusquaB[i] = _solJusqua[ancien];
                return;
            }
            _locoB[i] = l;
            _renduB[i] = null;
            _boardB[i] = null;
            try
            {
                // une fois par personnage nouvellement suivi
                _renduB[i] = l.GetComponentInChildren<SkinnedMeshRenderer>(false);
                if (_renduB[i] == null) _renduB[i] = l.GetComponentInChildren<Renderer>(false);
                AnimationEventBoard b = l.GetComponentInChildren<AnimationEventBoard>(true);
                if (b == null) b = l.GetComponentInParent<AnimationEventBoard>();
                if (b == null && l.transform.parent != null) b = l.transform.parent.GetComponentInChildren<AnimationEventBoard>(true);
                _boardB[i] = b;
            }
            catch (Exception e) { Meteo.Erreur("traces de pas (personnage)", e); }
            _posB[i] = l.transform.position;
            _dirB[i] = Vector3.forward;
            _tempsB[i] = Time.time;
            _vitesseB[i] = 0f;
            _cumulB[i] = 0f;
            _gaucheB[i] = false;
            _mouilleB[i] = 3;   // pas encore mouillé : rien sous un toit
            _eligibleB[i] = false;
            _neigeSolB[i] = false;
            _solJusquaB[i] = 0f;   // sol lu au premier pas
        }

        /// <summary>Fin du balayage : le nouveau jeu devient le courant.</summary>
        internal static void Echanger(int nb)
        {
            for (int i = nb; i < MaxSuivis; i++) { _locoB[i] = null; _renduB[i] = null; _boardB[i] = null; }
            E(ref _loco, ref _locoB); E(ref _rendu, ref _renduB); E(ref _board, ref _boardB);
            E(ref _pos, ref _posB); E(ref _dir, ref _dirB); E(ref _temps, ref _tempsB); E(ref _vitesse, ref _vitesseB);
            E(ref _cumul, ref _cumulB); E(ref _gauche, ref _gaucheB); E(ref _mouille, ref _mouilleB);
            E(ref _eligible, ref _eligibleB); E(ref _neigeSol, ref _neigeSolB); E(ref _solJusqua, ref _solJusquaB);
            _nb = nb;
        }

        static void E<T>(ref T a, ref T b) { T c = a; a = b; b = c; }

        // ------------------------------------------------------------------ Tick (10 fois par seconde)
        internal static void Tick()
        {
            float reel = Time.realtimeSinceStartup;
            if (reel < _prochainTick) return;
            _prochainTick = reel + 0.1f;
            if (reel - _debutSeconde >= 1f)
            {
                if (_rayonsSeconde > _maxRayons) _maxRayons = _rayonsSeconde;
                _rayonsSeconde = 0;
                _lecturesSeconde = 0;
                _debutSeconde = reel;
            }

            if (!Actif)
            {
                // les empreintes vivantes finissent leur vie ; système arrêté quand il n'en reste plus
                if (_ps != null && _ps.isPlaying && _ps.particleCount == 0 && Time.timeScale > 0f)
                    _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                return;
            }
            try
            {
                if (_ps == null && !Creer()) return;
                int plafond = MeteoRendu.QualiteBasse ? 100 : 200;
                if (plafond != _plafond)
                {
                    _plafond = plafond;
                    var m = _ps.main;
                    m.maxParticles = plafond;
                }
                if (!_ps.isPlaying) _ps.Play(true);
                if (_ps.particleCount > _maxEmpreintes) _maxEmpreintes = _ps.particleCount;
                _phenomene = Meteo.Actuel;
                _precipitation = Precipitation();
                bool solNeige = Plugin.TracesSurNeige.Value;
                _lum = Mathf.Clamp(RenderSettings.ambientSkyColor.grayscale * 1.5f, 0.3f, 1f);
                if (_piste == 0 && PatchAbsent) _piste = 2;

                float t = Time.time;
                bool marcheurs = false;
                for (int i = 0; i < _nb; i++)
                {
                    Locomotion4 l = _loco[i];
                    if (l == null) { _eligible[i] = false; continue; }
                    Vector3 pos = l.transform.position;
                    float dt = t - _temps[i];
                    if (dt <= 0f) continue;
                    Vector3 d = pos - _pos[i];
                    _pos[i] = pos;
                    _temps[i] = t;
                    float v = d.magnitude / dt;
                    _vitesse[i] = v;
                    // porté (saisi, brouette, lancé…) : ni trace ni compte de marche, et pas de rafale à la reprise
                    if (MeteoGouttes.Porte(l)) { _eligible[i] = false; _cumul[i] = 0f; continue; }
                    Renderer r = _rendu[i];
                    _eligible[i] = (r == null || r.isVisible) && MeteoVision.Vu(pos);
                    d.y = 0f;
                    float h = d.magnitude;
                    if (v < VitesseArret || h < 1e-3f) { _cumul[i] = 0f; continue; }
                    _dir[i] = d / h;
                    marcheurs = true;
                    // sol enneigé : relu au plus toutes les 0,5 s par marcheur visible, dans le budget de lectures
                    if (!solNeige) _neigeSol[i] = false;
                    else if (_eligible[i] && reel >= _solJusqua[i] && _lecturesSeconde + 2 <= LecturesSolParSeconde)
                    {
                        _solJusqua[i] = reel + RelectureSol;
                        _neigeSol[i] = SolEnneige(pos, "personnage");
                        if (_neigeSol[i]) _neigeVueJusqua = reel + NeigeRecente;
                    }
                    if (_piste != 2 || !_eligible[i]) continue;

                    // piste 2 : un pas tous les 0,7 bloc (0,9 en course), au plus 3 par passage
                    float pas = v > VitesseCourse ? PasCourse : PasMarche;
                    float cumul = _cumul[i] + h;
                    int n = 0;
                    while (cumul >= pas && n < 3)
                    {
                        cumul -= pas;
                        n++;
                        Poser(i, pos - _dir[i] * cumul, reel);
                    }
                    _cumul[i] = n == 3 ? 0f : cumul;
                }

                // diagnostic de la piste animation : 10 s de marche
                if (_piste == 0 && marcheurs)
                {
                    _tempsMarche += 0.1f;
                    if (_tempsMarche >= FenetreDiagnostic) Decider();
                }
            }
            catch (Exception e) { Meteo.Erreur("traces de pas", e); Actif = false; _prochainTick = reel + 5f; }
        }

        static void Decider()
        {
            float duree = Mathf.Max(0.1f, _tempsMarche);
            if (_evenementsFenetre > 0)
            {
                _piste = 1;
                Plugin.Log.LogInfo(string.Format("[Météo] traces de pas : évènements de pas reçus {0:0.0}/s (piste animation).",
                    _evenementsFenetre / duree));
                return;
            }
            _piste = 2;
            string vus = "";
            for (int n = 0; n < _nbNomsVus; n++) vus += (n > 0 ? ", " : "") + "« " + _nomsVus[n] + " »";
            Plugin.Log.LogInfo("[Météo] traces de pas : aucun évènement de pas en 10 s, repli sur la distance parcourue." +
                (_nbNomsVus > 0 ? " Évènements d'animation vus : " + vus + "." : ""));
        }

        // ------------------------------------------------------------------ piste 1 : évènement d'animation
        /// <summary>Postfix passif de AnimationEventBoard.NewEvent : ne change ni l'évènement ni le son.</summary>
        public static void NewEventPostfix(AnimationEventBoard __instance, UnityEngine.Object o)
        {
            if (!Actif || _piste == 2) return;
            try
            {
                var evt = o as Brix.Game.AI.Behaviors.AnimationEvent;
                if (evt == null) return;
                int i = -1;
                for (int n = 0; n < _nb; n++) if (ReferenceEquals(_board[n], __instance)) { i = n; break; }
                if (i < 0) return;
                string son = evt.SoundEvent;
                if (son == null || son.IndexOf("Footstep", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    if (_piste == 0 && son != null && son.Length > 0) NoterNom(son);
                    return;
                }
                if (_piste == 0) _evenementsFenetre++;
                if (!_eligible[i] || _vitesse[i] < VitesseArret) return;
                Locomotion4 l = _loco[i];
                if (l == null) return;
                Poser(i, l.transform.position, Time.realtimeSinceStartup);
            }
            catch (Exception e) { Meteo.Erreur("traces de pas (évènement)", e); _piste = 2; }
        }

        static void NoterNom(string son)
        {
            if (_nbNomsVus >= _nomsVus.Length) return;
            for (int n = 0; n < _nbNomsVus; n++) if (string.Equals(_nomsVus[n], son)) return;
            _nomsVus[_nbNomsVus++] = son;
        }

        // ------------------------------------------------------------------ pose d'une empreinte
        static void Poser(int i, Vector3 pied, float reel)
        {
            if (_ps == null) return;
            Locomotion4 l = _loco[i];
            if (l == null) return;
            // sol enneigé : empreinte enfoncée par tous les temps ; ailleurs, seulement sous la pluie ou la neige
            bool solNeige = _neigeSol[i] && Plugin.TracesSurNeige.Value;
            if (!solNeige && !_precipitation) return;
            bool neige = solNeige || _phenomene == Phenomene.Neige;
            float alpha = 1f;
            // la neige au sol garde l'empreinte, à couvert ou non : pas de « pieds mouillés » sur la neige
            if (!solNeige)
            {
                if (MeteoGouttes.Abri(i, reel, l.transform.position))
                {
                    int m = _mouille[i];
                    if (m >= AlphaPiedsMouilles.Length) return;   // pieds secs : plus rien sous le toit
                    alpha = AlphaPiedsMouilles[m];
                    _mouille[i] = m + 1;
                }
                else _mouille[i] = 0;
            }

            Vector3 dir = _dir[i];
            Vector3 cote = new Vector3(dir.z, 0f, -dir.x) * (_gauche[i] ? -0.12f : 0.12f);
            _gauche[i] = !_gauche[i];
            Vector3 p = pied + cote;
            Vector3 normale = Vector3.up;
            if (_rayonsSeconde < RayonsParSeconde)
            {
                _rayonsSeconde++;
                RaycastHit hit;
                if (!Physics.Raycast(p + Vector3.up, Vector3.down, out hit, 2f, MeteoGouttes.Masque, QueryTriggerInteraction.Ignore))
                    return;   // pas de sol sous le pied (échelle, saut, vide)
                p = hit.point;
                normale = hit.normal;
            }
            Vector3 avant = Vector3.ProjectOnPlane(dir, normale);
            if (avant.sqrMagnitude < 1e-4f) avant = dir;

            _ep.position = p + normale * 0.02f;
            _ep.rotation3D = Quaternion.LookRotation(-normale, avant).eulerAngles;
            _ep.startSize3D = solNeige ? new Vector3(0.2f, 0.3f, 1f) : new Vector3(0.18f, 0.28f, 1f);
            _ep.velocity = Vector3.zero;
            float vie = Duree;
            if (neige) vie *= 3f;
            else if (_phenomene == Phenomene.Orage) vie *= 0.7f;
            _ep.startLifetime = vie;
            // creux dans la neige : gris bleuté plus sombre et plus marqué que la trace laissée par la neige qui tombe
            if (solNeige) _ep.startColor = new Color(0.5f * _lum, 0.58f * _lum, 0.74f * _lum, 0.5f);
            else if (neige) _ep.startColor = new Color(0.62f * _lum, 0.68f * _lum, 0.78f * _lum, 0.35f * alpha);
            else _ep.startColor = new Color(0.16f * _lum, 0.12f * _lum, 0.08f * _lum, (0.25f + UnityEngine.Random.value * 0.05f) * alpha);
            _ps.Emit(_ep, 1);

            if (!neige) MeteoGouttes.GerbePas(p, dir, _phenomene == Phenomene.Orage);
        }

        // ------------------------------------------------------------------ sol enneigé
        /// <summary>
        /// Convention du jeu : les blocs sont centrés sur des entiers (XYZ.FromVector3 arrondit). Le support des pieds est
        /// la case XYZ.Round(x, y - 0,5, z) ; neige si sa surface est VoxelSurface.Snow ou si le nom de sa clé contient
        /// « Snow » (ex. Blocks.Snow_Block). Sinon, la case au-dessus du support compte seulement si c'est une couche de
        /// neige partielle (IsPartialBloc ou IsTerrainOverlay) dans laquelle les pieds sont posés. Le bloc sous le support
        /// n'est jamais lu : un plancher posé sur la neige ne laisse pas d'empreinte. Une ou deux lectures, comptées
        /// dans le budget (l'appelant en garde deux de libres).
        /// </summary>
        static bool SolEnneige(Vector3 pos, string source)
        {
            if (_echecsSol >= 5) return false;
            try
            {
                XYZ support = XYZ.Round(pos.x, pos.y - 0.5f, pos.z);
                _lecturesSeconde++;
                BlockInfo b = Voxel.GetBlockInfo(support);
                if (EstNeige(b))
                {
                    Detecte(b, pos, support, false, source);
                    return true;
                }
                XYZ dessus = new XYZ(support.x, support.y + 1, support.z);
                _lecturesSeconde++;
                BlockInfo c = Voxel.GetBlockInfo(dessus);
                if (c != null && (c.IsPartialBloc || c.IsTerrainOverlay) && EstNeige(c))
                {
                    Detecte(c, pos, dessus, true, source);
                    return true;
                }
                return false;
            }
            catch (Exception e)
            {
                Meteo.Erreur("traces de pas (sol)", e);
                if (++_echecsSol == 5)
                    Plugin.Log.LogWarning("[Météo] traces de pas : 5 erreurs de lecture du sol, sol enneigé ignoré jusqu'au niveau suivant.");
                return false;
            }
        }

        static bool EstNeige(BlockInfo b)
        {
            if (b == null || b.ID <= 0) return false;
            bool r;
            if (!_blocNeige.TryGetValue(b.ID, out r))
            {
                string n = b.Key != null ? b.Key.Name : null;
                r = b.Surface == VoxelSurface.Snow || (n != null && n.IndexOf("Snow", StringComparison.OrdinalIgnoreCase) >= 0);
                _blocNeige[b.ID] = r;
            }
            return r;
        }

        /// <summary>Première neige du niveau : bloc trouvé, hauteur des pieds et du bloc (diagnostic de l'arrondi).</summary>
        static void Detecte(BlockInfo b, Vector3 pos, XYZ c, bool couche, string source)
        {
            SolEnneigeVu = true;
            if (_neigeDite) return;
            _neigeDite = true;   // une fois par niveau
            string nom = b.Key != null ? b.Key.Name : null;
            Plugin.Log.LogInfo(string.Format("[Météo] traces de pas : sol enneigé détecté (bloc {0}, id {1}, surface {2}) ; {3} : " +
                "pieds y = {4:0.00}, bloc y = {5}{6}.", nom ?? "sans nom", b.ID, b.Surface, source, pos.y, c.y,
                couche ? " (couche partielle au-dessus du support)" : " (support)"));
        }

        // ------------------------------------------------------------------ création (une fois par session)
        static bool Creer()
        {
            try
            {
                if (_mat == null) _mat = CreerMateriau(MeteoRendu.MateriauParticules);
                if (_mat == null) { _creationRatee = true; return false; }
                var go = new GameObject("CsrMeteoEmpreintes");
                go.hideFlags = HideFlags.DontSave;
                go.transform.SetParent(MeteoRendu.Racine.transform, false);
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = ps.main;
                main.loop = true;
                main.duration = 10f;
                main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 200;
                main.startLifetime = 6f;
                main.startSpeed = 0f;
                main.startRotation3D = true;
                main.startSize3D = true;
                main.gravityModifier = 0f;

                var forme = ps.shape;
                forme.enabled = false;
                var em = ps.emission;
                em.enabled = true;
                em.rateOverTime = new ParticleSystem.MinMaxCurve(0f);

                // fondu sur la deuxième moitié de la vie
                var couleur = ps.colorOverLifetime;
                couleur.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
                couleur.color = new ParticleSystem.MinMaxGradient(g);

                var rendu = go.GetComponent<ParticleSystemRenderer>();
                rendu.renderMode = ParticleSystemRenderMode.Billboard;
                rendu.alignment = ParticleSystemRenderSpace.World;
                rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rendu.receiveShadows = false;
                rendu.sharedMaterial = _mat;
                rendu.maxParticleSize = 1f;

                _ps = ps;
                _plafond = -1;
                return true;
            }
            catch (Exception e)
            {
                _creationRatee = true;
                Plugin.Log.LogWarning("[Météo] traces de pas : création impossible (" + e.GetType().Name + " : " + e.Message +
                    "), pas d'empreintes.");
                return false;
            }
        }

        // Semelle ovale 16 × 24 aux bords doux, blanche (la couleur vient de chaque empreinte).
        static Material CreerMateriau(Material modele)
        {
            if (modele == null) return null;
            var tex = new Texture2D(16, 24, TextureFormat.ARGB32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 24; y++)
                for (int x = 0; x < 16; x++)
                {
                    float dx = (x - 7.5f) / 7.5f, dy = (y - 11.5f) / 11.5f;
                    // un peu plus large à l'avant (y haut) qu'au talon
                    float largeur = 0.8f + 0.2f * Mathf.Clamp01((dy + 1f) * 0.5f);
                    float r = Mathf.Sqrt(dx * dx / (largeur * largeur) + dy * dy);
                    float a = Mathf.Clamp01((1f - r) / 0.35f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply();
            tex.hideFlags = HideFlags.DontSave;
            return new Material(modele) { name = "CsrMeteoEmpreinte", mainTexture = tex, hideFlags = HideFlags.DontSave };
        }

        // ------------------------------------------------------------------ bilan, arrêt
        /// <summary>Morceau du bilan d'épisode (JournalDetaille), puis remise à zéro des compteurs.</summary>
        internal static string Bilan()
        {
            string s = string.Format(", empreintes max {0}, rayons max {1}/s", _maxEmpreintes, Mathf.Max(_maxRayons, _rayonsSeconde));
            _maxEmpreintes = 0; _maxRayons = 0;
            return s;
        }

        /// <summary>Personnages oubliés (objets de l'ancienne scène ou plus suivis) ; les empreintes restent.</summary>
        internal static void Oublier()
        {
            for (int i = 0; i < MaxSuivis; i++)
            {
                _loco[i] = null; _locoB[i] = null; _rendu[i] = null; _renduB[i] = null; _board[i] = null; _boardB[i] = null;
                _neigeSol[i] = false; _neigeSolB[i] = false;
            }
            _nb = 0;
            Actif = false;
        }

        /// <summary>Changement de scène ou arrêt de la météo : empreintes effacées, personnages oubliés.</summary>
        internal static void Lacher()
        {
            Oublier();
            if (_ps != null) _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_piste == 0) { _tempsMarche = 0f; _evenementsFenetre = 0; }
            _prochainTick = 0f;
            _neigeDite = false;
            SolEnneigeVu = false;
            _echecsSol = 0;
            _blocNeige.Clear();
            _neigeVueJusqua = 0f;
            _prochaineSonde = 0f;
        }
    }
}

// Effets de la pluie au contact (fiche docs/design/meteo-effets-pluie.md, effets 1 et 4 du classement) :
//  - la pluie et la neige s'arrêtent sur le terrain, les blocs et la nature (module de collision des particules
//    d'Unity, qualité Medium, colliders statiques seulement : les personnages ne bloquent pas la pluie) ;
//  - là où une goutte touche, un sous-émetteur « CsrMeteoGerbe » lance 0 à 2 gouttelettes (0 à 3 sous l'orage) et
//    « CsrMeteoAnneau » un petit anneau plat qui s'élargit (coupé avec un shader additif) ;
//  - les personnages qui marchent sous la pluie, de près, soulèvent des gouttelettes à leurs pieds (Emit dans la gerbe) :
//    toutes les 0,5 s, ou à chaque empreinte quand les traces de pas sont actives (MeteoTraces, même liste de personnages).
// Purement visuel et local : rien sur le réseau, rien de sauvegardé, rien lu ni écrit dans les personnages ou le monde.
// Aucune allocation par image : tableaux fixes, EmitParams réutilisé ; personnages relus une fois par seconde au plus
// (MeteoEffets.Personnages, partagé avec le ralentissement), MegaVoxelGeo cherchés 6 fois au plus.
using System;
using Brix.Game.AI;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    internal static class MeteoGouttes
    {
        const int CoucheBlocs = 10, CoucheNature = 17;
        const float DistanceEclaboussures = 120f, DistancePas = 60f, RayonPas = 40f;
        const int MaxSuivis = 30;

        static bool _indisponible;                 // création des modules échouée : pluie sans collision
        static int _coucheTerrain = -1;            // lue sur un MegaVoxelGeo à collider
        static int _coucheRepli = -1;              // couche du premier objet touché par le rayon du point visé
        static bool _coucheJournalisee, _repliJournalise;
        static float _prochaineRechercheCouche;
        // recherche par FindObjectsOfType<MegaVoxelGeo> abandonnée après RecherchesMax échecs (toutes les 5 s) : la couche 17
        // (CoucheNature) est déjà dans le masque, et c'est celle que MegaVoxel.CreateGameObject donne au terrain
        const int RecherchesMax = 6;
        static int _recherchesRatees;
        static int _masque = (1 << CoucheBlocs) | (1 << CoucheNature);

        static ParticleSystem _gerbe, _anneau;
        static ParticleSystem _vuGerbe, _vuAnneau;
        static Renderer _rGerbe, _rAnneau;
        // masqués pendant le rendu du reflet des flaques (MeteoFlaquesReflet)
        internal static Renderer RenduGerbe { get { return MeteoRendu.RenduDe(_gerbe, ref _vuGerbe, ref _rGerbe); } }
        internal static Renderer RenduAnneau { get { return MeteoRendu.RenduDe(_anneau, ref _vuAnneau, ref _rAnneau); } }
        static Material _matAnneau;
        static bool _anneauxPossibles = true;
        static int _burstGerbe = -1, _burstAnneau = -1;
        static readonly ParticleSystem.Burst[] _bursts = new ParticleSystem.Burst[1];

        // bilan d'épisode (JournalDetaille)
        static int _maxGouttes, _maxGerbes, _maxAnneaux, _maxPersos;
        static bool _episode;

        // pas des personnages : deux jeux de tableaux échangés à chaque balayage
        static Locomotion4[] _suivis = new Locomotion4[MaxSuivis], _suivisB = new Locomotion4[MaxSuivis];
        static Vector3[] _avant = new Vector3[MaxSuivis], _avantB = new Vector3[MaxSuivis];
        static float[] _abriJusqua = new float[MaxSuivis], _abriJusquaB = new float[MaxSuivis];
        static bool[] _abri = new bool[MaxSuivis], _abriB = new bool[MaxSuivis];
        static readonly float[] _dist2 = new float[MaxSuivis];
        static int _nb;
        static float _prochainPas, _prochainBalayage;
        static ParticleSystem.EmitParams _ep;
        static Color _couleurGerbe = new Color(0.7f, 0.76f, 0.85f, 0.6f);
        static Color _couleurAnneau = new Color(0.7f, 0.76f, 0.85f, 0.5f);

        internal static int Masque { get { return _masque; } }

        static float Eclaboussures { get { return Plugin.Eclaboussures.Value; } }

        /// <summary>Collision demandée et possible (sinon pluie et neige sans collision, qui traversent les toits).</summary>
        internal static bool CollisionActive { get { return !_indisponible && Plugin.PluieArreteeParToits.Value; } }

        // ------------------------------------------------------------------ chargement d'un niveau
        internal static void Diagnostic(string shaderParticules, string mode)
        {
            _coucheTerrain = -1; _coucheRepli = -1;
            _coucheJournalisee = false; _repliJournalise = false;
            _prochaineRechercheCouche = 0f;
            _recherchesRatees = 0;
            RecalculerMasque();
            _anneauxPossibles = shaderParticules != "Particles/Additive" && shaderParticules != "aucun";
            float e = Eclaboussures;
            string mod = mode ?? "";
            bool conquete = mod.IndexOf("conquest", StringComparison.OrdinalIgnoreCase) >= 0
                         || mod.IndexOf("conquete", StringComparison.OrdinalIgnoreCase) >= 0;
            Plugin.Log.LogInfo(string.Format(
                "[Météo] effets pluie : arrêt par les toits {0}, collision Medium (couches {1}, {2} + terrain à lire), " +
                "éclaboussures x{3:0.0} ({4} + {5}, anneaux {6}), pas {7}, {10} ; mode « {8} »{9}.",
                _indisponible ? "non (collision indisponible)" : Plugin.PluieArreteeParToits.Value ? "oui" : "non",
                CoucheBlocs, CoucheNature, e, Mathf.RoundToInt(600f * e), Mathf.RoundToInt(300f * e),
                _anneauxPossibles ? "oui" : "non : shader additif",
                Plugin.EclaboussuresPas.Value ? "oui" : "non", mod,
                conquete ? " (brouillard de guerre non géré par les éclaboussures : à vérifier en jeu)" : "",
                MeteoTraces.Diagnostic()));
        }

        // ------------------------------------------------------------------ couche du terrain
        static void RecalculerMasque()
        {
            int m = (1 << CoucheBlocs) | (1 << CoucheNature);
            int t = _coucheTerrain >= 0 ? _coucheTerrain : _coucheRepli;
            if (t >= 0) m |= 1 << t;
            m &= ~(1 << 5);   // interface
            m &= ~(1 << 2);   // Ignore Raycast
            _masque = m;
        }

        static void ChercherCoucheTerrain(Collider touche)
        {
            if (_coucheTerrain >= 0) return;
            try
            {
                MegaVoxelGeo mv = null;
                string origine = null;
                if (touche != null)
                {
                    mv = touche.GetComponent<MegaVoxelGeo>();
                    if (mv != null) origine = "rayon du point visé";
                    else if (_coucheRepli < 0 && touche.gameObject.layer != 5 && touche.gameObject.layer != 2)
                    {
                        _coucheRepli = touche.gameObject.layer;
                        RecalculerMasque();
                        if (!_repliJournalise)
                        {
                            _repliJournalise = true;
                            Plugin.Log.LogInfo(string.Format("[Météo] couche du terrain : pas encore lue, repli sur la couche {0} " +
                                "(objet « {1} »), masque de la pluie : {2}.", _coucheRepli, touche.name, NomsMasque()));
                        }
                    }
                }
                float reel = Time.realtimeSinceStartup;
                if (mv == null && _recherchesRatees < RecherchesMax && reel >= _prochaineRechercheCouche)
                {
                    _prochaineRechercheCouche = reel + 5f;
                    MegaVoxelGeo[] tous = UnityEngine.Object.FindObjectsOfType<MegaVoxelGeo>();
                    for (int n = 0; n < tous.Length && mv == null; n++)
                        if (tous[n] != null && tous[n].meshCollider != null && tous[n].meshCollider.enabled) mv = tous[n];
                    if (mv != null) origine = "recherche";
                    else if (++_recherchesRatees == RecherchesMax)
                        Plugin.Log.LogInfo(string.Format("[Météo] couche du terrain : aucun MegaVoxelGeo à collider après {0} recherches, " +
                            "recherche arrêtée (le rayon du point visé reste essayé) ; la couche {1}, celle que le jeu donne au terrain " +
                            "(MegaVoxel.CreateGameObject), est déjà dans le masque de la pluie : {2}.", RecherchesMax, CoucheNature, NomsMasque()));
                }
                if (mv == null) return;
                _coucheTerrain = mv.gameObject.layer;
                RecalculerMasque();
                if (!_coucheJournalisee)
                {
                    _coucheJournalisee = true;
                    Plugin.Log.LogInfo(string.Format("[Météo] couche du terrain : {0} « {1} » (objet « {2} », {3}), masque de la pluie : {4}.",
                        _coucheTerrain, LayerMask.LayerToName(_coucheTerrain), mv.name, origine, NomsMasque()));
                }
            }
            catch (Exception e) { Meteo.Erreur("couche du terrain", e); _prochaineRechercheCouche = Time.realtimeSinceStartup + 30f; }
        }

        static string NomsMasque()
        {
            string s = "";
            for (int c = 0; c < 32; c++)
                if ((_masque & (1 << c)) != 0) s += (s.Length > 0 ? ", " : "") + c;
            return s;
        }

        // ------------------------------------------------------------------ pilotage (4 fois par seconde)
        /// <summary>Règle la collision de la pluie ou de la neige et, pour la pluie, les éclaboussures.</summary>
        internal static void Piloter(ParticleSystem ps, bool pluie, bool orage, Color couleurGoutte, float plafondQualite,
            float distCam, Collider touche)
        {
            if (_indisponible || ps == null) return;
            bool toits = Plugin.PluieArreteeParToits.Value;
            try
            {
                if (toits) ChercherCoucheTerrain(touche);
                var col = ps.collision;
                if (col.enabled != toits)
                {
                    if (toits)
                    {
                        col.type = ParticleSystemCollisionType.World;
                        col.mode = ParticleSystemCollisionMode.Collision3D;
                        col.quality = ParticleSystemCollisionQuality.Medium;
                        col.enableDynamicColliders = false;
                        col.bounce = new ParticleSystem.MinMaxCurve(0f);
                        col.dampen = new ParticleSystem.MinMaxCurve(1f);
                        col.lifetimeLoss = new ParticleSystem.MinMaxCurve(1f);
                        col.maxCollisionShapes = 256;
                        col.sendCollisionMessages = false;
                    }
                    col.enabled = toits;
                }
                if (toits && col.collidesWith.value != _masque) col.collidesWith = _masque;
                if (!pluie) return;

                if (_gerbe == null) CreerSousSystemes(ps);
                float e = Eclaboussures;
                bool proches = distCam <= DistanceEclaboussures;
                bool eclabousse = toits && e > 0f && proches;

                int maxGerbe = toits && e > 0f ? Mathf.RoundToInt(600f * e * plafondQualite) : 0;
                int maxAnneau = toits && e > 0f && _anneauxPossibles ? Mathf.RoundToInt(300f * e * plafondQualite) : 0;
                var sub = ps.subEmitters;
                if (sub.enabled != (toits && e > 0f)) sub.enabled = toits && e > 0f;

                // couleur des gouttes (déjà multipliée par la lumière ambiante) : gerbes sombres la nuit
                _couleurGerbe = new Color(couleurGoutte.r, couleurGoutte.g, couleurGoutte.b, 0.6f);
                if (_gerbe != null)
                {
                    var m = _gerbe.main;
                    m.maxParticles = Mathf.Max(1, maxGerbe);
                    m.startColor = _couleurGerbe;
                    float f = orage ? 1.3f : 1f;
                    m.startSize = new ParticleSystem.MinMaxCurve(0.04f * f, 0.07f * f);
                    m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f * f, 3f * f);
                    Rafale(_gerbe, ref _burstGerbe, eclabousse ? (orage ? 3 : 2) : 0);
                }
                if (_anneau != null)
                {
                    var m = _anneau.main;
                    m.maxParticles = Mathf.Max(1, maxAnneau);
                    _couleurAnneau = new Color(couleurGoutte.r, couleurGoutte.g, couleurGoutte.b, 0.5f);
                    m.startColor = _couleurAnneau;
                    Rafale(_anneau, ref _burstAnneau, eclabousse && maxAnneau > 0 ? 1 : 0);
                }

                // bilan
                _episode = true;
                if (ps.particleCount > _maxGouttes) _maxGouttes = ps.particleCount;
                if (_gerbe != null && _gerbe.particleCount > _maxGerbes) _maxGerbes = _gerbe.particleCount;
                if (_anneau != null && _anneau.particleCount > _maxAnneaux) _maxAnneaux = _anneau.particleCount;
            }
            catch (Exception ex) { Indisponible(ps, ex); }
        }

        static void Rafale(ParticleSystem ps, ref int actuel, int max)
        {
            if (actuel == max) return;
            actuel = max;
            _bursts[0] = new ParticleSystem.Burst(0f, (short)0, (short)max);
            var em = ps.emission;
            em.SetBursts(_bursts, 1);
        }

        static void Indisponible(ParticleSystem ps, Exception ex)
        {
            _indisponible = true;
            Plugin.Log.LogWarning("[Météo] effets pluie : collision indisponible (" + ex.GetType().Name + " : " + ex.Message +
                "), pluie sans collision (traverse les toits).");
            try { var col = ps.collision; col.enabled = false; } catch { }
            try { var sub = ps.subEmitters; sub.enabled = false; } catch { }
        }

        static void CreerSousSystemes(ParticleSystem pluie)
        {
            _gerbe = CreerEnfant(pluie, "CsrMeteoGerbe", false);
            if (_anneauxPossibles) _anneau = CreerEnfant(pluie, "CsrMeteoAnneau", true);
            var sub = pluie.subEmitters;
            if (_gerbe != null) sub.AddSubEmitter(_gerbe, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing);
            if (_anneau != null) sub.AddSubEmitter(_anneau, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing);
            _burstGerbe = _burstAnneau = -1;
        }

        static ParticleSystem CreerEnfant(ParticleSystem parent, string nom, bool anneau)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(parent.transform, false);
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);   // axe z vers le haut : cône de la gerbe vers le ciel
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1;
            if (anneau)
            {
                main.startLifetime = 0.3f;
                main.startSpeed = 0f;
                main.startSize = 0.5f;
                main.gravityModifier = 0f;
            }
            else
            {
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.3f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.07f);
                main.gravityModifier = 1f;
            }

            var forme = ps.shape;
            if (anneau) forme.enabled = false;
            else
            {
                forme.enabled = true;
                forme.shapeType = ParticleSystemShapeType.Cone;
                forme.angle = 35f;
                forme.radius = 0.02f;
            }

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = new ParticleSystem.MinMaxCurve(0f);
            _bursts[0] = new ParticleSystem.Burst(0f, (short)0, (short)0);
            em.SetBursts(_bursts, 1);

            if (anneau)
            {
                var taille = ps.sizeOverLifetime;
                taille.enabled = true;
                taille.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.2f, 1f, 1f));
                var couleur = ps.colorOverLifetime;
                couleur.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
                couleur.color = new ParticleSystem.MinMaxGradient(g);
            }

            var rendu = go.GetComponent<ParticleSystemRenderer>();
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendu.receiveShadows = false;
            if (anneau)
            {
                if (_matAnneau == null) _matAnneau = CreerMateriauAnneau(MeteoRendu.MateriauParticules);
                rendu.sharedMaterial = _matAnneau;
                rendu.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            }
            else
            {
                rendu.sharedMaterial = MeteoRendu.MateriauParticules;
                rendu.renderMode = ParticleSystemRenderMode.Billboard;
            }
            return ps;
        }

        static Material CreerMateriauAnneau(Material modele)
        {
            if (modele == null) return null;
            var tex = new Texture2D(32, 32, TextureFormat.ARGB32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float dx = (x - 15.5f) / 15.5f, dy = (y - 15.5f) / 15.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(r - 0.75f) / 0.15f);   // fin cercle à 75 % du rayon
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply();
            tex.hideFlags = HideFlags.DontSave;
            return new Material(modele) { name = "CsrMeteoAnneau", mainTexture = tex, hideFlags = HideFlags.DontSave };
        }

        // ------------------------------------------------------------------ pas des personnages (Update)
        internal static void TickPas(ParticleSystem pluie, Vector3 point, float distCam)
        {
            MeteoTraces.Tick();   // 10 fois par seconde, sur la liste tenue ici
            float reel = Time.realtimeSinceStartup;
            if (reel < _prochainPas) return;
            _prochainPas = reel + 0.5f;

            Phenomene p = Meteo.Actuel;
            bool gerbes = Meteo.EnJeu && (p == Phenomene.Pluie || p == Phenomene.Orage) && Meteo.Intensite > 0.3f
                && CollisionActive && Plugin.EclaboussuresPas.Value && Eclaboussures > 0f && Plugin.DensiteParticules.Value > 0f
                && distCam < DistancePas && Time.timeScale > 0f
                && pluie != null && pluie.isEmitting && _gerbe != null;
            bool traces = MeteoTraces.Actives(distCam, point);
            MeteoTraces.Actif = traces;
            if (!gerbes && !traces)
            {
                if (_nb > 0) Oublier();
                return;
            }
            try
            {
                if (reel >= _prochainBalayage)
                {
                    _prochainBalayage = reel + 1f;
                    Balayer(point);
                }
                // avec les traces, la gerbe tombe à chaque empreinte (GerbePas) : pas de gerbe périodique en plus
                if (gerbes && !traces) Eclabousser(reel, p == Phenomene.Orage);
            }
            catch (Exception e) { Meteo.Erreur("éclaboussures des pas", e); Oublier(); _prochainPas = reel + 5f; }
        }

        // Une fois par seconde : les 30 personnages les plus proches du point visé (moins de 40 blocs), en gardant
        // la position précédente et l'état « à couvert » de ceux qui étaient déjà suivis.
        static void Balayer(Vector3 point)
        {
            Locomotion4[] tous = MeteoEffets.Personnages();   // liste partagée avec le ralentissement (1 recherche / s)
            int nb = 0;
            float r2 = RayonPas * RayonPas;
            for (int n = 0; n < tous.Length; n++)
            {
                Locomotion4 l = tous[n];
                if (l == null || !l.isActiveAndEnabled) continue;
                float d2 = (l.transform.position - point).sqrMagnitude;
                if (d2 > r2) continue;
                if (nb == MaxSuivis && d2 >= _dist2[nb - 1]) continue;
                int i = nb < MaxSuivis ? nb++ : nb - 1;
                while (i > 0 && _dist2[i - 1] > d2)
                {
                    _dist2[i] = _dist2[i - 1];
                    _suivisB[i] = _suivisB[i - 1];
                    i--;
                }
                _dist2[i] = d2;
                _suivisB[i] = l;
            }
            for (int i = 0; i < nb; i++)
            {
                Locomotion4 l = _suivisB[i];
                int ancien = -1;
                for (int j = 0; j < _nb; j++) if (ReferenceEquals(_suivis[j], l)) { ancien = j; break; }
                MeteoTraces.Copier(i, ancien, l);
                if (ancien >= 0)
                {
                    _avantB[i] = _avant[ancien];
                    _abriB[i] = _abri[ancien];
                    _abriJusquaB[i] = _abriJusqua[ancien];
                }
                else
                {
                    _avantB[i] = l.transform.position;   // nouveau : pas d'éclaboussure à ce passage
                    _abriB[i] = false;
                    _abriJusquaB[i] = 0f;
                }
            }
            for (int i = nb; i < MaxSuivis; i++) _suivisB[i] = null;
            Echanger(ref _suivis, ref _suivisB);
            Echanger(ref _avant, ref _avantB);
            Echanger(ref _abri, ref _abriB);
            Echanger(ref _abriJusqua, ref _abriJusquaB);
            MeteoTraces.Echanger(nb);
            _nb = nb;
            if (nb > _maxPersos) _maxPersos = nb;
        }

        static void Echanger<T>(ref T a, ref T b) { T c = a; a = b; b = c; }

        static void Eclabousser(float reel, bool orage)
        {
            for (int i = 0; i < _nb; i++)
            {
                Locomotion4 l = _suivis[i];
                if (l == null) continue;
                Vector3 pos = l.transform.position;
                Vector3 d = pos - _avant[i];
                _avant[i] = pos;
                if (d.sqrMagnitude < 0.16f) continue;   // moins de 0,4 bloc en 0,5 s : à l'arrêt
                if (Porte(l)) continue;                  // saisi, lancé, mort ou parenté à autre chose : ne marche pas
                if (reel >= _abriJusqua[i])
                {
                    _abri[i] = Physics.Raycast(pos + Vector3.up * 1.5f, Vector3.up, 25f, _masque, QueryTriggerInteraction.Ignore);
                    _abriJusqua[i] = reel + 2f;
                }
                if (_abri[i]) continue;

                d.y = 0f;
                Vector3 arriere = d.sqrMagnitude > 1e-4f ? -d.normalized * 0.6f : Vector3.zero;
                int n = orage ? UnityEngine.Random.Range(2, 4) : UnityEngine.Random.Range(1, 3);
                float f = orage ? 1.3f : 1f;
                for (int k = 0; k < n; k++)
                {
                    _ep.position = pos + new Vector3(UnityEngine.Random.Range(-0.15f, 0.15f), 0.05f, UnityEngine.Random.Range(-0.15f, 0.15f));
                    _ep.velocity = arriere + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), UnityEngine.Random.Range(1.5f, 3f) * f,
                        UnityEngine.Random.Range(-0.5f, 0.5f));
                    _ep.startSize = UnityEngine.Random.Range(0.04f, 0.07f) * f;
                    _ep.startLifetime = UnityEngine.Random.Range(0.2f, 0.3f);
                    _ep.startColor = _couleurGerbe;
                    _gerbe.Emit(_ep, 1);
                }
            }
        }

        // ------------------------------------------------------------------ services des traces de pas
        /// <summary>
        /// Personnage qui ne marche pas lui-même : saisi (`Locomotion4.IsGrabbed`, état « Grabbed » de
        /// `Brix.Game.Locomotion.Grabbing`), en l'air (`IsAirborne`, lancé ou en chute), mort (`IsDead`), ou dont le
        /// transform n'a plus le parent qu'il avait à la création (`ParentAtCreation`, posé par
        /// `Locomotion4.InitFlailingCollider` chez l'hôte comme chez l'invité) : main qui le porte, collider de chute
        /// (`IsFlailing`) ou tout véhicule d'un autre plugin qui le parente. Champs publics : aucune allocation.
        /// </summary>
        internal static bool Porte(Locomotion4 l)
        {
            if (l.IsGrabbed || l.IsAirborne || l.IsDead) return true;
            Transform p = l.ParentAtCreation;
            return p != null && l.transform.parent != p;
        }

        /// <summary>Personnage suivi n° i à couvert (rayon vers le haut gardé 2 s, partagé avec la gerbe périodique).</summary>
        internal static bool Abri(int i, float reel, Vector3 pos)
        {
            if (i < 0 || i >= _nb) return false;
            if (reel >= _abriJusqua[i])
            {
                _abri[i] = Physics.Raycast(pos + Vector3.up * 1.5f, Vector3.up, 25f, _masque, QueryTriggerInteraction.Ignore);
                _abriJusqua[i] = reel + 2f;
            }
            return _abri[i];
        }

        /// <summary>Anneau d'éclaboussure posé dans une flaque (MeteoFlaques), si les anneaux et les éclaboussures le permettent.</summary>
        internal static void AnneauFlaque(Vector3 pos)
        {
            if (_anneau == null || !CollisionActive || Eclaboussures <= 0f) return;
            if (_anneau.particleCount >= _anneau.main.maxParticles) return;
            _ep.position = pos;
            _ep.velocity = Vector3.zero;
            _ep.startSize = UnityEngine.Random.Range(0.35f, 0.5f);
            _ep.startLifetime = 0.3f;
            _ep.startColor = _couleurAnneau;
            _anneau.Emit(_ep, 1);
        }

        /// <summary>Gerbe d'un pas posé (1 à 2 gouttelettes, 2 à 3 sous l'orage), si les éclaboussures le permettent.</summary>
        internal static void GerbePas(Vector3 pos, Vector3 dir, bool orage)
        {
            if (_gerbe == null || !CollisionActive || Eclaboussures <= 0f || !Plugin.EclaboussuresPas.Value) return;
            Vector3 arriere = -dir * 0.6f;
            int n = orage ? UnityEngine.Random.Range(2, 4) : UnityEngine.Random.Range(1, 3);
            float f = orage ? 1.3f : 1f;
            for (int k = 0; k < n; k++)
            {
                _ep.position = pos + new Vector3(UnityEngine.Random.Range(-0.08f, 0.08f), 0.05f, UnityEngine.Random.Range(-0.08f, 0.08f));
                _ep.velocity = arriere + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), UnityEngine.Random.Range(1.5f, 3f) * f,
                    UnityEngine.Random.Range(-0.5f, 0.5f));
                _ep.startSize = UnityEngine.Random.Range(0.04f, 0.07f) * f;
                _ep.startLifetime = UnityEngine.Random.Range(0.2f, 0.3f);
                _ep.startColor = _couleurGerbe;
                _gerbe.Emit(_ep, 1);
            }
        }

        static void Oublier()
        {
            for (int i = 0; i < MaxSuivis; i++) { _suivis[i] = null; _suivisB[i] = null; }
            _nb = 0;
            MeteoTraces.Oublier();
        }

        // ------------------------------------------------------------------ fin d'épisode, arrêt
        /// <summary>La pluie s'arrête : bilan de l'épisode si JournalDetaille.</summary>
        internal static void FinEpisode()
        {
            if (!_episode) return;
            _episode = false;
            if (Plugin.JournalDetaille.Value)
                Plugin.Log.LogInfo(string.Format("[Météo] éclaboussures : gouttes vivantes max {0}, gerbes max {1}, anneaux max {2}, " +
                    "personnages suivis max {3}{4}.", _maxGouttes, _maxGerbes, _maxAnneaux, _maxPersos, MeteoTraces.Bilan()));
            _maxGouttes = _maxGerbes = _maxAnneaux = _maxPersos = 0;
            Oublier();
        }

        /// <summary>Changement de scène ou arrêt : on oublie les personnages (objets de l'ancienne scène).</summary>
        internal static void Lacher()
        {
            FinEpisode();
            Oublier();
            _prochainBalayage = 0f;
        }
    }
}

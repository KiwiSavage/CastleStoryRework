// Flaques et gouttes des bords de toit (lot E de docs/design/meteo-suite.md, § 3.2, critères 26 à 30).
// Purement local (décision Q8 du 18/12) : chaque joueur calcule ses flaques et ses gouttes autour de sa caméra, à partir
// de l'humidité commune (MeteoSocle.Humidite, diffusée par l'hôte) ; rien sur le réseau, rien de sauvegardé.
//
// Grille de rayons : cases de 2 × 2 blocs ancrées dans le monde (tableau torique de 64 × 64), relevées par des rayons
// verticaux vers le bas (masque des toits, MeteoGouttes.Masque) dans un rayon de 40 blocs autour du point visé, 24 rayons
// par dixième de seconde au plus. Chaque case retient la hauteur de la surface la plus haute (celle qui reçoit la pluie),
// son type (vide, plate = normale ≥ 0,9 sur la couche des blocs et du terrain, autre) et les impacts de pluie cumulés
// (substitut statistique des gouttes qui la touchent). Rien n'est relevé quand le sol est sec et que rien ne goutte.
//
// Flaques : une case plate, dont aucune voisine n'est plus basse (pas de flaque au-dessus du vide ni d'une marche),
// devient flaque quand l'humidité tient à 0,7 au moins depuis 2 minutes et que ses impacts dépassent son seuil (seuil
// tiré par case, plus bas dans un creux). Toutes les cases ne peuvent pas porter de flaque (retour du 18/12 à 22 h 58 :
// « c'est trop visible et pas assez naturel », une tache par case en quadrillage) : hasard fixe par case, 30 % des cases
// à découvert, 45 % contre un bord plus haut, 60 % dans un creux (au moins 2 voisines plus hautes) ; écart minimal tiré
// par flaque entre 3 et 6 blocs ; taille × 0,4 à × 1,3, les petites plus fréquentes ; centre décalé de ± 0,6 bloc.
// À la création, 12 directions × 5 distances (0,5 à 2,5 blocs) sont sondées par
// rayons : la flaque ne s'étend pas au-delà du premier point plus haut ou plus bas de 0,05, pas plat, ou portant une
// plante (rangs d'un champ, herbes) — sinon le relief voisin la coupait en bord droit (retour du 18/12). Une case avec
// une plante, ou dont la place (bord fondu compris) fait moins de 0,6 de rayon, n'a pas de flaque.
// Rendu :
// - reflet réel (MeteoFlaquesReflet, réglage RefletsReels) : les flaques à la hauteur de la flaque la plus proche du
//   point visé (avec une marge pour ne pas basculer sans cesse d'une hauteur à l'autre) reflètent vraiment la scène
//   (seconde caméra miroir, maillage dynamique de flaques irrégulières à bord fondu, Fresnel par sommet) ;
//   avec le brouillard de guerre, le reflet ne montre rien au-delà de MeteoFlaquesReflet.PorteeBrouillard blocs de la
//   flaque, et une flaque n'y entre que si toute cette zone est vue (centre, 8 points à mi-portée, 8 points à la portée
//   + bord + 2 blocs : MeteoVision.Vu) ; résultat gardé par flaque, revu pour 8 flaques par passage (toutes en 0,5 s) ;
// - rendu de repli, par particules (flaques à une autre hauteur, reflet pas encore rendu ou caméra sous le plan,
//   RefletsReels faux, qualité basse, zone de portée pas entièrement vue sous le brouillard de guerre, création impossible ou
//   budget dépassé) : atlas 256 × 256 de 4 silhouettes (3 lobes fondus, bord irrégulier par un bruit de Perlin presque
//   nul à l'intérieur), tournée et étirée par flaque, en mélange alpha d'un bleu-noir à 0,3 d'opacité au plus (le shader
//   multiplicatif « Particles/Multiply » manque dans le jeu, journal du 18/12) ; plus une petite tache de ciel additive
//   (« Particles/Additive », sautée s'il manque) du côté opposé à la caméra, faible, quasi nulle la nuit ;
// - à plat à 0,04 au-dessus de la surface, rayon 0,6 à 1,5 selon l'humidité (× la taille tirée, borné par la place
//   mesurée) ; rétrécit sous 0,5, disparaît sous 0,25.
// Vérifiée toutes les 2 s par un rayon : retirée si la surface a disparu ou si un bloc la couvre.
// Sous la neige, aucune flaque ne naît et celles qui restent sèchent vite (0,5 bloc par seconde, sans attendre l'humidité).
// Météo coupée (MeteoActive) : flaques et gouttes disparaissent tout de suite, chez l'hôte comme chez l'invité.
// Plafonds : 40 flaques (20 en qualité basse), créées à moins de 80 blocs de la caméra, retirées au-delà de 120.
// Sous la pluie, des anneaux d'éclaboussure tombent en plus dans les flaques (système d'anneaux de MeteoGouttes).
//
// Bords de toit : un bord est une case dont la surface est au moins 2 blocs plus haute qu'une case voisine (couche des
// blocs et du terrain des deux côtés ; blocs fantômes et échelles ne comptent pas, comme pour les toits). Le bord exact
// est cherché par 4 rayons entre les deux cases, une fois par bord. Pendant la pluie, une grosse goutte lente tombe de
// chaque bord actif toutes les 0,3 à 1 s (vitesse nulle au départ, gravité normale, rendu étiré) et éclabousse en
// touchant le sol (sous-émetteur à la mort de la goutte, durée de vie = temps de chute). Après la pluie, le rythme
// ralentit jusqu'à l'arrêt en 60 s × humidité. Plafonds : 24 bords actifs (12 en qualité basse), 150 gouttes vivantes,
// bords à moins de 60 blocs de la caméra.
// Brouillard de guerre : rien n'est montré hors des cercles de vision (MeteoVision).
// Aucune allocation par image : tableaux fixes, EmitParams et tableau de particules réutilisés, objets créés une fois.
using System;
using Brix.Components;
using Brix.Engine;
using Brix.Engine.Nature;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    internal static class MeteoFlaques
    {
        // ------------------------------------------------------------------ constantes de la fiche
        const int Cote = 64, Masque = Cote - 1, Cases = Cote * Cote;
        const float TailleCase = 2f;
        const int RayonGrille = 20;                       // en cases : 40 blocs autour du point visé
        const int Diametre = RayonGrille * 2 + 1;
        const int RayonsParTick = 24;
        const float PasTick = 0.1f;
        const int CoucheBlocs = 10;
        const byte Inconnu = 0, Vide = 1, Plate = 2, Autre = 3;

        internal const int MaxFlaques = 40;
        const float HumiditeFlaque = 0.7f, DureeTrempe = 120f, HumiditeRetrecit = 0.5f, HumiditeSeche = 0.25f;
        const float DistanceCreation = 80f, DistanceRetrait = 120f;
        const float RayonMin = 0.6f, RayonMax = 1.5f;
        // rendu de repli (mélange alpha) : opacité au plus 0,3 à OpaciteFlaques = 1
        const float OpaciteAlpha = 0.3f;
        // reflet réel : flaques dont la hauteur diffère de moins de 0,1 du plan choisi ; plan gardé tant qu'une de ses
        // flaques reste à moins de 1,5 × la distance de la plus proche + 4 blocs
        const float TolerancePlan = 0.1f;
        const float ForceReflet = 0.12f;
        // part des cases qui peuvent porter une flaque : à découvert, contre un bord plus haut, dans un creux
        const float ChanceOuvert = 0.3f, ChanceBord = 0.45f, ChanceCreux = 0.6f;
        const float EchelleMin = 0.4f, EchelleMax = 1.3f;
        const float DecalageCentre = 1.2f;                // centre décalé de ± 0,6 bloc dans la case
        const float VerificationFlaques = 2f;
        const float Elevation = 0.04f;                    // hauteur de la flaque au-dessus de la surface
        const float ToleranceRelief = 0.05f;              // écart de hauteur toléré sous la flaque
        const int DirectionsRelief = 12, PasRelief = 5;
        const float PasDistance = 0.5f;                   // sondes à 0,5 ; 1 ; 1,5 ; 2 ; 2,5 blocs
        const float RayonPlaceMin = 0.6f;                 // place (halo compris) plus petite : pas de flaque
        const float IntervalleMesure = 0.3f;              // une mesure de place (61 rayons au plus) toutes les 0,3 s
        const float EcartMin = 3f, EcartMax = 6f;         // écart minimal entre deux flaques, tiré par flaque
        // Géométrie de la texture : l'eau occupe la moitié du demi-côté de la particule, son bord fondu va jusqu'à
        // 1,2 × l'eau (gardé dans la place mesurée).
        const float EauDansQuad = 0.5f, Halo = 1.2f;
        const int Tuiles = 4;

        const int MaxBords = 24;
        const int MaxGouttes = 150;
        const float DistanceBords = 60f, HauteurBord = 2f, EgouttageSecondes = 60f;
        const float ChoixBords = 1f;

        // ------------------------------------------------------------------ grille
        static readonly int[] _cx = new int[Cases], _cz = new int[Cases];
        static readonly float[] _haut = new float[Cases];
        static readonly byte[] _type = new byte[Cases];
        static readonly bool[] _bloc = new bool[Cases];
        static readonly float[] _impacts = new float[Cases];
        static readonly float[] _vu = new float[Cases];
        static readonly sbyte[] _flaqueDe = new sbyte[Cases];
        static int _curseur;
        static int _centreX, _centreZ;

        // ------------------------------------------------------------------ flaques
        static readonly int[] _fCase = new int[MaxFlaques];
        static readonly Vector3[] _fPos = new Vector3[MaxFlaques];
        static readonly float[] _fEchelle = new float[MaxFlaques];
        static readonly float[] _fRayon = new float[MaxFlaques];
        static readonly Vector3[] _fRot = new Vector3[MaxFlaques];
        static readonly float[] _fPlace = new float[MaxFlaques];      // rayon d'eau maximal permis par le relief
        static readonly float[] _fEtirX = new float[MaxFlaques];      // étirement de la silhouette (x, et 1/x en y)
        static readonly float[] _fPhase = new float[MaxFlaques];      // ondulation du reflet
        static readonly int[] _fTuile = new int[MaxFlaques];          // silhouette de l'atlas (0 à 3)
        static readonly float[] _fEcart = new float[MaxFlaques];      // écart minimal à une autre flaque (3 à 6 blocs)
        static readonly float[] _fLacet = new float[MaxFlaques];      // orientation de la silhouette (radians)
        static readonly uint[] _fGraine = new uint[MaxFlaques];       // case d'origine : forme fixe du reflet réel
        // brouillard de guerre : zone de portée du reflet entièrement vue (faux jusqu'à la première vérification)
        static readonly bool[] _fVuReflet = new bool[MaxFlaques];
        static int _curseurVu;
        static bool _vuAJour;
        const int ParPassageVu = 8;                                   // 8 flaques revues par passage (10 par seconde)
        const float MargeVu = 2f;                                     // échantillonnage et ondulation du reflet
        static readonly float[] _vuX = { 1f, 0.7071f, 0f, -0.7071f, -1f, -0.7071f, 0f, 0.7071f };
        static readonly float[] _vuZ = { 0f, 0.7071f, 1f, 0.7071f, 0f, -0.7071f, -1f, -0.7071f };
        static int _nbFlaques;
        static float _planY;                     // hauteur des flaques au reflet réel
        static bool _planOk;
        static float _tempsTrempe;
        static float _prochaineVerification;
        static readonly ParticleSystem.Particle[] _parts = new ParticleSystem.Particle[MaxFlaques];
        static readonly ParticleSystem.Particle[] _partsReflet = new ParticleSystem.Particle[MaxFlaques];
        static ParticleSystem _psFlaques, _psReflets;
        static Material _matFlaque, _matReflet;
        static bool _plantesRatees;
        static float _prochaineMesure;
        static readonly float[] _relCos = new float[DirectionsRelief], _relSin = new float[DirectionsRelief];

        // ------------------------------------------------------------------ bords de toit
        static readonly int[] _bCle = new int[MaxBords], _bCleB = new int[MaxBords];
        static readonly Vector3[] _bPos = new Vector3[MaxBords], _bPosB = new Vector3[MaxBords];
        static readonly Vector3[] _bLat = new Vector3[MaxBords], _bLatB = new Vector3[MaxBords];
        static readonly float[] _bChute = new float[MaxBords], _bChuteB = new float[MaxBords];
        static readonly float[] _bProchaine = new float[MaxBords], _bProchaineB = new float[MaxBords];
        static readonly float[] _bDist2 = new float[MaxBords];
        static int _nbBords, _nbCandidats;
        static readonly int[] _cCase = new int[MaxBords], _cDir = new int[MaxBords];
        static float _prochainChoix;
        static ParticleSystem _psGouttes, _psGerbe;
        static readonly ParticleSystem.Burst[] _burst = new ParticleSystem.Burst[1];
        static ParticleSystem.EmitParams _ep;
        static float _finPluie = -1f, _humiditeFinPluie;
        static readonly int[] _dirX = { 1, -1, 0, 0 }, _dirZ = { 0, 0, 1, -1 };

        // ------------------------------------------------------------------ état, bilan
        static float _prochainTick;
        // création impossible : seule la fonction qui a échoué est coupée (_flaquesRatees : rendu de repli des flaques)
        static bool _flaquesRatees, _gouttesRatees;
        static bool _pleuvait;
        static bool _flaqueDite, _bordsDits;
        static int _maxFlaques, _retirees, _maxBords, _maxGouttes;
        static float _debutSeconde;
        static int _rayonsSeconde, _maxRayons;
        static float _lum = 1f;
        static Color _couleurGoutte = new Color(0.7f, 0.76f, 0.85f, 0.7f);

        static int PlafondFlaques { get { return MeteoRendu.QualiteBasse ? MaxFlaques / 2 : MaxFlaques; } }
        static int PlafondBords { get { return MeteoRendu.QualiteBasse ? MaxBords / 2 : MaxBords; } }

        /// <summary>Rendu de repli possible : shader des particules du jeu capable d'assombrir (pas additif), pas d'échec.</summary>
        internal static bool RepliPossible
        {
            get
            {
                if (_flaquesRatees) return false;
                string s = MeteoRendu.ShaderParticules;
                return s != "Particles/Additive" && s != "aucun" && MeteoRendu.MateriauParticules != null;
            }
        }

        /// <summary>Rendus des particules de repli (cachés pendant le rendu du reflet réel), ou null.</summary>
        internal static Renderer RenduRepli { get { return MeteoRendu.RenduDe(_psFlaques, ref _vuFlaques, ref _rFlaques); } }
        internal static Renderer RenduRepliReflets { get { return MeteoRendu.RenduDe(_psReflets, ref _vuReflets, ref _rReflets); } }
        static ParticleSystem _vuFlaques, _vuReflets;
        static Renderer _rFlaques, _rReflets;

        static bool Pluie()
        {
            Phenomene p = Meteo.Actuel;
            return (p == Phenomene.Pluie || p == Phenomene.Orage) && Meteo.Intensite > 0.2f;
        }

        // ------------------------------------------------------------------ démarrage
        // grille vide dès le chargement du type (les tableaux valent 0 par défaut, et 0 est une flaque valide)
        static MeteoFlaques()
        {
            for (int i = 0; i < Cases; i++) { _cx[i] = int.MinValue; _cz[i] = int.MinValue; _flaqueDe[i] = -1; }
            for (int d = 0; d < DirectionsRelief; d++)
            {
                float a = d * (2f * Mathf.PI / DirectionsRelief);
                _relCos[d] = Mathf.Cos(a); _relSin[d] = Mathf.Sin(a);
            }
        }

        internal static void Demarrer()
        {
            Lacher();
        }

        // ------------------------------------------------------------------ Tick (10 fois par seconde)
        internal static void Tick()
        {
            float reel = Time.realtimeSinceStartup;
            if (reel < _prochainTick) return;
            float dt = Mathf.Min(reel - (_prochainTick - PasTick), 0.5f);
            _prochainTick = reel + PasTick;
            if (reel - _debutSeconde >= 1f)
            {
                if (_rayonsSeconde > _maxRayons) _maxRayons = _rayonsSeconde;
                _rayonsSeconde = 0;
                _debutSeconde = reel;
            }
            if (!Meteo.EnJeu || Time.timeScale <= 0f || (_flaquesRatees && !MeteoFlaquesReflet.Possible && _gouttesRatees && _nbFlaques == 0 && _nbBords == 0)) return;
            try { Avancer(dt * Time.timeScale); }
            catch (Exception e) { Meteo.Erreur("flaques et bords de toit", e); }
        }

        static void Avancer(float dt)
        {
            float h = Mathf.Clamp01(MeteoSocle.Humidite);
            bool pluie = Pluie();
            bool neige = Meteo.Actuel == Phenomene.Neige;
            float maintenant = Time.time;

            // fin de pluie : le rythme des gouttes ralentit jusqu'à l'arrêt en 60 s × humidité
            if (_pleuvait && !pluie) { _finPluie = maintenant; _humiditeFinPluie = h; }
            if (pluie) _finPluie = -1f;
            _pleuvait = pluie;

            if (h >= HumiditeFlaque) _tempsTrempe += dt;
            else if (h < HumiditeRetrecit) _tempsTrempe = 0f;

            // météo coupée : sol d'origine tout de suite (ToutSecher « réglage », FinirBords), même si l'humidité reste haute
            bool active = Plugin.MeteoActive.Value;
            bool flaques = active && Plugin.Flaques.Value && Plugin.OpaciteFlaques.Value > 0f
                && (RepliPossible || MeteoFlaquesReflet.Possible);
            bool egouttage = !pluie && !neige && _finPluie >= 0f && maintenant - _finPluie < EgouttageSecondes * _humiditeFinPluie;
            bool gouttes = active && Plugin.GouttesBordsDeToit.Value && !_gouttesRatees && (pluie || egouttage);
            float distCam = MeteoRendu.DistanceCamera;
            Vector3 cam = MeteoRendu.PositionCamera;

            // grille : relevée seulement s'il pleut, si des flaques peuvent naître ou si des bords gouttent
            bool grille = distCam <= DistanceRetrait && ((flaques && !neige && (pluie || h >= HumiditeFlaque)) || gouttes);
            if (grille) Relever(pluie, maintenant);

            _lum = Mathf.Clamp(RenderSettings.ambientSkyColor.grayscale * 1.5f, 0.3f, 1f);
            _couleurGoutte = MeteoRendu.CouleurPluie;

            // flaques
            if (!flaques || h < HumiditeSeche)
            {
                if (_nbFlaques > 0 || (_psFlaques != null && _psFlaques.particleCount > 0) || (_psReflets != null && _psReflets.particleCount > 0))
                    ToutSecher(!flaques && active && Plugin.Flaques.Value && Plugin.OpaciteFlaques.Value > 0f ? "création impossible"
                        : !flaques ? "réglage" : "sol sec");
            }
            else
            {
                if (_nbFlaques > 0) Verifier(cam, maintenant);
                if (grille && !neige && h >= HumiditeFlaque && _tempsTrempe >= DureeTrempe && distCam <= DistanceCreation) Creer(cam, h);
                Dessiner(h, dt, pluie, neige, distCam);
            }

            // bords de toit
            if (!gouttes) { if (_nbBords > 0) FinirBords(); }
            else Goutter(pluie, maintenant, cam);
        }

        // ------------------------------------------------------------------ grille de rayons
        static int Indice(int cx, int cz) { return (cx & Masque) | ((cz & Masque) << 6); }

        static bool Connue(int cx, int cz, out int i)
        {
            i = Indice(cx, cz);
            return _cx[i] == cx && _cz[i] == cz && _type[i] != Inconnu;
        }

        static void Relever(bool pluie, float maintenant)
        {
            Vector3 p = MeteoRendu.Point;
            _centreX = Mathf.FloorToInt(p.x / TailleCase);
            _centreZ = Mathf.FloorToInt(p.z / TailleCase);
            int masque = MeteoGouttes.Masque;
            float haut = Mathf.Max(p.y, MeteoRendu.PositionCamera.y) + 40f;
            int rayons = 0, essais = 0;
            while (rayons < RayonsParTick && essais < Diametre * 4)
            {
                essais++;
                int k = _curseur;
                _curseur = (_curseur + 1) % (Diametre * Diametre);
                int dx = k % Diametre - RayonGrille, dz = k / Diametre - RayonGrille;
                if (dx * dx + dz * dz > RayonGrille * RayonGrille) continue;
                int cx = _centreX + dx, cz = _centreZ + dz;
                int i = Indice(cx, cz);
                if (_cx[i] != cx || _cz[i] != cz)
                {
                    // la case du tableau change de place dans le monde : état remis à zéro
                    if (_flaqueDe[i] >= 0) RetirerFlaque(_flaqueDe[i], false);
                    _cx[i] = cx; _cz[i] = cz; _type[i] = Inconnu; _impacts[i] = 0f; _vu[i] = maintenant;
                }
                rayons++;
                _rayonsSeconde++;
                RaycastHit hit;
                Vector3 o = new Vector3((cx + 0.5f) * TailleCase, haut, (cz + 0.5f) * TailleCase);
                byte type;
                float y = 0f;
                bool bloc = false;
                if (!Physics.Raycast(o, Vector3.down, out hit, 300f, masque, QueryTriggerInteraction.Ignore)) type = Vide;
                else
                {
                    y = hit.point.y;
                    bloc = hit.collider.gameObject.layer == CoucheBlocs;
                    type = bloc && hit.normal.y >= 0.9f ? Plate : Autre;
                }
                // surface changée (bloc posé, toit construit, trou creusé) : la flaque de la case disparaît
                if (_type[i] != Inconnu && (type != _type[i] || Mathf.Abs(y - _haut[i]) > 0.25f))
                {
                    _impacts[i] = 0f;
                    if (_flaqueDe[i] >= 0) RetirerFlaque(_flaqueDe[i], true);
                }
                float ecoule = Mathf.Min(maintenant - _vu[i], 15f);
                _vu[i] = maintenant;
                _type[i] = type; _haut[i] = y; _bloc[i] = bloc;
                // impacts : la pluie qui tombe sur une surface plate à découvert (la plus haute de la colonne)
                if (type == Plate)
                {
                    if (pluie) _impacts[i] += ecoule * Meteo.Intensite;
                    else _impacts[i] = Mathf.Max(0f, _impacts[i] - ecoule * 0.5f);
                }
            }
        }

        internal static float Hasard(int cx, int cz, uint sel)
        {
            unchecked
            {
                uint x = (uint)(cx * 73856093) ^ (uint)(cz * 19349663) ^ sel;
                x ^= x >> 13; x *= 0x5bd1e995; x ^= x >> 15;
                return (x & 0xFFFF) / 65535f;
            }
        }

        // ------------------------------------------------------------------ flaques
        static void Creer(Vector3 cam, float h)
        {
            int plafond = PlafondFlaques;
            if (_nbFlaques >= plafond) return;
            float d2Max = DistanceCreation * DistanceCreation;
            // une passe sur les cases proches du point visé, au plus 2 flaques nouvelles par tick et une mesure de
            // place toutes les 0,3 s
            int nouvelles = 0;
            for (int dz = -RayonGrille; dz <= RayonGrille && nouvelles < 2 && _nbFlaques < plafond; dz++)
                for (int dx = -RayonGrille; dx <= RayonGrille && nouvelles < 2 && _nbFlaques < plafond; dx++)
                {
                    int cx = _centreX + dx, cz = _centreZ + dz, i;
                    if (!Connue(cx, cz, out i) || _type[i] != Plate || _flaqueDe[i] >= 0) continue;
                    float y = _haut[i];
                    // voisins : connus, ni vide ni plus bas (la flaque ne déborde pas au-dessus du vide ni d'une marche) ;
                    // un voisin plus haut fait un creux (seuil plus bas), la place réelle est mesurée plus loin par rayons
                    int plusHauts = 0;
                    bool ok = true;
                    for (int d = 0; d < 4 && ok; d++)
                    {
                        int j;
                        if (!Connue(cx + _dirX[d], cz + _dirZ[d], out j) || _type[j] == Vide) { ok = false; break; }
                        float e = _haut[j] - y;
                        if (e < -ToleranceRelief) ok = false;
                        else if (e > ToleranceRelief) plusHauts++;
                    }
                    if (!ok) continue;
                    // une partie des cases seulement (hasard fixe par case), davantage dans les creux et contre un bord
                    float chance = plusHauts >= 2 ? ChanceCreux : plusHauts == 1 ? ChanceBord : ChanceOuvert;
                    if (Hasard(cx, cz, 0x59u) >= chance) continue;
                    float seuil = DureeTrempe * (0.6f + 1.2f * Hasard(cx, cz, 0x51u)) * (plusHauts >= 2 ? 0.6f : 1f);
                    if (_impacts[i] < seuil) continue;
                    Vector3 pos = new Vector3((cx + 0.5f) * TailleCase + (Hasard(cx, cz, 0x52u) - 0.5f) * DecalageCentre,
                        y + Elevation, (cz + 0.5f) * TailleCase + (Hasard(cx, cz, 0x53u) - 0.5f) * DecalageCentre);
                    if ((pos - cam).sqrMagnitude > d2Max) continue;
                    if (MeteoVision.Restreint && !MeteoVision.Vu(pos)) continue;
                    float ecart = Mathf.Lerp(EcartMin, EcartMax, Hasard(cx, cz, 0x5Au));
                    if (TropProche(pos, ecart)) continue;
                    // place laissée par le relief : mesurée une fois ; trop petite = case abandonnée jusqu'au prochain
                    // changement de sa surface (impacts remis à zéro, pas de nouvelle série de rayons à chaque tick)
                    float now = Time.realtimeSinceStartup;   // temps réel : le budget de rayons ne dépend pas de la vitesse du jeu
                    if (now < _prochaineMesure) return;
                    _prochaineMesure = now + IntervalleMesure;
                    float place = Place(pos, y);
                    if (place < RayonPlaceMin) { _impacts[i] = 0f; continue; }
                    AjouterFlaque(i, pos, cx, cz, h, place, ecart);
                    nouvelles++;
                }
        }

        /// <summary>Une flaque existante plus proche que la moyenne des deux écarts tirés (3 à 6 blocs).</summary>
        static bool TropProche(Vector3 p, float ecart)
        {
            for (int f = 0; f < _nbFlaques; f++)
            {
                float dx = _fPos[f].x - p.x, dz = _fPos[f].z - p.z;
                float e = 0.5f * (ecart + _fEcart[f]);
                if (dx * dx + dz * dz < e * e && Mathf.Abs(_fPos[f].y - p.y) < 2f) return true;
            }
            return false;
        }

        /// <summary>
        /// Rayon (bord du halo compris) que le relief laisse à une flaque centrée en p : 12 directions, sondes tous les
        /// 0,5 bloc jusqu'à 2,5 ; une direction s'arrête au premier point plus haut ou plus bas de 0,05, pas plat, hors
        /// de la couche des blocs et du terrain, ou portant une plante. 0 si le centre lui-même ne convient pas.
        /// </summary>
        static float Place(Vector3 p, float y)
        {
            if (!SolLibre(p.x, p.z, y)) return 0f;
            float place = PasRelief * PasDistance;
            for (int d = 0; d < DirectionsRelief; d++)
            {
                float bon = 0f;
                for (int s = 1; s <= PasRelief; s++)
                {
                    float dist = s * PasDistance;
                    if (dist > place) break;   // cette direction ne peut plus réduire la place
                    if (!SolLibre(p.x + _relCos[d] * dist, p.z + _relSin[d] * dist, y)) break;
                    bon = dist;
                }
                // l'obstacle est entre la dernière sonde bonne et la suivante : on garde un peu de marge au-delà
                float lim = bon >= PasRelief * PasDistance ? bon : bon + 0.15f;
                if (lim < place) place = lim;
                if (place < RayonPlaceMin) return place;
            }
            return place;
        }

        static bool SolLibre(float x, float z, float y)
        {
            _rayonsSeconde++;
            RaycastHit hit;
            if (!Physics.Raycast(new Vector3(x, y + 2.5f, z), Vector3.down, out hit, 3.5f, MeteoGouttes.Masque,
                    QueryTriggerInteraction.Ignore)) return false;
            if (Mathf.Abs(hit.point.y - y) > ToleranceRelief || hit.normal.y < 0.9f) return false;
            if (hit.collider.gameObject.layer != CoucheBlocs) return false;
            return !Plante(hit.point);
        }

        /// <summary>Plante du jeu (champ semé, herbes) sur la case du sol touché ou juste au-dessus.</summary>
        static bool Plante(Vector3 sol)
        {
            if (_plantesRatees) return false;
            try
            {
                if (BrixSingleton<PlantRegistry>.Instance == null) return false;
                return PlantRegistry.IsPlant(XYZ.FromVector3(new Vector3(sol.x, sol.y - 0.5f, sol.z)))
                    || PlantRegistry.IsPlant(XYZ.FromVector3(new Vector3(sol.x, sol.y + 0.5f, sol.z)));
            }
            catch (Exception e)
            {
                _plantesRatees = true;
                Plugin.Log.LogWarning("[Météo] flaques : registre des plantes illisible (" + e.GetType().Name + " : " + e.Message +
                    "), les plantes ne bornent plus les flaques (le relief, si).");
                return false;
            }
        }

        static void AjouterFlaque(int i, Vector3 pos, int cx, int cz, float h, float place, float ecart)
        {
            int f = _nbFlaques++;
            _fCase[f] = i;
            _fPos[f] = pos;
            // taille × 0,4 à × 1,3, les petites plus fréquentes (tirage au carré)
            float u = Hasard(cx, cz, 0x54u);
            _fEchelle[f] = EchelleMin + (EchelleMax - EchelleMin) * u * u;
            _fEcart[f] = ecart;
            _fRayon[f] = 0.2f;
            float lacet = Hasard(cx, cz, 0x55u) * 360f;
            _fLacet[f] = lacet * Mathf.Deg2Rad;
            _fGraine[f] = unchecked((uint)(cx & 0xFFFF) | ((uint)(cz & 0xFFFF) << 16));
            _fVuReflet[f] = false;   // repli jusqu'à la première vérification
            Vector3 avant = Quaternion.Euler(0f, lacet, 0f) * Vector3.forward;
            _fRot[f] = Quaternion.LookRotation(Vector3.down, avant).eulerAngles;
            _fEtirX[f] = 0.8f + 0.45f * Hasard(cx, cz, 0x56u);
            _fPhase[f] = Hasard(cx, cz, 0x57u) * 6.2832f;
            _fTuile[f] = Mathf.Min(Tuiles - 1, (int)(Hasard(cx, cz, 0x58u) * Tuiles));
            // la silhouette étirée et son bord fondu (1,2 × l'eau) restent dans la place mesurée
            float etire = Mathf.Max(_fEtirX[f], 1f / _fEtirX[f]);
            _fPlace[f] = place / (Halo * etire);
            _flaqueDe[i] = (sbyte)f;
            if (_nbFlaques > _maxFlaques) _maxFlaques = _nbFlaques;
            if (!_flaqueDite)
            {
                _flaqueDite = true;
                Plugin.Log.LogInfo(string.Format("[Météo] flaques : première flaque (humidité {0:0.00}, sol trempé depuis " +
                    "{1:0.0} min) ; plafond {2}.", h, _tempsTrempe / 60f, PlafondFlaques));
            }
        }

        static void RetirerFlaque(int f, bool compter)
        {
            if (f < 0 || f >= _nbFlaques) return;
            int i = _fCase[f];
            if (i >= 0 && i < Cases && _flaqueDe[i] == f) _flaqueDe[i] = -1;
            int der = --_nbFlaques;
            if (f != der)
            {
                _fCase[f] = _fCase[der]; _fPos[f] = _fPos[der]; _fEchelle[f] = _fEchelle[der];
                _fRayon[f] = _fRayon[der]; _fRot[f] = _fRot[der]; _fPlace[f] = _fPlace[der];
                _fEtirX[f] = _fEtirX[der]; _fPhase[f] = _fPhase[der]; _fTuile[f] = _fTuile[der]; _fEcart[f] = _fEcart[der];
                _fLacet[f] = _fLacet[der]; _fGraine[f] = _fGraine[der]; _fVuReflet[f] = _fVuReflet[der];
                int j = _fCase[f];
                if (j >= 0 && j < Cases) _flaqueDe[j] = (sbyte)f;
            }
            if (compter) _retirees++;
        }

        /// <summary>Toutes les 2 s : rayon vers le bas au centre de chaque flaque ; retirée si la surface a changé.</summary>
        static void Verifier(Vector3 cam, float maintenant)
        {
            if (maintenant < _prochaineVerification) return;
            _prochaineVerification = maintenant + VerificationFlaques;
            int masque = MeteoGouttes.Masque;
            float d2 = DistanceRetrait * DistanceRetrait;
            for (int f = _nbFlaques - 1; f >= 0; f--)
            {
                Vector3 p = _fPos[f];
                if ((p - cam).sqrMagnitude > d2) { RetirerFlaque(f, false); continue; }
                _rayonsSeconde++;
                RaycastHit hit;
                bool sol = Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out hit, 4f, masque, QueryTriggerInteraction.Ignore);
                if (!sol || Mathf.Abs(hit.point.y + Elevation - p.y) > 0.25f || hit.normal.y < 0.9f) RetirerFlaque(f, true);
            }
        }

        static void Dessiner(float h, float dt, bool pluie, bool neige, float distCam)
        {
            if (_nbFlaques == 0)
            {
                if (_psFlaques != null && _psFlaques.particleCount > 0) _psFlaques.Clear(true);
                if (_psReflets != null && _psReflets.particleCount > 0) _psReflets.Clear(true);
                MeteoFlaquesReflet.Vider();
                _planOk = false;
                return;
            }

            // reflet réel : plan des flaques choisi autour du point visé ; les autres flaques prennent le rendu de repli
            bool reel = MeteoFlaquesReflet.Actif();
            bool restreint = MeteoVision.Restreint;
            if (reel && restreint) RafraichirVu(); else _vuAJour = false;
            if (reel) ChoisirPlan(); else _planOk = false;
            // reflet pas encore affiché (avant le premier rendu, caméra sous le plan) : les flaques du plan sont posées pour le
            // reflet et dessinées aussi par le rendu de repli
            bool affiche = reel && MeteoFlaquesReflet.Affiche;
            bool repli = RepliPossible;
            bool besoinRepli = false;
            if (repli)
                for (int f = 0; f < _nbFlaques && !besoinRepli; f++)
                    if (!affiche || Mathf.Abs(_fPos[f].y - _planY) > TolerancePlan || (restreint && !_fVuReflet[f]))
                        besoinRepli = true;
            if (besoinRepli && _psFlaques == null && !CreerFlaques()) { repli = false; besoinRepli = false; }
            bool reflets = besoinRepli && _psReflets != null;
            if (besoinRepli && !_psFlaques.isPlaying) _psFlaques.Play(true);
            if (reflets && !_psReflets.isPlaying) _psReflets.Play(true);
            if (reel) MeteoFlaquesReflet.Commencer();

            // rayon visé : 0,6 à 1,5 selon l'humidité au-dessus de 0,5 ; en dessous, la flaque rétrécit jusqu'à 0,25
            // sous la neige : rayon visé nul, la flaque sèche vite (0,5 bloc par seconde)
            float vise = neige ? 0f
                : h >= HumiditeRetrecit
                ? Mathf.Lerp(RayonMin, RayonMax, (h - HumiditeRetrecit) / (1f - HumiditeRetrecit))
                : RayonMin * Mathf.Clamp01((h - HumiditeSeche) / (HumiditeRetrecit - HumiditeSeche));
            float pas = (neige ? 0.5f : 0.1f) * dt;   // 0,1 bloc par seconde (0,5 sous la neige)
            float opacite = Plugin.OpaciteFlaques.Value;
            float trempe = Mathf.Clamp01((h - HumiditeRetrecit) / (1f - HumiditeRetrecit));

            // repli : eau en mélange alpha (bleu-noir, opacité 0,3 au plus à OpaciteFlaques = 1), qui assombrit le sol
            float alpha = Mathf.Clamp01(OpaciteAlpha * opacite * Mathf.Lerp(0.7f, 1f, trempe));
            Color32 c = new Color(0.04f, 0.05f, 0.07f, alpha);
            Color ciel = RenderSettings.ambientSkyColor;
            // reflet : petite tache de ciel faible, quasi nulle la nuit (lum³) et atténuée sous la pluie (surface brouillée)
            float brouille = pluie ? Meteo.Intensite : 0f;
            float force = ForceReflet * h * opacite * _lum * _lum * _lum * (1f - 0.5f * brouille);
            float t = Time.time;
            float vitesse = 0.6f + 1.4f * brouille;   // ondule plus vite sous la pluie
            Vector3 cam = MeteoRendu.PositionCamera;

            // anneaux dans les flaques : environ 4 par seconde et par flaque sous une pluie à pleine intensité
            float chanceAnneau = pluie && distCam <= DistanceRetrait ? Mathf.Min(1f, 4f * Meteo.Intensite * dt) : 0f;
            int n = 0, nr = 0;
            for (int f = _nbFlaques - 1; f >= 0; f--)
            {
                float r = Mathf.MoveTowards(_fRayon[f], Mathf.Min(vise * _fEchelle[f], _fPlace[f]), pas);
                _fRayon[f] = r;
                if (r <= 0.02f && (neige || h < HumiditeRetrecit)) { RetirerFlaque(f, false); continue; }
                Vector3 p = _fPos[f];
                if (restreint && !MeteoVision.Vu(p)) continue;

                if (chanceAnneau > 0f && UnityEngine.Random.value < chanceAnneau)
                {
                    float a = UnityEngine.Random.value * 6.2832f, d = UnityEngine.Random.value * 0.7f * r;
                    MeteoGouttes.AnneauFlaque(new Vector3(p.x + Mathf.Cos(a) * d, p.y + 0.01f, p.z + Mathf.Sin(a) * d));
                }
                // brouillard de guerre : seulement si toute la zone de portée du reflet est vue, sinon rendu de repli
                if (reel && Mathf.Abs(p.y - _planY) <= TolerancePlan && (!restreint || _fVuReflet[f]))
                {
                    MeteoFlaquesReflet.Poser(p, r, _fLacet[f], _fEtirX[f], _fGraine[f]);
                    if (affiche) continue;
                }
                if (!repli) continue;

                float cote = 2f * r / EauDansQuad;   // côté de la particule : l'eau en occupe la moitié
                ParticleSystem.Particle q = _parts[n];
                q.position = p;
                q.rotation3D = _fRot[f];
                q.startSize3D = new Vector3(cote * _fEtirX[f], cote / _fEtirX[f], 1f);
                q.startColor = c;
                q.velocity = Vector3.zero;
                // silhouette de l'atlas choisie par l'âge (animation de feuille : 4 images sur la durée de vie)
                q.startLifetime = 1000f;
                q.remainingLifetime = 1000f * (1f - (_fTuile[f] + 0.5f) / Tuiles);
                _parts[n++] = q;

                if (reflets && force > 0.005f)
                {
                    // tache de ciel du côté opposé à la caméra ; ondulation lente de l'éclat, de la taille et de l'angle
                    float ph = _fPhase[f];
                    float onde = 0.75f + 0.25f * Mathf.Sin(t * vitesse + ph) * Mathf.Sin(t * vitesse * 0.37f + ph * 1.7f);
                    float dx = p.x - cam.x, dz = p.z - cam.z;
                    float lacet = (dx * dx + dz * dz > 0.01f ? Mathf.Atan2(dx, dz) * Mathf.Rad2Deg : 0f)
                        + 6f * Mathf.Sin(t * vitesse * 0.8f + ph * 2.3f);
                    Vector3 avant = Quaternion.Euler(0f, lacet, 0f) * Vector3.forward;
                    float k = force * onde;
                    ParticleSystem.Particle s = _partsReflet[nr];
                    s.position = new Vector3(p.x, p.y + 0.005f, p.z);
                    s.rotation3D = Quaternion.LookRotation(Vector3.down, avant).eulerAngles;
                    // tache (jusqu'à 0,68 du demi-côté) gardée sous le rayon d'eau le plus court de la silhouette, même étirée
                    float tr = 1.4f * r / Mathf.Max(_fEtirX[f], 1f / _fEtirX[f]) * (1f + 0.03f * Mathf.Sin(t * vitesse * 1.3f + ph));
                    s.startSize3D = new Vector3(tr, tr, 1f);
                    // couleur du ciel du jeu, éclaircie juste assez pour rester visible de jour (jamais un gris clair plein)
                    s.startColor = new Color(Mathf.Min(1f, 0.3f + 0.7f * ciel.r), Mathf.Min(1f, 0.33f + 0.67f * ciel.g),
                        Mathf.Min(1f, 0.38f + 0.62f * ciel.b), Mathf.Clamp01(k));
                    s.velocity = Vector3.zero;
                    s.startLifetime = 1000f;
                    s.remainingLifetime = 1000f;
                    _partsReflet[nr++] = s;
                }
            }
            if (_psFlaques != null) _psFlaques.SetParticles(_parts, n);
            if (_psReflets != null) _psReflets.SetParticles(_partsReflet, nr);
            if (reel)
            {
                // force de l'eau du reflet réel : OpaciteFlaques × 0,65 à 1 selon l'humidité
                float k = Mathf.Clamp01(opacite * Mathf.Lerp(0.65f, 1f, trempe));
                MeteoFlaquesReflet.Terminer(_planY, k, brouille, n);
            }
            if (_nbFlaques == 0) Secher(neige ? "neige" : "sol sec");
        }

        /// <summary>
        /// Hauteur des flaques au reflet réel : celle de la flaque visible la plus proche du point visé ; le plan actuel est
        /// gardé tant qu'une de ses flaques reste à moins de 1,5 × cette distance + 4 blocs (pas de bascule incessante).
        /// </summary>
        static void ChoisirPlan()
        {
            Vector3 point = MeteoRendu.Point;
            bool restreint = MeteoVision.Restreint;
            float meilleure = float.MaxValue, actuelle = float.MaxValue, y = 0f;
            for (int f = 0; f < _nbFlaques; f++)
            {
                Vector3 p = _fPos[f];
                if (restreint && !_fVuReflet[f]) continue;   // brouillard de guerre : seulement les flaques admises au reflet
                float d = (p - point).sqrMagnitude;
                if (d < meilleure) { meilleure = d; y = p.y; }
                if (_planOk && Mathf.Abs(p.y - _planY) <= TolerancePlan && d < actuelle) actuelle = d;
            }
            if (meilleure == float.MaxValue) return;   // aucune visible : plan inchangé
            float lim = 1.5f * Mathf.Sqrt(meilleure) + 4f;
            if (_planOk && actuelle <= lim * lim) return;
            _planY = y;
            _planOk = true;
        }

        /// <summary>
        /// Brouillard de guerre : revoit si la zone de portée du reflet de 8 flaques est entièrement vue (tour à tour : chaque
        /// flaque revue en 0,5 s au plus avec 40 flaques). Toutes repartent à faux quand le brouillard revient.
        /// </summary>
        static void RafraichirVu()
        {
            if (!_vuAJour)
            {
                for (int f = 0; f < MaxFlaques; f++) _fVuReflet[f] = false;
                _curseurVu = 0;
                _vuAJour = true;
            }
            int nb = Mathf.Min(ParPassageVu, _nbFlaques);
            for (int k = 0; k < nb; k++)
            {
                if (_curseurVu >= _nbFlaques) _curseurVu = 0;
                int f = _curseurVu++;
                _fVuReflet[f] = ZoneVue(f);
            }
        }

        /// <summary>
        /// Centre, 8 points à mi-portée et 8 points sur le cercle de portée à la hauteur de la flaque : portée du reflet + bord
        /// de la flaque à sa taille la plus grande (halo compris) + 2 blocs. Tous doivent être vus.
        /// </summary>
        static bool ZoneVue(int f)
        {
            Vector3 p = _fPos[f];
            if (!MeteoVision.Vu(p)) return false;
            float e = _fEtirX[f];
            float bord = Halo * Mathf.Max(e, 1f / e) * Mathf.Min(RayonMax * _fEchelle[f], _fPlace[f]);
            float rc = MeteoFlaquesReflet.PorteeBrouillard + bord + MargeVu;
            for (int k = 0; k < 8; k++)
            {
                if (!MeteoVision.Vu(new Vector3(p.x + _vuX[k] * rc, p.y, p.z + _vuZ[k] * rc))) return false;
                if (!MeteoVision.Vu(new Vector3(p.x + _vuX[k] * rc * 0.5f, p.y, p.z + _vuZ[k] * rc * 0.5f))) return false;
            }
            return true;
        }

        static void ToutSecher(string raison)
        {
            while (_nbFlaques > 0) RetirerFlaque(_nbFlaques - 1, false);
            if (_psFlaques != null) _psFlaques.Clear(true);
            if (_psReflets != null) _psReflets.Clear(true);
            MeteoFlaquesReflet.Vider();
            _planOk = false;
            Secher(raison);
        }

        static void Secher(string raison)
        {
            if (!_flaqueDite) return;
            _flaqueDite = false;
            Plugin.Log.LogInfo(string.Format("[Météo] flaques : toutes parties ({0}) ; {1} au plus en même temps, {2} retirée(s) " +
                "par un bloc posé ou une surface disparue.", raison, _maxFlaques, _retirees));
            _maxFlaques = 0; _retirees = 0;
        }

        static bool CreerFlaques()
        {
            try
            {
                if (_matFlaque == null) _matFlaque = CreerMateriauFlaque(MeteoRendu.MateriauParticules);
                if (_matFlaque == null)
                {
                    // seules les flaques sont coupées ; celles qui existent sont effacées au passage suivant (pas figées)
                    _flaquesRatees = true;
                    Plugin.Log.LogWarning("[Météo] flaques : matériau de repli impossible à créer, rendu de repli coupé (le " +
                        "reflet réel et les gouttes des bords de toit restent).");
                    return false;
                }
                ParticleSystem ps = CreerSysteme("CsrMeteoFlaques", _matFlaque);
                // atlas 2 × 2 : la silhouette est choisie par l'âge de la particule (Dessiner règle la durée restante)
                var feuille = ps.textureSheetAnimation;
                feuille.enabled = true;
                feuille.numTilesX = 2;
                feuille.numTilesY = 2;
                feuille.animation = ParticleSystemAnimationType.WholeSheet;
                feuille.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
                feuille.cycleCount = 1;
                _psFlaques = ps;

                // reflets : facultatifs (shader additif absent = flaques sans reflet)
                try
                {
                    if (_matReflet == null) _matReflet = CreerMateriauReflet();
                    if (_matReflet != null) _psReflets = CreerSysteme("CsrMeteoFlaquesReflets", _matReflet);
                    Plugin.Log.LogInfo("[Météo] flaques : rendu de repli prêt (particules, atlas de 4 silhouettes 256 × 256, eau " +
                        "en mélange alpha sombre (" + _matFlaque.shader.name + "), taches de ciel " +
                        (_psReflets != null ? "additives)." : "absentes : pas de shader additif)."));
                }
                catch (Exception e)
                {
                    _psReflets = null;
                    Plugin.Log.LogWarning("[Météo] flaques : reflets impossibles (" + e.GetType().Name + " : " + e.Message +
                        "), flaques sans reflet.");
                }
                return true;
            }
            catch (Exception e)
            {
                _flaquesRatees = true;
                Plugin.Log.LogWarning("[Météo] flaques : rendu de repli impossible (" + e.GetType().Name + " : " + e.Message +
                    "), coupé (le reflet réel et les gouttes des bords de toit restent).");
                return false;
            }
        }

        static ParticleSystem CreerSysteme(string nom, Material mat)
        {
            var go = new GameObject(nom);
            go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(MeteoRendu.Racine.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.duration = 10f;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = MaxFlaques;
            main.startLifetime = 1000f;
            main.startSpeed = 0f;
            main.startRotation3D = true;
            main.startSize3D = true;
            main.gravityModifier = 0f;
            var forme = ps.shape;
            forme.enabled = false;
            var em = ps.emission;
            em.enabled = false;
            var rendu = go.GetComponent<ParticleSystemRenderer>();
            rendu.renderMode = ParticleSystemRenderMode.Billboard;
            rendu.alignment = ParticleSystemRenderSpace.World;
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendu.receiveShadows = false;
            rendu.sharedMaterial = mat;
            rendu.maxParticleSize = 10f;
            return ps;
        }

        static float Lisse(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        // Atlas 256 × 256 de 4 silhouettes (tuiles de 128), blanc teinté par chaque flaque. Dans une tuile (coordonnées
        // -1 à 1) : 3 disques fondus (union douce) ; l'eau occupe environ 0,5 du demi-côté. Le bord est déformé par un
        // bruit de Perlin à 3 fréquences, presque nul à l'intérieur (pas de marbrure). Alpha : bord très progressif
        // (0 à 1 sur une large bande autour du bord de l'eau, rien au-delà de 1,2 × l'eau), sans halo ni liseré ;
        // couleur : blanc, un peu plus sombre au centre (0,85), calculée sans le bruit. Rien sur le pourtour de la tuile
        // (pas de fuite d'une tuile à l'autre par le filtrage).
        static Material CreerMateriauFlaque(Material modele)
        {
            if (modele == null) return null;
            const int T = 128, N = 2 * T;
            var px = new Color32[N * N];
            var cx = new float[3];
            var cy = new float[3];
            var cr = new float[3];
            var ef = new float[3];
            for (int v = 0; v < Tuiles; v++)
            {
                int ox = (v % 2) * T, oy = (v / 2) * T;
                float a1 = Hasard(v, 11, 0x61u) * 6.2832f, a2 = a1 + 2f + 1.6f * Hasard(v, 11, 0x62u);
                float d1 = 0.17f + 0.1f * Hasard(v, 11, 0x63u), d2 = 0.15f + 0.1f * Hasard(v, 11, 0x64u);
                cx[0] = 0f; cy[0] = 0f; cr[0] = 0.42f + 0.06f * Hasard(v, 11, 0x65u);
                cx[1] = Mathf.Cos(a1) * d1; cy[1] = Mathf.Sin(a1) * d1; cr[1] = 0.28f + 0.08f * Hasard(v, 11, 0x66u);
                cx[2] = Mathf.Cos(a2) * d2; cy[2] = Mathf.Sin(a2) * d2; cr[2] = 0.24f + 0.08f * Hasard(v, 11, 0x67u);
                float o = 13.7f * v + 3.1f;
                for (int y = 0; y < T; y++)
                    for (int x = 0; x < T; x++)
                    {
                        float u = (x + 0.5f) / T * 2f - 1f, w = (y + 0.5f) / T * 2f - 1f;
                        // union douce des 3 disques (champ : 1 au centre d'un disque, 0 à son bord)
                        float mx = -10f;
                        for (int k = 0; k < 3; k++)
                        {
                            float du = u - cx[k], dw = w - cy[k];
                            ef[k] = 1f - Mathf.Sqrt(du * du + dw * dw) / cr[k];
                            if (ef[k] > mx) mx = ef[k];
                        }
                        float somme = 0f;
                        for (int k = 0; k < 3; k++) somme += Mathf.Exp(8f * (ef[k] - mx));
                        float e0 = mx + Mathf.Log(somme) / 8f - 0.1f;
                        // bord irrégulier : bruit à 3 fréquences, plein au bord, au 1/7 à l'intérieur
                        float bruit = (Mathf.PerlinNoise(u * 2.3f + o, w * 2.3f + o) - 0.5f) * 0.45f
                                    + (Mathf.PerlinNoise(u * 5.5f + o + 7f, w * 5.5f + o + 7f) - 0.5f) * 0.22f
                                    + (Mathf.PerlinNoise(u * 12f + o + 19f, w * 12f + o + 19f) - 0.5f) * 0.06f;
                        float e = e0 + bruit * Mathf.Lerp(1f, 0.15f, Lisse(0.05f, 0.35f, e0));
                        float a = Lisse(-0.15f, 0.3f, e);
                        float c = Mathf.Lerp(1f, 0.85f, Lisse(0.1f, 0.55f, e0));
                        float rr = Mathf.Sqrt(u * u + w * w);
                        a *= 1f - Lisse(0.8f, 0.97f, rr);
                        byte cb = (byte)(Mathf.Clamp01(c) * 255f);
                        px[(oy + y) * N + ox + x] = new Color32(cb, cb, cb, (byte)(Mathf.Clamp01(a) * 255f));
                    }
            }
            var tex = new Texture2D(N, N, TextureFormat.ARGB32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(px);
            tex.Apply(false, true);
            tex.hideFlags = HideFlags.DontSave;
            var mat = new Material(modele);
            mat.name = "CsrMeteoFlaque";
            mat.mainTexture = tex;
            mat.hideFlags = HideFlags.DontSave;
            // particules douces (si la qualité les active) : la flaque est à 0,04 du sol, ne pas la fondre dans le sol
            if (mat.HasProperty("_InvFade")) mat.SetFloat("_InvFade", 3f);
            return mat;
        }

        // Reflet 128 × 128, additif : petite tache de ciel douce, allongée, décalée vers +y (au plus 0,68 du demi-côté).
        // La particule est tournée pour que +y soit à l'opposé de la caméra. Plus de liseré.
        static Material CreerMateriauReflet()
        {
            Shader s = Shader.Find("Particles/Additive");
            if (s == null) return null;
            const int T = 128;
            var px = new Color32[T * T];
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T; x++)
                {
                    float u = (x + 0.5f) / T * 2f - 1f, w = (y + 0.5f) / T * 2f - 1f;
                    float rr = Mathf.Sqrt(u * u + w * w);
                    float tu = u / 0.24f, tw = (w - 0.3f) / 0.12f;
                    float a = Mathf.Exp(-(tu * tu + tw * tw)) * (1f - Lisse(0.6f, 0.75f, rr));
                    px[y * T + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            var tex = new Texture2D(T, T, TextureFormat.ARGB32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(px);
            tex.Apply(false, true);
            tex.hideFlags = HideFlags.DontSave;
            var mat = new Material(s) { name = "CsrMeteoFlaqueReflet", mainTexture = tex, hideFlags = HideFlags.DontSave };
            // dessiné après l'eau (même file des transparents, sinon l'ordre dépend des boîtes englobantes)
            mat.renderQueue = (_matFlaque != null ? _matFlaque.renderQueue : 3000) + 1;
            return mat;
        }

        // ------------------------------------------------------------------ bords de toit
        static void Goutter(bool pluie, float maintenant, Vector3 cam)
        {
            if (_psGouttes == null && !CreerGouttes()) return;
            if (maintenant >= _prochainChoix)
            {
                _prochainChoix = maintenant + ChoixBords;
                ChoisirBords(cam, maintenant);
            }
            if (_nbBords == 0) return;
            if (!_psGouttes.isPlaying) _psGouttes.Play(true);

            // après la pluie : intervalles de plus en plus longs (× 1 à × 6)
            float ralenti = 1f;
            if (!pluie && _finPluie >= 0f)
            {
                float duree = Mathf.Max(1f, EgouttageSecondes * _humiditeFinPluie);
                ralenti = 1f + 5f * Mathf.Clamp01((maintenant - _finPluie) / duree);
            }
            bool restreint = MeteoVision.Restreint;
            float g = Mathf.Max(1f, Physics.gravity.magnitude);
            for (int b = 0; b < _nbBords; b++)
            {
                if (maintenant < _bProchaine[b]) continue;
                _bProchaine[b] = maintenant + UnityEngine.Random.Range(0.3f, 1f) * ralenti;
                if (_psGouttes.particleCount >= MaxGouttes) continue;
                Vector3 pos = _bPos[b] + _bLat[b] * UnityEngine.Random.Range(-0.8f, 0.8f);
                if (restreint && !MeteoVision.Vu(pos)) continue;
                float chute = _bChute[b];
                _ep.position = pos;
                _ep.velocity = Vector3.zero;
                _ep.startLifetime = Mathf.Sqrt(2f * chute / g);
                _ep.startSize = UnityEngine.Random.Range(0.06f, 0.09f);
                _ep.startColor = new Color(_couleurGoutte.r, _couleurGoutte.g, _couleurGoutte.b, 0.75f);
                _psGouttes.Emit(_ep, 1);
            }
            if (_psGouttes.particleCount > _maxGouttes) _maxGouttes = _psGouttes.particleCount;
            if (_psGerbe != null)
            {
                var m = _psGerbe.main;
                m.startColor = new Color(_couleurGoutte.r, _couleurGoutte.g, _couleurGoutte.b, 0.6f);
            }
        }

        /// <summary>Une fois par seconde : les bords les plus proches du point visé (à moins de 60 blocs de la caméra).</summary>
        static void ChoisirBords(Vector3 cam, float maintenant)
        {
            int plafond = PlafondBords;
            Vector3 point = MeteoRendu.Point;
            float d2Cam = DistanceBords * DistanceBords;
            _nbCandidats = 0;
            for (int dz = -RayonGrille; dz <= RayonGrille; dz++)
                for (int dx = -RayonGrille; dx <= RayonGrille; dx++)
                {
                    int cx = _centreX + dx, cz = _centreZ + dz, i;
                    if (!Connue(cx, cz, out i) || !_bloc[i] || _type[i] == Vide) continue;
                    Vector3 c = new Vector3((cx + 0.5f) * TailleCase, _haut[i], (cz + 0.5f) * TailleCase);
                    if ((c - cam).sqrMagnitude > d2Cam) continue;
                    for (int d = 0; d < 4; d++)
                    {
                        int j;
                        if (!Connue(cx + _dirX[d], cz + _dirZ[d], out j) || !_bloc[j] || _type[j] == Vide) continue;
                        if (_haut[i] - _haut[j] < HauteurBord) continue;
                        float d2 = (c - point).sqrMagnitude;
                        // garder les « plafond » plus proches : remplacer le plus lointain
                        int place = -1;
                        if (_nbCandidats < plafond) place = _nbCandidats++;
                        else
                        {
                            float pire = -1f;
                            for (int k = 0; k < _nbCandidats; k++) if (_bDist2[k] > pire) { pire = _bDist2[k]; place = k; }
                            if (d2 >= pire) place = -1;
                        }
                        if (place < 0) continue;
                        _cCase[place] = i; _cDir[place] = d; _bDist2[place] = d2;
                    }
                }

            // nouveaux bords actifs : un bord déjà actif garde sa position et son rythme
            int n = 0;
            for (int k = 0; k < _nbCandidats; k++)
            {
                int cle = _cCase[k] * 4 + _cDir[k];
                int ancien = -1;
                for (int a = 0; a < _nbBords; a++) if (_bCle[a] == cle) { ancien = a; break; }
                if (ancien >= 0)
                {
                    _bCleB[n] = cle; _bPosB[n] = _bPos[ancien]; _bLatB[n] = _bLat[ancien];
                    _bChuteB[n] = _bChute[ancien]; _bProchaineB[n] = _bProchaine[ancien];
                    n++;
                }
                else if (Affiner(_cCase[k], _cDir[k], n))
                {
                    _bCleB[n] = cle;
                    _bProchaineB[n] = maintenant + UnityEngine.Random.Range(0f, 1f);
                    n++;
                }
            }
            for (int k = 0; k < n; k++)
            {
                _bCle[k] = _bCleB[k]; _bPos[k] = _bPosB[k]; _bLat[k] = _bLatB[k];
                _bChute[k] = _bChuteB[k]; _bProchaine[k] = _bProchaineB[k];
            }
            _nbBords = n;
            if (n > _maxBords) _maxBords = n;
            if (n > 0 && !_bordsDits)
            {
                _bordsDits = true;
                Plugin.Log.LogInfo(string.Format("[Météo] gouttes des bords de toit : {0} bord(s) actif(s) (plafond {1}, gouttes " +
                    "vivantes {2} au plus).", n, plafond, MaxGouttes));
            }
        }

        /// <summary>Bord exact entre la case haute et sa voisine basse : 4 rayons, une fois par bord.</summary>
        static bool Affiner(int i, int d, int n)
        {
            float yHaut = _haut[i];
            Vector3 dir = new Vector3(_dirX[d], 0f, _dirZ[d]);
            Vector3 centre = new Vector3((_cx[i] + 0.5f) * TailleCase, yHaut + 1f, (_cz[i] + 0.5f) * TailleCase);
            int masque = MeteoGouttes.Masque;
            float sHaut = 0f, ySol = 0f;
            bool trouve = false;
            for (int s = 1; s <= 4; s++)
            {
                float dist = 0.5f * s - 0.25f;   // 0,25 ; 0,75 ; 1,25 ; 1,75
                _rayonsSeconde++;
                RaycastHit hit;
                if (!Physics.Raycast(centre + dir * dist, Vector3.down, out hit, 120f, masque, QueryTriggerInteraction.Ignore))
                    return false;   // vide sous le bord : pas de goutte qui tomberait sans fin
                if (hit.point.y < yHaut - 1f) { ySol = hit.point.y; trouve = true; break; }
                sHaut = dist;
            }
            if (!trouve) return false;
            float chute = yHaut - 0.3f - ySol;
            if (chute < 1f) return false;
            _bPosB[n] = new Vector3(centre.x, yHaut - 0.3f, centre.z) + dir * (sHaut + 0.4f);
            _bLatB[n] = new Vector3(-dir.z, 0f, dir.x);
            _bChuteB[n] = chute;
            return true;
        }

        static void FinirBords()
        {
            _nbBords = 0;
            if (_bordsDits)
            {
                _bordsDits = false;
                Plugin.Log.LogInfo(string.Format("[Météo] gouttes des bords de toit : arrêt ; {0} bord(s) actif(s) au plus, {1} " +
                    "goutte(s) vivante(s) au plus, rayons {2}/s au plus.", _maxBords, _maxGouttes, Mathf.Max(_maxRayons, _rayonsSeconde)));
                _maxBords = 0; _maxGouttes = 0; _maxRayons = 0;
            }
        }

        static bool CreerGouttes()
        {
            try
            {
                Material mat = MeteoRendu.MateriauParticules;
                if (mat == null) return false;
                var go = new GameObject("CsrMeteoGouttesToit");
                go.hideFlags = HideFlags.DontSave;
                go.transform.SetParent(MeteoRendu.Racine.transform, false);
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.loop = true;
                main.duration = 10f;
                main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = MaxGouttes;
                main.startLifetime = 1f;
                main.startSpeed = 0f;
                main.gravityModifier = 1f;
                var forme = ps.shape;
                forme.enabled = false;
                var em = ps.emission;
                em.enabled = true;
                em.rateOverTime = new ParticleSystem.MinMaxCurve(0f);
                var rendu = go.GetComponent<ParticleSystemRenderer>();
                rendu.renderMode = ParticleSystemRenderMode.Stretch;
                rendu.lengthScale = 2f;
                rendu.velocityScale = 0.04f;
                rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rendu.receiveShadows = false;
                rendu.sharedMaterial = mat;

                // éclaboussure à l'arrivée : sous-émetteur à la mort de la goutte (durée de vie = temps de chute)
                var gg = new GameObject("CsrMeteoGouttesToitGerbe");
                gg.hideFlags = HideFlags.DontSave;
                gg.transform.SetParent(go.transform, false);
                gg.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);   // cône vers le ciel
                var gerbe = gg.AddComponent<ParticleSystem>();
                gerbe.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var gm = gerbe.main;
                gm.loop = false;
                gm.playOnAwake = false;
                gm.simulationSpace = ParticleSystemSimulationSpace.World;
                gm.maxParticles = 300;
                gm.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.3f);
                gm.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
                gm.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.06f);
                gm.gravityModifier = 1f;
                var gf = gerbe.shape;
                gf.enabled = true;
                gf.shapeType = ParticleSystemShapeType.Cone;
                gf.angle = 40f;
                gf.radius = 0.02f;
                var ge = gerbe.emission;
                ge.enabled = true;
                ge.rateOverTime = new ParticleSystem.MinMaxCurve(0f);
                _burst[0] = new ParticleSystem.Burst(0f, (short)2, (short)3);
                ge.SetBursts(_burst, 1);
                var gr = gg.GetComponent<ParticleSystemRenderer>();
                gr.renderMode = ParticleSystemRenderMode.Billboard;
                gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                gr.receiveShadows = false;
                gr.sharedMaterial = mat;
                var sub = ps.subEmitters;
                sub.enabled = true;
                sub.AddSubEmitter(gerbe, ParticleSystemSubEmitterType.Death, ParticleSystemSubEmitterProperties.InheritNothing);

                _psGouttes = ps;
                _psGerbe = gerbe;
                return true;
            }
            catch (Exception e)
            {
                // seules les gouttes sont coupées : les bords actifs sont oubliés au passage suivant, les flaques restent
                _gouttesRatees = true;
                Plugin.Log.LogWarning("[Météo] gouttes des bords de toit : création impossible (" + e.GetType().Name + " : " +
                    e.Message + "), gouttes coupées (les flaques restent).");
                return false;
            }
        }

        // ------------------------------------------------------------------ arrêt
        /// <summary>Changement de scène ou arrêt de la météo : flaques et gouttes effacées, grille oubliée.</summary>
        internal static void Lacher()
        {
            try
            {
                if (_nbFlaques > 0) ToutSecher("arrêt");
                FinirBords();
                if (_psFlaques != null) _psFlaques.Clear(true);
                if (_psReflets != null) _psReflets.Clear(true);
                if (_psGouttes != null) _psGouttes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            catch (Exception e) { Meteo.Erreur("flaques et bords de toit", e); }
            // caméra de reflet et texture libérées (recréées au besoin), bilan du coût écrit
            try { MeteoFlaquesReflet.Detruire("arrêt"); }
            catch (Exception e) { Meteo.Erreur("reflet des flaques", e); }
            _planOk = false;
            for (int i = 0; i < Cases; i++)
            {
                _cx[i] = int.MinValue; _cz[i] = int.MinValue; _type[i] = Inconnu; _impacts[i] = 0f; _flaqueDe[i] = -1;
            }
            _nbFlaques = 0;
            _nbBords = 0;
            _curseur = 0;
            _tempsTrempe = 0f;
            _finPluie = -1f;
            _pleuvait = false;
            _prochainTick = 0f;
            _prochainChoix = 0f;
            _prochaineVerification = 0f;
            _prochaineMesure = 0f;
        }
    }
}

// Ciel (lot B de docs/design/meteo-suite.md, 3.3) : les nuages du jeu foncent et se ternissent avec le temps, et
// défilent dans la direction du vent commun, plus vite par orage. Purement local (rien sur le réseau).
// - Couleur : « dernière valeur écrite » en LateUpdate, après CloudsColor.Update qui réécrit chaque image la couleur
//   de l'heure (_Color et _BottomColor du matériau des nuages). On ne fait que foncer et ternir (multiplication), donc
//   la nuit les nuages ne deviennent jamais plus clairs que ce que le jeu a écrit. Base rendue au jeu dès que la météo
//   cesse, que le réglage est coupé, à l'arrêt et au changement de scène (le matériau est un asset qui leur survit).
// - Épaississement : le diagnostic du lot A n'a pas encore tourné en jeu ; aucune propriété de densité n'est écrite
//   (sa présence est seulement notée dans la ligne de journal) : couleur seule.
// - Défilement : Clouds._wind (vitesse en blocs/s, lue par BrixSlowUpdate) est réécrit 4 fois par seconde. Changement
//   de direction : les nuages ne suivent plus la direction fixe du jeu mais celle du vent commun (comme la pluie et la
//   brume), vitesse d'origine × (1 + 2 × force). Valeur d'origine (direction et vitesse) gardée et remise quand la
//   force est quasi nulle (ForceVentMax = 0), réglage coupé, vent coupé, à l'arrêt.
// - Repli : si le composant Clouds est absent (3 recherches, à 0, 10 et 20 s), une seule ligne dans le journal et rien
//   n'est appliqué jusqu'à la partie suivante.
// Aucune allocation par image : identifiants de propriétés lus une fois, objets retenus entre deux recherches.
using System;
using Brix.Game.Components.Skybox;
using Brix.Legacy;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    internal static class MeteoCiel
    {
        const int RecherchesMax = 3;
        const float IntervalleRecherche = 10f;

        // Pilote d'une couleur de matériau (même principe que MeteoRendu : on repart de la valeur du jeu si quelqu'un
        // d'autre a écrit depuis notre dernière écriture).
        sealed class Pilote
        {
            internal Material Mat;
            internal int Id;
            Color _base, _ecrit;
            bool _actif;
            static bool Egal(Color a, Color b)
            {
                return Mathf.Abs(a.r - b.r) < 1e-3f && Mathf.Abs(a.g - b.g) < 1e-3f && Mathf.Abs(a.b - b.b) < 1e-3f
                    && Mathf.Abs(a.a - b.a) < 1e-3f;
            }
            internal void Ecrire(float assombrir, Color teinte, float ternir, float eclat)
            {
                if (Mat == null) { _actif = false; return; }
                Color courant = Mat.GetColor(Id);
                if (!_actif || !Egal(courant, _ecrit)) _base = courant;
                _actif = true;
                float g = _base.grayscale;
                Color gris = new Color(g * teinte.r, g * teinte.g, g * teinte.b, _base.a);
                Color c = Color.Lerp(_base, gris, ternir) * ((1f - assombrir) * eclat);
                c.a = _base.a;
                if (!Egal(c, courant)) Mat.SetColor(Id, c);
                _ecrit = c;
            }
            internal void Rendre()
            {
                if (!_actif) return;
                _actif = false;
                if (Mat == null) return;
                if (Egal(Mat.GetColor(Id), _ecrit)) Mat.SetColor(Id, _base);
            }
            internal void Oublier() { _actif = false; Mat = null; }
        }

        static readonly Pilote[] _pilotes = { new Pilote(), new Pilote(), new Pilote(), new Pilote() };
        static int _nbPilotes;
        static int _idCouleur = -1, _idBas;

        static Clouds _nuages;
        static CloudsColor _couleurs;
        static bool _trouves, _abandon;
        static int _recherches;
        static float _prochaineRecherche;
        static bool _ventPilote;
        static Vector2 _ventOrig;
        static float _prochainVent;

        static readonly Color GrisFonce = new Color(0.92f, 0.94f, 0.98f);   // gris légèrement bleuté (pluie, orage)
        static readonly Color GrisClair = new Color(1f, 1f, 1f);            // neige, brouillard : gris clair

        internal static void Demarrer()
        {
            Oublier();
            _abandon = false;
            _recherches = 0;
            _prochaineRecherche = 0f;
        }

        // Appelé depuis Meteo.Tick (en partie seulement).
        internal static void Tick()
        {
            if (!_trouves || _nuages == null)
            {
                if (_trouves) Lacher(false);   // composant détruit pendant la partie : couleur du matériau rendue
                if (_abandon) return;
                float reel = Time.realtimeSinceStartup;
                if (reel < _prochaineRecherche) return;
                _prochaineRecherche = reel + IntervalleRecherche;
                Rechercher();
                if (!_trouves) return;
            }
            float t = Time.realtimeSinceStartup;
            if (t < _prochainVent) return;
            _prochainVent = t + 0.25f;
            PiloterVent();
        }

        static void Rechercher()
        {
            _recherches++;
            Clouds c = null;
            try { c = UnityEngine.Object.FindObjectOfType<Clouds>(); }
            catch (Exception e) { Meteo.Erreur("recherche des nuages", e); }
            if (c == null)
            {
                if (_recherches >= RecherchesMax)
                {
                    _abandon = true;
                    Plugin.Log.LogInfo("[Météo] ciel : nuages du jeu introuvables (composant Clouds absent après " + _recherches +
                        " recherches), couleur et défilement non appliqués.");
                }
                return;
            }
            _nuages = c;
            _trouves = true;
            try { _couleurs = UnityEngine.Object.FindObjectOfType<CloudsColor>(); } catch { _couleurs = null; }
            if (_idCouleur < 0) { _idCouleur = Shader.PropertyToID("_Color"); _idBas = Shader.PropertyToID("_BottomColor"); }

            _nbPilotes = 0;
            Material m1 = _couleurs != null ? _couleurs.MaterielNuage : null;
            Material m2 = c.cloudMaterial;
            AjouterMateriau(m1);
            if (m2 != m1) AjouterMateriau(m2);

            string densite = "absente";
            Material m = m1 != null ? m1 : m2;
            if (m != null)
            {
                if (m.HasProperty("_Density")) densite = "_Density présente";
                else if (m.HasProperty("_Coverage")) densite = "_Coverage présente";
                else if (m.HasProperty("_Cutoff")) densite = "_Cutoff présente";
            }
            Vector2 w = c._wind;
            Plugin.Log.LogInfo(string.Format("[Météo] ciel : nuages trouvés ({0} nuage(s) demandé(s), shader {1}, CloudsColor {2}, " +
                "{3} couleur(s) pilotée(s), vent d'origine ({4:0.##} ; {5:0.##}), horizon {6:0}, densité {7} → couleur seule).",
                c._cloudQuantity, m != null && m.shader != null ? m.shader.name : "aucun", _couleurs != null ? "oui" : "non",
                _nbPilotes, w.x, w.y, c._cloudsHorizonDistance, densite));
        }

        static void AjouterMateriau(Material m)
        {
            if (m == null) return;
            if (m.HasProperty(_idCouleur) && _nbPilotes < _pilotes.Length) { _pilotes[_nbPilotes].Mat = m; _pilotes[_nbPilotes].Id = _idCouleur; _nbPilotes++; }
            if (m.HasProperty(_idBas) && _nbPilotes < _pilotes.Length) { _pilotes[_nbPilotes].Mat = m; _pilotes[_nbPilotes].Id = _idBas; _nbPilotes++; }
        }

        // Assombrissement et ternissement selon le temps (fiche 3.3).
        static void Effet(out float assombrir, out float ternir, out Color teinte)
        {
            float i = Mathf.Clamp01(Meteo.Intensite);
            teinte = GrisFonce;
            switch (Meteo.Actuel)
            {
                case Phenomene.Pluie: assombrir = 0.30f * i; ternir = 0.6f * i; return;
                case Phenomene.Orage: assombrir = 0.55f * i; ternir = 0.7f * i; return;
                case Phenomene.Neige: assombrir = 0.15f * i; ternir = 0.4f * i; teinte = GrisClair; return;
                case Phenomene.Brouillard: assombrir = 0.10f * i; ternir = 0.3f * i; teinte = GrisClair; return;
            }
            assombrir = 0f; ternir = 0f;
        }

        // Depuis Plugin.LateUpdate (via MeteoRendu.Appliquer), après CloudsColor.Update.
        internal static void Appliquer()
        {
            if (_nbPilotes == 0) return;
            float assombrir, ternir; Color teinte;
            Effet(out assombrir, out ternir, out teinte);
            if (!Plugin.NuagesSelonMeteo.Value) { assombrir = 0f; ternir = 0f; }
            // éclair dans les nuages (lot C) : × 2,5 le temps du double flash, même si NuagesSelonMeteo est coupé ;
            // EclatNuages reste à 1 si EclairsFlash est coupé
            float eclat = MeteoRendu.EclatNuages;
            bool actif = Meteo.EnJeu && (assombrir > 0.002f || ternir > 0.002f || eclat > 1.001f);
            for (int n = 0; n < _nbPilotes; n++)
            {
                if (actif) _pilotes[n].Ecrire(assombrir, teinte, ternir, eclat);
                else _pilotes[n].Rendre();
            }
        }

        static void PiloterVent()
        {
            Clouds c = _nuages;
            if (c == null) return;
            // Force quasi nulle (ForceVentMax = 0, air calme) : vent du jeu d'origine, direction comprise.
            float f = MeteoSocle.ForceRendu;
            bool actif = Plugin.NuagesSelonMeteo.Value && MeteoSocle.VentVisible && f > 0.01f;
            if (!actif) { RendreVent(); return; }
            if (!_ventPilote) { _ventOrig = c._wind; _ventPilote = true; }
            float base_ = _ventOrig.magnitude;
            if (base_ < 1e-3f) base_ = Mathf.Max(1f, c._cloudsHorizonDistance / 300f);
            float v = base_ * (1f + 2f * f);   // × 1 à force nulle, × 3 en orage, × 4,2 au plus fort d'une rafale
            Vector3 d = MeteoSocle.Direction;
            c._wind = new Vector2(d.x * v, d.z * v);
        }

        static void RendreVent()
        {
            if (!_ventPilote) return;
            _ventPilote = false;
            if (_nuages != null) _nuages._wind = _ventOrig;
        }

        // Arrêt : couleur et vent rendus au jeu.
        internal static void Arreter()
        {
            for (int n = 0; n < _nbPilotes; n++) _pilotes[n].Rendre();
            RendreVent();
            Oublier();
            _abandon = true;   // jusqu'au prochain Demarrer
        }

        // Changement de scène : le composant Clouds n'existe plus, mais le matériau (asset) survit : on lui rend sa couleur.
        internal static void Lacher() { Lacher(true); }

        static void Lacher(bool abandon)
        {
            for (int n = 0; n < _nbPilotes; n++) _pilotes[n].Rendre();
            _ventPilote = false;
            Oublier();
            if (abandon) _abandon = true;
        }

        static void Oublier()
        {
            for (int n = 0; n < _pilotes.Length; n++) _pilotes[n].Oublier();
            _nbPilotes = 0;
            _nuages = null;
            _couleurs = null;
            _trouves = false;
            _ventPilote = false;
            _prochainVent = 0f;
        }
    }
}

// 0.1.2 : comportement d'un pont-levis ou d'une herse posé (voir Passages.cs pour l'ensemble).
//
// États (Porte d'origine, en mode manuel) :
//   pont-levis abaissé = porte ouverte, non verrouillée ; relevé = porte fermée et verrouillée ;
//   herse levée = porte ouverte ; baissée = porte fermée et verrouillée.
// Hôte : ordre reçu par Ordre() (prefix de Porte.locked). Fermer : attente au plus AttenteLibre (5 s pour la herse)
// qu'aucun allié ne soit sur le tablier ou sous la herse, puis verrou + fermeture. Abaisser le pont : verrou levé
// (le tablier descend), porte ouverte au bout de DureeManoeuvre (tablier praticable seulement une fois posé).
// Les deux machines : cases du tablier retirées de la surface praticable tant que la porte n'est pas ouverte ;
// apparence animée d'après l'état synchronisé (_locked, _doorState) : l'invité voit la manœuvre en même temps.
// Aucun travail au repos hors une comparaison par image et un contrôle des cases par seconde.
using System;
using Brix.Engine;
using Brix.Game;
using Brix.Game.Components.Volumes;
using Brix.Legacy;
using Brix.Pathfinding.Test;
using UnityEngine;

namespace CastleStoryRework.Logistique
{
    public class PontLevisCsr : PassageCsr { public override bool EstPont { get { return true; } } }
    public class HerseCsr : PassageCsr { public override bool EstPont { get { return false; } } }

    public abstract class PassageCsr : MonoBehaviour
    {
        public abstract bool EstPont { get; }

        static readonly Func<IVolume, GameObject, bool> _allie = (v, go) => v != null && v.GameObject != null && Affiliation.IsAllied(go, v.GameObject);

        internal Porte porte;
        IVolume _vol;
        bool _init, _ouvertPrec, _retirees;
        float _depuis, _prochainControle;
        XYZ[] _tablier = new XYZ[0];     // cases du tablier (monde) ; vide pour la herse
        XYZ[] _attente = new XYZ[0];     // cases où un allié retarde la fermeture
        // ordre en cours chez l'hôte
        bool _fermer;
        float _fermerDepuis, _prochainTest, _ouvrirA = -1f;
        // apparence
        Transform _tablierT, _grilleT;
        float _etat = -1f;               // 0 = ouvert (pont abaissé, herse levée), 1 = fermé
        Quaternion _rotLeve = Quaternion.identity;
        float _hauteurGrille;

        GeoPassage Geo { get { return EstPont ? Passages.GeoPont : Passages.GeoHerse; } }

        void OnEnable()
        {
            _init = false; _fermer = false; _ouvrirA = -1f; _retirees = false; _etat = -1f;
            _depuis = Time.time;
            _tablier = new XYZ[0]; _attente = new XYZ[0];
        }

        // Ordre de l'hôte : fermer = relever le pont / baisser la herse
        internal void Ordre(bool fermer)
        {
            if (porte == null) porte = GetComponent<Porte>();
            if (porte == null) return;
            if (!Passages.Actif) { fermer = false; }
            if (fermer)
            {
                _ouvrirA = -1f;
                if (porte.locked && !porte.IsOpen()) { _fermer = false; return; }
                _fermer = true;
                _fermerDepuis = Time.time;
                _prochainTest = 0f;
                Plugin.Log.LogInfo("[Passages] " + Nom() + " : ordre « " + (EstPont ? "lever le pont" : "baisser la herse") + " » reçu.");
                return;
            }
            _fermer = false;
            if ((porte.IsOpen() && !porte.locked) || _ouvrirA >= 0f) return;
            porte.Network_locked = false;
            if (EstPont)
            {
                _ouvrirA = Time.time + Mathf.Clamp(Plugin.PassagesDuree.Value, 2f, 30f);
                Plugin.Log.LogInfo("[Passages] " + Nom() + " : abaissement en cours (" + Plugin.PassagesDuree.Value.ToString("0.#") + " s).");
            }
            else
            {
                porte.ForceOpen();
                Plugin.Log.LogInfo("[Passages] " + Nom() + " : levée.");
            }
        }

        // ordre en attente ou porte verrouillée : libellé de la roue
        internal bool VeutFerme { get { return porte != null && (porte.locked || _fermer); } }

        string Nom() { return (EstPont ? "Pont-levis " : "Herse ") + GetInstanceID(); }

        void Update()
        {
            if (!_init)
            {
                if (Time.time - _depuis < 0.5f) return;
                Initialiser();
                if (!_init) return;
            }
            bool serveur = porte.isServer;
            if (serveur) Hote();

            // cases du tablier : tout de suite au changement d'état, puis contrôle toutes les secondes
            bool ouvert = porte.IsOpen();
            if (ouvert != _ouvertPrec || Time.time >= _prochainControle)
            {
                _ouvertPrec = ouvert;
                _prochainControle = Time.time + 1f;
                Cases(ouvert);
            }
            Animer();
        }

        void Initialiser()
        {
            porte = GetComponent<Porte>();
            _vol = GetComponent<IVolume>();
            if (porte == null || _vol == null || !_vol.Registered || Geo == null) return;
            _init = true;
            Passages.Manuel(porte);
            CalculerCases();
            _tablierT = transform.Find("CsrTablier");
            _grilleT = transform.Find("CsrGrille");
            GeoPassage g = Geo;
            if (EstPont) _rotLeve = Quaternion.FromToRotation(g.DirProfondeur, Vector3.up);
            _hauteurGrille = (g.Y1 - g.Y0 + 1) * 0.9f;
            if (porte.isServer)
            {
                // état non sauvegardé : pont abaissé, herse levée (jamais coincé fermé)
                porte.Network_locked = false;
                porte.ForceOpen();
            }
            _ouvertPrec = porte.IsOpen();
            Cases(_ouvertPrec);
            _etat = Cible();
            Poser();
            Plugin.Log.LogInfo("[Passages] " + Nom() + " : prêt (" + (porte.isServer ? "hôte" : "invité") + ", " + (EstPont ? "abaissé, " + _tablier.Length + " case(s) de tablier" : "levée") + ").");
        }

        // cases en coordonnées monde : volume inscrit, cases walkable qui ne sont pas des obstacles
        void CalculerCases()
        {
            var obst = new System.Collections.Generic.HashSet<XYZ>();
            foreach (XYZ c in _vol.obstacles) obst.Add(c);
            var tab = new System.Collections.Generic.List<XYZ>();
            if (EstPont)
                foreach (XYZ c in _vol.GetCases(VPropertyMask.walkable)) if (!obst.Contains(c)) tab.Add(c);
            _tablier = tab.ToArray();
            var att = new System.Collections.Generic.List<XYZ>(tab);
            foreach (XYZ c in obst) att.Add(c);
            _attente = att.ToArray();
            if (EstPont && _tablier.Length != (Geo.W1 - Geo.W0 + 1) * Passages.LongueurTablier)
                Plugin.Log.LogWarning("[Passages] " + Nom() + " : " + _tablier.Length + " case(s) de tablier trouvée(s), " + (Geo.W1 - Geo.W0 + 1) * Passages.LongueurTablier + " attendue(s).");
        }

        void Cases(bool ouvert)
        {
            if (_tablier.Length == 0) return;
            TestPathfinding tp = TestPathfinding.Instance;
            if (tp == null || _vol == null) return;
            if (!ouvert)
            {
                for (int i = 0; i < _tablier.Length; i++)
                    if (tp.WalkableVolumeVoxels.Remove(_tablier[i])) tp.DirtyVoxels.Add(_tablier[i]);
                _retirees = true;
            }
            else if (_retirees && _vol.Registered)
            {
                for (int i = 0; i < _tablier.Length; i++)
                    if (tp.WalkableVolumeVoxels.Add(_tablier[i])) tp.DirtyVoxels.Add(_tablier[i]);
                _retirees = false;
            }
        }

        void Hote()
        {
            if (!Passages.Actif)
            {
                _fermer = false;
                _ouvrirA = -1f;   // abaissement en cours annulé : le pont s'ouvre tout de suite
                if (porte.locked) porte.Network_locked = false;
                if (!porte.IsOpen()) porte.ForceOpen();
                return;
            }
            float now = Time.time;
            if (_ouvrirA >= 0f && now >= _ouvrirA)
            {
                _ouvrirA = -1f;
                porte.ForceOpen();
                Plugin.Log.LogInfo("[Passages] " + Nom() + " : abaissé (" + _tablier.Length + " cases).");
            }
            if (!_fermer || now < _prochainTest) return;
            _prochainTest = now + 0.5f;
            float max = Mathf.Clamp(Plugin.PassagesAttente.Value, 0f, 30f);
            if (!EstPont) max = Mathf.Min(max, 5f);
            bool attendu = now - _fermerDepuis >= max;
            if (!attendu && AllieDessus()) return;
            _fermer = false;
            porte.Network_locked = true;
            porte.ForceClose();
            Plugin.Log.LogInfo("[Passages] " + Nom() + " : " + (EstPont ? "relevé (" + _tablier.Length + " cases)" : "baissée") + (attendu && max > 0f ? " (attente de " + max.ToString("0") + " s écoulée)" : "") + ".");
        }

        bool AllieDessus()
        {
            GameObject go = gameObject;
            for (int i = 0; i < _attente.Length; i++)
            {
                XYZ c = _attente[i];
                if (VolumeRegistry.HasVolumesWithPropertyAt(c, VProperty.character, _allie, go)) return true;
                if (VolumeRegistry.HasVolumesWithPropertyAt(new XYZ(c.x, c.y + 1, c.z), VProperty.character, _allie, go)) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- apparence
        // pont : relevé dès que le verrou est posé ; herse : baissée dès que la porte est fermée
        float Cible()
        {
            if (EstPont) return porte.locked ? 1f : 0f;
            return porte.IsOpen() ? 0f : 1f;
        }

        void Animer()
        {
            float cible = Cible();
            if (_etat == cible) return;
            float duree = EstPont ? Mathf.Clamp(Plugin.PassagesDuree.Value, 2f, 30f) : 1.5f;
            _etat = Mathf.MoveTowards(_etat, cible, Time.deltaTime / duree);
            Poser();
        }

        void Poser()
        {
            if (EstPont && _tablierT != null) _tablierT.localRotation = Quaternion.Slerp(Quaternion.identity, _rotLeve, _etat);
            if (!EstPont && _grilleT != null) _grilleT.localPosition = new Vector3(0f, (1f - _etat) * _hauteurGrille, 0f);
        }
    }
}

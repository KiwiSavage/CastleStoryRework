// Un volant (Voltron) piloté par l'hôte : machine à états sans recherche de chemin.
//
// Croisière : vole en ligne droite vers sa cible à AltitudeVol blocs au-dessus du sol (le plus haut entre la colonne
//   sous lui et celle 4 blocs devant ; un mur compte comme du sol), monte sur place si un voxel lui barre la route.
// Piqué : à 3 blocs (à l'horizontale) d'un Bricktron exposé, descend droit sur lui ; au contact, un coup de griffe
//   (dégâts du Corruptron), puis Remontée 3 s. Sur un bloc exposé : se pose dessus (état Posé).
// Posé : frappe le bloc toutes les 1,5 s (BlockBreaking du Corruptron × DegatsBlocs) ; repart s'il perd des PV
//   (attaqué) ou si un Bricktron exposé passe à portée.
// Sans cible : tourne autour de la balise du raid (cristal visé), à l'altitude de croisière.
// La Labor (IA du Corruptron) est désactivée pendant le vol et Locomotion4.BrixUpdate est sauté (Voltrons) ; la
// position passe par Locomotion4.SetPosition(forcé), que le transform réseau du jeu réplique aux invités.
using System;
using Brix.Engine;
using Brix.Game.AI;
using Brix.Game.AI.Damage;
using UnityEngine;

namespace CastleStoryRework.Ennemis
{
    internal enum EtatVol { Croisiere, Pique, Remontee, Pose }

    internal sealed class Volant
    {
        internal GameObject Go;
        internal Transform Trf;
        internal Labor Labor;
        internal Locomotion4 Loco;
        internal DamageReceiver Pv;
        internal Vector3 Balise;
        internal float PvMax;                    // PV max réduits, réimposés une fois par seconde
        internal int ImageEnregistrement;        // Time.frameCount à l'enregistrement : la Labor est coupée 2 images après
        internal GameObject Cristal;            // null après un rechargement : la balise suffit

        internal EtatVol Etat;
        float _finEtat, _prochainCiblage, _prochainSol, _prochainCoup, _debutPique;
        float _solIci, _solDevant;
        float _pvAuPose, _angle, _phase;
        GameObject _unite;                       // Bricktron visé
        bool _aBloc, _versCristal;
        XYZ _bloc;

        const float RayonPique = 3f, Contact = 1.5f, DureeRemontee = 3f, IntervalleCoup = 1.5f, DureeMaxPique = 4f;
        const float RayonTour = 8f;

        internal Volant(GameObject go, Labor labor, Locomotion4 loco, DamageReceiver pv, Vector3 balise, GameObject cristal)
        {
            Go = go; Trf = go.transform; Labor = labor; Loco = loco; Pv = pv; Balise = balise; Cristal = cristal;
            _phase = UnityEngine.Random.value * 6.28f;
            _angle = UnityEngine.Random.value * 6.28f;
            _solIci = _solDevant = Trf.position.y;
        }

        internal void Liberer()
        {
            if (_aBloc) { Cibles.Liberer(_bloc); _aBloc = false; }
            _unite = null;
        }

        // ---------- une image (hôte) ----------

        internal void Tick(float t, float dt)
        {
            if (dt <= 0f) return;                                  // jeu en pause
            if (Labor != null && Labor.enabled && Time.frameCount >= ImageEnregistrement + 2) Labor.enabled = false;
            Vector3 pos = Trf.position;

            if (t >= _prochainCiblage && Etat != EtatVol.Pique) { _prochainCiblage = t + 1f; if (Voltrons.ImposerPV(this)) _pvAuPose = Pv.CurrentHP; Cibler(pos); }

            switch (Etat)
            {
                case EtatVol.Pose: Pose(t, pos); return;
                case EtatVol.Pique: Pique(t, dt, pos); return;
                case EtatVol.Remontee:
                    if (t >= _finEtat) Etat = EtatVol.Croisiere;
                    break;
            }
            Croisiere(t, dt, pos);
        }

        void Cibler(Vector3 pos)
        {
            if (Etat == EtatVol.Pose)
            {
                // posé : seul un Bricktron exposé le fait repartir
                GameObject u = Cibles.Bricktron(Labor, Plugin.RayonCible.Value);
                if (u != null) { Decoller(0.5f); _unite = u; }
                return;
            }
            GameObject b = Cibles.Bricktron(Labor, Plugin.RayonCible.Value);
            if (b != null) { if (_aBloc) { Cibles.Liberer(_bloc); _aBloc = false; } _unite = b; _versCristal = false; return; }
            _unite = null;
            if (Plugin.DegatsBlocs.Value > 0f)
            {
                if (_aBloc && Voxel.IsBlock(_bloc)) return;
                if (_aBloc) { Cibles.Liberer(_bloc); _aBloc = false; }
                XYZ x;
                if (Cibles.Bloc(Balise, out x)) { _bloc = x; _aBloc = true; Cibles.Reserver(x); _versCristal = false; return; }
            }
            else if (_aBloc) { Cibles.Liberer(_bloc); _aBloc = false; }
            _versCristal = Cristal != null && Cristal.activeInHierarchy;
        }

        // ---------- croisière ----------

        void Croisiere(float t, float dt, Vector3 pos)
        {
            Vector3 cible;
            if (_unite != null && _unite.activeInHierarchy) cible = _unite.transform.position;
            else if (_aBloc) cible = _bloc.ToVector3() + Vector3.up * 0.5f;
            else if (_versCristal && Cristal != null) cible = Cristal.transform.position;
            else
            {
                // tour autour de la balise
                _angle += dt * Plugin.VitesseVol.Value / RayonTour;
                cible = Balise + new Vector3(Mathf.Cos(_angle), 0f, Mathf.Sin(_angle)) * RayonTour;
            }

            Vector3 h = new Vector3(cible.x - pos.x, 0f, cible.z - pos.z);
            float dh = h.magnitude;
            Vector3 dir = dh > 0.01f ? h / dh : Trf.forward;

            if (t >= _prochainSol)
            {
                _prochainSol = t + 0.25f;
                _solIci = Sol(pos, _solIci);
                _solDevant = Sol(pos + dir * 4f, _solDevant);
            }
            float altitude = Mathf.Max(_solIci, _solDevant) + Plugin.AltitudeVol.Value + Mathf.Sin(t * 2.5f + _phase) * 0.4f;

            // proche de la cible : piqué (Bricktron, bloc, cristal) ; sauf en Remontée
            if (Etat == EtatVol.Croisiere && dh < RayonPique && (_unite != null || _aBloc || _versCristal))
            {
                Etat = EtatVol.Pique; _debutPique = t;
                return;
            }

            float v = Plugin.VitesseVol.Value;
            float dy = Mathf.Clamp(altitude - pos.y, -v * dt, v * 1.5f * dt);
            Vector3 pas = dir * Mathf.Min(v * dt, dh);
            bool devant = Bloque(pos + dir * 0.9f);
            if (devant) { pas = Vector3.zero; dy = Mathf.Max(dy, v * dt); }   // obstacle devant : monter sur place
            Vector3 suivant = pos + pas + Vector3.up * dy;
            if (Bloque(suivant)) suivant = devant ? pos - dir * (v * dt) : pos + pas;   // plafond : reculer ou avancer sans monter
            if (Bloque(suivant)) suivant = pos;
            Deplacer(suivant, dir);
        }

        // ---------- piqué ----------

        void Pique(float t, float dt, Vector3 pos)
        {
            Vector3 cible;
            bool surBloc = false;
            if (_unite != null && _unite.activeInHierarchy)
            {
                if (Cibles.SousToit(_unite.transform.position)) { _unite = null; Decoller(1f); return; }   // s'est abrité
                cible = _unite.transform.position + Vector3.up;
            }
            else if (_aBloc)
            {
                if (!Voxel.IsBlock(_bloc)) { Cibles.Liberer(_bloc); _aBloc = false; Decoller(1f); return; }
                cible = _bloc.ToVector3() + Vector3.up * 0.5f;
                surBloc = true;
            }
            else if (_versCristal && Cristal != null) cible = Cristal.transform.position + Vector3.up;
            else { Decoller(0.5f); return; }

            if (t - _debutPique > DureeMaxPique) { Decoller(DureeRemontee); return; }
            Vector3 d = cible - pos;
            float dist = d.magnitude;
            if (surBloc && dist < 0.3f)
            {
                Deplacer(cible, Trf.forward);
                Etat = EtatVol.Pose; _pvAuPose = Pv.CurrentHP; _prochainCoup = t + 0.5f;
                return;
            }
            if (!surBloc && dist < Contact)
            {
                Frapper(_unite != null ? _unite : Cristal, cible);
                Decoller(DureeRemontee);
                return;
            }
            Vector3 dir = d / dist;
            Vector3 suivant = pos + dir * Mathf.Min(Plugin.VitesseVol.Value * 1.5f * dt, dist);
            if (Bloque(suivant) && !(surBloc && XYZ.FromVector3(suivant) == _bloc)) { Decoller(1f); return; }   // jamais à travers le terrain
            Vector3 hz = new Vector3(dir.x, 0f, dir.z);
            Deplacer(suivant, hz.sqrMagnitude > 0.0001f ? hz.normalized : Trf.forward);
        }

        // ---------- posé ----------

        void Pose(float t, Vector3 pos)
        {
            if (!_aBloc || !Voxel.IsBlock(_bloc)) { if (_aBloc) { Cibles.Liberer(_bloc); _aBloc = false; } Decoller(1f); return; }
            if (Pv.CurrentHP < _pvAuPose - 0.01f) { Decoller(DureeRemontee); return; }        // attaqué : repart
            if (t < _prochainCoup) return;
            _prochainCoup = t + IntervalleCoup;
            try
            {
                IBlockData bd = Voxel.GetBlockData(_bloc);
                if (bd == null || bd.IsNull || bd.DamageReceiver == null) { Cibles.Liberer(_bloc); _aBloc = false; Decoller(1f); return; }
                float degats = Labor.Profession.BlockBreaking * Plugin.DegatsBlocs.Value;
                if (degats <= 0f) { Decoller(1f); return; }
                bd.DamageReceiver.ReceiveAttack(degats, DamageType.Siege, DamageReaction.Ignored, _bloc.ToVector3(), Vector3.zero, 0f, Go);
            }
            catch (Exception e) { Voltrons.Avertir("coup sur un bloc", e); Decoller(1f); }
        }

        // ---------- outils ----------

        void Decoller(float duree)
        {
            Etat = EtatVol.Remontee;
            _finEtat = Time.time + duree;
            _prochainCiblage = Time.time + duree;
        }

        void Frapper(GameObject cible, Vector3 contact)
        {
            if (cible == null) return;
            try
            {
                IDamageReceiver dr = cible.GetComponent<DamageReceiver>();
                if (dr == null) dr = cible.GetComponentInChildren<DamageReceiver>();
                if (dr == null || dr.CurrentHP <= 0f) return;
                float degats = Labor.Profession.MeleeDamage;
                Vector3 force = (cible.transform.position - Trf.position).normalized * 2f;
                dr.ReceiveAttack(degats, DamageType.Melee, DamageReaction.Twitch, contact, force, 0f, Go);
                Voltrons.Coups++;
            }
            catch (Exception e) { Voltrons.Avertir("coup de griffe", e); }
        }

        void Deplacer(Vector3 p, Vector3 dir)
        {
            if (dir.sqrMagnitude > 0.0001f) Trf.rotation = Quaternion.LookRotation(dir, Vector3.up);
            try { if (Loco != null) { Loco.SetPosition(p, true); return; } }
            catch { }
            Trf.position = p;
        }

        // voxel occupé à hauteur du corps (pieds et tête)
        static bool Bloque(Vector3 p)
        {
            XYZ x = XYZ.FromVector3(p + Vector3.up * 0.5f);
            return Voxel.IsNonEmpty(x) || Voxel.IsNonEmpty(new XYZ(x.x, x.y + 1, x.z));
        }

        // Hauteur du dessus du voxel non vide le plus haut de la colonne (bloc, mur ou terrain), entre 15 blocs
        // au-dessus et 40 au-dessous ; colonne vide (vide entre les îles) : hauteur précédente gardée.
        static float Sol(Vector3 p, float precedent)
        {
            XYZ c = XYZ.FromVector3(p);
            for (int y = c.y + 15; y >= c.y - 40; y--)
                if (Voxel.IsNonEmpty(new XYZ(c.x, y, c.z))) return y + 0.5f;
            return precedent;
        }
    }
}

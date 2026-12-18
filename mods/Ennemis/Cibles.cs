// Cibles des volants : règle des toits, Bricktrons exposés, blocs exposés du sommet autour de la balise du raid.
//
// - Toit : un Bricktron est protégé s'il y a un voxel non vide (bloc ou terrain) à 7 blocs au plus au-dessus de ses
//   pieds (fiche : « bloc plein au-dessus, à 6 blocs maximum » ; on compte depuis le voxel des pieds). Les toits
//   protègent totalement : un Bricktron protégé n'est jamais visé (décision du 16/12, docs/QUESTIONS.md).
// - Bricktrons : GetClosestEnemies(RayonCible) de la Labor du volant (ennemis de sa faction, du plus proche au plus
//   loin) ; un Bricktron isolé (aucun autre ennemi à 4 blocs) est préféré.
// - Blocs du sommet : balayage par colonnes autour de la balise, étalé sur plusieurs images (BalayageParImage
//   colonnes par image), relancé toutes les 4 s. Dans chaque colonne, en descendant depuis le ciel, le premier voxel
//   non vide : s'il est posé par un joueur (Voxel.IsBlock) et pas invincible, c'est un bloc exposé (rien au-dessus,
//   donc ni plafond ni toit sur la case où le volant se pose).
using System;
using System.Collections.Generic;
using Brix.Engine;
using Brix.Game.AI;
using UnityEngine;

namespace CastleStoryRework.Ennemis
{
    internal static class Cibles
    {
        const int HauteurToit = 7;              // voxels vérifiés au-dessus des pieds
        const float DistanceIsole = 4f;
        const int BalayageParImage = 48;        // colonnes par image et par balise
        const float RelanceBalayage = 4f;
        const int HautBalayage = 30, BasBalayage = 12;
        const int MaxBlocs = 256;

        // ---------- toits ----------

        internal static bool SousToit(Vector3 pieds)
        {
            XYZ p = XYZ.FromVector3(pieds + Vector3.up * 0.5f);
            for (int dy = 1; dy <= HauteurToit; dy++)
                if (Voxel.IsNonEmpty(new XYZ(p.x, p.y + dy, p.z))) return true;
            return false;
        }

        // ---------- Bricktrons exposés ----------

        static readonly List<GameObject> _bricktrons = new List<GameObject>(32);

        // Meilleur Bricktron exposé autour du volant (null si aucun). Appelé au plus une fois par seconde et par volant.
        internal static GameObject Bricktron(Labor volant, int rayon)
        {
            _bricktrons.Clear();
            try
            {
                foreach (GameObject e in volant.GetClosestEnemies(rayon).ToList())
                {
                    if (e == null || !e.activeInHierarchy) continue;
                    Labor l = e.GetComponent<Labor>();
                    if (l == null || l.Profession == null || l.Profession.IsCorruptron()) continue;
                    var dr = e.GetComponent<Brix.Game.AI.Damage.DamageReceiver>();
                    if (dr == null || dr.CurrentHP <= 0f) continue;
                    _bricktrons.Add(e);
                }
            }
            catch { return null; }
            GameObject premier = null;
            for (int i = 0; i < _bricktrons.Count; i++)
            {
                GameObject b = _bricktrons[i];
                Vector3 p = b.transform.position;
                if (SousToit(p)) continue;
                if (premier == null) premier = b;
                bool isole = true;
                for (int j = 0; j < _bricktrons.Count; j++)
                {
                    if (j == i) continue;
                    if ((_bricktrons[j].transform.position - p).sqrMagnitude < DistanceIsole * DistanceIsole) { isole = false; break; }
                }
                if (isole) { _bricktrons.Clear(); return b; }   // le plus proche des isolés
            }
            _bricktrons.Clear();
            return premier;                                     // sinon le plus proche des exposés
        }

        // ---------- blocs exposés du sommet ----------

        sealed class Balayage
        {
            public XYZ Centre;
            public int Rayon;
            public List<XYZ> Prets = new List<XYZ>(MaxBlocs), EnCours = new List<XYZ>(MaxBlocs);
            public int Colonne;                 // prochaine colonne à balayer (index dans le carré)
            public float Relance;               // heure de la prochaine relance (balayage terminé)
            public float DerniereDemande;
            public bool Termine;
        }

        static readonly List<Balayage> _balayages = new List<Balayage>(4);
        static readonly HashSet<XYZ> _reserves = new HashSet<XYZ>();

        static Balayage Trouver(XYZ centre)
        {
            for (int i = 0; i < _balayages.Count; i++)
                if (_balayages[i].Centre == centre) return _balayages[i];
            return null;
        }

        // Bloc exposé le plus proche de la balise, non réservé par un autre volant si possible. false si aucun connu.
        internal static bool Bloc(Vector3 balise, out XYZ bloc)
        {
            bloc = default(XYZ);
            XYZ c = XYZ.FromVector3(balise);
            Balayage b = Trouver(c);
            if (b == null)
            {
                b = new Balayage { Centre = c, Rayon = Mathf.Clamp(Plugin.RayonCible.Value, 4, 20) };
                _balayages.Add(b);
            }
            b.DerniereDemande = Time.time;
            float meilleur = float.MaxValue, meilleurReserve = float.MaxValue;
            bool trouve = false, trouveReserve = false;
            XYZ reserve = default(XYZ);
            for (int i = 0; i < b.Prets.Count; i++)
            {
                XYZ x = b.Prets[i];
                if (!Voxel.IsBlock(x)) continue;
                float d = (x.ToVector3() - balise).sqrMagnitude;
                if (_reserves.Contains(x)) { if (d < meilleurReserve) { meilleurReserve = d; reserve = x; trouveReserve = true; } }
                else if (d < meilleur) { meilleur = d; bloc = x; trouve = true; }
            }
            if (!trouve && trouveReserve) { bloc = reserve; trouve = true; }
            return trouve;
        }

        internal static void Reserver(XYZ x) { _reserves.Add(x); }
        internal static void Liberer(XYZ x) { _reserves.Remove(x); }

        internal static void Vider()
        {
            _balayages.Clear();
            _reserves.Clear();
            _bricktrons.Clear();
        }

        // Une image de balayage pour chaque balise demandée récemment (sans demande depuis 30 s : oubliée).
        internal static void Tick()
        {
            float t = Time.time;
            for (int i = _balayages.Count - 1; i >= 0; i--)
            {
                Balayage b = _balayages[i];
                if (t - b.DerniereDemande > 30f) { _balayages.RemoveAt(i); continue; }
                if (b.Termine)
                {
                    if (t < b.Relance) continue;
                    b.Termine = false; b.Colonne = 0; b.EnCours.Clear();
                }
                int cote = 2 * b.Rayon + 1, total = cote * cote;
                int fin = Math.Min(total, b.Colonne + BalayageParImage);
                for (; b.Colonne < fin; b.Colonne++)
                {
                    int dx = b.Colonne % cote - b.Rayon, dz = b.Colonne / cote - b.Rayon;
                    if (dx * dx + dz * dz > b.Rayon * b.Rayon) continue;
                    if (b.EnCours.Count >= MaxBlocs) break;
                    Colonne(b, b.Centre.x + dx, b.Centre.z + dz);
                }
                if (b.Colonne >= total || b.EnCours.Count >= MaxBlocs)
                {
                    List<XYZ> l = b.Prets; b.Prets = b.EnCours; b.EnCours = l; b.EnCours.Clear();
                    b.Termine = true; b.Relance = t + RelanceBalayage;
                }
            }
        }

        static void Colonne(Balayage b, int x, int z)
        {
            int haut = b.Centre.y + HautBalayage, bas = b.Centre.y - BasBalayage;
            if (Voxel.IsNonEmpty(new XYZ(x, haut, z))) return;      // colonne sous un relief : pas de ciel
            for (int y = haut - 1; y >= bas; y--)
            {
                XYZ p = new XYZ(x, y, z);
                if (!Voxel.IsNonEmpty(p)) continue;
                if (Voxel.IsBlock(p) && !Voxel.IsInvincible(p)) b.EnCours.Add(p);
                return;                                             // premier voxel non vide : bloc exposé ou terrain
            }
        }
    }
}

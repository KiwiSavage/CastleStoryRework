// Socle des variantes d'outils et de sacs de la garde-robe (lot A de docs/design/apparence-outils-sacs.md, issue #65 ;
// les variantes elles-mêmes, débloquées avec des points, sont le lot D, § 3.7).
//  - Aucun style par défaut (décision du 20/12/2026) : sans variante attribuée, un Bricktron garde ses outils et son sac du
//    jeu d'origine, sans teinte ni corde. Pour l'instant aucune variante n'est attribuée : la passe ne fait que le relevé.
//  - Une variante (VarianteOutils : teinte des outils, teinte du sac, corde) s'attribue par Bricktron (Attribuer) ; elle
//    n'agit que si la garde-robe est active (Activer), là où elle est proposée (Sources.ModeAutorise) et seulement sur
//    les Bricktrons de la faction du joueur local (Apparence.Miens) : un spectateur ne voit rien changer.
//  - Objets concernés : instances d'origine de Accessories.Axe / Pick / Hammer / Bag tenues dans une prise du Toolbag
//    (reconnues par FactoryImprint.AssetKey). Armes, objets de métier, Held* et clones (CsrHacheFer… de Logistics)
//    ne sont jamais touchés.
//  - Rendu : instance par instance, les sharedMaterials sont remplacés par des variantes teintées partagées
//    (Fabrique.MateriauVariante de l'IA, copiées une fois et gardées en cache) ; les matériaux d'origine sont gardés
//    et remis quand l'objet quitte la main du Bricktron, change de faction ou de variante, repart dans la réserve
//    d'objets du jeu (GameObjectBeforeReleasedSignal) ou quand la garde-robe est coupée. Jamais renderer.material
//    (copie par instance), rien dans la sauvegarde, rien sur le réseau.
//  - Corde (variante qui la demande) : « CsrHabillageCorde », copie réduite du maillage de Accessories.HeldRope, enfant
//    purement visuel du sac ; pose encore à revoir (premier essai : au milieu du dos).
//  - Détection : passe toutes les 0,5 s, seulement si une variante est attribuée (limite connue : un objet changé de main
//    garde l'ancienne apparence 0,5 s au plus), sans allocation une fois les objets connus (aucun patch du Toolbag, qui
//    n'est pas décompilé ; marche aussi chez un invité).
//  - Relevé (critère 84) : une ligne au journal par modèle (shader, propriétés de couleur et de texture) pour les
//    outils, le sac, la corde et les clones de Logistics (décision du lot C sur OutilsAmeliores.Teinter).
using System;
using System.Collections.Generic;
using Brix.Game;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Lifecycle.Pooling;
using Brix.External.Factories;
using CastleStoryRework.AI;
using UnityEngine;
using UnityEngine.Rendering;

namespace CastleStoryRework.Garderobe
{
    /// <summary>Variante d'outils et de sac de la garde-robe (lot D) : teintes multiplicatives et corde au col du sac.</summary>
    internal sealed class VarianteOutils
    {
        public readonly string Nom;
        public readonly Color TeinteOutil, TeinteSac;
        public readonly bool Corde;

        public VarianteOutils(string nom, Color teinteOutil, Color teinteSac, bool corde)
        {
            Nom = nom; TeinteOutil = teinteOutil; TeinteSac = teinteSac; Corde = corde;
        }
    }

    internal static class OutilsSacs
    {
        const float Intervalle = 0.5f;
        const int GenreSac = 3;
        const string NomCorde = "CsrHabillageCorde";
        static readonly string[] NomsGenres = { "Axe", "Pick", "Hammer", "Bag" };
        static readonly string[] NomsFr = { "hache", "pioche", "marteau", "sac" };
        static readonly Slot[] Emplacements =
            { Slot.RightHand, Slot.LeftHand, Slot.Back, Slot.Head, Slot.Neck, Slot.Front, Slot.RightFoot, Slot.LeftFoot };

        /// <summary>Un objet du jeu (instance de la réserve) déjà vu : ses rendus, ses matériaux d'origine et variantes.</summary>
        sealed class Fiche
        {
            public GameObject Objet;
            public int Id, Genre;
            public Renderer[] Rendus;
            public Material[][] Origines, Variantes;
            public GameObject Corde;
            public Renderer RenduCorde, RenduSac;
            public bool Actif;
            public Labor Porteur;
            public Slot Place;
            public VarianteOutils Variante; // celle des matériaux de Variantes
        }

        // variantes attribuées, par Bricktron (id d'instance du Labor) ; vide tant que le lot D n'existe pas
        static readonly Dictionary<int, VarianteOutils> _attributions = new Dictionary<int, VarianteOutils>();

        static readonly Dictionary<int, int> _genres = new Dictionary<int, int>();      // id d'instance → genre (-1 = ignoré)
        static readonly Dictionary<int, Fiche> _fiches = new Dictionary<int, Fiche>();
        static readonly List<Fiche> _actifs = new List<Fiche>();
        static readonly bool[] _premiers = new bool[4];
        static float _prochain;
        static int _niveau;
        static IObjectPoolSingleton _reserve;
        static Mesh _cordeMaillage;
        static Material _cordeMateriau;
        static bool _cordeCherchee;

        static bool Effectif
        {
            // les variantes suivent la garde-robe : pas là où elle n'est pas proposée (tutoriel, éditeur…)
            get { return _attributions.Count > 0 && Plugin.Activer.Value && Sources.ModeAutorise; }
        }

        /// <summary>Attribue une variante à un Bricktron (null : retour à l'apparence d'origine). Prise en compte à la
        /// passe suivante.</summary>
        internal static void Attribuer(Labor l, VarianteOutils v)
        {
            if (l == null) return;
            if (v == null) _attributions.Remove(l.GetInstanceID());
            else _attributions[l.GetInstanceID()] = v;
            _prochain = 0f;
        }

        static VarianteOutils VariantePour(Labor l)
        {
            VarianteOutils v;
            return l != null && _attributions.TryGetValue(l.GetInstanceID(), out v) ? v : null;
        }

        /// <summary>Activer changé : passe immédiate (habillage ou retour à l'origine).</summary>
        internal static void ReglageChange()
        {
            _prochain = 0f;
            if (!Effectif && _actifs.Count > 0)
            {
                int n = _actifs.Count;
                ToutRemettre();
                Plugin.Log.LogInfo("[Garde-robe] variantes des outils et sacs : " + n + " objet(s) remis à l'apparence d'origine.");
            }
        }

        // ------------------------------------------------------------------ boucle
        internal static void Tick()
        {
            float maintenant = Time.realtimeSinceStartup;
            if (maintenant < _prochain) return;
            _prochain = maintenant + Intervalle;

            Releve();
            // aucune variante attribuée et rien d'habillé : rien à faire (cas actuel, sans lot D)
            if (_attributions.Count == 0 && _actifs.Count == 0) return;

            if (!Sources.NiveauPret || Sources.NumeroNiveau != _niveau)
            {
                if (_niveau != 0) Vider();
                if (!Sources.NiveauPret) return;
                _niveau = Sources.NumeroNiveau;
            }
            Brancher();

            bool effectif = Effectif;
            // 1) objets habillés : toujours tenus par un Bricktron à soi, au même emplacement ?
            for (int k = _actifs.Count - 1; k >= 0; k--)
            {
                Fiche f = _actifs[k];
                try
                {
                    if (f.Objet == null) { _actifs.RemoveAt(k); _fiches.Remove(f.Id); f.Actif = false; continue; }
                    Labor l = f.Porteur;
                    if (!effectif || !Apparence.EstAMoi(l) || l.toolbag == null || !ReferenceEquals(l.toolbag.ToolAt(f.Place), f.Objet)
                        || !ReferenceEquals(VariantePour(l), f.Variante))
                    {
                        _actifs.RemoveAt(k);
                        Remettre(f);
                        continue;
                    }
                    // brouillard de guerre : la corde suit le rendu du sac
                    if (f.RenduCorde != null && f.RenduSac != null && f.RenduCorde.enabled != f.RenduSac.enabled)
                        f.RenduCorde.enabled = f.RenduSac.enabled;
                }
                catch (Exception e)
                {
                    Signaler(1, "suivi d'un objet habillé", e);
                    if (k < _actifs.Count && ReferenceEquals(_actifs[k], f)) _actifs.RemoveAt(k);
                    try { Remettre(f); } catch { }
                }
            }
            if (!effectif) return;

            // 2) nouveaux objets tenus par ses Bricktrons
            IList<Labor> miens = Apparence.Miens;
            for (int i = 0; i < miens.Count; i++)
            {
                Labor l = miens[i];
                VarianteOutils v = VariantePour(l);
                if (v == null || !Apparence.EstAMoi(l)) continue;
                Toolbag tb = l.toolbag;
                if (tb == null) continue;
                for (int s = 0; s < Emplacements.Length; s++)
                {
                    try
                    {
                        GameObject go = tb.ToolAt(Emplacements[s]);
                        if (go == null) continue;
                        int id = go.GetInstanceID();
                        int genre = Genre(go, id);
                        if (genre < 0) continue;
                        Fiche f;
                        if (_fiches.TryGetValue(id, out f) && f.Actif) continue;
                        if (f == null || f.Objet == null) { f = Creer(go, id, genre, v); _fiches[id] = f; }
                        Habiller(f, l, Emplacements[s], v);
                    }
                    catch (Exception e) { Signaler(2, "habillage d'un objet", e); }
                }
            }
        }

        // genre de l'objet d'après sa clé de fabrique : seules les instances d'origine des quatre objets comptent
        static int Genre(GameObject go, int id)
        {
            int g;
            if (_genres.TryGetValue(id, out g)) return g;
            g = -1;
            FactoryImprint fi = go.GetComponent<FactoryImprint>();
            if (fi != null && fi.AssetKey.Factory == "Accessories")
            {
                string nom = fi.AssetKey.Name;
                for (int i = 0; i < NomsGenres.Length; i++) if (nom == NomsGenres[i]) { g = i; break; }
            }
            _genres[id] = g;
            return g;
        }

        static Fiche Creer(GameObject go, int id, int genre, VarianteOutils v)
        {
            var f = new Fiche { Objet = go, Id = id, Genre = genre, Variante = v };
            var liste = new List<Renderer>();
            Renderer[] tous = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < tous.Length; i++)
            {
                Renderer r = tous[i];
                if (r is ParticleSystemRenderer || r.name.StartsWith("Csr", StringComparison.Ordinal)) continue;
                liste.Add(r);
            }
            f.Rendus = liste.ToArray();
            f.Origines = new Material[f.Rendus.Length][];
            f.Variantes = new Material[f.Rendus.Length][];
            Preparer(f);
            return f;
        }

        // (re)calcule matériaux d'origine et variantes (une fois par instance, ou si le jeu a changé ses matériaux)
        static void Preparer(Fiche f)
        {
            Color teinte = f.Genre == GenreSac ? f.Variante.TeinteSac : f.Variante.TeinteOutil;
            for (int i = 0; i < f.Rendus.Length; i++)
            {
                Renderer r = f.Rendus[i];
                if (r == null) continue;
                Material[] orig = r.sharedMaterials;
                var vari = new Material[orig.Length];
                for (int m = 0; m < orig.Length; m++)
                    vari[m] = orig[m] != null ? Fabrique.MateriauVariante(orig[m], teinte, Color.clear) : null;
                f.Origines[i] = orig;
                f.Variantes[i] = vari;
            }
        }

        static void Habiller(Fiche f, Labor porteur, Slot place, VarianteOutils v)
        {
            // autre variante que celle des matériaux préparés : on recalcule
            if (!ReferenceEquals(f.Variante, v)) { f.Variante = v; Preparer(f); }
            // matériaux changés par le jeu depuis la dernière fois (ni l'origine ni la variante) : on recalcule
            for (int i = 0; i < f.Rendus.Length; i++)
            {
                Renderer r = f.Rendus[i];
                if (r == null || f.Origines[i] == null || f.Origines[i].Length == 0) continue;
                Material actuel = r.sharedMaterial;
                if (!ReferenceEquals(actuel, f.Origines[i][0]) && !ReferenceEquals(actuel, f.Variantes[i][0])) { Preparer(f); break; }
            }
            // suivi posé avec les matériaux : un objet teinté est toujours dans _actifs, donc toujours remis à l'origine
            f.Porteur = porteur;
            f.Place = place;
            f.Actif = true;
            _actifs.Add(f);
            for (int i = 0; i < f.Rendus.Length; i++)
                if (f.Rendus[i] != null && f.Variantes[i] != null) f.Rendus[i].sharedMaterials = f.Variantes[i];
            if (f.Genre == GenreSac && v.Corde)
            {
                try
                {
                    if (f.Corde == null) CreerCorde(f);
                    if (f.Corde != null)
                    {
                        f.Corde.SetActive(true);
                        if (f.RenduCorde != null && f.RenduSac != null)
                        {
                            f.RenduCorde.enabled = f.RenduSac.enabled;
                            f.RenduCorde.shadowCastingMode = f.RenduSac.shadowCastingMode;
                        }
                    }
                }
                catch (Exception e) { Signaler(4, "corde du sac", e); }
            }
            else if (f.Corde != null) f.Corde.SetActive(false);
            if (!_premiers[f.Genre])
            {
                _premiers[f.Genre] = true;
                Plugin.Log.LogInfo("[Garde-robe] variante « " + v.Nom + " » : premier objet « " + NomsFr[f.Genre] + " » habillé (" +
                    f.Rendus.Length + " rendu(s), emplacement " + place + (f.Genre == GenreSac ? (f.Corde != null && v.Corde ? ", corde ajoutée" : ", sans corde") : "") + ").");
            }
        }

        // une erreur par sorte n'est journalisée qu'une fois ; la passe continue avec l'objet suivant
        static int _signales;

        static void Signaler(int bit, string quoi, Exception e)
        {
            if ((_signales & bit) != 0) return;
            _signales |= bit;
            Plugin.Log.LogWarning("[Garde-robe] outils et sacs, " + quoi + " : " + e);
        }

        static void Remettre(Fiche f)
        {
            f.Actif = false;
            f.Porteur = null;
            if (f.Objet == null) return;
            for (int i = 0; i < f.Rendus.Length; i++)
                if (f.Rendus[i] != null && f.Origines[i] != null) f.Rendus[i].sharedMaterials = f.Origines[i];
            if (f.Corde != null) f.Corde.SetActive(false);
        }

        static void ToutRemettre()
        {
            for (int k = _actifs.Count - 1; k >= 0; k--) Remettre(_actifs[k]);
            _actifs.Clear();
        }

        // changement de niveau : objets d'origine remis (une instance de la réserve peut survivre), fiches oubliées
        static void Vider()
        {
            ToutRemettre();
            _fiches.Clear();
            _genres.Clear();
            _niveau = 0;
        }

        // ------------------------------------------------------------------ réserve d'objets du jeu
        static void Brancher()
        {
            IObjectPoolSingleton pool = ObjectPoolSingleton.Instance;
            if (pool == null || ReferenceEquals(pool, _reserve)) return;
            pool.GameObjectBeforeReleasedSignal.Connect(AvantLiberation);
            _reserve = pool;
        }

        // l'objet repart dans la réserve : il doit y revenir avec son apparence d'origine
        static void AvantLiberation(Factory.AssetKey cle, GameObject go)
        {
            try
            {
                if (go == null || _actifs.Count == 0) return;
                Fiche f;
                if (!_fiches.TryGetValue(go.GetInstanceID(), out f) || !f.Actif) return;
                Remettre(f);
                _actifs.Remove(f);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] libération d'un outil ou d'un sac : " + e.Message); }
        }

        // ------------------------------------------------------------------ corde du sac
        static void ChercherCorde()
        {
            if (_cordeCherchee) return;
            _cordeCherchee = true;
            try
            {
                GameObject prefab = Factory.Exist(Accessories.HeldRope) ? Factory.Peek(Accessories.HeldRope) : null;
                if (prefab == null) { Plugin.Log.LogWarning("[Garde-robe] Accessories.HeldRope absent : sac sans corde."); return; }
                MeshFilter[] mfs = prefab.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < mfs.Length && _cordeMaillage == null; i++)
                {
                    MeshRenderer mr = mfs[i].GetComponent<MeshRenderer>();
                    if (mfs[i].sharedMesh != null && mr != null) { _cordeMaillage = mfs[i].sharedMesh; _cordeMateriau = mr.sharedMaterial; }
                }
                if (_cordeMaillage == null)
                {
                    SkinnedMeshRenderer smr = prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
                    if (smr != null && smr.sharedMesh != null) { _cordeMaillage = smr.sharedMesh; _cordeMateriau = smr.sharedMaterial; }
                }
                if (_cordeMaillage == null) Plugin.Log.LogWarning("[Garde-robe] aucun maillage dans Accessories.HeldRope : sac sans corde.");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] corde du sac : " + e.Message); }
        }

        // corde nouée au col : posée en haut du sac (repère local de son maillage, y vers le haut supposé),
        // largeur ≈ 0,6 × celle du sac
        static void CreerCorde(Fiche f)
        {
            Renderer sac = null;
            for (int i = 0; i < f.Rendus.Length && sac == null; i++) if (f.Rendus[i] != null) sac = f.Rendus[i];
            if (sac == null) return;
            f.RenduSac = sac;
            Transform existante = sac.transform.Find(NomCorde); // instance de la réserve déjà habillée dans une partie précédente
            if (existante != null)
            {
                f.Corde = existante.gameObject;
                f.RenduCorde = f.Corde.GetComponent<Renderer>();
                return;
            }
            ChercherCorde();
            if (_cordeMaillage == null) return;
            // bornes locales du maillage du sac (repère du rendu, échelle du parent comprise) : indépendantes de la pose
            Mesh maillageSac = null;
            MeshFilter mfSac = sac.GetComponent<MeshFilter>();
            if (mfSac != null) maillageSac = mfSac.sharedMesh;
            else { var smrSac = sac as SkinnedMeshRenderer; if (smrSac != null) maillageSac = smrSac.sharedMesh; }
            if (maillageSac == null) return;
            Bounds b = maillageSac.bounds;
            Vector3 tc = _cordeMaillage.bounds.size;
            float tailleCorde = Mathf.Max(tc.x, Mathf.Max(tc.y, tc.z));
            float largeurSac = Mathf.Max(b.size.x, b.size.z);
            if (tailleCorde <= 0f || largeurSac <= 0f) return;
            var go = new GameObject(NomCorde);
            go.transform.SetParent(sac.transform, false);
            float echelle = 0.6f * largeurSac / tailleCorde;
            go.transform.localScale = new Vector3(echelle, echelle, echelle);
            // centre du maillage de la corde aligné sur le haut du sac (y local, un peu en dessous du bord)
            Vector3 haut = new Vector3(b.center.x, b.max.y - 0.15f * b.size.y, b.center.z);
            go.transform.localPosition = haut - _cordeMaillage.bounds.center * echelle;
            go.AddComponent<MeshFilter>().sharedMesh = _cordeMaillage;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _cordeMateriau;
            mr.shadowCastingMode = sac.shadowCastingMode;
            mr.receiveShadows = sac.receiveShadows;
            go.layer = sac.gameObject.layer;
            f.Corde = go;
            f.RenduCorde = mr;
        }

        // ------------------------------------------------------------------ relevé des matériaux (critère 84)
        static readonly Factory.AssetKey[] ClesReleve =
        {
            new Factory.AssetKey("Accessories", "Axe"), new Factory.AssetKey("Accessories", "Pick"),
            new Factory.AssetKey("Accessories", "Hammer"), new Factory.AssetKey("Accessories", "Bag"),
            new Factory.AssetKey("Accessories", "HeldRope"),
            // clones de Logistics (OutilsAmeliores) : pour décider si leur teinte par _Color agit (lot C)
            new Factory.AssetKey("Accessories", "CsrHacheFer"), new Factory.AssetKey("Accessories", "CsrPiocheFer"),
            new Factory.AssetKey("Accessories", "CsrMarteauFer"), new Factory.AssetKey("Accessories", "CsrHacheRenforcee"),
            new Factory.AssetKey("Accessories", "CsrPiocheRenforcee"), new Factory.AssetKey("Accessories", "CsrMarteauRenforce"),
        };
        static readonly bool[] _releves = new bool[ClesReleve.Length];
        static int _relevesRestants = ClesReleve.Length;
        static float _finReleve = -1f;

        // une ligne par modèle dès qu'il existe ; les clones absents (Logistics non installé) sont abandonnés 30 s
        // après le premier niveau chargé
        static void Releve()
        {
            if (_relevesRestants == 0) return;
            if (Sources.NiveauPret && _finReleve < 0f) _finReleve = Time.realtimeSinceStartup + 30f;
            if (_finReleve > 0f && Time.realtimeSinceStartup > _finReleve)
            {
                if (_relevesRestants > 0)
                    Plugin.Log.LogInfo("[Garde-robe] relevé des matériaux terminé (" + _relevesRestants + " modèle(s) absent(s), Logistics non installé ou sans outils améliorés).");
                _relevesRestants = 0;
                return;
            }
            for (int i = 0; i < ClesReleve.Length; i++)
            {
                if (_releves[i]) continue;
                Factory.AssetKey cle = ClesReleve[i];
                if (!Factory.Exist(cle)) continue;
                _releves[i] = true;
                _relevesRestants--;
                try
                {
                    GameObject prefab = Factory.Peek(cle);
                    Plugin.Log.LogInfo("[Garde-robe] relevé des matériaux " + cle.Factory + "." + cle.Name + " : " +
                        (prefab != null ? Fabrique.DecrireMateriaux(prefab) : "modèle absent"));
                }
                catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] relevé de " + cle.Name + " : " + e.Message); }
            }
        }
    }
}

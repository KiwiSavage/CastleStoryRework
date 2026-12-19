// Présentoir du râtelier pour le kit de mage (Magique 0.2.0, retour de l'utilisateur du 18/12) : « le mage s'est bien
// déséquipé, par contre, visuellement c'est l'équipement d'un mage de base qui s'affiche sur le râtelier ».
//
// Cause : le râtelier n'affiche pas les objets rangés (Recepteur.OnObjectTracked les désactive). Son prefab porte un
// RecepteurTracksDisplay dont chaque piste (RecepteurTracksDisplay.DisplayTrack) allume, selon les adjectifs du contenu, ses propres modèles
// (gos) : nos pièces, clones du bâton, de la sacoche et du chapeau d'artificier, ont les mêmes adjectifs, d'où le kit
// d'artificier à l'écran.
//
// Correctif, purement visuel et local (rien n'est changé au contenu ni au réseau) : après chaque Update du présentoir,
// pour chaque piste dont des modèles sont allumés à cause de pièces du kit, les derniers modèles allumés (autant que
// de pièces du kit) ont leurs rendus éteints et reçoivent une copie du visuel de la pièce (repère « Csr… » du gabarit),
// posée par rapport au rendu du même nom (Staff, Satchel, Hat) comme sur le gabarit. Pièce retirée : copie détruite,
// rendus rallumés.
using System;
using System.Collections.Generic;
using Brix.Game.AI;
using Brix.Game.AI.KnowledgeSpace;
using Brix.Game.Semantique;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Magique
{
    public static class PresentoirMage
    {
        sealed class Etat
        {
            public int Piece;
            public GameObject Copie;
            public readonly List<Renderer> Eteints = new List<Renderer>();
        }

        static bool _coupe;
        static readonly Dictionary<GameObject, Etat> _etats = new Dictionary<GameObject, Etat>();
        // présentoirs qui portent au moins une copie : les seuls à revoir quand aucun kit n'est rangé
        static readonly HashSet<RecepteurTracksDisplay> _avecCopies = new HashSet<RecepteurTracksDisplay>();
        // pistes : poids de chaque pièce (Σ des valeurs de ses adjectifs sur la piste, comme UpdateDisplay), -1 = à calculer
        static readonly Dictionary<RecepteurTracksDisplay.DisplayTrack, int[]> _poids = new Dictionary<RecepteurTracksDisplay.DisplayTrack, int[]>();
        static readonly HashSet<long> _journal = new HashSet<long>();
        static readonly int[] _nb = new int[3], _w = new int[3];
        static readonly Description[] _desc = new Description[3];
        static readonly List<GameObject> _morts = new List<GameObject>();
        static readonly List<GameObject> _aDefaire = new List<GameObject>();
        static float _prochainMenage;

        // pièces du kit en jeu (gabarits de la fabrique exclus), relevées une fois par image
        struct PieceVive { public GameObject Go; public IDescriptor Desc; public int Piece; }
        static readonly List<PieceVive> _vives = new List<PieceVive>();
        static int _image = -1;

        internal static void Init(Harmony h)
        {
            try
            {
                var m = AccessTools.Method(typeof(RecepteurTracksDisplay), "Update");
                if (m == null) throw new Exception("RecepteurTracksDisplay.Update introuvable");
                h.Patch(m, postfix: new HarmonyMethod(typeof(PresentoirMage).GetMethod("UpdatePostfix")));
                Plugin.Log.LogInfo("Patch OK : mage bâtisseur (râtelier : le kit de mage rangé est présenté tel quel)");
            }
            catch (Exception e) { Plugin.Log.LogError("Mage bâtisseur : patch du présentoir du râtelier échoué : " + e.Message); }
        }

        static void Relever()
        {
            int f = Time.frameCount;
            if (f == _image) return;
            _image = f;
            _vives.Clear();
            if (CsrMarqueMage.Vivantes.Count == 0) return;
            GameObject g0 = MageBatisseur.ModelePiece(0), g1 = MageBatisseur.ModelePiece(1), g2 = MageBatisseur.ModelePiece(2);
            for (int i = 0; i < CsrMarqueMage.Vivantes.Count; i++)
            {
                CsrMarqueMage m = CsrMarqueMage.Vivantes[i];
                if (m == null) continue;
                GameObject g = m.gameObject;
                if (g == g0 || g == g1 || g == g2) continue;
                CsrApparenceMage app = g.GetComponent<CsrApparenceMage>();
                if (app == null) continue;
                _vives.Add(new PieceVive { Go = g, Desc = g.GetComponent(typeof(IDescriptor)) as IDescriptor, Piece = Mathf.Clamp(app.Piece, 0, 2) });
            }
        }

        public static void UpdatePostfix(RecepteurTracksDisplay __instance)
        {
            if (_coupe) return;
            try
            {
                Relever();
                bool copies = _avecCopies.Contains(__instance);
                // sortie rapide : aucune pièce du kit en jeu et rien à défaire sur ce présentoir
                if (_vives.Count == 0 && !copies) return;
                Recepteur rec = __instance.targetRecepteur;
                List<RecepteurTracksDisplay.DisplayTrack> pistes = __instance.DisplayTracks;
                if (rec == null || pistes == null) return;

                _nb[0] = _nb[1] = _nb[2] = 0;
                int total = 0;
                if (_vives.Count > 0)
                {
                    HashSet<IDescriptor> stock = rec.StoredItems;
                    bool parcours = false;
                    for (int i = 0; i < _vives.Count; i++)
                    {
                        PieceVive v = _vives[i];
                        if (v.Desc == null) { parcours = true; continue; }
                        if (stock == null || !stock.Contains(v.Desc)) continue;
                        if (_nb[v.Piece]++ == 0) _desc[v.Piece] = v.Desc.Description;
                        total++;
                    }
                    // repli : pièce sans descripteur sur sa racine, recherche par objet dans le contenu
                    if (parcours && stock != null)
                        foreach (IDescriptor d in stock)
                        {
                            // descripteur nul, ou composant Unity détruit
                            var uo = d as UnityEngine.Object;
                            if (d == null || ((object)uo != null && uo == null)) continue;
                            GameObject g = d.GameObject;
                            if (g == null || g.GetComponent(typeof(IDescriptor)) != null) continue;
                            CsrApparenceMage app = g.GetComponent<CsrApparenceMage>();
                            if (app == null) continue;
                            int p = Mathf.Clamp(app.Piece, 0, 2);
                            if (_nb[p]++ == 0) _desc[p] = d.Description;
                            total++;
                        }
                }

                if (total == 0)
                {
                    if (copies)
                    {
                        for (int i = 0; i < pistes.Count; i++)
                        {
                            RecepteurTracksDisplay.DisplayTrack t = pistes[i];
                            if (t == null || t.gos == null) continue;
                            for (int k = 0; k < t.gos.Count; k++) Defaire(t.gos[k]);
                        }
                        _avecCopies.Remove(__instance);
                    }
                }
                else
                {
                    bool presente = false;
                    for (int i = 0; i < pistes.Count; i++)
                    {
                        RecepteurTracksDisplay.DisplayTrack t = pistes[i];
                        if (t == null || t.gos == null) continue;
                        int[] w = Poids(t);
                        // nombre de modèles que le jeu allume pour les pièces du kit, comme UpdateDisplay
                        int allumes = 0;
                        for (int k = 0; k < t.gos.Count; k++) { GameObject go = t.gos[k]; if (go != null && go.activeSelf) allumes++; }
                        int kit = 0;
                        for (int p = 0; p < 3; p++) kit += _nb[p] * w[p];
                        kit = Mathf.Min(kit, allumes);
                        int debut = allumes - kit, rang = 0;
                        // les derniers modèles allumés reviennent aux pièces du kit, dans l'ordre baguette, cape, chapeau
                        for (int k = 0; k < t.gos.Count; k++)
                        {
                            GameObject go = t.gos[k];
                            if (go == null) continue;
                            if (!go.activeSelf) { Defaire(go); continue; }
                            int r = rang++;
                            if (r < debut) { Defaire(go); continue; }
                            int reste = r - debut, piece = 0;
                            for (int p = 0; p < 3; p++)
                            {
                                int n = _nb[p] * w[p];
                                if (n == 0) continue;
                                if (reste < n) { piece = p; break; }
                                reste -= n;
                            }
                            if (Presenter(__instance, t, go, piece)) presente = true;
                        }
                    }
                    if (presente) _avecCopies.Add(__instance);
                }
                for (int p = 0; p < 3; p++) _desc[p] = null;

                float rt = Time.realtimeSinceStartup;
                if (rt >= _prochainMenage) { _prochainMenage = rt + 10f; Menage(); }
            }
            catch (Exception e)
            {
                _coupe = true;
                Plugin.Log.LogWarning("[Mage] présentoir du râtelier coupé pour la session : " + e);
                try { ToutDefaire(); } catch (Exception e2) { Plugin.Log.LogWarning("[Mage] présentoir : remise des modèles du râtelier incomplète : " + e2.Message); }
            }
        }

        // poids de chaque pièce sur la piste : Σ des valeurs de ses adjectifs (calcul unique par piste et par pièce)
        static int[] Poids(RecepteurTracksDisplay.DisplayTrack t)
        {
            int[] w;
            if (!_poids.TryGetValue(t, out w)) { w = new[] { -1, -1, -1 }; _poids[t] = w; }
            for (int p = 0; p < 3; p++)
            {
                if (w[p] >= 0 || _nb[p] == 0 || _desc[p] == null) continue;
                int s = 0;
                System.Collections.IEnumerable adjs = Adjs(t);
                if (adjs != null)
                    foreach (object a in adjs)
                        if (a is Adjectif) s += (int)_desc[p].Value((Adjectif)a);
                w[p] = Mathf.Max(0, s);
            }
            // pièce absente de ce râtelier : poids sans effet (multiplié par 0)
            for (int p = 0; p < 3; p++) _w[p] = Mathf.Max(0, w[p]);
            return _w;
        }

        // champ privé « adjs » de la piste (adjectifs lus par DisplayTrack.Init)
        static System.Reflection.FieldInfo _champAdjs;
        static System.Collections.IEnumerable Adjs(RecepteurTracksDisplay.DisplayTrack t)
        {
            if (_champAdjs == null) _champAdjs = AccessTools.Field(typeof(RecepteurTracksDisplay.DisplayTrack), "adjs");
            return _champAdjs != null ? _champAdjs.GetValue(t) as System.Collections.IEnumerable : null;
        }

        // vrai si le modèle porte une copie du kit
        static bool Presenter(RecepteurTracksDisplay aff, RecepteurTracksDisplay.DisplayTrack t, GameObject go, int piece)
        {
            Etat e;
            if (_etats.TryGetValue(go, out e))
            {
                if (e.Piece == piece && e.Copie != null)
                {
                    // rendus du modèle gardés éteints (le jeu ne touche qu'à SetActive, mais par précaution)
                    for (int k = 0; k < e.Eteints.Count; k++) { Renderer r = e.Eteints[k]; if (r != null && r.enabled) r.enabled = false; }
                    return true;
                }
                Defaire(go);
            }
            GameObject modele = MageBatisseur.ModelePiece(piece);
            if (modele == null) return false;
            Transform rep = Repere(modele.transform, piece);
            if (rep == null) return false;

            e = new Etat { Piece = piece };
            string methode;
            Transform ancreModele, ancreAff;
            Ancres(modele.transform, go.transform, rep, piece, out ancreModele, out ancreAff);
            GameObject copie = UnityEngine.Object.Instantiate(rep.gameObject);
            copie.name = "CsrPresentoir" + (piece == 0 ? "Baguette" : piece == 1 ? "Cape" : "Chapeau");
            if (ancreModele != null && ancreAff != null)
            {
                copie.transform.SetParent(ancreAff, false);
                copie.transform.localPosition = ancreModele.InverseTransformPoint(rep.position);
                copie.transform.localRotation = Quaternion.Inverse(ancreModele.rotation) * rep.rotation;
                Vector3 a = rep.lossyScale, b = ancreModele.lossyScale;
                copie.transform.localScale = new Vector3(a.x / NonNul(b.x), a.y / NonNul(b.y), a.z / NonNul(b.z));
                methode = "posée comme sur le modèle, par rapport à « " + ancreAff.name + " »";
            }
            else
            {
                // repli : au centre du plus grand rendu du modèle affiché, en unités du monde, orientée comme lui
                Bounds bornes;
                Renderer r = PlusGrand(go, out bornes);
                Transform parent = r != null ? r.transform : go.transform;
                copie.transform.SetParent(parent, false);
                copie.transform.localPosition = r != null ? bornes.center : Vector3.zero;
                copie.transform.localRotation = Quaternion.identity;
                Vector3 s = parent.lossyScale;
                copie.transform.localScale = new Vector3(1f / NonNul(s.x), 1f / NonNul(s.y), 1f / NonNul(s.z));
                methode = "repli : centre de « " + parent.name + " » (aucun rendu du même nom que sur le modèle)";
            }
            copie.SetActive(true);
            e.Copie = copie;

            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (ApparenceMagique.SousCsr(r.transform, go.transform) || !r.enabled) continue;
                r.enabled = false;
                e.Eteints.Add(r);
            }
            _etats[go] = e;

            long cle = ((long)aff.GetInstanceID() << 2) | (long)piece;
            if (_journal.Add(cle))
            {
                var adjs = new System.Text.StringBuilder();
                System.Collections.IEnumerable liste = Adjs(t);
                if (liste != null) foreach (object a in liste) adjs.Append(adjs.Length > 0 ? ", " : "").Append(a);
                Plugin.Log.LogInfo("[Mage] râtelier « " + Nom(aff) + " » : " + (piece == 0 ? "baguette" : piece == 1 ? "cape" : "chapeau") +
                                   " du mage présentée à la place de « " + go.name + " » (piste « " + adjs + " », " + t.gos.Count +
                                   " modèle(s) ; " + e.Eteints.Count + " rendu(s) éteint(s) ; " + methode + ").");
            }
            return true;
        }

        static void Defaire(GameObject go)
        {
            Etat e;
            if (go == null || !_etats.TryGetValue(go, out e)) return;
            _etats.Remove(go);
            if (e.Copie != null) UnityEngine.Object.Destroy(e.Copie);
            for (int k = 0; k < e.Eteints.Count; k++) if (e.Eteints[k] != null) e.Eteints[k].enabled = true;
        }

        // incident : toutes les copies retirées et les modèles du jeu rallumés
        static void ToutDefaire()
        {
            _aDefaire.Clear();
            _aDefaire.AddRange(_etats.Keys);
            for (int i = 0; i < _aDefaire.Count; i++)
            {
                GameObject go = _aDefaire[i];
                Etat e = _etats[go];
                try
                {
                    if (e.Copie != null) UnityEngine.Object.Destroy(e.Copie);
                    for (int k = 0; k < e.Eteints.Count; k++) if (e.Eteints[k] != null) e.Eteints[k].enabled = true;
                }
                catch (Exception) { }
            }
            _aDefaire.Clear();
            _etats.Clear();
            _avecCopies.Clear();
        }

        // modèles d'affichage détruits (râtelier démoli, changement de scène) : entrées oubliées
        static void Menage()
        {
            // pistes et présentoirs disparus (les pistes vivantes sont recalculées à la demande)
            _poids.Clear();
            _avecCopies.RemoveWhere(a => a == null);
            if (_etats.Count == 0) return;
            _morts.Clear();
            foreach (var kv in _etats) if (kv.Key == null) _morts.Add(kv.Key);
            for (int i = 0; i < _morts.Count; i++)
            {
                Etat e = _etats[_morts[i]];
                if (e.Copie != null) UnityEngine.Object.Destroy(e.Copie);
                _etats.Remove(_morts[i]);
            }
            _morts.Clear();
        }

        // repère « Csr… » du gabarit : visuel de la baguette sous la racine, cape et chapeau sous le rendu principal
        static Transform Repere(Transform racine, int piece)
        {
            string nom = piece == 0 ? MageBatisseur.NomVisuelBaguette : piece == 1 ? MageBatisseur.NomCape : MageBatisseur.NomChapeau;
            return Chercher(racine, nom, false);
        }

        // ancre commune au gabarit et au modèle affiché : rendu de même nom (pour la cape et le chapeau, d'abord le
        // parent du repère ; sinon, du plus grand au plus petit rendu affiché)
        static void Ancres(Transform modele, Transform aff, Transform rep, int piece, out Transform ancreModele, out Transform ancreAff)
        {
            ancreModele = null; ancreAff = null;
            if (rep.parent != null && rep.parent != modele)
            {
                Transform t = Chercher(aff, rep.parent.name, true);
                if (t != null) { ancreModele = rep.parent; ancreAff = t; return; }
            }
            var rendus = new List<Renderer>();
            foreach (Renderer r in aff.GetComponentsInChildren<Renderer>(true))
                if (!(r is ParticleSystemRenderer) && !ApparenceMagique.SousCsr(r.transform, aff)) rendus.Add(r);
            rendus.Sort((x, y) => Volume(y).CompareTo(Volume(x)));
            foreach (Renderer r in rendus)
            {
                Transform t = Chercher(modele, r.name, true);
                if (t != null) { ancreModele = t; ancreAff = r.transform; return; }
            }
        }

        static Transform Chercher(Transform racine, string nom, bool horsCsr)
        {
            if (racine == null || string.IsNullOrEmpty(nom)) return null;
            foreach (Transform t in racine.GetComponentsInChildren<Transform>(true))
            {
                if (t == racine || t.name != nom) continue;
                if (horsCsr && ApparenceMagique.SousCsr(t, racine)) continue;
                return t;
            }
            return null;
        }

        static float Volume(Renderer r)
        {
            Mesh m = MaillageDe(r);
            if (m == null) return 0f;
            Vector3 s = Vector3.Scale(m.bounds.size, r.transform.lossyScale);
            return Mathf.Abs(s.x * s.y * s.z) + s.sqrMagnitude * 0.001f;
        }

        static Mesh MaillageDe(Renderer r)
        {
            MeshFilter mf = r.GetComponent<MeshFilter>();
            if (mf != null) return mf.sharedMesh;
            var smr = r as SkinnedMeshRenderer;
            return smr != null ? smr.sharedMesh : null;
        }

        static Renderer PlusGrand(GameObject go, out Bounds bornes)
        {
            Renderer best = null; float v = -1f; bornes = new Bounds();
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || ApparenceMagique.SousCsr(r.transform, go.transform)) continue;
                Mesh m = MaillageDe(r);
                if (m == null) continue;
                float w = Volume(r);
                if (w > v) { v = w; best = r; bornes = m.bounds; }
            }
            return best;
        }

        static float NonNul(float x) { return Mathf.Abs(x) < 0.001f ? (x < 0f ? -0.001f : 0.001f) : x; }

        static string Nom(Component c)
        {
            Transform t = c.transform;
            while (t.parent != null && t.GetComponent<Recepteur>() == null) t = t.parent;
            return t.name;
        }
    }
}

// Apparence des Bricktrons du joueur : chapeau (et sa teinte), sac ou écharpe (prénoms retirés le 20/12/2026).
//  - Objets purement visuels et locaux : un GameObject « CsrGarderobe… » avec MeshFilter + MeshRenderer, rattaché à la
//    prise (GripSocket) de la tête ou du dos, placé comme Grip.AlignToSocket le ferait (socketMatrix × prise⁻¹). Aucun
//    composant Tool, NetworkIdentity ni GameComponent : l'IA, les métiers, les râteliers et la sauvegarde du jeu ne les
//    voient pas. Ils disparaissent avec le Bricktron (enfants de son squelette).
//  - « Le métier passe avant » : vérifié deux fois par seconde, sans allocation ; le chapeau est masqué quand la prise
//    de tête porte un vrai objet (casque…), le sac quand sa prise porte un vrai objet (carquois, écharpe d'origine…).
//    Le rendu suit aussi le corps du Bricktron (brouillard de guerre : rendu du corps coupé = accessoires coupés).
//  - Têtes « repliées » du jeu d'origine (citrouille, œil, extraterrestre) : portées en casque, la tête du Bricktron est
//    cachée (ShadowsOnly) par CacherTete au lieu d'être repliée ; le facteur 0,1 du repli est remis à la main pour garder
//    la taille du modèle.
//  - Refonte des paliers (20/12/2026) : chaque tenue garde le chapeau, la teinte et le sac choisis (Chapeau, Teinte, Sac,
//    sauvegardés tels quels) ; seuls les objets débloqués sont construits (valeurs « effectives », 0 si verrouillé).
//    Un objet reverrouillé est donc caché, jamais effacé, et revient dès que son palier est racheté (Reappliquer).
//    Les boutons « suivant » ne parcourent que les objets débloqués (et « rien »).
//  - ApparencesAuHasard : nouveaux Bricktrons de sa faction (recensement toutes les 5 s) habillés au hasard parmi les
//    objets débloqués ; les Bricktrons présents au chargement du niveau ne sont pas touchés.
using System;
using System.Collections.Generic;
using Brix.Game;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Lifecycle.Pooling;
using Brix.External.Factories;
using CastleStoryRework.Commun;
using UnityEngine;
using UnityEngine.Rendering;

namespace CastleStoryRework.Garderobe
{
    internal sealed class Tenue
    {
        public Labor Bricktron;
        public int Id;
        public int Chapeau, Teinte, Sac;
        public GameObject ObjChapeau, ObjSac;
        public int ChapeauFait, TeinteFaite, SacFait;  // ce qui est construit
        public Renderer Corps;
        public bool ChapeauVisible, SacVisible;
        public Renderer Tete;                          // maillage de la tête, caché sous un chapeau « casque »
        public ShadowCastingMode OmbreTete;            // réglage d'origine, remis quand la tête réapparaît
        public bool TeteCachee;

        public bool Vide { get { return Chapeau == 0 && Teinte == 0 && Sac == 0; } }
    }

    internal static class Apparence
    {
        const float IntervalleVisibilite = 0.5f, IntervalleRecensement = 5f;

        static readonly List<Tenue> _tenues = new List<Tenue>();
        static readonly Dictionary<int, Tenue> _parId = new Dictionary<int, Tenue>();
        static readonly HashSet<int> _vus = new HashSet<int>();
        static readonly List<Labor> _miens = new List<Labor>();
        static float _prochaineVisibilite, _prochainRecensement;
        static bool _premierRecensement = true;
        static int _niveau;
        static readonly System.Random _hasard = new System.Random();
        static bool _avertiConstruction, _avertiTete;

        /// <summary>Bricktrons de la faction du joueur au dernier recensement (toutes les 5 s).</summary>
        internal static int NombreBricktrons { get { return _miens.Count; } }

        internal static IList<Tenue> Tenues { get { return _tenues; } }
        /// <summary>Bricktrons de sa faction (recensés toutes les 5 s, garde-robe active) : style des outils et sacs.</summary>
        internal static IList<Labor> Miens { get { return _miens; } }

        // ------------------------------------------------------------------ accès
        /// <summary>Bricktron vivant : ni détruit, ni rendu à la réserve d'objets (ObjectPoolSingleton) qui le réutilisera.</summary>
        internal static bool Vivant(Labor l)
        {
            if (l == null) return false;
            try { return !l.IsNullOrReleased() && l.gameObject.activeInHierarchy; }
            catch { return false; }
        }

        internal static bool EstAMoi(Labor l)
        {
            if (!Vivant(l) || !(l.Profession is Builder)) return false;
            Faction f = l.faction;
            User u = User.LocalUser;
            return f != null && u != null && f == u.faction;
        }

        internal static Tenue Trouver(Labor l)
        {
            if (l == null) return null;
            Tenue t;
            return _parId.TryGetValue(l.GetInstanceID(), out t) ? t : null;
        }

        internal static Tenue Obtenir(Labor l)
        {
            Tenue t = Trouver(l);
            if (t != null) return t;
            t = new Tenue { Bricktron = l, Id = l.GetInstanceID(), ChapeauFait = 0, SacFait = 0 };
            _tenues.Add(t);
            _parId[t.Id] = t;
            return t;
        }

        // Bricktron mort ou recyclé : sa tenue disparaît et il redevient « nouveau » pour le recensement
        static void Oublier(Tenue t)
        {
            _vus.Remove(t.Id);
            Supprimer(t);
        }

        static IObjectPoolSingleton _reserve;

        // la réserve d'objets prévient avant de reprendre un objet : la tenue (enfant du Bricktron) ne doit pas suivre
        static void Brancher()
        {
            IObjectPoolSingleton pool = ObjectPoolSingleton.Instance;
            if (pool == null || ReferenceEquals(pool, _reserve)) return;
            pool.GameObjectBeforeReleasedSignal.Connect(AvantLiberation);
            _reserve = pool;
        }

        static void AvantLiberation(Factory.AssetKey cle, GameObject go)
        {
            try
            {
                if (go == null || _tenues.Count == 0) return;
                Labor l = go.GetComponent<Labor>();
                if (l == null) return;
                Tenue t;
                if (_parId.TryGetValue(l.GetInstanceID(), out t)) Oublier(t);
                else _vus.Remove(l.GetInstanceID());
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] libération d'un Bricktron : " + e.Message); }
        }

        static void Supprimer(Tenue t)
        {
            CacherTete(t, false);
            Detruire(ref t.ObjChapeau);
            Detruire(ref t.ObjSac);
            _tenues.Remove(t);
            _parId.Remove(t.Id);
        }

        static void Detruire(ref GameObject go)
        {
            if (go != null) { go.transform.SetParent(null, false); UnityEngine.Object.Destroy(go); }
            go = null;
        }

        // ------------------------------------------------------------------ boutons de la garde-robe
        // objets effectivement construits : un objet verrouillé (palier non acheté) compte pour « rien »
        internal static int ChapeauEffectif(Tenue t) { return Points.ChapeauDebloque(t.Chapeau) ? t.Chapeau : 0; }
        internal static int TeinteEffective(Tenue t) { return Points.TeinteDebloquee(t.Teinte) ? t.Teinte : 0; }
        internal static int SacEffectif(Tenue t) { return Points.SacDebloque(t.Sac) ? t.Sac : 0; }

        // indice suivant parmi 0 (« rien ») et les objets débloqués ; -1 s'il n'y a que le point de départ
        internal static int Suivant(int depart, int n, int sens, int genre)
        {
            for (int k = 1; k <= n; k++)
            {
                int i = ((depart + sens * k) % n + n) % n;
                if (i == depart) return -1;
                if (i == 0) return 0;
                if (genre == 0 && Points.ChapeauDebloque(i) && !Catalogue.Chapeaux[i].Absent) return i;
                if (genre == 1 && Points.TeinteDebloquee(i)) return i;
                if (genre == 2 && Points.SacDebloque(i) && !Catalogue.Accessoires[i].Absent) return i;
            }
            return -1;
        }

        internal static void ChapeauSuivant(Labor l, int sens)
        {
            Tenue t = Obtenir(l);
            int i = Suivant(ChapeauEffectif(t), Catalogue.Chapeaux.Length, sens < 0 ? -1 : 1, 0);
            if (i < 0)
            {
                Bandeau.Message("Aucun chapeau débloqué", "No hat unlocked");
                Nettoyer(t);
                return;
            }
            if (i == 0)
            {
                t.Chapeau = 0;
                Construire(t);
                Bandeau.Message("Sans chapeau", "No hat");
                Nettoyer(t);
                return;
            }
            Catalogue.Chapeau c = Catalogue.Chapeaux[i];
            if (Catalogue.ChapeauPret(i) == null)
            {
                Bandeau.Message(c.Fr + " : modèle introuvable (voir le journal)", c.En + ": model not found (see the log)");
                Nettoyer(t);
                return;
            }
            t.Chapeau = i;
            Construire(t);
            MessageChapeau(t, c.Fr, c.En);
        }

        internal static void TeinteSuivante(Labor l)
        {
            Tenue t = Obtenir(l);
            int i = Suivant(TeinteEffective(t), Catalogue.NombreTeintes, 1, 1);
            if (i < 0)
            {
                Bandeau.Message("Aucune teinte débloquée", "No colour unlocked");
                Nettoyer(t);
                return;
            }
            t.Teinte = i;
            Construire(t);
            string nomFr = Catalogue.TeintesFr[i], nomEn = Catalogue.TeintesEn[i];
            if (ChapeauEffectif(t) == 0) Bandeau.Message("Teinte : " + nomFr + " (sans chapeau, rien à teindre)", "Tint: " + nomEn + " (no hat to tint)");
            else MessageChapeau(t, "Teinte : " + nomFr, "Tint: " + nomEn);
            Nettoyer(t);
        }

        internal static void SacSuivant(Labor l)
        {
            Tenue t = Obtenir(l);
            int i = Suivant(SacEffectif(t), Catalogue.Accessoires.Length, 1, 2);
            if (i < 0)
            {
                Bandeau.Message("Aucun sac débloqué", "No bag unlocked");
                Nettoyer(t);
                return;
            }
            if (i == 0)
            {
                t.Sac = 0;
                Construire(t);
                Bandeau.Message("Sans sac", "No bag");
                Nettoyer(t);
                return;
            }
            Catalogue.Accessoire a = Catalogue.Accessoires[i];
            if (Catalogue.AccessoirePret(i) == null)
            {
                Bandeau.Message(a.Fr + " : modèle introuvable (voir le journal)", a.En + ": model not found (see the log)");
                Nettoyer(t);
                return;
            }
            t.Sac = i;
            Construire(t);
            MessageSac(t, a.Fr, a.En);
        }

        internal static void ToutRetirer(Labor l)
        {
            Tenue t = Trouver(l);
            if (t != null) Supprimer(t);
            Bandeau.Message("Apparence retirée", "Appearance removed");
        }

        // « Tout retirer (tous) » : bouton de la roue et case F1 RetirerToutesTenues. Destructif : le premier appel arme
        // une confirmation (bandeau), un second dans le délai retire tout. Un délai par origine : un clic dans la roue
        // ne confirme pas une case cochée, et inversement.
        internal const float DelaiConfirmationRoue = 8f, DelaiConfirmationCase = 10f;
        static float _confirmerRoueAvant = -1f, _confirmerCaseAvant = -1f;

        /// <summary>Vrai si un premier clic sur « Tout retirer (tous) » de la roue attend sa confirmation.</summary>
        internal static bool ConfirmationTousRoue { get { return Time.realtimeSinceStartup < _confirmerRoueAvant; } }

        internal static void DemandeToutRetirerTous(bool depuisCase)
        {
            float maintenant = Time.realtimeSinceStartup;
            float avant = depuisCase ? _confirmerCaseAvant : _confirmerRoueAvant;
            if (maintenant > avant)
            {
                if (depuisCase) _confirmerCaseAvant = maintenant + DelaiConfirmationCase;
                else _confirmerRoueAvant = maintenant + DelaiConfirmationRoue;
                if (depuisCase) Bandeau.Message("Cochez encore dans les 10 s pour tout retirer", "Tick again within 10 s to remove all");
                else Bandeau.Message("Cliquez encore pour tout retirer", "Click again to remove all");
                Plugin.Log.LogInfo("[Garde-robe] « Tout retirer (tous) » demandé (" + (depuisCase ? "case F1" : "roue") + ") : en attente de confirmation.");
                return;
            }
            if (depuisCase) _confirmerCaseAvant = -1f; else _confirmerRoueAvant = -1f;
            ToutRetirerTous(depuisCase ? "case F1" : "roue");
        }

        // retire chapeau, teinte et sac de tous les Bricktrons de sa faction ; points et paliers inchangés
        internal static int ToutRetirerTous(string origine)
        {
            Recenser();
            int n = 0;
            for (int i = 0; i < _miens.Count; i++)
            {
                Tenue t = Trouver(_miens[i]);
                if (t == null) continue;
                Supprimer(t);
                n++;
            }
            Bandeau.Message("Tenues retirées : " + n + " Bricktrons", "Outfits removed: " + n + " Bricktrons");
            Plugin.Log.LogInfo("[Garde-robe] « Tout retirer (tous) » (" + origine + ") : tenues retirées de " + n
                               + " Bricktron(s) ; points et paliers inchangés.");
            return n;
        }

        // ------------------------------------------------------------------ « le métier passe avant »
        // Test de masquage commun à Visibilite (deux fois par seconde) et aux messages du bandeau (juste après Construire) :
        // chapeau caché quand la prise de tête porte un vrai objet (casque de métier…), sac quand sa prise en porte un.
        static bool ChapeauMasque(Toolbag sac)
        {
            return sac != null && sac.ToolAt(Slot.Head) != null;
        }

        static bool SacMasque(Toolbag sac, int accessoire)
        {
            return sac != null && sac.ToolAt(Catalogue.Accessoires[accessoire].Emplacement) != null;
        }

        static void MessageChapeau(Tenue t, string fr, string en)
        {
            if (t.ChapeauFait > 0 && t.Bricktron != null && ChapeauMasque(t.Bricktron.toolbag))
            {
                fr += " (caché tant qu'il porte son casque)";
                en += " (hidden while wearing a helmet)";
            }
            Bandeau.Message(fr, en);
        }

        static void MessageSac(Tenue t, string fr, string en)
        {
            if (t.SacFait > 0 && t.Bricktron != null && SacMasque(t.Bricktron.toolbag, t.SacFait))
            {
                fr += " (caché tant que sa place est prise)";
                en += " (hidden while its slot is used)";
            }
            Bandeau.Message(fr, en);
        }

        // copie chapeau, teinte et sac sur les Bricktrons de sa faction, du même métier, qui n'ont encore rien
        internal static void AppliquerATous(Labor l)
        {
            Tenue s = Trouver(l);
            if (s == null || (s.Chapeau == 0 && s.Sac == 0 && s.Teinte == 0))
            {
                Bandeau.Message("Ce Bricktron n'a rien à copier", "This Bricktron has nothing to copy");
                return;
            }
            Recenser();
            int metier = Metier(l);
            int n = 0, chapeauxCaches = 0, sacsCaches = 0;
            for (int i = 0; i < _miens.Count; i++)
            {
                Labor x = _miens[i];
                if (x == null || x == l || Metier(x) != metier) continue;
                Tenue t = Trouver(x);
                if (t != null && (t.Chapeau != 0 || t.Sac != 0 || t.Teinte != 0)) continue;
                t = Obtenir(x);
                t.Chapeau = s.Chapeau;
                t.Teinte = s.Teinte;
                t.Sac = s.Sac;
                Construire(t);
                n++;
                Toolbag sac = x.toolbag;
                if (t.ChapeauFait > 0 && ChapeauMasque(sac)) chapeauxCaches++;
                if (t.SacFait > 0 && SacMasque(sac, t.SacFait)) sacsCaches++;
            }
            string fr = "Apparence copiée sur " + n + " " + NomMetier(l) + "(s)", en = "Appearance copied to " + n + " " + NomMetier(l) + "(s)";
            if (chapeauxCaches > 0)
            {
                fr += " (chapeau caché chez " + chapeauxCaches + " tant qu'ils portent leur casque)";
                en += " (hat hidden on " + chapeauxCaches + " while they wear a helmet)";
            }
            if (sacsCaches > 0)
            {
                fr += " (sac caché chez " + sacsCaches + " tant que sa place est prise)";
                en += " (bag hidden on " + sacsCaches + " while its slot is used)";
            }
            Bandeau.Message(fr, en);
            Plugin.Log.LogInfo("[Garde-robe] « Appliquer à tous » : apparence copiée sur " + n + " Bricktron(s).");
        }

        static void Nettoyer(Tenue t)
        {
            if (t.Vide) Supprimer(t);
        }

        // ------------------------------------------------------------------ réglages
        // paliers changés (achat, remise à zéro, ToutDebloquer) : chaque tenue est reconstruite d'après ses objets
        // débloqués ; les objets notés mais reverrouillés sont cachés, pas effacés (ils reviennent au rachat du palier)
        internal static void Reappliquer()
        {
            int caches = 0;
            for (int k = _tenues.Count - 1; k >= 0; k--)
            {
                Tenue t = _tenues[k];
                if ((t.Chapeau > 0 && ChapeauEffectif(t) == 0) || (t.Teinte > 0 && TeinteEffective(t) == 0) || (t.Sac > 0 && SacEffectif(t) == 0))
                    caches++;
                Construire(t);
            }
            if (caches > 0) Plugin.Log.LogInfo("[Garde-robe] " + caches + " tenue(s) avec un objet verrouillé : objet caché, gardé pour plus tard.");
        }

        internal static void ActivationChangee()
        {
            _prochaineVisibilite = 0f;
            if (Plugin.Activer.Value) return;
            // coupé : le Tick ne tourne plus, on cache tout ici une fois
            for (int k = 0; k < _tenues.Count; k++)
            {
                Tenue t = _tenues[k];
                if (t.ObjChapeau != null) t.ObjChapeau.SetActive(false);
                if (t.ObjSac != null) t.ObjSac.SetActive(false);
                t.ChapeauVisible = t.SacVisible = false;
                CacherTete(t, false);
            }
        }

        // ------------------------------------------------------------------ construction des objets
        internal static void Construire(Tenue t)
        {
            Labor l = t.Bricktron;
            if (l == null) return;
            try
            {
                Toolbag sac = l.toolbag;
                if (sac == null) return;
                if (t.Corps == null) t.Corps = TrouverCorps(l, sac);

                // chapeau (objets débloqués seulement)
                int chapeau = ChapeauEffectif(t), teinte = TeinteEffective(t), accessoire = SacEffectif(t);
                if (chapeau != t.ChapeauFait || (chapeau > 0 && (teinte != t.TeinteFaite || t.ObjChapeau == null)))
                {
                    Detruire(ref t.ObjChapeau);
                    t.ChapeauFait = chapeau;
                    t.TeinteFaite = teinte;
                    Catalogue.Chapeau c = Catalogue.ChapeauPret(chapeau);
                    GripSocket prise = sac.Head == null ? null : sac.Head.Limb;
                    if (c != null && prise != null)
                    {
                        Matrix4x4 m = prise.socketMatrix * c.Locale;
                        if (c.Replie) m = Matrix4x4.Scale(new Vector3(0.1f, 0.1f, 0.1f)) * m;
                        t.ObjChapeau = Objet("CsrGarderobeChapeau", prise.transform, m, c.Maillage, Catalogue.MateriauChapeau(chapeau, teinte));
                        t.ChapeauVisible = true;
                    }
                }

                // sac ou écharpe
                if (accessoire != t.SacFait || (accessoire > 0 && t.ObjSac == null))
                {
                    Detruire(ref t.ObjSac);
                    t.SacFait = accessoire;
                    Catalogue.Accessoire a = Catalogue.AccessoirePret(accessoire);
                    Toolbag.ToolLimbPair paire = a == null ? null : sac.GetToolLimbPair(a.Emplacement);
                    GripSocket prise = paire == null ? null : paire.Limb;
                    if (a != null && prise != null)
                    {
                        GameObject racine = Objet("CsrGarderobeSac", prise.transform, prise.socketMatrix, null, null);
                        AjouterNoeuds(racine.transform, a.Modele);
                        t.ObjSac = racine;
                        t.SacVisible = true;
                    }
                }
                Visibilite(t);
            }
            catch (Exception e)
            {
                if (_avertiConstruction) return;
                _avertiConstruction = true;
                Plugin.Log.LogWarning("[Garde-robe] apparence non construite : " + e);
            }
        }

        internal static void AjouterNoeuds(Transform racine, ModeleVisuel m)
        {
            if (m == null) return;
            if (m.Maillage != null) Objet("CsrGarderobeMaillage", racine, m.Locale, m.Maillage, m.Materiau);
            if (m.Enfants == null) return;
            for (int i = 0; i < m.Enfants.Length; i++) AjouterNoeuds(racine, m.Enfants[i]);
        }

        internal static GameObject Objet(string nom, Transform parent, Matrix4x4 locale, Mesh maillage, Material materiau)
        {
            var go = new GameObject(nom);
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            Placer(go.transform, locale);
            if (maillage != null)
            {
                go.AddComponent<MeshFilter>().sharedMesh = maillage;
                MeshRenderer r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = materiau;
            }
            return go;
        }

        // matrice locale → position, rotation, échelle (sans cisaillement)
        static void Placer(Transform t, Matrix4x4 m)
        {
            Vector3 x = m.GetColumn(0), y = m.GetColumn(1), z = m.GetColumn(2);
            Vector3 echelle = new Vector3(x.magnitude, y.magnitude, z.magnitude);
            if (Vector3.Dot(Vector3.Cross(x, y), z) < 0f) echelle.x = -echelle.x;
            t.localPosition = m.GetColumn(3);
            if (y.sqrMagnitude > 1e-12f && z.sqrMagnitude > 1e-12f) t.localRotation = Quaternion.LookRotation(z, y);
            t.localScale = echelle;
        }

        // rendu du corps : la tête du Bricktron si elle a un rendu, sinon le premier rendu qui n'est pas un objet tenu
        static Renderer TrouverCorps(Labor l, Toolbag sac)
        {
            GripSocket tete = sac.Head == null ? null : sac.Head.Limb;
            if (tete != null)
            {
                Renderer r = tete.GetComponent<Renderer>();
                if (r != null) return r;
            }
            return l.GetComponentInChildren<SkinnedMeshRenderer>();
        }

        // ------------------------------------------------------------------ boucle
        internal static void Tick()
        {
            if (!Sources.NiveauPret || Sources.NumeroNiveau != _niveau)
            {
                if (_niveau != 0) Vider();
                if (!Sources.NiveauPret) return;
                _niveau = Sources.NumeroNiveau;
            }
            Brancher();
            if (!Plugin.Activer.Value) return; // tenues déjà cachées par ActivationChangee
            float maintenant = Time.realtimeSinceStartup;
            if (maintenant >= _prochainRecensement)
            {
                _prochainRecensement = maintenant + IntervalleRecensement;
                Recenser();
            }
            if (maintenant < _prochaineVisibilite) return;
            _prochaineVisibilite = maintenant + IntervalleVisibilite;
            for (int k = _tenues.Count - 1; k >= 0; k--)
            {
                Tenue t = _tenues[k];
                if (!EstAMoi(t.Bricktron)) { Oublier(t); continue; } // mort, recyclé ou passé à une autre faction
                int chapeau = ChapeauEffectif(t), accessoire = SacEffectif(t);
                if ((chapeau > 0 && t.ObjChapeau == null && !Catalogue.Chapeaux[chapeau].Absent)
                    || (accessoire > 0 && t.ObjSac == null && !Catalogue.Accessoires[accessoire].Absent))
                    Construire(t);
                Visibilite(t);
            }
        }

        static void Visibilite(Tenue t)
        {
            Labor l = t.Bricktron;
            if (l == null) return;
            Toolbag sac = l.toolbag;
            bool actif = Plugin.Activer.Value && (t.Corps == null || t.Corps.enabled);
            if (t.ObjChapeau != null)
            {
                bool v = actif && !ChapeauMasque(sac);
                if (v != t.ChapeauVisible || t.ObjChapeau.activeSelf != v) { t.ChapeauVisible = v; t.ObjChapeau.SetActive(v); }
            }
            if (t.ObjSac != null)
            {
                bool v = actif && !SacMasque(sac, t.SacFait);
                if (v != t.SacVisible || t.ObjSac.activeSelf != v) { t.SacVisible = v; t.ObjSac.SetActive(v); }
            }
            CacherTete(t, t.ChapeauVisible && t.ObjChapeau != null && t.ChapeauFait > 0 && Catalogue.Chapeaux[t.ChapeauFait].Replie);
        }

        // Chapeaux « casque » (citrouille, œil, extraterrestre ; décision du 20/12/2026, #43) : la tête, qui dépassait,
        // ne garde que son ombre (ShadowsOnly). Le brouillard de guerre (GripSocket.AdjustFactionVision) ne touche qu'à
        // Renderer.enabled : il reste maître de la visibilité, et Visibilite le lit toujours dans Corps.enabled.
        // Seul le maillage propre à la prise de tête est caché, jamais le SkinnedMeshRenderer du corps entier.
        static void CacherTete(Tenue t, bool cacher)
        {
            if (cacher == t.TeteCachee) return;
            try
            {
                if (cacher)
                {
                    Toolbag sac = t.Bricktron == null ? null : t.Bricktron.toolbag;
                    GripSocket prise = sac == null || sac.Head == null ? null : sac.Head.Limb;
                    Renderer r = prise == null ? null : prise.GetComponent<Renderer>();
                    if (r == null || r is SkinnedMeshRenderer) return;
                    t.Tete = r;
                    t.OmbreTete = r.shadowCastingMode;
                    r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                    t.TeteCachee = true;
                }
                else
                {
                    if (t.Tete != null) t.Tete.shadowCastingMode = t.OmbreTete;
                    t.Tete = null;
                    t.TeteCachee = false;
                }
            }
            catch (Exception e)
            {
                t.TeteCachee = false;
                if (_avertiTete) return;
                _avertiTete = true;
                Plugin.Log.LogWarning("[Garde-robe] tête sous un chapeau « casque » : " + e.Message);
            }
        }

        // Bricktrons de sa faction ; les nouveaux reçoivent une apparence au hasard si demandé
        static void Recenser()
        {
            _miens.Clear();
            Labor[] tous = UnityEngine.Object.FindObjectsOfType<Labor>();
            for (int i = 0; i < tous.Length; i++)
            {
                Labor l = tous[i];
                if (!EstAMoi(l)) continue;
                _miens.Add(l);
                if (!_vus.Add(l.GetInstanceID())) continue;
                if (_premierRecensement || !Plugin.Activer.Value || !Plugin.ApparencesAuHasard.Value || !Sources.ModeAutorise) continue;
                if (Trouver(l) != null) continue;
                AuHasard(l);
            }
            _premierRecensement = false;
        }

        static readonly List<int> _choix = new List<int>();

        static void AuHasard(Labor l)
        {
            Tenue t = Obtenir(l);
            _choix.Clear(); _choix.Add(0);
            for (int i = 1; i < Catalogue.Chapeaux.Length; i++)
                if (Points.ChapeauDebloque(i) && !Catalogue.Chapeaux[i].Absent) _choix.Add(i);
            t.Chapeau = _choix[_hasard.Next(_choix.Count)];
            _choix.Clear(); _choix.Add(0);
            for (int i = 1; i < Catalogue.Accessoires.Length; i++)
                if (Points.SacDebloque(i) && !Catalogue.Accessoires[i].Absent) _choix.Add(i);
            t.Sac = _choix[_hasard.Next(_choix.Count)];
            // couleur d'origine (0) et teintes débloquées seulement
            _choix.Clear(); _choix.Add(0);
            for (int i = 1; i < Catalogue.NombreTeintes; i++)
                if (Points.TeinteDebloquee(i)) _choix.Add(i);
            t.Teinte = _choix[_hasard.Next(_choix.Count)];
            if (t.Vide) { Supprimer(t); return; }
            Construire(t);
        }

        // changement de niveau : les objets ont disparu avec les Bricktrons
        internal static void Vider()
        {
            for (int k = _tenues.Count - 1; k >= 0; k--) Supprimer(_tenues[k]);
            _tenues.Clear();
            _parId.Clear();
            _vus.Clear();
            _miens.Clear();
            _premierRecensement = true;
            _niveau = 0;
            // une confirmation « Tout retirer (tous) » en attente ne survit pas au changement de partie
            _confirmerRoueAvant = _confirmerCaseAvant = -1f;
        }

        /// <summary>Remet une apparence lue dans le fichier compagnon (indices déjà vérifiés par l'appelant) ; les objets
        /// verrouillés sont gardés tels quels et seulement cachés.</summary>
        internal static void Remettre(Labor l, int chapeau, int teinte, int sac)
        {
            Tenue t = Obtenir(l);
            t.Chapeau = chapeau;
            t.Teinte = teinte;
            t.Sac = sac;
            if (t.Vide) { Supprimer(t); return; }
            _vus.Add(l.GetInstanceID());
            Construire(t);
        }

        static readonly string[] MetiersFr = { "bâtisseur", "hallebardier", "chevalier", "archer", "arbalétrier", "alchimiste", "artificier" };
        static readonly string[] MetiersEn = { "builder", "halberdier", "knight", "archer", "arbalist", "alchemist", "artificer" };

        /// <summary>Indice du métier (Occupation.Job), -1 si inconnu.</summary>
        internal static int Metier(Labor l)
        {
            Occupation o = l == null ? null : l.Occupation;
            if (o == null) return -1;
            int j = (int)o.CurrentJob;
            return j >= 0 && j < MetiersFr.Length ? j : -1;
        }

        internal static string NomMetier(Labor l)
        {
            int j = Metier(l);
            if (j < 0) return "Bricktron";
            return Langue.T(MetiersFr[j], MetiersEn[j]);
        }

        internal static string Resume(Tenue t, bool fr)
        {
            if (t == null) return fr ? "aucune apparence" : "no appearance";
            return (fr ? "chapeau : " : "hat: ") + (t.Chapeau > 0 ? (fr ? Catalogue.Chapeaux[t.Chapeau].Fr : Catalogue.Chapeaux[t.Chapeau].En) : (fr ? "aucun" : "none"))
                 + (t.Teinte > 0 ? " (" + (fr ? Catalogue.TeintesFr[t.Teinte] : Catalogue.TeintesEn[t.Teinte]) + ")" : "")
                 + (fr ? ", sac : " : ", bag: ") + (t.Sac > 0 ? (fr ? Catalogue.Accessoires[t.Sac].Fr : Catalogue.Accessoires[t.Sac].En) : (fr ? "aucun" : "none"));
        }

    }
}

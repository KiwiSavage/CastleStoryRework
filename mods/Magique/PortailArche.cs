// 0.1.1 : portail en arche de pierre (fiche docs/design/portail-magique.md).
//
//  - Arche construite par le code dans un enfant « CsrArche » : deux montants (0,25 × 0,25, socle plus large), arc en
//    plein cintre de 9 voussoirs, hauteur totale 2,8, ouverture 0,8 ; cristaux incrustés (2 par montant, à 0,6 et 1,5,
//    plus la clé ×1,3) ; voile double face (transparent si un shader du jeu le permet) qui défile ; petit cristal
//    fantôme qui tourne au milieu du voile. Les rendus d'origine (statue) sont masqués.
//  - Volume : case (0,2,0) ajoutée, occupée + obstacle sur l'objet, fantôme seule sur le plan (anciens plans réparés) ;
//    boîte de sélection portée à 3 cases.
//  - Objet construit (PortailAnim) : lumière bleue du voile (portée 4, sans ombre, pulse 0,8-1,2), lucioles
//    d'ambiance (PortailLucioles) en orbite à moins d'une case. Plan fantôme : ni lumière, ni lucioles, ni animation.
//  - Lucioles : copie de Environment.BricktronFirefly SANS son comportement (risque de faire apparaître des
//    Bricktrons) : instanciée sous un parent inactif, tous les composants sauf Transform / MeshFilter / Renderer /
//    ParticleSystem / Light / TrailRenderer sont détruits avant toute activation. Jamais de SpawnUNet. Repli : petit
//    système de particules construit par le code.
//  - Passage : son d'apparition d'un Bricktron au départ et à l'arrivée (1 fois par portail et par 0,5 s), nuée
//    de lucioles aspirée dans le voile de départ (0,6 s, ou la durée du délai de passage) puis jaillissant du voile
//    d'arrivée (1,2 s), 1 nuée par portail et par 0,3 s, 16 nuées au plus. 0.2.0 : vu par tous les joueurs (l'hôte
//    au moment de sa décision : Depart au début du délai, Arrivee à la téléportation ; chaque invité au saut qu'il
//    observe, Portail.DetecterClient). Lucioles sans traînée : TrailRenderer retiré, traînées de particules coupées.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Brix.Engine;
using Brix.External.Factories;
using Brix.Game.AI;
using Brix.Game.Components.Volumes;
using UnityEngine;

namespace CastleStoryRework.Magique
{
    internal static class PortailArche
    {
        internal const float Hauteur = 2.8f, DemiOuverture = 0.4f, Montant = 0.25f, Naissance = Hauteur - DemiOuverture - Montant, CentreVoile = 1.3f;
        // Arche de pierre en service : réglage PortailArche figé à la première lecture (création de l'objet), puis réutilisé
        // pour chaque plan refait (nouvelle fabrique Blueprints) : plan et objet ont toujours la même forme et le même volume.
        static bool? _construite;
        internal static bool Construite
        {
            get
            {
                if (!_construite.HasValue)
                {
                    _construite = Plugin.PortailArche.Value;
                    Plugin.Log.LogInfo("[Portail] apparence figée pour cette session : " + (_construite.Value ? "arche de pierre (3 cases de haut)" : "arche en bois (2 cases de haut)") + ".");
                }
                return _construite.Value;
            }
        }

        // ---------------------------------------------------------------- construction
        internal static void Construire(GameObject go, bool plan)
        {
            Vector3 centre, taille; string source;
            ApparenceMagique.Boite(go, out centre, out taille, out source);
            bool selonX = taille.x >= taille.z;   // l'arche s'étend sur l'axe le plus long (comme l'arche en bois)
            Material fantome;
            int masques = ApparenceMagique.MasquerOrigine(go, out fantome);
            Material pierre = plan ? fantome : ApparenceMagique.Pierre(go);
            Material cristal = plan ? fantome : ApparenceMagique.Cristal;
            Material voile = plan ? fantome : ApparenceMagique.Voile();
            if (pierre == null) pierre = cristal;
            if (cristal == null) cristal = pierre;
            if (voile == null) voile = cristal;

            float sy = Mathf.Max(0.001f, Mathf.Abs(go.transform.lossyScale.y));
            Vector3 bas = new Vector3(centre.x, centre.y - taille.y * 0.5f / sy, centre.z);
            Transform arche = ApparenceMagique.Repere(go, "CsrArche", bas);
            // repère de l'arche : a = largeur, y = hauteur, d = profondeur
            Matrix4x4 axes = selonX ? Matrix4x4.identity : Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 90f, 0f), Vector3.one);

            const float wi = DemiOuverture, wo = DemiOuverture + Montant, ep = Montant * 0.5f;
            var mp = new Maillage { M = axes, EchelleUv = 0.5f, ZoneUv = plan ? null : ApparenceMagique.ZonePierre };
            for (int s = -1; s <= 1; s += 2)
            {
                float a0 = s * wi, a1 = s * wo;
                // socle plus large, puis montant jusqu'à la naissance de l'arc
                mp.Pave(new Vector3(Mathf.Min(a0, a1) - 0.05f, 0f, -ep - 0.05f), new Vector3(Mathf.Max(a0, a1) + 0.05f, 0.25f, ep + 0.05f));
                mp.Pave(new Vector3(Mathf.Min(a0, a1), 0.25f, -ep), new Vector3(Mathf.Max(a0, a1), Naissance, ep));
            }
            // arc en plein cintre : 9 voussoirs (léger joint entre eux)
            const int nv = 9;
            var c = new Vector3[8];
            for (int i = 0; i < nv; i++)
            {
                float t0 = Mathf.PI * i / nv + 0.006f, t1 = Mathf.PI * (i + 1) / nv - 0.006f;
                Vector3 i0 = new Vector3(Mathf.Cos(t0) * wi, Naissance + Mathf.Sin(t0) * wi, 0f), i1 = new Vector3(Mathf.Cos(t1) * wi, Naissance + Mathf.Sin(t1) * wi, 0f);
                Vector3 o0 = new Vector3(Mathf.Cos(t0) * wo, Naissance + Mathf.Sin(t0) * wo, 0f), o1 = new Vector3(Mathf.Cos(t1) * wo, Naissance + Mathf.Sin(t1) * wo, 0f);
                Vector3 av = new Vector3(0f, 0f, ep), ar = new Vector3(0f, 0f, -ep);
                c[0] = i0 + ar; c[1] = o0 + ar; c[2] = o1 + ar; c[3] = i1 + ar;
                c[4] = i0 + av; c[5] = o0 + av; c[6] = o1 + av; c[7] = i1 + av;
                mp.Hexa(c);
            }
            ApparenceMagique.Enfant(arche, "CsrArchePierre", mp.Construire("CsrArchePierre"), pierre);

            // cristaux incrustés : traversent le montant d'avant en arrière, pointe vers l'avant
            var mc = new Maillage();
            Quaternion versAvant = Quaternion.FromToRotation(Vector3.up, Vector3.forward);
            for (int s = -1; s <= 1; s += 2)
                foreach (float y in new[] { 0.6f, 1.5f })
                {
                    mc.M = axes * Matrix4x4.TRS(new Vector3(s * (wi + wo) * 0.5f, y, -ep - 0.04f), versAvant, Vector3.one);
                    mc.Prisme(Vector3.zero, 0.075f, 0.07f, ep * 2f + 0.06f, ep * 2f + 0.16f, 6);
                }
            // clé de voûte ×1,3
            mc.M = axes * Matrix4x4.TRS(new Vector3(0f, Naissance + (wi + wo) * 0.5f, -ep - 0.05f), versAvant, Vector3.one);
            mc.Prisme(Vector3.zero, 0.1f, 0.09f, ep * 2f + 0.08f, ep * 2f + 0.22f, 6);
            mc.M = Matrix4x4.identity;
            ApparenceMagique.Enfant(arche, "CsrArcheCristaux", mc.Construire("CsrArcheCristaux"), cristal);

            // voile : rectangle + demi-disque, deux faces
            var mv = new Maillage { M = axes, EchelleUv = 0.7f };
            float yb = 0.05f;
            for (int f = -1; f <= 1; f += 2)
            {
                Vector3 n = new Vector3(0f, 0f, f);
                Vector3 z = new Vector3(0f, 0f, f * 0.005f);
                mv.Quad(new Vector3(-wi, yb, 0f) + z, new Vector3(wi, yb, 0f) + z, new Vector3(wi, Naissance, 0f) + z, new Vector3(-wi, Naissance, 0f) + z, n);
                const int sec = 12;
                Vector3 o = new Vector3(0f, Naissance, 0f) + z;
                for (int i = 0; i < sec; i++)
                {
                    float t0 = Mathf.PI * i / sec, t1 = Mathf.PI * (i + 1) / sec;
                    mv.Tri(o, o + new Vector3(Mathf.Cos(t0) * wi, Mathf.Sin(t0) * wi, 0f), o + new Vector3(Mathf.Cos(t1) * wi, Mathf.Sin(t1) * wi, 0f), n);
                }
            }
            GameObject gv = ApparenceMagique.Enfant(arche, "CsrVoile", mv.Construire("CsrVoile"), voile);
            gv.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // petit cristal fantôme au milieu du voile
            float hf = Mathf.Max(0.2f, ApparenceMagique.HauteurCristal * 0.7f);
            Transform cf = ApparenceMagique.CristalJeu(arche, "CsrCristalVoile", new Vector3(0f, CentreVoile - hf * 0.5f, 0f), hf, voile);
            foreach (Renderer r in cf.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            int cases = AjouterCaseHaute(go, plan);
            int fantomes = plan ? ApparenceMagique.AjouterAuPlan(go, arche) : 0;   // plan : silhouette visible au placement
            if (!plan) go.AddComponent<PortailAnim>();
            Plugin.Log.LogInfo("[Portail] arche de pierre construite sur « " + go.name + " » (" + (plan ? "plan" : "objet") + ", " + masques +
                " rendu(s) d'origine masqué(s), boîte " + taille.x.ToString("F1") + " × " + taille.y.ToString("F1") + " × " + taille.z.ToString("F1") +
                " d'après " + source + ", axe " + (selonX ? "X" : "Z") + (plan ? ", " + fantomes + " rendu(s) ajouté(s) au fantôme du plan" : "") + ", case (0,2,0) : " + (cases > 0 ? "ajoutée" : cases == 0 ? "déjà présente" : "non ajoutée") + ").");
        }

        // Volume : case (0,2,0) ajoutée au-dessus de l'arche (3 cases de haut).
        //  - objet : occupy | obstacle (la case est pleine, comme une structure) ;
        //  - plan (le volume porte fantome) : fantome SEUL, comme ses cases (0,0,0) et (0,1,0). 0.1.1 (retour en jeu : « les
        //    Bricktrons ne terminent pas les portails ») : le plan recevait 38 = obstacle | occupy | fantome, une case
        //    pleine dans un plan qui n'en a aucune (cases fantômes seules, BuildGoal → volume.GetCases(VProperty.fantome)).
        //    Un plan déjà construit avec 38 (modèle d'une ancienne version, instance d'une sauvegarde) est réparé : bits
        //    occupy | obstacle retirés (ReparerPlan, aussi appelé par PortailPlanVerif sur chaque plan posé).
        // On ne recopie pas la case (0,1,0) de l'objet : le sens des autres bits (operation, appuis…) n'est pas assez sûr pour
        // les dupliquer en hauteur. VPropertyMask = 1 << VProperty. Boîte de sélection sur 3 cases.
        // Rend 1 si ajoutée ou réparée, 0 si déjà correcte, -1 si impossible.
        static int AjouterCaseHaute(GameObject go, bool plan)
        {
            int res = -1;
            try
            {
                long occ = (1L << (int)VProperty.occupy) | (1L << (int)VProperty.obstacle);
                long fant = 1L << (int)VProperty.fantome;
                MethodInfo add, rem; Type maskType;
                if (!MethodesVolume(out add, out rem, out maskType)) return -1;
                XYZ haut = new XYZ(0, 2, 0), milieu = new XYZ(0, 1, 0);
                var sb = new StringBuilder();
                foreach (VolumeDataComponent vdc in go.GetComponentsInChildren<VolumeDataComponent>(true))
                {
                    long mMilieu = 0, mHaut = 0, origine = 0; bool aHaut = false;
                    foreach (object kv in (System.Collections.IEnumerable)vdc)
                    {
                        XYZ x; long m;
                        if (!Entree(kv, out x, out m)) continue;
                        sb.Append(' ').Append(x.ToString()).Append('=').Append(NomMasque(maskType, m));
                        if (x.y < 2) origine |= m;   // cases d'origine seulement (la case haute peut porter un ancien masque)
                        if (x == milieu) mMilieu = m;
                        if (x == haut) { aHaut = true; mHaut = m; }
                    }
                    // critère explicite : l'appelant construit le plan Blueprints.CsrPortail (plan) ou l'objet ; les cases
                    // d'origine (y < 2) ne servent qu'à signaler un désaccord, jamais la case haute
                    bool estPlan = plan;
                    if (((origine & fant) != 0) != plan)
                        Plugin.Log.LogWarning("[Portail] « " + go.name + " » : construit comme " + (plan ? "plan" : "objet") + " mais ses cases d'origine " + ((origine & fant) != 0 ? "portent" : "ne portent pas") + " fantome ; le choix de l'appelant est gardé.");
                    long voulu = estPlan ? fant : occ;
                    if (aHaut && (mHaut & voulu) == voulu && (!estPlan || (mHaut & occ) == 0)) { res = Math.Max(res, 0); continue; }
                    if (estPlan && aHaut && (mHaut & occ) != 0 && rem != null)
                        rem.Invoke(vdc, new object[] { haut, Masque(maskType, mHaut & occ) });
                    if ((mHaut & voulu) != voulu)
                        add.Invoke(vdc, new object[] { haut, Masque(maskType, voulu) });
                    res = 1;
                    Plugin.Log.LogInfo("[Portail] case (0,2,0) de « " + go.name + " » (" + (estPlan ? "plan" : "objet") + ") : masque de (0,1,0) = " + NomMasque(maskType, mMilieu) +
                        ", masque précédent = " + (aHaut ? NomMasque(maskType, mHaut) : "aucun") + ", masque voulu = " + NomMasque(maskType, voulu) +
                        ", masque obtenu = " + NomMasque(maskType, LireMasque(vdc, haut)) + ".");
                }
                if (res >= 0)
                    foreach (BoxCollider bc in go.GetComponentsInChildren<BoxCollider>(true))
                    {
                        if (bc.transform != go.transform) continue;
                        float s = Mathf.Max(0.001f, Mathf.Abs(go.transform.lossyScale.y));
                        float voulu = 3f / s, bas = bc.center.y - bc.size.y * 0.5f;
                        if (bc.size.y < voulu - 0.01f) { bc.size = new Vector3(bc.size.x, voulu, bc.size.z); bc.center = new Vector3(bc.center.x, bas + voulu * 0.5f, bc.center.z); }
                    }
                Plugin.Log.LogInfo("[Portail] volume de « " + go.name + " » avant ajout :" + (sb.Length == 0 ? " (vide)" : sb.ToString()) + ".");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Portail] case (0,2,0) : " + (e.InnerException ?? e).Message); }
            return res;
        }

        // Plan posé (instance d'un modèle ou d'une sauvegarde) : retire occupy | obstacle de la case (0,2,0) si le volume est
        // un plan (cases fantômes). Rend vrai si une réparation a eu lieu.
        internal static bool ReparerPlan(GameObject go)
        {
            try
            {
                long occ = (1L << (int)VProperty.occupy) | (1L << (int)VProperty.obstacle);
                long fant = 1L << (int)VProperty.fantome;
                MethodInfo add, rem; Type maskType;
                if (!MethodesVolume(out add, out rem, out maskType) || rem == null) return false;
                XYZ haut = new XYZ(0, 2, 0);
                bool repare = false;
                foreach (VolumeDataComponent vdc in go.GetComponentsInChildren<VolumeDataComponent>(true))
                {
                    long mHaut = LireMasque(vdc, haut);
                    if ((mHaut & fant) == 0 || (mHaut & occ) == 0) continue;
                    rem.Invoke(vdc, new object[] { haut, Masque(maskType, mHaut & occ) });
                    repare = true;
                    Plugin.Log.LogInfo("[Portail] plan « " + go.name + " » réparé : case (0,2,0) " + NomMasque(maskType, mHaut) + " → " + NomMasque(maskType, LireMasque(vdc, haut)) + " (ancien masque d'une version précédente).");
                }
                return repare;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Portail] réparation du plan : " + (e.InnerException ?? e).Message); return false; }
        }

        static MethodInfo _add, _rem; static Type _maskType; static bool _methodesLues;
        static bool MethodesVolume(out MethodInfo add, out MethodInfo rem, out Type maskType)
        {
            if (!_methodesLues)
            {
                _methodesLues = true;
                _add = typeof(VolumeDataComponent).GetMethod("AddVPropertiesAt");
                _rem = typeof(VolumeDataComponent).GetMethod("RemoveVPropertiesAt");
                if (_add != null && _add.GetParameters().Length != 2) _add = null;
                if (_rem != null && _rem.GetParameters().Length != 2) _rem = null;
                _maskType = _add != null ? _add.GetParameters()[1].ParameterType : null;
                if (_rem == null) Plugin.Log.LogWarning("[Portail] VolumeDataComponent.RemoveVPropertiesAt introuvable : les anciens plans ne pourront pas être réparés.");
            }
            add = _add; rem = _rem; maskType = _maskType;
            return add != null && maskType != null;
        }

        static object Masque(Type maskType, long m)
        {
            return maskType.IsEnum ? Enum.ToObject(maskType, m) : Convert.ChangeType(m, maskType);
        }

        static bool Entree(object kv, out XYZ x, out long m)
        {
            x = default(XYZ); m = 0;
            Type kt = kv.GetType();
            PropertyInfo pk = kt.GetProperty("Key"), pv = kt.GetProperty("Value");
            object k = pk != null ? pk.GetValue(kv, null) : null;
            object v = pv != null ? pv.GetValue(kv, null) : null;
            if (!(k is XYZ) || v == null) return false;
            x = (XYZ)k; m = Convert.ToInt64(v);
            return true;
        }

        static long LireMasque(VolumeDataComponent vdc, XYZ cible)
        {
            foreach (object kv in (System.Collections.IEnumerable)vdc)
            {
                XYZ x; long m;
                if (Entree(kv, out x, out m) && x == cible) return m;
            }
            return 0;
        }

        static string NomMasque(Type maskType, long m)
        {
            try { if (maskType != null && maskType.IsEnum) return m + " (" + Enum.ToObject(maskType, m) + ")"; } catch { }
            return m.ToString();
        }

        // ---------------------------------------------------------------- lucioles
        static GameObject _modele;        // luciole « nettoyée », sous un parent inactif
        static Vector3 Echelle = Vector3.one;
        static bool _modeleFait;

        internal static GameObject ModeleLuciole()
        {
            if (_modeleFait && _modele != null) return _modele;
            _modeleFait = true;
            var parent = new GameObject("CsrModeleLucioles");
            parent.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(parent);
            GameObject g = null;
            var sb = new StringBuilder("[Portail] lucioles : ");
            try
            {
                Factory.AssetKey cle = ChercherLuciole(sb);
                if (Factory.Exist(cle))
                {
                    g = UnityEngine.Object.Instantiate(Factory.Peek(cle), parent.transform, false);
                    g.name = "CsrLuciole";
                    sb.Append("modèle ").Append(cle.ToString()).Append(", composants :");
                    foreach (Component k in g.GetComponentsInChildren<Component>(true)) if (k != null && !(k is Transform)) sb.Append(' ').Append(k.GetType().Name);
                    // destruction en plusieurs passes (dépendances RequireComponent) ; comportements d'abord
                    var retires = new List<string>();
                    for (int passe = 0; passe < 4; passe++)
                        foreach (Component k in g.GetComponentsInChildren<Component>(true))
                        {
                            if (k == null || Garder(k)) continue;
                            if (passe == 0 && (!(k is MonoBehaviour) || k.GetType().Name == "NetworkIdentity")) continue;   // NetworkIdentity après ses dépendants
                            string nom = k.GetType().Name;
                            try { UnityEngine.Object.DestroyImmediate(k); if (retires.Count < 40) retires.Add(nom); } catch { }
                        }
                    sb.Append(" ; retirés : ").Append(retires.Count == 0 ? "aucun" : string.Join(", ", retires.ToArray()));
                    int restants = 0;
                    foreach (Component k in g.GetComponentsInChildren<Component>(true)) if (k != null && !Garder(k)) restants++;
                    foreach (Light l in g.GetComponentsInChildren<Light>(true)) l.enabled = false;   // une seule lumière par portail
                    foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
                    // Sans son script, la luciole ne lance plus ses particules (playOnAwake faux ?) et sa lueur venait peut-être de
                    // la Light coupée : particules forcées en lecture automatique et en boucle ; visible = au moins un
                    // ParticleSystem qui émet (rendu actif) ou un MeshRenderer actif avec maillage et matière.
                    int nPs = 0, psVisibles = 0, forces = 0, maillages = 0, trainees = 0;
                    foreach (ParticleSystem ps in g.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        nPs++;
                        var main = ps.main;
                        if (!main.playOnAwake || !main.loop) { main.playOnAwake = true; main.loop = true; forces++; }
                        var tm = ps.trails;
                        if (tm.enabled) { tm.enabled = false; trainees++; }   // 0.2.0 : traînées de particules coupées aussi
                        var em = ps.emission;
                        var pr = ps.GetComponent<ParticleSystemRenderer>();
                        if (em.enabled && (em.rateOverTimeMultiplier > 0f || em.burstCount > 0) && pr != null && pr.enabled && pr.sharedMaterial != null) psVisibles++;
                    }
                    foreach (MeshRenderer mr in g.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        MeshFilter mf = mr.GetComponent<MeshFilter>();
                        if (mr.enabled && mr.sharedMaterial != null && mf != null && mf.sharedMesh != null) maillages++;
                    }
                    int traineesRestantes = 0;
                    foreach (TrailRenderer tr in g.GetComponentsInChildren<TrailRenderer>(true)) { tr.enabled = false; traineesRestantes++; }   // repli si indestructible
                    sb.Append(" ; gardés : ").Append(nPs).Append(" ParticleSystem (").Append(psVisibles).Append(" qui émettent, ").Append(forces)
                      .Append(" forcés en lecture auto + boucle), ").Append(maillages).Append(" MeshRenderer visible(s), ").Append(traineesRestantes)
                      .Append(" TrailRenderer (désactivé), ").Append(trainees).Append(" traînée(s) de particules coupée(s)");
                    if (restants > 0 || psVisibles + maillages == 0)
                    {
                        sb.Append(restants > 0 ? " ; " + restants + " composant(s) indestructible(s) : repli" : " ; rien de visible : repli");
                        UnityEngine.Object.DestroyImmediate(g); g = null;
                    }
                }
                else sb.Append("aucun modèle du jeu");
            }
            catch (Exception e) { sb.Append(" ; erreur : ").Append(e.Message); if (g != null) UnityEngine.Object.DestroyImmediate(g); g = null; }
            if (g == null) { g = LucioleRepli(parent.transform); sb.Append(" ; luciole de repli (particules)"); }
            if (g.GetComponent<LucioleFx>() == null) g.AddComponent<LucioleFx>();   // relance propre au recyclage
            g.transform.localPosition = Vector3.zero;
            Echelle = g.transform.localScale;
            _modele = g;
            Plugin.Log.LogInfo(sb.Append('.').ToString());
            return _modele;
        }

        static bool Garder(Component k)
        {
            // 0.2.0 (journal de test : « 1 TrailRenderer » gardé sur Environment.Firefly) : la traînée est retirée, critère
            // « lucioles sans traînée » de la fiche (TrailRenderer est un Renderer : exclu explicitement)
            if (k is TrailRenderer) return false;
            return k is Transform || k is MeshFilter || k is Renderer || k is ParticleSystem || k is Light;
        }

        // Retour partie 2 : « Environment.BricktronFirefly absente ». Les clés du jeu (Brix.External.Factories.Environment) sont
        // BricktronFirefly, Firefly, CrystalFirefly, MinitronFirefly… mais la fabrique « Environment » ne les contient pas
        // forcément toutes : on essaie ces noms dans l'ordre, puis tout asset de la fabrique dont le nom contient « firefly »,
        // et on journalise ce qui a été trouvé (sinon la luciole de repli reste utilisée).
        static readonly string[] NomsLuciole = { "BricktronFirefly", "Firefly", "MinitronFirefly", "CrystalFirefly", "BiftronFirefly" };
        static Factory.AssetKey ChercherLuciole(StringBuilder sb)
        {
            foreach (string n in NomsLuciole)
            {
                var k = new Factory.AssetKey("Environment", n);
                if (Factory.Exist(k)) { if (n != NomsLuciole[0]) sb.Append("Environment.").Append(NomsLuciole[0]).Append(" absente, "); return k; }
            }
            var vus = new List<string>();
            try
            {
                Factory f = CastleStoryRework.AI.Fabrique.FindFactory("Environment");
                if (f == null) { sb.Append("fabrique Environment absente, "); return new Factory.AssetKey("Environment", NomsLuciole[0]); }
                foreach (Factory.AssetKey k in f.AssetKeys)
                {
                    if (k.Name == null || k.Name.IndexOf("fire", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (vus.Count < 10) vus.Add(k.Name);
                    if (Factory.Exist(k)) { sb.Append("trouvée par son nom : ").Append(k.Name).Append(", "); return k; }
                }
            }
            catch (Exception e) { sb.Append("recherche : ").Append(e.Message).Append(", "); }
            sb.Append("aucune des clés ").Append(string.Join("/", NomsLuciole)).Append(" dans la fabrique Environment (noms avec « fire » : ")
              .Append(vus.Count == 0 ? "aucun" : string.Join(", ", vus.ToArray())).Append("), ");
            return new Factory.AssetKey("Environment", NomsLuciole[0]);
        }

        static GameObject LucioleRepli(Transform parent)
        {
            var g = new GameObject("CsrLuciole");
            g.transform.SetParent(parent, false);
            ParticleSystem ps = g.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.playOnAwake = true; main.duration = 1f;
            main.startLifetime = 0.5f; main.startSpeed = 0f; main.startSize = 0.09f;
            main.startColor = new Color(0.65f, 0.9f, 1f, 1f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 12;
            var em = ps.emission; em.enabled = true; em.rateOverTime = 14f;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.02f;
            var pr = g.GetComponent<ParticleSystemRenderer>();
            if (pr != null) { pr.sharedMaterial = ApparenceMagique.Particules(); pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; pr.receiveShadows = false; }
            return g;
        }

        // Activation d'une luciole recyclée, déjà placée : sans relance, sa traînée relierait l'ancienne position à la nouvelle
        internal static void Activer(Transform l, LucioleFx fx)
        {
            if (fx != null) fx.Relancer();
            else l.gameObject.SetActive(true);
        }

        internal static Transform NouvelleLuciole(Transform parent)
        {
            GameObject m = ModeleLuciole();
            if (m == null) return null;
            GameObject g = UnityEngine.Object.Instantiate(m, parent, false);
            g.name = "CsrLuciole";
            return g.transform;
        }

        // ---------------------------------------------------------------- nuées de passage (hôte)
        const int ParNuee = 12;
        sealed class Nuee
        {
            public readonly Transform[] L = new Transform[ParNuee];
            public readonly LucioleFx[] F = new LucioleFx[ParNuee];
            public readonly Vector3[] Loin = new Vector3[ParNuee];
            public Vector3 Centre;
            public float Debut, Duree;
            public bool Aspire, Active;
        }
        static readonly List<Nuee> _nuees = new List<Nuee>();
        static Transform _racineNuees;
        static int _actives;

        // Effets d'un passage : rend false si rien n'a pu être joué (l'appelant met alors le bris de cristal)
        internal static bool Passage(PortailMarqueur depart, Vector3 posDepart, PortailMarqueur arrivee, Vector3 posArrivee)
        {
            bool ok = false;
            float t = Time.time;
            ok |= Effet(depart, posDepart, true, t, 0.6f);
            ok |= Effet(arrivee, posArrivee, false, t, 1.2f);
            return ok;
        }

        // 0.2.0 : délai de passage chez l'hôte : aspiration au début de l'attente (durée = délai, 0,6 s au moins), puis
        // jaillissement à la téléportation
        internal static bool Depart(PortailMarqueur m, Vector3 pos, float duree) { return Effet(m, pos, true, Time.time, Mathf.Max(0.6f, duree)); }
        internal static bool Arrivee(PortailMarqueur m, Vector3 pos) { return Effet(m, pos, false, Time.time, 1.2f); }

        static bool Effet(PortailMarqueur m, Vector3 pos, bool aspire, float t, float duree)
        {
            try
            {
                Vector3 centre = m != null ? m.transform.position + Vector3.up * CentreVoile : pos + Vector3.up * 0.8f;
                if (m == null || t >= m.ProchainSon)
                {
                    if (m != null) m.ProchainSon = t + 0.5f;
                    if (m != null) Brix.Audio.SoundEngine.Play("Bricktron_Spawn", m.gameObject);
                    else Brix.Audio.SoundEngine.Play("Bricktron_Spawn");
                }
                if (m != null && t < m.ProchainNuee) return true;
                if (m != null) m.ProchainNuee = t + 0.3f;
                Nuee n = Libre();
                if (n == null) return true;
                n.Centre = centre; n.Debut = t; n.Aspire = aspire; n.Duree = duree; n.Active = true;
                for (int i = 0; i < ParNuee; i++)
                {
                    Vector3 d = UnityEngine.Random.onUnitSphere;
                    d.y = Mathf.Abs(d.y) * 0.6f;
                    n.Loin[i] = centre + d * UnityEngine.Random.Range(0.7f, 1.2f);
                    Transform l = n.L[i];
                    if (l == null) continue;
                    l.position = aspire ? n.Loin[i] : centre;
                    l.localScale = Echelle;
                    Activer(l, n.F[i]);   // traînées et particules effacées après le déplacement, puis activation
                }
                _actives++;
                return true;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Portail] effet de passage : " + e.Message); return false; }
        }

        static Nuee Libre()
        {
            if (_racineNuees == null)
            {
                _nuees.Clear(); _actives = 0;
                _racineNuees = new GameObject("CsrNuees").transform;
            }
            for (int i = 0; i < _nuees.Count; i++) if (!_nuees[i].Active) return _nuees[i];
            if (_nuees.Count >= 16) return null;
            var n = new Nuee();
            for (int i = 0; i < ParNuee; i++)
            {
                n.L[i] = NouvelleLuciole(_racineNuees);
                if (n.L[i] != null) { n.F[i] = n.L[i].GetComponent<LucioleFx>(); n.L[i].gameObject.SetActive(false); }
            }
            _nuees.Add(n);
            return n;
        }

        // chaque image (Plugin.Update) : rien à faire sans nuée active
        internal static void Tick()
        {
            if (_actives == 0) return;
            float t = Time.time;
            int actives = 0;
            for (int k = 0; k < _nuees.Count; k++)
            {
                Nuee n = _nuees[k];
                if (!n.Active) continue;
                float p = (t - n.Debut) / n.Duree;
                if (p >= 1f || _racineNuees == null)
                {
                    n.Active = false;
                    for (int i = 0; i < ParNuee; i++) if (n.L[i] != null) n.L[i].gameObject.SetActive(false);
                    continue;
                }
                actives++;
                for (int i = 0; i < ParNuee; i++)
                {
                    Transform l = n.L[i];
                    if (l == null) continue;
                    if (n.Aspire)
                    {
                        float e = p * p;   // accélère vers le voile
                        l.position = Vector3.Lerp(n.Loin[i], n.Centre, e) + Vector3.up * (Mathf.Sin((p + i * 0.13f) * 9f) * 0.08f * (1f - p));
                        l.localScale = Echelle * (1f - 0.8f * e);
                    }
                    else
                    {
                        float e = 1f - (1f - p) * (1f - p);   // jaillit puis ralentit
                        l.position = Vector3.Lerp(n.Centre, n.Loin[i], e) + Vector3.up * (0.25f * p);
                        l.localScale = Echelle * (p < 0.6f ? 1f : 1f - (p - 0.6f) / 0.4f);   // s'éteint sur la fin
                    }
                }
            }
            _actives = actives;
        }
    }

    // Animation du portail construit (ajouté au modèle de l'objet, jamais au plan)
    public class PortailAnim : MonoBehaviour
    {
        const int Max = 12;
        static int _imageVoile = -1;
        static Material _matVoile;
        static bool _voileSignale;

        Transform _arche, _cristal;
        PortailMarqueur _marqueur;   // 0.1.1 : mise en valeur au survol d'une destination dans la roue (PortailOrdre.Signale)
        Renderer _voile;
        Light _lumiere;
        readonly Transform[] _lucioles = new Transform[Max];
        readonly LucioleFx[] _fx = new LucioleFx[Max];
        readonly float[] _phase = new float[Max], _rayon = new float[Max], _haut = new float[Max], _vit = new float[Max];
        int _crees, _actives = -1;
        float _angle, _graine;
        bool _pret;

        void Start()
        {
            try
            {
                _marqueur = GetComponent<PortailMarqueur>();
                _arche = transform.Find("CsrArche");
                if (_arche == null) { enabled = false; return; }
                Transform v = _arche.Find("CsrVoile");
                if (v != null) _voile = v.GetComponent<Renderer>();
                // défilement : seulement sur la matière propre du voile (« CsrVoile »), jamais sur une matière partagée
                // (cristal du jeu si Voile() n'a rien pu créer)
                Material propre = ApparenceMagique.VoilePropre;
                if (_voile != null && _matVoile == null)
                {
                    if (propre != null && _voile.sharedMaterial == propre) _matVoile = propre;
                    else if (!_voileSignale)
                    {
                        _voileSignale = true;
                        Plugin.Log.LogInfo("[Portail] voile sans matière propre (« " + (_voile.sharedMaterial != null ? _voile.sharedMaterial.name : "aucune") + " ») : pas de défilement.");
                    }
                }
                _cristal = _arche.Find("CsrCristalVoile");
                var lg = new GameObject("CsrLumiere");
                lg.transform.SetParent(_arche, false);
                lg.transform.localPosition = new Vector3(0f, PortailArche.CentreVoile, 0f);
                _lumiere = lg.AddComponent<Light>();
                _lumiere.type = LightType.Point;
                _lumiere.color = new Color(0.45f, 0.7f, 1f);
                _lumiere.range = 4f;
                _lumiere.intensity = 1f;
                _lumiere.shadows = LightShadows.None;
                _graine = (transform.position.x * 7.3f + transform.position.z * 3.1f) % 10f;
                for (int i = 0; i < Max; i++)
                {
                    _phase[i] = i * 2.399f + _graine;
                    _rayon[i] = 0.45f + 0.45f * Mathf.Repeat(i * 0.618f + _graine * 0.1f, 1f);
                    _haut[i] = 0.4f + 1.9f * Mathf.Repeat(i * 0.381f + _graine * 0.07f, 1f);
                    _vit[i] = (0.5f + 0.4f * Mathf.Repeat(i * 0.271f, 1f)) * (i % 2 == 0 ? 1f : -1f);
                }
                _pret = true;
            }
            catch (Exception e) { enabled = false; Plugin.Log.LogWarning("[Portail] animation de l'arche : " + e.Message); }
        }

        void Update()
        {
            if (!_pret) return;
            float t = Time.time;
            if (_lumiere != null)
            {
                bool signale = _marqueur != null && PortailOrdre.Signale == _marqueur;
                bool on = Plugin.PortailLumiere.Value || signale;
                if (_lumiere.enabled != on) _lumiere.enabled = on;
                // 0.1.1 : ligne survolée dans le menu « traverser » : lumière forte et pulsation rapide
                if (signale) { _lumiere.intensity = 3f + 1.5f * Mathf.Sin(t * 10f); _lumiere.range = 7f; }
                else if (on) { _lumiere.intensity = 1f + 0.2f * Mathf.Sin(t * 2.4f + _graine); _lumiere.range = 4f; }
            }

            // lucioles d'ambiance : nombre lu en direct (0-12)
            int voulu = Mathf.Clamp(Plugin.PortailLucioles.Value, 0, Max);
            if (voulu != _actives)
            {
                while (_crees < voulu)
                {
                    Transform l = PortailArche.NouvelleLuciole(_arche);
                    if (l == null) break;
                    _fx[_crees] = l.GetComponent<LucioleFx>();
                    l.gameObject.SetActive(false);
                    _lucioles[_crees++] = l;
                }
                for (int i = 0; i < _crees; i++)
                {
                    Transform l = _lucioles[i];
                    if (l == null) continue;
                    if (i >= voulu) { if (l.gameObject.activeSelf) l.gameObject.SetActive(false); continue; }
                    if (l.gameObject.activeSelf) continue;
                    Placer(l, i, t);                    // position d'abord…
                    PortailArche.Activer(l, _fx[i]);    // …puis traînées/particules effacées et activation
                }
                _actives = voulu;
            }

            if (_voile != null && !_voile.isVisible) return;   // hors champ : pas de mouvement
            if (_matVoile != null && _imageVoile != Time.frameCount)
            {
                _imageVoile = Time.frameCount;   // matière partagée : un seul défilement par image
                _matVoile.mainTextureOffset = new Vector2(t * 0.04f, t * 0.11f);
            }
            if (_cristal != null)
            {
                _angle = Mathf.Repeat(_angle + (PortailOrdre.Signale != null && PortailOrdre.Signale == _marqueur ? 200f : 25f) * Time.deltaTime, 360f);
                _cristal.localRotation = Quaternion.Euler(0f, _angle, 0f);
            }
            int n = Mathf.Min(_actives, _crees);
            for (int i = 0; i < n; i++)
            {
                Transform l = _lucioles[i];
                if (l != null) Placer(l, i, t);
            }
        }

        void Placer(Transform l, int i, float t)
        {
            float a = _phase[i] + t * _vit[i];
            l.localPosition = new Vector3(Mathf.Cos(a) * _rayon[i], _haut[i] + 0.15f * Mathf.Sin(t * 1.3f + _phase[i]), Mathf.Sin(a) * _rayon[i] * 0.7f);
        }
    }

    // Relance d'une luciole recyclée (ajouté au modèle nettoyé ou de repli ; aucun Update)
    public class LucioleFx : MonoBehaviour
    {
        [NonSerialized] ParticleSystem[] _ps;
        [NonSerialized] TrailRenderer[] _tr;

        // à appeler une fois la luciole placée : efface traînées et particules, active, puis lance les particules
        internal void Relancer()
        {
            if (_ps == null) { _ps = GetComponentsInChildren<ParticleSystem>(true); _tr = GetComponentsInChildren<TrailRenderer>(true); }
            for (int i = 0; i < _tr.Length; i++) if (_tr[i] != null) _tr[i].Clear();
            for (int i = 0; i < _ps.Length; i++) if (_ps[i] != null) _ps[i].Clear(false);
            gameObject.SetActive(true);
            for (int i = 0; i < _ps.Length; i++) if (_ps[i] != null && !_ps[i].isPlaying) _ps[i].Play(false);
        }
    }
}

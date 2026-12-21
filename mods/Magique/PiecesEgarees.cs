// Castle Story Rework — Magique : suivi des pièces du kit de mage et retour au râtelier d'une pièce égarée.
//
// Retour en jeu (18/12) : après un râtelier mélangé puis des regroupements de râteliers, la baguette du mage n'apparaît
// plus dans le journal. Un accessoire laissé au sol n'est jamais ramassé par le jeu : une pièce perdue l'est pour de bon.
// Hôte seulement, toutes les 10 s :
//  - chaque pièce (hors modèles de fabrique) est classée : portée, sur un râtelier, tenue par un ouvrier, dans un
//    stockage, au sol ; chaque changement d'état est journalisé (plafonné) ;
//  - une pièce au sol à deux relevés de suite (20 s) est rangée dans le râtelier le plus proche de sa dernière colonie
//    connue qui a de la place, comme la trousse de Logistique sortie de la forge.
// 0.3.4 (retour du 21/12 : « la baguette du mage bâtisseur a disparu lors d'une demande de déséquipement ») : lâchée par le
// jeu, la baguette était relevée 47 m sous la cape et le chapeau, puis plus jamais : elle traverse le terrain. Deux fois par
// seconde, une pièce au sol passée sous le sol, plus de 4 m sous son dernier endroit sûr, est arrêtée et reposée sur le sol.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Game.AI;
using Brix.Game.Components;
using Brix.Game.Semantique;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;

namespace CastleStoryRework.Magique
{
    internal static class PiecesEgarees
    {
        const float Periode = 10f;
        const int MaxLignes = 200;
        const float PeriodeChute = 0.5f;
        const float ChuteMax = 4f;   // mètres sous le dernier endroit sûr

        class Suivi
        {
            public string Etat = "";
            public int AuSol;          // relevés de suite au sol
            public object Faction;     // dernière colonie connue (râtelier, porteur)
            public bool SansRatelierSignale;
            public string Nom = "";
            public bool Repere;        // Sur est connu
            public Vector3 Sur;        // dernier endroit sûr : porteur, râtelier, ou premier relevé au sol
            public Vector3 Vue;        // dernière position relevée
        }

        static readonly Dictionary<CsrMarqueMage, Suivi> _suivis = new Dictionary<CsrMarqueMage, Suivi>();
        static readonly List<CsrMarqueMage> _morts = new List<CsrMarqueMage>();
        static float _prochain, _prochaineChute;
        static int _lignes;

        static Type _affT; static PropertyInfo _facP; static bool _facCherche;

        internal static void Init()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { _suivis.Clear(); _prochain = 0f; _prochaineChute = 0f; };
            Plugin.Log.LogInfo("Patch OK : mage bâtisseur (pièces égarées : relevé et retour au râtelier)");
        }

        static object FactionDe(GameObject go)
        {
            try
            {
                if (!_facCherche)
                {
                    _facCherche = true;
                    _affT = AccessTools.TypeByName("Brix.Game.Components.AffiliationComponent");
                    _facP = _affT == null ? null : AccessTools.Property(_affT, "faction");
                }
                if (_facP == null || go == null) return null;
                Component a = go.GetComponent(_affT);
                return a == null ? null : _facP.GetValue(a, null);
            }
            catch { return null; }
        }

        static void Ligne(string s) { if (_lignes++ < MaxLignes) Plugin.Log.LogInfo(s); }

        static string Pos(Vector3 p) { return "(" + Mathf.RoundToInt(p.x) + ", " + Mathf.RoundToInt(p.y) + ", " + Mathf.RoundToInt(p.z) + ")"; }

        internal static void Tick()
        {
            float now = Time.realtimeSinceStartup;
            if (now >= _prochaineChute)
            {
                _prochaineChute = now + PeriodeChute;
                if (NetworkServer.active)
                {
                    try { Chutes(); }
                    catch (Exception e) { Ligne("[Mage] chute d'une pièce : " + e.Message); }
                }
            }
            if (now < _prochain) return;
            _prochain = now + Periode;
            if (!NetworkServer.active) return;
            try { Releve(); }
            catch (Exception e) { Ligne("[Mage] pièces égarées : " + e.Message); }
        }

        static void Chutes()
        {
            for (int i = 0; i < CsrMarqueMage.Vivantes.Count; i++)
            {
                CsrMarqueMage m = CsrMarqueMage.Vivantes[i];
                if (m == null) continue;
                GameObject go = m.gameObject;
                NetworkIdentity ni = go.GetComponent<NetworkIdentity>();
                if (ni == null || ni.netId.Value == 0) continue;

                Suivi s;
                if (!_suivis.TryGetValue(m, out s)) { s = new Suivi(); _suivis[m] = s; }
                s.Nom = go.name;
                s.Vue = go.transform.position;

                Tool t = go.GetComponent<Tool>();
                GameComponent gc = go.GetComponent<GameComponent>();
                Recepteur r = gc == null ? null : gc.ParentRecepteur;
                GameObject porteur = t != null && t.CurrentUser != null ? t.CurrentUser.gameObject : (r != null ? r.gameObject : null);
                if (porteur != null) { s.Sur = porteur.transform.position + Vector3.up * 0.5f; s.Repere = true; continue; }
                if (!go.activeInHierarchy) continue;
                if (!s.Repere) { s.Sur = s.Vue; s.Repere = true; continue; }
                if (s.Vue.y > s.Sur.y - ChuteMax) continue;
                // relecture : une chute normale (mur démoli, porteur tombé) se termine sur le sol, sous Sur ; seule une pièce
                // passée sous ce sol est reprise, et reposée dessus. Sans sol sous Sur (vide), elle revient à Sur.
                Vector3 cible;
                float sol;
                if (Sol(s.Sur, out sol))
                {
                    if (s.Vue.y > sol - 1f) continue;
                    cible = new Vector3(s.Sur.x, sol + 0.3f, s.Sur.z);
                }
                else cible = s.Sur;

                // figée sur place jusqu'au râtelier : la physique du jeu reprend au prochain lâcher
                Rigidbody rb = go.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    if (!rb.isKinematic) { rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
                    rb.isKinematic = true;
                    rb.position = cible;
                }
                go.transform.position = cible;
                Ligne("[Mage] pièce « " + go.name + " » passée sous le sol à " + Pos(s.Vue) + " : reposée près de l'endroit du lâcher " + Pos(cible) + ".");
                s.Vue = cible;
                s.Sur = cible;
            }
        }

        // premier obstacle fixe (terrain, blocs : sans Rigidbody) sous p ; les Bricktrons et les objets lâchés sont ignorés
        static bool Sol(Vector3 p, out float y)
        {
            y = 0f;
            float best = float.MaxValue;
            RaycastHit[] hits = Physics.RaycastAll(p + Vector3.up * 0.5f, Vector3.down, 300f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i].collider;
                if (c == null || c.attachedRigidbody != null) continue;
                if (hits[i].distance < best) { best = hits[i].distance; y = hits[i].point.y; }
            }
            return best < float.MaxValue;
        }

        static void Releve()
        {
            _morts.Clear();
            foreach (KeyValuePair<CsrMarqueMage, Suivi> kv in _suivis)
                if (kv.Key == null)
                {
                    _morts.Add(kv.Key);
                    Ligne("[Mage] pièce « " + kv.Value.Nom + " » détruite (dernier état : " + kv.Value.Etat + ", vue à " + Pos(kv.Value.Vue) + ").");
                }
            for (int i = 0; i < _morts.Count; i++) _suivis.Remove(_morts[i]);

            for (int i = 0; i < CsrMarqueMage.Vivantes.Count; i++)
            {
                CsrMarqueMage m = CsrMarqueMage.Vivantes[i];
                if (m == null) continue;
                GameObject go = m.gameObject;
                // modèles de fabrique : jamais apparus sur le réseau
                NetworkIdentity ni = go.GetComponent<NetworkIdentity>();
                if (ni == null || ni.netId.Value == 0) continue;

                Suivi s;
                if (!_suivis.TryGetValue(m, out s)) { s = new Suivi(); _suivis[m] = s; }

                string etat; bool auSol = false;
                Tool t = go.GetComponent<Tool>();
                GameComponent gc = go.GetComponent<GameComponent>();
                Recepteur r = gc == null ? null : gc.ParentRecepteur;
                if (t != null && t.CurrentUser != null)
                {
                    etat = "portée par " + t.CurrentUser.name;
                    s.Faction = FactionDe(t.CurrentUser) ?? s.Faction;
                }
                else if (r != null)
                {
                    GameObject rg = r.gameObject;
                    if (rg.GetComponent<ToolRack>() != null) etat = "sur le râtelier « " + rg.name + " »";
                    else if (rg.GetComponent<Labor>() != null) etat = "tenue par " + rg.name;
                    else etat = "rangée dans « " + rg.name + " »";
                    s.Faction = FactionDe(rg) ?? s.Faction;
                }
                else if (!go.activeInHierarchy) etat = "inactive, hors de tout stockage";
                else { etat = "au sol"; auSol = true; }

                if (etat != s.Etat)
                {
                    Ligne("[Mage] pièce « " + go.name + " » : " + etat + (auSol ? " à " + Pos(go.transform.position) : "") + ".");
                    s.Etat = etat;
                }
                s.AuSol = auSol ? s.AuSol + 1 : 0;
                if (s.AuSol >= 2) RendreAuRatelier(go, s);
            }
        }

        static void RendreAuRatelier(GameObject go, Suivi s)
        {
            IDescriptor d = go.GetComponent<IDescriptor>();
            if (d == null) return;
            Vector3 pos = go.transform.position;
            ToolRack best = null; float bd = float.MaxValue; int vus = 0;
            foreach (ToolRack tr in UnityEngine.Object.FindObjectsOfType<ToolRack>())
            {
                if (tr == null || !tr.isActiveAndEnabled || tr.recepteur == null) continue;
                // colonie inconnue : n'importe quel râtelier
                if (s.Faction != null && !Equals(FactionDe(tr.gameObject), s.Faction)) continue;
                vus++;
                if (!tr.recepteur.HasRoomFor(d)) continue;
                float dist = (tr.transform.position - pos).sqrMagnitude;
                if (dist < bd) { bd = dist; best = tr; }
            }
            if (best == null)
            {
                if (!s.SansRatelierSignale)
                {
                    s.SansRatelierSignale = true;
                    Ligne("[Mage] pièce « " + go.name + " » au sol à " + Pos(pos) + " : " +
                          (vus == 0 ? "aucun râtelier dans la colonie" : "aucun des " + vus + " râteliers n'a de place") +
                          " (nouvel essai toutes les " + (int)Periode + " s).");
                }
                return;
            }
            best.recepteur.AddObject(go, false);
            s.SansRatelierSignale = false;
            s.AuSol = 0;
            Ligne("[Mage] pièce « " + go.name + " » égarée au sol à " + Pos(pos) + " : rangée dans le râtelier « " +
                  best.gameObject.name + " » (" + Mathf.RoundToInt(Mathf.Sqrt(bd)) + " m).");
        }
    }
}

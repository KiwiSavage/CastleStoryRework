// Castle Story Rework — Magique : suivi des pièces du kit de mage et retour au râtelier d'une pièce égarée.
//
// Retour en jeu (18/12) : après un râtelier mélangé puis des regroupements de râteliers, la baguette du mage n'apparaît
// plus dans le journal. Un accessoire laissé au sol n'est jamais ramassé par le jeu : une pièce perdue l'est pour de bon.
// Hôte seulement, toutes les 10 s :
//  - chaque pièce (hors modèles de fabrique) est classée : portée, sur un râtelier, tenue par un ouvrier, dans un
//    stockage, au sol ; chaque changement d'état est journalisé (plafonné) ;
//  - une pièce au sol à deux relevés de suite (20 s) est rangée dans le râtelier le plus proche de sa dernière colonie
//    connue qui a de la place, comme la trousse de Logistique sortie de la forge.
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

        class Suivi
        {
            public string Etat = "";
            public int AuSol;          // relevés de suite au sol
            public object Faction;     // dernière colonie connue (râtelier, porteur)
            public bool SansRatelierSignale;
        }

        static readonly Dictionary<CsrMarqueMage, Suivi> _suivis = new Dictionary<CsrMarqueMage, Suivi>();
        static readonly List<CsrMarqueMage> _morts = new List<CsrMarqueMage>();
        static float _prochain;
        static int _lignes;

        static Type _affT; static PropertyInfo _facP; static bool _facCherche;

        internal static void Init()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { _suivis.Clear(); _prochain = 0f; };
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
            if (now < _prochain) return;
            _prochain = now + Periode;
            if (!NetworkServer.active) return;
            try { Releve(); }
            catch (Exception e) { Ligne("[Mage] pièces égarées : " + e.Message); }
        }

        static void Releve()
        {
            _morts.Clear();
            foreach (CsrMarqueMage m in _suivis.Keys) if (m == null) _morts.Add(m);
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

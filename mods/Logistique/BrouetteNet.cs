// Brouettes en multijoueur (v0.37).
// Le jeu ne synchronise pas la position d'une palette (objet posé) : la brouette poussée ne bougeait que chez l'hôte.
// L'hôte envoie donc lui-même, 6 fois par seconde, la position des brouettes qui bougent (message réseau du plugin,
// n° 9431) ; chez les autres joueurs, la brouette glisse vers cette position et sa roue tourne d'autant.
// 0.1.2 : poignée de main (modèle : Meteo/MeteoNet.cs). Un invité qui a Logistique s'annonce à l'hôte (message n° 9438,
// dans un paquet à lui, à 2 et 12 s après l'enregistrement d'un client puis toutes les 20 s pendant 5 min, jusqu'à
// l'accusé de l'hôte, sur le même n°) ; l'hôte n'envoie les positions qu'aux connexions annoncées
// (conn.Send), jamais à un invité sans le plugin (qui journaliserait « Unknown message ID »). Un invité qui ne s'annonce
// pas en 60 s est signalé (journal et bandeau). Tous les joueurs doivent quand même avoir le plugin : l'objet réseau de
// la brouette est inconnu d'un invité sans lui.
// 0.1.2 (rails et wagons) : la position des wagons (WagonCsr) passe par le même message n° 9431 ; l'invité reconnaît
// l'objet à son composant (brouette ou wagon). Aucun nouveau numéro de message.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using CastleStoryRework.AI;

namespace CastleStoryRework.Logistique
{
    public class BrouetteNetMsg : MessageBase
    {
        public NetworkInstanceId id;
        public Vector3 pos;
        public Quaternion rot;
        public float wheel;

        // pas de « weaver » pour le plugin : écriture à la main
        public override void Serialize(NetworkWriter w) { w.Write(id); w.Write(pos); w.Write(rot); w.Write(wheel); }
        public override void Deserialize(NetworkReader r) { id = r.ReadNetworkId(); pos = r.ReadVector3(); rot = r.ReadQuaternion(); wheel = r.ReadSingle(); }
    }

    public static class BrouetteNet
    {
        public const short MsgId = 9431;
        public const short MsgAnnonce = 9438;
        static float _nextSend;
        static readonly HashSet<NetworkClient> _registered = new HashSet<NetworkClient>();
        static readonly Dictionary<BrouetteObjet, Vector3> _sent = new Dictionary<BrouetteObjet, Vector3>();
#if CSR_ESSAI   // rails et wagons : version d'essai seulement
        static readonly Dictionary<WagonCsr, Vector3> _sentW = new Dictionary<WagonCsr, Vector3>();   // 0.1.2 : wagons
#else
        static readonly Dictionary<MonoBehaviour, Vector3> _sentW = new Dictionary<MonoBehaviour, Vector3>();   // toujours vide
#endif
        static readonly BrouetteNetMsg _msg = new BrouetteNetMsg();   // réutilisé : pas d'allocation par brouette envoyée
        static readonly UnityEngine.Networking.NetworkSystem.EmptyMessage _annonce = new UnityEngine.Networking.NetworkSystem.EmptyMessage();
        static bool _logged, _errLogged;

        // invité : annonces à 2 et 12 s après l'enregistrement d'un client, puis toutes les 20 s pendant 5 min, jusqu'à
        // l'accusé de l'hôte (même n° 9438 en retour) ; seul moyen de couvrir un hôte qui charge lentement
        static bool _annonceActive, _accuseRecu;
        static int _annoncesEnvoyees;
        static float _debutAnnonce, _prochaineAnnonce;
        const float DureeAnnonces = 300f;

        // hôte : connexions annoncées, premières vues des autres, connexions déjà signalées
        static readonly List<NetworkConnection> _annoncees = new List<NetworkConnection>();
        static readonly Dictionary<int, float> _vues = new Dictionary<int, float>();
        static readonly HashSet<int> _signalees = new HashSet<int>();
        static readonly HashSet<int> _presentes = new HashSet<int>();   // réutilisés chaque seconde (pas d'allocation)
        static readonly List<int> _aRetirer = new List<int>();
        static float _prochainControleHote;

        internal static void Tick()
        {
            try
            {
                if (Brouette.IsGuest) { Register(); TickInvite(); }
                else if (NetworkServer.active) { TickHote(); Send(); }
                else if (_annoncees.Count > 0 || _vues.Count > 0 || _sent.Count > 0 || _sentW.Count > 0) { _annoncees.Clear(); _vues.Clear(); _signalees.Clear(); _sent.Clear(); _sentW.Clear(); }
            }
            catch (Exception e) { if (!_errLogged) { _errLogged = true; Plugin.Log.LogWarning("[Brouette] réseau : " + e.Message); } }
        }

        // ---------------------------------------------------------------- hôte
        // Gestionnaire d'annonce enregistré dès que le serveur est actif, sans attendre de brouette ni la partie, et
        // revérifié chaque seconde (NetworkServer.Shutdown recrée le serveur à chaque partie). Oubli des connexions
        // fermées (et de leurs n° de connexion, réutilisés), signalement des invités qui ne s'annoncent pas.
        static void TickHote()
        {
            float reel = Time.realtimeSinceStartup;
            if (reel < _prochainControleHote) return;
            _prochainControleHote = reel + 1f;
            if (!NetworkServer.handlers.ContainsKey(MsgAnnonce)) NetworkServer.RegisterHandler(MsgAnnonce, RecevoirAnnonce);
            for (int n = _annoncees.Count - 1; n >= 0; n--)
            {
                NetworkConnection c = _annoncees[n];
                if (c == null || !c.isConnected) _annoncees.RemoveAt(n);
            }
            var conns = NetworkServer.connections;
            _presentes.Clear();
            for (int n = 0; n < conns.Count; n++)
            {
                NetworkConnection c = conns[n];
                if (c != null && c.isConnected) _presentes.Add(c.connectionId);
            }
            _aRetirer.Clear();
            foreach (int id in _vues.Keys) if (!_presentes.Contains(id)) _aRetirer.Add(id);   // KeyCollection : énumérateur struct
            for (int n = 0; n < _aRetirer.Count; n++) _vues.Remove(_aRetirer[n]);
            _signalees.RemoveWhere(PasPresente);
            for (int n = 0; n < conns.Count; n++)
            {
                NetworkConnection c = conns[n];
                if (c == null || !c.isConnected || c.hostId < 0) continue;   // hostId -1 : client local de l'hôte
                if (!c.isReady || _annoncees.Contains(c)) continue;   // délai compté une fois la connexion prête
                float vu;
                if (!_vues.TryGetValue(c.connectionId, out vu)) { _vues[c.connectionId] = reel; continue; }
                if (reel - vu > 60f && _signalees.Add(c.connectionId))
                {
                    Plugin.Log.LogInfo("[Brouette] réseau : la connexion n° " + c.connectionId + " ne s'est pas annoncée en 60 s " +
                        "(plugin Logistique absent chez ce joueur ?) : elle ne reçoit pas les positions des brouettes.");
                    BrouetteBandeau.Long("Un joueur n'a pas le plugin Logistique : il ne voit pas les brouettes bouger.",
                                         "A player does not have the Logistique plugin: they do not see wheelbarrows move.");
                }
            }
        }

        static readonly Predicate<int> PasPresente = id => !_presentes.Contains(id);   // délégué créé une fois

        static void RecevoirAnnonce(NetworkMessage m)
        {
            try
            {
                NetworkConnection c = m.conn;
                if (c == null || c.hostId < 0) return;   // client local de l'hôte : jamais compté comme invité
                bool deja = _annoncees.Contains(c);
                if (!deja) _annoncees.Add(c);
                _vues.Remove(c.connectionId);
                bool signalee = _signalees.Remove(c.connectionId);
                _sent.Clear(); _sentW.Clear();   // toutes les positions repartent tout de suite (au prochain Send)
                // accusé de réception (même n°) : l'invité arrête ses annonces ; paquet isolé, comme l'annonce
                c.FlushChannels();
                c.Send(MsgAnnonce, _annonce);
                c.FlushChannels();
                if (deja) return;
                Plugin.Log.LogInfo("[Brouette] réseau : la connexion n° " + c.connectionId + (signalee ? " a finalement Logistique" : " a Logistique") + " : elle reçoit les positions des brouettes.");
            }
            catch (Exception e) { if (!_errLogged) { _errLogged = true; Plugin.Log.LogWarning("[Brouette] réseau (annonce reçue) : " + e.Message); } }
        }

        // position des brouettes qui ont bougé, aux seules connexions annoncées
        static void Send()
        {
            if (_annoncees.Count == 0) return;   // personne d'autre avec le plugin
            if (Time.realtimeSinceStartup < _nextSend) return;
            _nextSend = Time.realtimeSinceStartup + 0.16f;
            foreach (BrouetteObjet b in Brouette.Barrows)
            {
                if (b == null) continue;
                Vector3 last;
                Vector3 p = b.transform.position;
                if (_sent.TryGetValue(b, out last) && (last - p).sqrMagnitude < 0.0004f) continue;
                NetworkIdentity ni = b.GetComponent<NetworkIdentity>();
                if (ni == null || ni.netId.IsEmpty()) continue;
                _sent[b] = p;
                _msg.id = ni.netId; _msg.pos = p; _msg.rot = b.transform.rotation; _msg.wheel = b.wheelAngle;
                for (int n = 0; n < _annoncees.Count; n++)
                {
                    NetworkConnection c = _annoncees[n];
                    if (c != null && c.isConnected) c.Send(MsgId, _msg);
                }
            }
#if CSR_ESSAI
            // 0.1.2 : wagons (même message, roue à 0) ; relecture : un wagon désactivé (pool, chargement) quitte Tous,
            // sa position mémorisée est oubliée (tout repart une fois, sans allocation)
            if (_sentW.Count > WagonCsr.Tous.Count) _sentW.Clear();
            foreach (WagonCsr w in WagonCsr.Tous)
            {
                if (w == null) continue;
                Vector3 last;
                Vector3 p = w.transform.position;
                if (_sentW.TryGetValue(w, out last) && (last - p).sqrMagnitude < 0.0004f) continue;
                NetworkIdentity ni = w.GetComponent<NetworkIdentity>();
                if (ni == null || ni.netId.IsEmpty()) continue;
                _sentW[w] = p;
                _msg.id = ni.netId; _msg.pos = p; _msg.rot = w.transform.rotation; _msg.wheel = 0f;
                for (int n = 0; n < _annoncees.Count; n++)
                {
                    NetworkConnection c = _annoncees[n];
                    if (c != null && c.isConnected) c.Send(MsgId, _msg);
                }
            }
#endif
        }

        // ---------------------------------------------------------------- invité
        // réception ; un nouveau client (connexion à une partie) relance les annonces
        static void Register()
        {
            float reel = Time.realtimeSinceStartup;
            if (reel >= _prochainePurge)
            {
                _prochainePurge = reel + 1f;
                _registered.RemoveWhere(ClientMort);   // clients des parties quittées
            }
            foreach (NetworkClient c in NetworkClient.allClients)
            {
                if (c == null) continue;
                bool connecte = c.isConnected;
                if (_registered.Contains(c))
                {
                    // même instance reconnectée : les annonces repartent
                    bool avant;
                    if (connecte && _etaitConnecte.TryGetValue(c, out avant) && !avant) RelancerAnnonces();
                    _etaitConnecte[c] = connecte;
                    continue;
                }
                c.RegisterHandler(MsgId, OnMsg);
                c.RegisterHandler(MsgAnnonce, RecevoirAccuse);
                _registered.Add(c);
                _etaitConnecte[c] = connecte;
                RelancerAnnonces();
                if (!_logged) { _logged = true; Plugin.Log.LogInfo("[Brouette] réseau : réception des positions de brouettes activée."); }
            }
        }

        static readonly Dictionary<NetworkClient, bool> _etaitConnecte = new Dictionary<NetworkClient, bool>();
        static float _prochainePurge;
        static readonly Predicate<NetworkClient> ClientMort = c =>
        {
            if (c != null && NetworkClient.allClients.Contains(c)) return false;
            if (c != null) _etaitConnecte.Remove(c);
            return true;
        };

        static void RelancerAnnonces()
        {
            _annonceActive = true;
            _accuseRecu = false;
            _annoncesEnvoyees = 0;
            _debutAnnonce = Time.realtimeSinceStartup;
            _prochaineAnnonce = _debutAnnonce + 2f;
        }

        static void TickInvite()
        {
            if (!_annonceActive) return;
            float reel = Time.realtimeSinceStartup;
            if (reel < _prochaineAnnonce) return;
            if (_accuseRecu || reel - _debutAnnonce > DureeAnnonces)
            {
                _annonceActive = false;
                if (!_accuseRecu) Plugin.Log.LogInfo("[Brouette] réseau : pas d'accusé de l'hôte en 5 min (plugin Logistique absent chez l'hôte ?) : annonces arrêtées.");
                return;
            }
            _annoncesEnvoyees++;
            _prochaineAnnonce = _annoncesEnvoyees == 1 ? _debutAnnonce + 12f : reel + 20f;
            int n = 0;
            foreach (NetworkClient c in NetworkClient.allClients)
            {
                if (c == null || !c.isConnected || c.connection == null) continue;
                // un n° de message inconnu fait jeter la suite du paquet chez l'hôte (HandleReader) : annonce isolée
                c.connection.FlushChannels();
                c.Send(MsgAnnonce, _annonce);
                c.connection.FlushChannels();
                n++;
            }
            if (_annoncesEnvoyees <= 3 || _annoncesEnvoyees % 5 == 0)
                Plugin.Log.LogInfo("[Brouette] réseau : annonce à l'hôte (n° " + _annoncesEnvoyees + ", " + n + " connexion(s)).");
        }

        static void RecevoirAccuse(NetworkMessage m)
        {
            if (_accuseRecu) return;
            _accuseRecu = true;
            Plugin.Log.LogInfo("[Brouette] réseau : l'hôte a Logistique (accusé reçu après " + _annoncesEnvoyees + " annonce(s)).");
        }

        static void OnMsg(NetworkMessage m)
        {
            try
            {
                var msg = m.ReadMessage<BrouetteNetMsg>();
                GameObject go = ClientScene.FindLocalObject(msg.id);
                if (go == null) return;
                BrouetteObjet b = go.GetComponent<BrouetteObjet>();
                if (b == null)
                {
#if CSR_ESSAI
                    // 0.1.2 : wagon (rails et wagons), même message
                    WagonCsr w = go.GetComponent<WagonCsr>();
                    if (w == null) return;
                    if (w.netTime <= 0f || (w.transform.position - msg.pos).sqrMagnitude > 25f) { go.transform.position = msg.pos; go.transform.rotation = msg.rot; }
                    w.netPos = msg.pos; w.netRot = msg.rot; w.netTime = Time.realtimeSinceStartup;
#endif
                    return;
                }
                if (b.netTime <= 0f || (b.transform.position - msg.pos).sqrMagnitude > 25f) { go.transform.position = msg.pos; go.transform.rotation = msg.rot; }
                b.netPos = msg.pos; b.netRot = msg.rot; b.netWheel = msg.wheel; b.netTime = Time.realtimeSinceStartup;
            }
            catch (Exception e) { if (!_errLogged) { _errLogged = true; Plugin.Log.LogWarning("[Brouette] réseau (réception) : " + e.Message); } }
        }

        // chez les autres joueurs, chaque image : la brouette rejoint la position reçue
        internal static void Follow(BrouetteObjet b)
        {
            if (!Brouette.IsGuest || b.netTime <= 0f) return;
            float k = Mathf.Clamp01(Time.deltaTime * 10f);
            Vector3 before = b.transform.position;
            b.transform.position = Vector3.Lerp(b.transform.position, b.netPos, k);
            Brouette.Rolling(b, (b.transform.position - before).sqrMagnitude > 0.000004f);   // bruit de roue chez l'invité aussi
            b.transform.rotation = Quaternion.Slerp(b.transform.rotation, b.netRot, k);
            b.wheelAngle = Mathf.LerpAngle(b.wheelAngle, b.netWheel, k);
            Transform w = b.Wheel;
            if (w != null) w.localRotation = Quaternion.Euler(b.wheelAngle, 0f, 0f);
        }
    }
}

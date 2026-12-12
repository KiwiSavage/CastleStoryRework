// Brouettes en multijoueur (v0.37).
// Le jeu ne synchronise pas la position d'une palette (objet posé) : la brouette poussée ne bougeait que chez l'hôte.
// L'hôte envoie donc lui-même, 6 fois par seconde, la position des brouettes qui bougent (message réseau du plugin,
// n° 9431) ; chez les autres joueurs, la brouette glisse vers cette position et sa roue tourne d'autant.
// Les deux joueurs doivent avoir le plugin (c'est le cas avec Exporter-MAJ).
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
        static float _nextSend;
        static readonly HashSet<NetworkClient> _registered = new HashSet<NetworkClient>();
        static readonly Dictionary<BrouetteObjet, Vector3> _sent = new Dictionary<BrouetteObjet, Vector3>();
        static bool _logged, _errLogged;

        internal static void Tick()
        {
            try
            {
                if (Brouette.IsGuest) Register();
                else if (NetworkServer.active) Send();
            }
            catch (Exception e) { if (!_errLogged) { _errLogged = true; Plugin.Log.LogWarning("[Brouette] réseau : " + e.Message); } }
        }

        // hôte : position des brouettes qui ont bougé
        static void Send()
        {
            if (Time.realtimeSinceStartup < _nextSend) return;
            _nextSend = Time.realtimeSinceStartup + 0.16f;
            if (NetworkServer.connections.Count < 2) return;   // personne d'autre
            foreach (BrouetteObjet b in Brouette.Barrows)
            {
                if (b == null) continue;
                Vector3 last;
                Vector3 p = b.transform.position;
                if (_sent.TryGetValue(b, out last) && (last - p).sqrMagnitude < 0.0004f) continue;
                NetworkIdentity ni = b.GetComponent<NetworkIdentity>();
                if (ni == null || ni.netId.IsEmpty()) continue;
                _sent[b] = p;
                NetworkServer.SendToAll(MsgId, new BrouetteNetMsg { id = ni.netId, pos = p, rot = b.transform.rotation, wheel = b.wheelAngle });
            }
        }

        // autres joueurs : réception
        static void Register()
        {
            foreach (NetworkClient c in NetworkClient.allClients)
            {
                if (c == null || _registered.Contains(c)) continue;
                c.RegisterHandler(MsgId, OnMsg);
                _registered.Add(c);
                if (!_logged) { _logged = true; Plugin.Log.LogInfo("[Brouette] réseau : réception des positions de brouettes activée."); }
            }
        }

        static void OnMsg(NetworkMessage m)
        {
            try
            {
                var msg = m.ReadMessage<BrouetteNetMsg>();
                GameObject go = ClientScene.FindLocalObject(msg.id);
                if (go == null) return;
                BrouetteObjet b = go.GetComponent<BrouetteObjet>();
                if (b == null) return;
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

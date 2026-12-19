// Multijoueur : l'hôte fait pousser les cases semées et envoie leur état aux invités (message UNet n° 9433).
// Poignée de main comme Météo : un invité qui a Agriculture s'annonce (n° 9440, seul dans son paquet : un hôte sans le
// plugin jette le reste d'un paquet portant un numéro inconnu) ; l'hôte n'envoie qu'aux connexions annoncées.
// Envoi : liste complète à l'annonce, puis à chaque semis, changement de stade, maturité et retrait (lots de 50 cases
// au plus par message, pour rester sous la taille d'un paquet).
// Un invité sans le plugin voit les plantes du jeu figées à leur dernière taille (le jeu ne synchronise pas la croissance).
using System;
using System.Collections.Generic;
using Brix.Engine;
using Brix.Engine.Nature;
using UnityEngine;
using UnityEngine.Networking;

namespace CastleStoryRework.Agriculture
{
    public class AgricultureNetMsg : MessageBase
    {
        public bool complet;            // premier lot d'un envoi complet : l'invité oublie sa liste avant
        public int nombre;
        public int[] x = new int[AgricultureNet.Lot], y = new int[AgricultureNet.Lot], z = new int[AgricultureNet.Lot];
        public float[] croissance = new float[AgricultureNet.Lot];
        public byte[] type = new byte[AgricultureNet.Lot];
        public bool[] retiree = new bool[AgricultureNet.Lot];

        public override void Serialize(NetworkWriter w)
        {
            w.Write(complet);
            w.Write((short)nombre);
            for (int n = 0; n < nombre; n++)
            {
                w.Write(x[n]); w.Write(y[n]); w.Write(z[n]);
                w.Write(croissance[n]); w.Write(type[n]); w.Write(retiree[n]);
            }
        }

        public override void Deserialize(NetworkReader r)
        {
            complet = r.ReadBoolean();
            nombre = Mathf.Clamp(r.ReadInt16(), 0, AgricultureNet.Lot);
            for (int n = 0; n < nombre; n++)
            {
                x[n] = r.ReadInt32(); y[n] = r.ReadInt32(); z[n] = r.ReadInt32();
                croissance[n] = r.ReadSingle(); type[n] = r.ReadByte(); retiree[n] = r.ReadBoolean();
            }
        }
    }

    internal static class AgricultureNet
    {
        public const short MsgId = 9433;
        public const short MsgAnnonce = 9440;
        public const int Lot = 50;

        static readonly HashSet<NetworkClient> _enregistres = new HashSet<NetworkClient>();
        static readonly AgricultureNetMsg _msg = new AgricultureNetMsg();
        static readonly UnityEngine.Networking.NetworkSystem.EmptyMessage _annonce = new UnityEngine.Networking.NetworkSystem.EmptyMessage();
        static readonly Predicate<NetworkClient> _clientDisparu = ClientDisparu;
        static float _prochainEnregistrement, _debut, _prochaineAnnonce, _prochainControleHote;
        static int _annoncesEnvoyees;
        static bool _etatRecu, _avertiSansHote, _erreur;
        const float AnnonceIntervalle = 20f, AnnonceDuree = 300f;

        static readonly List<NetworkConnection> _annoncees = new List<NetworkConnection>();
        static readonly List<NetworkConnection> _destinataires = new List<NetworkConnection>(1);

        internal static bool EstInvite { get { return NetworkClient.active && !NetworkServer.active; } }

        internal static void Demarrer()
        {
            _etatRecu = false;
            _avertiSansHote = false;
            _annoncesEnvoyees = 0;
            _debut = Time.realtimeSinceStartup;
            _prochaineAnnonce = _debut + 2f;
            if (EstInvite) Plugin.Log.LogInfo("Agriculture réseau : invité, la pousse vient de l'hôte.");
            if (NetworkServer.active)
            {
                try { NetworkServer.RegisterHandler(MsgAnnonce, RecevoirAnnonce); }
                catch (Exception e) { Plugin.Log.LogWarning("Agriculture réseau (enregistrement de l'annonce) : " + e.Message); }
            }
        }

        // À chaque image, même hors partie (le serveur est recréé à chaque partie)
        internal static void Tick()
        {
            if (NetworkServer.active) { TickHote(); return; }
            if (_annoncees.Count > 0) _annoncees.Clear();
            if (!EstInvite || !Pousse.EnJeu) return;
            float reel = Time.realtimeSinceStartup;
            if (!_etatRecu && reel >= _prochaineAnnonce && reel - _debut <= AnnonceDuree)
            {
                _prochaineAnnonce = reel + (_annoncesEnvoyees == 0 ? 10f : AnnonceIntervalle);
                Annoncer();
            }
            if (reel < _prochainEnregistrement) return;
            _prochainEnregistrement = reel + 1f;
            try
            {
                if (_enregistres.Count > 0) _enregistres.RemoveWhere(_clientDisparu);
                foreach (NetworkClient c in NetworkClient.allClients)
                {
                    if (c == null || _enregistres.Contains(c)) continue;
                    c.RegisterHandler(MsgId, Recevoir);
                    _enregistres.Add(c);
                }
            }
            catch (Exception e) { if (!_erreur) { _erreur = true; Plugin.Log.LogWarning("Agriculture réseau : " + e.Message); } }
            if (!_etatRecu && !_avertiSansHote && reel - _debut > 75f)
            {
                _avertiSansHote = true;
                Plugin.Log.LogInfo("Agriculture réseau : rien reçu de l'hôte (plugin absent chez l'hôte ?) : plantes du jeu seulement.");
            }
        }

        static bool ClientDisparu(NetworkClient c)
        {
            return c == null || !NetworkClient.allClients.Contains(c);
        }

        static void Annoncer()
        {
            _annoncesEnvoyees++;
            try
            {
                int n = 0;
                foreach (NetworkClient c in NetworkClient.allClients)
                {
                    if (c == null || !c.isConnected || c.connection == null) continue;
                    c.connection.FlushChannels();
                    c.Send(MsgAnnonce, _annonce);
                    c.connection.FlushChannels();
                    n++;
                }
                if (_annoncesEnvoyees <= 3)
                    Plugin.Log.LogInfo("Agriculture réseau : annonce n° " + _annoncesEnvoyees + " à l'hôte (" + n + " connexion(s)).");
            }
            catch (Exception e) { if (!_erreur) { _erreur = true; Plugin.Log.LogWarning("Agriculture réseau (annonce) : " + e.Message); } }
        }

        static void TickHote()
        {
            float reel = Time.realtimeSinceStartup;
            if (reel < _prochainControleHote) return;
            _prochainControleHote = reel + 1f;
            try
            {
                if (!NetworkServer.handlers.ContainsKey(MsgAnnonce)) NetworkServer.RegisterHandler(MsgAnnonce, RecevoirAnnonce);
                var conns = NetworkServer.connections;
                for (int n = _annoncees.Count - 1; n >= 0; n--)
                {
                    NetworkConnection c = _annoncees[n];
                    if (c == null || !c.isConnected || !conns.Contains(c)) _annoncees.RemoveAt(n);
                }
            }
            catch (Exception e) { if (!_erreur) { _erreur = true; Plugin.Log.LogWarning("Agriculture réseau (hôte) : " + e.Message); } }
        }

        static void RecevoirAnnonce(NetworkMessage m)
        {
            try
            {
                NetworkConnection c = m.conn;
                if (c == null) return;
                if (!_annoncees.Contains(c))
                {
                    _annoncees.Add(c);
                    Plugin.Log.LogInfo("Agriculture réseau : la connexion n° " + c.connectionId + " a Agriculture : elle reçoit les champs de l'hôte.");
                }
                if (!Pousse.EnJeu) return;
                _destinataires.Clear();
                _destinataires.Add(c);
                Envoyer(_destinataires, Pousse.Cases, true);
                _destinataires.Clear();
            }
            catch (Exception e) { if (!_erreur) { _erreur = true; Plugin.Log.LogWarning("Agriculture réseau (annonce reçue) : " + e.Message); } }
        }

        // Hôte : cases modifiées (ou toutes, complet) aux invités annoncés
        internal static void EnvoyerCases(List<CaseSemee> cases, bool complet)
        {
            if (!NetworkServer.active || _annoncees.Count == 0) return;
            Envoyer(_annoncees, cases, complet);
        }

        internal static void EnvoyerRetrait(XYZ sol)
        {
            if (!NetworkServer.active || _annoncees.Count == 0) return;
            try
            {
                _msg.complet = false;
                _msg.nombre = 1;
                _msg.x[0] = sol.x; _msg.y[0] = sol.y; _msg.z[0] = sol.z;
                _msg.croissance[0] = 0f; _msg.type[0] = 0; _msg.retiree[0] = true;
                Diffuser(_annoncees);
            }
            catch (Exception e) { if (!_erreur) { _erreur = true; Plugin.Log.LogWarning("Agriculture réseau (retrait) : " + e.Message); } }
        }

        static void Envoyer(List<NetworkConnection> dest, List<CaseSemee> cases, bool complet)
        {
            try
            {
                int i = 0;
                bool premier = true;
                do
                {
                    _msg.complet = complet && premier;
                    _msg.nombre = 0;
                    for (; i < cases.Count && _msg.nombre < Lot; i++)
                    {
                        CaseSemee c = cases[i];
                        PlantData p = PlantRegistry.PlantAt(c.Sol);
                        if (p == null) continue;
                        int k = _msg.nombre++;
                        _msg.x[k] = c.Sol.x; _msg.y[k] = c.Sol.y; _msg.z[k] = c.Sol.z;
                        _msg.croissance[k] = p.Growth;
                        _msg.type[k] = (byte)Mathf.Clamp(p.PlantType, 0, 255);
                        _msg.retiree[k] = false;
                    }
                    if (_msg.nombre > 0 || _msg.complet) Diffuser(dest);
                    premier = false;
                } while (i < cases.Count);
            }
            catch (Exception e) { if (!_erreur) { _erreur = true; Plugin.Log.LogWarning("Agriculture réseau (envoi) : " + e.Message); } }
        }

        static void Diffuser(List<NetworkConnection> dest)
        {
            for (int n = 0; n < dest.Count; n++)
            {
                NetworkConnection c = dest[n];
                if (c != null && c.isConnected) c.Send(MsgId, _msg);
            }
        }

        static void Recevoir(NetworkMessage m)
        {
            try
            {
                var msg = m.ReadMessage<AgricultureNetMsg>();
                if (!Pousse.EnJeu) return;
                if (msg.complet) Pousse.ViderInvite();
                for (int n = 0; n < msg.nombre; n++)
                    Pousse.RecevoirCase(msg.x[n], msg.y[n], msg.z[n], msg.croissance[n], msg.type[n], msg.retiree[n]);
                if (!_etatRecu)
                {
                    _etatRecu = true;
                    Plugin.Log.LogInfo("Agriculture réseau : champs reçus de l'hôte (" + Pousse.Nombre + " cases semées).");
                }
            }
            catch (Exception e) { if (!_erreur) { _erreur = true; Plugin.Log.LogWarning("Agriculture réseau (réception) : " + e.Message); } }
        }
    }
}

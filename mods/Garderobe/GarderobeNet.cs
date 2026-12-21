// Multijoueur : points d'un invité. Les blocs terminés, les dépôts de ressources et les vagues repoussées ne se voient que
// chez l'hôte (serveur) : il les observe pour la faction de chaque invité et les lui envoie. Les aubes, les cristaux et la
// victoire de Conquête sont déjà vus par chaque joueur : jamais envoyés (ils compteraient deux fois).
//  - n° 9442, invité → hôte : « j'ai la Garde-robe » (message vide, seul dans son paquet) ;
//  - n° 9443, hôte → invité annoncé : événements bruts, regroupés (un envoi par seconde au plus) ; vide = accusé de
//    réception de l'annonce.
// L'invité crédite lui-même : barème, plafonds, type de points et blocs déjà comptés sont les siens. Les réglages de l'hôte
// (Activer compris) ne changent rien aux points des invités. Rien n'est envoyé à une connexion non annoncée : un joueur
// sans le plugin jetterait le reste du paquet sur un numéro inconnu.
// Joueurs d'une même faction : chacun est payé, comme pour les cristaux. Spectateur : rien.
using System;
using System.Collections.Generic;
using Brix.Game;
using UnityEngine;
using UnityEngine.Networking;

namespace CastleStoryRework.Garderobe
{
    public class GarderobeGainsMsg : MessageBase
    {
        internal const int MaxBlocs = 100;       // 800 octets : le message tient dans un paquet
        public byte version = 1;
        public int unites, vagues, derniereVague;
        public readonly List<long> blocs = new List<long>();   // clés de position (Sources.Cle)

        public override void Serialize(NetworkWriter w)
        {
            w.Write(version); w.Write(unites); w.Write(vagues); w.Write(derniereVague);
            int n = Math.Min(blocs.Count, MaxBlocs);
            w.Write((byte)n);
            for (int i = 0; i < n; i++) w.Write(blocs[i]);
        }

        public override void Deserialize(NetworkReader r)
        {
            version = r.ReadByte(); unites = r.ReadInt32(); vagues = r.ReadInt32(); derniereVague = r.ReadInt32();
            int n = r.ReadByte();
            blocs.Clear();
            for (int i = 0; i < n && (int)r.Position + 8 <= r.Length; i++) blocs.Add(r.ReadInt64());
        }
    }

    internal static class GarderobeNet
    {
        const short MsgGains = 9443, MsgAnnonce = 9442;
        const float AnnonceIntervalle = 20f, AnnonceDuree = 300f, DelaiSansHote = 75f, RechercheJoueur = 5f;

        /// <summary>Hôte : un invité annoncé, son joueur et ce qui reste à lui envoyer.</summary>
        class Invite
        {
            internal NetworkConnection Conn;
            internal User Joueur;
            internal float ProchaineRecherche;
            internal bool Signale;
            internal readonly List<long> Blocs = new List<long>();
            internal int Unites, Vagues, DerniereVague;
        }

        static readonly List<Invite> _invites = new List<Invite>();
        static readonly HashSet<NetworkClient> _enregistres = new HashSet<NetworkClient>();
        static readonly Predicate<NetworkClient> _clientDisparu = c => c == null || !NetworkClient.allClients.Contains(c);
        static readonly UnityEngine.Networking.NetworkSystem.EmptyMessage _annonce = new UnityEngine.Networking.NetworkSystem.EmptyMessage();
        static float _prochainTick, _debut, _prochaineAnnonce;
        static int _niveau = -1, _annonces;
        static bool _hoteRepond, _avertiSansHote, _erreur;

        /// <summary>Hôte : au moins un invité a la Garde-robe.</summary>
        internal static bool AInvites { get { return _invites.Count > 0; } }

        static void Avertir(string quoi, Exception e)
        {
            if (_erreur) return;
            _erreur = true;
            Plugin.Log.LogWarning("[Garde-robe] réseau (" + quoi + ") : " + e.Message);
        }

        // Appelé à chaque image, même hors partie : le serveur est recréé à chaque partie, son gestionnaire d'annonce doit
        // être en place avant que les invités ne s'annoncent.
        internal static void Tick()
        {
            float reel = Time.realtimeSinceStartup;
            if (reel < _prochainTick) return;
            _prochainTick = reel + 1f;
            if (NetworkServer.active) { TickHote(); return; }
            _invites.Clear();
            if (NetworkClient.active) TickInvite(reel);
        }

        // ------------------------------------------------------------------ hôte
        static void TickHote()
        {
            try
            {
                if (!NetworkServer.handlers.ContainsKey(MsgAnnonce)) NetworkServer.RegisterHandler(MsgAnnonce, RecevoirAnnonce);
                for (int i = _invites.Count - 1; i >= 0; i--)
                {
                    Invite v = _invites[i];
                    if (!v.Conn.isConnected || !NetworkServer.connections.Contains(v.Conn)) { _invites.RemoveAt(i); continue; }
                    FactionDe(v);
                    while (v.Blocs.Count > 0 || v.Unites > 0 || v.Vagues > 0) Envoyer(v);
                }
            }
            catch (Exception e) { Avertir("hôte", e); }
        }

        static void Envoyer(Invite v)
        {
            var msg = new GarderobeGainsMsg { unites = v.Unites, vagues = v.Vagues, derniereVague = v.DerniereVague };
            int n = Math.Min(v.Blocs.Count, GarderobeGainsMsg.MaxBlocs);
            for (int i = 0; i < n; i++) msg.blocs.Add(v.Blocs[i]);
            // vidé avant l'envoi : une erreur d'envoi perd ces points plutôt que de les répéter
            v.Blocs.RemoveRange(0, n);
            v.Unites = v.Vagues = 0;
            v.Conn.Send(MsgGains, msg);
            if (Plugin.JournalDetaille.Value)
                Plugin.Log.LogInfo("[Garde-robe] réseau : envoyé à la connexion n° " + v.Conn.connectionId + " : " + n + " bloc(s), " +
                    msg.unites + " ressource(s), " + msg.vagues + " vague(s).");
        }

        static void RecevoirAnnonce(NetworkMessage m)
        {
            try
            {
                NetworkConnection c = m.conn;
                if (c == null) return;
                Invite v = null;
                for (int i = 0; i < _invites.Count; i++) if (_invites[i].Conn == c) v = _invites[i];
                if (v == null)
                {
                    v = new Invite { Conn = c };
                    _invites.Add(v);
                    Plugin.Log.LogInfo("[Garde-robe] réseau : la connexion n° " + c.connectionId + " a la Garde-robe : ses blocs, ressources et vagues lui sont envoyés.");
                }
                Envoyer(v);   // accusé de réception, vide ou non
            }
            catch (Exception e) { Avertir("annonce reçue", e); }
        }

        // Faction du joueur d'une connexion : le User que cette connexion possède (objet joueur ou autorité donnée).
        static Faction FactionDe(Invite v)
        {
            if (v.Joueur == null)
            {
                float reel = Time.realtimeSinceStartup;
                if (reel < v.ProchaineRecherche) return null;
                v.ProchaineRecherche = reel + RechercheJoueur;
                foreach (User u in UnityEngine.Object.FindObjectsOfType<User>())
                {
                    NetworkIdentity id = u.GetComponent<NetworkIdentity>();
                    if (id != null && (id.connectionToClient == v.Conn || id.clientAuthorityOwner == v.Conn)) { v.Joueur = u; break; }
                }
                if (v.Joueur == null) return null;
            }
            Faction f = v.Joueur.faction;
            if (f == null || f == Faction.Spectator) return null;
            if (!v.Signale)
            {
                v.Signale = true;
                Plugin.Log.LogInfo("[Garde-robe] réseau : connexion n° " + v.Conn.connectionId + " : faction « " + f.name + " ».");
            }
            return f;
        }

        /// <summary>Hôte : bloc terminé par la faction f (clé de position).</summary>
        internal static void Bloc(Faction f, long cle)
        {
            for (int i = 0; i < _invites.Count; i++)
                if (FactionDe(_invites[i]) == f) _invites[i].Blocs.Add(cle);
        }

        /// <summary>Hôte : un invité joue-t-il dans cette faction ?</summary>
        internal static bool Concerne(Faction f)
        {
            for (int i = 0; i < _invites.Count; i++) if (FactionDe(_invites[i]) == f) return true;
            return false;
        }

        /// <summary>Hôte : une unité de ressource déposée dans un stock de la faction f.</summary>
        internal static void Ressource(Faction f)
        {
            for (int i = 0; i < _invites.Count; i++)
                if (FactionDe(_invites[i]) == f) _invites[i].Unites++;
        }

        /// <summary>Hôte : vagues repoussées, pour tous les invités qui jouent.</summary>
        internal static void Vagues(int nombre, int derniere)
        {
            for (int i = 0; i < _invites.Count; i++)
            {
                if (FactionDe(_invites[i]) == null) continue;
                _invites[i].Vagues += nombre;
                _invites[i].DerniereVague = derniere;
            }
        }

        // ------------------------------------------------------------------ invité
        static void TickInvite(float reel)
        {
            try
            {
                if (_enregistres.Count > 0) _enregistres.RemoveWhere(_clientDisparu);
                foreach (NetworkClient c in NetworkClient.allClients)
                {
                    if (c == null || _enregistres.Contains(c)) continue;
                    c.RegisterHandler(MsgGains, Recevoir);
                    _enregistres.Add(c);
                }
                if (!Sources.NiveauPret) return;
                if (_niveau != Sources.NumeroNiveau)
                {
                    _niveau = Sources.NumeroNiveau;
                    _debut = reel;
                    _prochaineAnnonce = reel + 2f;
                    _annonces = 0;
                    _hoteRepond = _avertiSansHote = false;
                }
                if (_hoteRepond) return;
                if (reel >= _prochaineAnnonce && reel - _debut <= AnnonceDuree)
                {
                    _prochaineAnnonce = reel + (_annonces++ == 0 ? 10f : AnnonceIntervalle);
                    foreach (NetworkClient c in NetworkClient.allClients)
                    {
                        if (c == null || !c.isConnected || c.connection == null) continue;
                        c.connection.FlushChannels();
                        c.Send(MsgAnnonce, _annonce);
                        c.connection.FlushChannels();
                    }
                }
                if (!_avertiSansHote && reel - _debut > DelaiSansHote)
                {
                    _avertiSansHote = true;
                    Plugin.Log.LogWarning("[Garde-robe] réseau : l'hôte ne répond pas (Wardrobe absent, ou d'avant la 0.1.3, chez l'hôte ?) : " +
                        "pas de points de blocs, de ressources ni de vagues dans cette partie.");
                    if (Plugin.Activer.Value && Points.TypeCourant != Points.Aucun)
                        Bandeau.Message("L'hôte n'a pas Wardrobe 0.1.3 : blocs, ressources et vagues ne rapportent rien",
                                        "The host does not have Wardrobe 0.1.3: blocks, resources and waves give no points");
                }
            }
            catch (Exception e) { Avertir("invité", e); }
        }

        static void Recevoir(NetworkMessage m)
        {
            try
            {
                var msg = m.ReadMessage<GarderobeGainsMsg>();
                if (!_hoteRepond)
                {
                    _hoteRepond = true;
                    Plugin.Log.LogInfo("[Garde-robe] réseau : l'hôte envoie les points de blocs, de ressources et de vagues.");
                }
                Sources.GainsDeLHote(msg);
            }
            catch (Exception e) { Avertir("réception", e); }
        }
    }
}

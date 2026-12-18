// Multijoueur : l'hôte décide de la météo et l'envoie aux invités (message UNet n° 9432, à côté du 9431 des brouettes).
// Poignée de main : un invité qui a Météo s'annonce à l'hôte (message n° 9436) ; l'hôte n'envoie l'état qu'aux
// connexions annoncées (conn.Send), jamais à un invité sans le plugin (qui journaliserait « Unknown message ID »).
// Envoi à chaque changement de phase (météo ou brume basse), toutes les 30 s, et tout de suite à un invité qui s'annonce.
// Les champs de la brume basse sont à la fin du message : lecture tolérante dans les deux sens (voir Deserialize).
// Bloc « suite » (fiche meteo-suite.md, 6) après la brume : humidité, cible et force du vent (13 octets), même règle.
// L'annonce part seule dans son paquet (FlushChannels avant et après) : chez un hôte sans Météo, l'identifiant inconnu
// fait jeter le reste du paquet par NetworkConnection.HandleReader, il ne doit donc rien emporter d'autre.
// Un invité dont l'hôte n'a pas le plugin n'a aucune météo ; un invité sans le plugin ne voit rien.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace CastleStoryRework.Meteo
{
    public class MeteoNetMsg : MessageBase
    {
        public byte phenomene, phase;
        public float intensite, cible, vitesse, restant, ralenti;
        public int graine;
        public byte versionBrume = 1;            // 0 : message d'un hôte sans brume basse
        public float brume, brumeCible, brumeVitesse;
        public short ventDegres;
        public byte versionSuite = 1;            // 0 : message d'un hôte sans le bloc « suite » (Météo d'avant le lot A)
        public float humidite, humiditeCible, ventForce;   // ventForce -1 : réglage Vent coupé chez l'hôte

        public override void Serialize(NetworkWriter w)
        {
            w.Write(phenomene); w.Write(phase); w.Write(intensite); w.Write(cible);
            w.Write(vitesse); w.Write(restant); w.Write(ralenti); w.Write(graine);
            // brume basse (fiche meteo-brume.md) : champs ajoutés à la fin, lus seulement s'ils sont présents
            w.Write(versionBrume); w.Write(brume); w.Write(brumeCible); w.Write(brumeVitesse); w.Write(ventDegres);
            // suite (humidité et vent) : après la brume, lue seulement si elle est présente
            w.Write(versionSuite); w.Write(humidite); w.Write(humiditeCible); w.Write(ventForce);
        }

        public override void Deserialize(NetworkReader r)
        {
            phenomene = r.ReadByte(); phase = r.ReadByte(); intensite = r.ReadSingle(); cible = r.ReadSingle();
            vitesse = r.ReadSingle(); restant = r.ReadSingle(); ralenti = r.ReadSingle(); graine = r.ReadInt32();
            // Lecture tolérante : un hôte plus ancien n'envoie pas la brume. UNet donne à chaque message un lecteur borné
            // à sa taille (NetworkConnection.HandleReader : ReadBytes puis new NetworkReader(byte[])), donc un invité plus
            // ancien ignore ces octets de fin sans erreur.
            if ((int)r.Position + 15 <= r.Length)
            {
                versionBrume = r.ReadByte(); brume = r.ReadSingle(); brumeCible = r.ReadSingle(); brumeVitesse = r.ReadSingle();
                ventDegres = r.ReadInt16();
            }
            else { versionBrume = 0; brume = brumeCible = brumeVitesse = 0f; ventDegres = 0; }
            if (versionBrume > 0 && (int)r.Position + 13 <= r.Length)
            {
                versionSuite = r.ReadByte(); humidite = r.ReadSingle(); humiditeCible = r.ReadSingle(); ventForce = r.ReadSingle();
            }
            else { versionSuite = 0; humidite = humiditeCible = ventForce = 0f; }
        }
    }

    internal static class MeteoNet
    {
        public const short MsgId = 9432;
        public const short MsgAnnonce = 9436;
        static readonly HashSet<NetworkClient> _enregistres = new HashSet<NetworkClient>();
        static readonly MeteoNetMsg _msg = new MeteoNetMsg();
        static readonly UnityEngine.Networking.NetworkSystem.EmptyMessage _annonce = new UnityEngine.Networking.NetworkSystem.EmptyMessage();
        static float _prochainEnregistrement, _debut;
        static bool _avertiSansHote, _erreur;
        internal static bool EtatRecu;

        // invité : annonces à 2 s et 12 s après le niveau prêt, puis toutes les 20 s pendant 5 min, tant que rien n'est reçu
        static int _annoncesEnvoyees;
        static float _prochaineAnnonce;
        const float AnnonceIntervalle = 20f, AnnonceDuree = 300f;

        // hôte : connexions annoncées, et moment où les autres sont devenues prêtes (pour signaler un invité sans le
        // plugin). Clés par connexion et non par numéro : UNet réutilise les numéros après une déconnexion.
        static readonly List<NetworkConnection> _annoncees = new List<NetworkConnection>();
        static readonly Dictionary<NetworkConnection, float> _vues = new Dictionary<NetworkConnection, float>();
        static readonly HashSet<NetworkConnection> _signalees = new HashSet<NetworkConnection>();
        static readonly List<NetworkConnection> _aRetirer = new List<NetworkConnection>();
        static readonly Predicate<NetworkClient> _clientDisparu = ClientDisparu;
        static float _prochainControleHote;

        internal static bool EstInvite { get { return NetworkClient.active && !NetworkServer.active; } }

        internal static void Demarrer()
        {
            EtatRecu = false;
            _avertiSansHote = false;
            _annoncesEnvoyees = 0;
            _debut = Time.realtimeSinceStartup;
            _prochaineAnnonce = _debut + 2f;
            if (EstInvite) Plugin.Log.LogInfo("[Météo] réseau : invité, la météo vient de l'hôte.");
            if (NetworkServer.active)
            {
                try { NetworkServer.RegisterHandler(MsgAnnonce, RecevoirAnnonce); }
                catch (Exception e) { Plugin.Log.LogWarning("[Météo] réseau (enregistrement de l'annonce) : " + e.Message); }
            }
        }

        // Appelé à chaque image, même hors partie : le serveur est recréé à chaque partie (NetworkServer.Shutdown), le
        // gestionnaire d'annonce doit être en place avant que les invités ne s'annoncent.
        internal static void Tick()
        {
            if (NetworkServer.active) { TickHote(); return; }
            if (_annoncees.Count > 0 || _vues.Count > 0 || _signalees.Count > 0) { _annoncees.Clear(); _vues.Clear(); _signalees.Clear(); }
            if (!EstInvite || !Meteo.EnJeu) return;
            float reel = Time.realtimeSinceStartup;
            if (!EtatRecu && reel >= _prochaineAnnonce && reel - _debut <= AnnonceDuree)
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
            catch (Exception e) { if (!_erreur) { _erreur = true; Plugin.Log.LogWarning("[Météo] réseau : " + e.Message); } }
            if (!EtatRecu && !_avertiSansHote && reel - _debut > 75f)
            {
                _avertiSansHote = true;
                Plugin.Log.LogInfo("[Météo] réseau : pas de météo de l'hôte (plugin absent chez l'hôte ?) : ciel du jeu.");
            }
        }

        static bool ClientDisparu(NetworkClient c)
        {
            return c == null || !NetworkClient.allClients.Contains(c);
        }

        // Invité : « j'ai Météo » à l'hôte (sur chaque client connecté, normalement un seul), seul dans son paquet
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
                if (_annoncesEnvoyees <= 3 || Plugin.JournalDetaille.Value)
                    Plugin.Log.LogInfo("[Météo] réseau : annonce n° " + _annoncesEnvoyees + " à l'hôte (" + n + " connexion(s)).");
            }
            catch (Exception e) { if (!_erreur) { _erreur = true; Plugin.Log.LogWarning("[Météo] réseau (annonce) : " + e.Message); } }
        }

        // Hôte : gestionnaire d'annonce (réenregistré s'il a disparu, par exemple après un redémarrage du serveur),
        // oubli des connexions fermées, signalement des invités qui ne s'annoncent pas.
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
                Purger(_vues.Keys, conns);
                for (int n = 0; n < _aRetirer.Count; n++) _vues.Remove(_aRetirer[n]);
                Purger(_signalees, conns);
                for (int n = 0; n < _aRetirer.Count; n++) _signalees.Remove(_aRetirer[n]);
                _aRetirer.Clear();
                if (!Meteo.EnJeu) return;
                for (int n = 0; n < conns.Count; n++)
                {
                    NetworkConnection c = conns[n];
                    if (c == null || !c.isConnected || c.hostId < 0) continue;   // hostId -1 : client local de l'hôte
                    if (!c.isReady || _annoncees.Contains(c)) continue;        // délai compté à partir de « prête »
                    float vu;
                    if (!_vues.TryGetValue(c, out vu)) { _vues[c] = reel; continue; }
                    if (reel - vu > 60f && _signalees.Add(c))
                    {
                        Plugin.Log.LogInfo("[Météo] réseau : la connexion n° " + c.connectionId + " ne s'est pas annoncée en 60 s " +
                            "(plugin Météo absent chez ce joueur ?) : elle ne reçoit pas la météo.");
                        MeteoBandeau.JoueurSansPlugin();
                    }
                }
            }
            catch (Exception e) { if (!_erreur) { _erreur = true; Plugin.Log.LogWarning("[Météo] réseau (hôte) : " + e.Message); } }
        }

        // Remplit _aRetirer des connexions fermées ou disparues de NetworkServer.connections
        static void Purger(IEnumerable<NetworkConnection> suivies, IList<NetworkConnection> conns)
        {
            _aRetirer.Clear();
            foreach (NetworkConnection c in suivies)
                if (c == null || !c.isConnected || !conns.Contains(c)) _aRetirer.Add(c);
        }

        static void RecevoirAnnonce(NetworkMessage m)
        {
            try
            {
                NetworkConnection c = m.conn;
                if (c == null) return;
                bool nouvelle = !_annoncees.Contains(c);
                if (nouvelle) _annoncees.Add(c);
                _vues.Remove(c);
                if (_signalees.Remove(c))
                    Plugin.Log.LogInfo("[Météo] réseau : la connexion n° " + c.connectionId + " a finalement Météo : elle reçoit la météo de l'hôte.");
                else if (nouvelle)
                    Plugin.Log.LogInfo("[Météo] réseau : la connexion n° " + c.connectionId + " a Météo : elle reçoit la météo de l'hôte.");
                if (Meteo.EnJeu && !Meteo.EstInvite) Envoyer();
            }
            catch (Exception e) { if (!_erreur) { _erreur = true; Plugin.Log.LogWarning("[Météo] réseau (annonce reçue) : " + e.Message); } }
        }

        // Hôte : état courant aux invités annoncés
        internal static void Envoyer()
        {
            try
            {
                if (!NetworkServer.active || _annoncees.Count == 0) return;
                _msg.phenomene = (byte)Meteo.Actuel;
                _msg.phase = (byte)Meteo.PhaseActuelle;
                _msg.intensite = Meteo.Intensite;
                _msg.cible = Meteo.Cible;
                _msg.vitesse = Meteo.Vitesse;
                _msg.restant = Mathf.Clamp(Meteo.FinPhase - Time.time, 0f, 86400f);
                _msg.ralenti = MeteoEffets.RalentissementActuel();
                _msg.graine = Meteo.GraineEclairs;
                _msg.versionBrume = 1;
                MeteoBrume.RemplirMessage(_msg);
                MeteoSocle.RemplirMessage(_msg);
                for (int n = 0; n < _annoncees.Count; n++)
                {
                    NetworkConnection c = _annoncees[n];
                    if (c != null && c.isConnected) c.Send(MsgId, _msg);
                }
                if (Plugin.JournalDetaille.Value)
                    Plugin.Log.LogInfo(string.Format("[Météo] réseau : message envoyé ({0}, {1}, {2:0} s)",
                        Meteo.Actuel, Meteo.Nom(Meteo.PhaseActuelle), _msg.restant));
            }
            catch (Exception e) { if (!_erreur) { _erreur = true; Plugin.Log.LogWarning("[Météo] réseau : " + e.Message); } }
        }

        static void Recevoir(NetworkMessage m)
        {
            try
            {
                var msg = m.ReadMessage<MeteoNetMsg>();
                if (!Meteo.EnJeu) return;
                bool premier = !EtatRecu;
                MeteoEffets.RalentiHote = msg.ralenti;
                Meteo.RecevoirEtat((Phenomene)msg.phenomene, (Phase)msg.phase, msg.intensite, msg.cible, msg.vitesse, msg.restant, msg.graine);
                EtatRecu = true;
                MeteoBrume.RecevoirEtat(msg.versionBrume > 0, msg.brume, msg.brumeCible, msg.brumeVitesse, msg.ventDegres);
                MeteoSocle.RecevoirEtat(msg.versionSuite > 0, msg.humidite, msg.humiditeCible, msg.ventForce, msg.ventDegres,
                    msg.versionBrume > 0);

                if (premier || Plugin.JournalDetaille.Value)
                    Plugin.Log.LogInfo(string.Format("[Météo] réseau : météo reçue de l'hôte ({0}, {1}, intensité {2:0.00})",
                        (Phenomene)msg.phenomene, Meteo.Nom((Phase)msg.phase), msg.intensite));
            }
            catch (Exception e) { if (!_erreur) { _erreur = true; Plugin.Log.LogWarning("[Météo] réseau (réception) : " + e.Message); } }
        }
    }
}

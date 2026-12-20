// Touche X (« Retour au travail ») juste après le chargement d'une partie : ordre renvoyé une fois que l'IA connaît le soldat.
//
// Cause (jeu d'origine) : X envoie, pour chaque soldat, UNetProjectCmd.CmdAddBackToWorkGoal → Order.AboutTools.StoreWeapons,
// dont le nœud ToolNode.GoStoreTools appelle Labor.BestToolRackToStore. Ce choix passe par
// Knowledge.ReacheableObjectsFromWithKey, qui ne voit que les objets rangés dans KnowledgeUpdater.RegionsOf. Ce
// dictionnaire est vide tant que KnowledgeDisjointRegionsFinder n'a pas fini son premier passage après le chargement
// (calcul étalé sur des dizaines de secondes, budget par image). Pendant ce temps aucun râtelier n'est « accessible »,
// BestToolRackToStore rend null et GoStoreTools échoue en CouldNotFindStorageForInventory sans jamais réessayer :
// il faut rappuyer sur X jusqu'à ce que les régions soient calculées.
//
// Correctif (hôte, là où tourne l'IA) : quand ce choix échoue pour un soldat que Knowledge ne connaît pas encore
// (Knowledge.KnowsAbout faux : aucune région pour lui), l'ordre est mis de côté et renvoyé une seule fois, avec la même
// origine (DecisionSource.User), dès que Knowledge le connaît ; abandon au bout de RenvoiRetourAuTravailSecondes.
// Les ouvriers (métier Builder) restent exclus, comme dans le jeu d'origine : X ne concerne que les soldats.
// Tout autre ordre reçu entre-temps (BaseLabor.SendOrder d'une autre instruction : attaque, patrouille, déplacement…)
// annule le renvoi, pour ne jamais écraser un ordre plus récent du joueur. Un ordre renvoyé qui échoue encore n'est pas
// remis de côté ; un nouvel appui du joueur sur X réarme le suivi.
using System;
using System.Collections.Generic;
using Brix.Game.AI;
using Brix.Game.AI.KnowledgeSpace;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class RetourTravail
    {
        // Ordre StoreWeapons en cours de construction ou d'exécution (GoStoreTools vu) : armé pendant ce délai.
        const float DureeArme = 30f;

        struct Suivi
        {
            public Labor Labor;
            public float Depuis;   // GoStoreTools vu à cet instant
            public float Echec;    // < 0 : pas (encore) d'échec ; sinon instant de l'échec mis de côté
            public bool Renvoye;   // ordre déjà renvoyé par ce correctif : un nouvel échec n'est pas remis de côté
        }

        static readonly List<Suivi> _suivis = new List<Suivi>();
        static int _misDeCote, _renvoyes, _abandonnes, _annules;
        static float _attenteMax, _prochainRapport;
        static bool _enRenvoi; // vrai pendant l'envoi fait par Tick : distingue le renvoi d'un appui du joueur

        // ToolNode.GoStoreTools(Labor, Accessoire) : construit le nœud de l'ordre « ranger les armes ».
        public static void GoStoreToolsPrefix(Labor __0)
        {
            try
            {
                if (Plugin.BackToWorkRetrySeconds.Value <= 0f || __0 == null) return;
                if (__0.Occupation != null && __0.Occupation.CurrentOccupation == Occupation.Type.Builder) return;
                int i = Chercher(__0);
                Suivi s = i >= 0 ? _suivis[i] : new Suivi { Labor = __0 };
                s.Depuis = Time.time;
                s.Echec = -1f;          // nouvel ordre : un échec déjà mis de côté ne compte plus
                s.Renvoye = _enRenvoi;  // appui du joueur = réarmé ; renvoi = pas de second renvoi
                if (i >= 0) _suivis[i] = s; else _suivis.Add(s);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Râteliers] retour au travail : " + e.Message); }
        }

        // Labor.BestToolRackToStore(Accessoire) : choix du râtelier, null = CouldNotFindStorageForInventory.
        public static void BestToolRackToStorePostfix(Labor __instance, GameObject __result)
        {
            try
            {
                if (_suivis.Count == 0) return;
                int i = Chercher(__instance);
                if (i < 0) return;
                Suivi s = _suivis[i];
                if (__result != null) { _suivis.RemoveAt(i); return; } // râtelier trouvé : plus rien à suivre
                if (s.Echec >= 0f) return;
                if (s.Renvoye) { _suivis.RemoveAt(i); return; } // déjà renvoyé une fois : pas de nouvel essai
                Knowledge k = Knowledge.Instance;
                if (k == null || k.KnowsAbout(__instance.gameObject)) { _suivis.RemoveAt(i); return; } // vraie absence de place
                s.Echec = Time.time;
                _suivis[i] = s;
                _misDeCote++;
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Râteliers] retour au travail : " + e.Message); }
        }

        // BaseLabor.SendOrder(Task, DecisionSource) : tout ordre envoyé à un Bricktron (Labor.SendOrder appelle la base).
        // Un ordre autre que « ranger les armes » retire le suivi : le renvoi n'écrase jamais un ordre plus récent.
        public static void SendOrderPrefix(BaseLabor __instance, Task __0)
        {
            if (_suivis.Count == 0) return;
            try
            {
                Labor l = __instance as Labor;
                if (l == null) return;
                int i = Chercher(l);
                if (i < 0 || EstRangerArmes(__0)) return;
                if (_suivis[i].Echec >= 0f) _annules++;
                _suivis.RemoveAt(i);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Râteliers] retour au travail : " + e.Message); }
        }

        // Ordre construit par Order.AboutTools.StoreWeapons (WorkInstruction<Labor>.Send renseigne InitialPackage).
        static bool EstRangerArmes(Task t)
        {
            if (t == null) return false;
            OrderPackage<Labor> p = t.InitialPackage as OrderPackage<Labor>;
            return p != null && ReferenceEquals(p.Instruction, Order.AboutTools.StoreWeapons);
        }

        // Appelé depuis Plugin.Update : rien à faire (aucune allocation) tant que la liste est vide.
        public static void Tick()
        {
            if (_suivis.Count == 0 && _misDeCote == 0 && _renvoyes == 0 && _abandonnes == 0 && _annules == 0) return;
            float now = Time.time;
            float max = Plugin.BackToWorkRetrySeconds.Value;
            Knowledge k = Knowledge.Instance;
            for (int i = _suivis.Count - 1; i >= 0; i--)
            {
                Suivi s = _suivis[i];
                try
                {
                    if (s.Labor == null || s.Labor.gameObject == null) { _suivis.RemoveAt(i); continue; }
                    if (s.Echec < 0f)
                    {
                        if (now - s.Depuis > DureeArme) _suivis.RemoveAt(i);
                        continue;
                    }
                    if (now - s.Echec > max) { _suivis.RemoveAt(i); _abandonnes++; continue; }
                    if (k == null || !k.KnowsAbout(s.Labor.gameObject)) continue;
                    _suivis.RemoveAt(i);
                    if (s.Labor.Occupation != null && s.Labor.Occupation.CurrentOccupation == Occupation.Type.Builder) continue;
                    _enRenvoi = true;
                    try { Order.AboutTools.StoreWeapons.Send(s.Labor, Labor.DecisionSource.User); }
                    finally { _enRenvoi = false; }
                    _renvoyes++;
                    _attenteMax = Mathf.Max(_attenteMax, now - s.Echec);
                }
                catch (Exception e) { _suivis.RemoveAt(i); Plugin.Log.LogWarning("[Râteliers] retour au travail : renvoi impossible : " + e.Message); }
            }
            if (now < _prochainRapport) return;
            _prochainRapport = now + 2f;
            if (_misDeCote > 0)
            {
                Plugin.Log.LogInfo("[Râteliers] retour au travail : " + _misDeCote + " ordre(s) sans râtelier car les régions de l'IA ne " +
                                   "connaissent pas encore le soldat (calcul après chargement) : renvoi prévu dès qu'elles le connaissent");
                _misDeCote = 0;
            }
            if (_renvoyes > 0)
            {
                Plugin.Log.LogInfo("[Râteliers] retour au travail : " + _renvoyes + " ordre(s) renvoyé(s) après le calcul des régions de l'IA (attente "
                                   + _attenteMax.ToString("0.0") + " s au plus)");
                _renvoyes = 0; _attenteMax = 0f;
            }
            if (_abandonnes > 0)
            {
                Plugin.Log.LogInfo("[Râteliers] retour au travail : " + _abandonnes + " ordre(s) abandonné(s) : régions toujours inconnues après "
                                   + max.ToString("0") + " s");
                _abandonnes = 0;
            }
            if (_annules > 0)
            {
                Plugin.Log.LogInfo("[Râteliers] retour au travail : " + _annules + " renvoi(s) annulé(s) : le soldat a reçu un autre ordre entre-temps");
                _annules = 0;
            }
        }

        static int Chercher(Labor l)
        {
            for (int i = 0; i < _suivis.Count; i++) if (_suivis[i].Labor == l) return i;
            return -1;
        }

        // Pour le diagnostic « ne trouve pas de râtelier » : état des régions de l'IA.
        public static string EtatRegions(Knowledge k, Labor labor)
        {
            try
            {
                int n = k.knowledgeUpdater == null || k.knowledgeUpdater.RegionsOf == null ? -1 : k.knowledgeUpdater.RegionsOf.Count;
                bool connu = k.KnowsAbout(labor.gameObject);
                return "régions de l'IA : " + (n < 0 ? "?" : n == 0 ? "aucun objet rangé (premier calcul pas encore fini)" : n + " objet(s) rangé(s)")
                       + ", Bricktron connu " + (connu ? "oui" : "NON");
            }
            catch (Exception e) { return "régions de l'IA : " + e.Message; }
        }
    }
}

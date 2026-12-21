// Pose en double d'un même plan pendant un lag (0.11.0).
// L'invité pose un bloc par la commande réseau UNetBlueprint.CmdSpawnPlacedBlueprint. Pendant un lag, rien n'apparaît
// tout de suite chez lui : il clique de nouveau, et l'hôte reçoit plusieurs commandes identiques dans la même image. Le
// jeu ne refuse un plan que si sa place est « obstruée », et un plan qui vient d'être créé ne l'obstrue probablement pas
// encore (cause déduite du code, non mesurée) : deux plans se retrouvent au même endroit.
// Ici, chez l'hôte, une commande est refusée quand un plan du même modèle, posé par cette même commande il y a moins de
// quelques secondes, est toujours là, à la même position et dans la même orientation. Un plan annulé entre-temps ne bloque
// rien. Les poses du joueur qui héberge passent par la même commande et sont filtrées de la même façon.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Game.Network;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;

namespace CastleStoryRework.Perf
{
    static class DoublonsPose
    {
        const float EcartPosition = 0.05f;

        class Pose
        {
            public string Fabrique, Nom;
            public Vector3 Demande, Position;   // position demandée par la commande, position réelle du plan
            public Quaternion Rotation;
            public float Heure;
            public GameObject Objet;
        }

        static readonly List<Pose> Recentes = new List<Pose>();
        static float _fenetre;
        static bool _enCours, _arrete;
        static GameObject _prepare;
        static int _refus;

        public static void Init(Harmony h, float fenetre)
        {
            _fenetre = fenetre;
            MethodInfo cmd = AccessTools.DeclaredMethod(typeof(UNetBlueprint), "CmdSpawnPlacedBlueprint");
            if (cmd == null) throw new MissingMethodException("UNetBlueprint.CmdSpawnPlacedBlueprint");
            MethodInfo prep = AccessTools.DeclaredMethod(typeof(UNetBlueprint), "_PrepareSpawnBlueprint");
            if (prep == null) throw new MissingMethodException("UNetBlueprint._PrepareSpawnBlueprint");
            h.Patch(prep, postfix: new HarmonyMethod(typeof(DoublonsPose).GetMethod("PreparerPostfix")));
            h.Patch(cmd, prefix: new HarmonyMethod(typeof(DoublonsPose).GetMethod("PoserPrefix")),
                postfix: new HarmonyMethod(typeof(DoublonsPose).GetMethod("PoserPostfix")));
        }

        // La commande n'est exécutée que chez l'hôte (l'invité l'envoie par le réseau)
        public static bool PoserPrefix(string factory, string name, Vector3 position, Quaternion rotation)
        {
            _enCours = false;
            if (_arrete || !NetworkServer.active) return true;
            try
            {
                float maintenant = Time.realtimeSinceStartup;
                // liste rangée par heure : les poses trop anciennes sont en tête (comparaison d'heure seule, sans appel Unity)
                int vieilles = 0;
                while (vieilles < Recentes.Count && maintenant - Recentes[vieilles].Heure > _fenetre) vieilles++;
                if (vieilles > 0) Recentes.RemoveRange(0, vieilles);
                for (int i = Recentes.Count - 1; i >= 0; i--)
                {
                    Pose p = Recentes[i];
                    // d'abord les champs gérés ; les appels Unity seulement pour la pose qui correspond
                    if (p.Fabrique != factory || p.Nom != name || (p.Demande - position).sqrMagnitude > EcartPosition * EcartPosition
                        || Mathf.Abs(Quaternion.Dot(p.Rotation, rotation)) < 0.9999f)
                        continue;
                    // Objet détruit ou rendu à la réserve (désactivé, ou repris ailleurs) : la pose ne compte plus
                    if (p.Objet == null || !p.Objet.activeInHierarchy
                        || (p.Objet.transform.position - p.Position).sqrMagnitude > EcartPosition * EcartPosition)
                    {
                        Recentes.RemoveAt(i);
                        continue;
                    }
                    {
                        _refus++;
                        if (_refus <= 20 || _refus % 50 == 0)
                            Plugin.Log.LogInfo(string.Format("Pose en double refusée : {0}/{1} à {2}, déjà posé il y a {3:0.00} s ({4} refus depuis le lancement).",
                                factory, name, position, maintenant - p.Heure, _refus));
                        return false;
                    }
                }
                _enCours = true;
                _prepare = null;
            }
            catch (Exception e) { Arreter(e); }
            return true;
        }

        public static void PreparerPostfix(object __result)
        {
            if (!_enCours) return;
            Component c = __result as Component;
            _prepare = c != null ? c.gameObject : null;
        }

        public static void PoserPostfix(string factory, string name, Vector3 position, Quaternion rotation)
        {
            if (!_enCours) return;
            _enCours = false;
            try
            {
                if (_prepare == null) return;      // refusé par le jeu (place obstruée)
                Recentes.Add(new Pose { Fabrique = factory, Nom = name, Demande = position, Rotation = rotation, Position = _prepare.transform.position, Heure = Time.realtimeSinceStartup, Objet = _prepare });
                _prepare = null;
                if (Recentes.Count > 512) Recentes.RemoveRange(0, Recentes.Count - 512);
            }
            catch (Exception e) { Arreter(e); }
        }

        static void Arreter(Exception e)
        {
            _arrete = true;
            _enCours = false;
            Recentes.Clear();
            Plugin.Log.LogWarning("Poses en double : " + e.Message + " (garde désactivée, pose d'origine)");
        }
    }
}

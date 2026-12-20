// Nom affiché du mage bâtisseur (Arcane 0.3.3, décision du 20/12/2026, issue #39).
// Le jeu n'affiche aucun texte de métier pour une unité : le seul texte est l'étiquette au-dessus de la tête
// (BricktronOverheadDisplayDriver → NameTag), visible au survol, à la sélection ou avec la touche des étiquettes. Sa
// 1re ligne est le nom du Bricktron ; sa 2e ligne (« contexte ») porte le nom du joueur propriétaire pour les unités
// des autres, et reste vide pour les nôtres. Pour nos mages, la 2e ligne dit « Mage bâtisseur ».
// Écrite par un postfixe sur InitValues et OnNameChanged (le jeu y réécrit l'étiquette) et à chaque changement d'état
// du mage (MageBatisseur.Lire : baguette prise ou rangée). Les mages des autres joueurs gardent le nom de leur joueur.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Game.AI;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Magique
{
    public static class MageNom
    {
        static Type _driver, _tag;
        static FieldInfo _overhead, _champTag;
        static PropertyInfo _get, _aMoi;
        static MethodInfo _setContext, _noContext;
        static bool _pret;
        static int _erreurs;
        // étiquettes où la 2e ligne est la nôtre (identifiant du driver) : effacée quand le Bricktron range sa baguette
        static readonly HashSet<int> _ecrites = new HashSet<int>();

        internal static void Init(Harmony h)
        {
            try
            {
                _driver = AccessTools.TypeByName("BricktronOverheadDisplayDriver");
                _tag = AccessTools.TypeByName("Brix.NewUI.OverheadDisplay.NameTag");
                if (_driver == null || _tag == null) throw new Exception("BricktronOverheadDisplayDriver ou NameTag introuvable");
                for (Type t = _driver; t != null && _overhead == null; t = t.BaseType)
                    foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                        if (f.FieldType.Name == "OverheadDisplay") { _overhead = f; break; }
                if (_overhead == null) throw new Exception("champ OverheadDisplay du driver introuvable");
                _champTag = AccessTools.Field(_overhead.FieldType, "NameTag");
                if (_champTag == null) throw new Exception("OverheadDisplay.NameTag introuvable");
                // le champ est soit l'étiquette, soit une enveloppe dont l'accesseur Get la crée
                if (!_tag.IsAssignableFrom(_champTag.FieldType))
                {
                    _get = AccessTools.Property(_champTag.FieldType, "Get");
                    if (_get == null) throw new Exception("accesseur Get de " + _champTag.FieldType.Name + " introuvable");
                }
                _setContext = AccessTools.Method(_tag, "SetContext", new[] { typeof(string) });
                _noContext = AccessTools.Method(_tag, "NoContext", Type.EmptyTypes);
                _aMoi = AccessTools.Property(_driver, "OwnedbyMe");
                if (_setContext == null || _noContext == null || _aMoi == null) throw new Exception("SetContext(string), NoContext() ou OwnedbyMe introuvable");
                _pret = true;

                var post = new HarmonyMethod(typeof(MageNom).GetMethod("AffichagePostfix"));
                h.Patch(AccessTools.Method(_driver, "InitValues"), postfix: post);
                h.Patch(AccessTools.Method(_driver, "OnNameChanged"), postfix: post);
                // « Actif » changé par F1 en cours de partie : les mages redeviennent ouvriers (ou l'inverse) sans changer
                // de baguette ; on repasse alors sur toutes les étiquettes (rare, FindObjectsOfType acceptable)
                if (Plugin.MageActif != null) Plugin.MageActif.SettingChanged += (s, a) => Toutes();
                Plugin.Log.LogInfo("Patch OK : mage bâtisseur (nom « Mage bâtisseur » sous le nom du Bricktron, étiquette " +
                    _overhead.Name + "." + _champTag.Name + (_get != null ? ".Get" : "") + ")");
            }
            catch (Exception e)
            {
                _pret = false;
                Plugin.Log.LogError("Mage bâtisseur : nom affiché : " + e.Message);
            }
        }

        public static void AffichagePostfix(Component __instance)
        {
            Maj(__instance);
        }

        /// <summary>Appelé par MageBatisseur.Lire quand le Bricktron prend ou range la baguette.</summary>
        internal static void Maj(Toolbag tb)
        {
            if (!_pret || tb == null) return;
            try
            {
                Component d = tb.GetComponentInParent(_driver) ?? tb.GetComponentInChildren(_driver);
                if (d != null) Maj(d);
            }
            catch (Exception e)
            {
                if (_erreurs++ < 3) Plugin.Log.LogWarning("[Mage] nom affiché : " + e.Message);
            }
        }

        static void Toutes()
        {
            if (!_pret) return;
            try
            {
                foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(_driver))
                    Maj(o as Component);
            }
            catch (Exception e)
            {
                if (_erreurs++ < 3) Plugin.Log.LogWarning("[Mage] nom affiché : " + e.Message);
            }
        }

        static void Maj(Component driver)
        {
            if (!_pret || driver == null) return;
            try
            {
                int id = driver.GetInstanceID();
                Labor l = driver.GetComponentInParent<Labor>() ?? driver.GetComponentInChildren<Labor>();
                bool mage = l != null && MageBatisseur.EstMage(l);
                if (!mage && !_ecrites.Contains(id)) return;
                // unité d'un autre joueur : le jeu y met le nom du joueur, on n'y touche pas (identifiant gardé : si
                // l'unité nous revient, la ligne sera effacée ou réécrite)
                if (!(bool)_aMoi.GetValue(driver, null)) return;
                object od = _overhead.GetValue(driver);
                if (od == null) return;
                object tag = _champTag.GetValue(od);
                if (tag != null && _get != null) tag = _get.GetValue(tag, null);
                if (tag == null) return;
                if (mage)
                {
                    _setContext.Invoke(tag, new object[] { CastleStoryRework.Commun.Langue.T("Mage bâtisseur", "Builder mage") });
                    _ecrites.Add(id);
                }
                else
                {
                    _noContext.Invoke(tag, null);
                    _ecrites.Remove(id);
                }
            }
            catch (Exception e)
            {
                if (_erreurs++ < 3) Plugin.Log.LogWarning("[Mage] nom affiché : " + e.Message);
            }
        }
    }
}

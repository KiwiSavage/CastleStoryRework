// Icône du cristal bleu dans le survol des palettes (retour en jeu du 18/12 : la palette de cristaux bleus s'affiche
// sans icône au survol).
//
// Le survol d'un contenant (RecepteurOverheadDisplayDriver.OnInventoryChanged, nourri par InventoryTracker) prend
// l'icône par AdjectiveInfo.icon, c'est-à-dire « _icon.Get32 » : un accesseur d'une ligne que le JIT de Mono recopie
// dans l'appelant. Le postfix de Cristaux sur cet accesseur n'y passe donc pas forcément, et la clé d'icône laissée par
// le studio pour le cristal bleu (vide ou absente de la base d'icônes) donne l'icône « Missing », transparente.
// Hypothèse non vérifiée en jeu ; deux corrections indépendantes :
//   1. données : la clé d'icône (_icon / _storedIcon) des fiches du cristal bleu est réécrite vers celles du jeu
//      (_Raw_Blue_Crystal / _Stockpiled_Raw_Blue_Crystal) : tous les lecteurs, inlinés ou non, la voient ;
//   2. survol : préfixe sur OnInventoryChanged qui remplace l'icône reçue par celle du cristal (bleu ou purifié, ce
//      dernier n'ayant pas de clé dans la base d'icônes) d'après le nom affiché.
// Rien n'est alloué en régime établi : la table nom → icône est faite une fois, quand les fiches sont enregistrées.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Game.AI;
using Brix.UI.Icons;
using HarmonyLib;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Magique
{
    internal static class CristauxSurvol
    {
        static readonly string[] CodesBleus = { "BlueCrystal", "RawBlueCrystal", "BlueCrystalChunck" };
        static readonly Dictionary<string, Sprite> _parNom = new Dictionary<string, Sprite>();
        static FieldInfo _allInfos;
        static bool _pret, _averti, _premier;
        // relecture finale : fiches pas encore chargées, la réflexion n'est relancée qu'au plus toutes les 5 s, ou dès
        // le chargement d'un niveau (au lieu de chaque survol)
        static float _prochainEssai;

        internal static void Init(Harmony h)
        {
            try
            {
                _allInfos = AccessTools.Field(typeof(AdjectiveInfo), "_allInfos");
                h.Patch(AccessTools.Method(typeof(RecepteurOverheadDisplayDriver), "OnInventoryChanged"),
                    prefix: new HarmonyMethod(typeof(CristauxSurvol).GetMethod("ChangementPrefix")));
                Plugin.Log.LogInfo("Patch OK : RecepteurOverheadDisplayDriver.OnInventoryChanged (icône du cristal bleu au survol des palettes)");
                UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { _prochainEssai = 0f; };
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Cristaux] survol : " + e.Message); }
        }

        public static void ChangementPrefix(string name, ref Sprite icon)
        {
            try
            {
                if (!_pret && Time.realtimeSinceStartup >= _prochainEssai) Preparer();
                if (name == null || _parNom.Count == 0) return;
                Sprite s;
                if (_parNom.TryGetValue(name, out s) && s != null)
                {
                    // ligne unique au premier remplacement (analyse des journaux : savoir si le préfixe sert)
                    if (!_premier)
                    {
                        _premier = true;
                        Plugin.Log.LogInfo("[Cristaux] survol : premier remplacement d'icône pour « " + name + " » : sprite « " +
                                           s.name + " » (icône reçue : " + (icon == null ? "nulle" : "« " + icon.name + " »") + ").");
                    }
                    icon = s;
                }
            }
            catch (Exception e)
            {
                if (!_averti) { _averti = true; Plugin.Log.LogWarning("[Cristaux] survol : " + e.Message); }
            }
        }

        // Une fois les fiches enregistrées (FactoriesReady) : réécrit les clés et remplit la table nom → icône.
        static void Preparer()
        {
            var infos = _allInfos == null ? null : _allInfos.GetValue(null) as Dictionary<string, AdjectiveInfo>;
            if (infos == null || infos.Count == 0)
            {
                _prochainEssai = Time.realtimeSinceStartup + 5f;   // pas encore chargées : nouvel essai dans 5 s au plus tôt
                return;
            }
            _pret = true;
            if (!Plugin.BlueCrystals.Value) return;

            string cle = NomCle("_Raw_Blue_Crystal"), cleStock = NomCle("_Stockpiled_Raw_Blue_Crystal");
            Sprite sp = string.IsNullOrEmpty(cle) ? null : IconKey.FromString(cle).Get32();
            var nomsBleus = new List<string>();
            for (int i = 0; i < CodesBleus.Length; i++)
            {
                AdjectiveInfo info;
                if (!infos.TryGetValue(CodesBleus[i], out info) || info == null)
                {
                    Plugin.Log.LogInfo("[Cristaux] survol : fiche « " + CodesBleus[i] + " » absente des fiches du jeu : icône non réécrite.");
                    continue;
                }
                string avant = info._icon == null ? "(aucune)" : (string.IsNullOrEmpty(info._icon.key) ? "(vide)" : info._icon.key);
                if (!string.IsNullOrEmpty(cle))
                {
                    if (info._icon == null) info._icon = new IconKey.IconKeyLink();
                    info._icon.key = cle;
                }
                if (!string.IsNullOrEmpty(cleStock))
                {
                    if (info._storedIcon == null) info._storedIcon = new IconKey.IconKeyLink();
                    info._storedIcon.key = cleStock;
                }
                Plugin.Log.LogInfo("[Cristaux] survol : icône de « " + CodesBleus[i] + " » (" + info.descriptiveName + ") : " + avant + " → " + (cle ?? "(introuvable)"));
                if (sp != null && !string.IsNullOrEmpty(info.descriptiveName))
                {
                    _parNom[info.descriptiveName] = sp;
                    nomsBleus.Add(info.descriptiveName);
                }
            }

            AdjectiveInfo pur;
            if (infos.TryGetValue("PurifiedBlueCrystal", out pur) && pur != null && !string.IsNullOrEmpty(pur.descriptiveName)
                && !nomsBleus.Contains(pur.descriptiveName))
            {
                Sprite ps = Icones.Get("purifie");
                if (ps != null) _parNom[pur.descriptiveName] = ps;
                Plugin.Log.LogInfo("[Cristaux] survol : « PurifiedBlueCrystal » (" + pur.descriptiveName + ") : icône du plugin " + (ps != null ? "« " + ps.name + " »" : "introuvable") + ".");
            }
            else Plugin.Log.LogInfo("[Cristaux] survol : fiche « PurifiedBlueCrystal » absente ou de même nom qu'un cristal bleu : pas d'icône propre.");
            Plugin.Log.LogInfo("[Cristaux] survol : " + _parNom.Count + " nom(s) affiché(s) remplacé(s) au survol" + (sp == null ? " (sprite du cristal bleu introuvable)" : "") + ".");
        }

        // Nom (clé de la base d'icônes) d'un champ statique IconKeys, ou null s'il n'existe pas.
        static string NomCle(string champ)
        {
            var f = AccessTools.Field(typeof(IconKeys), champ);
            var k = f == null ? null : f.GetValue(null) as IconKey;
            return k != null && IconKey.KeyExists(k.Name) ? k.Name : null;
        }
    }
}

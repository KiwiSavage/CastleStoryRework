// Minage avec les mains déjà prises (v0.37.3).
// Retour du 6/12 : en lançant un tunnel, des Bricktrons qui portaient déjà quelque chose allaient miner et ne
// ramassaient jamais ce qu'ils minaient. Le jeu (DigGoal.IsMatchFor) n'écarte que ceux qui ont les deux mains prises ou
// un sac plein, et ne compte dans le sac que pierres, fer brut, soufre… pas le cristal bleu ni le reste.
// Ici, un Bricktron ne prend un chantier de minage que s'il a les mains vides, ou un sac de minerai brut (pierres, fer
// brut, soufre ; cristal bleu avec le plugin Magique) avec encore de la place : sinon il va d'abord ranger ce qu'il porte.
using System;
using System.Collections.Generic;
using System.Reflection;
using Brix.Game.AI;
using Brix.Game.Semantique;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Minage
    {
        // 0.41.0 : liste publique ; le plugin Magique y ajoute « BlueCrystal »
        public static readonly List<string> Bruts = new List<string> { "Stones", "RawIron", "OrangeCrystal" };
        static readonly HashSet<string> Ignore = new HashSet<string> { "Encombrement", "Granulaire", "Libre", "StoredGeneric", "Solide", "Outil",
            "Sword", "Shield", "Helmet", "Bow", "Quiver", "Cap", "KettleHat", "Halbard", "CrossbowWeapon", "CrossbowProp", "CrossbowHat",
            "AlchemistPouch", "AlchemistHelmet", "GeomancerWeapon", "GeomancerProp", "GeomancerHat" };
        const int BagSize = 20;
        static int _logs;
        static readonly Dictionary<int, float> _dernier = new Dictionary<int, float>();   // Bricktron → prochaine ligne permise

        internal static void Init(Harmony h)
        {
            Type dig = AccessTools.TypeByName("Brix.Game.AI.DigGoal");
            MethodInfo m = dig == null ? null : AccessTools.Method(dig, "IsMatchFor");
            if (m == null) { Plugin.Log.LogWarning("[Minage] DigGoal.IsMatchFor introuvable."); return; }
            h.Patch(m, postfix: new HarmonyMethod(typeof(Minage).GetMethod("MatchPostfix")));
            Plugin.Log.LogInfo("Patch OK : pas de minage les mains prises (ranger d'abord)");
        }

        public static void MatchPostfix(Labor __0, ref bool __result)
        {
            if (!__result || __0 == null) return;
            try
            {
                Recepteur r = __0.GetComponent<Recepteur>();
                if (r == null || r.IsEmpty()) return;
                string d = r.ContentDescription == null ? "" : r.ContentDescription.GetPrintableDescription();
                int raw = 0; string other = null;
                foreach (string line in d.Split('\n'))
                {
                    string l = line.Trim().TrimEnd(',');
                    if (l.Length == 0) continue;
                    int arrow = l.IndexOf(" -> ", StringComparison.Ordinal);
                    string head = arrow < 0 ? l : l.Substring(0, arrow);
                    string cls = head.Substring(head.LastIndexOf('.') + 1);
                    if (Ignore.Contains(cls)) continue;
                    int q = 1;
                    if (arrow >= 0) { float f; if (float.TryParse(l.Substring(arrow + 4).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) q = Mathf.RoundToInt(f); }
                    if (Bruts.Contains(cls)) raw += q; else if (other == null) other = cls;
                }
                if (other == null && raw < BagSize && !r.IsFull()) return;   // sac de minerai avec de la place : il continue
                __result = false;
                // 0.41.1 (journal du 13/12 : « Francisco ne va pas miner : il porte PurifiedBlueCrystal » ×8 de suite, puis plus
                // rien pour les autres) : une ligne par Bricktron et par minute, 60 au plus pour la session (compteur statique, non remis à zéro au chargement d'une partie)
                float now = Time.realtimeSinceStartup, prochain;
                int id = __0.GetInstanceID();
                if (_logs >= 60 || (_dernier.TryGetValue(id, out prochain) && now < prochain)) return;
                if (_dernier.Count > 256) _dernier.Clear();
                _dernier[id] = now + 60f;
                _logs++;
                Plugin.Log.LogInfo("[Minage] " + __0.name + " ne va pas miner : il porte " + (other ?? (raw + " minerai(s), sac plein")) + " (il range d'abord) — contenu : " + d.Replace("\n", " ").Replace("Brix.Game.AI.", ""));
            }
            catch { }
        }
    }
}

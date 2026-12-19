// Migration : reprise des réglages déplacés de l'IA vers un autre plugin Castle Story Rework (0.41.0 : échelles et brouette
// vers Logistique, cristal bleu, fournaise et portail vers Magique).
// Au premier lancement du nouveau plugin, on lit l'ancien fichier de réglages de l'IA (en texte : l'IA ne
// déclare plus ces réglages) et on recopie les valeurs que le joueur avait modifiées. Une seule fois : un marqueur est
// écrit dans le fichier de réglages du nouveau plugin.
using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace CastleStoryRework.AI
{
    public static class Migration
    {
        public const string Section = "Migration";
        public const string Cle = "ReglagesReprisDepuisIA";

        // A appeler dans Awake du nouveau plugin, après la déclaration de ses réglages.
        public static void Reprendre(ConfigFile cfg, ManualLogSource log, string mod, params ConfigEntryBase[] entrees)
        {
            if (cfg == null || log == null || entrees == null) return;
            ConfigEntry<bool> fait;
            try
            {
                fait = cfg.Bind(Section, Cle, false,
                    "Réglages déjà repris de l'ancien fichier de réglages de l'IA (IA 0.40 et avant). " +
                    "Mettre false pour les reprendre à nouveau au prochain lancement.");
            }
            catch (Exception e) { log.LogError("Migration : marqueur illisible : " + e.Message); return; }
            if (fait.Value) return;

            int repris = 0;
            try
            {
                string ancien = FichierIA();
                Dictionary<string, string> valeurs = ancien != null ? LireCfg(ancien) : new Dictionary<string, string>();
                foreach (ConfigEntryBase e in entrees)
                {
                    if (e == null) continue;
                    string v;
                    if (!valeurs.TryGetValue(e.Definition.Section + "\n" + e.Definition.Key, out v)) continue;
                    string defaut = TomlTypeConverter.ConvertToString(e.DefaultValue, e.SettingType);
                    if (v == defaut || v == e.GetSerializedValue()) continue;
                    try
                    {
                        e.SetSerializedValue(v);
                        repris++;
                        log.LogInfo("Migration : réglage repris de l'IA : [" + e.Definition.Section + "] " + e.Definition.Key + " = " + v);
                    }
                    catch (Exception x) { log.LogWarning("Migration : valeur ignorée pour " + e.Definition.Key + " (« " + v + " ») : " + x.Message); }
                }
                if (repris == 0)
                    log.LogInfo("Migration : aucun réglage modifié à reprendre de l'IA pour " + mod
                                + (ancien != null ? "" : " (pas d'ancien fichier de réglages)"));
            }
            catch (Exception e) { log.LogError("Migration : lecture de l'ancien fichier de réglages échouée : " + e.Message); }
            fait.Value = true;
            try { cfg.Save(); } catch { }
        }

        // Fichier de l'IA qui contient encore ces réglages : l'ancien fichier (GUID d'avant le 19/12/2026), ou sa copie
        // .ancien, ou le nouveau fichier de l'IA où Rapport a recopié tout l'ancien texte. null si aucun.
        static string FichierIA()
        {
            string ancien = Path.Combine(Paths.ConfigPath, Commun.Rapport.AncienPrefixeGuid + "ai.cfg");
            foreach (string f in new[] { ancien, ancien + ".ancien", Path.Combine(Paths.ConfigPath, Plugin.Guid + ".cfg") })
                if (File.Exists(f)) return f;
            return null;
        }

        // « [Section] » puis « Clé = valeur » ; commentaires « # ». Clé du dictionnaire : section + "\n" + clé.
        static Dictionary<string, string> LireCfg(string chemin)
        {
            var res = new Dictionary<string, string>();
            string section = "";
            foreach (string brute in File.ReadAllLines(chemin))
            {
                string l = brute.Trim();
                if (l.Length == 0 || l.StartsWith("#")) continue;
                if (l.StartsWith("[") && l.EndsWith("]")) { section = l.Substring(1, l.Length - 2).Trim(); continue; }
                int i = l.IndexOf('=');
                if (i <= 0) continue;
                res[section + "\n" + l.Substring(0, i).Trim()] = l.Substring(i + 1).Trim();
            }
            return res;
        }
    }
}

// Code commun aux plugins Castle Story Rework (inclus dans chaque .csproj par <Compile Include="..\Commun\*.cs" />).
// - En-tête dans le journal : mod, version, version du jeu, version de BepInEx, DLL CastleStoryRework présentes.
// - Rapport de bug en une touche (Ctrl+F12 par défaut) : crée BepInEx/rapports/<date>/ avec rapport.txt et des copies
//   des journaux et réglages, puis ouvre le dossier. Chaque plugin compile sa propre copie de cette classe : le premier
//   chargé prend la main grâce à un marqueur posé dans l'AppDomain, les autres ne font qu'écrire leur en-tête.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace CastleStoryRework.Commun
{
    internal static class Rapport
    {
        const string Marqueur = "CastleStoryRework.Rapport.Proprietaire";
        internal const string PrefixeGuid = "fr.kiwisavage.castlestoryrework.";
        // Préfixe des GUID jusqu'aux versions publiées le 17/12/2026 (IA 0.41.2, Logistique 0.1.1, Magique 0.2.0,
        // Perf 0.9.1, Diag 0.14.1) : sert seulement à reprendre les anciens fichiers de réglages.
        internal const string AncienPrefixeGuid = "fr.ben.castlestoryrework.";

        /// <summary>Plugin Castle Story Rework, nouvel ou ancien identifiant (paquets mis à jour un par un).</summary>
        internal static bool EstGuidCsr(string guid)
        {
            return guid != null && (guid.StartsWith(PrefixeGuid) || guid.StartsWith(AncienPrefixeGuid));
        }

        /// <summary>À appeler au début d'Awake() de chaque plugin.</summary>
        internal static void Initialiser(BaseUnityPlugin plugin, ManualLogSource log, string nomMod, string version)
        {
            try { log.LogInfo(EnTete(nomMod, version)); }
            catch (Exception e) { log.LogWarning("En-tête du journal : " + e.Message); }
            ReprendreAncienFichier(plugin, log);

            try
            {
                var domaine = AppDomain.CurrentDomain;
                if (domaine.GetData(Marqueur) != null) return;
                domaine.SetData(Marqueur, nomMod);

                var touche = plugin.Config.Bind("Rapport de bug", "Touche",
                    new KeyboardShortcut(KeyCode.F12, KeyCode.LeftControl),
                    "Crée un dossier BepInEx\\rapports\\<date> avec les journaux et les réglages, à joindre à un " +
                    "signalement de bug. Ce réglage n'existe que dans le premier mod Castle Story Rework chargé. " +
                    "Ctrl gauche ou droit. Éviter F12 seule (nettoyage Lua du mod Diag).");
                var c = plugin.gameObject.AddComponent<RapportComposant>();
                c.Touche = touche;
                c.Log = log;
                log.LogInfo("Rapport de bug : touche " + touche.Value + " (BepInEx\\rapports).");
            }
            catch (Exception e) { log.LogWarning("Rapport de bug indisponible : " + e.Message); }
        }

        // Changement de GUID (ancien préfixe → fr.kiwisavage, 19/12/2026) : au premier lancement, si l'ancien fichier de réglages existe et
        // pas le nouveau, on le recopie sous le nouveau nom puis on recharge la configuration (avant tout Bind : à appeler
        // au tout début d'Awake), et l'ancien est renommé en .ancien. Le texte entier est repris, y compris les entrées que
        // le plugin ne déclare plus (BepInEx les garde) : la migration IA → Logistique/Magique sait aussi les y lire.
        static void ReprendreAncienFichier(BaseUnityPlugin plugin, ManualLogSource log)
        {
            try
            {
                string guid = MetadataHelper.GetMetadata(plugin).GUID;
                if (guid == null || !guid.StartsWith(PrefixeGuid)) return;
                string nouveau = plugin.Config.ConfigFilePath;
                string ancien = Path.Combine(Paths.ConfigPath, AncienPrefixeGuid + guid.Substring(PrefixeGuid.Length) + ".cfg");
                if (!File.Exists(ancien)) return;
                if (File.Exists(nouveau))
                {
                    log.LogInfo("Ancien fichier de réglages " + Path.GetFileName(ancien) + " ignoré : "
                                + Path.GetFileName(nouveau) + " existe déjà.");
                    return;
                }
                File.Copy(ancien, nouveau);
                plugin.Config.Reload();
                string garde = ancien + ".ancien";
                if (File.Exists(garde)) File.Delete(garde);
                File.Move(ancien, garde);
                log.LogInfo("Réglages repris de l'ancien fichier " + Path.GetFileName(ancien) + " (gardé sous "
                            + Path.GetFileName(garde) + ") vers " + Path.GetFileName(nouveau) + ".");
            }
            catch (Exception e) { log.LogWarning("Reprise de l'ancien fichier de réglages impossible : " + e.Message); }
        }

        internal static string VersionDuJeu()
        {
            try
            {
                string f = Path.Combine(Paths.GameRootPath, "version");
                return File.Exists(f) ? File.ReadAllText(f).Trim() : "inconnue (fichier version absent)";
            }
            catch (Exception e) { return "inconnue (" + e.Message + ")"; }
        }

        internal static string VersionBepInEx()
        {
            return typeof(BaseUnityPlugin).Assembly.GetName().Version.ToString();
        }

        /// <summary>Noms des DLL avant le renommage anglais (en minuscules ; outils/versions_mods.py, ANCIENNE_DLL).</summary>
        static readonly string[] AnciennesDll =
        {
            "castlestoryrework.ai.dll", "castlestoryrework.logistique.dll", "castlestoryrework.magique.dll",
            "castlestoryrework.perf.dll", "castlestoryrework.diag.dll", "castlestoryrework.meteo.dll",
            "castlestoryrework.agriculture.dll", "castlestoryrework.ennemis.dll", "castlestoryrework.garderobe.dll"
        };

        /// <summary>Chemins (relatifs à BepInEx\plugins) des DLL CastleStoryRework.*.dll installées.</summary>
        internal static List<string> DllInstallees()
        {
            var res = new List<string>();
            try
            {
                string racine = Paths.PluginPath;
                foreach (string f in Directory.GetFiles(racine, "CastleStoryRework.*.dll", SearchOption.AllDirectories))
                    res.Add(f.Substring(racine.Length).TrimStart('\\', '/'));
            }
            catch (Exception e) { res.Add("(lecture impossible : " + e.Message + ")"); }
            res.Sort(StringComparer.OrdinalIgnoreCase);
            return res;
        }

        static string EnTete(string nomMod, string version)
        {
            var dll = DllInstallees();
            var sb = new StringBuilder();
            sb.Append("=== Castle Story Rework - ").Append(nomMod).Append(' ').Append(version)
              .Append(" | jeu ").Append(VersionDuJeu())
              .Append(" | BepInEx ").Append(VersionBepInEx())
              .Append(" | DLL : ").Append(string.Join(", ", dll.ToArray())).Append(" ===");

            // Deux copies du même mod (installation à la main + gestionnaire de mods) : source de bugs difficiles à voir.
            var doublons = dll.GroupBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase)
                              .Where(g => g.Count() > 1).Select(g => g.Key).ToArray();
            if (doublons.Length > 0)
                sb.Append("\r\nATTENTION : DLL installée(s) en double : ").Append(string.Join(", ", doublons))
                  .Append(". Supprimez les copies en trop dans BepInEx\\plugins.");
            // DLL d'avant le renommage anglais des mods (même GUID : BepInEx écarte la plus ancienne, mais elle traîne).
            var anciennes = dll.Where(d => Array.IndexOf(AnciennesDll, Path.GetFileName(d).ToLowerInvariant()) >= 0).ToArray();
            if (anciennes.Length > 0)
                sb.Append("\r\nATTENTION : ancienne(s) DLL d'avant le renommage des mods : ").Append(string.Join(", ", anciennes))
                  .Append(". Elles sont remplacées par CastleStoryRework.SmarterBricktrons.dll, .Logistics, .Arcane, .Weather, ")
                  .Append(".Performance, .Diagnostics… : supprimez-les de BepInEx\\plugins.");
            if (!VersionDuJeu().StartsWith("v1.8.8"))
                sb.Append("\r\nATTENTION : ces mods sont faits pour Castle Story v1.8.8.");
            return sb.ToString();
        }
    }

    internal class RapportComposant : MonoBehaviour
    {
        internal ConfigEntry<KeyboardShortcut> Touche;
        internal ManualLogSource Log;
        string _message;
        float _messageJusqua;

        void Awake() { useGUILayout = false; } // seulement GUI.Box/GUI.Label : pas de mise en page à chaque image

        void Update()
        {
            if (Touche == null || !Appuye(Touche.Value)) return;
            try
            {
                string dossier = Creer();
                _message = "Rapport de bug créé : " + dossier;
                Log.LogInfo(_message);
                try { System.Diagnostics.Process.Start("explorer.exe", "\"" + dossier + "\""); }
                catch (Exception e) { Log.LogWarning("Ouverture du dossier impossible : " + e.Message); }
            }
            catch (Exception e)
            {
                _message = "Rapport de bug : échec (" + e.Message + ")";
                Log.LogError("Rapport de bug : " + e);
            }
            _messageJusqua = Time.realtimeSinceStartup + 8f;
        }

        // Ctrl droit vaut Ctrl gauche (IsDown refuse tout modificateur non prévu).
        static bool Appuye(KeyboardShortcut k)
        {
            if (k.IsDown()) return true;
            if (k.MainKey == KeyCode.None || !Input.GetKeyDown(k.MainKey) || !Input.GetKey(KeyCode.RightControl)) return false;
            foreach (var m in k.Modifiers) if (m == KeyCode.LeftControl) return !Input.GetKey(KeyCode.LeftControl);
            return false;
        }

        void OnGUI()
        {
            if (_message == null || Time.realtimeSinceStartup > _messageJusqua) return;
            var r = new Rect(20, Screen.height - 60, Screen.width - 40, 40);
            GUI.Box(r, "");
            GUI.Label(new Rect(r.x + 10, r.y + 10, r.width - 20, 24), _message);
        }

        string Creer()
        {
            // BepInEx garde les dernières lignes du journal en mémoire quelques secondes : on les écrit avant de copier.
            foreach (var l in BepInEx.Logging.Logger.Listeners)
            {
                var d = l as DiskLogListener;
                if (d != null && d.LogWriter != null) try { d.LogWriter.Flush(); } catch { }
            }

            string dossier = Path.Combine(Path.Combine(Paths.BepInExRootPath, "rapports"),
                                          DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
            Directory.CreateDirectory(dossier);
            var erreurs = new List<string>();

            Copier(Path.Combine(Paths.BepInExRootPath, "LogOutput.log"), dossier, erreurs);
            Copier(Path.Combine(Paths.BepInExRootPath, "LogOutput.log.1"), dossier, erreurs);
            Copier(Path.Combine(Paths.BepInExRootPath, "CastleStoryRework_freezes.csv"), dossier, erreurs);
            Copier(Path.Combine(Application.dataPath, "output_log.txt"), dossier, erreurs);
            try
            {
                foreach (string f in Directory.GetFiles(Paths.ConfigPath, "*.castlestoryrework.*.cfg"))
                    Copier(f, dossier, erreurs);
            }
            catch (Exception e) { erreurs.Add("réglages : " + e.Message); }

            File.WriteAllText(Path.Combine(dossier, "rapport.txt"), Texte(erreurs), new UTF8Encoding(true));
            return dossier;
        }

        static void Copier(string source, string dossier, List<string> erreurs)
        {
            if (!File.Exists(source)) return;
            try
            {
                // Les journaux sont encore ouverts en écriture par BepInEx, Unity ou Diag : partage en lecture/écriture.
                using (var lecture = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var ecriture = new FileStream(Path.Combine(dossier, Path.GetFileName(source)), FileMode.Create, FileAccess.Write))
                {
                    var tampon = new byte[81920];
                    int n;
                    while ((n = lecture.Read(tampon, 0, tampon.Length)) > 0) ecriture.Write(tampon, 0, n);
                }
            }
            catch (Exception e) { erreurs.Add(Path.GetFileName(source) + " : " + e.Message); }
        }

        static string Texte(List<string> erreurs)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Rapport Castle Story Rework - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("Joignez ce dossier compressé (clic droit > Compresser) à votre signalement :");
            sb.AppendLine("https://github.com/KiwiSavage/CastleStoryRework/issues");
            sb.AppendLine();
            sb.AppendLine("[Versions]");
            sb.AppendLine("Jeu : " + Rapport.VersionDuJeu());
            sb.AppendLine("BepInEx : " + Rapport.VersionBepInEx());
            sb.AppendLine("Unity : " + Application.unityVersion);
            sb.AppendLine();
            sb.AppendLine("[Plugins chargés]");
            foreach (var kv in Chainloader.PluginInfos.OrderBy(p => p.Key))
            {
                var m = kv.Value.Metadata;
                sb.AppendLine(string.Format("{0} {1} ({2}){3}", m.Name, m.Version, m.GUID,
                    kv.Value.Instance == null ? " - NON CHARGÉ" : ""));
            }
            sb.AppendLine();
            sb.AppendLine("[DLL Castle Story Rework dans BepInEx\\plugins]");
            foreach (string d in Rapport.DllInstallees()) sb.AppendLine(d);
            sb.AppendLine();
            sb.AppendLine("[Réglages différents des valeurs par défaut]");
            int nb = 0;
            foreach (var kv in Chainloader.PluginInfos.OrderBy(p => p.Key))
            {
                if (!Rapport.EstGuidCsr(kv.Key) || kv.Value.Instance == null) continue;
                foreach (var e in kv.Value.Instance.Config)
                {
                    string valeur, defaut;
                    try
                    {
                        valeur = e.Value.GetSerializedValue();
                        defaut = TomlTypeConverter.ConvertToString(e.Value.DefaultValue, e.Value.SettingType);
                    }
                    catch { continue; }
                    if (valeur == defaut) continue;
                    sb.AppendLine(string.Format("{0} [{1}] {2} = {3} (défaut : {4})",
                        kv.Value.Metadata.Name, e.Key.Section, e.Key.Key, valeur, defaut));
                    nb++;
                }
            }
            if (nb == 0) sb.AppendLine("(aucun)");
            sb.AppendLine();
            sb.AppendLine("[Partie]");
            try { sb.AppendLine("Scène : " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name); }
            catch (Exception e) { sb.AppendLine("Scène : inconnue (" + e.Message + ")"); }
            sb.AppendLine(string.Format("Temps depuis le lancement : {0:0} min", Time.realtimeSinceStartup / 60f));
            sb.AppendLine("Vitesse du jeu : x" + Time.timeScale.ToString("0.##"));
            sb.AppendLine();
            sb.AppendLine("[Système]");
            sb.AppendLine("OS : " + SystemInfo.operatingSystem);
            sb.AppendLine("Processeur : " + SystemInfo.processorType + " (" + SystemInfo.processorCount + " cœurs)");
            sb.AppendLine("Mémoire : " + SystemInfo.systemMemorySize + " Mo");
            sb.AppendLine("Carte graphique : " + SystemInfo.graphicsDeviceName + " (" + SystemInfo.graphicsMemorySize + " Mo)");
            sb.AppendLine("Écran : " + Screen.width + "x" + Screen.height + (Screen.fullScreen ? " plein écran" : " fenêtré"));
            if (erreurs.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("[Fichiers non copiés]");
                foreach (string e in erreurs) sb.AppendLine(e);
            }
            return sb.ToString();
        }
    }
}

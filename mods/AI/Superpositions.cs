// Superpositions : applique EN MÉMOIRE, au chargement, les modifications des fichiers du jeu (Lua, Livre, langues)
// que faisait patches\Appliquer-Patchs.ps1 sur le disque. Les fichiers du jeu ne sont plus modifiés : le mod peut être
// installé par un gestionnaire (Thunderstore, r2modman, Gale) sur une copie neuve du jeu.
//
// Les blocs viennent de la ressource Superpositions/remplacements.txt de chaque plugin (IA, Logistique, Magique), vérifiée
// par outils\Generer-Superpositions.py. Chaque bloc = quelques lignes d'origine (ancre) et leur remplacement.
// 0.41.0 : chaque plugin enregistre ses blocs (Enregistrer, dans son Awake, avant le chargement des Lua) ; un bloc n'est
// appliqué que si son plugin est chargé. Par fichier, les plugins passent dans l'ordre (IA, Logistique, Magique), chacun
// tout ou rien : un plugin dont un bloc ne s'applique pas laisse le fichier tel que l'ont laissé les précédents.
// Un fichier déjà patché sur le disque est reconnu et laissé tel quel.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using HarmonyLib;
using MoonSharp.Interpreter;
using UnityEngine;

namespace CastleStoryRework.AI
{
    public static class Superpositions
    {
        class Bloc
        {
            public List<string> Avant = new List<string>(), Apres = new List<string>();
            public bool SansFinAvant, SansFinApres;
            // @DEJA <texte> : bloc considéré comme appliqué si ce texte est déjà dans le fichier.
            // @TOUS : remplace toutes les occurrences de l'ancre (au moins une), au lieu d'exiger une ancre unique.
            public string Deja;
            public bool Tous;
            public string Mod;
            public int Ordre, Rang;
        }

        // Fichier ajouté par un plugin : ressource lue dans l'assemblage de ce plugin.
        class Ajout { public Assembly Asm; public string Ressource; public string Mod; }

        class Resultat { public string Origine, Patche; }

        const string PrefixeRessource = "Csr/";
        const string PrefixeFichiers = "Csr/fichiers/";

        // Chemin normalisé (« info/lua/… », minuscules) -> blocs, triés par ordre du plugin puis dans l'ordre du fichier.
        static readonly Dictionary<string, List<Bloc>> _blocs = new Dictionary<string, List<Bloc>>();
        static readonly Dictionary<string, string> _cheminsAffiches = new Dictionary<string, string>();
        // Fichiers ajoutés : chemin normalisé -> ressource et plugin.
        static readonly Dictionary<string, Ajout> _ajouts = new Dictionary<string, Ajout>();
        static readonly List<string> _mods = new List<string>();
        // journal de chaque plugin enregistré : ses lignes « Patch Lua OK / ÉCHEC [mod] » vont dans sa source à lui
        static readonly Dictionary<string, BepInEx.Logging.ManualLogSource> _journaux = new Dictionary<string, BepInEx.Logging.ManualLogSource>();

        static BepInEx.Logging.ManualLogSource JournalDe(string mod)
        {
            BepInEx.Logging.ManualLogSource j;
            return mod != null && _journaux.TryGetValue(mod, out j) && j != null ? j : Plugin.Log;
        }
        static bool _installe;
        static readonly Dictionary<string, Resultat> _cache = new Dictionary<string, Resultat>();
        static readonly Dictionary<string, string> _textesAjouts = new Dictionary<string, string>();
        static readonly HashSet<string> _journalises = new HashSet<string>();
        static readonly object _verrou = new object();

        static Type _typeLoader;
        static IDictionary _fileCache;
        static Type _typeFileInfo;
        static FieldInfo _champTimestamp, _champCode;

        public static int NbBlocs { get; private set; }

        // 0.40.1 : avec Actives = false, les fichiers du jeu restent ceux d'origine ; le C# ne doit alors rien publier
        // qui n'ait de sens qu'avec les blocs modifiés (globales Lua, énumérations, commandes du Livre).
        // Renvoie true si l'élément doit être sauté, et l'écrit une seule fois dans le journal.
        static readonly HashSet<string> _sautes = new HashSet<string>();
        public static bool Sauter(string element)
        {
            if (Plugin.SuperpositionsActives == null || Plugin.SuperpositionsActives.Value) return false;
            if (_sautes.Add(element))
                Plugin.Log.LogInfo("[" + element + "] non publié(e) : Fichiers du jeu (en memoire) / Actives = false");
            return true;
        }

        static string Normaliser(string chemin)
        {
            if (string.IsNullOrEmpty(chemin)) return "";
            string c = chemin.Replace('\\', '/');
            while (c.Contains("//")) c = c.Replace("//", "/");
            string bas = c.ToLowerInvariant();
            int i = bas.StartsWith("info/") ? 0 : bas.LastIndexOf("/info/", StringComparison.Ordinal);
            if (i > 0) i++;
            return i >= 0 ? bas.Substring(i) : bas;
        }

        // ---------- Chargement des ressources ----------

        // Enregistre les blocs et fichiers ajoutés d'un plugin : ressources « Csr/remplacements.txt » et « Csr/fichiers/… »
        // de son assemblage. À appeler dans Awake (après l'IA, grâce à BepInDependency), avant le chargement des Lua.
        // ordre : 0 = IA, 1 = Logistique, 2 = Magique (les blocs d'un plugin s'appliquent sur le résultat des précédents).
        // journal : source du plugin appelant (null = celle de l'IA).
        public static void Enregistrer(Assembly asm, string mod, int ordre, BepInEx.Logging.ManualLogSource journal = null)
        {
            if (asm == null || string.IsNullOrEmpty(mod)) return;
            var log = journal ?? Plugin.Log;
            int nbBlocs = 0, nbAjouts = 0;
            var fichiers = new HashSet<string>();
            try
            {
                lock (_verrou)
                {
                    if (_mods.Contains(mod)) { log.LogWarning("Superpositions : " + mod + " déjà enregistré"); return; }
                    foreach (string nom in asm.GetManifestResourceNames())
                    {
                        string n = nom.Replace('\\', '/');
                        if (!n.StartsWith(PrefixeFichiers, StringComparison.Ordinal)) continue;
                        string cle = Normaliser(n.Substring(PrefixeFichiers.Length));
                        Ajout autre;
                        if (_ajouts.TryGetValue(cle, out autre))
                            log.LogWarning("Superpositions : fichier ajouté " + cle + " fourni par " + autre.Mod + " et " + mod
                                                  + " (celui de " + mod + " est gardé)");
                        _ajouts[cle] = new Ajout { Asm = asm, Ressource = nom, Mod = mod };
                        nbAjouts++;
                    }
                    string texte = LireRessourceTexte(asm, PrefixeRessource + "remplacements.txt");
                    if (texte != null)
                    {
                        var nouveaux = Lire(texte, mod, ordre, fichiers);
                        foreach (KeyValuePair<string, List<Bloc>> f in nouveaux)
                        {
                            List<Bloc> liste;
                            if (!_blocs.TryGetValue(f.Key, out liste)) _blocs[f.Key] = liste = new List<Bloc>();
                            liste.AddRange(f.Value);
                            // tri stable : ordre du plugin, puis rang dans le fichier
                            liste.Sort((a, b) => a.Ordre != b.Ordre ? a.Ordre.CompareTo(b.Ordre) : a.Rang.CompareTo(b.Rang));
                            nbBlocs += f.Value.Count;
                        }
                    }
                    NbBlocs += nbBlocs;
                    _mods.Add(mod);
                    _journaux[mod] = log;
                    // un fichier déjà lu (improbable : les Lua sont chargés après les Awake) sera recalculé
                    _cache.Clear();
                }
            }
            catch (Exception e) { log.LogError("Superpositions : lecture des ressources de " + mod + " échouée : " + e.Message); return; }
            log.LogInfo("Superpositions [" + mod + "] : " + nbBlocs + " bloc(s) dans " + fichiers.Count + " fichier(s), "
                               + nbAjouts + " fichier(s) ajouté(s).");
            if (_installe) InstallerPlans(mod);
        }

        static Dictionary<string, List<Bloc>> Lire(string texte, string mod, int ordre, HashSet<string> fichiers)
        {
            var res = new Dictionary<string, List<Bloc>>();
            string fichier = null;
            Bloc bloc = null;
            foreach (string brute in texte.Split('\n'))
            {
                string l = brute.EndsWith("\r") ? brute.Substring(0, brute.Length - 1) : brute;
                if (bloc != null)
                {
                    if (l == "@FIN") { bloc.Rang = res[fichier].Count; res[fichier].Add(bloc); bloc = null; }
                    else if (l == "@SANSFIN<") bloc.SansFinAvant = true;
                    else if (l == "@SANSFIN>") bloc.SansFinApres = true;
                    else if (l == "@TOUS") bloc.Tous = true;
                    else if (l.StartsWith("@DEJA ")) bloc.Deja = l.Substring(6);
                    else if (l.StartsWith("<")) bloc.Avant.Add(l.Substring(1));
                    else if (l.StartsWith(">")) bloc.Apres.Add(l.Substring(1));
                    else throw new Exception("ligne inattendue dans un bloc de " + fichier + " : " + l);
                }
                else if (l.StartsWith("@FICHIER "))
                {
                    string chemin = l.Substring(9).Trim();
                    fichier = Normaliser(chemin);
                    _cheminsAffiches[fichier] = chemin;
                    fichiers.Add(fichier);
                    if (!res.ContainsKey(fichier)) res[fichier] = new List<Bloc>();
                }
                else if (l.StartsWith("@BLOC"))
                {
                    if (fichier == null) throw new Exception("@BLOC avant @FICHIER");
                    bloc = new Bloc { Mod = mod, Ordre = ordre };
                }
            }
            if (bloc != null) throw new Exception("bloc non terminé (@FIN manquant) dans " + fichier);
            return res;
        }

        static Stream OuvrirRessource(Assembly asm, string nom)
        {
            Stream s = asm.GetManifestResourceStream(nom);
            if (s != null) return s;
            foreach (string n in asm.GetManifestResourceNames())
                if (n.Replace('\\', '/') == nom) return asm.GetManifestResourceStream(n);
            return null;
        }

        static string LireRessourceTexte(Assembly asm, string nom)
        {
            using (Stream s = OuvrirRessource(asm, nom))
            {
                if (s == null) return null;
                using (var r = new StreamReader(s, new UTF8Encoding(false), true)) return r.ReadToEnd();
            }
        }

        // ---------- Application des blocs ----------

        static int Compter(string texte, string motif)
        {
            if (motif.Length == 0) return 0;
            int n = 0, i = 0;
            while ((i = texte.IndexOf(motif, i, StringComparison.Ordinal)) >= 0) { n++; i += motif.Length; }
            return n;
        }

        static string Assembler(List<string> lignes, bool sansFin, string fin)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < lignes.Count; i++)
            {
                sb.Append(lignes[i]);
                if (i < lignes.Count - 1 || !sansFin) sb.Append(fin);
            }
            return sb.ToString();
        }

        // Applique les blocs d'UN plugin (blocs[debut..fin[). Renvoie le texte modifié, ou null si un bloc ne s'applique pas
        // (rien n'est alors modifié pour ce plugin).
        static string AppliquerBlocs(string texte, List<Bloc> blocs, int debut, int fin, string finLigne,
                                     out int appliques, out string erreur)
        {
            appliques = 0; erreur = null;
            string t = texte;
            for (int k = debut; k < fin; k++)
            {
                Bloc b = blocs[k];
                if (b.Deja != null && t.Contains(b.Deja)) continue;               // déjà appliqué (marqueur)
                string avant = Assembler(b.Avant, b.SansFinAvant, finLigne);
                string apres = Assembler(b.Apres, b.SansFinApres, finLigne);
                bool apresContientAvant = apres.Contains(avant);
                int nAvant = Compter(t, avant);
                bool apresPresent = apres.Length > 0 && t.Contains(apres);
                if (b.Deja == null && apresContientAvant && apresPresent) continue; // déjà appliqué
                if (nAvant == 1 || (b.Tous && nAvant > 1)) { t = t.Replace(avant, apres); appliques++; continue; }
                if (b.Deja == null && nAvant == 0 && apresPresent) continue;        // déjà appliqué
                erreur = "bloc " + (b.Rang + 1) + " : ancre " + (nAvant == 0 ? "introuvable" : "trouvée " + nAvant + " fois")
                         + " (« " + (b.Avant.Count > 0 ? b.Avant[0].Trim() : "") + " »)";
                return null;
            }
            return t;
        }

        // Applique les blocs du fichier au texte, plugin par plugin. Sans bloc pour ce fichier : renvoie le texte tel quel.
        public static string Patcher(string chemin, string texte)
        {
            if (texte == null || !Plugin.SuperpositionsActives.Value) return texte;
            string cle = Normaliser(chemin);
            List<Bloc> blocs;
            if (!_blocs.TryGetValue(cle, out blocs) || blocs.Count == 0) return texte;
            lock (_verrou)
            {
                Resultat r;
                if (_cache.TryGetValue(cle, out r) && (ReferenceEquals(r.Origine, texte) || r.Origine == texte)) return r.Patche;

                bool premier = _journalises.Add(cle);
                string nomAffiche = _cheminsAffiches[cle];
                string finLigne = texte.Contains("\r\n") ? "\r\n" : "\n";
                string t = texte;
                int debut = 0;
                while (debut < blocs.Count)
                {
                    int fin = debut;
                    while (fin < blocs.Count && blocs[fin].Mod == blocs[debut].Mod) fin++;
                    string mod = blocs[debut].Mod;
                    int n; string erreur;
                    string patche = AppliquerBlocs(t, blocs, debut, fin, finLigne, out n, out erreur);
                    if (patche == null)
                    {
                        if (premier) JournalDe(mod).LogError("Patch Lua ÉCHEC [" + mod + "] : " + nomAffiche + " non modifié par " + mod
                            + ", " + erreur + ". Version du jeu différente, ou fichier déjà modifié par un autre mod ?");
                    }
                    else
                    {
                        t = patche;
                        if (premier)
                        {
                            if (n == 0) JournalDe(mod).LogInfo("Patch Lua OK [" + mod + "] : " + nomAffiche + " (déjà appliqué sur le disque)");
                            else JournalDe(mod).LogInfo("Patch Lua OK [" + mod + "] : " + nomAffiche + " (" + n + "/" + (fin - debut) + " bloc(s))");
                        }
                    }
                    debut = fin;
                }
                _cache[cle] = new Resultat { Origine = texte, Patche = t };
                return t;
            }
        }

        static string TexteAjout(string cle)
        {
            Ajout a;
            if (!_ajouts.TryGetValue(cle, out a)) return null;
            lock (_verrou)
            {
                string t;
                if (!_textesAjouts.TryGetValue(cle, out t))
                {
                    t = LireRessourceTexte(a.Asm, a.Ressource);
                    _textesAjouts[cle] = t;
                    if (_journalises.Add(cle)) JournalDe(a.Mod).LogInfo("Patch Lua OK [" + a.Mod + "] : fichier ajouté en mémoire " + cle);
                }
                return t;
            }
        }

        // ---------- Installation des accroches ----------

        public static void Installer(Harmony h)
        {
            Enregistrer(typeof(Superpositions).Assembly, "IA", 0, Plugin.Log);
            VerifierVersionDuJeu();

            _typeLoader = AccessTools.TypeByName("Brix.Lua.BrixScriptLoader");
            if (_typeLoader != null)
            {
                FieldInfo fc = AccessTools.Field(_typeLoader, "_fileCache");
                _fileCache = fc == null ? null : fc.GetValue(null) as IDictionary;
                _typeFileInfo = AccessTools.Inner(_typeLoader, "FileInfo");
                if (_typeFileInfo != null)
                {
                    _champTimestamp = AccessTools.Field(_typeFileInfo, "timestamp");
                    _champCode = AccessTools.Field(_typeFileInfo, "code");
                }
            }
            Accrocher(h, _typeLoader == null ? null : AccessTools.Method(_typeLoader, "MoonSharp.Interpreter.Loaders.IScriptLoader.LoadFile"),
                "BrixScriptLoader.LoadFile", "LoadFilePrefix", "LoadFilePostfix", null);
            Accrocher(h, AccessTools.Method(AccessTools.TypeByName("UIGameObserver"), "lua_GetFilenamesAtPath"),
                "UIGameObserver.lua_GetFilenamesAtPath", null, "GetFilenamesPostfix", null);
            Accrocher(h, AccessTools.Method(AccessTools.TypeByName("Brix.Legacy.Livre"), "Lire", new[] { typeof(string), typeof(string) }),
                "Livre.Lire", null, null, "LivreTranspiler");
            Accrocher(h, AccessTools.Method(AccessTools.TypeByName("Brix.Assets.Asset_Language"), "Disk_ReadCSV"),
                "Asset_Language.Disk_ReadCSV", null, "LangueCsvPostfix", null);
            _installe = true;
            foreach (string m in _mods) InstallerPlans(m);
        }

        static void Accrocher(Harmony h, MethodBase cible, string nom, string prefixe, string postfixe, string transpiler)
        {
            if (cible == null) { Plugin.Log.LogWarning("Superpositions : méthode introuvable " + nom); return; }
            try
            {
                h.Patch(cible,
                    prefix: prefixe == null ? null : new HarmonyMethod(typeof(Superpositions).GetMethod(prefixe)),
                    postfix: postfixe == null ? null : new HarmonyMethod(typeof(Superpositions).GetMethod(postfixe)),
                    transpiler: transpiler == null ? null : new HarmonyMethod(typeof(Superpositions).GetMethod(transpiler)));
                if (transpiler != null && _livreAppels == 0)
                    Plugin.Log.LogWarning("Superpositions : " + nom + " patché mais aucune lecture remplacée (attendu : 2)");
                else
                    Plugin.Log.LogInfo("Patch OK : " + nom + (transpiler != null ? " (" + _livreAppels + " lecture(s) remplacée(s))" : ""));
            }
            catch (Exception e) { Plugin.Log.LogError("Superpositions : patch " + nom + " échoué : " + e.Message); }
        }

        static void VerifierVersionDuJeu()
        {
            try
            {
                string f = Path.Combine(RacineDuJeu(), "version");
                string v = File.Exists(f) ? File.ReadAllText(f).Trim() : "(fichier version absent)";
                if (v != "v1.8.8")
                    Plugin.Log.LogWarning("Superpositions : jeu en version « " + v + " », le mod est prévu pour v1.8.8 : "
                                          + "certains blocs peuvent ne pas s'appliquer.");
            }
            catch { }
        }

        static string RacineDuJeu() { return Path.GetDirectoryName(Application.dataPath); }

        // ---------- Lua : BrixScriptLoader.LoadFile (gameplayTest, menus, require, loadfile…) ----------

        // Fichier ajouté (absent du disque) : on renvoie notre contenu sans laisser le jeu toucher au disque.
        public static bool LoadFilePrefix(string __0, ref object __result)
        {
            if (!Plugin.SuperpositionsActives.Value || _ajouts.Count == 0) return true;
            try
            {
                string cle = Normaliser(__0);
                if (!_ajouts.ContainsKey(cle) || File.Exists(__0)) return true;
                string t = TexteAjout(cle);
                if (t == null) return true;
                __result = t;
                return false;
            }
            catch (Exception e) { Plugin.Log.LogError("Superpositions LoadFile : " + e.Message); return true; }
        }

        public static void LoadFilePostfix(string __0, ref object __result)
        {
            try
            {
                string s = __result as string;
                if (s != null) __result = Patcher(__0, s);
            }
            catch (Exception e) { Plugin.Log.LogError("Superpositions LoadFile : " + e.Message); }
        }

        // Data_Article.lua liste le dossier des infobulles puis fait loadfile(chemin) : on ajoute nos fichiers
        // à la liste, et dans le cache du chargeur (sinon ResolvePath ne les trouve pas : File.Exists).
        public static void GetFilenamesPostfix(CallbackArguments args, ref DynValue __result)
        {
            if (!Plugin.SuperpositionsActives.Value || _ajouts.Count == 0 || __result.Type != DataType.String) return;
            try
            {
                string dossier = args.AsString(0, "GetFilenamesInLuaFolder", false).Replace('\\', '/');
                if (!dossier.EndsWith("/")) dossier += "/";
                string cleDossier = Normaliser(dossier);
                string liste = __result.String;
                var noms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string p in liste.Split(','))
                    if (p.Length > 0) noms.Add(Path.GetFileName(p));
                var sb = new StringBuilder(liste);
                bool change = false;
                foreach (string cle in _ajouts.Keys)
                {
                    if (!cle.EndsWith(".lua") || !cle.StartsWith(cleDossier) || cle.IndexOf('/', cleDossier.Length) >= 0) continue;
                    string nomFichier = Path.GetFileName(NomReel(cle));
                    if (noms.Contains(nomFichier)) continue;
                    string chemin = dossier + nomFichier;
                    if (!AjouterAuCacheDuChargeur(chemin, cle)) continue;
                    if (sb.Length > 0) sb.Append(',');
                    sb.Append(chemin);
                    change = true;
                }
                if (change) __result = DynValue.NewString(sb.ToString());
            }
            catch (Exception e) { Plugin.Log.LogError("Superpositions GetFilenamesAtPath : " + e.Message); }
        }

        // Nom avec la casse d'origine (les clés sont en minuscules).
        static string NomReel(string cle)
        {
            string ressource = _ajouts[cle].Ressource.Replace('\\', '/');
            return ressource.Substring(PrefixeFichiers.Length);
        }

        static bool AjouterAuCacheDuChargeur(string chemin, string cle)
        {
            if (_fileCache == null || _champTimestamp == null || _champCode == null) return false;
            lock (_verrou)
            {
                if (_fileCache.Contains(chemin)) return true;
                string t = TexteAjout(cle);
                if (t == null) return false;
                object info = Activator.CreateInstance(_typeFileInfo);
                _champTimestamp.SetValue(info, long.MaxValue);
                _champCode.SetValue(info, t);
                _fileCache.Add(chemin, info);
                return true;
            }
        }

        // ---------- Livre (menus circulaires) : Livre.Lire lit avec File.ReadAllText ----------

        static int _livreAppels;

        public static string LireLivre(string chemin)
        {
            return Patcher(chemin, File.ReadAllText(chemin));
        }

        public static IEnumerable<CodeInstruction> LivreTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo lire = AccessTools.Method(typeof(File), "ReadAllText", new[] { typeof(string) });
            MethodInfo repl = typeof(Superpositions).GetMethod("LireLivre");
            foreach (CodeInstruction ci in instructions)
            {
                if (ci.Calls(lire)) { ci.operand = repl; _livreAppels++; }
                yield return ci;
            }
        }

        // ---------- Langues : Asset_Language.Disk_ReadCSV ----------

        public static void LangueCsvPostfix(object __instance, ref string __result)
        {
            if (__result == null) return;
            try
            {
                string dossier = Traverse.Create(__instance).Property("path").GetValue<string>();
                string nomCsv = Traverse.Create(__instance.GetType()).Field("__F_LANGUAGE").GetValue<string>();
                // Disk_ReadCSV rejoint les lignes avec "\r\n" SANS fin de ligne finale, alors que les blocs viennent du
                // fichier (qui en a une) : on la remet le temps d'appliquer les blocs, sinon un bloc en fin de fichier
                // ne serait pas reconnu comme déjà appliqué et serait inséré deux fois.
                string texte = __result.EndsWith("\n") ? __result : __result + "\r\n";
                string patche = Patcher((dossier ?? "") + (nomCsv ?? "language.csv"), texte);
                if (!__result.EndsWith("\n") && patche.EndsWith("\r\n")) patche = patche.Substring(0, patche.Length - 2);
                __result = patche;
            }
            catch (Exception e) { Plugin.Log.LogError("Superpositions langue : " + e.Message); }
        }

        // ---------- Plans (blueprints) ajoutés : copiés sur le disque si leur dossier n'existe pas ----------
        // Seule exception à « rien n'est écrit dans le jeu » : le jeu liste lui-même les dossiers de plans, un plan doit
        // donc exister sur le disque. Copié une seule fois (dossier absent) : un joueur qui supprime le plan ne le voit pas
        // revenir ; il reste en place si le mod est désinstallé (c'est un plan ordinaire).

        static void InstallerPlans(string mod)
        {
            if (!Plugin.SuperpositionsActives.Value) return;
            var dossiersACopier = new Dictionary<string, bool>();
            foreach (KeyValuePair<string, Ajout> a in _ajouts)
            {
                if (a.Value.Mod != mod || !a.Key.StartsWith("info/blueprints/")) continue;
                try
                {
                    string relatif = NomReel(a.Key);
                    string cible = Path.Combine(RacineDuJeu(), relatif.Replace('/', Path.DirectorySeparatorChar));
                    string dossier = Path.GetDirectoryName(cible);
                    string dossierPlan = Path.Combine(RacineDuJeu(), string.Join(Path.DirectorySeparatorChar.ToString(),
                        relatif.Split('/'), 0, 3));                                   // Info/Blueprints/<Plan>
                    if (!dossiersACopier.ContainsKey(dossierPlan)) dossiersACopier[dossierPlan] = !Directory.Exists(dossierPlan);
                    if (!dossiersACopier[dossierPlan] || File.Exists(cible)) continue;
                    if (!Directory.Exists(dossier)) Directory.CreateDirectory(dossier);
                    using (Stream s = OuvrirRessource(a.Value.Asm, a.Value.Ressource))
                    using (FileStream f = File.Create(cible))
                    {
                        var tampon = new byte[8192];
                        int n;
                        while ((n = s.Read(tampon, 0, tampon.Length)) > 0) f.Write(tampon, 0, n);
                    }
                    JournalDe(mod).LogInfo("Superpositions [" + mod + "] : plan installé " + relatif);
                }
                catch (Exception e) { Plugin.Log.LogError("Superpositions : copie du plan " + a.Key + " échouée : " + e.Message); }
            }
        }
    }
}

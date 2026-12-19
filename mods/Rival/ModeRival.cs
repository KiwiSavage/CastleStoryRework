// ModeRival : le mode de jeu « Rival » du menu solo, créé EN MÉMOIRE (rien n'est écrit dans le dossier du jeu).
// Fiche : docs/design/mode-rival-menu.md.
//
// - AssetRival (Asset_Gamemode) : codename « rival », mêmes fichiers que la Conquête (path = dossier conquest : Lua,
//   validateur de carte, factions, images). Contexte solo seulement : absent des requêtes multijoueur du jeu.
// - PresetRival (Asset_GamemodePreset) : trois presets (Facile, Normal, Difficile), copies en mémoire des presets
//   Conquête Easy/Normal/Hard, plus sv_Settings.csrRival = true et csrRivalDifficulte (lus par le Lua du Rival).
// - Insertion dans les caches du jeu (AssetDispensary.gamemodes et .presets) par des postfix de RefreshCache ; le mode
//   suit la Conquête dans la liste. Plugin.Actif = faux : ni mode ni presets (comme sans le plugin).
// - Sauvegarde : le mode enregistré est « conquest » et le preset celui de la Conquête d'origine (Asset_Map.Disk_WriteMeta),
//   pour qu'une partie Rival se recharge sans le plugin. Le Rival est porté par sv_Settings.csrRival et csr_rival.
// Les surcharges Disk_WriteMeta / Disk_Overwrite / Disk_WriteAsNew ne font rien : ces assets pointent vers les fichiers
// de la Conquête, qu'ils ne doivent jamais réécrire.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Brix.Assets;
using HarmonyLib;

namespace CastleStoryRework.Rival
{
    internal sealed class AssetRival : Asset_Gamemode
    {
        internal AssetRival(string path) : base(path)
        {
            _codename = ModeRival.Code;
            _rawDisplayName = "##mode_rival";
            _rawDescription = "##mode_rival_info";
            customName = string.Empty;
            playableContext = AssetPlayableContext.Singleplayer;
            authorType = AssetAuthorType.Official;
            order = -2; // après les modes d'origine (-1) dans les listes triées : jamais le mode par défaut d'une carte
        }

        internal void Renommer(string code) { _codename = code; }

        protected override void Disk_WriteMeta() { }
        public override void Disk_Overwrite() { }
        public override void Disk_WriteAsNew(AssetAuthorType author) { }
    }

    internal sealed class PresetRival : Asset_GamemodePreset
    {
        internal readonly string CodeRival;     // rival_facile, rival_normal, rival_difficile
        internal readonly string CodeConquete;  // codename du preset Conquête copié (écrit dans la sauvegarde)

        internal PresetRival(string fichier, string cle, string difficulte, int ordre, bool parDefaut) : base(fichier)
        {
            CodeConquete = _codename;
            // copie des réglages Conquête (lecture du fichier par l'accesseur du jeu), puis les clés du Rival
            var copie = new Dictionary<string, object>();
            Dictionary<string, object> lus = settings;
            if (lus != null) foreach (var kv in lus) copie[kv.Key] = kv.Value;
            copie["csrRival"] = true;
            copie["csrRivalDifficulte"] = difficulte;
            settings = copie;

            CodeRival = "rival_" + cle;
            _codename = CodeRival;
            _rawDisplayName = "##mode_rival_preset_" + cle;
            _rawDescription = "##mode_rival_preset_" + cle + "_info";
            customName = string.Empty;
            targetGamemode = ModeRival.Code;
            playableContext = AssetPlayableContext.Singleplayer;
            authorType = AssetAuthorType.Official;
            order = ordre;
            isDefault = parDefaut;
        }

        internal void Renommer(string code) { _codename = code; }

        protected override void Disk_WriteMeta() { }
        public override void Disk_Overwrite() { }
        public override void Disk_WriteAsNew(AssetAuthorType author) { }
    }

    internal static class ModeRival
    {
        internal const string Code = "rival";

        static AssetRival _mode;
        static readonly List<PresetRival> _presets = new List<PresetRival>();
        static bool _construit, _echec;
        static FieldInfo _fAssetsModes, _fAssetsPresets;
        static int _dernierJournal = -1; // 1 = ajouté, 0 = masqué : une ligne par changement
        static float _prochainControle;

        internal static AssetRival Mode { get { return _mode; } }

        // Mode présent dans le cache du jeu (donc proposé au menu).
        internal static bool Present
        {
            get
            {
                if (_mode == null) return false;
                List<Asset_Gamemode> l = AssetsModes();
                return l != null && l.Contains(_mode);
            }
        }

        internal static void Init(Harmony h)
        {
            _fAssetsModes = AccessTools.Field(typeof(AssetHandler<Asset_Gamemode>), "_assets");
            _fAssetsPresets = AccessTools.Field(typeof(AssetHandler<Asset_GamemodePreset>), "_assets");

            try
            {
                // méthode générique partagée par tous les AssetHandler<T> : le postfix filtre l'instance des modes
                h.Patch(AccessTools.Method(typeof(AssetHandler<Asset_Gamemode>), "RefreshCache"),
                    postfix: new HarmonyMethod(typeof(ModeRival).GetMethod("ModesRefreshPostfix")));
                Plugin.Log.LogInfo("Patch OK : Rival.ModeRival (AssetHandler<Asset_Gamemode>.RefreshCache : mode Rival)");
            }
            catch (Exception e) { Plugin.Log.LogError("Rival.ModeRival (modes) : " + e); }

            try
            {
                h.Patch(AccessTools.Method(typeof(Asset_GamemodePreset.PresetHandler), "RefreshCache"),
                    postfix: new HarmonyMethod(typeof(ModeRival).GetMethod("PresetsRefreshPostfix")));
                Plugin.Log.LogInfo("Patch OK : Rival.ModeRival (PresetHandler.RefreshCache : presets Facile, Normal, Difficile)");
            }
            catch (Exception e) { Plugin.Log.LogError("Rival.ModeRival (presets) : " + e); }

            try
            {
                h.Patch(AccessTools.Method(typeof(Asset_Map), "Disk_WriteMeta", new[] { typeof(Asset_Map.MapType) }),
                    prefix: new HarmonyMethod(typeof(ModeRival).GetMethod("SauverPrefix")),
                    finalizer: new HarmonyMethod(typeof(ModeRival).GetMethod("SauverFinalizer")));
                Plugin.Log.LogInfo("Patch OK : Rival.ModeRival (Asset_Map.Disk_WriteMeta : sauvegarde en mode conquest)");
            }
            catch (Exception e) { Plugin.Log.LogError("Rival.ModeRival (sauvegarde) : " + e); }

            Plugin.Actif.SettingChanged += (s, a) => { try { Appliquer(); } catch (Exception e) { Plugin.Log.LogWarning("Rival : " + e.Message); } };
        }

        static List<Asset_Gamemode> AssetsModes()
        {
            if (_fAssetsModes == null) return null;
            return _fAssetsModes.GetValue(AssetDispensary.gamemodes) as List<Asset_Gamemode>;
        }

        static List<Asset_GamemodePreset> AssetsPresets()
        {
            if (_fAssetsPresets == null) return null;
            return _fAssetsPresets.GetValue(AssetDispensary.presets) as List<Asset_GamemodePreset>;
        }

        // Construction unique, à partir de l'asset Conquête du cache (fichiers lus, jamais écrits).
        static bool Construire(Asset_Gamemode conquete)
        {
            if (_construit) return _mode != null;
            if (_echec || conquete == null) return false;
            try
            {
                string dossier = conquete.path;
                string presets = dossier + "Presets/";
                AjouterPreset(presets + "Easy.json", "facile", "Facile", 0, false);
                AjouterPreset(presets + "Normal.json", "normal", "Normal", 1, true);
                AjouterPreset(presets + "Hard.json", "difficile", "Difficile", 2, false);
                if (_presets.Count == 0)
                {
                    Plugin.Log.LogWarning("Rival : aucun preset Conquête trouvé (" + presets + "), pas de mode Rival.");
                    _construit = true;
                    return false;
                }
                _mode = new AssetRival(dossier);
                _construit = true;
                return true;
            }
            catch (Exception e)
            {
                _echec = true;
                Plugin.Log.LogError("Rival : création du mode Rival échouée : " + e);
                return false;
            }
        }

        static void AjouterPreset(string fichier, string cle, string difficulte, int ordre, bool parDefaut)
        {
            if (!File.Exists(fichier))
            {
                Plugin.Log.LogWarning("Rival : preset Conquête absent (" + fichier + "), preset Rival " + difficulte + " sauté.");
                return;
            }
            _presets.Add(new PresetRival(fichier, cle, difficulte, ordre, parDefaut));
        }

        static Asset_Gamemode Conquete(List<Asset_Gamemode> l, out int index)
        {
            index = -1;
            for (int i = 0; i < l.Count; i++)
            {
                Asset_Gamemode g = l[i];
                if (g != null && !(g is AssetRival) && g.codename == "conquest" && g.authorType == AssetAuthorType.Official)
                {
                    index = i;
                    return g;
                }
            }
            return null;
        }

        // Ajoute ou retire le mode selon Actif ; renvoie vrai si la liste a changé.
        static bool AppliquerModes(List<Asset_Gamemode> l)
        {
            if (l == null) return false;
            int iRival = -1;
            for (int i = 0; i < l.Count; i++) if (l[i] is AssetRival) { iRival = i; break; }
            if (!Plugin.Actif.Value)
            {
                if (iRival >= 0) { l.RemoveAt(iRival); return true; }
                return false;
            }
            if (iRival >= 0) return false;
            int iConq;
            Asset_Gamemode conq = Conquete(l, out iConq);
            if (conq == null || !Construire(conq)) return false;
            l.Insert(iConq + 1, _mode);
            return true;
        }

        static void AppliquerPresets(List<Asset_GamemodePreset> l)
        {
            if (l == null) return;
            // Le jeu lit les presets de chaque mode dans « <dossier du mode>/Presets/ » : le mode Rival partage le dossier
            // de la Conquête, d'où des doublons à retirer (même fichier).
            HashSet<string> vus = null;
            for (int i = l.Count - 1; i >= 0; i--)
            {
                Asset_GamemodePreset p = l[i];
                if (p is PresetRival) { l.RemoveAt(i); continue; }
            }
            for (int i = 0; i < l.Count; i++)
            {
                Asset_GamemodePreset p = l[i];
                if (p == null || string.IsNullOrEmpty(p.path)) continue;
                if (vus == null) vus = new HashSet<string>();
                if (!vus.Add(p.path)) { l.RemoveAt(i); i--; }
            }
            if (Plugin.Actif.Value && _mode != null)
                for (int i = 0; i < _presets.Count; i++) l.Add(_presets[i]);
        }

        static void Journal()
        {
            int etat = Plugin.Actif.Value ? (_mode != null ? 1 : -1) : 0;
            if (etat == _dernierJournal || etat < 0) return;
            _dernierJournal = etat;
            if (etat == 1) Plugin.Log.LogInfo("Rival : mode Rival ajouté (" + _presets.Count + " presets), après Conquête, solo uniquement.");
            else Plugin.Log.LogInfo("Rival : mode Rival masqué (Actif = faux).");
        }

        // Actif changé dans F1 : caches mis à jour tout de suite, menu au prochain affichage.
        internal static void Appliquer()
        {
            AppliquerModes(AssetsModes());
            AppliquerPresets(AssetsPresets());
            Journal();
        }

        // Filet de sécurité (environ 1 fois par seconde, sans allocation) : si le postfix générique n'a pas pu être
        // posé, ou si un autre code a vidé le cache, le mode est remis ou retiré.
        internal static void Tick(float maintenant)
        {
            if (maintenant < _prochainControle) return;
            _prochainControle = maintenant + 1f;
            List<Asset_Gamemode> l = AssetsModes();
            if (l == null || l.Count == 0) return;
            bool present = _mode != null && l.Contains(_mode);
            if (present == Plugin.Actif.Value) return;
            if (Plugin.Actif.Value && (_echec || (_construit && _mode == null))) return; // création impossible : déjà journalisé
            if (AppliquerModes(l)) { AppliquerPresets(AssetsPresets()); Journal(); }
        }

        public static void ModesRefreshPostfix(object __instance)
        {
            try
            {
                if (!ReferenceEquals(__instance, AssetDispensary.gamemodes)) return;
                AppliquerModes(AssetsModes());
                Journal();
            }
            catch (Exception e) { Plugin.Log.LogWarning("Rival : mode non ajouté : " + e.Message); }
        }

        public static void PresetsRefreshPostfix()
        {
            try { AppliquerPresets(AssetsPresets()); }
            catch (Exception e) { Plugin.Log.LogWarning("Rival : presets non ajoutés : " + e.Message); }
        }

        // ---------- sauvegarde : mode « conquest » et preset Conquête d'origine ----------

        public static void SauverPrefix(out bool __state)
        {
            __state = false;
            try
            {
                GameParam gp = GameParam.instance;
                if (gp == null) return;
                if (_mode != null && ReferenceEquals(Traverse.Create(gp).Field("_gamemode").GetValue(), _mode))
                {
                    _mode.Renommer("conquest");
                    __state = true;
                }
                var p = Traverse.Create(gp).Field("_preset").GetValue() as PresetRival;
                if (p != null)
                {
                    p.Renommer(p.CodeConquete);
                    __state = true;
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("Rival : sauvegarde (mode) : " + e.Message); }
        }

        public static Exception SauverFinalizer(Exception __exception, bool __state)
        {
            if (__state)
            {
                if (_mode != null) _mode.Renommer(Code);
                for (int i = 0; i < _presets.Count; i++) _presets[i].Renommer(_presets[i].CodeRival);
            }
            return __exception;
        }
    }
}

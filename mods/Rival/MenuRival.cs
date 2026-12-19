// MenuRival : la tuile « Rival » du menu solo des modes de jeu (LegacyPlayGamemodeMenu), juste après la Conquête.
// Fiche : docs/design/mode-rival-menu.md.
//
// Le menu d'origine a trois tuiles fixes (opérations 62 Conquête, 63 Invasion, 64 Bac à sable) et trois correspondances
// en dur : opération → mode (GetOperationGamemode), index de tuile → image (GetGamemodeTexture), liste des opérations
// permises (IncludedOperations). La tuile Rival est une copie de la tuile Conquête (même prefab, mêmes actions), avec
// l'opération 19440 ; le titre et la description viennent du mode (##mode_rival, ##mode_rival_info), remplis par
// RefreshSelection comme pour les autres tuiles ; l'image est une vignette composée en mémoire (VignetteRival).
// Ce menu n'est ouvert que par les menus solo (SpNewGameStarterMenu, SpNewGameLibraryMenu) : jamais en multijoueur.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Brix.Assets;
using Brix.UI.Builder.Menu;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CastleStoryRework.Rival
{
    internal static class MenuRival
    {
        // espace distinct des messages UNet (9431-9440) ; l'énumération Operation du jeu va de 0 à 115
        internal const LegacyBaseMenu.Operation OpRival = (LegacyBaseMenu.Operation)19440;
        const LegacyBaseMenu.Operation OpConquete = (LegacyBaseMenu.Operation)62;

        static FieldInfo _fIncluses, _fSelection, _fNomsEtats;
        static MethodInfo _mCloner;

        internal static void Init(Harmony h)
        {
            _fIncluses = AccessTools.Field(typeof(LegacyPlayGamemodeMenu), "IncludedOperations");
            _fSelection = AccessTools.Field(typeof(LegacyPlayGamemodeMenu), "_selectedOperation");
            _fNomsEtats = AccessTools.Field(typeof(Container), "StateNameMap");
            _mCloner = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

            try
            {
                h.Patch(AccessTools.Method(typeof(LegacyPlayGamemodeMenu), "GetOperationGamemode"),
                    postfix: new HarmonyMethod(typeof(MenuRival).GetMethod("ModePostfix")));
                Plugin.Log.LogInfo("Patch OK : Rival.MenuRival (LegacyPlayGamemodeMenu.GetOperationGamemode : opération Rival)");
            }
            catch (Exception e) { Plugin.Log.LogError("Rival.MenuRival (mode) : " + e); }

            try
            {
                h.Patch(AccessTools.Method(typeof(LegacyPlayGamemodeMenu), "GetGamemodeTexture"),
                    postfix: new HarmonyMethod(typeof(MenuRival).GetMethod("ImagePostfix")));
                Plugin.Log.LogInfo("Patch OK : Rival.MenuRival (LegacyPlayGamemodeMenu.GetGamemodeTexture : vignette Rival)");
            }
            catch (Exception e) { Plugin.Log.LogError("Rival.MenuRival (vignette) : " + e); }

            try
            {
                h.Patch(AccessTools.Method(typeof(LegacyPlayGamemodeMenu), "RefreshSelection"),
                    prefix: new HarmonyMethod(typeof(MenuRival).GetMethod("SelectionPrefix")));
                Plugin.Log.LogInfo("Patch OK : Rival.MenuRival (LegacyPlayGamemodeMenu.RefreshSelection : tuile Rival après Conquête)");
            }
            catch (Exception e) { Plugin.Log.LogError("Rival.MenuRival (tuile) : " + e); }
        }

        static List<LegacyBaseMenu.Operation> Incluses()
        {
            return _fIncluses == null ? null : _fIncluses.GetValue(null) as List<LegacyBaseMenu.Operation>;
        }

        public static void ModePostfix(LegacyBaseMenu.Operation __0, ref Asset_Gamemode __result)
        {
            if (__0 != OpRival) return;
            __result = ModeRival.Present ? ModeRival.Mode : null;
        }

        public static void ImagePostfix(LegacyPlayGamemodeMenu __instance, int __0, ref Texture2D __result)
        {
            try
            {
                if (__instance == null || __instance.SelectionContainer == null) return;
                List<Container.Item> items = __instance.SelectionContainer.items;
                if (items == null || __0 < 0 || __0 >= items.Count || items[__0] == null) return;
                if (items[__0].containerPopulatorOperation != OpRival) return;
                __result = VignetteRival.Obtenir(ModeRival.Mode, __instance.ConquestTexture);
            }
            catch (Exception e) { Plugin.Log.LogWarning("Rival : vignette : " + e.Message); }
        }

        // Avant que le jeu remplisse les tuiles : ajoute (Actif) ou retire (inactif, ou mode absent) la tuile Rival.
        public static void SelectionPrefix(LegacyPlayGamemodeMenu __instance)
        {
            try
            {
                if (__instance == null) return;
                Container cont = __instance.SelectionContainer;
                if (cont == null || cont.items == null) return;
                List<LegacyBaseMenu.Operation> incluses = Incluses();
                if (incluses == null) return;

                int iRival = -1, iConq = -1;
                for (int i = 0; i < cont.items.Count; i++)
                {
                    Container.Item it = cont.items[i];
                    if (it == null) continue;
                    if (it.containerPopulatorOperation == OpRival) iRival = i;
                    else if (it.containerPopulatorOperation == OpConquete && iConq < 0) iConq = i;
                }

                bool afficher = Plugin.Actif.Value && ModeRival.Present;
                if (!afficher)
                {
                    if (iRival >= 0)
                    {
                        Container.Item it = cont.items[iRival];
                        if (it.instance != null) Object.Destroy(it.instance.gameObject);
                        it.instance = null;
                        cont.items.RemoveAt(iRival);
                    }
                    incluses.Remove(OpRival);
                    if (_fSelection != null && (LegacyBaseMenu.Operation)_fSelection.GetValue(null) == OpRival)
                        _fSelection.SetValue(null, LegacyPlayGamemodeMenu.DefaultSelectedOperation);
                    return;
                }

                if (!incluses.Contains(OpRival))
                {
                    // juste après la Conquête : RefreshSelection s'arrête à la première opération non permise
                    int p = incluses.IndexOf(OpConquete);
                    if (p >= 0) incluses.Insert(p + 1, OpRival); else incluses.Add(OpRival);
                }
                if (iConq < 0) return;
                Container.Item conq = cont.items[iConq];

                Container.Item rival;
                if (iRival < 0)
                {
                    // ajoutée en fin de liste : les index des tuiles d'origine (et donc leurs images) ne bougent pas
                    rival = (Container.Item)_mCloner.Invoke(conq, null);
                    rival.containerPopulatorOperation = OpRival;
                    rival.isDefaultInGroup = false;
                    rival.instance = null;
                    cont.items.Add(rival);
                }
                else rival = cont.items[iRival];

                if (rival.instance == null && conq.instance != null)
                {
                    GameObject go = Object.Instantiate(conq.instance.gameObject, conq.instance.transform.parent, false);
                    go.name = "CsrRival";
                    rival.instance = go.GetComponent<Containee>();
                    if (rival.instance != null)
                    {
                        rival.instance.container = cont;
                        NonSelectionnee(rival.instance);
                    }
                }
                if (rival.instance != null && conq.instance != null
                    && rival.instance.transform.parent == conq.instance.transform.parent)
                {
                    int cible = conq.instance.transform.GetSiblingIndex() + 1;
                    if (rival.instance.transform.GetSiblingIndex() != cible) rival.instance.transform.SetSiblingIndex(cible);
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("Rival : tuile du menu : " + e.Message); }
        }

        // La copie part de la tuile Conquête, sélectionnée par défaut : on la met dans l'état « fermé » que
        // Container.ExecActivationAction donne aux autres tuiles du groupe (currentState = Closed, targetState = None,
        // animation StateNameMap[Closed]).
        static void NonSelectionnee(Containee c)
        {
            c.currentState = Containee.State.Closed;
            c.targetState = Containee.State.None;
            InterpolatorTargetable anim = c.GetComponent<InterpolatorTargetable>();
            var noms = _fNomsEtats != null ? _fNomsEtats.GetValue(null) as Dictionary<Containee.State, string> : null;
            string nom;
            if (anim != null && noms != null && noms.TryGetValue(Containee.State.Closed, out nom)) anim.PlayTo(nom);
        }
    }

    // Vignette du mode : l'image de la Conquête (intro.png du dossier conquest, lue sans être modifiée) et son reflet,
    // assombri et rougi, séparés par une diagonale claire : deux châteaux face à face. Composée une seule fois.
    internal static class VignetteRival
    {
        static Texture2D _vignette;
        static bool _essaye;

        internal static Texture2D Obtenir(Asset_Gamemode mode, Texture2D secours)
        {
            if (_vignette != null) return _vignette;
            if (_essaye) return secours;
            _essaye = true;
            try
            {
                string fichier = mode != null ? mode.path + "intro.png" : null;
                if (fichier == null || !File.Exists(fichier))
                {
                    Plugin.Log.LogWarning("Rival : image de la Conquête absente (" + fichier + "), vignette de la Conquête utilisée.");
                    return secours;
                }
                var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!source.LoadImage(File.ReadAllBytes(fichier)))
                {
                    Object.Destroy(source);
                    Plugin.Log.LogWarning("Rival : image de la Conquête illisible, vignette de la Conquête utilisée.");
                    return secours;
                }
                int w = source.width, hh = source.height;
                // écrit dans le tableau de GetPixels32 : le reflet lit des pixels de la même ligne, donc la ligne
                // d'origine est gardée dans un tampon d'une ligne (alloué une fois)
                Color32[] px = source.GetPixels32();
                var ligne = new Color32[w];
                float pente = 0.25f;
                for (int y = 0; y < hh; y++)
                {
                    int debut = y * w;
                    Array.Copy(px, debut, ligne, 0, w);
                    float frontiere = w * 0.5f + (y - hh * 0.5f) * pente;
                    for (int x = 0; x < w; x++)
                    {
                        int i = debut + x;
                        float d = x - frontiere;
                        Color32 c = ligne[x];
                        if (d >= 0f)
                        {
                            Color32 m = ligne[w - 1 - x];
                            c = new Color32(Octet(m.r * 0.75f * 1.08f), Octet(m.g * 0.75f * 0.8f),
                                Octet(m.b * 0.75f * 0.8f), m.a);
                        }
                        if (d > -2f && d < 2f)
                            c = new Color32(Octet(c.r * 0.4f + 153f), Octet(c.g * 0.4f + 145f), Octet(c.b * 0.4f + 130f), c.a);
                        px[i] = c;
                    }
                }
                Object.Destroy(source);
                var tex = new Texture2D(w, hh, TextureFormat.RGBA32, false);
                tex.name = "CsrRivalVignette";
                tex.SetPixels32(px);
                tex.Apply(false, true);
                tex.hideFlags = HideFlags.HideAndDontSave;
                _vignette = tex;
                Plugin.Log.LogInfo("Rival : vignette du mode composée (" + w + "x" + hh + ").");
                return _vignette;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Rival : vignette non composée (" + e.Message + "), vignette de la Conquête utilisée.");
                return secours;
            }
        }

        static byte Octet(float v)
        {
            if (v <= 0f) return 0;
            if (v >= 255f) return 255;
            return (byte)v;
        }
    }
}

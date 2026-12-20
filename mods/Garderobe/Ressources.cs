// Images incorporées à la DLL (Ressources\*.png, dessin original fait par outils\Generer-Icones-Garderobe.py) :
// icône du bouton et du titre, pictogrammes d'état, silhouettes de repli des miniatures, icônes des boutons de la roue
// (sprites et copies grisées, gardés en cache comme les images). Lues une fois à la première
// demande ; une image absente ou illisible donne null (la fenêtre dessine alors sans elle) et une ligne au journal.
using System;
using System.Collections.Generic;
using System.IO;
using CastleStoryRework.AI;
using UnityEngine;

namespace CastleStoryRework.Garderobe
{
    internal static class Ressources
    {
        static readonly Dictionary<string, Texture2D> _images = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Texture2D> _grises = new Dictionary<string, Texture2D>();
        static Texture2D _blanc, _disque;

        /// <summary>Image « nom » (sans extension, ex. « coche_24 »), ou null si elle manque.</summary>
        internal static Texture2D Image(string nom)
        {
            Texture2D t;
            if (_images.TryGetValue(nom, out t))
            {
                if (t != null || ReferenceEquals(t, null)) return t;   // null retenu = absente ; détruite = relue
            }
            t = Lire(nom);
            _images[nom] = t;
            return t;
        }

        static Texture2D Lire(string nom)
        {
            try
            {
                using (Stream s = typeof(Ressources).Assembly.GetManifestResourceStream("CsrGarderobe/" + nom + ".png"))
                {
                    if (s == null) { Plugin.Log.LogWarning("[Garde-robe] image « " + nom + ".png » absente de la DLL."); return null; }
                    var octets = new byte[s.Length];
                    int lu = 0;
                    while (lu < octets.Length)
                    {
                        int n = s.Read(octets, lu, octets.Length - lu);
                        if (n <= 0) break;
                        lu += n;
                    }
                    var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!t.LoadImage(octets)) { UnityEngine.Object.Destroy(t); throw new Exception("PNG illisible"); }
                    t.name = "CsrGarderobe_" + nom;
                    t.filterMode = FilterMode.Bilinear;
                    t.wrapMode = TextureWrapMode.Clamp;
                    t.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    return t;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Garde-robe] image « " + nom + ".png » illisible : " + e.Message);
                return null;
            }
        }

        /// <summary>Sprite de l'image « nom » (centré, 100 px par unité), créé une fois ; null si l'image manque.</summary>
        internal static Sprite SpriteDe(string nom)
        {
            Sprite s;
            if (_sprites.TryGetValue(nom, out s) && s != null) return s;
            Texture2D t = Image(nom);
            if (t == null) return null;
            s = Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
            s.name = "CsrGarderobe_" + nom;
            _sprites[nom] = s;
            return s;
        }

        /// <summary>Copie grisée (niveaux de gris, assombrie, transparence gardée) de l'image « nom », faite une fois ;
        /// null si l'image manque ou n'est pas lisible.</summary>
        internal static Texture2D Grise(string nom)
        {
            Texture2D g;
            if (_grises.TryGetValue(nom, out g))
            {
                if (g != null || ReferenceEquals(g, null)) return g;
            }
            g = null;
            Texture2D t = Image(nom);
            if (t != null)
            {
                try
                {
                    Color32[] px = t.GetPixels32();
                    for (int i = 0; i < px.Length; i++)
                    {
                        Color32 c = px[i];
                        byte v = (byte)((c.r * 77 + c.g * 150 + c.b * 29) >> 8);
                        v = (byte)(48 + v * 3 / 5);
                        px[i] = new Color32(v, v, v, c.a);
                    }
                    g = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
                    g.SetPixels32(px);
                    g.Apply(false, false);
                    g.name = t.name + "_gris";
                    g.filterMode = FilterMode.Bilinear;
                    g.wrapMode = TextureWrapMode.Clamp;
                    g.hideFlags = HideFlags.DontUnloadUnusedAsset;
                }
                catch (Exception e)
                {
                    g = null;
                    Plugin.Log.LogWarning("[Garde-robe] copie grisée de « " + nom + ".png » impossible : " + e.Message);
                }
            }
            _grises[nom] = g;
            return g;
        }

        /// <summary>Icône du bouton en partie : « CsrGarderobe » du registre de l'IA, lue en Lua par CsrIcon.</summary>
        internal static void EnregistrerIcone()
        {
            Icones.Enregistrer("CsrGarderobe", () =>
            {
                Texture2D t = Image("garderobe_64");
                if (t == null) return null;
                Sprite s = Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
                s.name = "CsrGarderobe";
                return s;
            });
        }

        /// <summary>Texture blanche 1×1 pour les fonds teintés par GUI.color.</summary>
        internal static Texture2D Blanc
        {
            get
            {
                if (_blanc != null) return _blanc;
                _blanc = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "CsrGarderobeBlanc", hideFlags = HideFlags.DontUnloadUnusedAsset };
                _blanc.SetPixel(0, 0, Color.white);
                _blanc.Apply();
                return _blanc;
            }
        }

        /// <summary>Disque blanc lissé de 64 px (pastilles de teinte, teintées par GUI.color).</summary>
        internal static Texture2D Disque
        {
            get
            {
                if (_disque != null) return _disque;
                const int n = 64;
                var px = new Color32[n * n];
                float r = n / 2f - 1f;
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = x + 0.5f - n / 2f, dy = y + 0.5f - n / 2f;
                        float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                _disque = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "CsrGarderobeDisque", hideFlags = HideFlags.DontUnloadUnusedAsset };
                _disque.wrapMode = TextureWrapMode.Clamp;
                _disque.SetPixels32(px);
                _disque.Apply();
                return _disque;
            }
        }
    }
}

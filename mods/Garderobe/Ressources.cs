// Images incorporées à la DLL (Ressources\*.png, dessin original fait par outils\Generer-Icones-Garderobe.py) :
// icône du bouton et du titre, pictogrammes d'état, silhouettes de repli des miniatures, icônes des boutons de la roue
// (sprites et copies grisées, gardés en cache comme les images). Lues une fois à la première
// demande ; une image absente ou illisible donne null (la fenêtre dessine alors sans elle) et une ligne au journal.
// Netteté (20/12/2026) : la fenêtre dessine chaque image à sa taille exacte en pixels. Icone prend la variante de cette
// taille si elle existe, sinon réduit une fois la plus petite variante plus grande (moyenne par surface, alpha
// prémultiplié) ; Reduite fait de même pour les silhouettes de 128 px ; DisqueDe dessine la pastille à la taille voulue.
// Copies gardées en cache par taille (faites une fois, jamais par image) ; aucune mipmap.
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
        static Texture2D _blanc;
        static readonly Dictionary<string, Dictionary<int, Texture2D>> _tailles = new Dictionary<string, Dictionary<int, Texture2D>>();
        static readonly Dictionary<int, Texture2D> _disques = new Dictionary<int, Texture2D>();
        static readonly int[] Variantes = { 16, 24, 32, 64, 128 };

        /// <summary>Icône « prefixe » (ex. « points ») de n × n pixels : variante native, sinon réduction d'une plus grande
        /// (la plus petite qui dépasse n), sinon la plus grande variante. Null si aucune variante n'existe.</summary>
        internal static Texture2D Icone(string prefixe, int n)
        {
            Dictionary<int, Texture2D> parTaille;
            if (!_tailles.TryGetValue(prefixe, out parTaille)) { parTaille = new Dictionary<int, Texture2D>(); _tailles[prefixe] = parTaille; }
            Texture2D t;
            if (parTaille.TryGetValue(n, out t) && (t != null || ReferenceEquals(t, null))) return t;
            t = null;
            Texture2D source = null, plusGrande = null;
            for (int i = 0; i < Variantes.Length; i++)
            {
                string nom = prefixe + "_" + Variantes[i];
                if (!Existe(nom)) continue;
                Texture2D v = Image(nom);
                if (v == null) continue;
                plusGrande = v;
                if (Variantes[i] == n) { t = v; break; }
                if (Variantes[i] > n && source == null) source = v;
            }
            if (t == null && source != null) t = Reduire(source, n);
            if (t == null) t = plusGrande;
            parTaille[n] = t;
            return t;
        }

        /// <summary>Image « nom » réduite à n × n pixels (faite une fois par taille) ; l'image elle-même si elle est plus
        /// petite ou de cette taille.</summary>
        internal static Texture2D Reduite(string nom, int n)
        {
            Dictionary<int, Texture2D> parTaille;
            if (!_tailles.TryGetValue(nom, out parTaille)) { parTaille = new Dictionary<int, Texture2D>(); _tailles[nom] = parTaille; }
            Texture2D t;
            if (parTaille.TryGetValue(n, out t) && (t != null || ReferenceEquals(t, null))) return t;
            Texture2D source = Image(nom);
            t = source == null || source.width <= n ? source : Reduire(source, n);
            parTaille[n] = t;
            return t;
        }

        /// <summary>Changement d'échelle (résolution) : icônes réduites, silhouettes et disques faits pour l'ancienne taille
        /// détruits (les images natives, partagées avec Image, sont gardées). Rien n'en garde de référence : la fenêtre
        /// les redemande à chaque dessin.</summary>
        internal static void ViderTailles()
        {
            var natives = new HashSet<Texture2D>(_images.Values);
            foreach (var parTaille in _tailles.Values)
                foreach (var t in parTaille.Values)
                    if (t != null && !natives.Contains(t)) UnityEngine.Object.Destroy(t);
            _tailles.Clear();
            foreach (var d in _disques.Values) if (d != null) UnityEngine.Object.Destroy(d);
            _disques.Clear();
        }

        static bool Existe(string nom)
        {
            try { return typeof(Ressources).Assembly.GetManifestResourceInfo("CsrGarderobe/" + nom + ".png") != null; }
            catch { return false; }
        }

        static Texture2D Reduire(Texture2D source, int n)
        {
            try
            {
                if (source.width != source.height) return source;
                Color32[] px = ReduireTableau(source.GetPixels32(), source.width, n);
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                t.SetPixels32(px);
                t.Apply(false, false);
                t.name = source.name + "_" + n;
                t.filterMode = FilterMode.Bilinear;
                t.wrapMode = TextureWrapMode.Clamp;
                t.hideFlags = HideFlags.DontUnloadUnusedAsset;
                return t;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Garde-robe] réduction de « " + source.name + " » à " + n + " px impossible : " + e.Message);
                return source;
            }
        }

        /// <summary>Réduit une image carrée de s × s à n × n (n ≤ s) : moyenne par surface couverte, alpha prémultiplié
        /// (pas de halo sombre au bord des formes).</summary>
        internal static Color32[] ReduireTableau(Color32[] src, int s, int n)
        {
            var dst = new Color32[n * n];
            if (n >= s) { Array.Copy(src, dst, Math.Min(src.Length, dst.Length)); return dst; }
            float pas = (float)s / n;
            for (int y = 0; y < n; y++)
            {
                float y0 = y * pas, y1 = y0 + pas;
                for (int x = 0; x < n; x++)
                {
                    float x0 = x * pas, x1 = x0 + pas;
                    float r = 0f, g = 0f, b = 0f, a = 0f, poids = 0f;
                    for (int sy = (int)y0; sy < s && sy < y1; sy++)
                    {
                        float wy = Mathf.Min(sy + 1, y1) - Mathf.Max(sy, y0);
                        if (wy <= 0f) continue;
                        int ligne = sy * s;
                        for (int sx = (int)x0; sx < s && sx < x1; sx++)
                        {
                            float wx = Mathf.Min(sx + 1, x1) - Mathf.Max(sx, x0);
                            if (wx <= 0f) continue;
                            float w = wx * wy;
                            Color32 c = src[ligne + sx];
                            float pa = c.a * w;
                            r += c.r * pa; g += c.g * pa; b += c.b * pa; a += pa;
                            poids += w;
                        }
                    }
                    if (a <= 0f || poids <= 0f) { dst[y * n + x] = new Color32(0, 0, 0, 0); continue; }
                    dst[y * n + x] = new Color32((byte)Mathf.Clamp(r / a, 0f, 255f), (byte)Mathf.Clamp(g / a, 0f, 255f),
                                                 (byte)Mathf.Clamp(b / a, 0f, 255f), (byte)Mathf.Clamp(a / poids, 0f, 255f));
                }
            }
            return dst;
        }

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

        static readonly Dictionary<string, Sprite> _silhouettes = new Dictionary<string, Sprite>();

        /// <summary>Sprite noir de l'image « nom » (couleurs mises au noir, transparence gardée), fait une fois : icône
        /// du bouton copié du menu titre, à la place du rouage d'Options ; null si l'image manque ou n'est pas lisible.</summary>
        internal static Sprite Silhouette(string nom)
        {
            Sprite s;
            if (_silhouettes.TryGetValue(nom, out s) && s != null) return s;
            Texture2D t = Image(nom);
            if (t == null) return null;
            try
            {
                Color32[] px = t.GetPixels32();
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, px[i].a);
                var n = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
                n.SetPixels32(px);
                n.Apply(false, false);
                n.name = t.name + "_noir";
                n.filterMode = FilterMode.Bilinear;
                n.wrapMode = TextureWrapMode.Clamp;
                n.hideFlags = HideFlags.DontUnloadUnusedAsset;
                s = Sprite.Create(n, new Rect(0f, 0f, n.width, n.height), new Vector2(0.5f, 0.5f), 100f);
                s.name = "CsrGarderobe_" + nom + "_noir";
                _silhouettes[nom] = s;
                return s;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Garde-robe] silhouette de « " + nom + ".png » impossible : " + e.Message);
                return null;
            }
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

        /// <summary>Disque blanc lissé de n × n pixels, dessiné à cette taille (pastille nette, sans réduction).</summary>
        internal static Texture2D DisqueDe(int n)
        {
            if (n < 2) n = 2;
            Texture2D t;
            if (_disques.TryGetValue(n, out t) && t != null) return t;
            t = DessinerDisque(n);
            _disques[n] = t;
            return t;
        }

        static Texture2D DessinerDisque(int n)
        {
            {
                var px = new Color32[n * n];
                float r = n / 2f - 1f;
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = x + 0.5f - n / 2f, dy = y + 0.5f - n / 2f;
                        float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                var d = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "CsrGarderobeDisque" + n, hideFlags = HideFlags.DontUnloadUnusedAsset };
                d.wrapMode = TextureWrapMode.Clamp;
                d.filterMode = FilterMode.Bilinear;
                d.SetPixels32(px);
                d.Apply(false, false);
                return d;
            }
        }
    }
}

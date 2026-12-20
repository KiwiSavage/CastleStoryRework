// Catalogue de la garde-robe : paliers, chapeaux, teintes, sacs, prénoms, et chargement paresseux de leurs modèles.
//  - Chapeaux : modèles de l'événement Halloween 2016 livrés avec le jeu (Info/Lua/Mods/halloween2016, script désactivé
//    clientside.lua.off). Même maillage, mêmes textures, même matériau Shader Forge et même matrice de prise que ce script,
//    chargés à la première utilisation (ObjImporter du jeu), une fois. Un modèle introuvable retire le chapeau du
//    catalogue (une ligne au journal).
//  - Teintes : copie teintée de la texture diffuse, une par couple chapeau / teinte, faite à la première demande.
//  - Sacs et écharpe : accessoires du jeu (Accessories.Backpack, Pouch, Sachel, Bag, Scarf) dont on recopie seulement
//    les maillages et matériaux (aucun composant Tool ni NetworkIdentity).
//  - Prénoms : Info/Name.csv du jeu (lignes « Intégré »), lus une fois.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Brix.External.Factories;
using CastleStoryRework.Commun;
using UnityEngine;

namespace CastleStoryRework.Garderobe
{
    internal sealed class ModeleVisuel
    {
        public Mesh Maillage;
        public Material Materiau;
        public Matrix4x4 Locale;     // place du maillage sous la prise (GripSocket) du Bricktron
        public ModeleVisuel[] Enfants;
    }

    internal static class Catalogue
    {
        internal const int NombrePaliers = 6;

        // ------------------------------------------------------------------ chapeaux
        internal sealed class Chapeau
        {
            public string Fr, En, Dossier, Obj, Prefixe, Shader;
            public int Palier;
            public Vector3 Position, Euler, Echelle = Vector3.one, RotationObj;
            public bool Replie;                    // tête repliée dans le jeu d'origine (Alien, Œil, Citrouille) : porté en casque, tête cachée
            public string Speculaire;              // nom de fichier de _Specular s'il diffère de <Prefixe>_Specular.jpg
            public bool Emission, Reflet;
            public Color Falloff, CouleurEmission;
            public float Gloss = 1f, Portee = -1f, PorteeDistance = -1f;
            // chargé
            public bool Charge, Absent;
            public Mesh Maillage;
            public Texture2D Diffuse, Normales, Spec, Emis;
            public Matrix4x4 Locale;
        }

        // index 0 = sans chapeau
        internal static readonly Chapeau[] Chapeaux =
        {
            null,
            new Chapeau { Fr = "Chapeau de cowboy", En = "Cowboy hat", Dossier = "Cowboy", Obj = "Cowboy.obj", Prefixe = "Cowboy", Palier = 3,
                Shader = "FalloffBumpDiffuseSpecularReflective", Position = new Vector3(0f, -0.229089f, -0.006397f), Euler = new Vector3(353.6631f, 0f, 0f),
                Falloff = new Color(0.537f, 0.368f, 0.184f), Gloss = 1f, Reflet = true },
            new Chapeau { Fr = "Chapeau de pirate", En = "Pirate hat", Dossier = "Pirate", Obj = "Pirate.obj", Prefixe = "Pirate", Palier = 3,
                Shader = "FalloffBumpDiffuse", Position = new Vector3(0f, -0.090214f, -0.041757f), Falloff = new Color(0f, 0f, 0f) },
            new Chapeau { Fr = "Chapeau de sorcière", En = "Witch hat", Dossier = "WitchHat", Obj = "WitchHat.obj", Prefixe = "WitchHat", Palier = 3,
                Shader = "FalloffBumpDiffuseSpecularReflective", Position = new Vector3(0f, -0.147958f, 0f), Euler = new Vector3(347.7499f, 0f, 0f),
                Speculaire = "WitchHat_Gloss.jpg", Falloff = new Color(0f, 0.004f, 0.322f), Gloss = 1f, Reflet = true },
            new Chapeau { Fr = "Perruque de clown", En = "Clown wig", Dossier = "Clown", Obj = "Clown.obj", Prefixe = "Clown", Palier = 3,
                Shader = "FalloffBumpDiffuseSpecular", Position = new Vector3(-0.00011f, -0.023184f, -0.099536f),
                Falloff = new Color(1f, 0.228f, 0f), Gloss = 1f },
            new Chapeau { Fr = "Coiffe de vampire", En = "Vampire hair", Dossier = "Vampire", Obj = "Vampire.obj", Prefixe = "Vampire", Palier = 4,
                Shader = "FalloffBumpDiffuseSpecular", Position = new Vector3(0f, 0.133287f, 0.006121f),
                Falloff = new Color(0.537f, 0.267f, 0.184f), Gloss = 0.618f },
            new Chapeau { Fr = "Tête de Frankenstein", En = "Frankenstein head", Dossier = "Frankenstein", Obj = "Frankenstein.obj", Prefixe = "Frankenstein", Palier = 4,
                Shader = "FalloffBumpDiffuseSpecular", Position = new Vector3(0f, -0.102833f, 0f),
                Falloff = new Color(0.537f, 0.369f, 0.184f), Gloss = 1f },
            new Chapeau { Fr = "Tête de loup-garou", En = "Werewolf head", Dossier = "Werewolf", Obj = "Wolf.obj", Prefixe = "Wolf", Palier = 4,
                Shader = "FalloffBumpDiffuseSpecular", Position = new Vector3(0f, 0.22815f, -0.13865f),
                Falloff = new Color(0.224f, 0.522f, 0.537f), Gloss = 0.457f },
            new Chapeau { Fr = "Citrouille", En = "Pumpkin", Dossier = "JackO", Obj = "JackO.obj", Prefixe = "JackO", Palier = 5,
                Shader = "FalloffBumpDiffuseEmissive", Position = new Vector3(0f, -0.1f, 0f), Echelle = new Vector3(0.1f, 0.1f, 0.1f), Replie = true,
                Emission = true, CouleurEmission = new Color(0f, 1f, 0.007f), Falloff = new Color(0f, 0f, 0f), Gloss = 0.229f, Portee = 0.75f, PorteeDistance = 0.424f },
            new Chapeau { Fr = "Œil géant", En = "Giant eye", Dossier = "Eye", Obj = "Eye.obj", Prefixe = "Eye", Palier = 5,
                Shader = "FalloffBumpDiffuseSpecularReflective", Position = new Vector3(0f, -0.1f, 0f), Echelle = new Vector3(0.13f, 0.13f, 0.13f), Replie = true,
                Speculaire = "Eye_Diffuse.jpg", Falloff = new Color(0.478f, 0.235f, 0.302f), Gloss = 1f, Reflet = true },
            new Chapeau { Fr = "Tête d'extraterrestre", En = "Alien head", Dossier = "AlienHead", Obj = "AlienHead.obj", Prefixe = "AlienHead", Palier = 5,
                Shader = "FalloffBumpDiffuseEmissive", Position = new Vector3(0f, -0.1f, 0f), Echelle = new Vector3(0.1f, 0.1f, 0.1f), Replie = true,
                RotationObj = new Vector3(-90f, 0f, 0f), Emission = true, CouleurEmission = new Color(0.247f, 1f, 0.408f),
                Gloss = 0.419f, Portee = 0.984f, PorteeDistance = 0.305f },
        };

        // ------------------------------------------------------------------ teintes (index 0 = couleur d'origine)
        internal static readonly string[] TeintesFr = { "Couleur d'origine", "Rouge", "Orange", "Jaune", "Vert", "Cyan", "Bleu", "Rose", "Gris", "Blanc", "Noir", "Brun", "Violet" };
        internal static readonly string[] TeintesEn = { "Original color", "Red", "Orange", "Yellow", "Green", "Cyan", "Blue", "Pink", "Grey", "White", "Black", "Brown", "Purple" };
        static readonly Color[] Teintes =
        {
            Color.white,
            new Color(0.855f, 0f, 0.216f), new Color(1f, 0.55f, 0.1f), new Color(1f, 0.85f, 0.2f), new Color(0.1f, 0.75f, 0.2f),
            new Color(0.1f, 0.8f, 0.85f), new Color(0f, 0.45f, 1f), new Color(1f, 0.45f, 0.7f), new Color(0.55f, 0.55f, 0.55f),
            new Color(1f, 1f, 1f), new Color(0.12f, 0.12f, 0.14f), new Color(0.45f, 0.28f, 0.12f), new Color(0.55f, 0.2f, 0.8f),
        };
        internal const int PalierTeintes = 1, PalierPrenoms = 1;
        internal static int NombreTeintes { get { return Teintes.Length; } }

        // ------------------------------------------------------------------ sacs et écharpe (index 0 = rien)
        internal sealed class Accessoire
        {
            public string Fr, En, Cle;
            public int Palier;
            public bool Charge, Absent;
            public Slot Emplacement;
            public ModeleVisuel Modele;
        }

        internal static readonly Accessoire[] Accessoires =
        {
            null,
            new Accessoire { Fr = "Sac à dos", En = "Backpack", Cle = "Backpack", Palier = 2 },
            new Accessoire { Fr = "Bourse", En = "Pouch", Cle = "Pouch", Palier = 2 },
            new Accessoire { Fr = "Besace", En = "Satchel", Cle = "Sachel", Palier = 2 },
            new Accessoire { Fr = "Sac", En = "Bag", Cle = "Bag", Palier = 2 },
            new Accessoire { Fr = "Écharpe", En = "Scarf", Cle = "Scarf", Palier = 6 },
        };

        internal static string ContenuPalierFr(int i)
        {
            switch (i)
            {
                case 0: return "prénoms et teintes de chapeau";
                case 1: return "sac à dos, bourse, besace, sac";
                case 2: return "chapeaux de cowboy, de pirate, de sorcière, perruque de clown";
                case 3: return "vampire, Frankenstein, loup-garou";
                case 4: return "citrouille, œil géant, tête d'extraterrestre";
                default: return "écharpe";
            }
        }

        // premier objet d'un palier, pour « Nouvel objet abordable : … »
        internal static string PremierObjet(int palier, bool fr)
        {
            if (palier == PalierPrenoms) return fr ? "Prénoms et teintes" : "Names and tints";
            for (int i = 1; i < Accessoires.Length; i++) if (Accessoires[i].Palier == palier) return fr ? Accessoires[i].Fr : Accessoires[i].En;
            for (int i = 1; i < Chapeaux.Length; i++) if (Chapeaux[i].Palier == palier) return fr ? Chapeaux[i].Fr : Chapeaux[i].En;
            return (fr ? "Palier " : "Tier ") + palier;
        }

        internal static string NomChapeau(int i) { return i <= 0 || i >= Chapeaux.Length ? Langue.T("Sans chapeau", "No hat") : Langue.T(Chapeaux[i].Fr, Chapeaux[i].En); }
        internal static string NomTeinte(int i) { return i <= 0 || i >= TeintesFr.Length ? Langue.T(TeintesFr[0], TeintesEn[0]) : Langue.T(TeintesFr[i], TeintesEn[i]); }
        internal static string NomAccessoire(int i) { return i <= 0 || i >= Accessoires.Length ? Langue.T("Sans sac", "No bag") : Langue.T(Accessoires[i].Fr, Accessoires[i].En); }

        static string DossierJeu
        {
            get { return Path.GetDirectoryName(Application.dataPath); }
        }

        // ------------------------------------------------------------------ chargement d'un chapeau
        internal static Chapeau ChapeauPret(int i)
        {
            if (i <= 0 || i >= Chapeaux.Length) return null;
            Chapeau c = Chapeaux[i];
            if (c.Absent) return null;
            if (c.Charge) return c;
            c.Charge = true;
            try
            {
                string dossier = Path.Combine(Path.Combine(Path.Combine(Path.Combine(DossierJeu, "Info"), "Lua"), Path.Combine("Mods", "halloween2016")), c.Dossier);
                string obj = Path.Combine(dossier, c.Obj);
                if (!File.Exists(obj)) throw new FileNotFoundException("modèle introuvable", obj);
                Mesh m = Brix.Utils.ObjImporter.ImportFile(obj);
                if (m == null) throw new Exception("maillage illisible : " + obj);
                if (c.RotationObj != Vector3.zero)
                {
                    Quaternion q = Quaternion.Euler(c.RotationObj);
                    Vector3[] v = m.vertices; for (int k = 0; k < v.Length; k++) v[k] = q * v[k];
                    Vector3[] n = m.normals; for (int k = 0; k < n.Length; k++) n[k] = q * n[k];
                    m.vertices = v; m.normals = n;
                    m.RecalculateBounds();
                }
                try { Brix.Lua.LuaMesh.RecalculateTangents(m); } catch { }
                m.name = "CsrGarderobe" + c.Prefixe;
                c.Maillage = m;
                c.Diffuse = Texture(Path.Combine(dossier, c.Prefixe + "_Diffuse.jpg"), false);
                c.Normales = Texture(Path.Combine(dossier, c.Prefixe + "_Normals.jpg"), true);
                string spec = Path.Combine(dossier, c.Speculaire ?? (c.Prefixe + "_Specular.jpg"));
                if (File.Exists(spec)) c.Spec = Texture(spec, false);
                if (c.Emission) c.Emis = Texture(Path.Combine(dossier, c.Prefixe + "_Emission.jpg"), false);

                // matrice de Grip.AlignToSocket : socketMatrix * gripMatrix⁻¹ ; socketMatrix (et le repli de la tête) sont
                // appliqués par Apparence, prise par prise
                Matrix4x4 prise = Matrix4x4.TRS(c.Position, Quaternion.Euler(c.Euler), c.Echelle);
                c.Locale = prise.inverse * DecalageCasque();
                Plugin.Log.LogInfo("[Garde-robe] chapeau chargé : " + c.Fr + " (" + m.vertexCount + " sommets).");
                return c;
            }
            catch (Exception e)
            {
                c.Absent = true;
                Plugin.Log.LogWarning("[Garde-robe] chapeau « " + c.Fr + " » retiré du catalogue : " + e.Message);
                return null;
            }
        }

        // les chapeaux d'Halloween sont des copies du casque (fy_Helmet) dont le maillage est remplacé : si le maillage du
        // casque est sur un enfant décalé, ce décalage s'applique aussi
        static bool _casqueLu;
        static Matrix4x4 _decalageCasque = Matrix4x4.identity;
        static Material _materiauCasque;
        static Matrix4x4 DecalageCasque()
        {
            if (_casqueLu) return _decalageCasque;
            _casqueLu = true;
            try
            {
                GameObject casque = Factory.Peek(Accessories.Helmet);
                MeshFilter mf = casque == null ? null : casque.GetComponentInChildren<MeshFilter>(true);
                if (mf != null)
                {
                    _decalageCasque = casque.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    MeshRenderer r = mf.GetComponent<MeshRenderer>();
                    if (r != null) _materiauCasque = r.sharedMaterial;
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] casque du jeu illisible (chapeaux placés sans son décalage) : " + e.Message); }
            return _decalageCasque;
        }

        static Texture2D Texture(string chemin, bool normales)
        {
            if (!File.Exists(chemin)) throw new FileNotFoundException("texture introuvable", chemin);
            byte[] octets = File.ReadAllBytes(chemin);
            if (!normales)
            {
                var t = new Texture2D(2, 2);
                t.LoadImage(octets);
                t.name = "CsrGarderobe_" + Path.GetFileNameWithoutExtension(chemin);
                return t;
            }
            // comme Texture.New(…, true) du jeu : texture linéaire, rouge recopié dans l'alpha (normales compressées DXT5nm)
            var brute = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            brute.LoadImage(octets);
            Color32[] px = brute.GetPixels32();
            for (int i = 0; i < px.Length; i++) px[i].a = px[i].r;
            var n = new Texture2D(brute.width, brute.height, TextureFormat.RGBA32, true, true);
            n.SetPixels32(px);
            n.Apply();
            UnityEngine.Object.Destroy(brute);
            n.name = "CsrGarderobe_" + Path.GetFileNameWithoutExtension(chemin);
            return n;
        }

        // ------------------------------------------------------------------ matériaux (un par couple chapeau / teinte)
        static readonly Dictionary<int, Material> _materiaux = new Dictionary<int, Material>();

        internal static Material MateriauChapeau(int i, int teinte)
        {
            Chapeau c = ChapeauPret(i);
            if (c == null) return null;
            if (teinte < 0 || teinte >= Teintes.Length) teinte = 0;
            int cle = i * 100 + teinte;
            Material m;
            if (_materiaux.TryGetValue(cle, out m) && m != null) return m;
            Shader s = Shader.Find("Shader Forge/" + c.Shader);
            if (s != null) m = new Material(s);
            else if (_materiauCasque != null) m = new Material(_materiauCasque);
            else m = new Material(Shader.Find("Diffuse"));
            m.name = "CsrGarderobe" + c.Prefixe + teinte;
            Texture2D diffuse = teinte == 0 ? c.Diffuse : Teinter(c.Diffuse, Teintes[teinte]);
            Fixer(m, "_Diffuse", diffuse);
            Fixer(m, "_MainTex", diffuse);
            Fixer(m, "_Normals", c.Normales);
            if (c.Spec != null) Fixer(m, "_Specular", c.Spec);
            if (c.Emis != null) { Fixer(m, "_Emission", c.Emis); Fixer(m, "_Distance", c.Emis); }
            if (m.HasProperty("_EmissionColor") && c.Emission) m.SetColor("_EmissionColor", c.CouleurEmission);
            if (m.HasProperty("_FalloffColor")) m.SetColor("_FalloffColor", c.Falloff);
            if (m.HasProperty("_Gloss")) m.SetFloat("_Gloss", c.Gloss);
            if (c.Portee >= 0f && m.HasProperty("_Range")) m.SetFloat("_Range", c.Portee);
            if (c.PorteeDistance >= 0f && m.HasProperty("_DistanceRange")) m.SetFloat("_DistanceRange", c.PorteeDistance);
            _materiaux[cle] = m;
            if (s == null) Plugin.Log.LogWarning("[Garde-robe] shader « Shader Forge/" + c.Shader + " » introuvable : matériau de secours pour " + c.Fr + ".");
            return m;
        }

        static void Fixer(Material m, string nom, Texture t)
        {
            if (t != null && m.HasProperty(nom)) m.SetTexture(nom, t);
        }

        // luminance de la texture d'origine × couleur : la teinte se lit même sur un chapeau très coloré
        static Texture2D Teinter(Texture2D source, Color teinte)
        {
            Color32[] px = source.GetPixels32();
            float r = teinte.r * 1.6f, g = teinte.g * 1.6f, b = teinte.b * 1.6f;
            for (int i = 0; i < px.Length; i++)
            {
                Color32 p = px[i];
                float l = (0.3f * p.r + 0.59f * p.g + 0.11f * p.b) / 255f;
                px[i] = new Color32((byte)Mathf.Clamp(l * r * 255f, 0f, 255f), (byte)Mathf.Clamp(l * g * 255f, 0f, 255f),
                                    (byte)Mathf.Clamp(l * b * 255f, 0f, 255f), p.a);
            }
            var t = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true);
            t.SetPixels32(px);
            t.Apply();
            t.name = source.name + "_teinte";
            return t;
        }

        // ------------------------------------------------------------------ accessoires du jeu
        internal static Accessoire AccessoirePret(int i)
        {
            if (i <= 0 || i >= Accessoires.Length) return null;
            Accessoire a = Accessoires[i];
            if (a.Absent) return null;
            if (a.Charge) return a;
            a.Charge = true;
            try
            {
                var f = typeof(Accessories).GetField(a.Cle);
                if (f == null) throw new Exception("Accessories." + a.Cle + " introuvable");
                GameObject prefab = Factory.Peek((Factory.AssetKey)f.GetValue(null));
                if (prefab == null) throw new Exception("modèle Accessories." + a.Cle + " absent");
                Grip g = prefab.GetComponent<Grip>();
                a.Emplacement = g != null ? g.PropSlot : Slot.Back;
                Matrix4x4 prise = g != null ? g.gripMatrix : Matrix4x4.identity;
                a.Modele = Recopier(prefab.transform, prefab.transform, prise.inverse);
                if (a.Modele == null) throw new Exception("aucun maillage dans Accessories." + a.Cle);
                Plugin.Log.LogInfo("[Garde-robe] accessoire chargé : " + a.Fr + " (emplacement " + a.Emplacement + ").");
                return a;
            }
            catch (Exception e)
            {
                a.Absent = true;
                Plugin.Log.LogWarning("[Garde-robe] accessoire « " + a.Fr + " » retiré du catalogue : " + e.Message);
                return null;
            }
        }

        // arbre des maillages d'un objet du jeu, chaque nœud placé par rapport à la racine (puis × base)
        static ModeleVisuel Recopier(Transform racine, Transform t, Matrix4x4 baseRacine)
        {
            var enfants = new List<ModeleVisuel>();
            Mesh mesh = null; Material mat = null;
            MeshFilter mf = t.GetComponent<MeshFilter>();
            MeshRenderer mr = t.GetComponent<MeshRenderer>();
            if (mf != null && mr != null && mf.sharedMesh != null) { mesh = mf.sharedMesh; mat = mr.sharedMaterial; }
            else
            {
                SkinnedMeshRenderer smr = t.GetComponent<SkinnedMeshRenderer>();
                if (smr != null && smr.sharedMesh != null) { mesh = smr.sharedMesh; mat = smr.sharedMaterial; }
            }
            for (int i = 0; i < t.childCount; i++)
            {
                ModeleVisuel e = Recopier(racine, t.GetChild(i), baseRacine);
                if (e != null) enfants.Add(e);
            }
            if (mesh == null && enfants.Count == 0) return null;
            var m = new ModeleVisuel
            {
                Maillage = mesh, Materiau = mat,
                Locale = baseRacine * racine.worldToLocalMatrix * t.localToWorldMatrix,
                Enfants = enfants.ToArray(),
            };
            return m;
        }

        // ------------------------------------------------------------------ prénoms
        static List<string> _prenoms;

        internal static List<string> Prenoms
        {
            get
            {
                if (_prenoms != null) return _prenoms;
                _prenoms = new List<string>();
                try
                {
                    string chemin = Path.Combine(Path.Combine(DossierJeu, "Info"), "Name.csv");
                    string[] lignes = File.ReadAllLines(chemin, Encoding.UTF8);
                    for (int i = 1; i < lignes.Length; i++)
                    {
                        string[] c = lignes[i].Split(',');
                        if (c.Length < 2) continue;
                        string nom = c[0].Trim();
                        if (nom.Length == 0 || nom.Length > 20) continue;
                        if (!c[1].Trim().StartsWith("Int", StringComparison.OrdinalIgnoreCase)) continue;   // « Intégré »
                        if (!_prenoms.Contains(nom)) _prenoms.Add(nom);
                    }
                    Plugin.Log.LogInfo("[Garde-robe] " + _prenoms.Count + " prénoms lus dans Info/Name.csv.");
                }
                catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] prénoms illisibles (Info/Name.csv) : " + e.Message); }
                if (_prenoms.Count == 0) _prenoms.Add("Bob");
                return _prenoms;
            }
        }
    }
}

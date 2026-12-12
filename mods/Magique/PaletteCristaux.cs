// Cristaux visibles sur les palettes (v0.30.4).
// Une palette montre son contenu par des « éléments d'affichage » prévus par le studio (RecepteurDisplay), et aucun
// n'existe pour le cristal bleu : la palette paraissait vide. Ici, chaque palette reçoit un petit composant qui, toutes
// les secondes, lit son contenu (cristal bleu, cristal purifié) et pose sur le plateau autant de cristaux que d'unités
// stockées (jusqu'à 16), avec le modèle et la matière du cristal brut du jeu (plus clair pour le purifié).
using System;
using System.Collections.Generic;
using Brix.External.Factories;
using Brix.Game.Semantique;
using UnityEngine;
using CastleStoryRework.AI;

namespace CastleStoryRework.Magique
{
    public class PaletteCristaux : MonoBehaviour
    {
        static float _nextScan;
        static bool _storeLogged, _crateLogged, _scanLogged, _errLogged, _descLogged;
        static Mesh _mesh;
        static Material _blue, _pure;
        static Quaternion _rot = Quaternion.identity;
        static Vector3 _scale = Vector3.one;

        internal static void Tick()
        {
            if (Time.realtimeSinceStartup < _nextScan) return;
            _nextScan = Time.realtimeSinceStartup + 3f;
            try
            {
                int found = 0, added = 0, noRec = 0;
                foreach (Brix.Game.Storage.RecepteurDisplay d in FindObjectsOfType<Brix.Game.Storage.RecepteurDisplay>())
                {
                    if (d == null || Fabrique.AParentAvecComposant(d, Fabrique.TypeEntrePlugins("CastleStoryRework.Logistique.BrouetteObjet"))) continue;
                    found++;
                    // v0.38.13 : le contenant peut être sur le parent de l'affichage
                    GameObject host = d.GetComponent<Recepteur>() != null ? d.gameObject : (d.GetComponentInParent<Recepteur>() != null ? d.GetComponentInParent<Recepteur>().gameObject : null);
                    if (host == null) { noRec++; continue; }
                    if (host.GetComponent<PaletteCristaux>() == null) { host.AddComponent<PaletteCristaux>(); added++; }
                }
                if (!_scanLogged && found > 0) { _scanLogged = true; Plugin.Log.LogInfo("[Palettes] cristaux : " + found + " affichage(s) de contenant, " + added + " équipé(s), " + noRec + " sans contenant."); }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Palettes] cristaux : " + e.Message); _nextScan = Time.realtimeSinceStartup + 60f; }
        }

        static bool Assets()
        {
            if (_mesh != null && _blue != null) return true;
            var k = new Factory.AssetKey("RawResources", "RawBlueCrystal");
            if (!Factory.Exist(k)) return false;
            GameObject p = Factory.Peek(k);
            MeshFilter mf = p.GetComponentInChildren<MeshFilter>(true);
            Renderer r = p.GetComponentInChildren<Renderer>(true);
            if (mf == null || r == null) return false;
            _mesh = mf.sharedMesh; _blue = r.sharedMaterial;
            _rot = Quaternion.Inverse(p.transform.rotation) * mf.transform.rotation;
            _scale = mf.transform.lossyScale;
            _pure = new Material(_blue) { name = _blue.name + " (purifié)" };
            foreach (string pn in new[] { "_Color", "_Tint", "_BaseColor" })
                if (_pure.HasProperty(pn)) _pure.SetColor(pn, Color.Lerp(_pure.GetColor(pn), new Color(0.85f, 0.97f, 1f, 1f), 0.55f));
            if (_pure.HasProperty("_EmissionColor")) { _pure.EnableKeyword("_EMISSION"); _pure.SetColor("_EmissionColor", new Color(0.25f, 0.55f, 0.85f)); }
            return true;
        }

        Recepteur _rec;
        float _next;
        readonly List<GameObject> _shown = new List<GameObject>();
        int _lastBlue = -1, _lastPure = -1;
        bool _crateOn;
        float _top = float.NaN;

        void Update()
        {
            if (Time.realtimeSinceStartup < _next) return;
            _next = Time.realtimeSinceStartup + 1f + UnityEngine.Random.value * 0.3f;
            if (_crateOn) PaletteBleue.HideDummy(gameObject);   // le jeu peut la remontrer à chaque changement de contenu
            try
            {
                if (_rec == null) _rec = GetComponent<Recepteur>();
                if (_rec == null) return;
                if (!Assets()) { if (!_errLogged) { _errLogged = true; Plugin.Log.LogWarning("[Palettes] cristaux sur palette : modèle RawBlueCrystal illisible."); } return; }
                string c = _rec.ContentDescription == null ? "" : _rec.ContentDescription.GetPrintableDescription();
                if (!_descLogged && c.Contains("Crystal")) { _descLogged = true; Plugin.Log.LogInfo("[Palettes] contenu d'une palette à cristal : " + c.Replace("\n", " ").Replace("Brix.Game.AI.", "") + " | accepte : " + (_rec.BaseCapacity == null ? "?" : _rec.BaseCapacity.GetPrintableDescription().Replace("\n", " ").Replace("Brix.Game.AI.", ""))); }
                int blue = Count(c, "BlueCrystal"), pure = Count(c, "PurifiedBlueCrystal");
                blue -= pure;   // « PurifiedBlueCrystal » contient « BlueCrystal »
                if (blue == _lastBlue && pure == _lastPure) return;
                _lastBlue = blue; _lastPure = pure;
                if ((blue > 0 || pure > 0) && !_storeLogged) { _storeLogged = true; Plugin.Log.LogInfo("[Palettes] cristal stocké sur une palette : bleu " + blue + ", purifié " + pure + "."); }
                Show(Mathf.Max(0, blue), Mathf.Max(0, pure));
            }
            catch (Exception e) { if (!_errLogged) { _errLogged = true; Plugin.Log.LogWarning("[Palettes] cristaux sur palette : " + e); } }
        }

        static int Count(string desc, string name)
        {
            int total = 0;
            foreach (string line in desc.Split('\n'))
            {
                int i = line.IndexOf(name + " -> ", StringComparison.Ordinal);
                if (i < 0) continue;
                string rest = line.Substring(i + name.Length + 4).Trim().TrimEnd(',');
                float v; if (float.TryParse(rest, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) total += Mathf.RoundToInt(v);
            }
            return total;
        }

        void Show(int blue, int pure)
        {
            foreach (GameObject g in _shown) if (g != null) Destroy(g);
            _shown.Clear();
            if (blue + pure == 0)
            {
                Glow(false, Vector3.zero); _crateOn = false;
                foreach (Transform t in GetComponentsInChildren<Transform>(true)) if (t.name.EndsWith("_CsrBleu") || t.name.EndsWith("_CsrPurifie")) t.gameObject.SetActive(false);
                return;
            }
            // v0.36.6 : palette avec la caisse de cristal (PaletteBleue) : les cristaux sont posés DANS la caisse (la caisse du
            // jeu est vide, ce sont les objets stockés qui la remplissent ; ceux du cristal bleu ne sont pas montrés)
            int n = Mathf.Min(16, blue + pure);
            float step = 0.2f, size = 1f;
            Vector3 center;
            Renderer crate = null;
            if (GetComponentInChildren<PaletteBleueMarqueur>(true) != null)
            {
                // v0.36.11 : on allume nous-mêmes la caisse (copie de celle du soufre) : purifiée si le purifié domine
                bool wantPure = pure > blue;
                GameObject pick = null, other = null;
                foreach (Transform t in GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.EndsWith("_CsrBleu")) { if (wantPure) other = other ?? t.gameObject; else if (pick == null) pick = t.gameObject; else t.gameObject.SetActive(false); }
                    else if (t.name.EndsWith("_CsrPurifie")) { if (!wantPure) other = other ?? t.gameObject; else if (pick == null) pick = t.gameObject; else t.gameObject.SetActive(false); }
                }
                if (pick == null) { pick = other; other = null; }
                if (other != null) other.SetActive(false);
                if (pick != null) { pick.SetActive(true); crate = pick.GetComponentInChildren<Renderer>(); _crateOn = true; PaletteBleue.HideDummy(gameObject); }
            }
            if (crate != null)
            {
                Bounds cb = crate.bounds;
                // v0.38.14 (vu en jeu) : les cristaux étaient au fond de la caisse, à peine visibles ; on la remplit comme le
                // soufre : tas en haut de la caisse, cristaux plus gros
                center = new Vector3(cb.center.x, cb.min.y + cb.size.y * 0.62f, cb.center.z);
                step = Mathf.Min(cb.size.x, cb.size.z) * 0.85f / 4f;
                size = Mathf.Clamp(step / 0.2f * 1.3f, 0.5f, 1.5f);
                if (!_crateLogged) { _crateLogged = true; Plugin.Log.LogInfo("[Palettes] cristaux posés dans la caisse « " + crate.name + " » (" + cb.size.ToString("0.00") + ")."); }
            }
            else
            {
                if (float.IsNaN(_top))
                {
                    Bounds b = new Bounds(transform.position, Vector3.zero); bool any = false;
                    foreach (Renderer r in GetComponentsInChildren<Renderer>())
                    {
                        if (r.GetComponent<CristalPose>() != null) continue;
                        if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                    }
                    _top = any ? b.min.y + Mathf.Min(0.35f, b.size.y) : transform.position.y - 0.3f;
                }
                center = new Vector3(transform.position.x, _top, transform.position.z);
            }
            Glow(true, center);
            var rnd = new System.Random(GetInstanceID());
            for (int i = 0; i < n; i++)
            {
                int gx = i % 4, gz = (i / 4) % 4;
                Vector3 p = center + new Vector3((gx - 1.5f) * step, 0f, (gz - 1.5f) * step);
                var go = new GameObject("CsrCristalPalette");
                go.AddComponent<CristalPose>();
                go.transform.SetParent(transform, true);
                go.transform.position = p;
                go.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 12f, (float)rnd.NextDouble() * 360f, 0f) * _rot;
                Vector3 ls = _scale * (0.6f + (float)rnd.NextDouble() * 0.15f) * size;
                Vector3 ps = transform.lossyScale;
                go.transform.localScale = new Vector3(ls.x / Mathf.Max(0.01f, ps.x), ls.y / Mathf.Max(0.01f, ps.y), ls.z / Mathf.Max(0.01f, ps.z));
                go.AddComponent<MeshFilter>().sharedMesh = _mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = i < blue ? _blue : _pure;
                _shown.Add(go);
            }
        }

        GameObject _halo; Light _light;
        void Glow(bool on, Vector3 at)
        {
            if (!on || !Plugin.CrystalGlow.Value)
            {
                if (_halo != null) _halo.SetActive(false);
                if (_light != null) _light.enabled = false;
                return;
            }
            if (_halo == null)
            {
                // v0.36.11 (capture du 6/12) : le quad de halo s'affichait en carré bleu plein (le shader additif du jeu
                // ignore la transparence) ; seule la lumière bleue est gardée
                _halo = new GameObject("CsrLueurPalette");
                _halo.AddComponent<CristalPose>();
                _halo.transform.SetParent(transform, true);
                var lg = new GameObject("CsrLumierePalette");
                lg.transform.SetParent(_halo.transform, false);
                _light = lg.AddComponent<Light>();
                _light.type = LightType.Point; _light.color = new Color(0.35f, 0.6f, 1f); _light.range = 4f; _light.intensity = 1.2f;
            }
            // halo déjà créé par une version précédente (partie en cours) : on retire son quad
            foreach (MeshRenderer mr in _halo.GetComponents<MeshRenderer>()) mr.enabled = false;
            _halo.SetActive(true);
            _halo.transform.position = at + Vector3.up * 0.35f;
            _halo.transform.localScale = Vector3.one * 1.1f;
            if (_light != null) _light.enabled = true;
        }

        void LateUpdate()
        {
            if (_halo == null || !_halo.activeSelf) return;
            Camera cam = Camera.main;
            if (cam != null) _halo.transform.rotation = cam.transform.rotation;
            float s = 1.05f + 0.12f * Mathf.Sin(Time.time * 1.6f + GetInstanceID());
            _halo.transform.localScale = new Vector3(s, s, s);
            if (_light != null) _light.intensity = 1.1f + 0.25f * Mathf.Sin(Time.time * 1.6f + GetInstanceID());
        }

        void OnDisable() { foreach (GameObject g in _shown) if (g != null) Destroy(g); _shown.Clear(); _lastBlue = _lastPure = -1; }
    }

    public class CristalPose : MonoBehaviour { }
}

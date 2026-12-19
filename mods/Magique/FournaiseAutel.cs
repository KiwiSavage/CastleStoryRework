// 0.1.1 : fournaise magique en autel à cristal flottant (fiche docs/design/fournaise-magique-autel.md).
//
//  - On garde la fournaise copiée (composants, volume, boîte de sélection, recettes) : seuls ses rendus sont masqués,
//    et un enfant « CsrAutel » construit par le code la remplace : dalle, socle rond en pierre avec rebord, 4 piliers de
//    cristal penchés aux diagonales, gros cristal brut flottant au centre, emplacements de cristaux sur le socle.
//  - Plan fantôme : même géométrie avec la matière fantôme du plan, sans lumière ni animation.
//  - Objet construit (composant FournaiseAutelAnim) : cristal central qui flotte et tourne (8°/s au repos, 30°/s en
//    fabrication), lumière bleue (pulse en fabrication), cristaux bruts sur le socle = commandes en file (6 au plus),
//    le premier s'éclaircit vers la teinte du cristal purifié puis éclate quand un cristal est produit (hôte).
//  - Fabrication = FurnaceEffects.burning (patch), sinon (client) commandes en file.
//  - Feu, particules, animation et sons de la fournaise d'origine coupés sur l'autel (préfixes StartBurning/StopBurning).
//  - 0.2.0 (décision 4 de la fiche) : cristaux purifiés terminés, en attente d'être emportés, posés dans la cuvette après
//    les commandes, teinte purifiée, chez tous les joueurs. Le jeu ne réplique de la fournaise que la SyncVar
//    FurnaceRecipeDisplay.ingots (fer, verre, commandes), remplie par Furnace.RefreshIngots à chaque changement de file ou
//    d'inventaire. Pour l'autel seulement, un postfixe de RefreshIngots y écrit (−n, n, commandes) avec n = cristaux
//    purifiés du contenu : l'affichage d'origine (SwitchMats) n'en montre aucun lingot (boucle fer de 0 à −n, verre de 0 à
//    0), donc une fournaise d'apparence ancienne chez un autre joueur reste inchangée ; l'autel lit n = −x.
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Magique
{
    internal static class FournaiseAutel
    {
        internal const int MaxEmplacements = 6;
        static bool _startOk, _stopOk;
        // les deux préfixes ne coupent le feu que si les deux patchs sont posés (sinon StartBurning coupé sans StopBurning)
        internal static bool PatchOk { get { return _startOk && _stopOk; } }

        // Autel en service : réglage FournaiseAutel figé à la première lecture (Init, dans Awake), puis réutilisé pour
        // l'objet et pour chaque plan refait : plan et objet ont toujours la même apparence.
        static bool? _actif;
        internal static bool Actif
        {
            get
            {
                if (!_actif.HasValue)
                {
                    _actif = Plugin.FournaiseAutel.Value;
                    Plugin.Log.LogInfo("[Fournaise magique] apparence figée pour cette session : " + (_actif.Value ? "autel de cristal" : "fournaise teintée (apparence d'avant)") + ".");
                }
                return _actif.Value;
            }
        }

        internal static void Init(Harmony h)
        {
            if (!Actif) return;
            try
            {
                h.Patch(AccessTools.Method(typeof(FurnaceEffects), "StartBurning"), prefix: new HarmonyMethod(typeof(FournaiseAutel).GetMethod("StartBurningPrefix")));
                _startOk = true;
                Plugin.Log.LogInfo("Patch OK : fournaise magique, StartBurning (feu coupé sur l'autel)");
            }
            catch (Exception e) { Plugin.Log.LogError("Fournaise magique : patch StartBurning échoué : " + e.Message); }
            try
            {
                h.Patch(AccessTools.Method(typeof(FurnaceEffects), "StopBurning"), prefix: new HarmonyMethod(typeof(FournaiseAutel).GetMethod("StopBurningPrefix")));
                _stopOk = true;
                Plugin.Log.LogInfo("Patch OK : fournaise magique, StopBurning (feu coupé sur l'autel)");
            }
            catch (Exception e) { Plugin.Log.LogError("Fournaise magique : patch StopBurning échoué : " + e.Message); }
            if (!PatchOk) Plugin.Log.LogWarning("[Fournaise magique] un seul des deux patchs du feu est posé : feu d'origine gardé sur l'autel.");
            try
            {
                Type four = AccessTools.TypeByName("Brix.Game.Components.Furnace");
                _fAffichage = AccessTools.Field(four, "furnaceIngots");
                if (_fAffichage == null) throw new Exception("champ furnaceIngots introuvable");
                h.Patch(AccessTools.Method(four, "RefreshIngots"), postfix: new HarmonyMethod(typeof(FournaiseAutel).GetMethod("RefreshIngotsPostfix")));
                Plugin.Log.LogInfo("Patch OK : fournaise magique, Furnace.RefreshIngots (cristaux purifiés terminés affichés sur l'autel)");
            }
            catch (Exception e) { Plugin.Log.LogError("Fournaise magique : patch RefreshIngots échoué (cristaux terminés non affichés) : " + e.Message); }
        }

        // ---------------------------------------------------------------- cristaux terminés (décision 4)
        static FieldInfo _fAffichage;
        static MethodInfo _valeur;
        static object _adjPur;
        static bool _valeurCherchee, _erreurDite;

        // appelé à chaque changement de file ou d'inventaire d'une fournaise (rare) : réflexion acceptée
        public static void RefreshIngotsPostfix(Component __instance)
        {
            try
            {
                if (__instance == null) return;
                if (__instance.GetComponentInChildren<FournaiseAutelAnim>(true) == null && __instance.GetComponentInParent<FournaiseAutelAnim>() == null) return;   // fournaise normale : rien ne change
                var aff = _fAffichage.GetValue(__instance) as FurnaceRecipeDisplay;
                // recepteur : propriété publique de Brix.Game.Components.GameComponent (dont dérive la fournaise) ;
                // repli sur le composant Recepteur si elle est vide
                var gc = __instance as Brix.Game.Components.GameComponent;
                Brix.Game.Semantique.Recepteur rec = gc != null ? gc.recepteur : null;
                if (rec == null) rec = __instance.GetComponent<Brix.Game.Semantique.Recepteur>();
                if (aff == null || rec == null) return;
                int n = Purifies(rec);
                if (n <= 0) return;   // l'original a déjà écrit (fer, verre, commandes)
                aff.Set(-n, n, Mathf.Max(0, (int)aff.Networkingots.z));
            }
            catch (Exception e)
            {
                if (!_erreurDite) { _erreurDite = true; Plugin.Log.LogWarning("[Fournaise magique] cristaux terminés sur l'autel : " + e.Message); }
            }
        }

        static int Purifies(Brix.Game.Semantique.Recepteur rec)
        {
            object d = rec.ContentDescription;
            if (d == null) return 0;
            if (!_valeurCherchee)
            {
                _valeurCherchee = true;
                _adjPur = AccessTools.Field(AccessTools.TypeByName("Brix.Game.AI.Adjectif"), "purifiedBlueCrystal")?.GetValue(null);
                if (_adjPur != null)
                    foreach (MethodInfo m in d.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                        if (m.Name == "Value" && !m.IsGenericMethodDefinition && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType.IsInstanceOfType(_adjPur))
                        { _valeur = m; break; }
                Plugin.Log.LogInfo("[Fournaise magique] cristaux terminés sur l'autel : " + (_valeur != null ? "lecture du contenu par Description." + _valeur.Name + "(" + _valeur.GetParameters()[0].ParameterType.Name + ")" : "lecture impossible (adjectif ou Description.Value introuvable)") + ".");
            }
            if (_valeur == null) return 0;
            object v = _valeur.Invoke(d, new[] { _adjPur });
            return v == null ? 0 : Mathf.RoundToInt(Convert.ToSingle(v));
        }

        // Autel : pas de feu, de particules, d'animation ni de son ; l'état « burning » est tenu pour l'Update du jeu
        public static bool StartBurningPrefix(FurnaceEffects __instance, ref bool ___burning)
        {
            if (!PatchOk) return true;
            FournaiseAutelAnim a = __instance.GetComponentInParent<FournaiseAutelAnim>();
            if (a == null) return true;
            ___burning = true;
            a.Brule = true;
            a.DejaBrule = true;
            return false;
        }

        public static bool StopBurningPrefix(FurnaceEffects __instance, ref bool ___burning)
        {
            if (!PatchOk) return true;
            FournaiseAutelAnim a = __instance.GetComponentInParent<FournaiseAutelAnim>();
            if (a == null) return true;
            ___burning = false;
            a.Brule = false;
            return false;
        }

        // ---------------------------------------------------------------- construction
        internal static void Construire(GameObject go, bool plan)
        {
            Vector3 centre, taille; string source;
            ApparenceMagique.Boite(go, out centre, out taille, out source);
            Material fantome;
            int masques = ApparenceMagique.MasquerOrigine(go, out fantome);
            Material pierre = plan ? fantome : ApparenceMagique.Pierre(go);
            Material cristal = plan ? fantome : ApparenceMagique.Cristal;
            if (pierre == null) pierre = cristal;
            if (cristal == null) cristal = pierre;

            float sy = Mathf.Max(0.001f, Mathf.Abs(go.transform.lossyScale.y));
            Vector3 bas = new Vector3(centre.x, centre.y - taille.y * 0.5f / sy, centre.z);
            Transform autel = ApparenceMagique.Repere(go, "CsrAutel", bas);

            float sx = Mathf.Max(1f, taille.x), sz = Mathf.Max(1f, taille.z);
            float court = Mathf.Min(sx, sz);
            float r = Mathf.Max(0.3f, (court - 0.2f) * 0.5f);
            const float dalle = 0.15f, socle = 0.5f, rebord = 0.1f;
            float dessus = dalle + socle;   // dessus du socle (fond de la cuvette)

            // pierre : dalle + socle rond + rebord (un seul maillage)
            var mp = new Maillage { EchelleUv = 0.5f, ZoneUv = plan ? null : ApparenceMagique.ZonePierre };
            mp.Pave(new Vector3(-sx * 0.5f + 0.05f, 0f, -sz * 0.5f + 0.05f), new Vector3(sx * 0.5f - 0.05f, dalle, sz * 0.5f - 0.05f));
            mp.Cylindre(new Vector3(0f, dalle, 0f), r, r * 0.94f, socle, 20, true);
            mp.Anneau(new Vector3(0f, dessus, 0f), r * 0.94f, r * 0.94f - 0.12f, rebord, 20);
            ApparenceMagique.Enfant(autel, "CsrAutelPierre", mp.Construire("CsrAutelPierre"), pierre);

            // 4 piliers de cristal aux diagonales, penchés de 10° vers l'extérieur
            var mc = new Maillage();
            float[] hauteurs = { 1.5f, 1.25f, 1.6f, 1.35f };
            for (int i = 0; i < 4; i++)
            {
                float dx = (i == 0 || i == 3) ? 1f : -1f, dz = i < 2 ? 1f : -1f;
                Vector3 pied = new Vector3(dx * (sx * 0.5f - 0.25f), dalle, dz * (sz * 0.5f - 0.25f));
                Vector3 dehors = new Vector3(dx, 0f, dz).normalized;
                Quaternion penche = Quaternion.AngleAxis(10f, Vector3.Cross(Vector3.up, dehors)) * Quaternion.Euler(0f, i * 37f, 0f);
                mc.M = Matrix4x4.TRS(pied, penche, Vector3.one);
                mc.Prisme(Vector3.zero, 0.13f, 0.10f, hauteurs[i] * 0.8f, hauteurs[i], 6);
            }
            mc.M = Matrix4x4.identity;
            ApparenceMagique.Enfant(autel, "CsrAutelPiliers", mc.Construire("CsrAutelPiliers"), cristal);

            // cristal central (×2,5 à 3), centre vers 2,2 de haut, sommet sous 3,0
            float hc = Mathf.Clamp(ApparenceMagique.HauteurCristal * 2.75f, 0.5f, 1.2f);
            float baseC = Mathf.Min(2.2f - hc * 0.5f, 3.0f - 0.06f - hc);
            ApparenceMagique.CristalJeu(autel, "CsrCristalCentral", new Vector3(0f, baseC, 0f), hc, cristal);

            // cuvette : N emplacements (N = lingots affichables de la fournaise, 6 au plus), cachés jusqu'aux commandes
            int n = Emplacements(go);
            var bassin = new GameObject("CsrBassin").transform;
            bassin.SetParent(autel, false);
            float hp = ApparenceMagique.HauteurCristal * 0.6f;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n + 0.4f;
                Transform e = ApparenceMagique.CristalJeu(bassin, "CsrEmplacement" + i, new Vector3(Mathf.Cos(a) * r * 0.5f, dessus, Mathf.Sin(a) * r * 0.5f), hp, cristal);
                e.localRotation = Quaternion.Euler(0f, i * 61f, 0f);
                e.gameObject.SetActive(false);   // plan : cuvette vide ; objet : selon les commandes
            }

            int fantomes = plan ? ApparenceMagique.AjouterAuPlan(go, autel) : 0;   // plan : silhouette visible au placement
            if (!plan) go.AddComponent<FournaiseAutelAnim>();
            Plugin.Log.LogInfo("[Fournaise magique] autel construit sur « " + go.name + " » (" + (plan ? "plan" : "objet") + ", " + masques +
                " rendu(s) d'origine masqué(s), empreinte " + sx.ToString("F1") + " × " + sz.ToString("F1") + " d'après " + source + ", " + n +
                " emplacement(s), matière " + (pierre != null ? pierre.name : "aucune") + (plan ? ", " + fantomes + " rendu(s) ajouté(s) au fantôme du plan" : "") + ").");
        }

        static int Emplacements(GameObject go)
        {
            try
            {
                FurnaceRecipeDisplay d = go.GetComponentInChildren<FurnaceRecipeDisplay>(true);
                if (d != null)
                {
                    var l = AccessTools.Field(typeof(FurnaceRecipeDisplay), "blueprints").GetValue(d) as System.Collections.ICollection;
                    if (l != null && l.Count > 0) return Mathf.Min(l.Count, MaxEmplacements);
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Fournaise magique] lingots affichables : " + e.Message); }
            return 3;
        }
    }

    // Animation de l'autel construit (ajouté au modèle de l'objet, jamais au plan)
    public class FournaiseAutelAnim : MonoBehaviour
    {
        internal bool Brule, DejaBrule;

        static AccessTools.FieldRef<FurnaceEffects, float> _burnUntil;
        static bool _refFait;
        static readonly Color Purifie = new Color(0.85f, 0.97f, 1f), EmissionPurifie = new Color(0.25f, 0.55f, 0.85f);

        Transform _central, _lumiereT;
        Renderer _rendu;
        Light _lumiere;
        FurnaceRecipeDisplay _affichage;
        FurnaceEffects _effets;
        readonly Transform[] _empl = new Transform[FournaiseAutel.MaxEmplacements];
        Renderer _emplRendu0;
        int _nEmpl, _visibles = -1, _file, _termines, _cleCuvette = -1;
        bool _premierControle = true;   // premier relevé de la SyncVar : état de départ (arrivée en partie, chargement), pas d'éclat
        Material _matCourant, _matBase, _matPurifie;
        Color _couleurBase, _emissionBase;
        bool _aEmission, _aCouleur, _allie = true, _pret, _attenteProduit;
        float _baseY, _angle, _prochainControle, _debut, _finVue = -1f;
        ParticleSystem _eclat;

        // Retour joueur : « quand elle produit il y a juste une lueur bleutée, il faudrait plus de magie avec des
        // lucioles ». Pendant la fabrication : lucioles en spirale montante vers le cristal central (réglage
        // FournaiseLucioles), étincelles aspirées de la cuvette vers le cristal (plus denses avec l'avancement) ; à la fin
        // d'un cristal : éclair de lumière et gerbe au cristal central. Lucioles créées à la première fabrication.
        const int MaxLucioles = 12;
        const float TourLuciole = 2.6f;   // durée d'une montée (s)
        Transform _autel;
        readonly Transform[] _lucioles = new Transform[MaxLucioles];
        readonly LucioleFx[] _fx = new LucioleFx[MaxLucioles];
        readonly float[] _lucU = new float[MaxLucioles];
        int _lucCrees, _lucActives;
        bool _lucEpuise;
        ParticleSystem _flux;
        float _fluxReste, _eclair, _rayonBas = 0.4f, _rayonPiliers = 0.6f, _fond = 0.65f;

        void Start()
        {
            try
            {
                Transform autel = transform.Find("CsrAutel");
                if (autel == null) { enabled = false; return; }
                _autel = autel;
                _central = autel.Find("CsrCristalCentral");
                if (_central != null) { _baseY = _central.localPosition.y; _rendu = _central.GetComponentInChildren<Renderer>(); }
                Transform bassin = autel.Find("CsrBassin");
                if (bassin != null)
                    for (int i = 0; i < bassin.childCount && _nEmpl < _empl.Length; i++) _empl[_nEmpl++] = bassin.GetChild(i);
                _affichage = GetComponentInChildren<FurnaceRecipeDisplay>(true);
                _effets = GetComponentInChildren<FurnaceEffects>(true);
                if (!_refFait)
                {
                    _refFait = true;
                    try { _burnUntil = AccessTools.FieldRefAccess<FurnaceEffects, float>("burnUntil"); }
                    catch (Exception e) { Plugin.Log.LogWarning("[Fournaise magique] burnUntil illisible (boucle de 4 s) : " + e.Message); }
                }

                // lumière bleue du cristal central (pas d'ombre)
                var lg = new GameObject("CsrLumiere");
                _lumiereT = lg.transform;
                _lumiereT.SetParent(_central != null ? _central.parent : autel, false);
                _lumiereT.localPosition = new Vector3(0f, _baseY + 0.4f, 0f);
                _lumiere = lg.AddComponent<Light>();
                _lumiere.type = LightType.Point;
                _lumiere.color = new Color(0.45f, 0.7f, 1f);
                _lumiere.range = 5f;
                _lumiere.intensity = 0.4f;
                _lumiere.shadows = LightShadows.None;

                // matière propre au premier emplacement (le cristal en cours s'éclaircit)
                if (_nEmpl > 0)
                {
                    _emplRendu0 = _empl[0].GetComponentInChildren<Renderer>(true);
                    if (_emplRendu0 != null && _emplRendu0.sharedMaterial != null)
                    {
                        _matBase = _emplRendu0.sharedMaterial;
                        _matCourant = new Material(_matBase) { name = "CsrCristalEnCours" };
                        _aCouleur = _matCourant.HasProperty("_Color");
                        _couleurBase = _aCouleur ? _matCourant.color : Color.white;
                        _aEmission = _matCourant.HasProperty("_EmissionColor");
                        if (_aEmission) { _emissionBase = _matCourant.GetColor("_EmissionColor"); _matCourant.EnableKeyword("_EMISSION"); }
                        _emplRendu0.sharedMaterial = _matCourant;
                        // cristal purifié terminé (0.2.0) : teinte et lueur du cristal purifié, partagée par les emplacements
                        _matPurifie = new Material(_matBase) { name = "CsrCristalTermine" };
                        if (_aCouleur) _matPurifie.color = Purifie;
                        if (_aEmission) { _matPurifie.EnableKeyword("_EMISSION"); _matPurifie.SetColor("_EmissionColor", EmissionPurifie); }
                    }
                }
                _eclat = ApparenceMagique.Eclat(autel, "CsrEclat", 0.8f, 1.6f, 0.09f);
                _flux = ApparenceMagique.Eclat(autel, "CsrFlux", 1.1f, 0f, 0.05f);
                // géométrie lue sur l'autel construit : fond de la cuvette, rayon des emplacements, piliers
                if (_nEmpl > 0)
                {
                    Vector3 e0 = _empl[0].localPosition;
                    _fond = e0.y;
                    _rayonBas = Mathf.Max(0.2f, new Vector2(e0.x, e0.z).magnitude);
                }
                BoxCollider bc = GetComponent<BoxCollider>();
                if (bc != null) _rayonPiliers = Mathf.Clamp(Mathf.Min(bc.size.x, bc.size.z) * 0.42f, 0.4f, 1.2f);
                _pret = true;
            }
            catch (Exception e) { enabled = false; Plugin.Log.LogWarning("[Fournaise magique] animation de l'autel : " + e.Message); }
        }

        void OnDestroy() { if (_matCourant != null) Destroy(_matCourant); if (_matPurifie != null) Destroy(_matPurifie); }

        bool EnFabrication()
        {
            if (Brule) return true;
            // client (ou patch absent) : BurnForSeconds n'est appelé que sur l'hôte → commandes en file
            if (!DejaBrule && (!FournaiseAutel.PatchOk || !UnityEngine.Networking.NetworkServer.active)) return _file > 0;
            return false;
        }

        void Update()
        {
            if (!_pret) return;
            float t = Time.time;
            // fin de fabrication (hôte : burnUntil) ; un cycle en cours « arme » l'éclat du cristal produit
            float fin = (_effets != null && _burnUntil != null) ? _burnUntil(_effets) : -1f;
            if (fin > t) _attenteProduit = true;
            else if (_attenteProduit && t > fin + 2f) _attenteProduit = false;   // fin passée sans baisse de la file
            if (t >= _prochainControle)
            {
                _prochainControle = t + 0.25f;
                int avant = _file, termAvant = _termines;
                bool allieAvant = _allie;
                if (_affichage != null)
                {
                    Vector3 v = _affichage.Networkingots;
                    _file = Mathf.Max(0, (int)v.z);
                    _termines = v.x < 0f ? Mathf.RoundToInt(-v.x) : 0;   // (−n, n, commandes) : voir RefreshIngotsPostfix
                }
                try
                {
                    var u = Brix.Game.User.LocalUser;
                    _allie = u == null || Brix.Game.Affiliation.IsAllied(u.faction, gameObject);
                }
                catch { _allie = true; }
                // éclat : seulement pour un cristal produit (la file baisse à la fin d'un cycle), pas pour une commande
                // annulée (en cours de cycle ou à l'arrêt) ni quand la fournaise cesse d'être alliée. Client : pas de burnUntil
                // (BurnForSeconds n'est appelé que sur l'hôte), donc pas d'éclat.
                if (_file < avant && _allie && allieAvant && _attenteProduit && fin >= 0f && t >= fin - 0.5f)
                {
                    _attenteProduit = false;
                    if (_eclat != null && _nEmpl > 0 && _visibles > 0)
                    {
                        _eclat.transform.position = _empl[0].position + Vector3.up * 0.15f;
                        _eclat.Emit(12);
                    }
                    if (_eclat != null && _central != null)
                    {
                        _eclat.transform.position = _central.position;
                        _eclat.Emit(24);
                    }
                    _eclair = 1f;
                }
                // client : pas de burnUntil, l'éclat suit l'arrivée d'un cristal terminé (l'hôte a déjà eu le sien)
                else if (!_premierControle && _termines > termAvant && _allie && allieAvant && !UnityEngine.Networking.NetworkServer.active && _eclat != null && _central != null)
                {
                    _eclat.transform.position = _central.position;
                    _eclat.Emit(24);
                    _eclair = 1f;
                }
                _premierControle = false;
            }
            bool fab = EnFabrication();

            // cuvette : commandes en file (cristaux bruts, le premier en cours), puis cristaux purifiés terminés (alliés seulement)
            int nCmd = _allie ? Mathf.Min(_file, _nEmpl) : 0;
            int voulu = _allie ? Mathf.Min(_file + _termines, _nEmpl) : 0;
            int cle = nCmd * 100 + voulu;
            if (cle != _cleCuvette)
            {
                for (int i = 0; i < _nEmpl; i++)
                {
                    Transform e = _empl[i];
                    if (e == null) continue;
                    e.gameObject.SetActive(i < voulu);
                    if (i >= voulu) continue;
                    bool termine = i >= nCmd;
                    Renderer r = i == 0 ? _emplRendu0 : e.GetComponentInChildren<Renderer>(true);   // seulement quand la cuvette change
                    if (r != null && _matBase != null) r.sharedMaterial = termine ? (_matPurifie ?? _matBase) : (i == 0 ? _matCourant : _matBase);
                    float s = termine ? 1.3f : 1f;
                    e.localScale = new Vector3(s, s, s);
                }
                if (nCmd != _visibles) _debut = t;
                _visibles = nCmd;
                _cleCuvette = cle;
            }

            // progression : (t − début) / (burnUntil − début), sinon boucle de 4 s
            float prog;
            if (fab && fin > t)
            {
                // nouveau cycle seulement si le précédent était fini (un BurnForSeconds en cours de cycle le prolonge)
                if (fin != _finVue) { if (_finVue < t) _debut = t; _finVue = fin; }
                prog = Mathf.Clamp01((t - _debut) / Mathf.Max(0.1f, fin - _debut));
            }
            else prog = fab ? Mathf.Repeat(t - _debut, 4f) / 4f : 0f;

            // lumière (réglage pris en compte tout de suite)
            if (_lumiere != null)
            {
                bool on = Plugin.FournaiseLumiere.Value;
                if (_lumiere.enabled != on) _lumiere.enabled = on;
                if (on) _lumiere.intensity = (fab ? 0.6f + (1.0f + 0.6f * prog) * (0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f)) : 0.4f) + 3f * _eclair;
            }
            if (_eclair > 0f) _eclair = Mathf.Max(0f, _eclair - Time.deltaTime * 2f);

            Lucioles(fab && _allie, t);

            if (_rendu != null && !_rendu.isVisible) return;   // hors champ : pas de mouvement
            if (_central != null)
            {
                _angle = Mathf.Repeat(_angle + (fab ? 30f + 60f * prog : 8f) * Time.deltaTime, 360f);
                _central.localRotation = Quaternion.Euler(0f, _angle, 0f);
                Vector3 p = _central.localPosition;
                p.y = _baseY + 0.06f * Mathf.Sin(t * Mathf.PI * 2f / 3f);
                _central.localPosition = p;
            }
            if (fab && _allie) Flux(prog);
            else _fluxReste = 0f;
            if (_matCourant != null && _visibles > 0)
            {
                float k = fab ? prog : 0f;
                if (_aCouleur) _matCourant.color = Color.Lerp(_couleurBase, Color.Lerp(_couleurBase, Purifie, 0.55f), k);
                if (_aEmission) _matCourant.SetColor("_EmissionColor", Color.Lerp(_emissionBase, EmissionPurifie, k));
                float s = 1f + 0.4f * k;
                _empl[0].localScale = new Vector3(s, s, s);
            }
        }

        // Étincelles : émises sur l'anneau des emplacements (ou depuis le cristal en cours), vitesse calculée pour
        // atteindre le cristal central en fin de vie. 10 à 30 par seconde selon l'avancement.
        void Flux(float prog)
        {
            if (_flux == null || _central == null) return;
            _fluxReste += (10f + 20f * prog) * Time.deltaTime;
            if (_fluxReste < 1f) return;
            Vector3 cible = _central.position;
            const float vie = 1.1f;
            var ep = new ParticleSystem.EmitParams();
            ep.startLifetime = vie;
            while (_fluxReste >= 1f)
            {
                _fluxReste -= 1f;
                Vector3 depart;
                if (_visibles > 0 && UnityEngine.Random.value < 0.4f)
                    depart = _empl[0].position + UnityEngine.Random.insideUnitSphere * 0.08f + Vector3.up * 0.1f;
                else
                {
                    float a = UnityEngine.Random.value * Mathf.PI * 2f;
                    depart = _autel.TransformPoint(new Vector3(Mathf.Cos(a) * _rayonBas * 1.4f, _fond + 0.05f, Mathf.Sin(a) * _rayonBas * 1.4f));
                }
                ep.position = depart;
                ep.velocity = (cible - depart) / vie;
                ep.startSize = 0.03f + 0.04f * UnityEngine.Random.value;
                _flux.Emit(ep, 1);
            }
        }

        // Lucioles en spirale : chacune monte du pied des piliers jusqu'au cristal central en TourLuciole secondes,
        // en resserrant son cercle, puis repart d'en bas (traînée effacée au retour, LucioleFx.Relancer).
        void Lucioles(bool fab, float t)
        {
            int voulu = fab ? Mathf.Clamp(Plugin.FournaiseLucioles.Value, 0, MaxLucioles) : 0;
            while (_lucCrees < voulu && !_lucEpuise)
            {
                Transform l = PortailArche.NouvelleLuciole(_autel);
                if (l == null) { _lucEpuise = true; break; }
                _fx[_lucCrees] = l.GetComponent<LucioleFx>();
                l.gameObject.SetActive(false);
                _lucioles[_lucCrees++] = l;
            }
            int n = Mathf.Min(voulu, _lucCrees);
            if (n != _lucActives)
            {
                for (int i = 0; i < _lucCrees; i++)
                {
                    Transform l = _lucioles[i];
                    if (l == null) continue;
                    if (i >= n) { if (l.gameObject.activeSelf) l.gameObject.SetActive(false); continue; }
                    if (l.gameObject.activeSelf) continue;
                    _lucU[i] = PlacerLuciole(l, i, n, t);
                    PortailArche.Activer(l, _fx[i]);
                }
                _lucActives = n;
            }
            if (n == 0 || (_rendu != null && !_rendu.isVisible)) return;
            for (int i = 0; i < n; i++)
            {
                Transform l = _lucioles[i];
                if (l == null) continue;
                float u = PlacerLuciole(l, i, n, t);
                if (u < _lucU[i]) PortailArche.Activer(l, _fx[i]);   // retour en bas : pas de traînée vers le cristal
                _lucU[i] = u;
            }
        }

        float PlacerLuciole(Transform l, int i, int n, float t)
        {
            float u = Mathf.Repeat(t / TourLuciole + (float)i / n, 1f);
            float haut = Mathf.Lerp(_fond, _baseY, u);
            float rayon = Mathf.Lerp(_rayonPiliers, 0.12f, Mathf.Pow(u, 0.7f));
            float a = i * 2.399f + u * Mathf.PI * 3f * (i % 2 == 0 ? 1f : -1f);
            l.localPosition = new Vector3(Mathf.Cos(a) * rayon, haut + 0.08f * Mathf.Sin(t * 3f + i), Mathf.Sin(a) * rayon);
            return u;
        }
    }
}

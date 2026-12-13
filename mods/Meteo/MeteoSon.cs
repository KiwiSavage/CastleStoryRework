// Sons de la météo, générés par le code (aucun fichier son ajouté) : boucle de pluie (bruit filtré) et tonnerre
// (craquement puis grondement). Le jeu joue ses sons par Wwise ; l'audio Unity peut être muet. Diagnostic après 1 s
// de lecture : si la boucle n'avance pas, repli sur un son du jeu (SoundEngine) pour le tonnerre, plus de pluie.
using System;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    internal static class MeteoSon
    {
        const int Frequence = 22050;
        static AudioSource _boucle, _ponctuel;
        static AudioClip _clipPluie, _clipTonnerre;
        static AudioListener _ecouteur;
        static bool _diagnostique, _repli;
        static float _debutLecture = -1f;
        static float _prochainControle;
        static GameObject _emetteurRepli;
        static readonly System.Random _rnd = new System.Random(7);

        static float VolumeBoucle()
        {
            if (!Meteo.EnJeu || Time.timeScale <= 0f) return 0f;
            float i = Meteo.Intensite;
            switch (Meteo.Actuel)
            {
                case Phenomene.Pluie: return Plugin.VolumeSons.Value * 0.6f * i;
                case Phenomene.Orage: return Plugin.VolumeSons.Value * 0.9f * i;
            }
            return 0f;
        }

        internal static void Tick()
        {
            float v = _repli ? 0f : VolumeBoucle();
            if (v <= 0.001f)
            {
                if (_boucle != null && _boucle.isPlaying) _boucle.Pause();
                RetirerEcouteur();   // plus de pluie : notre écouteur n'a plus lieu d'être
                return;
            }
            if (_boucle == null && !Creer()) { _repli = true; return; }
            ControlerEcouteur();
            _boucle.volume = v;
            if (!_boucle.isPlaying)
            {
                _boucle.Play();
                if (_debutLecture < 0f) _debutLecture = Time.realtimeSinceStartup;
            }
            if (!_diagnostique && _debutLecture >= 0f && Time.realtimeSinceStartup - _debutLecture > 1f)
            {
                _diagnostique = true;
                if (_boucle.timeSamples > 0)
                    Plugin.Log.LogInfo("[Météo] son : unity ok (boucle de pluie et tonnerre générés).");
                else
                {
                    _repli = true;
                    _boucle.Stop();
                    Plugin.Log.LogWarning("[Météo] son : wwise seulement (l'audio Unity ne joue pas) : pas de pluie, " +
                        "tonnerre remplacé par un son du jeu.");
                }
            }
        }

        // Un seul écouteur Unity : on n'en ajoute un que si le jeu n'en a aucun, et on le retire dès qu'il en a un.
        static void ControlerEcouteur()
        {
            float reel = Time.realtimeSinceStartup;
            if (reel < _prochainControle) return;
            _prochainControle = reel + 5f;
            try
            {
                AudioListener[] tous = UnityEngine.Object.FindObjectsOfType<AudioListener>();
                int autres = 0;
                for (int n = 0; n < tous.Length; n++) if (tous[n] != _ecouteur && tous[n].enabled) autres++;
                if (autres == 0 && _ecouteur == null)
                {
                    _ecouteur = MeteoRendu.Racine.AddComponent<AudioListener>();
                    Plugin.Log.LogInfo("[Météo] son : aucun écouteur audio Unity dans la scène, ajout du nôtre.");
                }
                else if (autres > 0 && _ecouteur != null) RetirerEcouteur();
            }
            catch (Exception e) { Meteo.Erreur("écouteur", e); }
        }

        static bool Creer()
        {
            try
            {
                if (_clipPluie == null) _clipPluie = GenererPluie();
                if (_clipTonnerre == null) _clipTonnerre = GenererTonnerre();
                var go = MeteoRendu.Racine;
                _boucle = go.AddComponent<AudioSource>();
                _boucle.clip = _clipPluie;
                _boucle.loop = true;
                _boucle.playOnAwake = false;
                _boucle.spatialBlend = 0f;
                _boucle.volume = 0f;
                _ponctuel = go.AddComponent<AudioSource>();
                _ponctuel.playOnAwake = false;
                _ponctuel.spatialBlend = 0f;
                return true;
            }
            catch (Exception e) { Meteo.Erreur("son", e); return false; }
        }

        // Pluie : bruit blanc adouci par un passe-bas, gouttes aléatoires, raccord en fondu pour une boucle sans clic.
        static AudioClip GenererPluie()
        {
            int n = Frequence * 3, fondu = Frequence / 4;
            float[] s = new float[n + fondu];
            var r = new System.Random(11);
            float bas = 0f, bas2 = 0f;
            for (int k = 0; k < s.Length; k++)
            {
                float blanc = (float)(r.NextDouble() * 2.0 - 1.0);
                bas += 0.35f * (blanc - bas);
                bas2 += 0.08f * (blanc - bas2);
                float goutte = r.NextDouble() < 0.002 ? (float)(r.NextDouble() * 0.6) : 0f;
                s[k] = 0.45f * bas + 0.35f * bas2 + goutte * blanc;
            }
            float[] boucle = new float[n];
            for (int k = 0; k < n; k++)
            {
                float v = s[k];
                if (k < fondu) { float f = k / (float)fondu; v = v * f + s[n + k] * (1f - f); }
                boucle[k] = v * 0.8f;
            }
            AudioClip clip = AudioClip.Create("CsrMeteoPluie", n, 1, Frequence, false);
            clip.SetData(boucle, 0);
            clip.hideFlags = HideFlags.DontSave;
            return clip;
        }

        // Tonnerre : craquement bref puis grondement grave qui décroît, sur 5 s.
        static AudioClip GenererTonnerre()
        {
            int n = Frequence * 5;
            float[] s = new float[n];
            var r = new System.Random(23);
            float g1 = 0f, g2 = 0f, c = 0f;
            for (int k = 0; k < n; k++)
            {
                float t = k / (float)Frequence;
                float blanc = (float)(r.NextDouble() * 2.0 - 1.0);
                g1 += 0.02f * (blanc - g1);
                g2 += 0.006f * (g1 - g2);
                c += 0.5f * (blanc - c);
                float craque = t < 0.25f ? Mathf.Exp(-t * 18f) : 0f;
                float gronde = Mathf.Clamp01(t / 0.3f) * Mathf.Exp(-t * 0.9f) * (0.75f + 0.25f * Mathf.Sin(t * 7.3f) * Mathf.Sin(t * 2.1f));
                s[k] = Mathf.Clamp(c * craque * 0.9f + (g1 * 6f + g2 * 14f) * gronde, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("CsrMeteoTonnerre", n, 1, Frequence, false);
            clip.SetData(s, 0);
            clip.hideFlags = HideFlags.DontSave;
            return clip;
        }

        internal static void Tonnerre(float distance, Vector3 position)
        {
            float vol = Plugin.VolumeSons.Value * Mathf.Lerp(1f, 0.4f, Mathf.Clamp01((distance - 60f) / 200f));
            if (vol <= 0.001f || Time.timeScale <= 0f) return;
            if (_repli) { TonnerreJeu(position); return; }
            if (_ponctuel == null && !Creer()) { _repli = true; TonnerreJeu(position); return; }
            ControlerEcouteur();
            _ponctuel.pitch = 0.85f + 0.3f * (float)_rnd.NextDouble();
            _ponctuel.PlayOneShot(_clipTonnerre, vol);
        }

        static void TonnerreJeu(Vector3 position)
        {
            try
            {
                if (_emetteurRepli == null)
                {
                    _emetteurRepli = new GameObject("CsrMeteoTonnerre");
                    _emetteurRepli.transform.SetParent(MeteoRendu.Racine.transform, false);
                }
                _emetteurRepli.transform.position = position;
                Brix.Audio.SoundEngine.Play("Explosion", _emetteurRepli);
            }
            catch (Exception e) { Meteo.Erreur("tonnerre du jeu", e); }
        }

        internal static void Couper()
        {
            if (_boucle != null) _boucle.Stop();
            if (_ponctuel != null) _ponctuel.Stop();
            RetirerEcouteur();
        }

        static void RetirerEcouteur()
        {
            if (ReferenceEquals(_ecouteur, null)) return;
            try { if (_ecouteur != null) UnityEngine.Object.Destroy(_ecouteur); }
            catch (Exception e) { Meteo.Erreur("écouteur", e); }
            _ecouteur = null;
            _prochainControle = 0f;
            Plugin.Log.LogInfo("[Météo] son : notre écouteur audio retiré.");
        }
    }
}

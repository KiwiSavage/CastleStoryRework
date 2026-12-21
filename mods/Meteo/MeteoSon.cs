// Sons de la météo, générés par le code (aucun fichier son ajouté) : boucle de pluie (fond, rafales, gouttes) et tonnerre
// (craquement puis grondement). Le jeu joue ses sons par Wwise ; l'audio Unity peut être muet. Diagnostic après 1 s
// de lecture : si la boucle n'avance pas, repli sur un son du jeu (SoundEngine) pour le tonnerre, plus de pluie.
using System;
using UnityEngine;

namespace CastleStoryRework.Meteo
{
    internal static class MeteoSon
    {
        const int Frequence = 22050;
        static AudioSource _boucle, _souffle;
        // tonnerre : 3 sources à tour de rôle, pour que la hauteur d'un nouveau coup ne change pas celui qui joue encore
        static readonly AudioSource[] _tonnerres = new AudioSource[3];
        static int _tonnerreSuivant;
        static AudioClip _clipPluie, _clipTonnerre, _clipSouffle;
        /// <summary>Durée du souffle de rafale généré, en secondes (à la hauteur 1).</summary>
        internal const float DureeSouffle = 4.5f;
        static AudioListener _ecouteur;
        static bool _diagnostique, _repli;
        static float _debutLecture = -1f;
        static float _prochainControle;
        static GameObject _emetteurRepli;
        static readonly System.Random _rnd = new System.Random(7);

        // Weather 0.2.1 (retour du 21/12 : « le son de l'orage est trop fort ») : pluie d'orage au niveau de la pluie simple
        // (0,9 avant), tonnerre et rafales de l'orage de moitié
        const float PluieOrage = 0.6f, VolumeTonnerre = 0.5f, RafaleOrage = 0.5f;

        static float VolumeBoucle()
        {
            if (!Meteo.EnJeu || Time.timeScale <= 0f) return 0f;
            float i = Meteo.Intensite;
            switch (Meteo.Actuel)
            {
                case Phenomene.Pluie: return Plugin.VolumeSons.Value * 0.6f * i;
                case Phenomene.Orage: return Plugin.VolumeSons.Value * PluieOrage * i;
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
            // respiration lente en jeu (rafales, timbre) : la boucle ne s'entend plus comme un souffle fixe
            float tj = Time.time;
            _boucle.volume = v * (0.75f + 0.25f * Mathf.PerlinNoise(tj * 0.11f, 0.3f));
            _boucle.pitch = 0.96f + 0.08f * Mathf.PerlinNoise(tj * 0.05f, 3.7f);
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
                for (int k = 0; k < _tonnerres.Length; k++)
                {
                    var src = go.AddComponent<AudioSource>();
                    src.playOnAwake = false;
                    src.spatialBlend = 0f;
                    _tonnerres[k] = src;
                }
                return true;
            }
            catch (Exception e) { Meteo.Erreur("son", e); return false; }
        }

        // Pluie : boucle stéréo de 16 s (l'ancienne boucle de 3 s s'entendait se répéter). Fond : bruit rose adouci
        // (pluie lointaine) qui suit des rafales lentes ; par-dessus, des gouttes une à une (petits « tic » de bruit
        // filtré, parfois une goutte qui sonne dans une flaque), plus nombreuses dans les rafales et différentes à gauche
        // et à droite. Les rafales sont des sinus dont la période divise la boucle : raccord sans saut, plus un fondu.
        static AudioClip GenererPluie()
        {
            int n = Frequence * 16, fondu = Frequence / 2, total = n + fondu;
            var r = new System.Random(11);
            float[] env = new float[total];
            double p1 = r.NextDouble() * 6.2832, p2 = r.NextDouble() * 6.2832, p3 = r.NextDouble() * 6.2832;
            for (int k = 0; k < total; k++)
            {
                double t = k / (double)n * 6.2832;
                env[k] = (float)(0.62 + 0.18 * Math.Sin(t + p1) + 0.12 * Math.Sin(3 * t + p2) + 0.08 * Math.Sin(7 * t + p3));
            }
            float[] g = new float[total], d = new float[total];
            for (int c = 0; c < 2; c++)
            {
                float[] s = c == 0 ? g : d;
                float b0 = 0f, b1 = 0f, b2 = 0f, lp = 0f;
                for (int k = 0; k < total; k++)
                {
                    float blanc = (float)(r.NextDouble() * 2.0 - 1.0);
                    b0 = 0.99765f * b0 + blanc * 0.0990460f;
                    b1 = 0.96300f * b1 + blanc * 0.2965164f;
                    b2 = 0.57000f * b2 + blanc * 1.0526913f;
                    float rose = (b0 + b1 + b2 + blanc * 0.1848f) * 0.25f;
                    lp += 0.25f * (rose - lp);
                    s[k] = lp * 0.35f * (0.5f + 0.5f * env[k]);
                }
                double tps = 0.0;
                while (true)
                {
                    float e = env[Math.Min(total - 1, (int)(tps * Frequence))];
                    double taux = 35.0 + 110.0 * e * e;              // gouttes par seconde : 40 à 145
                    tps += -Math.Log(1.0 - r.NextDouble()) / taux;
                    int debut = (int)(tps * Frequence);
                    if (debut >= total) break;
                    double u = r.NextDouble();
                    float amp = (float)(0.04 + 0.32 * u * u * u);       // presque toutes faibles, quelques grosses
                    if (r.NextDouble() < 0.10) GoutteSonnante(s, debut, amp * 0.7f, r);
                    else GoutteTic(s, debut, amp, r);
                }
            }
            float[] data = new float[n * 2];
            double carres = 0.0;
            for (int k = 0; k < n; k++)
            {
                float vg = g[k], vd = d[k];
                if (k < fondu) { float f = k / (float)fondu; vg = vg * f + g[n + k] * (1f - f); vd = vd * f + d[n + k] * (1f - f); }
                data[2 * k] = vg; data[2 * k + 1] = vd;
                carres += vg * vg + vd * vd;
            }
            float rms = (float)Math.Sqrt(carres / (2.0 * n));
            float gain = rms > 1e-6f ? 0.14f / rms : 1f;
            for (int k = 0; k < data.Length; k++)
            {
                float v = data[k] * gain;
                data[k] = v / (1f + 0.5f * Mathf.Abs(v));        // écrête en douceur les plus grosses gouttes
            }
            AudioClip clip = AudioClip.Create("CsrMeteoPluie", n, 2, Frequence, false);
            clip.SetData(data, 0);
            clip.hideFlags = HideFlags.DontSave;
            return clip;
        }

        // goutte sur un toit ou le sol : bref « tic » de bruit filtré (4 à 14 ms), plus ou moins brillant
        static void GoutteTic(float[] s, int debut, float amp, System.Random r)
        {
            int len = (int)(Frequence * (0.004 + 0.010 * r.NextDouble()));
            float tau = len / 3f, coupe = 0.3f + 0.6f * (float)r.NextDouble(), lp = 0f, prec = 0f;
            for (int i = 0; i < len && debut + i < s.Length; i++)
            {
                float blanc = (float)(r.NextDouble() * 2.0 - 1.0);
                lp += coupe * (blanc - lp);
                float aigu = lp - prec; prec = lp;
                s[debut + i] += amp * (0.6f * aigu + 0.4f * lp) * Mathf.Exp(-i / tau);
            }
        }

        // goutte dans une flaque : petite note qui monte (bulle), 20 à 50 ms
        static void GoutteSonnante(float[] s, int debut, float amp, System.Random r)
        {
            float f0 = 900f + 1800f * (float)r.NextDouble();
            int len = (int)(Frequence * (0.02 + 0.03 * r.NextDouble()));
            float tau = len / 4f;
            double ph = 0.0;
            for (int i = 0; i < len && debut + i < s.Length; i++)
            {
                float t = i / (float)Frequence;
                ph += 6.2832 * f0 * (1f + 6f * t) / Frequence;
                float attaque = i < 20 ? i / 20f : 1f;
                s[debut + i] += amp * attaque * (float)Math.Sin(ph) * Mathf.Exp(-i / tau);
            }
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

        // hauteur et volume : 1 pour un éclair au sol, plus bas et plus faible dans les nuages (sourd), plus haut et plus
        // fort pour un impact proche (claquement) ; le repli Wwise ne les distingue pas.
        internal static void Tonnerre(float distance, Vector3 position, float hauteur, float volume)
        {
            float vol = Plugin.VolumeSons.Value * volume * Mathf.Lerp(1f, 0.4f, Mathf.Clamp01((distance - 60f) / 200f));
            if (vol <= 0.001f || Time.timeScale <= 0f) return;
            if (_repli) { TonnerreJeu(position); return; }
            vol = Mathf.Min(1f, vol) * VolumeTonnerre;   // claquement proche (× 1,4) plafonné
            if (_tonnerres[0] == null && !Creer()) { _repli = true; TonnerreJeu(position); return; }
            ControlerEcouteur();
            AudioSource s = _tonnerres[_tonnerreSuivant];
            _tonnerreSuivant = (_tonnerreSuivant + 1) % _tonnerres.Length;
            if (s == null) return;
            s.pitch = (0.85f + 0.3f * (float)_rnd.NextDouble()) * hauteur;
            s.PlayOneShot(_clipTonnerre, vol);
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

        // Souffle d'une rafale (lot B) : sa propre source, pour ne pas changer la hauteur du tonnerre. Joué seulement si
        // l'audio Unity fonctionne (pas de repli Wwise : le paramètre de vent du jeu n'est pas écrit). Renvoie vrai si joué.
        internal static bool Souffle(float pitch, float force)
        {
            float vol = Plugin.VolumeSons.Value * (0.35f + 0.6f * force) * (Meteo.Actuel == Phenomene.Orage ? RafaleOrage : 1f);
            if (_repli || vol <= 0.001f || Time.timeScale <= 0f) return false;
            try
            {
                if (_clipSouffle == null) _clipSouffle = GenererSouffle();
                if (_souffle == null)
                {
                    _souffle = MeteoRendu.Racine.AddComponent<AudioSource>();
                    _souffle.playOnAwake = false;
                    _souffle.loop = false;
                    _souffle.spatialBlend = 0f;
                }
                ControlerEcouteur();
                _souffle.clip = _clipSouffle;
                _souffle.pitch = pitch;
                _souffle.volume = Mathf.Min(1f, vol);
                _souffle.Play();
                return true;
            }
            catch (Exception e) { Meteo.Erreur("souffle", e); return false; }
        }

        // Souffle : bruit filtré par un passe-bande dont la fréquence monte puis redescend (250 → 750 → 350 Hz), avec
        // une enveloppe qui gonfle puis retombe et un léger frémissement, sur 4,5 s, stéréo décalée.
        static AudioClip GenererSouffle()
        {
            int n = (int)(Frequence * DureeSouffle);
            float[] s = new float[n * 2];
            var r = new System.Random(31);
            for (int c = 0; c < 2; c++)
            {
                float bas = 0f, bande = 0f;
                for (int k = 0; k < n; k++)
                {
                    float u = k / (float)n;
                    float fc = 250f + 500f * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.8f)) - 150f * u + 40f * c;
                    float f = 2f * Mathf.Sin(Mathf.PI * fc / Frequence);
                    float blanc = (float)(r.NextDouble() * 2.0 - 1.0);
                    float haut = blanc - bas - 0.6f * bande;
                    bande += f * haut;
                    bas += f * bande;
                    float env = Mathf.Pow(Mathf.Sin(Mathf.PI * u), 1.5f) * (0.85f + 0.15f * Mathf.Sin(u * 37f + c));
                    s[k * 2 + c] = Mathf.Clamp(bande * 0.9f * env, -1f, 1f);
                }
            }
            AudioClip clip = AudioClip.Create("CsrMeteoSouffle", n, 2, Frequence, false);
            clip.SetData(s, 0);
            clip.hideFlags = HideFlags.DontSave;
            return clip;
        }

        internal static void Couper()
        {
            if (_boucle != null) _boucle.Stop();
            for (int k = 0; k < _tonnerres.Length; k++) if (_tonnerres[k] != null) _tonnerres[k].Stop();
            if (_souffle != null) _souffle.Stop();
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

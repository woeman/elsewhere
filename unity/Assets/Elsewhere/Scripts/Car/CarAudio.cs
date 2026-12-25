using System.Collections.Generic;
using UnityEngine;
using Elsewhere.Pale;

namespace Elsewhere.Car
{
    /// <summary>
    /// The Braes' sound, all made in code like audio.js: an engine voice per car (cylinders, waveform,
    /// filter, burble, sub, turbo whistle; the electric saloon hums), tyre squeal, wind with speed, gravel
    /// rumble, and one-shots for thumps, splashes, horns, chimes and the garage lift. Music is a hook: clips
    /// in Resources/Car/Music play in turn and duck the engine a little.
    /// </summary>
    public class CarAudio : MonoBehaviour
    {
        class Voice { public int cyl; public float baseMul = 1; public int wave; public float lp, burble, burbleHz, sub, whistle; public bool electric; }
        static readonly Dictionary<string, Voice> Voices = new Dictionary<string, Voice>
        {
            { "flat4", new Voice { cyl = 4, baseMul = 0.5f, wave = 0, lp = 1500, burble = 0.35f, burbleHz = 0.5f, sub = 0.6f } },
            { "inline4", new Voice { cyl = 4, wave = 0, lp = 2200, burble = 0.1f, burbleHz = 1, sub = 0.3f } },
            { "turbo5", new Voice { cyl = 5, wave = 0, lp = 1900, burble = 0.2f, burbleHz = 0.5f, sub = 0.4f, whistle = 0.06f } },
            { "v12", new Voice { cyl = 12, wave = 0, lp = 4200, burble = 0.05f, burbleHz = 1, sub = 0.2f } },
            { "v8hi", new Voice { cyl = 8, wave = 0, lp = 3200, burble = 0.15f, burbleHz = 0.5f, sub = 0.35f } },
            { "v6", new Voice { cyl = 6, wave = 0, lp = 2400, burble = 0.12f, burbleHz = 0.5f, sub = 0.35f, whistle = 0.03f } },
            { "inline6", new Voice { cyl = 6, wave = 0, lp = 2800, burble = 0.08f, burbleHz = 1, sub = 0.3f } },
            { "electric", new Voice { cyl = 2, baseMul = 6, wave = 2, lp = 6000, burble = 0, burbleHz = 1, sub = 0, electric = true } },
            { "inline4old", new Voice { cyl = 4, wave = 1, lp = 1300, burble = 0.25f, burbleHz = 0.5f, sub = 0.5f } },
            { "v8muscle", new Voice { cyl = 8, wave = 0, lp = 1200, burble = 0.55f, burbleHz = 0.25f, sub = 0.9f } },
        };

        int rate = 48000;
        volatile Voice voice;
        volatile float engF = 50, engLp = 1500, engVol, lfoF = 2, whF = 2000, squealG, squealF = 1100, windG, windF = 500, gravelG;
        float sEngF = 50, sEngLp = 1500, sEngVol, sLfoF = 2, sWhF = 2000, sSquealG, sSquealF = 1100, sWindG, sWindF = 500, sGravelG;
        double p1, p2, p3, pl, pw;
        readonly Biquad engLpF = new Biquad { type = Filt.Low }, squealBp = new Biquad { type = Filt.Band }, windLp = new Biquad { type = Filt.Low }, gravelBp = new Biquad { type = Filt.Band };
        uint seed = 4242;
        AudioSource src, fxSrc, musicSrc;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioClip[] music = new AudioClip[0];
        int musicIdx;
        public float duck = 1;
        bool quiet;

        public static CarAudio Make(Transform parent)
        {
            var go = new GameObject("Braes sound");
            go.transform.SetParent(parent, false);
            go.AddComponent<AudioSource>();
            return go.AddComponent<CarAudio>();
        }

        void Awake()
        {
            rate = AudioSettings.outputSampleRate;
            gravelBp.Set(260, 0.8, 0, rate);
            src = GetComponent<AudioSource>();
            src.playOnAwake = false; src.loop = true; src.spatialBlend = 0; src.volume = 1;
            src.Play();
            fxSrc = ChildAudio.Make(this, "Effects"); fxSrc.playOnAwake = false; fxSrc.spatialBlend = 0;
            musicSrc = ChildAudio.Make(this, "Music"); musicSrc.playOnAwake = false; musicSrc.spatialBlend = 0; musicSrc.volume = 0.6f;
            try { music = Resources.LoadAll<AudioClip>("Car/Music"); } catch { }
            MakeClips();
        }

        public void SetEngine(string soundId) { voice = soundId != null && Voices.TryGetValue(soundId, out var v) ? v : soundId != null ? Voices["inline4"] : null; }

        /// <summary>Every frame. car may be null (garage).</summary>
        public void Tick(CarBody car, bool active)
        {
            if (quiet) return;
            var V = voice;
            float rpm = car != null ? car.rpm : 900;
            if (V != null)
            {
                float f = rpm / 60f * (V.cyl / 2f) * V.baseMul * 0.5f;
                engF = f; lfoF = Mathf.Max(2, f * 0.125f * V.burbleHz); whF = 1800 + rpm * 0.6f;
                float thr = car != null ? car.thr : 0;
                engLp = V.lp * (0.55f + 0.6f * thr) * (0.7f + rpm / 9000f);
                float vol = active ? (V.electric ? 0.05f + 0.25f * thr + rpm / 7300f * 0.1f : 0.16f + 0.22f * thr) : (car == null ? 0.12f : 0);
                engVol = vol * duck;
            }
            else engVol = 0;
            float sp = car != null ? car.speed : 0;
            bool dirt = false;
            if (car != null) foreach (var w in car.wheels) if (w.contact && (w.surface == Surface.Gravel || w.surface == Surface.Grass)) dirt = true;
            squealG = active && car != null ? Mathf.Min(0.35f, car.slip * 0.4f) * (car.grounded > 0 ? 1 : 0) * (dirt ? 0.2f : 1) : 0;
            squealF = 900 + Mathf.Min(600, sp * 8);
            windG = active ? Mathf.Min(0.35f, sp * sp * 0.00004f) : 0;
            windF = 300 + sp * 12;
            gravelG = active && car != null && dirt && car.grounded > 0 ? Mathf.Min(0.4f, sp * 0.012f + car.slip * 0.2f) : 0;
        }

        void Update()
        {
            if (quiet) return;
            musicSrc.volume = 0.6f * Soundscape.MusicLevel;
            if (music.Length > 0 && !musicSrc.isPlaying)
            {
                musicSrc.clip = music[musicIdx % music.Length]; musicIdx++;
                musicSrc.Play();
                duck = 0.6f;
            }
        }

        public void Play(string name, float volume = 1)
        {
            if (quiet || !clips.TryGetValue(name, out var c)) return;
            fxSrc.PlayOneShot(c, volume);
        }

        public void Horn(string bay) => Play(bay == "vintage" ? "horn-vintage" : bay == "super" ? "horn-super" : "horn");
        public void Thump(float strength) => Play("thump", Mathf.Min(1, 0.4f * strength) / 0.4f * 0.6f);

        public void Quiet()
        {
            quiet = true; voice = null; engVol = squealG = windG = gravelG = 0;
            if (musicSrc) musicSrc.Stop();
            if (src) src.volume = 0;
        }

        float Noise() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / 8388608f - 1f; }

        static float Wave(int kind, double ph)
        {
            float p = (float)(ph - System.Math.Floor(ph));
            switch (kind)
            {
                case 1: return p < 0.5f ? 1 : -1;
                case 2: return Mathf.Sin(p * Mathf.PI * 2);
                default: return 2 * p - 1;
            }
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            var V = voice;
            float k1 = 1 - Mathf.Exp(-1f / (0.03f * rate)), k2 = 1 - Mathf.Exp(-1f / (0.06f * rate)), k3 = 1 - Mathf.Exp(-1f / (0.1f * rate));
            int n = data.Length / channels;
            // filters move once per block
            sEngLp += (engLp - sEngLp) * Mathf.Min(1, k2 * n); engLpF.Set(Mathf.Max(80, sEngLp), 1.5, 0, rate);
            sSquealF += (squealF - sSquealF) * Mathf.Min(1, k2 * n); squealBp.Set(sSquealF, 7, 0, rate);
            sWindF += (windF - sWindF) * Mathf.Min(1, k3 * n); windLp.Set(sWindF, 0.5, 0, rate);
            for (int i = 0; i < data.Length; i += channels)
            {
                sEngF += (engF - sEngF) * k1; sLfoF += (lfoF - sLfoF) * k2; sWhF += (whF - sWhF) * k2;
                sEngVol += (engVol - sEngVol) * k2; sSquealG += (squealG - sSquealG) * k2; sWindG += (windG - sWindG) * k3; sGravelG += (gravelG - sGravelG) * k2;
                float s = 0;
                if (V != null || sEngVol > 0.0005f)
                {
                    var v = V ?? Voices["inline4"];
                    p1 += sEngF / rate; p2 += sEngF * (v.electric ? 1.5f : 0.5f) / rate; p3 += sEngF * 0.5f / rate; pl += sLfoF / rate; pw += sWhF / rate;
                    float e = Wave(v.wave, p1) * 0.5f + Wave(v.electric ? 2 : 1, p2) * 0.18f + Mathf.Sin((float)(p3 % 1.0) * Mathf.PI * 2) * v.sub * 0.6f;
                    float lfo = 1 - 4 * Mathf.Abs((float)(pl % 1.0) - 0.5f);
                    e = engLpF.Run(e) * (1 + lfo * v.burble * 0.5f);
                    if (v.whistle > 0) e += Mathf.Sin((float)(pw % 1.0) * Mathf.PI * 2) * v.whistle;
                    s += e * sEngVol;
                }
                s += squealBp.Run(Noise()) * sSquealG * 2.5f;
                s += windLp.Run(Noise()) * sWindG;
                s += gravelBp.Run(Noise()) * sGravelG * 1.6f;
                s *= 0.5f;
                for (int c = 0; c < channels; c++) data[i + c] += s;
            }
            if (p1 > 1e6) { p1 %= 1; p2 %= 1; p3 %= 1; pl %= 1; pw %= 1; }
        }

        // ---- One-shots -----------------------------------------------------------------------------
        void MakeClips()
        {
            var lp = new Biquad(Filt.Low, 220, 0.707, 0, rate);
            clips["thump"] = Clip(0.4f, t => lp.Run(Noise()) * 0.4f * Mathf.Exp(-t / 0.35f * 6.9f) * 2.5f);
            var bp = new Biquad(Filt.Band, 700, 0.6, 0, rate);
            clips["splash"] = Clip(1.3f, t => bp.Run(Noise()) * 0.6f * Mathf.Exp(-t / 1.2f * 6.9f) * 2f);
            clips["horn"] = Horn(415, 523);
            clips["horn-vintage"] = Horn(349, 440);
            clips["horn-super"] = Horn(494, 587);
            clips["chime-up"] = Chime(new[] { 523f, 659f, 784f });
            clips["chime-down"] = Chime(new[] { 784f, 659f });
            var lf = new Biquad(Filt.Low, 300, 0.707, 0, rate);
            double ph = 0;
            clips["lift"] = Clip(1.3f, t =>
            {
                ph += Mathf.Lerp(70, 95, Mathf.Clamp01(t / 1.1f)) / rate;
                float env = t < 0.1f ? t / 0.1f * 0.08f : Mathf.Lerp(0.08f, 0, Mathf.Clamp01((t - 0.1f) / 1.1f));
                return lf.Run(2 * (float)(ph % 1.0) - 1) * env * 3;
            });
        }

        AudioClip Horn(float a, float b)
        {
            var f = new Biquad(Filt.Low, 1800, 0.707, 0, rate);
            return Clip(0.5f, t =>
            {
                float env = t < 0.02f ? t / 0.02f : t < 0.38f ? 1 : Mathf.Max(0, 1 - (t - 0.38f) / 0.07f);
                float s = (Mathf.Repeat(a * t, 1) < 0.5f ? 1 : -1) + (Mathf.Repeat(b * t, 1) < 0.5f ? 1 : -1);
                return f.Run(s) * 0.09f * env * 2;
            });
        }

        AudioClip Chime(float[] notes) => Clip(0.8f + notes.Length * 0.07f, t =>
        {
            float s = 0;
            for (int i = 0; i < notes.Length; i++)
            {
                float tt = t - i * 0.07f; if (tt < 0) continue;
                float env = tt < 0.01f ? tt / 0.01f * 0.08f : 0.08f * Mathf.Exp(-(tt - 0.01f) / 0.5f * 4.4f);
                s += (1 - 4 * Mathf.Abs(Mathf.Repeat(notes[i] * tt, 1) - 0.5f)) * env;
            }
            return s * 2;
        });

        AudioClip Clip(float seconds, System.Func<float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * rate);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)rate), -1, 1);
            var c = AudioClip.Create("Braes sound", n, 1, rate, false);
            c.SetData(d, 0);
            return c;
        }
    }
}

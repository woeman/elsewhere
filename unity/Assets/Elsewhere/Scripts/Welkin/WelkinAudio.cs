using System.Collections.Generic;
using UnityEngine;
using Elsewhere.Pale;

namespace Elsewhere.Welkin
{
    /// <summary>
    /// The Welkin's sound, all made in code: wind that rises with speed, muffles in the grey and falls to
    /// near silence above the Fleece; a whoosh on each downstroke; and the dragon's roar. Music is a hook:
    /// clips in Resources/Welkin/Music named with a zone (sea, cloud, above, edge) crossfade as you climb,
    /// and one clip on its own simply plays throughout. Music is muffled inside cloud.
    /// </summary>
    public class WelkinAudio : MonoBehaviour
    {
        // Set on the main thread, read on the audio thread.
        volatile float windGain, windFreq = 600f, windLow = 4000f;
        volatile int whooshes; volatile float whooshPower;
        int rate = 48000;
        readonly Biquad bp = new Biquad { type = Filt.Band }, lp = new Biquad { type = Filt.Low };
        readonly Biquad wlp = new Biquad { type = Filt.Low };
        float brown, gSm, whooshEnv, whooshAge = 9f, whooshP;
        uint seed = 12345;
        AudioSource src, roarSrc;
        AudioLowPassFilter musicLow;
        readonly Dictionary<string, AudioSource> stems = new Dictionary<string, AudioSource>();
        AudioClip roarClip;
        string zone = "sea";

        public static WelkinAudio Make(Transform parent)
        {
            var go = new GameObject("Welkin sound");
            go.transform.SetParent(parent, false);
            go.AddComponent<AudioSource>();
            return go.AddComponent<WelkinAudio>();
        }

        void Awake()
        {
            rate = AudioSettings.outputSampleRate;
            src = GetComponent<AudioSource>();
            src.playOnAwake = false; src.loop = true; src.spatialBlend = 0; src.volume = 1;
            src.Play();   // no clip: OnAudioFilterRead makes the wind
            roarSrc = ChildAudio.Make(this, "Roar");
            roarSrc.playOnAwake = false; roarSrc.spatialBlend = 0; roarSrc.volume = 0.9f;
            roarClip = MakeRoar(rate);

            // Music: one child with a low-pass for the grey, one source per stem.
            var mus = new GameObject("Welkin music");
            mus.transform.SetParent(transform, false);
            AudioClip[] found = new AudioClip[0];
            try { found = Resources.LoadAll<AudioClip>("Welkin/Music"); } catch { }
            foreach (var c in found)
            {
                string n = c.name.ToLowerInvariant(), key = n.Contains("sea") ? "sea" : n.Contains("cloud") ? "cloud" : n.Contains("above") ? "above" : n.Contains("edge") ? "edge" : "all";
                if (stems.ContainsKey(key)) continue;
                var s = mus.AddComponent<AudioSource>();
                s.clip = c; s.loop = true; s.playOnAwake = false; s.spatialBlend = 0; s.volume = key == "all" || key == zone ? 0.8f : 0f;
                stems[key] = s;
            }
            if (stems.Count > 0) musicLow = mus.AddComponent<AudioLowPassFilter>();
        }

        /// <summary>All the stems start on the same sample: they are one piece at four heights.</summary>
        public void StartMusic() { double at = AudioSettings.dspTime + 0.25; foreach (var s in stems.Values) if (!s.isPlaying) s.PlayScheduled(at); }
        public void Zone(string z) { zone = z; }
        public void Whoosh(float power) { whooshPower = power; whooshes++; }
        public void Roar() { if (roarClip) roarSrc.PlayOneShot(roarClip); }

        /// <summary>Each frame: speed in m/s, how deep in cloud (0..1), how far above the deck (0..1).</summary>
        public void Tick(float speed, float inCloud, float aboveDeck)
        {
            float hush = 1 - aboveDeck * 0.7f;
            windGain = Mathf.Min(0.9f, (0.05f + speed / 90f) * hush * (1 + inCloud * 0.4f)) * 0.6f;
            windFreq = 220 + speed * 14;
            windLow = inCloud > 0.3f ? 700 : 4000;
            if (musicLow) musicLow.cutoffFrequency = Mathf.Lerp(musicLow.cutoffFrequency, inCloud > 0.3f ? 900 : 18000, Time.deltaTime * 1.5f);
            if (stems.Count > 1)
                foreach (var kv in stems)
                    kv.Value.volume = Mathf.MoveTowards(kv.Value.volume, (kv.Key == zone ? 0.8f : 0f) * Soundscape.MusicLevel, Time.deltaTime * 0.6f);
        }

        public void Quiet() { windGain = 0; foreach (var s in stems.Values) s.Stop(); }

        float Rand() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return seed / 4294967296f * 2f - 1f; }

        int seenWhooshes;
        void OnAudioFilterRead(float[] data, int channels)
        {
            bp.Set(windFreq, 0.6, 0, rate);
            lp.Set(windLow, 0.707, 0, rate);
            if (whooshes != seenWhooshes) { seenWhooshes = whooshes; whooshAge = 0; whooshP = whooshPower; wlp.Set(380 + whooshP * 300, 0.707, 0, rate); }
            float g = windGain;
            int frames = data.Length / channels;
            float dt = 1f / rate;
            for (int i = 0; i < frames; i++)
            {
                float w = Rand();
                brown = (brown + 0.02f * w) / 1.02f;
                gSm += (g - gSm) * 0.0002f;
                float wind = lp.Run(bp.Run(brown * 3.5f)) * gSm;
                // A whoosh: a soft noise swell on the downstroke.
                float wh = 0;
                if (whooshAge < 0.6f)
                {
                    float env = whooshAge < 0.08f ? whooshAge / 0.08f : Mathf.Exp(-(whooshAge - 0.08f) * 12f);
                    wh = wlp.Run(Rand()) * env * 0.25f * whooshP;
                    whooshAge += dt;
                }
                float o = wind + wh;
                for (int c = 0; c < channels; c++) data[i * channels + c] = o;
            }
        }

        /// <summary>The roar, rendered once: three falling, growling saws and a breathy hiss through a sweeping low-pass.</summary>
        static AudioClip MakeRoar(int sr)
        {
            int n = (int)(sr * 2.1f);
            var d = new float[n];
            var f = new Biquad { type = Filt.Low };
            var nf = new Biquad(Filt.Band, 900, 0.707, 0, sr);
            var freqs = new[] { (72.0, 0.0), (108.0, 7.0), (55.0, -5.0) };
            var ph = new double[3];
            uint s = 777;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)sr;
                float env = t < 0.15 ? (float)(t / 0.15) * 0.5f : 0.5f * Mathf.Exp(-(float)(t - 0.15) * 3.6f);
                double cut = t < 0.4 ? 500 + (1400 - 500) * t / 0.4 : 1400 + (300 - 1400) * (t - 0.4) / 1.6;
                if (i % 64 == 0) f.Set(cut, 0.707, 0, sr);
                float x = 0;
                for (int k = 0; k < 3; k++)
                {
                    var (fr, det) = freqs[k];
                    double hz = fr * 1.3 * System.Math.Pow(1 / 1.3, System.Math.Min(1, t / 1.6)) * System.Math.Pow(2, det * 10 / 1200.0);
                    hz += System.Math.Sin(t * 23 * System.Math.PI * 2) * 9;   // the growl
                    ph[k] += hz / sr; ph[k] -= System.Math.Floor(ph[k]);
                    x += (float)(ph[k] * 2 - 1) * 0.33f;
                }
                s ^= s << 13; s ^= s >> 17; s ^= s << 5;
                x += nf.Run(s / 4294967296f * 2f - 1f) * 0.35f;
                d[i] = Mathf.Clamp(f.Run(x) * env * 1.6f, -1f, 1f);
            }
            var clip = AudioClip.Create("Dragon roar", n, 1, sr, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}

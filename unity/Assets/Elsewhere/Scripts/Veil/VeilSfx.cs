using UnityEngine;
using Elsewhere.Pale;

namespace Elsewhere.Veil
{
    /// <summary>
    /// The Rebethan's own sounds, ported from makeSfx in preview/space-ascent/main.js: an engine rumble
    /// (brown noise through a low-pass that opens with thrust), the wind (white noise through a band-pass
    /// that rises with speed and thins with altitude), a frame rattle, and the little chimes at each layer.
    /// All made at the sample level, like the radio, so nothing needs a sound file.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class VeilSfx : MonoBehaviour
    {
        int rate = 48000;
        AudioSource src;
        Biquad rumbleF, windF, rattleF;
        // targets (main thread) and smoothed values (audio thread)
        volatile float tRumbleF = 90, tRumble, tWindF = 300, tWind, tRattle;
        float sRumbleF = 90, sRumble, sWindF = 300, sWind, sRattle, brown;
        volatile bool quiet;
        uint seed = 0x9e3779b9;

        // chimes: a fixed pool of sine voices
        struct Voice { public float f, ph; public double start; public bool live; }
        readonly Voice[] chimes = new Voice[24];
        readonly object chimeLock = new object();
        double now;   // in samples, audio thread

        public static VeilSfx Make(Transform parent)
        {
            var go = new GameObject("Rebethan sounds"); go.transform.SetParent(parent, false);
            go.AddComponent<AudioSource>();
            return go.AddComponent<VeilSfx>();
        }

        void Awake()
        {
            rate = AudioSettings.outputSampleRate;
            rumbleF = new Biquad(Filt.Low, 120, 0.7, 0, rate);
            windF = new Biquad(Filt.Band, 600, 0.5, 0, rate);
            rattleF = new Biquad(Filt.Band, 90, 3, 0, rate);
            src = GetComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 0; src.volume = 1;
            src.clip = AudioClip.Create("Rebethan carrier", rate, 1, rate, false);
            src.loop = true; src.Play();
        }

        /// <summary>Per frame, as sfx.update in the web version.</summary>
        public void Set(float thr, float boost, float speed, float density, float rattle, float cloud, float space)
        {
            tRumbleF = 90 + thr * 260 + boost * 300;
            tRumble = (0.06f + thr * 0.32f + boost * 0.2f) * (1 - space * 0.6f);
            tWindF = 300 + Mathf.Min(speed, 900) * 2.2f;
            tWind = Mathf.Min(1, speed / 500) * Mathf.Min(1, density * 1.6f) * 0.22f + cloud * 0.15f;
            tRattle = rattle * 0.5f;
        }

        /// <summary>A rising run of notes (MIDI numbers), 0.12 s apart.</summary>
        public void Chime(params int[] notes)
        {
            lock (chimeLock)
            {
                for (int n = 0; n < notes.Length; n++)
                    for (int i = 0; i < chimes.Length; i++)
                        if (!chimes[i].live)
                        {
                            chimes[i] = new Voice { f = 440 * Mathf.Pow(2, (notes[n] - 69) / 12f), start = now + 0.06 * rate + n * 0.12 * rate, live = true };
                            break;
                        }
            }
        }

        public void Quiet() { quiet = true; tRumble = tWind = tRattle = 0; if (src) src.Stop(); }

        float Rand() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return seed / 4294967296f * 2 - 1; }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (quiet) { System.Array.Clear(data, 0, data.Length); return; }
            int frames = data.Length / channels;
            // ease toward the targets like setTargetAtTime (0.1 s, the rattle 0.05 s), once per block
            float blk = frames / (float)rate;
            float k1 = 1 - Mathf.Exp(-blk / 0.1f), k2 = 1 - Mathf.Exp(-blk / 0.05f);
            sRumbleF += (tRumbleF - sRumbleF) * k1; sWindF += (tWindF - sWindF) * k1;
            float r0 = sRumble, w0 = sWind, a0 = sRattle;
            sRumble += (tRumble - sRumble) * k1; sWind += (tWind - sWind) * k1; sRattle += (tRattle - sRattle) * k2;
            rumbleF.Set(sRumbleF, 0.7, 0, rate); windF.Set(sWindF, 0.5, 0, rate);
            float tau = 0.9f * rate, ramp = 0.01f * rate;
            lock (chimeLock)
            {
                for (int i = 0; i < frames; i++)
                {
                    float u = (i + 1) / (float)frames;
                    brown = (brown + 0.02f * Rand()) / 1.02f;
                    float s = rumbleF.Run(brown * 3.5f) * Mathf.Lerp(r0, sRumble, u)
                            + windF.Run(Rand()) * Mathf.Lerp(w0, sWind, u)
                            + rattleF.Run(Rand()) * Mathf.Lerp(a0, sRattle, u);
                    double tNow = now + i;
                    for (int c = 0; c < chimes.Length; c++)
                    {
                        if (!chimes[c].live) continue;
                        double age = tNow - chimes[c].start;
                        if (age < 0) continue;
                        if (age > 5 * rate) { chimes[c].live = false; continue; }
                        float env = age < ramp ? (float)(age / ramp) * 0.06f : age < 2 * ramp ? 0.06f : 0.06f * Mathf.Exp(-(float)(age - 2 * ramp) / tau);
                        chimes[c].ph += chimes[c].f / rate; if (chimes[c].ph > 1) chimes[c].ph -= 1;
                        s += Mathf.Sin(chimes[c].ph * Mathf.PI * 2) * env;
                    }
                    s *= 0.9f;
                    for (int ch = 0; ch < channels; ch++) data[i * channels + ch] = s;
                }
                now += frames;
            }
        }
    }
}

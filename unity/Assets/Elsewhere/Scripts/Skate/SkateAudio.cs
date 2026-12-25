using System.Collections.Generic;
using UnityEngine;
using Elsewhere.Pale;

namespace Elsewhere.Skate
{
    /// <summary>
    /// The skate planets' sound, all made in code (no files), like the web preview's audio.js: wheels that
    /// roll louder and brighter with speed, a grind hiss on rails, the void's low drone, and short blips for
    /// pops, landings, bails, flips, banked combos, the Gyre leap and menu moves. Music is a hook: any clips
    /// in Resources/Skate/Music play in turn, under the drone.
    /// </summary>
    public class SkateAudio : MonoBehaviour
    {
        volatile float rollGain, rollFreq = 220, grindGain;
        float rollSm, grindSm, droneGain;
        int rate = 48000;
        readonly Biquad rollF = new Biquad { type = Filt.Band }, grindF = new Biquad { type = Filt.Band }, droneLp = new Biquad { type = Filt.Low };
        uint seed = 777;
        readonly double[] ph = new double[4], lfo = new double[4];
        static readonly float[] DroneHz = { 55f, 82.4f, 110.3f, 164.8f };
        AudioSource src, blipSrc, musicSrc;
        readonly Dictionary<string, AudioClip> blips = new Dictionary<string, AudioClip>();
        AudioClip[] music = new AudioClip[0];
        int musicIdx;
        bool quiet;
        /// <summary>How loud the space drone settles (0.5 on the Orrery). Skate Lab sets 0: concrete, not space.</summary>
        public float droneLevel = 0.5f;

        public static SkateAudio Make(Transform parent)
        {
            var go = new GameObject("Skate sound");
            go.transform.SetParent(parent, false);
            go.AddComponent<AudioSource>();
            return go.AddComponent<SkateAudio>();
        }

        void Awake()
        {
            rate = AudioSettings.outputSampleRate;
            rollF.Set(220, 0.8, 0, rate);
            grindF.Set(2600, 6, 0, rate);
            droneLp.Set(420, 0.707, 0, rate);
            src = GetComponent<AudioSource>();
            src.playOnAwake = false; src.loop = true; src.spatialBlend = 0; src.volume = 1;
            src.Play();
            blipSrc = ChildAudio.Make(this, "Blips");
            blipSrc.playOnAwake = false; blipSrc.spatialBlend = 0; blipSrc.volume = 0.8f;
            musicSrc = ChildAudio.Make(this, "Music");
            musicSrc.playOnAwake = false; musicSrc.spatialBlend = 0; musicSrc.volume = 0.55f;
            try { music = Resources.LoadAll<AudioClip>("Skate/Music"); } catch { }
            MakeBlips();
        }

        void Update()
        {
            if (quiet) return;
            droneGain = Mathf.MoveTowards(droneGain, droneLevel, Time.unscaledDeltaTime / 3f * 0.5f);
            musicSrc.volume = 0.55f * Soundscape.MusicLevel;
            if (music.Length > 0 && !musicSrc.isPlaying)
            {
                musicSrc.clip = music[musicIdx % music.Length]; musicIdx++;
                musicSrc.Play();
            }
        }

        /// <summary>Every frame from the game: speed (m/s), on the ground, on a rail.</summary>
        public void Tick(float speed, bool grounded, bool grinding)
        {
            rollFreq = 220 + speed * 32;
            rollGain = grounded ? Mathf.Min(0.32f, speed * 0.018f) : 0;
            grindGain = grinding ? 0.12f + Mathf.Min(0.12f, speed * 0.008f) : 0;
        }

        public void Blip(string type)
        {
            if (quiet || !blips.TryGetValue(type, out var c)) return;
            blipSrc.PlayOneShot(c);
        }

        public void Quiet()
        {
            quiet = true; rollGain = grindGain = 0; droneGain = 0;
            if (musicSrc) musicSrc.Stop();
            if (src) src.volume = 0;
        }

        float Noise() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / 8388608f - 1f; }

        void OnAudioFilterRead(float[] data, int channels)
        {
            float rf = rollFreq, rg = rollGain, gg = grindGain, dg = droneGain;
            rollF.Set(rf, 0.8, 0, rate);
            double dt = 1.0 / rate;
            for (int i = 0; i < data.Length; i += channels)
            {
                rollSm += (rg - rollSm) * 0.0006f;
                grindSm += (gg - grindSm) * 0.0008f;
                float n = Noise();
                float s = rollF.Run(n) * rollSm * 2.2f + grindF.Run(Noise()) * grindSm * 3f;
                float dr = 0;
                for (int k = 0; k < 4; k++)
                {
                    double detune = System.Math.Pow(2, (k - 1.5) * 7 / 1200.0);
                    ph[k] += DroneHz[k] * detune * dt; if (ph[k] > 1) ph[k] -= 1;
                    lfo[k] += (0.05 + k * 0.03) * dt; if (lfo[k] > 1) lfo[k] -= 1;
                    float p = (float)ph[k];
                    float wave = k % 2 == 1 ? 2 * p - 1 : 1 - 4 * Mathf.Abs(p - 0.5f);   // saw / triangle
                    float g = 0.11f / (k + 1) + 0.05f / (k + 1) * Mathf.Sin((float)lfo[k] * Mathf.PI * 2);
                    dr += wave * g;
                }
                s += droneLp.Run(dr) * dg;
                s *= 0.55f;
                for (int c = 0; c < channels; c++) data[i + c] += s;
            }
        }

        // ---- Blips ---------------------------------------------------------------------------------
        void MakeBlips()
        {
            blips["pop"] = Thump(180, 0.16f, 0.5f, 1800);
            blips["land"] = Thump(110, 0.16f, 0.7f, 600);
            blips["bail"] = Thump(110, 0.4f, 0.7f, 600);
            blips["flip"] = Clip("flip", 0.3f, (t, st) => Tri(Sweep(520, 980, 0.12f, t, ref st.p0)) * Env(t, 0.01f, 0.12f) * 0.12f);
            blips["select"] = Clip("select", 0.15f, (t, st) => Tri(Sweep(880, 880, 1, t, ref st.p0)) * Env(t, 0.005f, 0.08f) * 0.08f);
            blips["bank"] = Clip("bank", 1.3f, (t, st) =>
            {
                float s = 0; float[] f = { 523.25f, 659.25f, 783.99f };
                for (int i = 0; i < 3; i++) { float tt = t - i * 0.06f; if (tt > 0) s += Mathf.Sin(2 * Mathf.PI * f[i] * tt) * Env(tt, 0.02f, 0.8f) * 0.12f; }
                return s;
            });
            var bp = new Biquad { type = Filt.Band };
            blips["gyre"] = Clip("gyre", 3.5f, (t, st) =>
            {
                float fq = t < 1.4f ? Mathf.Lerp(200, 3200, Mathf.Pow(t / 1.4f, 2)) : Mathf.Lerp(3200, 300, Mathf.Clamp01((t - 1.4f) / 1.6f));
                bp.Set(fq, 3, 0, rate);
                float s = bp.Run(Noise()) * Env(t, 0.5f, 2.6f) * 0.5f * 3f;
                s += Mathf.Sin((float)st.Phase(Mathf.Lerp(110, 440, Mathf.Clamp01(t / 2.5f)), rate) * Mathf.PI * 2) * Env(t, 0.3f, 2.4f) * 0.18f;
                return s;
            });
        }

        class St { public float p0; double ph; public double Phase(float hz, int rate) { ph += hz / rate; return ph; } }

        static float Env(float t, float a, float d) => t < a ? t / a : Mathf.Exp(-(t - a) / d * 4.6f);
        static float Tri(float p) => 1 - 4 * Mathf.Abs(Mathf.Repeat(p, 1) - 0.5f);
        float Sweep(float f0, float f1, float dur, float t, ref float phase)
        {
            float f = f0 * Mathf.Pow(f1 / f0, Mathf.Clamp01(t / dur));
            phase += f / rate;
            return phase;
        }

        AudioClip Thump(float f0, float decay, float peak, float hp)
        {
            var hi = new Biquad(Filt.High, hp, 0.707, 0, rate);
            return Clip("thump", decay + 0.3f, (t, st) =>
            {
                float f = f0 * Mathf.Pow(40f / f0, Mathf.Clamp01(t / 0.15f));
                st.p0 += f / rate;
                float s = Mathf.Sin(st.p0 * Mathf.PI * 2) * Env(t, 0.004f, decay) * peak;
                if (t < 0.2f) s += hi.Run(Noise()) * Env(t, 0.002f, 0.06f) * 0.4f;
                return s;
            });
        }

        AudioClip Clip(string name, float seconds, System.Func<float, St, float> f)
        {
            int n = Mathf.CeilToInt(seconds * rate);
            var d = new float[n];
            var st = new St();
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)rate, st), -1, 1);
            var c = AudioClip.Create("Skate " + name, n, 1, rate, false);
            c.SetData(d, 0);
            return c;
        }
    }
}

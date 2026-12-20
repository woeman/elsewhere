using System;
using System.Collections.Generic;
using UnityEngine;
using Elsewhere.Pale;

namespace Elsewhere.Fray
{
    /// <summary>
    /// The Fray's sound, all made in code like sfx.js: beds of battle din, wind and water; clangs; hoofbeats
    /// in the rhythm of each gait (four-beat walk, two-beat trot, three-beat canter, four-beat gallop); and
    /// one-shots for the spells, volleys, thuds, the horse and the portal. Swap any one-shot by dropping a
    /// clip of the same name in Resources/Fray/Sfx (fireball, boom, thunder, gale, hearten, volley, thud,
    /// neigh, roar, portal, hoof, hoof-water, clang).
    /// </summary>
    public class FrayAudio : MonoBehaviour
    {
        int rate = 48000;
        volatile float dinG, windG, windF = 380, waterG;
        float sDin, sWind, sWindF = 380, sWater;
        readonly Biquad dinBp = new Biquad { type = Filt.Band }, windLp = new Biquad { type = Filt.Low }, waterHp = new Biquad { type = Filt.High };
        uint seed = 777;
        AudioSource bed, fxSrc;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, AudioClip[]> variants = new Dictionary<string, AudioClip[]>();
        float clangT, hoofT;
        bool quiet;
        System.Random rnd = new System.Random(5);

        public static FrayAudio Make(Transform parent)
        {
            var go = new GameObject("Fray sound");
            go.transform.SetParent(parent, false);
            go.AddComponent<AudioSource>();
            return go.AddComponent<FrayAudio>();
        }

        void Awake()
        {
            rate = AudioSettings.outputSampleRate;
            dinBp.Set(500, 0.8, 0, rate); waterHp.Set(1600, 0.7, 0, rate); windLp.Set(380, 0.5, 0, rate);
            bed = GetComponent<AudioSource>(); bed.playOnAwake = false; bed.loop = true; bed.spatialBlend = 0; bed.Play();
            fxSrc = gameObject.AddComponent<AudioSource>(); fxSrc.playOnAwake = false; fxSrc.spatialBlend = 0;
            MakeClips();
            foreach (var c in Resources.LoadAll<AudioClip>("Fray/Sfx")) clips[c.name] = c;   // recorded sounds win
        }

        float R() => (float)rnd.NextDouble();

        /// <summary>Per frame: fighting nearby (0..1), wind (0..1), the horse's gait and speed, splashing.</summary>
        public void Tick(float dt, float fight, float windAmt, int gait, float speed, bool inWater)
        {
            if (quiet) return;
            dinG = fight * 0.32f;
            windG = 0.03f + windAmt * 0.12f + Mathf.Min(1, speed / 16) * 0.1f;
            windF = 300 + speed * 40;
            waterG = inWater && speed > 1 ? 0.12f : 0;
            clangT -= dt;
            if (fight > 0.05f && clangT <= 0)
            {
                clangT = 0.04f + R() * 0.25f / fight;
                Play(Pick("clang"), 0.03f * fight / 0.04f, 0.8f + R() * 0.6f);
            }
            if (speed > 0.3f)
            {
                float[] pattern = gait >= 4 ? Gallop : gait == 3 ? Canter : gait == 2 ? Trot : Walk;
                float cycle = gait >= 4 ? 0.42f - Mathf.Min(0.1f, (speed - 12) * 0.01f) : gait == 3 ? 0.6f : gait == 2 ? 0.62f : 1f;
                float prev = hoofT % 1; hoofT += dt / cycle; float ph = hoofT % 1;
                foreach (var p in pattern)
                    if ((prev <= p && ph > p) || (prev > ph && (p > prev || p <= ph)))
                    {
                        float v = 0.15f + Mathf.Min(0.25f, speed * 0.015f);
                        Play(inWater ? "hoof-water" : Pick("hoof"), v * 2.2f, 0.9f + R() * 0.2f);
                    }
            }
        }
        static readonly float[] Gallop = { 0, 0.09f, 0.2f, 0.27f }, Canter = { 0, 0.14f, 0.22f }, Trot = { 0, 0.5f }, Walk = { 0, 0.25f, 0.5f, 0.75f };

        string Pick(string name) => variants.TryGetValue(name, out var v) && !clips.ContainsKey(name) ? name + rnd.Next(v.Length) : name;

        public void Play(string name, float volume = 1, float pitch = 1)
        {
            if (quiet || !clips.TryGetValue(name, out var c)) return;
            // PlayOneShot can't pitch per shot: hoofs and clangs come in pre-pitched variants instead
            fxSrc.PlayOneShot(c, Mathf.Clamp(volume, 0, 1.5f));
        }

        public void Fireball() => Play("fireball");
        public void Boom(float dist) => Play("boom", Mathf.Min(1, 30 / (dist + 10)));
        public void Thunder(float dist) => Play("thunder", Mathf.Min(1, 50 / (dist + 20)));
        public void Gale() => Play("gale");
        public void Hearten() => Play("hearten");
        public void Volley(float dist) => Play("volley", Mathf.Min(0.5f, 40 / (dist + 20)) / 0.5f);
        public void Thud() => Play("thud");
        public void Neigh() => Play("neigh");
        public void Roar(float vel = 0.3f) => Play("roar", vel / 0.3f * 0.6f);
        public void Portal() => Play("portal");

        public void Quiet() { quiet = true; dinG = windG = waterG = 0; if (bed) bed.volume = 0; }

        float Noise() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / 8388608f - 1f; }

        void OnAudioFilterRead(float[] data, int channels)
        {
            int n = data.Length / channels;
            float k = 1 - Mathf.Exp(-1f / (0.4f * rate));
            sWindF += (windF - sWindF) * Mathf.Min(1, k * n); windLp.Set(Mathf.Max(60, sWindF), 0.5, 0, rate);
            for (int i = 0; i < data.Length; i += channels)
            {
                sDin += (dinG - sDin) * k; sWind += (windG - sWind) * k; sWater += (waterG - sWater) * k * 2;
                float s = dinBp.Run(Noise()) * sDin * 1.6f + windLp.Run(Noise()) * sWind + waterHp.Run(Noise()) * sWater;
                for (int c = 0; c < channels; c++) data[i + c] += s * 0.7f;
            }
        }

        // ---- One-shots, as sfx.js draws them -------------------------------------------------------
        class Burst { public float t0, dur, vel; public Biquad f; }
        void MakeClips()
        {
            for (int v = 0; v < 4; v++)
            {
                float pitch = 0.9f + v * 0.07f;
                var bp = new Biquad(Filt.Band, (260 + v * 25) * pitch, 2.2, 0, rate);
                double ph = 0;
                clips["hoof" + v] = Clip(0.12f, t =>
                {
                    float f = Mathf.Lerp(120, 60, t / 0.07f) * pitch; ph += f / rate;
                    return bp.Run(Noise()) * 1.6f * Decay(t, 0.09f) + Mathf.Sin((float)(ph % 1.0) * Mathf.PI * 2) * 0.6f * Decay(t, 0.07f);
                });
                double cph = 0; float cf = 1800 + v * 650;
                clips["clang" + v] = Clip(0.3f, t => { cph += cf * (1 - 0.03f * t / 0.27f) / rate; return Tri(cph) * Decay(t, 0.12f + v * 0.05f); });
            }
            variants["hoof"] = new AudioClip[4]; variants["clang"] = new AudioClip[4];
            var wb = new Biquad(Filt.Band, 1200, 0.8, 0, rate);
            clips["hoof-water"] = Clip(0.16f, t => wb.Run(Noise()) * 0.8f * Decay(t, 0.15f));

            var fl = new Biquad(Filt.Low, 600, 0.5, 0, rate); double fph = 0;
            clips["fireball"] = Clip(0.55f, t => { fph += Mathf.Lerp(300, 900, t / 0.3f) / rate; return fl.Run(Noise()) * 0.25f * Decay(t, 0.5f) + Saw(fph) * 0.06f * Decay(t, 0.3f); });
            var bl = new Biquad(Filt.Low, 180, 0.6, 0, rate); double bph = 0;
            clips["boom"] = Clip(1.5f, t => { bph += Mathf.Lerp(90, 30, Mathf.Clamp01(t / 0.9f)) / rate; return bl.Run(Noise()) * 0.9f * 1.6f * Decay(t, 1.4f) + Mathf.Sin((float)(bph % 1.0) * Mathf.PI * 2) * 0.6f * Decay(t, 0.9f); });
            // thunder: a crack and six rolling lowpassed bursts
            var crack = new Biquad(Filt.High, 4000, 0.4, 0, rate);
            var rolls = new List<Burst>();
            for (int i = 0; i < 6; i++) rolls.Add(new Burst { t0 = 0.08f + i * 0.22f + R() * 0.1f, dur = 1.6f, vel = 0.5f * (1 - i / 7f), f = new Biquad(Filt.Low, 120 + R() * 100, 0.7, 0, rate) });
            clips["thunder"] = Clip(3f, t =>
            {
                float s = crack.Run(Noise()) * 0.5f * Decay(t, 0.25f);
                foreach (var b in rolls) { float tt = t - b.t0; if (tt >= 0 && tt < b.dur) s += b.f.Run(Noise()) * b.vel * 2.2f * Decay(tt, b.dur); }
                return s;
            });
            var gb = new Biquad(Filt.Band, 300, 1.5, 0, rate);
            clips["gale"] = Clip(1.6f, t =>
            {
                float f = t < 0.5f ? 300 * Mathf.Pow(8, t / 0.5f) : 2400 * Mathf.Pow(500 / 2400f, (t - 0.5f) / 0.9f);
                if (((int)(t * rate)) % 64 == 0) gb.Set(Mathf.Min(f, rate * 0.45f), 1.5, 0, rate);
                float env = t < 0.25f ? t / 0.25f * 0.5f : 0.5f * Mathf.Exp(-(t - 0.25f) / 1.25f * 6.2f);
                return gb.Run(Noise()) * env * 2.2f;
            });
            float[] hn = { 440, 554, 659, 880 };
            clips["hearten"] = Clip(1.6f, t => { float s = 0; for (int i = 0; i < 4; i++) { float tt = t - i * 0.09f; if (tt > 0) s += Tri(hn[i] * tt) * 0.05f * Decay(tt, 1.2f); } return s * 2.5f; });
            var vb = new Biquad(Filt.Band, 2600, 0.6, 0, rate);
            clips["volley"] = Clip(1.25f, t => vb.Run(Noise()) * 0.4f * 1.6f * Decay(t, 1.2f));
            var tb = new Biquad(Filt.Band, 400, 1, 0, rate); double tph = 0;
            clips["thud"] = Clip(0.25f, t => { tph += Mathf.Lerp(160, 50, t / 0.2f) / rate; return Mathf.Sin((float)(tph % 1.0) * Mathf.PI * 2) * 0.35f * Decay(t, 0.2f) + tb.Run(Noise()) * 0.2f * Decay(t, 0.15f); });
            var nb = new Biquad(Filt.Band, 1400, 3, 0, rate); double nph = 0;
            clips["neigh"] = Clip(1.2f, t =>
            {
                float f;
                if (t < 0.15f) f = Mathf.Lerp(700, 1100, t / 0.15f);
                else if (t < 0.76f) { int i = Mathf.Min(7, (int)((t - 0.2f) / 0.08f)); f = 900 - i * 60 + (i % 2) * 120 + Mathf.Sin(t * 80) * 30; }
                else f = Mathf.Lerp(480, 300, (t - 0.76f) / 0.34f);
                nph += f / rate;
                float env = t < 0.08f ? t / 0.08f * 0.09f : Mathf.Lerp(0.09f, 0, (t - 0.08f) / 1.07f);
                return nb.Run(Saw(nph)) * Mathf.Max(0, env) * 4;
            });
            var rb = new List<Burst>();
            for (int i = 0; i < 5; i++) rb.Add(new Burst { t0 = i * 0.1f, dur = 2.2f, vel = 0.09f, f = new Biquad(Filt.Band, 400 + i * 90, 0.8, 0, rate) });
            clips["roar"] = Clip(2.7f, t => { float s = 0; foreach (var b in rb) { float tt = t - b.t0; if (tt >= 0 && tt < b.dur) s += b.f.Run(Noise()) * b.vel * 3 * Decay(tt, b.dur); } return s; });
            double p1 = 0, p2 = 0;
            clips["portal"] = Clip(1.45f, t =>
            {
                p1 += 200 * Mathf.Pow(8, t / 1.4f) / rate; p2 += 300 * Mathf.Pow(8, t / 1.4f) / rate;
                return (Mathf.Sin((float)(p1 % 1.0) * Mathf.PI * 2) * 0.12f + Tri(p2) * 0.06f) * Decay(t, 1.4f) * 1.5f;
            });
        }

        // exponentialRampToValueAtTime(0.0008) over dur: about e^(-7.1 t/dur)
        static float Decay(float t, float dur) => t > dur ? 0 : Mathf.Exp(-7.1f * t / dur);
        static float Tri(double ph) { float p = (float)(ph - Math.Floor(ph)); return 1 - 4 * Mathf.Abs(p - 0.5f); }
        static float Saw(double ph) { float p = (float)(ph - Math.Floor(ph)); return 2 * p - 1; }

        AudioClip Clip(float seconds, Func<float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * rate);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)rate), -1, 1);
            var c = AudioClip.Create("Fray sound", n, 1, rate, false);
            c.SetData(d, 0);
            return c;
        }
    }
}

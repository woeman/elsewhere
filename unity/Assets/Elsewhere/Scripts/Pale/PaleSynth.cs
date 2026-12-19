using System;
using UnityEngine;

namespace Elsewhere.Pale
{
    // Small DSP parts for the Pale's live music (PaleMusic): filters, oscillators, a voice that covers
    // every drum and synth sound in the score, and a reverb. Everything runs on the audio thread.

    public enum Osc { Sine, Saw, Square, Triangle }
    public enum Filt { None, Low, High, Band, Peak }

    /// <summary>RBJ cookbook biquad, transposed direct form II.</summary>
    public class Biquad
    {
        double b0, b1, b2, a1, a2, z1, z2;
        public Filt type; public double f, q = 0.707, gainDb;

        public Biquad() { }
        public Biquad(Filt t, double f, double q = 0.707, double gainDb = 0, double sr = 48000) { type = t; Set(f, q, gainDb, sr); }

        public void Set(double freq, double Q, double gain, double sr)
        {
            f = freq; q = Q; gainDb = gain;
            freq = Math.Min(freq, sr * 0.45);
            double w = 2 * Math.PI * freq / sr, cs = Math.Cos(w), sn = Math.Sin(w), alpha = sn / (2 * Math.Max(0.05, Q));
            double A = Math.Pow(10, gain / 40), a0;
            switch (type)
            {
                case Filt.Low: b0 = (1 - cs) / 2; b1 = 1 - cs; b2 = b0; a0 = 1 + alpha; a1 = -2 * cs; a2 = 1 - alpha; break;
                case Filt.High: b0 = (1 + cs) / 2; b1 = -(1 + cs); b2 = b0; a0 = 1 + alpha; a1 = -2 * cs; a2 = 1 - alpha; break;
                case Filt.Band: b0 = alpha; b1 = 0; b2 = -alpha; a0 = 1 + alpha; a1 = -2 * cs; a2 = 1 - alpha; break;
                case Filt.Peak: b0 = 1 + alpha * A; b1 = -2 * cs; b2 = 1 - alpha * A; a0 = 1 + alpha / A; a1 = -2 * cs; a2 = 1 - alpha / A; break;
                default: b0 = 1; b1 = b2 = a1 = a2 = 0; a0 = 1; break;
            }
            b0 /= a0; b1 /= a0; b2 /= a0; a1 /= a0; a2 /= a0;
        }

        public float Run(float x)
        {
            double y = b0 * x + z1;
            z1 = b1 * x - a1 * y + z2;
            z2 = b2 * x - a2 * y;
            if (double.IsNaN(y)) { z1 = z2 = 0; return 0; }
            return (float)y;
        }
    }

    public static class Dsp
    {
        public static double MidiHz(double m) => 440 * Math.Pow(2, (m - 69) / 12);

        // PolyBLEP: band-limited steps, so saws and squares don't fizz.
        static double Blep(double t, double dt)
        {
            if (t < dt) { t /= dt; return t + t - t * t - 1; }
            if (t > 1 - dt) { t = (t - 1) / dt; return t * t + t + t + 1; }
            return 0;
        }

        public static float Wave(Osc o, double ph, double dt)
        {
            switch (o)
            {
                case Osc.Sine: return (float)Math.Sin(ph * 2 * Math.PI);
                case Osc.Saw: return (float)(2 * ph - 1 - Blep(ph, dt));
                case Osc.Square:
                    {
                        double v = ph < 0.5 ? 1 : -1;
                        v += Blep(ph, dt); v -= Blep((ph + 0.5) % 1, dt);
                        return (float)v;
                    }
                default: return (float)(ph < 0.5 ? 4 * ph - 1 : 3 - 4 * ph);
            }
        }

        public static float Shape(float x, float drive) => drive <= 0 ? x : (float)(Math.Tanh(x * drive) / Math.Tanh(drive));
    }

    /// <summary>
    /// One note or hit. Oscillators and/or noise, an optional pitch glide, FM, vibrato, a filter with a
    /// sweep, a drive stage and an envelope; panned into one of the music's buses.
    /// </summary>
    public class Voice
    {
        public struct O { public Osc type; public double f0, f1, glide, cents, pan, phase; }

        public long start;            // in samples
        public int bus;               // PaleMusic.Bus*
        public O[] osc = new O[0];
        public float noise;           // noise level (0 = none)
        public Filt filter = Filt.None;
        public double f0 = 1000, f1 = -1, sweep = 0.1, f2 = -1, q = 0.707;   // filter sweeps f0 -> f1 over sweep s, then to f2 by the end
        public bool expSweep;
        public Biquad[] formants;     // parallel band-passes (the vocal pad)
        public float[] formantGain;
        public double fmRatio, fmIndex0, fmIndex1;   // FM: modulator at f * ratio, deviation in Hz falling over the note
        public double vibRate, vibCents, vibDelay;
        public float drive;
        public float gain = 1, rev;   // rev = reverb send
        // Envelope: attack, then either a percussive exponential decay over `decay` (hold == 0) or held
        // at sustain for `hold` seconds with a release.
        public double attack = 0.002, decay = 0.2, sustain = 0, hold, release = 0.05;
        public bool riser;            // swell up exponentially over hold instead

        Biquad fl, fr;
        double t;
        float lastEnv = 1;
        public bool Done;

        public double Length => hold > 0 ? attack + hold + release : attack + decay;

        public void Render(double sr, System.Random rnd, out float L, out float R)
        {
            L = R = 0;
            double dt = 1 / sr;
            double env;
            if (riser) env = t < hold ? 0.0001 * Math.Pow(3000, t / hold) : Math.Max(0, 0.3 - (t - hold) * 15) / 0.3 * 0.3;
            else if (t < attack) env = t / attack;
            else if (hold <= 0) env = Math.Pow(0.0001, (t - attack) / Math.Max(1e-4, decay));
            else if (t < hold) env = sustain + (1 - sustain) * Math.Exp(-(t - attack) / Math.Max(1e-4, decay / 3));
            else env = (sustain + (1 - sustain) * Math.Exp(-(hold - attack) / Math.Max(1e-4, decay / 3))) * Math.Max(0, 1 - (t - hold) / release);
            if (t > Length + 0.02) { Done = true; return; }

            double vib = vibCents > 0 && t > vibDelay ? Math.Pow(2, vibCents * Math.Sin(2 * Math.PI * vibRate * t) / 1200) : 1;
            for (int i = 0; i < osc.Length; i++)
            {
                ref var o = ref osc[i];
                double f = o.f0;
                if (o.f1 > 0 && o.glide > 0) f = t >= o.glide ? o.f1 : o.f0 * Math.Pow(o.f1 / o.f0, t / o.glide);
                f *= Math.Pow(2, o.cents / 1200) * vib;
                if (fmRatio > 0)
                {
                    double idx = fmIndex0 * Math.Pow(Math.Max(1e-3, fmIndex1 / fmIndex0), Math.Min(1, t / Math.Max(1e-3, Length)));
                    f += idx * Math.Sin(2 * Math.PI * f * fmRatio * t);
                }
                double inc = f * dt;
                float s = Dsp.Wave(o.type, o.phase, inc);
                o.phase += inc; o.phase -= Math.Floor(o.phase);
                float pl = (float)Math.Min(1, 1 - o.pan), pr = (float)Math.Min(1, 1 + o.pan);
                L += s * pl; R += s * pr;
            }
            if (noise > 0) { float n = (float)(rnd.NextDouble() * 2 - 1) * noise; L += n; R += n; }

            if (formants != null)
            {
                float m = (L + R) * 0.5f, a = 0;
                for (int i = 0; i < formants.Length; i++) a += formants[i].Run(m) * formantGain[i];
                L = R = a;
            }
            else if (filter != Filt.None)
            {
                if (fl == null) { fl = new Biquad { type = filter }; fr = new Biquad { type = filter }; }
                double fc = f0;
                if (f1 > 0)
                {
                    if (t < sweep) fc = expSweep ? f0 * Math.Pow(f1 / f0, t / sweep) : f0 + (f1 - f0) * t / sweep;
                    else if (f2 > 0) fc = f1 + (f2 - f1) * Math.Min(1, (t - sweep) / Math.Max(1e-3, Length - sweep));
                    else fc = f1;
                }
                if (((long)(t * sr) & 31) == 0 || fl.f == 0) { fl.Set(fc, q, 0, sr); fr.Set(fc, q, 0, sr); }
                L = fl.Run(L); R = fr.Run(R);
            }
            if (drive > 0) { L = Dsp.Shape(L, drive); R = Dsp.Shape(R, drive); }
            float g = (float)env * gain;
            lastEnv = g;
            L *= g; R *= g;
            t += dt;
        }
    }

    /// <summary>Freeverb-style stereo reverb: a cold, big hall.</summary>
    public class Hall
    {
        readonly float[][] comb = new float[8][]; readonly int[] ci = new int[8]; readonly float[] cf = new float[8];
        readonly float[][] ap = new float[4][]; readonly int[] ai = new int[4];
        public float feedback = 0.86f, damp = 0.32f;

        public Hall(int sr)
        {
            int[] c = { 1116, 1188, 1277, 1356 }, a = { 556, 441 };
            double k = sr / 44100.0 * 1.25;   // a little larger than Freeverb's room
            for (int i = 0; i < 4; i++) { comb[i] = new float[(int)(c[i] * k)]; comb[i + 4] = new float[(int)((c[i] + 23) * k)]; }
            for (int i = 0; i < 2; i++) { ap[i] = new float[(int)(a[i] * k)]; ap[i + 2] = new float[(int)((a[i] + 23) * k)]; }
        }

        public void Run(float inL, float inR, out float L, out float R)
        {
            float x = (inL + inR) * 0.08f;
            L = R = 0;
            for (int i = 0; i < 8; i++)
            {
                var b = comb[i]; int p = ci[i];
                float y = b[p];
                cf[i] = y * (1 - damp) + cf[i] * damp;
                b[p] = x + cf[i] * feedback;
                ci[i] = (p + 1) % b.Length;
                if (i < 4) L += y; else R += y;
            }
            for (int i = 0; i < 4; i++)
            {
                var b = ap[i]; int p = ai[i];
                float v = i < 2 ? L : R, bo = b[p];
                float o = -v + bo;
                b[p] = v + bo * 0.5f;
                ai[i] = (p + 1) % b.Length;
                if (i < 2) L = o; else R = o;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using Elsewhere.Pale;

namespace Elsewhere.Fray
{
    /// <summary>
    /// Music for the Fray (music.js). THE HOOK for Cadence: put clips in Resources/Fray/Music/&lt;place&gt;
    /// (home, ford, longbow, steppe, pass) or Resources/Fray/Music; they play in turn and the placeholder band
    /// goes quiet. Or register a provider in code with FrayMusic.Provider (SetPlace, SetIntensity, Cue).
    ///
    /// THE PLACEHOLDER: a small pipe band synthesised sample by sample: drones, a chanter with high-G grace
    /// notes, horns, a string pad, side and bass drums. It plays "The Fray Road", an original march, and
    /// thickens with the fighting around you.
    /// </summary>
    public class FrayMusic : MonoBehaviour
    {
        public interface IProvider { void SetPlace(string id); void SetIntensity(float x); void Cue(string name); void Stop(); }
        public static IProvider Provider;

        class Mood { public bool pipes; public float strings, drums, tempo; public bool drone, gallop; }
        static readonly Dictionary<string, Mood> Moods = new Dictionary<string, Mood>
        {
            { "home", new Mood { pipes = true, strings = 0.25f, drums = 0, tempo = 72 } },
            { "ford", new Mood { pipes = true, strings = 0.35f, drums = 1, tempo = 94 } },
            { "longbow", new Mood { pipes = false, strings = 1, drums = 0.9f, tempo = 84 } },
            { "steppe", new Mood { pipes = false, strings = 0.7f, drums = 1, tempo = 108, drone = true, gallop = true } },
            { "pass", new Mood { pipes = true, strings = 1, drums = 1, tempo = 88 } },
        };
        const float A = 440;
        static readonly Dictionary<string, float> NOTE = new Dictionary<string, float>
        { { "lG", A * 8 / 9f }, { "A", A }, { "B", A * 9 / 8f }, { "Cs", A * 5 / 4f }, { "D", A * 4 / 3f }, { "E", A * 3 / 2f }, { "Fs", A * 5 / 3f }, { "G", A * 16 / 9f }, { "hA", A * 2 } };
        static readonly (string, float)[] A1 = { ("A", 1), ("Cs", .5f), ("E", .5f), ("hA", 1), ("Fs", .5f), ("E", .5f), ("Fs", .75f), ("E", .25f), ("Cs", .5f), ("B", .5f), ("A", 1), ("B", 1) };
        static readonly (string, float)[] A2 = { ("Cs", 1), ("E", .5f), ("Fs", .5f), ("hA", 1), ("G", .5f), ("Fs", .5f), ("E", .75f), ("Cs", .25f), ("B", .5f), ("lG", .5f), ("A", 2) };
        static readonly (string, float)[] B1 = { ("E", .5f), ("Fs", .5f), ("hA", 1), ("hA", .5f), ("G", .5f), ("Fs", .5f), ("E", .5f), ("Fs", 1), ("D", 1), ("B", 1), ("D", 1) };
        static readonly (string, float)[] B2 = { ("E", .5f), ("Fs", .5f), ("hA", 1), ("Fs", .5f), ("E", .5f), ("Cs", .5f), ("B", .5f), ("A", 1), ("Cs", .5f), ("B", .5f), ("A", 2) };
        static readonly float[][] CHORDS = { new[] { 110, 138.6f, 165 }, new[] { 98, 123.5f, 146.8f }, new[] { 87.3f, 110, 130.8f }, new[] { 98, 123.5f, 146.8f }, new[] { 110, 130.8f, 165 }, new[] { 73.4f, 110, 146.8f }, new[] { 82.4f, 103.8f, 123.5f }, new[] { 110, 138.6f, 165 } };
        static (float f, float beats)[] tune;

        int rate = 48000;
        volatile Mood mood = Moods["home"];
        volatile float target; float intensity;
        volatile bool enabled = true, cueRoll, cueChord;
        float gDrone, gPipe, gHorn, gStr, gDrum, gAll = 1;
        // sequencer
        double samplesToNext; int beat, noteIdx; float noteBeat;
        // voices
        double[] dph = new double[4];
        float pipeF, pipeT, pipeDur, pipeVel, graceT = -1; double pph, pph2;
        float hornF, hornT, hornDur, hornVel; double hph1, hph2;
        float[] chordF = CHORDS[0]; float chordT = 99, chordDur, chordVel; readonly double[] cph = new double[9];
        readonly List<float[]> snares = new List<float[]>();   // {t, vel}
        readonly List<float[]> basses = new List<float[]>();   // {t, vel, f}
        double bph;
        Biquad droneLp, pipePk1, pipePk2, pipeLp, hornLp, strLp, snareBp;
        // a little room
        readonly float[] echo = new float[96000]; int echoI;
        uint seed = 99;
        AudioSource src, clipSrc;
        AudioClip[] clips = new AudioClip[0]; int clipIdx; string place = "home";

        public static FrayMusic Make(Transform parent)
        {
            var go = new GameObject("Fray music"); go.transform.SetParent(parent, false);
            go.AddComponent<AudioSource>();
            return go.AddComponent<FrayMusic>();
        }

        void Awake()
        {
            rate = AudioSettings.outputSampleRate;
            if (tune == null)
            {
                var t = new List<(float, float)>();
                foreach (var ph in new[] { A1, A2, A1, A2, B1, B2, B1, B2 }) foreach (var (n, b) in ph) t.Add((NOTE[n], b));
                tune = t.ToArray();
            }
            droneLp = new Biquad(Filt.Low, 1400, 0.7, 0, rate); pipePk1 = new Biquad(Filt.Peak, 1250, 1.4, 9, rate); pipePk2 = new Biquad(Filt.Peak, 2900, 2, 6, rate);
            pipeLp = new Biquad(Filt.Low, 5200, 0.7, 0, rate); hornLp = new Biquad(Filt.Low, 900, 1, 0, rate); strLp = new Biquad(Filt.Low, 900, 0.7, 0, rate); snareBp = new Biquad(Filt.Band, 3200, 0.6, 0, rate);
            src = GetComponent<AudioSource>(); src.playOnAwake = false; src.loop = true; src.spatialBlend = 0; src.volume = 0.8f; src.Play();
            clipSrc = gameObject.AddComponent<AudioSource>(); clipSrc.playOnAwake = false; clipSrc.spatialBlend = 0; clipSrc.volume = 0.7f;
        }

        public bool Enabled { get => enabled; set { enabled = value; if (!value) clipSrc.Stop(); } }

        public void SetPlace(string id)
        {
            place = id; mood = Moods.TryGetValue(id, out var m) ? m : Moods["home"];
            Provider?.SetPlace(id);
            var list = new List<AudioClip>(Resources.LoadAll<AudioClip>("Fray/Music/" + id));
            if (list.Count == 0) foreach (var c in Resources.LoadAll<AudioClip>("Fray/Music")) list.Add(c);
            clips = list.ToArray(); clipIdx = 0; clipSrc.Stop();
        }
        public void SetIntensity(float x) { target = x; Provider?.SetIntensity(x); }
        public void Cue(string name)
        {
            Provider?.Cue(name);
            if (name == "charge" || name == "arrive") cueRoll = true;
            if (name == "victory" || name == "renew") { cueChord = true; cueRoll = true; }
        }
        public void Quiet() { enabled = false; Provider?.Stop(); if (src) src.volume = 0; if (clipSrc) clipSrc.Stop(); }

        bool UsingClips => clips.Length > 0 || Provider != null;

        void Update()
        {
            if (!enabled || clips.Length == 0 || clipSrc.isPlaying) return;
            clipSrc.clip = clips[clipIdx++ % clips.Length]; clipSrc.Play();
        }

        float Rand() => (Noise() + 1) * 0.5f;
        float Noise() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / 8388608f - 1f; }
        static float Saw(double ph) => (float)(2 * (ph - Math.Floor(ph)) - 1);
        static float Sq(double ph) => ph - Math.Floor(ph) < 0.5 ? 1 : -1;

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (droneLp == null) return;
            float dt = 1f / rate;
            var m = mood;
            bool on = enabled && !UsingClips;
            int n = data.Length / channels;
            float kk = Mathf.Min(1, n * dt / 0.6f);
            intensity += (target - intensity) * Mathf.Min(1, n * dt * 2);
            float I = intensity;
            gDrone += ((m.pipes ? 0.75f + I * 0.25f : m.drone ? 0.5f : 0.12f) - gDrone) * kk;
            gPipe += ((m.pipes ? 0.55f + I * 0.45f : 0) - gPipe) * kk;
            gHorn += ((m.pipes ? I * 0.35f : 0.5f + I * 0.5f) - gHorn) * kk;
            gStr += (m.strings * (0.35f + I * 0.65f) - gStr) * kk;
            gDrum += (m.drums * (0.15f + I * 0.85f) - gDrum) * kk;
            gAll += ((on ? 1 : 0) - gAll) * Mathf.Min(1, n * dt / 0.3f);
            if (gAll < 0.001f && !on) return;
            float spb = 60 / (m.tempo * (1 + I * 0.06f));
            for (int i = 0; i < data.Length; i += channels)
            {
                // ---- sequencer, sixteenth by sixteenth
                if (samplesToNext <= 0)
                {
                    Sixteenth(m, I, spb);
                    samplesToNext += spb / 4 * rate;
                }
                samplesToNext--;
                // ---- voices
                float drone = 0; float[] df = { 110, 220, 220.6f, 330 }, dg = { 0.05f, 0.035f, 0.035f, 0.012f };
                for (int d = 0; d < 4; d++) { dph[d] += df[d] / rate; drone += Saw(dph[d]) * dg[d]; }
                drone = droneLp.Run(drone) * gDrone;
                // chanter
                float pipe = 0;
                pipeT += dt; graceT += dt;
                bool grace = graceT >= 0 && graceT < 0.035f;
                float pf = grace ? NOTE["G"] : pipeF;
                float pt = grace ? graceT : pipeT, pd = grace ? 0.035f : pipeDur;
                if (pt < pd)
                {
                    pph += pf / rate; pph2 += pf * 1.003 / rate;
                    float env = pt < 0.012f ? pt / 0.012f : pt > pd - 0.015f ? Mathf.Max(0, (pd - pt) / 0.015f) : 1;
                    pipe = (Saw(pph) + Sq(pph2) * 0.35f) * 0.06f * (grace ? 0.8f : pipeVel) * env;
                }
                pipe = pipeLp.Run(pipePk2.Run(pipePk1.Run(pipe))) * gPipe;
                // horns
                float horn = 0; hornT += dt;
                if (hornT < hornDur)
                {
                    hph1 += hornF / 2 * 0.997 / rate; hph2 += hornF / 2 * 1.003 / rate;
                    float env = hornT < 0.08f ? hornT / 0.08f : hornT > hornDur * 0.8f ? Mathf.Max(0, (hornDur - hornT) / (hornDur * 0.2f)) : 1;
                    if ((int)(hornT * rate) % 128 == 0) hornLp.Set(Mathf.Lerp(500, 1500, Mathf.Clamp01(hornT / 0.15f)), 1, 0, rate);
                    horn = hornLp.Run(Saw(hph1) + Saw(hph2)) * 0.05f * hornVel * env;
                }
                horn *= gHorn;
                // strings
                float str = 0; chordT += dt;
                if (chordT < chordDur)
                {
                    float env = chordT < chordDur * 0.35f ? chordT / (chordDur * 0.35f) : Mathf.Max(0, (chordDur - chordT) / (chordDur * 0.65f));
                    for (int c = 0; c < 3; c++)
                    {
                        cph[c * 3] += chordF[c] * 0.996 / rate; cph[c * 3 + 1] += chordF[c] * 1.004 / rate; cph[c * 3 + 2] += chordF[c] * 2.001 / rate;
                        str += (Saw(cph[c * 3]) + Saw(cph[c * 3 + 1])) * 0.5f + Saw(cph[c * 3 + 2]) * 0.25f;
                    }
                    str = strLp.Run(str * env * chordVel) * gStr;
                }
                // drums
                float drum = 0, nz = Noise();
                for (int s = snares.Count - 1; s >= 0; s--)
                {
                    var sn = snares[s]; sn[0] += dt;
                    if (sn[0] < 0) continue;
                    if (sn[0] > 0.09f) { snares.RemoveAt(s); continue; }
                    drum += nz * 0.22f * sn[1] * Mathf.Exp(-sn[0] / 0.09f * 5.4f);
                }
                drum = snareBp.Run(drum) * 1.5f;
                for (int b = basses.Count - 1; b >= 0; b--)
                {
                    var bs = basses[b]; bs[0] += dt;
                    if (bs[0] < 0) continue;
                    if (bs[0] > 0.55f) { basses.RemoveAt(b); continue; }
                    float f = bs[2] * Mathf.Lerp(1.8f, 1, Mathf.Clamp01(bs[0] / 0.08f));
                    bph += f / rate;
                    drum += Mathf.Sin((float)(bph % 1.0) * Mathf.PI * 2) * 0.5f * bs[1] * Mathf.Exp(-bs[0] / 0.55f * 6.2f);
                }
                drum *= gDrum;
                float wet = pipe + horn + str + drum;
                float e = echo[echoI]; echo[echoI] = wet + e * 0.35f; echoI = (echoI + 1) % (int)(rate * 0.19f);
                float s0 = (drone + wet + e * 0.32f) * 0.9f * gAll;
                for (int c = 0; c < channels; c++) data[i + c] += s0;
            }
            if (dph[0] > 1e6) { for (int d = 0; d < 4; d++) dph[d] %= 1; pph %= 1; pph2 %= 1; hph1 %= 1; hph2 %= 1; bph %= 1; for (int c = 0; c < 9; c++) cph[c] %= 1; }
        }

        void Sixteenth(Mood m, float I, float spb)
        {
            int sixteenth = beat % 4, beatInBar = (beat / 4) % 4;
            if (cueRoll) { cueRoll = false; for (float x = 0; x < 2.2f; x += 0.045f) snares.Add(new[] { -x, 0.5f * (0.3f + 0.7f * x / 2.2f) }); basses.Add(new[] { -2.2f, 1, 58 }); }
            if (cueChord) { cueChord = false; chordF = CHORDS[0]; chordT = 0; chordDur = 5; chordVel = 0.12f; }
            if (sixteenth == 0 && beatInBar == 0 && chordT > chordDur * 0.9f) { chordF = CHORDS[(beat / 16) % CHORDS.Length]; chordT = 0; chordDur = spb * 4.1f; chordVel = 0.05f; }
            if (noteBeat <= 0)
            {
                var (f, beats) = tune[noteIdx]; float dur = beats * spb;
                bool sparse = m.tempo < 80;
                if (!sparse || noteIdx % 2 == 0)
                {
                    if (m.pipes)
                    {
                        bool g = beats >= 0.5f && Rand() < 0.7f;   // high-G grace note
                        graceT = g ? 0 : -1;
                        pipeF = f; pipeT = g ? -0.035f : 0; pipeDur = dur - 0.04f; pipeVel = 1;
                    }
                    hornF = f; hornT = 0; hornDur = dur * 0.95f; hornVel = 0.6f + I * 0.4f;
                }
                noteBeat = beats * 4; noteIdx = (noteIdx + 1) % tune.Length;
            }
            noteBeat -= 1;
            if (m.drums > 0)
            {
                if (sixteenth == 0 && (beatInBar % 2 == 0 || I > 0.5f)) basses.Add(new[] { 0, 0.6f + I * 0.4f, 58 });
                if (m.gallop && (sixteenth == 0 || sixteenth == 3 || sixteenth == 2) && I > 0.25f) basses.Add(new[] { 0, 0.35f, 70 });
                if (I > 0.2f && sixteenth == 0 && beatInBar % 2 == 1) snares.Add(new[] { 0, 0.9f });
                if (I > 0.45f && (sixteenth == 2 || (sixteenth == 3 && Rand() < 0.5f))) snares.Add(new[] { 0, 0.45f });
                if (I > 0.75f && Rand() < 0.6f) snares.Add(new[] { -spb / 8, 0.3f });
            }
            beat++;
        }
    }
}

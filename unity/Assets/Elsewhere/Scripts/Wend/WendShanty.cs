using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere
{
    /// <summary>
    /// Will: "We need accordion for roving the Wend." A small accordion synth playing an original jig-
    /// shanty in D minor with an oom-pah left hand: three slightly detuned reeds per note (the musette
    /// sound). If a recording is put at Resources/Wend/wend-shanty (for example one made in Cadence),
    /// that plays instead. Same tune as prototypes/wend/audio.js.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class WendShanty : MonoBehaviour
    {
        public float Volume = 0.3f, Tempo = 132f;
        public bool Playing { get; private set; }

        // Melody: semitones from D4, length in eighths (6/8, six eighths a bar).
        static readonly int[,] Tune =
        {
            {0,2},{3,1},{5,2},{7,1}, {8,2},{7,1},{5,3},
            {3,2},{5,1},{7,2},{3,1}, {2,3},{-2,3},
            {0,2},{3,1},{5,2},{7,1}, {10,2},{8,1},{7,2},{5,1},
            {3,2},{2,1},{0,2},{-2,1}, {0,6},
            {12,2},{10,1},{8,2},{7,1}, {8,2},{10,1},{12,3},
            {10,2},{8,1},{7,2},{5,1}, {7,3},{3,3},
            {5,2},{7,1},{8,2},{10,1}, {12,2},{10,1},{8,2},{7,1},
            {5,2},{3,1},{2,2},{-2,1}, {0,6},
        };
        // Bass root per bar, semitones from D3.
        static readonly int[] Bass = { 0, 0, -2, -5, 0, 8, -2, 0, 8, 8, 3, -5, 3, 8, -2, 0 };

        class Voice { public double f; public long start, len; public float vol; public double p1, p2, p3; }
        readonly List<Voice> voices = new List<Voice>();
        int rate;
        long sample, nextEighth;
        int beat, noteIx, noteLeft;
        float lp;
        volatile float gain;
        bool hasClip;   // read on the audio thread, where Unity's API can't be touched
        AudioSource src;

        public static WendShanty Make(Transform parent)
        {
            var go = new GameObject("Wend shanty");
            go.transform.SetParent(parent, false);
            go.AddComponent<AudioSource>();
            return go.AddComponent<WendShanty>();
        }

        void Awake()
        {
            src = GetComponent<AudioSource>();
            src.spatialBlend = 0f; src.playOnAwake = false; src.loop = true;
            rate = AudioSettings.outputSampleRate;
            var clip = Resources.Load<AudioClip>("Wend/wend-shanty");
            if (clip != null) { src.clip = clip; src.volume = Volume; hasClip = true; }
        }

        public void Play(bool on)
        {
            Playing = on;
            if (hasClip) { if (on && !src.isPlaying) src.Play(); else if (!on) src.Stop(); return; }
            gain = on ? Volume : 0f;
            if (on && !src.isPlaying) src.Play();   // keeps OnAudioFilterRead running
        }

        // Runs on the audio thread: schedules notes by sample count and sums the reeds.
        void OnAudioFilterRead(float[] data, int channels)
        {
            if (hasClip) return;
            float g = gain;
            long eighth = (long)(rate * 60.0 / Tempo / 3.0);
            int frames = data.Length / channels;
            for (int i = 0; i < frames; i++, sample++)
            {
                if (sample >= nextEighth) { Schedule(eighth); nextEighth = sample + eighth; }
                float s = 0f;
                for (int v = voices.Count - 1; v >= 0; v--)
                {
                    var vc = voices[v];
                    long age = sample - vc.start;
                    if (age < 0) continue;
                    if (age > vc.len + rate / 16) { voices.RemoveAt(v); continue; }
                    float env = age < rate / 33 ? age / (rate / 33f) : age < vc.len ? 1f - 0.15f * age / vc.len : Mathf.Max(0f, 0.85f * (1f - (age - vc.len) / (rate / 16f)));
                    vc.p1 += vc.f * 0.99481 / rate; vc.p2 += vc.f / rate; vc.p3 += vc.f * 1.00637 / rate;
                    float saw1 = (float)(2.0 * (vc.p1 - System.Math.Floor(vc.p1)) - 1.0);
                    float sq = (vc.p2 - System.Math.Floor(vc.p2)) < 0.5 ? 0.7f : -0.7f;
                    float saw2 = (float)(2.0 * (vc.p3 - System.Math.Floor(vc.p3)) - 1.0);
                    s += (saw1 * 0.5f + sq * 0.35f + saw2 * 0.5f) * env * vc.vol;
                }
                lp += (s - lp) * 0.22f;   // soften the reeds
                float o = lp * g;
                for (int c = 0; c < channels; c++) data[i * channels + c] += o;
            }
        }

        void Schedule(long eighth)
        {
            if (noteLeft <= 0)
            {
                int n = Tune[noteIx, 0], len = Tune[noteIx, 1];
                noteIx = (noteIx + 1) % Tune.GetLength(0);
                noteLeft = len;
                Add(293.66 * System.Math.Pow(2, n / 12.0), (long)(len * eighth * 0.92), 0.2f);
            }
            noteLeft--;
            int pos = beat % 6, bar = beat / 6 % Bass.Length;
            double root = 146.83 * System.Math.Pow(2, Bass[bar] / 12.0);
            if (pos == 0) Add(root / 2, (long)(eighth * 1.6), 0.2f);
            if (pos == 3) Add(root * System.Math.Pow(2, 7 / 12.0) / 2, (long)(eighth * 1.6), 0.17f);
            if (pos == 1 || pos == 4)
            {
                int third = Bass[bar] == 0 || Bass[bar] == -5 ? 3 : 4;
                foreach (int st in new[] { 0, third, 7 }) Add(root * System.Math.Pow(2, st / 12.0), (long)(eighth * 0.8), 0.07f);
            }
            beat++;
        }

        void Add(double f, long len, float vol) { if (voices.Count < 24) voices.Add(new Voice { f = f, start = sample, len = len, vol = vol }); }
    }
}

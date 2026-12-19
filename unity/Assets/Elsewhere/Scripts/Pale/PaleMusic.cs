using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elsewhere.Pale
{
    /// <summary>
    /// Music and sound for the Pale, synthesised live (no samples). Same score as the web preview's music.js.
    ///
    /// Will, 19 Dec 2026: "really intense liquid drum and bass... and we alternate between that and
    /// progressive metal... I want heavy distortion and insane guitar solos when we're skiing or
    /// snowboarding."
    ///
    /// Styles: ufo = liquid DnB, chilled (174 bpm); dnb = liquid DnB, full tilt; metal = progressive metal
    /// in 7/8 (150 bpm), doubled distorted seven-string rhythm guitars and a shred lead. While riding, dnb
    /// and metal alternate every 16 bars; an avalanche forces metal.
    ///
    /// Cadence hook: put rendered tracks in Resources/Pale/Music, named by style (ufo..., dnb..., metal...),
    /// or call PaleMusic.Use(clips). Then they play instead of the synth, picked by the same director,
    /// with crossfades. Sound effects stay synthesised.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class PaleMusic : MonoBehaviour
    {
        public const int BusDrums = 0, BusBass = 1, BusKeys = 2, BusGtrL = 3, BusGtrR = 4, BusSfx = 5, BusCount = 6;
        static readonly float[] BusGain = { 0.9f, 0.8f, 0.55f, 0.5f, 0.5f, 0.9f };

        // ---- Scene (set from the game each frame) ------------------------------------------------
        public volatile int mode;            // 0 title, 1 ufo/intro/pickup, 2 ride
        public volatile float speed, hype, volume = 0.8f;
        public volatile bool air, avalanche, enabledMusic = true;
        public volatile float pulse;         // kick drum, for the aurora/ice to breathe with
        public string Style { get; private set; } = "ufo";
        public bool UsingCadence => tracks.Count > 0;
        public event Action<string> StyleChanged;

        // Beds (continuous sounds)
        public volatile float bedSpeed, bedCarve, bedRumble, bedHum;

        int sr;
        readonly System.Random rnd = new System.Random();
        readonly List<Voice> voices = new List<Voice>();
        readonly List<Voice> incoming = new List<Voice>();
        readonly object gate = new object();
        long now;                             // samples rendered
        double nextStep;                      // sample time of the next sixteenth
        int step, steps = 16, bar;
        double stepLen;
        string style = "ufo", rideStyle, announced;
        bool fill, riser, changed;
        const int SectionBars = 16;

        // Amp chains (left and right takes of the rhythm guitar).
        Biquad[][] amp;
        // The lead guitar: always-running oscillators, gated and slid for legato shred.
        double leadPh1, leadPh2, leadF = 440, leadTarget = 440, leadBendTo = 1, leadVib, leadGate, leadGateTarget;
        readonly List<LeadNote> lead = new List<LeadNote>();
        LeadNote? leadNow;
        Biquad leadHp, leadMid, leadCab;
        float[] delayL, delayR; int delayI;
        Hall hall;
        // Beds
        Biquad windF, carveF, rumbleF, humF;
        float windG, carveG, rumbleG, humG; double humPh1, humPh2;
        float masterGain;
        readonly float[] bus = new float[BusCount * 2];

        struct LeadNote { public long t; public double m, d, bend, vib; }

        static readonly int[][] DnbPad = { new[] { 52, 55, 59, 62 }, new[] { 54, 57, 62, 64 }, new[] { 50, 54, 57, 62 }, new[] { 55, 59, 62, 66 } };
        static readonly int[] DnbBass = { 36, 38, 35, 40 };   // Cmaj9 - D6/9 - Bm7 - Em9, E minor
        static readonly string[] DnbA = { "K", "", "", "", "S", "", "", "g", "", "g", "K", "", "S", "", "", "g" };
        static readonly string[] DnbB = { "K", "", "g", "", "S", "", "g", "K", "", "g", "K", "", "S", "g", "", "K" };
        static readonly string[] DnbFill = { "K", "", "", "", "S", "", "", "g", "", "K", "", "r", "r", "r", "r", "r" };
        static readonly int[] SubRoll = { 3, 0, 0, 1, 0, 0, 2, 0, 0, 0, 3, 0, 0, 2, 0, 1 };
        static readonly int[] SubChill = { 6, 0, 0, 0, 0, 0, 4, 0, 0, 0, 6, 0, 0, 0, 0, 0 };
        // Prog metal in 7/8: x chug (palm-muted root), X/O/Z open accents (fourth, fifth, flat second), - hold, . rest.
        const int MetalLow = 35;   // B1, a seven-string's low string
        static readonly string[] Riffs = { "x.xx.X-x.xO--.", "xx.x.xZ-xx.X--", "x.x.xxX-x.xxO-", "xxx.Z--xxx.O--" };
        static readonly int[] MetalRoots = { 0, 0, 1, -2 };   // B, B, C, A: dark and Phrygian
        static readonly int[] SoloScale = { -5, -4, -1, 0, 2, 3, 5 };   // B Phrygian dominant, offset to sit round B4

        // ---- Cadence -----------------------------------------------------------------------------
        readonly Dictionary<string, List<AudioClip>> tracks = new Dictionary<string, List<AudioClip>>();
        AudioSource trackA, trackB; string trackStyle; float fadeT;

        /// <summary>Use rendered tracks (from Cadence) instead of the synth. Style comes from each clip's name.</summary>
        public void Use(IEnumerable<AudioClip> clips)
        {
            tracks.Clear();
            foreach (var c in clips)
            {
                if (!c) continue;
                string n = c.name.ToLowerInvariant();
                string s = n.StartsWith("metal") ? "metal" : n.StartsWith("dnb") ? "dnb" : n.StartsWith("ufo") ? "ufo" : "dnb";
                if (!tracks.TryGetValue(s, out var l)) tracks[s] = l = new List<AudioClip>();
                l.Add(c);
            }
            trackStyle = null;
        }

        void Awake()
        {
            Init(AudioSettings.outputSampleRate);
            var src = GetComponent<AudioSource>();
            src.playOnAwake = true; src.spatialBlend = 0; src.loop = true;
            if (!src.isPlaying) src.Play();
            // Cadence tracks, if any have been dropped in.
            var found = Resources.LoadAll<AudioClip>("Pale/Music");
            if (found != null && found.Length > 0) Use(found);
            trackA = gameObject.AddComponent<AudioSource>(); trackB = gameObject.AddComponent<AudioSource>();
            foreach (var t in new[] { trackA, trackB }) { t.loop = true; t.playOnAwake = false; t.spatialBlend = 0; t.volume = 0; }
        }

        /// <summary>Set up the synth for a sample rate (also used by offline render checks).</summary>
        public void Init(int sampleRate)
        {
            sr = sampleRate;
            stepLen = 60.0 / 174 / 4 * sr;
            nextStep = sr * 0.1;
            amp = new Biquad[2][];
            for (int s = 0; s < 2; s++)
                amp[s] = new[]
                {
                    new Biquad(Filt.High, 95, 0.707, 0, sr), new Biquad(Filt.Peak, 720, 0.8, 4, sr),
                    new Biquad(Filt.Peak, 500, 0.9, -5, sr), new Biquad(Filt.Peak, 2600, 1.1, 4, sr),
                    new Biquad(Filt.Low, 5200, 0.9, 0, sr), new Biquad(Filt.Low, 7500, 0.707, 0, sr),
                };
            leadHp = new Biquad(Filt.High, 300, 0.707, 0, sr);
            leadMid = new Biquad(Filt.Peak, 1700, 1, 7, sr);
            leadCab = new Biquad(Filt.Low, 6000, 1.2, 0, sr);
            int dl = (int)(60.0 / 150 * 0.75 * sr);
            delayL = new float[dl]; delayR = new float[dl];
            hall = new Hall(sr);
            windF = new Biquad(Filt.Band, 500, 0.7, 0, sr); carveF = new Biquad(Filt.Band, 1400, 1.4, 0, sr);
            rumbleF = new Biquad(Filt.Low, 110, 0.8, 0, sr); humF = new Biquad(Filt.Low, 300, 0.707, 0, sr);
            NewBar();
        }

        void Update()
        {
            if (announced != style) { announced = style; Style = style; StyleChanged?.Invoke(style); }
            if (tracks.Count == 0) return;
            // Cadence: crossfade to a track of the wanted style.
            string want = WantStyle();
            if (want != trackStyle)
            {
                var list = tracks.TryGetValue(want, out var l) ? l : tracks.TryGetValue("dnb", out l) ? l : null;
                if (list == null) foreach (var kv in tracks) { list = kv.Value; break; }
                var clip = list[UnityEngine.Random.Range(0, list.Count)];
                (trackA, trackB) = (trackB, trackA);
                trackA.clip = clip; trackA.volume = 0; trackA.Play();
                trackStyle = want; fadeT = 0;
                if (Style != want) { Style = want; StyleChanged?.Invoke(want); }
            }
            fadeT += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(fadeT / 2.4f), v = enabledMusic ? volume : 0;
            trackA.volume = u * v; trackB.volume = (1 - u) * v;
            if (u >= 1 && trackB.isPlaying) trackB.Stop();
        }

        // ---- Director -----------------------------------------------------------------------------

        string WantStyle()
        {
            if (mode != 2) return "ufo";
            if (avalanche) return "metal";
            return rideStyle ?? "metal";
        }

        void NewBar()
        {
            string prev = style;
            if (mode == 2)
            {
                if (rideStyle == null) { rideStyle = "metal"; bar = 0; }
                if (bar >= SectionBars) { rideStyle = rideStyle == "metal" ? "dnb" : "metal"; bar = 0; }
            }
            else rideStyle = null;
            string want = WantStyle();
            changed = want != prev;
            if (changed) { bar = 0; style = want; }
            double bpm = style == "metal" ? 150 : 174;
            steps = style == "metal" ? 14 : 16;
            stepLen = 60.0 / bpm / 4 * sr;
            bool lastOfSection = mode == 2 && !avalanche && bar == SectionBars - 1;
            fill = lastOfSection || bar % 8 == 7;
            riser = lastOfSection;
        }

        // ---- Audio thread ---------------------------------------------------------------------------

        /// <summary>The audio thread: render the next block.</summary>
        public void OnAudioFilterRead(float[] data, int channels)
        {
            lock (gate) { voices.AddRange(incoming); incoming.Clear(); }
            bool synthMusic = tracks.Count == 0;
            float target = volume;
            // Bed filters follow the game once a block.
            windF.Set(300 + bedSpeed * 30, 0.7, 0, sr);
            carveF.Set(900 + bedSpeed * 40, 1.4, 0, sr);
            float wantWind = Mathf.Min(0.45f, 0.05f + bedSpeed * 0.011f), wantCarve = bedCarve * Mathf.Min(1, bedSpeed / 15) * 0.35f;
            float wantRumble = bedRumble * 1.4f, wantHum = bedHum * 0.12f;
            float k = 1f / (sr * 0.1f);
            for (int i = 0; i < data.Length; i += channels)
            {
                if (synthMusic) while (now >= nextStep) Step();
                Array.Clear(bus, 0, bus.Length);
                float revL = 0, revR = 0;
                for (int v = voices.Count - 1; v >= 0; v--)
                {
                    var vo = voices[v];
                    if (vo.start > now) continue;
                    vo.Render(sr, rnd, out float l, out float r);
                    if (vo.Done) { voices.RemoveAt(v); continue; }
                    bus[vo.bus * 2] += l; bus[vo.bus * 2 + 1] += r;
                    revL += l * vo.rev; revR += r * vo.rev;
                }
                float L = 0, R = 0;
                for (int b = 0; b < BusCount; b++)
                {
                    if (b == BusGtrL || b == BusGtrR) continue;
                    float g = b == BusSfx ? BusGain[b] : (enabledMusic && synthMusic ? BusGain[b] : 0);
                    L += bus[b * 2] * g; R += bus[b * 2 + 1] * g;
                }
                if (enabledMusic && synthMusic)
                {
                    // Doubled rhythm guitars: heavy distortion and a cab, panned hard left and right.
                    for (int s = 0; s < 2; s++)
                    {
                        float x = bus[(s == 0 ? BusGtrL : BusGtrR) * 2];
                        var c = amp[s];
                        x = c[1].Run(c[0].Run(x));
                        x = Dsp.Shape(x * 22, 6);
                        x = c[5].Run(c[4].Run(c[3].Run(c[2].Run(x)))) * 0.11f * 0.9f;
                        L += x * (s == 0 ? 1f : 0.25f); R += x * (s == 0 ? 0.25f : 1f);
                    }
                    float ld = Lead() * 0.8f;
                    float dL = delayL[delayI], dR = delayR[delayI];
                    delayL[delayI] = ld + dR * 0.32f; delayR[delayI] = ld + dL * 0.32f;   // ping-pong
                    delayI = (delayI + 1) % delayL.Length;
                    L += ld + dL * 0.35f; R += ld + dR * 0.35f;
                    revL += ld * 0.5f; revR += ld * 0.5f;
                    hall.Run(revL, revR, out float hl, out float hr);
                    L += hl * 0.55f; R += hr * 0.55f;
                }
                // Beds: wind, carve scrape, avalanche rumble, saucer hum.
                windG += (wantWind - windG) * k; carveG += (wantCarve - carveG) * k * 2; rumbleG += (wantRumble - rumbleG) * k * 0.5f; humG += (wantHum - humG) * k * 0.5f;
                float n = (float)(rnd.NextDouble() * 2 - 1);
                float bedL = windF.Run(n) * windG + carveF.Run(n) * carveG + rumbleF.Run(n) * rumbleG * 2;
                humPh1 = (humPh1 + 55.0 / sr) % 1; humPh2 = (humPh2 + 110.7 / sr) % 1;
                bedL += humF.Run(Dsp.Wave(Osc.Saw, humPh1, 55.0 / sr) * 0.5f + (float)Math.Sin(humPh2 * 2 * Math.PI) * 0.5f) * humG;
                L += bedL * 0.9f; R += bedL * 0.9f;

                masterGain += (target - masterGain) * k;
                L = (float)Math.Tanh(L * masterGain); R = (float)Math.Tanh(R * masterGain);   // soft limiter
                data[i] = L;
                if (channels > 1) data[i + 1] = R;
                for (int c = 2; c < channels; c++) data[i + c] = 0;
                now++;
            }
        }

        void Step()
        {
            long t = (long)nextStep;
            if (step == 0) BarStart(t);
            if (style == "metal") MetalStep(step, t); else DnbStep(step, t, style == "ufo");
            nextStep += stepLen;
            step++;
            if (step >= steps) { step = 0; bar++; NewBar(); }
        }

        void BarStart(long t)
        {
            if (changed || bar == 0) Crash(t, 0.8f);
            if (riser) Add(new Voice { start = t, bus = BusDrums, noise = 1, filter = Filt.Band, f0 = 300, f1 = 9000, sweep = steps * stepLen / sr, expSweep = true, q = 3, riser = true, hold = steps * stepLen / sr, gain = 1 });
            if (style == "metal") PlanSolo(t); else leadGateTarget = 0;
        }

        long Sd(double steps) => (long)(steps * stepLen);
        double Sec(double steps) => steps * stepLen / sr;
        double Rand() => rnd.NextDouble();

        // ---- Liquid DnB ------------------------------------------------------------------------------
        void DnbStep(int i, long t, bool chill)
        {
            int c4 = bar % 4;
            var pad = DnbPad[c4];
            float v = chill ? 0.55f : 1;
            var pat = fill ? DnbFill : (bar % 4 == 3 ? DnbB : DnbA);
            string c = pat[i];
            if (!chill || bar % 2 == 0 || i < 12)
            {
                if (c.Contains("K")) Kick(t, 0.95f * v, false);
                if (c.Contains("S")) Snare(t, 0.85f * v, 0);
                if (c.Contains("g")) Snare(t, 0.25f * v, 1);
                if (c.Contains("r")) Snare(t, 0.35f + i / 16f * 0.5f, 2);
            }
            if (!chill || i % 2 == 0) Hat(t, (i % 4 == 2 ? 0.5f : 0.28f) * v * (chill ? 0.8f : 1), i % 8 == 6 && !chill);
            if (!chill && i % 2 == 1) Hat(t + Sd(0.5), 0.12f, false);
            if (!chill && i == 0 && bar % 4 == 0) Ride(t, 0.25f);
            if (!chill && (i == 2 || i == 10) && hype > 0.5f) Ride(t, 0.2f);
            // Pads: whole-bar chords, detuned saws spread across the stereo field.
            if (i == 0) Pad(t, pad, Sec(steps) * 1.02, chill ? 0.16f : 0.2f);
            // Sub bass and reese: a rolling pattern on the root.
            var bp = chill ? SubChill : SubRoll;
            if (bp[i] > 0)
            {
                double dur = Sec(bp[i]) * 0.95;
                double f = Dsp.MidiHz(DnbBass[c4]);
                Add(new Voice { start = t, bus = BusBass, osc = new[] { new Voice.O { type = Osc.Sine, f0 = f } }, attack = 0.01, decay = 0.2, sustain = 0.85, hold = dur, release = 0.06, gain = (chill ? 0.6f : 0.8f) * 0.7f });
                if (!chill)
                    Add(new Voice
                    {
                        start = t, bus = BusBass, osc = Saws(f * 2, -14, 0, 13), filter = Filt.Low, q = 6, f0 = 260, f1 = 900 + Rand() * 700, sweep = dur * 0.6, f2 = 300,
                        drive = 2.2f, attack = 0.01, decay = 0.1, sustain = 0.9, hold = dur, release = 0.05, gain = (0.24f + hype * 0.12f) * 0.4f,
                    });
            }
            // Keys: offbeat stabs (liquid electric piano), and a bell arp when chilled.
            if (!chill && (i == 3 || i == 6 || i == 11 || i == 14))
                foreach (int m in pad) Add(Fm(t, Dsp.MidiHz(m + 12), 2, 1.2, Sec(1.6) + 0.25, 0.11f / 3, 0.6f, Filt.Low));
            if (chill && i % 2 == 0) Add(Fm(t, Dsp.MidiHz(pad[(i / 2 + bar) % pad.Length] + 12), 3.5, 2, Sec(3), 0.07f, 0.8f, Filt.None));
            // Vocal pad: a long "ooh" on the chord's top note.
            if (i == 0 && bar % 2 == 0)
            {
                double dur = Sec(30);
                Add(new Voice
                {
                    start = t, bus = BusKeys, osc = new[] { new Voice.O { type = Osc.Saw, f0 = Dsp.MidiHz(pad[3] + (bar % 4 == 2 ? 2 : 0)) } }, vibRate = 5.2, vibCents = 9,
                    formants = new[] { new Biquad(Filt.Band, 730, 9, 0, sr), new Biquad(Filt.Band, 1090, 10, 0, sr), new Biquad(Filt.Band, 2440, 12, 0, sr) }, formantGain = new[] { 1f, 0.6f, 0.25f },
                    attack = 0.8, decay = 3, sustain = 1, hold = dur * 0.7, release = dur * 0.3, gain = (chill ? 0.07f : 0.09f) * 1.6f, rev = 1.2f,
                });
            }
        }

        Voice.O[] Saws(double f, params double[] cents)
        {
            var o = new Voice.O[cents.Length];
            for (int i = 0; i < cents.Length; i++) o[i] = new Voice.O { type = Osc.Saw, f0 = f, cents = cents[i], phase = Rand() };
            return o;
        }

        Voice Fm(long t, double f, double ratio, double depth, double dur, float v, float rev, Filt filt) => new Voice
        {
            start = t, bus = BusKeys, osc = new[] { new Voice.O { type = Osc.Sine, f0 = f } }, fmRatio = ratio, fmIndex0 = f * depth, fmIndex1 = 1,
            filter = filt, f0 = 3200, f1 = 700, sweep = dur, expSweep = true, attack = 0.003, decay = dur, gain = v, rev = rev,
        };

        void Pad(long t, int[] notes, double dur, float v)
        {
            var o = new List<Voice.O>();
            for (int i = 0; i < notes.Length; i++)
                foreach (int c in new[] { -9, 8 })
                    o.Add(new Voice.O { type = Osc.Saw, f0 = Dsp.MidiHz(notes[i]), cents = c, pan = (i / (notes.Length - 1.0) - 0.5) * 1.2 * Math.Sign(c), phase = Rand() });
            Add(new Voice { start = t, bus = BusKeys, osc = o.ToArray(), filter = Filt.Low, f0 = 1500, q = 0.5, attack = 0.35, decay = 0.01, sustain = 1, hold = dur - 0.2, release = 1.2, gain = v * 0.35f / 4, rev = 0.9f });
        }

        // ---- Progressive metal (7/8) -------------------------------------------------------------------
        void MetalStep(int i, long t)
        {
            string riff = Riffs[(bar / 4) % Riffs.Length];
            int root = MetalRoots[bar % 4];
            char ch = riff[i];
            int iv = ch == 'X' ? 5 : ch == 'O' ? 7 : ch == 'Z' ? 1 : 0;
            if (ch == 'x') { Chug(t, MetalLow + root, Sec(0.9), true); BassGtr(t, MetalLow + root - 12, Sec(0.9)); }
            else if (ch == 'X' || ch == 'O' || ch == 'Z')
            {
                int n = 1; while (i + n < riff.Length && riff[i + n] == '-') n++;
                Chug(t, MetalLow + root + iv, Sec(n), false); BassGtr(t, MetalLow + root + iv - 12, Sec(n));
            }
            bool hit = ch == 'x' || ch == 'X' || ch == 'O' || ch == 'Z';
            if (hit) Kick(t, 0.9f, true);
            if (avalanche || bar % 8 >= 6) { Kick(t + Sd(0.5), 0.65f, true); if (ch == '.') Kick(t, 0.7f, true); }   // double bass
            if (fill && i >= 10) Snare(t, 0.4f + (i - 10) * 0.15f, 3);
            else if (avalanche ? i % 2 == 1 : i == 8) Snare(t, 1.0f, 3);
            if (ch == 'X' || ch == 'O' || ch == 'Z') Add(new Voice { start = t, bus = BusDrums, noise = 1, filter = Filt.Band, f0 = 3200, q = 2, drive = 3, attack = 0.001, decay = 0.6, gain = 0.35f * 0.5f });   // china
            // Polymeter hats: groups of four against seven.
            if (i % 2 == 0) Hat(t, (bar * 14 + i) % 8 == 0 ? 0.45f : 0.22f, false);
            if (i == 0 && bar % 2 == 0) Ride(t, 0.3f);
        }

        void Chug(long t, int m, double dur, bool mute)
        {
            int[] ivs = mute ? new[] { 0, 7 } : new[] { 0, 7, 12 };
            for (int side = 0; side < 2; side++)
            {
                var o = new Voice.O[ivs.Length];
                for (int k = 0; k < ivs.Length; k++) o[k] = new Voice.O { type = Osc.Saw, f0 = Dsp.MidiHz(m + ivs[k]), cents = side == 1 ? 6 : -5, phase = Rand() };
                long tt = t + (long)(side * 0.006 * sr);   // the two takes are never quite together
                var v = new Voice { start = tt, bus = side == 0 ? BusGtrL : BusGtrR, osc = o, filter = Filt.Low, f0 = mute ? 1100 : 5000, gain = 0.3f };
                if (mute) { v.attack = 0.002; v.decay = Math.Min(0.14, dur); v.gain *= 0.9f; }
                else { v.attack = 0.002; v.decay = 0.25; v.sustain = 0.75; v.hold = dur; v.release = 0.05; v.gain *= 0.8f; }
                Add(v);
            }
        }

        void BassGtr(long t, int m, double dur)
        {
            double f = Dsp.MidiHz(m);
            Add(new Voice { start = t, bus = BusBass, osc = new[] { new Voice.O { type = Osc.Saw, f0 = f }, new Voice.O { type = Osc.Square, f0 = f } }, filter = Filt.Low, f0 = 800, drive = 1.8f, attack = 0.003, decay = 0.2, sustain = 0.7, hold = dur * 0.95, release = 0.04, gain = 0.5f * 0.5f });
        }

        // Plan a bar of solo. The lead comes in after the first four bars of each metal section, and
        // shreds harder with speed, air, tricks and avalanches.
        void PlanSolo(long t0)
        {
            bool on = mode == 2 && (bar >= 4 || air || avalanche);
            if (!on) { leadGateTarget = 0; return; }
            float h = Mathf.Min(1, speed / 30 * 0.6f + (air ? 0.4f : 0) + hype * 0.5f + (avalanche ? 0.5f : 0));
            for (int half = 0; half < 2; half++)
            {
                long start = t0 + Sd(half * 7);
                double r = Rand();
                string tech = h > 0.75f ? (r < 0.35 ? "sweep" : r < 0.65 ? "run" : r < 0.85 ? "tap" : "bend")
                    : h > 0.4f ? (r < 0.35 ? "run" : r < 0.55 ? "trill" : r < 0.75 ? "tap" : "bend")
                    : (r < 0.45 ? "bend" : r < 0.75 ? "melody" : "run");
                Phrase(tech, start, 7);
            }
        }

        double Note(int k) => 76 + SoloScale[((k % 7) + 7) % 7] + 12 * Math.Floor(k / 7.0) - 12;

        void Phrase(string tech, long t, int lenSteps)
        {
            int root = MetalRoots[bar % 4];
            int idx = 7 + rnd.Next(5);
            double fast = 0.5, sext = 1.0 / 3;
            void N(double at, double m, double d, double bend = 0, double vib = 0) => lead.Add(new LeadNote { t = t + Sd(at), m = m, d = Sec(d), bend = bend, vib = vib });
            if (tech == "run")
            {
                int n = (int)(lenSteps / fast), dir = Rand() < 0.5 ? 1 : -1;
                for (int i = 0; i < n; i++) N(i * fast, Note(idx + dir * (i / 4 + i % 4)), fast * 0.95);   // groups of four that step
            }
            else if (tech == "sweep")
            {
                int[] tri = { 0, 2, 4, 7, 9, 11, 14, 11, 9, 7, 4, 2 };
                int n = (int)(lenSteps / sext), b = 7 + (root == 1 ? 1 : 0);
                for (int i = 0; i < n; i++) N(i * sext, Note(b + tri[i % tri.Length]), sext * 0.95);
            }
            else if (tech == "tap")
            {
                int n = (int)(lenSteps / sext);
                for (int i = 0; i < n; i++) { int g = i / 6; int[] p = { idx + 7 + g, idx + 2 + g, idx + g }; N(i * sext, Note(p[i % 3]), sext * 0.9); }
            }
            else if (tech == "trill")
            {
                int n = (int)(lenSteps / fast);
                for (int i = 0; i < n; i++) N(i * fast, Note(idx + i % 2), fast * 0.95);
            }
            else if (tech == "bend")
            {
                N(0, Note(idx - 2), 0.9); N(1, Note(idx - 1), 0.9); N(2, Note(idx), lenSteps - 2, 2, 1);
            }
            else
            {
                double at = 0;
                foreach (int L in new[] { 2, 1, 1, 3 }) { N(at, Note(idx), L * 0.95, 0, L > 2 ? 1 : 0.3); idx += rnd.Next(-2, 3); at += L; }
            }
            leadGateTarget = 1;
        }

        float Lead()
        {
            // Start any note that's due (the list is in time order within a bar).
            while (lead.Count > 0 && lead[0].t <= now)
            {
                LeadNote nn;
                nn = lead[0]; lead.RemoveAt(0);
                leadNow = nn; leadTarget = Dsp.MidiHz(nn.m); leadBendTo = 1; leadGate = 0.55;
            }
            if (leadNow.HasValue)
            {
                var n = leadNow.Value;
                double age = (now - n.t) / (double)sr;
                if (n.bend > 0 && age > 0.06) leadBendTo = Math.Pow(2, n.bend / 12 * Math.Min(1, (age - 0.06) / 0.16));
                leadVib = n.vib > 0 ? 35 * n.vib * Math.Min(1, age / Math.Min(0.35, n.d)) : 0;
                if (age > n.d + 0.3) leadNow = null;   // let a phrase ring a moment, then fall quiet
            }
            double want = leadNow.HasValue ? leadGateTarget : 0;
            leadGate += (Math.Min(1, want) - leadGate) * (leadGate < want ? 0.06 : 0.0008);
            if (leadGate < 1e-4 && !leadNow.HasValue) return 0;
            leadF *= Math.Pow(leadTarget * leadBendTo / leadF, 1.0 / (0.008 * sr));   // 8 ms slide: legato
            double vib = Math.Pow(2, leadVib * Math.Sin(2 * Math.PI * 6.2 * now / sr) / 1200);
            double f1 = leadF * vib, f2 = leadF * vib * Math.Pow(2, 7 / 1200.0);
            leadPh1 = (leadPh1 + f1 / sr) % 1; leadPh2 = (leadPh2 + f2 / sr) % 1;
            float x = (Dsp.Wave(Osc.Saw, leadPh1, f1 / sr) + Dsp.Wave(Osc.Square, leadPh2, f2 / sr)) * 0.5f * (float)leadGate;
            x = leadHp.Run(x);
            x = Dsp.Shape(x * 30, 8);
            x = leadCab.Run(leadMid.Run(x));
            return x * 0.085f;
        }

        // ---- Drums ---------------------------------------------------------------------------------------
        void Kick(long t, float v, bool metal)
        {
            Add(new Voice { start = t, bus = BusDrums, osc = new[] { new Voice.O { type = Osc.Sine, f0 = metal ? 130 : 165, f1 = metal ? 52 : 46, glide = 0.07 } }, decay = metal ? 0.22 : 0.38, gain = v });
            Add(new Voice { start = t, bus = BusDrums, noise = 1, filter = Filt.High, f0 = metal ? 2500 : 3500, attack = 0.001, decay = 0.015, gain = v * (metal ? 0.5f : 0.25f) });
            lock (gate) pendingPulse.Add((t, v));
        }
        readonly List<(long, float)> pendingPulse = new List<(long, float)>();

        void Snare(long t, float v, int kind)   // 0 dnb, 1 ghost, 2 roll, 3 metal
        {
            double dur = kind == 1 ? 0.06 : kind == 2 ? 0.08 : kind == 3 ? 0.24 : 0.17;
            Add(new Voice { start = t, bus = BusDrums, noise = 1, filter = Filt.Band, f0 = kind == 3 ? 1500 : 2100, q = 0.6, attack = 0.001, decay = dur, gain = v * 0.8f * 2.2f, rev = kind == 1 ? 0 : kind == 3 ? 0.35f : 0.2f });
            if (kind != 1) Add(new Voice { start = t, bus = BusDrums, osc = new[] { new Voice.O { type = Osc.Triangle, f0 = kind == 3 ? 175 : 205, f1 = 140, glide = 0.08 } }, attack = 0.001, decay = 0.1, gain = v * 0.6f });
        }

        void Hat(long t, float v, bool open)
        {
            Add(new Voice { start = t, bus = BusDrums, noise = 1, filter = Filt.High, f0 = 7500, attack = 0.001, decay = open ? 0.22 : 0.035, gain = v * 0.5f });
        }

        void Ride(long t, float v)
        {
            var o = new Voice.O[4]; double[] r = { 1, 1.47, 1.73, 2.13 };
            for (int i = 0; i < 4; i++) o[i] = new Voice.O { type = Osc.Square, f0 = 410 * r[i] };
            Add(new Voice { start = t, bus = BusDrums, osc = o, filter = Filt.Band, f0 = 6000, q = 1.5, attack = 0.001, decay = 0.9, gain = v * 0.18f });
        }

        void Crash(long t, float v) => Add(new Voice { start = t, bus = BusDrums, noise = 1, filter = Filt.High, f0 = 4000, attack = 0.002, decay = 1.7, gain = v * 0.35f, rev = 0.3f });

        void Add(Voice v)
        {
            // Called on the audio thread by the score, or the main thread by Sfx.
            lock (gate) incoming.Add(v);
        }

        void LateUpdate()
        {
            // The kick's pulse, timed to when it's heard (roughly: the audio clock runs ahead by a block).
            lock (gate)
            {
                for (int i = pendingPulse.Count - 1; i >= 0; i--)
                    if (pendingPulse[i].Item1 <= now) { pulse = Mathf.Max(pulse, pendingPulse[i].Item2); pendingPulse.RemoveAt(i); }
            }
            pulse *= Mathf.Exp(-Time.deltaTime * 7);
        }

        // ---- Sound effects (main thread) -------------------------------------------------------------------

        public void Sfx(string name, float v = 1)
        {
            long t = now + 256;
            switch (name)
            {
                case "land":
                    Add(new Voice { start = t, bus = BusSfx, osc = new[] { new Voice.O { type = Osc.Sine, f0 = 110, f1 = 40, glide = 0.15 } }, decay = 0.2, gain = 0.5f * v });
                    Add(new Voice { start = t, bus = BusSfx, noise = 1, filter = Filt.Low, f0 = 1800, decay = 0.22, gain = 0.4f * v });
                    break;
                case "crash":
                    Add(new Voice { start = t, bus = BusSfx, noise = 1, filter = Filt.Low, f0 = 3000, f1 = 200, sweep = 0.8, expSweep = true, decay = 0.9, gain = 0.7f });
                    break;
                case "trick": { int[] iv = { 0, 4, 7, 12 }; for (int i = 0; i < 4; i++) Blip(t + (long)(i * 0.06 * sr), 76 + iv[i], 0.18, 0.12f * v); } break;
                case "big": { int[] iv = { 0, 3, 7, 10, 12, 15 }; for (int i = 0; i < 6; i++) Blip(t + (long)(i * 0.05 * sr), 72 + iv[i], 0.25, 0.12f); } break;
                case "beam":
                    Add(new Voice { start = t, bus = BusSfx, osc = new[] { new Voice.O { type = Osc.Triangle, f0 = 300, f1 = 1400, glide = 1.4 } }, vibRate = 14, vibCents = 300, attack = 0.05, decay = 0.6, sustain = 0.8, hold = 1.2, release = 0.3, gain = 0.15f });
                    break;
                case "drop":
                    Add(new Voice { start = t, bus = BusSfx, noise = 1, filter = Filt.Band, q = 2, f0 = 2500, f1 = 300, sweep = 0.8, expSweep = true, attack = 0.01, decay = 0.8, gain = 0.35f * 2 });
                    break;
                case "grind":
                    Add(new Voice { start = t, bus = BusSfx, noise = 1, filter = Filt.Band, f0 = 3800, q = 6, decay = 0.1, gain = 0.2f * v * 3 });
                    break;
                case "turn": { int[] iv = { 0, 7, 12, 19, 24 }; for (int i = 0; i < 5; i++) { var b = BlipV(t + (long)(i * 0.35 * sr), 52 + iv[i], 2.5, 0.08f); b.rev = 2; Add(b); } } break;
                case "wisp":
                    {
                        // Each wisp in a chain rings one note higher up a pentatonic run.
                        int[] run = { 0, 3, 5, 7, 10, 12, 15 };
                        int k = Mathf.Clamp((int)v, 0, 6);
                        Blip(t, 79 + run[k], 0.4, 0.09f);
                        var b = BlipV(t, 91 + run[k], 0.3, 0.03f); b.rev = 3; Add(b);
                    }
                    break;
                case "warn":
                    for (int i = 0; i < 3; i++) { var b = BlipV(t + (long)(i * 0.22 * sr), 64, 0.15, 0.15f); b.osc[0].type = Osc.Square; Add(b); }
                    break;
            }
        }

        void Blip(long t, double m, double d, float v) => Add(BlipV(t, m, d, v));
        Voice BlipV(long t, double m, double d, float v) => new Voice { start = t, bus = BusSfx, osc = new[] { new Voice.O { type = Osc.Sine, f0 = Dsp.MidiHz(m) } }, attack = 0.003, decay = d, gain = v };

        public void SetScene(int mode, float speed, bool air, bool avalanche, float hype)
        {
            this.mode = mode; this.speed = speed; this.air = air; this.avalanche = avalanche; this.hype = hype;
        }

        public void SetBeds(float speed, float carve, float rumble, float hum)
        {
            bedSpeed = speed; bedCarve = carve; bedRumble = rumble; bedHum = hum;
        }

        public static string Describe(string style, bool cadence) => cadence ? "Cadence: " + style
            : style == "ufo" ? "liquid drum and bass (chilled)" : style == "dnb" ? "liquid drum and bass" : "progressive metal";
    }
}

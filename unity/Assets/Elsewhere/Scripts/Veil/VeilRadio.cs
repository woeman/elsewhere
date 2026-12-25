using System;
using System.Collections.Generic;
using UnityEngine;
using Elsewhere.Pale;

namespace Elsewhere.Veil
{
    /// <summary>
    /// The valve radio in the Rebethan's cockpit (radio.js + stations.js). Five stations on the 88 to 108 dial,
    /// each composing its placeholder music live (lo-fi jazz, slow ambient, bossa, dub, the Courier beacon),
    /// all through one chain that makes it sound like a worn record on an old set: band-limited, a little wow
    /// and flutter, soft saturation, vinyl crackle, and static and a heterodyne whistle between stations.
    ///
    /// CADENCE'S TRACKS: put audio clips in Resources/Veil/Radio/&lt;station key&gt;/ (lamplight, tidewell,
    /// bossa, rustdub, beacon). A station with clips plays them in order, looping, through the same radio
    /// sound, instead of its generator. Stations keep time while you're tuned away.
    /// </summary>
    public class VeilRadio : MonoBehaviour
    {
        public class Station { public float freq; public string key, name, genre, gen; public AudioClip[] tracks = new AudioClip[0]; public float str; public int ti; }
        public static readonly float[] Band = { 88.0f, 108.0f };
        public readonly List<Station> stations = new List<Station>
        {
            new Station { freq = 90.1f, key = "lamplight", name = "Lamplight 90.1", genre = "Lo-fi elevated jazz · the home station", gen = "jazz" },
            new Station { freq = 94.7f, key = "tidewell", name = "Tidewell 94.7", genre = "Slow ambient for long burns", gen = "ambient" },
            new Station { freq = 99.3f, key = "bossa", name = "Low Orbit Bossa 99.3", genre = "Bossa nova from a pirate relay", gen = "bossa" },
            new Station { freq = 104.5f, key = "rustdub", name = "Rust Dub 104.5", genre = "Dub and echo from the shipyards", gen = "dub" },
            new Station { freq = 107.3f, key = "beacon", name = "The Courier Beacon 107.3", genre = "Navigation chimes and the ship's Morse call sign", gen = "beacon" },
        };

        public float freq = 90.1f, vol = 0.7f, interference;
        public bool on = true;
        public Station locked, best; public float bestStr;

        int rate = 48000;
        AudioSource src; AudioClip carrier;
        Station trackStation;
        // targets set on the main thread, eased on the audio thread
        volatile float tStatic, tWhistle, tWhistleF = 180, tCrackle = 0.5f, tOut;
        readonly float[] tGain = new float[5];
        volatile float tTrackGain;
        float sStatic, sWhistle, sWhistleF = 180, sCrackle = 0.5f, sOut, sTrack; readonly float[] sGain = new float[5];
        volatile bool quiet;

        public static VeilRadio Make(Transform parent)
        {
            var go = new GameObject("Rebethan radio"); go.transform.SetParent(parent, false);
            go.AddComponent<AudioSource>();
            return go.AddComponent<VeilRadio>();
        }

        void Awake()
        {
            rate = AudioSettings.outputSampleRate;
            foreach (var s in stations) { try { s.tracks = Resources.LoadAll<AudioClip>("Veil/Radio/" + s.key); } catch { } }
            BuildChain();
            src = GetComponent<AudioSource>();
            src.playOnAwake = false; src.loop = false; src.spatialBlend = 0; src.volume = 1;
            // with no clip playing, Unity still runs the filter if the source plays a silent loop
            carrier = AudioClip.Create("Radio carrier", rate, 1, rate, false);
            src.clip = carrier; src.loop = true; src.Play();
        }

        // ---------------------------------------------------------------- main thread
        public void Tune(float delta) => freq = Mathf.Clamp(Mathf.Round((freq + delta) * 100) / 100, Band[0], Band[1]);
        public void Seek(int dir)
        {
            var list = new List<float>(); foreach (var s in stations) list.Add(s.freq); list.Sort();
            float? next = null;
            if (dir > 0) { foreach (var f in list) if (f > freq + 0.05f) { next = f; break; } }
            else for (int i = list.Count - 1; i >= 0; i--) if (list[i] < freq - 0.05f) { next = list[i]; break; }
            freq = next ?? (dir > 0 ? list[0] : list[list.Count - 1]);
        }
        public void Toggle() => on = !on;
        public void Volume(float d) => vol = Mathf.Clamp01(vol + d);
        public void Quiet() { quiet = true; on = false; if (src) src.Stop(); }

        void Update()
        {
            if (quiet) return;
            Station b = null; float bs = 0;
            for (int i = 0; i < stations.Count; i++)
            {
                var s = stations[i];
                float d = Mathf.Abs(s.freq - freq);
                float str = Mathf.Pow(Mathf.Max(0, 1 - Mathf.Max(0, d - 0.06f) / 0.38f), 2);
                s.str = str;
                tGain[i] = str * (1 - interference * 0.5f);
                if (str > bs) { bs = str; b = s; }
            }
            Station nearest = stations[0];
            foreach (var s in stations) if (Mathf.Abs(s.freq - freq) < Mathf.Abs(nearest.freq - freq)) nearest = s;
            float dn = Mathf.Abs(nearest.freq - freq);
            tStatic = 0.32f * Mathf.Pow(1 - bs, 1.3f) + 0.015f + interference * 0.25f;
            tWhistle = dn > 0.05f && dn < 0.45f ? 0.012f * (1 - bs * 0.6f) : 0;
            tWhistleF = 180 + dn * 5200;
            tCrackle = 0.55f + interference * 0.6f;
            tOut = on ? vol * 0.9f : 0;
            locked = bs > 0.85f ? b : null; best = b; bestStr = bs;
            // a station with Cadence's tracks: play them through the radio while it's near on the dial
            Station want = null;
            foreach (var s in stations) if (s.tracks.Length > 0 && Mathf.Abs(s.freq - freq) < 0.55f && on) want = s;
            if (want != trackStation)
            {
                trackStation = want;
                if (want != null) { src.clip = want.tracks[want.ti % want.tracks.Length]; src.loop = false; src.Play(); }
                else { src.clip = carrier; src.loop = true; src.Play(); }
            }
            if (trackStation != null && !src.isPlaying) { trackStation.ti++; src.clip = trackStation.tracks[trackStation.ti % trackStation.tracks.Length]; src.Play(); }
            tTrackGain = trackStation != null ? tGain[stations.IndexOf(trackStation)] : 0;
        }

        // ---------------------------------------------------------------- audio thread
        uint seed = 1234567;
        float Rand() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return (seed & 0xFFFFFF) / 16777216f; }
        float Noise() => Rand() * 2 - 1;
        T Pick<T>(T[] a) => a[(int)(Rand() * a.Length) % a.Length];
        static float Mtof(float m) => 440 * Mathf.Pow(2, (m - 69) / 12);

        enum VT { EP, Bass, Brush, Ride, Kick, Rim, Shaker, Vibe, Pad, Bell, Pluck, Lead, Beep }
        class Voice
        {
            public VT type; public double start; public float dur, f, vel, bright, end; public int station; public bool toDelay, live;
            public double p1, p2, p3; public Biquad a = new Biquad(), b = new Biquad();
        }
        readonly Voice[] voices = new Voice[160];
        double clock;   // seconds on the audio thread
        readonly double[] nextStep = new double[5]; readonly bool[] playing = new bool[5];
        double epoch;

        float[] crackle; int crackleI;
        Biquad crackleHp, staticBp, hp, lp, mid, dubLp;
        float[] wow; int wowI; double wowPh, flutPh, whPh;
        float[] dub; int dubI;
        readonly float[] stationBus = new float[5];

        void BuildChain()
        {
            for (int i = 0; i < voices.Length; i++) voices[i] = new Voice();
            crackleHp = new Biquad(Filt.High, 400, 0.707, 0, rate);
            staticBp = new Biquad(Filt.Band, 1700, 0.5, 0, rate);
            hp = new Biquad(Filt.High, 260, 0.7, 0, rate); lp = new Biquad(Filt.Low, 3300, 0.9, 0, rate); mid = new Biquad(Filt.Peak, 1100, 0.7, 4, rate);
            dubLp = new Biquad(Filt.Low, 1800, 0.7, 0, rate);
            wow = new float[(int)(rate * 0.05f)];
            dub = new float[(int)(rate * 60 / 72f * 0.75f)];
            // crackle: low-passed hiss and pops, six seconds looped
            var r = new System.Random(3); int n = rate * 6; crackle = new float[n]; float l = 0;
            for (int i = 0; i < n; i++) { l += ((float)r.NextDouble() * 2 - 1 - l) * 0.08f; crackle[i] = l * 0.05f; }
            for (int k = 0; k < 6 * 22; k++)
            {
                int at = r.Next(n - 200); float amp = r.NextDouble() < 0.15 ? 0.6f : 0.18f * (float)r.NextDouble(); int len = 3 + r.Next(40);
                for (int j = 0; j < len; j++) crackle[at + j] += ((float)r.NextDouble() * 2 - 1) * amp * Mathf.Exp(-j / (len * 0.3f));
            }
        }

        Voice Strike(VT type, int st, double t, float f, float dur, float vel, bool toDelay = false, float bright = 2600)
        {
            Voice v = null;
            foreach (var x in voices) if (!x.live) { v = x; break; }
            if (v == null) return null;
            v.type = type; v.station = st; v.start = t; v.f = f; v.dur = dur; v.vel = vel; v.toDelay = toDelay; v.bright = bright; v.live = true;
            v.p1 = v.p2 = v.p3 = 0;
            switch (type)
            {
                case VT.EP: v.end = dur + 1.5f; break;
                case VT.Bass: v.end = dur + 0.6f; v.a = new Biquad(Filt.Low, 700, 0.707, 0, rate); break;
                case VT.Brush: v.end = 0.6f; v.a = new Biquad(Filt.Band, 3200, 0.6, 0, rate); break;
                case VT.Ride: v.end = 0.8f; v.a = new Biquad(Filt.High, 6500, 0.707, 0, rate); break;
                case VT.Kick: v.end = 0.5f; break;
                case VT.Rim: v.end = 0.12f; v.a = new Biquad(Filt.Band, 1900, 4, 0, rate); break;
                case VT.Shaker: v.end = 0.1f; v.a = new Biquad(Filt.High, 5200, 0.707, 0, rate); break;
                case VT.Vibe: v.end = dur + 2; break;
                case VT.Pad: v.end = dur + 4; v.a = new Biquad(Filt.Low, 900, 0.5, 0, rate); break;
                case VT.Bell: v.end = 6.4f; break;
                case VT.Pluck: v.end = dur + 0.6f; v.a = new Biquad(Filt.Low, bright, 1.2, 0, rate); break;
                case VT.Lead: v.end = dur + 0.5f; v.a = new Biquad(Filt.Low, 1400, 0.8, 0, rate); v.b = new Biquad(Filt.Band, Mathf.Min(f * 2, rate * 0.45f), 2, 0, rate); break;
                case VT.Beep: v.end = dur + 0.05f; break;
            }
            return v;
        }

        // Web Audio's envelope moves: linear attack, then setTargetAtTime toward sustain, then toward 0 from dur.
        static float Adsr(float t, float a, float peak, float d, float sus, float dur, float rel)
        {
            float g;
            if (t < a) g = peak * t / a;
            else g = sus + (peak - sus) * Mathf.Exp(-(t - a) / d);
            if (t > dur) { float at = dur < a ? peak * dur / a : sus + (peak - sus) * Mathf.Exp(-(dur - a) / d); g = at * Mathf.Exp(-(t - dur) / rel); }
            return g;
        }
        static float Sin(double ph) => Mathf.Sin((float)((ph - Math.Floor(ph)) * Math.PI * 2));
        static float Saw(double ph) => (float)(2 * (ph - Math.Floor(ph)) - 1);
        static float Tri(double ph) { float p = (float)(ph - Math.Floor(ph)); return 1 - 4 * Mathf.Abs(p - 0.5f); }
        static float Sq(double ph) => ph - Math.Floor(ph) < 0.5 ? 1 : -1;

        float Render(Voice v, float t, float dt)
        {
            float f = v.f, vel = v.vel;
            switch (v.type)
            {
                case VT.EP:
                {
                    float idx = f * 0.15f + (f * 1.8f * vel - f * 0.15f) * Mathf.Exp(-t / 0.25f);
                    v.p2 += f * dt; v.p1 += (f + idx * Sin(v.p2)) * dt;
                    float g = Adsr(t, 0.005f, 0.16f * vel, 0.6f, 0.05f * vel, v.dur, 0.25f) + 0.025f * Mathf.Sin(t * 4.8f * Mathf.PI * 2);
                    float s = Sin(v.p1) * g;
                    if (t < 0.3f) { v.p3 += f * 7.1f * dt; s += Sin(v.p3) * Adsr(t, 0.002f, 0.02f * vel, 0.04f, 0, 0.1f, 0.05f); }
                    return s;
                }
                case VT.Bass:
                    v.p1 += f * dt;
                    return v.a.Run(Tri(v.p1) + Sin(v.p1)) * Adsr(t, 0.008f, 0.42f * vel, 0.18f, 0.22f * vel, v.dur, 0.08f);
                case VT.Brush:
                {
                    float g = t < 0.05f ? 0.09f * vel * t / 0.05f : t < 0.06f ? 0.09f * vel : 0.09f * vel * Mathf.Exp(-(t - 0.06f) / 0.09f);
                    return v.a.Run(Noise()) * g;
                }
                case VT.Ride:
                    v.p1 += 5100 * dt;
                    return v.a.Run(Noise()) * 0.06f * vel * Mathf.Exp(-t / 0.16f) + Sq(v.p1) * 0.006f * vel * Mathf.Exp(-t / 0.08f);
                case VT.Kick:
                {
                    float fr = t < 0.14f ? 110 * Mathf.Pow(42 / 110f, t / 0.14f) : 42;
                    v.p1 += fr * dt;
                    float g = t < 0.02f ? 0.55f * vel : 0.55f * vel * Mathf.Exp(-(t - 0.02f) / 0.11f);
                    return Sin(v.p1) * g;
                }
                case VT.Rim:
                    v.p1 += 1650 * dt;
                    return v.a.Run(Noise()) * 0.35f * vel * Mathf.Exp(-t / 0.018f) + (t < 0.06f ? Tri(v.p1) * 0.08f * vel * Mathf.Exp(-t / 0.012f) : 0);
                case VT.Shaker:
                {
                    float g = t < 0.015f ? 0.04f * vel * t / 0.015f : t < 0.02f ? 0.04f * vel : 0.04f * vel * Mathf.Exp(-(t - 0.02f) / 0.025f);
                    return v.a.Run(Noise()) * g;
                }
                case VT.Vibe:
                {
                    v.p1 += f * dt; v.p2 += f * 4 * dt;
                    float g = Adsr(t, 0.004f, 0.12f * vel, 0.9f, 0, v.dur, 0.5f) + 0.04f * Mathf.Sin(t * 5.5f * Mathf.PI * 2) * (t < v.end ? 1 : 0);
                    return (Sin(v.p1) + Sin(v.p2) * 0.2f) * g;
                }
                case VT.Pad:
                {
                    v.p1 += f * 0.99539 * dt; v.p2 += f * 1.00405 * dt;   // detuned -8 and +7 cents
                    float g = t < v.dur * 0.4f ? 0.035f * vel * t / (v.dur * 0.4f) : t < v.dur ? 0.035f * vel : 0.035f * vel * Mathf.Exp(-(t - v.dur) / 1.2f);
                    return v.a.Run(Saw(v.p1) + Saw(v.p2)) * g;
                }
                case VT.Bell:
                    v.p1 += f * dt; v.p2 += f * 2.76f * dt; v.p3 += f * 5.4f * dt;
                    return (Sin(v.p1) * 0.09f * Mathf.Exp(-t / 1.6f) + Sin(v.p2) * 0.04f * Mathf.Exp(-t / 0.7f) + Sin(v.p3) * 0.02f * Mathf.Exp(-t / 0.3f)) * vel;
                case VT.Pluck:
                {
                    v.p1 += f * dt; v.p2 += f * 1.003f * dt;
                    if (((int)(t * rate) & 31) == 0) v.a.Set(Mathf.Max(60, 500 + (v.bright - 500) * Mathf.Exp(-t / 0.12f)), 1.2, 0, rate);
                    return v.a.Run(Saw(v.p1) + Tri(v.p2)) * Adsr(t, 0.003f, 0.1f * vel, 0.2f, 0.015f * vel, v.dur, 0.06f);
                }
                case VT.Lead:
                {
                    v.p2 += 5.2f * dt;
                    v.p1 += (f + f * 0.006f * Sin(v.p2)) * dt;
                    float g = Adsr(t, 0.06f, 0.05f * vel, 0.3f, 0.035f * vel, v.dur, 0.12f);
                    return v.a.Run(Saw(v.p1)) * g + v.b.Run(Noise()) * 0.004f * vel * g;
                }
                case VT.Beep:
                {
                    v.p1 += f * dt;
                    float g = t < 0.008f ? 0.09f * t / 0.008f : t < v.dur ? 0.09f : Mathf.Max(0, 0.09f * (1 - (t - v.dur) / 0.01f));
                    return Sin(v.p1) * g;
                }
            }
            return 0;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (quiet || crackle == null) { Array.Clear(data, 0, data.Length); return; }
            float dt = 1f / rate;
            int n = data.Length / channels;
            double blockEnd = clock + n * dt;
            Pump(blockEnd);
            float k = 1 - Mathf.Exp(-1f / (0.05f * rate)), kOut = 1 - Mathf.Exp(-1f / (0.08f * rate)), kCr = 1 - Mathf.Exp(-1f / (0.1f * rate));
            for (int i = 0; i < data.Length; i += channels)
            {
                float track = 0; for (int c = 0; c < channels; c++) track += data[i + c]; track /= channels;
                sStatic += (tStatic - sStatic) * k; sWhistle += (tWhistle - sWhistle) * k; sWhistleF += (tWhistleF - sWhistleF) * k;
                sCrackle += (tCrackle - sCrackle) * kCr; sOut += (tOut - sOut) * kOut; sTrack += (tTrackGain - sTrack) * k;
                for (int s = 0; s < 5; s++) { sGain[s] += (tGain[s] - sGain[s]) * k; stationBus[s] = 0; }
                float delayIn = 0;
                double now = clock;
                foreach (var v in voices)
                {
                    if (!v.live) continue;
                    float t = (float)(now - v.start);
                    if (t < 0) continue;
                    if (t > v.end) { v.live = false; continue; }
                    float o = Render(v, t, dt);
                    if (v.toDelay) delayIn += o; else stationBus[v.station] += o;
                }
                // the dub station's echo: a tape delay with a darkening feedback loop, back into its own channel
                float echo = dub[dubI];
                float fb = dubLp.Run(echo);
                dub[dubI] = delayIn + fb * 0.55f; dubI = (dubI + 1) % dub.Length;
                stationBus[3] += fb;
                float bus = track * sTrack;
                for (int s = 0; s < 5; s++) bus += stationBus[s] * sGain[s];
                bus += staticBp.Run(Noise()) * sStatic;
                whPh += sWhistleF * dt; bus += Sin(whPh) * sWhistle;
                // wow and flutter: a gently wandering short delay
                wow[wowI] = bus;
                wowPh += 0.55 * dt; flutPh += 7.3 * dt;
                float dly = (0.012f + 0.0011f * Sin(wowPh) + 0.00012f * Sin(flutPh)) * rate;
                float rp = wowI - dly; while (rp < 0) rp += wow.Length;
                int r0 = (int)rp; float fr = rp - r0;
                float w = wow[r0 % wow.Length] * (1 - fr) + wow[(r0 + 1) % wow.Length] * fr;
                wowI = (wowI + 1) % wow.Length;
                float x = mid.Run(lp.Run(hp.Run(w)));
                x = (float)Math.Tanh(x * 2.2f) / 0.97574f;   // tanh(2.2)
                float cr = crackleHp.Run(crackle[crackleI]) * sCrackle; crackleI = (crackleI + 1) % crackle.Length;
                float outS = (x + cr) * sOut;
                for (int c = 0; c < channels; c++) data[i + c] = outS;
                clock += dt;
            }
            if (whPh > 1e6) { whPh %= 1; wowPh %= 1; flutPh %= 1; }
        }

        // Schedule each station's next steps (eighth notes, swung) a little ahead, as radio.js's pump.
        void Pump(double until)
        {
            for (int si = 0; si < 5; si++)
            {
                var s = stations[si];
                bool near = Mathf.Abs(s.freq - freq) < 0.55f && on && s.tracks.Length == 0;
                if (!near) { playing[si] = false; continue; }
                Gen(s.gen, out float beat, out float swing);
                if (!playing[si]) { playing[si] = true; nextStep[si] = Math.Ceiling((clock + 0.05 - epoch) / beat) * 2; }
                for (int guard = 0; guard < 64; guard++)
                {
                    double st = nextStep[si];
                    double t = epoch + Math.Floor(st / 2) * beat + (st % 2) * beat * swing;
                    if (t > until + 0.1) break;
                    if (t >= clock - 0.05) Step(si, s.gen, (int)st, t, beat);
                    nextStep[si] = st + 1;
                }
            }
        }

        static void Gen(string g, out float beat, out float swing)
        {
            switch (g)
            {
                case "jazz": beat = 60 / 74f; swing = 0.64f; break;
                case "bossa": beat = 60 / 132f; swing = 0.5f; break;
                case "dub": beat = 60 / 72f; swing = 0.55f; break;
                case "beacon": beat = 0.24f; swing = 0.5f; break;
                default: beat = 3.2f; swing = 0.5f; break;
            }
        }

        // ---- the generators (radio.js), one eighth note per step
        struct Chord { public int r; public int[] v, s; public int t; }
        static readonly Chord[] JazzProg =
        {
            new Chord { r = 38, v = new[] { 53, 57, 60, 64 }, s = new[] { 62, 64, 65, 67, 69, 72, 74, 76 }, t = 3 },
            new Chord { r = 43, v = new[] { 53, 59, 64, 69 }, s = new[] { 67, 69, 71, 74, 76, 79 }, t = 4 },
            new Chord { r = 36, v = new[] { 52, 55, 59, 62 }, s = new[] { 64, 67, 69, 71, 74, 76 }, t = 4 },
            new Chord { r = 45, v = new[] { 55, 61, 64, 70 }, s = new[] { 64, 67, 69, 70, 73, 76 }, t = 4 },
            new Chord { r = 41, v = new[] { 57, 60, 64, 67 }, s = new[] { 65, 67, 69, 72, 74, 76 }, t = 4 },
            new Chord { r = 40, v = new[] { 56, 62, 67 }, s = new[] { 64, 67, 68, 71, 74 }, t = 4 },
            new Chord { r = 45, v = new[] { 60, 64, 67, 71 }, s = new[] { 69, 71, 72, 74, 76, 79 }, t = 3 },
            new Chord { r = 38, v = new[] { 54, 60, 64, 69 }, s = new[] { 66, 69, 71, 74, 76 }, t = 4 },
        };
        static readonly Chord[] BossaProg =
        {
            new Chord { r = 45, v = new[] { 55, 60, 64, 67 } }, new Chord { r = 38, v = new[] { 54, 60, 64, 69 } }, new Chord { r = 43, v = new[] { 54, 59, 62, 66 } }, new Chord { r = 36, v = new[] { 52, 55, 59, 64 } },
            new Chord { r = 42, v = new[] { 52, 57, 60, 64 } }, new Chord { r = 47, v = new[] { 51, 57, 60, 63 } }, new Chord { r = 40, v = new[] { 55, 59, 62, 66 } }, new Chord { r = 40, v = new[] { 56, 62, 64, 68 } },
        };
        static readonly int[][] BossaComp = { new[] { 1, 3, 4, 6 }, new[] { 1, 3, 5, 6 } }, BossaClave = { new[] { 0, 3, 6 }, new[] { 2, 4 } };
        static readonly int[] BossaMel = { 76, 74, 72, 71, 69, 67, 64 };
        static readonly Chord[] DubProg = { new Chord { r = 43, v = new[] { 55, 58, 62 } }, new Chord { r = 43, v = new[] { 55, 58, 62 } }, new Chord { r = 36, v = new[] { 55, 60, 63 } }, new Chord { r = 38, v = new[] { 54, 57, 62 } } };
        static readonly int[][] AmbChords = { new[] { 48, 55, 62, 64, 71 }, new[] { 45, 52, 60, 64, 67 }, new[] { 41, 48, 57, 64, 67, 71 }, new[] { 43, 50, 57, 59, 66 } };
        static readonly int[] AmbBells = { 72, 74, 76, 79, 81, 83, 86 }, AmbVibes = { 60, 64, 67, 71 };
        static int[] beaconSeq;
        int jazzLast = 74;
        static bool Has(int[] a, int x) { foreach (var y in a) if (y == x) return true; return false; }

        void Step(int si, string gen, int s, double t, float b)
        {
            int bar = s / 8, pos = s % 8;
            switch (gen)
            {
                case "jazz":
                {
                    var c = JazzProg[bar % JazzProg.Length]; var nx = JazzProg[(bar + 1) % JazzProg.Length];
                    if (pos % 2 == 0) Strike(VT.Ride, si, t, 0, 0, 0.8f + Rand() * 0.3f);
                    if (pos == 3 || pos == 7) Strike(VT.Ride, si, t, 0, 0, 0.45f);
                    if (pos == 2 || pos == 6) Strike(VT.Brush, si, t, 0, 0, 1);
                    if (pos == 0 && bar % 2 == 0) Strike(VT.Kick, si, t, 0, 0, 0.35f);
                    if (pos % 2 == 0)
                    {
                        int beat = pos / 2;
                        int note = beat == 0 ? c.r : beat == 1 ? c.r + 7 : beat == 2 ? c.r + c.t + (Rand() < 0.3f ? 12 : 0) : nx.r + (Rand() < 0.5f ? -1 : 1);
                        Strike(VT.Bass, si, t, Mtof(note), b * 0.9f, 0.9f);
                    }
                    if ((pos == 0 && Rand() < 0.75f) || (pos == 3 && Rand() < 0.4f) || (pos == 5 && Rand() < 0.3f))
                    {
                        float dur = pos == 0 ? b * 1.6f : b * 0.4f;
                        for (int i = 0; i < c.v.Length; i++) Strike(VT.EP, si, t + i * 0.012, Mtof(c.v[i]), dur, pos == 0 ? 0.8f : 0.6f);
                    }
                    if (bar % 4 < 3 && Rand() < 0.34f)
                    {
                        int m = Pick(c.s);
                        if (Mathf.Abs(m - jazzLast) > 7) { int bestM = c.s[0]; foreach (var x in c.s) if (Mathf.Abs(x - jazzLast) < Mathf.Abs(bestM - jazzLast)) bestM = x; m = bestM; }
                        jazzLast = m;
                        Strike(VT.Vibe, si, t, Mtof(m + (Rand() < 0.2f ? 12 : 0)), b * (Rand() < 0.5f ? 0.5f : 1), 0.7f);
                    }
                    break;
                }
                case "bossa":
                {
                    var c = BossaProg[bar % BossaProg.Length];
                    Strike(VT.Shaker, si, t, 0, 0, pos % 2 == 1 ? 1 : 0.5f);
                    if (pos == 0) Strike(VT.Bass, si, t, Mtof(c.r), b * 1.5f, 0.8f);
                    if (pos == 4) Strike(VT.Bass, si, t, Mtof(c.r + 7), b * 1.5f, 0.7f);
                    if (Has(BossaComp[bar % 2], pos)) for (int i = 0; i < c.v.Length; i++) Strike(VT.Pluck, si, t + i * 0.008, Mtof(c.v[i]), b * 0.45f, 0.8f, false, 2000);
                    if (Has(BossaClave[bar % 2], pos)) Strike(VT.Rim, si, t, 0, 0, 0.6f);
                    if (bar % 4 >= 2 && pos % 2 == 0 && Rand() < 0.5f) Strike(VT.Lead, si, t, Mtof(Pick(BossaMel)), b * (Rand() < 0.5f ? 1 : 2), 0.8f);
                    break;
                }
                case "dub":
                {
                    var c = DubProg[bar % DubProg.Length];
                    if (pos == 4) Strike(VT.Kick, si, t, 0, 0, 0.9f);
                    if (pos == 2 || pos == 6) Strike(VT.Rim, si, t, 0, 0, 0.7f, Rand() < 0.4f);
                    if (pos % 2 == 1) foreach (var m in c.v) Strike(VT.Pluck, si, t, Mtof(m + 12), 0.12f, 0.9f, Rand() < 0.3f, 3600);
                    int line = pos == 0 || pos == 3 ? 0 : pos == 5 ? 10 : pos == 6 ? 12 : pos == 7 ? 7 : -99;
                    if (line > -99) Strike(VT.Bass, si, t, Mtof(c.r - 12 + line), b * 0.7f, 1.1f);
                    if (bar % 8 >= 6 && pos == 0) Strike(VT.Lead, si, t, Mtof(c.v[2] + 12), b * 2.5f, 1, true);
                    if (pos % 2 == 0) Strike(VT.Shaker, si, t, 0, 0, 0.4f);
                    break;
                }
                case "beacon":
                {
                    if (beaconSeq == null)
                    {
                        var seq = new List<int>();
                        foreach (var code in new[] { ".-.", ".--", "--..." }) { foreach (var sym in code) { seq.Add(sym == '.' ? 1 : 3); seq.Add(-1); } seq.Add(-2); }
                        beaconSeq = seq.ToArray();
                    }
                    int cyc = s % 64;
                    if (cyc == 0) { int[] ms = { 76, 81, 88 }; for (int i = 0; i < 3; i++) Strike(VT.Bell, si, t + i * 0.18, Mtof(ms[i]), 0, 0.9f); }
                    if (cyc >= 8)
                    {
                        int i = cyc - 8, acc = 0;
                        foreach (var v in beaconSeq)
                        {
                            if (acc == i && v > 0) Strike(VT.Beep, si, t, 760, v * 0.11f, 1);
                            acc += Math.Abs(v);
                            if (acc > i) break;
                        }
                    }
                    if (s % 128 == 32) Strike(VT.Pad, si, t, Mtof(57), 6, 0.6f);
                    break;
                }
                default:   // ambient
                {
                    if (s % 4 == 0) foreach (var m in AmbChords[(s / 4) % AmbChords.Length]) Strike(VT.Pad, si, t, Mtof(m), 3.2f * 2.2f, 1);
                    if (Rand() < 0.55f) Strike(VT.Bell, si, t + Rand() * 1.2f, Mtof(Pick(AmbBells)), 0, 0.7f);
                    if (s % 2 == 1 && Rand() < 0.5f) Strike(VT.Vibe, si, t + 0.4f, Mtof(Pick(AmbVibes)), 2.5f, 0.4f);
                    break;
                }
            }
        }
    }
}

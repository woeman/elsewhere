using UnityEngine;

namespace Elsewhere.Realms.ClockworkOrchard
{
    /// <summary>
    /// Procedural PCM soundscape for The Clockwork Orchard.
    /// Generates an atmospheric brass-clockwork escapement bed (soft warm tick-tock &amp; sunset pad),
    /// pocket-watch lid snap + crystal chime, Chronos-Nectar harvest shimmer, Rust-Moth zap,
    /// Gardener Automaton brass voice bell, and Golden Hour Bloom crescendo.
    /// </summary>
    public class ClockworkAudio : MonoBehaviour
    {
        const int SampleRate = 22050;

        AudioSource bedSource;
        AudioSource sfxSource;

        AudioClip watchOpenClip;
        AudioClip nectarClip;
        AudioClip mothZapClip;
        AudioClip gardenerChimeClip;
        AudioClip goldenBloomClip;

        void Awake()
        {
            bedSource = gameObject.AddComponent<AudioSource>();
            bedSource.loop = true;
            bedSource.spatialBlend = 0f;
            bedSource.volume = 0.24f;
            bedSource.playOnAwake = false;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;
            sfxSource.volume = 0.45f;
            sfxSource.playOnAwake = false;

            bedSource.clip = BuildTickingOrchardBed();
            watchOpenClip = BuildWatchOpenClip();
            nectarClip = BuildNectarClip();
            mothZapClip = BuildMothZapClip();
            gardenerChimeClip = BuildGardenerChimeClip();
            goldenBloomClip = BuildGoldenBloomClip();
        }

        public void StartAmbience()
        {
            if (bedSource != null && bedSource.clip != null && !bedSource.isPlaying)
                bedSource.Play();
        }

        public void StopAmbience()
        {
            if (bedSource != null && bedSource.isPlaying)
                bedSource.Stop();
        }

        public void PlayWatchOpen()
        {
            if (sfxSource != null && watchOpenClip != null) sfxSource.PlayOneShot(watchOpenClip, 0.52f);
        }

        public void PlayNectarHarvest()
        {
            if (sfxSource != null && nectarClip != null) sfxSource.PlayOneShot(nectarClip, 0.36f);
        }

        public void PlayMothZap()
        {
            if (sfxSource != null && mothZapClip != null) sfxSource.PlayOneShot(mothZapClip, 0.38f);
        }

        public void PlayGardenerChime()
        {
            if (sfxSource != null && gardenerChimeClip != null) sfxSource.PlayOneShot(gardenerChimeClip, 0.65f);
        }

        public void PlayGoldenBloom()
        {
            if (sfxSource != null && goldenBloomClip != null) sfxSource.PlayOneShot(goldenBloomClip, 0.85f);
        }

        static AudioClip BuildTickingOrchardBed()
        {
            // Seamless 4-second ambient warm brass drone + gentle orchard escapement tick-tock every 0.5 s
            float duration = 4.0f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[count];
            float twoPi = Mathf.PI * 2f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float pad = Mathf.Sin(twoPi * 110.0f * t) * 0.24f
                          + Mathf.Sin(twoPi * 165.0f * t) * 0.16f
                          + Mathf.Sin(twoPi * 247.5f * t) * 0.08f;

                // Soft wooden-brass escapement tick every 0.5s (alternating pitch for tick / tock)
                float beatPos = (t * 2f) % 1f;
                int beatIdx = Mathf.FloorToInt(t * 2f);
                float tickHz = (beatIdx % 2 == 0) ? 1320f : 1046f;
                float tickEnv = Mathf.Exp(-beatPos * 58f);
                float tick = (Mathf.Sin(twoPi * tickHz * beatPos) * 0.55f
                            + Mathf.Sin(twoPi * (tickHz * 2.15f) * beatPos) * 0.25f) * tickEnv * 0.32f;

                data[i] = Mathf.Clamp(pad * 0.55f + tick, -1f, 1f);
            }

            var clip = AudioClip.Create("ClockworkOrchardBed", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildWatchOpenClip()
        {
            float duration = 0.72f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[count];
            float twoPi = Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                // Crisp metallic clasp click at t=0 followed by crystalline pocket-watch chime
                float click = Mathf.Sin(twoPi * 2400f * t) * Mathf.Exp(-t * 95f) * 0.55f;
                float chimeT = Mathf.Max(0f, t - 0.04f);
                float chimeEnv = (t >= 0.04f ? 1f : 0f) * Mathf.Exp(-chimeT * 5.2f);
                float chime = (Mathf.Sin(twoPi * 783.99f * chimeT) * 0.45f
                             + Mathf.Sin(twoPi * 1174.66f * chimeT) * 0.32f
                             + Mathf.Sin(twoPi * 1567.98f * chimeT) * 0.16f) * chimeEnv;
                data[i] = Mathf.Clamp((click + chime) * 0.75f, -1f, 1f);
            }
            var clip = AudioClip.Create("WatchFruitOpen", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildNectarClip()
        {
            float duration = 0.55f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[count];
            float twoPi = Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Clamp01(t / 0.015f) * Mathf.Exp(-t * 7.5f);
                float hz = Mathf.Lerp(660f, 990f, t / duration);
                data[i] = (Mathf.Sin(twoPi * hz * t) * 0.55f + Mathf.Sin(twoPi * hz * 1.5f * t) * 0.25f) * env * 0.65f;
            }
            var clip = AudioClip.Create("ChronosNectarChime", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildMothZapClip()
        {
            float duration = 0.36f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[count];
            float twoPi = Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 11.5f);
                float hz = Mathf.Lerp(880f, 240f, t / duration);
                data[i] = (Mathf.Sin(twoPi * hz * t) * 0.6f + Mathf.Sin(twoPi * hz * 2.02f * t) * 0.3f) * env * 0.6f;
            }
            var clip = AudioClip.Create("RustMothZap", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildGardenerChimeClip()
        {
            // Friendly warm three-note brass celesta arpeggio when Vesper-IX speaks
            float duration = 1.15f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[count];
            float twoPi = Mathf.PI * 2f;
            float[] notes = { 440f, 554.37f, 659.25f };
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float sum = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float nt = t - n * 0.14f;
                    if (nt < 0f) continue;
                    float env = Mathf.Clamp01(nt / 0.015f) * Mathf.Exp(-nt * 3.8f);
                    sum += (Mathf.Sin(twoPi * notes[n] * nt) * 0.45f
                          + Mathf.Sin(twoPi * notes[n] * 2f * nt) * 0.16f) * env;
                }
                data[i] = Mathf.Clamp(sum * 0.72f, -1f, 1f);
            }
            var clip = AudioClip.Create("GardenerVoiceChime", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildGoldenBloomClip()
        {
            float duration = 3.4f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[count];
            float twoPi = Mathf.PI * 2f;
            float[] chord = { 220f, 277.18f, 329.63f, 440f, 554.37f, 659.25f, 880f };
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Clamp01(t / 0.28f) * Mathf.Exp(-t * 0.75f);
                float sum = 0f;
                for (int k = 0; k < chord.Length; k++)
                    sum += Mathf.Sin(twoPi * chord[k] * t) * (0.22f / (1f + k * 0.18f));
                data[i] = Mathf.Clamp(sum * env * 0.85f, -1f, 1f);
            }
            var clip = AudioClip.Create("GoldenHourBloom", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

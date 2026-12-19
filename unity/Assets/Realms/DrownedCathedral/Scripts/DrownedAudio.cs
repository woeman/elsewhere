using UnityEngine;

namespace Elsewhere.Realms.DrownedCathedral
{
    /// <summary>
    /// Procedural PCM soundscape for The Drowned Cathedral.
    /// Synthesises a deep underwater cathedral drone, haunting D-minor submerged bronze bell tolls,
    /// resonance siphon chimes, shade banish bursts, and crypt stone rumbles with zero external audio files.
    /// </summary>
    public class DrownedAudio : MonoBehaviour
    {
        const int SampleRate = 22050;

        AudioSource droneSource;
        AudioSource sfxSource;

        AudioClip[] bellClips;
        AudioClip echoClip;
        AudioClip banishClip;
        AudioClip cryptRumbleClip;
        AudioClip crescendoClip;

        // D-minor / Phrygian cathedral bell fundamentals (Hz)
        static readonly float[] BellFrequencies = { 146.83f, 174.61f, 220.00f, 261.63f, 110.00f };

        void Awake()
        {
            droneSource = gameObject.AddComponent<AudioSource>();
            droneSource.loop = true;
            droneSource.spatialBlend = 0f;
            droneSource.volume = 0.22f;
            droneSource.playOnAwake = false;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;
            sfxSource.volume = 0.48f;
            sfxSource.playOnAwake = false;

            droneSource.clip = BuildUnderwaterDrone();
            bellClips = new AudioClip[BellFrequencies.Length];
            for (int i = 0; i < BellFrequencies.Length; i++)
                bellClips[i] = BuildSubmergedBellClip(BellFrequencies[i], i == 4 ? 4.4f : 3.2f);

            echoClip = BuildEchoChimeClip();
            banishClip = BuildShadeBanishClip();
            cryptRumbleClip = BuildCryptRumbleClip();
            crescendoClip = BuildCrescendoClip();
        }

        public void StartAmbience()
        {
            if (droneSource != null && droneSource.clip != null && !droneSource.isPlaying)
                droneSource.Play();
        }

        public void StopAmbience()
        {
            if (droneSource != null && droneSource.isPlaying)
                droneSource.Stop();
        }

        public void PlayBellToll(int bellIndex, float volumeScale = 1f)
        {
            if (sfxSource == null || bellClips == null || bellClips.Length == 0) return;
            int idx = Mathf.Abs(bellIndex) % bellClips.Length;
            sfxSource.PlayOneShot(bellClips[idx], Mathf.Clamp01(0.75f * volumeScale));
        }

        public void PlayEchoHarvest()
        {
            if (sfxSource != null && echoClip != null)
                sfxSource.PlayOneShot(echoClip, 0.34f);
        }

        public void PlayShadeBanish()
        {
            if (sfxSource != null && banishClip != null)
                sfxSource.PlayOneShot(banishClip, 0.36f);
        }

        public void PlayCryptOpen()
        {
            if (sfxSource != null && cryptRumbleClip != null)
                sfxSource.PlayOneShot(cryptRumbleClip, 0.72f);
        }

        public void PlayCrescendo()
        {
            if (sfxSource != null && crescendoClip != null)
                sfxSource.PlayOneShot(crescendoClip, 0.85f);
        }

        static AudioClip BuildUnderwaterDrone()
        {
            float duration = 6.0f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[count];
            float twoPi = Mathf.PI * 2f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                // Seamless loop frequencies (integer cycles over 6s)
                float lowD = Mathf.Sin(twoPi * 73.5f * t) * 0.38f;
                float fifthA = Mathf.Sin(twoPi * 110.0f * t) * 0.22f;
                float minorF = Mathf.Sin(twoPi * 174.5f * t) * 0.11f;
                float shimmer = Mathf.Sin(twoPi * 293.5f * t) * (0.04f + 0.03f * Mathf.Sin(twoPi * (1f / 6f) * t));
                float waterSwell = 0.78f + 0.22f * Mathf.Sin(twoPi * (2f / 6f) * t);
                data[i] = (lowD + fifthA + minorF + shimmer) * waterSwell * 0.65f;
            }

            var clip = AudioClip.Create("DrownedCathedralDrone", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildSubmergedBellClip(float baseHz, float duration)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[count];
            float twoPi = Mathf.PI * 2f;

            // Classic church bell overtone ratios, damped for underwater resonance
            float[] ratios = { 0.5f, 1.0f, 1.183f, 1.506f, 2.0f, 2.514f };
            float[] amps   = { 0.34f, 0.55f, 0.28f, 0.18f, 0.14f, 0.06f };
            float[] decays = { 0.75f, 1.05f, 1.45f, 1.95f, 2.40f, 3.20f };

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float attack = Mathf.Clamp01(t / 0.028f);
                float waterWobble = 1f + 0.0045f * Mathf.Sin(twoPi * 2.6f * t);
                float sum = 0f;
                for (int h = 0; h < ratios.Length; h++)
                {
                    float env = Mathf.Exp(-t * decays[h]);
                    sum += Mathf.Sin(twoPi * baseHz * ratios[h] * waterWobble * t) * amps[h] * env;
                }
                float tail = Mathf.Clamp01((duration - t) / 0.25f);
                data[i] = Mathf.Clamp(sum * attack * tail * 0.72f, -1f, 1f);
            }

            var clip = AudioClip.Create("DrownedBell_" + Mathf.RoundToInt(baseHz), count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildEchoChimeClip()
        {
            float duration = 0.65f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[count];
            float twoPi = Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Clamp01(t / 0.015f) * Mathf.Exp(-t * 6.2f);
                float s = Mathf.Sin(twoPi * 587.33f * t) * 0.55f + Mathf.Sin(twoPi * 880.0f * t) * 0.35f;
                data[i] = s * env * 0.65f;
            }
            var clip = AudioClip.Create("DrownedEchoChime", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildShadeBanishClip()
        {
            float duration = 0.42f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[count];
            float twoPi = Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-t * 9.5f);
                float sweepHz = Mathf.Lerp(520f, 185f, t / duration);
                float tone = Mathf.Sin(twoPi * sweepHz * t) * 0.55f + Mathf.Sin(twoPi * (sweepHz * 1.5f) * t) * 0.25f;
                data[i] = tone * env * 0.62f;
            }
            var clip = AudioClip.Create("DrownedShadeBanish", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildCryptRumbleClip()
        {
            float duration = 2.6f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[count];
            float twoPi = Mathf.PI * 2f;
            uint seed = 0x51A7E123u;
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                seed = seed * 1664525u + 1013904223u;
                float white = ((seed >> 8) & 0xFFFF) / 32768f - 1f;
                lp = Mathf.Lerp(lp, white, 0.045f);
                float sub = Mathf.Sin(twoPi * 52f * t) * 0.42f + Mathf.Sin(twoPi * 78f * t) * 0.24f;
                float env = Mathf.Clamp01(t / 0.35f) * Mathf.Clamp01((duration - t) / 0.7f);
                data[i] = Mathf.Clamp((lp * 1.4f + sub) * env * 0.7f, -1f, 1f);
            }
            var clip = AudioClip.Create("DrownedCryptRumble", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildCrescendoClip()
        {
            float duration = 3.8f;
            int count = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[count];
            float twoPi = Mathf.PI * 2f;
            float[] chord = { 146.83f, 220.0f, 293.66f, 349.23f, 440.0f, 587.33f };
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Clamp01(t / 0.25f) * Mathf.Exp(-t * 0.72f);
                float sum = 0f;
                for (int k = 0; k < chord.Length; k++)
                    sum += Mathf.Sin(twoPi * chord[k] * t) * (0.24f / (1f + k * 0.22f));
                data[i] = Mathf.Clamp(sum * env * 0.85f, -1f, 1f);
            }
            var clip = AudioClip.Create("DrownedCrescendo", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

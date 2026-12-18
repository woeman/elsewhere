using UnityEngine;

namespace Elsewhere.Realms.GardenOfSleepingGods
{
    /// <summary>
    /// Sparse, reverent procedural dusk soundscape for The Garden of Sleeping Gods:
    /// deep subterranean god-breath resonance, faint lakeside wind whisper, and distant
    /// glassy harmonic overtones. No rhythmic beat, zero external audio assets needed.
    /// </summary>
    public class GardenAudio : MonoBehaviour
    {
        [Range(0f, 0.6f)]
        public float masterVolume = 0.22f;

        AudioSource ambientSource;
        AudioClip generatedClip;

        void Start()
        {
            const int sampleRate = 22050;
            const int seconds = 16;
            int totalSamples = sampleRate * seconds;
            float[] data = new float[totalSamples];

            // Deterministic pseudo-random soft breeze filter state
            uint rng = 0x5A17E3u;
            float windLP1 = 0f, windLP2 = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)sampleRate;
                float cycle = t / seconds; // 0..1 seamless loop

                // Slow 16-second sleeping-god breath swell
                float breathEnv = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(cycle * Mathf.PI * 2f - Mathf.PI * 0.5f));

                // Deep hushed stone resonance (55 Hz A1 + subtle 82.5 Hz fifth + airy 165 Hz harmonic)
                float f1 = Mathf.Sin(2f * Mathf.PI * 55f * t);
                float f2 = Mathf.Sin(2f * Mathf.PI * 82.5f * t + 0.7f) * 0.45f;
                float f3 = Mathf.Sin(2f * Mathf.PI * 165f * t + 1.9f) * 0.14f * (0.5f + 0.5f * Mathf.Sin(cycle * Mathf.PI * 4f));
                float drone = (f1 + f2 + f3) * 0.24f * breathEnv;

                // Soft dusk wind through willow fronds (2-pole low-passed white noise)
                rng = rng * 1664525u + 1013904223u;
                float white = ((rng >> 8) / 8388608f) - 1f;
                windLP1 += 0.032f * (white - windLP1);
                windLP2 += 0.018f * (windLP1 - windLP2);
                float windSwirl = 0.55f + 0.45f * Mathf.Sin(cycle * Mathf.PI * 2f + 1.3f);
                float breeze = windLP2 * 0.65f * windSwirl;

                data[i] = Mathf.Clamp((drone + breeze) * 0.75f, -0.95f, 0.95f);
            }

            generatedClip = AudioClip.Create("GardenDuskAmbience", totalSamples, 1, sampleRate, false);
            generatedClip.SetData(data, 0);

            ambientSource = gameObject.AddComponent<AudioSource>();
            ambientSource.clip = generatedClip;
            ambientSource.loop = true;
            ambientSource.spatialBlend = 0f;
            ambientSource.volume = masterVolume;
            ambientSource.playOnAwake = false;
            ambientSource.Play();
        }

        void OnDestroy()
        {
            if (ambientSource != null) ambientSource.Stop();
            if (generatedClip != null) Destroy(generatedClip);
        }
    }
}

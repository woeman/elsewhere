using UnityEngine;

namespace Elsewhere.Realms.GardenOfSleepingGods
{
    /// <summary>
    /// Procedural dark-fantasy ambient soundscape generated in code (zero external audio files):
    /// deep mineral drone, slow sleeping-god respiration, distant weeping waterfall hush, and
    /// crystalline spore/portal chimes.
    /// </summary>
    public class GardenAudio : MonoBehaviour
    {
        public Transform player;
        public Vector3 waterfallCenter = new Vector3(0f, 12f, 88f);

        AudioSource droneSource;
        AudioSource waterfallSource;
        AudioSource chimeSource;
        AudioClip chimeClip;
        float chimeTimer = 7f;

        void Start()
        {
            droneSource = CreateLoop("GardenDrone", BuildMineralBreathClip(), 0.24f, 0f, transform.position);
            waterfallSource = CreateLoop("TearWaterfallHush", BuildWaterHushClip(), 0.28f, 1f, waterfallCenter);
            waterfallSource.minDistance = 12f;
            waterfallSource.maxDistance = 115f;

            var chimeGo = new GameObject("GardenChime");
            chimeGo.transform.SetParent(transform, false);
            chimeSource = chimeGo.AddComponent<AudioSource>();
            chimeSource.spatialBlend = 0f;
            chimeSource.volume = 0.22f;
            chimeClip = BuildChimeClip();
        }

        void Update()
        {
            chimeTimer -= Time.deltaTime;
            if (chimeTimer <= 0f)
            {
                chimeTimer = Random.Range(9f, 17f);
                if (chimeSource != null && chimeClip != null)
                {
                    float[] notes = { 0.89f, 1.0f, 1.122f, 1.189f, 1.335f, 1.498f };
                    chimeSource.pitch = notes[Random.Range(0, notes.Length)];
                    chimeSource.PlayOneShot(chimeClip, 0.45f);
                }
            }
        }

        public void PlayPortalChime()
        {
            if (chimeSource != null && chimeClip != null)
            {
                chimeSource.pitch = 1.25f;
                chimeSource.PlayOneShot(chimeClip, 0.9f);
            }
        }

        AudioSource CreateLoop(string goName, AudioClip clip, float volume, float spatialBlend, Vector3 pos)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.volume = volume;
            src.spatialBlend = spatialBlend;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.Play();
            return src;
        }

        static AudioClip BuildMineralBreathClip()
        {
            const int rate = 22050;
            const float dur = 12f; // Integer cycles for seamless looping
            int n = (int)(rate * dur);
            var data = new float[n];
            var rng = new System.Random(104729);
            float lp = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                // Slow asymmetric sleeping-god breath swell across the 12-second loop
                float breath = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * t / dur - Mathf.PI * 0.5f);
                float d2 = Mathf.Sin(2f * Mathf.PI * 73.5f * t) * 0.42f;
                float a2 = Mathf.Sin(2f * Mathf.PI * 110.0f * t) * 0.24f;
                float d3 = Mathf.Sin(2f * Mathf.PI * 147.0f * t) * (0.09f + 0.08f * breath);
                float f3 = Mathf.Sin(2f * Mathf.PI * 174.5f * t) * 0.05f * breath;

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.018f;
                float air = lp * (0.20f + 0.35f * breath);

                data[i] = Mathf.Clamp((d2 + a2 + d3 + f3 + air) * 0.34f, -0.95f, 0.95f);
            }
            var clip = AudioClip.Create("GardenMineralBreath", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildWaterHushClip()
        {
            const int rate = 22050;
            const float dur = 6f;
            int n = (int)(rate * dur);
            var data = new float[n];
            var rng = new System.Random(88177);
            float b0 = 0f, b1 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                b0 = 0.96f * b0 + w * 0.04f;
                b1 = 0.85f * b1 + b0 * 0.15f;
                float swell = 0.82f + 0.18f * Mathf.Sin(2f * Mathf.PI * t / dur);
                data[i] = Mathf.Clamp(b1 * 1.9f * swell, -0.9f, 0.9f);
            }
            var clip = AudioClip.Create("GardenWaterfallHush", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildChimeClip()
        {
            const int rate = 22050;
            const float dur = 2.8f;
            int n = (int)(rate * dur);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Min(1f, t / 0.04f) * Mathf.Exp(-t * 1.65f);
                float s = Mathf.Sin(2f * Mathf.PI * 587.33f * t) * 0.55f
                        + Mathf.Sin(2f * Mathf.PI * 880.0f * t) * 0.28f
                        + Mathf.Sin(2f * Mathf.PI * 1175.5f * t) * 0.14f;
                data[i] = s * env * 0.45f;
            }
            var clip = AudioClip.Create("GardenSporeChime", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

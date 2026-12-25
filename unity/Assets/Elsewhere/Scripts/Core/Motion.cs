using UnityEngine;

namespace Elsewhere
{
    /// <summary>Turns its object steadily round a local axis (windmill sails, orrery rings).</summary>
    public class Spinner : MonoBehaviour
    {
        public Vector3 axis = Vector3.up;
        public float degreesPerSecond = 20f;

        void Update() => transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
    }

    /// <summary>Candle, torch and brazier light that wavers.</summary>
    public class Flicker : MonoBehaviour
    {
        Light l;
        float baseIntensity, seed;

        void Start()
        {
            l = GetComponent<Light>();
            baseIntensity = l != null ? l.intensity : 1f;
            seed = Random.value * 100f;
        }

        void Update()
        {
            if (l == null) return;
            float t = Time.time * 7f + seed;
            float n = Mathf.PerlinNoise(t, seed) * 0.6f + Mathf.PerlinNoise(t * 2.7f, seed + 3f) * 0.4f;
            l.intensity = baseIntensity * (0.65f + 0.7f * n);
        }
    }

    /// <summary>A drop of water that falls from the dungeon ceiling, again and again.</summary>
    public class Drip : MonoBehaviour
    {
        public float top, bottom;
        public float every = 2.5f;
        float t;

        void Start() => t = Random.value * every;

        void Update()
        {
            t += Time.deltaTime;
            float fall = Mathf.Sqrt(2f * (top - bottom) / 9.8f);
            float k = t % every;
            var p = transform.position;
            p.y = k < fall ? top - 0.5f * 9.8f * k * k : top;
            transform.position = p;
            transform.localScale = Vector3.one * (k < fall ? 1f : 0.0f);
        }
    }

    /// <summary>Crows circling high over the castle.</summary>
    public class CrowCircle : MonoBehaviour
    {
        public Vector3 centre;
        public float radius = 14f, height = 10f, speed = 0.25f, phase;

        void Update()
        {
            float a = phase + Time.time * speed;
            var p = centre + new Vector3(Mathf.Cos(a) * radius, height + Mathf.Sin(a * 2.3f) * 1.5f, Mathf.Sin(a) * radius);
            var ahead = centre + new Vector3(Mathf.Cos(a + 0.1f) * radius, height, Mathf.Sin(a + 0.1f) * radius);
            transform.position = p;
            transform.rotation = Quaternion.LookRotation(ahead - p) * Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 9f + phase) * 12f);
        }
    }

    /// <summary>A rat that scurries back and forth along a wall.</summary>
    public class Scurry : MonoBehaviour
    {
        public Vector3 a, b;
        public float speed = 1.6f;
        float t;

        void Update()
        {
            t += Time.deltaTime * speed / Mathf.Max(0.1f, Vector3.Distance(a, b));
            float k = Mathf.PingPong(t, 1f);
            // Rats stop and start.
            k = Mathf.SmoothStep(0f, 1f, k);
            var p = Vector3.Lerp(a, b, k);
            var dir = (Mathf.Repeat(t, 2f) < 1f) ? (b - a) : (a - b);
            transform.position = p;
            if (dir.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(dir);
        }
    }

    /// <summary>A door that creaks a little on its hinge now and then.</summary>
    public class Creak : MonoBehaviour
    {
        public float swing = 4f;
        Quaternion start;
        float seed;

        void Start() { start = transform.localRotation; seed = Random.value * 10f; }

        void Update()
        {
            float n = Mathf.PerlinNoise(Time.time * 0.3f, seed);
            transform.localRotation = start * Quaternion.Euler(0, (n - 0.5f) * 2f * swing, 0);
        }
    }

    /// <summary>
    /// A low, cold drone near the castle, made in code (two deep tones and a slow tremble),
    /// so the repo needs no sound file. Fades with distance.
    /// </summary>
    public static class Drone
    {
        public static void Add(Transform parent, Vector3 pos)
        {
            const int rate = 44100;
            const float seconds = 8f; // whole cycles of every tone, so it loops without a click
            int n = (int)(rate * seconds);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float trem = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);
                float s = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.5f
                        + Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.3f
                        + Mathf.Sin(2f * Mathf.PI * 110.125f * t) * 0.08f;
                data[i] = s * trem * 0.35f;
            }
            var clip = AudioClip.Create("Castle drone", n, 1, rate, false);
            clip.SetData(data, 0);
            var go = new GameObject("Castle drone");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 8f;
            src.maxDistance = 70f;
            src.volume = 0.35f;   // under the castle's music (Soundscape)
            src.Play();
        }
    }
}

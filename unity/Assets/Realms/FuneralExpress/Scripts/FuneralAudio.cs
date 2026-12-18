using UnityEngine;

namespace Elsewhere.FuneralExpress
{
    /// <summary>
    /// Procedural train soundscape synthesized at startup with zero binary audio assets:
    /// rhythmic bogie rail-clack, deep steam chug, wind that muffles inside carriages and
    /// swells on the roofs, plus a mournful distant brass locomotive horn.
    /// </summary>
    public class FuneralAudio : MonoBehaviour
    {
        public FuneralTrainMotion trainMotion;
        public Transform listenerTarget;

        AudioSource windSource;
        AudioSource rumbleSource;
        AudioSource clackSource;
        AudioSource hornSource;

        AudioLowPassFilter windFilter;
        AudioLowPassFilter clackFilter;

        AudioClip clackClip;
        AudioClip chugClip;
        AudioClip hornClip;

        int lastJointStep;
        int lastChugStep;
        float hornTimer = 18f;
        float interiorSmooth;

        void Start()
        {
            BuildProceduralClips();

            windSource = CreateLoopSource("FuneralWindAudio", BuildNoiseLoop(22050 * 2, 0.045f), 0.16f);
            windFilter = windSource.gameObject.AddComponent<AudioLowPassFilter>();
            windFilter.cutoffFrequency = 680f;

            rumbleSource = CreateLoopSource("FuneralRumbleAudio", BuildDroneLoop(22050 * 2), 0.12f);

            clackSource = CreateOneShotSource("FuneralRailAudio", 0.24f);
            clackSource.clip = clackClip;
            clackFilter = clackSource.gameObject.AddComponent<AudioLowPassFilter>();
            clackFilter.cutoffFrequency = 1400f;

            hornSource = CreateOneShotSource("FuneralHornAudio", 0.18f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float scroll = trainMotion != null ? trainMotion.TrackScroll : Time.time * 38f;

            float inside = ComputeInteriorFactor();
            interiorSmooth = Mathf.Lerp(interiorSmooth, inside, Mathf.Clamp01(dt * 4.5f));

            if (windSource != null)
            {
                windSource.volume = Mathf.Lerp(0.19f, 0.04f, interiorSmooth);
                if (windFilter != null)
                    windFilter.cutoffFrequency = Mathf.Lerp(920f, 210f, interiorSmooth);
            }

            if (clackFilter != null)
                clackFilter.cutoffFrequency = Mathf.Lerp(1650f, 420f, interiorSmooth);

            // Track-joint double clack-clack
            int jointStep = Mathf.FloorToInt(scroll / 14f);
            if (jointStep > lastJointStep)
            {
                lastJointStep = jointStep;
                if (clackSource != null && clackClip != null)
                    clackSource.PlayOneShot(clackClip, 0.65f);
            }

            // Locomotive steam chug scaled by distance to locomotive (+Z ~ 104)
            int chugStep = Mathf.FloorToInt(scroll / 3.4f);
            if (chugStep > lastChugStep)
            {
                lastChugStep = chugStep;
                if (clackSource != null && chugClip != null)
                {
                    float dist = listenerTarget != null ? Mathf.Abs(listenerTarget.position.z - 104f) : 60f;
                    float amp = Mathf.Clamp(22f / (18f + dist), 0.08f, 0.55f);
                    clackSource.PlayOneShot(chugClip, amp);
                }
            }

            // Distant mournful minor-chord horn echoing through the dark otherworld
            hornTimer -= dt;
            if (hornTimer <= 0f)
            {
                hornTimer = 34f;
                if (hornSource != null && hornClip != null)
                    hornSource.PlayOneShot(hornClip, 0.55f);
            }
        }

        float ComputeInteriorFactor()
        {
            if (listenerTarget == null) return 0.5f;
            Vector3 p = listenerTarget.position;
            if (p.y > 7.1f || p.y < 1.8f || Mathf.Abs(p.x) > 3.65f) return 0f;
            if (p.z < -53f || p.z > 98f) return 0.25f;
            return 0.88f;
        }

        AudioSource CreateLoopSource(string goName, AudioClip clip, float volume)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.volume = volume;
            src.spatialBlend = 0f;
            src.Play();
            return src;
        }

        AudioSource CreateOneShotSource(string goName, float volume)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.volume = volume;
            src.spatialBlend = 0f;
            return src;
        }

        void BuildProceduralClips()
        {
            int sr = 22050;

            // Double rail-joint clack (bogie axle 1 + bogie axle 2)
            int clackLen = sr / 3;
            float[] clackData = new float[clackLen];
            for (int i = 0; i < clackLen; i++)
            {
                float t = (float)i / sr;
                float hit1 = Mathf.Exp(-t * 48f) * Mathf.Sin(t * 2f * Mathf.PI * (128f - t * 280f));
                float t2 = t - 0.115f;
                float hit2 = t2 > 0f ? Mathf.Exp(-t2 * 48f) * Mathf.Sin(t2 * 2f * Mathf.PI * (112f - t2 * 240f)) * 0.85f : 0f;
                clackData[i] = Mathf.Clamp((hit1 + hit2) * 0.65f, -1f, 1f);
            }
            clackClip = AudioClip.Create("RailClack", clackLen, 1, sr, false);
            clackClip.SetData(clackData, 0);

            // Soft steam chug puff
            int chugLen = sr / 5;
            float[] chugData = new float[chugLen];
            var rng = new System.Random(1897);
            float lp = 0f;
            for (int i = 0; i < chugLen; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Sin(Mathf.Min(1f, t / 0.025f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 16f);
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.88f + n * 0.12f;
                chugData[i] = Mathf.Clamp(lp * env * 2.4f, -1f, 1f);
            }
            chugClip = AudioClip.Create("SteamChug", chugLen, 1, sr, false);
            chugClip.SetData(chugData, 0);

            // Mournful Gothic D-minor brass train horn (D2 + F2 + A2)
            int hornLen = sr * 3;
            float[] hornData = new float[hornLen];
            for (int i = 0; i < hornLen; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Clamp01(t / 0.35f) * Mathf.Exp(-Mathf.Max(0f, t - 0.85f) * 1.25f);
                float bend = 1f - 0.015f * Mathf.Clamp01(t / 2.6f);
                float s = Mathf.Sin(2f * Mathf.PI * 110f * bend * t) * 0.45f
                        + Mathf.Sin(2f * Mathf.PI * 130.81f * bend * t) * 0.35f
                        + Mathf.Sin(2f * Mathf.PI * 164.81f * bend * t) * 0.25f
                        + Mathf.Sin(2f * Mathf.PI * 220f * bend * t) * 0.12f;
                hornData[i] = Mathf.Clamp(s * env * 0.45f, -1f, 1f);
            }
            hornClip = AudioClip.Create("DistantHorn", hornLen, 1, sr, false);
            hornClip.SetData(hornData, 0);
        }

        static AudioClip BuildNoiseLoop(int samples, float smoothing)
        {
            float[] data = new float[samples];
            var rng = new System.Random(42);
            float last = 0f;
            for (int i = 0; i < samples; i++)
            {
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                last = (last + smoothing * w) / (1f + smoothing);
                data[i] = Mathf.Clamp(last * 2.8f, -1f, 1f);
            }
            // Crossfade tail into start for seamless looping
            int fade = 512;
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                data[i] = Mathf.Lerp(data[samples - fade + i], data[i], k);
            }
            var clip = AudioClip.Create("WindLoop", samples, 1, 22050, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildDroneLoop(int samples)
        {
            float[] data = new float[samples];
            int sr = 22050;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float s = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.42f
                        + Mathf.Sin(2f * Mathf.PI * 73.42f * t) * 0.28f
                        + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.18f;
                data[i] = s * 0.35f;
            }
            var clip = AudioClip.Create("MoorDrone", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

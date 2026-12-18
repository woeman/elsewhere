using UnityEngine;

namespace Elsewhere.Realms.GardenOfSleepingGods
{
    /// <summary>
    /// Eerie nocturnal garden flower that smoothly unfurls its hinged petals,
    /// swells with inner bioluminescent glow, and releases wisps of glowing pollen
    /// as the warlock walks near — then languidly curls closed once the warlock passes.
    /// </summary>
    public class GardenReactiveFlower : MonoBehaviour
    {
        [Header("Proximity Behaviour")]
        public float openStartDistance = 9.2f;
        public float fullOpenDistance = 3.0f;
        public float openSpeed = 1.65f;
        public float closeSpeed = 0.52f;

        [Header("Hinged Petals & Head")]
        public Transform headPivot;
        public Transform[] petals;
        [Tooltip("Outward petal pitch angle in degrees when fully closed vs fully open.")]
        public float closedPitch = 14f;
        public float openPitch = 70f;
        public float idleSwayDegrees = 2.8f;

        [Header("Bioluminescent Core")]
        public Renderer coreRenderer;
        public Color closedEmission = new Color(0.22f, 0.14f, 0.16f, 1f);
        public Color openEmission = new Color(1.65f, 1.12f, 0.66f, 1f);
        public Light optionalGlowLight;
        public float maxGlowLightIntensity = 18f;
        public ParticleSystem pollenEmitter;

        float openness;
        float phaseSeed;
        Quaternion headBaseRot;
        float[] petalYaws;
        MaterialPropertyBlock mpb;
        bool emittedBurst;

        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            phaseSeed = (transform.position.x * 0.37f + transform.position.z * 0.53f) % 6.28318f;
            if (headPivot != null) headBaseRot = headPivot.localRotation;

            if (petals != null && petals.Length > 0)
            {
                petalYaws = new float[petals.Length];
                for (int i = 0; i < petals.Length; i++)
                {
                    if (petals[i] != null)
                        petalYaws[i] = petals[i].localEulerAngles.y;
                }
            }

            mpb = new MaterialPropertyBlock();
            ApplyPose(0f);
        }

        void Update()
        {
            Transform viewer = null;
            if (WarlockController.Current != null)
                viewer = WarlockController.Current.transform;
            else if (Camera.main != null)
                viewer = Camera.main.transform;

            float target = 0.08f; // slightly parted eerie dusk bud at rest
            if (viewer != null)
            {
                Vector3 delta = viewer.position - transform.position;
                delta.y *= 0.45f;
                float dist = delta.magnitude;
                float prox = Mathf.InverseLerp(openStartDistance, fullOpenDistance, dist);
                target = Mathf.Lerp(0.06f, 1.0f, prox * prox * (3f - 2f * prox));
            }

            float speed = target > openness ? openSpeed : closeSpeed;
            openness = Mathf.MoveTowards(openness, target, speed * Time.deltaTime);

            // Release a delicate puff of glowing pollen once the flower blooms open
            if (pollenEmitter != null)
            {
                if (openness > 0.62f && !emittedBurst)
                {
                    pollenEmitter.Emit(6);
                    emittedBurst = true;
                }
                else if (openness < 0.28f)
                {
                    emittedBurst = false;
                }
            }

            ApplyPose(openness);
        }

        void ApplyPose(float amount)
        {
            float t = Time.time;
            float gentlePulse = 0.5f + 0.5f * Mathf.Sin(t * 0.9f + phaseSeed);

            if (headPivot != null)
            {
                float nod = Mathf.Sin(t * 0.65f + phaseSeed) * idleSwayDegrees;
                float tilt = Mathf.Cos(t * 0.52f + phaseSeed * 1.4f) * (idleSwayDegrees * 0.8f);
                headPivot.localRotation = headBaseRot * Quaternion.Euler(nod - amount * 6f, 0f, tilt);
            }

            if (petals != null && petalYaws != null)
            {
                for (int i = 0; i < petals.Length; i++)
                {
                    var p = petals[i];
                    if (p == null) continue;
                    // Organic per-petal stagger so outer petals bloom smoothly rather than mechanically
                    float stagger = (i % 2 == 0) ? 0.08f : -0.06f;
                    float localOpen = Mathf.Clamp01(amount + stagger * Mathf.Sin(amount * Mathf.PI));
                    float flutter = Mathf.Sin(t * 1.15f + phaseSeed + i * 0.9f) * (1.2f + localOpen * 2.1f);
                    float pitch = Mathf.Lerp(closedPitch, openPitch, localOpen) + flutter;
                    p.localRotation = Quaternion.Euler(pitch, petalYaws[i], 0f);
                }
            }

            if (coreRenderer != null && mpb != null)
            {
                Color em = Color.Lerp(closedEmission, openEmission, amount) * (0.85f + 0.15f * gentlePulse);
                coreRenderer.GetPropertyBlock(mpb);
                mpb.SetColor(EmissionColorId, em);
                coreRenderer.SetPropertyBlock(mpb);
            }

            if (optionalGlowLight != null)
            {
                optionalGlowLight.intensity = Mathf.Lerp(1.5f, maxGlowLightIntensity, amount) * (0.9f + 0.1f * gentlePulse);
            }
        }
    }
}

using UnityEngine;

namespace Elsewhere.Realms.GardenOfSleepingGods
{
    /// <summary>
    /// Animates a monumental sleeping stone god's slow, deep breath and ripples that
    /// breathing motion organically through all overgrown mossy hedges, roots, and boughs
    /// draped over and beside its slumbering body.
    /// </summary>
    public class GardenGodBreathing : MonoBehaviour
    {
        [Header("Sleeping Cadence")]
        [Tooltip("Full inhale-exhale period in seconds (slow, glacial titan breath).")]
        public float breathPeriod = 14.4f;
        public float phaseOffset = 0f;

        [Header("Stone God Body")]
        public Transform chestRoot;
        public float chestLiftMeters = 0.44f;
        public float chestScalePulse = 0.024f;
        public float chestTiltDegrees = 1.1f;

        [Header("Overgrown Hedges Moved by Breathing")]
        public Transform[] breathingHedges;
        public float hedgeLiftMeters = 0.34f;
        public float hedgeSwayDegrees = 4.2f;
        public float hedgeWaveLag = 0.42f;

        [Header("Draped Roots & Subtle Outstretched Hand")]
        public Transform[] breathingRoots;
        public float rootFlexDegrees = 1.6f;

        [Header("Optional Breath-Lifted Pollen")]
        public ParticleSystem breathPollen;

        Vector3 chestBasePos;
        Vector3 chestBaseScale;
        Quaternion chestBaseRot;

        Vector3[] hedgeBasePos;
        Quaternion[] hedgeBaseRot;
        Vector3[] hedgeBaseScale;
        Vector3[] hedgeOutwardDir;

        Quaternion[] rootBaseRot;
        bool initialized;

        void Awake()
        {
            CaptureBaseTransforms();
        }

        void CaptureBaseTransforms()
        {
            if (initialized) return;

            if (chestRoot != null)
            {
                chestBasePos = chestRoot.localPosition;
                chestBaseScale = chestRoot.localScale;
                chestBaseRot = chestRoot.localRotation;
            }

            if (breathingHedges != null && breathingHedges.Length > 0)
            {
                int n = breathingHedges.Length;
                hedgeBasePos = new Vector3[n];
                hedgeBaseRot = new Quaternion[n];
                hedgeBaseScale = new Vector3[n];
                hedgeOutwardDir = new Vector3[n];
                Vector3 center = chestRoot != null ? chestRoot.position : transform.position;

                for (int i = 0; i < n; i++)
                {
                    var h = breathingHedges[i];
                    if (h == null) continue;
                    hedgeBasePos[i] = h.localPosition;
                    hedgeBaseRot[i] = h.localRotation;
                    hedgeBaseScale[i] = h.localScale;
                    Vector3 outDir = h.position - center;
                    outDir.y = 0f;
                    hedgeOutwardDir[i] = outDir.sqrMagnitude > 0.01f ? outDir.normalized : Vector3.forward;
                }
            }

            if (breathingRoots != null && breathingRoots.Length > 0)
            {
                rootBaseRot = new Quaternion[breathingRoots.Length];
                for (int i = 0; i < breathingRoots.Length; i++)
                {
                    if (breathingRoots[i] != null)
                        rootBaseRot[i] = breathingRoots[i].localRotation;
                }
            }

            initialized = true;
        }

        void Update()
        {
            if (!initialized) CaptureBaseTransforms();

            float omega = Mathf.PI * 2f / Mathf.Max(4f, breathPeriod);
            float t = Time.time * omega + phaseOffset;

            // Asymmetric organic breath curve: slower lingering inhale, deep tranquil exhale rest
            float raw = Mathf.Sin(t);
            float shaped = Mathf.Sin(t - 0.25f * raw);
            float inhale01 = 0.5f + 0.5f * shaped;

            if (chestRoot != null)
            {
                chestRoot.localPosition = chestBasePos + new Vector3(0f, chestLiftMeters * inhale01, 0f);
                float sx = 1f + chestScalePulse * inhale01;
                float sy = 1f + chestScalePulse * 1.45f * inhale01;
                chestRoot.localScale = new Vector3(chestBaseScale.x * sx, chestBaseScale.y * sy, chestBaseScale.z * sx);
                chestRoot.localRotation = chestBaseRot * Quaternion.Euler(chestTiltDegrees * shaped, 0f, 0f);
            }

            if (breathingHedges != null)
            {
                for (int i = 0; i < breathingHedges.Length; i++)
                {
                    var h = breathingHedges[i];
                    if (h == null) continue;

                    float phase = t - i * hedgeWaveLag;
                    float hRaw = Mathf.Sin(phase);
                    float hWave = 0.5f + 0.5f * Mathf.Sin(phase - 0.22f * hRaw);
                    float sway = Mathf.Sin(phase + 0.45f);

                    Vector3 outward = hedgeOutwardDir[i];
                    float lift = hedgeLiftMeters * hWave;
                    float push = hedgeLiftMeters * 0.35f * hWave;

                    // Apply lift + subtle parting drift in local space
                    Vector3 worldDelta = new Vector3(outward.x * push, lift, outward.z * push);
                    Vector3 localDelta = h.parent != null ? h.parent.InverseTransformVector(worldDelta) : worldDelta;
                    h.localPosition = hedgeBasePos[i] + localDelta;

                    // Parting tilt as the sleeping god's ribs swell beneath the hedge bank
                    float sideSign = (i % 2 == 0) ? 1f : -1f;
                    h.localRotation = hedgeBaseRot[i] * Quaternion.Euler(
                        hedgeSwayDegrees * sway,
                        hedgeSwayDegrees * 0.35f * sideSign * hWave,
                        hedgeSwayDegrees * 0.72f * sideSign * sway
                    );

                    float hs = 1f + 0.032f * hWave;
                    h.localScale = new Vector3(hedgeBaseScale[i].x * hs, hedgeBaseScale[i].y * (1f + 0.045f * hWave), hedgeBaseScale[i].z * hs);
                }
            }

            if (breathingRoots != null)
            {
                for (int i = 0; i < breathingRoots.Length; i++)
                {
                    var r = breathingRoots[i];
                    if (r == null) continue;
                    float wave = Mathf.Sin(t - 0.3f - i * 0.25f);
                    r.localRotation = rootBaseRot[i] * Quaternion.Euler(rootFlexDegrees * wave, 0f, rootFlexDegrees * 0.6f * wave);
                }
            }

            if (breathPollen != null)
            {
                var em = breathPollen.emission;
                // Gentle pollen puff lifted on exhale (derivative of inhale going down)
                float exhale = Mathf.Clamp01(-Mathf.Cos(t));
                em.rateOverTime = 2.0f + exhale * 7.5f;
            }
        }
    }
}

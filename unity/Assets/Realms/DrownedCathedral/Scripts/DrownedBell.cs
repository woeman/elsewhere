using UnityEngine;

namespace Elsewhere.Realms.DrownedCathedral
{
    /// <summary>
    /// Submerged gothic bronze cathedral bell. Sways softly beneath the flooded nave water,
    /// expands iridescent chime ripples across the water surface when tolled, and tracks
    /// attunement progress for the realm quest and automatic idle choir loop.
    /// </summary>
    public class DrownedBell : MonoBehaviour
    {
        public string bellName = "Bell of Vespers";
        public int bellIndex;
        public bool isGreatBourdon;
        public Transform bellBody;
        public Light resonanceLight;
        public MeshRenderer glowRingRenderer;
        public float interactRadius = 5.5f;

        [Range(0f, 1f)] public float resonanceCharge;
        public bool IsAttuned { get; private set; }

        static readonly int PulsePosId = Shader.PropertyToID("_DrownedBellPulsePos");
        static readonly int PulseTimeId = Shader.PropertyToID("_DrownedBellPulseTime");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        Quaternion baseRotation;
        float swayPhase;
        float tollAmplitude;
        float tollVelocity;
        float ambientTollTimer;
        MaterialPropertyBlock propBlock;

        void Awake()
        {
            if (bellBody == null) bellBody = transform;
            baseRotation = bellBody.localRotation;
            // Deterministic phase from position (never GetInstanceID in Unity 6000.7)
            Vector3 p = transform.position;
            swayPhase = Mathf.Abs(p.x * 1.37f + p.z * 0.89f) % 6.2831f;
            ambientTollTimer = 7f + (bellIndex * 3.1f);
            propBlock = new MaterialPropertyBlock();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            swayPhase += dt * (isGreatBourdon ? 0.55f : 0.82f);

            // Damped harmonic swing when tolled + subtle underwater current drift
            float restore = -tollAmplitude * 11f - tollVelocity * 1.4f;
            tollVelocity += restore * dt;
            tollAmplitude += tollVelocity * dt;

            float gentleCurrent = Mathf.Sin(swayPhase) * (isGreatBourdon ? 1.8f : 3.2f);
            float swingDeg = gentleCurrent + tollAmplitude * 16f;
            bellBody.localRotation = baseRotation * Quaternion.Euler(swingDeg, 0f, swingDeg * 0.35f);

            // Visual resonance glow scales with charge and attunement
            float glowStrength = IsAttuned ? (1.8f + 0.45f * Mathf.Sin(Time.time * 2.4f + bellIndex)) : (0.35f + resonanceCharge * 1.3f);
            if (resonanceLight != null)
            {
                resonanceLight.color = IsAttuned
                    ? Color.Lerp(DrownedPalette.BiolumeTeal, DrownedPalette.ChimeGold, isGreatBourdon ? 0.65f : 0.25f)
                    : Color.Lerp(DrownedPalette.DeepAmethyst, DrownedPalette.BiolumeTeal, resonanceCharge);
                resonanceLight.intensity = (isGreatBourdon ? 3.8f : 2.2f) * glowStrength;
            }

            if (glowRingRenderer != null)
            {
                glowRingRenderer.GetPropertyBlock(propBlock);
                Color em = IsAttuned
                    ? (isGreatBourdon ? DrownedPalette.ChimeGold : DrownedPalette.BiolumeTeal) * (1.8f + Mathf.Abs(tollAmplitude) * 2.2f)
                    : DrownedPalette.DeepAmethyst * (0.6f + resonanceCharge * 1.4f);
                propBlock.SetColor(EmissionId, em);
                glowRingRenderer.SetPropertyBlock(propBlock);
            }

            // Attuned bells periodically emit quiet underwater pulses on their own
            if (IsAttuned)
            {
                ambientTollTimer -= dt;
                if (ambientTollTimer <= 0f)
                {
                    ambientTollTimer = 14f + bellIndex * 2.5f;
                    EmitWaterRipple(false, null);
                }
            }
        }

        /// <summary>Adds charge from the idle siphon loop or manual warlock tolling.</summary>
        public bool AddResonance(float amount, DrownedAudio audio, out bool justAttuned)
        {
            justAttuned = false;
            if (isGreatBourdon)
            {
                EmitWaterRipple(true, audio);
                return false;
            }

            resonanceCharge = Mathf.Clamp01(resonanceCharge + amount);
            EmitWaterRipple(true, audio);

            if (!IsAttuned && resonanceCharge >= 0.999f)
            {
                IsAttuned = true;
                justAttuned = true;
                return true;
            }
            return false;
        }

        public void AwakenGreatBourdon(DrownedAudio audio)
        {
            IsAttuned = true;
            resonanceCharge = 1f;
            tollVelocity = 2.6f;
            EmitWaterRipple(true, audio);
        }

        public void EmitWaterRipple(bool playSound, DrownedAudio audio)
        {
            tollVelocity += isGreatBourdon ? 1.8f : 2.4f;
            Shader.SetGlobalVector(PulsePosId, new Vector4(transform.position.x, 0.42f, transform.position.z, 1f));
            Shader.SetGlobalFloat(PulseTimeId, Time.time);
            if (playSound && audio != null)
                audio.PlayBellToll(bellIndex, isGreatBourdon ? 1.0f : 0.82f);
        }
    }
}

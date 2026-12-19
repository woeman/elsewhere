using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere.Realms.ClockworkOrchard
{
    /// <summary>
    /// Drives the colossal Slow Mechanical Sunset on the northern horizon of The Clockwork Orchard.
    /// A multi-ringed toothed brass sun-disc crawls smoothly along a sweeping brass meridian track,
    /// ticking its concentric rings and continuously shifting directional light angle, sunset colour,
    /// skybox globals, and twilight fog. Press U to toggle 10x preview speed.
    /// </summary>
    public class ClockworkMechanicalSunset : MonoBehaviour
    {
        [Header("Horizon Orrery Transforms")]
        public Transform sunCarriage;
        public Transform sunOuterGear;
        public Transform sunInnerGear;
        public Transform counterweightGear;
        public Transform sunHaloBillboard;

        [Header("Scene Lighting")]
        public Light sunsetKeyLight;
        public Light twilightRimLight;

        [Header("Cycle Settings")]
        public float cycleSeconds = 210f;
        public float arcCenterZ = 88f;
        public float arcRadiusX = 46f;
        public float arcPeakY = 34f;
        public float arcHorizonY = 6.5f;

        public float SunsetPhase { get; private set; } = 0.26f;
        public bool FastPreview { get; private set; }
        public bool GoldenHourBoost { get; set; }

        static readonly int LiveId = Shader.PropertyToID("_ClockworkSunsetLive");
        static readonly int PhaseId = Shader.PropertyToID("_ClockworkSunsetPhase");
        static readonly int SunDirId = Shader.PropertyToID("_ClockworkSunDir");

        float cycleClock = 0.26f;
        float tickStepAccum;

        public string PhaseLabel
        {
            get
            {
                if (GoldenHourBoost) return "Golden Hour Bloom";
                if (SunsetPhase < 0.30f) return "Gilded Amber Afternoon";
                if (SunsetPhase < 0.62f) return "Slow Mechanical Sunset";
                if (SunsetPhase < 0.84f) return "Crimson Escapement Dusk";
                return "Velvet Twilight Reset";
            }
        }

        public void ToggleFastPreview()
        {
            FastPreview = !FastPreview;
        }

        public void StepSunset(float dt, bool applyAtmosphere)
        {
            float speed = FastPreview ? (10f / cycleSeconds) : (1f / cycleSeconds);
            cycleClock = (cycleClock + dt * speed) % 1f;

            // Smooth pendulum sweep: slowly descends from warm gold (0.12) to deep crimson dusk (0.92) and rewinds smoothly
            float wave = 0.5f - 0.5f * Mathf.Cos(cycleClock * Mathf.PI * 2f);
            SunsetPhase = GoldenHourBoost ? Mathf.Lerp(wave, 0.34f, 0.65f) : wave;

            // Move the colossal mechanical sun carriage along the northern meridian brass arc
            float arcAngle = Mathf.Lerp(26f, 154f, SunsetPhase) * Mathf.Deg2Rad;
            Vector3 sunPos = new Vector3(
                Mathf.Cos(arcAngle) * arcRadiusX,
                Mathf.Lerp(arcHorizonY, arcPeakY, Mathf.Sin(arcAngle)),
                arcCenterZ);

            if (sunCarriage != null)
                sunCarriage.position = sunPos;

            // Concentric toothed sun rings rotate with crisp mechanical escapement ticks!
            tickStepAccum += dt;
            float steppedTime = Mathf.Floor(tickStepAccum) + SmoothTickEase(tickStepAccum - Mathf.Floor(tickStepAccum));
            if (sunOuterGear != null)
                sunOuterGear.localRotation = Quaternion.Euler(0f, 0f, steppedTime * 6f);
            if (sunInnerGear != null)
                sunInnerGear.localRotation = Quaternion.Euler(0f, 0f, -steppedTime * 10.5f);
            if (counterweightGear != null)
                counterweightGear.localRotation = Quaternion.Euler(0f, 0f, steppedTime * 14f);

            if (sunHaloBillboard != null && Camera.main != null)
                sunHaloBillboard.LookAt(Camera.main.transform.position);

            // Push live sun direction and phase to sky & foliage shaders
            Vector3 sunDir = (sunPos - new Vector3(0f, 2f, 4f)).normalized;
            Shader.SetGlobalFloat(LiveId, applyAtmosphere ? 1f : 0f);
            Shader.SetGlobalFloat(PhaseId, SunsetPhase);
            Shader.SetGlobalVector(SunDirId, new Vector4(sunDir.x, sunDir.y, sunDir.z, 0f));

            // Update key directional light angle & sunset warmth
            if (sunsetKeyLight != null)
            {
                sunsetKeyLight.transform.rotation = Quaternion.LookRotation(-sunDir, Vector3.up);
                Color keyCol = Color.Lerp(ClockworkPalette.SunsetGold, ClockworkPalette.SunsetCrimson, SunsetPhase * 0.78f);
                if (GoldenHourBoost) keyCol = Color.Lerp(keyCol, new Color(1.0f, 0.80f, 0.38f), 0.55f);
                sunsetKeyLight.color = keyCol;
                sunsetKeyLight.intensity = Mathf.Lerp(2.15f, 1.18f, SunsetPhase) * (GoldenHourBoost ? 1.2f : 1f);
            }

            if (twilightRimLight != null)
            {
                twilightRimLight.color = Color.Lerp(ClockworkPalette.TwilightPlum, ClockworkPalette.OpalCyan, SunsetPhase * 0.35f);
                twilightRimLight.intensity = Mathf.Lerp(0.55f, 0.92f, SunsetPhase);
            }

            if (applyAtmosphere)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = Color.Lerp(ClockworkPalette.FogWarmSunset, ClockworkPalette.FogDeepDusk, SunsetPhase);
                RenderSettings.fogDensity = ClockworkPalette.FogDensity;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = Color.Lerp(ClockworkPalette.AmbientSkyWarm, ClockworkPalette.AmbientSkyDusk, SunsetPhase);
                RenderSettings.ambientEquatorColor = Color.Lerp(ClockworkPalette.AmbientEqWarm, ClockworkPalette.AmbientEqDusk, SunsetPhase);
                RenderSettings.ambientGroundColor = ClockworkPalette.AmbientGround;
            }
        }

        public void ClearGlobalOverride()
        {
            Shader.SetGlobalFloat(LiveId, 0f);
        }

        static float SmoothTickEase(float t)
        {
            // Crisp mechanical escapement impulse with tiny spring settle
            float clamped = Mathf.Clamp01(t * 4.5f);
            float ease = clamped * clamped * (3f - 2f * clamped);
            float bounce = Mathf.Sin(t * Mathf.PI * 6f) * Mathf.Exp(-t * 9f) * 0.06f;
            return Mathf.Clamp01(ease + bounce);
        }
    }
}

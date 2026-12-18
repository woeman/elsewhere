using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Elsewhere.Realms.GardenOfSleepingGods
{
    /// <summary>
    /// Controls The Garden of Sleeping Gods atmosphere, slowly turning dusk sky colors,
    /// black lake sky reflections, global god-breath pulse, and collider audit bridge.
    /// Never spawns a player or camera and never moves the warlock on load.
    /// Cleanly resets Haven Isle sky, camera clear flags, post-processing, and lighting on return.
    /// </summary>
    public class GardenRealmController : MonoBehaviour
    {
        [Header("Scene References")]
        public Transform gardenRoot;
        public Light duskKeyLight;
        public Light duskRimLight;
        public Material skyboxMaterial;

        [Header("Turning Sky Cycle")]
        [Tooltip("Seconds for a full slow hypnotic rotation through the dusk sky colour cycle.")]
        public float skyCycleSeconds = 96f;
        [Range(0f, 1f)]
        public float startPhase = 0.04f;
        public float fogDensity = 0.0085f;
        public float keyLightIntensity = 2.15f;
        public float rimLightIntensity = 0.65f;

        bool atmosphereCaptured;
        bool restored;
        CameraClearFlags savedClearFlags = CameraClearFlags.SolidColor;
        Color savedBgColor = new Color(0.03f, 0.05f, 0.08f, 1f);
        bool savedPostProcessing;
        bool savedSunEnabled = true;

        float elapsed;

        void OnEnable()
        {
            restored = false;
            CaptureAndApplyCameraState();
            Look.Changed += OnThemeChanged;
        }

        void Start()
        {
            BridgePassablesAndAudit();
            ApplyTurningSky(startPhase);
        }

        void CaptureAndApplyCameraState()
        {
            Camera cam = Look.Cam != null ? Look.Cam : Camera.main;
            if (cam != null && !atmosphereCaptured)
            {
                savedClearFlags = cam.clearFlags;
                savedBgColor = cam.backgroundColor;
                var urpData = cam.GetUniversalAdditionalCameraData();
                if (urpData != null) savedPostProcessing = urpData.renderPostProcessing;
                if (Look.Sun != null) savedSunEnabled = Look.Sun.enabled;
                atmosphereCaptured = true;
            }

            ApplyCameraForGarden(cam);
        }

        void ApplyCameraForGarden(Camera cam)
        {
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                var urpData = cam.GetUniversalAdditionalCameraData();
                if (urpData != null) urpData.renderPostProcessing = true;
            }

            if (Look.Sun != null && Look.Sun != duskKeyLight)
                Look.Sun.enabled = false;

            if (skyboxMaterial != null)
                RenderSettings.skybox = skyboxMaterial;

            if (duskKeyLight != null)
            {
                duskKeyLight.enabled = true;
                RenderSettings.sun = duskKeyLight;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
        }

        void OnThemeChanged(Theme _)
        {
            // Keep the Garden's dusk skybox intact if the player presses T while inside the realm
            if (gameObject.scene.isLoaded && SceneManager.GetActiveScene() == gameObject.scene && !restored)
            {
                ApplyCameraForGarden(Look.Cam != null ? Look.Cam : Camera.main);
                float cycle = startPhase + elapsed / Mathf.Max(10f, skyCycleSeconds);
                ApplyTurningSky(cycle);
            }
        }

        void BridgePassablesAndAudit()
        {
            Transform root = gardenRoot != null ? gardenRoot : transform.root;
            if (root == null) return;

            var markers = root.GetComponentsInChildren<GardenPassable>(true);
            for (int i = 0; i < markers.Length; i++)
            {
                var gp = markers[i];
                if (gp == null) continue;
                var existing = gp.GetComponent<Passable>();
                if (existing == null) existing = gp.gameObject.AddComponent<Passable>();
                existing.why = string.IsNullOrEmpty(gp.why) ? "garden foliage or atmosphere" : gp.why;
            }

            ColliderAudit.Run(root);
        }

        void Update()
        {
            if (restored) return;
            if (SceneManager.GetActiveScene() != gameObject.scene) return;

            elapsed += Time.deltaTime;
            float cycle = startPhase + elapsed / Mathf.Max(10f, skyCycleSeconds);
            ApplyTurningSky(cycle);

            // Global soft breath pulse shared with hedge/foliage shaders (14.4s sleeping rhythm)
            float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * (Mathf.PI * 2f / 14.4f));
            Shader.SetGlobalFloat(GardenPalette.BreathPulseId, breath);
        }

        void ApplyTurningSky(float cycle)
        {
            var s = GardenPalette.EvaluateSky(cycle);
            GardenPalette.PushSkyGlobals(s, true);

            if (skyboxMaterial != null && RenderSettings.skybox != skyboxMaterial)
                RenderSettings.skybox = skyboxMaterial;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = s.FogColor;
            RenderSettings.fogDensity = fogDensity;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = s.AmbientSky;
            RenderSettings.ambientEquatorColor = s.AmbientEquator;
            RenderSettings.ambientGroundColor = s.AmbientGround;

            if (duskKeyLight != null)
            {
                duskKeyLight.color = s.SunColor;
                duskKeyLight.intensity = keyLightIntensity;
                duskKeyLight.transform.rotation = Quaternion.LookRotation(-s.SunDir, Vector3.up);
            }

            if (duskRimLight != null)
            {
                duskRimLight.color = Color.Lerp(s.AuroraA, s.AuroraB, 0.45f) * 1.15f;
                duskRimLight.intensity = rimLightIntensity;
            }
        }

        /// <summary>
        /// Immediately resets skybox, fog, ambient light, sun, and camera back to Haven Isle defaults.
        /// Called both right before returning through the portal and on scene unload.
        /// </summary>
        public void RestoreHomeAtmosphere()
        {
            if (restored) return;
            restored = true;

            Look.Changed -= OnThemeChanged;
            Shader.SetGlobalFloat(GardenPalette.SkyLiveId, 0f);
            Shader.SetGlobalFloat(GardenPalette.BreathPulseId, 0f);

            if (duskKeyLight != null) duskKeyLight.enabled = false;
            if (duskRimLight != null) duskRimLight.enabled = false;

            Camera cam = Look.Cam != null ? Look.Cam : Camera.main;
            if (cam != null)
            {
                cam.clearFlags = atmosphereCaptured ? savedClearFlags : CameraClearFlags.SolidColor;
                if (atmosphereCaptured) cam.backgroundColor = savedBgColor;
                var urpData = cam.GetUniversalAdditionalCameraData();
                if (urpData != null) urpData.renderPostProcessing = atmosphereCaptured && savedPostProcessing;
            }

            if (Look.Sun != null)
            {
                Look.Sun.enabled = atmosphereCaptured ? savedSunEnabled : true;
                RenderSettings.sun = Look.Sun;
            }

            RenderSettings.skybox = null;

            // If we are back on Haven Isle (or leaving the realm), re-apply the island's exact Look theme
            if (!RealmGate.InRealm && Look.Cam != null)
                Look.Set(Mats.Current);
        }

        void OnDisable()
        {
            RestoreHomeAtmosphere();
        }

        void OnDestroy()
        {
            RestoreHomeAtmosphere();
            // Guarantee Haven Isle's camera, skybox, and lighting reset cleanly even after async unload finishes
            if (!RealmGate.InRealm)
            {
                Shader.SetGlobalFloat(GardenPalette.SkyLiveId, 0f);
                Shader.SetGlobalFloat(GardenPalette.BreathPulseId, 0f);
                RenderSettings.skybox = null;

                Camera cam = Look.Cam != null ? Look.Cam : Camera.main;
                if (cam != null)
                {
                    cam.clearFlags = atmosphereCaptured ? savedClearFlags : CameraClearFlags.SolidColor;
                    if (atmosphereCaptured) cam.backgroundColor = savedBgColor;
                    var urpData = cam.GetUniversalAdditionalCameraData();
                    if (urpData != null) urpData.renderPostProcessing = atmosphereCaptured && savedPostProcessing;
                }

                if (Look.Sun != null)
                {
                    Look.Sun.enabled = true;
                    RenderSettings.sun = Look.Sun;
                }

                if (Look.Cam != null)
                    Look.Set(Mats.Current);
            }
        }
    }
}

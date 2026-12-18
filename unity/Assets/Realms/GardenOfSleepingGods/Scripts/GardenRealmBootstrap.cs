using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Elsewhere.Realms.GardenOfSleepingGods
{
    /// <summary>
    /// Boots The Garden of Sleeping Gods when the scene is played: places or spawns the Warlock
    /// at PortalArrival, wires WarlockCamera with URP post-processing active, protects the realm's
    /// twilight fog/sky atmosphere, starts the ambient soundscape, and runs ColliderAudit.
    /// </summary>
    public class GardenRealmBootstrap : MonoBehaviour
    {
        [Header("Scene References")]
        public Transform portalArrival;
        public Transform portalReturn;
        public Material skyboxMaterial;
        public Volume globalVolume;

        [Header("Twilight Atmosphere")]
        public Color fogColor = new Color(0.082f, 0.072f, 0.135f, 1f);
        public float fogDensity = 0.0052f;
        public Color ambientSky = new Color(0.22f, 0.20f, 0.38f, 1f);
        public Color ambientEquator = new Color(0.10f, 0.16f, 0.18f, 1f);
        public Color ambientGround = new Color(0.05f, 0.09f, 0.08f, 1f);

        void Awake()
        {
            ApplyAtmosphere();
        }

        void Start()
        {
            ApplyAtmosphere();

            if (portalArrival == null)
            {
                var found = GameObject.Find("PortalArrival");
                if (found != null) portalArrival = found.transform;
            }
            if (portalReturn == null)
            {
                var found = GameObject.Find("PortalReturn");
                if (found != null) portalReturn = found.transform;
            }

            // Place the Warlock 7.2m forward of PortalArrival so the 3rd-person WarlockCamera (~6m behind)
            // starts cleanly in front of the arrival arch looking straight down the grand vista!
            Vector3 spawnPos = portalArrival != null
                ? portalArrival.position + portalArrival.forward * 7.2f + Vector3.up * 0.25f
                : new Vector3(0f, 3.2f, -51.3f);
            float spawnYaw = portalArrival != null ? portalArrival.eulerAngles.y : 0f;

            // Reuse an existing Warlock if carried across portals, otherwise spawn one for standalone play.
            var body = FindAnyObjectByType<WarlockController>();
            GameObject player;
            if (body == null)
            {
                player = new GameObject("Warlock");
                player.transform.SetPositionAndRotation(spawnPos, Quaternion.Euler(0f, spawnYaw, 0f));
                player.AddComponent<CharacterController>();
                body = player.AddComponent<WarlockController>();
            }
            else
            {
                player = body.gameObject;
                body.Teleport(spawnPos);
                player.transform.rotation = Quaternion.Euler(0f, spawnYaw, 0f);
            }
            body.home = spawnPos;

            // Wire Main Camera with URP post-processing + WarlockCamera.
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 900f;
            cam.clearFlags = CameraClearFlags.Skybox;

            var camData = cam.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null) camData = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.volumeLayerMask = ~0;
            camData.allowHDROutput = true;

            var rig = cam.GetComponent<WarlockCamera>();
            if (rig == null) rig = cam.gameObject.AddComponent<WarlockCamera>();
            rig.target = player.transform;
            rig.body = body;
            rig.yaw = spawnYaw;
            rig.pitch = 9f;
            body.cam = rig;

            // Keep Look.Sun / Look.Cam unbound so the Haven Isle theme switcher does not wipe our twilight sky.
            Look.Sun = null;
            Look.Cam = null;

            // Ensure HUD & procedural ambient audio are running.
            var hud = GetComponent<GardenPlaceHud>();
            if (hud == null) hud = gameObject.AddComponent<GardenPlaceHud>();
            hud.player = player.transform;
            hud.rig = rig;
            hud.body = body;
            hud.portalReturn = portalReturn;

            var audioSys = GetComponent<GardenAudio>();
            if (audioSys == null) audioSys = gameObject.AddComponent<GardenAudio>();
            audioSys.player = player.transform;

            // Ensure all prefab passable markers carry Elsewhere.Passable before running ColliderAudit.
            foreach (var tag in GetComponentsInChildren<GardenPassableTag>(true))
                tag.EnsurePassable();

            // Verify every solid mesh has a collider.
            ColliderAudit.Run(transform);
        }

        public void ApplyAtmosphere()
        {
            if (skyboxMaterial != null) RenderSettings.skybox = skyboxMaterial;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientEquator;
            RenderSettings.ambientGroundColor = ambientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;

            // Ensure non-directional baked lightmaps never inherit stale CombinedDirectional mode on scene load.
            var lms = LightmapSettings.lightmaps;
            if (lms != null && lms.Length > 0 && lms[0].lightmapDir == null)
                LightmapSettings.lightmapsMode = LightmapsMode.NonDirectional;
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Elsewhere.Realms.GardenOfSleepingGods
{
    /// <summary>
    /// Boots The Garden of Sleeping Gods. Through the castle gateway (RealmGate) it leaves the warlock and
    /// camera to the castle and makes the RealmArrival and RealmReturn markers the gateway looks for; played
    /// on its own in the editor it spawns a warlock and camera at the arrival arch. It sets the twilight
    /// fog and sky only while this scene is the active one, starts the soundscape and runs ColliderAudit.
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

        /// <summary>True when the scene is played on its own in the editor, with no castle around it.</summary>
        bool standalone;
        bool atmosphereApplied;
        WarlockCamera borrowedRig;
        bool savedPostProcessing, haveSavedPostProcessing;

        /// <summary>This realm is what the player is in: its own scene is active and, through the gateway, the gateway says so.</summary>
        bool Live => standalone || (RealmGate.InRealm && UnityEngine.SceneManagement.SceneManager.GetActiveScene() == gameObject.scene);

        void Awake()
        {
            standalone = WarlockController.Current == null && FindAnyObjectByType<WarlockController>() == null;

            // The realm spec: no camera of the realm's own. Switch off the one saved in the scene.
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var c in root.GetComponentsInChildren<Camera>(true))
                    if (c.GetComponent<WarlockCamera>() == null) c.gameObject.SetActive(false);

            if (portalArrival == null) portalArrival = FindInScene("PortalArrival");
            if (portalReturn == null) portalReturn = FindInScene("PortalReturn");
            MakeGatewayMarkers();
        }

        Transform FindInScene(string name)
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                var t = Find(root.transform, name);
                if (t != null) return t;
            }
            return null;
        }

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) { var f = Find(t.GetChild(i), name); if (f != null) return f; }
            return null;
        }

        /// <summary>
        /// The castle gateway (RealmGate) looks for RealmArrival and RealmReturn in the scene before the first frame.
        /// Arrival is 7.2 m in front of the arrival arch, facing down the vista (Gemini's own spawn point);
        /// the way home is the return arch itself.
        /// </summary>
        void MakeGatewayMarkers()
        {
            if (FindInScene("RealmArrival") == null)
            {
                var a = new GameObject("RealmArrival").transform;
                a.SetParent(transform, false);
                a.position = SpawnPos();
                a.rotation = Quaternion.Euler(0f, portalArrival != null ? portalArrival.eulerAngles.y : 0f, 0f);
            }
            if (FindInScene("RealmReturn") == null && portalReturn != null)
            {
                var r = new GameObject("RealmReturn").transform;
                r.SetParent(transform, false);
                r.position = portalReturn.position;
            }
        }

        Vector3 SpawnPos() => portalArrival != null
            ? portalArrival.position + portalArrival.forward * 7.2f + Vector3.up * 0.25f
            : new Vector3(0f, 3.2f, -51.3f);

        void OnEnable() { Look.Changed += OnThemeChanged; }
        void OnDisable() { Look.Changed -= OnThemeChanged; }

        void OnThemeChanged(Theme _)
        {
            // The castle's theme key (T) would paint the island's sky over ours; keep the garden's while we're here.
            // When you walk home the realm is no longer live, so Haven Isle keeps its own look.
            if (!Live) return;
            ApplyAtmosphere();
            if (Look.Cam != null) Look.Cam.clearFlags = CameraClearFlags.Skybox;
        }

        void Update()
        {
            if (!atmosphereApplied && Live)
            {
                // First frame with this scene active: the lighting settings written now are the garden's.
                ApplyAtmosphere();
                atmosphereApplied = true;
            }
        }

        void Start()
        {
            float spawnYaw = portalArrival != null ? portalArrival.eulerAngles.y : 0f;
            WarlockController body;
            WarlockCamera rig;
            GameObject player;

            if (!standalone)
            {
                // Through the gateway: it places the warlock and brings him home. Don't move him or change his
                // respawn point, and use the castle's camera rather than making one.
                body = WarlockController.Current != null ? WarlockController.Current : FindAnyObjectByType<WarlockController>();
                player = body.gameObject;
                rig = body.cam != null ? body.cam : FindAnyObjectByType<WarlockCamera>();
                borrowedRig = rig;
                if (rig != null)
                {
                    var c = rig.GetComponent<Camera>();
                    if (c != null)
                    {
                        c.clearFlags = CameraClearFlags.Skybox;
                        var data = c.GetComponent<UniversalAdditionalCameraData>();
                        if (data == null) data = c.gameObject.AddComponent<UniversalAdditionalCameraData>();
                        savedPostProcessing = data.renderPostProcessing;
                        haveSavedPostProcessing = true;
                        data.renderPostProcessing = true;
                    }
                }
            }
            else
            {
                Vector3 spawnPos = SpawnPos();
                player = new GameObject("Warlock");
                player.transform.SetPositionAndRotation(spawnPos, Quaternion.Euler(0f, spawnYaw, 0f));
                player.AddComponent<CharacterController>();
                body = player.AddComponent<WarlockController>();
                body.home = spawnPos;

                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                var cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 900f;
                cam.clearFlags = CameraClearFlags.Skybox;

                var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
                camData.renderPostProcessing = true;
                camData.volumeLayerMask = ~0;
                camData.allowHDROutput = true;

                rig = camGo.AddComponent<WarlockCamera>();
                rig.target = player.transform;
                rig.body = body;
                rig.yaw = spawnYaw;
                rig.pitch = 9f;
                body.cam = rig;
                Look.Cam = cam;
            }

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

        void OnDestroy()
        {
            if (standalone) return;
            // Leave the castle's camera and sky as we found them.
            if (borrowedRig != null && haveSavedPostProcessing)
            {
                var data = borrowedRig.GetComponent<UniversalAdditionalCameraData>();
                if (data != null) data.renderPostProcessing = savedPostProcessing;
            }
            if (skyboxMaterial != null && RenderSettings.skybox == skyboxMaterial)
                RenderSettings.skybox = null;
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

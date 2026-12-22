using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Elsewhere.FuneralExpress
{
    /// <summary>
    /// Master controller for The Funeral Express realm.
    /// Two ways in:
    ///  - Through the castle gateway (RealmGate): the scene loads beside the island. The gateway moves the
    ///    warlock to RealmArrival and brings him home from RealmReturn; this controller leaves him alone and
    ///    uses the castle's camera.
    ///  - Played on its own in the editor: there is no warlock, so this controller makes one and a camera.
    /// It also shifts the weather moods (M), catches the warlock if he falls or is left behind, puts colliders
    /// on the scenery outside the train, and draws the realm's HUD. It only touches lighting, sky and camera
    /// while this scene is the active one, so nothing leaks back to Haven Isle.
    /// </summary>
    public class FuneralRealmController : MonoBehaviour
    {
        [Header("Scene References")]
        public Transform portalArrival;
        public FuneralPortal portalReturn;
        public Transform trainRoot;
        public Light keyMoonLight;
        public FuneralMovingLight movingLight;
        public Material skyboxMaterial;
        public FuneralAudio funeralAudio;

        [Header("Atmosphere")]
        public float moodAutoShiftInterval = 52f;
        public float fallRescueY = -9.5f;

        [Header("Left behind")]
        [Tooltip("Off the train the scenery carries the warlock backwards; past these limits the mist brings him back aboard.")]
        public float leftBehindZ = -165f;
        public float wanderLimitX = 150f;
        public float aheadLimitZ = 220f;

        [Header("Held for Will")]
        [Tooltip("The silent ebony knight in the fifth coach is held back until Will decides who he is (18 Dec 2026).")]
        public bool holdKnight = true;

        WarlockController warlock;
        WarlockCamera warlockCam;
        int moodIndex;
        float moodTimer;
        bool showHelp = true;
        string rescueNotice = "";
        float rescueTimer;

        /// <summary>True when the scene is played on its own, with no castle around it.</summary>
        bool standalone;
        bool atmosphereApplied;
        bool hadPostProcessing, savedPostProcessing;

        GUIStyle panelStyle;
        GUIStyle titleStyle;
        GUIStyle subStyle;
        GUIStyle promptStyle;
        Texture2D panelTex;
        Texture2D borderTex;

        static readonly int SkyTopId = Shader.PropertyToID("_SkyTop");
        static readonly int SkyMidId = Shader.PropertyToID("_SkyMid");
        static readonly int SkyHorizonId = Shader.PropertyToID("_SkyHorizon");
        static readonly int AuroraAId = Shader.PropertyToID("_AuroraA");
        static readonly int AuroraBId = Shader.PropertyToID("_AuroraB");

        /// <summary>This realm is what the player is in: its own scene is active and, through the gateway, the gateway says so.</summary>
        bool Live => standalone || (RealmGate.InRealm && SceneManager.GetActiveScene() == gameObject.scene);

        void Awake()
        {
            standalone = WarlockController.Current == null && FindAnyObjectByType<WarlockController>() == null;

            // The realm spec says the castle's camera is used: switch off any camera saved in this scene.
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var c in root.GetComponentsInChildren<Camera>(true))
                    if (c.GetComponent<WarlockCamera>() == null) c.gameObject.SetActive(false);
        }

        void OnEnable() { Look.Changed += OnElsewhereThemeCycle; }
        void OnDisable() { Look.Changed -= OnElsewhereThemeCycle; }

        void Start()
        {
            if (portalArrival == null)
            {
                var arrivalGo = GameObject.Find("RealmArrival");
                if (arrivalGo != null) portalArrival = arrivalGo.transform;
            }
            if (portalReturn == null)
            {
                var returnGo = GameObject.Find("RealmReturn");
                if (returnGo != null) portalReturn = returnGo.GetComponent<FuneralPortal>();
            }

            BindOrSpawnWarlock();

            if (trainRoot != null)
            {
                if (holdKnight)
                    foreach (var t in trainRoot.GetComponentsInChildren<Transform>(true))
                        if (t.name == "SilentEbonyKnight") t.gameObject.SetActive(false);

                // Bridge FuneralPassable onto Elsewhere.Passable at runtime so ColliderAudit recognizes them cleanly
                foreach (var fp in trainRoot.GetComponentsInChildren<FuneralPassable>(true))
                {
                    if (fp.GetComponent<Passable>() == null)
                        fp.gameObject.AddComponent<Passable>().why = fp.why;
                }
                ColliderAudit.Run(trainRoot);
            }

            var scroller = FindInScene<FuneralWorldScroller>();
            if (scroller != null && scroller.GetComponent<FuneralWorldSolids>() == null)
                scroller.gameObject.AddComponent<FuneralWorldSolids>().Setup(scroller, warlock);
        }

        T FindInScene<T>() where T : Component
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                var c = root.GetComponentInChildren<T>(true);
                if (c != null) return c;
            }
            return null;
        }

        void OnDestroy()
        {
            if (panelTex != null) Destroy(panelTex);
            if (borderTex != null) Destroy(borderTex);
            if (standalone) return;

            // Leave the castle's camera and sky as we found them.
            if (warlockCam != null && hadPostProcessing)
            {
                var camData = warlockCam.GetComponent<UniversalAdditionalCameraData>();
                if (camData != null) camData.renderPostProcessing = savedPostProcessing;
            }
            if (skyboxMaterial != null && RenderSettings.skybox == skyboxMaterial)
                RenderSettings.skybox = null;
        }

        void OnElsewhereThemeCycle(Theme _)
        {
            // Pressing T in the realm shifts the weather instead. The castle's own theme change when you walk
            // home also fires this; by then the realm is no longer live, so the island keeps its own sky.
            if (!Live) return;
            CycleMood();
            ApplyAtmosphereImmediate(FuneralPalette.Moods[moodIndex]);
        }

        void BindOrSpawnWarlock()
        {
            if (!standalone)
            {
                // Through the gateway: it has already placed the warlock (or is about to). Don't move him or
                // change his respawn point; just borrow his camera.
                warlock = WarlockController.Current != null ? WarlockController.Current : FindAnyObjectByType<WarlockController>();
                warlockCam = warlock != null && warlock.cam != null ? warlock.cam : FindAnyObjectByType<WarlockCamera>();
                if (warlockCam != null)
                {
                    var cam = warlockCam.GetComponent<Camera>();
                    if (cam != null)
                    {
                        cam.allowHDR = true;
                        var camData = cam.GetComponent<UniversalAdditionalCameraData>();
                        if (camData == null) camData = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                        hadPostProcessing = true;
                        savedPostProcessing = camData.renderPostProcessing;
                        camData.renderPostProcessing = true;
                    }
                }
                if (funeralAudio != null && warlock != null)
                    funeralAudio.listenerTarget = warlock.transform;
                return;
            }

            Vector3 spawnPos = (portalArrival != null ? portalArrival.position : new Vector3(0f, 2.26f, -50.2f)) + Vector3.up * 0.18f;
            Quaternion spawnRot = portalArrival != null ? portalArrival.rotation : Quaternion.identity;

            var playerGo = new GameObject("Warlock");
            playerGo.transform.SetPositionAndRotation(spawnPos, spawnRot);
            playerGo.AddComponent<CharacterController>();
            warlock = playerGo.AddComponent<WarlockController>();
            warlock.home = spawnPos;

            var camGo = new GameObject("FuneralWarlockCamera");
            var newCam = camGo.AddComponent<Camera>();
            newCam.nearClipPlane = 0.08f;
            newCam.farClipPlane = 1200f;
            newCam.clearFlags = CameraClearFlags.Skybox;
            newCam.allowHDR = true;
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();

            var data = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (data == null) data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.volumeLayerMask = ~0;
            data.renderType = CameraRenderType.Base;

            warlockCam = camGo.AddComponent<WarlockCamera>();
            warlockCam.target = playerGo.transform;
            warlockCam.body = warlock;
            warlockCam.yaw = spawnRot.eulerAngles.y;
            warlockCam.pitch = 7f;
            warlock.cam = warlockCam;
            Look.Cam = newCam;

            if (funeralAudio != null)
                funeralAudio.listenerTarget = warlock.transform;
        }

        void Update()
        {
            if (!Live) return;
            float dt = Time.deltaTime;

            if (!atmosphereApplied)
            {
                // First frame with this scene active: its lighting settings are the ones being written now.
                ApplyAtmosphereImmediate(FuneralPalette.Moods[moodIndex]);
                atmosphereApplied = true;
            }

            // M cycles weather moods manually
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.mKey.wasPressedThisFrame) CycleMood();
                if (kb.f1Key.wasPressedThisFrame) showHelp = !showHelp;
            }
#endif

            moodTimer += dt;
            if (moodTimer >= moodAutoShiftInterval)
            {
                moodTimer = 0f;
                moodIndex = (moodIndex + 1) % FuneralPalette.Moods.Length;
            }

            BlendAtmosphere(FuneralPalette.Moods[moodIndex], Mathf.Clamp01(dt * 0.65f));

            // Safety net: if the warlock leaps into the gorge, or the scenery carries him too far behind
            // (or he flies too far off), the veil mist returns him aboard.
            if (warlock != null)
            {
                Vector3 p = warlock.transform.position;
                bool fell = p.y < fallRescueY;
                bool lost = p.z < leftBehindZ || p.z > aheadLimitZ || Mathf.Abs(p.x) > wanderLimitX;
                if (fell || lost)
                {
                    Vector3 back = portalArrival != null ? portalArrival.position + Vector3.up * 0.18f : new Vector3(0f, 2.35f, -51.5f);
                    warlock.Teleport(back);
                    rescueNotice = fell
                        ? "The veil mist catches you and draws you back aboard the Funeral Express."
                        : "The Funeral Express does not wait. The veil mist draws you back aboard.";
                    rescueTimer = 3.8f;
                }
            }

            if (rescueTimer > 0f)
            {
                rescueTimer -= dt;
                if (rescueTimer <= 0f) rescueNotice = "";
            }
        }

        public void CycleMood()
        {
            moodIndex = (moodIndex + 1) % FuneralPalette.Moods.Length;
            moodTimer = 0f;
        }

        void ApplyAtmosphereImmediate(FuneralPalette.WeatherMood m)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = m.FogColor;
            RenderSettings.fogDensity = m.FogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = m.AmbientSky;
            RenderSettings.ambientEquatorColor = m.AmbientEquator;
            RenderSettings.ambientGroundColor = FuneralPalette.AmbientGround;

            if (skyboxMaterial != null)
            {
                RenderSettings.skybox = skyboxMaterial;
                skyboxMaterial.SetColor(SkyTopId, m.SkyTop);
                skyboxMaterial.SetColor(SkyMidId, m.SkyMid);
                skyboxMaterial.SetColor(SkyHorizonId, m.SkyHorizon);
                skyboxMaterial.SetColor(AuroraAId, m.AuroraTintA);
                skyboxMaterial.SetColor(AuroraBId, m.AuroraTintB);
            }
            if (warlockCam != null)
            {
                var c = warlockCam.GetComponent<Camera>();
                if (c != null) c.clearFlags = CameraClearFlags.Skybox;
            }

            if (keyMoonLight != null)
            {
                keyMoonLight.color = m.KeyColor;
                keyMoonLight.intensity = m.KeyIntensity;
            }

            if (movingLight != null && movingLight.sweepingLight != null)
                movingLight.sweepingLight.color = m.PassingLightColor;
        }

        void BlendAtmosphere(FuneralPalette.WeatherMood m, float k)
        {
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, m.FogColor, k);
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, m.FogDensity, k);
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, m.AmbientSky, k);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, m.AmbientEquator, k);

            if (skyboxMaterial != null)
            {
                skyboxMaterial.SetColor(SkyTopId, Color.Lerp(skyboxMaterial.GetColor(SkyTopId), m.SkyTop, k));
                skyboxMaterial.SetColor(SkyMidId, Color.Lerp(skyboxMaterial.GetColor(SkyMidId), m.SkyMid, k));
                skyboxMaterial.SetColor(SkyHorizonId, Color.Lerp(skyboxMaterial.GetColor(SkyHorizonId), m.SkyHorizon, k));
                skyboxMaterial.SetColor(AuroraAId, Color.Lerp(skyboxMaterial.GetColor(AuroraAId), m.AuroraTintA, k));
                skyboxMaterial.SetColor(AuroraBId, Color.Lerp(skyboxMaterial.GetColor(AuroraBId), m.AuroraTintB, k));
            }

            if (keyMoonLight != null)
            {
                keyMoonLight.color = Color.Lerp(keyMoonLight.color, m.KeyColor, k);
                keyMoonLight.intensity = Mathf.Lerp(keyMoonLight.intensity, m.KeyIntensity, k);
            }

            if (movingLight != null && movingLight.sweepingLight != null)
                movingLight.sweepingLight.color = Color.Lerp(movingLight.sweepingLight.color, m.PassingLightColor, k);
        }

        string CurrentCarriageName()
        {
            if (warlock == null) return "The Funeral Express";
            Vector3 p = warlock.transform.position;
            bool onRoof = p.y > 7.2f;
            string suffix = onRoof ? " — Windswept Roof" : "";

            if (p.z < -53f) return "Rear Observation Veranda" + suffix;
            if (p.z < -34f) return "Arrival Sanctuary Coach" + suffix;
            if (p.z < -6f)  return "Casket & Candelabra Nave" + suffix;
            if (p.z < 22f)  return "Velvet Dining Wake Hall" + suffix;
            if (p.z < 50f)  return "Library & Bioluminescent Conservatory" + suffix;
            if (p.z < 78f)  return "Gallery Coach" + suffix;
            if (p.z < 92f)  return "Coal Tender" + suffix;
            return "Cathedral Funeral Locomotive" + suffix;
        }

        void EnsureGuiStyles()
        {
            if (panelStyle != null) return;

            panelTex = MakeSolidTex(FuneralPalette.UiBackdrop);
            borderTex = MakeSolidTex(FuneralPalette.UiBorder);

            panelStyle = new GUIStyle
            {
                normal = { background = panelTex, textColor = FuneralPalette.UiVellum },
                padding = new RectOffset(14, 14, 10, 10)
            };
            titleStyle = new GUIStyle
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = FuneralPalette.UiVellum }
            };
            subStyle = new GUIStyle
            {
                fontSize = 12,
                wordWrap = true,
                normal = { textColor = FuneralPalette.UiVellumDim }
            };
            promptStyle = new GUIStyle
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { background = panelTex, textColor = FuneralPalette.CandleAmber },
                padding = new RectOffset(16, 16, 8, 8)
            };
        }

        static Texture2D MakeSolidTex(Color c)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, linear: false);
            var c32 = new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.a * 255f), 0, 255));
            tex.SetPixels32(new[] { c32, c32, c32, c32 });
            tex.Apply();
            return tex;
        }

        void DrawFramedPanel(Rect r)
        {
            Color prev = GUI.color;
            GUI.color = FuneralPalette.UiBorder;
            GUI.DrawTexture(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), Texture2D.whiteTexture);
            GUI.color = FuneralPalette.UiBackdrop;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        void OnGUI()
        {
            if (!Live) return;
            EnsureGuiStyles();

            // Top-left Gothic Art Nouveau plaque
            var locRect = new Rect(14, 14, 390, 62);
            DrawFramedPanel(locRect);
            GUI.Label(new Rect(28, 22, 364, 22), CurrentCarriageName(), titleStyle);
            string moodName = FuneralPalette.Moods[moodIndex].Name;
            string viewName = warlockCam != null ? warlockCam.ViewName : "Third person";
            GUI.Label(new Rect(28, 46, 364, 20), $"The Funeral Express  ·  {moodName}  ·  {viewName}", subStyle);

            // Bottom center prompt (portal or rescue notice)
            string activeMsg = !string.IsNullOrEmpty(rescueNotice)
                ? rescueNotice
                : (portalReturn != null && !string.IsNullOrEmpty(portalReturn.StatusMessage)
                    ? portalReturn.StatusMessage
                    : (portalReturn != null ? portalReturn.ActivePrompt : ""));

            if (!string.IsNullOrEmpty(activeMsg))
            {
                var pRect = new Rect(Screen.width * 0.5f - 260f, Screen.height - 68f, 520f, 38f);
                DrawFramedPanel(pRect);
                GUI.Label(pRect, activeMsg, promptStyle);
            }

            // Top-right compact controls hint (F1 hides)
            if (showHelp)
            {
                var hRect = new Rect(Screen.width - 314, 14, 300, 122);
                DrawFramedPanel(hRect);
                GUI.Label(new Rect(hRect.x + 14, hRect.y + 8, 274, 20), "Controls  (F1 hides)", titleStyle);
                GUI.Label(new Rect(hRect.x + 14, hRect.y + 30, 274, 86),
                    "WASD / Stick: Walk & climb roof stairs\n" +
                    "Shift: Sprint  ·  Space: Jump (x5) & Glide\n" +
                    "F: Wing flight  ·  V: Switch camera view\n" +
                    "M or T: Shift weather  ·  H: Back to arrival",
                    subStyle);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Elsewhere.FuneralExpress
{
    /// <summary>
    /// Master controller for The Funeral Express realm.
    /// Binds or spawns the Warlock at PortalArrival, enables URP post-processing on the camera,
    /// manages gothic weather-mood shifts (M or T), guards against falling off the train,
    /// runs ColliderAudit on startup, and draws a restrained Art Nouveau HUD.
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

        WarlockController warlock;
        WarlockCamera warlockCam;
        int moodIndex;
        float moodTimer;
        bool showHelp = true;
        string rescueNotice = "";
        float rescueTimer;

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

        void Start()
        {
            if (portalArrival == null)
            {
                var arrivalGo = GameObject.Find("PortalArrival");
                if (arrivalGo != null) portalArrival = arrivalGo.transform;
            }
            if (portalReturn == null)
            {
                var returnGo = GameObject.Find("PortalReturn");
                if (returnGo != null) portalReturn = returnGo.GetComponent<FuneralPortal>();
            }

            BindOrSpawnWarlock();
            ApplyAtmosphereImmediate(FuneralPalette.Moods[moodIndex]);
            Look.Changed += OnElsewhereThemeCycle;

            if (trainRoot != null)
            {
                // Bridge FuneralPassable onto Elsewhere.Passable at runtime so ColliderAudit recognizes them cleanly
                foreach (var fp in trainRoot.GetComponentsInChildren<FuneralPassable>(true))
                {
                    if (fp.GetComponent<Passable>() == null)
                        fp.gameObject.AddComponent<Passable>().why = fp.why;
                }
                ColliderAudit.Run(trainRoot);
            }
        }

        void OnDestroy()
        {
            Look.Changed -= OnElsewhereThemeCycle;
            if (panelTex != null) Destroy(panelTex);
            if (borderTex != null) Destroy(borderTex);
        }

        void OnElsewhereThemeCycle(Theme _)
        {
            // Keep our custom Funeral Express skybox & shift smoothly between realm weather moods.
            CycleMood();
            if (skyboxMaterial != null)
                RenderSettings.skybox = skyboxMaterial;
            if (warlockCam != null)
            {
                var c = warlockCam.GetComponent<Camera>();
                if (c != null) c.clearFlags = CameraClearFlags.Skybox;
            }
        }

        void BindOrSpawnWarlock()
        {
            Vector3 spawnPos = (portalArrival != null ? portalArrival.position : new Vector3(0f, 2.26f, -50.2f)) + Vector3.up * 0.18f;
            Quaternion spawnRot = portalArrival != null ? portalArrival.rotation : Quaternion.identity;

            warlock = FindAnyObjectByType<WarlockController>();
            Camera mainCam = Camera.main;

            if (warlock == null)
            {
                // Disable any placeholder preview camera before creating the Warlock's camera rig
                if (mainCam != null && mainCam.GetComponent<WarlockCamera>() == null)
                    mainCam.gameObject.SetActive(false);

                var playerGo = new GameObject("Warlock");
                playerGo.transform.SetPositionAndRotation(spawnPos, spawnRot);
                playerGo.AddComponent<CharacterController>();
                warlock = playerGo.AddComponent<WarlockController>();
                warlock.home = spawnPos;

                var camGo = new GameObject("FuneralWarlockCamera");
                var cam = camGo.AddComponent<Camera>();
                cam.nearClipPlane = 0.08f;
                cam.farClipPlane = 1200f;
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.allowHDR = true;
                camGo.tag = "MainCamera";
                camGo.AddComponent<AudioListener>();

                var camData = camGo.GetComponent<UniversalAdditionalCameraData>();
                if (camData == null) camData = camGo.AddComponent<UniversalAdditionalCameraData>();
                camData.renderPostProcessing = true;
                camData.volumeLayerMask = ~0;
                camData.renderType = CameraRenderType.Base;

                warlockCam = camGo.AddComponent<WarlockCamera>();
                warlockCam.target = playerGo.transform;
                warlockCam.body = warlock;
                warlockCam.yaw = spawnRot.eulerAngles.y;
                warlockCam.pitch = 7f;
                warlock.cam = warlockCam;
                Look.Cam = cam;
            }
            else
            {
                warlock.home = spawnPos;
                warlock.Teleport(spawnPos);
                warlockCam = FindAnyObjectByType<WarlockCamera>();
                if (warlockCam != null)
                {
                    warlockCam.yaw = spawnRot.eulerAngles.y;
                    var cam = warlockCam.GetComponent<Camera>();
                    if (cam != null)
                    {
                        cam.clearFlags = CameraClearFlags.Skybox;
                        cam.allowHDR = true;
                        var camData = cam.GetComponent<UniversalAdditionalCameraData>();
                        if (camData == null) camData = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                        camData.renderPostProcessing = true;
                        camData.volumeLayerMask = ~0;
                    }
                }
            }

            if (funeralAudio != null && warlock != null)
                funeralAudio.listenerTarget = warlock.transform;
        }

        void Update()
        {
            float dt = Time.deltaTime;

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

            // Safety net: if the warlock leaps off the rushing train into the abyss, veil mist returns them
            if (warlock != null && warlock.transform.position.y < fallRescueY)
            {
                Vector3 back = portalArrival != null ? portalArrival.position : new Vector3(0f, 2.35f, -51.5f);
                warlock.Teleport(back);
                rescueNotice = "The veil mist catches you and draws you back aboard the Funeral Express.";
                rescueTimer = 3.8f;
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
            if (p.z < 78f)  return "Vigil Gallery of the Ebony Knight" + suffix;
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
                    "M: Shift weather mood  ·  R: Return to Arrival",
                    subStyle);
            }
        }
    }
}

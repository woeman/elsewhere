using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Elsewhere.Realms.ClockworkOrchard
{
    /// <summary>
    /// Master controller for The Clockwork Orchard realm.
    /// Connects cleanly to Elsewhere.RealmGate (no competing camera/player, restores castle
    /// skybox &amp; post-processing in OnDestroy, isolates fog/sky/lighting strictly while Live)
    /// and also runs standalone if opened directly in Unity.
    /// Drives the slow mechanical sunset, Gardener Automaton quest, pocket-watch fruits, and idle loop.
    /// </summary>
    public class ClockworkOrchardController : MonoBehaviour
    {
        [Header("Gateway & Scene References")]
        public Transform realmArrival;
        public ClockworkPortalMarker realmReturnMarker;
        public Material skyboxMaterial;
        public ClockworkMechanicalSunset mechanicalSunset;
        public GardenerAutomaton gardener;
        public ClockworkWatchFruit[] watchFruits;
        public ClockworkIdleOrchardLoop idleLoop;
        public ClockworkAudio clockworkAudio;

        [Header("Bounds & Safety")]
        public float fallRescueY = -12f;

        WarlockController warlock;
        WarlockCamera warlockCam;
        bool standalone;
        bool skyApplied;
        bool haveSavedPostProcessing;
        bool savedPostProcessing;
        bool showHelp = true;

        string activePrompt = "";
        string bannerMsg = "";
        float bannerTimer;

        GUIStyle titleStyle;
        GUIStyle bodyStyle;
        GUIStyle accentStyle;
        GUIStyle dialogueStyle;
        GUIStyle promptStyle;

        bool Live => standalone || (RealmGate.InRealm && SceneManager.GetActiveScene() == gameObject.scene);

        void Awake()
        {
            standalone = WarlockController.Current == null && FindAnyObjectByType<WarlockController>() == null;

            // Realm contract: switch off any saved editor camera when entering from the castle gateway.
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var c in root.GetComponentsInChildren<Camera>(true))
                    if (c.GetComponent<WarlockCamera>() == null) c.gameObject.SetActive(false);
        }

        void OnEnable() { Look.Changed += OnCastleThemeChanged; }
        void OnDisable() { Look.Changed -= OnCastleThemeChanged; }

        void Start()
        {
            BindOrSpawnWarlock();

            if (clockworkAudio == null) clockworkAudio = GetComponent<ClockworkAudio>();
            if (clockworkAudio != null) clockworkAudio.StartAmbience();

            if (idleLoop != null)
            {
                idleLoop.clockworkAudio = clockworkAudio;
                idleLoop.orchardFruits = watchFruits;
                idleLoop.OnQuestMainspringAutoHarvested += HandleQuestMainspringCollected;
                idleLoop.Initialize(warlock != null ? warlock.transform : null);
            }

            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var cp in root.GetComponentsInChildren<ClockworkPassable>(true))
                    cp.EnsurePassable();
                ColliderAudit.Run(root.transform);
            }

            ShowBanner("The Clockwork Orchard — Brass boughs tick beneath a slow mechanical sunset.", 5.5f);
        }

        void BindOrSpawnWarlock()
        {
            if (!standalone)
            {
                warlock = WarlockController.Current != null ? WarlockController.Current : FindAnyObjectByType<WarlockController>();
                warlockCam = warlock != null && warlock.cam != null ? warlock.cam : FindAnyObjectByType<WarlockCamera>();
                if (warlockCam != null)
                {
                    var cam = warlockCam.GetComponent<Camera>();
                    if (cam != null)
                    {
                        cam.clearFlags = CameraClearFlags.Skybox;
                        var data = cam.GetComponent<UniversalAdditionalCameraData>();
                        if (data == null) data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                        savedPostProcessing = data.renderPostProcessing;
                        haveSavedPostProcessing = true;
                        data.renderPostProcessing = true;
                    }
                }
            }
            else
            {
                Vector3 spawnPos = realmArrival != null ? realmArrival.position : new Vector3(0f, 1.85f, -26f);
                float spawnYaw = realmArrival != null ? realmArrival.eulerAngles.y : 0f;

                var playerGo = new GameObject("Warlock");
                playerGo.transform.SetPositionAndRotation(spawnPos, Quaternion.Euler(0f, spawnYaw, 0f));
                playerGo.AddComponent<CharacterController>();
                warlock = playerGo.AddComponent<WarlockController>();
                warlock.home = spawnPos;

                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                var cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 900f;
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.allowHDR = true;

                var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
                camData.renderPostProcessing = true;
                camData.volumeLayerMask = ~0;

                warlockCam = camGo.AddComponent<WarlockCamera>();
                warlockCam.target = playerGo.transform;
                warlockCam.body = warlock;
                warlockCam.yaw = spawnYaw;
                warlockCam.pitch = 7f;
                warlock.cam = warlockCam;
                Look.Cam = cam;
            }
        }

        void OnCastleThemeChanged(Theme _)
        {
            if (!Live) return;
            if (skyboxMaterial != null) RenderSettings.skybox = skyboxMaterial;
            if (Look.Cam != null) Look.Cam.clearFlags = CameraClearFlags.Skybox;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool isLive = Live;

            if (isLive && !skyApplied && skyboxMaterial != null)
            {
                RenderSettings.skybox = skyboxMaterial;
                skyApplied = true;
            }

            if (mechanicalSunset != null)
                mechanicalSunset.StepSunset(dt, isLive);

            if (bannerTimer > 0f) bannerTimer -= dt;

            PollRealmHotkeys();

            if (gardener != null)
                gardener.TickVisuals(warlock != null ? warlock.transform : null, dt);

            if (warlock == null) return;

            if (warlock.transform.position.y < fallRescueY)
            {
                Vector3 safePos = realmArrival != null ? realmArrival.position : new Vector3(0f, 1.85f, -26f);
                warlock.Teleport(safePos);
                ShowBanner("The brass meridian lifts you back to the arrival pergola.", 3.5f);
            }

            if (realmReturnMarker != null)
                realmReturnMarker.UpdateMarker(warlock.transform, standalone, dt);

            UpdateInteractions();
        }

        void PollRealmHotkeys()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f1Key.wasPressedThisFrame) showHelp = !showHelp;
                if (kb.oKey.wasPressedThisFrame && idleLoop != null) idleLoop.ToggleAutoLoop();
                if (kb.uKey.wasPressedThisFrame && mechanicalSunset != null)
                {
                    mechanicalSunset.ToggleFastPreview();
                    ShowBanner(mechanicalSunset.FastPreview
                        ? "Mechanical Sunset set to 10x preview speed (press U for normal slow sweep)"
                        : "Mechanical Sunset restored to slow contemplative sweep", 3.5f);
                }
            }
#endif
        }

        void UpdateInteractions()
        {
            activePrompt = "";
            Vector3 p = warlock.transform.position;
            bool interact = WarlockInput.Interact;

            // 1. Gardener Automaton (Vesper-IX) quest interaction
            if (gardener != null)
            {
                float dg = Vector3.Distance(p, gardener.transform.position);
                if (dg <= gardener.interactRadius)
                {
                    activePrompt = gardener.GetPrompt();
                    if (interact)
                    {
                        bool justCompleted;
                        gardener.Interact(clockworkAudio, out justCompleted);
                        if (justCompleted) TriggerGoldenHourBloom();
                        return;
                    }
                }
            }

            // 2. Pocket-Watch Fruits (Quest Mainsprings + standard harvestable watch-fruits)
            if (watchFruits != null)
            {
                for (int i = 0; i < watchFruits.Length; i++)
                {
                    var f = watchFruits[i];
                    if (f == null) continue;
                    float df = Vector3.Distance(p, f.transform.position);
                    if (df <= f.interactRadius)
                    {
                        if (f.isQuestMainspring && !f.IsQuestCollected)
                        {
                            activePrompt = $"[E / X] Collect Ripened Mainspring: {f.mainspringName}";
                            if (interact && f.CollectQuestMainspring(clockworkAudio))
                            {
                                HandleQuestMainspringCollected(f);
                                return;
                            }
                        }
                        else if (f.ReadyToHarvest)
                        {
                            activePrompt = $"[E / X] Open & harvest {f.fruitTitle}";
                            if (interact && f.HarvestNectar(clockworkAudio))
                            {
                                ShowBanner($"The brass shell clicks open — golden Chronos-Nectar shimmers within.", 2.6f);
                                return;
                            }
                        }
                    }
                }
            }
        }

        void HandleQuestMainspringCollected(ClockworkWatchFruit fruit)
        {
            if (gardener != null)
                gardener.RegisterMainspring(fruit.mainspringName);
        }

        void TriggerGoldenHourBloom()
        {
            if (clockworkAudio != null) clockworkAudio.PlayGoldenBloom();
            if (mechanicalSunset != null) mechanicalSunset.GoldenHourBoost = true;
            if (idleLoop != null) idleLoop.YieldMultiplier = 2f;
            if (watchFruits != null)
            {
                for (int i = 0; i < watchFruits.Length; i++)
                    if (watchFruits[i] != null) watchFruits[i].ForceGoldenBloom = true;
            }
            ShowBanner("Golden Hour Bloom! Every pocket-watch fruit opens in unison (2x Chronos-Nectar).", 6.5f);
        }

        void ShowBanner(string msg, float seconds)
        {
            bannerMsg = msg;
            bannerTimer = seconds;
        }

        string CurrentAreaName()
        {
            if (warlock == null) return "The Clockwork Orchard";
            Vector3 p = warlock.transform.position;
            if (p.z < -20f) return "Arrival Pergola & Brass Gateway";
            if (Vector3.Distance(new Vector2(p.x, p.z), new Vector2(8.5f, 6.0f)) < 8.5f)
                return "Vesper-IX's Conservatory Gazebo";
            if (p.z > 24f) return "Northern Meridian Overlook";
            return "Grove of Ticking Brass Trees";
        }

        void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle { fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = ClockworkPalette.UiTitle } };
            bodyStyle = new GUIStyle { fontSize = 12, wordWrap = true, normal = { textColor = ClockworkPalette.UiMuted } };
            accentStyle = new GUIStyle { fontSize = 12, fontStyle = FontStyle.Bold, wordWrap = true, normal = { textColor = ClockworkPalette.UiAccent } };
            dialogueStyle = new GUIStyle { fontSize = 13, wordWrap = true, normal = { textColor = ClockworkPalette.UiTitle } };
            promptStyle = new GUIStyle
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = ClockworkPalette.UiPrompt }
            };
        }

        static void DrawPanel(Rect r)
        {
            Color prev = GUI.color;
            GUI.color = ClockworkPalette.UiBorder;
            GUI.DrawTexture(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), Texture2D.whiteTexture);
            GUI.color = ClockworkPalette.UiBackdrop;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        void OnGUI()
        {
            if (!Live) return;
            EnsureStyles();

            // Top-left realm, sunset, quest & idle loop status plaque
            var mainRect = new Rect(14f, 14f, 446f, 152f);
            DrawPanel(mainRect);
            string sunPhase = mechanicalSunset != null ? mechanicalSunset.PhaseLabel : "Mechanical Sunset";
            GUI.Label(new Rect(26f, 22f, 422f, 22f), $"{CurrentAreaName()}  ·  {sunPhase}", titleStyle);

            if (gardener != null)
                GUI.Label(new Rect(26f, 46f, 422f, 34f), gardener.GetQuestTrackerLine(), accentStyle);

            if (idleLoop != null)
            {
                string mode = idleLoop.AutoLoopEnabled ? "AUTO-HARVEST ACTIVE" : "PAUSED (O)";
                GUI.Label(new Rect(26f, 86f, 422f, 20f),
                    $"Escapement Lv.{idleLoop.EscapementLevel}  ·  Nectar: {idleLoop.NectarGathered}  ·  Fruits: {idleLoop.FruitsHarvested}  ·  Moths: {idleLoop.MothsCleared}  [{mode}]",
                    bodyStyle);
                GUI.Label(new Rect(26f, 110f, 422f, 36f), idleLoop.LastActionText, bodyStyle);
            }

            // Vesper-IX dialogue box when speaking
            if (gardener != null && !string.IsNullOrEmpty(gardener.ActiveDialogue))
            {
                var dRect = new Rect(Screen.width * 0.5f - 330f, Screen.height - 160f, 660f, 84f);
                DrawPanel(dRect);
                GUI.Label(new Rect(dRect.x + 14f, dRect.y + 10f, dRect.width - 28f, dRect.height - 20f),
                    gardener.ActiveDialogue, dialogueStyle);
            }

            // Bottom center prompt or banner
            string msg = bannerTimer > 0f
                ? bannerMsg
                : (!string.IsNullOrEmpty(activePrompt)
                    ? activePrompt
                    : (realmReturnMarker != null ? realmReturnMarker.ActivePrompt : ""));

            if (!string.IsNullOrEmpty(msg))
            {
                var pRect = new Rect(Screen.width * 0.5f - 300f, Screen.height - 64f, 600f, 38f);
                DrawPanel(pRect);
                GUI.Label(pRect, msg, promptStyle);
            }

            if (showHelp)
            {
                var hRect = new Rect(Screen.width - 320f, 14f, 306f, 122f);
                DrawPanel(hRect);
                GUI.Label(new Rect(hRect.x + 12f, hRect.y + 8f, 282f, 20f), "Clockwork Orchard  (F1 hides)", titleStyle);
                GUI.Label(new Rect(hRect.x + 12f, hRect.y + 30f, 282f, 86f),
                    "WASD / Stick: Explore the brass terraces\n" +
                    "E / X: Talk to Vesper-IX / open Watch-Fruits\n" +
                    "O: Pause / resume automatic idle harvest\n" +
                    "U: Toggle 10x mechanical sunset preview\n" +
                    "Walk through the arrival arch to go home",
                    bodyStyle);
            }
        }

        void OnDestroy()
        {
            if (idleLoop != null)
                idleLoop.OnQuestMainspringAutoHarvested -= HandleQuestMainspringCollected;
            if (clockworkAudio != null)
                clockworkAudio.StopAmbience();
            if (mechanicalSunset != null)
                mechanicalSunset.ClearGlobalOverride();

            if (standalone) return;

            if (warlockCam != null && haveSavedPostProcessing)
            {
                var cam = warlockCam.GetComponent<Camera>();
                if (cam != null)
                {
                    var data = cam.GetComponent<UniversalAdditionalCameraData>();
                    if (data != null) data.renderPostProcessing = savedPostProcessing;
                }
            }
            if (skyboxMaterial != null && RenderSettings.skybox == skyboxMaterial)
                RenderSettings.skybox = null;
        }
    }
}

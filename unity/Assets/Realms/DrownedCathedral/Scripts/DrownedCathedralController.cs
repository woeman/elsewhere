using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Elsewhere.Realms.DrownedCathedral
{
    /// <summary>
    /// Master controller for The Drowned Cathedral realm.
    /// Integrates seamlessly with Elsewhere.RealmGate (no duplicate camera/player, restores
    /// castle post-processing &amp; skybox on exit, isolates atmosphere to active scene) and also
    /// runs standalone if opened directly in the Unity Editor.
    /// Coordinates the "Unrung Vespers" quest, hidden crypt seal, underwater bells, and idle loop.
    /// </summary>
    public class DrownedCathedralController : MonoBehaviour
    {
        [Header("Gateway & Scene References")]
        public Transform realmArrival;
        public DrownedPortalMarker realmReturnMarker;
        public Material skyboxMaterial;
        public Light keyVioletLight;
        public DrownedBell[] bells;
        public DrownedBell greatBourdon;
        public DrownedCryptSeal cryptSeal;
        public DrownedIdleChoirLoop idleLoop;
        public DrownedAudio drownedAudio;

        [Header("Bounds & Safety")]
        public float fallRescueY = -14.5f;

        WarlockController warlock;
        WarlockCamera warlockCam;
        bool standalone;
        bool atmosphereApplied;
        bool haveSavedPostProcessing;
        bool savedPostProcessing;
        bool showHelp = true;

        int attunedBellCount;
        bool questCompleted;
        string activePrompt = "";
        string bannerMessage = "";
        float bannerTimer;

        GUIStyle titleStyle;
        GUIStyle bodyStyle;
        GUIStyle accentStyle;
        GUIStyle promptStyle;

        bool Live => standalone || (RealmGate.InRealm && SceneManager.GetActiveScene() == gameObject.scene);

        void Awake()
        {
            standalone = WarlockController.Current == null && FindAnyObjectByType<WarlockController>() == null;

            // Realm contract: never leave a competing camera active when loaded beside the castle.
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var c in root.GetComponentsInChildren<Camera>(true))
                    if (c.GetComponent<WarlockCamera>() == null) c.gameObject.SetActive(false);
        }

        void OnEnable() { Look.Changed += OnCastleThemeChanged; }
        void OnDisable() { Look.Changed -= OnCastleThemeChanged; }

        void Start()
        {
            BindOrSpawnWarlock();

            if (drownedAudio == null) drownedAudio = GetComponent<DrownedAudio>();
            if (drownedAudio != null) drownedAudio.StartAmbience();

            if (idleLoop != null)
            {
                idleLoop.drownedAudio = drownedAudio;
                idleLoop.naveBells = bells;
                idleLoop.OnBellAttunedByLoop += HandleBellAttuned;
                idleLoop.Initialize(warlock != null ? warlock.transform : null);
            }

            // Bridge serializable DrownedPassable markers onto Elsewhere.Passable before ColliderAudit
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var dp in root.GetComponentsInChildren<DrownedPassable>(true))
                    dp.EnsurePassable();
                ColliderAudit.Run(root.transform);
            }

            ShowBanner("The Drowned Cathedral — Let the violet tide sing through the sunken nave.", 5.5f);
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
                cam.farClipPlane = 800f;
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.allowHDR = true;

                var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
                camData.renderPostProcessing = true;
                camData.volumeLayerMask = ~0;

                warlockCam = camGo.AddComponent<WarlockCamera>();
                warlockCam.target = playerGo.transform;
                warlockCam.body = warlock;
                warlockCam.yaw = spawnYaw;
                warlockCam.pitch = 8f;
                warlock.cam = warlockCam;
                Look.Cam = cam;
            }
        }

        void OnCastleThemeChanged(Theme _)
        {
            if (!Live) return;
            ApplyAtmosphere();
            if (Look.Cam != null) Look.Cam.clearFlags = CameraClearFlags.Skybox;
        }

        void ApplyAtmosphere()
        {
            if (skyboxMaterial != null) RenderSettings.skybox = skyboxMaterial;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = DrownedPalette.AmbientSky;
            RenderSettings.ambientEquatorColor = DrownedPalette.AmbientEquator;
            RenderSettings.ambientGroundColor = DrownedPalette.AmbientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = DrownedPalette.FogViolet;
            RenderSettings.fogDensity = DrownedPalette.FogDensity;
            atmosphereApplied = true;
        }

        void Update()
        {
            if (Live && !atmosphereApplied)
                ApplyAtmosphere();

            if (bannerTimer > 0f)
                bannerTimer -= Time.deltaTime;

            PollRealmHotkeys();

            if (warlock == null) return;

            // Rescue if the player somehow falls below the crypt floor
            if (warlock.transform.position.y < fallRescueY)
            {
                Vector3 safePos = realmArrival != null ? realmArrival.position : new Vector3(0f, 1.85f, -26f);
                warlock.Teleport(safePos);
                ShowBanner("The violet tide lifts you back to the cathedral narthex.", 3.5f);
            }

            if (realmReturnMarker != null)
                realmReturnMarker.UpdatePrompt(warlock.transform, standalone);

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
            }
#endif
        }

        void UpdateInteractions()
        {
            activePrompt = "";
            Vector3 p = warlock.transform.position;
            bool pressedInteract = WarlockInput.Interact;

            // 1. Check underwater bells
            if (bells != null)
            {
                for (int i = 0; i < bells.Length; i++)
                {
                    var b = bells[i];
                    if (b == null || b.isGreatBourdon) continue;
                    float d = Vector3.Distance(p, b.transform.position);
                    if (d <= b.interactRadius)
                    {
                        activePrompt = b.IsAttuned
                            ? $"[E / X] Toll submerged {b.bellName} (Attuned)"
                            : $"[E / X] Attune submerged {b.bellName} ({Mathf.RoundToInt(b.resonanceCharge * 100f)}%)";

                        if (pressedInteract)
                        {
                            bool justAttuned;
                            b.AddResonance(0.55f, drownedAudio, out justAttuned);
                            if (justAttuned) HandleBellAttuned(b);
                            else ShowBanner($"A violet tremor ripples out from {b.bellName}.", 2.8f);
                            return;
                        }
                    }
                }
            }

            // 2. Check Hidden Crypt Seal behind east apse organ pipes
            if (cryptSeal != null)
            {
                if (!cryptSeal.IsDoorOpen)
                {
                    float dSeal = Vector3.Distance(p, cryptSeal.transform.position);
                    if (dSeal <= 4.8f)
                    {
                        activePrompt = cryptSeal.IsUnlocked
                            ? "[E / X] Slide open the Hidden Crypt Seal"
                            : $"[E / X] Force the Hidden Crypt Seal (or attune 3 bells: {attunedBellCount}/3)";
                        if (pressedInteract)
                        {
                            cryptSeal.OpenCrypt(drownedAudio);
                            ShowBanner("The sunken reliquary slab rises — stairs descend into the Hidden Crypt.", 4.5f);
                            return;
                        }
                    }
                }

                // 3. Check Cantor's Tuning Fork relic inside the Hidden Crypt
                if (!cryptSeal.IsRelicClaimed && cryptSeal.relicCrystal != null)
                {
                    float dRelic = Vector3.Distance(p, cryptSeal.relicCrystal.position);
                    if (dRelic <= 3.6f)
                    {
                        activePrompt = "[E / X] Claim the Cantor's Tuning Fork from the sarcophagus";
                        if (pressedInteract && cryptSeal.ClaimRelic(drownedAudio))
                        {
                            questCompleted = true;
                            if (greatBourdon != null) greatBourdon.AwakenGreatBourdon(drownedAudio);
                            if (idleLoop != null) idleLoop.YieldMultiplier = 2f;
                            ShowBanner("Quest Complete: The Unrung Vespers! The Great Bourdon awakes (2x Choir Echoes).", 6.0f);
                            return;
                        }
                    }
                }
            }
        }

        void HandleBellAttuned(DrownedBell bell)
        {
            RecountAttunedBells();
            if (attunedBellCount >= 3 && cryptSeal != null && !cryptSeal.IsDoorOpen)
            {
                cryptSeal.OpenCrypt(drownedAudio);
                ShowBanner("All three drowned bells sing in unison — the Hidden Crypt behind the east apse has unsealed!", 6.0f);
            }
            else
            {
                ShowBanner($"{bell.bellName} attuned! ({attunedBellCount}/3 nave bells resonating)", 4.0f);
            }
        }

        void RecountAttunedBells()
        {
            int count = 0;
            if (bells != null)
            {
                for (int i = 0; i < bells.Length; i++)
                    if (bells[i] != null && !bells[i].isGreatBourdon && bells[i].IsAttuned)
                        count++;
            }
            attunedBellCount = count;
            if (cryptSeal != null) cryptSeal.SetAttunedCount(attunedBellCount);
        }

        void ShowBanner(string msg, float seconds)
        {
            bannerMessage = msg;
            bannerTimer = seconds;
        }

        string CurrentAreaName()
        {
            if (warlock == null) return "The Drowned Cathedral";
            Vector3 p = warlock.transform.position;
            if (p.y < -2.4f) return "The Hidden Crypt of Cantor Orelion";
            if (p.z < -20f) return "Narthex Threshold & Return Arch";
            if (p.z > 31f) return "Shattered Apse & Great Rose Window";
            if (Mathf.Abs(p.x) < 6f && p.z > 2f && p.z < 19f) return "Sunken Bell Basin";
            return "Flooded Gothic Nave";
        }

        string QuestSummary()
        {
            if (questCompleted)
                return "Quest Complete: The Unrung Vespers (2x Echo yield)";
            if (cryptSeal != null && cryptSeal.IsDoorOpen)
                return "Quest [The Unrung Vespers]: Descend the east apse crypt stairs & claim the Tuning Fork";
            return $"Quest [The Unrung Vespers]: Attune drowned nave bells ({attunedBellCount}/3) to unseal the Hidden Crypt";
        }

        void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle { fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = DrownedPalette.UiTitle } };
            bodyStyle = new GUIStyle { fontSize = 12, wordWrap = true, normal = { textColor = DrownedPalette.UiMuted } };
            accentStyle = new GUIStyle { fontSize = 12, fontStyle = FontStyle.Bold, wordWrap = true, normal = { textColor = DrownedPalette.UiAccent } };
            promptStyle = new GUIStyle
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = DrownedPalette.UiGold }
            };
        }

        static void DrawPanel(Rect r)
        {
            Color prev = GUI.color;
            GUI.color = DrownedPalette.UiBorder;
            GUI.DrawTexture(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), Texture2D.whiteTexture);
            GUI.color = DrownedPalette.UiBackdrop;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        void OnGUI()
        {
            if (!Live) return;
            EnsureStyles();

            // Top-left realm, quest & idle loop status plaque
            var mainRect = new Rect(14f, 14f, 430f, 134f);
            DrawPanel(mainRect);
            GUI.Label(new Rect(26f, 22f, 406f, 22f), CurrentAreaName(), titleStyle);
            GUI.Label(new Rect(26f, 44f, 406f, 32f), QuestSummary(), accentStyle);

            if (idleLoop != null)
            {
                string mode = idleLoop.AutoLoopEnabled ? "AUTO-RESONANCE ACTIVE" : "PAUSED (O)";
                GUI.Label(new Rect(26f, 80f, 406f, 20f),
                    $"Choir Lv.{idleLoop.ChoirLevel}  ·  Echoes: {idleLoop.EchoesGathered}  ·  Shades Banished: {idleLoop.ShadesBanished}  [{mode}]",
                    bodyStyle);
                GUI.Label(new Rect(26f, 102f, 406f, 34f), idleLoop.LastActionText, bodyStyle);
            }

            // Bottom center prompt / banner
            string msg = bannerTimer > 0f
                ? bannerMessage
                : (!string.IsNullOrEmpty(activePrompt)
                    ? activePrompt
                    : (realmReturnMarker != null ? realmReturnMarker.ActivePrompt : ""));

            if (!string.IsNullOrEmpty(msg))
            {
                var pRect = new Rect(Screen.width * 0.5f - 290f, Screen.height - 64f, 580f, 38f);
                DrawPanel(pRect);
                GUI.Label(pRect, msg, promptStyle);
            }

            if (showHelp)
            {
                var hRect = new Rect(Screen.width - 314f, 14f, 300f, 108f);
                DrawPanel(hRect);
                GUI.Label(new Rect(hRect.x + 12f, hRect.y + 8f, 276f, 20f), "Drowned Cathedral  (F1 hides)", titleStyle);
                GUI.Label(new Rect(hRect.x + 12f, hRect.y + 30f, 276f, 72f),
                    "WASD / Stick: Wade & explore nave\n" +
                    "E / X: Toll bell, open crypt, claim relic\n" +
                    "O: Pause / resume automatic idle choir\n" +
                    "Walk into the narthex arch to return home",
                    bodyStyle);
            }
        }

        void OnDestroy()
        {
            if (idleLoop != null)
                idleLoop.OnBellAttunedByLoop -= HandleBellAttuned;
            if (drownedAudio != null)
                drownedAudio.StopAmbience();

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

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Elsewhere.Fray
{
    /// <summary>
    /// A ride on the Fray: the game loop, ported from preview/fray-ride/main.js. Pick a battlefield at the
    /// Hoofstone; ride Brannoch among two hosts of thousands; throw fireballs, call thunder, raise a gale or
    /// hearten a side. The battle runs whether you meddle or not (FrayArmy), drawn by FrayCrowd. Left alone,
    /// the camera drifts out into the Bard's eye, a slow sweep of the whole field. Ride back into the
    /// Hoofstone for another battle, or home to Haven Isle.
    ///
    /// Mirroring: Unity is left-handed, so the web's numbers draw the world mirrored. Positions, rotations and
    /// the battle keep the web's numbers; only input-to-rotation signs flip (riding direction, camera yaw,
    /// the shoulder offset and photo strafe), so A / stick left still goes left and L / stick right still
    /// looks right. I / stick up looks up. Nothing is inverted. M and holding Start stay Wander's back key.
    /// </summary>
    public class FrayGame : MonoBehaviour
    {
        enum Mode { Title, Loading, Ride, Menu, Photo }
        Mode mode = Mode.Title;

        // ---- scene pieces
        Camera cam;
        Light sun;
        ColorAdjustments exposure;
        Transform fieldRoot;
        FrayAudio sfx;
        FrayMusic music;

        string place;
        FrayField field;
        FrayArt.Look look;
        FrayWorld world;
        FrayArmy army;
        FrayCrowd crowd;
        FrayFx fx;
        Transform portal;
        float quality = 1.3f;
        bool portalArmed, travelling;

        // ---- Brannoch and the rider
        Transform horseHolder;
        FrayArt.Horse horse;
        GltfWarlock rider;
        Transform armR, hand;

        class Player
        {
            public Vector3 pos; public float yaw, speed, vy; public bool air; public int gait; public float stamina = 1; public bool flatOut; public float lastGallopTap = -9;
            public float phase, lean, pitch, turnRate, hitT, castT; public bool inWater, swim;
        }
        readonly Player P = new Player();
        static readonly float[] GAIT_SPEED = { 0, 1.9f, 4.3f, 8.2f, 13.5f, 18.5f };
        struct Gait { public float[] off; public float swing, knee, hz, bob; }
        static readonly Gait[] GAITS =
        {
            default,
            new Gait { off = new[] { 0.25f, 0.75f, 0, 0.5f }, swing = 0.35f, knee = 0.5f, hz = 0.95f, bob = 0.03f },
            new Gait { off = new[] { 0f, 0.5f, 0.5f, 0 }, swing = 0.5f, knee = 0.8f, hz = 1.45f, bob = 0.07f },
            new Gait { off = new[] { 0.33f, 0.66f, 0, 0.33f }, swing = 0.7f, knee = 1.0f, hz = 1.75f, bob = 0.12f },
            new Gait { off = new[] { 0.5f, 0.6f, 0, 0.1f }, swing = 0.9f, knee = 1.2f, hz = 2.2f, bob = 0.14f },
            new Gait { off = new[] { 0.5f, 0.6f, 0, 0.1f }, swing = 1.05f, knee = 1.3f, hz = 2.6f, bob = 0.16f },
        };

        // ---- camera
        float camYaw, camPitch = 0.2f, camIdle, camShake, cinematic;
        float camFov = 60;
        bool camInit;
        Vector3 photoPos; float photoYaw, photoPitch;
        float time;

        // ---- spells
        readonly Dictionary<string, float> cooldown = new Dictionary<string, float> { { "fireball", 0 }, { "thunder", 0 }, { "gale", 0 }, { "hearten", 0 } };
        static readonly Dictionary<string, float> COOL = new Dictionary<string, float> { { "fireball", 1.1f }, { "thunder", 4 }, { "gale", 3 }, { "hearten", 22 } };
        Vector3 aim; Regiment aimReg;
        class Burning { public Vector3 p; public float t; }
        readonly List<Burning> burning = new List<Burning>();

        // ---- the chronicle (PlayerPrefs "fray.chronicle", newest last, 30 kept)
        class Visit { public string place, battle, heartened, outcome; public float[] felled = new float[2]; }
        Visit visit;
        readonly List<Visit> chronicle = new List<Visit>();

        // ---- battle mood
        float intensity, fightNear, fightT, volleyT;
        readonly Dictionary<string, float> lastToast = new Dictionary<string, float>();

        // ---- UI
        class ToastItem { public string text; public float t, life; }
        readonly List<ToastItem> toasts = new List<ToastItem>();
        readonly List<(string label, string sub, System.Action act, bool cur)> menuItems = new List<(string, string, System.Action, bool)>();
        string menuKind = "title"; int menuSel; bool help;
        float fade; string loadText = "";
        float rumbleT;
        Texture2D white;

        // ---- input (controller first, keyboard second, no mouse)
        float mx, my, lx, ly; bool gallop, rein, far, usingPad;
        bool tA, tX, tY, tB, tLB, tRT, tView, tMenu, tBack, tUp, tDown, tRS, tHelp, tDebug;
        float startHeld = -1; bool stickHeld;
        bool showDebug; float fpsAvg = 1 / 60f;

        // =============================================================================================
        void Start()
        {
            Time.timeScale = 1;
            var camGo = new GameObject("Camera"); camGo.transform.SetParent(transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 9000; cam.fieldOfView = 60;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.04f, 0.05f, 0.07f);
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
            Glow.Setup(cam);
            AddVolume();
            var sunGo = new GameObject("Sun"); sunGo.transform.SetParent(transform, false);
            sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft;
            sun.shadowBias = 0.05f; sun.shadowNormalBias = 0.6f;
            RenderSettings.sun = sun; RenderSettings.skybox = null;
            fieldRoot = new GameObject("The field").transform; fieldRoot.SetParent(transform, false);
            sfx = FrayAudio.Make(transform);
            music = FrayMusic.Make(transform);
            music.SetPlace("home");
            white = Texture2D.whiteTexture;
            quality = PlayerPrefs.GetFloat("fray.quality", 1.3f);
            music.Enabled = PlayerPrefs.GetInt("fray.music", 1) == 1;
            LoadChronicle();
            Wander.Leaving += Quiet;
            horseHolder = new GameObject("Horse and rider").transform; horseHolder.SetParent(transform, false);
            horse = FrayArt.BuildHorse(horseHolder);
            rider = FrayArt.BuildRider(horse.seat, out armR, out hand, out _);
            horseHolder.gameObject.SetActive(false);
            OpenMenu("title");
        }

        void OnDestroy()
        {
            Wander.Leaving -= Quiet;
            CloseVisit();
            crowd?.Dispose();
            Rumble(0, 0);
        }

        void Quiet() { CloseVisit(); if (sfx) sfx.Quiet(); if (music) music.Quiet(); Rumble(0, 0); }

        void AddVolume()
        {
            var go = new GameObject("Fray tone mapping"); go.transform.SetParent(transform, false);
            var vol = go.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 11;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            exposure = profile.Add<ColorAdjustments>(true);
            exposure.postExposure.Override(0);
            vol.sharedProfile = profile;
        }

        // =============================================================================================
        // Places
        void Go(string id)
        {
            menuItems.Clear(); help = false;
            if (id == "home") { Quiet(); Wander.RaiseLeaving(); FrayTrip.Home(); return; }
            StartCoroutine(LoadPlace(id));
        }

        IEnumerator LoadPlace(string id)
        {
            travelling = true; mode = Mode.Loading;
            loadText = "Riding to " + FrayWords.Fields[id].place + "…";
            while (fade < 1) { fade = Mathf.Min(1, fade + Time.deltaTime / 0.35f); yield return null; }
            yield return null;
            CloseVisit();
            crowd?.Dispose(); crowd = null; army = null;
            if (world) Destroy(world.gameObject);
            if (fx != null) Destroy(fx.root.gameObject);
            if (portal) Destroy(portal.gameObject);
            burning.Clear();
            heartened[0] = heartened[1] = false;
            yield return null;

            place = id; look = FrayArt.Looks[id]; field = FrayField.Make(id, quality);
            ApplyLook();
            world = FrayWorld.Build(fieldRoot, field, look, Mathf.Min(1.2f, quality));
            yield return null;
            fx = new FrayFx(fieldRoot);
            loadText = "The hosts take the field…";
            yield return null;
            if (field.hosts != null)
            {
                int max = Mathf.RoundToInt(5200 * Mathf.Max(0.6f, quality));
                army = new FrayArmy(field, max, world.GroundY, OnEvent);
                army.Warmup(field.warmup);
                crowd = new FrayCrowd(fieldRoot, army, FrayArt.Liveries[id]);
                fx.BuildRavens(id == "pass" ? 12 : 26);
            }
            // the Hoofstone stands just behind where you arrive
            portal = FrayArt.BuildPortal(fieldRoot, out _);
            float sx = field.spawnX, sz = field.spawnZ, syaw = field.spawnYaw;
            float px = sx - Mathf.Sin(syaw) * 14, pz = sz - Mathf.Cos(syaw) * 14;
            portal.position = new Vector3(px, world.GroundY(px, pz) - 0.3f, pz);
            portal.rotation = CarRy(syaw);
            // Creatures and Isbel go with the field, so they are made afresh for each one.
            var living = Living.LivingWorlds.Make(world.transform, "horse", () => P.pos);
            living.Ground = (p, x, z) => world.GroundY(x, z);
            living.Awake_ = () => mode == Mode.Ride && !travelling;
            living.Suits = (wild, x, z) => Mathf.Abs(x) < field.size * 0.45f && Mathf.Abs(z) < field.size * 0.45f && (wild != "grey-wolf" || world.WaterDepth(x, z) < 0.2f);
            float ix = px + Mathf.Cos(syaw) * 6f, iz = pz - Mathf.Sin(syaw) * 6f;
            living.Stand("isbel-crake", world.transform, new Vector3(ix, world.GroundY(ix, iz), iz), Vector3.up, new Vector3(sx, 0f, sz), 16f);
            P.pos = new Vector3(sx, world.GroundY(sx, sz), sz); P.yaw = syaw; P.speed = 0; P.vy = 0; P.air = false; P.stamina = 1;
            camYaw = syaw; camPitch = 0.12f; portalArmed = false; cinematic = 0; camIdle = 0; camInit = false;
            foreach (var k in new List<string>(cooldown.Keys)) cooldown[k] = 0;
            horseHolder.gameObject.SetActive(true);
            visit = new Visit { place = id, battle = FrayWords.Fields[id].battle };
            music.SetPlace(id); music.Cue("arrive");
            sfx.Portal();
            travelling = false; mode = Mode.Ride;
            Toast(FrayWords.Fields[id].opening, 6);
            StartCoroutine(Later(6.5f, () => { if (place == id) Toast(FrayWords.PortalHint, 5); }));
            while (fade > 0) { fade = Mathf.Max(0, fade - Time.deltaTime / 0.5f); yield return null; }
        }

        IEnumerator Later(float s, System.Action a) { yield return new WaitForSeconds(s); a(); }

        static Quaternion CarRy(float a) => Elsewhere.Car.CarMesh.Ry(a);

        void ApplyLook()
        {
            var L = look;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;   // three's FogExp2
            RenderSettings.fogColor = FrayArt.Hex(L.fog); RenderSettings.fogDensity = L.fogDensity;
            cam.backgroundColor = FrayArt.Hex(L.fog);
            // three.js lights are physical (Lambert divides by pi); these shaders don't, so scale to match (as the Braes)
            sun.color = FrayArt.Hex(L.lightSun); sun.intensity = L.sunI / Mathf.PI * 1.15f;
            float hemiI = L.hemiI / Mathf.PI * 1.15f;
            Color hs = FrayArt.Hex(L.lightSky), hg = FrayArt.Hex(L.lightGround);
            Shader.SetGlobalVector("_CwHemiSky", (Vector4)(hs.linear * hemiI));
            Shader.SetGlobalVector("_CwHemiGround", (Vector4)(hg.linear * hemiI));
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = hs * hemiI; RenderSettings.ambientEquatorColor = Color.Lerp(hs, hg, 0.5f) * hemiI; RenderSettings.ambientGroundColor = hg * hemiI;
            G("_CwSkyTop", FrayArt.Hex(L.zenith)); G("_CwSkyHor", FrayArt.Hex(L.horizon)); G("_CwSunGlow", FrayArt.Hex(L.sun));
            Shader.SetGlobalFloat("_CwSnowCover", 0);
            Shader.SetGlobalFloat("_CwExposure", 1);
            exposure.postExposure.Override(Mathf.Log(L.exposure, 2));
            var sd = L.sunDir.normalized;
            Shader.SetGlobalVector("_CwSunDir", sd);
            sun.transform.rotation = Quaternion.LookRotation(-sd, Vector3.up);
        }
        static void G(string name, Color srgb) { var l = srgb.linear; Shader.SetGlobalVector(name, new Vector4(l.r, l.g, l.b, 1)); }

        void CloseVisit()
        {
            if (visit == null) return;
            if (visit.felled[0] + visit.felled[1] > 0 || visit.heartened != null || visit.outcome != null) { chronicle.Add(visit); SaveChronicle(); }
            visit = null;
        }

        void LoadChronicle()
        {
            chronicle.Clear();
            foreach (var line in PlayerPrefs.GetString("fray.chronicle", "").Split('\n'))
            {
                var p = line.Split('|'); if (p.Length < 6) continue;
                float.TryParse(p[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float a);
                float.TryParse(p[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float b);
                chronicle.Add(new Visit { place = p[0], battle = p[1], felled = new[] { a, b }, heartened = p[4] == "" ? null : p[4], outcome = p[5] == "" ? null : p[5] });
            }
        }
        void SaveChronicle()
        {
            while (chronicle.Count > 30) chronicle.RemoveAt(0);
            var lines = new List<string>();
            string S(string s) => (s ?? "").Replace("|", " ").Replace("\n", " ");
            foreach (var v in chronicle)
                lines.Add(string.Join("|", S(v.place), S(v.battle), v.felled[0].ToString(System.Globalization.CultureInfo.InvariantCulture), v.felled[1].ToString(System.Globalization.CultureInfo.InvariantCulture), S(v.heartened), S(v.outcome)));
            PlayerPrefs.SetString("fray.chronicle", string.Join("\n", lines));
        }

        // =============================================================================================
        // Battle events
        string Host(int side) => place != null && FrayWords.Fields.TryGetValue(place, out var F) ? F.hosts[side] : "";
        bool RateOk(string key, float sec) { if (lastToast.TryGetValue(key, out float t) && t > time - sec) return false; lastToast[key] = time; return true; }
        float DistXZ(float x, float z) => Mathf.Sqrt((x - P.pos.x) * (x - P.pos.x) + (z - P.pos.z) * (z - P.pos.z));

        void OnEvent(BattleEvent e)
        {
            switch (e.type)
            {
                case "rout": if (RateOk("rout" + e.side, 8)) Toast(FrayWords.Rout(FrayWords.Cap(Host(e.side)))); music.Cue("rout"); break;
                case "reinforce": if (RateOk("reinf" + e.side, 15)) Toast(FrayWords.Reinforce(Host(e.side))); music.Cue("reinforce"); break;
                case "charge": if (e.reg != null && DistXZ(e.reg.cx, e.reg.cz) < 260) { music.Cue("charge"); sfx.Roar(0.5f); } break;
                case "volley": if (volleyT <= 0) { volleyT = 1.5f; sfx.Volley(DistXZ(e.x, e.z)); music.Cue("volley"); } break;
                case "eye": Toast(FrayWords.DrawEye(Host(e.side))); music.Cue("eye"); break;
                case "playerHit":
                    P.hitT = 0.5f; P.speed *= 0.7f; camShake = 0.5f; hurtT = 0.22f; sfx.Thud(); Rumble(0.6f, 0.2f);
                    if (Random.value < 0.3f) sfx.Neigh();
                    break;
                case "victory": Toast(FrayWords.Victory(FrayWords.Cap(Host(e.side))), 7); music.Cue("victory"); if (visit != null) visit.outcome = Host(e.side); break;
                case "renew": heartened[0] = heartened[1] = false; Toast(FrayWords.Renew, 6); music.Cue("renew"); break;
            }
        }
        float hurtT;

        // =============================================================================================
        // Input
        void ReadInput()
        {
            mx = my = lx = ly = 0; gallop = rein = far = false;
            tA = tX = tY = tB = tLB = tRT = tView = tMenu = tBack = tUp = tDown = tRS = tHelp = tDebug = false;
#if ENABLE_INPUT_SYSTEM
            var g = Gamepad.current;
            if (g != null)
            {
                float Dz(float v) => Mathf.Abs(v) < 0.14f ? 0 : (v - Mathf.Sign(v) * 0.14f) / 0.86f;
                Vector2 ls = g.leftStick.ReadValue(), rs = g.rightStick.ReadValue();
                mx = Dz(ls.x); my = Dz(ls.y); lx = Dz(rs.x); ly = -Dz(rs.y);   // ly > 0 looks down (K), so stick up looks up
                gallop = g.rightTrigger.ReadValue() > 0.35f; rein = g.leftTrigger.ReadValue() > 0.35f; far = g.rightShoulder.isPressed;
                tA |= g.buttonSouth.wasPressedThisFrame; tB |= g.buttonEast.wasPressedThisFrame;
                tX |= g.buttonWest.wasPressedThisFrame; tY |= g.buttonNorth.wasPressedThisFrame;
                tLB |= g.leftShoulder.wasPressedThisFrame; tRT |= g.rightTrigger.wasPressedThisFrame;
                tView |= g.selectButton.wasPressedThisFrame; tRS |= g.rightStickButton.wasPressedThisFrame;
                tUp |= g.dpad.up.wasPressedThisFrame; tDown |= g.dpad.down.wasPressedThisFrame;
                // a quick tap of Start opens our menu; holding it (half a second) is Wander's "back to the cards"
                if (g.startButton.wasPressedThisFrame) startHeld = 0;
                if (startHeld >= 0) startHeld += Time.unscaledDeltaTime;
                if (startHeld >= 0 && !g.startButton.isPressed) { if (startHeld < 0.45f) tMenu = true; startHeld = -1; }
                if (tA || tB || tX || tY || tLB || tMenu || Mathf.Abs(mx) + Mathf.Abs(my) + Mathf.Abs(lx) + Mathf.Abs(ly) > 0.2f || gallop) usingPad = true;
                if (tB) tBack = true;
            }
            var kb = Keyboard.current;
            if (kb != null)
            {
                bool any = false;
                if (kb.wKey.isPressed) { my += 1; any = true; }
                if (kb.sKey.isPressed) { my -= 1; any = true; }
                if (kb.aKey.isPressed) { mx -= 1; any = true; }
                if (kb.dKey.isPressed) { mx += 1; any = true; }
                if (kb.jKey.isPressed) lx -= 1; if (kb.lKey.isPressed) lx += 1;
                if (kb.iKey.isPressed) ly -= 1; if (kb.kKey.isPressed) ly += 1;
                if (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) gallop = true;
                if (kb.cKey.isPressed) rein = true;
                if (kb.oKey.isPressed) far = true;
                tA |= kb.spaceKey.wasPressedThisFrame; tX |= kb.qKey.wasPressedThisFrame; tY |= kb.eKey.wasPressedThisFrame;
                tB |= kb.rKey.wasPressedThisFrame; tLB |= kb.fKey.wasPressedThisFrame; tView |= kb.pKey.wasPressedThisFrame;
                tRS |= kb.nKey.wasPressedThisFrame;
                tRT |= kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame;
                bool enter = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                tMenu |= enter || kb.escapeKey.wasPressedThisFrame;
                tBack |= kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
                tUp |= kb.upArrowKey.wasPressedThisFrame; tDown |= kb.downArrowKey.wasPressedThisFrame;
                tHelp |= kb.hKey.wasPressedThisFrame;
                tDebug |= kb.backquoteKey.wasPressedThisFrame;
                menuEnter = enter || kb.spaceKey.wasPressedThisFrame;
                if (any || kb.spaceKey.wasPressedThisFrame || enter) usingPad = false;
            }
#endif
            float ml = Mathf.Sqrt(mx * mx + my * my); if (ml > 1) { mx /= ml; my /= ml; }
            lx = Mathf.Clamp(lx, -1, 1); ly = Mathf.Clamp(ly, -1, 1);
        }
        bool menuEnter;

        // =============================================================================================
        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            fpsAvg = Mathf.Lerp(fpsAvg, dt, 0.05f);
            time += dt; volleyT -= dt; hurtT -= dt;
            ReadInput();
            if (tDebug) showDebug = !showDebug;
            if (tHelp && mode != Mode.Loading) help = !help;
            TickRumble(dt);
            for (int i = toasts.Count - 1; i >= 0; i--) { toasts[i].t += dt; if (toasts[i].t > toasts[i].life + 0.6f) toasts.RemoveAt(i); }

            if (mode == Mode.Title || mode == Mode.Menu) MenuInput();
            else if (mode == Mode.Photo)
            {
                if (tView || tBack || tMenu) mode = Mode.Ride;
                else UpdatePhoto(dt);
            }
            else if (mode == Mode.Ride && !travelling)
            {
                if (tMenu) OpenMenu("pause");
                else if (tView)
                {
                    mode = Mode.Photo; photoPos = cam.transform.position;
                    var d = cam.transform.forward; photoYaw = Mathf.Atan2(d.x, d.z); photoPitch = Mathf.Asin(Mathf.Clamp(d.y, -1, 1));
                    Toast(FrayWords.Photo, 5);
                }
                else
                {
                    if (tRS) sfx.Neigh();
                    Ride(dt); UpdateCamera(dt); ComputeAim(); Cast(dt);
                }
            }
            if (mode == Mode.Title && world == null)
            {
                // a dark title: the field list over the hosts' colours, nothing to render yet
                return;
            }
            if (!world) return;

            // the battle keeps running except while composing a photograph
            if (army != null && mode != Mode.Photo)
            {
                army.Step(dt);
                fightT -= dt;
                if (fightT <= 0)
                {
                    fightT = 0.25f; int n = 0;
                    army.Near(P.pos.x, P.pos.z, 70, (j, d2) => { if (army.atk[j] > 0 || army.tgt[j] >= 0) n++; return false; });
                    fightNear = Mathf.Clamp01(n / 90f);
                    Mid(out float cx, out float cz);
                    float dc = DistXZ(cx, cz);
                    intensity = Mathf.Clamp01(Mathf.Max(fightNear, 0.55f - dc / 900) + (army.eye[0] > 0 || army.eye[1] > 0 ? 0.25f : 0));
                    music.SetIntensity(intensity);
                }
            }
            else if (army == null) music.SetIntensity(0);
            if (mode != Mode.Photo) AnimateHorse(dt);
            for (int i = burning.Count - 1; i >= 0; i--) { var b = burning[i]; b.t -= dt; if (Random.value < 0.6f) fx.FireSmoke(b.p); if (b.t <= 0) burning.RemoveAt(i); }
            world.Tick(dt, cam, time, P.pos);
            if (place == "pass" && Random.value < dt * 0.06f) { world.flash = 0.6f; StartCoroutine(Later(1.5f + Random.value * 2, () => sfx.Thunder(900))); }
            Vector3? ravenC = null;
            if (army != null) { Mid(out float cx, out float cz); ravenC = new Vector3(cx, world.GroundY(cx, cz), cz); }
            fx.Update(dt, time, ravenC);
            crowd?.Update(cam, time);
            sfx.Tick(dt, fightNear, place == "steppe" || place == "pass" ? 0.8f : 0.4f, P.gait, P.speed, P.inWater);
        }

        void Mid(out float x, out float z)
        {
            army.HostCentre(0, out float ax, out float az); army.HostCentre(1, out float bx, out float bz);
            x = (ax + bx) / 2; z = (az + bz) / 2;
        }

        // =============================================================================================
        // Riding
        void Ride(float dt)
        {
            var f = field;
            if (tRT) { if (time - P.lastGallopTap < 0.35f && P.stamina > 0.2f) { P.flatOut = true; sfx.Neigh(); } P.lastGallopTap = time; }
            if (!gallop || P.stamina <= 0) P.flatOut = false;
            float mag = Mathf.Sqrt(mx * mx + my * my);
            float want = 0;
            if (mag > 0.12f)
            {
                float desired = camYaw + Mathf.Atan2(mx, my);   // D / stick right goes right (mirrored world: + here, - on the web)
                float diff = FrayRng.AngDiff(P.yaw, desired);
                float rate = Mathf.Lerp(2.8f, 1.05f, Mathf.Clamp01(P.speed / 18)) * (P.air ? 0.3f : 1);
                float turn = Mathf.Clamp(diff, -rate * dt, rate * dt);
                P.yaw += turn; P.turnRate = turn / dt;
                int g = mag < 0.5f ? 1 : mag < 0.88f ? 2 : 3;
                if (gallop) g = P.flatOut ? 5 : 4;
                want = GAIT_SPEED[g];
                if (Mathf.Abs(diff) > 1.4f) want *= 0.35f;
            }
            else { P.turnRate *= 0.9f; if (gallop) want = GAIT_SPEED[P.flatOut ? 5 : 4]; }
            if (rein) want = 0;
            P.stamina = Mathf.Clamp01(P.stamina + (P.flatOut && P.speed > 15 ? -0.11f : 0.07f) * dt);
            float fx = Mathf.Sin(P.yaw), fz = Mathf.Cos(P.yaw);
            float hHere = world.GroundY(P.pos.x, P.pos.z), hAhead = world.GroundY(P.pos.x + fx * 2, P.pos.z + fz * 2);
            float grade = (hAhead - hHere) / 2;
            if (grade > 0.25f) want *= Mathf.Clamp(1 - (grade - 0.25f) * 1.6f, 0.15f, 1);
            float depth = world.WaterDepth(P.pos.x, P.pos.z);
            P.inWater = depth > 0.15f; P.swim = depth > 1.4f;
            if (P.swim) want = Mathf.Min(want, 3.2f); else if (depth > 0.4f) want *= 0.6f;
            float acc = want > P.speed ? 5.5f : rein ? 16 : 8;
            if (!P.air) P.speed += Mathf.Clamp(want - P.speed, -acc * dt, acc * dt);
            if (P.hitT > 0) P.hitT -= dt;
            if (tA && !P.air && !P.swim) { P.vy = 6.4f + P.speed * 0.06f; P.air = true; }
            float nx = P.pos.x + fx * P.speed * dt, nz = P.pos.z + fz * P.speed * dt;
            if (grade > 0.85f && !P.air) { nx = P.pos.x - fx * 0.05f; nz = P.pos.z - fz * 0.05f; P.speed *= 0.5f; }
            float lim = f.size * 0.47f;
            if (Mathf.Abs(nx) > lim || Mathf.Abs(nz) > lim) { nx = Mathf.Clamp(nx, -lim, lim); nz = Mathf.Clamp(nz, -lim, lim); P.speed *= 0.9f; }
            if (f.wall != null)
            {
                var W = f.wall;
                if (nx > W.x0 - 6 && nx < W.x1 + 6 && Mathf.Abs(nz - W.z) < W.thick / 2 + 3) { nz = P.pos.z >= W.z ? W.z + W.thick / 2 + 3 : W.z - W.thick / 2 - 3; P.speed *= 0.6f; }
            }
            if (f.hasWagons && !P.air)
            {
                float r = Mathf.Sqrt(nx * nx + nz * nz), a = Mathf.Atan2(nx, nz);
                float m8 = ((a / (Mathf.PI * 2) * f.wagonsN) % 8 + 8) % 8;
                bool gap = Mathf.Abs(m8) < 0.6f;
                if (!gap && Mathf.Abs(r - f.wagonsR) < 2.6f && r > 0.01f)
                {
                    float nr = Mathf.Sqrt(P.pos.x * P.pos.x + P.pos.z * P.pos.z) > f.wagonsR ? f.wagonsR + 2.6f : f.wagonsR - 2.6f;
                    nx *= nr / r; nz *= nr / r; P.speed *= 0.5f;
                }
            }
            P.pos.x = nx; P.pos.z = nz;
            float gy = world.GroundY(nx, nz);
            if (P.swim) gy = f.water - 1.25f;
            if (P.air)
            {
                P.vy -= 18 * dt; P.pos.y += P.vy * dt;
                if (P.pos.y <= gy) { P.pos.y = gy; P.air = false; P.vy = 0; camShake = Mathf.Max(camShake, 0.15f); sfx.Thud(); Rumble(0.35f, 0.12f); }
            }
            else P.pos.y = Mathf.Lerp(P.pos.y, gy, Mathf.Min(1, dt * 20));
            P.gait = P.speed < 0.3f ? 0 : P.speed < 3 ? 1 : P.speed < 6.2f ? 2 : P.speed < 10.5f ? 3 : P.speed < 16 ? 4 : 5;
            if (army != null)
            {
                army.player.x = P.pos.x; army.player.z = P.pos.z; army.player.vx = fx * P.speed; army.player.vz = fz * P.speed; army.player.speed = P.speed; army.player.active = true;
                if (P.speed > 1 && !P.air)
                {
                    var h = army.Trample(P.pos.x + fx * 1.2f, P.pos.z + fz * 1.2f, fx * P.speed, fz * P.speed, P.speed);
                    if (visit != null && h != null) { visit.felled[0] += h[0] * 0.3f; visit.felled[1] += h[1] * 0.3f; }
                }
            }
            // the Hoofstone: ride back through it to choose another battle
            float pd = DistXZ(portal.position.x, portal.position.z);
            if (pd > 16) portalArmed = true;
            if (portalArmed && pd < 3.4f && !travelling) { portalArmed = false; OpenMenu("travel"); sfx.Portal(); }
            // dust and splashes
            if (!P.air && P.speed > 4 && Random.value < P.speed * dt * 0.8f)
            {
                var back = new Vector3(P.pos.x - fx * 1.2f, P.pos.y, P.pos.z - fz * 1.2f);
                if (P.inWater) fx_Splash(back);
                else { var gi = field.ground(back.x, back.z, P.pos.y, 0); this.fx.HoofDust(back, gi.mud > 0.3f, FrayArt.Hex(look.dry)); }
            }
        }
        void fx_Splash(Vector3 p) => fx.Splash(p);

        void AnimateHorse(float dt)
        {
            var g = GAITS[Mathf.Max(1, P.gait)];
            bool moving = P.speed > 0.25f;
            P.phase += dt * (moving ? g.hz * (0.75f + 0.25f * P.speed / Mathf.Max(1, GAIT_SPEED[Mathf.Max(1, P.gait)])) : 0);
            float ph = P.phase * Mathf.PI * 2;
            float k = Mathf.Min(1, dt * 14), ka = Mathf.Min(1, dt * 10);
            for (int i = 0; i < horse.legs.Count; i++)
            {
                var L = horse.legs[i];
                float hx = Angle(L.hip.localEulerAngles.x), kx = Angle(L.knee.localEulerAngles.x);
                if (P.air)
                {
                    hx = Mathf.Lerp(hx, L.front ? -0.7f : 0.6f, ka); kx = Mathf.Lerp(kx, L.front ? 1.4f : -0.9f, ka);
                }
                else
                {
                    float a = ph + g.off[i] * Mathf.PI * 2, amt = moving ? 1 : 0;
                    hx = Mathf.Lerp(hx, Mathf.Sin(a) * g.swing * amt, k);
                    float bend = Mathf.Max(0, Mathf.Sin(a + Mathf.PI / 2)) * g.knee * amt;
                    kx = Mathf.Lerp(kx, L.front ? bend : -bend * 0.7f, k);
                }
                L.hip.localRotation = Quaternion.Euler(hx * Mathf.Rad2Deg, 0, 0);
                L.knee.localRotation = Quaternion.Euler(kx * Mathf.Rad2Deg, 0, 0);
            }
            float sx = Mathf.Sin(P.yaw), sz = Mathf.Cos(P.yaw);
            float pitchTarget = P.swim ? -0.1f : -Mathf.Atan2(world.GroundY(P.pos.x + sx, P.pos.z + sz) - world.GroundY(P.pos.x - sx, P.pos.z - sz), 2) + (P.air ? -P.vy * 0.03f : 0);
            P.pitch = Mathf.Lerp(P.pitch, pitchTarget, Mathf.Min(1, dt * 8));
            P.lean = Mathf.Lerp(P.lean, Mathf.Clamp(-P.turnRate * P.speed * 0.025f, -0.3f, 0.3f), Mathf.Min(1, dt * 5));
            horse.root.position = P.pos;
            horse.root.rotation = CarRy(P.yaw);
            horse.body.localRotation = Elsewhere.Car.CarMesh.Rxyz(P.pitch + (moving && P.gait >= 3 ? Mathf.Sin(ph * 2) * 0.05f : 0), 0, P.lean);
            horse.body.localPosition = new Vector3(0, 1.45f + (moving ? Mathf.Abs(Mathf.Sin(ph * (P.gait == 2 ? 2 : 1))) * g.bob : 0) + (P.swim ? -0.6f : 0), 0);
            float neck = (moving ? Mathf.Sin(ph * 2) * 0.08f * (P.gait >= 3 ? 1.5f : 1) : Mathf.Sin(time * 0.6f) * 0.06f) + (P.gait >= 4 ? 0.25f : 0) - (P.speed < 0.2f ? 0.25f + Mathf.Max(0, Mathf.Sin(time * 0.17f)) * 0.5f : 0);
            horse.neckPivot.localRotation = Quaternion.Euler(neck * Mathf.Rad2Deg, 0, 0);
            horse.tail.localRotation = Elsewhere.Car.CarMesh.Rxyz(-0.3f - P.speed * 0.04f, Mathf.Sin(time * 2.2f) * 0.25f, 0);
            // the rider
            horse.seat.localPosition = new Vector3(0, 0.42f + (P.gait == 2 ? Mathf.Max(0, Mathf.Sin(ph * 2)) * 0.08f : 0), -0.05f);
            horse.seat.localRotation = Quaternion.Euler((P.gait >= 4 ? 0.35f : 0.05f) * Mathf.Rad2Deg, 0, 0);
            if (rider)
            {
                if (P.castT > 0 && !rider.Casting) rider.TryCast(_ => { });
                rider.Drive(new WarlockMotion { riding = true, grounded = true });
            }
            P.castT = Mathf.Max(0, P.castT - dt);
            float ar = Angle(armR.localEulerAngles.x);
            armR.localRotation = Quaternion.Euler(Mathf.Lerp(ar, P.castT > 0 ? -2.2f : -0.4f, k) * Mathf.Rad2Deg, 0, 0);
            if (Random.value < 0.3f) fx.HandSpark(hand.position);
        }
        static float Angle(float deg) { deg = Mathf.Repeat(deg + 180, 360) - 180; return deg * Mathf.Deg2Rad; }

        // =============================================================================================
        // Camera
        void UpdateCamera(float dt)
        {
            bool looking = lx != 0 || ly != 0;
            if (looking) { camYaw += lx * 2.3f * dt; camPitch = Mathf.Clamp(camPitch + ly * 1.6f * dt, -0.35f, 1.1f); camIdle = 0; }   // L / stick right looks right
            else camIdle += dt;
            if (!looking && P.speed > 1.5f && camIdle > 1) camYaw += FrayRng.AngDiff(camYaw, P.yaw) * Mathf.Min(1, dt * (0.6f + P.speed * 0.08f));
            bool anyInput = looking || Mathf.Sqrt(mx * mx + my * my) > 0.1f || gallop || tA || tX || tY || tB || tLB || tRT || tMenu || tView;
            cinematic = anyInput ? 0 : cinematic + dt;
            float speedK = Mathf.Clamp01(P.speed / 18);
            float dist = 7.6f + speedK * 3.4f, height = 3.0f, yaw = camYaw, pitch = camPitch;
            // over the shoulder: the horse sits a little left so the aim ring and the battle stay visible
            float cin = Mathf.Clamp01((cinematic - 18) / 6);
            float shoulder = 1.5f * (1 - cin);
            var target = new Vector3(P.pos.x + Mathf.Cos(camYaw) * shoulder, P.pos.y + height, P.pos.z - Mathf.Sin(camYaw) * shoulder);
            // the Bard's eye: left alone a while, the camera drifts out into a slow sweep of the battle
            bard = cin > 0.5f;
            if (cin > 0 && army != null)
            {
                Mid(out float cx, out float cz);
                var mid = new Vector3(cx, world.GroundY(cx, cz) + 4, cz);
                target = Vector3.Lerp(target, mid, cin * 0.6f); dist = Mathf.Lerp(dist, 70, cin); pitch = Mathf.Lerp(pitch, 0.38f, cin);
                yaw = camYaw - (cinematic - 18) * 0.04f * cin;
            }
            else bard = false;
            var dir = new Vector3(Mathf.Sin(yaw) * Mathf.Cos(pitch), -Mathf.Sin(pitch), Mathf.Cos(yaw) * Mathf.Cos(pitch));   // pitch > 0: above, looking down
            var want = target - dir * dist;
            float minY = Mathf.Max(world.GroundY(want.x, want.z), field.hasWater ? field.water : -999) + 0.9f;
            if (want.y < minY) want.y = minY;
            var pos = camInit ? Vector3.Lerp(cam.transform.position, want, Mathf.Min(1, dt * 7)) : want;
            camInit = true;
            if (camShake > 0) { camShake -= dt; pos.x += (Random.value - 0.5f) * camShake * 0.6f; pos.y += (Random.value - 0.5f) * camShake * 0.6f; }
            if (P.gait >= 4 && cin == 0) pos.y += Mathf.Sin(P.phase * Mathf.PI * 4) * 0.04f * speedK;
            cam.transform.position = pos;
            cam.transform.LookAt(new Vector3(target.x, target.y - 0.4f + Mathf.Min(0, pitch) * 2, target.z));
            camFov = Mathf.Lerp(camFov, 58 + speedK * 16 + (P.flatOut ? 4 : 0), Mathf.Min(1, dt * 3));
            cam.fieldOfView = camFov;
        }
        bool bard;

        void UpdatePhoto(float dt)
        {
            photoYaw += lx * 1.6f * dt; photoPitch = Mathf.Clamp(photoPitch - ly * 1.2f * dt, -1.2f, 1.2f);
            var f = new Vector3(Mathf.Sin(photoYaw) * Mathf.Cos(photoPitch), Mathf.Sin(photoPitch), Mathf.Cos(photoYaw) * Mathf.Cos(photoPitch));
            var r = new Vector3(Mathf.Cos(photoYaw), 0, -Mathf.Sin(photoYaw));   // camera right in Unity's frame
            float sp = (gallop ? 30 : 9) * dt;
            photoPos += f * (my * sp) + r * (mx * sp);
            if (tUp) photoPos.y += 2; if (tDown) photoPos.y -= 2;
            photoPos.y = Mathf.Max(photoPos.y, world.GroundY(photoPos.x, photoPos.z) + 0.5f);
            cam.transform.position = photoPos; cam.transform.rotation = Quaternion.LookRotation(f, Vector3.up);
        }

        // =============================================================================================
        // Spells
        void ComputeAim()
        {
            float fwdYaw = cinematic > 18 ? P.yaw : camYaw;
            float dx = Mathf.Sin(fwdYaw), dz = Mathf.Cos(fwdYaw);
            float D = far ? 75 : 36;
            aimReg = army?.AimAssist(P.pos.x, P.pos.z, dx, dz, D + 25);
            float ax = P.pos.x + dx * D, az = P.pos.z + dz * D;
            if (aimReg != null) { ax = Mathf.Lerp(ax, aimReg.cx, 0.85f); az = Mathf.Lerp(az, aimReg.cz, 0.85f); }
            aim = new Vector3(ax, world.GroundY(ax, az), az);
            var W = field.wall;
            if (W != null && Mathf.Abs(az - W.z) < W.thick / 2 && ax > W.x0 && ax < W.x1) aim.y = W.top;
            fx.aim.position = new Vector3(aim.x, aim.y + 0.25f, aim.z);
            fx.aim.localScale = Vector3.one * (aimReg != null ? 6 + Mathf.Sin(time * 6) * 0.4f : 4);
            fx.aim.gameObject.SetActive(mode == Mode.Ride && cinematic < 18);
        }

        void Credit(int[] hit) { if (visit != null && hit != null) { visit.felled[0] += hit[0]; visit.felled[1] += hit[1]; } }

        readonly bool[] heartened = new bool[2];   // which hosts he has given heart to in this battle

        void Cast(float dt)
        {
            foreach (var k in new List<string>(cooldown.Keys)) cooldown[k] = Mathf.Max(0, cooldown[k] - dt);
            if (tX && cooldown["fireball"] <= 0)
            {
                cooldown["fireball"] = COOL["fireball"]; P.castT = 0.35f; sfx.Fireball();
                var target = aim;
                fx.Fireball(hand.position, target, p =>
                {
                    fx.Explosion(p); float d = Vector3.Distance(p, P.pos); sfx.Boom(d);
                    camShake = Mathf.Max(camShake, Mathf.Clamp(1.2f - d / 60, 0, 0.6f)); Rumble(Mathf.Clamp(1.2f - d / 60, 0.15f, 0.8f), 0.25f);
                    if (army != null) Credit(army.Explode(p.x, p.z, 7.5f, 13, 0.55f));
                    burning.Add(new Burning { p = p, t = 6 });
                    music.Cue("spell");
                });
            }
            if (tY && cooldown["thunder"] <= 0)
            {
                cooldown["thunder"] = COOL["thunder"]; P.castT = 0.5f;
                var p = aim;
                fx.Lightning(p); world.flash = 0.9f;
                sfx.Thunder(Vector3.Distance(p, P.pos)); camShake = 0.35f; Rumble(0.5f, 0.3f);
                if (army != null) Credit(army.Explode(p.x, p.z, 6, 9, 0.85f));
                burning.Add(new Burning { p = p, t = 4 });
                music.Cue("spell");
            }
            if (tB && cooldown["gale"] <= 0)
            {
                cooldown["gale"] = COOL["gale"]; P.castT = 0.4f;
                var d = new Vector3(Mathf.Sin(camYaw), 0, Mathf.Cos(camYaw));
                fx.Gale(P.pos + d * 2, d); sfx.Gale();
                if (army != null) Credit(army.Gale(P.pos.x + d.x * 2, P.pos.z + d.z * 2, d.x, d.z, 40, 24, 15));
                music.Cue("spell");
            }
            if (tLB && cooldown["hearten"] <= 0 && army != null)
            {
                cooldown["hearten"] = COOL["hearten"]; P.castT = 0.6f;
                int side = army.Hearten(aim.x, aim.z);
                if (side >= 0)
                {
                    army.HostCentre(side, out float cx, out float cz);
                    fx.Hearten(new Vector3(cx, world.GroundY(cx, cz), cz)); sfx.Hearten();
                    Toast(FrayWords.HeartenLine(FrayWords.Cap(Host(side))));
                    if (visit != null) visit.heartened = Host(side);
                    heartened[side] = true;
                    if (heartened[0] && heartened[1]) Embers.Find("horse");
                    music.Cue("spell");
                }
            }
        }

        // =============================================================================================
        // Menus (controller navigable)
        void OpenMenu(string kind)
        {
            menuKind = kind; mode = kind == "title" ? Mode.Title : Mode.Menu; help = false;
            menuItems.Clear();
            foreach (var id in FrayField.Order)
            {
                var F = FrayWords.Fields[id]; string go = id;
                menuItems.Add((FrayWords.Cap(F.place), F.battle + ". " + F.blurb, () => Go(go), id == place));
            }
            menuItems.Add(("Home to Haven Isle", FrayWords.HomeBlurb, () => Go("home"), false));
            if (kind != "title")
            {
                menuItems.Add(("Music: " + (music.Enabled ? "on" : "off"), "Placeholder pipe band until Cadence plugs in.", () =>
                {
                    music.Enabled = !music.Enabled; PlayerPrefs.SetInt("fray.music", music.Enabled ? 1 : 0);
                    int keep = menuSel; OpenMenu(kind); menuSel = keep;
                }, false));
                menuItems.Add(("Soldiers: " + (quality < 1 ? "fewer" : quality > 1.5f ? "vast" : "many"), "How big the hosts are. Takes effect on your next ride.", () =>
                {
                    quality = quality < 1 ? 1.3f : quality > 1.5f ? 0.7f : 2; PlayerPrefs.SetFloat("fray.quality", quality);
                    int keep = menuSel; OpenMenu(kind); menuSel = keep;
                }, false));
                menuItems.Add(("Resume", kind == "travel" ? "Stay on this field." : "", CloseMenu, false));
            }
            menuItems.Add(("Controls", "Every key and button.", () => help = !help, false));
            menuItems.Add(("Back to the Wander cards", "Leave the Fray.", () => { Quiet(); Wander.RaiseLeaving(); Wander.ReturnToMenu(); }, false));
            int cur = menuItems.FindIndex(i => i.cur);
            menuSel = kind == "title" ? 0 : Mathf.Max(0, cur + (kind == "travel" ? 1 : 0)) % menuItems.Count;
        }
        void CloseMenu() { menuItems.Clear(); help = false; mode = place != null ? Mode.Ride : Mode.Title; }

        void MenuInput()
        {
            if (menuItems.Count == 0) return;
            int ny = (tDown ? 1 : 0) - (tUp ? 1 : 0);
            if (Mathf.Abs(my) > 0.6f) { if (!stickHeld) { ny += my < 0 ? 1 : -1; stickHeld = true; } }
            else stickHeld = false;
            if (ny != 0) menuSel = (menuSel + ny + menuItems.Count) % menuItems.Count;
            bool choose = usingPad ? tA : menuEnter;
            if (choose) { menuItems[menuSel].act(); return; }
            if (mode == Mode.Menu && (tBack || (tMenu && !menuEnter))) CloseMenu();
        }

        void Toast(string text, float sec = 4)
        {
            toasts.Add(new ToastItem { text = text, life = sec });
            while (toasts.Count > 3) toasts.RemoveAt(0);
        }

        // =============================================================================================
        // Rumble
        void Rumble(float amount, float seconds)
        {
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad == null) return;
            if (amount <= 0) { pad.SetMotorSpeeds(0, 0); rumbleT = 0; return; }
            pad.SetMotorSpeeds(amount * 0.6f, amount); rumbleT = seconds;
#endif
        }
        void TickRumble(float dt) { if (rumbleT <= 0) return; rumbleT -= dt; if (rumbleT <= 0) Rumble(0, 0); }

        // =============================================================================================
        // HUD (IMGUI like the other worlds; ChatGPT can restyle later)
        GUIStyle big, mid, small, tiny, titleSt;
        static readonly Color Ink = new Color(0.95f, 0.93f, 0.88f), Gold = new Color(1f, 0.84f, 0.42f), Dim = new Color(0.78f, 0.76f, 0.72f);
        void Styles()
        {
            if (big != null) return;
            titleSt = new GUIStyle(GUI.skin.label) { fontSize = 54, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter };
            big = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            mid = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            small = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            tiny = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
        }
        static GUIStyle With(GUIStyle s, TextAnchor a) => new GUIStyle(s) { alignment = a };
        static void Shadowed(Rect r, string s, GUIStyle st, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, c.a * 0.6f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
            GUI.color = c; GUI.Label(r, s, st); GUI.color = old;
        }
        void Panel(Rect r, float a, Color? tint = null)
        {
            var c = tint ?? new Color(0.05f, 0.04f, 0.04f);
            GUI.color = new Color(c.r, c.g, c.b, a); GUI.DrawTexture(r, white); GUI.color = Color.white;
        }

        void OnGUI()
        {
            Styles();
            float W = Screen.width, H = Screen.height;
            if (mode == Mode.Title || (mode == Mode.Loading && world == null))
            {
                Panel(new Rect(0, 0, W, H), 1, new Color(0.06f, 0.05f, 0.05f));
                Shadowed(new Rect(0, H * 0.12f, W, 70), FrayWords.Activity, titleSt, Ink);
                Shadowed(new Rect(0, H * 0.12f + 66, W, 30), FrayWords.Tagline, mid, Dim);
            }
            if (mode == Mode.Ride || mode == Mode.Menu || (mode == Mode.Loading && world != null)) RideHud(W, H);
            if (mode == Mode.Photo) Shadowed(new Rect(0, H - 34, W, 24), "Photo mode · View or P to leave", With(tiny, TextAnchor.MiddleCenter), Dim);
            if (hurtT > 0) Panel(new Rect(0, 0, W, H), hurtT / 0.22f * 0.25f, new Color(0.6f, 0.05f, 0.02f));
            // toasts
            float ty = H * 0.2f;
            foreach (var t in toasts)
            {
                float a = Mathf.Clamp01(t.t / 0.3f) * Mathf.Clamp01((t.life + 0.6f - t.t) / 0.6f);
                var r = new Rect(W / 2 - 340, ty, 680, 34);
                Panel(r, 0.45f * a); Shadowed(r, t.text, mid, new Color(Ink.r, Ink.g, Ink.b, a));
                ty += 40;
            }
            if (bard && mode == Mode.Ride) Shadowed(new Rect(0, 24, W, 30), "The Bard's eye", With(big, TextAnchor.MiddleCenter), new Color(Gold.r, Gold.g, Gold.b, 0.8f));
            if (mode == Mode.Title || mode == Mode.Menu) MenuUI(W, H);
            if (help) HelpCard(W, H);
            if (fade > 0) { Panel(new Rect(0, 0, W, H), fade, Color.black); if (mode == Mode.Loading) Shadowed(new Rect(0, H / 2 - 20, W, 40), loadText, mid, new Color(Ink.r, Ink.g, Ink.b, fade)); }
            if (showDebug && crowd != null) Shadowed(new Rect(10, H - 60, 900, 22), $"{1 / Mathf.Max(0.001f, fpsAvg):0} fps · soldiers near {crowd.statNear} · far {crowd.statFar} · arrows {crowd.statArrows}", tiny, Ink);
        }

        void RideHud(float W, float H)
        {
            if (place == null) return;
            var F = FrayWords.Fields[place];
            Shadowed(new Rect(24, 16, 600, 24), FrayWords.Activity, With(small, TextAnchor.MiddleLeft), Dim);
            Shadowed(new Rect(24, 36, 600, 30), FrayWords.Cap(F.place), With(big, TextAnchor.MiddleLeft), Ink);
            // the tide of battle
            if (army != null)
            {
                int a = army.Strength(0), b = army.Strength(1);
                float t = a / Mathf.Max(1f, a + b);
                var L = FrayArt.Liveries[place];
                var bar = new Rect(W / 2 - 260, 18, 520, 12);
                Panel(bar, 0.5f);
                GUI.color = FrayArt.Hex(L[0][0]); GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * t, bar.height), white);
                GUI.color = FrayArt.Hex(L[1][0]); GUI.DrawTexture(new Rect(bar.x + bar.width * t, bar.y, bar.width * (1 - t), bar.height), white);
                GUI.color = Color.white;
                Shadowed(new Rect(bar.x, bar.yMax + 2, 260, 22), FrayWords.Cap(F.hosts[0]) + "  " + a.ToString("N0"), With(tiny, TextAnchor.MiddleLeft), Ink);
                Shadowed(new Rect(bar.center.x, bar.yMax + 2, 260, 22), b.ToString("N0") + "  " + FrayWords.Cap(F.hosts[1]), With(tiny, TextAnchor.MiddleRight), Ink);
                Shadowed(new Rect(bar.x, bar.yMax + 20, bar.width, 22), F.battle, With(small, TextAnchor.MiddleCenter), Gold);
                if (army.eye[0] > 0 || army.eye[1] > 0) Shadowed(new Rect(bar.x, bar.yMax + 40, bar.width, 22), "You have drawn their eye", With(tiny, TextAnchor.MiddleCenter), new Color(1, 0.5f, 0.4f));
            }
            // pace and stamina
            Shadowed(new Rect(24, H - 86, 300, 26), FrayWords.Paces[P.gait] + (P.swim ? " · swimming" : ""), With(mid, TextAnchor.MiddleLeft), Ink);
            var sr = new Rect(24, H - 58, 220, 8); Panel(sr, 0.5f);
            GUI.color = P.flatOut ? Gold : new Color(0.75f, 0.85f, 0.7f); GUI.DrawTexture(new Rect(sr.x, sr.y, sr.width * P.stamina, sr.height), white); GUI.color = Color.white;
            // spells
            string[] keysPad = { "X", "Y", "B", "LB" }, keysKb = { "Q", "E", "R", "F" };
            for (int i = 0; i < FrayWords.Spells.Length; i++)
            {
                var s = FrayWords.Spells[i];
                float f = cooldown[s.id] / COOL[s.id];
                var r = new Rect(W - 24 - (4 - i) * 112, H - 92, 104, 64);
                Panel(r, 0.45f);
                if (f > 0) Panel(new Rect(r.x, r.y, r.width, r.height * f), 0.45f);
                Shadowed(new Rect(r.x, r.y + 6, r.width, 26), usingPad ? keysPad[i] : keysKb[i], With(big, TextAnchor.MiddleCenter), f <= 0 ? Gold : Dim);
                Shadowed(new Rect(r.x, r.y + 34, r.width, 22), s.name, With(tiny, TextAnchor.MiddleCenter), Ink);
            }
            Shadowed(new Rect(24, H - 30, W - 48, 22), (usingPad ? "Left stick ride · RT gallop · A jump · Right stick look · Start for battles" : "W A S D ride · Shift gallop · Space jump · I J K L look · Enter for battles · H controls")
                + "   ·   " + WanderReturn.Hint, tiny, Dim);
        }

        void MenuUI(float W, float H)
        {
            if (menuItems.Count == 0) return;
            Panel(new Rect(0, 0, W, H), mode == Mode.Title ? 0 : 0.5f);
            float bw = 560, bh = 50, gap = 6, y0 = Mathf.Max(H * 0.28f, H / 2 - menuItems.Count * (bh + gap) / 2);
            string heading = menuKind == "travel" ? "The Hoofstone" : menuKind == "title" ? "Where to?" : FrayWords.Activity;
            Shadowed(new Rect(0, y0 - 52, W, 40), heading, big, Ink);
            for (int i = 0; i < menuItems.Count; i++)
            {
                var it = menuItems[i];
                var r = new Rect(W / 2 - bw / 2, y0 + i * (bh + gap), bw, bh);
                bool on = i == menuSel;
                Panel(r, on ? 0.88f : 0.5f, on ? Gold : (Color?)null);
                Shadowed(new Rect(r.x + 14, r.y + 3, r.width - 28, 24), it.label + (it.cur ? "   · you are here" : ""), With(mid, TextAnchor.MiddleLeft), on ? Color.black : Ink);
                Shadowed(new Rect(r.x + 14, r.y + 25, r.width - 28, 22), it.sub, With(tiny, TextAnchor.UpperLeft), on ? new Color(0.15f, 0.12f, 0.08f) : Dim);
            }
            float yb = y0 + menuItems.Count * (bh + gap) + 8;
            Shadowed(new Rect(0, yb, W, 22), usingPad ? "▲ ▼ choose · A select · B back · hold Start: Wander cards" : "W S or arrows choose · Enter select · Esc back · M: Wander cards", With(tiny, TextAnchor.MiddleCenter), Dim);
            // the chronicle
            var lines = new List<string>();
            for (int i = chronicle.Count - 1; i >= 0 && lines.Count < 5; i--)
            {
                var c = chronicle[i];
                string where = FrayWords.Fields.TryGetValue(c.place ?? "", out var F) ? F.place : "";
                lines.Add($"{c.battle} · {where}: you felled {Mathf.RoundToInt(c.felled[0] + c.felled[1])}" + (c.heartened != null ? $", heartened {c.heartened}" : "") + (c.outcome != null ? $"; {c.outcome} held the field" : "") + ".");
            }
            if (lines.Count == 0) lines.Add("No deeds yet. The chronicle fills as you meddle.");
            Shadowed(new Rect(W / 2 - bw / 2, yb + 30, bw, 20), "The chronicle", With(small, TextAnchor.MiddleLeft), Gold);
            Shadowed(new Rect(W / 2 - bw / 2, yb + 52, bw, 110), string.Join("\n", lines), tiny, Dim);
        }

        void HelpCard(float W, float H)
        {
            var r = new Rect(W / 2 - 330, H / 2 - 230, 660, 460);
            Panel(r, 0.9f);
            Shadowed(new Rect(r.x, r.y + 10, r.width, 34), "Controls", big, Ink);
            var pad = new System.Text.StringBuilder("Controller\n"); foreach (var (k, v) in FrayWords.HelpPad) pad.Append(k).Append(": ").Append(v).Append('\n');
            var keys = new System.Text.StringBuilder("Keyboard\n"); foreach (var (k, v) in FrayWords.HelpKeys) keys.Append(k).Append(": ").Append(v).Append('\n');
            keys.Append("H: this card");
            Shadowed(new Rect(r.x + 20, r.y + 52, r.width / 2 - 26, 400), pad.ToString(), small, Ink);
            Shadowed(new Rect(r.x + r.width / 2 + 6, r.y + 52, r.width / 2 - 26, 400), keys.ToString(), small, Ink);
        }
    }
}

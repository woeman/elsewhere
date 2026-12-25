using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Elsewhere.Pale
{
    /// <summary>
    /// A drop on the Pale (also: a schuss on the Rime, a shred on the Hoar). The warlock leaves the
    /// quarters, flies a small saucer over an endless foggy glacial range, drops out anywhere and skis or
    /// snowboards: ice tunnels to loop, crevasses and thin bridges, frozen waterfalls to grind, things
    /// frozen in the ice, avalanches to race. At each bottom the world slowly turns over (the Turn).
    /// Ported from the web preview's game.js. Built entirely in code by PaleTrip.Enter.
    ///
    /// Keys: no mouse needed (Will's rule). I J K L look. M is the Wander back key (WanderReturn), so
    /// music is N here. H flies home to Haven Isle from the saucer.
    /// </summary>
    public class PaleGame : MonoBehaviour
    {
        // ---- Names (Will: rotate between the three) ---------------------------------------------
        static readonly string[,] Names =
        {
            { "a drop on the Pale", "the Pale", "Pale grab" },
            { "a schuss on the Rime", "the Rime", "Rime grab" },
            { "a shred on the Hoar", "the Hoar", "Hoar grab" },
        };
        int nameIdx;
        string Title => Names[nameIdx, 0];
        string Place => Names[nameIdx, 1];
        static string Cap(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);

        enum Mode { Title, Intro, Ufo, Ride, Pickup }
        Mode mode = Mode.Title;
        float t, modeT;
        bool paused, help;

        PaleArt art;
        PaleStreamer land;
        PaleRider rider = new PaleRider();
        PaleSaucer saucer = new PaleSaucer();
        RiderLook riderLook;
        SaucerLook saucerLook;
        PaleMusic music;
        Camera cam;
        Light sun;
        GameObject colossus;
        Transform colLegL, colLegR, colArmL, colArmR;
        ParticleSystem snow, spray, avaPs;
        ParticleSystem.Particle[] avaParts;

        // Score
        int score; int combo = 1; float comboT, hype;
        string gapFeature; readonly HashSet<string> bridgeSeen = new HashSet<string>();
        readonly Dictionary<string, int> chains = new Dictionary<string, int>();
        double lastZ;

        // The Turn
        float flipTarget, flipAngle, flipSecs = 7; float flipMsgUntil; string flipMsg = "";
        // Avalanche
        class Ava { public int k; public float front, speed, t; }
        Ava av; float avClock, avNext;
        struct Seed { public float l, dz, y, ph, size; }
        Seed[] avaSeed;
        // The Hoarwalker
        bool walkerOn; float walkerT, walkerNext, walkerZ; int walkerSide = 1;
        // Camera
        float camYaw, camPitch, camIdle; Vector3 camDir = Vector3.forward;
        // Start
        Vector3 Q, door, parked, launchTo; float padTop;
        bool board;

        // HUD feed
        class Pop { public string text; public float until; public int kind; }
        readonly List<Pop> feed = new List<Pop>();
        GUIStyle big, small, popStyle, titleStyle;

        /// <summary>Was the game started from the floating pad on Haven Isle (skip the title card)?</summary>
        public bool fromPad;

        // ---- Build ---------------------------------------------------------------------------------
        void Start()
        {
            art = PaleArt.Current;
            nameIdx = PlayerPrefs.GetInt("pale.name", 0) % 3;
            PlayerPrefs.SetInt("pale.name", (nameIdx + 1) % 3);
            board = PlayerPrefs.GetInt("pale.board", 0) == 1;
            flipSecs = PlayerPrefs.GetFloat("pale.flipSecs", 7);

            art.Atmosphere(transform, out sun);
            var camGo = new GameObject("Pale camera");
            camGo.transform.SetParent(transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 70; cam.nearClipPlane = 0.3f; cam.farClipPlane = 1400;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = art.Fog;
            camGo.AddComponent<AudioListener>();
            camGo.tag = "MainCamera";

            land = new PaleStreamer(art, transform);
            riderLook = art.MakeRider(transform);
            riderLook.UseCommuter();
            riderLook.SetGear(board);
            rider.SetGear(board);
            saucerLook = art.MakeSaucer(transform);
            Q = PaleLand.Quarters;
            art.MakeQuarters(transform, Q);
            colossus = art.MakeColossus(transform);
            colLegL = colossus.transform.Find("Leg L"); colLegR = colossus.transform.Find("Leg R");
            colArmL = colossus.transform.Find("Arm L"); colArmR = colossus.transform.Find("Arm R");
            colossus.SetActive(false);
            walkerNext = 50 + Random.value * 40;
            avNext = 40 + Random.value * 30;

            var mGo = new GameObject("Pale music");
            mGo.transform.SetParent(transform, false);
            mGo.AddComponent<AudioSource>();
            music = mGo.AddComponent<PaleMusic>();
            music.volume = PlayerPrefs.GetFloat("pale.volume", 0.8f);
            Wander.Leaving += Quiet;

            MakeParticles();

            padTop = Q.y + 1.0f;
            door = new Vector3(Q.x - 1.4f, padTop, Q.z);
            parked = new Vector3(Q.x + 4.5f, padTop + 1.6f, Q.z);
            saucer.pos = parked;
            launchTo = new Vector3((float)PaleLand.ValleyX(0, 0, Q.z + 60), 0, Q.z + 60);
            rider.pos = door;
            saucerLook.pilot.gameObject.SetActive(false);
            land.Update(Q);
            var living = Living.LivingWorlds.Make(transform, "pale", () => mode == Mode.Ride || mode == Mode.Pickup ? rider.pos : mode == Mode.Ufo ? saucer.pos : mode == Mode.Intro ? door : cam.transform.position);
            living.Ground = (p, x, z) => PaleLand.H(x, z);
            living.Awake_ = () => !paused;
            living.Lives = (id, at) => id == "rime-fox" ? mode == Mode.Ride : mode != Mode.Title;
            living.Stand("hanne-lowlight", transform, new Vector3(Q.x + 2.2f, padTop, Q.z + 3.2f), Vector3.up, door, 12f);
            if (fromPad)
            {
                // Came by the saucer from Haven Isle: already aboard, out over the first valley.
                Begin();
                riderLook.root.gameObject.SetActive(false);
                saucerLook.pilot.gameObject.SetActive(true);
                saucer.pos = new Vector3(launchTo.x, parked.y + 30, launchTo.z);
                saucer.hoverAlt = saucer.pos.y - PaleLand.H(saucer.pos.x, saucer.pos.z);
                cam.transform.position = saucer.pos + new Vector3(0, 7, -18);
                SetMode(Mode.Ufo);
                Say("Welcome to " + Place, 0, 2);
            }
        }

        void OnDestroy() { Wander.Leaving -= Quiet; }
        void Quiet() { if (music) music.enabledMusic = false; }

        void MakeParticles()
        {
            snow = Particles("Falling snow", 2000, art.Puff);
            var sm = snow.main; sm.startLifetime = 14; sm.startSpeed = 0; sm.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
            sm.gravityModifier = 0.03f; sm.startColor = new Color(1, 1, 1, 0.9f);
            var em = snow.emission; em.enabled = true; em.rateOverTime = 140;
            var sh = snow.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(140, 40, 140);
            var noise = snow.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.2f;
            snow.Play();
            spray = Particles("Spray", 600, art.Puff);
            var sp = spray.main; sp.gravityModifier = 9f / 9.81f;
            avaPs = Particles("Avalanche", 110, art.Puff);
            avaParts = new ParticleSystem.Particle[110];
            avaSeed = new Seed[110];
            for (int i = 0; i < 110; i++)
                avaSeed[i] = new Seed { l = Random.value * 2 - 1, dz = -Random.value * 45, y = Mathf.Pow(Random.value, 1.4f) * 30, ph = Random.value * 6.28f, size = 12 + Random.value * 16 };
        }

        ParticleSystem Particles(string name, int max, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.maxParticles = max; m.loop = true; m.playOnAwake = false;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            var e = ps.emission; e.enabled = false;
            var s = ps.shape; s.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
            return ps;
        }

        void Emit(Vector3 p, Vector3 v, int count, float spreadXZ, float up)
        {
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                ep.position = p + new Vector3((Random.value - 0.5f) * 0.6f, 0.1f, (Random.value - 0.5f) * 0.6f);
                ep.velocity = new Vector3(v.x * 0.3f + (Random.value - 0.5f) * spreadXZ, up * (0.5f + Random.value), v.z * 0.3f + (Random.value - 0.5f) * spreadXZ);
                ep.startLifetime = 0.6f + Random.value * 0.6f;
                ep.startSize = 0.4f + Random.value * 0.4f;
                ep.startColor = new Color(0.92f, 0.94f, 1f, 0.85f);
                spray.Emit(ep, 1);
            }
        }

        // ---- Input (keyboard and gamepad; look on I J K L, no mouse needed) -------------------------
        struct In
        {
            public float steer, fwd, tuck, brake, lift, camYaw, camPitch;
            public bool boost, grab, jump, recall, gear, reset, mute, pause, skip, home, help, comfort;
        }

        static float K(bool b) => b ? 1 : 0;

        In Read()
        {
            var i = new In();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                i.steer += K(kb.dKey.isPressed || kb.rightArrowKey.isPressed) - K(kb.aKey.isPressed || kb.leftArrowKey.isPressed);
                i.fwd += K(kb.wKey.isPressed || kb.upArrowKey.isPressed) - K(kb.sKey.isPressed || kb.downArrowKey.isPressed);
                i.tuck = Mathf.Max(i.tuck, K(kb.wKey.isPressed || kb.upArrowKey.isPressed));
                i.brake = Mathf.Max(i.brake, K(kb.sKey.isPressed || kb.downArrowKey.isPressed));
                i.lift += K(kb.rKey.isPressed) - K(kb.fKey.isPressed);
                i.boost |= kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                i.grab |= kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                i.jump |= kb.spaceKey.wasPressedThisFrame;
                i.recall |= kb.eKey.wasPressedThisFrame;
                i.gear |= kb.bKey.wasPressedThisFrame;
                i.reset |= kb.rKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
                i.camYaw += K(kb.lKey.isPressed) - K(kb.jKey.isPressed);
                i.camPitch += K(kb.iKey.isPressed) - K(kb.kKey.isPressed);
                i.mute |= kb.nKey.wasPressedThisFrame;
                i.pause |= kb.pKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame;
                i.skip |= kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                i.home |= kb.hKey.wasPressedThisFrame;
                i.help |= kb.tabKey.wasPressedThisFrame || kb.f1Key.wasPressedThisFrame;
                i.comfort |= kb.tKey.wasPressedThisFrame;
            }
            var g = Gamepad.current;
            if (g != null)
            {
                Vector2 ls = g.leftStick.ReadValue(), rs = g.rightStick.ReadValue();
                float Dz(float v) => Mathf.Abs(v) < 0.15f ? 0 : v;
                i.steer += Dz(ls.x); i.fwd += Dz(ls.y);
                i.tuck = Mathf.Max(i.tuck, Mathf.Max(g.rightTrigger.ReadValue(), Mathf.Max(0, Dz(ls.y))));
                i.brake = Mathf.Max(i.brake, g.leftTrigger.ReadValue());
                i.lift += K(g.rightShoulder.isPressed) - K(g.leftShoulder.isPressed) + K(g.dpad.up.isPressed) - K(g.dpad.down.isPressed);
                i.boost |= g.rightTrigger.ReadValue() > 0.5f;
                i.grab |= g.rightShoulder.isPressed || g.leftShoulder.isPressed;
                i.jump |= g.buttonSouth.wasPressedThisFrame;
                i.skip |= g.buttonSouth.wasPressedThisFrame;
                i.recall |= g.buttonEast.wasPressedThisFrame;
                i.gear |= g.buttonWest.wasPressedThisFrame;
                i.reset |= g.buttonNorth.wasPressedThisFrame;
                i.camYaw += Dz(rs.x); i.camPitch += Dz(rs.y);
                i.home |= g.selectButton.wasPressedThisFrame;   // Start is Wander's (hold) - not used here
                i.comfort |= g.dpad.right.wasPressedThisFrame;
            }
#else
            i.steer = Input.GetAxisRaw("Horizontal"); i.fwd = Input.GetAxisRaw("Vertical");
            i.tuck = Mathf.Max(0, i.fwd); i.brake = Mathf.Max(0, -i.fwd);
            i.jump = i.skip = Input.GetKeyDown(KeyCode.Space);
            i.recall = Input.GetKeyDown(KeyCode.E); i.gear = Input.GetKeyDown(KeyCode.B);
            i.camYaw = K(Input.GetKey(KeyCode.L)) - K(Input.GetKey(KeyCode.J));
            i.camPitch = K(Input.GetKey(KeyCode.I)) - K(Input.GetKey(KeyCode.K));
            i.mute = Input.GetKeyDown(KeyCode.N); i.home = Input.GetKeyDown(KeyCode.H);
#endif
            i.steer = Mathf.Clamp(i.steer, -1, 1); i.fwd = Mathf.Clamp(i.fwd, -1, 1); i.lift = Mathf.Clamp(i.lift, -1, 1);
            i.camYaw = Mathf.Clamp(i.camYaw, -1, 1); i.camPitch = Mathf.Clamp(i.camPitch, -1, 1);
            return i;
        }

        // ---- Frame ----------------------------------------------------------------------------------
        void Update()
        {
            float dt = Mathf.Min(1f / 20, Time.deltaTime);
            var inp = Read();
            if (inp.pause && mode != Mode.Title) paused = !paused;
            if (inp.help) help = !help;
            if (inp.mute) { music.enabledMusic = !music.enabledMusic; Say(music.enabledMusic ? "Music on" : "Music off"); }
            if (inp.home && (mode == Mode.Ufo || mode == Mode.Title)) { Quiet(); PaleTrip.Home(); return; }
            if (mode == Mode.Title)
            {
                if (inp.gear) { board = !board; rider.SetGear(board); riderLook.SetGear(board); PlayerPrefs.SetInt("pale.board", board ? 1 : 0); }
                if (inp.comfort) { flipSecs = flipSecs >= 10 ? 0 : flipSecs >= 7 ? 10 : 7; PlayerPrefs.SetFloat("pale.flipSecs", flipSecs); }
                if (inp.skip) { Begin(); return; }
            }
            if (paused) return;
            t += dt; modeT += dt;
            hype = Mathf.Max(0, hype - dt * 0.15f);

            switch (mode)
            {
                case Mode.Title: TitleCam(); break;
                case Mode.Intro: Intro(inp); break;
                case Mode.Ufo: Ufo(dt, inp); break;
                case Mode.Ride: Ride(dt, inp); break;
                case Mode.Pickup: Pickup(dt, inp); break;
            }
            UpdateFlip(dt);
            Wisps();
            Hoarwalker(dt);
            Vector3 focus = mode == Mode.Ride || mode == Mode.Pickup ? rider.pos : mode == Mode.Ufo ? saucer.pos : cam.transform.position;
            land.Update(focus);
            art.Tick(t, flipAngle / Mathf.PI, music.pulse);
            cam.backgroundColor = RenderSettings.fogColor;
            snow.transform.position = cam.transform.position + Vector3.up * 10;
            comboT -= dt;
            if (comboT <= 0 && rider.mode == PaleRider.Mode.Ground) combo = 1;

            music.SetScene(mode == Mode.Ride ? 2 : mode == Mode.Title ? 0 : 1, rider.Speed, rider.mode == PaleRider.Mode.Air && rider.airTime > 0.35f, av != null, hype);
            music.SetBeds(mode == Mode.Ride ? rider.Speed : mode == Mode.Ufo ? saucer.vel.magnitude * 0.4f : 0,
                mode == Mode.Ride && rider.mode == PaleRider.Mode.Ground ? rider.carve : 0,
                av != null ? Mathf.Max(0, 1 - (rider.pos.z - av.front) / 150) : 0,
                mode == Mode.Ufo || mode == Mode.Intro || mode == Mode.Pickup ? 1 : 0.2f);
        }

        void SetMode(Mode m) { mode = m; modeT = 0; }

        void Begin()
        {
            if (mode != Mode.Title) return;
            rider.SetGear(board); riderLook.SetGear(board);
            SetMode(Mode.Intro);
        }

        void TitleCam()
        {
            float a = t * 0.05f;
            cam.transform.position = new Vector3(Q.x + Mathf.Cos(a) * 60, Q.y + 18, Q.z + Mathf.Sin(a) * 60);
            cam.transform.LookAt(Q + Vector3.up * 4);
            saucer.Apply(saucerLook.root);
            saucerLook.Tick(t, false, 0);
            riderLook.root.gameObject.SetActive(false);
            riderLook.shadow.gameObject.SetActive(false);
        }

        // ---- Start: the quarters --------------------------------------------------------------------
        void Intro(In inp)
        {
            const float walkEnd = 2.6f, beamEnd = 4.2f, liftEnd = 6.2f;
            float u;
            riderLook.root.gameObject.SetActive(modeT < beamEnd);
            if (modeT < walkEnd)
            {
                u = modeT / walkEnd;
                rider.pos = Vector3.Lerp(door, new Vector3(parked.x, padTop, parked.z), u * 0.92f);
                riderLook.root.position = rider.pos + Vector3.up * Mathf.Abs(Mathf.Sin(modeT * 9)) * 0.08f;
                riderLook.root.rotation = Quaternion.Euler(0, 90, 0);
                riderLook.Animate(t, 0, 0, 3, true);
                saucerLook.Tick(t, false, 0);
            }
            else if (modeT < beamEnd)
            {
                u = (modeT - walkEnd) / (beamEnd - walkEnd);
                riderLook.root.position = new Vector3(rider.pos.x, padTop + u * 1.4f, rider.pos.z);
                riderLook.root.localScale = Vector3.one * (1 - u * 0.6f);
                saucerLook.Tick(t, true, 2);
                if (u > 0.95f) { saucerLook.pilot.gameObject.SetActive(true); riderLook.root.localScale = Vector3.one; }
            }
            else
            {
                u = Mathf.Min(1, (modeT - beamEnd) / (liftEnd - beamEnd));
                float e = u * u * (3 - 2 * u);
                saucer.pos = new Vector3(parked.x + (launchTo.x - parked.x) * e, parked.y + e * 30, parked.z + (launchTo.z - parked.z) * e);
                saucerLook.Tick(t, false, 0);
            }
            saucer.Apply(saucerLook.root);
            // Camera: start on the ledge looking at the door, then swing behind the saucer.
            var camA = new Vector3(Q.x + 14, padTop + 4, Q.z - 12);
            var camB = saucer.pos + new Vector3(0, 7, -18);
            float sw = Mathf.Clamp01((modeT - 3.6f) / 2.6f);
            cam.transform.position = Vector3.Lerp(camA, camB, sw * sw * (3 - 2 * sw));
            cam.transform.LookAt(modeT < beamEnd ? rider.pos + Vector3.up * 1.5f : saucer.pos);
            if (modeT > liftEnd || (inp.skip && modeT > 0.3f))
            {
                riderLook.root.gameObject.SetActive(false);
                riderLook.root.localScale = Vector3.one;
                saucerLook.pilot.gameObject.SetActive(true);
                if (modeT <= liftEnd) saucer.pos = new Vector3(launchTo.x, parked.y + 30, launchTo.z);
                saucer.hoverAlt = saucer.pos.y - PaleLand.H(saucer.pos.x, saucer.pos.z);
                SetMode(Mode.Ufo);
                Say("Welcome to " + Place, 0, 2);
            }
        }

        // ---- Flight ---------------------------------------------------------------------------------
        float FlipSign => Mathf.Cos(flipAngle) < 0 ? -1 : 1;

        void Ufo(float dt, In inp)
        {
            saucer.Fly(dt, inp.fwd, inp.steer * FlipSign, inp.lift, inp.boost);
            saucer.Apply(saucerLook.root);
            saucerLook.Tick(t, false, 0);
            riderLook.shadow.gameObject.SetActive(false);
            if (inp.gear) { board = !board; rider.SetGear(board); riderLook.SetGear(board); Say("Now on " + rider.Gear.Name); }
            if (inp.jump && modeT > 0.4f)
            {
                rider.DropFrom(saucer.pos + Vector3.down * 1.6f, saucer.vel * 0.7f, saucer.Forward);
                riderLook.root.gameObject.SetActive(true);
                saucerLook.pilot.gameObject.SetActive(false);
                music.Sfx("drop");
                lastZ = rider.pos.z;
                SetMode(Mode.Ride);
            }
            ChaseCam(dt, saucer.pos, saucer.Forward, 15, 5.5f, inp, null);
        }

        // ---- Riding ---------------------------------------------------------------------------------
        void Ride(float dt, In inp)
        {
            float sign = FlipSign;
            bool air = rider.mode == PaleRider.Mode.Air;
            rider.Step(dt, new RiderInput
            {
                steer = air ? 0 : inp.steer * sign,
                spin = air ? inp.steer * sign : 0,
                flip = air ? -inp.fwd : 0,
                tuck = air ? 0 : Mathf.Max(0, inp.tuck),
                brake = air ? 0 : inp.brake,
                jump = inp.jump,
                grab = air && inp.grab,
            });
            if (inp.gear && rider.mode == PaleRider.Mode.Ground) { board = !board; rider.SetGear(board); riderLook.SetGear(board); Say("Now on " + rider.Gear.Name); }
            if (inp.reset && rider.mode != PaleRider.Mode.Crash) rider.Respawn();
            Events();
            CheckTurn();
            Avalanche(dt);
            GapsAndBridges();

            riderLook.root.SetPositionAndRotation(rider.pos, rider.Pose());
            float crouch = rider.mode == PaleRider.Mode.Air ? 0.35f : Mathf.Max(inp.tuck * 0.8f, rider.carve * 0.25f);
            riderLook.Animate(t, crouch, rider.mode == PaleRider.Mode.Air && inp.grab ? 1 : 0, rider.Speed);
            PlaceShadow();
            // Spray from carving edges.
            if (rider.mode == PaleRider.Mode.Ground && rider.kind == "snow" && rider.Speed > 4)
            {
                int n = Mathf.FloorToInt(rider.carve * Mathf.Min(1, rider.Speed / 15) * 6 + Random.value);
                if (n > 0) Emit(rider.pos, rider.vel, n, 3, 2.2f);
            }
            // The saucer shadows you from above; E calls it down for a pickup.
            saucer.Follow(dt, rider.pos, rider.vel);
            saucer.Apply(saucerLook.root);
            saucerLook.Tick(t, false, 0);
            if (inp.recall && rider.mode != PaleRider.Mode.Crash) { SetMode(Mode.Pickup); music.Sfx("beam"); }
            RideCam(dt, inp, rider.kind == "tunnel" && rider.mode == PaleRider.Mode.Ground);
        }

        float pickupT;
        void Pickup(float dt, In inp)
        {
            rider.vel *= Mathf.Exp(-3 * dt);
            if (rider.mode == PaleRider.Mode.Ground || rider.mode == PaleRider.Mode.Air) rider.Step(dt, new RiderInput { brake = 1 });
            rider.events.Clear();
            bool there = saucer.Swoop(dt, rider.pos);
            saucer.Apply(saucerLook.root);
            pickupT = there ? pickupT + dt : 0;
            float u = Mathf.Min(1, pickupT / 1.3f);
            saucerLook.Tick(t, true, 9);
            riderLook.root.SetPositionAndRotation(rider.pos + Vector3.up * u * 7.5f, rider.Pose());
            riderLook.root.localScale = Vector3.one * (1 - u * 0.5f);
            riderLook.shadow.gameObject.SetActive(u < 0.5f);
            if (u >= 1)
            {
                riderLook.root.gameObject.SetActive(false); riderLook.root.localScale = Vector3.one;
                saucerLook.pilot.gameObject.SetActive(true);
                saucer.hoverAlt = 30; saucer.vel = Vector3.zero;
                av = null;
                SetMode(Mode.Ufo);
            }
            ChaseCam(dt, rider.pos + Vector3.up * 3, camDir, 14, 6, inp, null);
        }

        void PlaceShadow()
        {
            var sh = riderLook.shadow;
            sh.gameObject.SetActive(rider.mode != PaleRider.Mode.Rail);
            if (rider.kind == "tunnel" && rider.mode == PaleRider.Mode.Ground)
            {
                sh.position = rider.pos + rider.n * 0.05f;
                sh.rotation = Quaternion.FromToRotation(Vector3.up, rider.n);
                sh.localScale = Vector3.one;
            }
            else
            {
                float h = PaleLand.H(rider.pos.x, rider.pos.z);
                sh.position = new Vector3(rider.pos.x, h + 0.06f, rider.pos.z);
                sh.rotation = Quaternion.FromToRotation(Vector3.up, PaleLand.Normal(rider.pos.x, rider.pos.z));
                sh.localScale = Vector3.one * Mathf.Max(0.3f, 1 - (rider.pos.y - h) / 25);
            }
        }

        // ---- Scoring --------------------------------------------------------------------------------
        void Award(string text, float pts, int kind)
        {
            int total = Mathf.RoundToInt(pts * combo);
            score += total;
            Say(combo > 1 ? $"{text} x{combo}" : text, total, kind);
            combo = Mathf.Min(8, combo + 1);
            comboT = 4;
        }

        void Say(string text, int pts = 0, int kind = 0)
        {
            feed.Insert(0, new Pop { text = pts > 0 ? $"{text}  +{pts:N0}" : text, until = Time.time + 2.6f, kind = kind });
            if (feed.Count > 5) feed.RemoveAt(feed.Count - 1);
        }

        void Events()
        {
            foreach (var e in rider.events)
            {
                switch (e.type)
                {
                    case "land":
                        {
                            int halfTurns = Mathf.RoundToInt(e.spin / Mathf.PI);
                            int flips = Mathf.RoundToInt(Mathf.Abs(e.flip) / (Mathf.PI * 2));
                            var parts = new List<string>();
                            float pts = 0;
                            if (e.dropping) { parts.Add("Saucer drop"); pts += 300; }
                            if (halfTurns >= 1) { parts.Add((halfTurns * 180).ToString()); pts += halfTurns * 180 * 2.2f; }
                            if (flips >= 1) { parts.Add((flips == 2 ? "Double " : flips >= 3 ? "Triple " : "") + (e.flip > 0 ? "Backflip" : "Frontflip")); pts += flips * 650; }
                            if (e.grab > 0.3f) { parts.Add(Names[nameIdx, 2]); pts += 120 + e.grab * 250; }
                            if (e.airTime > 1.6f && !e.dropping) parts.Add("Big air");
                            pts += Mathf.Max(0, e.airTime - 0.4f) * (e.dropping ? 40 : 140);
                            if (gapFeature != null && PaleLand.CrevasseInfo(rider.pos.x, rider.pos.z, out _) == null) { parts.Add("Crevasse gap"); pts += 500; }
                            gapFeature = null;
                            if (parts.Count > 0)
                            {
                                if (!e.clean) parts.Add("(sketchy)");
                                pts *= e.clean ? 1.3f : 0.7f;
                                Award(string.Join(" + ", parts), pts, pts > 1400 ? 2 : 0);
                                music.Sfx(pts > 1400 ? "big" : "trick");
                                if (pts > 1400) hype = 1;
                            }
                            music.Sfx("land", Mathf.Min(1, e.impact / 15));
                            Emit(rider.pos, rider.vel, Mathf.Min(40, 6 + Mathf.FloorToInt(e.impact * 1.5f)), 5, 3.5f);
                            break;
                        }
                    case "crash":
                        Say(e.why == "crevasse" ? "Swallowed by the crevasse" : e.why == "avalanche" ? "Buried by the avalanche" : e.why == "ice" ? "Iced" : "Wiped out", 0, 1);
                        combo = 1; gapFeature = null;
                        music.Sfx("crash");
                        Emit(rider.pos, rider.vel, 40, 6, 4);
                        break;
                    case "rail-on": music.Sfx("grind"); break;
                    case "rail-off": if (e.time > 0.25f) Award("Frozen falls grind", e.time * 450, 0); break;
                    case "tube-360": Award("Tunnel 360", 900, 2); music.Sfx("big"); hype = 1; break;
                    case "tube-out": if (e.max > 2.2f && e.max < Mathf.PI * 2) Award("Tunnel wallride", 250 + e.max * 60, 0); break;
                    case "respawn": av = null; break;
                }
            }
            rider.events.Clear();
        }

        void GapsAndBridges()
        {
            var f = PaleLand.CrevasseInfo(rider.pos.x, rider.pos.z, out bool bridged);
            if (f == null) return;
            if (rider.mode == PaleRider.Mode.Air && !bridged) gapFeature = f.id;
            if (rider.mode == PaleRider.Mode.Ground && bridged && bridgeSeen.Add(f.id)) Award("Ice bridge", 350, 0);
        }

        // ---- Wisps and the Hoarwalker ---------------------------------------------------------------
        readonly List<string> took = new List<string>();
        void Wisps()
        {
            took.Clear();
            foreach (var kv in land.wisps)
            {
                var w = kv.Value;
                if (!w.go) continue;
                w.go.transform.rotation = Quaternion.Euler(0, (t * 2 + w.spin) * Mathf.Rad2Deg, 0);
                if (w.go.transform.childCount > 0) w.go.transform.GetChild(0).localScale = Vector3.one * (1 + 0.25f * Mathf.Sin(t * 5 + w.spin));
                if (mode != Mode.Ride || rider.mode == PaleRider.Mode.Crash) continue;
                if ((w.pos - (rider.pos + Vector3.up)).sqrMagnitude < 2.4f * 2.4f) took.Add(kv.Key);
            }
            foreach (var id in took)
            {
                var w = land.wisps[id];
                land.Collect(id);
                score += 50 * combo;
                music.Sfx("wisp", w.i);
                Emit(w.pos, rider.vel, 10, 3, 2);
                chains.TryGetValue(w.chain, out int c);
                chains[w.chain] = ++c;
                if (c == w.n) { Award("Wisp chain", 700, 2); music.Sfx("big"); }
            }
        }

        void Hoarwalker(float dt)
        {
            Vector3 focus = mode == Mode.Ride ? rider.pos : saucer.pos;
            walkerT += dt;
            if (!walkerOn && walkerT > walkerNext && (mode == Mode.Ride || mode == Mode.Ufo))
            {
                walkerOn = true; walkerT = 0; walkerSide = Random.value < 0.5f ? -1 : 1;
                walkerZ = focus.z + 60;
                Say("Something walks in the fog");
            }
            if (!walkerOn) { colossus.SetActive(false); return; }
            // It keeps pace beside you, about 120 m off, then turns away into the white.
            walkerZ += Mathf.Max(6, (mode == Mode.Ride ? rider.vel.z : saucer.vel.z) * 0.92f) * dt;
            int k = PaleLand.ValleyFrame(focus.x, walkerZ).k;
            float off = 125 + Mathf.Max(0, walkerT - 22) * 14;
            float x = (float)PaleLand.ValleyX(k, walkerSide * off, walkerZ);
            colossus.transform.position = new Vector3(x, PaleLand.H(x, walkerZ) - 2, walkerZ);
            colossus.transform.rotation = Quaternion.Euler(0, walkerSide * 17, 0);
            float sw = Mathf.Sin(t * 0.8f);
            if (colLegL) colLegL.localRotation = Quaternion.Euler(sw * 20, 0, 0);
            if (colLegR) colLegR.localRotation = Quaternion.Euler(-sw * 20, 0, 0);
            if (colArmL) colArmL.localRotation = Quaternion.Euler(-sw * 14, 0, 0);
            if (colArmR) colArmR.localRotation = Quaternion.Euler(sw * 14, 0, 0);
            colossus.SetActive(true);
            if (walkerT > 32) { walkerOn = false; walkerT = 0; walkerNext = 70 + Random.value * 60; colossus.SetActive(false); }
        }

        // ---- The Turn: at each bottom, the world slowly turns over --------------------------------------
        void CheckTurn()
        {
            double zt = PaleLand.NextTurnZ(lastZ);
            if (lastZ < zt && rider.pos.z >= zt)
            {
                nameIdx = (nameIdx + 1) % 3;
                if (flipSecs > 0)
                {
                    flipTarget = flipTarget > 0 ? 0 : 1;
                    flipMsg = flipTarget > 0 ? Cap(Place) + " turns over" : Cap(Place) + " rights itself";
                    flipMsgUntil = Time.time + flipSecs;
                }
                Award("The Turn: welcome to " + Place, 1500, 2);
                music.Sfx("turn");
                Embers.Find("pale");
            }
            lastZ = rider.pos.z;
        }

        void UpdateFlip(float dt)
        {
            if (flipSecs <= 0) flipTarget = 0;
            float target = flipTarget * Mathf.PI, rate = flipSecs > 0 ? Mathf.PI / flipSecs : Mathf.PI;
            float d = target - flipAngle;
            if (Mathf.Abs(d) > 1e-4f)
            {
                // Ease in and out: speed follows a sine of progress, so it starts and ends gently.
                float prog = Mathf.Clamp01(flipAngle / Mathf.PI);
                float ease = 0.25f + 1.5f * Mathf.Sin(Mathf.PI * prog);
                flipAngle += Mathf.Sign(d) * Mathf.Min(Mathf.Abs(d), rate * ease * dt);
            }
        }

        // ---- Avalanche ------------------------------------------------------------------------------
        void Avalanche(float dt)
        {
            if (rider.mode == PaleRider.Mode.Ground && rider.Speed > 8) avClock += dt;
            if (av == null && avClock > avNext && PaleLand.Hollowness(rider.pos.z + 200) < 0.01 && rider.mode != PaleRider.Mode.Crash)
            {
                av = new Ava { k = PaleLand.ValleyFrame(rider.pos.x, rider.pos.z).k, front = rider.pos.z - 110, speed = Mathf.Max(16, rider.Speed * 0.8f) };
                avClock = 0; avNext = 50 + Random.value * 50;
                music.Sfx("warn");
                Say("Avalanche!", 0, 1);
            }
            if (av == null) { avaPs.Clear(); return; }
            av.t += dt;
            av.speed = Mathf.Min(44, av.speed + 1.25f * dt);
            av.front += av.speed * dt;
            float gap = rider.pos.z - av.front;
            if (gap < 0 && rider.mode != PaleRider.Mode.Crash) { rider.Crash("avalanche"); av = null; return; }
            if (av.t > 34 || PaleLand.Hollowness(rider.pos.z) > 0.3)
            {
                Award("Outran the avalanche", 2500, 2); music.Sfx("big");
                av = null; return;
            }
            // The powder wall: puffs roll forward and boil upward.
            for (int i = 0; i < avaParts.Length; i++)
            {
                var s = avaSeed[i];
                float z = av.front + s.dz + Mathf.Sin(t * 2 + s.ph) * 2;
                float x = (float)PaleLand.ValleyX(av.k, s.l * 110, z);
                avaParts[i].position = new Vector3(x + Mathf.Cos(t * 1.3f + s.ph) * 3,
                    PaleLand.H(x, z) + 4 + s.y * (0.6f + 0.4f * Mathf.Min(1, av.t / 3)) + Mathf.Sin(t * 3 + s.ph) * 1.5f, z);
                avaParts[i].startSize = s.size;
                avaParts[i].startColor = new Color(0.96f, 0.95f, 1f, 0.8f);
                avaParts[i].remainingLifetime = 10; avaParts[i].startLifetime = 10;
                avaParts[i].rotation = t * 11;
            }
            avaPs.SetParticles(avaParts, avaParts.Length);
        }

        // ---- Cameras ---------------------------------------------------------------------------------
        void LookCam(In inp, float dt)
        {
            if (inp.camYaw != 0 || inp.camPitch != 0)
            {
                // Not inverted (Will: no inverted controls anywhere): L / stick right looks right, I / stick
                // up looks up. Once the world has turned over the screen is upside down, so both follow the screen.
                camYaw += inp.camYaw * FlipSign * 1.8f * dt;
                camPitch = Mathf.Clamp(camPitch - inp.camPitch * FlipSign * 1.2f * dt, -0.6f, 1.1f);
                camIdle = 0;
            }
            else
            {
                camIdle += dt;
                if (camIdle > 1.6f) { camYaw *= Mathf.Exp(-1.5f * dt); camPitch *= Mathf.Exp(-1.5f * dt); }
            }
        }

        Vector3 Orbit(float dist) => Quaternion.AngleAxis(camYaw * Mathf.Rad2Deg, Vector3.up) * camDir * (-dist * Mathf.Cos(camPitch * 0.6f));

        void ChaseCam(float dt, Vector3 target, Vector3 dir, float dist, float hgt, In inp, Vector3? normal)
        {
            LookCam(inp, dt);
            var d = new Vector3(dir.x, 0, dir.z);
            if (d.sqrMagnitude < 1e-4f) d = camDir;
            camDir = Vector3.Lerp(camDir, d.normalized, Mathf.Min(1, dt * 3)).normalized;
            var want = target + Orbit(dist) + Vector3.up * (hgt + Mathf.Sin(camPitch) * dist * 0.7f);
            float g = PaleLand.H(want.x, want.z) + 1.5f;
            if (want.y < g) want.y = g;
            cam.transform.position = Vector3.Lerp(cam.transform.position, want, 1 - Mathf.Exp(-dt * 5));
            Aim(target + camDir * 6, normal);
            cam.fieldOfView += (70 - cam.fieldOfView) * Mathf.Min(1, dt * 2);   // ease back from the ride's wide view
        }

        void RideCam(float dt, In inp, bool inTube)
        {
            LookCam(inp, dt);
            var h = new Vector3(rider.vel.x, 0, rider.vel.z);
            var dir = h.sqrMagnitude > 4 ? h.normalized : new Vector3(rider.fwd.x, 0, rider.fwd.z).normalized;
            camDir = Vector3.Lerp(camDir, dir, Mathf.Min(1, dt * (inTube ? 6 : 3))).normalized;
            float spd = rider.Speed;
            float dist = inTube ? 5.5f : 7.5f + Mathf.Min(6, spd * 0.12f);
            float hgt = inTube ? 1.6f : 2.6f + Mathf.Min(2.5f, spd * 0.04f);
            var want = rider.pos + Orbit(dist) + Vector3.up * (hgt + Mathf.Sin(camPitch) * dist * 0.8f);
            if (inTube && rider.tunnel != null)
            {
                // Stay inside the ice tube.
                var f = rider.tunnel;
                float s = Vector3.Dot(want - f.a, f.dir);
                var onAxis = f.a + f.dir * s;
                var r = want - onAxis;
                if (r.magnitude > f.R - 1.2f) want = onAxis + r.normalized * (float)(f.R - 1.2f);
            }
            else
            {
                float g = PaleLand.H(want.x, want.z) + 1.3f;
                if (want.y < g) want.y = g;
            }
            var p = Vector3.Lerp(cam.transform.position, want, 1 - Mathf.Exp(-dt * (inTube ? 9 : 6)));
            if (av != null)
            {
                float close = Mathf.Max(0, 1 - (rider.pos.z - av.front) / 120);
                p += new Vector3(Random.value - 0.5f, Random.value - 0.5f, 0) * close * 0.5f;
            }
            cam.transform.position = p;
            Aim(rider.pos + Vector3.up * 1.2f + camDir * 5, inTube ? rider.n : (Vector3?)null);
            cam.fieldOfView += (70 + Mathf.Min(24, spd * 0.5f) - cam.fieldOfView) * Mathf.Min(1, dt * 2);
        }

        // Camera up: world up, leaning toward the tube wall you ride (for the 360 feel), then rolled by the Turn.
        void Aim(Vector3 look, Vector3? normal)
        {
            var up = Vector3.up;
            if (normal.HasValue) up = Vector3.Lerp(up, normal.Value, 0.65f).normalized;
            var fwd = (look - cam.transform.position).normalized;
            if (fwd.sqrMagnitude < 1e-6f) return;
            if (flipAngle > 1e-4f) up = Quaternion.AngleAxis(flipAngle * Mathf.Rad2Deg, fwd) * up;
            cam.transform.rotation = Quaternion.LookRotation(fwd, up);
        }

        // ---- HUD (IMGUI, so it needs no Canvas set up in a scene) ------------------------------------------
        void Styles()
        {
            if (big != null) return;
            big = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold };
            big.normal.textColor = Color.white;
            small = new GUIStyle(GUI.skin.label) { fontSize = 16 };
            small.normal.textColor = new Color(1, 1, 1, 0.9f);
            popStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 54, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            titleStyle.normal.textColor = Color.white;
        }

        void Shadowed(Rect r, string s, GUIStyle st, Color c)
        {
            var old = st.normal.textColor;
            st.normal.textColor = new Color(0.08f, 0.04f, 0.16f, 0.75f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
            st.normal.textColor = c;
            GUI.Label(r, s, st);
            st.normal.textColor = old;
        }

        void OnGUI()
        {
            Styles();
            float W = Screen.width, H = Screen.height;
            if (mode == Mode.Title)
            {
                Shadowed(new Rect(0, H * 0.22f, W, 70), Cap(Title), titleStyle, Color.white);
                var c = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 20 };
                Shadowed(new Rect(0, H * 0.22f + 80, W, 30), "Fall from the saucer and ride the white slope to the bottom of the world.", c, Color.white);
                Shadowed(new Rect(0, H * 0.55f, W, 30), $"Riding: {(board ? "snowboard" : "skis")}   (B / X to change)", c, Color.white);
                Shadowed(new Rect(0, H * 0.55f + 34, W, 30), $"The Turn: {(flipSecs <= 0 ? "off (the world never turns over)" : flipSecs >= 10 ? "slow" : "normal")}   (T / d-pad right to change)", c, Color.white);
                Shadowed(new Rect(0, H * 0.55f + 80, W, 30), "Space / A: begin      H / View: back to Haven Isle      M / hold Start: Wander", c, new Color(0.8f, 1f, 0.95f));
                return;
            }
            Shadowed(new Rect(24, 18, 600, 40), Title, big, Color.white);
            Vector3 p = mode == Mode.Ride || mode == Mode.Pickup ? rider.pos : saucer.pos;
            float spd = mode == Mode.Ride ? rider.Speed : saucer.vel.magnitude;
            int above = Mathf.RoundToInt(p.y - PaleLand.H(p.x, p.z));
            string alt = mode == Mode.Ufo ? above + " m up" : rider.mode == PaleRider.Mode.Air ? Mathf.Max(0, above) + " m air" : rider.mode == PaleRider.Mode.Rail ? "grinding" : rider.kind == "tunnel" ? "in the ice" : "";
            double toTurn = PaleLand.NextTurnZ(p.z) - p.z;
            string turn = "The Turn in " + (toTurn >= 1000 ? (toTurn / 1000).ToString("0.0") + " km" : Mathf.RoundToInt((float)toTurn) + " m");
            Shadowed(new Rect(24, 58, 600, 24), $"{Mathf.RoundToInt(spd * 3.6f)} km/h   {alt}", small, Color.white);
            Shadowed(new Rect(24, 80, 600, 24), turn, small, Color.white);
            if (mode == Mode.Ride || mode == Mode.Ufo) Shadowed(new Rect(24, 102, 600, 24), board ? "Snowboard" : "Skis", small, Color.white);
            var right = new GUIStyle(big) { alignment = TextAnchor.UpperRight };
            Shadowed(new Rect(W - 424, 18, 400, 40), score.ToString("N0"), right, Color.white);
            if (combo > 1) Shadowed(new Rect(W - 424, 58, 400, 34), "x" + combo, right, new Color(1f, 0.85f, 0.4f));
            var mr = new GUIStyle(small) { alignment = TextAnchor.UpperRight };
            Shadowed(new Rect(W - 624, 96, 600, 24), "♪ " + PaleMusic.Describe(music.Style, music.UsingCadence) + (music.enabledMusic ? "" : " (off: N)"), mr, new Color(0.75f, 1f, 0.95f));
            // Feed of tricks.
            float y = H * 0.3f;
            for (int i = 0; i < feed.Count; i++)
            {
                var f = feed[i];
                float left = f.until - Time.time;
                if (left <= 0) continue;
                var col = f.kind == 2 ? new Color(1f, 0.9f, 0.5f) : f.kind == 1 ? new Color(1f, 0.5f, 0.6f) : Color.white;
                col.a = Mathf.Clamp01(left / 0.8f);
                Shadowed(new Rect(0, y, W, 30), f.text, popStyle, col);
                y += 32;
            }
            if (av != null)
            {
                var ws = new GUIStyle(popStyle) { fontSize = 26 };
                Shadowed(new Rect(0, H * 0.12f, W, 34), $"Avalanche {Mathf.Max(0, Mathf.RoundToInt(rider.pos.z - av.front))} m behind", ws, new Color(1f, 0.55f, 0.55f));
            }
            if (Time.time < flipMsgUntil) Shadowed(new Rect(0, H * 0.18f, W, 30), flipMsg, popStyle, new Color(1f, 0.95f, 0.8f));
            if (paused) Shadowed(new Rect(0, H * 0.45f, W, 40), "Paused (P / Esc)", titleStyle, Color.white);
            string hint = mode == Mode.Intro ? "Space / A to skip"
                : mode == Mode.Ufo ? "W S fly · A D turn · R F climb and sink · Shift boost · Space drop out · B skis or board · I J K L look · H home to Haven Isle"
                : mode == Mode.Ride ? "A D carve · W tuck · S brake · Space jump · in the air A D spin, W S flip, Shift grab · E call the saucer · R reset · I J K L look"
                : "Beaming up…";
            var hs = new GUIStyle(small) { alignment = TextAnchor.LowerCenter, fontSize = 15, wordWrap = true };
            Shadowed(new Rect(40, H - 60, W - 80, 40), hint + "   ·   N music · Tab help", hs, new Color(1, 1, 1, 0.85f));
            if (help)
            {
                var box = new Rect(W / 2 - 330, H / 2 - 170, 660, 340);
                GUI.Box(box, "");
                var hb = new GUIStyle(small) { wordWrap = true };
                Shadowed(new Rect(box.x + 20, box.y + 14, box.width - 40, box.height - 28),
                    "Saucer: W S fly, A D turn, R F climb and sink, Shift boost, Space drop out anywhere, B skis or board, H home to Haven Isle.\n" +
                    "Riding: A D carve, W tuck, S brake, Space jump. In the air: A D spin, W S flip, Shift grab (land straight or switch).\n" +
                    "Ice tunnels: hold a direction to carve up the wall and over the roof for a 360. Frozen falls: jump onto the lip to grind.\n" +
                    "E calls the saucer to beam you up. R or Backspace resets. Outrun avalanches. Collect rime wisps in chains of seven.\n" +
                    "Look: I J K L or the right stick. Music: N. Pause: P. Back to Wander: M or hold Start.\n" +
                    "Controller: left stick, A jump, B call saucer, X gear, Y reset, triggers tuck and brake, bumpers grab or climb.", hb, Color.white);
            }
        }
    }
}

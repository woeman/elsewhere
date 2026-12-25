using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Elsewhere.Skate
{
    /// <summary>
    /// The skate planets (Will's third world; names rotate: a sesh on the Orrery / a roll on the Drift / a
    /// grind on the Vault). Five skate-park planets orbit a black hole; when another planet's orbit swings
    /// close, hit a ramp fast while it's overhead and the Gyre leap carries you across. Glue between the
    /// parts: the orbit clock, camera (I J K L, never inverted), the Gyre leap, the board rack, HUD and
    /// pause menu. Built in code in the runtime scene "Skate" (SkateTrip). Port of the web preview's main.js.
    /// </summary>
    public class SkateGame : MonoBehaviour
    {
        public bool fromShed;
        const float Fixed = 1f / 120f;

        Planet[] PL => SkateWorld.Planets;
        Camera cam;
        Light holeLight;
        SkateArt.Sky sky;
        SkateArt.Hole hole;
        readonly List<SkateArt.PlanetArt> planetArt = new List<SkateArt.PlanetArt>();
        SkateRider rider;
        SkateFxKit fx;
        SkateAudio sound;
        SkateInput input = new SkateInput();
        SkateSkater S;

        enum Mode { Loading, Rack, World }
        Mode mode = Mode.Loading;
        bool paused, helpOpen, rackFromWorld;
        int menuSel, boardSel;
        string title;
        double orbitT;
        int warp = 1;
        float time, acc, loadFrac;
        string loadStatus = "";

        // Launch windows to the other planets, refreshed four times a second.
        class Window { public Planet B; public float gap; public bool open; public double? at; }
        readonly List<Window> windows = new List<Window>();
        float windowsT;

        // The Gyre leap between planets.
        class GyreLeap { public Planet A, B; public float t, T; public Vector3 Srel, m0, nLand, Erel, pos, up, dir; }
        readonly GyreLeap gyre = new GyreLeap();

        // Camera (positions relative to the current planet's centre).
        float camYaw, camPitch = 0.34f, camDist = 6.2f, camIdle, camFov = 70;
        Vector3 camRel, camHeading = Vector3.forward, camUp = Vector3.up, riderUp = Vector3.up;
        float rackAngle;

        // HUD
        string toast = ""; Color toastCol = Color.white; float toastT, comboShownT;
        string comboList = "", comboPts = "";
        GUIStyle big, mid, small, tiny, titleSt;
        Texture2D white, dot;

        static readonly string[] MenuItems = { "Back to the park", "Choose a board and stance", "Controls", "Ride the portal home to Haven Isle", "Back to the Wander cards" };

        void Start()
        {
            Time.timeScale = 1f;
            var t = SkateTheme.Current;
            title = t.Titles[Random.Range(0, t.Titles.Length)];

            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 9000f; cam.fieldOfView = 70f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
            Glow.Setup(cam);

            // The black hole lights whichever planet you're on; the sky gives a violet ambient.
            var lg = new GameObject("Black hole light");
            lg.transform.SetParent(transform, false);
            holeLight = lg.AddComponent<Light>();
            holeLight.type = LightType.Directional;
            holeLight.color = SkateTheme.Hex(t.HoleLight);
            holeLight.intensity = t.HoleLightIntensity + 0.25f;
            holeLight.shadows = LightShadows.Soft;
            RenderSettings.sun = holeLight;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            Color amb = SkateTheme.Hex(t.AmbientSky) * t.AmbientIntensity, gnd = SkateTheme.Hex(t.AmbientGround) * t.AmbientIntensity;
            RenderSettings.ambientSkyColor = amb;
            RenderSettings.ambientEquatorColor = Color.Lerp(amb, gnd, 0.5f) + SkateTheme.Hex(t.Starlight) * t.StarlightIntensity * 0.3f;
            RenderSettings.ambientGroundColor = gnd;

            sky = SkateArt.BuildSky(transform);
            hole = SkateArt.BuildBlackHole(transform);
            SkateArt.BuildOrbitLines(transform, PL);
            fx = SkateFxKit.Build(transform);
            rider = SkateRider.Build(transform);
            boardSel = Mathf.Clamp(PlayerPrefs.GetInt("skate.board", 0), 0, t.Boards.Length - 1);
            rider.SetBoard(t.Boards[boardSel]);
            sound = SkateAudio.Make(transform);
            Wander.Leaving += Quiet;

            S = new SkateSkater(PL[0]);
            S.stance = PlayerPrefs.GetInt("skate.stance", 1) < 0 ? -1 : 1;
            S.score = PlayerPrefs.GetFloat("skate.score", 0);
            S.bestCombo = PlayerPrefs.GetFloat("skate.best", 0);

            // Start the clock a little before the Ossuary and Vesper pass close.
            for (double tt = 0; tt < 4000; tt += 0.5)
                if (SkateWorld.GapBetween(PL[0], PL[1], tt) < SkateWorld.LaunchWindow) { orbitT = System.Math.Max(0, tt - 40); break; }
            foreach (var P in PL) P.center = SkateWorld.OrbitPos(P, orbitT);

            white = Texture2D.whiteTexture;
            dot = MakeDot();
            StartCoroutine(BuildPlanets());
        }

        void OnDestroy()
        {
            Wander.Leaving -= Quiet;
            if (S != null)
            {
                PlayerPrefs.SetFloat("skate.score", S.score);
                PlayerPrefs.SetFloat("skate.best", S.bestCombo);
                PlayerPrefs.SetInt("skate.stance", S.stance);
            }
            PlayerPrefs.SetInt("skate.board", boardSel);
        }

        void Quiet() { if (sound) sound.Quiet(); }

        IEnumerator BuildPlanets()
        {
            for (int i = 0; i < PL.Length; i++)
            {
                loadStatus = "Building " + PL[i].name + "…";
                yield return null;
                var a = SkateArt.BuildPlanet(transform, PL[i]);
                a.root.position = PL[i].center;
                planetArt.Add(a);
                loadFrac = (i + 1) / (float)PL.Length;
            }
            ComputeWindows();
            mode = Mode.Rack;
            S.Respawn(PL[0]);
            var living = Living.LivingWorlds.Make(transform, "skate", () => rider.root.position);
            living.Place.Centre = () => S.planet.center; living.Place.Radius = () => S.planet.radius;
            living.Ground = (p, x, z) => SkateWorld.HeightAt(S.planet, p.Under(x, z)) - S.planet.radius;
            living.Ball = () => S.planet;
            living.Awake_ = () => !paused && !helpOpen;
            living.Lives = (id, at) => S.mode != SkateSkater.Mode.Gyre;
            // Ollo sweeps beside where you drop in on the first planet.
            Vector3 up = (PL[0].spawnDir + Vector3.Cross(PL[0].spawnDir, PL[0].spawnFwd).normalized * (4.5f / PL[0].radius)).normalized;
            living.Stand("ollo-spindle", planetArt[0].root, PL[0].center + up * SkateWorld.HeightAt(PL[0], up), up, PL[0].center + PL[0].spawnDir * PL[0].radius, 7f);
            SnapCamera();
        }

        static Texture2D MakeDot()
        {
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(16, 16)) / 16f;
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1 - d) * 3)));
                }
            tex.Apply();
            return tex;
        }

        // ---- The loop ------------------------------------------------------------------------------
        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            time += dt;
            Shader.SetGlobalFloat("_SkPulse", 0.5f + 0.5f * Mathf.Sin(time * 1.3f));
            bool grounded = S.mode == SkateSkater.Mode.Ground || S.mode == SkateSkater.Mode.Grind;
            var inp = input.Poll(time, grounded, S.mode == SkateSkater.Mode.Grind);

            if (mode == Mode.Loading) { RackCamera(dt); return; }

            if (input.help) { helpOpen = !helpOpen; sound.Blip("select"); }
            else if (helpOpen && (input.confirm || input.pause || input.back)) { helpOpen = false; return; }
            if (helpOpen) { inp = new SkateControls(); }

            if (mode == Mode.Rack) { Rack(dt, inp); return; }

            if (paused) { Menu(); inp = new SkateControls(); }
            else if (input.pause) { paused = true; menuSel = 0; sound.Blip("select"); }
            else if (input.room) { OpenRack(true); return; }
            else if (input.recenter) camYaw = 0;

            if (!paused && !helpOpen)
                foreach (var ev in inp.events)
                {
                    if (ev.type == "planet") { S.Respawn(PL[ev.planet]); ComputeWindows(); Toast(S.planet.name, SkateTheme.Hex("#8ef0ff")); continue; }
                    S.Handle(ev);
                }

            if (paused) { Draw(0, inp); return; }

            warp = inp.warp && S.mode != SkateSkater.Mode.Gyre ? 10 : 1;
            orbitT += dt * warp;
            for (int i = 0; i < PL.Length; i++)
            {
                PL[i].center = SkateWorld.OrbitPos(PL[i], orbitT);
                if (i < planetArt.Count) planetArt[i].root.position = PL[i].center;
            }
            windowsT -= dt;
            if (windowsT <= 0) { ComputeWindows(); windowsT = 0.25f; }
            if (S.mode == SkateSkater.Mode.Gyre) StepGyre(dt, inp);
            else
            {
                acc += dt;
                int n = 0;
                while (acc >= Fixed && n < 10) { S.Step(Fixed, inp); acc -= Fixed; n++; if (S.mode == SkateSkater.Mode.Gyre) break; }
                if (n >= 10) acc = 0;
                TryGyre();
            }
            DrainEvents();
            Draw(dt, inp);
        }

        void Draw(float dt, SkateControls inp)
        {
            PlaceRider(dt);
            UpdateCamera(dt, inp);
            Vector3 riderWorld = rider.root.position;
            if (S.mode != SkateSkater.Mode.Gyre) fx.TrailTo(riderWorld + riderUp * 0.1f, Mathf.Min(0.6f, S.v.magnitude / 40), false);
            else fx.TrailTo(gyre.pos, 0.6f, false);
            bool anyOpen = false; Window tw = null;
            foreach (var w in windows) if (w.open) { anyOpen = true; if (tw == null) tw = w; }
            for (int i = 0; i < planetArt.Count; i++)
            {
                bool lit = anyOpen && (PL[i] == S.planet || windows.Exists(w => w.open && w.B == PL[i]));
                planetArt[i].Update(lit, time);
            }
            fx.Tether(riderWorld, tw != null ? tw.B.center : riderWorld, tw != null && S.mode != SkateSkater.Mode.Gyre, time);
            fx.Update(dt);
            sound.Tick(S.v.magnitude, S.mode == SkateSkater.Mode.Ground, S.mode == SkateSkater.Mode.Grind);
            sky.Update(dt, cam.transform.position);
            hole.Update(cam);
            holeLight.transform.rotation = Quaternion.LookRotation(S.planet.center.sqrMagnitude > 1 ? S.planet.center.normalized : Vector3.forward);
            HudTick(dt);
        }

        // ---- The board rack (title, and B in the park) ---------------------------------------------
        void OpenRack(bool fromWorld)
        {
            mode = Mode.Rack; rackFromWorld = fromWorld; paused = false;
            sound.Blip("select");
        }

        void Rack(float dt, SkateControls inp)
        {
            var boards = SkateTheme.Current.Boards;
            if (input.navLeft) { boardSel = (boardSel + boards.Length - 1) % boards.Length; rider.SetBoard(boards[boardSel]); sound.Blip("select"); }
            if (input.navRight) { boardSel = (boardSel + 1) % boards.Length; rider.SetBoard(boards[boardSel]); sound.Blip("select"); }
            if (input.stanceNav) { S.stance = -S.stance; sound.Blip("select"); }
            if ((input.back || input.room) && rackFromWorld) { mode = Mode.World; return; }
            if (input.confirm || inp.events.Exists(e => e.type == "pop"))
            {
                mode = Mode.World;
                sound.Blip("gyre");
                if (!rackFromWorld) { S.Respawn(PL[0]); ComputeWindows(); Toast(S.planet.name, SkateTheme.Hex("#8ef0ff")); }
                SnapCamera();
                return;
            }
            // Keep the planets turning and the rider standing, shown off by a slow orbiting camera.
            orbitT += dt;
            for (int i = 0; i < PL.Length; i++)
            {
                PL[i].center = SkateWorld.OrbitPos(PL[i], orbitT);
                if (i < planetArt.Count) planetArt[i].root.position = PL[i].center;
            }
            S.v = Vector3.zero;
            PlaceRider(dt);
            RackCamera(dt);
            fx.Update(dt);
            sound.Tick(0, false, false);
            sky.Update(dt, cam.transform.position);
            hole.Update(cam);
            holeLight.transform.rotation = Quaternion.LookRotation(S.planet.center.normalized);
            HudTick(dt);
        }

        void RackCamera(float dt)
        {
            rackAngle += dt * 14f;
            var P = S != null ? S.planet : PL[0];
            Vector3 p = S != null ? S.p : P.spawnDir * P.radius;
            Vector3 up = p.normalized;
            Vector3 f = S != null ? S.f : P.spawnFwd;
            Vector3 side = Vector3.Cross(up, f).normalized;
            Vector3 around = Quaternion.AngleAxis(rackAngle, up) * (f * 0.6f + side);
            Vector3 eye = P.center + p + around.normalized * 2.6f + up * 1.1f;
            cam.transform.position = eye;
            cam.transform.rotation = Quaternion.LookRotation(P.center + p + up * 0.8f - eye, up);
            cam.fieldOfView = 55;
            camUp = up;
        }

        // ---- Camera --------------------------------------------------------------------------------
        void SnapCamera()
        {
            Vector3 d = S.p.normalized;
            camUp = d; camHeading = S.f;
            camRel = S.p - S.f * camDist + d * 2.6f;
            fx.TrailTo(S.planet.center + S.p, 0, true);
        }

        void UpdateCamera(float dt, SkateControls inp)
        {
            if (inp.camYaw != 0 || inp.camPitch != 0 || inp.zoom != 0) camIdle = 0; else camIdle += dt;
            // L / d-pad right looks right, I looks up (never inverted). Unity's turn is clockwise from
            // above, so here yaw grows with L (the web's shrinks).
            camYaw += inp.camYaw * 2.1f * dt;
            camPitch = Mathf.Clamp(camPitch - inp.camPitch * 1.3f * dt, -0.15f, 1.25f);
            camDist = Mathf.Clamp(camDist + inp.zoom * 7 * dt, 3.2f, 18);
            float speed = S.v.magnitude;
            if (camIdle > 3 && speed > 4) camYaw *= Mathf.Exp(-0.7f * dt);

            bool leap = S.mode == SkateSkater.Mode.Gyre;
            Vector3 center = S.planet.center;
            Vector3 pos = leap ? gyre.pos - center : S.p;
            Vector3 upDir = leap ? gyre.up : S.p.normalized;
            Vector3 travel = leap ? gyre.dir : S.v;
            travel -= upDir * Vector3.Dot(travel, upDir);
            if (travel.magnitude < 1.5f || S.mode == SkateSkater.Mode.Bail) travel = S.f * (S.fakie ? -1 : 1);
            travel.Normalize();
            camHeading = Vector3.Lerp(camHeading, travel, 1 - Mathf.Exp(-(S.mode == SkateSkater.Mode.Air ? 1.5f : 3.2f) * dt));
            camHeading = (camHeading - upDir * Vector3.Dot(camHeading, upDir)).normalized;
            camUp = Vector3.Lerp(camUp, upDir, 1 - Mathf.Exp(-4 * dt)).normalized;
            Vector3 back = Quaternion.AngleAxis(camYaw * Mathf.Rad2Deg, camUp) * -camHeading;
            float dist = camDist + Mathf.Min(4, speed * 0.07f) + (leap ? 8 : 0);
            Vector3 target = pos + camUp * 1.5f;
            Vector3 want = target + back * (Mathf.Cos(camPitch) * dist) + camUp * (Mathf.Sin(camPitch) * dist);
            camRel = Vector3.Lerp(camRel, want, 1 - Mathf.Exp(-(leap ? 10 : 7) * dt));
            if (!leap)
            {
                // Keep the camera above the ground.
                float r = camRel.magnitude; Vector3 dd = camRel / r;
                float h = SkateWorld.HeightAt(S.planet, dd) + 0.8f;
                if (r < h) camRel = dd * h;
            }
            cam.transform.position = center + camRel;
            Vector3 look = center + target + camHeading * 2 - cam.transform.position;
            if (look.sqrMagnitude > 1e-6f) cam.transform.rotation = Quaternion.LookRotation(look, camUp);
            float fovWant = 70 + Mathf.Min(14, speed * 0.3f) + (leap ? 16 : 0);
            camFov += (fovWant - camFov) * Mathf.Min(1, dt * 3);
            cam.fieldOfView = camFov;
        }

        // ---- Launch windows and the Gyre leap -------------------------------------------------------
        void ComputeWindows()
        {
            windows.Clear();
            foreach (var B in PL)
            {
                if (B == S.planet) continue;
                float gap = SkateWorld.GapBetween(S.planet, B, orbitT);
                windows.Add(new Window { B = B, gap = gap, open = gap < SkateWorld.LaunchWindow, at = SkateWorld.NextWindow(S.planet, B, orbitT, 400) });
            }
        }

        Window BestOpen(Vector3 worldPos, Vector3 upDir, out float el)
        {
            Window best = null; el = -2;
            foreach (var w in windows)
            {
                if (!w.open) continue;
                float e = Vector3.Dot((w.B.center - worldPos).normalized, upDir);
                if (best == null || e > el) { best = w; el = e; }
            }
            return best;
        }

        void TryGyre()
        {
            var L = S.launch;
            if (S.mode != SkateSkater.Mode.Air || L == null || L.check) return;
            if (S.airT > 0.3f) { L.check = true; return; }
            bool ok = (L.kind == "ramp" && L.rise > SkateSkater.Tune.GyreMinRise) || (L.gyre && L.rise > 2.5f) ||
                      (L.kind == "pop" && L.speed > 13) || (L.kind == "rail" && L.speed > 11);
            if (!ok) return;
            Vector3 wp = S.planet.center + S.p;
            var b = BestOpen(wp, S.p.normalized, out float el);
            if (b == null || el < 0.22f) return;
            L.check = true;
            StartGyre(b.B, b.gap);
        }

        void StartGyre(Planet B, float gap)
        {
            var A = S.planet;
            Vector3 wp = A.center + S.p;
            Vector3 nLand = (wp - B.center).normalized;
            gyre.A = A; gyre.B = B; gyre.t = 0;
            gyre.T = Mathf.Clamp(1.5f + gap / 55, 1.9f, 4.2f);
            gyre.Srel = S.p;
            Vector3 m0 = S.v; if (m0.magnitude > 40) m0 = m0.normalized * 40;
            gyre.m0 = m0 * (gyre.T * 0.9f);
            gyre.nLand = nLand;
            gyre.Erel = nLand * (SkateWorld.HeightAt(B, nLand) + 1.2f);
            gyre.pos = wp; gyre.dir = S.v.normalized; gyre.up = S.p.normalized;
            S.mode = SkateSkater.Mode.Gyre;
            sound.Blip("gyre");
            Toast("Gyre leap → " + B.name, SkateTheme.Hex("#8ef0ff"));
            fx.RingAt(wp, S.p.normalized, SkateTheme.Hex(SkateTheme.Current.GyreReady), 14, 0.8f);
        }

        void StepGyre(float dt, SkateControls inp)
        {
            gyre.t += dt;
            float s = Mathf.Min(1, gyre.t / gyre.T);
            Vector3 PA = gyre.A.center + gyre.Srel, PB = gyre.B.center + gyre.Erel;
            Vector3 m1 = gyre.nLand * (-9 * gyre.T);
            float s2 = s * s, s3 = s2 * s;
            float h00 = 2 * s3 - 3 * s2 + 1, h10 = s3 - 2 * s2 + s, h01 = -2 * s3 + 3 * s2, h11 = s3 - s2;
            Vector3 prev = gyre.pos;
            gyre.pos = PA * h00 + gyre.m0 * h10 + PB * h01 + m1 * h11;
            if (gyre.t > dt && (gyre.pos - prev).sqrMagnitude > 1e-8f) gyre.dir = (gyre.pos - prev).normalized;
            // The rider's up turns from planet A's to planet B's.
            Vector3 ua = (gyre.pos - gyre.A.center).normalized, ub = (gyre.pos - gyre.B.center).normalized;
            float k = s * s * (3 - 2 * s);
            gyre.up = Vector3.Lerp(ua, ub, k).normalized;
            S.p = gyre.pos - S.planet.center;
            S.AirExtras(dt, inp, gyre.up);
            S.airT += dt;
            if (s >= 1)
            {
                // Arrive: hand over to planet B, falling gently onto its surface.
                var B = gyre.B;
                S.planet = B;
                S.p = gyre.pos - B.center;
                Vector3 d = S.p.normalized;
                Vector3 tangent = gyre.dir - d * Vector3.Dot(gyre.dir, d);
                if (tangent.sqrMagnitude < 1e-4f) tangent = S.f;
                tangent.Normalize();
                S.v = tangent * 10 - d * 4;
                S.mode = SkateSkater.Mode.Air;
                S.launch = new SkateSkater.Launch { check = true };
                S.gyreDone = true;
                camHeading = tangent; camUp = d;
                camRel = S.p - tangent * (camDist + 2) + d * 3;
                ComputeWindows();
                Toast(B.name, SkateTheme.Hex("#8ef0ff"));
                Embers.Find("skate");
            }
        }

        // ---- Skater to visuals ----------------------------------------------------------------------
        void PlaceRider(float dt)
        {
            Vector3 center = S.planet.center;
            Vector3 upWant = S.mode == SkateSkater.Mode.Gyre ? gyre.up : (S.mode == SkateSkater.Mode.Ground || S.mode == SkateSkater.Mode.Bail ? S.n : S.p.normalized);
            riderUp = Vector3.Lerp(riderUp, upWant, 1 - Mathf.Exp(-14 * dt)).normalized;
            if (dt == 0 && mode == Mode.Rack) riderUp = upWant;
            Vector3 pos = S.mode == SkateSkater.Mode.Gyre ? gyre.pos : center + S.p;
            S.FlipPose(out float roll, out float yaw, out float pitch, out float lift);
            float bailK = S.mode == SkateSkater.Mode.Bail ? Mathf.Min(1, (1.25f - S.bailT) * 4) * (S.bailT > 0.3f ? 1 : S.bailT / 0.3f) : 0;
            bool airy = S.mode == SkateSkater.Mode.Air || S.mode == SkateSkater.Mode.Gyre;
            rider.Pose(pos, riderUp, S.f, S.stance, S.crouch, S.mode == SkateSkater.Mode.Ground ? S.lean : 0, S.grab, roll, yaw, pitch, lift, bailK, airy, time);
        }

        void DrainEvents()
        {
            var t = SkateTheme.Current;
            foreach (var e in S.events)
            {
                Vector3 wp = S.planet.center + S.p;
                switch (e.type)
                {
                    case "pop": sound.Blip("pop"); fx.RingAt(wp, S.n, SkateTheme.Hex(t.PopRing), 2.5f, 0.35f); break;
                    case "land": sound.Blip("land"); fx.RingAt(S.planet.center + e.p, e.n, SkateTheme.Hex(t.LandRing), 3.5f, 0.45f); break;
                    case "bail": sound.Blip("bail"); Toast(string.IsNullOrEmpty(e.why) ? "Bail!" : e.why, SkateTheme.Hex(t.BailText)); break;
                    case "bank": sound.Blip("bank"); Toast("+" + Fmt(e.total), SkateTheme.Hex("#ffd27a")); break;
                    case "piece": if (e.name.Contains("flip") || e.name.Contains("Flip") || e.name.Contains("Shove")) sound.Blip("flip"); break;
                    case "spark": fx.SparkAt(S.planet.center + e.p, e.dir, 2); break;
                    case "respawn": SnapCamera(); ComputeWindows(); break;
                }
            }
            S.events.Clear();
        }

        // ---- Pause menu ------------------------------------------------------------------------------
        void Menu()
        {
            if (input.pause || input.back) { paused = false; return; }
            if (input.navUp) { menuSel = (menuSel + MenuItems.Length - 1) % MenuItems.Length; sound.Blip("select"); }
            if (input.navDown) { menuSel = (menuSel + 1) % MenuItems.Length; sound.Blip("select"); }
            if (!input.confirm) return;
            switch (menuSel)
            {
                case 0: paused = false; break;
                case 1: OpenRack(true); break;
                case 2: helpOpen = true; break;
                case 3: Quiet(); SkateTrip.Home(); break;
                case 4: Quiet(); Wander.RaiseLeaving(); Wander.ReturnToMenu(); break;
            }
        }

        // ---- HUD -------------------------------------------------------------------------------------
        void Toast(string msg, Color c) { toast = msg; toastCol = c; toastT = 1.6f; }
        static string Fmt(float n) => Mathf.RoundToInt(n).ToString("N0");
        static string Secs(double s) { int v = Mathf.Max(0, (int)System.Math.Round(s)); return v / 60 + ":" + (v % 60).ToString("00"); }

        void HudTick(float dt)
        {
            toastT -= dt;
            comboShownT -= dt;
            if (S.combo.Count > 0)
            {
                comboList = string.Join(" + ", S.combo);
                comboPts = Fmt(S.comboPts) + " × " + S.comboMult;
                comboShownT = 1.4f;
            }
            else if (comboShownT <= 0) { comboList = ""; comboPts = ""; }
        }

        void Styles()
        {
            if (big != null) return;
            titleSt = new GUIStyle(GUI.skin.label) { fontSize = 56, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter };
            big = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            mid = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            small = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            tiny = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
        }

        static void Shadowed(Rect r, string s, GUIStyle st, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, c.a * 0.6f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
            GUI.color = c; GUI.Label(r, s, st);
            GUI.color = old;
        }

        void Panel(Rect r, float a = 0.55f)
        {
            GUI.color = new Color(0.04f, 0.01f, 0.08f, a); GUI.DrawTexture(r, white); GUI.color = Color.white;
        }

        void OnGUI()
        {
            Styles();
            float W = Screen.width, H = Screen.height;
            var ink = new Color(0.94f, 0.9f, 1f);
            var gold = new Color(1f, 0.82f, 0.48f);
            var cyan = new Color(0.56f, 0.94f, 1f);

            if (mode == Mode.Loading)
            {
                Panel(new Rect(0, 0, W, H), 0.85f);
                Shadowed(new Rect(0, H * 0.3f, W, 80), title, titleSt, ink);
                Shadowed(new Rect(0, H * 0.3f + 80, W, 30), loadStatus, mid, cyan);
                Panel(new Rect(W * 0.35f, H * 0.3f + 120, W * 0.3f, 6), 0.9f);
                GUI.color = cyan; GUI.DrawTexture(new Rect(W * 0.35f, H * 0.3f + 120, W * 0.3f * loadFrac, 6), white); GUI.color = Color.white;
                return;
            }

            if (mode == Mode.Rack)
            {
                var b = SkateTheme.Current.Boards[boardSel];
                Shadowed(new Rect(0, H * 0.06f, W, 70), title, titleSt, ink);
                Shadowed(new Rect(0, H * 0.06f + 66, W, 30), "Five skate parks orbiting a black hole. When a planet swings close, hit a ramp fast while it's overhead and leap across.", mid, new Color(0.8f, 0.74f, 0.92f));
                Panel(new Rect(W * 0.5f - 230, H * 0.68f, 460, 120));
                Shadowed(new Rect(0, H * 0.68f + 8, W, 36), "‹  " + b.name + "  ›", big, gold);
                Shadowed(new Rect(0, H * 0.68f + 46, W, 26), (S.stance > 0 ? "Regular" : "Goofy") + " stance   ·   board " + (boardSel + 1) + " of " + SkateTheme.Current.Boards.Length, mid, ink);
                Shadowed(new Rect(0, H * 0.68f + 78, W, 26), "A / D or stick: board   ·   Q / E, Tab, LB / RB or X: stance   ·   A, Enter or Space: " + (rackFromWorld ? "back to it" : "drop in"), tiny.WithCenter(), new Color(0.75f, 0.7f, 0.85f));
                Shadowed(new Rect(16, H - 30, W, 24), "H / View: controls   ·   " + WanderReturn.Hint, tiny, new Color(0.7f, 0.66f, 0.8f));
                if (helpOpen) Help(W, H, ink);
                return;
            }

            // Toast and combo.
            if (toastT > 0) Shadowed(new Rect(0, H * 0.2f, W, 44), toast, big, new Color(toastCol.r, toastCol.g, toastCol.b, Mathf.Clamp01(toastT * 2)));
            if (comboList.Length > 0)
            {
                Shadowed(new Rect(W * 0.1f, H * 0.72f, W * 0.8f, 50), comboList, mid, ink);
                Shadowed(new Rect(0, H * 0.72f + 46, W, 30), comboPts, big, gold);
            }

            // Score and state.
            Panel(new Rect(12, 12, 260, 112));
            Shadowed(new Rect(22, 16, 240, 30), Fmt(S.score), big.WithLeft(), gold);
            Shadowed(new Rect(22, 50, 240, 20), "Best combo " + Fmt(S.bestCombo), small, ink);
            Shadowed(new Rect(22, 72, 240, 20), Mathf.RoundToInt(S.v.magnitude * 3.6f) + " km/h   ·   " + (S.stance > 0 ? "Regular" : "Goofy") + (S.fakie ? " · fakie" : ""), small, ink);
            string label = S.mode == SkateSkater.Mode.Ground ? "Rolling" : S.mode == SkateSkater.Mode.Air ? "Airborne" : S.mode == SkateSkater.Mode.Grind ? (S.grind != null ? S.grind.name : "Grinding") : S.mode == SkateSkater.Mode.Bail ? "Bailed" : "Gyre leap";
            Shadowed(new Rect(22, 94, 240, 20), label + (warp > 1 ? " · spinning the Gyre ×" + warp : ""), small, cyan);

            // Planet name.
            Shadowed(new Rect(W - 432, 14, 420, 28), S.planet.name, big.WithRight(), ink);
            Shadowed(new Rect(W - 432, 46, 420, 40), S.planet.blurb + " Radius " + S.planet.radius + " m.", small.WithRight(), new Color(0.8f, 0.74f, 0.92f));

            // Launch window panel.
            Window open = null, soon = null;
            foreach (var w in windows)
            {
                if (w.open && open == null) open = w;
                if (w.at.HasValue && (soon == null || w.at.Value < soon.at.Value)) soon = w;
            }
            Panel(new Rect(12, H - 92, 430, 78), open != null ? 0.7f : 0.5f);
            if (open != null)
            {
                Shadowed(new Rect(22, H - 88, 410, 24), "Launch window: " + open.B.name, small, cyan);
                Shadowed(new Rect(22, H - 64, 410, 44), "Hit any ramp fast while it's overhead (follow the marker). " + Mathf.RoundToInt(open.gap) + " m gap.", tiny, ink);
            }
            else
            {
                Shadowed(new Rect(22, H - 88, 410, 24), "Next close pass", small, ink);
                Shadowed(new Rect(22, H - 64, 410, 44), (soon != null ? soon.B.name + " in " + Secs((soon.at.Value - orbitT) / warp) + "   ·   " : "No planet close for a while   ·   ") + "hold T or d-pad up to spin the Gyre", tiny, ink);
            }

            Marker(W, H, open ?? soon, open != null);
            Orrery(W, H, open);
            Shadowed(new Rect(W - 330, H - 26, 320, 22), "H / View: controls   ·   Esc / Start: pause", tiny.WithRight(), new Color(0.7f, 0.66f, 0.8f));

            if (paused)
            {
                Panel(new Rect(0, 0, W, H), 0.7f);
                Shadowed(new Rect(0, H * 0.18f, W, 80), title, titleSt, ink);
                for (int i = 0; i < MenuItems.Length; i++)
                {
                    var c = i == menuSel ? gold : ink;
                    Shadowed(new Rect(0, H * 0.38f + i * 40, W, 36), (i == menuSel ? "›  " : "") + MenuItems[i], mid, c);
                }
                Shadowed(new Rect(0, H * 0.38f + MenuItems.Length * 40 + 20, W, 30), "Up / down to choose, A / Enter to pick, Start / Esc to skate on", mid, new Color(0.73f, 0.67f, 0.85f));
            }
            if (helpOpen) Help(W, H, ink);
        }

        void Marker(float W, float H, Window w, bool open)
        {
            if (w == null || S.mode == SkateSkater.Mode.Gyre) return;
            Vector3 sp = cam.WorldToScreenPoint(w.B.center);
            bool behind = sp.z < 0;
            float x = sp.x, y = H - sp.y;
            bool on = !behind && x > 20 && x < W - 20 && y > 20 && y < H - 20;
            if (!on)
            {
                float dx = x - W / 2, dy = y - H / 2;
                if (behind) { dx = -dx; dy = -dy; }
                float k = Mathf.Min((W / 2 - 60) / Mathf.Max(1, Mathf.Abs(dx)), (H / 2 - 80) / Mathf.Max(1, Mathf.Abs(dy)));
                x = W / 2 + dx * k; y = H / 2 + dy * k;
            }
            float a = open ? 1 : 0.55f;
            var c = open ? new Color(0.5f, 0.99f, 1f, a) : new Color(0.76f, 0.48f, 1f, a);
            GUI.color = c;
            float rr = open ? 26 + Mathf.Sin(time * 6) * 3 : 20;
            GUI.DrawTexture(new Rect(x - rr, y - rr, rr * 2, rr * 2), dot);
            GUI.color = Color.white;
            int dist = Mathf.RoundToInt(Vector3.Distance(w.B.center, S.planet.center) - w.B.radius - S.planet.radius);
            Shadowed(new Rect(x - 150, y + rr, 300, 22), w.B.name + " · " + dist + " m" + (open ? "" : " (not yet)") + (on ? "" : "  ›"), tiny.WithCenter(), new Color(1, 1, 1, a));
        }

        void Orrery(float W, float H, Window open)
        {
            const float size = 180; float sc = size / 2 / 1250f;
            float cx = W - size / 2 - 14, cy = H - size / 2 - 34;
            Panel(new Rect(cx - size / 2, cy - size / 2, size, size), 0.45f);
            foreach (var P in PL)
                for (int i = 0; i < 40; i++)
                {
                    float a = i / 40f * Mathf.PI * 2, r = P.orbit.a * sc;
                    GUI.color = new Color(0.72f, 0.55f, 1f, 0.35f);
                    GUI.DrawTexture(new Rect(cx + Mathf.Cos(a) * r - 1, cy + Mathf.Sin(a) * r - 1, 2, 2), dot);
                }
            GUI.color = new Color(1f, 0.69f, 0.4f); GUI.DrawTexture(new Rect(cx - 6, cy - 6, 12, 12), dot);
            GUI.color = Color.black; GUI.DrawTexture(new Rect(cx - 4, cy - 4, 8, 8), dot);
            foreach (var P in PL)
            {
                float r = 3 + P.radius / 22;
                // Seen from above (+z is up the screen).
                float px = cx + P.center.x * sc, py = cy - P.center.z * sc;
                if (P == S.planet) { GUI.color = Color.white; GUI.DrawTexture(new Rect(px - r - 4, py - r - 4, (r + 4) * 2, (r + 4) * 2), dot); }
                GUI.color = SkateTheme.Hex(SkateTheme.Current.Planets[P.id].accent);
                GUI.DrawTexture(new Rect(px - r, py - r, r * 2, r * 2), dot);
                if (open != null && open.B == P)
                {
                    GUI.color = new Color(0.56f, 0.94f, 1f, 0.9f);
                    for (int i = 1; i < 10; i++)
                    {
                        float k = i / 10f;
                        GUI.DrawTexture(new Rect(Mathf.Lerp(cx + S.planet.center.x * sc, px, k) - 1.5f, Mathf.Lerp(cy - S.planet.center.z * sc, py, k) - 1.5f, 3, 3), dot);
                    }
                }
            }
            GUI.color = Color.white;
        }

        void Help(float W, float H, Color ink)
        {
            Panel(new Rect(0, 0, W, H), 0.82f);
            Shadowed(new Rect(0, H * 0.08f, W, 50), "How to skate the Orrery", big, ink);
            Shadowed(new Rect(W * 0.06f, H * 0.18f, W * 0.42f, H * 0.7f),
                "Controller (Skate-style flick it)\n\n" +
                "Left stick: steer, and turn your body in the air\nA: push   ·   B: brake\n" +
                "Right stick: pull down, then flick up to ollie (a faster flick pops higher)\n" +
                "Pull up, flick down: nollie\nDown, then up-left / up-right: kickflip / heelflip (mirrored for goofy)\n" +
                "Down, half circle through a side to the top: 360 flip or hardflip\nDown, swing to a side and let go: pop shove-it\n" +
                "A flick out in the air: a late flip\nLB / RB: add a 180 left / right (tap before you pop to wind it up)\n" +
                "LT / RT: grab   ·   hold the stick on a rail: 5-0, nosegrind, lipslide\n" +
                "D-pad left / right: camera   ·   d-pad up (hold): spin the Gyre   ·   d-pad down: recentre\n" +
                "Y: drop in again   ·   X: swap stance   ·   Start: pause   ·   hold Start: back to Wander", small, ink);
            Shadowed(new Rect(W * 0.52f, H * 0.18f, W * 0.42f, H * 0.7f),
                "Keyboard (simplified)\n\n" +
                "W / S: push and brake   ·   A / D: steer, and turn in the air\n" +
                "Hold and release Space: ollie (hold Shift for a nollie)\n" +
                "F kickflip   ·   G heelflip   ·   V shove-it   ·   C 360 flip   ·   X hardflip\n" +
                "Q / E: add a 180 left / right   ·   hold Z: grab\n" +
                "I J K L: camera (L looks right, I looks up)   ·   U / O: zoom\n" +
                "Hold T: spin the Gyre (the orbits run ten times faster)\n" +
                "R: drop in again   ·   Tab: swap stance   ·   1 to 5: jump to a planet   ·   B: board rack\n" +
                "Esc / P: pause   ·   M: back to Wander\n\n" +
                "Gyre ramps glow and carry you up without slowing. When a launch window opens (another planet close overhead), hit any ramp fast and the Gyre leap carries you across.\n\nA, Enter or Esc to close.", small, ink);
        }
    }

    static class GuiStyleExt
    {
        public static GUIStyle WithLeft(this GUIStyle s) => new GUIStyle(s) { alignment = TextAnchor.MiddleLeft };
        public static GUIStyle WithRight(this GUIStyle s) => new GUIStyle(s) { alignment = TextAnchor.UpperRight };
        public static GUIStyle WithCenter(this GUIStyle s) => new GUIStyle(s) { alignment = TextAnchor.MiddleCenter };
    }
}

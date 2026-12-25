using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using static Elsewhere.Welkin.WelkinNoise;

namespace Elsewhere.Welkin
{
    /// <summary>
    /// A soar on the Welkin: ride the dragon up off Haven Isle, through the grey (the cloud deck) and out
    /// over the Fleece, to where the sky runs thin at the edge of space. Ported from the web preview
    /// (preview/dragon-flight/index.html); the flight model, sky, clouds and zones are the same numbers.
    /// Built entirely in code by WelkinTrip.Enter.
    ///
    /// Controller first: left stick climb, dive and bank; A or RT flap; B or LT stoop; right stick camera;
    /// RB look back; X roar; Y light; Back home; Start pause (hold Start: back to Wander).
    /// Keyboard: W/S climb and dive, A/D bank, Space flap, Shift stoop, I J K L camera, B look back,
    /// E roar, T light, R home, Esc pause, H hide the HUD. No mouse. M is the Wander back key.
    /// Nothing is inverted: stick or W up climbs, A / stick left banks left, I / stick up looks up.
    ///
    /// Music hook: WelkinGame.ZoneChanged fires (zone, previous, altitude, speed) when the zone changes
    /// ("sea", "cloud", "above", "edge"); clips in Resources/Welkin/Music crossfade by zone (WelkinAudio).
    /// </summary>
    public class WelkinGame : MonoBehaviour
    {
        public bool fromHorn;

        /// <summary>For music (Cadence) and anything else that wants to follow the climb.</summary>
        public static event Action<string, string, float, float> ZoneChanged;
        public static string Zone { get; private set; } = "sea";
        public static float Altitude { get; private set; }
        public static float Speed { get; private set; }

        // ---- World ---------------------------------------------------------------------------------
        Camera cam;
        Light sun;
        Material skyMat, seaMat, rayMat;
        Transform sky, sea;
        WelkinClouds clouds;
        WelkinDragon dragon;
        WelkinAudio sound;
        TrailRenderer[] trails;
        float trailK;
        ParticleSystem spray;
        readonly Transform[] rays = new Transform[7];
        readonly Vector3[] rayOff = new Vector3[7];
        readonly float[] rayScale = new float[7];
        WelkinArt.LightSet L;
        int lightIdx;
        Color greyLin, horNow, zenNow;

        // ---- Flight state (same names as the preview's F) -------------------------------------------
        Vector3 pos; float yaw, pitch, bank, v = 36f, flapPhase, effort, fold, roarT, lastBeat, shake, climb;
        Vector3 fwd = Vector3.forward;
        static readonly Vector3 StartPos = new Vector3(40, 70, WelkinArt.IsleR + 60);   // off the jetty, south of the isle
        const float StartYaw = 14f;   // heading away from the isle, out over the sea

        // ---- Camera --------------------------------------------------------------------------------
        float camYawOff, camPitchOff = 0.12f, camIdle; bool camInit; Vector3 camPos;

        // ---- Atmosphere, zones, HUD ------------------------------------------------------------------
        float sunVis = 1f, inCloudSm, zoneShownT, simT, hintT = 12f;
        bool wasInCloud, started, paused, hudHidden;
        int menuSel;
        GUIStyle big, small, title, sub;
        Texture2D greyTex;
        float startHeld = -1f;

        static readonly (string zone, string a, string b)[] ZoneNames =
        {
            ("sea", "Low over the Wend", "under the grey"), ("cloud", "In the grey", ""),
            ("above", "Above the Fleece", "the Welkin opens"), ("edge", "The thin sky", "where the Welkin ends"),
        };

        void Start()
        {
            Time.timeScale = 1f;
            // Camera and post: gentle bloom (Glow) plus filmic tone mapping for the bright sky.
            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.5f; cam.farClipPlane = 120000f; cam.fieldOfView = 58f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
            Glow.Setup(cam);
            AddTonemapping();

            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform, false);
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.skybox = null;

            skyMat = new Material(WelkinClouds.Shader("WelkinSky")) { name = "Welkin sky" };
            sky = Mesh(transform, "Sky", Sphere(50000f), skyMat).transform;
            seaMat = new Material(WelkinClouds.Shader("WelkinSea")) { name = "Welkin sea" };
            sea = Mesh(transform, "Sea", WelkinClouds.PolarGrid(WelkinArt.SeaR, 90, 96, 3f, "Sea"), seaMat).transform;
            clouds = new WelkinClouds(transform);
            WelkinIsle.Build(transform);
            dragon = WelkinDragon.Build(transform);
            MakeRays();
            MakeTrails();
            MakeSpray();
            sound = WelkinAudio.Make(transform);
            Wander.Leaving += Quiet;

            Shader.SetGlobalFloat("_WkR", WelkinArt.PlanetR);
            Shader.SetGlobalFloat("_WkSpace", WelkinArt.Space);
            Shader.SetGlobalVector("_WkMoon", new Vector3(-0.55f, 0.42f, 0.72f).normalized);
            ApplyLight(0);

            Home();
            if (fromHorn) Begin();
            else pos = new Vector3(StartPos.x - 400, 140, StartPos.z + 500);   // title: circling out at sea
            greyTex = Texture2D.whiteTexture;
            var living = Living.LivingWorlds.Make(transform, "dragon", () => pos);
            living.Ground = (p, x, z) => Mathf.Max(0f, IsleH(x, z));
            living.Awake_ = () => !paused;
            // Geese keep to thick air; the hatchlings turn back where the sky goes black.
            living.Lives = (id, at) => started && at.y < (id == "cloud-goose" ? 1100f : 1700f);
        }

        void OnDestroy() { Wander.Leaving -= Quiet; }
        void Quiet() { if (sound) sound.Quiet(); }

        void AddTonemapping()
        {
            var go = new GameObject("Welkin tone mapping");
            go.transform.SetParent(transform, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 11f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tm = profile.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);
            vol.sharedProfile = profile;
        }

        static GameObject Mesh(Transform parent, string name, Mesh m, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return go;
        }

        static Mesh Sphere(float r)
        {
            var mb = new MeshBuilder();
            mb.Sphere(Vector3.zero, r, 48, 24);
            var m = mb.ToMesh("Sky dome");
            m.bounds = new Bounds(Vector3.zero, Vector3.one * r * 2f);
            return m;
        }

        // ---- Cloud rays ----------------------------------------------------------------------------
        void MakeRays()
        {
            rayMat = new Material(WelkinClouds.Shader("WelkinRay")) { name = "Welkin rays" };
            rayMat.SetColor("_Body", WelkinArt.Lin(WelkinArt.RayBody));
            rayMat.SetColor("_GlowC", WelkinArt.Lin(WelkinArt.RayGlow));
            for (int i = 0; i < rays.Length; i++)
            {
                rays[i] = Mesh(transform, "Cloud ray " + (i + 1), RayMesh(i * 0.9f), rayMat).transform;
                rayOff[i] = new Vector3((i % 3 - 1) * 90, (i % 2) * 25, -Mathf.Floor(i / 3f) * 80);
                rayScale[i] = 1 + (i % 4) * 0.35f;
            }
        }

        /// <summary>A ray's body: a 52 x 36 m sheet with a round front, a narrower tail and swept-back tips. Front is +z.</summary>
        static Mesh RayMesh(float phase)
        {
            const int nx = 24, nz = 12;
            var v = new Vector3[(nx + 1) * (nz + 1)]; var uv = new Vector2[v.Length]; var ph = new Vector2[v.Length];
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = -26 + 52f * i / nx, z = -18 + 36f * j / nz;
                    float zz = z / 18f, w = Mathf.Sqrt(Mathf.Max(0, 1 - zz * zz)) * (1 - 0.35f * Mathf.Max(0, -zz));
                    int k = j * (nx + 1) + i;
                    v[k] = new Vector3(x * Mathf.Max(0.04f, w), 0, z - Mathf.Pow(Mathf.Abs(x * w) / 26f, 2) * 9f);
                    uv[k] = new Vector2(i / (float)nx, j / (float)nz);
                    ph[k] = new Vector2(phase, 0);
                }
            var t = new int[nx * nz * 6]; int n = 0;
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                    t[n++] = a; t[n++] = c; t[n++] = b; t[n++] = b; t[n++] = c; t[n++] = d;
                }
            var m = new Mesh { name = "Cloud ray" };
            m.vertices = v; m.uv = uv; m.uv2 = ph; m.triangles = t;
            m.RecalculateNormals();
            m.bounds = new Bounds(Vector3.zero, new Vector3(60, 20, 50));
            return m;
        }

        // ---- Trails and spray ------------------------------------------------------------------------
        void MakeTrails()
        {
            trails = new TrailRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                var tr = dragon.Tips[i].gameObject.AddComponent<TrailRenderer>();
                tr.time = 1.1f; tr.minVertexDistance = 0.8f;
                tr.widthCurve = new AnimationCurve(new Keyframe(0, 0.35f), new Keyframe(1, 0.05f));
                tr.sharedMaterial = MagicFx.Smoke;
                tr.shadowCastingMode = ShadowCastingMode.Off; tr.receiveShadows = false;
                tr.colorGradient = Fade(0f);
                trails[i] = tr;
            }
        }

        static Gradient Fade(float k)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0.55f * k, 0), new GradientAlphaKey(0, 1) });
            return g;
        }

        void MakeSpray()
        {
            var go = new GameObject("Sea spray");
            go.transform.SetParent(transform, false);
            spray = go.AddComponent<ParticleSystem>();
            spray.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = spray.main;
            m.maxParticles = 400; m.loop = true; m.playOnAwake = false; m.startLifetime = 1.4f;
            m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = 1f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.9f); m.startColor = new Color(1, 1, 1, 0.8f);
            var e = spray.emission; e.enabled = false;
            var s = spray.shape; s.enabled = false;
            var col = spray.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(Fade(1.6f));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = MagicFx.Smoke;
            spray.Play();
        }

        // ---- Lights ----------------------------------------------------------------------------------
        void ApplyLight(int i)
        {
            lightIdx = (i % WelkinArt.Lights.Length + WelkinArt.Lights.Length) % WelkinArt.Lights.Length;
            L = WelkinArt.Lights[lightIdx];
            float el = L.SunElev * Mathf.Deg2Rad, az = L.SunAzim * Mathf.Deg2Rad;
            // The preview's sun direction. The Welkin keeps the preview's numbers as they are (so its world
            // is the preview's mirror image, which nobody can tell), and the sun sits where it did.
            var sunDir = new Vector3(Mathf.Cos(el) * Mathf.Sin(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Cos(az)).normalized;
            Shader.SetGlobalVector("_WkSun", sunDir);
            var sc = WelkinArt.Lin(L.Sun) * (L.SunPower / 3f);
            Shader.SetGlobalVector("_WkSunCol", (Vector4)sc);
            Shader.SetGlobalVector("_WkZen0", (Vector4)WelkinArt.Lin(L.Zen0)); Shader.SetGlobalVector("_WkHor0", (Vector4)WelkinArt.Lin(L.Hor0));
            Shader.SetGlobalVector("_WkZen1", (Vector4)WelkinArt.Lin(L.Zen1)); Shader.SetGlobalVector("_WkHor1", (Vector4)WelkinArt.Lin(L.Hor1));
            Shader.SetGlobalVector("_WkLimb", (Vector4)WelkinArt.Lin(L.Limb)); Shader.SetGlobalVector("_WkGlow", (Vector4)WelkinArt.Lin(L.Glow));
            Shader.SetGlobalFloat("_WkStarBoost", L.Stars);
            Shader.SetGlobalVector("_WkCloudLit", (Vector4)WelkinArt.Lin(L.CloudLit));
            Shader.SetGlobalVector("_WkCloudShade", (Vector4)WelkinArt.Lin(L.CloudShade));
            Shader.SetGlobalVector("_WkCloudUnder", (Vector4)WelkinArt.Lin(L.CloudUnder));
            Shader.SetGlobalVector("_WkDeep", (Vector4)WelkinArt.Lin(L.Deep));
            Shader.SetGlobalFloat("_WkOvercast", L.Overcast);
            greyLin = WelkinArt.Lin(L.CloudGrey);
            rayMat.SetFloat("_Spots", L.Key == "dusk" ? 1f : 0.15f);
            sun.transform.rotation = Quaternion.LookRotation(-sunDir);
            sun.color = WelkinArt.Hex(L.Sun);
        }

        Vector3 SunDir => Shader.GetGlobalVector("_WkSun");

        // ---- Input -----------------------------------------------------------------------------------
        struct Inp { public float pitch, roll, flap, tuck, camX, camY; public bool back, roar, light, home, pause, begin, hud, up, down, ok; }

        Inp Read()
        {
            var i = new Inp();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                float K(bool b) => b ? 1f : 0f;
                i.pitch = K(kb.wKey.isPressed) + K(kb.upArrowKey.isPressed) - K(kb.sKey.isPressed) - K(kb.downArrowKey.isPressed);
                i.roll = K(kb.dKey.isPressed) + K(kb.rightArrowKey.isPressed) - K(kb.aKey.isPressed) - K(kb.leftArrowKey.isPressed);
                i.flap = K(kb.spaceKey.isPressed);
                i.tuck = Mathf.Max(K(kb.leftShiftKey.isPressed), K(kb.rightShiftKey.isPressed));
                i.camX = K(kb.lKey.isPressed) - K(kb.jKey.isPressed);
                i.camY = K(kb.iKey.isPressed) - K(kb.kKey.isPressed);
                i.back = kb.bKey.isPressed;
                i.roar = kb.eKey.wasPressedThisFrame; i.light = kb.tKey.wasPressedThisFrame; i.home = kb.rKey.wasPressedThisFrame;
                i.pause = kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame;
                i.hud = kb.hKey.wasPressedThisFrame;
                i.begin = kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
                i.up = kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
                i.down = kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame;
                i.ok = kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame;
            }
            var g = Gamepad.current;
            if (g != null)
            {
                Vector2 ls = g.leftStick.ReadValue(), rs = g.rightStick.ReadValue();
                i.pitch += ls.y; i.roll += ls.x;   // stick up climbs, stick left banks left
                i.flap = Mathf.Max(i.flap, Mathf.Max(g.buttonSouth.isPressed ? 1f : 0f, g.rightTrigger.ReadValue()));
                i.tuck = Mathf.Max(i.tuck, Mathf.Max(g.buttonEast.isPressed ? 1f : 0f, g.leftTrigger.ReadValue()));
                i.camX += rs.x; i.camY += rs.y;   // stick up looks up
                i.back |= g.rightShoulder.isPressed;
                i.roar |= g.buttonWest.wasPressedThisFrame; i.light |= g.buttonNorth.wasPressedThisFrame; i.home |= g.selectButton.wasPressedThisFrame;
                i.begin |= g.buttonSouth.wasPressedThisFrame;
                i.up |= g.dpad.up.wasPressedThisFrame; i.down |= g.dpad.down.wasPressedThisFrame;
                i.ok |= g.buttonSouth.wasPressedThisFrame;
                // A quick tap of Start pauses; holding it is the Wander back key (WanderReturn).
                if (g.startButton.wasPressedThisFrame) startHeld = 0f;
                if (startHeld >= 0f) startHeld += Time.unscaledDeltaTime;
                if (startHeld >= 0f && !g.startButton.isPressed) { if (startHeld < 0.45f) i.pause = true; startHeld = -1f; }
            }
#endif
            i.pitch = Mathf.Clamp(i.pitch, -1, 1); i.roll = Mathf.Clamp(i.roll, -1, 1);
            i.camX = Mathf.Clamp(i.camX, -1, 1); i.camY = Mathf.Clamp(i.camY, -1, 1);
            return i;
        }

        // ---- Game flow -------------------------------------------------------------------------------
        void Begin()
        {
            if (started) return;
            started = true; hintT = 12f;
            sound.StartMusic();
            ShowZone(); Emit(Zone, null);
        }

        void Home()
        {
            pos = StartPos; yaw = StartYaw; pitch = 0.08f; bank = 0; v = 36f; camInit = false;
        }

        void Roar()
        {
            roarT = 2.2f; shake = 1f;
            sound.Roar();
            dragon.Roar();
        }

        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            var inp = Read();

            if (!started)
            {
                if (inp.begin) Begin();
                inp = new Inp { flap = 0.5f, roll = 0.18f };   // the dragon circles out at sea under the title
            }
            else if (paused)
            {
                Menu(inp);
                inp = new Inp();
            }
            else
            {
                if (inp.pause) { paused = true; menuSel = 0; }
                if (inp.roar) Roar();
                if (inp.light) ApplyLight(lightIdx + 1);
                if (inp.home) Home();
                if (inp.hud) hudHidden = !hudHidden;
            }

            if (!paused) { simT += dt; StepFlight(dt, inp); }
            float sThrough = Mathf.Max(0, Vector3.Dot(cam.transform.forward, SunDir)) * sunVis;
            float s = dragon.Animate(paused ? 0 : dt, simT, effort, fold, bank, pitch, v, roarT, ref flapPhase, sThrough, WelkinArt.Hex(L.Sun) * (L.SunPower / 3f));
            if (effort > 0.25f && s < 0 && lastBeat >= 0) sound.Whoosh(effort * (1 - fold));
            lastBeat = s;
            dragon.Root.SetPositionAndRotation(pos, Quaternion.Euler(-pitch * Mathf.Rad2Deg, yaw, -bank * Mathf.Rad2Deg));
            StepCamera(dt, inp);

            sky.position = cam.transform.position;
            sea.position = new Vector3(Mathf.Round(cam.transform.position.x / 8) * 8, 0, Mathf.Round(cam.transform.position.z / 8) * 8);
            clouds.Tick(cam.transform.position);
            StepAtmosphere(dt);

            // The cloud rays drift in a slow circle 2 km out, above the Fleece.
            float pa = simT * 0.012f;
            var pc = new Vector3(Mathf.Cos(pa) * 2000, 545, Mathf.Sin(pa) * 2000);
            var heading = new Vector3(-Mathf.Sin(pa), 0, Mathf.Cos(pa));
            var rot = Quaternion.LookRotation(heading);
            for (int i = 0; i < rays.Length; i++)
            {
                rays[i].SetPositionAndRotation(pc + rot * rayOff[i], rot * Quaternion.Euler(0, 0, Mathf.Sin(simT * 0.3f + rayOff[i].x) * 0.08f * Mathf.Rad2Deg));
                rays[i].localScale = Vector3.one * rayScale[i];
            }

            // Wingtip vapour at speed, leaving cloud, or stooping fast.
            float k = Mathf.Max(Smooth(55, 80, v), inCloudSm > 0.2f ? 0.6f : 0f, fold * Smooth(40, 70, v));
            if (Mathf.Abs(k - trailK) > 0.02f || (k == 0 && trailK != 0)) { trailK = k; var fg = Fade(k); foreach (var tr in trails) tr.colorGradient = fg; }

            // Spray when skimming the sea.
            if (!paused && pos.y < 9 && IsleH(pos.x, pos.z) < 0)
            {
                var ep = new ParticleSystem.EmitParams();
                for (int n = 0; n < 6; n++)
                {
                    ep.position = new Vector3(pos.x + (UnityEngine.Random.value - 0.5f) * 6, 0.5f, pos.z + (UnityEngine.Random.value - 0.5f) * 6);
                    ep.velocity = new Vector3((UnityEngine.Random.value - 0.5f) * 6 - fwd.x * 6, 5 + UnityEngine.Random.value * 7, (UnityEngine.Random.value - 0.5f) * 6 - fwd.z * 6);
                    spray.Emit(ep, 1);
                }
            }
            roarT = Mathf.Max(0, roarT - dt);
            if (zoneShownT > 0) zoneShownT -= dt;
            if (started && hintT > 0) hintT -= dt;
            Altitude = pos.y; Speed = v;
        }

        // Flight model: arcade but weighty. Diving trades height for speed, climbing spends it, flapping buys
        // it back, and the air thins as you go up, so the sky has a soft ceiling near space.
        void StepFlight(float dt, Inp inp)
        {
            float alt = pos.y, dens = Mathf.Exp(-Mathf.Max(0, alt - 600) / 2600f);
            fold += ((inp.tuck > 0.3f ? 1 : 0) - fold) * Mathf.Min(1, dt * 4);
            if (Mathf.Abs(inp.pitch) > 0.05f) pitch += inp.pitch * (1.25f - fold * 0.3f) * dt;
            else pitch += (-0.08f - pitch) * 0.5f * dt;                     // settle into a shallow glide
            if (v < 16) pitch -= (16 - v) * 0.07f * dt;                      // stall: the nose drops
            pitch = Mathf.Clamp(pitch, -1.35f, 1.15f);
            bank += (inp.roll * 1.1f - bank) * Mathf.Min(1, dt * 2.6f);
            yaw += bank * 0.95f * dt * Mathf.Clamp(v / 36f, 0.55f, 1.3f) * Mathf.Rad2Deg;   // bank right, turn right
            float want = Mathf.Max(inp.flap, alt < 3 ? 0.3f : 0f);
            effort += (want - effort) * Mathf.Min(1, dt * 3);
            float thrust = effort * 30 * dens * (1 - fold * 0.8f) * Mathf.Max(0, 1 - v / 70f);   // wingbeats push less the faster you go
            float drag = (0.0009f - 0.0005f * fold) * v * v;
            v += (thrust - 9.8f * Mathf.Sin(pitch) - drag) * dt;
            v = Mathf.Clamp(v, 8, 105);
            float sink = Mathf.Max(0, 15 - v) * 0.9f;
            float yr = yaw * Mathf.Deg2Rad;
            fwd = new Vector3(Mathf.Sin(yr) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Cos(yr) * Mathf.Cos(pitch));
            pos += fwd * v * dt; pos.y -= sink * dt;
            float floor = Mathf.Max(2.4f, IsleH(pos.x, pos.z) + 5);
            if (pos.y < floor) { pos.y = floor; if (pitch < 0.05f) pitch += (0.12f - pitch) * Mathf.Min(1, dt * 6); }
            climb = fwd.y * v;
        }

        // Camera: chase behind, orbit on the right stick or I J K L, look back on RB or B.
        void StepCamera(float dt, Inp inp)
        {
            if (Mathf.Abs(inp.camX) + Mathf.Abs(inp.camY) > 0.05f)
            {
                camYawOff += inp.camX * 2.2f * dt;                                               // L / stick right: look right
                camPitchOff = Mathf.Clamp(camPitchOff - inp.camY * 1.6f * dt, -0.6f, 1.25f);     // I / stick up: look up (the camera dips)
                camIdle = 0;
            }
            else
            {
                camIdle += dt;
                if (camIdle > 1.8f) { camYawOff *= Mathf.Exp(-dt * 1.4f); camPitchOff += (0.12f - camPitchOff) * Mathf.Min(1, dt * 1.2f); }
            }
            float yo = camYawOff, po = camPitchOff + pitch * 0.35f, dist = 19 + v * 0.09f;
            if (inp.back) { yo = Mathf.PI + camYawOff * 0.3f; po = 0.3f; dist = 24; }
            float a = yaw * Mathf.Deg2Rad + yo;
            var want = pos + new Vector3(-Mathf.Sin(a) * Mathf.Cos(po), Mathf.Sin(po), -Mathf.Cos(a) * Mathf.Cos(po)) * dist;
            want.y += 3.2f;
            float floor = Mathf.Max(1.2f, IsleH(want.x, want.z) + 2);
            if (want.y < floor) want.y = floor;
            if (!camInit) { camPos = want; camInit = true; }
            else camPos = Vector3.Lerp(camPos, want, 1 - Mathf.Exp(-dt * (inp.back ? 3 : 6)));
            var look = pos + fwd * (inp.back ? 0 : 7) + Vector3.up * 2.2f;
            var p = camPos;
            if (shake > 0) { p += new Vector3(UnityEngine.Random.value - 0.5f, UnityEngine.Random.value - 0.5f, 0) * shake * 0.5f; shake = Mathf.Max(0, shake - dt * 0.8f); }
            float sp = Mathf.Max(0, v - 60) / 45f;
            if (sp > 0) p += new Vector3(UnityEngine.Random.value - 0.5f, UnityEngine.Random.value - 0.5f, 0) * sp * 0.12f;
            // The horizon tilts a little with the bank.
            var up = Quaternion.Euler(0, yaw, 0) * new Vector3(-Mathf.Sin(bank) * 0.25f, 1, 0).normalized;
            cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(look - p, up));
            float fov = 58 + Mathf.Max(0, v - 30) * 0.32f + fold * 6;
            cam.fieldOfView += (Mathf.Min(84, fov) - cam.fieldOfView) * Mathf.Min(1, dt * 2);
        }

        // Atmosphere each frame: sky by altitude, fog and light by cloud cover, zones, the grey.
        void StepAtmosphere(float dt)
        {
            var p = cam.transform.position; float alt = Mathf.Max(0, p.y);
            Shader.SetGlobalFloat("_WkAlt", alt); Shader.SetGlobalFloat("_WkTime", simT);
            float tt = Mathf.Pow(Mathf.Min(1, alt / WelkinArt.Space), 0.8f), ts = tt * tt * (3 - 2 * tt);
            horNow = Color.Lerp(WelkinArt.Lin(L.Hor0), WelkinArt.Lin(L.Hor1), ts);
            zenNow = Color.Lerp(WelkinArt.Lin(L.Zen0), WelkinArt.Lin(L.Zen1), ts);
            float inC = clouds.CloudAt(p);
            inCloudSm += (inC - inCloudSm) * Mathf.Min(1, dt * 5);
            float dIn = clouds.CloudAt(pos);
            // Sunlight at the dragon: full above the deck, patchy below it (through the gaps), dim inside.
            float B = WelkinArt.CloudBase, T = WelkinArt.CloudTop;
            var sd = SunDir;
            float sx = pos.x + sd.x / Mathf.Max(sd.y, 0.08f) * (385 - pos.y), sz = pos.z + sd.z / Mathf.Max(sd.y, 0.08f) * (385 - pos.y);
            float below = 1 - Smooth(0.25f, 0.6f, Cover(sx, sz)) * 0.88f;
            float s0 = pos.y > T + 20 ? 1 : pos.y < B ? below : 1 - (1 - below) * (1 - Smooth(B, T + 20, pos.y));
            sunVis += (s0 * (1 - dIn * 0.8f) - sunVis) * Mathf.Min(1, dt * 3);
            sun.intensity = 1.6f * sunVis * L.SunPower / 3f;
            float aboveDeck = Smooth(B, T + 40, pos.y);
            var deep = WelkinArt.Lin(L.Deep);
            RenderSettings.ambientSkyColor = Color.Lerp(zenNow, greyLin, (1 - aboveDeck) * 0.6f) * (0.55f + aboveDeck * 0.5f);
            RenderSettings.ambientEquatorColor = horNow * 0.7f;
            RenderSettings.ambientGroundColor = Color.Lerp(deep, WelkinArt.Lin(L.CloudLit), aboveDeck * 0.8f) * (0.55f + aboveDeck * 0.5f);
            // Fog: a thin blue haze that thins with height, thick grey inside cloud.
            var fog = Color.Lerp(horNow, greyLin, Mathf.Min(1, inCloudSm * 1.4f));
            if (p.y < B) fog = Color.Lerp(fog, greyLin, 0.35f * (1 - Smooth(B - 200, B, p.y)) + 0.2f);
            float dens = 0.000045f * Mathf.Exp(-alt / 1400f) + inCloudSm * 0.02f;
            Shader.SetGlobalVector("_WkFogCol", (Vector4)fog); Shader.SetGlobalFloat("_WkFogDensity", dens);
            RenderSettings.fogColor = fog.gamma; RenderSettings.fogDensity = dens;
            Shader.SetGlobalVector("_WkSkyRefl", (Vector4)Color.Lerp(p.y < T ? greyLin : horNow, zenNow, 0.25f));
            // The glory and the dragon's shadow on the cloud tops (sun behind you, cloud below).
            Shader.SetGlobalVector("_WkDragon", pos);
            Shader.SetGlobalFloat("_WkGlory", Smooth(T - 20, T + 40, p.y) * (1 - Smooth(T + 300, T + 900, p.y)) * Mathf.Min(1, L.SunElev / 6 + 0.3f) * 0.5f);
            // Zones.
            string nz = inC > 0.35f ? "cloud" : p.y < B ? "sea" : p.y > 1700 ? "edge" : p.y > T - 10 ? "above" : Zone == "cloud" ? "cloud" : Zone;
            if (nz != Zone) { string prev = Zone; Zone = nz; if (started) Emit(Zone, prev); if (Zone != "cloud") ShowZone(); }
            if (wasInCloud && inC < 0.1f && p.y > T - 20 && climb > 0) shake = Mathf.Max(shake, 0.35f);   // the burst through the top
            wasInCloud = inC > 0.5f;
            sound.Tick(v, inCloudSm, aboveDeck);
        }

        void Emit(string zone, string prev)
        {
            sound.Zone(zone);
            if (zone == "edge") Embers.Find("dragon");
            try { ZoneChanged?.Invoke(zone, prev, pos.y, v); } catch (Exception e) { Debug.LogException(e); }
        }

        void ShowZone() { zoneShownT = 4.5f; }

        // ---- Pause menu ------------------------------------------------------------------------------
        static readonly string[] MenuItems = { "Back to the sky", "Return to the start", "Change the light", "Land on Haven Isle", "Back to the Wander cards" };

        void Menu(Inp inp)
        {
            if (inp.pause) { paused = false; return; }
            if (inp.up) menuSel = (menuSel + MenuItems.Length - 1) % MenuItems.Length;
            if (inp.down) menuSel = (menuSel + 1) % MenuItems.Length;
            if (!inp.ok) return;
            switch (menuSel)
            {
                case 0: paused = false; break;
                case 1: Home(); paused = false; break;
                case 2: ApplyLight(lightIdx + 1); break;
                case 3: Quiet(); WelkinTrip.Home(); break;
                case 4: Wander.RaiseLeaving(); Wander.ReturnToMenu(); break;
            }
        }

        // ---- HUD -------------------------------------------------------------------------------------
        void Styles()
        {
            if (big != null) return;
            big = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            sub = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            small = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            title = new GUIStyle(GUI.skin.label) { fontSize = 60, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter };
        }

        static void Shadowed(Rect r, string s, GUIStyle st, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, c.a * 0.55f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
            GUI.color = c; GUI.Label(r, s, st);
            GUI.color = old;
        }

        void OnGUI()
        {
            Styles();
            float W = Screen.width, H = Screen.height;
            var ink = new Color(0.94f, 0.9f, 0.84f);
            // The grey: inside cloud the view whites out.
            float grey = Mathf.Min(0.92f, Mathf.Pow(inCloudSm, 0.8f) * 0.95f);
            if (grey > 0.01f)
            {
                var gc = WelkinArt.Hex(L.CloudGrey); gc.a = grey;
                GUI.color = gc; GUI.DrawTexture(new Rect(0, 0, W, H), greyTex); GUI.color = Color.white;
            }

            if (!started)
            {
                GUI.color = new Color(0.06f, 0.05f, 0.08f, 0.55f); GUI.DrawTexture(new Rect(0, 0, W, H), greyTex); GUI.color = Color.white;
                Shadowed(new Rect(0, H * 0.22f, W, 90), "a soar on the Welkin", title, ink);
                Shadowed(new Rect(W * 0.15f, H * 0.22f + 90, W * 0.7f, 50), "Ride the dragon up off Haven Isle, through the grey and out over the Fleece, to where the sky runs thin.", sub, ink);
                Shadowed(new Rect(W * 0.12f, H * 0.5f, W * 0.36f, 160),
                    "Controller\nLeft stick: climb, dive and bank\nA or RT: flap   ·   B or LT: stoop\nRight stick: camera   ·   RB: look back\nX: roar   ·   Y: light   ·   Back: start again\nStart: pause   ·   hold Start: Wander", small, ink);
                Shadowed(new Rect(W * 0.54f, H * 0.5f, W * 0.36f, 160),
                    "Keyboard\nW and S: climb and dive   ·   A and D: bank\nSpace: flap   ·   Shift: stoop\nI J K L: camera   ·   B: look back\nE: roar   ·   T: light   ·   R: start again\nEsc: pause   ·   M: back to Wander", small, ink);
                Shadowed(new Rect(0, H * 0.78f, W, 40), "Press A, Space or Enter to mount the dragon", sub, new Color(0.91f, 0.79f, 0.56f));
                return;
            }

            if (!hudHidden)
            {
                if (zoneShownT > 0)
                {
                    float a = Mathf.Clamp01(zoneShownT) * Mathf.Clamp01((4.5f - zoneShownT) * 1.5f);
                    foreach (var z in ZoneNames)
                        if (z.zone == Zone)
                        {
                            Shadowed(new Rect(0, H * 0.09f, W, 50), z.a, big, new Color(ink.r, ink.g, ink.b, a));
                            if (z.b.Length > 0) Shadowed(new Rect(0, H * 0.09f + 46, W, 26), z.b, sub, new Color(0.73f, 0.67f, 0.61f, a));
                        }
                }
                Shadowed(new Rect(18, H - 44, 420, 30), Mathf.RoundToInt(pos.y) + " m up   ·   " + Mathf.RoundToInt(v * 3.6f) + " km/h", small, ink);
                if (hintT > 0)
                    Shadowed(new Rect(0, H - 44, W, 30), "Hold Space or A to flap and climb up into the grey.", sub, new Color(ink.r, ink.g, ink.b, Mathf.Clamp01(hintT / 2f)));
            }

            if (paused)
            {
                GUI.color = new Color(0.06f, 0.05f, 0.08f, 0.7f); GUI.DrawTexture(new Rect(0, 0, W, H), greyTex); GUI.color = Color.white;
                Shadowed(new Rect(0, H * 0.2f, W, 80), "Hovering", title, ink);
                for (int i = 0; i < MenuItems.Length; i++)
                {
                    string label = MenuItems[i] + (i == 2 ? ":  " + L.Label : "");
                    var c = i == menuSel ? new Color(0.91f, 0.79f, 0.56f) : ink;
                    Shadowed(new Rect(0, H * 0.4f + i * 40, W, 36), (i == menuSel ? "›  " : "") + label, sub, c);
                }
                Shadowed(new Rect(0, H * 0.4f + MenuItems.Length * 40 + 20, W, 30), "Up / down to choose, A / Enter to pick, Start / Esc to fly on", sub, new Color(0.73f, 0.67f, 0.61f));
            }
        }
    }
}

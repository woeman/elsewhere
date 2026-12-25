using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Elsewhere.Car
{
    /// <summary>
    /// The Braes: the car world's game loop, ported from preview/car-world/main.js. Loading builds the
    /// land (CarWorld), its look (CarArt), the garage and the sound; then the garage, where you pick a
    /// bay and a car and drive out through the portal onto the roads. Speed traps, danger-sign jumps,
    /// drift zones and skill chains as on the web; the seasons turn as you drive (one per 2.4 km).
    ///
    /// Mirroring: Unity is left-handed, so the same numbers draw the world mirrored. The physics and
    /// layout keep the web's numbers; only input-to-rotation signs flip (steer, camera yaw), so A / stick
    /// left still turns left and L / stick right still looks right. The maps flip x to match the view.
    /// </summary>
    public class CarGame : MonoBehaviour
    {
        public bool fromDoor;

        enum Mode { Loading, Garage, Leaving, Drive, Pause, GarageMenu }
        Mode mode = Mode.Loading;
        string loadStatus = "Raising the Highlands…";
        float loadFrac;

        Camera cam;
        CarWorld world;
        CarArt art;
        CarGarage garage;
        CarAudio sound;
        readonly CarInput input = new CarInput();
        CarTheme T => CarTheme.Current;

        // the car being driven
        CarSpec carSpec;
        CarModel model;
        CarBody car;
        GltfWarlock driver;
        Transform driverHolder;

        // drive state (main.js `state`)
        double seasonT = 0.05;
        double? seasonTarget;
        int camMode;
        float lookYaw, lookPitch, camYaw;
        Vector3 camPos;
        bool camInit, lights, lightsAuto = true, photo, bigMap, leftPortal, help;
        float distance, chain, chainIdle, placeT, safeT, driftOut;
        string chainKind = "", lastPlace = "";
        int total;
        readonly Dictionary<string, float> trapCool = new Dictionary<string, float>();
        Activity jumpA; float jumpX, jumpZ; bool jumping;
        Activity driftA; float driftPts;
        float safeX, safeZ, safeH;
        int prevHits, seasonIdx = -1;
        Dictionary<string, int> bests = new Dictionary<string, int>();
        float seasonSaveT;

        // menus, toasts, flash
        int menuSel;
        float flashT = -1; System.Action flashMid; bool flashFired;
        class Toast { public string title, sub, kind; public float t; }
        readonly List<Toast> toasts = new List<Toast>();
        float rumbleT;

        static readonly string[] DriveMenu = { "Keep driving", "Turn the season", "Back to the garage", "Back on the road", "Photo mode", "Controls", "Ride the portal home to Haven Isle", "Back to the Wander cards" };
        static readonly string[] GarageMenuItems = { "Back to the garage", "Controls", "Ride the portal home to Haven Isle", "Back to the Wander cards" };

        struct Cam { public string name; public float dist, height, look, fov; public bool hood, bumper; }
        static readonly Cam[] CAMS =
        {
            new Cam { name = "Chase", dist = 6.2f, height = 1.9f, look = 1.0f, fov = 62 },
            new Cam { name = "Far chase", dist = 9.5f, height = 3.0f, look = 1.1f, fov = 60 },
            new Cam { name = "Hood", hood = true, fov = 72 },
            new Cam { name = "Bumper", bumper = true, fov = 74 },
        };
        const float SEASON_LEN = 2400;

        // maps
        const int MS = 512;           // the relief map, north-up (x mirrored to match the view)
        const int MINI = 168;         // the heading-up minimap
        Color32[] mapPx, miniPx;
        Texture2D mapTex, miniTex, white;
        float miniT;

        // ---------------------------------------------------------------------------------------------
        void Start()
        {
            Time.timeScale = 1f;
            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 7000f; cam.fieldOfView = 62f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.05f, 0.06f, 0.1f);
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
            Glow.Setup(cam);
            AddTonemapping();
            white = Texture2D.whiteTexture;
            LoadSaves();
            Wander.Leaving += Quiet;
            StartCoroutine(Boot());
        }

        void OnDestroy()
        {
            Wander.Leaving -= Quiet;
            SaveSeason();
            Rumble(0, 0);
        }

        void Quiet() { if (sound) sound.Quiet(); Rumble(0, 0); }

        void AddTonemapping()
        {
            var go = new GameObject("Braes tone mapping");
            go.transform.SetParent(transform, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 11f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var tm = profile.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);
            vol.sharedProfile = profile;
        }

        IEnumerator Boot()
        {
            loadStatus = "Raising the Highlands, cutting the cliffs, laying the roads…"; loadFrac = 0.05f;
            yield return null; yield return null;
            world = CarWorld.Build();
            loadStatus = "Planting the glens and letting the sheep out…"; loadFrac = 0.4f;
            yield return null;
            art = CarArt.Build(transform, world);
            art.ApplySeason(seasonT);
            loadStatus = "Opening the garage…"; loadFrac = 0.75f;
            yield return null;
            sound = CarAudio.Make(transform);
            garage = CarGarage.Build(transform, sound);
            loadStatus = "Drawing the map…"; loadFrac = 0.9f;
            yield return null;
            DrawMap();
            driverHolder = new GameObject("Driver").transform;
            driverHolder.SetParent(transform, false);
            driver = GltfWarlock.Load(driverHolder, "Models/Commuter/Commuter", WarlockKind.Commuter, "The Commuter");
            loadFrac = 1;
            var living = Living.LivingWorlds.Make(art.transform, "car", () => car != null ? car.pos : cam.transform.position);
            living.Ground = (p, x, z) => (float)world.At(x, z).y;
            living.Awake_ = () => mode == Mode.Drive && !photo;
            living.Lives = (id, at) => car != null;
            // Deer want dry open ground, clear of the roads and the sea.
            living.Suits = (id, x, z) =>
            {
                if (Mathf.Abs(x) > CarWorld.HALF - 80 || Mathf.Abs(z) > CarWorld.HALF - 80) return false;
                if (id != "red-deer") return true;
                var g = world.At(x, z);
                return g.y > g.water + 1.5 && g.surface == Surface.Grass && world.NormalAt(x, z, false).y > 0.85f;
            };
            living.Gain = () => Shader.GetGlobalFloat("_CwExposure");
            var lay = world.RoadAt(world.PortalX, world.PortalZ, 80);
            Vector3 By(float along, float out_) { float x = (float)(world.PortalX + lay.tx * along - lay.tz * out_), z = (float)(world.PortalZ + lay.tz * along + lay.tx * out_); return new Vector3(x, (float)world.At(x, z).y, z); }
            living.Stand("fergus-tarn", art.transform, By(7f, 0f), Vector3.up, By(20f, 0f), 22f);
            EnterGarage();
        }

        // ---------------------------------------------------------------------------------------------
        // Saves
        void LoadSaves()
        {
            seasonT = PlayerPrefs.GetFloat("braes.season", 0.05f);
            var s = PlayerPrefs.GetString("braes.bests", "");
            bests.Clear();
            foreach (var part in s.Split('|'))
            {
                int k = part.LastIndexOf('=');
                if (k > 0 && int.TryParse(part.Substring(k + 1), out int v)) bests[part.Substring(0, k)] = v;
            }
        }
        void SaveBests()
        {
            var parts = new List<string>();
            foreach (var kv in bests) parts.Add(kv.Key.Replace("|", " ").Replace("=", " ") + "=" + kv.Value);
            PlayerPrefs.SetString("braes.bests", string.Join("|", parts));
        }
        void SaveSeason() => PlayerPrefs.SetFloat("braes.season", (float)seasonT);
        int Best(string key) => bests.TryGetValue(key, out int v) ? v : 0;

        // ---------------------------------------------------------------------------------------------
        // Garage
        void EnterGarage()
        {
            mode = Mode.Garage;
            if (art) art.gameObject.SetActive(false);
            garage.gameObject.SetActive(true);
            garage.ApplyLook(cam);
            garage.Enter();
            sound.SetEngine(null);
            if (model != null) { model.Destroy(); model = null; car = null; }
            if (driverHolder) { driverHolder.SetParent(garage.driverSpot, false); driverHolder.localPosition = Vector3.zero; driverHolder.localRotation = Quaternion.identity; driverHolder.localScale = Vector3.one; }
            cam.fieldOfView = 50f;
            photo = false; bigMap = false;
            ClearDrive();
        }

        // Nothing half-finished carries over from one drive to the next.
        void ClearDrive()
        {
            chain = 0; chainKind = ""; chainIdle = 0;
            driftA = null; driftPts = 0; driftOut = 0;
            jumping = false; jumpA = null;
        }

        void GoDrive()
        {
            mode = Mode.Leaving;
            garage.DriveOut(spec => Flash(() => StartDrive(spec.id)));
            sound.SetEngine(garage.CurrentCar.sound);   // after DriveOut, which may finish a swap
        }

        void Flash(System.Action mid) { flashT = 0; flashMid = mid; flashFired = false; }

        // ---------------------------------------------------------------------------------------------
        // Driving
        void StartDrive(string id)
        {
            carSpec = CarCatalog.ById(id);
            if (model != null) model.Destroy();
            garage.gameObject.SetActive(false);
            art.gameObject.SetActive(true);
            RenderSettings.sun = art.sun;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            model = CarModel.Build(id, transform);
            car = new CarBody(carSpec, model.look, world);
            SeatDriver();
            // start on the road beside the portal lay-by, pointing along the road
            var q = world.RoadAt(world.PortalX, world.PortalZ, 80);
            float x = q.road.xs[q.i], z = q.road.zs[q.i];
            float h = Mathf.Atan2((float)q.tx, (float)q.tz);
            car.Place(x, (float)world.At(x, z).y, z, h);
            camInit = false; leftPortal = false; lookYaw = 0; lookPitch = 0; photo = false;
            safeX = x; safeZ = z; safeH = h;
            prevHits = car.hits;
            ClearDrive();
            mode = Mode.Drive;
            sound.SetEngine(carSpec.sound);
            var (_, _, _, si) = CarWorld.SeasonBlend(seasonT);
            seasonIdx = si;
            art.ApplySeason(seasonT);
            ShowToast("The Braes", carSpec.name + " · " + T.SeasonNames[si]);
            UpdateLightsAuto();
            PoseCar(0);
        }

        void SeatDriver()
        {
            if (!driverHolder || model == null || !model.driverSeat) return;
            driverHolder.SetParent(model.driverSeat, false);
            driverHolder.localPosition = Vector3.zero; driverHolder.localRotation = Quaternion.identity;
            driverHolder.localScale = Vector3.one * (model.driverHeight / 1.75f);
        }

        void ResetToRoad(string msg = "Back on the road")
        {
            var p = car.pos;
            var q = world.RoadAt(p.x, p.z, 200);
            float x, z, h;
            if (q.road != null)
            {
                x = q.road.xs[q.i]; z = q.road.zs[q.i];
                h = Mathf.Atan2((float)q.tx, (float)q.tz);
                var f = car.Forward;
                if (Mathf.Sin(h) * f.x + Mathf.Cos(h) * f.z < 0) h += Mathf.PI;
            }
            else { x = safeX; z = safeZ; h = safeH; }
            car.Place(x, (float)world.At(x, z).y, z, h);
            prevHits = car.hits;
            BreakChain();
            ShowToast(msg, "");
        }

        float SunElev()
        {
            var (a, b, f, _) = CarWorld.SeasonBlend(seasonT);
            return Mathf.Lerp(T.Seasons[a].sunElev, T.Seasons[b].sunElev, f);
        }
        void UpdateLightsAuto() { if (lightsAuto) lights = SunElev() < 0.36f; }

        float Winterness()
        {
            var (a, b, f, _) = CarWorld.SeasonBlend(seasonT);
            return (T.Seasons[a].weather == "snow" ? 1 - f : 0) + (T.Seasons[b].weather == "snow" ? f : 0);
        }

        void TurnSeason()
        {
            seasonTarget = System.Math.Floor(seasonT) + 1.0;
            ShowToast("The season turns", T.SeasonNames[(int)System.Math.Floor(seasonTarget.Value) % 4]);
        }

        /// <summary>The body on the physics, the wheels on their springs (physics.js's visual update).</summary>
        void PoseCar(float dt)
        {
            if (model == null || car == null) return;
            model.root.position = car.pos - car.q * car.com;
            model.root.rotation = car.q;
            for (int i = 0; i < 4 && i < model.wheels.Count; i++)
            {
                var w = car.wheels[i]; var (pivot, spin) = model.wheels[i];
                var lp = pivot.localPosition;
                lp.y = Mathf.Min(w.rest + 0.12f, Mathf.Max(w.rest - car.travel * 0.6f, w.rest + (0.42f * car.travel - w.comp)));
                pivot.localPosition = lp;
                pivot.localRotation = w.front ? Quaternion.AngleAxis(car.steer * Mathf.Rad2Deg, Vector3.up) : Quaternion.identity;
                w.spinAng += w.spinVel * dt;
                spin.localRotation = Quaternion.AngleAxis(w.spinAng * Mathf.Rad2Deg, Vector3.right);
            }
            model.SetBrake(car.reverse ? 0 : input.car.brake);
            model.SetHeadlights(lights ? 1 : 0);
        }

        // ---------------------------------------------------------------------------------------------
        void Update()
        {
            float dt = Mathf.Min(1f / 30f, Time.deltaTime);
            if (mode == Mode.Loading) return;
            input.Poll(dt);
            TickFlash(dt);
            TickToasts(dt);
            TickRumble(dt);
            if (input.help) help = !help;

            if (mode == Mode.Garage || mode == Mode.Leaving || mode == Mode.GarageMenu)
            {
                if (mode == Mode.GarageMenu) { if (Menu(GarageMenuItems, GarageMenuPick)) return; }
                else if (mode == Mode.Garage)
                {
                    if (input.pause || input.back) { mode = Mode.GarageMenu; menuSel = 0; }
                    else if (input.ok) GoDrive();
                }
                if (mode != Mode.GarageMenu) garage.Tick(dt, input, cam);
                if (driver) driver.Drive(new WarlockMotion { grounded = true });
                if (driverHolder) driverHolder.gameObject.SetActive(mode != Mode.Leaving);
                sound.Tick(null, false);
                return;
            }

            // drive / pause
            if (driverHolder) { var c = CAMS[camMode]; driverHolder.gameObject.SetActive(!c.hood && !c.bumper); }
            if (driver) driver.Drive(new WarlockMotion { grounded = true, riding = true });
            if (mode == Mode.Pause) { if (Menu(DriveMenu, DriveMenuPick)) return; }
            else
            {
                if (input.pause) { if (photo) photo = false; else { mode = Mode.Pause; menuSel = 0; } }
                if (input.photo) photo = !photo;
                if (input.camera) { camMode = (camMode + 1) % CAMS.Length; camInit = false; ShowToast(CAMS[camMode].name, "camera"); }
                if (input.reset) ResetToRoad();
                if (input.season) TurnSeason();
                if (input.horn) sound.Horn(carSpec.bay);
                if (input.lights) { lightsAuto = false; lights = !lights; }
                if (input.map) bigMap = !bigMap;
            }
            if (car == null) return;
            bool running = mode == Mode.Drive && !photo;
            if (running)
            {
                car.thr = car.reverse ? input.car.brake : input.car.throttle;
                car.Step(dt, input.car, art.Frozen, Winterness());
                float moved = car.grounded > 0 ? car.speed * dt : 0;
                distance += moved;
                if (seasonTarget.HasValue)
                {
                    seasonT = System.Math.Min(seasonTarget.Value, seasonT + dt * 0.45);
                    if (seasonT >= seasonTarget.Value - 1e-4) seasonTarget = null;
                }
                else seasonT += moved / SEASON_LEN;
                if (seasonT > 400) seasonT -= 400;
                Activities(dt);
                if (car.inWater > 1.4f) { sound.Play("splash"); ResetToRoad("Into the water"); }
                if (car.upsideT > 1.6f) ResetToRoad();
                float lim = (float)CarWorld.HALF - 20;
                if (Mathf.Abs(car.pos.x) > lim || Mathf.Abs(car.pos.z) > lim || car.pos.y < -30) ResetToRoad();
            }
            PoseCar(running ? dt : 0);
            art.ApplySeason(seasonT);
            var (_, _, _, si) = CarWorld.SeasonBlend(seasonT);
            if (si != seasonIdx)
            {
                if (seasonIdx >= 0) { ShowToast(T.SeasonNames[si], "The season turns", "season"); sound.Play("chime-up", 0.5f); }
                seasonIdx = si; UpdateLightsAuto();
            }
            seasonSaveT -= dt;
            if (seasonSaveT <= 0) { seasonSaveT = 2; SaveSeason(); }
            DriveCamera(dt);
            art.Tick(dt, car.pos, cam);
            sound.Tick(car, mode == Mode.Drive && !photo);
            miniT -= dt;
            if (miniT <= 0) { miniT = 1f / 15f; DrawMini(); }
        }

        // ---------------------------------------------------------------------------------------------
        // Menus
        /// <summary>Moves the selection and fires the pick. Returns true if the menu closed or acted.</summary>
        bool Menu(string[] items, System.Action<int> pick)
        {
            if (input.down) menuSel = (menuSel + 1) % items.Length;
            if (input.up) menuSel = (menuSel + items.Length - 1) % items.Length;
            if (input.ok) { pick(menuSel); return true; }
            if (input.back || input.pause)
            {
                if (help) { help = false; return true; }
                mode = mode == Mode.GarageMenu ? Mode.Garage : Mode.Drive;
                return true;
            }
            return false;
        }

        void GarageMenuPick(int i)
        {
            switch (i)
            {
                case 0: mode = Mode.Garage; break;
                case 1: help = !help; break;
                case 2: Quiet(); Wander.RaiseLeaving(); CarTrip.Home(); break;
                case 3: Quiet(); Wander.RaiseLeaving(); Wander.ReturnToMenu(); break;
            }
        }

        void DriveMenuPick(int i)
        {
            switch (i)
            {
                case 0: mode = Mode.Drive; break;
                case 1: TurnSeason(); mode = Mode.Drive; break;
                case 2: mode = Mode.Drive; Flash(EnterGarage); break;
                case 3: mode = Mode.Drive; ResetToRoad(); break;
                case 4: mode = Mode.Drive; photo = true; break;
                case 5: help = !help; break;
                case 6: Quiet(); Wander.RaiseLeaving(); CarTrip.Home(); break;
                case 7: Quiet(); Wander.RaiseLeaving(); Wander.ReturnToMenu(); break;
            }
        }

        // ---------------------------------------------------------------------------------------------
        // Camera (main.js driveCamera; yaw sign flipped for the mirror so L / stick right looks right)
        void DriveCamera(float dt)
        {
            var c = CAMS[camMode];
            Vector3 p = model.root.position;
            float heading = car.Heading, sp = car.speed;
            float target = heading;
            if (sp > 6)
            {
                float vh = Mathf.Atan2(car.vel.x, car.vel.z);
                float d = Mathf.Atan2(Mathf.Sin(vh - heading), Mathf.Cos(vh - heading));
                if (Mathf.Abs(d) < 1.6f) target = heading + d * 0.35f;
            }
            if (!camInit) camYaw = target;
            float dy = Mathf.Atan2(Mathf.Sin(target - camYaw), Mathf.Cos(target - camYaw));
            camYaw += dy * Mathf.Min(1, dt * (car.air > 0.2f ? 1.5f : 5));
            float lx = input.lookX, ly = input.lookY;
            if (lx != 0 || ly != 0) { lookYaw += lx * dt * 2.4f; lookPitch = Mathf.Clamp(lookPitch + ly * dt * 1.6f, -0.35f, 1.1f); }
            else if (!photo) { lookYaw *= 1 - Mathf.Min(1, dt * 3); lookPitch *= 1 - Mathf.Min(1, dt * 3); }
            float back = input.lookBack ? Mathf.PI : 0;
            float yaw = camYaw + lookYaw + back;
            cam.fieldOfView += (c.fov + Mathf.Min(14, sp * 0.16f) - cam.fieldOfView) * Mathf.Min(1, dt * 3);
            if (c.hood || c.bumper)
            {
                var off = c.hood ? new Vector3(0, 1.32f, 0.2f) : new Vector3(0, 0.62f, model.look.length / 2 + 0.1f);
                cam.transform.position = p + car.q * off;
                var f = car.q * new Vector3(Mathf.Sin(lookYaw + back), -0.04f - lookPitch * 0.3f, Mathf.Cos(lookYaw + back));
                var up = Vector3.Lerp(car.q * Vector3.up, Vector3.up, 0.6f);
                cam.transform.rotation = Quaternion.LookRotation(f, up);
                camInit = true;
                return;
            }
            float dist = c.dist * (photo ? 1.3f : 1) + Mathf.Min(2.5f, sp * 0.03f);
            float pitch = 0.18f + lookPitch;
            var tgt = new Vector3(p.x - Mathf.Sin(yaw) * dist * Mathf.Cos(pitch), p.y + c.height + Mathf.Sin(pitch) * dist * 0.6f, p.z - Mathf.Cos(yaw) * dist * Mathf.Cos(pitch));
            float gy = (float)world.At(tgt.x, tgt.z).y + 0.7f;
            if (tgt.y < gy) tgt.y = gy;
            if (!camInit) { camPos = tgt; camInit = true; }
            camPos = Vector3.Lerp(camPos, tgt, Mathf.Min(1, dt * 10));
            var pos = camPos;
            bool gravel = false;
            foreach (var w in car.wheels) if (w.contact && w.surface == Surface.Gravel) gravel = true;
            float shake = Mathf.Max(0, sp - 45) * 0.0009f + (gravel ? sp * 0.0004f : 0);
            if (shake > 0 && !photo && mode == Mode.Drive) pos += cam.transform.rotation * new Vector3((Random.value - 0.5f) * shake, (Random.value - 0.5f) * shake, 0);
            cam.transform.position = pos;
            var look = new Vector3(p.x, p.y + c.look + Mathf.Max(0, -lookPitch) * 10, p.z);
            cam.transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
        }

        // ---------------------------------------------------------------------------------------------
        // Activities (main.js activities)
        static float Mph(float v) => v * 2.23694f;

        void AddSkill(string kind, float pts)
        {
            chain += pts; chainIdle = 0;
            if (!chainKind.Contains(kind)) chainKind = chainKind.Length > 0 ? chainKind + " + " + kind : kind;
        }
        void BankChain()
        {
            if (chain > 150)
            {
                total += Mathf.RoundToInt(chain);
                ShowToast("+" + Fmt(chain) + " skill", chainKind, "skill");
                sound.Play("chime-up", 0.6f);
            }
            chain = 0; chainKind = "";
        }
        void BreakChain()
        {
            if (chain > 150) ShowToast("Chain broken", Fmt(chain) + " lost", "bad");
            chain = 0; chainKind = "";
        }

        void Activities(float dt)
        {
            var p = car.pos; float sp = car.speed;
            if (car.grounded >= 2 && Mathf.Abs(car.drift) > 0.3f && sp > 9) AddSkill("Drift", dt * sp * Mathf.Abs(car.drift) * 14);
            else if (car.air > 0.45f) AddSkill("Air", dt * 260);
            else chainIdle += dt;
            if (chainIdle > 1.6f && chain > 0) BankChain();
            if (car.hits != prevHits)
            {
                if (car.lastHit > 5) { BreakChain(); Rumble(Mathf.Min(1, car.lastHit / 15), 0.18f); sound.Thump(car.lastHit / 10); }
                prevHits = car.hits;
            }
            if (car.landed > 0) { if (car.landed > 0.5f) { Rumble(0.5f, 0.14f); sound.Thump(0.6f); } car.landed = 0; }

            foreach (var a in world.Activities)
            {
                float d = Mathf.Sqrt((p.x - a.x) * (p.x - a.x) + (p.z - a.z) * (p.z - a.z));
                if (a.kind == ActKind.Trap)
                {
                    trapCool.TryGetValue(a.name, out float cool);
                    if (d < 11 && Time.time > cool)
                    {
                        trapCool[a.name] = Time.time + 6;
                        int v = Mathf.RoundToInt(Mph(sp));
                        int best = Best("trap:" + a.name);
                        if (v > best) { bests["trap:" + a.name] = v; SaveBests(); }
                        ShowToast("Speed trap · " + v + " mph", a.name + " · best " + Mathf.Max(v, best) + " mph" + (v > best && best > 0 ? " · new best" : ""), "trap");
                        sound.Play(v > best ? "chime-up" : "chime-down", 0.6f);
                        if (v >= 80) Embers.Find("car");
                    }
                }
                else if (a.kind == ActKind.Danger)
                {
                    if (!jumping && car.air > 0.05f && car.air < 0.2f && d < 70) { jumping = true; jumpA = a; jumpX = p.x; jumpZ = p.z; }
                }
                else if (a.kind == ActKind.Drift)
                {
                    var q = world.RoadAt(p.x, p.z, 12);
                    bool inside = q.road == a.r && q.i >= a.i0 && q.i <= a.i1;
                    if (inside && driftA == null) { driftA = a; driftPts = 0; driftOut = 0; ShowToast("Drift zone", a.name, "trap"); }
                    if (driftA == a)
                    {
                        if (Mathf.Abs(car.drift) > 0.25f && sp > 8 && car.grounded >= 2) driftPts += dt * sp * Mathf.Abs(car.drift) * 20;
                        driftOut = q.road != null ? 0 : driftOut + dt;   // two seconds off the road ends it too
                        if (!inside && (q.road != null || driftOut > 2))
                        {
                            int pts = Mathf.RoundToInt(driftPts);
                            int best = Best("drift:" + a.name);
                            if (pts > best) { bests["drift:" + a.name] = pts; SaveBests(); }
                            ShowToast("Drift zone · " + Fmt(pts) + " pts", a.name + " · best " + Fmt(Mathf.Max(pts, best)), "trap");
                            driftA = null;
                        }
                    }
                }
            }
            if (jumping && car.grounded >= 3 && car.air == 0)
            {
                jumping = false;
                int m = Mathf.RoundToInt(Mathf.Sqrt((p.x - jumpX) * (p.x - jumpX) + (p.z - jumpZ) * (p.z - jumpZ)));
                if (m > 12)
                {
                    int best = Best("danger:" + jumpA.name);
                    if (m > best) { bests["danger:" + jumpA.name] = m; SaveBests(); }
                    ShowToast("Danger sign · " + m + " m", jumpA.name + " · best " + Mathf.Max(m, best) + " m", "trap");
                    sound.Play(m > best ? "chime-up" : "chime-down", 0.6f);
                }
            }

            placeT -= dt;
            if (placeT <= 0)
            {
                placeT = 1;
                foreach (var pl in T.Places)
                {
                    float dd = Mathf.Sqrt((p.x - pl.x) * (p.x - pl.x) + (p.z - pl.z) * (p.z - pl.z));
                    if (dd < 220 && lastPlace != pl.name) { lastPlace = pl.name; ShowToast(pl.name, "", "place"); break; }
                }
            }
            safeT -= dt;
            if (safeT <= 0 && car.grounded == 4)
            {
                safeT = 1;
                var q = world.RoadAt(p.x, p.z, 8);
                if (q.road != null && q.d < q.road.half) { safeX = p.x; safeZ = p.z; safeH = car.Heading; }
            }
            float dp = Mathf.Sqrt((p.x - (float)world.PortalX) * (p.x - (float)world.PortalX) + (p.z - (float)world.PortalZ) * (p.z - (float)world.PortalZ));
            if (dp > 40) leftPortal = true;
            if (leftPortal && dp < 4.5f) { leftPortal = false; Flash(EnterGarage); }
        }

        static string Fmt(float v) => Mathf.RoundToInt(v).ToString("N0");

        void ShowToast(string title, string sub, string kind = "")
        {
            toasts.Add(new Toast { title = title, sub = sub, kind = kind, t = 0 });
            while (toasts.Count > 3) toasts.RemoveAt(0);
        }
        void TickToasts(float dt)
        {
            for (int i = toasts.Count - 1; i >= 0; i--) { toasts[i].t += dt; if (toasts[i].t > 3.9f) toasts.RemoveAt(i); }
        }

        void TickFlash(float dt)
        {
            if (flashT < 0) return;
            flashT += dt;
            if (!flashFired && flashT > 0.38f) { flashFired = true; flashMid?.Invoke(); }
            if (flashT > 0.38f + 0.35f) flashT = -1;
        }

        void Rumble(float amount, float seconds)
        {
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad == null) return;
            if (amount <= 0) { pad.SetMotorSpeeds(0, 0); rumbleT = 0; return; }
            pad.SetMotorSpeeds(amount * 0.6f, amount);
            rumbleT = seconds;
#endif
        }
        void TickRumble(float dt)
        {
            if (rumbleT <= 0) return;
            rumbleT -= dt;
            if (rumbleT <= 0) Rumble(0, 0);
        }

        // ---------------------------------------------------------------------------------------------
        // Maps (world.js drawMap: relief, sea and loch, roads). u = mirrored x, v = z (down the screen).
        float MapU(float x) => (float)((CarWorld.HALF - x) / CarWorld.SIZE * MS);
        float MapV(float z) => (float)((z + CarWorld.HALF) / CarWorld.SIZE * MS);

        void DrawMap()
        {
            mapPx = new Color32[MS * MS];
            for (int v = 0; v < MS; v++)
                for (int u = 0; u < MS; u++)
                {
                    double wx = CarWorld.HALF - (u + 0.5) / MS * CarWorld.SIZE, wz = -CarWorld.HALF + (v + 0.5) / MS * CarWorld.SIZE;
                    double h = world.GroundRaw(wx, wz);
                    double hx = world.GroundRaw(wx + 8, wz) - h;
                    float r, g, b;
                    if (h < CarWorld.SEA + 0.5 || (world.InLoch(wx, wz) && h < CarWorld.LochLevel)) { r = 46; g = 82; b = 108; }
                    else
                    {
                        float t = Mathf.Clamp01((float)h / 380f);
                        r = 70 + t * 110; g = 96 + t * 80; b = 60 + t * 110;
                        float sh = Mathf.Clamp(1 - (float)hx * 0.08f, 0.6f, 1.3f); r *= sh; g *= sh; b *= sh;
                    }
                    mapPx[v * MS + u] = new Color32((byte)Mathf.Clamp(r, 0, 255), (byte)Mathf.Clamp(g, 0, 255), (byte)Mathf.Clamp(b, 0, 255), 255);
                }
            foreach (var rd in world.roads)
            {
                bool tar = rd.surface == Surface.Tarmac;
                var col = tar ? new Color32(243, 239, 226, 255) : new Color32(217, 178, 122, 255);
                float rad = tar ? 1.1f : 0.8f;
                for (int i = 0; i < rd.n; i++) Stamp(mapPx, MS, MapU(rd.xs[i]), MapV(rd.zs[i]), rad, col);
            }
            mapTex = new Texture2D(MS, MS, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Braes map" };
            mapTex.SetPixels32(FlipRows(mapPx, MS));
            mapTex.Apply(false);
            miniPx = new Color32[MINI * MINI];
            miniTex = new Texture2D(MINI, MINI, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Braes minimap" };
        }

        static void Stamp(Color32[] px, int S, float u, float v, float r, Color32 c)
        {
            int r0 = Mathf.CeilToInt(r);
            for (int dv = -r0; dv <= r0; dv++)
                for (int du = -r0; du <= r0; du++)
                {
                    if (du * du + dv * dv > r * r + 0.25f) continue;
                    int x = Mathf.FloorToInt(u) + du, y = Mathf.FloorToInt(v) + dv;
                    if (x < 0 || y < 0 || x >= S || y >= S) continue;
                    px[y * S + x] = c;
                }
        }

        static Color32[] FlipRows(Color32[] src, int S)
        {
            var o = new Color32[src.Length];
            for (int y = 0; y < S; y++) System.Array.Copy(src, y * S, o, (S - 1 - y) * S, S);
            return o;
        }

        /// <summary>Screen angle (radians, y down) of the car's heading on the map.</summary>
        float MapAngle() { var f = car.Forward; return Mathf.Atan2(f.z, -f.x); }

        static Color32 ActColour(ActKind k) => k == ActKind.Trap ? new Color32(255, 210, 58, 255) : k == ActKind.Danger ? new Color32(255, 122, 42, 255) : new Color32(199, 125, 255, 255);

        void DrawMini()
        {
            if (miniTex == null || car == null) return;
            const float zoom = 2.2f;
            float pu = MapU(car.pos.x), pv = MapV(car.pos.z);
            float th = -Mathf.PI / 2 - MapAngle();          // rotate so the heading points up
            float cs = Mathf.Cos(-th), sn = Mathf.Sin(-th);
            float c = MINI / 2f, R2 = (c - 1) * (c - 1);
            for (int j = 0; j < MINI; j++)
                for (int i = 0; i < MINI; i++)
                {
                    float dx = i + 0.5f - c, dy = j + 0.5f - c;
                    int k = j * MINI + i;
                    if (dx * dx + dy * dy > R2) { miniPx[k] = new Color32(0, 0, 0, 0); continue; }
                    float du = (cs * dx - sn * dy) / zoom, dv = (sn * dx + cs * dy) / zoom;
                    int u = Mathf.Clamp((int)(pu + du), 0, MS - 1), v = Mathf.Clamp((int)(pv + dv), 0, MS - 1);
                    miniPx[k] = mapPx[v * MS + u];
                }
            float cs2 = Mathf.Cos(th), sn2 = Mathf.Sin(th);
            void Dot(float wx, float wz, float r, Color32 col)
            {
                float du = (MapU(wx) - pu) * zoom, dv = (MapV(wz) - pv) * zoom;
                float sx = cs2 * du - sn2 * dv + c, sy = sn2 * du + cs2 * dv + c;
                if ((sx - c) * (sx - c) + (sy - c) * (sy - c) > R2) return;
                Stamp(miniPx, MINI, sx, sy, r, col);
            }
            foreach (var a in world.Activities) Dot(a.x, a.z, 3.2f, ActColour(a.kind));
            Dot((float)world.PortalX, (float)world.PortalZ, 4.5f, new Color32(124, 243, 255, 255));
            miniTex.SetPixels32(FlipRows(miniPx, MINI));
            miniTex.Apply(false);
        }

        // ---------------------------------------------------------------------------------------------
        // HUD (IMGUI, like the other worlds; ChatGPT can restyle later)
        GUIStyle big, mid, small, tiny, titleSt, huge, leftSt, rightSt;
        void Styles()
        {
            if (big != null) return;
            titleSt = new GUIStyle(GUI.skin.label) { fontSize = 54, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter };
            huge = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerRight };
            big = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            mid = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            small = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            tiny = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
            leftSt = new GUIStyle(mid) { alignment = TextAnchor.MiddleLeft };
            rightSt = new GUIStyle(mid) { alignment = TextAnchor.MiddleRight };
        }

        static void Shadowed(Rect r, string s, GUIStyle st, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, c.a * 0.6f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
            GUI.color = c; GUI.Label(r, s, st);
            GUI.color = old;
        }
        void Panel(Rect r, float a = 0.55f, Color? tint = null)
        {
            var c = tint ?? new Color(0.03f, 0.04f, 0.06f);
            GUI.color = new Color(c.r, c.g, c.b, a); GUI.DrawTexture(r, white); GUI.color = Color.white;
        }
        void Bar(Rect r, float frac, Color c)
        {
            Panel(r, 0.6f);
            GUI.color = c; GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(frac), r.height), white); GUI.color = Color.white;
        }

        static readonly Color Ink = new Color(0.95f, 0.95f, 0.92f), Gold = new Color(1f, 0.82f, 0.23f), Cyan = new Color(0.49f, 0.95f, 1f), Red = new Color(1f, 0.42f, 0.36f), Violet = new Color(0.78f, 0.49f, 1f);

        void OnGUI()
        {
            Styles();
            float W = Screen.width, H = Screen.height;
            if (mode == Mode.Loading)
            {
                Panel(new Rect(0, 0, W, H), 0.92f);
                Shadowed(new Rect(0, H * 0.3f, W, 80), T.Activity, titleSt, Ink);
                Shadowed(new Rect(0, H * 0.3f + 74, W, 30), T.Tagline, mid, new Color(0.8f, 0.85f, 0.9f));
                Shadowed(new Rect(0, H * 0.3f + 110, W, 30), loadStatus, mid, Cyan);
                Bar(new Rect(W * 0.35f, H * 0.3f + 150, W * 0.3f, 6), loadFrac, Cyan);
                return;
            }

            if (mode == Mode.Garage || mode == Mode.GarageMenu) GarageUI(W, H);
            else if (mode == Mode.Drive || mode == Mode.Pause) { if (!photo) DriveHud(W, H); else Shadowed(new Rect(16, H - 30, W, 24), "Photo mode · I J K L / right stick: look · P or Start: back", tiny, new Color(1, 1, 1, 0.7f)); }

            // toasts, top right
            if (!photo)
            {
                float y = 18;
                foreach (var t in toasts)
                {
                    float a = t.t < 0.25f ? t.t / 0.25f : t.t > 3.2f ? 1 - (t.t - 3.2f) / 0.7f : 1;
                    var col = t.kind == "bad" ? Red : t.kind == "skill" ? Gold : t.kind == "trap" ? Cyan : t.kind == "season" ? Violet : Ink;
                    var r = new Rect(W - 380, y, 360, string.IsNullOrEmpty(t.sub) ? 38 : 58);
                    Panel(r, 0.55f * a);
                    GUI.color = new Color(col.r, col.g, col.b, a); GUI.DrawTexture(new Rect(r.x, r.y, 4, r.height), white); GUI.color = Color.white;
                    Shadowed(new Rect(r.x + 14, r.y + 4, r.width - 20, 30), t.title, leftSt, new Color(col.r, col.g, col.b, a));
                    if (!string.IsNullOrEmpty(t.sub)) Shadowed(new Rect(r.x + 14, r.y + 30, r.width - 20, 22), t.sub, new GUIStyle(small) { alignment = TextAnchor.MiddleLeft }, new Color(Ink.r, Ink.g, Ink.b, a * 0.85f));
                    y += r.height + 8;
                }
            }

            if (mode == Mode.Pause) MenuUI(W, H, DriveMenu, "Paused");
            if (mode == Mode.GarageMenu) MenuUI(W, H, GarageMenuItems, "The garage");
            if (help) HelpCard(W, H);

            if (flashT >= 0)
            {
                float a = flashT < 0.38f ? flashT / 0.38f : 1 - (flashT - 0.38f) / 0.35f;
                GUI.color = new Color(0.85f, 0.97f, 1f, Mathf.Clamp01(a)); GUI.DrawTexture(new Rect(0, 0, W, H), white); GUI.color = Color.white;
            }
        }

        static readonly string[] StatNames = { "Speed", "Accel", "Grip", "Gravel", "Drift" };
        static float Stat(int i, CarSpec c)
        {
            switch (i)
            {
                case 0: return c.top / 345f;
                case 1: return Mathf.Min(1, c.power / c.mass * 75);
                case 2: return Mathf.Min(1, c.grip * 0.62f + c.downforce * 0.25f);
                case 3: return Mathf.Min(1, c.dirtGrip * 0.95f + c.susp * 0.1f - 0.15f);
                default: return Mathf.Min(1, c.slide * 0.75f + c.drive * 0.25f);
            }
        }

        void GarageUI(float W, float H)
        {
            var c = garage.CurrentCar;
            var bays = CarCatalog.Bays;
            // bay tabs
            float tw = 150, tx = W / 2 - tw * bays.Length / 2;
            for (int i = 0; i < bays.Length; i++)
            {
                var r = new Rect(tx + i * tw + 4, 18, tw - 8, 34);
                bool on = i == garage.Current;
                Panel(r, on ? 0.8f : 0.45f, on ? new Color(0.9f, 0.75f, 0.2f) : (Color?)null);
                Shadowed(r, T.Classes[bays[i]].name, mid, on ? Color.black : Ink);
            }
            // the car card, bottom left
            var cr = new Rect(24, H - 300, 380, 276);
            Panel(cr, 0.6f);
            var inBay = CarCatalog.InBay(c.bay);
            int idx = inBay.FindIndex(s => s.id == c.id);
            Shadowed(new Rect(cr.x + 18, cr.y + 10, cr.width - 30, 40), c.name, new GUIStyle(big) { alignment = TextAnchor.MiddleLeft }, Ink);
            Shadowed(new Rect(cr.x + 18, cr.y + 48, cr.width - 30, 22), c.year + " · " + T.Classes[c.bay].name + " · " + (idx + 1) + " of " + inBay.Count, small, Gold);
            Shadowed(new Rect(cr.x + 18, cr.y + 72, cr.width - 30, 40), T.Classes[c.bay].blurb, tiny, new Color(0.85f, 0.85f, 0.85f));
            for (int i = 0; i < StatNames.Length; i++)
            {
                float y = cr.y + 118 + i * 26;
                Shadowed(new Rect(cr.x + 18, y, 70, 20), StatNames[i], small, Ink);
                Bar(new Rect(cr.x + 92, y + 7, cr.width - 120, 8), Mathf.Max(0.08f, Stat(i, c)), Gold);
            }
            Shadowed(new Rect(cr.x + 18, cr.y + 250, cr.width - 30, 20), "Pick a bay, pick a car, then drive out through the portal.", tiny, new Color(0.75f, 0.8f, 0.85f));
            string hint = input.usingPad
                ? "◀ ▶ bay   ·   ▲ ▼ swap car   ·   A drive out   ·   right stick look   ·   Start menu"
                : "A D bay   ·   W S swap car   ·   Enter drive out   ·   I J K L look   ·   Esc menu";
            Shadowed(new Rect(0, H - 54, W, 24), hint, mid, Ink);
            Shadowed(new Rect(0, H - 28, W, 22), WanderReturn.Hint + "   ·   / or F1: controls", new GUIStyle(tiny) { alignment = TextAnchor.MiddleCenter }, new Color(0.7f, 0.75f, 0.8f));
        }

        void DriveHud(float W, float H)
        {
            // speed, gear, rpm: bottom right
            int v = Mathf.RoundToInt(Mph(car.speed));
            var sr = new Rect(W - 260, H - 150, 236, 126);
            Panel(sr, 0.45f);
            Shadowed(new Rect(sr.x, sr.y + 4, sr.width - 70, 80), v.ToString(), huge, Ink);
            Shadowed(new Rect(sr.xMax - 66, sr.y + 24, 50, 30), "mph", leftSt, new Color(0.8f, 0.8f, 0.8f));
            string gear = car.reverse ? "R" : car.speed < 0.5f && car.thr < 0.05f ? "N" : car.gear.ToString();
            Shadowed(new Rect(sr.xMax - 66, sr.y + 52, 50, 34), gear, new GUIStyle(big) { alignment = TextAnchor.MiddleLeft }, Gold);
            Bar(new Rect(sr.x + 16, sr.yMax - 26, sr.width - 32, 10), car.rpm / 8000f, car.rpm > 7000 ? Red : Cyan);

            // season: top left
            var (_, _, _, si) = CarWorld.SeasonBlend(seasonT);
            float frac = (float)(seasonT - System.Math.Floor(seasonT));
            Panel(new Rect(18, 18, 250, 62), 0.45f);
            Shadowed(new Rect(32, 22, 220, 28), T.SeasonNames[si], new GUIStyle(big) { fontSize = 22, alignment = TextAnchor.MiddleLeft }, Ink);
            Bar(new Rect(32, 54, 160, 8), frac, Violet);
            Shadowed(new Rect(198, 46, 70, 24), T.SeasonNames[((int)System.Math.Floor(seasonT) + 1) % 4], tiny, new Color(0.8f, 0.8f, 0.85f));
            Shadowed(new Rect(32, 86, 260, 22), "Skill " + total.ToString("N0"), small, Gold);

            // skill chain: top centre
            if (chain > 60)
            {
                Shadowed(new Rect(0, 26, W, 40), Fmt(chain), new GUIStyle(big) { fontSize = 34 }, Gold);
                Shadowed(new Rect(0, 64, W, 22), chainKind, mid, Ink);
            }

            // minimap: bottom left
            if (miniTex != null)
            {
                var mr = new Rect(22, H - MINI - 22, MINI, MINI);
                GUI.DrawTexture(mr, miniTex);
                Shadowed(new Rect(mr.center.x - 12, mr.center.y - 14, 24, 24), "▲", new GUIStyle(mid) { fontSize = 18 }, Color.white);
            }
            Shadowed(new Rect(22 + MINI + 16, H - 30, W, 22), WanderReturn.Hint + "   ·   / or F1: controls", tiny, new Color(0.75f, 0.78f, 0.82f, 0.85f));

            if (bigMap && mapTex != null) BigMap(W, H);
        }

        void BigMap(float W, float H)
        {
            float S = Mathf.Min(W, H) * 0.86f;
            var r = new Rect(W / 2 - S / 2, H / 2 - S / 2, S, S);
            Panel(new Rect(r.x - 6, r.y - 6, r.width + 12, r.height + 12), 0.7f);
            GUI.DrawTexture(r, mapTex);
            float k = S / MS;
            void Dot(float wx, float wz, float rad, Color col)
            {
                float x = r.x + MapU(wx) * k, y = r.y + MapV(wz) * k;
                GUI.color = col; GUI.DrawTexture(new Rect(x - rad, y - rad, rad * 2, rad * 2), white); GUI.color = Color.white;
            }
            foreach (var a in world.Activities) Dot(a.x, a.z, 5, ActColour(a.kind));
            Dot((float)world.PortalX, (float)world.PortalZ, 7, Cyan);
            var lab = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            foreach (var pl in T.Places) Shadowed(new Rect(r.x + MapU(pl.x) * k - 110, r.y + MapV(pl.z) * k - 22, 220, 20), pl.name, lab, Ink);
            // the car, pointing where it's going
            var cp = new Vector2(r.x + MapU(car.pos.x) * k, r.y + MapV(car.pos.z) * k);
            var old = GUI.matrix;
            GUIUtility.RotateAroundPivot((MapAngle() + Mathf.PI / 2) * Mathf.Rad2Deg, cp);
            Shadowed(new Rect(cp.x - 14, cp.y - 16, 28, 28), "▲", new GUIStyle(big) { fontSize = 24 }, Color.white);
            GUI.matrix = old;
            Shadowed(new Rect(r.x, r.yMax + 6, r.width, 22), "Tab / View: close the map", tiny.WithCentre(), Ink);
        }

        void MenuUI(float W, float H, string[] items, string heading)
        {
            Panel(new Rect(0, 0, W, H), 0.5f);
            float bw = 420, bh = 42, y0 = H / 2 - items.Length * (bh + 8) / 2;
            Shadowed(new Rect(0, y0 - 70, W, 50), heading, new GUIStyle(big) { fontSize = 34 }, Ink);
            for (int i = 0; i < items.Length; i++)
            {
                var r = new Rect(W / 2 - bw / 2, y0 + i * (bh + 8), bw, bh);
                bool on = i == menuSel;
                Panel(r, on ? 0.85f : 0.5f, on ? Gold : (Color?)null);
                Shadowed(r, items[i], mid, on ? Color.black : Ink);
            }
            Shadowed(new Rect(0, y0 + items.Length * (bh + 8) + 10, W, 24), input.usingPad ? "▲ ▼ choose · A select · B back" : "W S or arrows choose · Enter select · Esc back", tiny.WithCentre(), new Color(0.8f, 0.8f, 0.8f));
        }

        void HelpCard(float W, float H)
        {
            var r = new Rect(W / 2 - 330, H / 2 - 210, 660, 420);
            Panel(r, 0.88f);
            Shadowed(new Rect(r.x, r.y + 12, r.width, 34), "Controls", big, Ink);
            string pad = "Controller\nRT throttle · LT brake and reverse\nLeft stick steer · A handbrake\nRight stick look · hold B look back\nY camera · X back on the road\nLB turn the season · RB horn\nD-pad up headlights · View map\nStart pause · hold Start: back to Wander";
            string keys = "Keyboard\nW / Up throttle · S / Down brake, reverse\nA D / Left Right steer · Space handbrake\nI J K L look · hold B look back\nC camera · R back on the road\nV turn the season · H horn · F headlights\nTab map · P photo mode · Esc or G pause\nM: back to Wander · / or F1 this card";
            Shadowed(new Rect(r.x + 24, r.y + 60, r.width / 2 - 30, 320), pad, small, Ink);
            Shadowed(new Rect(r.x + r.width / 2 + 6, r.y + 60, r.width / 2 - 30, 320), keys, small, Ink);
            Shadowed(new Rect(r.x, r.yMax - 32, r.width, 22), "Drive and the year turns: a season every 2.4 km. Speed traps, danger signs and drift zones keep your best.", tiny.WithCentre(), Gold);
        }
    }

    static class CarGuiExt
    {
        public static GUIStyle WithCentre(this GUIStyle s) => new GUIStyle(s) { alignment = TextAnchor.MiddleCenter };
    }
}

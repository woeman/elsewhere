using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Elsewhere.Veil
{
    /// <summary>
    /// A burn through the Veil: the game loop, ported from preview/space-ascent/main.js. The Rebethan lifts
    /// off the pad by the quarters, flies low over the sea and the cloud deck, or climbs through the ozone
    /// layer and the Veil into open space. The cockpit radio plays five stations (VeilRadio).
    ///
    /// Mirroring: Unity is left-handed, so the web's numbers draw the world mirrored. Positions, rotations
    /// and the flight model keep the web's numbers; only input-to-rotation signs flip (steer, roll and
    /// camera yaw), so A / stick left still turns left and L / stick right still looks right. W / stick up
    /// raises the nose (V swaps to flight-style), I / stick up looks up. Nothing is inverted. M and holding
    /// Start stay Wander's back key; a quick tap of Start (or Esc) opens our menu.
    /// </summary>
    public class VeilGame : MonoBehaviour
    {
        // ---- scene pieces
        Camera cam;
        Light sun;
        VeilWorld world;
        VeilShip ship;
        VeilRadio radio;
        VeilSfx sfx;
        Bloom bloom; ChromaticAberration aber; ColorAdjustments exposure;

        // ---- the ship's state
        enum State { Parked, Lifting, Flying }
        State state = State.Parked;
        Vector3 pos, vel; Quaternion q = Quaternion.identity;
        float speed, liftT, avP, avY, avR, heat, shim, rattle, boost, thrust;
        readonly HashSet<float> shown = new HashSet<float>();

        // ---- sun
        int timeIdx;
        float sunEl, sunAz;
        Vector3 sunDir = Vector3.up;

        // ---- camera
        int camMode;   // 0 chase, 1 cockpit
        float camYaw, camPitch, camIdle, lookBack, t, ozFlash, lastAlt, tuneHold, orbitT, climbW;
        Quaternion camQ = Quaternion.identity;
        bool invert, hudOff, help, started, menuOpen;
        int menuSel;
        float white, day, space;
        Color whiteCol, puffSun;

        // ---- spray off the sea
        const int SPRAY = 600;
        readonly Vector3[] sprayPos = new Vector3[SPRAY], sprayVel = new Vector3[SPRAY];
        readonly float[] sprayLife = new float[SPRAY];
        Vector3[] sprayVerts; Vector4[] sprayData;
        Mesh sprayMesh; Material sprayMat;
        int sprayIdx;

        // ---- captions
        string cap = ""; float capT;

        // ---- input (controller first, keyboard second, no mouse)
        float pitchIn, steer, rollIn, thrustIn, brakeIn, boostIn, camX, camY; bool lb;
        float startHeld = -1;

        static float Smooth(float x, float a, float b) { float u = Mathf.Clamp01((x - a) / (b - a)); return u * u * (3 - 2 * u); }

        // =============================================================================================
        void Start()
        {
            Time.timeScale = 1;
            var camGo = new GameObject("Camera"); camGo.transform.SetParent(transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 1e8f; cam.fieldOfView = 62;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
            Glow.Setup(cam);
            AddVolume();
            RenderSettings.fog = false; RenderSettings.skybox = null;

            var sunGo = new GameObject("Sun"); sunGo.transform.SetParent(transform, false);
            sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft;
            sun.shadowBias = 0.05f; sun.shadowNormalBias = 0.4f;
            RenderSettings.sun = sun;

            Shader.SetGlobalFloat("_VSunI", 20);
            world = VeilWorld.Build(transform);
            ship = new VeilShip(transform);
            radio = VeilRadio.Make(transform);
            sfx = VeilSfx.Make(transform);
            BuildSpray();
            Wander.Leaving += Quiet;

            sunEl = VeilArt.Times[0].elev; sunAz = VeilArt.Times[0].azim;
            ToPad();
            var living = Living.LivingWorlds.Make(transform, "space", () => pos);
            living.Place.Centre = () => VeilWorld.C; living.Place.Radius = () => VeilWorld.R;
            living.Ground = (p, x, z) =>
            {
                Vector3 w = VeilWorld.C + p.Under(x, z) * VeilWorld.R;
                return VeilWorld.PlanOf(w, out float gx, out float gz) ? Mathf.Max(0f, VeilWorld.GroundHeight(gx, gz)) : 0f;
            };
            living.Awake_ = () => !menuOpen;
            living.Lives = (id, at) => { float alt = VeilWorld.AltitudeOf(at); return id == "shore-gull" ? alt < 500f : alt > VeilArt.VeilAlt + 1200f && speed < 1500f; };
            Vector3 stand = VeilWorld.ToWorld(VeilWorld.PadX + 9f, VeilWorld.PadH + 1f, VeilWorld.PadZ + 6f);
            living.Stand("pim-ashdown", transform, stand, VeilWorld.UpAt(stand), world.padTop, 26f);
        }

        void OnDestroy() { Wander.Leaving -= Quiet; Rumble(0, 0); }

        void Quiet() { if (radio) radio.Quiet(); if (sfx) sfx.Quiet(); Rumble(0, 0); }

        void AddVolume()
        {
            var go = new GameObject("Veil post"); go.transform.SetParent(transform, false);
            var vol = go.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 11;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.3f); bloom.intensity.Override(0.6f); bloom.scatter.Override(0.6f);
            aber = profile.Add<ChromaticAberration>(true); aber.intensity.Override(0.04f);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.25f); vig.smoothness.Override(0.5f);
            var grain = profile.Add<FilmGrain>(true); grain.intensity.Override(0.12f);
            exposure = profile.Add<ColorAdjustments>(true); exposure.postExposure.Override(0);
            vol.sharedProfile = profile;
        }

        // ---- the pad
        Quaternion PadQuat()
        {
            var up = VeilWorld.UpAt(world.padTop);
            var fwd = Vector3.ProjectOnPlane(new Vector3(0.25f, 0, 1), up).normalized;
            return Quaternion.LookRotation(fwd, up);
        }

        void ToPad()
        {
            state = State.Parked; pos = world.padTop; q = PadQuat(); vel = Vector3.zero; speed = 0; liftT = 0;
            avP = avY = avR = 0;   // or he sits on the pad still spinning
            shown.Clear();
        }

        void Caption(string s) { cap = s; capT = 4.5f; }

        // =============================================================================================
        // Input
        void ReadInput()
        {
            pitchIn = steer = rollIn = thrustIn = brakeIn = boostIn = camX = camY = 0; lb = false;
            bool pressed = false;
            bool tCam = false, tPad = false, tTime = false, tRadio = false, tSeekUp = false, tSeekDown = false, tHud = false, tMenu = false,
                 tVolUp = false, tVolDown = false, tHelp = false, tInvert = false, tUp = false, tDown = false, tOk = false, tBack = false;
            int tuneDir = 0;
#if ENABLE_INPUT_SYSTEM
            var g = Gamepad.current;
            if (g != null)
            {
                float Dz(float v) => Mathf.Abs(v) < 0.14f ? 0 : (v - Mathf.Sign(v) * 0.14f) / 0.86f;
                Vector2 ls = g.leftStick.ReadValue(), rs = g.rightStick.ReadValue();
                pitchIn += Dz(ls.y); steer += Dz(ls.x);
                rollIn += (g.rightShoulder.isPressed ? 1 : 0) - (g.leftShoulder.isPressed ? 1 : 0);
                thrustIn += g.rightTrigger.ReadValue(); brakeIn += g.leftTrigger.ReadValue(); boostIn += g.buttonSouth.ReadValue();
                camX += Dz(rs.x); camY += Dz(rs.y);
                lb |= g.buttonEast.isPressed;
                tCam |= g.buttonWest.wasPressedThisFrame; tPad |= g.selectButton.wasPressedThisFrame;
                tTime |= g.leftStickButton.wasPressedThisFrame; tHud |= g.rightStickButton.wasPressedThisFrame;
                tRadio |= g.buttonNorth.wasPressedThisFrame;
                tSeekUp |= g.dpad.up.wasPressedThisFrame; tSeekDown |= g.dpad.down.wasPressedThisFrame;
                tUp |= g.dpad.up.wasPressedThisFrame; tDown |= g.dpad.down.wasPressedThisFrame;
                tOk |= g.buttonSouth.wasPressedThisFrame; tBack |= g.buttonEast.wasPressedThisFrame;
                if (g.dpad.right.isPressed) tuneDir += 1; if (g.dpad.left.isPressed) tuneDir -= 1;
                // a quick tap of Start opens our menu; holding it (half a second) is Wander's "back to the cards"
                if (g.startButton.wasPressedThisFrame) startHeld = 0;
                if (startHeld >= 0) startHeld += Time.unscaledDeltaTime;
                if (startHeld >= 0 && !g.startButton.isPressed) { if (startHeld < 0.45f) tMenu = true; startHeld = -1; }
                pressed |= g.buttonSouth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame || g.buttonWest.wasPressedThisFrame || g.buttonNorth.wasPressedThisFrame
                         || g.rightTrigger.wasPressedThisFrame || g.leftShoulder.wasPressedThisFrame || g.rightShoulder.wasPressedThisFrame;
            }
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) pitchIn += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) pitchIn -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1;
                if (kb.eKey.isPressed) rollIn += 1; if (kb.qKey.isPressed) rollIn -= 1;
                if (kb.spaceKey.isPressed) thrustIn += 1;
                if (kb.xKey.isPressed || kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed) brakeIn += 1;
                if (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) boostIn += 1;
                if (kb.lKey.isPressed) camX += 1; if (kb.jKey.isPressed) camX -= 1;
                if (kb.iKey.isPressed) camY += 1; if (kb.kKey.isPressed) camY -= 1;
                lb |= kb.bKey.isPressed;
                tCam |= kb.cKey.wasPressedThisFrame; tPad |= kb.rKey.wasPressedThisFrame; tTime |= kb.tKey.wasPressedThisFrame;
                tRadio |= kb.nKey.wasPressedThisFrame; tHud |= kb.pKey.wasPressedThisFrame; tHelp |= kb.hKey.wasPressedThisFrame;
                tInvert |= kb.vKey.wasPressedThisFrame;
                tSeekUp |= kb.rightBracketKey.wasPressedThisFrame; tSeekDown |= kb.leftBracketKey.wasPressedThisFrame;
                tVolUp |= kb.equalsKey.wasPressedThisFrame; tVolDown |= kb.minusKey.wasPressedThisFrame;
                if (kb.periodKey.isPressed) tuneDir += 1; if (kb.commaKey.isPressed) tuneDir -= 1;
                tMenu |= kb.escapeKey.wasPressedThisFrame;
                tUp |= kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
                tDown |= kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame;
                tOk |= kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                tBack |= kb.backspaceKey.wasPressedThisFrame;
                if (kb.anyKey.wasPressedThisFrame && !kb.mKey.wasPressedThisFrame && !kb.escapeKey.wasPressedThisFrame) pressed = true;
            }
#endif
            pitchIn = Mathf.Clamp(pitchIn, -1, 1); steer = Mathf.Clamp(steer, -1, 1); rollIn = Mathf.Clamp(rollIn, -1, 1);
            thrustIn = Mathf.Min(1, thrustIn); brakeIn = Mathf.Min(1, brakeIn); boostIn = Mathf.Min(1, boostIn);
            camX = Mathf.Clamp(camX, -1, 1); camY = Mathf.Clamp(camY, -1, 1);
            if (invert) pitchIn = -pitchIn;
            // the mirror: the web's steer, roll and camera yaw signs flip so left stays left
            steer = -steer; rollIn = -rollIn; camX = -camX;

            if (tHelp) help = !help;
            if (menuOpen)
            {
                pitchIn = steer = rollIn = thrustIn = brakeIn = boostIn = camX = camY = 0; lb = false;
                if (tUp) menuSel = (menuSel + MenuItems.Length - 1) % MenuItems.Length;
                if (tDown) menuSel = (menuSel + 1) % MenuItems.Length;
                if (tMenu || tBack) menuOpen = false;
                else if (tOk) MenuPick(menuSel);
                return;
            }
            if (tMenu) { menuOpen = true; menuSel = 0; Rumble(0, 0); return; }
            if (!started && pressed) Begin();

            if (tCam) camMode = (camMode + 1) % 2;
            if (tPad) { ToPad(); Caption("Back on the pad"); }
            if (tTime) { timeIdx = (timeIdx + 1) % VeilArt.Times.Length; Caption(VeilArt.Times[timeIdx].name); }
            if (tRadio) { radio.Toggle(); Caption(radio.on ? "Radio on" : "Radio off"); }
            if (tSeekUp) radio.Seek(1);
            if (tSeekDown) radio.Seek(-1);
            if (tVolUp) radio.Volume(0.1f);
            if (tVolDown) radio.Volume(-0.1f);
            if (tInvert) { invert = !invert; Caption(invert ? "Flight-style pitch (push to dive)" : "Up is up"); }
            if (tHud) hudOff = !hudOff;

            // radio tuning: tap for a small step, hold to sweep
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            if (tuneDir != 0) { if (tuneHold == 0) radio.Tune(tuneDir * 0.1f); tuneHold += dt; if (tuneHold > 0.3f) radio.Tune(tuneDir * dt * 2.4f); }
            else tuneHold = 0;
        }

        void Begin()
        {
            started = true;
            Caption(VeilArt.Times[timeIdx].name + " at the quarters. Hold Space or RT to lift off.");
        }

        static readonly string[] MenuItems = { "Resume", "Back to the pad", "Home to Haven Isle", "Back to the Wander cards" };
        void MenuPick(int i)
        {
            menuOpen = false;
            switch (i)
            {
                case 1: ToPad(); Caption("Back on the pad"); break;
                case 2: Quiet(); Wander.RaiseLeaving(); VeilTrip.Home(); break;
                case 3: Quiet(); Wander.RaiseLeaving(); Wander.ReturnToMenu(); break;
            }
        }

        // =============================================================================================
        void Update()
        {
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            ReadInput();
            Step(dt);
        }

        void Step(float dt)
        {
            ship.Tick(t, dt, camMode != 1);
            t += dt;
            Shader.SetGlobalFloat("_VTime", t);

            // the sun eases toward the chosen time of day
            var tgt = VeilArt.Times[timeIdx];
            sunEl += (tgt.elev - sunEl) * Mathf.Min(1, dt * 0.8f);
            sunAz += (tgt.azim - sunAz) * Mathf.Min(1, dt * 0.8f);
            float e = sunEl * Mathf.Deg2Rad, a = sunAz * Mathf.Deg2Rad;
            sunDir = new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), -Mathf.Cos(a) * Mathf.Cos(e)).normalized;
            Shader.SetGlobalVector("_VSunDir", sunDir);

            float alt = VeilWorld.AltitudeOf(pos);
            var up = VeilWorld.UpAt(pos);
            space = Smooth(alt, 3000, 22000);
            float density = Mathf.Exp(-Mathf.Max(alt, 0) / 3000);
            float heatDensity = Mathf.Exp(-Mathf.Max(alt, 0) / 5200);
            var fwd = q * Vector3.forward;
            float thr = thrustIn;

            thrust += ((state != State.Parked ? Mathf.Max(thr, state == State.Lifting ? 0.6f : 0.12f) : 0) - thrust) * Mathf.Min(1, dt * 5);
            boost += ((state == State.Flying ? boostIn * Mathf.Max(thr, 0.3f) : 0) - boost) * Mathf.Min(1, dt * 4);

            if (state == State.Parked)
            {
                if (thr > 0.2f && started) { state = State.Lifting; liftT = 0; Caption("Lift-off"); Rumble(0.5f, 0.6f); }
            }
            else if (state == State.Lifting)
            {
                liftT += dt;
                float v = Mathf.Min(liftT, 2.4f) * 10;
                pos += up * v * dt;
                q *= Quaternion.AngleAxis(-0.08f * dt * Mathf.Rad2Deg, Vector3.right);   // ease the nose up a touch
                if (liftT > 3.4f) { state = State.Flying; speed = 50; vel = fwd * 30 + up * 20; }
            }
            else
            {
                // rotation, with a little weight
                float k = Mathf.Min(1, dt * 5);
                avP += (pitchIn * 1.2f - avP) * k;
                avY += (steer * Mathf.Lerp(0.8f, 1.0f, space) - avY) * k;
                var rightW = q * new Vector3(-1, 0, 0); var shipUp = q * Vector3.up;
                float bank = Mathf.Atan2(-Vector3.Dot(rightW, up), Vector3.Dot(shipUp, up));
                float level = (1 - Mathf.Pow(Mathf.Abs(Vector3.Dot(fwd, up)), 4)) * (Mathf.Abs(rollIn) > 0.1f ? 0 : 1) * Mathf.Lerp(1, 0.12f, space);
                float bankTarget = steer * 0.6f * (1 - space * 0.8f);
                avR += (rollIn * 2.3f + (bankTarget - bank) * 2.6f * level - avR) * k;
                var qa = Quaternion.AngleAxis(-avP * dt * Mathf.Rad2Deg, Vector3.right); q *= qa;
                var upLocal = Quaternion.Inverse(q) * up;
                var yawAxis = Vector3.Lerp(upLocal, Vector3.up, space).normalized;
                q *= Quaternion.AngleAxis(-avY * dt * Mathf.Rad2Deg, yawAxis);
                q *= Quaternion.AngleAxis(avR * dt * Mathf.Rad2Deg, Vector3.forward);
                q = Normalize(q);
                fwd = q * Vector3.forward;

                // speed: top speed opens up only as the air thins, so the climb through the layers takes its time
                float sp = Smooth(alt, 7000, 32000);
                float maxS = Mathf.Lerp(230, 2600, sp) * (1 + boost * 0.8f);
                float acc = Mathf.Lerp(40, 300, sp) * (1 + boost * 1.2f);
                if (thr > 0.05f) { if (speed < maxS) speed += acc * thr * dt; }
                else if (brakeIn > 0.05f) speed -= Mathf.Lerp(90, 420, space) * brakeIn * dt;
                else speed += (Mathf.Lerp(80, speed, space) - speed) * 0.4f * dt;
                if (speed > maxS) speed += (maxS - speed) * Mathf.Min(1, dt * (0.25f + heatDensity * 1.5f));
                speed -= 9.8f * Vector3.Dot(fwd, up) * dt * (1 - space) * 0.5f;
                speed = Mathf.Max(speed, space > 0.5f ? 0 : Mathf.Lerp(20, 0, space * 2));
                vel = Vector3.Lerp(vel, fwd * speed, 1 - Mathf.Exp(-dt * Mathf.Lerp(3.5f, 0.5f, space)));
                pos += vel * dt;
            }

            // ground and sea
            alt = VeilWorld.AltitudeOf(pos); up = VeilWorld.UpAt(pos);
            float gh = VeilWorld.PlanOf(pos, out float px, out float pz) ? VeilWorld.GroundHeight(px, pz) : -30;
            float floor = Mathf.Max(gh, 0) + 2.4f;
            if (state == State.Flying && alt < floor)
            {
                pos += up * (floor - alt);
                float vd = Vector3.Dot(vel, up); if (vd < 0) vel -= up * vd;
                if (Vector3.Dot(fwd, up) < 0.05f) q *= Quaternion.AngleAxis(-0.9f * dt * Mathf.Rad2Deg, Vector3.right);
                if (gh > 0) { speed *= 1 - Mathf.Min(0.5f, dt * 1.5f); Rumble(0.4f, 0.15f); }
                alt = floor;
            }
            bool overSea = gh < 0;
            if (state == State.Flying && overSea && alt < 16 && speed > 35) EmitSpray(Mathf.Min(1, (16 - alt) / 12) * Mathf.Min(1, speed / 200), dt, up, fwd);
            UpdateSpray(dt, up);

            // heat, rattle, clouds, layers
            heat += (Smooth(speed, 480, 1500) * Mathf.Min(1, heatDensity * 4.5f) - heat) * Mathf.Min(1, dt * 2);
            float climbing = Smooth(Vector3.Dot(fwd, up), 0.15f, 0.6f) * Smooth(speed, 220, 480) * Smooth(alt, 200, 1500) * (1 - Smooth(alt, 11000, 17000));
            shim += (climbing - shim) * Mathf.Min(1, dt * 1.5f);
            float cloud = Mathf.Min(1, VeilWorld.CloudAt(pos, t) * 9);
            float transonic = Mathf.Exp(-Mathf.Pow((speed - 340) / 70, 2)) * density;
            rattle = Mathf.Min(1, heat * 0.9f + shim * 0.45f + transonic * 0.6f + cloud * 0.35f + boost * density * 0.15f + (state == State.Lifting ? 0.35f : 0));
            radio.interference = cloud * 0.8f + heat * 0.4f;

            if (state == State.Flying)
            {
                if (alt < 300) shown.Clear();
                foreach (var L in VeilArt.Layers)
                {
                    if (L.say != null && lastAlt < L.alt && alt >= L.alt && !shown.Contains(L.alt))
                    {
                        shown.Add(L.alt); Caption(L.say);
                        // (the web compares with ART.ozone, 9000, which no layer has; the ozone layer's entry is at 8500)
                        if (L.alt == 8500) { ozFlash = 1; sfx.Chime(76, 83, 88, 95); Rumble(0.3f, 0.4f); }
                        else if (L.alt == VeilArt.VeilAlt) { sfx.Chime(64, 71, 76, 83); Embers.Find("space"); }
                        else if (L.alt == VeilArt.CloudTop) sfx.Chime(72, 79);
                    }
                }
            }
            if (lastAlt > VeilArt.Ozone && alt <= VeilArt.Ozone && state == State.Flying) ozFlash = 0.7f;
            lastAlt = alt;
            ozFlash = Mathf.Max(0, ozFlash - dt * 0.9f);
            if (world.ozoneMat) world.ozoneMat.SetFloat("_Flash", ozFlash);

            // ship visuals
            ship.root.SetPositionAndRotation(pos, q);
            ship.SetFlame(state == State.Parked ? 0 : thrust, boost, t);
            ship.SetHeat(heat);
            ship.SetLegs(state == State.Parked || (state == State.Lifting && liftT < 1.2f), dt);

            Camera_(dt, alt, up, fwd);

            // the sky follows the camera; the near-planet discs follow the point under it
            var camPos = cam.transform.position;
            world.Follow(camPos);
            float camAlt = VeilWorld.AltitudeOf(camPos);
            Shader.SetGlobalFloat("_VCamAlt", camAlt);
            Shader.SetGlobalFloat("_VPix", cam.fieldOfView * Mathf.Deg2Rad / Mathf.Max(1, Screen.height));
            world.UpdatePuffs(camPos, t);

            Lights(up);

            // post
            white = Mathf.Min(0.92f, VeilWorld.CloudAt(camPos, t) * 8);
            whiteCol = puffSun * Mathf.Lerp(0.3f, 2.0f, day) + new Color(0.22f, 0.25f, 0.3f) * (0.15f + day);
            aber.intensity.Override(Mathf.Clamp01((0.004f + boost * 0.02f + heat * 0.03f) * 12 + shim * 0.2f));
            bloom.intensity.Override((0.4f + space * 0.2f) * 1.5f);
            // a camera's auto-exposure: stop down in the glare of orbit
            float sunUp = Vector3.Dot(up, sunDir);
            float ex = Mathf.Lerp(0.72f, 0.4f, Smooth(camAlt, 8000, 40000)) * Mathf.Lerp(1, 0.6f, Smooth(sunUp, 0.1f, 0.8f) * (1 - space)) * Mathf.Lerp(1, 2.2f, Smooth(-sunUp, 0.05f, 0.4f) * (1 - space));
            exposure.postExposure.Override(Mathf.Log(ex / 0.6f, 2));

            sfx.Set(state == State.Parked ? 0 : thrust, boost, speed, density, rattle, white, space);
            if (!menuOpen) Hum(rattle);
            TickRumble(dt);
            if (capT > 0) capT -= dt;
        }

        static Quaternion Normalize(Quaternion a)
        {
            float m = Mathf.Sqrt(a.x * a.x + a.y * a.y + a.z * a.z + a.w * a.w);
            return m < 1e-6f ? Quaternion.identity : new Quaternion(a.x / m, a.y / m, a.z / m, a.w / m);
        }

        // =============================================================================================
        // Camera
        void Camera_(float dt, float alt, Vector3 up, Vector3 fwd)
        {
            var ct = cam.transform;
            if (Mathf.Abs(camX) + Mathf.Abs(camY) > 0.05f) { camYaw -= camX * 2.4f * dt; camPitch += camY * 1.7f * dt; camIdle = 0; }
            else
            {
                camIdle += dt;
                if (camIdle > 1.8f) { camYaw = Mathf.Atan2(Mathf.Sin(camYaw), Mathf.Cos(camYaw)) * Mathf.Exp(-dt * 1.4f); camPitch *= Mathf.Exp(-dt * 1.4f); }
            }
            camPitch = Mathf.Clamp(camPitch, -1.3f, 1.3f);
            lookBack += ((lb ? 1 : 0) - lookBack) * Mathf.Min(1, dt * 4);

            if (!started || (state == State.Parked && camIdle > 25))
            {
                // idle: a slow orbit around the ship on the pad, framing the sunset
                orbitT += dt * 0.06f;
                float a = orbitT + 2.6f;
                var cp = PadQuat() * new Vector3(Mathf.Sin(a) * 46, 13, Mathf.Cos(a) * 46) + pos;
                var cu = VeilWorld.UpAt(pos);
                ct.SetPositionAndRotation(cp, Quaternion.LookRotation(pos + cu * 4 - cp, cu));
                camQ = q;
            }
            else
            {
                camQ = Quaternion.Slerp(camQ, q, 1 - Mathf.Exp(-dt * Mathf.Lerp(5, 2.5f, space)));
                float yaw = camYaw + lookBack * Mathf.PI;
                var view = (camMode == 1 ? q : camQ) * Quaternion.AngleAxis(yaw * Mathf.Rad2Deg, Vector3.up)
                         * Quaternion.AngleAxis((-camPitch - (camMode == 0 ? 0.1f : 0)) * Mathf.Rad2Deg, Vector3.right);
                Vector3 cpos;
                if (camMode == 0)
                {
                    float dist = 19 + Mathf.Min(speed, 700) * 0.012f + boost * 5;
                    cpos = view * new Vector3(0, 3.2f, -dist) + pos;
                }
                else cpos = q * VeilShip.Cockpit + pos;
                // (three's camera looks down -Z and the web turns it by pi; Unity's looks down +Z already)
                var crot = view;
                // climb cam: in a steep climb with the camera left alone, swing out beside the ship so the
                // horizon, the falling cloud deck and the darkening sky stay in the frame
                float steep = camMode == 0 ? Smooth(Vector3.Dot(fwd, up), 0.5f, 0.85f) * Smooth(camIdle, 0.5f, 2.5f) * (1 - lookBack) * (1 - Smooth(alt, 30000, 60000)) : 0;
                climbW += (steep - climbW) * Mathf.Min(1, dt * 1.2f);
                if (climbW > 0.001f)
                {
                    var side = Vector3.ProjectOnPlane(q * new Vector3(-1, 0, 0), up);
                    if (side.sqrMagnitude < 1e-4f) side = Vector3.ProjectOnPlane(Vector3.right, up);
                    side.Normalize();
                    float dist = 26 + Mathf.Min(speed, 700) * 0.02f;
                    var cp = pos + side * dist - up * dist * 0.12f + fwd * dist * 0.1f;
                    cpos = Vector3.Lerp(cpos, cp, climbW);
                    crot = Quaternion.Slerp(crot, Quaternion.LookRotation(pos - cp, up), climbW);
                }
                // keep the chase camera out of the sea and the hills
                if (VeilWorld.PlanOf(cpos, out float cx, out float cz))
                {
                    float cg = Mathf.Max(VeilWorld.GroundHeight(cx, cz), 0) + 1.5f, ca = VeilWorld.AltitudeOf(cpos);
                    if (ca < cg) cpos += VeilWorld.UpAt(cpos) * (cg - ca);
                }
                ct.SetPositionAndRotation(cpos, crot);
            }
            float shake = rattle * (camMode == 1 ? 0.05f : 0.22f) + ozFlash * 0.05f;
            if (shake > 0.001f)
            {
                ct.position += new Vector3((Mathf.Sin(t * 47) + Mathf.Sin(t * 91.3f)) * shake * 0.5f, (Mathf.Sin(t * 53.7f) + Mathf.Sin(t * 77.1f)) * shake * 0.5f, 0);
                ct.rotation *= Quaternion.AngleAxis(Mathf.Sin(t * 41) * shake * 0.01f * Mathf.Rad2Deg, Vector3.forward);
            }
            cam.fieldOfView = 62 + boost * 8 * (1 - space * 0.5f) + Mathf.Min(speed, 400) * 0.006f;
        }

        // =============================================================================================
        // Lights for the ship and the quarters (from the same atmosphere as the shaders)
        static readonly float[] BR = { 5.8e-6f * 3.4f, 13.5e-6f * 3.4f, 33.1e-6f * 3.4f };
        const float BM = 2.1e-5f * 1.6f;
        Color SunColor(Vector3 p)
        {
            const float R = VeilWorld.R;
            var x = p - VeilWorld.C;
            float b = Vector3.Dot(x, sunDir), c = x.sqrMagnitude - (R - 60) * (R - 60), h = b * b - c;
            if (h > 0 && -b - Mathf.Sqrt(h) > 0) return Color.black;
            float ca = x.sqrMagnitude - (R + 16000) * (R + 16000), T = -b + Mathf.Sqrt(Mathf.Max(0, b * b - ca));
            float odR = 0, odM = 0;
            for (int j = 0; j < 8; j++)
            {
                float u0 = j / 8f, u1 = (j + 1) / 8f, um = (u0 + u1) / 2, tt = T * um * um, dt = T * (u1 * u1 - u0 * u0);
                float hh = Mathf.Max(0, (x + sunDir * tt).magnitude - R);
                odR += Mathf.Exp(-hh / 3000) * dt; odM += Mathf.Exp(-hh / 900) * dt;
            }
            float art = 1 + 2.2f * Mathf.Exp(-Mathf.Max(0, x.magnitude - R) / 1800); odR *= art; odM *= art;
            return new Color(Mathf.Exp(-(BR[0] * odR + BM * 1.1f * odM)), Mathf.Exp(-(BR[1] * odR + BM * 1.1f * odM)), Mathf.Exp(-(BR[2] * odR + BM * 1.1f * odM)));
        }

        void Lights(Vector3 up)
        {
            var sunCol = SunColor(pos);
            // three's physically based lights divide diffuse by pi; URP's don't
            sun.color = sunCol; sun.intensity = 3.2f / Mathf.PI;
            sun.transform.rotation = Quaternion.LookRotation(-sunDir, Mathf.Abs(sunDir.y) > 0.99f ? Vector3.forward : Vector3.up);
            sun.enabled = sunCol.maxColorComponent > 0.002f;
            day = Smooth(Vector3.Dot(up, sunDir), -0.2f, 0.3f);
            var hemiSky = new Color(0.35f + 0.2f * day, 0.5f + 0.25f * day, 0.9f) * (Mathf.Lerp(0.05f, 0.7f, day) * (1 - space * 0.85f) + 0.03f);
            var hemiGround = new Color(0.1f, 0.16f, 0.2f) * (Mathf.Lerp(0.05f, 0.5f, day) * (1 - space));
            Shader.SetGlobalVector("_CwHemiSky", (Vector4)hemiSky);
            Shader.SetGlobalVector("_CwHemiGround", (Vector4)hemiGround);
            Shader.SetGlobalVector("_CwSkyTop", (Vector4)(hemiSky * 1.2f)); Shader.SetGlobalVector("_CwSkyHor", (Vector4)(hemiSky * 1.6f));
            Shader.SetGlobalFloat("_CwSnowCover", 0); Shader.SetGlobalFloat("_CwExposure", 1);

            var mid = VeilWorld.C + up * (VeilWorld.R + (VeilArt.CloudBase + VeilArt.CloudTop) / 2);
            puffSun = SunColor(mid) * (20 * 0.3f * Mathf.Max(0.05f, Vector3.Dot(up, sunDir) + 0.15f)) + new Color(0.04f, 0.05f, 0.08f);
            if (world.puffMat)
            {
                world.puffMat.SetVector("_ColA", (Vector4)puffSun);
                world.puffMat.SetVector("_ColB", (Vector4)(new Color(0.25f, 0.3f, 0.42f) * Mathf.Lerp(0.08f, 1.4f, day)));
            }
            sprayMat.SetVector("_ColA", (Vector4)(sunCol * (1.6f * day) + new Color(0.15f, 0.18f, 0.22f) * (0.3f + day)));
        }

        // =============================================================================================
        // Spray (camera-facing quads in one dynamic mesh; VeilGlow kind 4)
        void BuildSpray()
        {
            sprayVerts = new Vector3[SPRAY * 4]; sprayData = new Vector4[SPRAY * 4];
            var uv = new Vector2[SPRAY * 4]; var tri = new int[SPRAY * 6];
            for (int i = 0; i < SPRAY; i++)
            {
                uv[i * 4] = new Vector2(-0.5f, -0.5f); uv[i * 4 + 1] = new Vector2(0.5f, -0.5f); uv[i * 4 + 2] = new Vector2(0.5f, 0.5f); uv[i * 4 + 3] = new Vector2(-0.5f, 0.5f);
                tri[i * 6] = i * 4; tri[i * 6 + 1] = i * 4 + 2; tri[i * 6 + 2] = i * 4 + 1; tri[i * 6 + 3] = i * 4; tri[i * 6 + 4] = i * 4 + 3; tri[i * 6 + 5] = i * 4 + 2;
            }
            sprayMesh = new Mesh { name = "Sea spray", bounds = new Bounds(Vector3.zero, Vector3.one * 1e9f) }; sprayMesh.MarkDynamic();
            sprayMesh.vertices = sprayVerts; sprayMesh.uv = uv; sprayMesh.SetUVs(1, sprayData); sprayMesh.normals = new Vector3[SPRAY * 4]; sprayMesh.triangles = tri;
            sprayMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e9f);
            sprayMat = VeilWorld.Glow(4, Color.white, Color.white, false);
            sprayMat.renderQueue = 3020;
            var go = new GameObject("Sea spray"); go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = sprayMesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = sprayMat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
        }

        void EmitSpray(float amount, float dt, Vector3 up, Vector3 fwd)
        {
            int n = Mathf.FloorToInt(amount * 220 * dt + Random.value);
            var right = q * new Vector3(-1, 0, 0);
            float alt = VeilWorld.AltitudeOf(pos);
            for (int i = 0; i < n; i++)
            {
                int k = sprayIdx = (sprayIdx + 1) % SPRAY;
                float side = Random.value < 0.5f ? -1 : 1;
                sprayPos[k] = pos + up * (-alt + 0.5f) + right * side * (2 + Random.value * 3) + fwd * (-4 - Random.value * 6);
                sprayVel[k] = up * (4 + Random.value * 9) + right * side * (3 + Random.value * 5) + vel * 0.25f;
                sprayLife[k] = 1;
            }
        }

        void UpdateSpray(float dt, Vector3 up)
        {
            float pix = cam ? cam.fieldOfView * Mathf.Deg2Rad * 0.9f : 1;
            for (int k = 0; k < SPRAY; k++)
            {
                if (sprayLife[k] <= 0) { if (sprayData[k * 4].x != 0) for (int c = 0; c < 4; c++) sprayData[k * 4 + c] = Vector4.zero; continue; }
                sprayLife[k] -= dt * 0.9f;
                sprayVel[k] += up * (-9.8f * dt);
                sprayPos[k] += sprayVel[k] * dt;
                float life = Mathf.Max(0, sprayLife[k]);
                // the web's point size (uScale * (1.2 + (1 - life) * 2.5) / depth pixels) as a world size
                var d = new Vector4(life > 0 ? pix * (1.2f + (1 - life) * 2.5f) : 0, life * 0.55f, 0, 0);
                for (int c = 0; c < 4; c++) { sprayVerts[k * 4 + c] = sprayPos[k]; sprayData[k * 4 + c] = d; }
            }
            sprayMesh.vertices = sprayVerts; sprayMesh.SetUVs(1, sprayData);
        }

        // =============================================================================================
        // Rumble: short kicks, plus a hum with the frame's rattle
        float rumbleT, kick;
        void Rumble(float amount, float seconds)
        {
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad == null) return;
            if (amount <= 0) { pad.SetMotorSpeeds(0, 0); rumbleT = 0; kick = 0; return; }
            kick = amount; rumbleT = seconds;
#endif
        }
        void Hum(float r)
        {
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad == null) return;
            float lo = Mathf.Max(kick * 0.6f, r * 0.25f), hi = Mathf.Max(kick, r * 0.4f);
            pad.SetMotorSpeeds(lo, hi);
#endif
        }
        void TickRumble(float dt) { if (rumbleT <= 0) return; rumbleT -= dt; if (rumbleT <= 0) kick = 0; }

        // =============================================================================================
        // HUD (IMGUI)
        GUIStyle big, mid, small, tiny, title;
        static readonly Color Ink = new Color(0.94f, 0.92f, 0.88f), Dim = new Color(0.7f, 0.72f, 0.76f), Teal = new Color(0.35f, 0.85f, 0.78f);
        void Styles()
        {
            if (big != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 52, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter };
            big = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, wordWrap = true };
            mid = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
            small = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            tiny = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
        }
        static GUIStyle A(GUIStyle s, TextAnchor a) => new GUIStyle(s) { alignment = a };
        static void Text(Rect r, string s, GUIStyle st, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.6f * c.a); GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), s, st);
            GUI.color = c; GUI.Label(r, s, st);
            GUI.color = old;
        }
        static void Fill(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }

        static string FmtAlt(float a) => a < 10000 ? Mathf.Round(a).ToString("N0") + " m" : (a / 1000).ToString(a < 100000 ? "0.0" : "0") + " km";

        void OnGUI()
        {
            Styles();
            float W = Screen.width, H = Screen.height;
            // whiteout in the cloud, and the ozone flash (the web's post pass, here as overlays)
            var wc = new Color(Mathf.Clamp01(whiteCol.r * 0.8f), Mathf.Clamp01(whiteCol.g * 0.8f), Mathf.Clamp01(whiteCol.b * 0.8f), white);
            if (white > 0.002f) Fill(new Rect(0, 0, W, H), wc);
            if (ozFlash > 0.002f) Fill(new Rect(0, 0, W, H), new Color(1, 0.6f, 0.9f, ozFlash * 0.25f));

            if (!started)
            {
                Fill(new Rect(0, H * 0.3f, W, H * 0.4f), new Color(0, 0, 0, 0.35f));
                Text(new Rect(0, H * 0.33f, W, 70), "A burn through the Veil", title, Ink);
                Text(new Rect(W * 0.2f, H * 0.33f + 72, W * 0.6f, 60), VeilArt.Tagline, A(mid, TextAnchor.MiddleCenter), Dim);
                Text(new Rect(0, H * 0.33f + 140, W, 30), "Press any button (or key) to board the Rebethan.  H: controls", A(small, TextAnchor.MiddleCenter), Teal);
                Text(new Rect(0, H - 30, W, 24), WanderReturn.Hint, A(tiny, TextAnchor.MiddleCenter), Dim);
            }
            else if (!hudOff)
            {
                float alt = Mathf.Max(0, VeilWorld.AltitudeOf(pos));
                string layer = VeilArt.Layers[0].name;
                foreach (var L in VeilArt.Layers) if (alt >= L.alt) layer = L.name;
                if (state == State.Parked) layer = VeilArt.Layers[0].name;
                else if (alt < 40) layer = "Skimming the sea";
                if (white > 0.05f) layer = "In the cloud";
                Text(new Rect(24, 18, 520, 30), layer, big, Ink);
                Text(new Rect(24, 50, 300, 26), FmtAlt(alt), mid, Ink);
                Text(new Rect(24, 74, 300, 22), Mathf.Round(speed * 3.6f).ToString("N0") + " km/h", small, Dim);
                // the altitude meter (log scale to 200 km)
                float m = Mathf.Min(1, Mathf.Log10(Mathf.Max(1, alt)) / Mathf.Log10(200000));
                Fill(new Rect(24, 100, 200, 4), new Color(1, 1, 1, 0.15f)); Fill(new Rect(24, 100, 200 * m, 4), Teal);
                if (state == State.Parked) Text(new Rect(0, H * 0.72f, W, 30), "Hold Space or RT to lift off", A(mid, TextAnchor.MiddleCenter), Ink);
                Text(new Rect(W - 160, 16, 140, 20), "H: controls", A(tiny, TextAnchor.UpperRight), Dim);
                RadioPanel(W, H);
            }
            if (capT > 0 && !string.IsNullOrEmpty(cap))
                Text(new Rect(0, H * 0.16f, W, 40), cap, A(big, TextAnchor.MiddleCenter), new Color(Ink.r, Ink.g, Ink.b, Mathf.Clamp01(capT)));
            if (help) Help(W, H);
            if (menuOpen) Menu(W, H);
        }

        void RadioPanel(float W, float H)
        {
            float x = 24, y = H - 118, w = 340;
            Fill(new Rect(x - 10, y - 8, w + 20, 106), new Color(0.04f, 0.04f, 0.07f, 0.6f));
            var st = radio.locked != null ? radio.locked : (radio.bestStr > 0.25f ? radio.best : null);
            Text(new Rect(x, y, 80, 26), radio.freq.ToString("0.0"), big, radio.on && radio.locked != null ? Teal : Ink);
            Text(new Rect(x + 80, y + 2, w - 80, 22), !radio.on ? "Off" : st != null ? st.name : "Static", mid, Ink);
            Text(new Rect(x + 80, y + 24, w - 80, 20), !radio.on ? "N or Y to switch on" : st != null ? st.genre : "Tune with , and . or the d-pad", tiny, Dim);
            // the dial
            float dy = y + 54, span = VeilRadio.Band[1] - VeilRadio.Band[0];
            Fill(new Rect(x, dy, w, 2), new Color(1, 1, 1, 0.3f));
            foreach (var s in radio.stations) Fill(new Rect(x + (s.freq - VeilRadio.Band[0]) / span * w - 1, dy - 5, 2, 7), Teal);
            for (int f = 88; f <= 108; f += 4) Text(new Rect(x + (f - VeilRadio.Band[0]) / span * w - 12, dy + 4, 24, 16), f.ToString(), A(tiny, TextAnchor.UpperCenter), Dim);
            Fill(new Rect(x + (radio.freq - VeilRadio.Band[0]) / span * w - 1, dy - 9, 2, 14), new Color(1, 0.45f, 0.3f));
            Fill(new Rect(x, dy + 24, w, 3), new Color(1, 1, 1, 0.1f));
            Fill(new Rect(x, dy + 24, w * (radio.on ? radio.bestStr : 0), 3), Teal);
        }

        static readonly (string, string)[] HelpRows =
        {
            ("Lift off, thrust", "RT · Space"), ("Boost", "A · Shift"), ("Brake", "LT · X"),
            ("Pitch and turn", "Left stick · W A S D or arrows. Up raises the nose (V for flight-style)"),
            ("Roll", "LB / RB · Q / E"), ("Camera", "Right stick · I J K L"), ("Look back at the world", "Hold B · hold B key"),
            ("Chase or cockpit view", "X button · C"), ("Time of day", "L3 · T"),
            ("Radio: tune", "D-pad left / right · , and . (hold to sweep)"), ("Radio: next station", "D-pad up / down · [ and ]"),
            ("Radio: on or off, volume", "Y · N, and - / ="), ("Back to the pad", "View · R"), ("Hide the HUD (photos)", "R3 · P"),
            ("Menu", "Tap Start · Esc"), ("Back to Wander", "Hold Start · M"),
        };
        void Help(float W, float H)
        {
            float w = Mathf.Min(440, W - 36), x = W - w - 18, y = 18, rowH = 22;
            float h = 48 + HelpRows.Length * rowH + 30;
            Fill(new Rect(x, y, w, h), new Color(0.04f, 0.04f, 0.06f, 0.86f));
            Text(new Rect(x + 16, y + 10, w - 32, 30), "Flying the Rebethan", big, Ink);
            for (int i = 0; i < HelpRows.Length; i++)
            {
                float ry = y + 46 + i * rowH;
                Text(new Rect(x + 16, ry, w * 0.42f, rowH), HelpRows[i].Item1, small, Ink);
                Text(new Rect(x + 16 + w * 0.42f, ry, w * 0.58f - 32, rowH), HelpRows[i].Item2, tiny, Dim);
            }
            Text(new Rect(x + 16, y + h - 26, w - 32, 20), VeilArt.ShipCredit, tiny, Dim);
        }

        void Menu(float W, float H)
        {
            Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.45f));
            float w = 360, x = (W - w) / 2, y = H * 0.32f;
            Text(new Rect(x, y - 50, w, 40), "Paused", A(big, TextAnchor.MiddleCenter), Ink);
            for (int i = 0; i < MenuItems.Length; i++)
            {
                var r = new Rect(x, y + i * 44, w, 38);
                if (i == menuSel) Fill(r, new Color(0.35f, 0.85f, 0.78f, 0.25f));
                Text(r, MenuItems[i], A(mid, TextAnchor.MiddleCenter), i == menuSel ? Ink : Dim);
            }
            Text(new Rect(x, y + MenuItems.Length * 44 + 10, w, 24), "Up / down to choose, A / Enter to pick, B / Esc to close", A(tiny, TextAnchor.MiddleCenter), Dim);
        }
    }
}

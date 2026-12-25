using UnityEngine;
using UnityEngine.Rendering;
using Elsewhere.Skate;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Elsewhere.SkateLab
{
    /// <summary>
    /// Skate Lab in Unity: ChatGPT's concrete practice plaza (preview/skate-lab), ridden by The Commuter on
    /// the board you last picked off the board-shed wall. The rules are SkateLabCore (a line-for-line port of
    /// core.js on the same fixed step); this is the glue: input, camera, the rider pose, sound, HUD and the
    /// pause menu. Built in code in the runtime scene "SkateLab" (SkateLabTrip), like the Orrery.
    ///
    /// Controller first. Left stick steers, A or X pushes, B brakes, the right stick flicks (pull down, flick
    /// up: ollie; up-right / up-left: kickflip / heelflip; hold up and flick down: nollie). Y back to your
    /// marker, LB + click the right stick to set the marker (LB + left stick click also goes back to it),
    /// d-pad turns the camera, View swaps chase / side camera, tap Start to pause, hold Start for Wander.
    /// Keyboard: W push, A / D steer, S brake, Space ollie (Shift + Space nollie), F kickflip, G heelflip,
    /// T tre flip, X laser flip, H hardflip, P set marker, R back to it, C camera, N sound, I J K L look
    /// (never inverted: L looks right, I looks up), Esc pause, M back to Wander.
    /// The web page's K-then-I keyboard flick and its L laser flip moved, since I J K L are the camera here.
    /// </summary>
    public class SkateLabGame : MonoBehaviour
    {
        public bool fromDoor;

        LabPark park;
        readonly LabTuning tune = new LabTuning();
        LabSession s;
        LabGesture g = new LabGesture();

        Camera cam;
        SkateRider rider;
        SkateAudio sound;
        Transform marker, shadow;

        bool started, paused, helpOpen, sideCam, soundOn = true, usePad;
        int menuSel, seenEvent;
        float acc, camYawOff, camPitchOff, camIdle, startHeld = -1;
        Vector3 camEye, camAt, riderUp = Vector3.up;
        bool camSnap = true;
        string queued = "";
        bool wantReset, wantMarker, padPrior0, padPrior1;
        string cue = ""; float cueT;

        // Menu presses this frame.
        bool mUp, mDown, mConfirm, mBack, mPause, nu, nd;

        static readonly string[] MenuItems =
        {
            "Back to the plaza", "Start at the north quarter pipe", "Start at the south quarter pipe",
            "Controls", "Through the door home to Haven Isle", "Back to the Wander cards",
        };

        GUIStyle big, mid, small, tag;
        Texture2D white;

        void Start()
        {
            Time.timeScale = 1f;
            park = LabPark.Load();
            s = SkateLabCore.NewSession(park);
            s.y = SkateLabCore.Surface(park, s.x, s.z);
            s.best = PlayerPrefs.GetFloat("skatelab.best", 0);

            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.08f; cam.farClipPlane = 400f; cam.fieldOfView = 58f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = SkateTheme.Hex(SkateLabArt.Sky);
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();
            Glow.Setup(cam);

            // A soft afternoon over concrete: one sun, a green-grey sky light.
            var lg = new GameObject("Sun");
            lg.transform.SetParent(transform, false);
            lg.transform.rotation = Quaternion.Euler(52, -35, 0);
            var sun = lg.AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = new Color(1f, 0.95f, 0.86f); sun.intensity = 0.95f;
            sun.shadows = LightShadows.None;
            RenderSettings.sun = sun;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = SkateTheme.Hex("#9fb3a2") * 0.7f;
            RenderSettings.ambientEquatorColor = SkateTheme.Hex("#859988") * 0.6f;
            RenderSettings.ambientGroundColor = SkateTheme.Hex("#46574a") * 0.5f;

            marker = SkateLabArt.Build(transform, park);
            shadow = SkateLabArt.Shadow(transform);
            rider = SkateRider.Build(transform);
            var boards = SkateTheme.Current.Boards;
            rider.SetBoard(boards[Mathf.Clamp(PlayerPrefs.GetInt("skate.board", 0), 0, boards.Length - 1)]);
            sound = SkateAudio.Make(transform);
            sound.droneLevel = 0;            // concrete, not space: no drone
            soundOn = PlayerPrefs.GetInt("skatelab.sound", 1) == 1;
            Wander.Leaving += Quiet;
            white = Texture2D.whiteTexture;
            Place(0);
            var living = Living.LivingWorlds.Make(transform, "skate-lab", () => new Vector3(s.x, s.y, s.z));
            living.Ground = (p, x, z) => SkateLabCore.Surface(park, x, z);
            living.Awake_ = () => !paused;
            float hx = s.x + Mathf.Cos(s.yaw) * 3.4f, hz = s.z - Mathf.Sin(s.yaw) * 3.4f;   // just to the right of where he starts
            living.Stand("dot-marrow", transform, new Vector3(hx, SkateLabCore.Surface(park, hx, hz), hz), Vector3.up, new Vector3(s.x, 0f, s.z), 7f);
        }

        void OnDestroy()
        {
            Wander.Leaving -= Quiet;
            if (s != null) PlayerPrefs.SetFloat("skatelab.best", s.best);
            PlayerPrefs.SetInt("skatelab.sound", soundOn ? 1 : 0);
        }

        void Quiet() { if (sound) sound.Quiet(); }

        // ---- Input -----------------------------------------------------------------------------------
        struct Axes { public float steer, rx, ry; public bool push, brake; }

        Axes Read()
        {
            var a = new Axes();
            mUp = mDown = mConfirm = mBack = mPause = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                float K(bool b) => b ? 1f : 0f;
                a.steer = K(kb.dKey.isPressed || kb.rightArrowKey.isPressed) - K(kb.aKey.isPressed || kb.leftArrowKey.isPressed);
                a.push = kb.wKey.isPressed || kb.upArrowKey.isPressed;
                a.brake = kb.sKey.isPressed || kb.downArrowKey.isPressed;
                bool shift = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                if (!paused)
                {
                    if (kb.spaceKey.wasPressedThisFrame) queued = shift ? "Nollie" : "Ollie";
                    if (kb.fKey.wasPressedThisFrame) queued = "Kickflip";
                    if (kb.gKey.wasPressedThisFrame) queued = "Heelflip";
                    if (kb.tKey.wasPressedThisFrame) queued = "Tre flip";
                    if (kb.xKey.wasPressedThisFrame) queued = "Laser flip";
                    if (kb.hKey.wasPressedThisFrame) queued = "Hardflip";
                    if (kb.rKey.wasPressedThisFrame) wantReset = true;
                    if (kb.pKey.wasPressedThisFrame) wantMarker = true;
                    if (kb.cKey.wasPressedThisFrame) { sideCam = !sideCam; }
                    if (kb.nKey.wasPressedThisFrame) soundOn = !soundOn;
                    camYawOff += (K(kb.lKey.isPressed) - K(kb.jKey.isPressed)) * 95f * Time.unscaledDeltaTime;
                    camPitchOff += (K(kb.iKey.isPressed) - K(kb.kKey.isPressed)) * 60f * Time.unscaledDeltaTime;
                    if (kb.iKey.isPressed || kb.jKey.isPressed || kb.kKey.isPressed || kb.lKey.isPressed) camIdle = 0;
                    if (kb.anyKey.wasPressedThisFrame && !kb.escapeKey.wasPressedThisFrame) { usePad = false; Begin(); }
                }
                mPause |= kb.escapeKey.wasPressedThisFrame;
                mUp |= kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
                mDown |= kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame;
                mConfirm |= kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                mBack |= kb.backspaceKey.wasPressedThisFrame;
            }
            var p = Gamepad.current;
            if (p != null)
            {
                Vector2 ls = p.leftStick.ReadValue(), rs = p.rightStick.ReadValue();
                bool moved = p.buttonSouth.isPressed || p.buttonEast.isPressed || p.buttonWest.isPressed || p.leftShoulder.isPressed
                             || Mathf.Max(Mathf.Abs(ls.x), Mathf.Abs(rs.x), Mathf.Abs(rs.y)) > .27f;
                if (moved && !paused) { usePad = true; Begin(); }
                if (usePad)
                {
                    a.steer = Mathf.Abs(ls.x) < .13f ? 0 : ls.x;
                    a.push = p.buttonSouth.isPressed || p.buttonWest.isPressed;
                    a.brake = p.buttonEast.isPressed;
                    a.rx = rs.x; a.ry = -rs.y;   // the rules want y positive down, like the web's gamepad axis
                }
                if (!paused)
                {
                    bool go = p.leftShoulder.isPressed && p.leftStickButton.isPressed, mk = p.leftShoulder.isPressed && p.rightStickButton.isPressed;
                    if (go && !padPrior0) wantReset = true;
                    if (mk && !padPrior1) wantMarker = true;
                    padPrior0 = go; padPrior1 = mk;
                    if (p.buttonNorth.wasPressedThisFrame) wantReset = true;
                    if (p.selectButton.wasPressedThisFrame) sideCam = !sideCam;
                    float dx = (p.dpad.right.isPressed ? 1 : 0) - (p.dpad.left.isPressed ? 1 : 0);
                    float dy = (p.dpad.up.isPressed ? 1 : 0) - (p.dpad.down.isPressed ? 1 : 0);
                    camYawOff += dx * 95f * Time.unscaledDeltaTime; camPitchOff += dy * 60f * Time.unscaledDeltaTime;
                    if (dx != 0 || dy != 0) camIdle = 0;
                }
                // Tap Start pauses; holding it is Wander's back key (WanderReturn).
                if (p.startButton.wasPressedThisFrame) startHeld = 0f;
                if (startHeld >= 0f) startHeld += Time.unscaledDeltaTime;
                if (startHeld >= 0f && !p.startButton.isPressed) { if (startHeld < 0.45f) mPause = true; startHeld = -1f; }
                bool u = ls.y > .6f || p.dpad.up.isPressed, d = ls.y < -.6f || p.dpad.down.isPressed;
                mUp |= u && !nu; mDown |= d && !nd; nu = u; nd = d;
                mConfirm |= p.buttonSouth.wasPressedThisFrame;
                mBack |= p.buttonEast.wasPressedThisFrame;
            }
#endif
            camPitchOff = Mathf.Clamp(camPitchOff, -25f, 30f);
            camYawOff = Mathf.Repeat(camYawOff + 180f, 360f) - 180f;
            return a;
        }

        void Begin() { if (!started) { started = true; camSnap = true; } }

        // ---- The loop ----------------------------------------------------------------------------------
        void Update()
        {
            float dt = Mathf.Min(0.1f, Time.deltaTime);
            var a = Read();

            if (mPause) { if (helpOpen) helpOpen = false; else { paused = !paused; menuSel = 0; } Blip("select"); }
            else if (paused) Menu();

            if (started && !paused)
            {
                acc += dt;
                while (acc >= SkateLabCore.DT)
                {
                    acc -= SkateLabCore.DT;
                    string flick = usePad ? SkateLabCore.SampleStick(g, a.rx, a.ry, s.time, tune) : "";
                    var cmd = new LabCmd
                    {
                        steer = a.steer, push = a.push, brake = a.brake,
                        pop = queued != "" ? queued : flick, reset = wantReset, marker = wantMarker,
                    };
                    queued = ""; wantReset = false; wantMarker = false;
                    SkateLabCore.Tick(s, cmd, park, tune);
                    if (s.eventId != seenEvent) { seenEvent = s.eventId; OnEvent(s.fx); }
                }
            }
            else acc = 0;

            sound.Tick(s.v, s.mode == "roll", s.mode == "grind");
            if (!soundOn || paused) sound.Tick(0, false, false);
            if (cueT > 0) cueT -= dt;

            PoseRider(dt, a.steer);
            FollowCamera(dt);
        }

        void OnEvent(string e)
        {
            if (e != "Push") { cue = e; cueT = 1.13f; }
            if (e == "Push") return;
            if (e == "Clean landing") Blip("bank");
            else if (e == "Bailed") Blip("bail");
            else if (e.Contains("grind")) Blip("land");
            else if (e.Contains("flip") || e.Contains("Flip")) { Blip("pop"); Blip("flip"); }
            else if (e.Contains("llie") || e == "Lip air") Blip("pop");
        }

        void Blip(string type) { if (soundOn && sound) sound.Blip(type); }

        // ---- The rider -------------------------------------------------------------------------------
        void PoseRider(float dt, float steer)
        {
            bool air = s.mode == "air", bail = s.mode == "bail";
            Vector3 pos = new Vector3(s.x, bail ? Mathf.Min(s.y, SkateLabCore.Surface(park, s.x, s.z)) : s.y, s.z);
            Vector3 fwd = new Vector3(Mathf.Sin(s.yaw), 0, Mathf.Cos(s.yaw));

            // Up follows the transition you're on (or the lip you launched from), so he rides the curve.
            Vector3 upWant = Vector3.up;
            if (s.quarterAir != null)
            {
                SkateLabCore.QuarterProfile(s.quarterAir.q, SkateLabCore.QuarterLength(s.quarterAir.q), out _, out float sl);
                upWant = Normal(s.quarterAir.q.dir, sl);
            }
            else if (!air && SkateLabCore.QuarterAt(park, s.x, s.z, out var hit)) upWant = Normal(hit.q.dir, hit.slope);
            riderUp = Vector3.Slerp(riderUp, upWant, 1 - Mathf.Exp(-18 * dt));

            var rot = SkateLabCore.BoardRotation(air ? s.flip : "", s.air);
            // The Orrery's rider spins the board the other way round its length for a kickflip.
            float roll = -rot.roll, yaw = rot.yaw, pitch = rot.pitch;
            float lift = air ? .055f * Mathf.Sin(Mathf.Min(1, s.air / .22f) * Mathf.PI) : 0;
            float crouch = air ? .8f * Mathf.Sin(Mathf.Min(1, s.air / .52f) * Mathf.PI) : (g.armed != 0 ? .6f : 0);
            float bailK = bail ? Mathf.Min(1, (s.time - s.bailAt) / .3f) : 0;
            rider.Pose(pos, riderUp, fwd, 1, crouch, air ? 0 : steer, 0, roll, yaw, pitch, lift, bailK, air, Time.time);

            float floor = SkateLabCore.Surface(park, s.x, s.z);
            shadow.position = new Vector3(s.x, floor + .017f, s.z);
            shadow.rotation = Quaternion.LookRotation(fwd, Vector3.up);
            var m = s.mark;
            marker.position = new Vector3(m.x, SkateLabCore.Surface(park, m.x, m.z) + .014f, m.z);
        }

        static Vector3 Normal(float dir, float slope) => new Vector3(0, 1, -dir * slope).normalized;

        // ---- Camera (the web's chase and side rigs, plus I J K L / d-pad to look round) ----------------
        void FollowCamera(float dt)
        {
            Vector3 f = new Vector3(Mathf.Sin(s.yaw), 0, Mathf.Cos(s.yaw)), r = new Vector3(Mathf.Cos(s.yaw), 0, -Mathf.Sin(s.yaw));
            Vector3 at = new Vector3(s.x, .18f + s.y * .66f, s.z);
            bool portrait = Screen.width / (float)Mathf.Max(1, Screen.height) < .88f;
            Vector3 eye = at + f * (sideCam ? -1.45f : portrait ? -7.4f : -6.6f) + r * (sideCam ? -7.3f : portrait ? -2.7f : -4.45f) + Vector3.up * (sideCam ? 2.4f : portrait ? 3.5f : 3.15f);
            Vector3 target = at + f * (sideCam ? 1.0f : portrait ? 2.8f : 4f) + Vector3.up * .75f;

            // Look round: L / d-pad right turns the view right, I / d-pad up tilts it up. Eases home after a while.
            camIdle += dt;
            if (camIdle > 1.6f) { camYawOff = Mathf.MoveTowards(camYawOff, 0, 70 * dt); camPitchOff = Mathf.MoveTowards(camPitchOff, 0, 45 * dt); }
            Vector3 view = target - eye;
            Vector3 right = Vector3.Cross(Vector3.up, view).normalized;
            var turn = Quaternion.AngleAxis(camYawOff, Vector3.up) * Quaternion.AngleAxis(-camPitchOff, right);
            eye = at + turn * (eye - at);
            target = at + turn * (target - at);
            eye.y = Mathf.Max(eye.y, SkateLabCore.Surface(park, eye.x, eye.z) + .35f);

            float k = camSnap ? 1 : 1 - Mathf.Exp(-7.5f * dt);
            camSnap = false;
            camEye = Vector3.Lerp(camEye, eye, k); camAt = Vector3.Lerp(camAt, target, k);
            cam.transform.position = camEye;
            cam.transform.rotation = Quaternion.LookRotation(camAt - camEye, Vector3.up);
        }

        // ---- Starts and the pause menu ------------------------------------------------------------------
        void Place(int quarter)
        {
            if (quarter > 0 && park.quarters.Length >= quarter)
            {
                // Web pipeStart: index 1 is the north quarter, index 0 the south.
                int index = quarter == 1 ? 1 : 0;
                if (index >= park.quarters.Length) return;
                var q = park.quarters[index];
                float best = s.best;
                s = SkateLabCore.NewSession(park); s.best = best; g = new LabGesture();
                s.mark = new LabMark { x = q.x, z = q.toe - q.dir * (index == 0 ? 5.1f : 3.2f), yaw = q.dir == 1 ? 0 : Mathf.PI };
                s.x = s.mark.x; s.z = s.mark.z; s.yaw = s.mark.yaw;
            }
            s.y = SkateLabCore.Surface(park, s.x, s.z);
            seenEvent = s.eventId; camSnap = true;
        }

        void Menu()
        {
            if (helpOpen) { if (mConfirm || mBack) helpOpen = false; return; }
            if (mBack) { paused = false; return; }
            if (mUp) { menuSel = (menuSel + MenuItems.Length - 1) % MenuItems.Length; Blip("select"); }
            if (mDown) { menuSel = (menuSel + 1) % MenuItems.Length; Blip("select"); }
            if (!mConfirm) return;
            switch (menuSel)
            {
                case 0: paused = false; break;
                case 1: Place(1); started = true; paused = false; break;
                case 2: Place(2); started = true; paused = false; break;
                case 3: helpOpen = true; break;
                case 4: Quiet(); SkateLabTrip.Home(); break;
                case 5: Quiet(); Wander.RaiseLeaving(); Wander.ReturnToMenu(); break;
            }
        }

        // ---- HUD -------------------------------------------------------------------------------------
        void Styles()
        {
            if (big != null) return;
            big = new GUIStyle(GUI.skin.label) { fontSize = 44, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            mid = new GUIStyle(GUI.skin.label) { fontSize = 19, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            small = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            tag = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold };
        }

        static void Shadowed(Rect r, string text, GUIStyle st, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, c.a * 0.55f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, st);
            GUI.color = c; GUI.Label(r, text, st);
            GUI.color = old;
        }

        void Panel(Rect r, float a = 0.6f)
        {
            GUI.color = new Color(0.08f, 0.1f, 0.095f, a); GUI.DrawTexture(r, white); GUI.color = Color.white;
        }

        void OnGUI()
        {
            Styles();
            float W = Screen.width, H = Screen.height;
            var ink = new Color(0.93f, 0.95f, 0.9f);
            var lime = SkateTheme.Hex("#dcf96a");

            // Readout, top left: state, speed, device; top right: best line.
            string state = s.mode == "air" ? "AIR" : s.mode == "bail" ? "BAIL" : s.mode == "grind" ? "LOCKED" : "ROLL";
            Panel(new Rect(16, 14, 300, 30), .55f);
            Shadowed(new Rect(26, 19, 300, 22), state + "     " + s.v.ToString("0.0") + " m/s     " + (usePad ? "GAMEPAD" : "KEYBOARD"), tag, lime);
            Shadowed(new Rect(W - 336, 19, 320, 22), "SKATE LAB · " + (park.name ?? "").ToUpperInvariant() + "    best " + Mathf.RoundToInt(s.best), tag.WithRightAlign(), ink);

            if (!started && !paused)
            {
                Panel(new Rect(W * .5f - 300, H * .26f, 600, 210), .7f);
                Shadowed(new Rect(W * .5f - 290, H * .26f + 10, 580, 20), "CONTROLLER-FIRST PROTOTYPE", tag.WithCentre(), lime);
                Shadowed(new Rect(W * .5f - 290, H * .26f + 34, 580, 56), "Find your line.", big, ink);
                Shadowed(new Rect(W * .5f - 290, H * .26f + 92, 580, 50), "Two quarter pipes, plus the ledges, rails, bank and stairs. Pick your line.", mid, ink);
                Shadowed(new Rect(W * .5f - 290, H * .26f + 150, 580, 50),
                    "Push (A or W) to start  ·  right stick: pull down, flick up to ollie  ·  Start or Esc for the menu", small.WithCentre(), new Color(.8f, .85f, .78f));
            }

            if (cueT > 0 && started)
            {
                var c = s.fx == "Bailed" ? SkateTheme.Hex("#ffb38a") : lime; c.a = Mathf.Clamp01(cueT * 3);
                Shadowed(new Rect(0, H * .2f, W, 60), cue, big, c);
            }
            if (!string.IsNullOrEmpty(s.line))
                Shadowed(new Rect(0, H - 92, W, 30), s.line + "  ·  " + Mathf.RoundToInt(s.score), mid, ink);
            Shadowed(new Rect(0, H - 54, W, 26),
                usePad ? "A push  ·  left stick carve  ·  right stick flick  ·  Y back to marker  ·  LB + R3 mark  ·  View camera"
                       : "W push  ·  A / D carve  ·  Space ollie  ·  F G T X H flips  ·  P mark  ·  R reset  ·  I J K L look  ·  C camera",
                small.WithCentre(), new Color(.85f, .88f, .82f, .85f));

            if (paused && !helpOpen)
            {
                Panel(new Rect(0, 0, W, H), .55f);
                Shadowed(new Rect(0, H * .2f, W, 60), "Skate Lab", big, ink);
                for (int i = 0; i < MenuItems.Length; i++)
                    Shadowed(new Rect(0, H * .34f + i * 40, W, 36), (i == menuSel ? "›  " : "") + MenuItems[i], mid, i == menuSel ? lime : ink);
                Shadowed(new Rect(0, H * .34f + MenuItems.Length * 40 + 20, W, 30), "Sound " + (soundOn ? "on" : "off") + " (N)  ·  hold Start or press M: back to the Wander cards", small.WithCentre(), new Color(.8f, .85f, .78f));
            }
            if (helpOpen)
            {
                Panel(new Rect(0, 0, W, H), .78f);
                Shadowed(new Rect(W * .06f, H * .12f, W * .42f, H * .76f),
                    "Controller\n\nLeft stick: carve   ·   A or X: push   ·   B: brake\n" +
                    "Right stick: pull down, then flick up to ollie\nDown, then up-right / up-left: kickflip / heelflip\n" +
                    "Hold up, flick down: nollie\nOn a ledge or rail, land square on it to lock a 50-50 grind; flick again to pop out\n" +
                    "Ride up a quarter pipe fast for a lip air; flick at the lip for a trick\n\n" +
                    "Y: back to your marker   ·   LB + click right stick: set the marker   ·   LB + click left stick: back to it\n" +
                    "D-pad: look round   ·   View: chase or side camera\nStart: pause   ·   hold Start: back to Wander", small, ink);
                Shadowed(new Rect(W * .52f, H * .12f, W * .42f, H * .76f),
                    "Keyboard\n\nW: push   ·   A / D: carve   ·   S: brake\n" +
                    "Space: ollie (Shift + Space: nollie)\nF kickflip   ·   G heelflip   ·   T tre flip   ·   X laser flip   ·   H hardflip\n" +
                    "P: set the marker   ·   R: back to it\nI J K L: look round (L looks right, I looks up)   ·   C: chase or side camera\n" +
                    "N: sound   ·   Esc: pause   ·   M: back to Wander\n\n" +
                    "Lines score when you land clean: ollie 50, kickflip and heelflip 100, hardflip 160, tre flip 220, laser flip 240, each grind 180.\n\nA, Enter or Esc to close.", small, ink);
            }
        }
    }

    static class LabGuiExt
    {
        public static GUIStyle WithCentre(this GUIStyle s) => new GUIStyle(s) { alignment = TextAnchor.MiddleCenter };
        public static GUIStyle WithRightAlign(this GUIStyle s) => new GUIStyle(s) { alignment = TextAnchor.UpperRight };
    }
}

using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Elsewhere.Skate
{
    /// <summary>
    /// Controller first (Skate-style "flick it" on the right stick), with a simplified keyboard.
    /// The camera turns on I J K L (or the d-pad), never the mouse. M and holding Start are left free
    /// for Wander's back key. Produces one SkateControls per frame, so the skater never reads devices.
    ///
    /// Keyboard: W/S push and brake, A/D steer (and turn in the air), hold and release Space to ollie
    /// (Shift for a nollie), F kickflip, G heelflip, V shove-it, C 360 flip, X hardflip, Q/E a 180 left
    /// or right, hold Z to grab, I J K L camera, U/O zoom, hold T to spin the Gyre, R drop in again,
    /// Tab swap stance, 1-5 jump to a planet, B board rack, H help, Esc / P pause.
    /// Pad: left stick steers, A push, B brake, right stick flick-it, LB/RB a 180, LT/RT grab, d-pad
    /// left/right camera, d-pad up spin the Gyre, d-pad down recentre, Y drop in again, X stance,
    /// View help, tap Start to pause.
    /// </summary>
    public class SkateInput
    {
        public string lastDevice = "keyboard";
        public bool padConnected;
        // Menu-ish presses, read by SkateGame (not the skater).
        public bool help, pause, room, confirm, back, navLeft, navRight, navUp, navDown, recenter, stanceNav;

        float spaceHeldSince = -1, startHeld = -1;
        bool nl, nr, nu, nd;

        // ---- The right-stick flick reader ---------------------------------------------------------
        // Hold the stick down (tail loaded), then flick it up: ollie. Up-left / up-right: kickflip /
        // heelflip (regular; mirrored for goofy). A half circle through a side to the top: 360 flip (kick
        // side) or hardflip (heel side). Swing to a side and let go: pop shove-it. Hold it up first and
        // flick down for the nollie version. A quick push out from the middle in the air: a late flip.
        string fState = "idle", fLoad; readonly List<string> fPath = new List<string>(); float fLeftAt; bool airPrimed = true;

        static string Region(float x, float y)
        {
            float m = Mathf.Sqrt(x * x + y * y);
            if (m < 0.45f) return "C";
            float a = Mathf.Atan2(y, x) * Mathf.Rad2Deg;   // 0 = right, 90 = up
            if (a >= 67.5f && a < 112.5f) return "U";
            if (a >= 22.5f && a < 67.5f) return "UR";
            if (a >= -22.5f && a < 22.5f) return "R";
            if (a >= -67.5f && a < -22.5f) return "DR";
            if (a >= -112.5f && a < -67.5f) return "D";
            if (a >= -157.5f && a < -112.5f) return "DL";
            if (a >= 112.5f && a < 157.5f) return "UL";
            return "L";
        }

        void ReadFlick(float x, float y, float now, bool grounded, SkateControls s)
        {
            string r = Region(x, y);
            float m = Mathf.Sqrt(x * x + y * y);
            if (fState == "idle")
            {
                if (r == "D" && m > 0.7f) { fState = "loaded"; fLoad = "tail"; fPath.Clear(); fLeftAt = 0; }
                else if (r == "U" && m > 0.7f && grounded) { fState = "loaded"; fLoad = "nose"; fPath.Clear(); fLeftAt = 0; }
                else if (!grounded && m > 0.8f && airPrimed && r != "C" && r != "D")
                {
                    s.events.Add(new SkateInputEvent { type = "flickAir", dir = r });
                    airPrimed = false;
                }
                if (r == "C") airPrimed = true;
                return;
            }
            string home = fLoad == "tail" ? "D" : "U", goal = fLoad == "tail" ? "U" : "D";
            s.crouch = Mathf.Max(s.crouch, fLoad == "tail" ? Mathf.Min(1, m) : 0.6f);
            if (r == home || (fPath.Count == 0 && (r == home + "L" || r == home + "R")))
            {
                fLeftAt = now; fPath.Clear(); return;
            }
            if (r != "C" && (fPath.Count == 0 || fPath[fPath.Count - 1] != r)) fPath.Add(r);
            bool reached = r == goal || r == goal + "L" || r == goal + "R";
            if (reached && m > 0.7f)
            {
                float dt = now - fLeftAt;
                float strength = Mathf.Clamp(1.1f - dt * 1.6f, 0.62f, 1f);
                string side = fPath.Find(p => p == "L" || p == "R");
                string shape = "straight";
                if (side != null) shape = side == "L" ? "circleL" : "circleR";
                else if (r == goal + "L") shape = "flickL";
                else if (r == goal + "R") shape = "flickR";
                s.events.Add(new SkateInputEvent { type = "flickPop", load = fLoad, shape = shape, strength = strength });
                fState = "idle"; airPrimed = false;
                return;
            }
            if (r == "C")
            {
                // Let go after swinging to a side: shove-it. Otherwise cancel.
                string side = fPath.Find(p => p == "L" || p == "R");
                if (side != null) s.events.Add(new SkateInputEvent { type = "flickPop", load = fLoad, shape = side == "L" ? "shoveL" : "shoveR", strength = 0.85f });
                fState = "idle";
            }
            if (fLeftAt > 0 && now - fLeftAt > 0.6f) fState = "idle";
        }

        public SkateControls Poll(float now, bool grounded, bool grinding)
        {
            var s = new SkateControls();
            help = pause = room = confirm = back = navLeft = navRight = navUp = navDown = recenter = stanceNav = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                float K(bool b) => b ? 1f : 0f;
                if (kb.anyKey.wasPressedThisFrame) lastDevice = "keyboard";
                s.steer = K(kb.dKey.isPressed || kb.rightArrowKey.isPressed) - K(kb.aKey.isPressed || kb.leftArrowKey.isPressed);
                s.push = K(kb.wKey.isPressed || kb.upArrowKey.isPressed);
                s.brake = K(kb.sKey.isPressed || kb.downArrowKey.isPressed);
                s.spinAxis = s.steer;
                s.camYaw = K(kb.lKey.isPressed) - K(kb.jKey.isPressed);
                s.camPitch = K(kb.iKey.isPressed) - K(kb.kKey.isPressed);
                s.zoom = K(kb.oKey.isPressed) - K(kb.uKey.isPressed);
                s.warp = kb.tKey.isPressed;
                if (kb.zKey.isPressed) s.grabR = 1;
                bool shift = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                string load = shift ? "nose" : "tail";
                if (kb.spaceKey.isPressed)
                {
                    if (spaceHeldSince < 0) spaceHeldSince = now;
                    s.crouch = Mathf.Min(1, 0.4f + (now - spaceHeldSince) * 2.5f);
                }
                if (kb.spaceKey.wasReleasedThisFrame && spaceHeldSince >= 0)
                {
                    float held = now - spaceHeldSince;
                    s.events.Add(new SkateInputEvent { type = "pop", load = load, strength = Mathf.Clamp(0.6f + held * 1.4f, 0.65f, 1f) });
                }
                if (!kb.spaceKey.isPressed) spaceHeldSince = -1;
                void Trick(bool pressed, string trick) { if (pressed) s.events.Add(new SkateInputEvent { type = "trickKey", trick = trick, load = load }); }
                Trick(kb.fKey.wasPressedThisFrame, "kickflip"); Trick(kb.gKey.wasPressedThisFrame, "heelflip"); Trick(kb.vKey.wasPressedThisFrame, "shove");
                Trick(kb.cKey.wasPressedThisFrame, "treflip"); Trick(kb.xKey.wasPressedThisFrame, "hardflip");
                if (kb.qKey.wasPressedThisFrame) s.events.Add(new SkateInputEvent { type = "spin", spin = -1 });
                if (kb.eKey.wasPressedThisFrame) s.events.Add(new SkateInputEvent { type = "spin", spin = 1 });
                if (kb.rKey.wasPressedThisFrame) s.events.Add(new SkateInputEvent { type = "respawn" });
                if (kb.tabKey.wasPressedThisFrame) s.events.Add(new SkateInputEvent { type = "stance" });
                var digits = new[] { kb.digit1Key, kb.digit2Key, kb.digit3Key, kb.digit4Key, kb.digit5Key };
                for (int i = 0; i < digits.Length; i++) if (digits[i].wasPressedThisFrame) s.events.Add(new SkateInputEvent { type = "planet", planet = i });
                help |= kb.hKey.wasPressedThisFrame;
                pause |= kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame;
                room |= kb.bKey.wasPressedThisFrame;
                confirm |= kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                back |= kb.backspaceKey.wasPressedThisFrame;
                navLeft |= kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame;
                navRight |= kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame;
                navUp |= kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
                navDown |= kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame;
                stanceNav |= kb.qKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame;
            }

            var g = Gamepad.current;
            padConnected = g != null;
            if (g != null)
            {
                float Dz(float v) => Mathf.Abs(v) < 0.18f ? 0 : v;
                Vector2 ls = g.leftStick.ReadValue(), rs = g.rightStick.ReadValue();
                float lx = Dz(ls.x), ly = Dz(ls.y), rx = Dz(rs.x), ry = Dz(rs.y);   // up is positive
                bool active = Mathf.Abs(lx) + Mathf.Abs(ly) + Mathf.Abs(rx) + Mathf.Abs(ry) > 0.3f || g.buttonSouth.isPressed || g.buttonEast.isPressed || g.rightTrigger.ReadValue() > 0.5f;
                if (active) lastDevice = "gamepad";
                if (Mathf.Abs(lx) > Mathf.Abs(s.steer)) { s.steer = lx; s.spinAxis = lx; }
                if (g.buttonSouth.isPressed) s.push = 1;
                float b = g.buttonEast.ReadValue();
                if (b > 0.3f) s.brake = Mathf.Max(s.brake, b);
                s.grabL = Mathf.Max(s.grabL, g.leftTrigger.ReadValue());
                s.grabR = Mathf.Max(s.grabR, g.rightTrigger.ReadValue());
                if (g.dpad.left.isPressed) s.camYaw = -1;
                if (g.dpad.right.isPressed) s.camYaw = 1;
                if (g.dpad.up.isPressed) s.warp = true;
                recenter |= g.dpad.down.wasPressedThisFrame;
                if (g.leftShoulder.wasPressedThisFrame) s.events.Add(new SkateInputEvent { type = "spin", spin = -1 });
                if (g.rightShoulder.wasPressedThisFrame) s.events.Add(new SkateInputEvent { type = "spin", spin = 1 });
                if (g.buttonNorth.wasPressedThisFrame) s.events.Add(new SkateInputEvent { type = "respawn" });
                if (g.buttonWest.wasPressedThisFrame) s.events.Add(new SkateInputEvent { type = "stance" });
                help |= g.selectButton.wasPressedThisFrame;
                confirm |= g.buttonSouth.wasPressedThisFrame;
                back |= g.buttonEast.wasPressedThisFrame;
                stanceNav |= g.leftShoulder.wasPressedThisFrame || g.rightShoulder.wasPressedThisFrame || g.buttonWest.wasPressedThisFrame;
                // A quick tap of Start pauses; holding it is Wander's back key (WanderReturn).
                if (g.startButton.wasPressedThisFrame) startHeld = 0f;
                if (startHeld >= 0f) startHeld += Time.unscaledDeltaTime;
                if (startHeld >= 0f && !g.startButton.isPressed) { if (startHeld < 0.45f) pause = true; startHeld = -1f; }
                // Menu moves from the stick or d-pad, once per push.
                bool r = lx > 0.6f || g.dpad.right.isPressed, l = lx < -0.6f || g.dpad.left.isPressed;
                bool u = ly > 0.6f || g.dpad.up.isPressed, d = ly < -0.6f || g.dpad.down.isPressed;
                navRight |= r && !nr; navLeft |= l && !nl; navUp |= u && !nu; navDown |= d && !nd;
                nr = r; nl = l; nu = u; nd = d;
                // The right stick: flick it.
                ReadFlick(rx, ry, now, grounded, s);
                if (grinding || !grounded)
                {
                    if (Mathf.Sqrt(rx * rx + ry * ry) > 0.6f) s.grindHold = Region(rx, ry);
                }
            }
#endif
            return s;
        }
    }
}

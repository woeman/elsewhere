using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Elsewhere.Car
{
    /// <summary>
    /// Controller first, keyboard fallback, camera on I J K L (never the mouse), as input.js. Nothing is
    /// inverted: A / stick left steers left, L / stick right looks right, I / stick up looks up.
    /// M and holding Start stay free for Wander's back key.
    ///
    /// Pad: RT throttle, LT brake and reverse, left stick steer, A handbrake, right stick look, Y camera,
    /// X back on the road, LB turn the season, RB horn, d-pad up headlights, hold B to look back, View map,
    /// tap Start to pause. Keyboard: W / Up throttle, S / Down brake and reverse, A D / Left Right steer,
    /// Space handbrake, I J K L look, C camera, R back on the road, V season, H horn, F headlights,
    /// hold B look back, Tab map, Esc or G pause, P photo mode, / or F1 help.
    /// In menus: d-pad, stick, arrows or W A S D move; A, Enter or Space choose; B, Esc or Backspace back.
    /// </summary>
    public class CarInput
    {
        public CarControls car;
        public float lookX, lookY;          // +x looks right, +y looks down (K / stick down), as the web
        public bool lookBack, usingPad;
        public bool camera, reset, season, horn, lights, map, pause, photo, help;
        public bool left, right, up, down, ok, back;
        float kbSteer, startHeld = -1;
        bool nl, nr, nu, nd;

        static float JsSign(float v) => v > 0 ? 1 : v < 0 ? -1 : 0;

        public void Poll(float dt)
        {
            car = new CarControls();
            lookX = lookY = 0; lookBack = false;
            camera = reset = season = horn = lights = map = pause = photo = help = false;
            left = right = up = down = ok = back = false;
#if ENABLE_INPUT_SYSTEM
            float ps = 0, pt = 0, pb = 0, plx = 0, ply = 0; bool phb = false, plb = false;
            var g = Gamepad.current;
            if (g != null)
            {
                float Dz(float v, float d) => Mathf.Abs(v) < d ? 0 : (v - Mathf.Sign(v) * d) / (1 - d);
                Vector2 ls = g.leftStick.ReadValue(), rs = g.rightStick.ReadValue();
                ps = Dz(ls.x, 0.12f);
                pt = g.rightTrigger.ReadValue(); pb = g.leftTrigger.ReadValue();
                phb = g.buttonSouth.isPressed;
                plx = Dz(rs.x, 0.15f); ply = -Dz(rs.y, 0.15f);   // stick up = look up, like I
                plb = g.buttonEast.isPressed;
                if (Mathf.Abs(ps) > 0.2f || pt > 0.1f || pb > 0.1f) usingPad = true;
                camera |= g.buttonNorth.wasPressedThisFrame;
                reset |= g.buttonWest.wasPressedThisFrame;
                season |= g.leftShoulder.wasPressedThisFrame;
                horn |= g.rightShoulder.wasPressedThisFrame;
                lights |= g.dpad.up.wasPressedThisFrame;
                map |= g.selectButton.wasPressedThisFrame;
                ok |= g.buttonSouth.wasPressedThisFrame;
                back |= g.buttonEast.wasPressedThisFrame;
                // A quick tap of Start pauses; holding it is Wander's back key (WanderReturn).
                if (g.startButton.wasPressedThisFrame) startHeld = 0f;
                if (startHeld >= 0f) startHeld += Time.unscaledDeltaTime;
                if (startHeld >= 0f && !g.startButton.isPressed) { if (startHeld < 0.4f) pause = true; startHeld = -1f; }
                bool r = ls.x > 0.6f || g.dpad.right.isPressed, l = ls.x < -0.6f || g.dpad.left.isPressed;
                bool u = ls.y > 0.6f || g.dpad.up.isPressed, d = ls.y < -0.6f || g.dpad.down.isPressed;
                right |= r && !nr; left |= l && !nl; up |= u && !nu; down |= d && !nd;
                nr = r; nl = l; nu = u; nd = d;
                if (camera || reset || ok) usingPad = true;
            }
            var kb = Keyboard.current;
            bool kl = false, kr = false, kw = false, ks = false, kspace = false;
            float klx = 0, kly = 0;
            if (kb != null)
            {
                kl = kb.aKey.isPressed || kb.leftArrowKey.isPressed; kr = kb.dKey.isPressed || kb.rightArrowKey.isPressed;
                kw = kb.wKey.isPressed || kb.upArrowKey.isPressed; ks = kb.sKey.isPressed || kb.downArrowKey.isPressed;
                kspace = kb.spaceKey.isPressed;
                klx = (kb.lKey.isPressed ? 1 : 0) - (kb.jKey.isPressed ? 1 : 0);
                kly = (kb.kKey.isPressed ? 1 : 0) - (kb.iKey.isPressed ? 1 : 0);
                if (kb.bKey.isPressed) plb = true;
                camera |= kb.cKey.wasPressedThisFrame;
                reset |= kb.rKey.wasPressedThisFrame;
                season |= kb.vKey.wasPressedThisFrame;
                horn |= kb.hKey.wasPressedThisFrame;
                lights |= kb.fKey.wasPressedThisFrame;
                map |= kb.tabKey.wasPressedThisFrame;
                pause |= kb.escapeKey.wasPressedThisFrame || kb.gKey.wasPressedThisFrame;
                photo |= kb.pKey.wasPressedThisFrame;
                help |= kb.slashKey.wasPressedThisFrame || kb.f1Key.wasPressedThisFrame;
                left |= kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame;
                right |= kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame;
                up |= kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
                down |= kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame;
                ok |= kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                back |= kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame;
                if (kl || kr || kw || ks) usingPad = false;
            }
            // keyboard steering ramps in, and snaps back faster: smooth like a light analog thumb
            float kTarget = (kr ? 1 : 0) - (kl ? 1 : 0);
            float rate = kTarget == 0 || JsSign(kTarget) != JsSign(kbSteer) ? 7 : 3.2f;
            kbSteer += Mathf.Clamp(kTarget - kbSteer, -rate * dt, rate * dt);
            car.analog = Mathf.Abs(ps) > 0.01f && !(kl || kr);
            car.steer = car.analog ? Mathf.Sign(ps) * Mathf.Pow(Mathf.Abs(ps), 1.4f) : kbSteer;
            car.throttle = Mathf.Max(pt, kw ? 1 : 0);
            car.brake = Mathf.Max(pb, ks ? 1 : 0);
            car.handbrake = phb || kspace;
            lookX = plx != 0 ? plx : klx;
            lookY = ply != 0 ? ply : kly;
            lookBack = plb;
#endif
        }
    }
}

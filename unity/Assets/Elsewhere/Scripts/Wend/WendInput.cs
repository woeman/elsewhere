using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Elsewhere
{
    /// <summary>
    /// The Wend's own buttons, on top of WarlockInput (which still gives WASD, Shift, Space, E and the
    /// I J K L camera). Chosen so nothing clashes with the island's keys (C view, V warlock, F portal,
    /// T theme, H home):
    ///   1 / d-pad up: ramp      2 / d-pad down: bowl      3 / right trigger: rolling wave
    ///   In the air: Z kickflip, X heelflip, R 360 flip, U hardflip, O impossible, G ghetto bird,
    ///   P bigspin, N shove-it.  Pad: B kickflip, X heelflip, RB 360 flip, LB hardflip, LT ghetto bird,
    ///   right stick click impossible.
    ///   Y: go for a rove on the next sea (keyboard).  0: accordion on or off (M is the Wander back key).
    /// </summary>
    public static class WendInput
    {
        public static readonly string[] TrickIds = { "kickflip", "heelflip", "treflip", "hardflip", "impossible", "ghettobird", "bigspin", "shuvit" };

        public static bool Ramp, Bowl, Roller, NextSea, Mute;
        /// <summary>Index into TrickIds pressed this frame, or -1.</summary>
        public static int Trick = -1;
        static int polled = -1;

        public static void Poll()
        {
            if (polled == Time.frameCount) return;
            polled = Time.frameCount;
            Ramp = Bowl = Roller = NextSea = Mute = false;
            Trick = -1;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                Ramp |= kb.digit1Key.wasPressedThisFrame;
                Bowl |= kb.digit2Key.wasPressedThisFrame;
                Roller |= kb.digit3Key.wasPressedThisFrame;
                NextSea |= kb.yKey.wasPressedThisFrame;
                Mute |= kb.digit0Key.wasPressedThisFrame;   // M is the Wander back key
                if (kb.zKey.wasPressedThisFrame) Trick = 0;
                else if (kb.xKey.wasPressedThisFrame) Trick = 1;
                else if (kb.rKey.wasPressedThisFrame) Trick = 2;
                else if (kb.uKey.wasPressedThisFrame) Trick = 3;
                else if (kb.oKey.wasPressedThisFrame) Trick = 4;
                else if (kb.gKey.wasPressedThisFrame) Trick = 5;
                else if (kb.pKey.wasPressedThisFrame) Trick = 6;
                else if (kb.nKey.wasPressedThisFrame) Trick = 7;
            }
            var pad = Gamepad.current;
            if (pad != null)
            {
                Ramp |= pad.dpad.up.wasPressedThisFrame;
                Bowl |= pad.dpad.down.wasPressedThisFrame;
                Roller |= pad.rightTrigger.wasPressedThisFrame;
                if (Trick < 0)
                {
                    if (pad.buttonEast.wasPressedThisFrame) Trick = 0;
                    else if (pad.buttonWest.wasPressedThisFrame) Trick = 1;
                    else if (pad.rightShoulder.wasPressedThisFrame) Trick = 2;
                    else if (pad.leftShoulder.wasPressedThisFrame) Trick = 3;
                    else if (pad.rightStickButton.wasPressedThisFrame) Trick = 4;
                    else if (pad.leftTrigger.wasPressedThisFrame) Trick = 5;
                }
            }
#endif
        }
    }
}

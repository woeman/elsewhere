using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Elsewhere
{
    /// <summary>
    /// Reads keyboard, mouse and gamepad each frame (new Input System). One place for every
    /// binding, so the controls list on screen and the code always agree.
    /// </summary>
    public static class WarlockInput
    {
        public static Vector2 Move, Look;
        public static float Zoom;
        public static bool Run, JumpHeld, JumpPressed, Fire, CycleView, CycleTheme, Home, UnlockMouse, ClickedGame;
        /// <summary>F / B toggles wing flight; E / X boards or leaves the spaceship; Q, Ctrl or LB goes down.</summary>
        public static bool FlyToggle, Interact, DownHeld;
        /// <summary>Right click / RB: the character's signature spell. V or d-pad right / left: change warlock. F2: Lite or Detailed models.</summary>
        public static bool Signature, NextCharacter, PrevCharacter, ToggleDetail;
        public static bool UsingPad;
        /// <summary>While a conversation, battle or the journal is open: the game's own controls read as untouched
        /// and these work instead. Up is -1, down is 1; Pick is 1 to 9 for a number key.</summary>
        public static bool Modal;
        public static int MenuY, MenuX, Pick;
        public static bool MenuOk, MenuBack, OpenJournal;

        /// <summary>Degrees a second that I J K L turn the view.</summary>
        public const float KeyLookSpeed = 140f;

        public static readonly string[] Help =
        {
            "Move: WASD / left stick",
            "Look: mouse / I J K L / right stick",
            "Run: Shift / L3",
            "Jump (up to five in a row), hold to glide: Space / A",
            "Fly with the wings: F / B, then Space up, Q or Ctrl down",
            "Board or leave the spaceship: E / X",
            "Practice range: E / X at the rack takes the bow; left click / RT looses",
            "Longship: E / X at the jetty, W/S sail, Shift gale, F portal to another sea, H home",
            "Fireball: left click / RT",
            "Signature spell: right click / RB",
            "Change warlock: V / d-pad left and right",
            "Lite or detailed models: F2",
            "Talk, face a creature, pick things up: E / X",
            "Journal: Tab / View button",
            "Change view: C / R3",
            "Change theme: T / Y",
            "Zoom: scroll / d-pad up and down",
            "Back home: H / Start",
            "Free the mouse: Esc",
            "Music on, low or off: F3",
        };

        public static void Poll()
        {
            Move = Vector2.zero; Look = Vector2.zero; Zoom = 0f;
            Run = JumpHeld = JumpPressed = Fire = CycleView = CycleTheme = Home = UnlockMouse = ClickedGame = false;
            FlyToggle = Interact = DownHeld = false;
            Signature = NextCharacter = PrevCharacter = ToggleDetail = false;
            MenuY = MenuX = Pick = 0;
            MenuOk = MenuBack = OpenJournal = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            if (kb != null)
            {
                float x = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                float y = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
                Move += new Vector2(x, y);
                Run |= kb.leftShiftKey.isPressed;
                JumpHeld |= kb.spaceKey.isPressed;
                JumpPressed |= kb.spaceKey.wasPressedThisFrame;
                CycleView |= kb.cKey.wasPressedThisFrame;
                CycleTheme |= kb.tKey.wasPressedThisFrame;
                Home |= kb.hKey.wasPressedThisFrame;
                UnlockMouse |= kb.escapeKey.wasPressedThisFrame;
                FlyToggle |= kb.fKey.wasPressedThisFrame;
                Interact |= kb.eKey.wasPressedThisFrame;
                DownHeld |= kb.qKey.isPressed || kb.leftCtrlKey.isPressed;
                NextCharacter |= kb.vKey.wasPressedThisFrame;
                ToggleDetail |= kb.f2Key.wasPressedThisFrame;
                OpenJournal |= kb.tabKey.wasPressedThisFrame;
                if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) MenuY = -1;
                if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) MenuY = 1;
                if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) MenuX = -1;
                if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) MenuX = 1;
                MenuOk |= kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                MenuBack |= kb.escapeKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame;
                for (int n = 0; n < 9; n++) if (kb[Key.Digit1 + n].wasPressedThisFrame) Pick = n + 1;
                // Look with I J K L: J and L turn, I looks up, K looks down.
                float lx = (kb.lKey.isPressed ? 1 : 0) - (kb.jKey.isPressed ? 1 : 0);
                float ly = (kb.iKey.isPressed ? 1 : 0) - (kb.kKey.isPressed ? 1 : 0);
                Look += new Vector2(lx, ly) * KeyLookSpeed * Time.deltaTime;
            }
            if (mouse != null)
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Look += mouse.delta.ReadValue() * 0.12f;
                    Fire |= mouse.leftButton.wasPressedThisFrame;
                    Signature |= mouse.rightButton.wasPressedThisFrame;
                }
                else ClickedGame |= mouse.leftButton.wasPressedThisFrame;
                float s = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(s) > 0.01f) Zoom -= Mathf.Sign(s);
            }
            if (pad != null)
            {
                Vector2 ls = pad.leftStick.ReadValue(), rs = pad.rightStick.ReadValue();
                if (ls.sqrMagnitude > 0.02f || rs.sqrMagnitude > 0.02f || pad.buttonSouth.isPressed) UsingPad = true;
                Move += ls;
                Look += rs * 160f * Time.deltaTime;
                Run |= pad.leftStickButton.isPressed;
                JumpHeld |= pad.buttonSouth.isPressed;
                JumpPressed |= pad.buttonSouth.wasPressedThisFrame;
                Fire |= pad.rightTrigger.wasPressedThisFrame;
                CycleView |= pad.rightStickButton.wasPressedThisFrame;
                OpenJournal |= pad.selectButton.wasPressedThisFrame;
                if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame) MenuY = -1;
                if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame) MenuY = 1;
                if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) MenuX = -1;
                if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) MenuX = 1;
                MenuOk |= pad.buttonSouth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame;
                MenuBack |= pad.buttonEast.wasPressedThisFrame;
                CycleTheme |= pad.buttonNorth.wasPressedThisFrame;
                Home |= pad.startButton.wasPressedThisFrame;
                FlyToggle |= pad.buttonEast.wasPressedThisFrame;
                Interact |= pad.buttonWest.wasPressedThisFrame;
                DownHeld |= pad.leftShoulder.isPressed;
                Signature |= pad.rightShoulder.wasPressedThisFrame;
                NextCharacter |= pad.dpad.right.wasPressedThisFrame;
                PrevCharacter |= pad.dpad.left.wasPressedThisFrame;
                if (pad.dpad.up.wasPressedThisFrame) Zoom -= 1f;
                if (pad.dpad.down.wasPressedThisFrame) Zoom += 1f;
            }
#endif
            DemoAutopilot.Apply();   // the recorded tour drives instead of the devices (only with -elsewhereDemo)
            if (Move.sqrMagnitude > 1f) Move.Normalize();
            if (Modal)
            {
                Move = Look = Vector2.zero; Zoom = 0f;
                Run = JumpHeld = JumpPressed = Fire = Signature = CycleView = CycleTheme = Home = UnlockMouse = ClickedGame = false;
                FlyToggle = Interact = DownHeld = NextCharacter = PrevCharacter = ToggleDetail = false;
            }
        }
    }
}

using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Vanth.Flow
{
    /// <summary>
    /// Menu-style input shared by the title menu and the questionnaire: keyboard and gamepad.
    /// Keyboard: W/S/A/D or arrows, Enter/Space to confirm, Escape to go back.
    /// Gamepad: d-pad or left stick (edge-triggered, with repeat while held), South (A / Cross) to confirm,
    /// East (B / Circle) to go back, Start to pause or back out.
    /// Gameplay input is untouched: it still goes through PlayerInputReader.
    /// </summary>
    public static class VanthInput
    {
        public enum Dir { Up, Down, Left, Right }

        const float StickOn = 0.6f, StickOff = 0.35f, RepeatDelay = 0.45f, RepeatRate = 0.16f;
        static int stickFrame = -1;
        static Vector2Int stickDir, stickPressed;
        static float stickHeldSince, stickLastRepeat;

        /// <summary>Tests can inject one confirm/back/direction press, consumed on the next query.</summary>
        public static bool InjectConfirm, InjectBack;
        public static int InjectVertical;

        static void UpdateStick()
        {
            if (stickFrame == Time.frameCount) return;
            stickFrame = Time.frameCount;
            stickPressed = Vector2Int.zero;
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            Vector2 v = pad != null ? pad.leftStick.ReadValue() : Vector2.zero;
            int Axis(float a, int prev) => Mathf.Abs(a) > StickOn ? (int)Mathf.Sign(a) : Mathf.Abs(a) < StickOff ? 0 : prev;
            var d = new Vector2Int(Axis(v.x, stickDir.x), Axis(v.y, stickDir.y));
            float now = Time.unscaledTime;
            if (d != stickDir)
            {
                if (d.x != 0 && d.x != stickDir.x) stickPressed.x = d.x;
                if (d.y != 0 && d.y != stickDir.y) stickPressed.y = d.y;
                stickHeldSince = stickLastRepeat = now;
            }
            else if (d != Vector2Int.zero && now - stickHeldSince > RepeatDelay && now - stickLastRepeat > RepeatRate)
            {
                stickPressed = d; stickLastRepeat = now;
            }
            stickDir = d;
#endif
        }

        public static bool Pressed(Dir dir)
        {
            if (dir == Dir.Up && InjectVertical > 0) { InjectVertical = 0; return true; }
            if (dir == Dir.Down && InjectVertical < 0) { InjectVertical = 0; return true; }
#if ENABLE_INPUT_SYSTEM
            UpdateStick();
            var kb = Keyboard.current; var pad = Gamepad.current;
            switch (dir)
            {
                case Dir.Up: return (kb != null && (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.up.wasPressedThisFrame) || stickPressed.y > 0;
                case Dir.Down: return (kb != null && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.down.wasPressedThisFrame) || stickPressed.y < 0;
                case Dir.Left: return (kb != null && (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.left.wasPressedThisFrame) || stickPressed.x < 0;
                case Dir.Right: return (kb != null && (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.right.wasPressedThisFrame) || stickPressed.x > 0;
            }
#endif
            return false;
        }

        public static bool Confirm()
        {
            if (InjectConfirm) { InjectConfirm = false; return true; }
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current; var pad = Gamepad.current;
            return (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                || (pad != null && pad.buttonSouth.wasPressedThisFrame);
#else
            return false;
#endif
        }

        /// <summary>Held confirm (skipping the introduction).</summary>
        public static bool ConfirmHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current; var pad = Gamepad.current;
            return (kb != null && (kb.spaceKey.isPressed || kb.enterKey.isPressed)) || (pad != null && pad.buttonSouth.isPressed);
#else
            return false;
#endif
        }

        /// <summary>Escape, or Start on a gamepad. With menuBack, East (B / Circle) counts too; it is left out
        /// during play, where the gamepad's face buttons belong to the player.</summary>
        public static bool Back(bool menuBack)
        {
            if (InjectBack) { InjectBack = false; return true; }
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current; var pad = Gamepad.current;
            return (kb != null && kb.escapeKey.wasPressedThisFrame)
                || (pad != null && (pad.startButton.wasPressedThisFrame || (menuBack && pad.buttonEast.wasPressedThisFrame)));
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }
}

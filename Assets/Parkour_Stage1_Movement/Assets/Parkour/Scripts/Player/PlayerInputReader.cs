using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Parkour.Player
{
    /// <summary>
    /// Reads raw keyboard/mouse input once per frame. Contains no gameplay logic.
    /// Works with both the new Input System package and the legacy Input Manager.
    /// Runs before every other player script.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class PlayerInputReader : MonoBehaviour
    {
        [Tooltip("Mouse wheel also jumps (the classic bunny-hop bind).")]
        public bool scrollWheelJumps = true;
        [Tooltip("Run: tap W twice within this many seconds and keep it held. Releasing W ends the run.")]
        [Range(0.1f, 0.6f)] public float runDoubleTapWindow = 0.3f;

        public Vector2 Move { get; private set; }
        /// <summary>Mouse movement this frame, in mouse counts (pixels).</summary>
        public Vector2 LookDelta { get; private set; }
        public bool JumpHeld { get; private set; }
        /// <summary>Body lowered: Shift (slow crouch) or the slide key C (Left Ctrl is kept as a C alias).</summary>
        public bool CrouchHeld { get; private set; }
        /// <summary>The slide key (C or Left Ctrl). Only this key starts a slide; Shift never does.</summary>
        public bool SlideHeld { get; private set; }
        /// <summary>Running: W was double-tapped and is still held.</summary>
        public bool RunHeld { get; private set; }
        public bool EscapePressed { get; private set; }
        public bool ClickPressed { get; private set; }
        public bool ToggleDebugPressed { get; private set; }

        // Latches survive until consumed, so a press is never lost between movement ticks.
        bool jumpLatch;
        bool restartLatch;
        int stationLatch = -1;
        float lastForwardTap = -999f;
        bool running;

        /// <summary>Double-tap W: a second press within the window starts the run; it lasts while W is held.</summary>
        void UpdateRun(bool wDown, bool wHeld)
        {
            float now = Time.unscaledTime;
            if (wDown)
            {
                if (now - lastForwardTap <= runDoubleTapWindow) running = true;
                lastForwardTap = now;
            }
            if (!wHeld) running = false;
            RunHeld = running;
        }

        public bool ConsumeJumpPressed() { bool v = jumpLatch; jumpLatch = false; return v; }
        public bool ConsumeRestart() { bool v = restartLatch; restartLatch = false; return v; }
        /// <summary>Returns 0..8 when number key 1..9 was pressed, otherwise -1.</summary>
        public int ConsumeStation() { int v = stationLatch; stationLatch = -1; return v; }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            ReadInputSystem();
#else
            ReadLegacy();
#endif
        }

#if ENABLE_INPUT_SYSTEM
        void ReadInputSystem()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            Vector2 move = Vector2.zero;
            bool jumpHeld = false, crouch = false, slide = false, wDown = false, wHeld = false;
            EscapePressed = ClickPressed = ToggleDebugPressed = false;

            if (kb != null)
            {
                move.x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                move.y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                jumpHeld = kb.spaceKey.isPressed;
                if (kb.spaceKey.wasPressedThisFrame) jumpLatch = true;
                wHeld = kb.wKey.isPressed;
                wDown = kb.wKey.wasPressedThisFrame;
                slide = kb.cKey.isPressed || kb.leftCtrlKey.isPressed;
                crouch = slide || kb.leftShiftKey.isPressed;
                if (kb.rKey.wasPressedThisFrame) restartLatch = true;
                EscapePressed = kb.escapeKey.wasPressedThisFrame;
                ToggleDebugPressed = kb.f1Key.wasPressedThisFrame;
                for (int i = 0; i < 9; i++)
                    if (kb[Key.Digit1 + i].wasPressedThisFrame) stationLatch = i;
            }

            if (mouse != null)
            {
                LookDelta = mouse.delta.ReadValue();
                ClickPressed = mouse.leftButton.wasPressedThisFrame;
                if (scrollWheelJumps && Mathf.Abs(mouse.scroll.ReadValue().y) > 0.01f)
                {
                    jumpLatch = true;
                    jumpHeld = true;
                }
            }
            else
            {
                LookDelta = Vector2.zero;
            }

            Move = move;
            JumpHeld = jumpHeld;
            CrouchHeld = crouch;
            SlideHeld = slide;
            UpdateRun(wDown, wHeld);
        }
#else
        void ReadLegacy()
        {
            Vector2 move;
            move.x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            move.y = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            Move = move;

            // Legacy "Mouse X/Y" axes are pixels * 0.1 by default; scale back to counts.
            LookDelta = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;

            bool jumpHeld = Input.GetKey(KeyCode.Space);
            if (Input.GetKeyDown(KeyCode.Space)) jumpLatch = true;
            if (scrollWheelJumps && Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f)
            {
                jumpLatch = true;
                jumpHeld = true;
            }
            JumpHeld = jumpHeld;

            SlideHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
            CrouchHeld = SlideHeld || Input.GetKey(KeyCode.LeftShift);
            UpdateRun(Input.GetKeyDown(KeyCode.W), Input.GetKey(KeyCode.W));
            if (Input.GetKeyDown(KeyCode.R)) restartLatch = true;
            EscapePressed = Input.GetKeyDown(KeyCode.Escape);
            ClickPressed = Input.GetMouseButtonDown(0);
            ToggleDebugPressed = Input.GetKeyDown(KeyCode.F1);
            for (int i = 0; i < 9; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) stationLatch = i;
        }
#endif
    }
}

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

        public Vector2 Move { get; private set; }
        /// <summary>Mouse movement this frame, in mouse counts (pixels).</summary>
        public Vector2 LookDelta { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool CrouchHeld { get; private set; }
        public bool EscapePressed { get; private set; }
        public bool ClickPressed { get; private set; }
        public bool ToggleDebugPressed { get; private set; }

        // Latches survive until consumed, so a press is never lost between movement ticks.
        bool jumpLatch;
        bool restartLatch;
        int stationLatch = -1;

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
            bool jumpHeld = false, crouch = false;
            EscapePressed = ClickPressed = ToggleDebugPressed = false;

            if (kb != null)
            {
                move.x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                move.y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                jumpHeld = kb.spaceKey.isPressed;
                if (kb.spaceKey.wasPressedThisFrame) jumpLatch = true;
                crouch = kb.leftCtrlKey.isPressed || kb.cKey.isPressed || kb.leftShiftKey.isPressed;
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

            CrouchHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftShift);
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

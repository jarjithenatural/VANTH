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
#if ENABLE_INPUT_SYSTEM
        [Tooltip("The run key until the player picks one in Settings (saved there; this is only the default). " +
                 "Left Shift is the slow crouch: binding run to it moves crouch to C / Left Ctrl only.")]
        public Key defaultRunKey = Key.LeftAlt;
#endif
        [Tooltip("Toggle-to-run ends after this long without any movement key held (seconds).")]
        [Range(0.1f, 2f)] public float runToggleStopAfter = 0.35f;

        // ------------------------------------------------------------------ run settings (saved, shared)
        /// <summary>Hold: run while the run key is held. Toggle: press once to run, again (or stop moving) to walk.</summary>
        public enum RunMode { Hold = 0, Toggle = 1 }
        const string RunKeyPref = "VANTH.Settings.RunKey", RunModePref = "VANTH.Settings.RunMode", DoubleTapPref = "VANTH.Settings.RunDoubleTap";
        static bool runLoaded;
        static int runKey, defaultKey = -1;
        static RunMode runMode;
        static bool doubleTapRun = true;
        /// <summary>Raised when the run key, mode or double-tap setting changes.</summary>
        public static event System.Action RunSettingsChanged;

        static void LoadRun()
        {
            if (runLoaded) return;
            runLoaded = true;
            runKey = PlayerPrefs.GetInt(RunKeyPref, defaultKey >= 0 ? defaultKey : DefaultRunKeyCode);
            runMode = (RunMode)Mathf.Clamp(PlayerPrefs.GetInt(RunModePref, (int)RunMode.Hold), 0, 1);
            doubleTapRun = PlayerPrefs.GetInt(DoubleTapPref, 1) != 0;
        }

#if ENABLE_INPUT_SYSTEM
        const int DefaultRunKeyCode = (int)Key.LeftAlt;
        /// <summary>The run key (Input System Key; Key.None = no run key, double-tap only).</summary>
        public static Key RunKey { get { LoadRun(); return (Key)runKey; } }
        /// <summary>Keys that already do something in play and cannot be the run key. Left Shift is allowed (see defaultRunKey).</summary>
        public static bool IsReservedKey(Key k) =>
            k == Key.W || k == Key.A || k == Key.S || k == Key.D || k == Key.Space || k == Key.C || k == Key.LeftCtrl ||
            k == Key.E || k == Key.R || k == Key.Escape || k == Key.F1 || k == Key.Enter || k == Key.NumpadEnter ||
            (k >= Key.Digit1 && k <= Key.Digit9) || k == Key.None;
        /// <summary>Bind run to a key (refused, returning false, for keys that already do something).</summary>
        public static bool SetRunKey(Key k)
        {
            if (IsReservedKey(k)) return false;
            LoadRun(); runKey = (int)k; PlayerPrefs.SetInt(RunKeyPref, runKey); PlayerPrefs.Save();
            RunSettingsChanged?.Invoke();
            return true;
        }
#else
        const int DefaultRunKeyCode = 0;
#endif
        public static RunMode CurrentRunMode { get { LoadRun(); return runMode; } }
        public static void SetRunMode(RunMode m)
        {
            LoadRun(); runMode = m; PlayerPrefs.SetInt(RunModePref, (int)m); PlayerPrefs.Save();
            RunSettingsChanged?.Invoke();
        }
        /// <summary>Double-tap-and-hold W also runs (the original way; on unless the player turns it off).</summary>
        public static bool DoubleTapRun { get { LoadRun(); return doubleTapRun; } }
        public static void SetDoubleTapRun(bool on)
        {
            LoadRun(); doubleTapRun = on; PlayerPrefs.SetInt(DoubleTapPref, on ? 1 : 0); PlayerPrefs.Save();
            RunSettingsChanged?.Invoke();
        }
        /// <summary>Forget the cached settings (after PlayerPrefs were changed outside, e.g. restored by a test).</summary>
        public static void ReloadRunSettings() { runLoaded = false; LoadRun(); RunSettingsChanged?.Invoke(); }

        public Vector2 Move { get; private set; }
        /// <summary>Mouse movement this frame, in mouse counts (pixels).</summary>
        public Vector2 LookDelta { get; private set; }
        public bool JumpHeld { get; private set; }
        /// <summary>Body lowered: Shift (slow crouch) or the slide key C (Left Ctrl is kept as a C alias).</summary>
        public bool CrouchHeld { get; private set; }
        /// <summary>The slide key (C or Left Ctrl). Only this key starts a slide; Shift never does.</summary>
        public bool SlideHeld { get; private set; }
        /// <summary>
        /// Running: the run key is held (Hold) or toggled on (Toggle) while moving forward, or W was double-tapped and
        /// is still held (when double-tap is on). Only the input: the movement decides what running does.
        /// </summary>
        public bool RunHeld { get; private set; }
        public bool EscapePressed { get; private set; }
        public bool ClickPressed { get; private set; }
        public bool ToggleDebugPressed { get; private set; }

        // Latches survive until consumed, so a press is never lost between movement ticks.
        bool jumpLatch;
        bool restartLatch;
        int stationLatch = -1;
        float lastForwardTap = -999f;
        bool running;            // double-tap run (lasts while W is held)
        bool runToggled, movedSinceToggle;         // toggle-to-run latch; whether you have moved since switching it on
        float movedLast = -999f; // last time any movement key was held (toggle ends after a stop)

        void Awake()
        {
#if ENABLE_INPUT_SYSTEM
            // The inspector default applies only until the player has chosen a key (the saved choice wins).
            if (defaultKey < 0) { defaultKey = (int)defaultRunKey; if (!PlayerPrefs.HasKey(RunKeyPref)) runLoaded = false; }
#endif
            LoadRun();
        }

        void OnDisable() { running = false; runToggled = false; }

        /// <summary>
        /// Double-tap W (if on): a second press within the window starts the run; it lasts while W is held.
        /// Run key: Hold runs while it is held; Toggle flips on each press and ends when the player stops moving.
        /// Either way the key only runs while moving forward, as double-tap W always did.
        /// </summary>
        void UpdateRun(bool wDown, bool wHeld, bool keyDown, bool keyHeld, Vector2 move)
        {
            float now = Time.unscaledTime;
            if (DoubleTapRun)
            {
                if (wDown)
                {
                    if (now - lastForwardTap <= runDoubleTapWindow) running = true;
                    lastForwardTap = now;
                }
                if (!wHeld) running = false;
            }
            else running = false;

            if (move.sqrMagnitude > 0.01f) { movedLast = now; movedSinceToggle = true; }
            bool keyRun;
            if (CurrentRunMode == RunMode.Toggle)
            {
                if (keyDown) { runToggled = !runToggled; movedSinceToggle = move.sqrMagnitude > 0.01f; }
                if (movedSinceToggle && now - movedLast > runToggleStopAfter) runToggled = false;   // ends when you stop, not before you start
                keyRun = runToggled;
            }
            else { runToggled = false; keyRun = keyHeld; }

            RunHeld = running || (keyRun && move.y > 0.01f);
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
            bool jumpHeld = false, crouch = false, slide = false, wDown = false, wHeld = false, runDown = false, runHeld = false;
            EscapePressed = ClickPressed = ToggleDebugPressed = false;
            Key rk = RunKey;

            if (kb != null)
            {
                move.x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                move.y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                jumpHeld = kb.spaceKey.isPressed;
                if (kb.spaceKey.wasPressedThisFrame) jumpLatch = true;
                wHeld = kb.wKey.isPressed;
                wDown = kb.wKey.wasPressedThisFrame;
                slide = kb.cKey.isPressed || kb.leftCtrlKey.isPressed;
                // Left Shift is the slow crouch, unless the player made it the run key.
                crouch = slide || (kb.leftShiftKey.isPressed && rk != Key.LeftShift);
                if (rk != Key.None && (int)rk - 1 < kb.allKeys.Count)
                {
                    var rc = kb[rk];
                    runHeld = rc.isPressed; runDown = rc.wasPressedThisFrame;
                }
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
            UpdateRun(wDown, wHeld, runDown, runHeld, move);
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
            // Legacy input: no rebinding (the project uses the Input System); Left Alt is the run key.
            UpdateRun(Input.GetKeyDown(KeyCode.W), Input.GetKey(KeyCode.W), Input.GetKeyDown(KeyCode.LeftAlt), Input.GetKey(KeyCode.LeftAlt), move);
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

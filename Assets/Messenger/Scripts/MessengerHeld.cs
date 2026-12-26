using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Vanth.Carry;
using Vanth.Citadel;
using Vanth.Flow;
using Vanth.PostArtifact;

namespace Vanth.Messaging
{
    /// <summary>
    /// The device in the hand. Right mouse button: up to the eye and down again. While it is up the player can still walk and look; arrow
    /// keys or mouse wheel choose one of the three answers, Enter or the left mouse button sends it. Tab: write something. The number keys
    /// belong to the slots at all times.
    /// </summary>
    public class MessengerHeld : HeldItem
    {
        public MessengerDevice device;
        [Tooltip("The glove. Shape 0: the thumb lifted.")] public SkinnedMeshRenderer hand;
        [Header("Held up to read")] public Vector3 readAt = new Vector3(0.016f, -0.034f, 0.128f); public Vector3 readTurn = new Vector3(12f, 3f, 0f);
        public float openTime = 0.38f;
        public const int Longest = 46;

        public bool Open { get; private set; }
        public bool Composing { get; private set; }
        public override bool Busy => Composing;
        /// <summary>For tests: what the next frame should take as pressed.</summary>
        public static bool SimulateOpen, SimulateSend, SimulateWrite; public static int SimulateMove; public static string SimulateText;

        float near, tap, hint = -99f; Interactor world; bool wheel, held; string draft = ""; GUIStyle small; float styledFor = -1f; bool firstLook = true; int seen;

        protected override void OnEnable()
        {
            base.OnEnable(); near = 0f; tap = 0f; if (Keyboard.current != null) Keyboard.current.onTextInput += Letter;
            var m = Messenger.Instance; if (m) m.SoundsFrom(device.transform, false);
            // picked up while it calls: it comes straight to the eye
            if (firstLook) { firstLook = false; if (m && m.Unread > 0 && m.Log.Count <= 1) wantOpen = true; }
        }
        bool wantOpen;
        void OnDisable() { if (Keyboard.current != null) Keyboard.current.onTextInput -= Letter; Close(); var m = Messenger.Instance; if (m && Owner && Owner.Eye) m.SoundsFrom(Owner.Player.transform, true); }

        void Update()
        {
            var m = Messenger.Instance; if (!m) return; bool playing = Inventory.Playing;
            if (!playing || !Up) { if (Composing) EndWriting(playing); if (!Up) Close(); Clear(); return; }
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (!Composing && (SimulateOpen || wantOpen && Height > 0.5f || mouse != null && mouse.rightButton.wasPressedThisFrame)) { wantOpen = false; if (Open) Close(); else OpenUp(); }
            if (Open)
            {
                if (Composing) Writing(m, kb); else Choosing(m, kb, mouse);
            }
            Clear(); tap = Mathf.MoveTowards(tap, 0f, Time.deltaTime / 0.17f); if (hand) hand.SetBlendShapeWeight(0, 100f * Mathf.Sin(tap * Mathf.PI));
            device.open = Open; device.composing = Composing; device.draft = draft; if (m.Log.Count != seen) { seen = m.Log.Count; hint = Time.unscaledTime; }
        }
        static void Clear() { SimulateOpen = SimulateSend = SimulateWrite = false; SimulateMove = 0; SimulateText = null; }

        void OpenUp()
        {
            if (Open) return; Open = true; hint = Time.unscaledTime; Messenger.Instance.Read(true); Messenger.Instance.Tap(Messenger.Instance.Settings.key, 0.5f, 0.9f); device.choice = 0;
            world = Owner.Eye.GetComponent<Interactor>(); if (world) { held = world.enabled; world.enabled = false; }      // a click now belongs to the device, not to a lever behind it
            if (Owner.Reader) { wheel = Owner.Reader.scrollWheelJumps; Owner.Reader.scrollWheelJumps = false; }
        }

        void Close()
        {
            if (Composing) EndWriting(true); if (!Open) return; Open = false; device.open = false; if (Messenger.Instance) Messenger.Instance.Read(false); if (world) world.enabled = held; world = null; if (Owner && Owner.Reader) Owner.Reader.scrollWheelJumps = wheel;
        }

        void Choosing(Messenger m, Keyboard kb, Mouse mouse)
        {
            if (SimulateWrite || kb != null && kb.tabKey.wasPressedThisFrame) { BeginWriting(); return; }
            if (!device.Asking) return; int move = SimulateMove; if (kb != null) { if (kb.upArrowKey.wasPressedThisFrame) move--; if (kb.downArrowKey.wasPressedThisFrame) move++; } if (mouse != null) { float w = mouse.scroll.ReadValue().y; if (Mathf.Abs(w) > 0.01f && Time.unscaledTime > wheelFree) { move -= (int)Mathf.Sign(w); wheelFree = Time.unscaledTime + 0.07f; } }
            if (move != 0) { device.choice = ((device.choice + move) % 3 + 3) % 3; m.Tap(m.Settings.key, 0.35f, 1.15f); hint = Time.unscaledTime; }
            if (SimulateSend || kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) || mouse != null && mouse.leftButton.wasPressedThisFrame) { device.Press(device.choice); tap = 1f; m.Answer(device.choice); device.choice = 0; }
        }
        float wheelFree;

        // ---- writing
        /// <summary>Only when standing: walking keys are letters now. Player, view and input rest until the line is sent or given up.</summary>
        void BeginWriting()
        {
            if (!Owner.Player.IsGrounded || Owner.Player.HorizontalSpeed > 0.5f) return; Composing = true; draft = ""; if (Owner.Reader) Owner.Reader.enabled = false; Owner.Look.enabled = false; Owner.Player.enabled = false; hint = Time.unscaledTime;
        }
        void EndWriting(bool giveBack)
        {
            Composing = false; draft = ""; device.draft = ""; device.composing = false; if (!Owner || !Owner.Player) return; Owner.Player.enabled = true; if (!giveBack) return;      // paused: the menu gives the rest back when it closes
            if (Owner.Reader) { Owner.Reader.enabled = true; Owner.Reader.ConsumeStation(); } Owner.Look.enabled = true;
        }

        void Writing(Messenger m, Keyboard kb)
        {
            if (SimulateText != null) foreach (char c in SimulateText) Letter(c);
            if (kb != null && kb.backspaceKey.wasPressedThisFrame && draft.Length > 0) { draft = draft.Substring(0, draft.Length - 1); m.Tap(m.Settings.key, 0.3f, 1f); }
            if (SimulateWrite || kb != null && kb.tabKey.wasPressedThisFrame) { EndWriting(true); return; }
            if (SimulateSend || kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) { if (draft.Trim().Length > 0) { device.Press(3); tap = 1f; m.Write(draft); } EndWriting(true); }
        }

        /// <summary>The keyboard of the device has letters and a few signs, no digits: the number keys stay with the slots.</summary>
        void Letter(char c)
        {
            if (!Composing || draft.Length >= Longest || char.IsDigit(c) || !DotScreen.Knows(c) || draft.Length == 0 && c == ' ') return; draft += c; if (Messenger.Instance) Messenger.Instance.Tap(Messenger.Instance.Settings.key, 0.28f, 1f + 0.06f * Mathf.Sin(c * 7f));
        }

        // ---- how it is held
        protected override void Pose(out Vector3 at, out Quaternion turn, out float calm)
        {
            near = Mathf.MoveTowards(near, Open ? 1f : 0f, Time.deltaTime / openTime); float k = near * near * (3f - 2f * near); at = Vector3.Lerp(carryAt, readAt, k) + new Vector3(0f, -0.018f, 0f) * Mathf.Sin(k * Mathf.PI); turn = Quaternion.Slerp(Quaternion.Euler(carryTurn), Quaternion.Euler(readTurn), k); calm = Mathf.Lerp(1f, 0.16f, k);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !Inventory.Playing || !Up) return; var m = Messenger.Instance; if (!m) return; bool ka = Loc.IsGeorgian; string T(string k) { var w = PostArtifactText.Verb(k); return ka ? w : w.ToUpperInvariant(); }
            var lines = new System.Collections.Generic.List<string>(); float a = 0.8f; void L(string what, string key) => lines.Add(T(what) + "   ·   " + key);
            if (!Open) { if (m.Unread == 0) return; L("msg.read", T("msg.rmb")); }
            else
            {
                if (Composing) { L("msg.send", "ENTER"); L("msg.back", "TAB"); } else { if (device.Asking) { L("msg.choose", "↑ ↓"); L("msg.send", "ENTER"); } L("msg.write", "TAB"); L("msg.lower", T("msg.rmb")); }
                a = 0.7f * Mathf.Clamp01((hint + 9f - Time.unscaledTime) / 1.5f) * Mathf.Clamp01(near * 2f - 1f);
            }
            if (a <= 0.003f) return; float w = Screen.width, h = Screen.height, u = h / 1080f; if (small == null || !Mathf.Approximately(styledFor, u)) { styledFor = u; small = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * u), alignment = TextAnchor.MiddleLeft }; } small.font = VanthType.Get(VanthType.Kind.Display);
            // beside the device, never on it: small words above the place of the slots
            var old = GUI.color; GUI.depth = -59; for (int i = 0; i < lines.Count; i++)
            {
                var r = new Rect(48f * u, h - (152f + (lines.Count - 1 - i) * 26f) * u, 420f * u, 24f * u); GUI.color = new Color(0f, 0f, 0f, a * 0.7f); GUI.Label(new Rect(r.x + 1.5f * u, r.y + 1.5f * u, r.width, r.height), lines[i], small); GUI.color = new Color(0.86f, 0.88f, 0.9f, a); GUI.Label(r, lines[i], small);
            }
            GUI.color = old;
        }
    }
}

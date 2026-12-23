using UnityEngine;
using Parkour.Player;
using Vanth.Citadel;

namespace Vanth.Threshold
{
    /// <summary>
    /// On the player's camera: holds one loose piece of iron low in the left of the view, and throws it where you look
    /// (E or the left button, when nothing else is under your eye). Stronger throw when you are not crouching.
    /// </summary>
    public class ThrowHand : MonoBehaviour
    {
        public static ThrowHand Instance { get; private set; }
        public Throwable Held { get; private set; }
        public int Throws { get; private set; }
        [Tooltip("Throw speed (m/s); crouching throws softer.")]
        public float throwSpeed = 15f, crouchThrowSpeed = 9f;
        public Transform hand;
        Interactor interactor; PlayerMovement pm; int heldFrame;
        /// <summary>For tests: throw on the next frame.</summary>
        public static bool SimulateThrow;

        void OnEnable() { Instance = this; }
        void OnDisable() { if (Instance == this) Instance = null; }

        void Start()
        {
            interactor = GetComponent<Interactor>();
            pm = GetComponentInParent<PlayerMovement>();
            if (hand == null)
            {
                hand = new GameObject("ThrowHand_Anchor").transform; hand.SetParent(transform, false);
                hand.localPosition = new Vector3(-0.26f, -0.28f, 0.5f);
            }
        }

        public void Hold(Throwable t) { Held = t; heldFrame = Time.frameCount; t.PickedUp(hand); }

        void Update()
        {
            if (Held == null) return;
            // carried: a slight sway with the walk
            hand.localPosition = new Vector3(-0.26f, -0.28f + Mathf.Sin(Time.time * 5f) * 0.005f * (pm ? Mathf.Clamp01(pm.HorizontalSpeed / 6f) : 0f), 0.5f);
            if (HideProp.Occupied != null) return;
            if (Time.frameCount <= heldFrame + 1) return;
            if (interactor && interactor.Focus != null && !SimulateThrow) return;
            if (!Pressed() && !SimulateThrow) return;
            SimulateThrow = false;
            var t = Held; Held = null; Throws++;
            bool soft = pm && pm.IsCrouching;
            Vector3 v = transform.forward * (soft ? crouchThrowSpeed : throwSpeed) + Vector3.up * 2.2f + (pm ? pm.Velocity * 0.5f : Vector3.zero);
            t.transform.position = transform.position + transform.forward * 0.45f - transform.up * 0.1f;
            t.Thrown(v, Random.insideUnitSphere * 14f);
        }

        static bool Pressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current; var m = UnityEngine.InputSystem.Mouse.current;
            return (kb != null && kb.eKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0);
#endif
        }

        void OnGUI()
        {
            if (Held == null || HideProp.Occupied != null) return;
            var st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(Screen.height / 56f) };
            var c = GUI.color; GUI.color = new Color(0.86f, 0.88f, 0.9f, 0.45f);
            GUI.Label(new Rect(0, Screen.height * 0.9f, Screen.width, 30), "E   " + Vanth.Flow.Loc.T("act.throw"), st);
            GUI.color = c;
        }
    }
}

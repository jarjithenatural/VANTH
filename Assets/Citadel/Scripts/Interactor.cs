using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Vanth.Flow;

namespace Vanth.Citadel
{
    /// <summary>
    /// Lives on the player camera. Finds the Interactable being looked at (in reach, near the centre of view,
    /// not hidden behind stone) and uses it on E, the left mouse button or the gamepad's west button (X / Square).
    /// It adds input without touching the movement controller's own input reader.
    /// </summary>
    public class Interactor : MonoBehaviour
    {
        public Camera cam;
        [Tooltip("Widest angle (degrees) from the centre of view at which something can be used.")]
        public float maxAngle = 24f;

        public Interactable Focus { get; private set; }
        /// <summary>For tests: interact on the next frame as if the key were pressed.</summary>
        public static bool SimulatePress;

        void Update()
        {
            Focus = null;
            var flow = GameFlow.Instance;
            if (flow != null && flow.Current != GameFlow.State.Playing) return;
            if (cam == null) cam = GetComponent<Camera>();
            if (cam == null) return;

            Vector3 eye = cam.transform.position, fwd = cam.transform.forward;
            float best = float.MaxValue;
            foreach (var it in Interactable.All)
            {
                if (it == null || !it.isActiveAndEnabled) continue;
                Vector3 to = it.FocusPoint - eye;
                float d = to.magnitude;
                if (d > it.reach || d < 0.01f) continue;
                float ang = Vector3.Angle(fwd, to);
                // Close up, a large surface fills the view: allow a wider angle.
                float allowed = Mathf.Lerp(maxAngle * 1.8f, maxAngle, Mathf.Clamp01(d / it.reach));
                if (ang > allowed) continue;
                if (!it.CanInteract(eye)) continue;
                if (Physics.Raycast(eye, to / d, out var hit, d - 0.25f, ~0, QueryTriggerInteraction.Ignore)
                    && !hit.collider.transform.IsChildOf(it.transform) && hit.collider.GetComponentInParent<Interactable>() != it)
                    continue; // something stands in the way
                float score = ang + d * 2f;
                if (score < best) { best = score; Focus = it; }
            }

            if (Focus != null && (Pressed() || SimulatePress))
            {
                SimulatePress = false;
                Focus.Interact();
            }
            SimulatePress = false;
        }

        static bool Pressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current; var mouse = Mouse.current; var pad = Gamepad.current;
            return (kb != null && kb.eKey.wasPressedThisFrame)
                || (mouse != null && mouse.leftButton.wasPressedThisFrame)
                || (pad != null && pad.buttonWest.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0);
#endif
        }
    }
}

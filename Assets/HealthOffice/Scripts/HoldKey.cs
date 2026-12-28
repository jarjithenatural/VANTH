using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Vanth.Health
{
    /// <summary>Is the key of the hand still held down? The same keys as in Interactor: E, the left mouse button, the gamepad's west button.</summary>
    public static class HoldKey
    {
        /// <summary>For tests: as if the key were held.</summary>
        public static bool Simulate;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => Simulate = false;
        public static bool Down
        {
            get
            {
                if (Simulate) return true;
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current; var mouse = Mouse.current; var pad = Gamepad.current; return kb != null && kb.eKey.isPressed || mouse != null && mouse.leftButton.isPressed || pad != null && pad.buttonWest.isPressed;
#else
                return Input.GetKey(KeyCode.E) || Input.GetMouseButton(0);
#endif
            }
        }
    }
}

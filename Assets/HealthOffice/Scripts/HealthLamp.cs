using UnityEngine;

namespace Vanth.Health
{
    /// <summary>One lamp of the building. Its light is baked; HealthLamps dims it together with everything it falls on.</summary>
    public class HealthLamp : MonoBehaviour
    {
        public int room, wing; [Tooltip("How much of the light in its room comes from it.")] public float power = 1f;
        [Tooltip("What glows.")] public Renderer face; public int slot; [ColorUsage(false, true)] public Color glow = Color.white;
        [Tooltip("Broken from the start.")] public bool dead; [Tooltip("Flickers now and then.")] public bool sick;
        /// <summary>0 dark to 1 as it was baked.</summary>
        public float Level { get; internal set; } = 1f;
        /// <summary>It went out during the game.</summary>
        public bool Killed { get; internal set; }
        internal float dip = 1f, dipBack, next; internal int blinks; internal float shown = -1f;
    }
}

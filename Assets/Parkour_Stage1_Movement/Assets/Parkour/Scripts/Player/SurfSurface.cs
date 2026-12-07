using UnityEngine;

namespace Parkour.Player
{
    /// <summary>
    /// Marks geometry as a designated surf surface (VANTH's floating triangular fins).
    /// While the player rides a steep face of this object:
    ///  - gravity is reduced (gravityScale), so the rider holds a line instead of sliding off the bottom,
    ///  - speed builds along the direction of travel (acceleration, up to boostMaxSpeed),
    ///  - air steering is stronger (MovementSettings.surfAirSpeedCap),
    ///  - contact is kept through tiny gaps (MovementSettings.surfContactGrace / surfStickDistance).
    /// Normal gravity and movement resume the moment the player leaves the surface.
    /// Any steep slope without this component is still surfable, with plain Source rules.
    /// </summary>
    [DisallowMultipleComponent]
    public class SurfSurface : MonoBehaviour
    {
        [Tooltip("Multiplier for the part of gravity that pulls you DOWN the face (1 = normal). " +
                 "The part pressing you into the face is never reduced, so grip is kept.")]
        [Range(0.1f, 1f)] public float gravityScale = 0.5f;
        [Tooltip("Extra pull toward the face (m/s²) while riding: keeps you on curved fins at high speed.")]
        public float adhesion = 18f;
        [Tooltip("Speed gained per second along the direction of travel while riding.")]
        public float acceleration = 5f;
        [Tooltip("The surf boost stops adding speed above this (m/s). Gravity can still take you faster.")]
        public float boostMaxSpeed = 32f;
    }
}

using UnityEngine;

namespace Vanth.Threshold
{
    /// <summary>
    /// How a surface carries sound when walked or landed on: stone is dull (1), iron grating and hollow plates
    /// ring out (about 2). Put on the collider's object.
    /// </summary>
    public class SurfaceAcoustics : MonoBehaviour
    {
        [Range(0.3f, 3f)] public float loudness = 2f;
        [Tooltip("Hollow: footsteps here ring (metal plate sound rather than stone).")]
        public bool hollow = true;
    }
}

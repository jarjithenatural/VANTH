using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vanth.Threshold
{
    /// <summary>What made a sound (for tests and for how a listener weighs it).</summary>
    public enum NoiseKind { Step, Jump, Land, Slide, Interact, Object, Ambient }

    /// <summary>
    /// A sound made in the world: where, and how far it carries (metres of open space at which it fades to
    /// nothing). Listeners measure distance along the maze itself (corridors, not straight through stone).
    /// </summary>
    public struct NoiseEvent
    {
        public Vector3 position;
        public float radius;
        public NoiseKind kind;
        public bool byPlayer;
        public float time;
    }

    /// <summary>The sound bus: anything audible calls Emit; listeners (the stalker) subscribe.</summary>
    public static class Noise
    {
        public static event Action<NoiseEvent> Emitted;
        /// <summary>The last few events, for tests and the debug readout.</summary>
        public static readonly List<NoiseEvent> Recent = new List<NoiseEvent>();

        public static void Emit(Vector3 position, float radius, NoiseKind kind, bool byPlayer)
        {
            if (radius <= 0.05f) return;
            var e = new NoiseEvent { position = position, radius = radius, kind = kind, byPlayer = byPlayer, time = Time.time };
            Recent.Add(e);
            if (Recent.Count > 32) Recent.RemoveAt(0);
            Emitted?.Invoke(e);
        }

        public static void Reset() { Recent.Clear(); }
    }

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

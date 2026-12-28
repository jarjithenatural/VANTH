using System;
using UnityEngine;

namespace Vanth.TheDouble
{
    /// <summary>A quantity that rises while somebody works and falls again when nobody does: the height of a door, the glow of a lamp.</summary>
    [Serializable]
    public class WorkValue
    {
        [Tooltip("Per second.")] public float rise = 1f, fall = 1f; [Tooltip("Seconds it stays before it begins to fall.")] public float hang; public float most = 1f;
        public float Value { get; private set; }
        float idle;
        /// <summary>Returns by how much it has changed. It never falls below the floor.</summary>
        public float Step(bool worked, float dt, float floor = 0f)
        {
            float was = Value; if (worked) { idle = 0f; Value = Mathf.Min(most, Value + rise * dt); } else { idle += dt; if (idle > hang && Value > floor) Value = Mathf.Max(floor, Value - fall * dt); } return Value - was;
        }
        /// <summary>What will be left in so many seconds if nobody works from now on.</summary>
        public float In(float seconds) => Mathf.Max(0f, Value - Mathf.Max(0f, seconds - Mathf.Max(0f, hang - idle)) * fall);
        public void Set(float v) { Value = v; idle = 0f; }
    }
}

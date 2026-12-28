using System.Collections.Generic;
using UnityEngine;

namespace Vanth.Health
{
    /// <summary>
    /// Asks the frightening moments, one after the other, whether the player stands before them now. Two never come close together, and none comes while the player
    /// reads or writes. Between them nothing happens: no noises from somewhere, only the sound of the room.
    /// </summary>
    public class HauntDirector : MonoBehaviour
    {
        [Tooltip("Seconds of peace after each one.")] public float rest = 14f; public Haunt[] all = new Haunt[0];
        public bool Off { get; set; }
        /// <summary>Time and name of what happened (for tests).</summary>
        public readonly List<(float at, string id)> Log = new List<(float, string)>();
        float free;
        void Update()
        {
            var s = HealthStage.Instance; float dt = Time.deltaTime; if (dt <= 0f || !s || !s.Player || Off) return; bool wait = s.Quiet || Time.time < free;
            foreach (var h in all) { if (!h || !h.isActiveAndEnabled || !h.Fits(s, dt) || wait) continue; h.Begin(); Log.Add((Time.time, h.id)); free = Time.time + rest; break; }
        }
        /// <summary>For tests: the pause is over.</summary>
        public void Ready() => free = 0f;
    }
}

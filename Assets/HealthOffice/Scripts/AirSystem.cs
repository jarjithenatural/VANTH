using System;
using UnityEngine;

namespace Vanth.Health
{
    /// <summary>
    /// The air of the building, the one rule every door and cabinet follows. Six wings (A Hall, B Administration, C Records, D Plant,
    /// E Laboratories, F Isolation) and one old blower that can keep two of them filled. Rules checked with every state that can be reached:
    /// there is none the player cannot finish from (see AgentScripts/HealthTest.cs).
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class AirSystem : MonoBehaviour
    {
        public const int Count = 6, Capacity = 2;
        public static readonly string Names = "ABCDEF";
        const int AtFirst = 1 << 1 | 1 << 4;      // B and E
        public static AirSystem Instance { get; private set; }

        [Tooltip("Seconds a wing takes to fill or to empty.")] public float seconds = 3.6f;
        [Header("Heard where the air goes")] public AudioClip fill; public AudioClip release;

        readonly bool[] holds = new bool[Count]; readonly float[] level = new float[Count];
        /// <summary>The blower runs. Once it has died no door is held any more.</summary>
        public bool Blower { get; private set; } = true;
        /// <summary>A wing has begun to fill (true) or to empty (false).</summary>
        public event Action<int, bool> Changed;
        public event Action Died;

        void Awake() { Instance = this; Take(HealthSave.Air < 0 ? AtFirst : HealthSave.Air); }
        void OnDestroy() { if (Instance == this) Instance = null; }
        void Take(int bits) { for (int i = 0; i < Count; i++) { holds[i] = (bits & 1 << i) != 0; level[i] = holds[i] ? 1f : 0f; } }
        int Bits { get { int b = 0; for (int i = 0; i < Count; i++) if (holds[i]) b |= 1 << i; return b; } }

        public bool Holds(int wing) => holds[wing];
        /// <summary>0 empty to 1 full, as the needles show it.</summary>
        public float Level(int wing) => level[wing];
        public int Spare { get { int n = Capacity; foreach (var h in holds) if (h) n--; return n; } }
        public bool CanFill(int wing) => Blower && !holds[wing] && Spare > 0;
        /// <summary>Two wings are equal: the door between them is not pressed against its frame.</summary>
        public bool Equal(int a, int b) => !Blower || holds[a] == holds[b] && Mathf.Abs(level[a] - level[b]) < 0.12f;

        public bool Fill(int wing) { if (!CanFill(wing)) return false; Put(wing, true); return true; }
        public bool Release(int wing) { if (!holds[wing]) return false; Put(wing, false); return true; }
        void Put(int wing, bool on) { holds[wing] = on; HealthSave.Air = Bits; Changed?.Invoke(wing, on); }

        /// <summary>The end: the blower dies and every wing runs empty.</summary>
        public void Die() { if (!Blower) return; Blower = false; Died?.Invoke(); for (int i = 0; i < Count; i++) if (holds[i]) { holds[i] = false; Changed?.Invoke(i, false); } }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; for (int i = 0; i < Count; i++) level[i] = Mathf.MoveTowards(level[i], holds[i] ? 1f : 0f, dt / (Blower ? seconds : 7f));
        }
        /// <summary>For tests: puts the wings into a state at once.</summary>
        public void Set(int bits) { Take(bits); HealthSave.Air = Bits; for (int i = 0; i < Count; i++) Changed?.Invoke(i, holds[i]); }
    }
}

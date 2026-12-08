using System;
using UnityEngine;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.Flow;

namespace Vanth.Citadel
{
    /// <summary>
    /// The amber light inside the Citadel. It burns only in the climbing and parkour sections (Zones):
    /// step in and it starts to burn down from full; let it go out and you return to your checkpoint, as
    /// outside. Everywhere else (the halls, the puzzles) it holds steady and slowly recovers, so nothing that
    /// asks you to look and think is ever timed. Drives the held light (AmberHeld) and the wind of danger.
    /// </summary>
    public class CitadelLight : MonoBehaviour
    {
        [Serializable]
        public struct Zone
        {
            public string name;
            public Vector3 centre, size;
            [Tooltip("Seconds of light from entering the zone.")]
            public float life;
            public bool Contains(Vector3 p) => Mathf.Abs(p.x - centre.x) <= size.x * 0.5f && Mathf.Abs(p.y - centre.y) <= size.y * 0.5f && Mathf.Abs(p.z - centre.z) <= size.z * 0.5f;
        }

        public Zone[] zones = new Zone[0];
        public PlayerMovement player;
        public CheckpointManager checkpoints;
        public AmberHeld amber;
        public float lowEmber = 0.3f;

        public float Ember { get; private set; } = 1f;
        public float EmberMax { get; private set; } = 1f;
        public bool Burning { get; private set; }
        public int CurrentZone { get; private set; } = -1;
        public float Fraction => EmberMax > 0f ? Mathf.Clamp01(Ember / EmberMax) : 1f;
        /// <summary>How many times the light has gone out (tests, tuning).</summary>
        public int OutCount { get; private set; }

        void Start()
        {
            if (amber != null) amber.fractionSource = () => Fraction;
            if (checkpoints != null) { checkpoints.Respawned += Refill; checkpoints.CheckpointActivated += _ => Refill(); }
        }

        void OnDestroy()
        {
            if (checkpoints != null) { checkpoints.Respawned -= Refill; }
        }

        void Refill() { Ember = EmberMax; }

        void Update()
        {
            if (player == null) return;
            var flow = GameFlow.Instance;
            bool playing = flow == null || flow.Current == GameFlow.State.Playing;
            Vector3 p = player.SimulatedPosition + Vector3.up * 0.9f;
            int z = -1;
            for (int i = 0; i < zones.Length; i++) if (zones[i].Contains(p)) { z = i; break; }

            if (z >= 0)
            {
                if (z != CurrentZone || !Burning) { EmberMax = Mathf.Max(1f, zones[z].life); Ember = EmberMax; }
                Burning = true;
                if (playing) Ember -= Time.deltaTime;
                if (Ember <= 0f)
                {
                    Ember = 0f;
                    OutCount++;
                    if (VanthAudio.Instance) VanthAudio.Instance.Gone();
                    Burning = false;
                    if (checkpoints != null) checkpoints.Respawn();
                }
            }
            else
            {
                Burning = false;
                Ember = Mathf.MoveTowards(Ember, EmberMax, Time.deltaTime * EmberMax / 3f); // holds, and comes back
            }
            CurrentZone = z;

            var sound = VanthAudio.Instance;
            if (sound) sound.SetDanger(Burning ? Mathf.Clamp01((lowEmber - Fraction) / lowEmber) : 0f);
        }
    }
}

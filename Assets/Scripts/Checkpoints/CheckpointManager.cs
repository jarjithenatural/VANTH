using System;
using UnityEngine;
using Parkour.Player;

namespace Vanth.Checkpoints
{
    /// <summary>
    /// Tracks the latest checkpoint, detects falls and respawns the player.
    /// - Checkpoints are detected with a swept segment test every frame (no missed triggers at high speed).
    /// - Only checkpoints with a HIGHER index than the current one activate (progression order),
    ///   so touching an earlier checkpoint never moves your respawn backwards.
    /// - R (the existing restart key) respawns at the latest checkpoint.
    /// No static state, so it works with "Enter Play Mode Options" (domain reload disabled).
    /// </summary>
    [DefaultExecutionOrder(-40)] // after PlayerMovement (-50) has moved this frame
    public class CheckpointManager : MonoBehaviour
    {
        public PlayerMovement player;
        public PlayerInputReader input;
        public RespawnFader fader;

        [Tooltip("Index 0 = initial spawn. Order in this list does not matter; Checkpoint.index does.")]
        public Checkpoint[] checkpoints;

        [Header("Fall detection")]
        [Tooltip("Respawn when the player's feet go below this world height.")]
        public float fallHeight = 15f;
        [Tooltip("Also respawn when the feet drop this far below the current checkpoint. 0 = off.")]
        public float fallDepthBelowCheckpoint = 0f;

        [Header("Respawn")]
        public float fadeOutTime = 0.12f;
        public float fadeInTime = 0.3f;

        public Checkpoint Current { get; private set; }
        /// <summary>Raised when a new checkpoint becomes current (RelayRun lights its vessel).</summary>
        public event Action<Checkpoint> CheckpointActivated;
        /// <summary>Raised right after the player has been teleported back to the current checkpoint.</summary>
        public event Action Respawned;
        public int RespawnCount { get; private set; }

        Vector3 lastCentre;
        bool respawning;

        void Start()
        {
            Checkpoint first = null;
            foreach (var c in checkpoints)
            {
                if (c == null) continue;
                c.ResetState();
                if (first == null || c.index < first.index) first = c;
            }
            Current = first;
            if (Current != null)
            {
                Current.Activate();
                var sp = Current.SpawnTransform;
                player.Teleport(sp.position, sp.rotation);
            }
            lastCentre = PlayerCentre();
        }

        Vector3 PlayerCentre() => player.SimulatedPosition + Vector3.up * 0.9f;

        void Update()
        {
            if (player == null) return;

            Vector3 centre = PlayerCentre();
            if (!respawning) DetectCheckpoints(lastCentre, centre);
            lastCentre = centre;

            if (respawning) return;
            if (input != null && input.ConsumeRestart()) Respawn(requested: true);
            else if (player.SimulatedPosition.y < fallHeight) Respawn();
            else if (fallDepthBelowCheckpoint > 0f && Current != null
                     && player.SimulatedPosition.y < Current.SpawnTransform.position.y - fallDepthBelowCheckpoint) Respawn();
        }

        void DetectCheckpoints(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            foreach (var c in checkpoints)
            {
                if (c == null || c.IsActivated) continue;
                if (Current != null && c.index <= Current.index) continue;

                Bounds b = c.GetWorldBounds();
                bool hit = b.Contains(to);
                if (!hit && len > 1e-4f)
                {
                    hit = b.IntersectRay(new Ray(from, d / len), out float dist) && dist <= len;
                }
                if (hit)
                {
                    Current = c;
                    c.Activate();
                    CheckpointActivated?.Invoke(c);
                }
            }
        }

        /// <summary>Continue a saved passage: every checkpoint up to index counts as reached, and the player stands at it.</summary>
        public void ResumeFrom(int index)
        {
            Checkpoint target = null;
            foreach (var c in checkpoints)
            {
                if (c == null || c.index > index) continue;
                if (!c.IsActivated) c.Activate();
                if (target == null || c.index > target.index) target = c;
            }
            if (target == null) return;
            Current = target;
            var sp = Current.SpawnTransform;
            player.Teleport(sp.position, sp.rotation, true);
            lastCentre = PlayerCentre();
        }

        /// <summary>True while the current respawn was asked for by the player (R), not caused by a fall or the seal.</summary>
        public bool RespawnRequested { get; private set; }

        public void Respawn() => Respawn(false);

        public void Respawn(bool requested)
        {
            if (Current == null || respawning) return;
            RespawnRequested = requested;
            RespawnCount++;
            if (fader != null && fadeOutTime + fadeInTime > 0f)
            {
                respawning = true;
                fader.FadeOutIn(fadeOutTime, fadeInTime, DoTeleport, () => respawning = false);
            }
            else
            {
                DoTeleport();
            }
        }

        void DoTeleport()
        {
            var sp = Current.SpawnTransform;
            player.Teleport(sp.position, sp.rotation, true);
            lastCentre = PlayerCentre();
            Respawned?.Invoke();
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.4f);
            Vector3 c = transform.position; c.y = fallHeight;
            Gizmos.DrawWireCube(c, new Vector3(2000f, 0f, 2000f));
        }
    }
}

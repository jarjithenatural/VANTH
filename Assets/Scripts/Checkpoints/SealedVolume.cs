using System;
using UnityEngine;

namespace Vanth.Checkpoints
{
    /// <summary>
    /// Invisible, oriented boxes the player may not enter (the citadel's keep and the podium under its terrace).
    /// The gate forecourt and the causeway stay open: the player may reach the sealed doors, never pass them.
    /// Entering a box returns the player to their checkpoint like a fall, whatever speed they reached.
    /// Polls the player's position each frame (the player is a custom kinematic mover, so triggers are not used).
    /// </summary>
    public class SealedVolume : MonoBehaviour
    {
        [Serializable]
        public struct Box
        {
            public Vector3 centre;      // local space
            public Vector3 halfExtents; // local space
        }

        public CheckpointManager checkpoints;
        public Transform player;
        public Box[] boxes =
        {
            new Box { centre = new Vector3(0f, 0f, -86.5f), halfExtents = new Vector3(200f, 1000f, 173.5f) },
        };

        public int Turnbacks { get; private set; }

        public bool Contains(Vector3 worldPoint)
        {
            if (boxes == null) return false;
            Vector3 l = transform.InverseTransformPoint(worldPoint);
            foreach (var b in boxes)
            {
                Vector3 p = l - b.centre;
                if (Mathf.Abs(p.x) < b.halfExtents.x && Mathf.Abs(p.y) < b.halfExtents.y && Mathf.Abs(p.z) < b.halfExtents.z) return true;
            }
            return false;
        }

        /// <summary>Distance (m) from a world point to the nearest sealed box (0 if inside).</summary>
        public float DistanceTo(Vector3 worldPoint)
        {
            if (boxes == null) return float.MaxValue;
            Vector3 l = transform.InverseTransformPoint(worldPoint);
            float best = float.MaxValue;
            foreach (var b in boxes)
            {
                Vector3 p = l - b.centre;
                Vector3 q = new Vector3(Mathf.Max(0f, Mathf.Abs(p.x) - b.halfExtents.x), Mathf.Max(0f, Mathf.Abs(p.y) - b.halfExtents.y), Mathf.Max(0f, Mathf.Abs(p.z) - b.halfExtents.z));
                best = Mathf.Min(best, q.magnitude);
            }
            return best;
        }

        void LateUpdate()
        {
            if (player == null || checkpoints == null || !checkpoints.isActiveAndEnabled) return;
            if (!Contains(player.position)) return;
            int before = checkpoints.RespawnCount;
            checkpoints.Respawn();
            if (checkpoints.RespawnCount > before) Turnbacks++;
        }

        void OnDrawGizmosSelected()
        {
            if (boxes == null) return;
            Gizmos.color = new Color(1f, 0.55f, 0.2f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            foreach (var b in boxes) Gizmos.DrawWireCube(b.centre, b.halfExtents * 2f);
        }
    }
}

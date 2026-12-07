using UnityEngine;

namespace Vanth.Checkpoints
{
    /// <summary>
    /// An invisible, oriented box the player may not enter (used to seal the citadel until a later act).
    /// The citadel is already far out of reach of every route; this is the guarantee on top of distance:
    /// whatever speed the player reaches, crossing into the box returns them to their checkpoint like a fall.
    /// Polls the player's position each frame (the player is a custom kinematic mover, so triggers are not used).
    /// </summary>
    public class SealedVolume : MonoBehaviour
    {
        public CheckpointManager checkpoints;
        public Transform player;
        [Tooltip("Half size of the sealed box, in this transform's local space.")]
        public Vector3 halfExtents = new Vector3(195f, 950f, 265f);
        public Vector3 centreOffset = new Vector3(0f, -50f, 30f);

        public int Turnbacks { get; private set; }

        public bool Contains(Vector3 worldPoint)
        {
            Vector3 p = transform.InverseTransformPoint(worldPoint) - centreOffset;
            return Mathf.Abs(p.x) < halfExtents.x && Mathf.Abs(p.y) < halfExtents.y && Mathf.Abs(p.z) < halfExtents.z;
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
            Gizmos.color = new Color(1f, 0.55f, 0.2f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(centreOffset, halfExtents * 2f);
        }
    }
}

using UnityEngine;

namespace Vanth.Checkpoints
{
    /// <summary>
    /// A checkpoint volume with a subtle pale-light frame.
    /// Detection is done by CheckpointManager with a swept test (reliable even at 60+ m/s),
    /// so no physics trigger is needed.
    /// The respawn pose is this transform's "SpawnPoint" child (or the checkpoint itself).
    /// </summary>
    public class Checkpoint : MonoBehaviour
    {
        [Tooltip("Progression order. The manager only accepts checkpoints with a higher index than the current one.")]
        public int index;
        [Tooltip("Activation volume size (local space, centred on the transform, bottom at y = 0).")]
        public Vector3 volumeSize = new Vector3(10f, 6f, 6f);
        [Tooltip("Where the player respawns. Facing = this transform's forward (Y rotation only).")]
        public Transform spawnPoint;
        [Tooltip("Renderers that glow (frame lines, marker).")]
        public Renderer[] glowRenderers;

        [Header("Look")]
        [ColorUsage(false, true)] public Color idleColor = new Color(0.55f, 0.62f, 0.7f, 1f);
        [ColorUsage(false, true)] public Color activeColor = new Color(1.6f, 1.9f, 2.3f, 1f);
        [ColorUsage(false, true)] public Color pulseColor = new Color(4f, 4.6f, 5.2f, 1f);
        public float pulseDuration = 0.9f;
        [Tooltip("Optional marker that slowly rotates.")]
        public Transform marker;
        public float markerSpinSpeed = 20f;

        public bool IsActivated { get; private set; }

        MaterialPropertyBlock block;
        float pulseTime = -1f;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public Transform SpawnTransform => spawnPoint != null ? spawnPoint : transform;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            SetColor(idleColor);
        }

        /// <summary>World-space bounds of the activation volume (axis-aligned approximation).</summary>
        public Bounds GetWorldBounds()
        {
            Vector3 c = transform.TransformPoint(new Vector3(0f, volumeSize.y * 0.5f, 0f));
            Vector3 e = volumeSize * 0.5f;
            // Expand for rotation: AABB of the rotated box.
            Matrix4x4 m = Matrix4x4.Rotate(transform.rotation);
            Vector3 ext = new Vector3(
                Mathf.Abs(m.m00) * e.x + Mathf.Abs(m.m01) * e.y + Mathf.Abs(m.m02) * e.z,
                Mathf.Abs(m.m10) * e.x + Mathf.Abs(m.m11) * e.y + Mathf.Abs(m.m12) * e.z,
                Mathf.Abs(m.m20) * e.x + Mathf.Abs(m.m21) * e.y + Mathf.Abs(m.m22) * e.z);
            return new Bounds(c, ext * 2f);
        }

        /// <summary>Called by the manager exactly once when this checkpoint becomes active.</summary>
        public void Activate()
        {
            if (IsActivated) return;
            IsActivated = true;
            pulseTime = 0f;
        }

        public void ResetState()
        {
            IsActivated = false;
            pulseTime = -1f;
            if (block == null) block = new MaterialPropertyBlock();
            SetColor(idleColor);
        }

        void Update()
        {
            if (marker != null) marker.Rotate(0f, markerSpinSpeed * Time.deltaTime, 0f, Space.World);

            if (pulseTime >= 0f)
            {
                pulseTime += Time.deltaTime;
                float t = Mathf.Clamp01(pulseTime / pulseDuration);
                // Quick rise, slow settle.
                float rise = Mathf.Clamp01(t * 6f);
                float settle = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.15f) / 0.85f));
                Color c = Color.Lerp(idleColor, activeColor, rise);
                c = Color.Lerp(c, pulseColor, rise * settle);
                SetColor(c);
                if (t >= 1f) { pulseTime = -1f; SetColor(activeColor); }
            }
        }

        void SetColor(Color c)
        {
            if (glowRenderers == null) return;
            block.SetColor(BaseColorId, c);
            foreach (var r in glowRenderers)
                if (r != null) r.SetPropertyBlock(block);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.6f, 0.8f, 1f, 0.35f);
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            Gizmos.DrawWireCube(new Vector3(0f, volumeSize.y * 0.5f, 0f), volumeSize);
            Gizmos.matrix = Matrix4x4.identity;
            var sp = SpawnTransform;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(sp.position, sp.position + sp.forward * 2f);
        }
    }
}

using UnityEngine;

namespace Parkour.Player
{
    /// <summary>
    /// Ground that moves, and carries whoever stands on it (PlayerMovement reads Carry()).
    ///  - Path: shuttles between its rest pose and rest + travel, pausing at both ends (lifts, ferries).
    ///  - Driven: another script sets the pose each frame (Drive); it still carries the rider.
    ///  - Unstable: barely holding. It dips when you land, sinks and tilts toward your weight while you
    ///    stand on it, may drift a little, and settles back when you leave.
    /// Runs before PlayerMovement each frame (order -60). Physics transforms are synced once per frame
    /// by PlayerMovement (SyncIfDirty) before any query, so sweeps see where the platform really is.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public class MovingPlatform : MonoBehaviour
    {
        public enum Mode { Path, Unstable, Driven }
        public Mode mode = Mode.Unstable;

        [Header("Path")]
        [Tooltip("World offset from the rest position to the far end.")]
        public Vector3 travel = new Vector3(0f, 10f, 0f);
        [Tooltip("Seconds to travel one way.")]
        public float travelTime = 6f;
        [Tooltip("Seconds of rest at each end.")]
        public float pause = 1.5f;
        [Tooltip("Start offset in the cycle (0..1).")]
        [Range(0f, 1f)] public float phase;

        [Header("Unstable")]
        [Tooltip("How far (m) it sinks while someone stands on it.")]
        public float sinkDepth = 0.35f;
        [Tooltip("Extra downward kick (m/s) when someone lands on it.")]
        public float landingDip = 1.6f;
        [Tooltip("Tilt (degrees) toward the rider at the very edge.")]
        public float maxTilt = 5f;
        [Tooltip("World offset it slides toward while loaded (and back when free).")]
        public Vector3 driftWhileLoaded;
        public float driftTime = 3f;
        [Tooltip("Spring stiffness and damping of the settle.")]
        public float stiffness = 40f, damping = 8f;
        [Tooltip("A faint tremble while loaded (degrees).")]
        public float tremble = 0.35f;

        // ---- carried motion (read by PlayerMovement) ----
        public Matrix4x4 PrevMatrix { get; private set; }
        public Matrix4x4 CurrMatrix { get; private set; }
        public int MovedFrame { get; private set; } = -1;
        public bool Loaded { get; private set; }
        public Vector3 RestPosition => restPos;
        Vector3 drivePos; Quaternion driveRot = Quaternion.identity; bool driven;

        /// <summary>Driven mode: where the platform should be this frame (applied in its own Update, which runs first).</summary>
        public void Drive(Vector3 position, Quaternion rotation) { drivePos = position; driveRot = rotation; driven = true; }

        static bool dirty;
        /// <summary>Pushes moved platform transforms to the physics scene (once per frame, before any query).</summary>
        public static void SyncIfDirty()
        {
            if (!dirty) return;
            Physics.SyncTransforms();
            dirty = false;
        }

        Vector3 restPos;
        Quaternion restRot;
        Vector2 halfSize = Vector2.one;
        float sink, sinkVel, drift;
        Vector2 tilt, tiltVel;
        bool wasLoaded;
        static PlayerMovement rider;

        void Awake()
        {
            restPos = transform.position;
            restRot = transform.rotation;
            var rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.None;
            var col = GetComponentInChildren<Collider>();
            if (col != null)
            {
                // Footprint in local units (for tilt toward the rider).
                var mf = col.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    var b = mf.sharedMesh.bounds;
                    halfSize = new Vector2(Mathf.Max(0.5f, b.extents.x), Mathf.Max(0.5f, b.extents.z));
                }
            }
            PrevMatrix = CurrMatrix = transform.localToWorldMatrix;
            if (!driven) { drivePos = restPos; driveRot = restRot; }
        }

        void Update()
        {
            if (rider == null) rider = FindAnyObjectByType<PlayerMovement>();
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            PrevMatrix = transform.localToWorldMatrix;

            Vector3 pos; Quaternion rot;
            if (mode == Mode.Path) PathPose(out pos, out rot);
            else if (mode == Mode.Driven) { pos = drivePos; rot = driveRot; Loaded = rider != null && rider.GroundPlatform == this; }
            else UnstablePose(dt, out pos, out rot);

            transform.SetPositionAndRotation(pos, rot);
            CurrMatrix = transform.localToWorldMatrix;
            MovedFrame = Time.frameCount;
            dirty = true;
        }

        /// <summary>Where a point riding on the platform ends up after this frame's motion.</summary>
        public Vector3 Carry(Vector3 worldPoint) => CurrMatrix.MultiplyPoint3x4(PrevMatrix.inverse.MultiplyPoint3x4(worldPoint));

        /// <summary>0 at rest, 1 at the far end (Path mode).</summary>
        public float PathProgress { get; private set; }

        void PathPose(out Vector3 pos, out Quaternion rot)
        {
            float leg = Mathf.Max(0.01f, travelTime), rest = Mathf.Max(0f, pause);
            float cycle = 2f * (leg + rest);
            float t = Mathf.Repeat(Time.time + phase * cycle, cycle);
            float k;
            if (t < rest) k = 0f;
            else if (t < rest + leg) k = Mathf.SmoothStep(0f, 1f, (t - rest) / leg);
            else if (t < 2f * rest + leg) k = 1f;
            else k = 1f - Mathf.SmoothStep(0f, 1f, (t - 2f * rest - leg) / leg);
            PathProgress = k;
            Loaded = rider != null && rider.GroundPlatform == this;
            pos = restPos + travel * k;
            rot = restRot;
        }

        void UnstablePose(float dt, out Vector3 pos, out Quaternion rot)
        {
            Loaded = rider != null && rider.GroundPlatform == this;
            if (Loaded && !wasLoaded) sinkVel += landingDip; // the landing knocks it down
            wasLoaded = Loaded;

            float sinkTarget = Loaded ? sinkDepth : 0f;
            Vector2 tiltTarget = Vector2.zero;
            if (Loaded)
            {
                Vector3 local = Quaternion.Inverse(restRot) * (rider.SimulatedPosition - restPos);
                float lx = Mathf.Clamp(local.x / halfSize.x, -1f, 1f), lz = Mathf.Clamp(local.z / halfSize.y, -1f, 1f);
                tiltTarget = new Vector2(lz * maxTilt, -lx * maxTilt); // the side you stand on goes down
            }
            // Critically-ish damped springs (semi-implicit Euler).
            sinkVel += ((sinkTarget - sink) * stiffness - sinkVel * damping) * dt;
            sink += sinkVel * dt;
            tiltVel += ((tiltTarget - tilt) * stiffness * 0.5f - tiltVel * damping) * dt;
            tilt += tiltVel * dt;
            drift = Mathf.MoveTowards(drift, Loaded ? 1f : 0f, dt / Mathf.Max(0.1f, Loaded ? driftTime : driftTime * 1.5f));

            float tr = Loaded ? tremble * (Mathf.PerlinNoise(Time.time * 9f, restPos.x) - 0.5f) * 2f : 0f;
            pos = restPos + Vector3.down * sink + driftWhileLoaded * Mathf.SmoothStep(0f, 1f, drift);
            rot = restRot * Quaternion.Euler(tilt.x + tr, 0f, tilt.y - tr * 0.6f);
        }
    }
}

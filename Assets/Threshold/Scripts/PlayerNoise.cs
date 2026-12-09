using UnityEngine;
using Parkour.Player;

namespace Vanth.Threshold
{
    /// <summary>
    /// The sound the player makes, from what the movement is actually doing: footsteps by distance walked (none
    /// standing still; very quiet crouching; quiet walking; loud running), jumps, landings (louder with the fall,
    /// much louder on iron), slides. Each footstep is both heard (a short sound at the feet) and emitted on the
    /// noise bus with how far it carries. Nothing here knows about the stalker.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerNoise : MonoBehaviour
    {
        [Header("How far each sound carries (metres)")]
        public float crouchStep = 2.2f;
        public float walkStep = 9f;
        public float runStep = 24f;
        public float slide = 16f;
        public float jump = 12f;
        public float wallJump = 15f;
        [Tooltip("Landing: base + per m/s of impact.")]
        public float landBase = 5f, landPerSpeed = 1.8f, landMax = 34f;

        [Header("Stride (metres between footsteps)")]
        public float crouchStride = 1.1f, walkStride = 2.4f, runStride = 3.3f;

        [Header("What you hear of yourself")]
        [Range(0, 1)] public float stepVolume = 0.32f;

        PlayerMovement pm;
        Vector3 lastPos; float travelled; int foot; float slideTimer;
        /// <summary>The last radius emitted and when (tests, HUD).</summary>
        public float LastRadius { get; private set; }
        public float LastTime { get; private set; } = -99f;

        void Awake() { pm = GetComponent<PlayerMovement>(); }

        void OnEnable()
        {
            pm = GetComponent<PlayerMovement>();
            pm.Jumped += OnJump; pm.WallJumped += OnWallJump; pm.Landed += OnLand; pm.Teleported += OnTeleport;
            lastPos = pm.SimulatedPosition;
        }

        void OnDisable()
        {
            if (pm == null) return;
            pm.Jumped -= OnJump; pm.WallJumped -= OnWallJump; pm.Landed -= OnLand; pm.Teleported -= OnTeleport;
        }

        void OnTeleport() { lastPos = pm.SimulatedPosition; travelled = 0f; }

        /// <summary>How loud the ground underfoot is (stone 1, iron about 2), and whether it rings.</summary>
        (float loud, bool hollow) Ground()
        {
            var c = pm.GroundCollider;
            if (c == null) return (1f, false);
            var a = c.GetComponentInParent<SurfaceAcoustics>();
            return a != null ? (a.loudness, a.hollow) : (1f, false);
        }

        void Update()
        {
            Vector3 p = pm.SimulatedPosition;
            Vector3 d = p - lastPos; d.y = 0f;
            lastPos = p;
            if (!pm.IsGrounded || d.magnitude > 3f) { travelled = 0f; return; }

            if (pm.IsSliding)
            {
                slideTimer -= Time.deltaTime;
                if (slideTimer <= 0f) { slideTimer = 0.35f; Emit(slide * Ground().loud, NoiseKind.Slide, false); }
                return;
            }

            travelled += d.magnitude;
            bool crouch = pm.IsCrouching, run = pm.IsRunning && !crouch && pm.HorizontalSpeed > 11f;
            float stride = crouch ? crouchStride : run ? runStride : walkStride;
            if (travelled < stride) return;
            travelled = 0f;
            float speed = pm.HorizontalSpeed;
            float radius = crouch ? crouchStep : run ? runStep : walkStep;
            if (!crouch && !run) radius *= Mathf.Clamp01(speed / 8f);      // creeping forward is quieter than striding
            var (loud, hollow) = Ground();
            Emit(radius * loud, NoiseKind.Step, hollow, crouch ? 0.35f : run ? 1.25f : 0.8f);
        }

        void OnJump() { Emit(jump * Ground().loud, NoiseKind.Jump, false, 0.6f); }
        void OnWallJump() { Emit(wallJump, NoiseKind.Jump, false, 0.8f); }

        void OnLand(float impact)
        {
            var (loud, hollow) = Ground();
            if (impact < 2.5f) { Emit(walkStep * 0.6f * loud, NoiseKind.Land, hollow, 0.5f); return; }
            float r = Mathf.Min(landMax, landBase + impact * landPerSpeed) * (pm.IsCrouching ? 0.6f : 1f) * loud;
            Emit(r, NoiseKind.Land, hollow, Mathf.Clamp(impact / 10f, 0.4f, 1.4f), true);
            travelled = 0f;
        }

        void Emit(float radius, NoiseKind kind, bool hollow, float vol = 1f, bool landing = false)
        {
            Vector3 feet = pm.SimulatedPosition;
            Noise.Emit(feet, radius, kind, true);
            LastRadius = radius; LastTime = Time.time;
            AudioClip clip = landing ? ThresholdSfx.Land() : hollow ? ThresholdSfx.MetalStep(foot & 3) : ThresholdSfx.Step(foot & 3);
            foot++;
            ThresholdSfx.At(clip, feet + Vector3.up * 0.1f, stepVolume * vol * (hollow ? 1.2f : 1f), 1.5f, 40f, Random.Range(0.94f, 1.06f));
        }
    }
}

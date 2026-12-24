using Parkour.Player;
using UnityEngine;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// What is different about the player inside the Memory Station, and only there: slower, heavier movement with a lower jump, no jumping off walls,
    /// and a body that can knock over the wet floor sign. On entering, the player gets a copy of their settings with the station's
    /// values; the original is never written to and is handed back on leaving, when this scene goes, or when this is switched off.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public class StationPlayer : MonoBehaviour
    {
        /// <summary>A layer nothing else uses: loose things the player walks into without being stopped by them.</summary>
        public const int LooseLayer = 30;

        [Header("Movement in the station (never faster or higher than the player arrives with)")]
        [Tooltip("Metres per second.")] public float walk = 9.2f;
        [Tooltip("Metres per second: double-tap W, as everywhere.")] public float run = 14.4f;
        [Tooltip("Metres. 0.9 keeps the head clear of lamps that hang at 2.9 m.")] public float jump = 0.9f;
        [Tooltip("The fastest a slide can start.")] public float slideTop = 17.5f;
        [Tooltip("How quickly the feet get going (14 elsewhere): a little more weight.")] public float acceleration = 11.5f;

        [Tooltip("World box of the station, from the lock inwards. Set by StationBuilder.")] public Bounds inside;
        [Tooltip("The wet floor sign.")] public Rigidbody sign;

        public static StationPlayer Instance { get; private set; }
        public PlayerMovement Player { get; private set; }
        /// <summary>True while the player is in the station and moves by its values.</summary>
        public bool Here => mine != null;

        MovementSettings theirs, mine; PlayerMotor motor; bool hadLoose; float lookAgain;
        Collider[] signParts;

        void Awake()
        {
            Instance = this; signParts = sign ? sign.GetComponentsInChildren<Collider>() : new Collider[0]; if (!sign) return;
            // light plastic, however fast the player comes: it tips and slides, it is never shot away. (Unity does not save these with a scene)
            sign.maxLinearVelocity = 3.2f; sign.maxAngularVelocity = 7f; sign.maxDepenetrationVelocity = 1.5f; sign.solverIterations = 12; sign.solverVelocityIterations = 4;
        }
        void OnDisable() { Leave(); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            if (!Player)
            {
                if (Time.unscaledTime < lookAgain) return; lookAgain = Time.unscaledTime + 0.25f;
                Player = FindAnyObjectByType<PlayerMovement>(); if (!Player) return;
            }
            var box = inside; if (Here) box.Expand(2f);     // a metre of slack, so standing on the line never flickers
            bool now = box.Contains(Player.transform.position + Vector3.up * 0.5f);
            if (now && !Here) Enter(); else if (!now && Here) Leave();
        }

        void Enter()
        {
            if (!Player.settings) return;
            theirs = Player.settings; mine = Instantiate(theirs); mine.name = theirs.name + " (Memory Station)";
            mine.runSpeed = Mathf.Min(theirs.runSpeed, walk); mine.sprintSpeed = Mathf.Min(theirs.sprintSpeed, run); mine.jumpHeight = Mathf.Min(theirs.jumpHeight, jump);
            mine.wallJumpEnabled = false;      // otherwise the wall behind the two tanks leads up onto them
            mine.slideBoostMaxSpeed = Mathf.Min(theirs.slideBoostMaxSpeed, slideTop); mine.groundAcceleration = Mathf.Min(theirs.groundAcceleration, acceleration);
            Player.settings = mine;
            motor = Player.GetComponent<PlayerMotor>(); hadLoose = (motor.collisionMask & (1 << LooseLayer)) != 0; motor.collisionMask &= ~(1 << LooseLayer);
            var own = Player.GetComponent<Collider>(); foreach (var c in signParts) if (c && own) Physics.IgnoreCollision(c, own, true);   // the sign is shoved below, not by the capsule
        }

        void Leave()
        {
            if (!Here) return;
            if (Player) { if (Player.settings == mine) Player.settings = theirs; if (motor && hadLoose) motor.collisionMask |= 1 << LooseLayer; }
            Destroy(mine); mine = null; theirs = null;
        }

        /// <summary>
        /// The player is not a physics body, so the sign is shoved by hand: whatever of it reaches between knee and chest as they walk
        /// through is pushed the way they go, at its upper end, up to a speed that fits a light plastic board. That tips it; physics
        /// does the rest. Lying on the floor it is below the knee and is stepped over. It never holds the player up.
        /// </summary>
        void FixedUpdate()
        {
            if (!sign || !Here) return;
            Vector3 at = Player.SimulatedPosition, v = Player.Velocity; v.y = 0f; float speed = v.magnitude; if (speed < 0.4f || (sign.worldCenterOfMass - at).sqrMagnitude > 4f) return;
            Vector3 way = v / speed, body = at + Vector3.up * 0.6f, far = Vector3.zero; bool touch = false;
            foreach (var c in signParts)
            {
                var p = c.ClosestPoint(body + Vector3.up * 0.3f); var d = p - at; float up = d.y; d.y = 0f;
                if (up > 0.28f && up < 1.1f && d.magnitude < 0.42f && Vector3.Dot(d, way) > -0.1f) { touch = true; if (p.y > far.y || far == Vector3.zero) far = p; }
            }
            if (!touch) return;
            var side = sign.worldCenterOfMass - at; side.y = 0f; var push = (way + side.normalized * 0.5f).normalized;          // clipped at its edge it turns away
            float want = Mathf.Clamp(speed * 0.24f, 0.7f, 2.8f), has = Vector3.Dot(sign.GetPointVelocity(far), push); if (has < want) sign.AddForceAtPosition(push * (sign.mass * 0.35f * (want - has)), far, ForceMode.Impulse);
        }
    }
}

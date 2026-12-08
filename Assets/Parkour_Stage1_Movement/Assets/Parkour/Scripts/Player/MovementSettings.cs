using UnityEngine;

namespace Parkour.Player
{
    /// <summary>
    /// All movement tuning in one asset. Because this is a ScriptableObject,
    /// changes you make while in Play Mode are KEPT when you exit Play Mode.
    /// Units: metres, seconds. (1 m = 39.37 Source units.)
    /// </summary>
    [CreateAssetMenu(fileName = "MovementSettings", menuName = "Parkour/Movement Settings")]
    public class MovementSettings : ScriptableObject
    {
        [Header("Simulation")]
        [Tooltip("Movement ticks per second, independent of frame rate. 100 is a good default. Higher = more precise, slightly more CPU.")]
        [Range(30, 250)] public int tickRate = 100;

        [Header("Body")]
        public float radius = 0.4f;
        public float standingHeight = 1.8f;
        [Tooltip("Body height while crouched or sliding: low to the ground, fits under 1.2 m gaps.")]
        public float crouchHeight = 0.9f;
        public float standingEyeHeight = 1.62f;
        public float crouchEyeHeight = 0.6f;

        [Header("Ground Movement")]
        [Tooltip("Top running speed (m/s). 13 m/s ≈ 512 u/s.")]
        public float runSpeed = 13f;
        [Tooltip("How quickly you reach run speed. Source-style: multiplied by the wish speed.")]
        public float groundAcceleration = 14f;
        [Tooltip("Ground friction. Higher = snappier stops, harsher penalty for mistimed hops.")]
        public float friction = 4f;
        [Tooltip("Below this speed, friction acts as if you were moving this fast, so you come to a clean stop.")]
        public float stopSpeed = 2.5f;
        [Tooltip("Crouch-walk speed when too slow to slide. Keep it below slideStartSpeed so a slide never re-triggers on its own.")]
        public float crouchSpeed = 5f;
        [Tooltip("Run speed (double-tap W and hold). Starts from the old crouch-slide surge speed: runSpeed + slideBoost.")]
        public float sprintSpeed = 17.5f;
        [Tooltip("Seconds to blend between walk and run speed, both ways, so the run starts and ends smoothly.")]
        public float sprintBlendTime = 0.35f;
        [Tooltip("Friction used on the ground when no movement key is held: walking stops within a step or two.")]
        public float walkStopFriction = 14f;
        [Tooltip("The quick stop only applies at or below this speed. Faster landings (surf, bunny hop) keep normal friction and their momentum.")]
        public float walkStopMaxSpeed = 19f;

        [Header("Air Movement (bunny hop / air strafe)")]
        [Tooltip("Air acceleration. Classic CS ≈ 12. Surf servers use much higher values.")]
        public float airAcceleration = 30f;
        [Tooltip("THE key air-strafe value: the most speed you can add along your wish direction in the air. Small = speed can only be gained by turning while strafing. ≈ 30 u/s in Source.")]
        public float airSpeedCap = 1.5f;
        public float gravity = 20f;
        [Tooltip("Hard safety limit on total speed.")]
        public float maxVelocity = 120f;

        [Header("Jump")]
        public float jumpHeight = 1.4f;
        [Tooltip("A jump pressed this long before landing still fires on the landing tick (no friction applied).")]
        public float jumpBufferTime = 0.08f;
        [Tooltip("You can still jump this long after walking off a ledge.")]
        public float coyoteTime = 0.08f;
        [Tooltip("Holding jump hops automatically on every landing (BHOP Pro 'auto' mode).")]
        public bool autoBhop = false;
        [Tooltip("Jumping while moving upward (e.g. running up a ramp) adds to that upward speed instead of replacing it.")]
        public bool addJumpToUpwardVelocity = true;
        [Tooltip("After a jump, ground detection is disabled for this long so you cleanly leave the ground.")]
        public float jumpGroundLockout = 0.1f;

        [Header("Slopes & Surf")]
        [Tooltip("Slopes steeper than this are not ground: you slide/surf on them.")]
        [Range(1f, 89f)] public float maxWalkableAngle = 45f;
        [Tooltip("While grounded, the player is pulled down to the ground within this distance (keeps you glued to downhill slopes).")]
        public float groundSnapDistance = 0.35f;
        [Tooltip("If you are moving away from the ground faster than this (m/s), you launch instead of snapping. Lets you fly off ramp crests at speed.")]
        public float groundLeaveSpeed = 4f;
        [Tooltip("1 = pure slide along surfaces (Source default). Slightly higher bounces off surfaces.")]
        [Range(1f, 1.1f)] public float overbounce = 1f;

        [Header("Surf Stability")]
        [Tooltip("Restores speed when a mesh seam or crease would suddenly stop you on a surf surface (the 'ramp bug').")]
        public bool rampBugFix = true;
        [Tooltip("Only protect speeds above this (m/s).")]
        public float rampBugMinSpeed = 6f;
        [Tooltip("If a single tick keeps less than this fraction of the expected surf speed, the loss is treated as a glitch and undone.")]
        [Range(0.1f, 1f)] public float rampBugKeepRatio = 0.7f;

        [Header("Surf Surfaces (objects with a SurfSurface component)")]
        [Tooltip("While in contact with a surf surface, the player stays 'on' it if the face is within this distance (no micro-bounces).")]
        public float surfStickDistance = 0.6f;
        [Tooltip("Surf contact is kept this long after the last touch, so tiny gaps and seams never break a ride.")]
        public float surfContactGrace = 0.15f;
        [Tooltip("Moving away from the face faster than this (m/s) detaches you (e.g. surf jump) instead of sticking.")]
        public float surfDetachSpeed = 2.5f;
        [Tooltip("Air-strafe cap while surfing. Keep it small (Source surf ≈ 0.8 m/s): pushing into a steep face converts into climbing, so a big cap launches riders over the ridge.")]
        public float surfAirSpeedCap = 1.0f;
        [Tooltip("Jumping off a surf surface: push along the face normal and up, as a fraction of the jump velocity.")]
        public float surfJumpNormalPush = 0.65f;
        public float surfJumpUpPush = 0.55f;

        [Header("Slide")]
        [Tooltip("Minimum speed (m/s) needed for crouch to start a slide instead of a crouch-walk.")]
        public float slideStartSpeed = 7f;
        [Tooltip("The slide ends when grounded speed drops below this.")]
        public float slideStopSpeed = 4.5f;
        [Tooltip("Friction while sliding. Much lower than normal friction.")]
        public float slideFriction = 0.15f;
        [Tooltip("Speed added when a slide starts.")]
        public float slideBoost = 4.5f;
        [Tooltip("The slide boost only tops you up to this speed (m/s). Faster slides get no boost.")]
        public float slideBoostMaxSpeed = 22f;
        [Tooltip("Seconds before the slide boost can trigger again (prevents slide-spam).")]
        public float slideBoostCooldown = 0.9f;
        [Tooltip("How fast (degrees per second) a slide turns toward your input/view direction. Speed is kept while turning.")]
        public float slideTurnRate = 140f;
        [Tooltip("Extra friction while sliding and pulling back (S) against the slide.")]
        public float slideBrakeFriction = 3f;
        [Tooltip("Unused since slides steer by turning (see slideTurnRate). Kept so existing assets still load.")]
        public float slideSteerAcceleration = 6f;
        [Tooltip("How strongly slopes speed you up (downhill) or slow you down (uphill) while sliding.")]
        public float slideGravityScale = 1.6f;
        [Tooltip("The slide boost is applied over this many seconds instead of in one tick, so the surge feels like acceleration, not a teleport.")]
        public float slideBoostRampTime = 0.18f;

        [Header("Wall Jump")]
        [Tooltip("Allow jumping off vertical walls while airborne.")]
        public bool wallJumpEnabled = true;
        [Tooltip("How far (m) beyond the capsule a wall may be and still be jumped off.")]
        public float wallJumpReach = 0.55f;
        [Tooltip("Upward speed (m/s) after a wall jump. Replaces any downward speed; a normal jump is ~7.5.")]
        public float wallJumpUpSpeed = 8f;
        [Tooltip("Speed (m/s) pushed straight out from the wall.")]
        public float wallJumpPush = 6.5f;
        [Tooltip("Extra speed (m/s) added along the wall toward where you are steering (or along your travel).")]
        public float wallJumpForwardBoost = 2f;
        [Tooltip("Fraction of the speed you had ALONG the wall that is kept through the jump.")]
        [Range(0f, 1f)] public float wallJumpKeepAlongWall = 1f;
        [Tooltip("For this long after a wall jump, air control is stronger (like leaping off a rooftop).")]
        public float wallJumpAirBoostTime = 0.35f;
        [Tooltip("Air speed cap during that boost (normal air cap is airSpeedCap).")]
        public float wallJumpAirBoostCap = 5f;
        [Tooltip("Minimum seconds between two wall jumps.")]
        public float wallJumpCooldown = 0.2f;
        [Tooltip("A wall whose facing is within this angle of the LAST wall you jumped off can't be used again until you land. Stops climbing one wall forever; alternate between facing walls instead.")]
        public float wallJumpSameWallAngle = 35f;
        [Tooltip("A jump pressed this long before reaching a wall still fires when you get there.")]
        public float wallJumpBufferTime = 0.15f;
        [Tooltip("Faces steeper than this (|normal.y| below it) count as walls.")]
        [Range(0f, 0.5f)] public float wallMaxNormalY = 0.25f;

        [Header("Crouch")]
        [Tooltip("Crouching in the air pulls your feet up (your eyes stay put), so crouch-jumps clear higher ledges.")]
        public bool crouchJumpLiftsFeet = true;

        public float JumpVelocity => Mathf.Sqrt(2f * gravity * jumpHeight);

        void OnValidate()
        {
            radius = Mathf.Max(0.05f, radius);
            standingHeight = Mathf.Max(standingHeight, radius * 2f + 0.01f);
            crouchHeight = Mathf.Clamp(crouchHeight, radius * 2f + 0.01f, standingHeight);
            standingEyeHeight = Mathf.Clamp(standingEyeHeight, 0.1f, standingHeight);
            crouchEyeHeight = Mathf.Clamp(crouchEyeHeight, 0.1f, crouchHeight);
            slideStopSpeed = Mathf.Min(slideStopSpeed, slideStartSpeed);
            gravity = Mathf.Max(0.01f, gravity);
            jumpHeight = Mathf.Max(0f, jumpHeight);
            groundSnapDistance = Mathf.Max(0f, groundSnapDistance);
        }
    }
}

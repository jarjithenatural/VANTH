using System;
using UnityEngine;

namespace Parkour.Player
{
    /// <summary>
    /// The movement rules: running, friction, jumping, bunny hopping, air strafing, sliding, surfing.
    /// Runs on a fixed tick (MovementSettings.tickRate) and interpolates the visible
    /// position between ticks, so movement feels identical at 60 or 300 FPS.
    /// Collision is delegated to PlayerMotor.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerInputReader))]
    public class PlayerMovement : MonoBehaviour
    {
        public enum State { Grounded, Sliding, Air, Surfing }

        [Tooltip("Movement tuning asset. Edits made in Play Mode are kept.")]
        public MovementSettings settings;

        // ---- Read-only state for camera, HUD and level logic ----
        public State CurrentState { get; private set; } = State.Air;
        public Vector3 Velocity => velocity;
        public float HorizontalSpeed => new Vector2(velocity.x, velocity.z).magnitude;
        public bool IsGrounded => grounded;
        public bool IsCrouching => crouched;
        public bool IsSliding => sliding;
        public Vector3 GroundNormal => groundNormal;
        public Vector3 SurfNormal { get; private set; }
        public float EyeHeight => crouched ? settings.crouchEyeHeight : settings.standingEyeHeight;
        public Vector3 SimulatedPosition => simPos;

        public event Action<float> Landed;            // impact speed (m/s)
        public event Action Jumped;
        public event Action SlideStarted;
        public event Action Teleported;
        /// <summary>Raised when the feet move vertically but the eyes should not (air crouch).</summary>
        public event Action<float> FeetShiftedVertically;

        PlayerMotor motor;
        PlayerInputReader input;

        Vector3 simPos, prevSimPos, velocity;
        Vector3 groundNormal = Vector3.up;
        float accumulator, simTime;
        bool grounded, crouched, sliding, jumpedSinceGrounded;
        float lastGroundedTime = -999f, lastJumpPressTime = -999f;
        float groundLockoutUntil, nextSlideBoostTime, pendingImpact;

        float WalkableMinNormalY => Mathf.Cos(settings.maxWalkableAngle * Mathf.Deg2Rad);

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            input = GetComponent<PlayerInputReader>();
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<MovementSettings>();
                Debug.LogWarning("PlayerMovement: no MovementSettings assigned, using defaults (changes won't be saved).", this);
            }
            motor.SetShape(settings.radius, settings.standingHeight);
            simPos = prevSimPos = transform.position;
        }

        void Update()
        {
            if (input.ConsumeJumpPressed()) lastJumpPressTime = simTime;

            float dt = 1f / settings.tickRate;
            accumulator += Time.deltaTime;
            if (accumulator > 0.25f) accumulator = 0.25f; // don't spiral after a hitch

            while (accumulator >= dt)
            {
                prevSimPos = simPos;
                Tick(dt);
                accumulator -= dt;
            }

            // Smooth visual position between ticks.
            transform.position = Vector3.Lerp(prevSimPos, simPos, accumulator / dt);
        }

        // =====================================================================
        void Tick(float dt)
        {
            var s = settings;
            float minY = WalkableMinNormalY;

            // Wish direction from the body's yaw (set by the camera).
            Vector2 mv = input.Move;
            Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 right = transform.right; right.y = 0f; right.Normalize();
            Vector3 wishDir = fwd * mv.y + right * mv.x;
            float wishMag = Mathf.Min(wishDir.magnitude, 1f);
            wishDir = wishMag > 0.001f ? wishDir.normalized : Vector3.zero;

            simPos = motor.Depenetrate(simPos, ref velocity);

            UpdateGround(minY);
            UpdateCrouch();
            UpdateSlide();
            TryJump(); // before friction: a jump on the landing tick skips friction entirely (bunny hop)

            if (grounded)
            {
                if (sliding) SlideMove(wishDir, wishMag, dt);
                else GroundMove(wishDir, wishMag, dt);
            }
            else
            {
                AirMove(wishDir, wishMag, dt);
            }

            if (velocity.sqrMagnitude > s.maxVelocity * s.maxVelocity)
                velocity = velocity.normalized * s.maxVelocity;

            var result = new MoveResult();
            Vector3 preMoveVelocity = velocity;
            simPos = motor.Move(simPos, ref velocity, dt, minY, s.overbounce, ref result);

            // Ramp-bug guard: on a surf surface, a seam or crease can zero the velocity in one tick.
            // A real collision with a wall/ceiling/floor is left alone; an unexplained loss is undone.
            if (s.rampBugFix && !grounded && result.hitSteepSurface && !result.hitWall && !result.hitCeiling && result.floorImpactSpeed <= 0f)
            {
                Vector3 expected = Vector3.ProjectOnPlane(preMoveVelocity, result.steepNormal);
                float expectedSpeed = expected.magnitude;
                if (expectedSpeed > s.rampBugMinSpeed && velocity.magnitude < expectedSpeed * s.rampBugKeepRatio)
                    velocity = expected;
            }
            pendingImpact = Mathf.Max(pendingImpact, result.floorImpactSpeed);

            SurfNormal = result.hitSteepSurface ? result.steepNormal : Vector3.zero;
            CurrentState = grounded
                ? (sliding ? State.Sliding : State.Grounded)
                : (result.hitSteepSurface ? State.Surfing : State.Air);

            simTime += dt;
        }

        // ---------------------------------------------------------------------
        void UpdateGround(float minY)
        {
            var s = settings;
            bool wasGrounded = grounded;
            grounded = false;

            if (simTime >= groundLockoutUntil)
            {
                float probe = wasGrounded ? s.groundSnapDistance : motor.skinWidth * 2f + 0.01f;
                var g = motor.ProbeGround(simPos, probe, minY);

                if (g.hit && g.walkable && Vector3.Dot(velocity, g.normal) <= s.groundLeaveSpeed)
                {
                    grounded = true;
                    groundNormal = g.normal;

                    // Hug the ground (downhill slopes, small drops).
                    if (g.distance > motor.skinWidth)
                        simPos += Vector3.down * (g.distance - motor.skinWidth);

                    float into = Vector3.Dot(velocity, groundNormal);
                    if (wasGrounded)
                    {
                        // Follow terrain changes without losing speed (flat -> ramp, ramp -> flat).
                        float speed = velocity.magnitude;
                        velocity = Vector3.ProjectOnPlane(velocity, groundNormal);
                        if (velocity.sqrMagnitude > 1e-6f) velocity = velocity.normalized * speed;
                    }
                    else
                    {
                        // Landing: absorb only the part of velocity going into the ground.
                        if (into < 0f) velocity -= groundNormal * into;
                        Landed?.Invoke(Mathf.Max(pendingImpact, -into));
                    }
                }
            }

            if (grounded)
            {
                lastGroundedTime = simTime;
                jumpedSinceGrounded = false;
            }
            else
            {
                groundNormal = Vector3.up;
            }
            pendingImpact = 0f;
        }

        void UpdateCrouch()
        {
            var s = settings;
            bool want = input.CrouchHeld;
            float delta = s.standingHeight - s.crouchHeight;

            if (want && !crouched)
            {
                crouched = true;
                motor.SetShape(s.radius, s.crouchHeight);
                if (!grounded && s.crouchJumpLiftsFeet) ShiftFeet(delta); // tuck legs: feet rise, eyes stay
            }
            else if (!want && crouched)
            {
                if (!grounded && s.crouchJumpLiftsFeet && motor.CanFit(simPos + Vector3.down * delta, s.standingHeight))
                {
                    ShiftFeet(-delta);
                    crouched = false;
                    motor.SetShape(s.radius, s.standingHeight);
                }
                else if (motor.CanFit(simPos, s.standingHeight))
                {
                    crouched = false;
                    motor.SetShape(s.radius, s.standingHeight);
                }
                // otherwise: something overhead, stay crouched
            }
        }

        void ShiftFeet(float dy)
        {
            simPos.y += dy;
            prevSimPos.y += dy;
            FeetShiftedVertically?.Invoke(dy);
        }

        void UpdateSlide()
        {
            var s = settings;
            float speed = Vector3.ProjectOnPlane(velocity, groundNormal).magnitude;

            if (sliding && (!crouched || (grounded && speed < s.slideStopSpeed)))
                sliding = false;

            if (!sliding && crouched && grounded && speed >= s.slideStartSpeed)
            {
                sliding = true;
                float boost = Mathf.Min(s.slideBoost, Mathf.Max(0f, s.slideBoostMaxSpeed - speed));
                if (boost > 0f && simTime >= nextSlideBoostTime)
                {
                    Vector3 dir = Vector3.ProjectOnPlane(velocity, groundNormal).normalized;
                    velocity += dir * boost;
                    nextSlideBoostTime = simTime + s.slideBoostCooldown;
                }
                SlideStarted?.Invoke();
            }
        }

        void TryJump()
        {
            var s = settings;
            bool buffered = simTime - lastJumpPressTime <= s.jumpBufferTime;
            bool want = buffered || (s.autoBhop && input.JumpHeld);
            if (!want) return;

            bool coyote = !grounded && !jumpedSinceGrounded && simTime - lastGroundedTime <= s.coyoteTime;
            if (!grounded && !coyote) return;

            float jv = s.JumpVelocity;
            velocity.y = s.addJumpToUpwardVelocity ? Mathf.Max(velocity.y, 0f) + jv : jv;

            grounded = false;
            groundNormal = Vector3.up;
            jumpedSinceGrounded = true;
            groundLockoutUntil = simTime + s.jumpGroundLockout;
            lastJumpPressTime = -999f;
            Jumped?.Invoke();
        }

        // ---------------------------------------------------------------------
        void GroundMove(Vector3 wishDir, float wishMag, float dt)
        {
            var s = settings;
            ApplyFriction(s.friction, dt);
            float wishSpeed = (crouched ? s.crouchSpeed : s.runSpeed) * wishMag;
            Accelerate(OnPlane(wishDir, groundNormal), wishSpeed, s.groundAcceleration, dt);
        }

        void SlideMove(Vector3 wishDir, float wishMag, float dt)
        {
            var s = settings;
            ApplyFriction(s.slideFriction, dt);
            // Slopes pull you downhill while sliding.
            Vector3 downhill = Vector3.ProjectOnPlane(Vector3.down, groundNormal) * (s.gravity * s.slideGravityScale);
            velocity += downhill * dt;
            // Steering: rotate the slide toward the wish direction (W + mouse, or A/D) without losing speed.
            if (wishMag <= 0.001f) return;
            Vector3 wish = OnPlane(wishDir, groundNormal);
            Vector3 planeVel = Vector3.ProjectOnPlane(velocity, groundNormal);
            float speed = planeVel.magnitude;
            if (wish == Vector3.zero || speed < 0.5f) return;
            if (Vector3.Angle(planeVel, wish) < 120f)
            {
                Vector3 turned = Vector3.RotateTowards(planeVel, wish * speed, s.slideTurnRate * Mathf.Deg2Rad * dt, 0f);
                velocity += turned - planeVel;
            }
            else
            {
                ApplyFriction(s.slideBrakeFriction, dt); // pulling back against the slide brakes it
            }
        }

        void AirMove(Vector3 wishDir, float wishMag, float dt)
        {
            var s = settings;
            AirAccelerate(wishDir, s.runSpeed * wishMag, s.airAcceleration, s.airSpeedCap, dt);
            velocity.y -= s.gravity * dt;
        }

        // ---- Source-engine movement primitives ------------------------------

        void ApplyFriction(float amount, float dt)
        {
            float speed = velocity.magnitude;
            if (speed < 0.001f) { velocity = Vector3.zero; return; }
            float control = Mathf.Max(speed, settings.stopSpeed);
            float drop = control * amount * dt;
            velocity *= Mathf.Max(speed - drop, 0f) / speed;
        }

        void Accelerate(Vector3 wishDir, float wishSpeed, float accel, float dt)
        {
            if (wishSpeed <= 0f || wishDir == Vector3.zero) return;
            float current = Vector3.Dot(velocity, wishDir);
            float add = wishSpeed - current;
            if (add <= 0f) return;
            velocity += wishDir * Mathf.Min(accel * wishSpeed * dt, add);
        }

        /// <summary>
        /// The air-strafe trick: the speed you may ADD along wishDir is capped tiny (airSpeedCap),
        /// but only measured along wishDir. Turning the mouse while strafing keeps wishDir
        /// nearly perpendicular to velocity, so you keep adding speed sideways = total speed grows.
        /// </summary>
        void AirAccelerate(Vector3 wishDir, float wishSpeed, float accel, float cap, float dt)
        {
            if (wishSpeed <= 0f || wishDir == Vector3.zero) return;
            float capped = Mathf.Min(wishSpeed, cap);
            float current = Vector3.Dot(velocity, wishDir);
            float add = capped - current;
            if (add <= 0f) return;
            velocity += wishDir * Mathf.Min(accel * wishSpeed * dt, add);
        }

        static Vector3 OnPlane(Vector3 v, Vector3 n)
        {
            Vector3 p = Vector3.ProjectOnPlane(v, n);
            return p.sqrMagnitude > 1e-8f ? p.normalized : Vector3.zero;
        }

        // ---- Public API -----------------------------------------------------

        /// <summary>Instantly move the player (respawn, checkpoints).</summary>
        public void Teleport(Vector3 feetPosition, Quaternion rotation, bool resetVelocity = true)
        {
            if (resetVelocity) velocity = Vector3.zero;
            grounded = sliding = false;
            jumpedSinceGrounded = false;
            groundNormal = Vector3.up;
            accumulator = 0f;
            lastJumpPressTime = -999f;
            pendingImpact = 0f;
            if (crouched)
            {
                crouched = false;
                motor.SetShape(settings.radius, settings.standingHeight);
            }
            // Never spawn inside geometry.
            Vector3 v = velocity;
            feetPosition = motor.Depenetrate(feetPosition, ref v);
            if (!resetVelocity) velocity = v;
            simPos = prevSimPos = feetPosition;
            transform.SetPositionAndRotation(feetPosition, Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
            Teleported?.Invoke();
        }
    }
}

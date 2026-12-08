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
        /// <summary>Double-tap-W run is active (0..1 blend above zero).</summary>
        public bool IsRunning => runBlend > 0.01f;
        public bool IsSliding => sliding;
        public Vector3 GroundNormal => groundNormal;
        public Vector3 SurfNormal { get; private set; }
        /// <summary>True while riding a designated SurfSurface (reduced gravity, surf boost).</summary>
        public bool IsOnSurfSurface => activeSurf != null && simTime <= surfContactUntil;
        public SurfSurface ActiveSurf => IsOnSurfSurface ? activeSurf : null;
        /// <summary>How many times the anti-tunnelling guard had to undo a move (should stay ~0).</summary>
        public int TunnelGuardTrips { get; private set; }
        /// <summary>Diagnostics: total speed (m/s) removed by depenetration, collisions and surf sticking since start.</summary>
        public float DebugLossDepen, DebugLossMove, DebugLossStick, DebugGainBoost;
        public float EyeHeight => crouched ? settings.crouchEyeHeight : settings.standingEyeHeight;
        public Vector3 SimulatedPosition => simPos;
        /// <summary>The collider under the feet while grounded (null in the air).</summary>
        public Collider GroundCollider => grounded ? groundCollider : null;
        /// <summary>The moving/unstable platform under the feet while grounded (null otherwise).</summary>
        public MovingPlatform GroundPlatform => grounded ? groundPlatform : null;
        /// <summary>Total wall jumps performed (diagnostics and tests).</summary>
        public int WallJumpCount { get; private set; }
        /// <summary>Horizontal facing of the last wall jumped off.</summary>
        public Vector3 LastWallNormal => lastWallNormal;
        /// <summary>True if pressing jump right now would wall jump.</summary>
        public bool CanWallJump => WallJumpPossible(out _, out _);

        public event Action<float> Landed;            // impact speed (m/s)
        public event Action Jumped;
        public event Action WallJumped;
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

        // Surf contact (designated SurfSurface only).
        SurfSurface activeSurf;
        Vector3 surfContactNormal;
        float surfContactUntil = -999f, surfStickLockUntil;
        bool surfTouching; // the face was confirmed right next to us this tick (not just within the grace time)

        // Slide boost, spread over a short ramp.
        float slideBoostLeft, slideBoostRate;
        float runBlend;

        // Wall jump.
        Vector3 lastWishDir, lastWallNormal;
        bool hasLastWall;
        float lastWallJumpTime = -999f, airBoostUntil = -999f;

        // Moving ground.
        Collider groundCollider, cachedPlatformCollider;
        MovingPlatform groundPlatform;
        Vector3 platformVelocity;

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

            // Ride moving ground: platforms moved earlier this frame; carry the feet with them.
            MovingPlatform.SyncIfDirty();
            platformVelocity = Vector3.zero;
            if (grounded && groundPlatform != null && groundPlatform.MovedFrame == Time.frameCount)
            {
                Vector3 d = groundPlatform.Carry(simPos) - simPos;
                simPos += d;
                prevSimPos += d;
                if (Time.deltaTime > 1e-5f) platformVelocity = d / Time.deltaTime;
            }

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
            lastWishDir = wishDir;

            float dbg0 = velocity.magnitude;
            simPos = motor.Depenetrate(simPos, ref velocity);
            DebugLossDepen += Mathf.Max(0f, dbg0 - velocity.magnitude);

            UpdateGround(minY);
            if (grounded) ClearSurf();
            else ProbeSurf(minY);
            UpdateCrouch();
            UpdateSlide();
            UpdateRun(dt);
            TryJump(); // before friction: a jump on the landing tick skips friction entirely (bunny hop)

            if (grounded)
            {
                if (sliding) SlideMove(wishDir, wishMag, dt);
                else GroundMove(wishDir, wishMag, dt);
            }
            else
            {
                float dbg2 = velocity.magnitude;
                AirMove(wishDir, wishMag, dt);
                DebugGainBoost += velocity.magnitude - dbg2;
            }

            if (velocity.sqrMagnitude > s.maxVelocity * s.maxVelocity)
                velocity = velocity.normalized * s.maxVelocity;

            var result = new MoveResult();
            Vector3 preMoveVelocity = velocity;
            Vector3 preMovePos = simPos;
            float dbg1 = velocity.magnitude;
            simPos = motor.Move(simPos, ref velocity, dt, minY, s.overbounce, ref result);
            DebugLossMove += Mathf.Max(0f, dbg1 - velocity.magnitude);

            // Anti-tunnelling guard: the capsule's centre can never legally cross a surface. If it did
            // (a sweep missed a face it started touching), undo this tick's move and stop into that face.
            float centre = motor.Height * 0.5f;
            if (motor.SegmentBlocked(preMovePos + Vector3.up * centre, simPos + Vector3.up * centre, out var tunnelHit))
            {
                simPos = preMovePos;
                float intoFace = Vector3.Dot(velocity, tunnelHit.normal);
                if (intoFace < 0f) velocity -= tunnelHit.normal * intoFace;
                TunnelGuardTrips++;
            }

            // Riding a designated surf surface: remember the contact (kept through seams by the grace time).
            if (result.hitSteepSurface && result.steepCollider != null && !grounded)
            {
                var surf = result.steepCollider.GetComponent<SurfSurface>();
                if (surf != null) { SetSurfContact(surf, result.steepNormal); surfTouching = true; }
            }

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

            SurfNormal = result.hitSteepSurface ? result.steepNormal : IsOnSurfSurface ? surfContactNormal : Vector3.zero;
            CurrentState = grounded
                ? (sliding ? State.Sliding : State.Grounded)
                : (result.hitSteepSurface || IsOnSurfSurface ? State.Surfing : State.Air);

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
                    groundCollider = g.collider;
                    if (g.collider != cachedPlatformCollider)
                    {
                        cachedPlatformCollider = g.collider;
                        groundPlatform = g.collider != null ? g.collider.GetComponentInParent<MovingPlatform>() : null;
                    }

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
                hasLastWall = false; // landing makes every wall usable again
            }
            else
            {
                groundNormal = Vector3.up;
                groundCollider = null;
            }
            pendingImpact = 0f;
        }

        // ---- Surf surfaces ----------------------------------------------------

        void SetSurfContact(SurfSurface surf, Vector3 normal)
        {
            activeSurf = surf;
            surfContactNormal = normal;
            surfContactUntil = simTime + settings.surfContactGrace;
        }

        void ClearSurf()
        {
            activeSurf = null;
            surfTouching = false;
            surfContactUntil = -999f;
        }

        /// <summary>
        /// Looks for a designated surf face right next to the capsule (along the last face normal, or down).
        /// Keeps the ride continuous over seams and closes tiny gaps so the rider doesn't bounce or jitter.
        /// </summary>
        void ProbeSurf(float minY)
        {
            var s = settings;
            surfTouching = false;
            if (simTime < surfStickLockUntil) return;
            bool recent = simTime <= surfContactUntil;
            // Look along the last face normal first; after crossing the ridge line that face is gone, so look down.
            if (!(recent && TryFindSurfFace(-surfContactNormal, minY, out var hit, out var n, out var surf, out var dir))
                && !TryFindSurfFace(Vector3.down, minY, out hit, out n, out surf, out dir))
                return;

            SetSurfContact(surf, n);
            surfTouching = true;
            float away = Vector3.Dot(velocity, n);
            if (away < s.surfDetachSpeed)
            {
                // Stick: close the gap, and turn any small outward drift back onto the face WITHOUT losing speed
                // (like running over a crest: the direction follows the surface, the speed is kept).
                if (hit.distance > motor.skinWidth) simPos += dir * (hit.distance - motor.skinWidth);
                if (away > 0f)
                {
                    float speed = velocity.magnitude;
                    Vector3 onFace = Vector3.ProjectOnPlane(velocity, n);
                    DebugLossStick += speed - onFace.magnitude;
                    if (onFace.sqrMagnitude > 1e-6f) velocity = onFace.normalized * speed;
                }
            }
        }

        bool TryFindSurfFace(Vector3 dir, float minY, out RaycastHit hit, out Vector3 n, out SurfSurface surf, out Vector3 usedDir)
        {
            usedDir = dir;
            n = Vector3.up;
            surf = null;
            if (!motor.Sweep(simPos, dir, settings.surfStickDistance + motor.skinWidth, out hit)) return false;
            n = motor.RefinedNormal(hit);
            if (n.y <= 0.05f || n.y >= minY) return false; // only steep, upward-facing faces are surf faces
            surf = hit.collider.GetComponent<SurfSurface>(); // the riding surface itself, never its inner core
            return surf != null;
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

        /// <summary>Running (double-tap W): blends the ground speed target toward sprintSpeed and back.</summary>
        void UpdateRun(float dt)
        {
            var s = settings;
            bool run = input.RunHeld && !crouched;
            float step = dt / Mathf.Max(0.01f, s.sprintBlendTime);
            runBlend = Mathf.MoveTowards(runBlend, run ? 1f : 0f, step);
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
            {
                sliding = false;
                slideBoostLeft = 0f;
            }

            // Only the slide key starts a slide. Shift is a slow crouch and never adds speed.
            if (!sliding && crouched && input.SlideHeld && grounded && speed >= s.slideStartSpeed)
            {
                sliding = true;
                float boost = Mathf.Min(s.slideBoost, Mathf.Max(0f, s.slideBoostMaxSpeed - speed));
                if (boost > 0f && simTime >= nextSlideBoostTime)
                {
                    // The surge is spread over a short ramp (see ApplySlideBoost): it feels like acceleration.
                    slideBoostLeft = boost;
                    slideBoostRate = boost / Mathf.Max(0.01f, s.slideBoostRampTime);
                    nextSlideBoostTime = simTime + s.slideBoostCooldown;
                }
                SlideStarted?.Invoke();
            }
        }

        void ApplySlideBoost(float dt)
        {
            if (slideBoostLeft <= 0f) return;
            Vector3 planar = Vector3.ProjectOnPlane(velocity, groundNormal);
            if (planar.sqrMagnitude < 0.25f) { slideBoostLeft = 0f; return; }
            float add = Mathf.Min(slideBoostLeft, slideBoostRate * dt);
            velocity += planar.normalized * add;
            slideBoostLeft -= add;
        }

        void TryJump()
        {
            var s = settings;
            float sincePress = simTime - lastJumpPressTime;
            bool buffered = sincePress <= s.jumpBufferTime;
            bool coyote = !grounded && !jumpedSinceGrounded && simTime - lastGroundedTime <= s.coyoteTime;

            // In the air (no coyote), away from surf faces: a wall jump, with its own (longer) buffer.
            if (!grounded && !coyote && !IsOnSurfSurface)
            {
                if (sincePress <= s.wallJumpBufferTime) TryWallJump();
                return;
            }

            bool want = buffered || (s.autoBhop && input.JumpHeld);
            if (!want) return;
            float jv = s.JumpVelocity;

            // Surf jump: kick off the face (outward and up) to transfer between fins or bail out cleanly.
            if (!grounded && !coyote && IsOnSurfSurface)
            {
                velocity += surfContactNormal * (jv * s.surfJumpNormalPush) + Vector3.up * (jv * s.surfJumpUpPush);
                ClearSurf();
                surfStickLockUntil = simTime + 0.25f;
                lastJumpPressTime = -999f;
                Jumped?.Invoke();
                return;
            }
            if (!grounded && !coyote) return;
            // Leaving moving ground keeps its motion (you jump off a lift with the lift's speed).
            if (grounded && groundPlatform != null) velocity += platformVelocity;
            velocity.y = s.addJumpToUpwardVelocity ? Mathf.Max(velocity.y, 0f) + jv : jv;

            grounded = false;
            groundNormal = Vector3.up;
            jumpedSinceGrounded = true;
            groundLockoutUntil = simTime + s.jumpGroundLockout;
            lastJumpPressTime = -999f;
            Jumped?.Invoke();
        }

        // ---- Wall jump ---------------------------------------------------------

        static readonly Vector3[] WallProbeDirs = BuildWallProbeDirs();
        static Vector3[] BuildWallProbeDirs()
        {
            var d = new Vector3[12];
            for (int i = 0; i < d.Length; i++)
            {
                float a = i * Mathf.PI * 2f / d.Length;
                d[i] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            }
            return d;
        }

        /// <summary>Finds the nearest jumpable wall within reach (vertical, not a surf face, not the same facing as the last wall).</summary>
        bool WallJumpPossible(out Vector3 wallNormal, out Collider wall)
        {
            var s = settings;
            wallNormal = Vector3.zero;
            wall = null;
            if (!s.wallJumpEnabled || grounded || IsOnSurfSurface) return false;
            if (simTime - lastWallJumpTime < s.wallJumpCooldown) return false;
            float best = float.MaxValue;
            foreach (var dir in WallProbeDirs)
            {
                if (!motor.Sweep(simPos, dir, s.wallJumpReach + motor.skinWidth, out var hit)) continue;
                Vector3 n = motor.RefinedNormal(hit);
                if (Mathf.Abs(n.y) > s.wallMaxNormalY) continue;              // floors, ceilings, slopes
                Vector3 nh = new Vector3(n.x, 0f, n.z);
                if (nh.sqrMagnitude < 1e-4f) continue;
                nh.Normalize();
                if (Vector3.Dot(nh, -dir) < 0.5f) continue;                     // grazing contact, not a wall in front of this probe
                if (hit.collider.GetComponent<SurfSurface>() != null) continue; // surf faces have their own jump
                if (hasLastWall && Vector3.Angle(nh, lastWallNormal) < s.wallJumpSameWallAngle) continue;
                if (hit.distance < best)
                {
                    best = hit.distance;
                    wallNormal = nh;
                    wall = hit.collider;
                }
            }
            return wall != null;
        }

        void TryWallJump()
        {
            if (!WallJumpPossible(out var n, out _)) return;
            var s = settings;
            Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
            // Keep the speed you had along the wall (momentum), drop anything going into it.
            Vector3 along = (horizontal - n * Vector3.Dot(horizontal, n)) * s.wallJumpKeepAlongWall;
            // A small boost along the wall toward where you steer (or along your travel if not steering).
            Vector3 wishAlong = lastWishDir - n * Vector3.Dot(lastWishDir, n);
            Vector3 boostDir = wishAlong.sqrMagnitude > 0.04f ? wishAlong.normalized
                             : along.sqrMagnitude > 0.25f ? along.normalized : Vector3.zero;
            Vector3 newHorizontal = along + n * s.wallJumpPush + boostDir * s.wallJumpForwardBoost;
            velocity = newHorizontal + Vector3.up * Mathf.Max(s.wallJumpUpSpeed, velocity.y);

            lastWallNormal = n;
            hasLastWall = true;
            lastWallJumpTime = simTime;
            airBoostUntil = simTime + s.wallJumpAirBoostTime;
            lastJumpPressTime = -999f;
            WallJumpCount++;
            WallJumped?.Invoke();
            Jumped?.Invoke();
        }

        // ---------------------------------------------------------------------
        void GroundMove(Vector3 wishDir, float wishMag, float dt)
        {
            var s = settings;
            // No movement key held at walking/running speeds: brake quickly (but smoothly) instead of gliding.
            // Faster ground contact (a surf exit or a bunny-hop landing) keeps the normal friction.
            bool stopping = wishMag < 0.01f && velocity.magnitude <= s.walkStopMaxSpeed;
            ApplyFriction(stopping ? Mathf.Max(s.friction, s.walkStopFriction) : s.friction, dt);
            float moveSpeed = crouched ? s.crouchSpeed : Mathf.Lerp(s.runSpeed, Mathf.Max(s.runSpeed, s.sprintSpeed), runBlend);
            float wishSpeed = moveSpeed * wishMag;
            Accelerate(OnPlane(wishDir, groundNormal), wishSpeed, s.groundAcceleration, dt);
        }

        void SlideMove(Vector3 wishDir, float wishMag, float dt)
        {
            var s = settings;
            ApplyFriction(s.slideFriction, dt);
            ApplySlideBoost(dt);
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
            var surf = ActiveSurf;
            // Just after a wall jump, air control is stronger for a moment (like leaping off a rooftop).
            float cap = surf != null ? s.surfAirSpeedCap : simTime < airBoostUntil ? s.wallJumpAirBoostCap : s.airSpeedCap;
            AirAccelerate(wishDir, s.runSpeed * wishMag, s.airAcceleration, cap, dt);

            if (surf == null)
            {
                velocity.y -= s.gravity * dt;
                return;
            }

            // On a designated surf face, gravity is split in two:
            //  - the part pressing you INTO the face stays at full strength (that's your grip),
            //  - the part pulling you DOWN the face is reduced (gravityScale): you hold your line instead of
            //    sliding off the bottom. A little adhesion keeps you on the face through curves at speed.
            Vector3 n = surfContactNormal;
            Vector3 g = Vector3.down * s.gravity;
            Vector3 gInto = n * Vector3.Dot(g, n);
            Vector3 gDownFace = g - gInto;
            velocity += (gInto + gDownFace * surf.gravityScale) * dt;
            if (surfTouching)
            {
                // Pull toward the face, but never along the direction of travel (adhesion must not brake).
                Vector3 pull = -n;
                if (velocity.sqrMagnitude > 1f) pull = Vector3.ProjectOnPlane(pull, velocity.normalized);
                velocity += pull * (surf.adhesion * dt);
            }

            // Speed builds along the fin (horizontal direction of travel, kept on the face plane).
            Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
            Vector3 along = Vector3.ProjectOnPlane(horizontal, n);
            float speed = velocity.magnitude;
            if (along.sqrMagnitude > 1f && speed < surf.boostMaxSpeed)
                velocity += along.normalized * Mathf.Min(surf.acceleration * dt, surf.boostMaxSpeed - speed);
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
            ClearSurf();
            slideBoostLeft = 0f;
            hasLastWall = false;
            airBoostUntil = -999f;
            groundCollider = cachedPlatformCollider = null;
            groundPlatform = null;
            platformVelocity = Vector3.zero;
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

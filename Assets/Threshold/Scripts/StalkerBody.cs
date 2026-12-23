using UnityEngine;

namespace Vanth.Threshold
{
    /// <summary>
    /// The stalker's body, posed in code every frame (no Animator: every movement answers to what the creature is
    /// doing this instant, so it can never play the wrong clip, and the planted hands and feet never slide).
    ///
    /// Everything is solved in a moving frame (Fp, Fr): the floor under the brain's anchor normally, a wall or the
    /// underside of a lintel when it climbs (StalkerBody.Surfaces.cs). The same gait, limbs and postures work on any
    /// surface; "up" is the surface's normal.
    ///
    /// Postures (StalkerBody.Postures.cs), blended, never cut:
    ///  - Upright: the tall uneven prowl, search, stalk crouch, run, poses (listen, peek, lean in, reach, roar, found,
    ///    asleep). Dropping to all fours and rising are crossfades of the whole body with the limbs replanted.
    ///  - Quad: on all fours. Slow, a low spider crawl (lateral-sequence walk, elbows splayed up and out, spine
    ///    snaking); fast, a rotary gallop (spine flexing and extending, hands and feet in pairs, the head held level
    ///    and locked on what it hunts). On walls and ceilings it is always Quad.
    ///  - Bridge: belly up, back arched, hands and feet on the stone, head hanging back upside down and looking where
    ///    it goes: it scuttles head first. Entered and left by rolling over in a short hop (a flip), from Quad.
    ///
    /// Limbs (StalkerBody.Limbs.cs): up to four contacts, each nailed down while it bears weight, swinging along an
    /// arc to where the body will be when it lands, two-bone IK with posture-specific knee and elbow directions.
    /// Strides and duty follow the speed; skids slide the planted limbs (that is what a skid is).
    ///
    /// Always: never completely still unless it means to be (breath, a shoulder settling, a hand twitching, the head
    /// holding and then moving somewhere new, involuntary jerks), with long moments of total stillness.
    ///
    /// `head` is the AI's eye and carries the voice: it is kept exactly on the visible head (`headBone`) every frame,
    /// so the creature sees from where its head really is: low when it gallops, high on a wall, upside down.
    /// </summary>
    [DisallowMultipleComponent]
    public partial class StalkerBody : MonoBehaviour
    {
        public enum Gait { Walk, Search, Stalk, Run, Sprint }
        public enum Posture { Upright, Quad, Bridge }

        public Transform hips, spine, chest, neck, head;
        public Transform shoulderL, shoulderR, upperArmL, upperArmR, foreArmL, foreArmR, handL, handR;
        public Transform thighL, thighR, shinL, shinR, footL, footR;
        public float hipHeight = 1.78f;
        public float walkStride = 2.0f, runStride = 3.3f;
        public AudioSource[] stepSources = new AudioSource[0];
        public AudioLowPassFilter[] stepFilters = new AudioLowPassFilter[0];
        public AudioSource voice;
        public MazeGraph graph;
        public Transform listener;
        [Tooltip("The skinned body (face shape keys MouthOpen, MouthWarp, Sockets, Tension, JawDrop). Found in children when empty.")]
        public SkinnedMeshRenderer skin;
        [Tooltip("The right leg swings this much less than the left: a wrong, uneven walk.")]
        public float gaitLimp = 0.1f;
        [Tooltip("The visible head (skinned). `head` (the AI's eye and the voice) is kept on it.")]
        public Transform headBone;
        public Transform legacyHips, legacySpine, legacyChest, legacyNeck;
        public float legacyHipHeight = 1.82f;

        [Header("Gait")]
        [Tooltip("Stride (one full cycle) at a standstill and per m/s of speed; capped. Upright.")]
        public float strideBase = 1.05f, stridePerSpeed = 0.5f, strideMax = 4.6f;
        [Tooltip("How high a swinging foot lifts (m): walking / running.")]
        public float liftWalk = 0.16f, liftRun = 0.42f;
        [Tooltip("Feet apart (m, each side of the middle).")]
        public float footWidth = 0.15f;
        [Tooltip("Upright and sprinting, above this acceleration (m/s²) its hands come down and push off the floor.")]
        public float handPlantAccel = 2.5f;
        [Range(0, 1)] public float handPlantChance = 0.3f;

        [Header("Postures")]
        [Tooltip("Seconds to drop from upright to all fours, and to rise again.")]
        public float dropTime = 0.42f, riseTime = 0.55f;
        [Tooltip("Seconds for the roll-over between all fours and the bridge.")]
        public float flipTime = 0.5f;
        [Tooltip("Hip height on all fours: crawling low / galloping (m).")]
        public float quadCrawlHip = 0.95f, quadGallopHip = 1.22f;
        [Tooltip("Hip height in the bridge (m).")]
        public float bridgeHip = 1.02f;
        [Tooltip("Speed (m/s) at which the crawl has fully become a gallop (from 40% of this).")]
        public float gallopSpeed = 9f;
        [Tooltip("Galloping, how far the spine flexes and extends with each bound (degrees).")]
        public float gallopFlex = 11f;

        [Header("Sounds (assigned by the installer; synthesized ones are used when empty)")]
        public AudioClip[] handPlantClips = new AudioClip[0];
        public AudioClip[] skidClips = new AudioClip[0];
        public AudioClip[] dragClips = new AudioClip[0];

        /// <summary>A foot came down (where, how hard 0..1).</summary>
        public event System.Action<Vector3, float> FootPlanted;
        public event System.Action<Vector3> HandPlanted;
        public event System.Action<Vector3> Skidded;

        public int Steps { get; private set; }
        public int HandPlants { get; private set; }
        public int Skids { get; private set; }
        public int Stumbles { get; private set; }
        public int Flips { get; private set; }
        /// <summary>Largest distance a planted foot or hand moved while planted, since the last reset (m): should stay ~0.</summary>
        public float MaxPlantedSlip { get; set; }
        /// <summary>Largest angle any bone turned in one frame, since the last reset (degrees): pops show here.</summary>
        public float MaxBoneStep { get; set; }
        /// <summary>For tests: the fastest any tracked bone turned, in the body's frame (degrees a second).</summary>
        public float MaxBoneSpeed { get; set; }
        public string WorstBone { get; set; } = "";
        /// <summary>Set by StalkerVoice while it growls: a tremor runs through the head and chest.</summary>
        public bool Growling { get; set; }
        public Gait CurrentGait => gait;
        public float Crouch => crouch;
        /// <summary>The posture it is in (or moving into); Quadness/Bridgeness say how far.</summary>
        public Posture CurrentPosture => xQuad < 0.5f ? Posture.Upright : (bFlip >= 0.5f ? Posture.Bridge : Posture.Quad);
        public float Quadness => xQuad;
        public float Bridgeness => bFlip * xQuad;
        public bool Flipping => flipping;
        /// <summary>Where the body touches the world (its frame's origin): the floor under it, a wall, a ceiling.</summary>
        public Vector3 ContactPosition => Fp;
        /// <summary>The body's "up" (the surface normal under it).</summary>
        public Vector3 SurfaceUp => Fr * Vector3.up;

        // ---- inputs
        Gait gait = Gait.Walk; float speed, accel, lastSpeed; Vector3 nextPoint;
        Vector3 listenDir, reachDir;
        Vector3 reachPoint; bool hasReachPoint;
        enum Pose { None, Peek, LeanIn, Ground, Found }
        Pose pose; float poseUntil; Vector3 poseTarget;
        Posture wantPosture = Posture.Upright;
        Vector3 lockTarget; float lockUntil = -1f;    // something it stares at while it moves (the player, in a chase)

        // ---- blends
        float runBlend, sprintBlend, stalkBlend, searchBlend, crouch, lean, listenBlend, reachBlend, roarBlend, roarUntil;
        float dormant, wakeT = 1f, wakeDur = 2f; bool startled;
        float skid, skidCooldown, stumble, found, landing;
        float yawRate, lastYaw, turnLean;
        Vector3 velocity, lastFp; bool hasLast;

        // ---- the frame (where the body is and which way is up for it)
        Vector3 Fp; Quaternion Fr = Quaternion.identity;
        Vector3 Up => Fr * Vector3.up;
        Vector3 Fw => Fr * Vector3.forward;
        Vector3 Rt => Fr * Vector3.right;

        // ---- life
        float twitchAt, twitchUntil; Vector3 twitch; float scanSeed;
        float holdUntil, scanSpeed = 0.5f, chestTurn, headCounter, handTwitchAt = -10f, handTwitchSide;
        Vector2 scanTarget, scanNow, scanVel, shoulderTarget, shoulderNow;
        float stillUntil, stillAt, snapAt, snapUntil; Vector2 snap;
        Vector3 jerkNow; Vector2 snapNow;
        Quaternion headLocalPrev = Quaternion.identity; bool headInit; Vector3 headUpPrev = Vector3.up;
        [Tooltip("Fastest the head can turn on the neck (degrees a second).")]
        public float headMaxSpeed = 820f;
        float neckShift, neckShiftTarget, neckShiftAt;
        Quaternion aimSmooth = Quaternion.identity; bool aimInit;
        int stepIndex;
        Stalker brain;
        bool ready;

        void Start()
        {
            brain = GetComponent<Stalker>();
            Fp = transform.position; Fr = transform.rotation;
            lastYaw = transform.eulerAngles.y;
            InitLimbs();
            FindFace();
            if (listener == null && Camera.main) listener = Camera.main.transform;
            scanSeed = Random.value * 100f; twitchAt = Time.time + Random.Range(1f, 4f); stillAt = Time.time + Random.Range(6f, 14f);
            snapAt = Time.time + Random.Range(5f, 12f);
        }

        // ================================================================== requests from the brain
        /// <summary>It has seen you: it rears up and screams, arms out, the face aimed at you, then drops into the run.</summary>
        public void Roar(Vector3 dir, float seconds) { listenDir = dir; listenBlend = 1f; roarUntil = Time.time + seconds; EndPose(); }

        /// <summary>Old entry point (speed and whether it is chasing).</summary>
        public void Drive(float s, bool running) => Locomote(s, running ? (s > 11f ? Gait.Sprint : Gait.Run) : Gait.Walk, transform.position + transform.forward);

        public void Locomote(float s, Gait g, Vector3 next)
        {
            speed = s; gait = g; nextPoint = next;
            if (s > 0.3f) listenBlend = Mathf.MoveTowards(listenBlend, 0f, Time.deltaTime * 2f);
        }

        /// <summary>Which posture the brain wants now (the body gets there smoothly, through Quad for the bridge).</summary>
        public void SetPosture(Posture p) { wantPosture = p; }

        /// <summary>Keeps the head on a point for a while (the player it chases).</summary>
        public void LockOn(Vector3 point, float seconds) { lockTarget = point; lockUntil = Time.time + seconds; }

        public void Listen(Vector3 dir)
        {
            listenDir = dir; listenBlend = 1f;
            if (voice && !voice.isPlaying && Random.value < 0.25f) { voice.clip = ThresholdSfx.Creak(); voice.pitch = Random.Range(0.85f, 1.1f); voice.Play(); }
        }
        public void Reach(Vector3 dir) { reachDir = dir; hasReachPoint = false; }
        public void ReachTo(Vector3 point) { reachPoint = point; hasReachPoint = true; reachDir = point - transform.position; reachDir.y = 0f; }
        public void EndReach() { reachDir = Vector3.zero; hasReachPoint = false; }
        /// <summary>Leans out with the head round a corner, in that direction.</summary>
        public void Peek(Vector3 dir, float seconds) { pose = Pose.Peek; poseUntil = Time.time + seconds; poseTarget = transform.position + dir.normalized * 3f + Vector3.up * 2.4f; }
        /// <summary>Leans in and puts its face to something (a cabinet's slats, a recess) and listens.</summary>
        public void InspectAt(Vector3 point, float seconds) { pose = Pose.LeanIn; poseUntil = Time.time + seconds; poseTarget = point; }
        /// <summary>Gets down over a point on the floor (or under a low slab), one hand on the stone.</summary>
        public void InspectGround(Vector3 point, float seconds) { pose = Pose.Ground; poseUntil = Time.time + seconds; poseTarget = point; }
        /// <summary>Found someone: the head snaps to them, the mouth opens all the way, the arms come up.</summary>
        public void Found(Vector3 dir) { pose = Pose.Found; poseUntil = Time.time + 2f; poseTarget = transform.position + dir; found = 0f; }
        public void EndPose() { if (pose != Pose.Found) pose = Pose.None; }
        /// <summary>For tests: wide awake at once.</summary>
        public void Debug_Awake() { dormant = 0f; wakeT = 1f; }
        public void SetDormant(bool on) { if (on) { dormant = 1f; wakeT = 1f; } else if (dormant > 0.01f && wakeT >= 1f) Wake(false); }
        public void Wake(bool isStartled) { startled = isStartled; wakeDur = isStartled ? 1.6f : 2.6f; wakeT = 0f; }
        public void Skid()
        {
            if (Time.time < skidCooldown) return;
            skidCooldown = Time.time + 0.9f; skid = 1f; Skids++;
            Play(skidClips, null, Fp, 0.8f, Random.Range(0.9f, 1.1f));
            Skidded?.Invoke(Fp);
            if (speed > 12f && Random.value < 0.22f) Stumble();
        }
        public void Stumble() { stumble = 1f; Stumbles++; }

        static Quaternion E(float x, float y, float z) => Quaternion.Euler(x, y, z);

        // ================================================================== per frame
        void LateUpdate()
        {
            if (!ready) return;
            float dt = Mathf.Max(Time.deltaTime, 1e-4f), t = Time.time;

            // ---- where the body is: on the anchor, or riding a surface route
            UpdateFrame(dt);
            Vector3 v = hasLast ? (Fp - lastFp) / dt : Vector3.zero; lastFp = Fp; hasLast = true;
            if (v.magnitude > 40f)                                  // a teleport (ResetTo, sent away after a catch): limbs down where it now stands
            {
                v = Vector3.zero; velocity = Vector3.zero;
                ReplantAll(); ResetGuard();
            }
            velocity = Vector3.Lerp(velocity, v, 1f - Mathf.Exp(-dt * 12f));
            float yaw = transform.eulerAngles.y;
            yawRate = Mathf.Lerp(yawRate, Mathf.DeltaAngle(lastYaw, yaw) / dt, 1f - Mathf.Exp(-dt * 8f)); lastYaw = yaw;
            accel = Mathf.Lerp(accel, (speed - lastSpeed) / dt, 1f - Mathf.Exp(-dt * 6f)); lastSpeed = speed;

            // ---- blends toward what it is doing
            float k = 1f - Mathf.Exp(-dt * 4f);
            bool running = gait == Gait.Run || gait == Gait.Sprint;
            runBlend = Mathf.Lerp(runBlend, running ? Mathf.Clamp01(speed / 6f) : 0f, k);
            sprintBlend = Mathf.Lerp(sprintBlend, gait == Gait.Sprint ? Mathf.Clamp01((speed - 8f) / 6f) : 0f, k);
            stalkBlend = Mathf.Lerp(stalkBlend, gait == Gait.Stalk ? 1f : 0f, k * 0.6f);
            searchBlend = Mathf.Lerp(searchBlend, gait == Gait.Search ? 1f : 0f, k * 0.6f);
            if (pose != Pose.None && t > poseUntil) pose = Pose.None;
            float poseGround = pose == Pose.Ground ? 1f : 0f, poseLean = pose == Pose.LeanIn ? 1f : pose == Pose.Peek ? 0.6f : 0f;
            reachBlend = Mathf.MoveTowards(reachBlend, reachDir != Vector3.zero ? 1f : 0f, dt * 1.8f);
            float roarTarget = t < roarUntil ? 1f : 0f;
            roarBlend = Mathf.MoveTowards(roarBlend, roarTarget, dt * (roarTarget > roarBlend ? 6f : 3f));
            float roar = Mathf.SmoothStep(0f, 1f, roarBlend);
            found = pose == Pose.Found ? Mathf.MoveTowards(found, 1f, dt * 7f) : Mathf.MoveTowards(found, 0f, dt * 3f);
            // dormant: folded; waking: unfolds (startled: jerkily)
            if (wakeT < 1f) { wakeT = Mathf.Min(1f, wakeT + dt / wakeDur); float w = Mathf.SmoothStep(0f, 1f, wakeT); if (startled) w = Mathf.Clamp01(w + (Mathf.PerlinNoise(t * 9f, 3f) - 0.5f) * 0.25f * (1f - wakeT)); dormant = 1f - w; }
            float crouchTarget = Mathf.Max(stalkBlend * 0.38f, poseGround * 0.62f, dormant * 0.95f, skid * 0.25f, searchBlend * 0.08f);
            crouch = Mathf.Lerp(crouch, crouchTarget, 1f - Mathf.Exp(-dt * (poseGround > 0f ? 3f : 5f)));
            lean = Mathf.Lerp(lean, poseLean, 1f - Mathf.Exp(-dt * 3f));
            skid = Mathf.MoveTowards(skid, 0f, dt * 1.8f);
            stumble = Mathf.MoveTowards(stumble, 0f, dt * 2.2f);
            landing = Mathf.MoveTowards(landing, 0f, dt * 3.5f);
            turnLean = Mathf.Lerp(turnLean, Mathf.Clamp(-yawRate * speed * 0.004f, -1f, 1f), 1f - Mathf.Exp(-dt * 6f));
            float moving = Mathf.Clamp01(velocity.magnitude / 0.8f);

            // ---- which posture, and how far into it
            UpdatePosture(dt, roar);

            // ---- life: twitches, holds, stillness, sudden turns
            Life(t, dt, moving, roar);
            float jerkW = t < twitchUntil ? 1f : Mathf.Exp(-(t - twitchUntil) * 7f);
            // a twitch is sudden, but it is a movement: it gets there in a few hundredths of a second, never in one frame
            Vector3 jerkTarget = twitch * jerkW * (1f - roar) * (1f - dormant * 0.7f);
            jerkNow = Vector3.Lerp(jerkNow, jerkTarget, 1f - Mathf.Exp(-dt * 38f));
            Vector3 jerk = jerkNow;
            snapNow = Vector2.Lerp(snapNow, snap * SnapW(t), 1f - Mathf.Exp(-dt * 16f));
            bool still = t < stillUntil && moving < 0.05f && listenBlend < 0.2f && roar < 0.01f && pose == Pose.None;
            float lifeAmt = still ? 0.05f : 1f;
            float breatheRate = Mathf.Lerp(0.7f, 2.6f, Mathf.Max(runBlend, xQuad * 0.6f)) * (dormant > 0.5f ? 0.55f : 1f);
            float breathe = Mathf.Sin(t * breatheRate) * Mathf.Lerp(1.5f, 3f, runBlend) * (1f + dormant * 1.5f) * lifeAmt;
            float shake = (Mathf.PerlinNoise(t * 38f, 1f) - 0.5f) * (roar * 7f + (Growling ? 3f : 0f) + found * 6f);
            float idle = (1f - moving) * (1f - listenBlend) * (1f - reachBlend) * (1f - roar) * lifeAmt;

            // ---- the gait clock and the limbs' plans (before the torso: the torso follows the limbs' rhythm)
            Clock(dt);
            float cyclePhase = Mathf.Repeat(cycle, 1f);

            // ---- torso: hips, spine, chest, from the blended postures
            ComposeTorso(t, dt, moving, roar, breathe, shake, poseGround, cyclePhase);

            // ---- legs and hands (plants, swings, IK; the hips come down if a leg cannot reach)
            Limbs(dt, t);

            // ---- shoulders: their own rhythm, out of step; settle somewhere new when it stands (upright only)
            float wU = 1f - xQuad;
            float shRoll = Mathf.Sin(cyclePhase * Mathf.PI + 1.3f) * (5f + 8f * runBlend) * moving;
            float hunch = 8f * stalkBlend + 12f * sprintBlend + 6f * dormant;
            if (shoulderL) shoulderL.localRotation = Quaternion.Slerp(E(-8f, 0f, 6f), E(shoulderNow.x * idle - hunch * 0.5f, 0f, -shRoll + shoulderNow.y * idle - 10f * roar + hunch), wU);
            if (shoulderR) shoulderR.localRotation = Quaternion.Slerp(E(-8f, 0f, -6f), E(-shoulderNow.x * 0.6f * idle - hunch * 0.5f, 0f, -shRoll * 0.7f - shoulderNow.y * 0.5f * idle + 10f * roar - hunch * 1.2f), wU);

            // ---- arms: upright swing (FK), then hands to the stone (IK) as far as the posture asks
            Arms(t, dt, roar, jerk, cyclePhase, moving);

            // ---- neck and head: aimed, held against the body, with its own life
            HeadAndNeck(t, dt, moving, roar, shake, jerk, idle, cyclePhase);

            // ---- the AI's eye and the voice ride on the real head
            if (head && headBone && head != headBone) head.SetPositionAndRotation(headBone.position, headBone.rotation);
            Face(t, dt, roar, moving);
            PoseGuard(dt);
            TrackBoneSteps();
        }

        // ================================================================== head and neck
        /// <summary>From `from` toward `to` by at most maxDeg, always the short way round (the two signs of a quaternion are the same turn).</summary>
        static Quaternion Toward(Quaternion from, Quaternion to, float maxDeg)
        {
            if (Quaternion.Dot(from, to) < 0f) to = new Quaternion(-to.x, -to.y, -to.z, -to.w);
            float ang = Quaternion.Angle(from, to);
            if (ang <= maxDeg || ang < 1e-3f) return to;
            return Quaternion.Slerp(from, to, maxDeg / ang);
        }

        void HeadAndNeck(float t, float dt, float moving, float roar, float shake, Vector3 jerk, float idle, float cyclePhase)
        {
            var hd = headBone ? headBone : head;
            if (!neck || !hd || !chest) return;
            Vector3 eyeP = hd.position;
            Vector3 u = Up, f = Fw;
            // what it looks at, in world: the pose's target, the one it hunts, the sound, the way ahead
            Vector3 look; float aimW;
            if (pose == Pose.Found || pose == Pose.LeanIn || pose == Pose.Ground || pose == Pose.Peek) { look = poseTarget - eyeP; aimW = 1f; }
            else if (t < lockUntil) { look = lockTarget - eyeP; aimW = 1f; }
            else if (roar > 0.01f && listenDir.sqrMagnitude > 0.01f) { look = listenDir.normalized * 4f + Vector3.down * 1.4f; aimW = 1f; }
            else if (listenBlend > 0.01f && listenDir.sqrMagnitude > 0.01f) { look = listenDir.normalized; aimW = listenBlend; }
            else if (perched) { look = PerchLook() - eyeP; aimW = 1f; }
            else
            {
                // moving: the head turns into the next corner before the body does
                Vector3 ahead = Vector3.ProjectOnPlane(nextPoint - Fp, u);
                Vector3 fw = Vector3.ProjectOnPlane(velocity.sqrMagnitude > 0.25f ? velocity : f, u);
                if (fw.sqrMagnitude < 1e-4f) fw = f;
                look = ahead.sqrMagnitude > 0.5f && OnFloor ? Vector3.Slerp(fw.normalized, ahead.normalized, 0.75f) : fw.normalized;
                aimW = Mathf.Max(moving, xQuad);
            }
            if (look.sqrMagnitude < 1e-4f) look = f;

            // which way is the top of its head: upright, with the chest; on all fours, the surface's up; in the bridge,
            // upside down; on a ceiling it turns its face the right way up to look at you (it can)
            float ceiling = Mathf.Clamp01(-Vector3.Dot(u, Vector3.up));
            Vector3 chestUp = chest.rotation * Vector3.up;
            // low, "up" is the chest's back: it rolls with the body into the bridge and out, never guessing which way
            // (on a ceiling the face is turned upright by rolling the head about its own line of sight)
            Vector3 topQ = -(chest.rotation * Vector3.forward);
            float faceUp = ceiling * 0.85f * (1f - Bridgeness);
            if (faceUp > 0.001f && look.sqrMagnitude > 1e-4f) topQ = Quaternion.AngleAxis(180f * faceUp, look.normalized) * topQ;
            Vector3 top = Vector3.Slerp(chestUp, topQ, xQuad);
            // (looking nearly along that "up", it keeps the head's last up instead of guessing: no sudden roll)
            {
                Vector3 ln = look.normalized;
                Vector3 tp = Vector3.ProjectOnPlane(top, ln);
                Vector3 pu = Vector3.ProjectOnPlane(headUpPrev, ln);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.45f, tp.magnitude));
                if (pu.sqrMagnitude < 1e-4f) pu = Vector3.ProjectOnPlane(chest.rotation * Vector3.forward, ln);
                top = tp.sqrMagnitude > 1e-6f ? Vector3.Slerp(pu.normalized, tp.normalized, k) : pu;
            }

            Quaternion chestW = chest.rotation;
            Quaternion neutral = chestW * Quaternion.Slerp(Quaternion.identity, E(-90f, 0f, 0f), xQuad);   // face along the spine when it is horizontal
            Quaternion aim = Quaternion.LookRotation(look.normalized, top.normalized);
            if (!aimInit) { aimSmooth = aim; aimInit = true; }
            float aimRate = roar > 0.1f || found > 0.1f || t < lockUntil ? 16f : Mathf.Lerp(7f, 11f, xQuad);
            aimSmooth = Quaternion.Slerp(aimSmooth, aim, 1f - Mathf.Exp(-dt * aimRate));
            Quaternion target = Quaternion.Slerp(neutral, aimSmooth, aimW);

            // the scan, the snaps, the held tilt, the sideways shift of the neck, the twitches: on top of the aim
            float tilt = (listenBlend * (1f - roar) * 22f + lean * 18f) * Mathf.Sign(Mathf.Sin(scanSeed + Mathf.Floor(t * 0.15f)) + 0.01f);
            neckShift = Mathf.Lerp(neckShift, neckShiftTarget, 1f - Mathf.Exp(-dt * (Mathf.Abs(neckShiftTarget - neckShift) > 8f ? 9f : 2f)));
            float sway = -(Mathf.Sin(cyclePhase * Mathf.PI) * 6f * moving) * (1f - xQuad * 0.7f);
            headCounter = Mathf.Lerp(headCounter, sway, 1f - Mathf.Exp(-dt * 6f));
            float yawOff = scanNow.x * idle + snapNow.x + jerk.y + headCounter;
            float pitchOff = scanNow.y * 0.4f * idle + snapNow.y + jerk.x + shake + 4f * dormant;
            float rollOff = Mathf.Clamp(scanNow.y * 0.6f * idle + tilt * 0.7f - neckShift * 1.4f + jerk.z, -32f, 32f) + shake * 0.5f + Mathf.Sin(t * 0.37f) * 2f * listenBlend;
            target = target * E(pitchOff, yawOff, rollOff);

            // held against the body: it can look far round (uncannily far), never wring itself backwards
            float maxTurn = Mathf.Lerp(128f, 150f, xQuad);
            Quaternion headW = Toward(neutral, target, maxTurn);
            // and however suddenly it means to move, a head turns at most so fast (relative to the chest, so the body's
            // own turning never drags it): a turn past its limit to the other side sweeps round, never jumps
            Quaternion headLocal = Quaternion.Inverse(neutral) * headW;   // (within its turn limit of neutral: never ambiguous)
            if (headInit)
            {
                // from one side to the other the short way would sweep round behind its head: it goes round by the front
                Quaternion goal = headLocal;
                Quaternion pv = headLocalPrev, hl = headLocal;
                if (Quaternion.Dot(pv, hl) < 0f) hl = new Quaternion(-hl.x, -hl.y, -hl.z, -hl.w);
                if (Quaternion.Angle(Quaternion.identity, Quaternion.Slerp(pv, hl, 0.5f)) > maxTurn + 2f) goal = Quaternion.identity;
                headLocal = Toward(headLocalPrev, goal, headMaxSpeed * dt);
            }
            headLocalPrev = headLocal; headInit = true;
            headW = neutral * headLocal;
            headUpPrev = headW * Vector3.up;
            // the neck takes part of the turn, with its own sideways shift
            // (between the chest and the face-forward neutral, plus part of the turn: never past 180 of the chest, so it never flips)
            Quaternion neckW = Quaternion.Slerp(chestW, neutral, 0.55f) * Quaternion.Slerp(Quaternion.identity, headLocal, 0.45f) * E(0f, 0f, neckShift * 0.6f + tilt * 0.2f);
            neck.rotation = neckW;
            hd.rotation = headW;
        }

        float SnapW(float t) => t < snapUntil ? 1f : Mathf.Exp(-(t - snapUntil) * 1.2f);

        void Life(float t, float dt, float moving, float roar)
        {
            bool hunting = runBlend > 0.5f;
            if (t > twitchAt)
            {
                twitchAt = t + Random.Range(hunting ? 0.8f : 1.5f, hunting ? 2.5f : 5.5f);
                twitchUntil = t + Random.Range(0.18f, 0.4f);
                twitch = new Vector3(Random.Range(-12f, 12f), Random.Range(-24f, 24f), Random.Range(-20f, 20f));
            }
            // total stillness now and then: everything stops, even the breath, for a few seconds
            if (t > stillAt) { stillUntil = t + Random.Range(2f, 4.5f); stillAt = stillUntil + Random.Range(8f, 20f); }
            // a sudden head turn to nothing, held, then back slowly
            if (t > snapAt && moving < 0.5f && roar < 0.01f)
            {
                snapAt = t + Random.Range(7f, 16f); snapUntil = t + Random.Range(0.8f, 2.2f);
                snap = new Vector2(Random.Range(40f, 85f) * (Random.value < 0.5f ? -1f : 1f), Random.Range(-12f, 8f));
            }
            // the neck slides sideways and stays there, like something adjusting itself under the skin
            if (t > neckShiftAt) { neckShiftAt = t + Random.Range(3f, 9f); neckShiftTarget = Random.value < 0.4f ? 0f : Random.Range(-16f, 16f); }
            if (t > holdUntil)
            {
                holdUntil = t + Random.Range(1.2f, 5.5f);
                scanTarget = new Vector2(Random.Range(-45f, 45f), Random.Range(-14f, 14f)) * (Random.value < 0.25f ? 0.15f : 1f);
                scanSpeed = Random.Range(0.25f, 0.9f);
                if (Random.value < 0.35f) shoulderTarget = new Vector2(Random.Range(-5f, 5f), Random.Range(-5f, 5f));
                if (Random.value < 0.3f) { handTwitchAt = t + Random.Range(0f, 1f); handTwitchSide = Random.value < 0.5f ? -1f : 1f; }
            }
            if (t < stillUntil) return;
            scanNow = Vector2.SmoothDamp(scanNow, scanTarget, ref scanVel, scanSpeed, 160f, dt);
            shoulderNow = Vector2.Lerp(shoulderNow, shoulderTarget, 1f - Mathf.Exp(-dt * 1.5f));
        }

        // ================================================================== the pose guard
        [Tooltip("Fastest a limb bone may turn against the body (degrees a second): whatever the solve asks, faster than this\n"
               + "and it would read as a pop, so it gets there over a frame or two instead.")]
        public float poseGuardSpeed = 1600f;
        /// <summary>For tests: how many times the pose guard has had to hold a bone back (an underlying jump in the solve).</summary>
        public int GuardHits { get; set; }
        public float GuardWorst { get; set; }
        public string GuardWorstBone { get; set; } = "";
        Transform[] guarded; Quaternion[] guardPrev; bool guardInit;
        void PoseGuard(float dt)
        {
            if (guarded == null) guarded = new[] { thighL, shinL, thighR, shinR, upperArmL, foreArmL, upperArmR, foreArmR };
            if (guardPrev == null) guardPrev = new Quaternion[guarded.Length];
            float max = poseGuardSpeed * dt;
            Quaternion inv = Quaternion.Inverse(Fr);
            // the solved pose, in world, before anything is held back (a parent's change must not move its child)
            if (guardWant == null) guardWant = new Quaternion[guarded.Length];
            for (int i = 0; i < guarded.Length; i++) if (guarded[i]) guardWant[i] = guarded[i].rotation;
            Quaternion fl = footL ? footL.rotation : Quaternion.identity, fr = footR ? footR.rotation : Quaternion.identity;
            Quaternion hl = handL ? handL.rotation : Quaternion.identity, hr = handR ? handR.rotation : Quaternion.identity;
            bool any = false;
            for (int i = 0; i < guarded.Length; i++)
            {
                var bn = guarded[i]; if (!bn) continue;
                Quaternion local = inv * guardWant[i];
                float ga = guardInit ? Quaternion.Angle(guardPrev[i], local) : 0f;
                if (ga > max) { if (ga > GuardWorst) { GuardWorst = ga; GuardWorstBone = bn.name; } local = Toward(guardPrev[i], local, max); GuardHits++; any = true; }
                if (any) bn.rotation = Fr * local;     // (once one is held, the rest are set again in order, parent first)
                guardPrev[i] = local;
            }
            if (any)
            {
                // the feet and hands keep the turn the solve gave them
                if (footL) footL.rotation = fl; if (footR) footR.rotation = fr;
                if (handL) handL.rotation = hl; if (handR) handR.rotation = hr;
            }
            guardInit = true;
        }
        Quaternion[] guardWant;
        /// <summary>After a teleport: the guard starts again from the pose as it is.</summary>
        void ResetGuard() { guardInit = false; }

        // ================================================================== quality checks (for the tests)
        Transform[] tracked; Quaternion[] trackedPrev; bool trackedInit;
        void TrackBoneSteps()
        {
            if (tracked == null) tracked = new[] { hips, spine, chest, neck, headBone, upperArmL, upperArmR, foreArmL, foreArmR, thighL, thighR, shinL, shinR };
            if (trackedPrev == null) trackedPrev = new Quaternion[tracked.Length];
            for (int i = 0; i < tracked.Length; i++)
            {
                if (!tracked[i]) continue;
                var r = Quaternion.Inverse(Fr) * tracked[i].rotation;   // in the body's frame: the turning of the whole body is not a pop
                if (trackedInit) { float a = Quaternion.Angle(trackedPrev[i], r); if (a > MaxBoneStep) WorstBone = tracked[i].name; MaxBoneStep = Mathf.Max(MaxBoneStep, a); if (Time.deltaTime > 1e-4f) MaxBoneSpeed = Mathf.Max(MaxBoneSpeed, a / Time.deltaTime); }
                trackedPrev[i] = r;
            }
            trackedInit = true;
        }
        /// <summary>For tests: forget the last frame's bone rotations (after a teleport).</summary>
        /// <summary>For tests: a one-line picture of the body now.</summary>
        public string Debug_State()
        {
            var s = new System.Text.StringBuilder();
            s.Append($"xq {xQuad:0.00} bf {bFlip:0.00} flip {(flipping ? flipT.ToString("0.00") : "-")} gal {gallop:0.00} skid {skid:0.00} land {landing:0.00} drop {hipDrop:0.00} v {velocity.magnitude:0.0} cyc {Mathf.Repeat(cycle, 1f):0.00} duty {curDuty:0.00} head {Quaternion.Angle(Quaternion.identity, headLocalPrev):0} |");
            for (int i = 0; i < 4; i++) { var L = limb[i]; if (L.a == null) continue; float sp = L.swinging ? (Time.time - L.swingStart) / Mathf.Max(1e-3f, L.swingDur) : -1f; s.Append($" {i}:{(L.down ? "" : "free")}{(L.swinging ? (L.forced ? "F" : L.early ? "E" : "S") + sp.ToString("0.00") + "/" + L.swingDur.ToString("0.00") : "P")}"); }
            return s.ToString();
        }
        public void ResetBoneSteps() { trackedInit = false; MaxBoneStep = 0f; MaxBoneSpeed = 0f; }

        // ================================================================== the face
        int kOpen = -1, kWarp = -1, kSock = -1, kTense = -1, kJaw = -1;
        float fOpen, fWarp, fSock, fTense, fJaw;
        float evOpen, evWarp, evSock;
        float faceEventAt, faceEventUntil;

        void FindFace()
        {
            if (skin == null) skin = GetComponentInChildren<SkinnedMeshRenderer>();
            var m = skin ? skin.sharedMesh : null;
            if (m == null) return;
            kOpen = m.GetBlendShapeIndex("MouthOpen"); kWarp = m.GetBlendShapeIndex("MouthWarp");
            kSock = m.GetBlendShapeIndex("Sockets"); kTense = m.GetBlendShapeIndex("Tension"); kJaw = m.GetBlendShapeIndex("JawDrop");
            faceEventAt = Time.time + Random.Range(4f, 10f);
        }

        void Face(float t, float dt, float roar, float moving)
        {
            if (kOpen < 0 || skin == null) return;
            if (t > faceEventAt)
            {
                int kind = Random.Range(0, 3);
                evOpen = kind == 0 ? Random.Range(0.25f, 0.55f) : 0f;
                evWarp = kind == 1 ? Random.Range(-0.7f, 0.9f) : 0f;
                evSock = kind == 2 ? Random.Range(0.4f, 0.8f) : 0f;
                faceEventUntil = t + Random.Range(1.5f, 4f);
                faceEventAt = faceEventUntil + Random.Range(runBlend > 0.5f ? 4f : 7f, runBlend > 0.5f ? 9f : 18f);
            }
            bool ev = t < faceEventUntil;
            float hunt = Mathf.Max(runBlend, Bridgeness);
            float tOpen = Mathf.Max(ev ? evOpen : 0f, hunt * 0.35f + sprintBlend * 0.3f, Growling ? 0.25f : 0f, roar, found, Bridgeness * 0.6f);
            float tWarp = (ev ? evWarp : 0f) * (1f - roar);
            float tSock = Mathf.Max(ev ? evSock : 0f, listenBlend * 0.45f, roar * 0.7f, lean * 0.5f, dormant * 0.9f);
            float tTense = Mathf.Max(listenBlend * 0.3f, roar * 0.9f, hunt * 0.35f, found);
            float tJaw = Mathf.Max(roar * 0.9f, found, sprintBlend * 0.4f, Growling ? 0.2f : 0f, Bridgeness * 0.7f, xQuad * runBlend * 0.5f);
            float k = 1f - Mathf.Exp(-dt * (roar > 0.05f || found > 0.05f ? 9f : 1.6f));
            fOpen = Mathf.Lerp(fOpen, tOpen, k); fWarp = Mathf.Lerp(fWarp, tWarp, k);
            fSock = Mathf.Lerp(fSock, tSock, k); fTense = Mathf.Lerp(fTense, tTense, k); fJaw = Mathf.Lerp(fJaw, tJaw, k);
            float quiver = Growling || roar > 0.1f || found > 0.1f ? (Mathf.PerlinNoise(t * 23f, 7f) - 0.5f) * 0.12f : 0f;
            skin.SetBlendShapeWeight(kOpen, Mathf.Clamp01(fOpen + quiver) * 100f);
            if (kWarp >= 0) skin.SetBlendShapeWeight(kWarp, Mathf.Clamp(fWarp, -1f, 1f) * 100f);
            if (kSock >= 0) skin.SetBlendShapeWeight(kSock, Mathf.Clamp01(fSock) * 100f);
            if (kTense >= 0) skin.SetBlendShapeWeight(kTense, Mathf.Clamp01(fTense) * 100f);
            if (kJaw >= 0) skin.SetBlendShapeWeight(kJaw, Mathf.Clamp01(fJaw + quiver * 0.5f) * 100f);
        }

        // ================================================================== sounds of the body
        void PlantSound(Vector3 at, bool isHand, float hardness)
        {
            if (isHand)
            {
                HandPlants++;
                HandPlanted?.Invoke(at);
                Play(handPlantClips, null, at, Mathf.Lerp(0.35f, 0.9f, hardness), Random.Range(0.9f, 1.1f));
                return;
            }
            Steps++;
            float hard = Mathf.Clamp01(hardness * (1f - stalkBlend * 0.65f));
            FootPlanted?.Invoke(at, hard);
            if (stepSources.Length == 0) return;
            int k = stepIndex++ % stepSources.Length;
            var src = stepSources[k];
            src.transform.position = at;
            src.clip = ThresholdSfx.CreatureStep(stepIndex & 3);
            src.pitch = Random.Range(0.92f, 1.04f) * Mathf.Lerp(1f, 1.12f, runBlend);
            src.volume = Mathf.Lerp(0.75f, 1f, hard) * Mathf.Lerp(1f, 0.3f, stalkBlend);
            Muffle(k);
            src.Play();
            // crouched low, the body drags a little on the stone
            if (stalkBlend > 0.6f && Random.value < 0.25f) Play(dragClips, null, Fp, 0.25f, Random.Range(0.9f, 1.1f));
        }

        void Muffle(int k)
        {
            if (!graph || !listener || k >= stepFilters.Length || !stepFilters[k]) return;
            float straight = Vector3.Distance(listener.position, Fp);
            float walk = graph.WalkDistance(listener.position, transform.position);
            float extra = float.IsInfinity(walk) ? 60f : Mathf.Max(0f, walk - straight);
            stepFilters[k].cutoffFrequency = Mathf.Lerp(16000f, 700f, Mathf.Clamp01(extra / 40f));
        }

        void Play(AudioClip[] clips, AudioClip fallback, Vector3 at, float volume, float pitch)
        {
            if (stepSources.Length == 0) return;
            AudioClip c = clips != null && clips.Length > 0 ? clips[Random.Range(0, clips.Length)] : fallback;
            if (c == null) c = ThresholdSfx.CreatureStep(Random.Range(0, 4));
            int k = stepIndex++ % stepSources.Length;
            var src = stepSources[k];
            src.transform.position = at + Vector3.up * 0.1f;
            src.pitch = pitch; Muffle(k);
            src.PlayOneShot(c, volume);
        }
    }
}

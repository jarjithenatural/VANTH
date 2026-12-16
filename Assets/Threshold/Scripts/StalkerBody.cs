using UnityEngine;

namespace Vanth.Threshold
{
    /// <summary>
    /// The stalker's body, posed in code each frame: a gait driven by distance walked (long, slow strides; a
    /// forward lunge when it runs), a stoop, arms hanging past the knees, the faceless head turning toward what
    /// it listens to, an arm reaching into a hiding place. Every foot plant is a footstep, heard through the maze
    /// (muffled when the way to you is long). Bones are plain transforms made by the builder.
    /// </summary>
    public class StalkerBody : MonoBehaviour
    {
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
        [Tooltip("The skinned body (face shape keys MouthOpen, MouthWarp, Sockets, Tension). Found in children when empty.")]
        public SkinnedMeshRenderer skin;
        [Tooltip("The right leg swings this much less than the left: a wrong, uneven walk.")]
        public float gaitLimp = 0.1f;
        [Tooltip("The visible head (skinned). When set, `head` is the anchor the AI sees from and the voice sits on: it is posed\n" +
                 "by the original body's formulas on the original joints (the legacy chain), so the redesign moves nothing the game uses.")]
        public Transform headBone;
        public Transform legacyHips, legacySpine, legacyChest, legacyNeck;
        public float legacyHipHeight = 1.82f;

        float phase, runBlend, listenBlend, reachBlend, stoopExtra, roarBlend, roarUntil, roarStart;
        float twitchAt, twitchUntil; Vector3 twitch; float scanSeed;
        /// <summary>Set by StalkerVoice while it growls: a tremor runs through the head and chest.</summary>
        public bool Growling { get; set; }
        Vector3 listenDir, reachDir;
        float holdUntil, scanSpeed = 0.5f, chestTurn, headCounter, handTwitchAt = -10f, handTwitchSide;
        Vector2 scanTarget, scanNow, scanVel, shoulderTarget, shoulderNow;
        float lastSin; int stepIndex;
        float ankleRest = -1f;   // the ankles' height above the floor at rest (measured at Start, before any pose)
        Vector3 lastPos;
        public int Steps { get; private set; }

        void Start() { lastPos = transform.position; if (footL) ankleRest = Mathf.Min(footL.position.y, footR ? footR.position.y : 9f) - transform.position.y; FindFace(); if (listener == null && Camera.main) listener = Camera.main.transform; scanSeed = Random.value * 100f; twitchAt = Time.time + Random.Range(1f, 4f); }

        /// <summary>It has seen you: it rears up, throws its head back and screams, arms out, then drops into the run.</summary>
        public void Roar(Vector3 dir, float seconds) { listenDir = dir; listenBlend = 1f; roarStart = Time.time; roarUntil = Time.time + seconds; }

        public void Drive(float speed, bool running) { runBlend = Mathf.MoveTowards(runBlend, running ? 1f : 0f, Time.deltaTime * 2.5f); if (speed > 0.3f) listenBlend = Mathf.MoveTowards(listenBlend, 0f, Time.deltaTime * 2f); }
        public void Listen(Vector3 dir) { listenDir = dir; listenBlend = 1f; if (voice && !voice.isPlaying && Random.value < 0.6f) { voice.clip = ThresholdSfx.Creak(); voice.pitch = Random.Range(0.85f, 1.1f); voice.Play(); } }
        public void Reach(Vector3 dir) { reachDir = dir; }
        public void EndReach() { reachDir = Vector3.zero; }

        static Quaternion E(float x, float y, float z) => Quaternion.Euler(x, y, z);

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            Vector3 p = transform.position;
            Vector3 moved = p - lastPos; moved.y = 0f; lastPos = p;
            float stride = Mathf.Lerp(walkStride, runStride, runBlend);
            float dist = moved.magnitude;
            // a full cycle is two steps; the rhythm hitches (one step comes a little late, the next hurries after it)
            if (dist < 2f) phase += dist / stride * Mathf.PI * 2f * (1f + 0.14f * Mathf.Sin(phase - 0.6f));
            float moving = Mathf.Clamp01(dist / Mathf.Max(dt, 1e-4f) / 1.2f);
            reachBlend = Mathf.MoveTowards(reachBlend, reachDir != Vector3.zero ? 1f : 0f, dt * 1.6f);

            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float amp = Mathf.Lerp(24f, 40f, runBlend) * moving;
            float t = Time.time;

            // Hips: a slow rise and fall at each step, a lean when running.
            // (its height is set after the legs are posed: see Ground)
            if (hips) hips.localPosition = new Vector3(Mathf.Sin(phase * 0.5f) * 0.05f * moving, hipHeight, 0f);
            if (hips) hips.localRotation = E(8f * runBlend, Mathf.Sin(phase * 0.5f) * 6f * moving, 0f);

            // The scream when it sees you: in quickly, held, out as it drops into the run. It rears up, but the face stays
            // on you (the head no longer thrown back: the scream is aimed).
            float roarTarget = t < roarUntil ? 1f : 0f;
            roarBlend = Mathf.MoveTowards(roarBlend, roarTarget, dt * (roarTarget > roarBlend ? 6f : 3f));
            float roar = Mathf.SmoothStep(0f, 1f, roarBlend);
            float shake = (Mathf.PerlinNoise(t * 38f, 1f) - 0.5f) * (roar * 7f + (Growling ? 3f : 0f));

            // Twitches: now and then something jerks, too fast, and settles, as if the body were not quite its own.
            if (t > twitchAt)
            {
                bool hunting = runBlend > 0.5f;
                twitchAt = t + Random.Range(hunting ? 0.8f : 1.5f, hunting ? 2.5f : 5.5f);
                twitchUntil = t + Random.Range(0.18f, 0.4f);
                twitch = new Vector3(Random.Range(-14f, 14f), Random.Range(-28f, 28f), Random.Range(-34f, 34f));
            }
            float tw = t < twitchUntil ? 1f : Mathf.Exp(-(t - twitchUntil) * 7f);   // snaps there, eases back
            Vector3 jerk = twitch * tw * (1f - roar);

            // Standing still and not listening, it holds still, then moves the head to a new place and holds there
            // (never a sweep that repeats); now and then a shoulder settles or a hand twitches on its own.
            float idle = (1f - moving) * (1f - listenBlend) * (1f - reachBlend) * (1f - roar);
            if (t > holdUntil)
            {
                holdUntil = t + Random.Range(1.2f, 5.5f);
                scanTarget = new Vector2(Random.Range(-55f, 55f), Random.Range(-20f, 20f)) * (Random.value < 0.25f ? 0.15f : 1f);
                scanSpeed = Random.Range(0.25f, 0.9f);   // slow, or a smooth glide; sometimes it barely moves
                if (Random.value < 0.35f) shoulderTarget = new Vector2(Random.Range(-5f, 5f), Random.Range(-5f, 5f));
                if (Random.value < 0.3f) { handTwitchAt = t + Random.Range(0f, 1f); handTwitchSide = Random.value < 0.5f ? -1f : 1f; }
            }
            scanNow = Vector2.SmoothDamp(scanNow, scanTarget, ref scanVel, scanSpeed, 160f, dt);
            shoulderNow = Vector2.Lerp(shoulderNow, shoulderTarget, 1f - Mathf.Exp(-dt * 1.5f));
            float scanYaw = scanNow.x * idle;
            float scanTilt = scanNow.y * idle;

            // Spine: a permanent stoop; deeper running; it bends toward what it reaches for; it breathes (hard when
            // it hunts); it rears up to scream.
            float breathe = Mathf.Sin(t * Mathf.Lerp(0.7f, 2.6f, runBlend)) * Mathf.Lerp(1.5f, 3f, runBlend);
            if (spine) spine.localRotation = E(12f + 14f * runBlend + 18f * reachBlend + breathe - 26f * roar, 0f, 0f);
            // Listening, the head goes to the sound at once; the chest follows it late and only part of the way.
            float yaw = 0f, roll = 0f, soundYaw = 0f;
            if (listenBlend > 0.01f && listenDir.sqrMagnitude > 0.01f)
            {
                float a = Vector3.SignedAngle(transform.forward, listenDir, Vector3.up);
                soundYaw = Mathf.Clamp(a, -80f, 80f);
                yaw = soundYaw * listenBlend;
                roll = -Mathf.Sign(a) * 24f * listenBlend * (1f - roar);
            }
            chestTurn = Mathf.MoveTowardsAngle(chestTurn, soundYaw * 0.35f * listenBlend, dt * 14f);
            float chestYaw = Mathf.Sin(phase) * 4f * moving + chestTurn;
            if (chest) chest.localRotation = E(8f + 6f * runBlend + breathe * 0.5f - 12f * roar + shake * 0.3f, chestYaw, 0f);

            // Shoulders: they move on their own, out of step with the stride (one rides up as the other drops), and
            // settle somewhere new now and then when it stands still.
            float shRoll = Mathf.Sin(phase * 0.5f + 1.3f) * 5f * moving;
            if (shoulderL) shoulderL.localRotation = E(shoulderNow.x * idle, 0f, -shRoll + shoulderNow.y * idle - 10f * roar);
            if (shoulderR) shoulderR.localRotation = E(-shoulderNow.x * 0.6f * idle, 0f, -shRoll * 0.7f - shoulderNow.y * 0.5f * idle + 10f * roar);

            // Head: hanging forward; it holds its gaze while the body sways under it (the hips' and chest's swing is
            // taken back out, a beat late), so it seems to float; listening, it holds unnaturally still.
            yaw += scanYaw; roll += scanTilt;
            float sway = -(Mathf.Sin(phase * 0.5f) * 6f * moving + chestYaw - chestTurn);
            headCounter = Mathf.Lerp(headCounter, sway, 1f - Mathf.Exp(-dt * 6f));
            if (neck) neck.localRotation = E(-10f - 8f * runBlend - 12f * roar, yaw * 0.4f + headCounter * 0.5f - chestTurn * 0.4f, roll * 0.4f);
            var hd = headBone ? headBone : head;
            if (hd) hd.localRotation = E(-6f + 12f * listenBlend * (1f - roar) + 4f * roar + jerk.x + shake, yaw * 0.6f + headCounter * 0.5f - chestTurn * 0.6f + jerk.y,
                                             roll * 0.6f + Mathf.Sin(t * 0.37f) * 2f * listenBlend + jerk.z + shake * 0.5f);

            // Legs: long strides, knees folding in the swing; the right leg swings a little short.
            Leg(thighL, shinL, footL, s, c, amp);
            Leg(thighR, shinR, footR, -s, -c, amp * (1f - gaitLimp));

            Ground(moving);
            Legacy(dist, dt, moving, roar, shake, breathe, t, jerk);
            Face(t, dt, roar, moving);

            // Arms: hanging past the knees, swinging against the legs; one reaches when it feels inside a recess.
            // Running, they come up and forward, reaching ahead of it; screaming, they spread wide.
            Arm(upperArmL, foreArmL, handL, -s * amp * 0.55f, 1f, 0f, roar, jerk.z * 0.4f);
            Arm(upperArmR, foreArmR, handR, s * amp * 0.55f, -1f, reachBlend, roar, -jerk.z * 0.25f);

            // Footsteps: at each foot plant.
            // Footsteps: as a swinging foot lands (its knee straightens, c crosses zero), at the front of the stride.
            if (moving > 0.2f && Mathf.Sign(c) != Mathf.Sign(lastSin)) PlantFoot(c < 0 ? footL : footR, moving);
            lastSin = c;
        }

        float legacyPhase;
        /// <summary>The original pose of hips, spine, chest, neck and head (the formulas as they were before the redesign, on
        /// the original model's joints), kept on a hidden chain so `head` (vision, voice) is exactly where it always was.</summary>
        void Legacy(float dist, float dt, float moving, float roar, float shake, float breathe, float t, Vector3 jerk)
        {
            if (!headBone || !legacyHips) return;
            float stride = Mathf.Lerp(walkStride, runStride, runBlend);
            if (dist < 2f) legacyPhase += dist / stride * Mathf.PI * 2f;
            float c = Mathf.Cos(legacyPhase);
            legacyHips.localPosition = new Vector3(Mathf.Sin(legacyPhase * 0.5f) * 0.05f * moving, legacyHipHeight + Mathf.Abs(c) * 0.06f * moving - 0.08f * runBlend, 0f);
            legacyHips.localRotation = E(8f * runBlend, Mathf.Sin(legacyPhase * 0.5f) * 6f * moving, 0f);
            float idle = (1f - moving) * (1f - listenBlend) * (1f - reachBlend) * (1f - roar);
            float scanYaw = (Mathf.PerlinNoise(t * 0.22f, scanSeed) - 0.5f) * 110f * idle;
            float scanTilt = (Mathf.PerlinNoise(t * 0.17f, scanSeed + 5f) - 0.5f) * 40f * idle;
            if (legacySpine) legacySpine.localRotation = E(12f + 14f * runBlend + 18f * reachBlend + breathe - 26f * roar, 0f, 0f);
            if (legacyChest) legacyChest.localRotation = E(8f + 6f * runBlend + breathe * 0.5f - 12f * roar + shake * 0.3f, Mathf.Sin(legacyPhase) * 4f * moving, 0f);
            float yaw = 0f, roll = 0f;
            if (listenBlend > 0.01f && listenDir.sqrMagnitude > 0.01f)
            {
                float a = Vector3.SignedAngle(transform.forward, listenDir, Vector3.up);
                yaw = Mathf.Clamp(a, -80f, 80f) * listenBlend;
                roll = -Mathf.Sign(a) * 24f * listenBlend * (1f - roar);
            }
            yaw += scanYaw; roll += scanTilt;
            if (legacyNeck) legacyNeck.localRotation = E(-10f - 8f * runBlend - 30f * roar, yaw * 0.4f, roll * 0.4f);
            if (head) head.localRotation = E(-6f + 12f * listenBlend * (1f - roar) - 28f * roar + jerk.x + shake, yaw * 0.6f + jerk.y,
                                             roll * 0.6f + Mathf.Sin(t * 0.37f) * 2f * listenBlend + jerk.z + shake * 0.5f);
        }

        /// <summary>Keeps it on the floor: the hips come down (or up) so the lower ankle is where it is at rest, whatever
        /// the legs, the lean or the scream are doing; a little give as the weight comes onto a straight leg.</summary>
        void Ground(float moving)
        {
            if (!hips || !footL || !footR) return;
            if (ankleRest < 0f) return;
            float low = Mathf.Min(footL.position.y, footR.position.y) - transform.position.y;
            float give = Mathf.Abs(Mathf.Cos(phase)) * 0.015f * moving;     // settles a little into each landing
            var hp = hips.localPosition; hp.y += (ankleRest - low) / Mathf.Max(1e-4f, transform.lossyScale.y) - give;
            hips.localPosition = hp;
        }

        void Leg(Transform thigh, Transform shin, Transform foot, float s, float c, float amp)
        {
            if (!thigh) return;
            thigh.localRotation = E(-s * amp, 0f, 0f);
            float swing = Mathf.Max(0f, c);             // the leg moving forward folds at the knee
            if (shin) shin.localRotation = E(swing * (amp * 1.6f) + 4f, 0f, 0f);
            if (foot) foot.localRotation = E(-swing * 20f, 0f, 0f);
        }

        void Arm(Transform upper, Transform fore, Transform hand, float swing, float side, float reach, float roar, float twitchRoll)
        {
            if (!upper) return;
            float chase = runBlend * (1f - reach);
            float pitch = Mathf.Lerp(Mathf.Lerp(swing - 4f, swing * 0.6f - 38f, chase), -88f, reach);
            pitch = Mathf.Lerp(pitch, -32f, roar);
            float splay = Mathf.Lerp(Mathf.Lerp(7f, 2f, reach), -48f, roar);   // negative: out, away from the body
            upper.localRotation = E(pitch, 0f, side * splay + twitchRoll);
            float elbow = Mathf.Lerp(-14f - Mathf.Abs(swing) * 0.3f, -4f, reach);
            elbow = Mathf.Lerp(elbow, -30f, chase * 0.6f);
            if (fore) fore.localRotation = E(Mathf.Lerp(elbow, -24f, roar), 0f, 0f);
            float grasp = Mathf.Sin(Time.time * (6f + 10f * roar)) * (8f + 10f * roar);
            // a twitch of one hand when it stands still: a quick curl that lets go slowly
            float ht = Time.time - handTwitchAt;
            float twitchCurl = side == handTwitchSide && ht > 0f ? Mathf.Exp(-ht * 3f) * Mathf.Clamp01(ht * 12f) * 26f : 0f;
            if (hand) hand.localRotation = E(Mathf.Lerp(Mathf.Lerp(-10f, 10f + grasp, reach), 20f + grasp, roar) + twitchCurl, 0f, twitchCurl * 0.3f * side);
        }

        // ---- the face: rare, small, held. It wears a scream it doesn't feel: the shape is there from the start (in
        // the sculpt); what moves is little and seldom, so that it matters when it does.
        int kOpen = -1, kWarp = -1, kSock = -1, kTense = -1;
        float fOpen, fWarp, fSock, fTense;            // current weights 0..1
        float evOpen, evWarp, evSock;                  // the current rare event's targets
        float faceEventAt, faceEventUntil;

        void FindFace()
        {
            if (skin == null) skin = GetComponentInChildren<SkinnedMeshRenderer>();
            var m = skin ? skin.sharedMesh : null;
            if (m == null) return;
            kOpen = m.GetBlendShapeIndex("MouthOpen"); kWarp = m.GetBlendShapeIndex("MouthWarp");
            kSock = m.GetBlendShapeIndex("Sockets"); kTense = m.GetBlendShapeIndex("Tension");
            faceEventAt = Time.time + Random.Range(4f, 10f);
        }

        void Face(float t, float dt, float roar, float moving)
        {
            if (kOpen < 0 || skin == null) return;
            if (t > faceEventAt)
            {
                // one of: the mouth drawing slowly longer; the slot pulling to one side; the sockets tightening
                int kind = Random.Range(0, 3);
                evOpen = kind == 0 ? Random.Range(0.25f, 0.55f) : 0f;
                evWarp = kind == 1 ? Random.Range(-0.7f, 0.9f) : 0f;
                evSock = kind == 2 ? Random.Range(0.4f, 0.8f) : 0f;
                faceEventUntil = t + Random.Range(1.5f, 4f);
                faceEventAt = faceEventUntil + Random.Range(runBlend > 0.5f ? 4f : 7f, runBlend > 0.5f ? 9f : 18f);
            }
            bool ev = t < faceEventUntil;
            float hunt = runBlend;
            // targets: the event; listening, the sockets narrow; hunting, the mouth hangs a little open and stays so;
            // the scream opens it all the way, every muscle drawn
            float tOpen = Mathf.Max(ev ? evOpen : 0f, hunt * 0.3f, Growling ? 0.25f : 0f, roar);
            float tWarp = (ev ? evWarp : 0f) * (1f - roar);
            float tSock = Mathf.Max(ev ? evSock : 0f, listenBlend * 0.45f, roar * 0.7f);
            float tTense = Mathf.Max(listenBlend * 0.3f, roar * 0.9f, hunt * 0.35f);
            float k = 1f - Mathf.Exp(-dt * (roar > 0.05f ? 9f : 1.6f));   // slow, except the scream
            fOpen = Mathf.Lerp(fOpen, tOpen, k); fWarp = Mathf.Lerp(fWarp, tWarp, k);
            fSock = Mathf.Lerp(fSock, tSock, k); fTense = Mathf.Lerp(fTense, tTense, k);
            float quiver = Growling || roar > 0.1f ? (Mathf.PerlinNoise(t * 23f, 7f) - 0.5f) * 0.12f : 0f;
            skin.SetBlendShapeWeight(kOpen, Mathf.Clamp01(fOpen + quiver) * 100f);
            if (kWarp >= 0) skin.SetBlendShapeWeight(kWarp, Mathf.Clamp(fWarp, -1f, 1f) * 100f);
            if (kSock >= 0) skin.SetBlendShapeWeight(kSock, Mathf.Clamp01(fSock) * 100f);
            if (kTense >= 0) skin.SetBlendShapeWeight(kTense, Mathf.Clamp01(fTense) * 100f);
        }

        void PlantFoot(Transform foot, float moving)
        {
            Steps++;
            if (stepSources.Length == 0) return;
            int k = stepIndex++ % stepSources.Length;
            var src = stepSources[k];
            src.transform.position = foot ? new Vector3(foot.position.x, transform.position.y + 0.05f, foot.position.z) : transform.position;
            src.clip = ThresholdSfx.CreatureStep(stepIndex & 3);
            src.pitch = Random.Range(0.92f, 1.04f) * Mathf.Lerp(1f, 1.12f, runBlend);
            src.volume = Mathf.Lerp(0.75f, 1f, runBlend) * Mathf.Clamp01(0.5f + moving);
            // Muffle it by how much longer the way through the corridors is than the straight line.
            if (graph && listener && k < stepFilters.Length && stepFilters[k])
            {
                float straight = Vector3.Distance(listener.position, transform.position);
                float walk = graph.WalkDistance(listener.position, transform.position);
                float extra = float.IsInfinity(walk) ? 60f : Mathf.Max(0f, walk - straight);
                stepFilters[k].cutoffFrequency = Mathf.Lerp(16000f, 700f, Mathf.Clamp01(extra / 40f));
            }
            src.Play();
        }
    }
}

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

        float phase, runBlend, listenBlend, reachBlend, stoopExtra;
        Vector3 listenDir, reachDir;
        float lastSin; int stepIndex;
        Vector3 lastPos;
        public int Steps { get; private set; }

        void Start() { lastPos = transform.position; if (listener == null && Camera.main) listener = Camera.main.transform; }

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
            if (dist < 2f) phase += dist / stride * Mathf.PI * 2f; // a full cycle is two steps
            float moving = Mathf.Clamp01(dist / Mathf.Max(dt, 1e-4f) / 1.2f);
            reachBlend = Mathf.MoveTowards(reachBlend, reachDir != Vector3.zero ? 1f : 0f, dt * 1.6f);

            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float amp = Mathf.Lerp(24f, 40f, runBlend) * moving;
            float t = Time.time;

            // Hips: a slow rise and fall at each step, a lean when running.
            if (hips) hips.localPosition = new Vector3(Mathf.Sin(phase * 0.5f) * 0.05f * moving, hipHeight + Mathf.Abs(c) * 0.06f * moving - 0.08f * runBlend, 0f);
            if (hips) hips.localRotation = E(8f * runBlend, Mathf.Sin(phase * 0.5f) * 6f * moving, 0f);

            // Spine: a permanent stoop; deeper running; it bends toward what it reaches for; it breathes.
            float breathe = Mathf.Sin(t * 0.7f) * 1.5f;
            if (spine) spine.localRotation = E(12f + 14f * runBlend + 18f * reachBlend + breathe, 0f, 0f);
            if (chest) chest.localRotation = E(8f + 6f * runBlend + breathe * 0.5f, Mathf.Sin(phase) * 4f * moving, 0f);

            // Head: hanging forward; listening, it turns and tilts toward the sound, and holds unnaturally still.
            float yaw = 0f, roll = 0f;
            if (listenBlend > 0.01f && listenDir.sqrMagnitude > 0.01f)
            {
                float a = Vector3.SignedAngle(transform.forward, listenDir, Vector3.up);
                yaw = Mathf.Clamp(a, -80f, 80f) * listenBlend;
                roll = -Mathf.Sign(a) * 24f * listenBlend;
            }
            if (neck) neck.localRotation = E(-10f - 8f * runBlend, yaw * 0.4f, roll * 0.4f);
            if (head) head.localRotation = E(-6f + 12f * listenBlend, yaw * 0.6f, roll * 0.6f + Mathf.Sin(t * 0.37f) * 2f * listenBlend);

            // Legs: long strides, knees folding in the swing.
            Leg(thighL, shinL, footL, s, c, amp);
            Leg(thighR, shinR, footR, -s, -c, amp);

            // Arms: hanging past the knees, swinging against the legs; one reaches when it feels inside a recess.
            Arm(upperArmL, foreArmL, handL, -s * amp * 0.55f, 1f, 0f);
            Arm(upperArmR, foreArmR, handR, s * amp * 0.55f, -1f, reachBlend);

            // Footsteps: at each foot plant.
            if (moving > 0.2f && Mathf.Sign(s) != Mathf.Sign(lastSin)) PlantFoot(s > 0 ? footR : footL, moving);
            lastSin = s;
        }

        void Leg(Transform thigh, Transform shin, Transform foot, float s, float c, float amp)
        {
            if (!thigh) return;
            thigh.localRotation = E(-s * amp, 0f, 0f);
            float swing = Mathf.Max(0f, c);             // the leg moving forward folds at the knee
            if (shin) shin.localRotation = E(swing * (amp * 1.6f) + 4f, 0f, 0f);
            if (foot) foot.localRotation = E(-swing * 20f, 0f, 0f);
        }

        void Arm(Transform upper, Transform fore, Transform hand, float swing, float side, float reach)
        {
            if (!upper) return;
            float pitch = Mathf.Lerp(swing - 4f, -88f, reach);
            upper.localRotation = E(pitch, 0f, side * Mathf.Lerp(7f, 2f, reach));
            if (fore) fore.localRotation = E(Mathf.Lerp(-14f - Mathf.Abs(swing) * 0.3f, -4f, reach), 0f, 0f);
            if (hand) hand.localRotation = E(Mathf.Lerp(-10f, 10f + Mathf.Sin(Time.time * 6f) * 8f, reach), 0f, 0f);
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

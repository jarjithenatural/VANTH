using UnityEngine;
using Parkour.Player;

namespace Vanth.Citadel
{
    /// <summary>
    /// WHILE LIT: a slab hung on iron rods from the vault. Dark, it hangs low and sways in slow, uneven circles;
    /// lit, it rises a little, stills and holds level. A lumen weight hangs under it (that is what drinks the light).
    /// It carries the player like any moving ground.
    /// </summary>
    public class SuspendedStructure : LightStructure
    {
        public MovingPlatform platform;
        [Tooltip("Where the rods hang from (world), and where each meets the slab (slab-local).")]
        public Vector3[] anchors = new Vector3[0];
        public Vector3[] fixings = new Vector3[0];
        public Transform[] rods = new Transform[0];
        [Tooltip("How far it hangs below its level when dark (m), how far it swings (degrees), and how slowly.")]
        public float droop = 2.4f, swing = 7f, period = 7.5f;
        [Tooltip("Share of the swing along the span (0: it only sways side to side, so its ends never swing into what they meet).")]
        public float swingAlong = 0.6f;
        public float steadySeconds = 2.2f, slackSeconds = 3.5f;

        Vector3 restPos; Quaternion restRot; Vector3 pivot;
        float k; // 0 slack .. 1 steady
        AudioSource creak;

        protected override void Awake()
        {
            base.Awake();
            if (platform == null) platform = GetComponentInChildren<MovingPlatform>();
            restPos = platform.transform.position; restRot = platform.transform.rotation;
            pivot = restPos + Vector3.up * 12f;
            if (anchors.Length > 0) { pivot = Vector3.zero; foreach (var a in anchors) pivot += a; pivot /= anchors.Length; }
            Pose(Time.time);
        }

        protected override void Snap(bool active) { k = active ? 1f : 0f; Pose(Time.time); }

        protected override void OnWake()
        {
            CitadelSfx.At(CitadelSfx.Set(), restPos, 0.45f, 6f, 120f, 0.62f);
            CitadelSfx.At(CitadelSfx.Clank(), restPos, 0.3f, 6f, 100f, 0.5f);
        }

        protected override void OnSleep() { CitadelSfx.At(CitadelSfx.Clank(), restPos, 0.35f, 6f, 100f, 0.42f); }

        protected override void Tick(bool active, float dt)
        {
            k = Mathf.MoveTowards(k, active ? 1f : 0f, dt / (active ? steadySeconds : slackSeconds));
            Pose(Time.time);
            // Chains creak while it moves (more while it is slack).
            if (creak == null)
            {
                creak = gameObject.AddComponent<AudioSource>();
                creak.clip = CitadelSfx.Grind(4.5f); creak.loop = true; creak.pitch = 2.4f; creak.volume = 0f;
                creak.spatialBlend = 1f; creak.rolloffMode = AudioRolloffMode.Linear; creak.minDistance = 3f; creak.maxDistance = 45f; creak.dopplerLevel = 0f;
                creak.Play();
            }
            creak.volume = 0.05f * (1f - k) + (Fading ? 0.04f : 0f);
        }

        void Pose(float t)
        {
            float slack = 1f - Mathf.SmoothStep(0f, 1f, k);
            float w = 2f * Mathf.PI / Mathf.Max(1f, period);
            float ax = swing * slack * Mathf.Sin(t * w);
            float az = swing * swingAlong * slack * Mathf.Sin(t * w * 0.77f + 1.3f);
            if (Fading) { ax += Mathf.Sin(t * 23f) * 0.35f; az += Mathf.Sin(t * 19f) * 0.25f; } // a shiver: it is about to go
            var swingRot = Quaternion.Euler(ax, 0f, az);
            Vector3 pos = pivot + swingRot * (restPos - pivot) + Vector3.down * (droop * slack);
            Quaternion rot = swingRot * restRot;
            platform.Drive(pos, rot);
            // Rods: from their anchors to where they hold the slab.
            for (int i = 0; i < rods.Length && i < anchors.Length && i < fixings.Length; i++)
            {
                if (rods[i] == null) continue;
                Vector3 a = anchors[i], b = pos + rot * fixings[i];
                Vector3 d = b - a;
                rods[i].position = (a + b) * 0.5f;
                rods[i].rotation = Quaternion.FromToRotation(Vector3.up, d);
                var s = rods[i].localScale; s.y = d.magnitude; rods[i].localScale = s;
            }
        }
    }
}

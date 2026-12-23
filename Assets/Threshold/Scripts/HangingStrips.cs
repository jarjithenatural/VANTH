using System.Collections.Generic;
using UnityEngine;
using Parkour.Player;

namespace Vanth.Threshold
{
    /// <summary>
    /// Torn plastic sheeting hung in strips across an opening. You can stand behind it; while it hangs still it hides
    /// you (the stalker's sight stops at it), but moving behind it, or brushing through, sets the strips swinging and
    /// rustling: swinging, they show gaps (no longer hide you) and the rustle goes on the noise bus. The stalker
    /// passing close sways them too, and pushes them aside with its arm when it reaches in.
    /// </summary>
    public class HangingStrips : MonoBehaviour
    {
        public static readonly List<HangingStrips> All = new List<HangingStrips>();

        [Tooltip("Each strip's pivot at the rail (the strip hangs down from it).")]
        public Transform[] strips = new Transform[0];
        [Tooltip("The volume the sheets fill (local): sight passing through it is stopped while they are still.")]
        public Vector3 boxCentre, boxSize = new Vector3(1.6f, 2.4f, 0.4f);
        [Tooltip("Above this sway (0..1) the gaps show and they hide nothing.")]
        public float revealSway = 0.3f;
        [Tooltip("Rustle: metres it carries at a brisk walk through them.")]
        public float rustleNoise = 6f;
        public float stiffness = 6f, damping = 1.6f;

        public float Sway { get; private set; }
        public int Rustles { get; private set; }

        Vector2[] ang, vel; float rustleReady; AudioSource audioSrc; static AudioClip rustleClip;
        PlayerMovement pm; Stalker st; Vector3 lastPlayer;

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Start()
        {
            ang = new Vector2[strips.Length]; vel = new Vector2[strips.Length];
            pm = FindAnyObjectByType<PlayerMovement>(); st = FindAnyObjectByType<Stalker>(FindObjectsInactive.Include);
            if (pm) lastPlayer = pm.SimulatedPosition;
            audioSrc = gameObject.AddComponent<AudioSource>();
            audioSrc.spatialBlend = 1f; audioSrc.rolloffMode = AudioRolloffMode.Logarithmic; audioSrc.minDistance = 1.5f; audioSrc.maxDistance = 30f; audioSrc.dopplerLevel = 0f; audioSrc.playOnAwake = false;
            if (rustleClip == null) rustleClip = MakeRustle();
        }

        bool InVolume(Vector3 world, float grow)
        {
            Vector3 l = transform.InverseTransformPoint(world) - boxCentre;
            Vector3 h = boxSize * 0.5f + Vector3.one * grow;
            return Mathf.Abs(l.x) < h.x && Mathf.Abs(l.y) < h.y + 1f && Mathf.Abs(l.z) < h.z;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            // who is moving through or beside them
            if (pm)
            {
                Vector3 p = pm.SimulatedPosition; Vector3 d = p - lastPlayer; lastPlayer = p;
                float sp = d.magnitude / Mathf.Max(dt, 1e-4f);
                if (sp < 30f && sp > 0.4f && InVolume(p + Vector3.up, 0.45f))
                {
                    Push(p, transform.InverseTransformDirection(d).normalized * Mathf.Min(sp, 8f) * 9f * dt);
                    if (Time.time > rustleReady)
                    {
                        rustleReady = Time.time + 0.45f; Rustles++;
                        float loud = Mathf.Clamp01(sp / 6f);
                        if (audioSrc && rustleClip) { audioSrc.pitch = Random.Range(0.85f, 1.15f); audioSrc.PlayOneShot(rustleClip, 0.2f + 0.6f * loud); }
                        Noise.Emit(p, rustleNoise * Mathf.Lerp(0.35f, 1f, loud) * (pm.IsCrouching ? 0.6f : 1f), NoiseKind.Interact, true);
                    }
                }
            }
            if (st && st.isActiveAndEnabled && InVolume(st.transform.position + Vector3.up, 1.6f) && st.Speed > 0.5f)
                Push(st.transform.position, transform.InverseTransformDirection(st.transform.forward) * st.Speed * 4f * dt);

            float sum = 0f;
            for (int i = 0; i < strips.Length; i++)
            {
                if (!strips[i]) continue;
                // springs back, with a little draught of its own
                Vector2 draught = new Vector2(Mathf.PerlinNoise(Time.time * 0.3f, i) - 0.5f, Mathf.PerlinNoise(i, Time.time * 0.25f) - 0.5f) * 3f;
                vel[i] += (draught - ang[i] * stiffness - vel[i] * damping) * dt;
                ang[i] += vel[i] * dt;
                ang[i] = Vector2.ClampMagnitude(ang[i], 70f);
                strips[i].localRotation = Quaternion.Euler(ang[i].x, 0f, ang[i].y);
                sum += ang[i].magnitude;
            }
            Sway = strips.Length > 0 ? Mathf.Clamp01(sum / strips.Length / 25f) : 0f;
        }

        void Push(Vector3 at, Vector3 localDir)
        {
            for (int i = 0; i < strips.Length; i++)
            {
                if (!strips[i]) continue;
                float d = Vector3.Distance(new Vector3(strips[i].position.x, at.y, strips[i].position.z), at);
                float w = Mathf.Clamp01(1.2f - d);
                vel[i] += new Vector2(localDir.z, -localDir.x) * w * 60f;
            }
        }

        /// <summary>The stalker reaching in at a place: strips near it are flung aside.</summary>
        public static void PushAt(Vector3 at, float strength)
        {
            foreach (var h in All) if (h && Vector3.Distance(h.transform.position, at) < 3.5f) { for (int i = 0; i < h.vel.Length; i++) h.vel[i] += new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)).normalized * 90f * strength; }
        }

        /// <summary>Does still sheeting stand between these two points (from outside the sheets)?</summary>
        public static bool Blocks(Vector3 from, Vector3 to)
        {
            foreach (var h in All)
            {
                if (h == null || !h.isActiveAndEnabled || h.Sway > h.revealSway) continue;
                Vector3 a = h.transform.InverseTransformPoint(from) - h.boxCentre, b = h.transform.InverseTransformPoint(to) - h.boxCentre;
                Vector3 half = h.boxSize * 0.5f;
                if (Mathf.Abs(a.x) < half.x && Mathf.Abs(a.y) < half.y && Mathf.Abs(a.z) < half.z) continue;   // the eye is in among them
                if (SegmentHitsBox(a, b, half)) return true;
            }
            return false;
        }

        static bool SegmentHitsBox(Vector3 a, Vector3 b, Vector3 half)
        {
            Vector3 d = b - a; float t0 = 0f, t1 = 1f;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(d[i]) < 1e-6f) { if (Mathf.Abs(a[i]) > half[i]) return false; continue; }
                float u = (-half[i] - a[i]) / d[i], v = (half[i] - a[i]) / d[i];
                if (u > v) { float s = u; u = v; v = s; }
                t0 = Mathf.Max(t0, u); t1 = Mathf.Min(t1, v);
                if (t0 > t1) return false;
            }
            return true;
        }

        static AudioClip MakeRustle()
        {
            int sr = 44100, n = (int)(sr * 0.5f); var d = new float[n]; var r = new System.Random(11); float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr, w = (float)(r.NextDouble() * 2 - 1);
                lp += (w - lp) * 0.35f;
                float crinkle = r.NextDouble() < 0.004 ? (float)(r.NextDouble() * 2 - 1) * 3f : 0f;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.5f)) * (0.6f + 0.4f * Mathf.PerlinNoise(t * 30f, 0f));
                d[i] = ((w - lp) * 0.5f + crinkle) * env * 0.5f;
            }
            var c = AudioClip.Create("ThrRustle", n, 1, sr, false); c.SetData(d, 0); return c;
        }

        void OnDrawGizmosSelected() { Gizmos.matrix = transform.localToWorldMatrix; Gizmos.color = new Color(0.9f, 0.9f, 0.5f, 0.5f); Gizmos.DrawWireCube(boxCentre, boxSize); }
    }
}

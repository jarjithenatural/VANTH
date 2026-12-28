using System.Collections.Generic;
using UnityEngine;

namespace Vanth.TheDouble
{
    /// <summary>
    /// The machine itself: a flat box, an arm of two telescopes, a wrist with one lens and a ring of eight lamps, four fingers of three joints each.
    /// It only takes the shape it is told: where the box stands, where the wrist is, how the fingers lie. DoubleArm and DoubleHome do the telling.
    /// This object is the point on the floor below the shoulder; its z axis looks to the work.
    /// </summary>
    public class DoubleBody : MonoBehaviour
    {
        public static readonly List<DoubleBody> All = new List<DoubleBody>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => All.Clear();
        public Transform box, turn, upperA, upperB, lowerA, lowerB, elbow, wrist, palm; public Transform[] fingers = new Transform[12]; public Renderer[] ring = new Renderer[8]; public CapsuleCollider solid;
        [Tooltip("Metres.")] public float shoulder = 0.145f, folded = 0.34f, stretched = 0.62f, side = 0.027f;
        /// <summary>The hand is larger than its model, and larger than a human one.</summary>
        public const float Big = 1.28f; public const float A = 0.068f * Big, B1 = 0.054f * Big, B2 = 0.043f * Big; const float Tip = 22f;
        static readonly Vector3[] Root = { new Vector3(-0.036f, 0.002f, 0.100f) * Big, new Vector3(0f, 0.005f, 0.106f) * Big, new Vector3(0.036f, 0.002f, 0.100f) * Big, new Vector3(-0.044f, -0.008f, 0.046f) * Big };
        static readonly float[] Splay = { -9f, 0f, 9f, -58f };
        /// <summary>On the floor or in a hand, not on the player's back.</summary>
        public bool Out { get; private set; }
        public Vector3 Wrist { get; private set; } public Quaternion Turned { get; private set; } = Quaternion.identity; public Vector3 Elbow { get; private set; }
        /// <summary>How high it is at this moment, above the floor it stands on.</summary>
        public float Tall => Mathf.Max(0.19f, Mathf.Max(Wrist.y, Elbow.y) - transform.position.y + 0.05f);
        public Vector3 Shoulder => transform.TransformPoint(0f, shoulder, 0f);
        /// <summary>The tip of a finger as it lies now (world).</summary>
        public Vector3 TipOf(int f) => fingers[f * 3 + 2].TransformPoint(0f, 0f, B2 / Big);
        /// <summary>Joint angles in degrees: sideways, then the three bends.</summary>
        public struct Finger { public float yaw, a, b, c; public Finger(float y, float p, float q, float r) { yaw = y; a = p; b = q; c = r; } public static Finger Mix(Finger x, Finger y, float t) => new Finger(Mathf.Lerp(x.yaw, y.yaw, t), Mathf.Lerp(x.a, y.a, t), Mathf.Lerp(x.b, y.b, t), Mathf.Lerp(x.c, y.c, t)); }
        /// <summary>0 = the thumb lies against the other three, 1 = it stands out to the side as a fourth leg.</summary>
        public float Leg { get; set; }
        Renderer[] all; MaterialPropertyBlock block; static readonly int Emission = Shader.PropertyToID("_EmissionColor"); Color lamp = new Color(0.72f, 0.86f, 1f);
        /// <summary>Metres by which the elbow trembles. 0 except in overdrive.</summary>
        public float Shiver { get; set; }

        void Awake() { palm.localScale = Vector3.one * Big; foreach (var t in fingers) t.localScale = Vector3.one * Big; all = GetComponentsInChildren<Renderer>(true); block = new MaterialPropertyBlock(); Show(false); Ring(0f, 0f); }
        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() => All.Remove(this);
        public void Show(bool on) { Out = on; foreach (var r in all) r.enabled = on; if (!on && solid) solid.enabled = false; }
        /// <summary>The ring at the wrist: how many of the eight lamps burn, and how brightly.</summary>
        public void Ring(float count, float bright, Color? colour = null) { var c = colour ?? lamp; for (int i = 0; i < ring.Length; i++) { ring[i].GetPropertyBlock(block); block.SetColor(Emission, c * (bright * Mathf.Clamp01(count - i))); ring[i].SetPropertyBlock(block); } }
        public static Quaternion Look(Vector3 z, Vector3 y) { if (z.sqrMagnitude < 1e-10f) z = Vector3.forward; if (Vector3.Cross(z, y).sqrMagnitude < 1e-10f) y = Mathf.Abs(z.y) > 0.9f ? Vector3.forward : Vector3.up; return Quaternion.LookRotation(z, y); }

        /// <summary>fold: 0 = standing, the elbow is up; 1 = folded, both halves lie on the box.</summary>
        public void Pose(Vector3 hand, Quaternion look, float fold, Finger[] f)
        {
            var S = Shoulder; Vector3 up = transform.up, fwd = transform.forward, to = hand - S; float d = Mathf.Max(0.001f, to.magnitude), most = stretched * 2f * 0.995f; if (d > most) { hand = S + to * (most / d); to = hand - S; d = most; }
            float len = Mathf.Clamp(d * 0.5f * 1.09f, folded, stretched); var dir = to / d; var pole = Vector3.Lerp(up - fwd * 0.45f, -fwd + up * 0.03f, fold); pole -= dir * Vector3.Dot(pole, dir); if (pole.sqrMagnitude < 1e-6f) pole = up; pole.Normalize();
            var E = S + dir * (d * 0.5f) + pole * Mathf.Sqrt(Mathf.Max(0f, len * len - d * d * 0.25f)); if (Shiver > 0f) { float a = Time.time * 61f; E += (transform.right * (Mathf.PerlinNoise(a, 0.1f) - 0.5f) + pole * (Mathf.PerlinNoise(a, 7.7f) - 0.5f)) * (2f * Shiver); } if (box) box.localPosition = Shiver > 0f ? new Vector3(Mathf.PerlinNoise(Time.time * 47f, 3f) - 0.5f, Mathf.PerlinNoise(Time.time * 53f, 5f) * 0.6f, Mathf.PerlinNoise(Time.time * 43f, 9f) - 0.5f) * (0.5f * Shiver) : Vector3.zero; var off = Vector3.Cross(dir, pole).normalized * side; Wrist = hand; Turned = look; Elbow = E;
            var flat = Vector3.ProjectOnPlane(E - S, up); if (flat.sqrMagnitude < 1e-4f) flat = -fwd; turn.SetPositionAndRotation(S - up * 0.05f, Look(flat, up)); Vector3 u = (E - S).normalized, l = (hand - E).normalized; var ru = Look(u, off); var rl = Look(l, off);
            upperA.SetPositionAndRotation(S - off, ru); upperB.SetPositionAndRotation(E - off - u * 0.32f, ru); lowerA.SetPositionAndRotation(E + off, rl); lowerB.SetPositionAndRotation(hand + off * 0.35f - l * 0.32f, Look(hand + off * 0.35f - (E + off), off)); elbow.SetPositionAndRotation(E, Look(off, u));
            wrist.SetPositionAndRotation(hand, look); palm.SetPositionAndRotation(hand, look);
            for (int i = 0; i < 4; i++) { var q = look * Base(i) * Quaternion.Euler(0f, f[i].yaw, 0f) * Quaternion.Euler(f[i].a, 0f, 0f); var p = hand + look * Root[i]; fingers[i * 3].SetPositionAndRotation(p, q); p += q * new Vector3(0f, 0f, A); q *= Quaternion.Euler(f[i].b, 0f, 0f); fingers[i * 3 + 1].SetPositionAndRotation(p, q); p += q * new Vector3(0f, 0f, B1); q *= Quaternion.Euler(f[i].c, 0f, 0f); fingers[i * 3 + 2].SetPositionAndRotation(p, q); }
        }
        static readonly Quaternion ThumbGrip = Quaternion.LookRotation(new Vector3(0.40f, -0.72f, 0.57f), new Vector3(0f, -0.62f, -0.78f)), ThumbLeg = Quaternion.Euler(0f, -58f, 0f);
        Quaternion Base(int i) => i < 3 ? Quaternion.Euler(0f, Splay[i], 0f) : Quaternion.Slerp(ThumbGrip, ThumbLeg, Leg);
        /// <summary>The bends that put a fingertip on a point (world), for a hand that will be at this place.</summary>
        public Finger Reach(int i, Vector3 hand, Quaternion look, Vector3 tip)
        {
            var v = Quaternion.Inverse(Base(i)) * (Quaternion.Inverse(look) * (tip - hand) - Root[i]); float yaw = Mathf.Clamp(Mathf.Atan2(v.x, Mathf.Max(0.001f, v.z)) * Mathf.Rad2Deg, -48f, 48f), h = Mathf.Sqrt(v.x * v.x + v.z * v.z), t = Tip * Mathf.Deg2Rad;
            float bx = B1 + B2 * Mathf.Cos(t), by = B2 * Mathf.Sin(t), b = Mathf.Sqrt(bx * bx + by * by), beta = Mathf.Atan2(by, bx), D = Mathf.Clamp(Mathf.Sqrt(h * h + v.y * v.y), Mathf.Abs(A - b) + 0.004f, (A + b) * 0.998f);
            float phi = Mathf.Atan2(-v.y, h), k = Mathf.Acos(Mathf.Clamp((A * A + D * D - b * b) / (2f * A * D), -1f, 1f)), q = Mathf.PI - Mathf.Acos(Mathf.Clamp((A * A + b * b - D * D) / (2f * A * b), -1f, 1f)); return new Finger(yaw, (phi - k) * Mathf.Rad2Deg, (q - beta) * Mathf.Rad2Deg, Tip);
        }
        public static readonly Finger[] Open = { new Finger(-5f, -8f, 16f, 12f), new Finger(0f, -12f, 16f, 12f), new Finger(5f, -8f, 16f, 12f), new Finger(0f, -6f, 10f, 8f) }, Closed = { new Finger(6f, 30f, 66f, 52f), new Finger(0f, 28f, 68f, 54f), new Finger(-6f, 30f, 66f, 52f), new Finger(0f, 4f, 44f, 34f) },
            Fist = { new Finger(8f, 62f, 84f, 60f), new Finger(0f, 62f, 84f, 60f), new Finger(-8f, 62f, 84f, 60f), new Finger(0f, 44f, 54f, 40f) }, Hanging = { new Finger(-3f, 34f, 30f, 20f), new Finger(0f, 24f, 28f, 18f), new Finger(3f, 38f, 34f, 22f), new Finger(0f, 16f, 22f, 14f) };
    }
}

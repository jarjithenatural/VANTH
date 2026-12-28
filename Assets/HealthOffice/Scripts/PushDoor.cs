using System;
using Parkour.Player;
using UnityEngine;
using Vanth.Threshold;

namespace Vanth.Health
{
    /// <summary>
    /// A door that is opened with the body: walk against a leaf and it gives way, slowly if it is heavy, faster at its outer edge than at its hinge.
    /// Some fall back behind the player (never onto them), some stay where they are left, and one flies open as soon as its bar is leaned on.
    /// Angles are degrees; positive ones open towards this object's +z.
    /// </summary>
    public class PushDoor : MonoBehaviour
    {
        [Serializable] public class Leaf { public Transform hinge; [Tooltip("1: the leaf reaches to +x, -1: to -x.")] public float side = 1f; [NonSerialized] public float angle, speed; }
        public Leaf[] leaves = new Leaf[0]; [Tooltip("From hinge to edge (metres).")] public float width = 0.712f; [Tooltip("Limits (degrees).")] public float low = -88f; public float high = 88f; [Tooltip("How it stands at the beginning.")] public float start; [Tooltip("Once it has been opened so far, it never closes further than this (0: not used).")] public float keep;
        [Header("Weight")] [Tooltip("Degrees per second under a full push at the edge.")] public float give = 62f; [Tooltip("Degrees per second and second.")] public float quick = 150f; [Tooltip("Falls back at so many degrees per second (0: stays).")] public float back; public float wait = 1.2f;
        [Header("A bar across the inside")] [Tooltip("Flies open when it is leaned on, and stays open.")] public bool thrown; [Tooltip("Go in when the bar is pressed.")] public Transform[] bars = new Transform[0];
        [Header("Memory")] [Tooltip("Name in the save when it has been opened once (empty: not kept).")] public string id = ""; [Tooltip("Already open when a journey begins again at this checkpoint or a later one (0: no).")] public int openFrom;
        [Header("Sound")] public AudioClip[] creaks = new AudioClip[0]; public float creakPitch = 0.7f, creakVolume = 0.6f; public AudioClip shut, hit, latch;
        /// <summary>Something holds it shut.</summary>
        public bool Barred { get; set; }
        /// <summary>The bar has been pressed once.</summary>
        public bool Thrown { get; private set; }
        /// <summary>How far the leaves stand open (the least of them, degrees).</summary>
        public float Opening { get { float a = 999f; foreach (var l in leaves) a = Mathf.Min(a, Mathf.Abs(l.angle)); return a; } }
        PlayerMovement body; PlayerInputReader hand; float radius = 0.35f, pushed = -99f, creaked = -99f, barIn; Vector3[] barRest; bool away;

        void Start()
        {
            barRest = new Vector3[bars.Length]; for (int i = 0; i < bars.Length; i++) barRest[i] = bars[i].localPosition;
            bool open = id != "" && HealthSave.Did(id) || openFrom > 0 && HealthSave.Checkpoint >= openFrom; if (open) { Thrown = thrown; Barred = false; } foreach (var l in leaves) l.angle = open && back <= 0f ? high : start; Show();
        }
        void Show() { foreach (var l in leaves) l.hinge.localRotation = Quaternion.Euler(0f, -l.side * l.angle, 0f); }
        /// <summary>At once to an angle (tests, coming back).</summary>
        public void SetInstant(float angle) { foreach (var l in leaves) { l.angle = angle; l.speed = 0f; } Show(); }
        /// <summary>Lets it stand a little open by itself.</summary>
        public void Ease(float speed) { foreach (var l in leaves) l.speed = speed; pushed = Time.time; away = true; }
        public void Throw()
        {
            if (Thrown) return; Thrown = true; if (id != "") HealthSave.Do(id); var at = transform.position + Vector3.up * 1.1f; ThresholdSfx.At(latch, at, 0.9f, 2f, 45f, 1f); Creak(1f); foreach (var l in leaves) l.speed = Mathf.Sign(high) * 250f;
        }
        void Creak(float loud) { if (creaks.Length == 0 || Time.time - creaked < 1.5f) return; creaked = Time.time; ThresholdSfx.At(creaks[UnityEngine.Random.Range(0, creaks.Length)], transform.position + Vector3.up * 1.3f, creakVolume * loud, 1.8f, 35f, creakPitch * UnityEngine.Random.Range(0.92f, 1.08f)); }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); var st = HealthStage.Instance; if (dt <= 0f || !st || !st.Player) return; if (body != st.Player) { body = st.Player; hand = body.GetComponent<PlayerInputReader>(); var c = body.GetComponent<CapsuleCollider>(); if (c) radius = c.radius; }
            var at = transform.InverseTransformPoint(body.SimulatedPosition); bool near = new Vector2(at.x, at.z).sqrMagnitude < 9f && at.y > -1f && at.y < 1.5f; if (!near && !Moving()) return;
            var p = new Vector2(at.x, at.z); var mv = hand && hand.isActiveAndEnabled || hand ? hand.Move : Vector2.zero; var dir = transform.InverseTransformDirection(body.transform.rotation * new Vector3(mv.x, 0f, mv.y)); var wish = Vector2.ClampMagnitude(new Vector2(dir.x, dir.z), 1f);
            bool any = false; foreach (var l in leaves) any |= Step(l, near, p, wish, dt); if (any) { pushed = Time.time; if (!Barred) Creak(1f); if (thrown && !Thrown && !Barred) Throw(); }
            if (bars.Length > 0) { barIn = Mathf.MoveTowards(barIn, any ? 1f : 0f, dt * 9f); for (int i = 0; i < bars.Length; i++) bars[i].localPosition = barRest[i] + Vector3.forward * (0.026f * barIn); }
            if (id != "" && back <= 0f && !thrown && Opening > 60f) HealthSave.Do(id); Show();
        }
        bool Moving() { foreach (var l in leaves) if (Mathf.Abs(l.speed) > 0.01f || back > 0f && Mathf.Abs(l.angle) > 0.01f) return true; return false; }

        /// One leaf: is it pushed, does it fall back, does it strike something. True while the body leans on it from a side it gives way to.
        bool Step(Leaf l, bool near, Vector2 p, Vector2 wish, float dt)
        {
            float a = l.angle * Mathf.Deg2Rad; var h = new Vector2(l.hinge.localPosition.x, l.hinge.localPosition.z); Vector2 u = new Vector2(l.side * Mathf.Cos(a), Mathf.Sin(a)), n = new Vector2(-l.side * Mathf.Sin(a), Mathf.Cos(a)), r = p - h;
            float along = Mathf.Clamp(Vector2.Dot(r, u), 0f, width), off = Vector2.Dot(r, n), gap = (r - u * along).magnitude - radius - 0.03f; float to = off < 0f ? 1f : -1f, into = Vector2.Dot(wish, n * to); bool leaning = near && gap < 0.09f && along > 0.04f && into > 0.2f; float want = 0f;
            if (Barred) { l.speed = 0f; return false; } bool may = to > 0f ? l.angle < high : l.angle > low;
            if (thrown && Thrown) { l.angle += l.speed * dt; l.speed = Mathf.MoveTowards(l.speed, 0f, 60f * dt); if (l.angle >= high) { l.angle = high; if (l.speed > 40f) { ThresholdSfx.At(hit, transform.TransformPoint(new Vector3(l.hinge.localPosition.x, 1.1f, 0.4f)), Mathf.Clamp01(l.speed / 260f) * 0.55f, 2.2f, 45f, UnityEngine.Random.Range(0.95f, 1.08f)); l.speed *= -0.16f; } else l.speed = 0f; } else if (l.speed < 0f && l.angle < high - 7f) l.speed = 0f; return leaning; }
            if (leaning) { if (may) want = to * give * Mathf.Clamp01(into * 1.25f) * Mathf.Lerp(0.45f, 1f, along / width); }
            else if (away) { l.speed = Mathf.MoveTowards(l.speed, 0f, 14f * dt); l.angle = Mathf.Clamp(l.angle + l.speed * dt, low, high); if (l.speed == 0f) away = false; return false; }
            else if (back > 0f && Time.time - pushed > wait && Mathf.Abs(l.angle) > 0.01f) { float s = -Mathf.Sign(l.angle); bool blocked = near && gap < 0.05f && Mathf.Sign(off) == s; if (!blocked) want = s * back * Mathf.Lerp(0.55f, 1f, Mathf.Abs(l.angle) / 30f); else l.speed = 0f; }
            l.speed = Mathf.MoveTowards(l.speed, want, (want != 0f ? quick : keep > 0f && !leaning && l.speed > 0f ? 95f : 2f * quick) * dt); /* a light door swings on a little by itself */ float was = l.angle; l.angle = Mathf.Clamp(l.angle + l.speed * dt, low, high);
            if (!leaning && back > 0f && was != 0f && Mathf.Sign(was) != Mathf.Sign(l.angle)) { l.angle = 0f; l.speed = 0f; if (l == leaves[0]) ThresholdSfx.At(shut, transform.position + Vector3.up, 0.42f, 2.4f, 50f, UnityEngine.Random.Range(0.96f, 1.04f)); }
            if (keep > 0f && low < keep && l.angle > keep + 4f) low = keep; if (l.angle <= low || l.angle >= high) l.speed = 0f; return leaning && may;
        }
    }
}

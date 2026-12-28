using System.Collections.Generic;
using UnityEngine;
using Vanth.Threshold;

namespace Vanth.TheDouble
{
    /// <summary>
    /// A shutter that climbs while one of its levers is held and sinks again when nobody holds one: steadily, tooth by tooth, but never onto the player
    /// and never onto the Double.
    /// </summary>
    public class SinkDoor : MonoBehaviour
    {
        public static readonly List<SinkDoor> All = new List<SinkDoor>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => All.Clear();
        public Transform leaf; public HoldLever[] levers = new HoldLever[0]; [Tooltip("Metres.")] public WorkValue height = new WorkValue { rise = 0.85f, fall = 0.75f, hang = 0.10f, most = 2.15f }; [Tooltip("Half of the opening's width, and how far in front of and behind the leaf somebody counts as being under it.")] public float half = 0.6f, deep = 0.55f;
        public AudioClip[] teeth = new AudioClip[0]; public AudioClip shut;
        public float Height => height.Value;
        /// <summary>Somebody stands under it (for tests and for the way home).</summary>
        public bool Occupied { get; private set; }
        Vector3 rest; float tooth; Parkour.Player.PlayerMovement body; CapsuleCollider shape;
        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() => All.Remove(this);
        void Awake() { rest = leaf.localPosition; }
        /// <summary>Does this place (world) lie in the doorway?</summary>
        public bool Covers(Vector3 p, float more = 0f) { var q = transform.InverseTransformPoint(p); return Mathf.Abs(q.x) < half + 0.05f && Mathf.Abs(q.z) < 0.22f + more; }
        /// <summary>How far it will be open in so many seconds if it is let go now.</summary>
        public float GapIn(float seconds) { foreach (var l in levers) if (l.Worked) return Height; return height.In(seconds); }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; bool up = false; foreach (var l in levers) if (l && l.Down) up = true; float floor = 0f; Occupied = false;
            if (!body) { body = FindAnyObjectByType<Parkour.Player.PlayerMovement>(); shape = body ? body.GetComponent<CapsuleCollider>() : null; }
            if (body) { var p = transform.InverseTransformPoint(body.SimulatedPosition); if (Mathf.Abs(p.x) < half + 0.45f && Mathf.Abs(p.z) < deep) { floor = p.y + (shape ? shape.height : 1.8f) + 0.10f; Occupied = true; } }
            foreach (var d in DoubleBody.All) if (d.Out) { var p = transform.InverseTransformPoint(d.transform.position); var h = transform.InverseTransformPoint(d.Wrist); if (Mathf.Abs(p.x) < half + 0.2f && Mathf.Abs(p.z) < 0.45f || Mathf.Abs(h.x) < half + 0.2f && Mathf.Abs(h.z) < 0.30f) { floor = Mathf.Max(floor, d.Tall + 0.05f); Occupied = true; } }
            float moved = height.Step(up, dt, Mathf.Min(floor, height.most)); if (moved == 0f) return; leaf.localPosition = rest + Vector3.up * Height; tooth += Mathf.Abs(moved);
            if (tooth > 0.075f && teeth.Length > 0) { tooth = 0f; ThresholdSfx.At(teeth[Random.Range(0, teeth.Length)], transform.position + Vector3.up * 2.1f, (moved > 0f ? 0.46f : 0.30f) * Random.Range(0.8f, 1f), 1.8f, 32f, (moved > 0f ? 0.80f : 0.70f) * Random.Range(0.95f, 1.05f), false); }
            if (Height <= 0f && shut) ThresholdSfx.At(shut, transform.position + Vector3.up * 0.1f, 0.42f, 2.2f, 45f, 1.05f);
        }
    }
}

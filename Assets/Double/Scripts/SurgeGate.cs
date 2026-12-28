using UnityEngine;
using Vanth.Threshold;

namespace Vanth.TheDouble
{
    /// <summary>
    /// A gate of bars that climbs while the wheel is strong, and sinks when it has almost run out. From inside a lever opens it by hand, so nobody can be shut in.
    /// Its bars end 26 cm above the floor: the Double always fits below. It never sinks onto the player or onto the Double.
    /// </summary>
    public class SurgeGate : MonoBehaviour
    {
        public Transform leaf; public SurgeWheel wheel; public HoldLever lever; [Tooltip("Strength of the wheel at which it begins to climb, and at which it lets go.")] public float on = 0.5f, off = 0.13f; public WorkValue height = new WorkValue { rise = 0.95f, fall = 0.55f, hang = 0.15f, most = 2.2f }; public float half = 0.8f, deep = 0.55f; public AudioClip[] teeth = new AudioClip[0]; public AudioClip shut;
        public float Height => height.Value; public bool Powered { get; private set; }
        Vector3 rest; float tooth; Parkour.Player.PlayerMovement body; CapsuleCollider shape;
        void Awake() => rest = leaf.localPosition;
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; float s = wheel ? wheel.Spin : 0f; Powered = Powered ? s > off : s >= on; float floor = 0f; if (!body) { body = FindAnyObjectByType<Parkour.Player.PlayerMovement>(); shape = body ? body.GetComponent<CapsuleCollider>() : null; }
            if (body) { var p = transform.InverseTransformPoint(body.SimulatedPosition); if (Mathf.Abs(p.x) < half + 0.45f && Mathf.Abs(p.z) < deep) floor = p.y + (shape ? shape.height : 1.8f) + 0.10f - 0.26f; }
            foreach (var d in DoubleBody.All) if (d.Out) { var p = transform.InverseTransformPoint(d.transform.position); var h = transform.InverseTransformPoint(d.Wrist); if (Mathf.Abs(p.x) < half + 0.2f && Mathf.Abs(p.z) < 0.45f || Mathf.Abs(h.x) < half + 0.2f && Mathf.Abs(h.z) < 0.30f) floor = Mathf.Max(floor, d.Tall + 0.05f - 0.26f); }
            float moved = height.Step(Powered || lever && lever.Down, dt, Mathf.Min(floor, height.most)); if (moved == 0f) return; leaf.localPosition = rest + Vector3.up * Height; tooth += Mathf.Abs(moved);
            if (tooth > 0.085f && teeth.Length > 0) { tooth = 0f; ThresholdSfx.At(teeth[Random.Range(0, teeth.Length)], transform.position + Vector3.up * 2.2f, (moved > 0f ? 0.50f : 0.34f) * Random.Range(0.8f, 1f), 2f, 34f, (moved > 0f ? 0.74f : 0.66f) * Random.Range(0.95f, 1.05f), false); } if (Height <= 0f && shut) ThresholdSfx.At(shut, transform.position + Vector3.up * 0.3f, 0.45f, 2.4f, 45f, 0.95f);
        }
    }
}

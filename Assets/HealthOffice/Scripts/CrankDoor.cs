using UnityEngine;
using Vanth.Threshold;

namespace Vanth.Health
{
    /// <summary>
    /// A fire door that has to be wound up by hand. While the handle is held the leaf climbs; let go, and it comes down again, slowly, tooth by tooth, but never on
    /// somebody who stands under it. Two ways to pass: go under in good time, or wind it to the very top, where it catches and stays.
    /// </summary>
    public class CrankDoor : MonoBehaviour
    {
        public Transform leaf; public CrankHandle[] handles = new CrankHandle[0]; public float travel = 2.22f; [Tooltip("Metres per second.")] public float wind = 0.37f, sink = 0.15f; [Tooltip("Seconds it hangs before it begins to sink.")] public float hang = 0.7f;
        public AudioClip[] teeth = new AudioClip[0]; public AudioClip caught, down; public string id = "crank"; [Tooltip("Already up when a journey begins again at this checkpoint or later.")] public int openFrom;
        public float Height { get; private set; }
        /// <summary>Wound to the top: it stays there.</summary>
        public bool Caught { get; private set; }
        CrankHandle held; float left = -99f, tooth, turned; Vector3 rest; Parkour.Player.PlayerMovement body; CapsuleCollider shape;
        void Awake() { rest = leaf.localPosition; }
        void Start() { if (HealthSave.Did(id) || openFrom > 0 && HealthSave.Checkpoint >= openFrom) { Caught = true; Height = travel; } Show(0f); if (AirSystem.Instance) AirSystem.Instance.Died += Free; }
        void OnDestroy() { if (AirSystem.Instance) AirSystem.Instance.Died -= Free; }
        void Free() { Caught = true; }
        public void Grip(CrankHandle h) => held = h;
        void Show(float d) { leaf.localPosition = rest + Vector3.up * Height; turned += d; foreach (var h in handles) h.arm.localRotation = Quaternion.Euler(0f, 0f, h.turns * turned); }
        void Update()
        {
            float dt = Time.deltaTime; var st = HealthStage.Instance; if (dt <= 0f || !st || !st.Player) return; if (Caught) { if (Height < travel) { Height = Mathf.MoveTowards(Height, travel, dt * 0.5f); Show(0f); } held = null; return; }
            if (held && (!HoldKey.Down || !held.Within(st))) held = null; float was = Height;
            if (held) { left = Time.time; Height = Mathf.Min(travel, Height + wind * dt); Tick(Height - was, 0.62f, 1f); Show((Height - was) * 640f); if (Height >= travel) { Caught = true; HealthSave.Do(id); ThresholdSfx.At(caught, transform.position + Vector3.up * 1.6f, 0.9f, 2f, 45f, 0.92f); } return; }
            if (Height <= 0f || Time.time - left < hang) return; float floor = 0f;
            if (!body) { body = st.Player; shape = body.GetComponent<CapsuleCollider>(); } var p = transform.InverseTransformPoint(body.SimulatedPosition); if (Mathf.Abs(p.x) < 1.2f && Mathf.Abs(p.z) < 0.62f) floor = p.y + (shape ? shape.height : 1.8f) + 0.12f;
            if (Height <= floor) return; Height = Mathf.Max(floor, Height - sink * dt); Tick(was - Height, 0.30f, 0.86f); Show((Height - was) * 640f); if (Height <= 0f) ThresholdSfx.At(down, transform.position + Vector3.up * 0.2f, 0.45f, 2.4f, 50f, 1f);
        }
        void Tick(float d, float v, float pitch) { tooth += d; if (tooth < 0.062f || teeth.Length == 0) return; tooth = 0f; var at = held ? held.FocusPoint : transform.position + Vector3.up * 1.4f; ThresholdSfx.At(teeth[Random.Range(0, teeth.Length)], at, v * Random.Range(0.8f, 1f), 1.6f, 30f, pitch * Random.Range(0.94f, 1.05f), false); }
        /// <summary>At once to a height (tests).</summary>
        public void SetInstant(float h, bool stays) { Height = h; Caught = stays; left = Time.time; Show(0f); }
    }
}

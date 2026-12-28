using System.Collections;
using UnityEngine;
using Vanth.Citadel;
using Vanth.Threshold;

namespace Vanth.Health
{
    /// <summary>The beam that lies across a door in four hooks. It is lifted out and dropped beside the door, once and for all; then the leaves can be pushed.</summary>
    public class DoorBar : Interactable
    {
        public PushDoor door; public Transform beam; [Tooltip("Where it lies afterwards (local place and turn).")] public Vector3 lies, turned; public AudioClip lift, fall; [Tooltip("Already gone when a journey begins again at this checkpoint or later.")] public int openFrom = 112;
        public bool Gone { get; private set; }
        public override string Verb => "act.bar";
        public override bool CanInteract(Vector3 eye) => !Gone && transform.InverseTransformPoint(eye).z < 0f;
        void Awake() { door.Barred = true; }
        void Start() { if (!HealthSave.Has(HealthSave.Flag.Bolt) && HealthSave.Checkpoint < openFrom) return; Gone = true; door.Barred = false; beam.SetLocalPositionAndRotation(lies, Quaternion.Euler(turned)); door.SetInstant(door.high); }
        public override void Interact() { if (!Gone) StartCoroutine(Off()); }
        IEnumerator Off()
        {
            Gone = true; HealthSave.Add(HealthSave.Flag.Bolt); ThresholdSfx.At(lift, FocusPoint, 0.9f, 1.8f, 40f, 0.9f); Vector3 a = beam.localPosition, up = a + new Vector3(0f, 0.17f, 0f), out_ = up + new Vector3(0.05f, 0f, -0.30f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.75f) { float k = Mathf.SmoothStep(0f, 1f, t); beam.localPosition = Vector3.Lerp(a, up, k); beam.localRotation = Quaternion.Euler(0f, 0f, 3.5f * Mathf.Sin(k * Mathf.PI)); yield return null; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f) { beam.localPosition = Vector3.Lerp(up, out_, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            var q = Quaternion.Euler(turned); var side = new Vector3(lies.x, out_.y, lies.z); for (float t = 0f; t < 1f; t += Time.deltaTime / 0.55f) { float k = Mathf.SmoothStep(0f, 1f, t); beam.localPosition = Vector3.Lerp(out_, side, k); beam.localRotation = Quaternion.Slerp(Quaternion.identity, q, k); yield return null; }
            float v = 0f, y = side.y; while (y > lies.y) { v += 9.8f * Time.deltaTime; y = Mathf.Max(lies.y, y - v * Time.deltaTime); beam.localPosition = new Vector3(side.x, y, side.z); yield return null; }
            ThresholdSfx.At(fall, beam.position, 0.95f, 2.4f, 60f, 0.84f); beam.SetLocalPositionAndRotation(lies, q); yield return new WaitForSeconds(0.35f); door.Barred = false; door.Ease(17f);
        }
    }
}

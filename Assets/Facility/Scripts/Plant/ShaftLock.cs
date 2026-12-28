using System.Collections;
using UnityEngine;
using Vanth.Threshold;

namespace Vanth.Facility
{
    /// <summary>The yellow clamp on the coupling. Its screw is loosened, then it is lifted off and leaned against the plinth.</summary>
    public class ShaftLock : HandWork
    {
        public Transform clamp, screw, aside; public float seconds = 4.2f; public AudioClip[] squeak = new AudioClip[0]; public AudioClip off; public bool Off { get; private set; } public float Loose { get; private set; } float step; Vector3 at; Quaternion turned; protected override bool Usable => Loose < 1f; void Awake() { at = screw.localPosition; turned = screw.localRotation; }
        protected override void Work(float dt, bool on)
        {
            if (!on) return; Loose = Mathf.Min(1f, Loose + dt / seconds); screw.localRotation = turned * Quaternion.Euler(0f, -Loose * 1440f, 0f); screw.localPosition = at + Vector3.up * (0.062f * Loose); step -= dt; if (step <= 0f && squeak.Length > 0) { step = Random.Range(0.55f, 0.8f); ThresholdSfx.At(squeak[Random.Range(0, squeak.Length)], FocusPoint, Random.Range(0.24f, 0.36f), 1.4f, 26f, Random.Range(0.92f, 1.06f)); } if (Loose >= 1f) StartCoroutine(Lift());
        }
        IEnumerator Lift()
        {
            var p = clamp.position; var q = clamp.rotation; for (float t = 0f; t < 1f; t += Time.deltaTime / 1.25f) { float e = Mathf.SmoothStep(0f, 1f, t); var m = Vector3.Lerp(p, aside.position, e); m.y += 0.34f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, e * 1.02f)); clamp.SetPositionAndRotation(m, Quaternion.Slerp(q, aside.rotation, Mathf.InverseLerp(0.25f, 1f, e))); yield return null; } clamp.SetPositionAndRotation(aside.position, aside.rotation); if (off) ThresholdSfx.At(off, clamp.position, 0.7f, 2.4f, 45f); Off = true;
        }
    }
}

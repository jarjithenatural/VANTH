using System.Collections;
using UnityEngine;
using Vanth.Threshold;

namespace Vanth.Health
{
    /// <summary>A torn piece of duct that hangs from the ceiling gives way by a hand's breadth or two, right before the player, and dust runs out of it.</summary>
    public class HauntDrop : Haunt
    {
        [Header("What happens")] public Transform what; [Tooltip("World metres and degrees.")] public Vector3 by, turn; public float seconds = 0.42f; public AudioClip crack, after; public ParticleSystem dust; public int grains = 60;
        Vector3 a; Quaternion q; void Awake() { a = what.position; q = what.rotation; }
        void Set(float k) => what.SetPositionAndRotation(a + by * k, q * Quaternion.Euler(turn * k));
        protected override void Restore() => Set(1f);
        protected override IEnumerator Play()
        {
            ThresholdSfx.At(crack, Target, 0.9f, 2f, 40f, 0.92f); Dim(0.25f, 1.2f); if (dust) { dust.transform.position = Target; dust.Emit(grains); } for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { Set(t * t); yield return null; }
            if (after) ThresholdSfx.At(after, Target, 0.6f, 1.6f, 25f, 1f); if (dust) dust.Emit(grains / 2); for (float t = 0f; t < 1f; t += Time.deltaTime / 1.3f) { Set(1f - 0.10f * Mathf.Abs(Mathf.Sin(t * 9f)) * (1f - t) * (1f - t)); yield return null; } Set(1f);
        }
    }
}

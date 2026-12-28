using System.Collections;
using UnityEngine;
using Vanth.Threshold;

namespace Vanth.Health
{
    /// <summary>One heavy blow from inside against the steel door the player is just passing. The door shudders, dust falls from its frame, and then nothing.</summary>
    public class HauntBlow : Haunt
    {
        [Header("What happens")] public Transform leaf; public AudioClip blow; public ParticleSystem dust; public int grains = 40; [Tooltip("Which way the door is struck (world).")] public Vector3 towards = Vector3.right; public Vector3 dustAt;
        protected override IEnumerator Play()
        {
            ThresholdSfx.At(blow, Target, 1f, 2.4f, 60f, 1f); Dim(0.45f, 1.4f); if (dust) { dust.transform.position = dustAt; dust.Emit(grains); } var a = leaf.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { leaf.position = a + towards * (0.022f * Mathf.Exp(-t * 5f) * Mathf.Cos(t * 42f)); yield return null; } leaf.position = a;
        }
    }
}

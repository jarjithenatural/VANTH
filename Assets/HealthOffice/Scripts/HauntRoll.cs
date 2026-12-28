using System.Collections;
using UnityEngine;
using Vanth.Threshold;

namespace Vanth.Health
{
    /// <summary>A wheelchair rolls a metre by itself, in front of the player, and stands still again.</summary>
    public class HauntRoll : Haunt
    {
        [Header("What happens")] public Transform what; [Tooltip("World metres and degrees.")] public Vector3 by, turn; public float seconds = 2.6f; public AudioClip wheels; [Range(0f, 1f)] public float volume = 0.6f;
        void Set(Vector3 a, Quaternion q, float k) => what.SetPositionAndRotation(a + by * k, q * Quaternion.Euler(turn * k));
        protected override void Restore() => Set(what.position, what.rotation, 1f);
        protected override IEnumerator Play()
        {
            var a = what.position; var q = what.rotation; var body = what.GetComponent<Rigidbody>(); if (wheels) ThresholdSfx.At(wheels, what.position, volume, 1.6f, 30f, 0.9f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { if (body && !body.isKinematic) yield break; float k = 1f - (1f - t) * (1f - t); Set(a, q, k); yield return null; } if (!body || body.isKinematic) Set(a, q, 1f);
        }
    }
}

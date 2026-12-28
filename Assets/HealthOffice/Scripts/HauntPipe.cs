using System.Collections;
using UnityEngine;
using Vanth.Threshold;

namespace Vanth.Health
{
    /// <summary>The steam pipe in the passage gives way right in front of the player: one hard hiss, white steam, and from then on nobody goes through here (SteamWall).</summary>
    public class HauntPipe : Haunt
    {
        [Header("What happens")] public SteamWall steam; public AudioClip burst; public Transform pipe;
        protected override IEnumerator Play()
        {
            HealthSave.Add(HealthSave.Flag.Pipe); ThresholdSfx.At(burst, Target, 0.95f, 2.6f, 60f, 1f); steam.Blow(); Dim(0.35f, 1.8f); if (!pipe) yield break; var rest = pipe.localPosition;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.6f) { float k = (1f - t) * (1f - t); pipe.localPosition = rest + new Vector3(Mathf.Sin(Time.time * 83f), Mathf.Sin(Time.time * 97f), Mathf.Sin(Time.time * 71f)) * (0.006f * k); yield return null; } pipe.localPosition = rest;
        }
    }
}

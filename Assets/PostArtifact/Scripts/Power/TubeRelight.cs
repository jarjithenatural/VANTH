using System.Collections;
using UnityEngine;

namespace Vanth.PostArtifact
{
    /// <summary>A dead fluorescent lamp that comes back when its feeder is alive. Its light is live, not baked. It catches in two soft steps.</summary>
    public class TubeRelight : MonoBehaviour
    {
        public Renderer tube; public int slot; public Color glow = Color.white; public Light lamp; public float power = 3f;
        [Tooltip("Catches together with this feeder lamp.")] public int after;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), Base = Shader.PropertyToID("_BaseColor"); MaterialPropertyBlock block;
        public void SetInstant(bool on) { StopAllCoroutines(); Set(on ? 1f : 0f); }
        public void Relight() { StopAllCoroutines(); StartCoroutine(Catch()); }
        IEnumerator Catch()
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.18f) { Set(0.35f * t); yield return null; }
            yield return new WaitForSeconds(0.35f); for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f) { Set(Mathf.Lerp(0.35f, 1f, t * t)); yield return null; } Set(1f);
        }
        void Set(float k)
        {
            if (block == null) block = new MaterialPropertyBlock(); if (lamp) { lamp.intensity = power * k; lamp.enabled = k > 0.01f; }
            if (tube) { tube.GetPropertyBlock(block, slot); block.SetColor(Emission, glow * k); var c = tube.sharedMaterials[slot].GetColor(Base) * Mathf.Lerp(0.22f, 1f, k); c.a = 1f; block.SetColor(Base, c); tube.SetPropertyBlock(block, slot); }
        }
    }
}

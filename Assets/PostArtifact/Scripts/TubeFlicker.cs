using UnityEngine;

namespace Vanth.PostArtifact
{
    /// <summary>One tired fluorescent tube. It burns steadily, and every now and then it drops out for a few short moments.</summary>
    public class TubeFlicker : MonoBehaviour
    {
        public Light lamp;
        public Renderer tube;
        public int slot;
        public Vector2 calm = new Vector2(16f, 48f);

        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block; Color glow; float power, next, level = 1f; int dips;

        void Awake()
        {
            block = new MaterialPropertyBlock(); if (lamp) power = lamp.intensity;
            if (tube && slot >= 0 && slot < tube.sharedMaterials.Length) glow = tube.sharedMaterials[slot].GetColor(Emission); else tube = null;
            next = Time.time + Random.Range(calm.x, calm.y) * 0.5f;
        }

        void Update()
        {
            if (Time.time < next) return;
            if (level < 1f) { Set(1f); dips--; next = Time.time + (dips > 0 ? Random.Range(0.05f, 0.22f) : Random.Range(calm.x, calm.y)); return; }
            if (dips <= 0) dips = Random.Range(2, 5);
            Set(Random.Range(0.04f, 0.35f)); next = Time.time + Random.Range(0.04f, 0.11f);
        }

        void OnDisable() { if (block != null) Set(1f); }

        void Set(float k)
        {
            level = k; if (lamp) lamp.intensity = power * k;
            if (tube) { tube.GetPropertyBlock(block, slot); block.SetColor(Emission, glow * k); tube.SetPropertyBlock(block, slot); }
        }
    }
}

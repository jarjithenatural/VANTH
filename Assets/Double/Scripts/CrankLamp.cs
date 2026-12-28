using UnityEngine;

namespace Vanth.TheDouble
{
    /// <summary>A lamp that has only the current of one crank. It comes up with the turning and dies with it.</summary>
    public class CrankLamp : MonoBehaviour
    {
        public HandCrank crank; public Light[] lights = new Light[0]; public Renderer glass; [ColorUsage(false, true)] public Color glow = new Color(1f, 0.93f, 0.8f) * 6f; [Tooltip("Per second.")] public float rise = 1.5f, fall = 1.1f;
        /// <summary>0 dark, 1 full.</summary>
        public float Lit { get; private set; }
        /// <summary>More current than it is made for: 0 none, 1 at full overdrive.</summary>
        public float Surge { get; private set; }
        float[] power; MaterialPropertyBlock block; static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        void Awake() { block = new MaterialPropertyBlock(); power = new float[lights.Length]; for (int i = 0; i < lights.Length; i++) power[i] = lights[i].intensity; Show(); }
        void Update() { float dt = Time.deltaTime; if (dt <= 0f) return; float to = crank ? Mathf.Min(1f, crank.Speed) : 0f; Surge = crank ? Mathf.InverseLerp(1.15f, 5f, crank.Speed) : 0f; Lit = Mathf.MoveTowards(Lit, to, dt * (to > Lit ? rise : fall)); Show(); }
        void Show()
        {
            // a small dynamo: twice in every turn it gives a little less
            float v = Lit * Lit * (1f + 1.5f * Surge) * (1f - 0.07f * (1f - Surge) * Mathf.Abs(Mathf.Sin((crank ? crank.Turned : 0f) * Mathf.Deg2Rad))); for (int i = 0; i < lights.Length; i++) { lights[i].intensity = power[i] * v; lights[i].enabled = v > 0.002f; }
            if (glass) { glass.GetPropertyBlock(block); block.SetColor(Emission, glow * v); glass.SetPropertyBlock(block); }
        }
    }
}

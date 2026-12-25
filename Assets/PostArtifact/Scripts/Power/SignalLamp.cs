using UnityEngine;

namespace Vanth.PostArtifact
{
    /// <summary>A small coloured lamp on a machine. It has a heavy filament: it fades in and out, it never flashes.</summary>
    public class SignalLamp : MonoBehaviour
    {
        public Renderer lens;
        public Color color = Color.red;
        [Tooltip("How bright the lens is when lit.")] public float glow = 5f;
        [Tooltip("Optional: the little light it throws on what is around it.")] public Light spill;
        public float spillPower = 0.35f;
        public bool on;
        [Tooltip("Turns per second between dim and bright. 0 = steady.")] public float pulse;

        public float Level { get; private set; }
        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), Base = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock block; float shown = -1f, phase;

        void OnEnable() { Level = on ? 1f : 0f; Show(); }
        public void Set(bool value, float pulsing = 0f) { on = value; pulse = pulsing; }
        public void SetInstant(bool value) { on = value; pulse = 0f; Level = value ? 1f : 0f; shown = -1f; Show(); }

        void Update()
        {
            float want = on ? 1f : 0f;
            if (on && pulse > 0f) { phase += Time.deltaTime * pulse; want = 0.35f + 0.65f * (0.5f - 0.5f * Mathf.Cos(phase * Mathf.PI * 2f)); } else phase = 0f;
            Level = Mathf.MoveTowards(Level, want, Time.deltaTime / (want > Level ? 0.10f : 0.22f)); if (!Mathf.Approximately(Level, shown)) Show();
        }

        void Show()
        {
            shown = Level; if (block == null) block = new MaterialPropertyBlock();
            if (lens) { block.SetColor(Emission, color * (glow * Level * Level)); block.SetColor(Base, Color.Lerp(color * 0.16f, color * 0.6f, Level)); lens.SetPropertyBlock(block); }
            if (spill) { spill.color = color; spill.intensity = spillPower * Level; spill.enabled = Level > 0.01f; }
        }
    }
}

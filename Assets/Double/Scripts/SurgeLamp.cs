using UnityEngine;
using Vanth.Threshold;

namespace Vanth.TheDouble
{
    /// <summary>A big old lamp that strikes when the wheel is strong enough: it burns, and dims as the wheel runs down. With too little current its wire only glimmers.</summary>
    public class SurgeLamp : MonoBehaviour
    {
        public SurgeWheel wheel; public Light[] lights = new Light[0]; public Renderer glass; [Tooltip("Strength of the wheel at which it strikes, and at which it goes out.")] public float on = 0.4f, off = 0.2f; [ColorUsage(false, true)] public Color glow = new Color(1f, 0.90f, 0.72f) * 9f; public AudioClip relay; [Tooltip("It fails once for a moment before it burns. Only for single lamps: a whole row that does it would flash.")] public bool stumbles;
        /// <summary>0 dark, 1 full.</summary>
        public float Lit { get; private set; }
        public bool Burning { get; private set; }
        float[] power; float since = 99f, now; MaterialPropertyBlock block; static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        void Awake() { block = new MaterialPropertyBlock(); power = new float[lights.Length]; for (int i = 0; i < lights.Length; i++) power[i] = lights[i].intensity; Show(); }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; since += dt; float s = wheel ? wheel.Spin : 0f; if (!Burning && s >= on) { Burning = true; since = 0f; if (relay) ThresholdSfx.At(relay, transform.position, 0.85f, 4f, 60f, Random.Range(0.94f, 1.04f)); } else if (Burning && s <= off) { Burning = false; since = 0f; }
            float to = Burning ? (stumbles && since < 0.24f ? (since < 0.07f ? 0.55f : 0.06f) : Mathf.Lerp(0.45f, 1f, Mathf.InverseLerp(off, 0.85f, s))) : 0f; now = Mathf.MoveTowards(now, to, dt * (to > now ? 7f : Burning ? 9f : 1.1f)); Lit = now; Show();
        }
        void Show()
        {
            float v = now * now; for (int i = 0; i < lights.Length; i++) { lights[i].intensity = power[i] * v; lights[i].enabled = v > 0.002f; } if (!glass) return; float weak = wheel ? Mathf.InverseLerp(0.004f, 0.045f, wheel.Current) * 0.05f : 0f; glass.GetPropertyBlock(block); block.SetColor(Emission, v > weak ? glow * v : new Color(1f, 0.26f, 0.05f) * (glow.r * weak)); glass.SetPropertyBlock(block);
        }
    }
}

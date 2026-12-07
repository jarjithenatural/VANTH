using UnityEngine;

namespace Vanth.Relay
{
    /// <summary>
    /// A beacon pedestal. Each one stands at a checkpoint. It is Dormant (dark), the current Target
    /// (its light column pulses, visible across the whole world), or Lit (steady warm column).
    /// The light columns are the game's only direction: you always see where the next one is.
    /// </summary>
    public class Vessel : MonoBehaviour
    {
        public enum State { Dormant, Target, Lit }

        [Tooltip("Must match the Checkpoint.index this vessel belongs to.")]
        public int index;
        [Tooltip("Short name shown when it is lit, e.g. 'THE LONG GALLERY'.")]
        public string displayName = "VESSEL";
        public Renderer core;
        public Renderer beam;
        public Light coreLight;

        [ColorUsage(false, true)] public Color emberColor = new Color(4.2f, 1.9f, 0.6f, 1f);
        [ColorUsage(false, true)] public Color dormantColor = new Color(0.04f, 0.035f, 0.03f, 1f);
        public Color beamColor = new Color(1f, 0.62f, 0.32f, 1f);
        public float beamLitAlpha = 0.16f;
        public float beamTargetAlpha = 0.32f;
        public float coreLightIntensity = 6f;

        public State Current { get; private set; } = State.Dormant;

        MaterialPropertyBlock block;
        float igniteTime = -999f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            block = new MaterialPropertyBlock();
            Apply();
        }

        public void SetState(State s)
        {
            if (s == State.Lit && Current != State.Lit) igniteTime = Time.time;
            Current = s;
            Apply();
        }

        void Update() => Apply();

        void Apply()
        {
            if (block == null) block = new MaterialPropertyBlock();
            float t = Time.time;
            float flare = Mathf.Clamp01(1f - (t - igniteTime) / 1.6f); // brief flash when lit

            Color coreCol;
            float beamA, lightI;
            switch (Current)
            {
                case State.Lit:
                    float flicker = 0.92f + 0.08f * Mathf.PerlinNoise(t * 3.1f, index * 7.3f);
                    coreCol = emberColor * (flicker + flare * 2.5f);
                    beamA = beamLitAlpha * (1f + flare * 2f);
                    lightI = coreLightIntensity * (flicker + flare * 2f);
                    break;
                case State.Target:
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.2f);
                    coreCol = Color.Lerp(dormantColor, emberColor * 0.25f, pulse);
                    beamA = Mathf.Lerp(beamTargetAlpha * 0.45f, beamTargetAlpha, pulse);
                    lightI = coreLightIntensity * 0.15f * pulse;
                    break;
                default:
                    coreCol = dormantColor;
                    beamA = 0f;
                    lightI = 0f;
                    break;
            }

            if (core != null)
            {
                core.GetPropertyBlock(block);
                block.SetColor(BaseColor, coreCol); // unlit HDR: glows and blooms
                core.SetPropertyBlock(block);
            }
            if (beam != null)
            {
                beam.enabled = beamA > 0.001f;
                beam.GetPropertyBlock(block);
                var c = beamColor; c.a = beamA;
                block.SetColor(BaseColor, c);
                beam.SetPropertyBlock(block);
            }
            if (coreLight != null)
            {
                coreLight.enabled = lightI > 0.01f;
                coreLight.intensity = lightI;
            }
        }
    }
}

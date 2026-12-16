using UnityEngine;

namespace Vanth.Threshold
{
    // Light-only: placed by VANTH/Apply Threshold Visual Upgrade; nothing here is read by the stalker, the hiding rules or the sound.
    /// <summary>A few slit lights drift slowly brighter and dimmer, as cloud passes over the slot far above (P7).
    /// Period 20-40 s, +-15%: far too slow to read as flicker.</summary>
    public class SlitDrift : MonoBehaviour
    {
        public Light[] lights = new Light[0];
        public float amount = 0.15f;
        public Vector2 period = new Vector2(20f, 40f);
        float[] baseI, rate, phase;

        void Start()
        {
            baseI = new float[lights.Length]; rate = new float[lights.Length]; phase = new float[lights.Length];
            var rng = new System.Random(380);
            for (int i = 0; i < lights.Length; i++)
            {
                baseI[i] = lights[i] ? lights[i].intensity : 0f;
                rate[i] = Mathf.PI * 2f / Mathf.Lerp(period.x, period.y, (float)rng.NextDouble());
                phase[i] = (float)rng.NextDouble() * 10f;
            }
        }

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < lights.Length; i++)
                if (lights[i]) lights[i].intensity = baseI[i] * (1f + amount * Mathf.Sin(t * rate[i] + phase[i]));
        }
    }
}

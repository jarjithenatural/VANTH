using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// Pale lumen stone: it drinks light. Two kinds:
    ///  - a SURFACE (it has a collider): light that strikes it stops there and the stone wakes;
    ///  - a VEIN (no collider for the light): light passing within 'radius' of it wakes it and carries on.
    /// Any light wakes lumen, even the weak light split off a cracked mirror (only lenses ask for full light).
    /// It shows nothing but a faint warmth in the stone; what it drives (a bridge, a door) shows the rest.
    /// </summary>
    public class RelayLumen : MonoBehaviour
    {
        public enum Kind { Surface, Vein }
        public Kind kind = Kind.Surface;
        [Tooltip("Vein: light passing this close to the point wakes it.")]
        public float radius = 0.6f;
        public Renderer[] glows = new Renderer[0];
        public Light glowLight;
        public float lightIntensity = 1.5f;
        [ColorUsage(false, true)] public Color litColor = new Color(0.9f, 0.92f, 1f, 1f);
        [ColorUsage(false, true)] public Color darkColor = new Color(0.05f, 0.052f, 0.06f, 1f);

        /// <summary>How much light falls on it this frame (0..1), set by the tracer.</summary>
        public float Power { get; private set; }
        /// <summary>Smoothed: rises over ~0.4 s, falls over ~1 s.</summary>
        public float Shown { get; private set; }
        public bool Lit => Shown > 0.5f;
        public Vector3 Centre => transform.position;

        float frameSum; int frame = -1;
        MaterialPropertyBlock mpb;

        void Awake() { mpb = new MaterialPropertyBlock(); Paint(); }

        /// <summary>Called by the tracer every frame light reaches it.</summary>
        public void Receive(float power)
        {
            if (frame != Time.frameCount) { frame = Time.frameCount; frameSum = 0f; }
            frameSum = Mathf.Max(frameSum, power);
        }

        /// <summary>Distance from a straight beam segment to this vein's centre (or infinity if it passes beyond the ends).</summary>
        public bool Touches(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a; float len = d.magnitude;
            if (len < 1e-4f) return false;
            d /= len;
            float along = Vector3.Dot(Centre - a, d);
            if (along < 0f || along > len) return false;
            return Vector3.Distance(a + d * along, Centre) <= radius;
        }

        void LateUpdate()
        {
            // The tracers run in LateUpdate too; read last frame's sum so the order does not matter.
            Power = frame >= Time.frameCount - 1 ? frameSum : 0f;
            float target = Power > 0.01f ? 1f : 0f;
            Shown = Mathf.MoveTowards(Shown, target, Time.deltaTime * (target > Shown ? 2.5f : 1f));
            Paint();
        }

        /// <summary>Restoring a saved state: show lit at once.</summary>
        public void ForceShown(float k) { Shown = k; Paint(); }

        void Paint()
        {
            if (mpb == null) return;
            Color c = Color.Lerp(darkColor, litColor, Mathf.SmoothStep(0f, 1f, Shown));
            foreach (var r in glows)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", c); mpb.SetColor("_EmissionColor", c);
                r.SetPropertyBlock(mpb);
            }
            if (glowLight != null) { glowLight.intensity = lightIntensity * Shown; glowLight.enabled = Shown > 0.01f; }
        }
    }
}

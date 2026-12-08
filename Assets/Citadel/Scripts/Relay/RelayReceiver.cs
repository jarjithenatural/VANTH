using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// THE LIGHT RELAY: a ring of stone holding a lens, raised on a pillar. Light can pass straight through the
    /// lens. It wakes only when the light enters through the flared mouth (the intake) and leaves by the narrow
    /// side: then it burns white and sings. Passed the other way it only knocks, dull, and shows a cold glint.
    /// Light that meets the ring off its axis is stopped by the stone.
    /// </summary>
    public class RelayReceiver : MonoBehaviour
    {
        public enum State { Dark, Wrong, Lit }

        [Tooltip("Centre of the lens. Its forward is the direction light must travel to wake it.")]
        public Transform aperture;
        public float apertureRadius = 0.36f;
        [Tooltip("Radius of the stone ring: off-axis light within this distance of the centre is blocked.")]
        public float housingRadius = 1.05f;
        public Renderer[] glows = new Renderer[0];
        public Light glowLight;
        public float pitch = 1f;
        [ColorUsage(false, true)] public Color litColor = new Color(3.2f, 3.3f, 3.5f, 1f);
        [ColorUsage(false, true)] public Color wrongColor = new Color(0.22f, 0.3f, 0.48f, 1f);
        [ColorUsage(false, true)] public Color darkColor = new Color(0.015f, 0.016f, 0.02f, 1f);
        public float lightIntensity = 3f;

        public State Current { get; private set; }
        State pending; float pendingSince;
        Color shown; MaterialPropertyBlock mpb;

        public Vector3 Centre => aperture != null ? aperture.position : transform.position;
        public Vector3 Axis => aperture != null ? aperture.forward : transform.forward;

        void Awake() { mpb = new MaterialPropertyBlock(); shown = darkColor; Paint(); }

        /// <summary>Called by the relay every frame with what the light is doing here. A state must hold for a
        /// moment before it sounds (a beam sweeping past while a panel turns does not ring every lens).</summary>
        public void Report(State s)
        {
            if (s != pending) { pending = s; pendingSince = Time.time; }
            if (pending != Current && Time.time - pendingSince > 0.12f)
            {
                var was = Current;
                Current = pending;
                if (Current == State.Lit) CitadelSfx.At(CitadelSfx.Set(), Centre, 0.8f, 6f, 160f, pitch);
                else if (Current == State.Wrong) CitadelSfx.At(CitadelSfx.Muted(), Centre, 0.55f, 5f, 110f, pitch);
                else if (was == State.Lit) CitadelSfx.At(CitadelSfx.Muted(), Centre, 0.3f, 5f, 90f, pitch * 0.7f);
            }
        }

        /// <summary>Show a state at once (restoring a solved chamber).</summary>
        public void ForceState(State s) { pending = Current = s; shown = Target(); Paint(); }

        Color Target() => Current == State.Lit ? litColor : Current == State.Wrong ? wrongColor : darkColor;

        void Update()
        {
            Color target = Target();
            // A woken lens blooms up over half a second; a wrong pass is only a glint; going dark is slower.
            float rate = Current == State.Lit ? 2.2f : Current == State.Wrong ? 5f : 1.2f;
            shown = Color.Lerp(shown, target, 1f - Mathf.Exp(-rate * Time.deltaTime));
            if (Current == State.Wrong) shown = Color.Lerp(shown, darkColor, 0.02f + 0.02f * Mathf.PerlinNoise(Time.time * 7f, pitch));
            Paint();
        }

        void Paint()
        {
            if (mpb == null) return;
            foreach (var r in glows)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", shown);
                mpb.SetColor("_EmissionColor", shown);
                r.SetPropertyBlock(mpb);
            }
            if (glowLight != null)
            {
                float k = Mathf.InverseLerp(darkColor.maxColorComponent, litColor.maxColorComponent, shown.maxColorComponent);
                glowLight.intensity = lightIntensity * k;
                glowLight.enabled = k > 0.01f;
            }
        }

        /// <summary>
        /// What a straight beam segment from 'a' to 'b' does here: passes clear (false), or meets the ring.
        /// When it meets the ring: 'through' says whether it threads the lens (on axis, either way), 'stopAt' is
        /// where the stone stops it otherwise, and 'state' what the lens shows.
        /// </summary>
        public bool Meet(Vector3 a, Vector3 b, out bool through, out Vector3 stopAt, out State state, out float along)
        {
            through = false; stopAt = b; state = State.Dark; along = 0f;
            Vector3 c = Centre, d = b - a;
            float len = d.magnitude;
            if (len < 1e-4f) return false;
            d /= len;
            along = Vector3.Dot(c - a, d);
            if (along < 0f || along > len) return false;
            Vector3 closest = a + d * along;
            float off = Vector3.Distance(closest, c);
            if (off > housingRadius) return false;
            float align = Vector3.Dot(d, Axis);
            if (Mathf.Abs(align) > 0.996f && off < apertureRadius)
            {
                through = true;
                state = align > 0f ? State.Lit : State.Wrong;
                return true;
            }
            // Off axis: stopped where the beam reaches the stone ring.
            float back = Mathf.Sqrt(Mathf.Max(0f, housingRadius * housingRadius - off * off)) * 0.55f;
            stopAt = a + d * Mathf.Max(0f, along - back);
            along = Mathf.Max(0f, along - back);
            return true;
        }
    }
}

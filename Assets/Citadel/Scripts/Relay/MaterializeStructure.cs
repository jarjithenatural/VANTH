using UnityEngine;
using Parkour.Player;

namespace Vanth.Citadel
{
    /// <summary>
    /// WHILE LIT: steps or a span of lumen stone that is only there while the light reaches its vein. It gathers
    /// out of the dark a piece at a time (motes drift up as it forms), and comes apart the same way, slowly, after
    /// the light leaves. You can stand on a piece only once it is whole.
    /// </summary>
    public class MaterializeStructure : LightStructure
    {
        public Renderer[] pieces = new Renderer[0];
        public float appearSeconds = 1.4f, vanishSeconds = 2.4f, stagger = 0.22f;
        public ParticleSystem motes;
        public float motesPerSecond = 60f;

        float[] m; Collider[] cols; float sinceChange; bool lastActive;
        MaterialPropertyBlock mpb; AudioSource hum;
        static readonly int Cutoff = Shader.PropertyToID("_Cutoff");

        protected override void Awake()
        {
            base.Awake();
            mpb = new MaterialPropertyBlock();
            m = new float[pieces.Length]; cols = new Collider[pieces.Length];
            for (int i = 0; i < pieces.Length; i++) if (pieces[i]) cols[i] = pieces[i].GetComponent<Collider>();
            Apply(0f);
        }

        protected override void Snap(bool active) { for (int i = 0; i < m.Length; i++) m[i] = active ? 1f : 0f; Apply(0f); }

        protected override void OnWake() { CitadelSfx.At(CitadelSfx.Set(), transform.position, 0.4f, 6f, 120f, 1.35f); }
        protected override void OnSleep() { CitadelSfx.At(CitadelSfx.Muted(), transform.position, 0.35f, 6f, 100f, 0.8f); }

        protected override void Tick(bool active, float dt)
        {
            if (active != lastActive) { lastActive = active; sinceChange = 0f; }
            sinceChange += dt;
            float moving = 0f;
            for (int i = 0; i < m.Length; i++)
            {
                // Pieces form in order from the first, and come apart from the last.
                int order = active ? i : m.Length - 1 - i;
                if (sinceChange < order * stagger) continue;
                float before = m[i];
                m[i] = Mathf.MoveTowards(m[i], active ? 1f : 0f, dt / (active ? appearSeconds : vanishSeconds));
                moving += Mathf.Abs(m[i] - before);
            }
            Apply(moving / Mathf.Max(dt, 1e-4f));
        }

        void Apply(float change)
        {
            float t = Time.time;
            float sum = 0f;
            for (int i = 0; i < pieces.Length; i++)
            {
                var r = pieces[i]; if (r == null) continue;
                float k = m[i];
                sum += k;
                // The noise in the stone's alpha decides which grains are there: cutoff 1 = none, 0 = all.
                float cut = 1.02f - k * 1.04f;
                if (Fading && k > 0.5f) cut += 0.06f + 0.05f * Mathf.Sin(t * 17f + i); // it shivers before it goes
                r.enabled = k > 0.005f;
                r.GetPropertyBlock(mpb); mpb.SetFloat(Cutoff, Mathf.Clamp01(cut)); r.SetPropertyBlock(mpb);
                if (cols[i] != null)
                {
                    if (!cols[i].enabled && k > 0.85f) cols[i].enabled = true;
                    else if (cols[i].enabled && k < 0.5f) cols[i].enabled = false;
                }
            }
            if (motes != null)
            {
                var em = motes.emission; em.rateOverTime = Mathf.Min(motesPerSecond * change, 120f);
                if (!motes.isPlaying) motes.Play();
            }
            float avg = pieces.Length > 0 ? sum / pieces.Length : 0f;
            if (hum == null && avg > 0.01f)
            {
                hum = gameObject.AddComponent<AudioSource>();
                hum.clip = CitadelSfx.Hum(); hum.loop = true; hum.pitch = 1.5f;
                hum.spatialBlend = 1f; hum.rolloffMode = AudioRolloffMode.Linear; hum.minDistance = 3f; hum.maxDistance = 30f; hum.dopplerLevel = 0f;
                hum.Play();
            }
            if (hum != null) hum.volume = 0.07f * avg;
        }

        public bool Whole(int i) => i >= 0 && i < m.Length && m[i] >= 0.999f;
        public bool AllWhole { get { for (int i = 0; i < m.Length; i++) if (m[i] < 0.999f) return false; return m.Length > 0; } }
        public bool AllGone { get { for (int i = 0; i < m.Length; i++) if (m[i] > 0.001f) return false; return true; } }
    }
}

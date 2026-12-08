using System.Collections.Generic;
using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// Every Citadel sound is synthesized at startup, like VanthAudio's wind and drone (no samples, no licences):
    /// stone grinding on stone, chain and ratchet, heavy thuds, air through a seam, far booms in the structure.
    /// </summary>
    public static class CitadelSfx
    {
        const int Rate = 44100;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        static System.Random rng = new System.Random(77);

        static float N() => (float)(rng.NextDouble() * 2.0 - 1.0);

        static AudioClip Make(string name, float seconds, System.Func<float, float, float> f, bool loop = false)
        {
            if (cache.TryGetValue(name, out var c) && c != null) return c;
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            float peak = 0.0001f;
            for (int i = 0; i < n; i++) { data[i] = f(i / (float)Rate, seconds); peak = Mathf.Max(peak, Mathf.Abs(data[i])); }
            float g = 0.9f / peak;
            for (int i = 0; i < n; i++) data[i] *= g;
            if (loop) // crossfade the ends so the loop is seamless
            {
                int x = Mathf.Min(n / 4, Rate / 2);
                for (int i = 0; i < x; i++) { float k = i / (float)x; data[i] = data[i] * k + data[n - x + i] * (1f - k); }
                System.Array.Resize(ref data, n - x);
                n -= x;
            }
            c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(data, 0);
            cache[name] = c;
            return c;
        }

        // A one-pole low-pass state for noise-based sounds (re-seeded per clip).
        static float lp, lp2;
        static float Low(float x, float k) { lp += (x - lp) * k; return lp; }
        static float Low2(float x, float k) { lp2 += (x - lp2) * k; return lp2; }

        /// <summary>Stone grinding on stone: low filtered noise with a rough, irregular judder.</summary>
        public static AudioClip Grind(float seconds)
        {
            lp = lp2 = 0f;
            return Make($"Grind{seconds:0.0}", seconds, (t, T) =>
            {
                float env = Mathf.Clamp01(t / 0.4f) * Mathf.Clamp01((T - t) / 0.8f);
                float judder = 0.6f + 0.4f * Mathf.PerlinNoise(t * 9f, 1.3f);
                float body = Low(N(), 0.035f) * 3.2f + Low2(N(), 0.008f) * 6f;
                float rumble = Mathf.Sin(t * 2f * Mathf.PI * (31f + 3f * Mathf.Sin(t * 1.7f))) * 0.35f;
                return (body * judder + rumble) * env;
            });
        }

        /// <summary>A heavy stone arriving: a deep thump and a short tail.</summary>
        public static AudioClip Thud() => Make("Thud", 2.4f, (t, T) =>
        {
            float e = Mathf.Exp(-t * 3.2f);
            float f = 42f * (1f + 0.6f * Mathf.Exp(-t * 14f));
            return (Mathf.Sin(t * 2f * Mathf.PI * f) * 0.9f + N() * 0.12f * Mathf.Exp(-t * 18f)) * e;
        });

        /// <summary>Metal: a lever thrown, a chain catching. Inharmonic partials, quick decay.</summary>
        public static AudioClip Clank() => Make("Clank", 1.6f, (t, T) =>
        {
            float e = Mathf.Exp(-t * 5f);
            float s = Mathf.Sin(t * 2f * Mathf.PI * 212f) * 0.5f + Mathf.Sin(t * 2f * Mathf.PI * 537f) * 0.35f
                    + Mathf.Sin(t * 2f * Mathf.PI * 1190f) * 0.2f * Mathf.Exp(-t * 9f);
            return (s + N() * 0.25f * Mathf.Exp(-t * 40f)) * e;
        });

        /// <summary>One tooth of a ratchet: a dry tick.</summary>
        public static AudioClip Ratchet() => Make("Ratchet", 0.25f, (t, T) =>
            (Mathf.Sin(t * 2f * Mathf.PI * 820f) * 0.5f + N() * 0.6f) * Mathf.Exp(-t * 60f));

        /// <summary>Air moving through a hidden seam: a faint, breathing hiss (loop).</summary>
        public static AudioClip Air()
        {
            lp = lp2 = 0f;
            return Make("Air", 6f, (t, T) =>
            {
                float breathe = 0.55f + 0.45f * Mathf.Sin(t * 2f * Mathf.PI / 6f);
                return (Low(N(), 0.25f) - Low2(N(), 0.02f)) * breathe;
            }, loop: true);
        }

        /// <summary>Very far away, something enormous settles. Long, low, mostly felt.</summary>
        public static AudioClip Boom() => Make("Boom", 7f, (t, T) =>
        {
            float a = Mathf.Clamp01(t / 0.08f) * Mathf.Exp(-t * 0.7f);
            return (Mathf.Sin(t * 2f * Mathf.PI * 33f) + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * 47.3f) + Low(N(), 0.01f) * 3f) * a;
        });

        /// <summary>The inside of the Citadel: a low, slowly beating drone (loop).</summary>
        public static AudioClip Drone() => Make("CitadelDrone", 24f, (t, T) =>
        {
            float w = 2f * Mathf.PI;
            float s = Mathf.Sin(t * w * 41f) * 0.5f + Mathf.Sin(t * w * 41.6f) * 0.45f   // slow beating
                    + Mathf.Sin(t * w * 82.3f) * 0.16f * (0.5f + 0.5f * Mathf.Sin(t * w / 12f))
                    + Mathf.Sin(t * w * 123.1f) * 0.05f;
            return s;
        }, loop: true);

        /// <summary>A pale, hollow tone: a shape set into stone.</summary>
        public static AudioClip Set() => Make("Set", 4f, (t, T) =>
        {
            float e = Mathf.Clamp01(t / 0.02f) * Mathf.Exp(-t * 1.1f);
            return (Mathf.Sin(t * 2f * Mathf.PI * 196f) + 0.6f * Mathf.Sin(t * 2f * Mathf.PI * 293.7f) + 0.3f * Mathf.Sin(t * 2f * Mathf.PI * 587f)) * e;
        });

        /// <summary>The white light burning: a soft, pure, slightly shimmering hum (loop).</summary>
        public static AudioClip Hum() => Make("RelayHum", 8f, (t, T) =>
        {
            float w = 2f * Mathf.PI;
            float shimmer = 0.8f + 0.2f * Mathf.Sin(t * w / 4f);
            return Mathf.Sin(t * w * 110f) * 0.5f + Mathf.Sin(t * w * 220.4f) * 0.22f * shimmer
                 + Mathf.Sin(t * w * 330f) * 0.08f + Mathf.Sin(t * w * 659.8f) * 0.03f * shimmer;
        }, loop: true);

        /// <summary>Light passing the wrong way through a lens: a dull, closed knock with a faint low ring.</summary>
        public static AudioClip Muted() => Make("RelayMuted", 1.6f, (t, T) =>
        {
            float e = Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-t * 4.5f);
            return (Mathf.Sin(t * 2f * Mathf.PI * 98f) * 0.8f + Mathf.Sin(t * 2f * Mathf.PI * 147.3f) * 0.25f + N() * 0.08f * Mathf.Exp(-t * 30f)) * e;
        });

        /// <summary>Play a clip in the world (3D, long reach: the Citadel is large and hard).</summary>
        public static AudioSource At(AudioClip clip, Vector3 pos, float volume = 1f, float minDistance = 8f, float maxDistance = 400f, float pitch = 1f)
        {
            if (clip == null) return null;
            var go = new GameObject("Sfx_" + clip.name);
            go.transform.position = pos;
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.volume = volume; s.pitch = pitch;
            s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = minDistance; s.maxDistance = maxDistance; s.dopplerLevel = 0f;
            s.Play();
            Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.2f);
            return s;
        }
    }
}

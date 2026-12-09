using System.Collections.Generic;
using UnityEngine;

namespace Vanth.Threshold
{
    /// <summary>
    /// The Threshold's sounds, synthesized at startup like the Citadel's (no samples, no licences): footsteps on
    /// polished stone and on iron, landings, the stalker's long bare steps, stone falling, the last door slamming,
    /// a fluorescent tube's hum.
    /// </summary>
    public static class ThresholdSfx
    {
        const int Rate = 44100;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        static System.Random rng = new System.Random(380);
        static float N() => (float)(rng.NextDouble() * 2.0 - 1.0);
        static float lp, lp2, hp;
        static float Low(float x, float k) { lp += (x - lp) * k; return lp; }
        static float Low2(float x, float k) { lp2 += (x - lp2) * k; return lp2; }
        static float High(float x, float k) { hp += (x - hp) * k; return x - hp; }
        static float Sin(float t, float f) => Mathf.Sin(t * 2f * Mathf.PI * f);

        static AudioClip Make(string name, float seconds, System.Func<float, float, float> f, bool loop = false, float gain = 0.9f)
        {
            if (cache.TryGetValue(name, out var c) && c != null) return c;
            lp = lp2 = hp = 0f;
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            float peak = 0.0001f;
            for (int i = 0; i < n; i++) { data[i] = f(i / (float)Rate, seconds); peak = Mathf.Max(peak, Mathf.Abs(data[i])); }
            float g = gain / peak;
            for (int i = 0; i < n; i++) data[i] *= g;
            if (loop)
            {
                int x = Mathf.Min(n / 4, Rate / 2);
                for (int i = 0; i < x; i++) { float k = i / (float)x; data[i] = data[i] * k + data[n - x + i] * (1f - k); }
                System.Array.Resize(ref data, n - x); n -= x;
            }
            c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(data, 0);
            cache[name] = c;
            return c;
        }

        /// <summary>A shoe on polished stone: a soft heel tap and a short scuff (variant 0..3).</summary>
        public static AudioClip Step(int v) => Make("ThrStep" + v, 0.26f, (t, T) =>
        {
            float heel = Mathf.Exp(-t * 90f) * (Low(N(), 0.25f + 0.05f * v) * 2f + Sin(t, 120f + 18f * v) * 0.4f);
            float scuff = Mathf.Exp(-Mathf.Abs(t - 0.05f) * 60f) * High(N(), 0.3f) * 0.25f;
            return heel + scuff;
        });

        /// <summary>A step on iron plate: a tap that rings.</summary>
        public static AudioClip MetalStep(int v) => Make("ThrMetalStep" + v, 0.7f, (t, T) =>
        {
            float e = Mathf.Exp(-t * 7f);
            float ring = Sin(t, 410f + 37f * v) * 0.5f + Sin(t, 1170f + 61f * v) * 0.25f + Sin(t, 2290f) * 0.12f;
            return Mathf.Exp(-t * 70f) * Low(N(), 0.3f) * 1.6f + ring * e * 0.55f;
        });

        /// <summary>Landing: a body arriving on stone (heavier with the fall, set by volume).</summary>
        public static AudioClip Land() => Make("ThrLand", 0.7f, (t, T) =>
        {
            float e = Mathf.Exp(-t * 16f);
            return (Low(N(), 0.08f) * 3f + Sin(t, 62f) * 0.8f) * e + Mathf.Exp(-t * 60f) * High(N(), 0.2f) * 0.3f;
        });

        /// <summary>The stalker's step: long, bare and slow, a soft weight and a dry click of something like a joint.</summary>
        public static AudioClip CreatureStep(int v) => Make("ThrCreatureStep" + v, 0.9f, (t, T) =>
        {
            float press = Mathf.Exp(-t * 11f) * Low(N(), 0.03f + 0.01f * v) * 5f;
            float body = Mathf.Exp(-t * 9f) * Sin(t, 48f + 6f * v) * 0.7f;
            float ct = t - (0.11f + 0.03f * v);
            float click = ct > 0f ? Mathf.Exp(-ct * 260f) * High(N(), 0.5f) * 0.7f : 0f;
            float drag = Mathf.Clamp01((t - 0.25f) * 4f) * Mathf.Exp(-(t - 0.25f) * 5f) * Low2(N(), 0.12f) * 0.6f;
            return press + body + click + drag;
        });

        /// <summary>A long creak, as if something very long were bending (the stalker stopping to listen).</summary>
        public static AudioClip Creak() => Make("ThrCreak", 1.8f, (t, T) =>
        {
            float env = Mathf.Sin(Mathf.Clamp01(t / T) * Mathf.PI);
            float f = 140f + 40f * Mathf.Sin(t * 2.3f) + 25f * Mathf.PerlinNoise(t * 7f, 0.3f);
            float rasp = (Mathf.Repeat(t * f, 1f) - 0.5f) * (0.6f + 0.4f * Mathf.PerlinNoise(t * 31f, 2f));
            return Low(rasp, 0.12f) * env * 2f;
        });

        /// <summary>A tall slab of stone falling flat: a crack, the crash and debris.</summary>
        public static AudioClip Crash() => Make("ThrCrash", 4f, (t, T) =>
        {
            float crack = Mathf.Exp(-t * 40f) * High(N(), 0.4f);
            float hit = t > 0.05f ? Mathf.Exp(-(t - 0.05f) * 3.2f) * (Low(N(), 0.05f) * 4f + Sin(t, 41f) * 1.2f) : 0f;
            float debris = Mathf.Clamp01((t - 0.2f) * 3f) * Mathf.Exp(-(t - 0.2f) * 1.4f) * Low2(N(), 0.3f) * (Mathf.PerlinNoise(t * 30f, 5f) > 0.6f ? 1f : 0.2f);
            return crack * 0.6f + hit + debris * 0.8f;
        });

        /// <summary>A heavy steel door slammed shut: the impact, the frame ringing, the latch, the long tail.</summary>
        public static AudioClip Slam() => Make("ThrSlam", 5f, (t, T) =>
        {
            float impact = Mathf.Exp(-t * 9f) * (Low(N(), 0.09f) * 5f + Sin(t, 55f) * 1.6f + Sin(t, 83f) * 0.8f);
            float ring = Mathf.Exp(-t * 1.6f) * (Sin(t, 212f) * 0.35f + Sin(t, 347f) * 0.22f + Sin(t, 611f) * 0.12f);
            float lt = t - 0.09f;
            float latch = lt > 0f ? Mathf.Exp(-lt * 120f) * (High(N(), 0.45f) * 0.8f + Sin(lt, 2400f) * 0.3f) : 0f;
            float tail = Mathf.Exp(-t * 0.9f) * Low2(N(), 0.01f) * 2.2f;
            return impact + ring + latch + tail;
        });

        /// <summary>A locked handle tried: the lever moves a little and stops against the latch.</summary>
        public static AudioClip Rattle() => Make("ThrRattle", 0.6f, (t, T) =>
        {
            float a = Mathf.Exp(-t * 50f) * High(N(), 0.5f), bt = t - 0.22f;
            float b = bt > 0f ? Mathf.Exp(-bt * 45f) * High(N(), 0.5f) * 0.8f + Mathf.Exp(-bt * 20f) * Sin(bt, 900f) * 0.2f : 0f;
            return a + b;
        });

        /// <summary>A fluorescent tube's hum: the mains tone, its harmonics and a faint ballast buzz (looping).</summary>
        public static AudioClip Hum() => Make("ThrFluorescentHum", 6f, (t, T) =>
            Sin(t, 100f) * 0.5f + Sin(t, 200f) * 0.22f + Sin(t, 300f) * 0.1f + Sin(t, 120f) * 0.05f + High(N(), 0.6f) * 0.03f, true, 0.6f);

        /// <summary>The maze's air: a very low moving drone with far, slow pressure swells (looping).</summary>
        public static AudioClip Air() => Make("ThrAir", 20f, (t, T) =>
        {
            float swell = 0.6f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI / 20f * 2f);
            return (Low(N(), 0.004f) * 9f + Sin(t, 36f) * 0.15f * Mathf.PerlinNoise(t * 0.3f, 1f)) * swell;
        }, true, 0.7f);

        /// <summary>Play a clip in the world (3D). Logarithmic falloff: footsteps stay audible a long way off.</summary>
        public static AudioSource At(AudioClip clip, Vector3 pos, float volume, float minDistance, float maxDistance, float pitch = 1f, bool log = true)
        {
            if (clip == null) return null;
            var go = new GameObject("Sfx_" + clip.name);
            go.transform.position = pos;
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.volume = volume; s.pitch = pitch;
            s.spatialBlend = 1f; s.rolloffMode = log ? AudioRolloffMode.Logarithmic : AudioRolloffMode.Linear;
            s.minDistance = minDistance; s.maxDistance = maxDistance; s.dopplerLevel = 0f;
            s.Play();
            Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.2f);
            return s;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Vanth.Threshold
{
    /// <summary>
    /// The Threshold's sounds, synthesized at startup like the Citadel's (no samples, no licences): footsteps on
    /// polished stone and on iron, landings, the stalker's long bare steps, stone falling, the last door slamming,
    /// a fluorescent tube's hum, and the stalker's breathing, growls, throat clicks and scream.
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
            for (int i = 0; i < n; i++)
            {
                float x = f(i / (float)Rate, seconds);
                if (float.IsNaN(x) || float.IsInfinity(x)) x = 0f;   // one bad sample silences the whole mix
                data[i] = x; peak = Mathf.Max(peak, Mathf.Abs(x));
            }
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


        // ------------------------------------------------------------------ the stalker's voice
        // Built like a throat: a buzzing source (a ragged pulse train whose pitch wanders and stutters, the "fry" of
        // a voice that is not used for words), shaped by two resonances (formants) and mixed with breath noise.
        static float f1a, f1b, f2a, f2b;
        static float Formant(ref float a, ref float b, float x, float freq, float q)
        {
            // a two-pole resonator (state-variable filter, band-pass output)
            float f = 2f * Mathf.Sin(Mathf.PI * Mathf.Min(freq, 6000f) / Rate);
            a += f * b; float hi = x - a - q * b; b += f * hi;
            return b;
        }
        static float Throat(float t, float pitch, float fry, float open, float v)
        {
            // the pulse train: phase advanced by the wandering pitch, each pulse a sharp click that rings out
            float ph = Mathf.Repeat(t * pitch + Mathf.PerlinNoise(t * 9f, v) * fry, 1f);
            float pulse = Mathf.Exp(-ph * (14f - 8f * open)) - 0.12f;
            float src = pulse * (0.75f + 0.5f * Mathf.PerlinNoise(t * 40f, 3f + v)) + N() * 0.18f * (1.2f - open);
            float a = Formant(ref f1a, ref f1b, src, 420f + 260f * open + 60f * v, 0.35f);
            float b = Formant(ref f2a, ref f2b, src, 1150f + 500f * open - 90f * v, 0.5f);
            return a * 1.2f + b * 0.55f;
        }

        /// <summary>A low growl from deep in a long throat: it swells, rattles and dies away (variant 0..3).</summary>
        public static AudioClip Growl(int v) => Make("ThrGrowl" + v, 1.6f + 0.35f * v, (t, T) =>
        {
            if (t == 0f) f1a = f1b = f2a = f2b = 0f;
            float env = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(t / T) * Mathf.PI)), 0.6f) * (0.7f + 0.3f * Mathf.PerlinNoise(t * 3f, v));
            float pitch = 46f + 10f * v + 14f * Mathf.Sin(t * (1.7f + 0.4f * v)) + 9f * Mathf.PerlinNoise(t * 6f, 7f + v);
            float rattle = 0.65f + 0.35f * Mathf.Sin(t * 2f * Mathf.PI * (21f + 4f * v));  // the rolling flutter of a growl
            float voice = Throat(t, pitch, 2.4f, 0.25f + 0.2f * Mathf.PerlinNoise(t * 2f, 11f + v), v);
            float breath = Low(N(), 0.08f) * 0.6f;
            return (voice * rattle + breath) * env;
        }, false, 0.95f);

        /// <summary>The sound it makes when it sees you: a click in the throat, then a long rising rasping wail
        /// that breaks into a shriek and drags back down.</summary>
        public static AudioClip Roar() => Make("ThrRoar", 2.6f, (t, T) =>
        {
            if (t == 0f) f1a = f1b = f2a = f2b = 0f;
            float click = Mathf.Exp(-t * 180f) * High(N(), 0.5f) * 1.4f;
            float vt = t - 0.12f;
            if (vt < 0f) return click;
            float up = Mathf.Clamp01(vt / 0.55f), down = Mathf.Clamp01((vt - 1.3f) / 1.1f);
            float pitch = Mathf.Lerp(70f, 330f, up * up) * Mathf.Lerp(1f, 0.45f, down) * (1f + 0.04f * Mathf.Sin(vt * 2f * Mathf.PI * 7f));
            float env = Mathf.Clamp01(vt * 6f) * (1f - down * down) * (0.85f + 0.15f * Mathf.PerlinNoise(vt * 12f, 4f));
            float voice = Throat(vt, pitch, 4f * (1f - up * 0.6f), 0.35f + 0.55f * up * (1f - down), 1f);
            float shriek = Sin(vt, pitch * 3.02f) * 0.25f * up * (1f - down) * Mathf.PerlinNoise(vt * 30f, 9f);
            float rasp = High(N(), 0.3f) * 0.45f * (0.4f + up);
            return click + (voice + shriek + rasp) * env;
        }, false, 0.98f);

        /// <summary>Dry clicks in the throat, quick and uneven (it does this while it listens).</summary>
        public static AudioClip Clicks(int v) => Make("ThrClicks" + v, 1.1f, (t, T) =>
        {
            float s = 0f;
            for (int k = 0; k < 7; k++)
            {
                float at = 0.04f + k * (0.09f + 0.035f * Mathf.PerlinNoise(k * 0.7f, v)) + (k > 3 ? 0.18f : 0f);
                float d = t - at;
                if (d >= 0f && d < 0.05f) s += Mathf.Exp(-d * 320f) * (N() * 0.8f + Sin(d, 1700f + 300f * ((k + v) % 3)) * 0.7f) * (k % 3 == 0 ? 1f : 0.6f);
            }
            return Low(s, 0.6f);
        }, false, 0.85f);

        /// <summary>Its breathing: a slow wet rasp in, a longer one out, a catch in the throat now and then (looping).</summary>
        public static AudioClip Breath() => Make("ThrBreath", 9.6f, (t, T) =>
        {
            float cyc = Mathf.Repeat(t / 3.2f, 1f);
            float inhale = cyc < 0.38f ? Mathf.Sin(cyc / 0.38f * Mathf.PI) : 0f;
            float exhale = cyc > 0.45f ? Mathf.Sin((cyc - 0.45f) / 0.55f * Mathf.PI) : 0f;
            float wet = 0.6f + 0.6f * Mathf.Max(0f, Mathf.PerlinNoise(t * 26f, 2f) - 0.45f) * 2f;
            float noiseIn = High(Low(N(), 0.22f), 0.04f) * inhale * 0.8f;
            float noiseOut = Low2(N(), 0.07f) * exhale * 1.6f * wet;
            float fry = exhale * Mathf.Exp(-Mathf.Repeat(t * 34f, 1f) * 9f) * 0.12f * Mathf.PerlinNoise(t * 0.8f, 6f);
            return noiseIn + noiseOut + fry;
        }, true, 0.8f);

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

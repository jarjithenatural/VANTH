using System.Collections.Generic;
using UnityEngine;

namespace Vanth.District
{
    /// <summary>
    /// The small sounds of the district that no recording in the project covers, made in code (own work, no licence needed): a chain on a
    /// gate, light things that are bumped, cloth on a metal chute, a dry swing. Each is made once, the first time it is heard.
    /// </summary>
    public static class DistrictSfx
    {
        const int Rate = 44100; static readonly Dictionary<string, AudioClip> made = new Dictionary<string, AudioClip>(); static System.Random dice = new System.Random(14);
        static float N() => (float)(dice.NextDouble() * 2 - 1); static float R(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { made.Clear(); dice = new System.Random(14); }

        static AudioClip Clip(string name, float seconds, System.Action<float[]> fill, float peak = 0.8f, bool loop = false)
        {
            if (made.TryGetValue(name, out var c) && c) return c; int n = (int)(Rate * seconds), extra = loop ? Rate / 2 : 0; var d = new float[n + extra]; fill(d);
            if (loop) for (int i = 0; i < extra; i++) { float k = i / (float)extra; d[i] = d[i] * Mathf.Sqrt(k) + d[n + i] * Mathf.Sqrt(1 - k); }      // the end runs into the beginning
            float top = 1e-5f; for (int i = 0; i < n; i++) top = Mathf.Max(top, Mathf.Abs(d[i])); var o = new float[n]; for (int i = 0; i < n; i++) o[i] = d[i] * peak / top; if (!loop) for (int i = 0; i < 400 && i < n; i++) o[n - 1 - i] *= i / 400f;
            c = AudioClip.Create("Dis_" + name, n, 1, Rate, false); c.SetData(o, 0); made[name] = c; return c;
        }
        /// partials that ring on and die, the high ones first
        static void Ring(float[] d, float at, float f, float power, float decay, float[] partials) { int s = (int)(at * Rate); for (int p = 0; p < partials.Length; p++) { float w = f * partials[p] * 2 * Mathf.PI / Rate, a = power / (1 + p * 0.6f), k = Mathf.Exp(-(1 + p * 0.55f) / (decay * Rate)), ph = R(0, 6); for (int i = s; i < d.Length; i++) { d[i] += a * Mathf.Sin(ph + (i - s) * w); a *= k; if (a < 1e-4f) break; } } }
        /// noise through a two-pole filter: low, or band when q is high
        static void Hiss(float[] d, float at, float len, float f, float q, float power, System.Func<float, float> shape, bool band = true) { float lo = 0, ba = 0; int s = (int)(at * Rate), n = Mathf.Min(d.Length - s, (int)(len * Rate)); float g = 2 * Mathf.Sin(Mathf.PI * Mathf.Min(f, Rate / 6f) / Rate); for (int i = 0; i < n; i++) { float hi = N() - lo - q * ba; ba += g * hi; lo += g * ba; d[s + i] += (band ? ba : lo) * power * shape(i / (float)n); } }
        static readonly float[] Link = { 1f, 1.51f, 2.32f, 3.17f, 4.4f }, Bar = { 1f, 2.76f, 5.4f, 8.93f };

        public static AudioClip Chain(int v) => Clip("Chain" + v, 1.25f, d =>
        {
            float t = 0.01f; for (int i = 0; i < 17; i++) { float f = R(2300, 5200), p = Mathf.Exp(-t * 2.4f) * R(0.25f, 1f); Ring(d, t, f, p * 0.5f, 0.012f + 0.018f * R(0, 1), Link); Hiss(d, t, 0.012f, f, 0.5f, p * 0.5f, x => 1 - x); t += R(0.012f, 0.10f) * (1 + t); if (t > 1.0f) break; }
            Ring(d, 0.02f, 146f, 0.55f, 0.16f, Bar); Ring(d, 0.13f, 171f, 0.35f, 0.12f, Bar); Hiss(d, 0.0f, 0.07f, 420f, 0.8f, 1.2f, x => (1 - x) * (1 - x));      // the leaf knocks against its lock
        }, 0.75f);
        /// kind: 0 a full bag, 1 wood, 2 thin plastic, 3 a suitcase, 4 rubber, 5 iron
        public static AudioClip Bump(int kind, int v) => Clip("Bump" + kind + v, kind == 5 ? 0.7f : 0.38f, d =>
        {
            System.Func<float, float> fall = x => Mathf.Pow(1 - x, 3), slow = x => Mathf.Pow(1 - x, 1.6f) * Mathf.Min(1, x * 12);
            if (kind == 0) { Hiss(d, 0, 0.12f, 170f, 0.9f, 2.2f, fall, false); for (int i = 0; i < 26; i++) { float t = R(0, 0.26f); Hiss(d, t, R(0.004f, 0.016f), R(2400, 6400), 0.6f, R(0.1f, 0.45f) * (1 - t * 3), x => 1 - x); } }
            else if (kind == 1) { Hiss(d, 0, 0.05f, 900f, 0.7f, 1f, fall); foreach (float f in new[] { 214f, 371f, 588f, 902f }) Ring(d, R(0, 0.006f), f * R(0.94f, 1.06f), 0.5f, 0.022f, new[] { 1f }); Hiss(d, 0.03f, 0.16f, 1500f, 0.8f, 0.18f, slow); }
            else if (kind == 2) { Hiss(d, 0, 0.03f, 1900f, 0.5f, 1f, fall); foreach (float f in new[] { 332f, 640f, 1120f, 1730f }) Ring(d, R(0, 0.004f), f * R(0.93f, 1.07f), 0.4f, 0.016f, new[] { 1f }); }
            else if (kind == 3) { Hiss(d, 0, 0.10f, 260f, 0.8f, 1.8f, fall, false); Hiss(d, 0.01f, 0.10f, 1100f, 0.9f, 0.4f, fall); Ring(d, 0.015f, 3100f, 0.10f, 0.02f, Link); }
            else if (kind == 4) { Hiss(d, 0, 0.14f, 130f, 0.6f, 2.4f, fall, false); Ring(d, 0, 92f, 0.8f, 0.05f, new[] { 1f, 1.9f }); }
            else { Hiss(d, 0, 0.02f, 2600f, 0.6f, 0.7f, fall); Ring(d, 0, 412f * R(0.95f, 1.05f), 0.6f, 0.11f, Bar); Ring(d, 0.03f, 618f, 0.25f, 0.08f, Bar); }
        }, 0.7f);
        /// trousers on sheet metal; its pitch follows the speed
        public static AudioClip Chute() => Clip("Chute", 1.6f, d => { Hiss(d, 0, 2.1f, 1500f, 1.1f, 0.9f, x => 0.8f + 0.2f * Mathf.Sin(x * 40)); Hiss(d, 0, 2.1f, 310f, 0.5f, 0.8f, x => 0.7f + 0.3f * Mathf.Sin(x * 23 + 1)); Hiss(d, 0, 2.1f, 5200f, 0.9f, 0.18f, x => 1); }, 0.5f, true);
        public static AudioClip Creak(int v) => Clip("Creak" + v, 0.62f, d =>
        {
            float ph = 0, f0 = R(560, 760); for (int i = 0; i < d.Length; i++) { float x = i / (float)d.Length, f = f0 * (1 + 0.32f * Mathf.Sin(x * 3.1f) + 0.02f * Mathf.Sin(x * 160)); ph += f / Rate; float saw = ph % 1f * 2 - 1, grain = 0.55f + 0.45f * Mathf.Sin(x * 210 + 3 * Mathf.Sin(x * 17)); d[i] = Mathf.Sin(ph * 6.283f + 1.9f * Mathf.Sin(ph * 12.566f)) * 0.7f * grain * Mathf.Sin(Mathf.PI * Mathf.Pow(x, 0.7f)) + saw * 0.08f * grain * Mathf.Sin(Mathf.PI * x); }
        }, 0.4f);
    }
}

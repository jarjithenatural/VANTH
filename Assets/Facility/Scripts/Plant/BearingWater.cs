using UnityEngine;
using Vanth.TheDouble;
using Vanth.Threshold;

namespace Vanth.Facility
{
    /// <summary>
    /// Cooling water for the bearings. The gate in the big valve is pressed against its seat as long as the line is under pressure: the wheel gives a finger's width and no more.
    /// A drain on a spring takes the pressure away, but only while somebody holds it. Two places, four metres apart.
    /// </summary>
    public class BearingWater : HandWork
    {
        public HoldLever drain; public Transform wheel, needle; public ParticleSystem jet; public AudioSource drainSound, lineSound; public AudioClip strain, seat; public AudioClip[] turn = new AudioClip[0]; [Tooltip("Seconds of turning.")] public float seconds = 7f; [Tooltip("Bar.")] public float full = 6.4f, runs = 2.6f, gives = 1.3f;
        public float Pressure { get; private set; } = 6.4f; public float Open { get; private set; }
        float angle, give, groan, step, needleNow, flow; protected override bool Usable => Open < 1f;
        protected override void Begin() { if (Pressure > gives) { DoubleHud.Say("pla.pressure"); if (strain && groan <= 0f) { groan = 1.6f; ThresholdSfx.At(strain, FocusPoint, 0.5f, 1.6f, 34f, Random.Range(0.95f, 1.05f)); } } }
        protected override void Work(float dt, bool on)
        {
            groan -= dt; bool held = drain && drain.Down; float stands = Open >= 1f ? runs : Mathf.Lerp(full, runs, Open); Pressure = Mathf.MoveTowards(Pressure, held ? 0.35f : stands, dt * (held ? 2.6f : 4.6f)); flow = Mathf.MoveTowards(flow, held ? 1f : 0f, dt * (held ? 3f : 4f));
            if (jet) { var e = jet.emission; e.rateOverTimeMultiplier = 220f * flow; } if (drainSound) { drainSound.volume = 0.62f * flow * Mathf.Lerp(0.75f, 1f, Pressure / full); drainSound.pitch = Mathf.Lerp(0.88f, 1.06f, Pressure / full); if (flow > 0f && !drainSound.isPlaying) drainSound.Play(); else if (flow <= 0f && drainSound.isPlaying) drainSound.Stop(); }
            if (lineSound) { float v = Open * 0.30f; lineSound.volume = v; if (v > 0f && !lineSound.isPlaying) lineSound.Play(); }
            bool free = Pressure <= gives; give = Mathf.MoveTowards(give, on && !free ? 1f : 0f, dt * 6f);
            if (on && free) { Open = Mathf.Min(1f, Open + dt / seconds); angle += dt * 150f; step += dt; if (step > 0.62f && turn.Length > 0) { step = 0f; ThresholdSfx.At(turn[Random.Range(0, turn.Length)], FocusPoint, Random.Range(0.26f, 0.36f), 1.6f, 28f, Random.Range(0.94f, 1.05f)); } if (Open >= 1f && seat) ThresholdSfx.At(seat, FocusPoint, 0.55f, 2f, 36f); }
            wheel.localRotation = Quaternion.Euler(0f, 0f, angle + give * (3.2f + 0.5f * Mathf.Sin(Time.time * 31f))); needleNow = Mathf.Lerp(needleNow, Pressure / 10f + (flow > 0.1f ? Mathf.Sin(Time.time * 23f) * 0.004f : 0f), 1f - Mathf.Exp(-9f * dt)); if (needle) needle.localRotation = Dial.Turn(needleNow);
        }
    }
    public static class Dial { /// <summary>0 to 1 on a face from -130 to +130 degrees, seen from the front.</summary>
        public static Quaternion Turn(float v) => Quaternion.Euler(0f, 0f, 130f - 260f * Mathf.Clamp(v, -0.02f, 1.03f)); }
}

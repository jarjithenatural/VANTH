using UnityEngine;
using Vanth.Threshold;

namespace Vanth.TheDouble
{
    /// <summary>What is heard of the Double: joint motors, fingers on steel, one tick a second while it is shown something, fingertips and skids on concrete. Nothing else, and never on its own.</summary>
    public class DoubleVoice : MonoBehaviour
    {
        public AudioClip motor, tick, land, latch, cloth, refuse; public AudioClip[] steel = new AudioClip[0], taps = new AudioClip[0], drags = new AudioClip[0], air = new AudioClip[0]; [Header("Overdrive")] public AudioClip whine, engage, seize; public AudioClip[] tinks = new AudioClip[0]; [Range(0, 2)] public float volume = 1f;
        /// <summary>For tests: how often each has been heard.</summary>
        public int Ticks { get; private set; } public int Taps { get; private set; } public int Drags { get; private set; } public int Grips { get; private set; }
        AudioSource hum, high; float nextTink; float loud, quick; int lastTap = -1, lastDrag = -1, lastSteel = -1;
        void Awake() { hum = new GameObject("Motor").AddComponent<AudioSource>(); hum.transform.SetParent(transform, false); hum.clip = motor; hum.loop = true; hum.playOnAwake = false; hum.volume = 0f; hum.spatialBlend = 1f; hum.minDistance = 0.8f; hum.maxDistance = 22f; hum.dopplerLevel = 0f; hum.spread = 20f; if (!whine) return; high = new GameObject("Whine").AddComponent<AudioSource>(); high.transform.SetParent(transform, false); high.clip = whine; high.loop = true; high.playOnAwake = false; high.volume = 0f; high.spatialBlend = 1f; high.minDistance = 1.5f; high.maxDistance = 38f; high.dopplerLevel = 0f; high.spread = 25f; }
        /// <summary>The motors far above their speed. The pitch climbs with the heat, and shakes before it seizes: whoever is in the next room can hear how much is left.</summary>
        public void Whine(Vector3 at, float drive, float heat, bool warning) { if (!high) return; float v = 0.42f * Mathf.Pow(drive, 0.7f) * volume; if (v <= 0.002f) { if (high.isPlaying) high.Stop(); return; } high.transform.position = at; high.volume = v; high.pitch = (0.45f + 0.62f * drive) * (1f + 0.30f * heat) * (warning ? 1f + 0.035f * Mathf.Sin(Time.time * 41f) : 1f); if (!high.isPlaying) high.Play(); }
        public void Engage(Vector3 at) => One(engage, at, 0.55f, 1.4f, 28f, Random.Range(0.97f, 1.03f));
        public void Seize(Vector3 at) => One(seize, at, 0.85f, 2.2f, 48f, 1f);
        /// <summary>The hand falls to the floor.</summary>
        public void Drop(Vector3 at) { for (int i = 0; i < 3; i++) Tap(at, i, 0f); One(land, at, 0.30f, 1.2f, 20f, 1.35f); }
        /// <summary>Hot metal ticks while it cools, first often, then seldom.</summary>
        public void Cooling(Vector3 at, float heat) { if (heat < 0.06f || tinks.Length == 0) { nextTink = 0.5f; return; } nextTink -= Time.deltaTime; if (nextTink > 0f) return; nextTink = Random.Range(0.25f, 0.9f) / Mathf.Lerp(0.45f, 1.9f, heat); One(tinks[Random.Range(0, tinks.Length)], at, Random.Range(0.10f, 0.26f), 0.9f, 14f, Random.Range(0.85f, 1.2f)); }
        /// <summary>The motors are heard only while the arm really moves.</summary>
        public void Motor(Vector3 at, float speed) { loud = speed < 0.03f ? 0f : Mathf.Lerp(0.10f, 0.34f, Mathf.InverseLerp(0.05f, 1.8f, speed)); quick = Mathf.Lerp(0.72f, 1.28f, Mathf.InverseLerp(0f, 2.2f, speed)); if (loud > 0f) hum.transform.position = at; }
        void Update() { float dt = Time.deltaTime; if (dt <= 0f || !motor) return; hum.volume = Mathf.MoveTowards(hum.volume, loud * volume, dt * (loud > hum.volume ? 3.5f : 2.2f)); hum.pitch = Mathf.Lerp(hum.pitch, quick, 1f - Mathf.Exp(-9f * dt)); if (hum.volume > 0.003f && !hum.isPlaying) { hum.time = Random.Range(0f, motor.length * 0.9f); hum.Play(); } else if (hum.volume <= 0.003f && loud <= 0f && hum.isPlaying) hum.Stop(); }
        AudioClip Pick(AudioClip[] c, ref int last) { if (c.Length == 0) return null; int i = Random.Range(0, c.Length); if (i == last && c.Length > 1) i = (i + 1) % c.Length; last = i; return c[i]; }
        void One(AudioClip c, Vector3 at, float v, float near, float far, float pitch) { if (c) ThresholdSfx.At(c, at, Mathf.Clamp01(v * volume), near, far, pitch); }
        public void Swing(Vector3 at) => One(cloth, at + Vector3.up * 0.6f, 0.30f, 1f, 12f, Random.Range(0.95f, 1.05f));
        public void Land(Vector3 at) => One(land, at, 0.62f, 1.4f, 26f, Random.Range(0.96f, 1.03f));
        public void Grip(Vector3 at, bool something) { Grips++; if (something) One(Pick(steel, ref lastSteel), at, 0.46f, 1f, 20f, Random.Range(0.94f, 1.05f)); else if (air.Length > 0) One(air[Random.Range(0, air.Length)], at, 0.34f, 1f, 16f, Random.Range(0.95f, 1.05f)); }
        public void Let(Vector3 at) => One(Pick(steel, ref lastSteel), at, 0.17f, 0.8f, 14f, Random.Range(1.12f, 1.22f));
        public void Tap(Vector3 at, int finger, float quickness) { Taps++; One(Pick(taps, ref lastTap), at, Random.Range(0.34f, 0.50f) * (finger == 3 ? 0.8f : 1f), 1.3f, 30f, Random.Range(0.90f, 1.10f) * (finger == 3 ? 0.9f : 1f)); }
        public void Drag(Vector3 at, float speed) { Drags++; One(Pick(drags, ref lastDrag), at, Mathf.Lerp(0.20f, 0.40f, Mathf.InverseLerp(0.3f, 2f, speed)), 1.3f, 26f, Mathf.Lerp(0.90f, 1.14f, Mathf.InverseLerp(0.4f, 2.2f, speed)) * Random.Range(0.96f, 1.04f)); }
        public void Climb(Vector3 at) => One(cloth, at + Vector3.up * 0.4f, 0.42f, 1f, 14f, Random.Range(0.86f, 0.94f));
        public void Latch(Vector3 at) => One(latch, at, 0.50f, 1f, 14f, Random.Range(0.97f, 1.03f));
        public void Tick(Vector3 at) { Ticks++; One(tick, at, 0.42f, 1.2f, 22f, 1f); }
        public void Refuse(Vector3 at) => One(refuse, at, 0.30f, 1f, 12f, 1f);
    }
}

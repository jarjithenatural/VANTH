using System;
using UnityEngine;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// The motor-generator set of Room 380 and its desk. With supply it can be started; it takes its time to run up; then its voltage builds,
    /// and the lift feeder can be closed. The gauges say all of it.
    /// </summary>
    public class GeneratorSet : MonoBehaviour
    {
        [Tooltip("Shaft, coupling, fan, commutator: everything that turns.")] public Transform[] turning = new Transform[0];
        [Tooltip("What trembles with it.")] public Transform[] shakes = new Transform[0];
        public Transform needleSupply, needleSpeed, needleVolts, needleAmps;
        public SignalLamp supply, running, excited, liftOut;
        public LoopSound hum, whine;
        public ThrowLever start, feeder;
        public float runUp = 8.5f, turnsPerSecond = 16f;

        /// <summary>Feeder 3 is alive.</summary>
        [NonSerialized] public bool powered;
        public bool On { get; private set; }
        /// <summary>0..1 of full speed, and of full voltage.</summary>
        public float Speed { get; private set; } public float Volts { get; private set; }
        public bool Ready => On && Volts > 0.97f;
        /// <summary>How much the lift draws (0..1): the needle and the note of the set follow it.</summary>
        [NonSerialized] public float load;
        float drawn, time, angle, hertz; Vector3[] rest;

        void Awake() { rest = new Vector3[shakes.Length]; for (int i = 0; i < rest.Length; i++) rest[i] = shakes[i].localPosition; }
        public void StartUp() => On = true;
        public void SetInstant(bool on) { On = on; Speed = Volts = on ? 1f : 0f; hertz = powered ? 1f : 0f; }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; time += dt;
            float pull = On ? Mathf.Lerp(1.7f, 0.35f, Speed) : 0f; Speed = Mathf.Clamp01(Speed + (On ? pull / runUp : -0.12f) * dt); Volts = Mathf.MoveTowards(Volts, On && Speed > 0.94f ? 1f : 0f, dt / 1.8f);
            drawn = Mathf.MoveTowards(drawn, load, dt / 0.35f); hertz = Mathf.MoveTowards(hertz, powered ? 1f : 0f, dt / 0.8f);
            angle += 360f * turnsPerSecond * Speed * dt; angle %= 360f; foreach (var t in turning) if (t) t.localRotation = Quaternion.Euler(angle, 0f, 0f);
            float starting = On ? Mathf.Clamp01(1f - Speed) * Mathf.Clamp01(Speed * 6f) : 0f, amp = 0.00045f * Speed + 0.0016f * starting + 0.0004f * drawn;      // it shakes most while it passes through its slow speeds
            for (int i = 0; i < shakes.Length; i++) shakes[i].localPosition = rest[i] + new Vector3(0f, Mathf.PerlinNoise(time * 23f, i * 3f) - 0.5f, Mathf.PerlinNoise(i * 3f + 9f, time * 21f) - 0.5f) * (2f * amp);
            Dial(needleSupply, hertz * (0.5f + 0.004f * Mathf.Sin(time * 1.7f)) , -60f, 60f, hertz < 0.02f); Dial(needleSpeed, Speed * 0.955f - 0.012f * drawn, -120f, 120f); Dial(needleVolts, Volts * 0.88f - 0.015f * drawn + 0.002f * Mathf.Sin(time * 5f) * Volts, -120f, 120f); Dial(needleAmps, starting * 0.86f + 0.14f * Volts + 0.45f * drawn, -120f, 120f);
            if (supply) supply.Set(hertz > 0.5f); if (running) running.Set(On && Speed > 0.05f, Speed < 0.94f ? 1.1f : 0f); if (excited) excited.Set(Volts > 0.95f);
            if (hum) { hum.volume = Mathf.Pow(Speed, 0.8f) * (0.62f + 0.1f * drawn); hum.pitch = Mathf.Lerp(0.30f, 1f, Mathf.Pow(Speed, 0.85f)) * (1f - 0.025f * drawn); } if (whine) { whine.volume = 0.20f * Mathf.Pow(Speed, 2.2f) + 0.06f * Volts; whine.pitch = Mathf.Lerp(0.25f, 1f, Speed) * (1f - 0.02f * drawn); }
        }
        static void Dial(Transform n, float k, float a, float b, bool dead = false) { if (n) n.localRotation = Quaternion.Euler(0f, 0f, -(dead ? a - 4f : Mathf.LerpUnclamped(a, b, k))); }
    }
}

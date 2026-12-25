using UnityEngine;
using UnityEngine.Audio;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// One of the two cylindrical machines beside the bridge: what turns, what it sounds like, what its lamps and gauges say. The regulator
    /// sets how fast it wants to run. Far from its right speed it hunts: it runs up, sags, stumbles, knocks and shakes. The nearer, the calmer;
    /// in the green it holds its speed by itself.
    /// </summary>
    public class TwinMachine : MonoBehaviour
    {
        public enum State { Inactive, Starting, Irregular, Normal, Synchronized }

        [Header("What it moves")]
        public Transform wheel;
        [Tooltip("Turns like the wheel, on the stand.")] public Transform marker;
        public Transform needle;
        [Tooltip("What shakes with it, a little.")] public Transform[] shakes = new Transform[0];
        public SignalLamp red, amber, green;
        [Header("How it runs")]
        [Tooltip("Turns per second when it is right.")] public float nominal = 1.25f;
        [Tooltip("Where its regulator has to stand, and how much speed the whole way of the regulator is worth.")] public float goodAt = 0.6f, gain = 1.6f;
        [Tooltip("Half the width of the right place (share of the way).")] public float band = 0.045f;
        [Tooltip("Turns per second gained each second while it runs up.")] public float pickup = 0.27f;
        [Header("What it sounds like")]
        public LoopSound hum;
        public LoopSound rattle;
        public AudioClip[] beats = new AudioClip[0], knocks = new AudioClip[0];
        public AudioMixerGroup output;
        [Tooltip("Pitch of this machine: the two are not quite alike.")] public float voice = 1f;

        /// <summary>Is it switched on, and what does its regulator say (0..1)?</summary>
        [System.NonSerialized] public bool on; [System.NonSerialized] public float setting;
        /// <summary>Grows while the player gets nowhere: the right place becomes wider. Nobody is told.</summary>
        [System.NonSerialized] public float help;
        /// <summary>Set once both are coupled: the common speed. The clutch then drives this machine.</summary>
        [System.NonSerialized] public float common; [System.NonSerialized] public bool coupled;

        public float Speed { get; private set; }
        /// <summary>Turns since the start. The whole part counts turns, the rest is the angle.</summary>
        public double Phase { get; private set; }
        /// <summary>0 = runs like a clock, 1 = as bad as it gets.</summary>
        public float Rough { get; private set; }
        public bool InBand => on && Mathf.Abs(setting - goodAt) <= band + help;
        /// <summary>Up to speed and calm.</summary>
        public bool Steady => InBand && Rough < 0.06f && Mathf.Abs(Speed - nominal) < 0.07f;
        public State Now => coupled ? State.Synchronized : Speed < 0.02f && !on ? State.Inactive : on && basis < Target * 0.9f - 0.02f && climbing ? State.Starting : Steady ? State.Normal : on ? State.Irregular : State.Inactive;

        float basis, time, stumble, nextStumble, shakeSeed, needleAt; bool climbing; double nextBeat = 0.5; Vector3[] rest; AudioSource[] pool; int pick; double clock;
        float Target { get { if (!on) return 0f; float d = setting - goodAt, b = band + help; return nominal + (Mathf.Abs(d) <= b ? d * gain * 0.08f : gain * (d - Mathf.Sign(d) * b * 0.92f)); } }

        void Awake()
        {
            shakeSeed = Random.value * 50f; rest = new Vector3[shakes.Length]; for (int i = 0; i < shakes.Length; i++) rest[i] = shakes[i].localPosition;
            pool = new AudioSource[6];
            for (int i = 0; i < pool.Length; i++) { var g = new GameObject("Beat" + i); g.transform.SetParent(transform, false); var s = pool[i] = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 1f; s.dopplerLevel = 0f; s.rolloffMode = AudioRolloffMode.Logarithmic; s.minDistance = 2.2f; s.maxDistance = 60f; s.outputAudioMixerGroup = output; }
        }

        /// <summary>Starts in the middle of a run: speed and roughness as if it had been going for hours.</summary>
        public void Running(double phase) { basis = Speed = coupled ? common : Target; Phase = phase; nextBeat = System.Math.Ceiling(phase * 2.0) / 2.0 + 0.5; Rough = RoughGoal(); climbing = false; }
        float RoughGoal() { if (!on || coupled) return 0f; float d = Mathf.Abs(setting - goodAt) - band - help; return d <= 0f ? 0f : 0.12f + 0.88f * Mathf.SmoothStep(0f, 1f, d / 0.26f); }
        /// <summary>The clutch helps: turns it on by a part of a turn.</summary>
        public void Nudge(double turns) => Phase += turns;

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; time += dt;
            float goal = coupled ? common : Target; if (on && basis < 0.05f) climbing = true; if (climbing && basis >= goal * 0.98f) climbing = false;
            basis = Mathf.MoveTowards(basis, goal, (goal > basis ? pickup : on || coupled ? pickup : pickup * 0.75f) * dt);
            float up = goal > 0.01f ? Mathf.Clamp01(basis / goal) : 0f; Rough = Mathf.MoveTowards(Rough, RoughGoal() * Mathf.Lerp(0.35f, 1f, up), dt / 0.9f);

            // hunting: two slow swings that never quite repeat, and now and then a stumble
            if (Rough > 0.2f && time > nextStumble) { stumble = 1f; nextStumble = time + Mathf.Lerp(3.4f, 1.1f, Rough) * Random.Range(0.6f, 1.4f); Hit(knocks, AudioSettings.dspTime + 0.02, 0.35f + 0.5f * Rough, Random.Range(0.85f, 1.05f)); }
            stumble = Mathf.MoveTowards(stumble, 0f, dt / 0.34f); float swing = Mathf.Sin(time * 2.6f + shakeSeed) * 0.20f + Mathf.Sin(time * 4.3f + 1.3f) * 0.13f;
            Speed = Mathf.Max(0f, basis * (1f + Rough * (swing - 0.42f * stumble))); Phase += Speed * dt;

            Turn(wheel, dt); if (marker) marker.localRotation = Quaternion.Euler(0f, 0f, -360f * (float)(Phase % 1.0));
            needleAt = Mathf.Lerp(needleAt, Speed * 60f / 150f, 1f - Mathf.Exp(-dt * 7f)); if (needle) needle.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Lerp(-135f, 135f, needleAt + Rough * 0.012f * Mathf.Sin(time * 41f)));
            float amp = 0.0002f * Mathf.Clamp01(Speed) + 0.0013f * Rough * (0.55f + 0.45f * stumble);
            for (int i = 0; i < shakes.Length; i++) shakes[i].localPosition = rest[i] + new Vector3(Mathf.PerlinNoise(time * 17f, shakeSeed + i) - 0.5f, Mathf.PerlinNoise(shakeSeed + i, time * 19f) - 0.5f, 0f) * (2f * amp);

            bool steady = coupled || Steady;
            if (red) red.Set(!on && !coupled); if (amber) amber.Set(on && !steady, Rough > 0.2f ? 0.5f + 1.1f * Rough : 0f); if (green) green.Set(steady);
            Sound();
        }

        void Turn(Transform t, float dt) { if (t) t.localRotation = Quaternion.Euler(360f * (float)(Phase % 1.0), 0f, 0f); }

        void Sound()
        {
            float s = Mathf.Clamp01(Speed / nominal);
            if (hum) { hum.volume = Mathf.Pow(s, 1.3f) * Mathf.Lerp(0.55f, 0.42f, Rough); hum.pitch = voice * Mathf.Lerp(0.35f, 1f, Mathf.Pow(Speed / nominal, 0.8f)); }
            if (rattle) { rattle.volume = Rough * s * 0.55f; rattle.pitch = voice * Mathf.Lerp(0.7f, 1.05f, Speed / nominal); }
            // the sound clock moves in steps; this one runs along with it evenly
            clock += Time.unscaledDeltaTime; double real = AudioSettings.dspTime; if (System.Math.Abs(clock - real) > 0.06) clock = real; else clock += (real - clock) * 0.05;
            if (Speed < 0.12f) { nextBeat = System.Math.Ceiling(Phase * 2.0) / 2.0; if (nextBeat <= Phase) nextBeat += 0.5; return; }
            while (nextBeat <= Phase + Speed * 0.09)
            {
                bool full = System.Math.Abs(nextBeat - System.Math.Round(nextBeat)) < 0.01; double at = clock + System.Math.Max(0.0, (nextBeat - Phase) / Speed) + 0.03;
                float loud = Mathf.Lerp(0.25f, 1f, s) * (full ? 0.62f : 0.30f);
                if (Rough < 0.15f || Random.value > Rough * 0.30f) Hit(beats, at + Rough * Random.Range(-0.05f, 0.07f), loud * Random.Range(1f - 0.45f * Rough, 1f), voice * (full ? 1f : 1.12f) * Random.Range(1f - 0.07f * Rough, 1f + 0.05f * Rough), full);
                if (Rough > 0.3f && Random.value < Rough * 0.55f) Hit(knocks, at + Random.Range(0.06f, 0.2f), 0.45f * Rough, Random.Range(0.9f, 1.2f));
                nextBeat += 0.5;
            }
        }

        void Hit(AudioClip[] from, double when, float volume, float pitch, bool same = false)
        {
            if (from.Length == 0) return; var s = pool[pick = (pick + 1) % pool.Length]; s.Stop(); s.clip = from[same ? 0 : Random.Range(0, from.Length)]; s.volume = volume; s.pitch = pitch; s.PlayScheduled(when);
        }
    }
}

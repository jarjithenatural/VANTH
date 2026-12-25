using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using Vanth.Threshold;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// The freight lift in the east wall of Room 380. Two heavy leaves, one going up, one sinking into the sill, hung on the same chain, so
    /// they always meet. Without the feeder the call button only clicks. With it the lift works: call, open, step in, close, open.
    /// It does not leave this floor, because there is no other floor yet: whoever builds one listens to Dispatched, which is raised when the
    /// doors have closed on the player and the panel inside was used.
    /// </summary>
    public class ServiceLift : MonoBehaviour
    {
        public Transform upper, lower;
        [Tooltip("How far each leaf goes (metres).")] public float travel = 1.32f;
        public float seconds = 4.2f;
        public ThrowLever call, panel;
        [Tooltip("Green: it can be used. Amber: it is at work. Red: it has no power.")] public SignalLamp[] ready = new SignalLamp[0], moving = new SignalLamp[0], dead = new SignalLamp[0];
        public Transform needle;
        [Tooltip("Lamps of the car and over the doors.")] public Light[] lamps = new Light[0]; public Renderer[] lampFaces = new Renderer[0];
        [Tooltip("Nothing closes while the player is in here (world box, the doorway).")] public Bounds doorway;
        [Tooltip("Inside the car.")] public Bounds car;
        public Transform[] shakes = new Transform[0];
        public LoopSound motor;
        public AudioClip relay, openClip, closeClip, brake;
        [Tooltip("A press without power: the relay behind it does not pull in.")] public AudioClip noPower;
        public AudioMixerGroup output;
        [NonSerialized] public GeneratorSet feed;

        /// <summary>Raised when the lift is ready to go with the player inside. Nothing listens yet.</summary>
        public event Action Dispatched;
        public bool Powered { get; private set; }
        public bool Busy { get; private set; }
        /// <summary>0 = shut, 1 = open.</summary>
        public float Open { get; private set; }
        Vector3 up0, low0; Vector3[] rest; float lit, needleAt = 0.415f, trembling; MaterialPropertyBlock block; float[] power; Transform player;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            block = new MaterialPropertyBlock(); up0 = upper.localPosition; low0 = lower.localPosition; rest = new Vector3[shakes.Length]; for (int i = 0; i < rest.Length; i++) rest[i] = shakes[i].localPosition;
            power = new float[lamps.Length]; for (int i = 0; i < lamps.Length; i++) { power[i] = lamps[i].intensity; lamps[i].enabled = false; }
            if (call) call.Thrown += _ => Press(false);
            if (panel) panel.Thrown += _ => Press(true);
            Light(0f);
        }

        void Press(bool inside) { if (!Powered) { deny = 0.95f; Sound(noPower, 0.6f, 1f); } else if (!Busy) StartCoroutine(Move(Open < 0.5f, inside)); }
        float deny;

        public void PowerUp() { if (Powered) return; Powered = true; Sound(relay, 0.9f, 1f); }
        public void SetInstant(bool on) { Powered = on; lit = on ? 1f : 0f; Light(lit); }

        Vector3 Player() { if (!player && StationPlayer.Instance && StationPlayer.Instance.Player) player = StationPlayer.Instance.Player.transform; return player ? player.position + Vector3.up * 0.9f : Vector3.one * 9999f; }

        IEnumerator Move(bool open, bool inside)
        {
            Busy = true; Sound(relay, 0.8f, UnityEngine.Random.Range(0.96f, 1.04f)); if (feed) feed.load = 0.55f; yield return new WaitForSeconds(0.35f);
            Sound(open ? openClip : closeClip, 1f, 1f); trembling = 1f; bool turned = false;
            for (float t = 0f; t < 1f;)
            {
                if (!open && doorway.Contains(Player())) { open = true; turned = true; t = 1f - t; Sound(relay, 0.8f, 0.9f); Sound(openClip, 0.8f, 1.05f); }      // the safety edge: it opens again
                t += Time.deltaTime / seconds; float k = Mathf.Clamp01(t); k = k * k * (3f - 2f * k); Leaves(open ? k : 1f - k); yield return null;
            }
            Leaves(open ? 1f : 0f); trembling = 0.5f; if (feed) feed.load = 0f; yield return new WaitForSeconds(0.25f);
            if (!open && inside && !turned && car.Contains(Player()))
            {
                // ready to go: the brake lifts, the motor takes the rope, and holds. There is nowhere to go yet, so it lets go again and opens
                Sound(brake, 0.9f, 1f); if (feed) feed.load = 0.8f; trembling = 1.6f; if (Dispatched != null) { Dispatched(); Busy = false; yield break; }
                yield return new WaitForSeconds(2.6f); trembling = 0f; if (feed) feed.load = 0f; Sound(brake, 0.8f, 0.92f); yield return new WaitForSeconds(0.8f); StartCoroutine(Move(true, false)); yield break;
            }
            Busy = false; trembling = 0f;
        }

        void Leaves(float k) { Open = k; upper.localPosition = up0 + Vector3.up * (travel * k); lower.localPosition = low0 + Vector3.down * (travel * k); }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; float want = Powered ? 1f : 0f; if (!Mathf.Approximately(lit, want)) { lit = Mathf.MoveTowards(lit, want, dt / 0.5f); Light(lit * lit); }
            deny = Mathf.Max(0f, deny - dt); foreach (var l in ready) l.Set(Powered && !Busy); foreach (var l in moving) l.Set(Powered && Busy); foreach (var l in dead) l.Set(!Powered, deny > 0f ? 3.2f : 0f);
            if (motor) { float v = Mathf.Min(1f, trembling); motor.volume = Mathf.MoveTowards(motor.volume, Powered ? 0.55f * v : 0f, dt / 0.4f); motor.pitch = Mathf.MoveTowards(motor.pitch, 0.8f + 0.2f * v, dt / 0.5f); }
            float amp = Powered ? 0.0009f * trembling : 0f; for (int i = 0; i < shakes.Length; i++) shakes[i].localPosition = rest[i] + new Vector3(Mathf.PerlinNoise(Time.time * 21f, i) - 0.5f, Mathf.PerlinNoise(i, Time.time * 24f) - 0.5f, 0f) * (2f * amp);
            needleAt = Mathf.Lerp(needleAt, Powered ? 0.40f + 0.004f * trembling * Mathf.Sin(Time.time * 30f) : 0.415f, 1f - Mathf.Exp(-dt * 3f)); if (needle) needle.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Lerp(-90f, 90f, needleAt));
        }

        void Light(float k)
        {
            for (int i = 0; i < lamps.Length; i++) { lamps[i].intensity = power[i] * k; lamps[i].enabled = k > 0.01f; }
            foreach (var r in lampFaces) { if (!r) continue; var ms = r.sharedMaterials; for (int s = 0; s < ms.Length; s++) if (ms[s] && ms[s].IsKeywordEnabled("_EMISSION")) { r.GetPropertyBlock(block, s); block.SetColor(Emission, ms[s].GetColor(Emission) * k); r.SetPropertyBlock(block, s); } }
        }
        void Sound(AudioClip c, float v, float p) { if (!c) return; var s = ThresholdSfx.At(c, doorway.center, v, 2.6f, 60f, p); if (s) s.outputAudioMixerGroup = output; }
    }
}

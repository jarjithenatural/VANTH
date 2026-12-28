using UnityEngine;

namespace Vanth.Health
{
    /// <summary>A small electric fan that somebody left on. It looks from side to side and is louder while it blows towards the listener.</summary>
    public class DeskFan : MonoBehaviour
    {
        public Transform head, blades; [Tooltip("The blades as they are, and as they look while they turn fast.")] public GameObject still, blur; public AudioClip loop, stop; [Tooltip("Degrees to each side.")] public float sweep = 34f; [Tooltip("Seconds for there and back.")] public float period = 11f; [Range(0f, 1f)] public float loud = 0.55f; [Tooltip("Room it stands in: elsewhere it is heard through the wall.")] public string room = "";
        [Tooltip("The blower's death takes the current with it.")] public bool dies = true;
        public bool Running { get; private set; } = true;
        /// <summary>0..1 of its full speed.</summary>
        public float Speed { get; private set; } = 1f;
        AudioSource voice; AudioLowPassFilter dull; float phase, spin; Transform ear; Quaternion rest;
        void Awake() { rest = head.localRotation; voice = gameObject.AddComponent<AudioSource>(); voice.clip = loop; voice.loop = true; voice.playOnAwake = false; voice.spatialBlend = 1f; voice.dopplerLevel = 0f; voice.minDistance = 0.9f; voice.maxDistance = 16f; voice.rolloffMode = AudioRolloffMode.Logarithmic; voice.spread = 40f; voice.volume = 0f; dull = gameObject.AddComponent<AudioLowPassFilter>(); dull.cutoffFrequency = 900f; phase = Random.value * 6.28f; }
        void Start() { voice.time = Random.value * loop.length * 0.9f; voice.Play(); if (AirSystem.Instance) AirSystem.Instance.Died += Off; }
        void OnDestroy() { if (AirSystem.Instance) AirSystem.Instance.Died -= Off; }
        void Off() { if (dies) Halt(); }
        /// <summary>The current is gone: it runs down.</summary>
        public void Halt() { if (!Running) return; Running = false; if (stop) Vanth.Threshold.ThresholdSfx.At(stop, head.position, loud, 1f, 16f, 1f); }
        /// <summary>Already standing still when a journey begins again.</summary>
        public void Still() { Running = false; Speed = 0f; if (still) still.SetActive(true); if (blur) blur.SetActive(false); }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; if (!ear) { var l = FindAnyObjectByType<AudioListener>(); if (l) ear = l.transform; else return; } var to = ear.position - head.position; if (Speed <= 0f && !Running || to.sqrMagnitude > 900f) { voice.volume = 0f; return; }
            Speed = Mathf.MoveTowards(Speed, Running ? 1f : 0f, dt / (Running ? 2f : 4.6f)); spin = Mathf.Repeat(spin + dt * 7200f * Speed * Speed, 360f); blades.localRotation = Quaternion.Euler(0f, 0f, spin); if (still) still.SetActive(Speed < 0.42f); if (blur) blur.SetActive(Speed > 0.30f); phase += dt * 6.283f / period * Mathf.Min(1f, Speed * 1.6f); head.localRotation = rest * Quaternion.Euler(0f, sweep * Mathf.Sin(phase), 0f);
            var s = HealthStage.Instance; bool here = room == "" || !s || s.RoomName == room; float facing = Vector3.Dot(-head.forward, to.normalized) * 0.5f + 0.5f; float want = (Running ? loud : 0f) * Mathf.Lerp(0.62f, 1f, facing * facing) * (here ? 1f : 0.30f); float k = 1f - Mathf.Exp(-dt * (Running ? 6f : 3f)); voice.volume = Mathf.Lerp(voice.volume, want, k); voice.pitch = Mathf.Lerp(0.55f, 1f, Speed); dull.cutoffFrequency = Mathf.Lerp(dull.cutoffFrequency, here ? Mathf.Lerp(5200f, 15000f, facing) : 700f, k);
        }
    }
}

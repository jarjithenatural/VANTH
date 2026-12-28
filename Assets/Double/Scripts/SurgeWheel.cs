using UnityEngine;

namespace Vanth.TheDouble
{
    /// <summary>
    /// A flywheel on the same dynamo as the lamp. A hand at the crank is too weak for it: it only creeps. Turned many times as fast it takes the strength up within seconds
    /// and gives it back for half a minute, whatever becomes of the hand.
    /// </summary>
    public class SurgeWheel : MonoBehaviour
    {
        public HandCrank crank; public Transform wheel; public Vector3 axis = Vector3.forward; [Tooltip("Degrees per second.")] public float full = 1380f; [Tooltip("Seconds of full overdrive from rest to full speed, and seconds it runs on.")] public float up = 3.4f, run = 27f; public AudioClip loop;
        /// <summary>0 at rest, 1 full speed.</summary>
        public float Spin { get; private set; }
        AudioSource hum; float creep;
        void Awake() { if (!loop) return; hum = gameObject.AddComponent<AudioSource>(); hum.clip = loop; hum.loop = true; hum.playOnAwake = false; hum.spatialBlend = 1f; hum.minDistance = 3f; hum.maxDistance = 48f; hum.dopplerLevel = 0f; hum.spread = 60f; hum.volume = 0f; }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; float s = crank ? crank.Speed : 0f, drive = Mathf.InverseLerp(1.2f, 4.6f, s); if (drive > 0f) Spin = Mathf.Min(1f, Spin + drive * dt / up); else Spin = Mathf.Max(0f, Spin - dt / run); creep = Mathf.MoveTowards(creep, Mathf.Clamp01(s) * 0.045f, dt * 0.05f);
            float v = Mathf.Max(Spin, creep); wheel.Rotate(axis, full * Mathf.Pow(v, 0.8f) * dt, Space.Self); if (!hum) return; hum.volume = 0.75f * Mathf.Pow(Mathf.InverseLerp(0.06f, 0.9f, Spin), 0.8f); hum.pitch = Mathf.Lerp(0.35f, 1.12f, Spin); if (hum.volume > 0.002f && !hum.isPlaying) hum.Play(); else if (hum.volume <= 0.002f && hum.isPlaying) hum.Stop();
        }
        /// <summary>What reaches the lamps: the strength of the wheel, or the little that a slow crank gives.</summary>
        public float Current => Mathf.Max(Spin, creep);
        /// <summary>For tests.</summary>
        public void Set(float spin) => Spin = Mathf.Clamp01(spin);
    }
}

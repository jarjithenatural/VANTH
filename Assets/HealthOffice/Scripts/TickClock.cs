using UnityEngine;

namespace Vanth.Health
{
    /// <summary>A wall clock that still goes: one steady tick a second, and a second hand that jumps with it. The other hands have stopped caring.</summary>
    public class TickClock : MonoBehaviour
    {
        public Transform second; public AudioClip loop; [Range(0f, 1f)] public float loud = 0.4f; public string room = "";
        AudioSource voice; AudioLowPassFilter dull; int last = -1, steps;
        void Awake() { voice = gameObject.AddComponent<AudioSource>(); voice.clip = loop; voice.loop = true; voice.playOnAwake = false; voice.spatialBlend = 1f; voice.dopplerLevel = 0f; voice.minDistance = 0.9f; voice.maxDistance = 14f; voice.rolloffMode = AudioRolloffMode.Logarithmic; voice.volume = 0f; dull = gameObject.AddComponent<AudioLowPassFilter>(); dull.cutoffFrequency = 700f; }
        void Start() => voice.Play();
        void Update()
        {
            var s = HealthStage.Instance; if (!s || Time.deltaTime <= 0f) return; bool here = s.RoomName == room; float k = 1f - Mathf.Exp(-Time.deltaTime * 4f); voice.volume = Mathf.Lerp(voice.volume, loud * (here ? 1f : 0.25f), k); dull.cutoffFrequency = Mathf.Lerp(dull.cutoffFrequency, here ? 18000f : 700f, k);
            int now = (int)(voice.time + 0.95f); if (now != last) { last = now; steps++; } if (second) second.localRotation = Quaternion.Euler(0f, 0f, -6f * steps);
        }
    }
}

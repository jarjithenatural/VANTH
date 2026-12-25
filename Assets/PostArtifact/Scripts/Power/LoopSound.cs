using UnityEngine;
using UnityEngine.Audio;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// The steady noise of a machine. Whoever runs the machine sets Volume and Pitch. Heard from another room it is duller and dies away
    /// sooner than air alone would do it: there are walls between.
    /// </summary>
    public class LoopSound : MonoBehaviour
    {
        public AudioClip clip;
        public AudioMixerGroup output;
        [Tooltip("Full loudness up to here (metres).")] public float near = 2.5f;
        [Tooltip("Silent from here on.")] public float far = 40f;
        [Tooltip("The room it stands in. Outside of it the sound is muffled.")] public Bounds room;
        [System.NonSerialized] public float volume, pitch = 1f;

        AudioSource source; AudioLowPassFilter dull; Transform ear; float look, open = 1f, awake = 1f;
        public float Heard => source && source.isPlaying ? source.volume : 0f;

        void Awake()
        {
            var g = new GameObject("Loop_" + (clip ? clip.name : "none")); g.transform.SetParent(transform, false); source = g.AddComponent<AudioSource>(); dull = g.AddComponent<AudioLowPassFilter>(); dull.cutoffFrequency = 22000f;
            source.clip = clip; source.loop = true; source.playOnAwake = false; source.spatialBlend = 1f; source.dopplerLevel = 0f; source.rolloffMode = AudioRolloffMode.Logarithmic; source.minDistance = near; source.maxDistance = far * 2f; source.outputAudioMixerGroup = output; source.volume = 0f;
        }

        void Update()
        {
            if (!clip) return; awake = Mathf.MoveTowards(awake, Time.timeScale > 0f ? 1f : 0f, Time.unscaledDeltaTime / 0.2f);      // the pause menu is quiet
            if (!ear) { if (Time.unscaledTime < look) return; look = Time.unscaledTime + 0.5f; var l = FindAnyObjectByType<AudioListener>(); if (!l) return; ear = l.transform; open = room.size == Vector3.zero || room.Contains(ear.position) ? 1f : 0f; }
            open = Mathf.MoveTowards(open, room.size == Vector3.zero || room.Contains(ear.position) ? 1f : 0f, Time.deltaTime / 0.6f);
            float d = Vector3.Distance(ear.position, transform.position), v = volume * Mathf.Clamp01((far - d) / (far * 0.35f)) * Mathf.Lerp(0.6f, 1f, open) * awake;
            dull.cutoffFrequency = Mathf.Lerp(900f, 20000f, open * open); source.volume = v; source.pitch = Mathf.Max(0.05f, pitch);
            if (v > 0.002f && !source.isPlaying) { source.time = Random.value * clip.length * 0.95f; source.Play(); } else if (v <= 0.002f && source.isPlaying) source.Stop();
        }
        void OnDisable() { if (source) source.Stop(); }
    }
}

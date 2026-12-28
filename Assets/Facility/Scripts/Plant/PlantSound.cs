using System;
using UnityEngine;

namespace Vanth.Facility
{
    /// <summary>
    /// What the rooms of the Plant sound like. Each room has its own echo and its own quiet; every other sound comes from a thing that can be walked up to, and is dull when a wall
    /// stands between it and the ear. Without current the building only drips and breathes.
    /// </summary>
    public class PlantSound : MonoBehaviour
    {
        public enum When { Always, Current, Air, Dark }
        [Serializable] public class Room { public string name; public Bounds box; [Tooltip("Seconds.")] public float decay = 1.5f; [Tooltip("Millibel.")] public int level = -900, high = -500; public float ratio = 0.6f; public AudioClip tone; public float loud = 0.1f; }
        [Serializable] public class Spot { public string name; public AudioClip clip; public Vector3 at; public float loud = 0.3f, near = 1.5f, far = 30f, pitch = 1f; public When when; }
        public Room[] rooms = new Room[0]; public Spot[] spots = new Spot[0]; [Tooltip("Sources that something else plays: here they only get duller behind walls.")] public AudioSource[] others = new AudioSource[0];
        public string Here { get; private set; } = ""; AudioReverbZone zone; AudioSource[] beds, src; AudioLowPassFilter[] dull; float[] open; Transform ear; float decay = 2f, level = -900f, high = -500f, ratio = 0.6f; int next; static readonly RaycastHit[] hits = new RaycastHit[8];
        AudioSource Make(string n, AudioClip c, Vector3 at, float near, float far, bool flat) { var g = new GameObject(n); g.transform.SetParent(transform, false); g.transform.position = at; var s = g.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.playOnAwake = false; s.volume = 0f; s.spatialBlend = flat ? 0f : 1f; s.dopplerLevel = 0f; s.minDistance = near; s.maxDistance = far; s.rolloffMode = AudioRolloffMode.Logarithmic; s.spread = flat ? 0f : 45f; if (c) { s.time = UnityEngine.Random.value * c.length * 0.9f; s.Play(); } return s; }
        void Awake()
        {
            beds = new AudioSource[rooms.Length]; for (int i = 0; i < beds.Length; i++) beds[i] = Make("Quiet_" + rooms[i].name, rooms[i].tone, transform.position, 1f, 10f, true); src = new AudioSource[spots.Length + others.Length]; dull = new AudioLowPassFilter[src.Length]; open = new float[src.Length];
            for (int i = 0; i < src.Length; i++) { if (i < spots.Length) { var p = spots[i]; src[i] = Make(p.name, p.clip, p.at, p.near, p.far, false); src[i].pitch = p.pitch; } else src[i] = others[i - spots.Length]; if (!src[i]) continue; dull[i] = src[i].gameObject.AddComponent<AudioLowPassFilter>(); dull[i].cutoffFrequency = 900f; open[i] = 0f; }
            zone = gameObject.AddComponent<AudioReverbZone>(); zone.reverbPreset = AudioReverbPreset.User; zone.minDistance = 400f; zone.maxDistance = 500f; zone.diffusion = 92f; zone.density = 100f; zone.room = -900; zone.reflectionsDelay = 0.012f; zone.reverbDelay = 0.025f;
        }
        static float To(float a, float b, float dt, float per) => Mathf.Lerp(a, b, 1f - Mathf.Exp(-dt * per));
        /// <summary>Is there a wall between the ear and this place? What stands close to the source belongs to it.</summary>
        static bool Hidden(Vector3 from, Vector3 to) { var d = to - from; float m = d.magnitude; if (m < 1.2f) return false; int n = Physics.RaycastNonAlloc(from, d / m, hits, m - 1.0f, ~(1 << 1), QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (hits[i].distance > 0.6f && !hits[i].collider.attachedRigidbody && hits[i].collider.bounds.size.y > 1.6f) return true; return false; }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; if (!ear) { var l = FindAnyObjectByType<AudioListener>(); if (!l) return; ear = l.transform; } var e = ear.position; int room = -1; for (int i = 0; i < rooms.Length; i++) if (rooms[i].box.Contains(e)) { room = i; break; }
            if (room >= 0) { var r = rooms[room]; Here = r.name; decay = To(decay, r.decay, dt, 3f); level = To(level, r.level, dt, 3f); high = To(high, r.high, dt, 3f); ratio = To(ratio, r.ratio, dt, 3f); } zone.decayTime = decay; zone.reverb = (int)level; zone.reflections = (int)Mathf.Min(level - 350f, 200f); zone.roomHF = (int)high; zone.decayHFRatio = ratio;
            for (int i = 0; i < beds.Length; i++) beds[i].volume = To(beds[i].volume, i == room ? rooms[i].loud : 0f, dt, 1.6f); if (src.Length == 0) return; next = (next + 1) % src.Length; if (src[next]) open[next] = Hidden(e, src[next].transform.position) ? 0f : 1f;
            var s = PlantStage.Now; for (int i = 0; i < src.Length; i++) { if (!src[i]) continue; dull[i].cutoffFrequency = To(dull[i].cutoffFrequency, open[i] > 0.5f ? 19000f : 620f, dt, 4f); if (i >= spots.Length) continue; var p = spots[i]; bool on = p.when == When.Always || s && (p.when == When.Current ? s.Light : p.when == When.Air ? s.Air : !s.Light); src[i].volume = To(src[i].volume, on ? p.loud * Mathf.Lerp(0.45f, 1f, open[i]) : 0f, dt, 1.8f); }
        }
        /// <summary>What is heard now (for tests).</summary>
        public string Now { get { string t = Here + ":"; for (int i = 0; i < beds.Length; i++) if (beds[i].volume > 0.005f) t += $" quiet_{rooms[i].name} {beds[i].volume:0.00}"; for (int i = 0; i < src.Length; i++) if (src[i] && src[i].isPlaying && src[i].volume > 0.005f) t += $" {src[i].name} {src[i].volume:0.00}/{dull[i].cutoffFrequency:0}"; return t; } }
    }
}

using System;
using UnityEngine;

namespace Vanth.Health
{
    /// <summary>
    /// The sound of the place, and nothing else: air that streams through a wing which holds it, the blower in the machine room, a refrigerator, a clock. Some rooms have
    /// nothing at all. Every sound has a source that can be walked up to, and is dull from behind a wall. Each kind of room has its own echo.
    /// </summary>
    public class HealthSound : MonoBehaviour
    {
        [Serializable] public struct Echo { public string room; [Tooltip("Seconds.")] public float decay; [Tooltip("Millibel: 0 loud to -10000 none.")] public int level; public int high; public float ratio; }
        [Serializable] public struct Bed { public string room; [Tooltip("Ventilation, 0..1.")] public float vent; [Tooltip("Hertz above which it is dull: the duct is far away.")] public float dull; [Tooltip("Only while this wing holds air.")] public bool needsAir; [Tooltip("The bare room.")] public float tone; }
        [Serializable] public struct Spot { public string name, room; public AudioClip clip; public Vector3 at; [Range(0f, 1f)] public float loud; public float near, far; [Tooltip("Stops with the blower.")] public bool power; }
        public Echo[] echoes = new Echo[0]; public Bed[] beds = new Bed[0]; public Spot[] spots = new Spot[0]; public AudioClip hum, bed, vent, empty, buzz, dread; public Transform blower; public Transform[] grilles = new Transform[0]; public int[] wings = new int[0];
        [Range(0f, 1f)] public float humVolume = 0.5f, bedVolume = 0.5f, ventVolume = 0.30f, emptyVolume = 0.16f, buzzVolume = 0.045f;
        /// <summary>0..1: raised by the end of the chapter, a low tone under everything.</summary>
        public float Dread { get; set; }
        /// <summary>What is heard now (for tests).</summary>
        public string Now => $"bed {sBed.volume:0.00}/{dullBed.cutoffFrequency:0} hum {sHum.volume:0.00}/{dullHum.cutoffFrequency:0} grilles {sVent[0].volume:0.00} {sVent[1].volume:0.00} room {sEmpty.volume:0.00} tubes {sBuzz[0].volume:0.000}" + (dread ? $" dread {sDread.volume:0.00}" : "") + Spots();
        string Spots() { string s = ""; for (int i = 0; i < spots.Length; i++) if (sSpot[i].volume > 0.01f) s += $" {spots[i].name} {sSpot[i].volume:0.00}"; return s; }
        AudioReverbZone zone; AudioSource sHum, sBed, sEmpty, sDread; readonly AudioSource[] sVent = new AudioSource[2], sBuzz = new AudioSource[2]; AudioSource[] sSpot; AudioLowPassFilter[] dullSpot; AudioLowPassFilter dullHum, dullBed; Transform ear; float decay = 1.4f, level = -1400f, high = -600f, ratio = 0.5f, ask; readonly int[] ventAt = { -1, -1 }; readonly HealthLamp[] near = new HealthLamp[2];

        AudioSource Make(string n, AudioClip c, float min, float max, bool flat = false) { var g = new GameObject(n); g.transform.SetParent(transform, false); var s = g.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.playOnAwake = false; s.volume = 0f; s.spatialBlend = flat ? 0f : 1f; s.dopplerLevel = 0f; s.minDistance = min; s.maxDistance = max; s.rolloffMode = AudioRolloffMode.Logarithmic; s.spread = flat ? 0f : 50f; if (c) { s.time = UnityEngine.Random.value * c.length * 0.9f; s.Play(); } return s; }
        static AudioLowPassFilter Dull(AudioSource s, float f) { var l = s.gameObject.AddComponent<AudioLowPassFilter>(); l.cutoffFrequency = f; return l; }
        void Awake()
        {
            sHum = Make("Blower", hum, 4.5f, 120f); sHum.transform.position = blower ? blower.position : transform.position; dullHum = Dull(sHum, 420f); sBed = Make("Ventilation", bed, 1f, 10f, true); dullBed = Dull(sBed, 6000f); sEmpty = Make("Room", empty, 1f, 10f, true); sDread = Make("Dread", dread, 1f, 10f, true); for (int i = 0; i < 2; i++) { sVent[i] = Make("Grille" + i, vent, 1.1f, 18f); sBuzz[i] = Make("Tube" + i, buzz, 0.8f, 10f); }
            sSpot = new AudioSource[spots.Length]; dullSpot = new AudioLowPassFilter[spots.Length]; for (int i = 0; i < spots.Length; i++) { sSpot[i] = Make(spots[i].name, spots[i].clip, spots[i].near, spots[i].far); sSpot[i].transform.position = spots[i].at; dullSpot[i] = Dull(sSpot[i], 700f); }
            zone = gameObject.AddComponent<AudioReverbZone>(); zone.reverbPreset = AudioReverbPreset.User; zone.minDistance = 400f; zone.maxDistance = 500f; zone.diffusion = 92f; zone.density = 100f; zone.reverbDelay = 0.012f; zone.reflectionsDelay = 0.008f;
        }
        static float To(float a, float b, float dt, float per) => Mathf.Lerp(a, b, 1f - Mathf.Exp(-dt * per));
        void Update()
        {
            float dt = Time.deltaTime; var s = HealthStage.Instance; var air = AirSystem.Instance; if (!s || !s.Player || !air) return; if (!ear) { var l = FindAnyObjectByType<AudioListener>(); if (l) ear = l.transform; else return; } string room = s.RoomName;
            foreach (var e in echoes) if (e.room == room) { decay = To(decay, e.decay, dt, 3f); level = To(level, e.level, dt, 3f); high = To(high, e.high, dt, 3f); ratio = To(ratio, e.ratio, dt, 3f); break; }
            zone.decayTime = decay; zone.reverb = (int)level; zone.reflections = (int)Mathf.Min(level - 300f, 200f); zone.room = -200; zone.roomHF = (int)high; zone.decayHFRatio = ratio;
            Bed b = default; foreach (var q in beds) if (q.room == room) { b = q; break; } bool runs = air.Blower; float mine = b.needsAir ? air.Level(s.Wing) : 1f;
            sBed.volume = To(sBed.volume, runs ? bedVolume * b.vent * mine : 0f, dt, runs ? 1.6f : 0.6f); dullBed.cutoffFrequency = To(dullBed.cutoffFrequency, Mathf.Max(b.dull, 300f), dt, 3f); sEmpty.volume = To(sEmpty.volume, emptyVolume * b.tone, dt, 1f); sDread.volume = To(sDread.volume, 0.5f * Dread, dt, 0.6f);
            bool plant = room == "Plant", d = s.Wing == 3; sHum.volume = To(sHum.volume, runs ? humVolume * (plant ? 1f : d ? 0.75f : 0f) : 0f, dt, runs ? 2f : 0.7f); sHum.pitch = To(sHum.pitch, runs ? 1f : 0.25f, dt, 0.8f); dullHum.cutoffFrequency = To(dullHum.cutoffFrequency, plant ? 18000f : 900f, dt, 4f);
            for (int i = 0; i < spots.Length; i++) { bool here = spots[i].room == room; float want = spots[i].power && !runs ? 0f : spots[i].loud * (here ? 1f : 0.28f); sSpot[i].volume = To(sSpot[i].volume, want, dt, 3f); dullSpot[i].cutoffFrequency = To(dullSpot[i].cutoffFrequency, here ? 18000f : 650f, dt, 5f); }
            if (Time.time > ask)
            {
                ask = Time.time + 0.4f; var p = ear.position; int one = -1, two = -1; float da = 1e9f, db = 1e9f; for (int i = 0; i < grilles.Length; i++) { if (wings[i] != s.Wing) continue; float q = (grilles[i].position - p).sqrMagnitude; if (q < da) { two = one; db = da; one = i; da = q; } else if (q < db) { two = i; db = q; } }
                Take(0, one, two); Take(1, two, one); var lamps = HealthLamps.Instance; if (lamps) { near[0] = lamps.Nearest(p, s.Room, 7f); near[1] = near[0]; float best = 9f; foreach (var l in lamps.lamps) if (l && l != near[0] && l.room == s.Room && l.Level > 0.05f) { var v = l.transform.position - p; v.y = 0f; if (v.magnitude < best) { best = v.magnitude; near[1] = l; } } }
            }
            for (int i = 0; i < 2; i++) { bool on = ventAt[i] >= 0; float want = on ? ventVolume * air.Level(wings[ventAt[i]]) : 0f; sVent[i].volume = To(sVent[i].volume, want, dt, 3f); if (on) sVent[i].transform.position = Vector3.MoveTowards(sVent[i].transform.position, grilles[ventAt[i]].position, 14f * dt); var l = near[i]; if (i == 1 && l == near[0]) l = null; sBuzz[i].volume = To(sBuzz[i].volume, l ? buzzVolume * l.Level * (l.sick ? 1.6f : 1f) : 0f, dt, 8f); if (l) sBuzz[i].transform.position = l.transform.position; }
        }
        void Take(int slot, int want, int other) { if (ventAt[slot] == want || want >= 0 && ventAt[1 - slot] == want) return; ventAt[slot] = want; if (want >= 0 && sVent[slot].volume < 0.01f) sVent[slot].transform.position = grilles[want].position; }
    }
}

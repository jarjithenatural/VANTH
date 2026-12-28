using System.Collections.Generic;
using UnityEngine;

namespace Vanth.District
{
    /// <summary>
    /// What the district sounds like when nobody does anything. The wind follows the very gusts that bend the trees (Gust in DistrictCore.hlsl), it is
    /// strong at the railing over the city and weak between walls, and indoors only its low part comes through. Everything else is one thing in one place.
    /// No music. The clips are own work (ArtSource/Audio/District/district_sfx.py) and CC0 recordings the project already had.
    /// </summary>
    public class DistrictAmbience : MonoBehaviour
    {
        /// <summary>Something that is heard now and then, always from the same place.</summary>
        [System.Serializable] public class Spot
        {
            public string name; public Vector3 at; public AudioClip[] clips; public float every = 6f, volume = 0.4f, near = 2f, far = 40f, pitch = 1f;
            [Tooltip("How strong the wind has to blow there (0: does not matter).")] public float wind; public bool indoors;
            [System.NonSerialized] public float next = -1f; [System.NonSerialized] public int last = -1; [System.NonSerialized] public int heard;
        }
        /// <summary>Something that never stops.</summary>
        [System.Serializable] public class Bed { public string name; public Vector3 at; public AudioClip clip; public float volume = 0.3f, near = 2f, far = 30f; public bool indoors, wind; [System.NonSerialized] public AudioSource source; [System.NonSerialized] public AudioLowPassFilter dull; }

        public DistrictStage stage;
        public AudioClip body, gust, city; public AudioClip[] guns = new AudioClip[0];
        [Range(0, 1)] public float bodyVolume = 0.28f, gustVolume = 0.46f, cityVolume = 0.23f, gunVolume = 0.42f;
        [Tooltip("Seconds between two far blows, shortest and longest.")] public Vector2 gunEvery = new Vector2(45f, 120f);
        public Spot[] spots = new Spot[0]; public Bed[] beds = new Bed[0];
        [Tooltip("The hall and the stairs of No. 14.")] public Bounds house; [Tooltip("World x of the open house door: from here on it gets quieter inwards.")] public float door = 94.2f;

        /// <summary>For tests. How closed in the ear is (1 deep in the house), how much open space is round it, how hard the wind blows there.</summary>
        public float Inside { get; private set; } public float Open { get; private set; } = 0.6f; public float Blow { get; private set; } public int Guns { get; private set; }
        public float WindHeard => windBody ? windBody.volume + windGust.volume : 0f;

        AudioSource windBody, windGust, far; AudioLowPassFilter bodyDull, gustDull, farDull; AudioSource[] voices; AudioLowPassFilter[] voiceDull; int voice; Transform ear; float look, probe, nextGun, awake, seen = 0.6f, start; int ray; readonly float[] reach = new float[12]; float roof;

        /// <summary>The same as in the shaders: 0 calm, 1 the strongest gust.</summary>
        public static float Gust(Vector3 w) { float t = Time.time; return Mathf.Clamp01(0.45f + 0.35f * Mathf.Sin(t * 0.41f + w.x * 0.031f + w.z * 0.023f) + 0.28f * Mathf.Sin(t * 0.93f + w.x * 0.07f) * Mathf.Sin(t * 0.17f + 1.7f)); }

        void Awake()
        {
            windBody = Source("Wind", body, 0f, out bodyDull); windGust = Source("Gusts", gust, 0f, out gustDull); far = Source("City", city, 0.75f, out farDull); far.minDistance = 100f; far.spread = 140f; foreach (var s in new[] { windBody, windGust, far }) s.reverbZoneMix = 0f;
            voices = new AudioSource[8]; voiceDull = new AudioLowPassFilter[8]; for (int i = 0; i < 8; i++) { voices[i] = Source("Voice" + i, null, 1f, out voiceDull[i]); voices[i].loop = false; }
            foreach (var b in beds) { b.source = Source("Bed_" + b.name, b.clip, 1f, out b.dull); b.source.transform.position = b.at; b.source.minDistance = b.near; b.source.maxDistance = b.far; b.source.rolloffMode = AudioRolloffMode.Linear; }
            for (int i = 0; i < reach.Length; i++) reach[i] = 0.6f; start = Time.time; nextGun = Time.time + Random.Range(22f, 40f);
        }
        AudioSource Source(string n, AudioClip c, float space, out AudioLowPassFilter dull)
        {
            var g = new GameObject(n); g.transform.SetParent(transform, false); var s = g.AddComponent<AudioSource>(); s.clip = c; s.loop = true; s.playOnAwake = false; s.spatialBlend = space; s.dopplerLevel = 0f; s.volume = 0f; dull = g.AddComponent<AudioLowPassFilter>(); dull.cutoffFrequency = 22000f; return s;
        }
        void OnDisable() { foreach (var s in GetComponentsInChildren<AudioSource>()) s.Stop(); }

        void Update()
        {
            if (!ear || !ear.gameObject.activeInHierarchy) { if (Time.unscaledTime < look) return; look = Time.unscaledTime + 0.5f; var l = FindAnyObjectByType<AudioListener>(); ear = l ? l.transform : null; if (!ear) return; }
            // while the lift is on its way the district is not there yet; the pause menu is quiet
            bool here = stage.world.activeInHierarchy && !DistrictRide.Riding; awake = Mathf.MoveTowards(awake, here && Time.timeScale > 0f ? 1f : 0f, Time.unscaledDeltaTime / (here ? 1.2f : 0.3f)); var p = ear.position; Surroundings(p);
            float shut = stage.liftAir ? stage.liftAir.weight : 0f, deep = p.x < door || !house.Contains(p) && p.x < house.max.x ? 0f : Mathf.Clamp01((p.x - door) / 7f); Inside = Mathf.Lerp(Inside, Mathf.Max(deep, shut), 1f - Mathf.Exp(-Time.deltaTime * 5f));
            float wall = Mathf.Lerp(20000f, 620f, Mathf.Pow(Inside, 0.45f)) * (1f - 0.6f * shut), through = Mathf.Lerp(1f, 0.30f, Inside) * (1f - 0.7f * shut) * awake; Blow = Gust(p) * (1f - Inside); float space = 0.35f + 0.65f * Open;
            Bedding(windBody, bodyDull, bodyVolume * space * (0.60f + 0.55f * Gust(p)) * through, Mathf.Min(wall, Mathf.Lerp(420f, 2600f, Open * (0.5f + 0.5f * Gust(p)))));
            float g = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.26f, 1f, Gust(p))); Bedding(windGust, gustDull, gustVolume * space * g * through * (1f - 0.6f * Inside), Mathf.Min(wall, Mathf.Lerp(900f, 6500f, Open * g)));
            far.transform.position = p + new Vector3(-12f, -3f, 0f); Bedding(far, farDull, cityVolume * (0.45f + 0.55f * Open) * through, wall);     // the city lies in the south: world -x
            foreach (var b in beds)
            {
                bool other = b.indoors ? Inside < 0.05f : Inside > 0.25f; float v = b.volume * awake * (b.wind ? Mathf.Lerp(0.12f, 1f, Mathf.Pow(Gust(b.at), 1.6f)) : 1f) * (other ? 0.35f : 1f); bool near = (b.at - p).sqrMagnitude < b.far * b.far;
                b.dull.cutoffFrequency = Mathf.MoveTowards(b.dull.cutoffFrequency, other ? 1100f : 20000f, 30000f * Time.deltaTime); Bedding(b.source, null, near ? v : 0f, 0f);
            }
            if (awake < 0.9f || Time.timeScale <= 0f) return; float now = Time.time;
            for (int i = 0; i < spots.Length; i++)
            {
                var s = spots[i]; if (s.next < 0f) { s.next = now + Random.Range(0.3f, 1f) * s.every; continue; } if (now < s.next) continue; if (s.wind > 0f && Gust(s.at) < s.wind) continue; float d = Vector3.Distance(s.at, p); if (d > s.far) { s.next = now + 1f; continue; }
                s.next = now + s.every * Random.Range(0.55f, 1.6f); s.heard++; int k = Random.Range(0, s.clips.Length); if (k == s.last && s.clips.Length > 1) k = (k + 1) % s.clips.Length; s.last = k; bool other = s.indoors ? Inside < 0.05f : Inside > 0.25f;
                Say(s.clips[k], s.at, s.volume * Random.Range(0.7f, 1.05f) * (s.wind > 0f ? Mathf.Lerp(0.6f, 1.15f, Mathf.InverseLerp(s.wind, 1f, Gust(s.at))) : 1f) * (other ? 0.4f : 1f), s.near, s.far, s.pitch * Random.Range(0.93f, 1.07f), other ? 1000f : 20000f);
            }
            if (guns.Length > 0 && now > nextGun)
            {
                nextGun = now + Random.Range(gunEvery.x, gunEvery.y); Guns++; float a = Random.Range(-65f, 65f) * Mathf.Deg2Rad; Say(guns[Random.Range(0, guns.Length)], p + new Vector3(-Mathf.Cos(a), 0.05f, Mathf.Sin(a)) * 90f, gunVolume * Random.Range(0.45f, 1f) * Mathf.Lerp(1f, 0.55f, Inside), 90f, 400f, Random.Range(0.86f, 1.08f), Mathf.Min(wall, 2400f));
            }
        }

        static void Bedding(AudioSource s, AudioLowPassFilter f, float v, float cut)
        {
            if (!s.clip) return; s.volume = Mathf.MoveTowards(s.volume, v, Time.unscaledDeltaTime * 0.9f); if (f) f.cutoffFrequency = Mathf.Lerp(f.cutoffFrequency, Mathf.Clamp(cut, 60f, 21000f), 1f - Mathf.Exp(-Time.unscaledDeltaTime * 6f));
            if (s.volume > 0.003f && !s.isPlaying) { s.time = Random.value * s.clip.length * 0.95f; s.Play(); } else if (s.volume <= 0.003f && v <= 0.003f && s.isPlaying) s.Stop();
        }
        void Say(AudioClip c, Vector3 at, float volume, float near, float range, float pitch, float cut)
        {
            if (!c) return; int i = voice; for (int k = 0; k < voices.Length && voices[i].isPlaying; k++) i = (i + 1) % voices.Length; voice = (i + 1) % voices.Length; var s = voices[i]; s.transform.position = at; s.clip = c; s.volume = Mathf.Clamp01(volume); s.minDistance = near; s.maxDistance = range; s.rolloffMode = AudioRolloffMode.Logarithmic; s.pitch = pitch; s.time = 0f; voiceDull[i].cutoffFrequency = cut; s.Play();
        }
        /// one ray every picture: how far is it to the next wall all round
        void Surroundings(Vector3 p)
        {
            int i = ray = (ray + 1) % (reach.Length + 1); if (i == reach.Length) { roof = Physics.Raycast(p, Vector3.up, 7f, 1, QueryTriggerInteraction.Ignore) ? 1f : 0f; }
            else { float a = i * Mathf.PI * 2f / reach.Length; reach[i] = Physics.Raycast(p, new Vector3(Mathf.Cos(a), 0.06f, Mathf.Sin(a)), out var hit, 45f, 1, QueryTriggerInteraction.Ignore) && hit.collider.name != "Solid_Barriers" && hit.collider.name != "Solid_Parapet" ? hit.distance / 45f : 1f; }      // the unseen walls at the edge stop no wind
            float sum = 0f; foreach (var r in reach) sum += r; seen = Mathf.Clamp01(sum / reach.Length * 1.25f) * (1f - 0.45f * roof); Open = Mathf.Lerp(Open, seen, 1f - Mathf.Exp(-Time.deltaTime * 1.6f));
        }
    }
}

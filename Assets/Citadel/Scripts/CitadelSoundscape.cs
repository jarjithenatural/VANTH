using UnityEngine;
using Vanth.Audio;
using Vanth.Flow;

namespace Vanth.Citadel
{
    /// <summary>
    /// The building itself, layered under the drone (CitadelAmbience): a sub-rumble you feel more than hear,
    /// air moving at the openings in the hall ceiling, and now and then, somewhere off in the dark, the
    /// structure answering: a long strain, a dry settling crack, or a deep metallic ring. All quiet, all
    /// placed in the world (so they turn with the head and take the room's reverb), and spaced out so that
    /// silence stays the main thing. Nothing here reacts to the player; it is not a threat.
    /// </summary>
    public class CitadelSoundscape : MonoBehaviour
    {
        public CitadelAmbience ambience;
        [Header("Recorded one-shots (CC0, see Assets/Audio/Citadel/CREDITS.md)")]
        public AudioClip[] creaks;
        public AudioClip[] settles;
        public AudioClip[] resonances;
        [Header("Air at the openings")]
        public Transform[] openings;
        public float airVolume = 0.2f;
        [Header("Levels")]
        public float rumbleVolume = 0.16f;
        public float creakVolume = 0.24f, settleVolume = 0.16f, resonanceVolume = 0.22f;
        [Header("Spacing (seconds, random in range)")]
        public Vector2 creakEvery = new Vector2(16f, 40f);
        public Vector2 settleEvery = new Vector2(10f, 28f);
        public Vector2 resonanceEvery = new Vector2(40f, 95f);
        [Tooltip("No two events closer than this: silence between them matters.")]
        public float minGap = 6f;

        AudioSource rumble;
        AudioSource[] air;
        AudioSource[] pool;
        AudioLowPassFilter[] poolFilters;
        int nextVoice;
        float rumbleLevel;
        float[] airLevel;
        float nextCreak, nextSettle, nextResonance, lastEvent;
        int lastCreak = -1, lastSettle = -1, lastRes = -1;
        static AudioClip rumbleClip;

        void Start()
        {
            if (ambience == null) ambience = FindAnyObjectByType<CitadelAmbience>();
            rumble = gameObject.AddComponent<AudioSource>();
            rumble.clip = Rumble(); rumble.loop = true; rumble.playOnAwake = false;
            rumble.spatialBlend = 0f; rumble.volume = 0f;
            rumble.Play();

            int n = openings != null ? openings.Length : 0;
            air = new AudioSource[n];
            airLevel = new float[n];
            var airClip = CitadelSfx.Air();
            for (int i = 0; i < n; i++)
            {
                if (openings[i] == null) continue;
                var go = new GameObject("Air_" + openings[i].name);
                go.transform.SetParent(transform, false);
                go.transform.position = openings[i].position;
                var s = go.AddComponent<AudioSource>();
                s.clip = airClip; s.loop = true; s.playOnAwake = false;
                s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 10f; s.maxDistance = 110f; s.dopplerLevel = 0f; s.volume = 0f;
                s.pitch = Random.Range(0.8f, 0.95f);
                s.time = Random.Range(0f, airClip.length * 0.9f);
                go.AddComponent<AudioLowPassFilter>().cutoffFrequency = 1400f;
                s.Play();
                air[i] = s;
            }

            pool = new AudioSource[4];
            poolFilters = new AudioLowPassFilter[pool.Length];
            for (int i = 0; i < pool.Length; i++)
            {
                var go = new GameObject("Distant" + i);
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 12f; s.maxDistance = 190f; s.dopplerLevel = 0f; s.spread = 60f;
                pool[i] = s;
                poolFilters[i] = go.AddComponent<AudioLowPassFilter>();
            }
            float now = Time.time;
            nextCreak = now + Random.Range(12f, 25f);
            nextSettle = now + Random.Range(8f, 18f);
            nextResonance = now + Random.Range(30f, 60f);
        }

        void Update()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 p = cam.transform.position;
            float inside = ambience != null ? ambience.Inside : 1f;
            var flow = GameFlow.Instance;
            bool paused = flow != null && flow.Current == GameFlow.State.Paused;
            float pause = paused ? 0.35f : 1f;
            // deeper down (the descent, the relay and the well) the building presses closer
            float depth = Mathf.Clamp01(Mathf.InverseLerp(-16f, -136f, p.y)) * (p.z > 470f ? 1f : 0f);

            rumbleLevel = Mathf.MoveTowards(rumbleLevel, rumbleVolume * inside * pause * (1f + 0.5f * depth), Time.unscaledDeltaTime * 0.1f);
            rumble.volume = rumbleLevel * VanthDread.BedGain;     // the dread director may hush the building (1 = as designed)
            rumble.pitch = Mathf.Lerp(1f, 0.85f, depth);
            for (int i = 0; i < air.Length; i++)
            {
                if (air[i] == null) continue;
                airLevel[i] = Mathf.MoveTowards(airLevel[i], airVolume * inside * pause, Time.unscaledDeltaTime * 0.1f);
                air[i].volume = airLevel[i] * VanthDread.BedGain * VanthDread.AirFor(i);
            }

            if (paused || inside < 0.5f || VanthDread.HoldAmbient) return;
            float t = Time.time;
            if (t - lastEvent < minGap) return;
            if (t > nextResonance) { nextResonance = t + Random.Range(resonanceEvery.x, resonanceEvery.y); Distant(resonances, ref lastRes, p, resonanceVolume * (1f + 0.3f * depth), 0.28f, 0.5f, 45f, 120f, 900f); }
            else if (t > nextCreak) { nextCreak = t + Random.Range(creakEvery.x, creakEvery.y); Distant(creaks, ref lastCreak, p, creakVolume, 0.38f, 0.55f, 20f, 70f, 1600f); }
            else if (t > nextSettle) { nextSettle = t + Random.Range(settleEvery.x, settleEvery.y); Distant(settles, ref lastSettle, p, settleVolume, 0.3f, 0.45f, 18f, 60f, 2400f); }
        }

        void Distant(AudioClip[] set, ref int last, Vector3 listener, float vol, float pitchLo, float pitchHi, float near, float far, float cutoff)
        {
            if (set == null || set.Length == 0) return;
            int i = Random.Range(0, set.Length);
            if (set.Length > 1 && i == last) i = (i + 1) % set.Length;
            last = i;
            var s = pool[nextVoice];
            var f = poolFilters[nextVoice];
            nextVoice = (nextVoice + 1) % pool.Length;
            float d = Random.Range(near, far);
            Vector2 dir = Random.insideUnitCircle.normalized;
            s.transform.position = listener + new Vector3(dir.x * d, Random.Range(-4f, 22f), dir.y * d);
            // farther is darker: the stone between eats the top
            f.cutoffFrequency = cutoff * Mathf.Lerp(1.3f, 0.6f, Mathf.InverseLerp(near, far, d));
            s.clip = set[i];
            s.pitch = Random.Range(pitchLo, pitchHi);
            s.volume = vol * Random.Range(0.75f, 1.05f);
            s.Play();
            lastEvent = Time.time;
            VanthDread.NoteAmbientEvent();
        }

        /// <summary>A slow sub-bass swell: written for VANTH, no third-party audio.</summary>
        static AudioClip Rumble()
        {
            if (rumbleClip != null) return rumbleClip;
            const int rate = 22050; const float seconds = 20f;
            int n = (int)(rate * seconds);
            var d = new float[n];
            var rng = new System.Random(4242);
            float a = 0f, b = 0f, peak = 1e-4f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float w = (float)(rng.NextDouble() * 2 - 1);
                a += (w - a) * 0.012f; b += (a - b) * 0.012f;                       // ~40 Hz and below
                float swell = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * t / seconds) * Mathf.Sin(2f * Mathf.PI * 3f * t / seconds + 0.7f);
                d[i] = (b * 9f + Mathf.Sin(2f * Mathf.PI * 29f * t) * 0.12f) * swell;
                peak = Mathf.Max(peak, Mathf.Abs(d[i]));
            }
            for (int i = 0; i < n; i++) d[i] *= 0.9f / peak;
            int x = rate * 2;
            for (int i = 0; i < x; i++) { float k = i / (float)x; d[i] = d[i] * k + d[n - x + i] * (1f - k); }
            var loop = new float[n - x];
            System.Array.Copy(d, loop, loop.Length);
            rumbleClip = AudioClip.Create("CitadelRumble", loop.Length, 1, rate, false);
            rumbleClip.SetData(loop, 0);
            return rumbleClip;
        }
    }
}

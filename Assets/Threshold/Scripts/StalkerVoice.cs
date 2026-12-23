using UnityEngine;

namespace Vanth.Threshold
{
    /// <summary>
    /// The stalker's voice, answering to what it does (never at random): asleep it only breathes, slow and deep;
    /// wandering it breathes and now and then makes a throat sound, and far from you a long call goes through the stone;
    /// suspicious it clicks once and holds its breath; investigating it makes low questioning sounds; checking a hiding
    /// place it goes silent (only its breath, close to the steel); detecting you it gasps and shrieks, then screams;
    /// chasing it tears out short shrieks between pants, faster as the chase goes on; losing you it moans and stutters;
    /// finding you in a hiding place it chatters and shrieks.
    ///
    /// Distance: the breath and the small sounds are only heard close (and become a weight you feel, a sub-bass push
    /// that grows as it comes nearer); the calls carry. All of it is muffled by how long the way through the corridors
    /// is, like its footsteps. Clips come from the generated bank (Assets/Audio/Stalker); when a set is empty it falls
    /// back to the synthesized sounds (ThresholdSfx).
    /// </summary>
    public class StalkerVoice : MonoBehaviour
    {
        public Stalker stalker;
        public StalkerBody body;
        [Tooltip("The breathing loop, on the head.")]
        public AudioSource breath;
        [Tooltip("Calls, clicks and the scream, on the head.")]
        public AudioSource voice;
        [Tooltip("A second breathing loop crossfaded with the first (hunting breath); made at start if empty.")]
        public AudioSource breathHunt;
        [Tooltip("Close-range weight: a 2D low push that grows as it comes near; made at start if empty.")]
        public AudioSource pressure;

        [Header("Clip bank (from Assets/Audio/Stalker/Voice)")]
        public AudioClip breathCalm, breathHunting;
        public AudioClip[] breathClose = new AudioClip[0], callFar = new AudioClip[0], throat = new AudioClip[0], scream = new AudioClip[0],
                           detect = new AudioClip[0], investigate = new AudioClip[0], pursuit = new AudioClip[0], lost = new AudioClip[0], foundHide = new AudioClip[0];

        [Header("Distance (m)")]
        [Tooltip("Breath one-shots and small sounds only closer than this.")]
        public float closeRange = 9f;
        [Tooltip("Distant calls only farther than this.")]
        public float farRange = 28f;
        [Tooltip("The pressure layer starts at this distance and is full at 2 m.")]
        public float pressureRange = 14f;
        [Range(0, 1)] public float pressureVolume = 0.45f;

        float nextSound, nextClose, chaseStart, lastCall = -99f;
        Stalker.Mode last;
        int lastPick = -1;
        AudioLowPassFilter voiceLp, breathLp, huntLp; float muffleAt;
        Transform listener;

        public int Growls { get; private set; }
        public int Screams { get; private set; }
        public int Calls { get; private set; }
        public int Said { get; private set; }
        public string LastSaid { get; private set; } = "";

        void OnEnable()
        {
            if (stalker) { stalker.Spotted += Scream; stalker.ModeChanged += OnMode; stalker.FoundHidden += OnFound; stalker.Woke += OnWoke; }
            if (breath)
            {
                breath.clip = breathCalm ? breathCalm : ThresholdSfx.Breath(); breath.loop = true;
                breath.time = Random.Range(0f, breath.clip.length * 0.9f);
                breath.Play();
                if (breathHunt == null)
                {
                    breathHunt = breath.gameObject.AddComponent<AudioSource>();
                    Copy3D(breath, breathHunt);
                }
                breathHunt.clip = breathHunting ? breathHunting : ThresholdSfx.Breath(); breathHunt.loop = true; breathHunt.volume = 0f;
                breathHunt.time = Random.Range(0f, breathHunt.clip.length * 0.9f); breathHunt.Play();
                breathLp = Ensure<AudioLowPassFilter>(breath.gameObject);
            }
            if (voice) voiceLp = Ensure<AudioLowPassFilter>(voice.gameObject);
            if (pressure == null)
            {
                pressure = gameObject.AddComponent<AudioSource>();
                pressure.spatialBlend = 0f; pressure.loop = true; pressure.volume = 0f; pressure.playOnAwake = false;
                pressure.clip = MakePressure();
                pressure.Play();
            }
            nextSound = Time.time + Random.Range(2f, 6f);
            if (stalker) last = stalker.CurrentMode;
        }

        void OnDisable()
        {
            if (stalker) { stalker.Spotted -= Scream; stalker.ModeChanged -= OnMode; stalker.FoundHidden -= OnFound; stalker.Woke -= OnWoke; }
            if (pressure) pressure.volume = 0f;
        }

        static T Ensure<T>(GameObject g) where T : Component { var c = g.GetComponent<T>(); return c != null ? c : g.AddComponent<T>(); }
        static void Copy3D(AudioSource a, AudioSource b) { b.spatialBlend = a.spatialBlend; b.rolloffMode = a.rolloffMode; b.minDistance = a.minDistance; b.maxDistance = a.maxDistance; b.dopplerLevel = 0f; b.playOnAwake = false; b.outputAudioMixerGroup = a.outputAudioMixerGroup; }

        AudioClip Pick(AudioClip[] set)
        {
            if (set == null || set.Length == 0) return null;
            int i = Random.Range(0, set.Length);
            if (set.Length > 1 && i == lastPick) i = (i + 1) % set.Length;   // never the same one twice running
            lastPick = i;
            return set[i];
        }

        void Say(AudioClip clip, AudioClip fallback, float volume, float pitch, bool cut = false, string what = "")
        {
            var c = clip != null ? clip : fallback;
            if (!voice || c == null || (voice.isPlaying && !cut)) return;
            voice.clip = c; voice.volume = volume; voice.pitch = pitch;
            voice.Play();
            Said++; LastSaid = what;
        }

        float Distance() => listener ? Vector3.Distance(listener.position, transform.position) : 999f;

        // ------------------------------------------------------------------ events
        void Scream()
        {
            Screams++;
            // the gasp and shriek of seeing you, then the scream on top of it
            var d = Pick(detect);
            if (d) { Say(d, null, 1f, Random.Range(0.95f, 1.05f), true, "detect"); nextSound = Time.time + d.length * 0.8f; pendingScream = Time.time + d.length * 0.55f; }
            else { Say(Pick(scream), ThresholdSfx.Roar(), 1f, Random.Range(0.94f, 1.04f), true, "scream"); nextSound = Time.time + 2.6f; }
            chaseStart = Time.time;
        }
        float pendingScream = -1f;

        void OnFound() { Say(Pick(foundHide), ThresholdSfx.Roar(), 1f, Random.Range(0.95f, 1.05f), true, "found"); nextSound = Time.time + 2f; }
        void OnWoke() { Say(Pick(throat), ThresholdSfx.Clicks(0), 0.8f, Random.Range(0.85f, 0.95f), true, "woke"); nextSound = Time.time + 2.5f; }

        void OnMode(Stalker.Mode m)
        {
            switch (m)
            {
                case Stalker.Mode.Suspicious:
                    if (Random.value < 0.7f) Say(Pick(throat), ThresholdSfx.Clicks(Random.Range(0, 2)), 0.7f, Random.Range(0.9f, 1.1f), false, "throat");
                    nextSound = Mathf.Max(nextSound, Time.time + 2f); break;
                case Stalker.Mode.Losing:
                    if (last == Stalker.Mode.Chasing || last == Stalker.Mode.Detecting) { Say(Pick(lost), ThresholdSfx.Growl(2), 1f, Random.Range(0.92f, 1.04f), true, "lost"); nextSound = Time.time + Random.Range(3f, 5f); }
                    break;
                case Stalker.Mode.CheckingHide:
                    nextSound = Time.time + Random.Range(4f, 7f); break;   // it holds its voice: only its breath, close to you
                case Stalker.Mode.Investigating:
                    if (Random.value < 0.5f) { Say(Pick(investigate), ThresholdSfx.Clicks(1), 0.75f, Random.Range(0.92f, 1.08f), false, "investigate"); nextSound = Time.time + Random.Range(3f, 5f); }
                    break;
            }
            last = m;
        }

        // ------------------------------------------------------------------ per frame
        void Update()
        {
            if (!stalker) return;
            if (listener == null) { if (body && body.listener) listener = body.listener; else if (Camera.main) listener = Camera.main.transform; }
            var m = stalker.CurrentMode;
            bool hunting = m == Stalker.Mode.Chasing || m == Stalker.Mode.Detecting;
            bool asleep = m == Stalker.Mode.Dormant;
            bool holding = m == Stalker.Mode.CheckingHide || m == Stalker.Mode.Stalking || m == Stalker.Mode.Suspicious;
            float dt = Time.deltaTime, d = Distance();

            // the breath: calm and hunting loops crossfaded; slower and deeper asleep; held shallow while it listens
            if (breath)
            {
                float hunt = hunting ? 1f : m == Stalker.Mode.Losing || m == Stalker.Mode.Investigating ? 0.4f : 0f;
                float baseVol = asleep ? 0.75f : holding ? 0.35f : 0.6f;
                breath.volume = Mathf.MoveTowards(breath.volume, baseVol * (1f - hunt), dt * 0.5f);
                breath.pitch = Mathf.MoveTowards(breath.pitch, asleep ? 0.8f : holding ? 0.92f : 1f, dt * 0.3f);
                if (breathHunt) { breathHunt.volume = Mathf.MoveTowards(breathHunt.volume, hunt, dt * 0.8f); breathHunt.pitch = Mathf.MoveTowards(breathHunt.pitch, hunting ? 1.15f : 1f, dt * 0.4f); }
            }
            if (body) body.Growling = voice && voice.isPlaying && voice.clip != null && (voice.clip.name.StartsWith("ThrGrowl") || voice.clip.name.Contains("Pursuit") || voice.clip.name.Contains("Throat"));

            // the weight of it coming near: a low push you feel more than hear, only when it is close and not behind walls
            if (pressure)
            {
                float walk = stalker.graph && listener ? stalker.graph.WalkDistance(listener.position, transform.position) : d;
                float near = Mathf.Clamp01((pressureRange - Mathf.Max(d, walk * 0.8f)) / (pressureRange - 2f));
                pressure.volume = Mathf.MoveTowards(pressure.volume, near * near * pressureVolume * (asleep ? 0.5f : 1f), dt * 0.6f);
            }

            // muffle the voice by how long the way through the corridors is (5 times a second)
            if (Time.time > muffleAt && stalker.graph && listener)
            {
                muffleAt = Time.time + 0.2f;
                float walk = stalker.graph.WalkDistance(listener.position, transform.position);
                float extra = float.IsInfinity(walk) ? 60f : Mathf.Max(0f, walk - d);
                float cut = Mathf.Lerp(18000f, 900f, Mathf.Clamp01(extra / 40f));
                if (voiceLp) voiceLp.cutoffFrequency = cut;
                if (breathLp) breathLp.cutoffFrequency = cut;
            }

            if (pendingScream > 0f && Time.time > pendingScream)
            {
                pendingScream = -1f;
                Say(Pick(scream), ThresholdSfx.Roar(), 1f, Random.Range(0.95f, 1.03f), true, "scream");
                nextSound = Time.time + 2.4f;
            }

            // close breath one-shots: when it is near you (behind the steel, round the corner)
            if (d < closeRange && Time.time > nextClose && !hunting && !asleep && (!voice || !voice.isPlaying) && breathClose.Length > 0)
            {
                nextClose = Time.time + Random.Range(3.5f, 7f);
                Say(Pick(breathClose), null, Mathf.Lerp(0.9f, 0.4f, d / closeRange), Random.Range(0.92f, 1.04f), false, "breathClose");
            }

            if (Time.time < nextSound || stalker.Roaring) return;
            switch (m)
            {
                case Stalker.Mode.Chasing:
                {
                    // more and more often as the chase goes on
                    float into = Mathf.Clamp01((Time.time - chaseStart) / 12f);
                    Growls++;
                    Say(Pick(pursuit), ThresholdSfx.Growl(Random.Range(0, 4)), 1f, Random.Range(0.92f, 1.08f), false, "pursuit");
                    nextSound = Time.time + Mathf.Lerp(Random.Range(2.2f, 3.4f), Random.Range(1.2f, 2f), into);
                    break;
                }
                case Stalker.Mode.Searching: case Stalker.Mode.Investigating: case Stalker.Mode.Losing:
                    if (Random.value < 0.55f) Say(Pick(investigate), ThresholdSfx.Clicks(Random.Range(0, 2)), 0.7f, Random.Range(0.9f, 1.1f), false, "investigate");
                    else { Growls++; Say(Pick(throat), ThresholdSfx.Growl(Random.Range(0, 4)), 0.75f, Random.Range(0.9f, 1.05f), false, "throat"); }
                    nextSound = Time.time + Random.Range(4f, 8f); break;
                case Stalker.Mode.CheckingHide: case Stalker.Mode.Stalking: case Stalker.Mode.Suspicious: case Stalker.Mode.Dormant:
                    nextSound = Time.time + 1f; break;   // silent: only the breath
                default:
                    // wandering: far from you, a long call through the stone, now and then; near, small throat sounds
                    if (d > farRange && Time.time - lastCall > 35f && callFar.Length > 0 && Random.value < 0.5f)
                    { Calls++; lastCall = Time.time; Say(Pick(callFar), null, 1f, Random.Range(0.92f, 1.04f), false, "callFar"); }
                    else if (Random.value < 0.6f) { Growls++; Say(Pick(throat), ThresholdSfx.Growl(Random.Range(0, 4)), 0.6f, Random.Range(0.88f, 1.05f), false, "throat"); }
                    nextSound = Time.time + Random.Range(7f, 15f); break;
            }
        }

        /// <summary>A slow low swell (about 38 Hz, with a darker beat): the weight of something big very close.</summary>
        static AudioClip MakePressure()
        {
            int sr = 44100, n = sr * 6; var d = new float[n]; var r = new System.Random(5); float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float swell = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / 3f);         // two swells per loop
                lp += ((float)(r.NextDouble() * 2 - 1) - lp) * 0.004f;
                d[i] = (Mathf.Sin(2f * Mathf.PI * 38f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 41.5f * t) * 0.3f + lp * 6f) * swell * 0.5f;
            }
            var c = AudioClip.Create("ThrPressure", n, 1, sr, false); c.SetData(d, 0); return c;
        }
    }
}

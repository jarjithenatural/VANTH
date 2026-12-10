using System.Collections.Generic;
using Parkour.Player;
using UnityEngine;
using Vanth.Flow;

namespace Vanth.Citadel
{
    /// <summary>
    /// The player's own feet inside the Citadel. Purely audible: it reads what the movement is doing (it never
    /// changes it) and plays a step for every stride actually walked, from the surface under the feet:
    /// concrete, stone, or metal (iron cages, lever bases, mirror turntables). It also plays the jump push-off,
    /// a landing scaled by the impact, and a scrape while sliding. Only the inside of the Citadel has these
    /// (they fade in across the entrance, like the drone), so the outside sounds as it did.
    /// </summary>
    public class CitadelFootsteps : MonoBehaviour
    {
        public enum Surface { Concrete, Stone, Metal }

        [Header("Recorded clips (CC0, see Assets/Audio/Citadel/CREDITS.md)")]
        public AudioClip[] concrete;
        public AudioClip[] stone;
        [Tooltip("Metal steps are a concrete step with one of these rung on top.")]
        public AudioClip[] metalLayer;

        [Header("Stride (metres between footsteps)")]
        public float crouchStride = 1.1f, walkStride = 2.4f, runStride = 3.3f;
        [Header("Loudness")]
        [Range(0, 1)] public float volume = 0.38f;
        [Tooltip("Stone floors: the recorded step is darkened to this cutoff (Hz) and set on a synthesized solid-ground body.")]
        public float stoneCutoff = 1500f;
        public float crouchScale = 0.38f, walkScale = 0.75f, runScale = 1f;
        [Tooltip("Optional: footsteps follow how far inside the Citadel the player is.")]
        public CitadelAmbience ambience;

        /// <summary>Steps played per surface (Concrete, Stone, Metal), plus jumps, landings and slides: read by tests.</summary>
        public readonly int[] Played = new int[3];
        public int Jumps, Lands, Slides;

        PlayerMovement move;
        AudioSource[] voices;
        AudioLowPassFilter[] voiceFilters;
        int nextVoice;
        AudioSource scrape;
        AudioLowPassFilter scrapeFilter;
        float travelled, lastStep, quietUntil;
        int lastClip = -1;
        bool wasGrounded;
        Surface lastSurface;
        readonly Dictionary<EntityId, Surface> surfaceCache = new Dictionary<EntityId, Surface>();

        static AudioClip thump, scrapeLoop;
        static AudioClip[] solid;

        void Start()
        {
            move = GetComponentInParent<PlayerMovement>();
            if (move == null) move = FindAnyObjectByType<PlayerMovement>();
            if (move == null) { enabled = false; return; }
            if (ambience == null) ambience = FindAnyObjectByType<CitadelAmbience>();

            voices = new AudioSource[6];
            voiceFilters = new AudioLowPassFilter[voices.Length];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = NewSource("Step" + i, false);
                voiceFilters[i] = voices[i].gameObject.AddComponent<AudioLowPassFilter>();
            }
            scrape = NewSource("Scrape", true);
            scrape.clip = ScrapeLoop();
            scrapeFilter = scrape.gameObject.AddComponent<AudioLowPassFilter>();

            move.Jumped += OnJump;
            move.WallJumped += OnJump;
            move.Landed += OnLand;
            move.SlideStarted += OnSlide;
            move.Teleported += OnTeleport;
            wasGrounded = move.IsGrounded;
        }

        void OnDestroy()
        {
            if (move == null) return;
            move.Jumped -= OnJump;
            move.WallJumped -= OnJump;
            move.Landed -= OnLand;
            move.SlideStarted -= OnSlide;
            move.Teleported -= OnTeleport;
        }

        AudioSource NewSource(string n, bool loop)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop;
            s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1.5f; s.maxDistance = 45f; s.dopplerLevel = 0f;
            return s;
        }

        Vector3 Feet => move.transform.position;

        float Presence
        {
            get
            {
                float inside = ambience != null ? ambience.Inside : 1f;
                var flow = GameFlow.Instance;
                bool paused = flow != null && flow.Current == GameFlow.State.Paused;
                return paused ? 0f : inside;
            }
        }

        void Update()
        {
            if (move == null) return;
            bool grounded = move.IsGrounded;
            float presence = Presence;

            // strides: only while walking on the ground, not sliding (that is the scrape)
            if (grounded && !move.IsSliding && move.HorizontalSpeed > 0.6f)
            {
                travelled += move.HorizontalSpeed * Time.deltaTime;
                bool crouch = move.IsCrouching, run = move.IsRunning;
                float stride = crouch ? crouchStride : run ? runStride : walkStride;
                // stepping onto a different surface (stone onto an iron cage) is heard on that step, not a stride later
                var surface = SurfaceUnderFeet();
                bool changed = surface != lastSurface && travelled > stride * 0.35f;
                lastSurface = surface;
                if (travelled >= stride || changed)
                {
                    if (changed) travelled = stride;
                    travelled -= stride;
                    float loud = crouch ? crouchScale : run ? runScale : walkScale;
                    Step(loud * presence, crouch ? 0.94f : run ? 1.04f : 1f);
                }
            }
            else if (!grounded) travelled = walkStride * 0.6f;   // the first step after landing comes soon
            wasGrounded = grounded;

            // the slide scrape follows the slide and its speed
            bool sliding = grounded && move.IsSliding && presence > 0.01f;
            float target = sliding ? Mathf.Clamp01(move.HorizontalSpeed / 14f) * 0.5f * volume * presence : 0f;
            scrape.transform.position = Feet;
            scrape.volume = Mathf.MoveTowards(scrape.volume, target, Time.deltaTime * (sliding ? 3f : 1.6f));
            scrape.pitch = 0.85f + Mathf.Clamp01(move.HorizontalSpeed / 20f) * 0.35f;
            if (scrape.volume > 0.001f && !scrape.isPlaying) scrape.Play();
            else if (scrape.volume <= 0.001f && scrape.isPlaying) scrape.Stop();
        }

        void Step(float loud, float pitchBias)
        {
            if (loud <= 0.01f || Time.time < quietUntil) return;
            if (Time.time - lastStep < 0.12f) return;
            lastStep = Time.time;
            var surface = SurfaceUnderFeet();
            Played[(int)surface]++;
            float vol = volume * loud * Random.Range(0.88f, 1.06f);
            float pitch = pitchBias * Random.Range(0.93f, 1.07f);
            switch (surface)
            {
                case Surface.Stone:
                    // hard, packed ground: a dull shoe contact, darkened, on a solid body (no grit, no crunch)
                    Play(Pick(stone), vol * 0.5f, pitch * 0.84f, 0f, stoneCutoff);
                    Play(SolidStep(), vol * 0.75f, pitch);
                    break;
                case Surface.Metal:
                    Play(Pick(concrete), vol * 0.7f, pitch * 1.05f);
                    Play(Pick(metalLayer), vol * 0.55f, pitch * Random.Range(0.78f, 0.92f));
                    break;
                default:
                    Play(Pick(concrete), vol * 0.85f, pitch * 0.92f, 0f, 5000f);
                    break;
            }
        }

        void OnJump()
        {
            float p = Presence;
            if (p <= 0.01f) return;
            Jumps++;
            // the push-off: a short, light scuff of the same surface
            var surface = SurfaceUnderFeet();
            if (surface == Surface.Stone) Play(SolidStep(), volume * 0.35f * p, Random.Range(1.05f, 1.15f));
            else Play(Pick(concrete), volume * 0.45f * p, Random.Range(1.08f, 1.16f), 0f, 5000f);
            travelled = 0f;
        }

        void OnLand(float impact)
        {
            float p = Presence;
            if (p <= 0.01f || Time.time < quietUntil) return;
            if (impact < 2f) return;
            Lands++;
            float k = Mathf.Clamp01(Mathf.InverseLerp(2f, 22f, impact));
            var surface = SurfaceUnderFeet();
            // both feet arriving, a heavier body behind them on a hard fall
            float vol = volume * p * Mathf.Lerp(0.55f, 1.15f, k);
            bool solidGround = surface == Surface.Stone;
            var set = solidGround ? stone : concrete;
            float cut = solidGround ? stoneCutoff : 5000f, gain = solidGround ? 0.55f : 1f;
            Play(Pick(set), vol * gain, Random.Range(0.8f, 0.88f), 0f, cut);
            Play(Pick(set), vol * 0.8f * gain, Random.Range(0.76f, 0.84f), 0.035f, cut);
            if (solidGround) Play(SolidStep(), vol * 0.8f, Random.Range(0.85f, 0.95f));
            if (surface == Surface.Metal) Play(Pick(metalLayer), vol * 0.75f, Random.Range(0.7f, 0.85f));
            if (k > 0.15f) Play(Thump(), vol * k * 0.9f, Random.Range(0.9f, 1.05f));
            lastStep = Time.time;
            travelled = 0f;
        }

        void OnSlide()
        {
            Slides++;
            var surface = SurfaceUnderFeet();
            // stone is grittier, metal brighter, concrete dull
            scrapeFilter.cutoffFrequency = surface == Surface.Metal ? 6500f : surface == Surface.Stone ? 3600f : 2200f;
            float p = Presence;
            if (p > 0.01f) Play(Pick(surface == Surface.Stone ? stone : concrete), volume * 0.4f * p, 0.86f, 0f, surface == Surface.Stone ? stoneCutoff : 5000f);
        }

        void OnTeleport()
        {
            // checkpoint respawns and resets: no landing thud for being placed
            quietUntil = Time.time + 0.4f;
            travelled = 0f;
            scrape.volume = 0f;
        }

        void Play(AudioClip clip, float vol, float pitch, float delay = 0f, float cutoff = 22000f)
        {
            if (clip == null || vol <= 0.001f) return;
            var s = voices[nextVoice];
            voiceFilters[nextVoice].cutoffFrequency = cutoff;
            nextVoice = (nextVoice + 1) % voices.Length;
            s.transform.position = Feet + Vector3.up * 0.1f;
            s.clip = clip; s.volume = Mathf.Clamp01(vol); s.pitch = pitch;
            if (delay > 0f) s.PlayDelayed(delay); else s.Play();
        }

        AudioClip Pick(AudioClip[] set)
        {
            if (set == null || set.Length == 0) return null;
            if (set.Length == 1) return set[0];
            int i = Random.Range(0, set.Length - 1);
            if (i >= lastClip && lastClip >= 0 && lastClip < set.Length) i++;   // never the same clip twice in a row
            lastClip = i;
            return set[Mathf.Clamp(i, 0, set.Length - 1)];
        }

        /// <summary>What the feet are on, from the material of the visible surface below them.</summary>
        public Surface SurfaceUnderFeet()
        {
            var col = move.GroundCollider;
            if (col != null && surfaceCache.TryGetValue(col.GetEntityId(), out var known)) return known;

            Renderer r = col != null ? RendererOf(col) : null;
            if (r == null)
            {
                // invisible stair ramps: look through them to the step that is drawn
                var hits = Physics.RaycastAll(Feet + Vector3.up * 0.4f, Vector3.down, 2.5f, ~0, QueryTriggerInteraction.Ignore);
                float best = float.MaxValue;
                foreach (var h in hits)
                {
                    var hr = RendererOf(h.collider);
                    if (hr != null && h.distance < best) { best = h.distance; r = hr; }
                }
            }
            var s = r == null ? Surface.Stone : Classify(r.sharedMaterial != null ? r.sharedMaterial.name : "");
            if (col != null) surfaceCache[col.GetEntityId()] = s;
            return s;
        }

        static Renderer RendererOf(Collider c)
        {
            if (c == null) return null;
            var r = c.GetComponent<Renderer>();
            if (r == null) r = c.GetComponentInChildren<Renderer>();
            if (r == null && c.transform.parent != null) r = c.transform.parent.GetComponent<Renderer>();
            return r;
        }

        public static Surface Classify(string material)
        {
            if (material.Contains("Iron") || material.Contains("Metal") || material.Contains("Mirror") || material.Contains("Brass"))
                return Surface.Metal;
            if (material.Contains("CitIn_Floor") || material.Contains("Lumen") || material.Contains("Stone"))
                return Surface.Stone;
            return Surface.Concrete;
        }

        // ---- synthesized layers (written for VANTH; no third-party audio) ----

        static AudioClip Thump()
        {
            if (thump != null) return thump;
            const int rate = 44100; int n = (int)(rate * 0.5f);
            var d = new float[n]; var rng = new System.Random(311); float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float body = Mathf.Sin(2f * Mathf.PI * (48f + 40f * Mathf.Exp(-t * 30f)) * t) * Mathf.Exp(-t * 11f);
                lp += ((float)(rng.NextDouble() * 2 - 1) - lp) * 0.08f;
                d[i] = (body * 0.9f + lp * 1.6f * Mathf.Exp(-t * 40f)) * Mathf.Clamp01(t / 0.003f);
            }
            thump = AudioClip.Create("CitadelLandThump", n, 1, rate, false);
            thump.SetData(d, 0);
            return thump;
        }

        /// <summary>
        /// The body of a step on hard, packed ground: a dull heel contact (a short low "tok" with a little damped,
        /// low-passed noise, nothing above ~1 kHz, so no grit) and a softer toe a moment later. Four variants.
        /// </summary>
        static AudioClip SolidStep()
        {
            if (solid == null)
            {
                solid = new AudioClip[4];
                const int rate = 44100; int n = (int)(rate * 0.24f);
                for (int v = 0; v < solid.Length; v++)
                {
                    var d = new float[n]; var rng = new System.Random(900 + v * 37);
                    float f0 = 150f + v * 12f, f1 = 82f + v * 6f, toeAt = 0.055f + v * 0.008f;
                    float lp1 = 0f, lp2 = 0f, peak = 1e-4f;
                    for (int i = 0; i < n; i++)
                    {
                        float t = i / (float)rate;
                        float w = (float)(rng.NextDouble() * 2 - 1);
                        lp1 += (w - lp1) * 0.12f; lp2 += (lp1 - lp2) * 0.12f;          // ~400-900 Hz and below
                        float heel = Mathf.Sin(2f * Mathf.PI * (f1 + (f0 - f1) * Mathf.Exp(-t * 60f)) * t) * Mathf.Exp(-t * 48f)
                                   + lp2 * 3.2f * Mathf.Exp(-t * 90f);
                        float tt = t - toeAt;
                        float toe = tt > 0f ? (Mathf.Sin(2f * Mathf.PI * (f0 * 1.25f) * tt) * 0.5f + lp2 * 2f) * Mathf.Exp(-tt * 85f) * 0.35f : 0f;
                        d[i] = (heel + toe) * Mathf.Clamp01(t / 0.0015f);
                        peak = Mathf.Max(peak, Mathf.Abs(d[i]));
                    }
                    for (int i = 0; i < n; i++) d[i] *= 0.85f / peak;
                    solid[v] = AudioClip.Create("CitadelSolidStep" + v, n, 1, rate, false);
                    solid[v].SetData(d, 0);
                }
            }
            return solid[Random.Range(0, solid.Length)];
        }

        static AudioClip ScrapeLoop()
        {
            if (scrapeLoop != null) return scrapeLoop;
            const int rate = 44100; int n = rate * 2;
            var d = new float[n]; var rng = new System.Random(733); float a = 0f, b = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float w = (float)(rng.NextDouble() * 2 - 1);
                a += (w - a) * 0.35f; b += (a - b) * 0.2f;
                // grit: small irregular bursts riding on the rub, looped seamlessly over 2 s
                float grit = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 7f * t) * Mathf.Sin(2f * Mathf.PI * 3f * t + 1.3f);
                d[i] = (a - b) * 1.8f * grit;
            }
            for (int i = 0; i < 2205; i++) { float f = i / 2205f; d[i] = d[i] * f + d[n - 2205 + i] * (1f - f); }
            scrapeLoop = AudioClip.Create("CitadelSlideScrape", n - 2205, 1, rate, false);
            var trimmed = new float[n - 2205];
            System.Array.Copy(d, trimmed, trimmed.Length);
            scrapeLoop.SetData(trimmed, 0);
            return scrapeLoop;
        }
    }
}

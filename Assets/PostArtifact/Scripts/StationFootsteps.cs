using Parkour.Player;
using UnityEngine;
using UnityEngine.Audio;
using Vanth.Threshold;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// The player's feet inside the Memory Station. It listens to the movement (it never changes it) and plays one step per stride
    /// really walked: concrete, or thin steel where the collider underfoot is marked hollow (SurfaceAcoustics, on the bridge and its
    /// stair). Damp floor and puddles add a wet layer on top of that, read from a map made from the very floor that is drawn.
    /// </summary>
    public class StationFootsteps : MonoBehaviour
    {
        public enum Ground { Concrete, Metal }

        public StationPlayer station;
        [Header("Clips (CC0 recordings and own synthesis: Assets/Audio/MemoryStation/CREDITS.md)")]
        public AudioClip[] concreteWalk = new AudioClip[0], concreteRun = new AudioClip[0], metal = new AudioClip[0], puddle = new AudioClip[0], damp = new AudioClip[0];
        [Tooltip("The shoe under a step, and under a landing, on steel. Kept apart so that changing the concrete never changes the bridge.")]
        public AudioClip[] shoe = new AudioClip[0], shoeLand = new AudioClip[0];
        [Header("Mix")]
        [Tooltip("Under a high ceiling / in corridors and rooms.")] public AudioMixerGroup hall, room;
        [Range(0, 1)] public float volume = 0.5f;
        [Range(0, 1)] public float crouchScale = 0.32f, walkScale = 0.66f, runScale = 1f;
        [Tooltip("Metres between footsteps.")] public float crouchStride = 1.5f, walkStride = 3.0f, runStride = 3.9f;
        [Header("Water (0 dry, about 0.5 damp, 1 puddle; red: the floor, green: the pit)")]
        public Texture2D wetMap; public Rect wetArea;

        /// <summary>For tests: steps per ground, steps with a wet layer, jumps, landings, and what was played last.</summary>
        public readonly int[] Played = new int[2];
        public int Damp, Puddles, Jumps, Lands; public Ground LastGround; public float LastWet, LastVolume, LastAt = -9f; public string LastClips = "";

        const float Open = 22000f;      // the filter lets everything through
        PlayerMovement move; AudioSource[] voices; AudioLowPassFilter[] filters; int next;
        float travelled, quietUntil, soles, water = 9f; Ground was; readonly int[] last = { -1, -1, -1, -1, -1, -1, -1 };

        void Awake()
        {
            voices = new AudioSource[8]; filters = new AudioLowPassFilter[voices.Length];
            for (int i = 0; i < voices.Length; i++)
            {
                var g = new GameObject("Step" + i); g.transform.SetParent(transform, false); var s = voices[i] = g.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Logarithmic; s.minDistance = 2f; s.maxDistance = 40f; s.dopplerLevel = 0f; s.spread = 40f;
                filters[i] = g.AddComponent<AudioLowPassFilter>();
            }
        }
        void OnDisable() { Listen(null); }

        void Listen(PlayerMovement to)
        {
            if (move == to) return;
            if (move) { move.Jumped -= OnJump; move.WallJumped -= OnJump; move.Landed -= OnLand; move.Teleported -= OnTeleport; }
            move = to; travelled = 0f; soles = 0f; water = 9f; quietUntil = Time.time + 0.2f;
            if (move) { move.Jumped += OnJump; move.WallJumped += OnJump; move.Landed += OnLand; move.Teleported += OnTeleport; }
        }

        void Update()
        {
            Listen(station && station.Here ? station.Player : null); if (!move) return;
            if (!move.IsGrounded) { travelled = walkStride * 0.55f; return; }       // the first step after a landing comes soon
            float speed = move.HorizontalSpeed; if (move.IsSliding || speed < 0.6f) { if (speed < 0.6f) travelled = Mathf.Min(travelled, walkStride * 0.4f); return; }
            travelled += speed * Time.deltaTime; water += speed * Time.deltaTime;
            bool crouch = move.IsCrouching, run = !crouch && move.IsRunning; float stride = crouch ? crouchStride : run ? runStride : walkStride;
            var ground = Under(); float wet = ground == Ground.Metal ? 0f : Wet(move.transform.position);
            if (wet > 0.75f) water = 0f; else if (water < 0.9f && ground == Ground.Concrete) wet = 1f;      // no puddle is small enough to slip between two steps
            // a new surface, or water, is heard as the foot reaches it and not a stride later
            bool reached = travelled > stride * 0.35f && ground != was || travelled > stride * 0.25f && wet > 0.75f && LastWet <= 0.75f;
            if (travelled < stride && !reached || Time.time < quietUntil || Time.time - LastAt < 0.14f) return;
            was = ground; travelled = reached ? 0f : Mathf.Min(travelled - stride, stride * 0.5f); if (wet > 0.75f) water = 9f;
            // slower and faster than the usual pace of that gait is quieter and louder
            float pace = Mathf.Clamp(speed / Mathf.Max(1f, crouch ? move.settings.crouchSpeed : run ? move.settings.sprintSpeed : move.settings.runSpeed), 0.45f, 1.1f);
            Step(ground, wet, (crouch ? crouchScale : run ? runScale : walkScale) * Mathf.Lerp(0.6f, 1f, pace), run, crouch);
        }

        void Step(Ground ground, float wet, float loud, bool run, bool crouch)
        {
            LastAt = Time.time; LastGround = ground; LastWet = wet; LastClips = ""; Played[(int)ground]++;
            float vol = LastVolume = volume * loud * Random.Range(0.86f, 1.06f), pitch = Random.Range(0.94f, 1.06f) * (crouch ? 0.95f : run ? 1.02f : 1f); var to = Space();
            if (ground == Ground.Metal)
            {
                // the thin deck: a light shoe, and the plate answering. Harder steps let more of its ring through
                Play(Pick(metal, 2), vol * 0.78f, pitch, to, run ? 7000f : 4200f);
                Play(Pick(shoe, 5), vol * 0.22f, pitch * 1.08f, to, 2600f); soles *= 0.5f; Wetness(soles * 0.6f, vol, pitch, to); return;
            }
            bool splash = wet > 0.75f;
            Play(run ? Pick(concreteRun, 1) : Pick(concreteWalk, 0), vol * (splash ? 0.75f : 1f), pitch, to, crouch ? 7000f : Open);
            if (splash) { Puddles++; Play(Pick(puddle, 3), vol * (run ? 0.62f : 0.5f), pitch * Random.Range(0.92f, 1.04f), to, Open); soles = 1f; return; }
            soles = Mathf.Max(wet * 1.4f, soles - 0.24f); Wetness(Mathf.Clamp01(soles), vol, pitch, to);      // wet soles dry in a few steps
        }

        void Wetness(float k, float vol, float pitch, AudioMixerGroup to) { if (k < 0.15f) return; Damp++; Play(Pick(damp, 4), vol * 0.42f * k, pitch * Random.Range(0.9f, 1.05f), to, Open); }

        void OnJump()
        {
            if (Time.time < quietUntil) return; Jumps++; travelled = 0f; var g = Under(); var to = Space();     // the push-off
            if (g == Ground.Metal) Play(Pick(shoe, 5), volume * 0.34f, Random.Range(1.08f, 1.16f), to, 5000f); else Play(Pick(concreteWalk, 0), volume * 0.34f, Random.Range(1.08f, 1.16f), to, Open);
            if (g == Ground.Metal) Play(Pick(metal, 2), volume * 0.36f, Random.Range(1f, 1.06f), to, 5000f);
            else if (Wet(move.transform.position) > 0.75f) Play(Pick(puddle, 3), volume * 0.3f, Random.Range(1f, 1.08f), to, Open);
        }

        void OnLand(float impact)
        {
            if (Time.time < quietUntil || impact < 2f) return; Lands++; travelled = 0f; LastAt = Time.time;
            float k = Mathf.InverseLerp(2f, 14f, impact), vol = volume * Mathf.Lerp(0.55f, 1.15f, k); var g = Under(); var to = Space(); LastGround = g; LastClips = "";
            // both feet, a moment apart
            if (g == Ground.Metal) { Play(Pick(shoeLand, 6), vol * 0.35f, Random.Range(0.84f, 0.9f), to, 6500f); Play(Pick(shoe, 5), vol * 0.2f, Random.Range(0.8f, 0.88f), to, 5000f, 0.04f); Play(Pick(metal, 2), vol, Random.Range(0.86f, 0.92f), to, 6500f); return; }
            Play(Pick(concreteRun, 1), vol, Random.Range(0.86f, 0.92f), to, Open); Play(Pick(concreteWalk, 0), vol * 0.6f, Random.Range(0.84f, 0.92f), to, Open, 0.04f);
            float wet = LastWet = Wet(move.transform.position); if (wet > 0.75f) { Puddles++; soles = 1f; Play(Pick(puddle, 3), vol * 0.7f, Random.Range(0.86f, 0.95f), to, Open); } else Wetness(wet * 1.4f, vol, 0.95f, to);
        }

        void OnTeleport() { quietUntil = Time.time + 0.4f; travelled = 0f; soles = 0f; water = 9f; foreach (var v in voices) v.Stop(); }

        public Ground Under() { var c = move ? move.GroundCollider : null; return c && c.TryGetComponent<SurfaceAcoustics>(out var a) && a.hollow ? Ground.Metal : Ground.Concrete; }

        public float Wet(Vector3 p)
        {
            if (!wetMap || !wetArea.Contains(new Vector2(p.x, p.z))) return 0f;
            var c = wetMap.GetPixelBilinear((p.x - wetArea.x) / wetArea.width, (p.z - wetArea.y) / wetArea.height); return p.y < -0.8f ? c.g : c.r;
        }

        /// <summary>Halls answer longer than corridors: the ceiling above decides.</summary>
        AudioMixerGroup Space() => Physics.Raycast(move.transform.position + Vector3.up * 1.7f, Vector3.up, out var hit, 12f, ~(1 << StationPlayer.LooseLayer), QueryTriggerInteraction.Ignore) && hit.distance < 3.4f ? room : hall;

        void Play(AudioClip clip, float vol, float pitch, AudioMixerGroup to, float cutoff, float delay = 0f)
        {
            if (!clip || vol < 0.004f) return;
            var s = voices[next]; filters[next].cutoffFrequency = cutoff; next = (next + 1) % voices.Length;
            s.transform.position = move.transform.position + Vector3.up * 0.1f; s.clip = clip; s.volume = Mathf.Clamp01(vol); s.pitch = pitch; s.outputAudioMixerGroup = to; LastClips += clip.name + " ";
            if (delay > 0f) s.PlayDelayed(delay); else s.Play();
        }

        AudioClip Pick(AudioClip[] set, int memory)
        {
            if (set == null || set.Length == 0) return null; int i = Random.Range(0, set.Length); if (i == last[memory] && set.Length > 1) i = (i + Random.Range(1, set.Length)) % set.Length; last[memory] = i; return set[i];     // never the same twice in a row
        }
    }
}

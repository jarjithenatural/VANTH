using Parkour.Player;
using UnityEngine;
using Vanth.Threshold;

namespace Vanth.District
{
    /// <summary>
    /// The player's feet in the district. It listens to the movement and never changes it. A map made from the very ground that is drawn tells grass and
    /// earth from road, and where the water stands; pavements, floors and steps are concrete, rubble is loose stones, the lift's floor is steel.
    /// </summary>
    public class DistrictFootsteps : MonoBehaviour
    {
        public enum Ground { Concrete, Road, Grass, Rubble, Metal }
        [Header("Clips (own work and CC0, see CREDITS.md beside each)")]
        public AudioClip[] walk = new AudioClip[0], run = new AudioClip[0], grassWalk = new AudioClip[0], grassRun = new AudioClip[0], stones = new AudioClip[0], puddle = new AudioClip[0], damp = new AudioClip[0], metal = new AudioClip[0], shoe = new AudioClip[0];
        [Range(0, 1)] public float volume = 0.42f; [Range(0, 1)] public float crouchScale = 0.32f, walkScale = 0.66f, runScale = 1f;
        [Tooltip("Metres between two steps.")] public float crouchStride = 1.5f, walkStride = 3.0f, runStride = 3.9f;
        [Tooltip("Red grass and earth, green water, blue rubble.")] public Texture2D map; public Vector4 mapBox;

        /// <summary>For tests.</summary>
        public readonly int[] Played = new int[5]; public int Puddles, Jumps, Lands; public Ground LastGround; public float LastWet, LastAt = -9f;

        PlayerMovement move; AudioSource[] voices; AudioLowPassFilter[] filters; int next; float travelled, quietUntil, soles; Ground was; readonly int[] last = new int[9];

        void Awake()
        {
            voices = new AudioSource[8]; filters = new AudioLowPassFilter[8]; for (int i = 0; i < 8; i++)
            {
                var g = new GameObject("Step" + i); g.transform.SetParent(transform, false); var s = voices[i] = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Logarithmic; s.minDistance = 2f; s.maxDistance = 40f; s.dopplerLevel = 0f; s.spread = 40f; filters[i] = g.AddComponent<AudioLowPassFilter>();
            }
        }
        void OnDisable() { Listen(null); }
        public void Listen(PlayerMovement to)
        {
            if (move == to) return; if (move) { move.Jumped -= OnJump; move.WallJumped -= OnJump; move.Landed -= OnLand; move.Teleported -= OnTeleport; }
            move = to; travelled = soles = 0f; quietUntil = Time.time + 0.3f; if (move) { move.Jumped += OnJump; move.WallJumped += OnJump; move.Landed += OnLand; move.Teleported += OnTeleport; }
        }

        void Update()
        {
            if (!move) return; if (!move.IsGrounded) { travelled = walkStride * 0.55f; return; } float speed = move.HorizontalSpeed; if (move.IsSliding || speed < 0.6f) { if (speed < 0.6f) travelled = Mathf.Min(travelled, walkStride * 0.4f); return; }
            travelled += speed * Time.deltaTime; bool crouch = move.IsCrouching, fast = !crouch && move.IsRunning; float stride = crouch ? crouchStride : fast ? runStride : walkStride; if (travelled < stride * 0.35f) return; var g = Under(out float wet);
            bool reached = g != was || wet > 0.75f && LastWet <= 0.75f; if (travelled < stride && !reached || Time.time < quietUntil || Time.time - LastAt < 0.14f) return; was = g; travelled = reached ? 0f : Mathf.Min(travelled - stride, stride * 0.5f);
            float pace = Mathf.Clamp(speed / Mathf.Max(1f, crouch ? move.settings.crouchSpeed : fast ? move.settings.sprintSpeed : move.settings.runSpeed), 0.45f, 1.1f);
            Step(g, wet, volume * (crouch ? crouchScale : fast ? runScale : walkScale) * Mathf.Lerp(0.6f, 1f, pace) * Random.Range(0.86f, 1.06f), Random.Range(0.94f, 1.06f) * (crouch ? 0.95f : fast ? 1.02f : 1f), fast); Played[(int)g]++;
        }

        void Step(Ground g, float wet, float v, float pitch, bool fast)
        {
            LastAt = Time.time; LastGround = g; LastWet = wet; bool splash = wet > 0.75f; if (splash) { Puddles++; Play(Pick(puddle, 5), v * 0.55f, pitch * Random.Range(0.92f, 1.04f), 20000f); v *= 0.7f; }
            switch (g)
            {
                case Ground.Metal: Play(Pick(metal, 7), v * 0.78f, pitch, fast ? 7000f : 4200f); Play(Pick(shoe, 8), v * 0.22f, pitch * 1.08f, 2600f); break;
                case Ground.Grass: Play(fast ? Pick(grassRun, 3) : Pick(grassWalk, 2), v * 1.05f, pitch, 20000f); break;
                case Ground.Rubble: Play(Pick(stones, 4), v * 0.8f, pitch, 9000f); Play(Pick(walk, 0), v * 0.35f, pitch * 0.92f, 3000f); break;
                case Ground.Road: Play(fast ? Pick(run, 1) : Pick(walk, 0), v * 0.9f, pitch * 0.96f, 8500f); Play(Pick(stones, 4), v * 0.11f, pitch * 1.12f, 6000f); break;       // grit on the asphalt
                default: Play(fast ? Pick(run, 1) : Pick(walk, 0), v, pitch, 20000f); break;
            }
            soles = splash ? 1f : Mathf.Max(wet * 0.9f, soles - 0.22f); if (!splash && soles > 0.15f && g != Ground.Metal) Play(Pick(damp, 6), v * 0.40f * soles, pitch * Random.Range(0.9f, 1.05f), 20000f);     // wet soles dry in a few steps
        }
        void OnJump() { if (Time.time < quietUntil) return; Jumps++; travelled = 0f; var g = Under(out float wet); Step(g, wet, volume * 0.36f, Random.Range(1.08f, 1.16f), false); }
        void OnLand(float impact) { if (Time.time < quietUntil || impact < 2f) return; Lands++; travelled = 0f; var g = Under(out float wet); float v = volume * Mathf.Lerp(0.6f, 1.2f, Mathf.InverseLerp(2f, 14f, impact)); Step(g, wet, v, Random.Range(0.84f, 0.92f), true); Step(g, 0f, v * 0.5f, Random.Range(0.84f, 0.92f), false); }
        void OnTeleport() { quietUntil = Time.time + 0.4f; travelled = soles = 0f; foreach (var v in voices) v.Stop(); }

        public Ground Under(out float wet)
        {
            wet = 0f; var c = move.GroundCollider; if (!c) return Ground.Concrete; if (c.TryGetComponent<SurfaceAcoustics>(out var a) && a.hollow) return Ground.Metal; var n = c.name; if (n == "Solid_LiftFloor") return Ground.Metal; if (n == "Solid_Rubble") return Ground.Rubble; if (n != "Ground_C" || !map) return Ground.Concrete;
            var p = move.transform.position; var k = map.GetPixelBilinear((p.x - mapBox.x) * mapBox.z, (p.z - mapBox.y) * mapBox.w); wet = k.g; return k.b > 0.5f ? Ground.Rubble : k.r > 0.5f ? Ground.Grass : Ground.Road;
        }
        void Play(AudioClip clip, float v, float pitch, float cut)
        {
            if (!clip || v < 0.004f) return; var s = voices[next]; filters[next].cutoffFrequency = cut; next = (next + 1) % voices.Length; s.transform.position = move.transform.position + Vector3.up * 0.1f; s.clip = clip; s.volume = Mathf.Clamp01(v); s.pitch = pitch; s.Play();
        }
        AudioClip Pick(AudioClip[] set, int memory) { if (set.Length == 0) return null; int i = Random.Range(0, set.Length); if (i == last[memory] && set.Length > 1) i = (i + Random.Range(1, set.Length)) % set.Length; last[memory] = i; return set[i]; }
    }
}

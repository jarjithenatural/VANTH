using System;
using UnityEngine;
using Parkour.Player;
using Random = UnityEngine.Random;

namespace Vanth.Health
{
    /// <summary>Footsteps in this building: the station's own recordings, shaped by what lies under the foot. The name of the collider says what it is.</summary>
    public class HealthFootsteps : MonoBehaviour
    {
        public enum Ground { Terrazzo, Lino, Carpet, Tile, Concrete, Metal, Rubble }
        public AudioClip[] walk = new AudioClip[0], run = new AudioClip[0], stones = new AudioClip[0], metal = new AudioClip[0], shoe = new AudioClip[0], damp = new AudioClip[0];
        [Range(0, 1)] public float volume = 0.40f; [Range(0, 1)] public float crouchScale = 0.30f, walkScale = 0.66f, runScale = 1f; [Tooltip("Metres between two steps.")] public float crouchStride = 1.0f, walkStride = 1.95f, runStride = 2.65f;
        [Tooltip("Boxes on the floor that are full of broken pieces (world).")] public Bounds[] rubble = new Bounds[0];
        public readonly int[] Played = new int[7]; public Ground LastGround { get; private set; }
        /// <summary>A foot has been set down.</summary>
        public event Action Stepped;
        PlayerMovement move; AudioSource[] voices; AudioLowPassFilter[] filters; int next; float travelled, quiet, lastAt = -9f; readonly int[] last = new int[6];
        void Awake() { voices = new AudioSource[8]; filters = new AudioLowPassFilter[8]; for (int i = 0; i < 8; i++) { var g = new GameObject("Step" + i); g.transform.SetParent(transform, false); var s = voices[i] = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Logarithmic; s.minDistance = 2f; s.maxDistance = 40f; s.dopplerLevel = 0f; s.spread = 40f; filters[i] = g.AddComponent<AudioLowPassFilter>(); } }
        void OnDisable() => Listen(null);
        public void Listen(PlayerMovement to) { if (move == to) return; if (move) { move.Jumped -= Jump; move.Landed -= Land; move.Teleported -= Far; } move = to; travelled = 0f; quiet = Time.time + 0.3f; if (move) { move.Jumped += Jump; move.Landed += Land; move.Teleported += Far; } }
        void Update()
        {
            if (!move) return; if (!move.IsGrounded) { travelled = walkStride * 0.55f; return; } float v = move.HorizontalSpeed; if (move.IsSliding || v < 0.5f) { if (v < 0.5f) travelled = Mathf.Min(travelled, walkStride * 0.4f); return; }
            travelled += v * Time.deltaTime; bool crouch = move.IsCrouching, fast = !crouch && move.IsRunning; float stride = crouch ? crouchStride : fast ? runStride : walkStride; if (travelled < stride || Time.time < quiet || Time.time - lastAt < 0.14f) return; travelled = Mathf.Min(travelled - stride, stride * 0.5f);
            var g = Under(); float pace = Mathf.Clamp(v / Mathf.Max(1f, crouch ? move.settings.crouchSpeed : fast ? move.settings.sprintSpeed : move.settings.runSpeed), 0.45f, 1.1f); Step(g, volume * (crouch ? crouchScale : fast ? runScale : walkScale) * Mathf.Lerp(0.6f, 1f, pace) * Random.Range(0.86f, 1.06f), Random.Range(0.94f, 1.05f) * (crouch ? 0.95f : 1f), fast); Played[(int)g]++; Stepped?.Invoke();
        }
        void Step(Ground g, float v, float pitch, bool fast)
        {
            lastAt = Time.time; LastGround = g; var foot = fast ? Pick(run, 1) : Pick(walk, 0);
            switch (g)
            {
                case Ground.Terrazzo: Play(foot, v, pitch * 1.03f, 20000f); Play(Pick(shoe, 4), v * 0.10f, pitch * 1.25f, 9000f); break;
                case Ground.Lino: Play(foot, v * 0.86f, pitch * 0.95f, 4200f); if (Random.value < 0.12f) Play(Pick(damp, 5), v * 0.12f, pitch * 1.3f, 9000f); break;
                case Ground.Carpet: Play(foot, v * 0.62f, pitch * 0.84f, 1100f); break;
                case Ground.Tile: Play(foot, v * 0.95f, pitch * 1.08f, 14000f); Play(Pick(shoe, 4), v * 0.08f, pitch * 1.4f, 8000f); break;
                case Ground.Metal: Play(Pick(metal, 3), v * 0.78f, pitch, fast ? 7000f : 4200f); Play(Pick(shoe, 4), v * 0.22f, pitch * 1.08f, 2600f); break;
                case Ground.Rubble: Play(Pick(stones, 2), v * 0.75f, pitch, 9000f); Play(foot, v * 0.5f, pitch * 0.92f, 3000f); break;
                default: Play(foot, v, pitch * 0.97f, 9000f); break;
            }
        }
        void Jump() { if (Time.time < quiet) return; travelled = 0f; Step(Under(), volume * 0.36f, Random.Range(1.08f, 1.16f), false); }
        void Land(float impact) { if (Time.time < quiet || impact < 2f) return; travelled = 0f; Step(Under(), volume * Mathf.Lerp(0.6f, 1.2f, Mathf.InverseLerp(2f, 12f, impact)), Random.Range(0.84f, 0.92f), true); }
        void Far() { quiet = Time.time + 0.4f; travelled = 0f; foreach (var v in voices) v.Stop(); }
        public Ground Under()
        {
            var p = move.transform.position; foreach (var b in rubble) if (b.Contains(p + Vector3.up * 0.1f)) return Ground.Rubble; var c = move.GroundCollider; string n = c ? c.name : "";
            return n.EndsWith("Terrazzo") ? Ground.Terrazzo : n.EndsWith("Lino") ? Ground.Lino : n.EndsWith("Carpet") ? Ground.Carpet : n.EndsWith("Tile") ? Ground.Tile : n.EndsWith("LiftFloor") || n.EndsWith("Metal") ? Ground.Metal : Ground.Concrete;
        }
        void Play(AudioClip clip, float v, float pitch, float cut) { if (!clip || v < 0.004f) return; var s = voices[next]; filters[next].cutoffFrequency = cut; next = (next + 1) % voices.Length; s.transform.position = move.transform.position + Vector3.up * 0.1f; s.clip = clip; s.volume = Mathf.Clamp01(v); s.pitch = pitch; s.Play(); }
        AudioClip Pick(AudioClip[] set, int memory) { if (set.Length == 0) return null; int i = Random.Range(0, set.Length); if (i == last[memory] && set.Length > 1) i = (i + Random.Range(1, set.Length)) % set.Length; last[memory] = i; return set[i]; }
    }
}

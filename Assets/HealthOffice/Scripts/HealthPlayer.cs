using UnityEngine;
using Parkour.Player;

namespace Vanth.Health
{
    /// <summary>
    /// How the player moves in this building, and only here: a slower walk and run, no wall jumps. It works on a copy of the movement settings,
    /// so every other stage keeps its own. Also tells how loud the player is.
    /// </summary>
    public class HealthPlayer : MonoBehaviour
    {
        [Tooltip("Metres per second.")] public float walk = 5.5f, run = 9f; public float jump = 0.75f, slideTop = 10.5f, acceleration = 9f, crouch = 2.4f;
        /// <summary>0 still or crouching, about 0.4 walking, 1 running or landing hard. Fades within a second.</summary>
        public float Noise { get; private set; }
        /// <summary>Metres gone since the scene began.</summary>
        public float Gone { get; private set; }
        PlayerMovement player; MovementSettings theirs, mine;

        public void Take(PlayerMovement p)
        {
            Leave(); if (!p || !p.settings) return; player = p; theirs = p.settings; mine = Instantiate(theirs); mine.name = theirs.name + " (Health Office)";
            mine.runSpeed = Mathf.Min(theirs.runSpeed, walk); mine.sprintSpeed = Mathf.Min(theirs.sprintSpeed, run); mine.crouchSpeed = Mathf.Min(theirs.crouchSpeed, crouch); mine.jumpHeight = Mathf.Min(theirs.jumpHeight, jump); mine.wallJumpEnabled = false; mine.stopSpeed = Mathf.Min(theirs.stopSpeed, 0.8f); // else a half tilted stick would not overcome the friction at these lower speeds
            mine.slideBoostMaxSpeed = Mathf.Min(theirs.slideBoostMaxSpeed, slideTop); mine.groundAcceleration = Mathf.Min(theirs.groundAcceleration, acceleration); p.settings = mine; p.Landed += Land;
        }
        void Land(float impact) { if (impact > 3f) Hear(Mathf.InverseLerp(2f, 8f, impact)); }
        /// <summary>Something the player did was heard.</summary>
        public void Hear(float how) => Noise = Mathf.Max(Noise, how);
        void Leave() { if (!mine) return; if (player) { player.Landed -= Land; if (player.settings == mine) player.settings = theirs; } Destroy(mine); mine = null; }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f || !player) return; float v = player.IsGrounded ? player.HorizontalSpeed : 0f; Gone += v * dt; float now = player.IsCrouching ? 0.05f * Mathf.Clamp01(v) : player.IsSliding ? 1f : v < 0.4f ? 0f : v < walk + 0.6f ? 0.4f * v / walk : 1f;
            Noise = Mathf.MoveTowards(Noise, now, dt * (now > Noise ? 6f : 0.9f));
        }
        void OnDisable() => Leave();
    }
}

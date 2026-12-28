using Parkour.Player;
using UnityEngine;

namespace Vanth.District
{
    /// <summary>
    /// How the player moves in the district: exactly as in the Memory Station (StationPlayer), so nothing changes in the hand during the
    /// ride. The player gets a copy of their settings; the original is never written to and is handed back when this scene goes.
    /// </summary>
    public class DistrictPlayer : MonoBehaviour
    {
        [Tooltip("Metres per second.")] public float walk = 9.2f;
        [Tooltip("Metres per second: double-tap W, as everywhere.")] public float run = 14.4f;
        public float jump = 0.9f, slideTop = 17.5f, acceleration = 11.5f;
        PlayerMovement player; MovementSettings theirs, mine;

        public void Take(PlayerMovement p)
        {
            Leave(); if (!p || !p.settings) return; player = p; theirs = p.settings; mine = Instantiate(theirs); mine.name = theirs.name + " (District)";
            mine.runSpeed = Mathf.Min(theirs.runSpeed, walk); mine.sprintSpeed = Mathf.Min(theirs.sprintSpeed, run); mine.jumpHeight = Mathf.Min(theirs.jumpHeight, jump); mine.wallJumpEnabled = false;
            mine.slideBoostMaxSpeed = Mathf.Min(theirs.slideBoostMaxSpeed, slideTop); mine.groundAcceleration = Mathf.Min(theirs.groundAcceleration, acceleration); p.settings = mine;
        }
        void Leave() { if (!mine) return; if (player && player.settings == mine) player.settings = theirs; Destroy(mine); mine = null; }
        // washing and dead grass give way to the player (DistrictCore.hlsl)
        static readonly int At = Shader.PropertyToID("_DisPlayer");
        void LateUpdate() { if (player) { var p = player.transform.position; Shader.SetGlobalVector(At, new Vector4(p.x, p.y, p.z, 1f)); } }
        void OnDisable() { Leave(); Shader.SetGlobalVector(At, Vector4.zero); }
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Parkour.Player;
using Vanth.Health;

namespace Vanth.TheDouble
{
    /// <summary>The hand test is a scene of its own. It gives the player the walk and the footsteps of the facility and writes nothing: no save, no messages, no items.</summary>
    public class HandTestStage : MonoBehaviour
    {
        public int cameraRenderer = 4;
        public PlayerMovement Player { get; private set; }
        IEnumerator Start()
        {
            Player = FindAnyObjectByType<PlayerMovement>(); if (!Player) yield break; var feel = GetComponent<HealthPlayer>(); if (feel) feel.Take(Player); var feet = GetComponentInChildren<HealthFootsteps>(); if (feet) feet.Listen(Player);
            var cam = Player.GetComponentInChildren<Camera>(true); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.farClipPlane = 60f; var look = cam.GetUniversalAdditionalCameraData(); look.SetRenderer(cameraRenderer); look.renderPostProcessing = true;
        }
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Parkour.Player;
using Vanth.Health;

namespace Vanth.Facility
{
    /// <summary>
    /// A room of the research facility that is played on its own: gives the player the walk of the building, footsteps and eyes for a dark room.
    /// It writes nothing: no save, no messages, no items.
    /// </summary>
    public class FacilityStage : MonoBehaviour
    {
        public int cameraRenderer = 4; public float far = 60f;
        public PlayerMovement Player { get; private set; }
        /// <summary>
        /// The light of this room is baked, contact shadows included. The station's renderer lays its screen shading over that a second time: corners get
        /// black and grainy. The renderer is shared with other levels, so it is not changed: the shading rests while this room is played. Returns what it was.
        /// </summary>
        public static bool Shading(int renderer, bool on)
        {
            bool was = on; if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a) || renderer >= a.rendererDataList.Length) return was;
            foreach (var f in a.rendererDataList[renderer].rendererFeatures) if (f is ScreenSpaceAmbientOcclusion) { was = f.isActive; f.SetActive(on); } return was;
        }
        bool shaded; void OnEnable() => shaded = Shading(cameraRenderer, false);
        void OnDisable() { if (shaded) Shading(cameraRenderer, true); }
        IEnumerator Start()
        {
            Player = FindAnyObjectByType<PlayerMovement>(); if (!Player) yield break;
            var feel = GetComponent<HealthPlayer>(); if (feel) feel.Take(Player); var feet = GetComponentInChildren<HealthFootsteps>(); if (feet) feet.Listen(Player);
            var cam = Player.GetComponentInChildren<Camera>(true); if (!cam) yield break; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.farClipPlane = far; var look = cam.GetUniversalAdditionalCameraData(); look.SetRenderer(cameraRenderer); look.renderPostProcessing = true;
        }
    }
}

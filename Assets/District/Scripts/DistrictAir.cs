using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Vanth.District
{
    /// <summary>
    /// What the district's shaders need to know about the place: how high the ground lies, where the entrance hall is, which camera has a
    /// depth picture. It also sharpens the sun's shadow while the player is here. The pipeline asset belongs to all levels: its values are
    /// remembered and given back when this scene goes, and nothing is ever written to the file.
    /// </summary>
    [ExecuteAlways]
    public class DistrictAir : MonoBehaviour
    {
        [Tooltip("World height of the ground.")] public Texture2D floor;
        [Tooltip("Corner x, z; one over the size x, z.")] public Vector4 floorBox;
        [Tooltip("Entrance hall and stairs: mirrors there show the room, not the sky.")] public Bounds hall;
        [Header("The sun's shadow")] public float shadowDistance = 170f;
        public Vector3 cascades = new Vector3(0.065f, 0.19f, 0.46f);
        public float cascadeBorder = 0.12f;

        static readonly int Floor = Shader.PropertyToID("_DisFloor"), Box = Shader.PropertyToID("_DisFloorBox"), Near = Shader.PropertyToID("_DisContact"), RoomA = Shader.PropertyToID("_DisRoomA"), RoomB = Shader.PropertyToID("_DisRoomB");
        UniversalRenderPipelineAsset asset; float distance, border; Vector3 split;

        void OnEnable()
        {
            Hand(); RenderPipelineManager.beginCameraRendering += Begin;
        }
        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begin; Sharpen(false); Shader.SetGlobalVector(Box, Vector4.zero); Shader.SetGlobalVector(RoomA, Vector4.zero); Shader.SetGlobalVector(RoomB, Vector4.zero); Shader.SetGlobalFloat(Near, 0f);
        }
        /// <summary>The short walk through the depth picture can be switched off to compare.</summary>
        public static bool NearShadows = true;
        /// Before every picture: a global texture does not survive Unity clearing out its memory between two levels.
        void Hand() { if (floor) Shader.SetGlobalTexture(Floor, floor); Shader.SetGlobalVector(Box, floor ? floorBox : Vector4.zero); Shader.SetGlobalVector(RoomA, hall.min); Shader.SetGlobalVector(RoomB, hall.max); }
        void Begin(ScriptableRenderContext _, Camera c) { Hand(); Shader.SetGlobalFloat(Near, NearShadows && c.cameraType == CameraType.Game ? 1f : 0f); }

        /// <summary>The shadow map looks 170 m far here instead of 300 and is laid closer round the player. Off gives the asset its own values back. Its size stays: changing that while pictures are drawn brings the graphics device down.</summary>
        public void Sharpen(bool on)
        {
            if (on == asset) return;
            if (on)
            {
                asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (!asset) return;
                distance = asset.shadowDistance; split = asset.cascade4Split; border = asset.cascadeBorder;
                asset.shadowDistance = shadowDistance; asset.cascade4Split = cascades; asset.cascadeBorder = cascadeBorder;
            }
            else { asset.shadowDistance = distance; asset.cascade4Split = split; asset.cascadeBorder = border; asset = null; }
        }
        void OnApplicationQuit() => Sharpen(false);
    }
}

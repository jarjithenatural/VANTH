using UnityEngine;

namespace Vanth.Threshold
{
    // Light-only: placed by VANTH/Apply Threshold Visual Upgrade; nothing here is read by the stalker, the hiding rules or the sound.
    /// <summary>The player's ember throws soft shadows down here, so the piers' shadows swing as you pass (L2).
    /// Set at scene start on the scene's own instance: the shared player prefab is not touched.</summary>
    public class EmberShadow : MonoBehaviour
    {
        public LightShadows shadows = LightShadows.Soft;
        public UnityEngine.Rendering.LightShadowResolution resolution = UnityEngine.Rendering.LightShadowResolution.Low;
        public float nearPlane = 0.2f, strength = 0.85f;

        void Start()
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (l == null || l.name != "EmberLight") continue;
                l.shadows = shadows; l.shadowResolution = resolution;
                l.shadowNearPlane = nearPlane; l.shadowStrength = strength;
                l.shadowBias = 0.06f; l.shadowNormalBias = 0.6f;
            }
        }
    }
}

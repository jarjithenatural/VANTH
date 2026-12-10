using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// The room reflection probes are baked with the Citadel at rest. When CitadelStage dims the light (the
    /// revelation, the descent), it lowers the ambient colours; this scales the probes' intensity by the same ratio so
    /// the reflections darken with the rooms instead of glowing.
    /// </summary>
    public class CitadelProbeDimmer : MonoBehaviour
    {
        ReflectionProbe[] probes;
        float baseAmbient = -1f;

        void Start()
        {
            probes = GetComponentsInChildren<ReflectionProbe>(true);
            baseAmbient = Lum();
        }

        static float Lum() => RenderSettings.ambientSkyColor.grayscale + RenderSettings.ambientEquatorColor.grayscale;

        void LateUpdate()
        {
            if (probes == null || baseAmbient <= 1e-4f) return;
            float k = Mathf.Clamp(Lum() / baseAmbient, 0f, 1.5f);
            foreach (var p in probes) if (p) p.intensity = k;
        }
    }
}

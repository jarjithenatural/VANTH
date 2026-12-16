using UnityEngine;

namespace Vanth.Threshold
{
    // Light-only: placed by VANTH/Apply Threshold Visual Upgrade; nothing here is read by the stalker, the hiding rules or the sound.
    /// <summary>Room 380 has clean air: the maze fog thins to nothing as you go through its door and comes back as you
    /// leave (F15), over the same 1.5 m its grade blends in.</summary>
    public class ClearAirZone : MonoBehaviour
    {
        public Vector3 size = new Vector3(9f, 3.4f, 20f);
        public float blend = 1.5f, fogInside = 0f;
        float fogOutside = -1f;
        Transform cam;

        void Start() { fogOutside = RenderSettings.fogDensity; }

        void LateUpdate()
        {
            if (fogOutside < 0f) return;
            if (!cam) { var c = Camera.main; if (!c) return; cam = c.transform; }
            Vector3 p = transform.InverseTransformPoint(cam.position), h = size * 0.5f;
            // distance outside the box (0 inside), blended over `blend` metres
            float dx = Mathf.Max(0f, Mathf.Abs(p.x) - h.x), dy = Mathf.Max(0f, Mathf.Abs(p.y) - h.y), dz = Mathf.Max(0f, Mathf.Abs(p.z) - h.z);
            float k = 1f - Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy + dz * dz) / Mathf.Max(0.01f, blend));
            RenderSettings.fogDensity = Mathf.Lerp(fogOutside, fogInside, k);
        }

        void OnDisable() { if (fogOutside >= 0f) RenderSettings.fogDensity = fogOutside; }
    }
}

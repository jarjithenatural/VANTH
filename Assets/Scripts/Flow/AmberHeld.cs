using UnityEngine;
using Vanth.Relay;

namespace Vanth.Flow
{
    /// <summary>
    /// The amber light the soul holds: a small glowing shard carried low in the right of view, with a soft
    /// halo and the point light that warms nearby stone. It is the one warm thing in a cold world.
    /// Its brightness follows the light that is left; when it runs low it gutters.
    /// Reveal (0..1) is driven by GameFlow: dark in the menu, ignited during the introduction.
    /// </summary>
    public class AmberHeld : MonoBehaviour
    {
        public RelayRun relay;
        [Tooltip("Unlit material whose _BaseColor is HDR (V_Ember).")]
        public Material coreMaterial;
        [Tooltip("Additive transparent unlit material (V_LightColumn).")]
        public Material haloMaterial;
        public Light pointLight;
        [ColorUsage(false, true)] public Color amber = new Color(1f, 0.52f, 0.16f);

        [Range(0, 1)] public float reveal = 1f;
        /// <summary>Optional: where the light that is left comes from when there is no relay (the Citadel).</summary>
        public System.Func<float> fractionSource;

        Transform core, halo;
        Renderer coreR, haloR;
        MaterialPropertyBlock block;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        Texture2D haloTex;
        float baseLightIntensity = -1f;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            core = new GameObject("AmberCore").transform;
            core.SetParent(transform, false);
            core.localScale = new Vector3(0.016f, 0.03f, 0.016f);
            core.gameObject.AddComponent<MeshFilter>().sharedMesh = Octahedron();
            coreR = core.gameObject.AddComponent<MeshRenderer>();
            coreR.sharedMaterial = coreMaterial;
            coreR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            coreR.receiveShadows = false;

            halo = new GameObject("AmberHalo").transform;
            halo.SetParent(transform, false);
            halo.localScale = Vector3.one * 0.16f;
            halo.gameObject.AddComponent<MeshFilter>().sharedMesh = Quad();
            haloR = halo.gameObject.AddComponent<MeshRenderer>();
            haloR.sharedMaterial = haloMaterial;
            haloR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            haloR.receiveShadows = false;
            haloTex = RadialTexture(64);
        }

        void OnDestroy() { if (haloTex != null) Destroy(haloTex); }

        void LateUpdate()
        {
            float f = relay != null && relay.isActiveAndEnabled && relay.LegTimes != null ? (relay.Finished ? 1f : relay.EmberFraction) : fractionSource != null ? Mathf.Clamp01(fractionSource()) : 1f;
            float t = Time.time;
            float flicker = 0.88f + 0.12f * Mathf.PerlinNoise(t * 5f, 0.7f);
            if (f < 0.2f) flicker *= 0.5f + 0.5f * Mathf.PerlinNoise(t * 21f, 2.3f); // guttering
            float life = Mathf.Lerp(0.35f, 1f, f) * flicker * reveal;

            core.localRotation = Quaternion.Euler(12f, t * 24f, 0f);
            float breathe = 1f + 0.05f * Mathf.Sin(t * 1.7f);
            core.localScale = new Vector3(0.016f, 0.03f, 0.016f) * Mathf.Lerp(0.6f, 1f, reveal) * breathe;
            coreR.enabled = reveal > 0.01f;
            haloR.enabled = reveal > 0.01f;

            coreR.GetPropertyBlock(block);
            block.SetColor(BaseColor, amber * (0.6f + 5.5f * life));
            coreR.SetPropertyBlock(block);

            // The halo always faces the camera it is carried by.
            var cam = Camera.current != null ? Camera.current : Camera.main;
            if (cam != null) halo.rotation = Quaternion.LookRotation(halo.position - cam.transform.position, cam.transform.up);
            halo.localScale = Vector3.one * (0.12f + 0.07f * life);
            haloR.GetPropertyBlock(block);
            block.SetTexture(BaseMap, haloTex);
            block.SetColor(BaseColor, new Color(amber.r, amber.g, amber.b, 1f) * (0.55f * life));
            haloR.SetPropertyBlock(block);

            if (pointLight != null)
            {
                if (baseLightIntensity < 0f) baseLightIntensity = pointLight.intensity;
                // RelayRun drives the light during play; here it only fades it in with the reveal.
                if (relay == null || !relay.isActiveAndEnabled) pointLight.intensity = 2.4f * reveal * flicker;
                pointLight.enabled = reveal > 0.01f;
            }
        }

        static Mesh Octahedron()
        {
            var m = new Mesh { name = "AmberShard" };
            Vector3[] p = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            int[] faces = { 0, 4, 3, 0, 3, 5, 0, 5, 2, 0, 2, 4, 1, 3, 4, 1, 5, 3, 1, 2, 5, 1, 4, 2 };
            var v = new Vector3[faces.Length];
            var tris = new int[faces.Length];
            for (int i = 0; i < faces.Length; i++) { v[i] = p[faces[i]]; tris[i] = i; }
            m.vertices = v; m.triangles = tris;
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Mesh Quad()
        {
            var m = new Mesh { name = "AmberHalo" };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 }; // both sides
            m.RecalculateBounds();
            return m;
        }

        static Texture2D RadialTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "AmberHaloTex" };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f);
                    px[y * size + x] = new Color(a, a, a, a);
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
    }
}

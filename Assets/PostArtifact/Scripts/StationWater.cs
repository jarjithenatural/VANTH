using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// The water in the sump under the bridge. Its shader does the looking; this gives it what it cannot know: a mirror picture of the
    /// hall, the baked light above it, and rings from falling drops and from the legs of a player who stands in it. Only for the eye:
    /// it holds nobody up, slows nobody down and makes no sound.
    /// The mirror camera stands at the eye's mirror image and looks straight up through the outline of the water, so its picture
    /// lies on the water like a decal and holds nothing from below the surface. It only works while the water can be seen.
    /// </summary>
    [DefaultExecutionOrder(5000)]
    public class StationWater : MonoBehaviour
    {
        [Tooltip("x0, x1, z0, z1 of the basin. The object's own height is the water line.")] public Vector4 basin;
        [Tooltip("From where the water can be seen at all.")] public Bounds seenFrom;
        [Tooltip("x, z, radius of what stands in the water.")] public Vector4[] posts = new Vector4[0];
        [Tooltip("Where drops fall: x, z, and the shortest and longest wait in seconds.")] public Vector4[] drips = new Vector4[0];
        public Vector2Int picture = new Vector2Int(1536, 384);
        public int rendererIndex = 4;

        /// <summary>For tests: is the mirror picture being made, and how many rings there have been.</summary>
        public bool Mirroring => mirror && mirror.enabled;
        public int Rings { get; private set; }

        const int Count = 8;
        readonly Vector4[] rings = new Vector4[Count], stand = new Vector4[Count], light = new Vector4[12]; readonly Plane[] planes = new Plane[6];
        float[] next; int slot; Camera mirror, eye; RenderTexture rt; Renderer body; MaterialPropertyBlock block; Vector3 lastStep; bool lit;
        static readonly int RingsId = Shader.PropertyToID("_Rings"), PostsId = Shader.PropertyToID("_Posts"), LightId = Shader.PropertyToID("_Light"), MirrorId = Shader.PropertyToID("_Mirror"), OnId = Shader.PropertyToID("_MirrorOn");

        float Line => transform.position.y;

        void OnEnable() { next = new float[drips.Length]; for (int i = 0; i < next.Length; i++) next[i] = Random.Range(0f, drips[i].w); LightProbes.tetrahedralizationCompleted += Relight; }
        void OnDisable() { LightProbes.tetrahedralizationCompleted -= Relight; Drop(); }
        void Relight() { lit = false; }

        void Drop()
        {
            if (mirror) { mirror.targetTexture = null; if (Application.isPlaying) Destroy(mirror.gameObject); else DestroyImmediate(mirror.gameObject); mirror = null; }
            if (rt) { rt.Release(); if (Application.isPlaying) Destroy(rt); else DestroyImmediate(rt); rt = null; }
            if (body) { body.SetPropertyBlock(null); }
        }

        void LateUpdate()
        {
            if (!eye || !eye.isActiveAndEnabled) eye = Camera.main;
            bool seen = eye && seenFrom.Contains(eye.transform.position) && eye.transform.position.y > Line + 0.05f;
            if (seen) { GeometryUtility.CalculateFrustumPlanes(eye, planes); seen = GeometryUtility.TestPlanesAABB(planes, new Bounds(new Vector3((basin.x + basin.y) / 2, Line, (basin.z + basin.w) / 2), new Vector3(basin.y - basin.x, 0.05f, basin.w - basin.z))); }
            if (!seen) { if (mirror) mirror.enabled = false; return; }
            for (int i = 0; i < Count; i++) if (rings[i].w > 0f) { rings[i].z += Time.deltaTime; if (rings[i].z > 4.5f) rings[i].w = 0f; }
            for (int i = 0; i < next.Length; i++) if ((next[i] -= Time.deltaTime) <= 0f) { next[i] = Random.Range(drips[i].z, drips[i].w); Ring(drips[i].x + Random.Range(-0.015f, 0.015f), drips[i].y + Random.Range(-0.01f, 0.01f), Random.Range(0.7f, 1f)); }
            Wade(); Aim(eye); mirror.enabled = true; Give();
        }

        /// <summary>Rings from the legs: one for every bit of way, stronger when faster.</summary>
        void Wade()
        {
            var p = StationPlayer.Instance ? StationPlayer.Instance.Player : null; if (!p) return; var at = p.transform.position;
            if (at.y > Line - 0.03f || at.x < basin.x || at.x > basin.y || at.z < basin.z || at.z > basin.w) { lastStep = at; return; }
            var way = at - lastStep; way.y = 0f; if (way.magnitude < 0.32f) return; lastStep = at; var v = p.Velocity; v.y = 0f; Ring(at.x, at.z, Mathf.Clamp(0.5f + v.magnitude * 0.16f, 0.6f, 1.7f));
        }

        public void Ring(float x, float z, float strength) { rings[slot] = new Vector4(x, z, 0f, strength); slot = (slot + 1) % Count; Rings++; }

        /// <summary>For pictures taken in the editor: makes the mirror picture for this camera now.</summary>
        public void RenderFor(Camera cam) { if (cam.transform.position.y < Line + 0.05f) return; Aim(cam); mirror.enabled = false; mirror.Render(); Give(); }

        void Aim(Camera cam)
        {
            if (!mirror)
            {
                rt = new RenderTexture(picture.x, picture.y, 24, UnityEngine.Experimental.Rendering.GraphicsFormat.B10G11R11_UFloatPack32) { name = "Water mirror", useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave };
                mirror = new GameObject("Water mirror") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>(); mirror.enabled = false; mirror.targetTexture = rt; mirror.useOcclusionCulling = false; mirror.allowMSAA = false; mirror.clearFlags = CameraClearFlags.SolidColor; mirror.backgroundColor = Color.black; mirror.depth = -50f;
                var a = mirror.GetUniversalAdditionalCameraData(); a.SetRenderer(rendererIndex); a.renderPostProcessing = false; a.renderShadows = false; a.antialiasing = AntialiasingMode.None; a.requiresColorOption = CameraOverrideOption.Off; a.requiresDepthOption = CameraOverrideOption.Off;
            }
            // the window it looks through is the water itself: near plane = surface
            var e = cam.transform.position; float h = e.y - Line, near = h + 0.003f, far = near + 26f; mirror.cullingMask = cam.cullingMask;
            mirror.transform.SetPositionAndRotation(new Vector3(e.x, Line - h, e.z), Quaternion.LookRotation(Vector3.up, Vector3.forward)); mirror.nearClipPlane = near; mirror.farClipPlane = far;
            mirror.projectionMatrix = Matrix4x4.Frustum(e.x - basin.y, e.x - basin.x, basin.z - e.z, basin.w - e.z, near, far);
        }

        void Give()
        {
            if (!body) body = GetComponent<Renderer>(); if (block == null) block = new MaterialPropertyBlock();
            if (!lit)
            {
                lit = true; var up = new[] { Vector3.up }; var c = new Color[1];
                for (int i = 0; i < light.Length; i++) { LightProbes.GetInterpolatedProbe(new Vector3(Mathf.Lerp(basin.x + 0.3f, basin.y - 0.3f, i / 11f), Line + 0.25f, (basin.z + basin.w) / 2), null, out SphericalHarmonicsL2 sh); sh.Evaluate(up, c); light[i] = new Vector4(Mathf.Max(0, c[0].r), Mathf.Max(0, c[0].g), Mathf.Max(0, c[0].b), 1f); }
                for (int i = 0; i < Count; i++) stand[i] = i < posts.Length ? posts[i] : Vector4.zero;
            }
            block.SetVectorArray(RingsId, rings); block.SetVectorArray(PostsId, stand); block.SetVectorArray(LightId, light); block.SetTexture(MirrorId, rt); block.SetFloat(OnId, 1f); body.SetPropertyBlock(block);
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Vanth.Environment
{
    /// <summary>
    /// Volumetric atmosphere for the outdoor world (URP has no volumetric fog of its own).
    /// A full-screen pass, after the opaque world and before the clouds and other transparents, marches each view ray
    /// through an exponential height fog and samples the sun's shadow map along the way: air in the open is lit by the
    /// sun, air in the shadow of a tower is not, so shafts of light fall between the structures. The light it adds and
    /// the light it absorbs are energy-balanced, and the scene's ordinary distance fog still applies on top.
    /// Runs on PC_Renderer_Outdoor (shader Hidden/VANTH/OutdoorAtmosphere) and, with its own settings and shader
    /// (Hidden/VANTH/CitadelAtmosphere, which also catches the lamps), on PC_Renderer_Citadel.
    /// </summary>
    public class VanthAtmosphereFeature : ScriptableRendererFeature
    {
        [System.Serializable]
        public class Settings
        {
            [Range(8, 64)] public int steps = 24;
            [Tooltip("How far each ray is marched (m). Sky pixels march this far too, so shafts cross the sky.")]
            public float maxDistance = 260f;
            [Tooltip("Extinction per metre at the base height.")]
            public float density = 0.00045f;
            [Tooltip("World height (m) at which the density is the value above; thicker below, thinner above.")]
            public float baseHeight = 150f;
            [Tooltip("Metres over which the density falls by e.")]
            public float falloff = 240f;
            [Tooltip("Skylight scattered by the air, as a fraction of the live fog colour (in shadow and out).")]
            public float ambientScale = 0.8f;
            [Tooltip("Scene fog density at which the density above applies; the air thickens and thins with the live fog.")]
            public float referenceFog = 0.00085f;
            [Tooltip("Strength of the sunlight scattered by the air.")]
            public float sunStrength = 0.22f;
            [Range(0f, 0.9f)] public float anisotropy = 0.55f;
            [Tooltip("Light of point lamps scattered by the air (Citadel shader only; the outdoor shader ignores it).")]
            public float pointStrength = 0f;
        }

        public Settings settings = new Settings();
        [SerializeField] Shader shader;

        Material material;
        AtmospherePass pass;

        public override void Create()
        {
            if (shader == null) shader = Shader.Find("Hidden/VANTH/OutdoorAtmosphere");
            if (shader != null && material == null) material = CoreUtils.CreateEngineMaterial(shader);
            pass = new AtmospherePass { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (material == null || pass == null) return;
            var type = renderingData.cameraData.cameraType;
            if (type != CameraType.Game && type != CameraType.SceneView) return;
            pass.Setup(material, settings);
            pass.ConfigureInput(ScriptableRenderPassInput.Depth);
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

        class AtmospherePass : ScriptableRenderPass
        {
            static readonly int Steps = Shader.PropertyToID("_AtmoSteps"), MaxDist = Shader.PropertyToID("_AtmoMaxDistance"),
                Density = Shader.PropertyToID("_AtmoDensity"), Base = Shader.PropertyToID("_AtmoBaseHeight"),
                Falloff = Shader.PropertyToID("_AtmoFalloff"), AmbientScale = Shader.PropertyToID("_AtmoAmbientScale"), FogScale = Shader.PropertyToID("_AtmoFogScale"),
                Sun = Shader.PropertyToID("_AtmoSunStrength"), Aniso = Shader.PropertyToID("_AtmoAnisotropy"),
                Points = Shader.PropertyToID("_AtmoPointStrength"), LampPos = Shader.PropertyToID("_AtmoLampPos"),
                LampCol = Shader.PropertyToID("_AtmoLampCol"), LampCount = Shader.PropertyToID("_AtmoLampCount");
            const int MaxLamps = 64;
            readonly Vector4[] lampPos = new Vector4[MaxLamps], lampCol = new Vector4[MaxLamps];

            Material material;
            Settings settings;

            public AtmospherePass() { requiresIntermediateTexture = true; }

            public void Setup(Material m, Settings s)
            {
                material = m; settings = s;
                m.SetFloat(Steps, s.steps);
                m.SetFloat(MaxDist, s.maxDistance);
                m.SetFloat(Density, s.density);
                m.SetFloat(Base, s.baseHeight);
                m.SetFloat(Falloff, Mathf.Max(1f, s.falloff));
                m.SetFloat(AmbientScale, s.ambientScale);
                m.SetFloat(FogScale, RenderSettings.fog ? RenderSettings.fogDensity / Mathf.Max(1e-6f, s.referenceFog) : 0f);
                m.SetFloat(Sun, s.sunStrength);
                m.SetFloat(Aniso, s.anisotropy);
                m.SetFloat(Points, s.pointStrength);
            }

            /// <summary>The visible point and spot lamps near the camera, for the closed-form lamp scattering.</summary>
            void UploadLamps(ContextContainer frameData)
            {
                int n = 0;
                if (settings != null && settings.pointStrength > 0f)
                {
                    var lights = frameData.Get<UniversalLightData>().visibleLights;
                    Vector3 cam = frameData.Get<UniversalCameraData>().worldSpaceCameraPos;
                    for (int i = 0; i < lights.Length && n < MaxLamps; i++)
                    {
                        var v = lights[i];
                        if (v.lightType != LightType.Point && v.lightType != LightType.Spot) continue;
                        Color c = v.finalColor;
                        if (c.maxColorComponent <= 1e-3f) continue;
                        Vector3 p = v.localToWorldMatrix.GetColumn(3);
                        if ((p - cam).magnitude - v.range > settings.maxDistance) continue;
                        lampPos[n] = new Vector4(p.x, p.y, p.z, v.range);
                        // a lamp carried by the player (or right beside the eye) would fill the view with glare: its air glow
                        // fades in only from a few metres away, as it would to an eye adapted to it
                        float near = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2f, 9f, (p - cam).magnitude));
                        lampCol[n] = new Vector4(c.r * near, c.g * near, c.b * near, 0f);
                        n++;
                    }
                }
                material.SetFloat(LampCount, n);
                if (n > 0) { material.SetVectorArray(LampPos, lampPos); material.SetVectorArray(LampCol, lampCol); }
            }

            class PassData { public Material material; }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var res = frameData.Get<UniversalResourceData>();
                if (res.isActiveTargetBackBuffer || !res.cameraDepthTexture.IsValid()) return;
                UploadLamps(frameData);
                using (var builder = renderGraph.AddRasterRenderPass<PassData>("VANTH Atmosphere", out var data))
                {
                    data.material = material;
                    builder.UseTexture(res.cameraDepthTexture);
                    if (res.mainShadowsTexture.IsValid()) builder.UseTexture(res.mainShadowsTexture);
                    builder.SetRenderAttachment(res.activeColorTexture, 0, AccessFlags.ReadWrite);
                    builder.SetRenderFunc(static (PassData d, RasterGraphContext ctx) =>
                        ctx.cmd.DrawProcedural(Matrix4x4.identity, d.material, 0, MeshTopology.Triangles, 3));
                }
            }
        }
    }
}

// VANTH - volumetric atmosphere for the outdoor world (driven by Vanth.Environment.VanthAtmosphereFeature).
// Marches each view ray through exponential height fog, sampling the sun's cascaded shadow map: sunlit air scatters
// light toward the eye (Henyey-Greenstein, forward-peaked), shadowed air only scatters the skylight. The result is
// blended over the opaque scene as  scene * transmittance + in-scattered light.
Shader "Hidden/VANTH/OutdoorAtmosphere"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Atmosphere"
            ZTest Always ZWrite Off Cull Off
            Blend One SrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            float _AtmoSteps, _AtmoMaxDistance, _AtmoDensity, _AtmoBaseHeight, _AtmoFalloff, _AtmoSunStrength, _AtmoAnisotropy;
            float _AtmoAmbientScale, _AtmoFogScale;

            struct V { float4 positionCS : SV_POSITION; };
            V Vert(uint id : SV_VertexID) { V o; o.positionCS = GetFullScreenTriangleVertexPosition(id); return o; }

            float HG(float c, float g) { float g2 = g * g; return (1.0 - g2) / (4.0 * PI * pow(max(1.0 + g2 - 2.0 * g * c, 1e-4), 1.5)); }

            // Shadow at a world point; beyond the shadow distance the air counts as lit (as the surfaces do).
            float SunShadow(float3 p)
            {
            #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE) || defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                float4 sc = TransformWorldToShadowCoord(p);
                ShadowSamplingData sd = GetMainLightShadowSamplingData();
                half4 sp = GetMainLightShadowParams();
                half att = SampleShadowmap(TEXTURE2D_ARGS(_MainLightShadowmapTexture, sampler_LinearClampCompare), sc, sd, sp, false);
                half fade = GetMainLightShadowFade(p);
                return lerp(att, 1.0, fade);
            #else
                return 1.0;
            #endif
            }

            half4 Frag(V input) : SV_Target
            {
                float2 uv = input.positionCS.xy / _ScaledScreenParams.xy;
                float raw = SampleSceneDepth(uv);
            #if UNITY_REVERSED_Z
                bool sky = raw <= 1e-6;
            #else
                bool sky = raw >= 1.0 - 1e-6; raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
            #endif
                float3 cam = GetCameraPositionWS();
                float3 hit = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
                float3 dir = hit - cam; float dist = length(dir); dir /= max(dist, 1e-4);
                dist = sky ? _AtmoMaxDistance : min(dist, _AtmoMaxDistance);

                Light sun = GetMainLight();
                float phase = lerp(1.0 / (4.0 * PI), HG(dot(dir, sun.direction), _AtmoAnisotropy), 0.85) * 4.0 * PI;
                float3 sunL = sun.color * _AtmoSunStrength * phase;
                float3 ambL = unity_FogColor.rgb * _AtmoAmbientScale;     // follows the live fog (CitadelStage darkens it)

                int n = (int)_AtmoSteps;
                float dt = dist / n;
                float jitter = InterleavedGradientNoise(input.positionCS.xy, (int)(_Time.y * 60.0) & 63);
                float T = 1.0; float3 S = 0;
                [loop] for (int i = 0; i < n; i++)
                {
                    float3 p = cam + dir * ((i + jitter) * dt);
                    float dens = _AtmoDensity * _AtmoFogScale * exp(clamp(-(p.y - _AtmoBaseHeight) / _AtmoFalloff, -8.0, 3.0));
                    float a = exp(-dens * dt);
                    float3 Li = ambL + sunL * SunShadow(p);
                    S += T * Li * (1.0 - a);
                    T *= a;
                }
                return half4(S, T);
            }
            ENDHLSL
        }
    }
}

// VANTH - the air inside the Citadel (driven by Vanth.Environment.VanthAtmosphereFeature on PC_Renderer_Citadel).
// Like the outdoor atmosphere, each view ray is marched through the air and the sun's cascaded shadow map is sampled
// along the way, so light falling through an opening becomes a shaft and the rest of the hall stays dark. Inside,
// the air also catches the Citadel's own lamps, each integrated along the ray in closed form (no shadows for those
// lamps - they have none on the surfaces either). Density is nearly uniform with height (falloff is long) and follows the live fog, so the
// Citadel's own darkening of the descent still rules.
Shader "Hidden/VANTH/CitadelAtmosphere"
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
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            float _AtmoSteps, _AtmoMaxDistance, _AtmoDensity, _AtmoBaseHeight, _AtmoFalloff, _AtmoSunStrength, _AtmoAnisotropy;
            float _AtmoAmbientScale, _AtmoFogScale, _AtmoPointStrength;

            struct V { float4 positionCS : SV_POSITION; };
            V Vert(uint id : SV_VertexID) { V o; o.positionCS = GetFullScreenTriangleVertexPosition(id); return o; }

            float HG(float c, float g) { float g2 = g * g; return (1.0 - g2) / (4.0 * PI * pow(max(1.0 + g2 - 2.0 * g * c, 1e-4), 1.5)); }

            float SunShadow(float3 p)
            {
            #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE) || defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                float4 sc = TransformWorldToShadowCoord(p);
                ShadowSamplingData sd = GetMainLightShadowSamplingData();
                half4 sp = GetMainLightShadowParams();
                half att = SampleShadowmap(TEXTURE2D_ARGS(_MainLightShadowmapTexture, sampler_LinearClampCompare), sc, sd, sp, false);
                // Inside, beyond the shadow distance the air is NOT lit (the outdoor version assumes open sky).
                return att * (1.0 - GetMainLightShadowFade(p));
            #else
                return 0.0;
            #endif
            }

            // The lamps: for each visible point lamp (list supplied by the feature), the light it scatters along the
            // view ray in closed form - the integral of 1/d^2 over the part of the ray inside the lamp's range
            // (an arctangent) - instead of looking lamps up at every march step.
            float4 _AtmoLampPos[64];   // xyz position, w range
            float4 _AtmoLampCol[64];   // rgb colour x intensity (linear)
            float _AtmoLampCount;

            float3 Lamps(float3 cam, float3 dir, float dist)
            {
                float3 L = 0;
                int n = (int)_AtmoLampCount;
                [loop] for (int k = 0; k < n; k++)
                {
                    float3 oc = _AtmoLampPos[k].xyz - cam; float r = _AtmoLampPos[k].w;
                    float tc = dot(oc, dir);
                    float h2 = max(dot(oc, oc) - tc * tc, 0.09);
                    float r2 = r * r;
                    if (h2 >= r2) continue;
                    float hw = sqrt(r2 - h2);
                    float a0 = max(tc - hw, 0.0), a1 = min(tc + hw, dist);
                    if (a1 <= a0) continue;
                    float h = sqrt(h2);
                    float I = (atan((a1 - tc) / h) - atan((a0 - tc) / h)) / h;
                    float fade = 1.0 - h2 / r2; fade *= fade;
                    float3 toL = normalize(_AtmoLampPos[k].xyz - (cam + dir * clamp(tc, a0, a1)));
                    float ph = lerp(1.0 / (4.0 * PI), HG(dot(dir, toL), 0.35), 0.7) * 4.0 * PI;
                    L += _AtmoLampCol[k].rgb * (I * fade * ph);
                }
                return L;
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
                float3 ambL = unity_FogColor.rgb * _AtmoAmbientScale;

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
                // lamps: integrated in closed form, dimmed by the air between (transmittance halfway along)
                float densAvg = _AtmoDensity * _AtmoFogScale;
                S += Lamps(cam, dir, dist) * (densAvg * _AtmoPointStrength * sqrt(T));
                return half4(S, T);
            }
            ENDHLSL
        }
    }
}

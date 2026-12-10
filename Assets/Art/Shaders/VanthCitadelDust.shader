// VANTH - dust in the Citadel's air, seen only where light catches it. Each mote takes the sun's shadowed light
// (sampled from the cascaded shadow map at the mote) and the lamps that reach it (Forward+ clusters), with a strong
// forward-scattering lobe, and adds that to the image. In the dark it is invisible.
Shader "VANTH/CitadelDust"
{
    Properties
    {
        [MainTexture] _BaseMap ("Mote", 2D) = "white" {}
        _Gain ("Brightness", Float) = 0.9
        _LampGain ("Lamp brightness", Float) = 0.25
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Pass
        {
            Name "Dust"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float _Gain, _LampGain;
            CBUFFER_END

            struct A { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Vv { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; float3 positionWS : TEXCOORD1; half3 light : TEXCOORD2; };

            float HG(float c, float g) { float g2 = g * g; return (1.0 - g2) / (4.0 * PI * pow(max(1.0 + g2 - 2.0 * g * c, 1e-4), 1.5)); }

            Vv Vert(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Vv o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = i.uv; o.color = i.color;
                // Sun reaching the mote (shadowed), scattered toward the eye.
                float3 view = normalize(o.positionWS - GetCameraPositionWS());
                Light sun = GetMainLight(TransformWorldToShadowCoord(o.positionWS));
                half sh = sun.shadowAttenuation * (1.0 - GetMainLightShadowFade(o.positionWS));
            #if !defined(_MAIN_LIGHT_SHADOWS) && !defined(_MAIN_LIGHT_SHADOWS_CASCADE) && !defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                sh = 0;
            #endif
                o.light = sun.color * sh * (HG(dot(view, sun.direction), 0.7) * 4.0 * PI);
                return o;
            }

            half4 Frag(Vv i) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * i.color.a;
                float3 L = i.light * _Gain;
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                float3 view = normalize(i.positionWS - GetCameraPositionWS());
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS);
                    L += l.color * l.distanceAttenuation * (HG(dot(view, l.direction), 0.5) * 4.0 * PI) * _LampGain;
                LIGHT_LOOP_END
            #endif
                return half4(L * a * i.color.rgb, 0);
            }
            ENDHLSL
        }
    }
}

// Laboratory glass and what stands in it. Light is really taken away by the thickness it passes (thin walls: longest way at the edge, dark rims; liquids:
// longest way through the middle), then the room is mirrored on top. Two draws without a copy of the screen: first multiply, then add.
Shader "VANTH/Facility Glass"
{
    Properties
    {
        [MainColor] _BaseColor ("Seen by the light bake (alpha = how much it stops)", Color) = (0.8, 0.85, 0.84, 0.12)
        _Absorb ("What is left of the light after one thickness", Color) = (0.955, 0.975, 0.968, 1)
        [ToggleUI] _Body ("Filled body instead of a thin wall", Float) = 0
        _Lens ("Share of light that comes bent out of the room", Range(0, 1)) = 0
        _Rough ("Roughness", Range(0, 1)) = 0.04
        _Haze ("Thin film of dust and fingers", Range(0, 0.2)) = 0.015
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor; float4 _Absorb; float _Body; float _Lens; float _Rough; float _Haze;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
        Varyings Vert(Attributes i)
        {
            Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(i.normalOS); return o;
        }
        half3 Left(half nv, half up) { half way = _Body > 0.5 ? lerp(max(nv, 0.10) * 1.25, 0.6, saturate(up * 5.0 - 4.0)) : rcp(max(nv, 0.11));      // from above a filled glass is shallower than through its middle
            return pow(max(_Absorb.rgb, 0.001), way); }
        half Mirror(half nv) { half f = 1.0 - nv; f *= f * f * f * f; return (0.04 + 0.96 * f) * (_Body > 0.5 ? 0.45 : 1.0); }
        ENDHLSL

        Pass
        {
            Name "Absorb" Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend DstColor Zero ZWrite Off Cull Back ColorMask RGB
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); half3 n = normalize(i.normalWS); half nv = saturate(dot(n, GetWorldSpaceNormalizeViewDir(i.positionWS)));
                return half4(Left(nv, n.y) * (1.0 - Mirror(nv)) * (1.0 - _Lens), 1.0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Mirror" Tags { "LightMode" = "UniversalForward" }
            Blend One One ZWrite Off Cull Back ColorMask RGB
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #define _SCREENSPACEREFLECTIONS_OFF 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); half3 n = normalize(i.normalWS), v = GetWorldSpaceNormalizeViewDir(i.positionWS); half nv = saturate(dot(n, v)); float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                half3 left = Left(nv, n.y); half f = Mirror(nv); half3 c = GlossyEnvironmentReflection(reflect(-v, n), i.positionWS, _Rough, 1.0, uv) * f;
                if (_Lens > 0.0) c += GlossyEnvironmentReflection(refract(-v, n, 0.75), i.positionWS, 0.45, 1.0, uv) * left * _Lens;
                c += SampleSH(n) * _Haze * min(rcp(max(nv, 0.2)), 4.0) * lerp(1.0, left, _Body);
                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                InputData inputData = (InputData)0; inputData.positionWS = i.positionWS; inputData.normalizedScreenSpaceUV = uv; uint count = GetAdditionalLightsCount(); float a2 = max(_Rough * _Rough, 0.0016); a2 *= a2;
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS); float3 h = SafeNormalize(float3(l.direction) + float3(v)); float nh = saturate(dot(n, h)); float d = nh * nh * (a2 - 1.0) + 1.0;
                    c += min(a2 / max(PI * d * d, 1e-7) * 0.25 * f, 12.0) * l.color * l.distanceAttenuation * saturate(dot(n, l.direction));
                LIGHT_LOOP_END
                #endif
                return half4(c, 1.0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Meta" Tags { "LightMode" = "Meta" } Cull Off
            HLSLPROGRAM
            #pragma vertex MVert
            #pragma fragment MFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
            struct MA { float4 positionOS : POSITION; float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; };
            struct MV { float4 positionCS : SV_POSITION; };
            MV MVert(MA i) { MV o; o.positionCS = UnityMetaVertexPosition(i.positionOS.xyz, i.uv1, i.uv2); return o; }
            half4 MFrag(MV i) : SV_Target { UnityMetaInput m = (UnityMetaInput)0; m.Albedo = _BaseColor.rgb * _BaseColor.a; m.Emission = 0; return UnityMetaFragment(m); }
            ENDHLSL
        }
    }
}

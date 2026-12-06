// VANTH cloud shader (URP, unlit, transparent).
// Two scrolling samples of a tileable noise texture -> soft cloud coverage.
// Used for the endless cloud sea (large planes) and for cloud puffs (billboards, radial texture).
// Fog is computed per pixel so huge planes blend correctly into the horizon.
Shader "VANTH/CloudLayer"
{
    Properties
    {
        _BaseMap ("Cloud Texture (R)", 2D) = "white" {}
        _Color ("Lit Color", Color) = (0.86, 0.88, 0.91, 1)
        _ShadowColor ("Shadow Color", Color) = (0.52, 0.57, 0.64, 1)
        _Scroll1 ("Scroll A (xy, uv/sec)", Vector) = (0.003, 0.0015, 0, 0)
        _Scroll2 ("Scroll B (xy, uv/sec)", Vector) = (-0.0015, 0.002, 0, 0)
        _Scale2 ("Scroll B Scale", Float) = 2.3
        _Coverage ("Coverage Threshold", Range(0, 1)) = 0.4
        _Softness ("Edge Softness", Range(0.01, 1)) = 0.35
        _Opacity ("Opacity", Range(0, 1)) = 1
        _CameraFade ("Fade When Camera Closer Than (m)", Float) = 25
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "CloudUnlit"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _Color;
                half4 _ShadowColor;
                float4 _Scroll1;
                float4 _Scroll2;
                float _Scale2;
                half _Coverage;
                half _Softness;
                half _Opacity;
                float _CameraFade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float t = _Time.y;
                half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv + _Scroll1.xy * t).r;
                half b = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv * _Scale2 + _Scroll2.xy * t).r;
                half d = a * 0.65h + b * 0.35h;

                half alpha = smoothstep(_Coverage, _Coverage + _Softness, d) * _Opacity;
                float camDist = distance(input.positionWS, GetCameraPositionWS());
                alpha *= saturate(camDist / max(_CameraFade, 0.001));

                half lit = saturate((d - _Coverage) / max(_Softness * 2.0h, 0.001h));
                half3 col = lerp(_ShadowColor.rgb, _Color.rgb, lit);

                float4 cs = TransformWorldToHClip(input.positionWS);
                half fogFactor = ComputeFogFactor(cs.z);
                col = MixFog(col, fogFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

// VANTH - the outdoor world's clouds (sea, wisps, overcast ceiling, billboard masses). Same coverage model and
// parameters as VANTH/CloudLayer (so every cloud keeps its place, size, colour and motion), plus:
//   detail     a fine billowing channel that erodes the edges, offset per cloud so no two masses read the same;
//   sunlight   thin edges facing the sun glow (forward scattering) - a silver lining;
//   base       the masses darken toward their flat undersides;
//   soft       fades where a cloud meets a tower or the camera's near geometry (scene depth), so no hard cut lines.
Shader "VANTH/OutdoorCloud"
{
    Properties
    {
        _BaseMap ("Cloud texture (R coverage)", 2D) = "white" {}
        [NoScaleOffset] _DetailMap ("Detail (G)", 2D) = "gray" {}
        _DetailScale ("Detail scale", Float) = 3
        _Erode ("Edge erosion", Range(0, 1)) = 0.35
        _Color ("Lit Color", Color) = (0.86, 0.88, 0.91, 1)
        _ShadowColor ("Shadow Color", Color) = (0.52, 0.57, 0.64, 1)
        _SunGlow ("Silver lining", Color) = (0.55, 0.57, 0.6, 1)
        _SilverPower ("Silver lining tightness", Float) = 6
        _BaseShade ("Underside shade (masses)", Range(0, 1)) = 1
        _Scroll1 ("Scroll A (xy, uv/sec)", Vector) = (0.003, 0.0015, 0, 0)
        _Scroll2 ("Scroll B (xy, uv/sec)", Vector) = (-0.0015, 0.002, 0, 0)
        _Scale2 ("Scroll B Scale", Float) = 2.3
        _Coverage ("Coverage Threshold", Range(0, 1)) = 0.4
        _Softness ("Edge Softness", Range(0.01, 1)) = 0.35
        _Opacity ("Opacity", Range(0, 1)) = 1
        _CameraFade ("Fade When Camera Closer Than (m)", Float) = 25
        _SoftDistance ("Soft intersection (m)", Float) = 30
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "OutdoorCloud"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _Color, _ShadowColor, _SunGlow;
                float4 _Scroll1, _Scroll2;
                float _Scale2, _DetailScale, _Erode, _SilverPower, _BaseShade;
                half _Coverage, _Softness, _Opacity;
                float _CameraFade, _SoftDistance;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 rawUV : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float4 screenPos : TEXCOORD3;
                float2 seed : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.screenPos = ComputeScreenPos(p.positionCS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.rawUV = input.uv;
                float3 origin = TransformObjectToWorld(float3(0, 0, 0));
                o.seed = frac(origin.xz * 0.0137 + origin.y * 0.0071);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float t = _Time.y;
                half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv + _Scroll1.xy * t).r;
                half b = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv * _Scale2 + _Scroll2.xy * t).r;
                half d = a * 0.65h + b * 0.35h;
                half det = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, input.uv * _DetailScale + input.seed + _Scroll1.xy * t * 1.7).g;
                d -= (1.0h - det) * _Erode * (1.0h - saturate(d * 1.3h)) * 0.6h;   // edges erode, cores hold

                half alpha = smoothstep(_Coverage, _Coverage + _Softness, d) * _Opacity;
                float3 toFrag = input.positionWS - GetCameraPositionWS();
                float camDist = length(toFrag);
                alpha *= saturate(camDist / max(_CameraFade, 0.001));

                float2 suv = input.screenPos.xy / input.screenPos.w;
                float sceneZ = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float fragZ = input.screenPos.w;
                alpha *= saturate((sceneZ - fragZ) / max(_SoftDistance, 0.01));

                half lit = saturate((d - _Coverage) / max(_Softness * 2.0h, 0.001h));
                half3 col = lerp(_ShadowColor.rgb, _Color.rgb, lit);
                col *= lerp(_BaseShade, 1.0h, saturate(input.rawUV.y * 1.6h));

                Light sun = GetMainLight();
                half fwd = pow(saturate(dot(toFrag / max(camDist, 1e-3), sun.direction)), _SilverPower);
                col += _SunGlow.rgb * fwd * (1.0h - lit * 0.75h);

                float4 cs = TransformWorldToHClip(input.positionWS);
                col = MixFog(col, ComputeFogFactor(cs.z));
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

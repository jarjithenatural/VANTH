// A soft shaft of cold light falling through the overcast: an open tube drawn additively from both sides.
// Edges fade with the view angle (no hard silhouette), both ends fade out, and it fades when the camera is close
// or far (fog). Cheap: no lighting, no depth reads, one pass.
Shader "VANTH/LightShaft"
{
    Properties
    {
        _Color ("Color", Color) = (0.78, 0.84, 0.95, 1)
        _Intensity ("Intensity", Range(0, 2)) = 0.18
        _EdgePower ("Edge Softness", Range(0.5, 6)) = 2.2
        _NearFade ("Fade When Closer Than (m)", Float) = 60
        _Drift ("Dust Drift Speed", Float) = 0.02
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity, _EdgePower, _NearFade, _Drift;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; float fog : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 V = normalize(GetCameraPositionWS() - i.positionWS);
                float edge = pow(saturate(abs(dot(normalize(i.normalWS), V))), _EdgePower);
                float ends = pow(saturate(sin(i.uv.y * PI)), 0.8) * saturate(1.3 - i.uv.y); // brightest toward the top
                float dist = distance(GetCameraPositionWS(), i.positionWS);
                float nearF = saturate((dist - _NearFade * 0.3) / _NearFade);
                // Slow streaks of suspended dust inside the beam.
                float dust = 0.75 + 0.25 * vnoise(float2(i.uv.x * 9.0, i.uv.y * 3.0 - _Time.y * _Drift * 10.0));
                half3 c = _Color.rgb * (_Intensity * edge * ends * nearF * dust);
                c = MixFogColor(c, half3(0, 0, 0), i.fog * 0.5 + 0.5 * saturate(i.fog * 2.0)); // fog swallows it gently
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}

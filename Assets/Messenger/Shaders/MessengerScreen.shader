// The screen of the messaging device: green dots on black behind worn glass.
// The dots are only drawn as dots when each covers several pixels; farther away they melt into plain strokes, so nothing flickers.
Shader "VANTH/Messenger Screen"
{
    Properties
    {
        [NoScaleOffset] _Dots ("Dots (160 x 144)", 2D) = "black" {}
        [NoScaleOffset] _Glass ("Glass: R grease, G scratches", 2D) = "black" {}
        _Ink ("Colour", Color) = (0.09, 1, 0.16, 1)
        _Power ("Brightness", Float) = 1.35
        _On ("Lit", Range(0, 1)) = 0
        _Jolt ("Disturbance", Range(0, 1)) = 0
        _Smooth ("Glass smoothness", Range(0, 1)) = 0.90
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Ink; float _Power, _On, _Jolt, _Smooth;
        CBUFFER_END
        TEXTURE2D(_Dots); SAMPLER(sampler_Dots); TEXTURE2D(_Glass); SAMPLER(sampler_Glass);
        struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 pos : TEXCOORD1; float3 n : TEXCOORD2; };
        V Vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.pos = TransformObjectToWorld(i.positionOS.xyz); o.n = TransformObjectToWorldNormal(i.normalOS); o.uv = i.uv; o.positionCS = TransformWorldToHClip(o.pos); return o; }
        ENDHLSL
        Pass
        {
            Name "Screen"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            static const float2 Res = float2(160, 144);
            half4 Frag(V i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.pos); float nv = saturate(dot(n, v));
                // a message coming in pulls single lines aside for a moment
                float2 uv = i.uv; float row = floor(uv.y * 48.0), beat = floor(_Time.y * 24.0); float r = frac(sin(row * 12.9898 + beat * 78.233) * 43758.5453); uv.x += (r - 0.5) * 0.09 * _Jolt * _Jolt * step(0.80, r);
                float2 p = uv * Res, w = max(fwidth(i.uv * Res), 1e-4); float2 e = floor(p + 0.5); float2 q = (e + clamp((p - e) / w, -0.5, 0.5)) / Res;      // sharp edges between dots, one pixel soft
                float2 dx = ddx(i.uv), dy = ddy(i.uv); float ink = SAMPLE_TEXTURE2D_GRAD(_Dots, sampler_Dots, q, dx, dy).r;
                float px = 1.0 / max(w.x, w.y), shape = saturate((px - 3.2) / 2.5); float d = length(frac(p) - 0.5); float dot_ = 1.0 - smoothstep(0.46 - 0.5 / px, 0.46 + 0.5 / px, d); ink *= lerp(1.0, dot_ * 1.28, shape * 0.75);
                float halo = SAMPLE_TEXTURE2D_LOD(_Dots, sampler_Dots, uv, 2.0).r * 0.30 + SAMPLE_TEXTURE2D_LOD(_Dots, sampler_Dots, uv, 3.5).r * 0.22;
                float2 c = i.uv - 0.5; float edge = 1.0 - dot(c, c) * 0.55; float band = 1.0 + 0.045 * sin((i.uv.y + _Time.y * 0.11) * 6.2832); float shake = 1.0 - 0.35 * _Jolt * step(0.5, frac(_Time.y * 17.0));
                float3 ink3 = _Ink.rgb, col = (ink3 * (ink + halo * 0.42) + lerp(ink3, 1, 0.55) * ink * ink * 0.10 + ink3 * 0.0055) * (_Power * _On * edge * band * shake * lerp(0.5, 1.0, nv));
                float2 g = SAMPLE_TEXTURE2D(_Glass, sampler_Glass, i.uv).rg; float f = 0.04 + 0.96 * pow(1.0 - nv, 5.0);
                float3 mirror = GlossyEnvironmentReflection(reflect(-v, n), i.pos, 1.0 - _Smooth + g.r * 0.38, 1.0, GetNormalizedScreenSpaceUV(i.positionCS)); col += mirror * (f + g.r * 0.018 + g.g * 0.10) + 0.0012;
                return half4(col, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(V i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}

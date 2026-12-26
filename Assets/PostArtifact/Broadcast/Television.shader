// The picture of the television in Room 380: the film, the running line of small print over it, and the glass in front of both.
// The room's mirrors lie on the glass, as weak as on real matt glass; without power they are as dark as the room (_Sta380Off).
Shader "VANTH/Television"
{
    Properties
    {
        [NoScaleOffset] _Film ("Film", 2D) = "black" {}
        [NoScaleOffset] _Small ("Small print", 2D) = "black" {}
        _On ("Backlight", Range(0, 1)) = 0
        _Power ("Brightness", Float) = 1.25
        _Line ("Small print: shift in texels, strength", Vector) = (0, 0, 0, 0)
        _Ink ("Small print: colour", Color) = (0.925, 0.905, 0.855, 1)
        _Smooth ("Glass smoothness", Range(0, 1)) = 0.80
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Line, _Ink, _Small_TexelSize; float _On, _Power, _Smooth;
        CBUFFER_END
        float _Sta380Off;
        TEXTURE2D(_Film); SAMPLER(sampler_Film); TEXTURE2D(_Small); SAMPLER(sampler_Small);
        struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 pos : TEXCOORD1; float3 n : TEXCOORD2; float fog : TEXCOORD3; };
        V Vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.pos = TransformObjectToWorld(i.positionOS.xyz); o.n = TransformObjectToWorldNormal(i.normalOS); o.uv = i.uv; o.positionCS = TransformWorldToHClip(o.pos); o.fog = ComputeFogFactor(o.positionCS.z); return o; }
        ENDHLSL
        Pass
        {
            Name "Television"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            half4 Frag(V i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.pos); float nv = saturate(dot(n, v));
                float3 film = SAMPLE_TEXTURE2D(_Film, sampler_Film, i.uv).rgb;
                // the band is 84 of 1080 lines high, its writing 64; it begins 214 of 1920 columns from the left, behind the clock
                float2 px = float2(i.uv.x * 1920.0 - 214.0, i.uv.y * 1080.0 - 9.0); float2 at = float2((px.x + _Line.x) / 8192.0, px.y / 64.0); float2 dx = ddx(i.uv) * float2(1920.0 / 8192.0, 1080.0 / 64.0), dy = ddy(i.uv) * float2(1920.0 / 8192.0, 1080.0 / 64.0);
                float ink = SAMPLE_TEXTURE2D_GRAD(_Small, sampler_Small, at, dx, dy).r * step(0, px.y) * step(px.y, 64.0) * saturate(px.x / 40.0) * _Line.y; film = lerp(film, _Ink.rgb, ink);
                float3 col = film * (_Power * _On * lerp(0.55, 1.0, sqrt(nv)));      // seen from the side a panel like this loses light
                float f = 0.04 + 0.96 * pow(1 - nv, 5); float3 mirror = GlossyEnvironmentReflection(reflect(-v, n), i.pos, 1 - _Smooth, 1.0, GetNormalizedScreenSpaceUV(i.positionCS)); col += (mirror * f + 0.004) * (1 - _Sta380Off);
                return half4(MixFog(col, i.fog), 1);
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

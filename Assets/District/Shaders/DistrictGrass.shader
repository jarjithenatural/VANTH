// Dead grass and thin twigs: each blade is a line, the shader gives it a width that never falls below a pixel, so it does not glitter far away.
// UV: side -1..1, height 0..1. Vertex colour: R width, G how far it bends in the wind, B shade, A sky.
Shader "Vanth/DistrictGrass"
{
    Properties
    {
        _ColA("Colour, light (linear)", Vector) = (0.215,0.178,0.108,1)
        _ColB("Colour, dark (linear)", Vector) = (0.082,0.072,0.042,1)
        _Width("Half width, metres", Float) = 0.0042
        _Wind("Wind", Range(0,1)) = 0.35
        _Near("Full size until", Float) = 24
        _Far("Gone at", Float) = 44
        [NoScaleOffset] _DisNoise("Noise", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "DistrictCore.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _ColA, _ColB; float _Width, _Wind, _Near, _Far;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float2 uv : TEXCOORD1; half4 c : TEXCOORD2; half fog : TEXCOORD3; half thin : TEXCOORD4; };
            V vert(A i)
            {
                V o; float3 w = TransformObjectToWorld(i.p.xyz); float3 v = w - _WorldSpaceCameraPos; float d = length(v); float gone = saturate((d - _Near) / max(_Far - _Near, 0.01));
                float t = _Time.y; w.xz += (float2(sin(t * 1.3 + w.x * 0.7 + w.z * 0.4), cos(t * 1.1 + w.z * 0.6)) * 0.5 + float2(0.6, 0.2) * sin(t * 0.37 + w.x * 0.05)) * 0.035 * _Wind * i.c.g * i.c.g; w.y -= gone * 0.4 * i.uv.y * 0.6;
                float px = d * 2.0 / (_ScreenParams.y * UNITY_MATRIX_P._m11 * -1 * _ProjectionParams.x * _ProjectionParams.x); px = abs(px) * 0.5; float want = _Width * i.c.r * (_Near > 100 ? 1.92 : 1) * (1 - 0.35 * i.uv.y); float half_ = max(want, px * 0.75); o.thin = saturate(want / half_); if (frac(i.c.b * 17.31 + i.c.r * 3.7) > saturate(o.thin * 1.7 + 0.12)) half_ = 0;      // far away some lines go, the rest stay a pixel wide
                if (_Near > 100) w += TreeMove(i.p.xyz); else w += Aside(w, 0.55) * i.uv.y * float3(0.8, 0, 0.8) - float3(0, 0.10, 0) * i.uv.y * saturate(1 - length(w.xz - _DisPlayer.xz) / 0.45) * _DisPlayer.w; float3 side = normalize(cross(v, _Near > 100 ? TransformObjectToWorldDir(i.n) : float3(0, 1, 0)) + 1e-4); w += side * i.uv.x * half_; o.w = w; o.cs = TransformWorldToHClip(w); o.uv = i.uv; o.c = i.c; o.fog = ComputeFogFactor(o.cs.z); return o;
            }
            half4 frag(V i) : SV_Target
            {
                half4 a = Noise(i.w.xz * 0.05); half3 c = lerp(_ColB.rgb, _ColA.rgb, saturate(i.c.b * 0.75 + a.r * 0.4)) * (_Near > 100 ? 1 : 0.45 + 0.55 * i.uv.y); DSurf s; s.albedo = c * (0.8 + 0.2 * i.thin); s.metal = 0; s.smooth = 0.12; s.ao = 1; s.emission = 0; s.n = float3(0, 1, 0); s.sky = i.c.a; return DistrictLit(s, i.w, i.cs, i.fog);
            }
            ENDHLSL
        }
    }
}

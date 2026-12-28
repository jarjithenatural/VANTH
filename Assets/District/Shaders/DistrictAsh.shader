// Flakes of ash in the air. The mesh holds places in a unit cube; here the cube is wrapped round the camera, so a few hundred flakes are everywhere.
Shader "Vanth/DistrictAsh"
{
    Properties
    {
        _Box("Size of the cloud, metres", Float) = 22
        _Size("Half size of a flake", Float) = 0.0055
        _Drift("Drift, metres a second", Vector) = (0.35, -0.22, 0.12, 0)
        _In0("House, no ash inside (x0 z0 x1 z1)", Vector) = (0,0,0,0) _In1("Shop", Vector) = (0,0,0,0) _In2("Garages", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "DistrictCore.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Box, _Size; float4 _Drift, _In0, _In1, _In2;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float2 s : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half a : TEXCOORD1; half k : TEXCOORD2; };
            bool In(float2 p, float4 b) { return all(p > b.xy) && all(p < b.zw); }
            V vert(A i)
            {
                V o; float t = _Time.y; float3 c = _WorldSpaceCameraPos; float3 p = i.p.xyz * _Box + _Drift.xyz * t * (0.6 + 0.8 * i.s.x); p += float3(sin(t * (0.5 + i.s.x) + i.s.y * 40), sin(t * 0.7 + i.s.x * 30) * 0.4, cos(t * (0.4 + i.s.y) + i.s.x * 50)) * 0.22;
                float3 q = p - c; q = q - _Box * floor(q / _Box + 0.5); float3 w = c + q; float d = length(q); float far = saturate(1 - d / (_Box * 0.5)); float size = _Size * (0.45 + 1.1 * i.s.y * i.s.y); float px = abs(d * 1.0 / (_ScreenParams.y * UNITY_MATRIX_P._m11)); float half_ = max(size, px * 0.8); o.a = saturate(size / half_) * smoothstep(0, 0.25, far) * smoothstep(0.25, 0.7, d);
                if (In(w.xz, _In0) || In(w.xz, _In1) || In(w.xz, _In2) || In(c.xz, _In0)) o.a = 0;
                float an = t * (1.5 * i.s.x - 0.7) + i.s.y * 6.28; float2 r = float2(cos(an), sin(an)); float2 e = float2(i.uv.x * r.x - i.uv.y * r.y, (i.uv.x * r.y + i.uv.y * r.x) * (0.35 + 0.65 * abs(sin(an * 1.7 + i.s.x * 9)))); w += (UNITY_MATRIX_V._m00_m01_m02 * e.x + UNITY_MATRIX_V._m10_m11_m12 * e.y) * half_ * step(0.001, o.a); o.cs = TransformWorldToHClip(w); o.uv = i.uv; o.k = i.s.x; return o;
            }
            half4 frag(V i) : SV_Target { half r = length(i.uv); half al = smoothstep(1.0, 0.55, r) * i.a * 0.85; clip(al - 0.01); return half4(lerp(half3(0.05, 0.05, 0.052), half3(0.40, 0.40, 0.40), step(0.35, i.k)) * SampleSH(half3(0, 1, 0)), al); }
            ENDHLSL
        }
    }
}

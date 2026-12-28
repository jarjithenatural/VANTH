// A column of smoke far away: one tall card that turns to the camera around its own axis and leans with the wind.
Shader "Vanth/DistrictSmoke"
{
    Properties { _Tint("Smoke", Color) = (0.12,0.118,0.12,1) _Density("Density", Range(0,1)) = 0.8 _Lean("Lean at the top (widths)", Float) = 1.6 _Seed("Seed", Float) = 0 _Rise("Speed", Float) = 0.012 }
    SubShader
    {
        Tags { "Queue"="Transparent-50" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint; float _Density, _Lean, _Seed, _Rise;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; float tall : TEXCOORD2; };
            V vert(A i)
            {
                V o; float3 c = TransformObjectToWorld(float3(0,0,0)); float w = length(TransformObjectToWorldDir(float3(1,0,0), false)), h = length(TransformObjectToWorldDir(float3(0,1,0), false));
                float3 to = _WorldSpaceCameraPos - c; to.y = 0; float3 r = normalize(cross(float3(0,1,0), normalize(to))); float v = i.uv.y;
                float3 ws = c + r * (i.p.x * w * lerp(0.35, 1.9, v)) + float3(0,1,0) * (v * h) + float3(0.35, 0, 0.94) * (_Lean * w * v * v);
                o.p = TransformWorldToHClip(ws); o.tall = h / max(w, 0.01); o.uv = i.uv; o.fog = ComputeFogFactor(o.p.z); return o;
            }
            float h1(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float n(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(h1(i), h1(i + float2(1,0)), f.x), lerp(h1(i + float2(0,1)), h1(i + 1), f.x), f.y); }
            float fbm(float2 p) { float s = 0, a = 0.5; for (int i = 0; i < 5; i++) { s += a * n(p); p = p * 2.03 + 5.1; a *= 0.5; } return s; }
            half4 frag(V i) : SV_Target
            {
                // billows: the same noise at the size of the column in both directions, rising, larger towards the top; lit from the upper left
                float v = i.uv.y, x = (i.uv.x - 0.5) * 2, wide = lerp(0.35, 1.9, v); float up = v * i.tall / lerp(1, 1.5, v); float2 q = float2(x * wide * 0.9, up * 1.5 - _Time.y * _Rise * 7.0) + _Seed; float w1 = fbm(q * 1.1), a = fbm(q * 2.2 + float2(w1 * 1.7, -w1)), b = fbm(q * 4.6 + float2(-w1, a * 1.5)); float puff = a * 0.68 + b * 0.32, lit = fbm((q + float2(-0.10, 0.16)) * 2.2 + float2(w1 * 1.7, -w1));
                float edge = 1 - smoothstep(0.42, 0.98, abs(x) + (0.5 - puff) * 1.25 + (w1 - 0.5) * 0.35); float body = smoothstep(0.22, 0.50, puff + 0.22 * (1 - v));
                float al = edge * body * _Density * smoothstep(0, 0.02, v) * (1 - smoothstep(0.35, 1.0, v)); half3 c = _Tint.rgb * lerp(0.55, 1.75, saturate(0.5 + (a - lit) * 3.2)) * lerp(0.75, 1.7, v);
                c = MixFog(c, i.fog); return half4(c, saturate(al));
            }
            ENDHLSL
        }
    }
}

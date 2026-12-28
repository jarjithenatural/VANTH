// What lies on other surfaces: paper on walls, paint on the road, blood, soot. Blended, pulled a little towards the eye, never flickers.
// SHEET: a picture with torn edges. PAINT: road marking, worn off where the noise and the tyres took it. SPLAT: a dried pool, UV -1..1.
// STAIN: soot or damp, UV -1..1. Vertex colour: R more wear, B seed, A sky.
Shader "Vanth/DistrictDecal"
{
    Properties
    {
        [KeywordEnum(Sheet, Paint, Splat, Stain, Patch)] _Kind("Kind", Float) = 0
        [NoScaleOffset] _BaseMap("Picture", 2D) = "white" {}
        _Tint("Tint (linear)", Vector) = (1,1,1,1)
        _Wear("Worn", Range(0,1)) = 0.4
        _Smooth("Smoothness", Range(0,1)) = 0.15
        [NoScaleOffset] _DisNoise("Noise", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="AlphaTest+40" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } Cull Back ZWrite Off Blend SrcAlpha OneMinusSrcAlpha, Zero One Offset -1, -1
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local_fragment _KIND_SHEET _KIND_PAINT _KIND_SPLAT _KIND_STAIN _KIND_PATCH
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "DistrictCore.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint; half _Wear, _Smooth, _Kind;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; half4 c : TEXCOORD3; half fog : TEXCOORD4; };
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.c = i.c; o.fog = ComputeFogFactor(o.cs.z); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n); float2 pl = abs(n.y) > 0.7 ? i.w.xz : float2(i.w.x + i.w.z, i.w.y); half4 a = Noise(pl * 0.11 + i.c.b), b = Noise(pl * 0.47 + i.c.b * 3), f = Noise(pl * 1.9); half3 c = _Tint.rgb; half al = 1; half sm = _Smooth;
            #if defined(_KIND_PAINT)
                half h = a.g * 0.42 + b.g * 0.40 + f.a * 0.18; half need = 0.20 + (_Wear + i.c.r * 0.5) * 0.52; float w = 0.03 + fwidth(h) * 1.5; al = smoothstep(need - w, need + w, h) * (0.70 + 0.30 * b.r) * 0.92; c *= 0.72 + 0.4 * a.r; float2 e = min(i.uv, 1 - i.uv); al *= smoothstep(0, 0.02 + 0.03 * f.g, min(e.x, e.y));
            #elif defined(_KIND_SPLAT)
                float r = length(i.uv); float an = atan2(i.uv.y, i.uv.x); float edge = 0.62 + 0.30 * (Noise(float2(an * 0.159, i.c.b)).r - 0.5) + 0.34 * (Noise(i.uv * 0.16 + i.c.b * 5).g - 0.5); float d = edge - r; al = smoothstep(0, 0.02 + fwidth(r) * 1.5, d);
                float2 g = i.uv * 9; float2 ci = floor(g); float2 rr = frac(sin(float2(dot(ci, float2(127.1, 311.7)), dot(ci, float2(269.5, 183.3))) + i.c.b * 40) * 43758.5); float dr = length(frac(g) - 0.25 - rr * 0.5) - 0.17 * rr.x; al = max(al, (1 - smoothstep(0, 0.05 + fwidth(g.x), dr)) * step(0.62, rr.y) * smoothstep(1.0, 0.75, r)); half deep = saturate(d * 3.2); c *= lerp(1.0, 0.55, deep); c = lerp(c, c * half3(1.0, 0.75, 0.65), a.g * 0.5); sm = lerp(0.25, _Smooth, deep) * (0.75 + 0.25 * b.r); al *= lerp(0.72, 0.97, deep);
            #elif defined(_KIND_STAIN)
                float r = length(i.uv); al = smoothstep(1.0, 0.15, r + (a.r - 0.5) * 0.5 + (b.g - 0.5) * 0.35) * _Tint.w * (0.6 + 0.4 * f.g);
            #elif defined(_KIND_PATCH)
                c *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.w.xz / 2.7).rgb * (0.75 + 0.5 * a.r); float2 e = min(i.uv, 1 - i.uv); float q = min(e.x, e.y) + (f.g - 0.5) * 0.05; al = smoothstep(0.0, 0.02, q); c *= 1 - 0.5 * smoothstep(0.06, 0.02, q); sm = lerp(_Smooth, 0.55, smoothstep(0.55, 0.7, b.r));
            #else
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); c *= t.rgb; al = t.a; half wr = smoothstep(0.72, 0.9, a.g * 0.6 + b.g * 0.4) * _Wear; al *= 1 - wr * 0.9; c *= 1 - 0.35 * _Wear * smoothstep(0.45, 0.9, b.r) ;
            #endif
                clip(al - 0.004); DSurf s; s.albedo = c; s.metal = 0; s.smooth = sm; s.ao = 1; s.emission = 0; s.n = n; s.sky = i.c.a; half4 o = DistrictLit(s, i.w, i.cs, i.fog); o.a = al; return o;
            }
            ENDHLSL
        }
    }
}

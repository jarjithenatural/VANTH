// The city in the valley, never closer than 90 m. HOUSES: vertex colour is the wall's or roof's colour, A how open the place is; UV0 metres; UV1.x kind
// (0 wall with windows, 1 roof, 2 plain), UV1.y burnt. GROUND, WATER, TREES (lumps of bare twigs, thinned out). Haze lies in the valley and drifts.
Shader "Vanth/DistrictCity"
{
    Properties
    {
        [KeywordEnum(Houses, Ground, Water, Trees)] _Mode("What", Float) = 0
        _Valley("Haze in the valley", Range(0,2)) = 1
        _Floor("Height of the valley floor", Float) = -93
        _Lit("Windows with a light", Range(0,0.05)) = 0.004
        [NoScaleOffset] _DisNoise("Noise", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+20" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "DistrictCore.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float _Mode, _Valley, _Floor, _Lit;
        CBUFFER_END
        float H2(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
        // share of a pixel (width w) around x that lies inside a..b of a repeating 0..1
        float Band(float x, float a, float b, float w) { w = max(w, 1e-4); return saturate((min(x + w * 0.5, b) - max(x - w * 0.5, a)) / w); }
        half Twigs(float2 uv, float d) { float4 a = SAMPLE_TEXTURE2D_LOD(_DisNoise, sampler_DisNoise, uv * 0.21, 0), b = SAMPLE_TEXTURE2D_LOD(_DisNoise, sampler_DisNoise, uv * 0.9, 0); return a.g * 0.6 + b.a * 0.4; }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local_fragment _MODE_HOUSES _MODE_GROUND _MODE_WATER _MODE_TREES
            #pragma multi_compile_fog
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float2 k : TEXCOORD1; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 uv : TEXCOORD2; half4 c : TEXCOORD3; half fog : TEXCOORD4; };
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = float4(i.uv, i.k); o.c = i.c; o.fog = ComputeFogFactor(o.cs.z); return o; }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.n) * (front ? 1 : -1), v = GetWorldSpaceNormalizeViewDir(i.w); float d = length(i.w - _WorldSpaceCameraPos); half4 big = Noise(i.w.xz * 0.0016), mid = Noise(i.w.xz * 0.011 + i.w.y * 0.013); half3 c = i.c.rgb, glow = 0; half open = i.c.a, gloss = 0;
            #if defined(_MODE_HOUSES)
                float2 uv = i.uv.xy; half burnt = i.uv.w; int kind = (int)(i.uv.z + 0.5); half4 dirt = Noise(uv * float2(0.031, 0.013) + 0.2);
                if (kind == 0)
                {
                    c *= 0.72 + 0.5 * dirt.r; float2 q = uv / float2(2.7, 3.3), id = floor(q), f = frac(q), w = fwidth(q); float s = H2(id + 7), t = H2(id * 1.7 + 31); bool shop = id.y < 1;
                    float x0 = shop ? 0.10 : 0.29, x1 = shop ? 0.90 : 0.71, y0 = shop ? 0.10 : 0.24, y1 = shop ? 0.78 : 0.80; float hole = Band(f.x, x0, x1, w.x) * Band(f.y, y0, y1, w.y) * step(0, uv.y); float rim = Band(f.x, x0 - 0.05, x1 + 0.05, w.x) * Band(f.y, y0 - 0.05, y1 + 0.06, w.y) - hole; float seen = saturate(1.6 - max(w.x, w.y) * 1.5);
                    half3 pane = lerp(half3(0.020, 0.023, 0.026), half3(0.085, 0.092, 0.098), t * t * (1 - burnt)); pane = lerp(pane, half3(0.20, 0.18, 0.15), step(0.90, s) * (1 - burnt)); half black = smoothstep(0.40, 0.62, burnt + (dirt.g - 0.5) * 0.6); pane = lerp(pane, 0.008, black);
                    half soot = black * saturate(Band(f.x, x0 - 0.10, x1 + 0.10, max(w.x, 0.2)) * smoothstep(y1 - 0.1, y1 + 0.02, f.y) + smoothstep(0.15, 0, f.y) * 0.8) ; c = lerp(c, c * 0.18, saturate(soot * 0.85 + black * 0.30)); c *= 1 + 0.22 * rim * seen * (1 - black); c *= 1 - 0.18 * Band(f.y, 0.0, 0.05, w.y) * seen;
                    float mean = (x1 - x0) * (y1 - y0) * step(0, uv.y); c = lerp(lerp(c, 0.035, mean), lerp(c, pane, hole), seen); glow = step(1 - _Lit, s) * (1 - black) * lerp(mean, hole, seen) * half3(1.0, 0.70, 0.40) * 0.55; gloss = hole * seen * (1 - black) * 0.8;
                }
                else if (kind == 1)
                {
                    half4 r = Noise(uv * float2(0.05, 0.05)), g2 = Noise(uv * float2(0.23, 0.31)); c *= 0.62 + 0.62 * r.r; c *= 0.86 + 0.28 * g2.a; float w = fwidth(uv.y); c *= 1 - 0.35 * Band(frac(uv.y / 0.9), 0, 0.12, w / 0.9) * saturate(1.3 - w * 2.2); half lost = smoothstep(0.66 - burnt * 0.22, 0.69 - burnt * 0.22, r.g * 0.6 + g2.g * 0.4); c = lerp(c, half3(0.014, 0.013, 0.012), lost * step(0.03, burnt)); c = lerp(c, c * 0.35, saturate(burnt - 0.3)); gloss = 0.12;
                }
                else { c *= 0.75 + 0.5 * dirt.g; }
            #elif defined(_MODE_GROUND)
                half4 near = Noise(i.w.xz * 0.045); half town = smoothstep(14, 6, i.w.y - _Floor) ; half3 street = half3(0.088, 0.087, 0.084) * (0.7 + 0.6 * mid.r); half3 field = lerp(half3(0.066, 0.060, 0.040), half3(0.050, 0.045, 0.034), mid.g) * (0.7 + 0.6 * near.r); half3 wood = half3(0.022, 0.021, 0.017); float up = i.w.y + 40; field = lerp(field, wood, smoothstep(0.50, 0.60, big.g * 0.6 + mid.r * 0.4)); c = lerp(field, street, max(town, smoothstep(0.58, 0.44, big.r) * smoothstep(120, 20, up) * step(200, d))); c = lerp(c, c * 0.55, smoothstep(0.52, 0.7, near.g) * 0.8); open = 0.75 + 0.25 * near.r;
            #elif defined(_MODE_TREES)
                half tw = Twigs(i.uv.xy, d); half rim = saturate(dot(n, v)); clip(tw + rim * 0.55 - 0.62 + saturate(d / 3000) * 0.12); c *= 0.6 + 0.8 * tw; n = normalize(n + float3(0, 0.6, 0));
            #endif
                Light sun = GetMainLight(); half3 light = SampleSH(n) * (open * 0.8 + open * open * 0.2) + sun.color * saturate(dot(n, sun.direction)) * open * open * 0.55; half3 o = c * light + glow;
            #if defined(_MODE_WATER)
                float t = _Time.y; float2 p = i.w.xz; half4 a1 = Noise(p * 0.017 + t * float2(0.0030, 0.0012)), a2 = Noise(p * 0.0061 - t * float2(0.0008, 0.0011)), a3 = Noise(p * float2(0.0016, 0.0042)); float wave = saturate(1 - d / 2600); n = normalize(float3((a1.r - 0.5) * 0.09 * wave, 1, (a1.g - 0.5) * 0.12 * wave)); half fr = 0.03 + 0.97 * pow(1 - saturate(dot(n, v)), 4.2); half3 r = reflect(-v, n); r.y = abs(r.y) + 0.03; half3 sky = GlossyEnvironmentReflection(r, 0.12 + 0.35 * smoothstep(0.45, 0.65, a2.r), 1.0h); o = half3(0.020, 0.024, 0.023) * SampleSH(float3(0, 1, 0)) + sky * fr * (0.62 + 0.38 * smoothstep(0.35, 0.7, a3.r)); 
                // what stands on the far bank mirrors in the river: from up here that is most of it
                float slope = abs(v.y) / max(length(v.xz), 0.01); float high = (i.uv.y + 92 + (a1.r - 0.5) * 60 * wave + (a2.g - 0.5) * 30) * slope, col = i.uv.x / 17 + (a1.g - 0.5) * 0.4, k = H2(float2(floor(col), 3)); float roof = 10 + 13 * k + 26 * step(0.965, k); half3 shore = lerp(half3(0.030, 0.031, 0.032), half3(0.085, 0.080, 0.072), H2(float2(floor(col), 9))) * SampleSH(float3(0, 0.3, 0)) * 1.1; o = lerp(o * 0.92, shore, smoothstep(roof + 2.5, roof - 2.5, high) * 0.78 * fr / (fr + 0.12));
            #else
                o += GlossyEnvironmentReflection(reflect(-v, n), 0.25, 1.0h) * gloss * (0.04 + 0.6 * pow(1 - saturate(dot(n, v)), 5)) * open;
            #endif
                // haze lies low and drifts in banks
                half bank = Noise(i.w.xz * 0.00055 + _Time.y * 0.00035).r * 0.7 + Noise(i.w.xz * 0.0021 - _Time.y * 0.0005).g * 0.5; float low = exp(-max(0, i.w.y - _Floor) / 34.0); half hz = 1 - exp(-d * 0.00052 * low * _Valley * (0.25 + 1.5 * bank)); o = lerp(o, HazeTo(i.w - _WorldSpaceCameraPos) * (0.90 + 0.16 * bank), hz);
                return half4(Air(o, i.w, i.fog), 1);
            }
            ENDHLSL
        }
        Pass { Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vd
            #pragma fragment Fd
            #pragma shader_feature_local_fragment _MODE_HOUSES _MODE_GROUND _MODE_WATER _MODE_TREES
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
            V Vd(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
            half Fd(V i, bool front : SV_IsFrontFace) : SV_Target
            {
            #if defined(_MODE_TREES)
                float d = length(i.w - _WorldSpaceCameraPos); float3 n = normalize(i.n) * (front ? 1 : -1); clip(Twigs(i.uv, d) + saturate(dot(n, GetWorldSpaceNormalizeViewDir(i.w))) * 0.55 - 0.62 + saturate(d / 3000) * 0.12);
            #endif
                return i.cs.z;
            }
            ENDHLSL }
    }
}

// A closed, dirty overcast: two layers of cloud that creep, heavier overhead, a pale strip where the city's haze begins.
// Below the horizon and right above it the sky is the colour of the fog, so the far hills end in it without a line.
Shader "Vanth/DistrictSky"
{
    Properties
    {
        _Haze("Haze (the fog colour)", Color) = (0.565,0.58,0.592,1)
        _Pale("Thin cloud", Color) = (0.64,0.652,0.665,1)
        _Dark("Heavy cloud", Color) = (0.375,0.388,0.408,1)
        _Soot("Soot over the city", Color) = (0.40,0.385,0.37,1)
        _Scale("Cloud size", Float) = 0.55
        _Drift("Drift", Vector) = (0.006,0.003,0,0)
        _City("Towards the city (world)", Vector) = (-1,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Haze, _Pale, _Dark, _Soot; float4 _Drift, _City; float _Scale;
            CBUFFER_END
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformObjectToHClip(i.p.xyz); o.d = i.p.xyz; return o; }
            float h(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float n(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(h(i), h(i + float2(1,0)), f.x), lerp(h(i + float2(0,1)), h(i + 1), f.x), f.y); }
            float fbm(float2 p, int o) { float s = 0, a = 0.5; for (int i = 0; i < o; i++) { s += a * n(p); p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p) + 7.3; a *= 0.5; } return s; }
            half4 frag(V i) : SV_Target
            {
                // the underside of a closed cloud cover: large slow masses, folded; the side of every fold that faces the hidden sun is lighter
                float3 d = normalize(i.d); float y = d.y; float2 p = d.xz / (max(y, 0) + 0.17) * _Scale; float2 t = _Time.y * _Drift.xy; float2 sunny = normalize(_MainLightPosition.xz + 1e-4);
                float big = fbm(p * 0.42 + t * 0.6 + 3.1, 3); float2 fold = float2(fbm(p * 0.95 - t * 1.2 + 11, 3), fbm(p * 0.95 + t + 27, 3)); float2 q = p * 1.25 + fold * 1.7 + t * 1.6; float body = fbm(q, 6), next = fbm(q + sunny * 0.16, 4);
                float c = smoothstep(0.30, 0.74, big * 0.50 + body * 0.56); float relief = clamp((next - body) * 1.5 + 0.02, -0.14, 0.16);
                half3 col = lerp(_Pale.rgb, _Dark.rgb, c) * (1 + relief * (0.6 + 0.8 * c)); col *= lerp(1.04, 0.86, smoothstep(0.15, 0.95, y));
                float city = saturate(dot(normalize(d.xz + 1e-4), _City.xz)); col = lerp(col, _Soot.rgb, 0.45 * pow(city, 3) * (1 - smoothstep(0.05, 0.42, y)) * (0.35 + 0.65 * body));
                half k = dot(normalize(d.xz + 1e-4), sunny) * 0.5 + 0.5; half3 haze = _Haze.rgb * lerp(half3(0.955, 0.965, 0.98), half3(1.055, 1.045, 1.02), k * k);      // the same as HazeTo in DistrictCore.hlsl
                col = lerp(haze, col, smoothstep(0.005, 0.24, y));
                col += (h(i.p.xy) - 0.5) / 255.0;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}

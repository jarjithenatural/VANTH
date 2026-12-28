// Glass one can look through: cars, the bus shelter, shop windows. Dust and rain marks take light, the sky mirrors in it; cracked panes have a web of
// breaks round a few hits. UV in metres. Vertex colour: B seed, A sky.
Shader "Vanth/DistrictGlass"
{
    Properties
    {
        [Toggle(_CRACKED)] _Cracked("Cracked", Float) = 0
        _Dust("Dust", Range(0,1)) = 0.45
        _Color("Colour of the glass (linear)", Vector) = (0.02,0.03,0.028,0.35)
        [NoScaleOffset] _DisNoise("Noise", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local_fragment _CRACKED
            #pragma multi_compile_fog
            #include "DistrictCore.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color; half _Dust, _Cracked;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; half4 c : TEXCOORD3; half fog : TEXCOORD4; };
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.c = i.c; o.fog = ComputeFogFactor(o.cs.z); return o; }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.n) * (front ? 1 : -1), v = GetWorldSpaceNormalizeViewDir(i.w); half4 a = Noise(i.uv * 0.33 + i.c.b * 7), f = Noise(i.uv * 1.9 + i.c.b); half dust = _Dust * (0.35 + 0.65 * a.r) * (0.7 + 0.5 * f.a) + _Dust * 0.5 * smoothstep(0.55, 0.9, Noise(float2(i.uv.x * 0.8, i.uv.y * 0.07)).b);
                half web = 0;
            #if defined(_CRACKED)
                [unroll] for (int k = 0; k < 2; k++)
                {
                    float2 h = float2(0.30 + 0.45 * frac(i.c.b * 13.7 + k * 0.61), 0.18 + 0.22 * frac(i.c.b * 29.1 + k * 0.37)); float2 d = i.uv - h; float r = length(d), an = atan2(d.y, d.x) + (0.10 * sin(r * 17 + k * 2) + 0.05 * sin(r * 53)) * r; float sp = 15; float s = abs(frac(an / TWO_PI * sp + 0.21 * sin(floor(an / TWO_PI * sp) * 7)) - 0.5) / sp * TWO_PI * r; float px = max(fwidth(i.uv.x), fwidth(i.uv.y));
                    web = max(web, (1 - smoothstep(0.0002, 0.0009 + px * 0.9, s)) * smoothstep(0.42, 0.03, r) * (0.45 + 0.55 * f.g)); float ring = abs(frac(r * 13 + 0.35 * sin(an * 5) + 0.2 * sin(an * 11)) - 0.5) / 13; web = max(web, (1 - smoothstep(0.0002, 0.0009 + px * 0.9, ring)) * smoothstep(0.17, 0.03, r) * 0.55); web = max(web, (1 - smoothstep(0.010, 0.022, r)));
                }
                web = saturate(web);
            #endif
                half fr = 0.07 + 0.93 * Pow4(1 - saturate(dot(n, v))) * (1 - saturate(dot(n, v))); half3 mir = GlossyEnvironmentReflection(reflect(-v, n), i.w, 0.05 + dust * 0.2, 1.0h, GetNormalizedScreenSpaceUV(i.cs)) * saturate(i.c.a * 1.2); half3 light = SampleSH(n) * i.c.a;
                half cover = saturate(_Color.w + dust * 0.75 + web * 0.8 + fr); half3 c = _Color.rgb * light; c = lerp(c, half3(0.26, 0.25, 0.22) * light, saturate(dust * 1.1)); c = lerp(c, half3(0.55, 0.57, 0.56) * light, web); c = c + mir * fr;
                return half4(Air(c / max(cover, 0.05) * cover, i.w, i.fog), cover);
            }
            ENDHLSL
        }
    }
}

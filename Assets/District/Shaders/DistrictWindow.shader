// A window with a room behind it. UV0 metres from the middle of the pane, UV1 half its size, UV2.x sky. Colour: R broken, G seed, B curtain, A lamp.
// The room is computed from the angle of view, so no window needs an interior. The casement is painted on the pane too: far away it replaces the
// modelled one.
Shader "Vanth/DistrictWindow"
{
    Properties
    {
        _Wood("Casement", Color) = (0.20,0.20,0.19,1)
        _Dust("Dirt on the glass", Range(0,1)) = 0.35
        [NoScaleOffset] _Inside("Wallpaper scan", 2D) = "gray" {}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
        [NoScaleOffset] _DisNoise("Noise", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "DistrictCore.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _Wood; half _Dust, _Cull;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT3
            #pragma multi_compile_fog
            TEXTURE2D(_Inside); SAMPLER(sampler_Inside);
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float2 hs : TEXCOORD1; float2 sk : TEXCOORD2; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 uv : TEXCOORD2; half4 c : TEXCOORD3; half2 fs : TEXCOORD4; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.w = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = float4(i.uv, i.hs); o.c = i.c; o.fs = half2(ComputeFogFactor(o.cs.z), i.sk.x); return o; }
            float h1(float n) { return frac(sin(n * 91.17) * 43758.5453); }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n); float3 up = float3(0, 1, 0), rt = normalize(cross(n, up)); float3 vw = normalize(i.w - _WorldSpaceCameraPos); float2 p = i.uv.xy, hs = i.uv.zw; float sd = i.c.g, br = i.c.r; float px = max(fwidth(p.x), fwidth(p.y));
                // UV x runs along the wall in either sense: take the one of this face
                float3 dx = ddx(i.w), dy = ddy(i.w); float2 ux = ddx(p), uy = ddy(p); float det = ux.x * uy.y - ux.y * uy.x; float3 T = (dx * uy.y - dy * ux.y) * (det < 0 ? -1 : 1); T = dot(T, T) > 1e-20 ? normalize(T) : rt; float3 rd = float3(dot(vw, T), vw.y, max(dot(vw, -n), 0.04));
                // the room: 3 to 4 m wide, floor 72 cm under the sill
                float wL = 1.3 + h1(sd * 7) * 0.8, wR = 1.3 + h1(sd * 13) * 0.8, dp = 3.2 + h1(sd * 19) * 1.6; float3 lo = float3(-wL, -hs.y - 0.72, 0), hi = float3(wR, hs.y + 0.30, dp); float3 o = float3(p, 0.03); float3 tt = (float3(rd.x > 0 ? hi.x : lo.x, rd.y > 0 ? hi.y : lo.y, dp) - o) / (abs(rd) < 1e-4 ? 1e-4 : rd); float tm = min(tt.x, min(tt.y, tt.z)); float3 q = o + rd * tm;
                half burnt = step(0.93, br); half3 pal[4] = { half3(0.42, 0.40, 0.33), half3(0.33, 0.37, 0.35), half3(0.45, 0.36, 0.30), half3(0.36, 0.38, 0.42) }; half3 paper = pal[(int)(sd * 3.99)]; float2 wu = tm == tt.x ? q.zy : q.xy; half3 room; float lod = clamp(log2(px * 1200), 0, 8);
                if (tm == tt.y) { room = rd.y > 0 ? half3(0.5, 0.49, 0.46) : half3(0.16, 0.12, 0.085) * (0.75 + 0.5 * step(0.5, frac(q.x * 4.5))); }
                else { room = paper * (0.92 + 0.08 * step(0.5, frac(wu.x * 5))) * SAMPLE_TEXTURE2D_LOD(_Inside, sampler_Inside, wu * 0.5, lod).rgb * 1.7; if (tm == tt.z) { float2 d = abs(q.xy - float2((h1(sd * 31) - 0.5) * 1.4, lo.y + 1.02)); if (d.x < 0.42 && d.y < 1.02) room = half3(0.05, 0.045, 0.04); float2 c = q.xy - float2((h1(sd * 47) - 0.5) * 1.8, lo.y); if (abs(c.x) < 0.5 && c.y < 1.9 && h1(sd * 53) > 0.45) room = half3(0.13, 0.085, 0.055) * (0.8 + 0.2 * step(0.02, abs(c.x))); } }
                float reach = 1 / (1 + 0.55 * q.z * q.z + 0.35 * abs(q.x)); room *= reach * (tm == tt.y && rd.y < 0 ? 1.3 : 1.0) * 0.62; room = lerp(room, half3(0.004, 0.004, 0.004) + room * 0.05, burnt);
                half3 lamp = i.c.a * half3(1.0, 0.62, 0.30) * 0.20 * (0.5 + reach); 
                // curtains, thin and grey
                float side = abs(p.x) / hs.x; half cu = i.c.b; float cover = cu > 0.95 ? 1 : cu; float fold = Noise(float2(p.x * 0.9 + sd * 5, sd)).g; float edge = 1 - cover + (fold - 0.5) * 0.10 + (p.y / hs.y) * 0.05 * cover; half on = cu > 0.02 ? smoothstep(edge - px, edge + px, side) * step(-hs.y * (0.6 + 0.5 * h1(sd * 71)), p.y) : 0; half shade = 0.55 + 0.45 * sin(p.x * 62 + fold * 9); half3 cloth = lerp(half3(0.42, 0.40, 0.35), half3(0.30, 0.31, 0.30), h1(sd * 5)) * (0.55 + 0.4 * shade) * 0.42;
                room = lerp(room, cloth, on * (1 - burnt)); lamp *= 1 + on * 0.6;
                // panes and what is left of them: a hole grows from a point in each pane and ends in straight splinters
                float zt = -hs.y + 2 * hs.y * 0.70; bool narrow = hs.x < 0.62; float cell = p.y > zt ? (narrow ? step(0, p.x) : 5) : (narrow ? step(0, p.x) + 7 : floor((p.x + hs.x) / (hs.x * 0.6667)) + 11); float hs1 = h1(cell * 3.7 + sd * 17); float2 c0 = narrow ? float2((step(0, p.x) - 0.5) * hs.x, p.y > zt ? (zt + hs.y) * 0.5 : (zt - hs.y) * 0.5) : float2(p.y > zt ? 0 : (floor((p.x + hs.x) / (hs.x * 0.6667)) - 1) * hs.x * 0.6667, p.y > zt ? (zt + hs.y) * 0.5 : (zt - hs.y) * 0.5);
                float2 d0 = p - c0 - (float2(h1(hs1 * 11), h1(hs1 * 23)) - 0.5) * 0.2; float an = atan2(d0.y, d0.x), sec = 11 + floor(hs1 * 6); float a0 = floor((an + PI) / TWO_PI * sec), af = frac((an + PI) / TWO_PI * sec); float r0 = h1(a0 + hs1 * 97), r1 = h1(fmod(a0 + 1, sec) + hs1 * 97); float rad = length(d0) / (0.10 + 0.62 * lerp(r0, r1, af)); bool gone = hs1 < br * 1.1; float hole = gone ? 1 - smoothstep(0.94, 0.94 + px * 6, rad * lerp(1.7, 0.62, saturate(br))) : 0; hole = max(hole, burnt * step(0.12, hs1)); float crack = gone ? (1 - smoothstep(0.0, 0.012 + px * 2, abs(af - 0.0) * length(d0) * 0.55)) * (1 - hole) : 0;
                half dirt = _Dust * (0.35 + 0.65 * Noise(p * 0.31 + sd * 9).r) * saturate(0.55 + 0.45 * (1 - p.y / hs.y)); half3 film = half3(0.30, 0.29, 0.27);
                // the casement
                float2 b = hs - abs(p); float bar = min(b.x, min(b.y, abs(p.y - zt) + 0.022)); float mu = narrow ? abs(p.x) + 0.022 : (p.y < zt ? abs(abs(p.x) - hs.x * 0.333) + 0.022 : 1); bar = min(bar, mu); half fr = (1 - smoothstep(0.052 - px, 0.052 + px, bar)) * (1 - burnt * 0.7);
                half3 r = reflect(vw, n + float3(Noise(p * 0.12 + cell * 0.3 + sd).r - 0.5, Noise(p * 0.12 + cell * 0.7).g - 0.5, 0) * 0.035); half fres = 0.15 + 0.85 * Pow4(1 - saturate(dot(-vw, n))) * (1 - saturate(dot(-vw, n))); half3 mir = GlossyEnvironmentReflection(r, i.w, 0.05, 1.0h, GetNormalizedScreenSpaceUV(i.cs)) * saturate(i.fs.y * 1.25);
                half3 light = SampleSH(n) * i.fs.y; half glass = 1 - hole; half3 col = room * light * 1.25 + lamp * (1 - burnt); col = lerp(col, film * light, dirt * glass * 0.55); col = col * (1 - fres * glass) + mir * fres * glass * (1 - dirt * 0.4) + crack * light * 0.25;
                half3 wood = _Wood.rgb * (0.7 + 0.6 * Noise(p * 0.7 + sd).g) * light * lerp(1, 0.18, burnt); col = lerp(col, wood, fr);
            #if defined(_SCREEN_SPACE_OCCLUSION)
                col *= SampleAmbientOcclusion(GetNormalizedScreenSpaceUV(i.cs));
            #endif
                return half4(Air(col, i.w, i.fs.x), 1);
            }
            ENDHLSL
        }

        Pass { Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowV
            #pragma fragment ShadowF
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "DistrictPasses.hlsl"
            ENDHLSL }
        Pass { Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthV
            #pragma fragment DepthF
            #pragma multi_compile_instancing
            #include "DistrictPasses.hlsl"
            ENDHLSL }
        Pass { Name "DepthNormals" Tags { "LightMode"="DepthNormals" } ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthV
            #pragma fragment NormalF
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
            #include "DistrictPasses.hlsl"
            ENDHLSL }
    }
}

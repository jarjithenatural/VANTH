// Walls, stone, wood, metal, roofs of the district. Texture coordinates are metres. Vertex colour: R damage, G soot, B tone of the piece, A sky.
// Two scans: the sound surface and what lies under it (brick under render, raw brick under dirt). Damage, noise and the scan's own height decide
// where the upper one has come off, so the edge follows real flakes.
Shader "Vanth/DistrictSurface"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Colour", 2D) = "gray" {}
        [NoScaleOffset][Normal] _NormalMap("Normal", 2D) = "bump" {}
        [NoScaleOffset] _MaskMap("Mask (occlusion, roughness, height)", 2D) = "gray" {}
        _Tint("Tint (linear)", Vector) = (1,1,1,1)
        _Tile("Metres per tile", Float) = 2
        _Bump("Normal strength", Range(0,2)) = 1
        _Rough("Roughness", Range(0,1.6)) = 1
        _Metal("Metal", Range(0,1)) = 0
        _Keep("Colour kept", Range(0,1.5)) = 1
        [Toggle(_OWNMASK)] _OwnMask("Own unwrap, blue of the mask is metal", Float) = 0
        [Toggle(_UNDER)] _Under("Something under it", Float) = 0
        [NoScaleOffset] _BaseMap2("Under: colour", 2D) = "gray" {}
        [NoScaleOffset][Normal] _NormalMap2("Under: normal", 2D) = "bump" {}
        [NoScaleOffset] _MaskMap2("Under: mask", 2D) = "gray" {}
        _Tint2("Under: tint (linear)", Vector) = (1,1,1,1)
        _Tile2("Under: metres per tile", Float) = 2
        _Loss("How much has come off without damage", Range(0,1)) = 0.1
        [Toggle(_JOINTS)] _Joints("Cut joints", Float) = 0
        _Block("Block: width, height, joint, depth", Vector) = (0.9, 0.45, 0.022, 1)
        [Toggle(_SLABS)] _Slabs("Slabs per tile, each laid at random (0 = off)", Float) = 0
        _Streak("Rain streaks", Range(0,1)) = 0.4
        _Grime("Grime", Range(0,1)) = 0.4
        _Wet("Damp on top faces", Range(0,1)) = 0.3
        _Vary("Difference from piece to piece", Range(0,1)) = 0.15
        _Emit("Light of its own (linear)", Vector) = (0,0,0,0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
        [NoScaleOffset] _DisNoise("Noise", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "DistrictCore.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _Tint, _Tint2, _Emit; float4 _Block; float _Tile, _Tile2; half _Bump, _Rough, _Metal, _Keep, _Loss, _Streak, _Grime, _Wet, _Vary, _Cull, _OwnMask, _Slabs;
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
            #pragma shader_feature_local_vertex _ _SWAY_CLOTH _SWAY_TREE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT3
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _UNDER
            #pragma shader_feature_local_fragment _JOINTS
            #pragma shader_feature_local_fragment _OWNMASK
            #pragma shader_feature_local_fragment _SLABS
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_NormalMap); TEXTURE2D(_MaskMap); TEXTURE2D(_BaseMap2); TEXTURE2D(_NormalMap2); TEXTURE2D(_MaskMap2);
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; half4 c : TEXCOORD3; half fog : TEXCOORD4; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.w = Moved(i.p.xyz); o.cs = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.c = i.c; o.fog = ComputeFogFactor(o.cs.z); return o; }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.n) * (front ? 1 : -1), T, B; Frame(i.w, n, i.uv, T, B); half flat = abs(n.y);
                float2 pl = flat > 0.7 ? i.w.xz : float2(i.w.x + i.w.z, i.w.y); half4 slow = Noise(pl * 0.043 + i.c.b * 3.1), mid = Noise(pl * 0.21 + 0.37), fine = Noise(i.uv * 1.7);
                float2 uv = i.uv / _Tile; half4 broad = Noise(float2(i.w.x + i.w.z * 0.83, i.w.z - i.w.y * 1.3) * 0.0125 + 0.11); half3 slab = 0;
            #if defined(_SLABS)
                // the scan is a square of slabs: every slab laid here is another one of them, a little lighter or darker, sunk or tipped
                float2 dx = ddx(uv), dy = ddy(uv), cell = floor(uv * _Slabs); float3 rnd = frac(sin(float3(dot(cell, float2(127.1, 311.7)), dot(cell, float2(269.5, 183.3)), dot(cell, float2(419.2, 371.9)))) * 43758.5453); uv = (floor(rnd.xy * _Slabs) + frac(uv * _Slabs)) / _Slabs; slab = rnd - 0.5;
                half3 c = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uv, dx, dy).rgb; half3 m = SAMPLE_TEXTURE2D_GRAD(_MaskMap, sampler_BaseMap, uv, dx, dy).rgb; half3 t = UnpackN(SAMPLE_TEXTURE2D_GRAD(_NormalMap, sampler_BaseMap, uv, dx, dy), _Bump);
                float2 rim = 0.5 - abs(frac(i.uv / _Tile * _Slabs) - 0.5); float gap = min(rim.x, rim.y) * _Tile / _Slabs, wpx = max(fwidth(i.uv.x), fwidth(i.uv.y)); half joint = (1 - smoothstep(0.004, 0.012 + 0.012 * mid.g + wpx, gap)) * saturate(1.3 - wpx * 25); t.xy += slab.xy * 0.045 * saturate(1 - wpx * 12);
                c *= 1 + slab.z * 0.26 + slab.x * 0.10; m.r *= 1 - joint * 0.35;
            #else
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb; half3 m = SAMPLE_TEXTURE2D(_MaskMap, sampler_BaseMap, uv).rgb; half3 t = UnpackN(SAMPLE_TEXTURE2D(_NormalMap, sampler_BaseMap, uv), _Bump); half joint = 0;
            #endif
                c = Sat(c, _Keep) * _Tint.rgb; half rough = saturate(m.g * _Rough), ao = m.r, metal = _Metal;
            #if defined(_OWNMASK)
                metal = m.b * _Metal;
            #endif
                c *= 1 + _Vary * (i.c.b * 2 - 1) + (slow.r - 0.5) * 0.45 + (broad.r - 0.5) * 0.30; c *= lerp(half3(1.035, 1.0, 0.95), half3(0.965, 1.0, 1.04), broad.g); rough = saturate(rough + (mid.r - 0.5) * 0.16 + slab.z * 0.12);
            #if defined(_JOINTS)
                if (flat < 0.5)
                {
                    float row = floor(i.uv.y / _Block.y); float2 q = float2(i.uv.x + frac(row * 0.5) * _Block.x, i.uv.y); float2 e = abs(frac(q / _Block.xy) - 0.5) * _Block.xy; float2 d = _Block.xy * 0.5 - e; float w = max(fwidth(i.uv.x), fwidth(i.uv.y));
                    float2 g = 1 - smoothstep(_Block.z * (0.45 + 0.5 * fine.g), _Block.z + 0.010 + w, d); float2 s = sign(frac(q / _Block.xy) - 0.5) * g * (1 - g) * 4; half k = max(g.x, g.y) * saturate(1.4 - w * 14); t.xy += s * _Block.w * saturate(1 - w * 20); t = normalize(t); k *= 0.45 + 0.55 * mid.g; c *= 1 - 0.34 * k; ao *= 1 - 0.45 * k;
                    float2 id = floor(q / _Block.xy); c *= 1 + (frac(sin(dot(id, float2(12.98, 78.23))) * 43758.5) - 0.5) * 0.14;
                }
            #endif
            #if defined(_UNDER)
                float2 u2 = i.uv / _Tile2; half3 c2 = Sat(SAMPLE_TEXTURE2D(_BaseMap2, sampler_BaseMap, u2).rgb, _Keep) * _Tint2.rgb; half3 m2 = SAMPLE_TEXTURE2D(_MaskMap2, sampler_BaseMap, u2).rgb; half3 t2 = UnpackN(SAMPLE_TEXTURE2D(_NormalMap2, sampler_BaseMap, u2), 1.2);
                half h = mid.g * 0.55 + slow.g * 0.30 + (1 - m.b) * 0.15 + fine.a * 0.06 - 0.03; half need = 1 - saturate(_Loss * 0.55 + i.c.r * 0.92); half wide = 0.015 + fwidth(h); half off = smoothstep(need - wide, need + wide, h); half lip = smoothstep(need - 0.045 - wide, need, h) * (1 - off);
                c = lerp(c * (1 + lip * 0.22), c2 * (0.80 + 0.2 * smoothstep(need, need + 0.08, h)), off); t = normalize(lerp(t, t2, off)); rough = lerp(rough, m2.g, off); ao = lerp(ao, m2.r * (0.7 + 0.3 * smoothstep(need, need + 0.05, h)), off);
                float2 dh = float2(ddx(h), ddy(h)); t.xy += float2(dot(dh, float2(ddx(i.uv.x), ddy(i.uv.x))), dot(dh, float2(ddx(i.uv.y), ddy(i.uv.y)))) * 0; 
            #else
                c *= 1 - i.c.r * 0.35 * mid.g;
            #endif
                // rain has carried the dirt down the wall; under ledges and near the ground it stays
                half st = Noise(float2(pl.x * 0.17, pl.y * 0.021)).b * 0.7 + Noise(float2(pl.x * 0.61 + 0.3, pl.y * 0.047)).g * 0.3; half dirt = saturate((st - 0.565) * 3.0) * smoothstep(0.42, 0.8, slow.g * 0.6 + mid.r * 0.4) * _Streak * (1 - flat) + _Grime * saturate(1.05 - i.c.a) * (0.45 + 0.55 * mid.r) + _Grime * i.c.r * 0.35 * slow.g; 
                // the first half metre above the ground: mud splashed up by rain, longer in some places; in the joints of a pavement earth and a little moss
                float up = Above(i.w); half splash = saturate(1 - up / (0.16 + 0.55 * mid.r + 0.25 * slow.g)) * saturate((1 - flat) * 1.6) * step(-0.6, up) * saturate(i.c.a * 5); splash *= splash * (0.55 + 0.45 * fine.g) + 0.35 * splash; dirt = saturate(dirt + splash * 0.75);
                // what lies open to the sky above head height is never washed clean: roofs, ledges, balcony slabs
                half roof = smoothstep(0.7, 0.95, n.y) * smoothstep(1.7, 2.3, up) * smoothstep(0.35, 0.8, i.c.a); dirt = saturate(dirt + roof * (0.50 + 0.35 * mid.r + 0.25 * slow.g)); c *= 1 - roof * (0.30 + 0.22 * broad.r);
                half used = 0;
            #if defined(_SLABS)
                used = saturate((mid.g * 0.6 + slow.r * 0.55 - 0.52) * 3.2) * saturate(i.c.a * 4); dirt = saturate(dirt + used * 0.50 + joint * 0.15); half full = smoothstep(0.35, 0.7, slow.g * 0.6 + mid.b * 0.4); c = lerp(c, lerp(half3(0.17, 0.155, 0.13), half3(0.075, 0.076, 0.046), full), joint * 0.6 * saturate(i.c.a * 3));      // dust in the joints here, moss there
            #endif
                c = lerp(c, c * half3(0.42, 0.40, 0.37), dirt); rough = lerp(rough, 0.92, dirt * 0.6);
                half soot = saturate(i.c.g * 1.5 - (1 - mid.r) * 0.75 * (1 - i.c.g) - 0.06) ; soot *= 0.72 + 0.28 * fine.g; c = lerp(c, half3(0.016, 0.0155, 0.015), soot * 0.94); rough = lerp(rough, 0.95, soot); metal *= 1 - soot;
                half damp = _Wet * saturate(n.y * 1.4 - 0.3) * smoothstep(0.42, 0.72, slow.r * 0.6 + mid.r * 0.5) * saturate(i.c.a * 3); c *= 1 - damp * 0.40; rough = lerp(rough, 0.42 - 0.10 * fine.a, damp * 0.75); t = normalize(lerp(t, half3(0, 0, 1), damp * 0.5));
                DSurf s; s.albedo = c; s.metal = metal; s.smooth = 1 - rough; s.ao = ao; s.emission = _Emit.rgb; s.n = Tilt(n, T, B, t); s.sky = i.c.a; return DistrictLit(s, i.w, i.cs, i.fog);
            }
            ENDHLSL
        }

        Pass { Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowV
            #pragma fragment ShadowF
            #pragma multi_compile_instancing
            #pragma shader_feature_local_vertex _ _SWAY_CLOTH _SWAY_TREE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "DistrictPasses.hlsl"
            ENDHLSL }
        Pass { Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthV
            #pragma fragment DepthF
            #pragma multi_compile_instancing
            #pragma shader_feature_local_vertex _ _SWAY_CLOTH _SWAY_TREE
            #include "DistrictPasses.hlsl"
            ENDHLSL }
        Pass { Name "DepthNormals" Tags { "LightMode"="DepthNormals" } ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthV
            #pragma fragment NormalF
            #pragma multi_compile_instancing
            #pragma shader_feature_local_vertex _ _SWAY_CLOTH _SWAY_TREE
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
            #include "DistrictPasses.hlsl"
            ENDHLSL }
    }
}

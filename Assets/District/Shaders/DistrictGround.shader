// The ground: asphalt (sound and broken), mud, rubble dust and dead grass, placed by vertex colour R G B, laid out over the world. Rain stands in
// the low spots of the asphalt and the mud. A is how much sky the place sees.
Shader "Vanth/DistrictGround"
{
    Properties
    {
        [NoScaleOffset] _A0("Asphalt", 2D) = "gray" {} [NoScaleOffset][Normal] _A1("Asphalt normal", 2D) = "bump" {} [NoScaleOffset] _A2("Asphalt mask", 2D) = "gray" {}
        [NoScaleOffset] _B0("Broken road", 2D) = "gray" {} [NoScaleOffset][Normal] _B1("Broken road normal", 2D) = "bump" {} [NoScaleOffset] _B2("Broken road mask", 2D) = "gray" {}
        [NoScaleOffset] _M0("Mud", 2D) = "gray" {} [NoScaleOffset][Normal] _M1("Mud normal", 2D) = "bump" {} [NoScaleOffset] _M2("Mud mask", 2D) = "gray" {}
        [NoScaleOffset] _G0("Grass", 2D) = "gray" {} [NoScaleOffset][Normal] _G1("Grass normal", 2D) = "bump" {} [NoScaleOffset] _G2("Grass mask", 2D) = "gray" {}
        [NoScaleOffset] _D0("Rubble", 2D) = "gray" {} [NoScaleOffset][Normal] _D1("Rubble normal", 2D) = "bump" {} [NoScaleOffset] _D2("Rubble mask", 2D) = "gray" {}
        [NoScaleOffset] _L0("Dead leaves", 2D) = "gray" {}
        _Tiles("Metres per tile: asphalt, broken, mud, grass", Vector) = (4.04, 2.2, 1.9, 2.0)
        _TintA("Asphalt tint (linear)", Vector) = (0.44,0.44,0.445,1) _TintM("Mud tint (linear)", Vector) = (0.62,0.59,0.55,1) _TintG("Grass tint (linear)", Vector) = (1.45,1.38,1.25,1) _TintD("Rubble tint (linear)", Vector) = (0.62,0.60,0.57,1)
        _Puddle("Standing water", Range(0,1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
        [NoScaleOffset] _DisNoise("Noise", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "DistrictCore.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _Tiles; half4 _TintA, _TintM, _TintG, _TintD; half _Puddle, _Cull;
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
            TEXTURE2D(_A0); SAMPLER(sampler_A0); TEXTURE2D(_A1); TEXTURE2D(_A2); TEXTURE2D(_B0); TEXTURE2D(_B1); TEXTURE2D(_B2); TEXTURE2D(_M0); TEXTURE2D(_M1); TEXTURE2D(_M2); TEXTURE2D(_G0); TEXTURE2D(_G1); TEXTURE2D(_G2); TEXTURE2D(_D0); TEXTURE2D(_D1); TEXTURE2D(_D2); TEXTURE2D(_L0);
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; half4 c : TEXCOORD2; half fog : TEXCOORD3; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.w = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.fog = ComputeFogFactor(o.cs.z); return o; }
            // a scan laid out twice, shifted, and swapped in drifting patches: no spot comes back every two metres
            void Lay(Texture2D C, Texture2D N, Texture2D M, float2 uv, float4 o, half k, out half3 c, out half3 t, out half3 m)
            {
                float2 dx = ddx(uv), dy = ddy(uv); half3 c0 = C.SampleGrad(sampler_A0, uv + o.xy, dx, dy).rgb, c1 = C.SampleGrad(sampler_A0, uv + o.zw, dx, dy).rgb; k = smoothstep(0.2, 0.8, k - 0.4 * (Lum(c0) - Lum(c1)));
                c = lerp(c0, c1, k); m = lerp(M.SampleGrad(sampler_A0, uv + o.xy, dx, dy).rgb, M.SampleGrad(sampler_A0, uv + o.zw, dx, dy).rgb, k); t = UnpackN(lerp(N.SampleGrad(sampler_A0, uv + o.xy, dx, dy), N.SampleGrad(sampler_A0, uv + o.zw, dx, dy), k), 1);
            }
            #define LAY(on, X, uv, c, t, m) half3 c = 0, m = half3(1, 1, 0), t = half3(0, 0, 1); [branch] if (on) Lay(X##0, X##1, X##2, uv, o, sw, c, t, m)
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n); float2 p = i.w.xz; half4 slow = Noise(p * 0.021), mid = Noise(p * 0.13 + 0.3), fine = Noise(p * 0.9), broad = Noise(p * 0.0068 + 0.4); half far = saturate(length(i.w - _WorldSpaceCameraPos) / 60);
                float turn = Noise(p * 0.031 + 0.17).r * 9; float a0 = floor(turn); half sw = turn - a0; float4 o = sin(float4(3, 7, 3, 7) * float4(a0, a0, a0 + 1, a0 + 1)); half3 w = i.c.rgb; half4 k = half4(w.r, w.g, w.b, saturate(1 - w.r - w.g));
                half brk = smoothstep(0.46, 0.66, slow.g * 0.55 + mid.g * 0.50);
                LAY(k.x > 0.004, _A, p / _Tiles.x, ca, ta, ma); LAY(k.x > 0.004, _B, p / _Tiles.y, cb, tb, mb); LAY(k.y > 0.004 || k.w > 0.004, _M, p / _Tiles.z, cm, tm, mm); LAY(k.w > 0.004, _G, p / _Tiles.w, cg, tg, mg); LAY(k.z > 0.004, _D, p / 2.0, cd, td, md); half3 cl = SAMPLE_TEXTURE2D(_L0, sampler_A0, p / 1.5 + o.xy * 0).rgb;
                // the stones in the scan that shine white would read as snow on an old road
                ca = min(ca, Lum(ca) > 0.42 ? half3(0.36, 0.355, 0.345) : ca);
                half pa = saturate(0.30 + brk * 0.75 * (0.6 + 0.4 * mb.b) + (mb.b - 0.5) * 0.30 + (mid.r - 0.5) * 0.4); pa = smoothstep(0.20, 0.80, pa); ca = lerp(ca * _TintA.rgb, cb * _TintA.rgb * 2.35, pa); ta = normalize(lerp(ta, tb, saturate(pa + 0.2))); ma = lerp(ma, mb, pa);
                // where the wheels ran it is darker and smoother, between them grey; oil in the middle of the lanes; earth washed to the kerbs. Linden Street runs along z, School Street along x.
                float2 q = float2(abs(p.x - 5.7), abs(p.y - 200.9)); float across = p.x > 13 ? q.y : q.x; half lane = k.x * step(across, 5) * (p.x > 13 || p.x > 1 ? 1 : 0); half ruts = lane * saturate(exp(-pow((across - 0.95) / 0.34, 2)) + exp(-pow((across - 2.45) / 0.34, 2))) * (0.45 + 0.55 * slow.r); half drip = lane * exp(-pow((across - 1.7) / 0.28, 2)) * smoothstep(0.52, 0.75, mid.g * 0.6 + fine.g * 0.4);
                ca *= 1 - 0.20 * ruts - 0.38 * drip; ma.g = lerp(ma.g, ma.g * 0.86, ruts);
                // grass is thinner in places; there the earth and last year's leaves lie open
                half bare = smoothstep(0.46, 0.64, mid.r * 0.6 + slow.g * 0.45); half leaf = smoothstep(0.52, 0.68, mid.g * 0.7 + fine.g * 0.35); cg = lerp(cg * _TintG.rgb * (0.72 + 0.62 * slow.r), cl * _TintG.rgb * 0.62, leaf * 0.7); cg *= lerp(half3(1.10, 1.0, 0.86), half3(0.88, 1.0, 0.98), broad.g); cg = lerp(cg, cm * _TintM.rgb, bare * 0.75); tg = normalize(lerp(tg, tm, bare * 0.75)); mg = lerp(mg, mm, bare * 0.75);
                cm *= _TintM.rgb; cd *= _TintD.rgb;
                half e = (mid.a - 0.5) * 0.5 + (mid.g - 0.5) * 0.6; half4 h = half4(k.x + ma.b * 0.12 - e * step(0.01, k.x), k.y * 1.2 + mm.b * 0.2 + e * 0.5 * step(0.01, k.y), k.z * 1.45 + (md.b - 0.45) * 0.7 - 0.12, k.w + mg.b * 0.25 + e * step(0.01, k.w)); h *= step(0.004, k);
                half top = max(max(h.x, h.y), max(h.z, h.w)) - 0.10; half4 b = max(h - top, 0); b /= dot(b, 1);
                half3 c = ca * b.x + cm * b.y + cd * b.z + cg * b.w; half3 t = normalize(ta * b.x + tm * b.y + td * b.z + tg * b.w); half3 m = ma * b.x + mm * b.y + md * b.z + mg * b.w; half rough = m.g;
                c *= 0.78 + 0.40 * slow.r + (mid.r - 0.5) * 0.25 * (1 - b.x * 0.5) + (broad.r - 0.5) * 0.35;
                half verge = saturate(4 * k.x * (1 - k.x)); half hard = b.x + b.y * 0.9; half dust = b.x * saturate(smoothstep(0.40, 0.75, mid.r * 0.5 + slow.g * 0.5) * 0.45 * (1 - ruts) + verge * 0.55); c = lerp(c, half3(0.128, 0.120, 0.106), dust * 0.45); rough = lerp(rough, 0.95, dust * 0.5);       // mortar dust and earth on the road
                half wet = _Puddle * hard * smoothstep(0.985, 0.999, n.y + 0.012); half low = slow.r * 0.62 + mid.g * 0.24 + (1 - m.b) * 0.055 + 0.05; half damp = smoothstep(0.50, 0.66, low) * wet * 1.2, pool = smoothstep(0.648, 0.666 + 0.02 * far, low) * saturate(wet * 2);
                c *= 1 - 0.42 * saturate(damp); rough = lerp(rough, 0.50 + 0.12 * fine.a, saturate(damp) * 0.8); c = lerp(c, c * 0.45 + half3(0.012, 0.011, 0.009), pool); rough = lerp(rough, 0.045, pool); float tm_ = _Time.y; half2 rip = (Noise(p * 0.6 + tm_ * float2(0.031, 0.047)).ra - Noise(p * 0.53 - tm_ * float2(0.043, 0.029)).ra) * 0.035 * Gust(p); t = normalize(lerp(t, half3(rip, 1), pool * 0.985));
                DSurf s; s.albedo = c; s.metal = 0; s.smooth = 1 - rough; s.ao = lerp(m.r, 1, pool); s.emission = 0; s.n = Tilt(n, float3(1, 0, 0), float3(0, 0, 1), t); s.sky = i.c.a; return DistrictLit(s, i.w, i.cs, i.fog);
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

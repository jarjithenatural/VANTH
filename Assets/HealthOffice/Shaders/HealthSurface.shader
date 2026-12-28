// Office of Public Health only: a copy of the Memory Station's surface shader, whose baked light can be dimmed lamp by lamp (_HealthLamps).
// One surface shader with five kinds of layered material, so that paint, rust, dirt, damp and
// water stay separate layers instead of one flat texture:
//   CONCRETE  photo scan, pour tone, formwork joints, run-off, old wall paint in flakes, dirt at the floor line
//   FLOOR     worn screed scan, painted lanes and zones (analytic edges, so they never shimmer), scuffs, damp, puddles
//   PAINT     painted steel: paint, chips to bare metal, rust halo, worn edges (vertex colour R), scratches, grime
//   GALV      zinc: spangle, oxide, dust on top, optional rolled duct seams
//   BAKED     colour, normal and packed mask baked in Blender for one object (cabinets, doors)
// Packed mask, the same order as the Threshold's sets: R metal, G occlusion, B height, A smoothness.
// Vertex colour: R edge wear, G occlusion, B tone of this part (0.5 = none).
// The wear textures are placed in world space, so repeated models never show the same stain twice.
Shader "VANTH/Health Surface"
{
    Properties
    {
        [KeywordEnum(Concrete, Floor, Paint, Galv, Baked)] _Kind ("Kind", Float) = 0
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _BaseMap ("Colour", 2D) = "white" {}
        [NoScaleOffset][Normal] _NormalMap ("Normal", 2D) = "bump" {}
        [NoScaleOffset] _MaskMap ("Mask (metal, occlusion, height, smoothness)", 2D) = "white" {}
        _TileMeters ("Metres per tile", Float) = 3
        _NormalStrength ("Normal strength", Range(0, 2)) = 1
        _Smooth ("Smoothness", Range(0, 1.5)) = 0.6
        _AntiTile ("Break repetition", Range(0, 1)) = 1
        _Sat ("Colour strength of the scan", Range(0, 1)) = 1
        _Metal ("Bare metal share (zinc)", Range(0, 1)) = 0.6

        [Header(Wear shared by every kind)]
        [NoScaleOffset] _WearMap ("Wear (chips, speckle, tone, scratches)", 2D) = "gray" {}
        [NoScaleOffset] _WearNormal ("Wear slope", 2D) = "gray" {}
        [NoScaleOffset] _StreakMap ("Runs (long, thin, dust, smudge)", 2D) = "black" {}
        [NoScaleOffset][Normal] _PeelNormal ("Sprayed paint", 2D) = "bump" {}
        _WearMeters ("Wear, metres per tile", Float) = 2
        _Tone ("Tone variation", Range(0, 0.6)) = 0.2
        _Grime ("Grime runs", Range(0, 1)) = 0.5
        _Dust ("Dust on top", Range(0, 1)) = 0.4
        [Toggle] _OwnShade ("Vertex colour holds shading (off: things from the city)", Float) = 1
        _FloorDirt ("Dirt near the floor", Range(0, 1)) = 0.6

        [Header(Paint)]
        _Chip ("Chipped share", Range(0, 0.4)) = 0.03
        _Rust ("Rust", Range(0, 1)) = 0.6
        _EdgeWear ("Worn edges", Range(0, 1)) = 0.6
        _Peel ("Orange peel", Range(0, 1)) = 0.35
        _Palette ("Colour from the palette in vertex alpha (cables)", Range(0, 1)) = 0

        [Header(Concrete)]
        _Joint ("Formwork panel (w, h, groove, offset)", Vector) = (2.4, 1.8, 0.006, 0)
        _WallPaint ("Old wall paint", Color) = (0.30, 0.36, 0.35, 1)
        _PaintTop ("Paint up to height (0 = none)", Float) = 0
        _PaintGone ("Paint missing", Range(0, 1)) = 0.3
        _Pour ("Tone from pour to pour", Range(0, 0.5)) = 0
        _Tie ("Tie holes, radius in metres (0 = none)", Float) = 0

        [Header(Floor)]
        _ColA ("Lane colour", Color) = (0.075, 0.145, 0.13, 1)
        _ColB ("Zone colour", Color) = (0.215, 0.042, 0.028, 1)
        _ColC ("Line colour", Color) = (0.42, 0.42, 0.37, 1)
        _A0 ("Lane 1 (x0, x1, z0, z1)", Vector) = (0, 0, 0, 0)
        _A1 ("Lane 2", Vector) = (0, 0, 0, 0)
        _B0 ("Zone 1", Vector) = (0, 0, 0, 0)
        _B1 ("Zone 2", Vector) = (0, 0, 0, 0)
        _B2 ("Zone 3", Vector) = (0, 0, 0, 0)
        _C0 ("Line 1", Vector) = (0, 0, 0, 0)
        _C1 ("Line 2", Vector) = (0, 0, 0, 0)
        _C2 ("Line 3", Vector) = (0, 0, 0, 0)
        _C3 ("Line 4", Vector) = (0, 0, 0, 0)
        _W0 ("Water 1", Vector) = (0, 0, 0, 0)
        _W1 ("Water 2", Vector) = (0, 0, 0, 0)
        _W2 ("Water 3", Vector) = (0, 0, 0, 0)
        _D0 ("Damp 1 (never a puddle)", Vector) = (0, 0, 0, 0)
        _D1 ("Damp 2", Vector) = (0, 0, 0, 0)

        [Header(Standing water)]
        _Water ("Water line (height, only south of this z)", Vector) = (-100, 0, 0, 0)

        [Header(Zinc)]
        _RingPitch ("Duct seam pitch (0 = none)", Float) = 0

        [Header(Light along trays and conduits)]
        [NoScaleOffset] _RunR ("Baked light, red", 3D) = "" {}
        [NoScaleOffset] _RunG ("Baked light, green", 3D) = "" {}
        [NoScaleOffset] _RunB ("Baked light, blue", 3D) = "" {}
        _RunMin ("Its box: lowest corner, on or off", Vector) = (0, 0, 0, 0)
        _RunSize ("Its size", Vector) = (1, 1, 1, 0)

        [Header(Baked light)]
        _BakedSpec ("Shine from baked light", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "Queue" = "Geometry" }
        LOD 300

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _WallPaint, _ColA, _ColB, _ColC;
            float4 _Joint, _A0, _A1, _B0, _B1, _B2, _C0, _C1, _C2, _C3, _W0, _W1, _W2, _D0, _D1, _Water, _RunMin, _RunSize;
            float _TileMeters, _NormalStrength, _Smooth, _AntiTile, _WearMeters, _Tone, _Grime, _Dust, _FloorDirt;
            float _Chip, _Rust, _EdgeWear, _Peel, _PaintTop, _PaintGone, _RingPitch, _BakedSpec, _Palette, _Sat, _Metal, _Pour, _Tie, _OwnShade;
        CBUFFER_END
        // How much of the baked light is left at a place: a plan of the building, 25 cm a texel, written by HealthLamps. Unset it reads 1.
        TEXTURE2D(_HealthLamps); SAMPLER(sampler_linear_clamp_HealthLamps); float4 _HealthLampsBox;
        half HealthLevel(float3 p)
        {
            return _HealthLampsBox.z != 0 ? SAMPLE_TEXTURE2D_LOD(_HealthLamps, sampler_linear_clamp_HealthLamps, (p.xz - _HealthLampsBox.xy) * _HealthLampsBox.zw, 0).r : 1;
        }
        // Hanger rods carry their radius (in twentieths of a metre) in vertex alpha. Far away they would be thinner than a pixel and break into
        // crawling dots, so they never get thinner than about 1.3 pixels; what they gain in width they lose in brightness.
        float Thicken(float3 ws, half a, out half dim)
        {
            dim = 1; if (_OwnShade < 0.5 || _Palette > 0 || a < 0.02 || a > 0.45) return 0;
            float r = a * 0.05, want = 0.65 * 2.0 * abs(mul(UNITY_MATRIX_V, float4(ws, 1)).z) / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
            dim = lerp(1, saturate(r / max(want, 1e-5)), 0.6); return max(0, want - r);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _KIND_CONCRETE _KIND_FLOOR _KIND_PAINT _KIND_GALV _KIND_BAKED

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile_fragment _ LIGHTMAP_BICUBIC_SAMPLING
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap); TEXTURE2D(_MaskMap);
            TEXTURE2D(_WearMap); SAMPLER(sampler_WearMap);
            TEXTURE2D(_WearNormal); TEXTURE2D(_StreakMap);
            TEXTURE2D(_PeelNormal); SAMPLER(sampler_PeelNormal);
            TEXTURE3D(_RunR); TEXTURE3D(_RunG); TEXTURE3D(_RunB);

            struct Attributes
            {
                float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; half4 color : COLOR;
                float2 texcoord : TEXCOORD0; float2 staticLightmapUV : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; half4 tangentWS : TEXCOORD3;
                half4 color : TEXCOORD4; half fogFactor : TEXCOORD5;
                DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 8);
            #ifdef USE_APV_PROBE_OCCLUSION
                float4 probeOcclusion : TEXCOORD10;
            #endif
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input); UNITY_TRANSFER_INSTANCE_ID(input, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs vp = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs vn = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                half dim; float wide = Thicken(vp.positionWS, input.color.a, dim); if (wide > 0) { vp.positionWS += vn.normalWS * wide; vp.positionCS = TransformWorldToHClip(vp.positionWS); }
                o.uv = input.texcoord; o.positionWS = vp.positionWS; o.normalWS = vn.normalWS; o.color = _OwnShade > 0.5 ? input.color : half4(0, 1, input.color.b, 0); o.color.g *= dim;
                o.tangentWS = half4(vn.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                o.fogFactor = ComputeFogFactor(vp.positionCS.z);
                OUTPUT_LIGHTMAP_UV(input.staticLightmapUV, unity_LightmapST, o.staticLightmapUV);
                OUTPUT_SH4(vp.positionWS, o.normalWS.xyz, GetWorldSpaceNormalizeViewDir(vp.positionWS), o.vertexSH, o.probeOcclusion);
                o.positionCS = vp.positionCS;
                return o;
            }

            // ---- sampling in world space: only the planes that matter are read
            half4 TriMap(TEXTURE2D_PARAM(t, s), float3 p, float3 dx, float3 dy, half3 w, float k)
            {
                half4 c = 0; p *= k; dx *= k; dy *= k;
                UNITY_BRANCH if (w.x > 0.02) c += w.x * SAMPLE_TEXTURE2D_GRAD(t, s, p.zy, dx.zy, dy.zy);
                UNITY_BRANCH if (w.y > 0.02) c += w.y * SAMPLE_TEXTURE2D_GRAD(t, s, p.xz + 0.31, dx.xz, dy.xz);
                UNITY_BRANCH if (w.z > 0.02) c += w.z * SAMPLE_TEXTURE2D_GRAD(t, s, p.xy + 0.57, dx.xy, dy.xy);
                return c;
            }
            // threshold with a soft step that never gets thinner than a pixel
            half Cut(half v, half at, half soft) { half f = max(soft, fwidth(v)); return smoothstep(at - f, at + f, v); }
            half Band(half v, half at, half wide) { return saturate(1.0 - abs(v - at) / wide); }
            // 1 inside a rectangle on the floor, edges exactly one pixel soft
            half Rect(float2 p, float4 r, float2 px)
            {
                float2 a = saturate((p - r.xz) / px + 0.5), b = saturate((r.yw - p) / px + 0.5);
                return r.y > r.x ? a.x * a.y * b.x * b.y : 0;
            }
            float RectDist(float2 p, float4 r)
            {
                float2 d = max(max(r.xz - p, p - r.yw), 0); return r.y > r.x ? length(d) : 100;
            }

            // sheath colours of the cables: black, grey, blue, orange, red, green, white, brown
            half3 CableColor(half a)
            {
                static const half3 c[8] = { half3(0.012, 0.012, 0.013), half3(0.15, 0.155, 0.155), half3(0.018, 0.085, 0.27), half3(0.50, 0.15, 0.018), half3(0.36, 0.024, 0.016), half3(0.022, 0.16, 0.055), half3(0.42, 0.42, 0.39), half3(0.085, 0.040, 0.018) };
                return c[min((int)(a * 8.0), 7)];
            }
            struct Layered { half3 albedo; half metal; half smooth; half ao; half3 nTS; };

            Layered Surface(Varyings i, float3 nGeo)
            {
                Layered o; o.metal = 0; o.nTS = half3(0, 0, 1);
                float3 pos = i.positionWS; float3 dx = ddx(pos), dy = ddy(pos);
                half3 bw = pow(abs(nGeo), 6.0); bw /= (bw.x + bw.y + bw.z + 1e-5);
                half side = saturate(1.0 - abs(nGeo.y) * 1.4);
                half up = saturate(nGeo.y * 1.6 - 0.45);
                half4 wear = TriMap(TEXTURE2D_ARGS(_WearMap, sampler_WearMap), pos, dx, dy, bw, 1.0 / _WearMeters);
                half4 broad = TriMap(TEXTURE2D_ARGS(_WearMap, sampler_WearMap), pos + 3.7, dx, dy, bw, 0.13);
                // runs: only on standing faces, twice as tall as wide
                half4 run = 0; half2 rs = half2(bw.x, bw.z) / max(bw.x + bw.z, 0.01);
                UNITY_BRANCH if (side > 0.02)
                {
                    float2 k = float2(0.5, 0.25);
                    UNITY_BRANCH if (rs.x > 0.05) run += rs.x * SAMPLE_TEXTURE2D_GRAD(_StreakMap, sampler_WearMap, pos.zy * k, dx.zy * k, dy.zy * k);
                    UNITY_BRANCH if (rs.y > 0.05) run += rs.y * SAMPLE_TEXTURE2D_GRAD(_StreakMap, sampler_WearMap, pos.xy * k + 0.41, dx.xy * k, dy.xy * k);
                    run.rg *= side;
                }
                half2 slope = SAMPLE_TEXTURE2D(_WearNormal, sampler_WearMap, i.uv / _WearMeters).rg * 2.0 - 1.0;
                half tone = lerp(1.0 - _Tone, 1.0 + _Tone, broad.b) * lerp(0.86, 1.14, i.color.b);
                half low = saturate(1.0 - (pos.y + (wear.b - 0.5) * 0.5) / 0.42) * _FloorDirt * side;

            #if defined(_KIND_CONCRETE) || defined(_KIND_FLOOR)
                // the scan twice, the second turned and shifted, mixed by noise and height
                float2 uvA = i.uv / _TileMeters; float2 uvB = float2(uvA.x * 0.7317 - uvA.y * 0.6816, uvA.x * 0.6816 + uvA.y * 0.7317) + float2(0.37, 0.71);
                half4 mA = SAMPLE_TEXTURE2D(_MaskMap, sampler_BaseMap, uvA), mB = SAMPLE_TEXTURE2D(_MaskMap, sampler_BaseMap, uvB);
                half t = saturate((broad.r - 0.5) * 3.0 + (mB.b - mA.b) * 1.5 + 0.5) * _AntiTile;
                half3 col = lerp(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvA).rgb, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvB).rgb, t);
                half3 nA = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_BaseMap, uvA), _NormalStrength), nB = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_BaseMap, uvB), _NormalStrength);
                nB = half3(nB.x * 0.7317 + nB.y * 0.6816, -nB.x * 0.6816 + nB.y * 0.7317, nB.z);
                half3 n = normalize(lerp(nA, nB, t)); half4 mask = lerp(mA, mB, t);
                half smooth = mask.a * _Smooth; half ao = lerp(1.0, mask.g, 0.8);
                col = lerp(dot(col, half3(0.3, 0.59, 0.11)).xxx, col, _Sat) * _BaseColor.rgb;
            #endif

            #if defined(_KIND_CONCRETE)
                col *= tone;
                // formwork joints: distance to the nearest panel line, in metres
                float2 q = i.uv + float2(_Joint.w, 0); float2 g = (frac(q / _Joint.xy + 0.5) - 0.5) * _Joint.xy; float2 px = fwidth(i.uv) + 1e-5;
                float2 jl = saturate((_Joint.z * 0.5 + px * 0.5 - abs(g)) / px) * saturate(_Joint.z / px); half joint = max(jl.x, jl.y);
                n.xy += sign(g) * saturate(1.0 - abs(abs(g) - _Joint.z * 0.5) / (_Joint.z * 0.5 + px)) * half2(0.35, 0.35) * saturate(_Joint.z / px);
                col *= 1.0 - joint * 0.62; ao *= 1.0 - joint * 0.4;
                // every pour came out of the mixer a little different; the bars that held the formwork left plugged holes
                float2 pn = floor(q / _Joint.xy + 0.5); half2 rnd = frac(sin(float2(dot(pn, float2(12.99, 78.23)), dot(pn, float2(39.35, 11.14)))) * float2(43758.55, 24634.63));
                col *= 1.0 + (rnd.x - 0.5) * _Pour; smooth *= 1.0 + (rnd.y - 0.5) * _Pour;
                UNITY_BRANCH if (_Tie > 0)
                {
                    float2 c = (frac(q / _Joint.xy + 0.5) - 0.5) * _Joint.xy; c = abs(abs(c) - _Joint.xy * float2(0.25, 0.27)); float d = length(c), e = max(px.x, px.y); half seen = saturate(_Tie * 2.0 / e);
                    half plug = saturate((_Tie - d) / e + 0.5) * seen, rimT = saturate(1.0 - abs(d - _Tie) / (0.0035 + e)) * seen;
                    col = lerp(col, col * (rnd.y > 0.22 ? half3(1.16, 1.14, 1.09) : half3(0.16, 0.15, 0.14)), plug); col *= 1.0 - rimT * 0.5; ao *= 1.0 - rimT * 0.4;
                }
                // run-off and lime
                half dark = saturate(run.r * 1.1) * _Grime; col = lerp(col, col * half3(0.42, 0.40, 0.36), dark); smooth = lerp(smooth, smooth + 0.10, dark);
                col = lerp(col, min(half3(0.50, 0.48, 0.44), col * 2.3 + 0.01), run.g * 0.30 * _Grime * saturate(broad.g * 2.0 - 0.8));
                // old wall paint, gone in flakes, thicker than the concrete under it
                UNITY_BRANCH if (_PaintTop > 0)
                {
                    half topEdge = saturate((_PaintTop + (wear.g - 0.5) * 0.006 - pos.y) / max(fwidth(pos.y), 0.0015) + 0.5);
                    half f = broad.r * 0.58 + wear.r * 0.42; half gone = _PaintGone * lerp(1.35, 0.6, saturate(pos.y / _PaintTop)); half k = Cut(f, gone, 0.012) * topEdge;
                    half rim = Band(f, gone + 0.012, 0.03) * topEdge;
                    half3 pc = _WallPaint.rgb * tone * lerp(0.86, 1.06, run.b); pc = lerp(pc, pc * half3(0.52, 0.49, 0.43), dark * 0.9);
                    col = lerp(col, pc, k); smooth = lerp(smooth, 0.42 - 0.12 * wear.g - dark * 0.12, k);
                    n = normalize(half3(lerp(n.xy, n.xy * 0.35, k) + slope * rim * 0.55, n.z)); ao *= 1.0 - rim * (1 - k) * 0.35;
                }
                UNITY_BRANCH if (pos.z < _Water.y)     // a basin: soaked dark above the water, a dried rim over that, slime below
                {
                    half wh = pos.y - _Water.x + (wear.b - 0.5) * 0.045 + (broad.g - 0.5) * 0.05 - run.r * 0.03; half wet = smoothstep(0.095, 0.045, wh), slime = smoothstep(0.02, -0.05, wh), lime = Band(wh, 0.108, 0.022) * saturate(wear.g * 1.8 - 0.5);
                    low *= 1.0 - wet; col = lerp(col, col * half3(0.44, 0.45, 0.41), wet); col = lerp(col, half3(0.034, 0.040, 0.022) * (0.7 + 0.6 * wear.g), slime * (0.45 + 0.4 * broad.r)); col = lerp(col, min(col * 1.9 + 0.03, 0.5), lime * 0.55);
                    smooth = lerp(smooth, lerp(0.80, 0.35, slime), wet); n = normalize(half3(n.xy * (1.0 - 0.45 * wet), n.z)); ao = lerp(ao, 1.0, wet * 0.5);
                }
                col = lerp(col, half3(0.050, 0.042, 0.033), low * saturate(0.35 + wear.g));
                o.albedo = col; o.smooth = saturate(smooth * (1.0 - low * 0.5)); o.ao = ao * i.color.g; o.nTS = n;

            #elif defined(_KIND_FLOOR)
                float2 p = pos.xz; float2 px = max(fwidth(p), 1e-5);
                col *= tone;
                half lane = max(Rect(p, _A0, px), Rect(p, _A1, px)), zone = max(max(Rect(p, _B0, px), Rect(p, _B1, px)), Rect(p, _B2, px));
                half lines = max(max(Rect(p, _C0, px), Rect(p, _C1, px)), max(Rect(p, _C2, px), Rect(p, _C3, px)));
                half any = max(max(lane, zone), lines);
                // paint goes first where people walk: the middle of the lane
                half f = broad.r * 0.64 + wear.r * 0.36; half gone = 0.235 + 0.05 * lines + 0.16 * (broad.b - 0.5) + 0.05 * (0.5 - mask.b);
                half k = Cut(f, gone, 0.010) * any; half rim = Band(f, gone + 0.01, 0.025) * any;
                half3 pc = lane * _ColA.rgb + zone * _ColB.rgb; pc = lerp(pc, _ColC.rgb, lines); pc *= lerp(0.74, 1.12, broad.b) * lerp(0.9, 1.08, wear.g);
                col = lerp(col, pc, k * 0.95); smooth = lerp(smooth, 0.80 - 0.20 * wear.g - 0.16 * broad.g, k);
                n = normalize(half3(lerp(n.xy, n.xy * 0.45, k) + slope * rim * 0.22, n.z));
                // rubber scuffs and trodden dirt
                half4 trod = SAMPLE_TEXTURE2D(_WearMap, sampler_WearMap, i.uv * float2(0.21, 0.55)); half scuff = saturate(wear.a * 1.2) * 0.35 + Cut(trod.g, 0.90, 0.05) * 0.22 * any;
                col = lerp(col, half3(0.03, 0.028, 0.026), scuff); half dirt = smoothstep(0.52, 0.86, broad.r * 0.6 + trod.b * 0.4) * _Grime;
                col = lerp(col, half3(0.075, 0.066, 0.053), dirt * 0.6); smooth *= 1.0 - dirt * 0.45;
                // water only where it has a reason to be: a few rectangles, broken up by noise and by the hollows of the slab
                float wd = min(min(RectDist(p, _W0), RectDist(p, _W1)), RectDist(p, _W2)), dd = min(RectDist(p, _D0), RectDist(p, _D1));
                UNITY_BRANCH if (min(wd, dd) < 2.5)
                {
                    half4 wl = SAMPLE_TEXTURE2D_LOD(_WearMap, sampler_WearMap, p * 0.21 + 0.13, 3.5);
                    half h = wd * 0.9 + (wl.b - 0.42) * 1.5 + (wear.b - 0.5) * 0.25 - (1.0 - mask.b) * 0.12;
                    half damp = max(smoothstep(0.80, 0.18, h), smoothstep(0.62, 0.12, dd * 1.5 + (wl.b - 0.42) * 1.3 + (wear.b - 0.5) * 0.3) * 0.85), pud = smoothstep(0.36, 0.27, h);
                    col *= lerp(1.0, 0.52, damp); smooth = lerp(smooth, max(smooth, 0.72), damp * 0.8); smooth = lerp(smooth, 0.965, pud);
                    n = normalize(lerp(n, half3(0, 0, 1), saturate(damp * 0.45 + pud))); col = lerp(col, col * half3(0.62, 0.64, 0.6), pud); ao = lerp(ao, 1.0, pud);
                }
                UNITY_BRANCH if (pos.z < _Water.y)     // the bottom of a basin: silt in soft banks, bare concrete between them, no shine under water
                {
                    half silt = smoothstep(0.12, 0.88, broad.b * 0.75 + wear.b * 0.25); col = lerp(col * half3(0.66, 0.66, 0.56), half3(0.098, 0.088, 0.062) * (0.8 + 0.4 * wear.g), silt * 0.8); smooth = 0.12; n = normalize(half3(n.xy * (1.0 - 0.6 * silt), n.z));
                }
                o.albedo = col; o.smooth = saturate(smooth); o.ao = ao * i.color.g; o.nTS = n;

            #elif defined(_KIND_PAINT)
                half3 peel = UnpackNormalScale(SAMPLE_TEXTURE2D(_PeelNormal, sampler_PeelNormal, i.uv * 4.0), _Peel);
                half3 paint = _BaseColor.rgb;
                UNITY_BRANCH if (_Palette > 0) paint *= CableColor(i.color.a);
                half3 col = paint * tone * lerp(0.93, 1.05, wear.g);
                half at = 1.0 - _Chip * saturate(broad.r * 2.6 - 0.75) * 1.7; half chips = Cut(wear.r, at, 0.008);
                half edge = saturate(i.color.r * 1.25) * smoothstep(0.92 - _EdgeWear * 0.45, 1.12 - _EdgeWear * 0.45, broad.r * 0.72 + wear.b * 0.28);
                half bare = max(chips, edge); half halo = max(smoothstep(at - 0.03 - _Chip, at, wear.r) * saturate((1.0 - at) * 60.0), edge * 0.55) * _Rust;
                half grime = saturate(run.r * 0.8 + run.g * 0.5) * _Grime; col = lerp(col, col * half3(0.40, 0.37, 0.31), grime);
                half scr = wear.a * saturate(broad.r * 2.2 - 0.9); col = lerp(col, saturate(paint * 1.7 + 0.05), scr * 0.35);
                half3 rustC = lerp(half3(0.13, 0.043, 0.018), half3(0.33, 0.125, 0.042), wear.g); col = lerp(col, rustC, halo * 0.9);
                col = lerp(col, lerp(half3(0.105, 0.05, 0.028), half3(0.32, 0.30, 0.28), smoothstep(0.45, 0.65, broad.g)), bare);
                half dust = up * _Dust * smoothstep(0.15, 0.75, run.b + wear.b * 0.5 + 0.2 * up); col = lerp(col, half3(0.17, 0.155, 0.13), dust * 0.75);
                col = lerp(col, half3(0.05, 0.042, 0.034), low);
                half sm = _Smooth - wear.g * 0.14 - halo * 0.35 - grime * 0.15 - dust * 0.4 - low * 0.25; sm = lerp(sm, 0.42, bare);
                half2 cn = slope * Band(wear.r, at, 0.018) * 0.7 * saturate(_Chip * 40.0);
                o.albedo = col; o.metal = bare * 0.6; o.smooth = saturate(sm); o.ao = i.color.g; o.nTS = normalize(half3(peel.xy * (1 - bare) - cn, peel.z));

            #elif defined(_KIND_GALV)
                float2 uvA = i.uv / _TileMeters; half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_BaseMap, uvA);
                half3 col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvA).rgb * _BaseColor.rgb * tone; half3 n = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_BaseMap, uvA), _NormalStrength);
                col = lerp(dot(col, half3(0.3, 0.59, 0.11)).xxx, col, _Sat);
                half sm = mask.a * _Smooth; half metal = mask.r * _Metal; half ao = 1;
                UNITY_BRANCH if (_RingPitch > 0)     // spiral duct: a rolled seam every pitch, u runs along the duct, v around it
                {
                    float r = i.uv.x / _RingPitch + i.uv.y / (_RingPitch * 19.0); float w = fwidth(r); float d = (frac(r) - 0.5) * 2.0; half s = saturate(1.0 - w * 1.6);
                    half ridge = exp(-d * d * 60.0) * s; n.x += -d * 14.0 * ridge * 0.42; col *= 1.0 - Band(abs(d), 0.22, 0.10) * 0.28 * s; ao *= 1.0 - Band(abs(d), 0.22, 0.12) * 0.25 * s;
                }
                half dirty = saturate(run.r * 0.7 + run.g * 0.4) * _Grime + smoothstep(0.55, 0.95, broad.r) * _Grime * 0.5; dirty = saturate(dirty);
                col = lerp(col, half3(0.13, 0.115, 0.095), dirty * 0.6); sm *= 1.0 - dirty * 0.45; metal *= 1.0 - dirty * 0.45;
                half rustE = i.color.r * _EdgeWear * smoothstep(0.55, 0.75, wear.g * 0.5 + broad.r * 0.5); col = lerp(col, half3(0.20, 0.085, 0.035), rustE); metal *= 1.0 - rustE * 0.8; sm *= 1.0 - rustE * 0.5;
                half dust = up * _Dust * smoothstep(0.05, 0.6, wear.b * 0.6 + 0.4 * up); col = lerp(col, half3(0.17, 0.155, 0.13), dust * 0.85); metal *= 1.0 - dust * 0.9; sm *= 1.0 - dust * 0.7;
                o.albedo = col; o.metal = saturate(metal); o.smooth = saturate(sm); o.ao = ao * i.color.g; o.nTS = normalize(n);

            #else // BAKED
                half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_BaseMap, i.uv); half3 col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                half3 n = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_BaseMap, i.uv), _NormalStrength);
                // the model's own wear is baked; what differs from copy to copy is laid over it here
                half grime = saturate(run.r * 0.7 + run.g * 0.35) * _Grime; col *= tone; col = lerp(col, col * half3(0.45, 0.42, 0.36), grime);
                half dust = up * _Dust; col = lerp(col, half3(0.17, 0.155, 0.13), dust * 0.6);
                o.albedo = col; o.metal = mask.r * (1.0 - dust * 0.8); o.smooth = saturate(mask.a * _Smooth * (1.0 - grime * 0.35 - dust * 0.5)); o.ao = mask.g * i.color.g; o.nTS = n;
            #endif
                return o;
            }

            // baked lamps give no highlights. This rebuilds a soft one from the main direction the baked light comes from.
            half3 BakedShine(half3 N, half3 V, half3 L, half focus, half3 light, half smooth, half3 f0)
            {
                half a = max(1.0 - smooth, 0.18); a *= a; half3 H = SafeNormalize(L + V); half nh = saturate(dot(N, H)), nl = saturate(dot(N, L)), lh = saturate(dot(L, H));
                half d = nh * nh * (a * a - 1.0) + 1.00001; half spec = a * a / ((d * d) * max(0.1, lh * lh) * (a * 4.0 + 2.0));
                half3 F = f0 + (1 - f0) * pow(1 - lh, 5) * 0.5;
                return light * F * min(spec, 24.0) * nl * focus;
            }

            void Frag(Varyings input, out half4 outColor : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(input); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            #if defined(LOD_FADE_CROSSFADE)
                LODFadeCrossFade(input.positionCS);
            #endif
                float3 nGeo = normalize(input.normalWS); float3 pos = input.positionWS;
                Layered s = Surface(input, nGeo);

                // fine relief that is smaller than a pixel must widen the highlight, or it glitters when the player moves
                float3 nW = normalize(TransformTangentToWorld(s.nTS, half3x3(input.tangentWS.xyz, input.tangentWS.w * cross(nGeo, input.tangentWS.xyz), nGeo)));
                float3 nx = ddx(nW), ny = ddy(nW); float vary = min(0.18, 0.5 * (dot(nx, nx) + dot(ny, ny))); float rough = 1.0 - s.smooth; rough *= rough; s.smooth = 1.0 - sqrt(sqrt(saturate(rough * rough + vary)));

                SurfaceData sd = (SurfaceData)0; sd.albedo = saturate(s.albedo); sd.alpha = 1; sd.metallic = s.metal; sd.smoothness = s.smooth; sd.occlusion = s.ao; sd.normalTS = s.nTS;
                InputData id = (InputData)0; id.positionWS = pos; id.positionCS = input.positionCS;
                float3 bit = input.tangentWS.w * cross(nGeo, input.tangentWS.xyz); half3x3 tbn = half3x3(input.tangentWS.xyz, bit, nGeo); id.tangentToWorld = tbn;
                id.normalWS = NormalizeNormalPerPixel(TransformTangentToWorld(s.nTS, tbn)); id.viewDirectionWS = GetWorldSpaceNormalizeViewDir(pos);
            #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                id.shadowCoord = TransformWorldToShadowCoord(pos);
            #endif
                id.fogCoord = InitializeInputDataFog(float4(pos, 1.0), input.fogFactor); id.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
            #if defined(_DBUFFER)
                ApplyDecalToSurfaceData(input.positionCS, sd, id);
            #endif
            #if !defined(LIGHTMAP_ON) && (defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2))
                float4 po = 1;
                #ifdef USE_APV_PROBE_OCCLUSION
                po = input.probeOcclusion;
                #endif
                id.bakedGI = SAMPLE_GI(input.vertexSH, GetAbsolutePositionWS(pos), id.normalWS, id.viewDirectionWS, input.positionCS.xy, po, id.shadowMask);
            #else
                id.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.vertexSH, id.normalWS);
                id.shadowMask = SAMPLE_SHADOWMASK(input.staticLightmapUV);
            #endif
            #if !defined(LIGHTMAP_ON)
                // A long run is made of pieces, and a piece gets one light value from the probes: next to a lamp a dark piece met a bright one
                // at every joint. Runs read the same probes from a small volume instead, so the light changes along them without a step.
                half4 sr = unity_SHAr, sg = unity_SHAg, sb = unity_SHAb;
                UNITY_BRANCH if (_RunMin.w > 0)
                {
                    float3 q = (pos - _RunMin.xyz) / _RunSize.xyz; half k = smoothstep(0.0, 0.05, q.y) * all(q > 0) * all(q < 1);
                    UNITY_BRANCH if (k > 0)
                    {
                        half4 r = SAMPLE_TEXTURE3D_LOD(_RunR, sampler_LinearClamp, q, 0), g = SAMPLE_TEXTURE3D_LOD(_RunG, sampler_LinearClamp, q, 0), b = SAMPLE_TEXTURE3D_LOD(_RunB, sampler_LinearClamp, q, 0); half4 n1 = half4(id.normalWS, 1);
                        id.bakedGI = lerp(id.bakedGI, max(0, half3(dot(r, n1), dot(g, n1), dot(b, n1))), k); sr = lerp(sr, r, k); sg = lerp(sg, g, k); sb = lerp(sb, b, k);
                    }
                }
            #endif
                sd.occlusion *= HealthLevel(pos + nGeo * 0.3);      // baked light, mirrored light and their shine go down together; real lamps do not
                half4 color = UniversalFragmentPBR(id, sd);

                // shine of the baked lamps
                UNITY_BRANCH if (_BakedSpec > 0)
                {
                    half3 L = 0; half focus = 0;
                #if defined(LIGHTMAP_ON) && defined(DIRLIGHTMAP_COMBINED) && !defined(UNITY_DOTS_INSTANCING_ENABLED)
                    half4 dir = SAMPLE_TEXTURE2D(LIGHTMAP_INDIRECTION_NAME, LIGHTMAP_SAMPLER_NAME, input.staticLightmapUV); L = dir.xyz * 2 - 1; focus = length(L); L /= max(focus, 1e-3);
                #elif !defined(LIGHTMAP_ON)
                    L = sr.xyz * 0.3 + sg.xyz * 0.59 + sb.xyz * 0.11; half l0 = sr.w * 0.3 + sg.w * 0.59 + sb.w * 0.11; half m = length(L); focus = saturate(m / max(l0, 1e-3)); L /= max(m, 1e-4);
                #endif
                    half3 f0 = lerp(0.04, sd.albedo, sd.metallic);
                    color.rgb += BakedShine(id.normalWS, id.viewDirectionWS, L, focus * focus, id.bakedGI, sd.smoothness, f0) * _BakedSpec * sd.occlusion;
                }
                color.rgb = MixFog(color.rgb, id.fogCoord); color.a = 1; outColor = color;
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; float3 _LightPosition;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; };
            V ShadowVert(A input)
            {
                UNITY_SETUP_INSTANCE_ID(input); V o;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz), normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS))); return o;
            }
            half4 ShadowFrag(V input) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DVert
            #pragma fragment DFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V DVert(A input) { V o; UNITY_SETUP_INSTANCE_ID(input); UNITY_TRANSFER_INSTANCE_ID(input, o); o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                half dim; float3 ws = TransformObjectToWorld(input.positionOS.xyz); float wide = Thicken(ws, input.color.a, dim); if (wide > 0) o.positionCS = TransformWorldToHClip(ws + TransformObjectToWorldNormal(input.normalOS) * wide); return o; }
            half DFrag(V input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
            #if defined(LOD_FADE_CROSSFADE)
                LODFadeCrossFade(input.positionCS);
            #endif
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex NVert
            #pragma fragment NFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V NVert(A input) { V o; UNITY_SETUP_INSTANCE_ID(input); UNITY_TRANSFER_INSTANCE_ID(input, o); o.positionCS = TransformObjectToHClip(input.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                half dim; float3 ws = TransformObjectToWorld(input.positionOS.xyz); float wide = Thicken(ws, input.color.a, dim); if (wide > 0) o.positionCS = TransformWorldToHClip(ws + o.normalWS * wide); return o; }
            void NFrag(V input, out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(input);
            #if defined(LOD_FADE_CROSSFADE)
                LODFadeCrossFade(input.positionCS);
            #endif
                float3 n = normalize(input.normalWS);
            #if defined(_GBUFFER_NORMALS_OCT)
                outNormalWS = half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n) * 0.5 + 0.5)), 0.0);
            #else
                outNormalWS = half4(n, 0.0);
            #endif
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }

        // colour for the lightmapper
        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex MVert
            #pragma fragment MFrag
            #pragma shader_feature_local_fragment _KIND_CONCRETE _KIND_FLOOR _KIND_PAINT _KIND_GALV _KIND_BAKED
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct A { float4 positionOS : POSITION; float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 pos : TEXCOORD1; };
            V MVert(A v) { V o; o.positionCS = UnityMetaVertexPosition(v.positionOS.xyz, v.uv1, v.uv2); o.uv = v.uv0; o.pos = TransformObjectToWorld(v.positionOS.xyz); return o; }
            half4 MFrag(V i) : SV_Target
            {
                half3 c = _BaseColor.rgb;
            #if defined(_KIND_BAKED)
                c *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
            #elif defined(_KIND_GALV)
                c *= 0.38;
            #elif defined(_KIND_CONCRETE) || defined(_KIND_FLOOR)
                c *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv / _TileMeters).rgb;
                #if defined(_KIND_CONCRETE)
                c = i.pos.y < _PaintTop ? _WallPaint.rgb * 0.9 : c;
                #endif
            #endif
                UnityMetaInput m = (UnityMetaInput)0; m.Albedo = c; m.Emission = 0; return UnityMetaFragment(m);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}

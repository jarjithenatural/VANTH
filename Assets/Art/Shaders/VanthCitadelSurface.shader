// VANTH - the Citadel interior surfaces (stone, concrete, iron): 4K PBR sets with the tiling broken up, interior
// weathering at the scale of the architecture, the existing formwork panel grid kept, and a close-range micro detail.
//
//   base      a 4K set (colour, OpenGL normal, mask: R AO, G smoothness, B height, A metallic). Sampled twice, the
//             second rotated and offset, blended by a world-space noise field and by height, so no repeat lines up.
//   weather   one tileable 4K map baked in Blender, projected in world space: pour tone, mineral seepage running
//             down walls, damp grime. World space, so seepage always runs down and never repeats with the UVs.
//   panels    the formwork joint grid the Citadel always had (19.2 m), as relief.
//   micro     a fine pore/grain normal tiled at well under a metre, for surfaces seen from up close.
//
// Lighting is URP's own (UniversalFragmentPBR): shadows, SSAO, Forward+, probes, box-projected reflections, fog.
Shader "VANTH/Citadel Surface"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base colour (4K)", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [NoScaleOffset][Normal] _NormalMap ("Normal (OpenGL)", 2D) = "bump" {}
        [NoScaleOffset] _MaskMap ("Mask (R AO, G smoothness, B height, A metallic)", 2D) = "white" {}
        _Metallic ("Metallic (x mask A)", Range(0, 1)) = 0
        _TileMeters ("Base tile size (m)", Float) = 3.5
        _NormalStrength ("Normal strength", Range(0, 2)) = 1
        _SmoothScale ("Smoothness scale", Range(0, 2)) = 0.8
        _AOStrength ("Occlusion strength", Range(0, 1)) = 0.9
        _AntiTile ("Anti-tiling blend", Range(0, 1)) = 1
        [Toggle] _AntiTileRotate ("Turn the second sample (off for boards and formwork, whose lines must stay straight)", Float) = 1

        [NoScaleOffset] _WeatherMap ("Weathering (R pours, G seepage, B grime, A blend)", 2D) = "gray" {}
        _WeatherMeters ("Weathering tile size (m)", Float) = 64
        _PourVariation ("Pour-to-pour variation", Range(0, 0.5)) = 0.12
        _StreakStrength ("Run-off streaks", Range(0, 1)) = 0.28
        _GrimeStrength ("Grime", Range(0, 1)) = 0.2

        [NoScaleOffset][Normal] _PanelNormal ("Formwork panels normal", 2D) = "bump" {}
        _PanelMeters ("Panel tile size (m)", Float) = 19.2
        _PanelStrength ("Panel strength", Range(0, 1)) = 0.8

        [NoScaleOffset][Normal] _DetailNormal ("Micro detail normal", 2D) = "bump" {}
        _DetailMeters ("Micro detail tile (m)", Float) = 0.7
        _DetailStrength ("Micro detail strength", Range(0, 1.5)) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "Queue" = "Geometry" }
        LOD 300

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float _TileMeters, _NormalStrength, _SmoothScale, _AOStrength, _AntiTile, _AntiTileRotate;
            float _WeatherMeters, _PourVariation, _StreakStrength, _GrimeStrength;
            float _PanelMeters, _PanelStrength, _Metallic, _DetailMeters, _DetailStrength;
        CBUFFER_END

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_NormalMap); TEXTURE2D(_MaskMap);
        TEXTURE2D(_WeatherMap); SAMPLER(sampler_WeatherMap);
        TEXTURE2D(_PanelNormal); SAMPLER(sampler_PanelNormal);
        TEXTURE2D(_DetailNormal); SAMPLER(sampler_DetailNormal);
        ENDHLSL

        // ------------------------------------------------------------------ lit
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 texcoord : TEXCOORD0;
                float2 staticLightmapUV : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half4 tangentWS : TEXCOORD3;
                half fogFactor : TEXCOORD5;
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
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs vp = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs vn = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                o.uv = input.texcoord;
                o.positionWS = vp.positionWS;
                o.normalWS = vn.normalWS;
                o.tangentWS = half4(vn.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                o.fogFactor = ComputeFogFactor(vp.positionCS.z);
                OUTPUT_LIGHTMAP_UV(input.staticLightmapUV, unity_LightmapST, o.staticLightmapUV);
                OUTPUT_SH4(vp.positionWS, o.normalWS.xyz, GetWorldSpaceNormalizeViewDir(vp.positionWS), o.vertexSH, o.probeOcclusion);
                o.positionCS = vp.positionCS;
                return o;
            }

            // a tangent-space normal turned by angle (sin, cos) in the texture plane
            half3 RotateTS(half3 n, float s, float c) { return half3(n.x * c - n.y * s, n.x * s + n.y * c, n.z); }

            void Frag(Varyings input, out half4 outColor : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 nGeo = normalize(input.normalWS);
                float3 pos = input.positionWS;

                // --- weathering, projected in world space (three planes, blended by the normal)
                float3 bw = pow(abs(nGeo), 4.0); bw /= (bw.x + bw.y + bw.z + 1e-5);
                float invW = 1.0 / _WeatherMeters;
                half4 wx = SAMPLE_TEXTURE2D(_WeatherMap, sampler_WeatherMap, pos.zy * invW);
                half4 wy = SAMPLE_TEXTURE2D(_WeatherMap, sampler_WeatherMap, pos.xz * invW + 0.31);
                half4 wz = SAMPLE_TEXTURE2D(_WeatherMap, sampler_WeatherMap, pos.xy * invW + 0.57);
                half4 weather = wx * bw.x + wy * bw.y + wz * bw.z;
                half sides = saturate(1.0 - bw.y);           // streaks run down walls, not across floors

                // --- the scanned surface, twice, the second turned and shifted; blended by noise and height
                float2 uvA = input.uv / _TileMeters;
                float s = 0.6816 * _AntiTileRotate, c = lerp(1.0, 0.7317, _AntiTileRotate);   // about 43 degrees, or none
                float2 uvB = float2(uvA.x * c - uvA.y * s, uvA.x * s + uvA.y * c) + float2(0.37, 0.71);
                half4 colA = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvA);
                half4 colB = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvB);
                half4 mA = SAMPLE_TEXTURE2D(_MaskMap, sampler_BaseMap, uvA);
                half4 mB = SAMPLE_TEXTURE2D(_MaskMap, sampler_BaseMap, uvB);
                half3 nA = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_BaseMap, uvA), _NormalStrength);
                half3 nB = RotateTS(UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_BaseMap, uvB), _NormalStrength), -s, c);
                half t = saturate((weather.a - 0.5) * 3.0 + (mB.b - mA.b) * 1.5 + 0.5) * _AntiTile;
                half3 albedo = lerp(colA.rgb, colB.rgb, t);
                half4 mask = lerp(mA, mB, t);
                half3 nTS = normalize(lerp(nA, nB, t));

                // --- formwork panels (the grid of joints and tie holes the walls have always had)
                float2 uvP = input.uv / _PanelMeters;
                half3 nP = UnpackNormalScale(SAMPLE_TEXTURE2D(_PanelNormal, sampler_PanelNormal, uvP), _PanelStrength);
                nTS = normalize(half3(nTS.xy + nP.xy, nTS.z * nP.z));

                // --- micro detail (pores, grain) for close range; mips take it away with distance
                half3 nD = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailNormal, input.uv / _DetailMeters + 0.13), _DetailStrength);
                nTS = normalize(half3(nTS.xy + nD.xy, nTS.z * nD.z));

                // --- tint, pours, streaks, grime
                albedo *= _BaseColor.rgb;
                albedo *= lerp(1.0 - _PourVariation, 1.0 + _PourVariation, weather.r);
                half streak = weather.g * sides * _StreakStrength;
                half grime = weather.b * _GrimeStrength;
                albedo *= (1.0 - streak * 0.55) * (1.0 - grime * 0.5);
                half smooth = saturate(mask.g * _SmoothScale * (1.0 - grime * 0.4) + streak * 0.05);
                half ao = lerp(1.0, mask.r, _AOStrength);

                SurfaceData sd = (SurfaceData)0;
                sd.albedo = albedo;
                sd.alpha = 1;
                sd.metallic = saturate(mask.a * _Metallic);
                sd.specular = 0;
                sd.smoothness = smooth;
                sd.occlusion = ao;
                sd.normalTS = nTS;

                InputData id = (InputData)0;
                id.positionWS = pos;
                float sgn = input.tangentWS.w;
                float3 bit = sgn * cross(nGeo, input.tangentWS.xyz);
                half3x3 tbn = half3x3(input.tangentWS.xyz, bit, nGeo);
                id.tangentToWorld = tbn;
                id.normalWS = NormalizeNormalPerPixel(TransformTangentToWorld(nTS, tbn));
                id.viewDirectionWS = GetWorldSpaceNormalizeViewDir(pos);
            #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                id.shadowCoord = TransformWorldToShadowCoord(pos);
            #endif
                id.fogCoord = InitializeInputDataFog(float4(pos, 1.0), input.fogFactor);
                id.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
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

                half4 color = UniversalFragmentPBR(id, sd);
                color.rgb = MixFog(color.rgb, id.fogCoord);
                color.a = 1;
                outColor = color;
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------ shadows
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; };

            V ShadowVert(A input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                V o;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                o.positionCS = ApplyShadowClamping(positionCS);
                return o;
            }
            half4 ShadowFrag(V input) : SV_Target { return 0; }
            ENDHLSL
        }

        // ------------------------------------------------------------------ depth (prepass)
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DVert
            #pragma fragment DFrag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            struct A { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; };
            V DVert(A input) { UNITY_SETUP_INSTANCE_ID(input); V o; o.positionCS = TransformObjectToHClip(input.positionOS.xyz); return o; }
            half DFrag(V input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }

        // ------------------------------------------------------------------ depth + normals (SSAO)
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex NVert
            #pragma fragment NFrag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            V NVert(A input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                V o; o.positionCS = TransformObjectToHClip(input.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(input.normalOS); return o;
            }
            void NFrag(V input, out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                float3 n = normalize(input.normalWS);
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 oct = PackNormalOctQuadEncode(n);
                outNormalWS = half4(PackFloat2To888(saturate(oct * 0.5 + 0.5)), 0.0);
            #else
                outNormalWS = half4(n, 0.0);
            #endif
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}

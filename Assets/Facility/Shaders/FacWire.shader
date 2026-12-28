// Thin wires and narrow bars that stay calm in the distance. A wire is never drawn thinner than a pixel: it is widened to one and becomes just as much more transparent
// (its light on the screen stays the same). "Cover" is the other half for gratings: a flat strip that takes over where the bars get closer together than the pixels.
Shader "VANTH/Facility Wire"
{
    Properties
    {
        [MainColor] _BaseColor ("Colour", Color) = (0.1, 0.12, 0.12, 1)
        _Metal ("Metal", Range(0, 1)) = 0
        _Rough ("Roughness", Range(0.05, 1)) = 0.5
        _Radius ("Radius of the wire (m)", Float) = 0.0024
        [ToggleUI] _Cover ("Strip over a grating", Float) = 0
        _Pitch ("Grating: distance of the bars, along world x (m)", Float) = 0.0484
        _Bar ("Grating: width and height of a bar (m)", Vector) = (0.004, 0.0022, 0, 0)
        _Deep ("Grating: colour between the bars", Color) = (0.004, 0.004, 0.004, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Wire" Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #define _SCREENSPACEREFLECTIONS_OFF 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float4 _Bar; float4 _Deep; float _Metal; float _Rough; float _Radius; float _Cover; float _Pitch;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float thin : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = TransformObjectToWorld(i.positionOS.xyz), n = TransformObjectToWorldNormal(i.normalOS); o.thin = 1.0;
                if (_Cover < 0.5) { float pixel = 2.0 * max(TransformWorldToHClip(p).w, 0.01) / (_ScaledScreenParams.y * abs(UNITY_MATRIX_P._m11)); float r = max(_Radius, pixel * 0.62); p += n * (r - _Radius); o.thin = _Radius / r; }
                o.positionWS = p; o.positionCS = TransformWorldToHClip(p); o.normalWS = n; return o;
            }
            half3 Lit(float3 p, half3 n, half3 v, float2 uv)
            {
                half3 d = _BaseColor.rgb * (1.0 - _Metal), f0 = lerp(half3(0.04, 0.04, 0.04), _BaseColor.rgb, _Metal); half nv = saturate(dot(n, v)); half g = 1.0 - nv; g *= g * g * g * g;
                half3 c = max(SampleSH(n), 0.0) * d + GlossyEnvironmentReflection(reflect(-v, n), p, _Rough, 1.0, uv) * (f0 + (max(1.0 - _Rough, f0) - f0) * g);
                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                InputData inputData = (InputData)0; inputData.positionWS = p; inputData.normalizedScreenSpaceUV = uv; uint count = GetAdditionalLightsCount(); float a2 = _Rough * _Rough; a2 *= a2;
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, p); float3 h = SafeNormalize(float3(l.direction) + float3(v)); float nh = saturate(dot(n, h)), q = nh * nh * (a2 - 1.0) + 1.0;
                    c += (d + min(a2 / max(q * q, 1e-6) * 0.25, 6.0) * f0) * l.color * l.distanceAttenuation * saturate(dot(n, l.direction));
                LIGHT_LOOP_END
                #endif
                return c;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); half3 n = normalize(i.normalWS), v = GetWorldSpaceNormalizeViewDir(i.positionWS); float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                if (_Cover < 0.5) return half4(Lit(i.positionWS, n, v, uv), i.thin);
                float foot = fwidth(i.positionWS.x) / _Pitch, side = abs(v.x) / max(v.y, 0.02) * _Bar.y, all = saturate((_Bar.x + side) / _Pitch);      // how much of the grating is steel from here: tops and the fronts of the bars
                half3 steel = lerp(Lit(i.positionWS, half3(0, 1, 0), v, uv), Lit(i.positionWS, normalize(half3(sign(v.x), 0.25, 0)), v, uv), side / (_Bar.x + side));
                return half4(lerp(_Deep.rgb, steel, all), smoothstep(0.22, 0.55, foot));
            }
            ENDHLSL
        }
    }
}

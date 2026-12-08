// The Light Relay's beam: a camera-facing ribbon (LineRenderer, View alignment, Tile texture mode) drawn
// additively. A thin white core with a soft halo around it; faint dust drifting along the beam gives it a little
// volume without a real volumetric pass. Vertex colour alpha fades the whole beam (the light coming up).
// Fog swallows it with distance. Cheap: no lighting, no depth reads, one pass.
Shader "VANTH/RelayBeam"
{
    Properties
    {
        _Color ("Color", Color) = (0.92, 0.95, 1, 1)
        _Core ("Core Intensity", Range(0, 8)) = 2.6
        _CoreWidth ("Core Sharpness", Range(5, 200)) = 70
        _Halo ("Halo Intensity", Range(0, 1)) = 0.16
        _HaloWidth ("Halo Sharpness", Range(0.5, 20)) = 4
        _Dust ("Dust Amount", Range(0, 1)) = 0.45
        _Drift ("Dust Drift (m/s)", Float) = 0.35
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Core, _CoreWidth, _Halo, _HaloWidth, _Dust, _Drift;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; float fog : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.uv = v.uv;
                o.color = v.color;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float v = i.uv.y * 2.0 - 1.0;               // across the ribbon, -1..1
                float core = exp(-v * v * _CoreWidth);
                float halo = exp(-v * v * _HaloWidth);
                // Dust: slow motes along the beam (uv.x is metres along it in Tile mode).
                float n = vnoise(float2(i.uv.x * 1.3 - _Time.y * _Drift, v * 2.5 + 7.0));
                n = n * 0.7 + 0.3 * vnoise(float2(i.uv.x * 4.1 + _Time.y * _Drift * 0.6, v * 6.0));
                float dust = lerp(1.0, 0.45 + 1.1 * n, _Dust);
                half3 c = _Color.rgb * (core * _Core + halo * _Halo * dust) * i.color.a;
                c = MixFogColor(c, half3(0, 0, 0), i.fog);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}

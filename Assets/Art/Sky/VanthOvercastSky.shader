// VANTH overcast sky (URP skybox). One pass, no textures.
// - Slate zenith fading to a pale, hazy horizon.
// - Two layers of procedural cloud (fbm value noise projected on a sky plane), drifting slowly.
//   Large dark masses under a lighter broken layer = heavy, eerie overcast.
// - A dense cloud band piles up at the horizon so the floating world sits inside a closed, endless space.
// - Below the horizon: the cloud sea colour, so the world never shows an empty void.
// - A diffuse sun glow (no hard disc) follows the main directional light.
Shader "VANTH/OvercastSky"
{
    Properties
    {
        _ZenithColor ("Zenith", Color) = (0.30, 0.33, 0.38, 1)
        _HorizonColor ("Horizon", Color) = (0.63, 0.66, 0.70, 1)
        _BelowColor ("Below Horizon", Color) = (0.56, 0.59, 0.63, 1)
        _CloudLit ("Cloud Lit", Color) = (0.74, 0.76, 0.79, 1)
        _CloudShadow ("Cloud Shadow", Color) = (0.27, 0.29, 0.33, 1)
        _SunGlowColor ("Sun Glow", Color) = (1.0, 0.96, 0.9, 1)
        _SunGlowStrength ("Sun Glow Strength", Range(0, 2)) = 0.45
        _SunGlowPower ("Sun Glow Tightness", Range(1, 64)) = 7
        _CloudScale ("Cloud Scale", Float) = 1.3
        _Coverage ("Cloud Coverage", Range(0, 1)) = 0.42
        _Softness ("Cloud Softness", Range(0.01, 1)) = 0.32
        _MassStrength ("Dark Mass Strength", Range(0, 1)) = 0.65
        _HorizonBand ("Horizon Cloud Band", Range(0, 1)) = 0.75
        _Drift ("Drift (xy)", Vector) = (0.006, 0.0025, 0, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            Name "Sky"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor, _HorizonColor, _BelowColor, _CloudLit, _CloudShadow, _SunGlowColor;
                half _SunGlowStrength, _SunGlowPower, _Coverage, _Softness, _MassStrength, _HorizonBand;
                float _CloudScale;
                float4 _Drift;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i), b = hash21(i + float2(1, 0)), c = hash21(i + float2(0, 1)), d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbm(float2 p)
            {
                float s = 0.0, a = 0.5;
                [unroll] for (int i = 0; i < 5; i++)
                {
                    s += vnoise(p) * a;
                    p = p * 2.03 + float2(17.1, 9.3);
                    a *= 0.5;
                }
                return s;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                float t = _Time.y;

                // Base gradient.
                half3 col = lerp(_HorizonColor.rgb, _ZenithColor.rgb, pow(saturate(h), 0.55));
                col = lerp(col, _BelowColor.rgb, saturate(-h * 6.0));

                // Cloud plane projection (stretches toward the horizon like a real layer).
                float2 uv = d.xz / (max(h, 0.0) + 0.09) * _CloudScale;
                float2 drift = _Drift.xy * t;

                float detail = fbm(uv + drift);
                float masses = fbm(uv * 0.23 + drift * 0.45 + 31.7);
                // Fake lighting: sample offset toward the sun; denser toward the sun = darker underside.
                float3 sunDir = normalize(_MainLightPosition.xyz);
                float2 sunUV = sunDir.xz * 0.12;
                float detailToSun = fbm(uv + drift + sunUV);

                float density = detail * 0.62 + masses * 0.55;
                half cover = smoothstep(_Coverage, _Coverage + _Softness, density);
                half light = saturate(0.55 + (detail - detailToSun) * 3.0);
                half3 cloudCol = lerp(_CloudShadow.rgb, _CloudLit.rgb, light);
                // Big masses darken their cores: heavy, threatening overcast.
                cloudCol = lerp(cloudCol, _CloudShadow.rgb * 0.85, saturate((masses - 0.5) * 3.0) * _MassStrength);

                half aboveFade = smoothstep(-0.02, 0.06, h);
                col = lerp(col, cloudCol, cover * aboveFade * 0.92);

                // Dense band piled on the horizon, slightly darker underneath.
                half band = exp(-abs(h) * 14.0) * _HorizonBand;
                half3 bandCol = lerp(_HorizonColor.rgb, _CloudShadow.rgb * 1.3, 0.25 + masses * 0.3);
                col = lerp(col, bandCol, band * 0.6);

                // Below horizon: a dim cloud floor, broken by noise.
                if (h < 0.0)
                {
                    float2 uvb = d.xz / (-h + 0.09) * 1.7;
                    float n = fbm(uvb + drift * 0.6);
                    col = lerp(col, lerp(_BelowColor.rgb * 0.82, _CloudLit.rgb, n), saturate(-h * 4.0) * 0.6);
                }

                // Diffuse sun glow through the overcast.
                half sun = pow(saturate(dot(d, sunDir)), _SunGlowPower);
                col += _SunGlowColor.rgb * sun * _SunGlowStrength * (1.0 - cover * 0.55);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

// The water in the sump. Still, a little murky, seen from the bridge, the edge of the pit and from inside it.
//   below    the floor and the pipes, bent the way water bends them (the ray is followed to the floor of the basin), swallowed by depth
//   mirror   a real picture of the hall from under the water line (StationWater), shifted by the waves
//   on top   dust and scum along the walls, a thin oil film, a few bubbles, rings from drops and from the player's legs
// Drawn after everything solid and before the other see-through things.
Shader "VANTH/Station Water"
{
    Properties
    {
        [NoScaleOffset] _Waves ("Slope, height, light net", 2D) = "gray" {}
        [NoScaleOffset] _Film ("Oil, dust, bubbles", 2D) = "black" {}
        _Basin ("Basin (x0, x1, z0, z1)", Vector) = (29.5, 38.5, 284, 286.2)
        _Floor ("Height of its floor", Float) = -1.7
        _Take ("Light swallowed per metre", Vector) = (3.1, 1.55, 2.1, 0)
        _Murk ("Colour of what floats in it", Color) = (0.10, 0.13, 0.085, 1)
        _Slope ("Waves", Range(0, 0.1)) = 0.012
        _Net ("Light net on the floor", Range(0, 1)) = 0.35
        _Dust ("Dust", Range(0, 1)) = 0.5
        _DustColor ("Dust colour", Color) = (0.23, 0.205, 0.16, 1)
        _Oil ("Oil", Range(0, 1)) = 0.6
        _Gain ("Strength of the mirror for dim things (lamps stay as they are)", Range(1, 4)) = 2
        _Above ("How far the mirrored things are above the water", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }
            Blend Off ZWrite On ZTest LEqual Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Basin, _Take; half4 _Murk, _DustColor; float _Floor, _Slope, _Net, _Dust, _Oil, _Above, _Gain;
            CBUFFER_END
            TEXTURE2D(_Waves); SAMPLER(sampler_Waves); TEXTURE2D(_Film); TEXTURE2D(_Mirror); SAMPLER(sampler_linear_clamp);
            // set by StationWater every frame
            float4 _Rings[8];       // x, z, age in seconds, strength
            float4 _Posts[8];       // x, z, radius of what stands in the water
            float4 _Light[12];      // baked light on the water, from west to east
            float _MirrorOn;

            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 pos : TEXCOORD0; };
            V Vert(A i) { V o; o.pos = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.pos); return o; }

            float2 Turn(float2 p) { return float2(p.x * 0.7986 - p.y * 0.6018, p.x * 0.6018 + p.y * 0.7986); }
            float2 Back(float2 p) { return float2(p.x * 0.7986 + p.y * 0.6018, -p.x * 0.6018 + p.y * 0.7986); }

            half4 Frag(V i) : SV_Target
            {
                float3 pos = i.pos, eye = GetCameraPositionWS(); float2 p = pos.xz; float t = _Time.y; float3 view = normalize(eye - pos); float px = max(length(fwidth(p)), 1e-5);

                // ---- waves: two layers that drift against each other, so nothing travels
                float2 uA = p / 2.0 + t * float2(0.012, 0.008), uB = Turn(p) / 1.31 + t * float2(-0.011, 0.014);
                half4 wA = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, uA), wB = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, uB);
                float2 s = ((wA.rg * 2 - 1) * 4 + Back((wB.rg * 2 - 1) * 4) * 0.8) * _Slope;
                float still = 0;
                [loop] for (int r = 0; r < 8; r++)
                {
                    float4 g = _Rings[r]; UNITY_BRANCH if (g.w <= 0) continue;
                    float2 d = p - g.xy; float R = length(d), front = 0.05 + 0.27 * g.z, wide = 0.035 + 0.085 * g.z, x = R - front; float len = 0.034 + 0.018 * g.z;
                    float a = g.w * exp(-1.25 * g.z) / (1.0 + 4.0 * front) * exp(-x * x / (2 * wide * wide)) * saturate(len / (px * 3) - 0.6);
                    s += d / max(R, 0.01) * cos(6.2832 * x / len) * a * 0.42; still += a;
                }
                // ---- walls and pipes: the water climbs them a few millimetres, and what floats gathers there
                float4 e = float4(p.x - _Basin.x, _Basin.y - p.x, p.y - _Basin.z, _Basin.w - p.y); float wall = min(min(e.x, e.y), min(e.z, e.w)); float2 to = wall == e.x ? float2(-1, 0) : wall == e.y ? float2(1, 0) : wall == e.z ? float2(0, -1) : float2(0, 1);
                [loop] for (int k = 0; k < 8; k++) { float2 d = p - _Posts[k].xy; float R = length(d) - _Posts[k].z; if (_Posts[k].z > 0 && R < wall) { wall = R; to = -d / max(length(d), 1e-3); } }
                wall = max(wall, 0); s -= to * 0.30 * exp(-wall / 0.007) * saturate(0.006 / px - 0.25);
                float3 n = normalize(float3(-s.x, 1, -s.y));

                // ---- mirror. The picture was taken from the eye's mirror image through the water's own outline, so on calm water a point shows itself
                float nv = saturate(dot(n, view)); float c = sqrt(1 - (1 - nv * nv) / 1.777); float rs = (nv - 1.333 * c) / (nv + 1.333 * c), rp = (c - 1.333 * nv) / (c + 1.333 * nv); float fres = 0.5 * (rs * rs + rp * rp);
                float3 ref = reflect(-view, n); ref.y = max(ref.y, 0.03); float h = eye.y - pos.y; float2 hit = p + ref.xz * (_Above / ref.y), low = eye.xz; float2 q = low + (hit - low) * (h / (_Above + h));
                q = p + clamp(q - p, -0.6, 0.6); float2 uv = (q - _Basin.xz) / (_Basin.yw - _Basin.xz); uv.x = 1 - uv.x;
                float2 light2 = saturate((p.x - _Basin.x) / (_Basin.y - _Basin.x)) * 11; int at = min((int)light2.x, 10); float3 light = lerp(_Light[at].rgb, _Light[at + 1].rgb, light2.x - at);
                float3 mirror = _MirrorOn > 0.5 ? SAMPLE_TEXTURE2D_BIAS(_Mirror, sampler_linear_clamp, uv, 0.4).rgb : light * 0.4; mirror *= lerp(_Gain, 1, saturate(dot(mirror, 0.333) * 0.5));

                // ---- below: follow the bent ray to the floor or a side of the basin, and look there
                float3 down = refract(-view, n, 1.0 / 1.333); float len = (pos.y - _Floor) / max(-down.y, 0.05);
                len = min(len, min(down.x > 0 ? e.y / max(down.x, 1e-4) : e.x / max(-down.x, 1e-4), down.z > 0 ? e.w / max(down.z, 1e-4) : e.z / max(-down.z, 1e-4)));
                float3 end = pos + down * len; float2 own = GetNormalizedScreenSpaceUV(i.positionCS), sv = ComputeNormalizedDeviceCoordinates(end, UNITY_MATRIX_VP);
                float2 rim = min(sv, 1 - sv); sv = lerp(own, saturate(sv), smoothstep(0.0, 0.035, min(rim.x, rim.y)));
                float3 seen = ComputeWorldSpacePosition(sv, SampleSceneDepth(sv), UNITY_MATRIX_I_VP);
                // something above the water is in the way, there or close by: the colour picture is half as large as the screen, its edges reach 3 to 4 pixels over
                float2 o = 5.0 / _ScaledScreenParams.xy; bool block = seen.y > pos.y + 0.004; float4 near = float4(SampleSceneDepth(sv + float2(o.x, 0)), SampleSceneDepth(sv - float2(o.x, 0)), SampleSceneDepth(sv + float2(0, o.y)), SampleSceneDepth(sv - float2(0, o.y)));
                block = block || ComputeWorldSpacePosition(sv + float2(o.x, 0), near.x, UNITY_MATRIX_I_VP).y > pos.y + 0.004 || ComputeWorldSpacePosition(sv - float2(o.x, 0), near.y, UNITY_MATRIX_I_VP).y > pos.y + 0.004 || ComputeWorldSpacePosition(sv + float2(0, o.y), near.z, UNITY_MATRIX_I_VP).y > pos.y + 0.004 || ComputeWorldSpacePosition(sv - float2(0, o.y), near.w, UNITY_MATRIX_I_VP).y > pos.y + 0.004;
                if (block) { sv = own; seen = ComputeWorldSpacePosition(sv, SampleSceneDepth(sv), UNITY_MATRIX_I_VP); }
                float deep = clamp(pos.y - seen.y, 0, 0.6), way = min(distance(seen, pos), 2.5);
                float3 below = SampleSceneColor(sv);
                half net = SAMPLE_TEXTURE2D(_Waves, sampler_Waves, seen.xz / 2.0 + t * float2(0.012, 0.008)).a * SAMPLE_TEXTURE2D(_Waves, sampler_Waves, Turn(seen.xz) / 1.31 + t * float2(-0.011, 0.014)).a * 16;
                below *= 1 + (min(net, 3) - 1) * _Net * saturate(deep * 4);
                float3 thru = exp(-_Take.rgb * (way + deep)); below = below * thru + light * _Murk.rgb * (1 - thru);

                // ---- on top
                half4 fA = SAMPLE_TEXTURE2D(_Film, sampler_Waves, p / 1.6 + s * 0.3 + t * float2(0.0021, 0.0012)), fB = SAMPLE_TEXTURE2D(_Film, sampler_Waves, Turn(p) / 2.7 + t * float2(-0.0011, 0.0016));
                float shore = exp(-wall / 0.085) * 0.34 + exp(-wall / 0.45) * 0.10 + exp(-(e.y + e.z) / 0.6) * 0.20 + exp(-(e.y + e.w) / 0.5) * 0.16;      // the outlet pushes it to the far end
                half raft = fA.g * 0.62 + fB.g * 0.38 + shore - (1 - _Dust) * 0.4 - still * 0.5; half dust = smoothstep(0.66, 0.86, raft); half specks = smoothstep(0.955, 0.985, fA.g + shore * 0.05) * 0.6; dust = max(dust * (0.55 + 0.45 * fB.g), specks);
                half foam = fA.b * smoothstep(0.55, 0.75, raft) * saturate(0.006 / px);
                float film = smoothstep(0.52, 0.80, fB.r) * _Oil * (1 - dust); float thick = 90 + 430 * fA.r; float3 wave = cos(12.566 * 1.47 * thick * sqrt(1 - (1 - nv * nv) / 2.16) / float3(610, 545, 465));
                float3 mir = mirror * fres * lerp(1.0, (0.0387 - 0.019 * wave) / 0.0204, film) ;
                float3 col = below * (1 - fres) * (1 - 0.10 * film) + mir * (1 - dust * 0.8);
                col = lerp(col, light * _DustColor.rgb * (0.8 + 0.4 * fA.g) + mir * 0.25, dust * 0.62); col += light * foam * 0.10;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

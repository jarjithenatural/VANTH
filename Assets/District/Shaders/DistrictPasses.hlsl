// Shadow, depth and normal passes, the same for every solid shader of the district.
#ifndef DISTRICT_PASSES
#define DISTRICT_PASSES
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
float3 _LightDirection; float3 _LightPosition;
struct PA { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct PV { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float2 uv : TEXCOORD1; };
PV ShadowV(PA i)
{
    UNITY_SETUP_INSTANCE_ID(i); PV o; float3 w = Moved(i.p.xyz), n = TransformObjectToWorldNormal(i.n);
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 l = normalize(_LightPosition - w);
#else
    float3 l = _LightDirection;
#endif
    o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, n, l))); o.n = n; o.uv = i.uv; return o;
}
PV DepthV(PA i) { UNITY_SETUP_INSTANCE_ID(i); PV o; o.cs = TransformWorldToHClip(Moved(i.p.xyz)); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
#ifndef DIS_CLIP
#define DIS_CLIP(uv)
#endif
half4 ShadowF(PV i) : SV_Target { DIS_CLIP(i.uv); return 0; }
half DepthF(PV i) : SV_Target { DIS_CLIP(i.uv); return i.cs.z; }
half4 NormalF(PV i, bool front : SV_IsFrontFace) : SV_Target
{
    DIS_CLIP(i.uv); float3 n = normalize(i.n) * (front ? 1 : -1);
#if defined(_GBUFFER_NORMALS_OCT)
    return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n) * 0.5 + 0.5)), 0);
#else
    return half4(n, 0);
#endif
}
#endif

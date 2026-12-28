// Shared by the district's shaders. The sky's light is measured per corner of the mesh (how much sky that place sees), so walls darken under
// eaves, in courtyards and inside ruins the way they do under a closed overcast, without light maps.
#ifndef DISTRICT_CORE
#define DISTRICT_CORE
// pictures of the surroundings are always blended and fitted to the street they were taken in (both are on in the project's pipeline asset)
#define _REFLECTION_PROBE_BLENDING 1
#define _REFLECTION_PROBE_BOX_PROJECTION 1
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
TEXTURE2D(_DisNoise); SAMPLER(sampler_DisNoise);          // R slow clouds, G patches, B streaks (long in v), A fine grain
half4 Noise(float2 uv) { return SAMPLE_TEXTURE2D(_DisNoise, sampler_DisNoise, uv); }
half Lum(half3 c) { return dot(c, half3(0.2126, 0.7152, 0.0722)); }
half3 Sat(half3 c, half s) { return lerp(Lum(c).xxx, c, s); }
half3 UnpackN(half4 t, half k) { half3 n; n = UnpackNormalScale(t, k); return n; }

// surface frame from the texture coordinates (all of them are laid out in metres)
void Frame(float3 pos, float3 n, float2 uv, out float3 T, out float3 B)
{
    float3 px = ddx(pos), py = ddy(pos); float2 ux = ddx(uv), uy = ddy(uv); float3 a = cross(py, n), b = cross(n, px);
    T = a * ux.x + b * uy.x; B = a * ux.y + b * uy.y; float m = max(dot(T, T), dot(B, B)); float k = m > 1e-20 ? rsqrt(m) : 0; T *= k; B *= k;
}
float3 Tilt(float3 n, float3 T, float3 B, half3 t) { return normalize(T * t.x + B * t.y + n * t.z); }

// ---- what the wind moves, and what gives way to the player. The same in every pass, so shadow and picture stay together.
float4 _DisPlayer;      // feet of the player, w = 1 while there is one (DistrictPlayer)
float Gust(float2 p) { float t = _Time.y; return saturate(0.45 + 0.35 * sin(t * 0.41 + p.x * 0.031 + p.y * 0.023) + 0.28 * sin(t * 0.93 + p.x * 0.07) * sin(t * 0.17 + 1.7)); }
static const float2 WindTo = float2(0.55, 0.835);
float3 Aside(float3 w, float reach) { float2 d = w.xz - _DisPlayer.xz; float r = length(d) + 1e-3; float in_ = _DisPlayer.w * step(_DisPlayer.y - 0.2, w.y) * step(w.y, _DisPlayer.y + 1.95); return float3(d.x / r, 0, d.y / r) * max(0, reach - r) * in_; }
float3 ClothMove(float3 os, float3 w) { float d = max(0, -os.y), t = _Time.y, g = Gust(w.xz); float2 o = WindTo * (d * d * (0.02 + 0.16 * g) + d * (0.010 + 0.022 * g) * sin(t * 2.9 + w.x * 3.3 + w.y * 2.1)); return float3(o.x, -d * d * 0.02 * g, o.y) + Aside(w, 0.62) * saturate(d * 3); }
float3 TreeMove(float3 os) { float3 root = UNITY_MATRIX_M._m03_m13_m23; float h = max(0, os.y), t = _Time.y, ph = dot(root.xz, float2(0.37, 0.61)), g = Gust(root.xz), k = h * h * 0.00085; float2 o = WindTo * k * (0.4 + 0.9 * g + 0.45 * sin(t * 1.55 + ph)) + float2(-WindTo.y, WindTo.x) * k * 0.35 * sin(t * 1.1 + ph * 1.7); return float3(o.x, 0, o.y); }
float3 Moved(float3 os)
{
    float3 w = TransformObjectToWorld(os);
#if defined(_SWAY_CLOTH)
    w += ClothMove(os, w);
#elif defined(_SWAY_TREE)
    w += TreeMove(os);
#endif
    return w;
}
// ---- how high above the ground a place is (DistrictAir hands over a map of the ground's height). Dirt splashes up walls and posts from there.
TEXTURE2D(_DisFloor); SAMPLER(sampler_DisFloor); float4 _DisFloorBox;      // corner x, z; one over the size x, z (0 = no map)
float Above(float3 w) { float2 uv = (w.xz - _DisFloorBox.xy) * _DisFloorBox.zw; if (_DisFloorBox.z <= 0 || any(uv != saturate(uv))) return 9; return w.y - SAMPLE_TEXTURE2D_LOD(_DisFloor, sampler_DisFloor, uv, 0).r; }

// ---- the air. Thin haze between the eye and things: what is far loses colour and contrast first, then turns into the sky's own grey.
half3 HazeTo(float3 dir) { float2 a = normalize(dir.xz + 1e-4), b = normalize(_MainLightPosition.xz + 1e-4); half k = dot(a, b) * 0.5 + 0.5; return unity_FogColor.rgb * lerp(half3(0.955, 0.965, 0.98), half3(1.055, 1.045, 1.02), k * k); }
half3 Air(half3 c, float3 pos, half fog)
{
    float3 d = pos - _WorldSpaceCameraPos; float r = length(d); half keep = ComputeFogIntensity(InitializeInputDataFog(float4(pos, 1), fog)); keep *= 1 - 0.085 * (1 - exp(-r / 170.0)) * step(keep, 0.99999);
    half f = 1 - keep; c = lerp(c, Lum(c).xxx, f * 0.35); return lerp(c, HazeTo(d), f);
}

// ---- the small shadow where a thing stands on another: a short walk towards the light through the picture's depth. The shadow map is too coarse for it.
float4 _DisRoomA, _DisRoomB;     // the entrance hall: there the mirror image is the room itself
half InRoom(float3 p) { float3 k = step(_DisRoomA.xyz, p) * step(p, _DisRoomB.xyz); return k.x * k.y * k.z; }
float _DisContact;      // 1 where the camera has a depth picture before it draws (DistrictAir)
half Contact(float3 pos, float3 n, float4 cs)
{
    float3 L = _MainLightPosition.xyz; float d = LinearEyeDepth(cs.z, _ZBufferParams); if (_DisContact < 0.5 || d > 34 || dot(n, L) < 0.03) return 1;
    float len = 0.14 + 0.020 * d; float3 a = pos + n * (0.003 + 0.0014 * d); float4 c0 = TransformWorldToHClip(a), c1 = TransformWorldToHClip(a + L * len); const int N = 12; float j = InterleavedGradientNoise(cs.xy, 0) * 0.6 + 0.2; half hit = 0;
    [loop] for (int i = 0; i < N; i++)
    {
        float t = (i + j) / N; t *= lerp(0.35, 1, t); float4 c = lerp(c0, c1, t); float2 uv = c.xy / c.w * 0.5 + 0.5; uv.y = 1 - uv.y; if (any(uv != saturate(uv))) break;
        float e = c.w - LinearEyeDepth(LOAD_TEXTURE2D_X_LOD(_CameraDepthTexture, uint2(uv * _ScaledScreenParams.xy), 0).r, _ZBufferParams); if (e > 0.004 + 0.0022 * d && e < 0.05 + len * 0.7) { hit = 1 - t * t; break; }
    }
    return 1 - hit * 0.85 * saturate((34 - d) / 12);
}

struct DSurf { half3 albedo; half metal; half smooth; half ao; half3 emission; float3 n; half sky; };
half4 DistrictLit(DSurf s, float3 pos, float4 cs, half fog)
{
    float3 v = GetWorldSpaceNormalizeViewDir(pos);
    float3 nx = ddx(s.n), ny = ddy(s.n); float rough = 1.0 - s.smooth; rough *= rough; s.smooth = 1.0 - sqrt(sqrt(saturate(rough * rough + min(0.18, 0.5 * (dot(nx, nx) + dot(ny, ny))))));
    InputData inputData = (InputData)0; inputData.positionWS = pos; inputData.positionCS = cs; inputData.normalWS = s.n; inputData.viewDirectionWS = v; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(cs); inputData.shadowMask = 1;
#if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    inputData.shadowCoord = TransformWorldToShadowCoord(pos);
#endif
    SurfaceData sd = (SurfaceData)0; sd.albedo = saturate(s.albedo); sd.alpha = 1; sd.metallic = s.metal; sd.smoothness = s.smooth; sd.occlusion = s.ao; sd.emission = s.emission; sd.normalTS = half3(0, 0, 1);
#if defined(_DBUFFER)
    ApplyDecalToSurfaceData(cs, sd, inputData); s.n = inputData.normalWS;
#endif
    BRDFData b, coat = (BRDFData)0; half a = 1; InitializeBRDFData(sd, b); AmbientOcclusionFactor shut = CreateAmbientOcclusionFactor(inputData, sd); half dark = shut.indirectAmbientOcclusion;
    // the sky: near-closed places are darker than a straight line, as seen in real courtyards; the half of the sky with the sun behind it is brighter
    half sky = s.sky * s.sky * 0.35 + s.sky * 0.65; float2 sunny = normalize(_MainLightPosition.xz + 1e-4); half side = 1 + 0.17 * dot(s.n.xz, sunny); half3 amb = SampleSH(s.n) * lerp(half3(0.985, 1, 1.02), half3(1.02, 1, 0.975), side * 3 - 2.5) * side;
    // what the ground and the houses across throw back into places the sky does not reach
    half3 bounce = SampleSH(half3(0, 1, 0)) * 0.13 * (1 - sky) * half3(1.05, 1.0, 0.93) * saturate(s.sky * 3); half3 light = (amb * sky + bounce) * GTAOMultiBounce(dark, sd.albedo); half3 col = b.diffuse * light + sd.emission;
    // mirror: a picture of the surroundings, weaker in corners and in places without a view of the sky
    half nv = saturate(dot(s.n, v)); half open = saturate(pow(max(nv + dark, 0), exp2(-16 * b.roughness - 1)) - 1 + dark); half3 mir = GlossyEnvironmentReflection(reflect(-v, s.n), pos, b.perceptualRoughness, 1.0h, inputData.normalizedScreenSpaceUV);
    col += mir * EnvironmentBRDFSpecular(b, Pow4(1 - nv)) * open * max(smoothstep(0.02, 0.55, sky), InRoom(pos));
    Light sun = GetMainLight(inputData, inputData.shadowMask, shut); if (sun.shadowAttenuation > 0.05) sun.shadowAttenuation *= Contact(pos, s.n, cs); col += LightingPhysicallyBased(b, coat, sun, s.n, v, 0, false);
#if defined(_ADDITIONAL_LIGHTS)
    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light lamp = GetAdditionalLight(lightIndex, inputData, inputData.shadowMask, shut); col += LightingPhysicallyBased(b, coat, lamp, s.n, v, 0, false);
    LIGHT_LOOP_END
#endif
    return half4(Air(min(col, 60), pos, fog), 1);
}
#endif

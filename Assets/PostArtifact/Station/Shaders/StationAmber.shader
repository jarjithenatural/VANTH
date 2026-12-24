// The amber the player carries, as it looks in a lit room: a cut stone with its light inside. In the dark stages the plain glowing
// shape is enough; here it looked like a flat orange sticker. Colour and strength still come from AmberHeld (_BaseColor).
Shader "VANTH/Station Amber"
{
    Properties { [HDR] _BaseColor ("Glow", Color) = (1, 0.52, 0.16, 1) }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Amber"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 pos : TEXCOORD0; float3 own : TEXCOORD1; };
            V Vert(A i) { V o; o.pos = TransformObjectToWorld(i.positionOS.xyz); o.own = i.positionOS.xyz; o.positionCS = TransformWorldToHClip(o.pos); return o; }
            half4 Frag(V i) : SV_Target
            {
                float3 n = normalize(cross(ddy(i.pos), ddx(i.pos))), v = normalize(GetCameraPositionWS() - i.pos); n = dot(n, v) < 0 ? -n : n; float nv = saturate(dot(n, v));
                float3 a = abs(i.own); float low = min(a.x, min(a.y, a.z)); float edge = 1 - smoothstep(0.0, 0.055 + fwidth(low), low);      // two faces meet where one coordinate is zero
                float3 bent = refract(-v, n, 1 / 1.54), o = TransformWorldToObjectDir(bent, false); float along = max(0, -dot(i.own, o) / max(dot(o, o), 1e-6)); float core = exp(-dot(i.own + o * along, i.own + o * along) * 5.5);      // how close the look into the stone passes its middle
                float3 vs = mul((float3x3)UNITY_MATRIX_V, n); float shine = pow(saturate(dot(vs, normalize(float3(-0.45, 0.75, 0.55)))), 9);
                float3 col = _BaseColor.rgb * (0.10 + 0.24 * nv + 0.95 * core); col = lerp(col, col * float3(1.0, 0.72, 0.42), 1 - core); col += _BaseColor.rgb * edge * 0.30 + float3(1.0, 0.86, 0.66) * (shine * 0.30 + pow(1 - nv, 4) * 0.12);
                return half4(col, 1);
            }
            ENDHLSL
        }
        Pass   // so that the water and the soft shadows know that the stone is in front of them
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
            CBUFFER_END
            struct V { float4 positionCS : SV_POSITION; float3 pos : TEXCOORD0; };
            V Vert(float4 p : POSITION) { V o; o.pos = TransformObjectToWorld(p.xyz); o.positionCS = TransformWorldToHClip(o.pos); return o; }
            half4 Frag(V i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
        Pass   // so that the water and the soft shadows know that the stone is in front of them
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On 
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
            CBUFFER_END
            struct V { float4 positionCS : SV_POSITION; float3 pos : TEXCOORD0; };
            V Vert(float4 p : POSITION) { V o; o.pos = TransformObjectToWorld(p.xyz); o.positionCS = TransformWorldToHClip(o.pos); return o; }
            half4 Frag(V i) : SV_Target { float3 n = normalize(cross(ddy(i.pos), ddx(i.pos))); n = dot(n, GetCameraPositionWS() - i.pos) < 0 ? -n : n; return half4(n, 0); }
            ENDHLSL
        }
    }
    FallBack Off
}

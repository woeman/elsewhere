// The sea and Loch Ruadh, ported from world.js's water: rippled normals, a fresnel sky sheen and the
// sun's glint; deep winter freezes the loch (and only the loch) into pale ice you can drive on.
Shader "Elsewhere/CarWater"
{
    Properties { _Loch ("Is the loch", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }
        Pass
        {
            Name "WaterForward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "CarCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Loch;
            CBUFFER_END
            float _WTime, _WIce;
            float3 _WDeep, _WShallow, _WLoch;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 posWS : TEXCOORD0; float fog : TEXCOORD1; };
            float hs(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.posWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.posWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.posWS.xz;
                float t = _WTime;
                float3 n = float3(0, 1, 0);
                n.x += 0.09 * sin(p.x * 0.06 + t * 0.9) + 0.05 * sin(p.x * 0.21 - p.y * 0.13 + t * 1.7) + 0.03 * sin(p.y * 0.53 + t * 2.3);
                n.z += 0.09 * sin(p.y * 0.05 - t * 0.8) + 0.05 * sin(p.y * 0.19 + p.x * 0.11 + t * 1.5) + 0.03 * sin(p.x * 0.47 - t * 2.1);
                float ice = _WIce * _Loch;
                n = normalize(lerp(n, float3(0, 1, 0) + float3(hs(floor(p * 0.7)) - 0.5, 0, hs(floor(p * 0.7) + 3.1) - 0.5) * 0.06, ice));
                float3 V = normalize(_WorldSpaceCameraPos - i.posWS);
                float fres = pow(1.0 - max(dot(n, V), 0.0), 4.0);
                float3 base = lerp(lerp(_WDeep, _WShallow, 0.35 + 0.25 * sin(p.x * 0.004 + p.y * 0.003)), _WLoch, _Loch);
                float3 iceC = float3(0.80, 0.88, 0.94) * (0.9 + 0.1 * hs(floor(p * 0.25)));
                base = lerp(base, iceC, ice);
                float3 col = lerp(base, _CwSkyHor, fres * (1.0 - ice * 0.6) * 0.8 + 0.08);
                Light L = GetMainLight();
                float3 Hh = normalize(L.direction + V);
                float spec = pow(max(dot(n, Hh), 0.0), lerp(180.0, 30.0, ice));
                col += L.color * spec * lerp(1.4, 0.4, ice) * 0.35;
                return half4(CwFog(col * _CwExposure, i.fog), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

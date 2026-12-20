// The ringed giant hanging in the sky (world.js makeGiant): kind 0 the banded body, kind 1 its rings with
// the planet's shadow across them. Seen through the same air, faint by day, huge from orbit.
Shader "Elsewhere/VeilGiant"
{
    Properties
    {
        _Kind ("Kind", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _GC ("Centre", Vector) = (0, 0, 0, 0)
        _Axis ("Axis", Vector) = (0, 1, 0, 0)
        _GR ("Radius", Float) = 1500000
        _Band0 ("Band 0", Vector) = (0.82, 0.62, 0.42, 0)
        _Band1 ("Band 1", Vector) = (0.55, 0.36, 0.25, 0)
        _Band2 ("Band 2", Vector) = (0.92, 0.84, 0.7, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry-50" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "VeilCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Kind, _GR, _Cull; float4 _GC, _Axis, _Band0, _Band1, _Band2;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 w : TEXCOORD0; float3 L : TEXCOORD1; float3 T : TEXCOORD2; };
            V vert(A i)
            {
                V o;
                float3 w = TransformObjectToWorld(i.positionOS.xyz); o.w = w;
                atmo(_WorldSpaceCameraPos - _VPC, normalize(w - _WorldSpaceCameraPos), 1e12, _Kind > 0.5 ? 6 : 8, o.L, o.T);
                o.positionCS = FarPlane(TransformWorldToHClip(w));
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                if (_Kind < 0.5)
                {
                    float3 n = normalize(i.w - _GC.xyz);
                    float lat = dot(n, _Axis.xyz);
                    float turb = nz(float2(lat * 2.0 + atan2(n.x, n.z) * 0.02, lat * 0.5 + _VTime * 0.0004)).b;
                    float b = sin(lat * 26.0 + turb * 5.0) * 0.5 + 0.5;
                    float b2 = sin(lat * 61.0 + turb * 9.0) * 0.5 + 0.5;
                    float3 c = lerp(_Band0.rgb, _Band1.rgb, b);
                    c = lerp(c, _Band2.rgb, b2 * 0.4);
                    float nl = dot(n, _VSunDir);
                    float3 lit = c * (smoothstep(-0.05, 0.6, nl) * _VSunI / PI * 0.12 + 0.002);
                    float rim = pow(1.0 - max(dot(n, normalize(_WorldSpaceCameraPos - i.w)), 0.0), 3.0);
                    lit += float3(0.9, 0.7, 0.5) * rim * smoothstep(-0.2, 0.3, nl) * _VSunI * 0.05;
                    return half4(lit * i.T + i.L, 1);
                }
                float r = (length(i.w - _GC.xyz) / _GR - 1.35) / 1.0;
                float dens = nz(float2(r * 3.0, 0.13)).b;
                dens = smoothstep(0.3, 0.7, dens) * (0.4 + 0.6 * nz(float2(r * 11.0, 0.71)).b);
                dens *= smoothstep(0.0, 0.05, r) * smoothstep(1.0, 0.9, r) * (1.0 - smoothstep(0.42, 0.46, r) * smoothstep(0.5, 0.46, r));
                float3 rel = i.w - _GC.xyz;
                float bb = dot(rel, _VSunDir); float sh = (bb < 0.0 && length(rel - _VSunDir * bb) < _GR) ? 0.08 : 1.0;
                float3 c2 = float3(0.92, 0.8, 0.62) * _VSunI / PI * 0.22 * sh;
                return half4(c2 * i.T + i.L * 0.3, dens * 0.85);
            }
            ENDHLSL
        }
    }
}

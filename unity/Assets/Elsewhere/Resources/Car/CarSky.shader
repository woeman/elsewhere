// The Braes' sky dome (world.js buildSky): horizon to zenith gradient in the season's colours, a soft
// glow and a hard disc where the sun is, and the horizon colour below. Drawn first, behind everything.
Shader "Elsewhere/CarSky"
{
    Properties { _Dummy ("Unused", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Background" "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "PreviewType" = "Skybox" }
        Pass
        {
            Name "Sky"
            Tags { "LightMode" = "UniversalForward" }
            Cull Front ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "CarCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Dummy;
            CBUFFER_END
            float3 _CwSunGlow, _CwSunDir;
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings vert(Attributes i)
            {
                Varyings o;
                o.dir = i.positionOS.xyz;
                float3 w = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(w);
                #if UNITY_REVERSED_Z
                    o.positionCS.z = o.positionCS.w * 0.000001;
                #else
                    o.positionCS.z = o.positionCS.w * 0.999999;
                #endif
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = clamp(d.y, -0.2, 1.0);
                float3 c = lerp(_CwSkyHor, _CwSkyTop, pow(max(h, 0.0), 0.55));
                float sd = max(dot(d, normalize(_CwSunDir)), 0.0);
                c += _CwSunGlow * (pow(sd, 8.0) * 0.35 + pow(sd, 900.0) * 3.0);
                c = lerp(c, _CwSkyHor * 0.92, smoothstep(0.0, -0.2, d.y));
                return half4(c * _CwExposure, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

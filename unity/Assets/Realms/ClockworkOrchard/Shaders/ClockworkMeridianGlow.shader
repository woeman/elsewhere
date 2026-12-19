Shader "Elsewhere/ClockworkOrchard/ClockworkMeridianGlow"
{
    Properties
    {
        _BaseColor ("Inlaid Brass Vein", Color) = (0.84, 0.62, 0.26, 1)
        _PulseColor ("Chronos Opal Pulse", Color) = (0.36, 0.94, 0.88, 1)
        _EmissionGain ("Glow Intensity", Range(0.2, 4.0)) = 1.65
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ClockworkMeridianGlowPass"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _PulseColor;
                float _EmissionGain;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float fogCoord : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.posWS);
                OUT.fogCoord = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float r = length(IN.posWS.xz - float2(0.0, 6.0));
                float wave = pow(sin(r * 0.45 - _Time.y * 2.2) * 0.5 + 0.5, 4.0);
                float tick = 0.78 + 0.22 * exp(-frac(_Time.y) * 5.0);
                float3 col = lerp(_BaseColor.rgb, _PulseColor.rgb, wave * 0.65) * _EmissionGain * tick;
                col = MixFog(col, IN.fogCoord);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}

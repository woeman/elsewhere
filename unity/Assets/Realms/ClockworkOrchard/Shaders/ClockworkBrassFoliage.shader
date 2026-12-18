Shader "Elsewhere/ClockworkOrchard/ClockworkBrassFoliage"
{
    Properties
    {
        _BaseColor ("Emerald-Bronze Leaf Base", Color) = (0.14, 0.34, 0.32, 1)
        _TipColor ("Gilded Sunset Tip", Color) = (0.94, 0.66, 0.26, 1)
        _RimColor ("Psychedelic Opal Rim", Color) = (0.36, 0.94, 0.88, 1)
        _EmissionStrength ("Canopy Glow", Range(0, 2.5)) = 0.62
        _TickRate ("Mechanical Sway Tempo", Range(0.2, 4.0)) = 1.0
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off

        Pass
        {
            Name "ClockworkFoliagePass"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _TipColor;
                float4 _RimColor;
                float _EmissionStrength;
                float _TickRate;
            CBUFFER_END

            float4 _ClockworkSunDir;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogCoord : TEXCOORD3;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);

                // Subtle rhythmic mechanical shiver on the orchard beat (tick-settle!)
                float phase = _Time.y * _TickRate + (posWS.x + posWS.z) * 0.08;
                float tickPulse = exp(-frac(phase) * 7.5) * sin(frac(phase) * 24.0);
                float sway = sin(_Time.y * 1.1 + posWS.x * 0.4 + posWS.z * 0.35) * 0.06 + tickPulse * 0.035;
                posWS.x += sway * saturate(IN.uv.y);
                posWS.z += sway * 0.6 * saturate(IN.uv.y);

                OUT.posWS = posWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.uv = IN.uv;
                OUT.fogCoord = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.posWS));
                float3 L = normalize(length(_ClockworkSunDir.xyz) > 0.1 ? _ClockworkSunDir.xyz : float3(0.2, 0.35, 0.92));

                float ndl = saturate(dot(N, L) * 0.5 + 0.5);
                float rim = pow(1.0 - abs(dot(N, V)), 2.6);
                float tipT = saturate(IN.uv.y * 0.75 + ndl * 0.35);

                float3 albedo = lerp(_BaseColor.rgb, _TipColor.rgb, tipT);
                float3 litCol = albedo * (0.34 + 0.85 * ndl);
                litCol += _RimColor.rgb * rim * _EmissionStrength;
                litCol += _TipColor.rgb * pow(tipT, 3.0) * 0.25 * _EmissionStrength;

                litCol = MixFog(litCol, IN.fogCoord);
                return half4(litCol, 1.0);
            }
            ENDHLSL
        }
    }
}

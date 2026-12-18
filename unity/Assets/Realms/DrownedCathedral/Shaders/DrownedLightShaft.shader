Shader "Elsewhere/DrownedCathedral/DrownedLightShaft"
{
    Properties
    {
        _ShaftColor ("Violet Beam Color", Color) = (0.68, 0.34, 1.0, 0.22)
        _AccentColor ("Magenta Edge Color", Color) = (0.95, 0.28, 0.66, 0.16)
        _DriftSpeed ("Dust Drift Speed", Range(0.05, 2.0)) = 0.35
    }

    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "DrownedLightShaftPass"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShaftColor;
                float4 _AccentColor;
                float _DriftSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 posWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionHCS = TransformWorldToHClip(OUT.posWS);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 V = normalize(GetWorldSpaceViewDir(IN.posWS));
                float3 N = normalize(IN.normalWS);
                float edgeFade = pow(abs(dot(N, V)), 1.65);

                // Smooth vertical fade at top and bottom of beam
                float vFade = smoothstep(0.0, 0.24, IN.uv.y) * smoothstep(1.0, 0.18, IN.uv.y);

                // Soft shimmering cathedral dust bands
                float dust = 0.72 + 0.28 * sin(IN.uv.y * 14.0 - _Time.y * _DriftSpeed * 2.5 + IN.uv.x * 6.2831);
                float3 col = lerp(_ShaftColor.rgb, _AccentColor.rgb, smoothstep(0.2, 0.85, IN.uv.y));
                float alpha = _ShaftColor.a * edgeFade * vFade * dust;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}

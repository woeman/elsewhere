Shader "Elsewhere/GardenOfSleepingGods/GardenLightShaft"
{
    Properties
    {
        _ShaftColor ("Dusk Shaft Color", Color) = (0.94, 0.72, 0.56, 1)
        _Opacity ("Opacity", Range(0, 0.5)) = 0.085
        _EdgeSoftness ("Edge Fresnel Softness", Range(1.0, 5.0)) = 2.4
        _DriftSpeed ("Pollen Drift Speed", Float) = 0.16
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "GardenLightShaftPass"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShaftColor;
                float _Opacity;
                float _EdgeSoftness;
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
                float3 posWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.posWS));
                float edge = pow(abs(dot(N, V)), _EdgeSoftness);

                float vFade = smoothstep(0.0, 0.28, IN.uv.y) * smoothstep(1.0, 0.18, IN.uv.y);
                float camDist = length(_WorldSpaceCameraPos - IN.posWS);
                float nearFade = smoothstep(3.0, 12.0, camDist);

                float shimmer = 0.78 + 0.22 * sin(IN.uv.x * 12.566 + _Time.y * _DriftSpeed * 2.0 + IN.uv.y * 4.0);
                float alpha = edge * vFade * nearFade * shimmer * _Opacity;
                return half4(_ShaftColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

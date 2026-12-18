Shader "Elsewhere/FuneralExpress/LightShaft"
{
    Properties
    {
        [HDR] _Color ("Shaft Color", Color) = (0.95, 0.72, 0.42, 1)
        _Alpha ("Opacity", Range(0, 1)) = 0.16
        _FresnelPow ("Edge Softness", Range(0.5, 5)) = 2.0
        _DustSpeed ("Dust Speed", Float) = 1.1
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Alpha;
                half _FresnelPow;
                float _DustSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceViewDir(posWS);
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(IN.viewDirWS);
                float fresnel = pow(abs(dot(N, V)), _FresnelPow);
                float longFade = smoothstep(0.0, 0.22, IN.uv.y) * (1.0 - smoothstep(0.32, 1.0, IN.uv.y));
                float t = _Time.y * _DustSpeed;
                float dust = 0.84 + 0.16 * sin(IN.uv.y * 16.0 - t * 1.4 + IN.uv.x * 6.28318);
                float shimmer = 0.92 + 0.08 * cos(IN.uv.x * 12.566 + t * 0.9);
                half a = (half)(fresnel * longFade * dust * shimmer) * _Alpha;
                half3 c = _Color.rgb * a;
                c = MixFogColor(c, half3(0, 0, 0), IN.fogFactor);
                return half4(c, a);
            }
            ENDHLSL
        }
    }
}

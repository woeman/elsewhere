Shader "Custom/Garden/Waterfall"
{
    Properties
    {
        [HDR] _WaterColor ("Tear Stream Color", Color) = (0.68, 0.86, 0.88, 1)
        [HDR] _FoamColor ("Luminous Mist Foam", Color) = (0.85, 0.96, 0.94, 1)
        _Speed ("Fall Speed", Range(0.2, 5.0)) = 1.65
        _Opacity ("Opacity", Range(0, 1)) = 0.66
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent+5"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "WaterfallPass"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _WaterColor;
                half4 _FoamColor;
                half _Speed;
                half _Opacity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _Speed;
                float2 uv = IN.uv;

                // Continuous organic downward streaks (zero pixel art)
                float s1 = sin(uv.x * 25.13 + sin(uv.y * 8.0 + t * 2.0) * 0.7) * 0.5 + 0.5;
                float s2 = sin(uv.x * 43.98 - uv.y * 14.0 - t * 3.8) * 0.5 + 0.5;
                float s3 = cos(uv.x * 18.85 - uv.y * 22.0 - t * 5.2) * 0.5 + 0.5;
                half foam = pow(saturate(s1 * 0.4 + s2 * 0.35 + s3 * 0.25), 2.2);

                half endFade = smoothstep(0.0, 0.08, uv.y) * (1.0 - smoothstep(0.90, 1.0, uv.y));
                half3 col = lerp(_WaterColor.rgb, _FoamColor.rgb, foam * 0.85);
                col = BlendDistanceFog(col, IN.positionCS);
                half alpha = saturate((0.35 + foam * 0.65) * endFade * _Opacity);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

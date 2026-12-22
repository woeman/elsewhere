Shader "Elsewhere/DrownedCathedral/DrownedPortalVortex"
{
    Properties
    {
        _CoreColor ("Portal Core Violet", Color) = (0.78, 0.52, 1.0, 0.92)
        _OuterColor ("Portal Rim Indigo", Color) = (0.14, 0.08, 0.34, 0.88)
        _SparkColor ("Gateway Teal Spark", Color) = (0.32, 0.94, 0.96, 1.0)
        _SwirlSpeed ("Swirl Speed", Range(0.1, 4.0)) = 1.15
    }

    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "DrownedPortalVortexPass"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _CoreColor;
                float4 _OuterColor;
                float4 _SparkColor;
                float _SwirlSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float fogCoord : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.fogCoord = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 centered = (IN.uv - float2(0.5, 0.45)) * float2(1.4, 1.1);
                float r = length(centered);
                float a = atan2(centered.y, centered.x);
                float t = _Time.y * _SwirlSpeed;

                float spiral = sin(a * 5.0 - r * 14.0 + t * 2.4) * 0.5 + 0.5;
                float rings = sin(r * 18.0 - t * 3.1) * 0.5 + 0.5;
                float core = smoothstep(0.68, 0.06, r);
                float rim = smoothstep(0.52, 0.34, r) * smoothstep(0.12, 0.36, r);

                float3 col = lerp(_OuterColor.rgb, _CoreColor.rgb, core * (0.65 + 0.35 * spiral));
                col += _SparkColor.rgb * pow(spiral * rings, 3.0) * (0.7 + core * 0.9);
                col += _CoreColor.rgb * rim * 0.55;

                float alpha = saturate(smoothstep(0.76, 0.32, r) * 0.92 + rim * 0.25);
                col = MixFog(col, IN.fogCoord);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}

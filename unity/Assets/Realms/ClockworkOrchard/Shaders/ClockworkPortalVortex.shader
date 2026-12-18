Shader "Elsewhere/ClockworkOrchard/ClockworkPortalVortex"
{
    Properties
    {
        _CoreColor ("Amber Brass Core", Color) = (1.0, 0.76, 0.34, 0.94)
        _OuterColor ("Twilight Plum Rim", Color) = (0.28, 0.10, 0.38, 0.88)
        _SparkColor ("Opal Chronos Spark", Color) = (0.36, 0.96, 0.92, 1.0)
        _SwirlSpeed ("Swirl Speed", Range(0.1, 4.0)) = 0.95
    }

    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ClockworkPortalVortexPass"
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
                float2 c = (IN.uv - float2(0.5, 0.45)) * float2(1.4, 1.1);
                float r = length(c);
                float a = atan2(c.y, c.x);
                float t = _Time.y * _SwirlSpeed;

                float gearWave = sin(a * 12.0 + t * 1.8) * 0.04;
                float rings = sin((r + gearWave) * 20.0 - t * 2.8) * 0.5 + 0.5;
                float spiral = sin(a * 6.0 - r * 12.0 + t * 2.0) * 0.5 + 0.5;
                float core = smoothstep(0.68, 0.05, r);

                float3 col = lerp(_OuterColor.rgb, _CoreColor.rgb, core * (0.65 + 0.35 * spiral));
                col += _SparkColor.rgb * pow(rings * spiral, 3.0) * (0.85 + core * 0.8);

                float alpha = saturate(smoothstep(0.76, 0.30, r) * 0.92);
                col = MixFog(col, IN.fogCoord);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}

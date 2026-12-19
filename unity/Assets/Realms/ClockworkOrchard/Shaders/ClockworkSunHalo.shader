Shader "Elsewhere/ClockworkOrchard/ClockworkSunHalo"
{
    Properties
    {
        _CoreColor ("Molten Sun Core", Color) = (1.0, 0.86, 0.46, 0.95)
        _EdgeColor ("Crimson Sunset Corona", Color) = (0.94, 0.28, 0.48, 0.0)
        _RaySpeed ("Corona Rotation Speed", Range(-2, 2)) = 0.22
    }

    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ClockworkSunHaloPass"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _CoreColor;
                float4 _EdgeColor;
                float _RaySpeed;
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
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = (IN.uv - 0.5) * 2.0;
                float r = length(p);
                float a = atan2(p.y, p.x);

                float rays = 0.72 + 0.28 * sin(a * 12.0 + _Time.y * _RaySpeed * 3.0) * sin(a * 24.0 - _Time.y * _RaySpeed * 2.0);
                float glow = smoothstep(1.0, 0.08, r);
                float core = smoothstep(0.45, 0.04, r);

                float3 col = lerp(_EdgeColor.rgb, _CoreColor.rgb, pow(glow, 1.4)) * (0.85 + rays * 0.45);
                float alpha = saturate(pow(glow, 2.1) * rays * 0.78 + core * 0.65);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}

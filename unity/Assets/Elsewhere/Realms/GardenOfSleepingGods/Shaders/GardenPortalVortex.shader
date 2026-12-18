Shader "Elsewhere/GardenOfSleepingGods/GardenPortalVortex"
{
    Properties
    {
        _CoreColor ("Obsidian Core Color", Color) = (0.04, 0.03, 0.08, 1)
        _SwirlColorA ("Swirl Primary Color", Color) = (0.34, 0.82, 0.86, 1)
        _SwirlColorB ("Swirl Accent Color", Color) = (0.68, 0.34, 0.84, 1)
        _RimGlow ("Rim HDR Glow", Range(0.2, 2.2)) = 1.25
        _SwirlSpeed ("Swirl Speed", Float) = 0.55
        _Opacity ("Opacity", Range(0.2, 1.0)) = 0.92
    }

    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "PortalVortexPass"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _CoreColor;
                float4 _SwirlColorA;
                float4 _SwirlColorB;
                float _RimGlow;
                float _SwirlSpeed;
                float _Opacity;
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
                float2 p = IN.uv * 2.0 - 1.0;
                float r = length(p);
                float a = atan2(p.y, p.x);
                float t = _Time.y * _SwirlSpeed;

                float spiral1 = sin(a * 3.0 - r * 7.5 + t * 2.1);
                float spiral2 = sin(a * 5.0 + r * 11.0 - t * 1.4);
                float rings = 0.5 + 0.5 * sin(r * 13.0 - t * 2.6 + spiral1 * 0.7);
                float filaments = saturate((spiral1 * 0.5 + 0.5) * 0.55 + (spiral2 * 0.5 + 0.5) * 0.45);

                // Dark velvety abyssal core with jewel-like luminous edge — never blown-out white
                float coreMask = smoothstep(0.12, 0.88, r);
                float rim = smoothstep(0.60, 0.98, r) * (1.0 - smoothstep(0.95, 1.04, r));

                float3 swirlCol = lerp(_SwirlColorA.rgb, _SwirlColorB.rgb, filaments);
                float3 col = lerp(_CoreColor.rgb, swirlCol * (0.45 + rings * 0.45), coreMask * 0.68);
                col += swirlCol * rim * _RimGlow;

                // Soft lancet edge fade so the vortex fits seamlessly inside the obsidian arch
                float edgeAlpha = smoothstep(1.05, 0.86, r) * _Opacity;
                return half4(col, edgeAlpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

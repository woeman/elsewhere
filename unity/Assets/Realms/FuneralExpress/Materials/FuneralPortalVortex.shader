Shader "Elsewhere/FuneralExpress/PortalVortex"
{
    Properties
    {
        [HDR] _CoreColor ("Core Color", Color) = (0.03, 0.02, 0.06, 1)
        [HDR] _SwirlColorA ("Swirl Primary", Color) = (0.28, 0.82, 0.72, 1)
        [HDR] _SwirlColorB ("Swirl Secondary", Color) = (0.55, 0.25, 0.88, 1)
        [HDR] _RimColor ("Rim Glow", Color) = (0.88, 0.16, 0.38, 1)
        _SwirlSpeed ("Swirl Speed", Float) = 1.25
    }

    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _SwirlColorA;
                half4 _SwirlColorB;
                half4 _RimColor;
                float _SwirlSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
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
                float2 p = (IN.uv - 0.5) * 2.0;
                float r = length(p);
                float ang = atan2(p.y, p.x);
                float t = _Time.y * _SwirlSpeed;

                // Deep mysterious cosmic-gothic swirling filaments without blowing out to white
                float spiral1 = sin(ang * 5.0 + r * 9.5 - t * 2.1) * 0.5 + 0.5;
                float spiral2 = cos(ang * 3.0 - r * 7.2 + t * 1.5) * 0.5 + 0.5;
                float filaments = pow(spiral1 * 0.6 + spiral2 * 0.4, 2.4);

                float edgeGlow = exp(-abs(r - 0.84) * 14.0);
                float mask = 1.0 - smoothstep(0.84, 0.99, r);
                float pulse = 0.88 + 0.12 * sin(t * 2.0 - r * 4.0);

                half3 swirlCol = lerp(_SwirlColorA.rgb, _SwirlColorB.rgb, (half)spiral2);
                half3 col = lerp(_CoreColor.rgb, swirlCol * 0.95h, (half)(filaments * (0.35 + r * 0.65)));
                col += _RimColor.rgb * (half)(edgeGlow * 1.15 * pulse);

                half alpha = (half)(mask * (0.76 + 0.24 * filaments));
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}

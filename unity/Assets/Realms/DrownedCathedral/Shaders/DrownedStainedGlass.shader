Shader "Elsewhere/DrownedCathedral/DrownedStainedGlass"
{
    Properties
    {
        _BaseMap ("Stained Glass Texture", 2D) = "white" {}
        _TintColor ("Jewel Tint", Color) = (1, 0.85, 1, 1)
        _EmissionStrength ("Ultraviolet Glow", Range(0, 6)) = 2.4
        _PulseSpeed ("Resonance Pulse Speed", Range(0, 4)) = 0.85
        _Alpha ("Opacity", Range(0.2, 1.0)) = 0.92
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite On

        Pass
        {
            Name "DrownedStainedGlassPass"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _TintColor;
                float _EmissionStrength;
                float _PulseSpeed;
                float _Alpha;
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
                float fogCoord : TEXCOORD3;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionHCS = TransformWorldToHClip(OUT.posWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogCoord = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                float3 V = normalize(GetWorldSpaceViewDir(IN.posWS));
                float3 N = normalize(IN.normalWS);
                float rim = pow(1.0 - abs(dot(N, V)), 2.2);

                // Dark lead cames stay dark; coloured glass panes pulse softly with cathedral resonance
                float luma = dot(tex.rgb, float3(0.299, 0.587, 0.114));
                float glassMask = smoothstep(0.12, 0.26, luma);
                float pulse = 0.88 + 0.18 * sin(_Time.y * _PulseSpeed + IN.posWS.z * 0.12 + IN.posWS.y * 0.2);

                float3 col = tex.rgb * _TintColor.rgb * (0.28 + glassMask * _EmissionStrength * pulse);
                col += _TintColor.rgb * rim * glassMask * 0.65;
                col = MixFog(col, IN.fogCoord);
                return half4(col, lerp(0.98, _Alpha, glassMask));
            }
            ENDHLSL
        }
    }
}

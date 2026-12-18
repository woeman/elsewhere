Shader "Elsewhere/FuneralExpress/VolumetricMist"
{
    Properties
    {
        _MistColor ("Mist Color", Color) = (0.32, 0.44, 0.48, 1)
        _AccentColor ("Spectral Tint", Color) = (0.36, 0.85, 0.75, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.28
        _ScrollSpeed ("Scroll Speed", Float) = 1.6
    }

    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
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
                half4 _MistColor;
                half4 _AccentColor;
                half _Opacity;
                float _ScrollSpeed;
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
                float fogFactor : TEXCOORD1;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x),
                            lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), f.x), f.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;
                float t = _Time.y * _ScrollSpeed;

                // Soft radial oval mask so fog ribbons never show polygon edges
                float2 centered = (uv - 0.5) * 2.0;
                float edgeFade = saturate(1.0 - dot(centered, centered));
                edgeFade = edgeFade * edgeFade;

                float n1 = Noise2D(uv * float2(3.5, 2.2) + float2(t * 0.42, t * 0.08));
                float n2 = Noise2D(uv * float2(7.0, 4.4) + float2(t * 0.78, -t * 0.11));
                float wisp = smoothstep(0.24, 0.82, n1 * 0.65 + n2 * 0.35);

                half3 col = lerp(_MistColor.rgb, _AccentColor.rgb, (half)(n2 * 0.32));
                col = MixFog(col, IN.fogFactor);
                half alpha = (half)(edgeFade * wisp) * _Opacity;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}

Shader "Elsewhere/DrownedCathedral/DrownedSky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.04, 0.02, 0.11, 1)
        _MidColor ("Mid Nebula Color", Color) = (0.16, 0.07, 0.30, 1)
        _HorizonColor ("Horizon Violet Glow", Color) = (0.38, 0.16, 0.52, 1)
        _NadirColor ("Abyss Nadir Color", Color) = (0.02, 0.03, 0.08, 1)
        _AuroraViolet ("Aurora Violet", Color) = (0.64, 0.28, 0.96, 1)
        _AuroraTeal ("Aurora Biolume Teal", Color) = (0.16, 0.72, 0.78, 1)
        _MoonDir ("Moon Direction", Vector) = (0.28, 0.56, 0.78, 0)
        _MoonColor ("Moon Halo Color", Color) = (0.86, 0.68, 1.0, 1)
        _StarIntensity ("Star Intensity", Range(0, 2)) = 1.1
        _AuroraIntensity ("Aurora Intensity", Range(0, 2)) = 0.65
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "DrownedSkyPass"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ZenithColor;
                float4 _MidColor;
                float4 _HorizonColor;
                float4 _NadirColor;
                float4 _AuroraViolet;
                float4 _AuroraTeal;
                float4 _MoonDir;
                float4 _MoonColor;
                float _StarIntensity;
                float _AuroraIntensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 dirWS : TEXCOORD0;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    v += a * Noise2D(p);
                    p = p * 2.03 + float2(13.7, 7.1);
                    a *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirWS = normalize(IN.positionOS.xyz);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 d = normalize(IN.dirWS);
                float h = d.y;

                // Smooth vertical twilight gradient
                float3 sky = lerp(_NadirColor.rgb, _HorizonColor.rgb, smoothstep(-0.25, 0.02, h));
                sky = lerp(sky, _MidColor.rgb, smoothstep(0.0, 0.34, h));
                sky = lerp(sky, _ZenithColor.rgb, smoothstep(0.28, 0.88, h));

                // Psychedelic violet-teal nebula ribbons drifting overhead
                float2 domeUV = d.xz / (abs(h) + 0.35);
                float t = _Time.y * 0.035;
                float n1 = Fbm(domeUV * 1.4 + float2(t, -t * 0.7));
                float n2 = Fbm(domeUV * 2.6 - float2(t * 0.8, t * 0.4) + n1 * 1.1);
                float ribbon = smoothstep(0.42, 0.86, n2) * smoothstep(-0.05, 0.35, h);
                float3 auroraCol = lerp(_AuroraViolet.rgb, _AuroraTeal.rgb, smoothstep(0.35, 0.72, n1));
                sky += auroraCol * ribbon * _AuroraIntensity * 0.55;

                // Ultraviolet cathedral moon and soft stained halo
                float3 moonDir = normalize(_MoonDir.xyz);
                float md = saturate(dot(d, moonDir));
                float moonDisc = smoothstep(0.9965, 0.9985, md);
                float moonHalo = pow(md, 14.0) * 0.55 + pow(md, 90.0) * 0.85;
                sky += _MoonColor.rgb * (moonHalo * 0.65 + moonDisc * 1.4);

                // Subtle submerged starlight motes
                float2 starGrid = floor(domeUV * 48.0);
                float starRand = Hash21(starGrid);
                float2 starLocal = frac(domeUV * 48.0) - 0.5;
                float starDist = length(starLocal);
                float twinkle = 0.65 + 0.35 * sin(_Time.y * (2.0 + starRand * 4.0) + starRand * 40.0);
                float star = step(0.968, starRand) * smoothstep(0.18, 0.02, starDist) * smoothstep(0.08, 0.45, h);
                sky += lerp(float3(0.82, 0.76, 1.0), float3(0.55, 0.96, 0.95), frac(starRand * 19.3)) * star * twinkle * _StarIntensity;

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}

Shader "Custom/Garden/Sky"
{
    Properties
    {
        _TopColor ("Zenith Color", Color) = (0.055, 0.067, 0.149, 1)
        _MidColor ("Mid Twilight Color", Color) = (0.169, 0.114, 0.247, 1)
        _HorizonColor ("Horizon Mist Color", Color) = (0.208, 0.302, 0.306, 1)
        _GroundColor ("Nadir Color", Color) = (0.065, 0.058, 0.105, 1)
        _AuroraColorA ("Aurora Magenta-Plum", Color) = (0.28, 0.09, 0.24, 1)
        _AuroraColorB ("Aurora Verdigris-Teal", Color) = (0.07, 0.26, 0.28, 1)
        _SunColor ("Raking Moon-Amber Glow", Color) = (0.96, 0.71, 0.47, 1)
        _SunDir ("Sun Direction", Vector) = (-0.56, 0.26, 0.79, 0)
        _AuroraStrength ("Aurora Strength", Range(0, 1.5)) = 0.65
        _StarIntensity ("Star Intensity", Range(0, 1.5)) = 0.55
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "GardenSkyPass"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _MidColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                half4 _AuroraColorA;
                half4 _AuroraColorB;
                half4 _SunColor;
                float4 _SunDir;
                half _AuroraStrength;
                half _StarIntensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDir    : TEXCOORD0;
            };

            float hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.viewDir = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.viewDir);
                float h = dir.y;
                float t = _Time.y;

                // Smooth twilight gradient matching v5 mood reference
                half3 col = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(-0.02, 0.26, h));
                col = lerp(col, _TopColor.rgb, smoothstep(0.20, 0.80, h));
                col = lerp(_GroundColor.rgb, col, smoothstep(-0.18, 0.02, h));

                // Painterly Gothic Art Nouveau twilight aurora & soft cloud veils
                float cloud = sin(dir.x * 4.8 + t * 0.04) * cos(dir.z * 3.9 - t * 0.03) * 0.5 + 0.5;
                float wave1 = sin(dir.x * 3.2 - dir.z * 2.4 + sin(dir.z * 2.0 + t * 0.06) * 0.8 + t * 0.05);
                float wave2 = cos(dir.x * 2.1 + dir.z * 3.5 - t * 0.04);
                float ribbonA = pow(saturate(wave1), 3.0) * smoothstep(0.03, 0.40, h) * (1.0 - smoothstep(0.54, 0.90, h));
                float ribbonB = pow(saturate(wave2), 3.5) * smoothstep(0.01, 0.28, h) * (1.0 - smoothstep(0.42, 0.78, h));

                col *= (0.92 + 0.16 * cloud);
                col += _AuroraColorA.rgb * (ribbonA * _AuroraStrength);
                col += _AuroraColorB.rgb * ((ribbonB * 0.65 + (1.0 - cloud) * smoothstep(0.32, 0.0, h) * 0.35) * _AuroraStrength);

                // Low raking warm amber twilight disc & atmospheric haze
                float3 sunDir = normalize(_SunDir.xyz);
                float sd = saturate(dot(dir, sunDir));
                col += _SunColor.rgb * pow(sd, 9.0) * 0.26;
                col += _SunColor.rgb * pow(sd, 85.0) * 0.42;

                // Smooth pinpoint stars high in the zenith mist
                if (h > 0.14 && _StarIntensity > 0.001)
                {
                    float3 starCell = floor(dir * 190.0);
                    float rnd = hash31(starCell);
                    if (rnd > 0.992)
                    {
                        float3 cellCenter = normalize(starCell + 0.5);
                        float d = length(dir - cellCenter) * 190.0;
                        float glow = smoothstep(0.45, 0.05, d);
                        float twinkle = 0.65 + 0.35 * sin(t * (1.4 + rnd * 3.0) + rnd * 60.0);
                        half3 starTint = lerp(half3(0.75, 0.90, 0.98), half3(1.0, 0.88, 0.72), frac(rnd * 31.7));
                        col += starTint * (glow * twinkle * smoothstep(0.14, 0.48, h) * _StarIntensity);
                    }
                }

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

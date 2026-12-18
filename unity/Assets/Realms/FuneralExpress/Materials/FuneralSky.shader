Shader "Elsewhere/FuneralExpress/Sky"
{
    Properties
    {
        _SkyTop ("Sky Zenith", Color) = (0.04, 0.06, 0.10, 1)
        _SkyMid ("Sky Mid", Color) = (0.11, 0.17, 0.23, 1)
        _SkyHorizon ("Sky Horizon", Color) = (0.21, 0.30, 0.34, 1)
        _AuroraA ("Aurora Teal", Color) = (0.22, 0.72, 0.64, 1)
        _AuroraB ("Aurora Violet", Color) = (0.48, 0.28, 0.76, 1)
        _MoonColor ("Moon Color", Color) = (0.90, 0.87, 0.80, 1)
        _MoonDir ("Moon Direction", Vector) = (-0.28, 0.24, 0.93, 0)
        _AuroraIntensity ("Aurora Intensity", Range(0, 2)) = 0.55
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _SkyTop;
                half4 _SkyMid;
                half4 _SkyHorizon;
                half4 _AuroraA;
                half4 _AuroraB;
                half4 _MoonColor;
                float4 _MoonDir;
                half _AuroraIntensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirWS = IN.positionOS.xyz;
                return OUT;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float2 Hash22(float2 p)
            {
                float n = Hash21(p);
                return float2(n, Hash21(p + n * 19.37 + 7.13));
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += a * Noise2D(p);
                    p = p * 2.03 + float2(13.7, -9.2);
                    a *= 0.5;
                }
                return v;
            }

            // Smooth circular pinpoint stars (zero square pixels!)
            float SmoothStars(float2 uv, float scale, float t)
            {
                float2 gv = uv * scale;
                float2 id = floor(gv);
                float2 f = frac(gv) - 0.5;
                float2 rnd = Hash22(id);
                float2 offset = (rnd - 0.5) * 0.62;
                float d = length(f - offset);
                float exists = step(0.92, rnd.x);
                float twinkle = 0.55 + 0.45 * sin(t * (1.8 + rnd.y * 2.5) + rnd.x * 62.83);
                float star = exp(-d * d * 420.0) * exists * twinkle;
                return star;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 d = normalize(IN.dirWS);
                float t = _Time.y;
                float h = saturate(d.y * 0.5 + 0.5);

                half3 col = lerp(_SkyTop.rgb * 0.65h, _SkyHorizon.rgb, smoothstep(0.30, 0.52, h));
                col = lerp(col, _SkyMid.rgb, smoothstep(0.50, 0.74, h));
                col = lerp(col, _SkyTop.rgb, smoothstep(0.70, 0.98, h));

                if (d.y > -0.06)
                {
                    float2 skyUV = d.xz / max(0.18, d.y + 0.22);

                    // Luminous moonlit storm clouds drifting swiftly overhead
                    float c1 = Fbm(skyUV * 1.1 + float2(t * 0.010, -t * 0.036));
                    float c2 = Fbm(skyUV * 2.2 - float2(t * 0.014, t * 0.048));
                    float cloudMask = smoothstep(0.34, 0.82, c1 * 0.65 + c2 * 0.35) * smoothstep(-0.02, 0.26, d.y);
                    col = lerp(col, _SkyHorizon.rgb * 1.38h, (half)(cloudMask * 0.54));

                    // Soft gossamer psychedelic aurora veils (painterly & subtle)
                    float2 aUV = float2(atan2(d.x, d.z) * 1.4, d.y * 2.8);
                    float nA = Fbm(aUV * 1.4 + float2(0.0, t * 0.05));
                    float veil1 = smoothstep(0.35, 0.85, sin(aUV.x * 2.0 + nA * 3.8 + t * 0.18) * 0.5 + 0.5)
                                * smoothstep(0.42, 0.82, Fbm(aUV * 2.1 - float2(t * 0.04, 0.0)));
                    float veil2 = smoothstep(0.38, 0.86, cos(aUV.x * 1.5 - nA * 3.2 - t * 0.14) * 0.5 + 0.5)
                                * smoothstep(0.45, 0.85, Fbm(aUV * 1.8 + float2(t * 0.03, 2.0)));
                    float aurBand = smoothstep(0.08, 0.32, d.y) * (1.0 - smoothstep(0.56, 0.88, d.y));
                    half3 aurCol = _AuroraA.rgb * (half)veil1 + _AuroraB.rgb * (half)veil2;
                    col += aurCol * (half)(aurBand * 0.48) * _AuroraIntensity;

                    // Crisp smooth pinpoint stars above the cloud veil
                    float2 sphereUV = float2(atan2(d.x, d.z) * 0.6366, asin(clamp(d.y, -1.0, 1.0)));
                    float stars = SmoothStars(sphereUV, 26.0, t) + SmoothStars(sphereUV + 11.7, 44.0, t * 1.2) * 0.6;
                    col += half3(0.86, 0.90, 0.96) * (half)(stars * smoothstep(0.14, 0.55, d.y) * (1.0 - cloudMask * 0.85));
                }

                // Refined veiled eclipse moon with delicate slender corona halo
                float3 mDir = normalize(_MoonDir.xyz);
                float mDot = dot(d, mDir);
                float moonDisc = smoothstep(0.9980, 0.9988, mDot);
                float eclipseCore = smoothstep(0.9985, 0.9992, dot(d, normalize(mDir + float3(0.0045, 0.0035, 0.0))));
                float moonCorona = pow(saturate(mDot), 120.0) * 0.52 + pow(saturate(mDot), 22.0) * 0.14;
                float delicateRing = exp(-abs(mDot - 0.9935) * 420.0) * 0.18;

                col += _MoonColor.rgb * (half)(moonCorona + delicateRing)
                     + (_AuroraA.rgb * 0.3h + _AuroraB.rgb * 0.3h) * (half)delicateRing;
                col = lerp(col, _MoonColor.rgb * 1.35h, (half)(moonDisc * (1.0 - eclipseCore * 0.86)));

                // Smooth horizon haze blend matching scene fog
                half horizonBlend = (half)smoothstep(0.16, -0.05, d.y);
                col = lerp(col, _SkyHorizon.rgb * 0.68h, horizonBlend);

                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}

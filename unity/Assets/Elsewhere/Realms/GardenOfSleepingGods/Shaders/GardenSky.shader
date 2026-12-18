Shader "Elsewhere/GardenOfSleepingGods/GardenSky"
{
    Properties
    {
        _SkyZenith ("Zenith Color", Color) = (0.06, 0.07, 0.16, 1)
        _SkyMid ("Mid Sky Color", Color) = (0.19, 0.13, 0.28, 1)
        _SkyHorizon ("Horizon Color", Color) = (0.42, 0.24, 0.30, 1)
        _SkyNadir ("Nadir Color", Color) = (0.04, 0.05, 0.08, 1)
        _SkyAuroraA ("Aurora Veil A", Color) = (0.28, 0.56, 0.54, 1)
        _SkyAuroraB ("Aurora Veil B", Color) = (0.62, 0.26, 0.54, 1)
        _SunColor ("Dusk Sun Glow", Color) = (0.98, 0.62, 0.38, 1)
        _MoonColor ("Crescent Moon Color", Color) = (0.88, 0.90, 0.98, 1)
        _SunDir ("Sun Direction", Vector) = (-0.82, 0.18, 0.54, 0)
        _MoonDir ("Moon Direction", Vector) = (0.34, 0.62, 0.71, 0)
        _SkyPhase ("Sky Turning Phase", Float) = 0.0
        _StarIntensity ("Star Intensity", Range(0, 2)) = 0.85
        _AuroraIntensity ("Aurora Intensity", Range(0, 1.5)) = 0.42
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "GardenSkyPass"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _SkyZenith;
                float4 _SkyMid;
                float4 _SkyHorizon;
                float4 _SkyNadir;
                float4 _SkyAuroraA;
                float4 _SkyAuroraB;
                float4 _SunColor;
                float4 _MoonColor;
                float4 _SunDir;
                float4 _MoonDir;
                float _SkyPhase;
                float _StarIntensity;
                float _AuroraIntensity;
            CBUFFER_END

            // Global live overrides pushed by GardenRealmController (0 in Edit Mode -> uses material defaults)
            float _GardenSkyLive;
            float _GardenSkyPhase;
            float4 _GardenSkyZenith;
            float4 _GardenSkyMid;
            float4 _GardenSkyHorizon;
            float4 _GardenSkyAuroraA;
            float4 _GardenSkyAuroraB;
            float4 _GardenSkySunColor;
            float4 _GardenSkySunDir;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 dirWS : TEXCOORD0;
            };

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float3 Hash33(float3 p)
            {
                p = float3(
                    dot(p, float3(127.1, 311.7, 74.7)),
                    dot(p, float3(269.5, 183.3, 246.1)),
                    dot(p, float3(113.5, 271.9, 124.6))
                );
                return frac(sin(p) * 43758.5453123);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash31(float3(i, 0.0));
                float b = Hash31(float3(i + float2(1.0, 0.0), 0.0));
                float c = Hash31(float3(i + float2(0.0, 1.0), 0.0));
                float d = Hash31(float3(i + float2(1.0, 1.0), 0.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Fbm2(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                float2x2 rot = float2x2(0.8, 0.6, -0.6, 0.8);
                for (int i = 0; i < 4; i++)
                {
                    v += amp * Noise2D(p);
                    p = mul(rot, p) * 2.03 + float2(1.7, 9.2);
                    amp *= 0.5;
                }
                return v;
            }

            // Smooth radial Gaussian pinpoint stars — never square grid blocks
            float SmoothStars(float3 dir, float density, float timeVal)
            {
                float3 p = dir * density;
                float3 cell = floor(p);
                float3 f = frac(p);
                float best = 0.0;

                [unroll]
                for (int z = -1; z <= 1; z++)
                {
                    [unroll]
                    for (int y = -1; y <= 1; y++)
                    {
                        [unroll]
                        for (int x = -1; x <= 1; x++)
                        {
                            float3 offset = float3(x, y, z);
                            float3 c = cell + offset;
                            float3 rnd = Hash33(c);
                            if (rnd.x > 0.86)
                            {
                                float3 starPos = offset + 0.18 + rnd * 0.64;
                                float3 diff = f - starPos;
                                float distSq = dot(diff, diff);
                                float size = lerp(0.0022, 0.0068, rnd.y);
                                float core = exp(-distSq / size);
                                float twinkle = 0.72 + 0.28 * sin(timeVal * (1.2 + rnd.z * 2.4) + rnd.y * 25.0);
                                best = max(best, core * twinkle * saturate((rnd.x - 0.86) * 7.5));
                            }
                        }
                    }
                }
                return best;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirWS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 d = normalize(IN.dirWS);
                float live = saturate(_GardenSkyLive);

                float3 zenith = lerp(_SkyZenith.rgb, _GardenSkyZenith.rgb, live);
                float3 midSky = lerp(_SkyMid.rgb, _GardenSkyMid.rgb, live);
                float3 horizon = lerp(_SkyHorizon.rgb, _GardenSkyHorizon.rgb, live);
                float3 auroraA = lerp(_SkyAuroraA.rgb, _GardenSkyAuroraA.rgb, live);
                float3 auroraB = lerp(_SkyAuroraB.rgb, _GardenSkyAuroraB.rgb, live);
                float3 sunCol = lerp(_SunColor.rgb, _GardenSkySunColor.rgb, live);
                float3 sunDir = normalize(lerp(_SunDir.xyz, _GardenSkySunDir.xyz, live));
                float phase = lerp(_SkyPhase, _GardenSkyPhase, live);

                // Vertical dusk gradient with soft horizon bloom
                float up = saturate(d.y);
                float lowBand = smoothstep(0.0, 0.28, up);
                float highBand = smoothstep(0.18, 0.85, up);
                float3 col = lerp(horizon, midSky, lowBand);
                col = lerp(col, zenith, highBand);

                // Azimuthal slow-turning chromatic drift around the twilight dome
                float az = atan2(d.z, d.x);
                float swirl = 0.5 + 0.5 * sin(az * 2.0 + phase * 1.0 + d.y * 2.8);
                float3 turnTint = lerp(auroraA, auroraB, swirl);
                float bandMask = smoothstep(-0.02, 0.14, d.y) * smoothstep(0.92, 0.20, d.y);
                col = lerp(col, col + turnTint * 0.36, bandMask * 0.72);

                // Painterly drifting dusk cloud-veils & psychedelic silk ribbons
                if (d.y > -0.05)
                {
                    float2 skyUV = d.xz / (max(d.y, 0.04) + 0.24);
                    float ca = cos(phase * 0.22);
                    float sa = sin(phase * 0.22);
                    float2 rotUV = float2(skyUV.x * ca - skyUV.y * sa, skyUV.x * sa + skyUV.y * ca);

                    float veil1 = Fbm2(rotUV * 1.15 + float2(phase * 0.16, -phase * 0.10));
                    float veil2 = Fbm2(rotUV * 2.10 + float2(veil1 * 1.5 - phase * 0.12, phase * 0.18));
                    float ribbon = smoothstep(0.32, 0.74, veil2) * smoothstep(0.02, 0.20, d.y) * smoothstep(0.95, 0.30, d.y);

                    float3 auroraCol = lerp(auroraA, auroraB, saturate(veil1 * 1.35));
                    col += auroraCol * ribbon * (_AuroraIntensity * 1.35);

                    // Soft dark twilight cloud strata catching horizon glow
                    float cloudDensity = smoothstep(0.48, 0.84, veil1) * smoothstep(0.0, 0.18, d.y) * smoothstep(0.75, 0.15, d.y);
                    float3 cloudLit = lerp(zenith * 0.45, horizon * 0.95, saturate(dot(d, sunDir) * 0.5 + 0.5));
                    col = lerp(col, cloudLit, cloudDensity * 0.46);
                }

                // Low raking dusk sun atmospheric glow (soft, hazy, never harsh)
                float sunDot = saturate(dot(d, sunDir));
                float sunHalo = pow(sunDot, 5.0) * 0.42 + pow(sunDot, 28.0) * 0.55;
                float sunDisc = smoothstep(0.9985, 0.9996, sunDot) * 1.1;
                col += sunCol * (sunHalo + sunDisc) * smoothstep(-0.08, 0.08, d.y);

                // Pale eerie crescent moon in upper dusk sky
                float3 moonDir = normalize(_MoonDir.xyz);
                float moonDot = dot(d, moonDir);
                float moonOuter = smoothstep(0.9982, 0.9989, moonDot);
                float3 moonCutDir = normalize(moonDir + float3(0.022, 0.014, -0.012));
                float moonCut = smoothstep(0.9983, 0.9990, dot(d, moonCutDir));
                float crescent = saturate(moonOuter - moonCut * 0.96);
                float moonHalo = pow(saturate(moonDot), 36.0) * 0.22;
                col += _MoonColor.rgb * (crescent * 1.45 + moonHalo);

                // Smooth pinpoint dusk stars above the mist belt
                float starFade = smoothstep(0.10, 0.46, d.y) * (1.0 - saturate(sunHalo * 1.5));
                if (starFade > 0.001)
                {
                    float s1 = SmoothStars(d, 22.0, _Time.y);
                    float s2 = SmoothStars(d + float3(0.37, 0.19, 0.53), 38.0, _Time.y * 0.8);
                    float3 starTint = lerp(float3(0.86, 0.90, 1.0), float3(1.0, 0.88, 0.74), s2);
                    col += starTint * (s1 * 1.1 + s2 * 0.65) * starFade * _StarIntensity;
                }

                // Below horizon blends smoothly into dark mossy dusk nadir
                float below = smoothstep(0.02, -0.18, d.y);
                col = lerp(col, _SkyNadir.rgb, below);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

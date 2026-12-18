Shader "Elsewhere/GardenOfSleepingGods/GardenBlackLake"
{
    Properties
    {
        _ObsidianDeep ("Obsidian Deep Tint", Color) = (0.012, 0.016, 0.024, 1)
        _ObsidianEdge ("Shoreline Obsidian Tint", Color) = (0.045, 0.062, 0.066, 1)
        _ReflectionStrength ("Mirror Reflection Strength", Range(0, 1.5)) = 1.05
        _RippleScale ("Ripple Scale", Float) = 0.22
        _RippleStrength ("Ripple Normal Strength", Range(0, 0.15)) = 0.024
        _RippleSpeed ("Ripple Speed", Float) = 0.22
        _MoonColor ("Moon Specular Color", Color) = (0.88, 0.92, 1.0, 1)
        _MoonDir ("Moon Direction", Vector) = (0.34, 0.62, 0.71, 0)
        _RippleCenterA ("Concentric Ripple A (xz, radius, weight)", Vector) = (-16.0, 12.0, 1.0, 0.5)
        _RippleCenterB ("Concentric Ripple B (xz, radius, weight)", Vector) = (14.0, -8.0, 1.0, 0.35)
        // Fallback sky palette for Edit Mode before GardenRealmController runs
        _SkyZenith ("Fallback Zenith", Color) = (0.06, 0.07, 0.16, 1)
        _SkyMid ("Fallback Mid Sky", Color) = (0.19, 0.13, 0.28, 1)
        _SkyHorizon ("Fallback Horizon", Color) = (0.42, 0.24, 0.30, 1)
        _SkyAuroraA ("Fallback Aurora A", Color) = (0.28, 0.56, 0.54, 1)
        _SkyAuroraB ("Fallback Aurora B", Color) = (0.62, 0.26, 0.54, 1)
        _SunColor ("Fallback Sun Color", Color) = (0.98, 0.62, 0.38, 1)
        _SunDir ("Fallback Sun Dir", Vector) = (-0.82, 0.18, 0.54, 0)
    }

    SubShader
    {
        Tags { "Queue"="Geometry+10" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Back
        ZWrite On

        Pass
        {
            Name "BlackLakeMirror"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ObsidianDeep;
                float4 _ObsidianEdge;
                float _ReflectionStrength;
                float _RippleScale;
                float _RippleStrength;
                float _RippleSpeed;
                float4 _MoonColor;
                float4 _MoonDir;
                float4 _RippleCenterA;
                float4 _RippleCenterB;
                float4 _SkyZenith;
                float4 _SkyMid;
                float4 _SkyHorizon;
                float4 _SkyAuroraA;
                float4 _SkyAuroraB;
                float4 _SunColor;
                float4 _SunDir;
            CBUFFER_END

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
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float shoreMask : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise2(float2 p)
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

            float FbmWater(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                float2x2 rot = float2x2(0.8, 0.6, -0.6, 0.8);
                for (int i = 0; i < 3; i++)
                {
                    v += amp * Noise2(p);
                    p = mul(rot, p) * 2.05 + float2(3.1, 7.4);
                    amp *= 0.5;
                }
                return v;
            }

            float3 SampleTurningSky(float3 d, float live, float phase, float3 zenith, float3 midSky, float3 horizon, float3 auroraA, float3 auroraB, float3 sunCol, float3 sunDir)
            {
                float up = saturate(d.y);
                float lowBand = smoothstep(0.0, 0.28, up);
                float highBand = smoothstep(0.18, 0.85, up);
                float3 col = lerp(horizon, midSky, lowBand);
                col = lerp(col, zenith, highBand);

                float az = atan2(d.z, d.x);
                float swirl = 0.5 + 0.5 * sin(az * 2.0 + phase + d.y * 2.4);
                float3 turnTint = lerp(auroraA, auroraB, swirl);
                float bandMask = smoothstep(-0.02, 0.16, d.y) * smoothstep(0.92, 0.24, d.y);
                col = lerp(col, col + turnTint * 0.34, bandMask * 0.72);

                float2 skyUV = d.xz / (max(d.y, 0.05) + 0.26);
                float ca = cos(phase * 0.18);
                float sa = sin(phase * 0.18);
                float2 rotUV = float2(skyUV.x * ca - skyUV.y * sa, skyUV.x * sa + skyUV.y * ca);
                float veil1 = FbmWater(rotUV * 1.15 + float2(phase * 0.14, -phase * 0.09));
                float veil2 = FbmWater(rotUV * 2.05 + float2(veil1 * 1.3 - phase * 0.11, phase * 0.16));
                float ribbon = smoothstep(0.34, 0.76, veil2) * smoothstep(0.02, 0.22, d.y) * smoothstep(0.95, 0.30, d.y);
                col += lerp(auroraA, auroraB, saturate(veil1 * 1.35)) * ribbon * 0.55;

                // Reflected dusk sun & pale crescent moon glow
                float sunDot = saturate(dot(d, sunDir));
                col += sunCol * (pow(sunDot, 6.0) * 0.45 + pow(sunDot, 36.0) * 0.85);

                float3 moonDir = normalize(_MoonDir.xyz);
                float moonDot = saturate(dot(d, moonDir));
                col += _MoonColor.rgb * (pow(moonDot, 42.0) * 0.32 + smoothstep(0.9975, 0.9992, moonDot) * 1.35);

                return col;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = posInputs.positionCS;
                OUT.posWS = posInputs.positionWS;
                OUT.uv = IN.uv;
                OUT.shoreMask = IN.color.r;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _RippleSpeed;
                float2 xz = IN.posWS.xz;

                // Very still, glassy obsidian mirror surface with delicate long-wave ripples
                float2 p1 = xz * _RippleScale + float2(t * 0.65, -t * 0.42);
                float2 p2 = xz * (_RippleScale * 1.75) + float2(-t * 0.48, t * 0.72);
                float eps = 0.14;
                float h0 = FbmWater(p1) * 0.65 + FbmWater(p2) * 0.35;
                float hx = FbmWater(p1 + float2(eps, 0.0)) * 0.65 + FbmWater(p2 + float2(eps, 0.0)) * 0.35;
                float hz = FbmWater(p1 + float2(0.0, eps)) * 0.65 + FbmWater(p2 + float2(0.0, eps)) * 0.35;
                float2 grad = float2(hx - h0, hz - h0) / eps;

                // Gentle concentric ripples around submerged sleeping god hand & lake stones
                float2 dA = xz - _RippleCenterA.xy;
                float rA = length(dA) + 0.001;
                float waveA = cos(rA * 1.4 - _Time.y * 0.75) * exp(-rA * 0.085) * _RippleCenterA.w;
                grad += (dA / rA) * waveA * 0.55;

                float2 dB = xz - _RippleCenterB.xy;
                float rB = length(dB) + 0.001;
                float waveB = cos(rB * 1.7 - _Time.y * 0.65 + 1.4) * exp(-rB * 0.10) * _RippleCenterB.w;
                grad += (dB / rB) * waveB * 0.55;

                float3 N = normalize(float3(-grad.x * _RippleStrength, 1.0, -grad.y * _RippleStrength));
                float3 V = normalize(GetWorldSpaceViewDir(IN.posWS));
                float NdotV = saturate(dot(N, V));

                // Mirror reflection into the EXACT same slowly-turning psychedelic dusk sky
                float3 R = reflect(-V, N);
                R.y = max(R.y, 0.02);

                float live = saturate(_GardenSkyLive);
                float3 zenith = lerp(_SkyZenith.rgb, _GardenSkyZenith.rgb, live);
                float3 midSky = lerp(_SkyMid.rgb, _GardenSkyMid.rgb, live);
                float3 horizon = lerp(_SkyHorizon.rgb, _GardenSkyHorizon.rgb, live);
                float3 auroraA = lerp(_SkyAuroraA.rgb, _GardenSkyAuroraA.rgb, live);
                float3 auroraB = lerp(_SkyAuroraB.rgb, _GardenSkyAuroraB.rgb, live);
                float3 sunCol = lerp(_SunColor.rgb, _GardenSkySunColor.rgb, live);
                float3 sunDir = normalize(lerp(_SunDir.xyz, _GardenSkySunDir.xyz, live));
                float phase = lerp(_Time.y * 0.07, _GardenSkyPhase, live);

                float3 skyRefl = SampleTurningSky(R, live, phase, zenith, midSky, horizon, auroraA, auroraB, sunCol, sunDir);
                // Deep obsidian mirror contrast: velvety black water surface with vivid dark-jewel turning sky reflections
                skyRefl = pow(max(skyRefl, 0.0001), 1.55) * 1.32;

                // Still obsidian-black mirror Fresnel: deep black glass near you, shimmering turning-sky mirror toward horizon
                float fresnel = lerp(0.03, 0.58, pow(1.0 - NdotV, 3.6));
                float3 baseObsidian = lerp(_ObsidianDeep.rgb, _ObsidianEdge.rgb, saturate(IN.shoreMask * 0.55));

                // Crisp dusk specular glint on gentle micro-ripples
                float3 Hsun = normalize(sunDir + V);
                float sunSpec = pow(saturate(dot(N, Hsun)), 220.0) * 0.82;
                float3 Hmoon = normalize(normalize(_MoonDir.xyz) + V);
                float moonSpec = pow(saturate(dot(N, Hmoon)), 280.0) * 0.90;

                float3 col = lerp(baseObsidian, skyRefl * _ReflectionStrength, fresnel);
                col += sunCol * sunSpec + _MoonColor.rgb * moonSpec;

                // Subtle ghostly turquoise/amethyst shore meniscus shimmer
                float meniscus = smoothstep(0.65, 0.98, IN.shoreMask) * (0.35 + 0.65 * sin(xz.x * 0.9 + xz.y * 0.7 + _Time.y * 0.8));
                col += lerp(auroraA, auroraB, 0.45) * meniscus * 0.07;

                // Light fog blend so the still black mirror stays unmistakably obsidian-dark across the hollow
                float3 fogged = MixFog(col, IN.fogFactor);
                col = lerp(col, fogged, 0.38);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

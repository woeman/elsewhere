Shader "Elsewhere/ClockworkOrchard/ClockworkSky"
{
    Properties
    {
        _ZenithDay ("Zenith Amber-Plum", Color) = (0.14, 0.08, 0.28, 1)
        _ZenithDusk ("Zenith Deep Obsidian", Color) = (0.04, 0.03, 0.11, 1)
        _MidDay ("Mid Rose-Violet", Color) = (0.48, 0.18, 0.42, 1)
        _MidDusk ("Mid Royal Plum", Color) = (0.22, 0.09, 0.34, 1)
        _HorizonDay ("Horizon Molten Tangerine", Color) = (0.98, 0.46, 0.20, 1)
        _HorizonDusk ("Horizon Crimson Rose", Color) = (0.68, 0.16, 0.36, 1)
        _NadirColor ("Nadir Plum Shadow", Color) = (0.06, 0.04, 0.10, 1)
        _SunColor ("Mechanical Sun Glow", Color) = (1.0, 0.78, 0.36, 1)
        _BrassRingColor ("Celestial Astrolabe Gold", Color) = (0.95, 0.72, 0.34, 1)
        _SunDir ("Default Sun Direction", Vector) = (0.18, 0.24, 0.95, 0)
        _SunsetPhase ("Default Sunset Phase", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "ClockworkSkyPass"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ZenithDay;
                float4 _ZenithDusk;
                float4 _MidDay;
                float4 _MidDusk;
                float4 _HorizonDay;
                float4 _HorizonDusk;
                float4 _NadirColor;
                float4 _SunColor;
                float4 _BrassRingColor;
                float4 _SunDir;
                float _SunsetPhase;
            CBUFFER_END

            // Live globals driven by ClockworkMechanicalSunset
            float _ClockworkSunsetLive;
            float _ClockworkSunsetPhase;
            float4 _ClockworkSunDir;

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
                p = frac(p * float2(234.34, 435.345));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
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

                float phase = lerp(_SunsetPhase, _ClockworkSunsetPhase, saturate(_ClockworkSunsetLive));
                float3 sunDir = normalize(lerp(_SunDir.xyz, _ClockworkSunDir.xyz, saturate(_ClockworkSunsetLive)));

                float3 zenithCol  = lerp(_ZenithDay.rgb,  _ZenithDusk.rgb,  phase);
                float3 midCol     = lerp(_MidDay.rgb,     _MidDusk.rgb,     phase);
                float3 horizonCol = lerp(_HorizonDay.rgb, _HorizonDusk.rgb, phase);

                float3 sky = lerp(_NadirColor.rgb, horizonCol, smoothstep(-0.18, 0.04, h));
                sky = lerp(sky, midCol, smoothstep(0.02, 0.36, h));
                sky = lerp(sky, zenithCol, smoothstep(0.30, 0.88, h));

                // Warm mechanical sunset bloom around the descending sun
                float sd = saturate(dot(d, sunDir));
                float halo = pow(sd, 5.0) * 0.62 + pow(sd, 28.0) * 0.95 + pow(sd, 180.0) * 1.4;
                sky += lerp(_SunColor.rgb, _HorizonDusk.rgb, phase * 0.35) * halo;

                // Faint celestial brass astrolabe meridian arcs inscribed across the upper dome
                float az = atan2(d.x, d.z);
                float elev = asin(clamp(d.y, -1.0, 1.0));
                float ringA = smoothstep(0.008, 0.001, abs(sin(elev * 6.0 + phase * 1.4)));
                float ringB = smoothstep(0.007, 0.001, abs(sin(az * 6.0 - _Time.y * 0.04)));
                float ticks = smoothstep(0.92, 0.99, cos(az * 72.0 + _Time.y * 0.25)) * ringA;
                float astroMask = smoothstep(0.08, 0.38, h) * (0.20 + phase * 0.28);
                sky += _BrassRingColor.rgb * (ringA * 0.14 + ringB * 0.10 + ticks * 0.42) * astroMask;

                // Subtle brass-white twilight stars emerging as sunset deepens
                float2 starUV = d.xz / (abs(h) + 0.38);
                float2 cell = floor(starUV * 44.0);
                float rnd = Hash21(cell);
                float dist = length(frac(starUV * 44.0) - 0.5);
                float star = step(0.965, rnd) * smoothstep(0.16, 0.02, dist) * smoothstep(0.14, 0.55, h);
                float twinkle = 0.65 + 0.35 * sin(_Time.y * 3.0 + rnd * 50.0);
                sky += float3(1.0, 0.90, 0.72) * star * twinkle * (0.35 + phase * 0.95);

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}

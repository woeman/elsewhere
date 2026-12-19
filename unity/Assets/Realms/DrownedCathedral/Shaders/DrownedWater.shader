Shader "Elsewhere/DrownedCathedral/DrownedWater"
{
    Properties
    {
        _ShallowColor ("Shallow Violet Tint", Color) = (0.14, 0.10, 0.30, 0.62)
        _DeepColor ("Deep Abyss Indigo", Color) = (0.04, 0.05, 0.14, 0.86)
        _FresnelColor ("Iridescent Fresnel", Color) = (0.68, 0.42, 1.0, 1.0)
        _CausticColor ("Bell Caustic Glow", Color) = (0.36, 0.88, 0.96, 1.0)
        _WaveSpeed ("Wave Speed", Range(0.05, 2.0)) = 0.45
        _WaveScale ("Wave Scale", Range(0.05, 2.0)) = 0.28
        _RippleOrigin ("Active Bell Ripple Origin", Vector) = (0, 0.42, 10, 0)
        _RipplePulse ("Active Bell Ripple Time", Float) = -10.0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "DrownedWaterPass"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _FresnelColor;
                float4 _CausticColor;
                float _WaveSpeed;
                float _WaveScale;
                float4 _RippleOrigin;
                float _RipplePulse;
            CBUFFER_END

            // Global pulse updated by DrownedBell when any underwater bell tolls
            float4 _DrownedBellPulsePos;
            float _DrownedBellPulseTime;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float fogCoord : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                float wave = sin(posWS.x * 0.55 + t * 2.1) * 0.022
                           + cos(posWS.z * 0.48 - t * 1.7) * 0.018
                           + sin((posWS.x + posWS.z) * 0.32 + t * 1.3) * 0.012;
                posWS.y += wave;
                OUT.posWS = posWS;
                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.fogCoord = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 pos = IN.posWS;
                float t = _Time.y * _WaveSpeed;

                // Analytic perturbed smooth water normal
                float2 p = pos.xz * _WaveScale;
                float dx = cos(p.x * 2.3 + t * 2.4) * 0.08 + cos((p.x - p.y) * 3.1 - t * 1.9) * 0.06;
                float dz = -sin(p.y * 2.1 - t * 2.0) * 0.08 + sin((p.x + p.y) * 2.8 + t * 1.6) * 0.06;
                float3 N = normalize(float3(-dx, 1.0, -dz));
                float3 V = normalize(GetWorldSpaceViewDir(pos));

                float fresnel = pow(1.0 - saturate(dot(N, V)), 3.2);

                // Subtle depth cue: deeper near the sunken central bell basin (0, 10)
                float distToBasin = length(pos.xz - float2(0.0, 10.0));
                float depthT = smoothstep(14.0, 2.5, distToBasin);
                float3 baseCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthT);
                float alpha = lerp(_ShallowColor.a, _DeepColor.a, depthT * 0.75);

                // Shimmering violet-cyan caustics
                float c1 = sin(pos.x * 0.72 + t * 1.6) * sin(pos.z * 0.68 - t * 1.3);
                float c2 = cos((pos.x * 0.55 - pos.z * 0.62) + t * 1.1);
                float caustic = pow(saturate(0.5 + 0.5 * (c1 + c2) * 0.65), 4.0);

                // Standing slow ripples around central submerged bells
                float ambientRing = sin(distToBasin * 1.65 - _Time.y * 1.55) * 0.5 + 0.5;
                ambientRing = pow(ambientRing, 5.0) * exp(-distToBasin * 0.085);

                // Expanding bell-toll shock ring driven globally
                float pulseAge = max(0.0, _Time.y - _DrownedBellPulseTime);
                float ringGlow = 0.0;
                if (pulseAge < 6.0 && _DrownedBellPulseTime > 0.01)
                {
                    float dBell = length(pos.xz - _DrownedBellPulsePos.xz);
                    float radius = pulseAge * 7.2;
                    float band = exp(-abs(dBell - radius) * 1.45) * saturate(1.0 - pulseAge / 6.0);
                    ringGlow = band * 1.65;
                }

                // Specular highlight from cathedral violet key light
                float3 L = normalize(float3(0.32, 0.68, 0.66));
                float3 H = normalize(L + V);
                float spec = pow(saturate(dot(N, H)), 64.0) * 0.85;

                // Iridescent stained-glass sheen on grazing angles
                float iridShift = sin(pos.x * 0.25 + pos.z * 0.18 + _Time.y * 0.7) * 0.5 + 0.5;
                float3 iridCol = lerp(_FresnelColor.rgb, _CausticColor.rgb, iridShift * 0.65);

                float3 col = baseCol
                    + iridCol * (fresnel * 0.78 + spec * 0.55)
                    + _CausticColor.rgb * (caustic * 0.18 + ambientRing * 0.28)
                    + lerp(_FresnelColor.rgb, _CausticColor.rgb, 0.5) * ringGlow;

                alpha = saturate(alpha + fresnel * 0.22 + ringGlow * 0.32);
                col = MixFog(col, IN.fogCoord);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}

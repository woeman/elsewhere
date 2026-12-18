Shader "Elsewhere/GardenOfSleepingGods/GardenFoliage"
{
    Properties
    {
        [MainTexture] _BaseMap ("Botanical Alpha Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Foliage Tint", Color) = (0.30, 0.42, 0.34, 1)
        _TipColor ("Tip / Dusk Rim Tint", Color) = (0.48, 0.56, 0.46, 1)
        _TranslucencyColor ("Backlit Subsurface Color", Color) = (0.72, 0.46, 0.52, 1)
        _Cutoff ("Alpha Cutoff", Range(0.05, 0.95)) = 0.42
        _Translucency ("Backlit Translucency", Range(0, 1.5)) = 0.55
        _WindSpeed ("Wind Speed", Float) = 0.85
        _WindStrength ("Wind Sway Strength", Float) = 0.14
        _BreathStrength ("God Breath Sway Multiplier", Float) = 0.0
    }

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _TipColor;
                half4 _TranslucencyColor;
                half _Cutoff;
                half _Translucency;
                float _WindSpeed;
                float _WindStrength;
                float _BreathStrength;
            CBUFFER_END

            // Optional global god-breath pulse (driven by GardenRealmController)
            float _GardenBreathPulse;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 lightmapUV : TEXCOORD1;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 posWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 color : TEXCOORD3;
                float fogFactor : TEXCOORD4;
                DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 5);
            };

            float3 ApplyFoliageSway(float3 posWS, float weight)
            {
                float t = _Time.y * _WindSpeed;
                float phase = dot(posWS.xz, float2(0.31, 0.27)) + posWS.y * 0.22;
                float w1 = sin(t + phase);
                float w2 = cos(t * 1.47 + phase * 1.6);
                float3 sway = float3(w1 * 0.75 + w2 * 0.25, w2 * 0.22, w2 * 0.65 - w1 * 0.25) * (_WindStrength * weight);
                float breathWave = _GardenBreathPulse * _BreathStrength * weight;
                sway.y += breathWave * 0.28;
                sway.xz += normalize(posWS.xz + 0.001) * breathWave * 0.16;
                return posWS + sway;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float weight = saturate(IN.color.r);
                posWS = ApplyFoliageSway(posWS, weight);

                OUT.posWS = posWS;
                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.color = IN.color;
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                OUTPUT_LIGHTMAP_UV(IN.lightmapUV, unity_LightmapST, OUT.lightmapUV);
                OUTPUT_SH(OUT.normalWS, OUT.vertexSH);
                return OUT;
            }

            half4 frag(Varyings IN, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                clip(tex.a - _Cutoff);

                float3 N = normalize(IN.normalWS);
                if (!isFrontFace) N = -N;
                // Soften foliage normals slightly upward for painterly dusk canopy lighting
                N = normalize(lerp(N, float3(0.0, 1.0, 0.0), 0.22));

                float3 V = normalize(GetWorldSpaceViewDir(IN.posWS));
                half3 albedo = tex.rgb * lerp(_BaseColor.rgb, _TipColor.rgb, saturate(IN.color.r * 0.85 + IN.uv.y * 0.25));
                // Subtle AO darkening at inner leaf/branch attachment (vertex color G)
                half ao = lerp(0.58, 1.0, saturate(IN.color.g));
                albedo *= ao;

                float4 shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                Light mainLight = GetMainLight(shadowCoord);

                // Soft wrapped diffuse so botanical silhouettes stay rich & sculpted at dusk
                half NdotL = saturate((dot(N, mainLight.direction) + 0.32) / 1.32);
                half atten = mainLight.distanceAttenuation * lerp(0.42, 1.0, mainLight.shadowAttenuation);
                half3 lit = albedo * mainLight.color * (NdotL * atten);

                // Controlled subtle twilight translucency (never blown-out neon orange)
                half backLight = pow(saturate(dot(V, -mainLight.direction + N * 0.25)), 4.0) * 0.45;
                half3 softKeyCol = min(mainLight.color, half3(1.1, 1.0, 1.0));
                lit += _TranslucencyColor.rgb * softKeyCol * backLight * _Translucency * (0.35 + 0.65 * mainLight.shadowAttenuation);

                // Indirect ambient / lightmap / probes
                half3 bakedGI = SAMPLE_GI(IN.lightmapUV, IN.vertexSH, N);
                lit += albedo * bakedGI;

                // Additional nearby point lights (e.g., glowing blooms / portal glow)
                #ifdef _ADDITIONAL_LIGHTS
                uint count = GetAdditionalLightsCount();
                for (uint i = 0u; i < count; i++)
                {
                    Light addLight = GetAdditionalLight(i, IN.posWS);
                    half addNdotL = saturate((dot(N, addLight.direction) + 0.4) / 1.4);
                    lit += albedo * addLight.color * (addNdotL * addLight.distanceAttenuation * addLight.shadowAttenuation);
                }
                #endif

                lit = MixFog(lit, IN.fogFactor);
                return half4(lit, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _TipColor;
                half4 _TranslucencyColor;
                half _Cutoff;
                half _Translucency;
                float _WindSpeed;
                float _WindStrength;
                float _BreathStrength;
            CBUFFER_END

            float _GardenBreathPulse;
            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float weight = saturate(IN.color.r);
                float t = _Time.y * _WindSpeed;
                float phase = dot(posWS.xz, float2(0.31, 0.27)) + posWS.y * 0.22;
                float w1 = sin(t + phase);
                float w2 = cos(t * 1.47 + phase * 1.6);
                posWS += float3(w1 * 0.75 + w2 * 0.25, w2 * 0.22, w2 * 0.65 - w1 * 0.25) * (_WindStrength * weight);
                posWS.y += _GardenBreathPulse * _BreathStrength * weight * 0.28;

                float3 normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                OUT.positionCS.z = min(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                OUT.positionCS.z = max(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a;
                clip(alpha - _Cutoff);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _TipColor;
                half4 _TranslucencyColor;
                half _Cutoff;
                half _Translucency;
                float _WindSpeed;
                float _WindStrength;
                float _BreathStrength;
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

            Varyings DepthVert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 DepthFrag(Varyings IN) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a;
                clip(alpha - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
    Fallback Off
}

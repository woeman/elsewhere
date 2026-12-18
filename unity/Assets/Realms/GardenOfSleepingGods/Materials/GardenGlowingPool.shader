Shader "Custom/Garden/GlowingPool"
{
    Properties
    {
        _DeepColor ("Deep Mirror Color", Color) = (0.025, 0.055, 0.082, 0.94)
        _ShallowColor ("Shallow Rim Color", Color) = (0.05, 0.19, 0.21, 0.88)
        [HDR] _GlowColor ("Bioluminescent Glow", Color) = (0.18, 1.05, 0.96, 1)
        [HDR] _SecondaryGlow ("Secondary Psychedelic Vein", Color) = (0.56, 0.25, 1.02, 1)
        _SkyReflectColor ("Twilight Sky Reflect", Color) = (0.24, 0.18, 0.36, 1)
        _WaveScale ("Wave Scale", Range(0.05, 2.0)) = 0.22
        _WaveSpeed ("Wave Speed", Range(0.05, 2.0)) = 0.34
        _GlowStrength ("Glow Strength", Range(0, 3.0)) = 1.25
        _FresnelPower ("Fresnel Power", Range(1, 8)) = 3.4
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "GlowingPoolPass"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _GlowColor;
                half4 _SecondaryGlow;
                half4 _SkyReflectColor;
                half _WaveScale;
                half _WaveSpeed;
                half _GlowStrength;
                half _FresnelPower;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half4  color      : TEXCOORD1;
                float2 uv         : TEXCOORD2;
            };

            float organicWave(float2 p, float t)
            {
                // Rotated non-orthogonal wave basis -> zero grid/checker pattern!
                float2 d1 = float2(0.866, 0.500);
                float2 d2 = float2(-0.422, 0.906);
                float2 d3 = float2(0.259, -0.966);
                float2 d4 = float2(-0.940, -0.342);
                float a = sin(dot(p, d1) * 1.45 + t * 1.10);
                float b = sin(dot(p, d2) * 2.15 - t * 0.85 + a * 0.65);
                float c = sin(dot(p, d3) * 3.30 + t * 1.35 + b * 0.50);
                float d = sin(dot(p, d4) * 5.10 - t * 1.60);
                return a * 0.36 + b * 0.30 + c * 0.22 + d * 0.12;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                posWS.y += sin(posWS.x * 0.22 + posWS.z * 0.17 + t * 1.2) * 0.028;
                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.color = IN.color;
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = IN.positionWS.xz * _WaveScale;
                float t = _Time.y * _WaveSpeed;

                // Smooth finite-difference analytical normal from domain-warped organic waves
                float eps = 0.08;
                float h0 = organicWave(p, t);
                float hx = organicWave(p + float2(eps, 0.0), t);
                float hz = organicWave(p + float2(0.0, eps), t);
                half3 normalWS = normalize(half3((h0 - hx) * 1.25, 1.0, (h0 - hz) * 1.25));

                half3 viewDir = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                half ndotv = saturate(dot(normalWS, viewDir));
                half fresnel = pow(1.0 - ndotv, _FresnelPower);

                // Delicate swirling bioluminescent mycelium filaments beneath glassy dark water
                float2 warp = p * 0.65 + float2(h0 * 0.55, -hx * 0.55);
                float filA = 1.0 - abs(organicWave(warp * 1.35, t * 0.55));
                float filB = 1.0 - abs(organicWave(warp * 2.10 + float2(3.7, -2.1), -t * 0.42));
                float veins = pow(saturate(filA * 0.55 + filB * 0.45), 4.2);

                float swirl = 0.5 + 0.5 * sin(dot(p, float2(0.35, -0.42)) + h0 + t * 0.35);
                float pulse = 0.80 + 0.20 * sin(t * 1.25 + length(IN.positionWS.xz) * 0.06);

                // Vertex color: R = radial shore glow, G = secondary violet mix, A = soft edge fade
                half shore = IN.color.r;
                half3 waterBase = lerp(_DeepColor.rgb, _ShallowColor.rgb, shore * 0.78);

                // Crisp twilight specular glint across smooth ripples
                Light mainLight = GetMainLight();
                half3 halfVec = normalize(mainLight.direction + viewDir);
                half spec = pow(saturate(dot(normalWS, halfVec)), 96.0) * 0.85;

                // Subtle sky/aurora mirror tint on grazing angles
                half3 bioTint = lerp(_GlowColor.rgb, _SecondaryGlow.rgb, swirl * 0.40 + IN.color.g * 0.48);
                half shoreRim = pow(shore, 1.6) * 0.85;
                half bioMask = (shoreRim + veins * (0.45 + shore * 0.55)) * pulse * _GlowStrength;

                half3 col = lerp(waterBase, _SkyReflectColor.rgb, fresnel * 0.72);
                col += mainLight.color * spec;
                col += bioTint * bioMask * 0.52;

                col = BlendDistanceFog(col, IN.positionCS);
                half alpha = saturate(lerp(_DeepColor.a, _ShallowColor.a, shore) * IN.color.a + fresnel * 0.10);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

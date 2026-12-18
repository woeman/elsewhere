Shader "Elsewhere/FuneralExpress/TerrainScroll"
{
    Properties
    {
        _BankColor ("Moss Bank Color", Color) = (0.105, 0.157, 0.133, 1)
        _GorgeColor ("Gorge Wet Color", Color) = (0.045, 0.065, 0.075, 1)
        _VeinTeal ("Spectral Vein Teal", Color) = (0.28, 0.78, 0.68, 1)
        _VeinViolet ("Spectral Vein Violet", Color) = (0.52, 0.30, 0.78, 1)
        _ScrollZ ("Scroll Z", Float) = 0
        _VeinGlow ("Vein Glow", Range(0, 2)) = 0.65
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BankColor;
                half4 _GorgeColor;
                half4 _VeinTeal;
                half4 _VeinViolet;
                float _ScrollZ;
                half _VeinGlow;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 sampleXZ : TEXCOORD2;
                float terrainH : TEXCOORD3;
                float fogFactor : TEXCOORD4;
            };

            float Hash21(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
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

            // Twin-viaduct river gorge (Main track x=0, Sister track x=16.5) flanked by smooth organic hills
            float BankProfile(float x)
            {
                float leftBank = smoothstep(8.0, 20.0, -x);
                float rightBank = smoothstep(23.5, 36.0, x);
                float outerDist = x < 0.0 ? -x : max(0.0, x - 16.5);
                float outerRise = smoothstep(26.0, 115.0, outerDist);
                float bank = max(leftBank, rightBank);
                return -12.4 + bank * 11.2 + outerRise * 14.5;
            }

            float TerrainHeight(float2 wp)
            {
                float b = BankProfile(wp.x);
                float n1 = (Noise2D(wp * 0.032) - 0.5) * 3.6;
                float n2 = (Noise2D(wp * 0.095 + 17.3) - 0.5) * 1.1;
                return b + n1 + n2;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float2 sampleP = float2(posWS.x, posWS.z + _ScrollZ);
                float eps = 0.85;
                float hc = TerrainHeight(sampleP);
                float hx = TerrainHeight(sampleP + float2(eps, 0.0));
                float hz = TerrainHeight(sampleP + float2(0.0, eps));
                posWS.y = hc;

                float3 nrmWS = normalize(float3(hc - hx, eps, hc - hz));
                OUT.positionWS = posWS;
                OUT.normalWS = nrmWS;
                OUT.sampleXZ = sampleP;
                OUT.terrainH = hc;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);

                float bankMask = smoothstep(-10.5, -1.0, IN.terrainH);
                float micro = Noise2D(IN.sampleXZ * 0.35);
                half3 albedo = lerp(_GorgeColor.rgb, _BankColor.rgb * (half)(0.78 + micro * 0.44), (half)bankMask);

                // Subtle psychedelic spectral mycelium veins glowing softly along the misty valley floor
                float vWave = abs(sin(IN.sampleXZ.x * 0.16 + Noise2D(IN.sampleXZ * 0.08) * 4.5)
                                * cos(IN.sampleXZ.y * 0.11 - Noise2D(IN.sampleXZ * 0.07 + 9.0) * 3.8));
                float veinMask = smoothstep(0.08, 0.0, vWave) * smoothstep(-12.0, -7.5, IN.terrainH) * (1.0 - smoothstep(2.0, 12.0, IN.terrainH));
                float veinShift = 0.5 + 0.5 * sin(IN.sampleXZ.y * 0.04 + _Time.y * 0.8);
                half3 veinCol = lerp(_VeinTeal.rgb, _VeinViolet.rgb, (half)veinShift) * (half)veinMask * _VeinGlow;

                float NdotL = saturate(dot(N, L));
                float3 H = normalize(L + V);
                float wetness = 1.0 - smoothstep(-11.2, -5.0, IN.terrainH);
                float spec = pow(saturate(dot(N, H)), lerp(12.0, 64.0, wetness)) * lerp(0.08, 0.55, wetness);

                half3 ambient = SampleSH(N) * 0.85h;
                half3 color = albedo * (ambient + mainLight.color * (half)NdotL)
                            + mainLight.color * (half)spec
                            + veinCol;

                color = MixFog(color, IN.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }
}

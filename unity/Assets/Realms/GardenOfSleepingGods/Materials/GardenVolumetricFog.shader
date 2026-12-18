Shader "Custom/Garden/VolumetricFog"
{
    Properties
    {
        [HDR] _Color ("Fog / Shaft Color", Color) = (0.91, 0.80, 0.63, 1)
        [HDR] _SecondaryColor ("Secondary Accent Color", Color) = (0.32, 0.78, 0.72, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.18
        _FresnelPow ("Grazing Fade Power", Range(0.2, 4.0)) = 1.15
        _ScrollSpeed ("Drift Speed", Range(0, 2.0)) = 0.25
        _Mode ("0=LightShaft, 1=GroundMist, 2=PortalVortex", Range(0, 2)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent+10"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        Cull Off

        Pass
        {
            Name "VolumetricFogPass"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _SecondaryColor;
                half _Opacity;
                half _FresnelPow;
                half _ScrollSpeed;
                half _Mode;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                half4  color      : TEXCOORD3;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 viewDir = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                half facing = pow(saturate(abs(dot(normalize(IN.normalWS), viewDir))), _FresnelPow);
                float t = _Time.y * _ScrollSpeed;
                float2 uv = IN.uv;

                half3 col = _Color.rgb;
                half alpha = 0.0;

                if (_Mode < 0.5)
                {
                    // Mode 0: Soft Volumetric Tyndall Light Shafts
                    half ex = pow(saturate(sin(uv.x * 3.14159265)), 2.2);
                    half ey = smoothstep(0.0, 0.28, uv.y) * (1.0 - smoothstep(0.50, 1.0, uv.y));
                    half shimmer = 0.76 + 0.24 * sin(uv.x * 12.0 + t * 1.4) * cos(uv.y * 5.0 - t * 0.8);
                    col = lerp(_Color.rgb, _SecondaryColor.rgb, (1.0 - uv.y) * 0.25);
                    alpha = ex * ey * facing * shimmer * _Opacity * IN.color.a;
                }
                else if (_Mode < 1.5)
                {
                    // Mode 1: Swirling Volumetric Ground Mist Blanket
                    float2 c = uv * 2.0 - 1.0;
                    half radial = smoothstep(1.0, 0.18, length(c));
                    float w1 = sin(uv.x * 6.2831 + t * 0.9 + sin(uv.y * 4.5 - t * 0.6)) * 0.5 + 0.5;
                    float w2 = cos(uv.y * 6.2831 - t * 0.7 + cos(uv.x * 5.0 + t * 0.5)) * 0.5 + 0.5;
                    half cloud = smoothstep(0.18, 0.85, w1 * 0.55 + w2 * 0.45);
                    col = lerp(_Color.rgb, _SecondaryColor.rgb, w2 * 0.48);
                    alpha = radial * cloud * (0.35 + 0.65 * facing) * _Opacity * IN.color.a;
                }
                else
                {
                    // Mode 2: Mystical Dark-Core Swirling Arcane Portal Vortex (deep jewel swirl, never blown-out white!)
                    float2 c = uv * 2.0 - 1.0;
                    float r = length(c);
                    float ang = atan2(c.y, c.x);
                    float spiral1 = pow(sin(ang * 3.0 - r * 10.5 + t * 3.2) * 0.5 + 0.5, 2.0);
                    float spiral2 = pow(cos(ang * 5.0 + r * 7.5 - t * 2.4) * 0.5 + 0.5, 2.2);
                    float ring = exp(-pow((r - 0.82) / 0.11, 2.0));
                    float innerVoid = smoothstep(0.05, 0.58, r);
                    half swirl = saturate(spiral1 * 0.62 + spiral2 * 0.38);
                    half3 darkVoid = half3(0.025, 0.020, 0.065);
                    half3 nebula = lerp(_Color.rgb, _SecondaryColor.rgb, swirl);
                    col = lerp(darkVoid, nebula * 0.85, saturate(innerVoid * 0.75 + swirl * 0.55));
                    col += nebula * (ring * 1.15);
                    alpha = saturate((0.78 * smoothstep(1.0, 0.86, r)) * (0.45 + 0.55 * swirl + ring * 0.45)) * _Opacity;
                }

                // Smooth camera near-fade so walking right through mist/shafts never pops
                float camDist = distance(_WorldSpaceCameraPos, IN.positionWS);
                half nearFade = (_Mode > 1.5) ? 1.0 : smoothstep(1.5, 6.5, camDist);

                return half4(col, saturate(alpha * nearFade));
            }
            ENDHLSL
        }
    }
    Fallback Off
}

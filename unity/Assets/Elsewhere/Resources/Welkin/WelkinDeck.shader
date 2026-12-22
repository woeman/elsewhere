// The Fleece seen from afar: a shaded sheet at the cloud deck's height that fades in where the near
// puffs fade out. From above it is lit by the sun and carries the dragon's shadow and the glory.
Shader "Elsewhere/WelkinDeck"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+1" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "WelkinDeck"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WelkinCommon.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 w : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 w = wk_curve(TransformObjectToWorld(i.positionOS.xyz));
                o.w = w;
                o.positionCS = TransformWorldToHClip(w);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.w.xz + float2(_WkTime * 1.5, 0.0); float dist = distance(_WorldSpaceCameraPos, i.w);
                float c = wk_cover(p); float a = smoothstep(0.12, 0.45, c);
                float e = 90.0;
                float cx = wk_cover(p + float2(e, 0)) - wk_cover(p - float2(e, 0)), cz = wk_cover(p + float2(0, e)) - wk_cover(p - float2(0, e));
                float dn = wk_fbm(p / 180.0);
                float dx = wk_fbm((p + float2(25, 0)) / 180.0) - dn, dz = wk_fbm((p + float2(0, 25)) / 180.0) - dn;
                float3 n = normalize(float3(-cx * 4.0 - dx * 11.0, 1.0, -cz * 4.0 - dz * 11.0));
                float3 V = normalize(i.w - _WorldSpaceCameraPos);
                float3 col;
                if (_WorldSpaceCameraPos.y > i.w.y)
                {
                    float l = saturate(dot(n, _WkSun) * 0.9 + 0.35);
                    col = lerp(_WkCloudShade, _WkCloudLit, saturate(l * (0.65 + 0.5 * dn) * (0.8 + 0.2 * c)));
                    col += _WkSunCol * pow(max(dot(V, _WkSun), 0.0), 8.0) * 0.25;
                    col += wk_glory(V);
                    col *= 1.0 - wk_dragonShadow(i.w) * 0.55;
                }
                else col = _WkCloudUnder * (0.75 + 0.35 * (1.0 - c)) * (0.85 + 0.3 * dn);
                a *= smoothstep(2300.0, 3000.0, length(i.w.xz - _WorldSpaceCameraPos.xz));
                return half4(wk_fog(col, dist), a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

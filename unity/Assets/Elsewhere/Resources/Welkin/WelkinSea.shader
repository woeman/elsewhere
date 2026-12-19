// The sea far below: waves, sky reflection, sun glitter, and sunlight falling through the gaps in
// the cloud deck (the same cover noise as the clouds, cast along the sun).
Shader "Elsewhere/WelkinSea"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "WelkinSea"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WelkinCommon.hlsl"

            float3 _WkDeep, _WkSkyRefl;
            float _WkOvercast;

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

            float2 wave(float2 p, float2 dir, float f, float sp, float amp)
            {
                float ph = dot(p, dir) * f + _WkTime * sp;
                return dir * cos(ph) * amp * f;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.w.xz; float dist = distance(_WorldSpaceCameraPos, i.w);
                float2 g = wave(p, normalize(float2(1.0, 0.3)), 0.045, 1.1, 1.0) + wave(p, normalize(float2(-0.4, 1.0)), 0.09, 1.7, 0.5)
                         + wave(p, normalize(float2(0.7, -0.6)), 0.21, 2.6, 0.22) + wave(p, normalize(float2(-0.9, -0.2)), 0.5, 3.9, 0.08);
                g *= exp(-dist / 2500.0);
                float3 n = normalize(float3(-g.x, 1.0, -g.y));
                float3 V = normalize(_WorldSpaceCameraPos - i.w);
                float fres = 0.02 + 0.98 * pow(1.0 - max(dot(n, V), 0.0), 5.0);
                float2 sp = p + _WkSun.xz / max(_WkSun.y, 0.08) * 385.0;
                float lit = 1.0 - smoothstep(0.25, 0.6, wk_cover(sp)) * 0.88;
                float3 deep = _WkDeep * lerp(_WkOvercast, 1.0, lit) * (0.6 + 0.4 * max(_WkSun.y, 0.0));
                float3 col = lerp(deep, _WkSkyRefl * lerp(0.5, 1.0, lit), fres);
                float3 r = reflect(-V, n); float s = max(dot(r, _WkSun), 0.0);
                col += _WkSunCol * (pow(s, 420.0) * 14.0 + pow(s, 40.0) * 0.25) * lit;
                return half4(wk_fog(col, dist), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

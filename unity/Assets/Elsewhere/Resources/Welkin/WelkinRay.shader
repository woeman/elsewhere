// Cloud rays: pale, translucent sky creatures whose wings ripple as they glide. uv2.x = phase.
Shader "Elsewhere/WelkinRay"
{
    Properties { _Body ("Body", Color) = (0.6, 0.8, 1, 1) _GlowC ("Glow", Color) = (0.35, 0.8, 1, 1) _Spots ("Spots", Float) = 0.15 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+3" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "WelkinRay"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WelkinCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Body; float4 _GlowC; float _Spots;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 ph : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 p : TEXCOORD0; float2 uv : TEXCOORD1; float f : TEXCOORD2; float3 w : TEXCOORD3; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 p = i.positionOS.xyz; float ph = i.ph.x;
                float f = sin(_WkTime * 1.1 + ph + abs(p.x) * 0.08) * abs(p.x) * 0.22;
                p.y += f; p.y -= sin(p.z * 0.15 + _WkTime * 1.3 + ph) * 1.2;
                o.p = p.xz; o.f = f; o.uv = i.uv;
                o.w = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.w);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float ex = min(i.uv.x, 1.0 - i.uv.x), ez = min(i.uv.y, 1.0 - i.uv.y);
                float e = 1.0 - smoothstep(0.0, 0.3, ex) * smoothstep(0.0, 0.25, ez);
                float a = (1.0 - e) * 0.38 * (0.55 + 0.45 * smoothstep(0.5, 0.0, abs(i.uv.x - 0.5)));
                float3 c = _Body.rgb * (0.7 + 0.3 * smoothstep(-3.0, 3.0, i.f));
                float sp = step(0.82, frac(sin(dot(floor(i.p * 0.35), float2(12.9, 78.2))) * 437.5)) * _Spots * (0.6 + 0.4 * sin(_WkTime * 2.0 + i.p.x));
                c += _GlowC.rgb * sp * 2.5 * (1.0 - e); c += _GlowC.rgb * smoothstep(0.4, 1.0, e) * 0.5;
                c *= 1.0 - 0.25 * smoothstep(0.06, 0.0, abs(i.uv.x - 0.5));
                return half4(wk_fog(c, distance(_WorldSpaceCameraPos, i.w)), a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}

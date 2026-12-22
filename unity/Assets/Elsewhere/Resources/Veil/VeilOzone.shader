// The ozone layer (world.js makeOzone): a faint shimmering sheet of light at 9 km, strongest edge-on and
// only near its height; it flashes as you burst through it.
Shader "Elsewhere/VeilOzone"
{
    Properties { _ShellR ("Shell radius", Float) = 39000 _Flash ("Flash", Float) = 0 _Ozone ("Ozone height", Float) = 9000 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "VeilCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _ShellR, _Flash, _Ozone;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 w : TEXCOORD0; float3 S : TEXCOORD1; float r : TEXCOORD2; };
            V vert(A i)
            {
                V o;
                float3 w = TransformObjectToWorld(bend(i.positionOS.xyz, _ShellR)); o.w = w;
                o.r = length(i.positionOS.xz) / 30000.0;
                o.S = sunTrans(w - _VPC);
                o.positionCS = TransformWorldToHClip(w);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 Vv = normalize(_WorldSpaceCameraPos - i.w); float3 up = normalize(i.w - _VPC);
                float graze = 1.0 - abs(dot(Vv, up));
                float2 q = i.w.xz / 2600.0;
                float r1 = nz(q + float2(_VTime * 0.004, 0.0)).b;
                float r2 = nz(q * 2.7 - float2(0.0, _VTime * 0.007)).b;
                float bands = smoothstep(0.35, 0.8, r1 * 0.6 + r2 * 0.5 + 0.08 * sin(_VTime * 0.5 + r1 * 6.0));
                float nearL = 1.0 - smoothstep(600.0, 4200.0, abs(_VCamAlt - _Ozone));
                float3 col = lerp(float3(1.0, 0.5, 0.22), float3(0.55, 0.35, 1.0), r2) * (0.15 + bands);
                float a = nearL * (0.012 + 0.16 * pow(graze, 4.0)) * (1.0 - smoothstep(0.5, 1.0, i.r));
                a += _Flash * 0.35 * (1.0 - smoothstep(0.0, 0.25, i.r));
                return half4(col * a * (0.4 + i.S * 1.3), 1);
            }
            ENDHLSL
        }
    }
}

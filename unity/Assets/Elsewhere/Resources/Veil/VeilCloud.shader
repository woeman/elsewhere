// One slice of the cloud deck (world.js cloudLayerMat). Ten bent discs at stepped heights each cut through
// the same coverage field, so together they read as a deck with depth, lit gold from a low sun and silver
// at the edges. VeilGame sorts them back to front each frame.
Shader "Elsewhere/VeilCloud"
{
    Properties
    {
        _ShellR ("Shell radius", Float) = 31900
        _F ("Height in the deck", Float) = 0.5
        _DiscR ("Disc radius", Float) = 34000
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "VeilCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _ShellR, _F, _DiscR;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 w : TEXCOORD0; float3 L : TEXCOORD1; float3 T : TEXCOORD2; float3 S : TEXCOORD3; float r : TEXCOORD4; };
            V vert(A i)
            {
                V o;
                float3 w = TransformObjectToWorld(bend(i.positionOS.xyz, _ShellR)); o.w = w;
                o.r = length(i.positionOS.xz) / _DiscR;
                float3 ro = _WorldSpaceCameraPos - _VPC; float3 d = w - _WorldSpaceCameraPos;
                atmo(ro, normalize(d), length(d), 6, o.L, o.T);
                o.S = sunTrans(w - _VPC);
                o.positionCS = TransformWorldToHClip(w);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float cov = cloudCov(i.w.xz);
                float d = slabDensity(cov, _F);
                float a = smoothstep(0.0, 0.1, d);
                clip(a - 0.003);
                float3 Vv = normalize(_WorldSpaceCameraPos - i.w);
                float3 up = normalize(i.w - _VPC);
                float mu = dot(-Vv, _VSunDir);
                float g = 0.6;
                float hg = (1.0 - g * g) / pow(abs(1.0 + g * g - 2.0 * g * mu), 1.5) / (4.0 * PI);
                float edge = 1.0 - smoothstep(0.0, 0.25, d);
                float top = lerp(0.22, 0.85, _F) * (0.7 + 0.3 * smoothstep(0.0, 0.3, d));
                float3 sunC = i.S * _VSunI * 0.72 * max(dot(up, _VSunDir) + 0.15, 0.0);
                float3 c = sunC * (top / PI * 0.95 + hg * edge * 1.2) + skyAmbient(i.w - _VPC, up) * lerp(0.55, 0.9, _F);
                a *= 0.52 * (1.0 - smoothstep(0.6, 1.0, i.r)) * (1.0 - smoothstep(26000.0, 40000.0, _VCamAlt));
                return half4(c * i.T + i.L, a);
            }
            ENDHLSL
        }
    }
}

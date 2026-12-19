// The islands (world.js terrainMat): vertex colours lit by the sun as it reaches the ground through the
// air, the sky dome's ambient, and the air between the camera and the ground (scattering per vertex).
Shader "Elsewhere/VeilTerrain"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "VeilCommon.hlsl"
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float3 col : TEXCOORD0; float3 n : TEXCOORD1; float3 w : TEXCOORD2; float3 L : TEXCOORD3; float3 T : TEXCOORD4; float3 S : TEXCOORD5; };
            V vert(A i)
            {
                V o;
                float3 w = TransformObjectToWorld(i.positionOS.xyz);
                o.w = w; o.n = TransformObjectToWorldNormal(i.normalOS); o.col = i.color.rgb;
                float3 ro = _WorldSpaceCameraPos - _VPC; float3 d = w - _WorldSpaceCameraPos;
                atmo(ro, normalize(d), length(d), 6, o.L, o.T);
                o.S = sunTrans(w - _VPC);
                o.positionCS = TransformWorldToHClip(w);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float nl = max(dot(n, _VSunDir), 0.0);
                float3 c = i.col * (i.S * _VSunI * nl / PI + skyAmbient(i.w - _VPC, n));
                return half4(c * i.T + i.L, 1);
            }
            ENDHLSL
        }
    }
}
